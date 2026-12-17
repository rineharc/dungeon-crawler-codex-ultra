// Bake only the portable mesh/pose data and two tiny procedural palette maps.
// All the large texture maps and audio are read straight from Assets at build time.
import {readFileSync, writeFileSync, mkdirSync, copyFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
import {gzipSync} from 'node:zlib';
const source=process.argv[2];
if(!source)throw Error('Pass the COURT_OUTPUT directory to library.mjs');
const out=fileURLToPath(new URL('../library/',import.meta.url));
mkdirSync(out,{recursive:true});
const {meshes,library}=JSON.parse(readFileSync(join(source,'game.json')));
const file=readFileSync(join(source,'game.bin'));
const entries={};
const maps=[];
const names=new Map();
for(const entry of library){
  const {key,parts,channels,clips,stride,walkStride}=entry;
  if(entries[key])throw Error('Duplicate model '+key);
  const group=entries[key]={parts};
  if(channels)Object.assign(group,{channels,clips,stride,walkStride});
  for(const p of parts){
    if(p.texture && p.texture.startsWith('Assets/') && !p.texture.endsWith('/Travertine.png')){
      if(!names.has(p.texture)){
        const name='map'+maps.length;
        names.set(p.texture,name);
        const hero=['mage','warrior','archer'].includes(key);
        const size=hero?8192:/^(foe|warden|Seal|Portal|Blessing|Healing)/.test(key)?2048:1024;
        maps.push({name,base:p.texture,normal:p.normal,metal:p.metal,size});
      }
      p.key=names.get(p.texture);
    }
    for(const field of ['shader','texture','normal','metal'])delete p[field];
    if(channels)delete p.matrix;
    else {delete p.first; delete p.bones;}
  }
}
for(const name of ['_BaseMap','_EmissionMap'])copyFileSync(join(source,name+'.png'),join(out,name+'.png'));
// Each run can load only its chosen hero, enemies and room designs. Reused
// meshes live once in a shared chunk. Offsets in each chunk stay 4-byte aligned.
const chunks=new Map();
function append(key,start,end){
  if(!chunks.has(key))chunks.set(key,{bytes:0,chunks:[]});
  const bundle=chunks.get(key);
  const delta=bundle.bytes-start;
  bundle.chunks.push(file.subarray(start,end));
  bundle.bytes+=end-start;
  return delta;
}
for(const [i,g] of meshes.entries()){
  const owners=Object.keys(entries).filter(k=>entries[k].parts.some(p=>p.mesh===i));
  g.bundle=owners.length===1?owners[0]:'shared';
  const delta=append(g.bundle,g.position,g.index+g.indices*4);
  for(const field of ['position','normal','uv','uv2','color','joints','weights','index']){
    if(g[field]>=0)g[field]+=delta;
  }
}
for(const [key,entry] of Object.entries(entries)){
  for(const c of entry.clips??[]){
    c.first+=append(key,c.first,c.first+c.count*entry.channels*64);
  }
}
let size=0;
for(const [key,bundle] of chunks){
  const data=gzipSync(Buffer.concat(bundle.chunks),{level:8});
  size+=data.length;
  writeFileSync(join(out,key+'.bin.gz'),data);
}
writeFileSync(join(out,'library.json'),JSON.stringify({meshes,maps,entries}));
console.log('Packed',Object.keys(entries).length,'models,',maps.length,'texture sets and',meshes.length,'geometries into', (size/1048576).toFixed(1),'MiB');
