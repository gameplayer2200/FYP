import bpy
import bmesh
import math

GLB = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Props\LabCustom\hibernation_pod.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=GLB)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in meshes:
    print("OBJ", o.name, "tris", len(o.data.loop_triangles) if o.data.loop_triangles else "n/a", "verts", len(o.data.vertices))

obj = [o for o in meshes if 'Body' in o.name][0]
bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00005)
bm.edges.ensure_lookup_table()
b_edges = [e for e in bm.edges if len(e.link_faces) == 1]
print("Body boundary edges:", len(b_edges), "of", len(bm.edges))
# cluster boundary edges into loops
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
print("loops:", len(loops))
for li, comp in enumerate(loops[:40]):
    xs, ys, zs = [], [], []
    for e in comp:
        for v in e.verts:
            xs.append(v.co.x); ys.append(v.co.y); zs.append(v.co.z)
    cx, cy, cz = sum(xs)/len(xs), sum(ys)/len(ys), sum(zs)/len(zs)
    r = sum(math.hypot(x, y) for x, y in zip(xs, ys))/len(xs)
    print(f"loop{li:2d} e={len(comp):4d} c=({cx:+.3f},{cy:+.3f},{cz:.3f}) r={r:.3f} span=({max(xs)-min(xs):.3f},{max(ys)-min(ys):.3f},{max(zs)-min(zs):.3f})")
bm.free()
