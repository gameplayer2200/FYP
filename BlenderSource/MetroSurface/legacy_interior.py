"""Old surface-line end carriage, cabin and pivoted leaf.

Loaded by the station builder in the hardparts namespace. TrainInterior and
TrainTubes use metres from (-41.5,94.35,175). TrainEndDoor uses the original
hinge (-42.45,95.45,170). A powered material is bound to TrainTubes in Unity.
"""


def _carriage_fittings():
    # The shell has iron red below cream trim. Inside, the same primer is
    # visible through scraped paint. Light fixture lenses are a separate mesh.
    oxblood, worn, leather = '73393a', '864938', '603438'
    oil, rub, piping = ('171620', 3), ('29252e', 3), 'a7735c'
    silver, dull, steel = ('918886', 2), ('524c51', 2), ('69636a', 2)
    brass, rust = ('8d6943', 7), ('6a3e2e', 7)
    roof, inset, frame = 'a59a87', '645e5e', '35343d'
    linen, bone, paper = 'c5b799', 'ab9d82', 'c3ad83'
    paint, maroon, stain = '853e36', '49292e', '5e453c'
    glass, glint = ('191c2b', 4), ('393b46', 4)
    faded, ink, ochre = '965747', '312c38', 'ac8349'
    graphite, shoe = ('302c36', 3), ('413a42', 3)
    identity = rot()

    def pitch(deg):
        return Matrix.Rotation(radians(deg), 3, 'X')

    def roll(deg):
        return Matrix.Rotation(radians(deg), 3, 'Z')

    def contour(w, h, r, z, steps=2):
        r = min(r, w*.49, h*.49)
        return [(x+r*cos(a), y+r*sin(a), z)
                for i, (x, y) in enumerate(((w/2-r, r-h/2), (w/2-r, h/2-r),
                                             (r-w/2, h/2-r), (r-w/2, r-h/2)))
                for a in [(i-1+k/steps)*pi*.5 for k in range(steps+1)]]

    def loft(p, loops, c, R=identity, closed=True):
        n = len(loops[0])
        vertices, polygons = [], []
        for k, ring in enumerate(loops):
            vertices.extend(V(p)+R @ V(q) for q in ring)
            if k:
                for j in range(n):
                    a, b = n*(k-1)+j, n*(k-1)+(j+1) % n
                    polygons.append((a, b, b+n, a+n))
        if closed:
            polygons += [tuple(reversed(range(n))), tuple(range(len(vertices)-n, len(vertices)))]
        part(vertices, polygons, c)

    def face(p, w, h, d, r, c, R=identity, bevel=.004, steps=1):
        # p is the visible contact surface. Positive local z goes *into* it.
        b = min(bevel, w*.16, h*.16, d*.6, r*.65)
        loops = ([contour(w-2*b, h-2*b, r-b, 0, steps),
                  contour(w, h, r, b, steps)] if b else [contour(w,h,r,0,steps)])
        loft(p, loops+[contour(w,h,r,d,steps)], c, R)

    def strip(p, w, h, r, width, c, R=identity, steps=2):
        a = contour(w, h, r, 0, steps)
        b = contour(w-2*width, h-2*width, max(.001,r-width), 0, steps)
        # The two loops form a raised line of piping or a printed rule.
        loft(p, [b, a], c, R, False)

    def sweep(pts, r, c, n=8, loop=False):
        # Parallel-transport a single tube through each bend.
        vs, fs = [], []
        pts = [V(t) for t in pts]
        count = len(pts)
        for i, p in enumerate(pts):
            before = pts[(i-1) % count] if loop or i else p
            after = pts[(i+1) % count] if loop or i+1<count else p
            d = (after-before).normalized()
            if not i:
                side = Z if abs(d.z)<.9 else X
            side = (side-d*d.dot(side)).normalized()
            up = d.cross(side)
            for j in range(n):
                a = j * 2*pi/n
                vs.append(p+r*(side*cos(a)+up*sin(a)))
                k = i*n+j
                l = i*n+(j+1) % n
                if i+1<count or loop:
                    fs.append((k, l, (l+n) % (n*count), (k+n) % (n*count)))
        if not loop:
            fs += [tuple(reversed(range(n))),tuple(range(len(vs)-n,len(vs)))]
        part(vs, fs, c)

    def dot(p, n, radius, c, thick=.004, sides=8):
        v = V(p)
        tube(v, v+V(n)*thick, radius, c, sides)

    def glyph(word, x, y, z, size, c):
        # Simple stencilled service numbers on a vertical panel facing -Z.
        tiles = {'0': ('111','101','101','101','111'), '1': ('010','110','010','010','111'),
                 '3': ('111','001','111','001','111'), '5': ('111','100','111','001','111'),
                 ':': ('0','1','0','1','0')}
        x -= (sum(len(tiles[char][0])+1 for char in word)-2)*size*.5
        for char in word:
            for j, row in enumerate(tiles[char]):
                i = 0
                while i < len(row):
                    if row[i] == '0':
                        i += 1
                        continue
                    end = i+1
                    while end < len(row) and row[end]=='1':
                        end += 1
                    a, b = x+(i-.46)*size, x+(end-.54)*size
                    t, u = y+(2.46-j)*size, y+(1.54-j)*size
                    part([(a,t,z),(b,t,z),(b,u,z),(a,u,z)],[(0,1,2,3)],c)
                    i = end
            x += (len(tiles[char][0])+1)*size

    layer('TrainInterior')
    top = pitch(90)
    # Antiskid floor. The inherited track slab can reach +4 mm above the
    # collision surface in the last bay, so the finished rubber lies at +13 mm.
    box((0,-.025,-.01),(2.425,.070,9.94),oil)
    for bay in range(10):
        z = -4.46+bay*.986
        box((0,.010,z),(2.37,.006,.979),graphite if bay%3 else rub)
        # Finish the raised strips inside each tile and clear the steel sill.
        start, end = max(z-.4855, -4.832), z+.4855
        for x in (-.46,.46):
            box((x,.0135,(start+end)*.5),(.012,.003,end-start),shoe)
    for s in (-1,1):
        box((s*1.13,.016,-.003),(.089,.023,9.81),dull)
        box((s*1.159,.078,-.003),(.048,.121,9.81),rub)
    # Interrupted ribs and flush screw heads in the two vestibules.
    for z in (-4.34,1.975):
        face((0,.016,z),2.127,1.01,.009,.032,shoe,top)
        for j in range(-6,7):
            box((0,.017,z+j*.073),(1.98,.004,.015),rub)
        for x in (-1.015,1.015):
            for t in (-.437,.437):
                dot((x,.016,z+t),Y,.013,steel,.003)
    box((0,-.001,-4.97),(1.9,.031,.18),steel)
    for k in range(5):
        box((0,.015,-5.03+k*.031),(1.83,.003,.013),oil)
    box((0,.015,-4.863),(1.84,.003,.026),ochre)

    # Recessed interior wainscot, glazing returns and a closed sliding door
    # pair. These openings share their exact centres with legacy_train.py.
    windows = [(-3.53,1.44),(-1.80,1.44),(0,1.44),(1.625,.54),(2.455,.54),(3.75,1.33)]
    for s in (-1,1):
        inside = rot(s*90)
        for z0,z1 in ((-4.913,1.19),(2.89,4.93)):
            z, w = (z0+z1)*.5,z1-z0
            box((s*1.204,.6,z),(.047,.99,w),inset)
            # Stagger the exposed ends of overlapping sheets at the door jamb.
            box((s*1.186,.954,z),(.027,.273,w-.006),bone)
            box((s*1.176,1.064,z),(.032,.019,w-.012),dull)
            box((s*1.170,1.097,z),(.055,.036,w-.018),silver)
            box((s*1.20,2.259,z),(.049,.498,w-.006),roof)
            box((s*1.173,2.031,z),(.029,.04,w-.012),dull)
            # Door-side lower panels only. The seating bay has a continuous
            # structural plinth, not a row of exposed seat cubes.
            for j in range(int(w/.7)):
                u=z0+.36+j*.7
                if -3.4 < u < .97:
                    continue
                face((s*1.173,.487,u),.657,.611,.023,.034,bone,inside,.008,2)
                strip((s*1.171,.487,u),.595,.548,.022,.007,inset,inside)
        for z0,z1 in ((-4.91,-4.25),(-2.81,-2.52),(-1.08,-.72),(.72,1.194),
                      (2.882,3.085),(4.415,4.93)):
            box((s*1.203,1.56,(z0+z1)/2),(.052,.931,z1-z0),linen)
            box((s*1.174,1.56,z0+.031),(.014,.90,.012),steel)
        for z,w in windows:
            strip((s*1.164,1.56,z),w+.077,.964,.082,.029,rub,inside,3)
            strip((s*1.162,1.56,z),w+.067,.954,.079,.009,dull,inside,3)
        for z in (1.625,2.455):
            face((s*1.166,.58,z),.814,1.082,.059,.028,frame,inside)
            face((s*1.16,.58,z),.765,1.026,.02,.026,inset,inside)
            strip((s*1.158,.548,z),.606,.811,.04,.017,dull,inside)
            face((s*1.166,2.228,z),.815,.448,.056,.022,frame,inside)
            for sign in (-1,1):
                box((s*1.19,1.56,z+sign*.341),(.047,.933,.142),frame)
            for k in range(3):
                box((s*1.15,.283+k*.053,z),(.012,.019,.517),dull)
        for z in (1.18,2.04,2.90):
            box((s*1.151,1.23,z),(.053,2.41,.045),oil)
        for z in (1.988,2.092):
            box((s*1.153,1.278,z),(.023,2.059,.023),ochre)
        box((s*1.137,2.176,2.04),(.034,.114,1.124),rub)
        for j in (-1,1):
            box((s*1.108,2.175,2.04+j*.24),(.032,.02,.31),paper)
        # Arching ceiling returns made as a continuous folded section.
        seq = [(1.180,2.24),(1.134,2.32),(.975,2.431),(.79,2.497),(.57,2.519)]
        for i in range(len(seq)-1):
            x1,y1 = seq[i]
            x2,y2 = seq[i+1]
            part([(s*x1,y1,-4.924),(s*x2,y2,-4.924),(s*x2,y2,4.929),(s*x1,y1,4.929)],
                 [(0,1,2,3) if s == 1 else (3,2,1,0)],roof if i != 1 else bone)
        box((s*1.15,2.26,0),(.04,.042,9.845),steel)
        box((s*.797,2.486,0),(.035,.025,9.845),inset)

    def saddle(p, w, h, d, c, R):
        # Upholstery rolls over a hard base. An inset third section produces
        # the characteristic worn raised seam at the edge of the vinyl.
        loops = [contour(w-.097,h-.10,.063,0,2),
                 contour(w-.020,h-.024,.055,.014,2),
                 contour(w,h,.045,.045,2),
                 contour(w-.015,h-.009,.044,d,2)]
        loft(p,loops,c,R)
        strip(V(p)-R @ Z*.0014,w-.123,h-.128,.052,.003,piping,R)

    def hanger(x, z, phase):
        # Steel saddle, riveted loop of leather and a soft triangular grip.
        R = roll(phase)
        p = V((x,2.158,z))
        def local(a, b):
            return p+R @ V((a,b,0))
        tube(p-Z*.026,p+Z*.026,.031,dull,8)
        box(local(0,-.069),(.016,.131,.038),stain if phase<0 else rub,R)
        dot(local(0,-.078)-Z*.019,-Z,.007,silver,.005,6)
        box(local(0,-.137),(.045,.026,.035),dull,R)
        pts=[local(u,v) for u,v in [(-.017,-.14),(-.074,-.222),(-.079,-.239),
                                   (-.062,-.25),(.062,-.25),(.079,-.239),
                                   (.074,-.222),(.017,-.14)]]
        sweep(pts,.012,linen if phase<1 else bone,6,True)
        tube(local(-.055,-.25),local(.055,-.25),.0165,leather if phase>2 else stain,8)

    # A 1.04 m clear gangway between the two original bench colliders.
    for s in (-1,1):
        inside = rot(s*90)
        z0, z1 = -3.3, .3 if s<0 else .9
        count = 7 if s<0 else 8
        z, w = (z0+z1)*.5,z1-z0
        span = (w-.125)/count
        box((s*.91,.222,z),(.493,.251,w-.047),frame)
        box((s*.924,.199,z),(.515,.03,w-.055),dull)
        box((s*.865,.346,z),(.58,.085,w-.033),dull)
        box((s*.566,.369,z),(.025,.054,w-.041),silver)
        box((s*1.105,.681,z),(.082,.625,w-.062),maroon,roll(-s*7))
        tube((s*1.129,1.013,z0+.043),(s*1.129,1.013,z1-.043),.019,silver,8)
        for xx in (-1,1):
            q = z + xx*(w*.5-.188)
            box((s*.91,.062,q),(.437,.103,.077),oil)
            box((s*.91,.035,q),(.49,.033,.144),dull)
        for j in range(count):
            rz=z0+.0625+span*(j+.5)
            c = (leather,oxblood,oxblood,worn,oxblood)[(j+s*2)%5]
            # A gently raised nose and tilted back on each occupied pitch.
            saddle((s*.802,.49,rz),.493,span-.014,.115,c,top)
            saddle((s*1.00,.746,rz),span-.013,.515,.098,c,inside @ pitch(9))
            if (j+s)%3 == 0:
                for k in (-1,0,1):
                    box((s*.655,.21+.03*k,rz),(.029,.013,.35),oil)
            if (j==1 and s<0) or (j==5 and s>0):
                # Applied repairs, in staggered locations, not a mirrored decal.
                face((s*.791,.493,rz-.021),.116,.068,.005,.009,stain,top @ roll(19))
                for n in range(-2,3):
                    box((s*.791+n*.017,.496,rz-.021+n*.006),(.004,.002,.042),leather,-19)
        for zz in (z0+.035,z1-.035):
            face((s*.852,.56,zz-.034),.542,.321,.066,.064,inset,identity,.01,2)
            sweep([(s*.548,.368,zz),(s*.548,.691,zz),(s*.556,.740,zz),
                   (s*.579,.786,zz),(s*.612,.813,zz),(s*.659,.833,zz),
                   (s*1.145,.92,zz)],.018,silver,9)
            # Upright goes through a swaged collar at the aisle end of the rail.
            sweep([(s*.615,.808,zz),(s*.615,2.137,zz),(s*.599,2.21,zz),
                   (s*.604,2.477,zz)],.0165,silver)
            for y in (.855,1.388,1.424,2.158):
                tube((s*.615,y-.015,zz),(s*.615,y+.015,zz),.023,brass if y<2 else dull,8)
            tube((s*.604,2.462,zz),(s*.604,2.531,zz),.045,dull,8)
        tube((s*.616,2.158,z0-.02),(s*.616,2.158,z1+.02),.017,silver,10)
        for j in range(count-1):
            if j==3 and s>0:
                box((.62,2.107,z0+span*(j+1)),(.019,.111,.033),rub,roll(5))
                continue
            hanger(s*.616,z0+span*(j+1),(-8,5,-3,0,10,1,-5)[(j+s)%7])

        # The upper cove carries a short diagram and a pair of period print
        # advertisements. Bars and circles are drawn as glyphs, never textures.
        for j, pos in enumerate((-3.56,-1.77,.04,3.75)):
            face((s*1.153,2.148,pos),1.263,.181,.036,.018,frame,inside)
            face((s*1.149,2.148,pos),1.222,.149,.012,.011,bone if j%2 else maroon,inside)
            if (j+s)%2:
                box((s*1.145,2.138,pos),(.009,.014,1.039),paper)
                for k in range(7):
                    rz=pos+.168*(k-3)
                    dot((s*1.142,2.138,rz),-s*X,.022 if k==4 else .014,ochre if k==4 else linen,.007)
                    box((s*1.14,2.185 if k%2 else 2.091,rz),(.009,.012,.052+.018*(k%3)),paper)
            else:
                box((s*1.145,2.149,pos+.395),(.009,.133,.34),paint)
                for k in range(-1,2):
                    box((s*1.144,2.147+k*.028,pos-.194),(.011,.012,.66-.096*abs(k)),ink)
                for k in range(3):
                    dot((s*1.139,2.147,pos+.307+.087*k),-s*X,.033,linen,.006)
        # Angled stainless jamb grab irons, bolted above the side-door kick.
        for edge in (1.087,2.995):
            sweep([(s*1.176,.798,edge),(s*1.106,.81,edge),(s*1.074,.851,edge),
                   (s*1.074,1.827,edge),(s*1.098,1.872,edge),(s*1.176,1.884,edge)],
                  .0164,silver)
            for y in (.8,1.882):
                dot((s*1.181,y,edge),-s*X,.038,dull,.032)
        # Emergency equipment plates on diagonally opposite vestibule corners.
        z=4.677 if s==1 else -4.589
        face((s*1.132,1.44,z),.312,.53,.07,.041,maroon,inside,.012,2)
        face((s*1.119,1.46,z),.272,.385,.03,.018,paint,inside)
        face((s*1.11,1.496,z),.174,.136,.012,.015,linen,inside)
        box((s*1.09,1.496,z),(.041,.096,.028),paint)
        box((s*1.09,1.496,z),(.041,.029,.097),paint)
        for y in (1.246,1.276,1.306):
            box((s*1.11,y,z),(.023,.012,.212),rub)

    # Suspended fluorescent boxes have a metal trough, white tubes and a
    # separate perforated louvre guard. The tubes are the live renderer.
    box((0,2.534,0),(1.152,.044,9.856),roof)
    for k in range(-4,5):
        box((0,2.51,k*1.092),(1.134,.016,.023),inset)
    for n, z in enumerate((-3.65,-1.25,1.15,3.55)):
        face((0,2.459,z),.413,1.777,.064,.062,steel,pitch(-90),.014,2)
        face((0,2.453,z),.331,1.65,.032,.035,oil,pitch(-90))
        for s in (-1,1):
            x=s*.082
            for j in (-1,1):
                box((x,2.441,z+j*.762),(.114,.046,.086),bone)
            if n!=2 or s<0:
                layer('TrainTubes')
                tube((x,2.442,z-.725),(x,2.442,z+.725),.026,linen,10)
                layer('TrainInterior')
            x=s*.402
            face((x,2.494,z+.63),.236,.42,.031,.023,dull,pitch(-90))
            for j in range(-4,5):
                box((x,2.491,z+.63+j*.04),(.164,.011,.02),oil)
        for k in (-3,-1,1,3):
            box((0,2.41,z+k*.202),(.347,.012,.013),steel)
    for z in (-4.65,4.55):
        for s in (-1,1):
            dot((s*.432,2.517,z),-Y,.076,dull,.052,12)
            dot((s*.432,2.465,z),-Y,.056,oil,.006,12)
            for j in (-2,-1,0,1,2):
                box((s*.432,2.453,z+j*.016),(.094-abs(j)*.012,.011,.006),dull)

    # End bulkhead. The route diagram occupies the sightline at eye height,
    # above a key-locked service cupboard, not an implied extra exit.
    face((0,1.25,4.904),2.355,2.481,.033,.054,bone)
    face((0,1.237,4.891),1.03,2.297,.025,.079,inset,identity,.013,3)
    face((0,1.227,4.879),.956,2.22,.024,.054,roof,identity,.009,3)
    face((0,1.48,4.856),.802,.837,.046,.034,frame)
    face((0,1.481,4.848),.756,.794,.019,.024,paper)
    box((0,1.807,4.843),(.752,.124,.014),paint)
    glyph('03:15',-.151,1.807,4.833,.017,linen)
    for i in range(3):
        box((.242,1.772+i*.031,4.832),(.182-.029*i,.014,.015),linen)
    for j in range(3):
        for i in range(6):
            x,y = -.29+i*.113,1.623-.19*j
            if i<5:
                box((x+.0565,y,4.842),(.114,.012,.016),maroon)
            dot((x,y,4.832),-Z,.015,ink,.003,10)
            dot((x,y,4.828),-Z,.009,ochre if i==3 else linen,.003,8)
            box((x,y-.045,4.835),(.046+.009*((j+i)%3),.009,.007),dull)
        if j<2:
            box((.275 if not j else -.29,1.528-.19*j,4.842),(.012,.19,.016),maroon)
    dot((.049,1.433,4.827),-Z,.029,paint,.003,12)
    dot((.049,1.433,4.823),-Z,.013,paper,.003,12)
    face((0,.54,4.871),.726,.414,.033,.017,inset)
    for j in range(-4,5):
        box((0,.54+j*.039,4.863),(.632,.017,.021),rub)
    for s in (-1,1):
        face((s*.825,1.522,4.868),.456,.753,.048,.026,steel)
        face((s*.825,1.525,4.855),.395,.696,.032,.016,maroon if s<0 else frame)
        # A transit roundel over a cream strip, beside a misregistered print
        # of a city skyline in muted three-colour ink.
        dot((s*.825,1.624,4.85),-Z,.142,ochre if s<0 else faded,.004,24)
        if s<0:
            dot((s*.825,1.624,4.844),-Z,.101,maroon,.004,24)
            box((s*.825,1.624,4.833),(.35,.052,.015),paper)
        else:
            for j in range(-4,5):
                h=.10+((j*7+3)%9)*.031
                box((.825+.042*j,1.422+h/2,4.836),(.04,h,.018),ink)
        for i in range(4):
            box((s*.825,1.252+i*.039,4.841),(.326-.036*(i%3),.019,.015),bone)
        for y in (.291,1.047,2.064):
            dot((s*.401,y,4.881),-Z,.013,steel,.007)
    # Two differently built trunks keep their original collision boxes, with
    # a clear flat surface under the actual floppy disk and radio.
    def trunk(x,z,w,d,h,c,edge):
        for s in (-1,1):
            for k in (-1,1):
                face((x+s*(w*.5-.071),.045,z+k*(d*.5-.07)),.096,.086,.032,.013,rub,top)
        face((x,h-.088,z),w-.008,d-.008,h-.126,.04,c,top,.008,3)
        face((x,h-.085,z),w+.004,d+.004,.026,.04,edge,top,.005,3)
        face((x,h-.068,z),w-.006,d-.006,.017,.036,oil,top,.003,2)
        face((x,h,z),w,d,.069,.039,c,top,.011,3)
        face((x,.084,z),w+.002,d+.002,.044,.039,edge,top,.008,3)
        for s in (-1,1):
            for k in (-1,1):
                xx,zz=x+s*(w*.5-.024),z+k*(d*.5-.024)
                box((xx,(h-.14)*.5+.072,zz),(.047,h-.149,.047),edge)
                for yy in (.092,h-.11):
                    dot((xx,yy,z+k*(d*.5+.003)),Z*k,.012,dull,.005,7)
                face((x+s*(w*.5-.097),h-.101,z+k*(d*.5+.014)),.068,.106,.024,.009,edge)
                box((x+s*(w*.5-.097),h-.092,z+k*(d*.5+.021)),(.054,.033,.047),brass)
            # Side handles, folded flat. The hardware is below the top seam.
            box((x+s*w*.5,h*.55,z),(.025,.119,.218),stain)
            sweep([(x+s*w*.5,h*.564,z-.08),(x+s*(w*.5+.042),h*.516,z-.08),
                   (x+s*(w*.5+.042),h*.493,z-.055),(x+s*(w*.5+.042),h*.493,z+.055),
                   (x+s*(w*.5+.042),h*.516,z+.08),(x+s*w*.5,h*.564,z+.08)],.012,edge)
        zf=z-d*.5
        face((x,h*.568,zf-.011),.292,.169,.021,.022,edge)
        face((x,h*.568,zf-.015),.259,.133,.013,.013,paper)
        glyph('03',x-.058,h*.568,zf-.018,.013,ink)
        for i in range(5):
            box((x+.057+i*.011,h*.568,zf-.017),(.006,.077-i*.006,.006),ink)
        for j in (-1,0,1):
            box((x,.177+j*.035,zf-.005),(w-.153,.014,.012),stain)
    trunk(-.60,3.4,.747,.747,.78,'584237',brass)
    trunk(.60,1.844,.60,.639,.55,'49474b',steel)

    # Door attached to the rotating leaf, not the static shell. Hinge-local
    # +X extends from the left spindle to the latch. -Z faces the approach.
    layer('TrainEndDoor')
    mid=.949
    face((mid,-.024,-.031),1.877,2.113,.062,.044,frame,identity,.006,3)
    for side in (-1,1):
        R=identity if side<0 else rot(180)
        def leaf(x,y,d):
            return V((x,y,d*side))
        face(leaf(mid,-.025,.034),1.851,2.090,.012,.034,paint if side<0 else inset,R,.005,2)
        face(leaf(mid,.512,.037),1.837,.916,.011,.026,linen if side<0 else bone,R)
        box(leaf(mid,.001,.035),(1.832,.041,.008),maroon)
        box(leaf(mid,-.043,.036),(1.83,.025,.008),ochre)
        box(leaf(mid,-.983,.037),(1.825,.129,.008),steel)
        for u in (.494,1.396):
            face(leaf(u,.496,.043),.748,.795,.019,.128,steel,R,.005,4)
            face(leaf(u,.496,.047),.702,.75,.014,.106,oil,R,.004,4)
            face(leaf(u,.496,.049),.65,.697,.01,.089,glass,R,.003,4)
            strip(leaf(u,.496,.051),.682,.729,.1,.007,dull,R,3)
            for i in range(2):
                x=u-.179+.079*i
                # Thin, offset reflection bands rather than glowing windows.
                part([leaf(x,.81,.051),leaf(x+.044,.81,.051),leaf(x+.297,.182,.051),
                      leaf(x+.274,.182,.051)],[(0,1,2,3)],glint)
            strip(leaf(u,-.489,.036),.778,.766,.057,.023,maroon if side<0 else frame,R)
            for k in range(-2,3):
                box(leaf(u,-.566+.055*k,.039),(.579,.017,.013),stain if side<0 else rub)
        face(leaf(.952,-.234,.045),.337,.194,.018,.019,oil,R)
        if side<0:
            glyph('03',.953,-.233,-.049,.028,bone)
        else:
            for j in (-1,0,1):
                box(leaf(.947,-.234+.037*j,.052),(.211-.071*abs(j),.013,.015),paper)
        face(leaf(1.715,-.281,.055),.173,.439,.036,.035,frame,R,.01,2)
        face(leaf(1.715,-.291,.061),.116,.335,.012,.047,oil,R)
        sweep([leaf(1.715,-.449,.05),leaf(1.715,-.438,.106),leaf(1.715,-.411,.128),
               leaf(1.715,-.143,.128),leaf(1.715,-.118,.106),leaf(1.715,-.107,.05)],
              .017,brass,10)
        for u in (.095,1.803):
            for y in (-.972,-.018,.94):
                dot(leaf(u,y,.038),side*Z,.012,silver,.006)
    for y in (-.815,-.1,.791):
        tube((.024,y-.08,0),(.024,y+.08,0),.027,steel,12)
        tube((.024,y-.03,0),(.024,y+.03,0),.03,brass,12)


_carriage_fittings()
