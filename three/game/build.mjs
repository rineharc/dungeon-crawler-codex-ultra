import { build } from 'esbuild';
import { mkdirSync, readFileSync,writeFileSync,statSync,existsSync,readdirSync,copyFileSync } from 'node:fs';
import { dirname,join,resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';

const run=promisify(execFile);
const here=dirname(fileURLToPath(import.meta.url));
process.chdir(join(here,'../..'));
const out='Builds/Starfall', assets=join(out,'content'), library='three/library';
const cache=resolve('three/.cache/game');
const src=file=>'Assets/Resources/'+file;
const read=path=>readFileSync(path,'utf8');
const manifest=JSON.parse(read(join(library,'library.json')));
for(const folder of [assets,cache])mkdirSync(folder,{recursive:true});
const newer=(path,source)=>existsSync(path)&&statSync(path).mtimeMs>=Math.max(statSync(source).mtimeMs,statSync('three/game/build.mjs').mtimeMs);
const data=(path,type)=>'data:'+type+';base64,'+readFileSync(path).toString('base64');
function emit(key,payload){
  // Locally opened games can load scripts alongside the HTML without file
  // fetch permissions. The browser releases each script once it is decoded.
  writeFileSync(join(assets,key+'.js'),'globalThis.starfallContent('+JSON.stringify(key)+','+JSON.stringify(payload)+');');
}
async function convert(name,input,args,format='webp'){
  const path=join(cache,name+'.'+format);
  if(!newer(path,input))await run('magick',[input,...args,'-strip',path],{
    env:{...process.env,MAGICK_THREAD_LIMIT:'2',MAGICK_TMPDIR:cache}
  });
  return data(path,'image/'+(format==='jpg'?'jpeg':format));
}
async function material(m,small){
  const name=m.name+(small?'-light':'');
  const sources=[m.base,m.normal,m.metal].filter(Boolean);
  if(sources.every(p=>newer(join(assets,name+'.js'),p)))return;
  const hero=m.size===8192;
  const size=small?(hero?2048:m.size/2):m.size;
  const resize=['-resize',size+'x>'];
  const color=hero&&!small?(m.base.endsWith('.jpg')?data(m.base,'image/jpeg'):
    await convert(name,m.base,['-sampling-factor','4:4:4','-quality','95'],'jpg')):
    await convert(name,m.base,[...resize,'-quality','94']);
  const maps={color};
  if(m.normal)maps.normal=await convert(name+'-n',m.normal,[...resize,'-quality','94']);
  // Transform the Unity R=metal and A=smoothness channels into Three G=roughness and B=metal.
  if(m.metal)maps.metal=await convert(name+'-m',m.metal,[...resize,'-channel','RGBA','-separate','+channel',
    '-swap','0,2','-delete','0,1','(','-clone','1','-negate',')','-delete','1','-swap','0,1',
    '(','-clone','0','-fill','black','-colorize','100',')','-insert','0','-combine','-quality','88']);
  emit(name,maps);
}
async function content(){
  for(const name of readdirSync(library).filter(n=>n.endsWith('.bin.gz'))){
    const key='geo-'+name.slice(0,-7),file=join(library,name);
    if(!newer(join(assets,key+'.js'),file))emit(key,readFileSync(file).toString('base64'));
  }
  const world={};
  for(const key of ['_BaseMap','_EmissionMap'])world[key]=data(join(library,key+'.png'),'image/png');
  for(const key of ['Travertine','Ravine'])world[key]=await convert(key,src('Sunfall/'+key+'.png'),['-quality','94']);
  emit('stone',world);
  for(const file of readdirSync(src('Audio')).filter(n=>n.endsWith('.wav'))){
    const key='sound-'+file.split('.')[0],path=src('Audio/'+file);
    if(!newer(join(assets,key+'.js'),path))emit(key,data(path,'audio/wav'));
  }
  const todo=manifest.maps.flatMap(m=>[()=>material(m,false),()=>material(m,true)]);
  await Promise.all(Array.from({length:3},async()=>{while(todo.length)await todo.shift()();}));
  console.log('Packed '+manifest.maps.length+' materials in both quality tiers');
}
async function client(){
  const css=read('three/game/ui.css');
  for(const name of ['FiraSans-Medium','LiberationSerif-Regular']){
    copyFileSync(src('Fonts/'+name+'.ttf'),join(assets,name+'.ttf'));
  }
  for(const [key,srcName] of [['title','Meridian'],['heroes','Heroes']]){
    const path=src('Sunfall/'+srcName+'.png');
    const target=join(assets,key+'.webp');
    if(!newer(target,path))await run('magick',[path,'-quality','96','-strip',target]);
  }
  const bundle=await build({absWorkingDir:process.cwd(),entryPoints:['three/game/main.js'],bundle:true,minify:true,format:'iife',target:'es2022',
    legalComments:'inline',outfile:join(out,'game.js'),metafile:true});
  const credits=['three/node_modules/three/LICENSE',src('Fonts/Liberation-LICENSE.txt'),src('Fonts/Fira-LICENSE.txt')].map(read);
  writeFileSync(join(out,'LICENSES.txt'),credits.join('\n'));
  const html=`<!doctype html>
<html lang="en"><head><meta charset="utf-8">
<title>Starfall · The Sunken Court</title>
<meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1,user-scalable=no,viewport-fit=cover">
<meta name="theme-color" content="#0b191e"><link rel="icon" href="data:,">
<style>
@font-face{font-family:Fira;src:url("content/FiraSans-Medium.ttf");font-weight:100 900;font-display:swap}
@font-face{font-family:SerifSun;src:url("content/LiberationSerif-Regular.ttf");font-display:swap}
${css}
</style></head><body>
<canvas id="world" aria-label="The Sunken Court"></canvas><div id="ui"></div>
<noscript>Enable JavaScript to play Starfall.</noscript><script src="game.js"></script></body></html>`;
  writeFileSync(join(out,'index.html'),html);
  console.log('Built '+join(out,'index.html')+' from '+Object.keys(bundle.metafile.inputs).length+' modules');
}
if(!process.argv.includes('--client-only'))await content();
if(!process.argv.includes('--assets-only'))await client();
