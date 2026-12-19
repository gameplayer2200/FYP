"""发条更夫「倒班钟」低模生成脚本（Blender 5.3，内置在运行中的 Blender 里 exec 执行）。
概念：工厂夜班巡检异常体——挂钟头、齿轮锅炉胸腔、背后的巨大上弦钥匙、钟针手臂、提灯爪、钟摆与细长机械腿。
坐标系：Z 向上，角色面向 -Y。
"""
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler

scene = bpy.context.scene
for o in list(scene.objects):
    if o.name in {"Cube", "Light", "Camera"}:
        try: o.hide_set(True)
        except Exception: pass
        o.hide_viewport = True
        o.hide_render = True

for cname in ("BaseTemp", "NightInspector", "ShiftWatchman"):
    c = bpy.data.collections.get(cname)
    if c:
        for o in list(c.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)

col = bpy.data.collections.new("ShiftWatchman")
scene.collection.children.link(col)
parts = []


def make_mat(name, color, rough=0.6, metal=0.0, emit=None, emit_strength=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emit is not None:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return m


M_BRASS = make_mat("Watch_Brass", (0.52, 0.34, 0.105), 0.34, 0.85)
M_BRASS_DARK = make_mat("Watch_BrassDark", (0.22, 0.145, 0.06), 0.48, 0.8)
M_IRON = make_mat("Watch_Iron", (0.048, 0.052, 0.058), 0.44, 0.72)
M_IRON2 = make_mat("Watch_IronWorn", (0.095, 0.10, 0.105), 0.55, 0.65)
M_STEEL = make_mat("Watch_Steel", (0.30, 0.32, 0.33), 0.30, 0.88)
M_IVORY = make_mat("Watch_DialIvory", (0.62, 0.57, 0.45), 0.52, 0.0, (0.85, 0.76, 0.55), 0.22)
M_INK = make_mat("Watch_DialInk", (0.018, 0.016, 0.014), 0.55, 0.1)
M_RUST = make_mat("Watch_Rust", (0.19, 0.075, 0.04), 0.9, 0.2)
M_LEATHER = make_mat("Watch_Leather", (0.085, 0.06, 0.04), 0.88, 0.0)
M_PAPER = make_mat("Watch_Paper", (0.58, 0.53, 0.42), 0.88, 0.0)
M_AMBER = make_mat("Watch_Amber", (1.0, 0.62, 0.22), 0.25, 0.0, (1.0, 0.55, 0.16), 8.0)
M_AMBER_SOFT = make_mat("Watch_AmberCore", (1.0, 0.55, 0.2), 0.3, 0.0, (1.0, 0.48, 0.12), 3.0)


def finish(bm, name, mat, smooth=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if smooth is not None:
        for f in bm.faces:
            f.smooth = smooth
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.name = name
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    obj.data.materials.append(mat)
    parts.append(obj)
    return obj


def make_loft(name, rings, mat, cap0=False, cap1=False, smooth_sides=True):
    bm = bmesh.new()
    vs = [[bm.verts.new(Vector(p)) for p in ring] for ring in rings]
    n = len(vs[0])
    for k in range(len(vs) - 1):
        a, b = vs[k], vs[k + 1]
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((a[i], a[j], b[j], b[i]))
            f.smooth = smooth_sides
    if cap0:
        bm.faces.new(list(reversed(vs[0])))
    if cap1:
        bm.faces.new(vs[-1])
    return finish(bm, name, mat)


def ellipse_ring(rx, ry, z, n=16, cx=0.0, cy=0.0, phase=0.0):
    return [(cx + rx * math.cos(phase + 2 * math.pi * i / n),
             cy + ry * math.sin(phase + 2 * math.pi * i / n), z) for i in range(n)]


def make_cyl(name, p0, p1, r0, r1, mat, seg=16, caps=True):
    p0 = Vector(p0); p1 = Vector(p1)
    axis = p1 - p0
    if axis.length < 1e-6:
        return None
    axis.normalize()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    rings = []
    for p, r in ((p0, r0), (p1, r1)):
        ring = [p + u * math.cos(2 * math.pi * i / seg) * r + v * math.sin(2 * math.pi * i / seg) * r
                for i in range(seg)]
        rings.append(ring)
    return make_loft(name, rings, mat, cap0=caps, cap1=caps, smooth_sides=True)


def make_sphere(name, center, radius, mat, scale=(1, 1, 1), u=16, v=10, rot=None):
    bm = bmesh.new()
    S = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
    R = Euler(rot, 'XYZ').to_matrix().to_4x4() if rot else Matrix.Identity(4)
    T = Matrix.Translation(Vector(center))
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=radius, matrix=T @ R @ S)
    return finish(bm, name, mat, smooth=True)


def make_torus(name, center, R, r, mat, axis=(0, 1, 0), seg=20, sides=8):
    c = Vector(center)
    axis = Vector(axis).normalized()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    bm = bmesh.new()
    rings = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        rad = u * math.cos(a) + v * math.sin(a)
        cc = c + rad * R
        ring = []
        for j in range(sides):
            b = 2 * math.pi * j / sides
            ring.append(bm.verts.new(cc + rad * math.cos(b) * r + axis * math.sin(b) * r))
        rings.append(ring)
    for i in range(seg):
        i2 = (i + 1) % seg
        for j in range(sides):
            j2 = (j + 1) % sides
            f = bm.faces.new((rings[i][j], rings[i2][j], rings[i2][j2], rings[i][j2]))
            f.smooth = True
    return finish(bm, name, mat)


def make_plate(name, pts2d, thickness, mat, center=(0, 0, 0), u_axis=(1, 0, 0), v_axis=(0, 0, 1),
               normal=(0, -1, 0), smooth=False):
    c = Vector(center)
    u = Vector(u_axis).normalized()
    v = Vector(v_axis).normalized()
    n = Vector(normal).normalized()
    h = thickness * 0.5
    bm = bmesh.new()
    front = [bm.verts.new(c + u * p[0] + v * p[1] + n * h) for p in pts2d]
    back = [bm.verts.new(c + u * p[0] + v * p[1] - n * h) for p in pts2d]
    f_front = bm.faces.new(front)
    f_back = bm.faces.new(list(reversed(back)))
    for i in range(len(pts2d)):
        j = (i + 1) % len(pts2d)
        bm.faces.new((front[i], front[j], back[j], back[i]))
    if len(pts2d) > 4:
        bmesh.ops.triangulate(bm, faces=[f_front, f_back])
    for f in bm.faces:
        f.smooth = smooth
    return finish(bm, name, mat)


def rot2(pts, theta):
    c, s = math.cos(theta), math.sin(theta)
    return [(u * c + v * s, -u * s + v * c) for (u, v) in pts]


def make_gear(name, center, normal, R, thickness, teeth, mat, hub_mat=None, hub_r=None, spokes=5, rim_inner=0.55):
    c = Vector(center)
    n = Vector(normal).normalized()
    ref = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
    u = n.cross(ref).normalized()
    v = n.cross(u).normalized()
    N = teeth * 4
    bm = bmesh.new()
    h = thickness * 0.5

    def P(r, a, side):
        return c + u * math.cos(a) * r + v * math.sin(a) * r + n * side * h

    pattern = [0.80, 1.0, 1.0, 0.80]
    fo, bo, fi, bi = [], [], [], []
    for i in range(N):
        tooth = i // 4
        phase = i % 4
        a = (tooth + phase * 0.25) * 2 * math.pi / teeth
        ro = R * pattern[phase]
        ri = R * rim_inner
        fo.append(bm.verts.new(P(ro, a, 1)))
        bo.append(bm.verts.new(P(ro, a, -1)))
        fi.append(bm.verts.new(P(ri, a, 1)))
        bi.append(bm.verts.new(P(ri, a, -1)))
    for i in range(N):
        j = (i + 1) % N
        bm.faces.new((fo[i], fo[j], fi[j], fi[i]))
        bm.faces.new((bo[j], bo[i], bi[i], bi[j]))
        bm.faces.new((fo[j], fo[i], bo[i], bo[j]))
        bm.faces.new((fi[i], fi[j], bi[j], bi[i]))

    hub_r = hub_r if hub_r else R * 0.20
    for k in range(spokes):
        a = 2 * math.pi * k / spokes + 0.25
        dr = u * math.cos(a) + v * math.sin(a)
        ds = -u * math.sin(a) + v * math.cos(a)
        r0, r1 = hub_r * 0.68, R * rim_inner + R * 0.015
        w = max(R * 0.13, 0.014)
        sh = thickness * 0.33
        quad = [(r0, -w * 0.5), (r1, -w * 0.5), (r1, w * 0.5), (r0, w * 0.5)]
        fv = [bm.verts.new(c + dr * r + ds * s + n * sh) for r, s in quad]
        bv = [bm.verts.new(c + dr * r + ds * s - n * sh) for r, s in quad]
        bm.faces.new(fv)
        bm.faces.new(list(reversed(bv)))
        for i in range(4):
            j = (i + 1) % 4
            bm.faces.new((fv[i], fv[j], bv[j], bv[i]))
    for f in bm.faces:
        f.smooth = False
    finish(bm, name, mat)
    make_cyl(name + "_hub", c - n * (h * 1.15), c + n * (h * 1.15), hub_r * 1.02, hub_r * 0.90,
             hub_mat or mat, seg=14, caps=True)
    make_torus(name + "_hubring", c + n * (h * 1.15), hub_r * 1.02, hub_r * 0.18,
               hub_mat or mat, axis=n, seg=14, sides=6)


def make_pipe(name, pts, radius, mat, res=3):
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.resolution_u = 6
    cu.bevel_depth = radius
    cu.bevel_resolution = res
    cu.use_fill_caps = True
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(len(pts) - 1)
    for bp, p in zip(sp.bezier_points, pts):
        bp.co = Vector(p)
        bp.handle_left_type = 'AUTO'
        bp.handle_right_type = 'AUTO'
    ob = bpy.data.objects.new(name, cu)
    col.objects.link(ob)
    ob.data.materials.append(mat)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.view_layer.objects.active
    for p in ob.data.polygons:
        p.use_smooth = True
    parts.append(ob)
    return ob


# ══════════════════════════════════════════════════════════════
# 1. 躯干：铆接铁锅炉
# ══════════════════════════════════════════════════════════════
torso_profile = [
    (0.155, 0.125, 1.08),
    (0.215, 0.165, 1.13),
    (0.252, 0.188, 1.23),
    (0.268, 0.195, 1.36),
    (0.262, 0.190, 1.48),
    (0.235, 0.175, 1.58),
    (0.185, 0.145, 1.64),
    (0.115, 0.095, 1.675),
]
make_loft("BoilerHull", [ellipse_ring(rx, ry, z, 16) for rx, ry, z in torso_profile], M_IRON,
          cap0=True, cap1=True, smooth_sides=True)

# 黄铜箍带
for tag, z0, z1, rx0, ry0, rx1, ry1 in (
        ("BandLow", 1.142, 1.202, 0.238, 0.178, 0.250, 0.186),
        ("BandHigh", 1.512, 1.572, 0.256, 0.186, 0.248, 0.183)):
    make_loft("Boiler" + tag, [ellipse_ring(rx0, ry0, z0, 16), ellipse_ring(rx1, ry1, z1, 16)],
              M_BRASS, cap0=False, cap1=False, smooth_sides=True)
# 铆钉
for band, z, rx, ry in (("Low", 1.172, 0.254, 0.19), ("High", 1.542, 0.264, 0.193)):
    for i in range(10):
        a = 2 * math.pi * i / 10 + 0.18
        p = (rx * math.cos(a), ry * math.sin(a), z)
        make_sphere("Rivet" + band, p, 0.015, M_STEEL, u=8, v=5)

# 胸腔齿轮表盘（凸出在胸前，不在锅炉上挖洞）
chest_c = (0.0, -0.212, 1.365)
make_cyl("ChestBack", (0, -0.165, 1.365), (0, -0.208, 1.365), 0.142, 0.148, M_IRON, seg=24)
make_torus("ChestRim", (0, -0.212, 1.365), 0.148, 0.026, M_BRASS, axis=(0, -1, 0), seg=24, sides=8)
make_torus("ChestRimInner", (0, -0.226, 1.365), 0.116, 0.010, M_IRON2, axis=(0, -1, 0), seg=24, sides=6)
make_gear("ChestGearBig", (0.004, -0.232, 1.368), (0, -1, 0), 0.102, 0.026, 14, M_BRASS, M_BRASS_DARK, 0.030, 5)
make_gear("ChestGearMid", (0.078, -0.226, 1.308), (0, -1, 0), 0.062, 0.022, 10, M_BRASS_DARK, M_STEEL, 0.020, 4)
make_gear("ChestGearSmall", (-0.074, -0.226, 1.428), (0, -1, 0), 0.054, 0.020, 9, M_STEEL, M_BRASS_DARK, 0.018, 4)
# 中心焐热的“发条心”
make_sphere("ChestCore", (0.004, -0.252, 1.368), 0.022, M_AMBER_SOFT, u=12, v=7)
for i in range(6):
    a = 2 * math.pi * i / 6 + 0.3
    make_sphere("ChestBolt", (0.006 + math.cos(a) * 0.147, -0.232, 1.365 + math.sin(a) * 0.147), 0.014, M_STEEL, u=8, v=5)

# 侧面压力表（左侧）
g_dir = Vector((0.64, -0.76, 0.0)).normalized()
g_base = Vector((0.205, -0.118, 1.44))
g_out = g_base + g_dir * 0.055
make_cyl("GaugeBody", g_base - g_dir * 0.02, g_out, 0.052, 0.058, M_BRASS, seg=18)
make_cyl("GaugeFace", g_out, g_out + g_dir * 0.012, 0.047, 0.047, M_IVORY, seg=18)
make_torus("GaugeRim", g_out + g_dir * 0.012, 0.048, 0.010, M_BRASS_DARK, axis=g_dir, seg=18, sides=6)
g_u = g_dir.cross(Vector((0, 0, 1))).normalized()
g_v = g_dir.cross(g_u).normalized()
make_plate("GaugeNeedle", [(-0.006, -0.012), (0.006, -0.012), (0.003, 0.035), (-0.001, 0.035)],
           0.006, M_INK, center=g_out + g_dir * 0.018, u_axis=g_u, v_axis=g_v, normal=g_dir)
make_sphere("GaugeNeedleHub", g_out + g_dir * 0.018, 0.010, M_BRASS_DARK, u=8, v=5)

# 背部油罐、管线
make_cyl("OilTank", (-0.155, 0.135, 1.20), (-0.155, 0.135, 1.46), 0.062, 0.062, M_BRASS_DARK, seg=16)
make_sphere("OilTankCapTop", (-0.155, 0.135, 1.46), 0.052, M_BRASS_DARK, scale=(1, 1, 0.55), u=14, v=7)
make_sphere("OilTankCapBot", (-0.155, 0.135, 1.20), 0.052, M_BRASS_DARK, scale=(1, 1, 0.55), u=14, v=7)
make_torus("OilTankBand1", (-0.155, 0.135, 1.28), 0.063, 0.010, M_IRON, axis=(0, 0, 1), seg=16, sides=6)
make_torus("OilTankBand2", (-0.155, 0.135, 1.39), 0.063, 0.010, M_IRON, axis=(0, 0, 1), seg=16, sides=6)
# 两路铜管：从背部绕向胸侧
make_pipe("PipeL", [(-0.13, 0.13, 1.55), (-0.27, 0.05, 1.52), (-0.29, -0.06, 1.43), (-0.20, -0.17, 1.38)],
          0.018, M_BRASS_DARK)
make_pipe("PipeR", [(0.13, 0.13, 1.55), (0.26, 0.05, 1.50), (0.28, -0.07, 1.40), (0.20, -0.17, 1.35)],
          0.016, M_IRON2)
# 背后左肩的排气管（两个小烟囱）
make_cyl("StackBase", (-0.135, 0.10, 1.60), (-0.165, 0.17, 1.78), 0.028, 0.022, M_IRON2, seg=12)
make_cyl("StackMouth", (-0.165, 0.17, 1.78), (-0.175, 0.19, 1.84), 0.026, 0.042, M_BRASS_DARK, seg=12)
make_torus("StackRing", (-0.168, 0.178, 1.805), 0.028, 0.008, M_BRASS, axis=(-0.2, 0.3, 0.93), seg=12, sides=6)

# ══════════════════════════════════════════════════════════════
# 2. 颈部 / 挂钟头 / 顶铃
# ══════════════════════════════════════════════════════════════
make_torus("NeckBase", (0, 0.0, 1.678), 0.115, 0.030, M_IRON2, axis=(0, 0, 1), seg=18, sides=8)
make_cyl("NeckStem", (0, 0.01, 1.67), (0, 0.01, 1.76), 0.058, 0.050, M_IRON, seg=12)
make_torus("NeckCoil1", (0, 0.01, 1.705), 0.082, 0.018, M_BRASS, axis=(0, 0, 1), seg=16, sides=6)
make_torus("NeckCoil2", (0, 0.01, 1.737), 0.074, 0.016, M_BRASS_DARK, axis=(0, 0, 1), seg=16, sides=6)
# 叉形头架
for side in (-1, 1):
    make_cyl("YokeArm" + str(side), (side * 0.085, 0.02, 1.715), (side * 0.248, 0.005, 1.85),
             0.030, 0.025, M_IRON, seg=10)
    make_torus("YokePivotRing" + str(side), (side * 0.255, -0.005, 1.86), 0.046, 0.014, M_BRASS,
               axis=(1, 0, 0), seg=14, sides=6)
    make_sphere("YokePivotBolt" + str(side), (side * 0.258, -0.005, 1.86), 0.030, M_IRON2, u=10, v=6)
# 挂钟头中心
HC = Vector((0.0, -0.015, 1.96))
HC_R = 0.255
# 背壳与表圈
make_cyl("ClockDrum", (0, 0.062, HC.z), (0, -0.072, HC.z), HC_R * 0.97, HC_R, M_IRON, seg=28)
make_torus("ClockBezelBack", (0, 0.058, HC.z), HC_R * 0.96, 0.024, M_IRON2, axis=(0, 1, 0), seg=28, sides=8)
# 挂钟背盖：主发条盒
make_cyl("ClockBackPlate", (0, 0.060, HC.z), (0, 0.082, HC.z), HC_R * 0.62, HC_R * 0.58, M_BRASS_DARK, seg=24)
make_torus("ClockBackRing", (0, 0.082, HC.z), HC_R * 0.58, 0.016, M_BRASS, axis=(0, 1, 0), seg=24, sides=7)
make_cyl("ClockBackBoss", (0, 0.080, HC.z), (0, 0.115, HC.z), 0.070, 0.054, M_IRON2, seg=16)
make_torus("ClockBackBossRing", (0, 0.108, HC.z), 0.048, 0.010, M_STEEL, axis=(0, 1, 0), seg=16, sides=6)
make_sphere("ClockBackBossCap", (0, 0.118, HC.z), 0.032, M_BRASS, u=12, v=7)
for k in range(6):
    a = 2 * math.pi * k / 6 + 0.35
    make_sphere("ClockBackBolt%d" % k,
                (math.cos(a) * HC_R * 0.76, 0.070, HC.z + math.sin(a) * HC_R * 0.76),
                0.015, M_STEEL, u=8, v=5)
make_torus("ClockBezelFront", (0, -0.082, HC.z), HC_R * 0.93, 0.036, M_BRASS_DARK, axis=(0, -1, 0), seg=28, sides=10)
make_torus("ClockBezelTrim", (0, -0.105, HC.z), HC_R * 0.84, 0.012, M_BRASS, axis=(0, -1, 0), seg=28, sides=6)
# 表盘
make_cyl("ClockDial", (0, -0.068, HC.z), (0, -0.083, HC.z), HC_R * 0.86, HC_R * 0.86, M_IVORY, seg=32)
make_torus("ClockDialInnerRing", (0, -0.086, HC.z), HC_R * 0.42, 0.005, M_INK, axis=(0, -1, 0), seg=24, sides=5)
# 12 个时标
for k in range(12):
    theta = k * math.pi / 6
    radial = Vector((math.sin(theta), 0, math.cos(theta)))
    tangent = Vector((math.cos(theta), 0, -math.sin(theta)))
    center_tick = Vector((HC.x, -0.088, HC.z)) + radial * HC_R * 0.67
    big = (k % 3 == 0)
    w = 0.017 if big else 0.010
    ln = 0.050 if big else 0.030
    pts = [(-w / 2, -ln / 2), (w / 2, -ln / 2), (w / 2, ln / 2), (-w / 2, ln / 2)]
    make_plate("Tick%02d" % k, pts, 0.007, M_INK, center=center_tick,
               u_axis=tangent, v_axis=radial, normal=(0, -1, 0))
# 钟针：永远停在 17:59 —— 下班前一分钟
hand_common = [(-0.016, -0.030), (0.016, -0.030), (0.012, 0.020), (0.030, 0.62),
               (0.022, 0.72), (0.0, 1.0), (-0.022, 0.72), (-0.030, 0.62), (-0.012, 0.020)]
# 时针（指向 6 点偏左一点 ≈ 5:59）
hour_pts = [(u * 0.115 / 0.175, v * 0.115) for (u, v) in rot2(hand_common, 179.5 * math.pi / 180.0)]
make_plate("ClockHandHour", hour_pts, 0.013, M_INK, center=(HC.x, -0.094, HC.z),
           u_axis=(1, 0, 0), v_axis=(0, 0, 1), normal=(0, -1, 0))
# 分针（59 分 ≈ 12 点偏左 6°）
minute_pts = rot2([(u * 0.175 / 0.175, v * 0.178) for (u, v) in hand_common], 354.0 * math.pi / 180.0)
make_plate("ClockHandMinute", minute_pts, 0.011, M_IRON2, center=(HC.x, -0.108, HC.z),
           u_axis=(1, 0, 0), v_axis=(0, 0, 1), normal=(0, -1, 0))
make_cyl("ClockHandCap", (0, -0.084, HC.z), (0, -0.125, HC.z), 0.034, 0.026, M_BRASS, seg=16)
make_sphere("ClockHandPin", (0, -0.128, HC.z), 0.014, M_STEEL, u=10, v=6)
# 表圈螺栓
for k in range(8):
    a = 2 * math.pi * k / 8 + 0.2
    make_sphere("BezelBolt%d" % k, (math.cos(a) * HC_R * 0.94, -0.095, HC.z + math.sin(a) * HC_R * 0.94),
                0.014, M_STEEL, u=8, v=5)

# 顶铃 + 撞锤
bz = HC.z + HC_R * 1.12
make_cyl("BellSeat", (0, -0.015, bz - 0.018), (0, -0.015, bz + 0.02), 0.074, 0.068, M_IRON, seg=16)
bell_profile = [(0.085, 0.0), (0.090, 0.018), (0.080, 0.055), (0.060, 0.092), (0.034, 0.118), (0.014, 0.132)]
make_loft("Bell", [ellipse_ring(r, r, bz + 0.016 + z, 18, cx=0, cy=HC.y) for r, z in bell_profile],
          M_BRASS, cap0=True, cap1=True, smooth_sides=True)
make_torus("BellLip", (0, HC.y, bz + 0.014), 0.086, 0.010, M_BRASS, axis=(0, 0, 1), seg=18, sides=6)
make_sphere("BellKnob", (0, HC.y, bz + 0.160), 0.022, M_BRASS_DARK, u=10, v=6)
# 打铃小锤（右侧）
make_cyl("BellHammerPost", (0.095, -0.015, bz - 0.005), (0.105, -0.015, bz + 0.060), 0.014, 0.012, M_IRON, seg=8)
make_cyl("BellHammerArm", (0.105, -0.015, bz + 0.060), (0.160, -0.015, bz + 0.085), 0.012, 0.010, M_IRON2, seg=8)
make_sphere("BellHammerBall", (0.166, -0.015, bz + 0.086), 0.026, M_BRASS_DARK, u=10, v=6)

# ══════════════════════════════════════════════════════════════
# 3. 背后的巨大上弦钥匙
# ══════════════════════════════════════════════════════════════
key_dir = Vector((0.0, 0.82, 0.57)).normalized()
key_base = Vector((0.0, 0.175, 1.42))
make_cyl("KeyBoss", key_base - key_dir * 0.05, key_base + key_dir * 0.075, 0.085, 0.070, M_IRON2, seg=16)
make_torus("KeyCollar1", key_base + key_dir * 0.07, 0.072, 0.016, M_BRASS, axis=key_dir, seg=16, sides=6)
key_end = key_base + key_dir * 0.44
make_cyl("KeyShaft", key_base + key_dir * 0.06, key_end, 0.036, 0.030, M_STEEL, seg=12)
make_torus("KeyCollar2", key_base + key_dir * 0.22, 0.042, 0.012, M_BRASS_DARK, axis=key_dir, seg=14, sides=6)
make_sphere("KeyHub", key_end, 0.058, M_BRASS, u=14, v=8)
# 钥匙翅膀（两个圆环，平面垂直于轴）
k_u = Vector((1, 0, 0))
k_v = key_dir.cross(k_u).normalized()
# 让钥匙整体稍微绕轴倾斜，看起来更生动
tilt = 0.32
k_u2 = (k_u * math.cos(tilt) + k_v * math.sin(tilt)).normalized()
k_v2 = k_u2.cross(key_dir).normalized()
for s in (-1, 1):
    c_loop = key_end + k_u2 * (s * 0.098)
    make_torus("KeyLoop" + str(s), c_loop, 0.086, 0.026, M_BRASS_DARK, axis=key_dir, seg=20, sides=8)
    make_torus("KeyLoopTrim" + str(s), c_loop, 0.086, 0.010, M_STEEL, axis=key_dir, seg=20, sides=5)
make_cyl("KeyBar", key_end - k_u2 * 0.18, key_end + k_u2 * 0.18, 0.024, 0.024, M_STEEL, seg=10)
make_sphere("KeyBarCapL", key_end - k_u2 * 0.19, 0.032, M_BRASS, u=10, v=6)
make_sphere("KeyBarCapR", key_end + k_u2 * 0.19, 0.032, M_BRASS, u=10, v=6)

# ══════════════════════════════════════════════════════════════
# 4. 腰胯 / 皮带 / 考勤卡挂链
# ══════════════════════════════════════════════════════════════
make_torus("WaistRingTop", (0, 0, 1.075), 0.118, 0.028, M_IRON2, axis=(0, 0, 1), seg=18, sides=8)
make_cyl("WaistCore", (0, 0, 1.072), (0, 0, 0.915), 0.135, 0.118, M_IRON, seg=16)
make_torus("WaistBrass", (0, 0, 0.985), 0.134, 0.022, M_BRASS, axis=(0, 0, 1), seg=18, sides=8)
make_cyl("WaistDisc", (0, 0, 0.93), (0, 0, 0.885), 0.108, 0.092, M_BRASS_DARK, seg=16)
make_cyl("HipBar", (-0.155, 0.01, 0.94), (0.155, 0.01, 0.94), 0.060, 0.060, M_IRON2, seg=14)
# 皮革腰带与铜扣
make_torus("WaistBelt", (0, 0, 1.002), 0.146, 0.021, M_LEATHER, axis=(0, 0, 1), seg=20, sides=6)
make_plate("BeltBuckle", [(-0.036, -0.028), (0.036, -0.028), (0.036, 0.028), (-0.036, 0.028)],
           0.018, M_BRASS, center=(0, -0.150, 1.002), u_axis=(1, 0, 0), v_axis=(0, 0, 1), normal=(0, -1, 0))
# 左腰挂链 + 永远停在 17:59 的考勤卡
for idx, (z, ax) in enumerate([(0.955, (0, 1, 0)), (0.922, (1, 0, 0)), (0.889, (0, 1, 0))]):
    make_torus("CardChain%d" % idx, (0.158, -0.108, z), 0.020, 0.006, M_STEEL, axis=ax, seg=10, sides=5)
card_c = (0.170, -0.118, 0.812)
card_u = Vector((1, 0, 0.08)).normalized()
make_plate("TimeCard", [(-0.042, -0.075), (0.042, -0.075), (0.042, 0.075), (-0.042, 0.075)],
           0.008, M_PAPER, center=card_c, u_axis=card_u, v_axis=(0, 0, 1), normal=(0, -1, 0))
make_plate("TimeCardClip", [(-0.030, -0.014), (0.030, -0.014), (0.030, 0.014), (-0.030, 0.014)],
           0.014, M_BRASS, center=(card_c[0], card_c[1] - 0.006, card_c[2] + 0.066),
           u_axis=card_u, v_axis=(0, 0, 1), normal=(0, -1, 0))
for r in range(3):
    for c in range(4):
        px = card_c[0] - 0.021 + c * 0.014
        pz = card_c[2] + 0.025 - r * 0.030
        make_plate("Punch_%d_%d" % (r, c), [(-0.003, -0.006), (0.003, -0.006), (0.003, 0.006), (-0.003, 0.006)],
                   0.004, M_INK, center=(px, card_c[1] - 0.006, pz),
                   u_axis=card_u, v_axis=(0, 0, 1), normal=(0, -1, 0))

# ══════════════════════════════════════════════════════════════
# 5. 机械腿 + 三爪足
# ══════════════════════════════════════════════════════════════
def build_piston(name, A, B, frac, r_sleeve, r_rod, mat_sleeve=M_BRASS_DARK, mat_rod=M_STEEL):
    A = Vector(A); B = Vector(B)
    d = B - A
    L = d.length
    d.normalize()
    make_cyl(name + "_sleeve", A, A + d * (L * frac), r_sleeve, r_sleeve, mat_sleeve, seg=12)
    make_cyl(name + "_rod", A + d * (L * (frac - 0.05)), B, r_rod, r_rod, mat_rod, seg=10)
    make_sphere(name + "_endA", A, r_sleeve * 1.12, M_BRASS_DARK, u=8, v=5)
    make_sphere(name + "_endB", B, r_rod * 1.5, M_STEEL, u=8, v=5)


def build_leg(tag, side, hip, knee, ankle, yaw):
    hip = Vector(hip); knee = Vector(knee); ankle = Vector(ankle)
    # 髋关节
    make_sphere("HipBall" + tag, hip, 0.078, M_IRON2, u=14, v=8)
    make_cyl("HipDiscIn" + tag, hip + Vector((side * 0.02, 0, 0)), hip + Vector((side * 0.075, 0, 0)),
             0.068, 0.062, M_BRASS_DARK, seg=16)
    make_torus("HipDiscRing" + tag, hip + Vector((side * 0.070, 0, 0)), 0.055, 0.012, M_BRASS,
               axis=(1, 0, 0), seg=16, sides=6)
    # 大腿主梁
    make_cyl("Thigh" + tag, hip, knee, 0.050, 0.038, M_IRON, seg=12)
    make_torus("ThighRingA" + tag, hip + (knee - hip) * 0.16, 0.052, 0.011, M_BRASS_DARK,
               axis=(knee - hip).normalized(), seg=14, sides=6)
    make_torus("ThighRingB" + tag, hip + (knee - hip) * 0.84, 0.042, 0.010, M_BRASS,
               axis=(knee - hip).normalized(), seg=14, sides=6)
    build_piston("ThighPiston" + tag, hip + Vector((side * 0.048, 0.036, -0.01)),
                 knee + Vector((side * 0.040, 0.030, 0.01)), 0.56, 0.024, 0.013)
    # 膝盖关节（黄铜齿轮盘）
    make_cyl("KneeDisc" + tag, knee - Vector((0.050, 0, 0)), knee + Vector((0.050, 0, 0)),
             0.070, 0.070, M_BRASS_DARK, seg=18)
    make_cyl("KneeCapOut" + tag, knee + Vector((side * 0.044, 0, 0)), knee + Vector((side * 0.070, 0, 0)),
             0.046, 0.036, M_IRON, seg=14)
    make_torus("KneeRing" + tag, knee + Vector((side * 0.052, 0, 0)), 0.056, 0.012, M_BRASS,
               axis=(1, 0, 0), seg=18, sides=6)
    make_sphere("KneeBolt" + tag, knee + Vector((side * 0.074, 0, 0)), 0.022, M_STEEL, u=10, v=6)
    # 小腿
    make_cyl("Shin" + tag, knee, ankle, 0.042, 0.030, M_IRON, seg=12)
    make_torus("ShinRingA" + tag, knee + (ankle - knee) * 0.20, 0.044, 0.010, M_BRASS_DARK,
               axis=(ankle - knee).normalized(), seg=14, sides=6)
    make_torus("ShinRingB" + tag, knee + (ankle - knee) * 0.84, 0.032, 0.009, M_BRASS,
               axis=(ankle - knee).normalized(), seg=14, sides=6)
    build_piston("ShinPiston" + tag, knee + Vector((-side * 0.040, -0.032, -0.01)),
                 ankle + Vector((-side * 0.030, -0.024, 0.02)), 0.52, 0.020, 0.011)
    # 踝关节
    make_sphere("Ankle" + tag, ankle, 0.052, M_IRON2, u=14, v=8)
    make_torus("AnkleRing" + tag, ankle, 0.046, 0.012, M_BRASS, axis=(1, 0, 0), seg=14, sides=6)
    # 三爪足：两前一后
    for idx, (ang, scale, yaw2) in enumerate(((-0.50, 1.0, yaw), (0.50, 1.0, yaw), (math.pi, 0.58, yaw))):
        th = ang + (yaw if ang != math.pi else 0.0)
        d = Vector((math.sin(th), -math.cos(th), 0.0))
        p0 = ankle + d * 0.028 + Vector((0, 0, -0.024))
        p_mid = Vector((ankle.x + d.x * 0.120 * scale, ankle.y + d.y * 0.120 * scale, 0.072))
        p_tip = Vector((ankle.x + d.x * 0.238 * scale, ankle.y + d.y * 0.238 * scale, 0.030))
        make_cyl("ToeA_%s%d" % (tag, idx), p0, p_mid, 0.028 * scale, 0.020 * scale, M_IRON, seg=10)
        make_sphere("ToeJoint_%s%d" % (tag, idx), p_mid, 0.022 * scale, M_BRASS_DARK, u=10, v=6)
        make_cyl("ToeB_%s%d" % (tag, idx), p_mid, p_tip, 0.020 * scale, 0.008 * scale, M_IRON2, seg=10)
        tdir = (p_tip - p_mid).normalized()
        make_cyl("Claw_%s%d" % (tag, idx), p_tip, p_tip + tdir * (0.070 * scale),
                 0.014 * scale, 0.002, M_STEEL, seg=8)
    # 腿后线缆
    make_pipe("LegCable" + tag, [hip + Vector((-side * 0.05, 0.05, 0.02)),
                                 (hip + knee) * 0.5 + Vector((-side * 0.075, 0.08, 0.0)),
                                 knee + Vector((-side * 0.06, 0.06, -0.02)),
                                 (knee + ankle) * 0.5 + Vector((-side * 0.055, 0.06, 0.0)),
                                 ankle + Vector((-side * 0.04, 0.04, 0.04))], 0.010, M_IRON2, res=2)


build_leg("L", 1, (0.158, 0.01, 0.94), (0.225, -0.16, 0.555), (0.205, -0.10, 0.165), -0.10)
build_leg("R", -1, (-0.158, 0.01, 0.94), (-0.225, 0.155, 0.56), (-0.205, 0.285, 0.165), 0.16)

# ══════════════════════════════════════════════════════════════
# 7. 肩、手臂与道具
# ══════════════════════════════════════════════════════════════
def build_shoulder(tag, side):
    make_cyl("ShoulderSocket" + tag, (side * 0.235, 0.0, 1.545), (side * 0.345, 0.0, 1.53),
             0.086, 0.074, M_BRASS_DARK, seg=18)
    make_torus("ShoulderRim" + tag, (side * 0.338, 0.0, 1.53), 0.072, 0.015, M_BRASS,
               axis=(1, 0, 0), seg=18, sides=6)
    make_sphere("ShoulderBall" + tag, (side * 0.348, 0.0, 1.528), 0.062, M_IRON2, u=14, v=8)


def build_arm_segment(tag, p0, p1, r0, r1, piston_off):
    p0 = Vector(p0); p1 = Vector(p1)
    make_cyl("ArmBone" + tag, p0, p1, r0, r1, M_IRON, seg=12)
    d = (p1 - p0).normalized()
    rp0 = p0 + Vector(piston_off)
    rp1 = p1 + Vector(piston_off)
    build_piston("ArmPiston" + tag, rp0, rp1, 0.54, r0 * 0.56, r0 * 0.30)
    make_torus("ArmRing" + tag, p0 + (p1 - p0) * 0.16, r0 * 0.95, 0.009, M_BRASS_DARK, axis=d, seg=14, sides=6)


# ── 左臂：提灯爪 ──────────────────────────────────────────────
build_shoulder("L", 1)
SL = Vector((0.348, 0.0, 1.528))
EL = Vector((0.505, -0.115, 1.275))
WL = Vector((0.560, -0.335, 1.060))
build_arm_segment("UpperL", SL, EL, 0.044, 0.034, (0.002, 0.028, 0.012))
make_sphere("ElbowL", EL, 0.054, M_BRASS_DARK, u=14, v=8)
make_torus("ElbowRingL", EL, 0.051, 0.012, M_BRASS, axis=(0, 1, 0), seg=16, sides=6)
make_sphere("ElbowBoltL", EL + Vector((0, -0.052, 0)), 0.024, M_STEEL, u=10, v=6)
build_arm_segment("ForeL", EL, WL, 0.036, 0.028, (0.0, 0.026, -0.012))
make_sphere("WristL", WL, 0.046, M_IRON2, u=14, v=8)
make_torus("WristRingL", WL, 0.044, 0.010, M_BRASS, axis=(0, 1, 0), seg=14, sides=6)

# 链环
make_torus("LampLink0", (WL.x, WL.y, WL.z - 0.032), 0.023, 0.007, M_STEEL, axis=(1, 0, 0), seg=12, sides=5)
make_torus("LampLink1", (WL.x, WL.y, WL.z - 0.056), 0.022, 0.007, M_STEEL, axis=(0, 1, 0), seg=12, sides=5)
# 提灯爪（两根弯指）
make_pipe("LampClawInner", [(WL.x - 0.045, WL.y, WL.z - 0.005), (WL.x - 0.070, WL.y - 0.006, WL.z - 0.060),
                            (WL.x - 0.048, WL.y - 0.008, WL.z - 0.105)], 0.012, M_IRON2, res=2)
make_pipe("LampClawOuter", [(WL.x + 0.045, WL.y, WL.z - 0.005), (WL.x + 0.070, WL.y - 0.006, WL.z - 0.060),
                            (WL.x + 0.048, WL.y - 0.008, WL.z - 0.105)], 0.012, M_IRON2, res=2)
make_sphere("LampClawTipIn", (WL.x - 0.048, WL.y - 0.008, WL.z - 0.108), 0.014, M_BRASS, u=8, v=5)
make_sphere("LampClawTipOut", (WL.x + 0.048, WL.y - 0.008, WL.z - 0.108), 0.014, M_BRASS, u=8, v=5)

# ── 提灯本体 ──────────────────────────────────────────────────
LAMP = Vector((WL.x, WL.y, WL.z - 0.325))  # ≈ (0.56, -0.335, 0.735)
# 提梁环
make_torus("LampBail", (LAMP.x, LAMP.y, LAMP.z + 0.205), 0.058, 0.010, M_BRASS_DARK, axis=(0, 1, 0), seg=18, sides=6)
# 发光玻璃芯
make_loft("LampGlow", [ellipse_ring(0.048, 0.048, LAMP.z - 0.088, 16, cx=LAMP.x, cy=LAMP.y),
                       ellipse_ring(0.064, 0.064, LAMP.z - 0.045, 16, cx=LAMP.x, cy=LAMP.y),
                       ellipse_ring(0.068, 0.068, LAMP.z + 0.015, 16, cx=LAMP.x, cy=LAMP.y),
                       ellipse_ring(0.060, 0.060, LAMP.z + 0.070, 16, cx=LAMP.x, cy=LAMP.y),
                       ellipse_ring(0.046, 0.046, LAMP.z + 0.100, 16, cx=LAMP.x, cy=LAMP.y)],
          M_AMBER, cap0=True, cap1=True, smooth_sides=True)
# 上下盖
make_loft("LampCapTop", [ellipse_ring(0.078, 0.078, LAMP.z + 0.098, 18, cx=LAMP.x, cy=LAMP.y),
                         ellipse_ring(0.088, 0.088, LAMP.z + 0.112, 18, cx=LAMP.x, cy=LAMP.y),
                         ellipse_ring(0.060, 0.060, LAMP.z + 0.140, 18, cx=LAMP.x, cy=LAMP.y),
                         ellipse_ring(0.026, 0.026, LAMP.z + 0.162, 18, cx=LAMP.x, cy=LAMP.y)],
          M_BRASS_DARK, cap0=True, cap1=True, smooth_sides=True)
make_cyl("LampBase", (LAMP.x, LAMP.y, LAMP.z - 0.090), (LAMP.x, LAMP.y, LAMP.z - 0.118),
         0.080, 0.070, M_BRASS_DARK, seg=18)
make_sphere("LampFinial", (LAMP.x, LAMP.y, LAMP.z - 0.142), 0.024, M_BRASS, u=10, v=6)
# 护环与笼条
make_torus("LampRingTop", (LAMP.x, LAMP.y, LAMP.z + 0.095), 0.086, 0.009, M_BRASS, axis=(0, 0, 1), seg=20, sides=6)
make_torus("LampRingBot", (LAMP.x, LAMP.y, LAMP.z - 0.088), 0.083, 0.009, M_BRASS, axis=(0, 0, 1), seg=20, sides=6)
for k in range(4):
    a = math.pi / 4 + k * math.pi / 2
    dx, dy = math.cos(a), math.sin(a)
    make_pipe("LampBar%d" % k, [(LAMP.x + dx * 0.078, LAMP.y + dy * 0.078, LAMP.z - 0.082),
                                (LAMP.x + dx * 0.088, LAMP.y + dy * 0.088, LAMP.z),
                                (LAMP.x + dx * 0.080, LAMP.y + dy * 0.080, LAMP.z + 0.092)],
              0.0085, M_BRASS_DARK, res=2)

# ── 右臂：钟针刃 ──────────────────────────────────────────────
build_shoulder("R", -1)
SR = Vector((-0.348, 0.0, 1.528))
ER = Vector((-0.505, -0.195, 1.300))
WR = Vector((-0.480, -0.495, 1.135))
build_arm_segment("UpperR", SR, ER, 0.046, 0.036, (-0.002, 0.028, 0.012))
make_sphere("ElbowR", ER, 0.056, M_BRASS_DARK, u=14, v=8)
make_torus("ElbowRingR", ER, 0.053, 0.012, M_BRASS, axis=(0, 1, 0), seg=16, sides=6)
make_sphere("ElbowBoltR", ER + Vector((0, -0.054, 0)), 0.025, M_STEEL, u=10, v=6)
build_arm_segment("ForeR", ER, WR, 0.038, 0.030, (0.0, 0.026, -0.012))
make_sphere("WristR", WR, 0.048, M_IRON2, u=14, v=8)
make_torus("WristRingR", WR, 0.046, 0.010, M_BRASS, axis=(0, 1, 0), seg=14, sides=6)

# 巨大钟针形刀刃
blade_dir = Vector((-0.32, -0.68, -0.66)).normalized()
blade_v = blade_dir
blade_u = blade_dir.cross(Vector((0, 0, 1))).normalized()
blade_n = blade_u.cross(blade_v).normalized()
blade_pts = [(-0.042, -0.065), (0.042, -0.065), (0.034, 0.045), (0.088, 0.295),
             (0.072, 0.355), (0.0, 0.635), (-0.072, 0.355), (-0.088, 0.295), (-0.034, 0.045)]
make_plate("NeedleBlade", blade_pts, 0.020, M_IRON2, center=WR, u_axis=blade_u, v_axis=blade_v, normal=blade_n)
make_plate("NeedleInlay", [(-0.010, 0.045), (0.010, 0.045), (0.013, 0.300), (0.0, 0.455), (-0.013, 0.300)],
           0.007, M_BRASS, center=WR + blade_n * 0.0135, u_axis=blade_u, v_axis=blade_v, normal=blade_n)
make_cyl("NeedleHub", WR - blade_n * 0.028, WR + blade_n * 0.030, 0.066, 0.058, M_BRASS_DARK, seg=18)
make_torus("NeedleHubRing", WR + blade_n * 0.024, 0.050, 0.011, M_BRASS, axis=blade_n, seg=16, sides=6)
make_sphere("NeedleHubBolt", WR + blade_n * 0.038, 0.026, M_STEEL, u=10, v=6)

# 手臂线缆
make_pipe("CableArmL", [(0.16, 0.09, 1.575), (0.31, 0.11, 1.46), (0.43, 0.03, 1.31), (0.492, -0.075, 1.275)],
          0.011, M_IRON2, res=2)
make_pipe("CableArmR", [(-0.16, 0.09, 1.575), (-0.31, 0.11, 1.47), (-0.43, 0.03, 1.33), (-0.498, -0.15, 1.30)],
          0.011, M_IRON2, res=2)

print("BUILD_PARTS parts=", len(parts))
print("TOTAL_TRIS=", sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons))
print("BOUNDS_Z=", round(min((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices), 3),
      round(max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices), 3))
