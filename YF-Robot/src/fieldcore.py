"""YF • Independent Blender construction kit. Run within an isolated Blender scene."""
import bpy,bmesh,math,itertools,json,os,traceback,time
from mathutils import Vector,Matrix,Euler,Quaternion
from math import pi, sin, cos, radians, sqrt, atan2, acos, exp
from pathlib import Path
D=Path('E:/Github/FYP/YF-Robot')
sc=bpy.context.scene
assert sc.get('YF_id')=='01a2c21e'
def read(part):
    path=D/'src'/(part+'.py')
    return compile(path.read_text(encoding="utf-8-sig"),str(path),'exec')
def use(part):
    exec(read(part),globals())
def side(base,s):return base+('.L' if s==1 else '.R')
parts='hips waist chest back neck head shoulder upper elbow fore hand thigh knee shin ankle foot'.split()
def coll(name):
    c=bpy.data.collections.new('YF  |  '+name)
    sc.collection.children.link(c)
    return c
def clear():
    assert bpy.context.scene==sc and not bpy.app.is_job_running('RENDER')
    if bpy.context.mode!='OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for o in list(sc.objects):
        assert o.name.startswith('YF'),o.name
        bpy.data.objects.remove(o,do_unlink=True)
    for c in list(sc.collection.children):
        if c.name.startswith('YF'):bpy.data.collections.remove(c)
    for pool in (bpy.data.meshes,bpy.data.curves,bpy.data.armatures,bpy.data.cameras,bpy.data.lights,bpy.data.actions,bpy.data.materials):
        for k in list(pool):
            if k.name.startswith('YF') and k.users==0:pool.remove(k)
    sc.timeline_markers.clear()
def surface(m,rgb,metal,rough,coat=0,em=0):
    a=bpy.data.materials.new('YF / '+m)
    a.diffuse_color=(*rgb,1)
    a.use_nodes=True
    nt=a.node_tree; nodes=nt.nodes; link=nt.links.new
    p=nodes.get("Principled BSDF")
    def val(key,y):
        if key in p.inputs:p.inputs[key].default_value=y
    val('Base Color',(*rgb,1));val('Metallic',metal);val('Roughness',rough)
    val('Coat Weight',coat);val('Coat Roughness',.22)
    if em:val('Emission Color',(*rgb,1));val('Emission Strength',em)
    if not em and m not in ('glass','black'):
        def new(k,x,y):
            t=nodes.new('ShaderNode'+k);t.location=(x,y);return t
        uv=new('TexCoord',-1280,200)
        def grain(freq,x,y):
            n=new('TexNoise',x,y);n.inputs['Scale'].default_value=freq;n.inputs['Detail'].default_value=2.4;n.inputs['Roughness'].default_value=.64
            link(uv.outputs['Object'],n.inputs[0]);return n.outputs[0]
        noise=grain(82,-1040,380)
        fine=grain(1590 if m!='rubber' else 755,-1040,0)
        r=new('MapRange',-715,380)
        r.inputs[1].default_value=.2;r.inputs[2].default_value=.8
        r.inputs[3].default_value=rough-.048;r.inputs[4].default_value=rough+.079
        link(noise,r.inputs[0]);link(r.outputs[0],p.inputs['Roughness'])
        bump=new('Bump',-395,-130)
        bump.inputs['Strength'].default_value=.22 if m!='rubber' else .45
        bump.inputs['Distance'].default_value=.000067 if m!='rubber' else .00019
        link(fine,bump.inputs['Height']);link(bump.outputs[0],p.inputs['Normal'])
        t=new('MixRGB',-405,415);t.inputs[1].default_value=(*(v*.79 for v in rgb),1);t.inputs[2].default_value=(*(v*1.15 for v in rgb),1)
        link(noise,t.inputs[0]);link(t.outputs[0],p.inputs['Base Color'])
        if m in ('blue','navy','lime','graphite','red','steel','ceramic','alloy','rubber'):
            # sparse machining and scuff scratches at physical scales
            fg=new('TexVoronoi',-1260,-365);fg.feature='DISTANCE_TO_EDGE';fg.inputs['Scale'].default_value=25
            link(uv.outputs['Object'],fg.inputs['Vector'])
            g=new('Math',-995,-430);g.operation='LESS_THAN';link(fg.outputs['Distance'],g.inputs[0]);g.inputs[1].default_value=.0036
            cut=new('MapRange',-717,-550);cut.inputs[1].default_value=.53;cut.inputs[2].default_value=.69;link(noise,cut.inputs[0])
            k=new('Math',-515,-492);k.operation='MULTIPLY';link(g.outputs[0],k.inputs[0]);link(cut.outputs[0],k.inputs[1])
            mx=new('MixRGB',-220,660);link(k.outputs[0],mx.inputs[0]);link(t.outputs[0],mx.inputs[1]);mx.inputs[2].default_value=(.245,.26,.256,1) if m!='rubber' else (.055,.058,.069,1)
            link(mx.outputs[0],p.inputs['Base Color'])
    return a
def materials():
    global mat
    palette={
      'blue':((.019,.161,.191),.49,.417,.091),
      'navy':((.017,.053,.063),.43,.409,.075),
      'graphite':((.038,.044,.05),.69,.441),
      'black':((.008,.011,.014),.38,.415),
      'alloy':((.52,.59,.61),.78,.255),
      'steel':((.193,.204,.208),.79,.376),
      'chrome':((.55,.59,.63),.94,.168),
      'rubber':((.016,.021,.026),.032,.61),
      'lime':((.964,.542,.022),.32,.391,.09),
      'cyan':((.084,.884,.938),.21,.164,.42,3.8),
      'amber':((1,.172,.008),.12,.27,.18,2.6),
      'red':((.435,.022,.012),.199,.433),
      'copper':((.498,.202,.082),.79,.328),
      'tint':((.007,.073,.096),.68,.168,.39),
      'glass':((.003,.012,.022),.53,.098,.67),
      'ceramic':((.643,.70,.728),.172,.285,.23),
      'floor':((.109,.127,.143),.14,.76),
      'paper':((.37,.411,.469),.05,.7),
    }
    mat={k:surface(k,*v) for k,v in palette.items()}
    for name in ('blue','navy','lime','red','graphite'):
        a=mat[name].copy();a.name='YF / '+name+' • patina';mat[name+'_edge']=a
        nt=a.node_tree;nodes=nt.nodes;link=nt.links.new
        pr=nodes.get('Principled BSDF');initial=pr.inputs['Base Color'].links[0].from_socket
        m=nodes.new('ShaderNodeMixRGB');m.location=(-120,930);m.inputs[2].default_value=(.302,.31,.304,1)
        tex=next(n for n in nodes if n.type=='TEX_COORD')
        noise=nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=231;noise.inputs['Detail'].default_value=3.75;noise.location=(-990,820)
        link(tex.outputs['Object'],noise.inputs[0])
        k=nodes.new('ShaderNodeMapRange');k.location=(-640,750);k.inputs[1].default_value=.532;k.inputs[2].default_value=.624
        link(noise.outputs[0],k.inputs[0]);link(k.outputs[0],m.inputs[0]);link(initial,m.inputs[1]);link(m.outputs[0],pr.inputs['Base Color'])
        pr.inputs['Metallic'].default_value=.77
def obj(b,n,m,data):
    o=bpy.data.objects.new('YF '+str(b)+' • '+n,data)
    dest.objects.link(o)
    data.materials.append(mat[m])
    if b:o['link']=b
    o['part']=module
    o['finish']=m
    return o
def mesh(b,n,m,verts,faces,bev=0.0):
    d=bpy.data.meshes.new('YF '+n);d.from_pydata([tuple(v) for v in verts],[],[tuple(f) for f in faces]);d.update()
    bm=bmesh.new();bm.from_mesh(d)
    bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.0000005)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    for f in bm.faces:f.smooth=True
    for e in bm.edges:e.smooth=e.is_manifold and e.calc_face_angle(0)<.59
    bm.to_mesh(d);bm.free()
    o=obj(b,n,m,d)
    if bev:
        mod=o.modifiers.new('Machined radii','BEVEL');mod.width=bev;mod.segments=3;mod.angle_limit=.505;mod.harden_normals=True;mod.use_clamp_overlap=True
        if m+'_edge' in mat and bev>.00065:
            d.materials.append(mat[m+'_edge']);mod.material=1
        mod=o.modifiers.new('Face finish','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=35
    return o
def loft(b,n,m,rings,bev=0.0):
    rings=[list(k) for k in rings];l=len(rings[0]);end=(len(rings)-1)*l
    fs=[list(reversed(range(l))),list(range(end,end+l))]
    fs.extend((a+i,a+(i+1)%l,a+(i+1)%l+l,a+i+l) for a in range(0,end,l) for i in range(l))
    return mesh(b,n,m,list(itertools.chain.from_iterable(rings)),fs,bev)
def plate(b,n,m,points,axis,lo,hi,bev=0.0):
    i='XYZ'.index(axis.upper())
    return loft(b,n,m,[[tuple(p[:i])+(z,)+tuple(p[i:]) for p in points] for z in (lo,hi)],bev)
def box(b,n,m,center,size,bev=0.0,rot=(0,0,0)):
    M=Euler(rot).to_matrix();x,y,z=[k*.5 for k in size]
    return loft(b,n,m,[[Vector(center)+M@Vector((a,c,j)) for a,c in ((x,y),(-x,y),(-x,-y),(x,-y))] for j in (-z,z)],bev)
def circles(p,q,seg):
    a=(Vector(q)-Vector(p)).normalized();v=a.orthogonal().normalized();u=a.cross(v)
    return [v*cos(i*2*pi/seg)+u*sin(i*2*pi/seg) for i in range(seg)]
def rod(b,n,m,p,q,r,bev=0.0,r2=None,seg=32):
    dirs=circles(p,q,seg)
    return loft(b,n,m,[[Vector(c)+a*d for d in dirs] for c,a in ((p,r),(q,r if r2==None else r2))],bev)
def tube(b,n,m,p,q,outer,inner,bev=0.0,seg=40):
    dirs=circles(p,q,seg)
    vs=[Vector(c)+a*d for c,a in ((p,outer),(q,outer),(q,inner),(p,inner)) for d in dirs]
    fs=[(k*seg+i,k*seg+(i+1)%seg,((k+1)%4)*seg+(i+1)%seg,((k+1)%4)*seg+i) for k in range(4) for i in range(seg)]
    return mesh(b,n,m,vs,fs,bev)
def ball(b,n,m,center,radii):
    bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=40,v_segments=24,radius=1)
    for v in bm.verts:v.co=Vector(center)+Vector(tuple(a*h for a,h in zip(v.co,radii)))
    for f in bm.faces:f.smooth=True
    d=bpy.data.meshes.new('YF '+n);bm.to_mesh(d);bm.free()
    return obj(b,n,m,d)
def cable(b,n,m,points,r):
    d=bpy.data.curves.new('YF '+n,'CURVE');d.dimensions='3D';d.resolution_u=10;d.bevel_resolution=3;d.bevel_depth=r;d.use_fill_caps=True
    sp=d.splines.new('BEZIER');sp.bezier_points.add(len(points)-1)
    for bp,p in zip(sp.bezier_points,points):
        bp.co=p;bp.handle_left_type=bp.handle_right_type='AUTO'
    return obj(b,n,m,d)
def assemble():
    global module,dest
    clear();materials()
    for i,module in enumerate(parts,1):
        dest=coll('%02d  •  '%i+module.title())
        local=dict(globals())
        exec(read('field/'+module),local)
        local['build']()
        print(module,len(dest.objects))
    module='livery';dest=coll('17  •  Graphics')
    use('instrument')
    optics(); survey()
    rigging()
    stage()
    bpy.context.view_layer.update()

def bolt(b,n,p,d,r=.004):
    p=Vector(p);d=Vector(d).normalized()
    rod(b,n+' / socket','steel',p-d*.00068,p+d*(r*.264),r,r*.085,seg=16)
    return rod(b,n+' / hex','black',p+d*(r*.245),p+d*(r*.288),r*.481,0,seg=6)
def mark(b,n,txt,p,d,h,m='ceramic',up=(0,0,1)):
    f=bpy.data.curves.new('YF / '+n,'FONT');f.body=txt;f.align_x='CENTER';f.align_y='CENTER';f.size=h*1.39;f.offset=h*.007;f.extrude=.000032
    o=obj(b,n,m,f);z=Vector(d).normalized();x=Vector(up).cross(z).normalized()
    if x.length<.0001:x=Vector((1,0,0))
    y=z.cross(x)
    o.location=Vector(p)+z*.00008;o.rotation_euler=Matrix((x,y,z)).transposed().to_euler()
    return o
def hose(b,n,m,pts,r):
    for j,k in [(0,1),(-1,-2)]:
        a=Vector(pts[j]);d=(Vector(pts[k])-a).normalized()
        rod(b,n+' • crimp','steel',a-d*r*.22,a+d*r*1.49,r*1.42,.125*r,seg=12)
        rod(b,n+' • boot','rubber',a+d*r*1.24,a+d*r*2.38,r*1.33,.104*r,r2=r*1.06,seg=24)
    return cable(b,n,m,pts,r)

