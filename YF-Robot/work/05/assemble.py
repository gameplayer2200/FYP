exec(compile(open('E:/Github/FYP/YF-Robot/src/fieldcore.py',encoding='utf-8-sig').read(),'core.py','exec'))
use('setup')
assert (D/'work/04-before-transition/YF robot.blend').stat().st_size>4000000
assert not bpy.app.is_job_running('RENDER') and not bpy.data.filepath
for file in ('rig3','motion','bake','studio','qa','contact','expression','retrofit'):use(file)
use('v5_metrics');use('v5_build');build_revision()
geometry();new_sections=station_data('05');init_contact()
grade(2)
animate()
expressions();check_expressions()
suite(False)
print('OK',len(sc.objects),bpy.app.is_job_running('RENDER'))
for file in ['v5_final','greeting','flexcheck']:use(file)
viscounts=panel_visibility();seat_screws()
use('bearing_fit');fits=seat_guards()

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
            (D/'review/05'/(name+'.png')).write_bytes(png);print(name,len(png))
        finally:off.free()

use("v5_views");use("v5_check")
measure_views()
trouble_04=revised_integrity()
use('v5_manifold');audit_05=inspect_v5_topology()
print('faults',str(audit_05)[:1300])
use('v5_sweep');sweep_05=hip_sweep05()
print('Sweep', [(k,min(w),max(w)) for k,w in sweep_05.items()])
use('v5_lumbar_test');lum_05=lumbar_test05()
# Repeat over a conservative envelope beyond the actual waist motion.
def expanded_sweep():
    code=(D/'src/v5_lumbar_test.py').read_text(encoding='utf-8-sig')
    code=code.replace("rolls = (-2, 0, 2)","rolls = (-4, 0, 4)").replace("yaws = (-4, 0, 4)","yaws = (-6, 0, 6)")
    fn=dict(globals());exec(compile(code,"lumbar_envelope","exec"),fn)
    return fn['lumbar_test05']()

lum_05x=expanded_sweep()
print('Plus',[(k,len(v),v[0],v[-1]) for k,v in lum_05x.items()])
print('Lumbar',[(k,len(v),v[0],v[-1]) for k,v in lum_05.items()])
probe=islands(.0007)
print('detached',[(a[0],len(a)) for a in probe if len(a)<20 and any(geo[n][1].startswith('v5_') for n in a)])
print('intersections',(D/'work/intersections.json').read_text()[:1500])

