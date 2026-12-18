import * as THREE from 'three'
import { novaRadius } from './trial.js'

const { sin, cos, PI, atan2, max, min } = Math
const tau = 2 * PI
const saturate = t => min(1, max(0, t))
const smooth = t => t * t * (3 - 2 * t)
const facing = d => atan2(d.x, -d.y)

// Keep decal distances in court units. Local +Z follows the aimed direction.
function decal(root, name, order, uniforms, fragment) {
  const material = new THREE.ShaderMaterial({
    uniforms, transparent: true, depthWrite: false, toneMapped: false,
    vertexShader: `
      uniform vec2 size;
      varying vec2 p;
      void main() {
        p = position.xy * size;
        gl_Position = projectionMatrix * modelViewMatrix * vec4(p.x, 0., -p.y, 1.);
      }`,
    fragmentShader: `
      varying vec2 p;
      float line(float d, float width, float aa) {
        return 1. - smoothstep(width-aa, width+aa, abs(d));
      }
      ${fragment}
    `
  })
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(), material)
  mesh.name = name
  mesh.frustumCulled = false
  mesh.renderOrder = order
  root.add(mesh)
  return mesh
}

export function compass(root, player) {
  const name = player ? 'Hero' : 'Guardian'
  const shadow = decal(root, name + ' shadow', 1, {
    size: { value: player ? new THREE.Vector2(1.6, 1.5) : new THREE.Vector2(2.6, 3.45) },
    opacity: { value: 0 }
  }, `
    uniform float opacity;
    uniform vec2 size;
    void main() {
      vec2 q = 2. * p / size;
      float r = dot(q,q);
      float falloff = exp2(-4. * r) * (1. - smoothstep(.3, 1., r));
      gl_FragColor = vec4(.027, .012, .016, falloff * opacity);
      #include <colorspace_fragment>
    }`)
  const ring = decal(root, name + ' compass', 3, {
    size: { value: new THREE.Vector2(2.1, 2.1) }, player: { value: player }
  }, `
    uniform bool player;
    void main() {
      float r = length(p), aa = max(.006, .46 * fwidth(r));
      float outer = player ? .73 : .56;
      float inner = player ? .675 : .505;
      float band = line(r - .5 * (outer+inner), .5 * (outer-inner), aa);
      float gold = line(r - (player ? .6875 : .526), player ? .0125 : .010, aa);
      vec3 color = player ? mix(vec3(.25,.092,.03), vec3(1.,.77,.37), gold)
                        : mix(vec3(.126,.017,.029), vec3(.91,.26,.071), gold);
      float tip = player ? (1. - smoothstep(-aa,aa,abs(p.x) - .355 * (1.02 + p.y)))
                         * (1. - smoothstep(-aa,aa,p.y + .71)) : 0.;
      gl_FragColor = vec4(mix(color, vec3(.15,.99,.86), tip), max(tip,band));
      #include <colorspace_fragment>
    }`)
  return (p,dir,hp,lift=0,death=0) => {
    const alive = hp > 0
    const fade = alive || player ? 1 : saturate(1 - death / .54)
    shadow.material.uniforms.opacity.value = (player ? .39 : .54) * fade / (1 + lift * 1.3)
    shadow.position.set(p.x, .024, -p.y)
    shadow.rotation.y = ring.rotation.y = facing(dir)
    shadow.visible = fade > 0
    ring.position.set(p.x, .04 + lift, -p.y)
    ring.visible = alive
  }
}

// Two concentric inlays and 32 moon rays, expanding as a single draw.
function novaRing(root) {
  const positions = [], colors = []
  function point(angle, radius, height, offset, ivory) {
    positions.push(sin(angle)*radius + cos(angle)*offset, height, -cos(angle)*radius + sin(angle)*offset)
    if (ivory) colors.push(1,.97,.82)
    else colors.push(.29,.93,1)
  }
  for (const [r, width, h] of [[1,.016,0],[.94,.009,.07]]) {
    for (let j = 0; j < 80; j++) {
      const a = tau*j/80, b = tau*(j+1)/80
      for (const [angle, distance] of [[a,r],[b,r],[b,r-width],[a,r],[b,r-width],[a,r-width]])
        point(angle, distance, h, 0, h>0)
    }
  }
  for (let i = 0; i < 32; i++) {
    const angle = tau*i/32, length = i%4 === 0 ? .29 : i%2 === 0 ? .15 : .07
    for (const end of [.966-length,1.033]) {
      point(angle, end, .04, 0, end>1)
      point(angle, .966, .04, -.019, end>1)
      point(angle, .966, .04, .019, end>1)
    }
  }
  const geometry = new THREE.BufferGeometry()
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions,3))
  geometry.setAttribute('color', new THREE.Float32BufferAttribute(colors,3))
  const nova = new THREE.Mesh(geometry, new THREE.MeshBasicMaterial({
    vertexColors: true, transparent: true, depthWrite: false, side: THREE.DoubleSide,
    forceSinglePass: true, toneMapped: false
  }))
  nova.name = 'Nova'
  nova.renderOrder = 4
  root.add(nova)
  return {mesh:nova, life:0}
}

// Moonbolts and the nine tumbling fragments of a dash or Nova use the
// same six-sided crystal. Bake the light and dark faces into the mesh.
function prisms(root) {
  const points = [], colors = []
  for (let i = 0; i < 6; i++) {
    const a = i*PI/3, b = (i+1)*PI/3
    for (const side of [-1,1]) {
      points.push(.5*sin(a),0,.5*cos(a), .5*sin(b),0,.5*cos(b), 0,side*.5,0)
      const light = .74 + .14*side + .12*sin(a)
      for (let j = 0; j < 3; j++) colors.push(.095*light, light, .94*light)
    }
  }
  const geo = new THREE.BufferGeometry()
  geo.setAttribute('position', new THREE.Float32BufferAttribute(points,3))
  geo.setAttribute('color', new THREE.Float32BufferAttribute(colors,3))
  const gems = new THREE.InstancedMesh(geo, new THREE.MeshBasicMaterial({
    vertexColors: true, side: THREE.DoubleSide, toneMapped: false
  }), 32)
  gems.name = 'Moonbolts and splinters'
  gems.frustumCulled = false
  gems.instanceMatrix.setUsage(THREE.DynamicDrawUsage)
  root.add(gems)
  return gems
}

const spark = 0, frost = 1, star = 2, dust = 3, glow = 4, gem = 5
const ice = new THREE.Color(.05,.78,1)
const ember = new THREE.Color(1,.057,.018), sand = new THREE.Color(.62,.39,.21)
const mint = new THREE.Color(.12,.94,.93)
const capacity = 128

export { particles, spark, frost, star, glow }

// View-facing particles share one quad and fixed-size instance buffers.
// Premultiplied alpha allows additive halos and solid shards in one pass.
function particles(root) {
  const geo = new THREE.InstancedBufferGeometry()
  geo.setAttribute('position', new THREE.Float32BufferAttribute([-1,-1,0, 1,-1,0, 1,1,0, -1,1,0],3))
  geo.setIndex([0,1,2,0,2,3])
  function stream(name) {
    const attr = new THREE.InstancedBufferAttribute(new Float32Array((capacity+16)*4), 4)
    geo.setAttribute(name, attr.setUsage(THREE.DynamicDrawUsage))
    return attr
  }
  const center = stream('centerKind'), axis = stream('axis'), tint = stream('tint')
  const material = new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, premultipliedAlpha: true, toneMapped: false,
    vertexShader: `
      attribute vec4 centerKind, axis, tint;
      varying vec3 coord;
      varying vec4 paint;
      void main() {
        vec4 center = modelViewMatrix*vec4(centerKind.xyz,1.);
        center.xy += position.x*axis.xy + position.y*vec2(-axis.y,axis.x)*axis.z;
        center.z += axis.w;
        gl_Position = projectionMatrix*center;
        coord = vec3(position.xy, centerKind.w);
        paint = tint;
      }`,
    fragmentShader: `
      varying vec3 coord;
      varying vec4 paint;
      void main() {
        vec2 p = coord.xy, q = abs(p);
        float kind = coord.z, r = dot(p,p);
        float halo = exp2(-5.*r)*max(0.,1.-r);
        vec3 color = paint.rgb;
        float opacity, brightness;
        if (kind>3.5) {
          opacity = 0.;
          brightness = (.28*exp2(-8.*r)+.94*exp2(-80.*r))*max(0.,1.-r);
        } else if (kind>2.5) {
          brightness = opacity = halo;
        } else {
          float d, core;
          if (kind>1.5) {
            d = min(q.x,q.y)+.19*max(q.x,q.y);
            core = exp2(-24.*d*d);
            d *= 5.5;
          } else if (kind>.5) {
            d = q.x+1.45*q.y;
            core = p.y>.26*p.x ? .61 : .06;
          } else {
            d = q.x+1.6*q.y;
            core = exp2(-12.*r);
          }
          float edge = max(.02,.52*fwidth(d));
          float mask = 1.-smoothstep(.84-edge,.84+edge,d);
          color += core*mask;
          brightness = mask + .25*halo;
          opacity = mask*.83;
        }
        gl_FragColor = vec4(color, opacity);
        #include <colorspace_fragment>
        gl_FragColor.rgb *= brightness;
        gl_FragColor *= paint.a;
      }`
  })
  const field = new THREE.Mesh(geo, material)
  field.name = 'Spell sparks'
  field.renderOrder = 6
  field.frustumCulled = false
  root.add(field)
  let count = 0
  return {
    draw(kind,x,y,z,size,angle,width,color,alpha) {
      center.setXYZW(count,x,y,z,kind)
      const bias = kind === glow ? size*.35 : kind === dust ? 0 : .32
      axis.setXYZW(count,cos(angle)*size,sin(angle)*size,width,bias)
      tint.setXYZW(count,color.r,color.g,color.b,alpha)
      count++
    },
    flush() {
      field.visible = count > 0
      geo.instanceCount = count
      if (count) center.needsUpdate = axis.needsUpdate = tint.needsUpdate = true
      count = 0
    }
  }
}

// Effects shared by all heroes, plus the Mage's staff, Nova and Moonbolts.
export function spellEffects(scene, trial, marker) {
  const root = new THREE.Group()
  root.name = 'Hero effects'
  scene.add(root)
  const heroMark = compass(root,true)
  const mage = trial.hero.model === 'mage'
  const novas = mage ? [novaRing(root)] : [], gems = prisms(root), fx = particles(root)
  const matrix = new THREE.Object3D(), white = new THREE.Color(1,1,1)
  const pool = Array.from({length: capacity}, () => ({ life: 0, color: new THREE.Color() }))
  const pending = []
  let next = 0, walked = 0, dashStep = 0, last = trial.player

  function emit(kind,x,y,z,dx,dy,dz,life,size,width,color,angle=0,spin=0,arc=0,delay=0) {
    const m = pool[next]
    next = (next+1) % capacity
    m.kind = kind
    m.x = x; m.y = y; m.z = z
    m.dx = dx; m.dy = dy; m.dz = dz
    m.age = -delay; m.life = life; m.arc = arc
    m.size = size; m.width = width; m.angle = angle; m.spin = spin
    m.color.copy(color)
    return m
  }

  function hurt(x,z) {
    const size = 1.14
    emit(star,x,1,z,0,0,0,.15,.78*size,.74,ember,.4,-.27)
    const phase = next*2.4
    for (let i = 0; i < 13; i++) {
      const a = phase + tau*i/13, r = .5 + .5*sin(phase + i*13.7)
      const vx = cos(a), vy = .34+.3*r, vz = -sin(a)
      const offset = .23*size, speed = (.74+.78*r)*size
      const m = emit(spark,x+vx*offset,1+vy*offset,z+vz*offset,
        vx*speed,vy*speed,vz*speed,.29+.15*r,(.21+.19*r)*size,
        .21,ember,a,-.25,.25*size)
      m.color.lerp(white,r*r*.46)
    }
  }

  function plume(x,z,n,scale) {
    for (let i = 0; i < n; i++) {
      const a = 2.4*next, dx = cos(a)*scale, dz = sin(a)*scale
      emit(dust,x+.4*dx,.08,z+.4*dz,dx*.68,.24*scale,dz*.68,.34+.09*sin(3*a),
        .48*scale,.76,sand,a,.2)
    }
  }

  // The event position predates any subsequent movement within this frame.
  function event(cue,p) {
    if (cue==='dash' || cue==='blink' || cue==='nova' || cue==='hurt' || cue==='fall')
      pending.push({cue,p})
  }

  function trigger({cue,p}) {
    const x = p.x, z = -p.y
    if (cue==='hurt' || cue==='fall') return hurt(x,z)
    if (cue==='nova') {
      // A Blink burst and a manually cast Nova can coexist, even in one frame.
      let wave=novas.find(n=>n.life<=0)
      if (!wave) {
        wave=novaRing(root)
        novas.push(wave)
      }
      wave.mesh.position.set(x,.15,z)
      wave.life=trial.hero.duration
    } else dashStep = walked
    for (let i = 0; i < 9; i++) {
      const a = tau*i/9, speed = 2+i%4
      emit(gem,x,.8,z,speed*sin(a),2+i%3,-speed*cos(a),.9,.155,1,mint)
    }
  }

  function crystal(x,y,z,width,length,yaw,roll,pitch=0) {
    if (gems.count >= gems.instanceMatrix.count) return
    matrix.position.set(x,y,z)
    matrix.rotation.set(pitch,yaw,roll,'YXZ')
    matrix.scale.set(width,width,length)
    matrix.updateMatrix()
    gems.setMatrixAt(gems.count++, matrix.matrix)
  }

  function update(time,dt) {
    const {player, facing:dir, hp, dash, power, cast, shots} = trial
    const x = player.x, z = -player.y
    heroMark(player,dir,hp)
    walked += Math.hypot(x-last.x,player.y-last.y)
    last = player
    for (const m of pool) if (m.life > 0) m.age += dt
    for (const wave of novas) if (wave.life>0) wave.life-=dt
    for (const e of pending) trigger(e)
    pending.length = 0
    if (dash > 0 && walked - dashStep >= .34) {
      dashStep = walked
      emit(glow,x,.42,z,0,.1,0,.18,.55,1,mint)
      plume(x,z,2,.45)
    }
    gems.count = 0
    if (mage) {
      for (const {mesh:nova,life} of novas) {
        nova.visible = life>0
        if (!nova.visible) continue
        const left = saturate(life/trial.hero.duration)
        const radius = novaRadius*(1-.92*left**3)
        nova.scale.set(radius,1,radius)
        nova.rotation.y = -(1-left)*31*PI/180
        nova.material.opacity = saturate(left*9)
      }
      if (marker) {
        const release = sin(PI*saturate(cast/trial.hero.interval)**2)
        const charge = sin(PI*saturate(power/trial.hero.duration))
        const size = 1+.055*sin(4.1*time)+.245*release+.65*charge
        fx.draw(glow,marker.x,marker.y,marker.z,.68*size,0,1,ice,.9+.08*sin(11.1*time))
      }
      for (const shot of shots) {
        if (shot.hostile) continue
        crystal(shot.pos.x,1,-shot.pos.y,.25,1.02,facing(shot.velocity),time*3*PI)
        fx.draw(glow,shot.pos.x,1,-shot.pos.y,.52,0,1,mint,.29)
      }
    }
    for (const m of pool) {
      if (m.life <= 0 || m.age < 0) continue
      if (m.age >= m.life) { m.life = 0; continue }
      if (m.kind === gem) {
        const t = m.age, y = m.y + m.dy*t - 8*t*t
        if (y < .07) { m.life = 0; continue }
        crystal(m.x+m.dx*t,y,m.z+m.dz*t,m.size,m.size,0,2.44*t,4.19*t)
        continue
      }
      const u = m.age/m.life, t = u*(2-u), soft = m.kind === dust
      const radius = m.size*(soft ? .6+u : 1-.65*u)
      fx.draw(m.kind,m.x+m.dx*t,m.y+m.dy*t+4*m.arc*u*(1-u),m.z+m.dz*t,
        radius,m.angle+m.spin*u,m.width,m.color,(1-smooth(u))*(soft ? .32 : 1))
    }
    fx.flush()
    gems.visible = gems.count > 0
    if (gems.count) gems.instanceMatrix.needsUpdate = true
  }

  return { update, event }
}
