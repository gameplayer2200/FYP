use('snapshots')
def snap(name,fr=17,az=22,el=6,aim=(0,-.025,.97),height=2.18,faceid=0,W=970,H=1370):
    import gpu,struct,zlib
    assert not bpy.app.is_job_running('RENDER') and not busy
    w=next(w for w in bpy.context.window_manager.windows if w.scene==sc)
    a=next(a for a in w.screen.areas if a.type=='VIEW_3D')
    reg=next(r for r in a.regions if r.type=='WINDOW')
    v=a.spaces.active
    v.overlay.show_overlays=False;v.show_gizmo=False
    v.shading.type='SOLID';v.shading.color_type='MATERIAL';v.shading.light='STUDIO'
    v.shading.show_cavity=True;v.shading.cavity_type='BOTH'
    v.shading.background_type='VIEWPORT';v.shading.background_color=(.061,.077,.093)
    rig['表情编号']=faceid;rig.update_tag();sc.frame_set(fr);bpy.context.view_layer.update()
    dy=rig.pose.bones['root'].head.y
    aa=radians(az);e=radians(el);p=Vector(aim)+Vector((0,dy,0))
    z=Vector((sin(aa)*cos(e),-cos(aa)*cos(e),sin(e)))
    viewmat=(Matrix.Translation(p+z*5)@(-z).to_track_quat('-Z','Y').to_matrix().to_4x4()).inverted()
    proj=Matrix.Diagonal((2*H/(W*height),2/height,-.1,1));proj[2][3]=-1
    with bpy.context.temp_override(window=w,area=a,region=reg):
        off=gpu.types.GPUOffScreen(W,H)
        try:
            off.draw_view3d(sc,w.view_layer,v,reg,viewmat,proj,do_color_management=True,draw_background=True)
            with off.bind():
                buf=gpu.state.active_framebuffer_get().read_color(0,0,W,H,4,0,'UBYTE')
                buf.dimensions=W*H*4;data=bytes(buf)
            def block(t,b):
                return struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b)&0xffffffff)
            lines=b''.join(b'\x00'+data[j*4*W:(j+1)*4*W] for j in reversed(range(H)))
            png=b'\x89PNG\r\n\x1a\n'+block(b'IHDR',struct.pack('>IIBBBBB',W,H,8,6,0,0,0))+block(b'IDAT',zlib.compress(lines,3))+block(b'IEND',b'')
            (D/'screenshots/v5'/(name+'.png')).write_bytes(png);print(name,len(png))
            return data
        finally:off.free()

def write_triptych(name,cols,W,H):
    """Write equal-sized adjacent Blender viewports to a single PNG, without resampling."""
    import struct,zlib
    assert len(cols)==3 and all(len(c)==4*W*H for c in cols)
    def part(k,body):
        return struct.pack('>I',len(body))+k+body+struct.pack('>I',zlib.crc32(k+body)&0xffffffff)
    stride=W*4
    stream=zlib.compressobj(level=4)
    with (D/'screenshots/v5'/(name+'.png')).open('wb') as out:
        out.write(b'\x89PNG\r\n\x1a\n')
        out.write(part(b'IHDR',struct.pack('>IIBBBBB',3*W,H,8,6,0,0,0)))
        for i in reversed(range(H)):
            block=stream.compress(b'\0'+b''.join(c[stride*i:stride*(i+1)] for c in cols))
            if block:out.write(part(b'IDAT',block))
        out.write(part(b'IDAT',stream.flush()))
        out.write(part(b'IEND',b''))
    print(name,'viewport data:',3*W,H)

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
        columns=[]
        for n,az in [('front',0),('side',90),('rear',180)]:
            columns.append(snap(n,1,az,0,(0,-.04 if az==90 else 0,.979),2.12,1,W,H))
        write_triptych('views',columns,W,H);columns.clear()
        if not light:
            W,H=(1320,1050) if full else (855,635)
            detail=[]
            for n,az in [('hip-front',0),('hip-side',90),('hip-back',180),('hip-cut',36),('hip-rear',138)]:
                buff=snap(n,1,az,0 if az%90==0 else 6,(0,-.013,1.068),.493,1,W,H)
                if az%90==0:detail.append(buff)
            write_triptych('transition',detail,W,H);detail.clear()
            sw,sh=(1200,880) if full else (880,655)
            snap('pivot',1,20,4,(0,-.009,1.249),.439,1,sw,sh)
            snap('knee',1,30,6,(.153,-.025,.666),.451,1,sw,sh)
            snap('fork',1,148,-1,(.153,-.021,.68),.408,1,sw,sh)
            snap('mantle',1,148,1,(0,.009,1.222),.469,1,sw,sh)
    finally:
        rig.animation_data.action=old;bpy.data.actions.remove(temp)
        rig['表情编号']=0;rig.update_tag();sc.frame_set(ff)

def capture_review05():
    assert not busy and not bpy.app.is_job_running('RENDER')
    capture_family()
    measure_views(full=True)
    rig.animation_data.action=actions[4];rig['表情编号']=0;rig.update_tag();sc.frame_set(41)
    print('Viewport captures complete')
capture_review05()
