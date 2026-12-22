# -*- coding: utf-8 -*-
# Cool phosphor multi-scale bloom for AFTERIMAGE-07 ghost renders (PIL + numpy)
from PIL import Image, ImageFilter
import numpy as np, os
OUT=r"C:\Users\xiaoming\AppData\Local\Temp\wuming_monster_v2"
def bloom(src,dst,thresh=0.50,strength=0.85):
    im=Image.open(os.path.join(OUT,src)).convert('RGB')
    arr=np.asarray(im).astype(np.float32)/255.0
    r,g,b=arr[...,0],arr[...,1],arr[...,2]
    lum=np.maximum(np.maximum(r,g),b)
    # cold glow selection: cyan/blue/violet dominant over red
    cool=np.clip((np.maximum(g,b)-r+0.02)*3.5,0,1)
    mask=np.clip((lum-thresh)/(1.0-thresh),0,1)**1.12 * cool
    hi=arr*mask[...,None]
    hi_img=Image.fromarray((hi*255).astype(np.uint8))
    glow=np.zeros_like(arr)
    for radius,weight in ((4,.22),(11,.34),(26,.42),(64,.40),(130,.30),(230,.18)):
        bl=np.asarray(hi_img.filter(ImageFilter.GaussianBlur(radius))).astype(np.float32)/255.0
        glow+=bl*weight
    # slightly tint the outer halo toward indigo/cyan
    tint=np.array([0.72,0.92,1.0],dtype=np.float32)
    glow=np.clip(glow*strength,0,0.92)*tint
    out=1.0-(1.0-arr)*(1.0-glow)
    out=np.clip(out,0,1)
    Image.fromarray((out*255+0.5).astype(np.uint8)).save(os.path.join(OUT,dst),optimize=True)
    print('GHOST BLOOMED',dst,os.path.getsize(os.path.join(OUT,dst)))
bloom('v15_dark_raw_front.png','v15_dark_front.png',0.50,0.78)
bloom('v15_dark_raw_hero.png','v15_dark_hero.png',0.50,0.80)
bloom('v15_dark_raw_close.png','v15_dark_close.png',0.48,0.72)
bloom('v15_portal_raw_wide.png','v15_portal_wide.png',0.52,0.70)
bloom('v15_portal_raw_side.png','v15_portal_side.png',0.52,0.70)
