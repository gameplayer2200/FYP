"""Hip to thigh transition. Hinge followers in fitted millimetres, rotating on the femur."""
def build():
    for s in (-1,1):
        b=side('thigh',s)
        def p(x,y,z):return (s*x*.001,y*.001,z*.001)
        # The crease of the lower rim runs parallel to the bevel on the intake cover.
        # Keep a dark witness between the two. Upper corners tuck into the free
        # section between the two stationary bearing lips.
        # x, lower y/z, upper y/z, longitudinal crown, wall thickness
        dies=[(73,-29,939,-33,963,1.6,7),(78,-50,947,-53,971,2,7),
             (91,-66,955,-65,980,3.1,7.4),(103,-76,960,-73,988,3,8.0),
             (110,-75,965,-65,1001,3.4,8.4),(120,-74,969,-60,1010,3.8,8.4),
             (151,-74,969,-62,1017,3,8.4),(161,-76,966,-66,1012,2.8,8.4),
             (172,-78,961,-75,992,2,8),(188,-79,953,-79,989,2,8),
             (210,-65,943,-74,991,2,7.6),(218,-58,941,-69,992,2,7.4),(224,-51,938,-62,989,2,7)]
        def panel(x,y,z,Y,Z,bow,d):
            def q(t,h):
                return p(x,y+(Y-y)*t-4*bow*t*(1-t)+h,z+(Z-z)*t)
            return [q(.0,1.6),q(.08,0),q(.4,0),q(.81,0),q(.95,.75),q(1,2.6),q(1,d-1.1),
                    q(.88,d),q(.5,d+.7),q(.11,d),q(0,d-.7)]
        loft(b,'Scalloped upper shingle','navy',[panel(*r) for r in dies],.00116)
        # Lower lip joint stops short of the outer trunnion. The upper tongue
        # bears on the load saddle in the unchanged journal slot.
        def gasket(x,y,z,Y,Z,bow,d):
            return [p(x,y+a,z+h) for a,h in
                    [(5,-9),(5,9),(9,11),(17,9),(20,0),(17,-10),(10,-11)]]
        loft(b,'Intake dust return','rubber',[gasket(*r) for r in dies[1:]],.0009)
        def heel(x,ddy):
            return [p(x,y+ddy,z) for y,z in [(-71,971),(-69,985),(-58,1002),(-48,1002),
                        (-41,996),(-36,988),(-46,975),(-57,963),(-66,963)]]
        loft(b,'Fore thrust pad','graphite',[heel(x,d) for x,d in [
                    (111,1),(117,0),(148,0),(161,.75),(167,3)]],.0011)
        # Sculpted inboard return. The opening above it is deliberate, so the
        # inboard washer is readable even when viewed obliquely.
        def buttress(z,a,c,f,r,k):
            return [p(x,y,z) for x,y in [(a+k,f),(c-k,f),(c,f+k),(c,r-k),(c-k,r),(a+k,r),(a,r-k),(a,f+k)]]
        loft(b,'Medial root gusset','graphite',[buttress(*r) for r in [
            (932,76,111,-48,21,9),(948,74,115,-53,32,10),(959,77,113,-52,35,10),
            (973,84,113,-48,34,9),(981,98,111,-41,23,5),(987,105,112,-32,16,2.6)]],.0016)
        # Outboard ridge fits below the fixed cast fork and carries a narrow
        # floating cheek. All vertices closer than 86 mm to the axle run
        # outboard of the stationary 218 mm outer shoulder.
        loft(b,'Lateral root gusset','graphite',[buttress(*r) for r in [
            (934,182,221,-48,18,9),(940,177,224,-53,22,9),
            (955,167,224,-54,39,10),(962,168,222,-56,41,11)]],.0013)
        # Rolling rim below the hip hub. The lower edge follows the side plate
        # and bends around the barrel, leaving the bearing and its bolt exposed.
        def outside(x,dh,dy):
            return [p(x,y*dy,z+dh) for y,z in [
            (-50,947),(-59,959),(-63,974),(-62,986),(-55,989),
            (-42,990),(-26,987),(-8,984),(12,985),(30,990),
            (40,990),(46,981),(44,967),(36,957),(22,950),(9,943),
            (0,937),(-13,936),(-29,940)]]
        loft(b,'Outer journal wing','navy',[outside(218.8,-.8,1),outside(224,.8,1),
             outside(229,.2,.96),outside(231,-1,.87)],.00166)
        # Continuous taper along the rolled edge; its tip sits below the axle.
        def lip(x,u):
            return [p(x,y+u,z) for y,z in [
                (-63,959),(-65,972),(-63,978),(-55,982),(-48,977),(-41,970),
                (-33,957),(-20,949),(-5,944),(3,940),(-3,936),(-21,939),(-40,944),
                (-53,950)]]
        loft(b,'Rolled leading edge','blue',[lip(219,-2),lip(225,-2),lip(229,1),lip(232.6,5)],.00118)
        bolt(b,'Wing captive pin',p(231,24,971),(s,0,0),.0041)
        # Fixed arc continues the hip housing around the exposed edge of the
        # working gap; the lower lip runs inside the rotating outside plate.
        for j in (-1,1):
            arc=[]
            for a in (-62,-56,-48,-40,-32,-24,-16,-8,0,7,10):
                v=radians(a)
                t=(a+62)/72
                k=61+15*t
                arc.append([p(x,j*r*cos(v),1048+r*sin(v)) for x,r in
                     [(184,52),(184,k-2),(192,k+1),(208,k+1.4),(216,k-3),
                      (216,53.5),(209,47),(198,47)]])
            loft('hips','Fork quadrant','navy' if j>0 else 'graphite',arc,.0013)

        # The rear edge keys into both the rotating cheeks and the new aft fork.
        loft(b,'Return abutment','graphite',[buttress(*r) for r in [
             (947,179,211,33,49,5),(953,176,220,33,57,9),
             (966,178,224,32,55,8),(975,184,225,36,54,6),
             (983,194,222,41,52,4)]],.00106)
        # A raised fillet on the moving bearing distributes the shoulder curve
        # towards the rolled lip. The inner sleeve remains visible at its ends.
        def pad(x,cap,a0,a1):
            # A bowed shell follows the upper tongue. Its end grain turns back
            # beneath the journal finish, avoiding a straight rectangular edge.
            arc=[]
            for k in range(21):
                t=k/20.
                a=a0+(a1-a0)*t
                r=56.95+(.22+cap)*max(0,min(1,(-a+2)/25))**1.35
                a=radians(a)
                arc.append((r,a))
            return [p(x,-r*cos(a),1048+r*sin(a)) for r,a in arc]+[
                    p(x,-52.8*cos(a),1048+52.8*sin(a)) for r,a in reversed(arc)]
        loft(b,'Crowned drive half','graphite',[pad(*r) for r in [
             (106,.9,-20,-6),(109,3.5,-30,1),(118,6.6,-36,12),
             (127,8.1,-39,19),(138,9.5,-41,21),(148,8.6,-41,19),
             (157,6.8,-36,11),(165,4.5,-31,5),(172,1,-21,-3)]],.00105)

