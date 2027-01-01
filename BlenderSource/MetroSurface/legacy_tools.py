"""Metro surface equipment, generated in the hardparts.py modelling environment.

All mounts are the original Metro transforms. Drawing coordinates are millimetres:
u right, v up on the visible face, d out of the face. Each colour pair carries a
finish ID in the alpha channel of the vertex colour.
"""


def _build_metro_tools():
    # Match the finishes on the optical service head and the return-ticket reader.
    coal = ('121c23', 3)
    recess = ('081218', 3)
    rubber = ('27333a', 3)
    gun = ('40535d', 2)
    steel = ('71848a', 2)
    nickel = ('bcc5bd', 2)
    copper = ('b46b3b', 7)
    brass = ('dfb676', 7)
    petrol = ('356968', 0)
    teal = ('508a86', 0)
    enamel = ('e2daba', 0)
    orange = ('d65e31', 0)
    red = ('a7382a', 0)
    glass = ('13333b', 4)
    ink = ('263639', 6)
    paper = ('d7caaa', 6)
    ice = ('74dfe3', 1)
    dim = ('275960', 0)

    def face(origin, u, v, d):
        def point(x, y, z):
            return tuple((origin[i] + x*u[i] + y*v[i] + z*d[i])*.001 for i in range(3))
        return point

    def mesh(vertices, faces, color):
        # The two axes on the player-facing plane give a left-handed local frame.
        part([p(*v) for v in vertices], [tuple(reversed(f)) for f in faces], color)

    def outline(w, h, r, n=1):
        x, y = w/2, h/2
        r = min(x*.99, y*.99, r)
        return [(a*(x-r) + r*cos(t), b*(y-r) + r*sin(t))
                for i, (a, b) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1)))
                for t in ((i+j/n)*pi/2 for j in range(n+1))]

    def loft(rings, color, closed=False):
        n = len(rings[0])
        count = n * len(rings)
        f = []
        for j in range(len(rings) if closed else len(rings)-1):
            for i in range(n):
                a, b = j*n+i, j*n+(i+1) % n
                f.append((a, b, (b+n) % count, (a+n) % count))
        if not closed:
            f += [tuple(reversed(range(n))), tuple(range(count-n, count))]
        mesh([v for ring in rings for v in ring], f, color)

    def plate(x, y, z, w, h, depth, color, r=2, bevel=0, n=1, angle=0):
        a = angle*pi/180
        c, s = cos(a), sin(a)
        profile = [(0, z), (0, z+depth-bevel)]
        if bevel:
            profile.append((bevel, z+depth))
        loft([[(x+u*c-v*s, y+u*s+v*c, d)
               for u, v in outline(w-2*b, h-2*b, max(.2, r-.6*b), n)]
              for b, d in profile], color)

    def radial(x, y, rows, color, n=24, closed=False, phase=0):
        loft([[(x+r*cos(2*pi*j/n+phase), y+r*sin(2*pi*j/n+phase), d)
               for j in range(n)] for r, d in rows], color, closed)

    def disc(x, y, z, r, depth, color, n=20, bevel=0):
        rows = [(r, z), (r, z+depth-bevel)]
        if bevel:
            rows.append((r-bevel, z+depth))
        radial(x, y, rows, color, n)

    def annulus(x, y, z, ri, ro, depth, color, n=24, bevel=0):
        rows = [(ro, z), (ro, z+depth-bevel)]
        if bevel:
            rows.append((ro-bevel, z+depth))
        rows += [(ri, z+depth), (ri, z)]
        radial(x, y, rows, color, n, True)

    def line(a, b, z, width, color):
        x, y = a
        u, v = b
        dx, dy = u-x, v-y
        k = width*.5/sqrt(dx*dx+dy*dy)
        w, h = -dy*k, dx*k
        mesh([(x-w, y-h, z), (u-w, v-h, z), (u+w, v+h, z), (x+w, y+h, z)],
             [(0, 1, 2, 3)], color)

    def stroke(points, z, width, color):
        for a, b in zip(points, points[1:]):
            line(a, b, z, width, color)

    def tick(x, y, z, angle, r0, r1, width, color):
        c, s = cos(angle*pi/180), sin(angle*pi/180)
        line((x+c*r0, y+s*r0), (x+c*r1, y+s*r1), z, width, color)

    def screw(x, y, z, r=4.8):
        disc(x, y, z-.3, r, 1.3, coal, 10)
        disc(x, y, z+.7, r*.76, 1.3, nickel, 8)
        disc(x, y, z+1.7, r*.39, .7, recess, 6)

    def rod(a, b, radius, color, n=10, tip=None):
        tube(p(*a), p(*b), radius*.001, color, n, None if tip is None else tip*.001)

    def cable(knots, radius, color, steps=4, n=8):
        # C1 bend and shared edge loops along each lead, including the strain relief.
        pts = []
        for i in range(len(knots)-1):
            a, b, c, d = [V(knots[max(0, min(i+k, len(knots)-1))]) for k in (-1, 0, 1, 2)]
            for j in range(steps):
                t = j/steps
                pts.append(b + .5*t*((c-a) + t*((2*a-5*b+4*c-d) + t*(3*b-a-3*c+d))))
        pts.append(V(knots[-1]))
        rings = []
        u = V((1, 0, 0))
        for i, pt in enumerate(pts):
            axis = (pts[min(i+1, len(pts)-1)] - pts[max(0, i-1)]).normalized()
            if abs(u.dot(axis)) > .98:
                u = V((0, 1, 0))
            u = (u - axis*u.dot(axis)).normalized()
            v = axis.cross(u)
            rings.append([pt+radius*(u*cos(j*2*pi/n)+v*sin(j*2*pi/n)) for j in range(n)])
        loft(rings, color)

    # Analogue service meter. The needle has passed the red stop, as in metro_b2.
    # Its two captive probes lie inside the original HeldItem collision envelope.
    layer('Tester')
    p = face((-31, 0, 32), (-1, 0, 0), (0, 0, -1), (0, 1, 0))
    plate(0, 16, -64, 234, 444, 48, rubber, 26, 8, 3)
    plate(0, 16, -28, 249, 461, 35, coal, 31, 9, 3)
    plate(0, 16, 5, 240, 450, 12, steel, 27, 4, 3)
    plate(0, 16, 15, 235, 445, 28, petrol, 26, 7, 3)
    plate(0, 17, 40, 209, 411, 8, enamel, 15, 3, 2)
    for side in (-1, 1):
        for y in (-151, 183):
            plate(side*112, y, -65, 39, 100, 110, rubber, 12, 6, 2)
            plate(side*112, y, 40, 32, 80, 12, orange, 7, 3)
            for i in range(4):
                plate(side*112, y-21+i*14, 51, 29, 6, 4, coal, 1)
        for y in (-105, 45):
            plate(side*132, y, 3, 74, 34, 17, gun, 8, 3)
        for i in range(7):
            plate(side*113, -59+i*14, 38, 17, 9, 11, rubber, 3, 2)

    # Porcelain gauge, two scales, a thin overshooting needle and an overload LCD.
    plate(0, 134, 46, 195, 156, 16, coal, 18, 5, 3)
    plate(0, 134, 60, 183, 143, 7, nickel, 13, 2, 2)
    plate(0, 134, 65, 172, 133, 4, glass, 10, 1)
    plate(0, 137, 68, 161, 112, 3, paper, 10, 1)
    for i in range(31):
        a = 43+i*94/30
        tick(0, 75, 71.5, a, 93 if i % 5 == 0 else 101, 107, 2.6 if i%5 == 0 else 1.2,
             red if i < 6 else ink)
        if i % 2 == 0:
            tick(0, 75, 71.5, a, 79, 84, 1.8, petrol)
    for r, color in ((89, ink), (78, petrol)):
        stroke([(r*cos(i*pi/180), 75+r*sin(i*pi/180)) for i in range(43, 138, 2)], 71.6, 1.4, color)
    stroke([(-7, 140), (0, 124), (7, 140)], 71.8, 3.8, ink)
    tick(0, 75, 74, 37, 0, 96, 3.5, red)
    disc(0, 77, 70, 12, 7, coal, 16, 2)
    disc(0, 77, 76, 6, 3, brass, 12)
    plate(0, 39, 47, 84, 28, 8, rubber, 6, 3)
    plate(0, 39, 54, 75, 21, 3, glass)
    stroke([(-15, 32), (-15, 46), (-4, 46), (-4, 32), (-15, 32)], 57.6, 2.5, ice)
    stroke([(4, 46), (4, 32), (16, 32)], 57.6, 2.5, ice)
    for side in (-1, 1):
        for y in (-173, 32, 213):
            screw(83*side, y, 47.8, 5)

    # Range selector and knurled index. The undercut makes the flutes read in silhouette.
    disc(0, -52, 47, 72, 6, coal, 32, 2)
    for i in range(28):
        tick(0, -52, 53.6, i*360/28, 54 if i%2 == 0 else 60, 68, 5 if i%2 == 0 else 2,
             orange if i < 5 else enamel)
    annulus(0, -52, 52, 44, 52, 8, nickel, 28, 2)
    radial(0, -52, [(45, 52), (43, 69), (39, 78)], rubber, 28)
    for i in range(14):
        t = i*2*pi/14
        plate(43*cos(t), -52+43*sin(t), 58, 8, 7, 14, gun, 1, 1, 1, i*360/14)
    plate(0, -52, 75, 88, 27, 24, coal, 9, 5, 2, 51)
    plate(0, -52, 97, 74, 18, 9, steel, 5, 3, 1, 51)
    tick(0, -52, 106.6, 51, 9, 31, 7, orange)
    for i, x in enumerate((-69, 0, 69)):
        shade = (red, red, coal)[i]
        disc(x, -151, 47, 19, 8, gun, 16, 3)
        annulus(x, -151, 54, 9, 15, 9, shade, 14)
        disc(x, -151, 54, 8, 5, recess, 12)
        if i == 1:
            annulus(x, -151, 58, 4, 7, 3, brass, 12)

    # Show polarity on the ceramic rather than relying only on the lead colour.
    line((-47, -151), (-33, -151), 48.6, 3, red)
    line((-40, -158), (-40, -144), 48.6, 3, red)
    line((33, -151), (47, -151), 48.6, 3, ink)
    for side, shade in ((-1, red), (1, coal)):
        u = 148*side
        rod((u, -105, 30), (u, 70, 30), 13, shade, 12)
        for y in (-106, -94, -82, -70, 42, 53):
            rod((u, y, 30), (u, y+5, 30), 15, rubber)
        rod((u, 66, 30), (u, 78, 30), 22, shade, 16)
        rod((u, 78, 30), (u, 134, 30), 15, shade, 12, 6)
        rod((u, 134, 30), (u, 194, 30), 4, nickel, 10, 1)
        for y in (-95, 35):
            plate(u, y, 20, 39, 20, 30, gun, 6, 4)
            line((u-9, y), (u+9, y), 50.5, 5, nickel)
        rod((u, -104, 30), (u, -143, 30), 10, rubber, 10, 6)
        disc(side*69, -151, 57, 10, 19, shade, 12, 3)
        cable([(u, -138, 30), (u, -236, 25), (side*112, -277, -32),
               (side*57, -280, -45), (side*26, -233, 2), (side*64, -181, 77),
               (side*69, -151, 75)], 5.5, shade, 5)
    # Rear battery door is visible after the player throws the instrument.
    plate(0, 0, -65.5, 162, 242, 5, gun, 16)
    for i in range(7):
        plate(0, 119+i*10, -67, 91, 6, 5, recess, 1)

    # Two write-protected memory disks. Keep the steel shutter and corner notch
    # in the same family, but let the player tell a personal copy from a train log.
    for backup in (True, False):
        layer('DiskBackup' if backup else 'DiskLog')
        k = -1 if backup else 1
        p = face((0, 0, 0), (k, 0, 0), (0, 0, k), (0, 1, 0))
        resin = ('304c5c', 0) if backup else ('813e31', 0)
        band = petrol if backup else orange
        for low, high, inset, color in ((0, 13, 2, gun), (12, 17, 0, coal), (16, 29, 1, resin)):
            rings = []
            for z, w in ((low, inset), (high-2, inset), (high, inset+2)):
                a = 149-w
                rings.append([(u, v, z) for u, v in (
                    (-a+7, -a), (a-7, -a), (a, -a+7), (a, a-30),
                    (a-30, a), (-a+7, a), (-a, a-7), (-a, -a+7))])
            loft(rings, color)
        # Stamped sliding shutter, with an actual open window over the head track.
        plate(-3, 98, 28, 218, 94, 3, coal, 6)
        plate(27, 98, 30, 35, 85, 3, gun, 3)
        plate(27, 98, 32, 25, 71, 2, recess, 2)
        for x, w in ((-40, 94), (67, 37)):
            plate(x, 100, 31, w, 94, 5, nickel, 3, 1)
        for y in (59, 141):
            plate(27.7, y, 31, 43, 12, 5, nickel, 1, 1)
        for i in range(4):
            line((-76+i*5, 74), (-76+i*5, 127), 36.5, 2, steel)
        for x in (-101, 95):
            plate(x, 98, 30, 8, 77, 3, steel, 2)
        for x in (-127, 127):
            for y in (71, -49):
                screw(x, y, 28.8, 5)
            for i in range(6):
                plate(x, 5+i*7, 28, 19, 3, 2, gun, 1)
        plate(-125, -122, 28, 21, 24, 4, recess, 3)
        plate(-125, -116, 31, 17, 9, 4, orange, 2)
        # Serial strip, readout and write index.
        plate(-9, -49, 28, 209, 181, 3, coal, 9)
        plate(-9, -48, 30, 201, 173, 3, paper, 6)
        plate(-9, 22, 32.6, 199, 28, 1.4, band, 4)
        line((-104, -68), (84, -68), 33.6, 1.5, ink)
        for i, w in enumerate((2, 3, 1, 2, 1, 1, 3, 1, 2, 3, 2, 1, 1, 2, 2, 3, 1, 3, 1, 1, 2, 1)):
            x = -98+i*4.3
            line((x, -104), (x, -76), 33.6, w, ink)
        plate(-8, -120, 32.6, 183, 12, 3, glass, 3)
        line((-94, -120), (60, -120), 36.2, 5, ice)
        for x in (65, 72, 79):
            line((x, -123), (x, -117), 36.2, 3, ice)
        for i in range(5):
            line((-100+7*i, 14), (-91+7*i, 29), 34.55, 3.2, enamel)

        if backup:
            # Hand-lettered tag: 别再弄丢了. No external fonts or textures.
            note = (
                (((1, 9), (1, 6), (5, 6), (5, 9), (1, 9)),
                 ((3, 6), (2.5, 3), (.5, .5)), ((1, 4), (5.5, 4), (5, .8), (3.8, 1)),
                 ((7, 8), (7, 2.7)), ((9.5, 10), (9.4, .5), (8, 1))),
                (((.5, 9.5), (9.5, 9.5)), ((2, 0), (2, 7), (8.5, 7), (8.5, .5), (7, .8)),
                 ((5, 9.5), (5, 2.6)), ((2, 4.9), (8.5, 4.9)), ((0, 2.6), (10, 2.6))),
                (((1, 9.5), (9, 9.5)), ((1.8, 7.4), (8.3, 7.4)), ((5, 9.5), (5, 5.5)),
                 ((1, 5.4), (9, 5.4)), ((.2, 3.1), (9.9, 3.1)),
                 ((3.4, 4.7), (3, 1.8), (1.2, .2)), ((7, 4.8), (7, .2))),
                (((8.5, 10), (5.4, 9.4), (1.5, 9)), ((.9, 7), (9.1, 7)),
                 ((5, 9.4), (5, 5)), ((0, 5), (10, 5)), ((.6, 3.2), (9.5, 3.2)),
                 ((4.3, 3.2), (1.7, .5), (8.4, 1)), ((6.6, 2.4), (9, .1))),
                (((.9, 9.4), (9.1, 9.4), (5.1, 6.1), (5.1, .5), (3.2, 1)),),
            )
            for i, glyph in enumerate(note):
                for path in glyph:
                    stroke([(-99+i*33+2.78*x+.16*y, -46+3.5*y+i*1.2) for x, y in path],
                           33.9, 2.4, ink)
            # A split key ring threaded through an eyelet, not a free-floating key.
            annulus(118, -122, 28, 6, 12, 6, brass, 16, 1.5)
            disc(118, -122, 28.8, 6, .9, recess, 12)
            annulus(113, -102, 32, 17, 21, 4, nickel, 20, 1)
            annulus(105, -69, 35, 12, 23, 7, brass, 16, 2)
            plate(100, -6, 35, 16, 102, 7, brass, 2, 1)
            plate(96, -6, 41, 3, 95, 2, copper, 1)
            for y, w in ((36, 16), (23, 10), (9, 12)):
                plate(107+w/2, y, 35, w, 9, 7, brass, 2, 1)
            plate(101, -47, 35, 30, 7, 7, brass, 1, 1)
            for y in (-82, -92):
                line((13, y), (61 if y == -82 else 48, y), 33.6, 2, ink)
        else:
            # Rail pictogram next to tomorrow's arrival mark (the log says “tomorrow”).
            plate(-66, -30, 32.6, 58, 48, 2.1, ink, 9, 0, 2)
            for x in (-78, -54):
                plate(x, -25, 34, 20, 14, 1.4, paper)
                disc(x, -43, 34, 3.8, 2, ice, 10)
                line((x, -51), (x+(-8 if x < -66 else 8), -62), 35, 3.5, ink)
            line((-82, -58), (-50, -58), 35, 3.5, ink)
            for a, b in (((-10, -9), (-10, -53)), ((-10, -9), (10, -9)),
                         ((10, -9), (19, -18)), ((19, -18), (19, -44)),
                         ((19, -44), (10, -53)), ((10, -53), (-10, -53)),
                         ((28, -32), (51, -32)), ((39.5, -20), (39.5, -44)),
                         ((58, -20), (70, -9)), ((70, -9), (70, -53))):
                line(a, b, 33.8, 5, ink)
            line((9, -88), (75, -88), 33.6, 4, orange)
            for x in (12, 38, 72):
                disc(x, -88, 33.8, 6, 1, ink, 12)
                disc(x, -88, 34.6, 3, 1, paper, 10)
            plate(124, -119, 28, 24, 21, 4, recess)
            plate(124, -125, 31, 17, 8, 4, nickel)
            for i in range(4):
                plate(116, -97+i*8, 28, 36, 4, 4, orange, 1, 1)

    # Scannable phase residue used to duplicate the disk, misleading players.
    # Give it a toroidal coil and a caged optical pickup inside its existing box.
    layer('DiskPhase')
    p = face((0, 0, 0), (1, 0, 0), (0, 0, 1), (0, 1, 0))
    radial(0, 0, [(85, -56), (99, -45), (99, -30), (91, -21), (86, -13)], gun, 32)
    annulus(0, 0, -39, 76, 95, 16, copper, 32)
    annulus(0, 0, -25, 54, 90, 42, coal, 36, 4)
    annulus(0, 0, -2, 44, 53, 20, nickel, 36, 3)
    annulus(0, 0, -9, 32, 44, 29, ice, 32)
    radial(0, 0, [(31, -9), (31, 27), (25, 37), (15, 42)], glass, 16)
    disc(0, 0, 42, 13, 3, ice, 16, 1)
    for i in range(24):
        a = i*15
        c, s = cos(a*pi/180), sin(a*pi/180)
        plate(73*c, 73*s, 13, 34, 14, 21, copper, 4, 3, 1, a)
        line((60*c, 60*s), (85*c, 85*s), 34.5, 3, brass)
    for i in range(3):
        a = i*120+90
        c, s = cos(a*pi/180), sin(a*pi/180)
        plate(98*c, 98*s, -47, 39, 57, 95, petrol, 9, 5, 1, a)
        plate(75*c, 75*s, 40, 79, 39, 13, steel, 9, 3, 1, a)
        screw(97*c, 97*s, 53, 9)
        plate(58*c, 58*s, 52, 25, 12, 4, ice, 2, 1, 1, a)

    # Platform charging post. The original 360 x 170 mm luminous window and
    # RequiresPower renderer stay in place, tilted 25 degrees from vertical.
    layer('Charger')
    p = face((0, 0, 0), (-1, 0, 0), (0, 0, -1), (0, 1, 0))
    plate(0, 0, 0, 694, 574, 73, rubber, 77, 10, 2)
    plate(0, 0, 65, 692, 566, 47, steel, 75, 14, 2)
    plate(0, 0, 103, 644, 524, 57, coal, 66, 12, 2)
    for side in (-1, 1):
        for z in (-208, 208):
            screw(side*280, z, 112, 17)

    p = face((0, 0, 0), (-1, 0, 0), (0, 1, 0), (0, 0, 1))
    plate(0, 753, -272, 574, 1270, 444, gun, 62, 30, 2)
    plate(0, 757, -244, 594, 1224, 417, petrol, 70, 27, 3)
    plate(0, 751, 151, 541, 1156, 41, coal, 54, 15, 2)
    # Ribbed rubber end guards, exposed fasteners and two carrying rails.
    for side in (-1, 1):
        x = side*277
        plate(x, 725, -197, 72, 1177, 350, rubber, 31, 14, 2)
        plate(x, 701, -39, 68, 1137, 177, teal, 26, 11, 2)
        for y in (243, 1181):
            plate(x, y, 125, 71, 130, 71, gun, 24, 10, 2)
            screw(x, y, 196, 11)
        rod((x, 289, 158), (x, 1130, 158), 21, steel, 12)
        for y in (291, 499, 1002, 1110):
            rod((x, y, 158), (x, y+34, 158), 25, copper, 12)
        for i in range(8):
            plate(x, 612+i*32, 134, 55, 22, 52, rubber, 7, 4)
        for i in range(3):
            plate(side*304, 331+i*50, -150, 32, 21, 174, steel, 6, 2)
    # Exchangeable intake cassette and louvres.
    plate(0, 434, 185, 467, 465, 33, teal, 47, 12, 2)
    plate(0, 425, 213, 401, 309, 16, gun, 34, 6, 2)
    plate(0, 425, 225, 369, 282, 10, recess, 26, 3, 2)
    for i in range(9):
        y = 307+i*29
        plate(0, y, 230, 347, 16, 25, gun, 6, 5)
        line((-160, y+3), (160, y+3), 255.7, 3, steel)
    for x in (-105, 105):
        plate(x, 423, 232, 12, 276, 27, rubber, 4, 2)
    plate(0, 613, 215, 196, 47, 11, coal, 8, 3)
    for i in range(6):
        line((-84+i*29, 598), (-61+i*29, 627), 227, 14, orange)
    for x in (-190, 190):
        for y in (242, 610):
            screw(x, y, 218, 11)

    # Keyed five-contact receptacle, quarter-turn retaining dogs and exposed gasket.
    plate(0, 1014, 178, 503, 662, 42, enamel, 57, 13, 3)
    plate(0, 1005, 217, 459, 485, 18, petrol, 60, 8, 3)
    for x in (-192, 192):
        for y in (799, 1211):
            screw(x, y, 235, 11)
    radial(0, 1000, [(198, 222), (198, 243), (187, 254), (177, 254)], coal, 36)
    annulus(0, 1000, 248, 147, 177, 23, steel, 36, 8)
    annulus(0, 1000, 247, 125, 148, 33, copper, 36, 5)
    annulus(0, 1000, 252, 105, 125, 21, rubber, 36)
    disc(0, 1000, 253, 104, 7, recess, 32)
    for i in range(8):
        a = i*pi/4
        screw(162*cos(a), 1000+162*sin(a), 271, 8)
    for i in range(4):
        angle = 45+i*90
        c, s = cos(angle*pi/180), sin(angle*pi/180)
        plate(c*135, 1000+s*135, 264, 63, 48, 33, gun, 11, 6, 1, angle)
        plate(c*136, 1000+s*136, 296, 33, 13, 5, orange, 3, 1, 1, angle)
    for x, y, r in ((-51, 1038, 26), (51, 1038, 26), (0, 976, 22),
                    (-46, 946, 13), (46, 946, 13)):
        annulus(x, y, 259, r*.68, r, 13, enamel, 16, 2)
        disc(x, y, 259, r*.48, 29, brass, 16, 4)
    plate(0, 1291, 217, 327, 77, 17, coal, 12, 5)
    for side in (-1, 1):
        for i in range(3):
            line((side*(55+i*31), 1275), (side*(74+i*31), 1307), 235, 11, enamel)
    # Enamel high voltage symbol rendered as real, non-overlapping facets.
    mesh([(-6, 1321, 235), (21, 1321, 235), (-2, 1297, 235),
          (21, 1297, 235), (-16, 1261, 235), (-3, 1286, 235), (-23, 1286, 235)],
         [(0, 6, 5, 2, 1), (2, 5, 4, 3)], orange)
    # The tether runs down the right shoulder to the holster. The grip has
    # a full cut-through hand opening rather than a painted slot.
    plate(211, 727, 210, 51, 59, 37, gun, 11, 5)
    disc(211, 727, 243, 24, 22, brass, 12, 3)
    cable([(211, 727, 259), (217, 680, 292), (248, 468, 293),
           (275, 271, 267), (331, 216, 173), (368, 267, 90),
           (372, 465, 98), (372, 779, 99)], 20, rubber, 6, 10)
    for y in (688, 720, 752):
        rod((372, y, 99), (372, y+20, 99), 26, gun)
    plate(347, 985, -95, 87, 368, 95, coal, 27, 13, 2)
    for y in (837, 1132):
        plate(311, y, -133, 126, 59, 108, steel, 17, 7)
    plate(373, 918, 64, 73, 308, 73, orange, 32, 13, 2)
    plate(373, 939, 73, 65, 192, 72, rubber, 20, 8, 2)
    for i in range(5):
        plate(373, 876+i*30, 133, 57, 13, 17, gun, 5, 4)
    plate(372, 1078, -9, 88, 93, 163, enamel, 22, 9, 2)
    plate(372, 797, -4, 74, 61, 127, gun, 15, 7, 2)
    disc(373, 1077, 149, 23, 11, red, 18, 5)

    # Upper housing slopes to meet the actual mesh plane, leaving the red/green
    # material exposed through four windows in a battery-shaped escutcheon.
    plate(0, 1435, -278, 604, 431, 342, gun, 60, 24, 3)
    plate(0, 1477, -238, 621, 378, 331, petrol, 61, 22, 3)
    plate(0, 1630, -262, 488, 97, 344, coal, 43, 12, 3)
    for x in (-257, 257):
        plate(x, 1480, -208, 115, 357, 318, teal, 48, 20, 2)
        for i in range(4):
            plate(x, 1410+i*39, 100, 76, 20, 28, gun, 7, 4)
    # The intake on either shoulder is visible from both platform approaches.
    for side in (-1, 1):
        p = face((-side*309, 1476, -50), (0, 0, -side), (0, 1, 0), (-side, 0, 0))
        plate(0, 0, 0, 239, 172, 13, gun, 22, 5, 2)
        plate(0, 0, 11, 168, 140, 5, recess, 18, 2)
        for i in range(6):
            plate(0, -51+i*20, 14, 147, 10, 13, steel, 4, 3)
        for x in (-99, 99):
            screw(x, 0, 13, 9)
        line((-61, -112), (61, -112), 6.5, 8, orange)
    # Rear service cover, intake and hinged hatch.
    p = face((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, -1))
    plate(0, 839, 256, 447, 946, 32, coal, 39, 9, 2)
    plate(0, 838, 282, 413, 904, 19, petrol, 31, 8, 2)
    plate(0, 1055, 295, 334, 309, 14, recess, 22, 4)
    for i in range(8):
        plate(0, 926+i*36, 304, 306, 18, 15, gun, 6, 4)
    for y in (502, 1136):
        plate(-211, y, 272, 49, 131, 40, steel, 8, 4)
        screw(180, y, 301, 10)
    a = 25*pi/180
    p = face((0, 1500, 172), (-1, 0, 0), (0, cos(a), -sin(a)), (0, sin(a), cos(a)))
    plate(0, 0, -127, 501, 297, 103, enamel, 51, 17, 3)
    plate(0, 0, -36, 454, 255, 24, gun, 39, 9, 3)
    for side in (-1, 1):
        plate(0, side*85, -21, 415, 57, 48, coal, 14, 5, 2)
        plate(side*180, 0, -21, 57, 167, 47, coal, 12, 5, 2)
        plate(0, side*59, 11, 316, 14, 13, steel, 4, 2)
        for v in (-87, 87):
            screw(side*182, v, 27, 7)
    for i in (-1, 0, 1):
        plate(i*76, 0, 11, 10, 112, 12, coal, 1)
    plate(165, 0, 14, 32, 52, 19, nickel, 5, 3)


_build_metro_tools()
