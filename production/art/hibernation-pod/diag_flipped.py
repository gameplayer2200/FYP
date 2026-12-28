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
bm.normal_update()

# Left flank outer wall faces (raw r > 0.108, raw x < -0.085, |y|<0.07, z 0.10..0.56)
flip = []
total = 0
for f in bm.faces:
    c = f.calc_center_median()
    lx, ly, lz = c.x / S, c.y / S, c.z / S
    r = math.hypot(lx, ly)
    if lx < -0.085 and abs(ly) < 0.07 and 0.10 < lz < 0.56 and r > 0.108:
        total += 1
        n = f.normal
        nr = n.x * lx + n.y * ly
        if nr < -0.2 * r:
            flip.append((lx, ly, lz, r, nr / r, f.calc_area() * 1e4))
print(f"left outer faces={total} inward-normal(flipped?)={len(flip)}")
# cluster flipped faces by 1cm grid in (z, angle)
cells = collections.Counter()
for lx, ly, lz, r, nr, ar in flip:
    cells[(round(lz, 2), round(math.degrees(math.atan2(ly, lx)) / 10) * 10)] += 1
for k, v in sorted(cells.items(), key=lambda kv: -kv[1])[:25]:
    print(f"  flipped cluster z={k[0]:.2f} ang={k[1]}deg n={v}")
# boundary edges on left outer wall
bcount = 0
for e in bm.edges:
    if len(e.link_faces) == 1:
        c = (e.verts[0].co + e.verts[1].co) * 0.5
        lx, ly, lz = c.x / S, c.y / S, c.z / S
        r = math.hypot(lx, ly)
        if lx < -0.085 and abs(ly) < 0.07 and 0.10 < lz < 0.56 and r > 0.108:
            bcount += 1
print("left outer boundary edges:", bcount)
bm.free()
