"""Print enamel station plates and deterministic multi-scale wear masks, from scratch."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np
dest=Path(__file__).resolve().parents[2]/'Assets/Art/Props/MetroReverse'
dest.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(217)
def band(n):
    a=rng.standard_normal((n,n)).astype('float32')
    return np.array(Image.fromarray(a).resize((1024,1024),Image.Resampling.BICUBIC))
def clamp(x):return np.clip(128+40*x,0,255).astype('uint8')
v=band(1024)
Image.fromarray(np.stack([clamp(v),clamp(.72*band(8)+.6*band(16)+.47*band(32)+.39*band(64)+.32*band(128)+.29*band(256)+.18*v),clamp(band(128)+.48*band(512)+.39*band(8))],axis=2)).save(dest/'Wear.png')
im=Image.new('RGB',(2048,1024),'#162328')
def plate(i,label,back='#183139',ink='#eddcbb',sub='',face='msyhbd.ttc'):
    w,h=512,256
    tile=Image.new('RGB',(w,h),back);d=ImageDraw.Draw(tile)
    d.rectangle((9,9,w-10,h-10),outline=ink,width=3)
    for x in (22,489):
        for y in (23,232):d.ellipse((x-4,y-4,x+4,y+4),'#342e25')
    def txt(s,y,size,f):
        ft=ImageFont.truetype('C:/Windows/Fonts/'+f,size)
        while d.textlength(s,ft)>445:
            size-=2;ft=ImageFont.truetype('C:/Windows/Fonts/'+f,size)
        bb=d.textbbox((0,0),s,font=ft)
        d.text((256-(bb[0]+bb[2])/2,y-(bb[1]+bb[3])/2),s,font=ft,fill=ink)
    txt(label,105 if sub else 128,134 if sub else 205,face)
    if sub:txt(sub,198,39,'consolab.ttf')
    im.paste(tile.resize((256,128),Image.Resampling.LANCZOS),((i%8)*256,(i//8)*128))
plate(0,'失 物 招 领','#bff5d6','#12211f')
plate(1,'检修廊桥  ↑',sub='MAINTENANCE  /  03')
plate(2,'回 程  00','#a33821','#ffffdd','TRANSFER')
plate(3,'避 难 柜','#1a5b54','#beffeb','SHELTER')
plate(4,'换线记录','#efb96a','#281413','02:17  /  RELAY')
plate(5,'配 线','#632319','#ffd999','RELAY')
plate(6,'←  失物厅',sub='LOST PROPERTY')
plate(7,'禁止下轨','#822e1e','#fff0cd','LIVE RAIL')
for i in range(1,33):plate(i+7,'%02d'%i,'#182625' if i not in (9,17,20) else '#923a21','#e6dbc1',face='arialbd.ttf')
plate(40,'回 程  票','#9f3821','#f4e4b9','00 / 02:17')
plate(41,'值班记录','#d5c9ad','#172225','M-03 / 02:17')
plate(42,'归 途  ↓','#143133','#cdfaf4','TRANSFER 00')
plate(43,'03','#182e33','#b7cac7',face='arialbd.ttf')
plate(44,'取 号','#35665a','#ebf9e5','CLAIM')
plate(45,'站钟调度','#17362c','#ceffe3','SWITCHBOARD')
plate(46,'转运线  ←','#183439','#c4f2da','STAFF ONLY')
for i,c in enumerate("AB"):plate(47+i,c,"#15271f","#fcdfab",face="arialbd.ttf")
for i in range(33,45):plate(i+16,str(i),face='arialbd.ttf')
im.save(dest/'Plates.png')
