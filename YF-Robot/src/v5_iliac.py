"""YF 05 / fixed rear hip saddles. Millimetres in final fitted space."""


def build():
    # Station X, rear Y, crest Z, armour depth, inner heel Z, rear heel Z.
    # The first two stations land on the outside of the stationary ball cup.
    # Raise the inner heel before the pitch slot starts. The rib can then
    # deepen toward the rear without encroaching on the rotating journal.
    stations = (
        (55,  51, 1149, 13, 1108, 1104),
        (63,  62, 1151, 16, 1099, 1094),
        (76,  72, 1147, 20, 1095, 1090),
        (85,  74, 1144, 20, 1096, 1091),
        (93,  74, 1141, 19, 1104, 1095),
        (99,  73, 1139, 18, 1116, 1099),
        (110, 71, 1137, 17, 1116, 1101),
        (129, 65, 1134, 16, 1116, 1105),
        (149, 57, 1133, 14, 1116, 1110),
        (162, 51, 1132, 13, 1116, 1113),
        (169, 48, 1130, 12, 1116, 1115),
    )
    for sign in (-1, 1):
        def p(x, y, z):
            return sign * x * .001, y * .001, z * .001

        shoe, mantle = [], []
        for x, rear, top, depth, seat, low in stations:
            # The heel bears on the back of the cast hip. Its shallow front
            # tongue catches the undersurface of the original outrigger.
            shoe.append([p(x, y, z) for y, z in (
                (30, seat), (30, top-9), (33, top-6),
                (rear-9, top-6), (rear-4, top-10),
                (rear-4, low+3), (rear-7, low), (rear-12, low),
                (35, seat-1))])
            # Folded outer lip follows the rear arc and exposes the dark
            # lower forging. The inside edge nests against the waist ring.
            mantle.append([p(x, y, z) for y, z in (
                (30, top-7), (30, top-3), (33, top),
                (rear-9, top-1), (rear, top-7),
                (rear, top-depth+2), (rear-3, top-depth),
                (rear-9, top-depth+1), (35, top-9))])

        loft('hips', 'Iliac heel', 'graphite', shoe, .0011)
        loft('hips', 'Rear hip saddle', 'blue', mantle, .00135)
        # Inboard cross pin on the exposed vertical face, clear of both hoses.
        rod('hips', 'Saddle lock pin', 'steel',
            p(85, 66, 1106), p(85, 71.7, 1106), .0052, .00065, seg=8)
