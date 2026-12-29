def hip_sweep05():
    """Sweep evaluated thigh.L meshes against hips without changing the pose.

    Read the current rest-space geo and skel snapshots. Results are triangle
    surface intersections, keyed as "thigh object | hip object".
    """
    from math import cos, radians, sin
    from time import perf_counter
    import numpy as np
    from mathutils.bvhtree import BVHTree

    start = perf_counter()
    pivot = np.asarray(tuple(skel['thigh.L'][0]), dtype=float)

    def group(link):
        names = sorted(n for n, g in geo.items() if g[0] == link and len(g[3]))
        if not names:
            raise ValueError('hip_sweep05 needs evaluated geo for ' + link)
        lo = np.asarray([geo[n][4] for n in names], dtype=float)
        hi = np.asarray([geo[n][5] for n in names], dtype=float)
        new = np.array([str(geo[n][1]).startswith('v5_') for n in names])
        return names, lo, hi, new

    legs, low, high, new_leg = group('thigh.L')
    hips, hlow, hhigh, new_hip = group('hips')
    if not (new_leg.any() or new_hip.any()):
        raise ValueError('No v5_ hip or thigh.L meshes in geo. Refresh geo after assembly.')

    # X cannot change under this sweep. The tolerance only expands broad-phase
    # bounds for float32 rounding. BVH tests use actual triangles, no padding.
    tol = 5e-7
    allowed = (new_leg[:, None] | new_hip[None, :])
    allowed &= low[:, None, 0] <= hhigh[None, :, 0] + tol
    allowed &= high[:, None, 0] >= hlow[None, :, 0] - tol
    ii, jj = np.nonzero(allowed)
    center = (low + high)*.5 - pivot
    half = (high - low)*.5
    fixed, moving_faces, hits = {}, {}, {}
    tests = 0

    def fixed_tree(name):
        if name not in fixed:
            g = geo[name]
            fixed[name] = BVHTree.FromPolygons(
                g[2].tolist(), g[3].tolist(), all_triangles=True)
        return fixed[name]

    for degrees in range(-76, 25):
        a = radians(degrees)
        c, s = cos(a), sin(a)
        # Row-vector form of T(pivot) @ Rx(degrees) @ T(-pivot).
        rot = np.array(((1., 0., 0.), (0., c, s), (0., -s, c)))
        mid = center @ rot + pivot
        extent = half @ np.abs(rot) + tol
        mask = np.all((mid - extent)[ii] <= hhigh[jj], axis=1)
        mask &= np.all((mid + extent)[ii] >= hlow[jj], axis=1)
        active = {}
        for i, j in zip(ii[mask], jj[mask]):
            active.setdefault(legs[i], []).append(hips[j])
        for name, targets in active.items():
            g = geo[name]
            vertices = (g[2] - pivot) @ rot + pivot
            if name not in moving_faces:
                moving_faces[name] = g[3].tolist()
            tree = BVHTree.FromPolygons(
                vertices.tolist(), moving_faces[name], all_triangles=True)
            for target in targets:
                tests += 1
                if tree.overlap(fixed_tree(target)):
                    hits.setdefault(name + ' | ' + target, []).append(degrees)
            del tree  # Hold only one moving BVH, even across adjacent angles.

    print('Hip 05, thigh.L vs hips, -76..+24 (101 poses):',
          len(ii), 'X-compatible pairs,', len(fixed), 'fixed trees,',
          tests, 'BVH tests,', len(hits), 'intersecting pairs,',
          sum(map(len, hits.values())), 'pair-angles,',
          round(perf_counter()-start, 3), 's')
    for pair in sorted(hits)[:12]:
        angles = hits[pair]
        print(pair, len(angles), 'samples, first', angles[0], 'last', angles[-1])
    return hits

