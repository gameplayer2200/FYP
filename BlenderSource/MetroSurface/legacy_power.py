"""South feeder, auxiliary cut-out and track relays.
Run in the Metro retrofit builder's hardparts namespace. All origins are the
existing Unity sockets. +Z faces the operator; the operator sees +X on the left.
"""


def build_power():
    enamel = ('286364', 0)
    patina = ('588a86', 0)
    cream = ('c9c6b1', 0)
    porcelain = ('e0decd', 0)
    orange = ('e7833a', 0)
    graphite = ('233039', 0)
    blue = ('3c4d58', 0)
    iron = ('515f65', 2)
    silver = ('94a5ab', 2)
    alloy = ('73858b', 2)
    black = ('12191d', 3)
    rubber = ('23282b', 3)
    slot = ('090d10', 3)
    brass = ('b48a53', 7)
    copper = ('b3633a', 7)
    copper_shadow = ('793f2c', 7)
    ink = ('182529', 3)
    print_ink = ('dadacb', 6)
    dial_paper = ('c5c6af', 6)
    locator = ('57baba', 1)

    def turn(deg):
        return Matrix.Rotation(radians(deg), 3, 'Z')

    def plate(x, y, z, w, h, d, c, cut=.012, edge=.003):
        # Three rings form a pressed face with clipped corners and rolled edge.
        # z is always the face, including the bevel.
        a, b = w / 2, h / 2
        cut = min(cut, .87*a, .87*b)
        edge = min(edge, .75*cut, d*.8)
        levels = [(z-d, 0), (z-edge, 0), (z, edge)] if edge else [(z-d, 0), (z, 0)]
        pts, faces = [], [tuple(reversed(range(8)))]
        for m, (depth, inset) in enumerate(levels):
            W, H, f = a-inset, b-inset, cut-.58*inset
            for u, v in ((-W+f, -H), (W-f, -H), (W, -H+f), (W, H-f),
                         (W-f, H), (-W+f, H), (-W, H-f), (-W, -H+f)):
                pts.append((x+u, y+v, depth))
            if m:
                for k in range(8):
                    i, j = 8*m+k, 8*m+(k+1)%8
                    faces.append((i-8, j-8, j, i))
        faces.append(tuple(range(len(pts)-8, len(pts))))
        part(pts, faces, c)

    def lens(x, y, z, r, d, c, n=16, end=None):
        tube((x, y, z-d), (x, y, z), r, c, n, end)

    def stud(x, y, z, r=.009):
        lens(x, y, z+.002, r*1.35, .003, black, 8)
        lens(x, y, z+.006, r, .005, alloy, 6, r*.87)
        lens(x, y, z+.0067, r*.43, .001, slot, 6)

    def studs(x, y, z, w, h, r=.009):
        for i in (-1, 1):
            for j in (-1, 1):
                stud(x+i*w/2, y+j*h/2, z, r)

    def upright(x, z, n, sections):
        # Revolved profile with a continuous skin and no internal end caps.
        base = [(cos(i*2*pi/n), sin(i*2*pi/n)) for i in range(n)]
        for j, ((y, r, c), (top, r2, _)) in enumerate(zip(sections, sections[1:])):
            v = [(x+u*radius, h, z+w*radius) for h, radius in ((y, r), (top, r2))
                 for u, w in base]
            f = [(i, i+n, (i+1)%n+n, (i+1)%n) for i in range(n)]
            if j == 0:
                f.append(tuple(range(n)))
            if j == len(sections)-2:
                f.append(tuple(reversed(range(n, 2*n))))
            part(v, f, c)

    def louvres(x, y, z, w, step, count):
        plate(x, y, z, w, step*(count+.5), .012, slot, .009, .001)
        for i in range(count):
            t = y+step*(i-(count-1)/2)
            box((x, t, z+.003), (w-.02, .46*step, .016), blue,
                Matrix.Rotation(radians(-29), 3, 'X'))

    def hazard(x, y, z, pitch, n):
        box((x, y, z), ((n+.65)*pitch, pitch*.98, .006), black)
        for k in range(n):
            box((x+pitch*(k-(n-1)*.5), y, z+.0037),
                (.48*pitch, .969*pitch, .003), orange, turn(29))

    def flash(x, y, z, w):
        # Raised enamel warning lozenge with a cut lightning symbol.
        box((x, y, z), (.7*w, .7*w, .008), orange, turn(45))
        bolt = ((.005, .294), (-.153, -.053), (-.011, -.032),
                (-.075, -.30), (.165, .066), (.019, .046), (.133, .294))
        verts = [(x+a*w, y+b*w, z+d) for d in (.003, .005) for a, b in bolt]
        sides = [(k, (k+1)%7, (k+1)%7+7, k+7) for k in range(7)]
        part(verts, sides+[(7, 8, 9, 12), (9, 10, 11, 12), (12, 13, 7)], ink)

    def gauge(x, y, z, r):
        # The needle rests in the dead band. It never implies which line is live.
        lens(x, y, z+.011, r, .023, black, 32)
        lens(x, y, z+.033, .965*r, .024, silver, 32, .908*r)
        lens(x, y, z+.038, .875*r, .010, graphite, 32)
        lens(x, y, z+.039, .768*r, .004, dial_paper, 32)
        # Tick marks travel along a 130-degree arc about the needle's pivot.
        pivot = V((x, y-r*.21, z+.0398))
        for i in range(-13, 14):
            a = turn(5*i)
            length = r*(.147 if i % 5 == 0 else .08)
            p = pivot + a@Y*(r*.841-length*.5)
            box(p, (r*(.026 if i % 5 == 0 else .014), length, .002),
                copper_shadow if i > 8 else ink, a)
        for k in (-1, 1):
            box((x+k*.067*r, y+r*.252, z+.0398), (r*.033, r*.224, .002),
                ink, turn(-k*32))
            lens(x+k*.46*r, y-r*.345, z+.041, r*.033, .003, iron, 8)
        a = turn(-55)
        box(pivot + a@Y*(r*.326)+.003*Z, (r*.033, r*.883, .003), ink, a)
        lens(x, y-.21*r, z+.046, .102*r, .006, black, 16)
        lens(x, y-.21*r, z+.048, .044*r, .003, brass, 12)
        for k in range(3):
            box((x+(k-1)*r*.116, y-r*.524, z+.0398), (.084*r, .019*r, .002), iron)
        for k in range(4):
            a = radians(45+90*k)
            lens(x+r*.916*cos(a), y+r*.916*sin(a), z+.035, .033*r, .007, slot, 8)

    # The existing bilingual 03 plaque belongs to MainSupply, a separate static
    # mesh. It reaches z=.037 in this frame. The lip below surrounds its edges.
    layer('PowerCabinet')
    plate(0, .836, -.021, 1.436, 1.609, .699, graphite, .081, .019)
    plate(0, .063, .053, 1.495, .126, .803, iron, .023, .009)
    plate(0, .116, .049, 1.466, .057, .782, black, .013)
    plate(0, 1.615, .059, 1.493, .133, .807, enamel, .027, .012)
    plate(0, 1.456, .023, 1.286, .188, .062, blue, .015)
    plate(0, 1.659, .066, 1.465, .022, .767, alloy, .006)
    plate(0, .947, -.009, 1.339, 1.24, .058, black, .048, .006)
    plate(.355, 1.02, .012, .579, .697, .036, enamel, .028, .008)
    plate(.355, 1.02, .024, .547, .65, .021, iron, .015)
    studs(.355, 1.02, .024, .524, .628, .007)
    plate(-.297, 1.02, .018, .67, .697, .048, enamel, .038, .008)
    plate(-.297, 1.02, .036, .614, .64, .024, blue, .056, .008)
    studs(-.297, 1.02, .036, .51, .538, .012)
    gauge(-.297, 1.084, .038, .225)
    louvres(-.297, .782, .046, .36, .016, 4)
    for s in (-1, 1):
        # Split flanges with hinge pins and pipes on the return side.
        plate(s*.686, .844, .061, .077, 1.447, .104, alloy, .019, .007)
        plate(s*.686, .844, .066, .041, 1.354, .011, graphite, .012)
        for y in (.298, .878, 1.419):
            plate(s*.694, y, .087, .083, .168, .064, blue, .012)
            tube((s*.719, y-.068, .075), (s*.719, y+.068, .075), .025, iron, 10)
            stud(s*.671, y, .088, .009)
        tube((s*.716, .14, -.513), (s*.716, 1.559, -.513), .023, iron, 10)
        for y in (.234, .746, 1.408):
            box((s*.717, y, -.512), (.057, .038, .134), blue)
        for k in range(8):
            box((s*.72, 1.041+k*.048, -.289), (.011, .024, .278), slot)
        plate(s*.58, 1.447, .046, .113, .149, .086, iron)
        stud(s*.58, 1.447, .046, .013)
        louvres(s*.286, 1.456, .032, .413, .025, 5)
        for j in (-1, 1):
            tube((s*.394+j*.039, 1.676, -.314), (s*.394, 1.802, -.314), .023, iron, 10)
        tube((s*.441, 1.678, -.314), (s*.441, 1.732, -.314), .041, copper, 10)
    tube((-.411, 1.799, -.314), (.411, 1.799, -.314), .028, alloy, 12)
    tube((-.263, 1.799, -.314), (.263, 1.799, -.314), .033, rubber, 12)
    # Three glands line up with the actual colour-coded cables, at .40 m pitch.
    plate(0, .415, .002, 1.278, .466, .072, blue, .041, .008)
    for x in (-.4, 0, .4):
        plate(x, .418, .022, .354, .34, .032, graphite, .046, .008)
        studs(x, .418, .022, .279, .239)
        lens(x, .407, .034, .113, .016, black, 16)
        lens(x, .407, .055, .096, .026, alloy, 8, .084)
        lens(x, .407, .059, .066, .013, rubber)
        lens(x, .407, .063, .046, .012, brass, 10)
        for sign in (-1, 1):
            for i in range(4):
                box((x+sign*.128, .369+i*.032, .024), (.019, .012, .005), cream)
    plate(0, .174, .021, 1.274, .071, .058, iron, .016)
    hazard(0, .174, .023, .049, 24)
    for s in (-1, 1):
        stud(s*.591, 1.618, .059, .013)
        box((s*.405, 1.617, .061), (.231, .012, .007), patina)
    plate(0, 1.456, .036, .143, .142, .067, graphite, .019)
    flash(0, 1.456, .039, .119)

    # Shared cap-and-pin porcelain terminal. The original red, yellow and blue
    # cables include the coloured sleeve from y=-.205 to -.115. Do not cover it.
    layer('PowerTerminal')
    plate(0, -.718, .103, .223, .113, .214, graphite, .022, .008)
    plate(0, -.745, .109, .104, .054, .010, black, .007, .002)
    for s in (-1, 1):
        stud(s*.079, -.719, .103, .01)
        box((s*.078, -.751, .104), (.024, .006, .004), patina)
    upright(0, 0, 16, [
        (-.665, .093, iron), (-.642, .093, alloy), (-.63, .078, black),
        (-.611, .078, brass), (-.601, .069, porcelain), (-.567, .046, cream),
        (-.259, .046, porcelain), (-.229, .055, brass), (-.211, .055, black),
        (-.204, .045, None)])
    for j in range(6):
        y = -.566+j*.053
        upright(0, 0, 16, [(y, .044, cream), (y+.005, .081, porcelain),
                            (y+.014, .081, porcelain), (y+.033, .046, None)])
    upright(0, 0, 16, [
        (-.117, .043, black), (-.107, .054, brass), (-.09, .055, cream),
        (-.074, .047, porcelain), (-.058, .061, porcelain), (-.047, .061, cream),
        (-.035, .045, porcelain), (.014, .045, cream), (.039, .035, copper),
        (.052, .034, brass), (.11, .026, None)])
    tube((0, .061, 0), (0, .083, 0), .04, brass, 6)
    tube((0, .084, 0), (0, .095, 0), .035, iron, 12)
    # Split copper clamp grips the wire just past the first bend.
    tube((0, .11, -.006), (0, .14, -.024), .0244, rubber, 12)
    tube((0, .116, -.0096), (0, .129, -.0174), .027, brass, 12)

    def bracket(x, y, z, face):
        # The stationary cheeks straddle a rotating shaft along local X.
        plate(x, y, face+.01, .247, .181, .023, black, .032)
        plate(x, y, face+.016, .221, .16, .011, iron, .031, .004)
        for s in (-1, 1):
            a = x+s*.078
            plate(a, y, z+.039, .048, .125, z-face+.03, blue, .017, .006)
            tube((a-s*.026, y, z), (a+s*.028, y, z), .053, alloy, 12)
            tube((a+s*.028, y, z), (a+s*.035, y, z), .032, brass, 8)
            tube((a+s*.035, y, z), (a+s*.041, y, z), .021, iron, 6)
        tube((x-.078, y, z), (x+.078, y, z), .027, copper_shadow, 16)

    layer('PowerHandle')
    # Neutral position is biased 68 degrees out from the y axis. Even at the
    # main switch's -54 degree recoil the cross-grip clears the faceplate.
    along = Matrix.Rotation(radians(68), 3, 'X') @ Y
    hub = along*.247
    tube((-.051, 0, 0), (.051, 0, 0), .043, rubber, 16)
    for s in (-1, 1):
        p = X*(s*.037)
        tube(p, p+along*.083, .020, brass, 12, .015)
        tube(p+along*.072, p+along*.213, .012, silver, 10)
        tube(p+along*.081, p+along*.093, .017, iron, 10)
        tube(p+along*.193, p+hub, .017, copper, 12, .023)
        tube(hub+s*.078*X, hub+s*.096*X, .036, iron, 16, .032)
        tube(hub+s*.096*X, hub+s*.1*X, .021, brass, 8)
    tube(hub-.083*X, hub+.083*X, .031, orange, 16)
    for i in range(-3, 4):
        p = hub+i*.016*X
        tube(p-.003*X, p+.003*X, .032, copper_shadow, 12)

    def plinth(w, bottom, top, depth):
        height = top-bottom
        plate(0, bottom+.028, depth*.56, w, .056, depth*1.13, iron, .012)
        plate(0, bottom+.067, depth*.493, w*.88, .036, depth, black)
        plate(0, bottom+.5*height, depth*.34, w*.64, height-.067,
              depth*.712, graphite, .031, .006)
        plate(0, top-.047, depth*.406, w*.754, .088, depth*.826, enamel, .018)
        for s in (-1, 1):
            x = s*w*.376
            tube((x, bottom+.068, -.049), (x, top-.085, -.049), .021, iron, 10)
            for y in (bottom+.119, top-.119):
                box((x, y, -.049), (.069, .035, .062), alloy)
            tube((x, bottom+.049, depth*.351), (x, bottom+.072, depth*.351),
                 .022, silver, 6)
        louvres(0, bottom+.5*height, depth*.34+.009, w*.486, .029,
                max(3, int((height-.24)/.029)))

    def conduit(path, radius, colour):
        # Parallel planar bends with mitred joints. No open cracks or bulbous
        # elbows between the conduits and their compression fittings.
        points = [V(p) for p in path]
        tangent = [(b-a).normalized() for a, b in zip(points, points[1:])]
        n = 10
        v, f = [], []
        for j, p in enumerate(points):
            before = tangent[max(0, j-1)]
            after = tangent[min(j, len(tangent)-1)]
            axis = (before+after).normalized()
            side = Y.cross(axis)/axis.dot(before)
            for k in range(n):
                a = 2*pi*k/n
                v.append(p + radius*(cos(a)*side + sin(a)*Y))
                if j:
                    i, h = j*n+k, j*n+(k+1)%n
                    f.append((i-n, h-n, h, i))
        f.extend([tuple(reversed(range(n))), tuple(range(len(v)-n, len(v)))])
        part(v, f, colour)

    layer('PowerMain')
    plinth(.442, -.671, -.193, .322)
    plate(0, .007, .038, .382, .496, .183, enamel, .055, .013)
    plate(0, .005, .05, .342, .456, .021, rubber, .041, .006)
    plate(0, .002, .067, .332, .443, .025, blue, .036, .008)
    studs(0, .007, .067, .263, .376)
    bracket(0, .1, .13, .067)
    plate(0, -.102, .072, .223, .146, .011, graphite, .017)
    hazard(0, -.15, .075, .02, 10)
    flash(0, -.088, .076, .077)
    for s in (-1, 1):
        for j in range(3):
            box((s*.077, -.11+j*.019, .075), (.041, .007, .008), alloy)
        box((s*.116, .234, -.051), (.067, .046, .139), iron)
        tube((s*.116, .255, -.051), (s*.116, .269, -.051), .016, silver, 6)
        # Ceramic fuse carriers, the broad contact cap and each retaining clip
        # read separately when looking down from the operator's eye height.
        x = .192*s
        box((x, -.001, -.068), (.03, .348, .094), black)
        tube((x, -.142, -.068), (x, .14, -.068), .029, porcelain, 12)
        for k in (-1, 1):
            y = k*.126
            tube((x, y-.027, -.068), (x, y+.027, -.068), .034, brass, 12)
            tube((x, y-.009, -.068), (x, y+.009, -.068), .037, iron, 12)
            box((s*.198, y, -.032), (.036, .018, .017), alloy)
        for i in range(-2, 3):
            tube((x, i*.032-.006, -.068), (x, i*.032+.006, -.068),
                 .031, cream, 12)
    # The cabinet face is .40 m behind the stand-alone switch. Both leads
    # leave the rear socket horizontally so that the walking route stays clear.
    outlets = (-.144, -.024)
    for y in outlets:
        tube((-.571, y, -.408), (-.571, y, -.35), .052, iron, 8)
        tube((-.571, y, -.363), (-.571, y, -.321), .042, brass, 10)
        conduit([(-.571, y, -.336), (-.571, y, -.242), (-.551, y, -.194),
                 (-.502, y, -.17), (-.186, y, -.17), (-.145, y, -.181),
                 (-.121, y, -.211), (-.084, y, -.211), (-.062, y, -.186),
                 (-.062, y, -.116)], .022, rubber)
        for x in (-.453, -.285):
            tube((x-.01, y, -.17), (x+.01, y, -.17), .025, alloy, 10)
        tube((-.062, y, -.178), (-.062, y, -.126), .035, brass, 8)
    box((-.285, -.084, -.17), (.023, .183, .046), blue)
    for y in outlets:
        stud(-.285, y, -.147, .008)

    layer('PowerAux')
    plinth(.529, -.987, -.151, .397)
    plate(0, .226, .085, .66, .873, .328, graphite, .071, .016)
    plate(0, .229, .11, .625, .835, .048, iron, .057, .009)
    plate(0, .229, .13, .595, .806, .028, black, .047, .005)
    plate(0, .229, .151, .58, .792, .028, enamel, .044, .009)
    studs(0, .229, .151, .49, .702, .011)
    # The red/green LED is a live renderer positioned at (-.20,.02,.176).
    plate(-.2, .02, .166, .131, .086, .022, alloy, .016)
    plate(-.2, .02, .173, .108, .063, .011, black, .01)
    plate(-.17, .269, .207, .25, .235, .078, blue, .041, .01)
    bracket(-.17, .26, .335, .207)
    gauge(.116, .394, .155, .142)
    plate(.108, .058, .16, .242, .28, .019, graphite, .023)
    louvres(.108, .124, .167, .199, .018, 5)
    flash(.108, .001, .164, .111)
    hazard(-.139, .495, .155, .029, 6)
    for s in (-1, 1):
        # Cast side handles continue around the rear of the enclosure.
        for y in (.104, .459):
            tube((s*.299, y, -.089), (s*.369, y, -.089), .022, iron, 10)
        tube((s*.361, .091, -.089), (s*.361, .472, -.089), .018, alloy, 12)
        tube((s*.361, .15, -.089), (s*.361, .417, -.089), .025, rubber, 12)
        for i in range(4):
            box((s*.319, -.1+i*.045, -.029), (.027, .021, .175), black)
    plate(0, .668, .195, .702, .071, .451, iron, .018, .006)
    plate(0, .674, .199, .631, .032, .016, black)
    for k in range(3):
        box((-.175+k*.175, .674, .2), (.171, .007, .005), patina)
    # Two ceramic feedthroughs with exposed copper bridge.
    for x in (-.155, .155):
        upright(x, -.045, 12, [(.695, .055, black), (.716, .055, porcelain),
                                (.754, .028, brass), (.793, .029, None)])
        for y in (.72, .74):
            tube((x, y, -.045), (x, y+.009, -.045), .054, cream, 12, .047)
    tube((-.155, .785, -.045), (.155, .785, -.045), .013, copper, 10)

    # The older relay reused the upper breaker case at floor height, putting its
    # pedestal underground. Both platform units use this one floor-based mesh.
    # The existing pulsed lens occupies r=.11, y=2.12–2.40. Keep its surface free.
    layer('PowerRelay')
    plinth(.524, -.003, .631, .406)
    plate(0, .97, .164, .496, .802, .333, graphite, .058, .014)
    plate(0, .97, .19, .466, .764, .041, alloy, .049, .009)
    plate(0, .97, .207, .442, .738, .024, enamel, .04, .008)
    studs(0, .97, .207, .36, .65)
    plate(0, 1.119, .22, .342, .333, .026, black, .036, .006)
    lens(0, 1.12, .236, .139, .023, iron, 24)
    lens(0, 1.12, .251, .12, .024, orange, 24, .114)
    lens(0, 1.12, .256, .094, .01, slot, 24)
    lens(0, 1.12, .272, .073, .022, rubber, 16, .068)
    # Engraved grounding symbol and an unpowered index ring.
    box((0, 1.146, .273), (.009, .047, .003), print_ink)
    for j in range(3):
        box((0, 1.123-.016*j, .273), (.079-.023*j, .008, .003), print_ink)
    for j in range(-3, 4):
        a = turn(20*j)
        box(V((0, 1.12, .237))+a@Y*.129, (.008, .015, .005), cream, a)
    louvres(0, .823, .22, .264, .025, 6)
    hazard(0, .682, .211, .026, 9)
    for s in (-1, 1):
        tube((s*.249, .675, -.054), (s*.249, 1.289, -.054), .019, copper, 10)
        for y in (.694, 1.247):
            box((s*.24, y, -.054), (.07, .045, .083), iron)
        # Return conduits terminate at the optical head's strain relief.
        tube((s*.118, 1.35, 0), (s*.118, 1.467, 0), .018, rubber, 10)
        tube((s*.118, 1.464, 0), (s*.082, 1.55, 0), .018, rubber, 10)
        tube((s*.082, 1.546, 0), (s*.082, 2.038, 0), .016, iron, 10)
    upright(0, 0, 16, [
        (1.33, .191, iron), (1.397, .191, blue), (1.452, .106, rubber),
        (1.472, .106, iron), (1.502, .074, alloy), (1.976, .074, iron),
        (2.013, .108, enamel), (2.066, .15, iron), (2.116, .15, black),
        (2.121, .119, None)])
    for y in (1.571, 1.861):
        tube((0, y, 0), (0, y+.035, 0), .102, graphite, 12)
        tube((0, y+.018, 0), (0, y+.027, 0), .105, brass, 12)
    for i in range(8):
        a = radians(22.5+i*45)
        x, z = .129*cos(a), .129*sin(a)
        tube((x, 2.106, z), (x, 2.418, z), .007, iron, 7)
    upright(0, 0, 20, [
        (2.399, .126, black), (2.405, .152, iron), (2.436, .161, enamel),
        (2.456, .151, blue), (2.489, .078, iron), (2.5, .067, None)])
    for s in (-1, 1):
        box((s*.075, 2.09, .126), (.025, .012, .014), locator, rot(s*30))

    # Small light pipes around the switch. Their local origin is the centre of
    # the control, so the interaction point and the indicator stay together.
    layer('PowerRelaySignal')
    for j in range(18):
        a = turn(20*j)
        box(a @ Y*.084, (.018, .007, .004), locator, a)


build_power()
