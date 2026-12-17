import * as T from 'three';
import {geometry, unpack} from '../src/scene.js';
import {meshes, entries} from '../library/library.json';
import {foeKey} from './actor.js';

const waiting=new Map();
globalThis.starfallContent=(key,data)=>waiting.get(key)?.deliver(data);
export function content(key){
  if(waiting.has(key))return waiting.get(key).promise;
  const script=document.createElement('script');
  const item={};
  waiting.set(key,item);
  item.promise=new Promise((resolve,reject)=>{
    function finish(){script.remove();waiting.delete(key);}
    item.deliver=data=>{finish();resolve(data);};
    script.onerror=()=>{finish();reject(new Error('Missing game content: '+key+'. Reopen the game alongside its content folder.'));};
    script.src='content/'+key+'.js';
    document.head.append(script);
  });
  return item.promise;
}

export const relicKey={switch:'Seal',exit:'Portal',upgrade:'Blessing',heal:'Healing'};

// Decode the distinct texture sets and geometry chunks used by this course.
// Reuse them on retries and release stale GPU resources when changing courses.
export function library(renderer){
  const buffers=new Map(), geo=new Map(), tex={}, loaded=new Map();
  let light;
  function remove(key){
    for(const name of loaded.get(key)){tex[name].dispose();delete tex[name];}
    loaded.delete(key);
  }
  async function load(key){
    const values=await content(key==='stone'?key:key+(light?'-light':''));
    const loadedKeys=[];
    await Promise.all(Object.entries(values).map(async ([slot,url])=>{
      const name=key==='stone'?slot:slot==='color'?key:key+'-'+slot;
      const image=new Image();
      image.src=url;
      await image.decode();
      const texture=new T.Texture(image);
      if(slot!=='normal'&&slot!=='metal')texture.colorSpace=T.SRGBColorSpace;
      if(name.startsWith('_')){
        texture.magFilter=texture.minFilter=T.NearestFilter;
        texture.generateMipmaps=false;
      }else{
        texture.wrapS=texture.wrapT=name==='Travertine'?T.MirroredRepeatWrapping:T.RepeatWrapping;
        texture.anisotropy=Math.min(light?2:8,renderer.capabilities.getMaxAnisotropy());
      }
      texture.needsUpdate=true;
      // Decode alone doesn't populate WebGL. Upload while the decoded pixels
      // are still resident, before this prop or guardian can enter the view.
      renderer.initTexture(texture);
      tex[name]=texture;
      loadedKeys.push(name);
    }));
    loaded.set(key,loadedKeys);
  }
  async function prepare(t,reduced,progress){
    const keys=new Set([t.hero.model,'cap','gallery']);
    t.map.rooms.forEach(r=>keys.add('room-'+r.id));
    t.gates.forEach((_,i)=>keys.add('gate'+i));
    t.map.markers.forEach(m=>{if(relicKey[m.kind])keys.add(relicKey[m.kind]);});
    t.foes.forEach(e=>keys.add(foeKey(e)));
    t.objects.forEach(o=>keys.add('object'+o.id));
    const bundles=new Set(),textures=new Set(['stone']),ids=new Set();
    for(const key of keys)for(const p of entries[key].parts){
      ids.add(p.mesh);
      bundles.add(meshes[p.mesh].bundle);
      if(p.key)textures.add(p.key);
    }
    for(const key of loaded.keys())if(reduced!==light||!textures.has(key))remove(key);
    for(const [id,mesh] of geo)if(!ids.has(id)){mesh.dispose();geo.delete(id);}
    for(const key of buffers.keys())if(!bundles.has(key))buffers.delete(key);
    light=reduced;
    const jobs=[];
    for(const key of bundles)if(!buffers.has(key))
      jobs.push(async()=>buffers.set(key,await unpack(await content('geo-'+key))));
    for(const key of textures)if(!loaded.has(key))jobs.push(()=>load(key));
    let done=0;
    const count=jobs.length;
    await Promise.all(Array.from({length:4},async()=>{
      while(jobs.length){await jobs.shift()();progress(++done/count);}
    }));
    for(const id of ids)if(!geo.has(id)){
      const g=meshes[id];
      const mesh=geometry(g,buffers.get(g.bundle));
      if(!mesh.hasAttribute('skinIndex'))mesh.computeBoundingSphere();
      geo.set(id,mesh);
    }
  }
  return {prepare,tex,geo,buffers,entries};
}
