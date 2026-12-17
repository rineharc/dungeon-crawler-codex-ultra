export function controls(canvas,s,ui,action){
  const down=new Set(), taps=new Set();
  let mouse=null,shot=null,prev={},heldMap=false;
  const live=()=>['play','intro','countdown'].includes(s.page);
  const clear=()=>{down.clear();taps.clear();mouse=shot=null;heldMap=false;};
  const actions={Space:'dash',ShiftLeft:'dash',ShiftRight:'dash',KeyQ:'skill',KeyE:'interact',KeyF:'fire'};
  window.addEventListener('keydown',e=>{
    if(e.ctrlKey||e.metaKey||e.altKey||e.defaultPrevented)return;
    if(e.code==='F11'){e.preventDefault();if(!e.repeat)action('fullscreen');return;}
    if(!live())return;
    const k=e.code;
    if(['Space','Tab','Enter'].includes(k)||k.startsWith('Arrow'))e.preventDefault();
    if(e.repeat)return;
    if(k==='Escape')return action('pause');
    if(k==='Enter' && s.page==='intro')return action('skip');
    if(k==='KeyR')return action('retry');
    if(['Minus','Equal','Digit0','NumpadAdd','NumpadSubtract','Numpad0'].includes(k))
      return action('zoom',k.endsWith('0')?0:(k==='Equal'||k==='NumpadAdd'?1:-1));
    if(s.trial.offer>=0 && /^(Digit|Numpad)[12]$/.test(k))return action('bless',k.endsWith('1'));
    down.add(k);
    if(actions[k])taps.add(actions[k]);
  });
  window.addEventListener('keyup',e=>down.delete(e.code));
  window.addEventListener('blur',clear);
  canvas.oncontextmenu=e=>e.preventDefault();
  canvas.addEventListener('wheel',e=>{
    if(!live()||e.ctrlKey||e.metaKey)return;
    e.preventDefault();
    if(e.deltaY)action('zoom',-Math.sign(e.deltaY)*Math.min(1,Math.abs(e.deltaY)/50));
  },{passive:false});
  canvas.onpointerdown=e=>{
    if(!live()||e.pointerType==='touch'||s.trial.offer>=0)return;
    if(e.button===2){taps.add('dash');return;}
    if(e.button===0){
      e.preventDefault();
      canvas.setPointerCapture(e.pointerId);
      mouse=shot={x:e.clientX,y:e.clientY};
    }
  };
  canvas.onpointermove=e=>{if(mouse)mouse={x:e.clientX,y:e.clientY};};
  canvas.onlostpointercapture=canvas.onpointercancel=()=>{mouse=null;};

  function pad(){
    const gp=Array.from(navigator.getGamepads?.()||[]).find(g=>g?.connected);
    if(!gp){prev={};return {};}
    const button=i=>!!gp.buttons[i]?.pressed;
    const axis=i=>Math.abs(gp.axes[i]||0)>.18?gp.axes[i]:0;
    const x=axis(0)+Number(button(15))-Number(button(14));
    const y=-axis(1)+Number(button(12))-Number(button(13));
    const keys={up:y>.55,down:y<-.55,left:x<-.55,right:x>.55,ok:button(0),
      back:button(1),start:button(9),retry:button(8),use:button(2),skill:button(6),fast:button(4),prism:button(5)};
    const pressed=k=>keys[k]&&!prev[k];
    if(!live()){
      for(const k of ['back','up','down','left','right','ok'])if(pressed(k)){ui.navigate(k);break;}
      if(pressed('start') && s.page==='pause')ui.navigate('back');
    }else if(pressed('back')||pressed('start'))action('pause');
    else if(pressed('retry'))action('retry');
    else if(pressed('use') && s.page==='intro')action('skip');
    else if(s.trial.offer>=0){
      if(pressed('fast')||pressed('prism'))action('bless',pressed('fast'));
    }else{
      if(pressed('ok'))taps.add('dash');
      if(pressed('skill'))taps.add('skill');
      if(pressed('use'))taps.add('interact');
    }
    prev=keys;
    return {x,y,aim:{x:axis(2),y:-axis(3)},fire:button(7),map:button(3)};
  }
  function command(gamepad,renderer){
    const key=(...codes)=>Number(codes.some(code=>down.has(code)));
    const move={x:key('KeyD','ArrowRight')-key('KeyA','ArrowLeft')+(gamepad.x||0)+ui.touch.move.x,
      y:key('KeyW','ArrowUp')-key('KeyS','ArrowDown')+(gamepad.y||0)+ui.touch.move.y};
    if(down.has('KeyC')){move.x*=.36;move.y*=.36;}
    const target=mouse||shot;
    const hit=target?renderer.aim(target.x,target.y):null;
    const aim=hit?{x:hit.x-s.trial.player.x,y:hit.y-s.trial.player.y}:gamepad.aim;
    const fire=!!(target||ui.touch.fire||down.has('KeyF')||taps.has('fire')||gamepad.fire||aim?.x||aim?.y);
    const result={move,aim,fire,dash:taps.has('dash'),skill:taps.has('skill'),use:taps.has('interact')};
    heldMap=!!(down.has('Tab')||gamepad.map);
    taps.clear();shot=null;
    return result;
  }
  return {clear,pad,command,tap:id=>taps.add(id),get map(){return heldMap;}};
}
