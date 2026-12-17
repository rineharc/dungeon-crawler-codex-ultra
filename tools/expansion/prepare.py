"""Export the approved, normalized collection with bpy and Pillow.
Run from the project root. Procedural skins are exported separately.
"""
from io import BytesIO
from pathlib import Path
import bpy
from PIL import Image, ImageChops

base = Path("Builds/Expansion").resolve()
sources = sorted((base / "Models").glob("*/*/*.blend"))
assert len(sources) == 44
for src in sources:
    key = src.stem[:2]
    dest = base / "Export" / key
    dest.mkdir(exist_ok=True, parents=True)
    bpy.ops.wm.open_mainfile(filepath=str(src), load_ui=False)
    images = {i.name: i.packed_file.data for i in bpy.data.images if i.packed_file}
    for source, filename in (("Color.jpg", "BaseColor.jpg"), ("Normal.jpg", "Normal.jpg")):
        (dest / filename).write_bytes(images[source])
    metal, roughness = [Image.open(BytesIO(images[n + ".jpg"])).getchannel(0)
                        for n in ("Metallic", "Roughness")]
    zero = Image.new("L", metal.size)
    # The texture packer reads metallic in red and perceptual smoothness in alpha.
    Image.merge("RGBA", (metal, zero, zero, ImageChops.invert(roughness))).save(
        dest / "MetallicSmoothness.png", compress_level=2)
    animated = int(key) in (2, 3, 7)
    if animated or int(key) > 10:
        for ob in bpy.context.scene.objects:
            if ob.type == "MESH":
                ob.data.materials.clear()
        bpy.ops.export_scene.fbx(
            filepath=str(dest / "Model.fbx"), object_types={"ARMATURE", "MESH"},
            axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS",
            add_leaf_bones=False, bake_anim=animated, bake_anim_use_all_actions=True,
            bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, path_mode="STRIP")
    print(src.stem, 'done', flush=True)
