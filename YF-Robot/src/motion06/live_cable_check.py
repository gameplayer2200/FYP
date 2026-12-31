"""Evaluate the animated half of a ContactCheck, with no scene edits.

    qa.mark_reference(scope='all')  # once at the known neutral pose
    live = LiveCableCheck(qa)
    rows = live.check()             # actual current frame, all dynamic parts
    new = [r for r in rows if not r['reference_count']]
    wire_rows = live.check(scope='cables')  # only pairs involving a sensor lead

Static-static pairs belong to BatchCheck. Curves are reevaluated every call,
including at repeated or nonconsecutive frames. Rigid triangles are cached in
bind space, so rebuild both checkers after reparenting or changing geometry.
Same-bone hand contacts (e.g. cable vs. palm) are included. Same-bone non-hand
pairs (e.g. the stacked LED display), self-intersection of a single object,
full containment without crossing surfaces, and between-sample contacts are
not tested. Sensor anchor checks remain the responsibility of wire_test.py.
"""
from collections import Counter
from time import perf_counter

import numpy as np
from mathutils.bvhtree import BVHTree


def _lc_boxes(lo, hi, low, high):
    return ((lo[..., 0] <= high[..., 0]) & (hi[..., 0] >= low[..., 0]) &
            (lo[..., 1] <= high[..., 1]) & (hi[..., 1] >= low[..., 1]) &
            (lo[..., 2] <= high[..., 2]) & (hi[..., 2] >= low[..., 2]))


def _lc_evaluated(ob, dg, inverse):
    ev = ob.evaluated_get(dg)
    data = ev.to_mesh()
    try:
        if data is None or not data.polygons:
            raise ValueError("No evaluated surface for dynamic part " + ob.name)
        xyz = np.empty(3*len(data.vertices), dtype=np.float32)
        data.vertices.foreach_get('co', xyz)
        data.calc_loop_triangles()
        faces = np.empty(3*len(data.loop_triangles), dtype=np.int32)
        data.loop_triangles.foreach_get('vertices', faces)
        m = inverse @ np.asarray(ev.matrix_world)
        vertices = xyz.reshape(-1, 3) @ m[:3,:3].T + m[:3,3]
        if not np.isfinite(vertices).all() or not len(faces):
            raise ValueError("Invalid evaluated geometry on " + ob.name)
        return vertices, faces.reshape(-1, 3)
    finally:
        ev.to_mesh_clear()


def _lc_tree(vertices, faces):
    return BVHTree.FromPolygons(vertices.tolist(), faces.tolist(), all_triangles=True)


class LiveCableCheck:
    def __init__(self, qa):
        self.qa = qa
        self.dynamic = list(qa.dynamic)
        self.leads = {o.name for o in self.dynamic
                      if 'load sensor' in o.name.lower() or
                      any(m.type == 'HOOK' for m in o.modifiers)}
        self._trees = {}
        self._groups, lows, highs = [], [], []
        for bone, (names, center, half) in qa._groups.items():
            low, high = center-half, center+half
            self._groups.append((bone, names, low, high))
            lows.append(low.min(0))
            highs.append(high.max(0))
        self._lows, self._highs = np.asarray(lows), np.asarray(highs)
        self.last, self._totals = {}, Counter()

    def _static(self, name):
        if name not in self._trees:
            self._trees[name] = _lc_tree(*self.qa.bind[name])
        return self._trees[name]

    def check(self, scope='all', ignore_bones=(), ignore_parts=(), skip_reference=False):
        """Return ContactCheck-style hit dictionaries for the evaluated frame.

        The optional exclusion applies to entire named pairs, not specific
        triangles. Keep skip_reference=False to inspect existing joints for
        changed contact counts. Use the caller's existing frame_set or pose.
        """
        if scope not in ('all','hands','cables','cross','internal','wrist','body','other'):
            raise ValueError(scope)
        if not self.dynamic or (scope=='cables' and not self.leads):
            raise ValueError("No matching dynamic geometry on this ContactCheck")
        start = perf_counter()
        qa = self.qa
        dg, inverse, pose = qa._current()
        exclude = {frozenset(pair) for pair in ignore_bones}
        skip = {frozenset(pair) for pair in ignore_parts}
        base = qa._reference

        def eligible(a, b, n, m):
            if a == b and not qa.side[a]:
                return False
            if scope == 'cables' and n not in self.leads and m not in self.leads:
                return False
            kind = qa._kind(a,b)
            if scope == 'hands' and kind == 'other':
                return False
            if scope not in ('all','hands','cables') and kind != scope:
                return False
            if exclude and frozenset((a,b)) in exclude:
                return False
            if skip and frozenset((n,m)) in skip:
                return False
            return not (skip_reference and tuple(sorted((n,m))) in base)

        rows = []
        count = Counter()
        def record(n, m, hits, indices=None):
            if not hits:
                return
            a, b = qa.bone[n], qa.bone[m]
            i, j = hits[0]
            if indices is not None:
                j = indices[j]
            rows.append(dict(a=n, b=m, bone_a=a, bone_b=b, kind=qa._kind(a,b),
                             adjacent=qa.parent[a]==b or qa.parent[b]==a, same_bone=a==b,
                             count=len(hits), rest_count=None,
                             reference_count=base.get(tuple(sorted((n,m))), 0),
                             face_a=int(i), face_b=int(j)))

        names = [o.name for o in self.dynamic]
        meshes = [_lc_evaluated(o,dg,inverse) for o in self.dynamic]
        lo = np.asarray([p.min(0) for p,_ in meshes])-5e-7
        hi = np.asarray([p.max(0) for p,_ in meshes])+5e-7
        # Dynamic-versus-dynamic. Include sensors vs. their siblings, and
        # sensors against the display even with scope='cables'.
        overlap = np.triu(_lc_boxes(lo[:,None],hi[:,None],lo,hi),1)
        live_trees = {}
        for i,j in zip(*np.nonzero(overlap)):
            n,m = names[i], names[j]
            if not eligible(qa.bone[n],qa.bone[m],n,m):
                continue
            for index in (i,j):
                if index not in live_trees:
                    live_trees[index] = _lc_tree(*meshes[index])
            count['moving_pairs'] += 1
            record(n,m,live_trees[i].overlap(live_trees[j]))

        # Transform each animated AABB into each rigid owner's bind frame.
        # A second test below uses the actual deformed vertices in that frame.
        bind = np.linalg.inv(np.asarray([pose[g[0]] for g in self._groups]))
        rt = bind[:,:3,:3].transpose(0,2,1)
        mid = ((lo+hi)*.5) @ rt + bind[:,None,:3,3]
        ext = ((hi-lo)*.5) @ np.abs(rt) + 5e-7
        possible = _lc_boxes(mid-ext,mid+ext,self._lows[:,None],self._highs[:,None])
        for u,v in zip(*np.nonzero(possible)):
            a,parts,lower,upper = self._groups[u]
            m = names[v]
            b = qa.bone[m]
            if (a==b and not qa.side[a]) or (scope=='cables' and m not in self.leads):
                continue
            ids = np.flatnonzero(_lc_boxes(lower,upper,mid[u,v]-ext[u,v],mid[u,v]+ext[u,v]))
            ids = [i for i in ids if eligible(a,b,parts[i],m)]
            if not ids:
                continue
            xyz,faces = meshes[v]
            points = xyz @ rt[u] + bind[u,:3,3]
            triangles = points[faces]
            left, right = triangles.min(1)-1e-6, triangles.max(1)+1e-6
            # Compute against actual tube walls. A palm plate inside the
            # overall AABB can still be far away from the curved sensor.
            ids = np.asarray(ids,dtype=np.int32)
            mask = _lc_boxes(left[:,None],right[:,None],lower[ids],upper[ids])
            ids = ids[mask.any(0)]
            if not len(ids):
                continue
            selected = np.flatnonzero(mask.any(1))
            if len(selected)*2 < len(faces):
                verts, mapped = np.unique(faces[selected].ravel(),return_inverse=True)
                probe = _lc_tree(points[verts], mapped.reshape(-1,3))
            else:
                probe = _lc_tree(points, faces[selected])
            for index in ids:
                name = parts[index]
                count['rigid_pairs'] += 1
                record(name, m, self._static(name).overlap(probe), selected)

        count.update(dict(poses=1, bvh_tests=count['moving_pairs']+count['rigid_pairs'],
                          hits=len(rows), new_hits=sum(not r['reference_count'] for r in rows),
                          seconds=perf_counter()-start))
        self.last = dict(count,scope=scope)
        self._totals.update(count)
        return rows

    def stats(self):
        return dict(self._totals, dynamic_parts=len(self.dynamic), leads=len(self.leads),
                    cached_rigid_parts=len(self._trees),
                    mean_ms=round(1000*self._totals['seconds']/max(1,self._totals['poses']),3))

