import * as T from 'three';
import { createEffects } from './effects.js';

const {sin,cos,PI}=Math;
const rad=PI/180, clamp=T.MathUtils.clamp, V=T.Vector3;
const sunDir=new V(.452,.616,-.646).normalize();
const sunColor=new T.Color(1,.812,.590).multiplyScalar(1.65);
const cycle=t=>1-Math.abs(t%2-1);

export async function unpack(str) {
  const raw=atob(str),bytes=new Uint8Array(raw.length);
  for(let i=0;i<raw.length;i++)bytes[i]=raw.charCodeAt(i);
  return new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
}

export function geometry(g,buffer) {
  const mesh=new T.BufferGeometry();
  function field(name,off,n,format=Float32Array) {
    if(off>=0) mesh.setAttribute(name,new T.BufferAttribute(new format(buffer,off,g.count*n),n));
  }
  field('position',g.position,3); field('normal',g.normal,3); field('uv',g.uv,2);
  field('thread',g.uv2,2); field('tint',g.color,4);
  field('skinIndex',g.joints,4,Uint8Array); field('skinWeight',g.weights,4);
  mesh.setIndex(new T.BufferAttribute(new Uint32Array(buffer,g.index,g.indices),1));
  return mesh;
}

// The court uses the same slab UVs, vertex occlusion, enamel lookup and world
// grain as Ashlar.shader. Three supplies skinning, light visibility and PCF.
export function courtMaterial(part,tex,focus) {
  const floor=part.material==='Sunlit limestone', cloth=part.material==='Sunfall figures';
  const stone=floor || part.material==='Sunfall carvings';
  const m=new T.MeshLambertMaterial({side:T.DoubleSide});
  m.customProgramCacheKey=()=>part.material;
  m.onBeforeCompile=s=>{
    Object.assign(s.uniforms,{grain:{value:tex.Travertine},ink:{value:tex._BaseMap},shine:{value:tex._EmissionMap},focus:{value:focus}});
    const outputs='varying vec3 vStage; varying vec2 vPaint,vThread; varying vec4 vTint;\n';
    s.vertexShader=outputs+'attribute vec4 tint; attribute vec2 thread;\n'+s.vertexShader.replace(
      '#include <project_vertex>',`#include <project_vertex>
      vStage=(modelMatrix*vec4(transformed,1.)).xyz;
      vPaint=uv; vThread=thread; vTint=tint;`);
    s.fragmentShader=outputs+'uniform sampler2D grain,ink,shine; uniform vec3 focus;\n'+s.fragmentShader.replace(
      '#include <opaque_fragment>',`
      vec3 N=inverseTransformDirection(normal,viewMatrix);
      vec3 key=reflectedLight.directDiffuse;
      vec3 w=vec3(vStage.x-104.,vStage.y,-vStage.z-130.);
      vec3 color=texture2D(ink,vPaint).rgb;
      vec4 finish=texture2D(shine,vPaint);
      vec3 delta=vStage-focus;
      ${stone?`
        if(delta.z>.16 && vStage.y>.18){
          vec2 q=(mat3(viewMatrix)*delta).xy/vec2(1.18,1.52);
          if(smoothstep(.5,1.2,dot(q,q)) < fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.005837)))))discard;
        }
        vec2 local=${floor?'vThread':'(w.xz+vec2(.38,.86)*w.y)*.33'};
        float g=texture2D(grain,local).g-.51;
        float wash=texture2D(grain,(w.xz+vec2(.31,.7)*w.y)*.036).g-.51;
        vec3 rock=${floor?'vTint.rgb':'color'}*clamp(1.08+2.15*g+wash*1.18,.46,1.55);
        float ao=${floor?'vTint.a':'1.'};
        ${floor?'rock*=1.-.08*saturate(1.-8.*(1.-max(abs(vPaint.x),abs(vPaint.y)))+3.*g);':''}
        if(w.y<.08)ao*=1.-.48*exp2(-dot(delta.xz,delta.xz)*3.28);
        vec3 sky=vec3(.32,.395,.55)*(.68+.32*saturate(N.y));
        float bounce=.115*saturate(1.-N.y)*saturate(1.3-w.y*.42);
        // Keep the amber cast of the sunlit paving after the highlight roll-off.
        ${floor?'rock*=mix(vec3(1.),vec3(1.29,.956,.745),saturate(key.r));':''}
        outgoingLight=rock*(sky+vec3(1.,.68,.39)*bounce+key)*ao;
        ${floor?'':'outgoingLight+=saturate(.6*N.x+.48*N.z+.23*N.y)*vec3(.52,.29,.13)*rock+finish.rgb*1.3;'}
      `:cloth?`
        float g=texture2D(grain,vThread).g-.51;
        vec3 eye=vec3(viewMatrix[0][2],viewMatrix[1][2],viewMatrix[2][2]);
        float rim=1.-saturate(dot(N,eye)),side=saturate(dot(N,vec3(.775,.22,.59)));
        vec3 sky=mix(vec3(.13,.105,.1),vec3(.52,.63,.78),saturate(.45+.55*N.y));
        vec3 silk=color*(sky+vec3(.69,.51,.32)*side+key)*clamp(1.04+g*1.7,.64,1.39);
        float elevation=reflect(-eye,N).y;
        vec3 env=mix(vec3(1.22,.79,.48),vec3(.92,1.25,1.65),smoothstep(-.07,.12,elevation));
        float glint=pow(saturate(dot(N,normalize(vec3(.452,.616,-.646)+eye))),24.);
        vec3 gilt=color*(env*(.28+.74*abs(elevation))+.54*key)+vec3(1,.87,.63)*(1.6*glint+.17*rim*rim);
        outgoingLight=mix(silk,gilt*clamp(1.+g*1.25,.69,1.29),finish.a)+finish.rgb;
        outgoingLight+=vec3(.44,.72,.85)*saturate((color.g-color.r)*15.)*(.012+.09*side)*side;
      `:`
        outgoingLight=color*(key+vec3(.34,.42,.58))+finish.rgb;
      `}
      #include <opaque_fragment>`);
  };
  return m;
}

export function pbr(part,tex,actor) {
  const key=part.key, metal=tex[key+'-metal'];
  const m=new T.MeshStandardMaterial({
    map:tex[key],normalMap:tex[key+'-normal']||null,roughnessMap:metal||null,metalnessMap:metal||null,
    roughness:metal?.96:.88,metalness:metal?.88:0,side:T.DoubleSide,
    color:actor==='mage'?new T.Color(1.77,1.59,1.42):actor==='lion'?new T.Color(1.72,1.53,1.39):new T.Color(1,1,1)
  });
  if(actor==='lion'){
    const burn={value:0};
    m.userData.burn=burn;
    m.onBeforeCompile=s=>{
      s.uniforms.burn=burn;
      s.fragmentShader='uniform float burn;\n'+s.fragmentShader.replace('#include <opaque_fragment>',`
        if(burn>0.){
          float edge=texture2D(map,vMapUv*3.4).r*.51+vMapUv.y*.49-burn;
          if(edge<0.)discard;
          outgoingLight+=vec3(2.,1.,.29)*(1.-smoothstep(0.,.08,edge));
        }
        #include <opaque_fragment>`);
    };
  }
  return m;
}

// Samples hold actor-local bone transforms multiplied by their inverse binds.
// GPU skinning runs in that local frame. All navigation lives on the parent.
export function rig(body,tag,buffer,meshFor) {
  const root=new T.Group(), marker=new V(), nodes=[], materials=[];
  const stride=body.channels*16;
  const clips=Object.fromEntries(body.clips.map(c=>[c.name,{...c,values:new Float32Array(buffer,c.first,c.count*stride)}]));
  for(const p of body.parts){
    const mesh=meshFor(p,tag);
    materials.push(mesh.material);
    root.add(mesh);
    mesh.frustumCulled=false;
    if(p.bones){
      // We cull actors by their world position. Three also needs a sort
      // center, or it will CPU-skin the whole mesh on its first visible frame.
      mesh.boundingSphere=new T.Sphere(new V(),8);
      const bones=Array.from({length:p.bones},()=>new T.Bone());
      mesh.bindMode=T.DetachedBindMode;
      mesh.bind(new T.Skeleton(bones,bones.map(()=>new T.Matrix4())),new T.Matrix4());
      for(const bone of bones)nodes.push(bone.matrixWorld);
    }else{
      mesh.matrixAutoUpdate=false;
      nodes.push(mesh.matrix);
    }
  }
  const socket=new T.Matrix4();
  nodes.push(socket);
  const pose=new Float32Array(stride);
  function sample(name,x,mix=1){
    const c=clips[name],frame=clamp(x,0,1)*(c.count-1);
    const a=Math.floor(frame)*stride,b=Math.min(Math.ceil(frame),c.count-1)*stride,t=frame%1;
    for(let j=0;j<stride;j++){
      const next=c.values[a+j]*(1-t)+c.values[b+j]*t;
      pose[j]=mix===1?next:pose[j]+(next-pose[j])*mix;
    }
  }
  function apply(){
    nodes.forEach((matrix,j)=>matrix.fromArray(pose,j*16));
    root.updateMatrix();
    marker.setFromMatrixPosition(socket).applyMatrix4(root.matrix);
  }
  return {root,marker,sample,apply,clips,materials};
}

function character(body,tag,buffer,meshFor) {
  const {root,marker,materials,clips,sample,apply}=rig(body,tag,buffer,meshFor);
  let previous=0, motion=0;
  function update(actor,time,dt,reset){
    const moving=actor.walked>previous && dt>0;
    if(reset){previous=0;motion=0;}
    motion=clamp(motion+(moving?1:-1)*dt*9,0,1);
    previous=actor.walked;
    const mage=tag==='mage';
    root.position.set(actor.x,actor.lift||0,actor.z);
    root.rotation.set(0,Math.atan2(-actor.dir.x,-actor.dir.z),0);
    root.scale.setScalar(1);
    sample('idle',cycle(time/clips.idle.length));
    if(motion>0)sample('run',actor.walked/(clips.run.length*(mage?5.5:3.7))%1,motion);
    if(mage){
      if(actor.cast>0)sample('bolt',1-actor.cast/.265);
      if(actor.nova>0)sample('nova',1-actor.nova/.52);
      if(actor.dash>0)sample('dash',1-actor.dash/.19);
    }else{
      if(actor.wind>0)sample('warn',1-actor.wind/.72);
      if(actor.leap>=0)sample('leap',actor.leap);
      root.visible=actor.death<.62;
      const fall=clamp((actor.death-.05)/.57,0,1);
      root.position.y+=.19*sin(PI*clamp(fall*1.65,0,1))-.52*fall*fall;
      root.rotateX(-fall*.92);
    }
    for(const m of materials){
      const flash=clamp((actor.hurt-(mage?.82:.035))*(mage?12:10),0,1);
      m.emissive.setRGB(.42*flash,.83*flash,flash);
      if(m.userData.burn)m.userData.burn.value=clamp((actor.death-.1)/.52,0,1);
    }
    apply();
  }
  return {root,marker,update};
}

export async function court(canvas,pack,light){
  const renderer=new T.WebGLRenderer({canvas,antialias:true,alpha:false,powerPreference:'high-performance'});
  // Roll off bright limestone and gilding before the display conversion.
  renderer.toneMapping=T.ReinhardToneMapping;
  renderer.toneMappingExposure=1.24;
  renderer.shadowMap.enabled=true;
  renderer.shadowMap.type=T.PCFSoftShadowMap;
  const scene=new T.Scene();
  scene.background=new T.Color(0x283c44);
  const camera=new T.OrthographicCamera(-10,10,6,-6,.1,86);
  const sun=new T.DirectionalLight(sunColor,PI);
  sun.position.copy(sunDir).multiplyScalar(32);
  Object.assign(sun.shadow.camera,{left:-18,right:18,bottom:-18,top:18,near:1,far:65});
  sun.shadow.camera.updateProjectionMatrix();
  sun.shadow.mapSize.setScalar(light?1024:2048);
  sun.shadow.normalBias=.045;
  sun.shadow.bias=-.00048;
  sun.shadow.radius=2;
  sun.castShadow=true;
  const hemi=new T.HemisphereLight(new T.Color(.398,.484,.655),new T.Color(.286,.217,.180),PI);
  scene.add(sun,hemi);
  const tex={}, loader=new T.TextureLoader();
  const raw=unpack(pack.data);
  const reduced=light || renderer.capabilities.maxTextureSize<8192;
  const mageKey=pack.scene.mage.parts.find(s=>s.key).key;
  const keys=['_BaseMap','_EmissionMap','Ravine','Travertine'];
  for(const p of [...pack.scene.room,...pack.scene.mage.parts,...pack.scene.lion.parts]){
    if(p.key)keys.push(p.key);
    if(p.key && p.normal)keys.push(p.key+'-normal',p.key+'-metal');
  }
  await Promise.all([...new Set(keys)].map(async key=>{
    const t=await loader.loadAsync(pack.images[reduced && key===mageKey?'small':key]);
    if(!/-metal|-normal/.test(key))t.colorSpace=T.SRGBColorSpace;
    if(key.startsWith('_')){
      t.magFilter=t.minFilter=T.NearestFilter;t.generateMipmaps=false;
    }else{
      t.wrapS=t.wrapT=key==='Travertine'?T.MirroredRepeatWrapping:T.RepeatWrapping;
      t.anisotropy=Math.min(light?2:8,renderer.capabilities.getMaxAnisotropy());
    }
    tex[key]=t;
  }));
  const buffer=await raw;
  const geometries=pack.scene.meshes.map(g=>geometry(g,buffer));
  const materials=new Map(),focus=new V();
  function meshFor(p,actor){
    const key=p.key||p.material;
    if(!materials.has(key))materials.set(key,p.key?pbr(p,tex,actor):courtMaterial(p,tex,focus));
    const obj=p.bones?new T.SkinnedMesh(geometries[p.mesh],materials.get(key)):new T.Mesh(geometries[p.mesh],materials.get(key));
    obj.castShadow=p.shadow;obj.receiveShadow=true;obj.name=p.name;
    return obj;
  }
  const valley=new T.Mesh(new T.PlaneGeometry(125,125),new T.MeshBasicMaterial({map:tex.Ravine}));
  tex.Ravine.repeat.set(4,4);
  valley.rotation.x=-PI/2;valley.position.y=-8;scene.add(valley);
  for(const p of pack.scene.room){
    const mesh=meshFor(p);
    mesh.matrix.fromArray(p.matrix);mesh.matrixAutoUpdate=false;
    scene.add(mesh);
  }
  const mage=character(pack.scene.mage,'mage',buffer,meshFor);
  const lion=character(pack.scene.lion,'lion',buffer,meshFor);
  scene.add(mage.root,lion.root);
  const fx=createEffects(scene);
  const anchors={orb:mage.marker,flare:lion.marker};
  function pose(state,events,dt,reset=false){
    if(reset)fx.reset();
    focus.set(state.hero.x,1.36,state.hero.z);
    mage.update(state.hero,state.time,dt,reset);
    lion.update(state.lion,state.time,dt,reset);
    fx.update(state,events,dt,anchors);
  }
  function draw(view,nativeResolution=false){
    const w=canvas.clientWidth,h=canvas.clientHeight;
    if(!w||!h)return;
    // The benchmark renders one physical pixel per requested pixel, including
    // at resolutions above the interactive viewer's adaptive pixel budget.
    const scale=nativeResolution?1:Math.min(light?1:1.75,window.devicePixelRatio,Math.sqrt((light?1.25e6:3e6)/(w*h)));
    const W=Math.floor(w*scale),H=Math.floor(h*scale);
    if(canvas.width!==W||canvas.height!==H)renderer.setSize(W,H,false);
    const pitch=view.pitch*rad,yaw=view.yaw*rad, half=view.half;
    Object.assign(camera,{left:-half*w/h,right:half*w/h,top:half,bottom:-half});
    camera.position.set(-sin(yaw)*cos(pitch),sin(pitch),cos(yaw)*cos(pitch)).multiplyScalar(34);
    camera.position.add(new V(view.x,view.y,view.z));
    camera.lookAt(view.x,view.y,view.z);
    camera.updateProjectionMatrix();
    renderer.render(scene,camera);
  }
  function project(x,y,z){
    const v=new V(x,y,z).project(camera);
    return {x:(v.x+1)*canvas.clientWidth/2,y:(1-v.y)*canvas.clientHeight/2};
  }
  function plane(x,y){
    const rect=canvas.getBoundingClientRect();
    const ray=new T.Raycaster();
    ray.setFromCamera(new T.Vector2((x-rect.left)*2/rect.width-1,1-(y-rect.top)*2/rect.height),camera);
    return ray.ray.intersectPlane(new T.Plane(new V(0,1,0),0),new V());
  }
  return {draw,pose,plane,project,reduced,renderer};
}
