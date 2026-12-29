def panel_visibility():
    from mathutils.bvhtree import BVHTree
    # Work at bind pose in panel coordinates, and cast forward toward the observer.
    panel=[n for n,g in geo.items() if g[0]=='chest' and g[4][1]<-.1697 and 'LED' not in n]
    trees=[(n,BVHTree.FromPolygons(geo[n][2].tolist(),geo[n][3].tolist(),all_triangles=True)) for n in panel]
    pts=set(xz for i in range(1,19) for xz in glyph(i))
    counts={}
    for az,e in [(0,0),(45,0),(-45,0),(30,22),(-30,-22)]:
        eye=Vector((sin(radians(az))*cos(radians(e)),-cos(radians(az))*cos(radians(e)),sin(radians(e))))
        covered=[]
        for x,z in pts:
            origin=Vector((x*.00512,-.16970,1.578-SHORT+z*.00512))
            for name,tree in trees:
                if tree.ray_cast(origin,eye,.34)[0] is not None:
                    covered.append(name);break
        counts[str((az,e))]=len(covered)
        if covered:print(Counter(covered).most_common(4))
    print('Checks:',len(pts),'cells, occluded',counts)
    (D/'work/visibility.json').write_text(json.dumps(dict(cells=len(pts),blocked=counts)),encoding='utf8')
    return counts
def seat_screws():
    names=[]
    for s in (-1,1):
        b=side('thigh',s)
        brow=next(g for k,g in geo.items() if g[0]==b and k.endswith('Intake brow'))
        tree=BVHTree.FromPolygons(brow[2].tolist(),brow[3].tolist(),all_triangles=True)
        for suffix,axis in [('Plate screw / socket.001',Vector((0,1,0))),('Brow pin / socket',Vector((-s,0,0)))]:
            n=next(k for k,g in geo.items() if g[0]==b and k.endswith(suffix))
            a=geo[n];p=Vector((a[4]+a[5])*.5)
            hit=tree.ray_cast(p-.012*axis,axis,.035)[0]
            if hit is None:continue
            dr=(hit-p).dot(axis)-.0003
            if dr<.00015:continue
            print(n,round(dr*1000,3))
            for k in (n,n.replace('socket','hex')):
                a=geo[k]
                for v in bpy.data.objects[k].data.vertices:v.co+=dr*axis
                bpy.data.objects[k].data.update()
                a[2][:]+=dr*np.asarray(axis);a[4][:]+=dr*np.asarray(axis);a[5][:]+=dr*np.asarray(axis)
                names.append(k)
    return names
def emote_reel():
    new=bpy.data.actions.new('YF • 18 Expressions  |  表情预览')
    new.use_fake_user=True
    rig.animation_data.action=new
    for f in range(1,272):apply_pose(greeting_pose(f),f)
    for i in range(1,19):
        rig['自动表情']=i
        rig.keyframe_insert(data_path='["自动表情"]',frame=1+(i-1)*15,group='Chest / Expression')
    for layer in new.layers:
        for st in layer.strips:
            for bag in st.channelbags:
                for fc in bag.fcurves:
                    for key in fc.keyframe_points:key.interpolation='CONSTANT' if fc.data_path=='["自动表情"]' else 'LINEAR'
    for i in range(1,19):
        sc.frame_set(1+(i-1)*15)
        assert [int(o['index']) for o in icons if abs(o.location.y)<.0001]==[i]
    rig.animation_data.action=actions[3];actions.append(new)
    sc.frame_set(1);check_expressions()
def finish_v3():
    assert not bpy.app.is_job_running('RENDER') and not globals().get('busy',False)
    assert len(actions)==5
    rig.animation_data.action=actions[4]
    sc.timeline_markers.clear()
    for i,n in enumerate(emotes):
        label=str(i+1).zfill(2)+'  '+n
        if actions[4].pose_markers.get(label) is None:actions[4].pose_markers.new(label).frame=1+i*15
    for label,frame in [('WALK',1),('RUN',97),('SQUAT',185)]:
        if actions[3].pose_markers.get(label) is None:actions[3].pose_markers.new(label).frame=frame
    sc.frame_end=270
    assert not [o for o in sc.objects if o.type=='FONT' and 'YF' in o.data.body.upper()]
    assert all(o.animation_data.drivers[0].driver.is_valid for o in icons)
    rig['表情编号']=0;rig.update_tag();sc.frame_set(41)
    # Opening the file needs no add-ons. In Solid mode the emissive cells have matching viewport colours.
    sc.display.shading.color_type='MATERIAL'
    sc.display.shading.light='STUDIO'
    sc.display.shading.show_cavity=True
    sc.display.shading.cavity_type='WORLD'
    for c in list(sc.collection.children):
        if 'Metrology' in c.name:c.hide_viewport=True
    look(-15,7,2.25,(.016,-.035,.957),1650,2200,73)
    if not cam.constraints:chair()
    for o in [cam,deck]+[bpy.data.objects[n] for n in origins]:o.hide_set(True)
    bpy.context.view_layer.objects.active=rig;rig.select_set(True)
    sc.render.use_persistent_data=False;sc.render.filepath='//renders/'
    sc['revision']='03.1 / Expression matrix'
    for col in sc.collection.children:
        if 'Cyclorama' in col.name:col.hide_viewport=True
    guide=bpy.data.texts.new('巡检机  •  使用说明.txt')
    guide.write('选中骨架 YF • Motion，在物体属性的自定义属性中调整「表情编号」。\n0 为自动播放，1 到 18 为固定表情。「自动表情」是动画轨道。\n选择 18 Expressions 可逐个查看，每 15 帧切换一次。\n选择 Field test 可看走路、跑步和下蹲三段动作，结束帧设到 274。\n\n'+'\n'.join('%02d    %s'%(i+1,n) for i,n in enumerate(emotes)))
    bpy.context.view_layer.update()
    assert sum(abs(o.location.y)<.0001 for o in icons)==1
    path=D/'work/verified-expression.blend'
    bpy.data.libraries.write(str(path),{sc,guide,*actions},fake_user=False,compress=True)
    with bpy.data.libraries.load(str(path)) as (src,out):
        check={'scenes':list(src.scenes),'actions':list(src.actions),'armatures':list(src.armatures),'objects':len(src.objects),'texts':list(src.texts),'LEDs':len([n for n in src.objects if ' • LED ' in n]),'other':[k for k in src.objects if not k.startswith('YF')]}
    print(path.stat().st_size,check)
    assert len(check['scenes'])==1 and len(check['actions'])==5 and not check['other'] and check['LEDs']==18
    (D/'work/verified-expression.json').write_text(json.dumps(check,ensure_ascii=False,indent=2),encoding='utf8')

