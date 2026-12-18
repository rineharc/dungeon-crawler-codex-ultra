# Cinder Vigil Warrior

The [approved Sunfall painting](../sunfall/lineup.png) defines the character. The [standing front reference](front.png) isolates the center figure in a relaxed A-pose. The [original prompt](FRONT-PROMPT.md) records the built-in imagegen step. Tripo Studio generated the four views below for the earlier version. The current model uses the standing PNG directly.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

Each view is a separate 1024 × 1024 JPEG. The filenames match the view labels returned by Tripo. Keep all four images at their original scale and orientation. The scarf and compass clasp belong to the body. The long cape and handheld gear were left out so the arms and legs can move independently.

## Play the Warrior

In the main game, choose **First Light → Warrior**. Move with WASD, hold **C** to walk and release it to run. Press **Space** for Shield Charge, hold **F** to use Cleave and press **Q** for Aegis. Use a partial stick or short touch drag for slower steps.

Shield Charge follows your movement direction. From a standstill it follows your facing. Each charge hits each enemy along the path once, dealing 1 damage and staggering the target for half a second. Charge into a windup to interrupt it. A charge can also stop a Lion mid-pounce or break a Prism beam. Watch for bolts, waves and venom already in play. In random and seeded runs, charge hits count toward your next critical hit.

Cleave reaches 4.1 units and can knock away incoming bolts. Prism extends its 160° arc to a full circle, which helps when you charge through a crowd. Windstep lets you charge every 1.35 seconds.

The Warrior enters Cleave with his left foot forward. Try pressing F while standing still, then while running. [Actor playback](../../../three/game/actor.js) blends the 0.48-second swing with the current stride. The [gameplay poses](../../../three/library/warrior.bin.gz) include the sword and shield, a short dash and a 1.6-second Aegis stance.

## Tripo motion

Tripo Studio retargeted four biped presets to the Warrior. These durations describe the [source tracks](../../../tools/warrior/source/).

| Track | Imported duration | Playback |
| --- | ---: | --- |
| Idle | 15.333 s | Includes a weight shift and side step |
| Walk | 2.333 s | Two strides, 3.14 m of forward travel removed |
| Run | 1.300 s | Two strides, 6.13 m of forward travel removed and the first pose repeated to close the loop |
| Slash | 6.600 s | Full windup, overhead motion and recovery |

The 30 Hz bake transferred joint rotations to the cleaned rig and centered the pelvis while preserving vertical movement. Hand and elbow adjustments fit the sword grip and keep the shield clear of the slash. The [archived motion study](https://github.com/rineharc/dungeon-crawler-codex-ultra/blob/codex/unity-archive/docs/concepts/warrior/README.md) compares the raw Tripo motion with the earlier local animation at commit `847da76`.

## Model

Tripo Smart Mesh P2 used the [front reference](front.png) with a target of 25,000 quads. The [Warrior body](../../../three/assets/Characters/CinderVigil/CinderVigilWarrior.fbx) has 50,574 triangles and uses the original 67-bone skeleton. The glove placement matches the existing grips. Blended weights under both arms let the armor follow Cleave. The source uses a reference height of 1.88 metres and an [8K base color](../../art.md#hero-models-and-animation).
