# Starfall art and sound

All models and sounds are original. The project includes the source and the finished audio files. Playing or building the game needs no modeling software, synthesizer, network access or asset downloads.

## Sunfall in Unity

The [Sun Gate screenshot](gallery/sunfall/sun-gate.png) uses the regular 48° orthographic camera. The [cape](gallery/sunfall/court-detail.png) and [front view](gallery/sunfall/mage-detail.png) use closer inspection cameras in the QA player with its HUD hidden. All three show the same animated model. The title uses a separate [solo painting](gallery/sunfall/title.png).

The [selected concept](concepts/sunfall/README.md) guides this pass. The Eclipse mage is the sole playable character. Her height, clothing and staff affect the rendering only. Movement, aiming, collision, cooldowns, room grids and trial rules are unchanged.

### Mage and animation

- [Eclipse.cs](../Assets/Race/Art/Eclipse.cs) defines the ten pieces of the mage, including the moonstone, crescent and boots. Local +Y is up and +Z is forward. The origin is on the floor.
- [EclipseCloth.cs](../Assets/Race/Art/EclipseCloth.cs) shapes the cowl, face, ivory gown, layered robe and constellation pattern. [Carving.cs](../Assets/Race/Art/Carving.cs) samples curved panels, assigns three bone weights from collar to hem, and stores texture coordinates in the rest pose. The embroidered stars deform with the mantle.
- [EclipseMotion.cs](../Assets/Race/Art/EclipseMotion.cs) handles breathing, casting, stride, fabric movement, the staff and hit response. [ArtRig.cs](../Assets/Race/Art/ArtRig.cs) shares the meshes across runs and drives animation from the simulation clock.

### Guardians

The [Sentinel](../Assets/Race/Art/Sentinel.cs) is a seven-part figure with a raised bronze mask, a swept garnet crest and a split mantle. Its fluted armor and sun emblems repeat the pattern on the gate. The [Warden](../Assets/Race/Art/Warden.cs) has five parts. A double-sided ruby spins inside a suspended astrolabe with folding enamel wings. The shared palette stores metal polish in the alpha channel of the emission texture so matte cloth and reflective trim can share a mesh.

[Characters.cs](../Assets/Race/Art/Characters.cs) drives the march, gauntlet strike, hover, vanes and spinning dial from the trial clock. The dial accelerates through the warning and keeps the extra rotation after release. Damage, movement, attack timing and targeting still come from the trial simulation.

The QA camera shows the two tutorial actors together at the gate from the [front](gallery/sunfall/guardians.png) and [back](gallery/sunfall/guardians-reverse.png). The [guarded passage](gallery/sunfall/shortcut.png) and [simultaneous warnings](gallery/sunfall/warnings.png) show the normal camera and HUD.

### Court and materials

[Chamber.cs](../Assets/Race/Chamber.cs) uses the walkable grid to place beveled limestone blocks, brass compass lines and vegetation. Each room has a textured [masonry mesh](../Assets/Race/Ashlar.cs), a separate mesh for the inlaid lines and leaves, and reusable [prop geometry](../Assets/Race/Art/Relics.cs). The [gate](../Assets/Race/Art/SunGate.cs) has a dial on both faces. The [arcades](../Assets/Race/Art/Gallery.cs) remain after the lock opens.

The [Sunfall resources](../Assets/Resources/Sunfall) include three shaders. Ashlar combines local stone grain with a coarser weathering pattern, shading close to walls and a cutaway around the mage. Weave lights the folds and gold trim. Halo draws the light around the moonstone, braziers and pickups. [Art.cs](../Assets/Race/Art/Art.cs) supplies two point-filtered 64 × 64 textures for up to 4,096 color and emission pairs.

The [texture prompts](concepts/sunfall/textures.md) document the generated title painting, travertine and distant valley. All three PNGs ship locally. **Detailed** uses the full architecture, overhanging vines, antialiasing and color grading. **Light** keeps the mage and gate, uses simpler decorative meshes, skips the smallest props and post-processing, and renders at 75% resolution.

## Music and effects

[compose.py](../tools/audio/compose.py) synthesizes the score *Airs above the Viaduct* and eleven event sounds. The score is a continuous 32-bar loop in D Dorian, 4/4 at 120 BPM. Plucked strings establish the route rhythm, a reed carries two contrasting phrases, and percussion drops away before the return. Notes and stereo reflections wrap across the loop seam.

Run from the repository root with Python 3.10+ and NumPy. The first command verifies the shipped files in memory. The second regenerates them after editing the score.

```sh
python3 tools/audio/compose.py --check
python3 tools/audio/compose.py
```

The generator writes 16-bit PCM at 32 kHz under [Assets/Resources/Audio](../Assets/Resources/Audio). The music is 64 seconds in stereo. Each event has a mono clip named after the event, plus `click.wav` for menu feedback. Verification checks the format, duration, synthesized signal, peak and RMS levels, loop boundary and silence at the ends of one-shot sounds. A tolerance of one PCM step allows for floating-point rounding. The source loop measured −18.1 LUFS integrated and −6.0 dB true peak with FFmpeg's EBU R128 meter. Check volume balance and loop continuity again after changing Unity import compression or device settings.
