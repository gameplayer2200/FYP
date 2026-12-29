"""YF field rig, torso-local hard points in world rest space."""


def build():
    from math import sin, cos, pi, sqrt

    b = 'chest'
    aft = (0, 1, 0)

    # A stamped steel carrier drops onto the rear bosses of the chest.
    # The bottom pad is the third load point, clear of the rotating waist.
    outline = [
        (-.168, 1.674), (-.146, 1.696), (-.084, 1.696),
        (-.066, 1.681), (.007, 1.681), (.032, 1.698),
        (.143, 1.698), (.167, 1.674), (.167, 1.612),
        (.127, 1.561), (.118, 1.502), (.068, 1.458),
        (.024, 1.426), (-.028, 1.426), (-.059, 1.452),
        (-.076, 1.491), (-.133, 1.521), (-.168, 1.565)]
    plate(b, 'Field cradle', 'graphite', outline, 'Y', .094, .113, .003)
    plate(b, 'Lower shoe', 'navy',
          [(-.066, 1.494), (-.037, 1.503), (.011, 1.481),
           (.040, 1.455), (.018, 1.428), (-.024, 1.428),
           (-.046, 1.447)], 'Y', .111, .154, .003)
    plate(b, 'Winch cheek', 'blue',
          [(.103, 1.581), (.103, 1.673), (.126, 1.691),
           (.160, 1.674), (.174, 1.646), (.174, 1.595),
           (.153, 1.568), (.127, 1.568)], 'X', -.186, -.162, .003)
    plate(b, 'Hinge cheek', 'navy',
          [(.104, 1.611), (.104, 1.681), (.130, 1.705),
           (.155, 1.705), (.181, 1.682), (.181, 1.647),
           (.139, 1.599)], 'X', .130, .166, .003)
    for z in (1.591, 1.653):
        bolt(b, 'Cheek screw', (-.186, .141, z), (-1, 0, 0), .0045)

    # One bent crash hoop with mitred changes of direction. Its two high
    # ends terminate at the mounting lugs. Flatten the profile at the toe.
    def bend(name, mat, path, radius):
        sections = []
        path = [Vector(p) for p in path]
        dirs = [(q-p).normalized() for p, q in zip(path, path[1:])]
        for j, p in enumerate(path):
            a, c = dirs[max(0, j-1)], dirs[min(j, len(dirs)-1)]
            t = (a+c).normalized()
            u = Vector((0, 1, 0))
            v = t.cross(u).normalized() / t.dot(a)
            sections.append([tuple(p + radius*(cos(i*pi/8)*u + sin(i*pi/8)*v))
                             for i in range(16)])
        loft(b, name, mat, sections, .0008)

    bend('Impact bow', 'steel',
         [(-.155, .233, 1.664), (-.155, .233, 1.651),
          (-.149, .233, 1.634), (-.044, .233, 1.452),
          (-.033, .233, 1.442), (-.020, .233, 1.439),
          (.020, .233, 1.439), (.033, .233, 1.442),
          (.044, .233, 1.452), (.149, .233, 1.634),
          (.155, .233, 1.651), (.155, .233, 1.664)], .0095)
    rod(b, 'Top tie', 'steel', (-.155, .233, 1.664),
        (.155, .233, 1.664), .008, .001)
    for s in (-1, 1):
        x = s*.155
        rod(b, 'Bow standoff', 'steel', (x, .110, 1.664),
            (x, .230, 1.664), .011, .001)
        rod(b, 'Shock plug', 'graphite', (x, .217, 1.664),
            (x, .242, 1.664), .016, .0015, seg=8)
        bolt(b, 'Shock pin', (x, .242, 1.664), aft, .005)
    rod(b, 'Heel strut', 'steel', (0, .147, 1.446),
        (0, .232, 1.439), .013, .001, r2=.009)
    plate(b, 'Lower grip', 'rubber',
          [(-.032, 1.451), (.032, 1.451), (.021, 1.426),
           (-.022, 1.426)], 'Y', .212, .243, .003)
    bolt(b, 'Toe pin', (0, .243, 1.439), aft, .0045)

    # The nitrogen bottle and its straps share a 9 degree inclined axis.
    # The bottle's foot and neck follow a turned pressure-vessel profile.
    dx, dz = .156, sqrt(1-.156**2)
    def tank(h, w=0., y=0.):
        return (.036 + dx*h + dz*w, .169+y, 1.477+dz*h-dx*w)

    def lathe(label, mat, profile, bevel=.0007):
        loft(b, label, mat,
             [[tank(h, r*cos(i*pi/20), r*sin(i*pi/20)) for i in range(40)]
              for h, r in profile], bevel)

    lathe('Nitrogen vessel', 'blue',
          [(0, .021), (.004, .031), (.012, .040), (.021, .045),
           (.032, .0475), (.206, .0475), (.216, .0465),
           (.226, .043), (.234, .037), (.241, .028), (.245, .018)])
    for h in (.052, .166):
        rod(b, 'Strap bridge', 'graphite', tank(h, 0, -.062),
            tank(h, 0, -.039), .021, .001, seg=8)
        tube(b, 'Damping liner', 'rubber', tank(h-.013), tank(h+.013),
             .0495, .047, .0006)
        tube(b, 'Retention strap', 'steel', tank(h-.009), tank(h+.009),
             .051, .0485, .0006)
    # Flat service panel tangent to the bottle. Both the stencil and
    # the release keeper remain inside the plane of the impact bow.
    def pad(name, mat, h, w, y, width, depth, height):
        outline = [(-width/2+.005, -height/2), (width/2, -height/2),
                   (width/2, height/2-.005), (width/2-.005, height/2),
                   (-width/2, height/2), (-width/2, -height/2+.005)]
        pts = [(tank(h+u, w+v)[0], tank(h+u, w+v)[2]) for v, u in outline]
        plate(b, name, mat, pts, 'Y', y-depth, y, .001)
    pad('Bottle data plate', 'navy', .120, 0, .218, .067, .016, .036)
    mark(b, 'Fill pressure', '200 BAR', tank(.120, 0, .0494), aft,
         .011, 'ceramic', (dx, 0, dz))
    pad('Overcentre clasp', 'graphite', .166, 0, .221, .040, .011, .029)
    pad('Release tab', 'lime', .166, 0, .223, .030, .005, .016)
    rod(b, 'Valve boss', 'steel', tank(.243), tank(.255), .018,
        .001, seg=8)
    rod(b, 'Regulator', 'graphite', tank(.254), tank(.274),
        .014, .001, seg=8)
    rod(b, 'Valve handle', 'lime', tank(.275, -.021),
        tank(.275, .021), .006, .001, seg=8)
    hose(b, 'Gas return', 'rubber',
         [tank(.263, -.011), tank(.263, -.040), (.006, .169, 1.733),
          (-.016, .155, 1.704), (-.016, .119, 1.665),
          (-.016, .107, 1.663)], .0055)

    # Open-web take-up reel. The forward flange keeps the conductor out
    # of the harness bay. Wound layers show through the rear spider.
    def reel(y):
        return (-.076, y, 1.596)
    rod(b, 'Winch motor', 'navy', reel(.110), reel(.148),
        .058, .002, seg=12)
    rod(b, 'Inner rim', 'steel', reel(.145), reel(.152), .073, .0015)
    rod(b, 'Reel barrel', 'rubber', reel(.149), reel(.207), .035, .001)
    for i in range(6):
        start = .153+.008*i
        tube(b, 'Wound tether', 'red', reel(start), reel(start+.0077),
             .059, .050 if i == 5 else .034, .0025)
    for radius in (.042, .050):
        tube(b, 'Tether layer', 'red', reel(.193), reel(.2007),
             radius, radius-.008, .0025)
    tube(b, 'Spool flange', 'blue', reel(.201), reel(.214),
         .073, .061, .0015)
    tube(b, 'Rim wear edge', 'steel', reel(.205), reel(.210),
         .074, .072, .0006)
    rod(b, 'Drive boss', 'steel', reel(.199), reel(.216),
        .026, .001, r2=.020, seg=12)
    for i in range(5):
        a = (2*i+.4)*pi/5
        web = [(-.076+r*cos(a)-w*sin(a), 1.596+r*sin(a)+w*cos(a))
               for r, w in [(.015, -.009), (.055, -.001), (.064, -.004),
                            (.064, .014), (.043, .011), (.015, .008)]]
        plate(b, 'Clutch spider', 'blue', web, 'Y', .202, .212, .0014)
    tube(b, 'Clutch collar', 'graphite', reel(.212), reel(.220),
         .016, .009, .001, seg=12)
    bolt(b, 'Clutch screw', reel(.216), aft, .007)
    hose(b, 'Tether brake', 'red',
         [(-.119, .168, 1.561), (-.136, .168, 1.533),
          (-.110, .173, 1.484), (-.069, .158, 1.460),
          (-.045, .135, 1.468)], .0045)

    # Folding signal fin on the robot's left. The pitched tip and the
    # pale leading edge stay legible in both front and rear silhouettes.
    rod(b, 'Fin axle', 'steel', (.143, .108, 1.698),
        (.143, .198, 1.698), .018, .001)
    tube(b, 'Fin bushing', 'graphite', (.143, .178, 1.698),
         (.143, .195, 1.698), .023, .017, .001)
    bolt(b, 'Fin lock', (.143, .198, 1.698), aft, .006)
    plate(b, 'Aerial boot', 'rubber',
          [(.125, 1.688), (.159, 1.687), (.167, 1.735),
           (.159, 1.749), (.136, 1.749), (.127, 1.727)],
          'Y', .128, .171, .002)
    plate(b, 'Aerial blade', 'navy',
          [(.134, 1.731), (.161, 1.731), (.178, 1.815),
           (.184, 1.910), (.163, 1.893), (.144, 1.797)],
          'Y', .141, .155, .0017)
    plate(b, 'Blade spine', 'alloy',
          [(.135, 1.748), (.141, 1.748), (.169, 1.889),
           (.162, 1.883)], 'Y', .140, .156, .0009)
    plate(b, 'Signal tip', 'lime',
          [(.160, 1.877), (.183, 1.888), (.184, 1.910),
           (.163, 1.893)], 'Y', .139, .157, .001)
    plate(b, 'Status lamp', 'cyan',
          [(.166, 1.885), (.179, 1.892), (.179, 1.896),
           (.166, 1.889)], 'Y', .138, .158, .0006)
    hose(b, 'Aerial feed', 'red',
         [(.151, .131, 1.700), (.175, .127, 1.701),
          (.177, .126, 1.659), (.168, .130, 1.620),
          (.145, .141, 1.599), (.119, .128, 1.587),
          (.119, .109, 1.587)], .0036)
