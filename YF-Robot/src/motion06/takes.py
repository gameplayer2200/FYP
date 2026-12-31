"""Player controller timings and editable retargeted takes."""
LABELS06={'Idle':'待机','Walk':'行走','Run':'冲刺','Backward':'后退','CrouchIdle':'蹲伏','CrouchWalk':'蹲行','JumpStart':'起跳','JumpLoop':'滞空','JumpLand':'着陆','Charging':'充电','TorchIdle':'持灯','PickUp':'拾取','SpellEnter':'开门起势','SpellExit':'开门收势','Hit':'受击','Dead':'瘫倒','Interact':'交互','SitIdle':'坐姿','Dance':'舞步','Roll':'前滚翻','GetUp':'重启起身'}
RATES06={'Walk':4,'Backward':4,'Run':16,'CrouchWalk':4,'JumpStart':12,'JumpLoop':1,'JumpLand':12,'Roll':12,'Dead':4,'GetUp':8,'PickUp':6,'SpellEnter':3,'SpellExit':3,'Interact':2,'Dance':4,'Hit':3}
FACES06={'Idle':[(0,1),(43,17),(46,1)],'Run':[(0,8)],'CrouchIdle':[(0,6)],'CrouchWalk':[(0,8)],'JumpStart':[(0,10),(9,7)],'JumpLoop':[(0,7)],'JumpLand':[(0,7),(4,10),(18,1)],'Charging':[(0,5)],'TorchIdle':[(0,16)],'PickUp':[(0,1),(3,6),(12,12),(22,1)],'SpellEnter':[(0,1),(6,8)],'SpellExit':[(0,8),(10,1)],'Hit':[(0,7),(3,9),(9,1)],'Dead':[(0,10),(19,13),(33,15)],'GetUp':[(0,15),(6,17),(11,7),(26,8),(41,1)],'Interact':[(0,1),(7,6),(18,8),(45,1)],'SitIdle':[(0,11)],'Dance':[(0,3),(13,18),(24,3)],'Roll':[(0,8),(13,17),(19,13),(36,1)]}
def contact_mix(A,B,t):
    T=blendpose(A,B,t)
    for s in (1,-1):
        ctl=controlmix(socket(A,s),socket(B,s),t)
        change_arm(T,s,ctl)
    return T
def sample_player(st,f,b):
    i=int(f);a=f-i;r=b[st]
    T=r[i].copy() if a<.000001 else contact_mix(r[i],r[i+1],a)
    if st in GAITS:
        T=with_lower(T,locomotion(st,f,srclerp(st,f)))
    if st=='JumpLand':
        def dip(j):
            raw=samples[st][j]['pelvis'].translation.z
            return .52*clamp((.877-raw)/.391,0,1)+.48*(step(j,0,6)-step(j,6,28))
        T=with_lower(T,two_support(mix(dip(i),dip(min(38,i+1)),a),0,.279))
    if st in ('JumpLand','Roll'):
        end=src_meta[st]['frames']
        if f>=end-8:T=contact_mix(T,b['Idle'][0],step(f,end-8,end))
    if st=='Roll':T=floor_adjust(T,.332*(step(f,2,7)-step(f,7,13)))
    if st=='Dead' and 15.<f<63.:T=floor_adjust(T,.00035*step(f,23,32),True)
    if st=='JumpStart':T=floor_adjust(T,.085*step(f,3,9)+.074*(step(f,5,11)-step(f,11,22)))
    if st=='GetUp':T=floor_adjust(T,0,True)
    return T
def game_takes(b):
    result={}
    for st,row in src_meta.items():
        n=row['frames'];sub=RATES06.get(st,1)
        if st=='Backward':
            data={n-f:t for f,t in result['Walk'].items()}
        else:
            data={i/sub:sample_player(st,i/sub,b) for i in range(n*sub+1)}
        if row['loop']:data[n]=data[0]
        result[st]=dict(sorted(data.items()))
    return result
def bake_player(st,ts):
    row=src_meta[st]
    name='P%02d   %s  |  %s'%(list(src_meta).index(st)+1,st,LABELS06[st])
    a=bake06('P'+st,name,ts,FACES06.get(st,((0,1),)),row['loop'])
    a['source_clip']=row['clip']
    a['player_state']=st
    a['source_speed']=float(row['speed'])
    a['sample_rate']=30*RATES06.get(st,1)
    return a
def door_take(b):
    def target(st,f):return sample_bank(b,st,f)
    poses={}
    for i in range(313):
        f=i/4
        t=door(f,target)
        for s in (1,-1):change_arm(t,s,socket(t,s))
        poses[f]=floor_adjust(t,0,True)
    return poses
def assemble_player(frames,appear,skip=()):
    for st,ts in frames.items():
        if st not in skip:bake_player(st,ts)
    bake06('Door','06   开门  |  Door • Full',appear,[(0,1),(6,8),(64,6),(72,1)],False,[(0,'抬臂'),(36,'开始开门'),(60,'门开到位'),(78,'回稳')])
def report_player():
    check=mod('check_catalog').verify({'%s'%k:newacts['P'+k] for k in src_meta},samples,rig)
    print('Controller check', {k:v for k,v in check.items() if k in ('timing_ok','errors','wrong_loop_flags','seams_continuous','review','ok')})
    (work/'controller-test.json').write_text(json.dumps(check,ensure_ascii=False,indent=2),encoding='utf8')
    return check
