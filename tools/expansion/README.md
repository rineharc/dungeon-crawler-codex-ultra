# Preparing expansion source art

The [numbered model folders](../../three/assets/Expansion/) match the [source collection](../../docs/concepts/expansion/README.md). The browser uses [compressed mesh and animation bundles](../../three/library/). You can build and play from a checkout without Blender.

The optional source pipeline uses the 44 corrected Blender files in the local `Builds/Expansion/Models` tree. The island and weight assignments depend on the topology of those exact meshes. The Python environment used for these exports included bpy 5.2.6, NumPy and Pillow. No Tripo connection is needed.

From the project root, run the following in that environment.

```sh
python tools/expansion/prepare.py
python tools/expansion/beasts.py --out Builds/Expansion/Skins
python tools/expansion/celestials.py --out Builds/Expansion/Skins
```

`prepare.py` unpacks the original color and normal data, packs metallic and inverse roughness, and exports the 34 props and three animated characters. The two rig scripts export the remaining seven FBXs without animation curves.

Inspect `Builds/Expansion/Export/NN/` and `Builds/Expansion/Skins/NN.fbx` before replacing source files in `three/assets/Expansion/NN/`. Preserve the numbered folders and file names. Run `npm run build --prefix three` after changing textures and `npm test --prefix three` to validate the library.

These optional tools prepare source FBXs and textures. A geometry or animation change also requires updating the corresponding runtime bundle and manifest. The [art guide](../../docs/art.md) describes the current formats and the source of the first bake.
