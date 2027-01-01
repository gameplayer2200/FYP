"""Underframe and boarding step of the stranded public-platform car.

The mounting transform is (-41.5, 94.35, 175), identity rotation and scale.
Coordinates use the hardparts convention (metres, Y up, door towards -Z).
The tunnel floor is at -0.319. Only 27 cm of the wheel wells show below
the sill: draw the visible wheel sectors instead of putting full disks
through the floor. The raised east rail uses x=0.588..0.948, y=0.004.
"""


def _tail_underframe():
    shadow = ('16151d', 3)
    rubber = ('242029', 3)
    graphite = '35343d'
    sill = '49464d'
    iron = ('585660', 2)
    steel = ('7b7877', 2)
    wear = ('979085', 2)
    oxide = '5d3a34'
    old_red = '793c36'
    rust = ('80503c', 7)
    brass = ('95744c', 7)
    paint = 'b08a4b'
    paper = ('ad9e7f', 6)

    def prism(o, u, v, points, thickness, color):
        """Extrude a flat stamping. The normal comes from its two planar axes."""
        w = u.cross(v)
        if sum(a*d - b*c for (a, b), (c, d) in zip(points, points[1:] + points[:1])) < 0:
            points = points[::-1]
        n = len(points)
        verts = [V(o) + u*x + v*y + w*dz
                 for dz in (-thickness*.5, thickness*.5) for x, y in points]
        faces = [tuple(reversed(range(n))), tuple(range(n, 2*n))]
        faces.extend((j, (j+1) % n, (j+1) % n + n, j+n) for j in range(n))
        part(verts, faces, color)

    def cut(o, u, v, width, height, depth, bite, c):
        x, y, b = width*.5, height*.5, bite
        prism(o, u, v, [(-x+b, -y), (x-b, -y), (x, -y+b), (x, y-b),
                        (x-b, y), (-x+b, y), (-x, y-b), (-x, -y+b)], depth, c)

    def lathe(origin, u, v, rows, sides=12, start=0, end=360):
        """Turned profiles. Each row gives axial offset, radius and outgoing finish."""
        closed = end-start == 360
        w = u.cross(v)
        count = sides if closed else sides+1
        radials = [u*cos(a) + v*sin(a) for a in
                   [radians(start+(end-start)*j/sides) for j in range(count)]]
        p = V(origin)
        points = [p + w*offset + n*radius for offset, radius, _ in rows for n in radials]
        faces = []
        colors = []
        for k, (_, _, c) in enumerate(rows[:-1]):
            for j in range(sides):
                i = k*count + j
                ii = k*count + (j+1) % count
                faces.append((i, ii, ii+count, i+count))
                colors.append(c)
        # A wheel sector ends under the solid side beam. Its top remains open.
        if closed and rows[0][:2] != rows[-1][:2]:
            faces.extend((tuple(reversed(range(count))),
                          tuple(range(len(points)-count, len(points)))))
            colors.extend((rows[0][2], rows[-1][2]))
        part(points, faces, shadow)
        geom[group][2][-len(colors):] = [(c, 0) if isinstance(c, str) else c for c in colors]

    def hose(path, radius, color, n=6):
        """Transport a tube along the spring or hose without caps at each bend."""
        pts = [V(p) for p in path]
        verts, faces = [], []
        side = None
        for i, p in enumerate(pts):
            t = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized()
            if side is None:
                side = X if abs(t.x) < .82 else Z
            side = (side - t*side.dot(t)).normalized()
            up = t.cross(side)
            start = len(verts)
            for j in range(n):
                a = j*2*pi/n
                verts.append(p + (side*cos(a) + up*sin(a))*radius)
                if i:
                    a0, a1 = start+j, start+(j+1) % n
                    faces.append((a0-n, a1-n, a1, a0))
        part(verts, faces, color)

    def pin_x(side, y, z, outer, radius=.014, c=steel):
        tube((side*(outer-.011), y, z), (side*outer, y, z), radius, c, 6)

    def edge_bolt(x, y, front_z, side, r=.015):
        tube((x, y, front_z), (x, y, front_z+side*.011), r, steel, 6)

    layer('TailBogies')
    # Continuous box girder hidden behind the side lips. Two visible openings
    # align with the suspension units, with shallow equipment doors in between.
    box((0, -.08, 0), (2.51, .072, 9.985), shadow)
    for s in (-1, 1):
        prism((0, 0, 0), X*s, Y,
              [(1.194, -.028), (1.35, -.028), (1.36, -.044), (1.36, -.068),
               (1.322, -.092), (1.225, -.092), (1.194, -.066)], 9.987, graphite)
        box((s*1.359, -.047, 0), (.009, .013, 9.944), sill)
        for end in (-1, 1):
            cut((s*1.273, -.156, end*4.645), Z, Y, .68, .207, .155, .032, graphite)
            cut((s*1.35, -.157, end*4.65), Z, Y, .55, .124, .012, .019, rubber)
            for k in range(3):
                box((s*1.359, -.12-.033*k, end*4.65), (.011, .011, .435), iron)
            # Jacking pad with a worn ochre lifting mark.
            box((s*1.303, -.26, end*4.42), (.114, .039, .164), oxide)
            box((s*1.356, -.264, end*4.42), (.012, .014, .092), paint)
            for z in (4.36, 4.914):
                pin_x(s, -.16, end*z, 1.361, .011)

        # Two recessed, serviceable battery drawers. The reservoir is offset
        # to avoid mirroring the same sequence of hardware along both sides.
        for i, z0 in enumerate((-.475, .475)):
            z = s*z0
            cut((s*1.179, -.167, z), Z, Y, .922, .194, .209, .022, graphite)
            cut((s*1.29, -.167, z), Z, Y, .877, .17, .027, .014, iron if i else oxide)
            cut((s*1.306, -.167, z), Z, Y, .834, .129, .011, .01, sill)
            for j in (-1, 1):
                box((s*1.325, -.17, z+j*.315), (.032, .118, .046), shadow)
                box((s*1.344, -.169, z+j*.315), (.015, .063, .03), steel)
            if i == 0:
                for j in range(9):
                    box((s*1.313, -.166, z+(j-4)*.05), (.009, .069, .023), rubber)
            else:
                cut((s*1.315, -.165, z+.084), Z, Y, .27, .069, .012, .011, shadow)
                for j in range(3):
                    box((s*1.322, -.147-j*.015, z+.061+j*.012),
                        (.006, .006, .16-j*.043), paper)
                box((s*1.321, -.165, z-.141), (.01, .069, .079), old_red)
                box((s*1.328, -.164, z-.141), (.007, .01, .052), paper)

        # Air reservoir, brake feed and a mid-car shunt valve.
        for end in (-1, 1):
            z = 1.353*end
            lathe((s*1.166, -.193, z), X, Y, [
                (-.323, .039, oxide), (-.282, .085, graphite),
                (.282, .085, graphite), (.323, .039, oxide)], 10)
            for j in (-1, 1):
                tube((s*1.166, -.193, z+j*.175-.012), (s*1.166, -.193, z+j*.175+.012),
                     .09, iron, 10)
                box((s*1.18, -.106, z+j*.175), (.142, .058, .028), iron)
            hose([(s*1.17, -.19, z-.326), (s*1.25, -.13, z-.359),
                  (s*1.317, -.109, z-.322), (s*1.317, -.109, z+.275),
                  (s*1.281, -.15, z+.343), (s*1.159, -.188, z+.322)], .013, rust)
            tube((s*1.166, -.181, z), (s*1.302, -.181, z), .036, brass, 8)
            pin_x(s, -.181, z, 1.319, .022, oxide)

    # Two bogies, paired running wheels, crossbars and four articulated frames.
    for bz in (-3.027, 3.027):
        for off in (-.705, .705):
            z = bz+off
            tube((-1.20, -.105, z), (1.20, -.105, z), .052, rubber, 8)
        for s in (-1, 1):
            # The upper arc is hidden behind the sill. Using a section avoids
            # both buried triangle cost and cutting a wheel through the aisle.
            for off in (-.705, .705):
                z = bz+off
                lathe((0, -.105, z), Y, Z*s, [
                    (.961, .158, rubber), (.961, .212, iron),
                    (1.076, .212, steel), (1.09, .20, iron),
                    (1.09, .16, oxide), (1.071, .147, graphite),
                    (1.071, .09, rubber), (1.133, .076, shadow)], 14, 78, 282)

            # The depressed centre of the pressed-steel bogie frame carries
            # the bolster and the two helical springs.
            outline = [(-1.106, -.101), (-.983, -.106), (-.88, -.119),
                       (-.838, -.089), (-.564, -.089), (-.396, -.178),
                       (-.271, -.192), (.271, -.192), (.396, -.178),
                       (.564, -.089), (.838, -.089), (.88, -.119),
                       (.983, -.106), (1.106, -.101), (1.106, -.157),
                       (.948, -.174), (.681, -.195), (.537, -.195),
                       (.33, -.249), (-.33, -.249), (-.537, -.195),
                       (-.681, -.195), (-.948, -.174), (-1.106, -.157)]
            prism((s*1.186, 0, bz), Z, Y, outline, .169, graphite)
            cut((s*1.2, -.241, bz), Z, Y, .709, .039, .224, .011, iron)
            cut((s*1.2, -.086, bz), Z, Y, .747, .046, .238, .012, iron)
            for off in (-.705, .705):
                z = bz+off
                cut((s*1.26, -.136, z), Z, Y, .258, .167, .104, .022, iron)
                tube((s*1.31, -.134, z), (s*1.329, -.134, z), .079, shadow, 12)
                tube((s*1.329, -.134, z), (s*1.347, -.134, z), .063, sill, 12, .057)
                pin_x(s, -.134, z, 1.355, .024, rust)
                for k in (-.095, .095):
                    pin_x(s, -.136, z+k, 1.319, .013)
                sign = 1 if off > 0 else -1
                # Brake shoe and diagonal torque link.
                cut((s*1.095, -.188, z+sign*.232), Z, Y, .053, .11, .12, .012, oxide)
                beam((s*1.28, -.148, z+sign*.139),
                     (s*1.284, -.096, z+sign*.375), .038, .025, steel)
                pin_x(s, -.132, z+sign*.304, 1.282)
                cz = bz+sign*.198
                tube((s*1.216, -.106, cz), (s*1.216, -.211, cz), .045, rubber, 8)
                for y in (-.194, -.11):
                    tube((s*1.22, y-.008, cz), (s*1.22, y+.008, cz), .087, iron, 10)
                hose([(s*(1.22+.072*cos(a)), -.194+.085*k/20,
                       cz+.072*sin(a)) for k in range(21) for a in [k*pi/4]], .011, steel, 5)
                bb = bz+sign*.42
                beam((s*1.281, -.2, bb-sign*.053), (s*1.281, -.137, bb+sign*.071),
                     .015, .021, oxide)
            tube((s*1.17, -.168, bz), (s*1.305, -.168, bz), .064, shadow, 10)
            pin_x(s, -.168, bz, 1.315, .046, iron)
            pin_x(s, -.168, bz, 1.324, .022, brass)

    # Rear end draft pocket, cast automatic coupler with male and female
    # contacts, side buffers and looped stopcock hoses. No parts in the
    # boarded end's outward door sweep.
    # The old east traction beam continues beyond the nose at x=.587..947,
    # y=.004. Rebate the lower cross member over both running channels.
    # The draft pocket stays at its original height, between the channels.
    cut((0, .153, 5.134), X, Y, 2.619, .234, .216, .045, graphite)
    cut((0, .172, 5.238), X, Y, 2.377, .248, .038, .034, oxide)
    cut((0, -.082, 5.073), X, Y, 1.104, .368, .255, .054, graphite)
    cut((0, -.016, 5.215), X, Y, 1.086, .282, .065, .031, oxide)
    cut((0, .015, 5.247), X, Y, .784, .392, .083, .066, rubber)
    cut((0, .015, 5.286), X, Y, .539, .314, .017, .059, iron)
    lathe((0, .015, 0), X, Y, [
        (5.28, .136, graphite), (5.338, .136, steel), (5.341, .099, iron),
        (5.44, .099, rust), (5.49, .149, graphite)], 12)
    cut((0, .021, 5.50), X, Y, .509, .321, .146, .074, sill)
    cut((0, .021, 5.582), X, Y, .47, .292, .029, .071, iron)
    lathe((-.103, .026, 0), X, Y, [
        (5.591, .093, oxide), (5.608, .093, steel),
        (5.674, .039, iron), (5.69, .021, shadow)], 12)
    lathe((.101, .026, 0), X, Y, [
        (5.59, .097, graphite), (5.615, .097, iron),
        (5.615, .08, rubber), (5.599, .066, shadow)], 12)
    cut((0, .224, 5.491), X, Y, .326, .11, .176, .022, rubber)
    box((0, .229, 5.578), (.3, .072, .016), graphite)
    for i in range(7):
        tube(((i-3)*.039, .224, 5.584), ((i-3)*.039, .224, 5.597), .011, brass, 8)
    for s in (-1, 1):
        for y in (-.111, .142):
            edge_bolt(s*.307, y, 5.285, 1, .021)
        # Raised buffer shoes leave a visible air gap over the live beam.
        x, buffer_y = s*.996, .191
        cut((x, buffer_y, 5.241), X, Y, .431, .301, .077, .055, graphite)
        lathe((x, buffer_y, 0), X, Y, [
            (5.272, .12, iron), (5.314, .12, oxide), (5.32, .086, steel),
            (5.416, .086, graphite), (5.427, .136, graphite)], 12)
        cut((x, buffer_y, 5.44), X, Y, .417, .279, .052, .056, rubber)
        cut((x, buffer_y, 5.468), X, Y, .37, .239, .02, .046, sill)
        cut((x, buffer_y, 5.481), X, Y, .301, .171, .013, .05, graphite)
        x = s*.465
        lathe((x, .032, 0), X, Y, [
            (5.232, .063, rubber), (5.275, .063, oxide),
            (5.28, .047, brass), (5.324, .047, graphite)], 10)
        tube((x, .106, 5.30), (x, -.049, 5.30), .026, brass, 8)
        beam((x, .101, 5.30), (s*.571, .16, 5.30), .025, .025,
             old_red if s < 0 else paint)
        # Return each hose inside the shoe. The loop bends in depth too,
        # leaving room for the pipe collars beside the central drawbar.
        hose([(x, -.035, 5.30), (s*.442, -.122, 5.344), (s*.431, -.189, 5.358),
              (s*.446, -.222, 5.364), (s*.482, -.225, 5.356), (s*.517, -.195, 5.339),
              (s*.525, -.13, 5.32), (s*.518, -.091, 5.294)], .018, rubber, 8)
        tube((s*.52, -.126, 5.316), (s*.518, -.073, 5.274), .03, iron, 8)
        tube((s*.518, -.08, 5.28), (s*.518, -.08, 5.213), .034, oxide, 8)
        for u in (.637, .734):
            edge_bolt(s*u, .17, 5.254, 1)

    layer('TailStep')
    # The original MC_踏板碰撞 top is exactly 160 mm below the door.
    # The eastern rail top already sits 4 mm above the threshold. A fitted
    # metal edge wraps it rather than driving a stair through the railhead.
    cut((0, -.122, -5.015), X, Y, 2.684, .218, .103, .039, graphite)
    cut((-.187, -.078, -5.057), X, Y, 1.523, .14, .054, .015, sill)
    for s in (-1, 1):
        x = s*1.123
        cut((x, -.14, -5.072), X, Y, .34, .224, .081, .029, oxide)
        cut((x, -.135, -5.11), X, Y, .301, .165, .021, .026, graphite)
        for k in (-.111, .111):
            edge_bolt(x+k, -.137, -5.117, -1, .014)
        # Captive towing eye either side of the entrance.
        tube((x, -.132, -5.112), (x, -.132, -5.167), .045, iron, 10)
        lathe((x, -.189, 0), X, Y, [
            (-5.195, .036, steel), (-5.195, .063, oxide),
            (-5.153, .063, graphite), (-5.153, .036, shadow),
            (-5.195, .036, shadow)], 12)

    # Side cheek, an attached tread and a recessed riser. Both high and low
    # landings meet the old collision planes without changing the door pivot.
    for x in (-.903, -.187, .521):
        prism((x, 0, 0), Z, Y,
              [(-5.734, -.294), (-5.711, -.218), (-5.135, -.218),
               (-5.114, -.117), (-5.048, -.116), (-5.048, -.306),
               (-5.694, -.311)], .068, graphite)
        box((x, -.306, -5.605), (.092, .021, .217), shadow)
    cut((-.187, -.25, -5.693), X, Y, 1.486, .111, .092, .015, graphite)
    cut((-.187, -.191, -5.406), X, Z, 1.513, .672, .051, .035, iron)
    cut((-.187, -.17, -5.392), X, Z, 1.443, .574, .017, .024, rubber)
    # Raised louvres and interrupted nosing in two independent removable pans.
    for centre in (-.549, .175):
        cut((centre, -.166, -5.393), X, Z, .698, .535, .011, .028, sill)
        for k in range(6):
            z = -5.175-.087*k
            for j in range(3):
                x = centre + (j-1)*.184
                box((x, -.159, z), (.148, .004, .016), graphite, (-1)**k*10)
                box((x, -.157, z-.006), (.142, .002, .003), steel, (-1)**k*10)
        for i in (-1, 1):
            for j in (-1, 1):
                x, z = centre + i*.304, -5.395+j*.204
                tube((x, -.163, z), (x, -.156, z), .012, steel, 6)
    box((-.187, -.176, -5.714), (1.448, .032, .051), oxide)
    for x, width in ((-.76, .244), (-.364, .475), (.127, .361), (.416, .158)):
        box((x, -.158, -5.715), (width, .005, .026), paint)
    for x in (-.829, -.488, -.069, .433):
        edge_bolt(x, -.26, -5.739, -1, .011)
        edge_bolt(x, -.072, -5.082, -1, .012)
    for x in (-.688, -.187, .313):
        cut((x, -.075, -5.089), X, Y, .372, .058, .012, .011, graphite)
        for k in range(4):
            box((x-.111+.074*k, -.075, -5.097), (.048, .022, .006), rubber)

    # Rail shoe stays just inside the existing rail and under the swing door.
    box((.766, .005, -5.417), (.359, .006, .658), graphite)
    box((.571, -.083, -5.411), (.021, .172, .662), iron)
    box((.586, -.005, -5.408), (.048, .023, .658), steel)
    for k in range(4):
        z = -5.19-.146*k
        box((.766, .008, z), (.318, .004, .116), sill)
        box((.766, .01, z), (.235, .003, .013), graphite, -15)
        for x in (.625, .904):
            tube((x, .008, z), (x, .012, z), .012, steel, 6)
    for z, w in ((-5.21, .191), (-5.425, .201), (-5.641, .136)):
        box((.584, .008, z), (.03, .004, w), paint)


_tail_underframe()
