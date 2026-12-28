# -*- coding: utf-8 -*-
"""
《门阈行动》复核翼 · 玩具魔方配色的自由拧动球形迷宫
无外部装饰环：球化 3×3×3 独立块按玩具魔方六面配色（白/黄/红/橙/绿/蓝），
块缝下是一层白色球壳，形成清晰的白色分层线。任意轴任意层自由拧动，归途门拧在背面。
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

R_OUT, S, GAP = 10.5, 7.6, 0.24
R_WHITE = R_OUT - 0.32   # 白色分层底壳，块缝透白

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)
scene = bpy.context.scene

def make_mat(name, color, roughness=0.42, emission=None, strength=0.0):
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

# 玩具魔方六面配色：+Z 白 / -Z 黄 / +X 红 / -X 橙 / +Y 绿 / -Y 蓝
M = {
    "white":  make_mat("Cube_White",  (0.93, 0.94, 0.93)),
    "yellow": make_mat("Cube_Yellow", (0.96, 0.78, 0.14)),
    "red":    make_mat("Cube_Red",    (0.86, 0.16, 0.14)),
    "orange": make_mat("Cube_Orange", (0.96, 0.44, 0.10)),
    "green":  make_mat("Cube_Green",  (0.14, 0.68, 0.28)),
    "blue":   make_mat("Cube_Blue",   (0.12, 0.42, 0.84)),
    "layer":  make_mat("White_Layer", (0.97, 0.97, 0.96), 0.55, (0.75, 0.76, 0.75), 0.25),
    "side":   make_mat("VW_Side",     (0.20, 0.22, 0.24), 0.55),
    "door":   make_mat("VW_Door_Glow",(0.98, 0.78, 0.42), 0.30, (1.0, 0.70, 0.28), 2.6),
}
FACE_MATS = [M["white"], M["yellow"], M["red"], M["orange"], M["green"], M["blue"]]

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c
C_BASE  = coll("01_白色分层底壳")
C_CUBES = coll("02_六面配色独立块")
C_DOOR  = coll("03_归途门")
C_RIG   = coll("04_渲染")

def sph(p, R):
    return p.normalized() * R

def bm_to_obj(name, bm, mats, collection, parent=None, bevel=0.0):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.02)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median()) < 0:
            f.normal_flip()
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    for m in mats:
        mesh.materials.append(m)
    for poly in mesh.polygons:
        poly.use_smooth = False
    if parent is not None:
        obj.parent = parent
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel; mod.segments = 2
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj

def add_tile_shared(bm, x0, x1, y0, y1, z0, z1, n=6, radius=R_OUT):
    x0 += GAP/2; x1 -= GAP/2; y0 += GAP/2; y1 -= GAP/2; z0 += GAP/2; z1 -= GAP/2
    faces = [
        (Vector((x0,y0,z1)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),  # +Z 白
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),  # -Z 黄
        (Vector((x1,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),  # +X 红
        (Vector((x0,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),  # -X 橙
        (Vector((x0,y1,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),  # +Y 绿
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),  # -Y 蓝
    ]
    for fi, (o, u, v) in enumerate(faces):
        g = []
        for i in range(n + 1):
            row = []
            for j in range(n + 1):
                p = o + u*(i/n) + v*(j/n)
                row.append(bm.verts.new(sph(p, radius)))
            g.append(row)
        for i in range(n):
            for j in range(n):
                f = bm.faces.new((g[i][j], g[i+1][j], g[i+1][j+1], g[i][j+1]))
                f.material_index = fi

root = bpy.data.objects.new("FreeTwistMaze_Root", None)
root.empty_display_type = "CIRCLE"; root.empty_display_size = 2.0
C_BASE.objects.link(root)

# 白色分层底壳：球化立方分层的白底，从块缝透出形成白色分层线
bm_w = bmesh.new()
add_tile_shared(bm_w, -S, S, -S, S, -S, S, 10, R_WHITE)
for f in bm_w.faces:
    f.material_index = 0
white_shell = bm_to_obj("White_Layer_Shell", bm_w, [M["layer"]], C_BASE, root)
white_shell.visible_shadow = False

edges = [-S, -S/3, S/3, S]
cubes = []
for ix in range(3):
    for iy in range(3):
        for iz in range(3):
            if ix == 1 and iy == 1 and iz == 1:
                continue
            if ix == 2 and iy in (0, 1):
                continue  # 剖去面向相机的一块，露出白色分层与归途门
            bm = bmesh.new()
            add_tile_shared(bm, edges[ix], edges[ix+1], edges[iy], edges[iy+1], edges[iz], edges[iz+1], 6)
            o = bm_to_obj("Cube_%d%d%d" % (ix, iy, iz), bm, FACE_MATS, C_CUBES, root)
            o.visible_shadow = False
            cubes.append(o)

# 归途门：藏在剖切口内侧，无外部环
rot45 = Matrix.Rotation(math.radians(45), 4, "Y")
bm_df = bmesh.new()
bmesh.ops.create_cube(bm_df, size=1.0,
                      matrix=Matrix.Translation(Vector((5.6, -5.6, 1.4))) @ rot45
                             @ Matrix.Diagonal((2.6, 0.26, 2.8, 1.0)))
bm_to_obj("Door_Return_Frame", bm_df, [M["side"]], C_DOOR, root, 0.02)
bm_dg = bmesh.new()
bmesh.ops.create_cube(bm_dg, size=1.0,
                      matrix=Matrix.Translation(Vector((5.4, -5.4, 1.4))) @ rot45
                             @ Matrix.Diagonal((1.9, 0.06, 2.4, 1.0)))
bm_to_obj("Door_Return_Glow", bm_dg, [M["door"]], C_DOOR, root, 0.005)

# 干净影棚灯光
world = bpy.data.worlds.new("VW_Studio")
scene.world = world; world.use_nodes = True
wnt = world.node_tree; wnt.nodes.clear()
wout = wnt.nodes.new("ShaderNodeOutputWorld")
wbg = wnt.nodes.new("ShaderNodeBackground")
wbg.inputs["Color"].default_value = (0.72, 0.75, 0.78, 1.0)
wbg.inputs["Strength"].default_value = 0.45
wnt.links.new(wbg.outputs["Background"], wout.inputs["Surface"])

def area_light(name, loc, energy, size):
    ld = bpy.data.lights.new(name, "AREA")
    ld.energy = energy; ld.shape = "RECTANGLE"; ld.size = size[0]; ld.size_y = size[1]
    o = bpy.data.objects.new(name, ld); C_RIG.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o
area_light("主光", (-18,-18,24), 2400, (16,12))
area_light("辅光", (16,-8,12), 1000, (12,10))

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

# 演示自由组合：横拧一层 + 斜向拧一组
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
