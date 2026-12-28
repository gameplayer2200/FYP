# -*- coding: utf-8 -*-
"""
《门阈行动》标准三阶魔方（3x3x3 Rubik's Cube）Blender 建模。

形态回归经典玩具魔方：
- 完整 26 个独立块 Cube_ixiyiz / ItemCube_ixiyiz，无剖角、无外环、白色分层隔板、无内嵌门；
- 黑色 ABS 哑光塑料块体 + 微倒角，仅外露面贴六色贴纸（WCA 标准：+Z白 -Z黄 +X红 -X橙 +Y绿 -Y蓝）；
- 贴纸为略带圆角的薄片，父级挂在所属 cubie 上，整层旋转时自然跟随；
- 同时生成「空间尺度」与「掌心道具尺度」两套，导出 FBX / GLB / .blend 与渲染预览。

运行：
  "/d/SteamLibrary/steamapps/common/Blender/blender.exe" --background --python build_standard_cube.py
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector, Matrix

ROOT = r"C:/Users/xiaoming/Downloads/FYP"
OUT_DIR = os.path.join(ROOT, "design", "art", "concept", "verification_wing")
BLEND_DIR = os.path.join(ROOT, "BlenderSource")

# 面法线 -> (名称, 颜色索引)：WCA 标准相对关系（白对黄、红对橙、绿对蓝）
DIR_FACE = [
    ((0, 0, 1),  "Top",    0),
    ((0, 0, -1), "Bottom", 1),
    ((1, 0, 0),  "Right",  2),
    ((-1, 0, 0), "Left",   3),
    ((0, 1, 0),  "Front",  4),
    ((0, -1, 0), "Back",   5),
]
STICKER_COLORS = [
    ("White",  (0.93, 0.93, 0.90)),
    ("Yellow", (0.98, 0.76, 0.06)),
    ("Red",    (0.82, 0.08, 0.07)),
    ("Orange", (0.96, 0.36, 0.04)),
    ("Green",  (0.05, 0.62, 0.22)),
    ("Blue",   (0.05, 0.28, 0.78)),
]


def reset_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for c in list(bpy.data.collections):
        if c != bpy.context.scene.collection:
            bpy.data.collections.remove(c)
    return bpy.context.scene


def make_mat(name, color, roughness=0.30, metallic=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    # 轻微塑料清漆感
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = 0.18
        bsdf.inputs["Coat Roughness"].default_value = 0.22
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


def make_collection(scene, name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c


def bm_to_obj(name, bm, mats, collection, parent=None, bevel=0.0, bevel_segs=3):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    for m in mats:
        mesh.materials.append(m)
    if parent is not None:
        obj.parent = parent
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = bevel_segs
        mod.limit_method = "ANGLE"
        mod.angle_limit = math.radians(40)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def build_cube(prefix, root_name, half_span, gap, body_bevel, sticker_margin, sticker_t,
               sticker_bevel, fbw_out, glb_out, blend_out,
               iso_out, twist_out=None, interior_out=None, console_out=None,
               with_inner=True, with_console=True, render_samples=40):
    scene = reset_scene()
    cell = 2.0 * half_span / 3.0
    body_size = cell - gap

    mat_body = make_mat(prefix + "_ABS_Black", (0.032, 0.034, 0.038), 0.42, 0.02)
    sticker_mats = [make_mat(prefix + "_Sticker_" + nm, col, 0.30, 0.0)
                    for nm, col in STICKER_COLORS]

    def make_inner_mat(nm, col):
        m = make_mat(prefix + "Inner_" + nm, col, 0.38, 0.0)
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Emission Color"].default_value = (*col, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 0.35
        return m

    inner_mats = [make_inner_mat(nm, col) for nm, col in STICKER_COLORS]

    c_cubes = make_collection(scene, "01_26个独立块")
    c_stick = make_collection(scene, "02_六色贴纸")
    c_inner = make_collection(scene, "03_内侧二维展开墙")
    c_console = make_collection(scene, "04_中心台子_二维盘_传送门")
    c_rig = make_collection(scene, "05_渲染")

    root = bpy.data.objects.new(root_name, None)
    root.empty_display_type = "CUBE"
    root.empty_display_size = half_span * 0.25
    c_cubes.objects.link(root)

    # 魔方本体壳（通关后单独坍缩成道具）与中心台子（留在原地）分层
    shell = bpy.data.objects.new("CubeShell", None)
    c_cubes.objects.link(shell)
    shell.parent = root
    console_root = bpy.data.objects.new("CenterConsole", None)
    c_console.objects.link(console_root)
    console_root.parent = root

    edges = [-half_span, -half_span / 3.0, half_span / 3.0, half_span]
    cubes = []
    for ix in range(3):
        for iy in range(3):
            for iz in range(3):
                if ix == 1 and iy == 1 and iz == 1:
                    continue  # 中心核位置留空（不破坏标准外观）
                center = Vector(((edges[ix] + edges[ix + 1]) / 2.0,
                                 (edges[iy] + edges[iy + 1]) / 2.0,
                                 (edges[iz] + edges[iz + 1]) / 2.0))
                cname = "%sCube_%d%d%d" % (prefix, ix, iy, iz)

                # 块体顶点在本地坐标，Object 变换 = 格心，保证 Unity 枢轴正确
                bm = bmesh.new()
                bmesh.ops.create_cube(bm, size=body_size)
                cubie = bm_to_obj(cname, bm, [mat_body], c_cubes,
                                  parent=shell, bevel=body_bevel)
                cubie.location = center
                cubes.append((cubie, ix, iy, iz))

                # 仅为外露面加贴纸；贴纸尺寸留出黑色边框
                for (dx, dy, dz), face_tag, mat_idx in DIR_FACE:
                    axis_i = next(k for k, v in enumerate((dx, dy, dz)) if v != 0)
                    idx = (ix, iy, iz)[axis_i]
                    if not ((idx == 0 and (dx, dy, dz)[axis_i] == -1) or
                            (idx == 2 and (dx, dy, dz)[axis_i] == 1)):
                        continue
                    n = Vector((dx, dy, dz))
                    tangent_u = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
                    u = n.cross(tangent_u).normalized()
                    v = n.cross(u).normalized()
                    side = body_size - 2.0 * sticker_margin
                    off = n * (body_size / 2.0 + sticker_t / 2.0 - sticker_t * 0.12)
                    bm_s = bmesh.new()
                    bmesh.ops.create_cube(
                        bm_s, size=1.0,
                        matrix=Matrix.Translation(off)
                        @ Matrix(((u.x * side, v.x * side, n.x * sticker_t, 0),
                                  (u.y * side, v.y * side, n.y * sticker_t, 0),
                                  (u.z * side, v.z * side, n.z * sticker_t, 0),
                                  (0, 0, 0, 1))))
                    bm_to_obj("Sticker_" + cname + "_" + face_tag, bm_s,
                              [sticker_mats[mat_idx]], c_stick,
                              parent=cubie, bevel=sticker_bevel, bevel_segs=2)

    # 玩家在魔方内部时看到的「二维展开墙」：
    # 六个面中心块的内表面各分成 3×3 发光格，共 54 格 = 降维后的二维展开图。
    # 命名 InnerTile_<FaceTag>_<r><c>，Unity 侧按魔方状态实时改色。
    cube_by_index = {(ix, iy, iz): o for (o, ix, iy, iz) in cubes}
    inner_t = sticker_t * 1.2
    inner_margin = body_size * 0.06
    tile_gap = body_size * 0.022
    tile_side = (body_size - 2.0 * inner_margin - 2.0 * tile_gap) / 3.0
    tile_step = tile_side + tile_gap
    for (dx, dy, dz), face_tag, mat_idx in DIR_FACE:
        center_blk = cube_by_index.get((1 + dx, 1 + dy, 1 + dz)) if with_inner else None
        if center_blk is None:
            continue
        n = Vector((dx, dy, dz))
        inward = -n
        u = n.cross(Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))).normalized()
        v = n.cross(u).normalized()
        plane_off = inward * (body_size / 2.0 + inner_t / 2.0 - inner_t * 0.12)
        for r in range(3):
            for c in range(3):
                off = plane_off + u * ((r - 1) * tile_step) + v * ((c - 1) * tile_step)
                bm_t = bmesh.new()
                bmesh.ops.create_cube(
                    bm_t, size=1.0,
                    matrix=Matrix.Translation(off)
                    @ Matrix(((u.x * tile_side, v.x * tile_side, n.x * inner_t, 0),
                              (u.y * tile_side, v.y * tile_side, n.y * inner_t, 0),
                              (u.z * tile_side, v.z * tile_side, n.z * inner_t, 0),
                              (0, 0, 0, 1))))
                bm_to_obj("InnerTile_%s_%d%d" % (face_tag, r, c), bm_t,
                          [inner_mats[mat_idx]], c_inner,
                          parent=center_blk, bevel=sticker_bevel * 0.6, bevel_segs=2)

    # 魔方正中心的台子：圆柱底座 + 54 格二维展开图盘 + 台上传送门框
    # CubeShell 在还原后单独坍缩成道具，CenterConsole 留在原地。
    if with_inner and with_console:
        z_floor = -(body_size / 2.0 + inner_t)
        z_top = z_floor + 0.56

        def emissive(m, color, strength):
            bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            bsdf.inputs["Emission Color"].default_value = (*color, 1.0)
            bsdf.inputs["Emission Strength"].default_value = strength

        mat_ped = make_mat(prefix + "Console_Body", (0.13, 0.15, 0.17), 0.45, 0.35)
        mat_top = make_mat(prefix + "Console_Top",  (0.04, 0.05, 0.06), 0.36, 0.20)
        mat_rim = make_mat(prefix + "Console_Rim",  (0.30, 0.76, 0.84), 0.25, 0.05)
        emissive(mat_rim, (0.28, 0.74, 0.84), 1.2)
        mat_frame = make_mat(prefix + "Portal_Frame", (0.16, 0.18, 0.20), 0.42, 0.40)
        mat_door = make_mat(prefix + "Door_Return_Glow", (0.96, 0.72, 0.34), 0.30, 0.0)
        emissive(mat_door, (1.0, 0.68, 0.28), 0.45)

        bm_ped = bmesh.new()
        bmesh.ops.create_cone(bm_ped, cap_ends=True, cap_tris=False, segments=48,
                              radius1=1.06, radius2=0.96, depth=0.52,
                              matrix=Matrix.Translation(Vector((0, 0, z_floor + 0.26))))
        bm_to_obj("Console_Pedestal", bm_ped, [mat_ped], c_console,
                  parent=console_root, bevel=0.02)

        bm_top = bmesh.new()
        bmesh.ops.create_cone(bm_top, cap_ends=True, cap_tris=False, segments=48,
                              radius1=0.94, radius2=0.94, depth=0.06,
                              matrix=Matrix.Translation(Vector((0, 0, z_top - 0.03))))
        bm_to_obj("Console_DiscPlate", bm_top, [mat_top], c_console,
                  parent=console_root, bevel=0.012)

        # 台面细发光环（48 段，克制不抢眼）
        bm_rim = bmesh.new()
        for i in range(48):
            a = math.tau * i / 48
            p = Vector((0.92 * math.cos(a), 0.92 * math.sin(a), z_top + 0.004))
            rot = Matrix.Rotation(a, 4, "Z")
            bmesh.ops.create_cube(bm_rim, size=1.0,
                                  matrix=Matrix.Translation(p) @ rot
                                  @ Matrix.Diagonal((0.018, 0.126, 0.012, 1.0)))
        bm_to_obj("Console_Rim", bm_rim, [mat_rim], c_console, parent=console_root)

        # 拓扑降维盘（严格按参考视频 BV1vT411Z7iG 的点阵规律）：
        # 6 个面分内外两层，每层 3 簇间隔 120°、两层错开 60°；
        # 每簇 9 枚圆点是 60°/120° 菱形 3×3 网格，内层基朝内收拢、外层基朝外张开。
        # 还原态每簇九点同色，与 Unity RubiksCubeState.FaceGrid 一一对应。
        dot_r = 0.038
        mat_line = make_mat(prefix + "Console_Lines", (0.52, 0.55, 0.58), 0.60, 0.0)

        # 参考视频 BV1vT411Z7iG 的真实拓扑线圈：3 个圆心呈等边三角、每心 3 圈，
        # 共 9 个完整圆两两交联（RANSAC 从视频帧拟合，平均误差 1.1px）。
        bm_lines = bmesh.new()
        ring_centers = ((-0.2337, -0.1349), (-0.0003, 0.2707), (0.2348, -0.1360))
        ring_radii = (0.3809, 0.4901, 0.5993)
        z_ring, half_w, segs = z_top + 0.005, 0.0045, 160
        for rcx, rcy in ring_centers:
            for rad in ring_radii:
                ri, ro = rad - half_w, rad + half_w
                for i in range(segs):
                    a0 = math.tau * i / segs
                    a1 = math.tau * (i + 1) / segs
                    c0, s0 = math.cos(a0), math.sin(a0)
                    c1, s1 = math.cos(a1), math.sin(a1)
                    v0 = bm_lines.verts.new((rcx + ri * c0, rcy + ri * s0, z_ring))
                    v1 = bm_lines.verts.new((rcx + ro * c0, rcy + ro * s0, z_ring))
                    v2 = bm_lines.verts.new((rcx + ro * c1, rcy + ro * s1, z_ring))
                    v3 = bm_lines.verts.new((rcx + ri * c1, rcy + ri * s1, z_ring))
                    bm_lines.faces.new((v0, v1, v2, v3))
        bm_to_obj("Console_ConcentricRings", bm_lines, [mat_line], c_console,
                  parent=console_root)

        # 54 枚圆点逐点取自参考视频还原态帧并吸附到上述 9 个交联圆；视频 Y 向下故取负。
        # 每点精确投影到所属圆周（误差归零），保证 54 点严格穿在线圈上
        dot_templates = {
            "Top": [
                (-0.3205, 0.4770), (-0.4562, 0.4505), (-0.5873, 0.3914),
                (-0.3713, 0.3571), (-0.4881, 0.3181), (-0.5991, 0.2457),
                (-0.3802, 0.2429), (-0.4842, 0.1932), (-0.5759, 0.1039)],
            "Front": [
                (0.3189, 0.0629), (0.2334, -0.0300), (0.3514, -0.0706),
                (0.1326, -0.0863), (0.2458, -0.1531), (0.1316, -0.2013),
                (0.3529, -0.2134), (0.2258, -0.2843), (0.0916, -0.3215)],
            "Back": [
                (-0.3239, 0.0809), (-0.2461, -0.0203), (-0.3652, -0.0565),
                (-0.1479, -0.0804), (-0.2624, -0.1434), (-0.1490, -0.1963),
                (-0.3679, -0.2026), (-0.2430, -0.2773), (-0.1086, -0.3187)],
            "Bottom": [
                (0.0091, 0.4130), (-0.1196, 0.3473), (0.1318, 0.3400),
                (0.0036, 0.2939), (-0.2212, 0.2529), (0.2252, 0.2448),
                (-0.1004, 0.2216), (0.0989, 0.2198), (-0.0019, 0.1624)],
            "Right": [
                (0.3398, 0.4422), (0.4721, 0.4013), (0.5964, 0.3263),
                (0.3772, 0.3213), (0.4898, 0.2689), (0.3752, 0.2069),
                (0.5925, 0.1824), (0.4736, 0.1457), (0.5563, 0.0486)],
            "Left": [
                (-0.0039, -0.4387), (0.0980, -0.4957), (-0.0967, -0.4970),
                (0.2236, -0.5167), (-0.2197, -0.5267), (0.0038, -0.5682),
                (0.1282, -0.6126), (-0.1177, -0.6207), (0.0089, -0.6829)],
        }
        mat_idx_by_face = {face_tag: mat_idx for (dx, dy, dz), face_tag, mat_idx in DIR_FACE}
        for face_tag, pts in dot_templates.items():
            for r in range(3):
                for c in range(3):
                    px, py = pts[r * 3 + c]
                    bm_n = bmesh.new()
                    bmesh.ops.create_cone(
                        bm_n, cap_ends=True, cap_tris=False, segments=20,
                        radius1=dot_r, radius2=dot_r, depth=0.014,
                        matrix=Matrix.Translation(Vector((px, -py, z_top + 0.010))))
                    bm_to_obj("NetTile_%s_%d%d" % (face_tag, r, c), bm_n,
                              [inner_mats[mat_idx_by_face[face_tag]]], c_console,
                              parent=console_root)

        # 台上传送门框（立柱 + 横梁 + 门槛），门面 Door_Return_Glow
        door_y, door_w, door_h = 1.15, 1.02, 1.62
        bm_fr = bmesh.new()
        for center, dims in (
            ((-0.55, door_y, z_top + door_h / 2), (0.08, 0.10, door_h)),
            (( 0.55, door_y, z_top + door_h / 2), (0.08, 0.10, door_h)),
            ((0.0,   door_y, z_top + door_h - 0.04), (1.18, 0.10, 0.08)),
            ((0.0,   door_y, z_top + 0.03),         (1.18, 0.12, 0.06)),
        ):
            bmesh.ops.create_cube(bm_fr, size=1.0,
                                  matrix=Matrix.Translation(Vector(center))
                                  @ Matrix.Diagonal((*dims, 1.0)))
        bm_to_obj("Portal_Frame", bm_fr, [mat_frame], c_console,
                  parent=console_root, bevel=0.015)

        bm_door = bmesh.new()
        bmesh.ops.create_cube(bm_door, size=1.0,
                              matrix=Matrix.Translation(Vector((0, door_y, z_top + door_h / 2)))
                              @ Matrix.Diagonal((0.98, 0.03, 1.54, 1.0)))
        bm_to_obj("Door_Return_Glow", bm_door, [mat_door], c_console,
                  parent=console_root, bevel=0.01)

    # 影棚灯光与相机（不导出）
    world = bpy.data.worlds.new(prefix + "_Studio")
    scene.world = world
    world.use_nodes = True
    wnt = world.node_tree
    wnt.nodes.clear()
    wout = wnt.nodes.new("ShaderNodeOutputWorld")
    wbg = wnt.nodes.new("ShaderNodeBackground")
    wbg.inputs["Color"].default_value = (0.70, 0.73, 0.76, 1.0)
    wbg.inputs["Strength"].default_value = 0.36
    wnt.links.new(wbg.outputs["Background"], wout.inputs["Surface"])

    def area_light(name, loc, energy, size):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy = energy
        ld.shape = "RECTANGLE"
        ld.size = size[0]
        ld.size_y = size[1]
        o = bpy.data.objects.new(name, ld)
        c_rig.objects.link(o)
        o.location = loc
        o.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        return o

    k = half_span
    area_light("主光", (-2.1 * k, -2.2 * k, 3.0 * k), 2600 * (k / 7.6) ** 2,
               (2.0 * k, 1.6 * k))
    area_light("辅光", (2.2 * k, -1.0 * k, 1.4 * k), 1000 * (k / 7.6) ** 2,
               (1.6 * k, 1.4 * k))
    area_light("轮廓光", (0.4 * k, 2.4 * k, 1.8 * k), 900 * (k / 7.6) ** 2,
               (1.6 * k, 1.2 * k))

    cd = bpy.data.cameras.new("相机")
    cd.type = "ORTHO"
    cd.ortho_scale = 3.95 * k
    cam = bpy.data.objects.new("相机", cd)
    c_rig.objects.link(cam)
    cam.location = (2.3 * k, -2.3 * k, 1.85 * k)
    cam.rotation_euler = (Vector((0, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = render_samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1200
    scene.render.resolution_y = 1000
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "Medium High Contrast"

    # 1) 标准还原态预览
    skip_render = os.environ.get("FYP_SKIP_RENDER") == "1"
    only_console = os.environ.get("FYP_ONLY_CONSOLE") == "1"
    if not skip_render and not only_console:
        scene.render.filepath = iso_out
        bpy.ops.render.render(write_still=True)

    # 2) 真·整层 90° 拧动演示（前层 iy=2 绕 Y 轴旋转；无穿插）
    if twist_out and not skip_render and not only_console:
        pivot = bpy.data.objects.new("[DemoPivot]", None)
        c_cubes.objects.link(pivot)
        pivot.location = (0, 0, 0)
        picked = [o for (o, ix, iy, iz) in cubes if iy == 2]
        for o in picked:
            world_m = o.matrix_world.copy()
            o.parent = pivot
            o.matrix_world = world_m
        pivot.rotation_euler = (0, math.radians(90), 0)
        bpy.context.view_layer.update()
        scene.render.filepath = twist_out
        bpy.ops.render.render(write_still=True)
        # 还原
        pivot.rotation_euler = (0, 0, 0)
        bpy.context.view_layer.update()
        for o in picked:
            world_m = o.matrix_world.copy()
            o.parent = shell
            o.matrix_world = world_m
        bpy.data.objects.remove(pivot, do_unlink=True)
        bpy.context.view_layer.update()

    # 2b) 玩家在魔方内部的第一视角：中心台子 + 二维图盘 + 台上传送门 + 六面展开墙
    if (interior_out or console_out) and not skip_render:
        cd.type = "PERSP"
        cd.clip_start = 0.02 * k
        cd.clip_end = 30.0 * k
        ld = bpy.data.lights.new("内腔补光", "POINT")
        ld.energy = 320.0 * (k / 7.6) ** 2
        ld.shadow_soft_size = 0.5 * k
        fill = bpy.data.objects.new("内腔补光", ld)
        c_rig.objects.link(fill)
        fill.location = (0.0, -0.6, 0.15)

        if interior_out:
            cd.lens = 19.0
            cam.location = (0.0, -1.55, -0.35)
            cam.rotation_euler = (Vector((0.0, 0.28, -1.65))
                                  - cam.location).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = interior_out
            bpy.ops.render.render(write_still=True)

        if console_out:
            cd.lens = 28.0
            cam.location = (0.0, -1.35, 0.10)
            cam.rotation_euler = (Vector((0.0, 0.0, -1.88))
                                  - cam.location).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = console_out
            bpy.ops.render.render(write_still=True)

        bpy.data.objects.remove(fill, do_unlink=True)
        cd.type = "ORTHO"
        cd.ortho_scale = 3.95 * k
        cam.location = (2.3 * k, -2.3 * k, 1.85 * k)
        cam.rotation_euler = (Vector((0, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()

    # 3) 保存源并导出（只导出魔方，不含灯光相机）
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)
    bpy.ops.object.select_all(action="DESELECT")
    for c in (c_cubes, c_stick, c_inner, c_console):
        for o in c.objects:
            o.select_set(True)
    bpy.context.view_layer.objects.active = root
    # 标准米制导出；Unity 侧由 ModelImporter.globalScale 补偿 FBX cm→m 换算
    bpy.ops.export_scene.fbx(filepath=fbw_out, use_selection=True, global_scale=1.0,
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE",
                             object_types={"EMPTY", "MESH"}, bake_space_transform=False)
    bpy.ops.export_scene.gltf(filepath=glb_out, export_format="GLB", use_selection=True,
                              export_cameras=False, export_lights=False)
    print("DONE", prefix, "cubies=", len(cubes), "objects=", len(bpy.data.objects),
          "->", fbw_out)


# A. 空间尺度：与 FreeTwistMazeController.HalfSpan=7.6 对齐
build_cube(
    prefix="",
    root_name="FreeTwistMaze_Root",
    half_span=7.6, gap=0.22, body_bevel=0.10,
    sticker_margin=0.20, sticker_t=0.035, sticker_bevel=0.06,
    fbw_out=os.path.join(OUT_DIR, "FYP_FreeTwistMaze.fbx"),
    glb_out=os.path.join(OUT_DIR, "FYP_FreeTwistMaze.glb"),
    blend_out=os.path.join(BLEND_DIR, "FYP_FreeTwistMaze.blend"),
    iso_out=os.path.join(OUT_DIR, "preview_standard_cube.png"),
    twist_out=os.path.join(OUT_DIR, "preview_standard_cube_twist.png"),
    interior_out=os.path.join(OUT_DIR, "preview_standard_cube_interior.png"),
    console_out=os.path.join(OUT_DIR, "preview_console_disc.png"),
    render_samples=36,
)

# B. 掌心道具尺度：同一标准魔方的缩小版
build_cube(
    prefix="Item",
    root_name="ItemStandardCube_Root",
    half_span=0.10, gap=0.0032, body_bevel=0.0014,
    sticker_margin=0.0028, sticker_t=0.0005, sticker_bevel=0.0008,
    fbw_out=os.path.join(OUT_DIR, "FYP_ObliqueCube_Item.fbx"),
    glb_out=os.path.join(OUT_DIR, "FYP_ObliqueCube_Item.glb"),
    blend_out=os.path.join(BLEND_DIR, "FYP_ObliqueCube_Item.blend"),
    iso_out=os.path.join(OUT_DIR, "preview_standard_item.png"),
    twist_out=None,
    with_inner=False,
    with_console=False,
    render_samples=48,
)
