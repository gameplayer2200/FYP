"""Blender 5.3 YF -> YFG1. Read a neutral evaluated rig without changing scene data.

File header <4si, followed by 19 blocks <iii (id, vertex count, index count).
A vertex is <16f2i: position, normal, linear base RGB, metallic, smoothness,
linear emission RGB, first influence weight, zero, bone indices 0 and 1.
Each block ends in a flat <i4 triangle stream. Block 0 is the body, 1..18
are the independently switchable chest glyphs, all in their extended pose.
All positions are in metres in the model frame: -X, Z, -Y.
"""
import struct
import tempfile
from pathlib import Path
import numpy as np


_YFG_BASIS = np.array(((-1., 0., 0.), (0., 0., 1.), (0., -1., 0.)))
_YFG_ID = struct.Struct('<iii')


def _yfg_leads(folder):
    if callable(globals().get('lead_weights')):
        return globals()['lead_weights']
    paths = [Path(__file__).parent] if '__file__' in globals() else []
    paths += [folder]
    for root in paths:
        filename = root / 'lead_weights.py'
        if filename.is_file():
            ns = {'__file__': str(filename), '__name__': 'yf_leads'}
            exec(compile(filename.read_text(encoding='utf-8-sig'), str(filename), 'exec'), ns)
            return ns['lead_weights']
    raise FileNotFoundError('YF Motion 07 requires lead_weights.py')


def _yfg_material(mat, glyph):
    """Keep authored linear values. The original procedural grain uses these as its midpoint."""
    if mat is None:
        raise ValueError('Unassigned material slot')
    node = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if mat.node_tree else None

    def socket(key, fallback):
        port = node.inputs.get(key) if node else None
        return port.default_value if port is not None else fallback

    base = np.asarray(socket('Base Color', mat.diffuse_color)[:3], dtype=np.float64)
    metal = float(socket('Metallic', mat.metallic))
    rough = float(socket('Roughness', mat.roughness))
    emit = np.array(socket('Emission Color', (0., 0., 0.))[:3], dtype=np.float64)
    emit *= float(socket('Emission Strength', 1.))
    if glyph:
        if not np.any(emit > 0.):
            raise ValueError('Non-emissive glyph slot ' + mat.name)
        base = np.zeros(3)
        metal, rough = 0., 1.
    return np.asarray((*base, np.clip(metal, 0., 1.), 1. - np.clip(rough, 0., 1.), *emit), dtype='<f4')


def _yfg_get(seq, name, columns=1, dtype=np.int32):
    data = np.empty(len(seq) * columns, dtype=dtype)
    seq.foreach_get(name, data)
    return data if columns == 1 else data.reshape(-1, columns)


def _yfg_influences(ob, mesh, xyz, indices, lead_fn):
    """Convert per-surface-vertex influences to YFG1. Always put the larger one first."""
    rows = lead_fn(ob, xyz, mesh)
    if len(rows) != len(xyz):
        raise ValueError('Lead weight count does not match its evaluated vertices')
    w = np.empty(len(rows), dtype='<f4')
    b = np.empty((len(rows), 2), dtype='<i4')
    for i, row in enumerate(rows):
        if any(weight < -1.e-7 or not np.isfinite(weight) for weight in row.values()):
            raise ValueError('Invalid cable influence')
        active = sorted(((float(value), indices[key]) for key, value in row.items()
                         if value > 1.e-8), reverse=True)
        if not 1 <= len(active) <= 2:
            raise ValueError('Expected one or two cable bones')
        total = sum(x for x, _ in active)
        if abs(total - 1.) > 1.e-4:
            raise ValueError('Cable weights are not normalized')
        w[i] = active[0][0] / total
        b[i, 0], b[i, 1] = active[0][1], active[-1][1]
    return w, b


def _yfg_geometry(ob, ev, mesh, arm_inv, indices, materials, glyph, lead_fn):
    mesh.calc_loop_triangles()
    if not len(mesh.loop_triangles):
        raise ValueError('No evaluated triangles')
    transform = arm_inv @ np.asarray(ev.matrix_world, dtype=np.float64)
    if glyph:
        # The expression driver retracts all but one glyph along its parent's
        # local +Y by 9 mm. Remove only that offset in the export matrix.
        parent = transform @ np.linalg.inv(np.asarray(ev.matrix_basis, dtype=np.float64))
        transform[:3, 3] -= parent[:3, 1] * float(ev.location.y)
    matrix = _YFG_BASIS @ transform[:3, :]
    linear = matrix[:, :3]
    determinant = np.linalg.det(linear)
    if abs(determinant) < 1.e-10 or not np.isfinite(matrix).all():
        raise ValueError('Invalid object transform')

    xyz = _yfg_get(mesh.vertices, 'co', 3, np.float32)
    vi = _yfg_get(mesh.loops, 'vertex_index')
    tri = _yfg_get(mesh.loop_triangles, 'loops', 3)
    poly = _yfg_get(mesh.loop_triangles, 'polygon_index')
    mi = _yfg_get(mesh.polygons, 'material_index')[poly]
    lmat = np.zeros(len(vi), dtype=np.int32)
    lmat[tri] = mi[:, None]
    if not len(mesh.materials) or mi.min() < 0 or mi.max() >= len(mesh.materials):
        raise ValueError('Missing material in evaluated mesh')
    palette = np.empty((len(mesh.materials), 8), dtype='<f4')
    for slot in np.unique(mi):
        mat = mesh.materials[int(slot)]
        tag = (mat.name_full, bool(glyph))
        if tag not in materials:
            materials[tag] = _yfg_material(mat, glyph)
        palette[slot] = materials[tag]

    # Blender stores the post-bevel weighted normals per face corner. Splitting
    # by source vertex alone would smooth the edge of each machined plate.
    try:
        normals = _yfg_get(mesh.corner_normals, 'vector', 3, np.float32)
    except (AttributeError, RuntimeError, TypeError):
        normals = _yfg_get(mesh.loops, 'normal', 3, np.float32)
    if len(normals) != len(vi):
        raise ValueError('Missing split corner normals')
    bad = np.einsum('ij,ij->i', normals, normals) < 1.e-10
    if np.any(bad):
        face = _yfg_get(mesh.polygons, 'normal', 3, np.float32)
        affected = np.nonzero(bad[tri].any(axis=1))[0]
        for j in affected:
            badcorner = tri[j][bad[tri[j]]]
            normals[badcorner] = face[poly[j]]

    # Only the deduplication key is rounded, never output position or normal.
    # Group per object to retain all rigid seams and bound transient memory.
    key = np.empty((len(vi), 5), dtype=np.int32)
    key[:, 0], key[:, 1] = vi, lmat
    key[:, 2:5] = np.rint(normals * 1000000.).astype(np.int32)
    _, keep, inverse = np.unique(key.view('V20').ravel(), return_index=True, return_inverse=True)
    faces = inverse.reshape(-1)[tri].astype('<i4', copy=False)
    if determinant < 0:
        faces[:, [1, 2]] = faces[:, [2, 1]]
    src = vi[keep]
    vertices = np.zeros((len(keep), 18), dtype='<f4')
    vertices[:, :3] = xyz[src] @ linear.T + matrix[:, 3]
    # Row-vector form of the inverse-transpose normal transform.
    n = normals[keep] @ np.linalg.inv(linear)
    lengths = np.linalg.norm(n, axis=1)
    if np.any(lengths < 1.e-10):
        # A collapsed bevel corner has no unique normal. Use its adjacent
        # evaluated triangle if one exists and discard wholly collapsed faces.
        need = lengths < 1.e-10
        p = vertices[:, :3].astype(np.float64)
        for ids in faces[need[faces].any(axis=1)]:
            a, b, c = p[ids]
            fn = np.cross(b - a, c - a)
            if fn @ fn > 1.e-30:
                n[ids[need[ids]]] = fn / np.linalg.norm(fn)
                need[ids] = False
        n[need] = (0., 1., 0.)
        lengths = np.linalg.norm(n, axis=1)
    vertices[:, 3:6] = n / lengths[:, None]
    vertices[:, 6:14] = palette[lmat[keep]]
    bone_cols = vertices.view('<i4')[:, 16:18]
    is_lead = (ob.type == 'CURVE' and 'load sensor' in ob.name.lower())
    if is_lead:
        weights, bones = _yfg_influences(ob, mesh, xyz, indices, lead_fn)
        vertices[:, 14], bone_cols[:] = weights[src], bones[src]
    else:
        vertices[:, 14] = 1.
        bone_cols[:] = indices[ob.parent_bone]

    if not np.isfinite(vertices[:, :16]).all():
        raise ValueError('Nonfinite vertex attributes')
    p = vertices[:, :3]
    a, b, c = (p[faces[:, i]] for i in range(3))
    areas = np.cross(b - a, c - a)
    alive = np.einsum('ij,ij->i', areas, areas) > 1.e-30
    dropped = len(faces) - int(alive.sum())
    if dropped:
        faces = faces[alive]
    if not len(faces):
        raise ValueError('No non-degenerate triangles')
    return vertices, faces, dropped, int(is_lead)


def _yfg_block(stream, number, objects, dg, arm_inv, indices, materials, lead_fn, directory):
    """Interleave vertex attributes but defer indices until all block vertices are written."""
    start = stream.tell()
    stream.write(_YFG_ID.pack(number, 0, 0))
    nv = ni = dropped = leads = 0
    low = np.full(3, np.inf)
    high = -low.copy()
    # Keep at most a few MiB of deferred indices in RAM. The spool lives
    # next to the output so no geometry temp files go to the system drive.
    with tempfile.SpooledTemporaryFile(max_size=4 << 20, mode='w+b', dir=str(directory)) as pending:
        for ob in objects:
            ev = ob.evaluated_get(dg)
            mesh = ev.to_mesh()
            try:
                if mesh is None:
                    raise ValueError('No surface')
                rows, faces, nd, cable = _yfg_geometry(
                    ob, ev, mesh, arm_inv, indices, materials, number, lead_fn)
            except Exception as exc:
                raise RuntimeError(f'YFG1, {ob.name}: {exc}') from exc
            finally:
                ev.to_mesh_clear()
            if nv + len(rows) >= 2**31 or ni + faces.size >= 2**31:
                raise OverflowError('Geometry exceeds int32 bounds')
            low = np.minimum(low, rows[:, :3].min(axis=0))
            high = np.maximum(high, rows[:, :3].max(axis=0))
            stream.write(memoryview(rows).cast('B'))
            faces += nv
            pending.write(memoryview(np.ascontiguousarray(faces)).cast('B'))
            nv += len(rows)
            ni += int(faces.size)
            dropped += nd
            leads += cable
            del rows, faces
        if not nv or not ni or pending.tell() != ni * 4:
            raise ValueError(f'Empty or invalid YFG1 block {number}')
        pending.seek(0)
        while True:
            data = pending.read(1 << 20)
            if not data:
                break
            stream.write(data)
    end = stream.tell()
    if end - start != 12 + nv * 72 + ni * 4:
        raise ValueError('YFG1 block byte count mismatch')
    stream.seek(start)
    stream.write(_YFG_ID.pack(number, nv, ni))
    stream.seek(end)
    return dict(id=number, objects=len(objects), vertices=nv, indices=ni, triangles=ni // 3,
                leads=leads, degenerate_removed=dropped, min=low.tolist(), max=high.tolist())


def export_geometry(rig, scene, out_dir, bone_names):
    """Read-only Blender entry point. The caller has already set the rig to neutral."""
    import bpy
    if bpy.context.scene != scene or rig.type != 'ARMATURE':
        raise ValueError('Expected the active robot scene and its armature')
    names = tuple(bone_names)
    indices = {name: i for i, name in enumerate(names)}
    if not names or len(indices) != len(names):
        raise ValueError('Expected a nonempty unique bone order')
    folder = Path(out_dir)
    folder.mkdir(parents=True, exist_ok=True)
    target = folder / 'geometry.bin'
    lead_fn = _yfg_leads(folder)
    dg = bpy.context.evaluated_depsgraph_get()
    arm = rig.evaluated_get(dg)
    arm_inv = np.linalg.inv(np.asarray(arm.matrix_world, dtype=np.float64))
    for bone in arm.pose.bones:
        if bone.name not in indices:
            raise KeyError('Missing bone ' + bone.name)
        error = np.max(np.abs(np.asarray(bone.matrix) - np.asarray(rig.data.bones[bone.name].matrix_local)))
        if error > .0001:
            raise ValueError(f'Expected neutral pose, {bone.name} delta={error:.6f}')
    blocks = [[] for _ in range(19)]
    for ob in sorted(scene.objects, key=lambda item: item.name):
        if ob.parent != rig or ob.parent_type != 'BONE' or ob.type not in ('MESH', 'CURVE', 'SURFACE', 'FONT'):
            continue
        if ob.parent_bone not in indices:
            raise ValueError('Unbound geometry ' + ob.name)
        index = int(ob.get('index', 0)) if ob.get('part') == 'emote' else 0
        if not 0 <= index <= 18:
            raise ValueError('Invalid chest expression ' + ob.name)
        blocks[index].append(ob)
    if any(len(batch) != 1 for batch in blocks[1:]):
        raise ValueError('Expected exactly 18 chest glyphs: ' + str([len(g) for g in blocks]))
    materials = {}
    reports = []
    temp = None
    try:
        with tempfile.NamedTemporaryFile(dir=str(folder), prefix='geometry-', suffix='.part',
                                         mode='w+b', delete=False) as stream:
            temp = Path(stream.name)
            stream.write(struct.pack('<4si', b'YFG1', len(blocks)))
            for i, objects in enumerate(blocks):
                report = _yfg_block(stream, i, objects, dg, arm_inv, indices, materials, lead_fn, folder)
                reports.append(report)
            if reports[0]['leads'] != 8:
                raise ValueError(f"Expected 8 sensor leads, got {reports[0]['leads']}")
        temp.replace(target)
    finally:
        if temp is not None and temp.exists():
            temp.unlink()
    return dict(path=str(target), bytes=target.stat().st_size, bones=len(names),
                materials=len(materials), blocks=reports,
                objects=sum(b['objects'] for b in reports),
                vertices=sum(b['vertices'] for b in reports),
                triangles=sum(b['triangles'] for b in reports))
