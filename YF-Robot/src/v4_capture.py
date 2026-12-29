use('v4_views')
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
            (D/'screenshots/v4'/(name+'.png')).write_bytes(png);print(name,len(png))
        finally:off.free()

def do_review_04():
    # Capture the gallery in solid mode, avoiding any offline render or playback.
    assert not busy and not bpy.app.is_job_running('RENDER')
    capture_family()
    measure_views(full=True)
    rig.animation_data.action=actions[4];rig['表情编号']=0;rig.update_tag();sc.frame_set(41)
    print('Orthographic captures ready')
do_review_04()
