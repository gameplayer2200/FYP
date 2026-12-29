def build():
    # Dimensions are millimetres relative to the bearing.  +X is dorsal,
    # +Y is posterior and +Z runs down the hand on both sides.
    for s in (-1, 1):
        b = side('hand', s)

        def point(v):
            return (s * (.355 + v[0] * .001), -.057 + v[1] * .001, .989 - v[2] * .001)

        def shape(name, material, rings, bevel):
            loft(b, name, material, [[point(v) for v in section] for section in rings], bevel * .001)

        def extrude(name, material, outline, a, c, bevel):
            shape(name, material, [[(x, y, z) for y, z in outline] for x in (a, c)], bevel)

        def cross(x0, x1, half, cut):
            # A die-forged section with four broken corners.
            return [(x0, -half+cut), (x0+cut, -half), (x1-cut, -half), (x1, -half+cut),
                    (x1, half-cut), (x1-cut, half), (x0+cut, half), (x0, half-cut)]

        # The arm's bearing race stops 21 mm up the forearm. The lower cup
        # captures the opposite side of the same 57 mm ball.
        ball(b, 'Carpal swivel', 'steel', point((0, 0, 0)), (.0285,)*3)
        tube(b, 'Lower race', 'graphite', point((0, 0, 18)), point((0, 0, 30)),
             .031, .018, .0014)
        tube(b, 'Seal retainer', 'alloy', point((0, 0, 20)), point((0, 0, 23.2)),
             .0318, .030, .00046)
        shape('Metacarpal frame', 'graphite', [
            [(x, y+yc, z) for x, y in cross(a, c, w, chamfer)]
            for z, yc, a, c, w, chamfer in (
                (26, 0, -14, 14, 19, 6), (34, 0, -18, 17, 27, 8),
                (55, 1, -18, 19, 36, 8), (82, 2, -15, 20, 46, 8),
                (93, 2, -9, 21, 46, 7), (104, 0, -3, 19, 35, 6)
            )], 1.65)
        extrude('Thenar rubber', 'rubber', [(-9, 37), (9, 37), (26, 50), (28, 64),
                (9, 74), (-7, 71), (-16, 58)], -23, -13, 2.1)
        extrude('Palm tread', 'rubber', [(-17, 74), (7, 78), (31, 67), (39, 75),
                (39, 85), (21, 95), (-12, 95), (-23, 84)], -20.5, -6.8, 2)

        # A pair of pressed channels leaves a service aperture above the
        # three individual load-sensing tendons. The keeper spans the channels.
        for direction, label in ((-1, 'Radial'), (1, 'Ulnar')):
            shape(label + ' rail', 'blue', [
                [(x, 1 + direction * (y+mid), z)
                 for x, y in cross(a, c, w, cut)]
                for z, mid, a, c, w, cut in (
                    (33, 13, 8, 22, 7, 3), (43, 18, 9, 29, 10, 4),
                    (60, 26, 10, 32, 11, 4), (78, 33, 9, 32, 12, 4),
                    (89, 37, 11, 29, 9, 3), (96, 39, 12, 24, 6, 2)
                )], 1.3)
        extrude('Tendon keeper', 'navy', [(-33, 60), (-27, 55), (-14, 55), (-10, 58),
                (25, 58), (32, 63), (32, 71), (27, 75), (16, 75), (12, 71),
                (-26, 71), (-33, 66)], 27.5, 35.2, 1.2)
        for y, z in ((-24, 63), (24, 66)):
            bolt(b, 'Keeper bolt', point((35.2, y, z)), (s, 0, 0), .00355)
        extrude('Release dog', 'lime' if s == -1 else 'steel',
                [(-8, 61), (3, 61), (6, 64), (6, 68), (-8, 68)], 34.3, 36.5, .65)

        def finger(title, coords, axis, radii, widths, finish):
            nodes = [Vector(v) for v in coords]
            axis = Vector(axis).normalized()
            for i in range(3):
                start, end = nodes[i:i+2]
                direction = (end - start).normalized()
                dorsal = axis.cross(direction).normalized()
                across = direction.cross(dorsal).normalized()
                length = (end - start).length
                radius, next_radius = radii[i:i+2]
                w = widths[i]
                label = title + (' knuckle', ' middle', ' tip')[i]

                def socket(material, suffix, h, outer, inner, edge):
                    tube(b, label + suffix, material, point(start-axis*h), point(start+axis*h),
                         .001*outer, .001*inner, .001*edge, seg=20)

                socket('steel' if i != 1 else 'navy', ' journal', w+.6,
                       radius, radius*.52, .78)
                socket('alloy' if i != 2 else 'steel', ' hollow pin', w+1.45,
                       radius*.507, radius*.257, .38)

                def sections(name, material, rows, bevel):
                    shape(label + name, material, [
                        [start + direction*z + dorsal*x + across*y for x, y in cross(a, c, half, cut)]
                        for z, a, c, half, cut in rows
                    ], bevel)

                # Narrow roots clear the exposed pin bores. The rubber pad
                # wraps beyond the metal at the distal contact surface.
                z0 = radius*.69
                z1 = length-next_radius*.69 if i < 2 else length
                span = z1 - z0
                t = radius
                sections(' forging', finish if i == 1 else 'graphite', [
                    (z0, -.48*t, .56*t, w-2.0, 2.3),
                    (z0+span*.24, -.70*t, .94*t, w, 3.6),
                    (z0+span*.65, -.67*t, .91*t, w-.4, 3.2),
                    (z1, -.45*t, (.55 if i < 2 else .31)*t, w-2.0, 2)
                ], .97)
                sections(' contact', 'rubber', [
                    (z0+span*.14, -.83*t, -.50*t, w-3.1, 1.1),
                    (z0+span*.32, -1.09*t, -.48*t, w-1.2, 1.8),
                    (z0+span*.72, -1.11*t, -.39*t, w-1.1, 1.8),
                    (z1+(2.5 if i == 2 else -1.3), -.79*t, (.15 if i == 2 else -.39)*t, w-3.2, 1.1)
                ], .94)
                if i == 0:
                    sections(' dorsal skid', finish, [
                        (z0+span*.15, .72*t, 1.01*t, w-3, 1.1),
                        (z0+span*.34, .79*t, 1.20*t, w-.7, 1.9),
                        (z0+span*.72, .73*t, 1.13*t, w-1.1, 1.8),
                        (z0+span*.91, .53*t, .86*t, w-3, 1.3)
                    ], .84)

        for title, y, path, finish, line in (
            ('Index', -29, [(10, 106), (11, 153), (0, 189), (-24, 215)], 'blue', 'steel'),
            ('Middle', 2, [(12, 109), (10, 159), (-5, 197), (-36, 223)], 'navy', 'red'),
            ('Outer', 33, [(9, 102), (5, 146), (-12, 180), (-36, 198)], 'blue', 'steel')
        ):
            finger(title, [(x, y, z) for x, z in path], (0, 1, 0),
                   (13.4, 11.8, 10.2, 0), (12.9, 11.7, 10.6), finish)
            x, z = path[0]
            cable(b, title + ' load sensor', line, [point(v) for v in (
                (13, y*.16, 32), (22, y*.23, 45), (23, y*.33, 64),
                (24, y*.58, 81), (x+15.5, y*.91, z-7), (x+16.1, y, z+3),
                (x+13.2, y, z+22))], .00165)

        finger('Opposer', [(-3.5, -28, 61), (-15, -46, 95), (-27, -44, 124), (-34, -27, 140)],
               (.92, .06, .38), (14, 11.6, 9.7, 0), (13.4, 11.6, 10.9), 'navy')
        cable(b, 'Opposer load sensor', 'copper', [point(v) for v in (
            (8, -22, 39), (3, -39, 46), (-2, -49, 64),
            (-12, -60, 90), (-19, -58, 103), (-23, -53, 113))], .0016)
