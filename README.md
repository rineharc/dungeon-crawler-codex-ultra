# Starfall · The Sunken Court

A single-player dungeon time trial. Choose a Mage, Warrior or Archer, learn the ruins, race a seed offline or take on the same weekly course as other players.

![Mage dodging the Sunfang Lion in the Three.js game on seed 42](docs/gallery/sunfall/three-game.jpg)

## Play in Three.js

Open `Builds/Starfall/index.html` in a current WebGL 2 browser. Keep the folder together, including `game.js` and `content/`. For the portable archive, extract `Starfall-browser.zip` before opening the page. First Light, random runs and seeded runs work offline.

To build from a checkout, use Node.js 22 or newer, npm and ImageMagick 7 with WebP support. Run these commands from the repository root.

```sh
npm ci --prefix three
npm run build --prefix three
npm start --prefix three
```

Open [the local game](http://127.0.0.1:4173/). The server is optional for offline play. The [Three.js guide](three/README.md) covers development, asset updates and hosting. Browser preferences, guest identity and times are stored locally for each origin. Opening a file and visiting the server use separate storage. Unity saves stay with the native game.

Choose **First Light**, then [pick your hero](docs/gallery/sunfall/heroes.png). Move, attack and dash in the untimed practice room, or skip it with Enter or gamepad X. After the countdown go north. Pick a blessing at the violet lotus. Walk around the east wall of the junction to find the Sun seal. Activate it, then follow the pulse south through the guarded shortcut or retrace the gallery. Run through the unlocked gate to the portal.

**Random run** creates a new multi-room course. **Enter seed** takes a signed 32-bit integer. The map shows both Twin seals. Light them in either order. A longer side path can supply a heal.

**Enter seed → 42** to see [all ten new guardians](docs/gallery/sunfall/court-guardians.jpg), the ten usable objects and all 24 new scenery models. From the landing, go around the central wall and take the west passage to find the [Sunfang Lion and treasure chest](docs/gallery/sunfall/lion-pounce.png). Chronos guards the exit on this seed.

## Unity reference

1. Add the repository root as a project in Unity Hub. Open it in **6000.7.0f1** with the Linux, macOS or Windows module for your host. This was the sole editor on the build machine. The project pins URP 17.7.0, Input System 6.7.0, uGUI 2.7.0 and Test Framework 1.9.0.
2. Open [Starfall.unity](Assets/Scenes/Starfall.unity) and press **Play**. Scene references, input actions, materials, the 24 room prefabs and audio are included. No setup command, server, Go or .NET installation is needed for offline play.

For the local Linux build, run `./Builds/Linux/Starfall.x86_64` from this workspace. Append `-mute` for a silent session. Builds are local artifacts and excluded from Git. On another machine, see [building and testing](docs/testing.md).

The desktop game starts in borderless fullscreen at your display’s resolution. Press **F11** or choose **Settings → Fullscreen** to switch between fullscreen and a window. The game remembers your choice.

## Compare Unity and Three.js

Open the local `Builds/Three/index.html` in a WebGL 2 browser to compare six Unity captures with the same room rendered live in Three.js. Orbit the Mage and Sunfang Lion, scrub a replay or play the duel. See the [preview and build instructions](three/README.md) to recreate the standalone file.

## Choose a hero

**Settings → Graphics → Detailed** enables up to 8K base color on desktop. Light and mobile use up to 2K. The [hero texture guide](docs/art.md#hero-models-and-animation) includes close-ups of all three playable characters.

Every course starts with a choice. Click or tap a portrait, or use the arrows or stick and confirm with Enter or gamepad A. The picker remembers your last hero. Each hero has six health, the same movement speed and dash, and a skill that recharges in six seconds.

| Hero | Attack | Skill | Prism blessing |
| --- | --- | --- | --- |
| [Mage](docs/concepts/mage/README.md) | Moonbolt fires a magic bolt | [Nova](docs/gallery/sunfall/nova.png) damages nearby foes and clears hostile shots within sight | Bolts pierce enemies |
| Warrior | [Cleave](docs/gallery/sunfall/cleave.png) sweeps a 160° arc and clears incoming shots | [Aegis](docs/gallery/sunfall/ward.png) blocks all damage for 1.6 seconds | Cleave sweeps a full circle |
| [Archer](docs/concepts/archer/README.md) | [Quickshot](docs/gallery/sunfall/quickshot.png) fires fast arrows | [Volley](docs/gallery/sunfall/volley.png) spreads seven piercing arrows in a fan | Quickshot pierces enemies |

For any hero, choosing Windstep instead of Prism reduces dash recovery from 2.35 to 1.35 seconds. **Retry** keeps your hero and map and resets blessings and cooldowns. To try a different hero on the same map, choose **Change hero and restart** on pause or **Change hero** on results.

Local bests are separate by hero, exact map hash and rules version. Offline generated runs with the new encounters have their own best times. First Light has its own map and best, separate from generated seed 0. The weekly leaderboard is shared across heroes.

## Controls

| Action | Keyboard and mouse | Gamepad | Landscape touch |
| --- | --- | --- | --- |
| Move | WASD or arrows | Left stick or D-pad | Left pad |
| Walk | Hold C while moving | Tilt the left stick slightly | Drag a short distance on the left pad |
| Attack with aim assist | Hold F | Hold RT | Hold Attack |
| Aim and attack | Hold left mouse | Right stick | Assisted |
| Hero skill | Q | LT | Tap Nova, Aegis or Volley |
| Dash | Space, left Shift or right mouse | A / south | Dash |
| Interact | E | X / west | Use |
| Choose blessing | 1 or 2 | LB or RB | Tap the choice |
| Camera zoom in Three.js | Wheel or + and −, 0 resets | — | — |
| Map | Hold Tab or click Map | Hold Y / north | Toggle Map |
| Pause / back | Esc | Start or B / east | Pause or Back |
| Retry | R | Select | Retry on pause or results |
| Menus | Arrows, Enter, Esc or pointer | D-pad, A, B | Tap |

Use the on-screen keys for a name or seed without a keyboard. Settings cycle music and effects levels, including silent, switch graphics profiles and show touch controls. Gate and switch labels share a glyph and a name. The map and blessing choice leave the clock running.

### Shrines and the exit

In **First Light**, head north to the [violet lotus](docs/gallery/sunfall/blessing-play.png) and use it to choose a blessing. Find the [gold compass](docs/gallery/sunfall/seal-play.png) to light the Sun seal. Once the gate is open, reach the [blue portal](docs/gallery/sunfall/portal-play.png) to finish.

On generated courses, [healing fountains](docs/gallery/sunfall/healing.png) restore up to two missing hearts when you approach. A full-health hero can leave the fountain for later.

### Guardians of the shortcut

In **First Light**, wait for the countdown, walk south to the center of the starting room, then head east to meet [both guardians](docs/gallery/sunfall/guardians.png). The diamonds above them show remaining health. As a guardian winds up, watch the [red markings on the floor](docs/gallery/sunfall/warnings.png).

- The masked [**Sentinel**](docs/concepts/sentinel/README.md) raises one gauntlet. Move outside the ring before the bar fills.
- The winged [**Warden**](docs/concepts/warden/README.md) spreads its vanes and lights its ruby. Step sideways across the line of arrows to dodge the bolt.

### Encounters in generated runs

In **Random run** and **Enter seed**, the [ten guardians](docs/gallery/sunfall/guardian-combat.jpg) have distinct attacks. Watch the name and filling bar above each guardian, then move clear of the marked floor. Sidestep the Lion and attack as it recovers. Save a dash to break the Dryad’s roots. Stop shooting when the Prism Guardian shows **Reflect**. See [all ten counters](docs/concepts/expansion/README.md#guardian-attacks).

Every fourth hit you land deals one extra damage. The three diamonds below your skill show when the next hit will be critical. Mage and Archer aim assist locks on within 10 units. Manual shots can travel farther. These runs have separate best times. Weekly practice and ranked runs keep their original combat rules.

Watch for gold or violet rings around objects. Use **E**, gamepad **X** or **Use** nearby. The blue pressure plate activates underfoot. The red dial gives you a short warning to step away. Dash through the barricade for a free dash reset. See the [full list of effects](docs/concepts/expansion/README.md#interactive-objects).

## Host a weekly competition

For a local Docker Engine with Compose v2, Bash, curl and OpenSSL, run the following at the repository root.

```sh
bash deployment/local.sh
```

The script prepares the current week and verifies a download. Start the Three.js server with `npm start --prefix three` and choose **Weekly trial** at [the local game](http://127.0.0.1:4173/). It forwards weekly requests to `http://127.0.0.1:8080` by default. Set `STARFALL_API` to change the upstream service. **Practice** downloads the same map without starting an attempt. Edit your public name and choose **Start ranked** to compete. The game creates a local guest credential on the first identity action. Use separate user profiles or devices to compete as separate guests.

The clock starts when the countdown ends. Pausing or backgrounding a ranked attempt converts it to practice. The server must acknowledge a finish before it appears as accepted. Scores are **provisional** because the API checks objective order and timing but cannot independently reconstruct play.

For a hosted browser game, serve the built directory over HTTPS with the API under `/v1/` on the same origin. For a native Unity build, set the Starfall object's **Server** field in the game scene to your HTTPS base URL before building. Plain HTTP is accepted only for loopback. For example, `http://127.0.0.1:8080` on a phone refers to the phone. Weekly challenges start at Monday 00:00 UTC. Install the [sample cron schedule](deployment/weekly.cron) on your own host after setting the path. See the [online guide](docs/online.md) for native Go/PostgreSQL setup, migrations, API examples, rollover testing and timing checks.

## Develop and verify

```sh
npm test --prefix three      # browser game rules, animation and online client
bash tools/check.sh          # .NET 10, Go 1.26.4+, C compiler, Python 3 with NumPy
bash tools/unity.sh check    # catalog, prefabs, fixture parity, simulation tests
bash tools/unity.sh play     # Unity Play Mode with generated keyboard input
bash tools/unity.sh linux    # or windows, mac, android, ios
```

Close the editor before running Unity batch commands. Set `UNITY_EDITOR` to its full executable path if needed. Set `TEST_DATABASE_URL` to a disposable PostgreSQL database to include the full service tests. See the [verification record and platform checklist](docs/testing.md).

- [Build or modify a room](docs/rooms.md) using the [shared catalog](Assets/Resources/Catalog.json). Both offline Unity and the job CLI use [the same generator](Assets/Race/Core).
- [Art and sound](docs/art.md) explains procedural modeling, rig animation and audio regeneration. The included Fira Sans and Liberation Serif fonts retain their [font licenses](Assets/Resources/Fonts).
- [PROGRESS.md](PROGRESS.md) records the verified state and next work.

[Title](docs/gallery/sunfall/title.png) · [Mage close-up](docs/gallery/sunfall/mage-detail.png) · [Cloak and gate](docs/gallery/sunfall/court-detail.png) · [Archer close-up](docs/gallery/sunfall/archer-detail.png) · [Switch](docs/gallery/sunfall/switch.png) · [Map](docs/gallery/sunfall/route.png) · [Touch](docs/gallery/sunfall/touch.png) · [Earlier weekly run](docs/gallery/weekly.png)
