"""Set up a private copy of the character and articulated digits."""
def neutral():
    rig.animation_data.action=None
    for b in rig.pose.bones:
        b.rotation_mode='QUATERNION'
        b.matrix_basis=Matrix.Identity(4)
    rig['表情编号']=0
    rig['自动表情']=1
    rig.update_tag()
    sc.frame_set(1)
    bpy.context.view_layer.update()

def bind():
    global dig,qa,rest_all,skel_all,handles,sole,armgeo,figures
    assert win.scene==sc and sc['revision']=='Motion_06'
    neutral()
    dig=mod('digits')
    old={o.name:o.matrix_world.copy() for o in rig.children if o.parent_bone.startswith('hand')}
    handles=dig.install(rig)
    rest_all={b.name:b.matrix_local.copy() for b in rig.data.bones}
    skel_all={b.name:(b.head_local.copy(),b.tail_local.copy(),b.parent.name if b.parent else None) for b in rig.data.bones}
    print('joints',len(handles),len(rest_all),len(sc.objects),'delta',max([max(abs(i-j) for u,v in zip(m,sc.objects[n].matrix_world) for i,j in zip(u,v)) for n,m in old.items() if sc.objects.get(n)]))
    src('qa')
    geometry()
    init_contact()
    qa=mod('contact_check').ContactCheck(rig)
    base=qa.check(scope='all')
    print('rest pairs',len(base),[(q['a'],q['b']) for q in base[:4]])
    qa.mark_reference()
    print('binding',len(base_actions),len(geo),len(sole))
    rig['notes']='42 articulated rigid links • 4 digits per hand • metres • forward -Y • 30 fps'
