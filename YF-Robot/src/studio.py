def grade(style=0):
    global dest,module,origins
    module='studio'
    origins={}
    lights=[o for o in sc.objects if o.type=='LIGHT']
    if not style:
        powers=(365,325,155,176,130);colors=[(1,.94,.86),(.67,.83,1),(.85,.93,1),(.88,.95,1),(1,.93,.82)]
        rgb=(.109,.127,.143,1);ambient=.43
    else:
        powers=(292,411,71,84,102);colors=[(1,.912,.805),(.45,.767,1),(.70,.827,1),(.84,.9,1),(1,.62,.36)]
        rgb=(.03,.041,.053,1);ambient=.214
    deck.data.materials[0]=mat['floor']
    nt=mat['floor'].node_tree
    c=nt.nodes.get('Principled BSDF').inputs['Base Color']
    for l in list(c.links):nt.links.remove(l)
    c.default_value=rgb
    nt.nodes.get("Principled BSDF").inputs['Metallic'].default_value=.27
    for o,w,rgb in zip(lights,powers,colors):
        o.data.energy=w;o.data.color=rgb
        origins[o.name]=o.location.copy()
    sc.world.node_tree.nodes.get('Background').inputs[1].default_value=ambient
    sc.view_settings.exposure=0 if not style else .05
    for o in list(sc.objects):
        if o.get('part')=='runway':bpy.data.objects.remove(o,do_unlink=True)
    if style==2:
        deck.data.materials[0]=mat['floor']
        for o in lights:
            if 'Key' in o.name:o.data.energy=405
            if 'Strip' in o.name:o.data.energy=130
            if 'Bounce' in o.name:o.data.energy=60
def track(mode='walk',reps=6):
    global dest,module
    for o in list(sc.objects):
        if o.get('part')=='runway':bpy.data.objects.remove(o,do_unlink=True)
    module='runway'
    dest=next((c for c in sc.collection.children if 'Metrology' in c.name),None) or coll('90  •  Metrology')
    if 'lane' not in mat:
        mat['lane']=surface('lane',(.151,.187,.205),.24,.596)
        mat['tag']=surface('tag',(.414,.275,.06),.31,.486)
        mat['seam']=surface('seam',(.009,.016,.02),.51,.398)
    delta=split(mode)[1]/2
    # Ground gauges are fixed in world coordinates. One marker per half stride.
    for s in [-1,1]:
        for x,w,m in [(.53,.003,'lane'),(.563,.0015,'lane')]:
            box(None,'Runway • line',m,(s*x,-5,-.00022),(w,24,.00060))
        for i in range(-5,reps*2+6):
            y=i*delta
            if y>5:continue
            box(None,'Control point','tag',(s*.503,-y,.000044),(.056,.016,.000105))
            for j in [1,2,3]:
                box(None,'Scale','lane',(s*.519,-y-j*delta/4,.000044),(.022,.0055,.00011))
            box(None,'Lane kerf','seam',(s*1.126,-y,.00002),(1.04,.003,.00007))
            box(None,'Witness','lane',(s*.352,-y,.000035),(.048,.004,.0001))
            for u in [-1,1]:
                box(None,'Cross datum','lane',(s*.352,-y+.012*u,.000036),(.004,.019,.00011))
    module='studio'
def look(az=30,el=7,scale=2.35,aim=(0,-.067,.984),w=900,h=1200,lens=65,dy=0):
    view(az,el,scale,Vector(aim)+Vector((0,dy,0)),w,h,lens)
    deck.location.y=dy
    for n,p in origins.items():bpy.data.objects[n].location=p+Vector((0,dy,0))

