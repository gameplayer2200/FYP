"""XR17. Dimensional machine parts in mm, built with editable Blender meshes.
Blender 5.3. Run with --background --factory-startup --python xr17.py .
The interactive bridge also supports building the meshes into a new isolated scene.
"""
import bpy, bmesh, os, sys, json, math, random
from math import sin,cos,pi,radians,degrees,sqrt
from mathutils import Vector as V, Matrix
from pathlib import Path
root=Path(__file__).resolve().parents[2]
src=Path(__file__).resolve().parent
review=root/'Screenshots/HardSurface'
review.mkdir(exist_ok=True,parents=True)
output=root/'Assets/Art/Props/FieldRepair'
live=not bpy.app.background
if not live:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    sc=bpy.context.scene
else:
    sc=bpy.data.scenes.new("XR17 | Field service")
    bpy.context.window.scene=sc
sc.name='XR17 | Field service'
sc.unit_settings.system='METRIC'
sc.unit_settings.length_unit='MILLIMETERS'
random.seed(1704)
catalog={}
def finish(name,h,m,r,e=0):
    a=bpy.data.materials.new('XR_'+name)
    a.use_nodes=True
    rgb=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))
    a.diffuse_color=(*rgb,1)
    n=a.node_tree.nodes;l=a.node_tree.links
    bs=n.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*rgb,1)
    bs.inputs['Metallic'].default_value=m
    bs.inputs['Roughness'].default_value=r
    bs.inputs['Coat Weight'].default_value=.18
    bs.inputs['Coat Roughness'].default_value=.25
    if e:
        bs.inputs['Emission Color'].default_value=(*rgb,1);bs.inputs['Emission Strength'].default_value=e
    elif name not in ('BlackPrint','Stamp','Rubber'):
        noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=370
        noise.inputs['Detail'].default_value=2
        noise.location=(-690,-180)
        rem=n.new('ShaderNodeMapRange');rem.inputs['To Min'].default_value=r-.078;rem.inputs['To Max'].default_value=r+.049;rem.location=(-415,-130)
        l.new(noise.outputs['Fac'],rem.inputs[0]);l.new(rem.outputs[0],bs.inputs['Roughness'])
        bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.097;bump.inputs['Distance'].default_value=.000042;bump.location=(-200,-330)
        l.new(noise.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],bs.inputs['Normal'])
    catalog[name]=[h,m,r,e]
    return a
Fe=finish('Gunmetal','445366',.88,.316)
D=finish('Oxide','28313e',.73,.31)
Bk=finish('BlackPrint','10171d',.14,.46)
Seal=finish('Rubber','151d26',.05,.57)
Ti=finish('Titanium','92a1ac',.91,.29)
Edge=finish('Nickel','c9d1d2',.94,.224)
C=finish('Copper','b76536',.91,.24)
Br=finish('Alloy','cf9b56',.88,.281)
Shell=finish('Ceramic','ccd1c6',.43,.33)
Paint=finish('WarmGrey','7e898c',.57,.38)
Ink=finish('Stamp','e3e6d7',.04,.49)
O=finish('Rescue','e55419',.43,.296)
PCB=finish('Enamel','145455',.46,.35)
Ice=finish('Monitor','3ce8ef',.12,.21,3.1)
Amber=finish('Locator','ffa242',.16,.23,2.75)
X=V((1,0,0));Y=V((0,1,0));Z=V((0,0,1))
def N(a):return V((0,-cos(a),sin(a)))
def T(a):return V((0,sin(a),cos(a)))
def P(x,r,a):return x*X+r*N(a)
jobs={}
def module(name,pivot,move,order):
    global data
    data=([],[],[])
    jobs[name]=(data,V(pivot),V(move),order)
def shape(v,f,mat):
    vs,fs,ms=data;o=len(vs)
    vs.extend(v);fs.extend(tuple(o+j for j in face) for face in f);ms.extend([mat]*len(f))
def line(p,q,r,mat,n=12,r2=None):
    a=V(p);b=V(q);t=b-a
    u=t.orthogonal().normalized();v=t.normalized().cross(u)
    vs=[c+(u*cos(i*2*pi/n)+v*sin(i*2*pi/n))*w for c,w in [(a,r),(b,r2 if r2!=None else r)] for i in range(n)]
    shape(vs,[tuple(range(n-1,-1,-1)),tuple(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,i+n) for i in range(n)],mat)
def extrude(p,u,v,poly,h,mat):
    w=u.cross(v).normalized()*h/2
    vs=[V(p)+u*x+v*y+s*w for s in (-1,1) for x,y in poly];n=len(poly)
    shape(vs,[tuple(range(n-1,-1,-1)),tuple(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,i+n) for i in range(n)],mat)
def panel(p,u,v,w,h,d,mat,ch=0):
    x=w/2;y=h/2;k=min(x*.91,y*.91,ch)
    poly=[(-x,-y),(x,-y),(x,y),(-x,y)] if not k else [(-x+k,-y),(x-k,-y),(x,-y+k),(x,y-k),(x-k,y),(-x+k,y),(-x,y-k),(-x,-y+k)]
    extrude(V(p),u,v,poly,d,mat)
def pad(x,r,theta,w,h,d,mat,k=0):
    a=radians(theta);panel(P(x,r,a),X,T(a),w,h,d,mat,k)
def shell(profile,m,a0=0,a1=360,n=64,center=(0,0,0)):
    full=(a1-a0)==360;nx=len(profile);c=V(center)
    angles=[radians(a0+(a1-a0)*i/n) for i in range(n+int(not full))]
    vs=[c+P(x,r,a) for a in angles for x,r in profile];fs=[]
    for i in range(n):
        for j in range(nx):
            k=nx*i+j;h=nx*i+(j+1)%nx
            fs.append((k,h,(h+nx)%len(vs),(k+nx)%len(vs)))
    if not full:fs.extend([tuple(reversed(range(nx))),tuple(range(nx*n,nx*(n+1)))])
    shape(vs,fs,m)
def band(x,w,r,bore,m,lo=0,hi=360,n=64,c=(0,0,0)):
    shell([(x-w/2,bore),(x-w/2,r),(x+w/2,r),(x+w/2,bore)],m,lo,hi,n,c)
def trim(x,w,r,m,lo=0,hi=360,n=64):
    band(x,w,r,r-1.6,m,lo,hi,n)
def screw(p,n,r=3.4):
    v=V(p)
    line(v-.7*n,v+.44*n,r*1.32,Bk,14)
    line(v+.35*n,v+1.23*n,r,Ti,12)
    line(v+1.21*n,v+1.41*n,r*.51,Bk,6)
def radial(x,r,a,sz=3.4):
    b=radians(a);screw(P(x,r,b),N(b),sz)
def bolts(x,r,n,sign=1,size=3.2):
    for i in range(n):screw(P(x,r,i*2*pi/n),sign*X,size)
def tooth(x,width,r,num,height,mat,center=(0,0,0),internal=False):
    c=V(center);s=-1 if internal else 1
    for i in range(num):
        a=i*pi*2/num
        ps=[c+N(a+k*2*pi/num)*(r+v*s) for k,v in [(-.32,-.7),(-.216,height*.68),(-.134,height),(.134,height),(.216,height*.68),(.32,-.7)]]
        extrude(X*x,Y,Z,[(p.y,p.z) for p in ps],width,mat)
def cable(points,r,m,n=8):
    pts=[V(t) for t in points];vs=[];faces=[]
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        u=t.orthogonal().normalized() if not i else t.cross(v).normalized()
        v=u.cross(t).normalized()
        vs.extend(p+(u*cos(j*pi*2/n)+v*sin(j*pi*2/n))*r for j in range(n))
        if not i:continue
        for j in range(n):
            k=n*(i-1)+j;h=n*(i-1)+(j+1)%n;faces.append((k,h,h+n,k+n))
    shape(vs,faces,m)
font=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
def label(word,p,u,v,h,mat,curve=0):
    f=bpy.data.curves.new('Typeset','FONT');f.body=word;f.align_x='CENTER';f.align_y='CENTER';f.font=font;f.size=h*1.37;f.resolution_u=3
    ob=bpy.data.objects.new('etch',f);sc.collection.objects.link(ob)
    bpy.context.view_layer.update()
    temp=ob.to_mesh()
    def point(q):
        a=q.co.x;b=q.co.y
        return V(p)+a*u+b*v-(b*b/(2*curve) if curve else 0)*u.cross(v)
    shape([point(q) for q in temp.vertices],[list(t.vertices) for t in temp.polygons],mat)
    ob.to_mesh_clear();bpy.data.objects.remove(ob,do_unlink=True);bpy.data.curves.remove(f)
def stamp(s,x,r,deg,h,m):
    a=radians(deg);label(s,P(x,r,a),X,T(a),h,m,r)
# 01 | bayonet and splined socket
module("01_ArmCoupler",(-316,0,0),(-383,0,0),1)
shell([(-362,43),(-362,63),(-355,71),(-343,71),(-336,81),(-322,81),(-317,96),(-301,96),(-297,90),(-287,90),(-287,32),(-300,32),(-311,43)],Fe)
band(-350,8,73,69,Edge);band(-325,6,83,76,D)
trim(-302,3,96.8,Edge);band(-286,4,61,32,Ti)
band(-281,6,40,33,Br);tooth(-304,18,35,24,4,Br,internal=True)
for j in range(12):
    a=j*30;pad(-332,81.3,a,19,22,6,D,3)
    pad(-332,84.6,a,9,13,1.2,Paint,2)
    shell([(-320,95),(-310,100),(-304,100),(-304,94)],Ti,a+2,a+26,7)
    radial(-311,100,a+14,3)
    screw(P(-286.5,78,radians(a)),X,3.9)
    line(P(-287,50,radians(a)),P(-280,50,radians(a)),2.1,Br,10)
trim(-322,2,85,Ice)
# 02 | pressure seal
module("02_WeatherSeal",(-280,0,0),(-337,0,0),1)
shell([(-287,68),(-287,93),(-284,97),(-280,97),(-280,93),(-276,93),(-274,89),(-274,68)],Seal)
band(-278,3.4,96,91,Br)
# 03 | slotted cage and individually routed copper windings
module("03_Stator",(-183,0,0),(-229,0,0),2)
band(-180,146,67,59,Fe)
for i in range(12):
    a=radians(i*30)
    shell([(-265,83),(-259,93),(-104,93),(-96,85),(-96,80),(-265,80)],D,i*30+12,i*30+18,3)
    for k in range(3):
        u=67.8+k*6.85
        for j in range(3):
            points=[]
            h=14-j*2.73;w=83.5-j*2.73;b=7-j*1.45
            for x,y,offset in [(w-b,h-b,0),(-w+b,h-b,90),(-w+b,-h+b,180),(w-b,-h+b,270)]:
                for f in range(5):
                    theta=radians(offset+f*22.5)
                    points.append(P(-180+x+b*cos(theta),u,a)+T(a)*(y+b*sin(theta)))
            cable(points+[points[0]],1.28,C if j else Br,6)
    for k in [-238,-121]:
        pad(k,85,i*30,8,34,3.2,Seal,1)
    pad(-180,58.7,i*30,134,16,3.1,Ti,1.5)
    for t in [-15,15]:pad(-180,91.65,i*30+t,102,3.5,3.2,Fe,1)
for x in (-266,-94):
    band(x,14,95,59,Fe);trim(x,4,96,Ti)
    band(x+6.5,3,80,73,Br);bolts(x+7,87,12,1,2.7)
for x in (-212,-152):
    band(x,7,92,86,D);trim(x,2,93,Ti)
# 04 | keyed rotor and sun pinion
module('04_RotorSplined',(-153,0,0),(-39,0,0),3)
line((-281,0,0),(-5,0,0),18,Ti,48)
band(-183,134,53,18,Fe)
for i in range(12):
    shell([(-249,51),(-246,55),(-118,55),(-116,51)],Ti,30*i+2,30*i+28,7)
    pad(-182,55,30*i+15,103,5,1,D,1)
for x in (-252,-113):
    band(x,9,57,20,D);trim(x,4,58,Br);bolts(x+4.5,44,8,1,2.95)
band(-96,13,31,17,Ti);band(-102,4,37,26,Fe)
line((-108,0,0),(-91,0,0),42,Fe,36,29)
band(-28,38,21,17,Edge);tooth(-28,36,21,16,4.7,Ti)
line((-6,0,0),(-1,0,0),12,D,24)
line((-1,0,0),(0,0,0),8,Bk,6)
# 05 | bearing carrier
module('05_ThrustBearing',(-72,0,0),(7,0,0),4)
shell([(-86,48),(-86,89),(-81,94),(-60,94),(-57,87),(-57,48)],Ti)
band(-70,28,31,18.5,Fe);band(-72,25,51,47,Fe)
trim(-70,15,94.8,D);trim(-68,2,95,Ice)
for j in range(16):
    a=j*pi/8
    c=P(-71,39,a)
    shell([(-7,0),(-6,4),(-3,6.8),(0,7.4),(3,6.8),(6,4),(7,0)],Edge,n=12,center=c)
    b=22.5*j
    band(-56,4,75,61,D,b+3,b+18,6)
    if j%2:radial(-70,95,b,3)
band(-55,3,56,52,Br);bolts(-56.7,83,12)
# 06 | internally toothed ring with index dial
module('06_ReductionRing',(-24,0,0),(84,0,0),4)
shell([(-55,84),(-55,97),(-49,103),(-38,103),(-33,98),(-9,98),(0,102),(6,99),(6,84)],D)
tooth(-25,47,84,56,5.4,Ti,internal=True)
band(4,6.2,99,83,Ti);trim(-42,5,104,Br);trim(-32,3,99,Ice)
for i in range(72):
    pad(-19,98.7,5*i,13 if i%6==0 else 5.8,1.58,.92,Ink if i%6 else O)
bolts(7.2,92,12,1,2.5)
# 07 | three planetary gears fit the actual tooth pitch
for j in range(3):
    c=N(j*2*pi/3+.17)*51.73
    module('07_Planet_'+str(j+1),c-26*X,(168,0,0),5)
    band(-25,40,26,8.1,Ti,n=32,c=c)
    tooth(-25,38,26,20,4.83,Edge,c)
    band(-5,3,18,8.1,D,n=32,c=c);band(-3,4,12.33,8.1,Br,n=28,c=c)
    for k in range(6):line(P(-4,15.1,k*pi/3)+c,P(-2,15.1,k*pi/3)+c,2.28,Bk,10)
module('08_WristOutput',(34,0,0),(214,0,0),5)
shell([(8,17),(8,97),(14,99),(22,99),(32,89),(32,77),(49,73),(55,79),(64,79),(64,17)],Ti)
for j in range(3):
    c=N(j*2*pi/3+.17)*51.73
    line(c-X*41,c+X*41,7.96,Fe,18)
    screw(c+X*40,X,6)
for a in range(0,360,30):
    pad(18,97,a,17,26,9,D,4);radial(17,101.6,a,3)
trim(39,9,77,D);trim(42,3,77.5,Ice)
band(65,5,64,16,D);bolts(64,71,12)
band(58,9,81,76,Fe);trim(59,3,82,O)
# 09 | hollow guide, two hardened rails and a ball screw
module('09_SlideRail',(104,0,0),(298,0,0),5)
panel((86,0,0),Y,Z,135,188,39,Fe,25)
panel((105,0,0),Y,Z,142,211,15,Paint,22)
panel((114,0,0),Y,Z,125,188,6,D,19)
for a in (-1,1):
    line((123,36*a,-94),(123,36*a,94),7,Edge,20)
    panel((101,0,100*a),X,Y,68,120,18,Fe,9)
    panel((97,0,111*a),X,Y,49,94,5,Shell,8)
    for y in [-36,36]:screw(V((98,y,113*a)),a*Z)
    panel((90,a*65,0),X,Z,32,132,7,D,6)
    for i in range(6):
        panel((90,a*69,-48+i*17),X,Z,19,4,1.8,Ti,1)
    for z in (-77,77):screw(V((91,a*65,z)),Y*a,4)
line((123,0,-97),(123,0,97),10,Fe,24)
for j in range(-15,16):line((123,0,6*j),(123,0,6*j+2),11,Ti,16)
panel((128,0,0),Y,Z,119,19,29,D,3)
panel((144,0,0),Y,Z,85,8,3,Ice,1)
# 10 | machined upper/lower parallelogram grippers
for sign in (1,-1):
    S=Z*sign
    def pt(x,y,h):return V((x,y,h*sign))
    def plate(poly,y,t,m):extrude((0,y,0),X,S,poly,t,m)
    module('10_Jaw_'+('Top' if sign==1 else 'Bottom'),pt(154,0,57),pt(363,0,42),6)
    panel(pt(142,0,58),Y,S,115,63,28,D,9)
    panel(pt(157,0,58),Y,S,121,59,12,Ti,8)
    for side in [-1,1]:
        y=side*36
        plate([(150,34),(176,32),(196,49),(250,60),(265,72),(260,92),(223,100),(178,90),(150,76)],y,19,Fe)
        plate([(161,37),(180,38),(207,63),(241,65),(253,86),(227,97),(174,84),(161,73)],side*46,6,Shell)
        plate([(170,48),(178,45),(199,68),(225,71),(235,85),(211,86),(177,76)],side*49.2,2,D)
        plate([(184,65),(210,78),(217,79),(193,68)],side*50.4,1.7,Ice)
        plate([(156,46),(175,38),(199,27),(263,33),(289,52),(277,65),(244,48),(197,43),(169,60)],side*23,11,Ti)
        plate([(235,96),(221,73),(236,47),(276,41),(295,28),(335,28),(340,47),(295,71),(273,91)],side*32,23,D)
        plate([(238,96),(228,76),(242,54),(275,51),(304,36),(325,44),(274,85)],side*45,6,Shell)
        plate([(260,74),(301,51),(309,53),(273,78)],side*48.5,2,O)
        for x,z,r in [(169,60,13),(243,76,12),(268,55,8.4),(302,44,5)]:
            line(pt(x,24*side,z),pt(x,52*side,z),r,Fe,24)
            line(pt(x,52*side,z),pt(x,54*side,z),r*.86,Ti,20)
            line(pt(x,54*side,z),pt(x,55*side,z),r*.52,Br if x==169 else Bk,6)
    for x,z in [(169,60),(243,76)]:line(pt(x,-39,z),pt(x,39,z),9,Ti,20)
    line(pt(156,0,83),pt(212,0,90),11,Fe,18)
    line(pt(210,0,90),pt(223,0,92),13,Br,18)
    line(pt(218,0,91),pt(261,0,96),7.3,Edge,18)
    line(pt(259,-44,94),pt(259,44,94),8,Fe,20)
    plate([(266,33),(277,26),(341,26),(341,47),(309,58),(283,56)],0,61,Fe)
    module('11_GripInsert_'+str(sign),pt(312,0,22),pt(407,0,16),6)
    panel(pt(312,0,21),X,Y,66,65,11,Br,5)
    panel(pt(312,0,15),X,Y,67,66,6,Seal,4)
    for j in range(8):panel(pt(284+8*j,0,11),X,Y,4.7,62,4,Ti,1.4)
    for a in [-1,1]:
        for b in [293,332]:screw(pt(b,32.4*a,21),a*Y,2.45)
# 12 | split CNC shroud: asymmetric raised shoulders, actual vent openings and inset printed scales
for sign in (1,-1):
    module('12_Shell_'+str(sign),(-135,0,sign*69),(-193,0,sign*221),0)
    def panelarc(poly,mat,lo,hi,n=44):
        shell(poly,mat,min(sign*lo,sign*hi),max(sign*lo,sign*hi),n)
    panelarc([(-279,98),(-279,107),(-274,111),(-246,111),(-241,106),(-31,106),(-25,110),(1,110),(6,104),(6,98)],Fe,2,178)
    panelarc([(-247,105),(-242,111),(-222,115),(-149,115),(-139,112),(-60,112),(-50,109),(-40,105)],Shell,8,169)
    panelarc([(-258,110),(-255,113),(-247,113),(-246,110)],D,4,176)
    panelarc([(-272,111),(-269,113.2),(-264,113.2),(-264,111)],O,5,175)
    for a in [5,175]:
        pad(-137,107,sign*a,262,13,9,D,4)
        pad(-112,112,sign*a,95,3,1.6,Ice)
    panelarc([(-139,110),(-139,113),(-133,116),(-70,116),(-66,111)],D,14,64)
    for k in range(7):
        lo=-135+k*9.6
        panelarc([(lo,115),(lo,118),(lo+4.8,118),(lo+7,115)],Paint,17,60,15)
    panelarc([(-243,112),(-237,116),(-149,116),(-142,112)],D,14,46)
    panelarc([(-236,116),(-236,117),(-232,117),(-232,116)],O,16,44,9)
    stamp('XR-17',-189,116.6,sign*32,19,Ink)
    stamp('WRIST  /  ACTUATOR',-189,116.8,sign*(19.8 if sign==1 else 43.5),5.1,Ink)
    panelarc([(-46,106),(-42,111),(-28,112),(-25,106)],O,8,158)
    for j in range(10):
        a=sign*(18+11*j)
        pad(-35,112.2,a,9,2.6,1.2,D if j%3 else Ink)
    for a in [12,64,127,168]:
        for x in [-259,-14]:radial(x,(110 if x==-14 else 111),a*sign,3.6)
    for a in (81,119):
        panelarc([(-210,114),(-205,119),(-173,119),(-165,113)],Ti,a,a+13)
    stamp('S E R V O   /   1 7',-196,115.86,sign*57,6,Bk)
    for i in range(19):pad(-223+i*2.85,115.75,sign*64,random.uniform(.6,2.1),7,.5,Bk)
    for x in (-212,-63):
        for y in (-1,1):
            panel((x,107*y,sign*12.5),X,Y,37,28,19,Fe,5)
            line((x,108*y,sign*22),(x,108*y,sign*24),8,Seal,16)
    # Two diagonal pairs of captured fasteners per half
    for j,(x,y) in enumerate([(-212,-1),(-63,-1),(-212,1),(-63,1)]):
        module('13_Captive_'+str(sign)+'_'+str(j),(x,108*y,sign*22),(-193,0,sign*274),0)
        d=V((x,108*y,0));v=sign*Z
        line(d+v*4,d+v*25,4.2,Ti,14)
        line(d+v*24,d+v*31,7,Ti,16)
        line(d+v*31,d+v*31.3,3.8,Bk,6)
        for i in range(6):line(d+v*(4+i*2.6),d+v*(5+i*2.6),4.9,Fe,10)
# 14 | radial controller with plated edge connector and exposed ICs
module('14_BusBoard',(-18,-99,72),(209,-6,171),0)
a=.63;u=N(a);t=T(a)
def pc(x,y,h):return P(x,127+h,a)+t*y
panel(pc(-24,0,-2),X,t,155,67,12,Fe,9)
panel(pc(-23,0,5),X,t,147,60,3,PCB,7)
for x in [-70,-21,13]:
    for i in range(10):
        for s in (-1,1):
            panel(pc(x-11+i*2.5,s*13.3,7.2),X,t,1.03,5.2,1.6,Br)
            panel(pc(x-11+i*2.5,s*18,6.65),X,t,.54,7,.13,Br)
    panel(pc(x,0,9.1),X,t,26,23,4.5,Bk,1.5)
    label('SYS' if x==-70 else 'RX',pc(x,0,11.48),X,t,4.27,Paint)
for x in [-90,39]:
    for s in (-1,1):screw(pc(x,s*20,7),u,2.3)
for j in range(12):panel(pc(-72+7.4*j,-26,6.73),X,t,5,7,1,Br)
for j in range(5):panel(pc(36,-8+j*4.3,9),X,t,8,2.4,5,Ice if j<4 else Amber)
# Mounting brackets reach the curved body
for x in (-85,35):panel(pc(x,0,-12),X,t,15,44,15,D,3)
module('15_PowerHarness',(-98,-81,-81),(281,0,-169),0)
for j,x in enumerate([-205,9]):
    panel((x,-93,-85),X,Z,49,49,35,D,6)
    panel((x,-109,-85),X,Z,41,31,6,Fe,4)
    for q in [-1,0,1]:
        line((x+q*11,-110,-85),(x+q*11,-116,-85),4,Br,12)
    for y in (-94,-81):
        for z in (-78,-91):line((x,y,z),(x+(-1 if j else 1)*28,y,z),6,Ti,12)
for j,material in enumerate([Seal,D,O,Seal]):
    pts=[(-184+172*i/38,-93+8*(j-1.5)+5*sin(i*pi/19),-84-42*sin(pi*i/38)-3*j) for i in range(39)]
    cable(pts,3.76,material,10)
for x in [-155,-103,-47]:
    z=-88-42*sin((x+184)*pi/172)
    panel((x,-93,z),X,Y,12,36,14,Fe,3)
    panel((x,-111,z),X,Z,10,8,2.1,Br,2)
# Assemble mechanical modules, keep all pivots and moving subassemblies distinct
objs=[];clip={}
for name,((verts,faces,mats),pivot,move,order) in jobs.items():
    me=bpy.data.meshes.new(name)
    me.from_pydata([(V(v)-pivot)*.001 for v in verts],[],faces)
    indexes={}
    for m in dict.fromkeys(mats):
        indexes[m]=len(indexes);me.materials.append(m)
    for poly,m in zip(me.polygons,mats):poly.material_index=indexes[m]
    me.update()
    bm=bmesh.new();bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    for e in bm.edges:e.smooth=e.is_manifold and e.calc_face_angle(3.14)<.48
    for face in bm.faces:face.smooth=True
    bm.to_mesh(me);bm.free();me.update()
    o=bpy.data.objects.new(name,me);sc.collection.objects.link(o)
    objs.append(o);o.location=pivot*.001
    be=o.modifiers.new('Edge break','BEVEL');be.angle_limit=.52;be.width=.00084;be.segments=2
    be.use_clamp_overlap=False;be.harden_normals=True
    be.width=.00028 if name.startswith(('13','14','03','05','12')) else .00049
    we=o.modifiers.new('Face normals','WEIGHTED_NORMAL');we.keep_sharp=True
    o['service_part']=name;o['assembled_mm']=pivot[:];o['travel_mm']=move[:]
    clip[name]={'pivot':pivot[:],'travel':move[:],'phase':order}
    start=12+order*3
    if name.startswith('13'):start=6
    if name.startswith('12'):start=16
    for frame,amt in [(1,0),(start,0),(start+36,1),(177-start-36,1),(177-start,0),(176,0)]:
        o.location=.001*(pivot+move*amt)
        o.keyframe_insert('location',frame=frame)
        if name.startswith('13'):
            o.rotation_euler.z=amt*2*pi
            o.keyframe_insert('rotation_euler',frame=frame)
        if name.startswith('04'):
            o.rotation_euler.x=amt*pi/2
            o.keyframe_insert('rotation_euler',frame=frame)
sc.render.fps=24;sc.frame_start=1;sc.frame_end=176
sc.frame_set(1)
print("Service assemblies:",len(objs),flush=True)
if not live:
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objs:ob.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    (src/'xr17_parts.json').write_text(json.dumps({'mats':catalog,'parts':clip},indent=1))
    # No light, camera or hidden complete body is exported
    bpy.ops.export_scene.fbx(filepath=str(output/'XR17_Service.fbx'),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=False,
        add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=.18,mesh_smooth_type='OFF')
sc.world=bpy.data.worlds.new('Carbon studio')
sc.world.use_nodes=True;world=sc.world.node_tree.nodes.get('Background')
world.inputs[0].default_value=(.126,.168,.212,1);world.inputs[1].default_value=.32
sc.render.engine='CYCLES';sc.cycles.use_denoising=True;sc.cycles.samples=20
sc.cycles.max_bounces=5;sc.cycles.glossy_bounces=3
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.resolution_x=1920;sc.render.resolution_y=1080;sc.render.resolution_percentage=100
def point(ob,target=(0,0,0)):ob.rotation_euler=(V(target)-ob.location).to_track_quat('-Z','Y').to_euler()
def area(name,pos,color,w,size,h):
    d=bpy.data.lights.new(name,'AREA');d.shape='RECTANGLE';d.size=size;d.size_y=h;d.color=color;d.energy=w
    o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=pos;point(o)
area('Overhead softbox',(-.45,-.82,1.42),(1,.97,.88),57,1.33,.51)
area('Edge strip',(.23,.62,1),(.55,.8,1),80,1.6,.176)
area('Axle bounce',(1.16,-.32,.36),(.93,.97,1),27,.31,1.2)
area('Fill',(-1.4,-.44,.26),(.47,.75,1),22,.34,.72)
area('Warm rim',(-.19,-1.02,-.16),(1,.72,.48),11,1.22,.098)
bpy.ops.mesh.primitive_plane_add(size=120,location=(0,0,-.371))
ground=bpy.context.object;ground.name="Studio | shadow catcher"
ground.data.materials.append(finish('Slate','1a232c',.41,.49))
bpy.ops.object.camera_add();camera=bpy.context.object
sc.camera=camera;camera.data.type='ORTHO'
for fr,scale,pos in [(1,.928,(2.67,-5.2,2.24)),(14,.955,(2.72,-5.22,2.22)),(55,1.744,(2.4,-5.85,2.33)),(88,1.746,(2.22,-5.53,2.37)),(122,1.74,(2.48,-5.5,2.22)),(164,.956,(2.66,-5.21,2.24)),(176,.928,(2.67,-5.2,2.24))]:
    camera.location=pos;point(camera,(-.005,0,-.01))
    camera.data.ortho_scale=scale;camera.data.keyframe_insert('ortho_scale',frame=fr)
    camera.keyframe_insert('location',frame=fr);camera.keyframe_insert('rotation_euler',frame=fr)
# Current propagates from the coupling through the bearing, then the jaws.
# Keep FBX neutral for Unity. Node emission keyframes belong to the Blender preview.
for i,order in enumerate([('01','05'),('06','08'),('09','10'),('12','14')]):
    led=Ice.copy();led.name='XR_Monitor | Bank '+str(i+1)
    for ob in objs:
        if ob.name[:2] in order:
            for slot in ob.material_slots:
                if slot.material==Ice:slot.material=led
    em=led.node_tree.nodes.get('Principled BSDF').inputs['Emission Strength']
    on=156+i*4
    for frame,intensity in [(1,4.3),(12-i*2,4.3),(16-i*2,.16),(on-2,.16),(on+1,7),(on+6,4.3),(176,4.3)]:
        em.default_value=intensity;em.keyframe_insert('default_value',frame=frame)
sc.frame_set(88)
bpy.ops.object.select_all(action='DESELECT')
for area3 in bpy.context.screen.areas:
    if area3.type=='VIEW_3D':
        sp=area3.spaces.active;sp.clip_start=.001
        sp.overlay.show_overlays=False;sp.shading.type='SOLID';sp.shading.color_type='MATERIAL'
        sp.shading.light='STUDIO';sp.shading.show_cavity=True;sp.shading.cavity_type='BOTH'
        sp.shading.background_type='VIEWPORT';sp.shading.background_color=(.016,.022,.03)
        rv=sp.region_3d;rv.view_perspective='ORTHO';rv.view_distance=1.35
        rv.view_rotation=sc.camera.rotation_euler.to_quaternion()
        rv.view_location=(-.005,0,-.01)
        if not bpy.app.background:rv.update()
ground.hide_set(True)
if not live:
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'XR17_Service.blend'),compress=True)
    prefs=bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type='OPTIX';prefs.get_devices()
    for d in prefs.devices:d.use=d.type=='OPTIX'
    if any(d.use for d in prefs.devices):sc.cycles.device='GPU'
    for frame,name in [(88,'XR17_Open'),(1,'XR17_Docked')]:
        sc.frame_set(frame);sc.render.filepath=str(review/(name+'.png'));bpy.ops.render.render(write_still=True)
