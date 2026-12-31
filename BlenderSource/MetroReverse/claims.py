"""The unmanned claims office. Run with Blender in factory-startup background mode."""
import sys
from pathlib import Path
folder=Path(__file__).parent
root=folder.parents[1]
sys.path.insert(0,str(folder))
from hardparts import *
bpy.context.preferences.filepaths.save_version=0
D='18252a';B='313f41';T='326660';E='597f79';A='acb2a7';O='bf5327';W='d3c5a0';R='8e201e'
ice=('b5ffec',1);mist=('c69cfb',1);light=('fff2c5',1);red=('ff3622',1)
tile=('b0afa1',2);floor=('676e71',3);iron=('3d4447',4);jade=('376865',4)
def wall(x,z,w,d,h=5,return_extension=0):
    # Preserve the original structural collision. Terminate the green skirt at
    # the top of the plinth, and recess the wall core into the plinth.
    hit((x,h/2,z),(w,h,d))
    w+=2*return_extension
    box((x,(h+.12)/2,z),(w,h-.12,d),tile)
    box((x,.086,z),(w+.056,.188,d+.056),D)
    for y,k,c in [(.78,1.20,jade),(2.24,.16,O),(h-.14,.26,iron)]:
        box((x,y,z),(w+.04,k,d+.04),c)
def lamp(x,y,z,c=ice,a=0):
    box((x,y+.09,z),(1.74,.13,.36),D,a)
    for i in [-.086,.086]:
        p=V((x,y,z))+rot(a)@V((0,0,i));t=rot(a)@V((.80,0,0))
        tube(p-t,p+t,.042,c,8)
    for i in [-.78,.78]:box(V((x,y,z))+rot(a)@V((i,0,0)),(.052,.21,.38),B,a)
def post(x,z,h):
    hit((x,h/2,z),(.84,h,.85))
    box((x,h/2,z),(.84,h-.24,.85),tile)
    box((x,.166,z),(.896,.348,.906),B)
    for y,k,c in [(1.57,2.46,jade),(2.92,.14,O),(h-.42,.84,B)]:
        box((x,y,z),(.88,k,.89),c)
    stamp((x,1.9,z-.46),.56,.48,43)
    for i in (-1,1):box((x+i*.418,1.36,z-.448),(.05,2.68,.04),iron)
def strip(path,w=.085,c=W,offset=0,y=.005):
    # Floor paint stays in XZ. Share each mitred corner so adjacent quads
    # meet edge to edge, including the parallel line around the office.
    normals=[]
    for (x,z),(u,t) in zip(path,path[1:]):
        length=math.hypot(u-x,t-z)
        normals.append(((t-z)/length,(x-u)/length))
    verts=[]
    for i,(x,z) in enumerate(path):
        ax,az=normals[max(0,i-1)]
        bx,bz=normals[min(i,len(normals)-1)]
        scale=1+ax*bx+az*bz
        for edge in (offset-w/2,offset+w/2):
            verts.append((x+edge*(ax+bx)/scale,y,z+edge*(az+bz)/scale))
    part(verts,[(j,j+2,j+3,j+1) for j in range(0,len(verts)-2,2)],c)
def gate(key):
    layer(key)
    box((0,1.44,.09),(2.04,2.88,.24),D)
    for i in (-1,1):
        box((i*.427,1.32,-.044),(.828,2.54,.095),jade)
        box((i*.424,1.69,-.108),(.48,.98,.052),A)
        box((i*.424,1.69,-.144),(.406,.906,.052),D)
        for j in range(6):box((i*.424,.26+j*.07,-.101),(.58,.03,.055),B)
        for j in range(9):box((i*.902,.25+j*.265,-.087),(.094,.139,.074),O)
        box((i*.138,1.14,-.23),(.041,.366,.066),W)
        for y in [.96,1.32]:box((i*.138,y,-.16),(.057,.051,.16),A)
    stamp((0,2.721,-.041),1.52,.257,2)
    box((0,2.527,-.131),(1.63,.04,.076),ice)
    box((.36,.78,-.117),(.38,.31,.1),D)
    box((.36,.832,-.19),(.29,.04,.052),red)
    stamp((.36,.76,-.192),.28,.081,40)
gate('Portal00')
layer('ClaimsHall')
box((0,-.22,10.5),(18,.44,21),floor,0,True)
box((0,5.14,10.5),(18,.32,21),iron)
for side in (-1,1):wall(9.1*side,10.5,.3,21)
wall(0,-.11,18,.32)
wall(-3.94,21,4,.46);wall(7,21,4,.46)
box((0,6.26,21),(18,4.72,.62),iron)
box((0,3.98,21),(18,.18,.71),B)
# Retaining beams end below the walking surface at both openings.
for s in [-1,1]:box((9.14*s,-.6975,40),(.32,1.365,38),iron)
for z in [21,59]:box((0,-.6975,z),(18.024,1.365,.32),iron)
for z in [3,9,15,20]:
    box((0,4.8,z),(18,.37,.64),B)
    for x in [-6.15,6.15]:post(x,z,4.8)
    for x in [-5.1,1.25,5.1]:lamp(x,4.26,z,ice if x!=5.1 or z!=15 else mist,90)
for x in [-4.39,2.91,3.17,7.93]:
    tube((x,4.41,0),(x,4.41,21),.096,B)
    for i in range(11):tube((x,4.41,2*i),(x,4.41,2*i+.065),.124,A)
for width,offset in [(.081,0),(.028,.138)]:
    strip([(-4.7,.09),(-4.7,4.93),(-5.07,5.8),(-5.07,10.34),
           (-3.7,11.7),(-.68,11.7),(1.25,10.03),(1.25,21)],width,offset=offset)
    # Leave the two branch ends clear of the through route.
    strip([(1.25,9.77),(1.25,4.96),(.21,4.16),(-3.71,4.16),(-4.4,4.697)],width,offset=offset)
for z,idx in [(12.4,1),(20,1),(4,42)]:
    x=1.18
    for i in [-.92,.92]:tube((x+i,3.8,z),(x+i,5,z),.016,A)
    box((x,3.52,z),(2.53,.74,.16),B);stamp((x,3.52,z-.09),2.39,.65,idx);stamp((x,3.52,z+.09),2.39,.65,42,180)
# Octagonal glass office, steel cornices with a ribbed mint lightbox
layer('Office')
points=[(-3.58,6),(-.42,6),(.36,6.78),(.36,9.48),(-.42,10.26),(-3.58,10.26),(-4.36,9.48),(-4.36,6.78)]
for j,(x,z) in enumerate(points):
    q,t=points[(j+1)%8];L=math.hypot(q-x,t-z);a=-math.degrees(atan2(t-z,q-x));mx=(x+q)/2;mz=(z+t)/2
    for y,k,w,c in [(.52,1.04,.15,jade),(.09,.18,.21,D),(.968,.13,.24,B),(1.049,.047,.31,A),(3.21,.62,.24,ice),(2.878,.08,.29,B),(3.55,.125,.37,iron),(3.434,.046,.30,A)]:
        # Step the trim returns at each corner of the octagonal booth.
        box((mx,y,mz),(L+.038+(w-.15)*.4,k,w),c,a)
    for n in range(int(L/.054)):
        u=(n+.5)/int(L/.054);box((x+(q-x)*u,3.21,z+(t-z)*u),(.009,.55,.245),E,a)
    for n in range(int(L/.39)):
        u=(n+.5)/int(L/.39)
        for y in [.24,.843]:box((x+(q-x)*u,y,z+(t-z)*u),(.028,.028,.167),A,a)
    box((x,1.81,z),(.122,3.56,.13),B,a)
    box((x,1.89,z),(.139,1.64,.145),A,a)
    layer("FrontGlass" if j==0 else "WiredGlass")
    box((mx,1.973,mz),(L,1.798,.014),('74aaa0',5),a);layer('Office')
hit((-2,1.78,8.13),(4.43,3.56,4.22))
box((-2,3.55,8.13),(4.17,.141,3.926),iron)
stamp((-2,3.18,5.872),2.55,.50,0)
box((-2,1.007,6.42),(3.21,.112,1.24),B)
box((-2,.897,5.744),(1.03,.07,.39),A)
box((-2,.95,5.91),(1.19,.107,.149),D)
box((-2,1.95,7.24),(3.29,1.97,.14),tile)
lamp(-2,2.86,6.66,light)
# frozen wall clock
for z,r,c in [(7.11,.38,D),(7.051,.355,A),(7.023,.329,W)]:tube((-1.26,2.36,z),(-1.26,2.36,z-.039),r,c,48)
for i in range(60):
    a=i*math.pi/30
    box((-1.26+.286*sin(a),2.36+.286*cos(a),6.973),(.012,.066 if i%5==0 else .024,.014),D,Matrix.Rotation(-a,3,'Z'))
for a,l in [(1.204,.188),(1.781,.262)]:beam((-1.26,2.36,6.96),(-1.26+sin(a)*l,2.36+cos(a)*l,6.96),.022,.025,D)
tube((-1.26,2.36,6.93),(-1.26,2.36,6.98),.029,R)
for i in range(4):
    x=-1.79+i*.268
    box((x,1.662,7.115),(.209,.39,.016),W)
    for k in range(9):box((x,1.55+.026*k,7.1),(.152,.008,.008),B)
    box((x,1.85,7.07),(.071,.046,.076),A)
box((-1.04,1.172,6.43),(.62,.236,.47),W)
box((-1.04,1.29,6.403),(.373,.08,.262),B)
stamp((-1.04,1.15,6.182),.422,.172,44)
for k in range(5):box((-3.18,1.09+.049*k,6.413),(.416,.04,.46),W if k%2 else E,k*4)
# Anomaly. Pivot sits in the canopy, independently portable.
layer('Rain')
cx=-2.48
arc((cx+.105,2.56,6.164),X,Y,.105,.021,'b9793d',0,180,18)
tube((cx,2.28,6.164),(cx,2.56,6.164),.022,'926132')
tube((cx,1.213,6.164),(cx,2.355,6.164),.023,A)
for i in range(14):
    a=i*pi/7;b=(i+1)*pi/7
    heights=[1.299,1.392,2.092,2.278,2.33+.047*sin(5*a)]
    def rib(k,u,scale=1):
        r=[.032,.057,.128,.187,.119][k]*scale
        return (cx+cos(u)*r,heights[k],6.164+sin(u)*r)
    for j in range(4):
        part([rib(j,a,.82),rib(j+1,a,.82),rib(j+1,(a+b)*.5),rib(j,(a+b)*.5)],[(0,1,2,3)],'e21320')
        part([rib(j,(a+b)*.5),rib(j+1,(a+b)*.5),rib(j+1,b,.82),rib(j,b,.82)],[(0,1,2,3)],'940416')
tube((cx,2.055,6.164),(cx,2.105,6.164),.134,'9b0b16',20)
box((cx,2.08,6.021),(.039,.041,.013),W)
layer("Droplet")
tube((cx,1.105,6.164),(cx,1.165,6.164),.014,ice,10,.002)
for r in [.063,.108,.159]:arc((cx,1.074,6.164),X,Z,r,.002,ice,0,360,26)
# Numbered enamel lockers and two shelter cabinets
layer('Lockers')
for x,z,k in [(3.92,10,9),(-2.51,13.7,33),(4.17,16.1,21)]:
    box((x,1.17,z),(3.42,2.34,.82),D,0,True)
    for i in range(6):
        for j in range(2):
            u=x+(i-2.5)*.56;y=.609+j*1.126;id=k+i+6*j
            if id==17:layer("Latch17")
            box((u,y,z-.435),(.538,1.095,.052),jade)
            stamp((u,y+.292,z-.466),.234,.135,id+(16 if id>=33 else 7))
            box((u-.157,y,z-.477),(.089,.161,.042),B)
            box((u-.157,y+.014,z-.503),(.033,.083,.028),W)
            for a in range(4):
                box((u,y-.413+.046*a,z-.47),(.282,.027,.028),D)
                box((u,y-.397+.046*a,z-.482),(.289,.012,.024),E)
            if id==17:box((u,y+.426,z-.475),(.227,.025,.024),red)
            if id==17:layer("Lockers")
    box((x,2.358,z),(3.56,.087,.97),E)
    for i in range(5):box((x-1.1+i*.55,1.15,z+.413),(.022,2.24,.028),T)
for x,z in [(5,3.43),(-6,13.0),(4.46,19.77)]:
    box((x,1.221,z),(1.322,2.442,.98),D,0,True)
    for i in [-1,1]:
        box((x+.32*i,1.218,z-.51),(.62,2.39,.064),jade)
        box((x+.1*i,1.22,z-.598),(.04,.49,.08),A)
        for j in range(8):box((x+.32*i,.23+j*.06,z-.559),(.37,.031,.055),D)
    stamp((x,1.88,z-.569),1.07,.43,3)
    box((x,2.36,z-.58),(1.172,.063,.082),ice)
def case(x,y,z,w,h,d):
    box((x,y+h/2,z),(w,h,d),random.choice(['83573b','75513e','68513d','796d53']))
    for s in [-1,1]:
        box((x+.344*w*s,y+h/2,z),(.051,h+.027,d+.035),D)
        box((x+.344*w*s,y+.62*h,z-d/2-.028),(.076,.081,.028),A)
        box((x,y+.098*h,z+s*d/2),(w+.01,.039,.021),B)
    # Riveted handle feet bridge the air gap above each suitcase.
    for side in (-1,1):
        box((x+side*.077,y+h+.012,z),(.034,.036,.038),B)
    box((x,y+h+.047,z),(.213,.061,.046),D)
layer("Luggage")
for x,z in [(3.57,6.42),(-6.18,6),(3.88,13.17)]:
    hit((x,.784,z),(1.44,1.568,1))
    box((x,.253,z),(1.49,.11,1.02),B)
    for i in (-1,1):
        for j in (-1,1):
            u=x+i*.679;t=z+j*.421
            tube((u-.06,.13,t),(u+.06,.13,t),.122,D)
            tube((u,.18,t),(u,1.69,t),.028,A)
        for y in [.43,.91,1.59]:
            tube((u,y,z-.42),(u,y,z+.42),.023,A)
            tube((x-.68,y,z+i*.421),(x+.68,y,z+i*.421),.023,A)
    for i in range(2):case(x-.347+.681*i,.325,z,.613,.63,.7)
    case(x+.114,1,z,.858,.413,.62)
# Oval baggage carousel
for side in [-1,1]:
    for i in range(33):
        a=i*pi/33
        x=-2.17+side*(1.31+1.42*sin(a));z=17.56+1.42*cos(a)
        box((x,.41,z),(.962,.82,.148),B,side*(math.degrees(a)-90))
        box((x,.837,z),(.913,.049,.106),A,side*(math.degrees(a)-90))
    for i in range(21):box((-3.44+i*.126,.832,17.56+side*1.42),(.109,.046,.947),A)
    box((-2.17,.396,17.56+side*1.42),(2.7,.799,.961),B)
hit((-2.17,.42,17.56),(6.22,.84,3.689))
for x,z in [(-3.51,16.23),(-2.17,16.23),(-.84,18.9),(-4.64,17.47)]:case(x,.868,z,.919,.677,.62)
# Headlight on an automatic track inspection trolley
layer('Surveyor')
for i in (-1,1):
    for j in (-1,1):
        x=.324*i;z=.32*j
        tube((x-.065,.184,z),(x+.065,.184,z),.184,D,18)
        tube((x-.079,.184,z),(x+.079,.184,z),.111,B,18)
    tube((.27*i,.39,.31),(0,1.53,.0),.036,A)
    tube((.27*i,.39,-.31),(0,1.53,.0),.036,B)
box((0,.372,0),(.613,.364,.83),iron)
box((0,.389,.424),(.431,.069,.028),red)
box((0,.569,0),(.66,.071,.87),O)
tube((0,.51,0),(0,1.41,0),.069,D)
for z,r,c in [(-.28,.191,B),(.061,.241,iron),(.218,.26,O),(.268,.218,D),(.303,.191,light)]:
    tube((0,1.568,z-.152),(0,1.568,z),r,c,24)
for i in range(7):
    x=(i-3)*.05;h=sqrt(.042-x*x)
    tube((x,1.568-h,.322),(x,1.568+h,.322),.009,B,8)
tube((0,1.77,0),(0,1.897,0),.058,red)
layer('Tracks')
wall(9.14,40,.32,38,8.52)
# Western recess wraps around the stair toe. A player must be able to walk from
# the bottom landing to the roller gate without jumping over the rails.
wall(-9.14,31.75,.32,21.5,8.52)
wall(-9.14,58,.32,2,8.52)
box((-9.14,5.93,49.75),(.32,5.2,14.5),iron,0,True)
# The recess ends at the platform edge x=-9. Keep the collision seam covered.
box((-10.315,-.65,49.75),(2.63,1.30,14.5),floor)
hit((-10.31,-.65,49.75),(2.64,1.30,14.5))
box((-10.31,3.44,49.75),(2.64,.24,14.5),B)
wall(-11.73,49.75,.27,14.5,3.44)
# Overlap the reveals by 12 mm so the upper return trim clears the tiled
# west wall. The colliders keep the original width of the recess.
for z in [42.54,56.96]:wall(-10.33,z,2.66,.28,3.44,return_extension=.012)
for z in [44,48,52,55.5]:lamp(-10.27,2.98,z,ice if z!=48 else mist,90)
strip([(-7.39,54.38),(-10.31,54.38),(-10.31,44.77),(-7.37,44.77),(-7.37,21.99)],.113,'cf943d')
for z in (54.38,46,49):
    if z==54.38:
        strip([(-8.84,z-.29),(-9.19,z),(-8.84,z+.29)],.083,y=.010)
    else:
        strip([(-10.6,z),(-10.31,z-.38),(-10.02,z)],.083,y=.010)
stamp((-7.64,1.74,56.955),1.86,.451,6)
box((-7.64,1.74,57.08),(1.99,.58,.21),D,0,True)
stamp((-11.54,1.63,54.46),1.62,.49,6,-90)
stamp((-10.36,1.61,42.72),1.82,.46,42,180)
for z in [21.1,59]:
    if z==59:wall(0,z,18,.31,8.52)
wall(-3.975,21.37,4.01,.31,8.52);wall(7,21.37,4,.31,8.52)
box((0,8.62,40),(18.4,.35,38.9),iron)
for x,w in [(1.5,7),(-7.5,3)]:
    box((x,-.652,40),(w,1.304,38),floor,0,True)
for x in (-4,7):
    box((x,-1.335,40),(4,.28,38),iron,0,True)
    # The night train stops at x=6.66, slightly off centre in the eastern trench.
    centre=6.66 if x>0 else x
    for i in range(67):
        z=21.4+i*.564
        box((centre,-1.092,z),(2.593,.185,.251),B)
        for s in (-1,1):box((centre+s*.782,-.972,z),(.327,.098,.298),iron)
    for s in (-1,1):
        box((centre+s*.782,-.918,40),(.099,.194,38),B)
        box((centre+s*.782,-.804,40),(.153,.066,38),A)
    edge=x+(2.34 if x<0 else -2.34)
    strip([(edge,21),(edge,58.81)],.186,'d59536')
# Platform collision lips, retain views into both track wells
for x in (-2,-6,5):hit((x,1,40),(.075,2.47,38))
for i,z in enumerate(range(23,59,6)):
    post(3.57,z,8.52)
    # Set the last four ribs behind the stringer, clear of the landing and stairs.
    west=-8.75 if z>=35 else -8.53
    for x in (west,8.53):
        box((x,4.22,z),(.746,8.44,.91),iron,0,True)
    for x in [west,3.57]:
        s=1 if x<0 else -1
        beam((x,6.18,z),(x+s*2.07,8.18,z),.69,.612,B)
        box((x,.293,z),(.947,.586,1.02),iron)
        lamp(x+s*1.31,3.27 if x>0 else 6.27,z,mist if i%3==2 else ice)
        box((x+s*.82,3.46 if x>0 else 6.46,z),(1.7,.068,.11),B)
    box((0,8.18,z),(18,.61,.94),B)
    # Suspend the service light from the pipe, outside the descending handrail.
    lamp(-8.65,2.46,z+2.7,ice,90)
    for end in (-.72,.72):
        box((-8.65,2.75,z+2.7+end),(.046,.352,.044),B)
    for x in (-8.49,1.28,1.59,1.9):
        tube((x,7.52,z-2),(x,7.52,z+4),.119,B)
        tube((x,7.52,z),(x,7.52,z+.11),.148,A)
for z in (24,39.9,50.1):
    for x in [4.28,-1.32]:
        box((x,-.004,z),(.48,.019,.61),D)
        for i in range(9):box((x-.2+i*.05,.012,z),(.02,.02,.59),A)
for y in [2.94,3.15,3.39]:
    tube((-8.687,y,21),(-8.687,y,59),.075,B)
# Place the extractor grilles in the clear bays, not behind the columns.
for z in (26,38,50):
    tube((-9,5.19,z),(-8.858,5.19,z),1.626,D,48)
    arc((-8.773,5.19,z),Y,Z,1.605,.076,B,0,360,48)
    for j in range(8):
        a=j*pi/4
        box((-8.813,5.19+.826*cos(a),z+.826*sin(a)),(.067,1.238,.478),E,Matrix.Rotation(a+.19,3,'X'))
    tube((-8.862,5.19,z),(-8.766,5.19,z),.313,B,18)
    for i in range(-8,9):
        v=i*.185;h=sqrt(2.48-v*v)
        for x,u,t in [(-8.74,Y,Z),(-8.692,Z,Y)]:
            p=V((x,5.19,z))+v*u
            tube(p-h*t,p+h*t,.021,B,8)
layer('Footbridge')
# One post at each return, including where the stair and landing meet.
posts=[]
def rail(p,q,net=False):
    p=V(p);q=V(q)
    for h in [.12,.548,1.09]:beam(p+h*Y,q+h*Y,.056,.062,O)
    n=math.ceil((q-p).length/1.48)
    for j in range(n+1):
        t=p+(q-p)*(j/n)
        if all((t-old).length > .035 for old in posts):
            posts.append(t)
            beam(t,t+Y*1.124,.076,.076,O)
        if net and j<n:beam(t+.103*Y,t+(q-p)/n+Y*1.06,.044,.072,O)
    if p.y==q.y:
        s=q-p;hit((p+q)/2+.634*Y,(abs(s.x)+.067,1.27,abs(s.z)+.067))
    if net:
        # Narrow square mesh produces moire when looking along the bridge.
        # Keep the orange bracing and recess three dark pickets in each bay.
        for j in range(n):
            for fraction in (.25,.5,.75):
                b=p+(q-p)*((j+fraction)/n)
                beam(b+.138*Y,b+1.068*Y,.036,.036,B)
for x,z,s in [(-.492,26,1),(-7.274,53,-1)]:
    for i in range(19):
        t=z+s*(i+.5)*.322
        box((x,(i+1)*.18-.101,t),(1.987,.202,.331),iron)
        # The nosing used to be buried just 0.5 mm under the tread.
        box((x,(i+1)*.18-.018,t-.158*s),(1.983,.045,.044),A)
        if i%3==0:box((x,(i+1)*.18-.149,t-.169*s),(.266,.038,.024),W)
    # Single standing collision ramp and two slope-following rail volumes
    angle=-s*math.degrees(atan2(.18,.322))
    for j in [-1,0,1]:
        hit((x+j*.972,1.71+(.615 if j else -.037),z+s*3.059),(.071 if j else 1.93,1.31 if j else .194,7.011))
        hits[-1]['r']=angle
    for i in [-1,1]:
        u=x+.973*i;rail((u,.086,z),(u,3.42,z+s*6.118))
        beam((u,-.084,z),(u,3.24,z+s*6.118),.15,.23,O)
    # No one can get wedged under the low end.
    hit((x,0.688,z+s*3.47),(1.91,1.376,1.25))
    for i in [-1,1]:
        box((x+.911*i,1.206,z+s*4.626),(.118,2.412,.118),O)
for x,z,w,d in [(-4.1,33.222,9.2,2.208),(-7.274,40.604,1.986,12.556)]:
    box((x,3.288,z),(w,.264,d),iron,0,True)
    # End each tread inside the stringer so the riser has one exposed face.
    for i in range(int(d/.176)):
        box((x,3.424,z-d/2+.088+.176*i),(w-.04,.011,.034),A)
for x,z,q,t in [(-8.675,32.118,-1.46,32.118),(-8.675,32.118,-8.675,34.31),(-6.28,34.31,.483,34.31),(.483,32.118,.483,34.31),(-6.28,34.31,-6.28,46.88),(-8.261,34.31,-8.261,46.88)]:
    rail((x,3.42,z),(q,3.42,t),True)
for x in [-8.16,-6.4]:
    for z in [34.56,40.64,46.625]:box((x,1.64,z),(.11,3.272,.115),B,0,True)
box((1.62,3.566,21.57),(2.37,.52,.09),B)
stamp((1.62,3.566,21.622),2.19,.452,6,180)
box((-3.65,2.78,32.174),(2.91,.53,.11),D)
stamp((-3.65,2.78,32.113),2.72,.44,46)
for x,z in [(-7.57,36),(-7.57,45.45)]:lamp(x,5.83,z,ice,90)
box((-8.412,4.828,36.728),(.463,1.527,1.097),B)
stamp((-8.17,4.99,36.728),.881,.529,4,-90)
for i in range(4):box((-8.16,4.458,36.46+i*.185),(.067,.098,.12),red if i==1 else ice)
box((-8.137,5.527,36.728),(.211,.08,1.21),O)
for x in (-2.96,-1.09):
    strip([(x-.23,3.99),(x,3.62),(x+.23,3.99)],.058)
for z in [22.431,24.3,36.6,42.4,51.2]:
    strip([(-.738,z),(-.545,z+.289),(-.352,z)],.071)
    strip([(-.545,z-.43),(-.545,z+.155)],.071)
# Switchback to the claims office
box((-7.5,3.43,21.16),(3.042,1.03,.29),D)
stamp((-7.5,3.21,21.315),2.46,.46,6,180)
layer('RollingGate')
for j in range(23):
    box((-7.5,.079+j*.13,21.17),(3,.125,.132),B if j%3 else jade)
box((-7.5,.102,21.167),(3.024,.165,.27),O)
stamp((-7.5,1.64,21.245),1.083,.482,6,180)
# Rail end detail, embedded main line diagrams and porcelain insulators
layer('Soffit')
for y in (.67,1.14,1.58):
    tube((-8.82,y,21.2),(-8.82,y,41.8),.058,B)
for z in (27,36):
    for dz in range(-5,6,2):
        box((-8.76,1.1,z+dz),(.083,1.2,.105),B)
for z in (23.1,35.1,47.1):
    for x in [2.26,-7.07]:
        y=3.27 if x>0 else 6.27
        for i in range(9):
            box((x+(i-4)*.181,y-.072,z-.1),(.014,.024,.42),B)
        for a in [-1,1]:
            box((x,y-.037,z-.1+a*.184),(1.678,.056,.028),B)
            for i in range(9):box((x+(i-4)*.181,y+.042,z-.1+a*.184),(.014,.205,.016),B)
for x in (-4,7):
    for z in [22,58]:
        for k in range(4):
            box((x,1.21+.51*k,z),(3.634,.164,.246),B)
        for s in [-1,1]:
            box((x+s*1.37,.81,z),( .22,3.61,.24),iron)
            for y in range(3):box((x+s*1.37,.91+.57*y,z),(.236,.203,.268),O)
            box((x+s*1.37,2.682,z),(.236,.23,.256),red)
for x in [-5.28,1.25,5.14]:
    for z in [3,9,15,20]:
        for a in [-1,1]:
            tube((x,4.31,z+a*.54),(x,4.989,z+a*.54),.018,B)
# The surface endpoint uses its own prefab mesh in the same local coordinate space.
layer('Selector')
box((0,0,0),(.765,.916,.217),iron)
stamp((0,.282,-.114),.691,.269,45)
for i in [-1,1]:
    box((.158*i,-.084,-.138),(.224,.324,.077),W)
    box((.158*i,-.089,-.216),(.116,.186,.157),O if i>0 else D)
    box((i*.158,-.323,-.134),(.2,.029,.077),ice if i>0 else red)
    stamp((i*.158,-.087,-.301),.11,.116,48 if i>0 else 47)
origins={'Latch17':(3.377,1.735,9.55),'Rain':(-2.48,1.762,6.164),'Droplet':(-2.48,1.082,6.164),'RollingGate':(-7.5,1.5,21.17)}
# Append to the original hull order to keep existing scene references stable.
# Tuck the lintel collider behind the enamel sign. The shutter retracts inside.
hit((0,5.14,10.5),(18,.32,21))
hit((0,6.26,21),(18,4.72,.62))
hit((0,8.62,40),(18.4,.35,38.9))
hit((-10.31,3.44,49.75),(2.64,.24,14.5))
hit((-7.5,3.43,21.16),(3.042,1.03,.29))
for z in range(23,59,6):
    for x in (-8.75 if z>=35 else -8.53,3.57):
        hit((x,.293,z),(.947,.586,1.02))
objects=compile_parts(origins)
# Move the whole pieces, preserving the animated local-space pivots.
objects['Rain'].location=blender((-2.48,1.762,6.184))
objects['Droplet'].location=blender((-2.48,1.099,6.184))
objects['Portal00'].rotation_euler[2]=pi
objects['Portal00'].location=blender((0,0,.215))
objects['Surveyor'].location=blender((3.23,0,4.43))
objects['Surveyor'].rotation_euler[2]=-pi/2
objects['Selector'].hide_set(True)
export(objects,root/'Library/MetroReverse')
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Claims03.blend'),compress=True)
print('Components',len(objects),'colliders',len(hits),'triangles',sum(len(o.data.loop_triangles) for o in objects.values()))
