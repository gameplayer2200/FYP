def rigging():
    global rig,rest,skel
    skel={}
    def bone(k,a,b,pa=None):
        a=Vector(a);b=Vector(b)
        if k=='waist':
            b.z-=SHORT
        elif k in ('chest','neck','head'):
            a.z-=SHORT;b.z-=SHORT
        elif k.split('.')[0] in ('upper','fore','hand'):
            dx=OUT if k.endswith('.L') else -OUT
            a.x+=dx;b.x+=dx;a.z-=SHORT;b.z-=SHORT
        skel[k]=(a,b,pa)
    bone('root',(0,0,0),(0,0,.125))
    bone('hips',(0,0,1.048),(0,0,1.130),'root')
    bone('waist',(0,0,1.13),(0,0,1.417),'hips')
    bone('chest',(0,0,1.417),(0,0,1.704),'waist')
    bone('neck',(0,0,1.704),(0,-.024,1.817),'chest')
    bone('head',(0,-.024,1.817),(0,-.045,2.02),'neck')
    for s in (-1,1):
        def chain(parent,keys,pts):
            for k,a,b in zip(keys,pts,pts[1:]):
                name=side(k,s);bone(name,a,b,parent);parent=name
        chain('hips',['thigh','shin','foot'],[(s*.139,0,1.048),(s*.153,-.043,.577),(s*.158,0,.137),(s*.158,-.187,.053)])
        chain('chest',['upper','fore','hand'],[(s*.287,0,1.637),(s*.337,.025,1.299),(s*.355,-.057,.989),(s*.355,-.057,.77)])
    d=bpy.data.armatures.new('YF / Joints')
    rig=bpy.data.objects.new('YF • Motion',d);coll('00  •  RIG').objects.link(rig)
    bpy.context.view_layer.objects.active=rig;rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for k,(a,b,p) in skel.items():
        bone=d.edit_bones.new(k);bone.head=a;bone.tail=b
        if p:bone.parent=d.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    d.display_type='STICK'
    rest={k:d.bones[k].matrix_local.copy() for k in skel}
    for o in list(sc.objects):
        if not o.get('link'):continue
        k=o['link'];o.parent=rig;o.parent_type='BONE';o.parent_bone=k
        o.matrix_parent_inverse=(rest[k]@Matrix.Translation((0,d.bones[k].length,0))).inverted()
    rig.select_set(False)
    rig.show_in_front=False
    rig['notes']='Eighteen rigid links | metres | forward -Y | root motion'
def point(o,p):
    o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def stage():
    global dest,module,cam
    module='studio';dest=coll('80  •  Cyclorama')
    sc.world.use_nodes=True
    bg=sc.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.33,.39,.49,1);bg.inputs[1].default_value=.43
    # Cove around the perimeter, flat ground through the entire performance.
    global deck
    stations=[(-45,0),(2.1,0)]+[(2.1+1.9*sin(i*pi/64),1.9*(1-cos(i*pi/64))) for i in range(1,33)]+[(4,40)]
    deck=mesh(None,'Infinite cove','floor',[(x,y,z) for y,z in stations for x in (-40,40)],[(i,i+1,i+3,i+2) for i in range(0,len(stations)*2-2,2)])
    def area(name,p,target,power,sz,height,rgb):
        d=bpy.data.lights.new('YF / '+name,'AREA');d.shape='RECTANGLE';d.size=sz;d.size_y=height
        d.energy=power;d.color=rgb
        o=bpy.data.objects.new('YF / '+name,d);dest.objects.link(o);o.location=p;point(o,target);return o
    area('Key',(-2.4,-3.3,3.95),(0,0,1.14),365,2.6,3.5,(1,.94,.86))
    area('Cool edge',(1.55,1.72,2.6),(0,0,1.4),325,1.2,2.9,(.67,.83,1))
    area('Strip',(2.9,-2.3,2.15),(0,0,1.38),155,.95,3.6,(.85,.93,1))
    area('Top',(-.22,.18,4.6),(0,0,.2),176,2.4,1.6,(.88,.95,1))
    area('Bounce',(-1.68,1.45,1.58),(0,0,.91),130,.55,2.3,(1,.93,.82))
    d=bpy.data.cameras.new('YF / Studio');cam=bpy.data.objects.new('YF / Studio',d);dest.objects.link(cam);sc.camera=cam
    d.clip_start=.015;d.clip_end=160
    sc.render.engine='CYCLES';sc.cycles.device='GPU';sc.cycles.use_denoising=True
    sc.cycles.max_bounces=5;sc.cycles.diffuse_bounces=2;sc.cycles.glossy_bounces=3
    sc.cycles.sample_clamp_indirect=6
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.resolution_percentage=100;sc.render.fps=30;sc.render.film_transparent=False
    sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGB';sc.render.image_settings.compression=18
    sc.render.use_file_extension=True
    sc.render.use_persistent_data=False
    sc.frame_start=1;sc.frame_end=360;sc.frame_set(1)
    view()
def view(az=28,el=7,scale=2.43,aim=(0,0,1.025),w=800,h=1000,lens=72):
    a=radians(az);e=radians(el)
    cam.data.type='PERSP';cam.data.lens=lens
    cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24
    cam.location=Vector(aim)+Vector((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))*(scale*lens/24)
    point(cam,aim);deck.rotation_euler.z=a
    sc.render.resolution_x=w;sc.render.resolution_y=h
def shot(name,samples=12):
    t=time.time()
    sc.cycles.samples=samples
    sc.render.filepath=str(D/name)+'.png'
    bpy.ops.render.render(write_still=True,scene=sc.name)
    print(name,round(time.time()-t,2))
def save(filename='YF robot.blend'):
    assert sc.get('YF_id')=='01a2c21e'
    bpy.data.libraries.write(str(D/filename),{sc},fake_user=False,compress=True)
    print(filename, (D/filename).stat().st_size)

