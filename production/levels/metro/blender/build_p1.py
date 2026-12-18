# -*- coding: utf-8 -*-
"""P1 模型：检修平台+钢梯 / 主配电柜 / 接线端子(三色线) / 主电闸 / 上层副闸 / 异常软盘。
坐标 = Unity 世界轴向，+Z 为「玩家来路 / 设备正面」。材质取自场景图集。"""
import math
from metro_kit import Kit, Mat, collection, make_root, tris, export, palette, unpark

EXPORT_DIR = r'E:\Github\FYP\Assets\Art\Props\MetroCustom'


def _flight(K, mats, sx, z_far, base, n, rise, tread, width):
    """一段实心踏步梯（沿 Z 方向）：最低一级在 +Z（z_far 是它的外沿），往 -Z 一级级升到 base + n*rise。
    mats = (STEEL, BODY, YEL, STEEL2)。侧梁 / 扶手在两侧 x = sx ± (width/2 + 0.02)。"""
    STEEL, BODY, YEL, STEEL2 = mats
    run = n * tread
    drop = n * rise
    for i in range(1, n + 1):
        zc = z_far - (i - 0.5) * tread
        top = base + i * rise
        K.box(STEEL, (sx, (top + base) / 2.0, zc), (width, top - base, tread))
        K.box(BODY, (sx, top - 0.006, zc), (width - 0.02, 0.012, tread - 0.01))
        K.box(YEL, (sx, top + 0.004, zc + tread / 2.0 - 0.015), (width, 0.012, 0.03))
    length = math.sqrt(run * run + drop * drop)
    ang = math.degrees(math.atan2(drop, run))
    for s in (-1, 1):
        xx = sx + s * (width / 2.0 + 0.02)
        K.box(STEEL2, (xx, base + drop / 2.0 - 0.04, z_far - run / 2.0), (0.05, 0.22, length + 0.10), rot=(ang, 0, 0))
        K.cyl(YEL, (xx, base + 0.50, z_far - 0.03), 0.025, 1.00, seg=8)
        K.tube(YEL, (xx, base + 1.00, z_far), (xx, base + drop + 1.00, z_far - run), 0.022, seg=8)
        K.tube(YEL, (xx, base + 0.55, z_far), (xx, base + drop + 0.55, z_far - run), 0.022, seg=8)


def build_platform(col, floor=-1.95, mound=-1.06):
    """原点 = 平台顶面中心 (x -45.8, y 95.98, z 31.5)。
    2026-12-16 实测修正：原先放在东南角的陡梯，所在的轨排便道被原生碎石的两处悬檐挡死（z≈34 / z≈39）；
    真正能走到平台的是西侧——安全岛 → 碎石堆顶（y 94.92）→ 北沿短梯 → 台面。
    所以钢梯改到北沿（从碎石堆顶上 5 级到台面，梯中心 x -0.3），另加独立节点 MoundStair
    （从安全岛地面上 4 级到碎石堆顶；节点原点 = 梯脚中心，世界 (x -47.0, y 94.03, z 39.1)）。"""
    p = palette()
    K = Kit('MetroServicePlatform')
    STEEL, STEEL2, YEL, RUST, BODY = p['MC_Steel'], p['MC_SteelMid'], p['MC_Yellow'], p['MC_Rust'], p['MC_BodyPanel']
    # 台面：框架 + 花纹板 + 格栅条（顶面与碰撞体 95.98 齐平）
    K.box(STEEL, (0, -0.10, 0), (3.40, 0.16, 3.20))
    K.box(BODY, (0, -0.016, 0), (3.36, 0.016, 3.16))
    for i in range(21):
        K.box(STEEL2, (0, -0.008, -1.5 + i * 0.15), (3.30, 0.016, 0.05))
    # 踢脚挡板（警示黄）：北沿给钢梯留口（梯中心 x -0.3，宽 1.0）
    K.box(YEL, (-1.685, 0.05, 0), (0.03, 0.10, 3.20))
    K.box(YEL, (1.685, 0.05, 0), (0.03, 0.10, 3.20))
    K.box(YEL, (0, 0.05, -1.585), (3.40, 0.10, 0.03))
    K.box(YEL, (-1.24, 0.05, 1.585), (0.88, 0.10, 0.03))
    K.box(YEL, (0.94, 0.05, 1.585), (1.48, 0.10, 0.03))
    # 护栏：立柱 + 上下两道横杆（北沿给钢梯留口）
    posts = [(-1.68, z) for z in (-1.58, 0.0, 1.58)] + [(1.68, z) for z in (-1.58, 0.0, 1.58)] \
        + [(0.0, -1.58)] + [(x, 1.58) for x in (-0.8, 0.2)]
    for (x, z) in posts:
        K.cyl(YEL, (x, 0.50, z), 0.025, 1.00, seg=8)
        K.cyl(STEEL, (x, 0.01, z), 0.05, 0.02, seg=8)
    for h in (1.00, 0.55):
        K.cyl(YEL, (-1.68, h, 0), 0.022, 3.16, seg=8, axis='Z')
        K.cyl(YEL, (1.68, h, 0), 0.022, 3.16, seg=8, axis='Z')
        K.cyl(YEL, (0, h, -1.58), 0.022, 3.36, seg=8, axis='X')
        K.cyl(YEL, (-1.24, h, 1.58), 0.022, 0.88, seg=8, axis='X')
        K.cyl(YEL, (0.94, h, 1.58), 0.022, 1.48, seg=8, axis='X')
    # 支腿 + 脚板 + 交叉撑（北腿藏在碎石堆里，照常落到地面）
    ground = floor
    leg_h = -0.18 - ground
    for sx in (-1, 1):
        for sz in (-1, 1):
            K.box(STEEL, (sx * 1.45, ground + leg_h / 2.0, sz * 1.35), (0.12, leg_h, 0.12))
            K.box(STEEL2, (sx * 1.45, ground + 0.02, sz * 1.35), (0.26, 0.04, 0.26))
    for (a, b) in (((-1.45, ground + 0.10, -1.35), (-1.45, -0.35, 1.35)), ((-1.45, ground + 0.10, 1.35), (-1.45, -0.35, -1.35)),
                   ((-1.45, ground + 0.10, -1.35), (1.45, -0.35, -1.35)), ((1.45, ground + 0.10, -1.35), (-1.45, -0.35, -1.35))):
        K.tube(RUST, a, b, 0.02, seg=6)
    mats = (STEEL, BODY, YEL, STEEL2)
    # 北沿钢梯：从碎石堆顶 mound 上 5 级（每级 0.212m）到台面
    _flight(K, mats, -0.3, 1.60 + 5 * 0.26, mound, 5, -mound / 5.0, 0.26, 1.00)
    # 碎石堆短梯（独立节点）：从安全岛地面 floor 上 4 级到碎石堆顶 mound
    M = Kit('MetroServicePlatform', node='MoundStair', origin=(-1.2, floor, 7.6))
    _flight(M, mats, 0.0, 2.0 * 0.28, 0.0, 4, (mound - floor) / 4.0, 0.28, 1.00)
    root = make_root('MetroServicePlatform', col)
    return root, K.finish(col, root) + M.finish(col, root)


def build_cabinet(col):
    """主配电柜。原点 = 柜体正面底边中点 (x -46.4, y 95.98, z 30.70)，正面朝 +Z。"""
    p = palette()
    K = Kit('MetroBreakerCabinet')
    STEEL, STEEL2, VENT, RUBBER, BRASS, RUST, BODY = (p['MC_Steel'], p['MC_SteelMid'], p['MC_VentFace'],
        p['MC_Rubber'], p['MC_Brass'], p['MC_Rust'], p['MC_BodyPanelB'])
    K.box(STEEL, (0, 0.04, -0.36), (1.50, 0.08, 0.78))                       # 底座
    K.box(BODY, (0, 0.85, -0.36), (1.44, 1.54, 0.72), bevel=0.015)          # 柜体
    for s in (-1, 1):                                                        # 双开门（图集通风板）
        K.box(VENT, (s * 0.355, 0.86, 0.012), (0.68, 1.42, 0.025))
        for yy in (0.22, 0.86, 1.50):
            K.cyl(STEEL2, (s * 0.705, yy, 0.02), 0.022, 0.12, seg=6)
        K.box(BRASS, (s * 0.07, 0.92, 0.04), (0.05, 0.18, 0.03))
    K.quad(p['MC_Tri'], (-0.355, 1.36, 0.027), (0.40, 0.26))                 # 左门：警示三角
    K.quad(p['MC_Logo'], (0.355, 1.02, 0.027), (0.50, 0.61))                 # 右门：站内橙色标牌
    K.quad(p['MC_Tool'], (-0.355, 0.62, 0.027), (0.50, 0.36))                # 左门：维修图标
    K.box(STEEL, (0, 1.70, -0.30), (1.20, 0.16, 0.40), bevel=0.01)           # 顶部电缆箱
    for x in (-0.38, 0.0, 0.38):
        K.cyl(RUST, (x, 1.82, -0.30), 0.04, 0.10, seg=8)
    K.cyl(STEEL2, (-0.66, 0.86, 0.03), 0.03, 1.52, seg=8)                    # 侧面穿线管
    for yy in (0.30, 0.86, 1.42):
        K.box(STEEL, (-0.66, yy, 0.03), (0.09, 0.03, 0.09))
    for x in (-0.40, 0.0, 0.40):                                              # 三路电缆接头
        K.box(STEEL2, (x, 0.42, 0.02), (0.12, 0.12, 0.06), bevel=0.006)
    root = make_root('MetroBreakerCabinet', col)
    return root, K.finish(col, root)


def build_cable(col):
    """接线端子（每根线一个实例，缆色由 Unity 侧换材质区分红/黄/蓝）。
    原点 = 线端子顶心 (x, y 96.75, z 31.15)，正面朝 +Z，缆线向后(-Z)接入柜体。"""
    p = palette()
    K = Kit('MetroCableTerminal')
    STEEL, BRASS, CER, CABLE = p['MC_Steel'], p['MC_Brass'], p['MC_Ceramic'], p['MC_Cable']
    K.box(p['MC_SteelFace'], (0, -0.745, 0), (0.22, 0.07, 0.22), bevel=0.006)
    K.lathe(CER, [(0.05, -0.71), (0.062, -0.66), (0.046, -0.60), (0.066, -0.545), (0.046, -0.49),
                  (0.066, -0.435), (0.046, -0.38), (0.040, -0.34), (0.040, -0.06), (0.052, -0.03),
                  (0.052, 0.01), (0.0, 0.05)], seg=10)
    K.cyl(CABLE, (0, -0.16, 0), 0.047, 0.09, seg=10)
    K.cyl(BRASS, (0, 0.085, 0), 0.018, 0.09, seg=8)
    K.box(STEEL, (0, -0.37, -0.42), (0.10, 0.08, 0.08), bevel=0.005)
    K.cable(CABLE, [(0, 0.10, 0), (0, 0.20, -0.06), (0, 0.19, -0.20), (0, 0.02, -0.33),
                    (0, -0.22, -0.40), (0, -0.35, -0.43)], 0.018, seg=8)
    L = Kit('MetroCableTerminal', node='WireLed', origin=(0, -0.745, 0.112))
    L.box(p['MC_LampAmber'], (0, 0, 0), (0.07, 0.035, 0.012))
    root = make_root('MetroCableTerminal', col)
    return root, K.finish(col, root) + L.finish(col, root)


def build_main_breaker(col):
    """主电闸。原点 = 场景宿主 电闸 的中心 (x -45.2, y 96.65, z 31.10)，正面朝 +Z（玩家在北侧）。"""
    p = palette()
    K = Kit('MetroMainBreaker')
    STEEL, STEEL2, FACE, VENT, YEL, RUBBER, BRASS, HAZ = (p['MC_Steel'], p['MC_SteelMid'], p['MC_SteelFace'],
        p['MC_VentFace'], p['MC_Yellow'], p['MC_Rubber'], p['MC_Brass'], p['MC_Hazard'])
    K.box(STEEL, (0, -0.645, 0), (0.44, 0.05, 0.34), bevel=0.006)
    K.box(STEEL, (0, -0.41, 0), (0.26, 0.44, 0.20), bevel=0.008)
    K.box(HAZ, (0, -0.41, 0.103), (0.22, 0.30, 0.008))
    K.box(FACE, (0, 0.0, -0.02), (0.34, 0.46, 0.16), bevel=0.01)
    K.box(VENT, (0, 0.0, 0.07), (0.30, 0.42, 0.02))
    K.box(STEEL, (0, 0.12, 0.10), (0.14, 0.16, 0.06))
    K.box(p['MC_Cream'], (0.10, 0.17, 0.082), (0.04, 0.04, 0.006))
    K.box(p['MC_Cream'], (0.10, 0.03, 0.082), (0.04, 0.012, 0.006))
    V = Kit('MetroMainBreaker', node='Lever', origin=(0, 0.10, 0.13))
    V.cyl(STEEL2, (0, 0.02, 0), 0.03, 0.04, seg=8)
    V.cyl(BRASS, (0, 0.13, 0), 0.016, 0.20, seg=8)
    V.sphere(p['MC_Knob'], (0, 0.245, 0), 0.034, seg=10)
    root = make_root('MetroMainBreaker', col)
    return root, K.finish(col, root) + V.finish(col, root)


def build_sub_breaker(col):
    """上层副闸。原点 = 宿主 上层副闸 的中心 (x -6.4, y 109.8, z 160.2)，正面朝 +Z（对着万用台）。"""
    p = palette()
    K = Kit('MetroSubBreaker')
    STEEL, STEEL2, BODY, RUBBER, BRASS, COPPER, CER, HAZ = (p['MC_Steel'], p['MC_SteelMid'], p['MC_SteelFace'],
        p['MC_Rubber'], p['MC_Brass'], p['MC_Copper'], p['MC_Ceramic'], p['MC_Hazard'])
    K.box(STEEL, (0, -0.92, 0), (0.46, 0.06, 0.40), bevel=0.006)
    K.box(STEEL, (0, -0.55, 0), (0.30, 0.68, 0.26), bevel=0.008)
    K.box(HAZ, (0, -0.55, 0.134), (0.26, 0.22, 0.006))
    K.box(BODY, (0, 0.22, -0.03), (0.64, 0.84, 0.40), bevel=0.012)
    K.box(STEEL, (0, 0.67, -0.03), (0.70, 0.06, 0.46), bevel=0.008)
    K.box(STEEL, (0, 0.34, 0.155), (0.50, 0.44, 0.04))                      # 正面闸刀室（凹板）
    K.box(STEEL2, (0, 0.34, 0.178), (0.54, 0.48, 0.012))                     # 凹板边框
    K.box(STEEL, (0, 0.34, 0.182), (0.50, 0.44, 0.008))
    for s in (-1, 1):
        K.box(CER, (s * 0.17, 0.46, 0.215), (0.10, 0.10, 0.07), bevel=0.006)  # 陶瓷接线座
        K.box(COPPER, (s * 0.17, 0.55, 0.215), (0.05, 0.10, 0.012))
    K.box(RUBBER, (0, 0.20, 0.187), (0.40, 0.012, 0.004))                    # 闸刀导槽
    K.box(STEEL2, (-0.17, 0.26, 0.25), (0.08, 0.08, 0.16))                   # 拉杆支座
    K.quad(p['MC_Oicon'], (0.17, 0.0, 0.176), (0.18, 0.19))                  # 正面橙色站内图标
    K.quad(p['MC_Tri'], (-0.17, 0.0, 0.176), (0.20, 0.13))
    for (x, y) in ((-0.28, -0.12), (0.28, -0.12), (-0.28, 0.58), (0.28, 0.58)):
        K.cyl(STEEL2, (x, y, 0.176), 0.016, 0.012, seg=6, axis='Z')
    V = Kit('MetroSubBreaker', node='Lever', origin=(-0.17, 0.26, 0.335))
    V.cyl(STEEL2, (0, 0.02, 0), 0.032, 0.05, seg=8)
    V.cyl(BRASS, (0, 0.11, 0), 0.018, 0.18, seg=8)
    V.sphere(p['MC_Knob'], (0, 0.225, 0), 0.040, seg=10)
    G = Kit('MetroSubBreaker', node='Led', origin=(-0.20, 0.02, 0.176))
    G.box(p['MC_LampAmber'], (0, 0, 0), (0.08, 0.04, 0.012))
    root = make_root('MetroSubBreaker', col)
    return root, K.finish(col, root) + V.finish(col, root) + G.finish(col, root)


def build_floppy(col):
    """异常软盘。原点 = 盘体底面中心，标签朝上(+Y)。"""
    p = palette()
    K = Kit('MetroFloppy')
    K.box(p['MC_FloppyBody'], (0, 0.015, 0), (0.30, 0.03, 0.30), bevel=0.004)
    K.box(p['MC_SteelMid'], (-0.03, 0.032, 0.078), (0.11, 0.006, 0.046), bevel=0.002)
    K.cyl(p['MC_Cream'], (0, 0.033, 0), 0.055, 0.008, seg=14)
    K.cyl(p['MC_Rubber'], (0, 0.036, 0), 0.020, 0.004, seg=10)
    K.box(p['MC_Cream'], (0, 0.032, -0.07), (0.20, 0.006, 0.12))
    for zz in (-0.09, -0.05):
        K.box(p['MC_Rubber'], (0, 0.036, zz), (0.14, 0.003, 0.012))
    K.box(p['MC_FloppyGlow'], (0, 0.036, -0.118), (0.20, 0.004, 0.012))
    K.box(p['MC_Rubber'], (0.12, 0.032, -0.13), (0.02, 0.006, 0.02))
    root = make_root('MetroFloppy', col)
    return root, K.finish(col, root)


def build(do_export):
    out, roots, objs = [], [], []
    for name, fn, f in (('MC_Platform', build_platform, 'metro_service_platform.glb'),
                        ('MC_Cabinet', build_cabinet, 'metro_breaker_cabinet.glb'),
                        ('MC_Cable', build_cable, 'metro_cable_terminal.glb'),
                        ('MC_MainBreaker', build_main_breaker, 'metro_main_breaker.glb'),
                        ('MC_SubBreaker', build_sub_breaker, 'metro_sub_breaker.glb'),
                        ('MC_Floppy', build_floppy, 'metro_floppy.glb')):
        r, o = fn(collection(name))
        out.append('%s tris=%d objs=%d' % (name, tris(o), len(o)))
        roots.append(r)
        objs.append((o, f))
    if do_export:
        unpark(roots)
        for r, (o, f) in zip(roots, objs):
            out.append('export %s %d bytes' % export([r] + o, f, EXPORT_DIR))
    return out, roots
