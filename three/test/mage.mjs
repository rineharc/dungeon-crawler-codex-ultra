import { readFileSync } from 'node:fs';
import { diff, sq, unit, zero } from '../game/course.js';
import { generate } from '../game/dungeon.js';
import { roomAt, route, Trial } from '../game/trial.js';

const catalog=JSON.parse(readFileSync(new URL('../../shared/catalog.json',import.meta.url)));
const distance=(a,b)=>Math.sqrt(sq(a,b));
const hz=60;

// Clear the reachable starting packs in rooms 1–4 using only movement and
// continuous Moonbolt. Back away from the nearest visible foe while firing.
function fight(map,manual) {
  const t=new Trial(catalog,map,'mage');
  const room=e=>roomAt(map,e.pos);
  const pack=t.foes.filter(e=>room(e)<=4 && route(t,t.player,e.pos))
    .sort((a,b)=>room(a)-room(b));
  const range=manual ? 15.5 : 9.8;
  let tick, hits=0, quiet=0, path=[], goal, previous;
  let lastProgress=0, lastAim=0, advanceUntil=0;
  t.effect=cue=>{if (cue==='hurt' || cue==='fall') hits++;};
  t.impact=()=>{lastProgress=lastAim=tick;};

  for (tick=1; tick<=180*hz && !t.ended && !t.deaths; tick++) {
    const next=pack.find(e=>e.hp>0);
    let target, nearest=range;
    for (const e of t.foes) {
      if (!e.hp || e.hidden) continue;
      const d=distance(e.pos,t.player);
      if (d<=nearest && t.visible(t.player,e.pos)) {
        target=e;
        nearest=d;
      }
    }

    // Step past corners that block shots. Push through a doorway if repeated
    // target changes have kept us from landing a hit for ten seconds.
    if (target && tick-lastProgress>10*hz) {
      advanceUntil=tick+.8*hz;
      lastProgress=tick;
    }
    if (previous!==target) lastAim=tick;
    previous=target;
    if (target && tick-lastAim>2*hz) {
      advanceUntil=tick+.4*hz;
      lastAim=tick;
    }
    if (tick<advanceUntil) target=null;

    let move=zero, aim=zero;
    if (target) {
      path=[];
      if (manual) aim=unit(diff(target.pos,t.player));
      if (nearest<range-.7) move=unit(diff(t.player,target.pos));
    } else if (next) {
      if (goal!==next || !path.length || tick%hz===0) {
        goal=next;
        path=route(t,t.player,next.pos) ?? [];
      }
      while (path.length && distance(path[0],t.player)<.16) path.shift();
      move=unit(diff(path[0] ?? next.pos,t.player));
    }
    // Give incoming attacks a second to land before counting a clear.
    quiet=next || target ? 0 : quiet+1;
    if (quiet>hz) return {clear:true,hits};
    t.stepFrame(1/hz,1000*tick/hz,{move,aim,fire:true});
  }
  return {clear:false,hits,timeout:!t.ended && !t.deaths};
}

function measure(manual) {
  const runs=100;
  let clears=0, untouched=0, timeouts=0, hits=0;
  for (let seed=0; seed<runs; seed++) {
    const result=fight(generate(catalog,seed),manual);
    if (result.clear) clears++;
    if (result.clear && !result.hits) untouched++;
    if (result.timeout) timeouts++;
    hits+=result.hits;
  }
  return {style:manual ? 'aim kite' : 'F kite',runs,clears,untouched,timeouts,hits};
}

console.table([measure(false),measure(true)]);
