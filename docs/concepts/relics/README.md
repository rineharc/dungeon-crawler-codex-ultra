# Sunfall relics

The four objects at the court's interaction points share the ivory stone and gilt edges of the Sun Gate. Each has a distinct shape from above. The [reference prompts](PROMPTS.md) produced one source image per object with the built-in imagegen tool.

| Object | Reference | Prepared mesh | Triangles |
| --- | --- | --- | ---: |
| Blessing shrine | [Amethyst lotus](blessing.png) | [Blessing](../../../three/assets/Relics/Blessing/SunfallBlessing.fbx) | 37,121 |
| Seal switch | [Compass dial](seal.png) | [Seal](../../../three/assets/Relics/Seal/SunfallSeal.fbx) | 35,112 |
| Healing shrine | [Laurel fountain](healing.png) | [Healing](../../../three/assets/Relics/Healing/SunfallHealing.fbx) | 40,074 |
| Exit portal | [Celestial arch](portal.png) | [Portal](../../../three/assets/Relics/Portal/SunfallPortal.fbx) | 37,275 |

## Meshes and materials

Each PNG went to Tripo Studio once. All four jobs used the [Warden](../warden/README.md) settings, with Smart Mesh P2 (Nexus v2), symmetry, a 20,000-face quad target, 2K PBR textures and lighting removal. Each job produced one FBX export. No separate Tripo image, rigging, animation or segmentation jobs were needed.

Blender preparation oriented each model toward the camera, grounded the base, separated moving parts, and cleared stray faces from the center of the portal. The [source files](../../../three/assets/Relics/) include the prepared FBXs, color and normal maps, and packed metallic and smoothness channels. The [asset library](../../../three/library/) stores the geometry used in the browser.

## Animation

[The stage](../../../three/game/stage.js) places each relic at a trial marker and animates its glow and orbiting gems. The compass turns inside its stone drum. The portal sits behind its floor marker, with a blue spiral moving inside the empty ring.

Claiming a blessing, lighting a seal or receiving healing extinguishes the glow and retracts the object into the floor over 0.44 seconds. [The simulation](../../../three/game/trial.js) owns interaction distances, outcomes and timing.
