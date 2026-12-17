// Seed 42, room 21. Arcade is rotated 180 degrees and Three's +Z is south.
// Each tile is two units across. Close all four exits for the isolated duel.
export const pillars = [
  { x: 2, z: 8 }, { x: 2, z: 6 },
  { x: 8, z: 0 }, { x: 8, z: -2 }, { x: 8, z: -4 }, { x: 8, z: -6 },
  { x: -4, z: -2 }, { x: -6, z: -2 }, { x: -8, z: -2 },
];
const blocked = new Set(pillars.map(({ x, z }) => (x + 13 * z) / 2));
const tick = 1 / 72;
const windup = 0.72;
const flight = 0.31;
const boltSpeed = 22;

// Unity's Vector2Int.RoundToInt resolves halfway points to the even tile.
function tile(value) {
  const half = value / 2;
  const low = Math.floor(half);
  return half - low === 0.5 ? low + (low & 1) : Math.round(half);
}

function floor(x, z) {
  return Math.abs(x) < 6 && Math.abs(z) < 6 && !blocked.has(x + 13 * z);
}

export function clear(x, z, radius = 0.43) {
  const left = tile(x - radius), right = tile(x + radius);
  const near = tile(z - radius), far = tile(z + radius);
  return floor(left, near) && floor(left, far) && floor(right, near) && floor(right, far);
}

const distance = (a, b) => Math.hypot(b.x - a.x, b.z - a.z);

export function visible(a, b) {
  const n = Math.ceil(distance(a, b) / 0.25);
  for (let i = 1; i <= n; i++) {
    if (!clear(a.x + (b.x - a.x) * i / n, a.z + (b.z - a.z) * i / n, 0.12)) return false;
  }
  return true;
}

function unit(x, z) {
  const length = Math.hypot(x, z);
  return length > 0.00001 ? { x: x / length, z: z / length } : null;
}

// Trial.Move slides along one axis at a time, even during a dash.
function move(actor, dx, dz) {
  const { x, z } = actor;
  const n = Math.max(1, Math.ceil(Math.hypot(dx, dz) / 0.17));
  for (let i = 0; i < n; i++) {
    if (clear(actor.x + dx / n, actor.z)) actor.x += dx / n;
    if (clear(actor.x, actor.z + dz / n)) actor.z += dz / n;
  }
  actor.walked += Math.hypot(actor.x - x, actor.z - z);
}

export function createDuel(replay = false) {
  return {
    replay, fraction: 0, time: 0, result: null, focus: 0, lane: null, shots: [], nextId: 1,
    hero: {
      x: replay ? -2 : -4, z: replay ? 2 : 3, dir: { x: 0.8, z: -0.6 },
      hp: 6, cast: 0, dash: 0, dashCooldown: 0, dashDir: { x: 0, z: 0 },
      nova: 0, novaCooldown: 0, hurt: 0, walked: 0,
    },
    lion: {
      x: replay ? 2 : 4, z: replay ? -1 : -3, dir: { x: -0.8, z: 0.6 },
      hp: 4, walked: 0, hurt: 0, lift: 0, wind: 0, leap: -1, death: -1,
      attack: null, cool: 0, recovery: 0, memory: 0, lastSeen: null,
    },
  };
}

function hitLion(state, events, amount) {
  const lion = state.lion;
  state.focus = (state.focus + 1) % 4;
  const critical = state.focus === 0;
  if (critical) amount++;
  lion.hp = Math.max(0, lion.hp - amount);
  lion.hurt = 0.16;
  events.push({ type: 'hit', x: lion.x, z: lion.z, amount, critical });
  if (lion.hp === 0) {
    state.lane = lion.attack = null;
    lion.wind = lion.lift = lion.death = 0;
    lion.leap = -1;
    if (state.hero.hp > 0) state.result = 'win';
    events.push({ type: 'death', x: lion.x, z: lion.z });
  }
}

function mage(state, input, dt, events) {
  const { hero, lion } = state;
  const dx = input.move?.x ?? 0, dz = input.move?.z ?? 0;
  const speed = 5.5 / Math.max(1, Math.hypot(dx, dz));
  const direction = unit(dx, dz);
  let aim = input.aim && unit(input.aim.x, input.aim.z);
  if (!aim && input.fire && lion.hp && distance(hero, lion) < 10 && visible(hero, lion)) {
    aim = unit(lion.x - hero.x, lion.z - hero.z);
  }
  hero.dir = aim || direction || hero.dir;
  if (input.dash && !hero.dashCooldown) {
    hero.dashDir = direction || hero.dir;
    hero.dash = 0.19;
    hero.dashCooldown = 2.35;
    events.push({ type: 'dash', x: hero.x, z: hero.z });
  }
  const burst = Math.min(dt, hero.dash);
  const walk = speed * (dt - burst);
  move(hero, dx * walk + hero.dashDir.x * burst * 25, dz * walk + hero.dashDir.z * burst * 25);
  hero.dash -= burst;

  const { x, z, dir } = hero;
  if (input.nova && !hero.novaCooldown) {
    hero.nova = 0.52;
    hero.novaCooldown = 6;
    if (lion.hp && distance(hero, lion) <= 5.5 && visible(hero, lion)) hitLion(state, events, 2);
    events.push({ type: 'nova', x, z });
  }
  if (input.fire && !hero.cast) {
    hero.cast = 0.265;
    state.shots.push({ x, z, dir, age: 0, id: state.nextId++ });
    events.push({ type: 'bolt', x, z });
  }
}

function pursue(state, dt) {
  const { lion, hero } = state;
  lion.cool = Math.max(0, lion.cool - dt);
  lion.recovery = Math.max(0, lion.recovery - dt);
  if (lion.attack || lion.recovery) return;
  const sees = distance(lion, hero) < 11 && visible(lion, hero);
  if (sees) {
    lion.lastSeen = { x: hero.x, z: hero.z };
    lion.memory = 1.4;
  } else {
    lion.memory = Math.max(0, lion.memory - dt);
    if (!lion.memory || distance(lion, lion.lastSeen) < 0.35) return;
  }
  const target = lion.lastSeen;
  const range = distance(lion, target);
  if (range > 0.01) lion.dir = unit(target.x - lion.x, target.z - lion.z);
  const { x, z, dir } = lion;
  if (sees && !lion.cool && range <= 6.9) {
    // Lock both direction and length once. Stop short of solid tiles.
    const reach = Math.min(7.5, range + 0.6);
    const n = Math.ceil(reach / 0.16);
    let length = 0;
    for (let i = 1; i <= n; i++) {
      const d = reach * i / n;
      if (!clear(x + dir.x * d, z + dir.z * d)) break;
      length = d;
    }
    if (length >= range - 0.8) {
      lion.attack = { x, z, dir, length, width: 1, progress: 0, age: -windup };
      return;
    }
  }
  if (!sees || range >= 1.5) move(lion, dir.x * dt * 3.7, dir.z * dt * 3.7);
}

function pounce(state, dt, events) {
  const { lion, hero } = state;
  const attack = lion.attack;
  const { x, z, dir, length, width } = attack;
  attack.age += dt;
  lion.wind = Math.max(0, -attack.age);
  if (lion.wind) {
    attack.progress = 1 - lion.wind / windup;
    state.lane = attack;
    return;
  }
  if (lion.leap < 0) events.push({ type: 'pounce', x, z });
  state.lane = null;
  lion.leap = Math.min(1, attack.age / flight);
  const next = { x: x + dir.x * length * lion.leap, z: z + dir.z * length * lion.leap };
  const open = clear(next.x, next.z) && visible(lion, next);
  if (open) {
    // Sweep a capsule across this step. Each leap spends its one contact
    // even if the mage passes through it with dash invulnerability.
    const along = (hero.x - lion.x) * dir.x + (hero.z - lion.z) * dir.z;
    const d = Math.max(0, Math.min(distance(lion, next), along));
    const gap = Math.hypot(hero.x - lion.x - d * dir.x, hero.z - lion.z - d * dir.z);
    lion.x = next.x;
    lion.z = next.z;
    lion.lift = Math.sin(Math.PI * lion.leap) * 0.68;
    if (!attack.spent && gap <= width && visible(attack, hero) && visible(next, hero)) {
      attack.spent = true;
      if (!hero.dash && !hero.hurt) {
        hero.hp--;
        hero.hurt = 0.9;
        events.push({ type: 'hurt', x: hero.x, z: hero.z, amount: 1 });
        if (!hero.hp) state.result = 'loss';
      }
    }
  }
  if (!open || lion.leap === 1) {
    lion.attack = null;
    lion.leap = -1;
    lion.lift = 0;
    lion.cool = 1.55;
    lion.recovery = 0.72;
  }
}

function advanceBolt(state, shot, dt, events) {
  shot.age += dt;
  if (shot.age > 0.8) return false;
  const n = Math.ceil(boltSpeed * dt / 0.2);
  for (let i = 0; i < n; i++) {
    shot.x += shot.dir.x * boltSpeed * dt / n;
    shot.z += shot.dir.z * boltSpeed * dt / n;
    if (!clear(shot.x, shot.z, 0.12)) return false;
    if (state.lion.hp && distance(shot, state.lion) ** 2 <= 0.75) {
      hitLion(state, events, 1);
      return false;
    }
  }
  return true;
}

function step(state, input, dt, events) {
  const { hero, lion } = state;
  if (lion.death >= 0) lion.death += dt;
  hero.dashCooldown = Math.max(0, hero.dashCooldown - dt);
  hero.cast = Math.max(0, hero.cast - dt);
  hero.nova = Math.max(0, hero.nova - dt);
  hero.novaCooldown = Math.max(0, hero.novaCooldown - dt);
  hero.hurt = Math.max(0, hero.hurt - dt);
  if (!state.result || state.replay) mage(state, input, dt, events);
  else hero.dash = Math.max(0, hero.dash - dt);
  lion.hurt = Math.max(0, lion.hurt - dt);
  if (!state.result) pursue(state, dt);
  // A lethal contact can happen midair. Finish that landing behind the result.
  if (lion.attack) pounce(state, dt, events);
  for (let i = state.shots.length - 1; i >= 0; i--) {
    if (!advanceBolt(state, state.shots[i], dt, events)) state.shots.splice(i, 1);
  }
}

export function stepDuel(state, input = {}, dt = tick) {
  if (!Number.isFinite(dt) || dt < 0) throw new RangeError('Duel time must be finite and nonnegative');
  const events = [];
  if (state.replay) {
    // CombatCapture records 84 frames of three 1/72 s steps apiece. Keep
    // partial ticks for the next call and keep firing through the death.
    const first = Math.round(state.time / tick);
    const credit = state.fraction + dt / tick;
    const count = Math.floor(credit + 1e-9);
    state.fraction = credit - count < 1e-9 ? 0 : credit - count;
    for (let i = first; i < first + count; i++) {
      const frame = Math.floor(i / 3);
      const move = frame >= 10 && frame <= 24 ? { x: 0, z: -1 } : null;
      step(state, { move, fire: frame >= 38 && frame < 84 }, tick, events);
    }
    state.time = (first + count) * tick;
    return events;
  }
  input ??= {};
  while (dt > 1e-10) {
    const part = Math.min(dt, tick);
    step(state, input, part, events);
    state.time += part;
    dt -= part;
    if (dt > 1e-10 && (input.dash || input.nova)) input = { ...input, dash: false, nova: false };
  }
  return events;
}
