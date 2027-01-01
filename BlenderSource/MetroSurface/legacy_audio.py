"""North platform removable tape cartridge, transit case and damaged carriage radio.

Run in the station builder after loading MetroReverse/hardparts.py. Dimensions
below are millimetres in Unity axes, front -Z. All pivots, the crate MeshCollider,
the near/far radio LOD and the separate TapeDeck playback assembly stay in place.
"""


def _metro_audio_equipment():
    ink = ('0e171e', 3)
    rubber = ('1c292f', 3)
    shell = ('2e4149', 0)
    enamel = ('2e5b60', 0)
    teal = ('44777a', 0)
    rim = ('aebec1', 2)
    gun = ('566971', 2)
    alloy = ('849398', 2)
    ivory = ('d8d2b9', 0)
    chalk = ('e8e0c3', 6)
    ochre = ('d17038', 0)
    copper = ('b86b40', 7)
    oxide = ('80452d', 0)
    glass = ('133540', 4)
    signal = ('64dfdf', 1)
    dark = ('273438', 0)
    none = Matrix.Identity(3)
    top = Matrix.Rotation(pi / 2, 3, 'X')
    origin = V((0, 0, 0))

    def frame(key, scale, r=none, p=origin):
        nonlocal unit, rotate, centre
        layer(key)
        unit, rotate, centre = .001 / scale, r, V(p)

    unit, rotate, centre = 1, none, origin

    def xyz(p):
        return (centre + rotate @ V(p)) * unit

    def block(p, size, c, r=none):
        box(xyz(p), V(size) * unit, c, rotate @ r)

    def axle(p, q, radius, c, n=12, tip=None):
        tube(xyz(p), xyz(q), radius * unit, c, n, None if tip is None else tip * unit)

    def rod(p, q, w, d, c):
        beam(xyz(p), xyz(q), w * unit, d * unit, c)

    def path(points, radius, c, n=7):
        # Soft bends, shared rings, capped ends.
        points = list(map(V, points))
        rows = []
        for i, p in enumerate(points):
            direction = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
            ref = X if abs(direction.x) < .85 else Z
            if i:
                ref = side
            side = (ref - direction * ref.dot(direction)).normalized()
            up = direction.cross(side)
            rows.append([p + radius * (side * cos(2*pi*j/n) + up * sin(2*pi*j/n)) for j in range(n)])
        shell_rows(rows, c)

    def shell_rows(rows, c, loop=False):
        # Positive cross-section winding follows the extrusion axis.
        n, m = len(rows[0]), len(rows)
        faces = []
        for k in range(m if loop else m-1):
            a, b = k*n, ((k+1) % m)*n
            for i in range(n):
                j = (i+1) % n
                faces.append((a+i, a+j, b+j, b+i))
        if not loop:
            faces.extend((tuple(reversed(range(n))), tuple(range(n*(m-1), n*m))))
        part([xyz(v) for row in rows for v in row], faces, c)

    def plate(p, w, h, d, r, b, c, axis=none, steps=1):
        # Rounded plan, folded front lip. A single flat back avoids unseen bevels.
        p = V(p)
        r = min(r, .495*w, .495*h)
        b = min(b, .8*d, .8*r)
        rows = []
        for depth, cut in ([(-d/2, b), (-d/2+b, 0), (d/2, 0)] if b else [(-d/2, 0), (d/2, 0)]):
            pts = []
            for i, (a, f) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
                for j in range(steps+1):
                    t = (i+j/steps)*pi/2
                    pts.append(p + axis @ V((a*(w/2-r) + (r-cut)*cos(t),
                                            f*(h/2-r) + (r-cut)*sin(t), depth)))
            rows.append(pts)
        shell_rows(rows, c)

    def dial(x, y, z, radius, depth, c, n=20, tip=None):
        axle((x, y, z+depth), (x, y, z), radius, c, n, tip)

    def hoop(x, y, z, radius, width, depth, c, n=24):
        # Face of the annulus is at z. Real opening exposes the inner layers.
        rows = [[(x + r*cos(i*2*pi/n), y + r*sin(i*2*pi/n), q) for i in range(n)]
                for q, r in ((z+depth, radius-width), (z, radius-width),
                             (z, radius), (z+depth, radius))]
        shell_rows(rows, c, True)

    def screw(x, y, z, size=3):
        dial(x, y, z, size*1.35, 1.6, ink, 8)
        dial(x, y, z-.9, size, 1.2, alloy, 8, size*.89)
        dial(x, y, z-1.2, size*.54, .5, ink, 6)

    def stripe(x, y, z, w, h, c, a=0):
        block((x, y, z), (w, h, 1.2), c, Matrix.Rotation(radians(a), 3, 'Z'))

    def serial(p, digits, height, c, axis=none):
        # Stamped seven-segment stock numbers, used across all three housings.
        cells = ('abcdef', 'bc', 'abdeg', 'abcdg', 'bcfg',
                 'acdfg', 'acdefg', 'abc', 'abcdefg', 'abcdfg')
        for i, digit in enumerate(digits):
            cx = (i-(len(digits)-1)*.5)*.75
            for k, (x, y, w, h) in enumerate(((0, .445, .45, .11), (.255, .227, .11, .36),
                                             (.255, -.227, .11, .36), (0, -.445, .45, .11),
                                             (-.255, -.227, .11, .36), (-.255, .227, .11, .36),
                                             (0, 0, .45, .11))):
                if 'abcdefg'[k] in cells[int(digit)]:
                    block(V(p) + axis @ V(((cx+x)*height, y*height, 0)), (w*height, h*height, 1.2), c, axis)

    # A removable observation cassette, splayed metal foot and shell tilted
    # towards the south approach. The separate station deck owns the moving reels.
    tape_scale = 1.4357029
    frame('TapeRecorder', tape_scale)
    plate((0, -161, -19), 178, 82, 16, 12, 3, rubber, top, 2)
    plate((0, -150, -19), 184, 82, 12, 12, 3, gun, top, 2)
    plate((0, -140, -20), 175, 72, 15, 10, 2, enamel, top)
    for s in (-1, 1):
        block((s*72, -147, -60), (17, 5, 3), copper)
    frame('TapeRecorder', tape_scale, Matrix.Rotation(radians(13), 3, 'X'), (0, -5, 3))
    plate((0, 0, 0), 174, 290, 54, 21, 7, rubber, none, 4)
    plate((0, 1, 18), 176, 285, 24, 19, 4, enamel, none, 3)
    plate((0, 0, -15), 179, 286, 29, 20, 5, ivory, none, 3)
    plate((0, 0, -28), 164, 267, 9, 17, 3, shell, none, 3)
    # Shoulder clips and a folded rear spring.
    for s in (-1, 1):
        plate((s*85, 13, 0), 43, 181, 14, 8, 3, teal, rot(-s*90))
        for y in (-65, 91):
            axle((s*87, y, -3), (s*94, y, -3), 5, gun, 10)
            axle((s*94, y, -3), (s*95, y, -3), 2.5, ink, 6)
        for y in range(-35, 51, 12):
            block((s*92, y, -1), (3, 4, 29), rubber)
        for y in (-117, 117):
            screw(s*69, y, -33, 3.5)
    plate((0, -9, 30), 136, 220, 7, 12, 2, shell, rot(180))
    plate((0, 50, 38), 50, 124, 10, 8, 2, alloy, rot(180))
    block((0, -12, 38.5), (42, 8, 12), rubber)
    for y in (-85, -70, -55):
        block((0, y, 34), (82, 4, 2), ink)
    # Slide-lock marker, channel plate and a miniature input level graph.
    plate((-40, 108, -35), 52, 34, 8, 5, 1, copper)
    serial((-40, 108, -39.5), '03', 22, ink)
    plate((25, 108, -34), 69, 32, 6, 7, 1, ink)
    for j, length in enumerate((5, 9, 15, 7, 19, 23, 13, 5, 7, 15, 9, 5)):
        stripe(-3+j*5, 108, -37.5, 3, length, signal if j < 8 else teal)
    # The off-centre wound tape is visible through the cassette window.
    plate((0, 17, -35), 155, 132, 9, 18, 2, teal, none, 3)
    plate((0, 14, -39), 146, 115, 6, 15, 2, ink, none, 3)
    plate((0, 26, -42), 139, 76, 5, 23, 1, glass, none, 3)
    for s, winding in ((-1, 29), (1, 21)):
        cx = s*34
        dial(cx, 26, -46, 30, 3, ink, 32)
        dial(cx, 26, -47, winding, 2, oxide, 32)
        hoop(cx, 26, -48, winding, 1.3, 2, copper, 32)
        hoop(cx, 26, -49, 31, 2.6, 4, alloy, 32)
        for i in range(3):
            m = Matrix.Rotation(radians(i*120+s*18), 3, 'Z')
            p = V((cx, 26, -49)) + m @ (X*17)
            block(p, (20, 6, 3), ivory, m)
            # The enamel tab sits inside the spoke edges on both sides.
            block(p+m @ V((6, 0, -2)), (4, 4.4, 1.5), ochre, m)
        dial(cx, 26, -52, 12, 5, ivory, 18, 11)
        dial(cx, 26, -53, 7.3, 2.4, ink, 12)
        for i in range(6):
            a = pi*i/3
            stripe(cx+6*cos(a), 26+6*sin(a), -54, 3.5, 2, alloy, i*60)
        dial(cx, 26, -54, 3.2, 2, rubber, 10)
        dial(s*51, -26, -49, 6, 7, rim, 12)
        dial(s*51, -26, -50, 3.3, 2, rubber, 8)
    path([(-61, 16, -47.5), (-56, -25, -47.5), (-54, -30, -47.5),
          (-50, -31, -47.5), (50, -31, -47.5), (55, -29, -47.5),
          (56, -23, -47.5), (55, 23, -47.5)], 1.6, copper)
    for i in range(3):
        stripe((i-1)*12, -20, -44, 7, 11, signal if i==2 else gun)
    # Tapered contact block, two locating pins and a striped erase tab.
    plate((0, -77, -34), 125, 44, 9, 10, 2, ink)
    for x in (-50, 50):
        hoop(x, -77, -41, 7.5, 3, 3, alloy, 16)
    for j in range(-3, 4):
        block((j*10, -77, -39), (6, 17, 3), copper)
    block((0, -113, -34), (67, 11, 5), rubber)
    for i in range(4):
        stripe(-21+i*13, -113, -37, 6, 10, ochre, -25)
    for x in (-58, 58):
        axle((x, 140, 1), (x, 150, 1), 10, gun)
        axle((x, 150, 1), (x, 152, 1), 6, ink)
    plate((0, 145, 1), 66, 26, 9, 6, 1, rubber, top)
    for i in (-1, 0, 1):
        block((i*18, 150, 1), (12, 3, 16), ochre if i==1 else alloy)

    # Keep the 757.5 mm support surface and both pieces of equipment at their original pivots.
    frame('TapeCase', .43)
    plate((0, 35, 0), 735, 735, 70, 52, 7, rubber, top, 2)
    plate((0, 74, 0), 750, 750, 51, 49, 7, gun, top, 2)
    plate((0, 340, 0), 714, 714, 526, 38, 9, enamel, top, 3)
    plate((0, 574, 0), 736, 736, 45, 39, 7, alloy, top, 2)
    plate((0, 602, 0), 736, 736, 17, 39, 4, rubber, top, 2)
    plate((0, 631, 0), 746, 746, 44, 45, 7, gun, top, 2)
    plate((0, 684, 0), 728, 728, 86, 48, 8, teal, top, 2)
    plate((0, 734, 0), 757, 757, 35, 50, 8, alloy, top, 3)
    plate((0, 753.75, 0), 725, 725, 7.5, 37, 2, rubber, top, 3)
    # Cast corners, vertical edge guards and edge paint.
    for x in (-320, 320):
        for z in (-320, 320):
            plate((x, 319, z), 90, 90, 469, 17, 4, shell, top)
            plate((x, 109, z), 99, 99, 76, 19, 5, gun, top)
            plate((x, 557, z), 99, 99, 77, 19, 5, gun, top)
            plate((x, 674, z), 98, 98, 90, 16, 5, gun, top)
            block((x, 353, 358 if z>0 else -358), (14, 369, 18), teal)
    for sign in (-1, 1):
        # Recessed side handles and their spring seats.
        side = rot(-90*sign)
        plate((sign*357, 360, 0), 428, 344, 9, 38, 4, teal, side)
        plate((sign*362, 400, 0), 309, 174, 10, 24, 2, ink, side)
        plate((sign*367, 400, 0), 285, 149, 10, 19, 4, shell, side)
        for k in (-1, 1):
            axle((sign*369, 444, k*107), (sign*380, 444, k*107), 19, alloy)
        path([(sign*376, 445, -107), (sign*380, 375, -107), (sign*380, 362, -92),
              (sign*380, 362, 92), (sign*380, 375, 107), (sign*376, 445, 107)], 9, alloy, 8)
        axle((sign*380, 362, -71), (sign*380, 362, 71), 15, rubber, 12)
        for j in range(3):
            block((sign*362, 230+j*20, 0), (4, 8, 284), enamel)
        block((sign*226, 600, 370), (122, 129, 13), gun)
        axle((sign*226-66, 600, 380), (sign*226+66, 600, 380), 15, rim)
        block((sign*226, 600, 380), (9, 39, 12), ink)
        for y in (189, 475, 674):
            screw(sign*315, y, -370 if y==674 else -366, 9)
        # Split over-centre latches span the seam without implying a usable button.
        x = sign*211
        plate((x, 578, -368), 112, 214, 24, 12, 4, rubber)
        plate((x, 579, -379), 99, 191, 10, 10, 2, alloy)
        plate((x, 559, -384), 62, 115, 9, 9, 2, gun)
        axle((x-41, 578, -390), (x+41, 578, -390), 9, copper)
        axle((x-37, 639, -390), (x+37, 639, -390), 12, gun)
        path([(x-27, 582, -391), (x-27, 641, -391), (x-21, 648, -391),
              (x+21, 648, -391), (x+27, 641, -391), (x+27, 582, -391)], 5, rim)
        block((x, 544, -390), (49, 59, 10), alloy)
        block((x, 525, -397), (43, 8, 5), rubber)
        for q in (-32, 32):
            screw(x+q, 497, -385, 4)
    plate((0, 298, -359), 513, 282, 15, 37, 4, shell, none, 2)
    plate((0, 298, -368), 473, 244, 12, 29, 5, teal, none, 2)
    plate((-105, 307, -375), 173, 127, 8, 14, 3, ivory)
    serial((-105, 307, -379.5), '07', 85, ink)
    for i in range(5):
        block((106, 252+23*i, -375), (175, 9, 5), enamel)
    block((106, 385, -376), (175, 9, 5), ochre)
    for i in range(3):
        stripe(-38+38*i, 675, -366, 21, 38, ivory if i<2 else ochre, -28)
    # Shims support the two existing playback-deck feet. Their local yaw is
    # -10 degrees relative to the station and the case itself is at +15.
    deck = rot(-15) @ V((150, 0, 140))
    for s in (-1, 1):
        plate(deck + rot(-25) @ V((s*148, 758, 0)), 105, 142, 4, 12, 1, ink, rot(-25) @ top)
    # The docking marks stay on the lid when the player takes the tape away.
    socket = rot(-15) @ V((-150, 0, -130)) + rot(20) @ V((0, 758, -19))
    for s in (-1, 1):
        for k in (-1, 1):
            block(socket + rot(20) @ V((109*s, 0, 44*k)), (5, 2, 27), alloy, rot(20))
            block(socket + rot(20) @ V((94*s, 0, 55*k)), (25, 2, 5), alloy, rot(20))
    # A small top inventory stamp, with the deck and cartridge footprints left clear.
    plate((169, 757.5, -271), 234, 73, 2, 9, 1, gun, top)
    plate((169, 758.5, -271), 226, 64, 2, 7, 1, dark, top)
    serial((229, 760, -271), '07', 37, chalk, top)
    for i, length in enumerate((23, 34, 13, 36, 27, 14, 40, 28, 19, 9)):
        block((78+i*11, 760, -271), (6, 2, length), ochre if i==6 else alloy)
    for s in (-1, 1):
        for z in (-299, 299):
            axle((s*324, 756, z), (s*324, 758, z), 9, gun)
            axle((s*324, 758, z), (s*324, 759, z), 4, ink, 6)
    # A worn, unpowered receiver, placed face-up on the aft wooden crate.
    # The wood trim rises 31 mm beyond its box collider. Centre over the support
    # rather than hanging the handle off the rear edge. Keep the original LOD pivots.
    for near in (True, False):
        frame('ScrapRadio' if near else 'ScrapRadioFar', 69.08181, top, (0, 9, 80))
        n = 28 if near else 12
        plate((0, -14, 10), 466, 241, 103, 30, 10, shell, none, 3 if near else 1)
        plate((0, -14, -28), 472, 244, 34, 35, 8, dark, none, 3 if near else 1)
        plate((0, -14, -43), 456, 227, 19, 29, 7, ('96714e', 0), none, 3 if near else 1)
        plate((0, -14, -52), 432, 205, 9, 21, 3, ('37474a', 0), none, 2 if near else 1)
        for s in (-1, 1):
            block((s*158, -14, 63), (30, 170, 6), rubber)
            block((s*145, 109, -1), (43, 16, 42), rubber)
        path([(-146, 108, 0), (-146, 149, 0), (-134, 160, 0), (134, 160, 0),
              (146, 149, 0), (146, 108, 0)], 10, alloy, 8 if near else 5)
        plate((0, 160, 0), 201, 25, 32, 8, 2, rubber)
        # Mono speaker with bent slats and the rim of the cone showing underneath.
        dial(-103, -14, -60, 88, 5, ink, n)
        hoop(-103, -14, -66, 92, 7, 10, gun, n)
        dial(-103, -14, -62, 33, 3, rubber, n, 30)
        if near:
            hoop(-103, -14, -63, 74, 4, 3, shell, n)
            hoop(-103, -14, -64, 33, 2, 4, gun, n)
            hoop(-103, -14, -66.5, 94, 2, 9, copper, 32)
        for j in range(-6, 7):
            x = sqrt(85*85-(j*13)**2)
            y = j*13 - 14
            if j in (1, 2, 3):
                end = -99 + j*10
                block(((-103-x+end)/2, y, -67), (x+103+end, 6, 7), gun)
                rod((end, y, -67), (end+18, y-5, -77), 6, 7, alloy)
                block(((-103+x+end+31)/2, y, -67), (-103+x-end-31, 6, 7), gun)
            else:
                block((-103, y, -67), (2*x, 6, 7), gun)
        # Tuned-frequency scale, with the glass cracked across the upper corner.
        plate((97, 36, -58), 206, 79, 10, 9, 2, ink)
        plate((97, 36, -63), 193, 66, 6, 7, 1, ('837d66', 0))
        block((94, 36, -67), (176, 3, 1.6), ink)
        for j in range(21 if near else 11):
            h = 17 if j%5==0 else 9
            block((10+j*(8.5 if near else 17), 41+h/2, -67), (2, h, 2), ink)
        block((113, 36, -68), (4, 54, 3), oxide)
        for x in (41, 154):
            dial(x, -55, -63, 41, 8, ink, n)
            dial(x, -55, -75, 32, 14, alloy, n, 28)
            dial(x, -55, -77, 24, 3, rubber, n)
            stripe(x+4, -43, -78, 4, 17, ivory, -18)
        if not near:
            continue
        for x in (-201, 201):
            for y in (-100, 72):
                screw(x, y, -57, 4)
        for j in range(7):
            block((-73+j*23, 160, -16), (5, 23, 3), dark)
        for x in (41, 154):
            for j in range(10):
                a = (j+1)*pi/11
                stripe(x+42*cos(a), -55+42*sin(a), -64, 7, 2, ivory if j%3==0 else gun, 180*a/pi)
        for p, q in [((189, 65, -68), (166, 48, -68)), ((166, 48, -68), (139, 42, -68)),
                     ((166, 48, -68), (171, 31, -68)), ((171, 31, -68), (157, 15, -68))]:
            rod(p, q, 1.6, 1.6, ink)
        for j in range(4):
            stripe(21+j*20, 20, -67, 11, 3, ink)
        for s in (-1, 1):
            for i in range(9):
                block((s*233, -78+i*15, 16), (2, 7, 38), ink)
            block((s*181, 112, 26), (44, 22, 32), dark)
        axle((-201, 117, 27), (104, 117, 27), 7, gun)
        axle((104, 117, 27), (148, 130, 27), 4, rim)
        axle((148, 130, 27), (180, 125, 27), 3, copper)
        for j in range(3):
            block((-165+j*15, -136, 11), (8, 11, 32), copper if j==2 else gun)


_metro_audio_equipment()
