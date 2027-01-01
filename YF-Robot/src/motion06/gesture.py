"""以下犯上. Shoulder drive, mechanical roll, complementary palms and thumb lock."""
LOCK_ANGLE=(-2.0162627511711007,-1.4848221991819894,-2.9939559605897057)
LOCK_POS=(-.00908461981858839,-.4691634796896025,1.4662490080708834)
HAND_KEYS=tuple(k for k in skel_all if k.startswith(('hand.','index.','middle.','outer.','thumb.')))
HOOK_KEYS=('drive','upper','fore','hand')
LINKAGE=lock_basis()
def roll_angle(T,s):
    n=side('upper',s)
    axis=(tail(n)-Dg(n)).normalized()
    q=q4(T[side('drive',s)].inverted()@T[n])
    if q.w<0:q.negate()
    return degrees(2*atan2(axis.dot(q.axis)*sin(.5*q.angle),q.w))
def pitch_angle(T,k):
    v=relative(T,k).to_3x3()@Z
    return degrees(atan2(-v.y,v.z))
def axarm(T,s,drive,roll,elbow,hand=I):
    b=side('upper',s);r=rx(drive)
    chain(T,side('drive',s),r)
    chain(T,b,r@Matrix.Rotation(radians(roll),4,tail(b)-Dg(b)))
    chain(T,side('fore',s),rx(-elbow))
    chain(T,side('hand',s),hand)
def socket(T,s):
    return (pitch_angle(T,side('drive',s)),roll_angle(T,s),-pitch_angle(T,side('fore',s)),rot4(relative(T,side('hand',s))))
def readypose(release=0,ext=0):
    # Move the opposers apart in depth first, then open laterally.
    T=solve('squat',0)[0]
    V0=V(LOCK_POS)
    for s in [1,-1]:
        k=side('hand',s)
        A=shift(V0+V((s*(.004*release+.048*ext),s*.0045*release+.016*ext,-s*(.003*release+.010*ext))))@turn(LOCK_ANGLE)
        w=A@pt(LINKAGE,k)
        f,e=coax(T,s,w)
        if e>.00004:raise ValueError(('unreached',s,e))
        for key in (k,*dig.names('L' if s==1 else 'R')): T[key]=A@LINKAGE[key]
    return drives(T)
def blendpose(T,U,t):
    if t<=.000001:return {k:m.copy() for k,m in T.items()}
    if t>=.999999:return {k:m.copy() for k,m in U.items()}
    B={}
    for k in skel_all:
        if k not in T or k not in U:continue
        a,p=relative(T,k),relative(U,k)
        B[k]=(B[skel_all[k][2]] if skel_all[k][2] else I)@shift((a@Dg(k)).lerp(p@Dg(k),t))@mixR(a,p,t)@shift(-Dg(k))
    return B
def wrist_guard(H,s,limit=63.65):
    v=(Dg(side('hand',s))-Dg(side('fore',s))).normalized()
    d=H.to_3x3()@-Z
    ang=degrees(v.angle(d))
    if ang<=limit:return H
    return Matrix.Rotation(radians(ang-limit),4,d.cross(v))@H
def gesture(f,assemble=readypose):
    # 100 frames at 30 Hz. The small dip is anticipation. Hold the thumbs as
    # a single assembly while the torso pushes forwards and the head responds.
    R=step(f,5,25)-step(f,76,98)
    prep=step(f,1,5)-step(f,5,12)
    P=step(f,30,39)-step(f,63,72)
    extend=step(f,19,29)-step(f,72,82)
    lock=step(f,27,33)-step(f,67,73)
    settle=step(f,38,49)-step(f,56,67)
    A=assemble(1-lock,1-extend)
    T=solve('squat',0)[0]
    chain(T,'waist',rx(1.5+1.8*prep+2.65*P-.63*settle))
    chain(T,'chest',rx(1.5+1.1*prep+1.3*P-.36*settle))
    head=step(f,8,22)-step(f,23,43)
    chain(T,'neck',rz(3.4*(step(f,31,46)-step(f,57,72))))
    chain(T,'head',rx(-3+7.5*head-7*P+1.15*settle))
    for s in [1,-1]:
        dr,ro,el,hr=socket(A,s)
        k=side('hand',s)
        t=R
        b=step(f,7,25)-step(f,76,96)
        m=step(f,10,24)-step(f,77,93)
        u=step(f,8,23)-step(f,78,95)
        axarm(T,s,mix(3+6.5*prep,dr,t),ro*b,mix(10+2*prep,el,t)+9.5*sin(pi*t),wrist_guard(mixR(rx(2)@rz(8*s),hr,m),s))
        for tkey in dig.names('L' if s==1 else 'R'):
            chain(T,tkey,mixR(I,rot4(relative(A,tkey)),u))
    return T
def fixwire(size=.003):
    for o in rig.children:
        if 'Opposer load sensor' not in o.name:continue
        pts=o.data.splines[0].bezier_points
        pts[3].co.y=-.117-size
        pts[2].co.y=-.106-size*.5
        o.data.update_tag()
    bpy.context.view_layer.update()

def scanframes(frames,fn='gesture',show=True,reuse=.002):
    bt=mod('batch_check').BatchCheck(qa,reuse_mm=reuse)
    issues=bt.scan(frames)
    data={str(f):[(q['bone_a'],q['bone_b'],q['a'],q['b']) for q in hits] for f,hits in issues}
    (work/(fn+'-rigid.json')).write_text(json.dumps(data,ensure_ascii=False,indent=1),encoding='utf8')
    if show:print(fn,len(frames),len(issues),bt.stats()['mean_ms'],[(k,(v[0],v[-1],len(v))) for k,v in summarize(issues).items()][:14])
    return issues
def summarize(issues):
    labels=defaultdict(list)
    for i,hits in issues:
        for a,b in set((q['bone_a'],q['bone_b']) for q in hits):labels[(a,b)].append(i)
    return labels
