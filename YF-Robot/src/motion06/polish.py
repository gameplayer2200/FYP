"""Mechanical limits and contact-specific adjustments after motion transfer."""
def controlmix(a,b,t):
    return (*[mix(x,y,t) for x,y in zip(a[:3],b[:3])],mixR(a[3],b[3],t))
def change_arm(T,s,ctl,source=None):
    source=T if source is None else source
    fs=dig.names('L' if s>0 else 'R')
    rots={k:rot4(relative(source,k)) for k in fs}
    dr,ro,el,H=ctl
    # The manifold sits asymmetrically above the arm spindle. An inward
    # rotation over 61 degrees would take that manifold through the spindle.
    ro=s*max(-58.,s*ro)
    axarm(T,s,dr,ro,clamp(el,0.,109.5),wrist_guard(H,s))
    for k in fs:chain(T,k,rots[k])
def average_arm(r,f,s,n):
    order=range(max(0,f-n),min(len(r),f+n+1))
    total=0.;joint=None
    for j in order:
        w=(n+1-abs(f-j))**2
        total+=w
        a=socket(r[j],s)
        joint=controlmix(joint,a,w/total) if joint else a
    return joint
def two_support(l,t,drop=.34):
    # Resolve both boot tracks instead of copying the humanoid heel height.
    hy=.014+.122*l
    hz=.996-drop*l
    goals={s:(-.153*s,roller(0)[1],0) for s in (1,-1)}
    for s in (1,-1):
        y,_,_=goals[s]
        a=(0 if s==1 else 30.)*l
        dy,z=roller(a)
        goals[s]=(y+dy,z,a)
        hz=min(hz,z+sqrt(max(.001,.91**2-(y+dy-hy)**2)))
    hp=-3*l
    T=start_body(pelvis=(0,hy,hz),r=rx(hp))
    for s,goal in goals.items():_up_leg(T,s,hy,hz,hp,goal)
    return T
def with_lower(T,U):
    # Swap the leg solution, keeping the exact local torso and finger controls.
    B={}
    for k in skel_all:
        p=skel_all[k][2]
        B[k]=U[k] if k in U else B[p]@relative(T,k)
    return B
def stabilise(st,r):
    out={}
    for f,Q in r.items():
        T=Q.copy()
        if st in ('Roll','JumpStart','JumpLand','Dead'):
            n=(3 if st=='Roll' else 2 if st=='Dead' or f>7 else 3)
            if st=='Dead' and f>=59:n=0
            if st=='JumpStart' and f>=33:n=0
            if st=='JumpLand' and f>=32:n=0
            if st=='Roll' and f>=39:n=0
            total=0
            for i in range(max(0,f-n),min(len(r),f+n+1)):
                w=(n+1-abs(i-f))**1.45
                total+=w
                T=blendpose(T,r[i],w/total)
        for s in (1,-1):
            dr,ro,el,H=socket(T,s)
            if st=='JumpStart' and s<0 and f>=5:
                a,b=socket(r[5],s),socket(r[40],s)
                points=((5,*a[:3]),(6,17.9,47.8,58.5),(8,-2,50,78.5),(10,-25,53,90),(12,-49,55,94),(14,-70,56,93),(16.5,-79,56,91),(21,-73,55,92),(24,-65,54,94),(27,-56,53,96),(30,-43,52,100),(33,-26,52,102),(36,-6,52,99),(38,6,52,95),(40,*b[:3]))
                dr,ro,el=_jump_curve(points,f)
                H=mixR(a[3],b[3],step(f,5,40))
            if st=='SitIdle' and s<0:
                ro+=18.;dr-=3;el+=6
            if st=='PickUp' and s>0:
                dr,ro,el,H=average_arm(r,f,s,3)
            if st=='Dead' and f<42:dr,ro,el,H=average_arm(r,f,s,2)
            if st=='Roll':dr,ro,el,H=average_arm(r,f,s,3)
            change_arm(T,s,(dr,ro,el,H))
        if st=='JumpStart':
            t=step(f,0,6)
            seed=two_support(1-step(f,0,4),0,.27)
            T=with_lower(T,blendpose(seed,{k:T[k] for k in seed},t))
            T=floor_adjust(T,.085*step(f,3,9)+.074*(step(f,5,11)-step(f,11,22)))
        elif st=='JumpLoop':T=floor_adjust(T,.085)
        elif st=='JumpLand':
            raw=samples[st][f]['pelvis'].translation.z
            dip=clamp((.877-raw)/.391,0,1)
            T=with_lower(T,two_support(.52*dip+.48*(step(f,0,6)-step(f,6,28)),0,.279))
        elif st=='Dead':
            if f<24:
                a=step(f,15,24)
                seed=two_support(step(f,0,18),0,.211)
                T=with_lower(T,blendpose(seed,{k:T[k] for k in seed},a))
            if f>=63:T=U1[0]
            elif f>14:T=floor_adjust(T,.00035*step(f,23,32))
        elif st=='Roll':
            T=floor_adjust(T,.332*(step(f,2,7)-step(f,7,13)))
            if f>=29:
                seed=two_support(1-step(f,29,40),0,.153)
                T=with_lower(T,blendpose({k:T[k] for k in seed},seed,step(f,29,36)))
                T=floor_adjust(T)
        out[f]=T
    if src_meta[st]['loop']:out[len(r)-1]=out[0]
    return out
def stage06(bank):
    b={k:stabilise(k,r) for k,r in bank.items() if k not in ('Backward','GetUp')}
    b['GetUp']=bank['GetUp'];b['Backward']={i:b['Walk'][40-i] for i in range(41)}
    return b
def angles06(b):
    for st,r in b.items():
        ar=np.array([[pitch_angle(T,side(k,s)) for k in ('thigh','shin','foot')] for T in r.values() for s in (1,-1)])
        rng=np.r_[ar.min(0),ar.max(0)]
        if min(rng[0],-rng[3])< -75.5 or rng[3]>22 or rng[4]>116 or rng[2]<-38.6 or rng[5]>14:
            print(st,np.round(rng,2).tolist())
