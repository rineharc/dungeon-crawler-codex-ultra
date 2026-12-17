// Launch Chromium with a disposable profile. Serve only the benchmark files
// on a random loopback port. Browser startup and texture uploads aren't timed.
import { build } from 'esbuild';
import { createServer } from 'node:http';
import { spawn } from 'node:child_process';
import { readFileSync, writeFileSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { once } from 'node:events';

const config=readFileSync('bench.json');
const {width,height,targetFps}=JSON.parse(config);
const script=await build({entryPoints:[new URL('browser.js',import.meta.url).pathname],minify:true,
  bundle:true,write:false,format:'iife',target:'es2022'});
const files=new Map([
  ['/',['text/html','<!doctype html><title>Starfall benchmark</title><style>body{margin:0;overflow:hidden}</style><canvas></canvas><script src="app.js"></script>']],
  ['/bench.json',['application/json',config]],
  ['/app.js',['application/javascript',script.outputFiles[0].contents]],
  ['/pack.json',['application/json',readFileSync(new URL('../.cache/pack.json',import.meta.url))]]
]);
let browser;
const profile=mkdtempSync(join(tmpdir(),'starfall-bench-'));
let fail, finish;
const completion=new Promise((resolve,reject)=>{finish=resolve;fail=reject;});
const server=createServer(async(req,res)=>{
  res.setHeader('Cross-Origin-Opener-Policy','same-origin');
  res.setHeader('Cross-Origin-Embedder-Policy','require-corp');
  res.setHeader('Cache-Control','no-store');
  if(req.headers.host!==server.address().address+':'+server.address().port){
    res.writeHead(403).end();return;
  }
  const file=files.get(req.url);
  if(req.method==='GET' && file){
    res.setHeader('Content-Type',file[0]);res.end(file[1]);return;
  }
  if(req.method!=='POST'||req.headers.origin!=='http://'+req.headers.host||
     !['/done','/picture','/error'].includes(req.url)){
    res.writeHead(404).end();return;
  }
  try{
    const chunks=[];
    let size=0;
    for await (const part of req){
      size+=part.length;
      if(size>32*1024*1024)throw Error('Unexpected result size');
      chunks.push(part);
    }
    const body=Buffer.concat(chunks);
    if(req.url==='/error')throw Error(body.toString().slice(0,1000));
    res.writeHead(200).end();
    if(req.url==='/picture')writeFileSync('three.png',body);
    else{
      const result=JSON.parse(body);
      console.log('Three.js',result.renderer,result.width,result.height,result.ms.length,'frames');
      writeFileSync('three.json',body);
      finish();
    }
  }catch(e){res.end();fail(e);}
});
try{
  server.listen(0,'127.0.0.1');
  await once(server,'listening');
  const url='http://127.0.0.1:'+server.address().port+'/';
  browser=spawn(process.env.CHROMIUM || 'chromium',[
    '--user-data-dir='+profile,'--no-first-run','--no-default-browser-check','--disable-background-networking',
    '--disable-extensions','--disable-component-update','--disable-sync','--mute-audio','--disable-default-apps',
    '--proxy-server=http://127.0.0.1:9','--proxy-bypass-list=127.0.0.1;localhost',
    '--ozone-platform=x11','--enable-gpu','--use-gl=angle','--use-angle=gl',
    ...targetFps?[]:['--disable-frame-rate-limit','--disable-gpu-vsync'],
    '--force-device-scale-factor=1',
    '--window-size='+width+','+(height+56),'--kiosk','--app='+url
  ],{stdio:'inherit'});
  browser.on('error',fail);
  browser.on('exit',code=>fail(Error('Browser exited with code '+code)));
  const timer=setTimeout(()=>fail(Error('Browser timeout')),90000);
  timer.unref();
  await completion;
}finally{
  server.close();
  server.closeAllConnections();
  if(browser?.pid && browser.exitCode===null && !browser.signalCode){
    const exit=once(browser,'exit');
    browser.kill('SIGTERM');
    await exit;
  }
  rmSync(profile,{recursive:true,force:true,maxRetries:3});
}
