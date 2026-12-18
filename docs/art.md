# Starfall art and sound

![The Mage facing the Sunfang Lion on seed 42 in Three.js](gallery/sunfall/three-game.jpg)

The [Sunfall painting](concepts/sunfall/README.md) brings together the Eclipse Mage, Cinder Vigil Warrior and Sunfall Archer. The hero picker crops three portraits from [the lineup](concepts/sunfall/lineup.png). The title uses a separate [solo painting](../three/assets/Sunfall/Meridian.png). During play, Three.js draws each hero as an animated 3D model.

## Working with art

- [Source art](../three/assets/) holds textures, model files, audio and fonts. [Reference paintings and prompts](concepts/) record the designs used to generate the models.
- The [library manifest](../three/library/library.json) pairs materials with source images and describes the meshes and poses in the [compressed asset library](../three/library/). The browser reads those bundles. Replacing a source FBX alone leaves the in-game geometry and motion unchanged.
- [The build](../three/game/build.mjs) prepares textures, audio and geometry for offline loading. After changing a texture, keep its UV layout, update its manifest path if necessary, and run `npm run build --prefix three` from the repository root. See the [browser guide](../three/README.md) for setup.
- [The loader](../three/game/content.js) prepares the models and materials used by the selected course. [The stage](../three/game/stage.js) compiles shaders and draws the opening frame before the countdown. This keeps the first enemy encounter smooth.

The [Unity archive](https://github.com/rineharc/dungeon-crawler-codex-ultra/tree/codex/unity-archive) preserves the original motion studies, importers and first export of the mesh and pose library. The current build runs entirely from the checked-in game data and art.

## Hero models and animation

The [Mage](concepts/mage/README.md), [Warrior](concepts/warrior/README.md) and [Archer](concepts/archer/README.md) each started with one full-length standing reference and a 25,000-quad target in Tripo Smart Mesh P2. The Mage came from a Tripo Studio web export. The Warrior and Archer used their original front PNGs with Extreme texture quality. Each body has an 8192 × 8192 base color map. The previous normal and metallic maps used different UV layouts.

All three bodies keep their original 67-bone skeletons. Each set of four Tripo source tracks supplied motion for six in-game clips covering idle, walking, running, attacking, skill use and dashing. The samples include equipment and cloth. [Actor playback](../three/game/actor.js) advances strides from distance traveled, blends the attack into the current movement and uses the simulation timers for skills and dashes. [Hero effects](../three/game/heroFx.js) draw attacks and impacts, including the Mage’s Nova, the Warrior’s Cleave arc and Aegis crown, and the Archer’s Volley fan.

Change **Settings → Graphics** to compare the two profiles. Touch devices start on Light. The renderer also uses Light if the GPU cannot support an 8192-pixel texture. The values below are maximum pixel dimensions along one edge.

| Material | Detailed | Light |
| --- | ---: | ---: |
| Hero base color | 8192 | 2048 |
| Enemies and the four original relics | 2048 | 1024 |
| Expansion objects and scenery | 1024 | 512 |

Enemy and prop source maps pack metallic in red and smoothness in alpha. The build converts these channels to roughness in green and metallic in blue for Three.js. Light also reduces the shadow map from 2048 to 1024 pixels per edge and disables shadows on textured scenery.

## Guardians and combat

The [Sentinel](concepts/sentinel/README.md) uses Tripo’s idle, walk and boxing tracks. The [Warden](concepts/warden/README.md) has five rigid parts. The original procedural motion of its vanes, rings and ruby is stored as sampled transforms. Each instance animates independently.

[The expansion](concepts/expansion/README.md) adds ten enemies, ten interactive objects and 24 scenery pieces. The [numbered source folders](../three/assets/Expansion/) follow that order. The Assassin, Colossus and Dryad use motion from three Tripo clips each. The other seven use samples of poses from custom rigs. Seed **42** includes the full collection.

[Guardian movement](../three/game/guardians.js) tracks the distance each enemy walked across all simulation steps between frames. A pounce, blink or dive uses its own motion. [The animation tests](../three/test/graphics.test.js) check changes in the skinned vertices, including the Lion’s paws, and continuity of hovering motions.

[Attack effects](../three/game/abilities.js) and [their shader](../three/game/abilityShader.js) share timing and positions with the simulation. The hourglass holds enemy poses and stops attack warnings while the run clock continues. See the [attack guide](concepts/expansion/README.md#guardian-attacks) for the individual patterns.

## Court and materials

[The room catalog](../shared/catalog.json) defines floor plans, rotations, ports and marker positions. The stage places the corresponding room meshes, closes unused openings and adds gates, [relics](concepts/relics/README.md) and other props. The seal has a rotating dial. The portal’s open ring frames a blue spiral drawn by the stage shader.

[The court materials](../three/game/scene.js) combine limestone grain, painted details, shadowing and a cutaway near the player. The [texture prompts](concepts/sunfall/textures.md) document the title, travertine and distant ravine. The game includes [Fira Sans and Liberation Serif with their licenses](../three/assets/Fonts/).

## Music and effects

[compose.py](../tools/audio/compose.py) synthesizes the score *Airs above the Viaduct* and seventeen event sounds. [Blink](../three/assets/Audio/blink.wav) rises through three octaves into a glassy D and A. If it stuns an enemy, the chime plays over Nova's lower tones. The score is a continuous 32-bar loop in D Dorian, 4/4 at 120 BPM. Plucked strings establish the route rhythm, a reed carries two contrasting phrases, and percussion drops away before the return. Notes and stereo reflections wrap across the loop seam.

Run from the repository root with Python 3.10+ and NumPy. The first command verifies the shipped files in memory. The second regenerates them after editing the score.

```sh
python3 tools/audio/compose.py --check
python3 tools/audio/compose.py
```

The generator writes 16-bit PCM at 32 kHz under [three/assets/Audio](../three/assets/Audio). The music is 64 seconds in stereo. Each event has a mono clip named after the event, plus `click.wav` for menu feedback. Verification checks the format, duration, synthesized signal, peak and RMS levels, loop boundary and silence at the ends of one-shot sounds. A tolerance of one PCM step allows for floating-point rounding. The source loop measured −18.1 LUFS integrated and −6.0 dB true peak with FFmpeg's EBU R128 meter. [The audio mixer](../three/game/sound.js) starts after the first input and decodes each sound once. Check balance and loop continuity after changing the mix.
