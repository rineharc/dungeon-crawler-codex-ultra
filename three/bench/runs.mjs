// This runs on the private display managed by linux.sh.
import {spawnSync} from 'node:child_process';
import {readFileSync, writeFileSync, copyFileSync, mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
import assert from 'node:assert/strict';
import {cpus,platform} from 'node:os';

const here=fileURLToPath(new URL('.',import.meta.url));
const [output, w, h, pace]=process.argv.slice(2);
const width=+w,height=+h;
const targetFps=Number(pace || 0);
const warmup=targetFps?2:10,cycles=targetFps?8:32,frames=84;
const log=line=>{
  console.log(line);
  writeFileSync(join(output,'progress.log'),line+'\n',{flag:'a'});
};
for(let run=1;run<=(targetFps?2:5);run++){
  const order=(run+(height===1080?0:1))%2?['unity','three']:['three','unity'];
  for(const [i,engine] of order.entries()){
    const id=(targetFps?'paced-':'')+[height,run,engine].join('-');
    const dir=join(output,id);
    mkdirSync(dir);
    const config={width,height,warmup,cycles,frames,targetFps,capture:!targetFps && run===1};
    writeFileSync(join(dir,'bench.json'),JSON.stringify(config));
    copyFileSync(join(here,'../views.json'),join(dir,'views.json'));
    const result=spawnSync('bash',[join(here,'one.sh'),engine,w,h],{
      cwd:dir,timeout:120000,stdio:'inherit'
    });
    if(result.error)throw result.error;
    assert.equal(result.status,0,id+' exited abnormally');
    const data=JSON.parse(readFileSync(join(dir,engine+'.json'),'utf8'));
    const {ms,renderer}=data;
    if(engine==='unity'){
      assert((data.targetFps||0)===targetFps);
      const spec={platform:platform(),cpu:cpus()[0].model.trim(),gpu:renderer.split('/')[0],driver:data.driver};
      writeFileSync(join(output,'system.json'),JSON.stringify(spec));
    }
    assert(data.width===width && data.height===height && !data.offscreen,'Viewport mismatch');
    assert(data.heroMap===8192 && data.shadowSize===2048,'Graphics quality mismatch');
    assert(!/llvmpipe|lavapipe|swiftshader|software/i.test(renderer),'Software renderer');
    assert(ms.length===cycles*frames && ms.every(n=>n>0),'Incomplete timing data');
    const elapsed=ms.reduce((s,n)=>s+n,0);
    if(engine==='three')assert(data.drainMs<elapsed*.03,'Excessive outstanding GPU work');
    const fps=1000*ms.length/elapsed;
    const p95=[...ms].sort((a,b)=>a-b)[Math.ceil(.95*ms.length)-1];
    writeFileSync(join(output,id+'.json'),JSON.stringify({...data,order:i+1}));
    if(config.capture && height===1080)copyFileSync(join(dir,engine+'.png'),join(output,engine+'.png'));
    log(id+'  '+fps.toFixed(1)+' fps  p95 '+p95.toFixed(2)+' ms  '+renderer);
  }
}
writeFileSync(join(output,(targetFps?'paced-':'')+h+'.complete'),'ok\n');
