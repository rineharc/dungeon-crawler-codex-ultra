import * as T from 'three'
import { spellEffects, particles, spark, frost, star, glow } from './effects.js'
import { clamp, offset, diff, unit, route } from './course.js'
import { blinkRadius, chargeRadius, cleaveReach } from './trial.js'

const { PI, sin, cos } = Math, tau = 2*PI
const gold = new T.Color(0xffcf65), white = new T.Color(0xfff8de)
const ice = new T.Color(0x69efff), leaf = new T.Color(0xd1fa76), fire = new T.Color(0xff6034)
const amethyst = new T.Color(0xdc9fff), neutral = new T.Color(1,1,1)
const heights = [2.7,1.56,2.16,2.92,2.1,.97,2.56,2.55,2.52,2.1,3.38]
const yaw = v => Math.atan2(-v.x,v.y)
const smooth = x => clamp(x)**2*(3-2*clamp(x))
const point = (a,r,h,w=0) => [sin(a)*r+cos(a)*w,h,-cos(a)*r+sin(a)*w]

// All ground ribbons and shields are built once with forward along local -Z.
function shape(build) {
  const xyz=[], rgba=[]
  function quad(a,b,c,d,tint,alpha=1,end=alpha) {
    for (const p of [a,b,c,c,d,a]) {
      xyz.push(...p)
      rgba.push(tint.r,tint.g,tint.b,p===a || p===b ? alpha : end)
    }
  }
  function line(a,r,R,w,W,tint,alpha=1,h=0,H=h,end=alpha) {
    quad(point(a,r,h,-w),point(a,r,h,w),point(a,R,H,W),point(a,R,H,-W),tint,alpha,end)
  }
  function arc(r,w,c,span=tau,rise=0,opacity=1) {
    let u,v
    for (let i=0;i<=80;i++) {
      const k=i/80, a=(k-.5)*span, h=k*rise
      const x=w*(rise ? sin(PI*k) : 1)
      const p=point(a,r-x,h), q=point(a,r+x,h)
      if (i) quad(u,v,q,p,c,opacity)
      u=p; v=q
    }
  }
  build(line,arc,quad)
  const geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(xyz,3))
  geo.setAttribute('color',new T.Float32BufferAttribute(rgba,4))
  return geo
}

function slash(span) {
  return shape((line,arc)=>{
    arc(.86,.14,fire,span,.59,.22)
    arc(.95,.024,fire,span,.59)
    arc(1,.017,white,span,.59)
  })
}

// A curved shield with a bright leading edge and tapering side trails.
// Its local forward axis follows the charge even when Cleave aims behind it.
function chargeShield() {
  return shape((line,arc,quad)=>{
    const span=PI*.88
    for (let i=0;i<32;i++) {
      const a=span*(i/32-.5), b=span*((i+1)/32-.5)
      const rim=(angle,h)=>point(angle,.98,.28+h*(.55+.76*cos(angle)))
      quad(rim(a,0),rim(b,0),rim(b,1),rim(a,1),fire,.13,.44)
      quad(rim(a,.94),rim(b,.94),rim(b,1),rim(a,1),gold,.96)
      quad(rim(a,.99),rim(b,.99),rim(b,1.02),rim(a,1.02),white,1)
    }
    for (const side of [-1,1]) {
      for (const h of [.35,.73]) {
        const x=side*.96
        quad([x,h,-.2],[x,h+.09,-.2],[x,h+.04,1.75],[x,h,1.75],gold,.96,0)
      }
    }
  })
}

function crown(color) {
  return shape((line,arc)=>{
    arc(1.26,.018,color)
    arc(1.13,.01,white)
    for (let i=0;i<12;i++) {
      const a=i*tau/12,h=i%3 ? .96 : 1.57
      line(a,1.23,.96,.065,0,color,.9)
      line(a,1.2,1.2,.28,.28,color,.37,0,h,.06)
      line(a,1.18,1.22,.012,.039,color,.8,.24,h)
      line(a,1.2,1.2,0,.09,color,1,h-.2,h)
      line(a,1.2,1.2,.09,0,white,1,h,h+.2)
    }
  })
}

export function heroFx(scene,t,hero) {
  const spells=spellEffects(scene,t,hero.marker), fx=particles(scene)
  const mage=t.hero.model==='mage', archer=t.hero.model==='archer', warrior=t.hero.model==='warrior'
  const tint=mage ? ice : archer ? leaf : fire
  const batches=[], transform=new T.Object3D()

  function batch(name,geometry,count=1) {
    const material=new T.MeshBasicMaterial({transparent:true,depthWrite:false,side:T.DoubleSide,
      vertexColors:geometry.hasAttribute('color'),toneMapped:false,forceSinglePass:true})
    const mesh=new T.InstancedMesh(geometry,material,count)
    // Select the per-instance color shader before the first shot is fired.
    mesh.setColorAt(0,neutral)
    mesh.name=name
    mesh.frustumCulled=false
    mesh.renderOrder=5
    mesh.instanceMatrix.setUsage(T.DynamicDrawUsage)
    batches.push(mesh)
    scene.add(mesh)
    return (x,y,z,angle=0,r=1,h=r,d=r,color=neutral,spin=0)=>{
      if (mesh.count>=count) return
      transform.position.set(x,y,z)
      transform.rotation.set(0,angle,spin,'YXZ')
      transform.scale.set(r,h,d)
      transform.updateMatrix()
      mesh.setColorAt(mesh.count,color)
      mesh.setMatrixAt(mesh.count++,transform.matrix)
    }
  }

  const cleave=warrior && batch('Cleave',slash(160*PI/180))
  const prism=warrior && batch('Prism cleave',slash(tau))
  const aegis=warrior && batch('Aegis',crown(gold))
  const charge=warrior && batch('Shield Charge',chargeShield())
  const blink=mage && batch('Blink',shape((line,arc)=>{
    arc(1,.012,ice)
    arc(.94,.052,ice,tau,0,.16)
    for(let i=0;i<16;i++) {
      const a=i*tau/16
      line(a,i%2 ? .84 : .67,.99,0,.035,ice,.1,0,.04,1)
      line(a,.99,1.04,.035,0,white,1,.04,.21)
    }
  }))
  const haste=archer && batch('Haste',shape((line,arc,quad)=>{
    for(const side of [-1,1]) {
      for(const h of [.22,.47]) {
        const x=side*(.34+h*.24)
        quad([x,h,0],[x,h+.06,0],[x*1.5,h+.25,1.9-h],[x*1.5,h+.22,1.9-h],leaf,.95,0)
      }
    }
  }))
  const ward=batch('Ward',crown(ice))
  const bind=batch('Bindings',shape((line,arc)=>{
    arc(.54,.034,white,tau,.34)
    arc(.62,.02,white)
    for (let i=0;i<9;i++) line(i*tau/9,.6,.44,.11,0,white,.88,0,.29+.19*sin(5*i))
  }))
  const fan=archer && batch('Volley',shape(line=>{
    for(let i=-3;i<=3;i++) {
      line(i*PI/18,.43,.91,.003,.022,leaf,.1,0,0,1)
      line(i*PI/18,.91,1,.053,0,white)
    }
  }))
  const arrow=archer && batch('Quickshot',shape((line,arc,quad)=>{
    line(0,-.92,.34,.012,.038,leaf)
    line(0,.17,.62,.13,0,white)
    for (const i of [-1,1]) {
      quad(point(0,-.82,0,.10*i),point(0,-.82,0,.18*i),
        point(0,-.44,0,.027*i),point(0,-.44,0,0),gold)
    }
  }),32)
  const bolt=batch('Hostile bolts',new T.OctahedronGeometry(1),96)
  const trail=batch('Projectile trails',shape(line=>line(0,-1,0,.04,1,white,0,0,0,.74)),80)
  const pulse=batch('Gate pulse',new T.OctahedronGeometry(1),12)

  let swing=cleave, path=[], pathAge=0, clock=0
  let origin=t.player, angle=yaw(t.facing), blinkAt, flash=0
  function event(cue,p) {
    spells.event(cue,p)
    if (cue==='blink') {
      blinkAt=p
      flash=.35
      burst(t.player,1,t.dashVector,ice,1.35)
    }
    if (cue==='cleave'||cue==='volley') {
      origin=p
      angle=yaw(t.facing)
      swing=t.pierce ? prism : cleave
    }
    if (cue==='spark'||cue==='shatter') {
      // Advanced combat reports actual hit strength through impact(). Classic
      // weekly runs and First Light send only the sound cue and contact point.
      if (!t.advanced) {
        const foe=t.foes.find(f=>f.pos===p)
        if (foe) impact(foe,1,false)
      } else if (t.reward) burst(p,.5,unit(t.facing),gold,1)
    }
    if (cue==='reflect') burst(p,1.28,unit(diff(t.player,p)),amethyst,.87)
    if (cue==='switch'||cue==='finish'||cue==='upgrade')
      burst(p,.74,t.facing,cue==='upgrade' ? ice : gold,cue==='finish' ? 1.7 : 1)
    if (cue==='switch') {
      const g=t.lockFor(t.points.findIndex(q=>q.x===p.x && q.y===p.y))
      if (g<0) return
      const {a,b}=t.map.joins[t.map.gates[g].join]
      const v=unit(diff(t.center(b),t.center(a)))
      path=route(t,p,offset(t.gates[g],v,-1)) ?? route(t,p,offset(t.gates[g],v)) ?? []
      pathAge=0
    }
  }


  // Keep 48 of the shared field's 144 instance slots free for shot halos.
  const motes=Array.from({length:96},()=>({life:0,color:new T.Color()}))
  let next=0
  function emit(kind,x,y,z,dx,dy,dz,life,size,color,angle,delay=0,spin=1.3,width=.79,arc=0) {
    const m=motes[next++%motes.length]
    Object.assign(m,{kind,x,y,z,dx,dy,dz,life,size,angle,age:-delay,spin,width,arc})
    return m.color.copy(color)
  }

  function burst(p,y,dir,color,size) {
    const x=p.x,z=-p.y,leaves=color===leaf,crystals=color===ice || color===amethyst
    emit(star,x,y,z,0,0,0,.15,.78*size,color,.4,0,-.27,.74)
    const phase=next*2.4
    for(let i=0;i<13;i++) {
      const a=phase+tau*i/13, r=.5+.5*sin(phase+i*13.7)
      const vx=cos(a), vy=.34+.3*r, vz=-sin(a)
      const d=leaves ? .87 : crystals ? 0 : .26
      const radius=.23*size, speed=(.74+.78*r)*size
      emit(crystals ? frost : spark,x+radius*vx,y+radius*vy,z+radius*vz,
        (vx+d*dir.x)*speed,(vy+(crystals ? .37 : 0))*speed,(vz-d*dir.y)*speed,
        (leaves ? .43 : .29)+.15*r,(.21+.19*r)*size,color,a,0,
        leaves ? 4.2*cos(i) : crystals ? .73 : -.25,leaves ? .48 : crystals ? .39 : .21,
        (leaves ? .39 : crystals ? .085 : .25)*size).lerp(white,r*r*.46)
    }
  }
  function impact(foe,amount,critical) {
    const s=foe.minion ? .54 : 1
    const height=(heights[foe.model] ?? 2)*s
    const dir=unit(diff(foe.pos,t.player)), x=foe.pos.x, z=-foe.pos.y
    const size=critical ? 1.32 : amount>1 ? 1.12 : 1
    burst(offset(foe.pos,dir,-.25*s),(foe.lift||0)+.58*height,dir,tint,size*s)
    const count=foe.minion ? 7 : 17
    if (!foe.hp) for(let i=0;i<count;i++) {
      const u=i/count, a=2.4*i
      emit(star,x+s*(.34*cos(a)+.49*u*dir.x),height*(.12+.65*u),z-s*(.34*sin(a)+.49*u*dir.y),
        s*.46*cos(a),s*(.72+.4*sin(a)),-s*.46*sin(a),.36+.085*cos(a),.17*s,
        i%2 ? tint : gold,a,(.14+.28*u)*(foe.minion ? .7 : 1))
    }
  }

  function projectiles() {
    let halos=0
    for(const s of t.shots) {
      const v=s.velocity, heading=yaw(v)
      let x=s.pos.x, y=1, z=-s.pos.y
      let length=1.9
      if (s.hostile) {
        bolt(x,y,z,heading,.21,.22,.43,fire,clock*6)
        bolt(x,y,z,heading,.13,.14,.445,white,clock*6)
        if (halos++<48) fx.draw(glow,x,y,z,.68,0,1,fire,.73)
      } else {
        const age=.8-s.life
        length*=smooth(age/.15)
        if (archer) {
          const origin=hero.marker, offset=1-smooth((age-.045)/.075)
          if (origin) {
            x+=(origin.x-x)*offset
            y+=(origin.y+.055-y)*offset
            z+=(origin.z-z)*offset
          }
          arrow(x,y,z,heading,smooth(age/.075))
        }
      }
      if (length>0) trail(x,y,z,heading,s.hostile ? .13 : .078,1,length,s.hostile ? fire : tint)
    }
  }

  function update(time,dt) {
    const p=t.player, x=p.x, z=-p.y
    if (!t.stasis) clock+=dt
    for (const m of batches) m.count=0
    projectiles()
    spells.update(time,dt)

    if (flash>0) {
      const k=flash/.35, r=blinkRadius*(1-.85*k**3)
      blink(blinkAt.x,.12,-blinkAt.y,k*.25,r,1,r)
      flash-=dt
    }
    if (archer && t.haste>0 && (t.velocity.x || t.velocity.y))
      haste(x,0,z,yaw(t.velocity),1,1,(.95+.14*sin(time*17))*smooth(t.haste*5))
    if(warrior) {
      if (t.dash>0) charge(x,0,z,yaw(t.dashVector),chargeRadius,1,chargeRadius)
      const k=1-t.cast/t.hero.interval
      if (k<.58) {
        const radius=cleaveReach*(.61+.39*sin(k*2.7))
        swing(origin.x,.43,-origin.y,angle,radius,1,radius)
      }
      if (t.power>0) aegis(x,.18,z,time*1.36,(.98+.045*sin(time*10))*smooth(t.power*6))
    }
    if (t.ward>0) ward(x,.15,z,-time,.88*smooth(t.ward*6))
    if (t.rooted>0 || (t.slow>0 && !t.stasis))
      bind(x,.11,z,time,1,t.rooted>0 ? 1.6 : .75,1,t.rooted>0 ? gold : ice)
    if (archer && t.power>0) {
      const left=t.power/t.hero.duration
      fan(origin.x,.22,-origin.y,angle,2.45*(1-.92*left**3))
    }
    pathAge+=dt
    for(let i=0;i<12;i++) {
      const p=path[Math.floor(pathAge*16)-i]
      if (p) pulse(p.x,.11,-p.y,0,.45-.036*i,.065,.45-.036*i,gold)
    }
    for(const m of motes) {
      if(!m.life) continue
      m.age+=dt
      if(m.age<0) continue
      if(m.age>=m.life) { m.life=0; continue }
      const u=m.age/m.life, k=u*(2-u)
      fx.draw(m.kind,m.x+m.dx*k,m.y+m.dy*k+4*m.arc*u*(1-u),m.z+m.dz*k,
        m.size*(1-.65*u),m.angle+m.spin*u,m.width,m.color,1-smooth(u))
    }
    fx.flush()
    for(const m of batches) {
      m.visible=m.count>0
      if(m.visible) m.instanceMatrix.needsUpdate=m.instanceColor.needsUpdate=true
    }
  }

  return {update,event,impact}
}
