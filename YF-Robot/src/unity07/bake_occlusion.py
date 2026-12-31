"""Short-range vertex visibility for the YFG1 robot, in linear light.

Run bake_ao(folder) inside Blender. Reads geometry.bin, writes only ao.bin:
one unsigned byte per vertex of block 0, in existing order. 255 is unoccluded.
No scene, pose, material, renderer or dependency-graph access is needed.
"""
from pathlib import Path
import struct
import time
import numpy as np


def _yfao_read(root):
    with (root / 'geometry.bin').open('rb') as src:
        magic, count, block, nv, ni = struct.unpack('<4s4i', src.read(20))
        if (magic, count, block) != (b'YFG1', 19, 0) or not (0 < nv < 2000000 and 0 < ni <= nv * 24 and ni % 3 == 0):
            raise ValueError('Expected the YFG1 body followed by 18 independent LEDs')
        rows = np.fromfile(src, dtype='<f4', count=18 * nv).reshape(nv, 18)
        tris = np.fromfile(src, dtype='<i4', count=ni).reshape(-1, 3)
    if not np.isfinite(rows[:, :16]).all() or tris.min() < 0 or tris.max() >= nv:
        raise ValueError('Invalid body geometry')
    pos = np.ascontiguousarray(rows[:, :3])
    normals = np.ascontiguousarray(rows[:, 3:6])
    bones = rows.view('<i4')[:, 16].copy()
    if np.any(np.abs(np.linalg.norm(normals, axis=1) - 1.) > .001):
        raise ValueError('Expected unit split normals')
    # A moving lead must never project its rest silhouette onto moving bones.
    # The dark dot matrix sits only 0.17 mm above the display cover. Treat
    # these 2D marks as paint rather than thousands of miniature shadow casters.
    lit = np.any(rows[:, 11:14] > 1.e-6, axis=1)
    moving = rows[:, 14] < 1.
    matrix = (np.abs(pos[:, 2] - .16917) < 2.e-6) & (normals[:, 2] > .999)
    matrix &= np.max(np.abs(rows[:, 6:9] - np.array((.011, .026, .033), np.float32)), axis=1) < 2.e-5
    skip = lit | moving | matrix
    owner = bones[tris[:, 0]]
    keep = ((owner == bones[tris[:, 1]]) & (owner == bones[tris[:, 2]]) &
            ~skip[tris[:, 0]] & ~skip[tris[:, 1]] & ~skip[tris[:, 2]])
    info = dict(vertices=nv, emitters=int(lit.sum()), mixed=int(moving.sum()),
                display_dots=int(matrix.sum()), faces=int(keep.sum()))
    return pos, normals, tris[keep], owner[keep], skip, info


def _yfao_sphere():
    # Vertices and face centres of a regular icosahedron. Its dual adds 20
    # samples to the 12 vertices. Exact antipodal and left/right symmetry,
    # isotropic second moments and the same samples on every neighbouring face.
    phi = (1. + np.sqrt(5.)) * .5
    signs = (-1., 1.)
    rays = [(a, b, c) for a in signs for b in signs for c in signs]
    for a in signs:
        for b in signs:
            for x, y in ((a, b * phi), (a * phi, b / phi)):
                rays.extend(((0., x, y), (y, 0., x), (x, y, 0.)))
    d = np.asarray(rays, dtype=np.float64)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    c, s = np.cos(.217), np.sin(.217)
    d[:, 1:] = d[:, 1:] @ np.array(((c, s), (-s, c)))
    return d.astype(np.float32)


def _yfao_groups(p, n):
    # A bevel can have several different normals on the same position.
    # Share the visibility query but keep the individual shading hemispheres.
    key = np.rint(p * 1000000.).astype(np.int32)
    _, first, groups = np.unique(key.view('V12').ravel(),
                                 return_index=True, return_inverse=True)
    g = groups.ravel().astype(np.int32)
    m = len(first)
    avg = np.column_stack([np.bincount(g, weights=a, minlength=m) for a in n.T])
    avg /= np.maximum(np.linalg.norm(avg, axis=1, keepdims=True), 1.e-20)
    origin = p[first] + avg * .00012
    # Coincident opposite surfaces need two origins, each on its air side.
    separate = np.einsum('ij,ij->i', n, avg[g]) < .23
    if separate.any():
        extra = p[separate] + .00012 * n[separate]
        g[separate] = np.arange(m, m + len(extra))
        origin = np.vstack((origin, extra))
    return origin, g


def _yfao_smooth(p, n, triangles, ao):
    # Small bilateral pass in the original split-vertex topology. Avoid averaging
    # across seams, long triangles, unrelated shells or sharp contact gradients.
    total = np.zeros(len(p), dtype=np.float64)
    accum = np.zeros_like(total)
    for k in range(3):
        a, b = triangles[:, k], triangles[:, (k+1) % 3]
        delta = p[a] - p[b]
        same = np.maximum(0., (np.einsum('ij,ij->i', n[a], n[b]) - .68) / .32)
        dist = np.einsum('ij,ij->i', delta, delta)
        wt = same * same / (1. + dist / .006**2 + ((ao[a] - ao[b]) / .19)**2)
        for i, j in ((a, b), (b, a)):
            total += np.bincount(i, weights=wt, minlength=len(p))
            accum += np.bincount(i, weights=wt * ao[j], minlength=len(p))
    return ao + .34 * (accum - total * ao) / (.6 + total)


def _yfao_one(p, n, tri, rays):
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree

    tree = BVHTree.FromPolygons(p.tolist(), tri.tolist(), all_triangles=True)
    cast = tree.ray_cast
    source, group = _yfao_groups(p, n)
    origins = list(map(Vector, source.tolist()))
    nsrc = len(origins)
    numerator = np.zeros(len(p), dtype=np.float64)
    denominator = np.zeros_like(numerator)
    visible = np.zeros(nsrc, dtype=np.float32)
    # Small finger links get an 18 mm kernel, broad plates at most 46 mm.
    radius = float(np.clip(.21 * np.max(np.ptp(p, axis=0)), .018, .046))
    samples = 0
    for direction in rays:
        dot = np.einsum('ij,j->i', n, direction)
        selected = np.flatnonzero(dot > .025)
        if not len(selected):
            continue
        which = group[selected]
        unique = np.flatnonzero(np.bincount(which, minlength=nsrc)).tolist()
        ray = Vector(direction.tolist())
        distance = np.fromiter((cast(origins[i], ray, radius)[3] or radius
                                for i in unique), dtype=np.float32, count=len(unique))
        samples += len(unique)
        # Smooth finite support with strong contact falloff. No hard bands at
        # the trace radius and no dependence on global lighting or stance.
        x2 = np.minimum((distance / radius)**2, 1.)
        visible[unique] = (1. - x2)**2 / (1. + 5. * x2)
        weight = dot[selected]
        numerator[selected] += weight * visible[which]
        denominator[selected] += weight

    if np.any(denominator < 1.):
        raise ValueError('Invalid hemisphere sampling')
    ao = 1. - numerator / denominator
    ao = _yfao_smooth(p, n, tri, ao)
    # Keep an indirect bounce floor inside deep slots. Emission bypasses AO.
    return np.clip(.18 + .82 * ao, 0., 1.), samples, nsrc


def bake_ao(folder):
    """Compute body visibility in bind space and return JSON-ready diagnostics."""
    started = time.perf_counter()
    root = Path(folder)
    p, n, t, owner, protected, info = _yfao_read(root)
    rays = _yfao_sphere()
    ao = np.full(len(p), 255, dtype=np.uint8)
    calls = sources = groups = 0

    # A separate BVH per rigid link excludes opposite limbs, studio geometry,
    # and the transient shadow of one moving part across a sliding interface.
    for link in np.unique(owner):
        subset = t[owner == link]
        ids, local = np.unique(subset.ravel(), return_inverse=True)
        tri = local.reshape(-1, 3).astype(np.int32)
        result, count, positions = _yfao_one(p[ids], n[ids], tri, rays)
        if not np.isfinite(result).all():
            raise ArithmeticError(f'Invalid visibility on bone {link}')
        ao[ids] = np.rint(result * 255.).astype(np.uint8)
        groups += 1
        calls += count
        sources += positions

    if not np.all(ao[protected] == 255):
        raise ValueError('Emission, display or weighted leads were darkened')
    path = root / 'ao.bin'
    ao.tofile(str(path))
    if path.stat().st_size != len(p):
        raise IOError('AO stream is not one byte per body vertex')
    info.update(path=str(path), bytes=len(ao), bones=groups, origins=sources,
                rays=calls, directions=len(rays), mean=round(float(ao.mean())/255., 5),
                percentile_0_10_25_50_75_90_100=np.percentile(
                    ao, (0, 10, 25, 50, 75, 90, 100)).round(2).tolist(),
                seconds=round(time.perf_counter()-started, 3))
    return info
