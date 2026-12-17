// Wire-compatible with Assets/Race/Core. Room-local coordinates use +Y north.
export const RADIUS = 6, SIZE = 2 * RADIUS + 1;
const directions = 'NESW';
const types = new Set(['start', 'exit', 'melee', 'ranged', 'switch', 'upgrade', 'heal']);
const inRange = (n, min, max) => Number.isInteger(n) && n >= min && n <= max;
const signed32 = n => inRange(n, -2147483648, 2147483647);
const validId = s => typeof s === 'string' && /^[a-z0-9_-]{1,32}$/.test(s);
const array = (a, min, max) => Array.isArray(a) && inRange(a.length, min, max);
const dir = (x, y) => Math.abs(x) > Math.abs(y) ? (x > 0 ? 1 : 3) : (y > 0 ? 0 : 2);

class InvalidMap extends Error {}
function check(valid, detail) {
  if (!valid) throw new InvalidMap(detail);
}

export function parseSeed(text) {
  const s = String(text).trim();
  return /^[+-]?\d+$/.test(s) && signed32(Number(s)) ? Number(s) || 0 : null;
}

// Each turn rotates clockwise.
function rotate(x, y, turns) {
  for (let i = 0; i < turns; i++) [x, y] = [y, -x];
  return { x: x || 0, y: y || 0 };
}

function lookup(catalog, id) {
  for (const design of catalog.designs) if (design.id === id) return design;
  throw new InvalidMap('Unknown room ' + id);
}

export function walkable(catalog, map, room, x, y) {
  if (!inRange(x, -RADIUS, RADIUS) || !inRange(y, -RADIUS, RADIUS)) return false;
  const r = map.rooms[room];
  if (Math.abs(x) === RADIUS || Math.abs(y) === RADIUS) {
    // A neighbour sharing a wall is insufficient. Its join must be explicit.
    let open = false;
    for (const { a, b } of map.joins) {
      if (a !== room && b !== room) continue;
      const other = map.rooms[a === room ? b : a];
      if (dir(other.x - r.x, other.y - r.y) === dir(x, y)) {
        open = true;
        break;
      }
    }
    if (!open) return false;
  }
  const tiles = lookup(catalog, r.id).tiles;
  switch (r.rotation) {
    case 0: return tiles[RADIUS - y][RADIUS + x] === '.';
    case 1: return tiles[RADIUS - x][RADIUS - y] === '.';
    case 2: return tiles[RADIUS + y][RADIUS - x] === '.';
    case 3: return tiles[RADIUS + x][RADIUS + y] === '.';
    default: return false;
  }
}

function markersFor(catalog, rooms) {
  const markers = [];
  rooms.forEach(({ id, rotation }, room) => {
    for (const { kind, x, y } of lookup(catalog, id).spots) {
      markers.push({ kind, room, ...rotate(x, y, rotation) });
    }
  });
  return markers;
}

function assemble(catalog, seed, rooms, joins, locks) {
  const markers = markersFor(catalog, rooms);
  return {
    schema: 1, generator: '1', content: catalog.content, rules: '1', seed, rooms, joins, markers,
    gates: locks.map(([join, ...switchRooms]) => ({
      join, switches: switchRooms.map(room => markers.findIndex(s => s.kind === 'switch' && s.room === room))
    }))
  };
}

export function tutorial(catalog) {
  validateCatalog(catalog);
  const rooms = [['atrium', 0, 0], ['dial', 0, 1], ['altar', 1, 1], ['gauntlet', 1, 0], ['spire', 0, 2]]
    .map(([id, x, y]) => ({ id, x, y, rotation: 0 }));
  const joins = [[0, 1], [1, 2], [2, 3], [3, 0], [1, 4]].map(([a, b]) => ({ a, b }));
  const map = assemble(catalog, 0, rooms, joins, [[4, 2]]);
  validateMap(catalog, map);
  return map;
}

// SplitMix64, with the exact uint32 seed bits and ulong overflow used by the CLI.
function layout(catalog, seed, attempt) {
  const fallback = attempt === -1;
  let state = BigInt(seed >>> 0) | (BigInt(attempt >>> 0) << 32n);
  function pick(count) {
    if (fallback) return 0;
    state = BigInt.asUintN(64, state + 0x9e3779b97f4a7c15n);
    let z = state;
    z = BigInt.asUintN(64, (z ^ (z >> 30n)) * 0xbf58476d1ce4e5b9n);
    z = BigInt.asUintN(64, (z ^ (z >> 27n)) * 0x94d049bb133111ebn);
    return Number((z ^ (z >> 31n)) % BigInt(count));
  }
  const sign = () => pick(2) ? -1 : 1;
  const nodes = [{ x: 0, y: 0, role: 'entrance', ports: [] }], joins = [];
  const free = (x, y) => !nodes.some(n => n.x === x && n.y === y);
  function connect(a, b) {
    const d = dir(nodes[b].x - nodes[a].x, nodes[b].y - nodes[a].y);
    nodes[a].ports.push(d);
    nodes[b].ports.push((d + 2) % 4);
    joins.push({ a, b });
  }
  function add(from, dx, dy, role = 'combat') {
    const x = nodes[from].x + dx, y = nodes[from].y + dy;
    check(free(x, y), 'Room overlap in plan');
    const i = nodes.push({ x, y, role, ports: [] }) - 1;
    connect(from, i);
    return i;
  }
  function leg(from, rise, role) {
    const step = sign(), run = 1 + pick(2);
    for (let i = 0; i < rise; ++i) from = add(from, 0, 1);
    for (let i = 0; i < run; ++i) from = add(from, step, 0);
    return add(add(from, 0, 1), 0, 1, role);
  }
  function branch(fork, step, shortcut, remaining) {
    const a = add(fork, step, 0, shortcut ? 'fork' : 'combat');
    const b = add(a, step, 0, shortcut ? 'shortcut' : 'combat');
    const c = add(b, step, 0, shortcut ? 'fork' : 'combat');
    const bend = sign();
    if (shortcut) {
      const stop = add(a, 0, bend, 'haven');
      const reward = add(stop, step, 0, 'reward');
      connect(add(reward, step, 0, 'haven'), c);
    }
    let last = c;
    if (nodes.length + 2 + remaining * 4 < 38 && pick(2)) last = add(c, step, 0);
    return pick(2) ? add(last, 0, -bend, 'puzzle') : add(last, step, 0, 'puzzle');
  }

  const first = leg(0, 1, 'junction');
  const second = leg(first, 2, 'fork');
  leg(second, 2, 'exit');
  const solo = branch(first, sign(), true, 2);
  const side = sign();
  const left = branch(second, side, true, 1);
  const right = branch(second, -side, false, 0);
  const extra = sign();
  let cache = first + 1;
  while (cache < second && !free(nodes[cache].x + extra, nodes[cache].y)) ++cache;
  check(cache < second, 'No open edge for reward');
  add(cache, extra, 0, 'reward');

  const orientation = pick(4), rooms = [];
  for (const n of nodes) {
    const recent = new Set();
    for (let j = 0; j < rooms.length; j++) {
      const prev = nodes[j];
      if ((n.role === 'puzzle' && prev.role === n.role) ||
          Math.abs(n.x - prev.x) + Math.abs(n.y - prev.y) === 1) recent.add(rooms[j].id);
    }
    // Preserve candidate order and RNG calls even for choices superseded by
    // a non-repeating design later in the catalog.
    let count = 0, repeating = true, chosen;
    for (const d of catalog.designs) {
      if (d.role !== n.role) continue;
      const repeat = recent.has(d.id);
      if (!repeating && repeat) continue;
      for (const turn of d.rotations) {
        if (!n.ports.every(p => d.ports.includes(directions[(p + orientation + 4 - turn) % 4]))) continue;
        if (repeating && !repeat) {
          repeating = false;
          count = 0;
        }
        if (++count > 1 && (fallback || pick(count) !== 0)) continue;
        chosen = { id: d.id, ...rotate(n.x, n.y, orientation), rotation: turn };
      }
    }
    check(chosen, 'No matching design for ' + n.role);
    rooms.push(chosen);
  }
  return assemble(catalog, seed, rooms, joins, [[first, solo], [second, left, right]]);
}

export function generate(catalog, seed, log) {
  check(signed32(seed), 'Enter a signed 32-bit integer.');
  validateCatalog(catalog);
  for (let attempt = 0; attempt < 4; attempt++) {
    try {
      const map = layout(catalog, seed || 0, attempt);
      validateMap(catalog, map);
      return map;
    } catch (error) {
      if (!(error instanceof InvalidMap)) throw error;
      log?.('seed=' + seed + ' attempt=' + (attempt + 1) + ' rejected: ' + error.message);
    }
  }
  log?.('seed=' + seed + ' fallback');
  const backup = layout(catalog, seed || 0, -1);
  validateMap(catalog, backup);
  return backup;
}

function validateFloor(d) {
  check(array(d.tiles, SIZE, SIZE), 'Invalid tile rows in ' + d.id);
  const floor = new Set();
  for (let row = 0; row < SIZE; row++) {
    const line = d.tiles[row];
    check(typeof line === 'string' && line.length === SIZE && !/[^.#]/.test(line), 'Invalid tiles in ' + d.id);
    for (let col = 0; col < SIZE; col++) {
      const x = col - RADIUS, y = RADIUS - row;
      if (Math.max(Math.abs(x), Math.abs(y)) === RADIUS) {
        const door = Math.min(Math.abs(x), Math.abs(y)) <= 1 && d.ports.includes(directions[dir(x, y)]);
        check(door === (line[col] === '.'), 'Boundary disagrees with port in ' + d.id);
      } else if (line[col] === '.') floor.add(row * SIZE + col);
    }
  }
  for (const side of d.ports) {
    for (let k = -1; k <= 1; ++k) {
      const { x, y } = rotate(k, RADIUS - 1, directions.indexOf(side));
      check(floor.has((RADIUS - y) * SIZE + RADIUS + x), 'Blocked throat in ' + d.id);
    }
  }
  // Every interior tile must connect with the doorways sealed.
  const queue = [];
  check(floor.size > 0, 'Empty room ' + d.id);
  function visit(i) {
    if (floor.delete(i)) queue.push(i);
  }
  visit(floor.values().next().value);
  for (const i of queue) {
    visit(i - 1);
    visit(i + 1);
    visit(i - SIZE);
    visit(i + SIZE);
  }
  check(!floor.size, 'Disconnected floor in ' + d.id);
}

export function validateCatalog(catalog) {
  check(catalog?.content === '1' && Array.isArray(catalog.designs) && catalog.designs.length,
    'Unsupported or missing room catalog');
  const ids = new Set();
  for (const d of catalog.designs) {
    check(validId(d?.id) && !ids.has(d.id), 'Invalid or duplicate room id');
    ids.add(d.id);
    check(validId(d.role) && typeof d.ports === 'string' && /^[NESW]{1,4}$/.test(d.ports) &&
      new Set(d.ports).size === d.ports.length, 'Invalid role or ports in ' + d.id);
    check(array(d.rotations, 1, 4) && d.rotations.every(turn => inRange(turn, 0, 3)) &&
      new Set(d.rotations).size === d.rotations.length, 'Invalid rotations in ' + d.id);
    validateFloor(d);
    check(Array.isArray(d.spots), 'Missing anchors in ' + d.id);
    const occupied = new Set();
    for (const s of d.spots) {
      check(types.has(s?.kind), 'Unknown marker in ' + d.id);
      check(inRange(s.x, 1 - RADIUS, RADIUS - 1) && inRange(s.y, 1 - RADIUS, RADIUS - 1) &&
        d.tiles[RADIUS - s.y][RADIUS + s.x] === '.' && !occupied.has(s.y * SIZE + s.x), 'Unsafe spawn in ' + d.id);
      occupied.add(s.y * SIZE + s.x);
    }
  }
}

// Queue entries encode both room and activated switches. Walking past a
// pedestal and activating it are separate branches of the search.
function solve(start, exit, edges, switches, doors, states) {
  const n = edges.length, seen = new Uint8Array(n * states), queue = [];
  function visit(room, mask) {
    const state = mask * n + room;
    if (seen[state]) return;
    seen[state] = 1;
    queue.push(state);
  }
  visit(start, 0);
  for (const key of queue) {
    const room = key % n, mask = Math.floor(key / n);
    check(room !== exit || mask === states - 1, 'Exit bypasses a required switch');
    visit(room, mask | switches[room]);
    for (const next of edges[room]) {
      const require = doors[room * n + next];
      if ((mask & require) === require) visit(next, mask);
    }
  }
  check(!seen.includes(0, (states - 1) * n), 'Unreachable room, switch or exit');
}

const record = (value, count) => value && typeof value === 'object' && !Array.isArray(value) &&
  Object.keys(value).length === count;

function validateMap(catalog, map) {
  check(record(map, 9) && map.schema === 1 && map.generator === '1' &&
    map.rules === '1' && map.content === catalog.content && signed32(map.seed), 'Unsupported map version');
  const { rooms, joins, markers, gates } = map;
  check(array(rooms, 5, 64) && array(joins, 4, 128) && array(markers, 4, 256) &&
    array(gates, 1, 4), 'Map array size out of range');
  const n = rooms.length, occupied = new Set();
  const edges = Array.from({ length: n }, () => new Set());
  for (const r of rooms) {
    check(record(r, 4) && inRange(r.x, -64, 64) && inRange(r.y, -64, 64) &&
      !occupied.has(r.y * 129 + r.x), 'Overlapping room or invalid position');
    occupied.add(r.y * 129 + r.x);
    check(lookup(catalog, r.id).rotations.includes(r.rotation), 'Invalid room rotation');
  }
  for (const j of joins) {
    check(record(j, 2) && inRange(j.a, 0, n - 1) && inRange(j.b, 0, n - 1) &&
      !edges[j.a].has(j.b), 'Invalid or duplicate join');
    const { a, b } = j;
    const dx = rooms[b].x - rooms[a].x, dy = rooms[b].y - rooms[a].y;
    check(Math.abs(dx) + Math.abs(dy) === 1, 'Non-adjacent rooms');
    edges[a].add(b);
    edges[b].add(a);
  }
  for (const { a, b } of joins) {
    const x = (rooms[b].x - rooms[a].x) * RADIUS, y = (rooms[b].y - rooms[a].y) * RADIUS;
    check(walkable(catalog, map, a, x, y) && walkable(catalog, map, b, -x, -y), 'Mismatched doorways');
  }
  const expected = markersFor(catalog, rooms);
  check(markers.length === expected.length, 'Unexpected marker count');
  let start = -1, exit = -1, upgrades = 0, remaining = 0;
  for (let i = 0; i < markers.length; i++) {
    const s = markers[i], e = expected[i];
    check(record(s, 4) && s.kind === e.kind && s.room === e.room && s.x === e.x && s.y === e.y,
      'Misplaced spawn or marker order mismatch');
    switch (s.kind) {
      case 'start': check(start === -1, 'Duplicate start'); start = s.room; break;
      case 'exit': check(exit === -1, 'Duplicate exit'); exit = s.room; break;
      case 'upgrade': ++upgrades; break;
      case 'switch': ++remaining; break;
    }
  }
  check(start >= 0 && exit >= 0 && start !== exit && upgrades === 1, 'Expected one start, exit and upgrade');
  check(!markers.some(s => s.room === start && ['melee', 'ranged'].includes(s.kind)), 'Enemy at start');

  const switches = new Uint8Array(n), doors = new Uint8Array(n * n);
  let bit = 1;
  for (const gate of gates) {
    check(record(gate, 2) && inRange(gate.join, 0, joins.length - 1) && array(gate.switches, 1, 2),
      'Invalid gate');
    const { a, b } = joins[gate.join];
    check(!doors[a * n + b], 'Duplicate gate');
    for (const index of gate.switches) {
      check(inRange(index, 0, markers.length - 1) && markers[index].kind === 'switch', 'Wrong switch link');
      const { room } = markers[index];
      check(!switches[room], 'Repeated switch room');
      switches[room] = bit;
      doors[a * n + b] |= bit;
      bit <<= 1;
      --remaining;
    }
    doors[b * n + a] = doors[a * n + b];
  }
  check(remaining === 0, 'Unlinked switch');
  solve(start, exit, edges, switches, doors, bit);
}

export function validate(catalog, map) {
  validateCatalog(catalog);
  validateMap(catalog, map);
}

// Keep property order byte-for-byte compatible with Core/Canonical.cs and
// the Go service, independent of key order in the downloaded JSON.
export function canonical(map) {
  const { schema, generator, content, rules, seed, rooms, joins, markers, gates } = map;
  return JSON.stringify({
    schema, generator, content, rules, seed,
    rooms: rooms.map(({ id, x, y, rotation }) => ({ id, x, y, rotation })),
    joins: joins.map(({ a, b }) => ({ a, b })),
    markers: markers.map(({ kind, room, x, y }) => ({ kind, room, x, y })),
    gates: gates.map(({ join, switches }) => ({ join, switches }))
  });
}

export async function hash(text) {
  const bytes = new TextEncoder().encode(text);
  const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes));
  return Array.from(digest, n => n.toString(16).padStart(2, '0')).join('');
}

export function mapHash(map) {
  return hash(canonical(map));
}
