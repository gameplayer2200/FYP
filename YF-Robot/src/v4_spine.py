"""Aft lumbar load cover. Invoke in the fitted 04 coordinates before livery."""


def build():
    # The casting seats against the keel foot and upper saddle. The waist
    # between them floats clear of the three existing dorsal shear shoes.
    b = 'waist'
    # Half of the outside contour and the corresponding clear aperture.
    # Each row is (outer x, z, bed y, inner x, z, throat y, return y), mm.
    # Keeping the two centre points unique avoids a weld along the centreline.
    rails = [
        ( 0, 1190, 58,  0, 1214, 66, 58),
        (43, 1190, 58, 28, 1214, 66, 58),
        (65, 1197, 58, 38, 1218, 68, 60),
        (71, 1208, 60, 42, 1225, 72, 65),
        (64, 1230, 66, 39, 1238, 75, 72),
        (60, 1254, 72, 36, 1255, 83, 81),
        (64, 1272, 76, 38, 1269, 85, 83),
        (76, 1295, 72, 42, 1284, 91, 89),
        (78, 1312, 68, 41, 1295, 90, 81),
        (66, 1327, 64, 34, 1302, 82, 70),
        (51, 1336, 58, 26, 1304, 80, 67),
        ( 0, 1336, 58,  0, 1304, 80, 67),
    ]
    path = rails + [(-x, z, y, -u, w, v, r)
                    for x, z, y, u, w, v, r in rails[-2:0:-1]]

    # Machine a narrow titanium land around the open window. The outer
    # shoulder rolls down to a dark return, thickest over the two seats.
    # The broad, slightly pitched face follows the angle of the backbone.
    def deck(z):
        return 81 + .20*(z-1190) - .56*max(0, z-1326)

    verts = []
    faces = []
    for x, z, bed, u, w, throat, seat in path:
        def point(t, inset=0., y=None):
            a, c = x+(u-x)*t, z+(w-z)*t
            h = deck(c)-inset if y is None else y
            return (a*.001, h*.001, c*.001)
        verts.extend((
            point(0, y=bed),
            point(0, 10),
            point(.22, 2),
            point(.34),
            point(.76),
            point(.90, 1.6),
            point(1, 4.8),
            point(1, y=throat),
            point(.46, y=seat),
        ))
    n = 9
    for i in range(len(path)):
        a, c = i*n, ((i+1) % len(path))*n
        for j in range(n):
            k = (j+1) % n
            faces.append((a+j, c+j, c+k, a+k))

    body = mesh(b, 'Lumbar casting', 'navy', verts, faces, .0011)
    # Slot 0 remains paint, slot 1 remains its bevel patina. Classify
    # the raw metal faces by their contour indices, independent of winding.
    slots = body.data.materials
    graphite = len(slots)
    slots.append(mat['graphite'])
    steel = len(slots)
    slots.append(mat['steel'])
    for face in body.data.polygons:
        spans = {i % n for i in face.vertices}
        if spans == {5, 6}:
            face.material_index = steel
        elif spans in ({0, 1}, {6, 7}, {7, 8}, {8, 0}):
            face.material_index = graphite

    # Two accessible centreline fasteners land on the flat part of the
    # casting above the saddle and keel. No fasteners pierce the old shoes.
    for z in (1203, 1318):
        bolt(b, 'Saddle keeper', (0, deck(z)*.001, z*.001),
             (0, 1, -.20), .0038)
