def inspect_v5_topology():
    """Audit the evaluated triangles in qa.geometry()'s geo cache. Read only.

    Boundary and non-manifold counts are disjoint: one incident triangle vs
    more than two. A repeated index cannot make its triangle count twice on
    the same edge. Coincident vertices are *not* welded for topology.
    Duplicate faces are copies after the first, ignoring winding and exact
    duplicate vertex positions. No distance-based merging is performed.
    """
    import numpy as np

    def counts(xyz, fs):
        # Work on one object at a time. Never sort or write into cache views.
        v = np.asarray(xyz, dtype=np.float64)
        f = np.asarray(fs, dtype=np.int64)
        a, b, c = np.sort(f, axis=1).T
        n = len(v)
        ab = a != b
        bc = b != c
        edges = np.concatenate(((a * n + b)[ab], (b * n + c)[bc],
                                (a * n + c)[ab & bc]))
        uses = np.unique(edges, return_counts=True)[1]

        # The world coordinates are metres. Twice-area <= 1e-14 m^2
        # catches collapsed triangles well below the smallest machined detail.
        p = v[f[:, 0]]
        normal = np.cross(v[f[:, 1]] - p, v[f[:, 2]] - p)
        area2_sq = np.einsum('ij,ij->i', normal, normal)
        collapsed = (area2_sq <= 1e-28) | ~np.isfinite(area2_sq)

        # Repeated positions can occur with different indices on split seams.
        # Canonicalize only for the face test, leaving the edge test untouched.
        position_id = np.unique(v, axis=0, return_inverse=True)[1].reshape(-1)
        keys = np.sort(position_id[f], axis=1)
        distinct = len(np.unique(keys, axis=0))
        return {
            'boundary_edges': int(np.count_nonzero(uses == 1)),
            'non_manifold_edges': int(np.count_nonzero(uses > 2)),
            'degenerate_triangles': int(np.count_nonzero(collapsed)),
            'duplicate_faces': len(f) - distinct,
        }

    issues = {}
    objects = triangles = 0
    totals = dict.fromkeys(('boundary_edges', 'non_manifold_edges',
                            'degenerate_triangles', 'duplicate_faces'), 0)
    for name, data in geo.items():
        link, part, xyz, fs = data[:4]
        if not isinstance(part, str) or not part.startswith('v5_'):
            continue
        objects += 1
        triangles += len(fs)
        result = counts(xyz, fs)
        if any(result.values()):
            issues[str(name)] = dict(part=part, link=str(link),
                                     triangles=len(fs), **result)
            for key, value in result.items():
                totals[key] += value
    print('v5 topology | objects', objects, '| triangles', triangles,
          '| affected objects', len(issues), '|', totals)
    return issues
