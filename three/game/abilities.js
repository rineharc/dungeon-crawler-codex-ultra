import * as THREE from 'three';
import { clamp, diff, dot, offset, sq } from './course.js';
import { vertexShader, fragmentShader } from './abilityShader.js';

const {sin,cos,PI,abs}=Math;
const tau=2*PI, sides=96, strips=32, capacity=152;
const palette=[
  null,[1.31,.51,.055],[.79,.19,1.42],[1.10,.65,.29],[.51,1.05,.033],[1.22,.68,.05],
  [1.26,.85,.39],[.24,.93,.13],[.04,.86,1.24],[.81,.18,1.48],[1.47,.62,.067],
  [1.35,.082,.024],[1.35,.082,.024],[1.55,.23,.024]
];
const ground=[0,0,0,0];
const ink=(opacity,white=0,brightness=1)=>[white,brightness,opacity,1];
const ray=(a,r=1,y=0)=>[sin(a)*r,y,cos(a)*r];
const shift=(p,x,y,z)=>[p[0]+x,p[1]+y,p[2]+z];
const side=(p,a,d)=>shift(p,cos(a)*d,0,-sin(a)*d);
const smooth=n=>clamp(n)**2*(3-2*clamp(n));

// A fixed-size local batch per concurrent attack. Floor and airborne facets
// use the same orientation, shader, palette and simulation clock.
class Mark {
  constructor(root) {
    this.edges=new Float32Array(sides+1);
    const geometry=new THREE.BufferGeometry();
    const indices=new Uint16Array(capacity*6);
    for (let i=0; i<capacity; i++) {
      const j=4*i;
      indices.set([j,j+1,j+2,j,j+2,j+3],i*6);
    }
    geometry.setIndex(new THREE.BufferAttribute(indices,1));
    this.position=new THREE.BufferAttribute(new Float32Array(capacity*12),3);
    this.spark=new THREE.BufferAttribute(new Float32Array(capacity*16),4);
    geometry.setAttribute('position',this.position.setUsage(THREE.DynamicDrawUsage));
    geometry.setAttribute('spark',this.spark.setUsage(THREE.DynamicDrawUsage));
    this.pulse=new THREE.Vector4();
    this.footprint=new THREE.Vector4();
    this.accent=new THREE.Vector4();
    const material=new THREE.ShaderMaterial({
      uniforms:{pulse:{value:this.pulse},footprint:{value:this.footprint},accent:{value:this.accent}},
      vertexShader,fragmentShader,transparent:true,toneMapped:false,
      depthWrite:false,side:THREE.DoubleSide,forceSinglePass:true
    });
    this.mesh=new THREE.Mesh(geometry,material);
    this.mesh.renderOrder=2;
    this.mesh.frustumCulled=false;
    root.add(this.mesh);
  }

  quad(a,b,c,d,bottom=ground,top=bottom) {
    const j=this.count;
    this.position.array.set(a,3*j);
    this.position.array.set(b,3*j+3);
    this.position.array.set(c,3*j+6);
    this.position.array.set(d,3*j+9);
    this.spark.array.set(bottom,4*j);
    this.spark.array.set(bottom,4*j+4);
    this.spark.array.set(top,4*j+8);
    this.spark.array.set(top,4*j+12);
    this.count+=4;
  }

  // In local space +Z follows an aimed lane. A glint should face the player
  // instead, so undo the yaw before building its horizontal diagonal.
  glint(p,size,fade) {
    const x=this.rightX*size*.48, z=this.rightZ*size*.48;
    this.quad(shift(p,0,-size,0),shift(p,x,0,z),shift(p,0,size,0),shift(p,-x,0,-z),
      ink(fade*.64),ink(fade,.82,1.35));
  }

  begin(kind,center,dir,time,warn,age,radius,width,reach,live,flash=0) {
    this.count=0;
    this.mesh.visible=true;
    this.mesh.position.set(center.x,.078,-center.y);
    const yaw=dir ? Math.atan2(dir.x,-dir.y) : 0;
    this.mesh.rotation.y=yaw;
    this.rightX=cos(yaw);
    this.rightZ=sin(yaw);
    this.pulse.set(kind,time,warn,age);
    this.footprint.set(radius,width,reach,live?1:0);
    this.accent.set(...palette[kind],flash);
  }

  finish() {
    this.mesh.geometry.setDrawRange(0,this.count*1.5);
    for (const a of [this.position,this.spark]) {
      a.clearUpdateRanges();
      a.addUpdateRange(0,this.count*a.itemSize);
      a.needsUpdate=true;
    }
  }

  // Cast a fan once for the locked target. Columns that protect the player
  // against an area attack should cast a corresponding gap in its warning.
  clipDisk(t,p,origin,extent) {
    for (let i=0; i<sides; i++) {
      const a=i*tau/sides, v={x:sin(a),y:-cos(a)};
      let lo=0,hi=extent;
      for (let j=0; j<7; j++) {
        const d=j===0?hi:(lo+hi)*.5;
        const q=offset(p,v,d);
        if (!t.visible(p,q) || (origin!==p && !t.visible(origin,q))) hi=d;
        else {
          lo=d;
          if (!j) break;
        }
      }
      this.edges[i]=hi;
    }
    this.edges[sides]=this.edges[0];
  }

  disk() {
    let a=ray(0,this.edges[0]);
    for (let i=0; i<sides; i+=2) {
      const b=ray((i+1)*tau/sides,this.edges[i+1]),c=ray((i+2)*tau/sides,this.edges[i+2]);
      this.quad([0,0,0],a,b,c);
      a=c;
    }
  }

  clipWave(t,h) {
    const side={x:-h.dir.y,y:h.dir.x};
    for (let i=0; i<=strips; i++) {
      const p=offset(h.origin,side,(2*i/strips-1)*(h.width+.2));
      let lo=-h.radius,hi=h.length+h.radius+.2;
      for (let j=0; j<8; j++) {
        const z=j===0?hi:(lo+hi)*.5;
        if (!t.visible(h.origin,offset(p,h.dir,z))) hi=z;
        else {
          lo=z;
          if (!j) break;
        }
      }
      this.edges[i]=hi;
    }
  }

  wave(h,reach,front) {
    const end=i=>[(2*i/strips-1)*(h.width+.2),0,clamp(this.edges[i]-front+h.radius+.2,reach+.4)-.2];
    let a=end(0);
    for (let i=1; i<=strips; i++) {
      const b=end(i);
      this.quad([a[0],0,-.2],a,b,[b[0],0,-.2]);
      a=b;
    }
  }

  classic(t,e,time,init) {
    const warn=clamp(1-e.wind/e.delay);
    this.begin(e.ranged?12:11,e.pos,e.ranged?e.facing:null,time,warn,0,2.45,0,0,false);
    if (e.ranged) {
      if (init) {
        let length=0;
        while (length<13.5 && t.clear(offset(e.pos,e.facing,length+.1),.12)) length+=.1;
        this.edges[0]=length;
      }
      const z=this.edges[0];
      this.quad([-.4,0,0],[-.4,0,z],[.4,0,z],[.4,0,0]);
    } else {
      if (init) this.clipDisk(t,e.pos,e.pos,2.6);
      this.disk();
    }
    this.finish();
  }

  dial(item,time) {
    const warn=clamp(1-item.warning/.85);
    this.begin(13,item.pos,null,time,warn,0,Math.sqrt(1.6),0,0,false);
    // The raised trap model can cover a floor mark. Suspended sparks and
    // the glowing outer ring remain visible through its activation.
    this.edges.fill(1.5);
    this.disk();
    this.sparks(1.26,time,12,.2+.58*warn);
    this.finish();
  }

  hazard(t,h,time,init,flash=0) {
    const kind=h.owner.model, lane=kind===1 || kind===8 || kind===9;
    const live=h.age>=0, warn=clamp(1+h.age/h.delay), age=clamp(h.age/h.duration);
    const {radius,width}=h;
    const front=dot(diff(h.pos,h.origin),h.dir);
    let reach=h.length, center=lane?h.origin:h.pos;
    if (kind===8) {
      center=offset(h.pos,h.dir,-radius);
      reach=2*radius+(live?0:h.length);
    } else if (kind===1 && live) {
      // The Lion can strike at its current position, never in its wake.
      center=h.pos;
      reach=0;
    }
    this.begin(kind,center,lane?h.dir:null,time,warn,age,radius,width,reach,live,flash);
    if (kind===8) {
      if (init) this.clipWave(t,h);
      this.wave(h,reach,front);
    } else if (lane) {
      const x=width+.2;
      this.quad([-x,0,-x],[-x,0,reach+x],[x,0,reach+x],[x,0,-x]);
    } else {
      if (init) {
        if (kind===5) this.edges.fill(radius+.2);
        else this.clipDisk(t,h.pos,h.origin,radius+.2+(kind===3?width:0));
      }
      this.disk();
    }

    if (live) {
      switch (kind) {
        case 1: this.claws(age); break;
        case 2: this.crescent(radius,age); break;
        case 3: this.shock(radius*age,time); break;
        case 4: this.sparks(radius,time,18,.58); break;
        case 5: this.sparks(radius,time,8,.91); break;
        case 6: this.descent(radius,age); break;
        case 7: this.brambles(radius,age); break;
        case 8: this.tide(width,radius,front,time); break;
        case 9: this.prism(reach,time,t,h.owner); break;
        case 10: this.sun(radius,time,age,flash); break;
      }
    } else if (kind===6) this.descent(radius,warn-1);
    else if (kind===9) this.sweep(warn);
    else if (!lane) {
      this.sparks(radius,time,8,.17+.48*warn);
      if (kind===2 && h.owner.hidden) this.vanish(h,warn);
    }
    this.finish();
  }

  claws(age) {
    for (const s of [-1,1]) for (let i=0; i<3; i++) {
      const p=[s*(.53+i*.14),.12+.12*i,0];
      const q=shift(p,.21*s,.46*sin(PI*age),-1.25-.27*i);
      this.quad(shift(p,-.06,0,0),shift(p,.06,0,0),q,q,ink(.94,.76),ink(0));
    }
  }

  vanish(h,warn) {
    const p=clamp((warn-.13)/.59);
    for (let i=0; i<14; i++) {
      const a=i*tau/14 + p*PI;
      const r=(.39+.48*sin(p*PI))*(1-p*.71);
      const q=shift(ray(a,r), (h.origin.x-h.pos.x)*(1-p),.18+1.6*((i*.77)%1),-(h.origin.y-h.pos.y)*(1-p));
      const top=shift(q,-r*cos(a)*.22,.45,r*sin(a)*.22);
      this.quad(shift(q,-.17,0,0),shift(q,.17,0,0),top,top,ink(.65,0,.24),ink(0,.41));
      this.glint(q,.095,.73*sin(PI*p));
    }
  }

  crescent(radius,age) {
    for (let j=0; j<3; j++) for (let k=0; k<16; k++) {
      const a=j*tau/3+age*3.6+k*.106;
      const p=ray(a,radius*.88,.23+.037*k), q=ray(a+.106,radius*.88,.23+.037*(k+1));
      this.quad(p,q,shift(q,0,-.21*sin(PI*(k+1)/16),0),shift(p,0,-.21*sin(PI*k/16),0),
        ink(k/16,.91),ink(.42));
    }
  }

  sparks(radius,time,count,height) {
    for (let i=0; i<count; i++) {
      const f=(time*1.76+i*.619)%1;
      const r=radius*(.52+.40*(i*.38%1));
      if (this.edges[Math.floor(i*sides/count)]<r) continue;
      this.glint(ray(i*tau/count,r,height*f),.07+.068*sin(f*PI),sin(f*PI));
    }
  }

  shock(radius,time) {
    for (let i=0; i<48; i++) {
      if (this.edges[2*i]<radius) continue;
      const a=i*tau/48;
      const p=ray(a,radius), q=ray(a+tau/48,radius);
      const top=ray(a+tau/96,radius,.22+.21*(i*.62%1));
      this.quad(p,q,top,top,ink(.89,.73),ink(.33,0,.34));
      if (i%3===0) this.glint(shift(top,0,.21+.16*sin(i+time*16),0),.094,.86);
    }
  }

  descent(radius,age) {
    const drop=age<0 ? -age*2.6 : 0;
    for (let i=0; i<12; i++) {
      const a=i*tau/12,r=radius*(age<0?.81:.81+.15*age);
      if (this.edges[i*8]<r) continue;
      const p=ray(a,r,drop);
      const tip=ray(a,r+.24,drop+(i%2===0?1.52:.95));
      this.quad(p,side(p,a,.135),tip,tip,ink(.84*(1-abs(age)),.85),ink(0));
      this.glint(p,.1,.96*(1-abs(age)));
    }
  }

  brambles(radius,age) {
    for (let i=0; i<16; i++) {
      const a=i*PI/8, p=ray(a,radius*.83);
      if (this.edges[i*6]<radius*.83) continue;
      const h=smooth(age*5)*(1-smooth((age-.74)/.26))*(.66+.56*(i*.61%1));
      const joint=side(shift(p,0,h*.54,0),a,.14);
      const tip=ray(a,radius*.83-.35,h);
      this.quad(side(p,a,-.13),side(p,a,.13),side(joint,a,.076),side(joint,a,-.076),
        ink(.91,0,.14),ink(.87));
      this.quad(side(joint,a,-.076),side(joint,a,.076),tip,tip,ink(.87),ink(.96,.64));
      const thorn=side(shift(joint,0,.11,0),a,.21);
      this.quad(shift(joint,0,-.12,0),joint,thorn,thorn,ink(.84,0,.46),ink(.85,.36));
    }
  }

  tide(width,radius,front,time) {
    function crest(x) {
      return [x,.56+.15*sin(4*x+7*time)+.09*cos(6*x-9*time),
        1.21*radius+.11*sin(5*x+4*time)];
    }
    let a=crest(-width);
    for (let i=0; i<strips; i++) {
      const b=crest(width*(2*(i+1)/strips-1));
      if (this.edges[i]>=front) {
        this.quad([a[0],0,0],[b[0],0,0],b,a,ink(.57,0,.25),ink(.91,.1));
        this.quad(a,b,shift(b,0,-.076,.117),shift(a,0,-.076,.117),ink(.92,.87),ink(.64,.61));
        if (i%3===0) this.glint(shift(a,0,.16+.15*sin(i+time*10),0),.086,.9);
      }
      a=b;
    }
  }

  sweep(warn) {
    // Arrowheads preview the coming counterclockwise 120-degree rotation.
    const radius=1.78;
    for (let i=0; i<3; i++) {
      const start=.27+i*.61, tint=ink(.56+.39*clamp(warn*3-i),.59);
      for (let j=0; j<5; j++) {
        const a=start+.066*j, b=a+.066;
        this.quad(ray(a,radius-.045),ray(a,radius+.045),ray(b,radius+.045),ray(b,radius-.045),tint);
      }
      const tip=ray(start+.52,radius);
      this.quad(ray(start+.33,radius-.17),ray(start+.33,radius+.17),tip,tip,tint,ink(1,.95));
    }
  }

  prism(reach,time,t,owner) {
    this.quad([-.115,.32,0],[.115,.32,0],[.115,.32,reach],[-.115,.32,reach],ink(.89,.62),ink(.95,.92));
    this.quad([0,.22,0],[0,.42,0],[0,.42,reach],[0,.22,reach],ink(.84,.42),ink(.88,.88));
    const reflected=t.shots.some(s=>s.reflectedBy===owner && s.life>1.50);
    for (let i=0; i<8; i++) {
      const a=i*PI*.25+time*.57;
      const u=ray(a,1.22,1.26),v=ray(a+.724,1.22,1.26);
      const top=ray(a+.362,.92,2.27),foot=ray(a+.362,.92,.18);
      this.quad(foot,foot,v,u,ink(.37),ink(.11));
      this.quad(u,v,top,top,ink(.15),ink(.34,.43));
      this.quad(u,v,shift(v,0,.035,0),shift(u,0,.035,0),ink(.72,.34),ink(.78,.55));
      if (reflected) this.glint(u,.25,.98);
    }
    this.glint([0,.32,reach],.21,1);
  }

  sun(radius,time,age,flash) {
    const r=radius*.89;
    for (let i=0; i<12; i++) {
      if (this.edges[i*8]<r) continue;
      const a=i*PI/6, point=ray(a,r);
      if (flash>0) {
        const tip=shift(point,0,.78+flash*1.37,0);
        this.quad(side(point,a,-.2),side(point,a,.2),tip,tip,ink(1-flash,.76),ink(0));
      } else {
        const rise=.2+.18*sin(5*time+a)+age*.37;
        this.glint(shift(point,0,rise,0),i%3===0?.22:.15,.89);
      }
    }
  }

  dispose() {
    this.mesh.removeFromParent();
    this.mesh.geometry.dispose();
    this.mesh.material.dispose();
  }
}

export function createAbilities(scene) {
  // Include an attack marker in the loading pass so the first telegraph
  // reuses an already compiled shader.
  const first=new Mark(scene);
  first.mesh.visible=false;
  const pool=[first], visible=new Map();
  let frame=0,clock=0,trial;
  function markFor(source,name) {
    let mark=visible.get(source);
    if (!mark) {
      mark=pool.pop() ?? new Mark(scene);
      mark.mesh.name=name;
      mark.init=true;
      mark.flash=0;
      visible.set(source,mark);
    } else mark.init=false;
    mark.frame=frame;
    return mark;
  }

  function update(t,time,dt) {
    if (t!==trial) {
      clock=time;
      trial=t;
    } else if (!t.stasis) clock+=dt;
    frame++;
    for (const h of t.hazards) {
      const mark=markFor(h,h.owner.name);
      mark.hazard(t,h,clock,mark.init);
    }
    for (const e of t.foes) {
      if (e.hp<=0 || e.attacking || e.wind<=0) continue;
      const mark=markFor(e,e.ranged?'Locked bolt':'Sentinel strike');
      mark.classic(t,e,clock,mark.init);
    }
    for (const item of t.objects)
      if (item.id===14 && item.warning>0 && !item.used) markFor(item,'Trap dial').dial(item,time);

    for (const [source,mark] of visible) {
      if (mark.frame===frame) continue;
      // Chronos erupts only on completion. Interrupting the attack must
      // remove the danger immediately, including any pending burst.
      if (source.owner?.model===10 && source.age>=source.duration && t.foes.includes(source.owner)) {
        mark.flash+=dt/.34;
        if (mark.flash<1) {
          mark.hazard(t,source,clock,false,Math.max(.001,mark.flash));
          continue;
        }
      }
      mark.mesh.visible=false;
      visible.delete(source);
      pool.push(mark);
    }
  }

  function dispose() {
    for (const m of pool) m.dispose();
    for (const m of visible.values()) m.dispose();
    visible.clear();
    pool.length=0;
    trial=null;
  }

  return {update,dispose};
}
