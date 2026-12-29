"""Upper pivot forks and the paired trailing half-rings of the knee, post-fit mm."""
def build():
    for s in (-1,1):
        def p(x,y,z):return (x*s*.001,y*.001,z*.001)
        b='chest'
        # Forked end casting on the moving chest link. The leading corners
        # sweep back to accommodate the front of the waist at full flexion.
        def bracket(z,i,o,fore,aft,k):
            return [p(x,y,z) for x,y in [
                (i+k,fore),(o-k,fore),(o,fore+k),(o,aft-k),
                (o-k,aft),(i+k,aft),(i,aft-k),(i,fore+k)]]
        loft(b,'Pitch fork','graphite',[bracket(*r) for r in [
            (1358,94,115,-15,20,5),(1362,93,121,-26,25,7),
            (1377,92,131,-40,38,10),(1392,89,149,-55,57,14),
            (1403,80,157,-63,64,17)]],.0016)
        # Annular cover protects the existing pivot end and leaves its centre readable.
        rod(b,'Pitch spindle','steel',p(87,0,1377),p(134,0,1377),.0142,.00095,seg=36)
        tube(b,'Yoke collar','navy',p(113,0,1377),p(135,0,1377),.0197,.0135,.00112,seg=40)
        bolt(b,'Pitch thrust pin',p(134,0,1377),(s,0,0),.0072)
        def scarf(facing):
            rows=[(1362,99,117,26,25),(1374,104,125,38,36),
                  (1394,112,145,59,60),(1404,114,150,65,67)]
            def blade(z,i,o,d0,d1):
                d=(d0 if facing<0 else d1)
                return [p(x,facing*y,z) for x,y in
                        [(i,d),(i+3,d+3.5),(o-4,d+3.5),(o,d-2),(o-3,d-9),(i+2,d-10)]]
            loft(b,'Diagonal yoke shoe','navy',[blade(*r) for r in rows],.0011)
        for j in (-1,1):scarf(j)
        b=side('thigh',s)
        for j in (-1,1):
            # The inner flange rides over the stationary knee bush. Its arc
            # sweeps up behind the slotted cheek, keeping the popliteal space open.
            def q(x,y,z):return p(153+x*j,y,z)
            arc=[]
            for deg in (15,20,30,40,50,60,70,80,92):
                ang=radians(deg)
                r=52.9+8.8*min(1.,(deg-15)/34.)
                arc.append([q(x,-43+rr*cos(ang),577+rr*sin(ang))
                            for x,rr in [(25,49.9),(42.8,49.9),(42.8,r-1.7),
                                      (41.1,r),(27.1,r),(25,r-1.7)]])
            loft(b,'Heel of bearing fork','graphite',arc,.00064)
            def fork(z,i,o,fore,aft,k):
                return [q(x,y,z) for x,y in [
                    (i+k,fore),(o-k,fore),(o,fore+k),(o,aft-k),
                    (o-k,aft),(i+k,aft),(i,aft-k),(i,fore+k)]]
            loft(b,'Swept rear web','navy',[fork(*r) for r in [
                (618,26,42,-23,-12,3),(625,24,43,-36,-13,4),
                (632,24,49,-46,-12,5),(639,24,57,-49,-11,6),
                (646,25,65,-43,-9,7),(660,27,67,-33,-4,6),
                (678,27,61,-31,1,5),(690,29,56,-33,4,6),
                (705,30,49,-31,3,6),(714,32,45,-27,0,5)]],.00105)
            # The flange widens towards the bearing, the top die-fin meets the bracket.
            loft(b,'Backbone fillet','steel',[fork(*r) for r in [
                (629,34,44,-20,-12,2),(645,38,53,-16,-7,2.2),
                (661,39,53,-9,-2,2),(679,38,50,-6,3,2),
                (692,37,46,-4,4.9,1.8)]],.00071)

