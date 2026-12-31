"""Old island paving, in MetroGameplay metres (world Y minus 93.9).

The original tunnel is the collision surface. The inset begins at the inside
edge of each PlatformEdge strip. All detail is matte and above the tunnel's
94.0309 m deck, below the 94.042 m tactile setts.
"""


def make_island_paving():
    from math import exp
    from random import Random

    layer('IslandPaving')
    rng = Random(31807)
    west, east = -49.941, -45.159
    paving, scuffs = .13254, .1338
    gap = .005
    rubber = ('1d1c23', 3)
    seam = ('25242b', 3)
    oxide = ('503c36', 3)
    oxidised = ('644637', 3)
    pewter = ('665f5c', 3)
    iron = ('44404a', 3)
    pale = ('918c80', 3)
    pitch = (east-west) / 6

    def patch(points, level, colour):
        # XZ clockwise produces an upward normal after the axis conversion.
        if sum(x*v-z*u for (x,z),(u,v) in zip(points,points[1:]+points[:1])) > 0:
            points = points[::-1]
        part([(x,level,z) for x,z in points], [tuple(range(len(points)))], colour)

    def sheet(x,z,w,h,level,colour):
        a,b = w*.5,h*.5
        patch([(x-a,z-b),(x-a,z+b),(x+a,z+b),(x+a,z-b)],level,colour)

    def tone(x,z,edge):
        # Muted pools under the entrance and the southbound canopy; dirtier
        # iron dust near the service stairs, broken wall and carriage brake end.
        def pool(at,width):
            return exp(-((z-at)/width)**2)
        cool = pool(114,7)+pool(130,8)+.45*pool(151,4)
        rust = pool(51,10)+.6*pool(77,7)+pool(173,10)
        apron = pool(130.6,2)+pool(160,2)+pool(55.65,2)+pool(169.6,2)
        drift = 2*sin(z*.43+x*.18)+1.5*cos(z*.83-x*.25)
        value = rng.randrange(-4,5)+drift+5*apron-(6 if edge else 0)
        if rng.random()<.05:
            value += rng.choice((-7,8))
        rgb = (48+value+9*rust,46+value+9*cool-2*rust,53+value+12*cool-7*rust)
        return (''.join('%02x' % (3*round(t/3)) for t in rgb),3)

    # Keep the palette finite even on a 151 m run of weathered concrete.
    palettes = {}
    def tile(column, z0, z1, damaged):
        if z1-z0<.045:
            return
        l=west+column*pitch+gap
        r=l+pitch-2*gap
        a,b=z0+gap,z1-gap
        x,z=(l+r)/2,(a+b)/2
        key = (int(z/3), column in (0,5))
        if key not in palettes:
            palettes[key] = tuple(tone(x,z,key[1]) for _ in range(3))
        col=rng.choice(palettes[key])
        clear = a
        if damaged and b-a>.37:
            # A spalled corner with exposed aggregate and an irregular lip.
            w,d=rng.uniform(.049,.153),rng.uniform(.042,.16)
            patch([(l,a+d),(l,b),(r,b),(r,a),(l+w,a),(l+w*.43,a+d*.56)],
                  paving,col)
            patch([(l,a),(l,a+d),(l+w*.43,a+d*.56),(l+w,a)],paving,
                  oxide if column in (0,5) else ('393643',3))
            patch([(l+.003,a+d),(l+w*.43,a+d*.56),(l+w,a+.005),
                   (l+w*.45,a+d*.7)],scuffs,('5a514c',3))
            clear = a+d+.005
        else:
            sheet(x,z,r-l,b-a,paving,col)
        if b-a<.66:
            return
        if rng.random()<.16:
            # Feather a few edges rather than putting black borders on every slab.
            half = (b-a)*rng.uniform(.43,.94)*.5
            lo,hi = max(clear,z-half),z+half
            sheet(l+.006,(lo+hi)*.5,.012,hi-lo,scuffs,('4c4950',3))
        if column in (0,5) and rng.random()<.36:
            # Rain / iron traces stop short of the separate tactile band.
            s=1 if column==0 else -1
            x0=l+.02 if s==1 else r-.02
            size=rng.uniform(.09,.35)
            patch([(x0,z-.25),(x0,z+.31),(x0+s*size*.35,z+.11),
                   (x0+s*size*.93,z+.09),(x0+s*size,z-.04),
                   (x0+s*size*.24,z-.15)],scuffs,oxide)
            for j in range(2):
                u=x0+s*(size+.023+j*.049)
                sheet(u,z-.027+j*.043,.028,.017,scuffs,oxidised)
        elif rng.random()<.052:
            # A few hairline splits, tapering away from the joint.
            points=[(r,z-.2),(r-.105,z-.08),(r-.18,z-.102),
                    (r-.21,z+.013),(r-.41,z+.1)]
            for i,((u,v),(q,t)) in enumerate(zip(points,points[1:])):
                patch([(u,v),(q,t),(q,t+.010-.002*i),(u,v+.012-.002*i)],
                      scuffs,seam)

    # Changes in bond and expansion joints follow the actual station bays.
    spans=(40.,53.65,57.65,69.,81.,94.,107.,119.,128.6,132.6,145.,158.,
           162.,167.6,171.6,182.,191.)
    # Grout fills the gaps only. A continuous underlay 0.62 mm beneath
    # the slabs made the whole island compete for depth at grazing angles.
    for k in range(7):
        l,r = max(west,west+k*pitch-gap),min(east,west+k*pitch+gap)
        sheet((l+r)*.5,(spans[0]+spans[-1])*.5,r-l,spans[-1]-spans[0],paving,seam)
    for i,(a,b) in enumerate(zip(spans,spans[1:])):
        apron=i in (1,8,11,13)
        count=round((b-a)/(.80 if apron else 1.26))
        run=(b-a)/count
        for col in range(6):
            first=run*.5 if col%2 and not apron else run
            x = west+(col+.5)*pitch
            sheet(x,a+gap*.5,pitch-2*gap,gap,paving,seam)
            sheet(x,b-gap*.5,pitch-2*gap,gap,paving,seam)
            z=a
            for j in range(count+1):
                end=min(a+first+run*j,b)
                if end < b-.001:
                    sheet(x,end,pitch-2*gap,2*gap,paving,seam)
                tile(col,z,end,rng.random()<.093)
                z=end
        if i:
            for lo,hi,c in ((-.0215,-.0155,rubber),(-.0155,-.0085,iron),
                            (-.0085,.0215,rubber)):
                sheet(-47.55,a+(lo+hi)*.5,east-west,hi-lo,.1355,c)

    def drain(x,z):
        # Cut the throat and ribs into the same plane as the cast frame.
        # There is no stack of nearly coincident rectangles under the slots.
        top = .1355
        for w,d,inner_w,inner_d,c in ((.55,.43,.524,.404,rubber),
                                      (.524,.404,.44,.314,iron)):
            for side in (-1,1):
                sheet(x,z+side*(d+inner_d)*.25,w,(d-inner_d)*.5,top,c)
                sheet(x+side*(w+inner_w)*.25,z,(w-inner_w)*.5,inner_d,top,c)
        for side in (-1,1):
            v = z+side*.084
            left = x-.22
            for j in range(-4,5):
                u = x+.048*j
                sheet((left+u-.011)*.5,v,u-.011-left,.146,top,('18171c',3))
                sheet(u,v,.022,.146,top,iron)
                left = u+.011
            sheet((left+x+.22)*.5,v,x+.22-left,.146,top,('18171c',3))
        sheet(x,z,.44,.022,top,('524d52',3))
        for s in (-1,1):
            for t in (-1,1):
                sheet(x+s*.235,z+t*.175,.019,.018,top+.0015,pewter)

    # Drain covers are deliberately outside the centre walking line.
    for x,z in ((-46.35,45.52),(-48.74,64.31),(-48.74,88.42),
                (-46.35,105.35),(-48.74,119.63),(-46.35,138.22),
                (-48.74,154.77),(-46.35,174.56),(-48.74,187.66)):
        drain(x,z)

    # Short hinged nosings join the three wide crossings to the paving.
    # The boarding ramp at 169.60 starts at the tile itself. Its edge needs
    # no extra plate. End each strip exactly at the fold, not under it.
    for x,z0,d in ((east,130.6,1),(west,55.65,-1),(west,160.,-1)):
        width = 2.609 - .81321257*3
        def join(u0,u1,v0,v1,c,lift=0):
            def corner(u,v):
                return x+d*u, .133+.015*u/width+lift, z0+v
            pts = [corner(u0,v0),corner(u0,v1),corner(u1,v1),corner(u1,v0)]
            part(pts,[(0,1,2,3) if d>0 else (3,2,1,0)],c)
        join(0,width,-1.9685,1.9685,rubber)
        for i in range(4):
            v=(i-1.5)*.896
            join(.005,width-.004,v-.441,v+.441,iron,.001)
            join(.014,.023,v-.427,v+.427,pewter,.0019)
            for j in range(-4,5):
                t=v+j*.076
                join(.048,width-.024,t-.012,t+.012,seam,.002)
            for e in (-1,1):
                t=v+e*.388
                join(.067,.092,t-.012,t+.012,rubber,.0019)
                join(.071,.088,t-.008,t+.008,pewter,.0028)
        for e in (-1,1):
            t=e*1.883
            join(.004,width,t-.0855,t+.0855,iron,.001)
            join(.017,width,t-.0205,t+.0205,('a6814b',3),.0022)

    # Worn chevrons face the actual crossing, away from the walking line. They
    # are small and grey to remain distinct from the dynamic chalk trail.
    for x,z,s in ((-49.16,55.65,-1),(-45.92,130.6,1),(-49.16,160.,-1),
                  (-45.92,169.60,1)):
        for j in (-1,1):
            u=x+s*.088*j
            for t in (-1,1):
                off=.027 if j==1 and t==1 else .007
                patch([(u+s*(.041-off),z+t*off),(u+s*(.104-off),z+t*off),
                       (u-s*.075,z+t*.205),(u-s*.14,z+t*.205)],.1355,
                      pale if j==1 else ('6c6863',3))


make_island_paving()
