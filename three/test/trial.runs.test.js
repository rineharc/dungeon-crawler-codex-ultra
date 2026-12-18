import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { generate, tutorial } from '../game/dungeon.js';
import { cell, heroes, route, Trial } from '../game/trial.js';
import { carefulPilot, distance } from './pilot.js';

const catalog=JSON.parse(readFileSync(new URL('../../shared/catalog.json',import.meta.url)));
const marker=(t,kind)=>t.map.markers.findIndex(m=>m.kind===kind);
const point=(t,kind)=>t.point(marker(t,kind));
const delta=(a,b)=>({x:a.x-b.x,y:a.y-b.y});

test('cell coordinates round positive and negative boundaries toward even tiles',()=>{
  assert.deepEqual(cell({x:-1,y:1}),{x:0,y:0});
  assert.deepEqual(cell({x:-3,y:3}),{x:-2,y:2});
  assert.deepEqual(cell({x:5,y:-5}),{x:2,y:-2});
});

test('First Light, guarded shortcut, retry and respawn',()=>{
  const map=tutorial(catalog);
  const t=new Trial(catalog,map);
  const start=t.player, exit=point(t,'exit');
  assert.equal(t.advanced,false);
  assert.equal(t.objects.length,0);
  assert.deepEqual(t.foes.map(e=>e.name),['Warden','Sentinel']);
  assert.equal(route(t,start,exit),null);

  let tick=0;
  function walk(target) {
    const path=route(t,t.player,target);
    assert.ok(path);
    for (const p of path) {
      while (!t.ended && distance(t.player,p)>.1) {
        const d=distance(t.player,p);
        t.stepFrame(1/60,++tick*1000/60,{
          move:{x:(p.x-t.player.x)/d,y:(p.y-t.player.y)/d},fire:true,use:true
        });
        if (t.offer>=0) t.choose(true);
        assert.ok(tick<18000,'First Light stuck');
      }
    }
  }
  walk(point(t,'upgrade'));
  assert.equal(t.swift,true);
  walk({x:t.gates[0].x,y:t.gates[0].y-1});
  for (let i=0;i<24;i++) t.step(1/60,++tick*1000/60,{move:{x:0,y:1},dash:true});
  assert.ok(t.player.y<t.gates[0].y && t.clear(t.player));
  walk(point(t,'switch'));
  assert.ok(t.open(0));
  walk(t.center(3));
  walk(exit);
  assert.ok(t.won && t.hp>0);
  const end=t.ms;
  t.stepFrame(1,end+1000);
  assert.equal(t.ms,end);
  assert.deepEqual(t.events.map(e=>e.id),['2','exit']);

  const retry=new Trial(catalog,map);
  assert.deepEqual(retry.player,start);
  assert.ok(!retry.upgraded && !retry.open(0) && !retry.ms && !retry.ended);
  retry.player=retry.foes.find(e=>!e.ranged).pos;
  for (let n=1;n<1500 && !retry.deaths;n++) retry.step(1/60,n*1000/60);
  assert.ok(retry.hp===6 && !retry.ended && !retry.won);
  assert.deepEqual(retry.player,start);
  assert.deepEqual(retry.events,[{kind:'respawn',id:'start',atMs:retry.elapsedMs+5000}]);
  const fresh=new Trial(catalog,map);
  assert.equal(fresh.hp,6);
  assert.equal(fresh.deaths,0);
  assert.equal(fresh.ms,0);
  assert.equal(fresh.lastRespawn,null);
});

test('solid seals stop dashes straight on, diagonally and at the edges',()=>{
  for (const seed of [0,42,-756]) {
    const t=new Trial(catalog,generate(catalog,seed));
    for (const [g,gate] of t.gates.entries()) {
      const j=t.map.joins[t.map.gates[g].join];
      const a=t.map.rooms[j.a],b=t.map.rooms[j.b];
      const {x,y}=delta(b,a);
      for (const side of [-1,0,1]) {
        for (const dir of [-1,0,1]) {
          t.player={x:gate.x-2*x+2*side*y,y:gate.y-2*y-2*side*x};
          t.recharge=0;
          assert.ok(t.clear(t.player));
          t.step(.2,t.ms+200,{move:{x:x+dir*y,y:y-dir*x},dash:true});
          const v=delta(t.player,gate);
          assert.ok(t.clear(t.player) && v.x*x+v.y*y<0);
        }
      }
    }
  }
});

// Use real inputs, enemies, cooldowns and single-use healing fountains.
function race(t,reverse,hz) {
  const go=carefulPilot(t,reverse,hz);
  const cues=new Set();
  t.effect=cue=>cues.add(cue);
  function travel(target) {
    go(target);
    assert.equal(t.deaths,0,'Hero died after '+t.ms+' ms');
  }
  travel(point(t,'upgrade'));
  assert.ok(reverse ? t.pierce : t.swift);
  const exit=point(t,'exit'), expected=[];
  for (const [g,gate] of t.map.gates.entries()) {
    for (const marker of reverse ? [...gate.switches].reverse() : gate.switches) {
      assert.ok(!t.open(g));
      assert.equal(route(t,t.player,exit),null);
      travel(t.point(marker));
      expected.push(['switch',String(marker)]);
    }
    assert.ok(t.open(g));
  }
  travel(exit);
  assert.ok(t.won && t.ended);
  assert.equal(t.events.at(-1).atMs,t.ms);
  assert.deepEqual(t.events.map(e=>[e.kind,e.id]),[...expected,['exit','exit']]);
  assert.ok(t.events.every((event,i)=>Number.isInteger(event.atMs) && event.atMs>(i?t.events[i-1].atMs:0)));
  assert.ok(cues.has('warning') && cues.has('shatter') && cues.has(t.hero.model==='mage'?'blink':'dash'));
}

for (const seed of [0,42,-756]) {
  const map=generate(catalog,seed);
  for (const hero of heroes) {
    test('seed '+seed+' · '+hero.name+' completes both switch orders and blessings',()=>{
      for (const reverse of [false,true]) race(new Trial(catalog,map,hero.model),reverse,reverse ? 30 : 60);
    });
  }
}

test('weekly replay uses the same objectives under classic rules',()=>{
  const map=generate(catalog,42);
  const original=JSON.stringify(map);
  race(new Trial(catalog,map,'mage',true),false,60);
  assert.equal(JSON.stringify(map),original);
});
