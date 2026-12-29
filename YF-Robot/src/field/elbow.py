"""YF / split trunnion and three-dog tensioning clutch. All local sizes in mm."""


def build():
    from math import atan2, cos, hypot, radians, sin, sqrt

    for s in (-1, 1):
        arm, fore = side('upper', s), side('fore', s)

        def p(x, y=0, z=0):
            return (s * (.337 + x * .001), .025 + .001*y, 1.299 + .001*z)

        def radial(x, a, u, v=0):
            return p(x, u*cos(a)-v*sin(a), u*sin(a)+v*cos(a))

        def ring(b, name, mat, start, end, outer, inner, bevel=.32, seg=48):
            tube(b, name, mat, p(start), p(end), outer*.001, inner*.001,
                 bevel*.001, seg=seg)

        def block(b, name, mat, start, end, outline, bevel=.5, angle=0):
            loft(b, name, mat, [[radial(x, angle, u, v) for u, v in outline]
                                for x in (start, end)], bevel*.001)

        # Each journal and each dog has an actual through-opening. Subdivide
        # long flats to carry the round bore without rounding the outer edges.
        def bored(b, name, mat, start, end, outline, u0, v0, radius, bevel, angle=0):
            verts, faces = [], []
            for i, (u, v) in enumerate(outline):
                next_u, next_v = outline[(i+1) % len(outline)]
                du, dv = next_u-u, next_v-v
                steps = max(1, round(hypot(du, dv) / 2.6))
                for j in range(steps):
                    ru, rv = u + du*j/steps, v + dv*j/steps
                    scale = radius / hypot(ru-u0, rv-v0)
                    hu, hv = u0 + (ru-u0)*scale, v0 + (rv-v0)*scale
                    verts.extend((radial(start, angle, hu, hv), radial(start, angle, ru, rv),
                                  radial(end, angle, ru, rv), radial(end, angle, hu, hv)))
            for i in range(0, len(verts), 4):
                for j in range(4):
                    a, b1 = i+j, i+(j+1)%4
                    faces.append((a, b1, (b1+4)%len(verts), (a+4)%len(verts)))
            mesh(b, name, mat, verts, faces, bevel*.001)

        # Fixed head. The flat top engages the upper tongue at z=1330 mm.
        # Only the bearing bushings are round. Taper the flexor toward the stem.
        journal = [(-21.4, 7)]
        journal += [(21.4*cos(radians(t)), 21.4*sin(radians(t)))
                    for t in range(180, 361, 12)]
        journal += [(22.8, 10.5), (22.8, 17.5), (17.8, 31.8),
                    (-11.7, 31.8), (-14.1, 20.7)]
        bored(arm, 'Trunnion stock', 'graphite', -22, 22, journal, 0, 0, 16.8, .75)
        block(arm, 'Tongue seat', 'steel', -27, 25.3,
              [(-12.3, 27.5), (19.6, 27.5), (19.6, 31.8), (16.4, 33),
               (-10.4, 33), (-12.3, 31.3)], .5)
        ring(arm, 'Bearing sleeve', 'steel', -26.9, 26.9, 16.8, 14.25, .22)
        for e in (-1, 1):
            rib = [(u*1.092, v*(1.005 if v > 18 else 1.092)) for u, v in journal]
            bored(arm, 'Bearing rib', 'navy', e*22, e*26.8, rib, 0, 0, 16.8, .48)
            ring(arm, 'Thrust washer', 'steel', e*26.8, e*28.2, 22.5, 14.25, .23)
            ring(arm, 'Wiper', 'rubber', e*28.2, e*29.2, 21.8, 14.25, .22)
            ring(arm, 'Oil seal', 'copper', e*28.15, e*28.95, 22.3, 21.8, .11)

        # Open axle and the moving yoke. Fore quarter is cut down to stay
        # clear of the stationary tongue at maximum flexion.
        ring(fore, 'Gun drilled spindle', 'steel', -44.6, 51.3, 13.85, 8.0, .35)
        ring(fore, 'Feed conduit', 'graphite', -44.9, 51.65, 8.0, 6.6, .18)

        def saddle(z, x1, x2, y1, y2, k):
            return [p(x, y, z) for x, y in
                    ((x1+k, y1), (x2-k, y1), (x2, y1+k), (x2, y2-k),
                     (x2-k, y2), (x1+k, y2), (x1, y2-k), (x1, y1+k))]

        # The fork bears directly on a separate hollow crosspin. Centre the
        # drilled crosshead between the two drive dogs. Leave room for the
        # fixed trunnion and the pressed bushing on both sides of the top lip.
        root = atan2(-310, -82)
        pin_u, pin_v = 39.5, -3.
        py = pin_u*cos(root) - pin_v*sin(root)
        pz = pin_u*sin(root) + pin_v*cos(root)
        bored(fore, 'Moving crosshead', 'graphite', -36.5, 36.5,
              [(-25, -44.5), (10, -44.5), (10, -38), (7.5, -31),
               (-17.6, -31), (-22.2, -38)], py, pz, 5.36, .43)
        loft(fore, 'Crosshead heel', 'graphite', [
            saddle(-48.0, -26, 30.5, -26, 8.2, 5.2),
            saddle(-44.15, -36.3, 36.3, -24.7, 9.7, 1.8)], .00042)
        tube(fore, 'Crosshead liner', 'steel', p(-33.9, py, pz), p(33.9, py, pz),
             .00536, .004, .00014, seg=32)
        tube(fore, 'Shear pin', 'alloy', p(-40.6, py, pz), p(43.5, py, pz),
             .00385, .00175, .00016, seg=32)
        # Oblique tenon shoulder. The incoming forearm starts 47 mm down
        # the actual wrist axis; its rear edge sits lower than its front.
        yz = hypot(82, 310)
        length = sqrt(yz*yz + 18*18)
        def land(t):
            return [p((u*yz + 18*t)/length,
                      18*82*u/(length*yz) + 310*v/yz - 82*t/length,
                      18*310*u/(length*yz) - 82*v/yz - 310*t/length)
                    for u,v in [(-22.5,-15.5),(22.5,-15.5),(28.5,-9.5),(28.5,16),
                                (22.5,21.5),(-22.5,21.5),(-28.5,16),(-28.5,-9.5)]]
        loft(fore, 'Tenon land', 'navy', [land(44.5), land(49.25)], .00056)
        block(fore, 'Crosshead jaw', 'steel', -22, 24,
              [(-24.4, -44.9), (-27.1, -44.6), (-27.1, -42.2),
               (-22.5, -35.4), (-19.8, -35.4)], .46)
        for x in (-16, 18):
            bolt(fore, 'Jaw screw', p(x, -24.85, -38.9), (0, -.828, .560), .0032)

        # Three unequal, indexed dogs on each cheek. The lower one carries
        # the output, the rear one tensions the sector, the nose is shortened.
        jaws = [
            [(16, -10.3), (33, -15.3), (42, -13.8), (47, -9.6), (48.2, 5.5),
             (42, 14), (32, 14), (16, 10.3)],
            [(15.7, -10), (30.5, -16), (39.8, -16), (47.5, -12),
             (53, -6), (53, 4.5), (47.7, 11), (33, 13.5), (16, 10.5)],
            [(16, -10.5), (25, -13.7), (38, -13.7), (44, -10), (46.6, 2.5),
             (41, 10.7), (30, 13), (16, 10.1)]]
        for e in (-1, 1):
            is_outer = e == 1
            face = 43.5 if is_outer else -40.2
            ring(fore, 'Output hub', 'graphite', e*30.2, face, 21.4, 13.85, .52)
            ring(fore, 'Inner flange', 'steel', e*30.2, e*33.7, 24.4, 21.25, .34)
            for i, outline in enumerate(jaws):
                a = root + radians(120*i)
                scale = 1 if is_outer or i == 0 else .895
                border = [(u*scale, v*scale) for u, v in outline]
                bore = (pin_u, 33, 30)[i] * scale
                offset = pin_v if i == 0 else -.9
                bored(fore, ('Drive lug', 'Ratchet lug', 'Return lug')[i],
                      ('navy', 'blue', 'graphite')[i] if is_outer else 'graphite',
                      e*33.6, face, border, bore, offset, 5.35, .68, a)
                # Sleeve the open relief bores, retaining clear sightlines.
                ring_start = 33.9*e
                # The outboard drive bushing is flush below the tension strut.
                ring_end = face if is_outer and i == 0 else face+.4*e
                tube(fore, 'Dog bushing', 'steel', radial(ring_start, a, bore, offset),
                     radial(ring_end, a, bore, offset), .00536, .0040, .00018, seg=32)
            ring(fore, 'Thrust collar', 'steel', face, face+1.7*e, 22.6, 13.85, .29)
            ring(fore, 'Lock washer', 'rubber', face+1.7*e, face+2.7*e, 19.4, 13.85, .17)

        # Captive indexing sector nests behind the two far dogs. The working
        # edge is toothed; the outside follows a single unbroken wear rail.
        def arc(r, deg):
            a = root + radians(deg)
            return (r*cos(a), r*sin(a))

        teeth = [arc(37.6, 14)]
        for i in range(7):
            a = 18 + i*12
            teeth += [arc(37.6, a), arc(40.2, a+1.6), arc(40.2, a+5.8),
                      arc(37.6, a+7.5)]
        teeth.append(arc(37.6, 106))
        teeth += [arc(45.25, i) for i in range(106, 13, -4)]
        block(fore, 'Index sector', 'steel', 34.7, 39.35, teeth, .27)
        rail = [arc(45.2, i) for i in range(18, 103, 4)]
        rail += [arc(47.5, i) for i in range(102, 17, -4)]
        block(fore, 'Sector guard', 'navy', 35.2, 39.5, rail, .26)

        # Externally accessible adjuster. An offset tang bridges the two
        # outer lugs over the rack. It leaves a window open under the strut.
        angle = root + radians(60)
        tang = [(22.4, -36.5), (28.5, -36.5), (32.6, -33.2), (32.6, -24),
                (29.3, -19), (29.3, 12), (33.8, 20.5), (33.8, 31.5),
                (28.5, 35.5), (23.2, 35.5), (20.8, 32.5), (20.8, 14.5), (23.7, 7.5), (23.7, -7.5),
                (20.8, -14.5), (20.8, -33.9)]
        block(fore, 'Preload strut', 'steel', 43.5, 47.4, tang, .61, angle)
        for v in (-30.4, 30.4):
            bolt(fore, 'Strut pivot', radial(47.4, angle, 26.7, v), (s, 0, 0), .0036)
        block(fore, 'Pawl bed', 'graphite', 39.4, 47.45,
              [(28.6, -9.3), (35.5, -9.3), (41.3, -6), (41.3, 5.2),
               (35.6, 9), (28.6, 9)], .48, angle)
        block(fore, 'Preload release', 'lime', 47.45, 50.6,
              [(25.6, -9), (37.6, -9), (41.8, -4.7), (41.8, 5.6), (38, 8.8),
               (27.5, 8.8), (25.6, 6.5)], .58, angle)
        for u in (31.5, 35.4):
            block(fore, 'Grip flute', 'graphite', 50.6, 51,
                  [(u, -5), (u+1.4, -5), (u+1.4, 5), (u, 5)], .15, angle)

        # A twelve-flat draw nut and visible machined lip finish the true
        # 13.2 mm axial airway. Keep the inboard projection short.
        ring(fore, 'Inside lock', 'steel', -42.9, -44.4, 18.05, 13.55, .24, 12)
        ring(fore, 'Draw nut', 'graphite', 46.2, 50.8, 18.7, 13.5, .36, 12)
        ring(fore, 'Reamed lip', 'alloy', 51.3, 51.95, 12.8, 8.1, .17)
