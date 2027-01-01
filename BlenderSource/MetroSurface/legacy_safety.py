"""Salvage at the upper platform, executed by retrofit.py with hardparts.py.

Drawing dimensions in mm, (right, up, out). Convert to the existing FBX axes
and import scale in each layer. Both detail levels use the exact same mount.
"""


def _safety_salvage():
    dark = ('0c181e', 3)
    rubber = ('253336', 3)
    webbing = ('494e46', 3)
    slate = ('34474e', 2)
    steel = ('829399', 2)
    rim = ('c2c9bf', 2)
    brass = ('cea66a', 7)
    copper = ('ac6b45', 7)
    rust = ('72402e', 0)
    porcelain = ('e4ddc4', 0)
    paper = ('e6d9b6', 6)
    ink = ('273535', 6)
    mint = ('85c9c3', 0)
    teal = ('386b6a', 0)
    kelp = ('335354', 0)
    panel = ('b53b30', 0)
    vermilion = ('cf4432', 0)
    oxblood = ('722723', 0)
    orange = ('cf6236', 0)
    glass = ('11333d', 4)

    def mesh(vertices, faces, color):
        part([point(*v) for v in vertices], [tuple(reversed(f)) for f in faces], color)

    def shell(rows, color, loop=False):
        size = len(rows[0])
        faces = []
        for j in range(len(rows) if loop else len(rows)-1):
            a = j*size
            b = ((j+1) % len(rows))*size
            for i in range(size):
                k = (i+1) % size
                faces.append((a+i, a+k, b+k, b+i))
        if not loop:
            end = size*len(rows)
            faces += [tuple(reversed(range(size))), tuple(range(end-size, end))]
        mesh([p for row in rows for p in row], faces, color)

    def plate(shape, d0, d1, color):
        shell([[(x, y, z) for x, y in shape] for z in (d0, d1)], color)

    def square(x, y, z, w, h, depth, color, angle=0):
        c, s = cos(angle), sin(angle)
        plate([(x+i*w*c/2-j*h*s/2, y+i*w*s/2+j*h*c/2)
               for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], z, z+depth, color)

    def stroke(a, b, z, w, color):
        x, y = a
        u, v = b
        t = w*.5 / sqrt((u-x)**2+(v-y)**2)
        i, j = (y-v)*t, (u-x)*t
        mesh([(x-i, y-j, z), (u-i, v-j, z), (u+i, v+j, z), (x+i, y+j, z)],
             [(0, 1, 2, 3)], color)

    def dial(x, y, profile, color, n=0, hole=False):
        n = n or (24 if near else 12)
        shell([[(x+r*cos(i*2*pi/n), y+r*sin(i*2*pi/n), z)
                for i in range(n)] for r, z in profile], color, hole)

    def bezel(x, y, z, r, w, h, color, n=0):
        rows = [(r, z), (r, z+h)]
        if near:
            rows[1] = (r, z+h*.68)
            rows.append((r-w*.35, z+h))
        rows += [(r-w, z+h), (r-w, z)]
        dial(x, y, rows, color, n, True)

    def rivet(x, y, z, r=3.5):
        dial(x, y, [(r, z), (.83*r, z+1.8)], rim, 8)
        stroke((x-r*.51, y-r*.32), (x+r*.51, y+r*.32), z+2.1, r*.34, dark)

    def shaft(a, b, r, color, tip=None, n=0):
        tube(point(*a), point(*b), r*unit, color, n or (12 if near else 7),
             None if tip is None else tip*unit)

    def tank(profile, color, n=0):
        n = n or (32 if near else 16)
        shell([[(r*cos(i*2*pi/n), y, -r*sin(i*2*pi/n)) for i in range(n)]
               for y, r in profile], color)

    def wrap(points, r, color):
        # Bend the label and the ink separately around the same cylinder.
        verts = [(r*sin(x/85), y, r*cos(x/85)) for x, y in points]
        mesh(verts, [tuple(range(len(verts)))], color)

    def band(x, y, w, h, r, color):
        n = max(1, int(w/(9 if near else 18)))
        for i in range(n):
            left = x-w/2+w*i/n
            right = x-w/2+w*(i+1)/n
            wrap([(left, y-h/2), (right, y-h/2), (right, y+h/2), (left, y+h/2)], r, color)

    for near in (True, False):
        layer('ScrapExtinguisher' if near else 'ScrapExtinguisherFar')
        unit = .001/78.877426

        def point(u, v, d):
            # Root rotation (-90,35,0). Base is 10 mm below the old pivot.
            return (d*unit, -u*unit, (v-10)*unit)

        # Pressed steel pressure vessel, rolled bead and rubber boot.
        tank([(0, 76), (6, 86), (27, 86), (36, 80)], rubber)
        tank([(24, 79), (38, 85), (320, 85), (346, 81), (365, 69),
              (382, 49), (389, 26)], vermilion)
        tank([(28, 86), (32, 88), (39, 88), (43, 85)], oxblood)
        tank([(65, 85), (67, 87), (75, 87), (77, 85)], panel)
        tank([(309, 85), (310, 88), (324, 88), (327, 84)], slate)
        tank([(383, 31), (391, 36), (402, 36), (409, 24)], oxblood)
        tank([(405, 23), (411, 28), (435, 28), (438, 23)], brass, 8)
        tank([(427, 19), (468, 19), (473, 15)], slate, 10)
        if near:
            tank([(314, 88), (315, 89), (319, 89), (320, 88)], steel)
            tank([(395, 36), (398, 38), (403, 37)], copper)
            for i in range(18):
                t = i*pi/9
                shaft((84*cos(t), 9, 84*sin(t)), (84*cos(t), 25, 84*sin(t)), 4, dark, n=6)
            for i in range(3):
                band(-33, 299-i*6, 25+i*6, 3, 85.6, oxblood)
            # Uneven chips, exposing the primer and the dark steel below it.
            for x, y, w in ((-82, 276, 18), (-78, 266, 11), (-97, 292, 10),
                            (73, 88, 22), (-53, 55, 14), (107, 152, 23), (97, 161, 13)):
                wrap([(x, y-3), (x+w*.6, y-6), (x+w, y+1), (x+w*.28, y+4)], 86, rust)
                wrap([(x+2, y-2), (x+w*.65, y-4), (x+w*.75, y+1)], 86.7, steel)

        # Curved instruction label. The flame and the jet remain legible at LOD1.
        band(0, 196, 127, 200, 86.2, porcelain)
        band(0, 280, 127, 30, 87.1, oxblood)
        band(0, 110, 127, 24, 87.1, teal)
        for i in range(4):
            x = -52+i*11
            wrap([(x, 271), (x+6, 271), (x+14, 289), (x+8, 289)], 88, paper)
        for points in (
                [(-4, 177), (4, 213), (20, 247), (24, 213)],
                [(-4, 177), (23, 208), (40, 221), (36, 193), (27, 177)],
                [(-4, 177), (-12, 189), (-12, 217), (8, 197)]):
            wrap(points, 89.5, panel)
        wrap([(4, 177), (13, 197), (19, 204), (22, 187), (21, 177)], 91.5, paper)
        wrap([(-45, 246), (-25, 228), (-39, 221), (-51, 241)], 88, ink)
        for i in range(3):
            x = -31+i*7
            wrap([(x, 220), (x+4, 220), (x+16, 208+i*4), (x+11, 208+i*4)], 88, teal)
        band(0, 170, 99, 4, 87.8, ink)
        if near:
            for i, w in enumerate((95, 71, 82)):
                band(-48+w/2, 157-i*10, w, 3.1, 87.8, ink)
            for i, w in enumerate((2, 4, 1, 3, 1, 4, 2, 2, 1, 4, 1, 2)):
                band(-53+i*6, 110, w, 15, 88.1, paper)
            for i in (0, 1):
                band(28, 285-i*9, 45, 3.7, 88, paper)
            # Torn bottom lip of the service label.
            wrap([(42, 96), (63.8, 96), (63.8, 126), (56, 110)], 88.8, vermilion)
            wrap([(42, 96), (55, 109), (49, 111)], 89, brass)

        # Two stamped levers with a through-gap, safety pin, crimp and broken seal.
        plate([(-30, 453), (-7, 452), (28, 451), (126, 430), (130, 444),
               (33, 467), (14, 472), (-30, 471)], -15, 15, slate)
        plate([(-35, 468), (-11, 462), (18, 478), (117, 510), (126, 518),
               (115, 529), (7, 496), (-35, 487)], -17, 17, panel)
        plate([(44, 452), (130, 431), (137, 444), (47, 465)], -19, 19, rubber)
        shaft((-17, 475, -21), (-17, 475, 26), 8, brass)
        bezel(-25, 478, 24, 18, 4, 4, brass, 16 if near else 10)
        shaft((-39, 469, 27), (-49, 442, 27), 2, orange)
        plate([(-63, 413), (-43, 417), (-40, 446), (-56, 441)], 25, 30, orange)
        if near:
            for i in range(4):
                stroke((-58, 420+i*4), (-47, 422+i*4), 30.5, 1.8, paper)
            for i in range(6):
                stroke((58+i*11, 452-i*2.6), (62+i*11, 459-i*2.6), 19.8, 3.5, steel)

        # Gauge sits proud of the regulator. Red sectors, green operating range.
        shaft((0, 430, 16), (0, 430, 56), 14, copper)
        dial(0, 430, [(30, 46), (34, 49), (34, 58), (30, 65)], slate)
        bezel(0, 430, 59, 34, 6, 9, rim)
        dial(0, 430, [(28, 64), (28, 66)], paper)
        for i in range(17 if near else 8):
            a = (-26+232*i/(16 if near else 7))*pi/180
            c, s = cos(a), sin(a)
            stroke((17*c, 430+17*s), (24*c, 430+24*s), 66.6, 3 if near else 5,
                   teal if 1 < a < 2.1 else panel)
        stroke((-3, 426), (14, 443), 67.5, 2.8, ink)
        dial(0, 430, [(4, 66), (4, 69)], brass, 8)
        # A braided hose exits behind the valve and hangs in a spring clip.
        shaft((0, 442, -15), (0, 442, -49), 14, brass)
        knots = [(0, 442, -42), (24, 443, -57), (69, 438, -67), (97, 423, -65),
                 (115, 400, -56), (126, 368, -44), (128, 326, -24), (125, 275, -6),
                 (134, 225, 9), (147, 191, 13)]
        rings = []
        n = 10 if near else 6
        for i, pt in enumerate(knots):
            t = (V(knots[min(i+1, len(knots)-1)]) - V(knots[max(i-1, 0)])).normalized()
            a = t.cross(V((0, 0, 1))).normalized()
            b = t.cross(a)
            rings.append([V(pt)+12*(cos(j*2*pi/n)*a+sin(j*2*pi/n)*b) for j in range(n)])
        shell(rings, rubber)
        square(103, 316, -37, 65, 18, 21, steel)
        shaft((126, 331, -26), (127, 304, -16), 17, slate)
        shaft((145, 198, 12), (153, 171, 15), 16, brass)
        shaft((152, 173, 15), (162, 74, 18), 12, dark, 26)
        shaft((162, 80, 18), (163, 68, 18), 28, rubber)
        if near:
            for i in range(4):
                shaft((154+i, 160-i*9, 15), (154+i, 155-i*9, 15), 16+i, slate)
            shaft((163, 68, 18), (163, 67, 18), 21, dark)
            rivet(98, 316, -16)

    for near in (True, False):
        layer('ScrapMask' if near else 'ScrapMaskFar')
        unit = .001/33.757824

        def mount(u, v, d):
            # Face up. Original local Z centre is -0.00441852 at this import scale.
            return (-u*unit, d*unit, (-149.16-v)*unit)

        point = mount
        # Stiff sealing skirt and the pressed, tapering rubber face piece.
        half = [(0, -112), (32, -105), (61, -81), (82, -54), (94, -7),
                (99, 46), (90, 78), (65, 98), (27, 107), (0, 109)]
        outline = half + [(-x, y) for x, y in reversed(half[1:-1])]

        def mask(rows, color):
            shell([[(x*sx, y*sy+offset, z) for x, y in outline] for sx, sy, z, offset in rows], color)

        mask([(.93, .93, -100, 0), (1.01, 1, -92, 0), (1.02, 1, -78, 0),
              (.96, .97, -73, 0)], dark)
        mask([(.96, .96, -77, 0), (1, .985, -67, 0), (.96, .94, -52, 0),
              (.91, .91, -32, 0), (.90, .87, -11, 0), (.73, .75, 16, 3)], rubber)
        mask([(.94, .91, -40, 0), (.95, .92, -32, 0), (.91, .87, -25, 0)], kelp)
        mask([(.79, .82, 0, 3), (.69, .74, 19, 2), (.52, .52, 28, -6)], kelp)
        # Rolled nose bridge and exhalation valve.
        shell([[(x*s, y*s+shift, z) for x, y in
                ((-25, -79), (25, -79), (42, -53), (39, -35),
                 (14, 15), (10, 38), (-10, 38), (-14, 15), (-39, -35), (-42, -53))]
               for s, shift, z in ((1, 0, 1), (.93, 0, 27), (.72, -12, 48))], rubber)
        dial(0, -55, [(36, 20), (36, 47), (30, 57)], dark)
        bezel(0, -55, 52, 31, 6, 10, steel)
        dial(0, -55, [(24, 53), (24, 58)], dark)
        for i in range(-2, 3):
            w = sqrt(24*24-(i*8)**2)
            # Recess the grille 1 mm below the bezel, including its low-LOD chords.
            square(0, -55+i*8, 57, 2*w, 3.5, 4, slate)
        if near:
            for y in (-15, -5, 5):
                stroke((-9, y), (9, y), 48.6, 2.5, slate)

        # Flattened head harness with asymmetric buckles. The free ends lie on
        # the ground, instead of rigid loops that would only make sense worn.
        for side in (-1, 1):
            for high in (False, True):
                y = 50 if high else -42
                down = 1 if high else -1
                path = [(side*78, y, -48), (side*106, y+down*7, -62),
                        (side*125, y+down*16, -84), (side*152, y+down*(12+side*7), -93),
                        (side*167, y+down*4, -94), (side*(177 if high else 157), y-down*22, -94)]
                width = 12 if high else 9
                # A continuous swept ribbon avoids detached wedges at each bend.
                if near:
                    curved = [path[0]]
                    for a, b in zip(path, path[1:]):
                        curved += [tuple((3*u+v)/4 for u, v in zip(a, b)),
                                   tuple((u+3*v)/4 for u, v in zip(a, b))]
                    path = curved+[path[-1]]
                strips = []
                for i, (x, v, d) in enumerate(path):
                    a, b = path[max(0, i-1)], path[min(i+1, len(path)-1)]
                    k = width/sqrt((a[0]-b[0])**2+(a[1]-b[1])**2)
                    dx, dy = (a[1]-b[1])*k, (b[0]-a[0])*k
                    strips.append([(x-dx, v-dy, d-5), (x+dx, v+dy, d-5),
                                   (x+dx, v+dy, d+5), (x-dx, v-dy, d+5)])
                shell(strips, webbing)
                square(side*111, y+down*11, -79, 20, 2*width+7, 23, steel, side*down*.22)
                square(side*111, y+down*11, -57, 13, 2*width-1, 3, rubber, side*down*.22)
                if near:
                    square(side*109, y+down*11, -55, 5, 2*width+2, 4, brass, side*down*.22)
                    square(side*97, y+down*4, -66, 14, 2*width+1, 20, kelp)
                    rivet(side*98, y+down*4, -46)
            square(side*165, 0, -100, 18, 72, 9, webbing, -side*.12)
            if near:
                for i in range(4):
                    square(side*(164+i), -19+i*9, -92, 15, 3, 4.5, dark)

        for side in (-1, 1):
            def eye(u, v, d):
                a = .18*side
                return mount(side*44 + u*cos(a)+d*sin(a), 37+v, 24+d*cos(a)-u*sin(a))

            point = eye
            n = 28 if near else 14
            dial(0, 0, [(43, -31), (44, -7), (41, 6), (38, 9)], dark, n)
            bezel(0, 0, 3, 40, 8, 12, teal, n)
            bezel(0, 0, 11, 37, 4, 7, steel, n)
            dial(0, 0, [(33, 7), (33, 13), (26, 16), (18, 17)], glass, n)
            if near:
                bezel(0, 0, 15, 33.5, 1.8, 2, brass, n)
                for i in range(4):
                    t = pi/4+i*pi/2
                    rivet(37*cos(t), 37*sin(t), 17, 2.5)
                stroke((-21, 15), (-10, 24), 16.8, 2.5, mint)
                stroke((-8, 24), (-3, 26), 16.8, 1.4, mint)
                if side == 1:
                    for a, b in [((20, 25), (11, 12)), ((11, 12), (13, 5)), ((13, 5), (-7, -6)),
                                 ((-7, -6), (-17, -24)), ((-7, -6), (-25, -4)),
                                 ((11, 12), (22, 6)), ((13, 5), (19, -6))]:
                        stroke(a, b, 17.6, 1.1, steel)
                    square(21, 27, 17, 25, 8, 3, copper, -.65)

        point = mount
        # Left port stripped to its bayonet. The surviving filter is angled away
        # from the cheek, with a broken service seal and exposed grille ribs.
        for side in (-1, 1):
            def cheek(u, v, d):
                a = side*.43
                return mount(side*68 + u*cos(a)+d*sin(a), -43+v, 5+d*cos(a)-u*sin(a))

            point = cheek
            dial(0, 0, [(35, -46), (33, -14), (31, 6)], dark)
            bezel(0, 0, -3, 34, 9, 16, slate)
            if side == -1:
                bezel(0, 0, 10, 28, 5, 10, copper)
                dial(0, 0, [(23, 4), (23, 10)], dark)
                for j in range(3):
                    t = j*2*pi/3
                    square(27*cos(t), 27*sin(t), 17, 12, 17, 6, steel, t)
                if near:
                    for i in range(-2, 3):
                        square(i*7, 0, 9, 3.5, 2*sqrt(21*21-(i*7)**2), 4, slate)
                continue
            dial(0, 0, [(29, 3), (45, 15), (46, 22), (46, 62), (42, 68)], teal)
            bezel(0, 0, 20, 47, 3, 8, porcelain)
            bezel(0, 0, 55, 48, 5, 10, slate)
            dial(0, 0, [(39, 66), (38, 69)], dark)
            bezel(0, 0, 64, 42, 6, 9, steel)
            for i in range(-3, 4):
                h = sqrt(37*37-(i*10)**2)
                square(i*10, 0, 67, 4.8, 2*h, 7, rubber)
            if near:
                for i in range(14):
                    t = i*2*pi/14
                    square(45*cos(t), 45*sin(t), 31, 6, 7, 20, kelp, t)
                for i in range(3):
                    square(28+i*4, -19+i*4, 73, 8, 17, 2.5+i*.7, rust if i == 0 else orange, .71)
                square(-31, 21, 71, 16, 22, 5, paper, -.45)
                for i in range(3):
                    stroke((-37+i*1.8, 25-i*4), (-30+i*1.8, 29-i*4), 76.4, 1.4, ink)
        point = mount


_safety_salvage()
