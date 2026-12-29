"""Modular self-assembly robot and service cradle. Coordinates in station metres (x, z, height)."""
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
parts=[]
Y=99.03
U=9.79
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
    obj.location=(x,z,y)
    write_mesh(mesh,'Dock_'+name,1)
    parts.append(dict(key=name,group=group,x=x,y=Y+y,z=z,kind=typ))
    verts.clear();faces.clear();maps.clear()

# Small chamfered shells and instrument bezels. Axis Z faces the operator.
def barrel(x,z,y,r,d,p,n=12,axis='z',cut=1):
    def pt(i,s):
        a=2*pi*(i+.5)/n
        u,v=r*cos(a),r*sin(a)*cut
        if axis=='x':return (x+d*s/2,y+u,z+v)
        if axis=='y':return (x+v,y+d*s/2,z+u)
        return (x+u,y+v,z+d*s/2)
    for i in range(n):
        quad([pt(i,-1),pt(i+1,-1),pt(i+1,1),pt(i,1)],p)
    # Fill each disk with quads using the centre.
    for s in (-1,1):
        c=tuple((a+b)/2 for a,b in zip(pt(0,s),pt(n//2,s)))
        for j in range(n//2):
            q=[pt(2*j,s),pt(2*j+1,s),pt(2*j+2,s),c]
            quad(q if s==1 else q[::-1],p)

def case(x,z,y,w,d,h,p,bevel=.035):
    a=w/2;b=h/2;r=bevel
    shape=[(-a+r,-b),(a-r,-b),(a,-b+r),(a,b-r),(a-r,b),(-a+r,b),(-a,b-r),(-a,-b+r)]
    def pt(j,s):
        u,v=shape[j%8]
        return (x+u,y+v,z+d*s/2)
    for j in range(8):quad([pt(j,-1),pt(j+1,-1),pt(j+1,1),pt(j,1)],p)
    for s in (-1,1):
        for j in range(4):
            q=[pt(2*j,s),pt(2*j+1,s),pt(2*j+2,s),(x,y,z+d*s/2)]
            quad(q if s==1 else q[::-1],p)
# Fixed workstation. Steel backplate, two assembly guides and the inspection light.
box(0,0,0,2.74,.78,.48,0)
box(0,0,.47,2.92,.94,.13,2)
box(0,0,.59,2.8,.87,.04,1)
box(0,-.438,.6,2.68,.093,2.12,0)
for s in [-1,1]:
    box(1.346*s,-.34,.6,.14,.29,2.19,4)
    box(1.346*s,-.165,.63,.064,.09,2.09,2)
    for j in range(6):
        box(s*(.25+.137*j),.407,.125,.066,.04,.25,1)
    box(.958*s,-.319,.76,.54,.15,1.55,1)
    for j in range(9):box(.96*s,-.22,.855+j*.14,.5,.049,.027,0)
    box(1.23*s,-.193,1.07,.037,.044,.95,8)
    for j in range(4):box(s*(.56+.194*j),.48,.494,.109,.012,.093,7,r=31)
    for y in [1.24,1.56]:
        box(.81*s,-.19,y,1.04,.078,.081,2)
        box(.81*s,-.143,y+.025,1.04,.026,.025,3)
    box(.185*s,-.317,1.61,.09,.16,.86,2)
    box(.185*s,-.22,1.76,.027,.04,.71,6)
    box(.32*s,-.34,.783,.07,.17,.94,1)
    box(s*.293,-.27,1.188,.033,.075,.44,8)
    for j in range(4):box(s*(.69+j*.142),-.239,2.17,.081,.052,.022,7)
box(0,-.114,2.63,2.93,.79,.136,2)
box(0,.29,2.64,2.59,.031,.074,0)
box(0,.311,2.659,2.37,.023,.036,8)
for j in range(3):box(-.13+j*.13,.44,.245,.078,.054,.06,8 if j==1 else 7)
box(0,-.204,1.125,.32,.386,.42,2)
finish('Bench')
# The torso stays secured to the armature while the four subassemblies are parked.
case(0,0,1.38,.56,.375,.444,2,.067)
case(0,.175,1.37,.506,.136,.384,17,.063)
case(0,.245,1.38,.444,.04,.314,0,.048)
for r,z,p in [(.154,.27,2),(.13,.282,4),(.104,.299,8),(.078,.307,0),(.039,.323,8)]:barrel(0,z,1.38,r,.026,p,16)
for s in [-1,1]:
    barrel(.283*s,0,1.466,.091,.16,3,12,'x')
    for j in range(3):box(.18*s,.27,1.319+j*.05,.037,.018,.013,6)
    for y in [1.226,1.514]:barrel(.177*s,.259,y,.013,.021,3,8)
    box(.193*s,0,1.137,.099,.324,.044,7)
barrel(0,0,1.639,.111,.15,2,12,'y')
barrel(0,0,1.642,.116,.029,8,12,'y')
finish('Core',origin=(0,1.38,0))
# Optical head. Offset eye pair, antenna mast, rangefinder and speaker fins.
case(0,0,1.849,.62,.396,.334,17,.056)
case(0,.194,1.855,.583,.061,.264,1,.046)
case(0,.23,1.855,.538,.044,.221,18,.042)
for x,r in [(-.108,.092),(.113,.066)]:
    for m,z,p in [(1,.262,2),(.83,.273,0),(.69,.286,8),(.38,.293,5)]:
        barrel(x,z,1.863,r*m,.018,p,16)
    box(x-.012,.308,1.872,.018,.013,.018,9)
for s in [-1,1]:
    barrel(.324*s,0,1.846,.111,.063,6,12,'x')
    barrel(.355*s,0,1.846,.069,.022,2,12,'x')
    box(.227*s,0,2.013,.072,.26,.02,2)
for j in range(5):box(-.065+j*.032,.215,1.705,.018,.022,.037,1)
barrel(-.235,-.075,2.121,.014,.199,2,8,'y')
barrel(-.235,-.075,2.223,.028,.052,10,8,'y')
finish('Optics',origin=(0,1.847,0))
# Tool arms use different claws. Piston, elbow drum and shoulder ring in each unit.
for s,name in [(-1,'Clamp'),(1,'Probe')]:
    x=s*.432
    case(x,0,1.47,.235,.36,.243,6 if s<0 else 5)
    barrel(x,.191,1.465,.097,.066,0)
    barrel(x,.235,1.465,.071,.027,2)
    barrel(x,.258,1.465,.036,.023,8)
    for dx in [-.048,.048]:barrel(x+dx,0,1.282,.03,.219,3,8,'y')
    case(x,.032,1.167,.186,.257,.251,17)
    for j in range(3):box(x,.165,1.112+j*.044,.131,.02,.022,1)
    barrel(x,.045,1.026,.085,.085,1,12,'y')
    if s<0:
        for dx in [-1,1]:
            box(x+dx*.075,.059,.883,.038,.094,.128,2,r=dx*14)
            box(x+dx*.057,.059,.862,.064,.094,.049,7)
    else:
        barrel(x,.064,.94,.06,.103,2,8,'y')
        barrel(x,.064,.874,.04,.043,8,8,'y')
        barrel(x,.064,.82,.018,.072,3,8,'y')
    finish(name,origin=(x,1.323,.025))
# Twin caterpillar drive. Tread blocks and rollers are integral to this cartridge.
case(0,0,1.034,.513,.409,.193,4,.043)
case(0,.218,1.036,.248,.066,.123,0,.02)
for j in range(4):box(-.075+j*.05,.262,1.013,.027,.024,.043,8)
for s in [-1,1]:
    x=s*.188
    case(x,0,1.007,.165,.536,.218,0,.021)
    for z in [-.18,0,.18]:
        barrel(x,z,1,.107,.19,1,12,'x')
        barrel(x,z,1,.071,.198,6,12,'x')
    for j in range(5):
        box(x,.285,.915+j*.046,.175,.045,.021,2)
        box(x,-.22+j*.111,.88,.178,.07,.026,1)
finish('Drive',origin=(0,1.003,0))
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'ServiceRobot.blend'),compress=True)
