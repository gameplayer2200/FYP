def build():
    # All dimensions in metres. The pitch bearing is centred on the chest bone,
    # the lower spherical seat on the waist bone. Keep this entire link rigid.
    b = 'waist'

    def section(z, w, front, back, cut, rake=0.0):
        # Eight-sided pressure casting. Positive rake tips the rear corners up.
        return [(-w + cut, front, z), (w - cut, front, z),
                (w, front + cut, z), (w, back - cut, z + rake),
                (w - cut, back, z + rake), (-w + cut, back, z + rake),
                (-w, back - cut, z + rake), (-w, front + cut, z)]

    def cast(name, mat, dims, edge):
        loft(b, name, mat, [section(*row) for row in dims], edge)

    # A sphere retained in the 52 mm aperture. The flange only flares out
    # beyond the cup once the 24 degree forward lean clears the hip shelf.
    rounds = []
    for deg in (0, 7, 14, 21, 28, 35, 42, 49, 56, 63):
        a = math.radians(deg)
        radius = .0518 * math.cos(a)
        rounds.append([(radius * math.cos(math.pi * j / 24),
                        radius * math.sin(math.pi * j / 24),
                        1.130 + .0518 * math.sin(a)) for j in range(48)])
    loft(b, 'Sway trunnion', 'steel', rounds, .00045)
    rod(b, 'Ball stem', 'graphite', (0, 0, 1.160), (0, 0, 1.183),
        .039, .0014, r2=.037, seg=16)
    cast('Keel foot', 'graphite', [
        (1.173, .039, -.030, .036, .020),
        (1.188, .064, -.031, .050, .021),
        (1.194, .075, -.032, .054, .022),
        (1.201, .075, -.032, .054, .022)], .0016)
    cast('Foot isolation seam', 'rubber', [
        (1.200, .073, -.030, .052, .022),
        (1.205, .073, -.030, .052, .022)], .0006)
    cast('Lower manifold', 'navy', [
        (1.204, .077, -.032, .053, .022),
        (1.211, .077, -.032, .053, .022),
        (1.220, .058, -.027, .046, .016)], .00145)

    # One inclined enclosed backbone carries bending loads. A recessed
    # pressure web is visible through the pierced external cheek plates.
    cast('Inclined spine', 'graphite', [
        (1.205, .049, -.018, .044, .012),
        (1.231, .046, -.010, .050, .011),
        (1.298, .042, .008, .065, .010),
        (1.338, .049, .014, .067, .011),
        (1.356, .053, .010, .062, .014)], .0022)

    # Overlapping removable back castings. Only the lower lips and crown
    # stand proud of the spine, leaving the inter-section gaskets in shadow.
    def shoe_point(z, offset, width, rise):
        y = .050 + (z - 1.231) * .176 + offset
        return [(-width, y - .022, z), (-width + .008, y - .022, z),
                (-width + .012, y - .011, z + rise), (width - .012, y - .011, z + rise),
                (width - .008, y - .022, z), (width, y - .022, z),
                (width, y - .010, z), (width - .010, y, z + rise),
                (-width + .010, y, z + rise), (-width, y - .010, z)]

    for i, (z, w, color) in enumerate(((1.216, .052, 'steel'),
                                        (1.257, .048, 'navy'),
                                        (1.298, .052, 'steel'))):
        loft(b, 'Dorsal shear shoe %02d' % i, color, [
            shoe_point(z, .005, w - .004, .006),
            shoe_point(z + .007, .010, w, .006),
            shoe_point(z + .026, .009, w, .005),
            shoe_point(z + .036, .003, w - .005, .004)], .0013)

    outer = [(-.006, 1.215), (.021, 1.213), (.031, 1.228), (.058, 1.324),
             (.054, 1.339), (.025, 1.339), (.015, 1.322), (-.011, 1.232)]
    inner = [(.002, 1.239), (.016, 1.239), (.023, 1.248), (.040, 1.301),
             (.038, 1.311), (.028, 1.311), (.022, 1.304), (.000, 1.248)]
    faces = []
    for j in range(8):
        k = (j + 1) % 8
        faces.extend(((j, k, 8+k, 8+j), (16+k, 16+j, 24+j, 24+k),
                      (j, 16+j, 16+k, k), (8+k, 24+k, 24+j, 8+j)))
    for s in (-1, 1):
        vs = [(s*x, y, z) for x in (.041, .056) for y, z in outer + inner]
        mesh(b, 'Pierced compression web', 'navy', vs, faces, .0014)
        for y, z in ((.011, 1.226), (.037, 1.325)):
            bolt(b, 'Web lock', (s*.056, y, z), (s, 0, 0), .0048)

    # The wider upper manifold flares into a pitch cradle. The changing
    # radii along X give the corners relief during mixed roll and yaw.
    cast('Upper hydraulic bridge', 'graphite', [
        (1.326, .062, -.025, .054, .017),
        (1.338, .081, -.032, .061, .020),
        (1.350, .092, -.032, .064, .021)], .0017)
    cast('Bridge insulating shim', 'black', [
        (1.349, .089, -.030, .062, .021),
        (1.355, .089, -.030, .062, .021)], .0008)
    cast('Saddle casting', 'navy', [
        (1.354, .095, -.032, .064, .021),
        (1.362, .095, -.032, .064, .021),
        (1.371, .076, -.029, .045, .017),
        (1.380, .057, -.021, .024, .010)], .0015)

    def saddle(x):
        radii = (.02125 + .225*abs(x), .041 + .075*abs(x))
        steps = list(range(-48, 49, 6))
        return [(x, r * math.sin(math.radians(a)), 1.417 - r * math.cos(math.radians(a)))
                for r, angles in ((radii[0], steps), (radii[1], reversed(steps)))
                for a in angles]
    loft(b, 'Pitch bearing saddle', 'steel',
         [saddle(x) for x in (-.059, -.040, -.019, 0, .019, .040, .059)], .00065)
    for s in (-1, 1):
        bolt(b, 'Pitch keeper', (s*.059, .000, 1.378), (s, 0, 0), .0043)
        bolt(b, 'Bridge anchor', (s*.072, -.032, 1.3575), (0, -1, 0), .0036)

    # A transversely inclined shock between two real bored pin eyes. Eye
    # centres share one Y coordinate so the cast lugs see no twisting load.
    drive_y = -.052
    x0, z0, x1, z1 = -.025, 1.206, .027, 1.339
    def axis(t):
        return (x0 + t*(x1 - x0), drive_y, z0 + t*(z1 - z0))

    for x, z, polarity in ((x0, z0, 1), (x1, z1, -1)):
        lugs = [(-.025, -.007), (-.014, -.018), (.012, -.018), (.025, -.006),
                (.025, .012), (.015, .021), (-.015, .021), (-.025, .012)]
        plate(b, 'Damper clevis', 'steel',
              [(x + u, z + polarity*v) for u, v in lugs], 'Y', -.036, .006, .0015)
        tube(b, 'Pin eye', 'graphite', (x, -.068, z), (x, -.035, z),
             .019, .010, .0014)
        tube(b, 'Journal liner', 'alloy', (x, -.070, z), (x, -.039, z),
             .0103, .0072, .00055)
        tube(b, 'Hollow clevis pin', 'black', (x, -.071, z), (x, -.028, z),
             .0073, .0045, .0004, seg=12)
        tube(b, 'Locking washer', 'steel', (x, -.0694, z), (x, -.068, z),
             .0158, .0113, .0003, seg=24)

    rod(b, 'Shock piston', 'chrome', axis(.080), axis(.494), .0107, .00065)
    rod(b, 'Rod end', 'steel', axis(.072), axis(.191), .0146, .001, r2=.0128)
    rod(b, 'Wiper collar', 'rubber', axis(.391), axis(.454), .0142, .0008)
    rod(b, 'Packing nut', 'alloy', axis(.429), axis(.491), .019, .00075, seg=12)
    rod(b, 'Damper body', 'graphite', axis(.477), axis(.902), .0205, .0013)
    rod(b, 'Valve jacket', 'blue', axis(.519), axis(.791), .0228, .0013, seg=16)
    rod(b, 'Cylinder shoulder', 'steel', axis(.815), axis(.915), .0211, .0008, r2=.0158)
    # A small painted manual bleed lever, mounted on the face of the jacket.
    a = math.atan2(x1 - x0, z1 - z0)
    x, _, z = axis(.637)
    box(b, 'Bleed recess', 'black', (x, -.0746, z), (.014, .0045, .031), .001,
        rot=(0, a, 0))
    box(b, 'Bleed key', 'lime', (x, -.077, z), (.009, .0045, .023), .0012,
        rot=(0, a, 0))

    # Supply and return run in pairs. A service loop at each side keeps the
    # hoses outside the damper travel, without filling the window behind it.
    for s in (-1, 1):
        for name, color, rad, values in (
                ('Braided feed', 'red', .0066,
                 [(.053,-.018,1.215), (.057,-.023,1.236), (.063,-.036,1.257),
                  (.065,-.041,1.280), (.060,-.036,1.301), (.054,-.020,1.330)]),
                ('Low pressure return', 'rubber', .0086,
                 [(.065,-.001,1.211), (.072,-.008,1.233), (.078,-.021,1.256),
                  (.080,-.025,1.280), (.077,-.018,1.307), (.065,-.002,1.332)])):
            path = [(s*x, y, z) for x, y, z in values]
            hose(b, name, color, path, rad)
            for p, q in ((path[0], path[1]), (path[-1], path[-2])):
                def along(t):
                    return tuple(a + (c-a)*t for a, c in zip(p, q))
                rod(b, 'Union flat', 'steel', along(-.18), along(.25),
                    rad + .004, .00065, seg=8)
        box(b, 'Twin line saddle', 'graphite', (s*.0728, -.0325, 1.280),
            (.044, .021, .010), .0025, rot=(0, 0, s*.8176))
        box(b, 'Clip lock', 'steel', (s*.078, -.0376, 1.280),
            (.009, .009, .008), .0012, rot=(0, 0, s*.8176))
