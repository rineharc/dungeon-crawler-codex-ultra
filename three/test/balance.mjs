import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { generate } from '../game/dungeon.js';
import { heroes, Trial } from '../game/trial.js';
import { distance, pilot, react } from './pilot.js';

const catalog=JSON.parse(readFileSync(new URL('../../shared/catalog.json',import.meta.url)));
const seeds=[42,0,-756,1,7,17,2718,2026,12345,-100];
const maps=seeds.map(seed=>generate(catalog,seed));

// Keep the original run test's travel dashes and point-blank skills as a
// fixed comparison for the pilot that reacts to incoming attacks.
const styles={
  'Hold fire': (_,move)=>({move,fire:true,use:true}),
  'Rush': (t,move,d)=>({
    move,fire:true,use:true,dash:d>5.1,
    skill:!t.skillRecharge && t.foes.some(e=>e.hp>0 && distance(e.pos,t.player)<5)
  }),
  'React': react
};

function measure(hero,controls) {
  let runs=0,clears=0,untouched=0,hits=0;
  for (const map of maps) for (const reverse of [false,true]) {
    const t=new Trial(catalog,map,hero);
    const travel=pilot(t,reverse,60,controls);
    const marker=kind=>map.markers.findIndex(m=>m.kind===kind);
    const switches=map.gates.flatMap(g=>reverse?[...g.switches].reverse():g.switches);
    let damage=0;
    t.effect=cue=>{if (cue==='hurt' || cue==='fall') damage++;};
    for (const id of [marker('upgrade'),...switches,marker('exit')]) {
      travel(t.point(id));
      if (t.ended || t.deaths) break;
    }
    assert.ok(t.ended || t.deaths,'Unfinished run on seed '+map.seed);
    runs++;
    if (t.won) clears++;
    if (!damage) untouched++;
    hits+=damage;
  }
  return {runs,clears,untouched,hits};
}

const rows=[];
for (const [style,controls] of Object.entries(styles)) {
  for (const hero of heroes) rows.push({style,hero:hero.name,...measure(hero,controls)});
}
console.table(rows);
