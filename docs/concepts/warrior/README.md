# Cinder Vigil Warrior

The [approved Sunfall painting](../sunfall/lineup.png) defines the character. The [standing front reference](front.png) isolates the center figure in a relaxed A-pose. The [original prompt](FRONT-PROMPT.md) records the built-in imagegen step. Tripo Studio MCP generated the four modeling views below from that single PNG.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

Each view is a separate 1024 × 1024 JPEG. The filenames match the view labels returned by Tripo. Keep all four images at their original scale and orientation. The scarf and compass clasp belong to the body. The long cape and handheld gear were left out so the arms and legs can move independently.

## Local motion study

![Revised running pose from the front and side in Unity](../../gallery/sunfall/warrior-rig.png)

Open [WarriorStudy.unity](../../../Assets/Characters/CinderVigil/WarriorStudy.unity) and press Play. Two instances of [Warrior.prefab](../../../Assets/Characters/CinderVigil/Warrior.prefab) show the same motion from different angles. On Linux, build and run this scene on its own from the repository root.

```sh
bash tools/unity.sh warrior
./Builds/Warrior/Linux/Warrior.x86_64 -noaudio
```

Press **1** to loop the walk or **2** to loop the run with both cameras fixed. Press **0** to restart the full 16-second sequence. It shows idle, walk, run, dash, a slower second dash, stopping, Cleave, Aegis and a hit reaction. The character stays in place to make foot contact easy to compare. The main game still uses the original Warrior.

Space toggles pause. Right Arrow pauses and advances 1/30 of a second. Hold Left Shift for quarter speed. Escape closes the standalone preview.

## Model and motion sources

Tripo generated the body and Humanoid rig from the four views. The cleaned [FBX](../../../Assets/Characters/CinderVigil/CinderVigilWarrior.fbx) has 67 bones and 43,666 triangles after triangulation. The mesh cleanup removed one stray triangle behind the scarf and aligned forward to local +Z. The Unity import scales the character to 1.88 metres. The URP material uses 2048 × 2048 base color, normal and metallic/smoothness textures. Red stores metallic and alpha stores inverted roughness.

[WarriorMotion.cs](../../../Assets/Race/Art/WarriorMotion.cs) poses the skeleton locally. The walk and run each have curves for foot travel, sole clearance and boot rotation. The hips shift over the supporting foot during the walk and rise between landings during the run. The sword attaches to a socket on the right hand, with the [prop](../../../Assets/Race/Art/VigilEquipment.cs) fitted to the curled fingers. [WarriorStudy.cs](../../../Assets/Characters/CinderVigil/WarriorStudy.cs) supplies the timeline, camera and controls. Dash, Cleave and Aegis use the game durations.

The prefab has a Humanoid avatar and no controller. It can be used separately with imported Humanoid clips later. The study temporarily disables the Animator on its own instances to pose the bones directly. To compare an imported clip, use a fresh prefab instance with an Animator Controller outside the study. No Tripo animation jobs were submitted. The FBX contains the rig and rest pose. The motion lives in the Unity project.
