# Sunfall Warden

The Warden is the flying guardian at the shortcut in First Light. Its red enamel wings, gold dial and ruby center come from the [approved front reference](front.png). See the [reference prompt](FRONT-PROMPT.md) and the guardians from the [front](../../gallery/sunfall/guardians.png) and [back](../../gallery/sunfall/guardians-reverse.png).

## Model

Tripo Studio built one symmetrical, textured Nexus v2 Smart Mesh from the front image with a 20,000-face target. The [prepared FBX](../../../Assets/Characters/Warden/SunfallWarden.fbx) keeps the bronze frame, hinged vanes, nested orbital rings and ruby as separate pieces. Cleanup removed stray geometry and restored the eight-point gold relief on both sides of the ruby. The five meshes total 32,302 triangles.

## Animation

All Warden motion runs in [Warden.cs](../../../Assets/Race/Art/Warden.cs). The [resource](../../../Assets/Resources/Sunfall/Warden.asset) references a single [prefab](../../../Assets/Characters/Warden/Warden.prefab). It has no skeleton, Animator or imported motion clips. Each instance uses its own transforms and shares its meshes and material with the other Wardens.

| Part | Movement |
| --- | --- |
| Frame | The whole assembly hovers, banks with movement and tilts toward the overhead camera. The ground warning stays fixed. |
| WingL and WingR | The enamel fans pivot at the side bosses, spread during the warning and fold back on release. |
| Orbit | The three rings turn together and accelerate through the 0.86-second warning. They keep the extra rotation as they slow down. |
| Ruby | The core spins in the opposite direction, expands on charge and contracts after release. |

[Characters.cs](../../../Assets/Race/Art/Characters.cs) drives both guardians from the same trial clock. Pausing holds the current pose. The [guardian checks](../../testing.md#sunfall-guardian-checks-on-2026-12-15) cover the five parts, movement, warning flare, recovery and damage flash.
