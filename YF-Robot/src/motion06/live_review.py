"""Checks of the evaluated armature and moving signal leads."""
def inspect_live(key, interval=1, start=1, end=None, prefix='',strict=True):
    a=newacts[key] if isinstance(key,str) else key
    end=end if end!=None else int(a.frame_end)
    live=mod('live_cable_check').LiveCableCheck(qa)
    out={};err=[];peaks=[];ground=[];cf={};gaps=[]
    for f in np.arange(start,end+.000001,interval):
        use_action(a,float(f));T=recall()
        if strict:
            novel=live.check(skip_reference=True)
            if novel:cf[float(f)]=[(q['a'],q['b']) for q in novel]
        if key=='Lock' and 34<=f<=68:
            hit=qa.thumb_gap()
            gaps.append((float(hit['gap_mm']),bool(hit['overlap']),float(f)))
        for s in (1,-1):
            k=side('upper',s);j=side('drive',s);h=side('hand',s)
            err.append((70*((T[k].to_3x3()-T[j].to_3x3())@(tail(k)-Dg(k)).normalized()).length,float(f)))
            v=pt(T,h)-pt(T,side('fore',s))
            peaks.append((degrees(v.angle(T[h].to_3x3()@(-Z))),float(f),int(s)))
        low=shoe.lowest(T)
        ground.append((float(low['z'])*1000,float(f),low['bone']))
    out.update(n=len(ground),axis_mm=max(err),wrist_degrees=max(peaks),min_z_mm=min(ground),max_z_mm=max(ground),novel=cf)
    if gaps:out.update(thumb_min_mm=min(gaps),thumb_max_mm=max(gaps),overlap=sum(int(x[1]) for x in gaps))
    print(a.name,len(cf),'leads',[(f,v[:2]) for f,v in list(cf.items())[:2]],{k:v for k,v in out.items() if k!='novel'})
    (work/(prefix+str(key)+'-live.json')).write_text(json.dumps(out,indent=1,ensure_ascii=False),encoding='utf8')
    return out
def legacy_review():
    paths={rig.pose.bones[k].path_from_id('rotation_quaternion') for k in handles}
    for a in base_actions:
        fs=[c for c in channels(a).fcurves if c.data_path in paths]
        assert len({(c.data_path,c.array_index) for c in fs if not c.mute})==96,a.name
        assert max(abs(p.co.y-float(c.array_index==0)) for c in fs for p in c.keyframe_points)<1e-6,a.name
        for f in [a.frame_range[0],sum(a.frame_range)*.5,a.frame_range[1]]:
            use_action('Lock',52); use_action(a,float(f)); U=recall()
            assert max(abs(x) for k in handles for row in (relative(U,k)-I) for x in row)<2e-5,(a.name,f)
            assert all(abs(rig.pose.bones['drive.'+s].rotation_quaternion.normalized().dot(rig.pose.bones['upper.'+s].rotation_quaternion.normalized()))>.999999 for s in ('L','R'))
    use_action('Lock',52)
    print('5 legacy actions, 96 digit curves each, 3 lock-to-legacy transitions each: OK')
