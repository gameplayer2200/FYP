# -*- coding: utf-8 -*-
"""
《门阈行动》复核翼 · 自由拧动球形魔方迷宫 Blender 建模
26 个独立球化块（Cube_ix_iy_iz），不预设主导轴或固定枢轴：
Unity 运行时按任意轴（横 Z / 纵 X / 斜 45°）× 任意层动态抓块并旋转，
顺序与次数不限，是真魔方式的可自由拧动空间。
归途门独立成块，初始被拧在背面，转正后露出。
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector, Matrix

ROOT = r"C:/Users/xiaoming/Downloads/FYP"
OUT_DIR = os.path.join(ROOT, "design", "art", "concept", "verification_wing")
BLEND_OUT = os.path.join(ROOT, "BlenderSource", "FYP_FreeTwistMaze.blend")
FBX_OUT = os.path.join(OUT_DIR, "FYP_FreeTwistMaze.fbx")
GLB_OUT = os.path.join(OUT_DIR, "FYP_FreeTwistMaze.glb")
ISO_OUT = os.path.join(OUT_DIR, "preview_free_twist.png")
ROT_OUT = os.path.join(OUT_DIR, "preview_free_twist_combo.png")

R_OUT, R_IN, S, GAP = 10.5, 8.8, 7.6, 0.22

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)
scene = bpy.context.scene

def make_mat(name, color, metallic=0.10, roughness=0.62, emission=None, strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = strength
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m

M = {
    "shell": make_mat("VW_Shell",       (0.58, 0.61, 0.61), 0.08, 0.66),
    "alt":   make_mat("VW_Shell_Alt",   (0.46, 0.50, 0.52), 0.08, 0.66),
    "side":  make_mat("VW_Side",        (0.22, 0.25, 0.27), 0.28, 0.56),
    "base":  make_mat("VW_Base",        (0.12, 0.14, 0.16), 0.20, 0.66),
    "h":     make_mat("VW_Axis_H",      (0.14, 0.56, 0.68), 0.05, 0.35, (0.12, 0.50, 0.62), 0.8),
    "v":     make_mat("VW_Axis_V",      (0.18, 0.60, 0.34), 0.05, 0.35, (0.14, 0.52, 0.28), 0.8),
    "d":     make_mat("VW_Axis_D",      (0.86, 0.42, 0.14), 0.05, 0.35, (0.80, 0.36, 0.10), 0.8),
    "door":  make_mat("VW_Door_Glow",   (0.98, 0.78, 0.42), 0.05, 0.30, (1.0, 0.70, 0.28), 2.6),
}

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c
C_BASE = coll("01_底座与三轴环")
C_CUBES = coll("02_26个独立可拧块")
C_DOOR = coll("03_归途门")
C_RIG = coll("04_渲染")

def sph(p, R):
    return p.normalized() * R

def bm_to_obj(name, bm, mat, collection, parent=None, bevel=0.0):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.02)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median()) < 0:
            f.normal_flip()
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(mat)
    for poly in mesh.polygons: poly.use_smooth = False
    if parent is not None:
        obj.parent = parent
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel; mod.segments = 2
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj

# 注意：上面逐面独立顶点会导致侧壁与面不共享顶点，改为共享网格版本
def add_tile_shared(bm, x0, x1, y0, y1, z0, z1, n=4):
    """球化实心瓦片：立方体 6 面投影到球面，边界点天然重合，remove_doubles 后封闭无内壳。"""
    x0 += GAP/2; x1 -= GAP/2; y0 += GAP/2; y1 -= GAP/2; z0 += GAP/2; z1 -= GAP/2
    faces = [
        (Vector((x0,y0,z1)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),
        (Vector((x1,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y1,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),
    ]
    for o, u, v in faces:
        g = []
        for i in range(n + 1):
            row = []
            for j in range(n + 1):
                p = o + u*(i/n) + v*(j/n)
                row.append(bm.verts.new(sph(p, R_OUT)))
            g.append(row)
        for i in range(n):
            for j in range(n):
                bm.faces.new((g[i][j], g[i+1][j], g[i+1][j+1], g[i][j+1]))

def add_torus(bm, center, axis, major, minor, segs=72, tube=8):
    axis = Vector(axis).normalized()
    ref = Vector((0,0,1)) if abs(axis.z) < 0.9 else Vector((1,0,0))
    u = axis.cross(ref).normalized(); v = axis.cross(u).normalized()
    rings = []
    for i in range(segs):
        a = math.tau * i / segs
        radial = u * math.cos(a) + v * math.sin(a)
        c = Vector(center) + radial * major
        ring = []
        for j in range(tube):
            b = math.tau * j / tube
            ring.append(bm.verts.new(c + radial*(minor*math.cos(b)) + axis*(minor*math.sin(b))))
        rings.append(ring)
    for i in range(segs):
        ni = (i+1) % segs
        for j in range(tube):
            nj = (j+1) % tube
            bm.faces.new((rings[i][j], rings[ni][j], rings[ni][nj], rings[i][nj]))

root = bpy.data.objects.new("FreeTwistMaze_Root", None)
root.empty_display_type = "CIRCLE"; root.empty_display_size = 2.0
C_BASE.objects.link(root)

bm_base, bm_at = bmesh.new(), bmesh.new()
add_torus(bm_base, (0,0,-R_OUT+0.6), (0,0,1), R_OUT*0.62, 0.55)
add_torus(bm_at, (0,0,0), (0,0,1), R_IN-0.6, 0.22)
bm_to_obj("底座环", bm_base, M["base"], C_BASE, root)
bm_to_obj("球心中庭环", bm_at, M["side"], C_BASE, root)

edges = [-S, -S/3, S/3, S]
cubes = []
for ix in range(3):
    for iy in range(3):
        for iz in range(3):
            if ix == 1 and iy == 1 and iz == 1:
                continue
            if ix == 2 and iy in (0, 1):
                continue  # 剖去面向相机的一大块，露出球内中庭与归途门
            bm = bmesh.new()
            add_tile_shared(bm, edges[ix], edges[ix+1], edges[iy], edges[iy+1], edges[iz], edges[iz+1], 6)
            mat = M["shell"] if (ix + iy + iz) % 2 == 0 else M["alt"]
            o = bm_to_obj("Cube_%d%d%d" % (ix, iy, iz), bm, mat, C_CUBES, root, 0.0)
            o.visible_shadow = False
            cubes.append(o)

# 归途门：独立对象，初始拧在背面（斜向背面 x>0,z>0 之外侧）
rot45 = Matrix.Rotation(math.radians(45), 4, "Y")
bm_df = bmesh.new()
bmesh.ops.create_cube(bm_df, size=1.0,
                      matrix=Matrix.Translation(Vector((5.6, -5.6, 1.4))) @ rot45
                             @ Matrix.Diagonal((2.6, 0.26, 2.8, 1.0)))
bm_to_obj("Door_Return_Frame", bm_df, M["side"], C_DOOR, root, 0.02)
bm_dg = bmesh.new()
bmesh.ops.create_cube(bm_dg, size=1.0,
                      matrix=Matrix.Translation(Vector((5.4, -5.4, 1.4))) @ rot45
                             @ Matrix.Diagonal((1.9, 0.06, 2.4, 1.0)))
bm_to_obj("Door_Return_Glow", bm_dg, M["door"], C_DOOR, root, 0.005)

bm_ax = {"h": bmesh.new(), "v": bmesh.new(), "d": bmesh.new()}
add_torus(bm_ax["h"], (0,0,0), (0,0,1), R_OUT+0.45, 0.14)
add_torus(bm_ax["v"], (0,0,0), (1,0,0), R_OUT+0.45, 0.14)
add_torus(bm_ax["v"], (0,0,0), (0,1,0), R_OUT+0.45, 0.14)
add_torus(bm_ax["d"], (0,0,0), (1,0,1), R_OUT+0.45, 0.20)
bm_to_obj("轴环_横Z", bm_ax["h"], M["h"], C_BASE, root)
bm_to_obj("轴环_纵XY", bm_ax["v"], M["v"], C_BASE, root)
bm_to_obj("轴环_斜45", bm_ax["d"], M["d"], C_BASE, root)

world = bpy.data.worlds.new("VW_Studio")
scene.world = world; world.use_nodes = True
wnt = world.node_tree; wnt.nodes.clear()
wout = wnt.nodes.new("ShaderNodeOutputWorld")
wbg = wnt.nodes.new("ShaderNodeBackground")
wbg.inputs["Color"].default_value = (0.72, 0.75, 0.78, 1.0)
wbg.inputs["Strength"].default_value = 0.42
wnt.links.new(wbg.outputs["Background"], wout.inputs["Surface"])

def area_light(name, loc, energy, size):
    ld = bpy.data.lights.new(name, "AREA")
    ld.energy = energy; ld.shape = "RECTANGLE"; ld.size = size[0]; ld.size_y = size[1]
    o = bpy.data.objects.new(name, ld); C_RIG.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o
area_light("主光", (-18,-18,24), 2200, (16,12))
area_light("辅光", (16,-8,12), 900, (12,10))

cd = bpy.data.cameras.new("相机")
cd.type = "ORTHO"; cd.ortho_scale = 34.0
cam = bpy.data.objects.new("相机", cd)
C_RIG.objects.link(cam); cam.location = (24,-24,20)
cam.rotation_euler = (Vector((0,0,0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"; scene.cycles.samples = 36; scene.cycles.use_denoising = True
scene.render.resolution_x = 1300; scene.render.resolution_y = 900
scene.render.image_settings.file_format = "PNG"

scene.render.filepath = ISO_OUT
bpy.ops.render.render(write_still=True)

# 演示「自由组合」：横拧中层 60° + 斜向某一组 45°，证明无固定主导轴
for name in ("Cube_010", "Cube_110", "Cube_210", "Cube_011", "Cube_211"):
    o = bpy.data.objects.get(name)
    if o:
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = Matrix.Rotation(math.radians(60), 4, (0,0,1)).to_quaternion()
for name in ("Cube_200", "Cube_201", "Cube_202", "Cube_120", "Cube_121", "Cube_122"):
    o = bpy.data.objects.get(name)
    if o:
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = Matrix.Rotation(math.radians(45), 4, (1,0,1)).to_quaternion()
bpy.context.view_layer.update()
scene.render.filepath = ROT_OUT
bpy.ops.render.render(write_still=True)

# 恢复原始态再导出
for o in cubes:
    o.rotation_mode = "QUATERNION"; o.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
bpy.ops.object.select_all(action="DESELECT")
for c in (C_BASE, C_CUBES, C_DOOR):
    for o in c.objects:
        o.select_set(True)
bpy.ops.export_scene.fbx(filepath=FBX_OUT, use_selection=True, global_scale=1.0,
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE",
                         object_types={"EMPTY", "MESH"}, bake_space_transform=False)
bpy.ops.export_scene.gltf(filepath=GLB_OUT, export_format="GLB", use_selection=True,
                          export_cameras=False, export_lights=False)
print("DONE cubes=", len(cubes), "objects=", len(bpy.data.objects), "->", FBX_OUT)
