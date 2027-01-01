"""Skin the eight YF sensor leads from their original Bezier control Hooks.

Pass the original Curve, the evaluated rest mesh's local vertex coordinates,
and (preferably) that mesh before triangulation. No scene or pose edits.
"""

from math import isfinite


def _hook_rows(ob, count):
    hand = ob.parent_bone
    hooks = [h for h in ob.modifiers if h.type == 'HOOK']
    if hand not in ('hand.L', 'hand.R') or len(hooks) != 2:
        raise ValueError(f'{ob.name}: expected two sensor Hooks on a palm')
    digit = hooks[0].subtarget.split('.')[0]
    end = '02' if digit == 'thumb' else '01'
    if (digit not in ('thumb', 'index', 'middle', 'outer') or
            [h.subtarget for h in hooks] !=
            [f'{digit}.01.{hand[-1]}', f'{digit}.{end}.{hand[-1]}'] or
            count != (6 if digit == 'thumb' else 7)):
        raise ValueError(f'{ob.name}: unrecognized lead attachment')
    # digits._wire assigns all three indices of each Bezier triple together.
    # Some Blender builds only expose vertex_indices_set, not the reader.
    layout = ((2, 3), (4, 5)) if digit == 'thumb' else ((3,), (4, 5, 6))
    rows = [{hand: 1.0} for _ in range(count)]
    for h, expected in zip(hooks, layout):
        raw = set(getattr(h, 'vertex_indices', ()))
        if raw and raw != {3*i+j for i in expected for j in range(3)}:
            raise ValueError(f'{ob.name}: changed Bezier Hook selection')
        strength = float(h.strength)
        if not 0.0 <= strength <= 1.0 or h.falloff_type != 'NONE':
            raise ValueError(f'{ob.name}: unsupported Hook falloff')
        for i in expected:
            row = {b: w*(1.0-strength) for b, w in rows[i].items()}
            row[h.subtarget] = row.get(h.subtarget, 0.) + strength
            rows[i] = {b: w for b, w in row.items() if w > 0}
    if rows[-1] != {hooks[-1].subtarget: 1.0}:
        raise ValueError(f'{ob.name}: loose terminal')
    return rows


def _d2(p, q):
    return sum((x-y)**2 for x, y in zip(p, q))


def _ring_indices(mesh, xyz, start, end, segments):
    # In a capped Bezier tube only the two terminal rings belong to two
    # mantle quads. Walk the mantle, ignoring triangles and duplicated caps.
    if mesh is None or len(mesh.vertices) != len(xyz):
        return None
    neighbors = [set() for _ in xyz]
    count = [0]*len(xyz)
    for face in mesh.polygons:
        if face.loop_total != 4:
            continue
        ids = tuple(face.vertices)
        for j, v in enumerate(ids):
            neighbors[v].update((ids[j-1], ids[(j+1) % 4]))
            count[v] += 1
    rims = [i for i, n in enumerate(count) if n == 2]
    layer = {i for i in rims if _d2(xyz[i], start) < _d2(xyz[i], end)}
    width = len(layer)
    if width < 6 or 2*width != len(rims):
        return None
    result = [-1]*len(xyz)
    step = 0
    while layer:
        if len(layer) != width:
            return None
        for i in layer:
            result[i] = step
        layer = {j for i in layer for j in neighbors[i] if result[j] < 0}
        step += 1
    last = step-1
    if last < segments or last % segments or any(result[i] not in (0, last) for i in rims):
        return None
    for i, u in enumerate(result):
        if u == -1:
            if count[i]:
                return None
            result[i] = 0 if _d2(xyz[i], start) < _d2(xyz[i], end) else last
    return result, last//segments


def _sample_indices(points, xyz, resolution):
    # Triangles-only fallback. Project to the actual sampled Bezier axis,
    # not the straight palm-to-socket chord, which misses the thumb bend.
    samples = []
    for a, b in zip(points, points[1:]):
        controls = (a.co, a.handle_right, b.handle_left, b.co)
        for i in range(resolution):
            t = i/resolution
            u = 1.-t
            basis = (u**3, 3*u*u*t, 3*u*t*t, t**3)
            samples.append(tuple(sum(v*w for v, w in zip(axis, basis))
                                 for axis in zip(*controls)))
    samples.append(tuple(points[-1].co))
    return [min(range(len(samples)), key=lambda j: _d2(p, samples[j]))
            for p in xyz], resolution


def lead_weights(ob, vertices, mesh=None):
    """Return one {bone_name: weight} per local mesh vertex, at most two bones."""
    xyz = vertices.tolist() if hasattr(vertices, 'tolist') else list(vertices)
    if not xyz or len(ob.data.splines) != 1:
        raise ValueError(f'{ob.name}: expected a single nonempty tube')
    points = list(ob.data.splines[0].bezier_points)
    rows = _hook_rows(ob, len(points))
    indices = _ring_indices(mesh, xyz, points[0].co, points[-1].co, len(points)-1)
    if indices is None:
        indices = _sample_indices(points, xyz, max(1, int(ob.data.resolution_u)))
    slots, resolution = indices
    table = []
    for left, right in zip(rows, rows[1:]):
        for j in range(resolution):
            t = j/resolution
            # Each knot and its adjacent handle share their Hook, so the
            # two Bernstein coefficients on the right add to 3t² - 2t³.
            r = t*t*(3.-2.*t)
            w = {k: (1.-r)*left.get(k, 0.) + r*right.get(k, 0.)
                 for k in dict.fromkeys((*left, *right))}
            w = {k: v for k, v in w.items() if v > 0.}
            if not 1 <= len(w) <= 2 or not isfinite(sum(w.values())) or abs(sum(w.values())-1.) > 1e-6:
                raise ValueError(f'{ob.name}: invalid lead skin weights {w}')
            table.append(w)
    table.append(rows[-1])
    return [table[j].copy() for j in slots]
