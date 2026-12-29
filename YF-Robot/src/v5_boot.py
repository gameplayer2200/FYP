"""05 • Moulded inner boot in final waist coordinates, after the 04 fit."""


def build():
    import math

    # Millimetres. Each contour uses the centre height, half-width, forward
    # and aft reaches and flank rise. The lower edge dips in front of the
    # stem and turns up over the fixed guards. At full pitch, the material
    # directly over the hip wiper sits higher than its 1147 mm upper edge.
    rows = [
        (1168.6,  88, 45,   45,   19.1),
        (1172,    92, 54,   54,   17.8),
        (1175.5,  96, 60,   62,   16.6),
        (1178,    93, 56.5, 58.5, 15.7),
        (1183,   105, 62,   67,   12.7),
        (1186.6, 111, 64,   71.5, 12.3),
        (1189.3, 107, 59,   67,   11),
        (1194,   118, 65,   74,    8.9),
        (1197.4, 121, 66,   75,    7.7),
        (1199.5, 120, 62,   74,    6.45),
        (1203,   125, 57.7, 72,    4.95),
        (1207,   125, 55,   70,    3),
        # Turn under both side plates, then close on the stem. The front
        # truncation keeps the ram eye and visible piston ahead of the boot.
        (1208,   106, 40,   57,    1),
        (1206,    45, 32,   35,    0),
        (1176,    38, 33,   34,    0),
        (1169,    38, 34.5, 34.5,  0),
        (1168,    53, 40,   42,    4)
    ]

    def shell(name, finish, profile, bevel):
        # Slightly squared contours broaden the shoulders without flattening
        # the highlight on the flexible ribs. Close the inside wall as well.
        n = 64
        points = []
        faces = []
        for j, (z, w, front, back, lift) in enumerate(profile):
            for i in range(n):
                a = math.tau*i/n
                c, s = math.cos(a), math.sin(a)
                u = c*(1 + .10*s*s)
                v = s*(1 + .10*c*c)
                depth = front if v < 0 else back
                points.append((.001*w*u, .001*depth*v, .001*(z + lift*u**4)))
                k = (i+1) % n
                m = (j+1) % len(profile)
                faces.append((j*n+i, j*n+k, m*n+k, m*n+i))
        mesh('waist', name, finish, points, faces, .001*bevel)

    shell('Floating waist seal', 'rubber', rows, .48)

    # The clamp follows the first folded bead on both shoulders. Its inner
    # return beds into the rubber and the outer roll stays close to the skin.
    def seat(j, u, allowance):
        z, a, f, r, h = [x + (y-x)*u for x, y in zip(rows[j], rows[j+1])]
        return z, a+allowance, f+allowance, r+allowance, h

    shell('Boot crimp', 'graphite', [
        seat(1, .42,  .75),
        seat(1, .90, 1.45),
        seat(2, .16, 1.40),
        seat(2, .53,  .80),
        seat(2, .53, -.95),
        seat(2, .00, -.95),
        seat(1, .42, -.95)
    ], .25)
