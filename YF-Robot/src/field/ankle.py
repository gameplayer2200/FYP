"""YF field instrument • ported, split-trunnion ankle.
All dimensions local mm. +X outboard, -Y forward, Z0 spindle centre.
"""
def build():
    from math import atan2, cos, sin, hypot, pi, ceil, radians
    for s in (-1, 1):
        foot, shin = side('foot', s), side('shin', s)

        def P(x, y, z):
            return (s * (158+x) * .001, y * .001, (137+z) * .001)

        def cheek(b, name, mat, x0, x1, path, bevel=.6):
            ends = sorted((P(x0,0,0)[0], P(x1,0,0)[0]))
            plate(b, name, mat, [P(0,y,z)[1:] for y,z in path],
                  'X', *ends, bevel*.001)

        def deck(b, name, mat, zlo, zhi, w, d, cut, bevel):
            points = [(-w,-d+cut),(-w+cut,-d),(w-cut,-d),(w,-d+cut),
                      (w,d-cut),(w-cut,d),(-w+cut,d),(-w,d-cut)]
            plate(b, name, mat, [P(x,y,0)[:2] for x,y in points], 'Z',
                  (137+zlo)*.001, (137+zhi)*.001, bevel*.001)

        def race(b, name, mat, a, h, outer, inner, bevel=.32):
            tube(b, name, mat, P(a,0,0), P(h,0,0), outer*.001,
                 inner*.001, bevel*.001, seg=48)

        def bored(b, name, mat, a, h, profile, r, bevel):
            # Normalise the outside contour and drill a coaxial through bore.
            # Keep long casting facets planar while sampling the bore finely.
            outer, inner = [], []
            for (y,z),(Y,Z) in zip(profile, profile[1:]+profile[:1]):
                da = atan2(y*Z-z*Y, y*Y+z*Z)
                count = max(1, ceil(abs(da) / radians(8)))
                for j in range(count):
                    t = j/count
                    u,v = y+t*(Y-y), z+t*(Z-z)
                    f = r / hypot(u,v)
                    outer.append((u,v))
                    inner.append((u*f,v*f))
            n = len(outer)
            verts = [P(x,y,z) for x in (a,h) for poly in (outer,inner)
                     for y,z in poly]
            faces = []
            for i in range(n):
                j = (i+1)%n
                faces += [(i,j,j+2*n,i+2*n), (i+3*n,j+3*n,j+n,i+n),
                          (i,i+n,j+n,j), (i+2*n,j+2*n,j+3*n,i+3*n)]
            mesh(b, name, mat, verts, faces, bevel*.001)

        # Plinth mates to the foot's flat seat at z = 88. A true gap runs
        # between the moving knuckle and deck, including at full dorsiflexion.
        deck(foot,'Compression pad','rubber',-49,-46,49,43,4,.65)
        deck(foot,'Forged foot rail','steel',-46,-41,53,45,4,.9)
        cheek(foot,'Front abutment','graphite',-34,34,
              [(-41,-41),(-35,-41),(-35,-38),(-38,-37),(-41,-38)],.55)
        cheek(foot,'Rear abutment','graphite',-34,34,
              [(35,-41),(41,-41),(41,-38),(38,-37),(35,-38)],.55)

        # Tibia casting and gimballed bearing. The top pad meets the shin
        # 60 x 38 interface. The keyed axle has a clear 15 mm service passage.
        rotor = [(29,0),(29,13),(24,25),(18,35),(-18,35),(-24,25),(-29,13)]
        rotor += [(29*cos(radians(k)),29*sin(radians(k)))
                  for k in range(180,360,12)]
        bored(shin,'Tibial eye','steel',-30,30,rotor,16.7,1.15)
        deck(shin,'Tibia clamp liner','rubber',35,37,30,19,3,.37)
        race(foot,'Hollow cross pin','graphite',-46.5,46.5,16.35,7.5,.46)
        # Short gaiter on front of the rolling element, below the shank.
        # Repeated folds have a mechanical stop and two steel end cheeks.
        cheek(shin,'Abrasion boot','rubber',-20,20,
              [(-28,-9),(-30,-5),(-30.5,12),(-26,24),(-22,26),(-23,19),
               (-27,9),(-27,-4)],.7)
        for yy,zz in [(-29.7,-4),(-30.2,2),(-30.3,8),(-29.5,14),(-27.5,20)]:
            box(shin,'Gaiter fold','graphite',P(0,yy,zz),
                (.037,.003,.0032),.00115)
        for q in (-1,1):
            cheek(shin,'Boot keeper','navy',q*20,q*26,
                  [(-27.8,-10),(-31,-6),(-31,13),(-26,26),(-21,30),
                   (-20.5,27),(-27,11),(-27,-6)],.75)
            race(shin,'Self lubricating sleeve','copper',q*30,q*32,23,16.65,.28)
            race(foot,'Thrust shim','graphite',q*32.25,q*34,22.6,16.55,.25)

        # One-piece axle forks with two load paths and negative space
        # between the landing feet. The bearing has a real machined recess.
        fork = [(32,-2),(32,10),(18,28),(-11,31),(-25,21),(-33,6),
                (-33,-6),(-42,-32),(-42,-41),(-23,-41),(-14,-32),
                (9,-31),(23,-41),(42,-41),(42,-32),(36,-19)]
        lid = [(30,-4),(30,9),(16,26),(-10,29),(-23,19),(-31,5),
               (-31,-5),(-26,-18),(-14,-28),(10,-27),(24,-18)]
        for q in (-1,1):
            start = 47 if q==1 else 46
            bored(foot,'Twin leg casting','graphite',q*34,q*start,fork,21.55,1.05)
            bored(foot,'Seal reveal','black',q*start,q*(start+1.35),lid,21.65,.25)
            bored(foot,'Access flange','blue' if q==1 else 'navy',
                  q*(start+1.35),q*(start+7.5),lid,21.8,.75)
            face = start+7.5
            # Lower ribs carry the clamp load straight down to both shoes.
            cheek(foot,'Toe buttress','steel',q*start,q*(start+4.5),
                  [(-41,-41),(-41,-33),(-34,-13),(-30,-20),
                   (-32,-27),(-27,-34),(-27,-41)],.82)
            cheek(foot,'Heel buttress','navy',q*start,q*(start+4.5),
                  [(25,-41),(40,-41),(40,-33),(32,-12),
                   (28,-20),(31,-28),(25,-35)],.85)
            race(foot,'Bearing outer cup','steel',q*34,q*46.5,21.45,16.45)
            race(foot,'Seated oil seal','rubber',q*46.5,q*(face-1.4),21.45,18.7,.4)
            race(foot,'Pin shoulder','copper',q*46.5,q*48.3,18.45,7.7,.3)
            race(foot,'Inner ferrule','alloy',q*48.3,q*50.1,10,7.65,.24)
            # Slotted locknut. Six real recesses leave the bronze seat
            # visible down in the socket without blocking the spindle.
            nut = [(r*cos(radians(deg+k)), r*sin(radians(deg+k)))
                   for deg in range(0,360,60)
                   for k,r in ((0,14.1),(11,14.1),(13,17.65),(30,17.65),
                               (43,17.65),(58,17.65))]
            bored(foot,'Six dog torque nut','steel',q*48.3,q*51.15,nut,10.3,.29)
            for y,z in ((-26,3),(12,22),(7,-24)):
                bolt(foot,'Cover screw',P(q*face,y,z),(q*s,0,0),.00255)

        # Outboard only: the safety catch enters the side of the counterbore.
        # Inboard face is flush for foot-to-foot passing clearance.
        cheek(foot,'Pawl spring','graphite',54.5,56,
              [(20,-8),(29,-8),(31,-5),(31,7),(22,7),(20,4)],.4)
        cheek(foot,'Nut lock','lime',56,59,
              [(17,-2),(21,-5),(29,-5),(29,5),(21,5),(17,2)],.5)
        bolt(foot,'Catch pivot',P(59,25,0),(s,0,0),.00225)

