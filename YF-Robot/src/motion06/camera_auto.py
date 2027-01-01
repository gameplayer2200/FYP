"""Blender preview, single camera. The framing index is a constant rig property.
All transforms use native driver expressions, with no handlers or plug-ins.
"""
SHOT06='审查机位'
SHOT_PATH06='["'+SHOT06+'"]'
def shots06():
    def aim(e,f,angle):
        axis=V(f)-V(e)
        return (*e,*axis.to_track_quat('-Z','Y').to_euler('XYZ'),12.0/math.tan(radians(angle*.5)))
    def orbit(a,e,y,z,d,angle):
        a,e=radians(a),radians(e)
        t=V((0,y,z))
        pos=t+V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))*d
        return aim(pos,t,angle)
    e=V((0,-.28,.16))
    front=aim((0,-1.57,1.554),(0,-.27,1.399),53.5)
    return [front,aim(e,e+rx(56.69).to_3x3()@-Y,60),
            orbit(68,5,-.05,.935,4.26,34),
            orbit(-61,3,-.04,1.73,6.9,34),
            orbit(-61,3,-.04,2.53,9.7,34),
            orbit(52,4,-.145,1.012,4.17,34),
            orbit(33,5,-.04,.978,4.64,34),front]
def mode06(a):
    return {'Lock':0,'Self':1,'Slide':2,'SlideInPlace':2,'Leap':3,'ChargeLeap':4,'Door':5}.get(
        a.get('Motion06'),7 if a.name.startswith('YF • 18 Expressions') else 6)
def camera_curve06(cam,prop,i,j,params):
    owner=cam.data if prop=='lens' else cam
    if owner.animation_data:
        for f in list(owner.animation_data.drivers):
            if f.data_path==prop and f.array_index==(i if i>=0 else 0):
                assert any(t.id==rig and t.data_path==SHOT_PATH06 for v in f.driver.variables for t in v.targets)
                if i<0:owner.driver_remove(prop)
                else:owner.driver_remove(prop,i)
    fc=owner.driver_add(prop) if i<0 else owner.driver_add(prop,i)
    d=fc.driver
    d.type='SCRIPTED'
    v=d.variables.new();v.name='m';v.type='SINGLE_PROP'
    t=v.targets[0];t.id=rig;t.data_path=SHOT_PATH06
    def transform(name,bone,axis):
        v=d.variables.new();v.name=name;v.type='TRANSFORMS'
        t=v.targets[0];t.id=rig;t.bone_target=bone
        t.transform_type='LOC_'+axis;t.transform_space='WORLD_SPACE'
    expr=[format(x[j],'.9g') for x in params]
    if prop=='location' and i==2:
        transform('r','root','Z')
        expr[4]+='+0.58*r'
    d.expression=''.join(expr[k]+' if m=='+str(k)+' else ' for k in range(1,8) if expr[k]!=expr[0])+expr[0]
    assert len(d.expression)<240 and d.is_simple_expression,d.expression
    return d.expression
def camera_auto06():
    cam=sc.camera
    assert win.scene==sc and sc['revision']=='Motion_06' and cam.name.startswith('YF')
    assert len(cam.constraints) in (1,2) and cam.constraints[0].subtarget=='root' and cam.constraints[0].use_y
    rig[SHOT06]=0
    rig.id_properties_ui(SHOT06).update(min=0,max=7,description='随动作自动切换审查视角。退出相机视角后可自由观察。')
    for a in [*base_actions,*newacts.values()]:
        bg=channels(a)
        m=mode06(a)
        tracks=[fc for fc in bg.fcurves if fc.data_path==SHOT_PATH06]
        if not tracks:values(bg,'审查',SHOT_PATH06,[(1,m)],0,'CONSTANT')
        else:
            assert len(tracks)==1 and tracks[0].array_index==0 and not tracks[0].mute
            assert len(tracks[0].keyframe_points)==1
            k=tracks[0].keyframe_points[0]
            assert k.interpolation=='CONSTANT' and tuple(k.co)==(1,m)
        assert len(bg.fcurves)==184
    # Follow head position with Copy Location so very small lateral values
    # remain continuous when the lens crosses the armature centre line.
    head=cam.constraints.get('YF / head position')
    if not head:
        assert len(cam.constraints)==1
        head=cam.constraints.new(type='COPY_LOCATION')
        head.name='YF / head position'
    head.target=rig;head.subtarget='head';head.head_tail=0
    head.target_space=head.owner_space='WORLD'
    head.use_x=head.use_y=head.use_z=head.use_offset=True
    for track,expr in ((cam.constraints[0],'0 if m==1 else 1'),(head,'1 if m==1 else 0')):
        assert track.target==rig and track.use_offset
        path=track.path_from_id('influence')
        if cam.animation_data:
            for fc in list(cam.animation_data.drivers):
                if fc.data_path==path:
                    assert any(t.id==rig and t.data_path==SHOT_PATH06 for v in fc.driver.variables for t in v.targets)
                    track.driver_remove('influence')
        d=track.driver_add('influence').driver;d.type='SCRIPTED'
        v=d.variables.new();v.type='SINGLE_PROP';v.name='m'
        v.targets[0].id=rig;v.targets[0].data_path=SHOT_PATH06
        d.expression=expr
        assert d.is_simple_expression
    params=shots06()
    for i in range(3):
        camera_curve06(cam,'location',i,i,params)
    for i in (0,2):
        camera_curve06(cam,'rotation_euler',i,3+i,params)
    camera_curve06(cam,'lens',-1,6,params)
    cam.rotation_euler.y=0
    cam.data.sensor_fit='VERTICAL'
    cam.data.sensor_height=24
    cam.data.clip_start=.05
    rig.update_tag();cam.update_tag();cam.data.update_tag()
    use_action('Lock',52)

def pose_camera06(key,frame):
    use_action(key,frame)
    dg=bpy.context.evaluated_depsgraph_get()
    cam=sc.camera.evaluated_get(dg)
    o=rig.evaluated_get(dg)
    a=newacts[key] if isinstance(key,str) else key
    mode=mode06(a)
    pr=shots06()[mode]
    head=o.matrix_world@o.pose.bones['head'].matrix.translation
    root=o.matrix_world@o.pose.bones['root'].matrix.translation
    xyz=V(pr[:3])+V((0,root.y,0))
    if mode==1:xyz=V(pr[:3])+head
    if mode==4:xyz.z+=root.z*.58
    R=cam.matrix_world.to_3x3()
    target=V((0.,0.,-1.))
    from mathutils import Euler
    delta=(cam.matrix_world.translation-xyz).length
    err=max((R@axis-Euler(pr[3:6]).to_matrix()@axis).length for axis in (target,Y))
    valid=all(fc.driver.is_valid for p in (cam,cam.data) for fc in p.animation_data.drivers)
    assert (int(o[SHOT06])==mode and delta<.00002 and err<.00001 and abs(cam.data.lens-pr[6])<.0001 and valid),(a.name,mode,o[SHOT06],delta,err,cam.data.lens,pr[6],valid,cam.matrix_world.translation,xyz)
    return cam,mode,delta,err
def camera_samples06(save=True):
    items=[]
    for key,frame in [('Lock',52),('Self',52),('Slide',25),('SlideInPlace',16),('Leap',27),('ChargeLeap',91),('Door',37),('PGetUp',20),('PRoll',20),('PIdle',11),(base_actions[3],72),(base_actions[4],16)]:
        cam,m,delta,err=pose_camera06(key,frame)
        label=key if isinstance(key,str) else key.name.split('• ')[1].split(' ')[0]
        fov=degrees(2*math.atan(12/cam.data.lens))
        items.append((label,m,frame,delta,err,fov))
        if save:
            e=cam.matrix_world.translation
            aim=e+cam.matrix_world.to_3x3()@V((0,0,-1))
            eye.capture(work/('screen-'+label+'.png'),e,aim,fov,600,500,scene=sc)
    use_action('Lock',52)
    return items

def safe_composition06():
    """Check projected corners of all rigid part bounds through the evaluated camera.
    In close-ups check the parts meant to be in the shot, during presentation.
    """
    corners=np.array([(x,y,z) for x in (-1.,1.) for y in (-1.,1.) for z in (-1.,1.)])
    probes={}
    for k,(_,c,r) in qa._groups.items():
        xyz=(c[:,None,:]+r[:,None,:]*corners).reshape(-1,3)
        probes[k]=np.c_[xyz,np.ones(len(xyz))]
    report={}
    with microstage() as frames:
        tmp=bpy.context.scene
        assert tmp!=sc
        tmp.collection.objects.link(sc.camera)
        tmp.camera=sc.camera
        tmp.render.resolution_x=1200;tmp.render.resolution_y=1000
        for a in [*newacts.values(),*base_actions]:
            mode=mode06(a)
            ns=int(a.frame_range[1])
            times=[1+i for i in range(ns)]
            if mode in (0,1):
                times=[34+i/4 for i in range(137)]
            use=list(probes)
            if mode==1:use=[b for b in probes if qa.side[b]]
            if mode==7:use=['head','chest']
            if mode==0:use=[b for b in probes if qa.side[b] or b.startswith(('upper.','fore.','drive.')) or b in ('head','chest')]
            worst=(2.,0,'','')
            zmin=10000;zmax=0
            for f,T in frames(a,times):
                dg=bpy.context.evaluated_depsgraph_get()
                cm=sc.camera.evaluated_get(dg)
                assert int(rig.evaluated_get(dg)[SHOT06])==mode
                Vp=np.asarray(cm.matrix_world.inverted()@rig.evaluated_get(dg).matrix_world)[:3,:]
                hfac=cm.data.lens/24.
                gx=Vp[0]*hfac/1.2
                gy=Vp[1]*hfac
                gz=-Vp[2]
                mats=np.array([T[b] for b in use])
                world_views=np.asarray([gx,gy,gz])@mats
                for q,b in enumerate(use):
                    p=probes[b]@world_views[q].T
                    z=p[:,2]
                    zmin=min(zmin,z.min());zmax=max(zmax,z.max())
                    worst_axes=np.abs(p[:,:2]/z[:,None]).max(axis=0)
                    margin=.5-max(worst_axes)
                    if margin<worst[0]:worst=(float(margin),float(f),b,'left/right' if worst_axes[0]>worst_axes[1] else 'top/bottom')
            assert zmin>cm.data.clip_start and zmax<cm.data.clip_end and worst[0]>.05,(a.name,zmin,zmax,worst)
            report[a.name]={'farthest_m':float(zmax),'samples':len(times),'shot':mode,'min_margin':worst,'parts':len(use),'closest_m':float(zmin)}
    use_action('Lock',52)
    write_detail(work/'frame-coverage.json',report)
    return report

def inspect_eye06():
    errors=[]
    with microstage() as frames:
        tmp=bpy.context.scene
        assert tmp!=sc
        tmp.collection.objects.link(sc.camera);tmp.camera=sc.camera
        for f,T in frames('Self',[1+i/4 for i in range(401)]):
            dg=bpy.context.evaluated_depsgraph_get()
            cm=sc.camera.evaluated_get(dg)
            head=rig.evaluated_get(dg).matrix_world@pt(T,'head')
            expected=head+V((0,-.28,.16))
            errors.append(((expected-cm.matrix_world.translation).length*1000,f))
    use_action('Lock',52)
    assert max(errors)[0]<.001,max(errors)
    return dict(samples=len(errors),worst_offset_mm=max(errors)[0],frame=max(errors)[1])
