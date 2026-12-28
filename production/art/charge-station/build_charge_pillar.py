# -*- coding: utf-8 -*-
"""
build_charge_pillar.py —— 《门阈行动》实验室营地充电桩（v12「充能终端 CHG-07」）
风格锚：绝区零街头复古潮流 × 终末地冷峻工业终端

复现内容：
  * 米白哑光块体外壳 + 炭黑分段 + 酸性黄功能色 + 柠檬绿自发光 + 热橙跳色
  * 黄黑斜向警示条带（底座 / 机头正面）、黄黑棋盘格贴纸
  * CRT 风格 4/5 格电量屏（屏在上、感应臂在下，已按创意总监要求对调）
  * 关节感应臂：肩座 -> 臂段 -> 腕关节 -> 上仰 14° 的对接感应头
      感应头正面内嵌 3 条柠檬绿信号条 + 热橙状态灯，上方 3 道柠檬绿脉冲弧
      能量流短槽把「感应头 -> 电量屏」的因果画在机身上
  * 右侧调频旋钮、左侧酸性黄警示铭牌、顶部警示灯塔 + 天线

用法（在任意 Blender 中，GUI 或无头均可）：
    python build_charge_pillar.py
产物：
    production/art/charge-station/charge_pillar.blend
    Assets/Art/Props/LabCustom/charge_pillar.glb

坐标约定：模型在 Blender 世界里为 (x 右, y 后, z 上)；脚本内按设计坐标
(x 右, y 上, z 前) 建模，最后统一乘 X 轴 90° 旋转矩阵换算；原点在地面中心，
正面 = 设计 +Z（即 Blender +X 方向）。
"""

import bpy
import bmesh
import math
from mathutils import Vector, Matrix, Euler

# ---------------------------------------------------------------- 路径
PROJECT = r"C:\Users\xiaoming\Downloads\FYP"
BLEND_PATH = PROJECT + r"\production\art\charge-station\charge_pillar.blend"
GLB_PATH = PROJECT + r"\Assets\Art\Props\LabCustom\charge_pillar.glb"

# 设计坐标 -> Blender 坐标
R = Matrix.Rotation(math.pi / 2.0, 4, "X")


# ---------------------------------------------------------------- 工具
def inp(node, *names):
    for n in names:
        if n in node.inputs:
            return node.inputs[n]
    return None


def setmat(name, col, rough, metal, emit=None, estr=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    inp(b, "Base Color").default_value = (*col, 1.0)
    inp(b, "Roughness").default_value = rough
    inp(b, "Metallic").default_value = metal
    e = inp(b, "Emission Color", "Emission")
    if e is not None:
        e.default_value = (*(emit or (0, 0, 0)), 1.0)
    inp(b, "Emission Strength").default_value = estr
    m.diffuse_color = (*col, 1.0)
    m.roughness = rough
    m.metallic = metal
    return m


# ---------------------------------------------------------------- 占位材质（终稿按此出 PBR）
CREAM = setmat("WB_Cream", (0.86, 0.845, 0.79), 0.48, 0.00)      # 米白哑光复合材料
CHAR = setmat("WB_Charcoal", (0.045, 0.052, 0.062), 0.42, 0.30)  # 炭黑金属
STEEL = setmat("WB_Steel", (0.44, 0.50, 0.55), 0.28, 0.88)      # 冷钢金属
GLASS = setmat("WB_DarkGlass", (0.010, 0.016, 0.024), 0.14, 0.20)  # 黑玻璃
ACID = setmat("WB_Acid", (0.80, 0.90, 0.20), 0.42, 0.05)        # 酸性黄绿
HAZ = setmat("WB_Hazard", (0.98, 0.66, 0.10), 0.44, 0.05)        # 警示黄
LIME = setmat("WB_Lime", (0.62, 0.98, 0.22), 0.30, 0.00, emit=(0.58, 1.00, 0.20), estr=3.2)  # 柠檬绿自发光
ORANGE = setmat("WB_Orange", (0.98, 0.34, 0.06), 0.40, 0.05)     # 热橙跳色


BUILT = []


def make_obj(name, bm, mat, smooth=False, flat_normals=False):
    if flat_normals:
        bm.normal_update()
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.transform(R)
    me.update()
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    COL.objects.link(ob)
    me.materials.append(mat)
    BUILT.append(ob)
    return ob


def box(name, mat, c, s, bevel=0.0, seg=1, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(s), verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=seg,
                        profile=0.5, affect="EDGES", clamp_overlap=True)
    M4 = Matrix.Translation(Vector(c)) @ Euler(tuple(math.radians(a) for a in rot), "XYZ").to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=M4, verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    return make_obj(name, bm, mat)


def cyl(name, mat, c, r, h, axis="Y", seg=24):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                          radius1=r, radius2=r, depth=h)
    ax = Vector({"Y": (0, 1, 0), "X": (1, 0, 0), "Z": (0, 0, 1)}[axis]) if isinstance(axis, str) else Vector(axis).normalized()
    A = Vector((0, 0, 1)).rotation_difference(ax).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ A, verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    return make_obj(name, bm, mat, smooth=True)


def torus_arc(name, mat, c, axis, Rm, rm, major=22, minor=6, start_deg=0.0, sweep_deg=72.0):
    axis = Vector(axis).normalized()
    e1 = Vector((1, 0, 0)) if abs(axis.x) < 0.9 else Vector((0, 1, 0))
    e1 = (e1 - axis * e1.dot(axis)).normalized()
    e2 = axis.cross(e1).normalized()
    c = Vector(c)
    bm = bmesh.new()
    n = major + 1
    rings = []
    for i in range(n):
        th = math.radians(start_deg) + math.radians(sweep_deg) * i / major
        rdir = e1 * math.cos(th) + e2 * math.sin(th)
        rings.append([bm.verts.new(c + rdir * (Rm + rm * math.cos(2 * math.pi * j / minor))
                                   + axis * (rm * math.sin(2 * math.pi * j / minor))) for j in range(minor)])
    for i in range(major):
        A, B = rings[i], rings[i + 1]
        for j in range(minor):
            j2 = (j + 1) % minor
            bm.faces.new((A[j], B[j], B[j2], A[j2]))
    for ring, th in ((rings[0], math.radians(start_deg)), (rings[-1], math.radians(start_deg + sweep_deg))):
        cen = bm.verts.new(c + (e1 * math.cos(th) + e2 * math.sin(th)) * Rm)
        for j in range(minor):
            j2 = (j + 1) % minor
            bm.faces.new((ring[j], ring[j2], cen))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    return make_obj(name, bm, mat, smooth=True)


def clip_poly(poly, xmin, xmax, ymin, ymax):
    def cl(p, keep, inter):
        if not p:
            return []
        out = []
        for i in range(len(p)):
            A = p[i]
            B = p[(i + 1) % len(p)]
            ka = keep(A)
            kb = keep(B)
            if ka:
                out.append(A)
            if ka != kb:
                out.append(inter(A, B))
        return out
    ix = lambda lim: (lambda A, B: (lim, A[1] + (B[1] - A[1]) * (lim - A[0]) / (B[0] - A[0])))
    iy = lambda lim: (lambda A, B: (A[0] + (B[0] - A[0]) * (lim - A[1]) / (B[1] - A[1]), lim))
    p = cl(poly, lambda q: q[0] >= xmin, ix(xmin))
    p = cl(p, lambda q: q[0] <= xmax, ix(xmax))
    p = cl(p, lambda q: q[1] >= ymin, iy(ymin))
    p = cl(p, lambda q: q[1] <= ymax, iy(ymax))
    return p


def hazard_stripes(name, mat, xmin, xmax, ymin, ymax, z, pitch, width):
    cmin = ymin - xmax
    cmax = ymax - xmin
    X0 = ymin - cmax - 0.02
    X1 = ymax - cmin + 0.02
    bm = bmesh.new()
    c0 = cmin
    while c0 < cmax:
        c1 = c0 + width
        poly = [(X0, X0 + c0), (X1, X1 + c0), (X1, X1 + c1), (X0, X0 + c1)]
        cp = clip_poly(poly, xmin, xmax, ymin, ymax)
        if len(cp) >= 3:
            vs = [bm.verts.new(Vector((px, py, z))) for (px, py) in cp]
            try:
                bm.faces.new(vs)
            except ValueError:
                pass
        c0 += pitch
    return make_obj(name, bm, mat, flat_normals=True)


def checker_pair(prefix, matA, matB, x0, y0, cols, rows, s, z):
    for tag, mat, parity in (("Ink", matA, 0), ("Acid", matB, 1)):
        bm = bmesh.new()
        for r in range(rows):
            for c in range(cols):
                if (r + c) % 2 == parity:
                    xa = x0 + c * s
                    ya = y0 + r * s
                    vs = [bm.verts.new(Vector(p)) for p in
                          ((xa, ya, z), (xa + s, ya, z), (xa + s, ya + s, z), (xa, ya + s, z))]
                    bm.faces.new(vs)
        make_obj("%s_%s" % (prefix, tag), bm, mat, flat_normals=True)


# ---------------------------------------------------------------- 清场
COL = bpy.data.collections.get("ChargePillar_Draft")
if COL is None:
    COL = bpy.data.collections.new("ChargePillar_Draft")
    bpy.context.scene.collection.children.link(COL)

for ob in list(bpy.data.objects):
    if ob.name.startswith("CP_"):
        me = ob.data if ob.type == "MESH" else None
        bpy.data.objects.remove(ob, do_unlink=True)
        if me is not None and me.users == 0:
            bpy.data.meshes.remove(me)

# 清掉上一轮遗留的 CP_* 成品材质（否则重跑时 WB_* 改名会得到 CP_Charcoal.001）
for m in list(bpy.data.materials):
    if m.name.startswith("CP_") and m.users == 0:
        bpy.data.materials.remove(m)

# 删掉遗留的默认 Cube（不属于模型，避免与充电桩穿插）
for ob in list(bpy.data.objects):
    if ob.type == "MESH" and not ob.name.startswith("CP_"):
        bpy.data.objects.remove(ob, do_unlink=True)

# ================================================================ 1. 底座
box("CP_Base_Block", CHAR, (0, 0.095, 0), (0.56, 0.19, 0.46), bevel=0.035, seg=3)
box("CP_Base_Deck", CREAM, (0, 0.212, 0), (0.50, 0.050, 0.40), bevel=0.020, seg=2)
box("CP_Hazard_BasePlate", HAZ, (0, 0.100, 0.2335), (0.49, 0.086, 0.016), bevel=0.005, seg=2)
hazard_stripes("CP_Hazard_BaseStripes", CHAR, -0.240, 0.240, 0.059, 0.141, 0.2420, 0.086, 0.036)

# ================================================================ 2. 下筒
box("CP_Body_Lower", CREAM, (0, 0.545, 0), (0.40, 0.62, 0.315), bevel=0.045, seg=3)
checker_pair("CP_Checker", CHAR, ACID, -0.156, 0.500, 8, 2, 0.017, 0.1595)
box("CP_Body_Waist", CHAR, (0, 0.895, 0), (0.425, 0.105, 0.34), bevel=0.028, seg=3)
box("CP_Waist_Stripe", ACID, (0, 0.895, 0.1715), (0.33, 0.015, 0.006), bevel=0.003, seg=1)

# ================================================================ 3. 上筒
box("CP_Body_Upper", CREAM, (0, 1.245, 0), (0.40, 0.62, 0.315), bevel=0.045, seg=3)

# ================================================================ 4. CRT 电量屏（对调后居中 y=1.128）
box("CP_Screen_Bezel", CHAR, (0, 1.128, 0.170), (0.31, 0.215, 0.050), bevel=0.048, seg=3)
box("CP_Screen_Glass", GLASS, (0, 1.128, 0.192), (0.258, 0.162, 0.018), bevel=0.028, seg=3)
for i, bx in enumerate((-0.082, -0.041, 0.0, 0.041), 1):
    box("CP_Screen_Bar_%d" % i, LIME, (bx, 1.128, 0.2015), (0.026, 0.078, 0.006), bevel=0.007, seg=2)
box("CP_Screen_Bar_Empty", CHAR, (0.082, 1.128, 0.2005), (0.026, 0.078, 0.006), bevel=0.007, seg=2)
box("CP_Screen_Tag", ACID, (-0.126, 1.219, 0.1935), (0.036, 0.009, 0.008), bevel=0.003, seg=1)

# ================================================================ 5. 关节感应臂（对调后居中 y=1.415）
# 肩座：保留酸性黄圆角框 + 炭黑底板
box("CP_Dock_ShoulderFrame", ACID, (0, 1.415, 0.171), (0.252, 0.206, 0.036), bevel=0.036, seg=3)
box("CP_Dock_ShoulderPlate", CHAR, (0, 1.415, 0.185), (0.210, 0.166, 0.030), bevel=0.030, seg=3)
cyl("CP_Dock_Hub", CHAR, (0, 1.415, 0.197), 0.050, 0.112, axis="X", seg=24)
for sgn, tag in ((1, "R"), (-1, "L")):
    cyl("CP_Dock_HubCap_%s" % tag, ACID, (0.062 * sgn, 1.415, 0.197), 0.032, 0.016, axis="X", seg=18)

# 臂段 + 腕关节
box("CP_Dock_Arm", CHAR, (0, 1.441, 0.2675), (0.068, 0.170, 0.058), bevel=0.022, seg=3, rot=(69.7, 0, 0))
box("CP_Dock_ArmStripe", ACID, (0, 1.441, 0.2675), (0.010, 0.112, 0.062), bevel=0.004, seg=2, rot=(69.7, 0, 0))
cyl("CP_Dock_Wrist", CHAR, (0, 1.467, 0.338), 0.038, 0.128, axis="X", seg=22)
for sgn, tag in ((1, "R"), (-1, "L")):
    cyl("CP_Dock_WristCap_%s" % tag, ACID, (0.068 * sgn, 1.467, 0.338), 0.024, 0.014, axis="X", seg=16)

# 对接感应头：上仰 14°，正对机器人抬起的掌心
TILT = -14.0
TR = Euler((math.radians(TILT), 0, 0), "XYZ").to_matrix()
N = TR @ Vector((0, 0, 1.0))
O = Vector((0.0, 1.472, 0.386))
hp = lambda lx, ly, lz: O + TR @ Vector((lx, ly, lz))

box("CP_Dock_HeadHousing", CHAR, hp(0, 0, -0.012), (0.238, 0.198, 0.066), bevel=0.040, seg=3, rot=(TILT, 0, 0))
box("CP_Dock_HeadFrame", ACID, hp(0, 0, 0.014), (0.246, 0.204, 0.040), bevel=0.042, seg=3, rot=(TILT, 0, 0))
box("CP_Dock_HeadGlass", GLASS, hp(0, 0, 0.036), (0.192, 0.120, 0.026), bevel=0.026, seg=3, rot=(TILT, 0, 0))
for i, (ly, lw, lh, bev) in enumerate(((-0.028, 0.118, 0.018, 0.008),
                                       (0.002, 0.086, 0.015, 0.007),
                                       (0.029, 0.052, 0.013, 0.006)), 1):
    box("CP_Dock_SignalBar_%d" % i, LIME, hp(0, ly, 0.0525), (lw, lh, 0.006), bevel=bev, seg=2, rot=(TILT, 0, 0))
box("CP_Dock_StatusLED", ORANGE, hp(0.098, 0.088, 0.031), (0.016, 0.010, 0.008), bevel=0.003, seg=1, rot=(TILT, 0, 0))
# 感应头上方三道柠檬绿脉冲弧，向掌心方向扩散
for i, (dz, rad) in enumerate(((0.052, 0.095), (0.067, 0.118), (0.082, 0.140)), 1):
    torus_arc("CP_Dock_WaveArc_%d" % i, LIME, O + N * dz, N, rad, 0.0062, major=22, minor=6,
              start_deg=54.0, sweep_deg=72.0)

# ================================================================ 6. 能量流短槽（感应头 -> 电量屏）
box("CP_Flow_Channel", CHAR, (0, 1.274, 0.161), (0.036, 0.066, 0.014), bevel=0.006, seg=2)
for i, (yy, ww, hh, bev) in enumerate(((1.2920, 0.022, 0.0090, 0.0040),
                                       (1.2735, 0.015, 0.0085, 0.0038),
                                       (1.2560, 0.009, 0.0075, 0.0030)), 1):
    box("CP_Flow_Dash_%d" % i, LIME, (0, yy, 0.1675), (ww, hh, 0.005), bevel=bev, seg=1)

# ================================================================ 7. 侧面硬体
cyl("CP_Knob_Body", CHAR, (0.212, 1.128, 0.02), 0.062, 0.040, axis="X", seg=28)
cyl("CP_Knob_Cap", STEEL, (0.234, 1.128, 0.02), 0.044, 0.014, axis="X", seg=24)
box("CP_Knob_Pointer", ORANGE, (0.2415, 1.155, 0.02), (0.006, 0.030, 0.009), bevel=0.002, seg=1)
box("CP_Side_LabelPlate", ACID, (-0.2025, 1.360, -0.020), (0.010, 0.092, 0.112), bevel=0.004, seg=2)
box("CP_Side_LabelBar_1", CHAR, (-0.2082, 1.378, -0.020), (0.004, 0.014, 0.076), bevel=0.002, seg=1)
box("CP_Side_LabelBar_2", CHAR, (-0.2082, 1.345, -0.020), (0.004, 0.008, 0.056), bevel=0.002, seg=1)

# ================================================================ 8. 颈箍与机头
box("CP_Collar_Block", CHAR, (0, 1.600, 0), (0.435, 0.095, 0.35), bevel=0.030, seg=3)
box("CP_Collar_GlowSeam", LIME, (0, 1.600, 0), (0.444, 0.026, 0.359), bevel=0.012, seg=3)
box("CP_Head_Block", CREAM, (0, 1.795, 0), (0.38, 0.30, 0.29), bevel=0.042, seg=3)
box("CP_Head_HazardPlate", HAZ, (-0.015, 1.800, 0.146), (0.275, 0.072, 0.016), bevel=0.005, seg=2)
hazard_stripes("CP_Head_HazardStripes", CHAR, -0.1465, 0.1165, 1.769, 1.831, 0.1545, 0.075, 0.030)
box("CP_Head_Tag", ACID, (0.128, 1.880, 0.147), (0.090, 0.030, 0.008), bevel=0.004, seg=1)
box("CP_Head_LabelBar", CHAR, (-0.035, 1.728, 0.147), (0.185, 0.011, 0.005), bevel=0.002, seg=1)

# ================================================================ 9. 顶段 + 警示灯 + 天线
box("CP_Top_Plate", CHAR, (0, 1.958, 0), (0.415, 0.050, 0.320), bevel=0.022, seg=3)
box("CP_Beacon_Light", LIME, (0, 2.012, 0), (0.230, 0.058, 0.170), bevel=0.024, seg=3)
box("CP_Beacon_Cap", CHAR, (0, 2.066, 0), (0.270, 0.052, 0.210), bevel=0.024, seg=3)
box("CP_Beacon_Tag", ACID, (0, 2.066, 0.1075), (0.150, 0.011, 0.004), bevel=0.002, seg=1)
cyl("CP_Antenna_Base", CHAR, (0.135, 2.104, -0.060), 0.018, 0.030, axis="Y", seg=12)
cyl("CP_Antenna_Rod", CHAR, (0.135, 2.205, -0.060), 0.009, 0.205, axis="Y", seg=10)


# ---------------------------------------------------------------- 挂接根物体
def ellipsoid(name, mat, c, semi, seg=16, rings=10):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
    bmesh.ops.scale(bm, vec=Vector(semi), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    return make_obj(name, bm, mat, smooth=True)


ellipsoid("CP_Antenna_Tip", ORANGE, (0.135, 2.318, -0.060), (0.019, 0.019, 0.019), seg=14, rings=8)

root = bpy.data.objects.new("CP_ROOT_LabPillar_DRAFT", None)
COL.objects.link(root)
for ob in BUILT:
    ob.parent = root

# ---------------------------------------------------------------- 材质改名（成品命名）
MAT_NAME_MAP = {
    "WB_Cream": "CP_Cream",
    "WB_Charcoal": "CP_Charcoal",
    "WB_Steel": "CP_Steel",
    "WB_DarkGlass": "CP_DarkGlass",
    "WB_Acid": "CP_Acid",
    "WB_Hazard": "CP_Hazard",
    "WB_Lime": "CP_Lime",
    "WB_Orange": "CP_Orange",
}
used = set(m.name for o in COL.objects if o.type == "MESH" for m in o.data.materials)
for old, new in MAT_NAME_MAP.items():
    if old in used:
        bpy.data.materials[old].name = new

# ---------------------------------------------------------------- 保存 + 导出
allp = [o for o in COL.objects if o.type == "MESH"]
tris = sum(len(p.vertices) - 2 for o in allp for p in o.data.polygons)
print("BUILD OK: objects=%d tris=%d mats=%s" % (len(allp), tris, sorted(used)))

bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
print("BLEND SAVED: " + BLEND_PATH)

# 只导出充电桩本体：选中 ChargePillar_Draft 集合里的所有对象（含根空物体）
bpy.ops.object.select_all(action="DESELECT")
for ob in COL.objects:
    ob.select_set(True)
bpy.context.view_layer.objects.active = root

# Blender 4.x：glTF 导出算子在 export_scene 下；先确保扩展启用
try:
    bpy.ops.preferences.addon_enable(module="io_scene_gltf2")
except Exception:
    pass
bpy.ops.export_scene.gltf(
    filepath=GLB_PATH,
    export_format="GLB",
    use_selection=True,
    use_active_collection=False,
)
print("GLB EXPORTED: " + GLB_PATH)
