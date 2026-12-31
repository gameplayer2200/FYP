"""Transfer UAL takes to constrained metal joints in the existing YF frame.
Root is stationary for game states. Support feet and ground roll are solved
from the tread. Body timing, aim, joint directions and grasp come from UAL.
"""
GAITS=('Walk','Run','CrouchWalk')
AIR=('JumpStart','JumpLoop','JumpLand')
SPELLS=('SpellEnter','Charging','SpellExit')
def wrap06(a):return (a+180.)%360.-180.
def srcR(m,b):return (m[b]@src_bind[b].inverted()).to_quaternion().to_matrix().to_4x4()
def xyz06(m,b):return tuple(map(degrees,srcR(m,b).to_euler('XYZ')))
def srclerp(st,f):
    rows=samples[st];i=min(int(f),len(rows)-1);a=f-i
    if a<=1.e-7 or i==len(rows)-1:return rows[i]
    return {k:v.lerp(rows[i+1][k],a) for k,v in rows[i].items()}
def floor_adjust(T,offset=0,onlyraise=False):
    dz=offset-shoe.lowest(T)['z']
    if onlyraise:dz=max(0,dz)
    if abs(dz)>1.e-7:T={k:(shift((0,0,dz))@m if k!='root' else m) for k,m in T.items()}
    return T
def planted_body(st,f,m):
    p=m['pelvis'].translation
    hy=.014+.78*(p.y-.086)
    hz=.996+.87*(p.z-.877)
    hp=0
    stance={s:(-.153*s,0) for s in (1,-1)}
    if st=='SitIdle':
        hy=.292+.5*(p.y-.331);hz=.659+.65*(p.z-.542)
        stance={s:(-.128+.017*s,0) for s in (1,-1)}
    elif st=='CrouchIdle':
        hz=.700+.62*(p.z-.47);hy=.153+.35*(p.y-.28)
        stance={1:(-.157,0),-1:(.322,31.)}
    elif st=='Dance':
        hy=.025+.65*(p.y-.09);hz=.986+.65*(p.z-.89)
        stance={s:(-.018*s,0) for s in (1,-1)}
    elif st=='Hit': hp=min(0.,xyz06(m,'pelvis')[0]+5)*.75
    goals={}
    for s,(y,a) in stance.items():
        dy,z=roller(a)
        goals[s]=(y+dy,z,a)
        hz=min(hz,z+sqrt(max(.001,.91**2-(y+dy-hy)**2)))
    T=start_body(pelvis=(0,hy,hz),r=rx(hp))
    for s,goal in goals.items():_up_leg(T,s,hy,hz,hp,goal)
    return T
def mobile_body(st,f,m):
    P=m['pelvis'].translation
    hp=xyz06(m,'pelvis')[0]
    hy=.016+.62*(P.y-.086)
    hz=.995+.94*(P.z-.877)
    if st=='Dead':hy=.016+.535*(P.y-.086)
    if st=='Roll':hy=.05+.65*(P.y-.09)
    T=start_body(pelvis=(0,hy,hz),r=rx(hp))
    for s in (1,-1):
        suffix='_l' if s>0 else '_r'
        a,b,c,d=[m[key+suffix].translation for key in ['thigh','calf','foot','ball']]
        def sag(v):return degrees(atan2(-v.y,v.z))
        u=sag(a-b)+5.216
        v=sag(b-c)-5.582
        w=degrees(atan2(c.z-d.z,c.y-d.y))-30.7086
        thigh=clamp(wrap06(u-hp),-73.,21.5)
        knee=clamp(wrap06(v-u),.7,115.)
        ankle=clamp(wrap06(w-v),-36.5,12.5)
        for k,x in [('thigh',thigh),('shin',knee),('foot',ankle)]:chain(T,side(k,s),rx(x))
    return T
def core06(T,m,st,f):
    hp=pitch_angle(T,'hips')
    sp,tilt,yaw=xyz06(m,'spine_03')
    pitch,_,look=xyz06(m,'Head')
    d=m['neck_01'].translation-m['pelvis'].translation
    lean=degrees(atan2(-d.y,d.z))
    bend=clamp(.68*wrap06(lean-hp)+.3*wrap06(sp-hp),-2.4,32.)
    turnz=clamp(yaw*.5,-7.0,7.0)
    sway=clamp(tilt*.65,-3.,3.)
    if st=='Dance':sway=clamp((m['pelvis'].translation.x-m['neck_01'].translation.x)*105,-4.,4.)
    if st in ('Roll','Dead'):sway*=.45;turnz*=.38
    for b in ['waist','chest']:
        chain(T,b,rz(turnz*.5)@ry(sway*.5)@rx(bend*.5))
    neck=clamp(wrap06(look-turnz),-32,32)
    gaze=clamp(.73*wrap06(pitch-hp-bend)-3,-19.8,11.6)
    chain(T,'neck',rz(neck));chain(T,'head',rx(gaze))
def fit_arm06(T,m,s,st,f):
    inp=m
    if st in ('Roll','Dead'):
        reference=rot4(T['chest'])@srcR(m,'spine_03').transposed()
        inp={k:reference@v for k,v in m.items()}
    dr,ro,el,H=give_arm(T,inp,s)
    if st in SPELLS and s>0:
        # The original casting take turns the palm through more than 90 degrees.
        u=step(f,1,14) if st=='SpellEnter' else 1-step(f,.5,12.5) if st=='SpellExit' else 1.
        world=rot4(T['fore.L'])
        aim=V((.16,-.24,.96)).normalized()
        normal=V((-.018,-1,-.16))
        lift=(frame2(aim,normal)@frame2(-Z,-X).transposed()).to_4x4()
        openhand=world.transposed()@lift
        H=wrist_guard(mixR(H,openhand,u),s,56.)
        chain(T,'hand.L',H)
    if st=='PickUp' and s>0:
        v,fan=_grasp_controls(m,s,st)
        held=step(f,7,10)-step(f,18,24)
        if f>10:v,fan=_grasp_controls(samples[st][-1],s,st)
        fingers(T,s,_gr_mix(v,(.49,.46,.495,.45),held),converge=fan)
    else:player_fingers(T,m,s,st)
    return T
def retarget_frame(st,f,m):
    if st in GAITS:T=locomotion(st,f,m)
    elif st in AIR+('Roll','Dead'):T=mobile_body(st,f,m)
    else:T=planted_body(st,f,m)
    core06(T,m,st,f)
    for s in (1,-1):
        if st=='Dead' and f>27:
            Q={k:t.copy() for k,t in T.items()}
            fit_arm06(Q,samples['Dead'][27],s,'Dead',27)
            a=step(f,27,44)
            p,q=socket(Q,s),socket(U1[0],s)
            axarm(T,s,*[mix(x,y,a) for x,y in zip(p[:3],q[:3])],mixR(p[3],q[3],a))
            for name in dig.names('L' if s>0 else 'R'):
                chain(T,name,mixR(relative(Q,name),I,a))
        else:fit_arm06(T,m,s,st,f)
    if st=='Dead':
        if f>=63:return U1[0]
        if f>32:T=drives(blendpose(T,U1[0],step(f,32,63)))
        T=floor_adjust(T,.00035*step(f,23,32))
    if st=='Roll':T=floor_adjust(T,max(0.,shoe.lowest(T)['z'])*(step(f,1,4)-step(f,8,15)))
    if st in AIR:T=floor_adjust(T,0,True)
    return T
def retarget_bank():
    bank={}
    for st,ms in samples.items():
        if st=='Backward':continue
        rows={i:retarget_frame(st,i,m) for i,m in enumerate(ms)}
        if src_meta[st]['loop']:rows[len(ms)-1]=rows[0]
        bank[st]=rows
    bank['Backward']={f:bank['Walk'][40-f] for f in range(41)}
    bank['GetUp']=U1
    return bank
def delta06(T,U):
    return max((degrees(2*acos(clamp(abs(q4(relative(T,k)).dot(q4(relative(U,k)))),0,1))),k) for k in T)
def describe_bank(bank):
    for st,rows in bank.items():
        a,k,i=max((*delta06(rows[j],rows[j+1]),j) for j in range(len(rows)-1))
        z=[shoe.lowest(T)['z'] for T in rows.values()]
        b=max(max(v[1] for v in both(T)) for T in rows.values())
        print(st,'step',round(a,1),k,i,'wrist',round(b,1),'height',round(min(z),4),round(max(z),3))
def sample_bank(bank,st,f):
    rows=bank[st];a=int(f)
    if f<=a+.000001:return rows[a]
    return blendpose(rows[a],rows[a+1],f-a)
def eval_contacts(bank,label='raw'):
    return scanframes({(st,f):T for st,row in bank.items() if st!='Backward' for f,T in row.items()},label)
