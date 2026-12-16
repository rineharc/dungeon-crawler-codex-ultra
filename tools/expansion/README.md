# Rebuilding the court models

The game loads the FBXs and materials under `Assets/Resources/Sunfall/Expansion`. Playing and building require only those assets and their checked-in import settings. The numbered folders match the [source collection](../../docs/concepts/expansion/README.md).

The optional source pipeline uses the 44 corrected Blender files in the local `Builds/Expansion/Models` tree. The island and weight assignments depend on the topology of those exact meshes. The Python environment used for these exports included bpy 5.2.6, NumPy and Pillow. No Tripo connection is needed.

From the project root, run the following in that environment.

```sh
python tools/expansion/prepare.py
python tools/expansion/beasts.py --out Builds/Expansion/Skins
python tools/expansion/celestials.py --out Builds/Expansion/Skins
```

`prepare.py` unpacks the original color and normal data, packs metallic and inverse roughness, and exports the 34 props and three animated characters. The two rig scripts export the remaining seven FBXs without animation curves. Use a scratch Unity project copy with the same Packages and ProjectSettings for the following steps.

1. Copy `Builds/Expansion/Unity/` into `Assets/Resources/Sunfall/Expansion/` in the scratch project. Preserve the numbered subfolders and existing metadata.
2. Copy each `Builds/Expansion/Skins/NN.fbx` into the corresponding numbered folder as `Model.fbx`.
3. Place `ExpansionImport.cs` in the scratch project's `Assets/Editor` directory. Run the Unity editor with `-batchmode -quit -nographics -noaudio -projectPath "$PWD" -executeMethod ExpansionImport.Bake` from the scratch project root.
4. Copy the resulting expansion assets and their metadata back, keeping their GUIDs. The importer is only used during the bake. Run `bash tools/unity.sh check` in the destination project. [Rendered QA](../../docs/testing.md#court-expansion-checks) checks placement and motion in the player.

The 67-joint characters retain three legacy clips per FBX. The other seven skins use Generic import, hierarchy preservation and no autonomous animator. [Expansion.cs](../../Assets/Race/Art/Expansion.cs) binds the shared surfaces and warning anchors. [BeastMotion.cs](../../Assets/Race/Art/BeastMotion.cs) and [CelestialMotion.cs](../../Assets/Race/Art/CelestialMotion.cs) pose their bones on the simulation clock.
