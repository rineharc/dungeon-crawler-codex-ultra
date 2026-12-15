# Sunfall Sentinel

The Sentinel guards the shortcut in First Light alongside the [Warden](../warden/README.md). Its crest, bronze pauldrons and split mantle follow the [approved front reference](front.png). See the [reference prompt](FRONT-PROMPT.md) and the two guardians [in the court](../../gallery/sunfall/guardians.png).

## Tripo model

Tripo Studio generated the following views, then produced the [textured mesh](../../../Assets/Characters/Sentinel/SunfallSentinel.fbx) using Smart Mesh Nexus v2 with a 16,000-face target and a Unity biped rig. The imported body has 31,562 triangles and 67 bones. A separate emission map picks out the amber inlays in the base color.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

## Motion

[Sentinel.cs](../../../Assets/Race/Art/Sentinel.cs) loads the [prefab and three clips](../../../Assets/Resources/Sunfall/Sentinel.asset) for each melee enemy. Tripo retargeted all three presets to the Sentinel. The game uses the first weight shift from the idle and sets the walk speed by distance. The 1.88 m reference body scales to 2.70 game units including the crest.

| Tripo preset | Imported duration | In game |
| --- | ---: | --- |
| `idle` | 15.333 s | Shift weight with both feet planted |
| `walk` | 2.333 s | Two strides covering 2.74 m at reference scale |
| `box_01` | 2.200 s | Raise the left gauntlet through frame 19 and recover through frame 32 |

The [warning](../../gallery/sunfall/warnings.png) lasts 0.48 seconds. The flare follows the moving hand and clears when the warning ends. The upper body settles over the next 0.32 seconds, even if the Sentinel starts walking again.

The [original motion tracks](../../../tools/sentinel/source/) are separate from the [in-place Unity clips](../../../Assets/Characters/Sentinel/Tripo/). Normal builds use the included assets. To repeat the bake, use Python with `bpy==5.2.6` from the repository root and keep the importer metadata beside the FBXs.

```sh
python3 tools/warrior/bake.py --rig Assets/Characters/Sentinel/SunfallSentinel.fbx tools/sentinel/source/*.fbx
bash tools/unity.sh check
```
