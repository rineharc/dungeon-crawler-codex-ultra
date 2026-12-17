// The weekly job hashes stdout verbatim. Keep logging on stderr and reuse
// the same dependency-free generator, validation and serialization as play.
import { readFileSync } from 'node:fs';
import { canonical, generate, parseSeed } from '../three/game/dungeon.js';

function parseFlags(args) {
  const usage = 'Usage: node generator/generate.mjs --seed INT32 --rules 1 --catalog PATH';
  const flags = new Map();
  for (let i = 0; i < args.length; i += 2) {
    const name = args[i];
    if (!['--seed', '--rules', '--catalog'].includes(name) || flags.has(name) || i + 1 === args.length)
      throw new Error(usage);
    flags.set(name, args[i + 1]);
  }
  const raw = flags.get('--seed');
  const seed = parseSeed(raw);
  if (flags.size !== 3 || flags.get('--rules') !== '1' || seed === null || raw !== raw.trim())
    throw new Error(usage);
  return { seed, path: flags.get('--catalog') };
}

try {
  const { seed, path } = parseFlags(process.argv.slice(2));
  const catalog = JSON.parse(readFileSync(path, 'utf8'));
  const map = generate(catalog, seed, line => console.error(line));
  process.stdout.write(canonical(map));
} catch (error) {
  console.error('Generation failed: ' + error.message);
  process.exitCode = 1;
}
