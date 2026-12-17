import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { clear, createDuel, pillars, stepDuel, visible } from '../src/duel.js';

function near(actual, expected) {
  assert.ok(Math.abs(actual - expected) < 1e-8, `expected ${expected}, got ${actual}`);
}

test('collision tiles match the rotated Unity Arcade with every exit closed', () => {
  const path = new URL('../../Assets/Resources/Catalog.json', import.meta.url);
  const { designs } = JSON.parse(readFileSync(path, 'utf8'));
  const arcade = designs.find(room => room.id === 'arcade');
  for (let z = -6; z <= 6; z++) {
    for (let x = -6; x <= 6; x++) {
      const interior = Math.abs(x) < 6 && Math.abs(z) < 6;
      const walkable = interior && arcade.tiles[6 - z][6 - x] === '.';
      assert.equal(clear(2 * x, 2 * z), walkable, `tile (${x}, ${z})`);
    }
  }
  assert.equal(pillars.length, 9);
  assert.equal(clear(0.6, 8), false);
  assert.equal(clear(0.6, 8, 0.12), true);
});

test('diagonal movement slides along pillars and a dash cannot cross the south wall', () => {
  const s = createDuel();
  Object.assign(s.hero, { x: 0, z: 6 });
  stepDuel(s, { move: { x: 1, z: 1 } }, 0.5);
  near(s.hero.z, 6 + 5.5 * 0.5 / Math.SQRT2);
  assert.ok(s.hero.x > 0.5 && s.hero.x <= 0.57);
  stepDuel(s, { move: { x: 0, z: 1 }, dash: true }, 0.5);
  assert.ok(s.hero.z > 10.4 && s.hero.z < 10.57);
  assert.ok(clear(s.hero.x, s.hero.z));
});

test('a pillar blocks detection, Moonbolt and Nova', () => {
  const s = createDuel();
  Object.assign(s.hero, { x: 4, z: 8 });
  Object.assign(s.lion, { x: 0, z: 8 });
  assert.equal(visible(s.hero, s.lion), false);
  stepDuel(s, { aim: { x: -1, z: 0 }, fire: true, nova: true });
  stepDuel(s, {}, 0.5);
  assert.equal(s.lion.hp, 4);
  assert.equal(s.lion.walked, 0);
  assert.equal(s.lane, null);
  assert.equal(s.shots.length, 0);
  assert.equal(s.focus, 0);
});

test('the staged replay matches the 24 fps Unity capture and ignores live controls', () => {
  const s = createDuel(true);
  const events = [];
  for (let tick = 1; tick <= 252; tick++) {
    const live = { fire: true, nova: true, dash: true, move: { x: 1, z: 0 } };
    for (const event of stepDuel(s, live, 1 / 72)) events.push({ ...event, tick });
    if (tick === 36) {
      near(s.time, 0.5);
      near(s.hero.x, -2);
      near(s.hero.z, 2 - 5.5 / 12);
      assert.deepEqual(s.hero.dir, { x: 0, z: -1 });
      near(s.lion.wind, 0.22);
      near(s.lane.length, 5.6);
      near(s.lane.progress, 0.5 / 0.72);
      assert.deepEqual(s.lane.dir, { x: -0.8, z: 0.6 });
      const freeze = structuredClone(s);
      assert.deepEqual(stepDuel(s, {}, 0), []);
      assert.deepEqual(s, freeze);
    }
    if (tick === 84) {
      near(s.hero.z, -1.4375);
      near(s.lion.x, -2.48);
      near(s.lion.z, 2.36);
      near(s.lion.walked, 0);
    }
  }
  near(s.time, 3.5);
  assert.equal(s.result, 'win');
  assert.equal(s.hero.hp, 6);
  assert.equal(s.lion.hp, 0);
  assert.equal(s.focus, 0);
  near(s.lion.death, 76 / 72);
  const ticks = type => events.filter(e => e.type === type).map(e => e.tick);
  assert.deepEqual(ticks('pounce'), [52]);
  assert.deepEqual(ticks('bolt'), [115, 135, 155, 175, 195, 215, 235]);
  assert.deepEqual(ticks('hit'), [124, 142, 159, 176]);
  assert.deepEqual(ticks('death'), [176]);
  assert.deepEqual(events.filter(e => e.type === 'hit').map(e => [e.amount, e.critical]),
    [[1, false], [1, false], [1, false], [2, true]]);
  for (const fps of [24, 60, 120]) {
    const replay = createDuel(true);
    for (let i = 0; i < 3.5 * fps; i++) stepDuel(replay, null, 1 / fps);
    assert.deepEqual(replay, s);
  }
});

test('ordinary pursuit walks, locks a lane and spends only one contact per leap', () => {
  const s = createDuel();
  stepDuel(s, {}, 0.5);
  near(s.lion.walked, 3.7 * 0.5);
  assert.equal(s.lane, null);
  stepDuel(s, {}, 0.5);
  const lane = structuredClone(s.lane);
  const walked = s.lion.walked;
  assert.equal(lane.width, 1);
  assert.ok(s.lion.wind > 0);
  const launch = stepDuel(s, {}, 0.7);
  assert.deepEqual(launch.map(e => e.type), ['pounce']);
  assert.equal(s.lane, null);
  assert.ok(s.lion.leap > 0 && s.lion.leap < 1 && s.lion.lift > 0.6);
  const land = stepDuel(s, {}, 0.5);
  assert.deepEqual(land.map(e => e.type), ['hurt']);
  assert.equal(s.hero.hp, 5);
  assert.equal(s.lion.leap, -1);
  near(s.lion.walked, walked);
  near(s.lion.x, lane.x + lane.dir.x * lane.length);
  near(s.lion.z, lane.z + lane.dir.z * lane.length);
});

test('dash passes through a pounce and recharges independently of movement', () => {
  const s = createDuel();
  stepDuel(s, {}, 1.75);
  assert.ok(s.lion.leap > 0);
  const events = stepDuel(s, { dash: true }, 0.19);
  assert.deepEqual(events.map(e => e.type), ['dash']);
  near(s.hero.walked, 0.19 * 25);
  assert.equal(s.hero.hp, 6);
  assert.equal(s.hero.dash, 0);
  assert.deepEqual(stepDuel(s, { dash: true }), []);
  const seconds = s.hero.dashCooldown;
  stepDuel(s, {}, seconds + 0.001);
  assert.equal(s.hero.dashCooldown, 0);
  assert.equal(stepDuel(s, { dash: true })[0].type, 'dash');
});

test('Nova applies two damage once, and bolts cancel a fatal windup', () => {
  const s = createDuel();
  Object.assign(s.lion, { x: 0, z: 3 });
  stepDuel(s, { nova: true });
  assert.equal(s.lion.hp, 2);
  assert.equal(s.hero.novaCooldown, 6);
  assert.equal(s.hero.nova, 0.52);
  assert.equal(s.focus, 1);
  assert.ok(s.lane);
  assert.deepEqual(stepDuel(s, { nova: true }), []);
  const events = stepDuel(s, { fire: true }, 0.7);
  assert.deepEqual(events.map(e => e.type), ['bolt', 'hit', 'bolt', 'hit', 'death']);
  assert.equal(s.result, 'win');
  assert.equal(s.lane, null);
  assert.equal(s.lion.wind, 0);
  assert.deepEqual(stepDuel(s, { fire: true, dash: true }, 1), []);
  assert.ok(s.lion.death > 1);
});

test('Moonbolt respects manual aim, travels at 22 units/s and expires after 0.8 s', () => {
  const s = createDuel();
  Object.assign(s.hero, { x: -9, z: 10 });
  Object.assign(s.lion, { x: -4, z: 8 });
  stepDuel(s, { fire: true, aim: { x: 1, z: 0 } });
  assert.equal(s.hero.cast, 0.265);
  near(s.shots[0].x, -9 + 22 / 72);
  near(s.shots[0].z, 10);
  stepDuel(s, {}, 0.77);
  assert.equal(s.shots.length, 1);
  stepDuel(s, {}, 0.03);
  assert.equal(s.shots.length, 0);
  assert.equal(s.lion.hp, 4);
});

test('an undefended mage loses on the sixth pounce', () => {
  const s = createDuel();
  const events = stepDuel(s, {}, 16);
  assert.equal(events.filter(e => e.type === 'hurt').length, 6);
  assert.equal(events.filter(e => e.type === 'pounce').length, 6);
  assert.equal(s.hero.hp, 0);
  assert.equal(s.lion.leap, -1);
  assert.equal(s.lion.lift, 0);
  assert.equal(s.result, 'loss');
  assert.deepEqual(stepDuel(s, { nova: true, fire: true }, 1), []);
});
