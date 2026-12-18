import { roomAt, Trial } from './trial.js';
import { staggerDuration } from './guardians.js';
import { icon, esc, clock, modes } from './uiArt.js';

const sealNames=['Sun','Twin','Star','Moon'];
const sealGlyphs=['S','T','★','M'];
const seals=['#ffd38b','#d8b3ff','#97ebda','#f6bcea'];
const signs={upgrade:'Blessing',heal:'+2 life',exit:'Exit'};
const attacks=['Strike','Pounce','Ambush','Shockwave','Venom','Hatch',
  'Skyfall','Roots','Tidal wave','Prism beam','Time rift'];
const heights=[0,2.23,2.64,0,2.57,1.62,3.44,0,0,2.96,4.1];
const meter=n=>Math.max(0,Math.min(1,n));
const ready=cd=>cd>0?Math.max(.1,cd).toFixed(1)+'s':'';
function text(el,value) {
  // Reuse the clock's text node as the milliseconds change.
  const node=el.firstChild;
  if(value && node?.nodeType===3){
    if(node.data!==value)node.data=value;
  }else if(el.textContent!==value)el.textContent=value;
}
function hide(el,hidden) {
  if(el.hidden!==hidden)el.hidden=hidden;
}

function tutorial(hero,touch){
  return `<section class="lesson frame">
    <span class="overline">First Light · Untimed practice</span>
    <div class="lesson-steps">
      <b id="moved">${icon('check')}Move <kbd>${touch?'Stick':'WASD'}</kbd></b>
      <b id="fired">${icon('check')}Attack <kbd>${touch?'Hold':'F'}</kbd></b>
      <b id="dashed">${icon('check')}${hero.dashName} <kbd>${touch?'Tap':'Space'}</kbd></b>
    </div>
  </section>
  <button class="skip hud-btn" data-action="skip">Skip ${touch?'':' · Enter'}${icon('next')}</button>
  <div class="tip hint">${touch?'Tap '+hero.skill+' to try your skill':'Try '+hero.skill+' with Q or LT'}</div>`;
}
function status(t) {
  const hp=Array.from({length:t.maxHealth},()=>'<i></i>').join('');
  return `<section class="vitals frame" style="--hero:#${t.hero.color}">
    <div class="lives">${hp}<span id="hp"></span></div>
    <div class="cooldown">${icon('dash')}${t.hero.dashName} <i><b id="dash-meter"></b></i><span id="dash-ready"></span></div>
    <div class="cooldown ability">${icon('skill')}${t.hero.skill} <i><b id="skill-meter"></b></i><span id="skill-ready"></span></div>
    ${t.advanced?'<div id="crit"><i></i><i></i><i></i><span></span></div>':''}
    <div id="buffs"></div>
  </section>`;
}
function mapPanel(t){
  const legend=t.gates.map((_,i)=>`<span style="color:${seals[i]}">${sealGlyphs[i]} · ${sealNames[i]}</span>`);
  return `<button class="minimap frame" data-action="map" aria-label="Open map"><svg></svg></button>
    <div id="map-overlay" data-action="map" hidden>
      <section class="chart frame">
        <header><div class="overline">Seed ${t.map.seed}</div><h1>The court</h1>
          <button class="hud-btn" aria-label="Close map" data-action="map">${icon('close')}</button>
        </header>
        <svg></svg>
        <div class="legend">${legend.join('')}<span>+ · Heal</span><span>B · Blessing</span><span>X · Exit</span><span>● · You</span></div>
        <p>Time continues · Release Tab or Y, or tap Map to close</p>
      </section>
    </div>`;
}
function blessing(t) {
  return `<div id="blessing" hidden>
    <section><div class="overline">One per run · Time continues</div><h1>Choose a blessing</h1>
      <div class="pair">
        <button class="choice boon" data-action="bless" data-val="fast">${icon('dash')}<b><kbd>1</kbd> Windstep</b><span>${t.hero.dashName} every 1.35 seconds</span></button>
        <button class="choice boon" data-action="bless" data-val="prism">${icon('skill')}<b><kbd>2</kbd> Prism</b><span>${esc(t.hero.prism)}</span></button>
      </div>
    </section>
  </div>`;
}
function game(t,s) {
  const hero=t.hero;
  return status(t)+`
    <section class="timer frame"><span id="mode" class="overline">${modes[s.mode]}</span>
      <span id="respawn" class="overline" role="status" hidden></span><b id="time"></b>
      ${s.mode==='ranked'?'<span class="practice">Pausing switches to practice</span>':''}
    </section>
    <section class="progress frame">
      <span id="objective"></span>
      <button class="hud-btn" data-action="map" title="Map (Tab)">${icon('map')}<span>Map</span></button>
      <button class="hud-btn" data-action="pause" aria-label="Pause" title="Pause (Esc)">${icon('pause')}</button>
    </section>
    <div class="bindings">
      <span><kbd>WASD</kbd>Move</span><span><kbd>F</kbd>${hero.attack}</span>
      <span><kbd>Q</kbd>${hero.skill}</span><span><kbd>Space</kbd>${hero.dashName}</span><span><kbd>E</kbd>Use</span>
      <span><kbd>Tab</kbd>Map</span><span><kbd>Esc</kbd>Pause</span>
    </div>
    <div id="tip" class="tip" hidden></div>
    <div id="condition" class="tip" hidden></div>
    ${mapPanel(t)}
    ${s.page==='countdown'?'<div id="count" class="frame"><span></span><b></b></div>':''}
  `+blessing(t);
}
function setup(t,s) {
  return `<div id="hud">
    <div id="flash"></div><div id="world-labels"></div>
    ${s.page==='intro'?tutorial(t.hero,s.settings.touch):game(t,s)}
    <div class="pads">
      <div id="stick" data-pad="move"><i></i></div>
      <button data-pad="fire">${icon(t.hero.model)}Attack</button>
      <button data-pad="skill">${icon('skill')}<span>${t.hero.skill}</span></button>
      <button data-pad="dash">${icon('dash')}<span>${t.hero.dashName}</span></button>
      <button data-pad="interact">Use</button>
    </div>
  </div>`;
}

// One room spans 26 world units. Build both SVGs once per run, then remove
// consumed markers and unlocked gates without changing the route geometry.
function makeMap(content,t) {
  const mini=content.querySelector('.minimap svg');
  const large=content.querySelector('.chart > svg');
  const centers=t.map.rooms.map((_,i)=>t.center(i));
  const xs=centers.map(p=>p.x),ys=centers.map(p=>-p.y);
  const x=Math.min(...xs),y=Math.min(...ys);
  const box=[x-14,y-14,Math.max(...xs)-x+28,Math.max(...ys)-y+28];
  large.setAttribute('viewBox',box.join(' '));
  const roads=t.map.joins.map(({a,b})=>
    `M${xs[a]} ${ys[a]}L${xs[b]} ${ys[b]}`).join('');
  const rooms=xs.map((v,i)=>
    `<rect x="${v-9}" y="${ys[i]-9}" width="18" height="18" rx="2"/>`).join('');
  const base=`<path d="${roads}" stroke="#a5b6b3" stroke-width="3"/>
    <g fill="#2e5258" stroke="#547377" stroke-width=".6">${rooms}</g>`;
  const dot='<circle class="you" r="2.6" stroke="#0b3036" fill="#91fff0" stroke-width=".9"/>';
  let marks='';
  t.map.markers.forEach((m,i)=>{
    if(t.used[i]||(!signs[m.kind]&&m.kind!=='switch'))return;
    const g=t.lockFor(i),p=t.center(m.room);
    const char=g>=0?sealGlyphs[g]:m.kind==='heal'?'+':m.kind==='exit'?'X':'B';
    const color=g>=0?seals[g]:m.kind==='upgrade'?'#d8b3ff':'#fff4dd';
    marks+=`<text data-marker="${i}" x="${p.x}" y="${-p.y+3.4}" fill="${color}" text-anchor="middle" font-size="10" stroke="#132328" stroke-width="1.8" paint-order="stroke">${char}</text>`;
  });
  t.gates.forEach((p,i)=>{
    if(!t.open(i))marks+=`<path data-gate="${i}" transform="translate(${p.x} ${-p.y})" d="M0 -4 4 0 0 4-4 0Z" fill="${seals[i]}" stroke="#11252a" stroke-width=".9"/>`;
  });
  mini.innerHTML=large.innerHTML=base+marks+dot;
  const markers=Array.from(content.querySelectorAll('[data-marker]'),el=>({el,index:+el.dataset.marker}));
  const gates=Array.from(content.querySelectorAll('[data-gate]'),el=>({el,index:+el.dataset.gate}));
  let here=-1,previousX,previousY,lastMap,switches=t.switches;
  return open=>{
    for(let i=markers.length-1;i>=0;i--){
      if(!t.used[markers[i].index])continue;
      markers[i].el.remove();
      markers.splice(i,1);
    }
    if(switches!==t.switches){
      switches=t.switches;
      for(const {el,index} of gates)if(t.open(index))el.remove();
    }
    const {x,y}=t.player;
    if(open===lastMap && x===previousX && y===previousY)return;
    if(!open && (here<0||Math.abs(x-xs[here])>=13||Math.abs(y+ys[here])>=13)){
      const room=roomAt(t.map,t.player);
      if(room!==here && room>=0){
        mini.setAttribute('viewBox',[xs[room]-62,ys[room]-62,124,124].join(' '));
        here=room;
      }
    }
    const you=(open?large:mini).lastElementChild;
    if(open!==lastMap || x!==previousX)you.setAttribute('cx',x);
    if(open!==lastMap || y!==previousY)you.setAttribute('cy',-y);
    previousX=x;previousY=y;lastMap=open;
  };
}

function defeatHint({defeatedBy:foe,hero}) {
  const counters=[
    foe?.ranged?'Sidestep the bolt when the arrows appear.':'Step outside the red ring before the strike.',
    'Sidestep the pounce, then strike as the lion recovers.',
    'Change direction when the purple circle appears.',
    hero.dashName+' through the expanding shockwave.',
    'Leave the venom pool and stay clear until it fades.',
    foe?.minion?'One hit kills a hatchling. Strike before it bites.':'Step outside the red ring to dodge the bite.',
    'Move off the marked spot before she lands.',
    'Dodge the roots or use '+hero.dashName+' to break free.',
    hero.dashName+' through the crest of the wave.',
    hero.model==='warrior'?'Charge through the beam and close in to Cleave.':'Dodge the beam. Stop firing during Reflect.',
    hero.dashName+' out of the golden clock before it erupts.'
  ];
  const name=foe?.minion?'a scarab hatchling':foe?.name;
  return foe?name+' · '+counters[foe.model]:'Floor trap · Step off the dial when it glows red.';
}

function hint(t,s) {
  const use=s.settings.touch?'Use':'E / X';
  if(t.near>=0)
    return use+(t.map.markers[t.near].kind==='upgrade'?' · Choose blessing':' · Light seal');
  const item=t.nearby;
  if(item && (!s.tip||item.id===14))return (item.manual?use+' · ':'')+item.hint(t.hero.dashName);
  if(s.tip)return s.tip;
  if(t.advanced && t.lastRespawn && t.ms-t.lastRespawn.atMs<4000)return defeatHint(t);
  if(s.mode==='lesson' && s.page==='play' && !t.switches){
    if(t.player.y<17 && t.player.x<12)return 'Go north to find the Sun gate';
    if(t.player.x>14)return 'Find the Sun seal, then press '+use;
    return 'The Sun seal lies east of the locked gate';
  }
  return '';
}

function updateVitals(ref,t,s) {
  text(ref.hp,t.hp+'/'+t.maxHealth);
  for(let i=0;i<t.maxHealth;i++)
    ref.hp.parentNode.children[i].classList.toggle('on',i<t.hp);
  text(ref.objective,t.switches===t.total?'Reach the exit':`Seals  ${t.switches} / ${t.total}`);
  text(ref['dash-ready'],ready(t.recharge)||(s.settings.touch?'Ready':'Space'));
  text(ref['skill-ready'],ready(t.skillRecharge)||(s.settings.touch?'Ready':'Q / LT'));
  ref['dash-meter'].style.transform='scaleX('+meter(1-t.recharge/t.cooldown)+')';
  ref['skill-meter'].style.transform='scaleX('+meter(1-t.skillRecharge/t.hero.cooldown)+')';
  if(t.advanced){
    for(let i=0;i<3;i++)ref.crit.children[i].classList.toggle('on',i<t.focus);
    text(ref.crit.lastElementChild,t.focus===3?'Next hit critical':'Critical in '+(4-t.focus)+' hits');
    ref.crit.classList.toggle('critical',t.focus===3);
  }
  const status=[t.upgraded?(t.swift?'Windstep':'Prism'):'',t.haste>0?'Haste +20% '+ready(t.haste):'',
    t.stasis>0?'Stasis '+ready(t.stasis):'',t.ward>0?'Ward '+ready(t.ward):''];
  text(ref.buffs,status.filter(Boolean).join(' · '));
  const c=t.rooted>0?t.recharge<=0?'Rooted · '+t.hero.dashName+' to escape':'Rooted '+ready(t.rooted):
    t.slow>0?'Slowed · Leave the rift':'';
  hide(ref.condition,!c);
  text(ref.condition,c);
}


// Reuse a small pool of projected DOM labels. A camera move only updates their
// transforms and health values, rather than rebuilding text and SVG each frame.
function worldLabels(layer) {
  const pool=[];
  const bars=[];
  const topPanels=layer.parentElement.querySelectorAll('.timer,.vitals,.progress,.minimap,.lesson,.skip');
  let panels=[],width=0,height=0,margin=0;
  let count=0;
  function position(el,p) {
    el.style.transform=`translate3d(${p.x.toFixed(2)}px,${p.y.toFixed(2)}px,0) translate(-50%,-100%)`;
  }
  function place(p,kind,markup=''){
    if(count===pool.length){
      const label=document.createElement('div');
      layer.append(label);
      pool.push(label);
    }
    const el=pool[count++];
    hide(el,false);
    if(el.className!==kind){
      el.className=kind;
      // A faded damage number can become the next enemy's health bar.
      el.removeAttribute('style');
      el.innerHTML=markup;
    }
    if(p)position(el,p);
    return el;
  }
  function world(p,h,project){
    if(!p||!project)return;
    const q=project(p.x,p.y,h);
    if(q && q.x>-40 && q.y>-10 && q.x<width+40 && q.y<height+50)return q;
  }
  function measure() {
    if(width!==innerWidth||height!==innerHeight){
      width=innerWidth;
      height=innerHeight;
      margin=parseFloat(getComputedStyle(layer).fontSize);
      panels=Array.from(topPanels,el=>el.getBoundingClientRect());
    }
  }
  function badge(p,label,color) {
    if(!p)return;
    p.x=Math.max(3.7*margin,Math.min(width-3.7*margin,p.x));
    p.y=Math.min(height-margin,Math.max(2.6*margin,p.y));
    for(const panel of panels){
      if(p.x>=panel.left-3.7*margin && p.x<=panel.right+3.7*margin && p.y>panel.top)
        p.y=Math.max(p.y,panel.bottom+2.5*margin);
    }
    const b=place(p,'badge');
    b.style.color=color;
    text(b,label);
  }
  function enemy(e,t,project) {
    if(e.hp<=0 || e.hidden || (e.pos.x-t.player.x)**2+(e.pos.y-t.player.y)**2>280)return;
    const h=heights[e.model] || (e.ranged?(e.wind>0?4.02:3.7):3.28);
    const p=world(e.pos,(e.minion?1.03:h)+e.lift,project);
    if(!p)return;
    if(!t.advanced && e.wind<=0 && !e.stagger){
      const dots=place(p,'diamonds');
      text(dots,'◆'.repeat(e.hp));
      return;
    }
    const el=place(null,'guardian','<span><b></b><i></i></span><div><i></i></div>');
    const name=el.firstElementChild;
    hide(name,!(e.stagger||e.shield||e.wind>0));
    const span=e.minion?2:e.model===10?6:4;
    const bar={el,p,w:margin*(name.hidden?span/2:3.85),h:margin*(name.hidden?.8:3.05)};
    // Keep the stun or stagger label above the hero when silhouettes overlap.
    if(e.stagger){
      const head=project(t.player.x,t.player.y,3.4);
      const feet=project(t.player.x,t.player.y,0);
      if(Math.abs(p.x-head.x)<bar.w+(feet.y-head.y)*.26 && p.y-bar.h<feet.y)
        p.y=Math.min(p.y,head.y);
    }
    bars.push(bar);
    const type=e.minion||e.summoned?'Bite':!e.model&&e.ranged?'Bolt':attacks[e.model];
    text(name.firstElementChild,e.stagger?(t.hero.model==='mage'?'Stunned':'Staggered'):e.shield?'Reflect':type);
    const progress=e.stagger ? e.stagger/staggerDuration : 1-e.wind/e.delay;
    name.lastElementChild.style.transform='scaleX('+meter(progress)+')';
    name.style.color=e.stagger?'#9eefff':e.shield?'#eacaff':'#ffdb93';
    el.style.setProperty('--units',Math.max(e.hp,e.maxHp));
    el.style.setProperty('--span',span+'em');
    const life=el.lastElementChild.firstElementChild;
    life.style.transform='scaleX('+(e.hp/e.maxHp)+')';
    life.style.backgroundColor=e.shield?'#db95ff':e.hurt>.06?'#fff1ae':'#ff795b';
  }
  return (t,project,numbers,now)=>{
    measure();
    count=0;
    bars.length=0;
    for(let i=0;i<t.gates.length;i++)if(!t.open(i))
      badge(world(t.gates[i],4.7,project),sealNames[i]+' · Lock',seals[i]);
    t.map.markers.forEach((m,i)=>{
      if(t.used[i] || t.near===i || t.offer===i || (!signs[m.kind] && m.kind!=='switch'))return;
      const h=m.kind==='exit'?5.6:m.kind==='upgrade'?2.85:2.5;
      const p=world(t.point(i),h,project);
      if(!p)return;
      const g=t.lockFor(i);
      badge(p,g>=0?sealNames[g]+' · Seal':signs[m.kind],g>=0?seals[g]:'#fff1d1');
    });
    for(const e of t.foes)enemy(e,t,project);
    // Stack crossing health bars above the frontmost attack warning. Use
    // the same projected bounds for damage numbers, without measuring DOM.
    if(bars.length>1)bars.sort((a,b)=>b.p.y-a.p.y);
    for(let i=0;i<bars.length;i++){
      const {p,w,h,el}=bars[i];
      for(let j=0;j<i;j++){
        const bar=bars[j];
        if(Math.abs(p.x-bar.p.x)<w+bar.w && bar.p.y-bar.h>=h)
          p.y=Math.min(p.y,bar.p.y-bar.h);
      }
      position(el,p);
    }
    for(const n of numbers){
      const age=(now-n.time)/(n.crit?840:630);
      if(age>=1)continue;
      const p=world(n.pos,n.height,project);
      if(!p)continue;
      p.x+=n.dir*margin*(2.3+1.65*age);
      p.y-=margin*(3*age+.6*Math.sin(age*Math.PI));
      // Let hits float past the sides of an attack warning, keeping its
      // name and wind-up meter legible even during a burst of projectiles.
      const pad=(n.crit?3.1:.8)*margin;
      for(const bar of bars){
        if(p.y<bar.p.y-bar.h||p.y>bar.p.y+2*margin)continue;
        if(Math.abs(p.x-bar.p.x)<bar.w+pad)
          p.x=bar.p.x+(n.dir||Math.sign(p.x-bar.p.x)||1)*(bar.w+pad);
      }
      p.x=Math.max(pad,Math.min(width-pad,p.x));
      const el=place(p,n.crit?'damage heavy':'damage');
      text(el,n.label);
      el.style.opacity=meter((1-age)/.38);
      el.style.color=n.color;
    }
    for(let i=count;i<pool.length;i++)hide(pool[i],true);
  };
}

export function createHud(content) {
  let trial,ref,diagram,drawLabels,blocked;
  let counter=0;
  const numbers=[];
  const add=number=>{
    number.time=performance.now();
    if(numbers.length===24)numbers.shift();
    numbers.push(number);
  };
  function event(cue,pos) {
    if(cue==='respawn')numbers.length=0;
    if(trial?.advanced && pos && (cue==='hurt'||cue==='fall'))
      add({pos,height:2.65,crit:false,color:'#ff9074',label:'−1',dir:0});
  }
  function impact(foe,amount,crit) {
    if(!trial?.advanced||!foe)return;
    add({pos:foe.pos,height:foe.lift+(foe.minion ? .8:1.93),crit,color:crit?'#ffe58e':'#fff4d8',
      label:(crit?'CRIT  ':'')+amount,dir:++counter%2?1:-1});
  }
  function update(s,changed) {
    const t=s.trial, intro=s.page==='intro', touch=s.settings.touch;
    if(!t)return;
    // The countdown and run share the same controls, map and projected labels.
    const launch=changed&&s.page==='play'&&trial===t&&ref?.count?.isConnected;
    if(launch){
      ref.count.remove();
      ref.count=null;
    }
    const rebuild=(changed&&!launch)||t!==trial;
    if(rebuild){
      trial=t;
      numbers.length=0;
      content.innerHTML=setup(t,s);
      ref=Object.fromEntries(Array.from(content.querySelectorAll('[id]'),el=>[el.id,el]));
      ref.dash=content.querySelector('[data-pad=dash] span');
      ref.skill=content.querySelector('[data-pad=skill] span');
      drawLabels=worldLabels(ref['world-labels']);
      diagram=intro?null:makeMap(content,t);
    }
    const offer=t.offer>=0&&!intro;
    const map=!!s.showMap&&!intro&&!offer;
    const wasBlocked=blocked;
    blocked=offer||map||!touch;
    ref.hud.classList.toggle('touch',!!touch);
    ref.hud.classList.toggle('show-map',map);
    ref.hud.classList.toggle('choosing',offer);
    ref.flash.style.opacity=Math.max(s.flash||0,0);
    const now=performance.now();
    while(numbers.length && now-numbers[0].time>=840)numbers.shift();
    if(!map&&!offer)drawLabels(t,s.project,numbers,now);
    if(touch){
      text(ref.dash,ready(t.recharge)||t.hero.dashName);
      text(ref.skill,ready(t.skillRecharge)||t.hero.skill);
    }
    if(intro){
      ref.moved.classList.toggle('done',!!s.introMove);
      ref.fired.classList.toggle('done',!!s.introFire);
      ref.dashed.classList.toggle('done',!!s.introDash);
    }else{
      text(ref.time,clock(t.ms));
      const back=t.lastRespawn && t.ms-t.lastRespawn.atMs<3000;
      hide(ref.mode,!!back);
      hide(ref.respawn,!back);
      if(back){
        const id=t.lastRespawn.id;
        const place=id==='start'?'Start':sealNames[id]+' gate';
        text(ref.respawn,place+' · +'+Trial.deathPenaltyMs/1000+'s');
      }
      updateVitals(ref,t,s);
      const tip=hint(t,s);
      text(ref.tip,tip||'');
      hide(ref.tip,!tip);
      if(ref.count){
        text(ref.count.firstElementChild,s.mode==='lesson'&&s.count>1.15?'Sun gate':'Get ready');
        text(ref.count.lastElementChild,Math.max(1,Math.ceil(s.count))+'');
      }
      hide(ref.blessing,!offer);
      hide(ref['map-overlay'],!map);
      diagram(map);
    }
    return rebuild||blocked!==wasBlocked;
  }
  return {update,event,impact};
}
