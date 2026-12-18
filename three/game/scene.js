import * as T from 'three';

const {clamp}=T.MathUtils, V=T.Vector3;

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

// Cut a soft-edged window through foreground stone and textured scenery.
// Keep the paving intact so the player can read attack lanes underfoot.
const revealHero=`
  if(delta.z>.16 && vStage.y>.18){
    vec2 q=(mat3(viewMatrix)*delta).xy/vec2(1.18,1.52);
    if(smoothstep(.5,1.2,dot(q,q)) < fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.005837)))))discard;
  }
`;

// Blend world-space stone grain with the baked slab tint, vertex occlusion
// and enamel palette. Three supplies skinning, light visibility and PCF.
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
        ${revealHero}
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

export function pbr(part,tex,actor,focus) {
  const enemy=actor==='warden'||actor?.startsWith('foe');
  const key=part.key, metal=tex[key+'-metal'];
  const m=new T.MeshStandardMaterial({
    map:tex[key],normalMap:tex[key+'-normal']||null,roughnessMap:metal||null,metalnessMap:metal||null,
    roughness:metal?.96:.88,metalness:metal?.88:0,side:T.DoubleSide,
    color:enemy?new T.Color(1.72,1.53,1.39):
      actor==='mage'?new T.Color(1.77,1.59,1.42):actor?new T.Color(1.68,1.54,1.36):new T.Color(1,1,1)
  });
  if(!actor){
    m.onBeforeCompile=s=>{
      s.uniforms.focus={value:focus};
      s.vertexShader='varying vec3 vStage;\n'+s.vertexShader.replace('#include <project_vertex>',`
        #include <project_vertex>
        vStage=(modelMatrix*vec4(transformed,1.)).xyz;`);
      s.fragmentShader='varying vec3 vStage; uniform vec3 focus;\n'+s.fragmentShader.replace('#include <clipping_planes_fragment>',`
        #include <clipping_planes_fragment>
        vec3 delta=vStage-focus;
        ${revealHero}`);
    };
  }else if(enemy){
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
