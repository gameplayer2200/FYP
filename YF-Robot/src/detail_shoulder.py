"""Left lifting clevis. Install with part='trim' before retrofit.resize()."""
def build():
    import math as M
    b = side('upper', 1)
    # mm, relative to the pitch spindle in height. The 'trim' group receives OUT
    # and SHORT only. These seats follow the already flared skin and outboard skid.
    def pt(x, y, h):
        return (x*.001, y*.001, 1.637+h*.001)

    def seat(name, a, c, profile):
        loft(b, name, 'steel', [[pt(x,y,z) for y,z in profile]
                                for x in (a,c)], .0008)

    def cheek(name, a, c, front, heel):
        # Extrude the two legs off sectors of a bored eye. The upper boss and
        # both legs are one solid with a real clearance bore, no face overlays.
        n = 32
        outline = []
        for radius in (7.55,14):
            for i in range(n):
                t = i*M.tau/n
                outline.append((-56+radius*M.cos(t),115+radius*M.sin(t)))
        caps, border = [], []
        for i in range(n):
            j = (i+1)%n
            caps.append((i,n+i,n+j,j))
            border.append((j,i))
            if i<18 or 26<=i<28:
                border.append((n+i,n+j))
        for start,stop,leg in ((18,26,front),(28,32,heel)):
            path = [n+start] + list(range(len(outline),len(outline)+len(leg))) + [n+stop%n]
            outline.extend(leg)
            caps.append(path + [n+i for i in range(stop-1,start,-1)])
            border.extend(zip(path,path[1:]))
        count=len(outline)
        xyz=[pt(x,y,z) for x in (a,c) for y,z in outline]
        faces=[tuple(reversed(f)) for f in caps]
        faces.extend(tuple(count+i for i in f) for f in caps)
        faces.extend((i,j,j+count,i+count) for i,j in border)
        mesh(b,name,'navy',xyz,faces,.00105)

    # The outer cheek picks up the replaceable skid at two separated lands.
    cheek('Lift saddle / outer',407.1,415.1,
          [(-69,88),(-65,56),(-59,48),(-49,49),(-43,57),(-44,70),(-51,85)],
          [(20,69),(32,68),(39,78),(36,88),(18,96)])
    for y,h in ((-54,58),(26,79)):
        rod(b,'Skid dowel','steel',pt(402,y,h),pt(416,y,h),.007,.0006,seg=12)
        bolt(b,'Saddle retainer',pt(416,y,h),(1,0,0),.0041)
    # Inboard foot follows the inclined cover. The small heel beds on the crown.
    seat('Saddle / slant key',355,370,
         [(-82,46),(-55,79),(-54,85),(-62,79),(-82,55)])
    seat('Saddle / deck key',355,370,
         [(-40,96),(-8,98),(-9,102),(-38,101)])
    cheek('Lift saddle / inner',358,367,
          [(-81,74),(-82,61),(-79,54),(-62,74),(-55,85)],
          [(-37,98),(-10,99),(-13,104),(-30,112)])

    # Cross pin, replaceable roller and retaining washers. Clear width 35 mm.
    def pin(x):
        return pt(x,-56,115)
    rod(b,'Lift pin','steel',pin(355),pin(418),.00725,.00045,seg=32)
    tube(b,'Load roller','alloy',pin(369.5),pin(404.5),.0089,.00735,.00035,seg=40)
    for a,c in ((367,369.2),(404.9,407.1)):
        tube(b,'Thrust washer','graphite',pin(a),pin(c),.010,.00735,.0003,seg=32)
    tube(b,'Pin head','steel',pin(355.2),pin(358),.0107,.00715,.0004,seg=16)
    tube(b,'Pin keeper','steel',pin(415.1),pin(418.2),.0107,.00715,.0004,seg=8)
    bolt(b,'Keeper screw',pin(418),(1,0,0),.0046)

