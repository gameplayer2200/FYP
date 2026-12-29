"""YF survey chassis / load frame, split outriggers and recovery reel."""


def build():
    import math

    b = 'hips'
    # Dimensions in mm. h is measured above the pitch trunnions.
    def pt(x, y, h):
        return x * .001, y * .001, (1048 + h) * .001

    def casting(name, mat, stations, radius):
        # x, front, rear, bottom, top, corner flat
        rings = []
        for x, f, r, d, u, c in stations:
            rings.append([pt(x, y, h) for y, h in (
                (f, d+c), (f, u-c), (f+c, u), (r-c, u),
                (r, u-c), (r, d+c), (r-c, d), (f+c, d))])
        loft(b, name, mat, rings, radius * .001)

    def face(name, mat, points, y0, y1, radius):
        plate(b, name, mat, [(x*.001, (1048+h)*.001) for x, h in points],
              'Y', y0*.001, y1*.001, radius*.001)

    def ring(name, mat, a, c, ro, ri, radius=.65):
        tube(b, name, mat, pt(*a), pt(*c), ro*.001, ri*.001,
             radius*.001, seg=48)

    def axle(name, mat, a, c, r, bevel=.85, seg=40):
        rod(b, name, mat, pt(*a), pt(*c), r*.001, bevel*.001, seg=seg)

    def stud(name, xyz, normal, r=3.5):
        bolt(b, name, pt(*xyz), normal, r*.001)

    # The through casting carries the ball race and reel.  Its cheeks have
    # no low apron across the gap between the moving femur heads.
    casting('Recovery cradle', 'graphite', [
        (-96, -32, 34, -26, 36, 12),
        (-76, -49, 51, -33, 57, 19),
        (-51, -47, 61, -36, 56, 16),
        (-38, -44, 62, -35, 56, 12),
        ( 38, -44, 62, -35, 56, 12),
        ( 51, -47, 61, -36, 56, 16),
        ( 76, -49, 51, -33, 57, 19),
        ( 96, -32, 34, -26, 36, 12)], 2.5)
    # The equator of the 51.8 mm hemisphere pivots about h=82. The pocket
    # floor sits 25 mm below it. Even a combined 24 deg tilt sweeps only
    # 21.1 mm down. The exposed inner lip is above the widest latitude.
    axle('Bearing floor', 'graphite', (0,0,46), (0,0,57), 65, 1.3, 64)
    ring('Ball thrust pan', 'steel', (0,0,54), (0,0,82), 71, 53, 1.65)
    ring('Split preload seat', 'graphite', (0,0,81), (0,0,92), 68, 53, 1)
    ring('Seat witness', 'alloy', (0,0,90), (0,0,94), 69, 53, .7)
    ring('Seat dust wiper', 'rubber', (0,0,93), (0,0,99), 65, 52, 1)

    # Copper-jacketed recovery line. A single helix laid between the cheeks,
    # with the last turn going tangentially down to the keeper.
    axle('Recovery spindle', 'steel', (-48,-70,12), (48,-70,12), 12)
    axle('Reel barrel', 'graphite', (-25,-70,12), (25,-70,12), 16.9)
    for s in (-1, 1):
        axle('Reel flange', 'steel', (23*s,-70,12), (27*s,-70,12), 24, 1)
        axle('Reel brake', 'black', (27*s,-70,12), (33*s,-70,12), 21, .7)
        ring('Reel stop', 'alloy', (30*s,-70,12), (34*s,-70,12), 21.5, 16, .55)
    turns = 10
    winding = []
    for j in range(turns*24 + 1):
        t = j / (turns*24)
        a = t * turns * math.tau + math.pi
        winding.append([pt(-20.25 + 40.5*t + 1.92*math.sin(v*math.tau/10),
                           -70 + (18.65+1.92*math.cos(v*math.tau/10))*math.cos(a),
                             12 + (18.65+1.92*math.cos(v*math.tau/10))*math.sin(a))
                        for v in range(10)])
    loft(b, 'Wound line', 'copper', winding)
    cable(b, 'Reel leader', 'copper',
          [pt(20.25,-88.65,12), pt(20,-89,6), pt(18,-92,-4), pt(18,-96,-12)], .00192)

    # Two offset mounting cheeks form a real window, open front to back.
    # The throat is narrow below the roller to clear a deep squat.
    for s in (-1, 1):
        casting('Gearbox wing', 'graphite', [
            (s*32, -96, -33, -20, 57, 8),
            (s*44, -97, -34, -23, 57, 10),
            (s*57, -84, -31, -18, 59, 9),
            (s*70, -61, -29,  -7, 50, 9),
            (s*84, -50, -18,   4, 38, 8)], 1.8)
        casting('Guard return', 'navy', [
            (s*51, -91, -71,  -9, 44, 6),
            (s*64, -75, -56,  -4, 51, 6),
            (s*78, -59, -42,   9, 48, 6),
            (s*88, -51, -35,  20, 41, 5)], 1.4)
        casting('Outer sill', 'steel', [
            (s*47, -84, -39, -30, -16, 4),
            (s*55, -73, -35, -27, -12, 4),
            (s*71, -53, -31, -16,  -4, 4)], 1)
    casting('Crosshead liner', 'black', [
        (-63,-77,-44,37,62,5), (-43,-100,-54,36,65,6),
        ( 43,-100,-54,36,65,6), (63,-77,-44,37,62,5)], 1.3)
    casting('Stepped impact brow', 'blue', [
        (-77,-58,-29,41,59,5), (-61,-82,-42,43,69,7),
        (-45,-101,-54,39,72,7), (-28,-105,-54,39,72,7),
        (-19,-105,-54,39,65,6), (24,-105,-54,39,65,6),
        (32,-104,-54,39,71,7), (46,-101,-49,39,71,7),
        (62,-79,-41,42,66,7), (77,-58,-29,41,59,5)], 1.55)
    mark(b, 'Recovery legend', 'TOW', pt(1,-105.25,52), (0,-1,0), .010)
    for x in (-33, 34):
        stud('Brow bolt', (x,-104.3,53), (0,-1,0), 3.2)
    casting('Roller sill', 'navy', [
        (-48,-87,-39,-28,-11,5),(-34,-101,-38,-32,-10,5),
        ( 32,-101,-38,-32,-10,5),(48,-87,-39,-28,-11,5)], 1.7)
    axle('Fairlead roller', 'alloy', (-31,-101,-10), (31,-101,-10), 5.3, .65)
    for s in (-1,1):
        axle('Fairlead shoe', 'graphite', (s*28,-101,-10), (s*36,-101,-10), 8, .8)
    face('Sill tread', 'steel', [(-25,-17),(24,-17),(19,-27),(-20,-27)], -104,-99, 1)

    # Inboard release switch on one cheek, drive dog and keyed socket opposite.
    face('Drive jaw', 'blue', [(-54,21),(-48,38),(-32,38),(-32,-17),
                               (-42,-20),(-54,-4)], -100,-81, 1.8)
    ring('Drive dog', 'steel', (-43,-98,14),(-43,-104,14),10.8,7.5)
    axle('Drive shade', 'black', (-43,-99.5,14),(-43,-101.3,14),7.7,.4)
    axle('Dog key', 'alloy', (-43,-100.6,14),(-43,-104,14),4.7,.4,6)
    face('Clutch guide', 'steel', [(32,39),(47,39),(52,29),(52,-4),
                                   (44,-18),(32,-18)], -100,-82, 1.4)
    face('Clutch slot', 'black', [(35,32),(45,32),(47,26),(47,-3),
                                  (43,-10),(35,-10)], -102,-99,.8)
    face('Reel clutch', 'lime', [(34,30),(46,30),(49,23),(48,8),
                                  (44,-6),(37,-6),(38,10),(34,17)], -109,-101,1.6)
    stud('Clutch hinge', (41,-109,21),(0,-1,0),3.5)

    # Rear access: exposed hydraulic fittings, cut-back carrier and a pair of
    # short flexible lines. The crank assemblies remain accessible from below.
    face('Rear cover seal', 'rubber',
         [(-55,39),(-40,57),(40,57),(55,39),(48,-13),(31,-27),(-31,-27),(-48,-13)],
         54,65, 1.65)
    face('Rear pump cover', 'navy',
         [(-49,37),(-35,53),(35,53),(49,37),(43,-9),(30,-22),(-30,-22),(-43,-9)],
         62,72, 1.7)
    face('Pump bridge', 'blue', [(-38,36),(-29,46),(31,46),(38,36),
                                 (33,21),(19,21),(13,27),(-33,27)], 71,78, 1.3)
    for h in (-9,-1,7):
        face('Cooling lip', 'steel', [(-18,h),(17,h),(21,h+3),(-16,h+3)], 71,75, .6)
    for s in (-1, 1):
        stud('Cover anchor', (s*27,78,36),(0,1,0),3.5)
        axle('Pressure coupling', 'steel', (s*32,70,6),(s*32,78,6),8.6,.85,6)
        hose(b, 'Return hose', 'red' if s>0 else 'rubber',
             [pt(s*x,y,h) for x,y,h in [(32,77,6),(32,86,6),(42,92,6),
                                        (63,87,12),(82,73,19),(87,53,22)]], .0046)

        def endplate(name, mat, yz, lo, hi, edge):
            plate(b, name, mat, [(y*.001,(1048+h)*.001) for y,h in yz],
                  'X', min(s*lo,s*hi)*.001, max(s*lo,s*hi)*.001, edge*.001)

        # The hollow stationary trunnion spans a 74 mm clear slot between two
        # lip seals. The thigh carries the rotating 92.8 mm bore sleeve.
        ring('Trunnion', 'steel', (s*87,0,0),(s*186,0,0),46,29,1.2)
        ring('Inboard carrier', 'graphite', (s*77,0,0),(s*99,0,0),62,41,1.65)
        ring('Inside labyrinth', 'rubber', (s*98,0,0),(s*102,0,0),59,45,.8)
        ring('Outside labyrinth', 'rubber', (s*176,0,0),(s*181,0,0),59,45,.8)
        ring('Thrust disc', 'steel', (s*179,0,0),(s*186,0,0),61,39,1.1)
        # The load bridge is biased toward the rear to leave a 130 degree
        # forward pitch arc. It spans the rotating sleeve without resting on it.
        casting('Upper saddle', 'graphite', [
            (s*55, -38,44,46,74,8), (s*75,-34,43,38,73,9),
            (s*96, -25,38,35,72,8), (s*101,-16,36,57,72,5),
            (s*111,-8,32,59,71,4), (s*164,-8,30,59,71,4),
            (s*177,-10,32,58,71,4), (s*182,-12,35,47,71,6),
            (s*193,-12,31,44,64,6)], 1.1)
        casting('Outrigger guard', 'blue', [
            (s*59,-42,34,58,75,5), (s*80,-43,37,56,79,6),
            (s*96,-35,35,57,81,5), (s*107,-17,32,62,81,5),
            (s*128,-14,30,63,79,4), (s*137,-12,28,64,74,3),
            (s*160,-12,28,64,74,3), (s*168,-13,30,63,79,4),
            (s*184,-17,33,59,78,5), (s*196,-20,29,52,66,4)], 1.4)
        stud('Bridge bolt', (s*86,4,79.8),(0,0,1),4)
        stud('Bridge bolt', (s*176,9,78.7),(0,0,1),4)
        endplate('Pressure lug','navy', [(-52,36),(-40,51),(-25,48),
                 (-20,33),(-39,-26),(-58,-18),(-66,-11),(-66,9)], 82,99,1.35)
        stud('Lug shoulder', (s*91,-66,-3),(0,-1,0),3.5)

        # A faceted fork, a recessed hex drive and separated heel guards give
        # the outboard face two true breaks rather than a stack of wheel rims.
        endplate('Fork casting', 'graphite', [(-62,-13),(-56,27),(-32,52),
                 (-13,64),(24,61),(51,34),(62,6),(53,-32),(18,-62),
                 (-15,-61),(-47,-40)], 182,194,2.15)
        endplate('Upper heel', 'navy', [(-60,-11),(-58,19),(-40,44),
                 (-19,63),(19,64),(46,46),(56,19),(34,17),(19,30),
                 (-11,31),(-33,8),(-39,-16)], 192,200,1.65)
        endplate('Fork shoe', 'blue', [(-12,58),(12,63),(39,47),
                 (56,22),(39,20),(21,35),(-14,39),(-28,30),
                 (-45,6),(-57,2),(-51,22),(-32,44)], 198,204,1.55)
        endplate('Return heel', 'steel', [(-41,-36),(-27,-23),
                 (-9,-33),(15,-31),(38,-11),(50,-13),(48,-28),(19,-56),
                 (-13,-57)], 192,199,1.5)
        ring('Socket seat', 'rubber', (s*193,0,0),(s*199,0,0),29,22,.85)
        ring('Service sleeve','alloy', (s*194,0,0),(s*201,0,0),22,17,.65)
        axle('Drive pocket','black', (s*193,0,0),(s*196,0,0),17.5,.8)
        axle('Emergency drive','steel', (s*195,0,0),(s*201,0,0),12,.9,6)
        stud('Drive retainer', (s*201,0,0),(s,0,0),5.4)
        for y,h in [(-34,29),(25,45)]:
            stud('Fork screw', (s*204,y,h),(s,0,0),3.6)
        for y,h in [(-13,-45),(26,-36)]:
            stud('Shoe screw', (s*199,y,h),(s,0,0),3.6)

