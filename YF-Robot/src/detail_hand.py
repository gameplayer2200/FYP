def build():
    """Cable glands and axial retainers. Call with module='trim' before resize()."""
    from math import cos, sin, tau

    # Local millimetres: dorsal, aft, down. Each fastener is a closed shell.
    # Batch like finishes per hand so the original hand bones remain authoritative.
    for s in (-1, 1):
        b = side('hand', s)
        ferrules, boots, stops = ([], []), ([], []), ([], [])

        def turn(batch, center, axis, profile, blind=False, sides=16):
            verts, faces = batch
            n = axis.normalized()
            ref = Vector((0, 1, 0)) if abs(n.y) < .90 else Vector((1, 0, 0))
            u = n.cross(ref).normalized()
            v = n.cross(u)
            rays = [u*cos(tau*j/sides) + v*sin(tau*j/sides) for j in range(sides)]
            rings = []
            for along, radius in profile:
                base = center + n*along
                rings.append(list(range(len(verts), len(verts)+sides)))
                for ray in rays:
                    x, y, z = base + ray*radius
                    verts.append((s*(.355 + x*.001), -.057 + y*.001, .989 - z*.001))
            # Blind sockets terminate with a metal seat behind the cable end.
            if blind:
                faces.extend([rings[0][::-1], rings[-1]])
            else:
                rings.append(rings[0])
            for lo, hi in zip(rings, rings[1:]):
                faces.extend((lo[j-1], lo[j], hi[j], hi[j-1]) for j in range(sides))

        def gland(tip, previous, mouth, wire):
            # The ferrule follows the last leg of the original sensor line.
            # The bore stops 0.45 mm before its tip, concealing the cut end.
            tip = Vector(tip)
            n = Vector(previous) - tip
            h = mouth
            turn(ferrules, tip, n, [
                (-2.25, 2.30), (-1.30, 3.15), (h-2.28, 3.15),
                (h-1.84, 3.62), (h-.38, 3.62), (h, 3.22),
                (h, 2.40), (h-1.22, 2.40), (h-1.22, wire+.16),
                (.45, wire+.16)
            ], blind=True)
            # Short compression boot seated inside the rolled lip.
            turn(boots, tip, n, [
                (h-1.12, 2.51), (h+.14, 2.51), (h+.41, 2.86),
                (h+1.07, 2.86), (h+1.66, 2.28), (h+1.66, wire-.09),
                (h-1.12, wire-.09)
            ])

        # Same centres and axes as field/hand.py. Indexed in descending
        # order of the distance that each line runs beneath its dorsal skid.
        for y, x, z, mouth in ((-29, 10, 106, 10.65), (2, 12, 109, 9.70), (33, 9, 102, 9.20)):
            gland((x+13.2, y, z+22), (x+16.1, y, z+3), mouth, 1.65)
        gland((-23, -53, 113), (-19, -58, 103), 10.95, 1.60)

        def retain(centers, axis, radii, half_widths):
            # A pair of low-profile swaged shoulders bears on each journal.
            # Bore radius remains .257*r; the pin OD is 2*.507*r.
            for p, r, w in zip(centers, radii, half_widths):
                for end in (-1, 1):
                    turn(stops, Vector(p), Vector(axis)*end, [
                        (w+.46, .652*r), (w+.65, .704*r), (w+1.04, .704*r),
                        (w+1.56, .626*r), (w+1.56, .502*r),
                        (w+1.22, .460*r), (w+.46, .460*r)
                    ], sides=20)

        for y, track in ((-29, ((10, 106), (11, 153), (0, 189))),
                         (2, ((12, 109), (10, 159), (-5, 197))),
                         (33, ((9, 102), (5, 146), (-12, 180)))):
            retain([(x, y, z) for x, z in track], (0, 1, 0),
                   (13.4, 11.8, 10.2), (12.9, 11.7, 10.6))
        retain(((-3.5, -28, 61), (-15, -46, 95), (-27, -44, 124)),
               (.92, .06, .38), (14, 11.6, 9.7), (13.4, 11.6, 10.9))

        for (verts, faces), name, mat in (
            (ferrules, 'Sensor line sockets', 'alloy'),
            (boots, 'Sensor compression seals', 'rubber'),
            (stops, 'Hollow pin retainers', 'graphite')
        ):
            if s == 1:
                faces = [face[::-1] for face in faces]
            mesh(b, name, mat, verts, faces)
