"""Print the Metro surface sign and enamel atlas. Run with Python + Pillow on Windows."""
from pathlib import Path
from PIL import Image, ImageFont, ImageDraw, ImageFilter
import random
import os

base = Path(__file__).resolve().parents[2] / "Assets/Art/Props/MetroSurface"
base.mkdir(parents=True, exist_ok=True)
face = Path(os.environ.get("WINDIR","C:/Windows")) / "Fonts" / "msyhbd.ttc"
latin = face.parent / "arialbd.ttf"
# station.py specifies UVs in this 2048 x 1024 grid, including the small
# switchboard label in slot 6. Only the raster density changes.
scale = 2
sample = 4 * scale
ink = "#E7F3E7"
aqua = "#65E2DE"
orange = "#FF9745"
navy = "#0B1B25"
paper = Image.new('RGB',(2048*scale,1024*scale),navy)
pen = ImageDraw.Draw(paper)
rng = random.Random(317)

def pixels(rect):
    x,y,r,b = rect
    return x*scale,y*scale,(r+1)*scale-1,(b+1)*scale-1

def box(rect,c):
    pen.rectangle(pixels(rect),fill=c)

def print_mask(mask,x,y,c):
    size = (mask.width*scale//sample,mask.height*scale//sample)
    # Smooth just the printed coverage at high magnification. Paint chips,
    # frame geometry and emissive controls retain their exact original edges.
    coverage = mask.resize(size,Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(.55))
    paper.paste(c,(x*scale,y*scale),coverage)

def label(x,y,s,h,c=ink,font=face):
    # Keep the original hinted baseline and pen advances. At larger sizes
    # Arial's spacing changes enough to shift the last letters by several pixels.
    ref = ImageFont.truetype(str(font),h)
    outline = ref.font_variant(size=h*sample)
    left,top,right,bottom = ref.getbbox(s,anchor='ls')
    pad = 3
    mask = Image.new('L',((right-left+2*pad)*sample,(bottom-top+2*pad)*sample))
    draw = ImageDraw.Draw(mask)
    for i,ch in enumerate(s):
        advance = ref.getlength(s[:i+1])-ref.getlength(ch)
        pos = (round((pad-left+advance)*sample),(pad-top)*sample)
        draw.text(pos,ch,font=outline,anchor='ls',fill=255)
    print_mask(mask,x+left-pad,y-pad,c)

def arrow(x,y,d,c):
    pts = [(-14,45),(14,45),(14,-7),(35,14),(51,-2),(0,-53),(-51,-2),(-35,14),(-14,-7)]
    for _ in range(d):
        pts=[(-b,a) for a,b in pts]
    mask = Image.new('L',(112*sample,112*sample))
    mid = 56*sample+sample//2
    ImageDraw.Draw(mask).polygon([(mid+a*sample,mid+b*sample) for a,b in pts],fill=255)
    print_mask(mask,x-56,y-56,c)

def sign(i,code,title,sub,d,col):
    u=(i%2)*1024
    v=(i//2)*192
    box((u+2,v+2,u+1021,v+189),"#0B1A24")
    box((u+9,v+9,u+1014,v+16),col)
    box((u+13,v+24,u+204,v+178),col)
    label(u+42,v+58,code,92,navy,latin)
    label(u+245,v+33,title,77)
    label(u+249,v+127,sub,34,col,latin)
    box((u+842,v+36,u+845,v+166),"#557078")
    arrow(u+929,v+104,d,ink)
    for x in (u+6,u+1017):
        pen.ellipse(pixels((x-2,v+94,x+2,v+98)),fill="#627075")

sign(0,"02","上层检修","MAINTENANCE   /   2F",0,aqua)
sign(1,"01","归途站台","PLATFORM   /   EXIT",0,aqua)
sign(2,"03","主配电室","POWER ROOM   /   SOUTH",0,orange)
sign(3,"02","上层副闸","AUXILIARY BREAKER",0,aqua)
sign(4,"01","归途站台","PLATFORM   /   EXIT",3,aqua)
sign(5,"03","主电闸","MAIN BREAKER",2,orange)
# Service label on the existing switchboard.
box((0,576,159,767),orange)
box((6,582,153,761),navy)
label(16,590,'MTR',22,ink,latin)
label(14,621,'03',89,orange,latin)
box((16,698,138,701),orange)
label(14,712,'主配电',32,ink)
for x in range(92,141,9):box((x,592,x+3,604),orange)
sign(7,"01","归途站台","PLATFORM   /   EXIT",1,aqua)
# Paint chips, in linear strips with independent emissive response.
chips = [
 ("#162432","#070E15"),("#364956","#14212B"),("#647582","#273440"),
 ("#206062","#0A292E"),("#D78038","#92461F"),("#9BB5AF","#3F5453"),
 ("#10161C","#040609"),("#68E2DE","#52DEDB"),("#F9F1CC","#FFF3D1"),
 ("#EB8752","#FF6F28"),("#7E4538","#3C1D1A"),("#27353B","#101817")
]
for i,(c,_) in enumerate(chips):
    x=i*166
    box((x,768,x+165,1023),c)
    for j in range(80):
        xx,yy=rng.randrange(x,x+162),rng.randrange(770,1022)
        box((xx,yy,xx+rng.choice((1,2,3)),yy),rng.choice((c,"#28333A")))
emission = paper.copy()
draw = ImageDraw.Draw(emission)
for i,(_,c) in enumerate(chips):
    draw.rectangle(pixels((i*166,768,i*166+165,1023)),fill=c)
paper.save(base/'MetroSurface.png')
emission.save(base/'MetroSurfaceLight.png')

