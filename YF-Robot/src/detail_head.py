"""Removable optical cartridge, expressed in the unscaled head's millimetres."""
module = 'trim'


def build():
    b = 'head'

    def p(*v):
        return tuple(c * .001 for c in v)

    def blank(name, mat, section, axis, a, c, radius):
        plate(b, name, mat, [p(*q) for q in section], axis,
              min(a, c) * .001, max(a, c) * .001, radius * .001)

    def slide(y, x, scale, rise):
        # Limited to the rear rail's top elevation, with a positive reveal
        # at the joint between the removable shade and the main casting.
        section = [(-11, 0), (11, 0), (11, 4.4), (13, 6.3), (13, 10.3),
                   (5, 10.3), (5, 7.75), (8.2, 7.75), (8.2, 3.65),
                   (-8.2, 3.65), (-8.2, 7.75), (-5, 7.75), (-5, 10.3),
                   (-13, 10.3), (-13, 6.3), (-11, 4.4)]
        return [p(x + a * scale, y, 1985.5 + h * rise) for a, h in section]

    for s in (-1, 1):
        x = s * 58
        loft(b, 'Forward dovetail', 'graphite',
             [slide(y, x, taper, rise) for y, taper, rise in
              [(-153, .82, .56), (-144, 1, 1), (-79, 1, 1)]], .00043)
        # The channel remains open from above, with its two running edges
        # proud of the screw heads and a stop at the tapered nose.
        blank('Carriage end stop', 'steel',
              [(x - 5, -150), (x + 5, -150), (x + 6.6, -147),
               (x + 6.6, -143), (x - 6.6, -143), (x - 6.6, -147)],
              'Z', 1986.6, 1993.2, .45)
        bolt(b, 'Dovetail retainer', p(x, -108, 1989.15), (0, 0, 1), .0031)

    # A membrane under the rim is visible in the open shadow gap and
    # through the finger notch on the leading edge of the cover.
    outer = [(-41, -154), (-31, -165), (5, -165), (26, -149),
             (26, -100), (11, -85), (-30, -85), (-41, -96)]
    inner = [(-37.5, -152.5), (-29.5, -161.5), (3.5, -161.5),
             (22.5, -147.5), (22.5, -101.5), (9.5, -88.5),
             (-28.5, -88.5), (-37.5, -97.5)]
    blank('Cassette membrane', 'rubber', outer, 'Z', 1985.2, 1987.6, .48)
    # Closed annulus with a true opening. The inner wall is deliberately
    # deeper than the panel to catch a highlight at grazing incidence.
    rings = [(outer, 1987), (outer, 1991.6), (inner, 1991.6), (inner, 1987)]
    verts = [p(x, y, z) for outline, z in rings for x, y in outline]
    faces = [(8 * i + j, 8 * i + (j + 1) % 8,
              8 * ((i + 1) % 4) + (j + 1) % 8, 8 * ((i + 1) % 4) + j)
             for i in range(4) for j in range(8)]
    mesh(b, 'Cassette land', 'steel', verts, faces, .00048)
    door = [(-35.5, -151.5), (-28.5, -159.5), (-23, -159.5),
            (-18, -152.5), (-5, -152.5), (0, -159.5), (2.5, -159.5),
            (20.5, -146.5), (20.5, -102.5), (8.5, -90.5),
            (-27.5, -90.5), (-35.5, -98.5)]
    blank('Focus service door', 'navy', door, 'Z', 1987.2, 1990.8, .75)
    for x in (-24.5, 6):
        rod(b, 'Captive seat', 'graphite', p(x, -104, 1990.2),
            p(x, -104, 1991.9), .0059, .00045)
        blank('Quarter turn key', 'alloy',
              [(x - 4.7, -104.6), (x - 3.5, -105.7), (x + 4.7, -105.7),
               (x + 4.7, -103.4), (x + 3.5, -102.3), (x - 4.7, -102.3)],
              'Z', 1991.4, 1993.6, .51)

    # Bent hold-downs continue over the two different edges of the shade.
    # Each strap actually turns the corner from the top skin to the cheek.
    for s in (-1, 1):
        knee = 116.8 if s < 0 else 110.5
        wrap = [(80, 1985.4), (knee, 1985.4), (118.6, 1977),
                (118.6, 1954), (123.2, 1954), (123.2, 1979),
                (knee + 1, 1990.5), (80, 1990.5)]
        blank('Hood tie', 'steel', [(s * x, z) for x, z in wrap],
              'Y', -98, -82, .95)
        bolt(b, 'Shade fixing', p(s * 88, -90, 1990.5), (0, 0, 1), .0035)

    # Left wall, beside the removable filter block. A service lever runs
    # between two shoulders. Both original side-port screws stay exposed.
    receiver = [(-101, 1903), (-92, 1894), (-79, 1894), (-74, 1900),
                (-74, 1954), (-80, 1960), (-101, 1960)]
    blank('Filter slide bed', 'rubber', receiver, 'X', 118.6, 120.6, .65)
    blank('Latch shoe', 'blue',
          [(-100, 1905), (-94, 1899), (-94, 1942), (-82, 1942),
           (-82, 1898), (-76, 1902), (-76, 1953), (-80, 1956),
           (-100, 1956)], 'X', 120.1, 122.8, .72)
    blank('Over centre lever', 'steel',
          [(-92.5, 1901), (-84, 1901), (-83.5, 1946), (-87, 1950),
           (-91, 1950), (-92.5, 1946)], 'X', 121.7, 124.1, .66)
    bolt(b, 'Filter hinge', p(124, -88, 1945.5), (1, 0, 0), .003)
    blank('Lever grip', 'graphite',
          [(-96, 1899), (-93, 1896), (-81, 1896), (-81, 1906),
           (-84, 1909), (-96, 1909)], 'X', 122.4, 125.2, .55)

    # The opposite cheek carries the guard return. Two separated flanges
    # leave a clear run for the existing line at Z = 1887 to 1891 mm.
    blank('Guard upper cleat', 'graphite',
          [(-99, 1901), (-94, 1897), (-74, 1897), (-74, 1931),
           (-81, 1945), (-81, 1956), (-99, 1956)],
          'X', -122.6, -118.5, .9)
    blank('Guard retaining shoe', 'blue',
          [(-98, 1902), (-95, 1898), (-75, 1898), (-75, 1915),
           (-86, 1939), (-86, 1953), (-98, 1953)],
          'X', -124.7, -122, .78)
    blank('Return saddle', 'steel',
          [(-99, 1872), (-94, 1867), (-77, 1867), (-72, 1873),
           (-72, 1880), (-99, 1880)], 'X', -123.8, -118.5, .8)
    for y, z, x in ((-91, 1911, -124.7), (-85, 1873.5, -123.8)):
        bolt(b, 'Guard screw', p(x, y, z), (-1, 0, 0), .00315)
