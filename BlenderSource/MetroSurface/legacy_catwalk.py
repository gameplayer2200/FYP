"""South electrical bay. In MC_检修平台模型 space with the original walk plane at Y=0.
ServiceLanding connects both stair banks independently of the removed rubble slope.
Run after MetroReverse/hardparts.py in the shared Blender build.
"""


def _service_catwalk():
    layer('ServiceCatwalk')
    steel = ('23282f', 0)
    web = ('36363a', 0)
    smoke = ('524d4a', 0)
    oxide = ('45312d', 0)
    scale = ('65473b', 0)
    soot = ('191c23', 3)
    dust = ('716961', 0)
    ash = ('928d7d', 0)
    worn = ('898373', 2)
    straw = ('99824b', 0)
    rng = random.Random(1609)

    def bolt(x, y, z, r=.013):
        tube((x, y-.002, z), (x, y+.009, z), r, worn, 6)

    def gusset(x, z, dx, dz, y, drop):
        # Stiffening knee in a vertical plane, rolled lip normal to that plane.
        v = V((x, y, z))
        d = V((dx, 0, dz))
        t = d.cross(Y).normalized() * .009
        part([q+s for s in (-t, t) for q in (v, v-Y*drop, v+d)],
             [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], web)

    chips = {}

    def scab(x, y, z, w, d, colour):
        # Split flakes of paint and windblown grit. The bottom of each chip
        # intersects its host so the highlight does not lift off in profile.
        u = rng.uniform(-.25, .25)
        p = [(x+w*i, y, z+d*j) for i, j in
             [(-.51, -.11), (-.32, .32), (u, .42), (.52, .07), (.18, -.38), (-.22, -.43)]]
        # Keep paint flakes separate on the same tread. Consume the random
        # number above even for a rejected flake to preserve the other treads.
        row = chips.setdefault(round(y, 5), [])
        if any(abs(x-i) < .53*(w+a) and abs(z-j) < .44*(d+b) for i,j,a,b in row):
            return
        row.append((x, z, w, d))
        part(p+[(x, y-.005, z)], [(0, 1, 2, 3, 4, 5)] +
             [(i, 6, (i+1) % 6) for i in range(6)], colour)

    def tread_mark(x, y, z, sign, colour):
        a = V((x, y-.0005, z))
        d = V((.029, 0, .036*sign))
        w = V((-.006*sign, 0, .005))
        # Pressed steel diamond, with two shoulders and a short worn crest.
        part([a-d, a+w, a+d, a-w, a+Y*.004-d*.55, a+Y*.004+d*.55],
             [(0, 1, 4), (4, 1, 5), (1, 2, 5), (5, 2, 3), (5, 3, 4), (4, 3, 0)], colour)

    # Four I-section legs, with footplates and rusted splice collars.
    for sx in (-1, 1):
        # Keep the east footplates and braces inboard of the live rail.
        leg_x = -1.45 if sx < 0 else 1.07
        for sz in (-1, 1):
            x, z = leg_x, sz*1.35
            box((x, -1.93, z), (.275, .04, .262), oxide)
            box((x, -1.04, z), (.029, 1.76, .157), web)
            for t in (-1, 1):
                box((x, -1.04, z+t*.077), (.165, 1.76, .022), steel)
                for k in (-1, 1):
                    bolt(x+k*.101, -1.91, z+t*.095, .018)
            box((x, -1.825, z), (.185, .17, .192), oxide)
            box((x, -1.742, z), (.191, .018, .202), web)
            box((x, -.217, z), (.218, .094, .22), web)
            gusset(x, z, -.36*sx, 0, -.21, .34)
            gusset(x, z, 0, -.36*sz, -.21, .34)
        # Lower beam under the side sheet, with a return flange.
        box((leg_x, -.177, 0), (.093, .123, 3.10), steel)
        box((leg_x, -.239, 0), (.155, .018, 3.118), web)
        beam((leg_x, -1.776, -1.35), (leg_x, -.254, 1.35), .052, .083, web)
        beam((leg_x, -1.776, -1.35), (0, -.215, -1.35), .075, .075, oxide)
    for z in (-1.35, 0, 1.35):
        box((0, -.165, z), (3.27, .105, .122), steel)
    box((0, -.083, 0), (3.397, .126, 3.193), soot)
    for s in (-1, 1):
        for x, z, w, d in ((s*1.684, 0, .032, 3.194), (0, s*1.582, 3.34, .036)):
            box((x, -.094, z), (w, .16, d), web)
            box((x, -.164, z), (w+.008, .022, d+.008), oxide)
            box((x, -.017, z), (w+.008, .031, d+.008), smoke)
        for j in range(8):
            x = -1.47 + j*.42
            tube((x, -.085, s*1.596), (x, -.085, s*1.609), .018, dust, 6)

    # Replace the shiny continuous deck with twelve separate tread plates.
    # Surface relief under four millimetres. Nothing spans the stair cut-out.
    for i in range(4):
        x = (i-1.5)*.832
        for j in range(3):
            z = (j-1)*1.04
            box((x, -.011, z), (.825, .022, 1.032),
                (('4b4948', 0), ('454344', 0), smoke)[(i+j*2) % 3])
            for sx in (-1, 1):
                for sz in (-1, 1):
                    bolt(x+sx*.37, 0, z+sz*.475, .011)
            for h in range(7):
                for k in range(6):
                    cx = x+(k-2.5)*.123
                    cz = z+(h-3)*.132
                    if cz < -.54 and -1.38 < cx < .18:
                        continue
                    tread_mark(cx, 0, cz, (-1)**(h+k), rng.choice((web, smoke, dust, web)))
            for _ in range(5):
                scab(x+rng.uniform(-.31, .31), .001, z+rng.uniform(-.42, .42),
                     rng.uniform(.018, .114), rng.uniform(.009, .045),
                     rng.choice((oxide, scale, dust, web)))
    for s in (-1, 1):
        for _ in range(18):
            scab(s*rng.uniform(1.51, 1.63), .002, rng.uniform(-1.5, 1.5),
                 rng.uniform(.024, .065), rng.uniform(.035, .195), rng.choice((scale, dust, oxide)))

    # Two under-cabinet rails, rear rack and hold-down ears. Keep the front
    # name plate, three colour sockets, breaker travel and wiring completely free.
    for x in (-1.39, .19):
        box((x, .802, -1.539), (.071, 1.62, .091), steel)
        box((x, .805, -1.492), (.084, 1.624, .016), smoke)
        for y in (.225, .548, .865, 1.181, 1.49):
            box((x, y, -1.48), (.017, .052, .009), soot)
        for z in (-1.49, -.779):
            box((x, .032, z), (.155, .071, .157), web)
            box((x, .079, z), (.035, .062, .142), oxide)
            for t in (-1, 1):
                bolt(x+.05*t, .068, z, .015)
        box((x, .015, -1.112), (.075, .037, .86), smoke)
        gusset(x, -1.501, 0, .21, .028, -.262)
    for y in (.157, .851, 1.51):
        box((-.60, y, -1.576), (1.64, .075, .045), web)
    for x, z, width, depth in ((-.60, -.35, 1.185, .291), (.60, -.40, .538, .404)):
        box((x, -.002, z), (width, .016, depth), steel)
        for t in (-1, 1):
            for k in (-1, 1):
                bolt(x+t*(width*.5-.029), .006, z+k*(depth*.5-.032), .014)

    def post(x, base, z, deck):
        p = V((x, base, z))
        if deck:
            box(p+Y*.011, (.104, .034, .115), web)
            box(p+Y*.109, (.078, .172, .076), oxide)
        else:
            box(p+Y*.125, (.081, .245, .089), oxide)
        tube(p+Y*.144, p+Y*1.005, .025, smoke, 9)
        for h in (.214, .543, .991):
            tube(p+Y*(h-.037), p+Y*(h+.038), .034, web, 9)
        tube(p+Y*1.023, p+Y*1.038, .03, dust, 9)
        if not deck:
            tube(p+Y*.802, p+Y*.860, .0265, straw, 9)
            tube(p+Y*.866, p+Y*.883, .026, oxide, 9)

    def fence(a, b):
        a, b = V(a), V(b)
        for h, r, c in ((1., .024, dust), (.545, .017, smoke)):
            tube(a+Y*h, b+Y*h, r, c, 9)
        d = b-a
        if abs(d[1]) < .001:
            s = (max(.025, abs(d[0])), .101, max(.025, abs(d[2])))
            box((a+b)*.5+Y*.05, s, oxide)
            box((a+b)*.5+Y*.104, (s[0]+.008, .013, s[2]+.008), smoke)
        for t in (.055, .94):
            tube(a+d*t+Y, a+d*(t+.023)+Y, .0255, scale, 9)

    for s in (-1, 1):
        x = s*1.68
        for z in (-1.58, 0, 1.58):
            post(x, 0, z, True)
        fence((x, 0, -1.58), (x, 0, 1.58))
        edge = -.8 if s < 0 else .2
        post(edge, 0, 1.58, True)
        fence((x, 0, 1.58), (edge, 0, 1.58))
        fence((x, 0, -1.58), (-1.39 if s < 0 else .19, 0, -1.58))

    def stairs(x, base, front, n, rise, run, upper):
        back = front-run*n
        top = base+rise*n
        for i in range(n):
            y = base+rise*(i+1)
            z = front-i*run
            # Folded steel pans and a recessed riser, same nosings as the old steps.
            box((x, y-.04, z-run*.5), (.958, .044, run-.004), steel)
            box((x, y-.011, z-run*.5), (.91, .022, run-.011), smoke)
            box((x, y-.069, z-.092), (.921, .088, .036), oxide)
            box((x, y-.027, z-.004), (.909, .048, .013), web)
            for j in range(3):
                box((x, y+.001, z-.084-j*.057), (.846, .006, .015), web)
            for s in (-1, 1):
                bolt(x+s*.422, y, z-.039, .012)
                # Only the outer ends carry remnants of yellow nosing paint.
                w = rng.uniform(.083, .148)
                cx = x+s*(.395-w*.5)
                box((cx, y-.002, z-.032), (w, .008, .033), straw)
                box((cx, y-.015, z+.002), (w, .021, .006), straw)
                for _ in range(3):
                    scab(cx+rng.uniform(-.35, .35)*w, y+.003, z-.032,
                         rng.uniform(.016, .04), rng.uniform(.012, .032), rng.choice((web, oxide, dust)))
            for _ in range(4):
                scab(x+rng.uniform(-.27, .27), y+.001, z-rng.choice((.055, .112, .169)),
                     rng.uniform(.022, .09), .012, rng.choice((oxide, web, dust)))
        for s in (-1, 1):
            xp = x+s*.5
            a = V((xp, base, front))
            b = V((xp, top, back))
            if upper:
                b[2] = 1.58
            post(xp, base, front, False)
            if not upper:
                post(xp, top, back, False)
            fence(a, b)
            # Rolled channels with a narrow dark cap flange and repeated riser shoes.
            end = V((xp, top, back))
            beam(a+Y*.023, end+Y*.023, .052, .174, steel)
            beam(a+Y*.117, end+Y*.117, .079, .022, oxide)
            beam(a-Y*.07, end-Y*.07, .079, .023, web)
            box((xp, base+.029, front-.054), (.091, .067, .211), web)
            for i in range(n):
                y = base+(i+.5)*rise
                z = front-(i+.5)*run
                box((xp, y+.027, z), (.066, .114, .095), web)
                tube((xp+s*.029, y+.022, z), (xp+s*.043, y+.022, z), .02, dust, 6)
            if not upper:
                box((xp, top-.045, back+.022), (.081, .112, .145), oxide)

    stairs(-.3, -1.06, 2.90, 5, .212, .26, True)
    stairs(-1.2, -1.95, 8.16, 4, .2225, .28, False)
    _service_landing(bolt, scab)


def _service_landing(bolt, scab):
    """Independent frame between the two stair banks, same pivot as the upper deck.

    Flat collision caps are 160 mm deep. Their horizontal sections (x,z,w,d,yaw)
    are (-.30,3.47,1.28,1.14,0), (-.75,4.97,1.1522,2.624,-25.821) and
    (-1.20,6.47,1.28,1.14,0). The centre cap overlaps its straight neighbours
    at each mitre. Rail centres follow the same line at X offsets of ±.585 m.
    """
    layer('ServiceLanding')
    deck, ground = -1.06, -1.949
    steel, web, smoke = ('23282f', 0), ('36363a', 0), ('524d4a', 0)
    rust, scale, dark = ('45312d', 0), ('65473b', 0), ('191c23', 3)
    dust, pale, yellow = ('716961', 0), ('928d7d', 0), ('99824b', 0)
    lens = ('c6bda7', 5)
    rng = random.Random(2511)

    def axis(z):
        return -.30 - .90*max(0., min(1., (z-4.04)/1.86))

    def flat(z0, z1, x, w, top, thick, paint, inset=0.):
        # Cut in the horizontal plane so all three spans share exact mitres.
        # Stagger the exposed I-beam ends only at the two stair mouths.
        if z0 == 2.90:
            z0 += inset
        if z1 == 7.04:
            z1 -= inset
        l, r = x-w*.5, x+w*.5
        ends = [(axis(z)+q, z) for z,q in ((z0,l), (z0,r), (z1,r), (z1,l))]
        # Omit the two hidden caps where neighbouring runs meet.
        part([(u,y,v) for y in (top-thick, top) for u,v in ends],
             [(0,1,2,3), (7,6,5,4)] +
             [(i,i+4,(i+1)%4+4,(i+1)%4) for i in range(4)
              if not (i == 0 and z0 in (4.04, 5.90) or i == 2 and z1 in (4.04, 5.90))], paint)

    spans = ((2.90,4.04,2), (4.04,5.90,4), (5.90,7.04,2))
    for z0,z1,count in spans:
        flat(z0, z1, 0, 1.28, deck-.021, .074, dark)
        # A quieter walking surface than the embossed machine deck. Each
        # transverse sheet has countersunk bolts and a narrow worn safety edge.
        for i in range(count):
            a = z0+(z1-z0)*i/count
            b = z0+(z1-z0)*(i+1)/count
            flat(a+.003, b-.003, 0, 1.262, deck, .024,
                 rng.choice((smoke, ('494849',0), ('504e4e',0))))
            for s in (-1,1):
                for z in (a+.048, b-.048):
                    bolt(axis(z)+s*.407, deck-.006, z, .011)
                flat(a+.018, b-.018, s*.477, .023, deck+.0015, .004, yellow)
                for _ in range(4):
                    z = rng.uniform(a+.05, b-.05)
                    scab(axis(z)+s*.477, deck+.0024, z, rng.uniform(.008,.022),
                         rng.uniform(.015,.044), rng.choice((smoke, rust, dust)))
                # Dirt trapped under the toe rail, kept off the walking line.
                for _ in range(3):
                    z = rng.uniform(a+.045,b-.045)
                    scab(axis(z)+s*.532, deck+.001, z, .033,
                         rng.uniform(.026,.084), rng.choice((dust, rust, web)))
            for k in (-1,1):
                z = (a+b)*.5+k*.054
                flat(z-.006, z+.006, 0, .72, deck+.002, .004, web)
        for s in (-1,1):
            flat(z0,z1,s*.621,.035,deck-.006,.134,web,.004)
            flat(z0,z1,s*.616,.046,deck-.127,.018,rust,.008)
            flat(z0,z1,s*.508,.075,deck-.082,.092,steel,.009)
            flat(z0,z1,s*.508,.122,deck-.165,.019,smoke,.005)
            flat(z0+.011,z1-.011,s*.585,.024,deck+.093,.094,rust)
            flat(z0+.007,z1-.007,s*.585,.032,deck+.100,.013,smoke)

    # Recessed splice under the 2 mm expansion joint at the last step.
    flat(7.035, 7.053, 0, .94, deck-.027, .036, dark)

    # Independent trestles directly under the joints and stair ends. The feet
    # sit on the tunnel surface at Y=94.031, even with the old rubble removed.
    girders = (3.065, 4.04, 5.90, 6.875)
    for z in girders:
        cx = axis(z)
        box((cx, deck-.136, z), (1.235,.091,.105), steel)
        box((cx, deck-.182, z), (1.212,.017,.128), web)
        for s in (-1,1):
            x = cx+s*.508
            box((x, ground+.016, z), (.219,.032,.221), rust)
            box((x, ground+.062, z), (.139,.075,.13), web)
            for k in (-1,1):
                for t in (-1,1):
                    bolt(x+k*.081, ground+.032, z+t*.082, .014)
            h = deck-.161-ground-.059
            box((x, ground+.059+h*.5, z), (.025,h,.103), web)
            for t in (-1,1):
                box((x, ground+.059+h*.5, z+t*.05), (.12,h,.015), steel)
            box((x, deck-.207, z), (.145,.069,.143), smoke)
            beam((x, deck-.445, z), (x-s*.26, deck-.179, z), .04,.057,web)
    for s in (-1,1):
        for j,(a,b) in enumerate(zip(girders,girders[1:])):
            if (s>0) != (j==1):
                a,b = b,a
            beam((axis(a)+s*.508, ground+.078, a),
                 (axis(b)+s*.508, deck-.21, b), .039,.063,web)
            if j==1:
                beam((axis(b)+s*.562, ground+.078, b),
                     (axis(a)+s*.562, deck-.21, a), .032,.053,rust)

    for s in (-1,1):
        # Land on the existing stair newels and splay out to the wider bridge.
        run = [V((-.30+s*.5,deck,2.90))]
        for z in (3.065,4.04,4.97,5.90,6.875):
            x = axis(z)+s*.585
            p = V((x,deck,z))
            run.append(p)
            box(p+Y*.012, (.093,.034,.112), web)
            box(p+Y*.087, (.07,.157,.077), rust)
            tube(p+Y*.115,p+Y*1.003,.024,smoke,9)
            for y in (.168,.545,1.):
                tube(p+Y*(y-.031),p+Y*(y+.031),.033,web,9)
            tube(p+Y*1.029,p+Y*1.039,.029,dust,9)
            if z in (4.04,5.90):
                # Recessed warm-white louvres at both kinks. There is no
                # additional runtime light and no luminous paint on the rails.
                box(p+Y*.225, (.086,.145,.109), steel)
                box(p+Y*.305, (.094,.019,.124), smoke)
                for t in (-1,1):
                    box(p+Y*.231+Z*(t*.055), (.067,.086,.009), dark)
                    for dy in (-.019,.019):
                        box(p+Y*(.231+dy)+Z*(t*.061), (.052,.022,.008), lens)
                box(p+Y*.23-X*(s*.044), (.008,.052,.078), pale)
        run.append(V((-1.2+s*.5,deck,7.04)))
        for start,end in zip(run,run[1:]):
            tube(start+Y,end+Y,.024,dust,9)
            tube(start+Y*.545,end+Y*.545,.017,smoke,9)
            if end[2]-start[2] > .35:
                a,b = start+Y,end+Y
                tube(a+(b-a)*.076,a+(b-a)*.108,.0255,scale,9)

    # Flush sole plate across the final 340 mm from the island's Z=40 edge to
    # the bottom flight. The existing continuous floor supplies the collision.
    y = ground+.010
    flat(8.16,8.50,0,1.28,y,.012,smoke)
    for k in range(4):
        z = 8.21+k*.076
        flat(z-.008,z+.008,0,.826,y+.002,.004,web)
    for s in (-1,1):
        flat(8.23,8.47,s*.478,.028,y+.002,.004,yellow)
        for z in (8.24,8.443):
            bolt(-1.2+s*.576,y-.006,z,.012)


_service_catwalk()
