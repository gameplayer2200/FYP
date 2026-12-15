# -*- coding: utf-8 -*-
"""P2 模型：信号灯柱式防爆铁笼灯 / 轨道暗影剪影 / 站内导视灯箱（EXIT 牌 + 立柱式方向箭头牌）。
隧道净高约 17m，吊挂够不到顶，所以灯和牌都做成「从地面立起来的」灯柱 / 牌柱。"""
import math
from metro_kit import Kit, collection, make_root, tris, export, palette, unpark

EXPORT_DIR = r'E:\Github\FYP\Assets\Art\Props\MetroCustom'


def build_cage_lamp(col, mast=5.47):
    """信号灯柱。原点 = 灯泡中心（场景里挂 异常/对面的灯 的位置，世界 y 99.5）；
    灯柱向下 mast 米立到地面（94.03）。Bulb 为独立节点（UnreachableLightAnomaly.glowRenderer）。"""
    p = palette()
    K = Kit('MetroCageLamp')
    STEEL, STEEL2, BRASS, TEAL, YEL = p['MC_Steel'], p['MC_SteelMid'], p['MC_Brass'], p['MC_TealPaint'], p['MC_Yellow']
    B = Kit('MetroCageLamp', node='Bulb', origin=(0, 0, 0))
    B.lathe(p['MC_Bulb'], [(0, -0.15), (0.07, -0.115), (0.105, -0.04), (0.10, 0.05), (0.065, 0.115),
                           (0.035, 0.15), (0, 0.165)], seg=10)
    K.cyl(BRASS, (0, 0.205, 0), 0.045, 0.10, seg=10)
    K.cyl(STEEL2, (0, 0.275, 0), 0.060, 0.05, seg=10, r2=0.03)
    K.cyl(TEAL, (0, 0.345, 0), 0.270, 0.11, seg=14, r2=0.07)                 # 灯罩（下宽上窄）
    K.cyl(STEEL2, (0, 0.415, 0), 0.03, 0.04, seg=8)
    # 灯柱：从灯罩下方一直立到地面
    K.cyl(STEEL2, (0, 0.295, 0), 0.085, 0.05, seg=10)                       # 灯罩下的柱头法兰
    K.cyl(STEEL, (0, (0.27 - mast) / 2.0, 0), 0.045, 0.27 + mast, seg=8)
    K.cyl(STEEL2, (0, -mast + 0.09, 0), 0.090, 0.18, seg=8)                  # 柱脚
    K.box(STEEL, (0, -mast + 0.015, 0), (0.44, 0.03, 0.44), bevel=0.006)     # 底板
    for k in range(3):                                                        # 三根斜撑
        a = k * 2.0 * math.pi / 3.0
        K.tube(STEEL2, (0.19 * math.cos(a), -mast + 0.03, 0.19 * math.sin(a)),
               (0.05 * math.cos(a), -mast + 0.85, 0.05 * math.sin(a)), 0.016, seg=6)
    K.cyl(YEL, (0, -mast + 1.25, 0), 0.052, 0.30, seg=8)                     # 警示色环
    K.cyl(YEL, (0, -mast + 3.4, 0), 0.052, 0.12, seg=8)
    # 防爆笼：上下两圈 + 6 根带鼓肚的竖筋
    ring_t = [(0.17 * math.cos(a), 0.17, 0.17 * math.sin(a)) for a in [i * math.pi / 8.0 for i in range(17)]]
    ring_b = [(0.10 * math.cos(a), -0.22, 0.10 * math.sin(a)) for a in [i * math.pi / 8.0 for i in range(17)]]
    K.cable(STEEL2, ring_t, 0.008, seg=5, closed=False, joints=False)
    K.cable(STEEL2, ring_b, 0.008, seg=5, closed=False, joints=False)
    for k in range(6):
        a = k * math.pi / 3.0
        ca, sa = math.cos(a), math.sin(a)
        K.cable(STEEL2, [(0.17 * ca, 0.17, 0.17 * sa), (0.19 * ca, -0.03, 0.19 * sa), (0.10 * ca, -0.22, 0.10 * sa)],
                0.008, seg=5)
    K.cyl(STEEL, (0, -0.235, 0), 0.05, 0.02, seg=10)
    root = make_root('MetroCageLamp', col)
    return root, K.finish(col, root) + B.finish(col, root)


def build_shadow(col):
    """轨道暗影剪影。原点 = 脚底中心，+Z 为正面；细长大衣 + 帽檐 + 过长的手臂，纯剪影。"""
    p = palette()
    K = Kit('MetroShadow')
    S = p['MC_Shadow']
    K.lathe(S, [(0.34, 0.03), (0.30, 0.45), (0.255, 0.95), (0.235, 1.30), (0.26, 1.55), (0.275, 1.78),
                (0.22, 1.88), (0.12, 1.94), (0.085, 1.97), (0, 1.97)], seg=12, sc=(1.35, 1.0, 0.78), hem_jitter=0.07)
    K.sphere(S, (0, 2.07, 0.01), 0.115, sc=(1.0, 1.18, 1.02))
    K.cyl(S, (0, 2.165, 0.012), 0.215, 0.02, seg=14, rot=(6, 0, 0))
    K.cyl(S, (0, 2.25, 0.0), 0.125, 0.15, seg=12)
    K.cyl(S, (0, 2.33, 0.0), 0.130, 0.02, seg=12)
    for s in (-1, 1):
        K.tube(S, (s * 0.31, 1.74, 0.0), (s * 0.35, 1.12, 0.02), 0.058, seg=8)
        K.tube(S, (s * 0.35, 1.12, 0.02), (s * 0.365, 0.52, 0.07), 0.046, seg=8)
        K.sphere(S, (s * 0.365, 0.48, 0.075), 0.05, seg=8)
    root = make_root('MetroShadow', col)
    return root, K.finish(col, root)


def _lightbox(p, origin, kind, post_h=0.0):
    """一个灯箱节点。kind: 'exit' | 'chevR' | 'chevL'；post_h>0 = 立柱式（原点在地面）。"""
    STEEL, STEEL2, WHITE = p['MC_Steel'], p['MC_SteelMid'], p['MC_Bulb']
    name = {'exit': 'ExitBox', 'chevR': 'ChevPostR', 'chevL': 'ChevPostL'}[kind]
    K = Kit('MetroSign', node=name, origin=origin)
    cy = 0.0 if post_h <= 0 else post_h + 0.27
    if kind == 'exit':
        w, h = 1.02, 0.48
        K.box(STEEL, (0, cy, 0), (w, h, 0.10), bevel=0.012)
        K.quad(p['MC_ExitG'], (0, cy, 0.052), (0.94, 0.44))
        K.quad(p['MC_ExitG'], (0, cy, -0.052), (0.94, 0.44), rot=(0, 180, 0))
    else:
        w, h = 1.22, 0.40
        K.box(STEEL, (0, cy, 0), (w, h, 0.10), bevel=0.012)
        K.quad(p['MC_CyanFace'], (0.14, cy, 0.052), (0.90, 0.32))
        K.quad(p['MC_CyanFace'], (0.14, cy, -0.052), (0.90, 0.32), rot=(0, 180, 0))
        K.quad(p['MC_Logo'], (-0.45, cy, 0.052), (0.22, 0.27))
        K.quad(p['MC_Logo'], (-0.45, cy, -0.052), (0.22, 0.27), rot=(0, 180, 0))
        chev = [(0, 0.11), (0.06, 0.11), (0.16, 0), (0.06, -0.11), (0, -0.11), (0.10, 0)]
        if kind == 'chevL':
            chev = [(-a, b) for (a, b) in chev]
        for x0 in (-0.16, 0.06, 0.28):
            K.prism(WHITE, [(a + x0, b) for (a, b) in chev], 'XY', t0=0.052, t1=0.064, c=(0, cy, 0))
    if post_h > 0:
        K.cyl(STEEL2, (0, post_h / 2.0, 0), 0.035, post_h, seg=8)
        K.box(STEEL, (0, 0.015, 0), (0.34, 0.03, 0.34), bevel=0.006)
        K.cyl(STEEL, (0, 0.06, 0), 0.075, 0.12, seg=8)
        K.cyl(STEEL2, (0, post_h - 0.02, 0), 0.055, 0.05, seg=8)
    return K


def build_sign(col):
    """站内导视灯箱。ExitBox 原点 = 灯箱中心（挂在归途门上方）；
    ChevPostR / ChevPostL 原点 = 立柱地面，牌面朝 +Z，箭头分别指向本地 +X / -X（Unity 里按朝向选左右版）。"""
    p = palette()
    E = _lightbox(p, (0, 0, 0), 'exit')
    R = _lightbox(p, (3.0, 0, 0), 'chevR', post_h=2.05)
    L = _lightbox(p, (6.0, 0, 0), 'chevL', post_h=2.05)
    root = make_root('MetroSign', col)
    return root, E.finish(col, root) + R.finish(col, root) + L.finish(col, root)


def build(do_export):
    out, roots, objs = [], [], []
    for name, fn, f in (('MC_CageLamp', build_cage_lamp, 'metro_cage_lamp.glb'),
                        ('MC_Shadow', build_shadow, 'metro_shadow_figure.glb'),
                        ('MC_Sign', build_sign, 'metro_sign.glb')):
        r, o = fn(collection(name))
        out.append('%s tris=%d objs=%d' % (name, tris(o), len(o)))
        roots.append(r)
        objs.append((o, f))
    if do_export:
        unpark(roots)
        for r, (o, f) in zip(roots, objs):
            out.append('export %s %d bytes' % export([r] + o, f, EXPORT_DIR))
    return out, roots
