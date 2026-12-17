"""Build the three runtime-driven creature skins from the expansion blends.

Run with Blender's Python from the project root. The source blends stay
untouched. The game stores materials and sampled joint transforms separately.
"""

import argparse
from pathlib import Path
from math import pi

import bpy
from mathutils import Matrix, Vector
import numpy as np


def ramp(a, b, value):
    t = np.clip((value - a) / (b - a), 0, 1)
    return t*t*(3 - 2*t)


def islands(edges, mask):
    """Find connected surfaces, optionally below a particular height."""
    parent = list(range(len(mask)))

    def root(v):
        while v != parent[v]:
            parent[v] = parent[parent[v]]
            v = parent[v]
        return v

    for v, w in edges[mask[edges].all(axis=1)]:
        parent[root(v)] = root(w)
    parts = {}
    for v in np.flatnonzero(mask):
        parts.setdefault(root(v), []).append(v)
    return sorted(parts.values(), key=len, reverse=True)


class Skin:
    def __init__(self, mesh):
        self.points = np.asarray([v.co[:] for v in mesh.vertices])
        self.edges = np.asarray([e.vertices[:] for e in mesh.edges])
        self.parts = islands(self.edges, np.ones(len(self.points), dtype=bool))
        self.joints = {}
        self.weights = {}

    def joint(self, name, xyz, parent=None):
        self.joints[name] = (xyz, parent)
        self.weights[name] = np.zeros(len(self.points))

    def transfer(self, dest, amount):
        for name, weight in self.weights.items():
            if name != dest:
                weight *= 1 - amount
        self.weights[dest] = amount

    def blend(self, passes):
        # Smooth only across adjoining faces. Spatial blurring would bind
        # the mane to the forelegs and the snake's neck to the back coils.
        a, b = self.edges.T
        a, b = np.r_[a, b], np.r_[b, a]
        degree = np.bincount(a)
        for weight in self.weights.values():
            for _ in range(passes):
                weight[:] = .35*weight + .65*np.bincount(a, weights=weight[b])/degree

    def bind(self, obj):
        values = np.array(list(self.weights.values())).T
        assert np.allclose(values.sum(axis=1), 1) and np.isfinite(values).all()
        # Use the same four weights on every platform.
        order = np.argpartition(values, -4, axis=1)
        np.put_along_axis(values, order[:, :-4], 0, axis=1)
        values[values < .001] = 0
        values /= values.sum(axis=1)[:, None]
        data = bpy.data.armatures.new('Creature')
        rig = bpy.data.objects.new('Creature', data)
        bpy.context.collection.objects.link(rig)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        for name, (pivot, parent) in self.joints.items():
            bone = data.edit_bones.new(name)
            bone.head = pivot
            bone.tail = Vector(pivot) + Vector((0, 0, .035))
            if parent:
                bone.parent = data.edit_bones[parent]
        bpy.ops.object.mode_set(mode='OBJECT')
        for name, weight in zip(self.joints, values.T):
            if name == 'Flare':
                continue
            assert weight.max() > .2, name
            group = obj.vertex_groups.new(name=name)
            rigid = np.flatnonzero(weight == 1).tolist()
            if rigid:
                group.add(rigid, 1, 'REPLACE')
            for v in np.flatnonzero((weight > 0) & (weight < 1)):
                group.add([int(v)], float(weight[v]), 'REPLACE')
        obj.parent = rig
        obj.modifiers.new('Skin', 'ARMATURE').object = rig
        assert all(1 <= len(v.groups) <= 4 and abs(sum(g.weight for g in v.groups)-1) < 1e-5
                   for v in obj.data.vertices)
        return rig


def lion(s):
    x, y, z = s.points.T
    s.joint('Torso', (-.047, .103, .302))
    s.joint('Chest', (-.039, -.06, .277), 'Torso')
    s.joint('Skull', (-.041, -.237, .39), 'Chest')
    s.joint('Flare', (-.009, -.482, .366), 'Skull')
    s.weights['Torso'][:] = 1
    s.transfer('Chest', ramp(.115, -.155, y))
    s.transfer('Skull', ramp(-.12, -.32, y) * ramp(.20, .394, z))
    # The cast sculpt has staggered hind paws and a deeply crouched stance.
    # Preserve this asymmetry when placing the hock between knee and paw.
    legs = [
        [(-.15, -.157, .318), (-.21, -.237, .155), (-.25, -.365, .061)],
        [(.105, -.143, .318), (.165, -.209, .155), (.232, -.345, .061)],
        [(-.13, .173, .317), (-.177, .094, .212), (-.21, .232, .132), (-.248, .18, .056)],
        [(.053, .156, .323), (.068, .107, .218), (.079, .30, .147), (.13, .31, .056)],
    ]
    # Isolate the legs by topology at a horizontal slice below the belly.
    parts = islands(s.edges, z < .208)
    for j, path in enumerate(legs):
        parent = 'Chest' if j < 2 else 'Torso'
        names = ['Hip', 'Knee', 'Paw'] if j < 2 else ['Hip', 'Knee', 'Hock', 'Paw']
        for name, point in zip(names, path):
            s.joint(name+str(j), point, parent)
            parent = name+str(j)
        key = min(parts, key=lambda part: np.linalg.norm(s.points[part].mean(axis=0) - path[-1]))
        assert len(key) > 500
        area = np.zeros(len(x))
        area[key] = 1
        # Transition from the isolated leg to the shoulder or haunch.
        u, v, _ = path[0]
        high = ramp(.165, .232, z)
        lobe = ramp(.16, .083, np.hypot(x-u, y-v)) * ramp(.38, .222, z)
        area = (1-high)*area + high*lobe
        s.transfer('Hip'+str(j), area)
        # Split the leg coverage without diluting the torso a second time.
        for a, b, pivot in zip(names, names[1:], path[1:]):
            width = .052 if b != 'Paw' else .028
            share = s.weights[a+str(j)] * ramp(pivot[2]+width, pivot[2]-width, z)
            s.weights[a+str(j)] -= share
            s.weights[b+str(j)] = share
    # The curled tail doubles back on itself. Follow the centre line of
    # the curl instead of assigning by distance from the hips.
    chain = np.array([(-.052,.235,.37), (-.033,.352,.303), (.008,.436,.306),
                      (.00,.48,.38), (-.042,.437,.478), (-.094,.399,.553)])
    tail = s.parts[1]
    for weight in s.weights.values():
        weight[tail] = 0
    d = np.linalg.norm(s.points[tail, None] - chain[None], axis=2)
    weights = np.exp(-(d/.067)**2)
    weights /= weights.sum(axis=1)[:, None]
    for j, p in enumerate(chain):
        s.joint('Tail'+str(j), p, 'Tail'+str(j-1) if j else 'Torso')
        s.weights['Tail'+str(j)][tail] = weights[:, j]
    s.blend(7)


def serpent(s):
    x, y, z = s.points.T
    s.joint('Torso', (-.19, .02, .102))
    s.joint('Spine', (-.135, -.122, .19), 'Torso')
    s.joint('Neck', (-.07, -.159, .395), 'Spine')
    s.joint('Crest', (-.108, -.103, .607), 'Neck')
    s.joint('Skull', (-.082, -.196, .769), 'Crest')
    s.joint('Flare', (-.037, -.437, .74), 'Skull')
    s.weights['Torso'][:] = 1
    s.transfer('Spine', ramp(.085,.293,z) * ramp(.20,-.08,y) * ramp(-.37,-.20,x))
    s.transfer('Neck', ramp(.278,.489,z))
    s.transfer('Crest', ramp(.505,.686,z))
    s.transfer('Skull', ramp(.651,.736,z)*ramp(-.13,-.269,y))
    for sign, name in [(-1, 'Hood0'), (1, 'Hood1')]:
        s.joint(name, (-.104+sign*.091, -.139, .61), 'Crest')
        s.transfer(name, ramp(.057,.194,(x+.104)*sign)*ramp(.44,.64,z)*ramp(-.28,-.187,y))
    s.joint('Tail0', (.024,-.362,.073), 'Torso')
    s.joint('Tail1', (.249,-.157,.09), 'Tail0')
    s.joint('Tail2', (.425,-.229,.086), 'Tail1')
    s.transfer('Tail0', ramp(-.08,.123,x)*ramp(.238,.16,z))
    s.transfer('Tail1', ramp(.155,.312,x)*ramp(.238,.16,z))
    s.transfer('Tail2', ramp(.36,.452,x)*ramp(.20,.159,z))
    s.blend(3)


def scarab(s):
    # The beetle is made of hard shell pieces. Weight each island rigidly
    # so that the gold knee caps stay circular and the feet keep their shape.
    s.joint('Torso', (0,.036,.18))
    s.joint('Shell', (0,-.169,.258), 'Torso')
    s.joint('Skull', (.012,-.176,.226), 'Torso')
    s.joint('Flare', (.014,-.368,.235), 'Skull')
    for j, sign in enumerate((-1,1)):
        s.joint('Mandible'+str(j), ((-.068,.092)[j], -.302,.167), 'Skull')
        s.joint('Feeler'+str(j), ((-.08,.102)[j], -.296,.184), 'Skull')
        paths = [
            [(.15,-.176,.159), (.249,-.237,.177), (.286,-.364,.043)],
            [(.202,-.061,.159), (.325,-.065,.207), (.423,-.074,.061)],
            [(.202,.133,.145), (.319,.166,.192), (.389,.225,.044)],
        ]
        for k, path in enumerate(paths):
            parent = 'Torso'
            for name, (x,y,z) in zip(('Hip','Knee','Paw'),path):
                key = name+str(2*k+j)
                s.joint(key, (x*sign,y,z), parent)
                parent = key
    for part in s.parts:
        x,y,z = s.points[part].mean(axis=0)
        side = int(x > 0)
        if z > .31 and y > -.16:
            joint = 'Shell'
        elif y < -.315 and z < .15 and abs(x) < .12:
            joint = 'Mandible'+str(side)
        elif y < -.30 and z < .20 and .12 < abs(x) < .21 and len(part) > 600:
            joint = 'Feeler'+str(side)
        elif y < -.20 and abs(x) < .12:
            joint = 'Skull'
        elif abs(x) > .12:
            k = 0 if y < -.123 else 1 if y < .03 else 2
            name = 'Paw' if z < .084 else 'Knee' if abs(x) > (.266,.35,.338)[k] else 'Hip'
            joint = name+str(2*k+side)
        else:
            joint = 'Torso'
        s.weights[joint][part] = 1


def build(number, folder, output):
    path, = folder.glob(f'{number:02d}-*/*.blend')
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()), load_ui=False, use_scripts=False)
    obj, = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    mesh = obj.data
    mesh.materials.clear()
    # The cat was sculpted in profile. Its long axis points to -X.
    turn = Matrix.Rotation(pi/2, 4, 'Z') if number == 1 else Matrix.Identity(4)
    mesh.transform(turn @ obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
    skin = Skin(mesh)
    assert abs(skin.points[:, 2].min()) < .001
    assert abs(np.ptp(skin.points, axis=0).max()-1) < .001
    {1:lion, 4:serpent, 5:scarab}[number](skin)
    rig = skin.bind(obj)
    output.mkdir(parents=True, exist_ok=True)
    path = (output / f'{number:02d}.fbx').resolve()
    bpy.ops.export_scene.fbx(filepath=str(path), object_types={'ARMATURE', 'MESH'},
        axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print(f'{path} • {len(mesh.vertices)} vertices • {len(rig.data.bones)} bones')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, default=Path('Builds/Expansion/Models/Enemies'))
    parser.add_argument('--out', type=Path, required=True)
    args = parser.parse_args()
    for number in (1,4,5):
        build(number, args.source, args.out)
