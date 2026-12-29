# Named, independently reusable rigid-link actions, and one editable presentation reel.
clips={'walk':32,'run':22,'squat':90}
chapters={'walk':(1,3),'run':(97,4),'squat':(185,1)}
def animate():
    global actions
    start=time.time()
    rig.animation_data_create()
    rig.animation_data.action=None
    for a in list(bpy.data.actions):
        if a.name.startswith('YF • ') and a.users<=1:bpy.data.actions.remove(a)
    actions=[]
    def new(name):
        a=bpy.data.actions.new('YF • '+name)
        a.use_fake_user=True
        rig.animation_data.action=a
        actions.append(a);return a
    def key(mode,count,base,subdiv,include_last=True):
        for i in range(count*subdiv+int(include_last)):
            pose_t=i/subdiv
            apply_pose(solve(mode,pose_t,True)[0],base+pose_t)
    def linear(a):
        for lay in a.layers:
            for strip in lay.strips:
                for bag in strip.channelbags:
                    for fc in bag.fcurves:
                        for k in fc.keyframe_points:k.interpolation='LINEAR'
    for mode,total in clips.items():
        a=new(mode.upper()+'  |  Root motion')
        key(mode,total,1,4)
        linear(a)
    master=new('Field test  |  WALK   RUN   SQUAT')
    sc.timeline_markers.clear()
    for mode,(base,count) in chapters.items():
        sc.timeline_markers.new(mode.upper()+'  /  '+str(base),frame=base)
        key(mode,count*clips[mode],base,4,mode=='squat')
    linear(master)
    sc.frame_start=1;sc.frame_end=274;sc.frame_set(1)
    print('bake',round(time.time()-start,2),[(a.name,tuple(a.frame_range)) for a in actions])
def chair():
    for o in [cam,deck]+[bpy.data.objects[n] for n in origins]:
        for c in list(o.constraints):
            if c.name=='YF / tracking':o.constraints.remove(c)
        c=o.constraints.new('COPY_LOCATION');c.name='YF / tracking'
        c.target=rig;c.subtarget='root';c.use_x=False;c.use_z=False;c.use_offset=True
def scene_save():
    sc.frame_set(1)
    track('walk',8)
    look(27,7,2.38,(0,-.094,.997),1500,1800,76)
    chair()
    sc.cycles.samples=40;sc.render.filepath='//renders/YF-'
    bpy.context.view_layer.update()
    fname=D/'YF robot.blend'
    bpy.data.libraries.write(str(fname),{sc,*actions},fake_user=False,compress=True)
    with bpy.data.libraries.load(str(fname)) as (src,out):
        check={'scenes':list(src.scenes),'actions':list(src.actions),'armatures':list(src.armatures),'objects':len(src.objects),'unrelated':[k for k in src.objects if not k.startswith('YF')],'materials':len(src.materials)}
    print('file',fname.stat().st_size,check)
    assert len(check['scenes'])==1 and len(check['actions'])==4 and not check['unrelated']
    (D/'work/blend-check.json').write_text(json.dumps(check,ensure_ascii=False,indent=2),encoding='utf8')
    for o in [cam,deck]+[bpy.data.objects[n] for n in origins]:
        for c in list(o.constraints):
            if c.name=='YF / tracking':o.constraints.remove(c)
    return check
def verify_bake(cross=True,sub=1):
    # Read sampled pose matrices back from Blender. The FK matrices used to create
    # the keys are not substituted here. The test includes both sides and the actual mesh soles.
    start=time.time();results={};err=[];pairs=defaultdict(list)
    if cross:prepare_intersection()
    for mode,(base,count) in chapters.items():
        maxdiff=0;mins=[];drifts=[];flights=[];stat=[];last={}
        for i in range(clips[mode]*count*sub):
            frame=base+i/sub
            sc.frame_set(int(frame),subframe=frame-int(frame))
            T={k:rig.pose.bones[k].matrix@rest[k].inverted() for k in skel}
            expected,spec=solve(mode,i/sub,True)
            maxdiff=max(maxdiff,max(float(np.max(np.abs(np.asarray(T[k])-np.asarray(expected[k])))) for k in skel))
            # Repeated cycles of the same kinematics have identical intersections.
            if cross and i<clips[mode]*sub:
                hits=contacts(T)
                for (n,m),qty in hits.items():pairs[n+' / '+m].append([frame,qty])
            for s in [-1,1]:
                key=side('foot',s)
                h=T[key]@skel[key][0]
                zmin=(sole@np.array(T[key])[2,:3])+h.z
                zlow=float(zmin.min());mins.append(zlow)
                a=spec[s][-1]
                on=spec[s][4]
                if on:
                    stat.append(abs(zlow))
                    # Track the sole point that is lowest halfway through the interval.
                    if s in last:
                        h0,m0,a0=last[s]
                        k=int(np.argmin(sole@(m0[2,:3]+np.array(T[key])[2,:3])))
                        drift=(np.array(T[key])[:3,:3]-m0[:3,:3])@sole[k]+np.array(h)-h0
                        drifts.append(float(np.linalg.norm(drift[:2])))
                    last[s]=(np.array(h),np.array(T[key]),a)
                else:
                    last.pop(s,None)
                    flights.append(zlow)
        results[mode]={'frames':count*clips[mode],'samples_per_frame':sub,'max_matrix_delta':maxdiff,'worst_contact_mm':1000*max(stat),'min_z_mm':min(mins)*1000,'peak_contact_delta_mm':max(drifts)*1000,'max_lift_mm':max(flights,default=0)*1000}
    results['cross_link_pairs']=pairs if cross else None
    sc.frame_set(1)
    print('audit duration',round(time.time()-start,2),'contacts',len(pairs),list(pairs.keys())[:16])
    for m in clips:print(m,results[m])
    (D/'work'/('baked-contact-'+str(sub)+'.json')).write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf8')
    return results

