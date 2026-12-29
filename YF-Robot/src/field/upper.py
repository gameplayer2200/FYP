"""YF field instrument | upper arm drive. Dimensions in mm on the rest rig."""
def build():
    from math import cos, sin, pi, sqrt

    # Flat-sided casting sections. Chamfer and shoulder width are independent.
    def octagon(cx, cy, rx, ry, cut):
        return ((cx-rx+cut, cy-ry), (cx+rx-cut, cy-ry),
                (cx+rx, cy-ry+cut), (cx+rx, cy+ry-cut),
                (cx+rx-cut, cy+ry), (cx-rx+cut, cy+ry),
                (cx-rx, cy+ry-cut), (cx-rx, cy-ry+cut))

    for s in (-1, 1):
        b = side('upper', s)
        axis = Vector((-50*s, -25, 338)).normalized()
        outer = Vector((338*s, 0, 50)).normalized()
        rear = axis.cross(outer)*s

        def p(x, y, z):
            a = (1637-z) / 338
            return Vector(((287+50*a)*s, 25*a, z))*.001 + (x*outer + y*rear)*.001

        def cast(name, mat, rows, bevel):
            loft(b,name,mat,[[p(u,v,z) for u,v in octagon(x,y,w,h,cut)]
                             for z,x,y,w,h,cut in rows], bevel*.001)

        # The shoulder's 62 mm neck seats 11.7 mm into the register.
        tube(b,'Swing register','steel',p(0,0,1578.5),p(0,0,1564),.039,.0312,.00095,seg=48)
        tube(b,'Register seal','rubber',p(0,0,1576),p(0,0,1570),.0398,.0387,.0005,seg=48)
        tube(b,'Thrust land','alloy',p(0,0,1566),p(0,0,1563),.0403,.0308,.00035,seg=48)
        cast('Distribution head','graphite',[
            (1564, 0, 0,34,34,13),
            (1558, 0,-1,40,39,13),
            (1548, 0,-1,40,39,13),
            (1543, 0,-1,37,38,10),
            (1536,-1,-2,35,37,10)],1.3)
        cast('Supply block','navy',[
            (1548, 0,-1,39.8,38.9,13),
            (1544, 0,-1,40.4,39.6,13),
            (1539, 0,-1,39.4,39.2,13),
            (1535.5, 0,-1,36.8,37.4,12)],.68)
        for t in (-1,1):
            bolt(b,'Manifold port',p(40,t*14,1553),outer,.0041)

        # Rear load path is a stepped channel. The gap between it and the
        # piston remains open for most of the stroke, also through the back.
        spar = [(1540,-11,20,18,13),(1527,-15,23,16,12),
                (1513,-18,29,13,10),(1497,-18,30,12,10),
                (1425,-15,29,11, 9),(1403,-14,27,13,10),
                (1388,-10,20,16,12),(1377,-7,14,17,13)]
        cast('Reaction rail','graphite',
             [(z,x,y,w,h,4.5) for z,x,y,w,h in spar],1.05)
        cast('Return flange','steel',
             [(z,x-1,y+h-1,w-2,3.3,1.65) for z,x,y,w,h in spar],.7)
        cast('Rail shoe','navy',
             [(z,x-w+1,y,4.2,h+1.4,2.2) for z,x,y,w,h in spar],.8)

        # Moving joint cheeks stay outside the tongue's 53 mm wide footprint.
        # Coordinates here are relative to the world-X elbow trunnion, not
        # the tilted survey arm. Flexion gets a clean 13 mm forward lip.
        def root(z, x, y, w, h, c):
            return [((337+i)*s*.001, (25+j)*.001, z*.001)
                    for i,j in octagon(x,y,w,h,c)]
        loft(b,'Elbow key','graphite',[
            root(1330,-2.5,4,26.5,17,5.5),
            root(1348,-3.5,4,27,17,5.5),
            root(1357,-4,4,27,17,5.5),
            root(1365,-5,3,28,18,6)],.001)
        loft(b,'Heel bearing','steel',[
            root(1358,-4,4,27.8,18,6),
            root(1362,-5,3,30,21,6.5),
            root(1366,-5,3,30,21,6.5)],.00065)
        # Straight upper lip on the front side clears the drilled pin.
        loft(b,'Clevis cradle','graphite',[
            root(1365,-5,3,29,20.5,6.5),
            root(1372,-7,2,32,24,8),
            root(1377,-7,3,33,24,8.5),
            root(1383,-7,11,33,18,7),
            root(1391,-8,14,31,16,7),
            root(1396,-8,15,28,12,6)],.00112)
        def pivot(n, mat, x0, x1, ro, ri, radius):
            tube(b,n,mat,p(x0,-16,1388),p(x1,-16,1388),
                 ro*.001,ri*.001,radius*.001,seg=36)
        pivot('Cross drilled foot','graphite',-24,32,14.5,6.3,.9)
        pivot('Foot liner','alloy',-25,33,6.35,4.8,.25)
        pivot('Outboard lug','steel',23,31,15.3,7.5,.7)
        pivot('Inboard lug','steel',-23,-15,15.3,7.5,.7)
        # One serviceable pressure cylinder with a dark wiper and polished stem.
        def axial(n, m, z0, z1, r, bevel, end=None, seg=36):
            rod(b,n,m,p(4,-16,z0),p(4,-16,z1),r*.001,bevel*.001,
                r2=None if end is None else end*.001,seg=seg)
        axial('Pressure bonnet','steel',1539,1527,25.5,1.1,24,12)
        axial('Honed barrel','navy',1529,1456,21.5,1.2)
        axial('Gland carrier','graphite',1468,1451,23.4,.8,22,12)
        axial('Oil seal seat','steel',1452,1447,21.7,.75,19)
        axial('Dust wiper','rubber',1448,1442,16.7,.7,15)
        axial('Ram','chrome',1444,1405,10.9,.58)
        axial('Lower locknut','steel',1412,1404,14.6,.45,14.6,8)
        axial('Rod end','graphite',1405,1395,13.6,.68,15.5)

        hose(b,'Pilot return','rubber',[
            p(-26,-7,1537),p(-30,-15,1510),p(-30,-19,1480),
            p(-27,-20,1436),p(-21,-15,1416),p(-18,-13,1397)],.0037)

        # Eight insulated strands weave over and under each other on a
        # bowed core. Closed swept meshes keep the small wire count tractable.
        def loom(t):
            belly = sin(pi*t)**2
            return p(17+14*belly,19.5+13*belly,1540-152*t)
        cable(b,'Loom core','black',[loom(i/16) for i in range(17)],.00365)
        for handed, mats in ((1,('red','rubber','navy','rubber')),
                             (-1,('graphite','rubber','graphite','rubber'))):
            for wire, finish in enumerate(mats):
                def strand(t):
                    alpha = 4*pi*t
                    angle = wire*pi*.5 + handed*alpha
                    radius = .0066 + .00152*handed*cos(4*alpha)
                    return loom(t) + radius*(outer*cos(angle)+rear*sin(angle))
                rings = []
                for k in range(113):
                    t = k/112
                    center = strand(t)
                    tangent = (strand(t+.0002)-strand(t-.0002)).normalized()
                    cross = tangent.cross(outer).normalized()
                    rise = cross.cross(tangent)
                    rings.append([center + .00134*(cross*cos(a*pi/4)+rise*sin(a*pi/4))
                                  for a in range(8)])
                loft(b,'Overbraid %s%d'%('A' if handed==1 else 'B',wire+1),
                     finish,rings)
        for z, direction in ((1540,-1),(1388,1)):
            def end(t):
                return p(17,19.5,z+t*direction)
            rod(b,'Loom crimp','steel',end(1),end(12),.0113,.00065,seg=10)
            rod(b,'Loom strain relief','rubber',end(10),end(15),
                .01165,.00055,r2=.01085,seg=28)

        # An angled, clipped inspection cover is bolted to a short saddle.
        # The port is a through-cut with its own dark, recessed fluid sight.
        a, c = .78, sqrt(1-.78**2)
        normal = a*outer-c*rear
        def panel(u, z, d):
            return p(4 + c*u+a*d, -16 + a*u-c*d, z)
        def insert(n,m,outline,d0,d1,r):
            loft(b,n,m,[[panel(u,z,d) for u,z in outline] for d in (d0,d1)],r*.001)
        perimeter = ((-7,1467),(16,1467),(23,1474),(23,1519),
                     (11,1533),(-17,1533),(-24,1526),(-24,1485))
        inset = [(u*.94,1500+(z-1500)*.96) for u,z in perimeter]
        insert('Service saddle','navy',inset,18.6,24.8,1.1)
        insert('Cover gasket','rubber',inset,24.55,26.1,.45)
        # The folded leading return protects the front of the barrel without
        # obscuring the rod, the gland or the passage alongside the rear spar.
        fold = ((-24.25,27.1),(-25.1,24),(-25.1,11),(-21,5),
                (-18.4,5),(-22.4,12),(-22.4,23),(-21.6,27.1))
        loft(b,'Leading return','blue',
             [[panel(u,z,d) for u,d in fold] for z in (1486,1525)],.00065)
        aperture = octagon(8.5,1499,4.6,16,2)
        verts = [panel(u,z,d) for path,d in ((perimeter,25.9),(perimeter,29.4),
                                             (aperture,29.4),(aperture,25.9))
                 for u,z in path]
        faces = []
        for k in range(4):
            next_k = (k+1)%4
            for i in range(8):
                nxt = (i+1)%8
                faces.append((k*8+i,k*8+nxt,next_k*8+nxt,next_k*8+i))
        mesh(b,'Inspection door','blue',verts,faces,.00068)
        insert('Fluid sight','glass',octagon(8.5,1499,4.4,15.8,1.9),26,27.55,.35)
        insert('Float','alloy',octagon(8.5,1505,4.15,1.55,.6),27.25,27.9,.22)
        bolt(b,'Cover upper',panel(-15,1524,29.4),normal,.00345)
        bolt(b,'Cover lower',panel(15.6,1475,29.4),normal,.00345)
        insert('Purge recess','black',octagon(-9,1491,10.6,5.6,2.5),29.2,30.4,.36)
        insert('Purge lever','lime' if s>0 else 'steel',
               ((-17.5,1489),(-15.5,1487.7),(-3.5,1487.7),(-.6,1490.3),
                (-.6,1494.3),(-15.5,1494.3),(-17.5,1492.2)),30.2,33.7,.63)
        mark(b,'Purge legend','BLEED',panel(-5,1479,29.57),normal,.0052,
             m='ceramic',up=axis)

