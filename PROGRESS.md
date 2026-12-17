# Starfall · 2026-12-17

Read [README.md](README.md) and [the verification record](docs/testing.md). The original brief is Unity-RPG-Codex-Prompt.md. The Unity project is at the repository root. All four milestones have implementations. Use silent automation for this user. Pass `-noaudio` to Unity and `-mute` to ordinary Starfall players. QA never plays audio.

## Three.js client

The playable browser client lives in [three/game](three/game). Start with [the browser guide](three/README.md) or open `Builds/Starfall/index.html` offline. The original Unity project and the separate comparison under `Builds/Three/` remain available. New browser gameplay work can use the portable mesh and pose library without opening Unity. Keep the shared catalog and the Go API compatible.

The automated suite covers deterministic courses, solutions with all heroes, item behavior, attack timing, movement across all 15 rigs, and the weekly client. Silent GPU browser checks exercised First Light, the three hero skills, retry, the Light profile and a scripted seed 42 win. A separate integration check used a disposable database and the existing Go service. Physical controllers and phones still need hardware playtesting.

## Guardian combat

Choose **Enter seed → 42** and head west around the central wall. The Sunfang Lion is the first of [ten guardians with distinct attacks](docs/concepts/expansion/README.md#guardian-attacks). They track the last place they saw you, commit to marked attacks and leave openings as they recover. The [combat gallery](docs/gallery/sunfall/guardian-combat.jpg) shows the floor markings, health bars and status warnings. The silent preview in `Builds/Combat/Guardian-Combat.mp4` shows the fights and how to respond.

In offline generated runs, every fourth landed hero hit adds one damage. Mage and Archer aim assist engages within 10 units. Manual aim retains full range. These runs use a fresh local best key and leave prior records intact. First Light, weekly practice and ranked runs keep their existing combat rules.

The [combat tests](docs/testing.md#guardian-combat-checks) cover all ten abilities at 30 and 60 Hz. The packaged Linux game is in `Builds/Linux/` and `Builds/Starfall-Linux-x86_64.tar.gz`.

The [movement tests](docs/testing.md#guardian-movement-checks) reproduce the Lion sliding on slow frames. All guardians now animate from distance traveled across the whole frame. The local preview in `Builds/Combat/Guardian-Movement.mp4` compares the old and new Lion strides and shows all ten pursuits.

## Hero textures and model collection

The [three playable heroes](docs/gallery/sunfall/hero-textures.png) now use new Smart Mesh P2 bodies from the original standing references. The Mage uses the supplied web model. The Warrior and Archer use new Tripo exports. All 12 original clips and their gameplay timings are unchanged. Detailed graphics supports 8K base color on desktop. Light and mobile use up to 2K. See [the art guide](docs/art.md#hero-models-and-animation) and [verification record](docs/testing.md#hero-texture-checks).

Tripo Studio generated all [44 expansion models](docs/concepts/expansion/README.md) from individual PNGs. The [10 enemies](docs/gallery/sunfall/expansion-enemies.png), [10 interactive props](docs/gallery/sunfall/expansion-interactives.png) and [24 scenery models](docs/gallery/sunfall/expansion-scenery.png) are available in the offline viewer at `Builds/Expansion/index.html`. The Assassin, Colossus and Dryad have three in-place clips each. All 44 now appear in the playable dungeon. The other seven enemies use new skinned rigs animated in code. See the [Unity captures](docs/gallery/sunfall/court-guardians.jpg) and [interaction guide](docs/concepts/expansion/README.md#interactive-objects). Seed 42 covers the collection. Offline generated runs have separate local bests. Weekly races keep their original combat timing, marker layout and split IDs.

The [expansion checks](docs/testing.md#court-expansion-checks) passed alongside the three hero loadouts, 18 simulated races, keyboard Play Mode run and rendered Linux QA player. The silent 20-second preview is `Builds/Expansion/Court-Guardians.mp4`.

Local outputs include the animated Blender, FBX and GLB models in `Builds/Heroes-Refit/Starfall-Heroes.zip`, the gameplay preview in `Builds/Heroes-Refit/Starfall-Heroes.mp4` and the Linux release in `Builds/Starfall-Linux-x86_64.tar.gz`. The standing references and prompts are in `Builds/Concepts/Starfall-Hero-References.zip`. The earlier texture-only comparison remains in `Builds/Heroes8K/Review/index.html`.

## Sunfall portal and shrines

First Light now has a [blessing lotus](docs/gallery/sunfall/blessing-play.png), [compass seal](docs/gallery/sunfall/seal-play.png) and [exit portal](docs/gallery/sunfall/portal-play.png). Generated courses also have a [healing fountain](docs/gallery/sunfall/healing-play.png). The existing trial markers, interaction distances and gameplay effects are unchanged.

Each of the [four references](docs/concepts/relics/README.md) went to Tripo Studio for one Smart Mesh P2 job and an FBX export using the Warden settings. [CourtRelic.cs](Assets/Race/Art/CourtRelic.cs) animates the crystal, compass and retraction. The water and portal use shaders timed by the stage clock. The standalone models preserve the mesh pivots. The effects run in Unity.

The [relic tests](docs/testing.md#sunfall-relic-checks) passed in the editor and Linux QA player. Unity verified 24 rooms, 18 race simulations and First Light completion with retry. The Linux QA player matched all three tutorial objects and ten objects on seed 42, including checks of fountain use at full and partial health.

Local outputs include the eight-second preview in `Builds/Relics/Relics.mp4`, standalone FBX, GLB and Blender archives in `Builds/Relics/`, Tripo source files and task records under `Builds/Relics/Tripo/`, and the Linux release in `Builds/Starfall-Linux-x86_64.tar.gz`.

## Playable Sunfall guardians

To find [both guardians](docs/gallery/sunfall/guardians.png), start **First Light** with any hero. After the countdown, walk south to the center of the room, then east into the [shortcut](docs/gallery/sunfall/shortcut.png). Generated courses use the same models. Enemy behavior, damage, collision and [attack warnings](docs/gallery/sunfall/warnings.png) keep their original timing and values.

Tripo Studio built both models from the approved references. The [Sentinel](docs/concepts/sentinel/README.md) has a 67-bone rig and three Tripo clips for idle, walking and attacking. The warning follows its left gauntlet. The [Warden](docs/concepts/warden/README.md) has five rigid parts. [Warden.cs](Assets/Race/Art/Warden.cs) controls the hover, wing motion, counter-rotating rings and ruby, charge and recoil. The only Tripo jobs for the Warden were mesh generation and FBX export.

Unity passed the 24-room audit, 18 race simulations, [guardian checks](docs/testing.md#sunfall-guardian-checks-on-2026-12-15) and a First Light Play Mode run with retry. Linux QA verified the overlapping warnings, five retries, hero switching, gamepad and touch. The muted release passed a fresh-profile check of Archer selection, movement, combat in the shortcut, pause and return to the title screen.

Local builds include the eight-second close-up at `Builds/Guardians/Guardians.mp4` and the Linux archive at `Builds/Starfall-Linux-x86_64.tar.gz`. The standalone FBX, GLB and Blender files are in `Builds/Sentinel/Tripo/` and `Builds/Warden/Tripo/`. The Sentinel exports include the full in-place clips. The Warden exports preserve the pivots for Unity.

## Playable Sunfall Archer

Select **First Light → Archer** for the [new model](docs/gallery/sunfall/archer-detail.png). Hold **F** for [Quickshot](docs/gallery/sunfall/quickshot.png) and press **Q** for [Volley](docs/gallery/sunfall/volley.png). The [Archer resource](Assets/Resources/Sunfall/Archer.asset) is used in every mode. Movement, projectile hit detection, damage and cooldowns are unchanged.

Tripo Studio generated the [model, Unity rig and four tracks](docs/concepts/archer/README.md). Both attacks use the opening gesture of the custom motion. Volley carries the pose through a wider sweep. The bowstring follows the hand, and the quiver sits over the [travelling cloak](docs/gallery/sunfall/archer-back.png). The shot effect starts at the bow and joins the simulated projectile path within 0.12 seconds.

Unity passed the 24-room audit, 18 race simulations, all three hero rig checks and a First Light Play Mode run with retry. The Linux QA player verified equipment, animation, Quickshot placement, hero switching, retries, gamepad and touch. The muted release passed fresh-profile Archer selection, movement, combat, pause, resume and return to title.

The Linux archive is `Builds/Starfall-Linux-x86_64.tar.gz`. Local builds include an eight-second [First Light capture](docs/testing.md#sunfall-archer-gameplay-checks) in `Builds/Archer/Archer.mp4`. The animated FBX, GLB and Blender files in `Builds/Archer/Tripo/` contain the body and four full in-place clips. Unity adds equipment, cloth and gameplay pose adjustments.

## Playable Eclipse Mage

Select **First Light → Mage** to try the [new model](docs/gallery/sunfall/mage-detail.png). Hold **C** with WASD to walk, release **C** to run, and use **F** for Moonbolt or **Q** for Nova. The [Mage resource](Assets/Resources/Sunfall/Mage.asset) is shared by all modes. Movement, damage, collision, score keys and ability timing are unchanged.

Tripo Studio generated the [four views, model, Unity rig and motions](docs/concepts/mage/README.md). The Mage carries the existing crescent staff and [constellation mantle](docs/gallery/sunfall/court-detail.png). The staff rests on the floor at idle. Moonbolt uses the forward thrust of the spell clip, while Nova raises the staff through a longer sweep. Both casts can play over a walk or run.

The editor passed the 24-room audit, 18 race simulations, Warrior regression checks and [Mage checks](Assets/Editor/MageRigChecks.cs). Rendered Linux QA verified the 67-bone skin, idle staff, materials, five restarts, hero switching, gamepad and touch. The [gallery](docs/gallery/sunfall/trio.png) shows the runtime heroes together.

The muted Linux release passed a fresh-profile check of First Light, Mage selection, movement, pause and return to title. The updated archive is `Builds/Starfall-Linux-x86_64.tar.gz`. Local builds also include an eight-second silent [QA capture](docs/testing.md#eclipse-mage-gameplay-checks) at `Builds/Mage/Mage.mp4` and standalone animated FBX, GLB and Blender files in `Builds/Mage/Tripo/`. Those exports carry the body and full in-place clips. Unity adds the equipment and blends the poses at runtime.

## Warrior stance and desktop fullscreen

On `codex/warrior-tripo`, the playable Warrior now stands with feet apart and the left boot forward. A stationary Cleave shifts his weight, lifts and plants the lead foot, then returns to idle. Walking and running retain their Tripo footfalls. The motion study and original clips are unchanged. The silent local preview at `Builds/Warrior/Warrior-Stance.mp4` shows three attacks at game speed followed by a half-speed side view.

Desktop builds open in native borderless fullscreen. Use **F11** or **Settings → Fullscreen** to switch modes. The saved choice overrides old windowed defaults. Explicit Unity screen flags take priority for QA and custom launches.

The updated Linux build and archive passed Unity checks, 18 race simulations, a 33.694-second First Light Play Mode run with retry, and rendered player QA. The measured stance was 0.565 units wide with a 0.352 stagger. The step advanced 0.352 with a 0.136 lift and no measurable support-foot drift. Silent Linux release checks on a virtual 1920×1080 display verified a fresh profile, an old windowed profile, the Settings button, F11, and a windowed relaunch.

## Playable Cinder Vigil Warrior

Branch `codex/warrior-tripo` now uses the Tripo Warrior in First Light, random and seeded runs, and weekly play. The [runtime asset](Assets/Resources/Sunfall/Warrior.asset) references the same Humanoid and four clips as the [motion study](docs/concepts/warrior/README.md). The original study remains available at `ccc0341`, including the local reference toggle. Selection artwork, combat values, player collision, timing and server rules are unchanged.

Launch `./Builds/Linux/Starfall.x86_64 -mute`, choose **First Light → Warrior** and try the practice room. Hold **C** with WASD to walk and release **C** to run. Partial gamepad or touch movement works too. Use **Space** to dash, **F** for Cleave and **Q** for Aegis. The [new lineup](docs/gallery/sunfall/trio.png) and [gameplay view](docs/gallery/sunfall/ward.png) are from the Linux QA player.

[Warrior.cs](Assets/Race/Art/Warrior.cs) scales the model to 2.666 game units. Distance traveled drives the gaits. Locomotion stays active under a shortened Tripo slash timed to the 0.48-second Cleave window. Dash, shield and hit reactions use local pose adjustments. The longer idle side step stays in the study. The player’s compass remains centered during idle. In-game color compensation is confined to the body renderer.

Unity passed the shared clip bindings, four-direction movement, simultaneous action, pause and reference tests. The 24-room audit, three loadouts and 18 race simulations passed. Keyboard Play Mode verified the walk modifier, finished the Warrior route in 33.686 seconds, then retried. Rendered Linux QA checked grip stability, a backward dash, both footfalls, Cleave, Aegis, hit recovery, hero switching, gamepad and touch. The smaller of the two measured foot lifts was 0.30 during walking and 0.49 during running.

The packaged Linux player passed a silent check of Warrior selection, First Light movement and combat, pause and return to title. The updated archive is `Builds/Starfall-Linux-x86_64.tar.gz`. The original 11-second silent First Light capture at `Builds/Warrior/Warrior-Gameplay.mp4` predates the stance change.

## Cinder Vigil Warrior motion study

[PR #3](https://github.com/rineharc/dungeon-crawler-codex-ultra/pull/3) merged the playable heroes at `add072c`. Branch `codex/warrior-tripo` contains a [separate Warrior study](docs/concepts/warrior/README.md). The new body uses the approved Cinder Vigil design, four Tripo views, a cleaned 67-bone Humanoid rig and URP materials. The [Unity study](Assets/Characters/CinderVigil/WarriorStudy.unity) now defaults to Tripo’s idle, walk, run and slash. All four retarget jobs succeeded on the original rig. Their [original motion FBXs](tools/warrior/source/) and [Unity-ready tracks](Assets/Characters/CinderVigil/Tripo/) are saved. No further Tripo jobs are needed to rebuild this preview.

The [bake script](tools/warrior/bake.py) centers each clip on the cleaned skeleton. The walk and run retain lateral movement and hip bounce. Run repeats its first key at the end to complete the stride. The study samples the imported transform tracks at 30 Hz. The equipped version adjusts the arm paths, grip and shield clearance. **G** toggles these changes and hides or restores the props. **T** switches to the [locally animated reference](Assets/Race/Art/WarriorMotion.cs) from `847da76`, including its dash, Cleave, Aegis and hit reaction. The local stride clock stays active when playing the Tripo version so comparison also works while paused.

Build with `bash tools/unity.sh warrior` and run `./Builds/Warrior/Linux/Warrior.x86_64 -noaudio`. **1** loops walk, **2** run, **3** idle, **4** slash or Cleave. **0** restarts the selected sequence. Space pauses, Right Arrow advances 1⁄30 second, Left Shift slows playback and Escape exits. Local artifacts under the ignored `Builds/Warrior/` include `Tripo-Comparison.mp4`, `Warrior-Tripo.mp4`, the original player, source archive and videos in `Local-847da76/` and Tripo source files in `Tripo/`.

Unity passed the 24-room checks, three hero loadouts, 18 seeded runs and [rig checks](Assets/Editor/WarriorRigChecks.cs). The rig checks exercised the original local sequence and sampled all four Tripo clips. The imported gait loops returned to the starting pose without moving the actor root. Both builds ran silently. The new standalone preview passed keyboard checks for the four loops, source and equipment toggles, pause, single-step, slow playback, reset and exit. Both new videos decoded completely with no audio streams.

## Playable Sunfall heroes

[PR #2](https://github.com/rineharc/dungeon-crawler-codex-ultra/pull/2) merged the guardians at `ddf53a9`. Branch `codex/sunfall-heroes` starts at that merge. [First Light and all other modes](docs/gallery/sunfall/heroes.png) offer a choice of [three heroes](docs/gallery/sunfall/trio.png) before loading. The Cinder Vigil Warrior and Sunfall Archer join the Eclipse Mage. Each has a distinct attack, animation and six-second skill cooldown. The new sounds are synthesized by [compose.py](tools/audio/compose.py).

Hold F or left mouse to attack. Press Q or LT for [Nova](docs/gallery/sunfall/nova.png), [Aegis](docs/gallery/sunfall/ward.png) or [Volley](docs/gallery/sunfall/volley.png). On touch, use the named skill button. Retry keeps the current hero. Choose **Change hero and restart** from pause to switch heroes on the same course. Local times are separate by hero and preserve Mage records. Weekly standings remain shared and the API and schema are unchanged.

Unity passed the combat tests, 18 seeded runs, keyboard Play Mode with the Warrior, rendered hero checks, gamepad and touch. The generator, Go, PostgreSQL and 17 WAV checks also passed. See [verification](docs/testing.md) for coverage.

The [Archer's ranked finish](docs/gallery/sunfall/weekly.png) on seed 42 took 157,800 ms in the temporary local competition. The API and PostgreSQL have stopped. The Linux build and archive in `Builds/` now include all three heroes. Run `./Builds/Linux/Starfall.x86_64` from the repository root. The muted release test used keyboard and mouse to choose the Warrior and change to the Archer.

## Sunfall guardians

[PR #1](https://github.com/rineharc/dungeon-crawler-codex-ultra/pull/1) merged the Sunfall mage into `main` at `93b88a4`. Branch `codex/sunfall-enemies` starts at that merge. The [Sentinel and Warden](docs/gallery/sunfall/guardians.png) replace both original enemy models across the tutorial and generated courses. They share bronze and garnet details with distinct silhouettes, charge animations and [floor warnings](docs/gallery/sunfall/warnings.png). Damage, targeting, collision, cooldowns, sound and the course layouts are unchanged.

To see both quickly, choose First Light, pick a hero and skip the intro. After the countdown, walk south to the center of the first room and head east through the open passage.

Unity, Play Mode, both enemy rigs, the simultaneous warnings, five restarts, input checks and 1,000 generator seeds passed. See [verification](docs/testing.md) for details. The Linux player and archive in `Builds/` include the guardian update. Silent release testing used a temporary profile.

## Sunfall mage art pass

Branch `codex/character-art-directions` introduced [Sunfall with the Eclipse mage](docs/gallery/sunfall/sun-gate.png). Her skinned constellation mantle, crescent, moonstone and casting animation use the existing simulation. The Sun Gate, arcade, props, paving, lighting, title and HUD follow the [revised concept](docs/concepts/sunfall/README.md). See [art sources](docs/art.md), [close view](docs/gallery/sunfall/court-detail.png) and [test notes](docs/testing.md).

Unity verified 24 room prefabs, three textures, three shaders, the 38.5-second tutorial simulation and six seeded completions. The keyboard Play Mode run reached the portal in 33.637 seconds and retried. Linux QA verified one animated mage on entry and after five restarts, virtual gamepad and multitouch controls. Light averaged 31.94 FPS over 90 frames at 1280 × 720 on llvmpipe. The portable generator, Go and silent WAV checks passed. No server, trial rules or audio changes.

The refreshed Linux release is in `Builds/Linux/Starfall.x86_64` and `Builds/Starfall-Linux-x86_64.tar.gz`. The muted 1600 × 900 launch from this checkout reached First Light and opened the route map for seed 42.

## Original release verification

- Unity 6000.7.0f1, Linux Mono. `bash tools/unity.sh check` passed the 24-prefab audit, 38.5 s tutorial simulation, locked dashes, death and reset, three CLI hashes and six generated races. `bash tools/unity.sh play` passed a keyboard-driven Play Mode run in 33.620 s including upgrade, switch, exit and retry.
- `bash tools/check.sh` with .NET 10.0.301, Go 1.26.4, PostgreSQL 17.6, the self-contained generator and NumPy passed. 1,000 seeds solved both orders with zero failures, retries, fallbacks or duplicate layouts. 24 damaged fixtures rejected. Audio files passed signal and loop checks.
- Linux release and QA builds passed. Keyboard seed entry and disconnected weekly status verified in the final package. Native weekly seed 42 reached the portal at 157,800 ms, confirmed a duplicate submission and personal rank. The temporary API and PostgreSQL were stopped. The leaderboard remains provisional. Silent QA passed virtual gamepad and multitouch input, five restarts and rendered captures. See [gallery](docs/gallery).
- Linux software rendering reached 32.37 FPS on the Light profile at 1280 × 720. Human pacing, hardware performance, physical controllers, phones, signing and non-Linux builds remain unverified. Podman failed to create its user namespace. Native integration tests passed and the Compose definition validated.

## Next

Compare all three heroes on a hardware GPU with Detailed graphics. Play the same seed to evaluate melee risk, ranged damage and cooldown timing. Physical controllers, phone performance and listening tests remain open. Keep new work on feature branches.

Run `bash deployment/local.sh` on a host with a working Docker Compose engine and repeat the weekly test with a disposable database. Install the remaining platform modules, run the [platform checklist](docs/testing.md) and tune mobile performance from device measurements. No external deployment or publishing was performed.
