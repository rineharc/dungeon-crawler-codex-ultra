import { hash, validate } from './dungeon.js';

export const PAGE_SIZE = 6;
const unavailable = 'Weekly service unavailable. Offline runs still work.';
const incompatible = 'Incompatible challenge. Please update Starfall.';
const int = n => Number.isSafeInteger(n) && n > 0;
const token = s => typeof s === 'string' && /^[A-Za-z0-9_-]{43}$/.test(s);
const uuid = s => typeof s === 'string' && /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(s);
const row = r => int(r?.rank) && int(r?.bestMs) && validName(r.name);

export function validName(value) {
  if (typeof value !== 'string') return false;
  const s = value.trim();
  // Go's unicode.IsPrint accepts letters, marks, numbers, punctuation, symbols
  // and ASCII space. The API also excludes the two angle brackets.
  return [...s].length <= 24 && !/[<>]/.test(s) && /^[\p{L}\p{M}\p{N}\p{P}\p{S} ]+$/u.test(s);
}

function authority(endpoint) {
  try {
    const u = new URL(endpoint);
    const loopback = ['localhost', '[::1]'].includes(u.hostname) || /^127(?:\.\d+){3}$/.test(u.hostname);
    if (u.username || u.password || u.search || u.hash) return null;
    if (u.protocol === 'https:' || (u.protocol === 'http:' && loopback)) return u.href.replace(/\/+$/, '');
  } catch { /* file: games have no service origin */ }
  return null;
}

function readStorage() {
  try { return globalThis.localStorage; } catch { return null; }
}

// Guest credentials belong to one authority and never travel through a
// redirect. Offline runs do not need storage, an identity or any requests.
export class Weekly {
  #catalog;
  #endpoint;
  #store;
  #key;
  #token = '';
  #controller;
  #fetch;

  name = 'Wayfarer';
  week = '';
  hash = '';
  map = null;
  board = null;
  page = 0;
  receipt = null;
  attempt = null;
  error = null;

  constructor(catalog, endpoint = globalThis.location?.origin, options = {}) {
    this.#catalog = catalog;
    this.#endpoint = authority(endpoint);
    this.#fetch = options.fetch ?? globalThis.fetch.bind(globalThis);
    this.#store = options.storage ?? readStorage();
    this.#key = 'starfall.weekly.' + this.#endpoint;
    if (!this.#endpoint) return;
    try {
      const guest = JSON.parse(this.#store?.getItem(this.#key) || 'null');
      if (validName(guest?.name)) this.name = guest.name;
      if (token(guest?.token)) this.#token = guest.token;
    } catch { /* Missing or disabled browser storage leaves an in-memory guest. */ }
  }

  #remember() {
    try {
      this.#store?.setItem(this.#key, JSON.stringify({ name: this.name, token: this.#token }));
    } catch { /* The current tab can still use its guest token. */ }
  }

  cancel() {
    this.#controller?.abort();
    this.#controller = null;
    this.attempt = null;
  }

  #fail(message) {
    this.error = message;
    throw new Error(message);
  }

  async #send(method, path, body = null, auth = true) {
    this.error = null;
    if (!this.#endpoint) this.#fail('Open Starfall via the local game server or HTTPS to play weekly trials.');
    this.#controller?.abort();
    const controller = this.#controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 9000);
    const headers = {};
    if (body) headers['Content-Type'] = 'application/json';
    if (auth && this.#token) headers.Authorization = 'Bearer ' + this.#token;
    let response, text, digest;
    try {
      response = await this.#fetch(this.#endpoint + '/v1/' + path, {
        method, headers, signal: controller.signal, cache: 'no-store', credentials: 'omit', redirect: 'error',
        body: body ? JSON.stringify(body) : undefined
      });
      text = await response.text();
      if (path === 'weekly' && response.ok) digest = await hash(text);
      if (controller.signal.aborted) throw controller.signal.reason;
    } catch (error) {
      if (this.#controller !== controller) throw error;
      this.#fail(unavailable);
    } finally {
      clearTimeout(timer);
      if (this.#controller === controller) this.#controller = null;
    }
    if (!response.ok) {
      if (response.status === 401) {
        this.#token = '';
        this.attempt = null;
        this.#remember();
      }
      if (response.status === 409 && path === 'attempts') this.map = null;
      let message;
      try { message = JSON.parse(text)?.error; } catch { /* Proxies may send HTML. */ }
      this.#fail(typeof message === 'string' && message ? message : unavailable);
    }
    if (path === 'weekly') {
      const expected = response.headers.get('X-Map-Hash');
      const week = response.headers.get('X-Week');
      if (digest !== expected) this.#fail('Map verification failed. Download again.');
      const start = new Date(week);
      if (!/^\d{4}-\d{2}-\d{2}$/.test(week) || start.getUTCDay() !== 1 ||
          start.toISOString().slice(0, 10) !== week) this.#fail(incompatible);
      try {
        const map = JSON.parse(text);
        validate(this.#catalog, map);
        return { map, week, hash: expected };
      } catch { this.#fail(incompatible); }
    }
    try { return JSON.parse(text); } catch { this.#fail(incompatible); }
  }

  async load() {
    this.cancel();
    this.map = this.board = this.receipt = null;
    this.week = this.hash = '';
    this.page = 0;
    const result = await this.#send('GET', 'weekly', null, false);
    Object.assign(this, result);
    return this.map;
  }

  async saveName(display) {
    if (!validName(display)) this.#fail('Choose 1–24 visible characters without angle brackets.');
    const create = !this.#token;
    const result = await this.#send(create ? 'POST' : 'PATCH', create ? 'guests' : 'me',
      { name: display.trim() }, !create);
    if (!validName(result?.name) || (create && !token(result.token))) this.#fail(incompatible);
    if (create) this.#token = result.token;
    this.name = result.name;
    this.#remember();
    return this.name;
  }

  async begin() {
    this.attempt = this.receipt = null;
    if (!this.map) this.#fail('Download this week’s map before starting a ranked run.');
    if (!this.#token) await this.saveName(this.name);
    const result = await this.#send('POST', 'attempts', {
      week: this.week, hash: this.hash, rulesVersion: this.map.rules
    });
    if (!uuid(result?.id)) this.#fail(incompatible);
    this.attempt = result.id;
    return this.attempt;
  }

  async finish(trial) {
    if (!this.attempt) this.#fail('Start a ranked attempt before submitting a time.');
    const events = trial.events.map(({ kind, id, atMs }) => ({ kind, id, atMs }));
    const result = await this.#send('POST', 'attempts/' + this.attempt + '/finish', {
      elapsedMs: trial.ms, events
    });
    if (result?.accepted !== true || !int(result.rank) || !int(result.bestMs)) this.#fail(incompatible);
    this.receipt = result;
    return result;
  }

  async scores(page = 0) {
    if (!Number.isSafeInteger(page * PAGE_SIZE) || !Number.isInteger(page) || page < 0) this.#fail('Invalid page.');
    const query = new URLSearchParams({ week: this.week, offset: page * PAGE_SIZE, limit: PAGE_SIZE });
    const result = await this.#send('GET', 'leaderboard?' + query);
    if (!Array.isArray(result?.entries) || result.entries.length > PAGE_SIZE || !result.entries.every(row) ||
        !Number.isSafeInteger(result.total) || result.total < result.entries.length ||
        (result.personal != null && !row(result.personal))) this.#fail(incompatible);
    this.board = result;
    this.page = page;
    return result;
  }
}
