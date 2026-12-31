"""Decouple upper-arm axial rotation from the transverse shoulder gearbox."""
def mount():
    global qa,rests05
    assert sc['revision']=='Motion_06' and win.scene==sc
    neutral()
    prior=bpy.context.view_layer.objects.active
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    if 'drive.L' not in rig.data.bones:
        bpy.ops.object.mode_set(mode='EDIT')
        try:
            for s in [-1,1]:
                edit=rig.data.edit_bones
                b=edit.new(side('drive',s))
                ref=edit[side('upper',s)]
                b.head=ref.head;b.tail=ref.tail;b.roll=ref.roll
                b.parent=edit['chest']
        finally:bpy.ops.object.mode_set(mode='OBJECT')
    for s in [-1,1]:
        k=side('drive',s)
        b=rig.data.bones[k]
        skel_all[k]=(b.head_local.copy(),b.tail_local.copy(),'chest')
        rest_all[k]=b.matrix_local.copy()
        for o in list(rig.children):
            if o.parent_bone==side('upper',s) and o.get('part') in ('shoulder','trim'):
                dig._reparent(rig,o,k)
                if o.name in geo:
                    g=geo[o.name]
                    geo[o.name]=(k,*g[1:])
    rig.select_set(False); bpy.context.view_layer.objects.active=prior
    rig['notes']='44 joints • shoulder drives • 4 articulated digits on each hand • metres, -Y forward • 30 fps'
    bpy.context.view_layer.update()
    qa=mod('contact_check').ContactCheck(rig)
    print('baseline',len(qa.mark_reference(scope='all')),len(skel_all),'drive parts',sum(1 for o in rig.children if o.parent_bone.startswith('drive.')))
    rig.animation_data.action=next(a for a in base_actions if 'Expressions' in a.name)
    sc.frame_set(41)
    for s in [1,-1]:
        rig.pose.bones[side('drive',s)].rotation_quaternion=rig.pose.bones[side('upper',s)].rotation_quaternion.copy()
    bpy.context.view_layer.update()

def drives(T):
    for s in [1,-1]:
        k=side('upper',s);u=tail(k)-Dg(k)
        d=relative(T,k).to_3x3()@u
        tilt=degrees(atan2(d.y,-d.z)-atan2(u.y,-u.z))
        chain(T,side('drive',s),rx(tilt))
    return T
def quick(T): return [p for p in qa.check(T,scope='all') if not p['rest_count']]
