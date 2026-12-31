"""Station edge, traction telltales and two-sided electrical warning signs.
Loaded into the hardparts.py namespace by retrofit.py. The long meshes use
MetroGameplay coordinates. Each warning sign uses its existing post's socket.
No collision is authored here. The existing pads define the walking surfaces.
"""


def platform_edges():
    from math import ceil
    from random import Random

    rng = Random(1948)
    # The insulators and old road paint are matte so that long runs of floor
    # do not turn into a single reflected strip at a shallow viewing angle.
    rubber = ('1c1b23', 3)
    joint = ('302d35', 3)
    bronze = ('886040', 7)
    worn = ('908376', 2)
    iron = ('59545b', 2)
    rust = ('674439', 3)
    ochre = [('ac864c', 3), ('b58844', 3), ('c49c58', 3), ('af8a55', 3)]
    setts = [('464350', 3), ('403e47', 3), ('524b4d', 3), ('494249', 3)]
    tar = ('211d25', 3)
    ivory = ('b8ae95', 6)
    ferrite = ('552e2b', 3)
    deck = .131

    def patch(points, y, c):
        # Horizontal polygon in XZ with the face towards the platform user.
        orient = sum(x*v-z*u for (x,z),(u,v) in zip(points, points[1:]+points[:1]))
        if orient > 0:
            points = points[::-1]
        part([(x,y,z) for x,z in points], [tuple(range(len(points)))], c)

    def sheet(x,y,z,w,d,c):
        a,b = w*.5,d*.5
        patch([(x-a,z-b),(x-a,z+b),(x+a,z+b),(x+a,z-b)], y, c)

    def tread(x,y,z,w,d,depth,r,c,side):
        # Open underneath. The seams extend below the surrounding concrete.
        a,b = w*.5,d*.5
        poly = [(-a,-b+r),(-a,b-r),(-a+r,b),(a-r,b),
                (a,b-r),(a,-b+r),(a-r,-b),(-a+r,-b)]
        p = [(x+u,z+v) for u,v in poly]
        patch(p,y,c)
        vertices = [(u,h,v) for h in (y-depth,y) for u,v in p]
        part(vertices, [(j,(j+1)%8,(j+1)%8+8,j+8) for j in range(8)],side)

    def stud(x,y,z,r,c):
        # Punch head with a narrow bright bevel along its raised face.
        v = [(x+rad*cos(j*pi/3), h, z+rad*sin(j*pi/3))
             for rad,h in ((r,y),(r*.73,y+.003)) for j in range(6)]
        part(v, [(j,j+6,(j+1)%6+6,(j+1)%6) for j in range(6)]
             + [tuple(reversed(range(6,12)))], c)

    def edge(x,inside,start,end):
        # Paint is centred on the authored hazard boundary. The broader
        # graphite band and its tactile inserts extend into the safe area.
        count = ceil((end-start)/1.74)
        unit = (end-start)/count
        for index in range(count):
            z = start+(index+.5)*unit
            length = unit-.013
            seam = index in (0,count-1)
            top = deck+.011
            base = x+inside*.060
            tread(base,top,z,.298,length,.016,.017,rng.choice(setts),rubber)
            # Rolled outer edge, rubber expansion joint and old warning paint.
            sheet(x-inside*.075,top+.001,z,.015,length-.041,('70605a',3))
            sheet(x+inside*.061,top+.001,z,.012,length-.021,joint)
            # Partition the stripe itself. Random chips used to overlap one
            # another and cover the same yellow face at identical depth.
            colour = rng.choice(ochre)
            count_marks = rng.randint(1,3)
            slot = (length-.019)/count_marks
            cursor = z-(length-.019)*.5
            for n in range(count_marks):
                side = rng.choice((-1,1))
                jitter = rng.uniform(-.38,.38)
                half = min(rng.uniform(.024,.091),slot*.32)
                width = rng.uniform(.008,.026)
                mid = z+(n+.5-count_marks*.5)*slot+jitter*(slot-2*half)
                a,b = mid-half,mid+half
                u,v = x+side*.046,x-side*.046
                p,q = (u-side*width*.7,a),(u-side*width,b)
                sheet(x,top+.001,(cursor+a)*.5,.092,a-cursor,colour)
                patch([(v,a),(v,b),q,p],top+.001,colour)
                patch([(u,a),(u,b),q,p],top+.001,rng.choice((rust,joint,setts[1])))
                cursor = b
            end_z = z+(length-.019)*.5
            sheet(x,top+.001,(cursor+end_z)*.5,.092,end_z-cursor,colour)
            # Ends at the crossings are visually distinct without painting
            # anything on the crossing mesh or on its sloped approach.
            if seam:
                sign = 1 if index == 0 else -1
                for k in range(5):
                    v = z+sign*(-length*.5+.08+k*.078)
                    u = x+inside*.089
                    patch([(u,v),(u+.096*inside,v+sign*.046),
                           (u+.096*inside,v+sign*.090),(u,v+sign*.044)],
                          top+.001,ochre[1] if k%2 else tar)
                for k in range(3):
                    for j in range(2):
                        stud(x+inside*(.106+j*.055), top,
                             z+sign*(.07+k*.062),.019,('948066',3))
            else:
                # At intervals, a replaceable anti-slip plate with six domes.
                if index%3 == 1:
                    sheet(x+inside*.136,top+.001,z,.115,.319,joint)
                    for j in (-1,1):
                        for k in (-1,0,1):
                            stud(x+inside*(.136+j*.028),top+.001,z+k*.083,
                                 .019,('83776a',3))
                else:
                    for k in (-1,0,1):
                        sheet(x+inside*.136,top+.001,z+k*.063,.091,.018,tar)
            for q in (-1,1):
                stud(x+inside*.145,top,z+q*(length*.5-.043),.0125,
                     bronze if index%7 == 0 else iron)

    layer('PlatformEdge')
    for low,high in ((40.,128.52),(132.68,167.52),(171.68,191.)):
        edge(-44.95,-1,low,high)
    for low,high in ((40.,53.57),(57.73,157.92),(162.08,191.)):
        edge(-50.15,1,low,high)

    # Exclude the approach to the electrical work platform, the four crossings,
    # the threshold mat and the entire carriage. The pairs that used to clip a
    # crossing are moved to the track just outside its apron.
    pads = [
        (-44.8,-44.0,29.9,33.1),(-45.15,-43.55,167.6,171.6),
        (-43.6,-41.,166.2,169.9),(-45.,-40.1,128.6,132.6),
        (-55.,-50.1,53.65,57.65),(-55.,-50.1,158.,162.),
        (-42.9,-40.1,169.25,180.25)
    ]
    flash = [(-.08,.50),(.25,.50),(.04,.11),(.31,.11),
             (-.13,-.5),(-.015,-.08),(-.285,-.08)]

    def feed(x,z):
        # Fixed cast housing at rail height. Only the lenses and cut-in
        # lightning flash are switched by the original powered-reveal root.
        h = .519
        layer('PlatformEdge')
        tread(x,h-.011,z,.181,.501,.043,.025,('4d4747',3),rubber)
        tread(x,h,z,.153,.451,.012,.018,tar,iron)
        for s in (-1,1):
            sheet(x,h+.001,z+s*.14,.111,.068,('40271f',3))
            sheet(x,h+.001,z+s*.195,.084,.008,('7d6958',3))
        for j in (-1,1):
            sheet(x+j*.061,h+.001,z,.007,.135,('85644b',3))
        layer('RailLive')
        for s in (-1,1):
            sheet(x,h+.003,z+s*.14,.096,.043,('e35128',1))
        patch([(x+u*.146,z+v*.146) for u,v in flash],h+.003,('ffb54d',1))

    for x in (-44.35,-40.75,-54.35,-50.75):
        for z in range(30,191,8):
            if x < -47:
                z = {54:52., 158:157.}.get(z,z)
            else:
                z = {134:135.}.get(z,z)
            if not any(a-.18 < x < b+.18 and c-.48 < z < d+.48 for a,b,c,d in pads):
                feed(x,z)

    layer('VoltageSign')
    # One bolted two-sided enamel panel per original signpost. Keep the post
    # inside the old 120 mm collider and both faces readable from the track.
    tread(0,.042,0,.325,.303,.043,.035,iron,joint)
    for i in (-1,1):
        for j in (-1,1):
            stud(i*.118,.042,j*.106,.02,worn)
    for lo,hi,r,c in ((.04,.125,.105,joint),(.12,.205,.075,iron),
                      (.2,1.31,.051,('564e4e',2)),(.225,.255,.054,rust),
                      (.95,.987,.06,iron),(1.18,1.228,.073,joint)):
        tube((0,lo,0),(0,hi,0),r,c,12)
    for j in range(3):
        tube((0,.81+j*.05,0),(0,.835+j*.05,0),.053,ochre[0],12)
    panel_y = 1.48

    def rounded(w,h,r):
        a,b = w*.5,h*.5
        return [(-a,-b+r),(-a+r,-b),(a-r,-b),(a,-b+r),
                (a,b-r),(a-r,b),(-a+r,b),(-a,b-r)]

    contour = rounded(.605,.615,.052)
    part([(x,panel_y+y,d) for d in (-.046,.046) for x,y in contour],
         [(j,(j+1)%8,(j+1)%8+8,j+8) for j in range(8)],iron)
    for s in (-1,1):
        def face(p,d,c,y=0):
            part([(s*x,panel_y+v+y,d*s) for x,v in p],[tuple(range(len(p)))],c)
        face(contour,.046,worn)
        face(rounded(.586,.596,.046),.048,tar)
        face(rounded(.554,.562,.043),.050,('633732',3))
        face(rounded(.521,.526,.032),.052,ivory)
        # Die-cut black triangle with a scorched ochre inset.
        face([(-.218,-.142),(.218,-.142),(0,.232)],.054,tar)
        face([(-.183,-.121),(.183,-.121),(0,.194)],.056,('c69950',3))
        face([(u*.18,v*.204) for u,v in flash],.058,tar,.01)
        face([(-.243,-.245),(.243,-.245),(.243,-.171),(-.243,-.171)],.054,tar)
        for j in range(7):
            x = -.225+j*.064
            face([(x,-.235),(x+.033,-.235),(x+.061,-.18),(x+.028,-.18)],
                 .056,ochre[1])
        for x in (-.235,.235):
            for h in (-.127,.22):
                tube((x,panel_y+h,.051*s),(x,panel_y+h,.058*s),.011,iron,6)
        for x in (-.163,.163):
            face([(x-.042,.155),(x+.042,.155),(x+.042,.186),(x-.042,.186)],.054,
                 ferrite)


platform_edges()


def running_rails():
    """Wear surfaces for the four existing traction beams and the berth."""
    layer('RunningRails')
    black = ('26242a', 3)
    web = ('423e43', 3)
    grey = ('56535a', 2)
    patina = ('60483f', 3)
    steel = ('827f7a', 2)
    joints = [('49474d', 3), ('534c4e', 3), ('4c4848', 3)]
    polish = [('787773', 2), ('817e7a', 2), ('7a7879', 2)]

    def strip(x, lo, hi, a, b, c):
        # Traverse the section left to right so top and side normals face out.
        part([(x+u,h,z) for (u,h),z in ((a,lo),(a,hi),(b,hi),(b,lo))],
             [(0,1,2,3)],c)

    def shoe(x,z,side,h):
        # A folded foot against the original vertical web. Open underneath.
        p = [(.179,.129),(.179,h),(.211,h),(.258,.171),
             (.333,.171),(.347,.158),(.347,.129)]
        p = [(side*u,y) for u,y in p]
        if side < 0:
            p.reverse()
        for a,b,c in zip(p,p[1:],(web,patina,grey,grey,patina,web)):
            strip(x,z-.087,z+.087,a,b,c)
        for s in (-1,1):
            edge = p if s == -1 else reversed(p)
            part([(x+u,y,z+s*.087) for u,y in edge],
                 [tuple(range(len(p)))],web)
        # Top of the flush hex nut. Flanks disappear into the casting.
        u = x+side*.296
        part([(u+.025*cos(i*pi/3),.172,z-.025*sin(i*pi/3)) for i in range(6)],
             [tuple(range(6))],steel)

    def beam_cap(x,lo,hi,h,n,holes):
        for i in range(n):
            a = lo+(hi-lo)*i/n
            b = lo+(hi-lo)*(i+1)/n
            # The old beams are 360 mm wide and flat across their entire
            # section. Let them show through the narrow expansion joints.
            p = [(-.184,h-.091),(-.184,h+.001),(-.164,h+.006),
                 (-.143,h+.006),(-.134,h+.005),(-.052,h+.005),
                 (-.041,h+.011),(.041,h+.011),(.052,h+.005),
                 (.134,h+.005),(.143,h+.006),(.164,h+.006),
                 (.184,h+.001),(.184,h-.091)]
            j = joints[i%3]
            colors = (web,grey,patina,black,j,steel,polish[i%3],steel,j,
                      black,patina,grey,web)
            for u,v,c in zip(p,p[1:],colors):
                strip(x,a+.006,b-.006,u,v,c)
            for fraction in (.25,.75):
                z = a+(b-a)*fraction
                if z > 189.30 or any(left-.16 < z < right+.16 for left,right in holes):
                    continue
                for side in (-1,1):
                    if x == -40.733 and 166.1 < z < 170. and side == -1:
                        continue  # The inner foot would jut through the boarding mat.
                    if x == -40.733 and z > 169. and side == 1:
                        continue
                    shoe(x,z,side,h-.089)

    for x in (-44.333,-40.733,-54.333,-50.733):
        west = x < -47.
        holes = [(53.65,57.65),(158.,162.)] if west else [(128.6,132.6)]
        if x == -44.333:
            holes.append((29.84, 33.18))  # Main breaker leg and service deck.
        beam_cap(x,29.54,119.54,.454,18,holes)
        beam_cap(x,119.54,124.54,.454,1,holes)
        # The 10 m prefabricated service entrance has a lower beam. Both
        # sides of each light socket need an insulating block in this bay.
        beam_cap(x,124.54,134.54,.356,2,holes)
        for z in ((126.,134.) if west else (126.,)):
            box((x-.017,.4155,z),(.145,.099,.405),black)
        end = 191. if west else (167.55 if x == -44.333 else 169.15)
        beam_cap(x,134.54,end,.454,11 if west else 7,holes)
        if not west:
            # Leave the boarding plate and the service carriage unobstructed.
            start = 171.65 if x == -44.333 else 180.10
            beam_cap(x,start,191.,.454,4 if x == -44.333 else 2,holes)

    # The static car has its own narrower bogie spacing. Recess its running
    # strips into the slab at the measured wheel bottoms (94.033 m world).
    # Only the outboard ends of the sleepers are visible under the side skirt.
    for x,side in ((-42.5185,-1),(-40.4815,1)):
        for i in range(4):
            a = 170.+5.25*i
            b = a+5.24
            for u,v,c in ((-.055,-.039,grey),(-.039,.039,steel),(.039,.055,grey)):
                strip(x,a,b,(u,.133),(v,.133),c)
        for i in range(19):  # Stop short of the shutter threshold.
            z = 170.5+i
            box((x+side*.420,.141,z),(.680,.026,.227),joints[i%3])
            # The wheel flanges and the suspended air tanks pass close to the
            # inner edge. Low-profile clips run the length of the carriage.
            if i < 10:
                box((x+side*.176,.156,z),(.154,.011,.167),web)
                box((x+side*.144,.164,z),(.067,.008,.114),grey)
                cap = .164
            else:
                box((x+side*.160,.168,z),(.188,.032,.167),web)
                box((x+side*.112,.195,z),(.078,.025,.114),grey)
                cap = .185
            u = x+side*.207
            part([(u+.023*cos(j*pi/3),cap,z-.023*sin(j*pi/3)) for j in range(6)],
                 [tuple(range(6))],steel)

    # Continue the eastern bed beyond ServiceWay. Leave the mat, the ramp,
    # the toe of the boarding step and both silver running strips open.
    # The shoe fasteners and the sleepers rise from the concrete itself.
    cutouts = [(-43.61,-40.99,166.19,169.91), (-44.84,-43.53,167.61,171.59),
               (-42.47,-40.92,169.24,170.), (-42.585,-42.452,170.,189.70),
               (-40.548,-40.415,170.,189.70)]

    def inset(left, right, lo, hi, y, colour):
        panels = [(left,right,lo,hi)]
        for x0,x1,z0,z1 in cutouts:
            clipping = []
            for a,b,c,d in panels:
                u,v,p,q = max(a,x0),min(b,x1),max(c,z0),min(d,z1)
                if u>=v or p>=q:
                    clipping.append((a,b,c,d))
                else:
                    clipping.extend(((a,u,c,d),(v,b,c,d),(u,v,c,p),(u,v,q,d)))
            panels = clipping
        for a,b,c,d in panels:
            if b-a>.0005 and d-c>.0005:
                strip(0,c,d,(a,y),(b,y),(colour,3))

    # Cast joints continue on the 2.50 m pitch. A darkened central band
    # beneath the skirt breaks up into lighter panels at the cab end.
    inset(-44.838,-40.004,166.14,189.70,.13181,'17161c')
    inset(-40.0035,-37.5505,166.14,189.70,.13181,'24232b')
    spans = [166.14] + [167.04+2.5*i for i in range(9)] + [189.70]
    for j,(lo,hi) in enumerate(zip(spans,spans[1:])):
        a,b = lo+.019,hi-.019
        shade = 2 if 3<=j<=5 else 1 if j in (2,6) else 0
        cast = ('29272d','2c292c','29272b','28272c')[j%4]
        inset(-44.828,-43.348,a,b,.13250,cast)
        inset(-43.348,-42.608,a,b,.13250,(cast,'25242a','222127')[shade])
        inset(-42.452,-40.241,a,b,.13250,('29282c','222127','1c1b21')[shade])
        for x in (-44.333,-40.733):
            inset(x-.282,x+.282,a,b,.13317,'1c191e')
            inset(x-.259,x-.218,a+.012,b-.012,.13380,'44332e')
        # Slotted drain between traction track and wall-side service walk.
        inset(-40.204,-40.035,a,b,.13250,'27262c')
        inset(-40.182,-40.164,a+.01,b-.01,.1338,'464148')
        for s in (-1,1):
            x = -38.777+s*.61
            tint = ('363339','343538','393538','35343a')[(j+s)%4]
            if s<0:
                tint = (tint,'302e34','2d2c32')[shade]
            inset(x-.6005,x+.6005,lo+.008,hi-.008,.13257,tint)
        if j in (4,8):
            z = (lo+hi)/2
            inset(-38.622,-38.072,z-.47,z+.47,.13325,'17161c')
            inset(-38.595,-38.099,z-.436,z+.436,.13407,'45434a')
            for k in range(-4,5):
                u = z+k*.091
                inset(-38.5565,-38.1375,u-.025,u+.025,.13521,'24232b')


running_rails()
