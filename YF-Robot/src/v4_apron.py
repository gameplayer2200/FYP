"""Sliding femur cowl in final fit coordinates. One chromed leading edge per leg."""
def build():
    for s in (-1,1):
        b=side('thigh',s)
        def q(x,y,z):return (s*(153+x)*.001,y*.001,z*.001)
        # The upper edge follows the rising cut of the existing skid. Each section
        # is taken from one fold to the next rather than fitting a box around the leg.
        # x at foot, x at shoulder, lower z, upper z, lower y, upper y
        stations=[(-53,-69,657,716,-75,-78),(-49,-65,650,714,-84,-88),
                  (-36,-47,639,703,-105,-109),(-26,-30,634,699,-111,-111),
                  (-10,-12,634,704,-113,-111),(14,14,638,711,-111,-109),
                  (31,38,644,735,-106,-107),(45,57,651,743,-88,-87),(51,61,664,741,-76,-78)]
        def shell(a,c,z,k,y,h):
            def pt(t,d):return q(a+(c-a)*t,y+(h-y)*t+d,z+(k-z)*t)
            return [pt(.0,1.8),pt(.04,0),pt(.37,-2.7),pt(.92,-1.4),pt(1,0),
                pt(1,8),pt(.9,9),pt(.34,7.5),pt(0,9.4)]
        loft(b,'Femoral shingle','navy',[shell(*row) for row in stations],.0015)
        # A dark compliant support visible through the seam.
        loft(b,'Skid underlap','rubber',[[q(x,y+d,z+h) for d,h in
              [(7,-8),(7,9),(11,15),(18,12),(18,-11),(10,-14)]]
              for x,y,z in [(-59,-92,713),(-45,-107,706),(-30,-109,703),
              (-8,-109,710),(14,-107,717),(33,-106,735),(50,-90,741)]],.0008)
        for j in (-1,1):
            # Folded terminals bear directly on the new journal supports.
            def foot(x,y,z):
                return [q(j*x+u*j,y+d,z) for u,d in
                  [(-8,0),(0,0),(5,6),(5,16),(2,20),(-7,20),(-9,17),(-9,4)]]
            loft(b,'Cowl foot','graphite',[foot(*r) for r in
                 [(51,-89,662),(56,-89,677),(60,-91,702),(59,-87,714)]],.00094)
        # One thin replaceable bright slip at the shingle's front wear edge.
        def hem(a,c,z,k,y,h):
            def point(f,d):return q(a+(c-a)*f,y+(h-y)*f+d,z+(k-z)*f)
            return [point(t,d) for t,d in [(.087,1),(.084,-1.25),(.11,-2.86),
                    (.16,-3.2),(.176,-2.2),(.175,.5)]]
        loft(b,'Cowl wear lip','steel',[hem(*r) for r in stations[2:7]],.00044)
        for a,y,z in [(-31,-111.8,684),(24,-110.5,699)]:
            bolt(b,'Cowl retainer',q(a,y,z),(s*(-.136 if a<0 else .137),-.99,.01),.00345)

