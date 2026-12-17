import { court } from './scene.js';
import { createDuel, stepDuel } from './duel.js';
import { views } from '../views.json';

const $=id=>document.getElementById(id);
const body=document.body, canvas=document.querySelector('canvas'), stage=$('view');
const clamp=(n,a,b)=>Math.min(b,Math.max(a,n));
const keys=new Set(), pointers=new Map();
let scene, images, state, mode='compare', current=0, split=50, camera, replay=false;
let frame=0, clock=0, paused=true, moving=false, last=0, endTime=0, keyboardDash=false, keyboardNova=false;
let mouse=null, stick=null, held=false, shot=null, kick=0, beforeReplay='compare';

function size(){
  const w=stage.parentElement.clientWidth,h=stage.parentElement.clientHeight;
  const full=mode!=='compare', stacked=!full && h>w*1.04;
  body.toggleAttribute('data-stack',stacked);
  for(const id of ['onlyUnity','onlyThree'])$(id).disabled=stacked;
  stage.style.width=(full||stacked?w:Math.min(w,h*2.59))+'px';
  stage.style.height=(full?h:Math.min(h,w*(stacked?2:1)/1.37))+'px';
  draw();
}
function draw(){
  if(!scene||!camera)return;
  const aspect=canvas.clientWidth/canvas.clientHeight;
  let v={...camera};
  if(mode==='play'){
    const sway=Math.max(0,kick-state.time);
    v={x:clamp(state.hero.x,-7,7)+.45*sway*Math.sin(state.time*155),z:clamp(state.hero.z,-6,6),
      y:1.37,pitch:48,yaw:0,half:Math.max(8.1,10/aspect)};
  }else{
    // Unity stills fill the same 16:9 field of view as the WebGL camera.
    v.half*=mode==='compare'?Math.min(1,(16/9)/aspect):Math.max(1,1.42/aspect);
  }
  scene.draw(v);
  if(mode==='play')hud();
}
function setSplit(n){
  split=clamp(n,0,100);
  body.style.setProperty('--split',split+'%');
  body.toggleAttribute('data-full',split===0||split===100);
  $('slider').setAttribute('aria-valuenow',Math.round(split));
  $('slider').setAttribute('aria-valuetext',Math.round(split)+'% Unity, '+Math.round(100-split)+'% Three.js');
}
function rebuild(n){
  state=createDuel(true);
  scene.pose(state,[],0,true);
  frame=0;
  while(frame<n)advanceReplay();
}
function advanceReplay(){
  const events=stepDuel(state,{},1/24);
  scene.pose(state,events,1/24);
  frame++;
}
function selectView(n){
  current=(n+views.length)%views.length;
  camera={...views[current]};
  $('counter').textContent='Camera  '+String(current+1).padStart(2,'0')+' / '+String(views.length).padStart(2,'0');
  $('angle').textContent=camera.label;
  $('unity').src=images[camera.id];
  Array.from($('thumbs').children).forEach((b,i)=>b.setAttribute('aria-pressed',i===current));
  rebuild(camera.frame+1);
  draw();
}
function stopInput(){
  keys.clear();mouse=null;stick=null;shot=null;keyboardNova=keyboardDash=held=false;
  $('stick').style.display='none';pointers.clear();
}
function change(next){
  stopInput();
  setPlaying(false);
  body.removeAttribute('data-replay');
  $('controls').hidden=$('timeline').hidden=true;
  mode=next;
  body.dataset.mode=mode;
  document.querySelectorAll('nav button').forEach(b=>b.setAttribute('aria-pressed',b.dataset.go===mode));
  replay=false;
  camera=null;
  size();
  if(next==='play')start();
  else{
    $('controls').hidden=false;
    if(next==='compare')setSplit(50);
    selectView(current);
  }
}
function timeline(){
  $('scrub').value=frame;
  $('seconds').textContent=(frame/24).toFixed(2)+' s';
}
function setPlaying(play){
  moving=play;
  $('toggle').querySelector('use').setAttribute('href',play?'#pause':'#play');
  $('toggle').setAttribute('aria-label',play?'Pause replay':'Play replay');
}
function watch(){
  beforeReplay=mode;
  change('explore');
  replay=true;
  body.setAttribute('data-replay','');
  $('controls').hidden=true;$('timeline').hidden=false;
  camera={...views[1],half:4.1};
  rebuild(0);clock=0;timeline();draw();setPlaying(true);
}
function toggleReplay(){
  if(!moving && frame===84){rebuild(0);clock=0;timeline();}
  setPlaying(!moving);
}
function hud(){
  const {hero,lion,focus}=state;
  for(let i=0;i<6;i++)$('hp').children[i].classList.toggle('lit',i<hero.hp);
  $('hp').setAttribute('aria-label',hero.hp+' of 6 health');
  $('crit').textContent=focus===3?'Next hit critical':'Critical in '+(4-focus)+' hits';
  const point=scene.project(lion.x,2.18+lion.lift,lion.z);
  const target=$('enemy');
  target.hidden=lion.hp<=0;
  target.style.left=point.x+'px';target.style.top=point.y+'px';
  target.querySelector('b').style.width=lion.hp*25+'%';
  $('intent').hidden=!state.lane;
  $('intent').textContent='Pounce';
  for(const name of ['dash','nova']){
    const cd=hero[name+'Cooldown'];
    $(name).disabled=cd>0;
    $(name).querySelector('b').textContent=cd>0?cd.toFixed(1):'';
  }
}
function number(e){
  const hurt=e.type==='hurt', point=scene.project(e.x,2.28,e.z);
  const el=document.createElement('b');
  el.className=e.critical?'crit':'';
  el.textContent=hurt?'−1':(e.critical?'CRIT  ':'')+e.amount;
  el.style.left=point.x+'px';el.style.top=point.y+'px';
  if(hurt)el.style.color='#ff9a76';
  $('numbers').append(el);setTimeout(()=>el.remove(),830);
}
function start(){
  stopInput();
  $('scrim').hidden=true;$('numbers').replaceChildren();
  paused=false;endTime=0;kick=0;
  state=createDuel(false);camera={};
  scene.pose(state,[],0,true);
  draw();
}
function pause(){
  if(mode!=='play'||state.result)return;
  if(paused){paused=false;$('scrim').hidden=true;return;}
  overlay('Paused','The duel will resume where you left it.','Resume');
}
function overlay(title,desc,action){
  stopInput();paused=true;
  $('scrim').querySelector('h2').textContent=title;
  $('scrim').querySelector('p').textContent=desc;
  $('again').textContent=action;
  $('scrim').hidden=false;
}
function updateGame(dt){
  const down=(a,b)=>Number(keys.has(a)||keys.has(b));
  const move=stick?.move||{x:down('KeyD','ArrowRight')-down('KeyA','ArrowLeft'),z:down('KeyS','ArrowDown')-down('KeyW','ArrowUp')};
  // Preserve short taps even when both pointer events arrive between frames.
  const target=mouse||shot;
  const p=target?.x!=null?scene.plane(target.x,target.y):null;
  const aim=p?{x:p.x-state.hero.x,z:p.z-state.hero.z}:null;
  const events=stepDuel(state,{move,aim,fire:!!target||held||keys.has('KeyF'),nova:keyboardNova,dash:keyboardDash},dt);
  shot=null;
  keyboardNova=keyboardDash=false;
  scene.pose(state,events,dt);
  for (const e of events)if(e.type==='hurt'||e.critical)kick=state.time+.14;
  draw();
  for (const e of events)if(e.type==='hurt'||e.type==='hit')number(e);
  if(state.result){
    endTime+=dt;
    if(endTime>.88){
      const win=state.result==='win';
      overlay(win?'Lion defeated':'The Mage fell',win?'You finished with '+state.hero.hp+' of 6 health.':'Step out of the red lane before the Lion leaps.','Fight again');
    }
  }
}
function tick(now){
  const dt=clamp((now-last)/1000,0,.15);last=now;
  if(!$('guide').open && !document.hidden && dt>0){
    if(mode==='play'&&!paused)updateGame(dt);
    if(replay&&moving){
      clock+=dt;
      while(clock>=1/24 && frame<84){advanceReplay();clock-=1/24;}
      timeline();draw();
      if(frame===84)setPlaying(false);
    }
  }
  requestAnimationFrame(tick);
}
function bind(){
  document.querySelectorAll('[data-go]').forEach(b=>b.onclick=()=>change(b.dataset.go));
  for(const [i,v] of views.entries()){
    const b=document.createElement('button');
    b.className='thumb';b.title=v.label;b.setAttribute('aria-label',v.label);
    b.style.backgroundImage='url('+images[v.id]+')';
    b.onclick=()=>selectView(i);$('thumbs').append(b);
  }
  $('prev').onclick=()=>selectView(current-1);
  $('next').onclick=()=>selectView(current+1);
  $('onlyUnity').onclick=()=>setSplit(split===100?50:100);
  $('onlyThree').onclick=()=>setSplit(split===0?50:0);
  const slider=$('slider');
  const slide=e=>{const r=stage.getBoundingClientRect();setSplit(100*(e.clientX-r.left)/r.width);};
  slider.onpointerdown=e=>{slider.setPointerCapture(e.pointerId);slide(e);};
  slider.onpointermove=e=>{if(slider.hasPointerCapture(e.pointerId))slide(e);};
  slider.ondblclick=()=>setSplit(50);
  slider.onkeydown=e=>{
    if(e.key==='Home')setSplit(0);else if(e.key==='End')setSplit(100);
    else if(e.key==='ArrowRight'||e.key==='ArrowLeft')setSplit(split+(e.key==='ArrowLeft'?-5:5));
    else return;
    e.stopPropagation();e.preventDefault();
  };
  $('fullscreen').onclick=async()=>{
    try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen();}
    catch{$('fullscreen').hidden=true;}
  };
  if(!document.fullscreenEnabled)$('fullscreen').hidden=true;
  $('info').onclick=()=>{stopInput();$('guide').showModal();};
  $('closeHelp').onclick=()=>$('guide').close();
  $('replay').onclick=watch;
  $('stop').onclick=()=>change(beforeReplay);
  $('toggle').onclick=toggleReplay;
  $('scrub').oninput=()=>{setPlaying(false);clock=0;rebuild(Number($('scrub').value));timeline();draw();};
  $('home').onclick=()=>{camera=replay?{...views[1],half:4.1}:{...views[current]};draw();};
  $('hp').append(...Array.from({length:6},()=>document.createElement('i')));
  $('again').onclick=()=>state.result?start():pause();
  $('retry').onclick=start;$('pauseGame').onclick=pause;
  $('fire').onpointerdown=e=>{if(paused)return;$('fire').setPointerCapture(e.pointerId);held=true;shot={};};
  $('fire').onlostpointercapture=()=>{held=false;};
  $('fire').onclick=e=>{if(!paused&&!e.detail)shot={};};
  $('dash').onclick=()=>keyboardDash=true;
  $('nova').onclick=()=>keyboardNova=true;
  const region=$('hud');
  region.onpointerdown=e=>{
    if(paused||e.target.closest('button'))return;
    region.setPointerCapture(e.pointerId);
    if(e.pointerType==='touch'){
      const r=region.getBoundingClientRect();
      stick={x:e.clientX,y:e.clientY,id:e.pointerId,move:{x:0,z:0}};
      Object.assign($('stick').style,{display:'block',left:(stick.x-r.left)+'px',top:(stick.y-r.top)+'px'});
      $('stick').firstChild.style.transform='none';
    }else shot=mouse={x:e.clientX,y:e.clientY};
  };
  region.onpointermove=e=>{
    if(mouse)mouse={x:e.clientX,y:e.clientY};
    if(stick&&stick.id===e.pointerId){
      const x=e.clientX-stick.x,z=e.clientY-stick.y,k=Math.max(38,Math.hypot(x,z));
      stick.move={x:x/k,z:z/k};
      $('stick').firstChild.style.transform='translate('+38*x/k+'px,'+38*z/k+'px)';
    }
  };
  region.onlostpointercapture=e=>{
    if(e.target!==region)return;
    mouse=null;stick=null;$('stick').style.display='none';
  };
  const zoom=f=>{camera.half=clamp(camera.half*f,.72,12);draw();};
  const pinch=()=>{const [a,b]=[...pointers.values()];return Math.max(1,Math.hypot(a.x-b.x,a.y-b.y));};
  canvas.onpointerdown=e=>{
    if(mode!=='explore')return;
    canvas.setPointerCapture(e.pointerId);pointers.set(e.pointerId,{x:e.clientX,y:e.clientY});
  };
  canvas.onlostpointercapture=e=>pointers.delete(e.pointerId);
  canvas.onpointermove=e=>{
    const p=pointers.get(e.pointerId);if(!p)return;
    const prev=pointers.size===2?pinch():0;
    const dx=e.clientX-p.x,dy=e.clientY-p.y;p.x=e.clientX;p.y=e.clientY;
    if(prev){zoom(prev/pinch());return;}
    camera.yaw+=dx*.36;camera.pitch=clamp(camera.pitch+dy*.28,9,86);draw();
  };
  canvas.onwheel=e=>{if(mode==='explore'){e.preventDefault();zoom(Math.exp(clamp(e.deltaY,-100,100)*.002));}};
  window.addEventListener('keydown',e=>{
    if(e.ctrlKey||e.metaKey||e.altKey||$('guide').open)return;
    if(e.key==='?'){$('info').click();return;}
    if(e.code==='Escape'){
      if(mode==='play')pause();else if(replay)$('stop').click();else change('compare');
      return;
    }
    if(mode==='play'){
      if(e.code==='KeyR'&&!e.repeat)start();
      if(paused)return;
      if(e.code==='Space'||e.code.startsWith('Arrow'))e.preventDefault();
      keys.add(e.code);
      if(e.code==='KeyF')shot={};
      if(!e.repeat){if(e.code==='Space')keyboardDash=true;if(e.code==='KeyQ')keyboardNova=true;}
      return;
    }
    if(mode==='explore'&&['-','=','+'].includes(e.key)){zoom(e.key==='-'?1.15:1/1.15);return;}
    if(replay){
      if(e.code==='Space'){e.preventDefault();toggleReplay();}
    }else if(e.key==='ArrowLeft'||e.key==='ArrowRight')selectView(current+(e.key==='ArrowRight'?1:-1));
  });
  window.addEventListener('keyup',e=>keys.delete(e.code));
  window.addEventListener('blur',()=>{stopInput();if(mode==='play'&&!paused)pause();});
  window.addEventListener('resize',size);
}

async function init(){
  const pack=$('pack')?JSON.parse($('pack').textContent):await fetch('pack.json').then(r=>r.json());
  images=pack.images;
  const light=matchMedia('(max-width: 740px)').matches || (navigator.deviceMemory||8)<4;
  scene=await court(canvas,pack,light);
  $('detail').textContent='Unity 6 stills · Three.js WebGL 2 · '+(scene.reduced?'2K':'8K')+' Mage · 2K Lion. This demo contains one room and one encounter.';
  bind();change('compare');
  await $('unity').decode();
  $('loading').hidden=true;
  body.dataset.ready='1';
  requestAnimationFrame(tick);
}
init().catch(error=>{
  console.error(error);
  $('loading').querySelector('p').textContent='The 3D scene could not load. Open this file in a current browser with WebGL 2 and hardware acceleration enabled.';
});
