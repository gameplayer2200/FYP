"""UAL2_LayToIdle, mechanical retarget. Requires motion.py and motion06/kin.py.

Sample getup(f) at source frames 0..46 (30 Hz). The returned 18 transforms
are absolute displacements from the neutral assembly. Keep the fingers in
their assembled curl via default_hands(T), then call drives(T).
"""
_lay06 = mod('lay_curves')
_up_clouds = {}


def _up_cloud(bone):
    """Bind-space points. Include the four unrotated digits in wrist contacts."""
    if bone not in _up_clouds:
        group = {bone}
        if bone.startswith('hand.'):
            group.update(k for k in skel_all if k.endswith(bone[-2:]) and
                         k.startswith(('thumb.', 'index.', 'middle.', 'outer.')))
        _up_clouds[bone] = np.concatenate([g[2] for g in geo.values() if g[0] in group])
    return _up_clouds[bone]


def _up_low(bone, T):
    row = np.asarray(T[2], dtype=float)
    return float((_up_cloud(bone) @ row[:3]).min() + row[3])


def _up_pose(f, cue):
    # RootT tracks the mass centre. Offset it to the YF pitch axle. Keep the
    # pelvis low during the side push so the left hand can carry weight.
    y, z = cue['root'][1:]
    hy = y-.055+.040*step(f,8,22)+.055*step(f,21,30)-.045*step(f,34,46)
    hz = (.169+(z-.079)*.977-.103*step(f,0,11)-.029*(step(f,1,5)-step(f,5,9))
          -.018*step(f,11,19)+.120*step(f,19,30)+.003*step(f,30,45)
          -.049*(step(f,13,20)-step(f,20,28)))
    pitch = (-81+14*step(f,3,12)+31*step(f,9,24)+25*step(f,20,35)
             +11*step(f,29,46)-10*(step(f,10,20)-step(f,20,29)))
    return hy, hz, pitch


def _up_foot(f, s, cue):
    # Keep the left heel under the outstretched leg while the right folds.
    # Plant the right shoe first, then step it back only once the left bears.
    if s>0:
        angle = -68*(1-step(f,8,21))
        y = mix(-.596,-.156,step(f,8,23))
        lift = .052*sin(pi*step(f,8,23))
    else:
        angle = -58*(1-step(f,0,11))+18*sin(pi*step(f,28,41))
        y = mix(cue['foot.R'][1]+.038,-.152,step(f,5,11))
        y = mix(y,.177,step(f,28,41))
        lift = .044*sin(pi*step(f,0,11))+.044*sin(pi*step(f,28,41))
    # The heel reaches beyond the ordinary walk contact table at -68°.
    b = side('foot',s)
    z = -_up_low(b,rx(angle)@shift(-Dg(b)))
    return y,z+lift,angle


def _up_spine(f, raw):
    load = step(f,4,14)
    rise = step(f,28,46)
    curl = clamp((-raw['Chest Front-Back']-.308)/.576,0,1)
    pitch = 1+13*load+2.75*step(f,20,29)-13.75*rise
    roll = 1.2*step(f,4,17)*(1-step(f,22,39))
    twist = (3.6*step(f,5,16)
             +(2.7*raw['UpperChest Twist Left-Right']-3.6)*step(f,20,29))
    waist = (pitch,roll,twist)
    chest = (pitch,roll,twist)
    neck = (0,0,-twist)
    head = (5*load+7*curl-19*step(f,15,33)+13*rise,0,0)
    return waist,chest,neck,head


def _up_wrist(f, s, cue):
    # Contact is measured on the actual four curled digits. The wrist ball is
    # above the floor. The right supports on 8..12 and starts to release before the left (12..20).
    key = side('hand',s)
    z = cue[key][2]
    base = rx(-54 if s>0 else -64)@rz(-90*s)
    support_z = .00035-_up_low(key,base@shift(-Dg(key)))
    if s>0:
        load,release,down = step(f,5,12),step(f,20,31),step(f,30,46)
        wrist = V((mix(.365,.465,load)-.084*down,
                   mix(.165,.486,load)-.487*down,
                   support_z+max(0,z-.029)*.90*step(f,20,25)+.061*sin(pi*load)
                   +.084*(step(f,19.95,23)-step(f,25,31))))
    else:
        load,release = step(f,4,8),step(f,13,24)
        sweep,down = step(f,20,30),step(f,30,46)
        arch = step(f,14,20)-step(f,20,26)
        wrist = V((mix(-.365,-.510,load)-.03*arch+.431*sweep-.306*down,
                   mix(.175,.314,load)-.218*step(f,14,21)-.453*sweep+.353*down
                   -.10*(step(f,31,36)-step(f,36,43)),
                   support_z+max(0,z-.028)*.98*step(f,13,17)+.32*sweep
                   -.398*down+.053*sin(pi*load)))
    # Pre-rotate the palm while moving it into position, before taking load.
    ready = .23+.77*step(f,5,12) if s>0 else .55+.45*step(f,2,8)
    return wrist,base,(1-release)*ready



def _up_hinge(T,s,target):
    upper,fore,hand = [side(k,s) for k in ('upper','fore','hand')]
    u,v = Dg(fore)-Dg(upper),Dg(hand)-Dg(fore)
    chest = rot4(T['chest'])
    d = chest.transposed() @ (target-(T['chest']@Dg(upper)))
    # The upper arm pitch axle is also the shoulder casing's drive shaft.
    # A second bearing permits twist only around the upper-arm centreline.
    B,C = u.y*v.y+u.z*v.z, u.y*v.z-u.z*v.y
    q = (d.length_squared-u.length_squared-v.length_squared-2*u.x*v.x)/(2*math.hypot(B,C))
    flex = clamp(degrees(acos(clamp(q,-1,1))-atan2(-C,B)),4,108)
    w = u+rx(-flex)@v
    axis = u.normalized()
    base = axis.x*axis.dot(w)
    a,b = w.x-base,axis.cross(w).x
    # Solve the Rodrigues X component. The shoulder's Rx leaves X invariant.
    t = (d.x-base)/math.hypot(a,b)
    if abs(t)>.72:
        t = math.copysign(.72+.26*math.tanh((abs(t)-.72)/.26),t)
    twist = atan2(a,-b)-math.asin(clamp(t,-.99,.99))
    twist = clamp(twist,radians(-70),radians(70))
    spin = Matrix.Rotation(twist,4,axis)
    r = spin@w
    swing = degrees(atan2(d.y,-d.z)-atan2(r.y,-r.z))
    chain(T,upper,rx(swing)@spin)
    chain(T,fore,rx(-flex))
    return swing,degrees(twist),flex

def _up_arm(T,f,s,cue):
    target,support,weight = _up_wrist(f,s,cue)
    hand,upper,fore = [side(k,s) for k in ('hand','upper','fore')]
    shoulder = T['chest']@Dg(upper)
    for _ in range(3):
        delta = target-shoulder
        # Smooth the straight-arm limit without scaling the rigid links.
        length = delta.length
        reach = .637
        if length>.600:
            length = .600+(reach-.600)*math.tanh((length-.600)/(reach-.600))
        end = shoulder+delta.normalized()*length
        _up_hinge(T,s,end)
        orient(T,hand,mixR(rot4(T[fore])@rx(3)@rz(s*7),support,weight))
        if not weight:
            break
        gap = _up_low(hand,T[hand])
        if gap>=0:
            break
        target.z += .00035-gap


def _up_leg(T,s,hy,hz,pitch,goal):
    # Both hinge axes stay transverse. Solve in YZ, preserving the assembled
    # 14 mm and 5 mm outboard offsets rather than rotating the hip laterally.
    y,z,angle = goal
    thigh,shin,foot = [side(k,s) for k in ('thigh','shin','foot')]
    u,v = Dg(shin)-Dg(thigh),Dg(foot)-Dg(shin)
    a,b = math.hypot(u.y,u.z),math.hypot(v.y,v.z)
    dist = math.hypot(hz-z,y-hy)
    q = atan2(y-hy,hz-z)
    alpha = acos(clamp((a*a+dist*dist-b*b)/(2*a*dist),-1,1))
    beta = acos(clamp((b*b+dist*dist-a*a)/(2*b*dist),-1,1))
    th = degrees(q-alpha-atan2(u.y,-u.z))
    sh = degrees(q+beta-atan2(v.y,-v.z))
    chain(T,thigh,rx(th-pitch))
    chain(T,shin,rx(sh-th))
    chain(T,foot,rx(angle-sh))


def getup(f):
    f = clamp(float(f),0,46)
    raw,cue = _lay06.sample(f),_lay06.targets(f)
    hy,hz,pitch = _up_pose(f,cue)
    T = start_body(pelvis=(0,hy,hz),r=rx(pitch))
    for k,a in zip(('waist','chest','neck','head'),_up_spine(f,raw)):
        chain(T,k,turn(a))
    if f<10:
        # Let the backpack roll off the ground as the first arm catches.
        gap = min(_up_low(k,T[k]) for k in ('hips','waist','chest','neck','head'))
        dz = max(.00035-gap, (.00035-gap)*(1-step(f,4,8)), .134-hz)
        hz += dz
        for k in T:
            if k!='root':
                T[k] = shift((0,0,dz))@T[k]
    for s in (1,-1):
        _up_leg(T,s,hy,hz,pitch,_up_foot(f,s,cue))
        _up_arm(T,f,s,cue)
    return T

