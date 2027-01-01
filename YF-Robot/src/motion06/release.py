"""Assemble and validate the portable YF-only Blender file; no Unity writes."""
from hashlib import sha256
def title06():
    use_action('Lock',52)
    sc.frame_start=1;sc.frame_end=101;sc.use_preview_range=False
    sc.render.fps=30;sc.render.fps_base=1
    rig.hide_set(False)
    for ob in list(bpy.context.selected_objects):
        if ob!=rig:ob.select_set(False)
    rig.select_set(True)
    bpy.context.view_layer.objects.active=rig
    sc.display.shading.color_type='MATERIAL'
    sc.display.shading.light='STUDIO'
    sc.display.shading.show_cavity=True
    sc.display.shading.cavity_type='BOTH'
    sc['动作说明']='01 正面手势 | 02/03 滑铲 | 04/05 跳跃 | 06 开门 | 07 第一人称 | P01–P21 玩家动作'
    rig['notes']='44 rigid joints • 4 digits each • +X left, −Y forward • metres • 30 fps'
    cam=sc.camera
    # The earlier tracking constraint adds root Y while travelling.
    assert cam.parent is None and all(c.type=='COPY_LOCATION' and c.use_offset for c in cam.constraints)
    cam.data.type='PERSP'
    cam.location=(0,-1.57,1.554)
    cam.rotation_mode='XYZ'
    cam.rotation_euler=(V((0,-.27,1.399))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24
    cam.data.lens=12/math.tan(radians(53.5/2.))
    cam.data.shift_x=cam.data.shift_y=0
    sc.render.resolution_x=1200;sc.render.resolution_y=1000
    sc.render.resolution_percentage=100
    sc.render.use_persistent_data=False
    camera_auto06()
    t=texts[0]
    old=t.as_string()
    if '【胸屏】' in old:old=old.split('【胸屏】')[-1].strip()
    t.name='巡检机 · 动作与表情.txt';t.use_fake_user=True
    t.clear()
    guide=[
        '实验室巡检机     动作版 06     30 fps',
        '默认动作 01「以下犯上」停在第 52 帧。Shift + 左方向键回到第 1 帧，空格播放。',
        '按小键盘 0 查看动作机位。切换动作会自动改变取景。看全身请退出相机视角，按小键盘 1 和 Home。实体视图颜色选「材质」。',
        '在摄影表的「动作编辑器」中选中骨架并切换动作。更长的片段请按下方范围修改结束帧。',
        '第 34 到 68 帧双拇指相扣。机器人左手掌心向外，食中指朝上。右手手背向外，食中指朝下。',
        '07 单独调整了双臂位置，让第一人称低头时看得清双手。俯角约 57°，第 52 帧手型清晰。首尾垂手时双手离开视野。正面展示请用 01。',
        '02 带约 2.916 米位移。03 保留相同肢体动作并移除根位移。',
        '04/05 由根骨带起跳高度。06 是开门抬掌、持姿与收势的组合，未附带门体。',
        'P01 至 P21 分别对应玩家动画控制器的状态。重复片段首尾姿态相同，循环播放可将结束帧提前一帧。','',
        '【动作范围】']
    for a in sorted([*newacts.values(),*base_actions],key=lambda x:x.name):
        lo,hi=map(int,a.frame_range)
        guide.append(f'{lo:3d} – {hi:3d}    {a.name}')
    guide+=['','【胸屏】',old]
    t.write(chr(10).join(guide))
    bpy.context.view_layer.update()
    print('active',sc.frame_current,rig.animation_data.action.name,'camera',tuple(sc.camera.matrix_world.translation),'actions',len(base_actions)+len(newacts),'items',len(sc.objects))
def check_lock06():
    result={}
    for key in ['Lock','Self']:
        use_action(key,52)
        T=recall()
        grip=qa.thumb_gap()
        v={k:float((T[k]@tail(k)-pt(T,k)).normalized().z) for k in handles if k.startswith(('index.','middle.'))}
        if key=='Lock':
            assert all(x>.85 if k.endswith('.L') else x<-.85 for k,x in v.items())
        assert not grip['overlap'] and grip['gap_mm']<.025
        cable=mod('wire_test').check(rig)
        assert cable['ok']
        result[key]={'thumb':grip,'elbow_delta_mm':abs(pt(T,'fore.L').z-pt(T,'fore.R').z)*1000,'wrist_angle_deg':[float(x[1]) for x in both(T)],'fingers_z':v,'cables':{k:u for k,u in cable.items() if k!='wires'}}
    use_action('Lock',52)
    return result
def file06(filename):
    assert sc==win.scene and sc.get('revision')=='Motion_06'
    assert len(sc.objects)==2422 and len(base_actions)==5 and len(newacts)==28
    assert all(o.name.startswith('YF') for o in sc.objects)
    assert all(len({(x.data_path,x.array_index) for x in channels(a).fcurves if x.data_path!=SHOT_PATH06})==183 for a in [*base_actions,*newacts.values()])
    assert len(rig.data.bones)==44
    title06()
    for a in [*base_actions,*newacts.values()]:
        assert len(channels(a).fcurves)==184 and len({(x.data_path,x.array_index) for x in channels(a).fcurves})==184
    camera_samples06(False)
    details=check_lock06()
    assert [(x.frame,x.name) for x in newacts['Lock'].pose_markers]==[(1,'站定'),(20,'送腕'),(34,'相扣'),(52,'展示'),(68,'松开'),(99,'复位')]
    assert rig.animation_data.action_slot==newacts['Lock'].slots[0] and sc.frame_current==52
    assert int(rig['表情编号'])==0
    assert filename.parent.resolve()==work.resolve()
    checkpoint06(filename)
    report=mod('audit_file').audit(filename)
    print('audit',report['ok'],report['errors'][:3],report['warnings'][:3],report.get('cleanup'))
    write_detail(work/'reload.json',report)
    write_detail(work/'grip-details.json',details)
    assert report['ok'] and not report['warnings'] and report['file']['timeline']==[1,101,52]
    return report
