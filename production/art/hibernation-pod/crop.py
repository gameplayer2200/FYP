import bpy
import numpy as np
import sys

# usage: crop.py -- src out x0 y0 x1 y1 scale   (coords in top-left origin)
args = sys.argv[sys.argv.index("--") + 1:]
src, out = args[0], args[1]
x0, y0, x1, y1, sc = [int(a) for a in args[2:7]]
img = bpy.data.images.load(src, check_existing=False)
w, h = img.size
px = np.empty(w * h * 4, dtype=np.float32)
img.pixels.foreach_get(px)
px = px.reshape((h, w, 4))
# convert top-origin to bottom-origin
by0 = h - y1
by1 = h - y0
crop = px[by0:by1, x0:x1, :]
ch, cw = crop.shape[0], crop.shape[1]
big = np.repeat(np.repeat(crop, sc, axis=0), sc, axis=1)
o = bpy.data.images.new("crop", width=cw * sc, height=ch * sc, alpha=True)
o.pixels.foreach_set(big.ravel())
o.filepath_raw = out
o.file_format = 'PNG'
o.save()
print("saved", out, cw * sc, ch * sc)
