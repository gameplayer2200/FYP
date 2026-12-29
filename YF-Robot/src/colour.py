def livery():
    # Inlaid service faces use a light glass-filled coating. Access locks stay signal yellow.
    mat['enamel']=surface('Porcelain grey',(.486,.589,.594),.326,.363,.105)
    mat['teal']=surface('Engine enamel',(.013,.256,.268),.415,.392,.14)
    mat['ocean']=surface('Deep sea',(.019,.091,.112),.46,.412,.113)
    mat['mask']=surface('Hardened fascia',(.04,.054,.07),.72,.338,.18)
    for ob in list(sc.objects):
        if ' • ' not in ob.name or not ob.get('link') or ob.type!='MESH':continue
        name=ob.name.split(' • ',1)[1].split('.')[0]
        s=ob['link'].endswith('.L')
        m=None
        if ob.get('finish')=='blue':m='teal'
        elif ob.get('finish')=='navy':m='ocean'
        if name in ('Bent rollover shield','Quick release cover','Feed loop','Slideway cheek','Leading return','Heel wear pad','Load pickup foot','Aft web guard','Light trap'):
            m='enamel'
        if name=='Outboard armour' and not s:m='enamel'
        if name in ('Petrol cowl','Prism cradle','Distal skid','Outer gutter','Hoist eye','Rib sill','Folded nose rail'):m='teal'
        if name in ('Runner shield','Hip fairing','Lower rail tenon','Lift saddle / outer','Lift saddle / inner'):m='ocean'
        if name in ('Impact corner','Light trap','Transverse pressure vessel'):m='mask'
        if name=='Vane keeper':m='lime'
        if not m:continue
        ob.data.materials[0]=mat[m]
        if len(ob.data.materials)==2:
            ob.data.materials[1]=mat.get(dict(enamel='alloy',ocean='navy_edge',teal='blue_edge',mask='graphite_edge',lime='lime_edge')[m],mat[m])
        ob['paint']=m
    for k in ('ice','aqua','rose','sun','hot','pearl','cyan'):
        value=mat[k].diffuse_color[:]
        mat[k].diffuse_color=tuple(v*1.74 for v in value[:3])+(1,)

