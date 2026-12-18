import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { generate } from '../game/dungeon.js';
import { diff, sq, unit } from '../game/course.js';
import { Trial, roomAt } from '../game/trial.js';

const catalog=JSON.parse(readFileSync(new URL('../../shared/catalog.json',import.meta.url)));
const spawns=map=>map.markers.filter(m=>m.kind==='melee'||m.kind==='ranged');

test('each generated spawn has mixed support, clear footing and a safe start across 1,000 seeds',()=>{
  for (let seed=0;seed<1000;seed++) {
    const map=generate(catalog,seed);
    const t=new Trial(catalog,map);
    const anchors=spawns(map);
    const occupied=[...t.points,...t.objects.map(o=>o.pos)];
    const packs=new Map();
    for (const [i,e] of t.foes.entries()) {
      if (i<anchors.length) {
        assert.equal(roomAt(map,e.pos),anchors[i].room);
        packs.set(e.pack,[e]);
      } else {
        const group=packs.get(e.pack);
        assert.ok(t.clear(e.pos) && t.visible(group[0].pos,e.pos));
        assert.equal(roomAt(map,e.pos),roomAt(map,group[0].pos));
        assert.ok(occupied.every(p=>sq(p,e.pos)>=16));
        assert.ok(e.model!==9 && e.model!==10);
        group.push(e);
        occupied.push(e.pos);
      }
    }
    assert.equal(packs.size,anchors.length);
    for (const group of packs.values()) {
      const room=roomAt(map,group[0].pos);
      const solo=anchors.filter(m=>m.room===room).length===1;
      assert.equal(group.length,solo?3:2,'Seed '+seed+' room '+room);
      assert.ok(group.some(e=>e.ranged) && group.some(e=>!e.ranged));
    }
    t.step(1/60,16);
    assert.ok(t.foes.every(e=>e.pack && !e.pack.target),'Early alert on seed '+seed);
  }
});

test('packs repeat across heroes and leave the weekly map and original encounters intact',()=>{
  for (const seed of [42,-756,-2147483648,2147483647]) {
    const map=generate(catalog,seed), before=JSON.stringify(map);
    const t=new Trial(catalog,map);
    const weekly=new Trial(catalog,map,'mage',true);
    assert.deepEqual(t.foes,new Trial(catalog,map,'archer').foes);
    assert.equal(weekly.foes.length,spawns(map).length);
    assert.ok(weekly.foes.every(e=>!e.pack && !e.openingRange && !e.cool));
    const identity=e=>[e.pos,e.model,e.ranged];
    assert.deepEqual(t.foes.slice(0,weekly.foes.length).map(identity),weekly.foes.map(identity));
    assert.equal(JSON.stringify(map),before);
  }
});

test('a long Moonbolt alerts the whole pack and the opening cast can be dodged',()=>{
  for (const dodge of [false,true]) {
    const t=new Trial(catalog,generate(catalog,42),'mage');
    const pack=t.foes.filter(e=>e.pack===t.foes[0].pack);
    const caster=pack.find(e=>e.ranged);
    // Aim down the west passage from outside the entire group's sight.
    t.player={x:-1.5,y:-4};
    assert.ok(t.clear(t.player) && sq(t.player,caster.pos)>16**2);
    t.step(1/60,16,{fire:true,aim:unit(diff(caster.pos,t.player))});
    for (let i=2;i<=75;i++) t.step(1/60,i*1000/60);
    assert.equal(caster.hp,caster.maxHp-1);
    assert.ok(pack.every(e=>e.walked>0));
    assert.ok(caster.wind>0 && !caster.openingRange);
    assert.ok(sq(caster.pos,t.player)>caster.profile.range**2);
    assert.equal(t.hp,6);
    for (let i=76;i<=130;i++) t.step(1/60,i*1000/60,dodge?{move:{x:1,y:0}}:{});
    assert.equal(t.hp,dodge?6:5);
  }
});
