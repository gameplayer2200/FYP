"""04 • Split guards on the fixed hip bridge. Final, post-fit coordinates."""


def build():
    # All sections below use millimetres in the finished frame. The two feet
    # straddle the existing bridge fastener at (±86, 4, 1127.8). Nothing here
    # follows the moving waist, and the annular dust seal remains accessible.
    b = 'hips'
    for side_sign in (-1, 1):
        def p(x, y, z):
            return (side_sign*x*.001, y*.001, z*.001)

        def profile(z, inside, outside, front, rear, cut):
            return [p(x, y, z) for x, y in (
                (inside + cut, front), (outside - cut, front),
                (outside, front + cut), (outside, rear - cut),
                (outside - cut, rear), (inside + cut, rear),
                (inside, rear - cut), (inside, front + cut))]

        def piece(label, finish, stations, bevel):
            loft(b, label, finish, [profile(*row) for row in stations], bevel*.001)

        # Both pedestals penetrate the stationary outrigger by 6–8 mm.
        # The open channel between them runs across the bridge, clear of the
        # outboard bearing and its rotating sleeve.
        for fore in (True, False):
            f, r = (-37, -5) if fore else (13, 32)
            name = 'Forward' if fore else 'Aft'
            piece(name + ' hip abutment', 'navy', [
                (1121, 70,  99, f, r, 5),
                (1128, 70, 102, f, r, 5),
                (1135, 74, 105, f, r, 6),
                (1141, 79, 108, -30 if fore else 11, -3 if fore else 28, 5)
            ], 1.25)

            # The counterbore is tied into the flat part of each land. The
            # retaining screw seats in the recess, below the outer rim.
            d = -1 if fore else 1
            face = f if fore else r
            tube(b, name + ' cup washer', 'steel',
                 p(86, face - .9*d, 1130), p(86, face + 1.7*d, 1130),
                 .0059, .00385, .00035, seg=32)
            bolt(b, name + ' abutment lock', p(86, face, 1130),
                 (0, d, 0), .00365)

        # A single removable jaw bridges the two feet. Narrowing the crown
        # fore and aft clears the swept lower corners of the waist casting.
        piece('Hip bridge isolator', 'rubber', [
            (1139.5, 78, 108, -30, 28, 7),
            (1141.5, 77, 109, -31, 29, 7),
            (1145,   79, 109, -29, 28, 7)
        ], .7)
        piece('Rising pelvic guard', 'blue', [
            (1144,  78, 110, -31, 30, 7),
            (1148,  79, 112, -32, 30, 7),
            (1153,  82, 112, -28, 27, 7),
            (1159,  87, 109, -20, 20, 5),
            (1162,  90, 105, -15, 16, 4)
        ], 1.15)

        # Shallow wear insert leaves a painted outside edge on the jaw.
        piece('Pelvic guard contact land', 'steel', [
            (1159, 88.5, 101, -15, 16, 3),
            (1163, 89.5, 101, -14, 15, 3),
            (1165, 92,   100, -11, 12, 2)
        ], .65)
