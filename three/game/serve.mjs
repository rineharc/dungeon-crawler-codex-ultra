// Development server for the built game. The browser only contacts its own
// origin. Local files and the Go API both work without CORS configuration.
import { createServer } from 'node:http';
import { createReadStream } from 'node:fs';
import { realpath, stat } from 'node:fs/promises';
import { extname, isAbsolute, relative, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { pipeline } from 'node:stream/promises';

const defaultRoot = fileURLToPath(new URL('../../Builds/Starfall/', import.meta.url));
const types = {
  '.html':'text/html; charset=utf-8', '.js':'text/javascript; charset=utf-8',
  '.txt':'text/plain; charset=utf-8',
  '.mjs':'text/javascript; charset=utf-8', '.css':'text/css; charset=utf-8',
  '.json':'application/json', '.bin':'application/octet-stream', '.gz':'application/gzip',
  '.jpg':'image/jpeg', '.jpeg':'image/jpeg', '.webp':'image/webp', '.png':'image/png',
  '.ico':'image/x-icon', '.svg':'image/svg+xml', '.glb':'model/gltf-binary',
  '.woff':'font/woff', '.woff2':'font/woff2', '.ttf':'font/ttf',
  '.ogg':'audio/ogg', '.mp3':'audio/mpeg', '.wav':'audio/wav', '.m4a':'audio/mp4',
  '.mp4':'video/mp4', '.webm':'video/webm', '.wasm':'application/wasm'
};

function fail(res, status, error) {
  res.writeHead(status, { 'Content-Type':'application/json', 'Cache-Control':'no-store' });
  res.end(JSON.stringify({error}));
}

function backend(url) {
  const u = new URL(url);
  const loopback = ['127.0.0.1', 'localhost', '[::1]'].includes(u.hostname);
  if (u.username || u.password || u.search || u.hash ||
      !(u.protocol === 'https:' || (loopback && u.protocol === 'http:'))) {
    throw new Error('Set STARFALL_API to HTTPS or a local loopback address.');
  }
  return u.href.replace(/\/+$/, '');
}

async function proxy(req, res, api, url) {
  const method = req.method;
  const route = method + ' ' + url.pathname;
  if (!['GET /v1/weekly', 'GET /v1/leaderboard', 'POST /v1/guests', 'POST /v1/attempts', 'PATCH /v1/me'].includes(route)
      && !/^POST \/v1\/attempts\/[0-9a-f-]{36}\/finish$/i.test(route)) return fail(res, 404, 'Unknown weekly action.');
  const headers = {};
  if (req.headers.authorization) headers.Authorization = req.headers.authorization;
  let body;
  if (method !== 'GET') {
    if (!/^application\/json(?:;|$)/i.test(req.headers['content-type'] || '')) {
      return fail(res, 415, 'Expected JSON.');
    }
    headers['Content-Type'] = 'application/json';
    let size = 0;
    const chunks = [];
    for await (const chunk of req) {
      size += chunk.length;
      if (size > 32 * 1024) return fail(res, 413, 'Request too large.');
      chunks.push(chunk);
    }
    body = Buffer.concat(chunks);
  }
  try {
    const result = await fetch(api + url.pathname + url.search, {
      method, headers, body, redirect: 'error', signal: AbortSignal.timeout(9000)
    });
    const payload = Buffer.from(await result.arrayBuffer());
    for (const key of ['X-Map-Hash', 'X-Week', 'X-Ends-At']) {
      if (result.headers.has(key)) res.setHeader(key, result.headers.get(key));
    }
    res.writeHead(result.status, {
      'Content-Type':'application/json', 'Content-Length':payload.length, 'Cache-Control':'no-store'
    });
    res.end(payload);
  } catch {
    fail(res, 503, 'Weekly service unavailable. Offline runs still work.');
  }
}

async function sendFile(req, res, root, path) {
  if (req.method !== 'GET' && req.method !== 'HEAD') return fail(res, 405, 'Use GET or HEAD.');
  const target = await realpath(resolve(root, path === '/' ? 'index.html' : '.' + decodeURIComponent(path)));
  const local = relative(root, target);
  if (isAbsolute(local) || local.split(sep).some(name => name.startsWith('.'))) return fail(res, 404, 'Not found.');
  const file = await stat(target);
  if (!file.isFile()) return fail(res, 404, 'Not found.');
  const headers = {
    'Content-Type': types[extname(target).toLowerCase()] || 'application/octet-stream',
    'Cache-Control':'no-cache', 'Accept-Ranges':'bytes', 'Content-Length':file.size
  };
  const range = /^bytes=(\d+)-(\d*)$/.exec(req.headers.range);
  const options = {};
  if (range) {
    options.start = +range[1];
    options.end = range[2] ? Math.min(file.size - 1, +range[2]) : file.size - 1;
    if (options.start > options.end) {
      res.writeHead(416, { 'Content-Range':'bytes */' + file.size });
      res.end();
      return;
    }
    headers['Content-Range'] = 'bytes ' + options.start + '-' + options.end + '/' + file.size;
    headers['Content-Length'] = options.end - options.start + 1;
  }
  res.writeHead(range ? 206 : 200, headers);
  if (req.method === 'HEAD') res.end();
  else await pipeline(createReadStream(target, options), res);
}

export async function gameServer({root = defaultRoot, api = process.env.STARFALL_API || 'http://127.0.0.1:8080'} = {}) {
  root = await realpath(root);
  api = backend(api);
  const server = createServer(async (req, res) => {
    res.setHeader('X-Content-Type-Options', 'nosniff');
    const port = req.socket.localPort;
    const host = req.headers.host;
    if (!['127.0.0.1:' + port, 'localhost:' + port].includes(host) &&
        !(port === 80 && ['127.0.0.1', 'localhost'].includes(host))) return fail(res, 403, 'Use localhost.');
    const origin = 'http://' + host;
    if (req.headers.origin && req.headers.origin !== origin) return fail(res, 403, 'Invalid origin.');
    try {
      const url = new URL(req.url, origin);
      if (url.origin !== origin) return fail(res, 400, 'Invalid request.');
      if (url.pathname.startsWith('/v1/')) await proxy(req, res, api, url);
      else await sendFile(req, res, root, url.pathname);
    } catch {
      if (!res.headersSent) fail(res, 404, 'Not found.');
      else res.destroy();
    }
  });
  return server;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2);
  const port = args.length ? Number(args[1]) : 4173;
  if ((args.length && (args[0] !== '--port' || args.length !== 2)) ||
      !Number.isInteger(port) || port < 0 || port > 65535) {
    throw new Error('Usage: node three/game/serve.mjs [--port 4173]');
  }
  const server = await gameServer();
  server.listen(port, '127.0.0.1', () => console.log('Starfall at http://127.0.0.1:' + server.address().port + '/'));
}
