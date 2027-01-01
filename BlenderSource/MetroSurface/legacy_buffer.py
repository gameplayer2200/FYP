"""Fixed rail-end buffer. Unity origin is the floor between the two beams.
The working face points south (-Z), the overhead welds transfer the impact
into inclined steel webs. The anchors straddle the 368 mm traction beams.
"""


def _buffer_stop():
    layer('BufferStop')
    rubber, coal = ('242126',3), ('343139',3)
    iron, steel, zinc = '49464a', ('625d5f',2), ('928779',2)
    oxide, red, faded = '694438', '823e37', '9a5041'
    flax, light, reflector = ('baad94',3), ('c8b89b',3), ('cd7861',6)

    def prism(polygon, dx, dy, dz, c):
        # The polygon faces in the extrusion direction.
        n = len(polygon)
        part(polygon + [(x+dx,y+dy,z+dz) for x,y,z in polygon],
             [tuple(reversed(range(n))),tuple(range(n,n*2))] +
             [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)], c)

    def plate(x,y,z,w,h,d,cut,c):
        u,v = w/2,h/2
        border = [(-u+cut,-v),(u-cut,-v),(u,-v+cut),(u,v-cut),
                  (u-cut,v),(-u+cut,v),(-u,v-cut),(-u,-v+cut)]
        prism([(x+a,y+b,z) for a,b in border],0,0,d,c)

    def bolt(x,y,z):
        tube((x,y,z+.001),(x,y,z-.006),.031,coal,9)
        tube((x,y,z-.006),(x,y,z-.022),.022,zinc,6,.019)

    def strut(x,y0,z0,y1,z1):
        # An open I-section, with gussets at both ends.
        length = sqrt((y1-y0)**2+(z1-z0)**2)
        up = (z1-z0)/length
        forward = (y0-y1)/length
        for offset, half, width, paint in ((0,.068,.044,oxide),
                                          (-.074,.009,.164,iron),(.074,.009,.164,steel)):
            profile = []
            for y,z,t in ((y0,z0,-half),(y0,z0,half),(y1,z1,half),(y1,z1,-half)):
                profile.append((x-width/2,y+up*(offset+t),z+forward*(offset+t)))
            prism(profile,width,0,0,paint)

    for s in (-1,1):
        x=s*1.8
        # Saddles sit on the rail crowns. Floor ties at both ends flank
        # the web, clearing the running rail's individual clip castings.
        box((x,.372,.054),(.417,.076,1.742),iron)
        for side in (-1,1):
            box((x+side*.204,.319,.054),(.031,.103,1.728),oxide)
            for z in (-.568,.659):
                u=x+side*.272
                box((u,.022,z),(.165,.044,.379),iron)
                box((u,.205,z),(.094,.334,.165),oxide)
                box((x+side*.222,.395,z),(.229,.061,.205),steel)
                tube((u,.425,z),(u,.457,z),.032,zinc,6)
                for t in (-.132,.132):
                    tube((u,.044,z+t),(u,.069,z+t),.024,steel,6)
        strut(x,.409,-.674,1.204,-.141)
        strut(x,.444,.776,1.201,-.122)
        for side in (-1,1):
            # Web plates in YZ, extruded along X.
            a = x+side*.092-.009
            for poly in (((.395,-.796),(.701,-.591),(.701,-.377),(.395,-.541)),
                         ((.395,.551),(.641,.295),(.641,.555),(.395,.897)),
                         ((.925,-.354),(1.288,-.336),(1.288,-.08),(.925,.306))):
                prism([(a,y,z) for y,z in poly],.018,0,0,red)
            for y,z in ((.484,-.632),(.60,-.544),(.478,.689),(.569,.559),
                        (1.023,-.214),(1.025,.018),(1.202,-.159)):
                tube((x+side*.101,y,z),(x+side*.122,y,z),.024,zinc,6)

    # Rolled flanges protect the painted, recessed warning field. The
    # cream stripes are broken into opposite runs around the centre pad.
    plate(0,1.17,-.534,4.119,.404,.21,.043,iron)
    for y in (.971,1.369):
        box((0,y,-.423),(4.068,.033,.267),steel)
    for side in (-1,1):
        plate(side*.966,1.17,-.548,1.292,.338,.015,.021,red)
        for j in range(3):
            u=.344+j*.413
            z=-.5492
            stripe=[(side*(u+a),y,z) for a,y in
                    ((0,1.319),(.190,1.319),(.404,1.021),(.214,1.021))]
            part(stripe,[(0,1,2,3) if side>0 else (3,2,1,0)],flax if j!=1 else light)
        # Passive reflectors on isolated end plates. No emissive channel.
        u=side*1.8
        plate(u,1.17,-.568,.331,.326,.039,.029,coal)
        for z,r,d,c in ((-.568,.119,.023,steel),(-.591,.097,.013,rubber),
                        (-.604,.082,.014,reflector)):
            tube((u,1.17,z),(u,1.17,z-d),r,c,12,r*.96)
        for a in (-.12,.12):
            for b in (-.116,.116):
                bolt(u+a,1.17+b,-.568)
        for y in (1.035,1.305):
            bolt(side*1.551,y,-.548)
    plate(0,1.17,-.582,.667,.37,.051,.027,oxide)
    plate(0,1.17,-.627,.568,.316,.046,.032,steel)
    plate(0,1.17,-.778,.412,.279,.156,.039,rubber)
    for i in range(-2,3):
        plate(i*.074,1.17,-.79,.051,.242,.013,.015,coal)
    for x in (-.242,.242):
        for y in (1.064,1.276):
            bolt(x,y,-.627)


_buffer_stop()


def _north_end():
    """Blind end of the depot. Origin (-47.55,94.031,189.75), facing -Z.

    The two cut sills step over the live beams, leaving the return lamps
    and the short berth rails clear. All patches face down the tunnel.
    """
    from random import Random
    layer('NorthEnd')
    rng = Random(31218)
    black, tar, coal = ('15151c',3), ('212025',3), ('343236',3)
    iron, wear, rust = ('46434a',3), ('726763',2), ('603f33',3)
    red, paint, cream = ('753631',3), ('914b3c',3), ('b49e80',3)

    def face(points,z,c):
        part([(x,y,z) for x,y in points],[tuple(range(len(points)))],c)

    def patch(x,y,z,w,h,c):
        a,b=w*.5,h*.5
        face([(x-a,y+b),(x+a,y+b),(x+a,y-b),(x-a,y-b)],z,c)

    def tie(x,y,z,rad,c):
        face([(x+rad*cos(i*pi/3),y-rad*sin(i*pi/3)) for i in range(6)],z,c)

    def concrete(lo,hi,rows,width):
        count=round((hi-lo)/width)
        pitch=(hi-lo)/count
        box(((lo+hi)/2,(rows[-1]+rows[0])/2,-.01),
            (hi-lo,rows[-1]-rows[0],.218),tar)
        for row,(low,high) in enumerate(zip(rows,rows[1:])):
            light = 0 if high < 4.35 else (-10 if high < 4.98 else -21)
            if low < .4: light -= 9
            for k in range(count):
                x=lo+(k+.5)*pitch
                y=(low+high)*.5
                h=high-low
                value=67+light+rng.randint(-5,4)
                colour=''.join('%02x'%a for a in (value,value-2,value+1))
                box((x,y,-.137), (pitch-.016,h-.018,.046),(colour,3))
                patch(x,high-.016,-.1607,pitch-.019,.013,('504d50',3))
                if row>0:
                    # The marks from the old form ties catch a little mineral dust.
                    for s in (-1,1):
                        u=x+s*(pitch/2-.127)
                        tie(u,y,-.161,.027,tar)
                        tie(u,y-.006,-.162,.017,coal)
                for j in range(rng.randint(1,3)):
                    u=x+rng.uniform(-.35,.35)*pitch
                    top=high-.025
                    w=rng.uniform(.019,.063)
                    length=h*rng.uniform(.16,.74)
                    face([(u-w,top),(u+w,top),(u+.18*w,top-length),
                          (u-.46*w,top-length*.63)],-.1611-.0004*j,
                         ('373539',3) if high<4.35 else ('24232a',3))

    # Expansion joints and a cast lintel spanning the two shutter pockets.
    rows=(.006,.415,1.268,2.245,3.202,4.208)
    for left,right in ((-9.92,-7.734),(-2.232,2.266),(7.768,9.92)):
        concrete(left,right,rows,1.12)
        x=(left+right)*.5
        w=right-left
        box((x,.168,-.192),(w,.328,.067),coal)
        box((x,.334,-.195),(w,.028,.07),iron)
        patch(x,1.165,-.164,w,.162,red)
        patch(x,1.057,-.164,w,.019,paint)
        for j in range(8):
            u=x+rng.uniform(-.44,.44)*w
            a=rng.uniform(.017,.15)
            b=rng.uniform(.019,.1)
            face([(u,1.246),(u+a,1.246),(u+a*.38,1.246-b)],-.165-.00035*j,iron)
    concrete(-9.92,9.92,(4.208,4.963,5.387),1.43)
    box((0,5.435,-.092),(19.84,.096,.422),tar)
    box((0,5.493,-.051),(19.84,.020,.376),black)

    # A non-operable ventilation grille above the island. No light, latch
    # or interactable handle at the end of the route.
    box((.017,2.866,-.179),(2.709,1.185,.034),iron)
    box((.017,2.866,-.204),(2.571,1.069,.032),black)
    for j in range(9):
        y=2.389+.116*j
        part([(x,y+v,z) for x,v,z in ((-1.245,-.035,-.279),(-1.245,.034,-.219),
                                       (1.279,.034,-.219),(1.279,-.035,-.279))],
             [(0,1,2,3)],('464247',3))
        patch(.017,y-.041,-.279,2.524,.013,('5a504b',3))
    for offset in (-1.306,-.446,.446,1.306):
        box((.017+offset,2.866,-.248),(.053,1.18,.119),coal)
    box((.017,2.277,-.25),(2.834,.076,.194),iron)
    for s in (-1,1):
        for u in (1.924,8.049):
            x=.017+s*u
            box((x,2.059,-.187),(.127,4.102,.074),coal)
            for y in (.729,2.032,3.491):
                box((x,y,-.23),(.157,.123,.041),iron)
                tie(x,y,-.253,.027,wear)
            patch(x,1.395,-.227,.083,.158,cream)
            patch(x,1.333,-.228,.084,.032,red)

    # End-of-line protection bar bolted through the centre pier, with
    # rubbed ferric paint and two passive insets facing the island.
    box((.017,.803,-.203),(3.282,.228,.086),coal)
    box((.017,.803,-.261),(3.122,.178,.034),red)
    for side in (-1,1):
        u=.017+side*1.336
        patch(u,.803,-.279,.236,.092,('bd9678',3))
        for x in (u-.151,u+.151):
            tie(x,.803,-.28,.029,wear)
    for i in range(9):
        x=rng.uniform(-1.1,1.1)
        dx=rng.uniform(.034,.15)
        y=rng.uniform(.728,.861)
        face([(x-dx,y+.006),(x+dx,y-.002),(x+dx*.32,y-.021)],-.279-.00036*i,rust)

    for centre in (-4.983,5.017):
        # Both chambers are closed. Individual folded slats cast alternating
        # dark reveals without an emissive material or a transparent overlay.
        west=centre<0
        coats=('35353c','383940','35383c','394043') if west else (
               '433832','483b36','403937','463a36')
        box((centre,2.324,.095),(5.516,3.84,.095),black)
        for i in range(21):
            y=.409+i*.182
            c=(rng.choice(coats),3) if i<19 else coal
            section=((.001,.042),(.018,.009),(.146,.009),(.158,-.008),(.172,.016))
            for j,((a,z),(b,v)) in enumerate(zip(section,section[1:])):
                part([(centre-2.703,y+a,z),(centre-2.703,y+b,v),
                      (centre+2.703,y+b,v),(centre+2.703,y+a,z)],
                     [(0,1,2,3)],(tar,c,iron,coal)[j])
            if i%4==1:
                patch(centre+rng.uniform(-1.51,1.51),y+.119,.007,
                      rng.uniform(.31,1.22),.008,rust)
        # Steel foot rail with notches either side of each live beam.
        # The last live housing starts 0.5 mm in front of this datum and
        # reaches .391 m. Keep the rear of the rail above it.
        box((centre,.448,-.019),(5.413,.09,.148),iron)
        box((centre,.404,-.117),(5.391,.054,.061),coal)
        bottom=.005
        for lo,hi in ((-2.71,-2.027),(-1.573,1.573),(2.027,2.71)):
            box((centre+(lo+hi)/2,(bottom+.403)/2,-.018),
                (hi-lo,.403-bottom,.116),coal)
            patch(centre+(lo+hi)/2,.314,-.078,hi-lo-.025,.019,rust)
        for side in (-1,1):
            x=centre+side*2.70
            box((x,2.131,-.076),(.239,4.222,.294),coal)
            box((x,2.13,-.228),(.125,4.201,.036),iron)
            box((x,.369,-.162),(.337,.724,.291),rust)
            for h in (.123,.59,1.847,3.624):
                tie(x,h,-.309 if h<.724 else -.248,.037,wear)
            # Stationary locking dogs pass through the hem rail.
            x=centre+side*2.381
            box((x,.387,-.146),(.203,.392,.105),iron)
            box((x,.391,-.226),(.345,.142,.062),rust)
            tie(x,.391,-.259,.039,wear)
        box((centre,4.263,-.088),(5.806,.356,.424),coal)
        box((centre,4.101,-.266),(5.868,.059,.193),iron)
        patch(centre,4.278,-.301,5.668,.073,tar)
        for i in range(-6,7):
            patch(centre+i*.4,4.278,-.302,.337,.015,iron)


_north_end()
