import bpy
import bmesh
import math

GLB = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Props\LabCustom\hibernation_pod.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=GLB)
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH' and 'Body' in o.name][0]
bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00005)
bm.edges.ensure_lookup_table()
b_edges = [e for e in bm.edges if len(e.link_faces) == 1]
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

def info(comp):
    xs, ys, zs = [], [], []
    for e in comp:
        for v in e.verts:
            xs.append(v.co.x); ys.append(v.co.y); zs.append(v.co.z)
    cx, cy, cz = sum(xs)/len(xs), sum(ys)/len(ys), sum(zs)/len(zs)
    return cx, cy, cz, max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs)

left = []
for comp in loops:
    cx, cy, cz, sx, sy, sz = info(comp)
    if cx < -0.22 and cz > 0.25 and cz < 1.9:
        left.append((max(sx, sy, sz), len(comp), cx, cy, cz, sx, sy, sz))
left.sort(reverse=True)
print("LEFT flank boundary loops:", len(left), " (all loops:", len(loops), ")")
print("span   edges   cx      cy      cz      sx     sy     sz")
for sp, n, cx, cy, cz, sx, sy, sz in left[:40]:
    print(f"{sp:.3f}  {n:4d}  ({cx:+.3f},{cy:+.3f},{cz:.3f})  ({sx:.3f},{sy:.3f},{sz:.3f})")

# Also count how many loops have span > 0.015 anywhere
big = [c for c in loops if max(info(c)[3:]) > 0.015]
print("loops with span>0.015 anywhere:", len(big), "of", len(loops))
bm.free()
