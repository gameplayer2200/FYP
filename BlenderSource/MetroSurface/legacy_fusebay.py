"""West walk electrical bench. Unity local +Z faces the aisle. Top at 810 mm.
The loose insulator and last-train record are separate powered reveal targets.
Their sockets are (350,809,68) and (-400,840,40) mm. The latter faces -Z
before applying its own 180 degree turn. Load in the hardparts namespace.
"""


def _fuse_bay():
    layer("FuseBay")
    blue, rim, deep = "46596b", "74848b", "333f4e"
    dark, shadow, pad = ("292932", 3), ("171920", 3), ("373940", 3)
    steel, nickel, brass = ("625e5b", 2), ("938c80", 2), ("a4784c", 7)
    red, orange, white = "814434", "ad693c", "c8c3af"
    paper, print_ink = ("a89f8b", 3), ("423e3a", 3)

    def slab(x, y, z, w, h, d, c):
        box((x/1000, y/1000, z/1000), (w/1000, h/1000, d/1000), c)

    def barrel(x0, x1, y, z, radius, colour):
        tube((x0/1000, y/1000, z/1000), (x1/1000, y/1000, z/1000),
             radius/1000, colour, 8)

    def cover(x, y, z, w, h, d, cut, c, front=False):
        # Octagonal sheet pressing with a turned edge along the outer face.
        b = min(cut*.4, d*.31, h*.31, 5.)
        verts = []
        for level, inset in ((0,0), ((d if front else h)-b,0), ((d if front else h), b)):
            a = w*.5-inset
            e = (h if front else d)*.5-inset
            f = cut-inset*.55
            for i,j in ((-a,-e+f),(-a+f,-e),(a-f,-e),(a,-e+f),
                        (a,e-f),(a-f,e),(-a+f,e),(-a,e-f)):
                p = (x+i,y+j,z-d+level) if front else (x+i,y-h+level,z-j)
                verts.append(tuple(v/1000 for v in p))
        faces = [tuple(range(7,-1,-1)),tuple(range(16,24))]
        for row in (0,8):
            for i in range(8):
                a,b = row+i,row+(i+1)%8
                faces.append((a,b,b+8,a+8))
        part(verts,faces,c)

    def face(x, y, z, w, h, c):
        part([((x+w*i*.5)/1000, (y+h*j*.5)/1000, z/1000)
              for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))], [(0,1,2,3)],c)

    def stud(x,y,z):
        tube((x/1000,y/1000,z/1000),(x/1000,y/1000,(z+5)/1000),.008,nickel,6)
        face(x,y,z+5.4,9,2,shadow)

    # Set-back kick plate and separate adjustable feet give a readable shadow
    # below the folded blue-grey locker. Cabinet doors are unequal in width.
    for x in (-741,741):
        for z in (-254,254):
            slab(x,17,z,113,34,99,dark)
            slab(x,47,z,83,32,75,steel)
    slab(0,75,-10,1590,74,562,deep)
    cover(0,139,-10,1694,42,642,18,steel)
    cover(0,740,-14,1688,607,632,26,deep)
    slab(0,428,305,1602,558,8,shadow)
    for x,w in ((-491,586),(305,974)):
        cover(x,428,326,w,539,17,14,blue,True)
        cover(x,444,331,w-80,386,8,19,deep,True)
        cover(x,444,334,w-92,371,8,15,blue,True)
        sx = 1 if x<0 else -1
        for y in (237,604):
            slab(x-sx*(w*.5-12),y,332,37,61,14,steel)
        tx=x+sx*(w*.5-83)
        cover(tx,556,342,89,105,10,8,dark,True)
        slab(tx,562,348,17,63,12,nickel)
        face(tx,528,343,26,5,brass)
        for i in range(6):
            u=x-sx*(w*.24)+(i-2.5)*36
            face(u,345,334.5,21,106,shadow)
            face(u+3,345,335,14,106,deep)
        for y in (219,665):
            stud(x-sx*(w*.5-68),y,326)
    # The tray mat and the reading pad are coplanar at y=.810. Front lips
    # stop short of the document stand, keeping its lower edge visible.
    cover(0,774,0,1750,49,720,28,rim)
    cover(0,801,0,1736,29,710,22,dark)
    for x,w in ((-400,647),(350,725)):
        cover(x,810,26,w,12,513,16,pad)
        for s in (-1,1):
            slab(x+s*(w/2+9),813,27,13,24,474,steel)
    slab(350,816,284,612,31,12,rim)
    slab(350,829,288,234,9,8,orange)
    for x in (-819,819):
        slab(x,813,-4,26,27,597,blue)
    for i in range(5):
        face(619+22*i,760,360.7,13,14,orange if i<3 else white)
    face(-551,761,360.7,286,10,deep)

    # Hinged lid, removable wire guide, isolation diagram and two short
    # exhausted porcelain fuses. The actual collectible is a larger ribbed
    # insulator on the work surface, separate from these retained links.
    cover(0,1054,-275,1696,504,55,31,blue,True)
    cover(0,1057,-263,1616,427,18,23,deep,True)
    for x in (-620,-133,618):
        slab(x,810,-262,181,58,24,steel)
        barrel(x-79,x+79,818,-240,17,nickel)
        barrel(x-41,x+41,818,-240,19,steel)
    for x in (-757,757):
        for y in (884,1230):
            stud(x,y,-263)
    for y in (1004,1111):
        for x in (108,275):
            cover(x,y,-229,50,80,38,8,steel,True)
            slab(x,y,-216,31,61,26,dark)
        barrel(79,304,y,-206,20,brass)
        barrel(134,249,y,-206,26,white)
        for x in (121,262):
            barrel(x-12,x+12,y,-206,28,nickel)
            barrel(x-4,x+4,y,-206,29,red)
        for x in (90,294):
            slab(x,y,-186,14,37,14,steel)
    for x in (-587,-503,-419,-335,-251,-167):
        slab(x,1166,-235,23,29,60,steel)
        slab(x,1189,-205,25,56,17,nickel)
        slab(x,1215,-205,26,12,19,red)
    cover(539,1057,-249,320,277,19,14,steel,True)
    face(539,1057,-248,278,230,paper)
    face(539,1143,-247,233,21,red)
    face(539,1091,-247,185,5,print_ink)
    face(539,995,-247,185,5,print_ink)
    for x in (447,539,631):
        face(x,1043,-246,5,99,print_ink)
        face(x,1044,-245,22,49,print_ink)
        face(x,1044,-244,13,40,paper)
        face(x,1044,-243,4,36,red)
    for x in (410,668):
        stud(x,1184,-249)
    for x in (98,265):
        face(x,1206,-262,97,23,paper)
        face(x,1206,-261,68,4,print_ink)


_fuse_bay()
