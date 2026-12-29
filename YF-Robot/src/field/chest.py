"""YF field frame. Dimensions in mm, body-fixed X transverse, front -Y.
Rigid chest casting only. The survey head, front equipment and backpack
are independently removable. All apertures use connected manifold walls.
"""

def build():
    import math
    b = 'chest'
    def pt(*xyz):
        return tuple(a*.001 for a in xyz)

    def blank(name, finish, profile, axis, a, c, radius=1.5):
        plate(b, name, finish, [pt(*p) for p in profile], axis,
              min(a,c)*.001, max(a,c)*.001, radius*.001)

    def step(name, finish, profiles, radius=1.5):
        loft(b, name, finish, [[pt(*v) for v in row] for row in profiles],
             radius*.001)

    def aperture(name, finish, outline, bore, x0, x1, radius=1.5):
        """One complete cutout through an extruded transverse casting."""
        count = len(outline)
        assert len(bore) == count
        vertices = [pt(x,y,z) for x,path in
                    ((x0,outline),(x1,outline),(x1,bore),(x0,bore))
                    for y,z in path]
        faces = []
        for layer in range(4):
            a = layer*count
            c = ((layer+1)%4)*count
            for i in range(count):
                j = (i+1)%count
                faces.append((a+i,a+j,c+j,c+i))
        mesh(b,name,finish,vertices,faces,radius*.001)

    def axle(name, finish, a, c, y, z, r, bore=0, radius=1.0, seg=40):
        if bore:
            tube(b,name,finish,pt(a,y,z),pt(c,y,z),
                 r*.001,bore*.001,radius*.001,seg)
        else:
            rod(b,name,finish,pt(a,y,z),pt(c,y,z),r*.001,radius*.001,seg=seg)

    def chamfer(w, f, k, cut, z):
        return [(x,y,z) for x,y in ((-w+cut,f),(w-cut,f),(w,f+cut),
                (w,k-cut),(w-cut,k),(-w+cut,k),(-w,k-cut),(-w,f+cut))]

    # Pitch trunnion. R20 journal within the waist's flared R21.25 saddle.
    journal = [(20*math.sin(i*math.pi/24),1417-20*math.cos(i*math.pi/24))
               for i in range(-12,13)]
    blank('Saddle journal','steel',
          [(-56,1432)]+journal+[(56,1432),(56,1445),(-56,1445)],
          'X',-82,82,1.1)
    step('Spread foot','graphite',[chamfer(97,-57,57,21,1434),
         chamfer(129,-72,73,24,1443),chamfer(142,-76,81,22,1458),
         chamfer(142,-76,81,22,1466)],2.1)
    # A single load plate with two ledges, open side passages and a face
    # for the instrumentation sealed at y=-85. Nothing crosses that plane.
    bulk = [(-118,1443),(118,1443),(140,1453),(158,1453),(174,1470),
            (174,1549),(192,1576),(192,1684),(174,1705),(-174,1705),
            (-192,1684),(-192,1576),(-174,1549),(-174,1470),
            (-158,1453),(-140,1453)]
    blank('Payload register','graphite',bulk,'Y',-85,-68,1.9)
    blank('Rear web','navy',[(-89,1444),(89,1444),(125,1478),
          (125,1557),(150,1589),(150,1676),(134,1690),(-134,1690),
          (-150,1676),(-150,1589),(-125,1557),(-125,1478)],'Y',64,86,2.4)
    blank('Low pack key','steel',[(-68,1436),(68,1436),(74,1454),
          (60,1470),(-60,1470),(-74,1454)],'Y',71,96,1.9)
    axle('Transverse pressure vessel','steel',-228,228,0,1637,47,0,2,48)
    step('Turret plinth','graphite',[chamfer(127,-69,69,20,1660),
         chamfer(137,-74,73,22,1685),chamfer(124,-77,77,24,1695),
         chamfer(99,-78,78,16,1699.5)],1.6)
    # Internal fore/aft spars distribute shoulder loads to the lower yoke.
    for s in (-1,1):
        def face(name,m,profile,a,c,r=1.5):
            blank(name,m,[(x*s,z) for x,z in profile],'Y',a,c,r)
        def cross(name,m,profile,a,c,r=1.5):
            blank(name,m,profile,'X',s*a,s*c,r)
        def shaft(name,m,a,c,r,bore=0,f=.8,seg=40):
            axle(name,m,s*a,s*c,0,1637,r,bore,f,seg)
        def screw(name,xyz,normal,r):
            bolt(b,name,pt(s*xyz[0],*xyz[1:]),normal,r*.001)
        outward = (s,0,0)

        axle('Pitch end bush','graphite',s*81,s*92,0,1417,20,11.8,.7)
        axle('Pitch sleeve','alloy',s*82,s*91,0,1417,11.85,8.8,.45)
        axle('Pitch load sleeve','graphite',s*81.4,s*86,0,1417,8.95,4.3,.32)
        screw('Pitch key',(86,0,1417),outward,7.5)
        face('Backpack pedestal','steel',[(93,1484),(108,1484),
             (121,1498),(121,1652),(112,1661),(93,1661)],80,96,1.6)
        face('Rear top lug','steel',[(124,1661),(149,1661),(156,1669),
             (156,1683),(147,1690),(124,1690)],76,96,1.6)
        face('Main rake','graphite',[(68,1450),(90,1450),(98,1474),
             (149,1572),(158,1592),(158,1652),(129,1652),(121,1587),
             (77,1504),(68,1483)],-69,-51,2.2)
        face('Rear rake','graphite',[(75,1453),(95,1453),(145,1551),
             (155,1573),(155,1650),(128,1650),(120,1584),(75,1498)],
             46,67,2.6)

        # The inner windows are fully through-cut. A live jack and its
        # return line are on the inboard side, with daylight between.
        window = [(-77,1478),(-54,1450),(32,1450),(81,1494),
                  (81,1568),(48,1605),(-49,1605),(-77,1573)]
        inside = [(-58,1488),(-44,1472),(23,1472),(58,1505),
                  (58,1556),(38,1579),(-39,1579),(-58,1552)]
        aperture('Rib casting','navy',window,inside,s*153,s*184,2.6)
        aperture('Cut rim','steel',[(y*1.09,1522+(z-1522)*1.13)
                  for y,z in inside],inside,s*183,s*187,1.1)
        # The bottom of the rib keys into the cast foot.
        face('Lower rail tenon','steel',[(120,1443),(159,1443),
             (177,1456),(177,1469),(144,1469),(132,1458),(120,1458)],
             -52,32,1.7)
        cross('Rib sill','blue',[(-64,1473),(-42,1449),(28,1449),
              (60,1478),(60,1494),(48,1494),(22,1470),(-39,1470),
              (-54,1486)],177,192,1.8)
        screw('Sill pin',(192,-32,1459),outward,4.8)
        screw('Sill pin',(192,19,1459),outward,4.8)
        # Pressure strut at 28 degrees, anodised gland with a bright wiper.
        def jack(name,m,t0,t1,r,edge=.75):
            def p(t): return pt(s*(94+t*77),-16+t*11,1459+t*145)
            rod(b,name,m,p(t0),p(t1),r*.001,edge*.001,seg=28)
        jack('Suspension cylinder','graphite',-.03,.49,18,1.6)
        jack('Cylinder head','steel',.435,.523,20.5,1.4)
        jack('Oil scraper','alloy',.52,.548,15.5,.55)
        jack('Hard chrome ram','chrome',.54,.92,11.5)
        jack('Ram shoulder','rubber',.88,1,15)
        hose(b,'Feed loop','rubber',[pt(s*x,y,z) for x,y,z in
             [(107,4,1461),(122,23,1493),(131,33,1534),
              (129,36,1569),(132,26,1600)]],.0062)
        hose(b,'Sender loom','red' if s<0 else 'graphite',
             [pt(s*x,y,z) for x,y,z in [(109,-40,1460),
              (127,-42,1501),(137,-40,1532),(157,-39,1577),
              (169,-30,1607)]],.0046)

        # Octagonal shoulder cartridge. A load-bearing flange encircles
        # the vessel rather than capping the rotating arm with a solid disk.
        outer = [(-67,1602),(-35,1573),(33,1573),(63,1603),
                 (63,1671),(34,1700),(-34,1700),(-67,1672)]
        inner = [(-45,1618),(-19,1592),(19,1592),(45,1618),
                 (45,1656),(19,1682),(-19,1682),(-45,1656)]
        aperture('Shoulder clevis','graphite',outer,inner,s*166,s*220,3.0)
        aperture('Pressure flange','steel',[(y*.94,1637+(z-1637)*.94)
                 for y,z in outer],inner,s*220,s*233,1.5)
        # Revolute X bearing. The inclined thrust shoe starts beyond x252.5.
        # Keep the 94 mm outer land inside it. The stepped hollow nose runs
        # within the sweep of the inclined spindle and ends 0.65 mm short
        # of the rotating differential's x281.2 cheek at every pitch.
        shaft('Journal core','steel',220,251.5,44,29,1.2,48)
        shaft('Journal lining','rubber',229,250.7,29.5,23.5,.9)
        shaft('Radial oil seal','rubber',232,240,55,43,.9)
        shaft('Keyed shaft stop','navy',239,247,57,43,1.4,12)
        shaft('Wiper ring','alloy',246.6,249,47,43,.55)
        shaft('Coupling land','steel',249,251.8,47,43,.6)
        shaft('Torque shoulder','graphite',249.8,258.1,29.1,16,.8,48)
        shaft('Mating groove','steel',257.7,265,24.2,16,.55,48)
        shaft('Rotary coupling','alloy',264.5,280.55,22,15,.6,48)
        # Split aft lug and intermediate bed support the upper rail without
        # closing the cavity above the shoulder. Keep pack access clear.
        face('Aft pickup','navy',[(161,1566),(178,1566),(208,1596),
             (218,1622),(218,1685),(196,1704),(165,1704),(161,1683)],
             57,84,2.7)
        face('Aft knee','blue',[(168,1598),(179,1598),(208,1625),
             (208,1679),(196,1694),(170,1694)],82,105,2.5)
        for z in (1633,1677):
            screw('Aft lock',(191,105,z),(0,1,0),4.8)
        # Horizontal accumulator in an open cradle above the transom.
        axle('Accumulator body','navy',s*93,s*161,-36,1697,16,0,1.6)
        axle('Accumulator collar','steel',s*132,s*146,-36,1697,18.5,0,1.1)
        axle('Accumulator piston','alloy',s*160,s*207,-36,1697,11,0,.8)
        axle('Accumulator gland','rubber',s*155,s*165,-36,1697,14.5,0,.8)
        axle('End ferrule','steel',s*202,s*217,-36,1697,14.5,0,1.3,12)
        # A pair of transport eyes with angled feet, raised and split from
        # the shorter shoulder caps. Upper clearance for the barrel of the neck.
        cross('Top landing','navy',[(-69,1666),(-51,1655),(43,1655),
              (72,1672),(72,1705),(61,1715),(15,1715),(3,1702),
              (-12,1684),(-63,1684)],110,191,2.0)
        hanger = [(-65,1699),(-54,1684),(51,1684),(72,1698),
                  (72,1718),(50,1742),(-39,1742),(-65,1719)]
        eye = [(-47,1709),(-43,1704),(39,1704),(54,1710),
               (54,1714),(42,1725),(-32,1725),(-47,1713)]
        aperture('Hoist eye','blue',hanger,eye,s*98,s*127,2.1)
        # Outer sill has two deliberately different levels on its top edge.
        face('Cast crown','blue',[(139,1686),(164,1686),(173,1703),
             (212,1703),(226,1693),(226,1709),(204,1729),
             (178,1729),(166,1721),(149,1721),(139,1710)],-13,52,2.3)
        face('Crown web','steel',[(153,1701),(171,1701),(180,1715),
             (202,1715),(214,1707),(218,1710),(203,1724),
             (180,1724),(165,1716),(153,1716)],-17,-12,1.0)
        # The external equipment rails project in front of the instrument.
        # A cut in the side profile exposes the lower contact shoe.
        face('Rail isolator','rubber',[(178,1562),(188,1551),
             (207,1551),(231,1609),(231,1681),(210,1704),(178,1704)],
             -95,-60,2)
        face('Lower keeper','navy',[(161,1461),(175,1461),(193,1489),
             (206,1549),(186,1549),(178,1557),(163,1542)],
             -82,-58,2)
        face('Keeper jaw','steel',[(178,1489),(186,1489),(191,1500),
             (201,1542),(185,1542),(178,1533)],-103,-79,1.7)
        screw('Jaw pin',(189,-103,1527),(0,-1,0),4.4)
        # Faceted rolled brow formed in sections. The outer corner moves
        # back 17 mm from the narrow front, breaking the flat side silhouette.
        def rail_slice(z,inner_x,outer_x,front,back,c):
            return [(s*x,y,z) for x,y in ((inner_x+4,front),
                    (outer_x-c,front),(outer_x,front+c),
                    (outer_x,back-6),(outer_x-6,back),(inner_x+4,back),
                    (inner_x,back-4),(inner_x,front+4))]
        step('Folded nose rail','blue',[
             rail_slice(1558,181,205,-104,-83,8),
             rail_slice(1584,178,218,-112,-80,13),
             rail_slice(1618,178,231,-118,-78,17),
             rail_slice(1670,178,231,-118,-78,17),
             rail_slice(1699,178,218,-112,-76,13),
             rail_slice(1711,183,205,-99,-76,8)],2.2)
        # A replaceable tongue keys the top front edge into the crown.
        cross('Rail bridge','graphite',[(-91,1688),(-53,1688),(-44,1708),
              (-12,1708),(-12,1720),(-60,1720),(-85,1710)],
              187,204,1.6)
        face('Lock recess','graphite',[(185,1620),(204,1620),
             (210,1627),(210,1661),(205,1668),(185,1668)],
             -119.3,-115,1.1)
        if s < 0:
            # Service side gets one conspicuous captive release.
            face('Catch','lime',[(189,1626),(202,1626),(206,1632),
                 (206,1657),(203,1662),(189,1662)],-122,-118.8,1.15)
            axle('Catch spindle','steel',s*185,s*210,-121,1654,3.4,0,.5)
        else:
            screw('Rail stud',(197,-119.3,1630),(0,-1,0),4.5)
            screw('Rail stud',(197,-119.3,1658),(0,-1,0),4.5)
