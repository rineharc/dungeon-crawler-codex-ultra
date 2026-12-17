# Sunfall Warden

The Warden is the flying guardian at the shortcut in First Light. Its red enamel wings, gold dial and ruby center come from the [approved front reference](front.png). See the [reference prompt](FRONT-PROMPT.md).

## Model

Tripo Studio built one symmetrical, textured Nexus v2 Smart Mesh from the front image with a 20,000-face target. The [prepared FBX](../../../three/assets/Characters/Warden/SunfallWarden.fbx) keeps the bronze frame, hinged vanes, nested orbital rings and ruby as separate pieces. Cleanup removed stray geometry and restored the eight-point gold relief on both sides of the ruby. The five meshes total 32,302 triangles.

## Animation

The [Warden’s motion](../../../three/library/warden.bin.gz) consists of transform samples for five rigid parts. The original procedural animation supplied the poses without Tripo animation clips. Each instance has its own motion clock and shares the same meshes and textures.

| Part | Movement |
| --- | --- |
| Frame | The whole assembly hovers, banks with movement and tilts toward the overhead camera. The ground warning stays fixed. |
| WingL and WingR | The enamel fans pivot at the side bosses, spread during the warning and fold back on release. |
| Orbit | The three rings turn together and accelerate through the 0.86-second warning. They keep the extra rotation as they slow down. |
| Ruby | The core spins in the opposite direction, expands on charge and contracts after release. |

[The guardian simulation](../../../three/game/guardians.js) sets warning and recovery timing. [Actor playback](../../../three/game/actor.js) blends the changing poses. Pausing holds the current pose.
