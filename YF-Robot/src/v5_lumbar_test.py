def lumbar_test05():
    """Read evaluated bind-space geo; return intersecting waist | hips pose triples.

    Angles are degrees, ordered (X pitch, Y roll, Z yaw). Only pairs with
    at least one v5_ part are eligible. This checks triangle surfaces at
    discrete poses without modifying the rig or any cached geometry.
    """
    from itertools import product
    from math import radians, sin, cos
    from time import perf_counter
    import numpy as np
    from mathutils.bvhtree import BVHTree

    started = perf_counter()
    pivot = np.array((0., 0., 1.130))
    pitch_range = range(-2, 20)
    rolls = (-2, 0, 2)
    yaws = (-4, 0, 4)

    def group(link):
        names = sorted(n for n, g in geo.items() if g[0] == link and len(g[3]))
        if not names:
            raise ValueError('lumbar_test05 needs evaluated geo for ' + link)
        lo = np.asarray([geo[n][4] for n in names], dtype=float)
        hi = np.asarray([geo[n][5] for n in names], dtype=float)
        new = np.array([str(geo[n][1]).startswith('v5_') for n in names])
        return names, lo, hi, new

    waist, low, high, new_waist = group('waist')
    hips, hlow, hhigh, new_hips = group('hips')
    ii, jj = np.nonzero(new_waist[:, None] | new_hips[None, :])
    if not len(ii):
        raise ValueError('No v5_ waist or hip parts in geo. Refresh the assembly snapshot.')

    center = (low + high)*.5 - pivot
    half = (high - low)*.5
    hip_low, hip_high = hlow[jj], hhigh[jj]
    fixed, moving, hits = {}, {}, {}
    tests = poses = 0

    def fixed_tree(name):
        if name not in fixed:
            g = geo[name]
            fixed[name] = BVHTree.FromPolygons(
                g[2].tolist(), g[3].tolist(), all_triangles=True)
        return fixed[name]

    for pitch, roll, yaw in product(pitch_range, rolls, yaws):
        poses += 1
        x, y, z = map(radians, (pitch, roll, yaw))
        cx, sx, cy, sy, cz, sz = cos(x), sin(x), cos(y), sin(y), cos(z), sin(z)
        # Row vectors: transpose of motion.py's Rz(yaw) @ Ry(roll) @ Rx(pitch).
        rx = np.array(((1., 0., 0.), (0., cx, sx), (0., -sx, cx)))
        ry = np.array(((cy, 0., -sy), (0., 1., 0.), (sy, 0., cy)))
        rz = np.array(((cz, sz, 0.), (-sz, cz, 0.), (0., 0., 1.)))
        rot = rx @ ry @ rz
        # Rotate the full bounding boxes around the lumbar pivot. The small
        # float tolerance applies only here, not to the triangle intersection.
        mid = center @ rot + pivot
        extent = half @ np.abs(rot) + 5e-7
        mask = np.all((mid - extent)[ii] <= hip_high, axis=1)
        mask &= np.all((mid + extent)[ii] >= hip_low, axis=1)
        active = {}
        for i, j in zip(ii[mask], jj[mask]):
            active.setdefault(waist[i], []).append(hips[j])

        for name, targets in active.items():
            if name not in moving:
                g = geo[name]
                moving[name] = (g[2] - pivot, g[3].tolist())
            local, faces = moving[name]
            vertices = local @ rot + pivot
            tree = BVHTree.FromPolygons(vertices.tolist(), faces, all_triangles=True)
            for target in targets:
                tests += 1
                if tree.overlap(fixed_tree(target)):
                    hits.setdefault(name + ' | ' + target, []).append((pitch, roll, yaw))
            del tree

    print('Lumbar 05, waist vs hips, pitch -2..19, roll', rolls, 'yaw', yaws,
          poses, 'poses,', len(ii), 'eligible pairs,', tests, 'BVH tests,',
          len(hits), 'intersecting pairs,', sum(map(len, hits.values())),
          'pair-poses,', round(perf_counter()-started, 3), 's')
    for pair in sorted(hits)[:12]:
        angles = hits[pair]
        print(pair, len(angles), 'samples, first', angles[0], 'last', angles[-1])
    return hits
