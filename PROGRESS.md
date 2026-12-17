# Starfall · 2026-12-17

The [Three.js game](three/README.md) is the active client. [Play locally](http://127.0.0.1:4173/) after starting the server or open `Builds/Starfall/index.html` offline. For future work use [three/game](three/game/), [three/assets](three/assets/), [three/library](three/library/) and the [shared catalog](shared/catalog.json). Keep browser automation muted.

## Three.js cleanup

The [Unity archive](https://github.com/rineharc/dungeon-crawler-codex-ultra/tree/codex/unity-archive) holds the full project as of PR #8, commit `b0c028f`. It includes the original mesh and motion exporter, the one-room comparison and the previous rendering benchmarks.

The browser and scheduled job now import [one map generator](three/game/dungeon.js). Existing weekly payloads and local best keys remain compatible. The [Go service](server/) still owns guest identities, attempts and scores.

## Verification

- The browser content files matched their checksums from before the cleanup. GPU checks covered First Light, seed 42, all three heroes, a random run and the Light touch layout.
- The Node suite includes the generator CLI and independent route checks for 1,000 seeds. Go race tests and publication against disposable PostgreSQL passed. The worker produced the expected seed-42 hash using the deployment file layout.
- [Testing notes](docs/testing.md) include the frame pacing results. Full container startup and physical phone and gamepad checks remain outstanding.
