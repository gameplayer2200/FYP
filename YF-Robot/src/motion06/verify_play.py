"""Inspect evaluated Blender actions using an isolated copy of the dependency graph.

Rigid parts use ContactCheck's measured bind meshes. The cable modifiers and
display are recalculated from the real armature, not from source transforms.
"""
from contextlib import contextmanager
from time import perf_counter
def evaluated_frame():
    dep=bpy.context.evaluated_depsgraph_get()
    ev=rig.evaluated_get(dep)
    return {b.name:b.matrix.copy()@rest_all[b.name].inverted() for b in ev.pose.bones}
@contextmanager
def microstage():
    prev=rig.animation_data.action
    when=sc.frame_current+sc.frame_subframe
    assert win.scene==sc
    tmp=bpy.data.scenes.new('YF • isolated pose inspection')
    tmp.render.fps=30
    try:
        for ob in [rig,*qa.dynamic]:tmp.collection.objects.link(ob)
        with bpy.context.temp_override(scene=tmp,view_layer=tmp.view_layers[0]):
            def frames(key,fs):
                a=newacts[key] if isinstance(key,str) else key
                rig.animation_data.action=a;rig.animation_data.action_slot=a.slots[0]
                rig['表情编号']=0;rig.update_tag()
                for i,f in enumerate(fs):
                    n=math.floor(f)
                    tmp.frame_set(n,subframe=f-n)
                    if not i:assert bpy.context.evaluated_depsgraph_get().scene==tmp
                    yield f,evaluated_frame()
            yield frames
    finally:
        bpy.data.scenes.remove(tmp)
        if prev:use_action(prev,when)
        else:rig.animation_data.action=None
def live_mesh_values():
    v=mod('live_cable_check')
    dg,inv,_=qa._current()
    return {ob.name:v._lc_evaluated(ob,dg,inv)[0] for ob in qa.dynamic}
def compare_graph():
    live=mod('live_cable_check').LiveCableCheck(qa)
    ref={}
    for key,f in [('Lock',52),('Slide',18),('PSpellEnter',9),('Self',51.75)]:
        use_action(key,f)
        ref[(key,f)]=evaluated_frame(),live_mesh_values(),live.check(skip_reference=True)
    with microstage() as frames:
        for (k,f),(U,orig,hits) in ref.items():
            _,row=next(frames(k,[f]))
            t=live_mesh_values()
            print(k,f,'transforms',max(np.abs(np.asarray(m)-np.asarray(row[b])).max() for b,m in U.items()),'mesh',max(np.abs(orig[b]-t[b]).max() for b in orig))
            assert hits==live.check(skip_reference=True)
    use_action('Lock',52)
def play_test(keys,rate=1,check_dynamic=True,save=True,subframe=False):
    global observed
    if 'observed' not in globals():observed={}
    lc=mod('live_cable_check').LiveCableCheck(qa)
    start=perf_counter()
    with microstage() as frames:
        for key in keys:
            a=newacts[key] if isinstance(key,str) else key
            label=key if isinstance(key,str) else a.name
            lo,hi=map(int,a.frame_range)
            assert lo==1,(lo,a.name)
            d={'n':0,'leads_checked':check_dynamic,'collisions':{},'wrist':(0.,0,0),'axis_mm':(0.,0,0),'ground_min':(1.e6,0,''),'faces':[],'display_errors':[]}
            shown=-1
            saved={}
            for f,T in frames(key,[lo+i/rate for i in range((hi-lo)*rate+1)]):
                if check_dynamic:
                    bad=lc.check(skip_reference=True)
                    if bad:d['collisions'][f]=[(q['a'],q['b']) for q in bad]
                dg=bpy.context.evaluated_depsgraph_get()
                u=int(rig.evaluated_get(dg)['自动表情'])
                lit=[int(ob['index']) for ob in qa.dynamic if ob.get('index') and abs(ob.evaluated_get(dg).location.y)<.0001]
                if [u]!=lit:d['display_errors'].append([f,u,lit])
                if u!=shown:d['faces'].append((f,u));shown=u
                d['n']+=1
                low=shoe.lowest(T)
                d['ground_min']=min(d['ground_min'],(float(low['z'])*1000,f,low['bone']))
                for s in (1,-1):
                    b=side('upper',s);j=side('drive',s);h=side('hand',s)
                    d['axis_mm']=max(d['axis_mm'],(70*((T[b].to_3x3()-T[j].to_3x3())@(tail(b)-Dg(b)).normalized()).length,f,s))
                    v=pt(T,h)-pt(T,side('fore',s))
                    d['wrist']=max(d['wrist'],(degrees(v.angle(T[h].to_3x3()@(-Z))),f,s))
                saved[f-lo]=T
            observed[label]=saved
            print(label,d['n'],len(d['collisions']),len(d['display_errors']),round(d['wrist'][0],3),round(d['axis_mm'][0],5),round(d['ground_min'][0],4))
            if save:
                fname='play-'+str(label).replace('|','_')+'.json'
                (work/fname).write_text(json.dumps(d,ensure_ascii=False,indent=1),encoding='utf8')
    print('time',round(perf_counter()-start,2),lc.stats()['mean_ms'])
