import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import {
  generate, tutorial, validateCatalog, validate, walkable, canonical, parseSeed, mapHash
} from '../game/dungeon.js';

const file = path => readFileSync(new URL('../../' + path, import.meta.url), 'utf8');
const catalog = JSON.parse(file('Assets/Resources/Catalog.json'));

test('First Light and seed 42 match the shared .NET fixtures byte for byte', () => {
  for (const [name, map] of [['tutorial', tutorial(catalog)], ['seed-42', generate(catalog, 42)]]) {
    const fixture = file('shared/' + name + '.json');
    assert.equal(canonical(map), fixture);
    // Wire order is canonical even when an object has been reconstituted differently.
    assert.equal(canonical(Object.fromEntries(Object.entries(map).reverse())), fixture);
    validate(catalog, JSON.parse(fixture));
  }
});

test('signed seed parsing and SplitMix64 parity at the CLI boundaries', async () => {
  assert.equal(parseSeed(' -000 '), 0);
  assert.equal(parseSeed('+042'), 42);
  for (const invalid of ['2147483648', '-2147483649', '', '  ', '-', '2e3', '1.0', '0x2a']) {
    assert.equal(parseSeed(invalid), null);
  }
  for (const seed of [NaN, 1.1, '0', 2147483648, -2147483649]) assert.throws(() => generate(catalog, seed));
  // SHA-256 of the raw Generator CLI output with --rules 1.
  for (const [seed, digest] of [
    [-2147483648, 'd2a89d465479bc1dd68ad82254d295563798b56d2ad933243896e2de0d9bf445'],
    [-756, 'ccabd03f505ad1296b59695d7b54f781a93490e5923fd9b42a229b65a7ff4a88'],
    [-1, '25acd3ed00417e832b1006ffaa8c5bc6616eb076228ae5a46e01a2f8de7e8d37'],
    [0, '406d5d08e5899e3d42a041aed70bcf87460417404127d1a9756b394d5fb22ace'],
    [1, '5412feb89db59ab326ca225c5b7b73fbdfbbe094b672bc7de03acdec2a0b62cf'],
    [42, '147689b6b7b1b7aa87f686597475cd30ffecf2ac9cabde830f6de02c3f3cc095'],
    [2147483647, 'fb8af256b01f6a0fb6d7f324fb5adec9d3f006a34185bee500064a6b925602b8']
  ]) {
    assert.equal(parseSeed(String(seed)), seed);
    assert.equal(await mapHash(generate(catalog, seed)), digest);
  }
});

test('signed courses stay within budget with one Sun and two Twin seals', () => {
  const layouts = new Set();
  for (let seed = -128; seed < 128; seed++) {
    const map = generate(catalog, seed);
    assert(map.rooms.length <= 38);
    assert.deepEqual(map.gates.map(g => g.switches.length), [1, 2]);
    validate(catalog, map);
    layouts.add(canonical({ ...map, seed: 0 }));
  }
  assert.equal(layouts.size, 256);
});

test('bounded generation retries and tested fallback retain the requested seed', () => {
  const limited = structuredClone(catalog);
  for (const d of limited.designs) if (d.role === 'shortcut') d.rotations = [1];
  let retry = false, fallback = false;
  for (let seed = 0; seed < 256 && !(retry && fallback); seed++) {
    const logs = [];
    const map = generate(limited, seed, line => logs.push(line));
    assert.equal(map.seed, seed);
    validate(limited, map);
    if (logs.length === 5) {
      assert.match(logs.at(-1), /fallback/);
      fallback = true;
    } else if (logs.length > 0) retry = true;
    assert(logs.length <= 5);
  }
  assert(retry && fallback);
});

test('collision opens three tiles per joined edge, seals all other ports and rotates each marker', () => {
  for (const map of [tutorial(catalog), generate(catalog, 42)]) {
    map.rooms.forEach((r, i) => {
      for (const [dx, dy] of [[1, 0], [0, 1], [-1, 0], [0, -1]]) {
        const next = map.rooms.findIndex(s => s.x === r.x + dx && s.y === r.y + dy);
        const joined = map.joins.some(({a, b}) => (a === i && b === next) || (b === i && a === next));
        for (let j = -6; j <= 6; j++) {
          const open = walkable(catalog, map, i, dx * 6 + dy * j, dy * 6 + dx * j);
          assert.equal(open, joined && Math.abs(j) <= 1);
        }
      }
    });
    for (const s of map.markers) assert(walkable(catalog, map, s.room, s.x, s.y));
  }
});

test('validation rejects broken content, impossible switch paths and gate bypasses', () => {
  for (const corrupt of [
    d => d[1].id = d[0].id,
    d => d[0].rotations.push(0),
    d => d[0].tiles[12] = '#####...#####',
    d => d[0].tiles[1] = '#....###....#',
    d => d[0].spots[0].x = 6
  ]) {
    const copy = structuredClone(catalog);
    corrupt(copy.designs);
    assert.throws(() => validateCatalog(copy));
  }
  for (const corrupt of [
    m => m.seed = 1.1,
    m => m.schema++,
    m => m.content = '2',
    m => m.rooms[1] = m.rooms[0],
    m => m.rooms[0].rotation = (m.rooms[0].rotation + 2) % 4,
    m => m.joins[1] = { a: 1, b: 0 },
    m => m.markers[0].x++,
    m => m.gates[1].switches[0] = m.gates[1].switches[1],
    m => m.gates[1].join = m.joins.length - 1,
    m => m.gates[0].join = m.joins.findIndex(j => j.b === m.markers[m.gates[0].switches[0]].room),
    m => {
      const [sun, twins] = m.gates;
      [sun.switches[0], twins.switches[0]] = [twins.switches[0], sun.switches[0]];
    },
    m => m.rooms[2].id = 'unknown'
  ]) {
    const map = generate(catalog, 42);
    corrupt(map);
    assert.throws(() => validate(catalog, map));
  }
});
