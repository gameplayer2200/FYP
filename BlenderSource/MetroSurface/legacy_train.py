"""Decommissioned city unit 0315. Fixed carbody for the Metro surface.

Axes in Unity metres relative to (-41.5, 94.35, 175). The powered end door
rotates independently about (-.95, 1.10, -5). The opposite end is a sealed
driving cab. The side doors have no gameplay role and remain closed.
Executed in the MetroReverse/hardparts.py namespace by retrofit.py.
"""


def _tail_car():
    layer('TailCarShell')
    # Two-tone rolled steel, oxidised steel runners, strips of mineral glass.
    oxide, claret, touchup, redlip = '853e36', '582a2a', '753933', '9b4d3b'
    coach, buff, putty, soot = 'c5b799', 'a99984', '817367', '433c43'
    paint, abrasion, drain = 'd6c9aa', '9c7663', '673328'
    rubber, void = ('211f27', 3), ('11121b', 3)
    iron, nickel, zinc, wear = ('35343d', 2), ('8a8381', 2), ('655e5c', 2), ('aaa492', 2)
    brass = ('9e713b', 7)
    glass, shade, glint = ('242632', 4), ('161924', 4), ('3b3c47', 4)
    red, light, reflector = ('ce3427', 1), ('e6bf80', 1), ('e3d4b5', 6)
    rng = random.Random(31597)

    def outline(w, h, r, count=3):
        r = min(r, .495 * min(w, h))
        return [(a * (w / 2 - r) + r * cos(t), b * (h / 2 - r) + r * sin(t))
                for j, (a, b) in enumerate(((1, -1), (1, 1), (-1, 1), (-1, -1)))
                for k in range(count + 1) for t in [pi / 2 * (j - 1 + k / count)]]

    class Face:
        """U is right as seen by someone looking straight at this skin."""
        def __init__(self, origin, u, v=Y):
            self.o, self.u, self.v = V(origin), V(u), V(v)
            self.n = self.v.cross(self.u)
            self.basis = Matrix((-self.u, self.v, self.n)).transposed()

        def p(self, u, v, d):
            return self.o + self.u * u + self.v * v + self.n * d

        def block(self, u, v, d, w, h, depth, c):
            box(self.p(u, v, d), (w, h, depth), c, self.basis)

        def skin(self, u, w, depth, bottom, sections):
            # A single folded skin with colour breaks, no overlapping box ends.
            def row(y):
                return [self.p(u+dx, y, z) for dx,z in
                        ((-w*.5,0),(-w*.5,-depth),(w*.5,-depth),(w*.5,0))]
            base = row(bottom)
            part(base, [(3,2,1,0)], sections[0][1])
            for top, finish in sections:
                upper = row(top)
                part(base+upper, [(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)], finish)
                base = upper
            part(base, [(0,1,2,3)], sections[-1][1])

        def stripe(self, a, b, width, d, c):
            # One visible face. Keep the skin on the passenger side of the plane.
            x1, y1 = a
            x2, y2 = b
            k = width / (2 * math.hypot(x2 - x1, y2 - y1))
            i, j = (y1 - y2) * k, (x2 - x1) * k
            self.patch([(x1-i, y1-j), (x1+i, y1+j), (x2+i, y2+j), (x2-i, y2-j)], d, c)

        def patch(self, xy, d, c):
            n = len(xy)
            signed = sum(u*b-v*a for (u, v), (a, b) in zip(xy, xy[1:] + xy[:1]))
            part([self.p(x, y, d) for x, y in xy],
                 [tuple(range(n)) if signed < 0 else tuple(reversed(range(n)))], c)

        def loft(self, u, v, w, h, r, rings, cap=None, segs=3):
            # Pairs of neighbouring sections form chamfers, returns or rebates.
            verts = []
            n = 4 * (segs + 1)
            for i, (z, t, c) in enumerate(rings):
                row = [self.p(u + x, v + y, z)
                       for x, y in outline(w-2*t, h-2*t, max(.003, r-t), segs)]
                if i:
                    part(verts + row, [(j, j+n, (j+1) % n+n, (j+1) % n) for j in range(n)], c)
                verts = row
            if cap is not None:
                part(verts, [tuple(reversed(range(n)))], cap)

        def disk(self, u, v, d, r, length, c, n=12, outer=None):
            tube(self.p(u,v,d-length), self.p(u,v,d), r, c, n, outer)

        def seal(self, u, v, w, h, r, d, mask, edge):
            self.loft(u, v, w, h, r, [
                (d-.013, .000, None), (d+.009, .000, mask),
                (d+.020, .012, edge), (d+.020, .032, edge),
                (d+.011, .042, rubber), (d+.011, .051, void),
                (d-.007, .057, rubber)], segs=3)

        def pane(self, u, v, w, h, d, transom=True):
            r = .119 if w > 1 else .082
            self.seal(u,v,w,h,r,d,iron,zinc)
            self.patch([(u+x,v+y) for x,y in outline(w-.098,h-.100,r-.048)], d-.004, glass)
            # Dark shade at the head and a split hopper light in the upper sash.
            ww, hh = w/2-.061, h/2-.066
            self.patch([(u-ww+.048,v+hh), (u+ww-.048,v+hh),
                        (u+ww-.007,v+hh-.11), (u-ww+.008,v+hh-.073)], d-.002, shade)
            if transom:
                self.block(u,v+hh-.19,d+.004,2*ww+.023,.031,.023,rubber)
                self.block(u,v+hh-.18,d+.015,2*ww,.009,.006,nickel)
                self.block(u,v+hh-.21,d+.017,.09,.047,.019,iron)
            self.stripe((u-ww+.036,v-hh+.035),(u+ww-.035,v-hh+.035),.009,d-.001,glint)
            self.stripe((u-ww+.022,v-.17),(u-ww+.022,v+.09),.012,d-.001,glint)

        def bolts(self, u, v, w, h, d, r=.012):
            for i in (-1, 1):
                for j in (-1, 1):
                    self.disk(u + i*w*.5, v + j*h*.5, d+.004, r, .009, iron, 6, r*.74)

        def vents(self, u, v, d, w, h, count):
            self.loft(u, v, w, h, .025, [(d-.003, 0, None), (d+.010, .009, zinc)], void, 1)
            for j in range(count):
                self.block(u, v+(j-(count-1)*.5)*(h-.028)/count,
                           d+.017, w-.037, (h-.028)*.55/count, .018, iron)

    # Die-cut lettering is made from merged strips so it survives the same
    # vertex-colour export as the shell, without introducing an atlas or UI.
    glyphs = {
        '0': ('01110','11011','11011','11011','11011','11011','01110'),
        '3': ('11110','00011','00011','01110','00011','00011','11110'),
        '1': ('00110','01110','00110','00110','00110','00110','01111'),
        '5': ('11111','11000','11000','11110','00011','00011','11110'),
        ':': ('00','11','11','00','11','11','00'),
        '末': ('000010000','111111111','000010000','011111110','000111000',
               '001010100','010010010','100010001','000010000'),
        '班': ('1110001111','0100010010','0101010010','0101010010','1111011111',
               '0101010010','0100010010','0110100010','1100101111'),
        '车': ('000100000','111111111','001000000','010010000','111111110',
               '000010000','111111111','000010000','000010000'),
    }

    def text(f, word, u, v, d, unit, finish):
        start = u - (sum(len(glyphs[g][0]) + 1 for g in word)-1)*unit/2
        for g in word:
            glyph = glyphs[g]
            for j, line in enumerate(glyph):
                x = 0
                while x < len(line):
                    if line[x] == '0':
                        x += 1
                        continue
                    end = x+1
                    while end < len(line) and line[end] == '1':
                        end += 1
                    y = v + ((len(glyph)-1)*.5 - j)*unit
                    f.stripe((start+x*unit,y),(start+end*unit,y),unit,d,finish)
                    x = end
            start += (len(glyph[0])+1)*unit

    def route_sign(f,u,v,d):
        f.loft(u,v,1.38,.286,.061,[(d-.036,0,None),(d+.022,0,iron),
                   (d+.036,.014,nickel),(d+.036,.026,iron),(d+.020,.038,rubber)],void)
        text(f,'03:15',u-.309,v,d+.022,.016,light)
        text(f,'末班车',u+.256,v,d+.022,.017,reflector)
        f.block(u-.048,v,d+.024,.009,.153,.012,zinc)
        for s in (-1,1):
            f.disk(u+s*.617,v,d+.028,.014,.014,zinc,8)

    def decay(f, xmin, xmax, y, d, n):
        # Localised delamination at the rolled lower seam, with runs below it.
        # Each paint chip owns one interval. Overlapping colours at the same
        # depth would shimmer along the entire sill as the player walks past.
        pitch = (xmax - xmin) / n
        for i in range(n):
            x = xmin + (i + rng.uniform(.40, .60)) * pitch
            w = min(rng.uniform(.019, .071), pitch * .37)
            h = rng.uniform(.008, .034)
            f.patch([(x-w,y),(x-w*.42,y+h*.44),(x-.005,y+h),(x+w*.76,y+h*.32),
                     (x+w,y-h*.2),(x+.011,y-h*.42)], d, rng.choice((drain,abrasion,claret)))
            if rng.random() < .64:
                f.stripe((x,y+.004),(x-.002,y-rng.uniform(.019,.063)), .005, d+.002, drain)

    # Long bodyside. The sliding doors line up with the original tail seats
    # and the interior frame in legacy_carinside. All zones are measured in Z.
    for side in (-1,1):
        f = Face((1.35*side,0,0), Z*side)
        inward = Face((1.224*side,0,0), -Z*side)
        # Continuous inner sheet becomes the dark return behind the outer skin.
        f.block(0,1.258,-.076,9.90,2.608,.098,soot)
        f.skin(0,9.838,.036,-.046,((.906,oxide),(2.348,coach),(2.55,claret)))
        f.block(0,2.508,.006,9.848,.044,.018,iron)
        f.block(0,2.485,.010,9.840,.009,.020,nickel)
        f.block(0,2.380,.004,9.84,.023,.009,redlip)
        f.block(0,2.053,.004,9.844,.043,.009,buff)
        # A single shadow rail above and a narrow hand-painted cream keyline below.
        f.block(0,.976,.005,9.83,.052,.013,zinc)
        f.block(0,.987,.012,9.822,.008,.007,wear)
        f.block(0,.906,.002,9.83,.039,.007,claret)
        f.stripe((-4.91,.826),(4.91,.826),.021,.001,coach)
        f.block(0,.017,.003,9.86,.095,.009,claret)
        f.block(0,-.016,.010,9.852,.035,.014,iron)
        # Stamped reinforcement flutes with dirt on the bottom lip.
        for z, w in ((-1.875,6.02),(3.913,1.923)):
            for i in range(3):
                v=.138+.062*i
                f.block(side*z,v,.005,w,.034,.012,touchup)
                f.stripe((side*z-w*.5,v+.016),(side*z+w*.5,v+.016),.008,.012,redlip)
                f.stripe((side*z-w*.5,v-.014),(side*z+w*.5,v-.014),.005,.012,claret)
            decay(f,side*z-w*.5+.09,side*z+w*.5-.09,.078,.012,round(3*w))
        for j,(z,w) in enumerate(((-3.53,1.44),(-1.80,1.44),(0,1.44),(3.75,1.33))):
            u = z*side
            f.pane(u,1.56,w,.89,.014)
            inward.pane(-u,1.56,w+.026,.916,.009)
            # Lower brush seal and drain apertures.
            f.block(u,1.083,.007,w-.100,.024,.018,putty)
            for sign in (-1,1):
                i=u+sign*(w/2-.086)
                f.block(i,1.074,.017,.068,.011,.009,void)
                f.stripe((i,1.066),(i-.004,1.014),.009,.002,buff)
            if j in (1,3):
                f.vents(u,.505,.003,.68,.211,5)
            else:
                f.block(u,.503,.003,.743,.207,.009,touchup)
                f.bolts(u,.503,.684,.155,.008,.008)
                if j == 2:
                    text(f,'0315',u,.509,.010,.017,coach)
                else:
                    for sign in (-1,1):
                        f.stripe((u+sign*.32,.505),(u+sign*.115,.505),.019,.010,coach)
                    # Transit roundel: wheel crossed by twin ties.
                    f.disk(u,.506,.012,.084,.008,coach,20)
                    f.disk(u,.506,.014,.061,.005,touchup,20)
                    for row in (-1,1):
                        f.stripe((u-.122,.506+row*.017),(u+.122,.506+row*.017),.018,.016,coach)
        for z in (-4.519,-2.66,-.891,.946,4.602):
            u=z*side
            f.block(u,1.599,.006,.017,1.191,.014,putty)
            for v in (1.067,2.117):
                f.disk(u,v,.018,.011,.015,iron,6)
            f.stripe((u,.791),(u,.296),.012,.003,claret)
        # Fixed pair of sliding doors with a recessed centre stile and exposed rail.
        center = 2.04 * side
        f.block(center,1.121,.005,1.727,2.235,.009,void)
        for sign in (-1,1):
            u=center+.415*sign
            f.block(u,1.105,.012,.810,2.159,.007,putty)
            f.block(u,1.547,.015,.773,1.250,.007,buff)
            f.block(u,.482,.015,.773,.843,.007,touchup)
            f.stripe((u-.385,.826),(u+.385,.826),.021,.021,coach)
            f.block(u,.19,.020,.650,.143,.007,zinc)
            f.bolts(u,.19,.608,.097,.024,.008)
            f.pane(u,1.56,.54,.89,.024,False)
            inward.pane(-u,1.56,.565,.916,.009,False)
            f.block(u-sign*.312,.997,.024,.062,.424,.014,rubber)
            f.block(u-sign*.307,.992,.031,.023,.329,.011,nickel)
            f.stripe((u-.16,.561),(u+.16,.561),.044,.020,claret)
            f.stripe((u-.15,.561),(u+.15,.561),.014,.021,paint)
            f.block(center+sign*.845,1.136,.011,.042,2.224,.028,iron)
        f.block(center,2.244,.010,1.851,.102,.030,iron)
        f.block(center,2.256,.026,1.826,.062,.018,buff)
        for j in range(6):
            f.disk(center+(j-2.5)*.327,2.255,.038,.012,.010,iron,6)
        f.block(center,.024,.015,1.798,.047,.038,nickel)
        # Uneven local repair plate near the cab. Left and right did not wear alike.
        u = side*(-4.605 if side < 0 else .947)
        f.block(u,.552,.004,.274,.415,.024,touchup)
        f.bolts(u,.552,.228,.373,.017,.011)
        for j in range(4):
            h=.641-j*.052
            f.stripe((u-.081,h),(u+.09-.015*j,h-.023),.008,.017,abrasion)
        f.block(side*-4.64,1.56,.002,.245,.535,.009,buff)
        for j in range(5):
            f.stripe((side*-4.64-.08,1.44+j*.063),
                     (side*-4.64+.08,1.44+j*.063),.021,.008,soot)

    # Rolled bolster corners bridge the side skin into the end sheets.
    for i in (-1,1):
        for j in (-1,1):
            z0 = 4.916*j
            tip = 5.11 if j < 0 else 5.098
            for lo,hi,c in ((-.046,.885,oxide),(.885,.94,claret),
                            (.94,2.35,coach),(2.35,2.555,claret)):
                row = [(i*(1.165+.185*cos(k*pi/10)), z0+j*(tip-4.916)*sin(k*pi/10))
                       for k in range(6)]
                vs=[(x,y,z) for y in (lo,hi) for x,z in row]
                faces=[(k,k+6,k+7,k+1) for k in range(5)]
                part(vs,faces if i*j>0 else [a[::-1] for a in faces],c)

    # The south end is the access gangway. On the hinge side the outside jamb
    # is rebated past the 100-degree door swing. Keep the flat threshold clear.
    end = Face((0,0,-5.11),X)
    for sign in (-1,1):
        inner = 1.039 if sign < 0 else .952
        mid = sign*(inner+1.216)*.5
        width = 1.216-inner
        # Recess the return 4 mm behind the latch-side edge. Keep the hinge
        # clear through its full swing and preserve the original outer edge.
        end.block(sign*1.083,1.065,-.193,.254,2.175,.034,iron)
        end.skin(mid,width,.186,-.045,((.907,oxide),(2.16,coach)))
        end.block(sign*(inner+.018),1.068,.006,.030,2.18,.018,rubber)
        end.block(sign*(inner+.044),1.072,.013,.019,2.173,.021,nickel)
        end.block(sign*1.15,.932,.009,.091,.036,.023,iron)
        for y in (.24,.83,1.48,2.013):
            end.disk(sign*1.155,y,.018,.014,.025,iron,8)
        end.block(sign*1.131,1.675,.009,.064,.19,.023,soot)
        end.block(sign*1.131,1.689,.022,.037,.128,.010,reflector)
        # Tall grab irons, fixed to the outer third of each corner.
        for y in (.445,1.314):
            tube((sign*1.231,y,-5.068),(sign*1.231,y,-5.170),.025,iron,10)
        tube((sign*1.231,.445,-5.166),(sign*1.231,1.314,-5.166),.017,nickel,12)
        tube((sign*1.231,.589,-5.166),(sign*1.231,1.17,-5.166),.021,brass,12)
    end.block(0,2.36,-.105,2.402,.4,.210,oxide)
    end.block(0,2.182,.008,2.125,.042,.036,rubber)
    end.block(0,2.215,.017,2.145,.027,.038,nickel)
    route_sign(end,0,2.393,.026)
    for sign in (-1,1):
        end.vents(.891*sign,2.399,.006,.279,.169,4)
        end.disk(1.133*sign,2.393,.023,.083,.051,iron,18,.075)
        end.disk(1.133*sign,2.393,.032,.060,.015,rubber,18)
        end.disk(1.133*sign,2.393,.038,.046,.011,red,16,.041)
    end.block(0,2.553,.008,2.330,.032,.112,iron)

    # Separate driving cab to the north. Narrow windscreen pillars meet an
    # inclined windscreen, projecting centre brow and a stepped lower buffer.
    cab = Face((0,0,5.10),-X)
    cab.block(0,1.261,-.114,2.407,2.61,.122,soot)
    cab.block(0,.432,-.033,2.41,.955,.066,oxide)
    cab.block(0,1.639,-.035,2.396,1.465,.066,coach)
    cab.block(0,2.451,-.041,2.418,.206,.084,claret)
    cab.loft(0,1.692,2.294,1.145,.184,[(-.005,0,None),(.038,.039,putty),
             (.051,.078,coach),(.054,.093,iron)],rubber,5)
    cab.block(0,1.696,.066,.056,.947,.035,iron)
    for sign in (-1,1):
        u=sign*.516
        cab.pane(u,1.692,.953,.891,.063,False)
        # Parked wiper arms, two pivots connected by a link.
        pivot = u-.319*sign
        cab.disk(pivot,1.203,.093,.037,.053,iron,10)
        cab.disk(pivot,1.203,.100,.014,.021,wear,6)
        for dx in (0,.018):
            beam(cab.p(pivot+dx,1.216,.091),cab.p(u+.194*sign+dx,1.446,.091),
                 .012,.009,iron)
        beam(cab.p(u+.032*sign,1.317,.098),cab.p(u+.350*sign,1.566,.098),.022,.012,void)
        # Concentric ruby tail lamps with clear outer reflectors.
        for x,r,c in ((.964,.143,red),(.706,.073,buff)):
            a=sign*x
            cab.disk(a,.796,.035,r,.051,iron,24,r*.97)
            cab.disk(a,.796,.054,r*.95,.023,nickel,24,r*.84)
            cab.disk(a,.796,.062,r*.84,.021,void,24)
            cab.disk(a,.796,.083,r*.66,.024,c,24,r*.55)
            if c==red:
                cab.disk(a,.796,.089,r*.365,.012,('f96847',1),18,r*.27)
        cab.vents(.862*sign,.446,.007,.418,.139,4)
        cab.stripe((sign*.591,.969),(sign*1.176,.969),.034,.012,oxide)
        cab.stripe((sign*.541,.970),(sign*.402,.809),.035,.014,oxide)
        cab.disk(sign*.973,2.428,.030,.054,.075,iron,12)
        cab.disk(sign*.973,2.428,.037,.042,.017,buff,12,.037)
    cab.block(0,1.065,.016,2.323,.054,.058,zinc)
    cab.block(0,.737,.023,1.048,.326,.051,touchup)
    cab.loft(0,.739,.717,.220,.042,[(.040,0,None),(.061,.012,nickel),
             (.061,.023,nickel),(.056,.028,rubber)],soot)
    text(cab,'0315',0,.738,.059,.018,paint)
    cab.bolts(0,.737,.947,.247,.050)
    cab.block(0,.364,.033,2.35,.069,.110,iron)
    cab.block(0,.378,.089,2.285,.013,.007,zinc)
    route_sign(cab,0,2.402,.024)
    decay(cab,-1.1,1.10,.515,.010,13)

    # Crown extrusion parallel to the rails. The straps bridge all roof skin
    # seams, including those not visible from platform height.
    crown = [(-1.381,2.499),(-1.310,2.632),(-1.158,2.743),(-.925,2.823),
             (-.596,2.866),(0,2.881),(.596,2.866),(.925,2.823),
             (1.158,2.743),(1.310,2.632),(1.381,2.499)]
    profile = crown + [(1.207,2.499),(1.176,2.561),(-1.176,2.561),(-1.207,2.499)]
    n=len(profile)
    verts=[(x,y,z) for z in (-5.122,5.111) for x,y in profile]
    ends = [(0,1,13,14),(1,2,13),(2,3,4,5,6,7,8,12,13),
            (8,9,12),(9,10,11,12)]
    part(verts, ends + [tuple(i+n for i in reversed(f)) for f in ends] +
         [(j,j+n,(j+1)%n+n,(j+1)%n) for j in range(n)], iron)
    for k in range(11):
        z=(k-5)*1.006
        verts=[(x,y+b,z+a) for a,b in ((-.030,-.002),(-.021,.011),(.021,.011),(.030,-.002))
               for x,y in crown]
        part(verts,[(j,j+11,j+12,j+1) for t in range(3)
                    for j in range(t*11,t*11+10)], zinc if k in (0,10) else soot)
    for sign in (-1,1):
        box((sign*1.354,2.520,0),(.065,.044,10.124),iron)
        tube((sign*.825,2.857,-4.528),(sign*.825,2.857,4.55),.027,iron,10)
        for k in range(-4,5):
            box((sign*.825,2.852,k),(.096,.057,.104),zinc)
    roof = Face((0,2.875,0),X,Z)
    for center in (-2.95,2.95):
        roof.loft(0,center,1.362,2.012,.134,[
            (-.048,0,None),(.039,0,soot),(.068,.036,zinc),(.183,.039,iron),
            (.200,.063,zinc)],putty)
        for sign in (-1,1):
            u=sign*.316
            roof.disk(u,center+.33,.207,.271,.023,iron,24)
            roof.disk(u,center+.33,.215,.238,.021,void,24)
            for k in range(-4,5):
                w=.45*sqrt(1-(k*.204)**2)
                roof.block(u,center+.33+k*.048,.223,w,.016,.023,zinc)
        roof.vents(0,center-.485,.205,1.122,.521,10)
        roof.bolts(0,center,1.173,1.750,.202,.020)


_tail_car()
