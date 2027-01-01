"""Common hard surface tooling. Coordinates in metres, X right, Y up, Z into station."""
import bpy, math, struct, json, random, os
from mathutils import Vector, Matrix
from math import sin,cos,pi,sqrt,atan2,radians
from pathlib import Path
V=Vector
Y=V((0,1,0));X=V((1,0,0));Z=V((0,0,1))
def blender(p): return (p[0],-p[2],p[1])
def unity(p): return (p[0],p[2],-p[1])
def rot(a=0):return Matrix.Rotation(radians(a),3,'Y')
def rgb(c):return tuple(int(c[i:i+2],16)/255 for i in (0,2,4))
if not globals().get("KEEP_BLENDER_SCENE", False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system='METRIC'
random.seed(742)
palette={}
geom={}
hits=[]
I=rot()
def layer(key):global group;group=key
layer("Building")
def mat(c,tag=0):
    if isinstance(c,str): c=(c,tag)
    if c not in palette:
        m=bpy.data.materials.new(c[0]+'_'+str(c[1]))
        col=tuple(v**2.2 for v in rgb(c[0]))
        m.diffuse_color=(*col,1);m.use_nodes=True
        n=m.node_tree.nodes.get("Principled BSDF")
        n.inputs['Base Color'].default_value=(*col,1)
        n.inputs['Metallic'].default_value=.58 if c[1]!=1 else .24
        n.inputs['Roughness'].default_value=.33
        if c[1]==1:
            n.inputs['Emission Color'].default_value=(*col,1);n.inputs['Emission Strength'].default_value=2.0
        palette[c]=m
    return palette[c]
def part(v,f,c):
    if isinstance(c,str):c=(c,0)
    verts,faces,cols=geom.setdefault(group,([],[],[]))
    off=len(verts);verts.extend(blender(p) for p in v)
    faces.extend([tuple(i+off for i in row) for row in f]);cols.extend([c]*len(f))
def hit(p,size,a=0):
    hits.append(dict(x=p[0],y=p[1],z=p[2],w=size[0],h=size[1],d=size[2],a=a))
def box(p,s,c,a=0,solid=False):
    R=a if isinstance(a,Matrix) else rot(a)
    x,y,z=[k/2 for k in s]
    part([V(p)+R@V((u,v,w)) for v in (-y,y) for u,w in [(-x,-z),(x,-z),(x,z),(-x,z)]],
         [(0,1,2,3),(7,6,5,4)]+[(i,i+4,(i+1)%4+4,(i+1)%4) for i in range(4)],c)
    if solid:hit(p,s,a)
def beam(p,q,w,h,c):
    u=V(q)-V(p)
    box((V(p)+V(q))/2,(w,h,u.length),c,u.to_track_quat('Z','Y').to_matrix())
def tube(p,q,r,c,n=12,r2=None):
    u=V(q)-V(p);R=u.to_track_quat('Z','Y').to_matrix()
    v=[V(o)+R@V((s*cos(i*2*pi/n),s*sin(i*2*pi/n),0)) for o,s in [(p,r),(q,r if r2==None else r2)] for i in range(n)]
    part(v,[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],c)
def arc(p,u,v,r,w,c,start=0,end=360,n=24):
    def pt(i):
        t=radians(start+(end-start)*i/n);return V(p)+r*(cos(t)*u+sin(t)*v)
    for i in range(n):tube(pt(i),pt(i+1),w,c,8)
def stamp(p,w,h,index,a=0):
    R=rot(a);part([V(p)+R@V((i*w/2,j*h/2,0)) for i,j in [(-1,-1),(-1,1),(1,1),(1,-1)]],[(0,1,2,3)],('ffffff',index+10))
def compile_parts(origins={},bevel=0):
    objects={}
    for key,(v,f,cs) in geom.items():
        m=bpy.data.meshes.new(key); origin=V(blender(origins.get(key,(0,0,0))))
        m.from_pydata([V(p)-origin for p in v],[],f)
        idx={}
        for c in dict.fromkeys(cs):
            idx[c]=len(idx);m.materials.append(mat(c))
        for poly,c in zip(m.polygons,cs):poly.material_index=idx[c]
        m.update()
        o=bpy.data.objects.new(key,m);bpy.context.collection.objects.link(o);o.location=origin;objects[key]=o
        if bevel:
            mod=o.modifiers.new('Rolled edges','BEVEL');mod.width=bevel;mod.segments=3;mod.harden_normals=True
            mod=o.modifiers.new('Face normals','WEIGHTED_NORMAL');mod.keep_sharp=True
    return objects
def export(objects,folder):
    folder.mkdir(exist_ok=True,parents=True)
    spec=[]
    for name,o in objects.items():
        m=o.data;m.calc_loop_triangles();x,y,z=unity(o.location)
        spec.append(dict(key=name,x=x,y=y,z=z))
        # Unity's binary importer preserves local pivots, flat faces and sign atlas IDs.
        with (folder/(name+'.bin')).open("wb") as out:
            out.write(struct.pack('<i',len(m.loop_triangles)*3))
            # Rebuilding in a populated .blend can add a ".001" material suffix.
            mats=[(bytes.fromhex(s.name[:6]),int(s.name.split('_')[1].split('.')[0])) for s in m.materials]
            for tri in m.loop_triangles:
                co,tag=mats[tri.material_index];normal=unity(tri.normal)
                for j,i in zip(tri.loops,tri.vertices):
                    u,v=[(0,0),(0,1),(1,1),(1,0)][(j-m.polygons[tri.polygon_index].loop_start)%4]
                    out.write(struct.pack('<6f3sBBB',*unity(m.vertices[i].co),*normal,co,tag,u,v))
    (folder/'manifest.json').write_text(json.dumps(dict(parts=spec,boxes=hits)))

