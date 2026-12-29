"""Survey unit / short wheelbase, shoulder carrier and segmented leg shrouds.
All measurements in the pre-fit assembly coordinate system. No render calls."""
SHORT=.040
OUT=.028
def clamp01(v):return max(0.,min(1.,v))
def ramp(z,a,b,c,d):
    return min(clamp01((z-a)/(b-a)),clamp01((d-z)/(d-c)))
def fitpoint(v,b,part):
    x,y,z=v
    s=1 if x>=0 else -1
    k=b.split('.')[0]
    if k in ('upper','fore','hand'):
        if part=='upper':
            fly=ramp(z,1.367,1.406,1.524,1.572)
            cx=.287+.050*(1.637-z)/.338;cy=.025*(1.637-z)/.338
            x+=(x-s*cx)*.28*fly;y+=(y-cy)*.23*fly
        elif part=='fore':
            fly=ramp(z,1.036,1.081,1.210,1.245)
            cx=.337+.018*(1.299-z)/.31;cy=.025-.082*(1.299-z)/.31
            x+=(x-s*cx)*.22*fly;y+=(y-cy)*.21*fly
        elif part=='shoulder':
            u=clamp01((abs(x)-.300)/.088)
            x+=s*.009*u
            y*=1+.08*u
            z+=(z-1.637)*.126*u
        x+=s*OUT;z-=SHORT
    elif k in ('head','neck','chest'):
        if part=='chest':
            x+=s*OUT*clamp01((abs(x)-.090)/.130)
        elif part=='back':
            x*=1.066
        z-=SHORT
    elif k=='waist':
        stretch=ramp(z,1.168,1.207,1.35,1.384)
        x*=1+.245*stretch;y*=1+.16*stretch
        z-=SHORT*clamp01((z-1.217)/.111)
    elif part=='thigh':
        a=ramp(z,.641,.709,.914,.98)
        cx=.139+.014*(1.048-z)/.471;cy=-.043*(1.048-z)/.471
        x+=(x-s*cx)*.255*a;y+=(y-cy)*.22*a
    elif part=='shin':
        a=ramp(z,.194,.251,.449,.522)
        cx=.153+.005*(.577-z)/.44;cy=-.043+.043*(.577-z)/.44
        x+=(x-s*cx)*.34*a;y+=(y-cy)*.26*a
    return Vector((x,y,z))
def resize():
    for ob in list(sc.objects):
        b=ob.get('link');p=ob.get('part')
        if not b:continue
        def change(v):return fitpoint(v,b,p)
        if ob.type=='MESH':
            for vert in ob.data.vertices:vert.co=change(vert.co)
            ob.data.update()
        elif ob.type=='CURVE':
            for spline in ob.data.splines:
                for pt in spline.bezier_points:pt.co=change(pt.co)
        elif ob.type=='FONT':
            ob.location=change(ob.location)
            if p in ('thigh','shin'):ob.scale*=1.1
def addedStructure():
    global module,dest
    module='carrier';dest=coll('18  •  Load carrier')
    # An open stepped return along the ribcage takes the lower corner of the panel.
    for s in (-1,1):
        def section(pts,z):return [mm(s*x,y,z) for x,y in pts]
        def rib(z,w,d,u):
            return section([(w-48,-d),(w-23,-d-3),(w,-d+18),(w-6,u-5),(w-20,u+8),(w-44,u),(w-52,0)],z)
        loft('chest','Rib shoe','navy',[rib(*t) for t in [(1424,119,62,35),(1459,173,103,62),(1514,216,113,70),(1530,219,110,70)]],.003)
        def tab(z,w,y):
            return section([(w-22,y),(w-5,y),(w,y+6),(w-8,37),(w-24,53),(w-28,42)],z)
        loft('chest','Rib return','blue',[tab(1444,155,-76),tab(1484,207,-88),tab(1519,226,-79)],.002)
        # Paired slant shock rails brace the lumbar unit without closing the centre.
        w='waist'
        for x,z in [(68,1210),(84,1338)]:
            rod(w,'Cross mount','steel',mm(s*(x-34),18,z),mm(s*(x+20),18,z),.014,.0016,seg=16)
            bolt(w,'Counterbore',mm(s*(x+20),18,z),(s,0,0),.008)
        rod(w,'Aux damper','chrome',mm(s*76,18,1211),mm(s*93,18,1338),.012,.0007)
        rod(w,'Pressure boot','graphite',mm(s*76,18,1215),mm(s*84,18,1270),.021,.0018,r2=.019,seg=20)
        rod(w,'Packing collar','alloy',mm(s*83,18,1260),mm(s*84,18,1271),.020,.0008)
        plates=[(1220,96,-5,39),(1239,101,-13,49),(1298,108,-6,53),(1327,104,4,42)]
        rings=[section([(x-17,a),(x-4,a-2),(x,a+6),(x-4,c),(x-16,c+4),(x-23,c-3),(x-13,c-12)],z) for z,x,a,c in plates]
        loft(w,'Spine outrigger','navy',rings,.0014)
        # Hip side cheeks catch impacts but end high over the moving thigh forks.
        b='hips'
        for i in [-1,1]:
            arc=[]
            for j in range(13):
                a=radians(10+6*j)
                arc.append([mm(s*x,i*r*cos(a),1048+r*sin(a)) for x,r in [(177,64),(183,78),(206,79),(218,68),(214,55),(198,61)]])
            loft(b,'Hip cheek','blue' if i<0 else 'navy',arc,.0018)
        rod(b,'Outboard coupling','graphite',mm(s*194,0,1048),mm(s*213,0,1048),.049,.0017,seg=16)
        tube(b,'Outboard boss','steel',mm(s*210,0,1048),mm(s*215,0,1048),.041,.033,.0008,seg=20)
        bolt(b,'Winch centre',mm(s*213,0,1048),(s,0,0),.017)
    # Compound cheek plates. Each part follows one link and tapers clear of both hinges.
    for s in [-1,1]:
        def shell(b,name,profile,m,anchors):
            b=side(b,s)
            def line(row):
                z,x,y,w,h,depth=row
                return [mm(s*(x+u*w),y+v*depth,z) for u,v in [(0,-.68),(.36,-1),(.78,-.91),(1,-.49),(.94,.48),(.66,.89),(.07,1),(-.06,.81),(.45,.65),(.64,.35),(.66,-.42),(.47,-.73),(.31,-.74),(.01,-.45)]]
            loft(b,name,m,[line(r) for r in profile],.00165)
            for idx in anchors:
                z,x,y,w,h,d=profile[idx]
                rod(b,name+' / shoulder','graphite',mm(s*(x-15),y,z),mm(s*(x+w*.95),y,z),h*.001,.0007,seg=12)
                bolt(b,name+' / pin',mm(s*(x+w*.98),y,z),(s,0,0),.0043)
        shell('upper','Outboard armour',[(1365,347,23,25,8,25),(1385,345,21,37,9,40),(1413,342,18,44,10,54),(1442,339,14,47,11,57),(1516,325,7,47,11,55),(1533,322,6,44,9,50),(1551,319,6,36,9,40),(1563,317,5,28,8,30)],'navy',[2,4])
        shell('thigh','Hip fairing',[(726,184,-29,25,12,40),(755,189,-25,41,12,60),(812,188,-19,50,13,68),(882,185,-11,53,12,71),(925,184,-6,41,12,55),(944,181,-6,29,10,36)],'navy',[1,4])
        shell('shin','Runner shield',[(240,179,-8,20,8,25),(273,181,-13,36,10,42),(341,183,-21,47,11,59),(399,181,-25,44,10,55),(426,179,-28,36,9,45),(449,171,-30,25,7,29)],'graphite',[1,4])
def widths():
    import numpy as np
    out={}
    for part in ['shoulder','waist','upper','fore','thigh','shin','hips','chest']:
        v=[tuple(vert.co) for o in sc.objects if o.get('part')==part and o.type=='MESH' for vert in o.data.vertices]
        v=np.array(v)
        if part in ['upper','fore','thigh','shin']:v=v[v[:,0]>0]
        out[part]=[round(float(x)*1000,1) for x in np.ptp(v,axis=0)]
    return out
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
    for section in ['waist','thigh','knee','shin','fore','chest']:
        use('detail_'+section)
        globals()['refine_'+section]()
    use('colour');livery()
    after=widths()
    print('profiles',before,after)
    (D/'work/profile-comparison.json').write_text(json.dumps(dict(before=before,after=after)),encoding='utf8')
    rigging();stage()
    sc.render.use_persistent_data=False
    sc.frame_set(1)
    bpy.context.view_layer.update()

