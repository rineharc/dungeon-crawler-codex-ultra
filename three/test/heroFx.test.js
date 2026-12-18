import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Scene, Vector3 } from 'three';
import { heroFx } from '../game/heroFx.js';
import { generate, tutorial } from '../game/dungeon.js';
import { Trial } from '../game/trial.js';

const catalog=JSON.parse(readFileSync(new URL('../../shared/catalog.json',import.meta.url)));
const map=generate(catalog,42);

function setup(model, course=map, weekly=false) {
  const t=new Trial(catalog,course,model,weekly);
  const scene=new Scene();
  const marker=new Vector3(t.player.x+.5,2,-t.player.y);
  const fx=heroFx(scene,t,{marker});
  t.effect=fx.event;
  t.impact=fx.impact;
  let time=0;
  function update(dt) {
    fx.update(time+=dt,dt);
    scene.traverseVisible(m=>{
      if (!m.isInstancedMesh) return;
      assert(m.count>0 && m.count<=m.instanceMatrix.count);
      assert(m.instanceMatrix.array.every(Number.isFinite),m.name);
    });
  }
  update(0);
  return {t,scene,marker,update,get:name=>scene.getObjectByName(name)};
}

test('the color attributes for instanced skills exist before the first cast',()=>{
  for(const [hero,name] of [['warrior','Cleave'],['archer','Volley'],['mage','Ward']]){
    const mesh=setup(hero).get(name);
    assert.equal(mesh.visible,false);
    assert.equal(mesh.instanceColor?.count,mesh.instanceMatrix.count);
  }
});

test('Cleave remembers the start position and Prism state, Aegis follows the player', () => {
  const {t,update,get}=setup('warrior');
  t.stepFrame(.01,10,{skill:true,fire:true,aim:{x:1,y:0}});
  const before=t.player.x;
  t.pierce=true;
  t.stepFrame(.08,90,{move:{x:1,y:0}});
  update(.09);
  assert(get('Cleave').visible);
  assert(!get('Prism cleave').visible);
  assert.equal(get('Cleave').instanceMatrix.array[12],before);
  assert.equal(get('Aegis').instanceMatrix.array[12],Math.fround(t.player.x));
  for(let i=1;i<=5;i++)t.stepFrame(.1,90+i*100);
  t.stepFrame(.01,600,{fire:true});
  update(.51);
  assert(!get('Cleave').visible);
  assert(get('Prism cleave').visible);
  for(let i=1;i<=12;i++)t.stepFrame(.1,600+i*100);
  update(1.2);
  assert(!get('Prism cleave').visible);
  assert(!get('Aegis').visible);
});

test('the charge shield follows dash direction while the longer Cleave follows aim',()=>{
  const {t,update,get}=setup('warrior');
  const shield=get('Shield Charge');
  assert.ok(!shield.visible);
  t.stepFrame(.01,10,{dash:true,move:{x:0,y:1},aim:{x:0,y:-1},fire:true});
  t.stepFrame(.14,150,{aim:{x:0,y:-1}});
  update(.15);
  assert.ok(shield.visible && get('Cleave').visible);
  const matrix=shield.instanceMatrix.array;
  assert.equal(matrix[14],Math.fround(-t.player.y));
  assert.equal(matrix[10],1.25);
  assert.ok(get('Cleave').instanceMatrix.array[10]<-3.4);
  t.stepFrame(.13,280);
  update(.13);
  assert.ok(!shield.visible);
  assert.ok(Math.abs(get('Cleave').instanceMatrix.array[10]+4.1)<.01);
  assert.equal(setup('mage').get('Shield Charge'),undefined);
});

test('Volley fans seven arrows out of the bow, then tracks the simulated projectile locations', () => {
  const {t,update,get,marker}=setup('archer');
  t.stepFrame(.02,20,{skill:true,aim:{x:0,y:1}});
  update(.02);
  assert(get('Volley').visible);
  const arrows=get('Quickshot');
  assert.equal(arrows.count,7);
  for(let i=0;i<7;i++) assert.equal(arrows.instanceMatrix.array[16*i+12],marker.x);
  t.stepFrame(.12,140);
  update(.12);
  assert.equal(arrows.count,7);
  assert.equal(get('Projectile trails').count,7);
  for(let i=0;i<7;i++){
    const {pos}=t.shots[i];
    assert.equal(arrows.instanceMatrix.array[16*i+12],Math.fround(pos.x));
    assert.equal(arrows.instanceMatrix.array[16*i+14],Math.fround(-pos.y));
  }
});

test('Blink marks the departure and its free Nova can overlap a later manual cast',()=>{
  const {t,update,get}=setup('mage',tutorial(catalog));
  const move={x:0,y:1};
  const departure=t.player;
  t.foes[0].pos={x:departure.x,y:departure.y-1};
  t.stepFrame(.01,10,{dash:true,move});
  const arrival=t.player;
  update(.01);
  const ring=get('Blink');
  assert.ok(ring.visible && arrival.y>departure.y);
  assert.equal(ring.instanceMatrix.array[14],Math.fround(-departure.y));
  assert.ok(get('Nova').visible && !t.power && !t.skillRecharge);
  t.stepFrame(.08,90,{skill:true});
  update(.08);
  const waves=get('Nova').parent.children.filter(m=>m.name==='Nova');
  assert.deepEqual(waves.map(w=>w.position.z),[-departure.y,-arrival.y]);
  assert.ok(waves.every(w=>w.visible) && t.skillRecharge>5);
  update(.3);
  update(.01);
  assert.ok(!ring.visible);
  update(.14);
  assert.ok(!waves[0].visible && waves[1].visible);
  update(.1);
  assert.ok(!waves[1].visible);
});

test('Haste trails follow the Archer only while moving after a dash',()=>{
  const {t,update,get}=setup('archer',tutorial(catalog));
  const move={x:0,y:1};
  t.stepFrame(.1,100,{dash:true,move});
  update(.1);
  const trail=get('Haste');
  assert.ok(!trail.visible);
  t.stepFrame(.14,240,{move});
  update(.14);
  assert.ok(trail.visible && trail.instanceMatrix.array[14]===Math.fround(-t.player.y));
  t.stepFrame(.01,250);
  update(.01);
  assert.ok(t.haste>0 && !trail.visible);
});

test('Nova and Blink emit splinters, stasis freezes hostile shots and suppresses slow', () => {
  const {t,update,get}=setup('mage');
  t.stepFrame(.01,10,{fire:true,skill:true,dash:true});
  update(.01);
  assert(get('Nova').visible);
  assert(get('Moonbolts and splinters').count>=19);
  t.shots.push({pos:t.player,velocity:{x:4,y:4},life:1.8,hostile:true});
  t.stasis=1;
  t.slow=.4;
  update(.01);
  const values=get('Hostile bolts').instanceMatrix.array.slice();
  update(.1);
  assert.deepEqual(get('Hostile bolts').instanceMatrix.array,values);
  assert(!get('Bindings').visible);
  t.stasis=0;
  t.ward=1;
  update(.1);
  assert(get('Bindings').visible && get('Ward').visible);
  assert.notDeepEqual(get('Hostile bolts').instanceMatrix.array,values);
});

test('death particles and a finite gate pulse work on classic and expanded courses', () => {
  for(const [course,weekly] of [[map,false],[map,true],[tutorial(catalog),false]]) {
    const {t,scene,update,get}=setup('mage',course,weekly);
    const motes=scene.children.find(m=>m.name==='Spell sparks');
    assert(!motes.visible);
    t.damage(t.foes[0],100);
    update(.25);
    assert(motes.visible);
    update(1);
    assert(!motes.visible);
    const marker=course.gates[0].switches[0];
    t.used[marker]=true;
    t.effect('switch',t.point(marker));
    update(.2);
    assert(get('Gate pulse').visible);
    update(20);
    assert(!get('Gate pulse').visible);
  }
});
