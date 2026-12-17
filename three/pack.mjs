// Build an offline pack. No CDN, HTTP fetch, Unity runtime or WebGL shader
// generator is needed to play. ImageMagick converts the source texture maps.
import { readFileSync, writeFileSync, mkdirSync, copyFileSync } from 'node:fs';
import { join, resolve, dirname } from 'node:path';
import { execFileSync } from 'node:child_process';
import { gzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
const here = dirname(fileURLToPath(import.meta.url));
if (!process.argv[3])throw new Error('Usage: node three/pack.mjs <export project> <Unity stills folder>');
const unity = resolve(process.argv[2]), source = join(unity,'Builds/ThreeSource');
const stills = resolve(process.argv[3]), cache = join(here,'.cache');
mkdirSync(cache, {recursive:true});
const scene=JSON.parse(readFileSync(join(source,'scene.json')));
const images={};
function image(key,file,opts=[],ext='webp'){
  const path=join(cache,key+'.'+ext);
  if (!opts.length) copyFileSync(file,path);
  else execFileSync('magick',[file,...opts,'-strip',path],{env:{...process.env,MAGICK_THREAD_LIMIT:'3',MAGICK_TMPDIR:cache}});
  images[key]='data:image/'+ext+';base64,'+readFileSync(path).toString('base64');
}
const rooms = new Map();
for (const surf of [...scene.room,...scene.mage.parts,...scene.lion.parts]){
  if(!surf.texture || surf.texture.endsWith('Travertine.png'))continue;
  if(!rooms.has(surf.texture)){
    const key='tex'+rooms.size, size=scene.lion.parts.includes(surf)?2048:1024;
    rooms.set(surf.texture,key);
    if(scene.mage.parts.includes(surf)){
      image(key,join(unity,surf.texture),['-sampling-factor','4:4:4','-quality','95'],'jpg');
      image('small',join(unity,surf.texture),['-resize','2048x','-quality','92']);
    } else {
      image(key,join(unity,surf.texture),['-resize',size+'x','-quality','94']);
      image(key+'-normal',join(unity,surf.normal),['-resize',size+'x','-quality','94']);
      // Unity stores metallic in R and smoothness in A. Pack G=roughness, B=metallic.
      image(key+'-metal',join(unity,surf.metal),['-resize',size+'x','-channel','RGBA','-separate','+channel',
        '-swap','0,2','-delete','0,1','(','-clone','1','-negate',')','-delete','1','-swap','0,1',
        '(','-clone','0','-fill','black','-colorize','100',')','-insert','0','-combine','-quality','88']);
    }
  }
  surf.key=rooms.get(surf.texture);
}
for(const k of ['_BaseMap','_EmissionMap'])image(k,join(source,k+'.png'),[],'png');
for(const k of ['Travertine','Ravine']) image(k,join(unity,'Assets/Resources/Sunfall',k+'.png'),['-quality','94']);
for (const v of JSON.parse(readFileSync(join(here,'views.json'))).views){
  image(v.id,join(stills,v.id+'.png'),['-quality','96']);
}
const data=gzipSync(readFileSync(join(source,'court.bin')),{level:8}).toString('base64');
writeFileSync(join(cache,'pack.json'),JSON.stringify({data,images,scene}));
console.log('Packed',scene.meshes.length,'geometries and',Object.keys(images).length,'images.');
