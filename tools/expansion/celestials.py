"""Build the four Generic skeletons driven by CelestialMotion. Run with bpy."""
import argparse
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

from beasts import Skin, ramp


class CelestialSkin(Skin):
    """Keep trim attached to its host even when another surface is closer."""
    def __init__(self, obj, center):
        self.obj = obj
        obj.data.materials.clear()
        obj.data.transform(Matrix.Translation(-Vector((*center, 0))))
        super().__init__(obj.data)
        assert abs(self.points[:, 2].min()) < .001
        assert abs(np.ptp(self.points, axis=0).max() - 1) < .001

    def parts_mask(self, *ids):
        mask = np.zeros(len(self.points), bool)
        for i in ids:
            mask[self.parts[i]] = True
        return mask

    def joint(self, name, pos, parent=None, amount=1.):
        super().joint(name, pos, parent)
        self.transfer(name, np.broadcast_to(amount, len(self.points)).astype(float))

    def arm(self, tag, sign, points, mask, width, row=""):
        """Blend along the local tangent at each elbow and wrist."""
        q = np.array(points) * (sign, 1, 1)
        parent = "Chest"
        for i, label in enumerate(("Arm", "Elbow", "Hand")):
            name = label + row + tag
            if i:
                axis = q[i + 1] - q[i - 1]
                t = (self.points - q[i]) @ (axis / np.linalg.norm(axis))
                # A low sleeve can pass beneath the elbow in projection.
                if i == 1:
                    t = np.minimum(t, sign * (self.points[:, 0] - q[i, 0]) + .4 * width)
                weight = mask * ramp(-width, width, t)
            else:
                weight = mask
            self.joint(name, q[i], parent, weight)
            parent = name

    def finish(self, flare, smooth=0):
        super().joint("Flare", flare, "Chest" if "Chest" in self.joints else "Body")
        # Blend only along triangle edges, keeping disconnected shells rigid.
        if smooth:
            self.blend(smooth)
        self.bind(self.obj)


SIDES = (("L", -1), ("R", 1))


def valkyrie(mesh):
    rig = CelestialSkin(mesh, (.031, -.100))
    x, _, z = rig.points.T
    assert [len(g) for g in rig.parts[:4]] == [6676, 5495, 5124, 1754]
    rig.joint("Body", (0, 0, .434))
    rig.joint("Chest", (0, 0, .474), "Body", ramp(.446, .517, z))
    rig.joint("Head", (0, 0, .607), "Chest", ramp(.594, .630, z))
    # The pointed greaves are fused. Bend them as a pair below the skirt.
    legs = rig.parts_mask(3)
    rig.joint("Trail", (0, 0, .410), "Body", legs * ramp(.44, .32, z))
    rig.joint("Knees", (0, 0, .246), "Trail", legs * ramp(.29, .20, z))
    rig.joint("Sash", (.062, -.044, .414), "Body", rig.parts_mask(7) * ramp(.427, .30, z))
    for i, (tag, sign) in enumerate(SIDES):
        r = sign * x
        wing = rig.parts_mask(i)
        rig.joint("Wing" + tag, (.028 * sign, .049, .563), "Chest", wing)
        rig.joint("Tip" + tag, (.185 * sign, .100, .626), "Wing" + tag,
                  wing * ramp(.115, .262, r))
        arm = rig.parts_mask(2, 5, 6, 10, 11, 19, 20) * ramp(.041, .078, r + .38 * np.minimum(z - .54, 0))
        arm *= 1 - ramp(.592, .626, z)
        rig.arm(tag, sign, [(.060, 0, .562), (.111, .007, .478),
                            (.173, -.026, .420), (.220, -.046, .390)], arm, .026)
    rig.finish((0, -.091, .551), 3)


def tidecaller(mesh):
    rig = CelestialSkin(mesh, (-.010, -.080))
    x, y, z = rig.points.T
    assert [len(g) for g in rig.parts[:3]] == [7154, 5588, 2071]
    rig.joint("Body", (0, 0, .56))
    rig.joint("Chest", (0, 0, .605), "Body", ramp(.54, .685, z))
    rig.joint("Head", (0, 0, .783), "Chest", ramp(.758, .803, z) * ~rig.parts_mask(2))
    rig.joint("Mantle", (0, .109, .611), "Body", ramp(.07, .13, y) * ramp(.68, .40, z))
    rig.joint("Train", (0, 0, .449), "Body", ramp(.539, .245, z))
    for i, (tag, sign) in enumerate(SIDES):
        r = x * sign
        rig.joint("Curl" + tag, (.079 * sign, -.016, .268), "Train",
                  ramp(.03, .11, r) * ramp(.35, .145, z))
        fin = rig.parts_mask(6 + i)
        arm = (rig.parts_mask(0, 18, 22, 31, 56, 73, 74, 86) * ramp(.063, .125, r)
               * ramp(.632, .688, z + .68 * r)
               * ramp(.776, .73, z) * ramp(.115, .05, y))
        arm = np.maximum(arm, fin)
        rig.arm(tag, sign, [(.074, .010, .711), (.146, .012, .642),
                            (.231, -.012, .573), (.285, -.036, .535)], arm, .038)
        # The webbing follows the wrist at the leading edge, with a separate
        # fin ray to furl the trailing edge against the flow.
        rig.joint("Fin" + tag, (.183 * sign, 0, .616), "Elbow" + tag,
                  fin * ramp(.020, .188, .752 - .66 * r - z + .5 * y))
    rig.finish((0, -.106, .721), 5)


def prism(mesh):
    rig = CelestialSkin(mesh, (0, 0))
    rig.joint("Body", (0, 0, .51))
    # All six floating crystals include several disconnected gold settings.
    # Assign by complete shell so the rigid facets never stretch.
    sockets = [(0, 0, .826), (0, 0, .172), (-.257, 0, .600),
               (.257, 0, .600), (-.257, 0, .400), (.257, 0, .400)]
    groups = [[] for _ in sockets]
    for i, part in enumerate(rig.parts):
        x, _, z = rig.points[part].mean(axis=0)
        if abs(x) > .17:
            groups[2 + 2 * (z < .5) + (x > 0)].append(i)
        elif z < .32 or z > .70:
            groups[int(z < .32)].append(i)
    assert all(len(group) == 4 for group in groups)
    for i, pos in enumerate(sockets):
        rig.joint("Shard" + str(i), pos, "Body", rig.parts_mask(*groups[i]))
    rig.finish((0, -.155, .521))


def chronos(mesh):
    rig = CelestialSkin(mesh, (0, -.05))
    x, y, z = rig.points.T
    assert [len(g) for g in rig.parts[:3]] == [4946, 1982, 1177]
    rig.joint("Body", (0, 0, .469))
    rig.joint("Chest", (0, 0, .50), "Body", ramp(.479, .55, z))
    rig.joint("Head", (0, -.01, .674), "Chest", ramp(.654, .704, z))
    rig.joint("Halo", (0, .182, .722), "Chest", y > .15)
    rig.joint("Sun", (0, -.096, .598), "Chest", rig.parts_mask(37, 47, 48, *range(72, 80)))
    cloth = rig.parts_mask(10, 11, 14, 55, 56, 57, 68, 69, 80, 82, 84)
    rig.joint("Tabard", (0, -.04, .433), "Body", cloth * ramp(.43, .27, z))

    # The three deltoids meet on one surface. Separate their fans above
    # the armpit before feathering shoulder weights into the breastplate.
    arms = rig.parts_mask(1, 2, 5, 6, 7, 8, 9, 16, 22, 23, 24, 53, 54)
    rows = [
        [(.119, .039, .642), (.244, .045, .680), (.337, .015, .751), (.391, 0, .791)],
        [(.122, 0, .614), (.229, .017, .576), (.351, 0, .576), (.419, -.036, .572)],
        [(.108, .012, .574), (.183, 0, .513), (.263, -.044, .433), (.294, -.058, .355)],
    ]
    for tag, sign in SIDES:
        r = x * sign
        low = z < .563 - .34 * (r - .154)
        high = z > .627 + .04 * (r - .154)
        for i, fan in enumerate((high, ~high & ~low, low)):
            rig.arm(tag, sign, rows[i], arms * fan * ramp(.096, .183, r), .037, str(i))
        leg = (r > .075) & (z < .435) & ~arms & ~cloth
        skirt = .60 * cloth * ramp(.03, .12, r)
        rig.joint("Thigh" + tag, (.091 * sign, .018, .413), "Body", (leg + skirt) * ramp(.435, .258, z))
        rig.joint("Knee" + tag, (.132 * sign, -.034, .224), "Thigh" + tag, leg * ramp(.267, .174, z))
        rig.joint("Foot" + tag, (.16 * sign, .008, .074), "Knee" + tag, leg * ramp(.107, .05, z))
    rig.finish((0, -.110, .598), 6)


RIGS = {6: valkyrie, 8: tidecaller, 9: prism, 10: chronos}


def build(number, folder, output):
    source, = folder.glob(f"{number:02}-*/*.blend")
    bpy.ops.wm.open_mainfile(filepath=str(source.resolve()), load_ui=False, use_scripts=False)
    mesh, = bpy.context.scene.objects
    RIGS[number](mesh)
    bpy.ops.export_scene.fbx(
        filepath=str(output / f"{number:02}.fbx"), object_types={'ARMATURE', 'MESH'},
        axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=Path("Builds/Expansion/Models/Enemies"))
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    args.out.mkdir(exist_ok=True, parents=True)
    for key in RIGS:
        build(key, args.source, args.out.resolve())
