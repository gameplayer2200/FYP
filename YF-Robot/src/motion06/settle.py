"""Support transfer and pack contact for the player's 73-frame Dead action.

Load after getup, jump, retarget and polish. Call settle_dead(f, T) on the
smoothed Dead pose, before baking. U1[0] is the evaluated GetUp start.
"""

# frame, hip Y, hip Z, hip pitch
_SETTLE_HIP=(
    (12,.104,.840,-2.2),(15,.126963,.80063,-2.77778),(18,.134,.783,-5),
    (20,.139,.758,-11),(22,.157,.710,-21),(24,.194,.613,-32.7),
    (26,.240,.445,-44.8),(27,.254,.347,-52.5),(28,.260,.261,-61.5),
    (29,.263,.211,-70.5),(30,.263,.188,-76.7),(31,.263,.181,-80.1),
    (32,.263,.180,-81))

_SETTLE_L=(
    (15,-.153,0,0),(18,-.176,-5,.041),(21,-.315,-17,.094),
    (24,-.522,-33,0),(25,-.500,-41,0),(26,-.476,-50,0),
    (27,-.457,-58,0),(28,-.442,-64,0),
    (30,-.426,-70,0),(32,-.421,-72,0),(35,-.564,-87,.282),
    (38,-.596,-84,.226),(43,-.611,-76,.065),(48,-.604,-70,.017),
    (55,-.596,-68,0))

_SETTLE_R=(
    (15,.070,27.8,0),(18,.059,30,0),(21,.059,30,0),
    (23,.059,30,0),(24,.059,30,0),
    (25,-.058,17,.010),(26,-.177,3,.022),(28,-.342,-31,.05),
    (30,-.445,-55,.094),(33,-.48,-70,.229),(38,-.472,-79,.358),
    (41,-.543,-82,.26),(45,-.584,-66,.032),(48,-.590,-59,.005),
    (55,-.592,-58,0))

# The original gait contact table stops at -30 degrees. Integrate the
# actual contact height to roll the left heel down without horizontal skid.
_SETTLE_ARC={}
def _settle_heel(a):
    key='foot.L'
    points=_up_cloud(key)
    if _SETTLE_ARC.get('cloud') is not points:
        yz=points[:,1:3]-np.array([Dg(key).y,Dg(key).z])
        alpha=np.linspace(33.,72.,79)
        heights=np.array([-np.min(yz[:,1]*cos(r)-yz[:,0]*sin(r))
                          for r in np.radians(alpha)])
        travel=np.r_[0.,np.cumsum((heights[:-1]+heights[1:])*.5*radians(.5))]
        _SETTLE_ARC.update(cloud=points,table=(alpha,travel))
    return -.522+float(np.interp(-a,*_SETTLE_ARC['table']))


def settle_dead(f,T):
    """Replace leg and axial controls, preserving the source arm choreography."""
    if f>=55:
        return U1[0]
    if f<=15:
        return with_lower(T,two_support(step(f,0,18),0,.211))
    G=U1[0]
    p0=pt(G,'hips')
    # Settle onto the same pack contact as GetUp. Once down, the leg
    # rebound does not lever the pelvis up and down on a changing minimum.
    hy,hz,hp=_jump_curve(_SETTLE_HIP,f)
    hy+=(p0.y-.263)*step(f,27,32)
    hz+=(p0.z-.180)*step(f,27,32)
    B=start_body(pelvis=(0,hy,hz),r=rx(hp))
    for s,track in ((1,_SETTLE_L),(-1,_SETTLE_R)):
        k=side('foot',s)
        y,a,z=_jump_curve(track,f)
        if s>0:
            if 24<=f<=32:
                y=_settle_heel(a)
            elif f>32:
                y+=(_settle_heel(-72)+.421)*(1-step(f,32,35))
        elif f<=24:
            a=30*step(f,0,18)
            y=.153+roller(a)[0]
        else:
            y+=(.153+roller(30)[0]-.059)*(1-step(f,24,26))
        y+=(pt(G,k).y-track[-1][1])*step(f,48,55)
        z+=-_up_low(k,rx(a)@shift(-Dg(k)))
        _up_leg(B,s,hy,hz,hp,(y,z,a))
    w=step(f,25,32)
    for k in ('waist','chest','neck','head'):
        chain(B,k,mixR(rot4(relative(T,k)),rot4(relative(G,k)),w))
    # At 44 the source controls have returned to rest. Settle any residual
    # finger transforms and keep the same arm socket axes on the approach.
    B=with_lower(G if f>=48 else T,B)
    if 44<=f<48:
        for s in (1,-1):
            t=step(f,44,48)
            change_arm(B,s,controlmix(socket(T,s),socket(G,s),t))
            for k in dig.names('L' if s>0 else 'R'):
                chain(B,k,mixR(rot4(relative(T,k)),rot4(relative(G,k)),t))
    return floor_adjust(B,0,True)


def settle_track(rows,substeps=1):
    """Resample the support phase before baking to avoid contact interpolation dips."""
    result={f:settle_dead(f,rows[f]) for f in range(73)}
    for f in range(0,55):
        for j in range(1,substeps):
            u=j/substeps
            a,b=rows[f],rows[f+1]
            T=blendpose(a,b,u)
            for s in (1,-1):
                change_arm(T,s,controlmix(socket(a,s),socket(b,s),u))
            result[f+u]=settle_dead(f+u,T)
    return dict(sorted(result.items()))

