# The Sunken Court in Three.js

## Full game

The browser game starts at `Builds/Starfall/index.html`. Extract the portable ZIP first, or build from a checkout with Node.js 22+, npm and ImageMagick 7 with WebP support. The runtime uses WebGL 2 and browser audio.

```sh
npm ci --prefix three
npm test --prefix three
npm run build --prefix three
npm start --prefix three
```

Open [Starfall](http://127.0.0.1:4173/) or open the generated HTML directly for offline play. [Controls and hero abilities](../README.md#controls) are shared across modes. Use the wheel or + and − to zoom, and 0 to reset. Choose **Settings → Graphics → Light** for smaller textures, lower render resolution and reduced shadows. Detailed uses up to 8K hero color maps. Touch devices start on Light.

- After editing gameplay, UI or shaders run `npm run build:client --prefix three` and refresh. The initial build and changes to content require the full build. It caches converted textures under `three/.cache/game/`.
- Distribute the entire `Builds/Starfall/` directory. To package it, run `cd Builds && python3 -m zipfile -c Starfall-browser.zip Starfall`. The browser loads geometry, texture sets and sound from local scripts as needed. A run retains shared assets for retries and drops unused resources when switching courses.
- For weekly play, [start the existing service](../README.md#host-a-weekly-competition) and use the local game server. `npm start --prefix three -- --port 4174` changes the listening port. The development server binds to loopback and proxies the weekly endpoints to `STARFALL_API`, defaulting to `http://127.0.0.1:8080`. For deployment, host the game and `/v1/` on the same HTTPS origin. The browser verifies the weekly hash before play. Pausing or leaving a ranked run converts it to practice.

## Development

- [main.js](game/main.js) coordinates the run, controls, HUD, audio and timing. [trial.js](game/trial.js), [guardians.js](game/guardians.js) and [encounters.js](game/encounters.js) own the simulation.
- [dungeon.js](game/dungeon.js) generates and validates the layout for both the browser and the [weekly command](../generator/generate.mjs). Both use the [same catalog](../shared/catalog.json). See [the room guide](../docs/rooms.md) before changing it.
- [stage.js](game/stage.js) assembles rooms and characters. [scene.js](game/scene.js) builds meshes, materials and skeletons. [actor.js](game/actor.js) blends poses using distance traveled and combat timers.
- [assets](assets/) holds the source artwork, model files, textures, audio, fonts and licenses. [library](library/) contains the renderable geometry, joint samples, palette maps and manifest. The browser loads these bundles directly. Editing an FBX alone does not update the corresponding bundle.
- [content.js](game/content.js) uploads the selected course's textures while it loads. Keep new models and shader variants in this preparation step, then check [frame pacing](../docs/testing.md#threejs-frame-pacing-on-2026-12-17) when entering new rooms.
