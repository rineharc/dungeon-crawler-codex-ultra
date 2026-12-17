// node three/bench/report.mjs <directory of HEIGHT-RUN-(unity|three).json> <report.html>
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import assert from 'node:assert/strict';

const [dir, destination] = process.argv.slice(2);
if (!dir || !destination) throw Error('Usage: node three/bench/report.mjs <results> <report.html>');

const engines = ['unity', 'three'];
const system=existsSync(join(dir,'system.json')) ? JSON.parse(readFileSync(join(dir,'system.json'))) : {};
const label = {unity:'Unity', three:'Three.js'};
const number = new Intl.NumberFormat('en-US');
const escape = value => String(value).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
function median(values) {
  values.sort((a,b) => a-b);
  return (values[(values.length-1)>>1] + values[values.length>>1]) / 2;
}

// Use whole runs for both headline statistics. The trace separately pools the
// same replay step across cycles, so short, isolated stalls won't skew its shape.
const groups = new Map();
for (const file of readdirSync(dir)) {
  const match = /^(\d+)-(\d+)-(unity|three)\.json$/.exec(file);
  if (!match) continue;
  const [,key,id,engine] = match;
  const raw = JSON.parse(readFileSync(join(dir,file), 'utf8'));
  const {ms,width,height,frames,cycles,warmup} = raw;
  assert(height === +key && width > 0, 'Unexpected resolution in '+file);
  assert(Number.isInteger(frames) && frames > 1 && cycles > 0 && ms.length === frames*cycles, 'Incomplete timing data in '+file);
  assert(ms.every(t=>Number.isFinite(t) && t>0), 'Invalid frame interval in '+file);
  const config = {width,height,frames,cycles,warmup};
  if (!groups.has(key)) groups.set(key,{config, unity:[], three:[]});
  const group = groups.get(key);
  assert.deepEqual(config,group.config,'Mixed benchmark settings in '+file);
  const sorted = [...ms].sort((a,b)=>a-b);
  const fps = 1000*ms.length/ms.reduce((sum,t)=>sum+t,0);
  const p95 = sorted[Math.ceil(.95*ms.length)-1];
  const p99 = sorted[Math.ceil(.99*ms.length)-1];
  group[engine].push({id:+id,fps,p95,p99,raw});
}
assert(groups.size, 'No benchmark results found');
const sets = [...groups.values()].sort((a,b)=>a.config.height-b.config.height);
for (const group of sets) {
  for (const e of engines) group[e].sort((a,b)=>a.id-b.id);
  assert.deepEqual(group.unity.map(r=>r.id), group.three.map(r=>r.id), 'Need matched Unity and Three.js runs');
  const {frames}=group.config;
  for (const e of engines) {
    const samples = Array.from({length:frames}, ()=>[]);
    for (const {raw} of group[e]) raw.ms.forEach((t,i)=>samples[i%frames].push(t));
    group[e] = {
      runs:group[e], fps:median(group[e].map(r=>r.fps)), p95:median(group[e].map(r=>r.p95)),
      p99:median(group[e].map(r=>r.p99)), trace:samples.map(median), info:group[e][0].raw
    };
  }
}

function bars(group,stat,title,unit,guide) {
  const max = Math.max(...engines.map(e=>group[e][stat]));
  return `<section><h2>${title}</h2><p>${guide}</p>${engines.map(e=>{
    const value=group[e][stat];
    return `<div class="metric ${e}"><b>${label[e]}</b><span>${value.toFixed(stat==='fps'?1:2)} <small>${unit}</small></span>
      <div class="rail"><i style="width:${100*value/max}%"></i></div></div>`;
  }).join('')}</section>`;
}

function chart(group) {
  const n = group.config.frames;
  const top = Math.ceil(Math.max(...engines.flatMap(e=>group[e].trace))*1.1);
  const path = e => group[e].trace.map((t,i) => `${1000*i/(n-1)},${120*(1-t/top)}`).join(' ');
  const data = engines.map(e=>group[e].trace.map(t=>t.toFixed(2)));
  return `<section class="trace">
    <div class="row"><h2>Frame time through the duel</h2>
      <div class="readout"><span class="index"></span><b class="unity"></b><b class="three"></b></div>
    </div>
    <p>Each point shows the median at that step across all recorded replays. Trace the lines with your pointer or arrow keys.</p>
    <div class="plot" tabindex="0" role="slider" aria-label="Replay frame" aria-valuemin="1" aria-valuemax="${n}" data-points='${JSON.stringify(data)}'>
      <span style="top:0">${top} ms</span><span style="top:50%">${top/2}</span><span style="top:100%">0</span>
      <svg aria-hidden="true" viewBox="0 0 1000 120" preserveAspectRatio="none">
        <path d="M0 0H1000 M0 60H1000 M0 120H1000" stroke="var(--line)"/>
        ${engines.map(e=>`<polyline class="${e}" points="${path(e)}"/>`).join('')}
      </svg>
      <i></i>
    </div>
    <div class="ticks"><span>Frame 1</span><span>Frame ${n}</span></div>
  </section>`;
}

function panel(group,i) {
  const {width,height,frames,cycles,warmup} = group.config;
  const count=group.unity.runs.length;
  const high=group.unity.fps>=group.three.fps?'unity':'three', low=high==='unity'?'three':'unity';
  const gap=(group[high].fps/group[low].fps-1)*100;
  const takeaway = gap<1 ? 'The two frame rates are within 1%.' :
    `<b class="${high}">${label[high]}</b> delivered ${(gap/100+1).toFixed(2)}× the median uncapped frame rate of ${label[low]}.`;
  const rows=group.unity.runs.map(({id},idx)=>`<tr><th>${id}</th>${engines.map(e=>{
    const r=group[e].runs[idx];
    return `<td>${r.fps.toFixed(1)}</td><td>${r.p95.toFixed(2)}</td><td>${r.p99.toFixed(2)}</td>`;
  }).join('')}</tr>`).join('');
  const info=engines.map(e=>{
    const {api,renderer,version,msaa,cameraAA,post,shadowSize,heroMap,offscreen} = group[e].info;
    const details = [version,api,renderer,msaa>1 && msaa+'× MSAA',cameraAA && cameraAA!=='None' && cameraAA,
      post && 'Post-processing',shadowSize && shadowSize+' px shadows',heroMap && heroMap+' px Mage texture',
      offscreen && 'Offscreen target'];
    return `<p><b class="${e}">${label[e]}</b> ${details.filter(Boolean).map(escape).join(' · ')}</p>`;
  }).join('');
  return `<article id="panel-${i}" ${i?'hidden':''}>
    <div class="summary" aria-live="polite"><strong>${takeaway}</strong>
      <span>${width} × ${height} · ${count} run${count===1?'':'s'} per engine · ${number.format(count*cycles*frames)} frames each</span>
    </div>
    <div class="comparison">
      ${bars(group,'fps','Uncapped frame rate','FPS','Higher is better')}
      ${bars(group,'p95','P95 frame time','ms','95% of intervals fall below this time')}
      ${bars(group,'p99','P99 frame time','ms','99% of intervals fall below this time')}
    </div>
    ${chart(group)}
    <details><summary>Individual runs &amp; test setup</summary>
      <table>
        <thead><tr><th rowspan="2">Run</th><th colspan="3" class="unity">Unity</th><th colspan="3" class="three">Three.js</th></tr>
        <tr><th>FPS</th><th>P95</th><th>P99</th><th>FPS</th><th>P95</th><th>P99</th></tr></thead>
        <tbody>${rows}</tbody>
      </table>
      <p>Each run skips ${warmup} warmup loops and records ${cycles} loops of ${frames} frames. A frame advances the simulation by 1/24 second. The replay runs uncapped, with the camera fixed and the HUD hidden.</p>
      <p>FPS divides the number of frames by elapsed wall time. P95 and P99 are nearest-rank percentiles of the frame intervals in milliseconds. The headline values are the medians of the run results. The timing includes simulation, rendering and frame scheduling.</p>
      <p>Unity measures player-loop intervals. Three.js measures browser animation callbacks and includes a final GPU readback in the last interval. Both count rendered work. The display may present fewer frames. These numbers exclude loading and do not measure input latency.</p>
      ${info}
    </details>
  </article>`;
}

function pacedPanel(){
  const files=readdirSync(dir).filter(f=>/^paced-1440-\d+-(unity|three)\.json$/.test(f)).sort();
  if(!files.length)return '';
  let n=0;
  const summary=engines.map(e=>{
    const ids=files.filter(f=>f.endsWith('-'+e+'.json'));
    assert(ids.length && ids.length*2===files.length,'Incomplete 60 Hz runs');
    const results=ids.map(f=>{
      const data=JSON.parse(readFileSync(join(dir,f),'utf8'));
      assert(data.targetFps===60 && data.height===1440 && data.width===2560);
      const ms=data.ms.sort((a,b)=>a-b);
      assert(ms.length===data.frames*data.cycles && ms.every(t=>Number.isFinite(t)&&t>0));
      n+=ms.length;
      return [1000*ms.length/ms.reduce((s,v)=>s+v,0),ms[Math.ceil(.95*ms.length)-1],ms[Math.ceil(.99*ms.length)-1]];
    });
    const cells=results[0].map((_,k)=>median(results.map(row=>row[k])).toFixed(k?2:1));
    return `<tr><th class="${e}">${label[e]}</th><td>${cells[0]}</td><td>${cells[1]} ms</td><td>${cells[2]} ms</td></tr>`;
  });
  return `<section class="pace">
    <h2>1440p at the game’s 60 FPS target</h2>
    <p>Unity kept the game’s 60 FPS cap. Three.js followed the browser’s animation clock on a 60 Hz virtual display. At this pace a frame normally takes 16.67 ms.</p>
    <table><thead><tr><th>Renderer</th><th>FPS</th><th>P95</th><th>P99</th></tr></thead><tbody>${summary.join('')}</tbody></table>
    <p>Median of ${files.length/2} runs per renderer · ${number.format(n/2)} measured intervals each · These intervals include time waiting for the next frame.</p>
  </section>`;
}


function captures() {
  if (!engines.every(e=>existsSync(join(dir,e+'.png')))) return '';
  return `<details><summary>Compare the 1080p warmup captures</summary><div class="captures">${engines.map(e=>{
    const image=execFileSync('magick',[join(dir,e+'.png'),'-resize','960x540>','-strip','-quality','89','jpg:-']);
    return `<figure><figcaption class="${e}">${label[e]}</figcaption><img alt="${label[e]} in the Arcade" src="data:image/jpeg;base64,${image.toString('base64')}"></figure>`;
  }).join('')}</div></details>`;
}

const controls = sets.map(({config},i)=>`<button aria-pressed="${i===0}" aria-controls="panel-${i}">${config.height}p</button>`).join('');
const html = `<!doctype html>
<html lang="en">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Starfall · The Sunken Court performance comparison</title>
<style>
*{box-sizing:border-box}
:root{color-scheme:dark;--gold:#f1c17d;--aqua:#89e7dc;--line:#31474b;--dim:#b2c2c1;--cream:#fff4dc}
body{margin:0;color:var(--cream);font:15px/1.5 system-ui,sans-serif;font-variant-numeric:tabular-nums;background:linear-gradient(150deg,#11282e,#0b191e 35%) #0b191e fixed}
main{width:min(92%,1030px);margin:auto;padding:30px 0 50px}
h1,h2,p,figure{margin:0}
h1,h2{font:normal 24px/1.25 Georgia,serif}
h1{font-size:clamp(32px,4vw,46px)}
header,.row,.summary,.ticks,.readout{display:flex;align-items:center;justify-content:space-between;gap:8px 18px;flex-wrap:wrap}
header{margin:4px 0 20px}
.brand{color:var(--gold);letter-spacing:.2em;font-size:11px;text-transform:uppercase}
p,small,.summary span,.ticks,.readout,footer{font-size:14px;color:var(--dim)}
nav{border-radius:6px;background:#0b171b;padding:3px;border:1px solid var(--line)}
button{font:inherit;padding:7px 18px;color:var(--cream);background:none;cursor:pointer;border:none;border-radius:4px}
button[aria-pressed=true]{color:#291d0d;background:var(--gold)}
:focus-visible{outline:2px solid var(--aqua);outline-offset:4px}
.summary{border-block:1px solid var(--line);padding:15px 0}
.summary strong{font-weight:500;font-size:17px}
.unity{color:var(--gold)}.three{color:var(--aqua)}
.comparison,.captures{display:grid;gap:4%}.comparison{grid-template-columns:repeat(3,1fr)}.captures{grid-template-columns:1fr 1fr}
section{padding:22px 0 25px}
.metric{display:grid;align-items:baseline;grid-template-columns:1fr auto;row-gap:3px;margin-top:11px}
.metric span{font-size:23px;color:var(--cream)}
.rail{grid-column:1/-1;background:#273c40;border-radius:2px}
.rail i{display:block;height:9px;background:currentColor;border-radius:2px}
.trace,details,footer{border-top:1px solid var(--line)}
.trace p{margin-top:4px}
.plot,.ticks{margin-left:54px}
.plot{margin-top:24px;height:124px;position:relative;cursor:crosshair;touch-action:pan-y}
.plot svg{width:100%;height:100%;display:block}
polyline{fill:none;stroke:currentColor;stroke-width:2.25;vector-effect:non-scaling-stroke;stroke-linejoin:round}
.plot span{position:absolute;right:calc(100% + 10px);transform:translateY(-50%);white-space:nowrap;color:var(--dim);font-size:12px}
.plot i{position:absolute;top:0;bottom:0;border-left:1px dashed #fff4dc9c}
.ticks{font-size:12px;margin-top:8px}
summary{padding:14px 0;cursor:pointer;color:var(--gold)}
details{padding-bottom:2px}
details p,footer{margin-bottom:14px}
details p{overflow-wrap:anywhere}
table{width:100%;border-collapse:collapse;text-align:center;margin-bottom:20px;font-size:14px}
th,td{padding:5px;border-bottom:1px solid var(--line)}
thead tr+tr{color:var(--dim);font-size:12px}
.pace{border-bottom:1px solid var(--line)}.pace table{margin:10px 0}.pace p{margin-top:6px}
.captures{gap:16px}
img{width:100%;display:block;border-radius:4px;margin:5px 0 16px}
footer{padding-top:16px}
@media(max-width:710px){
  main{padding-top:20px}
  .comparison,.captures{grid-template-columns:1fr;gap:0}
  section{padding:16px 0}
  .comparison section+section{border-top:1px solid var(--line)}
  .comparison,.captures{gap:0}
  .metric{margin-top:5px}
  .metric span{font-size:20px}
  .readout,table{font-size:12px}
  .readout{gap:4px 9px}
  th,td{padding:5px 2px}
  h2{font-size:21px}
  header{margin-bottom:14px;gap:14px}
}
</style>
<main>
  <div class="brand">Starfall &nbsp; / &nbsp; Performance</div>
  <header>
    <div><h1>The Sunken Court</h1><p>Arcade · Seed 42 · Eclipse Mage vs. Sunfang Lion</p></div>
    <nav aria-label="Resolution">${controls}</nav>
  </header>
  ${sets.map(panel).join('')}
  ${pacedPanel()}
  ${captures()}
  <footer>${system.cpu?escape([system.cpu,system.gpu,system.platform].filter(Boolean).join(' · '))+'<br>':''}This test measures one room. Unity retains dungeon bookkeeping, post-processing and ambient occlusion. The browser simulates just the duel and uses different materials and antialiasing. A full dungeon may behave differently.</footer>
</main>
<script>
const buttons=document.querySelectorAll('nav button');
buttons.forEach(button=>button.onclick=()=>{
  for(const b of buttons) {
    b.setAttribute('aria-pressed',b===button);
    document.getElementById(b.getAttribute('aria-controls')).hidden=b!==button;
  }
});
for(const plot of document.querySelectorAll('.plot')) {
  const data=JSON.parse(plot.dataset.points);
  const end=data[0].length-1;
  const text=plot.parentElement.querySelector('.readout');
  let i=0;
  function select(index) {
    i=Math.max(0,Math.min(end,index));
    plot.querySelector('i').style.left=100*i/end+'%';
    text.querySelector('.index').textContent='Frame '+(i+1);
    text.querySelector('.unity').textContent='Unity '+data[0][i]+' ms';
    text.querySelector('.three').textContent='Three.js '+data[1][i]+' ms';
    plot.setAttribute('aria-valuenow',i+1);
    plot.setAttribute('aria-valuetext',Array.from(text.children,t=>t.textContent).join(', '));
  }
  plot.onpointerdown=plot.onpointermove=e=>{
    const b=plot.getBoundingClientRect();
    select(Math.round((e.clientX-b.left)/b.width*end));
  };
  plot.onkeydown=e=>{
    const target={ArrowLeft:i-1,ArrowRight:i+1,Home:0,End:end}[e.key];
    if(target!=null){e.preventDefault();select(target)}
  };
  select(Math.round(end/2));
}
</script>
</html>`;
writeFileSync(destination,html);
console.log('Wrote',destination);
