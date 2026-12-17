# Sunfall Sentinel

The Sentinel guards the shortcut in First Light alongside the [Warden](../warden/README.md). Its crest, bronze pauldrons and split mantle follow the [approved front reference](front.png). See the [reference prompt](FRONT-PROMPT.md).

## Tripo model

Tripo Studio generated the following views, then produced the [textured mesh](../../../three/assets/Characters/Sentinel/SunfallSentinel.fbx) using Smart Mesh Nexus v2 with a 16,000-face target and a biped rig. The imported body has 31,562 triangles and 67 bones.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

## Motion

Tripo retargeted all three [source tracks](../../../tools/sentinel/source/) to the Sentinel. The 1.88 m reference body scales to 2.70 game units including the crest. [The actor](../../../three/game/actor.js) uses the first weight shift from idle and advances the walk cycle by distance traveled.

| Tripo preset | Imported duration | In game |
| --- | ---: | --- |
| `idle` | 15.333 s | Shift weight with both feet planted |
| `walk` | 2.333 s | Two strides covering 2.74 m at reference scale |
| `box_01` | 2.200 s | Raise the left gauntlet through frame 19 and recover through frame 32 |

The [Sentinel’s poses](../../../three/library/foe0.bin.gz) include the raised gauntlet. Its warning lasts 0.48 seconds. The flare follows the moving hand and clears when the warning ends. The upper body settles over the next 0.32 seconds, even if the Sentinel starts walking again.
