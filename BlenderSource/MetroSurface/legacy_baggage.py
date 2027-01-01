"""South platform lost-property rack. Run in the retrofit.py hardparts scope.

Dimensions in mm, front +Z. Both parcels are fixed parts of the rack. The
removable backup disk is a separate scene object at (-400, 840, 35) mm.
"""


def _build_baggage_rack():
    layer('BaggageRack')
    blue = ('263743', 0)
    trim = ('40515e', 0)
    slate = ('3b4855', 2)
    iron = ('596570', 2)
    lip = ('869095', 2)
    pit = ('131e29', 3)
    mat = ('202d37', 3)
    smoke = ('303e4a', 3)
    brass = ('9f8050', 7)
    worn = ('baa16e', 7)
    bronze = ('655038', 7)
    leather = ('6a3e34', 0)
    russet = ('895346', 0)
    clay = ('754037', 0)
    belt = ('482e2b', 3)
    edge = ('a47459', 0)
    plum = ('524757', 3)
    ash = ('726575', 3)
    lining = ('342e3a', 3)
    dust = ('958576', 3)
    card = ('b2a287', 0)

    def p(x, y, z):
        return (-x*.001, y*.001, z*.001)

    def mesh(verts, faces, color):
        part([p(*v) for v in verts], [tuple(reversed(f)) for f in faces], color)

    def sweep(rings, color):
        m, n = len(rings), len(rings[0])
        faces = [tuple(reversed(range(n))), tuple(range(n*(m-1), n*m))]
        for j in range(m-1):
            for i in range(n):
                a, b = j*n+i, j*n+(i+1) % n
                faces.append((a, b, b+n, a+n))
        mesh([v for r in rings for v in r], faces, color)

    def outline(w, h, r, n):
        r = min(r, .49*w, .49*h)
        return [(u*(w/2-r)+r*cos(t), v*(h/2-r)+r*sin(t))
                for i, (u, v) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1)))
                for t in ((i+k/n)*pi/2 for k in range(n+1))]

    def block(x, y, z, w, h, d, color, radius=0, bevel=0, n=1, top=False, yaw=0):
        # Pressed face with a rolled edge. Top-facing plates share the profile.
        if top:
            h, d = d, h
        c, s = cos(yaw), sin(yaw)
        edges = [(0, -d/2), (0, d/2-bevel)]
        if bevel:
            edges.append((bevel, d/2))
        rings = []
        for inset, h0 in edges:
            ring = []
            if radius:
                loop = outline(w-2*inset, h-2*inset, max(.5, radius-.6*inset), n)
            else:
                loop = [(i*w/2, j*h/2) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            for a, b in loop:
                u, v = a*c-b*s, a*s+b*c
                ring.append((x+u, y+h0, z-v) if top else (x+u, y+v, z+h0))
            rings.append(ring)
        sweep(rings, color)

    def tube_mm(a, b, radius, color, n=10):
        tube(p(*a), p(*b), .001*radius, color, n)

    def bolt(x, y, z, r=5, color=iron):
        tube_mm((x, y, z-1), (x, y, z+2), r, color, 8)
        tube_mm((x, y, z+1.9), (x, y, z+2.8), r*.39, pit, 6)

    def chips(x, y, z, w, color, top=False):
        strip = [(-.5, 0), (-.2, -1.5), (.5, 1.2), (.22, 2.9), (-.31, 1.1)]
        mesh([(x+u*w, y, z-v) if top else (x+u*w, y+v, z) for u, v in strip],
             [(0, 1, 2, 3, 4)], color)

    def handle(x, y, z, width, rise, radius, color):
        # A single continuous bent tube from socket to socket.
        bend = min(width*.18, rise*.64)
        path = [(x-width/2, y)]
        for side in (-1, 1):
            for j in range(5):
                a = (pi if side < 0 else pi/2) - j*pi/8
                path.append((x+side*(width/2-bend)+bend*cos(a), y+rise-bend+bend*sin(a)))
        path.append((x+width/2, y))
        rings = []
        for i, (u, v) in enumerate(path):
            a, b = path[max(0, i-1)], path[min(len(path)-1, i+1)]
            du, dv = b[0]-a[0], b[1]-a[1]
            k = radius/sqrt(du*du+dv*dv)
            rings.append([(u-k*dv*cos(j*pi/4), v+k*du*cos(j*pi/4), z+radius*sin(j*pi/4))
                          for j in range(8)])
        sweep(rings, color)

    # Four socket feet, square corner posts and a slatted lower deck.
    for side in (-1, 1):
        x = side*643
        for z in (-219, 219):
            block(x, 11, z, 93, 22, 91, pit, 19, 4, 2, True)
            block(x, 31, z, 81, 26, 78, slate, 14, 6, 2, True)
            block(x, 412, z, 52, 756, 52, blue, 5, 4)
            block(x-15, 432, z+26, 5, 605, 3, trim)
            for y in (87, 733):
                block(x, y, z, 67, 66, 64, slate, 7, 4)
                bolt(x, y, z+32, 7)
        block(x, 106, 0, 64, 54, 442, blue, 5, 3)
        for y in (244, 463):
            tube_mm((x, y, -209), (x, y, 209), 12, slate)
        for z in (-152, 0, 152):
            tube_mm((x, 125, z), (x, 467, z), 6, iron, 8)
    for z in (-221, 221):
        block(0, 101, z, 1274, 54, 50, blue, 6, 4)
        # Set the rolled trim 2 mm proud of the lower beam.
        block(0, 113, z+25, 1210, 7, 4, trim)
    for i in range(7):
        block(0, 127, -207+i*69, 1239, 18, 54, trim if i%2 else slate, 5, 2, 1, True)
    for x in (-331, 0, 331):
        block(x, 104, 0, 28, 32, 433, slate)
    for y in (249, 492):
        tube_mm((-642, y, -219), (642, y, -219), 12, slate)
    for x in range(-555, 556, 111):
        tube_mm((x, 128, -219), (x, 760, -219), 6, trim, 7)

    # Earth-red valise, scuffed split leather corners and two buckled girths.
    x = -295
    block(x, 342, -13, 556, 412, 285, belt, 49, 16, 4)
    block(x, 343, 106, 553, 403, 78, leather, 49, 8, 4)
    block(x, 343, 140, 529, 382, 32, edge, 43, 6, 4)
    block(x, 343, 152, 516, 368, 18, clay, 37, 6, 4)
    for side in (-1, 1):
        for end in (-1, 1):
            u, y = x+side*228, 342+end*158
            block(u, y, 150, 76, 73, 36, belt, 28, 7, 3)
            for a, b in ((-side*15, end*19), (side*22, -end*13)):
                bolt(u+a, y+b, 168, 4, brass)
            chips(u, y+end*5, 168.7, 30, edge)
        u = x+side*145
        block(u, 342, 163, 37, 405, 12, belt, 6, 3)
        block(u, 540, -5, 37, 14, 327, belt, 3, 2, 1, True)
        for a in (-1, 1):
            block(u+a*14, 342, 169, 2, 361, 1.4, russet)
            block(u+a*22, 419, 174, 6, 51, 9, brass, 2, 1)
        for y in (395, 442):
            block(u, y, 175.5, 48, 6, 9, worn, 2, 1)
        block(u, 421, 179, 5, 33, 4, brass, 1, 1)
        for j in range(4):
            tube_mm((u, 374-j*15, 168), (u, 374-j*15, 171), 3.4, pit, 7)
        block(x+side*76, 546, 21, 48, 21, 48, bronze, 7, 3, 2, True)
        tube_mm((x+side*76, 548, 21), (x+side*76, 566, 21), 16, brass)
    handle(x, 554, 21, 152, 54, 12, belt)
    tube_mm((x-43, 608, 21), (x+43, 608, 21), 15, leather, 12)
    block(x, 493, 164, 83, 54, 14, bronze, 10, 4, 2)
    block(x, 491, 172, 46, 32, 10, brass, 6, 2)
    tube_mm((x, 492, 176), (x, 492, 179), 5, pit, 9)
    block(x, 487, 179, 5, 9, 2, pit)
    for offset, y, w in ((-60, 288, 57), (-83, 275, 19), (164, 341, 19),
                         (54, 473, 37), (89, 204, 59), (63, 215, 18)):
        chips(x+offset, y, 161.6, w, russet)
    # A blank claim tag still tied to the handle.
    tube_mm((x+73, 567, 21), (x+77, 548, 144), 2, dust, 6)
    tube_mm((x+77, 548, 144), (x+96, 488, 177), 2, dust, 6)
    block(x+86, 456, 176, 51, 84, 5, card, 9, 1, 1, -.28)
    tube_mm((x+95, 487, 178), (x+95, 487, 180), 5, bronze)
    for i in range(4):
        block(x+81+i*2, 432+i*7, 179, 32 if i!=2 else 17, 2.3, 1, bronze, yaw=-.28)

    # Faded canvas holdall. A loft around the zip gives it a different silhouette.
    x = 282
    rows = [(466, 277, 139, 41), (487, 295, 173, 53), (473, 283, 287, 57),
            (435, 226, 362, 60), (385, 97, 423, 41), (361, 59, 435, 26)]
    sweep([[(x+u, y, 19-v) for u, v in outline(w, d, r, 4)] for w, d, y, r in rows], plum)
    block(x, 154, 19, 480, 36, 293, lining, 46, 7, 3, True)
    block(x, 435, 19, 355, 8, 16, lining, 5, 2, 2, True)
    block(x+125, 442, 19, 35, 11, 22, brass, 4, 2, 1, True)
    for side in (-1, 1):
        u = x+side*131
        path = [(151, 168), (279, 164), (364, 133), (420, 71), (432, 45)]
        sweep([[(u-a, y, z+b) for a, b in ((-15, -5), (15, -5), (15, 5), (-15, 5))]
               for y, z in path], lining)
        block(u, 284, 166, 40, 21, 11, bronze, 4, 2)
        block(u, 284, 172, 28, 7, 3, brass)
        tube_mm((u, 419, 58), (u, 453, 58), 9, brass)
    handle(x, 449, 58, 262, 62, 11, lining)
    tube_mm((x-75, 511, 58), (x+75, 511, 58), 14, ash)
    block(x, 247, 166, 202, 144, 17, lining, 24, 5, 2)
    block(x, 246, 175, 191, 133, 16, plum, 20, 5, 2)
    block(x, 283, 183, 200, 66, 12, ash, 19, 5, 2)
    for u in (x-58, x+58):
        block(u, 258, 190, 21, 54, 5, lining, 6, 2)
        bolt(u, 246, 193, 6, brass)
    for u, v, w in ((-28, 286, 39), (39, 267, 17), (29, 298, 33)):
        chips(x+u, v, 189.7, w, dust)

    # Torsion box under the counter, two shallow stamped drawers with small pulls.
    block(0, 752, -1, 1310, 91, 438, blue, 14, 6)
    for side in (-1, 1):
        u = side*299
        block(u, 749, 218, 580, 70, 9, pit, 7, 3)
        block(u, 749, 224, 570, 63, 8, trim, 5, 2)
        for a in (-1, 1):
            tube_mm((u+a*64, 749, 225), (u+a*64, 749, 249), 8, bronze)
            bolt(u+a*263, 749, 228, 5)
        tube_mm((u-70, 749, 249), (u+70, 749, 249), 9, brass)
        block(u-168, 749, 230, 84, 29, 6, bronze, 4, 1)
        block(u-168, 749, 233, 70, 16, 3, dust)
    # Rolled worktop and flush rubber pad. No object over the central 350 mm.
    block(0, 797, 0, 1382, 25, 536, pit, 35, 5, 3, True)
    block(0, 818, 0, 1400, 29, 550, slate, 32, 6, 3, True)
    block(0, 832, 0, 1385, 10, 534, blue, 28, 3, 3, True)
    block(0, 822, 275, 1312, 6, 4, iron)
    block(400, 837.4, 35, 363, 4.2, 363, bronze, 6, .8, 1, True)
    block(400, 839.2, 35, 352, 1.6, 352, smoke, 1, 0, 1, True)
    for side in (-1, 1):
        for end in (-1, 1):
            u, v = 400+side*185, 35+end*185
            block(u-side*19, 840, v, 49, 5, 10, brass, 3, 1, 1, True)
            block(u, 840, v-end*21, 10, 5, 46, brass, 3, 1, 1, True)
    for u, v, w in ((-466, 158, 97), (-413, 165, 39), (148, 203, 88),
                    (-299, -105, 50), (40, -87, 61), (-97, 99, 95), (-126, 110, 22)):
        chips(u, 837.8, v, w, trim, True)
    for u, w in ((-630, 28), (-506, 67), (23, 52), (438, 48), (567, 19)):
        chips(u, 811, 275.7, w, lip)

    # Low open sorter along the rear edge. The grille can be seen through from
    # standing height and does not form a solid wall across the platform.
    block(0, 852, -215, 1354, 30, 109, slate, 16, 3, 2, True)
    handle(0, 848, -249, 1320, 344, 17, trim)
    tube_mm((-656, 892, -249), (656, 892, -249), 11, slate)
    tube_mm((-647, 1108, -249), (647, 1108, -249), 10.5, slate)
    for x in range(-594, 595, 66):
        tube_mm((x, 859, -249), (x, 1111, -249), 5, trim, 7)
    for x in (-655, -218, 218, 655):
        block(x, 872, -210, 41, 36, 110, blue, 6, 3)
        tube_mm((x, 879, -168), (x, 1081, -168), 12, trim)
        tube_mm((x, 1081, -168), (x, 1116, -244), 12, trim)
        tube_mm((x, 1052, -168), (x, 1076, -168), 13, bronze)
        bolt(x, 875, -155, 6, iron)
    for x in (-436, 0, 436):
        block(x, 887, -176, 431, 47, 24, blue, 7, 3)
        block(x, 888, -163, 126, 32, 7, bronze, 3, 1)
        block(x, 888, -159, 109, 20, 3, mat if x==0 else dust)
        for side in (-1, 1):
            bolt(x+side*89, 888, -164, 4, brass)
    for side in (-1, 1):
        x = side*218
        tube_mm((x, 1110, -249), (x, 1194, -249), 9, trim)
        tube_mm((x, 1171, -249), (x, 1199, -249), 14, brass)
        tube_mm((side*642, 863, -249), (side*642, 1108, -249), 9, trim)


_build_baggage_rack()
