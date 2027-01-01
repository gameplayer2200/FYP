"""Thin inspection-bay lining in MetroGameplay metres, looking toward -X.

The orange ceramic strips are part of the original tunnel atlas. Leave real
openings over those pixels. Their colour and power state remain with the
tunnel. The steelwork around the 03 distribution cabinet is in ServiceWay.
"""


def _south_lining():
    from random import Random
    layer('SouthLining')
    rng = Random(25704)
    wall = -37.532
    tar, seam, iron = ('19191f',3), ('28272d',3), ('39383c',3)
    steel, zinc, oxide = ('48464a',3), ('655d52',3), ('543834',3)

    def face(points,depth,c):
        part([(wall-depth,y,z) for z,y in points],[tuple(range(len(points)))],c)

    def panel(a,b,low,high,depth,c):
        face([(a,low),(b,low),(b,high),(a,high)],depth,c)

    def rail(a,b,low,high,depth,c,back=.003):
        # Folded fronts return into the masonry. Omit the buried back.
        v=[(wall-x,y,z) for x in (depth,back)
           for z,y in ((a,low),(b,low),(b,high),(a,high))]
        part(v,[(0,1,2,3)]+[(j,j+4,(j+1)%4+4,(j+1)%4) for j in range(4)],c)

    def stud(z,y,depth,r,c):
        face([(z+r*cos(i*pi/3),y+r*sin(i*pi/3)) for i in range(6)],depth,c)

    def cast(a,b,low,high,value,ties=False):
        # Formwork and edge spalling stay muted beneath the older steel bay.
        panel(a,b,low,high,.006,tar)
        n=max(1,round((b-a)/1.523))
        for i in range(n):
            l=a+(b-a)*i/n+.009
            r=a+(b-a)*(i+1)/n-.009
            v=value+rng.randint(-3,3)
            c=(''.join('%02x'%u for u in (v-3,v-1,v+3)),3)
            panel(l,r,low+.009,high-.009,.011,c)
            if not ties:
                continue
            panel(l,r,high-.022,high-.009,.0125,steel if value>48 else iron)
            for x in (l+.097,r-.097):
                stud(x,high-.119,.014,.023,seam)
            if rng.random()<.72:
                x=rng.uniform(l+.22,r-.18)
                length=rng.uniform(.14,.48)
                top=high-.022
                face([(x-.031,top),(x-.047,top-length*.51),(x,top-length),
                      (x+.063,top)],.013,('2d2c30',3))

    def infill(a,b):
        # Blank bays are closed down to the same dado as the switch room.
        cast(a,b,1.,2.245,53,True)
        panel(a,b,1.144,1.256,.015,oxide)
        panel(a,b,1.281,1.298,.015,('655144',3))
        n=max(1,round((b-a)/3))
        for i in range(n):
            u=a+(i+.5)*(b-a)/n
            for j in range(3):
                x=u+rng.uniform(-.31,.31)
                panel(x,x+rng.uniform(.04,.165),1.144,rng.uniform(1.159,1.204),
                      .016+j*.0005,iron)
        x=(a+b)/2
        rail(x-.093,x+.093,.867,3.612,.059,seam)
        rail(x-.054,x+.054,.865,3.62,.075,iron,.055)
        for y in (1.069,2.103,3.114):
            rail(x-.112,x+.112,y-.043,y+.043,.088,steel,.053)
            stud(x,y,.09,.022,zinc)

    for a,b in ((30.,60.30),(67.70,82.)):
        # Darker courses above the ventilated chase meet the unlit ceiling.
        for lo,hi,value,ties in ((.131,.92,49,False),(.92,1.,45,False),
                                 (2.245,3.159,56,True),(3.159,3.667,49,True),
                                 (3.667,4.015,40,False),(4.015,4.212,30,False)):
            cast(a,b,lo,hi,value,ties)
        rail(a,b,.131,.308,.087,seam)
        rail(a,b,.308,.336,.099,iron)
        rail(a,b,3.595,3.681,.071,seam)
        rail(a,b,3.681,3.699,.089,iron)
        rail(a,b,4.166,4.212,.033,tar)

        # Wrap the atlas strips, including the partial modules at each end.
        cursor=a
        for lamp in (30.54,40.54,50.54,60.54,70.54,80.54):
            lo=max(a,lamp-1.965)
            hi=min(b,lamp+1.965)
            if hi<=lo:
                continue
            if lo>cursor:
                infill(cursor,lo)
            rail(lo,hi,.931,1.,.038,seam)
            # The folded sill returns to the face of the reveal. Extending
            # it to the masonry put two different finishes on the same top.
            rail(lo,hi,.982,1.,.052,steel,.038)
            rail(lo,hi,2.245,2.321,.061,seam)
            rail(lo,hi,2.321,2.339,.076,iron)
            for l,r in ((lo-.09,lo),(hi,hi+.09)):
                if l>=a and r<=b:
                    rail(l,r,1.,2.245,.046,iron)
                    for y in (1.063,2.186):
                        stud((l+r)*.5,y,.048,.016,zinc)
            cursor=hi
        if cursor<b:
            infill(cursor,b)

        # Recessed cable route. Stop at the actual conduit elbows beside 03.
        end=59.424 if b<64 else b
        rail(a+.005,end-.005,.422,.804,.027,tar)
        rail(a,end,.413,.444,.084,iron)
        rail(a,end,.787,.833,.094,steel)
        for y,c in ((.495,seam),(.612,('4c3c37',3)),(.728,iron)):
            rail(a,end,y-.038,y+.038,.062,c,.027)
            panel(a,end,y+.014,y+.029,.064,steel)
        n=round((end-a)/2.415)
        for i in range(n+1):
            x=a+.076+(end-a-.152)*i/n
            rail(x-.046,x+.046,.402,.846,.109,iron,.061)
            for y in (.459,.774):
                stud(x,y,.111,.019,zinc)


_south_lining()
