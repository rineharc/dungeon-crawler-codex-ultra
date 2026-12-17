import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { once } from 'node:events';
import { fileURLToPath } from 'node:url';
import { Weekly, validName } from '../game/weekly.js';
import { hash } from '../game/dungeon.js';
import { gameServer } from '../game/serve.mjs';

const file = path => readFileSync(new URL('../../' + path, import.meta.url), 'utf8');
const catalog = JSON.parse(file('Assets/Resources/Catalog.json'));
const bytes = file('shared/seed-42.json');
const digest = '147689b6b7b1b7aa87f686597475cd30ffecf2ac9cabde830f6de02c3f3cc095';
const week = '2026-12-14';
const headers = { 'X-Map-Hash': digest, 'X-Week': week };
const token = 'a'.repeat(43);
const id = '89da9a14-ce01-4019-a288-82bda1583c31';
const endpoint = 'https://starfall.invalid';

function storage() {
  const values = new Map();
  return { getItem: key => values.get(key), setItem: (key, value) => values.set(key, value) };
}

function deferredClient(...responses) {
  const requests = [];
  const fetch = async (url, options) => {
    requests.push({url, ...options});
    return responses.shift();
  };
  return {client: new Weekly(catalog, endpoint, {fetch, storage: storage()}), requests};
}

test('display names match the Go service, counting Unicode code points', () => {
  for (const s of [' A ', 'Nº 1', '王者🌙', '🌞'.repeat(24), 'Bøw & Blade']) assert(validName(s));
  for (const s of ['\t ', 'x\ny', 'L<', '>', '★'.repeat(25), 'A\u200bB', 42]) assert(!validName(s));
});

test('weekly rejects an unverified payload, invalid course, unsupported week and stale request', async () => {
  const bad = JSON.parse(bytes);
  bad.gates[0].switches[0] = 0;
  const body = JSON.stringify(bad);
  const {client, requests} = deferredClient(
    new Response(bytes + ' ', {headers}),
    new Response(body, {headers: {...headers, 'X-Map-Hash': await hash(body)}}),
    new Response(bytes, {headers: {...headers, 'X-Week': '2026-12-15'}}),
    new Response(bytes, {headers}),
    new Response(bytes, {headers})
  );
  await assert.rejects(client.load(), /verification/);
  await assert.rejects(client.load(), /Incompatible/);
  await assert.rejects(client.load(), /Incompatible/);
  const loading = client.load();
  client.cancel();
  await assert.rejects(loading, {name:'AbortError'});
  assert.equal(client.map, null);
  assert.equal(client.error, null);
  assert.equal((await client.load()).seed, 42);
  assert.equal(client.attempt, null);
  assert(requests.every(r => r.method === 'GET' && !r.headers.Authorization &&
    r.redirect === 'error' && r.credentials === 'omit' && r.cache === 'no-store'));
});

test('expired tokens are discarded and a Monday rollover invalidates the old map', async () => {
  const {client, requests} = deferredClient(
    new Response(bytes, {headers}),
    Response.json({name:'Rook', token}),
    Response.json({error:'Guest not found.'}, {status:401}),
    Response.json({name:'Rook', token}),
    Response.json({error:'Challenge changed.'}, {status:409})
  );
  await client.load();
  await client.saveName('Rook');
  await assert.rejects(client.begin(), /Guest not found/);
  assert.equal(client.attempt, null);
  assert.equal(client.map.seed, 42);
  await assert.rejects(client.begin(), /Challenge changed/);
  assert.equal(client.map, null);
  assert.equal(client.attempt, null);
  assert.equal(requests[3].url, endpoint + '/v1/guests');
  assert.equal(requests[3].headers.Authorization, undefined);
  await assert.rejects(client.begin(), /Download/);
  await assert.rejects(client.finish({}), /Start a ranked/);
  assert.equal(requests.length, 5);
});

test('a local file makes no network calls and disabled storage does not prevent ranked play', async () => {
  const fetch = () => { throw new Error('Unexpected network call'); };
  for (const origin of ['file:///tmp/index.html', 'null', 'http://example.org', 'https://name:secret@example.org']) {
    const guest = new Weekly(catalog, origin, {fetch});
    await assert.rejects(guest.load(), /local game server/);
  }
  const denied = () => { throw new Error('Storage disabled'); };
  const client = new Weekly(catalog, endpoint, {
    storage: {getItem: denied, setItem: denied},
    fetch: url => url.endsWith('/guests') ? Response.json({name:'Rook', token}) : Response.json({name:'Knight'})
  });
  assert.equal(await client.saveName('Rook'), 'Rook');
  assert.equal(await client.saveName('Knight'), 'Knight');
});

async function listen(t, server) {
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(() => new Promise(resolve => server.close(resolve)));
  return 'http://127.0.0.1:' + server.address().port;
}

test('loopback server proxies ranked attempts, retry, names, paged scores and exact map bytes', async t => {
  const seen = [];
  const player = {rank:7, bestMs:89000, name:'Rook'};
  const replies = [
    [200, bytes],
    [200, {name:'Wayfarer', token}],
    [200, {id}],
    [422, {error:'Invalid time.'}],
    [200, {accepted:true, bestMs:89000, rank:7}],
    [200, {name:'Rook'}],
    [200, {entries:[player], personal:player, total:7}]
  ];
  const api = await listen(t, createServer(async (req, res) => {
    let body = '';
    for await (const chunk of req) body += chunk;
    seen.push([req.method, req.url, req.headers.authorization, body ? JSON.parse(body) : null]);
    const [status, data] = replies.shift() || [500, {}];
    res.writeHead(status, data === bytes ? headers : {});
    res.end(data === bytes ? bytes : JSON.stringify(data));
  }));
  const root = fileURLToPath(new URL('../../shared', import.meta.url));
  const base = await listen(t, await gameServer({root, api}));
  const range = await fetch(base + '/seed-42.json', {headers:{Range:'bytes=0-23'}});
  assert.equal(range.status, 206);
  assert.equal(await range.text(), bytes.slice(0,24));
  assert.equal((await fetch(base + '/v1/other')).status, 404);
  assert.equal((await fetch(base + '/v1/weekly', {headers:{Origin:endpoint}})).status, 403);

  const options = {storage:storage()};
  const client = new Weekly(catalog, base, options);
  await client.load();
  assert.equal(seen.length, 1); // Practice requires neither a guest nor an attempt.
  assert.equal(await client.begin(), id);
  const events = [{kind:'switch',id:'4',atMs:30000},{kind:'exit',id:'exit',atMs:89000}];
  const trial = {ms:89000, events};
  await assert.rejects(client.finish(trial), /Invalid time/);
  assert.equal(client.receipt, null);
  await client.finish(trial);
  assert.equal(client.receipt.rank, 7);
  await client.saveName(' Rook ');
  const fresh = new Weekly(catalog, base+'/', options);
  assert.equal(fresh.name, 'Rook');
  assert.equal(new Weekly(catalog, endpoint, options).name, 'Wayfarer');
  await client.scores(1);
  assert.deepEqual(client.board.personal, player);
  assert.equal(client.page, 1);

  const auth = 'Bearer ' + token;
  const submit = ['POST','/v1/attempts/' + id + '/finish',auth,{elapsedMs:89000,events}];
  assert.deepEqual(seen, [
    ['GET','/v1/weekly',undefined,null],
    ['POST','/v1/guests',undefined,{name:'Wayfarer'}],
    ['POST','/v1/attempts',auth,{week,hash:digest,rulesVersion:'1'}],
    submit, submit,
    ['PATCH','/v1/me',auth,{name:'Rook'}],
    ['GET','/v1/leaderboard?week='+week+'&offset=6&limit=6',auth,null]
  ]);
});
