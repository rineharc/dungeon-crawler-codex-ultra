import {content} from './content.js';

// Audio is optional. Unlock the mixer in the first user gesture and decode each
// sound once. Multiple voices can share a buffer, including rapid-fire shots.
export function mixer(settings){
  let context,music,effects;
  const samples=new Map();
  function sample(name){
    if(!samples.has(name))samples.set(name,content('sound-'+name)
      .then(uri=>fetch(uri)).then(r=>r.arrayBuffer()).then(b=>context.decodeAudioData(b)));
    return samples.get(name);
  }
  function level(){
    if(!context)return;
    music.gain.setTargetAtTime(settings.music*.54,context.currentTime,.025);
    effects.gain.setTargetAtTime(settings.effects*.8,context.currentTime,.025);
  }
  function play(cue){
    if(!context || document.hidden)return;
    const loop=cue==='music';
    sample(cue==='reflect'?'spark':cue).then(buffer=>{
      const voice=context.createBufferSource();
      voice.buffer=buffer;
      voice.loop=loop;
      voice.connect(loop?music:effects);
      voice.start();
    }).catch(()=>{});
  }
  function unlock(){
    if(!globalThis.AudioContext)return;
    if(!context){
      try{context=new AudioContext();}catch{return;}
      music=context.createGain();effects=context.createGain();
      music.connect(context.destination);effects.connect(context.destination);
      level();play('music');
    }
    if(context.state==='suspended')context.resume().catch(()=>{});
  }
  document.addEventListener('visibilitychange',()=>{
    if(context)(document.hidden?context.suspend():context.resume()).catch(()=>{});
  });
  window.addEventListener('pointerdown',unlock);
  window.addEventListener('keydown',unlock);
  return {play,level,unlock};
}
