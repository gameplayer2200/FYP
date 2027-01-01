import bpy, json
for m in bpy.data.materials:
    if not m.use_nodes: continue
    p=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
    if not p: continue
    info={'mat':m.name}
    for k in ['Base Color','Metallic','Roughness','IOR','Alpha','Normal','Emission Color','Emission Strength']:
        s=p.inputs.get(k)
        if s is None: continue
        if s.is_linked:
            l=s.links[0]; info[k]='LINK '+l.from_node.name+'('+l.from_node.type+') '+l.from_socket.name
        else:
            v=s.default_value
            info[k]=[round(x,3) for x in v] if hasattr(v,'__len__') else round(v,3)
    print('MATINFO '+json.dumps(info,ensure_ascii=False))
    for n in m.node_tree.nodes:
        if n.type in ('TEX_IMAGE','NORMAL_MAP','BUMP','MAPPING','MIX','MATH'):
            print('NODE',n.name,n.type,[(i.name,str(i.default_value)) for i in n.inputs if not i.is_linked and hasattr(i,'default_value') and i.type in ('VALUE','RGBA')][:4])