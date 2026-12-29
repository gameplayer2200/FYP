"""YF 04 patella. Add in fitted coordinates with the original latch and axle intact."""


def build():
    from math import sqrt

    # Height from hinge, inboard/outboard stops, shoe centre, latch opening.
    # The two middle columns follow the yellow lever's diagonal travel.
    sections = [
        (-46, -39, 23, -8, 11, 17),
        (-38, -46, 34, -10, 12, 25),
        (-32, -50, 40, -11, 13, 29),
        (-26, -54, 44, -12, 14, 32),
        (-21, -56, 47, -13, 13, 33),
        (-15, -58, 48, -14, 8, 37),
        ( -9, -59, 49, -15, 7, 40),
        (  7, -60, 49, -16, 7, 42),
        ( 16, -60, 49, -17, 10, 42),
        ( 23, -59, 48, -17, 15, 40),
        ( 26, -58, 47, -17, 20, 36),
        ( 33, -56, 45, -17, 17, 34),
        ( 40, -52, 38, -16, 13, 27),
        ( 47, -46, 29, -14, 10, 21),
        ( 52, -42, 22, -12, 7, 15),
    ]
    for s in (-1, 1):
        b = side('shin', s)

        def pt(x, d, z):
            return (s * (153 + x) * .001, (-43 - d) * .001, (577 + z) * .001)

        def arc(x, r, z):
            return pt(x, sqrt(r*r - z*z), z)

        # One continuous pressing with a through-window. The sides return
        # behind the raised contact land without crossing the bearing axis.
        verts, faces, boundary = [], [], {}
        for z, left, right, shoe, a, c in sections:
            stops = (left, left+4, left+12, shoe-14, shoe+14, a, c, right-2, right)
            crown = max(0, (z-33)/19, (-z-32)/14)
            outer = (72, 75.5, 79, 84-5*crown, 84-5*crown, 81-4*crown, 77, 75, 72)
            inner = (69.1, 68.9, 70, 74-3*crown, 74-3*crown, 72-2*crown, 69, 68.9, 69.1)
            for u,r1,r2 in zip(stops,outer,inner):
                verts.extend((arc(u,r1,z), arc(u,r2,z)))
        for j in range(len(sections)-1):
            for i in range(8):
                if i == 5 and -21 <= sections[j][0] < 26:
                    continue
                k = 2*(9*j+i)
                face = (k,k+2,k+20,k+18)
                faces.extend((face, tuple(n+1 for n in reversed(face))))
                for start,end in zip(face, face[1:]+face[:1]):
                    key = (min(start,end), max(start,end))
                    if key in boundary:
                        del boundary[key]
                    else:
                        boundary[key] = (start,end)
        for start,end in boundary.values():
            faces.append((end,start,start+1,end+1))
        mesh(b, 'Patellar shield', 'blue', verts, faces, .00132)

        # The mount follows the two skewed channels on the original carriage.
        # Its face engages the rear of the shield, leaving the release free.
        for name, rail in (
            ('Upper shock seat', [(-32,8.4,60.8), (-14,9,61.4), (6,12.7,61.4)]),
            ('Lower shock seat', [(-31,-19.3,59), (-11,-18,59), (6,-13.9,60)])):
            rings = []
            for x,z,rear in rail:
                rings.append([pt(x,rear,z-4), pt(x,rear,z+4),
                              pt(x,rear+2,z+5), arc(x,75.5,z+5),
                              arc(x,75.5,z-5), pt(x,rear+2,z-5)])
            loft(b, name, 'rubber', rings, .00068)

        # Single replaceable wear land, with an exposed compressed gasket.
        def land(name, material, rear, front, width, roll):
            rows = []
            for z,_,_,x,_,_ in sections[2:12]:
                w = width - (3.2 if z in (-32,33) else 0)
                rows.append([arc(x+u,r,z) for u,r in (
                    (-w,rear), (-w,front-roll), (-w+roll,front),
                    (w-roll,front), (w,front-roll), (w,rear))])
            loft(b, name, material, rows, .00042)
        land('Shoe gasket', 'rubber', 83.4,85.5,13,.75)
        land('Titanium wear face', 'alloy', 85,88.3,10.8,1.5)

        # Low heads are seated at the ends of the wear band on the actual
        # chord of each flat, so the central contact patch stays unobstructed.
        for j in (3,10):
            z0,_,_,x0,_,_ = sections[j]
            z1,_,_,x1,_,_ = sections[j+1]
            d0,d1 = (sqrt(88.3**2-z*z) for z in (z0,z1))
            norm = sqrt((z1-z0)**2+(d1-d0)**2)
            dy,dz = (z0-z1)/norm,(d0-d1)/norm
            origin = pt((x0+x1)/2, (d0+d1)/2+.43*dy, (z0+z1)/2-.43*dz)
            bolt(b, 'Wear retainer', origin, (0,dy,dz), .0021)

