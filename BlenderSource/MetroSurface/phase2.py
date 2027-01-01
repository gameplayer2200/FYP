"""Second shift / platform details. Blender 5.3.1. Run with factory startup.
Dimensions in mm. +Y up, -Z front. Exports in metres with local pivots.
"""
from pathlib import Path
import struct, json, collections
from math import tau, radians, pi, cos, sin, sqrt
from mathutils import Matrix, Vector as V
import bpy

folder = Path(__file__).resolve().parent
output = folder.parents[1] / "Library/MetroPhase2"
output.mkdir(exist_ok=True, parents=True)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
I=Matrix.Identity(3)
def blender(p):return V((p[0],-p[2],p[1]))*.001
def unity(p):return p[0],p[2],-p[1]
def yaw(a):return Matrix.Rotation(radians(a),3,'Y')

def part(v,f,c):
    points,faces,colors=geometry[current]
    start=len(points)
    points.extend(blender(q) for q in v)
    faces.extend(tuple(k+start for k in row) for row in f)
    colors.extend([c]*len(f))

def box(p,s,c,M=I):
    w,h,d=s
    sweep([[V(p)+M@V((a*w*.5,b*h*.5,z*d*.5)) for a,b in
            [(-1,-1),(1,-1),(1,1),(-1,1)]] for z in (-1,1)],c)

def beam(p,q,w,h,c):
    axis=V(q)-V(p)
    box((V(p)+V(q))*.5,(w,h,axis.length),c,axis.to_track_quat('Z','Y').to_matrix())
def tube(p,q,r,c,n=14,r2=None):
    axis=V(q)-V(p)
    profile(p,axis.normalized(),[(0,r),(axis.length,r if r2 is None else r2)],c,n)

scene=bpy.data.scenes.new('Second Shift')
scene.unit_settings.system='METRIC'
geometry=collections.defaultdict(lambda:([],[],[]))
origins={}
def group(key,pivot=(0,0,0)):
    global current
    current=key
    origins[key]=blender(pivot)

# The coating, badge and cabling families match the original 217 meter.
teal=('305358',0); petrol=('3b7475',0); cream=('dbd4b7',0); dark=('212e36',0)
coal=('131c22',3); rubber=('263239',3); void=('090f16',3)
tin=('9aa9aa',2); rim=('c5c6b9',2); metal=('63717a',2); blue=('42555d',2)
copper=('b67445',7); brass=('ddb476',7); orange=('cc552c',0)
red=('a43729',0); maroon=('511f21',0); glass=('102c34',4)
ink=('233333',3); white=('e6dfc4',6); light=('75e4e5',1); cool=('2eacbe',1)
hot=('ff622f',5)
Top=Matrix.Rotation(-pi/2,3,'X')
def rot(a):return Matrix.Rotation(radians(a),3,'Z')
def sweep(rows,c,close=False):
    n=len(rows[0]); m=len(rows)
    points=[v for row in rows for v in row]
    f=[]
    for i in range(m if close else m-1):
        a=i*n; b=((i+1)%m)*n
        f.extend((a+j,a+(j+1)%n,b+(j+1)%n,b+j) for j in range(n))
    if not close:f.extend([tuple(reversed(range(n))),tuple(range(n*(m-1),n*m))])
    part(points,f,c)

def outline(w,h,r,k):
    r=min(r,.497*w,.497*h)
    return [(u*(w*.5-r)+r*cos(t), v*(h*.5-r)+r*sin(t)) for i,(u,v) in
            enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for j in range(k+1)
            for t in [(i+j/k)*pi/2]]

def hull(p, rows, c, M=I, k=2):
    sweep([[V(p)+M@V((x+dx,y+dy,z)) for x,y in outline(w,h,r,k)]
        for z,w,h,r,dx,dy in rows],c)

def panel(p,w,h,d,r,b,c,M=I,k=2):
    b=min(d*.47,w*.2,h*.2,b)
    rows=[(-d*.5,b),(-d*.5+b,0),(d*.5-b,0),(d*.5,b)] if b else [(-d*.5,0),(d*.5,0)]
    hull(p,[(z,w-2*v,h-2*v,max(.01,r-v*.58),0,0) for z,v in rows],c,M,k)

def profile(p,axis,levels,c,n=20,close=False):
    M=axis.to_track_quat('Z','Y').to_matrix()
    rays=[M@V((cos(t*tau/n),sin(t*tau/n),0)) for t in range(n)]
    sweep([[V(p)+axis*h+v*r for v in rays] for h,r in levels],c,close)

def ring(p,axis,r,w,h,c,n=24):
    profile(p,axis,[(-h*.5,r-w),(-h*.5,r),(h*.5,r),(h*.5,r-w)],c,n,True)

def hose(path,r,c,n=7):
    pts=list(map(V,path));rows=[]
    for j,p in enumerate(pts):
        a=(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        u=(u-a*u.dot(a)).normalized() if j else a.to_track_quat('Z','Y').to_matrix()@X
        v=a.cross(u)
        rows.append([p+r*(u*cos(j*tau/n)+v*sin(j*tau/n)) for j in range(n)])
    sweep(rows,c)

def stud(p,r=6,a=-Z):
    v=V(p)
    tube(v-a,v+a*(r*.12),r*1.2,coal,10)
    tube(v+a*(r*.09),v+a*(r*.53),r,tin,8)
    tube(v+a*(r*.51),v+a*(r*.58),r*.64,void,6)

# Stencilled lettering exported directly as triangles, with no font dependencies.
font=bpy.data.fonts.load('C:/Windows/Fonts/consolab.ttf')
def text(p,label,height,width,c=white,M=I):
    curve=bpy.data.curves.new('Etch','FONT')
    curve.body=label;curve.font=font;curve.resolution_u=2
    glyph=bpy.data.objects.new('Etch',curve)
    bpy.context.collection.objects.link(glyph)
    mesh=glyph.to_mesh()
    x,y=zip(*[(v.co.x,v.co.y) for v in mesh.vertices])
    s=height/(max(y)-min(y)); t=min(s,width/(max(x)-min(x)))
    verts=[V(p)+M@V(((a-(max(x)+min(x))*.5)*t,(b-(max(y)+min(y))*.5)*s,0))
           for a,b in zip(x,y)]
    part(verts,[tuple(reversed(f.vertices[:])) for f in mesh.polygons],c)
    glyph.to_mesh_clear()
    bpy.data.objects.remove(glyph,do_unlink=True)
    bpy.data.curves.remove(curve)

def scale(p,r,a0,a1,count,c):
    p=V(p)
    for j in range(count+1):
        A=rot(a0+j*(a1-a0)/count)
        v=A@X;major=j%5==0
        box(p+v*(r*(.86 if major else .92)),(r*(.28 if major else .16),r*(.052 if major else .034),.6),c,A)

# Broadcast post, paired horn and counterbalanced pan head. Lamps use finish 5
# so _InstrumentSearch can turn the whole readable strip from cyan to red.
green=('59e0db',5); ice=('a1efea',1); oxblood=('72322d',0)
black=('141a21',0); brassd=('af7b46',7)
def tilt(deg):return Matrix.Rotation(radians(deg),3,'X')
def face(z):return V((0,2375,z))
group('SignalPost')
profile((0,0,0),Y,[(0,210),(8,239),(23,239),(35,231),(44,208)],coal,40)
profile((0,0,0),Y,[(35,218),(48,227),(62,210),(64,178),(88,168),(93,148)],teal,40)
ring((0,65,0),Y,187,14,9,tin,40)
for i in range(8):
    m=yaw(45*i+22.5)
    stud(m@V((0,62,-194)),10,Y)
    p=m@V((0,30,-235))
    if not i%2:box(p,(74,11,4),orange,m)
# Laminated pedestal ridges / window with stamped channel code.
hull((0,0,0),[(89,273,264,68,0,0),(124,261,259,65,0,0),
    (592,194,205,45,0,0),(644,163,169,34,0,0)],teal,Top,3)
for y,w,c in [(110,276,blue),(132,270,tin),(151,266,orange),(592,207,blue),(612,193,tin)]:
    panel((0,y,0),w,w,15,53,3,c,Top,3)
panel((0,369,-116),164,349,26,30,5,coal,tilt(3.55),3)
panel((0,369,-126),152,336,19,23,4,petrol,tilt(3.55),3)
for j in range(6):
    panel((0,247+j*17,-144+j),113,11,4,4,1,coal)
    box((0,250+j*17,-146+j),(100,2.2,2),metal)
panel((0,448,-134),130,117,7,14,1,blue,tilt(3.55))
text((0,462,-139),'PA',56,105,white,tilt(3.55))
text((0,407,-143),'T03  /  00',13,107,brass,tilt(3.55))
for y in (222,519):
    for x in (-55,55):stud((x,y,-137+(y-369)*.062),4)
profile((0,0,0),Y,[(631,77),(674,72),(716,52),(1910,50),(2176,47),(2206,62)],metal,24)
for y in (698,1085,1257,1640,2056,2171):
    profile((0,y,0),Y,[(-23,51),(-17,62),(10,62),(17,56),(19,53)],coal,20)
    ring((0,y,0),Y,65,10,9,brass,24)
# External armoured umbilical and drain clamps.
for s in (-1,1):
    hose([(s*x,y,z) for x,y,z in [(85,539,62),(97,668,57),(78,752,51),(58,797,48),
        (58,1075,48),(67,1110,56),(80,1130,72),(74,1190,87)]],10,coal,10)
    for y in (754,822,1043):
        tube((s*(78 if y==754 else 58),y-8,48),(s*(78 if y==754 else 58),y+8,48),12,copper,12)
    hose([(s*x,y,z) for x,y,z in [(82,1420,62),(93,1605,76),(81,1829,99),(62,1886,84),(27,1950,105)]],9,coal,10)
    tube((s*92,1578,76),(s*92,1601,76),12,metal,12)
# Three-position shutter relay.
panel((0,1407,0),213,526,190,43,8,blue,I,3)
panel((0,1407,-76),245,534,83,45,9,teal,I,4)
panel((0,1407,-121),222,510,26,34,4,rim,I,3)
panel((0,1407,-136),207,491,14,28,2,dark,I,3)
for y in (1181,1633):
    for x in (-83,83):stud((x,y,-143),6)
for s in (-1,1):
    for i in range(7):box((s*122,1480+i*21,-76),(8,11,58),metal if i%2 else ink)
    for y in [1206,1430]:
        box((s*120,y,-89),(9,99,47),orange)
        box((s*126,y,-89),(5,79,35),blue)
for j,key in enumerate(('SignalLow','SignalMid','SignalHigh')):
    cy=1263+144*j
    panel((0,cy,-151),172,123,23,22,5,coal,I,3)
    panel((0,cy,-163),153,105,14,15,4,blue,I,3)
    panel((0,cy,-170),143,97,9,13,3,glass,I,3)
    panel((0,cy+57,-176),190,13,81,6,2,teal)
    box((0,cy+52,-214),(174,4,3),tin)
    group(key,(0,cy,-177))
    for k in range(5):
        panel((0,cy-31+k*15.5,-177),120,11,7,5,2,green,I,2)
    group('SignalPost')
panel((0,1167,-144),118,23,4,3,1,brass)
text((0,1167,-147),'SEQUENCE',11,98,coal)
# Cast horn, open flare and a dark ribbed throat.
panel((0,1881,0),180,254,138,47,12,teal,I,3)
for s in (-1,1):
    tube((s*77,1881,-14),(s*148,1881,-14),38,metal,20)
    tube((s*135,1881,-14),(s*161,1881,-14),31,orange,20)
    stud((s*161,1881,-14),9,s*X)
frame=tilt(-10)
def horn(x,y,z):return V((0,1881,6))+frame@V((x,y,z))
# sweep in negative Z; reverse rows for the inner liner.
hornrows=[(86,132,110,29),(5,160,124,35),(-92,174,135,36),
          (-160,217,166,42),(-202,285,198,46),(-244,364,239,54),
          (-259,377,252,52),(-273,370,249,50),(-273,341,218,40),
          (-257,337,216,39),(-208,245,170,32),(-150,169,121,27),(-105,134,95,21)]
def flare(rows,c):
    rows=[[horn(x,y,z) for x,y in outline(w,h,r,4)] for z,w,h,r in rows]
    n=len(rows[0]); pts=[p for row in rows for p in row]
    part(pts,[(i*n+k,(i+1)*n+k,(i+1)*n+(k+1)%n,i*n+(k+1)%n)
              for i in range(len(rows)-1) for k in range(n)],c)
flare(hornrows[:7],metal)
flare(hornrows[6:10],rim)
flare(hornrows[9:],blue)
panel(horn(0,0,-104),135,96,5,22,0,ink,frame,4)
profile(horn(0,0,-184),-(frame@Z),[(-68,29),(-42,38),(3,34),(32,22),(48,6)],metal,20)
ring(horn(0,0,-167),frame@Z,37,5,9,orange,20)
for s in (-1,1):
    beam(horn(s*27,0,-194),horn(s*144,0,-231),11,13,blue)
# Oil-damped pan bearing.
profile((0,0,0),Y,[(2069,54),(2092,88),(2164,94),(2181,103),(2194,103)],teal,28)
for y,r,h,c in [(2105,94,19,orange),(2154,104,15,metal),(2194,107,15,rim),(2214,101,26,coal)]:
    ring((0,y,0),Y,r,22,h,c,32)
group('SignalCamera',(0,2375,0))
profile((0,0,0),Y,[(2216,92),(2241,88),(2264,68),(2324,63)],metal,28)
panel((0,2269,7),251,76,178,26,7,teal,I,3)
for s in (-1,1):
    panel((s*134,2322,9),156,181,44,42,6,metal,yaw(90*s),3)
    tube((s*112,2375,0),(s*161,2375,0),60,blue,26)
    tube((s*157,2375,0),(s*172,2375,0),49,coal,26)
    ring((s*171,2375,0),X,47,11,7,copper,26)
    stud((s*172,2375,0),19,s*X)
hull((0,2375,0),[(-149,200,186,50,0,0),(-122,246,229,61,0,0),
     (113,254,232,56,0,0),(186,221,211,46,0,0),(205,202,197,39,0,0)],petrol,I,4)
for z,color in [(-126,coal),(-114,orange),(89,teal),(134,tin)]:
    panel((0,2375,z),258,239,14,58,3,color,I,3)
panel((0,2375,-153),222,207,26,51,5,coal,I,4)
# Retracting visor with projecting curved cheeks.
panel((0,2493,-52),293,28,395,14,5,rim,I,3)
panel((0,2509,-47),271,18,347,9,4,teal,I,3)
for s in (-1,1):
    panel((s*138,2467,-133),14,65,236,7,3,rim)
    box((s*146,2467,-184),(3,25,89),teal)
    for i in range(5):box((s*149,2467,-217+16*i),(3,17,8),orange if i==0 else cream)
profile(face(0),-Z,[(159,81),(173,95),(189,95),(195,77),(229,75),(245,70)],dark,32)
for z,r,h,c in [(174,97,8,metal),(190,93,10,tin),(203,82,12,coal),(220,83,6,orange),(233,80,13,teal),(245,76,9,rim)]:
    ring(face(-z),Z,r,16,h,c,32)
ring(face(-250),Z,66,6,7,green,36)
profile(face(0),-Z,[(244,61),(255,54),(263,39),(267,24),(269,10)],glass,32)
ring(face(-264),Z,32,5,4,cool,32)
tube(face(-265),face(-270),13,green,24)
for i in range(12):
    a=i*tau/12
    v=V((sin(a),cos(a),0))
    tube(face(-192)+v*85,face(-199)+v*85,3.7,tin,7)
for s in (-1,1):
    hose([(s*x,y,z) for x,y,z in [(76,2291,157),(91,2235,167),(60,2210,123),(35,2229,71)]],11,rubber)
    for i in range(5):box((s*122,2379+i*16,115),(6,8,43),ink)
panel((0,2375,206),165,138,8,32,2,dark)
for y in range(5):box((0,2331+21*y,212),(131,11,7),metal)
# Four linked vacuum-formed seats with independently stamped numbers. Seat top
# lies on y=.45m; rear shells deliberately lean away from the moving heads.
group('PassengerBench')
def stepped_stud(p,r,a=-Z):
    # A single stepped fastener with a recessed centre. Share the edges
    # instead of stacking the socket and its backing discs on top of one another.
    profile(p,a,[(-2,1.2*r),(1.5,1.2*r),(1.5,r),(4.3,r),(4.3,.62*r),(2.5,.56*r)],tin,10)
    finish=geometry[current][2]
    finish[-52:-32]=[coal]*20
    finish[-1]=void
panel((0,349,17),2509,82,166,26,5,blue)
box((0,359,-66),(2498,11,3),rim)
for x in (-935,0,935):
    panel((x,16,45),157,504,32,26,5,blue,Top)
    panel((x,32,45),125,388,24,32,5,tin,Top)
    hull((x,0,0),[(41,111,281,27,0,-45),(67,100,204,23,0,-32),
     (124,72,121,24,0,-18),(252,72,118,24,0,-12),(316,118,301,32,0,0)],teal,Top)
    panel((x,309,16),158,359,18,20,3,metal,Top)
    for z in [-174,264]:stepped_stud((x,32,z),10,Y)
    for s in [-1,1]:
        box((x+s*39,179,17),(6,118,68),blue)
        box((x+s*42,190,17),(4,47,33),orange)
for i,x in enumerate((-937.5,-312.5,312.5,937.5)):
    panel((x,411,0),611,424,69,48,9,tin,Top,3)
    panel((x,438,2),574,400,24,53,6,teal,Top,3)
    panel((x,421,-211),537,43,8,9,1,petrol)
    for s in (-1,1):
        stepped_stud((x+s*243,421,-215),7)
        # Seat stays bend away from the seated body.
        hose([(x+s*208,374,129),(x+s*208,391,201),(x+s*208,461,238),
              (x+s*208,697,286),(x+s*208,741,282)],18,metal,10)
    a=tilt(10)
    panel((x,645,224),601,417,62,69,14,tin,a,4)
    panel((x,637,199),575,382,42,57,10,teal,a,4)
    for j in range(6):
        y=524+j*24
        panel((x,y,175.7+(y-637)*.176),467,12,9,5,2,dark,a)
    for xx in (x-222,x+222):stepped_stud((xx,761,200),9)
    panel((x,744,197),259,88,12,24,2,dark,a)
    text((x,750,187),'0'+str(i+1),49,126,white,a)
    panel((x,420,-217),95,32,5,8,1,brass)
    text((x,420,-221),'0'+str(i+1),21,54,ink)
# Raised end handrails leave a uniform 625mm seat pitch.
for x in (-1243,1243):
    hose([(x,346,-65),(x,412,-139),(x,432,-188),(x,552,-177),
        (x,609,-119),(x,631,54),(x,613,159),(x,583,212),(x,369,218),(x,349,83)],18,tin,12)
    panel((x,633,-16),61,41,239,18,7,teal,tilt(5))
    for z in (-96,66):stepped_stud((x,655-.087*(z+16),z),6,Y)
# Corridor register. A circular direction drum turns through 360 degrees.
group('LoopSign')
panel((0,0,0),1570,460,138,55,11,teal,I,4)
panel((0,0,-43),1551,435,67,46,8,tin,I,4)
panel((0,0,-67),1518,399,34,36,6,dark,I,4)
box((0,175,-86),(1414,4,4),metal)
box((0,-175,-86),(1414,4,4),metal)
for s in (-1,1):
    for y in (-188,188):stud((s*732,y,-82),10)
    for i in range(6):panel((s*773,78-31*i,1),72,13,8,5,1,blue,yaw(90*s))
    for j in range(2):
        panel((s*670,31+j*49,66),97,36,18,16,5,metal)
        ring((s*670,31+j*49,78),Z,15,6,8,coal,12)
    panel((s*554,222,12),192,17,88,8,2,blue)
for j in range(8):box((319+j*10,0,-86),(3,303,3),teal)
# Redundant CJK, English and pictograms: the way out can be deciphered in low light.
panel((-568,0,-89),259,306,15,24,3,orange)
text((-568,24,-99),'00',141,201,white)
text((-568,-103,-99),'M E T R O',24,201,white)
latin=font
font=bpy.data.fonts.load('C:/Windows/Fonts/msyhbd.ttc')
text((-58,43,-88),'换  乘  厅',162,620,white)
font=latin
text((-57,-103,-88),'T R A N S F E R',38,587,light)
c=V((552,0,-92))
tube(c+Z*8,c,166,teal,48)
tube(c,c-Z*3,151,ink,48)
ring(c-Z*4,Z,159,7,8,metal,48)
ring(c-Z*5,Z,148,2,5,cool,48)
for i in range(12):
    a=rot(i*30)
    box(c+a@(X*137)-Z*5,(10,5 if i%3==0 else 2,4),hot if i%3==0 else tin,a)
group('LoopArrow',(552,0,-102))
panel((528,0,-102),160,44,7,7,2,light)
for s in (-1,1):
    panel((604,s*46,-102),148,43,9,6,2,light,rot(-45*s))
# Travelling assay arch. The two aft runners extend 90mm to clamp onto
# the existing workbench. No moving volume intersects the parked probe.
group('ServiceTray')
for x in [-191,191]:
    panel((x,16,71),63,495,32,24,3,metal,Top)
    panel((x,19,302),72,37,26,10,2,blue,Top)
    stud((x,32,300),9,Y)
panel((0,28,0),603,455,36,46,6,coal,Top,3)
panel((0,47,0),597,451,27,43,5,tin,Top,3)
panel((0,58,0),584,439,23,37,4,teal,Top,3)
panel((0,68,0),458,397,15,28,3,blue,Top)
panel((0,32,-223),330,45,22,11,2,teal)
panel((0,32,-236),289,30,7,6,1,dark)
text((-32,32,-241),'ASSAY   /   03',15,171,light)
for j in range(4):box((69+13*j,32,-241),(8,15,3),cream if j%2 else orange)
for s in (-1,1):
    x=s*256
    panel((x,73,0),56,408,23,13,3,dark,Top)
    panel((x,85,0),36,369,9,6,2,ink,Top)
    for d in (-8,8):tube((x+d,89,-181),(x+d,89,181),5,rim,12)
    for z in (-187,187):
        panel((x,91,z),48,39,21,9,2,petrol,Top)
        stud((x,103,z),8,Y)
    for j in range(31):
        box((s*217,76,-174+11.6*j),(12 if j%5==0 else 6,2,2),cream if j%5 else orange)
    for z in (-207,207):
        panel((s*190,70,z),58,18,9,5,1,metal,Top)
        box((s*190,75,z),(51,6,4),teal)
    stud((s*266,49,-219),8)
tube((0,72,0),(0,80,0),167,dark,48)
for r,c in [(171,tin),(147,metal),(89,blue),(51,copper)]:
    ring((0,79,0),Y,r,4,6,c,56)
for i in range(36):
    a=yaw(i*10)
    box(a@V((0,81,159)),(11 if i%9==0 else 3,2,8),light if i%9==0 else tin,a)
for i in range(4):
    a=yaw(90*i+45)
    panel(a@V((0,78,193)),88,63,12,16,2,coal,a@Top)
    panel(a@V((0,84,190)),75,50,9,11,1,petrol,a@Top)
    for s in [-1,1]:stud(a@V((s*22,89,190)),5,Y)
    panel(a@V((0,93,175)),43,17,22,4,2,orange,a)
for s in [-1,1]:
    box((s*102,81,0),(77,2,2),tin)
    box((0,81,s*102),(2,2,77),tin)
group('ServiceScan',(0,88,0))
for s in (-1,1):
    x=s*256
    panel((x,103,0),63,88,31,12,3,metal,Top)
    panel((x,119,0),57,83,21,9,2,teal,Top)
    panel((x,225,0),42,220,53,15,4,blue)
    panel((x,232,-28),26,175,6,8,2,teal)
    box((x,246,-32),(4,130,2),cool)
    hose([(x+s*12,128,0),(x+s*33,151,0),(x+s*33,283,0),
          (x+s*22,328,0),(x,341,0)],5,copper,8)
    tube((x-29,334,0),(x+29,334,0),36,metal,20)
    tube((x+s*29,334,0),(x+s*36,334,0),29,dark,20)
    stud((x+s*36,334,0),13,s*X)
panel((0,348,0),528,60,66,22,4,teal)
panel((0,366,0),441,38,75,15,4,metal)
panel((0,366,-37),404,22,10,7,1,coal)
for j in range(24):box((-180+15.7*j,366,-43),(10,11,3),cool if j<19 else orange)
panel((0,323,0),408,26,61,11,2,coal)
panel((0,309,0),388,9,32,4,1,light)
for x in (-203,203):stud((x,349,-33),6)
panel((0,347,0),119,69,85,25,6,blue)
tube((0,347,-38),(0,347,-52),27,coal,22)
ring((0,347,-52),Z,28,6,8,brass)
tube((0,347,-54),(0,347,-58),19,glass,22)
tube((0,347,-58),(0,347,-60),9,ice,16)
# The missing passenger. Tailored rather than mechanical: the long coat,
# sleeve creases and tucked trousers are lofted around a seated skeleton.
cloth=('303943',3);fade=('465057',3);wool=('252f3c',3);pants=('1e2933',3)
piping=('62655e',3); collar=('ada692',3);tie=('743533',3)
boot=('241f20',3);shoe=('392d29',0);sole=('13191d',3)
glove=('948777',3);shell=('b0a58e',3);shadow=('0b0f16',3)
group('Passenger')
# Soft loft. Horizontal cuts perpendicular to a principal axis allow
# asymmetric lapels, shoulder drop and creasing without voxel joints.
def clothform(rows,c,orient=Y,n=16,creases=0):
    M=orient.to_track_quat('Z','Y').to_matrix() if orient!=Y else Top
    def point(cut,j):
        x,y,z,a,b=cut[:5]
        angle=(cut[5] if len(cut)>5 else 0)
        t=tau*j/n
        k=1+creases*(cos(7*t+y*.022)+.75*cos(3*t+z*.033)+.5*sin(5*t+.08*z))
        return V((x,y,z))+M@rot(angle)@V((a*cos(t)*k,b*sin(t)*k,0))
    sweep([[point(row,j) for j in range(n)] for row in rows],c)
def piece(vertices,c,back=5):
    # Triangulated garment layers are given a thin, visibly folded edge.
    p=list(map(V,vertices));sweep([p,[v+back*Z for v in p]],c)
# Hip folds and side vents rest on the bench. Shoe sole rests 450mm below seat.
clothform([(0,0,-18,146,126),(0,25,-32,171,143),(0,91,-52,178,173),
           (0,149,-42,163,148),(0,193,-17,156,130)],wool,Y,20,.017)
for s in (-1,1):
    x=99*s
    B=(s*14 if s>0 else 0)
    # Full upper thigh to kneecap. Extra folds gather just behind the knee.
    clothform([(79*s,91,-3,79,75),(88*s,88,-137,82,80),(94*s,85,-204,73,69),
        (99*s,77,-277,65,64),(103*s,75,-311,64,61),(106*s,71,-329,61,60),
        (108*s,66,-344,64,62),(108*s,64,-385,64,64),(108*s,62,-418,54,54),
        (108*s,58,-438,36,37),(108*s,53,-447,16,23)],pants,-Z,16,.023)
    # Lower legs taper toward the ankle, set one loafer slightly farther forward.
    c=lambda q: q-B
    clothform([(115*s,-371,c(-372),59,61),(116*s,-355,c(-372),60,62),
        (115*s,-344,c(-371),53,56),(116*s,-330,c(-370),57,56),
        (115*s,-318,c(-369),52,51),(115*s,-280,c(-368),50,46),
        (112*s,-203,c(-364),55,54),(112*s,-149,c(-364),60,62),
        (108*s,-81,c(-360),59,60),(108*s,-41,c(-363),57,58),
        (108*s,-27,c(-367),62,61),(108*s,-5,-370,55,57),
        (108*s,19,-378,62,59),(108*s,53,-378,56,58)],pants,Y,16,.027)
    hose([(s*164,-355,c(-369)),(s*162,-276,c(-364)),(s*168,-140,c(-364)),
          (s*166,-77,c(-364)),(s*162,-45,c(-361))],2,wool,5)
    # Polished leather with a distinct sole, toe-cap seam and instep.
    center=V((115*s,-450,c(-419)))
    spin=yaw(-s*7)
    def shoeform(rows,c):
        rings=[]
        for y,z,w,l in rows:
            vals=[]
            for j in range(20):
                t=tau*j/20
                vals.append(center+spin@V((w*cos(t)*(1+.052*sin(t)),y,z-l*sin(t))))
            rings.append(vals)
        sweep(rings,c)
    shoeform([(0,0,52,129),(8,-2,56,132),(16,-2,56,132),(19.5,-2,53,128)],sole)
    shoeform([(18,-1,55,129),(24.5,-1,53,127)],boot)
    shoeform([(22,-1,52,128),(38,-1,53,125),(47,1,51,113),(56,19,50,95),
        (69,38,49,74),(88,48,45,59),(124,48,41,47)],shoe)
    for j in range(3):
        seamz=-34+j*11
        hose([center+spin@V((k*13,64+5*j-2*abs(k),seamz)) for k in range(-2,3)],2,boot,5)
    hose([center+spin@V((k*14,54-2*k*k,-67+.7*k*k)) for k in range(-3,4)],1.8,boot,5)
    # Draped long front tails, cut away between the knees.
    clothform([(s*99,-95,-203,71,15),(s*110,-72,-203,70,19),
        (s*117,32,-194,66,29),(s*114,101,-204,70,53),
        (s*104,140,-196,73,108),(s*93,153,-167,68,102),
        (s*85,172,-119,73,101),(s*78,202,-59,70,81)],cloth,Y,16,.028)
    # Outer hanging flaps. Space between cloth and metal maintains the seated impression.
    clothform([(s*191,-128,-208,18,43),(s*187,-103,-203,24,58),
        (s*182,-36,-192,24,63),(s*173,13,-159,28,76),
        (s*162,82,-113,44,139),(s*146,124,-85,54,157),
        (s*136,173,-57,43,129),(s*124,240,-29,40,98)],wool,Y,14,.034)
# Hunched spine, low asymmetric shoulders and a raised collar.
clothform([(0,115,-40,175,136),(0,152,-22,177,137),(0,177,-26,165,132),
    (0,201,-31,158,121),(0,229,-36,154,121),(0,250,-42,158,126),
    (0,267,-45,150,115),(0,322,-53,149,116),(0,375,-63,157,119),
    (0,446,-72,172,126),(0,504,-81,182,122),(0,535,-85,186,114),
    (0,550,-87,176,100),(0,572,-92,127,79),(0,590,-94,91,62)],cloth,Y,24,.013)
clothform([(0,536,-94,91,67),(0,568,-112,100,73),(0,597,-121,98,75),
    (0,645,-117,75,61)],wool,Y,24)
clothform([(0,551,-121,71,59),(0,612,-128,65,55),(0,695,-116,49,43)],shadow,Y,20)
# Shirt and tie slide underneath the notched lapels.
piece([(-83,565,-183),(0,548,-209),(75,565,-181),(1,400,-213)],collar)
piece([(-19,542,-214),(21,542,-214),(14,507,-216),(28,421,-216),(6,389,-212),(-19,422,-216),(-11,507,-215)],tie)
for s in (-1,1):
    piece([(0,552,-218),(77*s,581,-166),(61*s,505,-213),(24*s,522,-217)],cream,4)
    piece([(96*s,587,-113),(167*s,530,-107),(143*s,490,-158),
           (116*s,493,-191),(128*s,449,-184),(-12*s,301,-177),
           (58*s,522,-210)],fade,6)
    piece([(83*s,599,-109),(136*s,561,-113),(117*s,534,-170),
           (55*s,490,-220),(40*s,531,-212)],wool,5)
    hose([(119*s,489,-192),(127*s,450,-187),(74*s,391,-190),
          (19*s,329,-186)],2.1,piping,6)
    # Shoulder epaulets, a small enamel line badge, belt and brass buttons.
    panel((s*151,558,-61),91,42,9,10,2,wool,rot(-s*16)@Top)
    stepped_stud((s*124,571,-62),7,Y)
    for j in range(3):
        cy=368-j*67
        pos=V((s*52,cy,-178+j*6))
        # Spun rim and inset centre form one continuous surface.
        profile(pos,-Z,[(-5,8),(4,8),(5.5,7.6),(5.5,6),(3.5,5.6)],brass,12)
        geometry[current][2][-1]=brassd
    panel((s*107,285,-138),68,14,12,4,1,wool,yaw(-s*19)@rot(7*s))
badge=V((-118,440,-179))
badge_axis=yaw(23)@rot(-5)
panel(badge,59,24,8,6,2,brass,badge_axis)
panel(badge-badge_axis@Z*4,49,16,5,5,1,ink,badge_axis)
text(badge-badge_axis@Z*8.4,'00',11,25,white,badge_axis)
# Sleeves are lofted from elbow to the rounded shoulder, then down to the hands.
for s in (-1,1):
    clothform([(202*s,235,-55,32,35),(204*s,259,-59,53,58),
        (205*s,293,-57,55,58),(199*s,310,-61,48,57),
        (202*s,332,-60,54,64),(201*s,341,-62,49,59),
        (199*s,388,-60,57,66),(191*s,458,-66,62,71),
        (187*s,493,-78,64,76),(180*s,523,-83,64,69),
        (172*s,548,-86,49,54),(172*s,556,-87,25,32)],cloth,Y,16,.025)
    clothform([(203*s,291,-60,50,58),(206*s,282,-104,56,56),
        (202*s,267,-126,51,49),(198*s,261,-149,53,53),(194*s,253,-161,47,47),
        (176*s,224,-208,45,46),(166*s,208,-241,44,42),
        (159*s,200,-255,45,44),(153*s,198,-273,43,39)],cloth,-Z,14,.028)
    clothform([(159*s,205,-253,45,43),(155*s,202,-258,46,42),(151*s,197,-268,45,40)],fade,-Z,14)
    clothform([(153*s,198,-269,33,29),(142*s,191,-288,34,23)],collar,-Z,12)
    # Gloved palms and individual fingers rest on top of each knee.
    clothform([(145*s,187,-272,29,17),(132*s,175,-302,41,24),
        (119*s,163,-338,43,21),(115*s,157,-354,38,16)],glove,-Z,16)
    for j in range(4):
        u=91+17*j
        length=[55,65,61,52][j]
        hose([(s*u,158,-336),(s*(u-4),151,-363),
            (s*(u-9),141,-346-length*.67),(s*(u-11),125,-346-length)],8.2-j*.32,
            glove,7)
    hose([(124*s,173,-298),(95*s,164,-309),(78*s,152,-328),(71*s,142,-352)],10,shell,8)

# The face is a seamless concave dark mask. An ivory framing edge and the three
# pinholes of the ticket punch catch just enough light under the hat brim.
group('PassengerHead',(0,617,-126))
clothform([(0,625,-148,34,42),(0,644,-151,52,62),(0,693,-150,76,84),
     (0,738,-146,87,98),(0,780,-139,90,99),(0,813,-134,75,79),
     (0,837,-131,51,61),(0,849,-132,10,20)],shadow,Y,26)
for s in (-1,1):
    clothform([(s*81,686,-136,8,12),(s*84,698,-133,11,18),
        (s*87,725,-136,12,21),(s*84,738,-135,7,14)],wool,Y,10)
    profile((s*93,716,-133),X*s,[(0,10),(4,11),(8,11),(8,7),(5.5,6.5)],brass,14)
    geometry[current][2][-1]=brassd
# An oval rim and a deep inward taper rather than natural eyes.
faceRows=[(0,630,-179,21,26),(0,641,-188,37,31),(0,666,-192,59,37),
          (0,705,-187,76,49),(0,740,-182,81,54),(0,764,-177,79,60),(0,783,-171,70,52)]
clothform(faceRows,shadow,Y,24)
hose([(s*x,y,z) for s in [-1,1] for x,y,z in
    ([(62,768,-223),(70,746,-216),(71,713,-210),(55,666,-207),(31,639,-205),(0,630,-205)]
     if s<0 else [(31,639,-205),(55,666,-207),(71,713,-210),(70,746,-216),(62,768,-223)])],
    2.4,piping,7)
for i in range(3):
    tube((0,700+i*14,-229),(0,700+i*14,-250),2.2,brassd,8)
# Station cap with a dented crown, piping, leather band and short visor.
clothform([(0,767,-135,91,105),(0,781,-136,96,109),
    (0,805,-137,113,127),(0,824,-148,113,137),
    (0,841,-151,102,129),(0,853,-148,70,97),(0,843,-145,44,68)],wool,Y,26,.012)
clothform([(0,769,-136,94,111),(0,772,-137,97,112),(0,795,-137,101,116)],boot,Y,26)
clothform([(0,790,-137,100,115),(0,795,-137,102,117)],brassd,Y,26)
# Additional front peak.
clothform([(0,756,-230,67,55),(0,761,-221,95,84),(0,768,-210,98,86),
           (0,778,-195,91,61)],boot,Y,30)
hose([(96*cos(k*pi/18),765,-210-87*sin(k*pi/18)) for k in range(19)],2.7,blue)
tube((0,795,-248),(0,795,-266),17,brass,20)
tube((0,795,-264),(0,795,-268.5),14,ink,20)
text((0,795,-270.5),'00',11,20,brass)
# Convert the object-local loops to the station v2 mesh format. Each record
# carries the finish in its colour alpha byte and reserves two atlas bytes.
output.mkdir(parents=True,exist_ok=True)
# One free-standing enamel windbreak behind the platform seats.
# The route diagram lines up with PA-00. Enclosed support rail faces the track.
group('PassengerScreen')
panel((875,1350,12),4740,2700,124,26,8,dark)
for i in range(5):
    x=-985+i*930
    panel((x,1290,-56),922,2438,42,18,4,teal if i!=3 else blue)
    box((x,1540,-80),(919,108,5),petrol)
    box((x,1464,-80),(919,14,5),tin)
    panel((x,532,-83),786,765,30,40,4,dark)
    for j in range(6):
        box((x,318+59*j,-101),(701,29,8),rubber)
    for a in (-1,1):
        stud((x+a*407,2395,-77),10)
        stud((x+a*407,1233,-77),10)
for x in (-1456,1354,3207):
    panel((x,1338,-62),80,2660,117,9,6,blue)
    box((x,1972,-121),(32,581,5),dark)
    for i in range(7):
        box((x,1740+i*65,-125),(21,29,4),copper if i==0 else tin)
    panel((x,139,-46),145,225,141,18,6,metal)
panel((875,2551,-133),4703,201,122,21,8,blue)
panel((875,2548,-193),4475,123,23,22,5,void)
for x in (-583,875,2333):
    panel((x,2548,-208),1398,40,12,9,2,cream)
    box((x,2548,-216),(1372,24,6),light)
panel((-54,2000,-103),2530,687,66,67,6,blue)
panel((-54,2000,-137),2488,647,23,48,4,coal)
box((-939,2000,-152),(13,523,9),orange)
text((-1120,2016,-160),'00',174,252,cream)
text((-1120,1826,-160),'MTR',54,162,cream)
text((-326,2200,-160),'SOUTHBOUND',95,1010,cream)
text((892,2200,-160),'02:17',96,398,light)
box((112,1957,-160),(1840,15,6),petrol)
for j,(x,lab) in enumerate(zip([-778,-413,-44,320,683,1012],['A1','A2','00','B1','B2','03'])):
    tube((x,1957,-161),(x,1957,-174),43,light if j==2 else rim,24)
    tube((x,1957,-174),(x,1957,-176),25,coal,24)
    text((x,1818,-163),lab,54,132,light if j==2 else cream)
panel((2263,1830,-104),1493,1140,53,30,6,blue)
panel((2263,1830,-134),1449,1096,16,18,4,dark)
for i in range(9):
    y=1370+i*102
    box((2263,y,-148),(1365,56,7),rubber)
    box((2263,y+29,-154),(1365,6,9),teal)

materials={};objects={};manifest=[]
def material(c):
    if c in materials:return materials[c]
    color,tag=c
    m=bpy.data.materials.new(color+'_'+str(tag));m.use_nodes=True
    rgb=tuple((k/255)**2.2 for k in bytes.fromhex(color))+(1,)
    m.diffuse_color=rgb
    n=m.node_tree.nodes.get("Principled BSDF")
    n.inputs['Base Color'].default_value=rgb
    n.inputs['Metallic'].default_value=[.26,.15,.86,.02,.36,.12,.08,.84][tag]
    n.inputs['Roughness'].default_value=[.34,.24,.29,.69,.13,.18,.53,.253][tag]
    if tag in (1,5):
        n.inputs['Emission Color'].default_value=rgb
        n.inputs['Emission Strength'].default_value=2.6
    if c in (cloth,fade):n.inputs['Sheen Weight'].default_value=.28
    materials[c]=m
    return m

def link(name,data=None):
    o=bpy.data.objects.new(name,data)
    scene.collection.objects.link(o)
    return o

for key,(verts,faces,colors) in geometry.items():
    mesh=bpy.data.meshes.new(key)
    mesh.from_pydata([p-origins[key] for p in verts],[],faces)
    index={}
    for c in dict.fromkeys(colors):
        index[c]=len(index)
        mesh.materials.append(material(c))
    for f,c in zip(mesh.polygons,colors):f.material_index=index[c]
    if mesh.validate():raise ValueError('Invalid geometry '+key)
    mesh.update()
    mesh.calc_loop_triangles()
    o=link(key,mesh);objects[key]=o
    o.location=origins[key]
    x,y,z=unity(o.location)
    manifest.append(dict(key=key,x=x,y=y,z=z))
    with (output/(key+'.bin')).open('wb') as b:
        b.write(struct.pack('<i',len(mesh.loop_triangles)*3))
        for tri in mesh.loop_triangles:
            rgb,tag=colors[tri.polygon_index]
            for j in tri.vertices:
                b.write(struct.pack('<6f3sBBB',*unity(mesh.vertices[j].co),
                    *unity(tri.normal),bytes.fromhex(rgb),tag,0,0))
    print(key,len(mesh.loop_triangles),[round(abs(v),4) for v in unity(o.dimensions)])

# Preview rig only. Mirror part coordinates at the stage roots so these camera
# shots read in the same direction as the Unity actor.
def stage(key,names,p,a):
    stand=link(key)
    stand.location=p;stand.rotation_euler.z=a;stand.scale.x=-1
    stand.empty_display_type='CIRCLE';stand.empty_display_size=.18
    for name in names:objects[name].parent=stand
    return stand

stage('PA-00',['SignalPost','SignalCamera','SignalLow','SignalMid','SignalHigh'],(-1.717,.225,0),pi-.32)
stage('Interchange',['LoopSign','LoopArrow'],(.015,.28,1.98),pi+.09)
stage('Assay',['ServiceTray','ServiceScan'],(1.748,-.025,.632),pi+.34)
stage('Platform seats',['PassengerBench'],(.036,0,0),pi+.09)
screen=stage('Windscreen',['PassengerScreen'],(.036,.42,0),pi+.09)
objects['PassengerScreen'].hide_render=True
objects['PassengerScreen'].hide_viewport=True
seat=stage('Late arrival',['Passenger','PassengerHead'],(-.275,-.028,.45),pi+.09)
# Linked instances only on the demonstration stage. Place 03 stays empty.
for x,seatno,pitch,turn in [(-.9375,'01',-32,2),(.9375,'04',-4,-19)]:
    stand=stage('Arrival '+seatno,[],(.036+x*cos(.09),x*sin(.09),.45),pi+.09)
    for key in ('Passenger','PassengerHead'):
        clone=link(key+' '+seatno,objects[key].data)
        clone.parent=stand
        clone.location=origins[key]
        if key=='PassengerHead':
            clone.rotation_euler=(radians(pitch),0,radians(turn))

# Demonstrate local pivots on the Blender timeline.
scene.frame_start=1;scene.frame_end=121;scene.render.fps=30
for t,raise_,turn,camTurn,arrow,stroke in [(1,-26,0,0,0,-.12),
        (26,-26,0,29,0,.10),(58,0,-24,10,90,-.14),
        (76,1,20,-24,180,.15),(98,-12,-8,-11,270,.02),(121,-26,0,0,360,-.12)]:
    h=objects['PassengerHead']
    h.rotation_euler=(radians(raise_),0,radians(turn))
    h.keyframe_insert(data_path='rotation_euler',frame=t)
    h=objects['SignalCamera']
    h.rotation_euler.z=radians(camTurn)
    h.keyframe_insert(data_path='rotation_euler',frame=t)
    h=objects['LoopArrow']
    h.rotation_euler.y=radians(-arrow)
    h.keyframe_insert(data_path='rotation_euler',frame=t)
    h=objects['ServiceScan']
    h.location.y=-stroke
    h.keyframe_insert(data_path='location',frame=t)
scene.frame_set(1)

def plinth(x,y,h,r):
    for height,depth,scale,c in [(0,h-.014,.977,rubber),(h-.034,.011,1,blue),(h-.014,.014,1,teal)]:
        points=[(r*scale*cos(i*tau/64),r*scale*sin(i*tau/64),z) for z in (height,height+depth) for i in range(64)]
        faces=[(i,(i+1)%64,(i+1)%64+64,i+64) for i in range(64)]
        faces.append(tuple(range(64,128)))
        mesh=bpy.data.meshes.new('Stand')
        mesh.from_pydata(points,[],faces)
        mesh.materials.append(material(c))
        link('Stand',mesh).location=(x,y,0)
plinth(1.748,-.025,.632,.39)
def aim(o,target):o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,p,energy,size,color):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy
    data.color=color;data.size=size
    o=link(name,data);o.location=p;aim(o,(0,0,1.2))
area('Softbox',(-2,-3,3.4),490,2,(1,.82,.65))
area('Edge',(1.8,-1.4,1.9),236,1.3,(.61,.84,1))
area('Top',(.4,1,2.67),275,1.6,(.55,.84,1))
area('Fill',(.08,-1.5,.46),45,1.7,(1,.67,.49))
scene.world=bpy.data.worlds.new('Blueblack')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.041,.06,.084,1)
o=link('Platform',bpy.data.meshes.new('Platform'))
o.data.from_pydata([(-20,-20,-.002),(20,-20,-.002),(20,20,-.002),(-20,20,-.002)],[],[(0,1,2,3)])
o.data.materials.append(material(rubber))
cam=link('Inspection',bpy.data.cameras.new('Inspection'))
cam.location=(.11,-7.3,2.89);cam.data.type='ORTHO';cam.data.ortho_scale=4.83
aim(cam,(0,0,1.305));scene.camera=cam
scene.render.engine='CYCLES'
scene.cycles.samples=10;scene.cycles.use_denoising=True
scene.render.resolution_x=1728;scene.render.resolution_y=1134
scene.render.resolution_percentage=100
scene.render.filepath=str(output/'Phase2.png')
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
# Keep all unrelated open files and window selections untouched.
bpy.data.libraries.write(str(folder/'Phase2.blend'),{scene},compress=True)
(output/'manifest.json').write_text(json.dumps(dict(parts=manifest,boxes=[])),encoding='utf-8')
print('OK',scene.name)

