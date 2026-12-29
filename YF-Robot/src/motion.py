"""Analytical contact animation. Distances in metres, time in frames at 30 fps."""
import numpy as np
def init_contact():
    global roller,sole,arange,zrange,yrange
    g=next(v for k,v in geo.items() if v[0]=='foot.L' and v[1]=='foot' and (v[4][2]<.0015))
    sole=g[2]-np.array([.158,0,.137])
    # Convex cross section from evaluated sole. Integrating its support function
    # gives continuous heel-to-toe pivot travel without a sliding ankle.
    pts=sorted(set(map(tuple,sole[:,1:])))
    hull=[]
    for a in pts:
        while len(hull)>1 and (hull[-1][0]-hull[-2][0])*(a[1]-hull[-1][1])-(hull[-1][1]-hull[-2][1])*(a[0]-hull[-1][0])<=0:hull.pop()
        hull.append(a)
    arange=np.arange(-3000,9101)*.01
    rad=np.radians(arange)
    zrange=-np.min(np.column_stack([np.sin(rad)*y+np.cos(rad)*z for y,z in hull]),axis=1)
    yrange=np.cumsum(-zrange)*radians(.01);yrange-=yrange[3000]
    print('Rocker samples',len(hull),'contact z',zrange[3000],len(sole))
def roller(a):
    return float(np.interp(a,arange,yrange)),float(np.interp(a,arange,zrange))
def soft(x):
    x=max(0,min(1,x))
    return x*x*(3-2*x)
def herm(x,a,b,v,w):
    return a+(b-a)*soft(x)+x*(1-x)*((1-x)*v-x*w)
def rx(d):return Matrix.Rotation(radians(d),4,'X')
def ry(d):return Matrix.Rotation(radians(d),4,'Y')
def rz(d):return Matrix.Rotation(radians(d),4,'Z')
def shift(v):return Matrix.Translation(v)
def split(mode):
    return (22,2.35,8/22,-.315,-5,39) if mode=='run' else (32,1.34,19/32,-.325,-13,29)
def soletrack(phase,mode):
    run=mode=='run'
    period,stride,stance,land,heel,toe=split(mode)
    p=phase%1.0
    if p<=stance:
        t=p/stance
        a=heel*(1-soft(t/(.22 if run else .23)))+toe*soft((t-(.48 if run else .69))/(.52 if run else .31))
        lift=0
        y=land+p*stride
    else:
        t=(p-stance)/(1-stance)
        high=66 if run else 39
        top=.27 if run else .225
        a=toe+(high-toe)*soft(t/top)+(heel-high)*soft((t-top)/(.945-top))
        lift=(.226 if run else .073)*sin(pi*t)**2*(1.0+(.52 if run else .42)*cos(pi*t))
        if run:lift+=.091*soft((t-.47)/.22)*(1-soft((t-.705)/.295))
        y=herm(t,land+stance*stride,land,stride*(1-stance),stride*(1-stance))
    dy,z=roller(a)
    return y+dy,z+lift,a,lift,p<=stance
def solve(mode,f=0,travel=True):
    T={};legs={};stats={}
    fast=mode=='run';gait=mode in ('walk','run')
    if gait:
        period,stride,stance,land,heel,toe=split(mode)
        p=f/period;phi=p*2*pi
        forward=-stride*p if travel else 0
        hz=(.929-.056*cos(2*phi-2.17)) if fast else (.985-.025*sin(2*phi+.33))
        hy=0
        lean=15.5+2.8*cos(2*phi-.7) if fast else 5.0+1.44*cos(2*phi-.72)
        twist=(10 if fast else 7.3)*cos(phi-.32)
        sway=(4.7 if fast else 5.8)*sin(phi-.112)
        gaze=1.5
        for s in [-1,1]:
            legs[s]=soletrack(p+(.5 if s<0 else 0),mode)
            y,z,*_=legs[s]
            hz=min(hz,z+sqrt(max(.001,.912**2-y*y)))
    elif mode=='squat':
        # Weight moves back as the ankles dorsiflex. Hands counterbalance the pelvis.
        u=soft((f-8)/31)-soft((f-53)/29);phi=2*pi*f/90
        forward=0.;hy=.004+.168*u;hz=1.021-.432*u
        lean=3+31.5*u+1.25*sin(phi*2);twist=0;sway=0;gaze=5*u
        for s in [-1,1]:legs[s]=0,roller(0)[1],0,0,True
    else:
        forward=0.;phi=0;hz=.993;hy=.019;lean=7;twist=8;sway=2;gaze=2.2
        for s in [-1,1]:legs[s]=-.154*s,roller(0)[1],0,0,True
    T['root']=shift((0,forward,0))
    T['hips']=T['root']@shift((0,hy,hz-1.048))
    def bend(k,m):
        a,_,pa=skel[k]
        T[k]=T[pa]@shift(a)@m@shift(-a)
    bend('waist',rz(.55*twist)@ry(.62*sway)@rx(.50*lean))
    bend('chest',rz(.45*twist)@ry(.38*sway)@rx(.50*lean))
    if mode=='pose':
        bend('neck',rz(-25));bend('head',rx(-6))
    else:
        bend('neck',rz(-twist*.88 + (6*sin(phi)*u if mode=='squat' else 0)))
        bend('head',rx(max(-21.5,gaze-lean)))
    for s in [-1,1]:
        def S(k):return side(k,s)
        y,z,ang,lift,plant=legs[s]
        L1=sqrt(.471**2+.043**2);L2=sqrt(.44**2+.043**2)
        dist=math.hypot(hz-z,y-hy)
        if dist>L1+L2+.00001:raise ValueError((mode,f,s,dist))
        q=atan2(y-hy,hz-z)
        alpha=acos(max(-1,min(1,(L1*L1+dist*dist-L2*L2)/(2*L1*dist))))
        beta=acos(max(-1,min(1,(L2*L2+dist*dist-L1*L1)/(2*L2*dist))))
        th=math.degrees(q-alpha-atan2(-.043,.471))
        sh=math.degrees(q+beta-atan2(.043,.440))
        bend(S('thigh'),rx(th));bend(S('shin'),rx(sh-th));bend(S('foot'),rx(ang-sh))
        if gait:
            c=s*cos(phi-.26)
            upper=(10+42*c) if fast else (4+26*c)
            elbow=(64-12*c-4*s*sin(phi)) if fast else (18-10*c)

        elif mode=='squat':
            upper=3-72*u;elbow=10+25*u
        else:
            upper=16 if s>0 else -16;elbow=23 if s>0 else 61
        bend(S('upper'),rx(upper))
        bend(S('fore'),rx(-elbow))
        bend(S('hand'),rx(5 if fast else 2)@rz(s*8))
        stats[s]=(th,sh-th,sh-ang,lift,plant,y+forward,z,ang)
    return T,stats
def apply_pose(T,frame=None):
    for k,(a,b,parent) in skel.items():
        mat=rest[k].inverted()@(T[parent].inverted() if parent else Matrix.Identity(4))@T[k]@rest[k]
        pb=rig.pose.bones[k];pb.rotation_mode='QUATERNION';pb.rotation_quaternion=mat.to_quaternion()
        pb.location=mat.translation if k in ('hips','root') else (0,0,0)
        if frame is not None:
            pb.keyframe_insert(data_path="rotation_quaternion",frame=frame,group=k)
            if k in ('hips','root'):pb.keyframe_insert(data_path="location",frame=frame,group=k)
def pose(mode='pose',f=0,travel=False):
    T,st=solve(mode,f,travel);apply_pose(T);bpy.context.view_layer.update()
    print(mode,f,[[round(x,2) for x in r[:3]] for r in st.values()])
def verify_kin():
    for mode,steps in [('walk',32),('run',22),('squat',90),('pose',1)]:
        obs=[];zerr=0;strideerr=0
        for i in range(steps*8):
            T,st=solve(mode,i/8)
            for s in [-1,1]:
                obs.append(st[s][:3])
                th,knee,dorsi,lift,plant,y,z,a=st[s]
                k=side('foot',s)
                ft=T[k]@skel[k][0]
                zerr=max(zerr,abs(ft.z-roller(a)[1]-lift))
                strideerr=max(strideerr,abs(ft.y-y))
        print(mode,'(hip,knee,ankle)',np.round(np.min(obs,axis=0),2),np.round(np.max(obs,axis=0),2),'floor err',round(zerr,7),'stride err',round(strideerr,7))

