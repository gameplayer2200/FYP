"""Re-seat round forearm fittings on the widened carrier, after resize and before rigging."""


def refine_fore():
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree

    # Objects are still in rest-world coordinates. Only named fore fittings are
    # touched: no edits to the hand, wrist races, elbow tongue, plates or hoses.
    pending = []
    for sign in (-1, 1):
        link = side('fore', sign)
        by_name = {}
        for ob in sc.objects:
            if ob.type != 'MESH' or ob.get('part') != 'fore' or ob.get('link') != link:
                continue
            stem = ob.name.partition(' • ')[2].split('.')[0]
            by_name.setdefault(stem, []).append(ob)
        if not by_name:
            continue

        elbow = Vector((sign*.337, .025, 1.299))
        wrist = Vector((sign*.355, -.057, .989))
        T = (wrist - elbow).normalized()
        V = Vector((0., -T.z, T.y)).normalized()
        U = Vector((sign, 0., 0.))
        U = (U - T*U.dot(T)).normalized()

        def arm(u, v, t):
            return elbow + (U*u + V*v + T*t)*.001

        def fitted(p):
            return fitpoint(p, link, 'fore')

        def unfit(q):
            # The fit is diagonal-affine in X/Y at any *fixed* source Z.
            # Probe that slice rather than duplicating either ramp endpoint.
            a = Vector((sign*.337, .025, q.z + SHORT))
            step = Vector((sign*.075, .075, 0.))
            f = fitted(a)
            g = fitted(a + step)
            p = Vector((a.x + step.x*(q.x-f.x)/(g.x-f.x),
                        a.y + step.y*(q.y-f.y)/(g.y-f.y), a.z))
            assert (fitted(p) - q).length < .000003, link
            return p

        seats = {}

        def seat(name, target, axis):
            # Clamped screws are normal to the actual local skin, including
            # the tip of the fork and the angled lower corner of the drain bed.
            if name not in seats:
                obj, = by_name[name]
                data = obj.data
                seats[name] = BVHTree.FromPolygons(
                    [v.co.copy() for v in data.vertices],
                    [tuple(f.vertices) for f in data.polygons])
            hit, normal, _, _ = seats[name].ray_cast(target + axis*.018, -axis, .036)
            assert hit is not None, (link, name)
            if normal.dot(axis) < 0:
                normal = -normal
            assert normal.dot(axis) > .80, (link, name, normal)
            return hit, axis.rotation_difference(normal)

        def reseat(names, xyz, axis, support=None, radial=1., checks=None):
            src = arm(*xyz)
            dst = fitted(src)
            rot = None
            if support:
                dst, rot = seat(support, dst, axis)
            for name in names:
                for ob in by_name[name]:
                    if ob.get('yf_round_fitting'):
                        continue
                    assert not ob.parent and ob.data.users == 1 and len(ob.users_scene) == 1, ob.name
                    coords = []
                    for vert in ob.data.vertices:
                        d = unfit(vert.co) - src
                        # A cartridge may be fatter, but both radial directions
                        # must grow equally and all axial shoulders stay fixed.
                        if radial != 1.:
                            d += (d - axis*d.dot(axis))*(radial-1.)
                        q = dst + (rot @ d if rot is not None else d)
                        if checks and name in checks:
                            r = (q-dst).cross(rot @ axis if rot is not None else axis).length*1000
                            assert min(abs(r-k) for k in checks[name]) < .005, (name, r)
                        coords.append(q)
                    pending.append((ob, coords))

        if sign == 1:
            # The six inlet parts are one rigid assembly. Seat the original
            # 22 mm clear bore on the newly widened pump face, not at each
            # object's centroid. This keeps the three screen bars in the lip.
            reseat(('Intake flange', 'Intake lip', 'Suction well', 'Intake screen'),
                   (53, -31, 123), -V, checks={'Intake lip': (11., 16.),
                                               'Intake flange': (11., 19.)})
            reseat(('Flow lamp',), (78.65, 14, 120), U, checks={'Flow lamp': (2.15,)})
            reseat(('Cartridge socket', 'Upper gasket', 'Filter substrate',
                    'Filter tie', 'Filter mesh collar', 'Cup gasket', 'Drain bowl'),
                   (56, 11, 190), T, radial=1.14,
                   checks={'Filter substrate': (16.53,), 'Drain bowl': (21.66, 18.24)})
            screws = (
                ('Upper cover', (76, -17, 101.5), 'Pump housing'),
                ('Lower cover', (76, 21.8, 103), 'Pump housing'),
                ('Release pin', (69, -18, 215), 'Bowl release'),
                ('Cassette toe', (67, -11, 234), 'Drain bed'),
            )
        else:
            reseat(('Knuckle bushing', 'Knuckle stud', 'Knuckle socket / socket',
                    'Knuckle socket / hex'), (49, 0, 94), U, 'Upper pin cradle',
                   checks={'Knuckle bushing': (8., 13.5)})
            screws = (
                ('Shear front', (46, -25, 157), 'Diagonal stiffener'),
                ('Shear rear', (46, 24, 177), 'Diagonal stiffener'),
                ('Toe pin', (39, -11, 244), 'Lower pin cradle'),
                ('Wear bolt', (54, -29, 117), 'Load pickup'),
                ('Rear stop', (43, 27, 205), 'Load pickup foot'),
            )
        for name, xyz, surface in screws:
            reseat((name + ' / socket', name + ' / hex'), xyz, U, surface)

    # Validate the whole set first so a missing seat cannot leave half a refit.
    for ob, coords in pending:
        for vert, co in zip(ob.data.vertices, coords):
            vert.co = co
        ob.data.update()
        ob['yf_round_fitting'] = True
    return len(pending)

