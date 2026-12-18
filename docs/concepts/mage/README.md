# Eclipse Mage

![The Mage casting Moonbolt in the court](../../gallery/sunfall/three-game.jpg)

Choose **First Light → Mage**. Use **WASD** to run, hold **C** to walk and press **Space** to [Blink](../../gallery/sunfall/blink.jpg). Hold **F** for Moonbolt or aim with the left mouse button. Press **Q** for Nova.

Blink teleports you up to 4.75 units. The blue ring stays where you started. It stuns visible enemies within 3.5 units for half a second and can interrupt Pounce and Reflect.

Stun at least one enemy to trigger one free Nova at that spot. It damages visible enemies and clears hostile shots within 5.5 units, just like a manual Nova. It works while **Q** is recharging and leaves that cooldown untouched. Listen for the [Blink chime](../../../three/assets/Audio/blink.wav) and the deeper Nova sound when you catch a foe.

## Reference and model

The [Sunfall painting](../sunfall/lineup.png) establishes the face, hood and gold compass clasp. The built-in imagegen tool produced a [single A-pose](front.png) with the [front reference prompt](FRONT-PROMPT.md). The short tunic leaves the knees clear. The crescent staff and long mantle are separate so the left hand and cloth can move independently.

Tripo Studio generated these four views for the earlier version. The current model uses the standing reference directly.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

The new body comes from a Tripo Studio web export using Smart Mesh P2, a target of 25,000 quads and an 8K texture pass. The [Mage body](../../../three/assets/Characters/Eclipse/EclipseMage.fbx) has 47,701 triangles. Corrections to 388 vertices keep the skirt clear of the moving hands. The rig retains the original 67-bone skeleton and the web export’s [8K base color](../../art.md#hero-models-and-animation).

## Animation

Tripo Studio retargeted the four [source tracks](../../../tools/mage/source/) to the Mage. The durations below describe the source clips. The [browser actor](../../../three/game/actor.js) plays samples of the poses for each gameplay action.

| Tripo preset | Imported duration | In game |
| --- | ---: | --- |
| `idle` | 15.333 s | Loops the first weight shift with planted feet |
| `walk` | 2.333 s | Two strides over 3.18 m at reference scale |
| `run` | 1.300 s | Two strides over 6.38 m including the closing frame |
| `cast_a_spell` | 5.367 s | Moonbolt uses the forward thrust. Nova uses a longer sweep. |

The Mage rests in a staggered stance. Each stride follows the distance traveled. The cast blends with movement while the crescent staff, moonstone and constellation mantle follow the character. The game plays the [combat poses](../../../three/library/mage.bin.gz) over 0.5 seconds for Moonbolt and 0.52 seconds for Nova.
