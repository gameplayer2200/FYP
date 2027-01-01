import bpy, json, sys
out=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else 'inspect.json'
data={'version':bpy.app.version_string,'scene':bpy.context.scene.name,'frameStart':bpy.context.scene.frame_start,'frameEnd':bpy.context.scene.frame_end,'fps':bpy.context.scene.render.fps,'objects':[],'actions':[],'materials':[],'images':[]}
for o in bpy.data.objects:
    d={'name':o.name,'type':o.type,'parent':o.parent.name if o.parent else None,'loc':[round(v,4) for v in o.location],'rot':[round(v,4) for v in o.rotation_euler],'scale':[round(v,4) for v in o.scale],'dimensions':[round(v,4) for v in o.dimensions],'hide_render':o.hide_render}
    if o.type=='MESH':
        d.update(verts=len(o.data.vertices),polys=len(o.data.polygons),mats=[s.material.name if s.material else None for s in o.material_slots],uv=[u.name for u in o.data.uv_layers],mods=[(m.name,m.type) for m in o.modifiers])
    if o.animation_data:
        d['action']=o.animation_data.action.name if o.animation_data.action else None
        d['drivers']=len(o.animation_data.drivers)
        d['nla']=[(t.name,[(s.name,s.action.name if s.action else None,s.frame_start,s.frame_end) for s in t.strips]) for t in o.animation_data.nla_tracks]
    data['objects'].append(d)
for a in bpy.data.actions:
    data['actions'].append({'name':a.name,'frame_range':list(a.frame_range),'layers':len(a.layers),'slots':len(a.slots)})
for m in bpy.data.materials:
    d={'name':m.name,'use_nodes':m.use_nodes,'blend_method':m.blend_method}
    if m.use_nodes:
        d['nodes']=[(n.name,n.type,getattr(n,'image',None).name if getattr(n,'image',None) else '') for n in m.node_tree.nodes]
    data['materials'].append(d)
for i in bpy.data.images:
    data['images'].append({'name':i.name,'filepath':i.filepath,'packed':bool(i.packed_file),'size':list(i.size),'colorspace':i.colorspace_settings.name})
open(out,'w',encoding='utf8').write(json.dumps(data,ensure_ascii=False,indent=1))
print('D09_INSPECT_DONE')