import * as T from 'three';
import {courtMaterial,pbr} from '../src/scene.js';
import {library,relicKey} from './content.js';
import {actor} from './actor.js';
import {createAbilities} from './abilities.js';
import {heroFx} from './heroFx.js';
import {clamp} from './course.js';

const {sin,cos,PI,max,min,abs}=Math;
const V=T.Vector3, rad=PI/180;
const seals=[0xffbe50,0xd8b3ff,0x74eedc,0xf6bcea];

function glowTexture(){
  const canvas=document.createElement('canvas');
  canvas.width=canvas.height=96;
  const ctx=canvas.getContext('2d');
  const g=ctx.createRadialGradient(48,48,0,48,48,48);
  for(const [stop,color] of [[0,'#fff'],[.12,'#ffffffcc'],[.32,'#ffffff6a'],[.64,'#ffffff19'],[1,'#ffffff00']])g.addColorStop(stop,color);
  ctx.fillStyle=g;ctx.fillRect(0,0,96,96);
  return new T.CanvasTexture(canvas);
}

function architecture(stage,t,catalog){
  const {scene,model,halo,light}=stage;
  const rooms=[], torches=[];
  const plans=new Map(catalog.designs.map(d=>[d.id,d]));
  for(const [i,r] of t.map.rooms.entries()){
    const base=model('room-'+r.id), c=t.center(i);
    rooms.push(base);
    base.position.set(c.x,0,-c.y);
    base.rotation.y=-PI*r.rotation/2;
    // Port coordinates in the baked model are unrotated. Test the matching
    // world tile against the exact same floor set as movement and pathfinding.
    for(const letter of plans.get(r.id).ports){
      const side='NESW'.indexOf(letter), a=side*PI/2, b=a+r.rotation*PI/2;
      const x=Math.round(13*r.x+6*sin(b)), y=Math.round(13*r.y+6*cos(b));
      if(t.floor.has(x+','+y))continue;
      const wall=model('cap',base);
      wall.position.set(12*sin(a),0,-12*cos(a));
      wall.rotation.y=-a;
    }
    for(const part of [...base.children]){
      if(!/brazier/i.test(part.name))continue;
      const position=new V().setFromMatrixPosition(part.matrix);
      const ember=halo(base,0xff952a,1.42);
      ember.position.copy(position);ember.position.y+=1.1;
      torches.push(ember);
    }
    // These rooms only change visibility and glow intensity during a run.
    // Resolve their transforms once, including rotated ports and door caps.
    base.updateMatrixWorld(true);
    base.traverse(o=>{o.matrixAutoUpdate=o.matrixWorldAutoUpdate=false;});
  }
  const gates=t.gates.map((p,i)=>{
    const node=new T.Group();scene.add(node);node.position.set(p.x,0,-p.y);
    if(!t.horizontal[i])node.rotation.y=-PI/2;
    model('gallery',node);
    return model('gate'+i,node);
  });
  return (anchor,half,side,time)=>{
    for(const room of rooms){
      room.visible=abs(room.position.x-anchor.x)<side+18 && abs(room.position.z-anchor.z)<half*1.5+23;
    }
    for(let i=0;i<gates.length;i++)gates[i].visible=!t.open(i);
    if(!light)torches.forEach((e,i)=>e.material.opacity=.64+.1*sin(7*time+i)*cos(time*4+i));
  };
}

function portal(root,corrupt){
  const mat=new T.ShaderMaterial({
    uniforms:{clock:{value:0},ink:{value:new T.Color(corrupt?0xc248ff:0x33d5ed)}},
    side:T.DoubleSide,transparent:true,depthWrite:false,
    vertexShader:`varying vec2 p;
      void main(){p=uv*2.-1.;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader:`varying vec2 p;uniform float clock;uniform vec3 ink;
      void main(){
        float r=length(p),a=atan(p.y,p.x),s=sin(a*4.+r*10.-clock*3.);
        float waves=sin(a*7.+r*24.+s*2.3-clock*4.8)*.5+.5;
        float trace=pow(waves,7.)*.21+pow(r,6.)*.95;
        vec3 c=ink*(.32+.46*r+trace+max(0.,s)*.12)+vec3(.6,.92,1.)*trace;
        gl_FragColor=vec4(c,.83+.16*r);
        #include <colorspace_fragment>
      }`
  });
  const disc=new T.Mesh(new T.CircleGeometry(corrupt?.82:1.45,72),mat);
  disc.position.set(0,corrupt?1.29:2.376,corrupt?.01:.035);
  root.add(disc);
  return mat.uniforms.clock;
}

function fixtures(stage,t){
  const {scene,model,halo}=stage;
  const items=[];
  const diamond=new T.OctahedronGeometry(.083);
  const band=new T.RingGeometry(.961,1,64);
  function place(kind,pos,slot,object){
    const id=object?.id;
    const color=id===14?0xff6350:id===17||id===18||kind==='upgrade'?0xce92ff:
      id?seals[0]:kind==='switch'?seals[t.lockFor(slot)]:0x73f5ea;
    const root=new T.Group();scene.add(root);
    root.position.set(pos.x,0,-pos.y);
    const decorations=new T.Group();root.add(decorations);
    const radius=kind==='exit'?1.9:id===14?1.26:id?1.31:1.24;
    for(const [j,c] of [0xa96d34,color,0xffcf78].entries()){
      const ring=new T.Mesh(band,new T.MeshBasicMaterial({color:c,side:T.DoubleSide,toneMapped:false}));
      ring.position.y=.026+j*.002;ring.rotation.x=-PI/2;
      ring.scale.setScalar(radius-j*.09);
      decorations.add(ring);
    }
    if(kind==='start')return;
    const body=model(id?'object'+id:relicKey[kind],root);
    const home=kind==='exit'?.58:0;
    body.position.set(0,id?0:.032,-home);
    const clock=(id===18 || kind==='exit')?portal(body,!!id):null;
    const dial=body.getObjectByName('Dial');
    const beacon=halo(decorations,color,kind==='exit'?3:1.18);
    beacon.position.set(0,id?.34:kind==='exit'?2.38:kind==='upgrade'?1.65:1.1,-home);
    const sparks=new T.Group();decorations.add(sparks);
    const gem=new T.MeshBasicMaterial({color,toneMapped:false});
    for(let n=0;n<(id?1:6);n++){
      const m=new T.Mesh(diamond,gem);
      m.scale.set(1,1.9,1);
      sparks.add(m);
    }
    let spent=0;
    items.push((time,dt,anchor,range)=>{
      root.visible=abs(root.position.x-anchor.x)<range && abs(root.position.z-anchor.z)<range;
      const used=object?object.used:t.used[slot];
      if(used)spent=clamp(spent+dt/.44);
      if(!root.visible)return;
      decorations.visible=!used;
      if(clock)clock.value=time;
      if(used){
        if(id===16||id===17||id===18||id===11){
          body.scale.setScalar(max(.001,1-spent));
          body.position.y=.35*sin(PI*spent);
          body.rotation.y=2*spent;
          body.visible=spent<1;
        }else if(id===15)body.rotation.y=PI/2*spent;
        else if(id===13)body.position.y=-.067*spent;
        else if(!id){body.position.y=-.4*spent;body.scale.y=1-.44*spent;}
        return;
      }
      if(dial){dial.matrix.decompose(dial.position,dial.quaternion,dial.scale);dial.matrixAutoUpdate=true;dial.rotation.y=time;}
      if(id===17){body.rotation.y=time*.67; body.position.y=.27+.07*sin(time*2.3);}
      if(id===14&&object.warning>0){body.rotation.y=time*7;body.position.y=.052*(1+sin(time*24));}
      beacon.material.opacity=.59+.16*sin(4*time);
      sparks.children.forEach((m,j)=>{
        const a=time*1.6+j*2*PI/sparks.children.length;
        m.position.set(cos(a)*(radius-.1),.21+.085*sin(a*3+time),sin(a)*(radius-.1));
        m.rotation.y=a*2;
      });
    });
  }
  t.map.markers.forEach((m,i)=>{if(m.kind==='start'||relicKey[m.kind])place(m.kind,t.point(i),i);});
  t.objects.forEach(o=>place('object',o.pos,-1,o));
  return (time,dt,anchor,range)=>items.forEach(update=>update(time,dt,anchor,range));
}

function course(lib,t,catalog,light){
  const scene=new T.Scene(), focus=new V(), anchor=new V();
  scene.background=new T.Color(0x253a40);
  const cache=new Map();
  // Three's default shadow material is shared across draws. Give textured
  // casters their own material so the opening room and hero exercise both
  // the rigid and skinned variants before a new enemy can trigger a compile.
  const texturedDepth=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking});
  const glow=glowTexture();
  function halo(root,color,size){
    const sprite=new T.Sprite(new T.SpriteMaterial({map:glow,color,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));
    root.add(sprite);sprite.scale.setScalar(size);return sprite;
  }
  function mesh(p,tag){
    const key=p.key||p.material;
    let material=cache.get(key);
    if(!material || tag){
      const enemy=tag==='warden'||tag?.startsWith('foe');
      material=p.key?pbr(p,lib.tex,enemy?'lion':tag):courtMaterial(p,lib.tex,focus);
      if(p.key && tag && !enemy && tag!=='mage')material.color.setRGB(1.68,1.54,1.36);
      if(!tag)cache.set(key,material);
    }
    const g=lib.geo.get(p.mesh);
    const obj=p.bones?new T.SkinnedMesh(g,material):new T.Mesh(g,material);
    obj.name=p.name;
    obj.castShadow=p.shadow && (!light||!!tag||!p.key);
    if(obj.castShadow && material.map)obj.customDepthMaterial=texturedDepth;
    obj.receiveShadow=true;
    return obj;
  }
  function model(key,parent=scene){
    const group=new T.Group();group.name=key;parent.add(group);
    for(const p of lib.entries[key].parts){
      const obj=mesh(p);obj.matrix.fromArray(p.matrix);
      obj.matrixAutoUpdate=false;group.add(obj);
    }
    return group;
  }
  const stage={scene,library:lib,model,mesh,halo,light};
  const sun=new T.DirectionalLight(new T.Color(1,.812,.59).multiplyScalar(1.65),PI);
  const hemi=new T.HemisphereLight(new T.Color(.398,.484,.655),new T.Color(.286,.217,.18),PI);
  sun.castShadow=true;
  Object.assign(sun.shadow.camera,{left:-18,right:18,bottom:-18,top:18,near:1,far:72});
  sun.shadow.camera.updateProjectionMatrix();
  sun.shadow.mapSize.setScalar(light?1024:2048);
  const direction=new V(.452,.616,-.646).normalize();
  const right=new V().crossVectors(sun.up,direction).normalize();
  const up=new V().crossVectors(direction,right);
  const texel=36/sun.shadow.mapSize.x;
  sun.shadow.normalBias=.045;sun.shadow.bias=-.00048;
  scene.add(sun,sun.target,hemi);
  const valley=new T.Mesh(new T.PlaneGeometry(140,140),new T.MeshBasicMaterial({map:lib.tex.Ravine}));
  lib.tex.Ravine.repeat.set(4,4);
  valley.rotation.x=-PI/2;valley.position.y=-8;scene.add(valley);
  const rooms=architecture(stage,t,catalog);
  const objects=fixtures(stage,t);
  const hero=actor(stage,t);
  // Include offscreen enemies in shader preparation. The update loop only
  // needs to add reinforcements summoned during combat.
  const foes=t.foes.map(foe=>actor(stage,t,foe));
  const abilities=createAbilities(scene);
  const fx=heroFx(scene,t,hero);
  let clock=0,shake=0;
  function update(dt,camera,half,side,preview){
    clock+=dt;
    const p=t.player;
    const first=t.gates[0]||p;
    anchor.set(p.x+(first.x-p.x)*preview,1.75,-p.y-(first.y-4-p.y)*preview);
    focus.set(p.x,1.36,-p.y);
    valley.position.x=anchor.x*.72;valley.position.z=anchor.z*.72;
    // Snap in the light's image plane so shadow edges stay on the same
    // texel grid as the camera moves across the floor.
    const target=sun.target.position.set(anchor.x,0,anchor.z);
    for(const axis of [right,up]){
      const coord=target.dot(axis);
      target.addScaledVector(axis,Math.round(coord/texel)*texel-coord);
    }
    sun.position.copy(target).addScaledVector(direction,32);
    shake=max(0,shake-dt);
    camera.position.set(shake*cos(115*clock),sin(48*rad)*55,cos(48*rad)*55+shake*sin(94*clock)).add(anchor);
    camera.rotation.set(-48*rad,0,0);camera.updateMatrixWorld();
    rooms(anchor,half,side,clock);
    objects(clock,dt,anchor,max(half*1.5,side)+4);
    hero.update(dt);
    while(foes.length<t.foes.length)foes.push(actor(stage,t,t.foes[foes.length]));
    foes.forEach((rig,i)=>{
      const p=t.foes[i].pos;
      rig.update(dt,abs(p.x-anchor.x)<side+5 && abs(p.y+anchor.z)<half*1.5+6);
    });
    abilities.update(t,clock,dt);
    fx.update(clock,dt);
  }
  function dispose(){
    abilities.dispose();
    const keep=new Set(lib.geo.values()), expired=new Set();
    scene.traverse(o=>{
      if(o.geometry && !keep.has(o.geometry))expired.add(o.geometry);
      if(o.material)for(const m of [o.material].flat()){
        expired.add(m);
        if(m.map && !Object.values(lib.tex).includes(m.map))expired.add(m.map);
      }
      if(o.skeleton)expired.add(o.skeleton);
      if(o.isInstancedMesh)expired.add(o);
    });
    expired.forEach(o=>o.dispose());
    texturedDepth.dispose();
    sun.shadow.dispose();
  }
  return {scene,update,dispose,event(cue,pos){
    if(cue==='hurt'||cue==='fall')shake=.14;
    fx.event(cue,pos);
  },impact(e,n,crit){
    if(crit)shake=.095;
    fx.impact(e,n,crit);
  }};
}

export function createRenderer(canvas,catalog){
  const renderer=new T.WebGLRenderer({canvas,antialias:true,alpha:false,powerPreference:'high-performance'});
  renderer.toneMapping=T.ReinhardToneMapping;renderer.toneMappingExposure=1.24;
  renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFSoftShadowMap;
  const camera=new T.OrthographicCamera(-10,10,6,-6,.1,124);
  const lib=library(renderer);
  const ray=new T.Raycaster(),point=new V(),ground=new T.Plane(new V(0,1,0),0);
  let stage,light=false,width=0,height=0,half=8,side=12;
  let zoom=1,targetZoom=1;
  function magnify(steps){
    targetZoom=steps===0?1:max(.85,min(2.5,targetZoom*Math.exp(steps*.16)));
  }
  function resize(){
    const w=canvas.clientWidth,h=canvas.clientHeight;
    if(!w||!h)return;
    width=w;height=h;
    const scale=min(light?1:1.75,devicePixelRatio,Math.sqrt((light?1.25e6:4e6)/(w*h)));
    const W=Math.floor(w*scale),H=Math.floor(h*scale);
    if(canvas.width!==W||canvas.height!==H)renderer.setSize(W,H,false);
    half=max(7.35,min(17,11.2*h/w))/zoom;side=w/h*half;
    Object.assign(camera,{left:-side,right:side,top:half,bottom:-half});
    camera.updateProjectionMatrix();
  }
  function draw(dt,preview=0){
    if(!stage)return;
    if(zoom!==targetZoom){
      zoom+=(targetZoom-zoom)*(1-Math.exp(-dt*17));
      if(abs(zoom-targetZoom)<.001)zoom=targetZoom;
      resize();
    }else if(width!==canvas.clientWidth||height!==canvas.clientHeight)resize();
    stage.update(dt,camera,half,side,preview);
    renderer.render(stage.scene,camera);
  }
  function project(x,y,h=0){
    point.set(x,h,-y).project(camera);
    return {x:(point.x+1)*width/2,y:(1-point.y)*height/2};
  }
  function aim(x,y){
    const b=canvas.getBoundingClientRect();
    ray.setFromCamera(new T.Vector2((x-b.left)*2/b.width-1,1-(y-b.top)*2/b.height),camera);
    const hit=ray.ray.intersectPlane(ground,point);
    return hit?{x:hit.x,y:-hit.z}:null;
  }
  function release(){
    stage?.dispose();stage=null;
    renderer.renderLists.dispose();renderer.clear();
  }
  async function start(t,low,progress){
    release();
    light=low||renderer.capabilities.maxTextureSize<8192;
    await lib.prepare(t,light,p=>progress(p*.9));
    stage=course(lib,t,catalog,light);
    resize();
    progress(.92);
    await renderer.compileAsync(stage.scene,camera);
    progress(.97);
    draw(0);
  }
  return {start,draw,aim,project,release,resize,magnify,
    event:(...args)=>stage?.event(...args),impact:(...args)=>stage?.impact(...args)};
}
