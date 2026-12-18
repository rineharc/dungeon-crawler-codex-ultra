# Sunfall Archer

Choose **First Light → Archer**. Hold **F** for Quickshot or aim with the left mouse button. Press **Q** for Volley. Move with **WASD**, hold **C** to walk and press **Space** to dash. Try firing across the direction of travel. Her shot blends into the stride.

When the dash ends, [Haste](../../gallery/sunfall/haste.jpg) increases movement and Quickshot attack speed by 20% for one second. The time between shots drops from 450 to 375 ms. Arrow speed and Volley's cooldown stay the same. Watch the timer below the health panel and the green streaks at her feet. Haste expires before Dash recharges, even with Windstep.

## Reference and model

The Archer on the right of the [Sunfall lineup](../sunfall/lineup.png) wears an olive mantle over a quilted saffron tunic. The built-in imagegen tool produced a [standing reference](front.png) using this [prompt](FRONT-PROMPT.md). Tripo Studio generated the four views below for the earlier version.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

Tripo Smart Mesh P2 used the [standing reference](front.png) directly with a target of 25,000 quads. The [Archer body](../../../three/assets/Characters/Sunfall/SunfallArcher.fbx) has 48,675 triangles. Its revised weights keep the belt with the hips and the tunic hem with the legs. The ponytail mesh was repaired behind the head. The rig retains the original 67-bone skeleton and [8K base color](../../art.md#hero-models-and-animation).

## Motion and equipment

Tripo Studio retargeted three biped presets and one custom text-to-motion take to the Archer. These are the [original tracks](../../../tools/archer/source/). The frame numbers refer to the 30 fps source bake.

| Tripo motion | Imported duration | In game |
| --- | ---: | --- |
| `idle` | 15.333 s | Repeats the first weight shift with both feet planted |
| `walk` | 2.333 s | Two strides over 3.07 m at reference scale |
| `run` | 1.300 s | Two strides over 6.15 m including the closing frame |
| `shoot` | 2.967 s | Quickshot takes frames 3–29. Volley uses frames 0–33 with a wider sweep. |

The Tripo text-to-motion request used one three-second segment.

> Full-body fantasy RPG animation of a poised adult ranger performing a single magical archery gesture in place, facing the viewer. Start relaxed with the arms low, then a flowing lift, a graceful twist through the shoulders, the left arm reaching forward at shoulder height while the right hand sweeps back near her face. Hold a strong, readable silhouette for a beat. A sharp expressive release of an imaginary bolt of light, then relax both arms back into the original stance. Natural balance and subtle weight shift. Keep both feet planted and the head looking forward. No steps or spinning.

The Archer stands 2.58 game units tall. The right hand rises highest at frame 14 of the source gesture, and the left reaches farthest at frame 17. Hand corrections align the grip with the bow. The [gameplay poses](../../../three/library/archer.bin.gz) include her bow, string, quiver and cloak. [Actor playback](../../../three/game/actor.js) blends Quickshot or Volley over her stride for 0.45 or 0.55 seconds respectively.
