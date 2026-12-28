# -*- coding: utf-8 -*-
"""
《门阈行动》复核翼 · 球形圆魔方迷宫 Blender 建模
真三轴可转魔方球：横向（绕 Z）、纵向（绕 X/Y）、斜向（绕 45° 对角轴）三层方向皆可分块旋转。
球化立方 3×3×3 分块 + 45° 斜切层 + 外露三正交轴环与斜轴环；部分块镂空成通道，
球内为空心中庭，面向相机剖去一象限露出内部。

输出：BlenderSource/FYP_VerificationWing.blend、FYP_VerificationWing.glb、两张 Cycles 预览。
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector, Matrix

ROOT = r"C:/Users/xiaoming/Downloads/FYP"
OUT_DIR = os.path.join(ROOT, "design", "art", "concept", "verification_wing")
BLEND_OUT = os.path.join(ROOT, "BlenderSource", "FYP_VerificationWing.blend")
GLB_OUT = os.path.join(OUT_DIR, "FYP_VerificationWing.glb")
ISO_OUT = os.path.join(OUT_DIR, "preview_iso.png")
PERSP_OUT = os.path.join(OUT_DIR, "preview_corridor.png")

R_OUT = 10.5
R_IN = 8.8
S = 7.6                 # 立方半宽（球化前的立方体）
GAP = 0.14              # 魔方块缝
D = math.pi / 180.0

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
    "shell":  make_mat("VW_Shell_Light",   (0.78, 0.80, 0.78), 0.10, 0.62),
    "side":   make_mat("VW_Side_Slate",    (0.32, 0.36, 0.38), 0.28, 0.52),
    "core":   make_mat("VW_Isolation",     (0.66, 0.56, 0.42), 0.06, 0.78),
    "base":   make_mat("VW_Base_Charcoal", (0.14, 0.16, 0.18), 0.20, 0.66),
    "inner":  make_mat("VW_Atrium_Lining", (0.44, 0.48, 0.50), 0.12, 0.68),
    "cyan":   make_mat("VW_Axis_H",        (0.25, 0.86, 0.94), 0.05, 0.30, (0.18, 0.80, 0.92), 1.8),
    "amber":  make_mat("VW_Axis_Diag",     (0.98, 0.48, 0.14), 0.05, 0.35, (0.95, 0.40, 0.08), 1.6),
    "green":  make_mat("VW_Axis_V",        (0.25, 0.94, 0.45), 0.05, 0.30, (0.16, 0.88, 0.36), 1.5),
    "red":    make_mat("VW_Gate_Red",      (0.96, 0.20, 0.18), 0.05, 0.30, (0.92, 0.14, 0.12), 1.5),
    "panel":  make_mat("VW_Panel",         (0.26, 0.32, 0.35), 0.25, 0.50),
}

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c
C_BASE = coll("01_球形底座与中庭")
C_CUBE = coll("02_球化魔方块(横纵斜)")
C_AXIS = coll("03_横纵斜旋转轴环")
C_GATE = coll("04_光控影墙")
C_RIG  = coll("05_渲染相机灯光")

def spherify(p, R):
    return p.normalized() * R

def bm_to_obj(name, bm, mat, collection, bevel=0.0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(mat)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel; mod.segments = 2
        mod.limit_method = "ANGLE"; mod.angle_limit = math.radians(40)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj

def add_spherified_tile(bm, x0, x1, y0, y1, z0, z1, n=4):
    """把立方体单元球化成球壳瓦片：外球面 + 内球面 + 四周侧壁。"""
    x0 += GAP/2; x1 -= GAP/2
    y0 += GAP/2; y1 -= GAP/2
    z0 += GAP/2; z1 -= GAP/2
    # 六个面：法线、起点与两个方向向量
    faces = [
        (Vector((x0,y0,z1)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),
        (Vector((x1,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y1,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),
    ]
    outer_grids, inner_grids = [], []
    for o, u, v in faces:
        og, ig = [], []
        for i in range(n + 1):
            row_o, row_i = [], []
            for j in range(n + 1):
                p = o + u * (i / n) + v * (j / n)
                row_o.append(bm.verts.new(spherify(p, R_OUT)))
                row_i.append(bm.verts.new(spherify(p, R_IN)))
            og.append(row_o); ig.append(row_i)
        outer_grids.append(og); inner_grids.append(ig)
        for i in range(n):
            for j in range(n):
                bm.faces.new((og[i][j], og[i+1][j], og[i+1][j+1], og[i][j+1]))
                bm.faces.new((ig[i][j+1], ig[i+1][j+1], ig[i+1][j], ig[i][j]))
    # 四周侧壁（连接六面边界）
    for fi in range(6):
        for side in range(4):
            og = outer_grids[fi]
            ig = inner_grids[fi]
            if side == 0: seq = [(0, j) for j in range(n + 1)]
            elif side == 1: seq = [(n, j) for j in range(n + 1)]
            elif side == 2: seq = [(i, 0) for i in range(n + 1)]
            else: seq = [(i, n) for i in range(n + 1)]
            for k in range(n):
                a, b = seq[k], seq[k+1]
                bm.faces.new((og[a[0]][a[1]], og[b[0]][b[1]], ig[b[0]][b[1]], ig[a[0]][a[1]]))

def add_torus(bm, center, axis, major, minor, segs=80, tube=10):
    """生成旋转轴环（细圆环）。"""
    axis = Vector(axis).normalized()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    rings = []
    for i in range(segs):
        a = math.tau * i / segs
        radial = u * math.cos(a) + v * math.sin(a)
        c = Vector(center) + radial * major
        ring = []
        for j in range(tube):
            b = math.tau * j / tube
            p = c + radial * (minor * math.cos(b)) + axis * (minor * math.sin(b))
            ring.append(bm.verts.new(p))
        rings.append(ring)
    for i in range(segs):
        ni = (i + 1) % segs
        for j in range(tube):
            nj = (j + 1) % tube
            bm.faces.new((rings[i][j], rings[ni][j], rings[ni][nj], rings[i][nj]))

# ── 底座与球心 ──────────────────────────────────────────────────────────────
bm_base, bm_atrium = bmesh.new(), bmesh.new()
add_torus(bm_base, (0, 0, -R_OUT + 0.6), (0, 0, 1), R_OUT * 0.62, 0.55, 72, 10)
add_torus(bm_atrium, (0, 0, 0), (0, 0, 1), R_IN - 0.6, 0.22, 72, 8)
bm_to_obj("球形底座环", bm_base, M["base"], C_BASE, 0.02)
bm_to_obj("球心中庭环", bm_atrium, M["inner"], C_BASE, 0.01)

# ── 球化 3×3×3 魔方块 ──────────────────────────────────────────────────────
# 网格坐标：-S, -S/3, +S/3, +S
edges = [-S, -S/3, S/3, S]
bm_shell, bm_gate = bmesh.new(), bmesh.new()
# 斜向层：|x - z| < 2.8 的块标记为「斜向可转层」
for ix in range(3):
    for iy in range(3):
        for iz in range(3):
            if ix == 1 and iy == 1 and iz == 1:
                continue  # 中心 = 球形中庭
            cx = (edges[ix] + edges[ix+1]) / 2
            cy = (edges[iy] + edges[iy+1]) / 2
            cz = (edges[iz] + edges[iz+1]) / 2
            # 面向相机（x>0, y<0）剖去一象限，露出球内
            if cx > 0 and cy < 0:
                continue
            # 通道块：部分镂空，形成球壳迷宫
            if (ix + iy + iz) % 4 == 0 and not (ix == 2 and iy == 2 and iz == 2):
                continue
            target = bm_gate if abs(cx - cz) < 2.9 and (ix, iy, iz) in ((0,1,2),(2,1,0),(1,2,1)) else bm_shell
            add_spherified_tile(target, edges[ix], edges[ix+1],
                                edges[iy], edges[iy+1], edges[iz], edges[iz+1], 4)
bm_to_obj("球化魔方块_主壳", bm_shell, M["shell"], C_CUBE, 0.02)
bm_to_obj("球化魔方块_斜切层", bm_gate, M["core"], C_CUBE, 0.02)

# ── 横 / 纵 / 斜 四条旋转轴环（视觉上直接标出三类转法） ───────────────────
bm_h, bm_v, bm_d = bmesh.new(), bmesh.new(), bmesh.new()
add_torus(bm_h, (0,0,0), (0,0,1), R_OUT + 0.45, 0.13)             # 横向：绕竖轴 Z
add_torus(bm_v, (0,0,0), (1,0,0), R_OUT + 0.45, 0.13)             # 纵向：绕水平轴 X
add_torus(bm_v, (0,0,0), (0,1,0), R_OUT + 0.45, 0.13)             # 纵向：绕水平轴 Y
add_torus(bm_d, (0,0,0), (1,0,1), R_OUT + 0.45, 0.16)             # 斜向：绕 45° 对角轴
add_torus(bm_d, (0,0,0), (1,0,-1), R_OUT + 0.45, 0.16)
bm_to_obj("横向旋转轴环_Z", bm_h, M["cyan"], C_AXIS, 0.0)
bm_to_obj("纵向旋转轴环_XY", bm_v, M["green"], C_AXIS, 0.0)
bm_to_obj("斜向旋转轴环_45度", bm_d, M["amber"], C_AXIS, 0.0)

# ── 光控影墙：封住几个关键通道口 ───────────────────────────────────────────
def gate_patch(name, p, size, mkey, rot):
    bm = bmesh.new()
    mt = Matrix.Translation(Vector(p)) @ Matrix.Rotation(rot[0], 4, "X") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[2], 4, "Z")
    bmesh.ops.create_cube(bm, size=1.0, matrix=mt @ Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
    bm_to_obj(name, bm, M[mkey], C_GATE, 0.01)

gate_patch("影墙_暗期消失", (0.0, 8.6, 0.0), (3.2, 0.12, 3.0), "red", (0,0,0))
gate_patch("影墙_亮期消失", (8.6, 0.0, 0.0), (0.12, 3.2, 3.0), "cyan", (0,0,0))
gate_patch("影墙_斜向45度", (6.1, 0.0, 6.1), (2.6, 3.0, 0.12), "amber", (0, math.radians(45), 0))

# ── 灯光与相机 ──────────────────────────────────────────────────────────────
world = bpy.data.worlds.new("VW_Studio")
scene.world = world; world.use_nodes = True
wnt = world.node_tree; wnt.nodes.clear()
wout = wnt.nodes.new("ShaderNodeOutputWorld")
wbg = wnt.nodes.new("ShaderNodeBackground")
wbg.inputs["Color"].default_value = (0.76, 0.79, 0.82, 1.0)
wbg.inputs["Strength"].default_value = 0.72
wnt.links.new(wbg.outputs["Background"], wout.inputs["Surface"])

center = Vector((0.0, 0.0, 0.0))
def area_light(name, loc, target, energy, size, color=(0.93, 0.97, 1.0)):
    ld = bpy.data.lights.new(name, "AREA")
    ld.energy = energy; ld.shape = "RECTANGLE"
    ld.size = size[0]; ld.size_y = size[1]; ld.color = color
    o = bpy.data.objects.new(name, ld)
    C_RIG.objects.link(o); o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o

area_light("主光_冷白", (-18.0, -18.0, 24.0), center, 3800, (18.0, 14.0))
area_light("补光_右侧", (18.0, -8.0, 12.0), center, 1800, (14.0, 12.0), (0.86, 0.93, 1.0))
area_light("轮廓_后侧", (-4.0, 18.0, 16.0), center, 1300, (14.0, 8.0), (1.0, 0.92, 0.84))

def make_camera(name, loc, target, ortho=True, scale=30.0, lens=28.0):
    cd = bpy.data.cameras.new(name)
    cd.type = "ORTHO" if ortho else "PERSP"
    if ortho: cd.ortho_scale = scale
    else: cd.lens = lens
    o = bpy.data.objects.new(name, cd)
    C_RIG.objects.link(o); o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o

cam_iso = make_camera("相机_三轴球魔方", (22.0, -26.0, 20.0), Vector((0, 0, 0)), True, 35.0)
cam_low = make_camera("相机_球内中庭", (14.0, -14.0, 3.0), Vector((-1.0, 1.0, 0.0)), False, 24.0)

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 40
scene.cycles.use_denoising = True
scene.render.resolution_x = 1400
scene.render.resolution_y = 960
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False

scene.camera = cam_iso
scene.render.filepath = ISO_OUT
bpy.ops.render.render(write_still=True)

scene.camera = cam_low
scene.render.filepath = PERSP_OUT
bpy.ops.render.render(write_still=True)

bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
bpy.ops.object.select_all(action="DESELECT")
for c in (C_BASE, C_CUBE, C_AXIS, C_GATE):
    for o in c.objects:
        o.select_set(True)
bpy.ops.export_scene.gltf(filepath=GLB_OUT, export_format="GLB", use_selection=True,
                          export_cameras=False, export_lights=False)
print("DONE", len(bpy.data.objects), "objects ->", BLEND_OUT, GLB_OUT, ISO_OUT, PERSP_OUT)
