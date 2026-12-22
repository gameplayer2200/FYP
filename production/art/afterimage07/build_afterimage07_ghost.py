# -*- coding: utf-8 -*-
# AFTERIMAGE-07 (v14) "electronic ghost" conversion from the saved v12 incident prototype.
# 1) Right shoulder + upper arm vanish; floating forearm/claw is linked to the hole by a braided flowing-light bridge.
# 2) All fire accents become cold CRT/phosphor ghost light (icy white -> electric cyan -> indigo/violet).
# 3) Add scanline wireframe afterimages of the robot + drifting pixel cubes and glitch bars.
import bpy, bmesh, math, random, os, time
from mathutils import Vector, Matrix, Euler
T0=time.time(); rnd=random.Random(1407)
OUT=r"C:\Users\xiaoming\AppData\Local\Temp\wuming_monster_v2"
D2R=math.radians
C=Vector((0.0,0.0,1.405)); RIN=0.171
sc=bpy.context.scene; cam=sc.camera

def T(v): return Matrix.Translation(v)
def RotX(deg): return Matrix.Rotation(D2R(deg),4,'X')
def RotY(deg): return Matrix.Rotation(D2R(deg),4,'Y')
def RotZ(deg): return Matrix.Rotation(D2R(deg),4,'Z')
def wbbox(o):
    pts=[o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector((min(p.x for p in pts),min(p.y for p in pts),min(p.z for p in pts))),Vector((max(p.x for p in pts),max(p.y for p in pts),max(p.z for p in pts)))
def gb(objs):
    a=Vector((1e9,)*3); b=Vector((-1e9,)*3)
    for o in objs:
        x,y=wbbox(o)
        for i in range(3): a[i]=min(a[i],x[i]); b[i]=max(b[i],y[i])
    return a,b
def center_of(objs):
    a,b=gb(objs); return (a+b)/2
def is_right(n):
    # ONLY for arm part names in this rig: right-side parts carry no '_-1' token
    return ('_-1' not in n) and ('_1' in n or n.startswith('Scanner'))

acol=bpy.data.collections['ANOM_EVENTHORIZON_CORE']
fl=bpy.data.objects.get('_StudioFloor')
if fl: fl.hide_render=True

def new_principled(name,base=(0.01,0.015,0.03),em=(0.3,0.8,1.0),strength=3.0,rough=0.35,metal=0.0):
    m=bpy.data.materials.get(name)
    if m: bpy.data.materials.remove(m)
    m=bpy.data.materials.new(name); m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=(*base,1.0); bs.inputs['Roughness'].default_value=rough; bs.inputs['Metallic'].default_value=metal
    bs.inputs['Emission Color'].default_value=(*em,1.0); bs.inputs['Emission Strength'].default_value=strength
    return m

def recolor_mat(name,col,strength,base=(0.015,0.025,0.04)):
    m=bpy.data.materials.get(name)
    if not m: print('WARN missing material',name); return None
    bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
    if bs is None: print('WARN no principled',name); return m
    bs.inputs['Base Color'].default_value=(*base,1.0); bs.inputs['Emission Color'].default_value=(*col,1.0); bs.inputs['Emission Strength'].default_value=strength
    return m

# ============================================================
# 1) remove right shoulder + right upper arm completely
# ============================================================
DELPREF=('Shoulder_','Pauldron_','UArm_','UpperArm_','Elbow_')
removed=[]
for o in list(bpy.data.objects):
    if o.type!='MESH': continue
    n=o.name
    if n.startswith(DELPREF) and is_right(n):
        removed.append(n); bpy.data.objects.remove(o,do_unlink=True)
print('REMOVED right shoulder/upper arm:',len(removed))
# old right-hand stream + old mid-forearm band are replaced by the bridge
for oldname in ('ANOM_BH_Stream_Hand_1','ANOM_ScorchBand_ArmR'):
    o=bpy.data.objects.get(oldname)
    if o: bpy.data.objects.remove(o,do_unlink=True)

# swing the surviving right forearm+hand outward slightly (dangling from the tether)
fcore=bpy.data.objects['Forearm_Core_1']; a,b=wbbox(fcore); c=(a+b)/2
axis=(fcore.matrix_world.to_3x3() @ Vector((0,0,1))).normalized()
P_prox=c+axis*0.128
DEBRIS_R_ARM={'Forearm_Armor_1','Finger_1_0_Tip','Finger_1_0_2','Finger_1_0_J1'}
fore_objs=[o for o in bpy.data.objects if o.type=='MESH' and o.name not in DEBRIS_R_ARM and is_right(o.name) and o.name.startswith(('Forearm_','Wrist_','Scanner','Hand_','Palm_','Finger_','Thumb_'))]
print('floating right forearm objects:',len(fore_objs),sorted(o.name for o in fore_objs))
OUTWARD=Vector((0.300,-0.055,-0.205))
for o in fore_objs:
    o.matrix_world=T(OUTWARD) @ T(P_prox) @ RotX(-5.0) @ RotY(-13.0) @ T(-P_prox) @ o.matrix_world
bpy.context.view_layer.update()
a,b=wbbox(fcore); c2=(a+b)/2; axis2=(fcore.matrix_world.to_3x3() @ Vector((0,0,1))).normalized()
A_R=(c2+axis2*0.126).copy()
print('right forearm tether anchor',tuple(round(v,3) for v in A_R))

# ============================================================
# 2) cold electronic-ghost palette
# ============================================================
m_tear=recolor_mat('M_BH_TearGlow',(0.55,0.94,1.0),3.8)
recolor_mat('M_BH_ArcHot',(0.78,0.98,1.0),4.0)
recolor_mat('M_BH_ArcWarm',(0.20,0.86,1.0),3.1)
recolor_mat('M_BH_ArcDeep',(0.52,0.38,1.0),2.5)
recolor_mat('M_BH_Spark',(0.56,0.94,1.0),3.7)
recolor_mat('M_BH_Stream',(0.22,0.80,1.0),2.5)
recolor_mat('M_FYP07_Emissive',(0.40,0.86,1.0),3.4)
recolor_mat('M_FYP07_EmissiveLow',(0.46,0.74,1.0),1.9)
recolor_mat('M_FYP07_Optic',(0.78,0.96,1.0),4.6,base=(0.45,0.55,0.65))

# recolour the vertex-coloured irregular disk: warm luminance -> cold signal ramp
disk=bpy.data.objects['ANOM_BH_IrregularDisk']; me=disk.data
attr=me.color_attributes['EmitCol']
cool_stops=[(0.00,(0.020,0.030,0.20)),(0.14,(0.030,0.10,0.62)),(0.30,(0.045,0.30,0.98)),(0.50,(0.06,0.60,1.0)),(0.70,(0.14,0.86,1.0)),(0.88,(0.52,0.98,1.0)),(1.00,(0.94,1.0,1.0))]
def cool_lerp(t):
    t=max(0.0,min(1.0,t))
    for i in range(len(cool_stops)-1):
        t0,c0=cool_stops[i]; t1,c1=cool_stops[i+1]
        if t<=t1:
            f=(t-t0)/(t1-t0); return tuple(c0[j]+(c1[j]-c0[j])*f for j in range(3))
    return cool_stops[-1][1]
Lmax=0.0; Lmin=9.0
for d in attr.data:
    c=d.color; L=max(c[0],c[1],c[2]); Lmax=max(Lmax,L); Lmin=min(Lmin,L)
    col=cool_lerp(L)
    d.color=(col[0],col[1],col[2],1.0)
mdisk=bpy.data.materials['M_BH_IrregularDisk']
bd=next(n for n in mdisk.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
bd.inputs['Base Color'].default_value=(0.0,0.005,0.02,1.0); bd.inputs['Emission Strength'].default_value=4.5
print('disk vertex colours remapped, old luminance range',round(Lmin,3),round(Lmax,3))

gl=bpy.data.objects.get('BH_CoreGlow')
if gl:
    gl.data.color=(0.30,0.70,1.0); gl.data.energy=16.0
    gl.name='GH_CoreGlow'

# ============================================================
# 3) new tear ring at the proximal end of the floating right forearm
# ============================================================
def tear_ring_at(src,half_len,radius,minor,name,mat,frac=0.92):
    o=bpy.data.objects[src]; a,b=wbbox(o); ctr=(a+b)/2
    axis=(o.matrix_world.to_3x3() @ Vector((0,0,1))).normalized()
    loc=ctr+axis*(half_len*frac)
    q=axis.to_track_quat('Z','Y')
    bpy.ops.mesh.primitive_torus_add(major_radius=radius,minor_radius=minor,major_segments=64,minor_segments=8,location=loc,rotation=q.to_euler())
    r=bpy.context.active_object; r.name=name
    for cc in list(r.users_collection): cc.objects.unlink(r)
    acol.objects.link(r); r.data.materials.clear(); r.data.materials.append(mat)
    for p in r.data.polygons: p.use_smooth=True
    print('TearRing',name,'at',tuple(round(v,3) for v in loc))
    return loc.copy()
ringR_loc=tear_ring_at('Forearm_Core_1',0.128,0.037,0.0068,'ANOM_TearRing_ArmR',m_tear,frac=0.92)

# ============================================================
# 4) FLOWING-LIGHT BRIDGE replacing vanished shoulder + upper arm
# ============================================================
m_bridgeA=new_principled('M_GHOST_BridgeCore',em=(0.82,0.98,1.0),strength=4.7)
m_bridgeB=new_principled('M_GHOST_BridgeCyan',em=(0.16,0.72,1.0),strength=3.9)
m_bridgeC=new_principled('M_GHOST_BridgeViolet',em=(0.72,0.34,1.0),strength=3.4)
def filament(name,pts,radius,mat):
    cu=bpy.data.curves.new(name,'CURVE'); cu.dimensions='3D'; cu.bevel_depth=radius; cu.bevel_resolution=2; cu.resolution_u=16
    s=cu.splines.new('NURBS'); s.points.add(len(pts)-1)
    for i,p in enumerate(pts): s.points[i].co=(p.x,p.y,p.z,1.0)
    s.use_endpoint_u=True; s.order_u=min(4,len(pts))
    o=bpy.data.objects.new(name,cu); acol.objects.link(o); cu.materials.append(mat); return o
P_R=A_R.copy()
D=P_R-C; dang=math.atan2(D.z,D.x)
RSTART=RIN*1.50
A0=C+Vector((RSTART*math.cos(dang),-0.045,RSTART*math.sin(dang)))
line=P_R-A0; L=line.length
perp1=Vector((-D.z,0.0,D.x)); perp1=perp1.normalized() if perp1.length>1e-6 else Vector((1,0,0))
perp2=Vector((0.0,1.0,0.0)); bow=-0.055
strands=[('A',0.040,0.030,1.15,0.0,0.0056,m_bridgeA,bow),
         ('B',0.032,0.042,1.45,2.1,0.0044,m_bridgeB,bow*0.7),
         ('C',0.050,0.016,0.95,4.25,0.0034,m_bridgeC,bow*1.30)]
def bridge_base(s):
    return A0.lerp(P_R,s)+perp1*(bow*math.sin(math.pi*s))
for tag,axz,ay,turns,phase,rad,mat,bw in strands:
    pts=[]
    for k in range(30):
        s=k/29.0; env=math.sin(math.pi*s)**0.78
        p=A0.lerp(P_R,s)+perp1*(bw*math.sin(math.pi*s))
        p+=perp1*(axz*env*math.sin(2.0*math.pi*turns*s+phase))
        p+=perp2*(ay*env*math.cos(2.0*math.pi*turns*s+phase))
        pts.append(p)
    filament(f'ANOM_LightBridge_Tether_{tag}',pts,rad,mat)
# light motes flowing along the bridge (white-cyan & violet)
bm_m=bmesh.new()
for k in range(84):
    s=0.04+0.93*(k/83.0); env=math.sin(math.pi*s)**0.85
    p=bridge_base(s)+perp1*(rnd.gauss(0,0.024*env))+perp2*(rnd.gauss(0,0.022*env))+Vector((rnd.gauss(0,0.012*env),0,0))
    r=rnd.uniform(0.0012,0.0036)
    ret=bmesh.ops.create_icosphere(bm_m,subdivisions=1,radius=r); bmesh.ops.translate(bm_m,vec=p,verts=ret['verts'])
me_m=bpy.data.meshes.new('ANOM_LightBridge_Motes'); bm_m.to_mesh(me_m); bm_m.free()
ob_m=bpy.data.objects.new('ANOM_LightBridge_Motes',me_m); acol.objects.link(ob_m); me_m.materials.append(m_tear)
print('LightBridge',tuple(round(v,3) for v in A0),'->',tuple(round(v,3) for v in P_R),'length %.3f'%L)
BEND=P_R.copy()

# ============================================================
# 5) scanline wireframe afterimages (two chromatic echoes)
# ============================================================
DEBRIS_ALL=set(['Forearm_Armor_-1','Wrist_Ball_-1','Palm_-1','Hand_Plate_-1','Finger_-1_0_0','Finger_-1_0_1','Finger_-1_0_Claw','Finger_-1_1_1','Finger_-1_1_Claw','Finger_-1_2_0','Finger_-1_2_J1','Finger_-1_2_Claw','Thumb_-1_0','Thumb_-1_1','Thumb_-1_Claw',
'Foot_Shell_-1','Foot_Sole_-1','Heel_Block_-1','Toe_Center_-1','Ankle_Guard_-1','Ankle_Ball_-1','Shin_Shell_-1','Shin_Panel_-1','Shin_Cuff_-1','Shin_Rib_-1_0','Shin_Rib_-1_1','Shin_Vent_-1_0',
'Pauldron_1','Pauldron_Band_1','Forearm_Armor_1','Finger_1_0_Tip','Finger_1_0_2','Finger_1_0_J1','Calf_Plate_1','Shin_Shell_1','Shin_Panel_1'])
def make_wire_mat(name,color,strength,wsize,fill=(0.001,0.005,0.018),fillstr=0.10):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree
    for nd in list(nt.nodes): nt.nodes.remove(nd)
    out=nt.nodes.new('ShaderNodeOutputMaterial'); out.location=(520,0)
    wire=nt.nodes.new('ShaderNodeWireframe'); wire.location=(-380,120); wire.use_pixel_size=True
    try: wire.inputs['Size'].default_value=wsize
    except Exception as e: print('wire size warn',e)
    dark=nt.nodes.new('ShaderNodeEmission'); dark.location=(-150,-140); dark.inputs[0].default_value=(*fill,1.0); dark.inputs[1].default_value=fillstr
    hot=nt.nodes.new('ShaderNodeEmission'); hot.location=(-150,160); hot.inputs[0].default_value=(*color,1.0); hot.inputs[1].default_value=strength
    mix=nt.nodes.new('ShaderNodeMixShader'); mix.location=(180,0)
    nt.links.new(wire.outputs['Fac'],mix.inputs[0]); nt.links.new(dark.outputs[0],mix.inputs[1]); nt.links.new(hot.outputs[0],mix.inputs[2]); nt.links.new(mix.outputs[0],out.inputs['Surface'])
    return m
m_echo_cyan=make_wire_mat('M_GHOST_EchoCyan',(0.16,0.86,1.0),1.55,1.05)
m_echo_violet=make_wire_mat('M_GHOST_EchoViolet',(0.72,0.34,1.0),1.15,0.90)
ECHO=bpy.data.collections.new('ANOM_GHOST_AFTERIMAGES'); sc.collection.children.link(ECHO)
sources=[]
for o in bpy.data.objects:
    if o.type!='MESH' or o.name=='_StudioFloor' or o.name in DEBRIS_ALL or o.name.startswith('ANOM_') or o.name.startswith('ECHO_'): continue
    try:
        a,b=wbbox(o)
    except Exception: continue
    if (b-a).length>=0.105: sources.append(o)
print('echo source parts:',len(sources))
def make_echo(prefix,mat,offset,srcs):
    for o in srcs:
        g=o.copy(); g.name=prefix+'_'+o.name; ECHO.objects.link(g)
        try:
            for slot in g.material_slots:
                slot.link='OBJECT'; slot.material=mat
        except Exception as e:
            print('slot override warn',o.name,e)
        g.matrix_world=Matrix.Translation(offset) @ o.matrix_world
    print(prefix,'objects',len(srcs))
make_echo('ECHO_CYAN',m_echo_cyan,Vector((0.070,0.080,0.045)),sources)
srcs2=[o for o in sources if (lambda ab: (ab[1]-ab[0]).length>=0.17)(wbbox(o))]
make_echo('ECHO_VIOLET',m_echo_violet,Vector((-0.058,0.105,-0.038)),srcs2)

# ============================================================
# 6) digital glitch: pixel cubes + horizontal scan bars
# ============================================================
m_gc=new_principled('M_GLITCH_Cyan',em=(0.14,0.82,1.0),strength=4.0)
m_gv=new_principled('M_GLITCH_Violet',em=(0.66,0.30,1.0),strength=3.5)
m_gw=new_principled('M_GLITCH_White',em=(0.82,0.98,1.0),strength=4.8)
GCOL=bpy.data.collections.new('ANOM_GHOST_GLITCH'); sc.collection.children.link(GCOL)
def boxes_mesh(name,items,mat):
    bm=bmesh.new()
    for center,size,rot in items:
        ret=bmesh.ops.create_cube(bm,size=1.0)
        Rm=Euler(rot,'XYZ').to_matrix().to_4x4() if rot else Matrix.Identity(4)
        M=T(center) @ Rm @ Matrix.Diagonal((size[0],size[1],size[2],1.0))
        bmesh.ops.transform(bm,matrix=M,verts=ret['verts'])
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob=bpy.data.objects.new(name,me); GCOL.objects.link(ob); me.materials.append(mat); return ob
px={'c':[],'v':[],'w':[]}
def add_px(center,size,kind):
    px[kind].append((center,size,(rnd.uniform(-0.25,0.25),rnd.uniform(-0.25,0.25),rnd.uniform(-0.35,0.35))))
def pick_kind(w=(0.46,0.26,0.28)):
    x=rnd.random()
    return 'c' if x<w[0] else ('v' if x<w[0]+w[1] else 'w')
def scatter_px(center,count,sig,size_lo=0.004,size_hi=0.020,weights=(0.46,0.26,0.28),flat=0.55):
    for _ in range(count):
        p=center+Vector((rnd.gauss(0,sig),rnd.gauss(0,sig*flat),rnd.gauss(0,sig)))
        s=rnd.uniform(size_lo,size_hi); stretch=rnd.choice((1.0,1.0,1.0,1.6,2.4))
        add_px(p,(s*stretch,s*0.55+rnd.uniform(0.001,0.004),s),pick_kind(weights))
# anchors of lost parts
ringL_arm=bpy.data.objects['ANOM_TearRing_ArmL'].location.copy()
ringL_leg=bpy.data.objects['ANOM_TearRing_LegL'].location.copy()
bandR_leg=bpy.data.objects['ANOM_ScorchBand_LegR'].location.copy()
# 1) where the right shoulder + upper arm used to be: shards shed into the bridge
for k in range(20):
    s=rnd.uniform(0.03,0.97); base=bridge_base(s)+perp1*(rnd.gauss(0,0.06))+perp2*(rnd.gauss(0,0.055))
    base.x+=rnd.gauss(0,0.035); base.z+=rnd.gauss(0,0.055)
    sz=rnd.uniform(0.004,0.018); st=rnd.choice((1.0,1.0,1.5,1.8))
    add_px(base,(sz*st,sz*0.55+0.001,sz),pick_kind((0.48,0.22,0.30)))
# around the pre-existing stumps
scatter_px(ringL_arm,11,0.065,0.004,0.017)
scatter_px(ringL_leg,13,0.10,0.005,0.021)
scatter_px(ringR_loc,10,0.075,0.004,0.017)
scatter_px(bandR_leg,7,0.065,0.004,0.015)
# around head & pelvis silhouette
scatter_px(Vector((0.04,-0.03,1.80)),9,0.16,0.004,0.014,flat=0.45)
scatter_px(Vector((-0.02,0.0,1.05)),6,0.14,0.004,0.014,flat=0.45)
# loose pixels drifting in the ghost's volume
for k in range(30):
    p=Vector((rnd.uniform(-0.58,0.64),rnd.uniform(-0.16,0.06),rnd.uniform(-0.10,1.93)))
    if math.hypot(p.x-C.x,p.z-C.z)<0.34: continue
    if rnd.random()<0.33: continue
    s=rnd.uniform(0.0035,0.012); st=rnd.choice((1.0,1.0,1.8,2.6))
    add_px(p,(s*st,s*0.5+0.0008,s),pick_kind((0.42,0.30,0.28)))
# horizontal glitch bars / scan slices
bars={'c':[],'v':[],'w':[]}
def add_bar(center,length,thick,kind,rotz=None):
    bars[kind].append((center,(length,thick*0.55+0.001,thick),(0.0,rnd.uniform(-0.06,0.06),rnd.uniform(-0.035,0.035) if rotz is None else rotz)))
# missing right-arm gap: big scanline tears crossing the void
for k in range(10):
    s=rnd.uniform(0.10,0.95); base=bridge_base(s)
    p=Vector((base.x+rnd.gauss(0,0.075),rnd.uniform(-0.30,-0.08),base.z+rnd.gauss(0,0.075)))
    add_bar(p,rnd.uniform(0.045,0.20),rnd.uniform(0.0025,0.0085),pick_kind((0.45,0.25,0.30)))
# long thin horizontal streaks around the head/sides
for center,l,T_,kind in ((Vector((0.19,-0.24,1.78)),0.13,0.004,'w'),(Vector((-0.17,-0.20,1.70)),0.085,0.003,'v'),(Vector((0.23,-0.22,1.50)),0.16,0.005,'c'),(Vector((-0.36,-0.22,1.21)),0.11,0.003,'c'),(Vector((-0.33,-0.20,0.72)),0.14,0.005,'v'),(Vector((0.42,-0.24,0.60)),0.10,0.004,'w'),(Vector((-0.18,-0.20,0.27)),0.075,0.003,'c'),(Vector((0.29,-0.24,0.12)),0.12,0.004,'c')):
    add_bar(center,l,T_,kind)
# extra random short horizontal scan slices
for k in range(12):
    p=Vector((rnd.uniform(-0.52,0.60),rnd.uniform(-0.28,-0.08),rnd.uniform(-0.08,1.85)))
    if math.hypot(p.x-C.x,p.z-C.z)<0.23: continue
    add_bar(p,rnd.uniform(0.03,0.11),rnd.uniform(0.002,0.006),pick_kind((0.4,0.32,0.28)))
for kind,mat in (('c',m_gc),('v',m_gv),('w',m_gw)):
    if px[kind]: boxes_mesh(f'ANOM_GlitchPixels_{kind.upper()}',px[kind],mat)
    if bars[kind]: boxes_mesh(f'ANOM_GlitchBars_{kind.upper()}',bars[kind],mat)
print('glitch pixels',{k:len(v) for k,v in px.items()},'bars',{k:len(v) for k,v in bars.items()})

# ============================================================
# 7) ghost lighting, save, raw renders
# ============================================================
for n,en,co in (("KeyLight",175,(0.52,0.70,1.0)),("FillLight",22,(0.32,0.48,1.0)),("RimLight",165,(0.20,0.80,1.0)),("RimLight2",95,(0.68,0.34,1.0))):
    o=bpy.data.objects.get(n)
    if o: o.data.energy=en; o.data.color=co
w=sc.world
if w and w.use_nodes:
    for nd in w.node_tree.nodes:
        if nd.type=='BACKGROUND':
            nd.inputs[0].default_value=(0.0015,0.0025,0.0075,1.0); nd.inputs[1].default_value=1.0
try: sc.view_settings.look='AgX - Medium High Contrast'
except Exception as e: print('look warn',e)
blend=os.path.join(OUT,'AFTERIMAGE07_GHOST_v15.blend')
try: bpy.ops.file.pack_all()
except Exception as e: print('pack warn',e)
bpy.ops.wm.save_as_mainfile(filepath=blend)
print('SAVED',blend,os.path.getsize(blend),'mesh objects',sum(1 for o in bpy.data.objects if o.type=='MESH'))
def shot(name,loc,target,lens,res):
    sc.render.resolution_x,sc.render.resolution_y=res
    cam.location=loc; cam.data.lens=lens
    cam.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(OUT,name+'.png'); bpy.ops.render.render(write_still=True)
    print('RENDERED',name,os.path.getsize(sc.render.filepath))
shot('v15_dark_raw_front',(0.42,-4.45,1.12),(-0.02,0,0.90),56,(1100,1450))
shot('v15_dark_raw_hero',(1.08,-4.15,1.12),(-0.02,0,0.92),56,(1150,1450))
shot('v15_dark_raw_close',(0.50,-2.25,1.30),(-0.03,0,1.12),50,(1100,1100))
print('DONE',round(time.time()-T0,1))
