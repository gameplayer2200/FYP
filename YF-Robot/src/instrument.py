"""YF field package. All layout dimensions in millimetres. Head and torso contain no borrowed models."""
def mm(x,y,z):return Vector((x*.001,y*.001,z*.001))
def perimeter(x,z,w,h,c):
    a=w*.5;b=h*.5
    return [(x+dx,z+dz) for dx,dz in [(-a+c,-b),(a-c,-b),(a,-b+c),(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c)]]
def front(b,n,m,shape,f,bk,k=.8):
    return plate(b,n,m,[(x*.001,z*.001) for x,z in shape],'Y',-f*.001,-bk*.001,k*.001)
def lid(b,n,m,p,f,bk,k=.8):
    return front(b,n,m,perimeter(*p),f,bk,k)
def face(b,n,m,levels,k=1.1):
    return loft(b,n,m,[[mm(x,-t,z) for x,z in perimeter(*args)] for t,*args in levels],k*.001)
def rim(b,n,m,layers,bev=.55):
    vs=[mm(x,-t,z) for t,*args in layers for x,z in perimeter(*args)]
    L=len(layers)*8
    return mesh(b,n,m,vs,[(j+i,j+(i+1)%8,(j+8+(i+1)%8)%L,(j+8+i)%L) for j in range(0,L,8) for i in range(8)],bev*.001)
def plugs(b,items,r=3.2):
    for x,f,z in items:bolt(b,'insert',mm(x,-f,z),(0,-1,0),r*.001)
def wire(b,n,m,pts,r):
    return hose(b,n,m,[mm(x,-f,z) for x,f,z in pts],r*.001)
def optics():
    b='head'
    # Off-axis split prism helmet, asymmetric optical bench. Left-hand replaceable cassette.
    face(b,'Optical bench','graphite',[(79,0,1891,221,165,17),(111,0,1894,226,170,20),(127,-3,1891,200,157,21)],2.2)
    rim(b,'Front cushion','rubber',[(112,-4,1891,220,164,22),(136,-5,1891,210,153,21),(137,-5,1891,194,139,16),(115,-5,1891,194,136,16)],1.2)
    # Glass prism is narrower at the bottom, cantilevered under the brow.
    front(b,'Projector bulkhead','navy',[(-110,1934),(-84,1974),(29,1974),(59,1944),(54,1831),(29,1812),(-81,1812),(-108,1845)],147,114,2.5)
    rim(b,'Prism cradle','blue',[(133,-26,1892,158,167,29),(154,-26,1892,157,157,30),(157,-26,1892,137,139,29),(139,-26,1892,129,137,21)],1.1)
    rim(b,'Prism raw bevel','steel',[(151,-26,1892,137,140,27),(158,-26,1892,130,132,24),(158,-26,1892,120,122,23),(146,-26,1892,120,122,24)],.75)
    lid(b,'Aperture underlay','black',(-26,1892,125,126,27),152,137)
    def arc(n,m,cx,cz,rad,width,start,end,f,back,k=.24,N=34):
        rings=[]
        for i in range(N+1):
            a=radians(start+(end-start)*i/N)
            rings.append([mm(cx+r*cos(a),-q,cz+r*sin(a)) for r,q in [(rad-width,back),(rad,back),(rad,f),(rad-width,f)]])
        loft(b,n,m,rings,k*.001)
    # Three unconnected focus sectors with indexing notches, operable iris and raised light seals.
    for i in range(3):
        a=120*i
        arc('Iris lock','graphite',-26,1892,59,10,a-22,a+89,163,151)
        arc('Iris scale','alloy',-26,1892,55,1.5,a-16,a+59,163.4,162)
        arc('Index tab','lime' if i==0 else 'steel',-26,1892,60,8,a+62,a+77,164,161)
    for f,r,inn,m in [(160,49,44,'steel'),(159,44,39,'black'),(157,39,36,'copper'),(157,36,33,'cyan')]:
        tube(b,'Collimator',m,mm(-26,-151,1892),mm(-26,-f,1892),r/1000,inn/1000,.00042,64)
    ball(b,'Convex sampler','tint',mm(-26,-153,1892),(.033,.009,.033))
    # Instrument reticle forms a luminous broken vertical lozenge, with a solid centre.
    lid(b,'Receiver','glass',(-26,1892,25,49,10),163.1,160,.55)
    lid(b,'Focus filament','cyan',(-26,1892,9,38,4),163.85,162,.25)
    for sign in (-1,1):
        for j in range(4):
            lid(b,'Fringe','alloy',(-26+sign*(15+3*j),1892,1,18-3*j,.4),162.4-.75*j,157,.13)
    for j in range(9):
        a=radians(116+j*5)
        box(b,'Focus vernier','ceramic',mm(-26+53*cos(a),-163.42,1892+53*sin(a)),(.0039 if j%4==0 else .002,.0005,.00066),0,(0,-a,0))
    # Signal-processing block, angled shield, cooling comb and auxiliary aiming channel
    front(b,'ADC','steel',[(48,1834),(94,1834),(110,1860),(110,1953),(97,1967),(44,1967),(56,1943)],139,98,1.44)
    front(b,'Trigger','lime',[(47,1950),(54,1905),(102,1905),(111,1917),(111,1955),(94,1971),(52,1971)],149,133,1.4)
    lid(b,'Dark slides','black',(80,1935,43,47,6),151,147,.7)
    for i in range(4):
        lid(b,'Filter slot','amber' if i==3 else 'steel',(81,1920+10*i,29,4,1),153,151,.42)
    lid(b,'Audio port','navy',(79,1870,50,57,7),146,135,1.1)
    for i in range(5):
        front(b,'Thermal exhaust','black',[(62,1849+i*8),(87,1853+i*8),(94,1859+i*8),(69,1855+i*8)],147.6,145,.4)
    plugs(b,[(-88,155,1937),(-88,155,1847),(34,155,1847),(34,155,1937),(103,149,1952)],3.7)
    # Anodised fold-over hood; crisp double cut and unapologetically exposed underside.
    hood=[(-120,-58),(-112,-149),(-80,-181),(9,-181),(38,-168),(79,-163),(105,-144),(111,-74),(88,-48)]
    plate(b,'Hood rubber','rubber',[(x/1000,y/1000) for x,y in hood],'Z',1.964,1.976,.002)
    plate(b,'Visor brim','blue',[(x/1000,y/1000) for x,y in hood],'Z',1.974,1.986,.0023)
    front(b,'Peak ID pad','navy',[(-73,1972),(2,1972),(2,1984),(-73,1984)],182,177,.6)
    mark(b,'Optical contract','YF    /    PARALLAX',mm(-35,-182.2,1978),(0,-1,0),.0054)
    for s in (-1,1):
        plate(b,'Lateral shield','navy',[(v*.001,z*.001) for v,z in [(-65,1843),(-129,1857),(-144,1920),(-142,1959),(-118,1981),(-60,1973)]],'X',s*.106,s*.119,.0016)
        for z in (1881,1928):bolt(b,'Side port',mm(s*119,-110,z),(s,0,0),.0047)
    wire(b,'Fibre return','red',[(78,120,1842),(81,116,1803),(102,84,1801),(99,24,1835)],4.8)
    wire(b,'Guard','graphite',[(-111,67,1891),(-122,110,1887),(-117,143,1845),(-84,158,1810),(-25,151,1801),(22,139,1819),(37,117,1825)],5.2)

def survey():
    b='chest'
    # Cast impact tray. The radiometer pack and sample magazine slide into separate rails.
    face(b,'Keel mounting','steel',[(78,0,1574,338,256,25),(98,0,1574,338,256,25),(118,0,1575,323,238,23)],2.3)
    lid(b,'Shelf liner','black',(0,1576,313,234,22),127,105,1.9)
    for s in (-1,1):
        poly=[(s*x,z) for x,z in [(116,1450),(170,1484),(170,1677),(149,1700),(133,1697),(142,1647),(140,1510),(110,1470)]]
        front(b,'Side slide','navy',poly,146,90,1.85)
        for z in [1497,1662]:
            lid(b,'Stay','graphite',(s*157,z,26,38,5),158,130,1.5)
            plugs(b,[(s*157,158,z)],5.8)
    # Asymmetrical optical sampling bed. Open frame with a three-dimensional camshaft behind the scale.
    x=-34
    face(b,'Spectrometer • power train','graphite',[(116,x,1579,222,215,30),(151,x,1579,228,212,31),(171,x,1579,204,204,34)],2.6)
    rim(b,'Instrument bezel','blue',[(145,x,1580,234,215,34),(176,x,1580,218,210,40),(185,x,1580,211,202,40),(185,x,1580,187,170,28),(163,x,1580,174,161,27)],1.9)
    rim(b,'Gauge lining','alloy',[(179,x,1580,187,170,28),(183,x,1580,184,166,27),(183,x,1580,177,159,24),(174,x,1580,175,157,22)],.65)
    lid(b,'Deep well','black',(x,1580,182,163,25),174,159,1.1)
    # A mechanical, three-layer scanning comb mounted at 23 degrees. No display or borrowed icon.
    for j in range(11):
        u=-73+j*14.6
        h=52-16*max(0,(abs(u)-52)/20)
        box(b,'Iris plates','steel' if j%3==0 else 'graphite',mm(x+u,-176,1585),(.009,.006,h*.002),.00095,(0,.0,.19))
    for j in range(3):
        u=-62+41*j
        front(b,'Parallax blade','navy',[(x+u-7,1536),(x+u+29,1635),(x+u+53,1635),(x+u+17,1536)],183,177,1.1)
        front(b,'Emitter drain','tint',[(x+u-2,1540),(x+u+31,1630),(x+u+46,1630),(x+u+13,1540)],185,182,.46)
        for i in range(7):
            a=x+u+3+4.36*i;z=1548+12*i
            front(b,'Return bar','cyan' if i<([4,6,2][j]) else 'steel',[(a,z),(a+10,z),(a+12,z+5),(a+2,z+5)],185.62,184,.18)
    lid(b,'Tag recess',( 'rubber'),(x,1518,112,19,4),182,174,.75)
    mark(b,'Field name','F L U X    /    0 4',mm(x,-182.4,1518),(0,-1,0),.007)
    for xx in [x-66,x+66]:
        plugs(b,[(xx,185,1499),(xx,185,1661)],3.65)
    # The cartridge is removable by an over-centre lock on the right front.
    front(b,'Magazine','navy',[(69,1493),(101,1474),(140,1491),(147,1648),(116,1686),(75,1686)],164,115,2.1)
    front(b,'Tag yellow','lime',[(76,1541),(104,1520),(140,1539),(143,1657),(119,1687),(75,1687)],171,153,1.25)
    front(b,'Lock grip','graphite',[(83,1632),(134,1632),(135,1656),(115,1677),(83,1677)],175,166,1.2)
    for z in [1640,1648,1656]:
        lid(b,'Knurl','rubber',(107,z,38,4,1),176.5,174,.48)
    mark(b,'YF mark','YF',mm(108,-171.35,1601),(0,-1,0),.028,'black')
    mark(b,'Lab issue','LAB  /  04',mm(108,-171.37,1575),(0,-1,0),.0078,'graphite')
    for i in range(12):
        w=(1,2,1,3,2,4,2,3,1,1,3,1)[i]
        box(b,'Asset scan','graphite',mm(89+3.45*i,-171.24,1558),(.000645*w,.00022,.011))
    plugs(b,[(87,171,1620),(130,171,1546)],3.1)
    for j in range(3):
        lid(b,'Fork contact','copper',(91+j*15,1514,8,19,2),168,152,.7)
    # A pair of structural hoops and radio lead form a broken protective outline.
    wire(b,'Front grab','graphite',[(-159,147,1607),(-173,168,1610),(-170,184,1660),(-120,195,1701),(-66,184,1705),(-51,151,1692),(-51,124,1687)],7.7)
    wire(b,'Lower rail','steel',[(153,139,1525),(161,163,1510),(122,179,1465),(39,186,1459),(13,170,1467),(7,142,1478)],7.35)
    wire(b,'Control line','red',[(-153,142,1555),(-167,154,1500),(-131,155,1457),(-96,133,1437),(-78,83,1460)],5.7)
    wire(b,'Power lead','rubber',[(-148,134,1579),(-179,148,1521),(-164,147,1468),(-105,135,1430),(-64,70,1461)],7.8)
    for x1 in (-96,94):
        lid(b,'3 point latch','black',(x1,1701,47,19,5),130,83,.95)
        rod(b,'Hinge','alloy',mm(x1-17,-133,1702),mm(x1+17,-133,1702),.005,.0008)

