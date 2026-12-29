"""Field YF — split knee cartridge. Dimensions below in millimetres, X outboard."""
def build():
    import math
    for s in (-1, 1):
        b = side('shin', s)
        def p(x,y=0,z=0):
            return (s*(153+x)*.001, (-43+y)*.001, (577+z)*.001)
        def bush(name,mat,a,c,r,ri,bevel=.45,seg=56):
            tube(b,name,mat,p(a),p(c),r*.001,ri*.001,bevel*.001,seg)
        def cheek(name,mat,a,c,outline,bevel=.65):
            lo,hi=sorted((p(a)[0],p(c)[0]))
            plate(b,name,mat,[p(0,y,z)[1:] for y,z in outline],'X',lo,hi,bevel*.001)
        def fascia(name,mat,a,c,outline,bevel=.65):
            plate(b,name,mat,[(s*(153+x)*.001,(577+z)*.001) for x,z in outline],
                  'Y',p(0,a)[1],p(0,c)[1],bevel*.001)
        def polar(r,t):
            return (r*math.cos(math.radians(t)),r*math.sin(math.radians(t)))

        # Thigh sockets occupy X +/-[23,44] with a 45.4 radius bore.
        # The smaller middle seat enters the 40-wide shin neck by 2 mm.
        bush('Trunnion barrel','graphite',-51,51,37.9,33.5,.55)
        bush('Output land','steel',-21,21,41,37.8,.8)
        bush('Bored pull stud','graphite',-58,62,14.5,8.5,.55,40)
        for j in (-1,1):
            bush('Needle race','steel',j*22.8,j*44.3,45,37.85,.43)
            bush('Thrust seal','rubber',j*44.3,j*48.9,44,37.85,.42)
            bush('Oil excluder','black',j*21,j*22.8,43.6,37.85,.25)
            # Recessed spiders, aligned on both sides. Open windows are through holes.
            end=59.5 if j==1 else 56.5
            bush('Torque flange','graphite',j*48.9,j*end,47.5,33.2,.85)
            bush('Draw collar','steel',j*48,j*(end+1),17.7,14.4,.48,40)
            bush('Witness lip','alloy',j*(end-.1),j*(end+1),35.1,33.3,.22)
            for k in range(5):
                t=9+72*k
                outline=[polar(r,t+a) for r,a in (
                    (16.9,-18),(27,-5),(34.4,-4),(34.4,17),
                    (31.5,17),(23.5,12),(17,17))]
                cheek('Swept drive web','steel',j*51.2,j*(end-1.45),outline,.65)
            for t in ((9,81,297) if j==1 else (9,153,297)):
                bolt(b,'Flange lock',p(j*end,*polar(40.8,t)),(j*s,0,0),.0031)

        # Front-only open guard. Outboard clevis wraps over the top; the inboard
        # shoe takes load from below. The 52 mm fork rings run inside the rails.
        cheek('Outboard rising link','navy',49,57.8,[
            (-61.3,13),(-60,21),(-36,49),(-25,54),(-7,52),
            (1,46),(-19,39),(-33,28),(-43,14),(-47,-4),
            (-53,-8),(-54,9)],1.15)
        cheek('Outboard knee stay','steel',49,56.3,[
            (-60,-9),(-58,-23),(-40,-40),(-23,-45),(-18,-39),
            (-34,-30),(-43,-16),(-46,-7),(-52,-6),(-55,-11)],.9)
        cheek('Inboard shoe','graphite',-55.5,-49,[
            (-61,5),(-58,16),(-38,35),(-27,36),(-40,18),
            (-46,3),(-46,-11),(-36,-28),(-14,-43),(-8,-48),
            (-21,-51),(-38,-45),(-56,-31),(-60,-21)],1.05)

        # Tapered C-channel bump rails with broken leading edges and a real slot.
        def rail(name,mat,stations):
            rings=[]
            for x,y,z,w in stations:
                rings.append([p(x,y+dy,z+dz) for dy,dz in (
                    (0,w-2),(2,w),(7,w),(8,w-1),(8,3),
                    (5.5,2),(5.5,-2),(8,-3),(8,-w+1),
                    (7,-w),(2,-w),(0,-w+2))])
            loft(b,name,mat,rings,.00055)
        rail('Upper impact runner','navy',[
            (-54,-60.5,7,7),(-42,-62,8,8),(-14,-62.8,9,8),
            (13,-62.8,14,9),(40,-61.8,14,9),(56,-60,13,8)])
        rail('Lower impact runner','graphite',[
            (-54,-58,-20,7.5),(-43,-60,-20,7.5),(-11,-60.5,-18,6.5),
            (14,-61.5,-12,6.5),(39,-61.6,-12,7),(54,-60.6,-14,8)])
        fascia('Release saddle','rubber',-64.3,-59,[
            (16,-17),(28,-17),(38,5),(38,18),(34,21),(22,21),(16,8)],.8)
        fascia('Service catch','lime',-65.9,-64,[
            (18,-13),(25,-13),(35,6),(35,13),(32,15),(24,15),(18,4)],.85)
        fascia('Catch recess','graphite',-66.25,-65.75,[
            (21,-9),(24,-9),(29,1),(26,1)],.24)
        bolt(b,'Release pivot',p(28,-65.9,8),(0,-1,0),.00325)
        bolt(b,'Upper runner seat',p(-46,-61.65,7.7),(0,-1,0),.00335)
        bolt(b,'Lower runner seat',p(-46,-59.45,-20),(0,-1,0),.00315)

        # External bolt-on skid protects one quadrant of the index wheel only.
        cheek('Fork edge skid','steel',57.6,62.5,[
            (-57,14),(-54,22),(-34,45),(-24,49),(-15,49),
            (-13,45),(-29,39),(-45,21),(-49,12)],.75)
        for y,z in ((-52,18),(-28,44)):
            bolt(b,'Wear shoe pin',p(62.5,y,z),(s,0,0),.0028)

