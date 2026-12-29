"""YF field chassis • forearm pair, wrist races and atmospheric sampler.
Dimensions below are mm in each arm's radial, aft and elbow-to-wrist axes.
"""
def build():
    from math import sqrt
    yz = sqrt(82**2 + 310**2)
    length = sqrt(yz**2 + 18**2)
    for s in (-1, 1):
        b = side('fore', s)
        # A right-handed frame on L, mirrored on R. Rotates with the fore bone.
        U = (s*yz/length, 18*82/(length*yz), 18*310/(length*yz))
        V = (0., 310/yz, -82/yz)
        T = (s*18/length, -82/length, -310/length)
        origin = (s*337, 25, 1299)

        def pt(u,v,t):
            return tuple(.001*(origin[k]+u*U[k]+v*V[k]+t*T[k]) for k in range(3))

        def beam(n, m, rows, bevel=1.5):
            # A changing octagonal mill profile. Chamfer sizes vary at the forks.
            sections = []
            for t,a,d,f,r,c in rows:
                sections.append([pt(x,y,t) for x,y in (
                    (a+c,f),(d-c,f),(d,f+c),(d,r-c),
                    (d-c,r),(a+c,r),(a,r-c),(a,f+c))])
            loft(b,n,m,sections,.001*bevel)

        def cheek(n,m,profile,u0,u1,bevel=1.2):
            loft(b,n,m,[[pt(u,y,t) for y,t in profile] for u in (u0,u1)],bevel*.001)

        def drum(n,m,p,q,r,bevel=.55,r2=None,seg=32):
            rod(b,n,m,pt(*p),pt(*q),r*.001,bevel*.001,
                None if r2 is None else r2*.001,seg=seg)

        def bore(n,m,p,q,r,h,bevel=.5):
            tube(b,n,m,pt(*p),pt(*q),r*.001,h*.001,bevel*.001,seg=36)

        def run(n,m,points,r):
            hose(b,n,m,[pt(*p) for p in points],r*.001)

        def screw(n,u,v,t,r=3.2):
            bolt(b,n,pt(u,v,t),U,r*.001)

        # Short, narrow elbow tongue. The first forward step is 68 mm from the axis.
        beam('Elbow tenon','steel',[
            (47,-24,24,-14,19,5),(68,-24,24,-14,19,5),
            (81,-34,34,-29,29,9),(90,-34,34,-29,29,9)],1.6)
        beam('Boot seal','rubber',[
            (55,-25.5,25.5,-15.5,20,6),(63,-25.5,25.5,-15.5,20,6)],.9)
        beam('Shear block','graphite',[
            (74,-31,31,-22,26,8),(86,-41,41,-36,36,11),
            (98,-41,41,-36,36,11),(106,-33,33,-28,28,8)],2)

        # Wrist collar terminates 21.1 mm above the centre of the r28.5 ball.
        beam('Palm tie','graphite',[
            (225,-22,24,-22,22,6),(239,-32,33,-30,31,10),
            (253,-32,33,-30,31,10),(270,-26,27,-25,25,8),
            (282,-26,27,-25,25,8)],1.9)
        drum('Rotary seat','steel',(0,0,274),(0,0,284),28,.8,30)
        bore('Dirt trap','rubber',(0,0,283),(0,0,291),29,18,.75)
        bore('Retainer','alloy',(0,0,289.5),(0,0,295),32,19,.7)
        bore('Socket liner','graphite',(0,0,295),(0,0,300),33,19,.75)

        # Two separate inboard chords, not solid cladding.
        for k,lab in ((-1,'Leading'),(1,'Trailing')):
            beam(lab+' chord','steel',[
                (82,-39,-19,k*22-8,k*22+8,3),
                (105,-43,-26,k*30-8,k*30+8,4),
                (162,-41,-27,k*31-7,k*31+7,3),
                (224,-34,-20,k*27-7,k*27+7,3),
                (258,-30,-14,k*20-8,k*20+8,4)],1.45)
        cheek('Medial shear web','navy',[
            (-31,93),(25,93),(34,107),(34,119),(15,119),
            (-18,169),(-19,192),(-31,192),(-34,174),(-34,106)],-43,-35,1.65)

        # Visible linear control, gland, hard chrome and return hose.
        drum('Servo barrel','graphite',(-5,0,99),(-5,0,162),19,1.25,16,12)
        drum('Gland','steel',(-5,0,150),(-5,0,166),18,.9,None,12)
        drum('Rod wiper','rubber',(-5,0,165),(-5,0,170),14,.65)
        drum('Servo shaft','chrome',(-5,0,167),(-5,0,232),10,.3)
        drum('Rod end','steel',(-5,0,218),(-5,0,236),13,.9,17,12)
        run('Pressure line','rubber',[
            (-9,31,95),(-9,40,108),(-12,43,133),(-13,39,174),
            (-12,39,208),(-8,38,231),(-8,27,244)],5.3)
        run('Feedback lead','red',[
            (4,32,95),(4,43,111),(2,46,141),(-1,43,178),
            (2,42,208),(5,39,229),(5,28,245)],2.8)
        beam('Cable cleat','steel',[
            (166,-33,9,33,48,4),(176,-32,9,33,48,4)],1.2)

        def shield(name,m,stations):
            # Folded leading plates with bevel returns for actual edge thickness.
            rs=[]
            for t,a,d,y,c in stations:
                rs.append([pt(x,v,t) for x,v in (
                    (a,y+c),(a+c,y),(d-c,y),(d,y+c),(d,y+c+9),
                    (d-c-2,y+10),(a+c+2,y+10),(a,y+c+9))])
            loft(b,name,m,rs,.00165)

        if s < 0:
            # Load arm: through openings to either side of the cross brace.
            for k,lab in ((-1,'Forward'),(1,'Aft')):
                beam(lab+' outrigger','graphite',[
                    (80,18,36,k*20-9,k*20+9,4),
                    (102,27,47,k*30-10,k*30+10,4),
                    (138,28,47,k*32-8,k*32+8,4),
                    (184,25,42,k*30-7,k*30+7,3),
                    (218,21,39,k*27-8,k*27+8,3),
                    (254,15,33,k*20-9,k*20+9,4)],1.8)
            cheek('Upper pin cradle','steel',[
                (-32,87),(-20,81),(19,81),(35,94),(35,109),
                (25,118),(16,118),(9,105),(-18,105),(-28,117),(-36,111)],34,49,1.6)
            cheek('Diagonal stiffener','steel',[
                (-35,148),(-22,148),(21,169),(32,169),
                (32,185),(18,185),(-24,164),(-35,164)],29,46,1.5)
            cheek('Lower pin cradle','navy',[
                (-29,227),(-17,220),(-5,231),(18,231),
                (25,218),(32,220),(32,244),(18,255),(-19,255),(-29,243)],25,39,1.5)

            # Three overlapping silhouettes. The open breaks expose dark tie beams.
            shield('Leading deflector','blue',[
                (83,-26,31,-36,8),(97,-41,49,-49,14),
                (127,-41,49,-50,14),(143,-36,45,-46,12),
                (150,-22,37,-43,10)])
            shield('Intermediate skid','navy',[
                (158,-34,43,-43,10),(167,-40,44,-47,12),
                (189,-36,41,-45,12),(205,-20,39,-41,10)])
            shield('Distal skid','blue',[
                (213,-32,37,-40,9),(222,-34,39,-42,10),
                (243,-32,35,-40,10),(260,-19,22,-32,8)])
            cheek('Rear sacrificial shoe','blue',[
                (22,97),(36,90),(43,94),(47,108),(46,133),
                (36,154),(25,152),(21,144)],37,53,2)
            cheek('Shoe insert','navy',[
                (32,101),(40,101),(40,126),(35,140),(30,140),(30,107)],52,54.2,.7)
            cheek('Load pickup','blue',[
                (-38,102),(-22,102),(-18,115),(-19,137),
                (-24,153),(-36,153),(-42,148),(-42,108)],41,54,1.6)
            cheek('Load pickup foot','blue',[
                (22,186),(32,186),(38,194),(38,216),
                (27,234),(19,234),(16,220),(16,199)],29,43,1.65)
            # Recessed pivot keeps the outside silhouette slender.
            bore('Knuckle bushing','graphite',(44,0,94),(53,0,94),13.5,8,.7)
            drum('Knuckle stud','steel',(47,0,94),(51,0,94),7.8,.65,None,8)
            screw('Knuckle socket',51,0,94,4.3)
            screw('Shear front',46,-25,157,3.6)
            screw('Shear rear',46,24,177,3.6)
            screw('Toe pin',39,-11,244,4)
            screw('Wear bolt',54,-29,117,3.6)
            screw('Rear stop',43,27,205,3.6)
            run('Tendon harness','rubber',[
                (24,6,103),(27,7,118),(24,14,146),(21,11,173),
                (24,8,195),(23,3,215),(23,3,233)],4.4)
            mark(b,'Payload datum','LIFT',pt(54.25,-30,135),U,.0062,up=tuple(-q for q in T))
        else:
            # Sampler arm: a removable bed on a short open support and two straps.
            for k,lab in ((-1,'Front'),(1,'Rear')):
                beam(lab+' bridge','graphite',[
                    (82,18,36,k*20-9,k*20+9,4),
                    (100,20,36,k*27-9,k*27+9,4),
                    (158,20,34,k*28-7,k*28+7,3),
                    (221,18,32,k*25-8,k*25+8,3),
                    (252,13,30,k*21-8,k*21+8,3)],1.4)
            shield('Pump foot shield','navy',[
                (88,-30,25,-38,8),(101,-41,31,-46,12),
                (148,-38,31,-46,12),(166,-28,26,-42,10)])
            shield('Pump rail guard','blue',[
                (174,-35,29,-43,10),(186,-37,34,-45,11),
                (221,-34,32,-43,10),(249,-28,27,-39,10),
                (259,-16,22,-33,8)])
            cheek('Cassette backbone','steel',[
                (-25,87),(21,87),(34,101),(34,130),(23,145),
                (22,213),(32,222),(30,241),(20,251),(-24,251),
                (-32,238),(-32,217),(-23,207),(-23,162),(-35,145),(-35,99)],27,42,1.65)
            cheek('Pump isolator','rubber',[
                (-33,94),(21,94),(35,107),(35,141),(19,154),(-31,154)],41,46,1.15)
            beam('Pump housing','blue',[
                (88,39,63,-18,20,6),(99,36,76,-31,37,10),
                (134,36,76,-31,37,10),(149,37,72,-27,31,8),
                (155,39,66,-21,28,6)],2.1)
            # Perforated inlet faces forward. Wire guard bridges a real 22 mm bore.
            bore('Intake flange','graphite',(53,-24,123),(53,-39,123),19,11,1.1)
            bore('Intake lip','alloy',(53,-38,123),(53,-47,123),16,11,.9)
            drum('Suction well','black',(53,-30,123),(53,-33,123),11.6,.45)
            for i in (-1,0,1):
                span=11.7 if i==0 else 10
                drum('Intake screen','steel',(53-span,-43,123+6*i),
                     (53+span,-43,123+6*i),1.2,.2,None,10)
            # Raised cast perimeter, with a recessed dark face and a lit status pip.
            cheek('Panel recess','graphite',[
                (-19,103),(17,103),(25,111),(25,132),
                (20,138),(-12,138),(-19,131)],75,78,1)
            cheek('Gauge lens','glass',[
                (-14,109),(16,109),(20,113),(20,127),
                (16,131),(-10,131),(-14,127)],77.7,78.65,.35)
            mark(b,'Sampling legend','AIR',pt(78.83,0,120),U,.009,
                 up=tuple(-q for q in T))
            drum('Flow lamp','cyan',(78,14,120),(79,14,120),2.15,.2,None,16)
            screw('Upper cover',76,-17,101.5,2.5)
            screw('Lower cover',76,21.8,103,2.5)

            # A replaceable ceramic filter with separate gasket, screen and collar.
            drum('Cartridge socket','graphite',(56,11,149),(56,11,164),19,1,None,12)
            drum('Upper gasket','rubber',(56,11,163),(56,11,169),16,.5)
            drum('Filter substrate','ceramic',(56,11,168),(56,11,214),14.5,.7,None,16)
            for v in (-1,1):
                drum('Filter tie','steel',(65,11+v*12,165),(65,11+v*12,217),1.6,.3,None,12)
            drum('Filter mesh collar','steel',(56,11,195),(56,11,201),16,.6,None,16)
            drum('Cup gasket','rubber',(56,11,211),(56,11,219),17,.55)
            drum('Drain bowl','navy',(56,11,216),(56,11,233),19,1.2,16,12)
            beam('Drain bed','graphite',[
                (217,32,54,-24,27,5),(229,32,67,-24,29,7),
                (238,31,67,-21,26,7),(249,29,49,-18,21,5)],1.5)
            # A worn yellow thumb hook locks the bowl. The line returns to the manifold.
            cheek('Lock pivot shoe','navy',[
                (-25,204),(-13,204),(-6,211),(-6,232),(-25,232)],36,60,1.6)
            cheek('Bowl release','lime',[
                (-24,188),(-14,184),(-10,190),(-10,216),(-15,223),
                (-24,223),(-27,218),(-27,210),(-21,206),(-21,195),(-25,194)],55,69,1.15)
            screw('Release pin',69,-18,215,3.8)
            screw('Cassette toe',67,-11,234,3.6)
            run('Exhaust loop','rubber',[
                (44,31,132),(44,41,142),(43,43,169),(44,39,200),
                (40,37,218),(40,28,230)],4.5)
            # Hard line runs straight into the cast sockets; no hose crimps.
            cable(b,'Suction line','copper',[pt(*p) for p in (
                (53,-17,151),(53,-19,162),(50,-16,176),
                (49,-15,194),(48,-15,207))],.0039)

