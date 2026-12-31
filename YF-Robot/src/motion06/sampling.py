"""Collision checks on the motion actually evaluated by Blender."""
rigtest={}
def rigid_qa(keys,label,rate=2,reuse=.0):
    frames={}
    for k in keys:
        seq=observe06(k,rate)
        name=k if isinstance(k,str) else k.name
        frames.update({(name,f+1):T for f,T in seq.items()})
    bad=scanframes(frames,label,reuse=reuse)
    print('collisions',Counter(i[0] for i,h in bad))
    return {'poses':len(frames),'test_rate':rate,'reuse_mm':reuse,'hits':len(bad),'examples':[(k,[(q['a'],q['b']) for q in v[:3]]) for k,v in bad[:8]]}
def movement_qa():
    global rigtest
    rigtest={}
    for name,keys,rate in [('hands',['Lock','Self'],4),('sliding',['Slide','SlideInPlace'],4),('jumps',['Leap','ChargeLeap'],2)]:
        rigtest[name]=rigid_qa(keys,name+'-play',rate)
        write_detail(work/'test-summary.json',rigtest)
def player_qa():
    rigtest['player']=rigid_qa(['P'+st for st in src_meta]+['Door'],'play-player',2)
    write_detail(work/'test-summary.json',rigtest)
def older_qa():
    rigtest['original']=rigid_qa(base_actions,'play-original',1)
    write_detail(work/'test-summary.json',rigtest)

def hand_path06():
    """Angles in armature space on quarter frames. Palm sign uses the observer."""
    ang=mod('check_catalog')._angle
    out={}
    for key in ('Lock','Self','Door'):
        seq=sorted(observe06(key,4).items())
        by_side={}
        for s in (1,-1):
            h=side('hand',s)
            def palm(T):
                return (T[h].to_3x3()@(-s*X)).normalized()
            def facing(T):
                eye_direction=(pt(T,'head')+V((0,-.28,.16))-pt(T,h)).normalized() if key=='Self' else -Y
                return palm(T).dot(eye_direction)
            a,b=(36,60) if key=='Door' else (33,67)
            face=[facing(T) for f,T in seq if a<=f<=b]
            def step(n):
                track=seq[::n]
                pairs=list(zip(track,track[1:]))
                rot=max((ang(A[h].to_quaternion(),B[h].to_quaternion()),f+1,g+1) for (f,A),(g,B) in pairs)
                norm=max((degrees(palm(A).angle(palm(B))),f+1,g+1) for (f,A),(g,B) in pairs)
                travel=max(((pt(A,h)-pt(B,h)).length*1000,f+1,g+1) for (f,A),(g,B) in pairs)
                return {'rotation_deg':rot,'normal_deg':norm,'wrist_travel_mm':travel}
            by_side[h]={'hold_frames':[a+1,b+1], 'palm_dot_range':[min(face),max(face)],'max_per_frame':step(4),'max_per_quarter_frame':step(1)}
            if key=='Lock':assert min(x*s for x in face)>0
            if key=='Self':assert min(-x*s for x in face)>0
        out[key]=by_side
    write_detail(work/'palm-path.json',out)
    return out
