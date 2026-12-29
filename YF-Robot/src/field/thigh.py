"""YF Field / split load frame. Dimensions below in mm, +X = anatomical outside."""

def build():
    for s in (-1,1):
        b=side('thigh',s)
        def p(x,y,z):
            return (s*x*.001, y*.001, z*.001)

        def cheek(n,m,lo,hi,pts,bev=1.6):
            plate(b,n,m,[(y*.001,z*.001) for y,z in pts], 'X',
                  lo*s*.001,hi*s*.001,bev*.001)

        def eye(n,m,lo,hi,outer,inner,bev=1):
            # Matched loops form a real through-window, including the return walls.
            N=len(outer)
            assert len(inner)==N
            v=[p(x,y,z) for x,loop in ((lo,outer),(hi,outer),(hi,inner),(lo,inner))
               for y,z in loop]
            f=[(a*N+i,a*N+(i+1)%N,(a+1)%4*N+(i+1)%N,(a+1)%4*N+i)
               for a in range(4) for i in range(N)]
            mesh(b,n,m,v,f,bev*.001)

        def stud(n,x,y,z,r=3.7):
            bolt(b,n,p(x,y,z),(s,0,0),r*.001)

        def pin(n,m,x1,x2,y,z,r,bev=1.2):
            rod(b,n,m,p(x1,y,z),p(x2,y,z),r*.001,bev*.001)

        # Split radial bearings. Shaft and end stop washers belong to pelvis/shin.
        for lo,hi in ((104,131),(147,174)):
            tube(b,'Pitch bush','steel',p(lo,0,1048),p(hi,0,1048),.055,.0464,.0014,64)
            tube(b,'Axial seal','rubber',p(lo+4,0,1048),p(lo+9,0,1048),.0559,.054,.00045,64)
            cheek('Head lug','graphite',lo+1,hi-1,
                  [(-17,1000),(17,1000),(20,975),(34,947),(22,927),
                   (-39,927),(-49,943),(-38,967)],2.8)
        tube(b,'Floating distance collar','graphite',p(132,0,1048),p(146,0,1048),
             .050,.0464,.0006,64)
        for lo,hi in ((109,130),(176,197)):
            tube(b,'Knee bush','steel',p(lo,-43,577),p(hi,-43,577),.052,.0454,.001,64)
            cheek('Fork heel','graphite',lo+1.8,hi-1.8,
                  [(-59,625),(-27,625),(-19,668),(-23,688),
                   (-61,688),(-70,668),(-70,654)],2)
        # Box-section side webs with an elongated sheared aperture on both sides.
        outline=[(-47,947),(20,947),(27,925),(12,845),(-19,675),
                 (-29,664),(-61,664),(-70,686),(-63,801),(-60,916)]
        relief=[(-24,919),(0,919),(4,903),(-9,841),(-30,726),
                (-34,713),(-45,713),(-49,729),(-43,804),(-36,899)]
        for i,(lo,hi) in enumerate(((110,129),(168,187))):
            eye('Forged web','steel' if i==1 else 'graphite',lo,hi,outline,relief,2.2)
        cheek('Crown stretcher','graphite',90,199,
              [(-63,937),(-47,952),(26,952),(37,940),(22,926),(-63,913)],2)
        cheek('Web saddle','navy',100,199,
              [(-69,674),(-28,674),(-18,684),(-18,705),(-45,718),(-71,699)],2.2)
        # The trailing edge contracts toward the knee to protect flexion clearance.
        for lo,hi,y,z,r in ((91,202,28,940,13.8),(105,198,-22,697,11)):
            pin('Trunnion','graphite',lo,hi,y,z,r)
            pin('Pin shoulder','alloy',hi-2,hi+2,y,z,r-1,.65)
            stud('Pin retainer',hi+2,y,z,r*.42)
        def axis(t):
            return p(149,-22+50*t,697+243*t)
        for n,m,t0,t1,r in (
            ('Chrome return shaft','chrome',0,.53,8.3),
            ('Foot ferrule','steel',.016,.12,11.5),
            ('Hydraulic cylinder','navy',.427,.982,16.1),
            ('Scraper seal','rubber',.401,.44,14),
            ('Pressure gland','alloy',.438,.488,17.1),
            ('Ram flange','steel',.913,.963,17.8)):
            rod(b,n,m,axis(t0),axis(t1),r*.001,.0009)
        hose(b,'Pilot line','red',[p(161,37,936),p(177,46,901),
             p(179,33,844),p(170,18,811),p(160,7,810)],.0035)
        hose(b,'Return hose','rubber',[p(117,24,943),p(113,45,918),
             p(119,31,838),p(131,14,802),p(139,6,813)],.0056)

        # Bent sheet sections. Each station on the brake line has independent
        # top and bottom stops and an inward fold, giving solid exposed rims.
        rake=.08
        def folded(n,m,stations,bev):
            def v(x,y,z):
                return p(x,y+rake*(z-860),z)
            rings=[[v(x,y,low),v(x,y,high),v(x+dx,y+dy,high),v(x+dx,y+dy,low)]
                   for x,y,low,high,dx,dy in stations]
            loft(b,n,m,rings,bev*.001)
        folded('Intake brow','blue',[
            (81,-16,895,929,7,0),(81,-52,891,939,7,3),
            (106,-80,900,956,3,7),(119,-80,901,965,0,7),
            (154,-80,895,965,0,7),(182,-80,882,950,-3,7),
            (213,-53,876,931,-7,3),(213,-22,870,917,-7,0),
            (213,-6,881,907,-7,0)],1.65)
        folded('Quick release cover','blue',[
            (84,-28,808,875,7,0),(84,-56,804,884,7,3),
            (109,-85,787,893,3,7),(154,-85,790,887,0,7),
            (181,-85,800,875,-3,7),(210,-56,805,868,-7,3),
            (210,-30,817,861,-7,0),(210,-21,824,853,-7,0)],1.6)
        folded('Leading edge skid','navy',[
            (95,-44,753,792,6,0),(95,-64,734,787,6,3),
            (114,-84,709,781,3,6),(128,-84,705,781,0,6),
            (164,-84,718,785,0,6),(183,-84,743,792,-3,6),
            (199,-64,756,795,-6,3),(199,-41,770,785,-6,0)],1.6)
        # Cover rests on two steel clamp blocks and a narrow impact liner.
        folded('Isolation lining','rubber',[
            (91,-44,817,906,10,0),(96,-59,799,915,10,4),
            (114,-75,771,938,4,15),(175,-75,773,920,-4,15),
            (198,-52,817,896,-10,4),(198,-31,834,893,-10,0)],1.25)
        for x in (123,168):
            cheek('Skid standoff','steel',x-6,x+6,
                  [(-89,752),(-88,775),(-54,787),(-49,740),
                   (-67,720),(-86,734)],1.5)
        # The narrow side hatch shows a real inset with metal vanes.
        eye('Pressure test hatch','graphite',212,218,
            [(-49,911),(-43,916),(-13,904),(-9,899),
             (-9,888),(-15,883),(-44,895),(-49,900)],
            [(-45,908),(-41,910),(-16,900),(-14,897),
             (-14,890),(-18,889),(-41,898),(-45,901)],.85)
        cheek('Hatch liner','black',212.5,213.6,
              [(-46,910),(-41,913),(-12,900),(-12,887),(-18,886),(-47,899)],.32)
        for i in range(3):
            y=-41+i*9
            z=904-i*3.7
            cheek('Flush return vanes','steel',213.4,216.5,
                  [(y-1,z-6),(y+1,z-6),(y+4,z+5),(y+2,z+5)],.45)
        stud('Brow pin',213,-46,921,3.2)
        stud('Brow pin',213,-17,880,3.2)
        # Replaceable rubber retention belt, clipped onto the side of the web
        # and tensioned by a stamped toggle on the front.
        folded('Retention belt','rubber',[
            (81,-33,818,839,5,0),(81,-58,818,839,5,2),
            (107,-89,818,839,2,5),(183,-89,818,839,-2,5),
            (214,-58,818,839,-5,2),(214,-29,821,842,-5,0)],.88)
        for lo,hi in ((80,121),(176,215)):
            cheek('Belt foot','graphite',lo,hi,
                  [(-46,817),(-30,817),(-22,825),(-22,840),(-41,840)],1.35)
        stud('Clip pivot',215,-27,831,4.1)
        normal=(0,-.996815,.079745)
        tilt=(.07983,0,0)
        box(b,'Tensioner base','steel',p(163,-93,828),(.038,.008,.029),.0019,tilt)
        box(b,'Keeper','black',p(163,-97,827.7),(.030,.003,.020),.001,tilt)
        box(b,'Overcentre release','lime' if s>0 else 'alloy',
            p(166,-100,827.5),(.025,.005,.013),.0011,tilt)
        pin('Latch pivot','graphite',148,179,-99,837,2.55,.45)
        for x,z in ((114,938),(173,927),(121,757),(172,768)):
            y=(-80 if z>900 else -84)+rake*(z-860)
            bolt(b,'Plate screw',p(x,y,z),normal,.0033)
        if s>0:
            mark(b,'Service index','HP-2',p(144,-74.54,929),normal,.014)

