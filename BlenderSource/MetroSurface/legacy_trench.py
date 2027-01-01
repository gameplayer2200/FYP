"""South platform cable repair, between the existing two folding barriers.

Run in MetroReverse/hardparts.py. Metres, floor pivot, positive X faces the
pedestrian bypass. The original route blocker remains a separate collider.
"""


def _south_trench():
    from math import sin, cos, pi

    layer("SouthTrench")
    liner = ('22212a', 3)
    rubber = ('312c31', 3)
    deck = ('423d43', 3)
    housing = '414550'
    worn = '55535a'
    flange = '706a69'
    rolled = ('817b78', 2)
    steel = ('5c5c64', 2)
    oxide = '774b3d'
    orange = 'b77143'
    ivory = 'b6ac92'
    blue = '40505b'

    def decal(x, y, z, w, d, finish):
        part([(x+i*w*.5, y, z+j*d*.5) for i, j in
              [(-1, -1), (-1, 1), (1, 1), (1, -1)]], [(0, 1, 2, 3)], finish)

    def plate(x, y, z, w, h, d, finish, edge, cut=.048):
        # Sheared corners and a rolled edge on the upper rim.
        def corners(a, b, c):
            return [(-a+c, -b), (a-c, -b), (a, -b+c), (a, b-c),
                    (a-c, b), (-a+c, b), (-a, b-c), (-a, -b+c)]
        low = corners(w*.5, d*.5, cut)
        high = corners(w*.5-.011, d*.5-.011, cut*.88)
        a = [(x+u, y, z+v) for u, v in low]
        b = [(x+u, y+h-.012, z+v) for u, v in low]
        c = [(x+u, y+h, z+v) for u, v in high]
        sides = [(i, i+8, (i+1)%8+8, (i+1)%8) for i in range(8)]
        part(a+b, [tuple(range(8))]+sides, finish)
        part(b+c, sides, edge)
        part(c, [tuple(reversed(range(8)))], finish)

    # Gutter with a heavy removable liner. The service edge stays low.
    plate(0, 0, 0, 1.69, .087, 4.87, deck, worn, .09)
    box((0, .092, 0), (1.5, .024, 4.73), liner)
    for s in (-1, 1):
        box((s*.783, .165, 0), (.112, .17, 4.755), housing)
        box((s*.781, .256, 0), (.146, .021, 4.77), flange)
        box((s*.85, .113, 0), (.031, .055, 4.56), blue)
        box((0, .165, s*2.371), (1.446, .176, .088), worn)
        for z in (-2.18, -.65, .54, 2.08):
            box((s*.783, .274, z), (.129, .018, .065), oxide)
        for z in (-1.32, -.91, .78, 1.17):
            decal(s*.777, .268, z, .083, .18, ivory if z < 0 else orange)
    # Exposed splice cleats on the pedestrian side of the channel.
    for z in (-1.633, -.547, .518, 1.672):
        box((.85, .183, z), (.035, .122, .237), deck)
        for dz in (-.076, .076):
            tube((.867, .19, z+dz), (.883, .19, z+dz), .024, steel, 6)
    for z, length, paint in [(-1.265, .37, oxide), (-1.01, .097, orange),
                             (.989, .355, ivory), (1.28, .142, oxide)]:
        part([(.841, y, z+length*t) for y, t in
              [(.159, -.5), (.224, -.43), (.224, .5), (.159, .43)]],
             [(0, 1, 2, 3)], paint)

    # Four continuous octagonal jackets. Offsets at the opened section show
    # the heavier return pulled clear of the strapped, smaller conductors.
    def jacket(x, radius, bend, rise, finish):
        profile = [(-2.10, 0), (-1.31, 0), (-1.11, .05), (-.85, .23),
                   (-.57, .66), (-.32, .94), (-.15, 1), (.08, .93),
                   (.34, .71), (.54, .37), (.77, .085), (.92, 0), (1.405, 0)]
        vertices, faces = [], []
        for k, (z, t) in enumerate(profile):
            for i in range(8):
                a = i*pi*.25
                vertices.append((x+bend*t+radius*cos(a), .192+rise*t+radius*sin(a), z))
                if k:
                    a0 = (k-1)*8+i
                    b0 = (k-1)*8+(i+1)%8
                    faces.append((a0, b0, b0+8, a0+8))
        faces.extend([tuple(reversed(range(8))), tuple(range(len(vertices)-8, len(vertices)))])
        part(vertices, faces, finish)
        # Cable glands seated into the junction box rather than hovering
        # above the bottom of the tray.
        for za, zb, r, mat in [(1.255, 1.411, radius+.007, rubber),
                               (1.309, 1.368, radius+.014, steel)]:
            tube((x, .192, za), (x, .192, zb), r, mat, 8)
        tube((x, .192, -1.584), (x, .192, -1.523), radius+.005, ivory, 8)

    for route in [(-.421, .064, -.032, .021, ('70493c', 3)),
                  (-.156, .074, -.051, .164, ('96583d', 3)),
                  (.118, .067, .154, .259, ('813d36', 3)),
                  (.407, .071, .115, .039, ('405866', 3))]:
        jacket(*route)
    for z in (-1.295, .966):
        box((0, .111, z), (1.30, .014, .135), worn)
        box((0, .282, z), (1.255, .03, .093), steel)
        for x in (-.59, -.021, .59):
            box((x, .193, z), (.049, .159, .076), flange)
            tube((x, .287, z), (x, .308, z), .03, rolled, 6)
    plate(0, .105, 1.652, 1.28, .222, .548, blue, flange)
    plate(0, .327, 1.652, 1.307, .057, .59, worn, steel)
    for x in (-.547, .547):
        for z in (1.448, 1.853):
            tube((x, .382, z), (x, .401, z), .027, rolled, 6)
    decal(-.226, .386, 1.653, .304, .153, liner)
    for i in range(3):
        decal(-.264+i*.02, .388, 1.613+i*.039, .165+i*.036, .013, ivory)

    # End covers and recessed lifting slots. Two older ribbed plates are
    # stacked on the south end, slightly out of register.
    for x, y, z, d, mat in [(0, .267, -2.079, .648, housing),
                             (.073, .336, -2.049, .637, worn),
                             (0, .267, 2.182, .425, blue)]:
        plate(x, y, z, 1.57, .054, d, mat, flange)
        for s in (-1, 1):
            decal(x+s*.635, y+.056, z, .078, .208, liner)
            decal(x+s*.635, y+.058, z, .023, .216, steel)
        for i in range(7):
            box((x+(i-3)*.153, y+.061, z), (.04, .017, d-.142), flange)

    # West cover folded back on its hinge. All the structure is behind the
    # exposed cables from the player's approach along the east walkway.
    def leaf(u, v, z):
        return (-.602-.357*u+.934*v, .306+.934*u+.357*v, z)

    def rail(u, v, z, w, h, d, finish):
        pts = [leaf(u+i*w*.5, v+j*h*.5, z+k*d*.5)
               for j in (-1, 1) for i, k in [(-1, -1), (1, -1), (1, 1), (-1, 1)]]
        faces = [(0, 1, 2, 3), (7, 6, 5, 4)] + [
            (i, i+4, (i+1)%4+4, (i+1)%4) for i in range(4)]
        part(pts, [tuple(reversed(f)) for f in faces], finish)

    rail(.386, 0, .018, .762, .039, 1.39, blue)
    for u in (.078, .695):
        rail(u, .034, .018, .06, .036, 1.34, worn)
    for z in (-.602, .055, .636):
        rail(.382, .035, z, .542, .035, .052, flange)
    for z in (-.522, .561):
        tube((-.606, .31, z-.057), (-.606, .31, z+.057), .045, steel, 8)
        box((-.672, .279, z), (.16, .046, .089), oxide)
    rail(.517, .025, .327, .172, .015, .251, oxide)
    rail(.511, .035, .35, .064, .009, .142, ivory)
    # One removable prop holds the plate open.
    tube((-.725, .272, .724), leaf(.574, .013, .675), .024, rolled, 7)

    # Low front rail, taller back rail. Sparse worn paint on the uprights.
    for s, high in [(-1, 1.025), (1, .664)]:
        x = s*.945
        for z in (-2.246, .812, 2.246):
            box((x, .033, z), (.18, .066, .238), deck)
            tube((x, .054, z), (x, high+.028, z), .034, worn, 8)
            tube((x, .061, z), (x, .19, z), .059, steel, 8)
            tube((x, high-.19, z), (x, high-.082, z), .036, orange, 8)
            tube((x, high-.066, z), (x, high-.024, z), .036, ivory, 8)
        tube((x, high, -2.283), (x, high, 2.283), .036, flange, 8)
        if s < 0:
            tube((x, .516, -2.246), (x, .516, 2.246), .024, worn, 7)
        for z in (-2.09, 1.927):
            tube((x, high, z), (x, high, z+.134), .0375, orange, 8)

    # Inspection lamp on the west rim, protected by the metal cage.
    x, z = -.746, -.892
    box((x, .292, z), (.207, .051, .266), blue)
    tube((x, .298, z), (x, .442, z), .078, rubber, 8)
    tube((x, .433, z), (x, .486, z), .125, oxide, 10)
    tube((x, .479, z), (x, .693, z), .082, ('d4b88b', 1), 10, .067)
    tube((x, .684, z), (x, .742, z), .128, worn, 10, .076)
    for i in range(6):
        a = i*pi/3
        tube((x+.111*cos(a), .48, z+.111*sin(a)),
             (x+.104*cos(a), .693, z+.104*sin(a)), .009, steel, 5)

    # Socket driver and an extension resting on the raised cover ribs.
    tube((-.344, .432, -2.129), (.148, .423, -2.019), .018, rolled, 8)
    tube((-.369, .433, -2.134), (-.189, .433, -2.094), .028, oxide, 8)
    tube((.149, .390, -2.019), (.149, .451, -2.019), .037, steel, 8)
    tube((.245, .431, -2.21), (.424, .431, -2.135), .026, rolled, 8)


_south_trench()
