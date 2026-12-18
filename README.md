# Starfall · The Sunken Court

A single-player dungeon time trial built with Three.js. Choose a Mage, Warrior or Archer, learn the ruins, race a seed offline or take on the same weekly course as other players.

![The Mage facing a Lion, Serpent and Sentinel on seed 42](docs/gallery/sunfall/guardian-pack.jpg)

## Play

Open `Builds/Starfall/index.html` in a current WebGL 2 browser. Keep the folder together, including `game.js` and `content/`. For the portable archive, extract `Starfall-browser.zip` before opening the page. First Light, random runs and seeded runs work offline.

To build from a checkout, use Node.js 22 or newer, npm and ImageMagick 7 with WebP support. Run these commands from the repository root.

```sh
npm ci --prefix three
npm run build --prefix three
npm start --prefix three
```

Open [the local game](http://127.0.0.1:4173/). The server is optional for offline play. The [Three.js guide](three/README.md) covers development, asset updates and hosting. Browser preferences, guest identity and times are stored locally for each origin. Opening a file and visiting the server use separate storage.

Choose **First Light**, then [pick your hero](docs/gallery/sunfall/heroes.jpg). Move, attack and dash in the untimed practice room, or skip it with Enter or gamepad X. After the countdown go north. Pick a blessing at the violet lotus. Walk around the east wall of the junction to find the Sun seal. Activate it, then follow the pulse south through the guarded shortcut or retrace the gallery. Run through the unlocked gate to the portal.

**Random run** creates a new multi-room course. **Enter seed** takes a signed 32-bit integer. The [map](docs/gallery/sunfall/map.jpg) shows both Twin seals. Light them in either order. A longer side path can supply a heal.

**Each death adds five seconds to your time.** You immediately return to the nearest open gate or the starting point, whichever is closer in a straight line. The Twin gate needs both seals. You return at full health with two seconds of protection. Seals, blessings, enemy damage, defeated enemies and spent items carry over. Pause or finish the run to see the total penalty. Retry starts a fresh run.

**Enter seed → 42** to see all ten new guardians, the ten usable objects and all 24 new scenery models. From the landing, go around the central wall and take the west passage. A [Sunfang Lion, Celestial Serpent and Sentinel](docs/gallery/sunfall/guardian-pack.jpg) guard the chest. Watch for venom behind you as the Lion lines up its pounce. Chronos guards the exit on this seed.

## Choose a hero

**Settings → Graphics → Detailed** enables up to 8K base color on desktop. Light and mobile use up to 2K. The [hero texture guide](docs/art.md#hero-models-and-animation) covers both quality tiers and the animation system.

Every course starts with a choice. Click or tap a portrait, or use the arrows or stick and confirm with Enter or gamepad A. The picker remembers your last hero. Each hero has six health, the same base movement speed and a skill that recharges in six seconds.

| Hero | Attack | Skill | Prism blessing |
| --- | --- | --- | --- |
| [Mage](docs/concepts/mage/README.md) | Moonbolt fires every 0.5 seconds | [Nova](docs/gallery/sunfall/nova.jpg) damages nearby foes and clears hostile shots within sight | Bolts pierce enemies |
| [Warrior](docs/concepts/warrior/README.md) | Cleave reaches 4.1 units in a 160° arc and clears incoming shots | [Aegis](docs/gallery/sunfall/aegis.jpg) blocks all damage for 1.6 seconds | Cleave sweeps a full circle |
| [Archer](docs/concepts/archer/README.md) | Quickshot fires an arrow every 0.45 seconds | Volley spreads seven piercing arrows in a fan | Quickshot pierces enemies |

Press **Space** to travel up to 4.75 units in your movement direction. If you stand still, you travel in the direction you face. Walls and locked gates block all three moves.

- **Mage** · [Blink](docs/gallery/sunfall/blink.jpg) stuns visible foes within 3.5 units for 0.5 seconds as you teleport away. Catch at least one foe to leave a free Nova behind. It works even while your regular Nova is recharging.
- **Warrior** · [Shield Charge](docs/gallery/sunfall/shield-charge.jpg) deals 1 damage to each enemy you cross and staggers them for 0.5 seconds. Follow up with Cleave while the blue **Staggered** meter drains.
- **Archer** · Dash grants [Haste](docs/gallery/sunfall/haste.jpg) when it ends. Move and fire Quickshot 20% faster for 1 second.

Windstep reduces the cooldown of all three moves from 2.35 to 1.35 seconds. **Retry** keeps your hero and map and resets blessings and cooldowns. To try a different hero on the same map, choose **Change hero and restart** on pause or **Change hero** on results.

Local bests are separate by hero, exact map hash and rules version. Offline generated runs with the new encounters have their own best times. First Light has its own map and best, separate from generated seed 0. The weekly leaderboard is shared across heroes.

## Controls

| Action | Keyboard and mouse | Gamepad | Landscape touch |
| --- | --- | --- | --- |
| Move | WASD or arrows | Left stick or D-pad | Left pad |
| Walk | Hold C while moving | Tilt the left stick slightly | Drag a short distance on the left pad |
| Attack with aim assist | Hold F | Hold RT | Hold Attack |
| Aim and attack | Hold left mouse | Right stick | Assisted |
| Hero skill | Q | LT | Tap Nova, Aegis or Volley |
| Blink / Shield Charge / Dash | Space, left Shift or right mouse | A / south | Blink / Charge / Dash |
| Interact | E | X / west | Use |
| Choose blessing | 1 or 2 | LB or RB | Tap the choice |
| Camera zoom | Wheel or + and −, 0 resets | — | — |
| Map | Hold Tab or click Map | Hold Y / north | Toggle Map |
| Pause / back | Esc | Start or B / east | Pause or Back |
| Retry | R | Select | Retry on pause or results |
| Menus | Arrows, Enter, Esc or pointer | D-pad, A, B | Tap |

Use the on-screen keys for a name or seed without a keyboard. Settings cycle music and effects levels, including silent, switch graphics profiles and show touch controls. Gate and switch labels share a glyph and a name. The map and blessing choice leave the clock running.

### Shrines and the exit

In **First Light**, head north to the violet lotus and use it to choose a blessing. Find the gold compass to light the Sun seal. Once the gate is open, reach the blue portal to finish.

On generated courses, healing fountains restore up to two missing hearts when you approach. A full-health hero can leave the fountain for later.

### Guardians of the shortcut

In **First Light**, wait for the countdown, walk south to the center of the starting room, then head east to meet both guardians. The diamonds above them show remaining health. As a guardian winds up, watch the red markings on the floor.

- The masked [**Sentinel**](docs/concepts/sentinel/README.md) raises one gauntlet. Move outside the ring before the bar fills.
- The winged [**Warden**](docs/concepts/warden/README.md) spreads its vanes and lights its ruby. Step sideways across the line of arrows to dodge the bolt.

### Encounters in generated runs

In **Random run** and **Enter seed**, guardians fight in mixed melee and ranged groups. Spotting you or taking a hit alerts their allies. A ranged ally can cover the doorway while a melee guardian closes in. Backing straight down the passage can put you in the next attack’s path.

When the warning appears, change direction. The Lion commits to its marked lane, so sidestep and strike as it recovers. Save a dash for the Colossus’s shockwave or to break the Dryad’s roots. Stop shooting when the Prism Guardian shows **Reflect**. When you respawn, a tip names the threat and suggests a counter. See [all ten counters](docs/concepts/expansion/README.md#guardian-attacks).

Every fourth hit you land deals one extra damage. The three diamonds below your skill show when the next hit will be critical. Mage and Archer aim assist locks on within 10 units. Manual shots can travel farther. The tougher courses track fresh local bests and leave earlier records in storage. First Light, weekly practice and ranked runs keep their classic enemy behavior.

Watch for gold or violet rings around objects. Use **E**, gamepad **X** or **Use** nearby. The blue pressure plate activates underfoot. The red dial gives you a short warning to step away. Dash through the barricade for a free dash reset. See the [full list of effects](docs/concepts/expansion/README.md#interactive-objects).

## Host a weekly competition

For a local Docker Engine with Compose v2, Bash, curl and OpenSSL, run the following at the repository root.

```sh
bash deployment/local.sh
```

The script prepares the current week and verifies a download. Start the Three.js server with `npm start --prefix three` and choose **Weekly trial** at [the local game](http://127.0.0.1:4173/). It forwards weekly requests to `http://127.0.0.1:8080` by default. Set `STARFALL_API` to change the upstream service. **Practice** downloads the same map without starting an attempt. Edit your public name and choose **Start ranked** to compete. The game stores a local guest credential on the first identity action. Use separate user profiles or devices to compete as separate guests.

The clock starts when the countdown ends. Pausing or backgrounding a ranked attempt converts it to practice. The server must acknowledge a finish before it appears as accepted. Scores are **provisional** because the API checks objective order and timing but cannot independently reconstruct play.

For a hosted browser game, serve the built directory over HTTPS with the API under `/v1/` on the same origin. Plain HTTP is accepted only for loopback. For example, `http://127.0.0.1:8080` on a phone refers to the phone. Weekly challenges start at Monday 00:00 UTC. Install the [sample cron schedule](deployment/weekly.cron) on your own host after setting the path. See the [online guide](docs/online.md) for native Go/PostgreSQL setup, migrations, API examples, rollover testing and timing checks.

## Develop and verify

```sh
npm test --prefix three
bash tools/check.sh
```

The first command runs the game and weekly generator tests. The full check also needs Go 1.26.4+, a C compiler and Python 3 with NumPy. Set `TEST_DATABASE_URL` to a disposable PostgreSQL database for integration tests. See [testing](docs/testing.md) for the browser checklist and performance results.

- [Build or modify a room](docs/rooms.md) using the [shared catalog](shared/catalog.json) and [generator](three/game/dungeon.js).
- [Art and sound](docs/art.md) covers source files, rig motion and audio regeneration. The fonts retain their [licenses](three/assets/Fonts).
- [Project status](PROGRESS.md) records what has been verified. The [Unity archive](https://github.com/rineharc/dungeon-crawler-codex-ultra/tree/codex/unity-archive) preserves the retired client and comparison tools at the merge of PR #8.

[Title](docs/gallery/sunfall/title.jpg) · [Hero selection](docs/gallery/sunfall/heroes.jpg) · [First Light](docs/gallery/sunfall/lesson.jpg) · [Touch](docs/gallery/sunfall/touch.jpg)
