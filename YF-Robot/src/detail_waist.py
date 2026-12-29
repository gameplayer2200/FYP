"""Re-machine the front lumbar ram after the 03 broadening pass."""


def refine_waist():
    """Called after resize(), before rigging(). Preserve the original object IDs."""
    import re
    global module, dest

    assert sc == bpy.context.scene and sc.get('YF_id') == '01a2c21e'
    assert not bpy.app.is_job_running('RENDER')
    paired = ('Damper clevis', 'Pin eye', 'Journal liner', 'Hollow clevis pin',
              'Locking washer')
    single = ('Shock piston', 'Rod end', 'Wiper collar', 'Packing nut',
              'Damper body', 'Valve jacket', 'Cylinder shoulder',
              'Bleed recess', 'Bleed key')
    targets = {label: [] for label in paired + single}
    for ob in sc.objects:
        if ob.get('part') != 'waist' or ob.get('link') != 'waist':
            continue
        match = re.fullmatch(r'YF waist • (.*?)(?:\.\d+)?', ob.name)
        if match and match.group(1) in targets:
            targets[match.group(1)].append(ob)
    for label, group in targets.items():
        if len(group) != (2 if label in paired else 1):
            raise RuntimeError('Unexpected front ram part count for ' + label)
        for ob in group:
            assert ob.type == 'MESH' and ob.parent is None and ob.data.users == 1
            assert len(ob.users_scene) == 1 and ob.users_scene[0] == sc
        group.sort(key=lambda ob: sum(v.co.z for v in ob.data.vertices) / len(ob.data.vertices))

    # Locate the fitted bosses in XZ. Both pins run along Y, so a common
    # axial station on them leaves the shock truly planar and coaxial.
    def pivot(x, z):
        p = fitpoint(Vector((x, -.052, z)), 'waist', 'waist')
        p.y = -.0619
        return p

    low, high = pivot(-.025, 1.206), pivot(.027, 1.339)
    delta = high - low
    assert .110 < delta.length < .120 and abs(delta.y) < 1e-7
    for ob, ref in zip(targets['Pin eye'], (low, high)):
        # A pre-resize or double-resized object must not enter this pass.
        zc = sum(v.co.z for v in ob.data.vertices) / len(ob.data.vertices)
        assert abs(zc - ref.z) < .003

    def station(k):
        return low + k * delta

    b = 'waist'
    previous = module, dest
    # Generate replacement mesh datablocks with the normal field tools.
    # Only temporary objects created in this invocation are removed.
    staged = []
    def stage_mesh(label, tmp, idx=0):
        original = targets[label][idx]
        staged.append((original, tmp))
        assert tmp.get('part') == 'waist' and tmp.get('link') == b
        assert tmp.get('finish') == original.get('finish')
        assert len(tmp.data.vertices) > 0

    try:
        module = 'waist'
        dest = targets['Pin eye'][0].users_collection[0]
        for i, p in enumerate((low, high)):
            sense = 1 if i == 0 else -1
            rim = [(-28, -7), (-15, -18), (14, -18), (28, -7),
                   (28, 10), (16, 19), (-17, 19), (-28, 10)]
            outline = [(p.x + u*.001, p.z + sense*v*.001) for u, v in rim]
            stage_mesh('Damper clevis', plate(b, 'Damper clevis', 'steel',
                       outline, 'Y', -.0417, .006, .0015), i)

            def bearing(name, finish, front, rear, outer, bore, fillet, faces):
                a = (p.x, front, p.z)
                c = (p.x, rear, p.z)
                stage_mesh(name, tube(b, name, finish, a, c, outer, bore,
                                      fillet, seg=faces), i)

            bearing('Pin eye', 'graphite', -.0779, -.0406, .0195, .0106, .0014, 48)
            bearing('Journal liner', 'alloy', -.0804, -.039, .0108, .0074, .00055, 48)
            bearing('Hollow clevis pin', 'black', -.081, -.028, .00755, .0045, .0004, 16)
            bearing('Locking washer', 'steel', -.0795, -.0776, .0166, .0115, .0003, 32)

        # Preserve circular bores and perpendicular seals through the entire
        # stroke. The 40 mm shortening comes out of the exposed rod and barrel.
        def turn(name, finish, a, c, radius, bevel, end=None, facets=40):
            stage_mesh(name, rod(b, name, finish, station(a), station(c),
                                 radius, bevel, r2=end, seg=facets))

        turn('Shock piston', 'chrome', .110, .493, .0112, .00065)
        turn('Rod end', 'steel', .105, .209, .0151, .001, .0127)
        turn('Wiper collar', 'rubber', .381, .452, .0150, .0008)
        turn('Packing nut', 'alloy', .429, .489, .0200, .00075, facets=12)
        turn('Damper body', 'graphite', .475, .842, .0213, .0013)
        turn('Valve jacket', 'blue', .516, .778, .0240, .0013, facets=20)
        turn('Cylinder shoulder', 'steel', .798, .895, .0218, .0008, .0158)

        angle = math.atan2(delta.x, delta.z)
        mid = station(.647)
        for label, finish, y, dims, bevel in (
                ('Bleed recess', 'black', -.08635, (.014, .0045, .025), .001),
                ('Bleed key', 'lime', -.08955, (.009, .0045, .0185), .0012)):
            stage_mesh(label, box(b, label, finish, (mid.x, y, mid.z), dims,
                                  bevel, rot=(0, angle, 0)))

        assert len(staged) == 19 and len({ob.name for ob, _ in staged}) == 19
        for ob, tmp in staged:
            # Existing modifiers, collection, material selection and rig tags
            # stay attached to their original object, including duplicate IDs.
            ob.data = tmp.data
    finally:
        module, dest = previous
        for _, tmp in staged:
            bpy.data.objects.remove(tmp, do_unlink=True)

    print('YF front ram: %d meshes, %.2f mm pin spacing' %
          (len(staged), 1000 * delta.length))
    return len(staged)
