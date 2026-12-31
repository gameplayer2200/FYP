"""L2, old service gallery. Source for retrofit.build(('hallskin', ...)).

Metres, Y up. Mount at Metro's (0, 93.9, 0). Only the unlined outer edges
of Seal_Floor_Hall receive masonry. Clad two piers behind the safety stations.
Keep the original freight store, hatch,
gallery landing, tunnel and all of the walkable width, including the bypass.
"""


def _service_gallery():
    layer('HallServiceSkin')
    rng = random.Random(3089)
    grade = 14.9
    # Matte finishes keep the long sweeps of concrete from catching the
    # narrow specular highlights intended for equipment in the same shader.
    recess = ('13161e', 3)
    tar = ('20232c', 3)
    bitumen = ('282832', 3)
    frame = ('30353c', 3)
    web = ('373d45', 3)
    steel = '39444b'
    blue = ('344553', 3)
    clay = ('5d413c', 3)
    oxide = ('533a39', 3)
    purple = ('433741', 3)
    grey = ('5e5e5b', 3)
    enamel = ('878276', 3)
    stone = [('38373a', 3), ('35363a', 3), ('373639', 3), ('30333a', 3)]
    block = [('41383a', 3), ('4b3937', 3), ('513f3b', 3), oxide, ('463639', 3)]

    def flat(a, b, c, d, h, finish, ceiling=False):
        y = grade + h
        part([(a, y, c), (a, y, d), (b, y, d), (b, y, c)],
             [(3, 2, 1, 0) if ceiling else (0, 1, 2, 3)], finish)

    # 6 mm above the seal, 10.8 mm below the lowest existing EA01 floor.
    # The hatch at z181..191 and the room over it retain their original finish.
    def slab(a, b, c, d):
        if (a >= -11.93 and b <= -1.93 and
                (d <= 161.4 or 171.4 <= c and d <= 191.4)):
            return
        if b <= -14.91 and c >= 151.4 and d <= 161.4:
            return
        e = .012
        a, b, c, d = a + e, b - e, c + e, d - e
        bevel = rng.choice((.026, .037, .053, .081))
        y = grade + .006
        pts = [(a, c + bevel), (a, d), (b - bevel, d),
               (b, d - bevel), (b, c), (a + bevel, c)]
        part([(x, y, z) for x, z in pts], [(0, 1, 2, 3, 4, 5)], rng.choice(stone))
        # Occasional chipped edge and a rust wash at the low side of a joint.
        if rng.random() < .31:
            flat(a, a + rng.uniform(.3, 1.15), c + .09, c + .116, .0075, web)
        if rng.random() < .12:
            flat(b - .075, b, d - .57, d - .16, .0075, ('3f3432', 3))

    flat(-23, 1, 141.48, 197, .0025, tar)
    zs = [141.48, 143.9, 146.4, 148.9, 151.4, 153.9, 156.4, 158.9, 161.4,
          163.9, 166.4, 168.9, 171.4, 173.9, 176.4, 178.9, 181.4, 183.9,
          186.4, 188.9, 191.4, 194.14, 197]
    for c, d in zip(zs, zs[1:]):
        xs = [-23, -19.44 if c >= 191.4 else -20.3, -17.6, -14.91, -11.93,
              -9.43, -6.93, -4.43, -1.93, 1]
        for a, b in zip(xs, xs[1:]):
            slab(a, b, c, d)

    # Shallow bevelled threshold where the store's tiled floor meets the
    # original door reveal. Flush against the frame, clear of the swing.
    x0, x1 = -15.082, -14.846
    za, zb = 155.209, 157.677
    flat(x0, x1, za, zb, .024, frame)
    for x, direction in ((x0, -1), (x1, 1)):
        outer = x+direction*.025
        face = [(x, grade+.024, za), (x, grade+.024, zb),
                (outer, grade+.014, zb), (outer, grade+.014, za)]
        part(face, [(0, 1, 2, 3) if direction > 0 else (3, 2, 1, 0)], steel)
    for x in (x0+.026, x1-.026):
        flat(x-.008, x+.008, za+.025, zb-.025, .026, grey)
    for i in range(5):
        z = za+.018+i*.488
        flat(x0+.053, x1-.053, z, z+.472, .026, bitumen)
        for x in (x0+.084,x1-.084):
            flat(x-.006,x+.006,z+.02,z+.452,.028,web)
    for z in (za+.08, za+.56, zb-.56, zb-.08):
        for x in (x0+.044, x1-.044):
            flat(x-.006,x+.006,z-.009,z+.009,.027,enamel)

    # Drainage along the outer wall. The access slots lead to cross-drains
    # at the change of bay, with no raised lips or new walkable surfaces.
    for x, start, end in [(-22.56, 162.22, 193.74), (-22.56, 142, 150.8),
                          (.61, 142.1, 196.5)]:
        flat(x-.12, x+.12, start, end, .009, recess)
        for s in (-1, 1):
            flat(x+s*.108-.011, x+s*.108+.011, start, end, .011, web)
        for k in range(int(end-start)):
            z = start + k
            flat(x-.091, x+.091, z+.035, z+.95, .011, frame)
            for off in (.11, .78):
                flat(x-.043, x+.043, z+off, z+off+.029, .013, recess)
    for z, x, span in [(165.16, -22.41, 6.2), (189.53, -22.41, 7.37),
                       (193.40, -10.75, 5.59), (145.86, -22.41, 4.8)]:
        flat(x, x+span, z-.169, z+.169, .009, recess)
        for t in (-.154, .154):
            flat(x, x+span, z+t-.012, z+t+.012, .011, steel)
        count = int(span/.102)
        for i in range(count):
            a = x + span*(i+.5)/count
            flat(a-.023, a+.023, z-.14, z+.14, .011, web if i % 9 else grey)
    # Old trolley lane: interrupted painted corners, no luminous wayfinding
    # or arrows competing with the hall's route and anomaly indicators.
    for z, width in [(162.86, 2.46), (170.27, 2.46), (182.47, 2.46), (193.81, 2.46)]:
        for side in (-1, 1):
            x = -17.60 + side*width*.5
            for k in range(4):
                a = z + .25*k
                flat(x-.036, x+.036, a, a+rng.uniform(.18, .25), .010, grey)
            flat(min(x, x-side*.32), max(x, x-side*.32), z-.053, z, .010, grey)
    for z in (168.02, 186.42):
        flat(-21.66, -20.29, z-.47, z+.47, .009, recess)
        for k in range(3):
            x = -21.635 + k*.446
            flat(x, x+.43, z-.445, z+.445, .011, frame if k != 1 else purple)
            for d in (-.33, .33):
                flat(x+.132, x+.286, z+d-.023, z+d+.023, .013, recess)

    def boundary(side, ticks, brick_bays, vent_bays):
        # u is world X along the north wall, world Z on the two flanks.
        # t measures depth OUTSIDE playable edges, 0 at the collision line.
        def pos(u, h, t):
            if side == 'N':
                return (u, grade+h, 197+t)
            return (-23-t if side == 'W' else 1+t, grade+h, u)

        def bar(u, h, t, w, height, depth, finish):
            box(pos(u, h, t), (w, height, depth) if side == 'N' else
                (depth, height, w), finish)

        def leaf(u, h, t, w, height, finish):
            pts = [pos(u+w*i, h+height*j, t)
                   for i, j in [(-.5, -.5), (-.5, .5), (.5, .5), (.5, -.5)]]
            part(pts, [(3, 2, 1, 0) if side == 'E' else (0, 1, 2, 3)], finish)

        a, b = ticks[0], ticks[-1]
        mid = (a+b)*.5
        bar(mid, 3.99, .398, b-a, 8.18, .152, tar)
        bar(mid, .105, .157, b-a, .29, .307, tar)
        bar(mid, .32, .176, b-a-.03, .147, .245, frame)
        bar(mid, 6.11, .197, b-a, .31, .222, frame)
        bar(mid, 7.79, .164, b-a-.04, .54, .318, recess)
        for i, (l, r) in enumerate(zip(ticks, ticks[1:])):
            m, span = (l+r)*.5, r-l-.35
            # Plaster field, dado and a short run of exposed stretcher bond.
            bar(m, 3.18, .299, span, 5.646, .076, stone[(i+1)%4])
            leaf(m, 1.02, .253, span, 1.23, blue if i % 3 else purple)
            leaf(m, 1.49, .247, span, .103, clay)
            leaf(m-.31, 1.559, .24, span-.76, .018, grey)
            bar(m, 1.676, .233, span+.01, .062, .081, frame)
            leaf(m, 3.63, .249, span-.29, 3.42, frame)
            for edge in (-1, 1):
                bar(m+edge*(span*.5-.095), 3.61, .205, .086, 3.86, .105, web)
            if i in brick_bays:
                # Random edges let masonry show through the plaster in patches.
                for row in range(13):
                    extent = min(span-.75, 2.2 + .8*sin(.41*row)+rng.random())
                    n = int(extent/.4)
                    for j in range(n):
                        u = m + (j-(n-1)*.5)*.4 + (row % 2)*.19 - .12
                        leaf(u, 2.035+row*.199, .239-rng.random()*.01, .385,
                             .182, rng.choice(block))
            if i in vent_bays:
                # The louver face sits behind the capping channels.
                w = min(3.7, span-.62)
                bar(m, 3.94, .201, w+.16, 1.98, .092, bitumen)
                leaf(m, 3.94, .147, w, 1.82, recess)
                for j in range(11):
                    bar(m, 3.17+j*.154, .124, w, .066, .088, web)
                for k in (-.5, 0, .5):
                    bar(m+w*k, 3.94, .061, .068, 1.91, .073, steel)
            for k in range(4):
                u = rng.uniform(l+.38, r-.38)
                leaf(u, 1.46, .235, rng.uniform(.044, .212), .114, frame)
            for k in range(3):
                h = rng.uniform(.11, .68)
                leaf(r-.38-k*.13, 5.334-h*.5, .234, .063, h, bitumen)
        # Wide masonry piers with a recessed steel core, footplate and bands.
        for idx, u in enumerate(ticks):
            bar(u, 4.02, .19, .442, 8.035, .277, frame)
            bar(u, .4, .164, .621, .79, .328, bitumen)
            bar(u, .825, .159, .569, .086, .31, steel)
            leaf(u, 3.42, .044, .238, 4.97, tar)
            for k in (-1, 1):
                bar(u+k*.175, 3.43, .037, .069, 5.11, .074, web)
            for h in (.59, 1.48, 5.72):
                leaf(u, h, -.008, .48, .06, clay if h != .59 else frame)
            bar(u, 6.49, .158, .584, 1.08, .308, bitumen)
            if idx % 2:
                leaf(u, 1.75, .039, .212, .32, oxide)
                for k in range(3):
                    leaf(u, 1.67+.08*k, .035, .148 if k < 2 else .079, .027, enamel)
        # High pressure return and two narrower lines with shared hangers.
        for h, radius, finish in [(6.514, .118, steel), (6.89, .079, oxide),
                                  (7.14, .059, blue)]:
            tube(pos(a, h, -.126), pos(b, h, -.126), radius, finish, 10)
            for u in ticks[1:-1]:
                tube(pos(u-.045, h, -.126), pos(u+.045, h, -.126),
                     radius+.027, frame, 10)
        for u in ticks:
            bar(u, 6.87, -.067, .105, 1.074, .246, bitumen)
            bar(u, 6.32, -.135, .124, .071, .34, steel)
        if side == 'N':
            # Sealed goods shutter, with its side guides and a brown lintel.
            u = -7.99
            bar(u, 2.37, .146, 5.21, 4.638, .179, recess)
            for j in range(21):
                leaf(u, .217+j*.209, .049, 4.88, .191, blue if j % 5 else frame)
                leaf(u, .134+j*.209, .041, 4.88, .018, web)
            # The wall skirt faces the hall at +3.5 mm. Step the guides out
            # to -4 mm and the lintel and sill to -14 mm at their overlaps.
            bar(u, 4.74, .1085, 5.52, .437, .245, oxide)
            bar(u, .129, .025, 5.188, .122, .078, steel)
            for k in (-1, 1):
                bar(u+2.509*k, 2.366, .038, .16, 4.52, .084, web)
                leaf(u+2.507*k, 1.49, -.013, .099, .31, enamel)
            # A single worn, two-metre-high L2 identification painted on the
            # pier beside the loading bay. No lettering in the CCTV sightline.
            for x, h, w, height in [(-17.66, 3.5, .192, 1.89),
                                    (-17.28, 2.46, .952, .19),
                                    (-16.04, 4.35, .99, .19),
                                    (-15.64, 3.88, .19, .75),
                                    (-16.04, 3.41, .99, .19),
                                    (-16.44, 2.935, .19, .759),
                                    (-16.04, 2.46, .99, .19)]:
                leaf(x, h, .202, w, height, enamel)
            for x, h in [(-17.66, 3.53), (-15.87, 4.35), (-16.39, 2.924)]:
                leaf(x, h, .194, .224, .042, frame)

    boundary('W', [141.88, 146.77, 150.93], [0], [1])
    boundary('W', [161.78, 167.48, 173.13, 179.82, 185.10, 191.69, 197.16],
             [0, 3, 5], [1, 4])
    boundary('N', [-23.12, -18.84, -14.66, -11.12, -4.86, 1.12], [0, 2], [4])
    boundary('E', [141.7, 151.28, 161.47, 171.34, 181.48, 191.76, 197.16],
             [2, 5], [0, 3])

    # The two safety stations back onto EA01 piers 16 and 29. Their original
    # collision stays intact. Wrap the aisle faces and the visible returns,
    # stopping at the door jamb and the wall abutting the back of pier 16.
    def cladding(side, plane, lo, hi, vent=False, pier=True):
        # Coordinates run along the face, away from the existing support.
        # Face the walkway (-X), the south end (-Z) or the north end (+Z).
        def pos(u, h, t):
            if side == 'W':
                return plane-t, grade+h, u
            return u, grade+h, plane+(-t if side == 'S' else t)

        def plate(u, h, t, w, dy, depth, finish):
            dims = (depth, dy, w) if side == 'W' else (w, dy, depth)
            box(pos(u, h, t-depth*.5), dims, finish)

        def paint(u, h, t, w, dy, finish):
            pts = [pos(u+w*i, h+dy*j, t)
                   for i, j in [(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)]]
            part(pts, [(3, 2, 1, 0) if side == 'S' else (0, 1, 2, 3)], finish)

        mid, span = (hi+lo)*.5, hi-lo
        top = 1.11 if pier else 1.017
        count = max(1, round(span/.96))
        pitch = (span-.102)/count
        foot = min(1.07, top-.063)
        # A narrow stainless upper return on the blue-grey impact skirt.
        plate(mid, top*.5, .011, span, top, .026, tar)
        plate(mid, .076, .037, span-.012, .152, .033, frame)
        plate(mid, .157, .043, span-.021, .033, .038, steel)
        plate(mid, foot, .048, span-.012, .082, .041, web)
        paint(mid, foot+.023, .049, span-.078, .013, grey)
        for i in range(count):
            u = mid+(i-(count-1)*.5)*pitch
            plate(u, (foot+.133)/2, .027, pitch-.017, foot-.215, .021, blue)
            paint(u, .275, .028, pitch-.059, .034, frame)
            paint(u, foot-.165, .028, pitch-.059, .043, clay)
            for sign in (-1, 1):
                p = u+sign*(pitch*.5-.068)
                plate(p, .537, .035, .035, .43, .014, web)
                for h in (.218, foot-.083):
                    paint(p, h, .029, .023, .023, grey)
        if pier:
            # The render mesh steps in .30 m between its two wide collars.
            # Cap the ledge, then follow the visible shaft instead of the box
            # collider. The north returns terminate at the existing walls.
            # Butt-joint the return to its west ledge, with no coplanar overlap.
            cut = .324 if side != 'W' and lo == -13.38 else 0
            plate(mid+cut*.5, 1.119, .026, span-.012-cut, .020, .353, steel)
            plate(mid, 7.518, .013, span-.012, .832, .026, frame)
            plane += .30 if side in ('S', 'W') else -.30
            lo += .30
            if side != 'N':
                hi -= .30
            mid, span = (hi+lo)*.5, hi-lo
            plate(mid, 4.11, .020, span, 5.988, .035, frame)
            for sign in (-1, 1):
                p = mid+sign*(span*.5-.091)
                plate(p, 4.11, .053, .114, 5.969, .046, web)
                paint(p, 4.11, .054, .043, 5.883, bitumen)
                for h in (1.38, 4.8, 6.68):
                    paint(p, h, .055, .082, .048, grey)
            for h in (1.69, 4.91, 6.94):
                plate(mid, h, .055, span-.012, .128, .046, steel)
                paint(mid, h+.011, .056, span-.041, .049, bitumen)
            if vent:
                w = span-.751
                plate(mid, 2.528, .035, w+.126, 1.077, .023, blue)
                paint(mid, 2.528, .036, w, .94, recess)
                for i in range(9):
                    plate(mid, 2.117+i*.102, .051, w-.018, .046, .022, web)
                plate(mid, 2.528, .056, .061, .951, .031, steel)

    cladding('W', -13.38, 170.42, 173.42, vent=True)
    cladding('S', 170.42, -13.38, -10.38)
    cladding('N', 173.42, -13.38, -12.35)
    cladding('N', 152.71, -16.84, -15.09, vent=True)
    cladding('W', -15.028, 152.717, 154.947, pier=False)

    # Below the ceiling seal only. Leave EA01's pipe assemblies and hatches
    # alone. A narrow return at the north end connects the two galleries.
    for a, b, c, d in [(-23.34, -13.4, 141.49, 151.01),
                       (-23.34, -13.4, 161.71, 192.43),
                       (-23.34, 1.34, 192.43, 197.34),
                       (-.29, 1.34, 141.48, 192.43)]:
        flat(a, b, c, d, 8.036, bitumen, True)
    for z in [146.77, 167.48, 173.13, 179.82, 185.10, 191.69, 195.62]:
        far = -13.52 if z < 193 else 1.03
        x = (-23.03+far)*.5
        for h, w, depth, finish in [(7.676, .543, .112, tar),
                                     (7.365, .097, .412, frame),
                                     (7.956, .128, .393, frame)]:
            length = far + (23.012 if finish == tar else 23.03)
            box((x, grade+h, z), (length, w, depth), finish)
        beam((-22.67, grade+5.64, z), (-20.95, grade+7.40, z), .168, .221, web)
        box((-22.83, grade+5.75, z), (.437, .443, .384), bitumen)
        if far < 0:
            box((far-.196, grade+7.63, z), (.35, .834, .42), blue)
    # Two ageing service strips, one dead fixture above the phase anomaly.
    for z, finish in [(167.48, ('6f7874', 1)), (185.10, frame),
                      (195.62, ('827967', 1))]:
        x = -19.70 if z > 190 else -17.32
        for k in (-1, 1):
            tube((x+k*.804, grade+7.32, z), (x+k*.804, grade+5.33, z), .026, tar, 6)
        box((x, grade+5.28, z), (2.26, .213, .36), bitumen)
        box((x, grade+5.161, z), (2.37, .036, .434), steel)
        for k in (-1, 1):
            box((x, grade+5.105, z+k*.083), (2.11, .086, .097), finish)


_service_gallery()
