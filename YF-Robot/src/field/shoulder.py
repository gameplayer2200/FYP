"""YF survey unit | Socket casting, rollover cage and split auxiliary drives."""
def build():
    import math as M
    for s in (-1, 1):
        b = side('upper', s)
        port = s > 0
        # Dimensions here are mm about the shoulder shaft, x measured from the midline.
        def p(x,y,z):
            return (x*s*.001,y*.001,1.637+z*.001)

        def neck(d):
            return p(287 + 50*d/338, 25*d/338, -d)

        def face(name, finish, a, c, yz, fillet=1):
            loft(b,name,finish,[[p(x,y,z) for y,z in yz] for x in (a,c)],fillet*.001)

        def cheek(name, finish, a, c, xz, fillet=1):
            loft(b,name,finish,[[p(x,y,z) for x,z in xz] for y in (a,c)],fillet*.001)

        def bearing(name,finish,a,c,y,z,ro,ri,fillet=.6,seg=40):
            tube(b,name,finish,p(a,y,z),p(c,y,z),ro*.001,ri*.001,fillet*.001,seg=seg)

        def rim(name, finish, outer, inner, fn, fillet=1):
            # Closed, genuinely pierced wall. Both contours have corresponding corners.
            count = len(outer)
            assert count == len(inner)
            rings = [outer,outer,inner,inner]
            vs = [fn(u,v,layer in (1,2)) for layer,q in enumerate(rings) for u,v in q]
            fs = []
            for k in range(4):
                f = count*k
                g = count*((k+1)%4)
                for i in range(count):
                    j=(i+1)%count
                    fs.append((f+i,f+j,g+j,g+i))
            mesh(b,name,finish,vs,fs,fillet*.001)

        # Chest spindle ends at 281; flared compliant seal behind twelve-sided gearbox.
        bearing('Inboard dust gaiter','rubber',266,282,0,0,51,47.2,.8)
        bearing('Gaiter cinch','steel',272,277,0,0,52.7,50.8,.45)
        bearing('Axial retainer','graphite',280,288,0,0,54,47.3,.9,12)
        body = [(-55,-14),(-43,-35),(-25,-42),(24,-42),(46,-33),
                (55,-15),(55,21),(38,43),(17,50),(-26,50),(-55,22)]
        face('Pitch differential','graphite',281.2,349,body,2.8)
        rod(b,'Arm spindle','steel',neck(22),neck(70),.031,.0008,seg=48)
        tube(b,'Base thrust shoe','navy',neck(31),neck(43),.039,.031,.0012,seg=12)
        tube(b,'Arm shaft seal','rubber',neck(43),neck(49),.034,.031,.0006)
        tube(b,'Retaining lip','alloy',neck(49),neck(51),.034,.031,.00035)

        # Twin hollow crash rails. Their four feet seat against the cast web.
        for end in (-1,1):
            y = end
            for x in (297,339):
                cheek('Clevis foot','steel',y*48,y*67,
                      [(x-9,-16),(x+8,-16),(x+8,19),(x-4,26),(x-9,22)],1.7)
            outer = [(279,-16),(309,-32),(349,-16),(379,4),
                     (377,30),(326,38),(295,34),(279,20)]
            hole = [(293,-7),(310,-16),(341,-4),(362,10),
                    (361,17),(325,21),(304,20),(293,11)]
            rim('Windowed crash rail','navy' if end<0 else 'graphite',
                outer,hole,lambda x,z,t:p(x-(12 if not port and y>0 and x>350 else 0),
                                 y*(63+13*t),z),1.7)
            cheek('Heel wear pad','steel',y*76,y*79,
                  [(281,-14),(307,-28),(326,-21),(325,-15),
                   (310,-19),(290,-8),(290,7),(281,9)],.9)
            bolt(b,'Rail keeper',p(287,y*79,-8),(0,y,0),.0037)

        # A bent plate cantilevers above the box, with an open channel beneath.
        # The opposite drive has a shorter hood to clear both external belt sheaves.
        top = 94 if port else 75
        endx = 383 if port else 356
        section = [(-78,26),(-78,44),(-40,top-4),(25,top),
                   (72,50),(75,26),(65,26),(62,46),
                   (22,top-10),(-36,top-14),(-68,40),(-68,26)]
        def hoodpoint(x,y,z):
            # Constant facets in y-z, extra outward rake at the crown.
            t = (z-44)/(top-44)
            return p(x+(10 if port else 7)*t,y,z)
        def cover(name,finish,a,c,shape,fillet):
            loft(b,name,finish,[[hoodpoint(x,y,z) for y,z in shape] for x in (a,c)],fillet*.001)
        cover('Bent rollover shield','blue',282,endx,section,1.7)
        cover('Pressed edge liner','graphite',endx,endx+3,section,.65)
        # Twin insulated supply lines are visible through the air gap.
        for x,finish in ((310,'red'),(322,'rubber')):
            hose(b,'Drive loom',finish,[p(x,-34,39),p(x,-23,56),
                 p(x,12,59),p(x+4,32,52),p(x+6,36,41)],.004)
        # Front and rear returns overlap the rails, leaving the through openings clear.
        for y in (-1,1):
            outerx = 380 if port else 359
            cheek('Shield return','blue',y*75,y*82,
                  [(284,20),(299,23),(338,23),(outerx-7,19),(outerx,27),
                   (outerx,39),(outerx-10,43),(297,43),(284,34)],1.2)
            bolt(b,'Hood dowel',p(293,y*82,31),(0,y,0),.0038)
        if port:
            # Open triangular truss carries the screw-release bearing, not a flat disc.
            bearing('Release shaft','graphite',348,395,0,0,32,12,1.2,12)
            bearing('Thrust band','steel',354,367,0,0,35,31.8,.7)
            outer = [(-69,30),(-52,-3),(-21,-34),(20,-34),
                     (57,-4),(70,36),(38,69),(-39,72)]
            hole  = [(-49,32),(-34,24),(-15,19),(15,19),
                     (38,25),(51,36),(32,52),(-33,55)]
            rim('Lifting truss','navy',outer,hole,
                lambda y,z,t:p(367+13*t,y,z),1.8)
            # Secondary overhung crown with an exposed pale sacrificial edge.
            eyebrow = [(-66,37),(-39,76),(30,78),(66,43),
                       (59,34),(26,64),(-34,63),(-58,31)]
            face('Outer gutter','blue',379,395,eyebrow,1.4)
            face('Replaceable skid','steel',395,398,eyebrow,.65)
            bearing('Release collet','steel',381,401,0,0,27,15,.9,8)
            bearing('Captive sleeve','black',394,403,0,0,14,9,.45)
            bearing('Cross bore','alloy',401,405,0,0,17,11,.55,12)
            for y in (-1,1):
                bolt(b,'Truss pin',p(380,47*y,9),(s,0,0),.0044)
            # The grab runs clear of the front guard. Its feet are flanged and bolted.
            for x in (307,369):
                cheek('Grab foot','graphite',-86,-81,
                      [(x-8,22),(x-8,37),(x-3,42),(x+8,42),
                       (x+8,26),(x+4,22)],.75)
                rod(b,'Grab standoff','steel',p(x,-85,31),p(x,-95,31),.006,.0008)
            rod(b,'Release handle','lime',p(301,-95,31),p(375,-95,31),.007,.0013,seg=12)
            for x in (314,362):
                bearing('Grip ferrule','graphite',x-1.7,x+1.7,-95,31,7.6,6.9,.4,16)
            mark(b,'Lift rating','LIFT',p(334,82.25,32),(0,1,0),.010)
        else:
            # Exposed two-sheave drive: the two straight belt courses are true external
            # tangents to the pitch radii. The hub webs are spaced behind both wheels.
            face('Sheave support','navy',348,366,
                 [(-49,17),(-54,-14),(-30,-40),(7,-40),(60,18),
                  (62,43),(46,57),(21,56)],1.8)
            wheels = [(-13,-5,38),(40,34,19)]
            for j,(y,z,r) in enumerate(wheels):
                bearing('Pulley core','graphite',365,397,y,z,r, r*.67,.8)
                bearing('Pulley rim','steel',392,398,y,z,r+2.5,r-3,.65)
                bearing('Pulley flange','steel',370,374,y,z,r+2,r-4,.6)
                bearing('Output pin','steel',365,401,y,z,.39*r,.15*r,.5,12)
                bearing('Hollow lock nut','alloy',397,404,y,z,.33*r,.20*r,.5,6)
                spoke_pts=[]
                spoke_faces=[]
                for k in range(5):
                    a=k*M.tau/5
                    offset=len(spoke_pts)
                    for x in (378,395):
                        for u,v in ((.32,-.13),(.73,.03),(.73,.20),(.32,.10)):
                            spoke_pts.append(p(x,y+r*(u*M.cos(a)-v*M.sin(a)),
                                               z+r*(u*M.sin(a)+v*M.cos(a))))
                    spoke_faces.extend([[offset+i for i in ids] for ids in
                      ((0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0))])
                mesh(b,'Swept pulley webs','blue' if not j else 'steel',spoke_pts,spoke_faces,.0007)
            phi=M.atan2(39,53)
            alpha=M.acos(19/M.hypot(53,39))
            def belt(offset):
                arcs=((phi+alpha,phi+M.tau-alpha,26),
                      (phi-alpha,phi+alpha,18))
                points=[]
                for (y,z,r),(a0,a1,count) in zip(wheels,arcs):
                    for i in range(count+1):
                        a=a0+(a1-a0)*i/count
                        points.append((y+(r+offset)*M.cos(a),z+(r+offset)*M.sin(a)))
                return points
            rim('Reinforced belt','rubber',belt(5.8),belt(.15),
                lambda y,z,t:p(375+16*t,y,z),.65)
            rim('Belt reinforcement','graphite',belt(6.65),belt(5.7),
                lambda y,z,t:p(380+5*t,y,z),.23)
            # Cinch for the service lid, with its own cam buckle on the front face.
            strap = [(-84,23),(-84,46),(-41,top+1),(26,top+5),
                     (77,52),(83,27),(79,27),(73,50),
                     (25,top+1),(-40,top-3),(-80,44),(-80,23)]
            cover('Retention strap','rubber',308,329,strap,.7)
            cheek('Cam case','steel',-89,-83,
                  [(305,24),(331,24),(334,28),(334,44),
                   (330,48),(304,48),(301,44),(301,28)],1)
            cheek('Cam tongue','graphite',-91,-89,
                  [(305,28),(330,28),(330,44),(305,44)],.65)
            rod(b,'Cam release','lime',p(303,-92,31),p(332,-92,31),.003,.0005)

