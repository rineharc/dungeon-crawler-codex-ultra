"""Bake Tripo motion FBXs onto a cleaned character rig with bpy."""
from pathlib import Path
import argparse
import bpy

CHARACTERS = Path(__file__).resolve().parents[2] / "three/assets/Characters"
WARRIOR = CHARACTERS / "CinderVigil/CinderVigilWarrior.fbx"


def import_rig(path):
    bpy.ops.wm.fbx_import(filepath=str(path.resolve()))
    rig, = [o for o in bpy.context.selected_objects if o.type == 'ARMATURE']
    return rig


def bake(source, output, rig_path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    src = import_rig(source)
    src.name = src.data.name = "MotionSource"
    # Read the actual key times. The FBX time base can differ from the
    # sampling frequency, including for the 39-key run.
    action = src.animation_data.action
    curves = action.layers[0].strips[0].channelbags[0].fcurves
    samples = [key.co.x for key in max(curves, key=lambda c: len(c.keyframe_points)).keyframe_points]
    assert len(samples) > 1
    dst = import_rig(rig_path)
    assert dst.name == "Armature"
    assert set(src.data.bones.keys()) == set(dst.data.bones.keys())
    hip = dst.data.bones["Hips"]
    to_local = hip.matrix_local.inverted()

    def evaluate(sample):
        scene.frame_set(int(sample), subframe=sample % 1)
        return src.pose.bones["Hips"].matrix.translation * src.scale.x

    centers = [evaluate(sample) for sample in samples]
    travel = centers[-1] - centers[0]
    print(source.name, len(samples), "keys, travel", travel, "starting at", centers[0], flush=True)
    # Eliminate linear travel while preserving lateral sway and vertical
    # bounce. The one-shot attacks keep their weight shifts.
    travel.z = 0
    if source.stem in {"idle", "walk", "run"}:
        centers = [p - travel * (i / (len(samples) - 1)) for i, p in enumerate(centers)]
    origin = sum(centers[1:], centers[0]) / len(centers)
    origin.z = 0
    # The final run key immediately precedes the next contact.
    if source.stem == "run":
        samples.append(samples[0])
        centers.append(centers[0])
    previous = {}
    for frame, (sample, center) in enumerate(zip(samples, centers), 1):
        evaluate(sample)
        for bone in dst.pose.bones:
            q = src.pose.bones[bone.name].matrix_basis.to_quaternion()
            if bone.name in previous:
                q.make_compatible(previous[bone.name])
            previous[bone.name] = q
            bone.rotation_mode = 'QUATERNION'
            bone.rotation_quaternion = q
            bone.keyframe_insert('rotation_quaternion', frame=frame)
        pelvis = dst.pose.bones["Hips"]
        pelvis.location = to_local @ (center - origin)
        pelvis.keyframe_insert('location', frame=frame)

    scene.render.fps, scene.render.fps_base = 30, 1
    scene.frame_start, scene.frame_end = 1, len(samples)
    dst.animation_data.action.name = source.stem.title()
    bpy.ops.object.select_all(action='DESELECT')
    dst.select_set(True)
    bpy.context.view_layer.objects.active = dst
    bpy.ops.export_scene.fbx(
        filepath=str(output.resolve()), use_selection=True, object_types={'ARMATURE'},
        add_leaf_bones=False, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.0, bake_anim_force_startend_keying=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("clips", type=Path, nargs="+")
    parser.add_argument("--rig", type=Path, default=WARRIOR,
                        help="cleaned body FBX for the supplied motion tracks (default: Warrior)")
    parser.add_argument("--out", type=Path, help="default: Tripo folder alongside the rig")
    args = parser.parse_args()
    folder = args.out or args.rig.parent / "Tripo"
    folder.mkdir(parents=True, exist_ok=True)
    for clip in args.clips:
        target = folder / clip.name
        if target.resolve() in (clip.resolve(), args.rig.resolve()):
            parser.error("Keep the original FBXs separate from the baked output.")
        bake(clip, target, args.rig)
