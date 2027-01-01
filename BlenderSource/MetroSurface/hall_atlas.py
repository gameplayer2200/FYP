"""Metro enamel/tile atlas. Python with Pillow and Windows system fonts."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import random,os,math,argparse
out=Path(__file__).resolve().parents[2]/"Assets/Art/Props/MetroSurface"
font=Path(os.environ['WINDIR'])/'Fonts'/'msyhbd.ttc'
def txt(d,x,y,sz,s,c='#e8eee4'):d.text((x,y),s,font=ImageFont.truetype(str(font),sz),anchor='mm',fill=c)

# In mesh order, IDs 24..31. The old atlas uses four columns and HallSigns uses two.
signs=[('站务窗口','STATION OFFICE'),('02  上层检修','MAINTENANCE'),
       ('调度室','CONTROL'),('03  南行通道','POWER ROOM'),
       ('西侧泵房','PUMP ROOM'),('B  返回站台','PLATFORM'),
       ('设备间','SERVICE'),('线路隔离','CAUTION')]
accents=['#7ee9de','#7ee9de','#ff7164','#ffa035']

def save_signs():
 # Draw from the font outlines at twice the final size, one cell at a time.
 k=8*2
 atlas=Image.new('RGB',(4096,4096))
 fonts={size:(ImageFont.truetype(str(font),size),ImageFont.truetype(str(font),size*k))
        for size in (36,19)}
 for i,(primary,secondary) in enumerate(signs):
  cell=Image.new('RGB',(256*k,128*k),'#091922')
  draw=ImageDraw.Draw(cell)
  accent=accents[i%4]
  draw.rectangle((5*k,5*k,251*k-1,123*k-1),outline=accent,width=4*k)
  for line,y,size,ink in [(primary,46,36,'#e8eee4'),(secondary,93,19,accent)]:
   # A larger font has different hinted advances. Preserve the original
   # middle anchor, baseline and per-glyph advances in the 256x128 grid.
   source,outline=fonts[size]
   mx,my=source.getbbox(line,anchor='mm')[:2]
   lx,ly=source.getbbox(line,anchor='ls')[:2]
   x0,baseline=128+mx-lx,y+my-ly
   for j,ch in enumerate(line):
    offset=source.getlength(line[:j+1])-source.getlength(ch)
    draw.text((round((x0+offset)*k),baseline*k),ch,font=outline,anchor='ls',fill=ink)
  # Area averaging preserves solid colours and the exact integer frame edges.
  atlas.paste(cell.resize((2048,1024),Image.Resampling.BOX),((i%2)*2048,(i//2)*1024))
 atlas.save(out/'HallSigns.png')

if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--signs-only', action='store_true',help='Write only HallSigns.png')
 args=parser.parse_args()
 save_signs()
 if args.signs_only:raise SystemExit(0)

rng=random.Random(1307)
im=Image.new('RGB',(1024,1024)); light=im.copy()
# Each paint is a 128px tile. Secondary shade controls visibility on backup power.
chips=[
('162531','05090D'),('263A46','090D11'),('495860','10151A'),('788185','181E24'),
('145354','041717'),('207577','0A2729'),('BC792E','57320C'),('E49C42','97602A'),
('75F9F7','51F2FC'),('FFF2C9','FFEFC4'),('F03328','ED2117'),('822C30','260B09'),
('384043','0C0F11'),('273033','090B0F'),('305260','0B1920'),('25343C','0A0F13'),
('584C40','15110B'),('BFB696','504B39'),('161820','030304'),('506369','10161A'),
('577D83','162126'),('452D23','100804'),('B73527','4D0E09'),('EFE6D3','837866')]
def color(h):return tuple(bytes.fromhex(h))
def scale(c,d):return tuple(max(0,min(255,n+d)) for n in c)
for i,(a,b) in enumerate(chips):
 x=i%8*128;y=i//8*128
 for canvas,t,lv in [(im,a,1),(light,b,.2)]:
  d=ImageDraw.Draw(canvas);p=color(t)
  d.rectangle((x,y,x+127,y+127),p)
  if i in [8,9,10]:continue
  for k in range(610):
   xx=x+rng.randrange(124); yy=y+rng.randrange(124)
   d.rectangle((xx,yy,xx+rng.randint(1,3),yy+rng.randint(0,2)),scale(p,int(lv*rng.randrange(-11,11))))
  if i in [12,13,14,15,16,19]:
   for j in range(1,127,32 if i in (14,19) else 64):
    for dx in (0,1):
     q=scale(p,int(lv*(-24 if not dx else 9)))
     d.line((x+j+dx,y,x+j+dx,y+127),q);d.line((x,y+j+dx,x+127,y+j+dx),q)
   for j in range(30):
    xx=x+rng.randrange(118);yy=y+rng.randrange(100)
    d.rectangle((xx,yy,xx+rng.randint(1,7),yy+rng.randint(1,22)),scale(p,int(lv*rng.randrange(-10,8))))
d=ImageDraw.Draw(im)
for i,(a,b) in enumerate(signs):
 x=(i%4)*256;y=384+i//4*128
 col=accents[i%4]
 d.rectangle((x,y,x+255,y+127),'#091922'); d.rectangle((x+5,y+5,x+250,y+122),outline=col,width=4)
 txt(d,x+128,y+46,36,a);txt(d,x+128,y+93,19,b,col)
# clock, faceplate, stamped ticket, rotary dial
for i in range(4):
 x=128+256*i;y=768
 d.rectangle((x-128,640,x+127,895),'#142027')
 if i!=2:
  d.ellipse((x-125,y-125,x+125,y+125),fill=('#e4efd9' if i!=3 else '#202731'),outline='#838a87',width=5)
  for j in range(60 if i!=3 else 10):
   a=math.tau*j/(60 if i!=3 else 10)
   def pt(r):return (x+math.sin(a)*r,y-math.cos(a)*r)
   if i==3:
    u,v=pt(83);d.ellipse((u-18,v-18,u+18,v+18),'#9c9b89');txt(d,u,v,23,str(j),'#172330')
   else:d.line((pt(111),pt(88 if j%5==0 else 104)),fill='#142027',width=7 if j%5==0 else 2)
  if i==1:
   d.line((pt(0),pt(91)),'#c73020',9);txt(d,x,y+45,23,'− 0.7 A','#061924')
  if i==3:txt(d,x,y,38,'07','#fcd79a')
 else:
  d.rectangle((x-127,y-127,x+126,y+126),'#edbd6a')
  d.rectangle((x-119,y-119,x+119,y+119),outline='#622b25',width=6)
  txt(d,x,y-70,41,'返 程 票','#50252a');txt(d,x,y,56,'00:00','#50252a');txt(d,x,y+66,22,'MTR    000000','#50252a')
light.paste(im.crop((0,384,1024,896)),(0,384))
im.save(out/'HallTiles.png');light.save(out/'HallLight.png')
