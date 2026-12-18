# -*- coding: utf-8 -*-
"""P3 模型（v2「轨道规则三段式」）：过轨板（带坡道的小平台）/ 平铺橡胶地垫 / 高压警示牌 / 站钟。
全部沿用场景图集材质（MC_*），原点与朝向按 Unity 里的摆放需要定。
注意：隧道里的钢轨顶面比道床高 0.37m，所以跨轨的板子必须是带坡道的小平台，平垫只能铺在道床上。"""
import math
from metro_kit import Kit, collection, make_root, tris, export, palette, unpark

EXPORT_DIR = r'E:\Github\FYP\Assets\Art\Props\MetroCustom'


def build_crossing_plate(col):
    """过轨板（带坡道的小平台）。原点 = 贴地中心，+X 是跨轨方向（宽 1.6m，台面盖住钢轨），
    +Z 长 2.8m（Unity 里只沿 Z 缩放）。台面高 0.44m，两侧各 0.5m 长的黄黑坡道（约 41°，玩家能走上去）。"""
    p = palette()
    K = Kit('MetroCrossingPlate')
    RUB, YEL, HAZ, STEEL = p['MC_Rubber'], p['MC_Yellow'], p['MC_Hazard'], p['MC_SteelMid']
    W, L, H, R, T = 1.6, 2.8, 0.44, 0.5, 0.06
    K.box(STEEL, (0, (H - T) / 2.0, 0), (W - 2 * R, H - T, L - 0.12), bevel=0.006)  # 钢骨架台体
    K.box(RUB, (0, H - T / 2.0, 0), (W - 2 * R + 0.04, T, L - 0.04), bevel=0.008)    # 橡胶台面
    for z in (-1, 1):                                                                # 台面两端的黄色包边
        K.box(YEL, (0, H + 0.004, z * (L / 2 - 0.08)), (W - 2 * R, 0.008, 0.10))
    for i in range(9):                                                               # 防滑横棱
        z = -L / 2 + 0.45 + i * (L - 0.9) / 8.0
        K.box(YEL, (0, H + 0.006, z), (W - 2 * R - 0.12, 0.012, 0.035))
    ang = math.degrees(math.atan2(H, R))
    Lr = math.sqrt(H * H + R * R)
    for s in (-1, 1):
        # 黄黑坡面：从台面边缘下到地面
        K.box(HAZ, (s * (W / 2 - R / 2), H / 2.0, 0), (Lr, 0.04, L - 0.12), rot=(0, 0, -s * ang), uv='planar')
        # 坡道下面的实体楔子（两侧面是三角）
        wedge = [(W / 2 - R, 0.0), (W / 2, 0.0), (W / 2 - R, H - 0.02)]
        if s < 0:
            wedge = [(-x, y) for (x, y) in wedge]
        K.prism(STEEL, wedge, 'XY', t0=-(L - 0.12) / 2.0, t1=(L - 0.12) / 2.0)
        for z in (-1, 1):                                                            # 坡道两侧的黄色护缘
            K.box(YEL, (s * (W / 2 - R / 2), H / 2.0 + 0.03, z * (L / 2 - 0.05)), (Lr, 0.06, 0.06), rot=(0, 0, -s * ang))
    for sz in (-1, 1):                                                               # 台面四角的压边钢块
        for sx in (-1, 1):
            K.box(STEEL, (sx * (W / 2 - R - 0.06), H + 0.004, sz * (L / 2 - 0.10)), (0.12, 0.008, 0.12), bevel=0.003)
    root = make_root('MetroCrossingPlate', col)
    return root, K.finish(col, root)


def build_rubber_mat(col):
    """平铺橡胶地垫（不跨轨，铺在轨排里的道床上）。原点 = 贴地中心，+X 宽 1.6m、+Z 长 2.8m，厚 0.06m。"""
    p = palette()
    K = Kit('MetroRubberMat')
    RUB, YEL, HAZ, STEEL = p['MC_Rubber'], p['MC_Yellow'], p['MC_Hazard'], p['MC_SteelMid']
    W, L, T = 1.6, 2.8, 0.06
    K.box(RUB, (0, T * 0.5, 0), (W - 0.16, T, L - 0.16), bevel=0.008)            # 橡胶面
    for z in (-1, 1):                                                            # 黄色包边
        K.box(YEL, (0, T * 0.5, z * (L / 2 - 0.04)), (W, T, 0.08))
    for x in (-1, 1):
        K.box(YEL, (x * (W / 2 - 0.04), T * 0.5, 0), (0.08, T, L))
    K.box(HAZ, (0, T + 0.002, -L / 2 + 0.26), (W - 0.2, 0.004, 0.22), uv='planar')  # 两端黄黑警示条
    K.box(HAZ, (0, T + 0.002, L / 2 - 0.26), (W - 0.2, 0.004, 0.22), uv='planar')
    for i in range(9):                                                           # 防滑横棱
        z = -L / 2 + 0.55 + i * (L - 1.1) / 8.0
        K.box(YEL, (0, T + 0.004, z), (W - 0.36, 0.008, 0.035))
    for sx in (-1, 1):                                                           # 四角压边钢块
        for sz in (-1, 1):
            K.box(STEEL, (sx * (W / 2 - 0.10), T * 0.5 + 0.004, sz * (L / 2 - 0.10)), (0.14, T + 0.008, 0.14), bevel=0.004)
    root = make_root('MetroRubberMat', col)
    return root, K.finish(col, root)


def build_rail_sign(col):
    """高压警示牌。原点 = 立柱地面，牌面朝 +Z，高约 1.75m。黄底 + 警示三角 + 斜纹带，双面。"""
    p = palette()
    K = Kit('MetroRailSign')
    STEEL, STEEL2, TRI, HAZ, YEL = p['MC_Steel'], p['MC_SteelMid'], p['MC_Tri'], p['MC_Hazard'], p['MC_Yellow']
    H = 1.75
    K.cyl(STEEL2, (0, H / 2, 0), 0.035, H, seg=8)
    K.box(STEEL, (0, 0.015, 0), (0.34, 0.03, 0.34), bevel=0.006)
    K.cyl(STEEL, (0, 0.06, 0), 0.075, 0.12, seg=8)
    cy = H - 0.27
    K.box(STEEL, (0, cy, -0.006), (0.64, 0.64, 0.03), bevel=0.008)               # 背板
    for s in (1, -1):
        zf = s * 0.011
        K.quad(YEL, (0, cy, zf), (0.60, 0.60))                                   # 黄底
        K.quad(TRI, (0, cy + 0.09, zf + s * 0.002), (0.40, 0.264))               # 警示三角
        K.quad(HAZ, (0, cy - 0.20, zf + s * 0.002), (0.50, 0.07))                # 斜纹带
    K.cyl(STEEL2, (0, H - 0.02, 0), 0.055, 0.05, seg=8)
    root = make_root('MetroRailSign', col)
    return root, K.finish(col, root)


def build_clock(col):
    """站钟（双面各一块）：原点 = 钟体中心，牌面朝 +Z，上方带 3m 吊杆（穿进隧道顶棚）。
    左半是自建的指针钟面（奶白底 + 12 刻度，指针会走），右半是图集里的数码牌「11:55」（末班时刻，永远不变）。
    HourHand / MinuteHand 为独立节点：节点原点 = 指针钟面的中心 (x -0.17, y 0, z 0.05)，
    本地 +Y 指向 12 点（Unity 里绕节点本地 Z 转）。"""
    p = palette()
    K = Kit('MetroStationClock')
    STEEL, STEEL2, CLOCK = p['MC_Steel'], p['MC_SteelMid'], p['MC_Clock']
    CREAM, RUB = p['MC_Cream'], p['MC_Rubber']
    W, H, D = 0.72, 0.40, 0.10
    K.box(STEEL, (0, 0, 0), (W, H, D), bevel=0.010)                              # 外壳
    ax = -0.17                                                                   # 指针钟面中心
    K.box(CREAM, (ax, 0, D / 2 + 0.003), (0.34, 0.34, 0.006), bevel=0.004)       # 奶白钟面
    for k in range(12):                                                          # 12 刻度（竖着的小黑条，整点更长）
        a = math.radians(k * 30.0)
        rr = 0.135
        ln = 0.034 if k % 3 == 0 else 0.022
        K.box(RUB, (ax + rr * math.sin(a), rr * math.cos(a), D / 2 + 0.007), (0.012, ln, 0.004), rot=(0, 0, -k * 30.0))
    K.quad(CLOCK, (0.17, 0.0, D / 2 + 0.002), (0.30, 0.157))                     # 右半：数码牌「11:55」（图集瓦片，微发光）
    K.box(STEEL2, (0, H / 2 + 0.03, -0.02), (0.14, 0.06, 0.14))                  # 吊座
    K.cyl(STEEL2, (0, H / 2 + 1.55, -0.02), 0.03, 3.0, seg=8)                    # 吊杆
    Hh = Kit('MetroStationClock', node='HourHand', origin=(ax, 0.0, D / 2))
    Hh.box(RUB, (0, 0.045, 0.010), (0.028, 0.11, 0.008))
    Hh.cyl(p['MC_Brass'], (0, 0, 0.012), 0.022, 0.008, seg=10)
    Mh = Kit('MetroStationClock', node='MinuteHand', origin=(ax, 0.0, D / 2))
    Mh.box(RUB, (0, 0.065, 0.020), (0.02, 0.15, 0.008))
    Mh.cyl(p['MC_Brass'], (0, 0, 0.026), 0.014, 0.008, seg=10)
    root = make_root('MetroStationClock', col)
    return root, K.finish(col, root) + Hh.finish(col, root) + Mh.finish(col, root)


def build(do_export):
    out, roots, objs = [], [], []
    for name, fn, f in (('MC_Plate', build_crossing_plate, 'metro_crossing_plate.glb'),
                        ('MC_Mat', build_rubber_mat, 'metro_rubber_mat.glb'),
                        ('MC_RailSign', build_rail_sign, 'metro_rail_sign.glb'),
                        ('MC_Clock', build_clock, 'metro_station_clock.glb')):
        r, o = fn(collection(name))
        out.append('%s tris=%d objs=%d' % (name, tris(o), len(o)))
        roots.append(r)
        objs.append((o, f))
    if do_export:
        unpark(roots)
        for r, (o, f) in zip(roots, objs):
            out.append('export %s %d bytes' % export([r] + o, f, EXPORT_DIR))
    return out, roots
