# -*- coding: utf-8 -*-
"""P4 模型：上层值班室里的立式街机（「LINE SNAKE」）。只做柜子，不含游戏逻辑。
原点 = 落地中心，正面朝 +Z（Unity 里按朝向摆）。屏幕是独立节点 Screen（运行时用 MaterialPropertyBlock 换画面）。
柜子高 1.76m、宽 0.70m、深 0.80m（含控制台外凸）。材质全部来自场景图集（metro_kit.palette()）。"""
import math
from metro_kit import Kit, collection, make_root, tris, export, palette, unpark

EXPORT_DIR = r'E:\Github\FYP\Assets\Art\Props\MetroCustom'

# 侧板轮廓（y, z）：经典立式机的剪影——后沿竖直，前面依次是踢面板、外凸的控制台、后仰的屏幕、灯箱
PROFILE = [
    (0.00, -0.40),   # 后下
    (0.00,  0.36),   # 前下
    (0.80,  0.36),   # 踢面板顶
    (0.80,  0.54),   # 控制台外凸的下沿
    (0.90,  0.54),   # 控制台前缘
    (0.94,  0.30),   # 控制台后沿（接屏幕）
    (1.50,  0.12),   # 屏幕上沿
    (1.58,  0.24),   # 灯箱下沿
    (1.76,  0.18),   # 灯箱上沿
    (1.76, -0.40),   # 后上
]
SCREEN_TILT = -math.degrees(math.atan2(0.18, 0.56))    # 屏幕后仰角（法线朝上前方）
MARQUEE_TILT = -math.degrees(math.atan2(0.06, 0.18))   # 灯箱仰角
DECK_TILT = math.degrees(math.atan2(0.04, 0.24))       # 控制台面朝玩家下倾


def build_arcade(col):
    p = palette()
    K = Kit('MetroArcade')
    STEEL, STEEL2, BODY, DARK = p['MC_Steel'], p['MC_SteelMid'], p['MC_BodyPanel'], p['MC_DarkPanel']
    RUB, BRASS, KNOB, YEL = p['MC_Rubber'], p['MC_Brass'], p['MC_Knob'], p['MC_Yellow']
    W = 0.63                      # 左右侧板之间的净宽

    # —— 侧板 ×2（轮廓拉伸）+ 侧面贴花 + 底部警示条 ——
    K.prism(STEEL2, PROFILE, 'YZ', t0=-0.35, t1=-0.315)
    K.prism(STEEL2, PROFILE, 'YZ', t0=0.315, t1=0.35)
    for s in (-1, 1):
        K.quad(p['MC_Logo'], (s * 0.352, 1.02, 0.02), (0.36, 0.44), rot=(0, s * 90, 0))
        K.quad(p['MC_Tri'], (s * 0.352, 0.52, 0.22), (0.16, 0.106), rot=(0, s * 90, 0))
        K.box(p['MC_Hazard'], (s * 0.352, 0.055, -0.02), (0.004, 0.05, 0.72), uv='planar')

    # —— 柜体：底 / 背 / 顶 / 踢面板 / 控制台 ——
    K.box(STEEL, (0, 0.045, -0.02), (W, 0.09, 0.74), bevel=0.006)                 # 底座
    K.box(DARK, (0, 0.88, -0.385), (W, 1.76, 0.03))                             # 背板
    K.box(p['MC_VentFace'], (0, 1.30, -0.402), (0.30, 0.26, 0.012))             # 背部散热窗
    K.box(STEEL, (0, 1.745, -0.11), (W, 0.03, 0.58))                            # 顶板
    K.box(BODY, (0, 0.40, 0.345), (W, 0.80, 0.03))                              # 踢面板（蓝灰钢板）
    K.box(p['MC_Hazard'], (0, 0.05, 0.362), (W - 0.04, 0.05, 0.004), uv='planar')  # 踢面板底部警示条
    K.box(STEEL, (0, 0.80, 0.45), (W, 0.03, 0.18))                              # 控制台下沿（外凸的底面）
    K.box(STEEL, (0, 0.915, 0.42), (W, 0.04, 0.25), rot=(DECK_TILT, 0, 0))      # 控制台面
    K.box(STEEL2, (0, 0.85, 0.535), (W, 0.10, 0.03), bevel=0.004)               # 控制台前缘

    # —— 投币门 ——
    K.box(p['MC_SteelFace'], (0, 0.42, 0.362), (0.30, 0.42, 0.012), bevel=0.004)
    for s in (-1, 1):
        K.box(BRASS, (s * 0.08, 0.52, 0.37), (0.014, 0.036, 0.008))
        K.box(RUB, (s * 0.08, 0.33, 0.37), (0.06, 0.075, 0.01))
        K.box(STEEL2, (s * 0.08, 0.33, 0.366), (0.075, 0.09, 0.008))
    K.cyl(BRASS, (0, 0.42, 0.37), 0.012, 0.012, seg=10, axis='Z')

    # —— 屏幕：黑边框 + 独立节点 Screen ——
    K.box(RUB, (0, 1.22, 0.205), (W, 0.59, 0.03), rot=(SCREEN_TILT, 0, 0))
    K.box(STEEL2, (0, 0.955, 0.30), (W, 0.03, 0.05), rot=(SCREEN_TILT, 0, 0))   # 屏幕下压条
    S = Kit('MetroArcade', node='Screen', origin=(0, 1.22, 0.205))
    S.quad(p['MC_ArcadeScreen'], (0, 0, 0.017), (0.44, 0.30), rot=(SCREEN_TILT, 0, 0))
    S.box(p['MC_Glass'], (0, 0.165, 0.085), (0.44, 0.012, 0.004), rot=(SCREEN_TILT, 0, 0))   # 屏幕上沿一条高光

    # —— 灯箱（marquee）：独立材质 MC_ArcadeMarquee（Unity 里换成生成的「LINE SNAKE」标题图）——
    K.box(STEEL, (0, 1.67, 0.21), (W, 0.19, 0.03), rot=(MARQUEE_TILT, 0, 0))
    K.quad(p['MC_ArcadeMarquee'], (0, 1.67, 0.228), (0.57, 0.15), rot=(MARQUEE_TILT, 0, 0))

    # —— 控制台：两个摇杆 + 每边三个按钮 ——
    def on_deck(z):
        """控制台面上某 z 处的 y（台面从后 0.95 前倾到前 0.91）。"""
        return 0.935 + (0.42 - z) * math.tan(math.radians(DECK_TILT))

    for s in (-1, 1):
        x = s * 0.15
        y = on_deck(0.44)
        K.cyl(RUB, (x, y, 0.44), 0.032, 0.006, seg=12)                          # 防尘垫
        K.cyl(BRASS, (x, y + 0.028, 0.446), 0.008, 0.056, seg=8, rot=(12, 0, 0))  # 杆
        K.sphere(KNOB if s < 0 else p['MC_LampCyan'], (x, y + 0.058, 0.452), 0.022, seg=10)
        caps = (KNOB, YEL, p['MC_LampCyan'] if s < 0 else KNOB)
        for k in range(3):
            bx = x + (k - 1) * 0.052
            bz = 0.375 + (0.012 if k == 1 else 0.0)
            by = on_deck(bz)
            K.cyl(RUB, (bx, by, bz), 0.017, 0.006, seg=10, rot=(DECK_TILT, 0, 0))
            K.cyl(caps[k], (bx, by + 0.006, bz), 0.012, 0.008, seg=10, rot=(DECK_TILT, 0, 0))

    # —— 电源线 ——
    K.cable(RUB, [(0.20, 0.22, -0.40), (0.22, 0.10, -0.46), (0.25, 0.012, -0.60), (0.30, 0.012, -0.80)], 0.012, seg=6)

    root = make_root('MetroArcade', col)
    return root, K.finish(col, root) + S.finish(col, root)


def build(do_export):
    out, roots, objs = [], [], []
    for name, fn, f in (('MC_Arcade', build_arcade, 'metro_arcade_cabinet.glb'),):
        r, o = fn(collection(name))
        out.append('%s tris=%d objs=%d' % (name, tris(o), len(o)))
        roots.append(r)
        objs.append((o, f))
    if do_export:
        unpark(roots)
        for r, (o, f) in zip(roots, objs):
            out.append('export %s %d bytes' % export([r] + o, f, EXPORT_DIR))
    return out, roots
