"""Refit the carrier only. Call after resize() and before rigging()."""


def refine_thigh():
    import math
    import bpy
    import bmesh

    # Work on the newly assembled scene. No lookups across other open scenes.
    groups = {}
    for o in sc.objects:
        if o.get('part') != 'carrier' or o.type != 'MESH':
            continue
        stem = o.name.partition(' • ')[2].split('.')[0]
        if stem.startswith('Hip fairing') or stem in {
            'Outboard coupling', 'Outboard boss', 'Winch centre / socket',
            'Winch centre / hex'
        }:
            groups.setdefault(stem, []).append(o)
    counts = {'Hip fairing': 2, 'Hip fairing / shoulder': 4,
              'Hip fairing / pin / socket': 4, 'Hip fairing / pin / hex': 4,
              'Outboard coupling': 2, 'Outboard boss': 2,
              'Winch centre / socket': 2, 'Winch centre / hex': 2}
    if not groups:
        return
    if all(o.get('carrier_refit') for g in groups.values() for o in g):
        return
    assert {n: len(g) for n, g in groups.items()} == counts, sorted(groups)
    for g in groups.values():
        for o in g:
            assert o.data.users == 1 and len(o.users_scene) == 1 and not o.parent, o.name

    # z : original centre, half-depth, replacement front, axis and rear (mm).
    # Preserve the full width. The front edge sweeps behind the belt clasp and
    # rising inspection port. Pull back the top rear corner at the hydraulic pin.
    sections = {
        726: (-29, 40, -53, -19, 11),
        755: (-25, 60, -39,  -5, 35),
        812: (-19, 68, -18,   9, 49),
        882: (-11, 71,   7,  28, 60),
        925: ( -6, 55,  -1,  16, 36),
        944: ( -6, 36, -10,   1, 14),
    }
    for n, g in groups.items():
        if not n.startswith('Hip fairing'):
            continue
        for o in g:
            vs = o.data.vertices
            if n == 'Hip fairing':
                for v in vs:
                    y, d, front, mid, back = sections[round(v.co.z * 1000)]
                    t = (v.co.y * 1000 - y) / d
                    v.co.y = (mid + t * (mid - front if t < 0 else back - mid)) * .001
            else:
                # Move the two pins as rigid sets, including their socket liners.
                z = 755 if vs[0].co.z < .84 else 925
                y, _, _, mid, _ = sections[z]
                for v in vs:
                    v.co.y += (mid - y) * .001
                    if 'pin' in n:
                        # The side wall slopes through the pin at 0.970 of its span.
                        v.co.x -= math.copysign(.00043, v.co.x)
            o.data.update()
            o['carrier_refit'] = True

    # Reuse both carrier meshes and their edge finishes. A tapered through-bore
    # frames the existing hex drive. The two heel screws start beyond r=40.8 mm.
    def turn(o, profile, sides, bevel):
        sign = 1 if o.data.vertices[0].co.x > 0 else -1
        bm = bmesh.new()
        try:
            rings = [[bm.verts.new((sign*x*.001, r*.001*math.cos(j*math.tau/sides),
                                    1.048 + r*.001*math.sin(j*math.tau/sides)))
                      for j in range(sides)] for x, r in profile]
            for a, b in zip(rings, rings[1:] + rings[:1]):
                for j in range(sides):
                    bm.faces.new((a[j-1], a[j], b[j], b[j-1]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            for f in bm.faces:
                f.smooth = True
            for e in bm.edges:
                e.smooth = e.calc_face_angle(0) < .59
            bm.to_mesh(o.data)
        finally:
            bm.free()
        for mod in o.modifiers:
            if mod.type == 'BEVEL':
                mod.width = bevel * .001
        o.data.update()
        o['carrier_refit'] = True

    for o in groups['Outboard coupling']:
        turn(o, [(193.4,39.5), (203,39.5), (209,37.8), (209,32.2),
                 (201,30.3), (193.4,30.3)], 20, .85)
    for o in groups['Outboard boss']:
        turn(o, [(208,38.9), (211.5,38.9), (211.5,33.3), (208,33.3)], 20, .65)
    for n in ('Winch centre / socket', 'Winch centre / hex'):
        for o in groups[n]:
            bpy.data.objects.remove(o, do_unlink=True)

