"""Surface Metro, removable insulated track crossings and carriage apron.

Run inside the MetroReverse/hardparts.py namespace. Build in actual metres,
then undo the non-uniform scale of each existing stage-9 socket. The broad
approaches carry their own collision above the legacy support wedges. +X crosses the rails, +Z runs
up the platform. Paint shares the surrounding station's non-emissive finishes.
"""


def _crossings():
    from math import sin, cos, pi
    from random import Random

    coal = ('17161d', 3)
    seal = ('25242e', 3)
    heel = ('37343b', 3)
    tread = ('48454b', 3)
    shell = ('373540', 0)
    steel = ('52515a', 0)
    rolled = ('686672', 2)
    shadow = ('302d35', 0)
    oxide = ('694437', 0)
    rust = ('87583d', 0)
    zinc = ('888187', 2)
    ochre = ('b58844', 0)
    rubbed = ('96713e', 0)
    paint = ('c49c58', 0)
    chalk = ('b8ae95', 0)
    stone = ('82786b', 0)
    plate_colours = ['44444e', '4a4852', '4d4b53', '474650', '534a49']
    rng = Random(315)
    scale_x = scale_z = 1
    mid = level = centre = 0

    def point(x, z, y):
        return mid + x / scale_x, level + y, centre + z / scale_z

    def plane(h, slope=0, origin=0):
        return lambda x: h + (x-origin)*slope

    def corners(x, z, width, length, cut=0):
        a, b, c, d = x-width*.5, x+width*.5, z-length*.5, z+length*.5
        if cut <= 0:
            return [(a,c), (b,c), (b,d), (a,d)]
        e = min(cut, width*.45, length*.45)
        return [(a+e,c), (b-e,c), (b,c+e), (b,d-e),
                (b-e,d), (a+e,d), (a,d-e), (a,c+e)]

    def face(poly, h, material, lift=0):
        part([point(x,z,h(x)+lift) for x,z in poly],
             [tuple(reversed(range(len(poly))))], material)

    def print_rect(x, z, w, length, h, material, lift=.001, cut=0):
        face(corners(x,z,w,length,cut), h, material, lift)

    def chamfer(x, z, w, length, h, material, depth=.024, cut=.024,
                bevel=.006, trim=rolled, side=shadow, bottom=None):
        a = corners(x,z,w,length,cut)
        b = corners(x,z,w-2*bevel,length-2*bevel,max(cut-bevel*.5,.001))
        lower = [point(u,v,bottom if bottom is not None else h(u)-depth) for u,v in a]
        mid = [point(u,v,h(u)-bevel) for u,v in a]
        top = [point(u,v,h(u)) for u,v in b]
        n = len(a)
        edge = [(j,n+j,n+(j+1)%n,(j+1)%n) for j in range(n)]
        part(lower+mid, edge+[tuple(range(n))], side)
        part(mid+top, edge, trim)
        part(top, [tuple(reversed(range(n)))], material)

    def stud(x, z, h, r=.020):
        # Recessed washer and shallow hex head with a witness mark.
        def ring(size, y, sides):
            return [point(x+size*cos(t),z+size*sin(t),h(x+size*cos(t))+y)
                    for t in (j*pi*2/sides for j in range(sides))]
        part(ring(r*1.35,.0018,8), [tuple(reversed(range(8)))], coal)
        a, b = ring(r,.002,6), ring(r*.79,.007,6)
        part(a+b, [(i,i+6,(i+1)%6+6,(i+1)%6) for i in range(6)], oxide if rng.random()<.28 else rolled)
        part(b, [tuple(reversed(range(6)))], zinc if rng.random()>.19 else rust)
        print_rect(x,z,r*.89,r*.22,h,shadow,.0077)

    def bars(x, z, w, length, h, cols, rows, rubber=False):
        # Short press-formed raised lugs. The two sloping faces share one crest.
        dx, dz = w/cols, length/rows
        for i in range(cols):
            for j in range(rows):
                u = x - w*.5 + (i+.50)*dx
                v = z - length*.5 + (j+.50)*dz
                if (i*17 + j*5 + rows)%113 == 0:
                    continue
                s = 1 if (i+j)%2 else -1
                a, b = min(dx*.30,.050), min(dz*.28,.049)*s
                c = .014 if rubber else .010
                pts = [(u-a,v-b), (u+s*c,v-c), (u+a,v+b), (u-s*c,v+c)]
                p = [point(m,n,h(m)+(.005 if k%2==0 else .00125)) for k,(m,n) in enumerate(pts)]
                part(p, [(2,1,0)], tread if rubber else ('64616a' if rng.random()>.16 else '696364'))
                part(p, [(3,2,0)], heel if rubber else '39363e')

    def chevron(x, z, h, direction, w, length, ink, lift=.0015):
        # Broken, stencilled arrow. Two independent half strokes leave a seam.
        for side in (-1,1):
            q = [(x+direction*(a-.5)*w,z+side*b*length)
                 for a,b in [(0,.5),(.39,.5),(1,.026),(.61,.026)]]
            face(q if direction*side<0 else q[::-1],h,ink,lift)

    def stripe(x, z, width, depth, h, lift):
        # Cut each worn mark into the paint. Adjacent quads share a boundary
        # on the same folded sheet, with no underlying yellow decal.
        count = max(1, round(width/.14))
        step = width/count
        cursor = x-width*.5
        for j in range(count):
            n = min(.085,step*.78) * rng.uniform(.28,1)
            a = x-width*.5+j*step+(step-n)*rng.uniform(.06,.94)
            b = a+n
            side = rng.choice((-1,1))
            print_rect((cursor+a)*.5,z,a-cursor,depth,h,ochre,lift)
            print_rect((a+b)*.5,z-side*depth*.12,n,depth*.76,h,ochre,lift)
            print_rect((a+b)*.5,z+side*depth*.38,n,depth*.24,h,
                       rng.choice((rubbed,oxide,heel)),lift)
            cursor = b
        edge = x+width*.5
        print_rect((cursor+edge)*.5,z,edge-cursor,depth,h,ochre,lift)

    def drain(x,z,w,d,h,lift=.001):
        print_rect(x,z,w,d,h,shadow,lift,.013)
        for i in range(5):
            u = x + w*.17*(i-2)
            print_rect(u,z,w*.086,d*.68,h,coal,lift+.001,.005)
            print_rect(u-w*.045,z,.003,d*.6,h,rolled,lift+.0015)

    def fascia(half, outer, edge_z):
        # Folded side sill with pressed ribs, deep access slots and rusty returns.
        for e in (-1,1):
            z = edge_z*e
            for s in (() if scale_x > 1 else (-1,1)):
                pts = [(s*half,.007),(s*outer,.007),(s*outer,.017),
                       (s*half,.438)]
                def side(poly, d, color):
                    vs = [point(x,z+e*d,y) for x,y in poly]
                    part(vs,[tuple(range(len(vs))) if e*s>0 else tuple(reversed(range(len(vs))))],color)
                side(pts,.001,shadow)
                side([(s*half,.038),(s*(outer-(outer-half)*.1),.038),
                      (s*(outer-(outer-half)*.1),.062),(s*half,.062)],.003,oxide)
                count = 1
                for n in range(count):
                    u = (n+.7)/(count+.6)
                    x = half + u*(outer-half)
                    y = .426-.421*u
                    side([(s*(x-.021),.042),(s*(x+.021),.042),
                          (s*(x+.021),y-.029),(s*(x-.021),y-.009)],.004,steel)
            for j in (-1,1):
                mid = j*half*.48
                a = min(half*.33,.26)
                def inset(poly, offset, mat):
                    pts = [point(mid+x,z+e*offset,y) for x,y in poly]
                    part(pts,[tuple(range(len(pts))) if e>0 else tuple(reversed(range(len(pts))))],mat)
                inset([(-a,.138),(a,.138),(a,.265),(-a,.265)],.004,oxide)
                inset([(-a,.146),(a,.146),(a,.265),(-a,.265)],.006,coal)
                inset([(-a,.146),(a,.146),(a,.158),(-a,.158)],.008,steel)

    def deck(name, multiplier):
        nonlocal scale_x, scale_z
        layer(name)
        scale_x, scale_z = multiplier, 4/2.8
        wide = multiplier>1
        # Surveyed MC_Hazard collider endpoints. Both original sockets use the
        # same height but their horizontal run differs by a factor of three.
        half = .31321257*scale_x
        outer = .81321257*scale_x
        width = outer-half
        z_edge = 1.922
        crown = plane(.448)
        chamfer(0,0,half*2+.028,z_edge*2,plane(.429),seal,
                cut=.016,bevel=.008,bottom=.0,trim=heel,side=shell)
        fascia(half,outer,z_edge)
        for s in (-1,1):
            # Raised hinge cap above the shoulder roll. Tiny outer-edge plates
            # maintain the existing higher MC_Yellow safety lips.
            seam = plane(.456)
            chamfer(s*(half-.013),0,.079,3.65,seam,shell,cut=.018,bevel=.005)
            for j in range(-4,5):
                v = j*.417
                print_rect(s*(half-.013),v,.049,.178,seam,heel,.001)
                stud(s*(half-.013),v,seam,.013)
            # Wide sockets share the crown only. Each of the six entire
            # approaches is built exactly once in approaches() below.
            if wide:
                continue
            gradient = -s*.44/width
            def ramp(t):
                return plane(.455014+t,gradient,s*half)
            # Closed ramp wedges below the replaceable plates.
            start = half-.010
            end = outer-.030
            chamfer(s*(start+end)/2,0,end-start,z_edge*2,ramp(-.016),
                    seal,cut=.009,bevel=.003,trim=seal,side=shadow,bottom=0)
            for j in range(4):
                z = (j-1.5)*.896
                # Each quarter is independently clamped. The small reveal
                # between modules drains into the black neoprene below.
                x = s*(outer+half)*.5
                h = ramp(-.002)
                chamfer(x,z,width-.028,.879,h,
                        plate_colours[(j+(2 if s>0 else 0))%5],
                        depth=.023,cut=.033,bevel=.007,trim='66616a')
                for du in (-1,1):
                    for dv in (-1,1):
                        stud(x+du*(width*.5-.086),z+dv*.367,h,.016)
                bars(x,z+.197,.284,.265,h,2,2)
                bars(x,z-.197,.284,.265,h,2,2)
                if j in (1,2):
                    chevron(x,z,h,-s,.12,.138,chalk)
            # Outer flush toe strip protects the thin end of the sloping sheet.
            h = ramp(.002)
            edge_x = s*(outer-.029)
            chamfer(edge_x,0,.054,3.62,h,oxide,
                    depth=.014,cut=.012,bevel=.004,trim=steel)
            for j in range(-5,6):
                print_rect(edge_x,j*.324,.028,.19,h,rubbed if j%3 else paint,.0017)
            for e in (-1,1):
                z = e*1.883
                ledge = ramp(.031)
                x = s*(half+outer)*.5
                chamfer(x,z,width-.014,.171,ledge,shell,
                        depth=.060,cut=.023,bevel=.008,trim=oxide)
                stripe(x,z,width-.13,.041,ledge,.002)
                for du in (-1,1):
                    stud(x+du*(width*.5-.055),z+e*.044,ledge,.014)
        # The actual crown is dark flexible rubber between steel fixings.
        cols = 2 if wide else 1
        w = (half*2-.114)/cols
        for i in range(cols):
            x = (i-(cols-1)*.5)*w
            for j in range(4):
                z = (j-1.5)*.896
                chamfer(x,z,w-.017,.881,crown,heel if (i+j)%3 else '403c42',
                        depth=.036,cut=.032,bevel=.007,trim=seal,side=coal)
                for du in (-1,1):
                    for dv in (-1,1):
                        stud(x+du*(w*.5-.071),z+dv*.36,crown,.014)
                bars(x,z,w-.162,.623,crown,5 if wide else 3,4,True)
                # Slightly recessed carry slots on the plate edges.
                for dv in (-1,1):
                    print_rect(x,z+dv*.363,.143,.034,crown,coal,.0015,.014)
                    print_rect(x,z+dv*.368,.117,.007,crown,tread,.002)
        for e in (-1,1):
            z = e*1.883
            chamfer(0,z,half*2,.171,plane(.458),shell,
                    depth=.083,cut=.02,bevel=.007,trim=oxide)
            stripe(0,z,half*2-.124,.041,plane(.458),.002)
            for s in (-1,1):
                stud(s*(half-.05),z+e*.041,plane(.458),.016)

    def approaches():
        """One folded sheet per approach. Rubber, toe and steel meet edge to
        edge. No duplicate slope under the grip or markings across a fold.
        Coordinates are distances from the crown axis and local deck base.
        """
        nonlocal scale_x, scale_z, mid, level, centre
        layer('CrossingSleeves')
        scale_x = scale_z = 1.
        level = .130
        half = .31321257*3
        end = .81321257*3
        rim = 1.9685
        bone = ('ccc19e', 6)
        for centre, mid, rail in ((130.60,-42.55,.356), (55.65,-52.55,.454),
                                   (160.,-52.55,.454)):
            # Cover both offsets of the rail head (1.783 and 1.817 m,
            # half width .184). Even at the outer fold the safety margin
            # above the polished ridge is 20 mm. No cliff at the toe.
            fold = rail - level + .031
            path = [(half+.0265,.451), (1.578,.344 if rail < .4 else .388),
                    (2.026,fold), (end,.018)]
            for s in (-1,1):
                # Exposed end at the platform and narrow hinge return.
                for u,h,d in ((end,.018,s),(path[0][0],path[0][1],-s)):
                    side = [point(s*u,z,y) for z,y in
                            ((-rim,.002),(-rim,h),(rim,h),(rim,.002))]
                    part(side, [(0,1,2,3) if d>0 else (3,2,1,0)], shadow)
                for k, ((a,ya),(b,yb)) in enumerate(zip(path,path[1:])):
                    width = b-a
                    x = s*(a+b)*.5
                    h = plane(ya, s*(yb-ya)/width, s*a)
                    # Full continuous load surface. The only gaps are paint
                    # reveals. Each panel and all its details use this plane.
                    print_rect(x,0,width,rim*2,h,seal,0)
                    for e in (-1,1):
                        wall = [point(s*u,e*rim,y) for u,y in
                                ((a,.002),(b,.002),(b,yb),(a,ya))]
                        part(wall, [(0,1,2,3) if s*e>0 else (3,2,1,0)], shell)
                        # Folded edge channel and continuous worn border.
                        v = e*1.883
                        print_rect(x,v,width,.171,h,shell,.001)
                        stripe(x,v,width,.041,h,.0025)
                        print_rect(x,e*1.956,width,.012,h,oxide,.0024)
                        stud(x,e*1.837,h,.014)
                    if k == 1:
                        # Grippy rail boot. Two arrow bays, debossed tread
                        # to either side. All strokes stop before the folds.
                        for i in range(8):
                            v = (i-3.5)*.448
                            print_rect(x,v,width-.014,.436,h,heel,.001,.013)
                            if i in (2,5):
                                for offset in (-.068,.068):
                                    chevron(x+s*offset,v,h,-s,.110,.298,bone,.003)
                            else:
                                for j in range(-2,3):
                                    u = x+j*.076
                                    print_rect(u,v,.026,.338,h,seal,.0025,.006)
                                    print_rect(u-s*.014,v,.004,.323,h,tread,.0035)
                        continue
                    for j in range(4):
                        v = (j-1.5)*.896
                        colour = plate_colours[(j+(2 if s>0 else 0)+k)%5]
                        print_rect(x,v,width-.012,.882,h,colour,.001,.021)
                        for du in (-1,1):
                            for dv in (-1,1):
                                stud(x+du*(width*.5-.053),v+dv*.374,h,.014)
                        if k == 0:
                            bars(x+s*.065,v,.401,.605,h,3,4)
                            drain(x-s*.187,v,.154,.078,h,.002)
                        else:
                            for i in range(-1,2):
                                u = x+s*(i*.079-.018)
                                print_rect(u,v,.036,.627,h,shadow,.002,.012)
                                print_rect(u-s*.015,v,.004,.581,h,rolled,.003)
                    if k == 2:
                        print_rect(s*(end-.021),0,.033,3.580,h,oxide,.002)
                        for j in range(-5,6):
                            print_rect(s*(end-.021),j*.323,.023,.185,h,
                                       rubbed if j%3 else paint,.003)

    def mat():
        nonlocal scale_x,scale_z
        layer('CrossingMat')
        scale_x,scale_z = 2.6/1.6, 3.7/2.8
        base = plane(.055)
        chamfer(0,0,2.596,3.691,base,coal,bottom=.0,cut=.067,bevel=.027,trim=heel)
        top = plane(.064)
        for i in (-1,1):
            chamfer(i*1.153,0,.184,3.539,top,shell,
                    depth=.026,cut=.035,bevel=.008,trim=oxide)
            for j in range(-5,6):
                stud(i*1.159,j*.313,top,.016)
                if j<5:
                    drain(i*1.153,(j+.5)*.313,.136,.19,top)
            for j in range(3):
                z = (j-1)*1.051
                x = i*.525
                h = plane(.061)
                chamfer(x,z,1.026,1.028,h,seal,
                        depth=.030,cut=.033,bevel=.006,trim=heel,side=coal)
                # Recessed fluted mat with a different tread from the ramps.
                for k in range(-5,6):
                    v = z+k*.078
                    u = x+i*(.013*(k%2))
                    print_rect(u,v,.871,.039,h,heel,.002,.012)
                    print_rect(u,v-.016,.833,.004,h,tread,.0027)
                for du in (-1,1):
                    for dv in (-1,1):
                        stud(x+du*.451,z+dv*.455,h,.014)
            z = i*1.688
            chamfer(0,z,2.107,.173,top,steel,
                    depth=.018,cut=.021,bevel=.006,trim='65616a')
            for j in range(-6,7):
                if abs(j)>4:
                    stud(j*.154,z,top,.016)
                    continue
                u = j*.159
                face([(u-.060,z-.047),(u+.018,z-.047),
                      (u+.064,z+.047),(u-.014,z+.047)],
                     top,ochre if j%3 else rubbed,.0015)

    deck('CrossingDeck',3.)
    deck('CrossingRamp',1.)
    mat()
    approaches()


_crossings()
