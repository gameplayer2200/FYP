import bpy
import numpy as np
import sys

paths = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for p in paths:
    img = bpy.data.images.load(p, check_existing=False)
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape((h, w, 4))[:, :, :3]  # row 0 = bottom
    r, g, b = px[:, :, 0], px[:, :, 1], px[:, :, 2]
    # cyan glow: blue & green clearly above red
    mask = (b - r > 0.10) & (g - r > 0.06) & (b > 0.35)
    ys, xs = np.nonzero(mask)
    print(f"FILE {p} size={w}x{h} cyan_pixels={len(xs)}")
    if len(xs) == 0:
        continue
    # cluster by coarse grid (40px cells)
    cells = {}
    for x, y in zip(xs, ys):
        key = (x // 40, y // 40)
        cells.setdefault(key, []).append((x, y))
    top = sorted(cells.items(), key=lambda kv: -len(kv[1]))[:14]
    for (cx, cy), pts in top:
        ax = sum(q[0] for q in pts) / len(pts)
        ay = sum(q[1] for q in pts) / len(pts)
        print(f"  cluster n={len(pts):4d} at x={ax:.0f} y_from_top={h - ay:.0f} cell=({cx},{cy})")
    bpy.data.images.remove(img)
