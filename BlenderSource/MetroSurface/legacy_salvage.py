"""Broken station clock and fallen camera, for retrofit.py / hardparts.
All dimensions are mm before the two existing pickup-root scales. No FBX rig.
"""


def _salvage():
    ink, rubber = ('0c151c', 3), ('1b292d', 3)
    dark, iron, steel, alloy = '303f46', ('51616a', 2), ('829092', 2), ('afbfbe', 2)
    copper, brass, oxide = ('af693c', 7), ('c19b65', 7), '813d2c'
    teal, marine, cream, bone = '337475', '1c414a', 'cecbb4', 'a0a18e'
    tangerine, glass, ice = 'df6631', ('153945', 4), ('8ed3cb', 6)
    I = rot()

    def tilt(a):
        return Matrix.Rotation(radians(a), 3, 'X')

    def roll(a):
        return Matrix.Rotation(radians(a), 3, 'Z')

    def point(p):
        return (anchor + basis @ V(p)) * unit

    def slab(p, size, c, R=I):
        box(point(p), V(size)*unit, c, basis @ R)

    def rod(p, q, radius, c, sides=8):
        tube(point(p), point(q), radius*unit, c, sides)

    def stroke(p, q, w, color):
        # Applied ink and hairline fractures on the face, without sidewalls.
        a, b = V(p), V(q)
        v = V((a.y-b.y, b.x-a.x, 0)).normalized()*(w*.5)
        part([point(t) for t in (a-v, b-v, b+v, a+v)], [(0,1,2,3)], color)

    def profile(p, rows, c, n, R=I, cap=True, dent=False):
        # A lathed part or octagonal presswork, with Z towards the lens.
        verts, faces = [], []
        for k, row in enumerate(rows):
            z = row[0]
            if len(row) == 2:
                r = row[1]
                ring = []
                for j in range(n):
                    t = 2*pi*j/n
                    # Impact on the ten o'clock edge, in both LODs.
                    d = min(1, abs(t-.63)*4.4) if dent else 1
                    ring.append(((r-9*(1-d))*cos(t), (r-9*(1-d))*sin(t)))
            else:
                a,b,f = row[1:]
                ring = [(a-f,-b),(a,-b+f),(a,b-f),(a-f,b),(-a+f,b),(-a,b-f),(-a,-b+f),(-a+f,-b)]
            verts.extend(point(V(p)+R@V((x,y,z))) for x,y in ring)
            if k:
                for j in range(n):
                    a,b = (k-1)*n+j, (k-1)*n+(j+1)%n
                    faces.append((a,b,b+n,a+n))
        if cap:
            faces.extend((tuple(range(n-1,-1,-1)),tuple(range(len(verts)-n,len(verts)))))
        part(verts,faces,c)

    for near in (True,False):
        layer("ScrapClock" if near else "ScrapClockFar")
        unit = .001/1.3104889
        basis = tilt(-51)
        # Contact at the bottom rear lip. Platform is 30 mm below this root.
        yc = 208*cos(radians(51)) + 32*sin(radians(51)) - 30
        anchor = V((0,yc,30))
        n = 40 if near else 16
        zero = (0,0,0)
        profile(zero, [(-38,194),(-32,208),(9,208),(18,203)] if near else
                [(-32,208),(18,203)], teal,n,dent=True)
        profile(zero, [(17,190),(21,185)], ('c0c7b0', 6),n)
        profile(zero, [(16,203),(25,203),(29,198),(29,190),(25,187),(18,187)]
                if near else [(16,203),(26,200),(25,187)], iron,n,cap=False,dent=True)
        if near:
            profile(zero, [(25,188),(26,185),(22,182),(20,182)], brass,n,cap=False)
            profile(zero, [(-26,209),(-20,209)],rubber,n,cap=False,dent=True)
            profile(zero, [(4,209),(9,209)],steel,n,cap=False,dent=True)
        else:
            profile(zero, [(25,188),(20,182)], brass,n,cap=False)
        for i in range(60 if near else 12):
            a = 6*i if near else 30*i
            u = V((-sin(radians(a)),cos(radians(a)),0))
            major = a%30 == 0
            stroke(u*(142 if major else 162) + Z*21.55, u*175 + Z*21.55,
                   13 if major else 3.8, tangerine if a==90 else ink)
        if near:
            # The larger wall dial repeats the type on the platform clocks.
            bars = ((-1,2,1,2),(1,2,1,0),(1,0,1,-2),(1,-2,-1,-2),
                    (-1,-2,-1,0),(-1,0,-1,2),(-1,0,1,0))
            for x,y,i in ((16,119,1),(-14,119,2),(-116,0,3),(0,-119,6),(116,0,9)):
                for j in {1:(1,2),2:(0,1,6,4,3),3:(0,1,2,3,6),
                          6:(0,5,4,3,2,6),9:(0,1,2,3,5,6)}[i]:
                    a,b,c,d = bars[j]
                    stroke((x-10*a,y+9*b,21.65),(x-10*c,y+9*d,21.65),4.5,marine)
            # Shattered glass radiates from one buckled sector of the rim.
            cracks = [[(154,99),(128,74),(80,69),(65,37),(42,28),(29,2)],
                      [(128,74),(114,40),(132,11),(111,-66),(77,-77),(72,-122)],
                      [(80,69),(58,103),(61,122),(36,158)],
                      [(111,-66),(130,-88),(128,-119)],[(132,11),(152,-6),(172,-5)]]
            for path in cracks:
                for j, ((x,y),(u,v)) in enumerate(zip(path,path[1:])):
                    stroke((x,y,22.5),(u,v,22.5),3.5-j*.48, dark)
                    stroke((x+1.6,y,22.6),(u+1.6,v,22.6),1, ('e9e6c9',6))
            for a in (31,37,43,212,216,278):
                R = roll(a)
                slab(R @ V((193,0,29.5)), (9,13,2), oxide if a%2 else copper,R)
            for a in (0,60,120,180,240,300):
                p = roll(a) @ V((194,0,0))
                rod(p+28*Z,p+31*Z,4.4,ink,8)
            for s in (-1,1):
                stroke((7*s,-67,21.6),(35*s,-67,21.6),4,teal)
        # Clockwise in the observer's view (+Z towards the observer).
        for a,l,w,z,c in ((97.5,93,16,26,ink),(90,155,9,31,marine)):
            R = roll(a)
            slab(R@V((0,(l-18)/2,z)), (w,l+18,4),c,R)
            slab(R@V((0,l-18,z+2.2)), (w*.71,31,1),brass if l<100 else tangerine,R)
        profile(zero,[(22,15),(34,15),(37,10)] if near else [(22,14),(36,14)],brass,16 if near else 8)
        if near:
            rod((0,0,36),(0,0,38),6,ink)
        # The broken back bracket props up the otherwise unsupported rim.
        anchor, basis = V((0,-30,0)), I
        slab((0,4,-79),(103,8,59),iron)
        for s in (-1,1):
            beam(point((s*36,6,-79)),point((s*36,137,6)),13*unit,10*unit,steel)
            if near:
                rod((s*36,6,-94),(s*36,10,-94),5,ink)
        layer("ScrapCamera" if near else "ScrapCameraFar")
        unit = .001/.6501986
        basis = rot(180) @ tilt(-15)
        yc = 53*cos(radians(15)) + 103*sin(radians(15))
        anchor = V((0,yc,-14))
        n = 28 if near else 12
        # Fractured steel yoke, cast waterproof box and black rubber gasket.
        profile(zero,[(-103,63,53,12),(76,63,53,12),(82,59,49,11)],cream,8)
        profile(zero,[(81,59,49,10),(86,59,49,10),(89,56,46,9)],marine,8)
        profile(zero,[(-113,57,44,11),(-103,61,49,12)],iron,8)
        # Sheet-metal hood curls down at each side. The snapped corner
        # deliberately stops short of the edge on the left of the lens.
        for s in (-1,1):
            z = 132 if s < 0 else 111
            slab((s*67,41,(z-106)/2),(5,38,z+106),teal)
            slab((s*61,58,(z-106)/2),(5,17,z+106),teal,roll(s*42))
            if near:
                slab((s*69,29,(z-106)/2),(4,5,z+105),bone)
                slab((s*69,39,69),(4,10,47),marine)
                for j in (-82,88):
                    rod((s*68,46,j),(s*72,46,j),5,iron)
                for j in range(6):
                    slab((s*63,3,15+j*8),(2,23,4),ink,tilt(18))
                for j in range(3):
                    slab((s*63,-27,38+j*11),(2,12,5),tangerine,tilt(-22))
        slab((0,64,13),(116,5,238),teal)
        slab((0,58,-11),(91,12,158),iron)
        # Telescopic lens with a brushed collar, fluted adjuster and blue glass.
        front = (-9,-1,0)
        profile(front,[(88,43),(97,43),(101,39),(119,39),(124,34)] if near else
                [(88,43),(124,34)], rubber,n)
        if near:
            profile(front,[(94,44),(97,44),(99,42)],steel,n,cap=False)
            profile(front,[(118,40),(122,38),(125,34),(125,30)],brass,n,cap=False)
            for k in range(24):
                R = roll(k*15)
                slab(V(front)+R@V((39,0,108)), (3,4,15),iron,R)
        else:
            profile(front,[(119,38),(125,31)],brass,n,cap=False)
        profile(front,[(123,29),(126,28),(130,22),(132,13)] if near else
                [(123,29),(129,26)],glass,n)
        if near:
            profile(front,[(131,15),(133,11)], ('091f2c',4),20)
            rod((1,10,130),(1,10,133),4.8,ice,10)
            rod((-15,-12,130),(-15,-12,132),2.1,alloy,8)
            for j in (-24,-8,8,24):
                rod((42,j,88),(42,j,93),6,ink,10)
                rod((42,j,92),(42,j,94),4,oxide if j==24 else steel,8)
            for s in (-1,1):
                for h in (-1,1):
                    rod((s*46,h*39,87),(s*46,h*39,91),3.5,steel)
        # Rear connector and sheared mounting ears are visible from above.
        profile((0,5,0),[(-143,11),(-135,11),(-134,17),(-112,17)],rubber,10)
        for s in (-1,1):
            R = rot(90*s)
            q = (0,-8,-38)
            profile(q,[(62,27),(70,27),(73,22)],iron,16 if near else 8,R)
            profile(q,[(72,14),(78,12)],copper,8,R)
            if near:
                slab((s*78,-8,-38),(2,4,16),ink,tilt(-27))
                for j in (-34,34):
                    rod((s*40,j,-112),(s*40,j,-116),4,steel)
        if near:
            for x in (-37,37):
                slab((x,67,-4),(8,3,162),marine)
            for i in range(4):
                slab((16-i*8,67.3,67),(4,2,37),bone,rot(-32))
            for j in range(3):
                slab((9-j*6,67.4,-85),(3,2,17),oxide,rot(31))
            for j in range(4):
                slab((24-j*16,-21,-114),(9,11,3),ink)
        # Frame torn off its mounting plate. Rolled cable with stripped cores.
        anchor, basis = V((0,0,0)), rot(180)
        slab((0,5,1),(105,10,86),iron)
        slab((0,11,1),(85,6,65),rubber)
        for s in (-1,1):
            beam(point((s*47,5,10)),point((s*68,60,-22)),10*unit,17*unit,iron)
            if near:
                rod((s*39,9,-26),(s*39,13,-26),5,brass)
        cable = [(0,46,-122),(0,19,-142),(29,7,-158),(51,7,-149)]
        for p,q in zip(cable,cable[1:]):
            rod(p,q,6.5,rubber,8 if near else 5)
        if near:
            for j,c in enumerate((teal,tangerine,ink)):
                x = 76+j*5
                rod((48,8,-149),(x,5,-149+j*8),2.6,c,6)
                rod((x,5,-149+j*8),(x+8,4,-146+j*10),1.8,copper,5)


_salvage()
