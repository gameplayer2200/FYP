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
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00015)
bm.edges.ensure_lookup_table()
bm.faces.ensure_lookup_table()

b_edges = [e for e in bm.edges if len(e.link_faces) == 1]
print("boundary edges total:", len(b_edges))
# group boundary edges into loops via shared verts
adj = {}
for e in b_edges:
    for v in e.verts:
        adj.setdefault(v.index, []).append(e)
seen = set()
loops = []
for e in b_edges:
    if e.index in seen:
        continue
    stack = [e]
    seen.add(e.index)
    comp = []
    while stack:
        ce = stack.pop()
        comp.append(ce)
        for v in ce.verts:
            for ne in adj[v.index]:
                if ne.index not in seen:
                    seen.add(ne.index)
                    stack.append(ne)
    loops.append(comp)

loops.sort(key=len, reverse=True)
print("boundary loops:", len(loops), "sizes>=4:", sum(1 for c in loops if len(c) >= 4))
print("idx  edges  xmin..xmax  ymin..ymax  zmin..zmax  cx,cy,cz  meanR")
for li, comp in enumerate(loops):
    if len(comp) < 4:
        continue
    xs, ys, zs = [], [], []
    for e in comp:
        for v in e.verts:
            xs.append(v.co.x); ys.append(v.co.y); zs.append(v.co.z)
    cx, cy, cz = sum(xs)/len(xs), sum(ys)/len(ys), sum(zs)/len(zs)
    mr = sum(math.hypot(x, y) for x, y in zip(xs, ys))/len(xs)
    print(f"{li:2d} {len(comp):5d}  x[{min(xs):+.3f},{max(xs):+.3f}] y[{min(ys):+.3f},{max(ys):+.3f}] z[{min(zs):.3f},{max(zs):.3f}] c=({cx:+.3f},{cy:+.3f},{cz:.3f}) r={mr:.3f}")
bm.free()
