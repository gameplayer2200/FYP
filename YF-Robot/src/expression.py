"""Physical LED matrix. No font, textures, custom driver namespace or external playback script required."""
emotes=['微笑','眨左眼','大笑','爱心眼','星星眼','好奇','吃惊','专注','不高兴','紧张','困倦','得意','晕眩','撒花','没电了','警觉','眨双眼','吐舌头']
def glyph(index):
    # Cells are indexed relative to the centre of a 53 x 31 punched grid.
    lit={}
    def dot(x,z,p='ice',r=0):
        x=round(x);z=round(z)
        for u in range(-r,r+1):
            for v in range(-r,r+1):
                if abs(x+u)<=26 and abs(z+v)<=15:
                    if p:lit[x+u,z+v]=p
                    else:lit.pop((x+u,z+v),None)
    def line(p,pts,r=0):
        for (x,z),(u,v) in zip(pts,pts[1:]):
            n=max(1,round(2*max(abs(x-u),abs(z-v))))
            for j in range(n+1):dot(x+(u-x)*j/n,z+(v-z)*j/n,p,r)
    def arc(p,x,z,w,h,a=0,b=360,r=0):
        line(p,[(x+w*cos(radians(t)),z+h*sin(radians(t))) for t in range(a,b+1,3)],r)
    def chip(p,x,z,w,h):
        for a in range(-w,w+1):
            for b in range(-h,h+1):
                if abs(a)<w or abs(b)<h:dot(x+a,z+b,p)
    def smile(p='ice',w=6,h=3):
        line(p,[(-w,-5),(-w+3,-5-h),(w-3,-5-h),(w,-5)],1)
    def spark(x,z,p='sun',r=2):
        line(p,[(x-r,z),(x+r,z)]);line(p,[(x,z-r),(x,z+r)])
    for s in [-1,1]:
        x=s*11
        if index in (3,14):
            line('aqua',[(x-4,2),(x-1,6),(x+1,6),(x+4,2)],1)
        elif index==4:
            art=['01100110','11111111','11111111','11111111','01111110','00111100','00011000']
            for j,row in enumerate(art):
                for i,c in enumerate(row):
                    if c=='1':dot(x+i-3,7-j,'rose')
            dot(x-2,6,'pearl')
        elif index==5:
            for z in range(-5,6):
                for u in range(-5,6):
                    if abs(u)+abs(z)<=3 or abs(u*z)<2:dot(x+u,4+z,'sun')
            dot(x,4,'pearl')
        elif index==2 and s==1:
            line('ice',[(x+4,7),(x-3,4),(x+4,2)],1)
        elif index in (8,9):
            p='ice' if index==8 else 'hot'
            line(p,[(x+s*4,7),(x-s*4,4)],1);chip(p,x,2,2,1)
        elif index==10:
            line('pearl',[(x+4*s,8),(x-2*s,10)])
            chip('ice',x,3,1,3)
        elif index in (11,17):
            line('aqua',[(x-4,3),(x+4,3)],1)
        elif index==12:
            line('aqua',[(x-4,3),(x+4,4)],1)
            if s>0:line('ice',[(x-4,9),(x+2,10),(x+4,9)])
        elif index==13:
            line('rose',[(x-3,7),(x+3,1)],1)
            line('rose',[(x-3,1),(x+3,7)],1)
        elif index==15:line('sun',[(x-4,1),(x+4,1)],1)
        elif index==16:
            arc('hot',x,4,4,4,r=1);dot(x,4,'pearl')
        elif index in (6,7):
            arc('ice',x-2,4,4,4 if index==7 else (5 if s>0 else 3),r=1)
            chip('pearl',x-3,4,1,1)
        else:
            chip('ice',x,4,2,4);dot(x-1,7,'pearl')
        if index in (1,2,3,4,14,18):
            for j in (0,3):line('rose',[(s*(16+j),-2),(s*(17+j),-4)])
    if index in (1,2,4,5,17):smile()
    if index in (3,14):
        for j,w in enumerate((8,8,7,7,6,5,3)):
            line('aqua' if j<4 else 'rose',[(-w,-4-j),(w,-4-j)])
    if index==5:
        spark(-20,10);spark(20,-3)
    if index==6:
        line('ice',[(-5,-7),(0,-7),(3,-5)],1)
        line('sun',[(16,10),(17,12),(21,12),(22,11),(22,9),(19,7),(19,6)],1)
        chip('sun',19,3,1,1)
    if index==7:arc('ice',0,-7,3,3,r=1)
    if index in (8,16):line('aqua',[(-5,-7),(5,-7)],1)
    if index==9:line('hot',[(-6,-9),(-3,-6),(3,-6),(6,-9)],1)
    if index==10:
        line('ice',[(-7,-8),(-4,-6),(0,-8),(4,-6),(7,-8)],1)
        for j in range(6):
            w=min(2,round(j*.54));line('aqua',[(20-w,6-j),(20+w,6-j)])
    if index==11:
        arc('aqua',0,-6,2,1,r=1)
        for x,z,w in [(15,8,3),(21,12,4)]:line('pearl',[(x-w//2,z+1),(x+w//2,z+1),(x-w//2,z-1),(x+w//2,z-1)])
    if index==12:line('aqua',[(-5,-6),(1,-7),(6,-4)],1)
    if index==13:line('rose',[(-7,-7),(-3,-5),(2,-8),(6,-6)],1)
    if index==14:
        for x,z in [(-20,8),(0,9),(21,6),(-20,-10),(18,-9)]:spark(x,z)
    if index==15:
        line('sun',[(-7,-4),(6,-4),(6,-10),(-7,-10),(-7,-4)])
        line('sun',[(7,-6),(7,-8)])
        chip('hot',-4,-7,1,1)
    if index==16:
        line('hot',[(-1,11),(1,11),(0,5)],1);chip('hot',0,1,1,1)
    if index==18:
        line('ice',[(-7,-5),(-4,-7),(6,-7),(8,-4)],1)
        chip('rose',2,-9,3,2)
    return lit

def display():
    global dest,module,icons,gridcover
    module='emote';dest=coll('19  •  Expression panel')
    b='chest'
    # Wide display is set back inside a deep impact gasket. No applied lettering.
    face(b,'Instrument raft','navy',[(78,0,1577,353,255,31),(110,0,1577,368,253,33),(138,0,1577,344,232,30)],2.5)
    lid(b,'Isolator','rubber',(0,1577,343,229,31),145,133,1.65)
    rim(b,'Raised coaming','blue',[(124,0,1578,359,241,34),(158,0,1578,353,232,35),(176,0,1578,328,213,29),(176,0,1578,304,189,25),(157,0,1578,294,185,22)],1.55)
    rim(b,'Bead blasted trim','steel',[(166,0,1578,308,194,25),(177,0,1578,301,187,23),(177,0,1578,294,180,20),(163,0,1578,291,176,20)],.8)
    rim(b,'Glazing bead','black',[(157,0,1578,298,188,22),(174,0,1578,295,183,20),(174,0,1578,284,170,20),(157,0,1578,281,167,19)],.57)
    mat['off']=surface('Unlit phosphor',(.011,.026,.033),.17,.362,.15)
    mat['shade']=surface('OLED black',(.0018,.004,.007),.028,.32,.084)
    gridcover=lid(b,'Active glass','shade',(0,1578,291,177,19),169,141,1.4)
    for s in [-1,1]:
        for z in [1517,1639]:
            plugs(b,[(s*157,176,z)],3.75)
        def lock_shape(z):
            return [(s*x,z+u) for x,u in [(174,-34),(190,-29),(197,-17),(197,21),(188,35),(173,37),(169,26),(169,-27)]]
        front(b,'Latch pocket','graphite',lock_shape(1585),150,91,1.9)
        lid(b,'Lid release','lime' if s==1 else 'steel',(s*184,1586,18,47,4),156,146,1.57)
        for j in range(3):lid(b,'Grip','black',(s*184,1579+7*j,13,2.1,.49),156.52,155,.23)
        wire(b,'Suspension grip','graphite',[(s*144,99,1688),(s*166,137,1698),(s*144,180,1698),(s*96,187,1701),(s*72,163,1688),(s*72,141,1682)],6.4)
    wire(b,'Power','red',[(-169,121,1548),(-185,140,1490),(-123,156,1441),(-54,119,1449),(-52,76,1460)],6.6)
    wire(b,'Carrier rail','steel',[(167,101,1541),(188,158,1502),(132,175,1445),(57,163,1444),(43,117,1463)],7.5)
    lid(b,'Light trap',( 'graphite'),(0,1679,229,9,3),185,172,.83)
    for key,rgb in [('ice',(.127,.94,1)),('rose',(1,.112,.316)),('sun',(1,.58,.034)),('pearl',(.75,.98,1)),('hot',(1,.042,.009)),('aqua',(.041,1,.59))]:
        mat[key]=surface(key,rgb,.02,.34,.02,2.35)
    def pixels(name,cells,depth,lit):
        pts=[];faces=[];ids=[];slots=list(dict.fromkeys(cells.values()))
        for (x,z),color in cells.items():
            i=len(pts);xx=x*5.12;zz=1578+z*5.12
            a=2.24 if lit else 1.84
            pts.extend(mm(xx+u,-depth,zz+v) for u,v in [(-a+.36,-a),(a-.36,-a),(a,-a+.36),(a,a-.36),(a-.36,a),(-a+.36,a),(-a,a-.36),(-a,-a+.36)])
            faces.append(tuple(range(i,i+8)));ids.append(slots.index(color))
        d=bpy.data.meshes.new('YF / '+name);d.from_pydata(pts,[],faces);d.update()
        o=obj(b,name,slots[0],d)
        for key in slots[1:]:d.materials.append(mat[key])
        for poly,idx in zip(d.polygons,ids):poly.material_index=idx
        return o
    pixels('Dark matrix',{(x,z):'off' for x in range(-26,27) for z in range(-15,16) if abs(x)+abs(z)<40},169.17,False)
    icons=[]
    for i,n in enumerate(emotes,1):
        o=pixels('LED %02d  %s'%(i,n),glyph(i),169.68,True)
        o['index']=i;icons.append(o)
def expressions():
    # Native, sandbox-safe simple driver expressions. Nonselected glyphs retract behind the opaque panel.
    rig['表情编号']=0
    rig['自动表情']=1
    rig.id_properties_ui('表情编号').update(min=0,max=len(emotes),description='0 自动   '+'   '.join('%d %s'%(i+1,n) for i,n in enumerate(emotes)))
    rig.id_properties_ui('自动表情').update(min=1,max=len(emotes),description='由各动作的表情节奏关键帧驱动')
    for i,o in enumerate(icons,1):
        drv=o.driver_add('location',1).driver
        drv.type='SCRIPTED'
        for n,k in [('choice','表情编号'),('seq','自动表情')]:
            var=drv.variables.new();var.name=n;var.type='SINGLE_PROP'
            var.targets[0].id=rig;var.targets[0].data_path='["'+k+'"]'
        drv.expression='0.0 if (choice if choice else seq)==%d else 0.009'%i
    beats=[[(1,1),(14,17),(16,1),(33,1)],[(1,8),(23,8)],[(1,6),(13,10),(29,8),(45,16),(62,17),(65,3),(83,1),(91,6)],
      [(1,1),(25,17),(28,1),(45,2),(59,1),(78,6),(95,7),(103,8),(135,10),(151,8),(173,12),(185,6),(198,8),(222,10),(237,15),(244,17),(247,3),(264,1),(275,1)]]
    for a,keyset in zip(actions,beats):
        rig.animation_data.action=a
        for t,i in keyset:
            rig['自动表情']=i;rig.keyframe_insert(data_path='["自动表情"]',frame=t,group='Chest / Expression')
        for layer in a.layers:
            for st in layer.strips:
                for bag in st.channelbags:
                    for fc in bag.fcurves:
                        if fc.data_path=='["自动表情"]':
                            for key in fc.keyframe_points:key.interpolation='CONSTANT'
    sc.frame_set(1)
def check_expressions():
    report={}
    for i in range(1,19):
        rig['表情编号']=i;rig.update_tag();bpy.context.view_layer.update()
        lit=[int(o['index']) for o in icons if abs(o.location.y)<.0001]
        assert lit==[i],(i,lit)
        report[emotes[i-1]]=len(icons[i-1].data.polygons)
    assert len({str(sorted(glyph(i).items())) for i in range(1,19)})==18
    rig['表情编号']=0;rig.update_tag()
    for t,i in [(1,1),(25,17),(55,2),(98,7),(108,8),(180,12),(241,15),(252,3),(274,1)]:
        sc.frame_set(t)
        lit=[int(o['index']) for o in icons if abs(o.location.y)<.0001]
        assert lit==[i],(t,i,lit)
    assert not [o for o in sc.objects if o.type=='FONT' and 'YF' in o.data.body.upper()]
    sc.frame_set(1)
    print('LED',report)
    (D/'work/expression-check.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')

