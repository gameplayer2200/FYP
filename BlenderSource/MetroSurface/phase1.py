"""00 / platform instruments. Run Blender --background --factory-startup --python phase1.py.
Drafting dimensions in mm, exports in metres. +Y up, -Z front. All child pivots
in actor space. RainShield is relative to the first-person eye looking along +Z.
"""
from pathlib import Path
import struct, json, collections
from math import tau, radians, pi, cos, sin, sqrt
from mathutils import Matrix, Vector as V
import bpy

folder = Path(__file__).resolve().parent
output = folder.parents[1] / "Library/MetroPhase1"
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

scene=bpy.data.scenes.new('North platform')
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

# Gate 00. A flared cast foot and narrowing upright separate the instrument
# from the entrance. The paper path remains open through the ram's full stroke.
group('PunchGate')
panel((0,14,0),505,448,28,74,5,coal,Top,4)
panel((0,36,0),520,457,39,76,7,metal,Top,4)
panel((0,54,0),488,426,15,70,4,dark,Top,4)
hull((0,0,0),[(58,438,378,64,0,0),(85,424,358,63,0,0),(170,350,289,58,0,-8),
              (768,304,258,55,0,-25),(889,376,316,56,0,-37),(910,411,350,56,0,-32)],teal,Top,4)
for x in (-204,204):
    for z in (-166,166):stud((x,55,z),13,Y)
for y,w,h,z,c in [(118,405,333,2,blue),(132,397,326,4,tin),(776,322,280,26,dark),(791,335,285,26,rim),(804,341,290,26,orange)]:
    panel((0,y,z),w,h,16,64,3,c,Top,3)
slope=Matrix.Rotation(.05,3,'X')
panel((0,459,-139),252,574,41,44,7,coal,slope,3)
panel((0,459,-157),239,553,23,39,5,petrol,slope,3)
panel((0,509,-169),204,256,11,30,4,teal,slope,3)
text((0,520,-178),'00',112,157,white,slope)
text((0,425,-181),'TRANSFER',18,176,white,slope)
for j in range(6):
    panel((0,251+j*19,-182+j),152,12,5,5,1,ink,slope,2)
    box((0,254+j*19,-185+j),(145,3,3),metal)
for x in (-91,91):
    for y in (231,681):stud((x,y,-169+.05*(y-459)),7)
for j in range(3):panel((0,667+j*16,-160+j),139,9,5,3,1,cream if j else orange,slope)
for s in (-1,1):
    relay=[(s*x,y,z) for x,y,z in [(118,145,116),(155,192,116),(165,240,109),(163,639,101),(161,698,88),(137,762,77)]]
    hose(relay,12,metal,10)
    for y in [254,436,639]:tube((s*164,y,105),(s*164,y+26,105),16,coal,10)
    side=yaw(90*s)
    for j in range(3):
        box((s*(156+j*2),593-39*j,-8),(122,14,12),cream if j else orange,side)
panel((0,926,10),458,412,69,79,12,coal,Top,4)
panel((0,953,10),465,418,28,79,7,tin,Top,4)
panel((0,978,10),470,431,43,80,9,teal,Top,4)
panel((0,1159,81),450,375,315,64,21,teal,I,4)
panel((0,1174,164),461,361,106,57,11,blue,I,4)
for s in (-1,1):
    for j in range(8):panel((s*231,1074+23*j,162),71,12,5,5,1,void,yaw(90*s))
    panel((s*222,1153,13),135,290,26,32,6,petrol,yaw(90*s),3)
    tube((s*233,1193,9),(s*245,1193,9),47,coal,32)
    tube((s*245,1193,9),(s*250,1193,9),38,copper,24)
    stud((s*250,1193,9),20,s*X)
    hose([(s*250,1192,9),(s*249,1171,-77),(s*237,1113,-118),(s*205,1013,-117)],10,tin,10)
# Illuminated three-position register above the slot.
panel((0,1274,-86),476,218,180,64,17,petrol,I,4)
panel((0,1276,-170),455,193,43,51,9,tin,I,4)
panel((0,1276,-193),434,176,24,47,6,dark,I,4)
panel((0,1289,-205),382,100,13,28,3,void,I,3)
for i,x in enumerate([-121,0,121]):
    panel((x,1289,-212),111,83,8,15,2,glass)
    for n in range(7):box((x-39+n*13,1266,-217),(8,7,3),cool if n<6 else hot)
    text((x,1300,-217),('I','II','III')[i],34,85,light)
text((0,1214,-206),'00  /  PUNCH',18,210)
for s in (-1,1):
    stud((s*196,1307,-205))
    for j in range(3):box((s*(132+j*15),1214,-207),(7,19,3),orange,rot(24))
    panel((s*152,1389,-64),91,96,23,26,5,coal,Top)
    panel((s*152,1403,-64),71,67,17,21,3,light,Top)
# Die, brass runners and spring-loaded guide posts.
panel((0,1000,-150),358,214,24,33,5,metal,Top,3)
panel((0,1015,-151),300,208,13,23,3,dark,Top,3)
panel((0,1023,-157),245,184,5,16,1,void,Top)
for s in (-1,1):
    panel((s*132,1031,-157),26,194,22,7,3,copper,Top)
    box((s*132,1042,-167),(8,131,3),light,Top)
    tube((s*177,991,-147),(s*177,1201,-147),14,rim)
    for y in [997,1172]:
        profile((s*177,y,-147),Y,[(0,28),(8,28),(16,23),(27,21)],blue,16)
    for j in range(6):ring((s*177,1031+j*7,-147),Y,18,5,3,copper,14)
    for j in range(2):beam((s*34,1027,-213+j*22),(0,1027,-192+j*22),4,6,light)
    panel((s*91,977,-208),107,23,8,5,1,ink)
    for j in range(5):box((s*91-36+j*18,977,-213),(9,17,2),orange,rot(-27))
for x in [-70,0,70]:tube((x,1129,-139),(x,1195,-139),22,metal)
group('PunchHead',(0,1126,-148))
panel((0,1126,-148),400,60,138,27,7,coal)
panel((0,1129,-162),396,44,157,22,7,orange)
panel((0,1126,-238),220,29,11,6,2,copper)
text((0,1126,-244),'INSERT',16,150,ink)
for s in [-1,1]:
    stud((s*148,1127,-241),9)
    tube((s*177,1100,-147),(s*177,1157,-147),21,metal,16)
for x in [-70,0,70]:
    profile((x,1081,-145),Y,[(0,10),(6,14),(16,14),(18,22),(25,22)],brass,16)

# North platform dictation recorder. A pair of eccentrically indexed tape
# carriers sits over the capstan assembly, to the left of a louvred speaker.
group('TapeDeck')
for x in [-148,148]:panel((x,10,0),91,130,20,12,4,coal,Top)
panel((0,139,12),436,249,136,34,12,teal,I,4)
# Let the metal lip stand 1 mm proud on top and underneath the shell.
panel((0,139,47),441,251,47,37,6,metal,I,4)
panel((0,138,-39),442,247,48,35,8,cream,I,4)
panel((0,138,-64),420,228,10,27,3,coal,I,4)
panel((129,137,-68),136,215,7,22,2,teal,I,3)
for s in [-1,1]:
    panel((s*171,259,0),45,66,21,13,4,coal,Top)
    panel((s*218,136,-4),89,112,12,12,3,blue,yaw(s*90))
    for y in [103,135,167]:
        tube((s*222,y,-4),(s*230,y,-4),10,metal,16)
        tube((s*230,y,-4),(s*231,y,-4),6,void,12)
    for y in [48,227]:stud((s*194,y,-71),4)
hose([(-171,265,0),(-171,286,0),(-169,299,0),(-157,307,0),(-137,308,0),
      (137,308,0),(157,307,0),(169,299,0),(171,286,0),(171,265,0)],9,tin,10)
panel((0,308,0),233,27,32,9,6,rubber,I,3)
for x in (-111,111):tube((x-4,308,0),(x+4,308,0),17,copper,12)
for x in range(-98,99,14):box((x,318,0),(2,8,23),coal)
# Speaker, radio tuning wheel and level meter.
tube((129,150,-71),(129,150,-74),56,void,32)
ring((129,150,-76),-Z,57,2,4,copper,40)
for i in range(-7,8):
    w=2*sqrt(54*54-(7*i)**2)
    panel((129,150+i*7,-76),w,3.6,6,1.2,.7,metal,I,1)
panel((129,223,-72),104,22,8,4,1,brass)
text((129,223,-77),'N / 07',12,89,ink)
for x in (98,163):
    profile((x,64,-71),-Z,[(0,26),(4,26),(6,23),(18,22),(21,19)],metal,24)
    ring((x,64,-89),-Z,22,4,4,coal,24)
    box((x,76,-93),(3,14,3),hot if x==98 else light)
    scale((x,64,-75),31,35,145,10,white)
panel((-67,165,-70),246,137,7,20,2,blue)
panel((-67,167,-73),238,123,5,18,1,void)
panel((-67,85,-71),242,30,6,9,2,rubber)
for n in range(6):
    x=-166+n*40
    panel((x,51,-77),36,29,25,5,3,cream if n<5 else orange)
    box((x,41,-88),(32,4,5),copper)
    if n<=2:
        for j in range(2 if n!=1 else 1):
            a=-1 if n==0 else 1
            px=x+a*(10*j-5 if n!=1 else 0)
            part([(px-4*a,48,-90),(px+5*a,54,-90),(px-4*a,60,-90)],
                 [(0,2,1) if a>0 else (0,1,2)],ink)
    elif n==3:box((x,54,-90),(10,10,1),ink)
    elif n==4:
        for k in (-4,4):box((x+k,54,-90),(4,11,1),ink)
    else:tube((x,54,-89),(x,54,-91),6,hot,16)
for j in range(19):
    box((-175+j*8,85,-75),(5,12,4),light if j<10 else hot if j<13 else blue)
text((20,85,-76),'REC',12,46)
for x in (-139,5):
    tube((x,114,-76),(x,114,-93),8,tin,12)
    tube((x,114,-93),(x,114,-95),4,coal,10)
hose([(-161,174,-90),(-148,113,-90),(-143,106,-90),(-138,105,-90),
      (4,105,-90),(12,110,-90),(35,174,-90)],1.9,copper,6)
for i,x in enumerate((-124,-10)):
    p=V((x,174,-84))
    group('ReelR' if i else 'ReelL',p)
    profile(p,-Z,[(-11,48),(-6,51),(-2,51),(0,48)],dark,36)
    for rad in (22,30,36,42):ring(p,-Z,rad,1,1.3,blue,32)
    ring(p-Z*3,-Z,50,5,6,tin,36)
    for j in range(3):
        m=rot(i*27+120*j+10)
        panel(p+m@X*29-Z*3,37,15,6,6,1,rim,m,2)
        box(p+m@X*39-Z*6,(8,6,2),hot if j==0 else copper,m)
        tube(p+m@X*28-Z*6,p+m@X*28-Z*7,3.5,ink,8)
    profile(p,-Z,[(0,21),(5,21),(8,18),(10,13)],cream,20)
    ring(p-Z*10,-Z,13,5,3,copper,16)
    stud(p-Z*11,7)

# Meter 217 terminal insert. Local origin at the centre of the face on the
# original meter, (0,.097,-.158) in its actor space.
group('MeterBoard')
panel((0,0,-3),271,94,13,17,3,metal)
panel((0,0,-10),262,85,10,13,3,coal)
panel((0,0,-15),138,60,7,7,2,teal)
for s in [-1,1]:
    x=s*89
    for y in [-32,32]:stud((s*119,y,-15),4)
    profile((x,0,-13),-Z,[(0,35),(5,35),(9,29),(14,28),(18,30),(23,29)],rubber if s<0 else red,24)
    ring((x,0,-32),-Z,29,3,5,tin if s<0 else orange,24)
    profile((x,0,-36),-Z,[(0,19),(4,20),(7,16),(11,16)],copper,16)
    tube((x,0,-47),(x,0,-48),11,void,16)
    text((s*44,1,-20),'+' if s>0 else '-',17 if s>0 else 4,18,white)
    hose([(x,19*s,-34),(x-s*26,s*30,-34),(x-s*47,s*32,-31),(x-s*70,s*24,-27),(0,s*22,-23)],
         4.5,red if s>0 else rubber,8)
    panel((0,21*s,-23),32,13,15,3,1,brass)
tube((0,-15,-26),(0,15,-26),10,glass)
for y in range(-13,14,4):ring((0,y,-26),Y,10.8,1.3,1.8,copper,16)
box((0,0,-37),(3,26,3),light)

# Deployed form of rain collector 17. Hem height keeps the centre of
# the view clear. A second skin with reversed winding covers the underside.
group('RainShield')
scarlet=('a81026',0);crimson=('790d23',0);wine=('580e20',0);silk=('d91b37',0)
ruby=('f02338',5);thread=('ed9971',0)
pole=V((236,0,302))
profile(pole,Y,[(-365,9),(-213,9),(-211,14),(-202,14),(-198,9),(494,9),(497,17),(515,18),(536,13),(581,6)],metal)
for y in [-202,-183,89,100,146,173,440,464,526]:
    ring(pole+y*Y,Y,14,6,7,brass if y!=146 else light)
profile(pole,Y,[(107,9),(112,19),(124,19),(132,14),(150,14),(153,24),(160,24),(162,18)],dark)
ring(pole+157*Y,Y,25,4,3,copper)
profile(pole,Y,[(-361,13),(-351,17),(-246,17),(-234,13)],maroon,16)
for i in range(10):ring(pole+Y*(-346+i*11),Y,18,3,2,brass if i in [0,9] else rubber,16)
hose([pole+V((67-67*cos(i*pi/18),-359-67*sin(i*pi/18),0)) for i in range(19)],14,copper,12)
profile(pole+134*X,Y,[(-365,14),(-349,18),(-325,18),(-319,13)],dark)
ring(pole+134*X-333*Y,Y,19,4,5,light,16)
sections=11
def point(u,t):
    a=pi*.5+(u-.36)*tau/sections
    sag=sin(pi*(u%1))**2
    r=(11+505*t)*(1-.039*sag*t*t)
    return pole+V((cos(a)*r,521-196*t*t-18*t+15*sag*t**4,sin(a)*r))

for i in range(sections):
    outline_pts=[point(i,q*.125) for q in range(9)]
    hose([p-Y*5 for p in outline_pts],3.4,blue,6)
    hose([p+Y for p in outline_pts],1.5,thread,5)
    hose([point(i+s*.125,1) for s in range(9)],2.7,copper,6)
    end=outline_pts[-1]; u=(end-pole);u.y=0;u.normalize()
    joint=outline_pts[5]-Y*5
    tube(pole+u*18+157*Y,joint,3.5,tin,7)
    tube(pole+u*18+157*Y,joint*.38+(pole+u*18+157*Y)*.62,4.6,brass,7)
    tube(joint-u*12,joint+u*12,7,copper,8)
    tube(end-u*16+Y*8,end+u*13-Y*11,5.5,brass,8)
    for j in range(6):
        coords=[]
        rows=[0,.145,.25,.375,.5,.625,.75,.875,.909,.935,.950,.967,1]
        for t in rows:
            for k in (0,1):coords.append(point(i+(j+k)/6,t))
        for q in range(len(rows)-1):
            a=2*q
            color=brass if q==9 else [crimson,scarlet,scarlet,silk,scarlet,crimson][j]
            part(coords[a:a+4],[(0,1,3,2)],color)
            color=thread if q==9 else [wine,crimson,scarlet,scarlet,crimson,wine][j]
            part([p-Y*1.6 for p in coords[a:a+4]],[(0,2,3,1)],color)
    if i in (1,10):
        drop=end-Y*(51 if i==1 else 76)
        hose([end,drop],1.65,brass)
        ring(drop,X,9,2,3,brass,12)
        profile(drop,Y,[(-42,1.5),(-38,7.5),(-30,11),(-22,9),(-8,2)],ruby,12)
        ring(drop-Y*28,Y,12,3,4,copper,12)
        tube(drop-34*Y-6*Z,drop-27*Y-11*Z,1.8,light,6)

# Convert the object-local loops to the station v2 mesh format. Each record
# carries the finish in its colour alpha byte and reserves two atlas bytes.
output.mkdir(parents=True,exist_ok=True)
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
    if c in (scarlet,crimson,wine,silk):n.inputs['Sheen Weight'].default_value=.22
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

stage('00',['PunchGate','PunchHead'],(-.625,.10,0),pi-.32)
stage('07',['TapeDeck','ReelL','ReelR'],(-.05,-.31,.337),pi+.24)
stage('217',['MeterBoard'],(.42,-.57,.12),pi+.30).rotation_euler.x=-.23
stage('17',['RainShield'],(.676,.36,.899),.025).rotation_euler.x=-.61

# Museum plinths are distinct from the seven gameplay meshes.
def pedestal(x,y,h,r):
    for height,depth,scale,c in [(0,h-.014,.977,rubber),(h-.034,.011,1,blue),(h-.014,.014,1,teal)]:
        points=[(r*scale*cos(i*tau/64),r*scale*sin(i*tau/64),z) for z in (height,height+depth) for i in range(64)]
        faces=[(i,(i+1)%64,(i+1)%64+64,i+64) for i in range(64)]
        faces.append(tuple(range(64,128)))
        mesh=bpy.data.meshes.new('Stand')
        mesh.from_pydata(points,[],faces)
        mesh.materials.append(material(c))
        link('Stand',mesh).location=(x,y,0)
pedestal(-.05,-.31,.337,.272)
pedestal(.42,-.57,.072,.155)
pedestal(.386,-.14,.709,.123)

# Inspection cycle, available on the Blender timeline.
scene.frame_start=1;scene.frame_end=121;scene.render.fps=30
ram=objects['PunchHead']
for frame,stroke in [(1,0),(18,0),(23,.055),(27,.055),(38,0),(121,0)]:
    ram.location.z=origins['PunchHead'].z-stroke
    ram.keyframe_insert(data_path='location',index=2,frame=frame)
for name,turns in [('ReelL',2),('ReelR',3)]:
    carrier=objects[name]
    for frame in range(1,122,10):
        carrier.rotation_euler.y=turns*tau*(frame-1)/120
        carrier.keyframe_insert(data_path='rotation_euler',index=1,frame=frame)
scene.frame_set(1)

def aim(o,target):o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,p,energy,size,color):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy
    data.color=color;data.size=size
    o=link(name,data);o.location=p;aim(o,(0,0,.73))
area('Softbox',(-2,-3,3.4),260,2,(1,.82,.65))
area('Edge',(1.8,-1.4,1.9),128,1.3,(.61,.84,1))
area('Top',(.4,1,2.67),173,1.6,(.55,.84,1))
area('Fill',(.08,-1.5,.46),45,1.7,(1,.67,.49))
scene.world=bpy.data.worlds.new('Blueblack')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.041,.06,.084,1)
o=link('Platform',bpy.data.meshes.new('Platform'))
o.data.from_pydata([(-20,-20,-.002),(20,-20,-.002),(20,20,-.002),(-20,20,-.002)],[],[(0,1,2,3)])
o.data.materials.append(material(rubber))
cam=link('Inspection',bpy.data.cameras.new('Inspection'))
cam.location=(.13,-5.8,2.12);cam.data.type='ORTHO';cam.data.ortho_scale=2.63
aim(cam,(.025,0,.765));scene.camera=cam
scene.render.engine='CYCLES'
scene.cycles.samples=10;scene.cycles.use_denoising=True
scene.render.resolution_x=1576;scene.render.resolution_y=1160
scene.render.resolution_percentage=100
scene.render.filepath=str(output/'Phase1.png')
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
# Keep all unrelated open files and window selections untouched.
bpy.data.libraries.write(str(folder/'Phase1.blend'),{scene},compress=True)
(output/'manifest.json').write_text(json.dumps(dict(parts=manifest,boxes=[])),encoding='utf-8')
print('OK',scene.name)

