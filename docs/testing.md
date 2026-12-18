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

1. Open [the local game](http://127.0.0.1:4173/) or the generated `Builds/Starfall/index.html` file. Choose First Light, pick the Mage and try movement, fire and Blink. Skip with Enter. Check the countdown, camera, Nova, blessing choice and exit.
2. Choose seed 42. Follow the west passage past the center wall. Dodge the Serpent's venom and the Lion's marked pounce as the Sentinel advances. Check attack labels when enemies cross, damage numbers, object use, the map, pause, retry and hero switching.
3. Take a lethal hit before opening any gate. Confirm a return to the start, full health, two seconds of Ward and a five-second increase on the clock. Pause and resume, then die near an open gate. Check the landing, retained progress and cumulative ten-second penalty. Verify the final score includes it and Retry clears it.
4. Use the Archer's Volley and the Warrior's Aegis. Charge into the Lion during Pounce. Look for one hit, a blue Staggered meter and the disappearance of the pounce lane. Check that the charge shield tracks movement when aiming in another direction. Confirm the skill cooldown and that changing heroes resets the run on the same map.
5. Check the Light profile and a narrow landscape viewport with touch controls. Test a physical phone and controller separately before release.
6. Run the [weekly service](online.md), verify the downloaded map and start a ranked run. Pause and resume to check conversion to practice. For submission tests use a disposable local database.

## Combat balance

Both benchmarks stop at the first death so clears still measure single-life survival. The [respawn tests](../three/test/trial.respawn.test.js) separately check checkpoint selection, retained progress and cumulative scoring through the exit.

Run `npm run balance --prefix three` to compare three ways of playing the same generated courses. Each style runs all three heroes on [ten fixed seeds](../three/test/balance.mjs) at 60 simulation steps per second. Each hero takes Windstep on one run, then Prism with the Twin seals reversed on the other. The [pilot](../three/test/pilot.js) uses the regular movement, attack and interaction inputs. It follows the shortest tile paths between objectives. Its precise timing and knowledge of the map make these useful comparisons between builds. Human clear rates may differ.

| Play style | Clears at 9490ecd | Tougher guardians | Guardians with allies | Shield Charge and longer Cleave |
| --- | ---: | ---: | ---: | ---: |
| Hold fire and move | 50/60 | 0/60 | 0/60 | 0/60 |
| Rush with travel dashes and skills at close range | 59/60 | 33/60 | 2/60 | 2/60 |
| React to attacks, time defenses and respect Reflect | 60/60 | 60/60 | 47/60 | 48/60 |

With Shield Charge and the reactive pilot using Cleave at its new reach, the Warrior went from 18 to 19 clears in 20 runs. The Mage cleared 12/20 and the Archer 17/20. The separate [playthrough tests](../three/test/trial.runs.test.js) allow a wounded hero to detour to a reachable, unused healing fountain. Those tests cover all three heroes and both seal orders on seeds 0, 42 and −756.

After reducing the ranged fire rates, the reactive pilot cleared 7/20 runs as Mage, 14/20 as Archer and 19/20 as Warrior. The rush and held-fire clear totals stayed at 2/60 and 0/60. Holding fire for ten seconds at 30, 60 and 120 Hz produced 34 Moonbolts (previously 38) and 38 Quickshots (previously 43). The [attack tests](../three/test/trial.actions.test.js) check launch intervals and projectile travel independently.

With the original Blink and Haste, the reactive pilot cleared 13/20 runs as Mage, 15/20 as Archer and 19/20 as Warrior. Rush and held-fire results remained at 2/60 and 0/60.

The second fire rate change raised Moonbolt's interval to 500 ms and Quickshot's to 450 ms. Ten seconds of held fire produced 20 bolts or 23 arrows at fixed 30, 60 and 120 Hz. In muted Brave on seed 42, holding F reduced both firing rates by about 41% compared with the previous build. At natural frame timing, the 23rd arrow fell one frame outside the 600-frame window.

The same direct routes yielded 0/20 Mage, 4/20 Archer and 19/20 Warrior clears with reactive play. Rush and held fire stayed at 2/60 and 0/60.

With Blink triggering Nova on a departure stun and Haste speeding up Quickshot, the same reactive pilot cleared 2/20 as Mage, 6/20 as Archer and 19/20 as Warrior. With Haste shortened to one second, the Archer cleared 8/20 on the same routes. The other two heroes' totals stayed the same. Rush cleared 1/60 and held fire 0/60. The separate full-run tests use manual aim and back away between attacks for the two ranged heroes. The Mage now blinks away from nearby attackers and saves manual Nova when a stun will trigger it for free. All three heroes finished both seal orders on seeds 0, 42 and −756 without a death.

A separate Warrior comparison used the same approach on both builds for seeds 0–39. The pilot fought reachable groups in rooms 1–4, held F, closed to 3.15 units, dashed toward a visible enemy at 4.1–5.5 units and used Aegis within 5 units. With the two changes, hits taken dropped from 128 to 85 and single-life clears rose from 37 to 40.

Run `npm run balance:mage --prefix three` to isolate ranged combat. The [Mage pilot](../three/test/mage.mjs) targets the reachable enemies in rooms 1–4 on seeds 0–99, backs away while holding Moonbolt and uses neither Nova nor dash. A clear requires surviving the last incoming attacks for one second. These opening fights had no Reflect damage.

| Mage opening | Untouched before allies | Untouched with allies | Untouched at 295 ms | Clears at 295 ms | Untouched at 500 ms | Clears at 500 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Aim assist | 83/100 | 6/100 | 4/100 | 95/100 | 0/100 | 60/100 |
| Manual aim | 77/100 | 25/100 | 18/100 | 100/100 | 8/100 | 86/100 |

For a quick browser check, take the Mage west on seed 42 and let the Lion approach. In muted Brave at 60 Hz, [blinking away](gallery/sunfall/blink.jpg) stunned the Lion and triggered a single Nova for 2 damage. Q stayed ready and a manual cast started the usual six-second cooldown. Blinking toward the pack from an empty spot played only the Blink cue. The [movement tests](../three/test/trial.actions.test.js) also cover a Nova already on cooldown, hidden targets and locked gates.

On the same seed, hold Attack and move while dashing as the Archer. [Haste](gallery/sunfall/haste.jpg) lasts 60 frames at 60 Hz, starting when Dash ends. Movement rises from 5.5 to 6.6 units per second and Quickshot's interval drops from 450 to 375 ms. The [timing tests](../three/test/trial.actions.test.js) check both bonuses at 30, 60 and 120 Hz, including a shot that begins during Haste and fires after it expires.

Before Blink, the Mage finished the opening fight with 5/6 health walking and 6/6 dashing. The health bars stayed separate as the Sentinel crossed the Lion. On Detailed at 1920 × 1080 with a GeForce RTX 3080, none of 600 animation-frame intervals exceeded 25 ms.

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
