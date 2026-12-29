def reread(path):
    import hashlib
    assert path.parent in [D,D/'work'] and sc.get('YF_id')=='01a2c21e' and not busy
    assert not bpy.app.is_job_running('RENDER')
    summary={'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}
    original=set(bpy.data.user_map().keys())
    tmp=bpy.data.scenes.new('YF verification • '+sc['YF_id'])
    try:
        with bpy.data.libraries.load(str(path),link=False) as (src,out):
            assert len(src.scenes)==1 and len(src.armatures)==1 and len(src.actions)==5
            assert not getattr(src,'libraries',[]) and not src.images
            names=[n for n in src.objects if ' • LED ' in n or n=='YF • Motion']
            assert len(names)==19,names
            out.objects=names
            out.actions=src.actions[:]
            summary.update(scenes=len(src.scenes),objects=len(src.objects),actions=len(src.actions),leds=len(names)-1)
        for obj in out.objects:
            assert obj not in original
            tmp.collection.objects.link(obj)
        test=next(o for o in tmp.objects if o.type=='ARMATURE')
        assert len(test.data.bones)==18
        assert test['表情编号']==0 and '18 Expressions' in test.animation_data.action.name
        summary['bones']=len(test.data.bones)
        led=[o for o in tmp.objects if o.get('index')]
        assert all(o.parent==test and o.parent_bone=='chest' for o in led)
        assert all(all(v.targets[0].id==test for v in o.animation_data.drivers[0].driver.variables) for o in led)
        with bpy.context.temp_override(scene=tmp,view_layer=tmp.view_layers[0]):
            def confirm(frame,choice,expected):
                test['表情编号']=choice;test.update_tag();tmp.frame_set(frame)
                dg=bpy.context.evaluated_depsgraph_get()
                assert dg.scene==tmp
                lit=[int(o['index']) for o in led if abs(o.evaluated_get(dg).location.y)<.0001]
                assert lit==[expected],(frame,choice,expected,lit,test['自动表情'])
            for i in range(1,19):confirm((i-1)*15+1,0,i)
            for i in range(1,19):confirm(40+i,i,i)
            test.animation_data.action=next(a for a in out.actions if 'Field test' in a.name)
            for f,i in [(1,1),(25,17),(45,2),(100,7),(127,8),(241,15),(250,3)]:confirm(f,0,i)
            summary.update(automatic=18,manual=18,motion_cues=7)
        print('Verified disk rig',summary)
        (D/'work/reloaded.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf8')
        return summary
    finally:
        # Drop only temporary checks and the data explicitly loaded from this file.
        created=set(bpy.data.user_map().keys())-original
        removable=[x for x in created if x==tmp or x.name.startswith('YF')]
        bpy.data.batch_remove(ids=removable)
        assert bpy.context.scene==sc and rig.name in sc.objects
        print('Test data released',len(removable))
