import bpy
import bmesh
import math
import collections

GLB = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Props\LabCustom\hibernation_pod.glb"
S = 3.3742

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=GLB)
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH' and 'Body' in o.name][0]
bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00005)
bm.faces.ensure_lookup_table()
bm.edges.ensure_lookup_table()

sel = []
for f in bm.faces:
    c = f.calc_center_median()
    if c.x < -0.095 * S and abs(c.y) < 0.06 * S and 0.10 * S < c.z < 0.21 * S:
        sel.append(f)
print("exported faces in lower-left decal region:", len(sel), "(raw had 44019)")
r_hist = collections.Counter()
for f in sel:
    c = f.calc_center_median()
    r_hist[round(math.hypot(c.x, c.y) / S, 3)] += 1
for r, n in sorted(r_hist.items()):
    print(f"  r_raw={r:.3f} n={n}")

# boundary edges in region
bsel = set()
for f in sel:
    for e in f.edges:
        if len(e.link_faces) == 1:
            bsel.add(e)
print("boundary edges among selected faces:", len(bsel))
for e in list(bsel)[:25]:
    for v in e.verts:
        print(f"   bv raw=({v.co.x/S:+.4f},{v.co.y/S:+.4f},{v.co.z/S:.4f}) r={math.hypot(v.co.x,v.co.y)/S:.4f}")
bm.free()
