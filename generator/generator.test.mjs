import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { canonical, generate, RADIUS, SIZE, tutorial, walkable } from '../three/game/dungeon.js';

const root = fileURLToPath(new URL('../', import.meta.url));
const catalog = JSON.parse(readFileSync(root + 'shared/catalog.json', 'utf8'));
const fixture = readFileSync(root + 'shared/seed-42.json');
const options = ['--rules', '1', '--catalog', 'shared/catalog.json'];
function run(...args) {
  return spawnSync(process.execPath, ['--', 'generator/generate.mjs', ...args], { cwd: root, env: {} });
}

test('the weekly CLI emits exactly one canonical map without a trailing newline', () => {
  const output = run(...options, '--seed', '+042');
  assert.equal(output.status, 0, output.stderr.toString());
  assert.deepEqual(output.stdout, fixture);
  for (const seed of [-2147483648, 2147483647]) {
    const result = run('--seed', String(seed), ...options);
    assert.equal(result.status, 0, result.stderr.toString());
    assert.equal(result.stdout.toString(), canonical(generate(catalog, seed)));
  }
});

test('invalid options fail without emitting partial map bytes', () => {
  for (const args of [
    options, [...options, '--seed', '2147483648'], [...options, '--seed', ' 42'],
    [...options, '--seed', '-7', '--seed', '42'], [...options, '--seed', '0', '--extra', '1'],
    ['--seed', '42', '--rules', '2', '--catalog', 'shared/catalog.json'],
    ['--seed', '42', '--rules', '1', '--catalog', 'shared/tutorial.json']
  ]) {
    const result = run(...args);
    assert.equal(result.status, 1);
    assert.equal(result.stdout.length, 0);
    assert.match(result.stderr.toString(), /^Generation failed/);
  }
});

// Search actual walkable tiles, independently of the room graph solver.
// The state tracks the hero's position and the three collected seal bits.
function checkTiles(map) {
  const xs = map.rooms.map(r => r.x), ys = map.rooms.map(r => r.y);
  const x0 = Math.min(...xs), y0 = Math.min(...ys);
  const width = (Math.max(...xs) - x0 + 1) * SIZE + 2;
  const count = width * ((Math.max(...ys) - y0 + 1) * SIZE + 2);
  function cell(room, x, y) {
    const col = (xs[room] - x0) * SIZE + RADIUS + 1 + x;
    const row = (ys[room] - y0) * SIZE + RADIUS + 1 + y;
    return row * width + col;
  }
  const point = ({ room, x, y }) => cell(room, x, y);
  const floor = new Uint8Array(count);
  const locks = new Uint8Array(count);
  const seals = new Uint8Array(count);
  for (let i = 0; i < map.rooms.length; i++)
    for (let y = -RADIUS; y <= RADIUS; y++)
      for (let x = -RADIUS; x <= RADIUS; x++)
        floor[cell(i, x, y)] = walkable(catalog, map, i, x, y);

  let bit = 1;
  for (const gate of map.gates) {
    let required = 0;
    for (const index of gate.switches) {
      seals[point(map.markers[index])] = bit;
      required |= bit;
      bit <<= 1;
    }
    const { a, b } = map.joins[gate.join];
    const dx = xs[b] - xs[a], dy = ys[b] - ys[a];
    for (let k = -1; k <= 1; k++)
      locks[cell(a, dx * RADIUS + dy * k, dy * RADIUS + dx * k)] = required;
  }
  const exit = point(map.markers.find(m => m.kind === 'exit'));
  const visited = new Uint8Array(count);
  const queue = new Uint32Array(count * bit);
  let n = 0, tail = 0, reached = 0;
  function visit(tile, mask) {
    if (!floor[tile] || (locks[tile] & mask) !== locks[tile] || (visited[tile] & (1 << mask))) return;
    visited[tile] |= 1 << mask;
    queue[tail++] = tile * bit + mask;
  }
  visit(point(map.markers.find(m => m.kind === 'start')), 0);
  while (n < tail) {
    const key = queue[n++], mask = key % bit, tile = Math.floor(key / bit);
    reached |= 1 << mask;
    if (seals[tile]) visit(tile, mask | seals[tile]);
    visit(tile - 1, mask);
    visit(tile + 1, mask);
    visit(tile - width, mask);
    visit(tile + width, mask);
  }
  assert.equal(visited[exit], 1 << 7, 'only all three seals allow exit on seed ' + map.seed);
  assert.ok((reached & (1 << 3)) && (reached & (1 << 5)), 'both Twin orders on seed ' + map.seed);
}

test('1,000 weekly seeds have unique layouts and both seal orders work on the floor grid', () => {
  const layouts = new Set();
  // The gauntlet belongs to First Light, outside the weekly pool.
  const designs = new Set(tutorial(catalog).rooms.map(room => room.id));
  for (let seed = 0; seed < 1000; seed++) {
    const map = generate(catalog, seed, line => assert.doesNotMatch(line, /fallback/));
    assert.equal(map.seed, seed);
    assert.ok(map.rooms.length <= 38);
    assert.deepEqual(map.gates.map(g => g.switches.length), [1, 2]);
    assert.equal(canonical(map), canonical(generate(catalog, seed)));
    layouts.add(canonical({ ...map, seed: 0 }));
    for (const room of map.rooms) designs.add(room.id);
    checkTiles(map);
  }
  assert.equal(layouts.size, 1000);
  assert.equal(designs.size, catalog.designs.length);
});
