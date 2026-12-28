# -*- coding: utf-8 -*-
"""
《门阈行动》复核翼 · 玩具魔方自由拧动迷宫
标准 3×3×3 圆角方块，六面六色（白/黄/红/橙/绿/蓝），层间白色分层隔板，
无外部装饰环。26 个独立块 Cube_ixiyiz，任意轴任意层自由拧动，归途门拧在背面。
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

S = 7.6
CELL = 2.0 * S / 3.0
GAP = 0.18

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)
scene = bpy.context.scene

def make_mat(name, color, roughness=0.38, emission=None, strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = 0.02
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = strength
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m

M = {
    "white":  make_mat("Cube_White",  (0.94, 0.94, 0.93)),
    "yellow": make_mat("Cube_Yellow", (0.97, 0.80, 0.14)),
    "red":    make_mat("Cube_Red",    (0.86, 0.16, 0.14)),
    "orange": make_mat("Cube_Orange", (0.97, 0.45, 0.10)),
    "green":  make_mat("Cube_Green",  (0.14, 0.68, 0.28)),
    "blue":   make_mat("Cube_Blue",   (0.12, 0.42, 0.84)),
    "layer":  make_mat("White_Layer", (0.98, 0.98, 0.97), 0.50),
    "side":   make_mat("VW_Side",     (0.20, 0.22, 0.24), 0.55),
    "door":   make_mat("VW_Door_Glow",(0.98, 0.78, 0.42), 0.30, (1.0, 0.70, 0.28), 2.6),
}
# 面法线 -> 材质索引：+Z白 -Z黄 +X红 -X橙 +Y绿 -Y蓝
DIR_MAT = {
    (0, 0, 1): 0, (0, 0, -1): 1,
    (1, 0, 0): 2, (-1, 0, 0): 3,
    (0, 1, 0): 4, (0, -1, 0): 5,
}
FACE_MATS = [M["white"], M["yellow"], M["red"], M["orange"], M["green"], M["blue"]]

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c
C_BASE  = coll("01_白色分层")
C_CUBES = coll("02_六面六色独立块")
C_DOOR  = coll("03_归途门")
C_RIG   = coll("04_渲染")

root = bpy.data.objects.new("FreeTwistMaze_Root", None)
root.empty_display_type = "CIRCLE"; root.empty_display_size = 2.0
C_BASE.objects.link(root)

def bm_to_obj(name, bm, mats, collection, bevel=0.0, parent=root):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    for m in mats:
        mesh.materials.append(m)
    if parent is not None:
        obj.parent = parent
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel; mod.segments = 3
        mod.limit_method = "ANGLE"; mod.angle_limit = math.radians(40)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj

# 两片白色分层隔板（位于 z = ±CELL/2），把三层白色分隔开
for tag, z in (("下中", -CELL/2), ("上中", CELL/2)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0,
                          matrix=Matrix.Translation(Vector((0, 0, z)))
                                 @ Matrix.Diagonal((2*S + 0.06, 2*S + 0.06, 0.08, 1.0)))
    bm_to_obj("White_Layer_" + tag, bm, [M["layer"]], C_BASE, 0.015)

# 26 个独立圆角方块，按面法线赋六色
cubes = []
edges = [-S, -S/3, S/3, S]
for ix in range(3):
    for iy in range(3):
        for iz in range(3):
            if ix == 1 and iy == 1 and iz == 1:
                continue
            if ix == 2 and iy in (0, 1):
                continue  # 面向相机剖去一角，露出白色分层与归途门
            cx = (edges[ix] + edges[ix+1]) / 2
            cy = (edges[iy] + edges[iy+1]) / 2
            cz = (edges[iz] + edges[iz+1]) / 2
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=CELL - GAP,
                                  matrix=Matrix.Translation(Vector((cx, cy, cz))))
            for f in bm.faces:
                n = f.normal
                key = (round(n.x), round(n.y), round(n.z))
                f.material_index = DIR_MAT.get(key, 0)
            o = bm_to_obj("Cube_%d%d%d" % (ix, iy, iz), bm, FACE_MATS, C_CUBES, 0.28)
            cubes.append(o)

# 归途门：位于剖去的一角内侧，门缝发光
rot45 = Matrix.Rotation(math.radians(45), 4, "Z")
bm_df = bmesh.new()
bmesh.ops.create_cube(bm_df, size=1.0,
                      matrix=Matrix.Translation(Vector((5.6, -5.6, 0.0))) @ rot45
                             @ Matrix.Diagonal((3.2, 0.28, 3.4, 1.0)))
bm_to_obj("Door_Return_Frame", bm_df, [M["side"]], C_DOOR, 0.04)
bm_dg = bmesh.new()
bmesh.ops.create_cube(bm_dg, size=1.0,
                      matrix=Matrix.Translation(Vector((5.4, -5.4, 0.0))) @ rot45
                             @ Matrix.Diagonal((2.3, 0.06, 2.7, 1.0)))
bm_to_obj("Door_Return_Glow", bm_dg, [M["door"]], C_DOOR, 0.01)

world = bpy.data.worlds.new("VW_Studio")
scene.world = world; world.use_nodes = True
wnt = world.node_tree; wnt.nodes.clear()
wout = wnt.nodes.new("ShaderNodeOutputWorld")
wbg = wnt.nodes.new("ShaderNodeBackground")
wbg.inputs["Color"].default_value = (0.74, 0.77, 0.80, 1.0)
wbg.inputs["Strength"].default_value = 0.45
wnt.links.new(wbg.outputs["Background"], wout.inputs["Surface"])

def area_light(name, loc, energy, size):
    ld = bpy.data.lights.new(name, "AREA")
    ld.energy = energy; ld.shape = "RECTANGLE"; ld.size = size[0]; ld.size_y = size[1]
    o = bpy.data.objects.new(name, ld); C_RIG.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o
area_light("主光", (-16,-18,24), 2600, (16,12))
area_light("辅光", (16,-8,12), 1100, (12,10))

cd = bpy.data.cameras.new("相机")
cd.type = "ORTHO"; cd.ortho_scale = 30.0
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

# 演示整层横拧 90°（真魔方式整层一起转，无穿插）
p1 = twist_group(["Cube_010","Cube_110","Cube_011","Cube_101","Cube_121"], (0,0,1), 90)
bpy.context.view_layer.update()
scene.render.filepath = ROT_OUT
bpy.ops.render.render(write_still=True)

# 恢复原始态导出
for p in (p1,):
    for o in list(p.children):
        o.parent = root
    bpy.data.objects.remove(p, do_unlink=True)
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
