"""Build the Metro interchange. Coordinates in station metres (x, z, height)."""
import json, math,struct
from math import radians,degrees,sqrt,ceil
from pathlib import Path
from math import sin,cos,pi,hypot,atan2
from struct import pack,unpack
import bpy,bmesh

folder=Path(__file__).resolve().parent
root=folder.parents[1]
out=root/'Library/MetroSurface'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0

# Source file uses (right, forward, up). Swap Y/Z and reverse the winding in Unity.
def write_mesh(m,key,groups,scale=1.0):
    m.calc_loop_triangles()
    with (out/(key+'.mesh')).open('wb') as f:
        f.write(pack('<ii',len(m.loop_triangles),groups))
        stream=m.uv_layers.active.data
        for tr in m.loop_triangles:
            f.write(pack('<i',tr.material_index))
            for k in reversed(tr.loops):
                v=m.vertices[m.loops[k].vertex_index].co*scale
                n=m.corner_normals[k].vector
                f.write(pack('<8f',v.x,v.z,v.y,n.x,n.z,n.y,*stream[k].uv))
    print(key,len(m.loop_triangles))


# Clip only the two western wall bays. Preserve the original tunnel's UVs and normals.
for k,zc in enumerate([98,110]):
    raw=(out/f'wall{k}.raw').read_bytes()
    rows=list(struct.iter_unpack('<8f',raw[4:]))
    tris=[]
    def keep(poly):
        for j in range(1,len(poly)-1):tris.append([poly[0],poly[j],poly[j+1]])
    for i in range(0,len(rows),3):
        poly=rows[i:i+3]
        if any(abs(v[0]+57.53)>.04 for v in poly):
            keep(poly)
            continue
        for axis,limit,sign in [(2,zc-1.85,1),(2,zc+1.85,-1),(1,97.55,-1)]:
            outside=[];inside=[]
            for j,a in enumerate(poly):
                b=poly[j-1]
                pa=(a[axis]-limit)*sign;pb=(b[axis]-limit)*sign
                if (pa>=0)!=(pb>=0):
                    cut=tuple(x+(y-x)*pa/(pa-pb) for x,y in zip(a,b))
                    outside.append(cut);inside.append(cut)
                (inside if pa>=0 else outside).append(a)
            keep(outside);poly=inside
    with (out/f'HallShell{k}.mesh').open('wb') as f:
        f.write(pack('<ii',len(tris),1))
        for tri in tris:
            f.write(pack('<i',0))
            for v in tri:f.write(pack('<8f',*v))

atlas=bpy.data.materials.new("Metro enamel")
atlas.use_nodes=True
bsdf=atlas.node_tree.nodes.get("Principled BSDF")
for fn,slot in [('HallTiles','Base Color'),('HallLight','Emission Color')]:
    node=atlas.node_tree.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(root/'Assets/Art/Props/MetroSurface'/(fn+'.png')))
    node.location=(-440,250 if fn=='HallTiles' else -120)
    atlas.node_tree.links.new(node.outputs['Color'],bsdf.inputs[slot])
bsdf.inputs['Emission Strength'].default_value=.6
verts=[]; faces=[]; maps=[]


glass=bpy.data.materials.new('Blue wired glass')
glass.diffuse_color=(.12,.28,.32,.24)
parts=[];boxes=[];lamps=[]
Y=99.03
U=9.79
def collider(x,z,y,w,d,h,a=0,r=0):
    boxes.append(dict(x=x,y=Y+y,z=z,w=w,h=h,d=d,a=a,r=r))
def lamp(x,z,y,reach,intensity,color='A1EBEF',group=5):
    lamps.append(dict(x=x,y=Y+y,z=z,reach=reach,intensity=intensity,color=color,group=group))
def quad(coords,idx):
    i=len(verts)
    verts.extend([(x,z,h) for x,h,z in coords])
    faces.append((i,i+1,i+2,i+3))
    if idx<24:u,v,w,h=idx%8*128,idx//8*128,128,128
    elif idx<32:u,v,w,h=idx%4*256,384+(idx-24)//4*128,256,128
    else:u,v,w,h=idx%4*256,640,256,256
    l=u+2;r=u+w-2;t=v+2;b=v+h-2
    # Keep thin edge pixels inside their own atlas cell during multisampling.
    if idx<24 and (idx not in (12,13,14,15,16,19) or min(math.dist(coords[0],coords[1]),math.dist(coords[0],coords[3]))<.32):
        l=u+60;r=u+68;t=v+60;b=v+68
    maps.append([(x/1024,1-y/1024) for x,y in ((l,b),(r,b),(r,t),(l,t))])
def box(x,z,y,w,d,h,p,a=0,solid=False,r=0,front=None,top=None):
    ca,sa=cos(radians(a)),sin(radians(a))
    cr,sr=cos(radians(r)),sin(radians(r))
    pts=[]
    for sz in (-.5,.5):
        for sx,sy in [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]:
            u=sx*w*cr-sy*h*sr
            pts.append((x+u*ca+sz*d*sa,y+h*.5+sx*w*sr+sy*h*cr,z+sz*d*ca-u*sa))
    for j,ix in enumerate([(0,1,2,3),(5,4,7,6),(4,0,3,7),(1,5,6,2),(3,2,6,7),(4,5,1,0)]):
        quad([pts[i] for i in ix],front if j==0 and front!=None else top if j==4 and top!=None else p)
    if solid:collider(x,z,y+h*.5,w,d,h,a,r)
def span(x,z,x2,z2,y,d,h,p,solid=False,face=None):
    box((x+x2)/2,(z+z2)/2,y,hypot(x2-x,z2-z),d,h,p,-degrees(atan2(z2-z,x2-x)),solid,front=face)
def face(x,z,y,w,h,p,a=0):
    box(x,z,y,w,.055,h,0,a,front=p)
def finish(name,group=5,origin=(0,0,0),typ='metal'):
    x,y,z=origin
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(a-x,b-z,c-y) for a,b,c in verts],[],faces)
    uv=mesh.uv_layers.new()
    for poly,coords in zip(mesh.polygons,maps):
        for j,xy in zip(poly.loop_indices,coords):uv.data[j].uv=xy
    mesh.materials.append(glass if typ=='glass' else atlas)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=(x,z,Y+y-99.03)
    write_mesh(mesh,'Hall_'+name,1)
    parts.append(dict(key=name,group=group,x=x,y=Y+y,z=z,kind=typ))
    verts.clear();faces.clear();maps.clear()
def deck(x1,x2,z1,z2,y,p=12,th=.33):
    collider((x1+x2)/2,(z1+z2)/2,y-th/2,x2-x1,z2-z1,th)
    nx=ceil((x2-x1)/2.65);nz=ceil((z2-z1)/2.65)
    w=(x2-x1)/nx;d=(z2-z1)/nz
    for i in range(nx):
        for j in range(nz):box(x1+(i+.5)*w,z1+(j+.5)*d,y-th,w,d,th,p)
def wall(x,z,x2,z2,y,h,p=14,solid=True,*,under_slab=0.0):
    # The collision proxy has no visible end caps. Keep its full height even
    # where the cladding terminates inside the next floor's 330 mm slab.
    length=hypot(x2-x,z2-z)
    yaw=-degrees(atan2(z2-z,x2-x))
    if solid:collider((x+x2)/2,(z+z2)/2,y+h/2,length,.23,h,yaw)
    h-=under_slab
    n=ceil(h/3.15);m=ceil(length/3.3)
    # One ceramic return per jamb. The tile ends sit inside both cover strips,
    # never flush with the top of the coping or the bottom of the skirting.
    for i in range(m):
        a=i/m;b=(i+1)/m
        for j in range(n):
            lo=h*j/n+(.016 if j==0 else 0)
            hi=h*(j+1)/n-(.016 if j==n-1 else 0)
            span(x+a*(x2-x),z+a*(z2-z),x+b*(x2-x),z+b*(z2-z),y+lo,.25,hi-lo,p if j<2 else 15)
    # At perpendicular junctions the long rail overlaps the return.
    lip=.008 if abs(x2-x)>abs(z2-z) else 0.
    for v,t,q in [(0,.27,0),(1.05,.12,4),(h-.24,.24,1)]:
        box((x+x2)/2,(z+z2)/2,y+v-lip,length-.028,.296,t+2*lip,q,yaw)

# A standing post can be shared by adjoining handrails and by window sections.
post_centres=set()
def first_post(kind,x,z,y):
    point=(kind,round(x,4),round(z,4),round(y,4))
    if any(k==kind and abs(y-h)<.01 and hypot(a-x,b-z)<.075
           for k,a,b,h in post_centres):return False
    post_centres.add(point)
    return True

def rail(x,z,X,Z,y):
    collider((x+X)*.5,(z+Z)*.5,y+.61,hypot(z-Z,x-X),.085,1.22,-degrees(atan2(Z-z,X-x)))
    # Hold the rail in front of the dispatch sill, without moving the barrier.
    if z==Z==119.96:z=Z=120.0
    along=hypot(Z-z,X-x)
    yaw=-degrees(atan2(Z-z,X-x))
    # Recess the ends into the joinery, including the angled gallery returns.
    box((x+X)/2,(z+Z)/2,y-.19,along-.16,.18,.29,1,yaw)
    for dy,w,p in [(.16,.056,2),(.55,.054,2),(1.092,.08,3)]:
        box((x+X)/2,(z+Z)/2,y+dy,along-.068,w,w,p,yaw)
    n=ceil(hypot(z-Z,x-X)/1.7)
    for j in range(n+1):
        a=j/n;xx=x+a*(X-x);zz=z+a*(Z-z)
        if j in (0,n) and first_post('shoe',xx,zz,y):
            box(xx,zz,y-.20,.231,.231,.324,1)
        if not first_post('rail',xx,zz,y):continue
        box(xx,zz,y,.084,.084,1.14,2)
        box(xx,zz,y+1.06,.118,.118,.12,6)
# One tactile turning pad owns each corner, even at a three-way junction.
turns={(-24.1,129.53),(-24.1,135.51),(-24.1,121.62),(-20.32,118.38),
       (-20.32,114.17),(-4.58,114.17),(-64.61,98),(-64.61,110)}
def strip(x,z,X,Z,y,p=6):
    a=atan2(Z-z,X-x)
    dx,dz=cos(a),sin(a)
    cut=.26 if x!=X and z!=Z else .20
    for u,v in ((x,z),(X,Z)):
        if (u,v) not in turns or not first_post('pad',u,v,Y+y):continue
        box(u,v,y+.007,.445,.445,.031,p)
        if (u,v)!=(-24.1,129.53):
            for i in (-.127,0,.127):
                for j in (-.127,0,.127):
                    box(u+i,v+j,y+.038,.065,.065,.014,7)
    if (x,z) in turns:x+=dx*cut;z+=dz*cut
    if (X,Z) in turns:X-=dx*cut;Z-=dz*cut
    span(x,z,X,Z,y+.012,.32,.015,p)
    for dy in [-.088,0,.088]:
        ox,oz=dz*dy,-dx*dy
        span(x+ox+dx*.024,z+oz+dz*.024,X+ox-dx*.024,Z+oz-dz*.024,y+.028,.034,.012,7)
def tube(x,z,y,w=2.4,a=0,p=8):
    box(x,z,y,w+.22,.44,.16,0,a)
    box(x,z,y-.077,w,.24,.078,p,a)
    for k in (-1,1):box(x+k*cos(radians(a))*w*.41,z-k*sin(radians(a))*w*.41,y-.09,.052,.27,.1,2,a)
def column(x,z,y,h):
    box(x,z,y,.64,.64,h,1,solid=True)
    for u in [-.32,.32]:
        box(x+u,z,y,.097,.75,h,0)
    for dy in [.14,1.5,h-.94]:
        box(x,z,y+dy,.8,.82,.17,2)
        box(x,z,y+dy+.09,.82,.84,.055,6)
def cabinet(x,z,y,a=0,w=1.05):
    box(x,z,y,w,.67,2.28,1,a,True)
    def panel(u,v,h,w,p):
        ang=radians(a)
        t=.351 if p==18 else .39
        box(x+u*cos(ang)-t*sin(ang),z-u*sin(ang)-t*cos(ang),y+v,w,.055,h,p,a)
    panel(0,1.17,.76,w*.83,18)
    for i in (-1,0,1):
        panel(w*i*.214,1.43,.228,.128,17)
        panel(w*i*.214,1.26,.07,.081,7 if i else 8)
    for k in range(5):panel(0,.27+.124*k,.051,w*.68,0)
    panel(0,2.03,.026,w*.87,6)
def flight(x1,x2,z,y,dy,w,p):
    n=24;length=abs(x2-x1);s=1 if x2>x1 else -1
    ang=degrees(atan2(dy,x2-x1)) if s==1 else -degrees(atan2(dy,length))
    L=hypot(length,dy);mid=(x1+x2)/2
    collider(mid,z,y+dy*.5-.103,length/cos(radians(ang))+.07,w,.183,0,ang)
    for j in range(n):
        x=x1+(j+.5)*(x2-x1)/n
        yy=y+dy*(j+1)/n
        box(x,z,yy-.258,length/n,w-.016,.258,12)
        box(x-s*length/n*.435,z,yy,.038,w,.012,3)
        for edge in [-1,1]:box(x-s*length/n*.507,z+edge*(w*.5-.28),yy-.089,.022,.236,.046,p)
    box(mid,z,y+dy*.5-.49,L,w-.048,.25,1,r=ang)
    for k in [-1,1]:
        zz=z+k*w*.5
        box(mid,zz,y+dy*.5-.38,L+.11,.165,.43,1,r=ang)
        for dh in [.46,1.09]:box(mid,zz,y+dy*.5+dh,L+.07,.091,.069,3,r=ang)
        collider(mid,zz,y+dy*.5+.52,L+.05,.11,1.35,0,ang)
        for i in range(7):
            xx=x1+(x2-x1)*i/6
            if not first_post('rail',xx,zz,y+dy*i/6):continue
            box(xx,zz,y+dy*i/6-.19,.085,.085,1.34,2)
            box(xx,zz,y+dy*i/6+1.022,.128,.128,.105,6)
# Entry, concourse and its sealed outer envelope.
deck(-27.67,.9,106.4,140.6,0)
wall(-27.56,106.3,-27.56,127,0,17)
wall(-27.56,132,-27.56,140.6,0,17)
wall(-27.56,127,-27.56,132,5.62,11.38)
wall(-27.56,106.42,.98,106.42,0,17)
wall(.92,106.42,.92,140.63,0,17)
wall(-27.56,140.63,.92,140.63,0,9.73)
wall(-27.56,140.63,-10.08,140.63,U,7.4)
wall(-3.38,140.63,.92,140.63,U,7.4)
wall(-10.08,140.63,-3.38,140.63,U+4.8,2.6)
box(-13.3,123.5,17,28.8,34.4,.3,13)
for z in (126.91,132.08):
    box(-27.22,z,0,.72,.46,16.95,1)
    box(-26.84,z,0,.14,.52,16.68,2)
    for yy in (1.36,5.65,9.66,13.67):box(-27.22,z,yy,.96,.66,.14,6)
box(-27.25,129.5,5.57,.8,5.46,.5,1)
box(-26.83,129.54,5.55,.09,4.32,.084,8)
face(-26.84,129.5,6.43,2.58,1.29,29,-90)
# Cladding, benches and ventilation grilles.
for z in (110.1,119.37,124.31,136.8):
    for j in range(9):
        box(-27.3,z,6.7+j*.12,.19,2.25,.076,2)
for x in [-17.2,-9.8,-3.62]:
    for i in range(3):box(x+.19*i,116.36,0,.12,.18,9.62,2 if i<2 else 4)
    for yy in (1.23,3.16,6.63):box(x+.19,116.36,yy,.74,.22,.111,0)
for x in (-13.6,-11.81):
    box(x,116.56,.45,1.76,.59,.12,16,solid=True)
    box(x,116.31,.6,1.75,.092,.49,4)
    for dx in [-.71,.71]:box(x+dx,116.51,0,.088,.45,.46,1)
for z in (124.52,131.47,136.14):
    box(-26.66,z,2.88,.22,1.61,.11,8)
# Keep the pendant and its hangers beside the platform sign, out of the B sightline.
for x,z,h in [(-25,132.08,6.81),(-14,132,14.7),(-12,120.71,13.3)]:
    tube(x,z,h,2.45)
    for dx in [-.92,.92]:box(x+dx,z,h+.11,.035,.046,16.14-h,2)
lamp(-22.31,135,4.12,7,1.98,'68E7DF')
lamp(-26,126,3.32,6,1.55,'6EE8DF')
lamp(-10.33,131,13.52,8,1.74,'78D9D3',2)
lamp(-15.35,119.23,12.95,8.8,1.21,'E35E50',2)
lamp(-20.8,126.2,3.16,7.1,1.72,'82E8E3')
lamp(-19.42,118.13,3,7,1.47,'F59E73')
for x in [-26.8,-20.2,-13.6,-7.15,-.6]:
    box(x,123.5,16.34,.5,34,.79,0)
    for z in [110,123,136]:tube(x,z,16.3,3.8,90)
for z in [113.4,120,127.5,135]:
    box(-13.3,z,15.66,28.26,.48,.71,1)
    for j in range(4):box(-13.32,z+.48+j*.22,15.73,28.23,.14,.145,2 if j!=2 else 4)
for x,z in [(-26.97,133.42),(-26.97,123.8),(-26.97,113.5),(-7.24,130.85),(-7.3,119.45),(-13.7,140.1),(-22,140.1),(-2.44,130.84),(-2.44,119.45)]:column(x,z,0,16.36)
for x in [-25,-18,-11]:
    tube(x,140.28,7.1)
    tube(x,106.79,5)
for z in [110,124,136]:
    tube(.52,z,5,2.3,90)
for j in range(3):cabinet(-11-j*1.13,139.99,0)
for j in range(3):cabinet(.4,127+j*1.15,0,90)
# The yellow line has two physical destinations and tactile studs at the fork.
strip(-27.49,129.53,-24.1,129.53,0)
strip(-24.1,129.53,-24.1,135.51,0)
strip(-24.1,135.51,-22.54,135.51,0)
strip(-24.1,129.53,-24.1,121.62,0)
strip(-24.1,121.62,-20.32,118.38,0)
strip(-20.32,118.38,-20.32,114.17,0)
strip(-20.32,114.17,-4.58,114.17,0)
strip(-4.58,114.17,-4.58,110.11,0)
for i in range(5):
    for j in range(5):box(-24.38+i*.14,129.25+j*.14,.038,.091,.091,.023,7)
lamp(-24.1,129.25,4.9,10,2.35)
lamp(-16.1,135.2,8.25,10,2.12)
lamp(-13,123,6.6,12,1.63,'8FD5D4')
lamp(-21.5,119.25,3.8,8,1.75,'F1C889')
lamp(-4.4,126.3,4.6,10,1.54)
# Number enamel and junction details on the public side.
face(-21.3,140.29,2.49,1.63,.814,25)
for z in (134.8,137.53):
    for j in range(3):box(-27.29,z+j*.166,.16,.135,.132,6.7,4 if j==0 else 2)
for dy in [3,6,9.3,13]:
    box(-16.24,140.35,dy,21.63,.21,.17,1)
for i in range(6):
    box(-25.47+i*.461,140.33,.256,.43,.46,1.87,4 if i%2 else 1)
    box(-25.47+i*.461,140.075,1.61,.246,.035,.137,3)
for x,z in [(-21.94,129.43),(-20.66,130.24)]:
    box(x,z,0,.85,.55,.5,1,31)
    collider(x,z,.31,.885,.57,.62,31)
    box(x,z,.5,.885,.57,.12,2,31)
    box(x,z,.61,.18,.59,.017,6,31)
lamp(-24.02,138.45,3.41,8,1.43,'90E7F1')
finish('Concourse')
# A and B: two 48 riser stairs; continuous walkable ramps under the treads.
flight(-22.6,-15.5,135.51,0,U/2,3.67,8)
deck(-15.5,-13.86,133.675,137.345,U/2)
for z in (133.675,137.345):rail(-15.5,z,-13.86,z,U/2)
flight(-13.86,-6.76,135.51,U/2,U/2,3.67,8)
for x,z in [(-14.6,134.07),(-14.6,137.02)]:column(x,z,0,U/2-.28)
face(-18.6,140.39,3.51,2.2,1.1,25)
# Box in the low clearance under the first flights.
for x,z,w in [(-19.95,135.51,5.02),(-8.77,110,5.02)]:
    box(x,z,.0,w+.024,3.6,.35,1)
    # Keep the wedge clear of the walking plane, even at its thin end.
    s=1 if x<-14 else -1
    for j in range(7):
        height=(.32+j*.57)*.68-.045
        collider(x+s*(-2.14+j*.57),z,height*.5,.566,3.52,height)
    for i in range(10):
        box(x+(.5+i)*w/10-w*.5,z,0,w/10,3.5,.31+i*.32 if x<-14 else 3.2-i*.32,4)
flight(-6.1,-13.2,110,0,U/2,3.28,7)
deck(-14.84,-13.2,108.36,111.64,U/2)
for z in (108.36,111.64):rail(-14.84,z,-13.2,z,U/2)
flight(-14.84,-21.94,110,U/2,U/2,3.28,7)
for z in [108.71,111.27]:column(-14,z,0,U/2-.31)
tube(-8.4,106.98,5.6,3.15)
lamp(-10.4,109.75,6.97,10,2.1,'EFB274',2)
lamp(-19.35,110,11.8,9,1.86,'FEBA8B',2)
finish('Switchbacks')
# South entrance under dispatch. The rails and motor never move with the shutter.
# The gallery is the only visible walking surface across the dispatch doors.
wall(-27.6,116,-21.92,116,0,U,under_slab=.08)
wall(-18.72,116,.83,116,0,U,under_slab=.08)
wall(-21.92,116,-18.72,116,3.35,U-3.35,under_slab=.08)
for x in [-22,-18.64]:
    box(x,116,0,.25,.63,3.5,2,solid=True)
    for i in range(6):box(x,116.34,.56+i*.255,.239,.048,.106,6,r=30)
box(-20.32,116,3.41,3.96,.86,.54,1)
face(-20.32,116.48,3.53,1.53,.72,27,180)
# Tuck the red downlight under the lintel so the subtitle clears its lip.
tube(-20.32,116.334,3.25,1.12,0,10)
tube(-20.32,115.4,3.42,1.6)
lamp(-20.32,116.88,2.93,4.84,1.12,'FF3324',2)
lamp(-18.51,113.62,3.36,7,1.33,'FFA773',2)
for x in [-22,-14,-6]:tube(x,115.54,3.76,2.3)
finish('SouthPortal',2)
box(-20.32,116,.02,3.25,.159,3.4,1)
for j in range(16):box(-20.32,116,.07+j*.207,3.14,.217,.16,2 if j%4==0 else 1)
box(-20.32,116,.14,3.18,.228,.095,7)
finish('RollingShutter',2,(-20.32,0,116),'door')
# Ticket office. The booth projects into the sightline at an angle.
panes=[]
def window(x,z,X,Z,y,h=3.82,desk=1.12):
    dist=hypot(X-x,Z-z);n=ceil(dist/1.98)
    span(x,z,X,Z,y,.32,desk,4,True)
    yaw=-degrees(atan2(Z-z,X-x))
    # At corners let the return sit inside the full-width rail. Both horizontal
    # faces of the corner then belong to a single window section.
    lap=.009 if ((X!=x and Z!=z) or (X==x and y>0)) else 0.
    def moulding(base,depth,height,finish,reveal):
        box((x+X)/2,(z+Z)/2,base-lap,dist-2*reveal,depth,height+2*lap,finish,yaw)
    moulding(y+desk-.14,.43,.13,1,.012)
    moulding(y+desk,.57,.081,3,.009)
    moulding(y+h-.59,.5,.59,1,0)
    moulding(y+h-.084,.61,.145,2,.012)
    moulding(y+h-.56,.52,.061,5,.024)
    for j in range(n+1):
        u=x+(X-x)*j/n;v=z+(Z-z)*j/n
        if first_post('window',u,v,y):
            box(u,v,y,.121,.121,h-.035,0)
    panes.append((x,z,X,Z,y+desk+.08,h-.67-desk))
    collider((x+X)/2,(z+Z)/2,y+(desk+h)/2,dist,.145,h-desk,-degrees(atan2(Z-z,X-x)))
window(-19,123,-19,128,0)
window(-19,128,-13,131,0)
window(-19,123,-12,119.55,0)
window(-12,119.55,-9,119.55,0)
window(-13,131,-9,131,0)
wall(-9,119.55,-9,131,0,3.8)
# Chamfered rooftop panels. Angled cornice follows the glass frontage.
for i in range(60):
    x=-19+(i+.5)/6
    z1=max(119.5,123-(x+19)*.493);z2=min(131,128+(x+19)*.5)
    inset=.018 if i==59 else 0
    box(x-inset*.5,(z1+z2)*.5,3.748,1/6-inset,z2-z1,.167,1)
for x,z in [(-14,126.3),(-11,122)]:
    box(x,z,3.915,2.1,1.51,.78,2)
    for j in range(7):box(x-1.07,z,4.04+j*.078,.06,1.32,.043,0)
for x in [-12,-15,-17.5]:
    tube(x,125.5,3.61,2.35,90,9)
for z in [122.4,124,125.6,127.2]:cabinet(-9.64,z,0,90)
for z in [124,126.63]:
    box(-17.11,z,0,.47,1.4,.84,0)
    box(-17.11,z,.84,1.2,2.5,.089,16)
    box(-17.24,z,1.03,.66,.96,.75,2)
    box(-17.58,z,1.135,.036,.74,.47,5)
    box(-17.65,z,1.244,.08,.55,.081,8)
lamp(-16.4,125.95,2.8,7.2,2.07,'FFE4AF')
tube(-19.27,125.5,3.25,3.6,90)
# Mount the back of the enamel on the front of the light housing (half depth .22).
face(-19.27-.22-.0275,125.36,3.28,1.59,.785,24,90)
# A service tray and the ticket.
box(-19.49,126.23,.873,.84,1.39,.11,2,solid=True)
box(-19.52,126.23,.986,.66,1.18,.033,0)
column(-19,128,0,15.7)
for j in range(10):box(-19.39,127.67+.073*j,.17,.1,.026,3.72,2)
for y in [.38,3.89,6.73]:box(-19,128,y,1.13,1.13,.16,2)
box(-19,128,4.13,1.26,2.38,2.41,0)
face(-19.676,128,4.21,2.24,2.24,32,90)
face(-18.324,128,4.21,2.24,2.24,32,-90)
tube(-19.68,128,6.59,1.67,90)
box(-19,128,3.62,.732,.721,.69,1)
# Steel post box on the public side.
box(-18.21,128.96,0,.72,.53,1.39,11,-27,True)
box(-18.21,128.96,1.37,.79,.58,.079,22,-27)
box(-18.36,129.22,1.08,.482,.069,.106,18,-27)
finish('StationOffice')
for direction in [-1,1]:
    x=-19+.718*direction
    box(x,127.60,5.303,.058,.793,.054,18)
    # short hand and the central boss
    box(x,128.184,5.254,.056,.059,.52,18,r=45,a=90)
    box(x,128,5.27,.083,.12,.12,11)
finish('ClockHands',5,(-19,5.33,128),'hands')
# Fleeting attendant in the ticket window.
box(-17.95,124.23,.65,.42,.54,.93,18)
box(-17.95,124.23,1.59,.35,.37,.41,18)
box(-18.035,124.23,1.935,.565,.449,.095,0)
for k in [-1,1]:
    box(-18.03,124.23+k*.32,.92,.26,.154,.632,18)
    box(-18.133,124.23+k*.092,1.811,.028,.051,.023,8)
finish('AfterShift',5,(-17.95,0,124.23),'figure')
# Upper eastern hall, clipped-corner rail line and outside inspection bypass.
deck(-6.76,.83,107,141.49,U,13)
deck(-10.34,-6.76,137.36,141.49,U,13)
deck(-10.34,-6.76,120,133.66,U,13)
deck(-24.86,-6.76,111.68,120,U,13)
deck(-24.86,-21.94,107.45,111.68,U,13)
for x,z,X,Z in [(-6.76,137.36,-10.34,137.36),(-10.34,137.36,-10.34,140.8),
    (-6.76,133.665,-8.8,133.665),(-8.8,133.665,-10.31,132.15),(-10.31,132.15,-10.31,122.1),
    (-10.31,122.1,-12.42,119.96),(-12.42,119.96,-24.8,119.96),(-24.8,120,-24.8,107.45),
    (-24.8,107.46,-21.94,107.46),(-21.94,107.46,-21.94,108.36),(-21.94,111.65,-6.76,111.7),
    (-6.76,111.68,-6.76,107),(-6.76,107,.7,107)]:rail(x,z,X,Z,U)
# The diagonal return at the inside corner must have real floor under it.
deck(-12.52,-10.34,120,122.14,U,13)
for z in (125.2,133.86,114.4):tube(-5.94,z,14.39,3.74,90)
for z in [126.8,131.6,136.3]:lamp(-5.4,z,U+3.3,8.4,1.28,'7EE6ED',2)
for i in range(22):box(-8.98,121+i*.51,U+.018,.093,.312,.012,17)
for i in range(15):box(-13.94+i*.54,118.67,U+.018,.33,.086,.012,17)
# Cut-through behind cabinets. Open ends and two sightlines to the public gallery.
for z,Z in [(113.85,120.08),(122.35,130.65),(133,137.62)]:
    wall(-2.68,z,-2.68,Z,U,4.65,15)
    tube(-1.12,(z+Z)*.5,U+3.17,2.6,90)
    box(-1,(z+Z)*.5,U+3.5,3.48,Z-z-.04,.17,1)
for z in (116.5,124,125.2,126.4,127.6,135,136.2):cabinet(-3.21,z,U,90)
for z in (119,129,137):lamp(-1.15,z,U+2.7,5.7,1.19,'95DADC',2)
tube(-11,116.9,U+3.65,3.16)
lamp(-11.43,117.84,U+3.57,9.55,1.67,'9BDBEE',2)
for x in (-12.84,-16.1,-18.68,-22.15):
    box(x,118.04,U-.77,.32,4.71,.52,1)
# One continuous cross-member under the four beams, with no nested sections.
box(-17.495,118.29,7.08,.22,14.1,.21,2,90,r=-38)
# Open gallery, two survey cabinets and tread strips along the overlook.
for j in range(3):cabinet(-5.46,124.52+j*1.12,U,90)
for z in [122.9,128.5,131.5]:
    for j in range(11):box(-7.83,z+.063*j,U+.009,.93,.036,.014,0)
for j in range(3):
    box(-6.4+j*.17,126,U+4.21,.125,23,.116,2 if j else 4)
    box(-14.76,116.25+j*.17,U+4.21,16,.125,.116,2 if j else 4)
for z in (122.65,129.6,136.53):
    box(-6.84,z,U+4.52,7.59,.285,.38,0)
    for x in (-9.6,-5,-3.2):box(x,z,U+4.86,.21,.21,2.64,1)
face(-6.04,125.57,U+2.36,1.68,.84,29,90)
face(-8.97,140.4,U+3.26,1.82,.91,25,180)
lamp(-8.55,126.71,U+2.95,7.23,1.64,'89F1ED',2)
finish('Gallery',2)
# Red dispatch room, face toward the clock, one door east, one west.
window(-22.2,119.82,-14.54,119.82,U,3.75,1.07)
window(-14.54,119.82,-14.54,117.67,U,3.75,1.07)
# Terminate the tiles behind a folded steel return. The opening and its
# collider stay at their nominal width, including the desk-side window post.
def dispatch_side(x,za,zb,edge):
    collider(x,(za+zb)/2,U+1.87,zb-za,.23,3.74,-90.)
    wall(x,za+(.061 if edge<0 else 0),x,zb-(.061 if edge>0 else 0),U,3.74,solid=False)
    end=zb if edge>0 else za
    # One continuous face across the opening. Narrow lips on this face
    # alias at a shallow angle. Put the folds on the two wall sides instead.
    box(x,end-edge*.052,U-.012,.315,.104,3.723,0)
    for side in (-1,1):
        box(x+side*.157,end-edge*.081,U+.018,.017,.040,2.775,1)
    box(x,end-edge*.071,U-.004,.337,.119,.252,0)
for x in [-14.54,-22.2]:
    dispatch_side(x,111.75,115.37,1)
    if x<-20:dispatch_side(x,117.7,119.82,-1)
    span(x,115.332,x,117.738,U+2.79,.302,.94,1)
    tube(x,116.52,U+2.74,1.63,90,10)
wall(-22.2,111.78,-14.54,111.78,U,3.72)
box(-18.34,115.74,U+3.73,8.39,8.59,.37,1)
box(-18.34,119.98,U+.15,7.96,.095,.101,6)
for x in (-16.43,-20.32):
    tube(x,117.6,U+3.54,2.47,0,10)
    lamp(x,117.65,U+2.9,6.44,2.35,'FF3936',2)
for i in range(4):cabinet(-21.46+i*1.1,112.37,U,180)
face(-16.15,111.97,U+1.68,1.82,.91,26,180)
box(-18.23,118.41,U,4.76,.91,.926,0,solid=True)
box(-18.23,118.37,U+.926,4.99,1.29,.094,16)
for x in (-19.83,-18.66):
    box(x,118.53,U+1.03,1.01,.64,.796,2)
    box(x,118.182,U+1.135,.892,.075,.582,0)
    box(x,118.129,U+1.172,.76,.038,.478,4)
    for j in range(7):box(x,118.102,U+1.22+j*.055,.465+.157*cos(j),.022,.017,5 if j!=3 else 8)
    box(x,117.97,U+1.033,.82,.316,.051,3)
face(-22.4,113.75,U+1.9,1.74,.87,29,90)
face(-14.376,114.24,U+1.67,1.54,.77,26,-90)
# Equipment cabinet label and practical room lights visible over the atrium.
for x in (-16.32,-20.35):
    tube(x,120.13,U+2.98,1.48,0,10)
    box(x,120.09,U+.53,1.86,.093,.238,1)
    for i in range(8):box(x-.72+.206*i,120.17,U+.58,.121,.069,.116,6)
lamp(-16.98,119.09,U+2.26,6.1,1.45,'FF4C46',2)
lamp(-23.56,112.56,U+2.84,6.93,1.74,'FFC491',2)
finish('Dispatch',2)
for x,z,X,Z,y,h in panes:span(x,z,X,Z,y,.018,h,4)
finish('Screens',2,typ='glass')
# Security grate blocks access to the downward staircase until upstream closes.
for j in range(17):box(-21.96,108.41+j*.206,U,.119,.053,3.07,1)
for dy in (.07,1.06,2.92):box(-21.96,110,U+dy,.148,3.42,.106,6)
finish('StairLock',2,(-21.96,U,110),'door')
# Recessed pump room along west tunnel. Through-route around equipment island.
Y=94.03
deck(-66.46,-57.51,95,113,0,13)
wall(-66.52,95,-66.52,113,0,4.38)
wall(-66.52,95,-57.59,95,0,4.38)
wall(-66.52,113,-57.59,113,0,4.38)
box(-62,104,4.31,9,18,.29,0)
for z in [98,110]:
    for s in (-1,1):
        box(-57.46,z+s*1.84,0,.51,.265,3.6,1,solid=True)
        for j in range(4):box(-57.46,z+s*1.84,1.13+j*.284,.523,.282,.102,6)
    box(-57.49,z,3.4,.52,3.95,.633,1,solid=True)
    face(-57.22+.22+.0275,z,3.37,1.49,.747,28,-90)
    tube(-57.22,z,3.27,2.4,90)
    lamp(-58.03,z,2.7,6.74,2.02,'83EDF4',3)
    tube(-62,z,3.65,3.95,90)
    lamp(-62,z,3.34,7.8,1.86,'F9CB95',3)
wall(-60.7,101.14,-61.63,106.58,0,4.31,15)
wall(-61.63,106.58,-63.46,106.58,0,4.31)
for j in range(4):cabinet(-61.86-j*.17,101.8+j*1.12,0,77)
for j in range(5):
    box(-64.7+j*.47,104.05,3.68,.23,17.65,.25,4 if j!=1 else 11)
    box(-66.13,101.39+j*1.29,.27,.44,.44,3.74,4)
    for y in (.78,2.6):box(-66.13,101.39+j*1.29,y,.53,.53,.17,2)
strip(-57.72,98,-64.61,98,0)
strip(-64.61,98,-64.61,110,0)
strip(-64.61,110,-57.72,110,0)
box(-65.6,104.23,0,1.08,2.25,.95,1,solid=True)
box(-65.6,104.23,.95,1.17,2.32,.11,3)
for z in [98,110]:
    face(-66.34,z,1.7,1.55,.777,30,-90)
    for j in range(3):box(-64.94+j*.21,z-2.36,0,.18,.18,3.86,11 if j==1 else 2)
# Electric pump housings and four-spoke shutoff wheels.
for z in (101.42,106.92):
    box(-65.86,z,0,.95,1.03,1.47,4,solid=True)
    # The valve is a closed dodecagonal rim. Every pair of facets shares an
    # edge instead of overlapping the red faces of the adjacent segment.
    def rim(j,side,radius):
        a=2*pi*((j%12)+.5)/12
        return (-65.28+side*.0405,1.395+radius*sin(a),z+radius*cos(a))
    for j in range(12):
        outer=.396/cos(pi/12)
        inner=.328/cos(pi/12)
        a,b,c,d=[rim(k,-1,r) for k,r in ((j,outer),(j+1,outer),(j+1,inner),(j,inner))]
        e,f,g,h=[rim(k, 1,r) for k,r in ((j,outer),(j+1,outer),(j+1,inner),(j,inner))]
        quad([d,c,b,a],22)
        quad([e,f,g,h],22)
        quad([b,f,e,a],22)
        quad([d,h,g,c],22)
    for a in (0,90):box(-65.26,z,1.401,.68,.073,.054,11,90,r=a)
    box(-65.39,z,1.34,.5,.18,.18,2)
tube(-65.83,104.18,2.98,1.65,90)
lamp(-64.45,104.1,2.35,5.47,2.02,'90E4E9',3)
lamp(-59.34,104,2.98,6.26,1.25,'FF674B',3)
finish('PumpRoom',3)
# Collectibles use their own pivots, so actual drops and throws remain independent.
Y=99.03
def prop(x,z,y,w,d,h,p,a=0,front=None,top=None):
    box(x,z,y,w,d,h,p,a,front=front,top=top)
prop(0,0,0,.22,.34,.063,21)
for i in range(4):prop(.004*i,0,.063+.011*i,.22,.337,.01,17,i*2)
prop(0,0,.11,.235,.34,.013,17,7,top=34)
prop(-.083,0,.123,.037,.365,.024,6)
prop(-.085,.055,.147,.053,.067,.012,8)
finish('Ticket',5,typ='relic')
prop(0,0,0,.412,.336,.067,18)
prop(0,0,.067,.415,.385,.131,22)
prop(0,-.043,.198,.257,.241,.014,0,top=35)
prop(0,.14,.22,.434,.085,.073,11)
for x in (-.205,.205):
    prop(x,.13,.208,.115,.134,.142,22)
    prop(x,.13,.322,.131,.152,.043,11)
prop(0,.136,.309,.44,.119,.068,22)
for i in range(9):prop(.258,.144-.021*i,.144,.044,.019,.044,18)
prop(.134,-.137,.211,.085,.039,.014,10)
finish('Telephone',2,typ='relic')
prop(0,0,0,.378,.231,.459,1)
prop(0,-.115,.038,.345,.022,.39,6)
prop(0,-.133,.109,.28,.019,.288,2,front=33)
for x in (-.127,.127):
    prop(x,0,.445,.05,.07,.113,2)
    prop(x,-.14,.048,.066,.035,.034,8 if x<0 else 10)
prop(0,0,.532,.3,.082,.048,18)
finish('Meter',3,typ='relic')
(out/'Hall.json').write_text(json.dumps(dict(parts=parts,boxes=boxes,lamps=lamps)),encoding='utf8')
exec(compile((folder/'lighting.py').read_text(encoding="utf-8"), "lighting.py", "exec"))
exec(compile((folder/'tunnel_joints.py').read_text(encoding='utf-8'), 'tunnel_joints.py', 'exec'))
build_tunnel_joints(out)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Interchange.blend'),compress=True)
