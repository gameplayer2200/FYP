"""Model the surface Metro relics. Run with Blender --background --factory-startup.
Dimensions here are millimetres; saved scene and the six Unity meshes are in metres.
X is right, Y up, -Z towards the player. Each mechanism has its own rotation pivot.
"""
from pathlib import Path
from math import sin,cos,pi,radians,atan2,hypot
from mathutils import Vector as V, Matrix as M
import bpy, math, struct, json, random
from collections import defaultdict
folder=Path(__file__).resolve().parent
out=folder.parents[1]/'Library/MetroRelicV2'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.length_unit='MILLIMETERS'
random.seed(172)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def axes(x,y,z):return M((x,y,z)).transposed()
T=axes(X,Z,Y)
F=axes(X,Y,-Z)
A=M.Rotation(radians(-15),3,'X')@T
front=-Z
def vec(p):return V((-p[0],-p[2],p[1]))*.001
def uv(p):return (-p[0],p[2],-p[1])
def basis(n):
    n=V(n).normalized()
    u=(X if abs(n.x)<.88 else Y)
    u=(u-u.dot(n)*n).normalized()
    return axes(u,u.cross(n),n)
def plane(R,p,u=0,v=0,h=0):return V(p)+R@V((u,v,h))
def phi(a): return M.Rotation(radians(a),3,'Z')
# A handful of material families are shared by all three heirlooms.
body=('305358',0); petrol=('3b7475',0); cream=('dbd4b7',0); dark=('212e36',0)
coal=('131c22',3); rubber=('263239',3); void=('090f16',3)
tin=('9aa9aa',2); rim=('c5c6b9',2); metal=('63717a',2); blueSteel=('42555d',2)
copper=('b67445',7); gold=('ddb476',7); orange=('cc552c',0)
red=('a43729',0); blackred=('511f21',0)
glass=('102c34',4); ink=('233333',3); white=('e6dfc4',6)
light=('75e4e5',1); cool=('2eacbe',1); hot=('ff622f',5); dim=('1f555c',0)
groups={};pivots={};parents={};bucket={};pal={}
def layer(name,pivot=(0,0,0),parent=None):
    global active
    active=name
    if name not in groups:
        groups[name]=[]; pivots[name]=V(pivot); parents[name]=parent
def section(label):
    global current
    current=(active,label)
    bucket[current]=([],[],[])
def mesh(v,f,c):
    if len(v)==0:return
    vs,fs,ms=bucket[current];off=len(vs)
    vs.extend(vec(p) for p in v)
    fs.extend([tuple(off+j for j in face) for face in f])
    ms.extend([c]*len(f))
def tube(p,q,r,col,n=16,r2=None):
    p=V(p);q=V(q);R=basis(q-p)
    if r2 is None:r2=r
    loft(p,R,[(0,circle(r,n)),((q-p).length,circle(r2,n))],col)
def pipe(points,r,col,n=8):
    pts=[V(p) for p in points]
    v=[];f=[];old=None
    for i,p in enumerate(pts):
        axis=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        u=(old-axis*old.dot(axis)).normalized() if old is not None else basis(axis).col[0]
        old=u;w=u.cross(axis)
        v.extend([p+u*a+w*b for a,b in circle(r,n)])
        if i:
            for j in range(n):
                a=(i-1)*n+j;b=(i-1)*n+(j+1)%n
                f.append((a,b,b+n,a+n))
    f+=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
    mesh(v,f,col)
def circle(r,n=32,off=0):
    return [(r*cos(2*pi*i/n+off),r*sin(2*pi*i/n+off)) for i in range(n)]
def outline(w,h,s,rounded=1):
    a=w/2;b=h/2;s=min(a*.99,b*.99,max(.002,s))
    return [(u*(a-s)+cos((i+j/rounded)*pi/2)*s,v*(b-s)+sin((i+j/rounded)*pi/2)*s)
        for i,(u,v) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for j in range(rounded+1)]
def loft(p,R,rows,col,closed=False):
    n=len(rows[0][1]);v=[];f=[]
    for h,ring in rows:v.extend(plane(R,p,x,y,h) for x,y in ring)
    for i in range(len(rows) if closed else len(rows)-1):
        for j in range(n):
            a=i*n+j;b=i*n+(j+1)%n
            f.append((a,b,(b+n)%len(v),(a+n)%len(v)))
    if not closed:f+=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
    mesh(v,f,col)
def profile(p,R,rows,col,n=40):
    loft(p,R,[(h,circle(r,n)) for r,h in rows],col)
def ann(p,R,ri,ro,h,col,n=40,b=0):
    b=min(b,h*.49,(ro-ri)*.49)
    rows=[(ro,0),(ro,h-b),(ro-b,h),(ri+b,h),(ri,h-b),(ri,0)] if b else [(ro,0),(ro,h),(ri,h),(ri,0)]
    loft(p,R,[(v,circle(r,n)) for r,v in rows],col,True)
def panel(p,R,w,h,d,col,s=1,b=0,smooth=1):
    b=min(b,d*.47,w*.23,h*.23)
    rows=[(0,0),(0,d-b),(b,d)] if b else [(0,0),(0,d)]
    loft(p,R,[(z,outline(w-2*k,h-2*k,max(.1,s-.59*k),smooth)) for k,z in rows],col)
def stack(p,R,rows,col,roundness=3):
    loft(p,R,[(z,[(a+u,b+v) for a,b in outline(w,h,c,roundness)]) for w,h,c,z,u,v in rows],col)
def stud(p,R,r=3):
    ann(p,R,.65*r,1.1*r,.85,void,12)
    profile(p,R,[(r,0),(.87*r,1.14)],tin,10)
    tube(plane(R,p,0,0,1.14),plane(R,p,0,0,1.32),.47*r,void,6)
def arc(p,R,rad,w,start,stop,h,col,n=20):
    r0=rad-w/2;r1=rad+w/2
    v=[];f=[(0,3,2,1)]
    for i in range(n+1):
        t=radians(start+(stop-start)*i/n)
        for r,k in [(r0,0),(r0,h),(r1,h),(r1,0)]:
            v.append(plane(R,p,r*cos(t),r*sin(t),k))
        if i:
            for j in range(4):
                a=(i-1)*4+j;b=(i-1)*4+(j+1)%4
                f.append((a,b,b+4,a+4))
    f.append(tuple(range(len(v)-4,len(v))))
    mesh(v,f,col)
def tick(p,R,angle,r,l,w,h,col):
    t=radians(angle)
    panel(plane(R,p,cos(t)*r,sin(t)*r),R@phi(angle),l,w,h,col,.1)
# Vector type, converted to mesh. No font or decal dependencies in the saved models.
font={}
def mark(p,R,s,ht,col,maxw=500,face='consolab'):
    if face not in font:font[face]=bpy.data.fonts.load('C:/Windows/Fonts/'+face+'.ttf')
    curve=bpy.data.curves.new('plate','FONT')
    curve.body=s;curve.font=font[face];curve.size=1;curve.resolution_u=2
    curve.align_x='CENTER';curve.align_y='CENTER'
    o=bpy.data.objects.new('plate',curve)
    bpy.context.collection.objects.link(o)
    tmp=o.to_mesh()
    pts=[v.co.copy() for v in tmp.vertices]
    if pts:
        x1=min(v.x for v in pts);x2=max(v.x for v in pts)
        y1=min(v.y for v in pts);y2=max(v.y for v in pts)
        ky=ht/(y2-y1);kx=min(ky,maxw/(x2-x1))
        mesh([plane(R,p,(v.x-(x1+x2)*.5)*kx,(v.y-(y1+y2)*.5)*ky) for v in pts],[poly.vertices[:] for poly in tmp.polygons],col)
    o.to_mesh_clear();bpy.data.objects.remove(o,do_unlink=True);bpy.data.curves.remove(curve)
def led(p,R,digit,scale,col):
    for j,(x,y,w,h) in enumerate([(0,.935,.73,.13),(.411,.476,.133,.81),(.411,-.476,.133,.81),(0,-.935,.73,.13),(-.411,-.476,.133,.81),(-.411,.476,.133,.81),(0,0,.73,.13)]):
        lit=j in [[0,1,2,3,4,5],[1,2],[0,1,6,4,3],[0,1,2,3,6],[5,1,6,2],[0,5,6,2,3],[0,5,4,3,2,6],[0,1,2],[0,1,2,3,4,5,6],[5,0,1,2,6]][digit]
        panel(plane(R,p,x*scale,y*scale),R,w*scale,h*scale,.32,col if lit else dim,.052*scale)

# 00 transfer ticket. A punched ceramic fare slab retained in a sprung brass scan carriage.
layer('Ticket')
section('Polymer cartridge')
stack((0,0,0),T,[(197,297,21,0,0,0),(216,316,23,7,0,0),(222,324,21,24,0,0),(217,318,21,30,0,0)],coal)
panel((0,27,0),T,224,326,9,metal,21,3,2)
panel((0,35,0),T,218,319,11,dark,21,3,2)
panel((0,44,0),T,234,338,10,body,26,3,1)
panel((0,53,0),T,222,328,4,coal,21,1.2)
for i in range(3):panel((0,56+4*i,0),T,204,320,3.6,rim if i==1 else rubber,19,1.5)
panel((0,68,0),T,207,318,7,cream,21,2.1)
# Machined indexing tracks and terminal cheeks
for s in [-1,1]:
    for j in (-1,1):
        panel((s*109,35,j*96),T,26,88,31,blueSteel,8,5,2)
        panel((s*109,65,j*96),T,19,73,6,tin,5,1.6,2)
        for k in (-1,1):stud((s*109,71,j*96+26*k),T,3.6)
        panel((s*113,48,42*j),T,21,27,25,rubber,5,4)
    for k in range(4):panel((s*113,49,k*10-15),T,11,4.5,12,copper,1,1)
    tube((s*121,62,-136),(s*121,62,136),3.4,rim,12)
section('Fare matrix')
panel((-84,75,0),T,18,278,.8,orange,2)
for j in range(7):
    x=-84;z=-109+j*34
    tube((x,76,z),(x,76.6,z),6.8,ink,16)
    ann((x,76.6,z),T,4.5,6.4,1.3,gold,16,.5)
    if j==5:tube((x,77,z),(x,77.56,z),3.7,hot,16)
mark((1.5,75.8,126),T,"00",46,ink,61,"impact")
mark((61,75.8,133),T,"NIGHT",10,ink,49)
mark((61,75.8,117),T,"RETURN",10,ink,50)
mark((-50,75.8,130),T,"MTR",12,ink,34)
for i in range(5):panel((-58+i*6,75.4,110),T@phi(-25),3,9,.4,orange,0)
panel((9,75.5,92),T,153,2,.6,ink,.3)
mark((8,75.8,80),T,'RECOVERY / 03-17',8,ink,145)
panel((9,75,-5),T,156,138,8,blueSteel,10,3)
panel((9,82,-5),T,147,129,3,gold,9,1)
panel((9,84,-5),T,140,122,2,glass,7,.7)
for j in range(11):
    panel((9,86,-49+j*9),T,128,.52,.25,dim,.08)
for j in range(12):panel((-51+j*11,86,-6),T,.48,95,.22,dim,.08)
for i in [-2,-1,1,2]:led((9+i*25,86.34,7),T,0,19,light)
for z in [-1,14]:tube((9,86.39,z),(9,86.74,z),2.1,hot,9)
mark((9,86.53,-31),T,'00 > 03',10,white,96)
for i in range(13):panel((-45+i*9,86.49,41),T,5,1.6,.26,cool if i<7 else dim,.22)
for s in [-1,1]:
    panel((9+s*79,77,-5),T,9,117,11,coal,3,1)
    tube((9+s*79,88,-59),(9+s*79,88,48),2,rim,10)
for j in range(31):
    w=random.choice([.8,1.1,2.1,3.1])
    panel((-60+3.32*j,75.44,-104),T,w,27,.66,ink,.15)
mark((-10,75.9,-132),T,'MTR 000 0217',7,ink,109)
for z in [-98,-116,-134]:
    panel((69,75.2,z),T,29,13,1.6,copper,2.5,.6,3)
for s in [-1,1]:
    panel((s*62,46,-156),T,49,22,31,blueSteel,6,5,2)
    panel((s*62,76,-156),T,42,17,5,orange,4,1.6)
    for i in (-1,1):stud((s*62+i*14,81,-156),T,2.75)
panel((0,31,-161),F,88,18,2,dark,3)
panel((0,31,-163),F,70,4,2,cool,1)
layer('TicketScan',(9,91,-5),'Ticket')
section('Ultraviolet line')
for s in [-1,1]:
    panel((9+s*79,89,-5),T,15,15,10,blueSteel,3,2)
    panel((9+s*79,99,-5),T,10,4,1.1,light,.5)
panel((9,89.5,-5),T,153,1.5,1.1,light,.2)

# PBX rail dispatcher telephone. Tapered Bakelite shell with inclined rotary selector.
layer('Telephone')
section('Die casting')
for i in [-1,1]:
    for j in [-1,1]:tube((166*i,0,139*j),(166*i,21,139*j),21,coal)
stack((0,9,0),T,[(363,304,28,0,0,0),(397,336,35,9,0,0),(407,346,42,26,0,0),(398,338,40,33,0,0)],rubber,5)
panel((0,42,0),T,404,344,10,tin,40,4,5)
panel((0,52,0),T,399,338,7,coal,39,2,5)
# Wedge shell lofted around the sloping control surface.
deck=V((0,153,-31))
def ph(u,v,h):return plane(A,deck,u,v,h)
rows=[]
for z,w,d,cut in [(0,400,351,45),(29,405,353,44),(40,405,353,44)]:
    rows.append([V((x,59+z,y)) for x,y in outline(w,d,cut,5)])
for inset,k in [(0,-17),(4,-8),(9,-3),(19,0)]:
    rows.append([ph(x,y+30,k) for x,y in outline(389-inset,332-inset,42,5)])
vs=[p for row in rows for p in row]
n=len(rows[0]); faces=[tuple(range(n-1,-1,-1)),tuple(range(len(vs)-n,len(vs)))]
for j in range(len(rows)-1):
    for i in range(n):faces.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
mesh(vs,faces,petrol)
panel(ph(0,28,-.55),A,348,288,2,body,38,.55,5)
for s in (-1,1):
    for j in [-1,1]:stud(ph(s*148,28+118*j,1.85),A,5)
    panel(ph(s*141,7,1.5),A,44,146,7,dark,11,3,3)
    panel(ph(s*141,7,8),A,38,137,2,rubber,9,.7,3)
    for j in range(8):
        panel(ph(s*141,-40+13*j,10),A,31,8,1,void,2)
        panel(ph(s*141,-40+13*j,11),A,28,2.5,1.45,tin if j!=5 else copper,.71)
    panel(ph(s*141,66,10),A,24,4.5,1.45,light if s<0 else hot,.61)
panel((0,76,-176),F,191,27,3,coal,5,1)
panel((0,76,-179),F,174,22,1,copper,3)
mark((0,76,-181),F,'MTR  /  DISPATCH      17',10,ink,147)
for s in (-1,1):
    stud((s*84,76,-180),F,2.8)
    panel((s*130,80,-176),F,48,16,5,rubber,4,2)
    panel((s*130,80,-181),F,37,5,1,hot if s>0 else cool,.5)
# Dial numerals remain fixed. Only the finger wheel rotates.
section('Porcelain dial')
profile(ph(0,0,1.6),A,[(115,0),(115,8),(111,13),(108,13.6)],coal,64)
ann(ph(0,0,13),A,100,111,8,tin,64,2.7)
ann(ph(0,0,14),A,84.5,101,6,cream,64,1.7)
profile(ph(0,0,14),A,[(84,0),(84,5)],void,64)
for i in range(10):
    a=radians(5+29*i)
    mark(ph(cos(a)*92,sin(a)*92,20.8),A,str((i+1)%10),11.2,ink,11,'arialbd')
for i in range(34):
    tick(ph(0,0,21.1),A,i*10.57,105,4,1.34,.5,copper)
panel(ph(69,-58,20),A@phi(-42),58,19,29,blueSteel,5,4,3)
panel(ph(69,-58,49),A@phi(-42),39,9,1.4,orange,1,.5)
layer('TelephoneDial',ph(0,0,21),'Telephone')
section('Selector wheel')
ann(ph(0,0,19),A,37,83,10,metal,64,2.2)
ann(ph(0,0,28.5),A,78.8,82,2.5,gold,64,1)
for i in range(10):
    a=radians(5+29*i);u=cos(a)*60;v=sin(a)*60
    ann(ph(u,v,29),A,11,15.3,3.8,rim,20,1.8)
    tube(ph(u,v,29),ph(u,v,29.6),11.1,void,20)
    ann(ph(u,v,29.7),A,8,10.4,1.25,blueSteel,20,.41)
arc(ph(0,0,29),A,59,4,280,344,1.2,hot,18)
profile(ph(0,0,18),A,[(38,0),(38,12),(35,16)],copper,48)
tube(ph(0,0,34),ph(0,0,35),30.4,glass,48)
ann(ph(0,0,34),A,28,29,2,cool,48)
mark(ph(0,4,36),A,'03',22,light,39,'impact')
mark(ph(0,-14,36),A,'LINE',5.2,white,23)
layer('Telephone')
section('Switch hook')
panel(ph(0,131,3),A,221,39,9,blueSteel,8,2)
panel(ph(0,131,12),A,205,31,2,glass,5)
mark(ph(-21,131,14.5),A,'INCOMING',15,light,103)
for j in range(8):panel(ph(40+j*6,131,14.4),A,2.31,6+(j*17%13),.77,cool if j<6 else hot,.4)
for s in [-1,1]:
    stack((159*s,166,112),T,[(70,134,14,0,0,0),(64,121,17,49,0,0),(53,91,15,61,0,0)],dark)
    for z in (61,167):
        panel((s*153,210,z),T,58,26,53,blueSteel,9,8,4)
        panel((s*153,262,z),T,50,22,6,gold,6,2,3)
section('Handset')
# The receiver grip is a curved extruded section; end caps flare into the two ear cups.
def grip():
    R=axes(Z,Y,X)
    rows=[]
    for x,w,h,y in [(-161,91,60,294),(-145,93,66,297),(-112,80,74,308),(-93,71,63,316),(-78,67,53,321),(-45,62,54,325),(0,62,54,326),(45,62,54,325),(78,67,53,321),(93,71,63,316),(112,80,74,308),(145,93,66,297),(161,91,60,294)]:
        rows.append((x,[(u,v+y) for u,v in outline(w,h,17,4)]))
    loft((0,0,114),R,rows,red)
grip()
for s in [-1,1]:
    R=M.Rotation(radians(-12*s),3,'Z')@T
    p=V((s*182,217,114))
    profile(p,R,[(57,0),(65,6),(69,16),(69,25),(61,34)],coal)
    profile(p,R,[(66,30),(70,34),(70,46),(69,47)],tin)
    profile(p,R,[(68,47),(70,53),(66,79),(62,88),(56,94),(43,99),(26,102),(5,103)],red)
    ann(plane(R,p,0,0,45),R,67,70,7,blackred,40,1.5)
    ann(plane(R,p,0,0,93),R,36,48,5,blackred,40,2)
    for i in range(4):
        box=plane(R,p,0,-15+10*i,101.67)
        panel(box,R,24,3,1.5,blackred,1,.6)
    for n in (-1,1):
        panel((s*109,345,114+24*n),T,11,14,1.6,blackred,3)
panel((0,351,114),T,129,37,4,blackred,7,1.3,3)
panel((0,355,114),T,113,28,2.6,rubber,6,1,3)
mark((0,358,114),T,'CALL  /  00',11,white,95)
section('Coiled cord')
path=[(205,283,114),(251,269,117),(266,232,111),(264,187,95),(251,149,89)]
for i in range(151):
    t=i/150;a=23*pi*t
    path.append((236+16*cos(a),134-61*t+16*sin(a),83-201*t))
path +=[(236,63,-128),(224,51,-133),(195,57,-133),(181,64,-131)]
pipe(path,5.3,coal,7)
for j in range(4):tube((189+j*6,64,-131),(194+j*6,64,-131),9.2,metal if j==0 else rubber,10)

# Reverse electricity meter, 217-series watertight cast-iron enclosure.
layer('Meter')
section('Instrument enclosure')
profileBase=(0,233,99)
stack(profileBase,F,[(330,422,48,0,0,0),(361,445,51,24,0,0),(368,438,48,44,0,0),(368,438,48,172,0,0),(354,426,42,187,0,0)],body,4)
for s in (-1,1):
    panel((s*113,0,0),T,91,206,24,coal,18,5,3)
    panel((s*113,22,0),T,93,199,12,tin,16,3,3)
    for j in range(8):
        R=basis(s*X)
        panel((181*s,134+j*27,12),R,13,102,5,blueSteel,5,1.5,3)
        panel((186*s,134+j*27,12),R,6,86,3,void,2,.8)
panel((0,233,-83),F,363,431,21,coal,49,7,3)
panel((0,233,-104),F,359,426,19,tin,44,6,3)
panel((0,233,-123),F,346,413,8,petrol,42,2,3)
panel((0,233,-130),F,329,397,4,dark,39,1.7,3)
for x in (-146,146):
    for y in (71,225,394):stud((x,y,-135),F,7)
# Braced carry handle
section('Tamper seal')
panel((0,452,2),T,169,82,9,metal,10,2.5,2)
panel((0,461,2),T,158,72,2.4,coal,7,.8)
for i in range(14):
    x=-65+10*i
    panel((x,463,9),T,6,33,2.1,blueSteel,2,.8)
    panel((x,465,9),T,2.3,27,1.8,copper if i in (1,2,3) else void,1)
mark((0,463.7,-21),T,'RETURN  /  240V',8.5,white,114)
for x in [-71,71]:stud((x,464,-21),T,3.4)
section('U bail')
for s in (-1,1):
    panel((s*126,438,-1),T,62,82,27,blueSteel,12,6,3)
    tube((s*126,465,-1),(s*126,478,-1),22,tin,16)
    tube((s*126,478,-1),(s*126,483,-1),19,copper,16)
path=[(-126,473,-1),(-126,523,-1)]
for s in [-1,1]:
    for j in range(8):
        a=(j if s<0 else 7-j)*pi/14
        path.append((s*(100+26*cos(a)),535+26*sin(a),-1))
path +=[(126,523,-1),(126,473,-1)]
pipe(path,11,tin,14)
tube((-96,561,-1),(96,561,-1),17,coal,20)
for s in (-1,1):tube((s*85,561,-1),(s*98,561,-1),18,copper,20)
for j in range(13):tube((-76+12*j,561,-1),(-70+12*j,561,-1),18,rubber,16)
section('Calibration dial')
P=(0,278,-134)
profile(P,F,[(138,0),(138,6),(133,11)],coal,64)
ann((0,278,-140),F,119,135,11,tin,72,3)
ann((0,278,-148),F,114,123,6,gold,72,2)
tube((0,278,-144),(0,278,-146),116,cream,72)
for s in (-1,1):arc((0,278,-146.8),F,108,5,10 if s>0 else 144,36 if s>0 else 170,1,red)
arc((0,278,-146.8),F,108,4,39,141,1,ink,32)
arc((0,278,-146.7),F,64,1.2,10,170,1,ink,40)
for i in range(51):
    a=14+152*i/50
    tick((0,278,-146.6),F,a,96 if i%5 else 93,12 if i%5 else 19,1.24 if i%5 else 2.25,1,ink)
    if not i%5:
        n=radians(a)
        mark((73.5*cos(n),278+73.5*sin(n),-148.3),F,str(i//5),9,ink,12,'arialbd')
for i in range(4):
    t=radians(i*90+45)
    stud((128*cos(t),278+128*sin(t),-151),F,4)
mark((0,311,-148),F,'kWh',17,ink,64,'arialbd')
mark((0,249,-148),F,'R E V E R S E',8,red,91)
panel((0,213,-146),F,150,39,3,ink,6,1.1)
for i,k in enumerate([0,0,0,2,1,7]):
    x=-58.5+i*23.4
    panel((x,213,-149),F,21,33,1,glass if i<5 else blackred,1)
    led((x,213,-150.2),F,k,13,light if i<5 else hot)
layer('MeterNeedle',(0,278,-151),'Meter')
section('Balance arm')
stack((0,278,-150),F,[(6,121,2,0,0,34),(5,121,1,2,0,34)],ink,2)
loft((0,278,-152),F,[(h,[(-7,-26),(7,-26),(1.5,99),(-1.5,99)]) for h in [0,1.5]],red)
tube((0,250,-151),(0,250,-154),9.35,metal,14)
tube((0,278,-151),(0,278,-155),14.3,blueSteel,20)
tube((0,278,-155),(0,278,-157),9.2,copper,16)
tube((0,278,-157),(0,278,-158),4.8,hot,12)
layer('Meter')
section('Terminal clamp')
panel((0,97,-134),F,261,87,11,metal,10,3)
panel((0,97,-145),F,247,76,3,coal,8,1.2)
for s in (-1,1):
    x=s*89
    # Recess the contact so the insulator and the metal ring never share a cap.
    profile((x,96,-148),F,[(28,0),(28,4),(24,7),(24,10),(20,10),(19.6,7.4)],red if s>0 else blueSteel,24)
    ann((x,96,-155),F,12,19,3,copper,20,.8)
    tube((x,96,-155),(x,96,-157.3),10.8,void,24)
mark((0,108,-149),F,'M - 217',15,white,84)
mark((0,83,-149),F,'SEALED',8,orange,73)
for i in range(7):panel((-42+14*i,67,-148),F,11,3,1.6,hot if i==6 else cool,.36)
for j in range(5):panel((136,120+8*j,-134),F,27,3.6,2,orange,.5)

# Assemble semantic components in Blender and batch them into six draw meshes for Unity.
def mat(c):
    if c in pal:return pal[c]
    code,tag=c
    m=bpy.data.materials.new(code+'_'+str(tag))
    m.use_nodes=True
    rgb=tuple((b/255)**2.2 for b in bytes.fromhex(code))
    m.diffuse_color=(*rgb,1)
    nt=m.node_tree;node=nt.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=(*rgb,1)
    node.inputs['Metallic'].default_value={0:.37,2:.84,7:.73}.get(tag,.04)
    node.inputs['Roughness'].default_value={0:.36,1:.31,2:.28,3:.55,4:.21,5:.29,6:.41,7:.32}[tag]
    if tag in [1,5]:
        node.inputs['Emission Color'].default_value=(*rgb,1)
        node.inputs['Emission Strength'].default_value=2.45
    if tag in [0,2,7]:
        noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=630
        noise.inputs['Detail'].default_value=2
        coord=nt.nodes.new('ShaderNodeTexCoord');bump=nt.nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value=.11;bump.inputs['Distance'].default_value=.00022
        nt.links.new(coord.outputs['Object'],noise.inputs['Vector'])
        nt.links.new(noise.outputs['Fac'],bump.inputs['Height'])
        nt.links.new(bump.outputs['Normal'],node.inputs['Normal'])
    pal[c]=m
    return m
offset={'Ticket':V((-.529,0,.006)), 'Telephone':V((-.071,0,0)), 'Meter':V((.49,0,-.035))}
anchors={}
for name in groups:
    a=bpy.data.objects.new(name,None);scene.collection.objects.link(a)
    a.empty_display_type='PLAIN_AXES';a.empty_display_size=.036
    anchors[name]=a
    if parents[name]:
        a.parent=anchors[parents[name]];a.location=vec(pivots[name])
    else:a.location=vec(offset[name]*1000)
for (name,label),(vs,fs,cs) in bucket.items():
    pivot=vec(pivots[name])
    m=bpy.data.meshes.new(label)
    m.from_pydata([v-pivot for v in vs],[],fs)
    mats={}
    for c in dict.fromkeys(cs):
        mats[c]=len(mats);m.materials.append(mat(c))
    for poly,c in zip(m.polygons,cs):poly.material_index=mats[c]
    m.update()
    obj=bpy.data.objects.new(label,m)
    scene.collection.objects.link(obj);obj.parent=anchors[name]
    groups[name].append(obj)
parts=[]
for name,objects in groups.items():
    triangles=0;mn=[1]*3;mx=[-1]*3
    with (out/(name+'.bin')).open('wb') as stream:
        stream.write(struct.pack('<i',0))
        for obj in objects:
            m=obj.data;m.calc_loop_triangles()
            mats=[(bytes.fromhex(s.name[:6]),int(s.name.split('_')[1])) for s in m.materials]
            for tr in m.loop_triangles:
                if tr.area<1e-12:continue
                triangles+=1
                color,tag=mats[tr.material_index]
                for j in reversed(tr.loops):
                    loop=m.loops[j]
                    pos=uv(m.vertices[loop.vertex_index].co)
                    normal=uv(tr.normal)
                    for k in range(3):
                        mn[k]=min(mn[k],pos[k]);mx[k]=max(mx[k],pos[k])
                    stream.write(struct.pack('<6f3sBBB',*pos,*normal,color,tag,0,0))
        stream.seek(0);stream.write(struct.pack('<i',3*triangles))
    print(name,triangles,'bounds',list(map(lambda x:round(x,4),mn)),list(map(lambda x:round(x,4),mx)),flush=True)
    x,y,z=pivots[name]*.001
    parts.append(dict(key=name,x=x,y=y,z=z))
(out/'manifest.json').write_text(json.dumps(dict(parts=parts,boxes=[]),indent=2))
# Physical studio preview. The camera and lights live only in Blender.
for face in font.values():
    if face.users==0:bpy.data.fonts.remove(face)
scene.world=bpy.data.worlds.new('Foundry')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.078,.097,.135,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.47
scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True
scene.render.resolution_x=2120;scene.render.resolution_y=1084;scene.render.resolution_percentage=100
scene.render.filepath=str(out/'SurfaceRelics.png')
def aim(o,at=(0,0,.20)):o.rotation_euler=(V(at)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,color,power,size in [((1.4,1,2.43),(1,.85,.71),104,1.48),((-1,2,.95),(.73,.87,1),67,1.75),((-.3,-.98,1.26),(.62,.94,1),105,1.38)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    o=bpy.context.object;o.data.color=color;o.data.energy=power;o.data.size=size;aim(o)
bpy.ops.mesh.primitive_plane_add(size=120,location=(0,0,-.001))
ground=bpy.context.object;ground.name='Display floor';ground.data.materials.append(mat(('1d2e39',3)))
bpy.ops.object.camera_add(location=(.57,3.62,3.1))
cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=1.612
scene.camera=cam;aim(cam,(0,0,.204))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'SurfaceRelics.blend'),compress=True)
bpy.ops.render.render(write_still=True)
