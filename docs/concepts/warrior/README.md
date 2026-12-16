# Cinder Vigil Warrior

The [approved Sunfall painting](../sunfall/lineup.png) defines the character. The [standing front reference](front.png) isolates the center figure in a relaxed A-pose. The [original prompt](FRONT-PROMPT.md) records the built-in imagegen step. Tripo Studio generated the four views below for the earlier version. The current model uses the standing PNG directly.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

Each view is a separate 1024 × 1024 JPEG. The filenames match the view labels returned by Tripo. Keep all four images at their original scale and orientation. The scarf and compass clasp belong to the body. The long cape and handheld gear were left out so the arms and legs can move independently.

## Play the Warrior

In the main game, choose **First Light → Warrior**. Move with WASD, hold **C** to walk and release it to run. Dash with Space, hold F to use Cleave and press Q for Aegis. Use a partial stick or short touch drag for slower steps.

The [gameplay resource](../../../Assets/Resources/Sunfall/Warrior.asset) references the same prefab and four Tripo clips as the study. [Warrior.cs](../../../Assets/Race/Art/Warrior.cs) scales the model to the original hero’s height. Actual distance traveled drives stride timing. The hips follow the direction of travel so the torso can stay aimed while strafing or retreating. Dash, Aegis and hit reactions layer local adjustments over Tripo movement.

At rest, the Warrior stands with his left foot forward and both soles planted. Try pressing F without moving. He shifts his weight, steps into Cleave, then brings his lead foot back. The rear foot stays planted. While walking or running, Cleave follows the existing stride. Both versions use the same Tripo upper-body swing and 0.48-second timing. These adjustments apply only in gameplay, so the separate study still shows the original clip.

## Compare the animation sources

![The Warrior running with Tripo motion in Unity](../../gallery/sunfall/warrior-tripo.png)

Open [WarriorStudy.unity](../../../Assets/Characters/CinderVigil/WarriorStudy.unity) and press Play. Two instances of [Warrior.prefab](../../../Assets/Characters/CinderVigil/Warrior.prefab) show the same motion from different angles. On Linux, build and run this scene on its own from the repository root.

```sh
bash tools/unity.sh warrior
./Builds/Warrior/Linux/Warrior.x86_64 -noaudio
```

The study opens with Tripo’s idle, walk, run and slash. It repeats every 16 seconds. Select a single clip to see the entire motion, including the long idle and its side step.

| Key | Action |
| --- | --- |
| **1** / **2** | Loop walk / run from fixed angles |
| **3** / **4** | Loop idle / slash, or idle / Cleave in the local reference |
| **T** | Switch between Tripo and the saved local animation in the same view |
| **G** | Toggle gear in Tripo mode. Without gear the arms, wrists and fingers follow the imported tracks directly |
| **0** | Restart the current source’s sequence |
| **Space** / **Right Arrow** | Pause or resume / pause and step 1⁄30 second |
| **Left Shift** / **Escape** | Hold for quarter speed / exit the player |

The local sequence includes both dash speeds, stopping, Cleave, Aegis and a hit reaction. The previous [running pose](../../gallery/sunfall/warrior-rig.png) and the full local project at commit `847da76` remain available for comparison.

## Tripo motion

Tripo Studio retargeted four biped presets to this Warrior. The [standalone source FBXs](../../../tools/warrior/source/) preserve the originals. The [Unity imports](../../../Assets/Characters/CinderVigil/Tripo/) contain only the skeleton and motion. The character prefab supplies the body, material and Humanoid avatar. Unity samples the local transform curves directly with its Legacy clip importer while the prefab’s Animator is disabled in the study.

| Track | Unity duration | Playback |
| --- | ---: | --- |
| Idle | 15.333 s | Includes a weight shift and side step |
| Walk | 2.333 s | Two strides, 3.14 m of forward travel removed |
| Run | 1.300 s | Two strides, 6.13 m of forward travel removed and the first pose repeated to close the loop |
| Slash | 6.600 s | Full windup, overhead motion and recovery |

The [bake script](../../../tools/warrior/bake.py) reads the FBX key times, transfers the 67 joint rotations to the cleaned rig, centers the pelvis and writes 30 Hz clips. It preserves the vertical motion. For an equipped preview, the original hands would pass through the gear. The study adapts the arm paths and curls the fingers over the grips. The slash moves the shield away from the other hand. **G** removes these adjustments. Both views retain the same in-place motion.

To regenerate the Unity assets from the repository root, use a Python environment with `bpy==5.2.6`. Keep the checked-in importer metadata alongside the FBXs. Normal builds can use the checked-in clips directly.

```sh
python3 tools/warrior/bake.py tools/warrior/source/*.fbx
bash tools/unity.sh check
```

## Model and local reference

Tripo Smart Mesh P2 used the [front reference](front.png) with a target of 25,000 quads. The [Warrior body](../../../Assets/Characters/CinderVigil/CinderVigilWarrior.fbx) has 50,574 triangles and uses the original 67-bone skeleton. The glove placement matches the existing grips. Blended weights under both arms let the armor follow Cleave. Unity builds the Humanoid mapping from the skeleton, scales the character to 1.88 metres and uses the [8K base color](../../art.md#hero-models-and-animation) in URP Lit.

[WarriorMotion.cs](../../../Assets/Race/Art/WarriorMotion.cs) poses the skeleton locally. The walk and run each have curves for foot travel, sole clearance and boot rotation. The hips shift over the supporting foot during the walk and rise between landings during the run. The sword attaches to a socket on the right hand, with the [prop](../../../Assets/Race/Art/VigilEquipment.cs) fitted to the curled fingers. [WarriorStudy.cs](../../../Assets/Characters/CinderVigil/WarriorStudy.cs) supplies the timeline, camera and controls. Dash, Cleave and Aegis use the game durations.
