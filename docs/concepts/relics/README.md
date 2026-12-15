# Sunfall relics

The four objects at the court's interaction points share the ivory stone and gilt edges of the Sun Gate. Each has a distinct shape from above. The [reference prompts](PROMPTS.md) produced one source image per object with the built-in imagegen tool.

| Object | Reference | In the court | Triangles |
| --- | --- | --- | ---: |
| Blessing shrine | [Amethyst lotus](blessing.png) | [Close-up](../../gallery/sunfall/blessing.png) · [Gameplay](../../gallery/sunfall/blessing-play.png) | 37,121 |
| Seal switch | [Compass dial](seal.png) | [Close-up](../../gallery/sunfall/seal.png) · [Gameplay](../../gallery/sunfall/seal-play.png) | 35,112 |
| Healing shrine | [Laurel fountain](healing.png) | [Close-up](../../gallery/sunfall/healing.png) · [Gameplay](../../gallery/sunfall/healing-play.png) | 40,074 |
| Exit portal | [Celestial arch](portal.png) | [Close-up](../../gallery/sunfall/portal.png) · [Gameplay](../../gallery/sunfall/portal-play.png) | 37,275 |

## Meshes and materials

Each PNG went to Tripo Studio once. All four jobs used the [Warden](../warden/README.md) settings, with Smart Mesh P2 (Nexus v2), symmetry, a 20,000-face quad target, 2K PBR textures and lighting removal. Each job produced one FBX export. No separate Tripo image, rigging, animation or segmentation jobs were needed.

Blender preparation oriented each model toward the camera, grounded the base, separated moving parts, and cleared stray faces from the center of the portal. The [game files](../../../Assets/Relics/) include the prepared FBXs, URP Lit materials, color and normal maps, metallic and smoothness channels, and masks for the luminous inlays. The [resource prefabs](../../../Assets/Resources/Sunfall/Relics/) share their geometry between rooms.

## Animation

[Stage](../../../Assets/Race/Stage.cs) places each model using the existing trial marker. [CourtRelic](../../../Assets/Race/Art/CourtRelic.cs) drives motion using stage time. The blessing crystal turns over the fixed petals. The compass turns inside its stone drum. The [water shader](../../../Assets/Resources/Sunfall/Spring.shader) follows the original pool surface. The [portal shader](../../../Assets/Resources/Sunfall/PortalVeil.shader) draws an animated field of stars and spiral clouds inside the empty ring.

Claiming a blessing, lighting a seal or receiving healing extinguishes the glow and retracts the object into the floor over 0.48 seconds. The trial still owns all distances, outcomes and timing. The portal sits just behind its floor marker so the hero can approach the finish. See the [verification record](../../testing.md#sunfall-relic-checks).
