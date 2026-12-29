"""Tapered, split gimbal stays for the 03 chassis. Install as trim before resize."""


def build():
    from math import hypot

    b = 'neck'
    # Pre-fit millimetres. The outside face leans in by 9 mm over 22 mm.
    # Keep the two planes parallel through the window to give a true milled edge.
    slope = 9 / 22
    length = hypot(1, slope)
    outer = [(-14, 1731), (-19, 1735), (-26, 1753), (-34, 1767), (-34, 1776),
             (-23, 1776), (-14, 1769), (17, 1741), (19, 1735), (14, 1731)]
    opening = [(-8, 1739), (-10, 1742), (-15, 1753), (-21, 1763), (-20, 1765),
               (-18, 1765), (-12, 1759), (6, 1743), (7, 1741), (5, 1739)]
    n = len(outer)
    faces = []
    for j in range(4):
        a, c = j*n, (j+1) % 4*n
        for i in range(n):
            k = (i+1) % n
            faces.append((a+i, a+k, c+k, c+i))

    for s in (-1, 1):
        def pt(x, y, z):
            return (s*x*.001, y*.001, z*.001)

        def web(y, z, inset=0):
            return pt(75 - slope*(z-1731) - inset, y, z)

        # Feet key into the steel flange outside the four existing deck locks.
        # The inner return clears the socket heads at |X| <= 58.7 mm.
        def foot(z, inner, tip, f, r):
            return [pt(x, y, z) for x, y in (
                (inner, f+2), (inner+2, f), (tip-3, f), (tip, f+3),
                (tip, r-3), (tip-3, r), (inner+2, r), (inner, r-2))]

        loft(b, 'Neck stay shoe', 'steel', [
            foot(1722, 60.4, 69, -13, 14),
            foot(1726, 60.4, 74, -17, 18),
            foot(1730, 60.4, 74, -17, 18),
            foot(1734, 61.5, 72, -15, 15)], .00075)

        # The upper nose seats on the back of the existing front clevis.
        # Keep the front open for the red conduit, and the rear open for service.
        vertices = [web(y, z, inset) for path, inset in (
            (outer, 12), (outer, 0), (opening, 0), (opening, 12)) for y, z in path]
        mesh(b, 'Bored gimbal stay', 'navy', vertices, faces, .00095)
        bolt(b, 'Stay retaining pin', web(-27.5, 1770),
             (s/length, 0, slope/length), .00365)
