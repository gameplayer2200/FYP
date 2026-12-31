"""Upper concourse service sites, built by retrofit.py in the hardparts namespace.

Local metre mounts, +Y up, +Z towards the aisle. The removable objects always
stay independent. See the socket and deck dimensions above each assembly below.
"""


def build_worksites():
    shadow = ('19181e', 3)
    tyre = ('29262c', 3)
    soot = '292832'
    lead = '46434a'
    old_steel = ('65616a', 2)
    rubbed = ('989296', 2)
    nickel = ('afa99d', 2)
    wine = '5a2227'
    rust = '733b2c'
    red = '933535'
    rose = 'b34e40'
    bronze = ('926044', 7)
    flax = 'b28e4c'
    ochre = 'caa459'
    oil = '545345'
    drab = '737264'
    binder = '847263'
    vellum = ('c8baa0', 6)
    paper = ('e6d2ae', 6)
    plum = '51434c'
    indigo = '383742'
    spindle = ('8e7566', 2)

    def roll(a):
        return Matrix.Rotation(radians(a), 3, 'Z')

    def pitch(a):
        return Matrix.Rotation(radians(a), 3, 'X')

    def folded(x, y, z, w, h, d, cut, coat, edge=None, top=False):
        # Chamfered switch boxes and press-formed horizontal lids. The supplied
        # location is the front (or upper) face, so flush joints share a datum.
        a, b = w*.5, h*.5
        c = min(cut, min(a,b)*.93)
        outline = [(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c),
                   (-a+c,-b),(a-c,-b),(a,-b+c),(a,b-c)]
        def xy(u, v, t):
            return (x+u, y+t, z-v) if top else (x+u, y+v, z+t)
        vs = [xy(u,v,t) for t in (-d,0.) for u,v in outline]
        part(vs, [tuple(range(7,-1,-1)), tuple(range(8,16))], coat)
        part(vs, [(i,(i+1)%8,(i+1)%8+8,i+8) for i in range(8)], edge or coat)

    def front(x,y,z,w,h,d,c,cut=.013,edge=None):
        folded(x,y,z,w,h,d,cut,c,edge)

    def cap(x,y,z,w,d,h,c,cut=.016,edge=None):
        folded(x,y,z,w,d,h,cut,c,edge,True)

    def rivet(x,y,z,r=.006):
        tube((x,y,z-.002),(x,y,z+.004),r,nickel,6)

    def corners(x,y,z,w,h,r=.006):
        for s in (-1,1):
            for q in (-1,1):
                rivet(x+s*w/2,y+q*h/2,z,r)

    def ink(x,y,z,w,h,c,a=0):
        m = roll(a)
        part([V((x,y,z)) + m @ V((u*w,v*h,0)) for u,v in
              [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]], [(0,1,2,3)], c)

    def cord(knots,r,c,n=7):
        # Parallel transport keeps the cross-section stable through 3D bends.
        path = [V(p) for p in knots]
        vs = []
        fs = []
        for i, p in enumerate(path):
            t = (path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
            if i == 0:
                k = X if abs(t.x)<.8 else Y
            k = (k - t*k.dot(t)).normalized()
            l = t.cross(k)
            for j in range(n):
                a = 2*pi*j/n
                vs.append(p + (k*cos(a)+l*sin(a))*r)
                if i:
                    v = i*n+j
                    w = i*n+(j+1)%n
                    fs.append((v-n,w-n,w,v))
        fs += [tuple(reversed(range(n))), tuple(range(len(vs)-n,len(vs)))]
        part(vs,fs,c)

    def grill(x,y,z,w,n,step):
        front(x,y,z,w,n*step+.018,.008,shadow,.01)
        for i in range(n):
            box((x,y+(i-(n-1)*.5)*step,z+.004),
                (w-.024,step*.43,.013),lead,pitch(-22))

    def grip(x,y,z,w):
        for s in (-1,1):
            tube((x+s*w/2,y,z-.004),(x+s*w/2,y,z+.035),.009,old_steel,8)
        tube((x-w/2-.006,y,z+.033),(x+w/2+.006,y,z+.033),.009,rubbed,8)

    def shoe(x,z,w,d):
        cap(x,.018,z,w,d,.018,lead,.018,tyre)
        for s in (-1,1):
            for q in (-1,1):
                xp, zp = x+s*(w/2-.027),z+q*(d/2-.027)
                tube((xp,.017,zp),(xp,.027,zp),.011,spindle,6)

    # Fire extinguisher stand. Socket (.050,.100,.018), Euler(-90,-90,0).
    # Extinguisher bottom = pivot - .010. The aisle faces its service label.
    layer('WorkFire')
    cap(0,.023,0,.516,.356,.023,tyre,.028)
    cap(0,.075,0,.517,.357,.056,wine,.032,red)
    cap(0,.083,0,.506,.348,.011,rose,.024,wine)
    cap(0,.090,0,.468,.309,.008,rust,.023)
    # An open cradle with a shallow forward stop and bilateral guides.
    front(0,.105,.167,.443,.044,.019,red,.009,wine)
    ink(0,.105,.168,.38,.006,vellum)
    for s in (-1,1):
        box((s*.238,.126,-.007),(.018,.092,.283),red)
        box((s*.241,.115,.128),(.023,.067,.018),wine)
        front(s*.224,.586,-.104,.046,1.118,.067,wine,.019,red)
        box((s*.226,.587,-.101),(.014,1.048,.009),red)
    front(0,.608,-.132,.488,1.121,.047,red,.036,wine)
    front(0,.391,-.120,.398,.590,.016,wine,.033)
    for y in (.211,.379):
        front(.048,y,-.074,.242,.036,.052,old_steel,.011)
        for s in (-1,1):
            box((.05+s*.105,y,-.045),(.018,.035,.077),lead)
            box((.05+s*.104,y,-.009),(.019,.039,.014),tyre)
    front(0,.919,-.116,.395,.365,.022,rose,.021,wine)
    front(0,.919,-.109,.359,.330,.009,vellum,.013)
    front(0,.919,-.104,.342,.313,.006,red,.009)
    corners(0,.919,-.1045,.310,.282,.005)
    # Stencilled bottle, hose, squeeze lever and arrow.
    front(.018,.922,-.100,.081,.155,.005,paper,.015)
    ink(.018,1.007,-.099,.021,.03,paper)
    ink(.028,1.028,-.099,.094,.012,paper,-7)
    ink(.045,1.008,-.098,.061,.010,paper,-16)
    cord([(-.006,1.025,-.099),(-.041,1.021,-.099),(-.067,.997,-.099),
          (-.076,.966,-.099),(-.076,.921,-.099)],.006,vellum,6)
    ink(-.076,.912,-.097,.021,.043,paper)
    for s in (-1,1):
        ink(s*.027,.806,-.098,.072,.012,paper,28*s)
    for i in range(5):
        ink((i-2)*.072,.712,-.131,.042,.013,vellum if i!=3 else wine)
    cap(0,1.177,-.100,.511,.165,.026,wine,.024,red)
    for x, y, w in [(-.176,.652,.027),(.187,.356,.014),
                     (-.134,1.123,.066),(.159,.733,.028)]:
        ink(x,y,-.130,w,.008,rust,-6)

    # Respirator cabinet. Socket (-.056,.940,.203), Euler(0,0,0).
    # Existing mask is centred .149 m behind the pickup's local Z pivot.
    layer('WorkPPE')
    cap(0,.075,0,.865,.49,.075,soot,.035,shadow)
    cap(0,.119,0,.925,.548,.050,oil,.030,lead)
    front(0,.460,.265,.907,.716,.531,lead,.022,oil)
    for s in (-1,1):
        x = s*.222
        front(x,.463,.272,.435,.674,.013,shadow)
        front(x,.463,.282,.424,.663,.014,drab if s==-1 else oil,.012,binder)
        front(x,.452,.286,.345,.395,.012,oil if s==-1 else '4b4c40',.028)
        grill(x,.698,.288,.304,4,.024)
        grill(x,.192,.288,.304,3,.019)
        for y in (.206,.711):
            tube((s*.431,y-.034,.280),(s*.431,y+.034,.280),.011,old_steel,8)
        tube((s*.068,.490,.277),(s*.068,.490,.30),.023,old_steel,10)
        box((s*.068,.466,.30),(.017,.063,.019),nickel,roll(s*11))
        front(s*.260,.580,.295,.200,.057,.011,lead,.007)
        ink(s*.260,.580,.296,.183,.043,binder if s==-1 else vellum)
        for i,w in enumerate((.114,.074)):
            ink(s*.260+.067-w/2,.589-i*.017,.297,w,.005,shadow)
        for j in range(3):
            ink(s*(.398-j*.014),.317+j*.019,.283,.015,.004,rust,s*23)
    cap(0,.827,0,.960,.590,.045,old_steel,.026,rubbed)
    cap(0,.840,.005,.922,.545,.015,tyre,.024,soot)
    for s in (-1,1):
        box((s*.449,.856,.014),(.018,.046,.493),oil)
    # Backsplash, hooked webbing and an old painted respiratory safety sign.
    front(0,1.11,-.226,.948,.584,.059,oil,.030,lead)
    cap(0,1.417,-.234,.960,.117,.030,binder,.022,drab)
    for s in (-1,1):
        front(s*.447,1.091,-.196,.040,.517,.034,drab)
    front(.168,1.170,-.214,.317,.322,.018,shadow,.018)
    front(.168,1.170,-.205,.297,.302,.013,flax,.012)
    corners(.168,1.170,-.204,.264,.264,.005)
    # Painted respirator silhouette. All markings are non-emissive.
    for s in (-1,1):
        tube((.168+s*.044,1.215,-.212),(.168+s*.044,1.215,-.202),.044,soot,12)
        tube((.168+s*.044,1.215,-.203),(.168+s*.044,1.215,-.200),.029,flax,12)
        ink(.168+s*.071,1.128,-.203,.060,.074,soot,22*s)
    part([(.098,1.172,-.202),(.168,1.076,-.202),(.238,1.172,-.202)],[(0,1,2)],soot)
    ink(.168,1.172,-.201,.077,.024,soot)
    for j in range(3):
        ink(.168,1.156-j*.014,-.199,.032,.004,flax)
    # Grid of small keyhole slots in the steel rack.
    for i in range(6):
        for j in range(4):
            ink(-.363+i*.051,1.020+j*.078,-.225,.011,.022,shadow)
    box((-.233,1.294,-.209),(.342,.033,.040),old_steel)
    for x in (-.352,-.234,-.118):
        cord([(x,1.294,-.216),(x,1.294,-.153),(x,1.307,-.144),
              (x,1.328,-.144)],.009,spindle)
    # A torn sling over one hook. The chain of short beams bends outwards.
    strap = [(-.256,1.297,-.173),(-.286,1.187,-.172),(-.274,1.081,-.147),
             (-.239,1.045,-.141),(-.196,1.071,-.140),(-.208,1.295,-.172)]
    for a,b in zip(strap,strap[1:]):
        beam(a,b,.024,.009,tyre)
    front(-.279,1.178,-.154,.041,.064,.026,spindle,.006)
    ink(-.279,1.178,-.153,.028,.037,tyre)
    # Spare canisters remain in a pocket beside, not beneath, the actual item.
    for x,z in ((.316,-.101),(.322,.061)):
        for lo,hi,r,c in [(.84,.857,.061,lead),(.857,.947,.055,binder),
                          (.901,.918,.057,drab),(.947,.965,.059,lead),
                          (.965,.977,.029,bronze)]:
            tube((x,lo,z),(x,hi,z),r,c,12)
        tube((x,.977,z),(x,.978,z),.019,shadow,10)

    # Station paging stand. Socket (.04,1.087,.04), Euler(0,-20,0).
    # The horn's own rear bumper and bell rest on the desk at .960.
    layer('WorkPA')
    for s in (-1,1):
        x=s*.355
        shoe(x,.004,.153,.586)
        front(x,.431,.187,.105,.84,.400,indigo,.021,plum)
        front(x,.440,.189,.057,.724,.011,shadow)
        front(x,.440,.191,.026,.717,.010,lead)
        corners(x,.442,.193,.055,.747)
        box((x,.428,-.219),(.084,.811,.055),lead)
        beam((x,.652,.153),(x,.884,.263),.032,.041,old_steel)
    front(0,.362,.093,.638,.404,.323,soot,.032,plum)
    front(0,.361,.119,.581,.350,.038,plum,.024,rubbed)
    # Oval driver and slatted lower PA grille.
    tube((-.095,.365,.115),(-.095,.365,.126),.151,lead,24)
    tube((-.095,.365,.126),(-.095,.365,.135),.135,shadow,24)
    for j in range(-6,7):
        w = sqrt(.137**2-(j*.020)**2)
        box((-.095,.365+j*.020,.137),(w*2,.009,.010),old_steel)
    grill(.166,.357,.126,.161,7,.029)
    corners(0,.361,.120,.531,.298,.008)
    front(0,.789,.241,.673,.196,.494,plum,.022,lead)
    front(0,.796,.248,.635,.152,.018,shadow,.014)
    front(0,.796,.263,.621,.136,.018,binder,.010,lead)
    grip(0,.803,.264,.191)
    corners(0,.796,.263,.538,.080,.007)
    cap(0,.938,0,.917,.623,.055,lead,.044,indigo)
    cap(0,.948,0,.905,.612,.013,spindle,.042,rubbed)
    cap(0,.960,.027,.857,.524,.015,soot,.022,tyre)
    # Paging mixer with two recessed level meters and a spring return switch.
    front(0,1.161,-.188,.890,.450,.124,plum,.042,soot)
    front(0,1.177,-.174,.839,.336,.017,indigo,.021,lead)
    corners(0,1.177,-.172,.791,.280,.008)
    for x in (.072,.238):
        front(x,1.227,-.164,.145,.109,.015,shadow,.012)
        front(x,1.228,-.159,.129,.087,.009,vellum,.008)
        for i in range(9):
            a = radians(42+i*12)
            ink(x+.061*cos(a),1.190+.061*sin(a),-.158,
                .004,.010,red if i<2 else shadow,12*i-48)
        ink(x+.012,1.220,-.157,.004,.056,red,-24)
        tube((x,1.195,-.161),(x,1.195,-.153),.009,shadow,8)
    for i in range(5):
        x=.009+i*.073
        tube((x,1.108,-.175),(x,1.108,-.155),.028,spindle,12)
        tube((x,1.108,-.155),(x,1.108,-.135),.021,tyre if i else red,12)
        ink(x,1.117,-.134,.003,.012,vellum,13*i-19)
    grill(-.185,1.203,-.165,.306,7,.020)
    for i,c in enumerate((flax,red,lead)):
        front(-.100-i*.065,1.086,-.152,.051,.034,.028,c,.006)
    # PA horn symbol and two sound lines on the upper lip.
    front(0,1.368,-.178,.539,.091,.112,lead,.009)
    ink(.073,1.369,-.177,.045,.030,vellum)
    part([(.025,1.338,-.177),(.051,1.353,-.177),(.051,1.383,-.177),
          (.025,1.399,-.177)],[(0,1,2,3)],vellum)
    for s in (-1,1):
        ink(-.011,1.369+s*.018,-.177,.028,.005,vellum, -30*s)
    ink(-.016,1.369,-.177,.032,.005,vellum)
    for s in (-1,1):
        for j in range(3):
            ink(s*(.159+j*.022),1.369,-.177,.012,.04,flax,-23)
    # Cable boot and a clipped hanging loop against one side panel.
    cord([(-.369,1.09,-.18),(-.389,1.075,-.105),(-.422,1.026,-.062),
          (-.467,.957,-.033),(-.468,.79,-.028),(-.451,.622,-.020),
          (-.417,.552,.002),(-.367,.538,.010)],.010,tyre)

    # Fallen CCTV head. Socket (.165,.001,.666), Euler(0,145,0). The broken
    # guard and inspection post stay in place after the head has been removed.
    layer('WorkCCTV')
    x = -.460
    for i in (-1,1):
        u = 1.222*i
        shoe(u,0,.143,.170)
        tube((u,.018,0),(u,.977,0),.038,lead,8)
        tube((u,.018,0),(u,.127,0),.051,old_steel,8)
        tube((u,.887,0),(u,.951,0),.041,flax,8)
        tube((u,.980,0),(u,1.018,0),.045,old_steel,8,.038)
    for y in (.502,.991):
        tube((-1.245,y,0),(1.245,y,0),.032,old_steel,10)
        for u in (-1.225,-.55,-.37,1.225):
            tube((u-.049,y,0),(u+.049,y,0),.042,lead,10)
    for i in range(6):
        u=.432+.094*i
        tube((u,.991,0),(u+.056,.991,0),.033,flax if i!=3 else binder,10)
    # Recessed steel kick rail. Deliberately leave the floor under the cable clear.
    front(.380,.139,.013,1.532,.149,.039,lead,.014,soot)
    front(-.871,.139,.013,.629,.149,.039,lead,.014,soot)
    for u in (-1.127,-.638,-.271,.430,1.074):
        rivet(u,.14,.015,.012)
    shoe(x,0,.325,.309)
    cap(x,.063,0,.237,.232,.05,old_steel,.032,lead)
    front(x,1.215,.071,.151,2.352,.146,indigo,.012,lead)
    front(x,2.402,.082,.177,.128,.170,old_steel,.013,lead)
    cap(x,2.485,0,.185,.181,.028,soot,.016)
    for y in (.445,1.065,1.724,2.169):
        front(x,y,.087,.168,.073,.169,old_steel,.008,lead)
        corners(x,y,.090,.112,.025)
    # Weatherproof junction box, drainage opening and an old camera symbol.
    front(x,1.433,.221,.316,.428,.164,soot,.040,lead)
    front(x,1.433,.234,.298,.398,.021,old_steel,.031)
    front(x,1.433,.239,.275,.371,.011,lead,.027)
    corners(x,1.433,.239,.225,.335,.008)
    front(x,1.467,.245,.188,.141,.012,flax,.008)
    ink(x+.010,1.473,.246,.096,.040,soot,-15)
    ink(x-.041,1.486,.246,.010,.025,soot,-15)
    ink(x+.040,1.435,.246,.051,.008,soot,0)
    ink(x+.024,1.445,.246,.008,.038,soot,-31)
    grill(x,1.326,.246,.157,3,.017)
    # Fractured support projects from the mast above head height.
    front(x,2.319,.120,.182,.223,.061,soot,.018)
    corners(x,2.319,.12,.136,.177,.008)
    beam((x,2.349,.108),(-.068,2.349,.474),.092,.082,old_steel)
    beam((x,2.232,.092),(-.198,2.319,.345),.031,.04,lead)
    tube((-.058,2.267,.489),(-.058,2.404,.489),.078,lead,12)
    tube((-.058,2.231,.489),(-.058,2.268,.489),.067,rust,12)
    tube((-.058,2.224,.489),(-.058,2.232,.489),.047,shadow,12)
    for j in (-1,1):
        p = (-.058+j*.048,2.24,.49)
        q = (-.061+j*.065,2.14-j*.043,.51)
        beam(p,q,.014,.028,spindle)
    # A torn power line hanging from the empty swivel and two exposed cores.
    cord([(-.063,2.232,.489),(-.051,2.125,.48),(-.001,2.043,.501),
          (.008,1.988,.518),(-.030,1.922,.549),(-.054,1.857,.560),
          (-.040,1.775,.548)],.011,tyre,8)
    for s in (-1,1):
        p=(-.04,1.782,.548)
        q=(-.034+s*.021,1.716+s*.018,.545)
        tube(p,q,.004,rust if s>0 else oil,6)
        tube(q,V(q)-Y*.028,.0029,bronze,6)
    # Fixed conduit down the mast, grounding loop and isolation coupler.
    cord([(x+.072,2.330,.019),(x+.110,2.243,.028),
          (x+.117,1.774,.050),(x+.106,1.594,.086)],.014,tyre)
    cord([(x-.071,1.297,.085),(x-.102,1.155,.085),
          (x-.119,1.088,.090),(x-.119,.340,.081),
          (x-.106,.268,.084),(x-.057,.241,.046)],.012,tyre)
    for y in (.389,.765,1.052):
        box((x-.096,y,.087),(.082,.029,.034),rust)
    for x1,z1 in [(-.14,.41),(.105,.487),(.31,.51)]:
        tube((x1,.001,z1),(x1,.009,z1),.014,old_steel,6)
        tube((x1,.009,z1),(x1,.022,z1),.006,bronze,7)


build_worksites()
