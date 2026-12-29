"""03 / Conductor, Metro's station clock and ticket punch.
Run from the project root with Blender 5.3:
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/MetroReverse/conductor.py -- --export
Without --export the only output is the inspection render in Library/Conductor.
Local part coordinates are mm, +X to viewer right, +Y up, +Z out of the dial.
"""
from pathlib import Path
from math import tau, radians, sin, cos, pi
import sys, struct, re
import bpy

if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError("Use an independent Blender background process with --factory-startup")
folder = Path(__file__).resolve().parent
project = folder.parents[1]
out = project/'Library/Conductor'
out.mkdir(parents=True, exist_ok=True)
sys.path.insert(0, str(folder))
import hardparts as h
from hardparts import part, box, tube, beam, X, Y, Z, V, I, Matrix, blender, unity
scene = bpy.context.scene
scene.name = '03 / PUNCH CLOCK'
scene.unit_settings.system = 'METRIC'
bpy.context.preferences.filepaths.save_version = 0
palette = dict(
    enamel=('cecbb4',0), petrol=('356661',0), teal=('234142',0), rust=('bb4829',0),
    coal=('28363c',0), nickel=('a1acaa',2), steel=('566369',2), rim=('c1cac5',2),
    dark=('1d292c',2), rubber=('192429',3), void=('091015',3), glass=('10333b',4),
    copper=('a86942',7), gold=('d29a5a',7), ink=('e7debd',6), stripe=('ef6136',6),
    lamp=('61d3ce',5), pale=('7fe0dd',1))
globals().update(palette)
origins, parents, materials = {}, {}, {}
def bone(name, parent, point):
    if parent is not None: assert parent in origins
    h.layer(name)
    origins[name] = V(point)
    parents[name] = parent

def rx(a): return Matrix.Rotation(radians(a),3,'X')
def rz(a): return Matrix.Rotation(radians(a),3,'Z')
def ry(a): return Matrix.Rotation(radians(a),3,'Y')

def strip(rows, color, loop=False):
    m,n=len(rows),len(rows[0])
    faces=[]
    for i in range(m if loop else m-1):
        a=i*n
        b=((i+1)%m)*n
        faces.extend((a+j,a+(j+1)%n,b+(j+1)%n,b+j) for j in range(n))
    if not loop:
        faces.extend([tuple(reversed(range(n))),tuple(range((m-1)*n,m*n))])
    part([v for row in rows for v in row], faces, color)

def lathe(p, axis, profile, color, n=16, loop=False):
    M = axis.to_track_quat('Z','Y').to_matrix()
    rays = [M@V((cos(tau*i/n),sin(tau*i/n),0)) for i in range(n)]
    strip([[V(p)+axis*z+r*v for v in rays] for z,r in profile], color, loop)

def ring(p, axis, r, width, depth, c, n=16):
    a=depth*.5
    lathe(p,axis,[(-a,r-width),(-a,r),(a,r),(a,r-width)],c,n,True)

def corner(w,h,r,k):
    r=min(w*.495,h*.495,r)
    return [(u*(w*.5-r)+r*cos(t),v*(h*.5-r)+r*sin(t)) for i,(u,v) in
            enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for j in range(k+1)
            for t in [(i+j/k)*pi/2]]

def hull(p,rows,c,M=I,k=2):
    strip([[V(p)+M@V((x+dx,y+dy,z)) for x,y in corner(w,h,r,k)]
        for z,w,h,r,dx,dy in rows],c)

def plate(p,w,h,d,r,b,c,M=I,k=1):
    b=min(d*.46,w*.21,h*.21,b)
    edges=[(-d*.5,b),(-d*.5+b,0),(d*.5-b,0),(d*.5,b)] if b else [(-d*.5,0),(d*.5,0)]
    hull(p,[(z,w-2*a,h-2*a,max(.01,r-a*.55),0,0) for z,a in edges],c,M,k)

def hose(points,r,c,n=7):
    pts=list(map(V,points))
    rows=[]
    for j,p in enumerate(pts):
        a=(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        u=(u-a*u.dot(a)).normalized() if j else a.to_track_quat('Z','Y').to_matrix()@X
        v=a.cross(u)
        rows.append([p+r*(u*cos(i*tau/n)+v*sin(i*tau/n)) for i in range(n)])
    strip(rows,c)

def bolt(p,r=5,axis=Z):
    p=V(p)
    tube(p-axis,p+axis*r*.4,r,nickel,8)
    tube(p+axis*r*.36,p+axis*r*.49,r*.56,void,6)

font=bpy.data.fonts.load('C:/Windows/Fonts/consolab.ttf')
def text(p,label,height,width,c=ink,M=I):
    shape=bpy.data.curves.new('Stamp','FONT')
    shape.body=label
    shape.font=font
    shape.resolution_u=2
    glyph=bpy.data.objects.new('Stamp',shape)
    scene.collection.objects.link(glyph)
    mesh=glyph.to_mesh()
    x,y=zip(*[(v.co.x,v.co.y) for v in mesh.vertices])
    sx=width/(max(x)-min(x))
    sy=height/(max(y)-min(y))
    vertices=[V(p)+M@V(((a-(max(x)+min(x))*.5)*sx,(b-(max(y)+min(y))*.5)*sy,0))
              for a,b in zip(x,y)]
    part(vertices,[tuple(f.vertices[:]) for f in mesh.polygons],c)
    glyph.to_mesh_clear()
    bpy.data.objects.remove(glyph,do_unlink=True)
    bpy.data.curves.remove(shape)

def hinge(p,r,half,side):
    # Captive retainer, keyed hex nut, copper bearing lip.
    p=V(p)
    axis=side*X
    lathe(p,axis,[(-half,r*.82),(-half+5,r),(half-5,r),(half,r*.85)],steel)
    end=p+axis*half
    ring(end,axis,r*.80,r*.20,7,copper)
    tube(end,end+axis*7,r*.57,rubber,12)
    tube(end+axis*6,end+axis*12,r*.36,nickel,6)
    tube(end+axis*11,end+axis*13,r*.18,void,6)

# Narrow exposed waist. The two side cylinders support the clock housing.
bone('Hip',None,(0,1140,0))
plate((0,0,0),255,111,157,39,12,teal,k=3)
plate((0,0,78),213,64,12,11,3,steel)
plate((0,0,86),153,42,7,8,2,rubber)
for j in range(8): box(((j-3.5)*16,0,91),(8,23,3),nickel if j<6 else rust,rz(-20))
for s in [-1,1]:
    bolt((s*91,0,85),7)
    tube((s*99,0,0),(s*161,0,0),57,dark)
    tube((s*74,48,16),(s*92,253,38),14,nickel)
    tube((s*74,48,16),(s*82,143,26),22,steel)
    ring((s*82,141,26),Y,24,9,9,copper)
lathe((0,0,0),Y,[(35,77),(66,77),(78,56),(195,55),(215,84),(248,82)],rubber)
for i in range(6):ring((0,85+i*19,0),Y,65,12,9,steel if i in (0,5) else dark)
for s in [-1,1]:
    hose([(s*x,y,z) for x,y,z in [(110,230,-40),(154,168,-62),(161,96,-61),
        (148,61,-57),(118,31,-56)]],10,coal if s<0 else copper)
lathe((0,5,-67),-Z,[(0,39),(31,39),(37,31),(76,30),(78,20)],steel)
ring((0,5,-115),Z,33,6,9,copper)

# Tapered die-cast shell and card feed. A double-sided drum actually turns.
bone('Torso','Hip',(0,226,0))
hull((0,0,0),[(-33,185,170,38,0,0),(-10,216,198,39,0,0),
     (242,349,243,49,0,0),(366,375,245,51,0,0),(413,327,211,39,0,0)],
     petrol,rx(-90),3)
plate((0,217,-109),217,290,68,27,9,coal,k=2)
for i in range(8):box((0,140+i*22,-144),(178,9,7),dark,rx(12))
plate((0,72,109),209,113,28,23,6,teal,k=2)
for j in range(5):
    box((0,39+j*17,124),(128+j*9,11,5),void)
    box((0,43+j*17,128),(127+j*9,4,6),steel)
plate((0,244,124),327,216,68,39,10,enamel,k=3)
plate((0,244,158),296,179,16,22,4,steel,k=2)
plate((0,244,167),281,164,8,14,2,void,k=2)
for s in [-1,1]:
    for y in [160,328]:bolt((s*145,y,158))
    plate((s*130,243,174),14,124,10,4,2,copper)
    tube((s*130,244,182),(s*101,244,182),11,steel)
    for j in range(5):box((s*130,195+j*23,180),(8,11,4),lamp if j<2 else rubber)
    plate((s*182,301,0),65,157,171,28,9,steel,k=2)
    tube((s*185,324,0),(s*291,324,0),58,dark,16)
    ring((s*223,324,0),X,62,8,14,copper)
    # Thick bunch of insulated armoured cable over each shoulder.
    hose([(s*x,y,z) for x,y,z in [(111,378,-27),(145,419,-22),(178,424,-16),
        (213,415,-9),(236,399,-6),(245,363,0)]],12,rubber,9)
    hose([(s*x,y,z) for x,y,z in [(121,366,42),(152,396,53),(188,399,50),
        (224,389,45),(247,354,25)]],7,copper)
    plate((s*114,378,101),76,49,21,7,4,rust)
    for j in range(3): box((s*114+j*16-16,378,113),(8,32,4),ink,rz(-23))
plate((0,380,119),137,45,18,7,4,coal)
text((0,380,129),'MTA  03',23,110)
lathe((0,399,12),Y,[(0,84),(24,84),(37,59),(105,59),(120,81)],steel)
for i in range(4):ring((0,438+i*14,12),Y,69,14,8,copper if i==1 else dark)
for s in [-1,1]:
    tube((s*82,407,49),(s*65,501,69),12,nickel)
    tube((s*82,407,49),(s*74,455,59),17,steel)
bone('Drum','Torso',(0,244,182))
for sign,label in [(1,'TICKET'),(-1,'PUNCH')]:
    m = rx(0 if sign>0 else 180)
    for k in [-1,1]:
        plate(m@V((0,k*26,4)),218,49,7,6,1.5,coal,m)
        box(m@V((0,k*46,9)),(195,3,3),rust if sign==1 else pale,m)
    text(m@V((0,0,9.3)),label,51,192,ink if sign>0 else pale,m)
    box(m@V((0,0,10.5)),(217,4,2),void,m)

# Mechanical 02:17 split flaps. The overhanging visor shields the clock face.
bone('Head','Torso',(0,500,12))
plate((0,94,-22),237,164,182,44,12,steel,k=3)
hull((0,259,7),[(-124,235,188,50,0,0),(-98,284,226,48,0,0),
    (46,316,233,45,0,0),(76,320,221,41,0,0)],teal,k=4)
plate((0,256,94),327,211,48,42,9,enamel,k=4)
plate((0,257,121),305,171,20,30,4,steel,k=3)
plate((0,257,133),291,158,13,23,4,void,k=3)
plate((0,259,-114),196,111,27,22,4,dark,k=2)
for i in range(6):box((0,222+i*14,-129),(145,7,4),rubber)
for s in [-1,1]:
    for y in [178,333]:bolt((s*140,y,119))
    hinge((s*152,240,4),61,21,s)
    # Cable wells on the rear of the dial.
    hose([(s*x,y,z) for x,y,z in [(160,216,-20),(180,191,-42),(181,128,-66),
          (157,91,-82),(99,73,-80)]],10,rubber)
    plate((s*109,120,63),38,128,76,12,5,dark)
    tube((s*108,68,141),(s*108,193,141),13,rim)
for i,(x,ch) in enumerate(zip((-98,-39,39,98),'0217')):
    for s in [-1,1]:
        plate((x,259+s*30,142),55,57,7,6,1,coal)
        box((x+s*23,259,149),(5,13,6),copper)
    text((x,259,147),ch,85,41,pale)
    box((x,259,149),(48,4,2),void)
for y in [237,278]:tube((0,y,139),(0,y,148),6,lamp)
for s in [-1,1]:box((s*63,181,130),(110,6,8),lamp)
# Stationmaster's peaked brim, stainless rolled edge and central route medallion.
hull((0,0,0),[(345,306,236,78,0,0),(365,338,261,82,0,0),(390,334,259,84,0,0),
    (413,278,232,87,0,0),(424,198,174,67,0,0)],petrol,rx(-90),5)
plate((0,363,36),357,344,22,89,6,dark,rx(-90),5)
plate((0,371,41),360,340,8,88,3,nickel,rx(-90),5)
plate((0,384,14),341,259,17,74,4,rust,rx(-90),5)
tube((0,390,131),(0,390,204),34,steel,24)
ring((0,390,204),Z,35,6,7,gold,24)
tube((0,390,204),(0,390,208),27,teal,24)
text((0,391,210),'03',25,33,ink)
# Lower anvil and upper crosshead. Real toothed punch with sprung plungers.
plate((0,60,103),273,47,180,14,5,petrol,k=2)
plate((0,86,151),233,12,91,5,2,nickel)
box((0,71,195),(221,9,6),lamp)
for i in range(-3,4): tube((i*25,91,168),(i*25,94,168),8,void)
for s in [-1,1]:bolt((s*121,59,193))
bone('Punch','Head',(0,145,145))
plate((0,0,0),254,36,85,11,3,steel)
plate((0,0,41),228,29,8,6,1,rust)
for i in range(-6,7):box((i*16,0,46),(8,21,3),ink,rz(-26))
for i in range(-3,4):
    lathe((i*25,-15,23),-Y,[(0,10),(9,10),(11,6),(23,6)],rim,10)
for s in [-1,1]:
    ring((s*107,6,-5),Y,19,6,40,copper)
    tube((s*78,17,-15),(s*78,69,-15),10,steel)

# Feet stay flat on the ground. Both leg links measure 550 mm between pivots.
for s,key in [(-1,'Right'),(1,'Left')]:
    bone(key+'Thigh','Hip',(s*130,0,0))
    hinge((0,0,0),67,54,s)
    lathe((0,0,0),-Y,[(45,54),(103,55),(125,46),(320,41),(372,34),
          (452,31),(483,46),(544,45)],steel)
    hull((0,0,0),[(99,107,111,24,0,0),(119,128,134,23,0,0),
       (151,126,131,23,0,0),(331,94,103,23,0,0),(347,83,94,24,0,0)],
       petrol,rx(90))
    plate((0,-216,61),53,161,14,11,3,teal,rx(5))
    box((0,-158,75),(33,16,4),rust)
    for x in [-11,0,11]:box((x,-227,70),(6,92,4),steel,rx(5))
    for y in [-377,-443]:ring((0,y,0),Y,41,14,12,copper)
    tube((0,-315,-54),(0,-520,-28),11,rim)
    hose([(s*x,y,z) for x,y,z in [(40,-91,-16),(79,-180,-31),(73,-261,-31),
        (57,-343,-24),(33,-392,-14)]],9,rubber)
    bone(key+'Shin',key+'Thigh',(0,-550,0))
    hinge((0,0,0),56,63,s)
    plate((0,0,42),115,115,52,27,9,enamel,k=2)
    plate((0,0,66),92,71,14,17,4,coal)
    for j in range(3):box((0,j*14-14,74),(59,7,4),rust if j==1 else steel)
    lathe((0,0,0),-Y,[(40,47),(116,44),(135,32),(326,30),(341,38),(421,37),
         (450,30),(509,31),(526,42),(550,41)],nickel,14)
    for j in range(4):ring((0,-77-j*16,0),Y,49,8,7,dark)
    for x in [-40,40]:
        tube((x,-96,-17),(x,-406,-31),9,copper if x*s>0 else steel)
        tube((x,-236,-22),(x,-433,-30),15,dark)
    hull((0,0,19),[(161,104,86,23,0,0),(183,114,96,20,0,0),
       (388,76,77,20,0,0),(400,69,68,19,0,0)],teal,rx(90))
    plate((0,-264,63),64,174,14,9,3,steel,rx(3))
    for j in range(4):box((0,-210-j*13,73),(42,5,5),void)
    box((0,-326,70),(51,16,4),enamel)
    for j in range(3):ring((0,-437-j*29,0),Y,39,10,12,rubber if j!=1 else copper)
    bone(key+'Boot',key+'Shin',(0,-550,0))
    hinge((0,0,0),52,59,s)
    plate((0,-70,56),142,290,39,40,7,rubber,rx(-90),2)
    for j in range(8):
        box((0,-90,-59+33*j),(124,12,16),dark)
    hull((0,0,43),[(-63,144,263,42,0,0),(-48,149,266,46,0,0),
        (-26,135,245,40,0,0),(11,102,155,28,0,27)],petrol,rx(-90))
    plate((0,-39,150),137,61,84,16,9,steel,k=2)
    box((0,-42,193),(91,11,5),rust)
    for j in range(3):box((0,-9-j*9,69+j*18),(108,10,9),rubber,rx(20))

    # Two independent sliding sleeves and opposing ticket pincers.
    bone(key+'Arm','Torso',(s*286,324,0))
    hinge((0,0,0),76,59,s)
    plate((0,14,0),145,138,172,38,8,enamel if s>0 else petrol,k=3)
    hinge((s*72,14,0),62,13,s)
    plate((0,12,86),104,67,13,12,3,teal)
    text((0,14,94),'03' if s>0 else 'MTA',36,77)
    box((0,-32,85),(104,9,6),rust)
    lathe((0,0,0),-Y,[(51,49),(104,48),(124,35),(392,32),(400,39),(439,41)],steel)
    for i in range(4):ring((0,-70-i*12,0),Y,51,10,6,dark)
    for x in [-37,37]:
        tube((x,-129,0),(x,-416,0),11,nickel)
        tube((x,-142,0),(x,-288,0),15,copper if x*s>0 else dark)
    plate((0,-239,26),81,191,44,12,5,petrol,k=2)
    box((0,-248,49),(29,117,4),dark)
    for j in range(3):box((0,-282-j*11,52),(20,6,4),steel)
    hose([(s*x,y,z) for x,y,z in [(35,-98,-13),(69,-160,-40),(71,-259,-60),
          (55,-342,-56),(28,-412,-21)]],9,rubber)
    bone(key+'Forearm',key+'Arm',(0,-455,0))
    hinge((0,0,0),56,58,s)
    tube((0,-23,0),(0,-308,0),42,steel)
    hull((0,0,0),[(72,105,106,29,0,0),(87,131,123,34,0,0),
        (144,126,121,33,0,0),(281,96,102,29,0,0),(296,83,88,28,0,0)],
        enamel if s<0 else petrol,rx(90))
    ring((0,-109,0),Y,65,18,24,rust)
    plate((0,-205,56),71,112,12,10,2,teal,rx(4))
    for j in range(5):box((0,-175-j*14,64),(46,7,5),lamp if j==0 else void)
    ring((0,-288,0),Y,52,13,19,dark)
    ring((0,-299,0),Y,49,14,8,copper)
    bone(key+'Wrist',key+'Forearm',(0,-389,0))
    tube((0,30,0),(0,238,0),29,nickel)
    for x in [-34,34]:tube((x,19,0),(x,219,0),8,steel)
    lathe((0,0,0),Y,[(-37,28),(-24,48),(19,49),(30,43),(36,39)],dark)
    ring((0,16,0),Y,51,10,9,copper)
    plate((0,-31,0),123,51,77,13,4,rust)
    box((0,-31,39),(61,9,4),lamp)
    for direction,partkey in [(-1,'Inner'),(1,'Outer')]:
        bone(key+partkey,key+'Wrist',(direction*49,-41,0))
        p=direction
        tube((0,0,-42),(0,0,42),21,steel)
        bolt((0,0,42),11)
        # Stamped channel tapering to a replaceable hardened punch.
        profile=[(-13,0),(-9,-101),(-27,-153),(-43,-173),(-43,-191),
                 (-20,-187),(9,-152),(24,-102),(15,0)]
        if p<0: profile=profile[::-1]
        strip([[V((p*x,y,z)) for x,y in profile] for z in [-25,25]],steel)
        plate((p*7,-81,0),37,82,56,7,2,teal,rz(5*p))
        box((p*7,-85,29),(21,41,4),rust)
        for j in range(3):box((p*7,-97+j*12,32),(14,5,4),ink,rz(-24))
        box((-p*38,-180,0),(15,23,55),copper)
        for j in [-1,0,1]:box((-p*45,-181,j*17),(7,15,11),rim)

bone('Lead','Hip',(0,5,-136))
hose([(0,0,0),(0,-6,-67),(-8,-26,-114),(-12,-75,-154),(-8,-179,-209),
      (36,-400,-256),(42,-562,-299),(70,-732,-380),(82,-912,-446),
      (83,-1052,-509),(75,-1104,-565),(70,-1124,-653)],15,rubber,10)
for z in [-22,-42,-62]:ring((0,-4,z),Z,22,10,11,steel)
ring((33,-401,-256),Y,19,10,42,rust)
bone('Tail','Lead',(70,-1124,-653))
hose([(0,0,0),(-12,0,-101),(-68,0,-184),(-190,0,-269),
      (-224,0,-347),(-215,0,-412),(-148,0,-512),(-134,0,-572)],14,rubber,10)
lathe((-134,1,-559),-Z,[(0,17),(27,18),(29,14),(64,15)],steel,12)
for j in range(3):
    x=-134+(j-1)*8
    hose([(x,1,-613),(x,2,-636),(x+(j-1)*17,0,-670+j*9)],4,[rust,petrol,enamel][j])
    tube((x+(j-1)*16,0,-669+j*9),(x+(j-1)*24,0,-688+j*9),3,copper,7)
bpy.data.fonts.remove(font,do_unlink=True)

def material(c):
    if c in materials:return materials[c]
    rgb,tag=c
    m=bpy.data.materials.new(rgb+'_'+str(tag))
    if m.node_tree is None:m.use_nodes=True
    col=tuple((i/255)**2.2 for i in bytes.fromhex(rgb))+(1,)
    m.diffuse_color=col
    n=m.node_tree.nodes.get("Principled BSDF")
    n.inputs['Base Color'].default_value=col
    n.inputs['Metallic'].default_value=[.27,.15,.86,.02,.36,.12,.08,.84][tag]
    n.inputs['Roughness'].default_value=[.34,.24,.29,.69,.13,.18,.53,.28][tag]
    if tag in (1,5):
        n.inputs['Emission Color'].default_value=col
        n.inputs['Emission Strength'].default_value=2.2
    materials[c]=m
    return m

def link(name,data):
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    return obj

bodies={}
for key,(coords,faces,colors) in h.geom.items():
    me=bpy.data.meshes.new(key)
    me.from_pydata([V(v)*.001 for v in coords],[],faces)
    indices={}
    for c in dict.fromkeys(colors):
        indices[c]=len(indices)
        me.materials.append(material(c))
    for polygon,c in zip(me.polygons,colors):polygon.material_index=indices[c]
    if me.validate():raise RuntimeError('Invalid mesh '+key)
    me.update()
    me.calc_loop_triangles()
    if any(t.normal.length_squared<.99 for t in me.loop_triangles):
        raise RuntimeError('Zero area '+key)
    o=link(key,me)
    o.location=V(blender(origins[key]))*.001
    if parents[key]:o.parent=bodies[parents[key]]
    bodies[key]=o
print("Verified",len(bodies),"articulated meshes,",sum(len(o.data.loop_triangles) for o in bodies.values()),"triangles")

# A short inspection sequence on the mechanical hierarchy. In Unity these same
# axes are driven by actual travel, suspicion and the ticket validation event.
def pose(key,frame,angle=0,roll=0,dy=0):
    obj=bodies[key]
    obj.location=V(blender(origins[key]))*.001+V((0,0,.001*dy))
    obj.rotation_euler=(radians(angle),radians(-roll),0)
    obj.keyframe_insert('rotation_euler',frame=frame)
    obj.keyframe_insert('location',frame=frame)

from math import acos, degrees
knee=degrees(acos((1140-96)/1100))
for frame,reach,stamp in [(1,0,0),(21,0,0),(40,1,0),(53,1,0),(56,1,1),(60,1,0),(71,1,0),(89,0,0)]:
    pose('Head',frame,4+8*reach+5*stamp,3*(1-reach))
    pose('Punch',frame,dy=-14*stamp)
    pose('Drum',frame,180 if frame>=56 else 0)
    for s,key in [(-1,'Right'),(1,'Left')]:
        pose(key+'Thigh',frame,-knee)
        pose(key+'Shin',frame,2*knee)
        pose(key+'Boot',frame,-knee)
        pose(key+'Arm',frame,14-12*reach if s>0 else 18,6*s)
        pose(key+'Forearm',frame,-43-44*reach if s>0 else -33,-3*s)
        pose(key+'Wrist',frame,dy=-98*reach if s>0 else 0)
        pose(key+'Inner',frame,roll=-10*(1-stamp))
        pose(key+'Outer',frame,roll=10*(1-stamp))
scene.frame_start=1
scene.frame_end=89
scene.render.fps=24
scene.frame_set(1)
def aim(o,p):
    o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()

def area(name,p,power,w,hgt,color):
    lamp=bpy.data.lights.new(name,'AREA')
    lamp.shape='RECTANGLE'
    lamp.size=w
    lamp.size_y=hgt
    lamp.energy=power
    lamp.color=color
    obj=link(name,lamp)
    obj.location=p
    aim(obj,(0,0,1.25))

area('Ceiling',(-1.1,-2,3.6),207,1.2,.74,(.95,1,1))
area('Stripe',(1.9,-.85,1.6),85,.3,2.7,(.50,.87,1))
area('Cooling rack',(-1,1.2,2.6),210,.31,2.2,(.38,.68,1))
area('Service light',(1.28,.58,1.5),82,.7,2,(1,.57,.38))
scene.world=bpy.data.worlds.new('03 / Graphite')
if scene.world.node_tree is None:scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.023,.038,.051,1)
cam=link('Inspector',bpy.data.cameras.new('Inspector'))
cam.location=(1.58,-5.1,1.62)
cam.data.lens=74
cam.data.clip_start=.005
aim(cam,(0,.02,1.155))
scene.camera=cam
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.render.resolution_x=740
scene.render.resolution_y=1050
scene.render.resolution_percentage=100
scene.render.filepath='//../../Library/Conductor/Conductor.png'
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
for screen in bpy.data.screens:
    for a in screen.areas:
        if a.type=='VIEW_3D':
            sp=a.spaces.active
            sp.overlay.show_overlays=False
            sp.shading.color_type='MATERIAL'
            sp.region_3d.view_perspective='CAMERA'
            sp.region_3d.view_camera_zoom=4

# Store all rigid links and their pivots in one native Unity 2022.3 asset.
# Use the existing SG-05 layout to keep the byte-valued finish IDs intact.
def export_rig():
    paths=project/'Assets'
    ref=paths/'Art/Props/MetroHardware/SG05_StabilityNeedle.asset'
    template=ref.read_text(encoding='utf-8').split('--- !u!43 &4300000\n',1)[1]
    assert '  serializedVersion: 11\n' in template and 'offset: 24\n      format: 2' in template
    def guid(file):
        return re.search(r'^guid: (\w+)',Path(str(file)+'.meta').read_text(),re.M)[1]
    def vector(v):
        return '{x: %.9g, y: %.9g, z: %.9g}'%tuple(v)
    shader=guid(paths/'Art/Props/MetroHardware/Instrument.mat')
    script=guid(paths/'Scripts/Metro/ConductorModelRig.cs')
    asset=[
        '%YAML 1.1','%TAG !u! tag:unity3d.com,2011:','--- !u!114 &11400000','MonoBehaviour:',
        '  m_ObjectHideFlags: 0','  m_CorrespondingSourceObject: {fileID: 0}',
        '  m_PrefabInstance: {fileID: 0}','  m_PrefabAsset: {fileID: 0}',
        '  m_GameObject: {fileID: 0}','  m_Enabled: 1','  m_EditorHideFlags: 0',
        '  m_Script: {fileID: 11500000, guid: '+script+', type: 3}',
        '  m_Name: ConductorModelRig','  m_EditorClassIdentifier: ',
        '  finish: {fileID: 2100000, guid: '+shader+', type: 2}','  parts: ']
    meshes=[]
    # Mirror X when converting the front-on drawing to the character's own +Z.
    def xyz(v):return (-v.x,v.z,-v.y)
    keys=list(bodies)
    for i,key in enumerate(keys):
        me=bodies[key].data
        ident=4300000+i
        parent=keys.index(parents[key]) if parents[key] else -1
        pivot=V(blender(origins[key]))*.001
        asset.extend(['  - mesh: {fileID: '+str(ident)+'}',
                      '    parent: '+str(parent),'    pivot: '+vector(xyz(pivot))])
        verts={}
        indices=[]
        for tri in me.loop_triangles:
            rgb,tag=h.geom[key][2][tri.polygon_index]
            for j in tri.vertices:
                packed=struct.pack('<6f3sB',*xyz(me.vertices[j].co),*xyz(tri.normal),bytes.fromhex(rgb),tag)
                indices.append(verts.setdefault(packed,len(verts)))
        assert len(verts)<65535 and max(indices)==len(verts)-1
        data=b''.join(verts.keys())
        faces=struct.pack('<%dH'%len(indices),*indices)
        bounds=list(zip(*(xyz(v.co) for v in me.vertices)))
        values={'m_Name':'Conductor_'+key,'indexCount':len(indices),'vertexCount':len(verts),
                'm_VertexCount':len(verts),'m_DataSize':len(data),'_typelessdata':data.hex(),
                'm_IndexBuffer':faces.hex(),'m_IsReadable':0,
                'm_Center':vector((min(v)+max(v))*.5 for v in bounds),
                'm_Extent':vector((max(v)-min(v))*.5+.0001 for v in bounds)}
        mesh=template
        for field,value in values.items():
            mesh,n=re.subn(r'(?m)^( +'+field+r': ).*$',lambda m:m[1]+str(value),mesh)
            assert n==(2 if field in ('m_Center','m_Extent') else 1),field
        meshes.append('--- !u!43 &%d\n'%ident+mesh.rstrip('\n'))
    target=paths/'Resources/ConductorModelRig.asset'
    result=('\n'.join(asset+meshes)+'\n').encode('utf8')
    if not target.exists() or target.read_bytes()!=result:target.write_bytes(result)
    print("Wrote",target,"bytes",len(result))
if '--export' in sys.argv:export_rig()

if '--export' in sys.argv:
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Conductor.blend'),compress=True)
if '--punch' in sys.argv:scene.frame_set(56)
scene.render.filepath=str(out/('Punch.png' if '--punch' in sys.argv else 'Conductor.png'))
bpy.ops.render.render(scene=scene.name,write_still=True)
