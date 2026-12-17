import * as THREE from 'three'

const { sin, cos, PI, atan2, max, min } = Math
const tau = 2 * PI
const saturate = t => min(1, max(0, t))
const smooth = t => t * t * (3 - 2 * t)
const facing = d => atan2(d.x, d.z)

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

export function compass(root, mage) {
  const name = mage ? 'Moonstone' : 'Sunfang'
  const shadow = decal(root, name + ' shadow', 1, {
    size: { value: mage ? new THREE.Vector2(1.6, 1.5) : new THREE.Vector2(2.6, 3.45) },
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
    size: { value: new THREE.Vector2(2.1, 2.1) }, mage: { value: mage }
  }, `
    uniform bool mage;
    void main() {
      float r = length(p), aa = max(.006, .46 * fwidth(r));
      float outer = mage ? .73 : .56;
      float inner = mage ? .675 : .505;
      float band = line(r - .5 * (outer+inner), .5 * (outer-inner), aa);
      float gold = line(r - (mage ? .6875 : .526), mage ? .0125 : .010, aa);
      vec3 color = mage ? mix(vec3(.25,.092,.03), vec3(1.,.77,.37), gold)
                        : mix(vec3(.126,.017,.029), vec3(.91,.26,.071), gold);
      float tip = mage ? (1. - smoothstep(-aa,aa,abs(p.x) - .355 * (1.02 + p.y)))
                         * (1. - smoothstep(-aa,aa,p.y + .71)) : 0.;
      gl_FragColor = vec4(mix(color, vec3(.15,.99,.86), tip), max(tip,band));
      #include <colorspace_fragment>
    }`)
  return actor => {
    const alive = actor.hp > 0
    const lift = actor.lift || 0
    const fade = alive || mage ? 1 : saturate(1 - actor.death / .54)
    shadow.material.uniforms.opacity.value = (mage ? .39 : .54) * fade / (1 + lift * 1.3)
    shadow.position.set(actor.x, .024, actor.z)
    shadow.rotation.y = ring.rotation.y = facing(actor.dir)
    shadow.visible = fade > 0
    ring.position.set(actor.x, .04 + lift, actor.z)
    ring.visible = alive
  }
}

// Same capsule, moving chevrons and countdown line as Sunfall/Ability.
function pounce(root) {
  const u = {
    size: { value: new THREE.Vector2() }, reach: { value: 0 }, width: { value: 1 },
    clock: { value: 0 }, warn: { value: 0 }, leap: { value: -1 }
  }
  const lane = decal(root, 'Pounce', 2, u, `
    uniform float reach, width, clock, warn, leap;
    void main() {
      vec2 q = vec2(p.x, .5*reach - p.y);
      float aa = max(.009, .48*length(fwidth(q)));
      float d = width - length(vec2(q.x, q.y - clamp(q.y, 0., reach)));
      float inside = smoothstep(-aa, aa, d);
      float key = line(d-.064, .126, aa), rim = line(d-.060, .047, aa);
      float arrow = fract((q.y + .66*abs(q.x) - 1.14*clock)*.78) - .5;
      float v = abs(q.x)/width;
      float inset = smoothstep(.1, .22, d);
      float ink = line(arrow,.069,aa)*(1.-smoothstep(.51,.76,v));
      ink = min(1.,ink + .46*line(d-.21,.022,aa)) * inset;
      float border = line(arrow,.112,aa)*(1.-smoothstep(.53,.82,v))*inset;
      float flight = step(0.,leap);
      float heat = mix(warn, (1.-leap)*.78, flight);
      float pulse = .84+.16*sin(clock*7.+heat*2.);
      float sweep = line(q.y - warn*reach,.055,aa)*(1.-flight)*inside;
      float wash = inside*mix(.34+.17*heat, .58+.07*heat, flight);
      float opacity = max(max(wash,.89*key),max(.72*max(ink,border),.86*sweep));
      vec3 accent = vec3(1.31,.51,.055), danger = vec3(1.35,.082,.024);
      // The browser blends onto sRGB stone without the Unity tonemapper.
      // Preserve the rust shadow under the hot edge and the gold arrows.
      vec3 base = mix(vec3(.34,.039,.025),accent*.22,.08+.84*flight);
      vec3 light = base*wash*(1.-key)*(1.-.88*border)+vec3(.13,.034,.025)*key;
      light += rim*mix(danger,vec3(1.59,.34,.067),heat*pulse);
      light += accent*(ink*(.69+.35*flight)*pulse+.24*line(d-.2,.018,aa));
      light += vec3(1.48,1.14,.69)*(.74*sweep+.30*rim*smoothstep(.83,1.,heat));
      light += danger*.20*exp2(-12.*abs(d-.05));
      gl_FragColor = vec4(light / max(.01,opacity), opacity);
      #include <colorspace_fragment>
    }`)
  const vertices = [], colors = []
  for (const sign of [-1,1]) for (let j = 0; j < 3; j++) {
    const x = sign*(.53 + .14*j), y = .12 + .12*j
    vertices.push(x-.06,y,0, x+.06,y,0, x+sign*.21,y,-1.25-.27*j)
    colors.push(1,.88,.5,.94, 1,.88,.5,.94, 1,.44,.04,0)
  }
  const streaks = new THREE.BufferGeometry()
  streaks.setAttribute('position', new THREE.Float32BufferAttribute(vertices,3))
  streaks.setAttribute('color', new THREE.Float32BufferAttribute(colors,4))
  const claws = new THREE.Mesh(streaks, new THREE.MeshBasicMaterial({
    transparent: true, vertexColors: true, depthWrite: false, side: THREE.DoubleSide,
    forceSinglePass: true, toneMapped: false
  }))
  claws.name = 'Sunfang claws'
  claws.frustumCulled = false
  claws.renderOrder = 5
  root.add(claws)
  return ({ lion, lane: warning, time }) => {
    const flying = lion.leap >= 0 && lion.hp > 0
    const source = flying ? lion : warning
    lane.visible = !!source && lion.hp > 0
    claws.visible = flying
    if (!lane.visible) return
    const length = flying ? 0 : source.length
    const diameter = 2 * ((warning?.width ?? 1) + .2)
    u.size.value.set(diameter, length+diameter)
    u.width.value = warning?.width ?? 1
    u.reach.value = length
    u.warn.value = flying ? 1 : source.progress
    u.clock.value = time
    u.leap.value = lion.leap
    lane.position.set(source.x + source.dir.x*length*.5, .078, source.z + source.dir.z*length*.5)
    lane.rotation.y = facing(source.dir)
    if (!flying) return
    claws.position.copy(lane.position)
    claws.rotation.y = lane.rotation.y
    const tips = streaks.attributes.position
    for (let i = 2; i < tips.count; i += 3) tips.setY(i, vertices[i*3+1]+.46*sin(PI*lion.leap))
    tips.needsUpdate = true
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
  return nova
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
const ice = new THREE.Color(.05,.78,1), gold = new THREE.Color(1,.59,.09)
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

export function createEffects(scene) {
  const root = new THREE.Group()
  root.name = 'Duel effects'
  scene.add(root)
  const heroMark = compass(root,true), lionMark = compass(root,false)
  const attack = pounce(root), nova = novaRing(root), gems = prisms(root), fx = particles(root)
  const matrix = new THREE.Object3D(), white = new THREE.Color(1,1,1)
  const pool = Array.from({length: capacity}, () => ({ color: new THREE.Color() }))
  let next, airborne, paw, dashStep

  function reset() {
    root.visible = airborne = false
    next = paw = dashStep = 0
    for (const m of pool) m.life = 0
    nova.visible = false
    gems.count = 0
    fx.flush()
  }
  reset()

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

  function burst(x,y,z,hurt,size) {
    const color = hurt ? ember : ice
    emit(star,x,y,z,0,0,0,.15,.78*size,.74,color,.4,-.27)
    const phase = next*2.4
    for (let i = 0; i < 13; i++) {
      const a = phase + tau*i/13, r = .5 + .5*sin(phase + i*13.7)
      const vx = cos(a), vy = .34+.3*r, vz = -sin(a)
      const offset = .23*size, speed = (.74+.78*r)*size
      const m = emit(hurt ? spark : frost, x+vx*offset,y+vy*offset,z+vz*offset,
        vx*speed,(vy+(hurt ? 0 : .37))*speed,vz*speed,.29+.15*r,(.21+.19*r)*size,
        hurt ? .21 : .39,color,a,hurt ? -.25 : .73,(hurt ? .25 : .085)*size)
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

  function trigger(event, hero, lion) {
    const { type, x, z } = event
    if (type === 'dash' || type === 'nova') {
      if (type === 'nova') nova.position.set(x,.15,z)
      else dashStep = hero.walked
      for (let i = 0; i < 9; i++) {
        const a = tau*i/9, speed = 2+i%4
        emit(gem,x,.8,z,speed*sin(a),2+i%3,-speed*cos(a),.9,.155,1,mint)
      }
    } else if (type === 'pounce') {
      plume(x,z,7,.76)
    } else if (type === 'hurt') {
      burst(x,1,z,true,1.14)
    } else if (type === 'hit' || type === 'death') {
      const dist = max(.001, Math.hypot(x-hero.x,z-hero.z))
      const dx = (x-hero.x)/dist, dz = (z-hero.z)/dist
      if (type === 'hit') {
        burst(x-.25*dx,.905+lion.lift,z-.25*dz,false,event.critical ? 1.32 : event.amount>1 ? 1.12 : 1)
      } else {
        for (let i = 0; i < 17; i++) {
          const u = i/17, a = 2.4*i
          emit(star,x+.34*cos(a)+.49*u*dx,1.56*(.12+.65*u),z-.34*sin(a)+.49*u*dz,
            .46*cos(a),.72+.4*sin(a),-.46*sin(a),.36+.085*cos(a),.17,.79,
            i%2 ? ice : gold,a,1.3,0,.14+.28*u)
        }
      }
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

  function update(state, events, dt, anchors) {
    const { hero, lion, time } = state
    root.visible = true
    heroMark(hero)
    lionMark(lion)
    attack(state)
    for (const m of pool) if (m.life > 0) m.age += dt
    // A replay can start mid-cast. The event, when present, has the exact
    // origin before any later movement within this frame.
    if (hero.nova > 0 && !nova.visible) nova.position.set(hero.x,.15,hero.z)
    for (const event of events) trigger(event,hero,lion)
    if (lion.hp > 0 && airborne && lion.leap < 0) plume(lion.x,lion.z,11,1)
    airborne = lion.leap >= 0
    if (lion.walked - paw > .74) {
      paw = lion.walked
      plume(lion.x-.65*lion.dir.x,lion.z-.65*lion.dir.z,3,.54)
    }
    if (hero.dash > 0 && hero.walked - dashStep >= .34) {
      dashStep = hero.walked
      emit(glow,hero.x,.42,hero.z,0,.1,0,.18,.55,1,mint)
      plume(hero.x,hero.z,2,.45)
    }
    if (hero.nova > 0) {
      const left = saturate(hero.nova/.52)
      const radius = 5.5*(1-.92*left**3)
      nova.scale.set(radius,1,radius)
      nova.rotation.y = -(1-left)*31*PI/180
      nova.material.opacity = saturate(left*9)
    }
    nova.visible = hero.nova > 0

    const orb = anchors?.orb, flare = anchors?.flare
    if (orb) {
      const release = sin(PI*saturate(hero.cast/.265)**2)
      const charge = sin(PI*saturate(hero.nova/.52))
      const size = 1+.055*sin(4.1*time)+.245*release+.65*charge
      fx.draw(glow,orb.x,orb.y,orb.z,.68*size,0,1,ice,.9+.08*sin(11.1*time))
    }
    if (flare && lion.wind > 0 && lion.hp > 0) {
      const heat = 1-lion.wind/.72
      fx.draw(glow,flare.x,flare.y,flare.z,.82,0,1,ember,.53+.29*heat+.08*sin(11.1*time))
    }
    gems.count = 0
    for (const shot of state.shots) {
      crystal(shot.x,1,shot.z,.25,1.02,facing(shot.dir),time*3*PI)
      fx.draw(glow,shot.x,1,shot.z,.52,0,1,mint,.29)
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

  return { update, reset }
}
