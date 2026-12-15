# Starfall art and sound

All models and sounds are original. The project includes the source and the finished audio files. Playing or building the game needs no modeling software, synthesizer, network access or asset downloads.

## Modeling and animation

[Carving.cs](../Assets/Race/Art/Carving.cs) builds closed, flat-shaded meshes from elliptical sections, tapered rods and ridged diamonds. [Characters.cs](../Assets/Race/Art/Characters.cs) and [Relics.cs](../Assets/Race/Art/Relics.cs) hold the actual shapes and colors. Edit the dimensions there and enter Play mode to rebuild them. Local +Y is up and +Z is forward. The origin sits on the ground.

| Model | Visual cue | Triangles | Parts |
|---|---|---:|---:|
| Mage | Teal hood, paired cyan eyes, split veil | 1,022 | 7 |
| Pursuer | Horns, large fists, swept orange brow | 788 | 7 |
| Ranged warden | Single sun eye, rotating dial, raised wings | 444 | 5 |
| Pillar | Brass star and carved panels | 416 | 1 |
| Brazier | Three flame facets | 184 | 1 |
| Fern | Eleven alternating leaves | 128 | 1 |
| Crystal | Three turquoise points | 114 | 1 |
| Rubble | Broken lintel with new growth | 104 | 1 |

[Art.cs](../Assets/Race/Art/Art.cs) maps colors to the centers of texels in two point-filtered 64 × 64 textures. One supplies base color, the other emission. When adding scenery, call `Art.Paint(hex, glow)` for the UV of each face before reading `Art.Palette` to commit the new colors. Reuse colors across rooms. The sheets hold 4,096 color and glow pairs.

[ArtRig.cs](../Assets/Race/Art/ArtRig.cs) reuses meshes across instances. Each character has separate rigid parts with pivots at the joints. The chest carries the head, mantle and arms. The walking boots move independently below it. The ranged warden levitates, rotates its dial and lifts its pinions before release. `Stage` calls `Art.Animate` with simulation time, movement, casting and damage values. All transforms are visual. The gameplay grid owns collision.

## Music and effects

[compose.py](../tools/audio/compose.py) synthesizes the score *Airs above the Viaduct* and eleven event sounds. The score is a continuous 32-bar loop in D Dorian, 4/4 at 120 BPM. Plucked strings establish the route rhythm, a reed carries two contrasting phrases, and percussion drops away before the return. Notes and stereo reflections wrap across the loop seam.

Run from the repository root with Python 3.10+ and NumPy. The first command verifies the shipped files in memory. The second regenerates them after editing the score.

```sh
python3 tools/audio/compose.py --check
python3 tools/audio/compose.py
```

The generator writes 16-bit PCM at 32 kHz under [Assets/Resources/Audio](../Assets/Resources/Audio). The music is 64 seconds in stereo. Each event has a mono clip named after the event, plus `click.wav` for menu feedback. Verification checks the format, duration, synthesized signal, peak and RMS levels, loop boundary and silence at the ends of one-shot sounds. A tolerance of one PCM step allows for floating-point rounding. The source loop measured −18.1 LUFS integrated and −6.0 dB true peak with FFmpeg's EBU R128 meter. Check volume balance and loop continuity again after changing Unity import compression or device settings.
