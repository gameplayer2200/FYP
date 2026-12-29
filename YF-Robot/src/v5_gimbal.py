"""Movable front and rear seal over the roll socket. Dimensions in fitted mm."""
def build():
    b='waist'
    # A sweep centred on the swivel hides the pin without obstructing the reel.
    # Both ends finish high beneath the side pressings. The lower resilient lip
    # is curved in two axes, lifting out of the way of the fixed lateral webs.
    for j in (-1,1):
        front=[(0,1161,81,1191,67),(26,1162,79.5,1192,66),
              (46,1165,76.5,1193,64),(59,1168,71,1197,64),
              (79,1179,66,1203,67),(93,1187,58,1207,66),
              (109,1192,47,1208,59),(122,1200,31,1216,39)]
        rear=[(0,1154,70,1201,65),(27,1154,69,1201,67),
              (44,1159,68,1204,69),(58,1164,65,1206,71),
              (74,1170,60,1208,72),(96,1184,51,1211,67),
              (110,1193,42,1212,60),(123,1196,27,1219,33)]
        dims=front if j<0 else rear
        stations=[(-x,z,d,h,t) for x,z,d,h,t in dims[:0:-1]]+dims
        def contour(x,z,d,h,t):
            def q(k,g):
                return (x*.001,j*(d*(1-k)+t*k+g)*.001,(z+(h-z)*k)*.001)
            return [q(0,-1.5),q(.09,0),q(.24,.9),q(.34,0),q(.4,-2),
                q(.54,-1.5),q(.67,.8),q(.88,1.1),q(1,-1),q(1,-18),
                q(.73,-21),q(.47,-16),q(.24,-13),q(.06,-10),q(0,-7)]
        loft(b,'Gimbal shield','graphite',[contour(*c) for c in stations],.0008)
        # A single tightly fitted crimp rising at each end of the moving seal.
        def roll(x,z,d,h,t):
            def q(k,g):
                return (x*.001,j*(d*(1-k)+t*k+g)*.001,(z+(h-z)*k)*.001)
            return [q(k,g) for k,g in [(.09,-2),(.07,.3),(.09,1.45),(.14,2.15),
                (.2,1.95),(.23,.95),(.24,-1.3)]]
        loft(b,'Lip batten','steel',[roll(*c) for c in stations[1:-1]],.00042)

