def build_revision():
    global module,dest
    assert not bpy.app.is_job_running('RENDER') and not globals().get('busy',False)
    assert all(o.name.startswith('YF') for o in sc.objects)
    clear();materials()
    for i,module in enumerate(parts,1):
        dest=coll('%02d  •  '%i+module.title())
        local=dict(globals());exec(read('field/'+module),local);local['build']()
    module='livery';dest=coll('17  •  Camera')
    use('instrument');optics()
    for o in sc.objects:
        if o.type=='FONT' and 'YF' in o.data.body:
            o.data.body='RANGE    /    35 mm'
    before=widths()
    addedStructure()
    # Pocket the leading return where the forearm nests at full flexion.
    # The side section and visible arm width are unchanged.
    for ob in list(sc.objects):
        if ob.get('part')!='carrier' or not ob.name.endswith(' • Outboard armour'):continue
        delta={1365:.004,1385:.0118,1413:.0118,1442:.0068}
        for v in ob.data.vertices:
            d=delta.get(round(v.co.z*1000),0)
            if d:v.co.y+=d*clamp01((.014-v.co.y)/.021)
        ob.data.update()
    display()
    module='trim';dest=coll('20  •  Service fittings')
    for section in ['head','shoulder','hand','neck']:
        local=dict(globals());exec(read('detail_'+section),local);local['build']()
    resize()
    module='carrier';dest=coll('21  •  Bearings and guards')
    for section in ['waist','thigh','shin','fore','chest']:
        use('detail_'+section)
        globals()['refine_'+section]()
    for ix,section in enumerate(['waist','girdle','spine','femur','knee','apron','yoke'],22):
        module='v4_'+section;dest=coll('%02d  •  '%ix+section.title())
        local=dict(globals());exec(read(module),local);local['build']()
    for ob in list(sc.objects):
        if ob.get('part')=='v4_waist' and ob.name.split(' • ')[-1] in ('Floating waist seal','Boot crimp'):
            d=ob.data
            bpy.data.objects.remove(ob,do_unlink=True)
            if not d.users:bpy.data.meshes.remove(d)
    for ix,section in enumerate(['boot','iliac','saddle','posterior','wing','crest','gimbal'],29):
        module='v5_'+section;dest=coll('%02d  •  '%ix+section.title())
        local=dict(globals());exec(read(module),local);local['build']()
    use('colour');livery()
    after=widths()
    print('profiles',before,after)
    (D/'work/profile-comparison.json').write_text(json.dumps(dict(before=before,after=after)),encoding='utf8')
    rigging();stage()
    sc.render.use_persistent_data=False
    sc.frame_set(1)
    bpy.context.view_layer.update()

