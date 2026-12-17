import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { generate, tutorial } from '../game/dungeon.js';
import { Foe } from '../game/guardians.js';
import { cell, heroes, roomAt, route, Trial } from '../game/trial.js';

const catalog=JSON.parse(readFileSync(new URL('../../Assets/Resources/Catalog.json',import.meta.url)));
const map=generate(catalog,42), lesson=tutorial(catalog);
const right={x:1,y:0}, up={x:0,y:1};
const point=(p,x,y=0)=>({x:p.x+x,y:p.y+y});

// Keep real collision and all simulation timers, isolate enemies for each probe.
function arena(hero='mage',course=lesson) {
  const t=new Trial(catalog,course,hero);
  t.foes=[];
  t.player=t.center(0);
  function step(input={},frames=1) {
    for(let n=0;n<frames;n++)t.step(.01,t.ms+10,input);
  }
  function target(pos,ranged=true) {
    const e=new Foe(pos,ranged);
    e.cool=10;
    e.hp=e.maxHp=4;
    t.foes.push(e);
    return e;
  }
  function shot(pos,hostile=true) {
    const s={pos,velocity:right,life:2,hostile,hit:null};
    t.shots.push(s);
    return s;
  }
  function bless(fast) {
    const i=course.markers.findIndex(m=>m.kind==='upgrade');
    t.player=t.point(i);
    step({use:true});
    assert.equal(t.offer,i);
    t.choose(fast);
    t.choose(!fast);
    assert.ok(t.used[i] && t.offer<0 && t.swift===fast && t.pierce!==fast);
    t.player=t.center(0);
  }
  return {t,step,shot,target,bless};
}

for(const hero of heroes){
  test(hero.name+' can move while casting, dash with Windstep and reuse a skill after cooldown',()=>{
    const {t,step,bless}=arena(hero);
    bless(true);
    const attack={aim:right,move:up,fire:true,skill:true};
    step(attack);
    assert.equal(t.power,hero.duration);
    assert.equal(t.cast,hero.interval);
    assert.equal(t.skillRecharge,6);
    step(attack);
    assert.ok(t.power<hero.duration && t.cast<hero.interval && t.skillRecharge<6);
    step({move:up,dash:true});
    assert.equal(t.recharge,1.35);
    step({},19);
    assert.ok(Math.abs(t.player.y-t.center(0).y-.02*5.5-.19*25)<.001);
    step({},150);
    step(attack);
    assert.ok(!t.power && !t.recharge && t.cast===hero.interval && t.skillRecharge>0);
    step({},430);
    step(attack);
    assert.ok(t.skillRecharge===6 && t.power>0);
  });

  test(hero.attack+' with and without Prism',()=>{
    for(const prism of [false,true]){
      const {t,step,target,shot,bless}=arena(hero);
      if(prism)bless(false);
      const front=target(point(t.player,3));
      if(hero.model==='warrior'){
        const inside=target(point(t.player,.75,2.5)),outside=target(point(t.player,.25,-2.5));
        const rear=target(point(t.player,-2)),far=target(point(t.player,3.7));
        const incoming=shot(point(t.player,1.5)),behind=shot(point(t.player,-1.5));
        step({fire:true,aim:right});
        assert.ok(front.hp===2 && inside.hp===2 && far.hp===4);
        assert.ok(outside.hp===(prism?2:4) && rear.hp===outside.hp);
        assert.ok(!t.shots.includes(incoming) && t.shots.includes(behind)!==prism);
      }else{
        const second=target(point(t.player,5.5));
        step({fire:true});
        assert.deepEqual(t.shots[0].velocity,{x:hero.model==='mage'?22:29,y:0});
        step({},29);
        assert.equal(front.hp,3);
        assert.equal(second.hp,prism?3:4);
      }
    }
  });
}

test('Volley spreads seven piercing arrows without granting a shield',()=>{
  const {t,step,target,shot}=arena('archer');
  const first=target(point(t.player,5.4)),second=target(point(t.player,6.7));
  step({skill:true});
  assert.equal(t.shots.length,7);
  assert.ok(t.shots.every(s=>s.hit && s.velocity.x>0));
  assert.ok(t.shots.some(s=>s.velocity.y>14) && t.shots.some(s=>s.velocity.y< -14));
  step({},26);
  assert.ok(first.hp===3 && second.hp===3 && t.shots.length===7);
  shot(t.player);
  step();
  assert.equal(t.hp,5);
});

test('Aegis blocks melee and projectiles for 1.6 seconds',()=>{
  const {t,step,target,shot}=arena('warrior');
  const e=target(point(t.player,1.5),false);
  e.wind=.005;
  shot(t.player);
  step({skill:true});
  assert.ok(t.hp===6 && !t.hurt && !t.shots.length && !e.wind);
  step({},155);
  shot(t.player);
  step();
  assert.ok(t.power>0 && t.hp===6);
  step({},6);
  shot(t.player);
  step();
  assert.ok(!t.power && t.hp===5);
});

test('Nova respects cover and range and spares allied shots',()=>{
  const {t,step,target,shot}=arena();
  const {x,y}=cell(point(t.player,2));
  t.floor.delete(x+','+y);
  const screened=target(point(t.player,4)),exposed=target(point(t.player,-5)),distant=target(point(t.player,-6));
  const blocked=shot(screened.pos),near=shot(point(t.player,0,3)),far=shot(point(t.player,0,6));
  const friendly=shot(point(t.player,0,-2),false);
  step({skill:true});
  assert.ok(screened.hp===4 && exposed.hp===2 && distant.hp===4);
  assert.deepEqual(t.shots,[blocked,far,friendly]);
  assert.ok(!t.shots.includes(near));
});

test('all ten encounter objects spawn once in separate, reachable rooms',()=>{
  for(const seed of [42,0,-756]){
    const course=generate(catalog,seed);
    const t=new Trial(catalog,course);
    const replay=new Trial(catalog,course,'archer');
    assert.deepEqual(t.objects,replay.objects);
    assert.equal(t.objects.length,10);
    for(const g of course.gates)for(const i of g.switches)t.used[i]=true;
    const rooms=new Set([0]);
    for(const [i,{id,pos}] of t.objects.entries()){
      const room=roomAt(course,pos);
      assert.equal(id,i+11);
      assert.ok(room>0 && !rooms.has(room));
      rooms.add(room);
      assert.ok(route(t,t.player,pos));
      for(let x=-2;x<=2;x+=2)for(let y=-2;y<=2;y+=2)assert.ok(t.clear(point(pos,x,y)));
    }
  }
});

function encounter(id,exercise){
  const a=arena('mage',map),{t,step}=a;
  const item=t.objects.find(o=>o.id===id),p=item.pos;
  const cues=[];
  t.effect=(cue,pos)=>cues.push({cue,pos,reward:t.reward});
  t.player=point(p,0,-1.8);
  step();
  assert.ok(t.nearby===item && !item.used && item.hint);
  const use=()=>step({use:true});
  exercise({...a,item,p,cues,use});
  use();
  assert.ok(item.used && t.nearby===null);
  assert.deepEqual(t.objects.filter(o=>o.used),[item]);
  assert.equal(cues.filter(c=>c.pos===p && c.reward).length,1);
  assert.ok(!t.events.length && !t.used.some(Boolean) && t.offer<0);
}

test('chest and restoration save their one heal until life is missing',()=>{
  for(const id of [11,20])encounter(id,({t,item,use,cues})=>{
    use();
    assert.ok(!item.used && cues.some(c=>c.cue==='hint' && c.reward));
    t.hp=1;
    use();
    assert.equal(t.hp,id===11?3:6);
  });
});

test('ancestral ward expires after four seconds',()=>{
  encounter(12,({t,use,shot,step})=>{
    use();
    assert.equal(t.ward,4);
    step({},395);
    shot(t.player);
    step();
    assert.ok(t.hp===6 && !t.shots.length && !t.hurt);
    step({},6);
    shot(t.player);
    step();
    assert.equal(t.hp,5);
  });
});

test('stepping on the plate refreshes both abilities, dashing breaks the barricade',()=>{
  encounter(13,({t,step})=>{
    t.recharge=t.skillRecharge=3;
    step({move:up},16);
    assert.ok(!t.recharge && !t.skillRecharge);
  });
  encounter(16,({t,item,step})=>{
    step({move:up},16);
    assert.equal(item.used,false);
    step({move:up,dash:true});
    assert.ok(t.dash>0 && !t.recharge);
  });
});

test('trap warns once and can be dodged before detonation',()=>{
  for(const dodge of [false,true])encounter(14,({t,item,cues,step})=>{
    step({move:up},14);
    assert.ok(item.warning && !item.used && t.hp===6);
    step(dodge?{move:{x:0,y:-1}}:{},30);
    assert.ok(item.warning && t.hp===6);
    step({},60);
    assert.ok(!item.warning && t.hp===(dodge?6:5));
    assert.equal(cues.filter(c=>c.cue==='warning').length,1);
  });
});

test('sun obelisk and portal affect nearby hostiles, leaving distant enemies intact',()=>{
  for(const id of [15,18])encounter(id,({t,p,target,shot,use})=>{
    const here=target(point(p,0,1)),elsewhere=target(t.point(map.markers.findIndex(m=>m.kind==='start')));
    const local=shot(p),remote=shot(elsewhere.pos),friendly=shot(t.player,false);
    use();
    assert.equal(here.hp,id===15?2:0);
    assert.equal(elsewhere.hp,4);
    assert.deepEqual(t.shots,id===15?[local,remote,friendly]:[remote,friendly]);
  });
});

test('hourglass freezes enemies and hostile shots while player shots keep moving',()=>{
  encounter(17,({t,p,target,shot,use,step})=>{
    use();
    const enemy=target(point(p,0,1),false),hostile=shot(p),friendly=shot(t.player,false);
    step({},40);
    assert.deepEqual(enemy.pos,point(p,0,1));
    assert.ok(hostile.life===2 && friendly.pos.x>t.player.x);
    step({},365);
    assert.notDeepEqual(enemy.pos,point(p,0,1));
    assert.ok(!t.stasis && hostile.life<2);
  });
});

test('merchant exchanges a ready dash only for a skill still recharging',()=>{
  encounter(19,({t,item,use,cues})=>{
    use();
    t.recharge=1;
    t.skillRecharge=4;
    use();
    assert.ok(!item.used && cues.filter(c=>c.cue==='hint').length===2);
    t.recharge=0;
    use();
    assert.ok(t.recharge===t.cooldown && !t.skillRecharge);
  });
});
