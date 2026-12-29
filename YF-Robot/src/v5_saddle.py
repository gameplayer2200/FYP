"""YF / hip-to-femur saddle. Final fitted coordinates in millimetres."""


def build():
    import math

    # Measure the bore to its flats, including the valleys between samples.
    # The liner closes on both existing pitch bushes. Nothing reaches the shaft.
    flat = math.cos(math.radians(2.5))

    def arc(radius, first=-30, last=30):
        return [(radius * math.sin(math.radians(a)) / flat,
                 1048 - radius * math.cos(math.radians(a)) / flat)
                for a in range(first, last + 1, 5)]

    for s in (-1, 1):
        b = side('thigh', s)

        def profile(x, yz):
            return [(s * x * .001, y * .001, z * .001) for y, z in yz]

        # Forged lower half bearing. Chamfer the two axial lips into the saddle.
        seat = []
        for a in range(-30, 36, 5):
            t = math.radians(a)
            seat.append([(s*x*.001, r*math.sin(t)*.001/flat,
                          1.048 - r*math.cos(t)*.001/flat)
                         for x,r in ((107.4,53.6), (170.6,53.6),
                                     (172,55.3), (172,59.4),
                                     (169,61.6), (109,61.6),
                                     (106,59.4), (106,55.3))])
        loft(b, 'Lower pitch liner', 'steel', seat, .00072)

        # The arch shares the liner's centre. Below the bearing its shoulders
        # broaden into the existing crown, spanning the gap between the two lugs.
        # Each axial station rolls the front and rear corners in a little.
        def casting(x, inset):
            edge = [(32.6,993,.20), (37,985,.62), (43.8,977,.90),
                    (47,970,1), (48.8,961,1), (48,952,1),
                    (45,945,.95), (39,939,.90), (31,935,.75),
                    (-48,935,.75), (-56,938,.90), (-62,945,1),
                    (-65,952,1), (-63.6,960,1), (-59,970,1),
                    (-53.8,977,.92), (-46,985,.72), (-38,991,.40),
                    (-33.8,994,.18)]
            return profile(x, arc(59.2) +
                           [(y-math.copysign(inset*w, y), z) for y,z,w in edge])

        loft(b, 'Femoral load saddle', 'graphite',
             [casting(x,d) for x,d in ((108,6.5),(112,2.1),(119,0),
                                       (159,0),(166,2.1),(170,6.5))], .00165)

        # Flush side doublers key into the original head lugs. Their heel
        # stops above the crossbeam so the lower graphite shoulder stays exposed.
        def cheek(x, inset):
            rim = [(32.4,992), (36.7,984), (42.7,977), (46.3,969),
                   (47.2,961), (45.1,955), (39.2,949), (30.8,946),
                   (-43,946), (-53,949), (-62.5,955), (-61.2,962),
                   (-56.9,970), (-50.2,978), (-42.8,985), (-34,992)]
            return profile(x, arc(58.5) +
                           [(y-math.copysign(inset, y), z) for y,z in rim])

        for x, direction in ((106.65,1),(171.35,-1)):
            loft(b, 'Pitch fork doubler', 'steel',
                 [cheek(x+direction*u, trim) for u, trim in
                  ((0,2.1), (1.9,0), (6.8,0), (8.1,1.5))], .00086)
