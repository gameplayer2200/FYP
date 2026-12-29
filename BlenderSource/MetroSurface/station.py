"""Rebuild the editable surface kit & the distant meshes in a factory-startup Blender process.
Run from project root after MetroSceneDev.SurfaceExport() and atlas.py. No external add-ons."""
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

def lod(p):
    with p.open('rb') as f:
        integer=lambda:unpack('<i',f.read(4))[0]
        data=[unpack('<5f',f.read(20)) for i in range(integer())]
        groups=integer()
        tris=[]; ids=[]
        for i in range(groups):
            for _ in range(integer()//3):
                tris.append(tuple(reversed(unpack('<3i',f.read(12)))))
                ids.append(i)
    m=bpy.data.meshes.new(p.stem)
    m.from_pydata([(x*100,z*100,y*100) for x,y,z,u,v in data],[],tris)
    for _ in range(groups):m.materials.append(None)
    uv=m.uv_layers.new()
    for i,poly in enumerate(m.polygons):
        poly.material_index=ids[i]
        for j in poly.loop_indices:uv.data[j].uv=data[m.loops[j].vertex_index][3:]
    bm=bmesh.new()
    bm.from_mesh(m)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=0.000003)
    bm.to_mesh(m)
    bm.free()
    obj=bpy.data.objects.new(m.name,m)
    bpy.context.collection.objects.link(obj)
    mod=obj.modifiers.new("Distance","DECIMATE")
    mod.ratio=0.12 if p.stem!='clipboard' else 0.065
    mod.use_collapse_triangulate=True
    dg=bpy.context.evaluated_depsgraph_get()
    low=obj.evaluated_get(dg).data
    write_mesh(low,'LOD_'+p.stem,groups,.01)
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.meshes.remove(m)

for file in sorted(out.glob('*.source')):lod(file)

atlas=bpy.data.materials.new("Metro enamel")
atlas.use_nodes=True
bsdf=atlas.node_tree.nodes.get("Principled BSDF")
for fn,slot in [('MetroSurface','Base Color'),('MetroSurfaceLight','Emission Color')]:
    node=atlas.node_tree.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(root/'Assets/Art/Props/MetroSurface'/(fn+'.png')))
    node.location=(-440,250 if fn=='MetroSurface' else -120)
    atlas.node_tree.links.new(node.outputs['Color'],bsdf.inputs[slot])
bsdf.inputs['Emission Strength'].default_value=.6
verts=[]; faces=[]; maps=[]

def quad(a,b,c,d,paint):
    i=len(verts)
    verts.extend([(x,z,y) for x,y,z in [a,b,c,d]])
    faces.append((i,i+1,i+2,i+3))
    if paint==20:
        l,t,r,b=1,577,158,766
    elif paint>=12:
        index=paint-12
        u=(index%2)*1024
        v=(index//2)*192
        l,t,r,b=u+2,v+2,u+1022,v+190
    else:
        l,t,r,b=paint*166+6,775,paint*166+160,1016
    maps.append([(x/2048,1-y/1024) for x,y in ((l,b),(r,b),(r,t),(l,t))])

def block(x,y,z,w,h,d,p,roll=0):
    def point(a,b,c):
        return (x+a*w*cos(roll)-b*h*sin(roll),y+a*w*sin(roll)+b*h*cos(roll),z+c*d)
    pts=[point(a*.5,b*.5,c*.5) for c in [-1,1] for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    for ix in [(0,1,2,3),(5,4,7,6),(4,0,3,7),(1,5,6,2),(3,2,6,7),(4,5,1,0)]:
        quad(*(pts[i] for i in ix),p)

def beam(x1,y1,x2,y2,z,w,d,p):
    block((x1+x2)/2,(y1+y2)/2,z,hypot(x2-x1,y2-y1),w,d,p,atan2(y2-y1,x2-x1))

def print_face(y,z,w,h,index,back=False):
    a=w/2*(-1 if back else 1)
    quad((-a,y-h/2,z),(a,y-h/2,z),(a,y+h/2,z),(-a,y+h/2,z),12+index)

def finish(key,placement):
    mesh=bpy.data.meshes.new(key)
    mesh.from_pydata(verts,[],faces)
    uv=mesh.uv_layers.new()
    for poly,coords in zip(mesh.polygons,maps):
        for j,xy in zip(poly.loop_indices,coords):uv.data[j].uv=xy
    mesh.materials.append(atlas)
    mesh.update()
    obj=bpy.data.objects.new(key,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=placement
    write_mesh(mesh,key,1)
    verts.clear();faces.clear();maps.clear()

def sign(y,width,front,back):
    h=width*.1875
    block(0,y,0,width+.22,h+.22,.34,0)
    block(0,y,0,width+.10,h+.10,.37,6)
    print_face(y,-.188,width,h,front)
    print_face(y,.188,width,h,back,True)
    block(0,y+h/2+.107,0,width+.34,.065,.52,2)
    block(0,y-h/2-.105,0,width+.18,.08,.38,1)
    for side in [-1,1]:
        x=side*(width/2+.096)
        block(x,y,0,.09,h+.13,.412,3)
        for yy in [-.19,0,.19]:
            block(x,y+yy,0,.065,.035,.42,5)
        for i in range(3):
            block(side*(.22+i*.35),y-h/2-.148,0,.32,.022,.15,8)

def span(key,offset,front,back,edge,top,width):
    sign(top-.74,width,front,back)
    block(0,top,0,edge*2+.3,.28,.64,0)
    block(0,top+.15,0,edge*2+.38,.052,.68,2)
    block(0,top-.14,0,edge*2+.1,.042,.69,3)
    for k in range(-6,7):
        block(k*.258,top,0,.174,.072,.66,1)
    for s in [-1,1]:
        x=edge*s
        # Twin cantilever ribs, with conduit clips, slotted base and inset light.
        block(x,top*.5,0,.22,top,.46,0)
        block(x+s*.15,top*.5,0,.074,top,.38,2)
        block(x-s*.11,top*.5,0,.086,top,.34,3)
        block(x,.51,0,.42,1.02,.59,1)
        block(x,.1,0,.48,.2,.66,6)
        block(x,1.04,0,.436,.07,.61,4)
        for j in range(5):block(x,.30+j*.109,0,.26,.046,.605,6)
        for z in [-.265,.265]:
            beam(x,top-1.32,s*(edge-1.05),top,z,.16,.12,1)
            beam(x,top-1.15,s*(edge-.92),top,z,.039,.136,4)
        block(x,top-1.55,0,.37,.16,.60,2)
        block(x,top-.28,0,.41,.81,.74,1)
        for j in range(4):block(x,top-.5+j*.148,0,.26,.055,.76,6)
        block(x,top-1.24,0,.156,.35,.49,7)
        for y in [1.5,1.97,2.44]:
            beam(x-.1*s,y-.06,x+.10*s,y+.06,0,.093,.49,4)
        block(s*width*.36,top-.21,0,.11,.37,.13,2)
        block(s*width*.4,top-.19,0,.06,.38,.10,4)
        # Isolated low safety markers follow the island around each support.
        for j in [-1,1]:
            for k in range(3):block(s*(edge-.42),.021,(k*.45+.65)*j,.105,.024,.29,5)
    finish(key,(offset,0,0))

span('GateSouth',0,2,1,2.67,4.21,4.19)
span('GateAux',8,3,1,2.45,3.93,3.86)

def wall_sign():
    sign(0,3.27,0,1)
    for s in (-1,1):
        x=s*1.887
        block(x,-1.495,0,.18,3.59,.316,0)
        block(x,-3.05,0,.287,.48,.389,1)
        block(x,-2.802,0,.29,.046,.40,4)
        block(x,-1.224,0,.196,.79,.343,3)
        block(x,-1.235,0,.067,.73,.351,7)
        block(x,.19,0,.245,.47,.381,2)
        for j in range(3):block(x,-2.18+j*.186,0,.19,.068,.327,4)
    block(0,.473,0,4.15,.173,.52,0)
    block(0,.568,0,4.182,.04,.55,3)
    for j in range(17):block((j-8)*.217,.473,0,.117,.061,.542,1)
    finish('StairHeader',(0,-5,3.29))

wall_sign()

# A canopy on the first span. Louvres, cable trays and bent rails frame the
# approach. The distant repeat stays open to distinguish the two locations.
for s in (-1,1):
    x=s*2.67
    block(x,4.20,2.86,.23,.295,6.35,0)
    block(x,4.362,2.86,.28,.041,6.38,2)
    block(x,4.067,2.86,.246,.061,6.33,3)
    for j in (0,1):
        block(x-s*(.32+.135*j),4.29,2.9,.075,.095,5.83,10 if j else 2)
    block(x,2.02,5.82,.23,4.04,.32,0)
    block(x,.44,5.82,.42,.88,.49,1)
    block(x,.885,5.82,.446,.062,.526,4)
    block(x,3.09,5.82,.266,.36,.37,3)
    block(x,2.02,5.82,.241,.88,.338,7)
    for z in (.69,2.45,4.21):
        block(x-s*.68,4.01,z+.19,.266,.188,1.55,1)
        block(x-s*.68,3.902,z+.19,.148,.033,1.376,8)
        for i in (-1,1):
            block(x-s*.68,3.997,z+.19+i*.74,.275,.198,.082,0)
    beam(x,3.02,x-s*1.38,4.20,5.82,.159,.22,1)
    beam(x,3.23,x-s*1.11,4.20,5.80,.041,.26,4)
    for k in range(8):
        for z in (-.28,6.11):
            block(x-s*.42,.023,z+(.22+k*.39)*(-1 if z<0 else 1),.094,.022,.16,3)
for z in (1.74,3.7,5.82):
    block(0,4.164,z,5.59,.192,.25,1)
    block(0,4.038,z,5.22,.064,.257,0)
for k in range(14):
    block(0,4.379,.48+k*.394,5.1,.07,.185,11)
finish('IslandRoof',(-8,0,0))

# The stairwell has a 0.814 rise/run ratio. Luminous markers are bolted into
# the right and left stringers, clear of the centre of the stair.
# Continuous dark steel straps under the studs follow the rake of the stairs.
for s in (-1,1):
    x=s*1.82
    for z,w,h,p in ((2.46,.188,.27,0),(2.46,.178,.036,3)):
        i0=len(verts)
        block(x,-.046 if p==0 else .10,z,w,h,4.89,p)
        for j in range(i0,len(verts)):
            a,b,c=verts[j]
            verts[j]=(a,b,c+.814*b)
for k in range(10):
    z=.36+k*.46
    y=.814*z+.112
    for s in (-1,1):
        x=1.82*s
        block(x,y,z,.144,.237,.25,0)
        block(x,y,z,.152,.152,.266,2)
        block(x,y,z,.164,.071,.278,7 if k%3 else 5)
        block(x,y-.116,z,.156,.024,.28,3)
finish('StairRun',(14,-5,0))

# Main distribution board, existing interactive cabinet stays in front of this bay.
sign(3.17,3.30,5,1)
for side in (-1,1):
    x=side*1.67
    block(x,1.62,.18,.34,3.24,.46,0)
    block(x,.36,.18,.48,.72,.53,1)
    block(x,1.68,-.065,.145,1.68,.075,4)
    for y in (1.1,1.26,1.42,2.05,2.21,2.37):block(x,y,-.114,.11,.088,.033,6)
    block(x,2.65,-.09,.19,.144,.086,8)
    for n in range(3):
        tx=x+side*(.24+.124*n)
        block(tx,1.11,.23,.085,2.2,.12,[3,2,10][n])
        beam(tx,2.21,tx-side*.43,2.64,.23,.092,.12,2)
    for y in (.52,1.75):block(x+side*.39,y,.22,.46,.096,.2,1)
    block(x,3.65,0,.46,.16,.46,3)
block(0,3.67,0,3.72,.125,.6,1)
# Replace the kit's printed placeholder with the bay number without changing the source.
block(.095,1.02,-.551,.518,.621,.009,6)
quad((-.156,.714,-.557),(.346,.714,-.557),(.346,1.326,-.557),(-.156,1.326,-.557),20)
finish('MainSupply',(8,-5,0))

# A low barricade at each face of the existing obstruction. In Blender the
# front reads left. Mirror its horizontal placement on the other side.
for direction,label,offset in [(-1,'BypassSouth',-8),(1,'BypassNorth',-12)]:
    block(0,.774,0,2.34,.553,.149,0)
    block(0,.774,0,2.28,.481,.16,6)
    for y in (.55,1.00):
        block(0,y,0,2.30,.041,.184,4)
    for x in [-.88,.88]:
        block(x,.326,0,.092,.65,.106,1)
        block(x,.08,0,.27,.16,.316,6)
        block(x,.235,0,.097,.099,.115,5)
        block(x,1.079,0,.164,.085,.159,2)
        block(x,1.156,0,.111,.095,.105,9)
    for j in range(6):
        x=(j-2.5)*.35
        for side in [-1,1]:
            beam(x+.09*direction,.776,x-.09*direction,.776+side*.145,-.093,.078,.035,8 if j%3==1 else 4)
    finish(label,(offset,-5,0))

# Paired ceramic fuse panels and cable chase. Narrow profile fits the L2 rail.
for s in [-1,1]:
    x=s*.44
    block(x,1.02,.01,.87,2.02,.59,0)
    block(x,1,-.32,.8,1.88,.066,3 if s==1 else 1)
    block(x,1.45,-.38,.65,.69,.086,6)
    for j in range(3):
        block(x+(j-1)*.18,1.53,-.432,.118,.24,.032,5)
        block(x+(j-1)*.18,1.55,-.451,.085,.113,.018,8 if j==2 else 2)
        block(x+(j-1)*.18,1.264,-.451,.07,.061,.026,7 if j==0 else 4)
    for j in range(5):block(x,.26+j*.096,-.366,.57,.036,.034,6)
    block(x,.89,-.39,.44,.099,.105,2)
    block(x,1.89,-.36,.64,.021,.028,4)
    block(x,.052,0,.91,.101,.75,6)
block(0,2.04,0,1.89,.079,.74,2)
for i in range(4):block((i-1.5)*.225,2.113,-.03,.118,.11,.47,6)
finish('FuseBank',(14,0,0))
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'MetroSurface.blend'),compress=True)

