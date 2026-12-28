import bpy
import bmesh
import math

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
# z histogram of outer radius on the left flank (x<0, |y|<0.05)
import collections
bands = collections.defaultdict(list)
for f in bm.faces:
    c = f.calc_center_median()
    if c.x < 0 and abs(c.y) < 0.05:
        r = math.hypot(c.x, c.y)
        if r > 0.08:
            bands[round(c.z, 2)].append(r)
for z in sorted(bands):
    rs = sorted(bands[z])
    if len(rs) < 50:
        continue
    n = len(rs)
    print(f"z={z:.2f} n={n:5d} r_p10={rs[n//10]:.3f} r_p50={rs[n//2]:.3f} r_p90={rs[int(n*0.9)]:.3f} r_p99={rs[int(n*0.99)]:.3f} r_max={rs[-1]:.3f}")
bm.free()
