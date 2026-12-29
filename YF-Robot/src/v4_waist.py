"""Revision 04. Three-piece abdominal harness, in fitted axis coordinates (mm).
A central flexible gaiter and a pair of nested folded shrouds keep the ram visible.
"""
def build():
    b='waist'
    def p(x,y,z):
        return (x*.001,y*.001,z*.001)
    # Radial bellows seal over the old pivot stem. Raked front lip clears the
    # bronze spherical cup at maximum lean, with more coverage on each side.
    def annular(name,material,rows,bev):
        seg=52
        v=[]
        for z,a,r,rake in rows:
            for j in range(seg):
                t=j*2*pi/seg
                v.append(p(a*cos(t),r*sin(t),z+rake*max(0.,-sin(t))**1.8))
        F=[]
        for j in range(len(rows)):
            for i in range(seg):
                u=j*seg;v2=(j+1)%len(rows)*seg
                F.append((u+i,u+(i+1)%seg,v2+(i+1)%seg,v2+i))
        mesh(b,name,material,v,F,bev*.001)
    annular('Floating waist seal','rubber',
        [(1163,72,53,9),(1166,80,57,9),(1170,83,57,8),(1172,80,54,8),
         (1176,91,61,8),(1181,98,65,6),(1183,93,62,6),
         (1188,106,69,4),(1193,110,73,2),(1201,96,59,0),
         (1203,48,36,0),(1176,38,34,0),(1163,38,35,9)],.52)
    annular('Boot crimp','steel',[(1175.9,90,60.4,8),(1177,94.0,63,7.8),
         (1180,98.7,65.8,6.45),(1181.8,96.6,64.2,6.2),(1180,93.3,61.9,6),
         (1176,86.8,58.4,7.8)],.36)
    # Flexible under-shell and a rising side frame. The front cut sweeps out
    # from the damper foot to the main load-bearing ribs of the chest.
    for s in (-1,1):
        def q(x,y,z):return p(s*x,y,z)
        # z, outer flank, open side, fore extent, aft extent, sweep
        rows=[(1189,105,38,65,50,4),(1203,133,52,79,61,7),
              (1223,150,58,91,75,9),(1254,153,74,97,82,14),
              (1291,164,79,100,91,13),(1326,171,70,96,84,10),
              (1347,155,91,78,64,5)]
        def layer(z,w,inside,front,rear,d):
            return [q(x,y,z) for x,y in [
            (inside+2,-front+7),(inside+12,-front),(w-34,-front+6),
            (w-10,-front+30),(w,-front+48),(w-3,rear-27),
            (w-22,rear),(w-46,rear+2),(min(w-52,max(inside,78)),rear-8),
            (min(w-48,max(inside+4,79)),rear-18),(w-35,rear-14),(w-17,rear-35),
            (w-14,-front+52),(w-19,-front+39),(w-42,-front+19),
            (inside+11,-front+13),(inside+3,-front+18)]]
        # The rising inner liner is offset below the compound outer plate.
        loft(b,'Lumbar side carrier','graphite',[layer(*row) for row in rows],.0016)
        # Transverse brackets are kept behind the twin feed hoses.
        for z,x0,x1,y,r in [(1212,68,135,26,11.8),(1300,99,151,22,13.8)]:
            rod(b,'Flank bridge','steel',q(x0,y,z),q(x1,y,z),r*.001,.001,seg=16)
        # Bent front wrap split into a lower half shoe and a larger upper half.
        # Unlike the central cage, the returns are external, with a deep diagonal seam.
        def wrap(z,w,f,m,y,rise):
            # Each folded side has an independent chamfer, with squared end returns.
            return [q(x,d,z+h*rise) for x,d,h in [
               (m,-f+2,0),(m+11,-f,0),(w-44,-f+4,.13),
               (w-21,-f+18,.35),(w-4,-f+40,.61),
               (w,-f+55,.8),(w-2,y,1),(w-10,y+12,1),
               (w-20,y+15,1),(w-22,y+5,1),
               (w-14,y-6,.96),(w-12,-f+58,.76),(w-17,-f+45,.61),
               (w-31,-f+28,.35),(w-49,-f+17,.16),
               (m+9,-f+13,0),(m,-f+9,0)]]
        lower=[(1196,125,80,48,18,6),(1208,148,90,56,38,9),
               (1224,158,98,64,57,11),(1247,160,106,79,61,8)]
        loft(b,'Lower oblique spar','navy',[wrap(*row) for row in lower],.00145)
        upper=[(1253,160,106,81,61,8),(1266,164,108,84,64,8),
               (1307,176,109,74,70,3),(1326,178,104,66,65,-1),
               (1342,168,91,78,57,-3),(1350,154,78,93,40,-3)]
        loft(b,'Side rib pressing','blue',[wrap(*row) for row in upper],.00205)
        # Broad support sweep across the back, cradling the central spine.
        def return_lip(z,a,c,y,f):
            return [q(x,d,z) for x,d in [(a,y-10),(a+13,y+2),(c-22,y-5),
               (c-5,y-22),(c,f),(c-9,f-2),(c-17,y-29),(c-26,y-19),(a+12,y-11),(a,y-20)]]
        loft(b,'Lumbar trailing wing','navy',[return_lip(*r) for r in
            [(1203,64,117,69,26),(1224,70,140,87,39),
             (1298,76,158,100,53),(1324,68,155,93,50),
             (1344,79,130,75,35)]],.0013)
        # The leading resilient rub strip wraps a bright wear land around the inner
        # edge and is backed by a tapering foot instead of floating on the skin.
        def slat(z,x,d,w,h):
            return [q(x+u,-d+y,z) for u,y in [(0,2),(3,0),(w,1.5),(w+1.2,h-2),
                     (w-.7,h),(0,h)]]
        loft(b,'Pneumatic recess','rubber',[slat(*r) for r in
          [(1261,90,108.7,11,7),(1269,89,110.5,14,8),(1309,77,111.6,14,8),
           (1323,74,108.7,12,8),(1333,77,102.3,7,8)]],.0007)
        loft(b,'Waist wear key','alloy',[slat(*r) for r in
          [(1269,92,111.45,6.7,2.9),(1273,91,112.35,7.9,3.6),
           (1307,80,113.25,7.9,3.6),(1319,77.5,111.15,6.7,3.7)]],.0005)
        # One latch on the front lip, paired with a recessed pin. Visible,
        # mechanically seated and independent of the open damper in the middle.
        bolt(b,'Spar toe pin',q(87,-98.,1228),(s*.065,-.972,-.223),.0048)
        # Side-face bay cut with a dark rubber gasket and a flush access cap.
        def plaque(name,m,offset,points,e):
            def v(y,z,r):
                # Near-ruled surface in the central flank of the pressing.
                return q(163.6+.277*(z-1266)-.018*(y+50)+r,y,z)
            loft(b,name,m,[[v(y,z,r) for y,z in points] for r in offset],e*.001)
        plaque('Flank inspection seal','rubber',(-6,1.7),[(-46,1279),(-38,1271),(29,1274),(44,1285),(38,1308),(23,1315),(-34,1310),(-45,1302)],.89)
        plaque('Flank inspection door','navy',(1.3,4.3),[(-42,1281),(-34,1275),(26,1278),(39,1287),(34,1304),(20,1310),(-32,1306),(-41,1300)],.8)
        for y,z in [(-32,1287),(26,1296)]:
            x=167.9+.277*(z-1266)-.018*(y+50)
            bolt(b,'Inspection fastener',q(x,y,z),(s,.018,-.277),.00345)
        # Ribs below and behind the inspection panel are part of the return frame.
        rod(b,'Rear spring seat','graphite',q(72,48,1220),q(128,52,1220),.009,.0008,seg=12)

    # Inboard thrust blocks close the sliver between each outrigger and the ball cup.
    # Behind the forward cap screws. The radius of the rotating core stays clear.
    for s in (-1,1):
        def edge(z,i,o,f,r,t):
            return [p(s*x,y,z) for x,y in [(i+t,f),(o-t,f),(o,f+t),(o,r-t),
                (o-t,r),(i+t,r),(i,r-t),(i,f+t)]]
        loft('hips','Thrust block','graphite',[edge(*r) for r in
                [(1125,55,84,-27,26,6),(1136,56,86,-28,27,7),
                (1145,59,91,-24,22,8),(1150,61,97,-18,18,7),
                (1155,72,96,-12,12,5)]],.0011)

