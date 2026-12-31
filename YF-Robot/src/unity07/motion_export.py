"""Read baked YF 06 Action curves without touching the scene or its clock.

Blender 5 entry: export_motion(rig, actions, out_dir). The receiving skeleton
has pivots at the bind heads, identity bind rotations and unit scale. An
attached mesh must therefore be centred on the matching head before playback.
"""
from io import BytesIO
from pathlib import Path
import re
import struct

import numpy as np


# Blender: +X left, -Y forward, +Z up. Unity: +X right, +Y up, +Z forward.
_SPACE = np.array(((-1., 0., 0.), (0., 0., 1.), (0., -1., 0.)))
_FACE = '["自动表情"]'
_CAMERA = '["审查机位"]'
_PLAYER = ('Idle Walk Run Backward CrouchIdle CrouchWalk JumpStart JumpLoop '
           'JumpLand Charging TorchIdle PickUp SpellEnter SpellExit Hit Dead '
           'Interact SitIdle Dance Roll GetUp').split()


def _string(out, name):
    data = name.encode('utf-8')
    out.write(struct.pack('<i', len(data)))
    out.write(data)


def _key(action):
    name = action.name
    number = name.split()[0]
    if re.fullmatch(r'P\d\d', number):
        state = action.get('player_state') or name.split()[1]
        if not 1 <= int(number[1:]) <= 21 or state != _PLAYER[int(number[1:])-1]:
            raise ValueError('Unexpected Player clip ' + name)
        return state
    # 02 originally has Motion06=Slide. Reserve Slide for in-place gameplay.
    if number in ('02', '03', '07'):
        return {'02': 'SlideTravel', '03': 'Slide', '07': 'Gesture'}[number]
    return action.get('Motion06') or name


def _skeleton(rig):
    bones, indices = [], {}

    def add(b):
        if b.name in indices:
            return
        if b.parent is not None:
            add(b.parent)
        indices[b.name] = len(bones)
        bones.append(b)

    for b in rig.data.bones:
        add(b)
    if len(bones) != 44 or bones[0].name != 'root':
        raise ValueError('Expected the 44-joint YF 06 rig')
    rest = np.array([np.asarray(b.matrix_local, dtype=float) for b in bones])
    if not np.isfinite(rest).all():
        raise ValueError('Non-finite bind transform')
    parent = [indices[b.parent.name] if b.parent else -1 for b in bones]
    if parent.count(-1) != 1:
        raise ValueError('Expected a single root')
    # Rigidity matters here. Remove round-off in the bind bases only.
    u, scale, vt = np.linalg.svd(rest[:, :3, :3])
    rot = u @ vt
    # Long leg chains in the saved rig accumulate 2.09e-5 of basis scale.
    if np.max(np.abs(scale - 1.)) > 3.e-5 or np.min(np.linalg.det(rot)) < .9999:
        raise ValueError('Non-rigid bind transform')
    base = rest[:, :3, 3].copy()
    base[1:] -= rest[parent[1:], :3, 3]
    return bones, parent, base @ _SPACE.T, _SPACE @ rot


def _tracks(action, names):
    bags = [bag for layer in action.layers for strip in layer.strips
            for bag in strip.channelbags]
    if len(bags) != 1:
        raise ValueError('Expected one baked channel bag in ' + action.name)
    curves, stamps = {}, []
    for fc in bags[0].fcurves:
        if fc.data_path == _CAMERA:
            continue
        key = (fc.data_path, fc.array_index)
        if key in curves or fc.mute or not len(fc.keyframe_points):
            raise ValueError('Unusable channel ' + str(key) + ' in ' + action.name)
        curves[key] = fc
        co = np.empty(2*len(fc.keyframe_points), dtype=np.float32)
        fc.keyframe_points.foreach_get('co', co)
        if not np.isfinite(co).all():
            raise ValueError('Nonfinite keys in ' + action.name)
        stamps.append(co[::2])
    if len(curves) != 4*len(names)+7:
        raise ValueError('Unexpected channel count in ' + action.name)
    lo, hi = map(float, action.frame_range)
    if lo != 1. or hi <= lo or not hi.is_integer():
        raise ValueError('Check frame range of ' + action.name)
    # Keep nonuniform high-density foot and landing keys from the actual bake.
    # A uniform 30 Hz pass would lose the subframe hinge and contact corrections.
    rate = 4 if _key(action) in ('Lock', 'Gesture') else 1
    stamps.append(lo + np.arange(int(hi-lo)*rate+1, dtype=np.float64)/rate)
    times = np.unique(np.concatenate(stamps))
    if times[0] != lo or times[-1] != hi:
        raise ValueError('Keys outside action bounds in ' + action.name)
    return curves, times


def _samples(action, bones, base, to_unity):
    names = [b.name for b in bones]
    curves, times = _tracks(action, names)
    count = len(times)
    sample_at = times.tolist()
    dtype = np.dtype([('time', '<f4'), ('face', '<i4'),
                      ('joints', '<f4', (len(bones), 7))], align=False)
    records = np.empty(count, dtype=dtype)
    records['time'] = (times-times[0])/30.
    if np.any(np.diff(records['time']) <= 0):
        raise ValueError('Timestamp precision loss in ' + action.name)

    def read(path, axis):
        fc = curves.pop((path, axis))
        return np.fromiter(map(fc.evaluate, sample_at), dtype=float, count=count)

    faces = read(_FACE, 0)
    if (not np.isfinite(faces).all() or np.min(faces) < .9999 or np.max(faces) > 18.0001
            or np.max(np.abs(faces-np.rint(faces))) > 1.e-4):
        raise ValueError('Non-discrete face index in ' + action.name)
    records['face'] = np.rint(faces)
    output = records['joints']
    output[:, :, :3] = base
    for i, name in enumerate(names):
        path = 'pose.bones["' + name + '"].'
        if name in ('root', 'hips'):
            loc = np.column_stack([read(path+'location', j) for j in range(3)])
            output[:, i, :3] = base[i] + loc @ to_unity[i].T
        # Actual local delta = R_bind * R_basis * R_bind^-1. A reflection
        # transforms the imaginary quaternion vector as det(C) * C * v.
        q = np.column_stack([read(path+'rotation_quaternion', j) for j in (1, 2, 3, 0)])
        q[:, :3] = -q[:, :3] @ to_unity[i].T
        norm = np.linalg.norm(q, axis=1)
        if np.any(norm < 1.e-7):
            raise ValueError('Zero quaternion at ' + action.name + '/' + name)
        q /= norm[:, None]
        # Preserve winding on Roll, where the first and last orientations
        # can be equivalent even though their quaternion signs are opposite.
        dots = np.einsum('ij,ij->i', q[:-1], q[1:])
        signs = np.cumprod(np.where(dots < 0., -1., 1.))
        q[1:] *= signs[:, None]
        output[:, i, 3:] = q
    if curves or not np.isfinite(output).all():
        raise ValueError('Incomplete rigid motion in ' + action.name)
    return records


def export_motion(rig, actions, out_dir):
    """Write a little-endian YFM1 buffer only after all 33 takes validate."""
    actions = sorted(actions, key=lambda a: a.name)
    keys = [_key(a) for a in actions]
    if len(keys) != 33 or len(set(keys)) != 33:
        raise ValueError('Expected 33 distinct actions, received ' + str(keys))
    required = set(_PLAYER) | {'Gesture', 'Slide', 'SlideTravel', 'Lock'}
    if required.difference(keys):
        raise ValueError('Missing clips ' + str(required.difference(keys)))
    bones, parent, base, to_unity = _skeleton(rig)
    buf = BytesIO()
    buf.write(struct.pack('<4si', b'YFM1', len(bones)))
    for i, b in enumerate(bones):
        _string(buf, b.name)
        buf.write(struct.pack('<i3f', parent[i], *base[i]))
    buf.write(struct.pack('<i', len(actions)))
    counts = {}
    for key, action in zip(keys, actions):
        data = _samples(action, bones, base, to_unity)
        _string(buf, key)
        buf.write(struct.pack('<fi', data['time'][-1], len(data)))
        buf.write(data.tobytes())
        counts[key] = len(data)
    path = Path(out_dir) / 'motion.bin'
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(buf.getbuffer())
    return {'path': str(path), 'bones': len(bones), 'clips': len(counts),
            'bytes': buf.tell(), 'samples': counts}
