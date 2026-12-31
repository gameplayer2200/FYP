"""Station hardware in metres. Run in the Metro hardparts namespace.

Attach the cabinet and case at their model roots. Keep the original game
display, marquee and 11:55 tile. Signal uses the original status-lamp
material. The clock hands are local to their existing rotating pivots.
"""


def _arcade_and_clocks():
    # Finish bytes are interpreted by FYP/Metro/Instrument.
    iron, steel, nickel = ('47565d', 2), ('849697', 2), ('b0bfba', 2)
    brass, copper = ('c3945c', 7), ('905034', 7)
    dark, coal, seam = '2b383e', ('1b2429', 3), ('090f13', 3)
    teal, marine, pale = '277373', '18404a', '98baaf'
    ivory, bone, orange = 'cecdb8', '969e90', 'da6b36'
    tile, luminous = ('c3d2c5', 6), ('5fc4c3', 1)
    I = rot()

    def tilt(deg):
        return Matrix.Rotation(radians(deg), 3, 'X')

    def roll(deg):
        return Matrix.Rotation(radians(deg), 3, 'Z')

    def rect(w, h, r, steps=1):
        # Rounded return at each corner, winding towards the operator (+Z).
        w, h = w / 2, h / 2
        r = min(r, w * .97, h * .97)
        return [(x + r * cos(a), y + r * sin(a))
                for i, (x, y) in enumerate(((w-r, r-h), (w-r, h-r), (r-w, h-r), (r-w, r-h)))
                for a in ((i - 1 + k / steps) * pi / 2 for k in range(steps+1))]

    def loft(p, rings, c, R=I, closed=True):
        """Bridge equal-sized contours, leaving the centre open for a bezel."""
        v, f = [], []
        n = len(rings[0])
        for level, ring in enumerate(rings):
            v.extend(V(p) + R @ V(t) for t in ring)
            if level:
                for j in range(n):
                    a = (level-1)*n + j
                    b = (level-1)*n + (j+1) % n
                    f.append((a, b, b+n, a+n))
        if closed:
            f.extend((tuple(range(n-1, -1, -1)), tuple(range(len(v)-n, len(v)))))
        part(v, f, c)

    def plate(p, shape, d, c, b=0, R=I):
        def rim(z):
            return [(x, y, z) for x, y in shape]
        rings = [rim(-d), rim(-b)]
        if b:
            # Constant-width mitres, including the inward bend below the CRT.
            def normal(a, q):
                return V((a[1]-q[1], q[0]-a[0])).normalized()
            cap = []
            for i, q in enumerate(shape):
                u, v = normal(shape[i-1], q), normal(q, shape[(i+1) % len(shape)])
                t = V(q) + (u + v) * (b / max(.35, 1 + u.dot(v)))
                cap.append((t.x, t.y, 0))
            rings.append(cap)
        loft(p, rings, c, R)

    def pad(p, w, h, d, c, r=.008, b=.002, R=I, steps=1):
        plate(p, rect(w, h, r, steps), d, c, b, R)

    def bezel(p, w, h, lip, c, R=I, r=.009, depth=.011):
        # w and h are the clear aperture in the plane of the original screen.
        def band(t, z):
            return [(x,y,z) for x,y in rect(w+t*2, h+t*2, r+t, 3)]
        loft(p, [band(lip, -.014), band(lip, depth*.5), band(lip*.77, depth),
                 band(lip*.42, depth), band(0, 0), band(0, -.014)], c, R, False)

    def turned(p, profile, c, R=I, n=20, closed=True):
        circles = [[(r*cos(j*2*pi/n), r*sin(j*2*pi/n), z) for j in range(n)]
                   for z, r in profile]
        loft(p, circles, c, R, closed)

    def fastener(p, r, R=I):
        turned(p, [(-.003, r), (0, r), (.0013, r*.78)], steel, R, 8)
        box(V(p) + R @ V((0, 0, .0017)), (1.13*r, .31*r, .0011), seam, R @ roll(32))

    # Arcade cabinet. Bent pressed cheeks flank an inset centre carcass.
    layer("ArcadeCabinet")
    sidewall = [
        (-.394, .109), (-.367, .067), (.318, .067), (.347, .097),
        (.347, .574), (.361, .646), (.400, .703), (.506, .764),
        (.536, .794), (.536, .873), (.515, .895), (.313, .930),
        (.270, .963), (.105, 1.463), (.112, 1.492), (.214, 1.541),
        (.237, 1.577), (.179, 1.755), (.148, 1.770), (-.337, 1.770),
        (-.371, 1.755), (-.394, 1.708)]
    # Meet the cheeks at their inner edges. The same contour runs down
    # both colours, so even a small overlap shows along the whole seam.
    inside = .349 - .036
    plate((inside, 0, 0), [(-z,y) for z,y in reversed(sidewall)], 2*inside, dark, 0, rot(90))
    deck = tilt(-80.5)
    up = tilt(-90)
    pad((0,.073,-.02), .684,.733,.073, coal, .055,.008,up,3)
    pad((0,.098,-.02), .690,.748,.035, iron, .058,.007,up,3)
    for s in (-1,1):
        R = rot(90*s)
        def side(p):
            return [(-s*z, y) for z,y in (reversed(p) if s > 0 else p)]
        plate((s*.349,0,0), side(sidewall), .036, ivory,.009,R)
        # Teal inset service cover, keyed into the shoulder near the display.
        inset = [(-.353,.15), (-.316,.111),(.264,.111),(.306,.154),(.306,.600),
                 (.325,.688),(.389,.742),(.468,.790),(.488,.844),(.289,.884),
                 (.223,.950),(.055,1.461),(.070,1.527),(.165,1.583),(.132,1.700),
                 (.103,1.722),(-.308,1.722),(-.353,1.682)]
        plate((s*.352,0,0), side(inset), .006, teal,.002,R)
        for y,z in ((.150,-.308),(.150,.261),(.83,.422),(1.674,.090),(1.674,-.312)):
            fastener((s*.353,y,z),.009,R)
        # One continuous line links the two route markers on the side.
        for dz,w,col in ((0,.047,marine),(.056,.011,ivory)):
            path = [(.153+dz,.115),(.153+dz,.467),(-.235+dz,.855),(-.235+dz,1.718)]
            strip = [(s*.353, y, z + k*w/2) for z,y in path for k in (-1,1)]
            quads = [(i,i+1,i+3,i+2) for i in (0,2,4)]
            part(strip, [q[::-1] if s > 0 else q for q in quads], col)
        for z,y in ((.153,.404),(-.235,1.596)):
            turned((s*.354,y,z), [(-.002,.047),(.002,.047),(.004,.041)], ivory,R)
            turned((s*.358,y,z), [(-.002,.025),(.002,.023)], marine,R)
        # Side enamel crest: an angular snake chasing a single orange pixel.
        p = V((s*.354,1.152,-.077))
        turned(p, [(-.002,.156),(.002,.156),(.004,.152)], ivory,R,40)
        turned(p, [(.003,.142),(.005,.142)], marine,R,40)
        for x,y,w,h in ((-.057,-.069,.080,.026),(-.084,-.038,.026,.038),
                        (-.027,-.006,.140,.026),(.030,.029,.026,.044),
                        (0,.064,.088,.026),(-.059,.064,.036,.043)):
            box(p+R@V((x,y,.007)),(w,h,.003),pale,R)
        box(p+R@V((-.064,.071,.009)),(.010,.010,.002),seam,R)
        box(p+R@V((.085,.012,.007)),(.032,.032,.004),orange,R)
        for k in range(6):
            box((s*.353,.248+k*.025,-.158), (.004,.013,.224), marine)
            box((s*.356,.254+k*.025,-.158), (.006,.004,.211), pale)

    # The two retained emissive quads define these exact tilted planes.
    crt = tilt(-17.81889)
    screen = V((0,1.220,.222))
    pad(screen-crt@V((0,0,.006)), .626,.559,.070,coal,.026,.005,crt,3)
    bezel(screen+crt@V((0,0,.003)),.464,.324,.035,iron,crt,.014,.013)
    bezel(screen,.444,.304,.010,seam,crt,.004,.005)
    for s in (-1,1):
        for j in (-1,1):
            fastener(screen+crt@V((s*.283,j*.217,-.005)), .007,crt)
        for k in range(8):
            x = s*(.099+k*.019)
            pad(screen+crt@V((x,.230,-.004)),.009,.044,.004,seam,.004,.0006,crt)
    # A shallow integral cowl shades the glass without occluding the game.
    hood = tilt(-18.43495)
    marquee = V((0,1.670,.228))
    pad(marquee-hood@V((0,0,.006)),.642,.206,.069,teal,.021,.006,hood,3)
    bezel(marquee,.573,.153,.019,steel,hood,.004,.007)
    for s in (-1,1):
        box(screen+crt@V((s*.273,0,-.003)),(.007,.295,.007),bone,crt)
        for j in range(3):
            box(screen+crt@V((s*(.051+j*.017),-.232,-.002)),(.008,.026,.004),orange,crt@roll(-25))

    # Die-cast control deck, one gaitered lever and two spring buttons.
    console = V((0,.925,.408))
    def key(x, y, z):
        return console+deck@V((x, y, z))
    pad(console, .640,.260,.081,teal,.027,.009,deck,3)
    pad(key(0,0,.004), .588,.225,.007,iron,.028,.002,deck,3)
    pad(key(0,0,.008), .574,.213,.006,dark,.025,.002,deck,3)
    for s in (-1,1):
        for j in (-1,1):
            fastener(key(s*.263,j*.081,.009), .006,deck)
    lever = key(.160,0,.009)
    turned(lever,[(-.005,.065),(.003,.065),(.007,.059)],brass,deck,28)
    turned(lever,[(.006,.055),(.011,.055),(.013,.044),(.018,.046),(.022,.036),
                  (.027,.038),(.032,.027),(.036,.027),(.039,.014)],coal,deck,20)
    turned(lever,[(.035,.010),(.069,.010)],nickel,deck,14)
    turned(lever,[(.061,.015),(.066,.023),(.078,.031),(.090,.033),
                  (.102,.030),(.113,.022),(.118,.010)],orange,deck,20)
    for i in range(4):
        angle = i*pi/2
        box(key(.16+.076*cos(angle),.076*sin(angle),.010),
            (.012,.007,.002),ivory,deck@roll(i*90))
    for x,y,c in ((-.111,.013,ivory),(-.207,-.009,orange)):
        p = key(x,y,.009)
        turned(p,[(0,.042),(.006,.042),(.009,.039)],seam,deck,24)
        turned(p,[(.008,.035),(.012,.035),(.014,.032)],nickel,deck,24)
        turned(p,[(.013,.030),(.022,.030),(.026,.026),(.028,.021)],c,deck,24)
    # Mechanical status bar, visible at standing height. Its renderer is
    # maintained by MetroArcadeStatusLamp rather than fixed vertex glow.
    pad(screen+crt@V((0,-.228,-.002)), .074,.042,.011,seam,.007,.002,crt)
    layer("ArcadeSignal")
    for x in (-.021,0,.021):
        pad(screen+crt@V((x,-.228,.002)),.016,.022,.007,luminous,.003,.001,crt)
    layer("ArcadeCabinet")
    # Cashbox. Channel below the coin return leaves (0,.30,.46) free.
    pad((0,.828,.543),.635,.089,.031,coal,.017,.005,I,3)
    pad((0,.828,.546),.539,.042,.007,iron,.010,.002)
    for s in (-1,1):
        for k in range(10):
            box((s*(.069+k*.019),.828,.547),(.008,.024,.004),seam)
    pad((0,.407,.354),.607,.593,.041,marine,.038,.006,I,3)
    pad((0,.414,.364),.369,.501,.015,coal,.027,.003,I,2)
    pad((0,.414,.373),.346,.477,.013,iron,.021,.005,I,2)
    for s in (-1,1):
        for j in (-1,1):
            fastener((.149*s,.412+.21*j,.374),.009)
        x = s*.074
        pad((x,.521,.386),.112,.171,.021,coal,.014,.004)
        pad((x,.528,.392),.086,.132,.010,brass,.012,.003)
        pad((x,.542,.398),.036,.085,.010,steel,.006,.002)
        box((x,.542,.400),(.009,.060,.005),seam)
        box((x,.483,.397),(.051,.014,.012),orange)
        pad((s*.249,.412,.359),.060,.405,.010,dark,.014)
        for j in range(9):
            box((s*.249,.260+j*.038,.360),(.042,.012,.005),seam)
    bezel((0,.311,.379),.224,.122,.023,steel,depth=.014)
    pad((0,.311,.376),.231,.128,.009,seam)
    for s in (-1,1):
        box((s*.113,.289,.413),(.014,.072,.072),iron)
    pad((0,.249,.411),.243,.085,.013,steel,.013,.003,up)
    pad((0,.254,.454),.242,.024,.014,brass,.007)
    for i in range(9):
        box(((i-4)*.021,.251,.407),(.007,.005,.057),dark)
    # Lockable rear service panel and louvres.
    back = rot(180)
    pad((0,.871,-.399),.526,1.371,.010,iron,.031,.003,back,2)
    pad((0,.859,-.401),.494,1.339,.007,dark,.019,.002,back)
    for j in range(10):
        box((0,1.110+j*.035,-.403),(.370,.018,.007),seam)
        box((0,1.118+j*.035,-.408),(.366,.008,.016),iron,tilt(-18))
    turned((0,.318,-.403),[(0,.032),(.005,.032),(.008,.027)],brass,back)
    box((0,.318,-.413),(.036,.007,.005),coal,back)

    # The last service indicator is the original 300 x 157 mm atlas cut.
    # Keep it distinct from the reversing mechanical movement beside it.
    layer("StationClockCase")
    pad((.002,0,.021),.783,.421,.111,iron,.077,.012,I,4)
    pad((.002,0,.027),.774,.405,.028,coal,.068,.005,I,4)
    pad((.002,0,.037),.756,.390,.025,teal,.060,.007,I,4)
    pad((.172,0,.045),.340,.332,.014,marine,.025,.003,I,3)
    pad((.170,0,.048),.321,.188,.009,seam,.010)
    bezel((.170,0,.052),.303,.166,.013,steel,r=.002,depth=.0027)
    for j in range(12):
        box((.17+(j-5.5)*.021,-.129,.047),(.010,.036,.005),seam,roll(-19))
    for s in (-1,1):
        box((.17+s*.093,.132,.047),(.095,.011,.005),bone)
        box((.17+s*.010,.132,.049),(.010,.032,.007),ivory,roll(32))
        for j in (-1,1):
            fastener((s*.337,j*.157,.038),.007)
    dial = V((-.170,0,0))
    # Stepped retaining ring and gasket. The face is behind both hand planes.
    turned(dial,[(.031,.180),(.046,.181),(.049,.177),(.051,.170)],coal,I,64)
    turned(dial,[(.047,.181),(.061,.181),(.066,.176),(.066,.171),
                 (.062,.167),(.053,.167)],brass,I,64,False)
    turned(dial,[(.048,.165),(.053,.165)],tile,I,64)
    for i in range(60):
        t = i*pi/30
        r = .146 if i%5 == 0 else .155
        c = orange if i == 15 else seam
        w,h = ((.014,.032) if i%15 == 0 else (.009,.026)) if i%5 == 0 else (.0034,.010)
        box(dial + V((-r*sin(t),r*cos(t),.054)),(w,h,.0015),c,roll(i*6))
    # Only four figures on the dial, with the same squared strokes as the screen.
    segs = [(0,2,2,.36),(1,1,.36,2),(1,-1,.36,2),(0,-2,2,.36),
            (-1,-1,.36,2),(-1,1,.36,2),(0,0,2,.36)]
    for x,y,digit in ((.014,.105,1),(-.013,.105,2),(-.107,0,3),(0,-.105,6),(.107,0,9)):
        for i in {1:(1,2),2:(0,1,6,4,3),3:(0,1,2,3,6),
                  6:(0,5,4,3,2,6),9:(0,1,2,3,5,6)}[digit]:
            u,v,w,h = segs[i]
            box(dial+V((x-u*.009,y+v*.008,.054)),(w*.009,h*.008,.0016),marine)
    for s in (-1,1):
        box(dial+V((s*.028,-.057,.054)),(.043,.004,.0015),teal)
    turned(dial,[(.052,.014),(.057,.014)],brass,I,24)
    # Rear movement access and a raised seam around the winding key.
    turned((-.17,0,-.09),[(-.01,.161),(.01,.161),(.019,.151)],marine,back,36)
    turned((-.17,0,-.09),[(.018,.069),(.026,.067),(.030,.052)],iron,back,28)
    turned((-.17,0,-.09),[(.029,.024),(.039,.024)],brass,back,12)
    box((-.17,0,-.133),(.028,.008,.009),coal,back)
    for j in range(8):
        box((.176,.108-.031*j,-.090),(.251,.015,.007),seam)
        box((.176,.114-.031*j,-.098),(.247,.007,.019),steel,tilt(-18))
    for s in (-1,1):
        for j in (-1,1):
            fastener((s*.328,j*.145,-.091),.009,back)

    # The pole spans exactly 3.72 m from clock centre to the platform.
    # 140 mm collider stays unchanged. No geometry extends beneath the floor.
    foot = V((0,-3.720,0))
    turned(foot,[(0,.101),(.026,.101),(.048,.091),(.061,.068)],iron,up,24)
    turned(foot,[(.048,.070),(.065,.073),(.296,.073),(.331,.063)],marine,up)
    turned(foot,[(.316,.059),(.346,.062),(3.361,.062),(3.441,.070)],iron,up)
    for j in range(8):
        a = j*pi/4
        box(foot+V((.061*sin(a),1.850,.061*cos(a))),(.015,2.975,.005),coal,rot(45*j))
    for z in (.330,.915,2.733,3.355):
        turned(foot,[(z-.026,.062),(z-.022,.068),(z+.023,.068),(z+.027,.061)],steel,up)
        turned(foot,[(z-.005,.069),(z+.006,.069)],copper,up)
    turned(foot,[(3.381,.069),(3.415,.084),(3.499,.084),(3.536,.101)],marine,up)
    pad((0,-.226,.054),.307,.072,.137,iron,.022,.005,I,2)
    for s in (-1,1):
        fastener((s*.121,-.225,.055),.013)
        beam((s*.051,-.410,-.011),(s*.206,-.186,-.011),.031,.034,steel)
        fastener((s*.261,-.160,.046),.007)

    # Both meshes have local origin at the original motion component's pivot.
    layer("StationClockHour")
    plate((0,0,.012),[(-.009,-.028),(.009,-.028),(.014,.018),(.011,.091),
                      (0,.107),(-.011,.091),(-.014,.018)],.005,seam,.001)
    box((0,.061,.0125),(.006,.047,.0013),brass)
    turned((0,0,0),[(.008,.019),(.014,.019),(.015,.016)],iron,I,20)
    layer("StationClockMinute")
    plate((0,0,.022),[(-.005,-.034),(.005,-.034),(.008,.019),(.005,.139),
                      (0,.148),(-.005,.139),(-.008,.019)],.005,marine,.001)
    box((0,.114,.0226),(.008,.041,.0015),orange)
    turned((0,0,0),[(.014,.011),(.023,.014),(.027,.012)],brass,I,20)
    turned((0,0,0),[(.026,.007),(.029,.006)],coal,I,12)


_arcade_and_clocks()
