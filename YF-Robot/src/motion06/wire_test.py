"""Read-only validation of the eight evaluated YF sensor leads.

Call check(rig) after setting the desired frame or pose. No rendering, action
changes, pose changes or writes to disk. Linear errors are in millimetres.
"""
import numpy as np


_DIGITS = {'opposer': 'thumb', 'index': 'index', 'middle': 'middle', 'outer': 'outer'}
_CENTER_LIMIT = .03
_RADIUS_LIMIT = .01


def _apply(matrix, points):
    return points @ matrix[:3, :3].T + matrix[:3, 3]


def _rims(mesh):
    # The mantle of each round tube is a regular quad strip. Only its two
    # end rings have two incident mantle quads instead of four. Ignore caps
    # (triangles or ngons) and any duplicated cap vertices.
    xyz = np.empty(len(mesh.vertices)*3, dtype=np.float32)
    mesh.vertices.foreach_get('co', xyz)
    xyz = xyz.reshape(-1, 3).astype(np.float64)
    count = np.empty(len(mesh.polygons), dtype=np.int32)
    loops = np.empty(len(mesh.loops), dtype=np.int32)
    mesh.polygons.foreach_get('loop_total', count)
    mesh.loops.foreach_get('vertex_index', loops)
    quad = loops[np.repeat(count == 4, count)]
    boundary = xyz[np.bincount(quad, minlength=len(xyz)) == 2]
    if len(boundary) < 12:
        raise ValueError('Cannot identify both terminal rings of the quad strip')
    # These leads are long compared with their diameter. Cluster independently
    # of both bone targets so that a displaced ring still reports its true error.
    d0 = np.linalg.norm(boundary - boundary[0], axis=1)
    d1 = np.linalg.norm(boundary - boundary[d0.argmax()], axis=1)
    a, b = boundary[d0 < d1], boundary[d0 >= d1]
    if len(a) != len(b) or len(a) < 6:
        raise ValueError(f'Incomplete tube rims: {len(a)} and {len(b)} vertices')
    return a, b


def _measure(points, target, center, radius, name):
    # Transform the measured ring back to bind space to check its actual
    # radius independently of any nonuniform object or armature scale.
    expected = _apply(target, center)
    delta = points.mean(axis=0) - expected
    local = _apply(np.linalg.inv(target), points)
    radii = np.linalg.norm(local - local.mean(axis=0), axis=1)
    error = float(np.linalg.norm(delta)*1000.)
    radial = float(np.max(np.abs(radii - radius))*1000.)
    return dict(bone=name, points=len(points), error_mm=error,
                radial_error_mm=radial,
                ok=bool(error <= _CENTER_LIMIT and radial <= _RADIUS_LIMIT))


def _one(ob, digit, side, rig, evaluated, dg):
    hand = 'hand.' + side
    end = f'{digit}.{"02" if digit == "thumb" else "01"}.{side}'
    p = ob.data.splines[0].bezier_points
    hooks = [h for h in ob.modifiers if h.type == 'HOOK']
    targets = [h.subtarget for h in hooks]
    valid = (ob.parent_type == 'BONE' and ob.parent_bone == hand and
             targets == [f'{digit}.01.{side}', end] and
             all(h.object == rig and h.show_viewport and h.show_render for h in hooks)
             and abs(hooks[-1].strength-1.) < 1e-5)
    # Recompute both anchors from the authored parent and bind bone matrices.
    # Never substitute the Hook's own inverse for the reference transform.
    root = rig.data.bones[hand]
    tail = np.eye(4)
    tail[1, 3] = root.length
    bind = (np.asarray(root.matrix_local) @ tail @
            np.asarray(ob.matrix_parent_inverse) @ np.asarray(ob.matrix_basis))

    def anchor(name):
        return (np.asarray(evaluated.matrix_world) @ np.asarray(evaluated.pose.bones[name].matrix)
                @ np.linalg.inv(np.asarray(rig.data.bones[name].matrix_local)) @ bind)

    first, last = anchor(hand), anchor(end)
    ev = ob.evaluated_get(dg)
    mesh = ev.to_mesh()
    try:
        if mesh is None:
            raise ValueError('No evaluated mantle')
        a, b = [_apply(np.asarray(ev.matrix_world), q) for q in _rims(mesh)]
    finally:
        ev.to_mesh_clear()
    point = _apply(first, np.asarray(p[0].co))
    if np.linalg.norm(a.mean(axis=0)-point) > np.linalg.norm(b.mean(axis=0)-point):
        a, b = b, a
    r = ob.data.bevel_depth
    start = _measure(a, first, np.asarray(p[0].co), r*p[0].radius, hand)
    finish = _measure(b, last, np.asarray(p[-1].co), r*p[-1].radius, end)
    return dict(hooks=targets, hooks_ok=bool(valid), start=start, end=finish,
                ok=bool(valid and start['ok'] and finish['ok']))


def check(rig):
    """Return a JSON-ready record for the current evaluated frame."""
    import bpy
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    evaluated = rig.evaluated_get(dg)
    expected = {(s, d) for s in ('L', 'R') for d in _DIGITS.values()}
    wires, seen, errors = [], set(), []
    for ob in sorted(rig.children, key=lambda o: o.name):
        if ob.type != 'CURVE' or 'load sensor' not in ob.name.lower():
            continue
        digit = next((d for label, d in _DIGITS.items()
                      if label + ' load sensor' in ob.name.lower()), '')
        side = ob.parent_bone.rsplit('.', 1)[-1]
        row = dict(name=ob.name, digit=digit, side=side)
        try:
            if (side, digit) not in expected or (side, digit) in seen:
                raise ValueError('Unrecognized or duplicate lead')
            seen.add((side, digit))
            row.update(_one(ob, digit, side, rig, evaluated, dg))
            errors.extend(row[e]['error_mm'] for e in ('start', 'end'))
        except (ValueError, IndexError, KeyError, RuntimeError, np.linalg.LinAlgError) as exc:
            row.update(ok=False, error=str(exc))
        wires.append(row)
    missing = sorted(f'{d}.{s}' for s, d in expected-seen)
    return dict(ok=(len(wires) == 8 and not missing and all(w['ok'] for w in wires)),
                count=len(wires), endpoints=len(errors), missing=missing,
                max_error_mm=max(errors, default=None),
                center_limit_mm=_CENTER_LIMIT, radius_limit_mm=_RADIUS_LIMIT,
                wires=wires)

