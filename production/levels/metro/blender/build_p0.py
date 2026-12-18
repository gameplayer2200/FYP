# -*- coding: utf-8 -*-
"""P0 模型：尾节车厢（含独立端门门板）+ 工业应急充电终端。
坐标 = Unity 世界轴向（原点见各函数注释）。材质全部取自场景图集（见 metro_kit.palette）。"""
import math
from metro_kit import Kit, collection, make_root, tris, export, palette, unpark

EXPORT_DIR = r'E:\Github\FYP\Assets\Art\Props\MetroCustom'


def build_carriage(col):
    """原点 = (x -41.5, y 94.03 地面, z 175)；门端在 -Z（南），车尾在 +Z（北）。"""
    p = palette()
    K = Kit('MetroCarriage')
    STEEL, STEEL2, GLASS, RUBBER = p['MC_Steel'], p['MC_SteelMid'], p['MC_Glass'], p['MC_Rubber']
    BODY, BODYB, TRAIN, DARK, ROOF, FLOOR = p['MC_BodyPanel'], p['MC_BodyPanelB'], p['MC_TrainPanel'], p['MC_DarkPanel'], p['MC_Roof'], p['MC_Floor']
    SEAT, BRASS, LAMP, TAIL, CYAN = p['MC_Seat'], p['MC_Brass'], p['MC_LampWarm'], p['MC_LampRed'], p['MC_LampCyan']
    WOODD, RUST, KNOB = p['MC_WoodDark'], p['MC_Rust'], p['MC_Knob']

    # ---- 底架 / 地板（地板顶面 = y 0.32，对应场景碰撞体 94.35）----
    K.box(STEEL, (0, 0.22, 0), (2.70, 0.20, 9.90))
    K.box(FLOOR, (0, 0.29, 0), (2.50, 0.06, 9.90))
    K.box(DARK, (0, 0.16, 0), (2.74, 0.08, 9.94))

    # ---- 侧墙：下带(蓝灰钢板) + 上带 + 窗间立柱(带竖槽车侧板)，窗户是真实开口 ----
    for s in (-1, 1):
        x = 1.30 * s
        K.box(BODY, (x, 1.00, 0), (0.10, 1.36, 10.0))
        K.box(BODYB, (x, 2.62, 0), (0.10, 0.26, 10.0))
        for zc in (0.0, -2.2, 2.2):
            K.box(TRAIN, (x, 2.085, zc), (0.10, 0.81, 0.40))
        for zc in (-4.7, 4.7):
            K.box(TRAIN, (x, 2.085, zc), (0.10, 0.81, 0.60))
        for zc in (-3.3, -1.1, 1.1, 3.3):
            K.box(GLASS, (x, 2.085, zc), (0.03, 0.81, 1.50))
            K.box(RUBBER, (x, 1.705, zc), (0.14, 0.05, 1.58))
            K.box(RUBBER, (x, 2.465, zc), (0.14, 0.05, 1.58))
            K.box(RUBBER, (x, 2.085, zc - 0.775), (0.14, 0.81, 0.05))
            K.box(RUBBER, (x, 2.085, zc + 0.775), (0.14, 0.81, 0.05))
        # 涂装：青色霓虹灯带 + 细黄线 + 板缝 + 锈斑
        K.box(CYAN, (s * 1.362, 1.66, 0), (0.02, 0.035, 9.9))
        K.box(p['MC_Yellow'], (s * 1.362, 1.54, 0), (0.016, 0.035, 9.9))
        for zc in (-4, -2, 0, 2, 4):
            K.box(RUBBER, (s * 1.356, 1.00, zc), (0.012, 1.30, 0.025))
        K.box(RUST, (s * 1.358, 0.56, -1.6), (0.014, 0.30, 0.9))
        K.box(RUST, (s * 1.358, 0.50, 1.6), (0.014, 0.24, 0.7))
        # 车身广告海报（图集里的站台广告牌，微发光保证暗处可读）
        K.quad(p['MC_AdA'], (s * 1.362, 1.12, -3.3), (1.42, 0.74), rot=(0, 90 * s, 0))
        K.quad(p['MC_AdT'], (s * 1.362, 1.12, 0.0), (1.42, 0.74), rot=(0, 90 * s, 0))
        K.quad(p['MC_AdB'], (s * 1.362, 1.12, 3.3), (1.42, 0.74), rot=(0, 90 * s, 0))

    # ---- 拱顶（闭合截面：外拱 + 内拱，拉伸 10.1m）+ 车顶设备 ----
    roof = [(-1.42, 2.74), (-1.00, 3.06), (-0.45, 3.20), (0.45, 3.20), (1.00, 3.06), (1.42, 2.74),
            (1.30, 2.72), (0.95, 2.98), (0.42, 3.10), (-0.42, 3.10), (-0.95, 2.98), (-1.30, 2.72)]
    K.prism(ROOF, roof, 'XY', t0=-5.05, t1=5.05)
    K.box(STEEL2, (0, 3.33, -1.2), (1.30, 0.26, 2.00), bevel=0.02)
    for zc in (-1.75, -0.65):
        K.cyl(STEEL, (0, 3.465, zc), 0.34, 0.02, seg=14)
    K.box(STEEL, (0, 3.28, 2.2), (0.90, 0.16, 0.70), bevel=0.015)
    K.box(STEEL, (0, 3.28, 3.6), (0.90, 0.16, 0.70), bevel=0.015)
    K.cyl(STEEL2, (0.5, 3.55, 4.2), 0.015, 0.50, seg=6)

    # ---- 车尾端（北）：光板端墙 + 舷窗 + 双尾灯 + 防撞梁 ----
    # （2026-12-16 总监反馈“怎么有两个门”：北端原来贴了一扇封死的钢门 + 红色 EXIT 牌，
    #   远看像第二扇门，已删；车厢只保留南端那一扇能开的端门。）
    K.box(DARK, (0, 1.535, 5.03), (2.70, 2.43, 0.08))
    for s in (-1, 1):                                                   # 两条竖向压筋，读作“焊死的端墙”而不是门
        K.box(STEEL2, (s * 0.62, 1.535, 5.075), (0.06, 2.30, 0.03), bevel=0.006)
    K.box(STEEL2, (0, 1.535, 5.075), (2.56, 0.06, 0.03), bevel=0.006)   # 中间一道横筋
    K.cyl(STEEL, (0, 2.02, 5.13), 0.20, 0.02, seg=14, axis='Z')
    K.cyl(GLASS, (0, 2.02, 5.145), 0.17, 0.02, seg=14, axis='Z')
    for s in (-1, 1):
        K.cyl(STEEL, (s * 0.98, 2.30, 5.09), 0.12, 0.08, seg=12, axis='Z')
        K.cyl(TAIL, (s * 0.98, 2.30, 5.135), 0.085, 0.02, seg=12, axis='Z')
    K.box(STEEL, (0, 0.45, 5.12), (2.20, 0.18, 0.12), bevel=0.01)

    # ---- 门端（南）：两侧封板 + 门楣 + 门框饰边 + 临时踏板 ----
    for s in (-1, 1):
        K.box(BODY, (s * 1.15, 1.535, -5.03), (0.40, 2.43, 0.08))
        K.box(STEEL, (s * 0.99, 1.43, -5.07), (0.08, 2.26, 0.14), bevel=0.008)
    K.box(BODYB, (0, 2.61, -5.03), (1.90, 0.28, 0.08))
    K.box(STEEL, (0, 2.51, -5.07), (2.06, 0.08, 0.14), bevel=0.008)
    for s in (-1, 1):                                   # 门端灯带分成左右两段，不横穿门洞
        K.box(CYAN, (s * 1.15, 1.66, -5.078), (0.40, 0.035, 0.016))
    K.box(STEEL, (0, 0.26, -5.0), (1.90, 0.12, 0.10))
    K.box(WOODD, (0, 0.08, -5.40), (1.90, 0.16, 0.70), bevel=0.01)

    # ---- 车内：长椅 / 立杆 / 吊环横杆 / 顶灯 ----
    for s in (-1, 1):
        zc, L = (-1.5, 3.6) if s < 0 else (-1.2, 4.2)
        K.box(STEEL, (s * 0.82, 0.70, zc), (0.50, 0.06, L))
        n = 4 if s < 0 else 5
        z0 = zc - L / 2.0
        for i in range(n):
            K.box(SEAT, (s * 0.82, 0.75, z0 + 0.45 + i * 0.9), (0.50, 0.06, 0.82), bevel=0.015)
        K.box(SEAT, (s * 1.13, 1.02, zc), (0.06, 0.56, L), rot=(0, 0, -8 * s))
        for zz in (zc - L / 2.0 + 0.2, zc, zc + L / 2.0 - 0.2):
            K.box(STEEL, (s * 0.82, 0.50, zz), (0.44, 0.34, 0.06))
        for zz in (-3.6, 1.2):
            K.cyl(BRASS, (s * 0.55, 1.52, zz), 0.025, 2.40, seg=8)
        K.cyl(BRASS, (s * 0.55, 2.45, -1.15), 0.020, 7.3, seg=8, axis='Z')    # 止于门端墙内侧，不探出门洞
        for zz in (-4.6, -2.9, -1.2, 0.5, 2.2, 3.6):
            K.cyl(BRASS, (s * 0.55, 2.60, zz), 0.012, 0.30, seg=6)
    for zz in (-2.4, 2.4):
        K.box(STEEL, (0, 3.03, zz), (0.40, 0.05, 1.70))
        K.box(LAMP, (0, 2.99, zz), (0.32, 0.04, 1.60))

    # ---- 货箱（战利品）：图集木箱贴图，位置对齐场景里的碰撞体 ----
    def crate(cx, cy, cz, size, yaw, mat):
        K.push((cx, cy, cz), (0, yaw, 0))
        K.box(mat, (0, 0, 0), (size, size, size))
        h = size / 2.0
        for dx in (-1, 1):
            for dz in (-1, 1):
                K.box(WOODD, (dx * (h - 0.03), 0, dz * (h - 0.03)), (0.06, size + 0.012, 0.06))
        K.pop()

    crate(-0.605, 0.725, 3.405, 0.75, 8, p['MC_Crate'])
    crate(0.595, 0.595, 1.805, 0.55, -14, p['MC_CrateB'])

    # ---- 轨道 / 枕木（只在车体外侧可见）+ 门口脱轨轮对 ----
    for s in (-1, 1):
        K.box(RUST, (s * 0.7175, 0.085, -1.0), (0.07, 0.07, 15.0))
    for i in range(13):
        K.box(WOODD, (0, 0.035, -8.0 + i * 1.15), (2.00, 0.07, 0.24))
    K.push((2.05, 0.14, -5.5), (70, 20, 0))
    for dx in (-0.5, 0.5):
        K.cyl(STEEL2, (dx, 0, 0), 0.40, 0.08, seg=16, axis='X')
    K.cyl(RUST, (0, 0, 0), 0.06, 1.00, seg=8, axis='X')
    K.pop()

    # ---- 端门门板：独立节点，原点在铰链轴（场景里挂在 端门_铰链 下）----
    D = Kit('MetroCarriage', node='DoorLeaf', origin=(-0.95, 1.42, -5.0))
    D.box(p['MC_DoorFace'], (0.94, -0.025, 0), (1.88, 2.15, 0.06), bevel=0.008)
    D.box(STEEL, (0.94, -0.955, 0), (1.88, 0.30, 0.07))
    D.box(p['MC_Hazard'], (0.94, -0.76, 0), (1.88, 0.14, 0.072))
    for yy in (-0.42, -0.02, 0.38):
        D.box(STEEL2, (0.94, yy, 0), (1.62, 0.035, 0.072))
    D.box(STEEL, (0.94, 0.60, 0), (0.62, 0.62, 0.072))
    D.box(GLASS, (0.94, 0.60, 0), (0.52, 0.52, 0.078))
    D.quad(p['MC_Tri'], (0.30, 0.62, 0.034), (0.34, 0.22))
    D.cyl(BRASS, (1.70, -0.10, 0.055), 0.018, 0.14, seg=8, axis='Z')
    D.cyl(BRASS, (1.70, -0.22, 0.12), 0.020, 0.34, seg=8)
    for yy in (-0.85, 0.0, 0.85):
        D.cyl(STEEL, (0.02, yy, 0), 0.03, 0.16, seg=8)

    root = make_root('MetroCarriage', col)
    objs = K.finish(col, root) + D.finish(col, root)
    return root, objs


def build_station(col):
    """工业应急电池补给终端。原点 = 地面中心，正面朝 +Z；屏幕为独立节点 StatusScreen。"""
    p = palette()
    K = Kit('MetroChargeStation')
    STEEL, STEEL2, RUBBER, AMBER = p['MC_Steel'], p['MC_SteelMid'], p['MC_Rubber'], p['MC_LampAmber']
    FACE, VENT = p['MC_SteelFace'], p['MC_VentFace']
    # 警示条底座 + 主柱身（图集钢板）+ 涂装带 + 百叶门 + 门缝 + 螺栓 + 维修图标
    K.box(p['MC_Hazard'], (0, 0.06, 0), (0.70, 0.12, 0.56), bevel=0.008)
    K.box(FACE, (0, 0.74, -0.02), (0.62, 1.24, 0.50), bevel=0.015)
    K.box(p['MC_Yellow'], (0, 1.22, 0.234), (0.62, 0.06, 0.012))
    K.box(VENT, (0, 0.46, 0.236), (0.44, 0.26, 0.012))
    K.box(RUBBER, (0, 0.86, 0.234), (0.012, 0.60, 0.012))
    for (x, y) in ((-0.27, 0.16), (0.27, 0.16), (-0.27, 1.32), (0.27, 1.32)):
        K.cyl(STEEL2, (x, y, 0.238), 0.016, 0.012, seg=6, axis='Z')
    K.quad(p['MC_Tool'], (0, 1.05, 0.236), (0.46, 0.33))
    # 斜面控制头 + 屏幕边框 + 顶灯
    K.box(FACE, (0, 1.47, -0.06), (0.66, 0.26, 0.52), bevel=0.02)
    K.box(STEEL2, (0, 1.50, 0.145), (0.44, 0.24, 0.05), rot=(-25, 0, 0))
    K.cyl(STEEL, (0.21, 1.615, -0.06), 0.075, 0.03, seg=10)
    K.cyl(AMBER, (0.21, 1.655, -0.06), 0.055, 0.05, seg=10)
    # 左侧电缆卷盘 + 缆线 + 右侧插头座
    K.cyl(STEEL2, (-0.335, 0.86, -0.05), 0.15, 0.03, seg=14, axis='X')
    K.cyl(STEEL, (-0.345, 0.86, -0.05), 0.045, 0.09, seg=10, axis='X')
    for k in range(3):
        x = -0.40 + k * 0.03
        pts = [(x, 0.86 + 0.105 * math.cos(a), -0.05 + 0.105 * math.sin(a))
               for a in [i * math.pi / 8.0 for i in range(17)]]
        K.cable(RUBBER, pts, 0.014, seg=6)
    K.cable(RUBBER, [(-0.40, 0.86, 0.06), (-0.30, 0.70, 0.20), (-0.10, 0.55, 0.30),
                     (0.14, 0.52, 0.29), (0.25, 0.58, 0.26)], 0.014, seg=6)
    K.cyl(STEEL2, (0.26, 0.62, 0.24), 0.05, 0.10, seg=10)
    K.cyl(RUBBER, (0.26, 0.70, 0.24), 0.032, 0.12, seg=8)
    K.cyl(STEEL2, (0.26, 0.775, 0.24), 0.012, 0.05, seg=6)

    S = Kit('MetroChargeStation', node='StatusScreen', origin=(0, 1.50, 0.172))
    S.box(p['MC_Screen'], (0, 0, 0), (0.36, 0.17, 0.02), rot=(-25, 0, 0))

    root = make_root('MetroChargeStation', col)
    objs = K.finish(col, root) + S.finish(col, root)
    return root, objs


def build(do_export):
    r1, o1 = build_carriage(collection('MC_Carriage'))
    r2, o2 = build_station(collection('MC_ChargeStation'))
    out = ['carriage tris=%d objs=%d' % (tris(o1), len(o1)),
           'station tris=%d objs=%d' % (tris(o2), len(o2))]
    if do_export:
        unpark([r1, r2])
        out.append('export %s %d bytes' % export([r1] + o1, 'metro_carriage.glb', EXPORT_DIR))
        out.append('export %s %d bytes' % export([r2] + o2, 'metro_charge_station.glb', EXPORT_DIR))
    else:
        r2.location = (6.5, 0.0, 0.0)
    return out, [r1, r2]
