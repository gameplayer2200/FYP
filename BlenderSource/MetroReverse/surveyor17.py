"""Original Metro claims-office props. Run with Blender 5.3 --background --factory-startup.
Coordinates and pivots are in local metres relative to the two existing scene objects.
The product-stage animation is a Blender-only inspection aid, not exported gameplay.
"""
from pathlib import Path
import sys
folder=Path(__file__).resolve().parent
root=folder.parents[1]
out=root/'Library'/'MetroReverseV2'
sys.path.insert(0,str(folder))
from hardparts import *
import hardparts as hp
from math import tau
bpy.context.preferences.filepaths.save_version=0
out.mkdir(parents=True,exist_ok=True)
# Coating, cool emitter, bare alloy, rubber, optic, warm emitter, ink and copper.
ink=('e2d5ad',6); steel=('8f9997',2); rim=('c0cbc3',2); burn=('855333',7)
gold=('bf8444',7); shine=('dfa96a',7); seal=('211f21',3); tire=('151c20',3)
obs=('162328',0); soot=('303c40',0); dark=('273133',2); core=('4a5b60',2)
aqua=('57fbe6',1); signal=('ff5324',5); ice=('c5fff4',1); daylight=('fff1c9',5)
shell=('386865',0); stripe=('cd4925',0); enamel=('ceccb3',0); glass=('123a47',4)
# All component origins are local to the actor roots, not relative to one another.
origins={}
def component(name,p=(0,0,0)):
    layer(name);origins[name]=p

def oriented(axis):
    return V(axis).normalized().to_track_quat('Z','Y').to_matrix()
def sweep(vertices,cols,closed=False,caps=True):
    n=len(vertices[0]); k=len(vertices)
    pts=[v for loop in vertices for v in loop]
    sides=[]; labels=[]
    for i in range(k if closed else k-1):
        j=(i+1)%k
        quads=[(i*n+m,i*n+(m+1)%n,j*n+(m+1)%n,j*n+m) for m in range(n)]
        sides.extend(quads);labels.extend([cols[min(i,len(cols)-1)]]*len(quads))
    if not closed and caps:
        sides.extend([tuple(reversed(range(n))),tuple(range(n*(k-1),n*k))]);labels.extend([cols[0],cols[-1]])
    part(pts,sides,cols[0]);hp.geom[hp.group][2][-len(labels):]=labels
def profile(point,axis,levels,cs,n=24,closed=False,caps=True):
    M=oriented(axis)
    base=[M@V((cos(i*tau/n),sin(i*tau/n),0)) for i in range(n)]
    pts=[[V(point)+axis*u+v*r for v in base] for u,r in levels]
    sweep(pts,cs if isinstance(cs,list) else [cs],closed,caps)
def ring(p,axis,r,w,depth,c,n=24):
    profile(p,axis,[(-depth/2,r-w),(-depth/2,r),(depth/2,r),(depth/2,r-w)],c,n,True)
def arcstrip(o,u,v,r0,r1,t,a,b,c,count):
    normal=u.cross(v)
    pts=[]
    for i in range(count+1):
        q=a+(b-a)*i/count
        d=cos(q)*u+sin(q)*v
        pts += [V(o)+d*r+normal*z for r,z in [(r0,-t/2),(r0,t/2),(r1,t/2),(r1,-t/2)]]
    faces=[]
    for i in range(count):
        for j in range(4):
            s=i*4+j;k=i*4+(j+1)%4
            faces.append((s,k,k+4,s+4))
    faces.extend([(3,2,1,0),tuple(range(len(pts)-4,len(pts)))])
    part(pts,faces,c)
def hose(points,width,c,n=7):
    p=list(map(V,points))
    circles=[]
    for i,b in enumerate(p):
        direction=(p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
        if i==0:
            t=oriented(direction)@X
        else:
            t=(t-direction*t.dot(direction)).normalized()
        v=direction.cross(t)
        circles.append([b+width*(t*cos(j*tau/n)+v*sin(j*tau/n)) for j in range(n)])
    sweep(circles,[c])
def plate(p,s,ch,bev,c,M=I,lip=None):
    # Face silhouette is a custom chamfered octagon. Width + height need not match.
    x,y,z=[v/2 for v in s]
    b=min(x*.31,y*.31,z*.43,bev)
    loops=[]
    for l,d in [(-z,b),(-z+b,0),(z-b,0),(z,b)]:
        w=x-d;h=y-d;k=max(.0001,min(w*.96,h*.96,ch-d*.56))
        loops.append([V(p)+M@V((a,v,l)) for a,v in [
            (-w+k,-h),(w-k,-h),(w,-h+k),(w,h-k),(w-k,h),(-w+k,h),(-w,h-k),(-w,-h+k)]])
    sweep(loops,[c,lip or c,c])
def bolt(o,axis,r):
    p=V(o)
    tube(p-axis*r*.22,p+axis*r*.12,r*1.22,dark,10)
    tube(p+axis*r*.08,p+axis*r*.39,r,steel,8)
    tube(p+axis*r*.38,p+axis*r*.42,r*.55,seal,6)
def strut(u,v,r,c):
    u=V(u);v=V(v)
    tube(u,v,r,c,10)
    q=(v-u)
    for s in [.04,.86]:
        tube(u+q*s,u+q*(s+.095),r*1.32,steel,10)
def mx(t):return Matrix.Rotation(t,3,'X')
def my(t):return Matrix.Rotation(t,3,'Y')
def mz(t):return Matrix.Rotation(t,3,'Z')
def pip(o,w,h,digit,c=ink,forward=True):
    # Engraved segmented figures, no font texture dependency.
    x,y,z=o
    for k in {'0':'abcefg','1':'cf','2':'acdeg','3':'acdfg','7':'acf'}[str(digit)]:
        u,v={'a':(0,1),'b':(-1,.5),'c':(1,.5),'d':(0,0),'e':(-1,-.5),'f':(1,-.5),'g':(0,-1)}[k]
        at=(x+(-1 if forward else 1)*u*w*.46, y+v*h*.45, z)
        box(at,(w*.89 if not u else w*.153,h*.086 if not u else h*.397,.0013),c)

# 17 / Folded rain collector. Familiar lacquer and fabric wrap around a foreign mechanism.
component('Rain')
ox=V((0,0,0))
scarlet=('a81026',0); crimson=('790d23',0); wine=('580e20',0); silk=('d91b37',0)
thread=('ed9971',0); ruby=('f02338',5)
# Multi-section brass crook with dark leather grip, asymmetric catch, terminal eye.
def hook(s):return V((.104-.104*cos(s),.767+.104*sin(s),0))
hose([hook(i*pi/26) for i in range(27)],.0215,gold,14)
hose([hook(.31+i*.102) for i in range(25)],.0235,('4d2422',3),12)
for a in [.25,.335,2.69,2.77]:
    tube(hook(a-.036),hook(a+.036),.0256,shine,14)
for i in range(10):
    a=.41+i*.232
    tube(hook(a-.009),hook(a+.009),.0243,('ad7053',7),10)
profile((.208,.767,0),Y,[(-.068,.008),(-.062,.017),(-.051,.019),(-.037,.023),(-.026,.023),(-.022,.021),(-.016,.022),(-.014,.021),(.005,.021)],[dark,gold,shine,dark,aqua,shine,obs,gold],18)
profile(ox,Y,[(-.581,.006),(-.571,.011),(-.543,.018),(-.536,.018),(-.529,.016),(-.507,.019),(-.502,.023),(-.463,.026),(.579,.021),(.608,.024),(.625,.029),(.646,.029),(.651,.024),(.711,.023),(.715,.028),(.738,.028),(.744,.0215),(.771,.0215)],[aqua,steel,obs,gold,dark,aqua,gold,dark,steel,burn,shine,gold,obs,gold,burn,shine,gold],20)
for y in [.667,.679,.691,.703]:ring((0,y,0),Y,.0246,.003,.0026,core,20)
# Pleats are individually lofted around a helix. Every rib has two fabric return folds.
levels=[(-.482,.026),(-.46,.036),(-.417,.049),(-.33,.061),(-.217,.077),(-.091,.093),(.046,.104),(.143,.108),(.219,.119),(.275,.121),(.302,.119),(.35,.122),(.402,.132),(.482,.148),(.543,.158),(.578,.131)]
sectors=11
def fold(i,k,s):
    y,r=levels[k]
    crest=max(0,(k-12)/3)**2
    a=tau*(i+s)/sectors-.37*y+.024*sin(i*4+y*8)
    r*=1-.223*(1-abs(2*s-1))**1.6+.028*sin(3*i-y*8)-.023*cos(i*5+y*13)
    y+=crest*(.032*sin(i*2.88)-.034*(1-abs(s*2-1)))
    return V((r*cos(a),y,r*sin(a)))
for i in range(sectors):
    # Weld seam borders precisely to the next panel.
    def edge(k,s):return fold(i,k,s) if s<1 else fold((i+1)%sectors,k,0)
    for u,v,c in [(0,.26,crimson),(.26,.54,wine),(.54,.77,scarlet),(.77,.94,silk),(.94,1,scarlet)]:
        verts=[edge(j,t) for j in range(len(levels)) for t in (u,v)]
        part(verts,[(j,j+2,j+3,j+1) for j in range(0,len(verts)-2,2)],c)
    rib=[edge(k,0) for k in range(len(levels))]
    hose(rib,.0021,('ec3540',0) if i%2 else ('e74332',0),5)
    hem=[edge(15,s) for s in [0,.22,.46,.71,1]]
    hose(hem,.0029,shine,5)
    # Inside the folded cap, individually articulated spreaders meet the stem.
    far=hem[0]
    tube((0,.603,0),far,.0046,dark,6)
    tube((0,.607,0),.72*far+.28*V((0,.603,0)),.0056,steel,6)
    tube(far-Y*.016,far+Y*.007,.0057,gold,7)
    if i in [7,8,9,10]:
        for j in range(3,14):
            p,q=edge(j,.02),edge(j+1,.02)
            delta=q-p
            for r in [.1,.54]:
                tube(p+r*delta-Z*.002,p+(r+.174)*delta-Z*.002,.00087,thread,4)
# Lower ferrule, upper locking belt and two tension cables.
profile(ox,Y,[(-.49,.024),(-.484,.035),(-.467,.04),(-.461,.04),(-.459,.038),(-.451,.039),(-.448,.042),(-.441,.043)], [steel,dark,gold,aqua,obs,dark,steel])
profile(ox,Y,[(.268,.122),(.273,.127),(.279,.127),(.281,.125),(.325,.125),(.327,.127),(.334,.127),(.337,.123)],[burn,gold,shine,('421320',3),shine,gold,burn],36)
for i in range(24):
    a=tau*i/24
    box((.125*cos(a),.302,.125*sin(a)),(.013,.027,.0029),burn if i%3==0 else ('762531',0),my(pi/2-a))
plate((0,.302,-.129),(.084,.067,.017),.012,.0045,gold)
plate((0,.302,-.139),(.073,.056,.005),.009,.0018,obs)
pip((-.018,.302,-.142),.018,.034,1,ink,False)
pip((.014,.302,-.142),.018,.034,7,ink,False)
for i in [-1,1]:bolt((.031*i,.302,-.141),-Z,.003)
# Suspension halo is independent. Three split C-rings leave the scarlet silhouette visible.
component('RainCollar',(0,.145,0))
for i in range(3):
    a=i*tau/3+.36
    b=a+tau/3-.214
    ctr=V((0,.145,0))
    for y,inner,outer,t,c in [(0,.123,.14,.037,dark),(.020,.126,.145,.005,shine),(-.02,.126,.145,.005,gold),(0,.139,.141,.006,aqua)]:
        arcstrip(ctr+Y*y,X,Z,inner,outer,t,a,b,c,10)
    for j in range(8):
        t=(b-a)*j/8+a
        arcstrip(ctr+Y*.011,X,Z,.14,.143,.009,t,t+.04,steel,1)
    for t in [a+.037,b-.037]:
        vec=V((cos(t),0,sin(t)))
        plate(ctr+.14*vec,(.027,.059,.015),.006,.003,gold,my(pi/2-t))
        bolt(ctr+.149*vec,vec,.0056)
    t=.5*(a+b)
    vec=V((cos(t),0,sin(t)))
    for r,w,h,c in [(.14,.058,.053,seal),(.144,.051,.042,steel),(.148,.039,.034,obs),(.15,.015,.025,aqua)]:
        plate(ctr+r*vec,(w,h,.006),.009,.002,c,my(pi/2-t))

# Inspection trolley. Armoured bogies, pressure struts and a gimbal-driven optical pod.
component('Surveyor')
# Low, long keel. Horizontal chamfers sit under the projecting axle bell housings.
for y,w,d,h,b,c in [(.205,.522,.76,.109,.071,seal),(.277,.574,.825,.105,.076,core),(.374,.576,.792,.134,.081,obs),(.448,.643,.854,.067,.086,dark),(.48,.631,.849,.026,.108,stripe),(.525,.625,.839,.076,.137,shell),(.564,.49,.675,.024,.115,soot)]:
    plate((0,y,0),(w,d,h),b,.009,c,mx(-pi/2))
for i in [-1,1]:
    for j in [-1,1]:
        tube((i*.218,.184,j*.298),(i*.321,.184,j*.298),.074,dark,14)
        plate((i*.257,.358,j*.279),(.143,.128,.279),.053,.009,core)
        # stamped fender above tread shoulder
        plate((i*.314,.42,j*.269),(.166,.354,.034),.044,.011,shell,mx(-pi/2))
        for n in range(3):
            box((i*.317,.44,j*(.202+.057*n)),(.116,.011,.015),steel)
        bolt((i*.368,.439,j*.155),Y,.009)
    plate((i*.304,.292,0),(.204,.212,.062),.048,.009,soot,my(pi/2*i))
    for j in range(5):box((i*.341,.224+j*.032,0),(.021,.018,.146),steel if j==4 else obs)
    # Cable runs terminate in hex-shaped glands.
    for j in [-1,1]:
        strut((i*.254,.228,.12*j),(i*.148,.43,.28*j),.021,core)
        bolt((i*.218,.567,.224*j),Y,.011)
    hose([(i*.13,.554,-.196),(i*.159,.639,-.229),(i*.163,.815,-.258),(i*.132,.944,-.22),(i*.09,1.063,-.139)],.028,seal,10)
    hose([(i*.119,.567,-.273),(i*.114,.766,-.299),(i*.111,.92,-.249),(i*.099,1.071,-.175)],.014,stripe,8)
# Front bumper, inspection slit and stencil. White registration digits wrap a dark hatch.
plate((0,.27,.429),(.428,.073,.062),.018,.013,seal)
for i in [-1,1]:
    plate((i*.193,.271,.461),(.062,.046,.009),.009,.002,steel)
    bolt((i*.193,.271,.467),Z,.011)
    plate((i*.168,.39,.409),(.103,.071,.049),.011,.005,core)
    plate((i*.168,.39,.436),(.083,.052,.012),.008,.003,obs)
    for j in [-1,0,1]:
        box((i*.168+.021*j,.39,.446),(.014,.032,.008),signal if j!=0 else daylight)
plate((0,.387,.414),(.202,.137,.036),.022,.008,steel)
plate((0,.387,.437),(.187,.122,.014),.018,.002,obs)
pip((.038,.388,.446),.046,.079,0)
pip((-.036,.388,.446),.046,.079,3)
for i in [-1,1]:bolt((i*.084,.388,.446),Z,.006)
# Arm mount, rotary throat and twin cylinders.
profile((0,0,-.04),Y,[(.563,.16),(.58,.181),(.605,.181),(.61,.155),(.62,.16),(.66,.14),(.67,.119)],[core,dark,steel,aqua,obs,core],26)
for j in range(12):
    a=tau*j/12
    bolt((.166*cos(a),.606,.166*sin(a)-.04),Y,.008)
plate((0,.723,-.081),(.237,.216,.252),.031,.015,dark,mx(-.23))
plate((0,.913,-.151),(.189,.351,.157),.036,.015,obs,mx(-.316))
plate((0,1.144,-.056),(.189,.349,.127),.037,.013,core,mx(.552))
for i in [-1,1]:
    # Interlinked, shielded limbs with exposed polished rams.
    for x,y,z,k,theta,c in [(.12,.852,-.141,.37,-.33,shell),(.12,1.149,-.091,.359,.528,shell),(.129,1.148,-.093,.281,.528,steel)]:
        plate((i*x,y,z),(k,.14,.047),.038,.008,c,mx(theta)@my(i*pi/2)@mz(pi/2))
    for q,r in [((0,.723,-.091),.083),((0,1.011,-.188),.115),((0,1.278,-.013),.082)]:
        profile(q,X*i,[(.08,.96*r),(.151,r),(.159,r*.89),(.164,r*.87),(.17,.61*r),(.176,.53*r)], [dark,steel,obs,stripe,core],16)
        bolt(V(q)+.176*X*i,X*i,r*.25)
    a,b=V((i*.173,.586,.273)),V((i*.164,1.237,.023))
    t=(b-a).normalized()
    tube(a,b,.019,rim,10)
    profile(a,t,[(0,.047),(.03,.056),(.055,.035),(.085,.04),(.381,.04),(.396,.047),(.427,.047),(.432,.032),(.454,.032)], [obs,core,dark,steel,core,dark,steel,burn],14)
    for q in [.115,.331,.351]:
        ring(a+t*q,t,.0415,.007,.012,obs,14)
    for q in [a,b]:
        tube(q-.052*X,q+.052*X,.047,dark,12)
        bolt(q+i*.052*X,i*X,.016)
    # Clearance hoist over the pitch-axis pivots
    strut((i*.184,1.235,.016),(i*.295,1.343,0),.033,obs)
    plate((i*.288,1.452,0),(.163,.326,.054),.062,.013,shell,my(pi/2))
    profile((0,1.56,0),X*i,[(.236,.103),(.27,.116),(.316,.116),(.33,.111),(.332,.084),(.34,.082),(.344,.065)],[core,dark,steel,stripe,seal,steel],22)
    bolt((i*.345,1.56,0),X*i,.026)
    for j in range(4):
        a=tau*j/4+pi/4
        bolt((i*.332,1.56+.095*cos(a),.095*sin(a)),X*i,.007)
for j in range(7):
    box((0,.746+j*.038,.018-j*.012),(.147,.016,.036),core)
profile((0,0,0),Y,[(1.228,.17),(1.259,.204),(1.294,.204),(1.305,.166),(1.322,.134)],[steel,obs,core,dark])
# Four rolling hub assemblies
for i in [-1,1]:
    for j in [-1,1]:
        p=V((i*.318,.184,j*.298))
        component("SurveyorWheel"+("F" if j>0 else "R")+("R" if i>0 else "L"),p)
        ax=i*X
        profile(p,ax,[(-.071,.139),(-.063,.157),(-.051,.174),(.051,.174),(.063,.159),(.073,.147),(.073,.116)], [seal,tire,tire,seal,tire,tire],24)
        # Two staggered rows of chevron rubber tread blocks.
        for k in range(18):
            a=k*tau/18
            for side in [-1,1]:
                R=mx(a+.048*side)
                box(p+R@V((.029*side,.177,0)),(.058,.014,.043),seal,R@my(side*.28))
        profile(p,ax,[(.071,.126),(.078,.126),(.08,.105),(.078,.10),(.082,.088),(.085,.06),(.09,.053)],[steel,core,seal,obs,shell,stripe],24)
        for k in range(6):
            a=tau*k/6
            q=p+.085*ax+.076*V((0,cos(a),sin(a)))
            bolt(q,ax,.009)
        tube(p+.09*ax,p+.097*ax,.042,steel,10)
        tube(p+.097*ax,p+.099*ax,.026,obs,8)
        tube(p+.099*ax,p+.101*ax,.011,aqua,8)

# The head pivots at the gimbal. The effective optical axis remains +Z at y=1.56.
eye=V((0,1.56,0))
component('SurveyorHead',eye)
profile(eye,Z,[(-.322,.14),(-.3,.176),(-.279,.203),(-.223,.203),(-.206,.227),(-.19,.227),(-.171,.239),(.066,.239),(.09,.249),(.132,.249),(.153,.24),(.182,.229),(.202,.229),(.227,.217),(.247,.213)],[dark,obs,shell,obs,steel,core,shell,steel,soot,dark,shell,stripe,obs,dark],40)
for z,r in [(-.272,.205),(-.256,.21),(-.24,.209),(-.125,.245),(-.087,.245),(.063,.245),(.146,.248),(.171,.24)]:
    ring(eye+Z*z,Z,r,.015,.009,core,32)
# Sweep one stepped section per brow. The steel lip and enamel share the
# seam at z=.206, with no overlapping skins or coincident internal caps.
def armoured_brow(o,a,b,count):
    section=[(.269,-.099),(.269,.206),(.248,.206),(.248,.238),
             (.269,.238),(.282,.238),(.282,.206),(.282,-.099)]
    finishes=[shell,steel,steel,steel,steel,steel,shell,shell]
    n=len(section)
    pts=[];faces=[];cols=[]
    for i in range(count+1):
        q=a+(b-a)*i/count
        radial=cos(q)*X+sin(q)*Y
        pts.extend(o+radial*r+Z*z for r,z in section)
    for i in range(count):
        for j,c in enumerate(finishes):
            s=i*n+j;k=i*n+(j+1)%n
            faces.append((s,k,k+n,s+n));cols.append(c)
    for cap,c in [((0,1,6,7),shell),((1,2,3,4),steel),((1,4,5,6),steel)]:
        faces.extend([cap[::-1],tuple(count*n+j for j in cap)])
        cols.extend([c,c])
    part(pts,faces,shell);hp.geom[hp.group][2][-len(cols):]=cols

# Wrap-around armour brows separated by a thin central split and service ports.
for i in [-1,1]:
    a,b=(.19,1.51) if i>0 else (1.63,pi-.19)
    arcstrip(eye+Z*.021,X,Y,.24,.275,.381,a,b,soot,10)
    armoured_brow(eye,a+.041,b-.041,10)
    arcstrip(eye+Z*.236,X,Y,.246,.281,.012,a+.089,b-.089,obs,10)
    arcstrip(eye+Z*.242,X,Y,.255,.265,.012,a+.223,b-.223,signal,10)
    for k in range(5):
        t=(.47+k*.126) if i>0 else pi-(.47+k*.126)
        R=mz(t)
        box(eye+R@V((.282,0,-.026)),(.013,.018,.106),dark,R)
        box(eye+R@V((.287,.009,-.026)),(.006,.005,.109),steel,R)
    # Paired rangefinders beneath the primary lens.
    q=eye+V((i*.166,-.157,.111))
    plate(q,(.149,.12,.267),.037,.013,shell,mz(i*.24))
    profile(q,Z,[(.13,.056),(.145,.056),(.154,.046),(.159,.042),(.159,.038),(.162,.034),(.17,.018)],[dark,steel,obs,rim,glass,signal if i>0 else ice],16)
    plate((.227*i,1.405,-.141),(.106,.098,.149),.021,.01,dark)
    box((.227*i,1.405,-.217),(.079,.034,.009),signal)
# Radial front lens stack. Projector floats in front of mechanical shutter.
profile(eye,Z,[(.242,.218),(.254,.218),(.264,.208),(.265,.193),(.269,.187),(.277,.182),(.278,.17),(.273,.16),(.279,.15),(.282,.145),(.283,.128)], [obs,rim,steel,dark,burn,shine,obs,steel,seal,glass],48)
for i in range(12):
    t=tau*i/12
    bolt(eye+V((.2*cos(t),.2*sin(t),.267)),Z,.0075)
    arcstrip(eye+Z*.28,X,Y,.174,.178,.006,t+.034,t+.472,daylight,4)
# Small beacon, hard visor rails and rear service vent.
plate(eye+V((0,.259,-.014)),(.126,.066,.18),.018,.006,obs)
profile(eye+V((0,.281,-.014)),Y,[(0,.044),(.011,.057),(.023,.057),(.028,.049),(.066,.049),(.073,.037)],[steel,obs,stripe,signal,dark],16)
for j in range(6):
    y=(j-2.5)*.037
    plate(eye+V((0,y,-.327)),(.177,.029,.018),.008,.003,core)
for i in [-1,1]:
    hose([eye+V((i*.125,.213,.111)),eye+V((i*.125,.281,.14)),eye+V((i*.125,.301,.116)),eye+V((i*.125,.301,-.171)),eye+V((i*.125,.263,-.216)),eye+V((i*.125,.164,-.223))],.0135,steel,8)
# The warm cornea is fixed. Only the outer shutter blades and reticle revolve.
profile(eye,Z,[(.283,.097),(.294,.09),(.307,.081),(.313,.074),(.322,.068),(.333,.041),(.341,.025),(.341,.023)],[dark,gold,seal,glass,('e74c1e',5),('ff902f',5),daylight],32)
ring(eye+Z*.306,Z,.092,.003,.006,signal,32)
component("SurveyorIris",eye+Z*.294)
ring(eye+Z*.293,Z,.153,.057,.012,seal,36)
for i in range(11):
    a=tau*i/11
    # Swept blades with contrasting polished knife edges.
    u=[(.102,.23),(.101,.79),(.134,.454),(.149,-.034),(.117,.077)]
    verts=[eye+V((r*cos(a+q),r*sin(a+q),z)) for r,q in u for z in [.301,.304]]
    part(verts,[(1,3,5,7,9),(8,6,4,2,0)],core if i%2 else soot)
    tube(verts[3],verts[5],.0018,steel,5)
    tube(verts[5],verts[7],.0014,steel,5)
    arcstrip(eye+.304*Z,X,Y,.144,.15,.005,a+.1,a+.22,daylight if i%3 else signal,2)
for i in range(3):
    a=i*tau/3
    arcstrip(eye+.305*Z,X,Y,.099,.102,.008,a+.35,a+1.91,signal,6)

# Export only the mesh data and the neutral pivot positions. Stage cameras and
# keyframes below are deliberately local to the Blender inspection file.
objects=compile_parts(origins)
for o in objects.values():
    if o.data.validate():raise ValueError('Invalid mesh '+o.name)
    o.data.update()
for (col,tag),m in hp.palette.items():
    s=m.node_tree.nodes.get("Principled BSDF")
    s.inputs['Roughness'].default_value=[.34,.24,.286,.69,.105,.18,.53,.253][tag]
    s.inputs['Metallic'].default_value=[.2,.15,.86,.02,.42,.12,.08,.84][tag]
    if tag in [1,5]:
        s.inputs['Emission Color'].default_value=tuple(v**2.2 for v in rgb(col))+(1,)
        s.inputs['Emission Strength'].default_value=2.4 if tag==1 else 3.9
    if tag==0 and col in ['a81026','790d23','580e20','d91b37','ec3540']:
        s.inputs['Sheen Weight'].default_value=.24
        s.inputs['Roughness'].default_value=.423
export(objects,out)
for k,o in objects.items():
    print(k,len(o.data.loop_triangles),'triangles',tuple(round(s,3) for s in o.dimensions))
print('Exported',sum(len(o.data.loop_triangles) for o in objects.values()),'triangles',flush=True)
sc=bpy.context.scene
sc.world=bpy.data.worlds.new('Ink')
sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background')
bg.inputs['Color'].default_value=(.13,.17,.24,1)
bg.inputs['Strength'].default_value=.325
sc.render.engine='CYCLES';sc.cycles.samples=12;sc.cycles.use_denoising=True
sc.render.resolution_x=1540;sc.render.resolution_y=1380;sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG';sc.render.film_transparent=False
sc.frame_start=1;sc.frame_end=121;sc.render.fps=30
def stage(name,loc,angle):
    o=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(o)
    o.location=loc;o.rotation_euler[2]=angle;o.scale.x=-1
    o.empty_display_type='CIRCLE';o.empty_display_size=.24
    return o
umbrella=stage('Display • return 17',(-.64,-.1,.82),pi-.165)
inspector=stage('Display • surveyor 03',(.25,.04,0),-.506)
for name,o in objects.items():o.parent=umbrella if name.startswith('Rain') else inspector
iris=objects['SurveyorIris'];head=objects['SurveyorHead']
iris.parent=head;iris.location=V(blender((0,0,.294)))
for f in [1,16,31,46,61,76,91,106,121]:
    a=(f-1)*tau/120
    for o,i,t in [(objects['RainCollar'],2,a*2/3),(iris,1,-a),(head,0,.126*sin(a))]:
        o.rotation_euler[i]=t
        o.keyframe_insert(data_path='rotation_euler',index=i,frame=f)
sc.frame_set(1)
def aim(o,p):o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()
def light(loc,en,size,col,target=(0,0,1)):
    bpy.ops.object.light_add(type='AREA',location=loc)
    o=bpy.context.object;o.data.energy=en;o.data.color=col;o.data.size=size
    aim(o,target)
light((-2,-3,3.4),255,2,(1,.88,.78))
light((2,-1.25,2.33),120,1.27,(.68,.84,1))
light((.6,1.3,2.67),270,1.564,(.47,.84,1))
light((-2,.565,1),74,1.24,(1,.39,.21),(-.8,0,1))
light((-.2,-2,.7),45,1.7,(1,.69,.46),(.1,0,.4))
bpy.ops.mesh.primitive_plane_add(size=128,location=(0,0,-.001))
plane=bpy.context.object;plane.name='Display ground • not exported'
plane.data.materials.append(mat(('26343b',3)))
bpy.ops.object.camera_add(location=(.09,-6.4,2.58))
cam=bpy.context.object;sc.camera=cam
cam.data.type='ORTHO';cam.data.ortho_scale=2.515
aim(cam,(-.115,0,.968))
sc.render.filepath=str(out/'ReverseProducts.png')
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Surveyor17.blend'),compress=True)
bpy.ops.render.render(write_still=True)
