# Eclipse Mage

![The playable Mage by the Sun Gate](../../gallery/sunfall/mage-detail.png)

Choose **First Light → Mage**. Use **WASD** to run, hold **C** to walk and press **Space** to dash. Hold **F** for Moonbolt or aim with the left mouse button. Press **Q** for [Nova](../../gallery/sunfall/nova.png). Try casting while moving to see the stride continue through the spell.

## Reference and model

The [Sunfall painting](../sunfall/lineup.png) establishes the face, hood and gold compass clasp. The built-in imagegen tool produced a [single A-pose](front.png) with the [front reference prompt](FRONT-PROMPT.md). The short tunic leaves the knees clear. The crescent staff and long mantle are separate so the left hand and cloth can move independently.

Tripo Studio generated these four views from the standing reference. The labels follow the service's view names.

| Front | Left | Back | Right |
| --- | --- | --- | --- |
| ![Front](views/front.jpg) | ![Left](views/left.jpg) | ![Back](views/back.jpg) | ![Right](views/right.jpg) |

Tripo built a textured Smart Mesh using Nexus v2 with a 22,000-face target and a Unity biped rig. The [body](../../../Assets/Characters/Eclipse/EclipseMage.fbx) faces local +Z in Unity. It has 67 bones and 46,496 triangles. The [prefab](../../../Assets/Characters/Eclipse/Mage.prefab) uses a URP Lit material with 2048 × 2048 base color, normal and metallic/smoothness maps. Metallic occupies red and inverted roughness occupies alpha.

## Animation

The [game resource](../../../Assets/Resources/Sunfall/Mage.asset) references the prefab and four [baked animation tracks](../../../Assets/Characters/Eclipse/Tripo/). Tripo Studio retargeted each preset directly to the Mage rig. The [original motion files](../../../tools/mage/source/) are kept outside Unity's Assets folder.

| Tripo preset | Imported duration | In game |
| --- | ---: | --- |
| `idle` | 15.333 s | Loops the first weight shift with planted feet |
| `walk` | 2.333 s | Two strides over 3.18 m at reference scale |
| `run` | 1.300 s | Two strides over 6.38 m including the closing frame |
| `cast_a_spell` | 5.367 s | Moonbolt uses the forward thrust. Nova uses a longer sweep. |

[TripoMotion.cs](../../../Assets/Race/Art/TripoMotion.cs) samples the imported transform curves on the Humanoid skeleton. Movement in the simulation drives the stride clock. [EclipseMotion.cs](../../../Assets/Race/Art/EclipseMotion.cs) holds the feet in a staggered stance at rest and layers the spell over the moving torso. [Eclipse.cs](../../../Assets/Race/Art/Eclipse.cs) provides the staff and moonstone. The [constellation mantle](../../../Assets/Race/Art/EclipseCloth.cs) follows the shoulders and billows with speed.

Normal builds use the checked-in models and clips offline. To bake the tracks again, use Python with `bpy==5.2.6` and keep the Unity importer metadata alongside the FBXs. Run from the repository root.

```sh
python3 tools/warrior/bake.py --rig Assets/Characters/Eclipse/EclipseMage.fbx tools/mage/source/*.fbx
bash tools/unity.sh check
```
