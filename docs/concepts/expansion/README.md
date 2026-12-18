# Starfall model collection

The collection includes 44 distinct Smart Mesh P2 models from Tripo Studio. Each used a single full-resolution PNG. Built-in imagegen created the artwork. No Tripo image generation, multiview generation or image upscaling was used. The PNGs range from 1,254 to 1,942 pixels on their longest edge.

The 10 enemies used a 25,000-quad target. The 34 objects used a 20,000-quad target. Each model has a 2K PBR texture set with base color, metallic, roughness and normal data. These counts describe the generation targets. The [library manifest](../../../three/library/library.json) records the index count of each finished mesh. Divide this count by three for triangles.

## In the game

Choose **Enter seed → 42**. Go around the central wall and take the west passage from the quay. The first fight pits you against a Lion, a Serpent and a Sentinel beside the chest. This seed contains the full collection. First Light keeps its original two enemies and the introductory blessing and seal. Weekly modes retain the original spawns, health and timing.

![The Serpent’s venom blocks the Mage’s retreat during the Lion’s pounce](../../gallery/sunfall/guardian-pack.jpg)

## Enemies

[Archived model sheet](https://github.com/rineharc/dungeon-crawler-codex-ultra/blob/codex/unity-archive/docs/gallery/sunfall/expansion-enemies.png)

[Original enemy artwork and prompts](../enemies/PROMPTS.md) · [Reference gallery](../enemies/index.html)

| Enemy | Tripo motions |
| --- | --- |
| Eclipse Assassin | Idle, run, slash |
| Marble Colossus | Idle, walk, box_01 |
| Verdant Dryad | Idle, walk, cast_a_spell |

These three enemies have 67-bone rigs. The prepared files use the individual Tripo tracks baked in place at 30 fps to correct a scale problem in the combined FBXs. The animation checks compared sampled joint positions and mesh bounds across formats. Some poses can still show the Assassin’s sash crossing her leg or hand and the Dryad’s roots overlapping. The other seven models have custom skeletons. The [browser actor](../../../three/game/actor.js) plays samples of their hand-authored procedural motion and advances the stride by distance traveled.

| Guardian | Motion |
| --- | --- |
| Sunfang Lion | Diagonal trot, tail wave, crouch and pounce |
| Celestial Serpent | Moving coils, spreading hood and forward strike |
| Gilded Scarab | Alternating groups of three legs, antennae and snapping mandibles |
| Fallen Valkyrie | Wing beats, trailing cloth and diving reach |
| Tidecaller | Hover, fin and robe motion, two-handed casting |
| Prism Guardian | Six orbiting shards that pull in and open on release |
| Chronos, Keeper of the Sun | Planted steps, turning halo and a six-arm attack |

## Guardian attacks

In **Random run** and **Enter seed**, each lone spawn gets two allies. Rooms with multiple spawns get one ally per spawn. Every group mixes melee and ranged threats. When one member sees you or takes a hit, the group moves toward that spot. Allies stagger their opening attacks and need a clear line of sight. A Serpent, Dryad or Tidecaller supporting a lone melee guardian can open from up to 16 units away. The extra enemies never include a Prism Guardian or Chronos.

Guardians pursue your last visible position for up to two seconds. Ranged guardians circle or back away when you close in. Several guardians aim ahead of you as they begin an attack. The warning locks in that prediction. Change direction when the mark appears or put a pillar between you and the caster. Watch the bar above each foe for the attack name and timing. Defeating a guardian cancels its active ability. The hourglass freezes attacks in progress.

| Guardian | Attack | How to respond |
| --- | --- | --- |
| Sunfang Lion | Pounce down a marked lane | Sidestep, then strike during its recovery. |
| Eclipse Assassin | Ambush on your path, or behind you if you stop | Leave the purple circle. Wait for her to reappear before attacking. |
| Marble Colossus | Expanding shockwave | Dash through the moving ring or block with Aegis. |
| Celestial Serpent | Venom pool that lasts almost three seconds | Step out and stay clear. It can hit more than once. |
| Gilded Scarab | One brood of up to two hatchlings | Catch the brood in Nova or Cleave. Each hatchling has one health. |
| Fallen Valkyrie | Skyfall on the marked spot | Move out of the circle as she rises. Attack after she lands. |
| Verdant Dryad | Roots that briefly hold you in place | Leave the circle or dash to break free. |
| Tidecaller | Tidal wave down a broad lane | Step sideways out of the lane or dash through the moving crest. |
| Prism Guardian | Sweeping beam and a shield that reflects projectiles | Avoid the beam. Use Nova or Cleave, or wait for **Reflect** to disappear before firing. |
| Chronos, Keeper of the Sun | Time rift that slows you before a solar flare | Dash out of the golden clock before it erupts. |

Chronos has ten health and takes the last melee position on the main route. You can still reach the exit by activating the seals and running past him.

## Interactive objects

[Archived model sheet](https://github.com/rineharc/dungeon-crawler-codex-ultra/blob/codex/unity-archive/docs/gallery/sunfall/expansion-interactives.png)

[Original references and prompts](INTERACTIVE.md)

The local models level the pressure plate and fit the mechanical dial to a shallow floor tile. The sheet shows those two corrected meshes. In offline generated runs, the ten objects occupy separate rooms and each works once. The placement check requires a clear three-by-three area of floor away from the course markers. They leave paths passable.

| Object | How it works |
| --- | --- |
| Treasure chest | Use to restore up to two missing hearts. |
| Ancient sarcophagus | Use for four seconds of protection. |
| Celestial pressure plate | Step on it to refresh dash and skill. |
| Mechanical floor trap | Leave the spinning red dial within 0.85 seconds or take a hit. |
| Rotating solar obelisk | Turn it to deal two damage to nearby foes in sight. |
| Destructible barricade | Dash through to break it and refresh dash. |
| Golden hourglass | Stop foes and their projectiles for four seconds. The race clock continues. |
| Corrupted portal | Cleanse the violet vortex to remove enemies in its chamber and nearby hostile shots. |
| Merchant shrine | Trade a ready dash for an immediate skill refresh. |
| Restoration statue | Restore all missing hearts. |

At full health, the chest and statue stay available for the return trip.

## Scenery

[Archived model sheet](https://github.com/rineharc/dungeon-crawler-codex-ultra/blob/codex/unity-archive/docs/gallery/sunfall/expansion-scenery.png)

[Columns, braziers and statues](ARCHITECTURE.md) · [Arches, urns, planters, trees, crystals and caps](SCENERY.md)

All 24 variations were generated separately. Local cleanup removed overlapping or degenerate faces on the tall column, the ruined chariot and the aquamarine spire.

The [room meshes](../../../three/library/) include pairs of pieces on the side parapets and larger features such as trees and monumental arches on outer ledges. The [stage](../../../three/game/stage.js) rotates each room to match the course and closes unused doorways. Light mode disables shadows on the textured scenery.

## Model files

The [source folders](../../../three/assets/Expansion/) contain the prepared FBXs and material maps. Folder numbers 01–10 cover guardians, 11–20 cover interactive objects, and 21–44 cover scenery. Browser builds read the packed geometry and poses from [the asset library](../../../three/library/) and use these source textures for both graphics profiles.

The original generation records, downloads, standalone model viewer and Blender files were local build artifacts. The [archived inventory notes](https://github.com/rineharc/dungeon-crawler-codex-ultra/blob/codex/unity-archive/docs/concepts/expansion/README.md#local-files) list their original locations.
