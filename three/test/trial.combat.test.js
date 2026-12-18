import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Scene } from 'three';
import { createAbilities } from '../game/abilities.js';
import { Trial, heroes } from '../game/trial.js';

const read=path=>JSON.parse(readFileSync(new URL('../../'+path,import.meta.url)));
const catalog=read('shared/catalog.json'), map=read('shared/seed-42.json');
const tutorial=read('shared/tutorial.json');
const up={x:0,y:1}, left={x:-1,y:0}, right={x:1,y:0};

// Keep the real seed-42 walls, gates and AI. The quay has a clear 12-unit lane.
function duel(model,{hz=60,hero='mage',weekly=false,ranged=false,course=model?map:tutorial}={}) {
  const t=new Trial(catalog,course,hero,weekly);
  const enemy=t.foes.find(e=>e.model===model && (model || e.ranged===ranged));
  t.foes=[enemy];
  enemy.pos={x:course===map?6:0,y:0};
  t.player={x:enemy.pos.x,y:t.advanced||enemy.ranged?-4:-1.6};
  assert.ok(t.clear(t.player) && t.visible(t.player,enemy.pos));
  let frame=0;
  function step(count=1,input={}) {
    for (let i=0; i<count; i++) t.step(1/hz,++frame*1000/hz,input);
  }
  return {t,enemy,step};
}

test('the first attack reuses the warning shader prepared during loading',()=>{
  const scene=new Scene(),abilities=createAbilities(scene);
  const {t,step}=duel(1);
  const prepared=scene.children.find(m=>m.material?.isShaderMaterial);
  assert.equal(prepared?.visible,false);
  step();
  abilities.update(t,0,1/60);
  assert.equal(prepared.visible,true);
  assert.equal(scene.children.length,1);
  abilities.dispose();
});

test('First Light and weekly guardians use the classic ring or bolt warning',()=>{
  const scene=new Scene(), abilities=createAbilities(scene);
  for (let id=-1;id<=10;id++) {
    const {t,enemy,step}=duel(Math.max(id,0),{weekly:true,ranged:id===-1});
    assert.ok(!t.advanced && t.objects.length===0);
    assert.equal(enemy.hp,enemy.ranged?2:3);
    assert.equal(enemy.delay,enemy.ranged?.86:.48);
    step();
    assert.equal(enemy.wind,enemy.delay);
    abilities.update(t,0,1/60);
    const marks=scene.children.filter(m=>m.visible);
    assert.equal(marks.length,1);
    assert.equal(marks[0].material.uniforms.pulse.value.x,enemy.ranged?12:11);
    let shot=false;
    for (let i=0;i<120 && t.hp===6;i++) {
      step();
      shot ||= !!t.shots.length;
      assert.equal(t.hazards.length,0);
    }
    assert.equal(shot,enemy.ranged);
    assert.equal(t.hp,5);
    assert.ok(!enemy.hidden && !enemy.shield && !enemy.lift);
  }
  abilities.dispose();
  assert.equal(scene.children.length,0);
});

for (let id=1;id<=10;id++) {
  test('guardian '+id+' telegraphs, freezes, attacks and recovers at 30 and 60 Hz',()=>{
    const scene=new Scene(), abilities=createAbilities(scene);
    for (const hz of [30,60]) {
      const {t,enemy,step}=duel(id,{hz});
      step();
      const h=t.hazards[0], start=enemy.pos;
      assert.equal(t.hazards.length,id===5?2:1);
      assert.ok(h.age<0 && h.owner===enemy && enemy.wind>0);
      const aim=h.dir;

      let hidden=false, shield=false, root=false, slow=false, paused=false;
      let lift=0,travel=0;
      function freeze() {
        const frozen=[h.age,h.pos,h.dir,enemy.pos,enemy.lift];
        t.stasis=.25;
        step(hz/6);
        assert.deepEqual([h.age,h.pos,h.dir,enemy.pos,enemy.lift],frozen);
      }
      freeze();
      for (let i=0; i<hz*8 && t.hazards.includes(h);i++) {
        abilities.update(t,i/hz,1/hz);
        const mark=scene.children.find(m=>m.visible && m.name===enemy.name);
        assert.ok(mark);
        const {position,spark}=mark.geometry.attributes;
        const vertices=mark.geometry.drawRange.count/6*4;
        assert.ok(vertices>0 && vertices<=position.count);
        if (i%10===0) {
          assert.ok(position.array.subarray(0,vertices*3).every(Number.isFinite));
          assert.ok(spark.array.subarray(0,vertices*4).every(Number.isFinite));
        }
        assert.equal(mark.material.uniforms.footprint.value.w,h.age>=0?1:0);
        if (h.age<0) {
          assert.equal(t.hp,6);
          assert.ok(t.foes.every(e=>!e.minion));
        } else if (!paused) {
          paused=true;
          freeze();
        }
        shield ||= enemy.shield;
        root ||= t.rooted>0;
        lift=Math.max(lift,enemy.lift);
        travel=Math.max(travel,Math.hypot(enemy.pos.x-start.x,enemy.pos.y-start.y));
        if (enemy.hidden && !hidden) {
          hidden=true;
          step(1,{skill:true});
          assert.equal(enemy.hp,enemy.maxHp);
          assert.equal(t.focus,0);
        }
        if (t.slow>0 && !slow) {
          slow=true;
          const p=t.player;
          step(1,{move:left});
          assert.ok(Math.abs((p.x-t.player.x)*hz-Trial.speed*.55)<1e-6);
        }
        step();
        if (id===10 && t.hazards.includes(h)) assert.equal(t.hp,6);
        assert.ok(t.clear(enemy.pos));
      }
      const damage=6-t.hp;
      assert.ok(paused && t.hazards.length===0 && !enemy.hidden && !enemy.shield && !enemy.lift && !t.slow);
      assert.ok(id===4 ? damage>=2 : damage===(id===5?0:1));
      switch (id) {
        case 1: assert.ok(travel>2 && enemy.walked===0); break;
        case 2: assert.ok(hidden && travel>3); break;
        case 3: assert.ok(h.radius>=4 && h.width>0 && h.pos===start); break;
        case 4: assert.ok(h.pos===t.player && h.duration>1); break;
        case 5:
          assert.ok(t.foes.length===3 && t.foes.slice(1).every(e=>e.minion && e.hp===1 && t.clear(e.pos)));
          t.ward=6;
          step(hz*5);
          assert.equal(t.foes.length,3);
          break;
        case 6: assert.ok(lift>.1 && travel>2); break;
        case 7: assert.ok(root); break;
        case 8: assert.ok(Math.abs(start.y-h.pos.y)>4 && h.width>1); break;
        case 9: assert.ok(shield && aim.x*h.dir.x+aim.y*h.dir.y<0); break;
        case 10:
          assert.ok(slow);
          abilities.update(t,9,1/hz);
          assert.ok(scene.children.some(m=>m.visible && m.material.uniforms.accent.value.w>0));
          break;
      }
      abilities.update(t,10,.4);
      assert.ok(scene.children.every(m=>!m.visible || m.name==='Sentinel strike' && id===5));
    }
    abilities.dispose();
    assert.equal(scene.children.length,0);
  });
}

test('guardians intercept a straight run but commit to the first warning',()=>{
  for (const hz of [30,60,120]) {
    for (const id of [0,1,2,4,6,7,8,10]) {
      for (const juke of [false,true]) {
        const {t,enemy,step}=duel(id,{hz,course:map,ranged:true});
        enemy.pos={x:10,y:-1};
        t.player={x:6,y:-5};
        step(1,{move:up});
        assert.ok(enemy.wind>0);
        const mark=t.hazards[0];
        const target=mark && {...mark.pos}, dir={...(mark?.dir ?? enemy.facing)};
        const move=juke?{x:0,y:-1}:up;
        step(Math.floor(hz*.25)-1,{move:up});
        step(Math.floor(hz*.25),{move});
        assert.deepEqual(mark?.pos,target);
        assert.deepEqual(mark?.dir ?? enemy.facing,dir);
        assert.equal(t.hp,6);
        step(Math.ceil(hz*1.3),{move});
        assert.equal(t.hp,juke?6:5,enemy.name+' at '+hz+' Hz, juke='+juke);
      }
    }
  }
});

test('a pounce beats held fire, but every hero can sidestep without spending a dash',()=>{
  for (const hero of heroes) {
    for (const dodge of [false,true]) {
      const {t,enemy,step}=duel(1,{hero});
      step(15,{fire:true});
      assert.ok(enemy.wind>0);
      step(27,{fire:true,move:dodge?left:undefined});
      step(30,{fire:true});
      assert.equal(t.hp,dodge?6:5,hero.name);
      assert.equal(t.recharge,0);
    }
  }
});

test('Shield Charge interrupts guardian warnings and active beams, but leaves released venom in play',()=>{
  for (const [id,frames] of [[1,1],[5,1],[9,48],[4,48]]) {
    const {t,enemy,step}=duel(id,{hero:'warrior'});
    step(frames);
    assert.ok(t.hazards.length && enemy.attacking);
    if (id===9) assert.ok(enemy.shield);
    const old=t.hazards[0];
    t.focus=3;
    step(1,{dash:true,move:up});
    step(11);
    assert.ok(enemy.stagger>0 && !enemy.wind && !enemy.shield);
    assert.equal(enemy.hp,enemy.maxHp-2);
    assert.equal(t.focus,0);
    if (id===4) assert.deepEqual(t.hazards,[old]);
    else assert.ok(!enemy.attacking && !t.hazards.length);
    const pos=enemy.pos;
    step(19);
    assert.ok(enemy.stagger>0 && !enemy.wind && enemy.pos===pos);
    step(15);
    assert.equal(enemy.stagger,0);
  }
});

test('Blink interrupts Pounce and Reflect before escaping, with normal Nova crits and persistent venom',()=>{
  for (const [id,frames] of [[1,1],[9,48],[4,48]]) {
    const {t,enemy,step}=duel(id);
    t.player={x:6,y:-3};
    step(frames);
    const hazard=t.hazards[0];
    assert.ok(hazard && enemy.attacking);
    if (id===9) assert.ok(enemy.shield);
    t.focus=3;
    step(1,{dash:true,move:{x:0,y:-1}});
    assert.ok(enemy.stagger>0 && !enemy.wind && !enemy.shield);
    assert.equal(enemy.hp,enemy.maxHp-3);
    assert.equal(t.focus,0);
    assert.equal(t.skillRecharge,0);
    assert.deepEqual(t.hazards,id===4?[hazard]:[]);
  }
});

test('fatal strikes, roots, bolts and reflected shots credit the right guardian on respawn',()=>{
  for (const id of [0,1,7,9]) {
    const {t,enemy,step}=duel(id,{course:map,ranged:true});
    t.hp=1;
    if (id===9) {
      // Block the beam, then let a reflected Moonbolt land after the ward.
      t.ward=1.25;
      step(78);
      assert.ok(enemy.shield && t.hazards[0].spent && !t.ward);
      step(1,{fire:true});
      step(10);
      assert.equal(t.shots[0].reflectedBy,enemy);
    }
    step(110);
    assert.equal(t.deaths,1);
    assert.equal(t.hp,t.maxHealth);
    assert.equal(t.rooted,0);
    assert.ok(!t.ended && t.ward>0);
    assert.equal(t.defeatedBy,enemy);
    assert.equal(new Trial(catalog,map).defeatedBy,null);
  }
});

test('pillars and unopened gates stop attacks and block sight',()=>{
  for (const id of [3,4,7,10]) {
    const {t,enemy,step}=duel(id);
    enemy.pos={x:4,y:0};
    t.player={x:.75,y:4};
    step();
    const h=t.hazards[0];
    step(15,{move:left});
    assert.ok(!t.visible(h.origin,t.player) && Math.hypot(h.pos.x-t.player.x,h.pos.y-t.player.y)<h.radius);
    for(let i=0;i<300 && t.hazards.includes(h);i++) {
      step();
      assert.ok(t.hp===6 && !t.rooted && !t.slow);
    }
    assert.ok(!t.hazards.includes(h));
  }
  for (let id=1; id<=10; id++) {
    const {t,enemy,step}=duel(id);
    const {a,b}=map.joins[map.gates[0].join];
    const x=map.rooms[b].x-map.rooms[a].x,y=map.rooms[b].y-map.rooms[a].y;
    enemy.pos={x:t.gates[0].x-x*2,y:t.gates[0].y-y*2};
    t.player={x:t.gates[0].x+x*2,y:t.gates[0].y+y*2};
    assert.equal(t.visible(t.player,enemy.pos),false);
    step(1,{aim:{x:-x,y:-y},skill:true,fire:true});
    step(59);
    assert.ok(!t.hazards.length && enemy.hp===enemy.maxHp && t.hp===6 && t.focus===0);
  }
});

test('walking advances the gait by actual ground travel but pounces do not',()=>{
  const {t,enemy,step}=duel(1);
  enemy.pos={x:6,y:4};
  t.player={x:6,y:-5};
  const start=enemy.pos;
  step(5);
  assert.ok(enemy.walked>0 && Math.abs(enemy.walked-(start.y-enemy.pos.y))<1e-6);
  assert.ok(enemy.heading.x===0 && Math.abs(enemy.heading.y+1)<1e-6);
  step(15);
  assert.ok(enemy.attacking);
  const length=enemy.walked;
  step(50);
  assert.ok(!enemy.attacking);
  assert.equal(enemy.walked,length);
});

test('Dryad root immobilizes movement until Blink, with no root through a ward',()=>{
  for (const protectedHero of [true,false]) {
    const {t,step}=duel(7);
    if (protectedHero) t.ward=3;
    step(65);
    const start=t.player;
    step(1,{move:left});
    assert.equal(t.rooted>0,!protectedHero);
    assert.equal(t.player.x===start.x,!protectedHero);
    step(1,{dash:true,move:left});
    assert.ok(!t.rooted && t.player.x<start.x && t.blink>0 && !t.dash);
  }
});

test('Prism shield reflects projectiles and Nova bypasses it',()=>{
  const {t,enemy,step}=duel(9);
  step(52);
  assert.ok(enemy.shield);
  step(1,{fire:true});
  step(12);
  assert.ok(enemy.hp===enemy.maxHp && t.focus===0);
  assert.ok(t.shots.some(s=>s.hostile && s.reflectedBy===enemy && s.velocity.y<0));
  step(1,{skill:true});
  assert.ok(enemy.hp<enemy.maxHp && t.focus===1);
});

test('leaving a pool and interrupting its caster both avoid damage',()=>{
  for (const kill of [false,true]) {
    const {t,enemy,step}=duel(4);
    // Only two Moonbolts can land during the 0.76 s warning. Save a
    // critical hit for Nova to finish the Serpent before the pool forms.
    if (kill) t.focus=3;
    step(1,{fire:kill,skill:kill});
    const h=t.hazards[0], target=h.pos;
    if (kill) {
      step(44,{fire:true});
      assert.ok(h.age<0,'A well-timed Nova and bolts interrupt the windup');
      assert.ok(!enemy.hp && !t.hazards.length && !enemy.wind);
    } else {
      step(60,{move:left});
      assert.deepEqual(h.pos,target);
      assert.ok(Math.abs(t.player.x-target.x)>h.radius);
    }
    step(160);
    assert.equal(t.hp,6);
  }
});

test('aim assist loses distant targets in local runs but manual shots retain their range',()=>{
  for (const weekly of [false,true]) {
    const {t,enemy,step}=duel(10,{weekly});
    t.stasis=3;
    t.player={x:6,y:-6};
    enemy.pos={x:6,y:6};
    t.facing=left;
    step(1,{fire:true});
    assert.deepEqual(t.facing,weekly?up:left);
    t.shots.length=0;
    t.cast=0;
    step(1,{fire:true,aim:up});
    step(60);
    assert.equal(enemy.hp,enemy.maxHp-1);
  }
});

test('all heroes score a critical every fourth hit in advanced combat only',()=>{
  for (const hero of heroes) {
    for (const [id,weekly] of [[10,false],[10,true],[0,false]]) {
      const {t,enemy,step}=duel(id,{hero,weekly});
      t.player={x:enemy.pos.x,y:enemy.pos.y-2};
      t.stasis=4;
      enemy.hp=20;
      const hits=[];
      t.impact=(e,amount,crit)=>hits.push([e,amount,crit]);
      for (let n=1; n<=5; n++) {
        const before=enemy.hp;
        step(1,{fire:true});
        step(Math.ceil(hero.interval*60));
        const crit=t.advanced && n===4;
        const amount=(hero.model==='warrior'?2:1)+Number(crit);
        assert.equal(before-enemy.hp,amount);
        assert.equal(t.focus,t.advanced?n%4:0);
        if (t.advanced) assert.deepEqual(hits.at(-1),[enemy,amount,crit]);
        else assert.equal(hits.length,0);
      }
    }
  }
});
