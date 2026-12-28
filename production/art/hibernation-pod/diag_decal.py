import bpy
import bmesh
import math
import collections

SRC_GLB = r"C:\Users\xiaoming\Downloads\AI实验室营地3D.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC_GLB)
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00015)
bm.faces.ensure_lookup_table()
uv_layer = bm.loops.layers.uv.active

# region: left flank lower decal
sel = []
for f in bm.faces:
    c = f.calc_center_median()
    if c.x < -0.095 and abs(c.y) < 0.06 and 0.10 < c.z < 0.21:
        sel.append(f)
print("faces in lower-left region:", len(sel))
r_hist = collections.Counter()
for f in sel:
    c = f.calc_center_median()
    r_hist[round(math.hypot(c.x, c.y), 4)] += 1
for r, n in sorted(r_hist.items()):
    if n >= 20:
        print(f"  r={r:.4f} n={n}")

# separate by r shells
for r_lo, r_hi, label in [(0.1100, 0.1125, "inner/base"), (0.1125, 0.1160, "outer/decal")]:
    fs = []
    for f in sel:
        c = f.calc_center_median()
        r = math.hypot(c.x, c.y)
        if r_lo <= r < r_hi:
            fs.append(f)
    print(f"SHELL {label}: faces={len(fs)}")
    if not fs:
        continue
    # uv bbox
    us, vs = [], []
    for f in fs:
        for l in f.loops:
            us.append(l[uv_layer].uv.x); vs.append(l[uv_layer].uv.y)
    print(f"  uv u[{min(us):.3f},{max(us):.3f}] v[{min(vs):.3f},{max(vs):.3f}]")
    xs = [f.calc_center_median().x for f in fs]
    ys = [f.calc_center_median().y for f in fs]
    zs = [f.calc_center_median().z for f in fs]
    print(f"  x[{min(xs):.4f},{max(xs):.4f}] y[{min(ys):.4f},{max(ys):.4f}] z[{min(zs):.4f},{max(zs):.4f}]")
bm.free()
