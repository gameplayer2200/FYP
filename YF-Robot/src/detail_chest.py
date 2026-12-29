"""Fitted YF chest pivot, invoked in the carrier pass after resize()."""


def refine_chest():
    """Machine the fitted pin and load saddle, then seat the two retaining ears."""
    import math as m
    assert sc == bpy.context.scene and sc.get('YF_id') == '01a2c21e'
    assert module == 'carrier' and not bpy.app.is_job_running('RENDER')
    pivot = 1.417 - SHORT
    chest, waist = 'chest', 'waist'

    def pt(x, y=0, h=0):
        return x*.001, y*.001, pivot+h*.001

    def old(b, label, count=1):
        stem = 'YF ' + b + ' • ' + label
        matches = [o for o in sc.objects if o.get('part') == b
                   and o.get('link') == b and
                   (o.name == stem or o.name.startswith(stem+'.'))]
        if len(matches) != count:
            raise RuntimeError('Unexpected fitted pivot set: ' + stem)
        for o in matches:
            assert o.type == 'MESH' and o.parent is None and o.data.users == 1
            assert len(o.users_scene) == 1 and o.users_scene[0] == sc
        return sorted(matches, key=lambda o: o.data.vertices[0].co.x)

    pin = old(chest, 'Saddle journal')[0]
    cradle = old(waist, 'Pitch bearing saddle')[0]
    caps = old(waist, 'Pitch keeper / socket', 2)
    keys = old(waist, 'Pitch keeper / hex', 2)
    assert abs(min(v.co.z for v in pin.data.vertices) - (pivot-.020)) < .0001
    assert abs(max(v.co.z for v in cradle.data.vertices) - (pivot-.01422)) < .001

    # Transfer only the new geometry. Keep object identities, ownership and
    # rig tags for the existing joint and fasteners. No changes to other links.
    def remachine(original, tool):
        try:
            assert tool.get('link') == original.get('link')
            original.data = tool.data
            original['finish'] = tool['finish']
            for mod in original.modifiers:
                if mod.type == 'BEVEL':
                    cutter = next(q for q in tool.modifiers if q.type == 'BEVEL')
                    mod.width = cutter.width
                    mod.material = cutter.material
        finally:
            bpy.data.objects.remove(tool, do_unlink=True)

    # All profiles below are measured from the already-shortened chest pivot.
    # The drum enters both original bored end bushes by 1 mm. Its 23.4 mm
    # radius overlaps the spread foot (h=17) across the full upper contact.
    remachine(pin, rod(chest, 'Journal blank', 'graphite',
                       pt(-82), pt(82), .0234, .00095, seg=64))

    def arc(r, limit, segments=24):
        return [(r*m.sin(a), -r*m.cos(a)) for a in
                (m.radians(limit*(2*i/segments - 1)) for i in range(segments+1))]

    def row(x, profile):
        return [pt(x, y, h) for y, h in profile]

    # X rotation does not alter the journal envelope. A gradually wider
    # race also clears the small gait roll and yaw at the ends of the pin.
    def race(x):
        return 25.4 + .092*abs(x)

    def bolster(x):
        lip = arc(race(x), 50)
        return row(x, [(-24,-51),(-31,-45),(-31,-32),(-28,-25)] +
                   lip + [(28,-25),(31,-32),(31,-45),(24,-51)])

    remachine(cradle, loft(waist, 'Bolster blank', 'navy',
                           [bolster(x) for x in (-72,-44,-21,0,21,44,72)], .00115))

    for s in (-1, 1):
        def cheek(x, bevel):
            # The two flared shoulders step into the upper lumbar casting.
            # Top outside corners stay below the rotating spread foot.
            f = 42 - bevel
            h = -9.5 - bevel*.35
            return row(s*x, [(-23,-50),(-f+5,-44),(-f,-35),
                              (-f,-20),(-f+4,h)] +
                       arc(race(x)+2.0, 69) +
                       [(f-4,h),(f,-20),(f,-35),(f-5,-44),(23,-50)])
        loft(waist, 'Pitch bearing ear', 'blue',
             [cheek(x, d) for x,d in ((46,3),(51,0),(76,0),(82,3.5))],
             .00145)

        def liner(x):
            # This is an open machined shell, fitted from above. The lower
            # face has a 0.25 mm bedding allowance into the painted casting.
            return row(s*x, arc(race(x), 69) + arc(race(x)+2.25, 69)[::-1])
        loft(waist, 'Split bearing shell', 'steel',
             [liner(x) for x in (45.5, 64, 82.65)], .00043)

        # Existing waist fasteners are re-seated on the new outer ear faces.
        # Their old positions would be buried in the broader saddle.
        k = 0 if s < 0 else 1
        def screw_blank(name, material, a, c, r, fillet, n):
            return rod(waist, name, material, pt(s*a,0,-41),
                       pt(s*c,0,-41), r*.001, fillet*.001, seg=n)
        remachine(caps[k], screw_blank('Keeper blank', 'steel',
                                       81.2,83.15,4.3,.34,16))
        remachine(keys[k], screw_blank('Drive blank', 'black',
                                       83.05,83.34,2.1,0,6))

        # Two rotating webs take the torque from the foot to the barrel.
        # Their chamfered roots are inset from the stationary cheeks.
        web = [(-33,22),(-33,16),(-27,6),(-21,1),
               (21,1),(27,6),(33,16),(33,22)]
        a, c = sorted((s*.027, s*.038))
        plate(chest, 'Journal drive lug', 'navy',
              [(y*.001,pivot+h*.001) for y,h in web], 'X', a,c,.0013)
        tube(chest, 'Journal wiper', 'rubber', pt(s*29),pt(s*39),
             .02445,.0229,.00048,seg=56)
        tube(chest, 'Journal cinch', 'steel', pt(s*37.3),pt(s*40.2),
             .0248,.0232,.00032,seg=56)
        # Silver capture lips leave each original recessed end screw readable.
        tube(chest, 'Journal end land', 'graphite', pt(s*81.6),pt(s*88.8),
             .0235,.0195,.00065,seg=48)
        tube(chest, 'Journal lock ring', 'steel', pt(s*88.5),pt(s*90.1),
             .0217,.01955,.00032,seg=48)
    return 20
