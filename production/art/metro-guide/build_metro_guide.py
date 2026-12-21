# -*- coding: utf-8 -*-
"""
Metro 站非人拟人引导者「03:15 列车引路者 / MetroGuide」建模 + 绑骨 + 动画 + 多视角预览渲染脚本。
适用：Blender 5.3.1（通过 Blender MCP 端口 9876 直接在前台窗口执行，也可 CLI 执行）。

设计主题（非人 · 怪异礼貌 · 100% 地铁站元素）：
  - 头：流线型复古地铁车头驾驶室 + 额头发光绿色 EXIT 方向牌 + 居中 3D 模拟站钟面（03:15 独立时分针）
        + 不对称冷青/暖琥珀信号灯眼 + 下颌 PA 广播扬声器 + 顶部受电弓天线鳍
  - 躯干：微前倾的窄长瓦楞地铁车厢 + 两侧冷青微光车窗 + 胸前站点线路控制台/票钳/喇叭格栅
        + 左肩信号灯柱 + 右肩地铁垂吊拉环 ×2 + 背部车钩/排风扇/双黄铜扶手杆/双红尾灯
  - 四肢：车厢风琴褶关节 + 转向架油压避震长腿 + 车钩双足；左手提冷青信号引路灯，右手配腕部指引表盘
  - 骨骼与动画：刚性骨骼绑定（零金属拉丝撕裂）+ Idle / Talk / GuidePoint 三套循环动作
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

REPO_ROOT = r"E:\Github\FYP"
ATLAS_PATH = os.path.join(REPO_ROOT, "Assets", "Art", "Worlds", "Metro", "Textures", "PixelArt---EA01-Metro_Diff_clean.png")
OUT_DIR = os.path.join(REPO_ROOT, "production", "art", "metro-guide")
PREVIEW_DIR = os.path.join(REPO_ROOT, "PortalDumps")
BLEND_PATH = os.path.join(OUT_DIR, "metro_guide.blend")
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

ATLAS_SIZE = 2048.0

# =====================================================================
# 1. 清理场景（幂等重建）
# =====================================================================
def reset_scene():
    if bpy.context.active_object and bpy.context.active_object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)
    for arm in list(bpy.data.armatures):
        bpy.data.armatures.remove(arm)
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act)
    for cam in list(bpy.data.cameras):
        bpy.data.cameras.remove(cam)
    for lgt in list(bpy.data.lights):
        bpy.data.lights.remove(lgt)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)


# =====================================================================
# 2. 材质系统（融合 Metro 像素图集 + 暗色工业 PBR + 磷光自发光）
# =====================================================================
def srgb_to_lin(hex_str):
    h = hex_str.lstrip('#')
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


def make_pbr_mat(name, hex_col, metallic=0.35, rough=0.48, emit_hex=None, emit_strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = srgb_to_lin(hex_col)
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = rough
    if emit_hex and emit_strength > 0.0:
        if 'Emission Color' in bsdf.inputs:
            bsdf.inputs['Emission Color'].default_value = srgb_to_lin(emit_hex)
            bsdf.inputs['Emission Strength'].default_value = emit_strength
        elif 'Emission' in bsdf.inputs:
            bsdf.inputs['Emission'].default_value = srgb_to_lin(emit_hex)
    return m


def make_atlas_tile_mat(name, tile_xywh, tint="#FFFFFF", metallic=0.15, rough=0.55, emit_strength=0.0):
    """采样 Metro 像素图集 PixelArt---EA01-Metro_Diff_clean.png 的单个瓦片（Closest 采样保像素质感）。"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = rough

    img = bpy.data.images.get("MetroAtlas") or bpy.data.images.load(ATLAS_PATH)
    img.name = "MetroAtlas"

    tc = nt.nodes.new('ShaderNodeTexCoord')
    mp = nt.nodes.new('ShaderNodeMapping')
    tx = nt.nodes.new('ShaderNodeTexImage')
    tx.image = img
    tx.interpolation = 'Closest'
    tx.extension = 'EXTEND'

    x, y, w, h = tile_xywh
    su = (w - 1.0) / ATLAS_SIZE
    sv = (h - 1.0) / ATLAS_SIZE
    ou = (x + 0.5) / ATLAS_SIZE
    ov = 1.0 - (y + h - 0.5) / ATLAS_SIZE
    mp.inputs['Scale'].default_value = (su, sv, 1.0)
    mp.inputs['Location'].default_value = (ou, ov, 0.0)

    nt.links.new(tc.outputs['UV'], mp.inputs['Vector'])
    nt.links.new(mp.outputs['Vector'], tx.inputs['Vector'])
    nt.links.new(tx.outputs['Color'], bsdf.inputs['Base Color'])

    if emit_strength > 0.0:
        if 'Emission Color' in bsdf.inputs:
            nt.links.new(tx.outputs['Color'], bsdf.inputs['Emission Color'])
            bsdf.inputs['Emission Strength'].default_value = emit_strength
    return m


def make_clock_dial_mat(name="M_ClockDial"):
    """程序生成清晰的复古 03:15 奶白发光站钟表盘贴图（128×128 Closest 像素感），不糊不歪。"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Metallic'].default_value = 0.05
    bsdf.inputs['Roughness'].default_value = 0.35

    img_name = "MetroGuide_ClockDial_128"
    old = bpy.data.images.get(img_name)
    if old:
        bpy.data.images.remove(old)
    img = bpy.data.images.new(img_name, width=128, height=128, alpha=False)
    pixels = [0.0] * (128 * 128 * 4)
    cx, cy = 63.5, 63.5
    for y in range(128):
        for x in range(128):
            dx, dy = x - cx, y - cy
            r = math.hypot(dx, dy)
            # 外圈冷青暗边 + 复古奶白表盘 + 12 刻度 + 3/6/9/12 粗刻度 + 微弱琥珀晕影
            if r > 60.0:
                col = (0.04, 0.07, 0.09, 1.0)
            elif r > 54.0:
                col = (0.16, 0.25, 0.26, 1.0)
            else:
                # 暖奶白略带做旧暗角
                vign = 0.82 + 0.18 * (1.0 - r / 54.0)
                col = (0.95 * vign, 0.91 * vign, 0.78 * vign, 1.0)
                # 12 个小时刻度
                if 41.0 <= r <= 51.0:
                    ang = math.degrees(math.atan2(dx, dy)) % 30.0
                    dist_tick = min(ang, 30.0 - ang)
                    w_tick = 2.8 if (48.5 <= r <= 52.5) else 1.8
                    # 判断主刻度（0, 30, 60...）
                    ang_full = math.degrees(math.atan2(dx, dy)) % 360.0
                    dist_major = min(ang_full % 90.0, 90.0 - (ang_full % 90.0))
                    if dist_major < 3.6 and r >= 39.0:
                        col = (0.06, 0.09, 0.11, 1.0)
                    elif dist_tick < w_tick * (54.0 / max(r, 1.0)) * 0.35 and r >= 43.0:
                        col = (0.12, 0.16, 0.18, 1.0)
                # 内轨细圈
                if 35.5 <= r <= 37.0:
                    col = (0.22, 0.28, 0.28, 1.0)
                # 中央 03:15 暗印标环
                if r < 5.0:
                    col = (0.08, 0.10, 0.11, 1.0)
            idx = (y * 128 + x) * 4
            pixels[idx:idx + 4] = col
    img.pixels = pixels
    img.pack()

    tx = nt.nodes.new('ShaderNodeTexImage')
    tx.image = img
    tx.interpolation = 'Closest'
    nt.links.new(tx.outputs['Color'], bsdf.inputs['Base Color'])
    if 'Emission Color' in bsdf.inputs:
        nt.links.new(tx.outputs['Color'], bsdf.inputs['Emission Color'])
        bsdf.inputs['Emission Strength'].default_value = 1.15
    return m


def make_route_strip_mat(name="M_RouteStrip"):
    """胸口垂直发光线路图条（青线 + 琥珀站点圆点，极高 Metro 辨识度）。"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Metallic'].default_value = 0.05
    bsdf.inputs['Roughness'].default_value = 0.25

    img_name = "MetroGuide_RouteStrip_64"
    old = bpy.data.images.get(img_name)
    if old:
        bpy.data.images.remove(old)
    img = bpy.data.images.new(img_name, width=64, height=128, alpha=False)
    pixels = [0.0] * (64 * 128 * 4)
    stations = [18, 40, 64, 88, 108]
    for y in range(128):
        for x in range(64):
            col = (0.02, 0.06, 0.08, 1.0)
            # 边框
            if x < 3 or x >= 61 or y < 3 or y >= 125:
                col = (0.10, 0.24, 0.24, 1.0)
            # 中央垂直青色轨线
            elif 29 <= x <= 34 and 14 <= y <= 112:
                col = (0.16, 0.85, 0.72, 1.0)
            # 左侧横向小刻度条
            elif 8 <= x <= 22 and (y % 8 == 0) and 16 <= y <= 110:
                col = (0.08, 0.32, 0.28, 1.0)
            # 站点圆点（首尾琥珀，中段磷光白青）
            for si, sy in enumerate(stations):
                r = math.hypot(x - 31.5, y - sy)
                if r <= 6.5:
                    if r <= 4.2:
                        col = (1.0, 0.68, 0.22, 1.0) if si in (0, 4) else (0.88, 1.0, 0.96, 1.0)
                    else:
                        col = (0.15, 0.45, 0.40, 1.0)
            idx = (y * 64 + x) * 4
            pixels[idx:idx + 4] = col
    img.pixels = pixels
    img.pack()

    tx = nt.nodes.new('ShaderNodeTexImage')
    tx.image = img
    tx.interpolation = 'Closest'
    nt.links.new(tx.outputs['Color'], bsdf.inputs['Base Color'])
    if 'Emission Color' in bsdf.inputs:
        nt.links.new(tx.outputs['Color'], bsdf.inputs['Emission Color'])
        bsdf.inputs['Emission Strength'].default_value = 2.2
    return m


def build_materials():
    M = {}
    # 工业金属与橡胶
    M['hull']       = make_pbr_mat("MG_HullSteel",     "#36465A", metallic=0.62, rough=0.42)
    M['hull_dark']  = make_pbr_mat("MG_DarkChassis",   "#1B222C", metallic=0.55, rough=0.50)
    M['hull_light'] = make_pbr_mat("MG_TrimSteel",     "#586B82", metallic=0.72, rough=0.35)
    M['brass']      = make_pbr_mat("MG_AgedBrass",     "#C8933A", metallic=0.85, rough=0.30)
    M['copper']     = make_pbr_mat("MG_DarkCopper",    "#8E5630", metallic=0.80, rough=0.38)
    M['rubber']     = make_pbr_mat("MG_BellowsRubber", "#15191F", metallic=0.05, rough=0.82)
    M['yellow']     = make_pbr_mat("MG_HazardYellow",  "#E5A424", metallic=0.20, rough=0.45)
    M['red_paint']  = make_pbr_mat("MG_ButtonRed",     "#C93028", metallic=0.18, rough=0.40)
    M['cream']      = make_pbr_mat("MG_ClockHand",     "#10151A", metallic=0.40, rough=0.32)
    # 发光件（冷青磷光 / 暖琥珀 / 绿 EXIT / 红尾灯）
    M['glow_cyan']  = make_pbr_mat("MG_GlowCyan",      "#39F2C8", metallic=0.05, rough=0.18, emit_hex="#39F2C8", emit_strength=4.5)
    M['glow_win']   = make_pbr_mat("MG_GlowWindow",    "#2AD8BE", metallic=0.05, rough=0.22, emit_hex="#26C9B4", emit_strength=2.6)
    M['glow_amber'] = make_pbr_mat("MG_GlowAmber",     "#FFB347", metallic=0.05, rough=0.18, emit_hex="#FFAA33", emit_strength=4.8)
    M['glow_red']   = make_pbr_mat("MG_GlowRed",       "#FF3B30", metallic=0.05, rough=0.18, emit_hex="#FF3B30", emit_strength=4.2)
    M['glow_green'] = make_pbr_mat("MG_GlowGreen",     "#3EE68A", metallic=0.05, rough=0.20, emit_hex="#3EE68A", emit_strength=3.8)
    M['glow_white'] = make_pbr_mat("MG_GlowWhite",     "#E8FFF8", metallic=0.05, rough=0.15, emit_hex="#E8FFF8", emit_strength=5.0)
    # 程序与图集贴图材质
    M['clock_dial']  = make_clock_dial_mat("MG_ClockDial")
    M['route_strip'] = make_route_strip_mat("MG_RouteStrip")
    # 直接采样 Metro 场景像素图集瓦片（与 Metro.unity 100% 同源！）
    M['atlas_exit']   = make_atlas_tile_mat("MG_AtlasExit",   (1434, 344, 134, 80), metallic=0.08, rough=0.30, emit_strength=2.2)
    M['atlas_vent']   = make_atlas_tile_mat("MG_AtlasVent",   (1104, 848, 134, 134), metallic=0.50, rough=0.50, emit_strength=0.0)
    M['atlas_num']    = make_atlas_tile_mat("MG_AtlasNum1155",(1210, 1746, 170, 96), metallic=0.10, rough=0.30, emit_strength=1.5)
    M['atlas_hazard'] = make_atlas_tile_mat("MG_AtlasWarn",   (902, 576, 134, 134), metallic=0.20, rough=0.45, emit_strength=0.35)
    return M


# =====================================================================
# 3. 几何建模辅助（纯 bmesh，带倒角与光滑/硬边控制，所有坐标用世界空间构造以便精准对接骨骼）
# =====================================================================
def _new_obj_from_bm(name, bm, mat, col, smooth=False, bevel_width=0.0):
    if bevel_width > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel_width, segments=2,
                        affect='EDGES', clamp_overlap=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    if smooth:
        for p in mesh.polygons:
            p.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    return obj


def add_box(name, center, size, mat, col, rot=(0, 0, 0), bevel=0.004, taper_top=1.0, taper_front=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        vx = v.co.x * sx
        vy = v.co.y * sy
        vz = v.co.z * sz
        if vz > 0 and taper_top != 1.0:
            vx *= taper_top
            vy *= taper_top
        if vy < 0 and taper_front != 1.0:
            vx *= taper_front
            vz *= taper_front
        v.co = Vector((vx, vy, vz))
    o = _new_obj_from_bm(name, bm, mat, col, smooth=False, bevel_width=bevel)
    o.location = Vector(center)
    o.rotation_euler = Euler(rot, 'XYZ')
    return o


def add_cyl(name, p0, p1, r0, r1, mat, col, seg=16, smooth=True, bevel=0.0):
    v0, v1 = Vector(p0), Vector(p1)
    axis = v1 - v0
    length = axis.length
    if length < 1e-5:
        length = 1e-4
        axis = Vector((0, 0, 1))
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                          radius1=r0, radius2=r1, depth=length)
    o = _new_obj_from_bm(name, bm, mat, col, smooth=smooth, bevel_width=bevel)
    o.location = (v0 + v1) * 0.5
    q = Vector((0, 0, 1)).rotation_difference(axis.normalized())
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = q
    o.rotation_mode = 'XYZ'
    return o


def add_sphere(name, center, radius, mat, col, scale=(1, 1, 1), seg=18, rings=12):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=radius)
    o = _new_obj_from_bm(name, bm, mat, col, smooth=True)
    o.location = Vector(center)
    o.scale = Vector(scale)
    return o


def add_torus(name, center, major_r, minor_r, mat, col, rot=(0, 0, 0), seg_maj=24, seg_min=10):
    bm = bmesh.new()
    verts_grid = []
    for i in range(seg_maj):
        a = 2.0 * math.pi * i / seg_maj
        ca, sa = math.cos(a), math.sin(a)
        ring = []
        for j in range(seg_min):
            b = 2.0 * math.pi * j / seg_min
            cb, sb = math.cos(b), math.sin(b)
            rr = major_r + minor_r * cb
            ring.append(bm.verts.new((rr * ca, rr * sa, minor_r * sb)))
        verts_grid.append(ring)
    for i in range(seg_maj):
        ni = (i + 1) % seg_maj
        for j in range(seg_min):
            nj = (j + 1) % seg_min
            bm.faces.new((verts_grid[i][j], verts_grid[ni][j], verts_grid[ni][nj], verts_grid[i][nj]))
    o = _new_obj_from_bm(name, bm, mat, col, smooth=True)
    o.location = Vector(center)
    o.rotation_euler = Euler(rot, 'XYZ')
    return o


def add_panel_uv(name, center, width, height, mat, col, rot=(0, 0, 0), thickness=0.012):
    """带正面 0..1 完整 UV 的面板（正面朝 -Y，贴图绝不镜像/拉伸）。"""
    bm = bmesh.new()
    hw, hh, ht = width * 0.5, height * 0.5, thickness * 0.5
    # 前面 (-Y)：左下(-hw,-ht,-hh) 右下(+hw,-ht,-hh) 右上(+hw,-ht,+hh) 左上(-hw,-ht,+hh)
    v_f = [
        bm.verts.new((-hw, -ht, -hh)),
        bm.verts.new((+hw, -ht, -hh)),
        bm.verts.new((+hw, -ht, +hh)),
        bm.verts.new((-hw, -ht, +hh)),
    ]
    v_b = [
        bm.verts.new((-hw, +ht, -hh)),
        bm.verts.new((+hw, +ht, -hh)),
        bm.verts.new((+hw, +ht, +hh)),
        bm.verts.new((-hw, +ht, +hh)),
    ]
    f_front = bm.faces.new((v_f[0], v_f[1], v_f[2], v_f[3]))
    bm.faces.new((v_b[3], v_b[2], v_b[1], v_b[0]))
    bm.faces.new((v_b[0], v_b[1], v_f[1], v_f[0]))
    bm.faces.new((v_b[1], v_b[2], v_f[2], v_f[1]))
    bm.faces.new((v_b[2], v_b[3], v_f[3], v_f[2]))
    bm.faces.new((v_b[3], v_b[0], v_f[0], v_f[3]))

    uv_layer = bm.loops.layers.uv.new("UVMap")
    uvs = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    for loop, uv in zip(f_front.loops, uvs):
        loop[uv_layer].uv = uv
    for f in bm.faces:
        if f != f_front:
            for loop in f.loops:
                loop[uv_layer].uv = (0.02, 0.02)

    o = _new_obj_from_bm(name, bm, mat, col, smooth=False)
    o.location = Vector(center)
    o.rotation_euler = Euler(rot, 'XYZ')
    return o


def add_disc_uv(name, center, radius, depth, mat, col, rot=(0, 0, 0), seg=32):
    """正面朝 -Y 的圆形 UV 盘（用于站钟表盘）。"""
    bm = bmesh.new()
    front_ring = []
    back_ring = []
    for i in range(seg):
        a = 2.0 * math.pi * i / seg
        x = math.cos(a) * radius
        z = math.sin(a) * radius
        front_ring.append(bm.verts.new((x, -depth * 0.5, z)))
        back_ring.append(bm.verts.new((x, +depth * 0.5, z)))
    f_front = bm.faces.new(front_ring)
    bm.faces.new(list(reversed(back_ring)))
    for i in range(seg):
        ni = (i + 1) % seg
        bm.faces.new((back_ring[i], back_ring[ni], front_ring[ni], front_ring[i]))
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for loop in f_front.loops:
        co = loop.vert.co
        u = 0.5 + (co.x / (2.0 * radius))
        v = 0.5 + (co.z / (2.0 * radius))
        loop[uv_layer].uv = (u, v)
    for f in bm.faces:
        if f != f_front:
            for loop in f.loops:
                loop[uv_layer].uv = (0.05, 0.05)
    o = _new_obj_from_bm(name, bm, mat, col, smooth=False)
    o.location = Vector(center)
    o.rotation_euler = Euler(rot, 'XYZ')
    return o


def add_tube_path(name, points, radius, mat, col, seg=10):
    """沿折线扫掠圆管（用于弯曲黄铜扶手杆、电缆、提灯提手）。"""
    bm = bmesh.new()
    pts = [Vector(p) for p in points]
    rings = []
    prev_up = Vector((0, 0, 1))
    for i, p in enumerate(pts):
        if i == 0:
            t = (pts[1] - pts[0]).normalized()
        elif i == len(pts) - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = ((pts[i + 1] - pts[i]).normalized() + (pts[i] - pts[i - 1]).normalized()).normalized()
        if abs(t.dot(prev_up)) > 0.95:
            prev_up = Vector((1, 0, 0))
        side = t.cross(prev_up).normalized()
        up = side.cross(t).normalized()
        prev_up = up
        ring = []
        for k in range(seg):
            a = 2.0 * math.pi * k / seg
            v = p + (side * math.cos(a) + up * math.sin(a)) * radius
            ring.append(bm.verts.new(v))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for k in range(seg):
            nk = (k + 1) % seg
            bm.faces.new((rings[i][k], rings[i][nk], rings[i + 1][nk], rings[i + 1][k]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    return _new_obj_from_bm(name, bm, mat, col, smooth=True)


# =====================================================================
# 4. 骨骼坐标蓝图（Z=0 地面，正面朝 -Y，总高 ~2.20m）
# =====================================================================
BONES_SPEC = {
    # name: (head, tail, parent)
    "Root":           ((0.0, 0.0, 0.00),    (0.0, 0.0, 0.25),   None),
    "Pelvis":         ((0.0, 0.0, 1.00),    (0.0, 0.0, 1.15),   "Root"),
    "Spine":          ((0.0, 0.0, 1.14),    (0.0, -0.02, 1.38), "Pelvis"),
    "Chest":          ((0.0, -0.02, 1.38),  (0.0, -0.04, 1.66), "Spine"),
    "Neck":           ((0.0, -0.04, 1.66),  (0.0, -0.06, 1.80), "Chest"),
    "Head":           ((0.0, -0.06, 1.80),  (0.0, -0.07, 2.12), "Neck"),
    "ClockHourHand":  ((0.0, -0.228, 1.97), (0.0, -0.228, 2.025), "Head"),
    "ClockMinuteHand":((0.0, -0.232, 1.97), (0.075, -0.232, 1.97), "Head"),
    "JawSpeaker":     ((0.0, -0.15, 1.86),  (0.0, -0.22, 1.82), "Head"),
    "Antenna":        ((0.0, -0.02, 2.13),  (0.0, 0.04, 2.26),  "Head"),
    # 左臂（+X）：自然微屈，提着冷青信号引路灯
    "Shoulder_L":     ((0.23, -0.03, 1.59), (0.33, -0.03, 1.57), "Chest"),
    "UpperArm_L":     ((0.33, -0.03, 1.57), (0.40, 0.01, 1.26),  "Shoulder_L"),
    "Forearm_L":      ((0.40, 0.01, 1.26),  (0.42, -0.18, 1.05), "UpperArm_L"),
    "Hand_L":         ((0.42, -0.18, 1.05), (0.42, -0.28, 1.00), "Forearm_L"),
    "Lantern_L":      ((0.42, -0.27, 1.00), (0.42, -0.27, 0.72), "Hand_L"),
    # 右臂（-X）：礼貌微抬，用于对话手势与指引
    "Shoulder_R":     ((-0.23, -0.03, 1.59),(-0.33, -0.03, 1.57),"Chest"),
    "UpperArm_R":     ((-0.33, -0.03, 1.57),(-0.42, -0.02, 1.26),"Shoulder_R"),
    "Forearm_R":      ((-0.42, -0.02, 1.26),(-0.34, -0.24, 1.16),"UpperArm_R"),
    "Hand_R":         ((-0.34, -0.24, 1.16),(-0.28, -0.34, 1.18),"Forearm_R"),
    "GrabStrap_R":    ((-0.36, -0.02, 1.72),(-0.36, -0.02, 1.50),"Shoulder_R"),
    # 双腿（微不对称站姿，自然不死板）
    "Thigh_L":        ((0.14, 0.00, 0.98),  (0.16, -0.04, 0.55), "Pelvis"),
    "Shin_L":         ((0.16, -0.04, 0.55), (0.17, 0.02, 0.11),  "Thigh_L"),
    "Foot_L":         ((0.17, 0.02, 0.11),  (0.18, -0.14, 0.02), "Shin_L"),
    "Thigh_R":        ((-0.14, 0.00, 0.98), (-0.16, 0.03, 0.55), "Pelvis"),
    "Shin_R":         ((-0.16, 0.03, 0.55), (-0.17, 0.07, 0.11), "Thigh_R"),
    "Foot_R":         ((-0.17, 0.07, 0.11), (-0.20, -0.09, 0.02),"Shin_R"),
}


# =====================================================================
# 5. 构建全部 MetroGuide 零件（每个零件标记所属骨骼名）
# =====================================================================
def build_parts(M, col):
    parts = []  # list of (obj, bone_name)

    def reg(obj, bone):
        parts.append((obj, bone))
        return obj

    # ---------- A. 骨盆与车厢风琴褶腰部 (Pelvis & Spine) ----------
    # 骨盆主框架
    reg(add_box("Pelvis_Core", (0.0, 0.0, 1.04), (0.34, 0.23, 0.13), M['hull_dark'], col, bevel=0.008), "Pelvis")
    # 两侧微型铁路缓冲器圆盘
    for s in (-1, 1):
        reg(add_cyl(f"HipBuffer_{s}", (s * 0.165, 0.0, 1.03), (s * 0.215, 0.0, 1.03), 0.048, 0.042, M['hull'], col, seg=16), "Pelvis")
        reg(add_cyl(f"HipBufferRing_{s}", (s * 0.212, 0.0, 1.03), (s * 0.222, 0.0, 1.03), 0.044, 0.044, M['yellow'], col, seg=16), "Pelvis")
    # 正面腰牌：11:55 像素图集站牌 + 黄铜框
    reg(add_box("BeltPlateFrame", (0.0, -0.122, 1.045), (0.16, 0.024, 0.095), M['brass'], col, bevel=0.003), "Pelvis")
    reg(add_panel_uv("BeltPlate_Num1155", (0.0, -0.135, 1.045), 0.138, 0.075, M['atlas_num'], col, thickness=0.006), "Pelvis")
    # 腰侧垂挂黄铜检票链环（左胯）
    reg(add_tube_path("HipChain_L", [(0.17, -0.06, 1.02), (0.20, -0.08, 0.93), (0.18, -0.04, 0.87), (0.16, 0.0, 0.93)], 0.008, M['brass'], col), "Pelvis")
    # 风琴褶腰部连接管（4 褶皱环）
    for i in range(4):
        z = 1.11 + i * 0.032
        r_w = 0.145 - (i % 2) * 0.015
        reg(add_box(f"WaistBellows_{i}", (0.0, -0.005 - i * 0.005, z), (r_w * 1.45, r_w * 1.15, 0.030), M['rubber'], col, bevel=0.004), "Spine")

    # ---------- B. 胸部：窄长瓦楞地铁车厢 + 发光侧窗 + 胸前控制台 + 背部扶手车钩 (Chest) ----------
    # 车厢主壳（轻微前倾 6°，显出礼貌倾听的怪异气质）
    chest_tilt = (math.radians(6.0), 0.0, 0.0)
    reg(add_box("Chest_MainHull", (0.0, -0.035, 1.42), (0.44, 0.30, 0.48), M['hull'], col, rot=chest_tilt, bevel=0.014, taper_top=0.92), "Chest")
    # 车厢顶部弧形拱顶盖
    reg(add_box("Chest_RoofCap", (0.0, -0.055, 1.65), (0.38, 0.26, 0.065), M['hull_light'], col, rot=chest_tilt, bevel=0.012, taper_top=0.84), "Chest")
    # 车厢下部裙边与警示黄条
    reg(add_box("Chest_LowerSkirt", (0.0, -0.012, 1.19), (0.42, 0.28, 0.07), M['hull_dark'], col, bevel=0.006), "Chest")
    reg(add_box("Chest_HazardBand", (0.0, -0.018, 1.215), (0.432, 0.292, 0.028), M['yellow'], col, bevel=0.002), "Chest")

    # 车厢两侧横向金属瓦楞肋 + 3 扇发光冷青乘客车窗（奇异的“胸腔里有微光车厢”感！）
    for s in (-1, 1):
        for rz in (1.28, 1.37, 1.46, 1.55):
            ry = -0.025 - (rz - 1.42) * math.tan(math.radians(6.0))
            reg(add_box(f"SideRib_{s}_{rz:.2f}", (s * 0.222, ry, rz), (0.018, 0.24, 0.016), M['hull_light'], col, rot=chest_tilt, bevel=0.002), "Chest")
        # 三扇嵌入车窗（黑胶框 + 发光冷青车窗玻璃）
        for wi, wz in enumerate((1.325, 1.415, 1.505)):
            wy = -0.028 - (wz - 1.42) * math.tan(math.radians(6.0))
            reg(add_box(f"SideWinFrame_{s}_{wi}", (s * 0.225, wy, wz), (0.016, 0.155, 0.068), M['rubber'], col, rot=chest_tilt, bevel=0.003), "Chest")
            reg(add_box(f"SideWinGlow_{s}_{wi}", (s * 0.231, wy, wz), (0.010, 0.132, 0.048), M['glow_win'], col, rot=chest_tilt, bevel=0.001), "Chest")

    # 胸前斜置站务控制台面板
    reg(add_box("ChestConsole_Box", (0.0, -0.195, 1.43), (0.34, 0.075, 0.32), M['hull_dark'], col, rot=(math.radians(9.0), 0.0, 0.0), bevel=0.008), "Chest")
    # 中央发光垂直线路站点图
    reg(add_box("RouteMap_Frame", (0.0, -0.236, 1.44), (0.11, 0.022, 0.24), M['brass'], col, rot=(math.radians(9.0), 0.0, 0.0), bevel=0.003), "Chest")
    reg(add_panel_uv("RouteMap_Strip", (0.0, -0.249, 1.44), 0.092, 0.218, M['route_strip'], col, rot=(math.radians(9.0), 0.0, 0.0), thickness=0.006), "Chest")
    # 右胸：PA 喇叭格栅（采样 Metro 图集）+ 三枚红/黄/青按钮
    reg(add_box("ChestVent_Box", (-0.115, -0.232, 1.465), (0.095, 0.020, 0.095), M['hull_light'], col, rot=(math.radians(9.0), 0.0, 0.0), bevel=0.002), "Chest")
    reg(add_panel_uv("ChestVent_Tile", (-0.115, -0.244, 1.465), 0.082, 0.082, M['atlas_vent'], col, rot=(math.radians(9.0), 0.0, 0.0), thickness=0.005), "Chest")
    for bi, (bz, bmat) in enumerate(((1.39, M['glow_red']), (1.355, M['glow_amber']), (1.32, M['glow_cyan']))):
        reg(add_cyl(f"ChestBtn_{bi}", (-0.115, -0.232, bz), (-0.115, -0.252, bz - 0.003), 0.013, 0.011, bmat, col, seg=12), "Chest")
    # 左胸：黄铜站务徽章 / 检票钳挂饰
    reg(add_box("BadgePlate_L", (0.115, -0.234, 1.485), (0.075, 0.016, 0.036), M['brass'], col, rot=(math.radians(9.0), 0.0, math.radians(-8.0)), bevel=0.003), "Chest")
    reg(add_box("BadgeCore_L", (0.115, -0.243, 1.485), (0.045, 0.008, 0.014), M['glow_cyan'], col, rot=(math.radians(9.0), 0.0, math.radians(-8.0)), bevel=0.001), "Chest")
    # 左胸下方警示三角贴花（取自图集）
    reg(add_panel_uv("ChestWarn_L", (0.115, -0.238, 1.375), 0.072, 0.072, M['atlas_hazard'], col, rot=(math.radians(9.0), 0.0, 0.0), thickness=0.005), "Chest")

    # 制服式高立领护颈圈
    reg(add_cyl("Collar_Outer", (0.0, -0.055, 1.66), (0.0, -0.062, 1.735), 0.115, 0.125, M['hull_dark'], col, seg=20), "Chest")
    reg(add_cyl("Collar_BrassTrim", (0.0, -0.062, 1.732), (0.0, -0.064, 1.748), 0.126, 0.122, M['brass'], col, seg=20), "Chest")

    # 背部：列车车钩箱 + 圆排风扇 + 双根高挑弯曲黄铜扶手杆（怪异的“车站支架光环”剪影！）+ 双红尾灯
    reg(add_box("Back_CouplerBox", (0.0, 0.145, 1.24), (0.24, 0.11, 0.16), M['hull_dark'], col, bevel=0.006), "Chest")
    for s in (-1, 1):
        reg(add_cyl(f"Back_TailLight_{s}", (s * 0.085, 0.195, 1.26), (s * 0.085, 0.212, 1.26), 0.022, 0.018, M['glow_red'], col, seg=14), "Chest")
    reg(add_cyl("Back_VentDrum", (0.0, 0.115, 1.48), (0.0, 0.175, 1.48), 0.11, 0.10, M['hull_dark'], col, seg=20), "Chest")
    reg(add_panel_uv("Back_VentGrille", (0.0, 0.180, 1.48), 0.15, 0.15, M['atlas_vent'], col, rot=(0.0, 0.0, math.pi), thickness=0.008), "Chest")
    for s in (-1, 1):
        rail_pts = [
            (s * 0.16, 0.14, 1.25),
            (s * 0.19, 0.19, 1.44),
            (s * 0.20, 0.19, 1.66),
            (s * 0.16, 0.12, 1.77),
            (s * 0.10, 0.06, 1.74),
        ]
        reg(add_tube_path(f"Back_Handrail_{s}", rail_pts, 0.015, M['brass'], col, seg=10), "Chest")
    # 背部垂落电源电缆尾巴
    reg(add_tube_path("Back_CableTail", [(0.0, 0.18, 1.18), (-0.04, 0.25, 1.02), (0.03, 0.28, 0.85), (0.08, 0.22, 0.72)], 0.016, M['rubber'], col, seg=10), "Chest")

    # ---------- C. 颈部 (Neck) ----------
    reg(add_cyl("Neck_Core", (0.0, -0.052, 1.69), (0.0, -0.068, 1.82), 0.056, 0.048, M['hull_dark'], col, seg=16), "Neck")
    for i in range(3):
        z = 1.715 + i * 0.032
        y = -0.056 - i * 0.004
        reg(add_torus(f"NeckRing_{i}", (0.0, y, z), 0.064, 0.011, M['rubber'], col, seg_maj=18, seg_min=8), "Neck")
    for s in (-1, 1):
        reg(add_tube_path(f"NeckCable_{s}", [(s * 0.08, -0.02, 1.68), (s * 0.095, -0.04, 1.75), (s * 0.07, -0.05, 1.82)], 0.008, M['glow_cyan'], col, seg=8), "Neck")

    # ---------- D. 头部：流线型复古地铁驾驶室 + EXIT 方向牌 + 03:15 模拟站钟 + 不对称信号眼 + PA 下颌 ----------
    # 主车头壳（前窄后宽、微微前俯 4° 礼貌看向较矮的玩家）
    head_rot = (math.radians(4.0), 0.0, 0.0)
    reg(add_box("Head_TrainCab", (0.0, -0.060, 1.985), (0.33, 0.34, 0.28), M['hull'], col, rot=head_rot, bevel=0.020, taper_front=0.88, taper_top=0.90), "Head")
    # 车头斜顶眉檐（复古列车驾驶室挡雨檐，让剪影一眼像地铁车头）
    reg(add_box("Head_BrowVisor", (0.0, -0.205, 2.115), (0.32, 0.11, 0.028), M['hull_light'], col, rot=(math.radians(14.0), 0.0, 0.0), bevel=0.005), "Head")
    # 车头前脸暗色凹槽面罩（正面位于 y ≈ -0.222）
    reg(add_box("Head_VisorBay", (0.0, -0.202, 1.985), (0.285, 0.044, 0.220), M['hull_dark'], col, rot=head_rot, bevel=0.008), "Head")

    # 额头发光绿色「EXIT」方向牌（稳稳立在车头眉檐正上方，100% 不遮挡！）
    reg(add_box("Head_ExitBox", (0.0, -0.198, 2.158), (0.195, 0.048, 0.078), M['hull_dark'], col, rot=head_rot, bevel=0.004), "Head")
    reg(add_panel_uv("Head_ExitSign", (0.0, -0.224, 2.158), 0.172, 0.060, M['atlas_exit'], col, rot=head_rot, thickness=0.008), "Head")

    # 中央大圆复古站钟（03:15）：黄铜表圈 + 完整外露的发光奶白表盘（正面 y=-0.239）+ 独立 3D 时针/分针！
    clock_c = Vector((0.0, -0.234, 1.985))
    reg(add_torus("Clock_Bezel", clock_c, 0.096, 0.015, M['brass'], col, rot=(math.radians(90.0 + 4.0), 0.0, 0.0), seg_maj=32, seg_min=10), "Head")
    reg(add_disc_uv("Clock_Dial", clock_c + Vector((0.0, 0.001, 0.0)), 0.090, 0.010, M['clock_dial'], col, rot=head_rot, seg=32), "Head")
    # 3D 时针（短粗深黑，指 ~3 点偏下）与 3D 分针（细长深黑，指 ~12 点偏右 03 分）+ 细青色秒针（层次分明！）
    reg(add_box("Clock_HourHand", (0.024, -0.242, 1.981), (0.054, 0.005, 0.012), M['cream'], col, rot=(math.radians(4.0), math.radians(12.0), 0.0), bevel=0.001), "ClockHourHand")
    reg(add_box("Clock_MinHand", (0.030, -0.246, 1.995), (0.068, 0.004, 0.007), M['cream'], col, rot=(math.radians(4.0), math.radians(-18.0), 0.0), bevel=0.001), "ClockMinuteHand")
    reg(add_box("Clock_SecHand", (-0.018, -0.249, 2.008), (0.004, 0.003, 0.056), M['glow_red'], col, rot=(math.radians(4.0), math.radians(-38.0), 0.0), bevel=0.0), "ClockMinuteHand")
    reg(add_cyl("Clock_Cap", (0.0, -0.237, 1.985), (0.0, -0.254, 1.985), 0.012, 0.008, M['brass'], col, seg=14), "Head")

    # 不对称双眼信号灯（左右都清晰嵌在车头正面脸颊上，绝不缩进侧面！）
    # 左眼 (+X)：圆润冷青头灯 + 黄铜灯罩
    reg(add_cyl("EyeL_Hood", (0.118, -0.206, 2.005), (0.118, -0.240, 2.003), 0.036, 0.032, M['brass'], col, seg=18), "Head")
    reg(add_sphere("EyeL_Glow", (0.118, -0.239, 2.003), 0.025, M['glow_cyan'], col, scale=(1.0, 0.55, 1.0)), "Head")
    # 右眼 (-X)：竖长暖琥珀信号缝眼（在正面清晰可见，强化“怪异不对称”魅力）
    reg(add_box("EyeR_Frame", (-0.118, -0.222, 2.002), (0.054, 0.034, 0.076), M['hull_light'], col, rot=head_rot, bevel=0.005), "Head")
    reg(add_box("EyeR_Glow", (-0.118, -0.240, 2.002), (0.032, 0.012, 0.054), M['glow_amber'], col, rot=head_rot, bevel=0.003), "Head")
    # 车头两侧微型耳罩
    for s in (-1, 1):
        reg(add_box(f"Head_Ear_{s}", (s * 0.180, -0.055, 1.985), (0.036, 0.11, 0.085), M['hull_light'], col, rot=head_rot, bevel=0.005), "Head")
        reg(add_cyl(f"Head_EarBolt_{s}", (s * 0.195, -0.055, 1.985), (s * 0.212, -0.055, 1.985), 0.018, 0.015, M['brass'], col, seg=12), "Head")

    # 下颌 PA 广播扬声器组件（完全露在防撞黄条上方，清晰可读，挂在 JawSpeaker 骨骼对话时微动！）
    reg(add_box("Jaw_Housing", (0.0, -0.220, 1.880), (0.155, 0.060, 0.052), M['hull_light'], col, rot=head_rot, bevel=0.005), "JawSpeaker")
    for li in range(3):
        reg(add_box(f"Jaw_Louver_{li}", (0.0, -0.252, 1.867 + li * 0.012), (0.120, 0.010, 0.005), M['hull_dark'], col, rot=head_rot, bevel=0.001), "JawSpeaker")
    reg(add_box("Jaw_WaveBar", (0.0, -0.256, 1.880), (0.048, 0.008, 0.010), M['glow_cyan'], col, rot=head_rot, bevel=0.001), "JawSpeaker")
    # 最底部车头防撞排障黄杠（位于下颌下方，不遮挡扬声器）
    reg(add_box("Head_Cowcatcher", (0.0, -0.218, 1.838), (0.285, 0.072, 0.026), M['yellow'], col, rot=head_rot, bevel=0.004), "Head")

    # 车头顶部受电弓天线鳍 + 顶灯（挂 Antenna 骨骼，随点头轻微弹动）
    reg(add_box("Roof_LightBar", (0.0, -0.02, 2.140), (0.11, 0.045, 0.022), M['glow_amber'], col, rot=head_rot, bevel=0.003), "Antenna")
    for s in (-1, 1):
        ant_pts = [
            (s * 0.080, -0.03, 2.135),
            (s * 0.105, 0.02, 2.230),
            (s * 0.135, 0.09, 2.285),
        ]
        reg(add_tube_path(f"Roof_Antenna_{s}", ant_pts, 0.008, M['brass'], col, seg=8), "Antenna")
        reg(add_sphere(f"Roof_AntTip_{s}", ant_pts[-1], 0.014, M['glow_cyan'] if s > 0 else M['glow_red'], col, seg=12, rings=8), "Antenna")

    # ---------- E. 左右肩不对称地铁站构件 ----------
    # 左肩 (+X)：小型信号灯柱（立在肩上的活体信号机！）
    reg(add_cyl("ShL_Pivot", (0.24, -0.03, 1.59), (0.33, -0.03, 1.59), 0.058, 0.052, M['hull_dark'], col, seg=16), "Shoulder_L")
    reg(add_box("ShL_Fender", (0.32, -0.03, 1.63), (0.12, 0.14, 0.055), M['hull'], col, rot=(0, math.radians(-14), 0), bevel=0.006), "Shoulder_L")
    reg(add_cyl("ShL_SignalPole", (0.31, 0.01, 1.65), (0.31, 0.01, 1.84), 0.018, 0.014, M['brass'], col, seg=12), "Shoulder_L")
    reg(add_cyl("ShL_SignalCage", (0.31, 0.01, 1.84), (0.31, 0.01, 1.93), 0.036, 0.036, M['glow_cyan'], col, seg=14), "Shoulder_L")
    reg(add_cyl("ShL_SignalCap", (0.31, 0.01, 1.93), (0.31, 0.01, 1.96), 0.045, 0.020, M['hull_dark'], col, seg=14), "Shoulder_L")

    # 右肩 (-X)：地铁车厢扶手弯杆（两端牢固接进肩甲，外扩微前倾让两枚地铁拉环在正面清晰可见）+ 两个垂吊拉环
    reg(add_cyl("ShR_Pivot", (-0.24, -0.03, 1.59), (-0.33, -0.03, 1.59), 0.058, 0.052, M['hull_dark'], col, seg=16), "Shoulder_R")
    reg(add_box("ShR_Fender", (-0.32, -0.03, 1.625), (0.12, 0.14, 0.055), M['hull'], col, rot=(0, math.radians(14), 0), bevel=0.006), "Shoulder_R")
    reg(add_box("ShR_YellowTrim", (-0.33, -0.03, 1.648), (0.10, 0.145, 0.016), M['yellow'], col, rot=(0, math.radians(14), 0), bevel=0.002), "Shoulder_R")
    reg(add_tube_path("ShR_GrabBar", [(-0.28, -0.02, 1.635), (-0.33, -0.05, 1.765), (-0.45, -0.07, 1.770), (-0.42, -0.06, 1.610)], 0.011, M['brass'], col, seg=10), "Shoulder_R")
    # 两个垂吊地铁拉环（吊点严格落在 ShR_GrabBar 顶杆上，正面与 3/4 视角均清晰剪影）
    for gi, (gx, gy) in enumerate(((-0.365, -0.056), (-0.435, -0.068))):
        reg(add_cyl(f"GrabStrap_Stem_{gi}", (gx, gy, 1.768), (gx, gy, 1.620), 0.006, 0.006, M['rubber'], col, seg=8), "GrabStrap_R")
        reg(add_torus(f"GrabStrap_Ring_{gi}", (gx, gy, 1.582), 0.034, 0.007, M['yellow'] if gi == 0 else M['brass'], col, rot=(math.radians(90), 0, math.radians(15 * (1 if gi == 0 else -25))), seg_maj=18, seg_min=8), "GrabStrap_R")

    # ---------- F. 双臂与双手（油压管 + 风琴褶前臂 + 三指机械手 + 左手引路灯 + 右手腕罗盘） ----------
    # 左臂 (+X)
    ua_l0, ua_l1 = Vector(BONES_SPEC["UpperArm_L"][0]), Vector(BONES_SPEC["UpperArm_L"][1])
    fa_l0, fa_l1 = Vector(BONES_SPEC["Forearm_L"][0]),  Vector(BONES_SPEC["Forearm_L"][1])
    hl_l0, hl_l1 = Vector(BONES_SPEC["Hand_L"][0]),     Vector(BONES_SPEC["Hand_L"][1])
    reg(add_sphere("ArmL_ShoulderBall", ua_l0, 0.052, M['brass'], col), "UpperArm_L")
    reg(add_cyl("ArmL_UpperPipe", ua_l0, ua_l1, 0.036, 0.028, M['hull'], col, seg=14), "UpperArm_L")
    reg(add_cyl("ArmL_UpperRod", ua_l0 + Vector((0.028, 0.015, -0.03)), ua_l1 + Vector((0.020, 0.015, 0.03)), 0.011, 0.011, M['brass'], col, seg=10), "UpperArm_L")
    reg(add_sphere("ArmL_Elbow", fa_l0, 0.042, M['hull_dark'], col), "Forearm_L")
    reg(add_cyl("ArmL_ForearmBellows", fa_l0, fa_l1, 0.034, 0.026, M['rubber'], col, seg=14), "Forearm_L")
    # 前臂 4 道黄/铜风琴褶环
    for k in range(4):
        p = fa_l0.lerp(fa_l1, (k + 0.5) / 4.0)
        reg(add_sphere(f"ArmL_Cuff_{k}", p, 0.036 - k * 0.002, M['yellow'] if k == 1 else M['hull_light'], col, scale=(1, 1, 0.45)), "Forearm_L")
    # 左手掌 + 三指抓握提灯
    reg(add_box("HandL_Palm", hl_l0.lerp(hl_l1, 0.45), (0.052, 0.075, 0.036), M['hull_light'], col, rot=(math.radians(22), 0, 0), bevel=0.004), "Hand_L")
    for fi, fx in enumerate((-0.018, 0.0, 0.018)):
        reg(add_tube_path(f"HandL_Finger_{fi}", [(0.42 + fx, -0.23, 1.03), (0.42 + fx, -0.275, 1.015), (0.42 + fx, -0.270, 0.985)], 0.007, M['brass'], col, seg=8), "Hand_L")

    # 左手垂挂的「冷青信号引路灯」（挂 Lantern_L 骨骼，像真提灯一样自然摇摆！）
    lan_top = Vector((0.42, -0.272, 0.99))
    lan_mid = Vector((0.42, -0.272, 0.80))
    reg(add_tube_path("Lantern_Handle", [(0.42, -0.235, 1.005), (0.42, -0.272, 1.025), (0.42, -0.305, 1.005), (0.42, -0.272, 0.965)], 0.007, M['brass'], col, seg=8), "Lantern_L")
    reg(add_cyl("Lantern_CapTop", lan_top + Vector((0, 0, -0.025)), lan_top + Vector((0, 0, -0.075)), 0.028, 0.068, M['hull_dark'], col, seg=16), "Lantern_L")
    reg(add_cyl("Lantern_GlassCore", lan_mid + Vector((0, 0, 0.09)), lan_mid + Vector((0, 0, -0.085)), 0.052, 0.048, M['glow_cyan'], col, seg=18), "Lantern_L")
    # 提灯 4 根黄铜护笼立柱 + 上下环
    for k in range(4):
        a = math.radians(45 + k * 90)
        ox, oy = math.cos(a) * 0.060, math.sin(a) * 0.060
        reg(add_cyl(f"Lantern_CageBar_{k}", lan_mid + Vector((ox, oy, 0.095)), lan_mid + Vector((ox, oy, -0.090)), 0.005, 0.005, M['brass'], col, seg=8), "Lantern_L")
    reg(add_torus("Lantern_MidRing", lan_mid, 0.062, 0.006, M['brass'], col, seg_maj=20, seg_min=8), "Lantern_L")
    reg(add_cyl("Lantern_Base", lan_mid + Vector((0, 0, -0.085)), lan_mid + Vector((0, 0, -0.13)), 0.064, 0.044, M['hull'], col, seg=16), "Lantern_L")
    reg(add_sphere("Lantern_Finial", lan_mid + Vector((0, 0, -0.135)), 0.016, M['brass'], col), "Lantern_L")

    # 右臂 (-X)：手势对话臂 + 腕部发光指引表盘 + 细长三指机械手
    ua_r0, ua_r1 = Vector(BONES_SPEC["UpperArm_R"][0]), Vector(BONES_SPEC["UpperArm_R"][1])
    fa_r0, fa_r1 = Vector(BONES_SPEC["Forearm_R"][0]),  Vector(BONES_SPEC["Forearm_R"][1])
    hl_r0, hl_r1 = Vector(BONES_SPEC["Hand_R"][0]),     Vector(BONES_SPEC["Hand_R"][1])
    reg(add_sphere("ArmR_ShoulderBall", ua_r0, 0.052, M['brass'], col), "UpperArm_R")
    reg(add_cyl("ArmR_UpperPipe", ua_r0, ua_r1, 0.036, 0.028, M['hull'], col, seg=14), "UpperArm_R")
    reg(add_cyl("ArmR_UpperRod", ua_r0 + Vector((-0.028, 0.015, -0.03)), ua_r1 + Vector((-0.020, 0.015, 0.03)), 0.011, 0.011, M['brass'], col, seg=10), "UpperArm_R")
    reg(add_sphere("ArmR_Elbow", fa_r0, 0.042, M['hull_dark'], col), "Forearm_R")
    reg(add_cyl("ArmR_ForearmBellows", fa_r0, fa_r1, 0.034, 0.026, M['rubber'], col, seg=14), "Forearm_R")
    for k in range(4):
        p = fa_r0.lerp(fa_r1, (k + 0.5) / 4.0)
        reg(add_sphere(f"ArmR_Cuff_{k}", p, 0.036 - k * 0.002, M['yellow'] if k == 1 else M['hull_light'], col, scale=(1, 1, 0.45)), "Forearm_R")
    # 右腕发光指路表盘
    wrist_p = fa_r1.lerp(hl_r0, 0.5)
    reg(add_cyl("WristDial_Case", wrist_p + Vector((0, 0, 0.01)), wrist_p + Vector((0, 0, 0.035)), 0.035, 0.032, M['brass'], col, seg=16), "Forearm_R")
    reg(add_cyl("WristDial_Face", wrist_p + Vector((0, 0, 0.032)), wrist_p + Vector((0, 0, 0.040)), 0.025, 0.025, M['glow_amber'], col, seg=16), "Forearm_R")
    # 右手掌 + 张开的三根细长机械指引手指
    reg(add_box("HandR_Palm", hl_r0.lerp(hl_r1, 0.4), (0.055, 0.082, 0.028), M['hull_light'], col, rot=(math.radians(12), math.radians(-18), math.radians(35)), bevel=0.004), "Hand_R")
    for fi, (dx, dy, dz) in enumerate(((-0.02, 0.0, 0.01), (0.0, 0.01, 0.0), (0.02, 0.0, -0.01))):
        p0 = hl_r1 + Vector((dx, dy - 0.02, dz))
        p1 = p0 + Vector((0.03 + dx * 0.5, -0.055, 0.015 + dz))
        p2 = p1 + Vector((0.025, -0.042, 0.005))
        reg(add_tube_path(f"HandR_Finger_{fi}", [p0, p1, p2], 0.0065, M['brass'], col, seg=8), "Hand_R")

    # ---------- G. 双腿与车钩双足（油压避震大腿 + 车头护胫 + 铁轨车钩脚） ----------
    for side, s in (("L", 1), ("R", -1)):
        th0, th1 = Vector(BONES_SPEC[f"Thigh_{side}"][0]), Vector(BONES_SPEC[f"Thigh_{side}"][1])
        sh0, sh1 = Vector(BONES_SPEC[f"Shin_{side}"][0]),  Vector(BONES_SPEC[f"Shin_{side}"][1])
        ft0, ft1 = Vector(BONES_SPEC[f"Foot_{side}"][0]),  Vector(BONES_SPEC[f"Foot_{side}"][1])

        # 大腿：髋球关节 + 主柱 + 两侧避震液压杆
        reg(add_sphere(f"HipBall_{side}", th0, 0.052, M['brass'], col), f"Thigh_{side}")
        reg(add_cyl(f"ThighMain_{side}", th0, th1, 0.044, 0.034, M['hull_dark'], col, seg=14), f"Thigh_{side}")
        reg.add if False else None
        reg(add_cyl(f"ThighPistonA_{side}", th0 + Vector((0.035, -0.02, -0.04)), th1 + Vector((0.025, -0.02, 0.04)), 0.013, 0.013, M['hull_light'], col, seg=10), f"Thigh_{side}")
        reg.add if False else None
        reg.add_cyl if False else None
        reg(add_cyl(f"ThighPistonB_{side}", th0 + Vector((-0.035, 0.02, -0.04)), th1 + Vector((-0.025, 0.02, 0.04)), 0.011, 0.011, M['glow_win'], col, seg=10), f"Thigh_{side}")
        reg(add_box(f"ThighGuard_{side}", (th0 + th1) * 0.5 + Vector((s * 0.02, -0.032, 0.0)), (0.075, 0.045, 0.28), M['hull'], col, bevel=0.006, taper_top=1.12), f"Thigh_{side}")

        # 膝关节 + 护胫（迷你地铁车头锥形护胫 + 黄色警示环 + 正面青色示廓条）
        reg(add_cyl(f"KneeJoint_{side}", sh0 + Vector((-0.045, 0, 0)), sh0 + Vector((0.045, 0, 0)), 0.040, 0.040, M['brass'], col, seg=14), f"Shin_{side}")
        reg(add_box(f"ShinFairing_{side}", (sh0 + sh1) * 0.5 + Vector((0.0, -0.015, 0.0)), (0.095, 0.105, 0.37), M['hull'], col, bevel=0.010, taper_top=1.18), f"Shin_{side}")
        reg(add_box(f"ShinYellowBand_{side}", sh0.lerp(sh1, 0.72) + Vector((0.0, -0.018, 0.0)), (0.092, 0.102, 0.032), M['yellow'], col, bevel=0.002), f"Shin_{side}")
        reg(add_box(f"ShinGlowStrip_{side}", (sh0 + sh1) * 0.5 + Vector((0.0, -0.070, 0.02)), (0.022, 0.010, 0.16), M['glow_cyan'] if s > 0 else M['glow_amber'], col, bevel=0.001), f"Shin_{side}")

        # 脚踝关节 + 铁轨车钩分趾双足（底面严丝合缝贴合 Z=0.00！）
        reg(add_cyl(f"AnkleJoint_{side}", ft0 + Vector((-0.042, 0, 0)), ft0 + Vector((0.042, 0, 0)), 0.034, 0.034, M['brass'], col, seg=14), f"Foot_{side}")
        fx, fy = ft0.x, ft0.y
        # 脚跟主块
        reg(add_box(f"FootHeel_{side}", (fx, fy + 0.025, 0.045), (0.125, 0.11, 0.090), M['hull_dark'], col, bevel=0.005), f"Foot_{side}")
        # 前双趾（列车排障器双瓣，稳稳踩在 Z=0）
        for ti, tx in enumerate((-0.042, 0.042)):
            yaw = math.radians(-8 * s)
            reg(add_box(f"FootToe_{side}_{ti}", (fx + tx, fy - 0.085, 0.036), (0.056, 0.145, 0.072), M['hull'], col, rot=(0, 0, yaw), bevel=0.005, taper_front=0.72), f"Foot_{side}")
            reg(add_box(f"FootToeStripe_{side}_{ti}", (fx + tx, fy - 0.125, 0.055), (0.050, 0.048, 0.016), M['yellow'], col, rot=(0, 0, yaw), bevel=0.002), f"Foot_{side}")
        # 脚背中心青色耦合螺栓灯
        reg(add_cyl(f"FootBolt_{side}", (fx, fy - 0.045, 0.078), (fx, fy - 0.045, 0.098), 0.020, 0.016, M['brass'], col, seg=12), f"Foot_{side}")
        reg(add_sphere(f"FootBoltGlow_{side}", (fx, fy - 0.045, 0.098), 0.010, M['glow_cyan'], col), f"Foot_{side}")

    return parts


# =====================================================================
# 6. 构建骨架并按骨骼刚性绑定全部零件（零金属撕裂、导出 Unity 零变形）
# =====================================================================
def build_armature_and_bind(parts, col):
    arm_data = bpy.data.armatures.new("MetroGuide_Rig")
    arm_data.display_type = 'STICK'
    arm_obj = bpy.data.objects.new("MetroGuide_Rig", arm_data)
    col.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')

    eb_map = {}
    for name, (head, tail, parent) in BONES_SPEC.items():
        eb = arm_data.edit_bones.new(name)
        eb.head = Vector(head)
        eb.tail = Vector(tail)
        if parent:
            eb.parent = eb_map[parent]
        eb_map[name] = eb

    bpy.ops.object.mode_set(mode='OBJECT')

    # 刚性绑定：每个零件 100% 权重绑到对应骨骼（比 parent_type='BONE' 导出 FBX/GLB 到 Unity 更稳！）
    for obj, bone_name in parts:
        obj.parent = arm_obj
        vg = obj.vertex_groups.new(name=bone_name)
        all_verts = list(range(len(obj.data.vertices)))
        vg.add(all_verts, 1.0, 'REPLACE')
        mod = obj.modifiers.new(name="Armature", type='ARMATURE')
        mod.object = arm_obj

    return arm_obj


# =====================================================================
# 7. 制作三套自然不僵硬的循环动作：Idle / Talk / GuidePoint
# =====================================================================
def set_action_keys(arm_obj, action_name, keyframes_by_bone, frame_end):
    act = bpy.data.actions.new(name=action_name)
    if not arm_obj.animation_data:
        arm_obj.animation_data_create()
    arm_obj.animation_data.action = act

    # 重置所有骨骼旋转为 0
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)

    for bone_name, frames_dict in keyframes_by_bone.items():
        pb = arm_obj.pose.bones.get(bone_name)
        if not pb:
            continue
        pb.rotation_mode = 'XYZ'
        for frame, vals in sorted(frames_dict.items()):
            if 'rot' in vals:
                pb.rotation_euler = Euler(tuple(math.radians(a) for a in vals['rot']), 'XYZ')
                pb.keyframe_insert(data_path='rotation_euler', frame=frame)
            if 'loc' in vals:
                pb.location = Vector(vals['loc'])
                pb.keyframe_insert(data_path='location', frame=frame)

    # Blender 5.x 兼容：如存在 action slots，确保动作范围正确并推入 NLA 轨道便于切换预览
    try:
        if hasattr(act, "slots") and len(act.slots) > 0 and arm_obj.animation_data.action_slot is None:
            arm_obj.animation_data.action_slot = act.slots[0]
    except Exception:
        pass
    return act


def build_animations(arm_obj):
    # 1) Idle（1..120 帧，30fps，4 秒无缝循环：极简呼吸、轻缓巡视微点头、提灯与拉环钟摆轻晃，双臂稳住不乱动）
    idle_keys = {
        "Pelvis": {
            1:   {'loc': (0, 0, 0),       'rot': (0, 0, 0)},
            31:  {'loc': (0, 0, 0.010),   'rot': (0.6, 0, 1.0)},
            61:  {'loc': (0, 0, -0.005),  'rot': (-0.4, 0, 0)},
            91:  {'loc': (0, 0, 0.010),   'rot': (0.6, 0, -1.0)},
            120: {'loc': (0, 0, 0),       'rot': (0, 0, 0)},
        },
        "Chest": {
            1:   {'rot': (0, 0, 0)},
            31:  {'rot': (-1.5, 0, 1.5)},
            61:  {'rot': (1.0, 0, 0)},
            91:  {'rot': (-1.5, 0, -1.5)},
            120: {'rot': (0, 0, 0)},
        },
        "Head": {
            1:   {'rot': (0, 0, 0)},
            30:  {'rot': (-3.0, 4.5, 4.0)},     # 轻微偏头巡视
            60:  {'rot': (4.0, 1.5, -2.0)},     # 轻轻点一下头
            90:  {'rot': (-2.0, -4.0, -3.5)},
            120: {'rot': (0, 0, 0)},
        },
        "ClockMinuteHand": {
            1: {'rot': (0, 0, 0)}, 56: {'rot': (0, 0, 0)},
            58: {'rot': (0, 5.0, 0)}, 60: {'rot': (0, 0, 0)},
            115: {'rot': (0, 0, 0)}, 117: {'rot': (0, -5.0, 0)}, 120: {'rot': (0, 0, 0)},
        },
        "Antenna": {
            1: {'rot': (0, 0, 0)}, 30: {'rot': (3.5, 2.0, 0)}, 60: {'rot': (-3.0, -1.5, 0)}, 90: {'rot': (3.0, -2.0, 0)}, 120: {'rot': (0, 0, 0)},
        },
        "Lantern_L": {
            1: {'rot': (0, 2.5, 0)}, 20: {'rot': (0, -4.5, 0)}, 45: {'rot': (0, 5.5, 0)}, 75: {'rot': (0, -4.5, 0)}, 100: {'rot': (0, 4.0, 0)}, 120: {'rot': (0, 2.5, 0)},
        },
        "GrabStrap_R": {
            1: {'rot': (0, 2.0, 0)}, 24: {'rot': (0, -4.5, 0)}, 52: {'rot': (0, 4.0, 0)}, 86: {'rot': (0, -3.5, 0)}, 120: {'rot': (0, 2.0, 0)},
        },
    }
    act_idle = set_action_keys(arm_obj, "Idle", idle_keys, 120)

    # 2) Talk（1..90 帧，30fps，3 秒无缝循环：简简单单的温和点头 + 微歪头 + 下颌 PA 广播微动 + 站钟分针轻跳；双臂保持自然垂放不动）
    talk_keys = {
        "Pelvis": {
            1:  {'loc': (0, 0, 0),      'rot': (0, 0, 0)},
            25: {'loc': (0, 0, 0.010),  'rot': (-0.8, 0, 1.0)},
            50: {'loc': (0, 0, -0.004), 'rot': (0.6, 0, -0.6)},
            72: {'loc': (0, 0, 0.008),  'rot': (-0.6, 0, -1.0)},
            90: {'loc': (0, 0, 0),      'rot': (0, 0, 0)},
        },
        "Spine": {
            1:  {'rot': (0, 0, 0)},
            24: {'rot': (-2.0, 0, 1.5)},
            50: {'rot': (1.0, 0, -1.0)},
            72: {'rot': (-1.8, 0, -1.5)},
            90: {'rot': (0, 0, 0)},
        },
        "Head": {
            1:  {'rot': (0, 0, 0)},
            12: {'rot': (-8.0, 3.0, 2.0)},     # 温和点头 1 下
            22: {'rot': (2.5, 1.5, 0.0)},
            34: {'rot': (-9.0, -3.5, -2.5)},   # 温和点头 2 下（略歪头显生动）
            45: {'rot': (2.5, -1.5, 0.0)},
            58: {'rot': (-6.5, 4.0, 3.0)},     # 倾听/回应点头 3 下
            72: {'rot': (3.0, -2.0, -2.0)},
            90: {'rot': (0, 0, 0)},
        },
        "ClockMinuteHand": {
            1: {'rot': (0, 0, 0)}, 14: {'rot': (0, 8.0, 0)}, 24: {'rot': (0, -4.0, 0)},
            38: {'rot': (0, 10.0, 0)}, 52: {'rot': (0, -6.0, 0)}, 68: {'rot': (0, 7.0, 0)},
            90: {'rot': (0, 0, 0)},
        },
        "JawSpeaker": {
            1: {'rot': (0, 0, 0)}, 8: {'rot': (7.5, 0, 0)}, 16: {'rot': (1.5, 0, 0)},
            24: {'rot': (8.5, 0, 0)}, 32: {'rot': (1.5, 0, 0)}, 42: {'rot': (7.0, 0, 0)},
            52: {'rot': (1.5, 0, 0)}, 62: {'rot': (8.0, 0, 0)}, 74: {'rot': (1.5, 0, 0)},
            90: {'rot': (0, 0, 0)},
        },
        "Antenna": {
            1: {'rot': (0, 0, 0)}, 15: {'rot': (5.0, 2.0, 0)}, 35: {'rot': (-4.0, -2.0, 0)},
            60: {'rot': (5.0, 2.0, 0)}, 75: {'rot': (-3.5, -1.5, 0)}, 90: {'rot': (0, 0, 0)},
        },
        "Lantern_L": {
            1: {'rot': (0, 2.0, 0)}, 18: {'rot': (0, -5.0, 0)}, 42: {'rot': (0, 5.5, 0)},
            66: {'rot': (0, -4.5, 0)}, 90: {'rot': (0, 2.0, 0)},
        },
        "GrabStrap_R": {
            1: {'rot': (0, 0, 0)}, 20: {'rot': (0, -5.5, 0)}, 46: {'rot': (0, 5.5, 0)}, 70: {'rot': (0, -4.5, 0)}, 90: {'rot': (0, 0, 0)},
        },
    }
    act_talk = set_action_keys(arm_obj, "Talk", talk_keys, 90)

    # 全部推入 NLA 轨道并默认激活 Idle 供 Blender 视口直接播放预览
    ad = arm_obj.animation_data
    for act in (act_talk, act_idle):
        track = ad.nla_tracks.new()
        track.name = act.name
        strip = track.strips.new(act.name, 1, act)
        strip.action_frame_start = 1
        strip.action_frame_end = int(act.frame_range[1])
        track.mute = (act.name != "Idle")
    ad.action = act_idle
    return act_idle, act_talk


# =====================================================================
# 8. 暗色工业布光 + 多视角预览渲染（4 视图拼接 + 头部特写 + 地铁暗光对话态）
# =====================================================================
def setup_render_and_lights():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x = 960
    sc.render.resolution_y = 960
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.view_settings.view_transform = 'AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'

    # 暗青黑工业背景（贴合 Metro.unity 站厅氛围）
    world = bpy.data.worlds.get("MetroGuideWorld") or bpy.data.worlds.new("MetroGuideWorld")
    sc.world = world
    world.use_nodes = True
    nt = world.node_tree
    bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
    bg.inputs['Color'].default_value = (0.018, 0.028, 0.036, 1.0)
    bg.inputs['Strength'].default_value = 0.85

    # 地面暗色参考圆台（不挡模型，仅接阴影显站位）
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=1.05, depth=0.04, location=(0, 0, -0.02))
    floor = bpy.context.active_object
    floor.name = "Preview_Pedestal"
    floor.data.materials.append(make_pbr_mat("M_Pedestal", "#121820", metallic=0.2, rough=0.72))

    # 三点工业布光：冷青主光 + 暖琥珀轮廓背光 + 柔补光
    lights = [
        ("Key_Cyan",    'AREA', (-2.2, -2.6, 2.8), (math.radians(58), 0, math.radians(-38)), 180.0, (0.80, 0.96, 1.0), 1.8),
        ("Rim_Amber",   'AREA', (2.1, 2.2, 2.5),   (math.radians(62), 0, math.radians(138)), 220.0, (1.0, 0.72, 0.35), 1.5),
        ("Fill_Front",  'AREA', (1.8, -2.5, 1.5),  (math.radians(78), 0, math.radians(36)),  75.0,  (0.75, 0.88, 0.98), 2.0),
        ("Top_Rail",    'SPOT', (0.0, -0.4, 3.8),  (math.radians(10), 0, 0),                  160.0, (0.85, 0.95, 1.0), 0.9),
    ]
    for name, ltype, loc, rot, energy, color, size in lights:
        ld = bpy.data.lights.new(name, type=ltype)
        ld.energy = energy
        ld.color = color
        if ltype == 'AREA':
            ld.size = size
        elif ltype == 'SPOT':
            ld.spot_size = math.radians(55)
            ld.spot_blend = 0.5
        lo = bpy.data.objects.new(name, ld)
        bpy.context.scene.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = Euler(rot, 'XYZ')

    cam_d = bpy.data.cameras.new("Preview_Cam")
    cam_d.lens = 50.0
    cam_o = bpy.data.objects.new("Preview_Cam", cam_d)
    bpy.context.scene.collection.objects.link(cam_o)
    sc.camera = cam_o
    return cam_o


def aim_camera(cam_o, pos, target, lens=50.0):
    cam_o.location = Vector(pos)
    direction = Vector(target) - Vector(pos)
    cam_o.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    cam_o.data.lens = lens


def render_previews(cam_o, arm_obj):
    sc = bpy.context.scene
    ad = arm_obj.animation_data

    def activate_action(name, frame):
        for tr in ad.nla_tracks:
            tr.mute = (tr.name != name)
        act = bpy.data.actions.get(name)
        if act:
            ad.action = act
            try:
                if hasattr(act, "slots") and len(act.slots) > 0:
                    ad.action_slot = act.slots[0]
            except Exception:
                pass
        sc.frame_set(frame)
        bpy.context.view_layer.update()

    # 1) Idle 第 1 帧：四向视角（正 / 3/4 / 侧 / 背）
    activate_action("Idle", 1)
    views = [
        ("front", (0.0, -3.55, 1.22),  (0.0, 0.0, 1.15), 48.0),
        ("hero34",(2.25, -2.75, 1.35), (0.0, 0.0, 1.14), 48.0),
        ("side",  (3.55, 0.0, 1.18),   (0.0, 0.0, 1.15), 48.0),
        ("back",  (0.0, 3.55, 1.25),   (0.0, 0.0, 1.15), 48.0),
    ]
    tmp_paths = []
    for tag, pos, tgt, lens in views:
        aim_camera(cam_o, pos, tgt, lens)
        p = os.path.join(PREVIEW_DIR, f"metro_guide_{tag}.png")
        sc.render.filepath = p
        bpy.ops.render.render(write_still=True)
        tmp_paths.append(p)

    # 2) 头部与胸口特写（Talk 第 34 帧：温和点头 + 下颌广播微张瞬间）
    activate_action("Talk", 34)
    aim_camera(cam_o, (0.55, -1.28, 1.88), (0.0, -0.10, 1.82), 55.0)
    p_close = os.path.join(PREVIEW_DIR, "metro_guide_closeup_talk.png")
    sc.render.filepath = p_close
    bpy.ops.render.render(write_still=True)

    # 3) 暗光地铁站对话全身态（Talk 第 12 帧：双臂稳稳垂放、仅温和点头）
    activate_action("Talk", 12)
    key_l = bpy.data.objects.get("Key_Cyan")
    fill_l = bpy.data.objects.get("Fill_Front")
    old_key_e = key_l.data.energy if key_l else 180.0
    old_fill_e = fill_l.data.energy if fill_l else 75.0
    if key_l: key_l.data.energy = 85.0
    if fill_l: fill_l.data.energy = 30.0
    aim_camera(cam_o, (-1.85, -2.55, 1.32), (0.0, -0.05, 1.22), 48.0)
    p_mood = os.path.join(PREVIEW_DIR, "metro_guide_talk_mood.png")
    sc.render.filepath = p_mood
    bpy.ops.render.render(write_still=True)
    if key_l: key_l.data.energy = old_key_e
    if fill_l: fill_l.data.energy = old_fill_e

    # 4) 拼一张 2x2 四视图总览方便一眼审查（front / hero34 / side / back）
    sheet_path = os.path.join(PREVIEW_DIR, "metro_guide_sheet_4view.png")
    try:
        imgs = [bpy.data.images.load(p, check_existing=False) for p in tmp_paths]
        w, h = imgs[0].size[0], imgs[0].size[1]
        sw, sh = w * 2, h * 2
        import numpy as np
        arrs = [np.array(im.pixels[:], dtype=np.float32).reshape((h, w, 4)) for im in imgs]
        # 注：Blender 图像原点在左下角：row 0=底，row h-1=顶
        top_row = np.concatenate([arrs[0], arrs[1]], axis=1)    # 左上=front, 右上=hero34
        bot_row = np.concatenate([arrs[2], arrs[3]], axis=1)    # 左下=side,  右下=back
        full = np.concatenate([bot_row, top_row], axis=0)
        sheet = bpy.data.images.new("MetroGuide_Sheet4", width=sw, height=sh, alpha=True)
        sheet.pixels[:] = full.ravel().tolist()
        sheet.filepath_raw = sheet_path
        sheet.file_format = 'PNG'
        sheet.save()
        for im in imgs:
            bpy.data.images.remove(im)
        bpy.data.images.remove(sheet)
    except Exception as e:
        print("SHEET_WARN:", e)

    # 切回默认 Idle 第 15 帧（自然微动姿态留在视口给用户实时看）
    activate_action("Idle", 15)
    aim_camera(cam_o, (2.25, -2.75, 1.35), (0.0, 0.0, 1.14), 48.0)
    return tmp_paths + [p_close, p_mood, sheet_path]


def main():
    reset_scene()
    sc = bpy.context.scene
    sc.render.fps = 30
    col = bpy.data.collections.new("MetroGuide")
    sc.collection.children.link(col)

    M = build_materials()
    parts = build_parts(M, col)
    arm_obj = build_armature_and_bind(parts, col)
    build_animations(arm_obj)
    cam_o = setup_render_and_lights()

    # 保存主 .blend 工程
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    paths = render_previews(cam_o, arm_obj)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("METRO_GUIDE_DONE:", BLEND_PATH, "parts=", len(parts), "renders=", len(paths))


if __name__ == "__main__":
    main()
