# Starfall art and sound

All models and sounds are original. The project includes the source and the finished audio files. Playing or building the game needs no modeling software, synthesizer, network access or asset downloads.

## Sunfall in Unity

The [Sun Gate screenshot](gallery/sunfall/sun-gate.png) uses the regular 48° orthographic camera. The [cape](gallery/sunfall/court-detail.png) and [front view](gallery/sunfall/mage-detail.png) use closer inspection cameras in the QA player with its HUD hidden. All three show the same animated model. The title uses a separate [solo painting](gallery/sunfall/title.png).

The [selected concept](concepts/sunfall/README.md) brings the Eclipse mage, Cinder Vigil warrior and Sunfall archer together. [HeroSelection.cs](../Assets/Race/HeroSelection.cs) samples three portraits from a local copy of the [original painting](concepts/sunfall/lineup.png) for the [selection screen](gallery/sunfall/heroes.png). The [front](gallery/sunfall/trio.png) and [back](gallery/sunfall/trio-back.png) studies use the actual Unity models. Only the QA camera stages them together. Each run spawns one playable hero.

### Hero models and animation

The [Mage](gallery/sunfall/mage-portrait.png), [Warrior](gallery/sunfall/warrior-portrait.png) and [Archer](gallery/sunfall/archer-portrait.png) use new Tripo Smart Mesh P2 bodies. All three started with a single standing reference and a target of 25,000 quads. The Mage came from a Tripo Studio web export. The Warrior and Archer used their original front PNGs with Extreme texture quality. Each model has its own 8192 × 8192 base color texture. The previous normal and metallic maps followed different UV layouts and have been retired.

Each body uses the original 67-bone skeleton and four animation clips. The new weights keep the Mage’s skirt clear of her fingers, soften the Warrior’s underarm folds and keep the Archer’s belt with her hips. The gloves fit the existing hand positions. Unity adds equipment, cloth and effects during play.

| Graphics profile | Maximum base color size |
| --- | ---: |
| Detailed on a capable desktop | 8192 × 8192 |
| Detailed with a 4096 limit or 1 to under 2 GiB of graphics memory | 4096 × 4096 |
| Light, mobile or a desktop below those limits | 2048 × 2048 |

[Session.cs](../Assets/Race/Session.cs) adjusts the `HeroBodies` mipmap group when graphics quality changes. Camera distance determines which level is visible. Other materials keep their usual mip levels.

- The [Cinder Vigil motion study](concepts/warrior/README.md) uses the same Warrior prefab and Tripo clips as the playable character. Compare the four retargeted Tripo clips with the saved local motion using **T**. Press **G** in Tripo mode to check the original hand paths without gear. Its [scene](../Assets/Characters/CinderVigil/WarriorStudy.unity) builds separately from the game.
- The [Eclipse Mage](concepts/mage/README.md) uses a Tripo Humanoid and four retargeted tracks. [Mage.cs](../Assets/Race/Art/Mage.cs) loads the prefab, idle, walk, run and spell from [one resource](../Assets/Resources/Sunfall/Mage.asset). [EclipseMotion.cs](../Assets/Race/Art/EclipseMotion.cs) combines the spell with the current stride for Moonbolt and Nova.
- [Eclipse.cs](../Assets/Race/Art/Eclipse.cs) attaches the gilt crescent and moonstone to the Mage’s left hand. [EclipseCloth.cs](../Assets/Race/Art/EclipseCloth.cs) shapes the trailing mantle and its gold star chart. [Carving.cs](../Assets/Race/Art/Carving.cs) assigns three bone weights from collar to hem so the embroidery moves with the cloth.
- [TripoMotion.cs](../Assets/Race/Art/TripoMotion.cs) handles clip sampling, movement direction and limb placement for all three heroes. [ArtRig.cs](../Assets/Race/Art/ArtRig.cs) advances the pose from the simulation clock and restores materials after damage flashes.
- [Warrior.cs](../Assets/Race/Art/Warrior.cs) loads the Cinder Vigil prefab and samples the Tripo idle, [walk](gallery/sunfall/warrior-walk.png), [run](gallery/sunfall/warrior-run.png) and [slash](gallery/sunfall/cleave.png) tracks on a 67-bone Humanoid. [WarriorMotion.cs](../Assets/Race/Art/WarriorMotion.cs) keeps the legs moving through attacks and positions the [equipment](../Assets/Race/Art/VigilEquipment.cs). The in-game body has a warmer tint for the court’s backlighting. A hit flash restores each renderer’s original material.
- The [Sunfall Archer](concepts/archer/README.md) wears a saffron tunic and an olive mantle. [Archer.cs](../Assets/Race/Art/Archer.cs) layers a Tripo gesture over idle, walk and run. [Quickshot](gallery/sunfall/quickshot.png) is short, while [Volley](gallery/sunfall/volley.png) sweeps through a wider arc. [ArcherDetails.cs](../Assets/Race/Art/ArcherDetails.cs) attaches the bow to her hand, animates its string and mounts the quiver on her back. The [travelling cloak](../Assets/Race/Art/ArcherCloth.cs) follows the shoulders.
- [HeroEffects.cs](../Assets/Race/HeroEffects.cs) reuses the meshes for the [Nova wave](gallery/sunfall/nova.png), [Aegis crown and Cleave arc](gallery/sunfall/ward.png) and [Volley fan](gallery/sunfall/volley.png). [Hero.cs](../Assets/Race/Hero.cs) supplies the ranges, attack intervals, skill durations and colors.

### Expansion models

[The collection](concepts/expansion/README.md) includes [10 enemies](gallery/sunfall/expansion-enemies.png), [10 interactive props](gallery/sunfall/expansion-interactives.png) and [24 scenery pieces](gallery/sunfall/expansion-scenery.png). Tripo Studio generated each mesh separately using an original PNG from the built-in imagegen tool. The local viewer includes all nine in-place clips for the three rigged enemies. All 44 are now in Unity. [Expansion.cs](../Assets/Race/Art/Expansion.cs) loads shared materials and models. The Assassin, Colossus and Dryad use the in-place clips directly. Their contact frames are 60, 18 and 80 of the respective 30 fps actions. [BeastMotion.cs](../Assets/Race/Art/BeastMotion.cs) drives the Lion, Serpent and Scarab. [CelestialMotion.cs](../Assets/Race/Art/CelestialMotion.cs) drives the Valkyrie, Tidecaller, Prism Guardian and Chronos.

The [runtime assets](../Assets/Resources/Sunfall/Expansion) use the numbered model folders from the collection. The 2K sources pack metallic in red and smoothness in alpha. Desktop texture caps are 2K for enemies and 1K for objects. Android and iOS import at 1K and 512 respectively. [Rebuild instructions](../tools/expansion/README.md) cover the offline Blender and Unity steps.

### Guardian movement

[Trial](../Assets/Race/Trial.cs) records distance traveled on foot across every simulation step. [Stage](../Assets/Race/Stage.cs) reads the change since the previous rendered frame. This keeps the paws moving even when a slow frame ends on a step too small to change position. Teleports, dives and pounces have separate poses. The Lion folds its forelegs during takeoff and reaches forward before its hind paws land.

The three imported movement clips advance by the distance covered in a full loop. Procedural strides account for the size of each creature, including the small scarabs. The Serpent undulates, the Valkyrie beats her wings, the Tidecaller sweeps her fins and the Prism Guardian spins its shards. See the [movement checks](testing.md#guardian-movement-checks).

### Combat effects

The [guardian attacks](gallery/sunfall/guardian-combat.jpg) use the positions, shapes and timing from [Combat.cs](../Assets/Race/Combat.cs). [AbilityArt.cs](../Assets/Race/Art/AbilityArt.cs) reuses meshes for the floor warnings, moving attacks and their airborne details. The Ability shader draws the colored patterns and animated fills. The hourglass stops the enemy animation clock, including the warnings.

[CombatFeedback.cs](../Assets/Race/Art/CombatFeedback.cs) uses the Impact shader for the Mage’s shards, Warrior’s sparks and Archer’s leaves. A brief hold on the struck model leaves player input and the race clock running. The Defeat shader dissolves each fallen enemy as it recoils. Light graphics keeps the warnings and disables camera shake.

### Guardians

Both guardians use textured Tripo meshes from the approved [Sentinel](concepts/sentinel/front.png) and [Warden](concepts/warden/front.png) references. Their URP Lit materials use 2048 × 2048 base color, normal and metallic/smoothness maps. The meshes, materials and poses are shared across First Light and generated courses.

The [Sentinel](concepts/sentinel/README.md) has a bronze mask, a swept garnet crest and a split mantle. [Sentinel.cs](../Assets/Race/Art/Sentinel.cs) layers the Tripo attack over idle or walk. The warning flare follows the raised left gauntlet.

The [Warden](concepts/warden/README.md) is a floating astrolabe with five rigid parts. [Warden.cs](../Assets/Race/Art/Warden.cs) animates the wings, orbital rings, ruby and hovering frame in code. The rings accelerate through the warning and keep the extra rotation after release.

[Characters.cs](../Assets/Race/Art/Characters.cs) uses the trial clock for warning and recovery. Damage, movement, attack timing and targeting still come from the trial simulation.

The QA camera shows the two tutorial actors together at the gate from the [front](gallery/sunfall/guardians.png) and [back](gallery/sunfall/guardians-reverse.png). The [guarded passage](gallery/sunfall/shortcut.png) and [simultaneous warnings](gallery/sunfall/warnings.png) show the normal camera and HUD.

### Portal and shrines

The [four relics](concepts/relics/README.md) are textured Smart Mesh models. The seal has an independently rotating compass. The blessing has a floating amethyst. The fountain’s water follows the scalloped rim. The portal has an open center for the [animated star field](../Assets/Resources/Sunfall/PortalVeil.shader). [CourtRelic.cs](../Assets/Race/Art/CourtRelic.cs) animates all four from the stage clock.

### Court and materials

[Chamber.cs](../Assets/Race/Chamber.cs) uses the walkable grid to place beveled limestone blocks, brass compass lines and vegetation. Each room has a textured [masonry mesh](../Assets/Race/Ashlar.cs), a separate mesh for the inlaid lines and leaves, and reusable [prop geometry](../Assets/Race/Art/Relics.cs). The [gate](../Assets/Race/Art/SunGate.cs) has a dial on both faces. The [arcades](../Assets/Race/Art/Gallery.cs) remain after the lock opens.

The [Sunfall resources](../Assets/Resources/Sunfall) include eight shaders, three for combat and five for the court. Portal Veil draws the exit vortex and the counter-rotating violet corruption. Spring lights the healing water. Ashlar combines local stone grain with a coarser weathering pattern, shading close to walls and a cutaway around the player. Weave lights the folds and gold trim. Halo draws the light around the moonstone, braziers and pickups. [Art.cs](../Assets/Race/Art/Art.cs) supplies two point-filtered 64 × 64 textures for up to 4,096 color and emission pairs.

The [texture prompts](concepts/sunfall/textures.md) document the generated title painting, travertine and distant valley. These three PNGs and the hero painting ship locally. **Detailed** uses the full architecture, overhanging vines, antialiasing and color grading. **Light** keeps the heroes and gate, uses simpler decorative meshes, skips the smallest props and post-processing, and renders at 75% resolution.

## Music and effects

[compose.py](../tools/audio/compose.py) synthesizes the score *Airs above the Viaduct* and sixteen event sounds, including five new cues for Nova, Cleave, Aegis, Quickshot and Volley. The score is a continuous 32-bar loop in D Dorian, 4/4 at 120 BPM. Plucked strings establish the route rhythm, a reed carries two contrasting phrases, and percussion drops away before the return. Notes and stereo reflections wrap across the loop seam.

Run from the repository root with Python 3.10+ and NumPy. The first command verifies the shipped files in memory. The second regenerates them after editing the score.

```sh
python3 tools/audio/compose.py --check
python3 tools/audio/compose.py
```

The generator writes 16-bit PCM at 32 kHz under [Assets/Resources/Audio](../Assets/Resources/Audio). The music is 64 seconds in stereo. Each event has a mono clip named after the event, plus `click.wav` for menu feedback. Verification checks the format, duration, synthesized signal, peak and RMS levels, loop boundary and silence at the ends of one-shot sounds. A tolerance of one PCM step allows for floating-point rounding. The source loop measured −18.1 LUFS integrated and −6.0 dB true peak with FFmpeg's EBU R128 meter. Check volume balance and loop continuity again after changing Unity import compression or device settings.
