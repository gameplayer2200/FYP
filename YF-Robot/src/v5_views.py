def measure_views(full=False,light=False):
    T={k:Matrix.Identity(4) for k in skel}
    for s in (-1,1):
        for k,m in [('upper',rx(33 if s>0 else -21)),('fore',rx(-4 if s>0 else -1)),('hand',rx(-8 if s>0 else 2)@rz(s*8))]:
            key=side(k,s)
            a,_,parent=skel[key]
            T[key]=T[parent]@Matrix.Translation(a)@m@Matrix.Translation(-a)
    prepare_intersection()
    print('Study stance',contacts(T))
    old=rig.animation_data.action;ff=sc.frame_current
    for o in [cam,deck]+[bpy.data.objects[n] for n in origins]:o.hide_set(True)
    for c in sc.collection.children:
        if 'Cyclorama' in c.name or 'Metrology' in c.name:c.hide_viewport=True
    temp=bpy.data.actions.new('YF • Orthographic study only')
    try:
        rig.animation_data.action=temp;apply_pose(T,1);sc.frame_set(1)
        W,H=(920,1610) if full else (635,1111)
        for n,az in [('front',0),('side',90),('rear',180)]:
            snap(n,1,az,0,(0,-.04 if az==90 else 0,.979),2.12,1,W,H)
        if not light:
            W,H=(1320,1050) if full else (855,635)
            for n,az in [('hip-front',0),('hip-side',90),('hip-back',180),('hip-cut',36),('hip-rear',138)]:
                snap(n,1,az,0 if az%90==0 else 6,(0,-.013,1.068),.493,1,W,H)
            sw,sh=(1200,880) if full else (880,655)
            snap('pivot',1,20,4,(0,-.009,1.249),.439,1,sw,sh)
            snap('knee',1,30,6,(.153,-.025,.666),.451,1,sw,sh)
            snap('fork',1,148,-1,(.153,-.021,.68),.408,1,sw,sh)
            snap('mantle',1,148,1,(0,.009,1.222),.469,1,sw,sh)
    finally:
        rig.animation_data.action=old;bpy.data.actions.remove(temp)
        rig['表情编号']=0;rig.update_tag();sc.frame_set(ff)

