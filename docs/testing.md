# Verification and builds

Use Node.js 22+, npm and ImageMagick 7 with WebP support. From the repository root, run the following.

```sh
npm ci --prefix three
npm test --prefix three
npm run build --prefix three
npm start --prefix three
```

The browser tests below use the output of the full build. The automated tests run in Node, including deterministic generation, a separate grid solver, both seal orders, hero abilities, guardian attacks, animated vertices, interactive objects, weekly requests and local serving. The [weekly CLI](../generator/generate.mjs) also checks compatibility with the seed fixtures through the [generator tests](../generator/generator.test.mjs).

For a backend and audio check, run `bash tools/check.sh`. This also requires Go 1.26.4+, a C compiler, Python 3 and NumPy. Set `TEST_DATABASE_URL` to an empty disposable PostgreSQL database to exercise migrations, weekly publication, timing checks and scores. See [weekly time trials](online.md) for setup.

## Browser checklist

1. Open [the local game](http://127.0.0.1:4173/) or the generated `Builds/Starfall/index.html` file. Choose First Light, pick the Mage and try movement, fire and dash. Skip with Enter. Check the countdown, camera, Nova, blessing choice and exit.
2. Choose seed 42. Follow the west passage past the center wall. Watch the Lion's paws as it approaches and dodge the marked pounce. Check ranged attacks, damage numbers, object use, the map, pause, retry and hero switching.
3. Use the Archer's Volley and the Warrior's Aegis. Confirm the skill cooldown and that changing heroes resets the run on the same map.
4. Check the Light profile and a narrow landscape viewport with touch controls. Test a physical phone and controller separately before release.
5. Run the [weekly service](online.md), verify the downloaded map and start a ranked run. Pause and resume to check conversion to practice. For submission tests use a disposable local database.

## Three.js frame pacing on 2026-12-17

The full-game check used the Mage on seed 42, Detailed graphics, a GeForce RTX 3080 and a private headless Brave window with hardware WebGL 2. A test harness drove the same route from the landing through the first fights. It advanced three 1/60-second simulation steps per draw and measured 500 browser animation-frame intervals during movement at 1920 × 1080. Both runs ended at the same position. Each used a fresh browser profile with audio output muted.

| Measured interval | Original | After preparing resources during loading |
| --- | ---: | ---: |
| Median | 16.7 ms | 16.7 ms |
| Longest | 266.7 ms | 16.8 ms |
| Frames over 25 ms | 24 | 0 |
| Initial course preparation | 7.5 s | 9.3 s |

The slow frames coincided with texture transfers and shader compilation. The revised client prepares the course textures, rigs and effects before play. A longer 2560 × 1440 run through the portal used six simulation steps per draw and kept the same 28 shader programs throughout. These checks measure browser callback pacing at 60 Hz. They do not measure physical display latency or predict results on other hardware.

To check a build manually, start with a fresh tab, choose the Mage on seed 42 and record frame intervals from the first movement. Dash around the center wall toward the west, fire at the Lion, and continue into new rooms. Include the first encounter with each guardian, since retries can reuse cached resources. Repeat on Light and check that the warning appears before the attack.
