# Starfall · 2026-12-15

Read [README.md](README.md) and [the verification record](docs/testing.md). The original brief is Unity-RPG-Codex-Prompt.md. The Unity project is at the repository root. All four milestones have implementations. Use silent automation for this user. Pass `-noaudio` to Unity and `-mute` to ordinary Starfall players. QA never plays audio.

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
