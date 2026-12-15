# Starfall art and sound

All models and sounds are original. The project includes the source and the finished audio files. Playing or building the game needs no modeling software, synthesizer, network access or asset downloads.

## Sunfall in Unity

The [Sun Gate screenshot](gallery/sunfall/sun-gate.png) uses the regular 48° orthographic camera. The [cape](gallery/sunfall/court-detail.png) and [front view](gallery/sunfall/mage-detail.png) use closer inspection cameras in the QA player with its HUD hidden. All three show the same animated model. The title uses a separate [solo painting](gallery/sunfall/title.png).

The [selected concept](concepts/sunfall/README.md) brings the Eclipse mage, Cinder Vigil warrior and Sunfall archer together. [HeroSelection.cs](../Assets/Race/HeroSelection.cs) samples three portraits from a local copy of the [original painting](concepts/sunfall/lineup.png) for the [selection screen](gallery/sunfall/heroes.png). The [front](gallery/sunfall/trio.png) and [back](gallery/sunfall/trio-back.png) studies use the actual Unity models. Only the QA camera stages them together. Each run spawns one playable hero.

### Hero models and animation

- The [Cinder Vigil motion study](concepts/warrior/README.md) uses the same Warrior prefab and Tripo clips as the playable character. Compare the four retargeted Tripo clips with the saved local motion using **T**. Press **G** in Tripo mode to check the original hand paths without gear. Its [scene](../Assets/Characters/CinderVigil/WarriorStudy.unity) builds separately from the game.
- [Eclipse.cs](../Assets/Race/Art/Eclipse.cs) defines the ten pieces of the mage, including the moonstone, crescent and boots. Local +Y is up and +Z is forward. The origin is on the floor.
- [EclipseCloth.cs](../Assets/Race/Art/EclipseCloth.cs) shapes the cowl, face, ivory gown, layered robe and constellation pattern. [Carving.cs](../Assets/Race/Art/Carving.cs) samples curved panels, assigns three bone weights from collar to hem, and stores texture coordinates in the rest pose. The embroidered stars deform with the mantle.
- [EclipseMotion.cs](../Assets/Race/Art/EclipseMotion.cs) handles breathing, casting, stride, fabric movement, the staff and hit response. [ArtRig.cs](../Assets/Race/Art/ArtRig.cs) shares the meshes across runs and drives animation from the simulation clock.
- [Warrior.cs](../Assets/Race/Art/Warrior.cs) loads the Cinder Vigil prefab and samples the Tripo idle, [walk](gallery/sunfall/warrior-walk.png), [run](gallery/sunfall/warrior-run.png) and [slash](gallery/sunfall/cleave.png) tracks on a 67-bone Humanoid. [WarriorMotion.cs](../Assets/Race/Art/WarriorMotion.cs) keeps the legs moving through attacks and positions the [equipment](../Assets/Race/Art/VigilEquipment.cs). The in-game body has a warmer tint for the court’s backlighting. A hit flash restores each renderer’s original material.
- [Archer.cs](../Assets/Race/Art/Archer.cs), [ArcherCloth.cs](../Assets/Race/Art/ArcherCloth.cs) and [ArcherDetails.cs](../Assets/Race/Art/ArcherDetails.cs) build the nine-part Archer. The olive mantle, quilted saffron tunic and high ponytail remain visible from above. Two-bone sleeves follow the draw and release.
- [HeroEffects.cs](../Assets/Race/HeroEffects.cs) reuses the meshes for the [Nova wave](gallery/sunfall/nova.png), [Aegis crown and Cleave arc](gallery/sunfall/ward.png) and [Volley fan](gallery/sunfall/volley.png). [Hero.cs](../Assets/Race/Hero.cs) supplies the ranges, attack intervals, skill durations and colors.

### Guardians

The [Sentinel](../Assets/Race/Art/Sentinel.cs) is a seven-part figure with a raised bronze mask, a swept garnet crest and a split mantle. Its fluted armor and sun emblems repeat the pattern on the gate. The [Warden](../Assets/Race/Art/Warden.cs) has five parts. A double-sided ruby spins inside a suspended astrolabe with folding enamel wings. The shared palette stores metal polish in the alpha channel of the emission texture so matte cloth and reflective trim can share a mesh.

[Characters.cs](../Assets/Race/Art/Characters.cs) drives the march, gauntlet strike, hover, vanes and spinning dial from the trial clock. The dial accelerates through the warning and keeps the extra rotation after release. Damage, movement, attack timing and targeting still come from the trial simulation.

The QA camera shows the two tutorial actors together at the gate from the [front](gallery/sunfall/guardians.png) and [back](gallery/sunfall/guardians-reverse.png). The [guarded passage](gallery/sunfall/shortcut.png) and [simultaneous warnings](gallery/sunfall/warnings.png) show the normal camera and HUD.

### Court and materials

[Chamber.cs](../Assets/Race/Chamber.cs) uses the walkable grid to place beveled limestone blocks, brass compass lines and vegetation. Each room has a textured [masonry mesh](../Assets/Race/Ashlar.cs), a separate mesh for the inlaid lines and leaves, and reusable [prop geometry](../Assets/Race/Art/Relics.cs). The [gate](../Assets/Race/Art/SunGate.cs) has a dial on both faces. The [arcades](../Assets/Race/Art/Gallery.cs) remain after the lock opens.

The [Sunfall resources](../Assets/Resources/Sunfall) include three shaders. Ashlar combines local stone grain with a coarser weathering pattern, shading close to walls and a cutaway around the player. Weave lights the folds and gold trim. Halo draws the light around the moonstone, braziers and pickups. [Art.cs](../Assets/Race/Art/Art.cs) supplies two point-filtered 64 × 64 textures for up to 4,096 color and emission pairs.

The [texture prompts](concepts/sunfall/textures.md) document the generated title painting, travertine and distant valley. These three PNGs and the hero painting ship locally. **Detailed** uses the full architecture, overhanging vines, antialiasing and color grading. **Light** keeps the heroes and gate, uses simpler decorative meshes, skips the smallest props and post-processing, and renders at 75% resolution.

## Music and effects

[compose.py](../tools/audio/compose.py) synthesizes the score *Airs above the Viaduct* and sixteen event sounds, including five new cues for Nova, Cleave, Aegis, Quickshot and Volley. The score is a continuous 32-bar loop in D Dorian, 4/4 at 120 BPM. Plucked strings establish the route rhythm, a reed carries two contrasting phrases, and percussion drops away before the return. Notes and stereo reflections wrap across the loop seam.

Run from the repository root with Python 3.10+ and NumPy. The first command verifies the shipped files in memory. The second regenerates them after editing the score.

```sh
python3 tools/audio/compose.py --check
python3 tools/audio/compose.py
```

The generator writes 16-bit PCM at 32 kHz under [Assets/Resources/Audio](../Assets/Resources/Audio). The music is 64 seconds in stereo. Each event has a mono clip named after the event, plus `click.wav` for menu feedback. Verification checks the format, duration, synthesized signal, peak and RMS levels, loop boundary and silence at the ends of one-shot sounds. A tolerance of one PCM step allows for floating-point rounding. The source loop measured −18.1 LUFS integrated and −6.0 dB true peak with FFmpeg's EBU R128 meter. Check volume balance and loop continuity again after changing Unity import compression or device settings.
