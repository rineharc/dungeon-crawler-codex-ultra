import { REVISION } from 'three';
import { court } from '../src/scene.js';
import { createDuel, stepDuel } from '../src/duel.js';
import { views } from '../views.json';

const json = path => fetch(path).then(r=>r.json());
const post = (path, body) => fetch(path,{method:'POST',body});
const fail = e => post('error', String(e?.stack ?? e));
window.addEventListener('error', e=>fail(e.error || e.message));
window.addEventListener('unhandledrejection', e=>fail(e.reason));

async function run() {
  const {width,height,frames,warmup,cycles,capture,targetFps=0}=await json('bench.json');
  const canvas=document.querySelector('canvas');
  canvas.style.width=width+'px';
  canvas.style.height=height+'px';
  const room=await court(canvas,await json('pack.json'),false);
  const camera=views.find(v=>v.id==='court');
  const gl=room.renderer.getContext();
  const ext=gl.getExtension('WEBGL_debug_renderer_info');
  const renderer=ext?gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):gl.getParameter(gl.RENDERER);
  if(room.reduced || /swiftshader|llvmpipe|lavapipe|software/i.test(renderer))
    throw Error('Hardware acceleration and detailed textures required. Renderer was '+renderer);
  const ms=new Float64Array(cycles*frames);
  let i=0, last, duel, drainMs=0;
  const start=warmup*frames, end=start+ms.length;
  const dt=1/24;
  function frame(){
    const now=performance.now();
    if(i>start)ms[i-start-1]=now-last;
    last=now;
    if(gl.isContextLost() || document.hidden)throw Error('Graphics context or page visibility lost');
    if(i===end){
      const data={
        width:gl.drawingBufferWidth,height:gl.drawingBufferHeight,
        renderer, api:gl.getParameter(gl.VERSION),version:'Three.js r'+REVISION,
        browser:navigator.userAgent, viewport:[innerWidth,innerHeight],scale:devicePixelRatio,
        msaa:gl.getParameter(gl.SAMPLES),quality:'Detailed',heroMap:8192,shadowSize:2048,
        camera:camera.id,cycles,warmup,frames,drainMs,targetFps,ms:Array.from(ms)
      };
      if(data.width!==width||data.height!==height||innerWidth<width||innerHeight<height)
        throw Error('Incomplete viewport or wrong resolution '+JSON.stringify({...data,ms:undefined}));
      post('done',JSON.stringify(data));
      return;
    }
    if(i%frames===0){
      duel=createDuel(true);
      room.pose(duel,[],0,true);
    }
    const events=stepDuel(duel,{},dt);
    room.pose(duel,events,dt);
    room.draw(camera,true);
    i++;
    if(i===end && !targetFps){
      // Require completion of the GPU queue once, inside the last interval.
      // Synchronizing every frame would destroy normal CPU/GPU overlap.
      const before=performance.now();
      const pixel=new Uint8Array(4);
      gl.readPixels(width/2,height/2,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
      drainMs=performance.now()-before;
      if(!pixel[3] || gl.getError()!==gl.NO_ERROR)throw Error('Final WebGL readback failed');
    }
    if(capture && i===9){
      // Image encoding stays outside the timed section.
      canvas.toBlob(async blob=>{
        await post('picture',blob);
        requestAnimationFrame(frame);
      });
    }else requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
}
run().catch(fail);
