"""Static illumination for station architecture. Run inside interchange.py."""
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from math import ceil
import zlib
import struct
def illuminate(folder,cache,parts,lamps):
    # Blender axes are (Unity X, Unity Z, relative height).
    width=2048
    pixels=bytearray(width*width*3)
    polys=[];pts=[];tiles=[];lookup={}
    for item in parts:
        key=item['key']
        if item['kind']!='metal':continue
        ob=bpy.data.objects[key];m=ob.data
        lookup[key]=[None]*len(m.polygons)
        base=len(pts)
        pts.extend([v.co+ob.location for v in m.vertices])
        for face in m.polygons:
            indices=tuple(base+i for i in face.vertices)
            polys.append(indices)
            a,b,c,d=[pts[i] for i in indices]
            w=max(1,ceil((b-a).length*5)); h=max(1,ceil((d-a).length*5))
            tiles.append((key,face.index,a,b-a,d-a,face.normal.copy(),w,h))
    rays=BVHTree.FromPolygons(pts,polys)
    lights=[]
    for v in lamps:
        lights.append((Vector((v['x'],v['z'],v['y']-99.03)),v['reach'],v['intensity'],Vector([x/255 for x in bytes.fromhex(v['color'])])))
    tiles.sort(key=lambda a:-a[-1])
    x=0;y=0;row=0
    for key,index,a,u,v,n,w,h in tiles:
        if x+w+2>=width:x=0;y+=row+2;row=0
        assert y+h+2<width,(key,y)
        row=max(h,row)
        lo=(x+1.5)/width;hi=(x+w+.5)/width
        bottom=(y+1.5)/width;top=(y+h+.5)/width
        lookup[key][index]=((lo,bottom),(hi,bottom),(hi,top),(lo,top))
        dirs=[(n+d*.78).normalized() for d in [u.normalized(),-u.normalized(),v.normalized(),-v.normalized()]]
        mid=a+.5*(u+v)
        candidates=[z for z in lights if (z[0]-mid).length < z[1]+(u+v).length*.51 and (z[0]-mid).dot(n)>0]
        uv0=a+n*.031
        for j in range(h):
            b=uv0+v*((j+.5)/h)
            for i in range(w):
                p=b+u*((i+.5)/w)
                occ=0
                for direction in dirs:
                    hit=rays.ray_cast(p,direction,2.5)[3]
                    if hit!=None:occ+=1-hit/2.5
                ambient=.31+.115*n.z
                red=ambient*.65;green=ambient*.95;blue=ambient*1.08
                for center,reach,intensity,col in candidates:
                    delta=center-p;dist=delta.length
                    if dist>reach or dist<.04:continue
                    incidence=max(0,delta.dot(n)/dist)
                    if incidence<.001:continue
                    visible=rays.ray_cast(p,delta.normalized(),dist-.042)[0]==None
                    k=(1-dist/reach)**1.7*intensity*(.22+.87*incidence)*(.98 if visible else .115)
                    red+=k*col.x;green+=k*col.y;blue+=k*col.z
                factor=140*(1-.194*occ)
                ofs=((y+j+1)*width+x+i+1)*3
                pixels[ofs:ofs+3]=bytes([int(min(255,max(0,factor*q))) for q in (red,green,blue)])
            edge=((y+j+1)*width+x)*3
            pixels[edge:edge+3]=pixels[edge+3:edge+6]
            edge+=3*(w+1)
            pixels[edge:edge+3]=pixels[edge-3:edge]
        for dst,src in [(y,y+1),(y+h+1,y+h)]:
            d=(dst*width+x)*3;s=(src*width+x)*3
            pixels[d:d+(w+2)*3]=pixels[s:s+(w+2)*3]
        x+=w+2
    print("Baked texel rows",y+row+2)
    for key,tex in lookup.items():
        m=bpy.data.objects[key].data
        layer=m.uv_layers.new(name='Irradiance')
        with (cache/('Hall_'+key+'.lit')).open('wb') as f:
            for tr in m.loop_triangles:
                for i in reversed(tr.loops):
                    uv=tex[tr.polygon_index][i%4]
                    layer.data[i].uv=uv
                    f.write(struct.pack('<ff',*uv))
    # PNG stores first line at top. Texture samples are linear, not sRGB.
    def chunk(tag,payload):
        return struct.pack('>I',len(payload))+tag+payload+struct.pack('>I',zlib.crc32(tag+payload))
    stream=b''.join(b'\0'+pixels[i*width*3:(i+1)*width*3] for i in reversed(range(width)))
    (folder/'HallIrradiance.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',width,width,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(stream,7))+chunk(b'IEND',b''))
illuminate(root/'Assets/Art/Props/MetroSurface',out,parts,lamps)

