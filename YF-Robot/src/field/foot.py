"""YF field unit | rigid landing chassis. Dimensions in mm, +u outboard."""


def build():
    # Preserve the calibrated lower envelope used by the gait solver.
    # y, lateral bias, half width, rocker height, top of rubber moulding
    rocker = [
        (-211,-9,24,20,30), (-209,-8,33,16,30),
        (-204,-8,46,11,28), (-195,-5,58,6,24),
        (-182,-3,66,2,20), (-172,-2,70,.35,17.5),
        (-166,-1.6,71,0,17), (-142,-.4,73.5,0,17),
        (-117,0,74,0,17), (-93,1,72,0,17),
        (-75,2.2,67,0,17), (-63,3,63,2,18),
        (-49,3,59.5,6,20.5), (-39,2.5,58,7,21),
        (-28,2,57,5,20), (-16,1,58,0,17),
        (15,0,61,0,17), (46,0,61,0,17),
        (64,0,59.5,0,17), (75,.5,56,1.8,19),
        (85,.5,49,6,23), (91,.5,37,12,28), (94,0,24,17,30)
    ]

    # Two sides of a single machined web. The central cell is bored right
    # through for the hollow cross-tie. Shared edges have no internal caps.
    nose = [(-32,80),(-54,80),(-108,60),(-133,50),(-144,42),
            (-144,28),(-134,20),(-104,20),(-66,26),(-32,24)]
    nose_cut = [(-45,61),(-54,65),(-98,49),(-111,43),(-115,41),
                (-115,37),(-110,34),(-100,34),(-64,39),(-45,38)]
    tail = [(4,24),(15,18),(66,18),(78,22),(83,29),
            (83,41),(54,77),(46,80),(4,80)]
    tail_cut = [(17,40),(23,33),(53,33),(59,35),(60,38),
                (60,43),(44,63),(38,65),(17,65)]

    for s in (-1, 1):
        b = side('foot', s)

        def p(u, y, z):
            return (s*(.158 + .001*u), .001*y, .001*z)

        def flat(name, mat, pts, lo, hi, bevel=.7):
            plate(b, name, mat, [p(u,y,0)[:2] for u,y in pts],
                  'Z', lo*.001, hi*.001, bevel*.001)

        def shell(name, mat, levels, bevel=.7):
            loft(b, name, mat, [[p(u,y,z) for u,y in pts]
                                for z,pts in levels], bevel*.001)

        def web(f):
            verts, faces, ids = [], [], {}

            def index(x, yz):
                key = (x, *yz)
                if key not in ids:
                    ids[key] = len(verts)
                    verts.append(p(f*x, *yz))
                return ids[key]

            def skin(points):
                for x in (30,49):
                    faces.append(tuple(index(x,v) for v in points))

            def wall(v, w):
                faces.append((index(30,v), index(49,v),
                              index(49,w), index(30,w)))

            for rim, window in ((nose, nose_cut), (tail, tail_cut)):
                for i in range(len(rim)):
                    j = (i+1) % len(rim)
                    skin((rim[i],rim[j],window[j],window[i]))
                    wall(window[i],window[j])
                    if j:
                        wall(rim[i],rim[j])

            square = [nose[-1], tail[0], tail[-1], nose[0]]
            bore = []
            for i in range(32):
                a = math.radians(-135 + i*11.25)
                bore.append((-14 + 11*math.cos(a), 52 + 11*math.sin(a)))
            for i in range(4):
                a, c = square[i], square[(i+1)%4]
                # All points on each face are coplanar, including the arc.
                skin([a,c] + [bore[k%32] for k in range(8*i+8,8*i-1,-1)])
                if i in (0,2):
                    wall(a,c)
            for i in range(len(bore)):
                wall(bore[i-1],bore[i])
            mesh(b, 'Bored bridge casting', 'steel', verts, faces, .0012)

        # True chevron recesses cut into the bottom and both shoulders of
        # one continuous moulding. No change to toe/heel rocking stations.
        cross = [(-.91,1,0),(-1,.79,0),(-1,.30,.88),(-.94,.07,1),
                 (-.86,0,1),(0,0,1),(.86,0,1),(.94,.07,1),
                 (1,.30,.88),(1,.79,0),(.91,1,0)]

        def tread_ring(a, c, y, slant=0, depth=0):
            row = []
            for q, h, k in cross:
                v = y + slant * ((abs(q)-.5)*10 + h*2.7)
                t = (v-a[0])/(c[0]-a[0])
                bias, w, lo, hi = (j+(l-j)*t for j,l in zip(a[1:],c[1:]))
                row.append(p(bias + q*(w - k*depth),
                             v, lo + (hi-lo)*h + k*depth))
            return row

        rings = []
        for a, c in zip(rocker, rocker[1:]):
            rings.append(tread_ring(a,c,a[0]))
            if a[3] == 0 and c[3] == 0:
                ys = ([(a[0]+c[0])*.5] if c[0]-a[0] < 30
                      else [a[0]+8.7, c[0]-8.7])
                for mid in ys:
                    for off, depth in ((-3.3,0),(-1.7,3.2),(1.7,3.2),(3.3,0)):
                        rings.append(tread_ring(a,c,mid+off,
                                                .68 if a[0]<-20 else -.68,depth))
        rings.append(tread_ring(rocker[-2],rocker[-1],rocker[-1][0]))
        loft(b,'Chevron isolator','rubber',rings,.00046)
        loft(b,'Spring laminate','graphite',[
            [p(u+w*q,y,hi+z) for q,z in
             ((-.87,-2),(-.94,-.5),(-.94,2.6),(-.87,4.6),
              (.87,4.6),(.94,2.6),(.94,-.5),(.87,-2))]
            for y,u,w,lo,hi in rocker[1:-1]],.00055)

        # Two abutments transfer load to the actual flat contact bands
        # (-166..-75 and -16..64 mm), well inboard of the rolled edges.
        flat('Forward landing anvil','graphite',
             [(-51,-191),(41,-191),(62,-175),(67,-150),(67,-115),
              (56,-99),(-48,-99),(-66,-112),(-69,-162)],18,32,1.5)
        flat('Aft landing anvil','graphite',
             [(-47,-19),(47,-19),(54,-8),(54,68),(41,80),
              (-41,80),(-54,68),(-54,-8)],19,29,1.1)

        for f in (-1,1):
            web(f)

            def cheek(name, mat, pts, lo, hi, bevel=.65):
                x = sorted((p(f*lo,0,0)[0],p(f*hi,0,0)[0]))
                plate(b,name,mat,[(.001*y,.001*z) for y,z in pts],
                      'X',*x,bevel*.001)

            cheek('Compression flange','navy',
                  [(-126,47),(-107,57),(-54,78),(-35,78),
                   (-35,71),(-53,68),(-110,46)],48,54)
            cheek('Aft web guard','blue',
                  [(44,68),(50,74),(81,40),(81,31),(70,31),(63,44)],48,54)
            for y,z in ((-100,54),(-52,73),(50,68),(73,38)):
                bolt(b,'Web lock',p(f*54,y,z),(s*f,0,0),.00345)
            tube(b,'Cross-tie gland','graphite',p(f*48,-14,52),
                 p(f*56,-14,52),.0156,.01065,.00075,32)
            tube(b,'Machined circlip','alloy',p(f*55,-14,52),
                 p(f*56.7,-14,52),.0132,.01155,.00028,32)

        tube(b,'Hollow cross-tie','steel',p(-57,-14,52),p(57,-14,52),
             .01092,.0074,.00055,32)
        # Preserve the exact 88 mm ankle interface. Keep the ankle sweep clear.
        flat('Yoke seat','steel',
             [(-54,-49),(-47,-56),(47,-56),(54,-49),
              (54,48),(48,54),(-48,54),(-54,48)],73,88,1.15)
        flat('Yoke undercut','graphite',
             [(-54,-54),(-48,-60),(48,-60),(54,-54),(54,48),
              (48,54),(-48,54),(-54,48)],69,74,.8)

        # The flat-ended crash bar and its keyed steel backing wrap the
        # forward chamfers. They stop inside the original -211 mm envelope.
        face = [(-48,-201),(37,-201),(65,-179),(69,-141),
                (56,-123),(-48,-123),(-70,-138),(-70,-177)]
        shell('Impact bedding','black',[(30,face),(37,face)],.85)
        shell('Crash plate','blue',[
            (35,[(-49,-203),(39,-203),(65,-180),(70,-141),
                 (57,-122),(-48,-122),(-70,-138),(-70,-178)]),
            (46,[(-49,-203),(39,-203),(65,-180),(70,-141),
                 (57,-122),(-48,-122),(-70,-138),(-70,-178)]),
            (58,[(-43,-186),(34,-186),(54,-171),(55,-143),
                 (43,-130),(-46,-130),(-57,-139),(-57,-170)]),
            (58,[(-37,-175),(24,-175),(38,-163),(38,-148),
                 (32,-142),(-37,-142),(-44,-148),(-44,-168)]),
            (50,[(-37,-173),(23,-173),(36,-162),(36,-149),
                 (31,-144),(-36,-144),(-42,-149),(-42,-167)])],.85)
        flat('Skid retainer','steel',
             [(-45,-207),(35,-207),(64,-187),(69,-174),(66,-158),
              (-69,-158),(-69,-181)],27,41,.95)
        flat('Flat impact rail','rubber',
             [(-43,-209.7),(32,-209.7),(55,-196),(65,-184),(61,-180),
              (37,-199),(-45,-199),(-66,-178),(-69,-182),(-60,-197)],
             29,40,1.15)
        for u in (-35,24):
            bolt(b,'Rail clamp',p(u,-209.7,34.5),(0,-1,0),.0035)

        # The small service catch sits below the guard, out of the strike path.
        flat('Keeper pocket','black',
             [(-37,-174),(24,-174),(37,-162),(37,-148),
              (31,-143),(-37,-143),(-43,-149),(-43,-168)],49,51,.45)
        flat('Captive keeper','graphite',
             [(-34,-170),(20,-170),(32,-159),(32,-151),
              (28,-147),(-34,-147),(-39,-152),(-39,-165)],50,55,.75)
        flat('Guard release','lime' if s>0 else 'steel',
             [(9,-169),(19,-169),(29,-159),(29,-153),
              (24,-148),(9,-148)],53,57,.65)
        mark(b,'Guard index','LIFT',p(-12,-158.5,55.2),(0,0,1),
             .008,'ceramic',(0,1,0))
        bolt(b,'Keeper pin',p(-31,-158,55),(0,0,1),.00365)

        # An independent rear stop leaves both truss windows unobstructed.
        shell('Rear strike block','navy',[
            (25,[(-48,67),(48,67),(52,79),(36,91),(-36,91),(-52,79)]),
            (42,[(-48,67),(48,67),(52,79),(36,91),(-36,91),(-52,79)]),
            (52,[(-42,64),(42,64),(46,73),(33,83),(-33,83),(-46,73)])],1)
        flat('Rear stop','rubber',
             [(-42,83),(42,83),(42,88),(30,92.7),(-30,92.7),(-42,88)],
             29.5,43,.9)
        for u in (-23,23):
            bolt(b,'Rear stop pin',p(u,92.7,37),(0,1,0),.0035)
