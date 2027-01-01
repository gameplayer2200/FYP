"""Author editable single-slot Blender 5 Actions without an external player."""
if 'newacts' not in globals():newacts={}
def values(bg,k,p,series,i=0,mode='LINEAR'):
    fc=bg.fcurves.new(p,index=i,group_name=k)
    points=fc.keyframe_points
    points.add(len(series))
    points.foreach_set('co',np.asarray(series,dtype=np.float32).reshape(-1))
    for p in points:p.interpolation=mode
    fc.update()
    return fc
def channels(a):
    return a.layers[0].strips[0].channelbags[0]
def armkeys(a):
    bg=channels(a)
    def legacy_copy(k,src=None):
        seen={fc.array_index for fc in bg.fcurves if fc.data_path==rig.pose.bones[k].path_from_id('rotation_quaternion')}
        for axis in range(4):
            if axis in seen:continue
            path=rig.pose.bones[k].path_from_id('rotation_quaternion')
            if src:
                before=next(f for f in bg.fcurves if f.data_path==rig.pose.bones[src].path_from_id('rotation_quaternion') and f.array_index==axis)
                series=[tuple(f.co) for f in before.keyframe_points]
            else:
                series=[(i,1 if axis==0 else 0) for i in a.frame_range]
            values(bg,k,path,series,axis)
    for s in (1,-1):legacy_copy(side('drive',s),side('upper',s))
    for k in handles:legacy_copy(k)
    a.use_fake_user=True
def bake06(key,name,frames,faces=((0,1),),loop=False,markers=()):
    assert win.scene==sc and sc['revision']=='Motion_06'
    assert len(skel_all)==44
    if key in newacts:
        o=newacts.pop(key)
        assert o.get('Motion06')==key
        if rig.animation_data.action==o:rig.animation_data.action=None
        bpy.data.actions.remove(o)
    a=bpy.data.actions.new(name)
    newacts[key]=a;a['Motion06']=key
    a.use_fake_user=True
    slot=a.slots.new('OBJECT',rig.name)
    ly=a.layers.new('机械关节')
    bg=ly.strips.new(type='KEYFRAME').channelbags.new(slot)
    data=list(sorted(frames.items()))
    for k in skel_all:
        bp=rig.pose.bones[k]
        rr=bp.path_from_id('rotation_quaternion')
        qs=[];ls=[];prev=None
        for f,t in data:
            m=local(t,k)
            q=q4(m)
            if prev and q.dot(prev)<0:q.negate()
            prev=q
            qs.append((f+1,tuple(q)))
            if k in ('root','hips'):ls.append((f+1,tuple(m.translation)))
            elif m.translation.length>.000012:raise ValueError((k,f,'unexpected joint translation',m.translation))
        for i in range(4):
            seq=[(f,v[i]) for f,v in qs]
            if max(abs(x-qs[0][1][i]) for _,x in seq)<1.e-7:seq=[seq[0],seq[-1]]
            values(bg,k,rr,seq,i)
        if ls:
            for i in range(3):values(bg,k,bp.path_from_id('location'),[(f,v[i]) for f,v in ls],i)
    values(bg,'表情','["自动表情"]',[(f+1,n) for f,n in faces],0,'CONSTANT')
    a.use_frame_range=True
    a.frame_start=1;a.frame_end=data[-1][0]+1
    a.use_cyclic=loop
    for f,label in markers:
        row=a.pose_markers.new(label);row.frame=int(f+1)
    assert len(bg.fcurves)==183
    return a
def use_action(a,frame=1):
    if isinstance(a,str):a=newacts[a]
    rig.animation_data.action=a
    rig.animation_data.action_slot=a.slots[0]
    rig['表情编号']=0;rig.update_tag()
    n=math.floor(frame)
    sc.frame_set(n,subframe=frame-n)
    bpy.context.view_layer.update()
def recall():
    return {b.name:b.matrix@rest_all[b.name].inverted() for b in rig.pose.bones}
def recall_err(T):
    U=recall()
    return max(((U[k]@Dg(k)-T[k]@Dg(k)).length*1000,k) for k in skel_all)
def checkpoint06(path):
    data=set([sc,*texts,*base_actions,*newacts.values()])
    for a in [*base_actions,*newacts.values()]:a.use_fake_user=True
    assert len(sc.objects)>2400 and len([o for o in sc.objects if o.type=='ARMATURE'])==1
    bpy.data.libraries.write(str(path),data,fake_user=True,compress=True)
    print(path,path.stat().st_size,'Actions',len(base_actions)+len(newacts))
def jump_keys(charged):
    f0,f1=(60,119) if charged else (12,39)
    result={}
    for i in range(jump_end(charged)):
        steps=32 if f0-5<=i<f0 or f1<=i<f1+4 else 8 if i<f0 or i>=f1 else 2
        for j in range(steps):
            f=i+j/steps
            result[f]=drives(default_hands(jump(f,charged)))
    f=jump_end(charged)
    result[f]=drives(default_hands(jump(f,charged)))
    return result
def first_pack():
    for a in base_actions:armkeys(a)
    bake06('Lock','01   以下犯上  |  Thumb Lock',G,((0,1),(7,8),(17,1),(76,2),(82,1)),markers=[(0,'站定'),(19,'送腕'),(33,'相扣'),(51,'展示'),(67,'松开'),(98,'复位')])
    track=mod('slide_track')
    m={i/8:slideT(i/8) for i in range(481)}
    bake06('Slide','02   滑铲  |  Slide • Travel',m,((0,1),(6,10),(37,8),(51,1)),markers=[(0,'冲刺接入'),(8,'脚跟触地'),(17,'低位滑行'),(32,'制动'),(47,'停稳')])
    bake06('SlideInPlace','03   滑铲  |  Slide • In Place',{f:track.in_place(T,shift) for f,T in m.items()},((0,1),(6,10),(37,8),(51,1)))
    for charged,key,name,faces in [(False,'Leap','04   跳跃  |  Jump • Full',[(0,1),(8,10),(19,3),(39,7),(51,1)]),(True,'ChargeLeap','05   蓄力跳  |  Charged Jump • Full',[(0,1),(12,10),(60,5),(119,7),(133,1)])]:
        TS=jump_keys(charged)
        bake06(key,name,TS,faces)
    sc.frame_start=1;sc.frame_end=101;sc.frame_step=1
    use_action('Lock',52)
    print('check',recall_err(G[51]),qa.thumb_gap()['gap_mm'],rig['自动表情'])
    use_action(base_actions[0],9)
    print('legacy',max(b.rotation_quaternion.angle for b in rig.pose.bones if b.name in handles))
    use_action('Lock',52)
    assert recall_err(G[51])[0]<.005
