"""Blender 5.3.1, background only. From repository root:
blender -b --factory-startup --python-exit-code 1 -P BlenderSource/MetroReverse/ClaimCabinet.py
Generate the five shared Unity meshes and the editable 00 case. Pass -- --preview
to rebuild only the Blender source. Use -- --housing-only and/or --badge-only
for selective mesh export. All options update the editable .blend. The neck
bend uses vertex height as in ClaimChassis.shader. The original UVs are retained.
"""
import sys, re, struct, math
from pathlib import Path
import bpy

if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError("Use a fresh background Blender process")
folder = Path(__file__).resolve().parent
root = folder.parents[1]
sys.path.insert(0, str(folder))
from hardparts import *

# The same enamel and plate atlas as Claims03. POS axes are in Unity metres.
D='18252a'; B='313f41'; T='326660'; E='597f79'; A='acb2a7'; O='bf5327'; W='d3c5a0'
jade=('376865',4); steel='829b9c'; ink='0c161b'; collar='526465'; cord='662c22'
ice=('94e4dd',1); fault=('f56439',1); paper=('acc0ad',1); smoke=('526567',1)
hinge=(-.539,1.2,-.376)
socket=(-.263,1.107,.006)
cradle=(-.370,1.158,-.241)
scene = bpy.context.scene
scene.name = "Claim 00"
stage = root/'Library/ClaimCabinet'
stage.mkdir(exist_ok=True,parents=True)
assets=root/'Assets/Resources/ClaimCabinet'
preview_only = '--preview' in sys.argv
if not preview_only:
    assets.mkdir(exist_ok=True,parents=True)

def clip(p,w,h,d,r,c):
    # Eight-sided pressed plates with rolled edges.
    a,b=w/2,h/2
    corners=[(-a+r,-b),(a-r,-b),(a,-b+r),(a,b-r),(a-r,b),(-a+r,b),(-a,b-r),(-a,-b+r)]
    bevel=min(.007,r*.35,d*.25)
    rings=[(-d*.5,bevel),(-d*.5+bevel,0),(d*.5,0)]
    P=[V(p)+V((x-math.copysign(k,x),y-math.copysign(k,y),z)) for z,k in rings for x,y in corners]
    F=[tuple(reversed(range(8))),tuple(range(16,24))]
    for j in [0,8]:
        for i in range(8):
            n=(i+1)%8
            F.append((j+i,j+n,j+n+8,j+i+8))
    part(P,F,c)

def bolt(x,y,z,r=.012):
    tube((x,y,z+.004),(x,y,z-.002),r*1.25,ink,10)
    tube((x,y,z),(x,y,z-.008),r,steel,6)
    box((x,y,z-.009),(r*1.4,.003,.002),ink)

def pipe(points,r,c,n=7):
    path=list(map(V,points))
    P=[];F=[]
    for j,p in enumerate(path):
        a=(path[min(len(path)-1,j+1)]-path[max(0,j-1)]).normalized()
        u=(u-a*a.dot(u)).normalized() if j else a.to_track_quat("Z","Y")@X
        v=a.cross(u)
        for k in range(n):
            t=2*pi*k/n
            P.append(p+r*(u*cos(t)+v*sin(t)))
            if j:
                a0=n*(j-1)
                m=(k+1)%n
                F.append((a0+k,a0+m,a0+m+n,a0+k+n))
    part(P,F,c)

def label(s,p,w,h,c):
    # Bake the outline of the inscription, including the missing corner of the tag.
    curve=bpy.data.curves.new('engraving','FONT')
    curve.body=s;curve.resolution_u=4;curve.align_x='CENTER';curve.align_y='CENTER'
    ob=bpy.data.objects.new('stamp',curve);scene.collection.objects.link(ob)
    bpy.context.view_layer.update()
    mesh=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    a=min(v.co.x for v in mesh.vertices);b=max(v.co.x for v in mesh.vertices)
    lo=min(v.co.y for v in mesh.vertices);hi=max(v.co.y for v in mesh.vertices)
    P=[V(p)+V(((v.co.x-(a+b)/2)*w/(b-a),(v.co.y-(lo+hi)/2)*h/(hi-lo),0)) for v in mesh.vertices]
    part(P,[tuple(reversed(f.vertices[:])) for f in mesh.polygons],c)
    bpy.data.objects.remove(ob,do_unlink=True)
    bpy.data.curves.remove(curve)

layer("Housing")
# Lap the skins under the top and bottom returns. The case faces world X at
# -25 km, so a 1 mm depth step can disappear after conversion to float32.
box((0,1.198,.3605),(1.18,2.276,.057),D)
for s in (-1,1):
    box((s*.5685,1.198,.017),(.053,2.26,.755),jade)
    box((s*.568,1.198,-.364),(.060,2.252,.043),E)
    box((s*.529,1.2,-.309),(.031,2.27,.042),ink)
    # Recessed back-panel rails and teeth. Keep a dark outline around the shell.
    box((s*.272,1.2,.31),(.064,2.18,.053),B)
    box((s*.463,1.2,.309),(.045,2.18,.061),steel)
    for i in range(14):
        box((s*.463,.26+i*.146,.275),(.026,.072,.014),ink)
    for i in range(3):
        box((s*.525,.49+i*.621,.084),(.026,.039,.474),collar)
    for y in (.098,2.298):bolt(s*.57,y,-.387,.013)
    for x in (.245,.388):
        tube((s*x,.15,.276),(s*x,2.208,.276),.015,collar,8)
    for h in (.398,.954,1.689):
        box((s*.23,h,.225),(.358,.063,.102),B)
        box((s*.33,h,.159),(.06,.081,.05),E)
        bolt(s*.33,h,.129)
box((0,.037,0),(1.20,.074,.8),B)
box((0,2.361,0),(1.20,.078,.8),E)
box((0,.106,.022),(1.064,.068,.655),collar)
box((0,2.292,.074),(1.065,.047,.499),ink)
for i in range(13):
    box((-.482+i*.08,.128,.06),(.048,.031,.533),D)
for s in (-1,1):
    # Two work lights and an inspection scale.
    x=s*.421
    box((x,1.79,.26),(.052,.856,.064),D)
    box((x,1.79,.22),(.024,.766,.023),smoke)
    for i in range(16):
        box((x,1.431+i*.048,.205),(.029,.005,.021),ink)
    box((s*.298,2.231,-.019),(.432,.06,.112),B)
    box((s*.298,2.213,-.071),(.384,.031,.041),ice)
    box((s*.298,2.2,-.024),(.376,.017,.069),paper)
    for i in range(14):
        box((s*.298-.179+i*.0275,2.21,-.07),(.006,.052,.07),ink)
# A hanging wire loom, heavy feed cable and return.
for i,c in enumerate([O,cord,ink]):
    pipe([(-.461,2.276,.078-i*.028),(-.418,2.196,.056-i*.028),(-.325,2.065-i*.045,.100-i*.019),
          (-.257,2.032-i*.048,.129),(-.182,2.027-i*.048,.158),(-.120,2.049-i*.048,.19),
          (-.033,2.107-i*.048,.21),(.055,2.146-i*.051,.23),(.166,2.142-i*.059,.202),
          (.273-i*.017,2.073-i*.052,.171),(.327-i*.021,1.938-i*.046,.131),(.369-i*.026,1.793-i*.022,.146)],.0115,c)
# Keep the two leads separate from the back rail into the wrist socket.
for i,c in enumerate([ink,cord]):
    pipe([(-.388,1.220-i*.046,.275),(-.399+i*.015,1.190-i*.039,.206),
          (-.45+i*.032,1.135-i*.029,.168),(-.478+i*.041,1.047-i*.012,.136),
          (-.482+i*.04,.826+i*.014,.081),(-.462+i*.036,.701+i*.024,.037),
          (-.398+i*.014,.651+i*.04,-.007),(-.315-i*.015,.677+i*.041,-.036),
          (-.250-i*.038,.76+i*.028,-.043),(-.244-i*.042,.91,-.004),
          (-.245-i*.042,1.106,.015)],.014,c)
# Wrist harness, service tray and retaining clips. The hand itself is a separate mesh.
x,y,z=cradle
clip((x,1.273,-.108),.245,.433,.061,.034,steel)
clip((x,1.273,-.145),.219,.397,.027,.027,ink)
for i in range(6):
    box((x,1.192+.044*i,-.165),(.187,.019,.016),B)
for side in (-1,1):
    box((x+side*.104,1.262,-.206),(.014,.35,.17),collar)
    box((x+side*.104,1.267,-.289),(.021,.37,.01),steel)
    bolt(x+side*.104,1.410,-.295,.007)
box((x,1.121,-.201),(.241,.046,.219),B)
box((x,1.149,z),(.139,.014,.107),A)
box((x,1.114,-.31),(.243,.067,.022),ink)
label("XR-17",(x,1.114,-.324),.123,.033,paper)
for s in (-1,1):
    box((x+s*.096,1.114,-.324),(.018,.032,.007),fault)
# Thin collar conceals the wrist cut even when the hand is absent.
tube((-.263,1.097,.006),(-.259,1.145,.012),.065,collar,16,.072)
tube((-.264,1.107,.006),(-.263,1.124,.008),.071,O,16)
tube((-.263,1.096,.006),(-.263,1.098,.006),.052,ink,12)
# A small chest hook remains after the ownership tag is collected.
pipe([(-.055,1.746,-.041),(-.082,1.640,-.123),(-.02,1.509,-.167),
      (.035,1.448,-.205),(.085,1.409,-.219),(.151,1.527,-.151),(.204,1.659,-.117),
      (.18,1.729,-.041)],.0055,collar)
layer("Badge")
x=.08;y=1.34
clip((x,y,-.224),.222,.126,.018,.014,steel)
clip((x,y,-.237),.209,.118,.012,.012,paper)
box((x-.093,y,-.245),(.012,.091,.005),O)
label("noname",(x+.006,y+.019,-.248),.151,.033,ink)
for i in range(28):
    box((x-.068+i*.0055,y-.023,-.247),(.0012+((i*i*11+i)%5)*.0007,.026,.004),ink)
pipe([(-.021,1.383,-.251),(.001,1.368,-.251),(-.009,1.356,-.251),(.01,1.331,-.251)],.0022,cord,4)
# Keep the dark washer proud of the enamel after the world-X rounding.
bolt(x,y+.053,-.2455,.007)
layer("Leaf")
clip((0,1.2,-.352),1.071,2.228,.048,.012,jade)
clip((0,1.2,-.379),.996,2.137,.013,.024,E)
clip((0,1.2,-.388),.979,2.121,.012,.021,jade)
# Rolled vent slots in the door, each with an overhanging lip.
for s in (-1,1):
    for i in range(5):
        z=-.396
        box((s*.199,.284+i*.079,z),(.338,.049,.014),D)
        box((s*.199,.303+i*.079,z-.012),(.343,.029,.037),E,Matrix.Rotation(.35,3,'X'))
    for y in (.173,2.228):bolt(s*.448,y,-.397)
    box((s*.402,1.31,-.397),(.016,1.03,.007),T)
    for y in (1.67,1.817,1.964):box((s*.395,y,-.403),(.064,.055,.008),O)
for y in (.393,1.2,2.007):
    box((-.487,y,-.406),(.131,.144,.032),B)
    tube((-.536,y-.095,-.39),(-.536,y+.095,-.39),.029,steel,12)
    for j in [-.067,.067]:
        tube((-.536,y+j-.012,-.39),(-.536,y+j+.012,-.39),.032,D,12)
    for j in [-.044,.044]:bolt(-.461,y+j,-.426)
clip((0,1.743,-.406),.625,.441,.023,.031,B)
clip((0,1.743,-.425),.607,.418,.018,.026,W)
clip((0,1.743,-.441),.579,.39,.021,.022,'6d2d25')
label("00",(0,1.753,-.455),.382,.259,('ded5b4',1))
for s in (-1,1):
    for y in (1.592,1.89):bolt(s*.253,y,-.452,.009)
stamp((0,2.107,-.402),.502,.187,0)
clip((.300,1.105,-.404),.214,.471,.028,.038,B)
clip((.300,1.105,-.428),.197,.435,.028,.025,ink)
for y in (.978,1.233):tube((.306,y,-.427),(.306,y,-.494),.026,steel)
tube((.306,.958,-.496),(.306,1.251,-.496),.029,A)
tube((.306,.986,-.496),(.306,1.225,-.496),.033,collar)
for j in range(10):
    tube((.306,1.02+j*.019,-.496),(.306,1.026+j*.019,-.496),.035,ink)
box((.300,1.287,-.446),(.111,.027,.01),fault)
# A torn routing label, vertical fluting, inner service label visible after opening.
clip((-.156,1.127,-.4),.448,.199,.01,.016,B)
stamp((-.156,1.126,-.411),.424,.172,41)
for x in (-.389,-.266,.266,.389):
    box((x,1.16,-.318),(.054,1.81,.024),E)
for i in range(3):
    box((0,1.22+i*.091,-.311),(.373,.056,.042),D)
stamp((0,1.77,-.307),.473,.186,43,180)
objects=compile_parts({'Leaf':hinge})

# Preserve the UV island splits on the approved player model. Bake only the
# shell in rest pose, no player prefab, Animator or skinned rig in the station.
player=root/'Assets/Art/Characters/noname'
bpy.ops.import_scene.fbx(filepath=str(player/'noname_autorig.fbx'),use_anim=False)
source=next(o for o in scene.objects if o.type=='MESH' and o not in objects.values())
native=source.data
native.calc_loop_triangles()
coords=[]
for v in native.vertices:
    p=source.matrix_world @ v.co
    coords.append(V((.07-1.98*p.y,.14+1.98*p.z,.036-1.98*p.x)))
# A wrist cuff masks the cut. Weight a short neck area so the lens rises after repair.
skin=mat('bbc4c6')
nodes=skin.node_tree.nodes
image=nodes.new('ShaderNodeTexImage')
image.image=bpy.data.images.load(str(player/'Textures/Noname_BaseColor.png'))
skin.node_tree.links.new(image.outputs['Color'],nodes.get("Principled BSDF").inputs['Base Color'])
for key,pivot in [('Noname',V((0,0,0))),('Hand',V(socket))]:
    P=[];F=[];uvs=[];indices={}
    for tri in native.loop_triangles:
        center=sum((coords[i] for i in tri.vertices),V())/3
        if (key=='Hand')!=(center.x<-.175 and center.y<1.107 and center.y>.816):
            continue
        face=[]
        for i,j in zip(tri.vertices,tri.loops):
            if i not in indices:
                indices[i]=len(P)
                P.append(blender(coords[i]-pivot))
            face.append(indices[i])
            uvs.append(native.uv_layers.active.data[j].uv.copy())
        F.append(tuple(face))
    mesh=bpy.data.meshes.new(key)
    mesh.from_pydata(P,[],F)
    mesh.materials.append(skin)
    uv=mesh.uv_layers.new(name="UVMap")
    for i,xy in enumerate(uvs):uv.data[i].uv=xy
    for f in mesh.polygons:f.use_smooth=True
    mesh.update()
    ob=bpy.data.objects.new(key,mesh)
    scene.collection.objects.link(ob)
    ob.location=blender(pivot)
    objects[key]=ob
for o in list(scene.objects):
    if o not in objects.values():bpy.data.objects.remove(o,do_unlink=True)

# Match the 2022.3 Last Service mesh layout already used by Latch17.
# Store native assets so spawning a cabinet allocates no runtime Mesh or Material.
template=(root/'Assets/Art/Props/MetroReverse/Latch17.asset').read_text(encoding='utf8')
assert 'serializedVersion: 11' in template and '    _typelessdata:' in template
def fmt(v):
    return '{x: %.8g, y: %.8g, z: %.8g}' % tuple(v)
def write_mesh(key,ob):
    m=ob.data
    m.calc_loop_triangles()
    b=bytearray()
    t=bytearray()
    vertices={}
    pos=[]
    textured=key in ['Noname','Hand']
    for tri in m.loop_triangles:
        if textured:
            color=b'\xff\xff\xff\xff'
        else:
            name=m.materials[tri.material_index].name
            color=bytes.fromhex(name[:6])+bytes([int(name.split('_')[1])])
        for i,j in zip(tri.vertices,tri.loops):
            p=unity(m.vertices[i].co)
            n=unity(m.vertices[i].normal if textured else tri.normal)
            uv=m.uv_layers.active.data[j].uv if textured else [(0,0),(0,1),(1,1),(1,0)][(j-m.polygons[tri.polygon_index].loop_start)%4]
            row=struct.pack('<6f4s2f',*p,*n,color,*uv)
            if row not in vertices:
                vertices[row]=len(vertices)
                b.extend(row)
                pos.append(p)
            t.extend(struct.pack('<H',vertices[row]))
    low=V(tuple(min(v[i] for v in pos) for i in range(3)))
    high=V(tuple(max(v[i] for v in pos) for i in range(3)))
    aabb=(high-low)/2+V((.001,.001,.001))
    if key=='Noname':aabb.z+=.15
    values=dict(m_Name=key,indexCount=len(t)//2,vertexCount=len(pos),m_VertexCount=len(pos),
                m_Center=fmt((high+low)/2),m_Extent=fmt(aabb),m_DataSize=len(b),m_IndexBuffer=t.hex(),
                _typelessdata=b.hex(),m_IsReadable=0)
    assert len(t)%6==0 and len(b)==len(pos)*36
    data=template
    for prop,v in values.items():
        data,count=re.subn(r'(?m)^( *'+prop+r': ).*$',lambda m:m[1]+str(v),data)
        assert count
    (assets/(key+'.asset')).write_text(data,encoding='utf8',newline='\n')
    print(key,len(pos),'vertices',len(t)//6,'triangles',low,high)
if not preview_only:
    selected = {key for key in ('Housing', 'Badge') if '--'+key.lower()+'-only' in sys.argv}
    for key,ob in objects.items():
        if not selected or key in selected:
            write_mesh(key,ob)

# The Unity enamel shader samples the station plates by the vertex alpha byte.
# Map the same atlas on Blender's preview quads without copying the PNG.
leaf=objects['Leaf'].data
uv=leaf.uv_layers.new(name="Plate")
atlas=bpy.data.images.load(str(root/'Assets/Art/Props/MetroReverse/Plates.png'))
for m in leaf.materials:
    tile=int(m.name.split('_')[1])-10
    if tile<0:continue
    image=m.node_tree.nodes.new('ShaderNodeTexImage')
    image.image=atlas
    surface=m.node_tree.nodes.get('Principled BSDF')
    m.node_tree.links.new(image.outputs['Color'],surface.inputs['Base Color'])
    m.node_tree.links.new(image.outputs['Color'],surface.inputs['Emission Color'])
    surface.inputs['Emission Strength'].default_value=.38
    for poly in leaf.polygons:
        if leaf.materials[poly.material_index]!=m:continue
        for j,(u,v) in zip(poly.loop_indices,((0,0),(0,1),(1,1),(1,0))):
            uv.data[j].uv=((tile%8+.008+.984*u)/8,(7-tile//8+.008+.984*v)/8)

# Blender display replica. A reflected X axis keeps all lettering legible from +Y.
root_node=bpy.data.objects.new('00',None)
scene.collection.objects.link(root_node)
for ob in objects.values():ob.parent=root_node
root_node.scale=(-1,1,1)
# Display states are authored here for model inspection. Actual gameplay uses
# ClaimCabinet.SetRestored and does not depend on this timeline.
body=objects['Noname']
body.shape_key_add(name='Restored')
slump=body.shape_key_add(name='Disconnected')
for vertex in slump.data:
    x,y,z=unity(vertex.co)
    k=max(0,min(1,(y-1.765)/.085))
    angle=-.47*k*k*(3-2*k)
    c,s=cos(angle),sin(angle)
    vertex.co=blender((x,1.773+c*(y-1.773)-s*(z-.04),.04+s*(y-1.773)+c*(z-.04)))
scene.frame_end=96
for frame,name,angle,restored in [(1,'Sealed',0,False),(32,'Examine',105,False),
                                  (55,'Service',105,False),(80,'Restored',105,True)]:
    scene.timeline_markers.new(name,frame=frame)
    door=objects['Leaf']
    door.rotation_euler.z=-radians(angle)
    door.keyframe_insert('rotation_euler',frame=frame)
    hand=objects['Hand']
    hand.location=blender(socket if restored else cradle)
    hand.rotation_euler=(0,0,0) if restored else (0,-radians(176),radians(-68))
    hand.keyframe_insert('location',frame=frame)
    hand.keyframe_insert('rotation_euler',frame=frame)
    slump.value=0 if restored else 1
    slump.keyframe_insert('value',frame=frame)
scene.frame_set(40)
def aim(ob,target):ob.rotation_euler=(V(target)-ob.location).to_track_quat('-Z','Y').to_euler()
def light(key,p,watt,size,tint):
    data=bpy.data.lights.new(key,'AREA');data.energy=watt;data.size=size;data.color=tint
    o=bpy.data.objects.new(key,data);scene.collection.objects.link(o);o.location=p;aim(o,(0,0,1.26))
light('Top',(-1.7,1.67,3.6),104,1.4,(.56,.87,1))
light('Rim',(1.45,1.37,1.9),76,1.1,(1,.64,.47))
light('Fill',(.19,2,.66),31,1.1,(.46,.82,.87))
cam=bpy.data.objects.new('Record',bpy.data.cameras.new('Record'))
scene.collection.objects.link(cam)
cam.location=(-.655,4.91,1.561)
cam.data.lens=64
aim(cam,(.18,0,1.24))
scene.camera=cam
scene.world=bpy.data.worlds.new('After hours')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.034,.061,.079,1)
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.render.resolution_x=820;scene.render.resolution_y=928;scene.render.resolution_percentage=100
scene.render.filepath='//../../Library/ClaimCabinet/Open.png'
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
bpy.context.preferences.filepaths.save_version=0
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.overlay.show_overlays=False
            space.shading.color_type='MATERIAL'
            space.region_3d.view_perspective='CAMERA'
            space.region_3d.view_camera_zoom=4
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'ClaimCabinet.blend'),compress=True)
scene.render.filepath=str(stage/'Open.png')
bpy.ops.render.render(write_still=True)
scene.frame_set(1)
scene.render.filepath=str(stage/'Closed.png')
bpy.ops.render.render(write_still=True)
scene.frame_set(90)
scene.render.filepath=str(stage/'Restored.png')
bpy.ops.render.render(write_still=True)
