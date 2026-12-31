"""Read the project's UAL files in an isolated temporary Blender scene."""
manifest=json.loads((M/'player_clips.json').read_text('utf-8-sig'))
fbxpath=D.parent/manifest['states'][0]['source_fbx']
def receive():
    global studio,act_in,player,new_ids
    assert win.scene==sc and not bpy.app.is_job_running('RENDER')
    before=set(bpy.data.actions)
    studio=bpy.data.scenes.new('YF06 | source only')
    studio.render.fps=30
    try:
        win.scene=studio
        with bpy.context.temp_override(window=win,scene=studio,view_layer=studio.view_layers[0]):
            result=bpy.ops.wm.fbx_import(filepath=str(fbxpath),use_anim=True,anim_offset=1.0)
            print('FBX',result,len(studio.objects))
            player=next(o for o in studio.objects if o.type=='ARMATURE')
            act_in=[a for a in bpy.data.actions if a not in before]
            print(player.name,player.matrix_world,[(b.name,tuple(round(c,4) for c in player.matrix_world@b.head_local)) for b in player.data.bones if b.name in {'root','pelvis','thigh_l','upperarm_r','upperarm_l','hand_l','lowerarm_l','foot_l','ball_l','spine_03','Head'}])
            print('actions',len(act_in),[(a.name,list(a.frame_range),[s.identifier for s in a.slots][:3]) for a in act_in if any(k in a.name for k in ('Walk_Loop','Idle_Loop','Jump_Start'))][:8])
            print([a.name for a in act_in][:6])
    finally: win.scene=sc

def sample_source():
    # Source data in metres, X left / -Y forward / +Z up. Keep offsets as
    # well as positions. Never write the temporary FBX armature to the asset.
    global samples,src_bind,src_meta
    samples={};src_meta={i['state']:i for i in manifest['states']}
    names=[b.name for b in player.data.bones]
    src_bind={b.name:b.matrix_local.copy() for b in player.data.bones}
    def get(i):
        a=next(a for a in act_in if a.name==i['take'])
        assert abs(a.frame_range[1]-a.frame_range[0]-i['frames'])<.02
        player.animation_data.action=a
        rows=[]
        for f in range(i['frames']+1):
            frame=1+(i['frames']-f if i['reverse'] else f)
            studio.frame_set(frame)
            forw=Matrix.Diagonal((-1,-1,1,1))@player.matrix_world
            rows.append({b.name:forw@b.matrix for b in player.pose.bones})
        return rows
    try:
        win.scene=studio
        for ob in studio.objects:
            if ob!=player:ob.hide_viewport=True
        with bpy.context.temp_override(window=win,scene=studio,view_layer=studio.view_layers[0]):
            for i in manifest['states']:
                if i['take']:samples[i['state']]=get(i)
    finally:
        win.scene=sc
    print('Sampled',len(samples),sum(map(len,samples.values())),len(names))
    for k in ('Idle','SpellEnter','JumpStart','Roll','Dead','SitIdle','Walk'):
        for i in ([0,len(samples[k])//2,-1] if k in ('Roll','Dead','JumpStart') else [-1]):
            print(k,i,np.round([list(samples[k][i][x].translation) for x in ('pelvis','Head','hand_l','foot_l','foot_r')],3).tolist())
    print('finger names',[k for k in names if k.endswith('_l')][:26])
