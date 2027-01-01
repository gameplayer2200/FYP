"""South approach, track bed and service strips. Local to MetroGameplay.

The level owns the flat collision plane at .1309. Thin inset faces follow
that plane. No added volumes over the ramps, the berth or the pump opening.
"""


def service_way():
    from random import Random

    layer("ServiceWay")
    rng = Random(19663)
    tar, coal, iron = ('17161c',3), ('24232b',3), ('45434a',3)
    rust, zinc, bronze = ('543932',3), ('666265',2), ('976940',3)

    def flat(x, z, w, d, top, c):
        a,b = w/2,d/2
        part([(x-a,top,z-b),(x-a,top,z+b),(x+a,top,z+b),(x+a,top,z-b)],
             [(0,1,2,3)],c)

    # Tie positions agree with the fasteners of RunningRails. Keep the
    # rail channels darker than the tiled safety island on both sides.
    for mid, end in ((-52.533,191.), (-42.533,166.14)):
        west = mid < -48
        spans = ((53.65,57.65),(158.,162.)) if west else ((128.6,132.6),)
        xside = -56.291 if west else -38.777
        flat(mid, (29.54+end)/2, 4.61, end-29.54, .13181, tar)
        # The outer drain reaches the edge of the rail bed. The old gap
        # exposed the joins between successive pieces of the tunnel floor.
        outside = xside + (-1.2265 if west else 1.2265)
        inside = mid + (-2.305 if west else 2.305)
        flat((outside+inside)/2, (29.54+end)/2, abs(inside-outside),
             end-29.54, .13181, coal)
        for j in range(65):
            a,b=29.54+j*2.5,min(end,29.54+(j+1)*2.5)
            if a>=end: break
            z=(a+b)/2
            d=b-a
            skip_tie=any(u-.16 < z < v+.16 for u,v in spans)
            # Stop the two thin strips at both edges of the sleeper. They
            # used to continue under its backing with only 0.2 mm clearance.
            def strip(x,w,margin,c):
                if skip_tie:
                    flat(x,z,w,d-2*margin,.1338,c)
                    return
                length=d*.5-margin-.2025
                for side in (-1,1):
                    flat(x,z+side*(.2025+length*.5),w,length,.1338,c)

            # Individual casts, recessed drainage strip along the centre.
            for sign in (-1,1):
                cast = rng.choice(('27272d','2a272d','28272d','292629','302a2c'))
                flat(mid+sign*1.185,z,2.22,d-.038,.13250,(cast,3))
                flat(mid+sign*1.8,z,.58,d-.016,.13317,('1c191e',3))
                strip(mid+sign*1.535,.068,.0275,rust)
                strip(mid+sign*.099,.022,.021,iron)
                tile = rng.choice(('383534','39363a','343538','343039','37343a'))
                flat(xside+sign*.61,z,1.201,d-.016,.13257,(tile,3))
            if skip_tie:
                continue
            hue=rng.choice(('3d3635','37333a','403934','393339','3b3737'))
            flat(mid,z,4.431,.405,.134,tar)
            flat(mid,z,4.376,.321,.1355,(hue,3))
            flat(mid,z-.15,4.362,.021,.1363,iron)
            for sign in (-1,1):
                flat(mid+sign*1.79,z,.81,.219,.1369,coal)
                flat(mid+sign*2.148,z,.086,.178,.1377,rust)
            # Rodding access is flush with the service walk. Sparse cream
            # ticks belong along the wall, never across the live track.
            if j%4==1 and (west or abs(z-64)>2):
                x=xside+(-.43 if west else .43)
                flat(x,z,.55,.94,.13325,tar)
                flat(x,z,.496,.872,.13407,iron)
                for k in range(-4,5):
                    flat(x,z+k*.091,.419,.05,.13521,coal)
                flat(x+(-.32 if west else .32),z-.31,.057,.227,.13341,bronze)

    # The cabinet feet and the two stair flights stand on the continuation
    # of the island. No new collision, the bridge and stairs have their own.
    flat(-47.55,34.77,5.345,10.46,.13184,tar)
    for i in range(8):
        z=40-(i+.5)*1.3075
        for k in range(5):
            flat(-47.55+(k-2)*1.012,z,.997,1.289,.13262,
                 (rng.choice(('40393b','39353a','3d3a3f','413839')),3))
        for sign in (-1,1):
            x = -47.55+sign*2.60
            flat(x,z,.124,1.28,.13268,iron)
            flat(x,z,.065,1.215,.13364,bronze)
    # The top shadow ends at the track, the stair patch begins at its lip.
    for x,z,w,d in ((-46.17,31.55,2.84,3.39),(-47.,39.09,1.27,1.22),
                    (-46.1,33.8425,1.26,1.195)):
        flat(x,z,w,d,.13410,coal)

    # A recessed steel supply bay at the former obstruction. Cabinet faces
    # west, south is screen-right. Keep the repeater against the original
    # brickwork near 109.68, clear of the pipe riser and wall damage decal.
    for x,z in ((-37.94,64),(-38.1,109.68)):
        flat(x-.038,z,.742,3.011,.13349,coal)
        flat(x-.005,z,.649,2.872,.13417,tar)
    box((-37.55,1.913,64),(.031,3.56,7.27),coal)
    for k in range(-4,5):
        u=64+k*.8
        for j in range(4):
            c=rng.choice(('494849','4a4746','434146','474444')) if j>0 else '373637'
            box((-37.577,.593+j*.858,u),(.027,.841,.781),(c,3))
        box((-37.596,.252,u),(.031,.169,.796),iron)
        box((-37.595,1.184,u),(.017,.122,.792),('68392e',3))
        box((-37.595,1.285,u),(.017,.035,.792),('987355',3))
    for sign in (-1,1):
        for offset in (1.608,3.62):
            u=64+sign*offset
            box((-37.644,1.941,u),(.126,3.625,.134),iron)
            box((-37.712,1.941,u),(.027,3.607,.057),('625850',3))
            box((-37.701,.301,u),(.185,.335,.233),coal)
            for h in (.417,1.662,2.85,3.57):
                tube((-37.725,h,u),(-37.742,h,u),.019,zinc,6)
        u=64+sign*2.67
        box((-37.641,2.179,u),(.093,.956,1.30),iron)
        box((-37.697,2.179,u),(.026,.842,1.194),tar)
        for i in range(8):
            box((-37.731,1.824+i*.099,u),(.052,.048,1.154),('534c4d',3))
        box((-37.82,2.929,64+sign*.722),(.491,.065,.093),iron)
    box((-37.718,3.688,64),(.301,.123,7.483),('575056',2))
    box((-37.723,3.60,64),(.275,.055,7.455),tar)
    # A shielded inspection lamp. The two low ducts either side of the
    # plinth enter the wall and continue south toward switchboard 03.
    box((-38.028,2.872,64),(.311,.106,1.94),iron)
    box((-38.032,2.81,64),(.311,.037,1.83),tar)
    box((-38.031,2.769,64),(.232,.057,1.61),('b8afa0',5))
    for dz in (-.817,-.589,.589,.817):
        box((-38.032,2.766,64+dz),(.251,.089,.037),coal)
    for i, c in enumerate((('864c39',3),('635552',2),('54494c',3))):
        h=.469+i*.152
        x=-37.89
        tube((x,h,59.54),(x,h,62.84),.048,c,9)
        tube((x,h,59.54),(-37.55,h,59.54),.049,c,9)
        for z in (59.54,60.67,62.29):
            tube((x,h,z-.047),(x,h,z+.047),.071,iron if i>0 else bronze,8)
        for z in (60.67,62.29):
            box((-37.721,h,z),(.235,.136,.086),coal)


service_way()
