import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { generate } from '../game/dungeon.js';
import { offset, zero } from '../game/course.js';
import { Trial } from '../game/trial.js';

const catalog=JSON.parse(readFileSync(new URL('../../shared/catalog.json',import.meta.url)));
const map=generate(catalog,42);
const marker=kind=>map.markers.findIndex(m=>m.kind===kind);
const right={x:1,y:0};

// Simultaneous bolts and held movement on a slow frame must still produce
// one death, one penalty and an exact checkpoint landing.
function fatal(t,elapsed,expected) {
  const deaths=t.deaths;
  assert.ok(t.clear(t.player) && !t.protected);
  t.hp=1;
  for (let i=0;i<2;i++) t.shots.push({pos:t.player,hostile:true,velocity:zero,life:1});
  t.stepFrame(.12,elapsed,{move:right,use:true});
  assert.equal(t.deaths,deaths+1);
  assert.equal(t.ms,Math.trunc(elapsed)+5000*t.deaths);
  assert.equal(t.hp,t.maxHealth);
  assert.deepEqual(t.player,expected);
  assert.ok(t.clear(t.player) && !t.ended && t.protected);
}

test('only fully open gates compete with the starting point, including after backtracking',()=>{
  const [sun,twins]=map.gates;
  for (const [used,where,destination] of [
    [[],0,'start'],
    [[...sun.switches,twins.switches[0]],1,0],
    [[...sun.switches,...twins.switches],1,1],
    [[...sun.switches,...twins.switches],0,0],
    [[...sun.switches,...twins.switches],'start','start']
  ]) {
    const t=new Trial(catalog,map);
    for (const i of used) t.used[i]=true;
    const point=i=>i==='start'?t.start:t.gates[i];
    t.player=offset(point(where),right,2);
    fatal(t,20000.8,point(destination));
    assert.deepEqual(t.lastRespawn,{kind:'respawn',id:String(destination),atMs:25000});
    assert.ok(used.every(i=>t.used[i]));
  }
});

test('a lethal trap leaves the room spent, preserves progress and clears disabling effects',()=>{
  const t=new Trial(catalog,map,'warrior');
  const trap=t.objects.find(o=>o.id===14);
  t.player=t.point(marker('upgrade'));
  t.step(.01,1000,{use:true});
  t.choose(false);
  t.objects[0].used=true;
  t.foes[0].hp=0;
  t.foes[1].hp=2;
  t.player=trap.pos;
  t.hp=1;
  t.skillRecharge=4;
  t.rooted=t.slow=1;
  trap.warning=.005;
  t.step(.01,15000);
  assert.deepEqual(t.player,t.start);
  assert.ok(trap.used && t.objects[0].used && t.pierce);
  assert.equal(t.foes[0].hp,0);
  assert.equal(t.foes[1].hp,2);
  assert.ok(!t.rooted && !t.slow && !t.hurt && !t.nearby && t.near<0);
  assert.ok(t.skillRecharge>3.9);
  assert.equal(t.ward,2);
  assert.equal(t.hit(),false);
  for (let i=1;i<=121;i++) t.step(1/60,15000+i*1000/60);
  assert.ok(!t.protected && t.hit());
  assert.equal(t.hp,t.maxHealth-1);
});

test('weekly splits and final time include each penalty exactly once',()=>{
  const t=new Trial(catalog,map,'archer',true);
  t.foes=[];
  const [sun,left,rightSeal]=map.gates.flatMap(g=>g.switches);
  function use(i,elapsed) {
    t.player=t.point(i);
    t.stepFrame(.02,elapsed,{use:true});
  }
  fatal(t,10000,t.start);
  for (let i=1;i<=121;i++) t.step(1/60,10000+i*1000/60);
  use(sun,60000);
  assert.ok(t.open(0));
  t.player=offset(t.gates[0],right,2);
  fatal(t,85000,t.gates[0]);
  use(left,123000);
  use(rightSeal,171000);
  use(marker('exit'),215000);
  assert.equal(t.penaltyMs,10000);
  assert.equal(t.ms,225000);
  assert.ok(t.won && t.ended);
  assert.deepEqual(t.events,[
    {kind:'respawn',id:'start',atMs:15000},
    {kind:'switch',id:String(sun),atMs:65000},
    {kind:'respawn',id:'0',atMs:95000},
    {kind:'switch',id:String(left),atMs:133000},
    {kind:'switch',id:String(rightSeal),atMs:181000},
    {kind:'exit',id:'exit',atMs:225000}
  ]);
});
