"""Relay cabinet at the south approach. Place on the floor, +Z to the aisle.

One fixed mesh with no interaction, at Unity scale, to be compiled in the
MetroReverse/hardparts.py namespace. The sign points south (-X with yaw 270).
"""


def _south_feeder():
    layer('SouthFeeder')
    iron, zinc, trim = ('403e45',2), ('696260',2), ('908675',2)
    copper, brass = ('9c5943',7), ('96683c',7)
    rubber, opening = ('28242a',3), ('13131b',3)
    oxide, oxide_dark, oxide_light = '813f34', '582c2c', 'a15843'
    cabinet, folded, well = '666253', '888271', '3b3936'
    cream, ivory, paper, lamp = 'c3b494', 'd1c2a5', 'c5af88', ('d7bd8b',5)
    yellow, mark = 'bf893c', '30282b'

    def panel(x,y,z,w,h,d,colour,cut=.019,b=.005):
        # An eight-sided steel stamping, top surface at z.
        a,t = w*.5, h*.5
        r = min(cut, .72*a, .72*t)
        b = min(b, .66*r, .43*d)
        points = []
        rings = [(z-d,0), (z-b,0), (z,b)] if b else [(z-d,0),(z,0)]
        for depth,k in rings:
            u,v,s = a-k,t-k,r-.5*k
            for i,j in ((u,s-v),(u,v-s),(u-s,v),(s-u,v),(-u,v-s),
                        (-u,s-v),(s-u,-v),(u-s,-v)):
                points.append((x+i,y+j,depth))
        faces = [tuple(reversed(range(8))),tuple(range(len(points)-8,len(points)))]
        for i in range(0,len(points)-8,8):
            for j in range(8):
                q,e = i+j,i+(j+1)%8
                faces.append((q,e,e+8,q+8))
        part(points,faces,colour)

    def stencil(x,y,z,w,h,c):
        part([(x+i*w/2,y+j*h/2,z) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))],
             [(0,1,2,3)], c)

    def stripe(x,y,s,t,z,w,c):
        f = .5*w/math.hypot(s-x,t-y)
        a,b = (y-t)*f,(s-x)*f
        part([(x-a,y-b,z),(s-a,t-b,z),(s+a,t+b,z),(x+a,y+b,z)],[(0,1,2,3)],c)

    def stud(x,y,z):
        tube((x,y,z-.003),(x,y,z+.007),.013,zinc,6,.011)
        stripe(x-.006,y-.003,x+.006,y+.003,z+.0078,.003,opening)

    def duct(points,r,c,n=7):
        pts = list(map(V,points))
        vertices, faces = [], []
        for i,p in enumerate(pts):
            axis = (pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            if not i:
                norm = X if abs(axis.x)<.8 else Z
            norm = (norm-axis*norm.dot(axis)).normalized()
            other = axis.cross(norm)
            for j in range(n):
                a = j*(2*pi/n)
                vertices.append(p+r*(cos(a)*norm+sin(a)*other))
                k,q = i*n+j,i*n+(j+1)%n
                if i:
                    faces.append((k-n,q-n,q,k))
        faces.extend((tuple(reversed(range(n))),tuple(range(len(vertices)-n,len(vertices)))))
        part(vertices,faces,c)

    # Pedestal and painted double skin. The front has no buttons, lever or
    # illuminated sockets which could be mistaken for the actual main breaker.
    box((0,.047,-.011),(2.493,.094,.518),iron)
    box((0,.114,-.014),(2.56,.062,.546),well)
    panel(0,.679,.217,2.446,1.104,.47,iron,.042,.016)
    box((0,1.244,-.006),(2.581,.081,.582),oxide_dark)
    box((0,1.29,-.011),(2.544,.038,.553),oxide)
    for side in (-1,1):
        u = side*1.203
        box((u,.68,.228),(.064,1.068,.059),zinc)
        for y in (.191,1.168):
            stud(u,y,.257)
        box((side*1.12,.027,.203),(.231,.054,.2),cabinet)
        for y in (.294,.985):
            box((side*1.217,y,-.045),(.04,.101,.297),folded)
    for i,u in enumerate((.777,0,-.777)):
        panel(u,.671,.25,.763,1.018,.051,rubber,.027,.008)
        panel(u,.674,.276,.726,.986,.041,cabinet if i!=1 else oxide,.023,.011)
        for y in (.271,1.034):
            box((u+.356,y,.277),(.046,.137,.043),iron)
            box((u+.355,y,.299),(.029,.063,.012),trim)
            stud(u-.32,y,.276)
        # Plain air intake with rain eyebrows and a narrow folded return.
        count = 5 if i<2 else 12
        stencil(u,.282+(count-1)*.024,.277,.554,count*.048+.021,opening)
        for j in range(count):
            y=.282+j*.048
            box((u,y,.287),(.554,.023,.038),folded if i!=1 else oxide_light,
                Matrix.Rotation(radians(18),3,'X'))
        for k in range(4):
            a = u-.263+.154*k
            stencil(a,.192+.004*(k%2),.277,.086-.01*i,.006,well)
            stencil(a+.03,.205,.277,.018,.006,oxide_dark)
    # Broken paint and corner wear follow the edges rather than the display.
    for j in range(10):
        x=1.05-j*.223
        stencil(x,1.263,.286,.04+.022*cos(8*j),.007,oxide_light)
        stencil(x+.026,1.253,.286,.012,.006,well)

    # Raised enamel danger plaque with a painted lightning bolt.
    x = .777
    panel(x,.826,.286,.52,.474,.016,'45413e',.028,.004)
    for size,z,c in ((.221,.287,mark),(.196,.288,yellow)):
        part([(x+size*cos(a),.774+size*sin(a)*1.05,z)
              for a in (pi/2,pi*7/6,pi*11/6)],[(0,1,2)],c)
    part([(x+a,.795+b,.289) for a,b in ((0,.099),(-.05,.099),(-.005,.014),
          (-.06,.014),(.035,-.084),(.008,-.017),(.041,-.017))],
         [(0,1,2,5,6),(2,3,4,5)],mark)
    # A single-line feeder chart on the central door, with earthing symbols.
    panel(0,.825,.289,.603,.502,.022,oxide_dark,.017,.005)
    stencil(0,.826,.29,.557,.46,paper)
    stencil(0,1.007,.291,.56,.079,mark)
    for k in range(6):
        stencil(.211-k*.034,1.007,.292,.021,.029,cream)
    for k in range(3):
        stencil(-.158,1.03-k*.021,.292,.166,.007,cream)
    stripe(.206,.907,-.206,.907,.292,.016,oxide)
    for u in (.185,0,-.185):
        stripe(u,.914,u,.852,.293,.009,mark)
        stripe(u,.79,u+.042,.845,.293,.011,mark)
        stripe(u,.79,u,.682,.293,.009,mark)
        for j in range(3):
            stencil(u,.682-j*.019,.294,.094-j*.027,.007,mark)
        for y in (.852,.79):
            stencil(u,y,.294,.024,.024,oxide_dark)
            stencil(u,y,.295,.011,.011,cream)

    # Ivory bushings, exposed bus rail and a conduit to the wall riser.
    box((.693,1.354,-.071),(1.014,.094,.32),oxide_dark)
    box((.693,1.402,-.069),(1.037,.036,.327),zinc)
    for i,x in enumerate((.347,.678,1.009)):
        # Continuous stacked porcelain skirts with a single back-to-front seam.
        profile = [(1.426,.069),(1.47,.069)]
        for j in range(4):
            y=1.476+j*.081
            profile.extend(((y,.107),(y+.018,.107),(y+.066,.057)))
        profile.append((1.819,.057))
        v=[]; f=[]
        for level,(y,r) in enumerate(profile):
            for j in range(8):
                a=j*pi/4
                v.append((x+r*cos(a),y,-.04+r*sin(a)))
                if level:
                    k,t=level*8+j,level*8+(j+1)%8
                    f.append((k-8,k,t,t-8))
        part(v,f,ivory)
        tube((x,1.416,-.04),(x,1.461,-.04),.091,iron,8,.081)
        tube((x,1.8,-.04),(x,1.912,-.04),.06,brass,8,.049)
        box((x,1.865,.019),(.126,.058,.066),copper)
        # Insulated cable over the rear lip of each bushing.
        duct([(x,1.852,-.04),(x,1.951,-.04),(x,2.012,-.081),
              (x,2.035,-.153),(x,2.016,-.224),(x,1.958,-.26),
              (x,1.262,-.26)],.027,rubber,6)
    box((.678,1.865,.071),(.832,.042,.041),copper)
    for i in (0,1):
        x = 1.304+i*.106
        z = -.158+.195*i
        duct([(x,0,z),(x,1.532-i*.276,z),(x-.023,1.584-i*.276,z),
              (x-.083,1.609-i*.276,z),(1.156,1.609-i*.276,z),
              (1.11,1.58-i*.276,z),(1.11,1.405-i*.276,z)],
             .037,iron if i else copper)
        for y in (.04,.67,1.112):
            tube((x,y,z),(x,y+.057,z),.052,zinc,8)
    for y in (.286,.978):
        box((1.328,y,-.056),(.257,.051,.291),well)

    # A rigid cantilever points towards the south service room. The original
    # wall is on the -Z side. The right side of the visible face is local -X.
    for x in (-.211,-1.115):
        box((x,1.61,-.133),(.085,.669,.137),iron)
        box((x,1.335,-.132),(.151,.101,.206),zinc)
    panel(-.661,1.91,.011,1.48,.74,.242,iron,.066,.019)
    panel(-.661,1.91,.031,1.437,.691,.043,oxide,.056,.011)
    panel(-.661,1.91,.048,1.392,.648,.027,cream,.044,.006)
    panel(-.661,1.91,.055,1.363,.618,.018,'472425',.04,.005)
    box((-.661,2.286,-.115),(1.476,.047,.352),oxide_dark)
    box((-.661,2.309,-.115),(1.452,.02,.343),oxide)
    for i in (-1,1):
        box((-.661+i*.345,2.257,.045),(.633,.024,.028),lamp)
    for j,bits in enumerate(('1110111','1011011')):
        u = -.181-j*.269
        for bit,(a,b,w,h) in zip(bits,((0,.162,.183,.054),(.089,.079,.051,.16),
                (-.089,.079,.051,.16),(0,0,.183,.051),(.089,-.079,.051,.16),
                (-.089,-.079,.051,.16),(0,-.162,.183,.054))):
            if bit=='1':
                stencil(u+a,1.906+b,.057,w,h,('e0cfaa',5))
    # Deep red edge visible at grazing angles. No point light or bloom.
    stencil(-.641,1.91,.057,.009,.426,oxide_light)
    stencil(-.874,1.91,.057,.337,.093,('e0cfaa',5))
    part([(-1.013,1.706,.057),(-1.285,1.91,.057),(-1.013,2.114,.057)],
         [(2,1,0)],('e0cfaa',5))

    # Screen-printed characters on the north edge of the diagram cabinet.
    panel(-.778,1.003,.285,.588,.194,.022,'393437',.018,.004)
    def glyph(u,strokes):
        for path in strokes:
            for (a,b),(d,e) in zip(path,path[1:]):
                stripe(u+.0078*(8-a),1.003+.0078*(8-b),
                       u+.0078*(8-d),1.003+.0078*(8-e),.287,.009,ivory)
    glyph(-.57,[[(4,1),(1,7)],[(2.8,4.2),(2.8,15)],[(5,5),(15,5)],
                [(7.4,1.4),(7.4,10)],[(12.4,1.4),(12.4,10)],[(4.6,10),(15.7,10)],
                [(8,11.3),(5,15)],[(11.4,11.3),(15,15)]])
    glyph(-.706,[[(2,12),(2,3.6),(14,3.6),(14,11),(2,11)],
                 [(2,7.3),(14,7.3)],[(8,1),(8,13),(9,14.4),(14,14.4),(15,12)]])
    glyph(-.844,[[(1.8,15.3),(1.8,1.9),(14.2,1.9),(14.2,15.3)],[(1.8,14.2),(14.2,14.2)],
                 [(5.6,5.7),(10.4,5.7),(10.4,10.4),(5.6,10.4),(5.6,5.7)]])
    glyph(-.98,[[(1.2,1.9),(6,1.9),(6,6.3),(1.2,6.3),(1.2,1.9)],
                [(4.1,6.3),(4.1,13.2)],[(4.1,9.5),(6.2,9.5)],[(1.3,8),(1.3,14)],
                [(.6,14),(6.6,12.3)],[(10.1,.9),(7.4,5.3)],[(9.3,2.4),(14.6,2.4),(11.8,6),(6.7,9.6)],
                [(8.4,4.4),(11.8,7.1),(15.7,9.2)],[(8.1,15),(8.1,9.8),(14.6,9.8),(14.6,15)],
                [(8.1,14.3),(14.6,14.3)]])


_south_feeder()
