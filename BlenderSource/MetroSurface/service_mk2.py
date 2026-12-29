"""Blender assembly for the Metro service fixture, MK2.
Run blender -b --factory-startup --python BlenderSource/MetroSurface/service_mk2.py
All geometry is authored in the existing dock axes: metres, Y up, Z towards the operator.
The presentation root flips X only in the .blend, compensating the right-handed viewport.
The exported object-local coordinates and +Z normals match the unchanged Unity sockets.
"""
import sys, math
from pathlib import Path
home=Path(__file__).resolve().parent
dest=home.parents[1]/'Library'/'MetroServiceV2'
dest.mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(home.parent/'MetroReverse'))
import hardparts as hp
from hardparts import *
bpy.context.preferences.filepaths.save_version=0

# Finishes. Second component is the shader category used by Unity.
carbon=('222d33',0); gun=('374752',0); blue=('4a5a60',0); ivory=('c7c4ae',0); bone=('a0a390',0)
white=('e3e2d3',6); warning=('e18639',0); rust=('97472a',0)
steel=('7a8891',2); chrome=('b5c3c5',2); iron=('525f64',2); dark=('333c41',2)
rubber=('14191c',3); recess=('090e10',3); wire=('182129',3); oxide=('b26034',7)
aqua=('86fff2',1); ice=('d0fffe',1); red=('ff622f',5)
glass=('215968',4); optic=('112e43',4); small=('79bbb4',0); matte=('1c262d',3)
origin={'Bench':(0,0,0),'Core':(0,1.38,0),'Optics':(0,1.847,0),
        'Clamp':(-.432,1.323,.025),'Probe':(.432,1.323,.025),'Drive':(0,1.003,0),
        'Iris':(.048,1.855,.281)}
def roll(a): return Matrix.Rotation(radians(a),3,'Z')
def sx(shape,s):
    pts=[(s*x,y) for x,y in shape]
    return pts if s>0 else pts[::-1]
def hull(x,y,z,shape,d,c,b=.002,lip=None):
    # Die-cut outline; close with a tapered chamfer on its front face.
    n=len(shape)
    cx=(max(t[0] for t in shape)+min(t[0] for t in shape))*.5
    cy=(max(t[1] for t in shape)+min(t[1] for t in shape))*.5
    a=max(max(abs(t[0]-cx) for t in shape),.001)
    h=max(max(abs(t[1]-cy) for t in shape),.001)
    b=min(b,min(a,h)*.38,d*.75)
    level=[(z-d,0),(z-b,0),(z,b)] if b>0 else [(z-d,0),(z,0)]
    v=[(x+cx+(u-cx)*(1-r/a),y+cy+(q-cy)*(1-r/h),f) for f,r in level for u,q in shape]
    layer_count=len(level)
    faces=[tuple(reversed(range(n))),tuple(range(n*(layer_count-1),n*layer_count))]
    for level in range(layer_count-1):
        base=level*n
        for j in range(n):
            a,b=base+j,base+(j+1)%n
            faces.append((a,b,b+n,a+n))
    part(v,faces,c)
    if lip!=None and layer_count==3:
        hp.geom[hp.group][2][-n:]=[lip]*n
def octa(w,h,r):
    a=w*.5;b=h*.5;r=min(r,a*.95,b*.95)
    return [(-a+r,-b),(a-r,-b),(a,-b+r),(a,b-r),(a-r,b),(-a+r,b),(-a,b-r),(-a,-b+r)]
def pad(x,y,z,w,h,d,c,r=.009,b=.002,lip=None):
    hull(x,y,z,octa(w,h,r),d,c,b,lip)
def ring(x,y,z,r,R,d,c,n=32,start=0,end=360):
    # Front-most face lies at z; an open centre permits true optical depth.
    full=end-start>=359.99
    verts=[];faces=[]
    for i in range(n+int(not full)):
        u=radians(start+(end-start)*i/n)
        for radius,depth in ((r,z-d),(R,z-d),(R,z),(r,z)):
            verts.append((x+radius*cos(u),y+radius*sin(u),depth))
    for i in range(n):
        j=(i+1)%n if full else i+1
        for k in range(4):
            q=(k+1)%4
            faces.append((4*i+k,4*j+k,4*j+q,4*i+q))
    if not full:faces.extend([(0,1,2,3),(4*n+3,4*n+2,4*n+1,4*n)])
    part(verts,faces,c)
def disc(x,y,z,r,d,c,n=24,r2=None):
    tube((x,y,z-d),(x,y,z),r,c,n,r2)
def screw(x,y,z,r=.006,c=steel):
    disc(x,y,z,r*1.44,.003,rubber,8)
    disc(x,y,z+.002,r,.003,c,8,r*.9)
    disc(x,y,z+.0026,r*.48,.0008,recess,6)
def bolts(x,y,z,r,n,w,start=0,c=steel):
    for j in range(n):
        a=radians(start)+2*pi*j/n;screw(x+cos(a)*r,y+sin(a)*r,z,w,c)
def hose(path,r,c,n=7,samples=10):
    # Seamless swept cubic hose with constant cross section.
    pts=[V(t) for t in path]; curve=[]; v=[]; f=[]
    for j in range(samples+1):
        t=j/samples;u=1-t
        curve.append(u**3*pts[0]+3*u*u*t*pts[1]+3*u*t*t*pts[2]+t**3*pts[3])
    ref=Z if abs((curve[1]-curve[0]).normalized().dot(Z))<.9 else X
    for j,p in enumerate(curve):
        direction=(curve[min(samples,j+1)]-curve[max(0,j-1)]).normalized()
        side=direction.cross(ref).normalized();ref=side.cross(direction).normalized()
        for i in range(n):
            phi=2*pi*i/n
            v.append(p+r*(cos(phi)*ref+sin(phi)*side))
            a=j*n+i;b=j*n+(i+1)%n
            if j<samples:f.append((a,b,b+n,a+n))
    part(v,f,c)
def text(x,y,z,s,h,c=white,maxw=2):
    font=bpy.data.curves.new("Laser",type='FONT');font.body=s
    font.size=1;font.align_x='CENTER';font.align_y='CENTER';font.resolution_u=2
    font.space_character=1.09
    obj=bpy.data.objects.new("Type",font);bpy.context.collection.objects.link(obj)
    deps=bpy.context.evaluated_depsgraph_get()
    m=obj.evaluated_get(deps).to_mesh();m.calc_loop_triangles()
    a,b=[min(t.co[k] for t in m.vertices) for k in (0,1)]
    u,v=[max(t.co[k] for t in m.vertices) for k in (0,1)]
    scale=min(h/(v-b),maxw/(u-a))
    verts=[(x-(t.co.x-(a+u)/2)*scale,y+(t.co.y-(b+v)/2)*scale,z) for t in m.vertices]
    part(verts,[tuple(reversed(tr.vertices)) for tr in m.loop_triangles],c)
    obj.evaluated_get(deps).to_mesh_clear()
    bpy.data.objects.remove(obj,do_unlink=True);bpy.data.curves.remove(font)
def slots(x,y,z,w,h,k,g,c,tilt=0):
    for j in range(k):
        box((x,y+(j-(k-1)/2)*g,z),(w,h,.004),c,roll(tilt))

# The bench is built from rolled steel uprights around three separate rail systems.
layer("Bench")
pad(0,.267,.373,2.78,.51,.773,carbon,.04,.016)
pad(0,.352,.408,2.55,.297,.052,gun,.047,.01)
pad(0,.528,.455,2.91,.10,.91,iron,.023,.009,steel)
pad(0,.593,.442,2.841,.032,.889,rubber,.009)
pad(0,1.648,-.379,2.697,2.10,.092,matte,.08,.008)
pad(0,2.632,.336,2.918,.159,.804,gun,.031,.014,iron)
for sign in [-1,1]:
    x=sign*1.348
    pad(x,1.611,-.152,.161,2.116,.312,iron,.042,.011,steel)
    pad(x,1.598,-.126,.113,1.994,.037,carbon,.021,.006)
    pad(x,1.60,-.118,.038,1.48,.013,matte,.012)
    for j in range(3):box((x,1.42+j*.184,-.107),(.012,.172,.018),aqua)
    for y in [.721,.826,2.398,2.5]:screw(x,y,-.109,.014)
    pad(x,2.514,.335,.145,.176,.533,gun,.026,.012)
    pad(x,2.507,.342,.06,.114,.013,warning)
    for i in range(2):
        screw(x,2.48+.052*i,.35,.009)
    pad(sign*.806,1.604,-.338,.854,1.883,.051,carbon,.062,.013)
    for j in range(18):
        y=.784+j*.089
        box((sign*.82,y,-.329),(.705,.02,.019),recess)
        box((sign*.82,y-.013,-.318),(.701,.006,.022),blue)
    for y in [1.197,1.543]:
        pad(sign*.79,y,-.243,1.003,.086,.118,dark,.013,.006)
        box((sign*.817,y,-.226),(.956,.03,.045),rubber)
        box((sign*.817,y,-.201),(.959,.013,.026),steel)
        for x1 in [.395,.707,1.221]:screw(sign*x1,y,-.19,.009)
    pad(sign*.704,2.288,-.276,.678,.221,.062,gun,.021,.005)
    text(sign*.704,2.318,-.273,'MANIPULATOR',.032,small,maxw=.51)
    text(sign*.704,2.242,-.273,'01   /   PROBE' if sign>0 else '02   /   GRIP',.055,white,maxw=.55)
    for k in range(2):
        tube((sign*(.17+k*.106),.649,-.309),(sign*(.17+k*.106),2.536,-.309),.024,steel if k==0 else dark,12)
    for y in [.763,1.34,2.448]:
        pad(sign*.217,y,-.247,.197,.137,.131,iron,.023,.006)
        for x1 in [.164,.275]:screw(sign*x1,y,-.239,.011)
    pad(sign*.652,.342,.426,.701,.188,.033,dark,.016,.006)
    for i in range(13):
        box((sign*(.396+i*.043),.347,.43),(.021,.132,.012),recess,roll(18))
    pad(sign*1.16,.35,.425,.235,.181,.025,gun,.032)
    bolts(sign*1.16,.35,.428,.067,4,.006,45)
    disc(sign*1.16,.446,.441,.026,.024,red if sign<0 else aqua,12)
    for i in range(5):
        box((sign*(.742+i*.125),.523,.458),(.066,.073,.012),warning,roll(29))
    # Conduit for the machine's horizontal drive stage.
    hose([(sign*1.27,1.958,-.27),(sign*1.044,1.893,-.23),(sign*.626,2.218,-.31),(sign*.289,2.213,-.33)],.017,wire)
    hose([(sign*1.27,.76,-.27),(sign*.923,.755,-.18),(sign*.642,.739,-.306),(sign*.269,1.002,-.287)],.012,oxide)
pad(0,2.646,.35,2.48,.107,.025,matte,.014)
box((0,2.594,.364),(2.397,.014,.009),aqua)
text(0,2.657,.351,'R A I L   /   M A I N T E N A N C E      1 7',.049,white)
for i in range(-5,6):box((i*.202,2.551,.164),(.19,.021,.106),ice)
pad(0,.338,.444,.443,.152,.038,matte,.018,.005)
text(0,.343,.446,'AUTO  COUPLER',.034,small,maxw=.379)
pad(0,1.359,-.089,.30,.265,.31,iron,.042,.009)
disc(0,1.359,-.056,.105,.08,rubber)
for s in [-1,1]:
    tube((s*.069,.646,-.344),(s*.069,2.485,-.344),.024,steel,12)
    pad(s*.069,2.458,-.316,.071,.103,.069,gun)
    for y in [1.186,1.531]:
        pad(s*1.201,y,-.164,.067,.132,.083,gun)
        screw(s*1.201,y,-.156,.012)
# Small chips and scratches in the paint, authored in mesh space.
def wear(x,y,z,L,t,c):
    for i in range(3):
        w=L*random.uniform(.1,.31); h=random.uniform(.00055,.0017)
        a=x+random.uniform(-.5,.5)*L
        b=y+(a-x)*t+random.uniform(-.002,.002)
        part([(a-w*.5,b-t*w*.5,z),(a-w*.16,b-h,z),(a+w*.5,b+t*w*.5,z),(a,b+h,z)],[(0,1,2,3)],c)
for s in [-1,1]:
    for i in range(3):wear(s*(.505+.063*i),.558,.456,.084,.038,chrome)
    for i in range(4):wear(s*(.859+.108*i),.547,.466,.059,-.132,carbon)
    wear(s*1.343,2.533,.345,.054,.207,gun)
# Drive platform rails, just low enough to clear the parked belts.
for i in [-1,1]:
    pad(i*.187,.611,.348,.189,.036,.692,iron,.013)
    pad(i*.187,.613,.35,.139,.017,.015,rubber)
# The fixed torso serves as a load path from shoulder trunnions to the drive.
layer("Core")
torso=[(-.151,-.21),(.151,-.21),(.221,-.16),(.285,.04),(.285,.149),(.224,.207),(-.224,.207),(-.285,.149),(-.285,.04),(-.221,-.16)]
hull(0,1.38,.125,torso,.315,gun,.018,steel)
pad(0,1.398,.181,.40,.343,.101,rubber,.049,.013)
# Recessed chest heat exchanger and segmented front cuirass.
pad(0,1.38,.192,.362,.303,.039,iron,.043,.012,steel)
pad(0,1.381,.199,.319,.257,.038,carbon,.038,.007)
pad(0,1.435,.217,.294,.114,.024,dark,.018,.008)
pad(0,1.438,.222,.253,.064,.011,recess,.008)
for j in range(13):
    box((.109-j*.0182,1.429,.223),(.012,.012+.004*(j%4),.006),aqua if j<8 else blue)
text(0,1.478,.218,'RELAY   //   017',.013,white)
for s in [-1,1]:
    q=[(.113,-.207),(.18,-.19),(.262,.024),(.281,.154),(.228,.214),(.024,.19),(.024,.147),(.165,.085),(.159,-.064),(.089,-.132)]
    hull(0,1.38,.21,sx(q,s),.116,ivory,.012,bone)
    q=[(.182,-.062),(.219,-.056),(.254,.045),(.223,.091),(.19,.074)]
    hull(0,1.38,.22,sx(q,s),.013,gun,.004)
    for y in [1.346,1.374,1.402,1.43]:
        step=(y-1.346)*.21
        box((s*(.207+step),y,.222),(.024,.013,.012),iron,roll(-s*17))
    q=[(.029,.151),(.199,.111),(.245,.162),(.214,.193),(.029,.174)]
    hull(0,1.38,.222,sx(q,s),.014,bone,.003)
    screw(.213*s,1.54,.227,.009)
    screw(.139*s,1.225,.214,.009)
    # Shoulder sockets, steel brake lines and side actuators.
    for left,right,r,c in [(.249,.284,.122,carbon),(.282,.30,.098,iron),(.298,.331,.076,chrome),(.327,.354,.096,dark)]:
        tube((s*left,1.46,0),(s*right,1.46,0),r,c,18)
    hose([(s*.227,1.437,.142),(s*.316,1.327,.203),(s*.238,1.115,.104),(s*.146,1.157,.085)],.013,wire)
    hose([(s*.21,1.437,.132),(s*.297,1.271,.186),(s*.246,1.137,.176),(s*.116,1.161,.09)],.009,oxide)
    pad(s*.14,1.185,.155,.064,.055,.179,rust,.01,.005)
pad(0,1.288,.222,.287,.108,.033,matte,.018,.006)
for j in range(6):
    box((0,1.251+j*.015,.23),(.232,.007,.022),blue)
for s in [-1,1]:
    for y in [1.261,1.31]:screw(.131*s,y,.234,.005)
pad(0,1.2,.184,.189,.064,.028,warning,.01)
text(0,1.201,.186,'R-17',.032,carbon)
tube((0,1.113,0),(0,1.187,0),.133,dark,24)
for y,c,r in [(1.14,steel,.138),(1.158,rubber,.132),(1.577,iron,.136),(1.601,dark,.125),(1.621,chrome,.098),(1.644,recess,.103),(1.661,steel,.101),(1.68,dark,.129),(1.692,aqua,.121),(1.706,iron,.121)]:
    tube((0,y-.012,0),(0,y+.011,0),r,c,24)
for s in [-1,1]:
    wear(.16*s,1.291,.211,.04,.71*s,iron)
    wear(.209*s,1.512,.223,.032,.24*s,steel)
    wear(.193*s,1.465,.211,.048,.19*s,steel)
for i in range(3):box((-.268+i*.024,1.567,.224),(.012,.016,.008),warning,roll(-28))

# Offset machine-vision head. A short hood and a split ceramic shield protect its optics.
layer("Optics")
hy=1.847; ox=.048; oy=1.855
# A rolling carriage couples the head to the vertical rails.
pad(0,hy,-.251,.189,.192,.093,carbon,.026,.009)
disc(0,hy,-.14,.076,.121,iron,16)
disc(0,hy,-.218,.087,.037,chrome,16)
shape=[(-.179,-.149),(.169,-.149),(.257,-.086),(.299,-.005),(.256,.122),(.179,.16),(-.216,.16),(-.28,.103),(-.302,-.036)]
hull(0,hy,.141,shape,.305,carbon,.021,iron)
pad(0,hy,.184,.479,.227,.081,matte,.033,.012)
for s in [-1,1]:
    for xa,xb,r,c in [(.25,.291,.109,iron),(.29,.307,.095,rubber),(.305,.323,.084,steel),(.322,.33,.066,matte),(.327,.334,.042,dark)]:
        tube((s*xa,hy,0),(s*xb,hy,0),r,c,20)
    for i in range(6):
        a=2*pi*i/6
        tube((s*.318,hy+.076*sin(a),.076*cos(a)),(s*.329,hy+.076*sin(a),.076*cos(a)),.005,chrome,6)
    hose([(s*.27,hy+.046,-.07),(s*.361,hy+.127,-.053),(s*.297,hy+.152,.001),(s*.229,hy+.137,.072)],.009,wire)
# Individually cut upper shell and forward-reaching ceramic brow.
hull(0,hy,.187,[(-.274,.045),(-.218,.092),(-.038,.103),(.001,.131),(.168,.117),(.246,.085),(.279,.04),(.297,.069),(.272,.143),(.206,.179),(-.23,.179),(-.298,.119)],.313,ivory,.013,bone)
hull(0,hy,.209,[(-.287,.082),(-.232,.113),(-.045,.12),(-.023,.156),(-.238,.157),(-.29,.128)],.076,blue,.006,iron)
hull(0,hy,.218,[(-.247,-.108),(-.199,-.147),(-.061,-.152),(-.058,-.115),(-.099,-.081),(-.216,-.078)],.085,ivory,.005,bone)
hull(0,hy,.22,[(.154,-.122),(.212,-.109),(.279,-.032),(.279,.047),(.231,.095),(.18,.073),(.192,-.033)],.08,ivory,.009,bone)
for a,b in [(-.251,.126),(-.207,-.113),(.232,-.036),(.244,.046)]:screw(a,hy+b,.221,.007)
# Rangefinder set into a shadow box. One horizontal slit and two readout lamps.
pad(-.17,hy+.009,.227,.158,.151,.064,iron,.025,.008)
pad(-.17,hy+.009,.234,.137,.128,.023,recess,.016,.003)
pad(-.17,hy+.037,.237,.115,.029,.006,glass,.008)
pad(-.17,hy+.037,.242,.095,.006,.007,aqua,.002,.001)
disc(-.196,hy-.011,.238,.023,.008,dark,16)
disc(-.196,hy-.011,.241,.016,.009,optic,16)
disc(-.196,hy-.011,.244,.008,.005,red,16)
slots(-.145,hy-.013,.239,.028,.005,4,.012,steel)
text(-.159,hy+.137,.211,'LIDAR',.021,white)
text(-.141,hy-.115,.219,'M17',.024,carbon)
for j in range(4):
    x=.07+j*.025
    box((x,hy+.163,.194),(.014,.024,.014),warning,roll(-24))
# Optical barrel, cut ridges, ferrule and coated front element.
disc(ox,oy,.216,.153,.119,gun,32,.135)
disc(ox,oy,.228,.133,.046,recess,32)
disc(ox,oy,.239,.128,.024,iron,32,.123)
disc(ox,oy,.264,.12,.039,dark,36)
for j in range(28):
    a=2*pi*j/28
    box((ox+.122*cos(a),oy+.122*sin(a),.246),(.006,.012,.03),steel if j%7==0 else carbon,roll(j*360/28))
ring(ox,oy,.274,.093,.117,.019,steel,40)
ring(ox,oy,.277,.081,.095,.025,matte,40)
ring(ox,oy,.283,.074,.082,.022,oxide,40)
disc(ox,oy,.267,.076,.018,recess,36)
disc(ox,oy,.272,.061,.007,optic,36,.058)
disc(ox,oy,.277,.041,.01,glass,32,.038)
disc(ox,oy,.279,.031,.006,optic,28)
disc(ox,oy,.281,.018,.008,aqua,24)
disc(ox+.017,oy+.019,.282,.008,.004,ice,12)
for j in range(6):
    a=j*60+7
    ring(ox,oy,.277,.099,.104,.004,matte,5,a,a+43)
    ring(ox,oy,.278,.099,.104,.004,aqua if j<3 else small,4,a+1,a+37)
bolts(ox,oy,.277,.108,6,.004,58)
# Raised telemetry aerial, arranged asymmetrically to avoid the parked hood.
tube((-.202,2.008,-.078),(-.202,2.052,-.078),.026,iron,12)
tube((-.202,2.051,-.078),(-.227,2.171,-.078),.011,wire,10,.006)
tube((-.227,2.17,-.078),(-.228,2.192,-.078),.013,red,10)
pad(.107,2.029,.068,.156,.024,.171,iron,.009)
for i in range(4):box((.058+.032*i,2.043,.006),(.016,.012,.089),dark)
wear(-.205,hy+.11,.21,.077,.18,steel)
wear(-.154,hy-.09,.219,.056,.021,iron)
wear(.207,hy+.042,.221,.024,.35,gun)
wear(.198,hy+.145,.188,.053,.042,steel)
layer("Iris")
for i in range(8):
    a=45*i
    # Chamfered aperture blades terminate in an octagonal pupil.
    def blade(q,r):
        p=radians(q+a)
        return (r*cos(p),r*sin(p))
    shape=[blade(12,.037),blade(-5,.069),blade(2,.074),blade(36,.074),blade(46,.066),blade(52,.036)]
    hull(ox,oy,.286,shape,.006,dark if i%2 else iron,.0008)
    ring(ox,oy,.287,.061,.065,.002,aqua if i in (0,4) else chrome,4,a+9,a+33)
    ring(ox,oy,.288,.037,.039,.002,small,3,a+17,a+48)

# Mirrored trunnion structure, but independently keyed tooling and hydraulic circuits.
for s,key in [(-1,'Clamp'),(1,'Probe')]:
    layer(key)
    x=.432*s;y=1.46
    # A double-rail shoe and captive locking pins travel with each arm.
    pad(x,1.363,-.143,.124,.399,.085,iron,.021,.007)
    for y1 in [1.197,1.543]:
        pad(x,y1,-.116,.193,.112,.106,gun,.021,.006,steel)
        pad(x,y1,-.108,.159,.031,.012,matte,.006)
        for dx in [-.061,.061]:screw(x+dx,y1,-.104,.008)
        box((x,y1,-.103),(.052,.012,.014),warning)
    disc(x,1.46,-.099,.09,.095,dark,16)
    for a,b,r,c in [(.321,.367,.081,iron),(.337,.451,.064,chrome),(.428,.473,.082,dark)]:
        tube((s*a,y,0),(s*b,y,0),r,c,20)
    disc(x,y,.135,.117,.244,carbon,22,.123)
    disc(x,y,.158,.117,.035,steel,24,.109)
    disc(x,y,.166,.099,.028,rubber,24)
    ring(x,y,.178,.052,.082,.03,iron,24)
    bolts(x,y,.179,.068,6,.006,0,chrome)
    disc(x,y,.176,.046,.038,carbon,16)
    disc(x,y,.181,.032,.02,dark,8)
    disc(x,y,.184,.021,.018,steel,8)
    box((x,y,.185),(.021,.008,.004),recess,roll(34))
    for j in range(4):
        ring(x,y,.171,.088,.093,.014,warning if j==0 else small,6,j*90+11,j*90+76)
    shell=[(-.09,.086),(-.05,.112),(.028,.117),(.111,.043),(.127,-.031),(.099,-.122),(.134,-.108),(.163,.001),(.109,.136),(.047,.169),(-.081,.151),(-.119,.119)]
    hull(x,y,.164,sx(shell,s),.269,warning if s<0 else bone,.01,rust if s<0 else ivory)
    for a,b in [(.104,.099),(.133,.008),(-.061,.133)]:screw(x+s*a,y+b,.166,.006)
    text(x+s*.015,y+.141,.166,'02' if s<0 else '01',.023,carbon)
    wear(x+s*.077,y+.126,.165,.052,-.64*s,iron)
    wear(x+s*.132,y-.038,.165,.026,.47*s,steel)
    # Forearm leans away from the chest. Pistons sit inside a protective power loom.
    cx=x+s*.045
    for dx in [-.051,.051]:
        A=V((x+dx,1.401,.021));B=V((cx+dx,1.161,.063))
        def Q(t):return A+(B-A)*t
        for a,b,r,c in [(0,.94,.016,chrome),(.04,.355,.026,dark),(.348,.421,.028,steel),(.722,1,.026,dark),(.694,.738,.031,oxide)]:
            tube(Q(a),Q(b),r,c,12)
    hose([(x+s*.105,1.431,-.057),(x+s*.239,1.33,-.022),(cx+s*.146,1.198,.062),(cx+s*.064,1.136,.094)],.021,wire,8,12)
    hose([(x+s*.112,1.433,-.017),(x+s*.209,1.337,.024),(cx+s*.129,1.218,.121),(cx+s*.064,1.16,.117)],.009,oxide,8,12)
    hose([(x+s*.061,1.392,.027),(x+s*.016,1.31,.14),(cx-s*.013,1.231,.112),(cx-s*.062,1.16,.096)],.01,wire)
    tube((cx,1.216,.049),(cx,.985,.049),.078,carbon,16,.061)
    hull(cx,1.118,.171,sx([(-.079,-.055),(-.046,-.093),(.031,-.093),(.089,-.014),(.094,.07),(.062,.112),(-.064,.111),(-.095,.066)],s),.195,ivory,.012,bone)
    pad(cx,1.155,.178,.14,.098,.018,iron,.011,.004)
    pad(cx,1.155,.181,.112,.074,.014,matte,.008)
    slots(cx,1.155,.184,.09,.006,4,.015,steel)
    text(cx,1.073,.174,'GRIP' if s<0 else 'I/O',.02,carbon)
    wear(cx,1.217,.172,.097,.017,iron)
    wear(cx-.069*s,1.077,.172,.019,.046,gun)
    for i in [-1,1]:screw(cx+.064*i,1.11,.176,.005)
    for gap,r,c in [(0,.071,iron),(.018,.067,dark),(.035,.065,steel),(.051,.061,rubber),(.064,.063,oxide)]:
        tube((cx,1.056-gap,.053),(cx,1.038-gap,.053),r,c,16)
    if s<0:
        pad(cx,.972,.139,.193,.083,.16,iron,.018,.005)
        for a in [-1,1]:
            # Replaceable serrated jaw inserts in a six-pin gripper.
            q=[(.031,-.096),(.077,-.094),(.114,-.008),(.091,.027),(.067,.027),(.04,-.044)]
            hull(cx,.936,.13,sx(q,a),.099,gun,.005,steel)
            q=[(.044,-.113),(.066,-.098),(.09,-.028),(.068,-.029),(.03,-.092)]
            hull(cx,.936,.14,sx(q,a),.122,warning,.005,rust)
            for d,b in [(.061,.97),(.081,.911)]:
                disc(cx+a*d,b,.143,.022,.021,steel,14)
                screw(cx+a*d,b,.145,.008)
            pad(cx+a*.029,.84,.135,.019,.046,.11,matte,.004)
            for n in range(4):box((cx+a*.019,.826+.01*n,.075),(.006,.005,.11),rubber)
    else:
        for y1,y2,r,r2,c in [(.986,.935,.06,.05,dark),(.937,.916,.05,.046,iron),(.916,.907,.046,.046,aqua),(.907,.865,.046,.027,steel),(.865,.794,.013,.011,chrome),(.794,.777,.011,.002,oxide)]:
            tube((cx,y1,.052),(cx,y2,.052),r,c,16,r2)
        hose([(cx+.067,1.118,.088),(cx+.14,1.08,.097),(cx+.104,.94,.059),(cx+.032,.953,.047)],.01,wire)
        for i in [-1,1]:
            beam((cx+i*.046,.938,.056),(cx+i*.058,.862,.056),.014,.022,iron)
            tube((cx+i*.058,.862,.056),(cx+i*.057,.843,.056),.008,oxide,8)

# A two-track magnetic crawler with individual rubber shoes, pins and idler drums.
layer("Drive")
pad(0,1.003,-.233,.194,.149,.127,iron,.013)
pad(0,1.003,-.16,.173,.136,.099,dark,.015)
pad(0,1.028,.212,.489,.194,.391,gun,.035,.011)
pad(0,1.053,.26,.224,.121,.097,ivory,.02,.007)
pad(0,1.055,.271,.171,.063,.03,matte,.008)
for j in range(7):box((-.059+j*.02,1.055,.274),(.011,.031,.008),aqua if j<4 else blue)
tube((0,1.113,0),(0,1.137,0),.142,steel,24)
for s in [-1,1]:
    x=s*.198
    for z in [-.16,0,.168]:
        for d,r,c in [(.157,.103,rubber),(.169,.086,iron),(.177,.064,dark),(.184,.035,oxide),(.19,.019,steel)]:
            tube((x-d/2,1.003,z),(x+d/2,1.003,z),r,c,16)
    for side in [-1,1]:
        for i in range(6):
            z=-.136+i*.055
            box((x,1.003+side*.114,z),(.164,.022,.053),rubber)
            for j in [-1,1]:
                box((x+j*.043,1.003+side*.13,z),(.072,.012,.031),gun,rot(j*18))
        for j in range(9):
            a=pi*(j+.5)/9
            # Radial axis: y=cos(a), z=sign*sin(a)
            r=Matrix.Rotation(side*a,3,'X')
            p=V((x,1.003+.116*cos(a),side*(.165+.116*sin(a))))
            box(p,(.16,.024,.044),rubber,r)
            for i in [-1,1]:
                box(p+r@V((.04*i,.015,0)),(.072,.013,.025),iron,r@rot(i*15))
            q=p+r@V((0,-.007,0))
            tube(q-X*.088,q+X*.088,.007,dark,6)
    pad(x,1.127,.226,.199,.042,.38,carbon,.009,.003)
    for j in range(3):
        box((x-.035+.035*j,1.126,.227),(.017,.031,.005),warning,roll(24))
# Mesh export precedes all presentation transforms, light rigs and keyframes.
objects=compile_parts(origin)
for key,o in objects.items():
    if o.data.validate(verbose=True):raise ValueError("invalid mesh "+key)
    o.data.calc_loop_triangles()
    print(key,len(o.data.loop_triangles), "triangles", tuple(o.location))
export(objects,dest)

# The animation is only for preview. In play, MetroServiceRobot drives the sockets.
rig=bpy.data.objects.new("R17 - inspection stand",None)
bpy.context.collection.objects.link(rig);rig.scale.x=-1
parked={"Optics":(0,.31,0),"Probe":(.53,0,0),"Clamp":(-.53,0,0),"Drive":(0,-.245,0)}
for name,obj in objects.items():
    obj.parent=rig
    if name in parked:
        docked=obj.location.copy()
        start={"Optics":67,"Probe":44,"Clamp":38,"Drive":14}[name]
        for frame,in_place in [(1,False),(start,False),(start+27,True),(141,True),(187,False)]:
            obj.location=docked if in_place else docked+V(blender(parked[name]))
            obj.keyframe_insert(data_path="location",frame=frame)
iris=objects["Iris"]; iris.parent=objects["Optics"]
iris.location=V(blender((.048,.008,.281)))
for frame,yaw,angle in [(1,0,0),(92,0,0),(110,0,40),(124,16,152),(140,0,103),(187,0,0)]:
    head=objects["Optics"];head.rotation_euler.z=radians(yaw);head.keyframe_insert(data_path="rotation_euler",frame=frame)
    iris.rotation_euler.y=radians(angle);iris.keyframe_insert(data_path="rotation_euler",frame=frame)
for (hexcol,tag),m in hp.palette.items():
    n=m.node_tree.nodes.get("Principled BSDF")
    n.inputs['Metallic'].default_value=[.31,.11,.76,.04,.40,.04,.26,.71][tag]
    n.inputs['Roughness'].default_value=[.39,.28,.28,.61,.15,.21,.46,.34][tag]
    if tag in [1,5]:
        n.inputs['Emission Color'].default_value=m.diffuse_color
        n.inputs['Emission Strength'].default_value=2.4
scene=bpy.context.scene
scene.frame_end=187;scene.frame_set(110)
scene.world=bpy.data.worlds.new("Workshop")
scene.world.color=(.055,.066,.092)
scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.cycles.max_bounces=4;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.resolution_x=1152;scene.render.resolution_y=864
scene.view_settings.look='AgX - Medium High Contrast'
def aim(cam,at):cam.rotation_euler=(V(at)-cam.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,p,size,power,c,at=(0,0,1.4)):
    d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=c;d.shape="DISK";d.size=size
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
    o.location=p;aim(o,at)
lamp("Key",(-1.45,-1.46,3.04),1.5,100,(1,.95,.85))
lamp("Softbox",(1.75,-1.02,1.53),1.6,85,(.49,.74,1))
lamp("LED",(0,-.174,2.51),.92,19,(.64,.96,1))
lamp("Inspection",(.97,-.393,.803),.43,8,(1,.47,.21))
d=bpy.data.cameras.new("Inspection camera")
cam=bpy.data.objects.new("Inspection camera",d);bpy.context.collection.objects.link(cam);scene.camera=cam
cam.location=(.53,-3.36,1.817);d.lens=53
aim(cam,(0,-.02,1.48))
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active;sp.region_3d.view_perspective='CAMERA'
        sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
        sp.shading.cavity_type='WORLD';sp.shading.show_object_outline=False
scene.render.filepath=str(dest/'Assembled.png')
bpy.ops.wm.save_as_mainfile(filepath=str(home/'ServiceRobotMK2.blend'),compress=True)
bpy.ops.render.render(write_still=True)
scene.frame_set(1);cam.location=(.93,-5.36,2.21);d.lens=51;aim(cam,(0,0,1.364))
scene.render.resolution_x=1080;scene.render.resolution_y=972
scene.render.filepath=str(dest/'Parked.png')
bpy.ops.render.render(write_still=True)
