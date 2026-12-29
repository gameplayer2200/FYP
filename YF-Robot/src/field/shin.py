"""YF field lower leg. Dimensions below in millimetres at the neutral pose."""


def build():
    for s in (-1, 1):
        b = side('shin', s)

        def p(x, y, z):
            # Local +x is outboard. The knee is at -3 and the ankle at +2.
            return (s * (156 + x) * .001, y * .001, z * .001)

        def casting(n, m, rows, be):
            rings = []
            for z, dx, half, front, back, c in rows:
                rings.append([p(dx + x, y, z) for x, y in [
                    (-half + c, front), (half - c, front), (half, front + c),
                    (half, back - c), (half - c, back), (-half + c, back),
                    (-half, back - c), (-half, front + c)]])
            loft(b, n, m, rings, be * .001)

        # Narrow knee tongue between the thigh forks. The rear flares late,
        # leaving the flexion sector free while the front rail takes bending.
        casting('Femoral key', 'steel', [
            (538, -3, 20, -60, -26, 5),
            (523, -3, 20, -63, -26, 5),
            (516, -3, 27, -68, -24, 7),
            (504, -2, 39, -71, -20, 8),
            (498, -2, 41, -71, -18, 9)], 1.6)
        casting('Cap isolator', 'rubber', [
            (499, -2, 40, -70, -19, 9), (493, -2, 41, -70, -18, 9)], 1.0)
        casting('Damper crown', 'graphite', [
            (495, -2, 43, -73, -15, 9), (482, -1, 45, -71, -11, 10),
            (472, 0, 41, -58, -10, 9)], 1.9)

        # Flush 60 x 38 seat at z174. Maximum width through z202 is 65.
        casting('Talus shoe', 'steel', [
            (174, 2, 30, -19, 19, 5), (181, 2, 30, -20, 19, 5),
            (189, 2, 32.5, -23, 20, 6), (195, 2, 32.5, -24, 20, 6)], 1.25)
        casting('Heel seal', 'rubber', [
            (194, 2, 31, -23, 19, 6), (201, 2, 31, -23, 19, 6)], .9)
        casting('Return saddle', 'graphite', [
            (199, 2, 32.5, -24, 20, 7), (202, 2, 32.5, -24, 20, 7),
            (218, 1, 36, -36, 20, 8), (226, 1, 36, -39, 17, 7),
            (238, 1, 33, -37, 10, 7)], 1.5)

        # Machined side frames, actual through windows and pitched flanges.
        rail = [(-68, 485), (-42, 485), (-32, 451), (-19, 341),
                (-7, 260), (3, 223), (-29, 218), (-43, 243),
                (-60, 399), (-70, 458)]
        lightening = [(-60, 463), (-51, 463), (-43, 448), (-30, 341),
                      (-20, 260), (-19, 251), (-25, 248), (-31, 258),
                      (-48, 400), (-58, 452)]
        n = len(rail)
        for flank in (-1, 1):
            v, f = [], []
            for depth in (-4.5, 4.5):
                for loop in (rail, lightening):
                    for y, z in loop:
                        x = flank * (26 + (z-225) * .038 + depth)
                        v.append(p(x, y, z))
            for i in range(n):
                j = (i+1) % n
                f.extend([(i, j, j+n, i+n), (i+n*2, i+n*3, j+n*3, j+n*2),
                          (i, i+n*2, j+n*2, j), (i+n, j+n, j+n*3, i+n*3)])
            mesh(b, 'Relieved side web', 'steel', v, f, .00125)

        # Both eyes are hollow right through. Bearings sit on the same
        # sloping centreline as the pair of hydraulic cartridges.
        for name, z, y, length, radius in (
                ('Upper', 463, -19, 44, 17), ('Lower', 233, 23, 36, 14)):
            bore = radius * .445
            tube(b, name + ' trunnion', 'steel',
                 p(-length, y, z), p(length, y, z), radius*.001, bore*.001, .001)
            for t in (-1, 1):
                tube(b, name + ' journal lip', 'alloy',
                     p(t*(length-.5), y, z), p(t*(length+3), y, z),
                     (radius-2)*.001, bore*.001, .0007)
                tube(b, name + ' journal bush', 'graphite',
                     p(t*(length-3), y, z), p(t*(length+3.7), y, z),
                     bore*.001, (bore-2)*.001, .00045)

        for t in (-1, 1):
            def damper(n, material, start, end, radius, taper=None, bevel=.75):
                def centre(z):
                    return p(t * 21, -19 + (463-z) * 42/230, z)
                rod(b, n, material, centre(start), centre(end), radius*.001,
                    bevel*.001, None if taper is None else taper*.001, 32)

            damper('Pressure boss', 'graphite', 455, 433, 13, 17)
            damper('Barrel shoulder', 'steel', 438, 429, 18)
            damper('Pressure jacket', 'navy', 431, 330, 16)
            damper('Gland housing', 'steel', 332, 316, 17, 14.5)
            damper('Scraper ring', 'rubber', 318, 310, 14)
            damper('Slide bushing', 'alloy', 312, 307, 12, 11, .5)
            damper('Honed rod', 'chrome', 309, 260, 8.75)
            damper('Clevis foot', 'graphite', 263, 240, 10.5, 13)

        # Two independent crash blades, offset at the diagonal shear line.
        # A folded section gives a crisp ridge, flat stencil bed and deep
        # returns. The steel liners remain visible at the edges and split.
        def shell(n, m, rows, liner=False):
            vs, fs = [], []
            folds = [(-1, 1), (-.78, .31), (-.265, 0),
                     (.31, 0), (.80, .24), (1, 1)]
            a = len(folds)
            c = len(rows)
            for inside in (False, True):
                d = (5.35 if liner else 0) + ((2.5 if liner else 5.5) if inside else 0)
                for i, (z, rise, w, front, depth) in enumerate(rows):
                    for t, u in folds:
                        # Normal offset at the return prevents a paper-thin edge.
                        x = w*t - d*(u**.6)*(.95 if t > 0 else -.95)
                        y = front + u*depth + d*(1-.45*u)
                        h = z + rise*t
                        if liner:
                            h += 1 if i == 0 else (-2 if i == c-1 else 0)
                        vs.append(p(x, y, h))
            layer = a*c
            for i in range(c-1):
                for j in range(a-1):
                    k = i*a+j
                    face = (k, k+1, k+1+a, k+a)
                    fs.append(face)
                    fs.append(tuple(k+layer for k in reversed(face)))
            edge = (list(range(a)) + [a*(i+1)-1 for i in range(1,c)] +
                    list(range(layer-2, layer-a-1, -1)) +
                    [a*i for i in range(c-2,0,-1)])
            for k, l in zip(edge, edge[1:]+edge[:1]):
                fs.append((k, k+layer, l+layer, l))
            mesh(b, n, m, vs, fs, .00065 if liner else .00145)

        upper = [(499, 5, 46, -84, 39),
                 (473, 3, 59, -101, 46),
                 (426, 2, 57, -101, 46),
                 (409, 5, 53, -97, 43),
                 (379, 22, 49, -90, 41)]
        lower = [(363, 22, 46, -80, 35),
                 (329, 12, 46, -79, 35),
                 (291, 8, 41, -69, 31),
                 (251, -13, 32, -52, 23)]
        shell('Upper strike liner', 'steel', upper, True)
        shell('Primary crash wedge', 'blue', upper)
        shell('Return strike liner', 'steel', lower, True)
        shell('Trailing wedge', 'navy', lower)

        for z, y, half in ((454, -59, 58), (300, -44, 42)):
            rod(b, 'Blade stay', 'graphite', p(-half, y, z), p(half, y, z),
                .008, .0009)
            for t in (-1, 1):
                bolt(b, 'Blade shoulder screw', p(t*half, y, z),
                     (s*t, 0, 0), .0046)

        # The sensor loom rides outside the piston envelope on a flexible
        # web, turning into the upper manifold and the heel saddle.
        track = [(36, -39, 485), (47, -43, 467), (49, -38, 448),
                 (47, -22, 394), (44, -14, 318), (41, -8, 277),
                 (39, -5, 246), (32, -5, 221)]
        web = []
        for x, y, z in track:
            web.append([p(x+u, y+v, z) for u, v in
                        [(-2, -7), (2, -7), (2, 7), (-2, 7)]])
        loft(b, 'Encoder ribbon', 'rubber', web, .0008)
        for dy, mat in ((-3, 'copper'), (2.5, 'red')):
            cable(b, 'Encoder conductor', mat,
                  [p(x+2.1, y+dy, z) for x, y, z in track], .00175)
        for z, y, x, hold in ((428, -32, 48, 34), (279, -8, 41, 28)):
            box(b, 'Loom keeper', 'lime' if s == 1 and z == 428 else 'steel',
                p((x+6+hold)/2, y, z), ((x+6-hold)*.001, .020, .011), .002)
            bolt(b, 'Keeper pin', p(x+6, y, z), (s, 0, 0), .003)

        # The blade face is planar between the two fold lines, z427-472.
        # Inspection scale is one mesh, including the longer index marks.
        box(b, 'Gauge recess', 'graphite', p(1, -101.5, 455),
            (.024, .003, .026), .00125)
        readings, faces = [], []
        for i in range(9):
            x, z = -8.1 + i*2.25, 452
            width = .95 if i % 4 == 0 else .60
            h = (13, 7, 10, 7)[i % 4]
            k = len(readings)
            for y in (-102.8, -103.28):
                for u, v in ((0, 0), (width, 0), (width, h), (0, h)):
                    readings.append(p(x+u, y, z+v))
            for face in ((0, 1, 2, 3), (7, 6, 5, 4), (1, 0, 4, 5),
                         (2, 1, 5, 6), (3, 2, 6, 7), (0, 3, 7, 4)):
                faces.append(tuple(k+j for j in face))
        mesh(b, 'Inspection scale', 'ceramic', readings, faces)
        mark(b, 'Survey datum', 'L 12' if s == 1 else 'R 12',
             p(1, -101.28, 434), (0, -1, 0), .0065)

