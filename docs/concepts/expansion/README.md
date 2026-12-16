# Starfall model collection

The collection includes 44 distinct Smart Mesh P2 models from Tripo Studio. Each used a single full-resolution PNG. Built-in imagegen created the artwork. No Tripo image generation, multiview generation or image upscaling was used. The PNGs range from 1,254 to 1,942 pixels on their longest edge.

The 10 enemies used a 25,000-quad target. The 34 objects used a 20,000-quad target. Each model has a 2K PBR texture set with base color, metallic, roughness and normal data. Treat target counts as generation settings. See the local inventory for the actual triangle counts.

## In the game

Choose **Enter seed**, enter **42** and go around the central wall and take the west passage from the quay. The first fight is beside the chest. This seed contains the full collection. First Light keeps its original two enemies and the introductory blessing and seal. The generated weekly modes use the new models with the established weekly health and timing rules.

![Ten guardians in the Unity player, plus the first chamber on seed 42](../../gallery/sunfall/court-guardians.jpg)

## Enemies

![The ten Tripo enemies](../../gallery/sunfall/expansion-enemies.png)

[Original enemy artwork and prompts](../enemies/PROMPTS.md) · [Reference gallery](../enemies/index.html)

| Enemy | Tripo motions |
| --- | --- |
| Eclipse Assassin | Idle, run, slash |
| Marble Colossus | Idle, walk, box_01 |
| Verdant Dryad | Idle, walk, cast_a_spell |

These three enemies have 67-bone rigs. The prepared files use the individual Tripo tracks baked in place at 30 fps to correct a scale problem in the combined FBXs. The animation checks compared sampled joint positions and mesh bounds across formats. Some poses can still show the Assassin’s sash crossing her leg or hand and the Dryad’s roots overlapping. The seven other source models have custom skeletons in Unity. Their motion is generated in C# on the Warden’s animation clock.

| Guardian | Motion |
| --- | --- |
| Sunfang Lion | Diagonal trot, tail wave, crouch and pounce |
| Celestial Serpent | Moving coils, spreading hood and forward strike |
| Gilded Scarab | Alternating groups of three legs, antennae and snapping mandibles |
| Fallen Valkyrie | Wing beats, trailing cloth and diving reach |
| Tidecaller | Hover, fin and robe motion, two-handed casting |
| Prism Guardian | Six orbiting shards that pull in and open on release |
| Chronos, Keeper of the Sun | Planted steps, turning halo and a six-arm attack |

The two combat roles still use the existing melee circle and ranged lane. Offline encounters vary the wind-up by enemy. Chronos has five health and takes the last melee position on the main route. The seals remain the exit requirement.

## Interactive objects

![Ten interactive prop models](../../gallery/sunfall/expansion-interactives.png)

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

![Twenty-four scenery models](../../gallery/sunfall/expansion-scenery.png)

[Columns, braziers and statues](ARCHITECTURE.md) · [Arches, urns, planters, trees, crystals and caps](SCENERY.md)

All 24 variations were generated separately. Local cleanup removed overlapping or degenerate faces on the tall column, the ruined chariot and the aquamarine spire.

[CourtScenery.cs](../../../Assets/Race/Art/CourtScenery.cs) pairs pieces on the side parapets according to the room design. Trees and monumental arches stand on outer north ledges with no room behind them. Cameras can still see the floor, port braziers and seal gates. Light mode disables shadows on the new scenery.

## Local files

Open `Builds/Expansion/index.html` in a WebGL 2 browser. Select a model, drag to rotate and scroll to zoom. Choose **Reference** to compare the original PNG. Use the arrow keys to browse or Escape to return to the grid.

- `Builds/Starfall-44-Models.zip` contains the prepared FBX, GLB and Blender files, inventory and per-model reports.
- `Builds/Concepts/Starfall-Expansion-References.zip` contains the prompts, individual PNGs and checksums.
- `Builds/Expansion/Tripo/` preserves original downloads and Studio task IDs.
- `Builds/Expansion/Models/` contains the corrected files at a normalized working scale.
- `Builds/Expansion/Court-Guardians.mp4` shows all ten enemies in the QA player, in pairs at the Sun Gate.

The build folders are local and excluded from Git. Unity loads the checked-in [runtime models and textures](../../../Assets/Resources/Sunfall/Expansion). The standalone viewer displays the source models. The seven code-driven animations run in the game.
