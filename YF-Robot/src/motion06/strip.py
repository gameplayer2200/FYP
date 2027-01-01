"""Temporary YF motion reference. Blender metres, forward -Y, deck at z=0."""
from contextlib import contextmanager


# Blender linear viewport colours. One opaque mesh with inset colour breaks.
_COLORS = {
    'deck': (.038, .054, .067), 'rim': (.065, .087, .104),
    'groove': (.017, .025, .032), 'edge': (.087, .113, .130),
    'wall': (.031, .043, .052), 'half': (.120, .152, .170),
    'metre': (.185, .226, .236), 'cyan': (.042, .287, .305),
}


def _sections():
    # Clockwise X/Z profile. Both sides turn under the bottom lip.
    cuts = [.514, .567, .637, .651, .679, .692, .700, .711, .720]
    side = [(.720, -.003), (.720, -.013), (.720, -.019), (.714, -.025)]
    ring = [(x, 0.) for x in [-x for x in reversed(cuts)] + cuts]
    ring += side + [(-x, z) for x, z in reversed(side)]
    stops = {-6., 4.}
    for i in range(-12, 9):
        for d in ((.0035,) if i % 2 else (.005, .011)):
            for y in (i/2 - d, i/2 + d):
                if -6. < y < 4.:
                    stops.add(y)
    return ring, sorted(stops)


def _finish(x, y, z):
    # Marks are shared edges of the deck, so none overlap the contact plane.
    x = abs(x)
    metre = abs(y - round(y)) < .011
    half = abs(y - round(y*2)*.5) < .0035
    if z < 0:
        if z >= -.003:
            return 'edge'
        if z >= -.013 and (metre or half):
            return 'cyan' if metre else 'half'
        return 'wall' if z >= -.019 else 'groove'
    if x >= .711:
        return 'edge'
    if .692 <= x < .700:
        return 'groove'
    if metre and .651 <= x < .679:
        return 'cyan'
    if .514 <= x < .637 and abs(y - round(y)) < .005:
        return 'metre'
    if .567 <= x < .637 and half:
        return 'half'
    if x >= .637 or y < -5.989 or y > 3.989:
        return 'rim'
    return 'deck'


@contextmanager
def strip(sc):
    """Temporarily link one neutral 1.44 × 10 m gauge. No camera or scene changes."""
    import bpy

    ring, ys = _sections()
    n = len(ring)
    verts = [(x, y, z) for y in ys for x, z in ring]
    faces = [tuple(reversed(range(n))), tuple(range(len(verts)-n, len(verts)))]
    slots = {name: i for i, name in enumerate(_COLORS)}
    indices = [slots['wall'], slots['wall']]
    for j, (y0, y1) in enumerate(zip(ys, ys[1:])):
        for i, (x0, z0) in enumerate(ring):
            k = (i+1) % n
            x1, z1 = ring[k]
            a, b = j*n+i, j*n+k
            faces.append((a, b, b+n, a+n))
            indices.append(slots[_finish((x0+x1)/2, (y0+y1)/2, (z0+z1)/2)])

    label = 'Motion review · metre strip'
    mesh = bpy.data.meshes.new(label)
    obj, materials = None, []
    try:
        mesh.from_pydata(verts, [], faces)
        for name, rgb in _COLORS.items():
            mat = bpy.data.materials.new(label+' · '+name)
            materials.append(mat)
            mat.diffuse_color = (*rgb, 1.)
            mat.roughness = .84
            mesh.materials.append(mat)
        mesh.polygons.foreach_set('material_index', indices)
        mesh.update()
        obj = bpy.data.objects.new(label, mesh)
        obj.hide_select = True
        obj.hide_render = True
        sc.collection.objects.link(obj)
        yield obj
    finally:
        # Never search or delete by name, even when nested or interrupted.
        if obj is not None:
            bpy.data.objects.remove(obj, do_unlink=True)
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
        for mat in materials:
            if mat.users == 0:
                bpy.data.materials.remove(mat)
