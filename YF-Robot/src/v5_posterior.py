"""05 / posterior femoral forks. Finished, post-fit dimensions in mm."""


def build():
    # Each arm nests into one side of the hydraulic pedestal. Widths are
    # distances from the centre of a single femoral journal, not world X.
    # z, inside, outside, inboard bed, outboard bed, aft land
    arms = [
        (932,  39, 47, 29, 30, 38),
        (940,  39, 49, 32, 32, 46),
        (946,  35, 50, 40, 35, 53),
        (952,  19, 51, 39, 34, 57),
        (963,  13, 50, 38, 40, 60),
        (970,  11, 47, 37, 45, 60),
        (975,  10, 37, 36, 46, 60),
        (979,  10, 33, 34, 42, 59),
        (986,  10, 33, 32, 36, 58),
        (994,  10, 33, 30, 32, 57),
        (1000, 10, 33, 31, 31, 57),
        (1004, 11, 33, 36.2, 36.2, 57.5),
        (1009, 12, 32, 41.5, 41.5, 58),
        (1014, 13, 31, 45.8, 45.8, 58),
        (1019, 15, 29, 49.1, 49.1, 56.5),
    ]

    for s in (-1, 1):
        b = side('thigh', s)
        for cheek in (-1, 1):
            def p(u, y, z):
                return (s*(139+cheek*u)*.001, y*.001, z*.001)

            # The heel begins outside both hose boots and bites into the
            # trunnion at z940. Above the change in bearing diameter the two
            # sections hook forward around the lower rear of the journal.
            def forging(z, i, o, f, g, r):
                w = o-i
                k = min(.19*w, .24*(r-max(f, g)), 5)
                return [p(u, y, z) for u, y in (
                    (i+k, f+(g-f)*k/w), (o-k, g-(g-f)*k/w),
                    (o, g+k), (o, r-k), (o-k, r),
                    (i+k, r), (i, r-k), (i, f+k))]

            loft(b, 'Trailing journal arm', 'graphite',
                 [forging(*row) for row in arms], .00105)

            # A removable folded shoe follows the swept back of each arm.
            # Leave a graphite witness around the foot and the bearing cut.
            # z, inner edge, outer edge, land depth, crown depth
            shoe = [
                (946,  38, 46, 53, 55.4),
                (952,  28, 45, 57, 60.2),
                (963,  22, 44, 60, 64),
                (970,  18, 42, 60, 64),
                (975,  16, 32, 60, 64),
                (979,  15, 29, 59, 63),
                (986,  15, 28, 58, 62),
                (994,  15, 28, 57, 60.6),
                (1000, 16, 27, 57, 60),
                (1004, 18, 26, 57.5, 59.7),
            ]

            def strip(z, a, c, bed, crown):
                return [p(u, y, z) for u, y in (
                    (a+1, bed-1.8), (c-1, bed-1.8),
                    (c, bed-.5), (c, crown-1.6),
                    (c-2, crown), (a+1.4, crown),
                    (a, crown-1.4), (a, bed-.6))]

            loft(b, 'Posterior fork shoe', 'navy',
                 [strip(*row) for row in shoe], .00072)
