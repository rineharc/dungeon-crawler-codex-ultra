import { hasteDuration, heroes } from './trial.js';
import { validName, PAGE_SIZE } from './weekly.js';
import { parseSeed } from './dungeon.js';
import { crest, icon, clock, esc, modes } from './uiArt.js';
import { createHud } from './uiHud.js';

const menuItems = [
  ['lesson','First Light','sun','Learn the controls in five rooms'],
  ['random','Random run','dice','Explore a new offline course'],
  ['seed','Enter seed','seed','Revisit a course by number'],
  ['weekly','Weekly trial','cup','Race the same course worldwide'],
  ['settings','Settings','settings','Adjust sound, visuals and controls']
];
const keys = [
  ['Move','WASD / arrows','Left stick / D-pad'],
  ['Walk','Hold C','Tilt left stick'],
  ['Attack','F','RT'],
  ['Aim and fire','Left mouse','Right stick'],
  ['Hero skill','Q','LT'],
  ['Blink / Charge / Dash','Space / Shift / RMB','A'],
  ['Interact','E','X'],
  ['Blessing','1 / 2','LB / RB'],
  ['Map','Hold Tab','Hold Y'],
  ['Pause','Esc','Start / B'],
  ['Retry','R','Select']
];
const isLive = page=>['play','countdown','intro'].includes(page);
function button(id,label,glyph='',value='',style='',disabled=false) {
  return `<button data-action="${id}" data-val="${esc(value)}" class="choice ${style}" ${disabled?'disabled':''}>${glyph?icon(glyph):''}<span>${esc(label)}</span></button>`;
}
function tool(id,label,glyph) {
  return `<button class="tool" data-action="${id}" aria-label="${label}" title="${label}">${icon(glyph)}</button>`;
}
function tools() {
  return `<aside class="tools">${tool('help','Controls','help')}${document.fullscreenEnabled?
    tool('fullscreen',document.fullscreenElement?'Exit fullscreen':'Fullscreen',document.fullscreenElement?'restore':'fullscreen'):''}</aside>`;
}
function panel(eyebrow,title,content,style='') {
  return `<div class="screen"><section class="panel ${style}">
    <header><div class="overline">${esc(eyebrow)}</div><h1>${esc(title)}</h1><i class="ornament"></i></header>
    ${content}
  </section></div>`;
}
function home() {
  return `<div class="title-scene">
    <section class="title-menu">
      <div class="starline">${crest}</div>
      <h1>Starfall</h1>
      <div class="subtitle">The Sunken Court</div>
      <nav aria-label="Main menu">
        ${menuItems.map(([id,title,glyph,hint])=>`<button class="choice" data-action="${id}" data-hint="${hint}">
          ${icon(glyph)}<span>${title}</span><i></i></button>`).join('')}
      </nav>
      <p class="menu-hint" aria-live="polite"></p>
    </section>
    ${tools()}
  </div>`;
}
function chooseHero({mode, seed, settings}) {
  const weekly=mode==='practice'||mode==='ranked';
  const route=weekly||mode==='lesson'?modes[mode]:'Seed '+seed;
  const text=settings.touch?'Tap a hero to begin':'Select with arrows or stick &nbsp; · &nbsp; Enter or A to begin';
  return `<div class="screen selector"><section>
    <header><div class="overline">${esc(route)}</div><h1>Choose your hero</h1></header>
    <div class="cards">
      ${heroes.map((h,i)=>`<button class="hero-card" data-action="hero" data-val="${h.model}" style="--hero:#${h.color};--crop:${[2.33,49.27,96.95][i]}%">
        <span class="portrait"></span>
        <span class="hero-copy">
          <small>${['Arcane','Melee','Ranged'][i]}</small>
          <b>${h.name}</b>
          <span class="basic">${icon(h.model)}${h.attack} · ${h.model==='warrior'?'Shield Charge':h.dashName}</span>
          <i class="ornament"></i>
          <span class="hero-skill">${h.skill} <span>·</span> ${h.cooldown}s cooldown</span>
          <span class="explanation">${h.description}</span>
        </span>
      </button>`).join('')}
    </div>
    <footer>${button('back','Back','back','','minor')}<p>${text}</p><small>${mode==='ranked'?'Shared leaderboard':''}</small></footer>
  </section></div>`;
}
function options(s) {
  const rows = [
    ['music','Music','music',Math.round(s.music*100)+'%'],
    ['effects','Effects','sound',Math.round(s.effects*100)+'%'],
    ['light','Graphics','sun',s.light?'Light':'Detailed'],
    ['touch','Touch controls','touch',s.touch?'On':'Off']
  ];
  if(document.fullscreenEnabled)rows.push(['fullscreen','Fullscreen','fullscreen',document.fullscreenElement?'On':'Off']);
  return panel('Preferences','Settings',
    rows.map(([key,label,glyph,val])=>`<button class="choice setting" data-action="${key==='fullscreen'?key:'setting'}" data-val="${key}">
      ${icon(glyph)}<span>${label}</span><em>${val}</em>${icon('next')}
    </button>`).join('')+
    `<div class="pair">${button('back','Back','back','','minor')}${button('help','Controls','help','','minor')}</div>`);
}
function help() {
  return panel('How to play','Controls',`
    <table><thead><tr><th>Action</th><th>Keyboard &amp; mouse</th><th>Gamepad</th></tr></thead>
      <tbody>${keys.map(row=>'<tr>'+row.map(s=>'<td>'+s+'</td>').join('')+'</tr>').join('')}</tbody>
    </table>
    <p>Light all seals and reach the portal. Hold Attack to auto-aim. If Blink stuns foes as the Mage leaves, she casts a free Nova there. The Warrior’s Charge damages and staggers. The Archer moves and fires 20% faster for ${hasteDuration}s after Dash. Zoom with +, − or the wheel. Reset with 0. On touch, move on the left and tap actions on the right.</p>
    ${button('closeHelp','Back','back','','minor')}`,'help');
}
function entry(seed,value) {
  const chars=seed?'123456789−0':'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ';
  const key=(label,val)=>`<button data-action="type" data-val="${val}">${label}</button>`;
  return panel(seed?'Offline course':'Guest',seed?'Enter a seed':'Display name',`
    <input id="entry" aria-label="${seed?'Seed':'Display name'}" autocomplete="off" spellcheck="false" inputmode="${seed?'numeric':'text'}" value="${esc(value)}" ${seed?'maxlength="11"':''}>
    ${button('submitEntry',seed?'Choose hero':'Save name',seed?'user':'check')}
    <div class="keypad ${seed?'number':'letters'}">${[...chars].map(c=>key(c===' '?'Space':c,c==='−'?'-':c)).join('')}
      <button data-action="erase" aria-label="Delete">${icon('delete')}</button>
    </div>
    <div class="pair">${button('back','Back','back','','minor')}${button('clear','Clear','close','','minor')}</div>`,'entry');
}
function weekly(w,busy) {
  const ready=w?.map;
  const body=ready?
    `<p class="highlight">Week of ${esc(w.week)} &nbsp; · &nbsp; Seed ${esc(w.map.seed)}</p>`+
    button('ranked','Start ranked','cup')+button('practice','Practice','sun')+
    button('leaderboard','Leaderboard','time','0')+button('name','Name · '+w.name,'user')+
    '<p>Pausing or leaving a ranked run turns it into practice.</p>':
    busy?'<p>Loading this week’s court…</p>':button('weekly','Try again','retry');
  return panel('Monday · 00:00 UTC','Weekly trial',body+button('back','Back','back','','minor'));
}
function leaderboard(w) {
  const b=w?.board,page=w?.page || 0;
  return panel('Provisional · '+(w?.week??''),'Leaderboard',`
    ${b?.entries?.length?`<table class="scores"><tbody>${b.entries.map(r=>
      `<tr><td>#${esc(r.rank)}</td><td>${esc(r.name)}</td><td>${clock(r.bestMs)}</td></tr>`).join('')}</tbody></table>`:
      '<p>Be the first to claim a place.</p>'}
    ${b?.personal?.rank?`<p class="highlight">My best &nbsp; · &nbsp; #${esc(b.personal.rank)} &nbsp; · &nbsp; ${clock(b.personal.bestMs)}</p>`:''}
    <div class="pair">
      ${button('leaderboard','Previous','',page-1,'minor',page<=0)}
      ${button('leaderboard','Next','',page+1,'minor',(page+1)*PAGE_SIZE>=b?.total)}
    </div>
    ${button('back','Back','back','','minor')}`);
}
function raceMenu(state, paused) {
  const {mode, trial:t, converted, weekly:w, best, bestMs, busy}=state;
  const heading=modes[mode]+' · '+t.hero.name;
  const swap=button('changeHero',paused?'Change hero and restart':'Change hero','user');
  const retry=button('retry','Retry same map','retry');
  const homeButton=button('home','Title screen','home','','minor');
  const penalty=t.deaths?`<p class="highlight">${t.deaths} respawn${t.deaths===1?'':'s'} · +${t.penaltyMs/1000}s</p>`:'';
  if(paused) return panel(heading,'Paused',
    `<p>${converted?'Ranked attempt ended. Resume in practice.':'Your time is on hold.'}</p>`+penalty+
    button('resume','Resume','play')+retry+swap+button('help','Controls','help')+homeButton);
  const ranked=mode==='ranked', ack=w?.receipt;
  const score=ack?`Accepted · #${esc(ack.rank)} · Provisional best ${clock(ack.bestMs)}`:busy?'Submitting run…':'Score unconfirmed';
  const next=ranked&&!ack?button('submit','Retry submission','retry'):
    mode==='practice'||mode==='ranked'?button('leaderboard','Leaderboard','cup','0'):button('random','New map','dice');
  const record=best?'New local best':bestMs?'Best '+clock(bestMs):'No best yet';
  return panel(heading,'Portal reached',
    `<div class="finish-time">${clock(t.ms)}</div>${penalty}
    <p>Seed ${esc(t.map.seed)} &nbsp; · &nbsp; ${record}</p>${ranked?`<p class="highlight">${score}</p>`:''}`+
    retry+next+swap+homeButton,'result');
}
function menu(state,draft) {
  switch(state.page){
    case 'home':return home();
    case 'heroes':return chooseHero(state);
    case 'settings':return options(state.settings);
    case 'seed':case 'name':return entry(state.page==='seed',draft);
    case 'weekly':return weekly(state.weekly,state.busy);
    case 'leaderboard':return leaderboard(state.weekly);
    case 'pause':case 'result':return raceMenu(state,state.page==='pause');
    case 'loading':return `<div class="screen loading">${crest}
      <h1>${state.mode==='ranked'?'Opening a ranked attempt…':'Raising the ruins…'}</h1>
      <progress aria-label="Loading course" value="0" max="1"></progress>
    </div>`;
    default: throw new Error('Unknown page '+state.page);
  }
}


export function createUI({action,images}) {
  const root=document.getElementById('ui');
  root.style.setProperty('--title',`url("${images.title}")`);
  root.style.setProperty('--portraits',`url("${images.heroes}")`);
  root.innerHTML='<div id="content"></div><p id="notice" aria-live="polite"></p>';
  const content=root.firstElementChild, notice=root.lastElementChild;
  const hud=createHud(content);
  const touch={move:{x:0,y:0},fire:false};
  let state, page, signature, buttons=[], picked=-1, showingHelp=false, helpIndex=0;
  let draft='', warning='', stickId, fireId, stickRect;
  const editing=()=>page==='name'||page==='seed';
  const stick=()=>content.querySelector('#stick');

  function resetTouch() {
    touch.move.x=touch.move.y=0;
    touch.fire=false;
    stickId=fireId=stickRect=undefined;
    if(stick())stick().firstElementChild.style.transform='';
  }
  function moveFinger(e) {
    const el=stick();
    if(!el)return;
    const r=stickRect??=el.getBoundingClientRect();
    const dx=e.clientX-r.left-r.width/2, dy=e.clientY-r.top-r.height/2;
    const range=r.width*.33, scale=Math.max(range,Math.hypot(dx,dy));
    touch.move.x=dx/scale;
    touch.move.y=-dy/scale;
    el.firstElementChild.style.transform=`translate(${range*dx/scale}px,${range*dy/scale}px)`;
  }
  function release(e) {
    if(e.pointerId===fireId){touch.fire=false;fireId=undefined;}
    if(e.pointerId===stickId){
      stickId=stickRect=undefined;
      touch.move.x=touch.move.y=0;
      if(stick())stick().firstElementChild.style.transform='';
    }
  }
  function pick(index,focus=false) {
    if(!buttons.length)return;
    buttons[picked]?.classList.remove('selected');
    picked=(index+buttons.length)%buttons.length;
    const b=buttons[picked];
    b.classList.add('selected');
    const hint=content.querySelector('.menu-hint');
    if(hint)hint.textContent=b.dataset.hint||b.title;
    if(focus){
      b.focus({preventScroll:true});
      b.scrollIntoView({block:'nearest',inline:'nearest'});
    }
  }
  function renderMenu() {
    content.innerHTML=showingHelp?help():menu(state,draft);
    const available=content.querySelectorAll('button:not(:disabled)');
    buttons=Array.from(available);
    const choice=state.hero?.model||state.hero;
    if(picked<0 && page==='heroes')picked=buttons.findIndex(b=>b.dataset.val===choice);
    pick(Math.max(0,picked));
    const field=content.querySelector('#entry');
    if(field && !state.settings.touch && !state.busy){
      field.focus({preventScroll:true});
      if(page==='name')field.select();
    }
  }
  function message(){
    const text=warning||state.status||'';
    if(notice.textContent!==text)notice.textContent=text;
    const hidden=!text || showingHelp;
    if(notice.hidden!==hidden)notice.hidden=hidden;
  }
  function entryError(text) {
    warning=text;
    message();
    content.querySelector('#entry').focus({preventScroll:true});
  }
  function submit() {
    if(page==='seed'){
      const seed=parseSeed(draft.trim());
      if(seed===null) return entryError('Use a whole number from −2147483648 to 2147483647.');
      action('generate',seed);
    }else{
      if(!validName(draft))return entryError('Use 1–24 visible characters without angle brackets.');
      action('saveName',draft.trim());
    }
  }
  function type(id,val) {
    const field=content.querySelector('#entry');
    if(!field)return;
    if(id==='erase')draft=Array.from(draft).slice(0,-1).join('');
    else if(id==='clear')draft='';
    else if(Array.from(draft).length < (page==='seed'?11:24)){
      if(val==='-')draft=draft.startsWith('-')?draft.slice(1):'-'+draft;
      else draft+=val;
    }
    warning='';
    field.value=draft;
  }
  function activate(button) {
    if(!button || button.disabled || state.busy)return;
    const {action:id,val}=button.dataset;
    warning='';
    if(id==='help'||id==='closeHelp'){
      showingHelp=id==='help';
      if(showingHelp)helpIndex=picked;
      picked=showingHelp?0:helpIndex;
      renderMenu();
    }else if(id==='type'||id==='erase'||id==='clear')type(id,val);
    else if(id==='submitEntry')submit();
    else if(id==='leaderboard')action(id,Number(val));
    else if(id==='bless')action(id,val==='fast');
    else if(id)action(id,val);
  }
  function navigate(direction) {
    if(!state || state.busy || isLive(page))return;
    if(direction==='back'){
      if(showingHelp)activate(buttons[0]);
      else action('back');
    }else if(direction==='ok')activate(buttons[picked]);
    else if(buttons.length){
      const delta=direction==='up'||direction==='left'?-1:1;
      let i=picked+delta;
      if(editing() && /up|down/.test(direction) && picked>0){
        const width=page==='seed'?3:10;
        i=Math.min(buttons.length-1,Math.max(0,picked+delta*width));
      }
      pick(i,true);
    }
  }
  function keydown(e) {
    if(!state || isLive(page) || e.altKey || e.metaKey || e.ctrlKey)return;
    const input=e.target.id==='entry';
    if(editing() && !input && (e.key.length===1||e.key==='Backspace')){
      if(state.busy)return;
      if(e.key==='Backspace')type('erase');
      else if(page==='name'||/[0-9-]/.test(e.key))type('type',e.key);
      e.preventDefault();
      pick(0);
      return;
    }
    if(input && e.key!=='Enter' && e.key!=='Escape' && e.key!=='ArrowDown')return;
    const directions={ArrowUp:'up',ArrowDown:'down',ArrowRight:'right',ArrowLeft:'left',
      Escape:'back',Enter:'ok',' ':'ok',w:'up',a:'left',s:'down',d:'right'};
    const dir=directions[e.key];
    if(dir){
      e.preventDefault();e.stopPropagation();
      if((dir==='ok'||dir==='back')&&e.repeat)return;
      if(input && dir==='ok'){if(!state.busy)submit();}
      else if(input && dir==='down')pick(0,true);
      else navigate(dir);
    }else if((page==='pause'||page==='result') && !showingHelp && e.code==='KeyR' && !e.repeat && !state.busy){
      action('retry');
    }
  }
  window.addEventListener('blur', resetTouch);
  window.addEventListener('resize',()=>{stickRect=undefined;});
  document.addEventListener('keydown',keydown);
  content.addEventListener('input',e=>{
    if(e.target.id!=='entry')return;
    draft=e.target.value;
    warning='';
    pick(0);
  });
  content.addEventListener('focusin',e=>{
    const i=buttons.indexOf(e.target);
    if(i>=0 && picked!==i)pick(i);
  });
  content.addEventListener('pointermove',e=>{
    if(e.pointerType!=='mouse' || !buttons.length)return;
    const i=buttons.indexOf(e.target.closest('button'));
    if(i>=0 && picked!==i)pick(i);
  });
  content.addEventListener('click',e=>e.target.id==='map-overlay'?action('map'):activate(e.target.closest('button')));
  content.addEventListener('pointerdown',e=>{
    const target=e.target.closest('[data-pad]');
    if(!target || !isLive(page))return;
    e.preventDefault();
    target.setPointerCapture(e.pointerId);
    if(target.dataset.pad==='move'){
      stickId=e.pointerId;
      moveFinger(e);
    }else if(target.dataset.pad==='fire'){
      fireId=e.pointerId;
      touch.fire=true;
      action('fire');
    }else action(target.dataset.pad);
  });
  content.addEventListener('pointermove',e=>{if(e.pointerId===stickId)moveFinger(e);});
  for(const type of ['pointercancel','pointerup','lostpointercapture'])content.addEventListener(type,release);

  function update(next) {
    state=next;
    const changed=state.page!==page;
    if(changed){
      content.inert=false;
      page=state.page;
      buttons=[];
      picked=-1;
      draft=page==='name'?state.weekly?.name||'':'';
      warning='';
      showingHelp=false;
      signature='';
      resetTouch();
      root.dataset.page=page;
      root.classList.toggle('live',isLive(page));
      root.classList.toggle('painting',!isLive(page) && !state.trial);
    }
    if(isLive(page)){
      if(hud.update(state,changed))resetTouch();
    }else{
      const w=state.weekly;
      const current=[page,document.fullscreenElement!=null,state.busy,w?.week,w?.name,w?.page,w?.receipt?.rank,
        state.settings.music,state.settings.effects,state.settings.light,state.settings.touch,state.bestMs,state.converted].join('/');
      if(signature!==current){
        signature=current;
        content.inert=!!state.busy;
        renderMenu();
      }
      if(page==='loading'){
        const progress=content.querySelector('progress');
        const value=Math.max(0,Math.min(1,state.progress||0));
        if(progress.value!==value)progress.value=value;
      }
    }
    message();
  }
  return {update,touch,navigate,impact:hud.impact,event:hud.event};
}
