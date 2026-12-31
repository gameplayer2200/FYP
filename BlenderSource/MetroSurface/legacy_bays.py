"""Metro platform, floor-level installation pieces in metres, facing +Z.

ArcadeBay and ChargerBay share their machine's model pivot and yaw. DutyDesk
pivots at the centre of its footprint. A separate 320 x 250 mm sign stand fits
at (-.100, .780, .036) on the desk. All three meshes use physical surface
finishes, with no light source and no emissive paint.
"""


def _platform_bays():
    dark = ('201e25', 3)
    iron = '434048'
    grey = '56535b'
    patina = '6c6160'
    trim = ('807975', 2)
    bolt = ('979088', 2)
    bronze = ('856448', 7)
    rust = '724238'
    wine = '63312e'
    red = '8f4235'
    paint = 'a45b47'
    cream = 'cfbf9b'
    faded = 'ab987a'
    ink = '413839'

    def rz(deg):
        return Matrix.Rotation(radians(deg), 3, 'Z')

    def rx(deg):
        return Matrix.Rotation(radians(deg), 3, 'X')

    up = rx(-90)

    def slab(p, w, h, d, c, r=.008, b=.003, m=I):
        # Rolled plate with an eight-sided perimeter, +Z face proud of the rim.
        w, h = w/2, h/2
        r = min(r, h*.76, w*.76)
        b = min(b, r*.75, d*.42)
        rings = [(-d/2, 0), (d/2-b, 0), (d/2, b)] if b else [(-d/2, 0), (d/2, 0)]
        points, faces = [], []
        for z, q in rings:
            a, t = w-q, h-q
            k = r-.5*q
            for x, y in ((a, k-t), (a, t-k), (a-k, t), (k-a, t),
                         (-a, t-k), (-a, k-t), (k-a, -t), (a-k, -t)):
                points.append(V(p) + m @ V((x,y,z)))
        faces.extend([tuple(reversed(range(8))), tuple(range(len(points)-8,len(points)))])
        for i in range(0, len(points)-8, 8):
            for j in range(8):
                u, v = i+j, i+(j+1)%8
                faces.append((u,v,v+8,u+8))
        part(points,faces,c)

    def decal(p, w, h, c, m=I):
        part([V(p) + m @ V((s*w*.5, t*h*.5, 0)) for s,t in
              ((-1,-1),(1,-1),(1,1),(-1,1))], [(0,1,2,3)], c)

    def screw(x,y,z,r=.008):
        tube((x,y,z-.002), (x,y,z+.004), r, trim, 6, r*.84)
        decal((x,y,z+.0045), r*1.1, r*.3, dark, rz(32))

    def anchor(x,z,w,l):
        slab((x,.012,z), w,l,.024,iron,.014,.004,up)
        for i in (-1,1):
            zz = z+i*(l*.5-.022)
            tube((x,.023,zz), (x,.034,zz), .012, bolt, 6, .010)

    def conduit(points, r, c, n=8):
        # Mitred tube bends without a separate pair of caps per segment.
        v, f = [], []
        ps = list(map(V,points))
        for i,p in enumerate(ps):
            t = (ps[min(i+1,len(ps)-1)] - ps[max(0,i-1)]).normalized()
            if i == 0:
                normal = X if abs(t.x)<.8 else Z
            normal = (normal-t*normal.dot(t)).normalized()
            right = t.cross(normal)
            for j in range(n):
                a = 2*pi*j/n
                v.append(p + r*(cos(a)*normal + sin(a)*right))
                if i:
                    u, s = i*n+j, i*n+(j+1)%n
                    f.append((u-n,s-n,s,u))
        f.extend((tuple(reversed(range(n))), tuple(range(len(v)-n,len(v)))))
        part(v,f,c)

    # Two-seat bench. The display stands on a pair of bolted shoes, entirely
    # outside the arcade cabinet, with an unobstructed coin tray and CRT.
    layer('ArcadeBay')
    x = -1.111
    wood = ['5c382e','6a3f32','754739','60392e','704131','5d362b']
    for i in (-1,1):
        u = x+i*.555
        anchor(u,-.331,.136,.205)
        box((u,.94,-.354),(.071,1.826,.077),iron)
        for dy in (.074,.975,1.82):
            slab((u,dy,-.35),.09,.055,.096,patina,.008,.003)
            screw(u,dy,-.302)
        box((u,.54,-.309),(.026,.812,.014),dark)
        anchor(u,.066,.113,.324)
        # Splayed legs and the backrest rail carry the load to the seat beam.
        beam((u,.024,.078),(u,.365,.014),.071,.076,iron)
        beam((u,.164,.045),(u,.351,.253),.042,.038,grey)
        beam((u,.081,.066),(u,.363,-.202),.037,.044,grey)
        box((u,.362,.017),(.074,.065,.507),iron)
        beam((u,.361,-.198),(u,.908,-.291),.05,.055,iron)
        box((u,.824,-.307),(.074,.052,.08),iron)
    box((x,.317,-.057),(1.155,.067,.077),dark)
    box((x,.361,-.061),(.043,.079,.452),iron)
    for j in range(6):
        y = .421 + (.012,.003,0,.004,.012,.021)[j]
        z = -.175+j*.078
        slab((x,y,z),1.224,.071,.044,wood[j],.011,.005,up)
        # The varnish is rubbed away close to the edge only.
        for n,s in enumerate((-1,1)):
            u = x+s*(.24+.07*sin(j*12+n*.68))
            decal((u,y+.0226,z+.019),.142+.072*cos(j+n),.003,'936752',up)
            tube((x+s*.555,y+.021,z),(x+s*.555,y+.024,z),.0065,bronze,6)
    for j in range(4):
        y = .552+j*.101
        z = -.171-j*.017
        slab((x,y,z),1.224,.092,.046,wood[5-j],.014,.006,rx(-9.5))
        for i in (-1,1):
            screw(x+i*.555,y,z+.024)
        decal((x+.185*cos(j*3.3),y+.008,z+.023),.222,.004,'95634e',rx(-9.5))
    for i in (-1,0,1):
        u = x+i*.635
        conduit([(u,.366,.22),(u,.591,.22),(u,.635,.205),
                 (u,.656,.174),(u,.656,-.147),(u,.644,-.182),
                 (u,.618,-.196),(u,.379,-.196)],.019,patina)
        slab((u,.663,.015),.053,.294,.029,wine,.011,.004,up)
        for s in (-1,1):
            box((u-i*.022,.373,.01+s*.209),(.106,.038,.05),grey)
    # Old framed rail map. A two-tone train pictogram and an unlabelled
    # stop diagram avoid giving directions that contradict platform signage.
    slab((x,1.418,-.32),1.34,.826,.078,grey,.039,.011)
    slab((x,1.418,-.278),1.294,.778,.025,dark,.032,.008)
    slab((x,1.418,-.263),1.254,.741,.018,patina,.027,.005)
    slab((x,1.418,-.25),1.224,.71,.012,'b4a388',.02,.003)
    decal((x,1.678,-.243),1.209,.173,wine)
    decal((x,1.578,-.243),1.209,.009,red)
    decal((x,1.11,-.243),1.209,.059,'675653')
    for i in (-1,1):
        for s in (-1,1):
            screw(x+i*.615,1.418+s*.368,-.256)
    # Two cab windows, headlamps and the twin rails below.
    u = x+.487
    slab((u,1.688,-.24),.129,.108,.007,cream,.022,.002)
    for i in (-1,1):
        decal((u+i*.029,1.704,-.235),.051,.041,ink)
        tube((u+i*.038,1.656,-.237),(u+i*.038,1.656,-.234),.009,ink,8)
        decal((u+i*.035,1.627,-.235),.013,.032,cream,rz(-i*33))
    # 03 in an old condensed stencil, flanked by broken line bands.
    for j, mask in enumerate(('1110111','1011011')):
        # top, upper left, upper right, middle, lower left, lower right, base
        u = x+.29-j*.10
        for bit,(a,t,w,h) in zip(mask,[(0,.058,.069,.016),(.03,.029,.015,.049),
            (-.03,.029,.015,.049),(0,0,.069,.016),(.03,-.029,.015,.049),
            (-.03,-.029,.015,.049),(0,-.058,.069,.016)]):
            if bit=='1':
                decal((u+a,1.677+t,-.241),w,h,cream)
    for j in range(3):
        decal((x-.237,1.658+j*.021,-.241),.656,.007,'af795c')
    # Ink underlays on the paper route plan.
    for i in range(8):
        decal((x,1.186+i*.05,-.2425),1.157,.0019,'948670')
    for i in range(12):
        decal((x+.55-i*.10,1.367,-.242),.0019,.425,'948670')
    for i, (a,b,y1,y2,c) in enumerate([
        (.56,.239,1.387,1.387,wine),(.239,.12,1.387,1.268,wine),
        (.12,-.143,1.268,1.268,wine),(-.143,-.365,1.268,1.49,wine),
        (-.365,-.556,1.49,1.49,wine),(.39,.29,1.52,1.42,'50474d'),
        (.29,-.125,1.42,1.42,'50474d'),(-.125,-.345,1.42,1.20,'50474d'),
        (-.345,-.556,1.20,1.20,'50474d')]):
        dz = -.24 + (i>=5)*.001
        beam((x+a,y1,dz),(x+b,y2,dz),.012,.012,c)
    for k,(a,b) in enumerate(((.505,1.387),(.34,1.387),(.16,1.308),(.033,1.268),
            (-.143,1.268),(-.206,1.331),(-.365,1.49),(-.497,1.49),(.094,1.42),
            (-.108,1.42),(-.44,1.20))):
        rad = .03 if k in (1,5) else .018
        tube((x+a,b,-.238),(x+a,b,-.231),rad,ink,12)
        tube((x+a,b,-.2312),(x+a,b,-.2295),rad*.54,cream,10)
    for j in range(4):
        decal((x+.474-j*.134,1.11,-.241),.105,.008,'c1b092')
    # Oxide-red cap, visible from either approach. Rear reinforcement ribs.
    slab((x,1.863,-.323),1.369,.068,.211,wine,.017,.006)
    box((x,1.895,-.321),(1.345,.009,.189),rust)
    slab((x,1.417,-.403),1.221,.741,.025,iron,.025,.006,rot(180))
    for j in range(6):
        box((x+.51-j*.204,1.407,-.423),(.048,.63,.022),grey)

    # Supply cabinet on the opposite side from the charger handpiece.
    # The closed cabinet rear is at Z=-.319. Low arches enter the paving.
    layer('ChargerBay')
    for u in (-.29,.296,.587):
        anchor(u,-.392,.098,.141)
        box((u,.892,-.38),(.064,1.75,.071),iron)
        for y in (.125,.818,1.572):
            box((u,y,-.383),(.081,.072,.098),grey)
            screw(u,y,-.332)
    for y in (.187,.922,1.55):
        box((.141,y,-.36),(.947,.062,.035),grey)
    slab((.132,.962,-.425),.993,1.465,.028,iron,.033,.005,rot(180))
    for i in range(5):
        box((-.289+.205*i,.954,-.445),(.054,1.368,.019),grey)
    for i in (-1,1):
        box((.132+i*.435,.938,-.456),(.030,1.211,.015),dark)
    # Rolled drip lip clears the tilted gauge and the moulded shoulders.
    slab((.153,1.783,-.302),1.018,.315,.032,patina,.024,.005,up)
    box((.153,1.761,-.151),(1.018,.042,.022),rust)
    box((.153,1.758,-.449),(1.018,.048,.022),iron)
    for i in (-1,1):
        box((.153+i*.46,1.745,-.31),(.031,.043,.303),iron)
    for y in (.43,1.18):
        box((.5,y,-.239),(.27,.062,.179),grey)
    slab((.515,.962,-.042),.304,.847,.396,'575359',.026,.014)
    slab((.515,.961,.164),.302,.808,.04,iron,.025,.009)
    slab((.515,.961,.192),.286,.788,.025,'736960',.02,.006)
    # The inspection hatch has a head seal, louvres and a removable key.
    for s in (-1,1):
        for i in (-1,1):
            screw(.515+i*.115,.961+s*.349,.205)
        tube((.661,.95+s*.21,.176),(.661,1.059+s*.21,.176),.015,trim,8)
    slab((.515,1.195,.21),.216,.157,.018,dark,.011,.004)
    decal((.515,1.195,.22),.198,.138,'aa8052')
    # High-voltage imprint, a single flush polygon in the enamel.
    part([(.515+a,1.194+b,.221) for a,b in
          ((.0,.055),(-.041,.055),(-.006,.01),(-.042,.01),
           (.022,-.054),(.001,-.009),(.036,-.009))],
         [(0,1,2,5,6),(2,3,4,5)],dark)
    for i in range(6):
        y = .644+i*.026
        decal((.515,y,.205),.223,.015,dark)
        box((.515,y+.006,.21),(.224,.007,.016),patina,rx(-20))
    slab((.514,.87,.209),.175,.063,.015,patina,.01,.002)
    decal((.514,.87,.217),.153,.046,cream)
    for j in range(13):
        decal((.581-j*.011,.87,.218),(.006,.003,.003,.008)[j%4],.031,ink)
    tube((.425,1.016,.203),(.425,1.016,.218),.024,dark,12)
    tube((.425,1.016,.217),(.425,1.016,.222),.018,trim,10)
    decal((.425,1.016,.223),.006,.023,ink)
    # Two heavy floor conduits, a smaller earth wire and mechanical strain relief.
    for j in (-1,1):
        u = .51+j*.072
        tube((u,.012,.023),(u,.576,.023),.025,dark,10)
        tube((u,.004,.023),(u,.043,.023),.054,iron,10,.042)
        tube((u,0,.023),(u,.008,.023),.063,grey,10)
        for y in (.045,.454,.504):
            tube((u,y,.023),(u,y+.046,.023),.033,bronze if y==.454 else grey,8)
        tube((u,.532,.023),(u,.563,.023),.041,trim,6)
    for y in (.161,.378):
        box((.51,y,-.019),(.222,.037,.043),grey)
        for j in (-1,1):
            box((.51+j*.072,y,.033),(.068,.025,.054),patina)
            screw(.51+j*.072,y,.06)
    conduit([(.63,.541,.095),(.63,.435,.095),(.623,.404,.09),(.592,.394,.087),
             (.439,.394,.087),(.399,.364,.087),(.392,.218,.07),(.369,.179,.034),
             (.305,.169,.011)],.011,'845742')
    for j in (0,1):
        u = .456+j*.111
        conduit([(u,1.365,-.129),(u,1.515+j*.079,-.129),
                 (u-.018,1.542+j*.079,-.129),(u-.052,1.551+j*.079,-.129),
                 (.301,1.551+j*.079,-.129)],.021,grey if j else dark)
        tube((u,1.372,-.129),(u,1.422,-.129),.032,bronze,8)
    box((.513,1.451,-.13),(.196,.028,.058),patina)

    # Compact sheet-metal clerk's desk. The drawers flank an open knee well.
    # Standing and flat records are independent interactive objects. Never bake
    # those meshes into the furniture: centre X=-.100 and X=.292 respectively.
    layer('DutyDesk')
    for s in (-1,1):
        for t in (-1,1):
            u,z = .46*s,.197*t
            slab((u,.024,z),.087,.084,.048,dark,.012,.003,up)
            box((u,.399,z),(.055,.695,.054),iron)
            box((u,.078,z),(.068,.075,.066),grey)
            slab((u,.127,z+.028),.043,.019,.006,patina,.004,.001)
        box((.46*s,.178,0),(.04,.047,.392),grey)
    box((0,.712,-.2),(.899,.068,.036),iron)
    box((0,.325,-.193),(.905,.041,.046),iron)
    slab((0,.506,-.187),.903,.386,.035,'514a4c',.012,.004)
    for i in (-1,1):
        box((.393*i,.499,-.215),(.025,.342,.022),grey)
        box((.455*i,.698,0),(.046,.077,.466),patina)
    # Small filing pedestal and two pulls with index cards.
    slab((.292,.477,.008),.309,.501,.417,'52494a',.017,.007)
    for j in range(2):
        y = .359+.239*j
        slab((.292,y,.21),.298,.231,.036,dark,.012,.004)
        slab((.292,y,.229),.285,.218,.025,'70453b',.014,.005)
        slab((.292,y+.018,.248),.132,.051,.014,iron,.008,.002)
        decal((.292,y+.018,.256),.114,.031,faded)
        decal((.291,y+.02,.2565),.081 if j else .06,.004,ink,rz(3-j*8))
        box((.292,y-.023,.252),(.132,.022,.031),bronze,rx(15))
        for s in (-1,1):
            screw(.292+s*.087,y-.014,.243)
    # The drawer lip remains inside the rounded counter overhang.
    slab((-.151,.669,.202),.546,.096,.049,grey,.009,.004)
    slab((-.148,.665,.232),.163,.026,.024,patina,.006,.002)
    slab((0,.734,0),1.045,.514,.042,iron,.033,.008,up)
    slab((0,.758,0),1.06,.53,.033,'775143',.032,.004,up)
    slab((0,.775,0),1.047,.517,.01,'836050',.033,.003,up)
    for s in (-1,1):
        box((s*.431,.748,.264),(.097,.009,.004),patina)
    # In-tray: dark-spined folders and a clipped retaining strap.
    slab((-.388,.799,-.06),.204,.327,.038,'413e41',.015,.005,up)
    for i,c in enumerate(('8b7157','ac9775','735049')):
        q = .818+.018*i
        slab((-.388,q,-.085),.171,.246,.012,'b29f7d',.007,.002,up)
        slab((-.387,q+.008,-.085),.18,.25,.006,c,.007,.002,up)
        box((-.474,q,-.085),(.009,.017,.249),c)
        box((-.339-i*.029,q+.006,.044),(.042,.004,.022),c)
    decal((-.382,.866,-.084),.121,.078,faded,up)
    for i in range(3):
        decal((-.386+i*.008,.867,-.061-i*.018),.085-i*.011,.005,ink,up)
    box((-.388,.864,.004),(.188,.009,.018),'543a34')
    for s in (-1,1):
        box((-.388+s*.095,.833,.004),(.008,.069,.018),'543a34')
    # Short pencil left loose by the attendant, on the station side of the tray.
    tube((-.47,.786,.169),(-.334,.786,.15),.006,bronze,6)
    tube((-.334,.786,.15),(-.321,.786,.148),.006,cream,6,.001)
    tube((-.482,.786,.171),(-.463,.786,.168),.0066,red,6)

    # Pressed work screen bolted to the back of the desk. The chamfered crest
    # is above the reader's line of sight to the two independent records.
    for s in (-1,1):
        u = .457*s
        anchor(u,-.312,.088,.108)
        box((u,.664,-.321),(.051,1.291,.048),iron)
        for y in (.24,.684):
            box((u,y,-.257),(.052,.047,.093),patina)
            box((u,y,-.343),(.061,.059,.018),grey)
        for y in (.095,.719,1.081):
            box((u,y,-.321),(.068,.039,.069),bronze)
        box((u,1.18,-.32),(.063,.235,.063),rust)
    slab((0,.657,-.323),.875,.935,.032,'4d4141',.041,.005)
    for i in range(10):
        x = (i-4.5)*.082
        slab((x,.664,-.341),.057,.856,.012,'574849',.014,.003,rot(180))
        box((x,.944,-.305),(.007,.322,.011),'68504a')
    box((0,.765,-.303),(.937,.041,.059),rust)
    box((0,1.105,-.298),(.951,.048,.053),patina)
    box((0,1.114,-.27),(.94,.009,.011),bronze)

    # Index-card pockets with a folded lip, staggered card edges and punched
    # holes. These sit behind the flat log, clear of the standing notice.
    slab((.224,.953,-.287),.392,.21,.024,iron,.011,.003)
    for j in range(4):
        u = .089+.09*j
        h = (.115,.129,.104,.123)[j]
        box((u,.963,-.273),(.084,.169,.008),dark)
        slab((u,.918+h*.5,-.267),.068,h,.007,cream if j!=2 else faded,.007,0)
        decal((u,.903+h,-.263),.055,.009,red if j!=2 else ink)
        for i in range(2):
            decal((u,.891+h-i*.011,-.262),.039-i*.01,.004,ink)
        slab((u,.924,-.26),.083,.091,.018,'7a4b3c',.01,.003)
        box((u,.967,-.25),(.082,.013,.014),bronze)
        tube((u,.922,-.252),(u,.922,-.247),.01,dark,8)
    # Small attendance toggle: old enamel tracks, one red and two ivory pegs.
    slab((-.31,.997,-.285),.217,.142,.032,'584d4e',.018,.003)
    for j in range(3):
        u = -.25-.06*j
        slab((u,1.002,-.269),.024,.1,.012,dark,.011,.003)
        y = .976 if j==1 else 1.032
        tube((u,y,-.266),(u,y,-.25),.018,bronze,10)
        tube((u,y,-.251),(u,y,-.238),.014,red if j==1 else cream,10,.011)

    # Number flaps in a separate cast-metal bezel. The enameled name strip
    # reads 值班台 and has no dependency on a UI font or an atlas.
    slab((0,1.27,-.316),.998,.346,.076,iron,.078,.011)
    slab((0,1.27,-.276),.952,.299,.029,'7e573f',.062,.006)
    slab((0,1.27,-.257),.929,.274,.016,'542b2c',.053,.004)
    slab((-.135,1.27,-.248),.524,.222,.008,cream,.021,.002)
    slab((-.135,1.27,-.242),.512,.208,.008,'722f2c',.017,.002)
    slab((.278,1.27,-.246),.266,.227,.021,iron,.017,.004)
    for i in (-1,1):
        screw(i*.432,1.27,-.249)
        for j in range(3):
            box((-.426,1.27+i*(.029+.012*j),-.248),(.026,.006,.007),bronze)
    for j, mask in enumerate(('1110111','1011011')):
        u = .337-j*.118
        for s in (-1,1):
            slab((u,1.27+s*.045,-.232),.108,.086,.014,dark,.008,.001)
        for bit,(a,t,w,h) in zip(mask,[(0,.07,.07,.018),(.031,.037,.018,.064),
            (-.031,.037,.018,.064),(0,0,.073,.02),(.031,-.037,.018,.064),
            (-.031,-.037,.018,.064),(0,-.07,.07,.018)]):
            if bit=='1':
                decal((u+a,1.27+t,-.224),w,h,cream)
        decal((u,1.27,-.223),.108,.004,iron)
        for s in (-1,1):
            tube((u+s*.044,1.27,-.225),(u+s*.058,1.27,-.225),.009,bronze,8)

    def mark(x, strokes):
        for stroke in strokes:
            for (a,b),(c,d) in zip(stroke,stroke[1:]):
                p = (x+.009*(8-(a+c)*.5),1.27+.009*(8-(b+d)*.5),-.237)
                decal(p,.009*sqrt((a-c)**2+(b-d)**2)+.006,.0105,
                      'e0cba7',rz(math.degrees(atan2(b-d,a-c))))
    mark(.041, [
        [(4,1),(3,4),(1,7)],[(2.8,4.5),(2.8,15)],
        [(5,3),(15,3)],[(10,1),(10,5.5)],[(6.4,14.5),(6.4,5.5),(13.5,5.5),(13.5,14.5)],
        [(6.4,8.5),(13.5,8.5)],[(6.4,11.5),(13.5,11.5)],[(4.5,14.5),(15.2,14.5)]])
    mark(-.135, [
        [(1,2.5),(5,2.5)],[(3,2.5),(3,12.6)],[(1.3,7.4),(4.6,7.4)],[(.8,13.5),(5,12)],
        [(6.4,4),(6,10)],[(8.6,1.2),(8.6,8),(8,12),(6,14.8)],
        [(10.5,2.5),(15,2.5)],[(12.7,2.5),(12.7,14)],[(10.8,7.7),(14.6,7.7)],
        [(10,14),(15.3,14)]])
    mark(-.311, [
        [(6.5,1),(4.2,4.4),(1.7,6.5),(13.5,5.8)],[(10.6,2.1),(14.7,7)],
        [(3.2,14.9),(3.2,9),(12.9,9),(12.9,14.9)],[(3.3,14.2),(12.8,14.2)]])


_platform_bays()
