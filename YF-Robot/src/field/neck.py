"""YF survey head tilt cradle. Dimensions in millimetres before the geometry API."""


def build():
    from math import cos, sin, pi, hypot

    b = 'neck'
    base = 'chest'

    def mm(*p):
        return tuple(v * .001 for v in p)

    def level(z):
        return mm(0, 0, z)

    # Fixed socket and recessed bearing race. The only exposed moving lip has
    # 9 mm of relief over the stationary outer ring, for small attitude changes.
    rod(base, 'Socket foot', 'graphite', level(1690), level(1694), .072, .0008, seg=56)
    tube(base, 'Mast socket', 'graphite', level(1690), level(1705), .0745, .062, .00075, 56)
    rod(base, 'Spindle seat', 'steel', level(1693), level(1700.4), .038, .00065, seg=40)
    tube(base, 'Socket guard', 'navy', level(1700), level(1707), .075, .065, .00085, 56)
    tube(base, 'Bearing seat', 'steel', level(1705), level(1708), .0649, .062, .00055, 56)
    rod(b, 'Yaw rotor', 'graphite', level(1701), level(1719), .0557, .0009, .056, 56)
    tube(b, 'Rolling track', 'steel', level(1709), level(1716), .060, .0555, .00065, 56)
    tube(b, 'Race shoulder', 'alloy', level(1712), level(1714), .0604, .0598, .00028, 56)
    rod(b, 'Crown flange', 'steel', level(1716), level(1723), .070, .00115, .068, 48)
    # A keyed deck leaves a visible titanium rim and a service flat.
    deck = [(-30, -58), (30, -58), (53, -38), (63, -9), (63, 13),
            (44, 47), (29, 55), (-29, 55), (-44, 47), (-63, 13),
            (-63, -9), (-53, -38)]
    plate(b, 'Keyed saddle', 'graphite', [mm(*p) for p in deck], 'Z', 1.722, 1.726, .0008)
    for s in (-1, 1):
        for y in (-12, 14):
            bolt(b, 'Deck lock', mm(s*55, y, 1726), (0, 0, 1), .0037)

    # Protected drive, tilted forward to keep the rear of the cradle clear.
    # Its faceted cross-section fits between the fork blades, leaving open sides.
    def gland(z, y, w, d, c):
        return [mm(x, y+j, z) for x, j in (
            (-w+c, -d), (w-c, -d), (w, -d+c), (w, d-c),
            (w-c, d), (-w+c, d), (-w, d-c), (-w, -d+c))]

    loft(b, 'Pitch gearbox', 'graphite', [
        gland(1724, -2, 23, 27, 8), gland(1736, -2, 23, 27, 8),
        gland(1744, -5, 19, 20, 6), gland(1771, -17, 17, 16, 5),
        gland(1786, -21, 21, 18, 5), gland(1793, -21, 21, 18, 5)], .00115)
    loft(b, 'Motor jacket', 'steel', [
        gland(1748, -6.7, 19.5, 20, 5.5), gland(1763, -13.3, 18.5, 18, 5.5)], .00065)

    # Hollow structural webs. Each contour is ordered foot -> front -> heel,
    # with paired corner counts so the opening is genuinely clear through X.
    outside = [(-43, 1724), (-46, 1731), (-43, 1753), (-45, 1788),
               (-42, 1797), (-34, 1807), (-14, 1807), (1, 1791),
               (45, 1736), (45, 1729), (39, 1724)]
    window = [(-25, 1741), (-29, 1744), (-29, 1754), (-29, 1778),
              (-27, 1781), (-22, 1783), (-17, 1782), (-10, 1775),
              (13, 1747), (12, 1743), (8, 1741)]
    count = len(outside)
    faces = [(i*count+j, i*count+(j+1)%count, ((i+1)%4)*count+(j+1)%count,
              ((i+1)%4)*count+j) for i in range(4) for j in range(count)]

    # Allow 0.3 mm axial clearance to the head stub at |X| = 48.9 mm.
    def axle(x):
        return mm(x, -24, 1817)

    rod(b, 'Pitch drive', 'graphite', axle(-31), axle(31), .031, .0013, seg=48)
    tube(b, 'Pitch bell', 'steel', axle(-18), axle(18), .032, .030, .0009, 48)
    for s in (-1, 1):
        def cheek(name, mat, yz, x0, x1, bevel):
            lo, hi = sorted((s*x0, s*x1))
            plate(b, name, mat, [mm(*p) for p in yz], 'X', lo*.001, hi*.001, bevel*.001)

        points = [mm(s*x, y, z) for x, pts in (
            (24, outside), (38, outside), (38, window), (24, window)) for y, z in pts]
        mesh(b, 'Windowed trunnion fork', 'navy', points, faces, .00145)
        # Flat tension strap and its two raised pin pads follow the heel web.
        cheek('Rear tie', 'steel', [(22, 1730), (36, 1730), (39, 1735),
              (-6, 1792), (-17, 1792), (-19, 1788)], 37.5, 41.5, .95)
        cheek('Front cheek', 'blue', [(-47, 1734), (-42, 1729), (-33, 1731),
              (-34, 1777), (-40, 1789), (-45, 1786)], 37.5, 42, 1.1)
        for y, z in ((30, 1735), (-10, 1786), (-40, 1737)):
            rod(b, 'Tie bush', 'graphite', mm(40*s, y, z), mm(43*s, y, z), .0068, .00048)
            bolt(b, 'Tie pin', mm(43*s, y, z), (s, 0, 0), .00395)
        # Splayed outboard braces carry the front of the axle to the perimeter
        # of the deck. The open triangle behind each brace exposes the fork.
        def brace_section(x, y, z, half_w, half_d):
            return [(s*(x*.001+u), v, w) for u, v, w in gland(z, y, half_w, half_d, 2)]
        loft(b, 'Splayed pitch brace', 'steel', [
            brace_section(53, -26, 1724, 6, 9), brace_section(53, -26, 1734, 6, 9),
            brace_section(47, -38, 1767, 4.5, 7), brace_section(46, -39, 1776, 5, 7)], .0009)
        for x0, x1, y, z in ((45, 61, -26, 1734), (40, 53, -39, 1773)):
            rod(b, 'Brace clevis', 'navy', mm(x0*s, y, z), mm(x1*s, y, z), .008, .0007)
            bolt(b, 'Clevis cap', mm(x1*s, y, z), (s, 0, 0), .004)
        rod(b, 'Pitch hub', 'steel', axle(26*s), axle(40*s), .028, .0009, .023, 40)
        tube(b, 'Pitch lip seal', 'rubber', axle(39*s), axle(43*s), .022, .017, .00052)
        rod(b, 'Pitch journal', 'alloy', axle(39*s), axle(45*s), .0178, .00055, .017, 40)
        rod(b, 'Pitch key', 'steel', axle(44.5*s), axle(48.6*s), .014, .00052, seg=40)

    # Corrugated jacket. Sweep continuous cross-sections along a cubic in YZ,
    # with rings normal to the path and a rounded rib profile every ~4 mm.
    def boot(x, yz, radius, ribs):
        rings = []
        for j in range(6*ribs+1):
            u = j/(6*ribs)
            v = 1-u
            weights = (v**3, 3*u*v*v, 3*u*u*v, u**3)
            slope = (-3*v*v, 3*v*v-6*u*v, 6*u*v-3*u*u, 3*u*u)
            y, z = (sum(p[k]*w for p, w in zip(yz, weights)) for k in range(2))
            dy, dz = (sum(p[k]*w for p, w in zip(yz, slope)) for k in range(2))
            length = hypot(dy, dz)
            r = radius - .48*cos(2*pi*j/6)
            rings.append([mm(x+r*cos(t), y+r*dz/length*sin(t), z-r*dy/length*sin(t))
                          for t in (2*pi*i/16 for i in range(16))])
        loft(b, 'Ribbed signal conduit', 'red', rings)

    boot(-10, [(-50, 1730), (-67, 1757), (-47, 1762), (-35, 1788)], 5.6, 15)
    cable(b, 'Power return', 'rubber', [mm(10, -49, 1730), mm(9, -53, 1749),
          mm(9, -41, 1763), mm(10, -34, 1787)], .0051)
    for s in (-1, 1):
        rod(b, 'Cable socket', 'steel', mm(10*s, -49, 1725), mm(10*s, -51, 1733),
            .00875, .0006, .0081, 8)
        rod(b, 'Crimp collar', 'steel', mm(10*s, -37, 1783), mm(10*s, -33, 1791),
            .00765, .0005, .008, 12)

    # One removable lock on the rear heel, visible when servicing the head.
    box(b, 'Interlock recess', 'rubber', mm(0, 31, 1731), mm(31, 17, 11), .00155)
    plate(b, 'Transport lock', 'lime', [mm(y, z) for y, z in (
        (26, 1736), (26, 1739), (37, 1743), (45, 1743), (45, 1737),
        (40, 1737), (39, 1733))], 'X', -.010, .010, .00085)

