"""Metro duty records. Coordinates in millimetres before scaling to the existing
clipboard and stationery roots. Use after MetroReverse/hardparts.py.
DutyBoard and DutyBoardFar share a pivot and face -Z. Lay flat at pitch 90,
or pitch 14 with the board pivot 176 mm above the surface on DutyStand.
The stand pivot is 30 mm above the support. DutyLeaves sits directly on Y=0.
"""


def _station_records():
    steel = ('8b9ca1', 2)
    trim = ('b9c4be', 2)
    dark = ('26353c', 0)
    black = ('172329', 3)
    green = ('335b5e', 0)
    edge = ('527879', 0)
    copper = ('b97249', 7)
    paint = ('d18045', 0)
    card = ('a99270', 0)
    old = ('b9ae8d', 0)
    cream = ('d7cdb1', 0)
    mark = ('a44635', 0)
    pen = ('405155', 0)
    faded = ('867e68', 0)
    blue = ('35626d', 0)
    ivory = ('e0d7bb', 0)
    I = Matrix.Identity(3)
    top = Matrix.Rotation(pi/2, 3, 'X')
    scale = .001 / 101.02507
    origin = V((0, 0, 0))
    M = I

    def roll(a):
        return Matrix.Rotation(radians(a), 3, 'Z')

    def pos(p):
        return (origin + M @ V(p))*scale

    def rect(p, size, color, axis=I):
        box(pos(p), V(size)*scale, color, M @ axis)

    def pin(p, q, radius, color, n=10):
        tube(pos(p), pos(q), radius*scale, color, n)

    def line(p, q, w, color):
        beam(pos(p), pos(q), w*scale, w*scale, color)

    def skin(p, w, h, d, r, color, bevel=0, m=I):
        # Octagonal stock with a rolled edge, face to -Z.
        a, b = w/2, h/2
        rows = [(-d/2, bevel), (-d/2+bevel, 0), (d/2, 0)] if bevel else [(-d/2, 0), (d/2, 0)]
        points = []
        for z, k in rows:
            for u, v in ((a-r, b-k), (-a+r, b-k), (-a+k, b-r), (-a+k, -b+r),
                         (-a+r, -b+k), (a-r, -b+k), (a-k, -b+r), (a-k, b-r)):
                points.append(pos(V(p) + m @ V((u, v, z))))
        faces = [tuple(reversed(range(8))), tuple(range(len(points)-8, len(points)))]
        for j in range(0, len(points)-8, 8):
            for k in range(8):
                v, t = j+k, j+(k+1)%8
                faces.append((v, t, t+8, v+8))
        part(points, faces, color)

    def stencil(x, y, z, w, h, color, slope=0):
        # Flat ink strokes are single quads, independent of fonts and texture import.
        R = roll(slope)
        part([pos(V((x, y, z)) + R @ V((i*w/2, j*h/2, 0)))
              for i, j in ((-1,-1), (-1,1), (1,1), (1,-1))], [(0,1,2,3)], color)

    def seal(x, y, z, r):
        # A broken circular stamp with three rail ties.
        def xy(dx, dy, dz=0):
            return pos(V((x, y, z)) + roll(-17) @ V((dx*r, dy*r, dz)))
        for radius, width, count in ((1,.112,32), (.78,.042,26)):
            points = [xy(t*cos(2*pi*j/count), t*sin(2*pi*j/count))
                      for j in range(count) for t in (radius, radius-width)]
            faces = [(2*j, 2*j+1, 2*((j+1)%count)+1, 2*((j+1)%count))
                     for j in range(count) if j not in (1, count-9)]
            part(points, faces, mark)
        for s in (-1, 1):
            a = s*.26
            part([xy(a-.052,-.51), xy(a-.052,.51), xy(a+.052,.51), xy(a+.052,-.51)],
                 [(0,1,2,3)], mark)
        for k in (-.3, 0, .3):
            part([xy(-.48,k-.05), xy(-.48,k+.05), xy(.48,k+.05), xy(.48,k-.05)],
                 [(0,1,2,3)], mark)

    def timecode(x, y, z, h, color):
        # The station's recurring 03:15.
        for i, seg in enumerate(('abcdef', 'abcdg', 'bc', 'acdfg')):
            cx = x + ((i-1.5)*.72 + (-.09 if i<2 else .09))*h
            for j,(a,b,w,d) in enumerate(((0,.45,.45,.11),(.24,.24,.1,.36),(.24,-.24,.1,.36),
                                           (0,-.45,.45,.11),(-.24,-.24,.1,.36),(-.24,.24,.1,.36),(0,0,.45,.11))):
                if 'abcdefg'[j] in seg:
                    stencil(cx+a*h, y+b*h, z, w*h, d*h, color)
        for s in (-1, 1):
            stencil(x, y+s*h*.21, z, h*.12, h*.12, color)

    def script(x, y, z, width, color):
        # A fast pen signature. Vary stroke length and leave a long tail.
        points = [(0,.05),(.13,.6),(.07,-.31),(.29,.36),(.22,-.4),(.4,.1),
                  (.49,.27),(.45,-.17),(.61,.19),(.68,-.1),(.83,.06),(1,.14)]
        for (a,b),(c,d) in zip(points,points[1:]):
            dx, dy = (c-a)*width, (d-b)*width*.31
            stencil(x+(a+c)*width/2, y+(b+d)*width*.155, z, sqrt(dx*dx+dy*dy)+.42,
                    1.35, color, atan2(dy,dx)*180/pi)

    def spring(x):
        # A helical sleeve around the pivot bar.
        pts, faces = [], []
        for j in range(37):
            t = j*pi/5
            for k in range(5):
                u = 2*pi*k/5
                r = 5.75 + 1.12*cos(u)
                pts.append(pos((x+j*.36+1.12*sin(u), 148+r*cos(t), 4+r*sin(t))))
                if j:
                    i = j*5+k
                    a = j*5+(k+1)%5
                    faces.append((i-5,i,a,a-5))
        part(pts, faces, steel)

    for close in (True, False):
        layer('DutyBoard' if close else 'DutyBoardFar')
        # The face of the board lies at Z=14, back rests touch Z=40.
        skin((0,9,25), 226,338,19,15,green,3 if close else 0)
        skin((0,9,17), 220,332,7,13,edge,2 if close else 0)
        skin((0,9,15), 213,324,4,10,dark)
        for s in (-1,1):
            skin((0, s*125+8,35), 191,19,8,5,black)
            skin((0, s*125+8,39), 162,11,2,3,dark)
        # Dog-eared duplicate copies beneath the shift form.
        skin((-1,-7,12.5), 192,280,2.5,5,card,0,roll(-2))
        if close:
            skin((2,-8,10.5), 189,275,2,4,old,0,roll(1.6))
            skin((-4,-6,9), 187,276,1.5,3,ivory,0,roll(-1.3))
        skin((0,-7,8), 184,271,2,3,cream)
        for j, tone in enumerate((paint,blue,card)):
            skin((96,59-34*j,11), 20,28,2,3,tone)
            if close:
                for q in range(j+1):
                    stencil(99,63-34*j-q*4,9,7,1.6,black)
        # Printed ledger. Ink sits on the page, with a hand-marked approval over it.
        stencil(-29,90,6.65,104,22,blue)
        stencil(-69,90,6.3,7,15,cream)
        for j in range(3):
            stencil(-47,96-6*j,6.3,27-4*j,2.25,ivory)
        stencil(-8,90,6.3,37,6,cream)
        timecode(54,90,6.25,16,mark)
        stencil(0,71,6.5,163,2,pen)
        for k,w in enumerate((111,92,132)):
            stencil(-80+w*.5,61-6*k,6.55,w,2.2,pen if k==0 else faded)
        for j in range(6):
            y = 36-18*j
            stencil(0,y,6.45,162,1,blue)
            if j==5:
                break
            if j<4:
                stencil(-72,y-9,6.5,8,8,pen)
                stencil(-72,y-9,6.2,5,5,cream)
            if j<3:
                stencil(-72,y-9,5.9,11,2.5,mark,39)
            for x,w in ((-58, (45,53,39,59,32)[j]), (13, (15,23,13,22,20)[j])):
                stencil(x+w/2, y-9,6.55,w,2.5,pen)
            if close:
                stencil(58,y-9,6.45,13,3,faded)
        for x in (-81,-64,6,44,81):
            stencil(x,-9,6.5,1,90,blue)
        for k,w in enumerate((79,86,58)):
            stencil(-79+w/2,-67-6*k,6.5,w,2.15,pen if k!=2 else faded)
        stencil(-32,-114,6.6,96,1.4,blue)
        if close:
            script(-73,-104,6.14,75,blue)
            stencil(-36,-110,6.15,87,1.1,blue,7)
            # Raised corner revealing a darker sheet, folded back on itself.
            part([pos(p) for p in ((66,-142,6.65),(92,-116,6.65),(92,-142,6.65))],[(0,1,2)],old)
            part([pos(p) for p in ((66,-142,6.5),(67,-118,2.4),(92,-116,6.5))],[(0,1,2)],ivory)
        seal(48,-88,5.91,26)
        # Steel hinge, four-piece pressure shoe and double torsion springs.
        skin((0,147,10), 131,51,9,7,black,2)
        skin((0,148,6), 122,43,7,6,steel,1.6)
        pin((-71,148,4), (71,148,4), 4.5, dark,14 if close else 6)
        skin((0,119,4), 107,18,6,4,black,1)
        skin((0,121,1), 98,13,5,4,trim,1)
        for s in (-1,1):
            x = s*43
            pin((x,149,1), (x,125,1), 3,steel,10 if close else 5)
            pin((s*53,148,4), (s*64,148,4),7.4,copper,12 if close else 6)
            if close:
                spring(s*30-6.5)
                for y in (134,161):
                    pin((s*54,y,3), (s*54,y,.1),3.5,dark)
                    pin((s*54,y,.1), (s*54,y,-.8),1.8,trim,6)
        skin((0,160,1), 53,14,6,4,dark,1)
        for k in (-1,0,1):
            stencil(k*11,160,-2.2,5,9,paint,-25)
        # Enamel backing, label pocket, two clamps and buffer pads.
        skin((0,4,34.8),181,189,4,12,dark,1,rot(180))
        skin((0,35,36.8),139,79,3,8,green,1,rot(180))
        for j in (-1,0,1):
            rect((0,33+j*13,38.5),(100,5,1.5),edge)
        if close:
            skin((0,-49,37),110,38,3,5,card,1,rot(180))
            for k in range(18):
                rect((-44+5*k,-49,38.8), (1.5 if k%3==0 else 3,17+3*(k%4),.9),black)
            for x in (-94,94):
                for y in (-91,91):
                    pin((x,y,34),(x,y,37),4.5,steel,10)
                    pin((x,y,37),(x,y,38),2,black,6)

    # A cold blue, perforated arrival register for the desk. Fourth shift,
    # day 41. The empty arrival field is circled in the fourth row.
    paper = ('afc9c9', 0)
    copy = ('839d9f', 0)
    navy = ('273f50', 0)
    faded_blue = ('718d94', 0)
    red_ink = ('ae3729', 0)

    def number(x, y, z, h, value, color):
        cells = ('abcdef','bc','abdeg','abcdg','bcfg','acdfg','acdefg','abc','abcdefg','abcdfg')
        for i, digit in enumerate(value):
            cx = x + .73*h*(i-(len(value)-1)/2)
            for j,(u,v,a,b) in enumerate(((0,.44,.47,.12),(.25,.225,.13,.355),(.25,-.225,.13,.355),
                                           (0,-.44,.47,.12),(-.25,-.225,.13,.355),(-.25,.225,.13,.355),(0,0,.47,.12))):
                if 'abcdefg'[j] in cells[int(digit)]:
                    stencil(cx+u*h, y+v*h, z, a*h, b*h, color)

    def pencil_ring(x, y, a, b, angle, start, sweep, width):
        pts = []
        n = 36
        for j in range(n+1):
            t = radians(start+sweep*j/n)
            drift = .6*sin(t*3)+.3*cos(t*7)
            for d in (0,width):
                pts.append(pos(V((x,y,7.75)) + roll(angle) @ V(((a+drift-d)*cos(t),
                                                               (b+drift-d)*sin(t),0))))
        part(pts,[(i,i+1,i+3,i+2) for i in range(0,2*n,2)],red_ink)

    for close in (True,False):
        layer('DutyLedger' if close else 'DutyLedgerFar')
        skin((0,9,34),226,338,12,9,navy,2 if close else 0)
        skin((0,9,27),222,333,6,7,card,1 if close else 0)
        skin((2,10,22),210,318,8,4,old)
        skin((4,9,17),205,311,5,4,copy)
        skin((4,8,14.5),199,307,3,4,cream,0,roll(.8))
        skin((5,9,11.5),196,303,3.5,3,paper)
        # Sewn spine and four wire fasteners with punched eyelets.
        skin((-103,9,20),18,334,23,4,dark,2)
        for k in (-1,1):
            skin((-104,9+k*128,17),18,25,22,3,copper,1)
        for y in (-110,-49,62,123):
            pin((-82,y,10),(-82,y,8.7),6.1,navy,12 if close else 6)
            pin((-82,y,8.7),(-82,y,8.1),4.6,black,10 if close else 5)
            if close:
                pin((-103,y,10),(-103,y,2),3,copper)
                pin((-103,y,2),(-98,y,-1),2.4,trim)
                pin((-98,y,-1),(-87,y,-1),2.4,trim)
                pin((-87,y,-1),(-82,y,2),2.4,trim)
                pin((-82,y,2),(-82,y,10),2.4,trim)
            else:
                skin((-93,y,3.4),26,5.2,13.6,1.5,steel)
        # The perforated feed strip is separate from the printed columns.
        stencil(-72,9,9.2,1.2,296,faded_blue)
        for j in range(17):
            if j in (1,5,11,15):
                continue
            y = -128+17*j
            stencil(-82,y,9.1,6.5,5.5,navy)
        # Shift number on a clipped header. The ticket stub folds down at the corner.
        stencil(-40,128,9.3,50,41,navy)
        number(-40,128,8.9,27,'04',ivory)
        stencil(17,139,9.2,46,6,navy)
        stencil(13,129,9.2,38,3,blue)
        stencil(15,122,9.2,42,3,blue)
        stencil(40,111,9.2,91,2,navy)
        number(57,131,8.95,16,'41',blue)
        part([pos(p) for p in ((73,160,9.1),(103,160,9.1),(103,130,9.1))],[(0,1,2)],card)
        part([pos(p) for p in ((73,160,8.9),(103,130,8.9),(75,133,3.5))],[(0,1,2)],ivory)
        # Paired outbound and inbound fields. Last arrival left conspicuously blank.
        stencil(14,87,9.3,158,18,blue)
        for x in (-54,-24,20,69):
            stencil(x,87,8.9,10 if x==-54 else 23,3,ivory)
        for j in range(8):
            y=78-j*19
            stencil(14,y,9.15,158,1.1,blue)
            if j==7:
                break
            if j%2==0:
                stencil(14,y-9.5,9.35,157,17.5,copy)
            if close:
                number(-54,y-9.5,8.83,9,str(j+1),navy)
            else:
                stencil(-54,y-9.5,8.83,5,5,navy)
            for x,w in ((-38,(22,30,17,28,24,14,25)[j]), (3,(24,27,18,22,29,20,27)[j])):
                stencil(x+w*.5,y-9.5,8.85,w,2.8,pen)
            if j!=3:
                stencil(68,y-9.5,8.85,16+(j%3)*4,2.5,pen)
                if close:
                    stencil(84,y-9.5,8.84,4,4,pen)
        for x in (-65,-44,-3,42,93):
            stencil(x,11.5,9.1,1.15,133,blue)
        pencil_ring(67,12,28,13,-8,25,378,2.65)
        if close:
            pencil_ring(65,13,29,12,-13,165,162,1.15)
            stencil(77,-7,7.8,22,2.1,red_ink,-29)
        # Twin inspector bars, carbon-copy tear line and slanted rectangular chop.
        for j,w in enumerate((71,56,66)):
            stencil(-64+w/2,-70-j*7,9.15,w,2.6,navy)
        if close:
            script(-61,-105,8.7,61,pen)
        for i in range(18):
            stencil(-61+i*8.75,-126,9.1,5,1.3,pen)
        for y in (-1,1):
            stencil(53-4*y,-92+17*y,8.65,65,3.5,red_ink,13)
        for x in (-1,1):
            stencil(53+30.5*x,-92+7*x,8.65,34,3.5,red_ink,103)
        for i in range(4):
            stencil(35+i*12,-96+i*2.8,8.65,6.4,17,red_ink,-13)
        # Two folded brass corner caps keep the register flat at the table edge.
        for y in (-146,164):
            skin((100,y,25),24,25,17,4,copper,1)
            pin((106,y,18),(106,y,14.8),3.1,black,8)

    # The easel is independent of the clipboard's LOD. Its anchor is 30 mm
    # above the carrying surface, board centre a further 146 mm up the same axis.
    layer('DutyStand')
    skin((0,-24,39),216,162,12,15,black,3,top)
    skin((0,-17,39),209,155,10,13,green,2,top)
    skin((0,-8,-36),197,15,28,4,steel,3,top)
    skin((0,-4,-43),177,22,8,5,dark,2)
    skin((0,-12,94),169,35,12,7,dark,2,top)
    for s in (-1,1):
        x = 69*s
        line((x,-8,96),(x,155,39),14,steel)
        line((x,-11,20),(x,68,69.5),9,dark)
        pin((x-15,153,39),(x+15,153,39),10,dark)
        pin((x+15,153,39),(x+17,153,39),6,copper)
        pin((x-14,-5,94),(x+14,-5,94),8,copper)
        rect((x,-3,-47),(17,7,3),paint)

    # Loose last-train folios: no clipboard or emissive parts. Different torn
    # silhouettes, desaturated old copies and a stray counterfoil at the edge.
    layer('DutyLeaves')
    scale = .001 / .355
    for j, (x,z,w,h,a,level) in enumerate(((-99,20,159,220,-12,1.25),
                                           (86,38,152,208,14,2.55),
                                           (4,-29,145,203,-5,4.0),
                                           (143,-77,77,105,28,5.9))):
        origin = V((x,level,z))
        M = top @ roll(a)
        u,v = w*.5,h*.5
        # A fan around the middle avoids triangles spanning the torn lower edge.
        outline = [(-u+.9,-v+5),(-u,v-4),(-u+4,v),(u-4,v),(u,v-4),
                   (u,-v+19),(u-9,-v+11),(u-16,-v+16),(u-25,-v+4),
                   (.37*u,-v+7),(.23*u,-v+3),(.17*u,-v+10),(.1*u,-v+3),
                   (-.31*u,-v),(-.47*u,-v+5),(-.52*u,-v+1)]
        corners = [pos((a,b,0)) for a,b in outline] + [pos((0,0,0))]
        n = len(outline)
        part(corners,[(n,i,(i+1)%n) for i in range(n)],(old,card,cream,ivory)[j])
        if j==3:
            stencil(0,31,-.3,62,5,mark)
            timecode(0,10,-.32,14,pen)
            for i in range(9):
                stencil(-25+6*i,-16,-.34,3 if i%3 else 1.4,18,pen)
            continue
        stencil(0,v-23,-.32,w-26,14,blue)
        for i in range(3):
            stencil(-u+26+i*10,v-23,-.57,5,8,ivory,-18)
        stencil(19,v-23,-.54,w*.33,3,cream)
        for i in range(9):
            y = v-43-i*12
            stencil(0,y,-.3,w-29,1.1,faded)
            width = (w-40)*(.32+((i*13+j)%9)*.061)
            stencil(-u+16+width/2,y-5,-.32,width,1.7,pen)
        if j!=1:
            seal(31,-v+45,-.6,17)
        if j==2:
            script(-u+18,-v+43,-.56,57,blue)
            stencil(-u+47,-v+35,-.57,60,1.2,blue,3)
        part([pos(p) for p in ((u-25,-v+4,-.34),(u-22,-v+28,-5.7),(u,-v+19,-.34))],
             [(0,1,2)],ivory)
    # Grounded lower sheet edges visible between the loose pages.
    origin = V((-99,.4,20))
    M = top @ roll(-12)
    skin((0,7,0),155,197,.8,4,card)
    origin = V((86,1,38))
    M = top @ roll(14)
    skin((0,10,0),146,181,2,4,old)


_station_records()
