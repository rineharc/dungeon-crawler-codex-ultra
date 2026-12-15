# Sunfall Archer

![Playable Archer at the Sun Gate](../../gallery/sunfall/archer-detail.png)

Choose **First Light → Archer**. Hold **F** for [Quickshot](../../gallery/sunfall/quickshot.png) or aim with the left mouse button. Press **Q** for [Volley](../../gallery/sunfall/volley.png). Move with **WASD**, hold **C** to walk and press **Space** to dash. Try firing across the direction of travel. Her shoulders turn toward the target while her legs keep their stride.

## Reference and model

The Archer on the right of the [Sunfall lineup](../sunfall/lineup.png) wears an olive mantle over a quilted saffron tunic. The built-in imagegen tool produced a [standing reference](front.png) using this [prompt](FRONT-PROMPT.md). Tripo Studio generated the four views below. The short tied ponytail from the side views is part of the model.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

Tripo Studio generated a textured Nexus v2 Smart Mesh with a 22,000-face target and rigged it as a Unity biped. During cleanup, two vertices near the neck and hair received the average weights of their neighbors and one isolated vertex was removed. The [body](../../../Assets/Characters/Sunfall/SunfallArcher.fbx) faces local +Z in Unity and has 44,118 triangles and 67 bones. The [prefab](../../../Assets/Characters/Sunfall/Archer.prefab) uses a URP Lit material with 2048 × 2048 base color, normal and metallic/smoothness maps. Red carries metallic, and alpha carries inverted roughness.

## Motion and equipment

Tripo Studio retargeted three biped presets and one custom text-to-motion take to the Archer. The [runtime resource](../../../Assets/Resources/Sunfall/Archer.asset) references the prefab and [four 30 fps clips](../../../Assets/Characters/Sunfall/Tripo/). The [original tracks](../../../tools/archer/source/) are kept outside the Unity project’s Assets folder.

| Tripo motion | Imported duration | In game |
| --- | ---: | --- |
| `idle` | 15.333 s | Repeats the first weight shift with both feet planted |
| `walk` | 2.333 s | Two strides over 3.07 m at reference scale |
| `run` | 1.300 s | Two strides over 6.15 m including the closing frame |
| `shoot` | 2.967 s | Quickshot takes frames 3–29. Volley uses frames 0–33 with a wider sweep. |

The Tripo text-to-motion request used one three-second segment.

> Full-body fantasy RPG animation of a poised adult ranger performing a single magical archery gesture in place, facing the viewer. Start relaxed with the arms low, then a flowing lift, a graceful twist through the shoulders, the left arm reaching forward at shoulder height while the right hand sweeps back near her face. Hold a strong, readable silhouette for a beat. A sharp expressive release of an imaginary bolt of light, then relax both arms back into the original stance. Natural balance and subtle weight shift. Keep both feet planted and the head looking forward. No steps or spinning.

[TripoMotion.cs](../../../Assets/Race/Art/TripoMotion.cs) samples the in-place tracks on the Humanoid skeleton. The Archer stands 2.58 game units tall. The simulation drives her gait by distance traveled. [Archer.cs](../../../Assets/Race/Art/Archer.cs) layers the gesture over the current stride. The right hand rises highest at frame 14 and the left reaches farthest at frame 17. Hand corrections align the motion with the bow. Both actions use their existing game durations of 0.23 and 0.55 seconds.

Unity adds the [bow, animated string and quiver](../../../Assets/Race/Art/ArcherDetails.cs) and the [travelling cloak](../../../Assets/Race/Art/ArcherCloth.cs) at runtime. See the [back view](../../gallery/sunfall/archer-back.png) and [gameplay checks](../../testing.md#sunfall-archer-gameplay-checks).

## Rebuild the tracks

The game builds offline with the included assets. To repeat the bake from the original motion files, use Python with `bpy==5.2.6` from the repository root. Keep the existing Unity importer metadata alongside the FBXs.

```sh
python3 tools/warrior/bake.py --rig Assets/Characters/Sunfall/SunfallArcher.fbx tools/archer/source/*.fbx
bash tools/unity.sh check
```
