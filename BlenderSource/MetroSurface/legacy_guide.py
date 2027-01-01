"""03:15 cab attendant. Each rigid section is named for a bone of MetroGuide.
Author in the bind pose, +Z facing the platform. Positive X is viewer left.
Train nose, cast enamel casings, insulated joints, mechanical timepiece.
Loaded by retrofit.py with the Metro hardparts primitives.
"""
navy = '23333c'
seam = ('101c23', 3)
rubber = ('182126', 3)
void = ('080f16', 3)
paint = '236466'
edge = '478985'
pale = 'cdcbb3'
warm = 'acaa96'
white = ('e3e3c9', 6)
steel = ('687e86', 2)
trim = ('9badac', 2)
iron = ('34464d', 2)
brass = ('ba8045', 7)
copper = ('ad582d', 7)
orange = 'd17638'
glass = ('102f3a', 4)
blue = ('1f5963', 4)
ice = ('8bfff3', 1)
signal = ('39c2ce', 5)
red = ('ff5326', 5)
pin = ('d9ffff', 1)


def section(bone):
    layer('Cab_' + bone)


def roll(a):
    return Matrix.Rotation(radians(a), 3, 'Z')


def profile(p, outline, depth, colour, bevel=.005, rim=None):
    """Stamped front with a turned edge, XY silhouette and front Z."""
    x, y, z = p
    n = len(outline)
    if sum(u*t-v*s for (u,v),(s,t) in zip(outline,outline[1:]+outline[:1])) < 0:
        outline = outline[::-1]
    l,r = min(u for u,v in outline),max(u for u,v in outline)
    d,h = min(v for u,v in outline),max(v for u,v in outline)
    mx,my = (l+r)*.5,(h+d)*.5
    b = min(bevel,(r-l)*.2,(h-d)*.2,depth*.4)
    levels = [(-depth,b),(-depth+b,0),(-b,0),(0,b)] if b else [(-depth,0),(0,0)]
    pts = [(x+u-(u-mx)*2*inset/(r-l),y+v-(v-my)*2*inset/(h-d),z+dz)
           for dz,inset in levels for u,v in outline]
    faces = [tuple(reversed(range(n))),tuple(range(len(pts)-n,len(pts)))]
    for i in range(len(levels)-1):
        for j in range(n):
            a=i*n+j
            q=i*n+(j+1)%n
            faces.append((a,q,q+n,a+n))
    part(pts, faces, colour)
    if rim:
        geom[group][2][-n:] = [rim]*n


def roundrect(w,h,r,n=2):
    r = min(r,w*.49,h*.49)
    return [(a*(w/2-r)+r*cos(t),b*(h/2-r)+r*sin(t))
            for j,(a,b) in enumerate(((1,-1),(1,1),(-1,1),(-1,-1)))
            for k in range(n+1) for t in [(j-1+k/n)*pi/2]]


def plate(x,y,z,w,h,d,c,r=.014,b=.004,rim=None,n=2):
    profile((x,y,z),roundrect(w,h,r,n),d,c,b,rim)


def ring(x,y,z,ri,ro,d,c,n=24,start=0,end=360):
    full = end-start >= 359.99
    v=[];f=[]
    for j in range(n+int(not full)):
        a=radians(start+(end-start)*j/n)
        v.extend((x+r*cos(a),y+r*sin(a),z+q) for r,q in
                 [(ri,-d),(ro,-d),(ro,0),(ri,0)])
    for j in range(n):
        a=j*4; b=((j+1)%n if full else j+1)*4
        for k in range(4):
            q=(k+1)%4
            f.append((a+k,a+q,b+q,b+k))
    if not full:
        f.extend([(0,1,2,3),(n*4+3,n*4+2,n*4+1,n*4)])
    part(v,f,c)


def face(x,y,z,r,d,c,n=20,tip=None):
    tube((x,y,z-d),(x,y,z),r,c,n,tip)


def bolt(x,y,z,r=.007):
    face(x,y,z+.001,r*1.35,.003,seam,10)
    face(x,y,z+.003,r,.0026,steel,8)
    face(x,y,z+.0035,r*.53,.001,void,6)


def hose(a,b,c,d,r,colour,n=10):
    # One connected cubic profile, no cylindrical caps between bends.
    vs=[]; fs=[]
    for j in range(n+1):
        t=j/n; u=1-t
        v=V(a)*u**3+3*u*u*t*V(b)+3*u*t*t*V(c)+V(d)*t**3
        tangent=((V(b)-V(a))*u*u+2*t*u*(V(c)-V(b))+t*t*(V(d)-V(c))).normalized()
        normal=tangent.cross(Z if abs(tangent.z)<.9 else X).normalized()
        lateral=tangent.cross(normal)
        for k in range(7):
            angle=k*2*pi/7
            vs.append(v+r*(cos(angle)*normal+sin(angle)*lateral))
            p=j*7+k; q=j*7+(k+1)%7
            if j: fs.append((p-7,q-7,q,p))
    part(vs,fs,colour)


glyphs={
    "0":["111","101","101","101","111"], "3":["111","001","111","001","111"],
    "1":["010","110","010","010","111"], "5":["111","100","111","001","111"],
    "E":["111","100","110","100","111"], "X":["101","101","010","101","101"],
    "I":["111","010","010","010","111"], "T":["111","010","010","010","010"],
    ":":["0","1","0","1","0"], "-":["000","000","111","000","000"],
    "P":["111","101","111","100","100"], "A":["010","101","111","101","101"]
}
def letters(word,x,y,z,d,c):
    a=x+(sum(len(glyphs[k][0])+1 for k in word)-1)*d/2
    for k in word:
        for i,row in enumerate(glyphs[k]):
            for j,ch in enumerate(row):
                if ch=='1':
                    u=a-j*d; v=y+(2-i)*d; r=d*.453
                    part([(u-r,v-r,z),(u+r,v-r,z),(u+r,v+r,z),(u-r,v+r,z)],[(0,1,2,3)],c)
        a-=(len(glyphs[k][0])+1)*d


# Distinct cab profile: overhanging eaves, slanted windscreen pillars and
# a narrow buffer underneath. The offset is the existing clock spindle.
section('Head')
nose=[(-.235,-.112),(-.178,-.179),(.178,-.179),(.235,-.112),(.259,-.035),
      (.26,.075),(.226,.138),(.18,.163),(-.18,.163),(-.226,.138),(-.26,.075),(-.259,-.035)]
profile((0,1.964,.192),nose,.317,pale,.023,warm)
plate(0,1.991,.201,.499,.216,.051,navy,.06,.008,iron,4)
plate(0,1.993,.211,.476,.192,.023,void,.058,.006,steel,4)
for s in (-1,1):
    plate(s*.141,1.992,.213,.165,.16,.016,glass,.044,.005,blue,4)
    plate(s*.213,2.01,.214,.012,.076,.012,blue,.005,.001)
    # Pivoted covers, service screws and side air extractors.
    tube((s*.233,1.966,.023),(s*.274,1.966,.023),.108,iron,20)
    tube((s*.274,1.966,.023),(s*.284,1.966,.023),.098,steel,24,.088)
    tube((s*.284,1.966,.023),(s*.292,1.966,.023),.081,paint,20)
    tube((s*.292,1.966,.023),(s*.295,1.966,.023),.061,void,20)
    for k in range(-3,4):
        box((s*.297,1.966+k*.014,.023),(.008,.006,.107-abs(k)*.01),iron)
    for k in range(4):
        box((s*.252,1.907+k*.018,-.065),(.014,.009,.092),navy)
    hose((s*.24,1.887,.043),(s*.303,1.75,.032),(s*.144,1.752,-.152),(s*.098,1.718,-.053),.012,iron)
    bolt(s*.224,1.892,.194)
    bolt(s*.224,2.084,.195)
# Lenses recessed into a continuous black band, one inspection lamp, one signal.
for s in (-1,1):
    x=s*.148; y=1.986; r=.062 if s>0 else .048
    face(x,y,.227,r+.009,.02,seam,28)
    ring(x,y,.235,r-.003,r+.006,.013,steel,28)
    ring(x,y,.236,r-.012,r-.003,.010,iron,28)
    face(x,y,.236,r-.012,.009,glass,28)
    ring(x,y,.237,r-.019,r-.015,.006,signal if s>0 else copper,30,38,320)
    face(x,y,.241,r*.51,.006,blue if s>0 else ('964a29',4),24,r*.41)
    face(x,y,.244,r*.33,.005,ice if s>0 else red,24,r*.27)
    face(x+.008,y+.009,.246,r*.09,.002,pin,10)
    for k in (-1,1):
        a=radians(90+k*43)
        face(x+cos(a)*r,y+sin(a)*r,.237,.0028,.003,void,8)
    for j in range(3):
        box((s*(.116+j*.025),1.915,.215),(.018,.005,.004),signal if j==0 else steel)
# Brass-faced 03:15 clock. Both hands follow the tiny irregularities of the rig.
face(0,1.97,.221,.087,.027,rubber,40)
ring(0,1.97,.233,.075,.083,.016,brass,40)
ring(0,1.97,.227,.069,.075,.011,navy,40)
face(0,1.97,.224,.069,.008,white,40)
for k in range(60):
    a=k*pi/30
    big=k%5==0
    box((.061*sin(a),1.97+.061*cos(a),.225),
        (.004 if big else .0014,.013 if big else .004,.0014),navy if big else warm,roll(-k*6))
section('ClockHourHand')
beam((.009,1.971,.228),(-.041,1.9646,.228),.006,.003,navy)
section('ClockMinuteHand')
beam((.015,1.970,.232),(-.061,1.970,.232),.003,.002,void)
face(0,1.97,.236,.007,.006,copper,12)
section('Head')
# Painted horizontal band wraps to the sides beneath the windscreen.
plate(0,1.864,.199,.482,.051,.337,paint,.019,.005,edge,3)
plate(0,1.877,.201,.466,.007,.337,brass,.003,.001)
plate(0,1.809,.155,.358,.064,.242,navy,.018,.008,iron,3)
plate(0,2.112,.191,.515,.038,.331,paint,.015,.006,edge,4)
plate(0,2.134,.185,.472,.029,.313,iron,.014,.006,trim,3)
plate(0,2.151,.166,.401,.018,.271,navy,.009,.004)
plate(0,2.117,.227,.269,.076,.114,navy,.024,.006,steel,3)
plate(0,2.119,.232,.236,.052,.014,void,.011,.002)
# The attendant turns to the player. A fixed arrow would sometimes point at
# the track instead of the way out, so use the original destination legend.
letters("EXIT",0,2.119,.234,.0078,ice)
for s in (-1,1):
    for j in range(2):
        box((s*(.081+j*.009),2.119,.234),(.004,.021,.002),signal)
    plate(.176*s,2.12,.201,.048,.021,.03,iron,.01,.002)
    plate(.176*s,2.12,.204,.034,.008,.01,orange if s<0 else ice,.003,.001)
    for k in range(3):
        box((s*(.16+k*.019),1.846,.204),(.011,.025,.005),pale,roll(-25))
section('JawSpeaker')
plate(0,1.845,.224,.229,.085,.079,seam,.026,.007,steel)
for i in range(5):
    plate(0,1.845+(i-2)*.012,.231,.179-abs(i-2)*.015,.006,.01,steel,.002,.001,n=1)
for s in (-1,1):bolt(s*.1,1.845,.225,.0045)
section('Antenna')
tube((.142,2.148,-.044),(.142,2.177,-.044),.024,iron,12,.019)
tube((.142,2.175,-.044),(.162,2.286,-.075),.008,steel,10,.0045)
tube((.162,2.279,-.074),(.165,2.303,-.08),.009,rubber,10)

# Bellows neck and articulated coupler. Narrow spaces are left clear at the
# shoulder sockets, even at the most extreme nod of the Talk take.
section('Neck')
tube((0,1.605,.043),(0,1.811,.06),.081,iron,20)
for j in range(5):
    y=1.665+j*.024
    tube((0,y,.05),(0,y+.014,.05),.097,steel if j in (0,4) else rubber,20)
tube((0,1.737,.05),(0,1.741,.05),.098,signal,20)
for s in (-1,1):
    hose((s*.083,1.765,.062),(s*.19,1.748,.05),(s*.135,1.695,.023),(s*.145,1.612,.03),.011,copper)

section('Chest')
profile((0,1.386,.151),[(-.19,-.19),(-.236,.04),(-.23,.17),(-.186,.24),(-.115,.277),
        (.115,.277),(.186,.24),(.23,.17),(.236,.04),(.19,-.19),(.136,-.212),(-.136,-.212)],
        .306,navy,.024,iron)
plate(0,1.615,.172,.423,.087,.337,paint,.04,.016,edge,3)
plate(0,1.59,.179,.393,.014,.334,brass,.006,.003)
# A pair of slanted enameled panels frame a miniature carriage entrance.
for s in (-1,1):
    profile((0,0,.195),[(s*x,y) for x,y in [(.062,1.612),(.205,1.599),(.252,1.536),
        (.195,1.27),(.148,1.193),(.108,1.203),(.143,1.396),(.128,1.54)]],.123,pale,.012,warm)
    bolt(s*.189,1.566,.196,.009)
    bolt(s*.157,1.285,.196,.006)
    plate(s*.171,1.469,.198,.049,.091,.014,iron,.009,.003)
    for j in range(5):
        box((s*.171,1.443+j*.013,.2),(.038,.007,.004),void)
    # Vertical chrome handrails use two anchors and a continuous grip.
    for y in (1.34,1.538):
        face(s*.193,y,.224,.01,.037,steel,10)
    tube((s*.193,1.34,.222),(s*.193,1.538,.222),.007,brass,10)
    hose((s*.157,1.198,.014),(s*.28,1.16,.08),(s*.228,1.298,.049),(s*.244,1.38,.023),.013,orange if s>0 else rubber)
    # Rear handholds and marker lamps.
    for y in (1.285,1.54):
        tube((s*.157,y,-.1),(s*.157,y,-.208),.011,iron,10)
    tube((s*.157,1.282,-.205),(s*.157,1.545,-.205),.009,brass,10)
    face(s*.113,1.264,-.172,.024,.019,red,16)
plate(0,1.411,.189,.277,.332,.062,rubber,.04,.011,steel)
for s in (-1,1):
    plate(.061*s,1.433,.198,.116,.219,.018,paint,.014,.004,edge)
    plate(.061*s,1.468,.203,.086,.111,.016,navy,.019,.004)
    plate(.061*s,1.47,.205,.068,.092,.01,glass,.014,.002)
    box((.061*s,1.493,.206),(.057,.008,.002),blue)
    box((.061*s,1.345,.2),(.106,.009,.003),orange)
    bolt(.096*s,1.357,.202,.004)
plate(0,1.568,.202,.235,.051,.033,navy,.011,.004)
letters("03:15",0,1.567,.205,.0056,ice)
plate(0,1.393,.21,.223,.05,.024,iron,.009,.004)
plate(0,1.393,.215,.195,.033,.012,void,.005,.002)
for j in range(11):
    box((.016*(j-5),1.393,.218),(.011,.012+.01*sin(j*1.68)**2,.006),
        ice if j in (1,2,3,5,6,7) else blue)
plate(0,1.287,.195,.239,.064,.042,iron,.014,.006)
for j in range(4):
    box((0,1.269+j*.012,.196),(.191,.007,.005),void)
plate(0,1.222,.164,.329,.07,.276,paint,.022,.009,steel)
plate(0,1.218,.18,.16,.05,.025,brass,.012,.004)
letters("1155",0,1.218,.182,.006,void)
plate(0,1.423,-.154,.242,.305,.056,iron,.032,.009,steel)
for k in range(8):
    box((0,1.35+k*.025,-.212),(.182,.011,.013),navy)
section('Spine')
tube((0,.999,0),(0,1.22,.015),.104,iron,18)
for j in range(4):
    tube((0,1.074+j*.034,0),(0,1.095+j*.034,0),.133,rubber if j%2 else steel,16)
for s in (-1,1):
    tube((s*.106,1.04,.098),(s*.13,1.209,.068),.024,trim,12)
    tube((s*.117,1.113,.084),(s*.13,1.206,.068),.032,paint,12)
section('Pelvis')
plate(0,1.018,.112,.405,.136,.221,navy,.034,.013,iron)
plate(0,1.033,.128,.345,.063,.05,steel,.018,.006)
plate(0,1.029,.143,.16,.091,.062,paint,.022,.006,edge)
plate(0,1.027,.156,.105,.047,.031,rubber,.011,.003)
for i in range(3):
    box(((i-1)*.025,1.028,.158),(.011,.026,.01),brass,roll(-24))
for s in (-1,1):
    bolt(s*.137,1.033,.129,.01)
    tube((s*.066,.964,0),(s*.205,.964,0),.076,iron,14)

# Ball races viewed end-on, with a bright index mark to show orientation.
def hub(p,r,d):
    x,y,z=p
    face(x,y,z,r,d,rubber,20)
    face(x,y,z+.005,r*.86,.02,iron,20,r*.77)
    ring(x,y,z+.009,r*.55,r*.70,.008,steel,18)
    face(x,y,z+.012,r*.41,.01,navy,12)
    face(x,y,z+.014,r*.22,.005,brass,6)
    box((x,y+r*.6,z+.011),(.009,r*.18,.007),orange)


for s,side in [(-1,'_L'),(1,'_R')]:
    x=s*.33
    elbow=(s*(.4 if s<0 else .42),1.26,-.01 if s<0 else .02)
    palm=V((-.42,1.05,.18) if s<0 else (.34,1.16,.24))
    section('Shoulder'+side)
    tube((s*.19,1.583,.03),(x,1.57,.03),.068,iron,14)
    for k in range(4):
        tube((s*(.228+k*.018),1.583,.03),(s*(.239+k*.018),1.583,.03),.074,rubber,14)
    section('UpperArm'+side)
    tube((x,1.56,.03),elbow,.056,steel,14)
    tube((x,1.55,.03),V(elbow).lerp(V((x,1.55,.03)),.43),.073,iron,14)
    profile((x,1.57,.116),[(s*u,v) for u,v in
        [(-.101,.043),(-.051,.109),(.034,.113),(.109,.037),(.112,-.037),
         (.059,-.132),(-.06,-.105),(-.09,-.046)]],.18,paint if s<0 else pale,.011,edge if s<0 else warm)
    hub((x,1.57,.133),.078,.034)
    for j in range(3):
        box((x+s*(.027+j*.015),1.664-j*.012,.117),(.009,.021,.005),orange,roll(34*s))
    tube((x+s*.073,1.496,.028),V(elbow)+X*(s*.05),.017,trim,10)
    tube((x-s*.017,1.506,.077),V(elbow)+Z*.039,.019,brass,10)
    hose((x+s*.078,1.567,.004),(s*.519,1.523,.025),(s*.504,1.285,-.145),
         V(elbow)-Z*.055,.013,copper if s<0 else rubber)
    section('Forearm'+side)
    ex,ey,ez=elbow
    tube((ex-.078,ey,ez),(ex+.078,ey,ez),.069,iron,18)
    tube((ex+s*.077,ey,ez),(ex+s*.084,ey,ez),.055,steel,16,.047)
    tube(elbow,palm,.052,rubber,16)
    delta=(palm-V(elbow)).normalized()
    point=lambda t:V(elbow).lerp(palm,t)
    tube(point(.28),point(.7),.084,pale if s<0 else paint,12,.067)
    tube(point(.23),point(.29),.082,iron,12)
    tube(point(.67),point(.73),.071,orange,12)
    tube(point(.73),point(.82),.061,navy,14)
    tube(point(.8),point(.97),.046,steel,12)
    for sign in (-1,1):
        tube(point(.23)+sign*X*.069,point(.76)+sign*X*.062,.012,trim,8)
    hose(point(.32)+X*s*.04,point(.33)+X*s*.141,point(.92)+X*s*.098,palm+X*s*.031,.008,navy)
    section('Hand'+side)
    plate(*tuple(palm+Z*.075),.125,.118,.131,iron,.038,.012)
    hub(tuple(palm+Z*.083),.043,.031)
    # Three knuckles, two links apiece and an opposed thumb.
    for j in (-1,0,1):
        a=palm+V((j*.034,-.034,.044))
        q=a+V((-.008*s,-.038,.041))
        t=q+V((-.018*s,-.038,-.018))
        beam(a,q,.029,.027,steel)
        beam(q,t,.025,.024,navy)
        face(q.x,q.y,q.z+.014,.012,.009,iron,8)
    beam(palm+X*(-s*.05),palm+V((-.062*s,-.033,.064)),.036,.036,steel)
    section('Thigh'+side)
    z=.04 if s<0 else -.03
    hip=(.14*s,.98,0)
    knee=(.16*s,.55,z)
    foot=(.17*s,.11,-.02 if s<0 else -.07)
    tube(hip,knee,.068,iron,16)
    tube(hip,V(hip).lerp(V(knee),.34),.08,steel,16)
    profile((s*.151,.782,.094),[(u*s,v) for u,v in [(-.084,.085),(-.058,.124),
        (.06,.133),(.1,.09),(.082,-.07),(.011,-.132),(-.057,-.107)]],.181,paint,.012,edge)
    plate(s*.15,.792,.099,.104,.145,.022,navy,.02,.004)
    for k in range(5):
        box((s*.15,.746+k*.021,.103),(.073,.009,.011),iron)
    bolt(s*.122,.883,.095)
    bolt(s*.185,.883,.095)
    tube((s*.22,.874,0),(s*.22,.556,z),.021,trim,12)
    hose((s*.132,.944,-.046),(s*.272,.883,-.176),(s*.294,.679,-.099),
         (s*.203,.595,z),.015,rubber)
    section('Shin'+side)
    tube(knee,foot,.059,steel,14)
    hub((s*.16,.55,z+.088),.092,.166)
    for j in (-1,1):
        tube((s*.16+j*.058,.483,z),(s*.171+j*.057,.135,foot[2]),.016,trim,10)
    plate(s*.165,.342,z+.079,.179,.257,.174,pale,.042,.014,warm,3)
    plate(s*.165,.339,z+.084,.107,.213,.033,navy,.025,.006,steel)
    plate(s*.165,.365,z+.09,.068,.137,.023,paint,.015,.004)
    for j in range(3):
        box((s*.165,.325+j*.034,z+.092),(.049,.013,.007),orange if j==2 else iron,roll(-12))
    bolt(s*.165,.261,z+.086)
    for j in range(3):
        tube((foot[0],.138+.022*j,foot[2]),(foot[0],.154+.022*j,foot[2]),.077,rubber,16)
    section('Foot'+side)
    x,y,z=foot
    plate(x,.039,z+.218,.221,.069,.332,rubber,.026,.012,iron)
    plate(x,.092,z+.195,.207,.086,.297,navy,.037,.012)
    plate(x,.122,z+.209,.199,.073,.142,paint,.029,.012,edge)
    plate(x,.101,z+.214,.158,.024,.043,steel,.009,.003)
    for j in (-1,1):
        bolt(x+j*.066,.101,z+.215,.005)
    for j in (-2,-1,0,1,2):
        box((x+j*.038,.027,z+.217),(.018,.029,.007),void)

# The moving lamp's centre is on the left-hand bone at negative X.
section('Lantern_L')
x=-.42
for s in (-1,1):
    beam((x+s*.036,1.018,.26),(x+s*.09,.9,.271),.014,.017,brass)
tube((x-.048,1.018,.26),(x+.048,1.018,.26),.012,iron,12)
for y,r,h,c in [(.672,.081,.021,rubber),(.692,.097,.022,iron),(.712,.094,.015,brass),
                 (.726,.072,.132,blue),(.735,.074,.103,signal),(.854,.096,.02,steel),
                 (.874,.092,.03,paint),(.904,.062,.015,brass)]:
    tube((x,y,.27),(x,y+h,.27),r,c,18)
for j in range(8):
    a=j*pi/4
    tube((x+.08*cos(a),.706,.27+.08*sin(a)),(x+.08*cos(a),.86,.27+.08*sin(a)),.006,iron,8)
for y in (.747,.826):
    tube((x,y,.27),(x,y+.006,.27),.08,iron,18)
# The other hand presents a slotted ticket punch.
section('Hand_R')
plate(.33,1.181,.342,.104,.182,.054,navy,.015,.005,steel)
plate(.33,1.216,.346,.089,.068,.038,pale,.009,.003)
letters('03',.33,1.223,.347,.006,navy)
plate(.33,1.194,.348,.061,.007,.012,void,.002,.001)
for j in range(3):
    box((.307+j*.023,1.121,.345),(.014,.01,.007),orange if j==0 else steel)
section('GrabStrap_R')
arc((.33,1.695,.012),X,Y,.041,.008,brass,0,180,12)
for x in (.289,.371):
    tube((x,1.63,.012),(x,1.696,.012),.008,brass,10)
    tube((x,1.649,.012),(x,1.685,.012),.016,iron,10,.013)
    tube((x,1.684,.012),(x,1.689,.012),.013,steel,10)
