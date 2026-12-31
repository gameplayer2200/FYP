"""Main substation headwall and busbar chase, facing +Z. Place at the
southern end of both track beds, not on the stair or breaker sockets.
All dimensions below are millimetres. Loaded by retrofit.py.
"""


def _switch_wall():
    from random import Random
    rng = Random(25803)
    layer("SwitchWall")
    dark, ink, rubber = ('29272d',3), ('15151b',3), ('21212a',3)
    beam_grey, rim, seam = ('46434a',3), ('5b5653',3), ('34323a',3)
    oxide, rust, strap = ('593a34',3), ('693e32',3), ('756457',3)
    copper, copper_edge = ('884e39',3), ('9f6b51',3)
    ceramic, ring, zinc = ('a59b88',3), ('776958',3), ('746b63',2)

    def plate(x, y, front, w, h, d, c):
        # The rear is embedded in the tunnel lining.
        v = [((x+i*w)*.001,(y+j*h)*.001,k*.001) for k in (front-d,front)
             for i,j in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5))]
        part(v,[(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)],c)

    def panel(points, z, c):
        part([(x*.001,y*.001,z*.001) for x,y in points],
             [tuple(range(len(points)))],c)

    def paint(x, y, z, w, h, c):
        a,b = .5*w,.5*h
        panel([(x-a,y-b),(x+a,y-b),(x+a,y+b),(x-a,y+b)],z,c)

    def disc(x, y, z, r, c, n=8):
        panel([(x+r*cos(i*2*pi/n),y+r*sin(i*2*pi/n)) for i in range(n)],z,c)

    # Front surfaces of segmented concrete castings. Darker pours at floor
    # level, water stains below the service beam, tie holes at the joints.
    plate(0,2300,2,19820,4600,30,dark)
    for k in range(12):
        x=(k-5.5)*1650
        for j,(low,high,colours) in enumerate((
                (116,1190,('373337','363337','3e3838')),
                (1190,2330,('434144','413f3f','3f3e42')),
                (2330,3510,('454146','42434a','414149')),
                (3510,4180,('38353a','38373e','34333c')),
                (4180,4598,('24242c','26252c','29272e')))):
            y=(low+high)*.5
            paint(x,y,6,1638,high-low-12,(rng.choice(colours),3))
            if 0<j<3:
                for side in (-1,1):
                    disc(x+side*677,high-126,9,22,dark,6)
                    paint(x+side*677,high-151,8,16,31,seam)
            if j==2:
                for off in range(3):
                    u=x+rng.uniform(-740,540)
                    length=rng.uniform(170,578)
                    panel([(u,high-length),(u+53,high-length*.58),(u+94,high-8),
                           (u+12,high-8)],8+off,('39373c',3))
        paint(x,1193,13,1639,109,oxide)
        paint(x,1270,13,1639,15,strap)
        for j in range(3):
            u=x+rng.uniform(-780,685)
            paint(u,1152,15,48+rng.random()*56,rng.uniform(12,47),seam)
    for y,h,d,c in ((59,118,65,seam),(132,35,79,beam_grey),
                    (4212,126,70,dark),(4266,34,89,seam),
                    (4547,106,64,rubber)):
        plate(0,y,d,19820,h,d+7,c)
    for x in (-9755,-7720,-2450,3488,7770,9755):
        plate(x,2110,61,214,4050,68,seam)
        plate(x,2110,80,124,4047,28,beam_grey)
        plate(x-49,2110,82,15,4047,5,rim)
        plate(x,329,103,292,552,111,dark)
        for y in (555,1702,2833,4023):
            plate(x,y,114,253,61,63,beam_grey)
            for u in (-77,77):
                disc(x+u,y,116,12,strap,6)

    # Two former rail portals, now capped by separate smoke extract grilles.
    # Each slat is a folded steel profile, not a painted horizontal stripe.
    def grille(x):
        plate(x,2418,41,2912,1900,50,seam)
        plate(x,2418,47,2750,1770,14,ink)
        for k in range(13):
            y=1649+k*128
            spans=((y+50,49),(y-10,105),(y-30,105))
            for ((v,w),(q,r)),c in zip(zip(spans,spans[1:]),(beam_grey,rim)):
                part([((x+i)*.001,j*.001,k*.001) for i,j,k in
                      ((-1350,v,w),(-1350,q,r),(1350,q,r),(1350,v,w))],
                     [(0,1,2,3)], c)
        for s in (-1,1):
            plate(x+s*1399,2418,115,102,1896,84,beam_grey)
            plate(x+s*1399,2418,118,17,1794,5,rim)
            plate(x,2418+s*905,122,2892,81,87,rim if s<0 else beam_grey)
            plate(x+s*458,2418,121,48,1770,78,seam)
            for h in range(6):
                disc(x+s*1399,1636+h*314,120,13,zinc,6)
        # Fascia and a faded identity band along the concrete sill.
        plate(x,3427,97,3090,120,106,dark)
        plate(x,3484,141,3122,41,150,beam_grey)
        plate(x,1010,46,2620,165,55,dark)
        for s in (-1,1):
            for k in range(4):
                u=x+s*(750+126*k)
                panel([(u-53,948),(u+8,948),(u+53,1071),(u-8,1071)],49,strap)
        paint(x,1010,49,868,26,rust)
    grille(-4983)
    grille(5017)

    # A steel distribution chase extends past the breaker on the right in
    # the operator's view. Desaturated copper avoids suggesting a fourth
    # interactable phase. The real cabinet and the 03 sign retain priority.
    plate(647,2440,29,5562,3320,39,rubber)
    for i in range(7):
        x=-1735+794*i
        plate(x,2455,43,781,3242,21,('37363c',3) if i%2 else seam)
        for y in (925,3960):
            for s in (-1,1):
                disc(x+s*324,y,46,15,rim,6)
    for y in (860,1576,3340,4044):
        plate(647,y,59,5578,69,34,beam_grey)
        paint(647,y+26,63,5570,9,rim)
    for x in (-2068,-1237,2827,3360):
        plate(x,2457,77,73,3168,47,beam_grey)
        paint(x-28,2457,79,9,3150,strap)
    # Paired ladder tray. The dark field beneath the wires is an open tray.
    for x,w in ((-1653,512),(3102,293)):
        # Clear the trim at 61 mm behind the chase. The rungs sit at 71 mm.
        plate(x,2480,65,w,3070,28,ink)
        for k in range(16):
            paint(x,1004+191*k,71,w,28,beam_grey)
        for s in (-1,1):
            plate(x+s*(w*.5-18),2480,121,31,3076,65,rim)
        for k in range(4):
            u=x+(k-1.5)*w/6
            tube((u*.001,.961,.092),(u*.001,3.992,.092),.019,
                 (rubber,oxide,dark,beam_grey)[k],7)
        for y in (1220,2180,3060,3840):
            plate(x,y,124,w-4,29,20,strap)

    # Low relief porcelain bobbins with a metal saddle and collar.
    def bushing(x,y):
        disc(x,y,48,93,dark,6)
        tube((x*.001,y*.001,.045),(x*.001,y*.001,.076),.073,ring,6)
        tube((x*.001,y*.001,.076),(x*.001,y*.001,.099),.061,ceramic,6)
        disc(x,y,100,43,oxide,6)

    # The three bars arrive together from the service chase. Their elbows
    # are nested so adjacent phases stay apart around the corners.
    for i in range(3):
        x=765+389*i
        y=3483+177*i
        for u in (-915,142,x):
            bushing(u,y)
        for v in (1460,2350,3120):
            bushing(x,v)
        plate((x-1297)*.5,y,128,x+1297,61,27,copper)
        plate(x,(y+884)*.5,127,61,y-884+61,26,copper)
        paint((x-1302)*.5,y+20,130,x+1248,8,copper_edge)
        paint(x-20,(y+839)*.5,129,8,y-895,copper_edge)
        for u in (-915,142,x):
            plate(u,y,134,56,66,12,strap)
            disc(u,y,137,9,beam_grey,6)
        for v in (1460,2350,3120):
            plate(x,v,134,66,56,12,strap)
            disc(x,v,137,9,beam_grey,6)

    # The chase enters a bus coupler. Three glands return the vertical
    # drops through the lower sill rather than ending in free space.
    plate(-1324,3660,118,166,549,82,dark)
    for i in range(3):
        plate(-1305,3483+177*i,139,144,94,53,strap)
        disc(-1305,3483+177*i,141,13,beam_grey,6)
        plate(765+389*i,893,141,140,103,102,beam_grey)
        paint(765+389*i,901,143,88,34,oxide)

    # Knockout cover beneath the auxiliary cut-out and a vertical inspection
    # strip, offset from the moving handle and free of new glowing signage.
    plate(2307,2342,67,648,1790,31,dark)
    plate(2307,2342,89,571,1682,30,beam_grey)
    for y in (1623,2713):
        for k in range(8):
            paint(2307,y+k*53,91,403,26,dark)
            paint(2307,y+k*53+12,93,405,7,rim)
    for s in (-1,1):
        for y in (1550,3130):
            disc(2307+s*233,y,94,13,zinc,6)


_switch_wall()
