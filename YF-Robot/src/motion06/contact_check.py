"""Read-only checks for the rigid YF armature. Run inside Blender.

Build a ContactCheck(rig) after reparenting the fingers. Rebuild it after
editing geometry or parenting. check() samples the current evaluated pose,
including cable Hooks. check(T) uses armature-space bind-to-pose transforms
for fast pose trials and omits independently animated/deformed parts.
No frame changes, object edits, file writes, or rendering.

check() reports triangle surface intersections. Counts are triangle pairs,
not penetration depths. Existing joint contacts stay visible. A static solid
wholly inside another without crossing its surface is outside this test.
"""
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _cc_transform(xyz, matrix):
    return xyz @ matrix[:3, :3].T + matrix[:3, 3]


def _cc_mesh(evaluated, to_arm):
    mesh = evaluated.to_mesh()
    try:
        if not mesh or not mesh.polygons:
            return None
        xyz = np.empty(3 * len(mesh.vertices), dtype=np.float32)
        mesh.vertices.foreach_get("co", xyz)
        mesh.calc_loop_triangles()
        triangles = np.empty(3 * len(mesh.loop_triangles), dtype=np.int32)
        mesh.loop_triangles.foreach_get("vertices", triangles)
        return _cc_transform(xyz.reshape(-1, 3), to_arm), triangles.reshape(-1, 3)
    finally:
        evaluated.to_mesh_clear()


class _CCSurface:
    def __init__(self, xyz, triangles):
        self.xyz, self.tri = xyz, triangles
        self.lo, self.hi = xyz.min(0), xyz.max(0)
        self._tree = self._edges = None

    @property
    def tree(self):
        if self._tree is None:
            self._tree = BVHTree.FromPolygons(self.xyz.tolist(), self.tri.tolist(),
                                              all_triangles=True)
        return self._tree

    @property
    def edges(self):
        if self._edges is None:
            edges = self.tri[:, [0, 1, 1, 2, 2, 0]].reshape(-1, 2)
            self._edges = self.xyz[np.unique(np.sort(edges, axis=1), axis=0)]
        return self._edges


def _cc_box_distance(a, b):
    return float(np.linalg.norm(np.maximum(0., np.maximum(a.lo-b.hi, b.lo-a.hi))))


def _cc_nearest(a, b, limit):
    """Closest points on disjoint triangle soups, or None above limit."""
    if _cc_box_distance(a, b) > limit:
        return None
    if a.tree.overlap(b.tree):
        return 0., None, None
    answer = None
    # Vertices projected onto opposite triangles, including their boundaries.
    for src, dst, reverse in ((a, b, False), (b, a, True)):
        for point in src.xyz:
            nearest, _, _, dist = dst.tree.find_nearest(Vector(point), limit + 1e-6)
            if nearest is not None and dist < limit:
                limit = float(dist)
                p, q = point, np.asarray(nearest)
                answer = (limit, q, p) if reverse else (limit, p, q)

    # Interior edge-edge minima can be smaller than both vertex projections.
    # Parallel edges also have a minimizer at an endpoint, handled above.
    def edges_in_range(src, dst):
        edges = src.edges
        lo, hi = edges.min(axis=1), edges.max(axis=1)
        mask = np.all((lo <= dst.hi+limit) & (hi >= dst.lo-limit), axis=1)
        return edges[mask], lo[mask], hi[mask]

    x, xl, xh = edges_in_range(a, b)
    y, yl, yh = edges_in_range(b, a)
    for start in range(0, len(x), 48):
        end = start + 48
        i, j = np.nonzero(np.all((xl[start:end, None] <= yh + limit) &
                                 (xh[start:end, None] >= yl - limit), axis=2))
        if not len(i):
            continue
        p, q = x[i + start, 0], y[j, 0]
        u, v, w = x[i + start, 1] - p, y[j, 1] - q, p - q
        def dot(m, n):
            return np.einsum('ij,ij->i', m, n)
        uu, uv, vv, uw, vw = dot(u,u), dot(u,v), dot(v,v), dot(u,w), dot(v,w)
        det = uu * vv - uv * uv
        s, t = uv*vw - vv*uw, uu*vw - uv*uw
        ok = (det > 1e-13*uu*vv) & (s>0) & (s<det) & (t>0) & (t<det)
        if np.any(ok):
            pa = p[ok] + u[ok]*(s[ok]/det[ok])[:, None]
            pb = q[ok] + v[ok]*(t[ok]/det[ok])[:, None]
            d = np.linalg.norm(pa-pb, axis=1)
            k = d.argmin()
            if d[k] < limit:
                limit = float(d[k])
                answer = limit, pa[k], pb[k]
    return answer


class ContactCheck:
    """Evaluate a single rig without relying on historical 'link' labels."""

    def __init__(self, rig):
        self.rig = rig
        self.parent = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}
        self.inverse = {b.name: np.linalg.inv(np.asarray(b.matrix_local)) for b in rig.data.bones}
        self.side = {}
        for bone in self.parent:
            key = bone
            while key and key not in ('hand.L', 'hand.R'):
                key = self.parent[key]
            self.side[bone] = key[-1] if key else None
        self.bind, self.bone, self.dynamic = {}, {}, []
        self._groups, self._baseline, self._reference = {}, {}, {}
        self.last = {}
        dg, inv, pose = self._current()
        named = {}
        for ob in sorted(bpy.context.scene.objects, key=lambda o: o.name):
            if ob.parent != rig or ob.parent_type != 'BONE':
                continue
            if ob.type not in ('MESH', 'CURVE', 'SURFACE', 'FONT'):
                continue
            name, bone = ob.name, ob.parent_bone
            self.bone[name] = bone
            if (ob.animation_data or getattr(ob.data, 'shape_keys', None) or
                    any(m.type in ('HOOK', 'ARMATURE', 'NODES') for m in ob.modifiers)):
                self.dynamic.append(ob)
                continue
            ev = ob.evaluated_get(dg)
            data = _cc_mesh(ev, np.linalg.inv(pose[bone]) @ inv @ np.asarray(ev.matrix_world))
            if data is not None:
                self.bind[name] = data
                named.setdefault(bone, []).append(name)
        for bone, names in named.items():
            lo = np.array([self.bind[n][0].min(0) for n in names])
            hi = np.array([self.bind[n][0].max(0) for n in names])
            self._groups[bone] = names, (lo+hi)*.5, (hi-lo)*.5
        for key in ('hand.L', 'hand.R'):
            if key not in self._groups:
                raise ValueError("Missing bone-parented YF meshes on " + key)

    def _current(self):
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get()
        ev = self.rig.evaluated_get(dg)
        world = np.asarray(ev.matrix_world)
        return dg, np.linalg.inv(world), {
            b.name: np.asarray(b.matrix) @ self.inverse[b.name] for b in ev.pose.bones
        }

    def _pose(self, T):
        if T is None:
            return self._current()
        missing = self._groups.keys() - T.keys()
        if missing:
            raise KeyError("Missing bind-to-pose transforms: " + ', '.join(sorted(missing)))
        return None, np.linalg.inv(np.asarray(self.rig.matrix_world)), {
            k: np.asarray(T[k]) for k in self._groups
        }

    def _kind(self, a, b):
        x, y = self.side[a], self.side[b]
        if x and y:
            return 'cross' if x != y else 'internal'
        if x or y:
            return 'wrist' if (b if x else a) == 'fore.' + (x or y) else 'body'
        return 'other'

    def _rest_count(self, a, b):
        if a not in self.bind or b not in self.bind:
            return None
        key = tuple(sorted((a,b)))
        if key not in self._baseline:
            x, y = _CCSurface(*self.bind[a]), _CCSurface(*self.bind[b])
            self._baseline[key] = 0 if _cc_box_distance(x, y) > 1e-6 else len(x.tree.overlap(y.tree))
        return self._baseline[key]

    def mark_reference(self, scope='hands'):
        """Call at an authored neutral pose to include the Hook contacts."""
        rows = self.check(scope=scope)
        self._reference = {tuple(sorted((r['a'], r['b']))): r['count'] for r in rows}
        return rows

    def check(self, T=None, scope='hands', ignore_bones=(), ignore_parts=()):
        """Return mesh-pair hits as JSON-ready dictionaries.

        'hands' covers each hand and its descendants against all other bones.
        'all' additionally checks the rest of the body. Other choices restrict
        hits to one category. Ignore lists contain unordered pairs of names.
        Static parts on the same bone are skipped since they move as one.
        """
        if scope not in ('hands', 'all', 'cross', 'internal', 'wrist', 'body', 'other'):
            raise ValueError(scope)
        dg, inv, pose = self._pose(T)
        excluded = {frozenset(pair) for pair in ignore_bones}
        skipped = {frozenset(pair) for pair in ignore_parts}
        groups, surfaces, rows = [], {}, []

        def group(bone, names, lo, hi, live=False):
            groups.append((bone, names, lo, hi, live, lo.min(0), hi.max(0)))

        for bone, (names, centers, half) in self._groups.items():
            if scope in ('cross', 'internal') and not self.side[bone]:
                continue
            matrix = pose[bone]
            mid = _cc_transform(centers, matrix)
            extent = half @ np.abs(matrix[:3, :3].T) + 5e-7
            group(bone, names, mid-extent, mid+extent)
        if dg is not None:
            for ob in self.dynamic:
                bone = self.bone[ob.name]
                if scope in ('cross', 'internal') and not self.side[bone]:
                    continue
                ev = ob.evaluated_get(dg)
                data = _cc_mesh(ev, inv @ np.asarray(ev.matrix_world))
                if data is None:
                    continue
                surf = surfaces[ob.name] = _CCSurface(*data)
                group(bone, [ob.name], surf.lo[None, :] - 5e-7, surf.hi[None, :] + 5e-7, True)

        def surface(name):
            if name not in surfaces:
                xyz, tri = self.bind[name]
                surfaces[name] = _CCSurface(_cc_transform(xyz, pose[self.bone[name]]), tri)
            return surfaces[name]

        lows, highs = np.array([g[5] for g in groups]), np.array([g[6] for g in groups])
        candidates = np.triu(np.all(lows[:, None] <= highs, axis=2) &
                             np.all(highs[:, None] >= lows, axis=2), k=1)
        tested = 0
        for u, v in zip(*np.nonzero(candidates)):
            a, na, la, ha, live_a, _, _ = groups[u]
            b, nb, lb, hb, live_b, _, _ = groups[v]
            if a == b and not (self.side[a] and (live_a or live_b)):
                continue
            kind = self._kind(a, b)
            if scope == 'hands' and kind == 'other':
                continue
            if scope not in ('hands', 'all') and kind != scope:
                continue
            if frozenset((a,b)) in excluded:
                continue
            adjacent = self.parent[a] == b or self.parent[b] == a
            possible = np.all((la[:, None] <= hb) & (ha[:, None] >= lb), axis=2)
            for i, j in zip(*np.nonzero(possible)):
                n, m = na[i], nb[j]
                if frozenset((n,m)) in skipped:
                    continue
                x, y = surface(n), surface(m)
                if _cc_box_distance(x, y) > 1e-6:
                    continue
                tested += 1
                hits = x.tree.overlap(y.tree)
                if hits:
                    key = tuple(sorted((n,m)))
                    rows.append(dict(a=n, b=m, bone_a=a, bone_b=b, kind=kind,
                                     adjacent=adjacent, same_bone=a == b,
                                     count=len(hits), rest_count=self._rest_count(n, m),
                                     reference_count=self._reference.get(key, 0),
                                     face_a=int(hits[0][0]), face_b=int(hits[0][1])))
        self.last = dict(scope=scope, bvh_tests=tested, hits=len(rows),
                         rigid_parts=len(self.bind), dynamic_parts=len(self.dynamic),
                         omitted_dynamic=([o.name for o in self.dynamic] if dg is None else []))
        return rows

    def thumb_gap(self, T=None, pads_only=False, tips_only=False):
        """Minimum L/R thumb surface distance, excluding leads, in millimetres.

        Optional filters restrict to rubber contact pads and/or distal tips.
        A zero with overlap=True denotes triangle intersections, not a
        successful interlock. Coordinates are world-space millimetres.
        """
        _, inv, pose = self._pose(T)
        world = np.linalg.inv(inv)
        thumbs = {'L': {}, 'R': {}}
        for name, (xyz, tri) in self.bind.items():
            bone = self.bone[name]
            side = self.side[bone]
            if not side or ('opposer' not in name.lower() and not bone.lower().startswith('thumb.')):
                continue
            if 'sensor' in name.lower() or (pads_only and ' contact' not in name.lower()):
                continue
            if tips_only and ' tip' not in name.lower() and '.03.' not in bone:
                continue
            thumbs[side][name] = _CCSurface(_cc_transform(xyz, world @ pose[bone]), tri)
        if not all(thumbs.values()):
            raise ValueError("Missing L/R thumb meshes for the requested filter")
        best, result = 1e12, None
        pairs = sorted((_cc_box_distance(x, y), a, b)
                       for a, x in thumbs['L'].items() for b, y in thumbs['R'].items())
        for bound, a, b in pairs:
            if bound > best:
                break
            near = _cc_nearest(thumbs['L'][a], thumbs['R'][b], best)
            if near is None:
                continue
            best, p, q = near
            result = dict(a=a, b=b, bone_a=self.bone[a], bone_b=self.bone[b],
                          gap_mm=float(best*1000), overlap=p is None,
                          point_a_mm=None if p is None else (p*1000).tolist(),
                          point_b_mm=None if q is None else (q*1000).tolist())
            if p is None:
                break
        return result

