"""Articulate the existing four mechanical digits on each YF hand.

Run inside Blender on the v05 armature. install() does not touch actions.
pose() writes local quaternions only. The caller owns key timing and interpolation.
curls = (opposing thumb, index, middle, outer) in [0,1]. Use rest() for the
original relaxed hand, whose castings are already slightly bent at the bind pose.
"""
import math
import re

import bmesh
import bpy
from mathutils import Matrix, Quaternion, Vector


# field/hand.py dimensions. Millimetres from wrist, dorsal / posterior / distal.
_TRACKS = {
    'thumb':  ((-3.5, -28, 61), (-15, -46, 95), (-27, -44, 124), (-34, -27, 140)),
    'index':  ((10, -29, 106), (11, -29, 153), (0, -29, 189), (-24, -29, 215)),
    'middle': ((12, 2, 109), (10, 2, 159), (-5, 2, 197), (-36, 2, 223)),
    'outer':  ((9, 33, 102), (5, 33, 146), (-12, 33, 180), (-36, 33, 198)),
}
_LABELS = {'Opposer': 'thumb', 'Index': 'index', 'Middle': 'middle', 'Outer': 'outer'}
_TERMINALS = {'thumb': (-23, -53, 113), 'index': (23.2, -29, 128),
              'middle': (25.2, 2, 131), 'outer': (22.2, 33, 124)}
_FLEX = {'index': (63., 130., 182.), 'middle': (64., 132., 185.),
         'outer': (65., 135., 190.)}
_SIGN = {'L': 1, 'R': -1}
_FITTINGS = ('Hollow pin retainers', 'Sensor compression seals', 'Sensor line sockets')
_VERSION = 'YF/06 four digits'


def _bone(digit, joint, side):
    return f'{digit}.{joint:02d}.{side}'


def names(side=None):
    return tuple(_bone(d, i, s) for s in (_SIGN if side is None else (side,))
                 for d in _TRACKS for i in (1, 2, 3))


def _axis(digit, s):
    if digit == 'thumb':
        return Vector((s*.92, .06, -.38)).normalized()
    return Vector((0., 1., 0.))


def _point(wrist, s, xyz):
    x, y, z = xyz
    return wrist + Vector((s*x*.001, y*.001, -z*.001))


def _end(rig, name):
    b = rig.data.bones[name]
    return b.matrix_local @ Matrix.Translation((0., b.length, 0.))


def _reparent(rig, ob, target):
    # Parent inverses in this file are defined at the tail, not the bone origin.
    # No dependency on the currently displayed action or on the rig's world pose.
    inv = _end(rig, target).inverted() @ _end(rig, ob.parent_bone) @ ob.matrix_parent_inverse
    ob.parent_bone = target
    ob.matrix_parent_inverse = inv
    ob['link'] = target


def _shells(mesh, anchors):
    """Assign whole disconnected shells, never individual vertices of a rigid ring."""
    adjacency = [[] for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacency[a].append(b)
        adjacency[b].append(a)
    seen = set()
    groups = {k: set() for k in anchors}
    for start in range(len(adjacency)):
        if start in seen:
            continue
        stack = [start]
        shell = {start}
        while stack:
            current = stack.pop()
            for v in adjacency[current]:
                if v not in shell:
                    stack.append(v)
                    shell.add(v)
        seen.update(shell)
        center = sum((mesh.vertices[v].co for v in shell), Vector((0, 0, 0))) / len(shell)
        nearest = min(anchors, key=lambda k: (center - anchors[k]).length_squared)
        groups[nearest].update(shell)
    if not all(groups.values()):
        raise ValueError(f'{mesh.name}: incompatible fitting layout')
    return groups


def _split(rig, ob, groups):
    # Reuse one original object. Each extra piece gets only its own existing
    # islands from the batched trim mesh. No new finger geometry is generated.
    base = ob.name
    parts = [(ob, *next(iter(groups.items())))]
    for name, keep in list(groups.items())[1:]:
        part = ob.copy()
        part.data = ob.data.copy()
        for collection in ob.users_collection:
            collection.objects.link(part)
        parts.append((part, name, keep))
    for part, name, keep in parts:
        part.name = base + ' / ' + name
        m = bmesh.new()
        try:
            m.from_mesh(part.data)
            m.verts.index_update()
            drop = [v for v in m.verts if v.index not in keep]
            bmesh.ops.delete(m, geom=drop, context='VERTS')
            m.to_mesh(part.data)
        finally:
            m.free()
        part.data.update()
        _reparent(rig, part, name)


def _wire(rig, ob, digit, side):
    # Keep the first end attached to the palm. The sleeve and the final two
    # control points travel together. The intermediate point takes up the bend.
    bind = _end(rig, ob.parent_bone) @ ob.matrix_parent_inverse @ ob.matrix_basis
    def hook(joint, pts, weight):
        name = _bone(digit, joint, side)
        h = ob.modifiers.new('Sensor / ' + name, 'HOOK')
        h.object = rig
        h.subtarget = name
        h.matrix_inverse = rig.data.bones[name].matrix_local.inverted() @ bind
        h.falloff_type = 'NONE'
        h.strength = weight
        h.vertex_indices_set([p*3 + k for p in pts for k in range(3)])
    if digit == 'thumb':
        hook(1, (2, 3), 1.)
        hook(2, (4, 5), 1.)
    else:
        hook(1, (3,), .38)
        hook(1, (4, 5, 6), 1.)


def _inventory(rig, side):
    hand = 'hand.' + side
    wrist = rig.data.bones[hand].head_local.copy()
    s = _SIGN[side]
    joints = {_bone(d, i, side): _point(wrist, s, p) for d, track in _TRACKS.items()
              for i, p in enumerate(track[:3], 1)}
    sockets = {_bone(d, 2 if d == 'thumb' else 1, side): _point(wrist, s, p)
               for d, p in _TERMINALS.items()}
    rigid, trim, cables = [], [], []
    for ob in rig.children:
        if ob.parent_type != 'BONE' or ob.parent_bone != hand:
            continue
        label = re.sub(r'\.\d{3,}$', '', ob.name.split(' • ', 1)[-1])
        if label in _FITTINGS:
            anchors = joints if label == _FITTINGS[0] else sockets
            trim.append((ob, _shells(ob.data, anchors)))
            continue
        words = label.split()
        if len(words) < 2 or words[0] not in _LABELS:
            continue
        d = _LABELS[words[0]]
        if words[1:] == ['load', 'sensor']:
            points = ob.data.splines[0].bezier_points
            if len(points) != (6 if d == 'thumb' else 7):
                raise ValueError(f'{ob.name}: unexpected sensor point count')
            cables.append((ob, d))
        elif words[1] in ('knuckle', 'middle', 'tip'):
            i = ('knuckle', 'middle', 'tip').index(words[1]) + 1
            rigid.append((ob, _bone(d, i, side)))
    counts = [sum(n == k for _, n in rigid) for k in names(side)]
    if counts != [5, 4, 4] * 4 or len(trim) != 3 or len(cables) != 4:
        raise ValueError(f'{hand} not a v05 hand: {counts}, {len(trim)} trim, {len(cables)} leads')
    return wrist, rigid, trim, cables


def install(rig):
    """Install a three-hinge chain per digit, once, in the current YF scene."""
    if rig.type != 'ARMATURE' or bpy.context.mode != 'OBJECT':
        raise ValueError('Select the YF armature in Object Mode')
    found = set(names()).intersection(rig.data.bones.keys())
    if found:
        if len(found) == 24 and rig.get('digit_bind') == _VERSION:
            return names()
        raise ValueError('Pre-existing partial or unrelated finger rig')
    if rig.data.users > 1:
        raise ValueError('Armature data is shared. Use a single-user YF working copy.')
    plan = {side: _inventory(rig, side) for side in _SIGN}
    view = bpy.context.view_layer
    previous = view.objects.active
    selected = rig.select_get()
    try:
        view.objects.active = rig
        rig.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        try:
            edit = rig.data.edit_bones
            for side, s in _SIGN.items():
                wrist = plan[side][0]
                for digit, track in _TRACKS.items():
                    parent = edit['hand.' + side]
                    for i, (a, b) in enumerate(zip(track, track[1:]), 1):
                        joint = edit.new(_bone(digit, i, side))
                        joint.head = _point(wrist, s, a)
                        joint.tail = _point(wrist, s, b)
                        joint.parent = parent
                        joint.use_connect = i > 1
                        joint.align_roll(_axis(digit, s))
                        parent = joint
        finally:
            bpy.ops.object.mode_set(mode='OBJECT')
        for side, (_, rigid, trim, cables) in plan.items():
            for ob, target in rigid:
                _reparent(rig, ob, target)
            for ob, groups in trim:
                _split(rig, ob, groups)
            for ob, digit in cables:
                _wire(rig, ob, digit, side)
        rest(rig)
        rig['digit_bind'] = _VERSION
        view.update()
    finally:
        rig.select_set(selected)
        view.objects.active = previous
    return names()


def rest(rig, side=None):
    """Return to the untouched castings' bind pose, including their original arc."""
    for name in names(side):
        p = rig.pose.bones[name]
        p.rotation_mode = 'QUATERNION'
        p.rotation_quaternion = (1., 0., 0., 0.)


def _angles(curls):
    t, i, m, o = [min(1., max(0., float(f))) for f in curls]
    # The thumb closes across straight fingers. A closing index instead
    # carries it outboard, clear of the index contact shoe.
    u = min(1., max(0., (max(i, m*.65) - .08)/.34))
    u = u*u*(3.-2.*u)
    tuck = (-14. + 18.*t, -9. + 36.*t, -8. + 30.*t)
    side = (-23. - 3.*t, -11. + 15.*t, -10. + 16.*t)
    yield 'thumb', tuple(a + u*(b-a) for a, b in zip(tuck, side))
    for digit, f in zip(('index', 'middle', 'outer'), (i, m, o)):
        track = _TRACKS[digit]
        prev = 0.
        delta = []
        for a, b, stop in zip(track, track[1:], _FLEX[digit]):
            natural = math.degrees(math.atan2(a[0] - b[0], b[2] - a[2]))
            correction = stop*f - natural
            delta.append(correction - prev)
            prev = correction
        yield digit, delta


def rotations(rig, side, curls):
    """Map desired curl amounts to local bone rotations about real journal axes."""
    s = _SIGN[side]
    q = {}
    for d, angles in _angles(curls):
        axis = _axis(d, s)
        for j, angle in enumerate(angles, 1):
            key = _bone(d, j, side)
            local_axis = rig.data.bones[key].matrix_local.to_3x3().transposed() @ axis
            q[key] = Quaternion(local_axis, math.radians(s*angle))
    return q


def pose(rig, side, curls):
    """Pose one mechanical hand. No keyframes, dependencies, or timers are added."""
    values = rotations(rig, side, curls)
    for name, q in values.items():
        p = rig.pose.bones[name]
        p.rotation_mode = 'QUATERNION'
        p.rotation_quaternion = q
    return values

