def build():
    """YF field head. Optical deck, ventilated casting and microphone carrier."""
    import math
    b = "head"

    # Dimensions are in millimetres. Local Z values are measured from the
    # same floor datum as the main optical bench and the gimbal trunnions.
    def pt(*xyz):
        return tuple(v * .001 for v in xyz)

    def slab(name, mat, shape, axis, a, c, bevel):
        plate(b, name, mat, [pt(*p) for p in shape], axis,
              min(a, c) * .001, max(a, c) * .001, bevel * .001)

    def skin(name, mat, profiles, bevel):
        loft(b, name, mat, [[pt(*p) for p in ring] for ring in profiles],
             bevel * .001)

    def cylinder(name, mat, start, end, r, bevel=.6, end_r=None):
        rod(b, name, mat, pt(*start), pt(*end), r * .001, bevel * .001,
            r2=None if end_r is None else end_r * .001)

    def section(y, w, low, high, dx, dz):
        return [(-w + dx, y, low), (w - dx, y, low),
                (w, y, low + dz), (w, y, high - dz),
                (w - dx, y, high), (-w + dx, y, high),
                (-w, y, high - dz), (-w, y, low + dz)]

    # Sealed interface to the optical bench. Its face is exactly Y = -87.
    # The lower wall ramps up behind it to clear the pitch axis.
    skin("Optic dust seal", "rubber",
         [section(y, 111.5, 1807, 1977, 6, 6) for y in (-87, -80)], 1.35)
    skin("Register lip", "alloy",
         [section(y, 112.4, 1806, 1978, 7, 7) for y in (-82, -78.4)], .63)

    def width(y):
        return 96 - .20 * y

    def top(y):
        return 1958 - .24 * y

    skin("Sealed wedge casting", "graphite",
         [section(y, width(y), floor, top(y), dx, dz)
          for y, floor, dx, dz in [(-79.8, 1808, 8, 9), (-69, 1813, 13, 12),
                                   (-58, 1853, 16, 15), (9, 1853, 16, 15),
                                   (43, 1867, 16, 15)]], 2.4)

    # The sloped service hatch sits between two real open accessory tracks.
    # Both upper tracks have overhanging lips and a recessed exposed bed.
    def roof(name, mat, outline, heights, bevel):
        skin(name, mat, [[(x, y, top(y) + dz) for x, y in outline]
                         for dz in heights], bevel)

    cover = [(-88, -78), (88, -78), (90, -68), (73, 20),
             (63, 39), (-53, 39), (-70, 29), (-90, -63)]
    roof("Thermal break", "rubber", cover, (-2, 2.9), .9)
    roof("Petrol cowl", "blue", cover, (2.6, 10.5), 2.35)
    hatch = [(-35, -71), (27, -71), (37, -60), (37, 16),
             (26, 28), (-21, 28), (-35, 14)]
    roof("Access door seal", "black", hatch, (10, 12.4), .62)
    roof("Service hatch", "navy",
         [(x * .94, y * .95 - 1) for x, y in hatch], (12, 15.4), 1.0)
    for s in (-1, 1):
        def track(y):
            # Undercut outer edges and two turned-in bearing faces.
            x0, z0 = s * 58, top(y) + 9
            return [(x0 + u, y, z0 + t) for u, t in
                    [(-11, 0), (11, 0), (11, 5), (13, 7), (13, 11),
                     (5, 11), (5, 8), (8, 8), (8, 4), (-8, 4),
                     (-8, 8), (-5, 8), (-5, 11), (-13, 11),
                     (-13, 7), (-11, 5)]]
        skin("Slotted rail", "graphite", [track(-76), track(25)], .65)
        for y in (-59, 13):
            bolt(b, "Rail anchor", pt(s * 58, y, top(y) + 13),
                 (0, .23337, .97239), .0035)
        # Chamfered guards protect the high corners of the optical receiver.
        skin("Impact corner", "navy",
             [[(s * (width(y) + a), y, top(y) + h) for a, h in
               [(-26, -4), (-2, -27), (6, -27), (6, -13),
                (-13, 6), (-26, 6)]] for y in (-78.8, -48)], 1.7)

    # Two trunnion eyes and forked webs leave an actual air gap above the
    # neck. The gimbal spindle from the neck ends at X = +/-49 mm.
    for s in (-1, 1):
        tube(b, "Pitch bearing", "steel",
             pt(s * 49, -24, 1817), pt(s * 77, -24, 1817), .021, .0136, .001)
        cylinder("Short axle", "graphite", (s * 48.9, -24, 1817),
                 (s * 78, -24, 1817), 13.4)
        bolt(b, "Gimbal keeper", pt(s * 78, -24, 1817), (s, 0, 0), .007)
        slab("Front pitch web", "steel",
             [(-45, 1817), (-36, 1828), (-32, 1833), (-41, 1864),
              (-64, 1864), (-62, 1840)], 'X', s * 51, s * 72, 2)
        slab("Rear pitch web", "graphite",
             [(-17, 1830), (-5, 1818), (26, 1850), (26, 1873),
              (-2, 1864)], 'X', s * 51, s * 72, 1.7)
        slab("Pivot buttress", "navy",
             [(-41, 1856), (-20, 1836), (4, 1839), (37, 1874),
              (27, 1884), (-42, 1876)], 'X', s * 70, s * 82, 2.0)

    def cheek(s, name, mat, outline, offsets, bevel):
        skin(name, mat, [[(s * (width(y) + off), y, z) for y, z in outline]
                         for off in offsets], bevel)

    for s in (-1, 1):
        flank = [(-74, 1845), (-58, 1832), (-38, 1835), (14, 1861),
                 (39, 1882), (39, 1928), (17, 1940), (-47, 1956),
                 (-64, 1949), (-74, 1930)]
        cheek(s, "Channel backing", "rubber", flank, (-3.4, 2.8), 1.5)
        cheek(s, "Slideway cheek", "blue",
              [(y * .96 - .4, 1898 + (z - 1898) * .96) for y, z in flank],
              (2.3, 8.1), 2.1)
        cheek(s, "Lower edge guard", "graphite",
              [(-76, 1818), (-63, 1820), (-47, 1830), (-10, 1843),
               (13, 1857), (9, 1865), (-42, 1844), (-68, 1844), (-76, 1836)],
              (-5, 10), 1.7)
        # Two screws per cheek, normal to the die's twenty-percent taper.
        for y, z in ((-61, 1860), (24, 1923)):
            bolt(b, "Side key", pt(s * (width(y) + 8.1), y, z),
                 (s * .98058, .196116, 0), .0037)

    # Left cheek. An open-backed semicircular clamp carries the swing latch
    # on three standoffs. There is no filled disc behind the bow.
    angles = [math.pi * i / 36 for i in range(-18, 19)]
    bow = [(-25 + r * math.cos(t), 1900 + r * math.sin(t))
           for r, sweep in ((43, angles), (32, reversed(angles))) for t in sweep]
    slab("Swing clamp", "steel", bow, "X", 115, 123, 1.0)
    for z in (1862.5, 1937.5):
        cylinder("Hinge seat", "graphite", (104, -25, z), (116, -25, z), 11.5)
        tube(b, "Hinge ferrule", "alloy", pt(115, -25, z),
             pt(123.6, -25, z), .0089, .0049, .0005)
        bolt(b, "Pivot screw", pt(123.5, -25, z), (1, 0, 0), .0049)
    slab("Clamp saddle", "graphite",
         [(3, 1885), (18, 1885), (23, 1890), (23, 1909), (17, 1916), (3, 1916)],
         "X", 96, 116, 1.4)
    slab("Clamp release", "lime",
         [(0, 1892), (9, 1888), (20, 1892), (20, 1909), (11, 1912), (0, 1909)],
         "X", 121.5, 125.8, .95)
    mark(b, "Calibration port", "TRIM", pt(109.7, -28, 1901),
         (.98058, .196116, 0), .0065)

    # Right cheek. A short radio stalk is cradled on an isolated swivel.
    # The perforated pickup end stays below the crest of the mounting rails.
    cylinder("Receiver plinth", "steel", (-105, -32, 1896), (-116, -32, 1896),
             24, 1.25, 20)
    cylinder("Elastomer joint", "rubber", (-115, -32, 1896), (-124, -32, 1896),
             16, 1.1)
    bolt(b, "Swivel keeper", pt(-124, -32, 1896), (-1, 0, 0), .0065)

    def stalk(t):
        return (-119 - .043 * t, -32 + .230 * t, 1896 + .972 * t)

    for name, mat, t1, t2, r1, r2 in [
            ("Microphone boot", "graphite", 10, 30, 11, 8.4),
            ("Mic gland", "alloy", 29, 35, 8.7, 8.7),
            ("Flexible isolator", "rubber", 34, 68, 6.2, 5.6),
            ("Shock ring", "steel", 66, 71, 8, 8),
            ("Receiver shell", "navy", 70, 94, 8.5, 8.5),
            ("Pickup crown", "steel", 94, 99, 8.4, 6.8)]:
        cylinder(name, mat, stalk(t1), stalk(t2), r1, .58, r2)
    for t in (75, 81, 87):
        cylinder("Acoustic slot", "black", stalk(t), stalk(t + 2.3), 8.8, .3)
    hose(b, "Pickup signal", "red",
         [pt(-117, -28, 1886), pt(-118, -13, 1875), pt(-113, 6, 1875),
          pt(-107, 20, 1885), pt(-96, 24, 1895)], .0033)

    # Rear heat exchanger. The two banks are open to the plenum, with
    # air gaps between pitched vanes and an offset high-current busbar.
    skin("Blower isolator", "rubber",
         [section(y, 79.5, 1872, 1943, 11, 10) for y in (40, 48)], 1.4)
    skin("Exhaust plenum", "black",
         [section(y, 75.5, 1876, 1939, 8, 8) for y in (46, 51)], .8)
    for s in (-1, 1):
        slab("Radiator end block", "navy",
             [(s * 61, 1874), (s * 72, 1874), (s * 80, 1884),
              (s * 80, 1932), (s * 70, 1942), (s * 61, 1942),
              (s * 61, 1933), (s * 68, 1928), (s * 68, 1888),
              (s * 61, 1883)], "Y", 45, 62, 1.65)
        for z in (1884, 1932):
            bolt(b, "Plenum stud", pt(s * 70.5, 62, z), (0, 1, 0), .0032)
    for z in (1879, 1937):
        slab("Heat shield", "blue",
             [(46, z - 5), (58, z - 5), (64, z - 2), (64, z + 3), (46, z + 5)],
             "X", -63, 63, 1.1)
    for i in range(6):
        z = 1888 + i * 8.5
        slab("Canted vane", "steel",
             [(50, z + 2.5), (61.5, z - 2), (61.5, z + 1), (50, z + 6)],
             "X", -68.5, 68.5, .58)
    slab("Vane keeper", "graphite",
         [(49, 1882), (60, 1882), (63, 1886), (63, 1931), (60, 1935), (49, 1935)],
         "X", 14, 22, .95)
    slab("Bus strip", "copper",
         [(15.5, 1887), (20.5, 1887), (20.5, 1930), (15.5, 1930)],
         "Y", 62, 64.5, .6)
