# Starfall · 2026-12-18

The [Three.js game](three/README.md) is the active client. [Play locally](http://127.0.0.1:4173/) after starting the server or open `Builds/Starfall/index.html` offline. For future work use [three/game](three/game/), [three/assets](three/assets/), [three/library](three/library/) and the [shared catalog](shared/catalog.json). Keep browser automation muted.

## Combat

The [Mage's Blink](docs/gallery/sunfall/blink.jpg) stuns visible foes within 3.5 units of departure for 0.5 seconds and teleports up to 4.75 units. Any stun triggers one free Nova at departure, independent of the skill cooldown. Blink has its own [sound](three/assets/Audio/blink.wav). The [Archer's Haste](docs/gallery/sunfall/haste.jpg) adds 20% movement and attack speed for one second after Dash ends. Quickshot fires every 375 ms during Haste.

Moonbolt now fires every 500 ms and Quickshot every 450 ms. Holding F for ten seconds at a fixed 60 Hz fires 20 bolts and 23 arrows, down from 34 and 38. Projectile speeds remain 22 and 29 units per second respectively. Nova, Volley and the Warrior are unchanged.

The [Warrior](docs/concepts/warrior/README.md) now has 4.1-unit Cleave reach and Shield Charge on the existing dash controls in all modes. Charge deals one base damage per enemy and staggers for 0.5 seconds. Aegis and the attack interval are unchanged.

Every timed mode now adds five seconds per death. [Trial](three/game/trial.js) returns the hero to the closest open gate or start with full health and a two-second ward. The HUD announces the landing and penalty, and pause and results show the total. The [weekly service](server/map.go) accounts for respawn events in scoring and travel checks. Deploy the API first for ranked runs with deaths. Go vet, race tests and PostgreSQL integration passed, including a 215-second run scored as 220 seconds after a respawn.

Random and seeded runs use mixed [enemy groups](three/game/encounters.js). A lone spawn gets two allies and each spawn in a busier room gets one. Seed 42 now starts with 80 enemies, up from 32. A sighting or a hit alerts the group. [Guardians](three/game/guardians.js) can anticipate a straight run and commit to the marked target. Health bars stack when enemies cross, foreground props fade around the hero and respawn tips identify the last hit. Generated bests use `court4`, leaving earlier times intact. First Light and weekly play retain their classic enemies and records.

All 110 Node tests and 18 audio checks passed. The [combat comparison](docs/testing.md#combat-balance) covers 180 automated runs, 40 Warrior openings and 200 Mage openings. In muted Brave on seed 42, blinking away from the Lion triggered a free Nova and left Q ready. The Archer moved at 6.6 units per second and fired every 375 ms during Haste. A separate run confirmed respawn, pause, resume and retry. A human playtest with touch and gamepad is still outstanding.

## Three.js cleanup

The [Unity archive](https://github.com/rineharc/dungeon-crawler-codex-ultra/tree/codex/unity-archive) holds the full project as of PR #8, commit `b0c028f`. It includes the original mesh and motion exporter, the one-room comparison and the previous rendering benchmarks.

The browser and scheduled job now import [one map generator](three/game/dungeon.js). Existing weekly payloads remain compatible. The [Go service](server/) still owns guest identities, attempts and scores.

## Verification

- The browser content files matched their checksums from before the cleanup. GPU checks covered First Light, seed 42, all three heroes, a random run and the Light touch layout.
- The Node suite includes the generator CLI and independent route checks for 1,000 seeds. Go race tests and publication against disposable PostgreSQL passed. The worker produced the expected seed-42 hash using the deployment file layout.
- [Testing notes](docs/testing.md) include the frame pacing results. Full container startup and physical phone and gamepad checks remain outstanding.
