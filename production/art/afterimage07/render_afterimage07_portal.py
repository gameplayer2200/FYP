# -*- coding: utf-8 -*-
# AFTERIMAGE-07 at the portal: renders the v15 ghost beside a simplified doorway + two residual echo/glitch hotspots.
import bpy, bmesh, math, random, os, time
from mathutils import Vector, Matrix, Euler
OUT=r"C:\Users\xiaoming\AppData\Local\Temp\wuming_monster_v2"
sc=bpy.context.scene; cam=sc.camera; rnd=random.Random(777)
def T(v): return Matrix.Translation(v)
def new_mat(name,base,rough=0.5,metal=0.0,em=None,strength=0.0):
    m=bpy.data.materials.new(name); m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=(*base,1.0); bs.inputs['Roughness'].default_value=rough; bs.inputs['Metallic'].default_value=metal
    if em is not None:
        bs.inputs['Emission Color'].default_value=(*em,1.0); bs.inputs['Emission Strength'].default_value=strength
    return m
# ---------- stage: dark concrete floor, back wall, doorway ----------
col=bpy.data.collections.new('PORTAL_STAGE'); sc.collection.children.link(col)
def link(o): 
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
def add_cube(name,loc,scale,mat,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0,location=loc,rotation=rot)
    o=bpy.context.active_object; o.name=name; o.scale=scale
    o.data.materials.append(mat); link(o); return o
m_floor=new_mat('STAGE_Floor',(0.030,0.034,0.042),rough=0.42,metal=0.1)
m_wall=new_mat('STAGE_Wall',(0.022,0.026,0.034),rough=0.82)
m_trim=new_mat('STAGE_Trim',(0.055,0.060,0.070),rough=0.35,metal=0.65)
m_panel=new_mat('STAGE_PortalGlow',(0.004,0.012,0.030),rough=0.22,em=(0.035,0.20,0.52),strength=0.55)
floor=add_cube('STAGE_Floor',(0,0,-0.05),(14,10,0.1),m_floor)
wall=add_cube('STAGE_BackWall',(0,1.25,1.9),(14,0.3,5.0),m_wall)
# doorway opening at x=0..1.35, height 2.25 (built as frame pieces)
def frame(name,x0,x1,z0,z1,depth,mat):
    return add_cube(name,((x0+x1)/2,0.85,(z0+z1)/2),(x1-x0,depth,z1-z0),mat)
frame('STAGE_WallLeft',-7.0,-0.62,0,4.4,0.30,m_wall)
frame('STAGE_WallRight',0.62,7.0,0,4.4,0.30,m_wall)
frame('STAGE_WallTop',-0.62,0.62,2.25,4.4,0.30,m_wall)
frame('STAGE_DoorFrameL',-0.64,-0.55,0,2.29,0.38,m_trim)
frame('STAGE_DoorFrameR',0.55,0.64,0,2.29,0.38,m_trim)
frame('STAGE_DoorFrameTop',-0.68,0.68,2.25,2.34,0.38,m_trim)
# glowing portal membrane just behind the frame
portal=add_cube('STAGE_PortalMembrane',(0,0.99,1.125),(1.10,0.02,2.25),m_panel)
# floor guide light strip near doorway (subtle cyan)
m_strip=new_mat('STAGE_FloorStrip',(0.01,0.02,0.03),rough=0.3,em=(0.10,0.55,0.90),strength=2.2)
add_cube('STAGE_FloorStrip',(0,0.32,0.005),(1.45,0.035,0.012),m_strip)
# ---------- residual echo hotspots: previous teleport ghosts near the portal ----------
m_e1=new_mat('STAGE_ResidualCyan',(0.01,0.02,0.03),em=(0.10,0.66,1.0),strength=1.15)
m_e2=new_mat('STAGE_ResidualViolet',(0.01,0.02,0.03),em=(0.58,0.28,1.0),strength=0.95)
def residue(name,center,size,mat,seed):
    r=random.Random(seed); bm=bmesh.new()
    # thin ghost "afterimage" frame: two vertical side bars + top/bottom bars + drifting pixels (true wire outline)
    w=size[0]; h=size[2]; th=0.010; d=0.012
    def bar(off,scale):
        ret=bmesh.ops.create_cube(bm,size=1.0)
        M=T(center) @ Matrix.Translation(off) @ Matrix.Diagonal((scale[0],scale[1],scale[2],1.0))
        bmesh.ops.transform(bm,matrix=M,verts=ret['verts'])
    for sx in (-1,1):
        for sy in (-1,1):
            bar((sx*w/2,sy*d,h/2),(th,d,h))
            bar((sx*w/2,sy*d,-h/2),(th,d,h))
    for sz in (-1,1):
        for sy in (-1,1):
            bar((0,sy*d,sz*h/2),(w,d,th))
    # break the outline: a few horizontal scan fragments inside
    for k in range(14):
        s=r.uniform(0.03,0.14)
        bar((r.uniform(-w*0.42,w*0.42),r.uniform(-0.02,0.02),r.uniform(-h*0.48,h*0.48)),(s,0.008,0.012))
    for k in range(22):
        sz=r.uniform(0.008,0.028)
        bar((r.uniform(-w*0.8,w*0.8),r.uniform(-0.02,0.02),r.uniform(-h*0.55,h*0.55)),(sz*r.choice((1,1,2)),0.008,sz))
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); ob=bpy.data.objects.new(name,me); col.objects.link(ob); me.materials.append(mat); return ob
# two earlier failed traversals: left of door and behind/right
residue('STAGE_Residual_Echo1',Vector((-1.35,0.55,0.95)),(0.42,0.05,1.55),m_e1,11)
residue('STAGE_Residual_Echo2',Vector((1.55,0.50,0.72)),(0.34,0.05,1.15),m_e2,23)
# ---------- lighting for portal scene ----------
for n,en,co in (("KeyLight",95,(0.44,0.62,1.0)),("FillLight",14,(0.30,0.46,1.0)),("RimLight",130,(0.20,0.78,1.0)),("RimLight2",75,(0.62,0.34,1.0))):
    o=bpy.data.objects.get(n)
    if o: o.data.energy=en; o.data.color=co
# add a cool area glow behind the door membrane + dim practical near residue
def add_area(name,loc,target,energy,color,size):
    ld=bpy.data.lights.new(name,'AREA'); ld.energy=energy; ld.color=color; ld.size=size
    o=bpy.data.objects.new(name,ld); col.objects.link(o); o.location=loc
    o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); return o
add_area('STAGE_PortalSpill',(0,0.55,1.4),(0,-2.0,1.0),12,(0.18,0.50,0.95),1.2)
add_area('STAGE_ResidueSpillL',(-1.35,0.35,1.0),(-1.3,-1.5,0.8),4,(0.20,0.75,1.0),0.4)
w=sc.world
if w and w.use_nodes:
    for nd in w.node_tree.nodes:
        if nd.type=='BACKGROUND': nd.inputs[0].default_value=(0.0012,0.002,0.006,1.0); nd.inputs[1].default_value=1.0
gl=bpy.data.objects.get('GH_CoreGlow')
if gl: gl.data.energy=20.0
try: sc.view_settings.look='AgX - Medium High Contrast'
except Exception as e: print('look warn',e)
def shot(name,loc,target,lens,res):
    sc.render.resolution_x,sc.render.resolution_y=res
    cam.location=loc; cam.data.lens=lens
    cam.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(OUT,name+'.png'); bpy.ops.render.render(write_still=True)
    print('RENDERED',name,os.path.getsize(sc.render.filepath))
# ghost stays around x~0, z 0..2; camera slightly low & wide to include door + floor
shot('v15_portal_raw_wide',(0.15,-4.6,1.25),(0.05,0.3,1.10),38,(1400,1000))
shot('v15_portal_raw_side',(-1.9,-3.6,1.15),(0.0,0.25,1.05),40,(1300,1000))
# save the scene version separately so the isolated hero blend stays clean
blend=os.path.join(OUT,'AFTERIMAGE07_PORTAL_SCENE_v15.blend')
try: bpy.ops.file.pack_all()
except Exception as e: print('pack warn',e)
bpy.ops.wm.save_as_mainfile(filepath=blend)
print('SAVED',blend,os.path.getsize(blend))
