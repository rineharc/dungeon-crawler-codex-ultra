import catalog from '../../shared/catalog.json';
import {generate,tutorial,mapHash} from './dungeon.js';
import {Trial,roomAt,heroes} from './trial.js';
import {Weekly} from './weekly.js';
import {createRenderer} from './stage.js';
import {createUI} from './ui.js';
import {controls} from './input.js';
import {mixer} from './sound.js';

function read(key,fallback){
  try{return JSON.parse(localStorage.getItem('starfall.'+key))??fallback;}
  catch{return fallback;}
}
function save(key,value){
  try{localStorage.setItem('starfall.'+key,JSON.stringify(value));}catch{/* Storage may be disabled. */}
}
const touch=matchMedia('(pointer: coarse)').matches;
const settings=read('settings',{music:.6,effects:.8,light:touch,touch});
const canvas=document.getElementById('world');
const weekly=new Weekly(catalog);
const s={
  page:'home',mode:'lesson',hero:heroes.find(h=>h.model===read('hero'))?.model||'mage',
  trial:null,settings,weekly,status:'',tip:'',busy:false,showMap:false
};
const sound=mixer(settings);
const ui=createUI({action,images:{title:'content/title.webp',heroes:'content/heroes.webp'}});
const input=controls(canvas,s,ui,action);
let renderer,map,recordKey,previous=performance.now(),started=0,paused,tipLife=0,mapOpen=false;
const isWeekly=()=>s.mode==='ranked'||s.mode==='practice';
const nextFrame=()=>new Promise(resolve=>requestAnimationFrame(resolve));

function page(name){
  s.page=name;
  s.status='';
  s.showMap=mapOpen=false;
  if(name!=='play')input.clear();
  ui.update(s);
}
function leave(){
  weekly.cancel();
  renderer?.release();
  s.trial=null;
}
function select(course,mode){
  leave();
  map=course;s.seed=course.seed;s.mode=mode;
  page('heroes');
}
function say(message){s.tip=message;tipLife=2.2;}
function effect(cue,pos){
  const t=s.trial;
  if(cue==='respawn'){
    s.tip='';
    s.flash=0;
    renderer.event('upgrade',pos);
    ui.event(cue,pos);
    return;
  }
  if(t.reward)say(t.reward);
  if(cue==='hint')return;
  sound.play(cue);
  renderer.event(cue,pos);
  ui.event(cue,pos);
  if(cue==='hurt')s.flash=t.advanced?.13:.25;
  if(cue==='switch')say(t.switches===t.total?'All seals lit · Return to the portal':'Seal lit · '+t.switches+' of '+t.total);
  if(cue==='upgrade'&&!t.reward)say(t.swift?'Windstep · '+t.hero.dashName+' every 1.35s':t.pierce?'Prism · '+t.hero.prism:'Vitality restored');
}
function impact(...args){
  renderer.impact(...args);
  if(s.trial.advanced)ui.impact(...args);
}

async function begin(intro=false){
  weekly.cancel();
  Object.assign(s,{timeMs:0,best:false,converted:false,count:2,progress:0,tip:'',flash:0,
    introFire:false,introMove:false,introDash:false});
  page('loading');
  await nextFrame();
  renderer??=createRenderer(canvas,catalog);
  const t=s.trial=new Trial(catalog,map,s.hero,isWeekly());
  t.effect=effect;t.impact=impact;
  const hash=isWeekly()?weekly.hash:await mapHash(map);
  recordKey=t.hero.bestKey(t.advanced?map.rules+'.court4':map.rules,hash);
  s.bestMs=read(recordKey,0);
  s.project=renderer.project;
  await renderer.start(t,settings.light,p=>{s.progress=p;});
  s.progress=1;
  // Do the first render, including shader compilation, before the server clock starts.
  await nextFrame();
  if(s.mode==='ranked')await weekly.begin();
  previous=performance.now();
  page(intro?'intro':'countdown');
  if(document.hidden)pause();
}
function pause(){
  if(!['play','intro','countdown'].includes(s.page))return;
  paused=s.page;
  if(paused==='play')s.timeMs=performance.now()-started;
  if(s.mode==='ranked'){
    s.converted=true;
    s.mode='practice';
    weekly.cancel();
  }
  page('pause');
}
function resume(){
  previous=performance.now();
  started=previous-s.timeMs;
  page(paused);
}
function finish(t){
  if(!s.bestMs||t.ms<s.bestMs){
    s.best=true;
    s.bestMs=t.ms;
    save(recordKey,t.ms);
  }
  page('result');
  if(s.mode==='ranked')action('submit');
}

async function run(id,v){
  switch(id){
    case 'home': leave();page('home');break;
    case 'back':
      if(s.page==='pause')resume();
      else if(s.page==='leaderboard')page(s.trial?'result':'weekly');
      else if(s.page==='name'||(s.page==='heroes'&&isWeekly()))page('weekly');
      else if(s.page==='heroes'&&s.mode==='seed')page('seed');
      else if(s.page!=='home'){leave();page('home');}
      break;
    case 'settings':case 'seed':case 'name':page(id);break;
    case 'setting':
      if(v==='music'||v==='effects')settings[v]=((Math.round(settings[v]*5)+1)%6)/5;
      else settings[v]=!settings[v];
      save('settings',settings);sound.level();break;
    case 'fullscreen':
      if(document.fullscreenElement)await document.exitFullscreen();
      else await document.documentElement.requestFullscreen();
      break;
    case 'lesson':select(tutorial(catalog),'lesson');break;
    case 'random':select(generate(catalog,1+Math.floor(Math.random()*2147483646)),'random');break;
    case 'generate':select(generate(catalog,v),'seed');break;
    case 'weekly':page('weekly');await weekly.load();break;
    case 'saveName':await weekly.saveName(v);page('weekly');break;
    case 'practice':case 'ranked':select(weekly.map,id);break;
    case 'leaderboard':await weekly.scores(v);page('leaderboard');break;
    case 'submit':await weekly.finish(s.trial);break;
    case 'hero':
      s.hero=v;save('hero',v);
      await begin(s.mode==='lesson');break;
    case 'changeHero':select(map,s.mode);break;
    case 'skip':case 'retry':await begin();break;
    case 'pause':pause();break;
    case 'resume':resume();break;
    case 'map':mapOpen=!mapOpen;break;
    case 'bless':s.trial.choose(v);break;
    case 'dash':case 'skill':case 'interact':case 'fire':input.tap(id);break;
  }
}
async function action(id,v){
  if(s.busy)return;
  if(id==='zoom'){renderer.magnify(v);return;}
  if(!['fire','interact','dash','skill','submit','bless'].includes(id)){
    sound.unlock();sound.play('click');
  }
  s.busy=['hero','retry','skip','weekly','saveName','leaderboard','submit'].includes(id);
  s.status='';
  try{await run(id,v);}
  catch(error){
    if(s.page==='loading'){
      leave();
      page(isWeekly()?'weekly':'home');
    }
    s.status=error.message||'The action could not be completed.';
  }finally{s.busy=false;ui.update(s);}
}

function tick(dt,now,pad){
  const t=s.trial;
  if(s.page==='countdown'){
    s.count-=dt;
    const preview=s.mode==='lesson'?Math.max(0,Math.min(1,s.count-.22)):0;
    renderer.draw(dt,preview*preview*(3-2*preview));
    if(s.count<=0){started=now;page('play');}
    return;
  }
  if(s.page!=='intro'&&s.page!=='play')return;
  const intro=s.page==='intro';
  const cmd=input.command(pad,renderer);
  s.showMap=mapOpen||input.map;
  s.flash=Math.max(0,s.flash-dt);
  if((tipLife-=dt)<=0)s.tip='';
  if(intro){
    s.introMove||=cmd.move.x**2+cmd.move.y**2>.09;
    s.introFire||=cmd.fire;
    s.introDash||=cmd.dash;
    if(s.introMove&&s.introFire&&s.introDash){action('skip');return;}
    cmd.use=false;
  }else s.timeMs=now-started;
  t.stepFrame(dt,s.timeMs,cmd);
  if(intro){
    if(roomAt(map,t.player)!==0)t.player=t.point(map.markers.findIndex(m=>m.kind==='start'));
    t.hp=Trial.maxHealth;
  }
  renderer.draw(dt);
  if(t.ended)finish(t);
}
function frame(timestamp){
  // Drive movement and the camera from the display timeline. Keep scoring
  // on the independent elapsed clock even if a callback starts late.
  const now=performance.now(),dt=Math.max(0,Math.min(.15,(timestamp-previous)/1000));
  previous=timestamp;
  try{
    const pad=input.pad();
    tick(dt,now,pad);
    ui.update(s);
  }catch(error){
    console.error(error);
    leave();page('home');
    s.status=error.message;
  }
  requestAnimationFrame(frame);
}
document.addEventListener('visibilitychange',()=>{if(document.hidden)pause();});
window.addEventListener('blur',pause);
window.addEventListener('resize',()=>{
  if(!s.trial||s.page==='loading')return;
  renderer.resize();
  if(s.page==='pause'||s.page==='result')renderer.draw(0);
});
ui.update(s);
requestAnimationFrame(frame);
