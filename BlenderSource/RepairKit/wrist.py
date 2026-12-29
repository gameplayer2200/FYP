"""Exploded forearm service assembly. No character or gameplay components."""
import sys
from pathlib import Path
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'BlenderSource/MetroReverse'))
import hardparts as hp
from hardparts import *
loc=Path(__file__).parent
out=root/'Assets/Art/Props/FieldRepair'
out.mkdir(exist_ok=True,parents=True)
iron='354456';seal='121c29';alloy='9bafb8';ivory='e8e2cb';oil='e36a22';brass='cd8344';wire='ab4022';jade='2d8580';blue=('6ff5fb',1)
pivots={}
def mod(k,x,y=0,z=0):
    layer(k);pivots[k]=(x,y,z)
def shaft(x,l,r,c,y=0,z=0,n=48):
    tube((x-l/2,y,z),(x+l/2,y,z),r,c,n)
def hoop(x,w,r,t,c,n=48):
    # open centre fits a real axle
    vs=[];fs=[]
    for i in range(n):
        a=i*2*pi/n
        for u,v in [(-w/2,r-t),(w/2,r-t),(w/2,r),(-w/2,r)]:vs.append((x+u,v*cos(a),v*sin(a)))
        for j in range(4):
            k=i*4+j;q=i*4+(j+1)%4;fs.append((k,q,(q+4)%(4*n),(k+4)%(4*n)))
    part(vs,fs,c)
def radial(x,n,r,s,c):
    for i in range(n):
        a=2*pi*i/n;box((x,r*cos(a),r*sin(a)),s,c,Matrix.Rotation(a,3,'X'))
def pins(x,n,r,l,t,c):
    for i in range(n):
        a=2*pi*i/n;shaft(x,l,t,c,r*cos(a),r*sin(a),8)
mod('01_ArmCoupler',-.69)
shaft(-.75,.10,.105,iron);shaft(-.805,.020,.083,seal);shaft(-.694,.038,.141,alloy)
shaft(-.672,.012,.132,iron);shaft(-.659,.018,.095,seal);shaft(-.641,.052,.034,brass)
pins(-.661,8,.114,.021,.009,alloy);radial(-.747,16,.107,(.085,.013,.015),seal)
mod('02_WeatherSeal',-.58);hoop(-.58,.026,.126,.029,seal);hoop(-.566,.008,.115,.008,oil)
mod('03_Stator',-.40)
hoop(-.4,.18,.118,.029,iron)
for i in range(12):
    a=i*pi/6
    R=Matrix.Rotation(a,3,'X')
    for x in range(13):
        box((-.476+x*.0127,.117*cos(a),.117*sin(a)),(.011,.036,.045),brass if x%2 else wire,R)
    box((-.4,.090*cos(a),.09*sin(a)),(.17,.012,.055),alloy,R)
for x in (-.498,-.302):
    hoop(x,.02,.143,.058,iron);hoop(x+.012,.006,.127,.009,brass)
    pins(x+.011,12,.134,.008,.005,alloy)
mod('04_RotorSplined',-.18)
shaft(-.16,.245,.026,alloy);shaft(-.18,.106,.069,seal);radial(-.18,14,.07,(.10,.012,.02),jade)
shaft(-.116,.024,.05,iron);radial(-.068,10,.026,(.064,.008,.008),iron)
mod('05_ThrustBearing',.005)
hoop(.005,.036,.091,.019,alloy);hoop(.005,.035,.053,.019,iron);pins(.005,14,.062,.031,.012,brass)
mod('06_ReductionRing',.13)
hoop(.13,.047,.13,.024,iron);radial(.13,32,.105,(.046,.014,.011),alloy)
hoop(.154,.008,.127,.01,oil);radial(.13,12,.13,(.038,.014,.032),seal)
for j in range(3):
    a=j*2*pi/3+.16;y=.065*cos(a);z=.065*sin(a)
    mod('07_Planet_'+str(j+1),.224,y,z)
    shaft(.224,.043,.034,brass,y,z);shaft(.224,.057,.015,seal,y,z)
    shaft(.224,.064,.01,alloy,y,z)
    for i in range(14):
        b=i*pi/7;box((.224,y+.034*cos(b),z+.034*sin(b)),(.042,.009,.009),alloy,Matrix.Rotation(b,3,'X'))
mod('08_WristOutput',.36)
shaft(.355,.063,.11,iron);shaft(.39,.022,.086,alloy);shaft(.41,.042,.059,seal)
pins(.39,8,.097,.019,.008,brass);radial(.35,20,.109,(.043,.01,.013),seal)
mod('09_SlideRail',.51)
box((.51,0,0),(.088,.26,.122),ivory)
for z in (-.052,.052):box((.521,0,z),(.075,.280,.03),iron)
for y in (-.08,0,.08):shaft(.565,.02,.017,seal,y,0,8)
box((.51,0,-.071),(.042,.1,.012),oil)
for side in (1,-1):
    y=side*.18
    mod('10_Jaw_'+('Top' if side==1 else 'Bottom'),.61,y)
    box((.612,y,0),(.079,.11,.111),iron);box((.682,y,0),(.144,.071,.096),ivory)
    box((.781,y-side*.019,0),(.088,.068,.085),oil,Matrix.Rotation(-side*.39,3,'Z'))
    tube((.616,y,-.067),(.616,y,.067),.03,alloy,16)
    tube((.616,y,-.072),(.616,y,.072),.016,seal,6)
    mod('11_GripInsert_'+str(side),.771,y-side*.083)
    box((.771,y-side*.083,0),(.101,.024,.093),seal)
    for n in range(6):box((.733+n*.015,y-side*.096,0),(.008,.009,.09),alloy)
# Split covers with raised spine, hinge bosses and detachable fasteners
for side in (1,-1):
    y=.325*side
    mod('12_Shell_'+str(side),-.4,y)
    for i in range(-6,7):
        a=i*.219
        box((-.4,y+side*.155*cos(a),.155*sin(a)),(.251,.015,.035),ivory if abs(i)>1 else oil,Matrix.Rotation(side*a,3,'X'))
    for z in (-.159,.159):
        box((-.4,y+side*.026,z),(.278,.022,.043),iron)
        for x in [-.505,-.295]:
            tube((x,y,z),(x,y+.046*side,z),.015,alloy,12)
            mod('13_Bolt_'+str(len(pivots)),x,y+.115*side,z)
            tube((x,y+.081*side,z),(x,y+.139*side,z),.008,iron)
            tube((x,y+.139*side,z),(x,y+.151*side,z),.015,alloy,6)
            tube((x,y+.151*side,z),(x,y+.154*side,z),.007,seal,6)
            layer('12_Shell_'+str(side))
    for i in range(6):
        box((-.481+i*.032,y+.116*side,-.117),(.017,.047,.012),seal,Matrix.Rotation(-side*.75,3,'X'))
mod('14_BusBoard',.08,-.325)
box((.08,-.325,0),(.293,.145,.013),jade)
for i in range(14):box((-.043+.019*i,-.386,-.007),(.01,.021,.004),brass)
for x in (.018,.113):
    box((x,-.315,-.013),(.072,.064,.012),seal)
    for n in range(8):
        for s in (1,-1):box((x-.03+n*.008,-.315+s*.034,-.012),(.004,.009,.004),alloy)
for i in range(4):box((.193,-.357+i*.022,-.014),(.023,.011,.011),blue if i<2 else brass)
mod('15_PowerHarness',.113,.342)
for x in (-.042,.263):
    box((x,.334,0),(.058,.075,.064),iron)
    box((x,.334,-.034),(.03,.044,.009),oil)
    for j in (-1,0,1):shaft(x,.076,.007,brass,.334+j*.019,0,8)
for i,c in enumerate([oil,iron,jade]):
    v=[(.113+.125*cos(t*pi/24),.337+.023*(i-1)+.073*sin(t*pi/24),.045*sin(t*pi/12)) for t in range(25)]
    for p,q in zip(v,v[1:]):tube(p,q,.007,c,10)
objs=compile_parts(pivots,.0024)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out/'WristService.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False,add_leaf_bones=False)
bpy.ops.object.select_all(action='DESELECT')
sc=bpy.context.scene
sc.world=bpy.data.worlds.new('Slate');sc.world.color=(.022,.032,.052)
sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True
sc.render.resolution_x=1600;sc.render.resolution_y=1040;sc.render.resolution_percentage=100
sc.render.filepath=str(root/'Screenshots/MetroReverse/WristService.png')
def aim(o):o.rotation_euler=(V((0,0,0))-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,col in [((-1,2,3),120,(.88,.95,1)),((.8,-1,2),190,(.75,.88,1)),((2,1,-.7),95,(1,.78,.6))]:
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=power;o.data.color=col;o.data.size=1.6;aim(o)
bpy.ops.object.camera_add(location=(1.6,4.7,1.72));o=bpy.context.object
aim(o);sc.camera=o;o.data.type='ORTHO';o.data.ortho_scale=1.91
bpy.ops.wm.save_as_mainfile(filepath=str(loc/'WristService.blend'),compress=True)
print('MESH COUNT',len(objs),flush=True)
bpy.ops.render.render(write_still=True)
