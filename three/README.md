# The Sunken Court in Three.js

## Full game

The browser game starts at `Builds/Starfall/index.html`. Extract the portable ZIP first, or build from a checkout with Node.js 22+, npm and ImageMagick 7 with WebP support. The runtime uses WebGL 2 and browser audio. No Unity installation is needed to build, play or edit the JavaScript game.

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

[main.js](game/main.js) coordinates input, menus, audio and timing. [dungeon.js](game/dungeon.js) reads the original room catalog and implements deterministic map generation. [trial.js](game/trial.js), [guardians.js](game/guardians.js) and [encounters.js](game/encounters.js) own the simulation. [stage.js](game/stage.js) assembles rooms and actors, and [actor.js](game/actor.js) blends baked skeleton motion by distance, casting and attack state. The comparison and full game share shader and skinning code under [src](src).

The portable [library](library/) contains compressed geometry, joint samples, palette maps and a manifest. Texture and audio inputs stay in the original project. Rebuild the library after changing source geometry, rigs, animations or baked room layouts. On Linux, use Python 3, a licensed Unity 6000.7.0f1 editor and a temporary location with several GiB free. The exporter uses a disposable copy of the project and prints its location. Set `UNITY_EDITOR` if the executable is outside the default Hub location.

```sh
bash three/export/game.sh
npm run build --prefix three
npm test --prefix three
```

## Original comparison and duel

Open `Builds/Three/index.html` in a current WebGL 2 browser. The single 40 MiB file includes the renderer, models, textures, fonts, animation samples and Unity captures. You can copy it to another computer and play offline. It uses no server or Unity installation.

![Unity and Three.js at the same camera angle](../docs/gallery/sunfall/three-comparison.jpg)

## Try the comparison

- **Compare** starts at Face-off. Drag the divider, tap either engine label for a full view, or press the arrow keys to switch cameras. When the divider has focus, its arrow keys move the split. Tall windows stack Unity above Three.js.
- **Explore** lets you drag to orbit and use the scroll wheel, pinch or + and − to zoom. Watch replay shows the Mage dodging the pounce and firing four Moonbolts. Drag the timeline to inspect a frame from any angle.
- **Play duel** starts a fresh fight. Move with WASD or the arrow keys. Click to aim and fire, or hold F for automatic targeting. Use Q for Nova, Space to dash, Esc to pause and R to restart. On touchscreens, drag in the court to move and tap the action buttons.

## What the comparison measures

The Unity side uses six 1920 × 1080 stills captured in the Linux QA player with the HUD hidden. The Three.js side renders the same room and actors in WebGL 2. Both use [the same camera definitions and capture times](views.json). The browser freezes the simulation in Compare and resumes animation in the replay or duel. The images allow a visual check. They cannot establish relative frame rates or loading times for the full game.

The scene uses the Arcade from seed 42, room index 21, with the exits closed for one encounter. The export includes its mesh, stonework, vegetation, props, rigged Mage and Sunfang Lion. The original rigs and procedural motions are sampled into joint matrices. Three.js skins the meshes, drives stride from distance traveled, casts shadows, and draws the effects. The duel implements a subset of the Unity combat rules in JavaScript. Other rooms, sound, progression and online play are outside this demo.

The browser uses a recompressed 8K Mage color texture on larger displays with sufficient texture support, with a 2K fallback for small screens and constrained devices. The Lion uses 2K maps. Prop maps use up to 1K. The Unity stills are WebP. Differences in material response, shadows, glow, animation blending and compression are visible, especially in close-ups.

## Rebuild the comparison from the repository root

Generated builds and the asset cache stay out of Git. The first export on Linux needs Unity 6000.7.0f1 with Linux player support, Node.js and npm, Python 3, ImageMagick 7 with WebP, and a display for the QA player. Set `UNITY_EDITOR` if your editor lives outside the default Unity Hub directory.

```sh
npm ci --prefix three
npm test --prefix three
bash three/export/linux.sh
```

For headless capture, run the last command under `xvfb-run -a -s '-screen 0 1920x1080x24'`. The exporter creates a fresh temporary copy of the game, enables mesh readback there, and adds an editor exporter and a QA capture mode. It prints the temporary directory and leaves the copies, logs and raw frames available for inspection. You can remove that temporary directory after a successful build.

The resulting pack is cached in `three/.cache/pack.json`. After editing browser code, run `npm run build:comparison --prefix three` to regenerate the standalone file. Changes to the source models or camera definitions require another export. The tests check collision against the Unity catalog, movement, line of sight, ability timing, the Lion's attacks, and the replay outcome.

## Benchmark the room

On Linux, use the export project printed by `three/export/linux.sh` above. The benchmark needs Gamescope with its headless backend, Xwayland, a hardware graphics driver, Node.js 22 or newer and a Chromium-based browser. The Unity QA player must include the current comparison script. Set the two executable paths for your installation.

```sh
export UNITY_PLAYER=/path/to/export/Builds/QA/Starfall.x86_64
export CHROMIUM=/usr/bin/brave
bash three/bench/linux.sh
```

The script prints a new output directory with an offline `index.html`, per-run frame times in JSON, log files and warmup screenshots. Use `node three/bench/report.mjs <directory> <output.html>` to rebuild the report. The project uses Gamescope to keep both renderers on private displays, separate from the regular desktop. Both clients check the actual image dimensions.

- The first two batches use 1920 × 1080 and 2560 × 1440. Five runs per renderer at each resolution alternate their order. Each run skips 10 loops and records 32 loops of 84 frames. Counting starts after asset loading. The camera is fixed at Court. Each rendered frame advances the deterministic duel by three 1/72 second simulation steps.
- The Unity player disables the game's usual frame cap for these batches. Chromium disables browser frame limiting and GPU synchronization to display refresh. The WebGL renderer bypasses the viewer's adaptive pixel budget and waits for the GPU queue to finish through a final one-pixel readback inside the last interval. The timings measure player-loop and browser callback throughput. A display can present fewer frames.
- A separate 1440p batch uses a 60 Hz virtual display, Unity's 60 FPS limit and the browser's normal animation clock. Two trials per renderer each use two warmup loops and eight measured loops. Use `--paced-only` for just this check.
- The numbers describe these implementations. Both hide the HUD and use one visible room, 8K Mage color, 2K Lion maps and 2048-pixel shadows. Unity retains the rest of the dungeon's stage logic, FXAA, screen-space ambient occlusion and post-processing. The browser has a single-room simulation and its own shaders, effects and antialiasing. The test excludes loading, audio, menus, network play and input latency.
