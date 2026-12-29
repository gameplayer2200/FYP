"""SG-05 / five channel stability meter. Blender 5.3.1.
blender -b --factory-startup -P BlenderSource/MetroSurface/phase3.py
The dial reports DRIFT 0..100%, or 58..-58 degrees on the Unity Z axis.
Dimensions in mm. +Y up, -Z front. Exports in metres with local pivots.
"""
from pathlib import Path
import struct, json, collections
from io import BytesIO
from math import tau, radians, pi, cos, sin
from mathutils import Matrix, Vector as V
import bpy

if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError("Run in a fresh Blender background process with --factory-startup")
bpy.ops.wm.read_factory_settings(use_empty=True)
folder = Path(__file__).resolve().parent
output = folder.parents[1] / "Library/MetroPhase3"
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

scene=bpy.context.scene
scene.name='Stability'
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

# SG-05. Tuned for a left-of-centre first-person inspection.
# Each movable part uses an independent local pivot in the instrument frame.
deep=('193038',0)
graphite=('343d40',0)
cream2=('cdbd92',0)
mark=('becac0',6)
ticks=('f1ecd8',6)
warning=('ec713c',6)
crimson=('d93d27',6)
signal=('4ec5ca',5)
etched=('67888b',6)
alum=('a3b3b3',2)
dial=('102730',0)

def bar(p,w,h,d,c,a=0):
    box(p,(w,h,d),c,rot(a))
def window(p,w,h,d,c,r=1.5):
    panel(p,w,h,d,r,0,c,k=1)
def arc(p,r,w,lo,hi,c,segs=24):
    xyz=[]
    for i in range(segs+1):
        a=rot(lo+(hi-lo)*i/segs)
        xyz.extend([V(p)+a@V((0,v,0)) for v in (r,r+w)])
    part(xyz,[(j,j+1,j+3,j+2) for j in range(0,segs*2,2)],c)
def bracket(x,y,z,side):
    # Nylon drop arrestors with a replaceable metal cheek.
    hull((x,y,z),[(-27,30,29,9,0,0),(-23,39,44,11,0,0),
        (7,40,47,12,0,0),(47,39,43,11,0,0),(56,30,33,7,0,0)],rubber,k=2)
    panel((x+side*2,y,z-27),23,28,4,5,1.4,metal,k=1)
    stud((x+side*2,y,z-29),4)
    for i in (-1,0,1):
        box((x+side*19,y+i*9,z+11),(4,4,39),coal)

group('StabilityCase')
# A two-piece deep draw shell with a recessed overlapping gasket line.
hull((0,0,0),[(-39,291,234,30,0,0),(-34,304,248,32,0,0),
    (-11,304,248,32,0,0),(-7,299,243,31,0,0)],teal,k=5)
panel((0,0,-3),301,245,11,31,1.5,coal,k=5)
panel((0,0,3),304,248,6,32,1.7,tin,k=5)
hull((0,0,0),[(6,302,245,31,0,0),(10,306,249,31,0,0),
    (38,301,246,31,0,0),(47,284,231,25,0,0),(49,270,217,20,0,0)],blue,k=5)
panel((0,-1,49),241,188,6,13,1.5,graphite)
for x in (-101,101):
    for y in (-77,77): stud((x,y,52),4,Z)
for i in range(-4,5):
    window((0,i*12,53),141,5,3,coal)
panel((0,-.5,-39),282,230,6,22,2,metal,k=4)
panel((0,-.5,-42.5),276,224,4,20,1,deep,k=4)
for s in (-1,1):
    for y in (-96,96):
        bracket(s*134,y,-10,s)
    for y in (-46,46):
        stud((s*131,y,-45),3.6)
    # Machined grip housing. The top bar stays clear of the dial hood.
    panel((s*72,123,-2),35,53,12,7,2,metal,Top)
    panel((s*72,129,-2),29,38,7,4,1,rubber,Top)
    profile((s*72,130,-3),Y,[(0,12),(4,12),(7,10),(12,10)],tin,12)
    profile((s*72,116,-27),-Z,[(0,6.1),(6,6.1),(8,4.1)],rubber,12)

hose([(-72,138,-3),(-72,143,-3),(-70,148,-3),(-64,151,-3),
    (-58,152,-3),(58,152,-3),(64,151,-3),(70,148,-3),(72,143,-3),(72,138,-3)],8,alum,12)
profile((0,152,-3),X,[(-58,9),(-54,12),(-49,12),(-46,11),
    (46,11),(49,12),(54,12),(58,9)],rubber,12)
for x in (-53,53):
    ring((x,152,-3),X,12.1,2,4,copper,16)
for i in range(-6,7):
    ring((i*6.8,152,-3),X,11.7,1.4,2.4,coal,10)

# Opposed ports. Left lead loops around a grounded gland. Right ribbed grip.
for side in (-1,1):
    for sign in (-1,1):
        p=V((side*147,sign*61,-17))
        profile(p,side*X,[(0,14),(6,16),(10,16),(12,13)],coal,14)
        profile(p,side*X,[(10,14),(12,15),(18,15),(20,12)],alum,8)
        profile(p,side*X,[(18,10),(28,10)],copper,12)
        ring(p+side*24*X,side*X,11,2,4,brass,12)
    lead=[(side*x,y,-17) for x,y in [(173,-61),(177,-60),(181,-57),(184,-52),
        (185,-43),(185,43),(184,52),(181,57),(177,60),(173,61)]]
    hose(lead,7.2,coal if side<0 else alum,12)
    for y in (-39,39):
        profile((side*185,y,-17),Y,[(-6,8.4),(-5,9),(5,9),(6,8.4)],copper if side<0 else rubber,12)
        ring((side*185,y,-17),Y,9.6,1,3,cream2,12)
    if side>0:
        profile((185,0,-17),Y,[(-33,9),(-30,10.5),(30,10.5),(33,9)],rubber,14)
        for y in range(-28,29,7):
            ring((185,y,-17),Y,11.3,1.7,2.8,coal,12)
    else:
        for i in range(-5,6):
            ring((-185,i*5.5,-17),Y,7.8,1.3,1.2,rubber,10)
    panel((side*150,0,-17),21,92,8,6,2,metal,yaw(90))
    for i in range(-3,4):
        box((side*154,i*11,-17),(3,5,18),void)
# Strain-relieved monitoring lead on the lower apron.
for side in (-1,1):
    profile((side*79,-117,-4),-Y,[(0,11),(9,14),(14,14),(17,11)],blue,8)
    profile((side*79,-133,-4),-Y,[(0,11),(5,11),(10,8)],brass,14)
    hose([(side*79,-142,-4),(side*78,-147,-5),(side*74,-151,-7),
        (side*68,-153,-11),(side*52,-153,-17),(side*36,-152,-18),
        (side*27,-146,-17),(side*22,-138,-16),(side*22,-121,-16)],5,orange if side>0 else coal,10)
    ring((side*47,-152.5,-18),X,6.5,2,8,alum,12)
    profile((side*22,-121,-16),-Y,[(0,9),(5,9),(10,6)],coal,10)

# The galvanometer. Every hash, paint stop and register is native geometry.
cx,cy=-39,27
P=V((cx,cy,-44))
def bezel(levels,c,n=56):
    profile(P,-Z,levels,c,n,True)
bezel([(-4,78),(-4,91),(2,94),(6,94),(9,91),(9,79)],coal,64)
bezel([(5,79),(5,90),(9,91),(16,91),(20,87),(20,83),(17,81),(6,80)],blue,64)
bezel([(18,82),(19,88),(21,88),(22,87),(22,84),(20,82)],alum,64)
bezel([(9,77),(10,84),(20,84),(21,82),(20,80),(16,79)],void,64)
bezel([(12,77),(12,79),(16,79.5),(17,78),(16,77)],copper,64)
tube(P-2*Z,P-11*Z,78.2,dial,64)
# Needle pivot deliberately sits 15mm below the centre for an expanded scale.
Q=V((cx,cy-15,-55.35))
def on_dial(r,a,h=0):return Q+(rot(a)@Y)*r-h*Z
for j,(lo,hi,col) in enumerate([(29,58,cool),(0,29,mark),(-29,0,warning),(-58,-29,crimson)]):
    arc(Q,80,3.7,lo+.65,hi-.65,col,15)
    arc(Q,65,1,lo+.25,hi-.25,col,15)
arc(Q,73.8,.38,-58,58,etched,48)
for j in range(41):
    a=58-j*2.9
    strong=j%10==0
    medium=j%5==0
    h=12 if strong else 8 if medium else 4
    col=(warning if j<=30 else crimson) if j>20 else ticks
    v=on_dial(78-h*.5,a,.32)
    bar(v,1.95 if strong else 1.2 if medium else .78,h,.31,col,a)
    if strong:
        text(on_dial(54,a,.4),str((j*5)//2),6.9,17,col)
for a in (-58,58):
    p=on_dial(39,a,.5)
    tube(p,p-4*Z,2.1,tin,10)
    tube(p-3.7*Z,p-5*Z,1.45,rubber,10)
arc(Q,35.8,.7,-56,56,etched)
text((cx,39,-56.2),'DRIFT',6.7,41,ticks)
text((cx,30.8,-56.2),'%',4.3,9,mark)
for s in (-1,1):
    bar((cx+s*26,39,-56),8,.73,.55,etched)
    bar((cx+s*29,1,-56),13,.7,.55,etched)
text((cx,-16.5,-56),'STABILITY',6.3,54,mark)
for i in range(-2,3):
    bar((cx+i*7,-25,-56),4.6,1.6,.5,etched)
for a in (39,141,219,321):
    v=P+rot(a)@X*86-22*Z
    stud(v,3.45)
# Tight notches at the gauge shoulders.
for s in (-1,1):
    for i in range(4):
        a=(s*90+i*3.1)
        v=P+(rot(a)@Y)*88-21*Z
        bar(v,1.5,4,1,coal,a)

# Right service spine. A guard, channel selector and independently wired sockets.
panel((89,28,-45),71,164,12,13,3,blue,k=3)
panel((89,28,-51),64,157,4,10,1.5,coal)
panel((88,82,-54),58,41,4,5,1.2,teal)
text((88,87,-56.5),'SG-05',10,46,ticks)
bar((88,78,-56.3),48,1,1,copper)
text((88,71.5,-56.6),'FIELD UNIT',4.5,44,mark)
# Slotted wheel. The axial ribs and witness line show the current trim.
knob=V((89,18,-54))
profile(knob,-Z,[(0,29),(2,30),(4,28),(5,23)],blue,32)
profile(knob,-Z,[(4,21),(7,22),(9,20),(15,20),(18,17)],rubber,24)
ring(knob-16*Z,-Z,20,2,3.5,tin,32)
tube(knob-16*Z,knob-18.6*Z,16,blue,24)
for i in range(24):
    v=rot(i*15)@X
    bar(knob+20*v-11*Z,2.6,2.7,7,graphite,i*15)
for j in range(-8,9):
    R=rot(j*15)
    v=knob+R@Y*26.1-4.8*Z
    bar(v,1.6 if j%4==0 else 1,5.6 if j%4==0 else 3,.7,orange if j==0 else white,j*15)
bar(knob-19*Z+rot(30)@Y*9,3.5,13,.7,warning,30)
stud(knob-19*Z,4.3)
text((89,-18,-54),'TRIM',5.2,32,mark)
for i in range(4):
    y=-26-i*5
    window((89,y,-54),47,3.5,2,void)
    bar((89,y+.9,-55.5),44,1.2,1,metal)
for x in (64,114):
    stud((x,54,-54),2.5)
# Optimized at close range. Multifaceted enamel shrouds use the same tags as PA-00.
panel((0,-87,-45),239,51,10,10,2,coal,k=2)
panel((0,-87,-51),231,46,5,7,1,blue)
for x in (-109,109):
    for y in (-100,-75):stud((x,y,-53.5),2.6)
for i,x in enumerate([-82,-41,0,41,82]):
    panel((x,-82,-56),38,27,7,6,2,metal)
    panel((x,-82,-59.6),34,22,3.5,4,1,rubber)
    panel((x,-82,-61.3),31,19,1.3,3,.4,glass)
    text((x,-102,-54.2),'0'+str(i+1),6.2,17,mark)
    for s in (-1,1):bar((x+s*13,-102,-54),7,.7,.5,teal)
for x in (-117,117):
    for i in range(3):
        bar((x+i*3-3,-62,-53),.9,5,.8,orange,-31)

# Two separated lock rails stay on the chassis when the release latch slides.
for s in (-1,1):
    panel((s*25,-119,-43),13,38,11,3,1.9,rubber)
    panel((s*25,-119,-49),5,34,4,2,.7,tin)
    beam((s*111,-114,-42),(s*80,-114,-42),2,3,tin)
    for i in range(4):
        bar((s*(39+i*6),-117,-42),3.2,7.3,3.5,copper,-s*35)
group('StabilityNeedle',(cx,cy-15,-60))
pivot=V((cx,cy-15,-60))
# Counterweighted blade with inset luminous paint.
def blade(points,depth,rise,c):
    sweep([[pivot+V((x,y,z+rise)) for x,y in points] for z in (-depth*.5,depth*.5)],c)
blade([(-4,-17),(4,-17),(3.3,14),(.9,83),(0,85),(-.9,83),(-3.3,14)],2.6,0,maroon)
blade([(-2.6,6),(2.6,6),(.65,81),(0,84),(-.65,81)],1.3,-1.6,warning)
blade([(-1.5,13),(1.5,13),(.46,72),(0,79),(-.46,72)],.8,-2.4,light)
profile(pivot,-Z,[(-4,9),(1,11),(3,11),(5,9)],coal,24)
ring(pivot-4*Z,-Z,9.55,2,3,brass,24)
profile(pivot,-Z,[(3,7),(6,7),(8,5)],blue,16)
stud(pivot-8*Z,3)
for j,x in enumerate([-82,-41,0,41,82],1):
    group('StabilityLed'+str(j),(x,-82,-62))
    for i in (-1,0,1):
        window((x,-82+4.8*i,-62.3),24.6,3.4,1.8,signal,1.6)
    window((x-14,-82,-62.3),1.1,9,1.5,signal,.5)
    window((x+14,-82,-62.3),1.1,9,1.5,signal,.5)
group('StabilityClip',(0,-127,-54))
panel((0,-127,-54),65,18,9,4,1.8,blue)
panel((0,-127,-60),41,23,9,5,2,orange)
panel((0,-127,-65),32,15,2,2,.6,rubber)
for x in range(-12,13,4):
    bar((x,-127,-66.8),1.7,10,2,metal)
for x in (-26,26):
    stud((x,-127,-59),3.5)

bpy.data.fonts.remove(font,do_unlink=True)
materials={};objects={};manifest=[]
def material(c):
    if c in materials:return materials[c]
    color,tag=c
    m=bpy.data.materials.new(color+'_'+str(tag))
    if m.node_tree is None:m.use_nodes=True
    rgb=tuple((k/255)**2.2 for k in bytes.fromhex(color))+(1,)
    m.diffuse_color=rgb
    n=m.node_tree.nodes.get("Principled BSDF")
    n.inputs['Base Color'].default_value=rgb
    n.inputs['Metallic'].default_value=[.26,.15,.86,.02,.36,.12,.08,.84][tag]
    n.inputs['Roughness'].default_value=[.34,.24,.29,.69,.13,.18,.53,.253][tag]
    if tag in (1,5):
        n.inputs['Emission Color'].default_value=rgb
        n.inputs['Emission Strength'].default_value=2.6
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
    if any(t.normal.length_squared<.99 for t in mesh.loop_triangles):raise ValueError("Zero-area face "+key)
    o=link(key,mesh);objects[key]=o
    o.location=origins[key]
    x,y,z=unity(o.location)
    manifest.append(dict(key=key,x=x,y=y,z=z))
    with BytesIO() as b:
        b.write(struct.pack('<i',len(mesh.loop_triangles)*3))
        for tri in mesh.loop_triangles:
            rgb,tag=colors[tri.polygon_index]
            for j in tri.vertices:
                b.write(struct.pack('<6f3sBBB',*unity(mesh.vertices[j].co),
                    *unity(tri.normal),bytes.fromhex(rgb),tag,0,0))
        target=output/(key+'.bin')
        if not target.exists() or target.read_bytes()!=b.getvalue():
            target.write_bytes(b.getvalue())
    print(key,len(mesh.loop_triangles),[round(abs(v),4) for v in unity(o.dimensions)])

# Blender is Z-up. Flip the presentation root to reproduce Unity's front view.
root=link('SG-05  /  HANDHELD')
root.scale.x=-1
root.empty_display_type='CUBE'
root.empty_display_size=.024
for o in objects.values():o.parent=root
scene.frame_start=1
scene.frame_end=145
scene.render.fps=24
needle=objects['StabilityNeedle']
clip=objects['StabilityClip']
for f,a in [(1,53),(19,22),(33,4),(48,-38),(61,-52),(65,-38),(71,-52),
        (85,-50),(99,28),(115,50),(125,47),(145,53)]:
    needle.rotation_euler.y=-radians(a)
    needle.keyframe_insert('rotation_euler',frame=f)
for f,h in [(1,0),(78,0),(85,12),(89,12),(95,0),(145,0)]:
    clip.location=origins['StabilityClip']-V((0,0,h*.001))
    clip.keyframe_insert('location',frame=f)
# Each cell contains a separate emissive strip. The demo sweeps green to red.
for j in range(5):
    slot=objects['StabilityLed'+str(j+1)]
    m=slot.data.materials[0].copy()
    m.name='Channel '+str(j+1)
    slot.data.materials[0]=m
    shader=m.node_tree.nodes['Principled BSDF']
    power=shader.inputs['Emission Strength']
    tone=shader.inputs['Emission Color']
    for f,k in [(1,.25),(15+j*4,2.8),(36+j*4,2.1),(63+j*2,.32),(85,2.9),
                (95+j*4,.33),(135,2.4),(145,.25)]:
        power.default_value=k
        power.keyframe_insert('default_value',frame=f)
    for f,a in [(1,0),(23+j*7,0),(36+j*8,1),(89,1),(96+j*4,0),(145,0)]:
        tone.default_value=(.09+.91*a,.82-.72*a,.86-.84*a,1)
        tone.keyframe_insert('default_value',frame=f)
for f,name in [(1,'Ready'),(44,'Drift'),(66,'Trip'),(85,'Release'),(110,'Reset')]:
    scene.timeline_markers.new(name,frame=f)
scene.frame_set(50)

def aim(o,target=(0,0,0)):
    o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,p,energy,width,height,color):
    light=bpy.data.lights.new(name,'AREA')
    light.shape='RECTANGLE'
    light.size=width;light.size_y=height
    light.energy=energy;light.color=color
    o=link(name,light)
    o.location=p
    aim(o)
lamp('Diffuser',(.38,.39,.58),9,.44,.15,(.9,.99,1))
lamp('Rail',(-.25,-.29,.52),18,.25,.08,(.41,.79,.93))
lamp('Bounce',(-.52,.3,-.15),4,.13,.34,(.67,.86,.97))
lamp('Rim',(.58,-.07,-.31),10,.13,.13,(1,.61,.34))
scene.world=bpy.data.worlds.new('Graphite')
if scene.world.node_tree is None:scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.018,.028,.037,1)
cam=link('Inspection',bpy.data.cameras.new('Inspection'))
cam.location=(.266,1.07,.177)
cam.data.lens=82
cam.data.clip_start=.005
aim(cam,(0,.004,.006))
scene.camera=cam
scene.render.engine='CYCLES'
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.render.resolution_x=1552;scene.render.resolution_y=1320
scene.render.resolution_percentage=100
scene.render.filepath='//../../Library/MetroPhase3/Phase3.png'
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
# Write only the new scene, never the currently open project.
for scr in bpy.data.screens:
    for area in scr.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active
            sp.overlay.show_overlays=False
            sp.shading.color_type='MATERIAL'
            sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=5
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Phase3.blend'),compress=True)
(output/'manifest.json').write_text(json.dumps(dict(parts=manifest,boxes=[])),encoding='utf-8')
print("Triangle counts checked",sum(len(o.data.loop_triangles) for o in objects.values()))
scene.render.filepath=str(output/'Phase3.png')
bpy.ops.render.render(scene=scene.name,write_still=True)
