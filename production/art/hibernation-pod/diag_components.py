import bpy
import bmesh
import math
import os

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
print("RAW faces:", len(bm.faces), "verts:", len(bm.verts))
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00015)
bm.verts.ensure_lookup_table()
bm.faces.ensure_lookup_table()
print("After weld faces:", len(bm.faces))

# connected components
faces_list = list(bm.faces)
for fi, f in enumerate(faces_list):
    f.index = fi
edge_map = {}
for fi, f in enumerate(faces_list):
    for e in f.edges:
        edge_map.setdefault(e, []).append(fi)

visited = [False] * len(faces_list)
comps = []
for start in range(len(faces_list)):
    if visited[start]:
        continue
    stack = [start]
    visited[start] = True
    comp = []
    while stack:
        fi = stack.pop()
        comp.append(fi)
        for e in faces_list[fi].edges:
            for nb in edge_map[e]:
                if not visited[nb]:
                    visited[nb] = True
                    stack.append(nb)
    comps.append(comp)

comps.sort(key=len, reverse=True)
print("TOTAL comps:", len(comps))

def stats(comp):
    xs, ys, zs = [], [], []
    for fi in comp:
        c = faces_list[fi].calc_center_median()
        xs.append(c.x); ys.append(c.y); zs.append(c.z)
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs),
            sum(xs)/len(xs), sum(ys)/len(ys), sum(zs)/len(zs))

print("=== comps with >= 20 faces (idx, faces, xmin xmax ymin ymax zmin zmax, cx cy cz) ===")
for ci, comp in enumerate(comps):
    if len(comp) < 20:
        continue
    s = stats(comp)
    print(f"#{ci:3d} f={len(comp):6d} x[{s[0]:+.3f},{s[1]:+.3f}] y[{s[2]:+.3f},{s[3]:+.3f}] z[{s[4]:.3f},{s[5]:.3f}] c=({s[6]:+.3f},{s[7]:+.3f},{s[8]:.3f})")

print("=== small comps (<20 faces) count:", sum(1 for c in comps if len(c) < 20))
bm.free()
