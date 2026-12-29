"""YF 04 / post-fit knee forks. Dimensions in millimetres at assembly scale."""


def build():
    import math

    # One shoe on each existing bearing land. The sign j selects a cheek
    # within a leg, s mirrors the complete fork about the robot centreline.
    for s in (-1, 1):
        b = side('thigh', s)
        for j in (-1, 1):
            def p(u, y, z):
                return (s * (153 + j*u) * .001, y*.001, z*.001)

            def cheek(name, finish, u0, u1, outline, radius):
                lo, hi = sorted((p(u0,0,0)[0], p(u1,0,0)[0]))
                plate(b, name, finish, [(y*.001,z*.001) for y,z in outline],
                      'X', lo, hi, radius*.001)

            # Curved bearing-seat liner. Its inner surface rests 2.4 mm into
            # the existing OD 104 bush. Keep the entire saddle inside each land.
            shoe = []
            for k in range(12):
                a = math.radians(76 + 41*k/11)
                shoe.append([p(u, -43 + r*math.cos(a), 577 + r*math.sin(a))
                             for u,r in [(24.7,49.6),(42.9,49.6),(42.9,58.1),
                                         (40.6,60.6),(27.1,60.6),(24.7,58.1)]])
            loft(b, 'Split bearing saddle', 'steel', shoe, .00072)

            # The neck remains on the bearing until it clears the rotating
            # knee lip. Only above z643 does the shoulder flare to the cheek.
            def section(row):
                z, a, c, f, r, k = row
                return [p(x,y,z) for x,y in (
                    (a+k,f),(c-k,f),(c,f+k),(c,r-k),
                    (c-k,r),(a+k,r),(a,r-k),(a,f+k))]
            neck = [(632,26,42,-63,-34,3), (642.5,25,43,-67,-31,3.5),
                    (650,25,54,-69,-30,4), (661,27,59,-71,-29,5),
                    (671,31,57,-72,-31,5), (684,32,51,-69,-39,4)]
            loft(b, 'Flared journal neck', 'graphite', [section(v) for v in neck], .0013)

            # Through-milled side member. Form its long window with matched
            # edge loops so both rim and bore carry continuous metal bevels.
            outer = [(-66,643),(-44,643),(-32,648),(-23,658),(-23,671),
                     (-36,688),(-39,706),(-57,723),(-60,739),(-70,745),
                     (-78,737),(-78,714),(-77,681),(-75,653)]
            inner = [(-60,659),(-51,659),(-44,662),(-40,665),(-40,670),
                     (-50,685),(-51,701),(-59,710),(-62,713),(-65,711),
                     (-66,704),(-66,697),(-65,677),(-64,665)]
            count = len(outer)
            vs = [p(u,y,z) for u,loop in ((45,outer),(69,outer),(69,inner),(45,inner))
                  for y,z in loop]
            fs = [(a*count+i, a*count+(i+1)%count,
                   (a+1)%4*count+(i+1)%count, (a+1)%4*count+i)
                  for a in range(4) for i in range(count)]
            mesh(b, 'Slotted support cheek', 'navy', vs, fs, .00142)

            # A narrow heel is keyed into the resized upright above the
            # hydraulic pin. Keep the port for that pin accessible from outside.
            cheek('Upper fork tenon','graphite',34,55,[
                (-72,709),(-62,709),(-56,714),(-55,722),
                (-62,736),(-70,737),(-75,728)],1.1)
            # Stepped sliding wear rail follows the rake of the front edge.
            # A folded return across the shoe shares load with the front guard.
            rail = [(657,60,70,-75.8,-65.8,2),
                    (668,57,75,-78.6,-66.2,2.7),
                    (700,57,75,-79,-67.5,2.6),
                    (716,57,73,-79,-67.2,2.5),
                    (728,60,71,-77,-64.5,2)]
            loft(b, 'Fork rub rail', 'blue', [section(v) for v in rail], .00092)

            # The exposed socket on each cheek is a serviceable pivot. The
            # retaining screw above is smaller and seats directly on the rail.
            d = (s*j,0,0)
            rod(b, 'Seat boss', 'graphite', p(67,-42,654), p(70.6,-42,654),
                .0074, .0006, seg=16)
            bolt(b, 'Journal keeper', p(70.6,-42,654), d, .00415)
            bolt(b, 'Rail lock', p(75,-72.6,691), d, .0031)

