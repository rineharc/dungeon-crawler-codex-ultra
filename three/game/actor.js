import * as T from 'three';
import {rig} from './scene.js';
import {compass} from './effects.js';
import {clamp} from './course.js';
import {staggerDuration} from './guardians.js';

const {sin,atan2,PI,max}=Math;
const angle=dir=>atan2(-dir.x,dir.y);
const pingPong=x=>1-Math.abs(x%2-1);
export const foeKey=f=>f.model?'foe'+f.model:(f.ranged?'warden':'foe0');

// Flight and orbit add a time-based rotation to the distance-based animation.
// End at the last complete beat, keeping the wing stroke and orbit forward.
function cycleEnd(clip){
  const {values,count}=clip, n=values.length/count;
  let best=Infinity,end=count-1;
  for(let f=Math.ceil(.75*(count-1));f<count;f++){
    let error=0;
    for(let i=0;i<n;i++)error+=(values[f*n+i]-values[i])**2;
    if(error<best){best=error;end=f;}
  }
  return end/(count-1);
}

export function actor(stage,t,enemy){
  const {scene,library,mesh,halo}=stage;
  const hero=!enemy;
  const key=hero?t.hero.model:foeKey(enemy);
  const body=library.entries[key];
  const {root,marker,materials,sample,apply,clips}=rig(body,key,library.buffers.get(key),mesh);
  const end=key==='foe6'||key==='foe9'?cycleEnd(clips.run):1;
  // These hovering and swaying motions have no planted feet or closed cycle.
  const sway=key==='warden'||key==='foe4'||key==='foe8';
  const foot=new T.Group();
  const mark=hero?null:compass(foot,false);
  const flare=hero?null:halo(scene,0xff5429,.85);
  scene.add(root,foot);
  if(enemy?.minion)root.scale.setScalar(.58);
  let yaw=angle((enemy||t).facing),travel=0,motion=0,gait=0,lastWalk=0,elapsed=0;
  let pos=t.player,death=-1,released=1,winding=false;
  function update(dt,visible=true){
    const unit=enemy||t;
    const p=hero?t.player:enemy.pos;
    if(enemy && t.stasis>0)dt=0;
    elapsed+=dt;
    let distance;
    if(hero){
      distance=Math.hypot(p.x-pos.x,p.y-pos.y);
      if(distance>2)distance=0;
      pos=p;
    }else{
      distance=max(0,enemy.walked-lastWalk);
      lastWalk=enemy.walked;
    }
    const speed=dt>0?distance/dt:0;
    const moving=distance>1e-6;
    motion=clamp(motion+dt*(moving?10:-10));
    if(hero)gait+=clamp(dt*14)*((speed>3?1:0)-gait);
    const stride=hero?body.walkStride+(body.stride-body.walkStride)*gait:body.stride;
    travel=(travel+distance/(enemy?.minion?stride*.58:stride))%2;
    if(!unit.hp)death=(death<0?0:death+dt);
    const show=visible&&!unit.hidden&&(death<.64||hero);
    root.visible=foot.visible=show;
    if(flare)flare.visible=show && unit.wind>0 && unit.hp>0;
    if(!show)return;
    const charging=hero && key==='warrior' && t.dash>0;
    const heading=charging?t.dashVector:enemy && moving && !enemy.attacking && !enemy.wind && enemy.heading &&
        (enemy.heading.x||enemy.heading.y)&&!enemy.ranged?enemy.heading:unit.facing;
    const target=angle(heading),diff=target-yaw;
    yaw+=atan2(sin(diff),Math.cos(diff))*clamp(dt*29);
    root.position.set(p.x,unit.lift||0,-p.y);
    root.rotation.set(0,yaw,0);
    sample('idle',pingPong(elapsed/clips.idle.length));
    if(motion>0){
      if(hero)sample('walk',travel%1,motion);
      const phase=sway ? .5-.5*Math.cos(PI*travel) : (travel%1)*end;
      sample('run',phase,hero?gait*motion:motion);
    }
    if(hero){
      if(t.cast>0)sample('attack',1-t.cast/t.hero.interval,1-.26*motion);
      if(t.power>0)sample('skill',1-t.power/t.hero.duration,1-(key==='warrior'?.48:.2)*motion);
      if(t.dash>0)sample('dash',1-t.dash/.19);
    }else{
      if(enemy.stagger>0){
        released=1;
        const phase=1-enemy.stagger/staggerDuration;
        root.rotateX(.26*sin(PI*Math.sqrt(phase)));
      }else if(winding && !enemy.wind)released=0;
      winding=enemy.wind>0;
      if(winding)sample('warn',1-enemy.wind/enemy.delay);
      else if(enemy.leap>=0)sample('release',enemy.leap);
      else if(released<1)sample('release',released,clamp((1-released)*4));
      released+=dt/.32;
      const fall=clamp((death-.05)/.57);
      root.position.y+=.19*sin(PI*clamp(fall*1.65))-.52*fall*fall;
      root.rotateX(-fall*.92);
      mark(p,heading,enemy.hp,enemy.lift,death);
    }
    apply();
    if(flare?.visible){
      flare.position.copy(marker);
      flare.material.opacity=.54+.27*(1-enemy.wind/enemy.delay)+.1*sin(elapsed*13);
    }
    const flash=clamp((unit.hurt-(hero?.82:.035))*(hero?12:10));
    for(const m of materials){
      m.emissive.setRGB(.18*flash,.34*flash,.47*flash);
      if(m.userData.burn)m.userData.burn.value=clamp((death-.1)/.52);
    }
  }
  return {root,marker,update};
}
