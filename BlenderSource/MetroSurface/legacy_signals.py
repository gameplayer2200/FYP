"""Salvage for Metro. Executed in the shared hardparts namespace.
Authoring dimensions are millimetres, +Y up. Unit conversion preserves the
existing FBX LOD group, both reveal pivots, all pickup boxes and ground contacts.
"""


def build_signal_salvage():
    black = ('10191d', 3)
    rubber = ('202a2c', 3)
    gun = ('394952', 0)
    steel = ('64777e', 2)
    nickel = ('9bafb2', 2)
    enamel = ('295d60', 0)
    teal = ('49878a', 0)
    ivory = ('d3d0b9', 0)
    ivory_dark = ('999d92', 0)
    chalk = ('e8e5d5', 6)
    copper = ('ba703e', 7)
    brass = ('c1995f', 7)
    orange = ('dd7332', 0)
    amber = ('fbba69', 1)
    ice = ('91eee6', 1)
    ocean = ('296875', 4)
    porcelain = ('dce1d0', 0)
    axis = rot()
    offset = V((0, 0, 0))
    unit = .001

    def point(q):
        return (offset+axis@V(q))*unit

    def rod(p, q, r, c, n=10, r2=None):
        tube(point(p), point(q), r*unit, c, n, None if r2 is None else r2*unit)

    def block(p, size, c, a=None):
        box(point(p), V(size)*unit, c, axis if a is None else axis@a)

    def lathe(p, u, v, rows, n, capped=True):
        # An ordered profile can turn back on itself to form a hollow flare,
        # stepped insulator skirts, bevels or an annular metal casting.
        a = u.cross(v)
        bases = [u*cos(2*pi*j/n)+v*sin(2*pi*j/n) for j in range(n)]
        rings = [[point(V(p)+a*t+r*b) for b in bases] for t, r, _ in rows]
        for i in range(len(rings)-int(capped)):
            faces = [(j, (j+1)%n, n+(j+1)%n, n+j) for j in range(n)]
            if capped and i == 0:
                faces.append(tuple(reversed(range(n))))
            if capped and i == len(rings)-2:
                faces.append(tuple(range(n, 2*n)))
            part(rings[i]+rings[(i+1)%len(rings)], faces, rows[i][2])

    def pin(x, y, z, r):
        rod((x, y-2, z), (x, y+1, z), r*1.4, black, 8)
        rod((x, y, z), (x, y+3, z), r, nickel, 6, .89*r)
        rod((x, y+2.9, z), (x, y+3.5, z), .47*r, black, 6)

    def casting(shape, centre, width, edge, c):
        # Extrusion in Y with bevels on both sides. The outline is in X/Z.
        if sum(x*b-z*a for (x, z), (a, b) in zip(shape, shape[1:]+shape[:1])) < 0:
            shape = shape[::-1]
        x0 = sum(x for x, z in shape)/len(shape)
        z0 = sum(z for x, z in shape)/len(shape)
        entries = [(-width/2, edge), (-width/2+edge, 0),
                   (width/2-edge, 0), (width/2, edge)] if edge else [(-width/2, 0), (width/2, 0)]
        n = len(shape)
        points, faces = [], [tuple(range(n))]
        for k, (y, e) in enumerate(entries):
            for x, z in shape:
                points.append(point((x+(x0-x)*e/29, y+centre, z+(z0-z)*e/57)))
            if k:
                for j in range(n):
                    u, v = k*n+j, k*n+(j+1)%n
                    faces.append((u-n, u, v, v-n))
        faces.append(tuple(reversed(range(len(points)-n, len(points)))))
        part(points, faces, c)

    def horn(far):
        layer('ScrapHornFar' if far else 'ScrapHorn')
        # The rear rubber bumper and rolled lip are the two contact points.
        n, m = (12, 10) if far else (32, 20)
        # Open throat, return wall and rolled rubber lip all share one profile.
        profile = [
            (17, 43, ivory), (72, 54, ivory), (126, 70, ivory),
            (181, 96, orange), (205, 110, gun), (214, 116, rubber),
            (220, 121, rubber), (229, 121, gun), (234, 115, orange),
            (234, 107, ivory), (224, 105, ivory_dark), (181, 87, ivory_dark),
            (126, 62, ivory_dark), (72, 44, gun), (17, 34, black)]
        if far:
            profile = [profile[i] for i in (0, 2, 3, 4, 5, 6, 7, 8, 9, 12, 14)]
        lathe((0, 0, 0), Y, Z, profile, n, False)
        lathe((0, 0, 0), Y, Z,
              [(-143, 37, gun), (-132, 46, rubber), (-111, 62, rubber),
               (-99, 63, gun), (-92, 57, enamel), (-17, 56, steel),
               (-8, 58, gun), (5, 58, teal), (14, 49, gun), (24, 45, black)], m)
        # Projecting phase plug within the bell. The open sound path remains
        # visible around it; the centre is intentionally dark.
        lathe((0, 0, 0), Y, Z,
              [(20, 26, black), (107, 34, enamel), (139, 30, steel),
               (146, 25, rubber), (147, 20, black)], m)
        casting([(-80, -53), (-32, -53), (-25, -71), (-38, -95),
                 (-69, -174), (-66, -188), (-109, -188), (-118, -177),
                 (-84, -82)], 0, 42, 0 if far else 4, gun)
        casting([(-89, -89), (-43, -96), (-67, -161), (-111, -163)],
                0, 46, 0 if far else 3, rubber)
        rod((-84, 0, -57), (-23, 0, -57), 21, enamel, 10 if far else 16)
        block((-37, 0, -84), (22, 25, 37), orange, rot(-21))
        block((-88, 0, -182), (49, 46, 11), teal)
        if far:
            return
        # Reinforcing ribs, horn mounting bolts and a dark rear grille.
        for i in range(8):
            t = 2*pi*(i+.5)/8
            u = cos(t)*Y+sin(t)*Z
            rod(14*X+47*u, 78*X+55*u, 3.3, ivory_dark, 6, 2.2)
            rod(78*X+55*u, 125*X+69*u, 2.2, ivory_dark, 6, 1.2)
            rod(-7*X+57*u, 7*X+57*u, 4.3, nickel, 6)
            rod(144*X+14*u, 148*X+14*u, 2.6, steel, 8)
        rod((-147, 0, 0), (-142, 0, 0), 33, black, 20)
        for i in range(-3, 4):
            block((-148, 0, i*7), (3, 2*sqrt(30**2-(i*7)**2), 3), steel)
        for i in range(5):
            block((-69-i*5, 23, -107-i*11), (34, 2.8, 4), gun, rot(7))
        for x, z in [(-64, -65), (-85, -171)]:
            pin(x, 20, z, 4)
        # Top-facing channel plate and lost carrying strap: just the bronze
        # swivel remains, with a short torn tab.
        block((-52, 54, 0), (63, 9, 46), gun)
        block((-52, 59, 0), (56, 2, 36), black)
        for i in range(5):
            block((-70+7*i, 60, 0), (3, 2, 23), teal)
        block((-27, 60, 0), (5, 3, 25), orange)
        for x in (-76, -28):
            pin(x, 60, 14, 2)
        rod((-55, 0, 45), (-55, 0, 65), 13, brass, 10)
        lathe((-55, 0, 74), Z, X,
              [(-3, 14, brass), (3, 14, brass), (3, 9, copper), (-3, 9, brass)], 16, False)
        block((-67, 0, 87), (28, 9, 8), rubber, rot(24))
        # Uneven chips across the exposed protective band.
        for x, z, w in ((188, 11, 21), (192, -6, 15), (202, -22, 8)):
            radius = 96+(x-181)*14/24
            block((x, sqrt(radius*radius-z*z), z), (4, 3, w), steel,
                  Matrix.Rotation(radians(30), 3, 'Z'))

    axis = Matrix.Rotation(radians(10), 3, 'Z')
    offset = V((0, -46, 0))
    unit = .001 / 102.5183
    horn(False)
    horn(True)

    # A spare beacon with its stem cut down to a socket. Pickup Y is 94.522,
    # the actual floor is 94.0313, and the original root is scaled to 0.09.
    unit = .001 / .09
    axis = rot()
    offset = V((0, -490.7, 0))
    layer('SalvageCore')
    lathe((0, 0, 0), Z, X, [
        (0, 91, rubber), (11, 91, steel), (16, 105, gun), (28, 105, nickel),
        (34, 95, enamel), (66, 85, gun), (72, 71, rubber), (83, 71, steel),
        (93, 57, gun), (126, 57, steel), (136, 43, brass), (162, 43, black),
        (166, 48, enamel), (205, 48, teal), (214, 56, gun), (221, 94, steel),
        (232, 99, enamel), (262, 99, black), (272, 92, brass), (281, 88, gun)], 20)
    for y in (98, 110, 122):
        rod((0, y-3, 0), (0, y+3, 0), 62, copper, 16)
    for i in range(8):
        t = 2*pi*i/8
        u = X*cos(t)+Z*sin(t)
        pin(u[0]*95, 30, u[2]*95, 5)
        # Spring guard outside the light, screwed into the retaining rings.
        rod(87*u+267*Y, 87*u+416*Y, 4.4, steel, 8)
        for y in (274, 410):
            rod(87*u+(y-6)*Y, 87*u+(y+6)*Y, 7.2, brass, 8)
        rod(45*u+173*Y, 45*u+202*Y, 5, copper, 8)
    # Glowing cool fluted lens, recesses and a physical Fresnel edge.
    lens = [(277, 61, ocean), (294, 65, ice)]
    for i in range(5):
        y = 294+i*21
        lens.extend([(y+5, 72, ice), (y+10, 72, ocean), (y+14, 66, ice),
                     (y+21, 65, ocean)])
    lens.extend([(407, 63, rubber), (418, 63, gun)])
    lathe((0, 0, 0), Z, X, lens, 20)
    lathe((0, 0, 0), Z, X, [
        (409, 92, black), (417, 100, steel), (424, 105, enamel),
        (449, 105, teal), (457, 93, gun), (464, 72, black), (468, 57, steel),
        (475, 54, rubber), (477, 45, gun)], 20)
    for s in (-1, 1):
        rod((s*74, 450, 0), (s*74, 490, 0), 10, brass, 10)
        rod((s*74, 488, 0), (s*48, 519, 0), 8, steel, 10)
        rod((s*50, 518, 0), (s*34, 518, 0), 9, steel, 10)
        block((0, 246, s*98), (51, 17, 6), rubber)
        for i in range(-1, 2):
            block((i*14, 246, s*102), (9, 8, 3), orange)
    rod((-37, 518, 0), (37, 518, 0), 12, rubber, 12)
    for i in range(8):
        a = radians(i*45+22.5)
        pin(84*cos(a), 459, 84*sin(a), 4)
    rod((0, 474, 0), (0, 481, 0), 21, brass, 12)
    rod((0, 480, 0), (0, 482, 0), 14, amber, 12)

    # The old filter left this reveal root without a renderer. Lay the
    # porcelain string on its skirts, next to the existing incident record.
    unit = .001 / .45
    offset = V((0, 89, 0))
    layer('SalvageFuse')
    lathe((0, 0, 0), Y, Z, [
        (-132, 32, steel), (-113, 39, gun), (-106, 43, black),
        (-93, 43, brass), (-81, 34, ivory), (81, 34, brass),
        (93, 43, black), (106, 43, gun), (113, 39, steel), (132, 32, steel)], 16)
    for j in range(5):
        x = -74+j*36
        lathe((x, 0, 0), Y, Z, [
            (-11, 33, ivory_dark), (-8, 66, ivory_dark), (-9, 81, ivory),
            (-7, 88, porcelain), (1, 88, porcelain), (6, 83, ivory),
            (15, 43, ivory), (21, 34, ivory_dark), (21, 32, ivory_dark),
            (-11, 32, ivory_dark)], 20, False)
    # One closed suspension eye and a forked, sheared retaining pin.
    lathe((-150, 0, 0), Z, X, [
        (-17, 31, steel), (-13, 35, gun), (13, 35, steel), (17, 31, nickel),
        (17, 19, black), (-17, 19, steel)], 16, False)
    for s in (-1, 1):
        rod((122, 0, s*17), (160, 0, s*17), 15, steel, 10)
        rod((160, 0, s*10), (160, 0, s*27), 16, steel, 12)
        rod((160, 0, s*25), (160, 0, s*30), 11, brass, 8)
        for i in range(6):
            t = radians(60*i)
            rod((s*103, 40*cos(t), 40*sin(t)), (s*116, 40*cos(t), 40*sin(t)),
                5, nickel, 6)
        rod((s*94, 0, 0), (s*100, 0, 0), 44, orange, 16)
    rod((160, 0, -26), (160, 0, 31), 6, copper, 10)
    rod((-121, 0, 0), (-133, 0, 0), 23, steel, 12)


build_signal_salvage()
