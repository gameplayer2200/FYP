# -*- coding: utf-8 -*-
"""AFTERIMAGE-07 电子幽灵动画（基于 AFTERIMAGE07_GHOST_v15.blend）

不改动原始模型几何与材质；通过分层控制空物体（Rig）挂接全部部件，
按 design/art/afterimage07-spec.md 的 R1~R5 规则制作 192 帧 / 24fps 动画：

  001-024  IDLE_UNOBSERVED      远处 / 未被观测：悬浮、慢速扫描条、稀疏故障像素
  025-096  R1_OBSERVED_LIMP     被观测：一瘸一拐的迟滞拖步（右腿承重、左腿残芯拖地、向缺臂侧倾斜）
  097-108  R2_TELEPORT_BURST    玩家移开视线：像素炸散、≤0.15s 骤灭
  109-120  R2_REAPPEAR          玩家背后：先闪青紫双影再凝实
  121-168  R3_DRAIN             吸取中：残影错位加大、扫描噪点密集、低频抖动
  169-192  R4_R5_BANISH         穿门 / 读档：自下而上溶解成像素并彻底消失

用法（任意机器，via blender-operation skill）：
  python blender_client.py --file animate_afterimage07_ghost.py
"""
import bpy
import math
import os
import random
from mathutils import Vector, Matrix

DIR = r"C:\Users\xiaoming\Downloads\FYP\production\art\afterimage07"
SRC = os.path.join(DIR, "AFTERIMAGE07_GHOST_v15.blend")
OUT_BLEND = os.path.join(DIR, "AFTERIMAGE07_GHOST_v16_anim.blend")
OUT_GLB = os.path.join(DIR, "AFTERIMAGE07_GHOST_v16_anim.glb")

FPS = 24
END = 192
rnd = random.Random(7016)

# ---------------------------------------------------------------------------
# 0. 打开 v15 原型
# ---------------------------------------------------------------------------
bpy.ops.wm.open_mainfile(filepath=SRC)
sc = bpy.context.scene
sc.frame_start = 1
sc.frame_end = END
sc.render.fps = FPS
sc.frame_set(1)

# 清理旧标记 / 旧动画数据（可重复运行）
for m in list(sc.timeline_markers):
    sc.timeline_markers.remove(m)
old_rig = bpy.data.collections.get("ANOM_GHOST_RIG")
if old_rig:
    for o in list(old_rig.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(old_rig)

RIG = bpy.data.collections.new("ANOM_GHOST_RIG")
sc.collection.children.link(RIG)

def wbbox(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))

# ---------------------------------------------------------------------------
# 1. 部件归类（按命名 + 世界包围盒，不依赖对象原点——原型原点非关节位）
# ---------------------------------------------------------------------------
LEG_L = ('Hip_', 'Thigh_', 'Knee_', 'Shin_', 'Calf_', 'Ankle_', 'Foot_',
         'Toe_', 'Heel_', 'Sole_Tread_1_-1')
LEG_R = ('Hip_', 'Thigh_', 'Knee_', 'Shin_', 'Calf_', 'Ankle_', 'Foot_',
         'Toe_', 'Heel_', 'Sole_Tread_1_1')
ARM_L_UP = ('Pauldron_', 'Shoulder_', 'UpperArm_', 'UArm_')
ARM_L_LO = ('Elbow_', 'Forearm_', 'Wrist_', 'Palm_', 'Hand_', 'Winch_',
            'Finger_-1', 'Thumb_-1')
ARM_R_FL = ('Finger_1', 'Thumb_1', 'Scanner_', 'Hand_1', 'Hand_Light_1',
            'Palm_1', 'Wrist_Ball_1', 'Wrist_Ring_1', 'Forearm_Core_1',
            'Forearm_Cuff_1')

def is_left(name):
    return '_-1' in name or name.endswith('_-1')

def is_right(name):
    return ('_-1' not in name) and ('_1' in name or name.startswith('Scanner'))

def classify(o):
    n = o.name
    if n.startswith('ANOM_Glitch'):
        return 'GLITCH'
    if n.startswith('ANOM_LightBridge'):
        return 'BRIDGE'
    if n.startswith('ANOM_BH_'):
        return 'DISK'
    if n == 'ANOM_TearRing_ArmR':
        return 'ARM_R_FLOAT'
    if n == 'ANOM_TearRing_ArmL':
        return 'ARM_L_LOWER'
    if n == 'ANOM_TearRing_LegL':
        return 'LEG_L_LOWER'
    if n == 'ANOM_ScorchBand_LegR':
        return 'LEG_R_LOWER'
    if n.startswith(('Head_', 'Optic_')):
        return 'HEAD'
    if n.startswith('Pelvis_'):
        return 'BODY'
    if n.startswith(ARM_L_UP):
        return 'ARM_L_UPPER'
    if n.startswith(ARM_L_LO) or n.startswith(('Finger_-1', 'Thumb_-1')):
        return 'ARM_L_LOWER'
    if n.startswith(ARM_R_FL):
        return 'ARM_R_FLOAT'
    if n.startswith(LEG_L) and is_left(n):
        return 'LEG_L_UPPER' if n.startswith(('Hip_', 'Thigh_', 'Knee_')) else 'LEG_L_LOWER'
    if n.startswith(LEG_R) and is_right(n):
        return 'LEG_R_UPPER' if n.startswith(('Hip_', 'Thigh_', 'Knee_')) else 'LEG_R_LOWER'
    if n.startswith('Forearm_Armor_1'):
        return 'BODY'  # v15 遗留的断口碎甲，不随悬空右前臂飞走
    return 'BODY'

# ---------------------------------------------------------------------------
# 2. 关节枢轴与层级（解剖位置，来自 v15 世界包围盒统计）
# ---------------------------------------------------------------------------
PIVOTS = {
    'ROOT':        Vector((0.0, 0.0, 0.0)),
    'BODY':        Vector((-0.02, 0.0, 1.05)),
    'HEAD':        Vector((0.04, 0.0, 1.72)),
    'DISK':        Vector((0.0, 0.0, 1.405)),
    'BRIDGE':      Vector((0.30, -0.05, 1.20)),
    'ARM_L_UPPER': Vector((-0.36, 0.0, 1.45)),
    'ARM_L_LOWER': Vector((-0.33, -0.01, 1.16)),
    'ARM_R_FLOAT': Vector((0.65, -0.14, 0.95)),
    'LEG_L_UPPER': Vector((-0.19, 0.0, 0.80)),
    'LEG_L_LOWER': Vector((-0.30, 0.0, 0.38)),
    'LEG_R_UPPER': Vector((0.18, 0.0, 0.80)),
    'LEG_R_LOWER': Vector((0.26, 0.0, 0.37)),
    'GLITCH':      Vector((0.0, 0.0, 0.0)),
}
PARENT = {
    'ROOT': None, 'BODY': 'ROOT', 'HEAD': 'BODY', 'DISK': 'BODY',
    'BRIDGE': 'BODY', 'ARM_L_UPPER': 'BODY', 'ARM_L_LOWER': 'ARM_L_UPPER',
    'ARM_R_FLOAT': 'BODY', 'LEG_L_UPPER': 'BODY', 'LEG_L_LOWER': 'LEG_L_UPPER',
    'LEG_R_UPPER': 'BODY', 'LEG_R_LOWER': 'LEG_R_UPPER', 'GLITCH': 'BODY',
}

# 关键：先采集全部静止世界矩阵，再挂接并显式写回 matrix_world，
# 避免 matrix_world 未刷新导致的「双重偏移 / 黑洞掉到脚下」问题。
CTRL = {}
ctrl_world = {}
for name, pivot in PIVOTS.items():
    e = bpy.data.objects.new("CTRL_" + name, None)
    e.empty_display_type = 'PLAIN_AXES'
    e.empty_display_size = 0.08
    e.location = pivot
    RIG.objects.link(e)
    CTRL[name] = e
bpy.context.view_layer.update()
ctrl_world = {k: v.matrix_world.copy() for k, v in CTRL.items()}

def parent_keep_world(obj, parent, world_mat):
    obj.parent = parent
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.matrix_world = world_mat

# 按层级深度依次挂接控制器（父级先落位）
def joint_depth(n):
    d = 0
    while PARENT.get(n):
        n = PARENT[n]
        d += 1
    return d

for name in sorted(PIVOTS, key=joint_depth):
    par = PARENT.get(name)
    if par:
        parent_keep_world(CTRL[name], CTRL[par], ctrl_world[name])
        bpy.context.view_layer.update()

# 记录静止姿态的局部位置，所有动画位移都以此为基础
REST = {k: v.location.copy() for k, v in CTRL.items()}

# 双色残影的附加偏移控制（局部零位，叠加在 v15 固定偏移之上）
ECHO_CTRL = {}
for tag in ('CYAN', 'VIOLET'):
    for group in PIVOTS:
        if group == 'ROOT':
            continue
        e = bpy.data.objects.new(f"CTRL_ECHO_{tag}_{group}", None)
        e.empty_display_type = 'SPHERE'
        e.empty_display_size = 0.02
        e.location = (0.0, 0.0, 0.0)
        RIG.objects.link(e)
        e.parent = CTRL[group]
        e.matrix_parent_inverse = Matrix.Identity(4)
        ECHO_CTRL[(tag, group)] = e
bpy.context.view_layer.update()

# 挂接全部模型对象（保持静止世界变换完全不变）
model_world = {o.name: o.matrix_world.copy()
               for o in bpy.data.objects if o.type in ('MESH', 'CURVE') and o.name != '_StudioFloor'}
counts = {}
for o in list(bpy.data.objects):
    if o.type not in ('MESH', 'CURVE') or o.name == '_StudioFloor':
        continue
    if o.name.startswith('ECHO_CYAN_'):
        base = o.name[len('ECHO_CYAN_'):]
        group = classify(bpy.data.objects[base]) if base in bpy.data.objects else 'BODY'
        target = ECHO_CTRL[('CYAN', group)]
    elif o.name.startswith('ECHO_VIOLET_'):
        base = o.name[len('ECHO_VIOLET_'):]
        group = classify(bpy.data.objects[base]) if base in bpy.data.objects else 'BODY'
        target = ECHO_CTRL[('VIOLET', group)]
    else:
        group = classify(o)
        target = CTRL[group]
    parent_keep_world(o, target, model_world[o.name])
    counts[group] = counts.get(group, 0) + 1
bpy.context.view_layer.update()
print("RIG PARENT COUNTS", sorted(counts.items()), "total", sum(counts.values()))
# 静止校验：黑洞与头部应在 v15 原位
chk = bpy.data.objects['ANOM_BH_Horizon'].matrix_world.translation
hd = bpy.data.objects['Head_Shell'].matrix_world.translation
print("REST CHECK disk", tuple(round(v, 3) for v in chk), "head_ctrl",
      tuple(round(v, 3) for v in CTRL['HEAD'].matrix_world.translation), "head_shell",
      tuple(round(v, 3) for v in hd))

# ---------------------------------------------------------------------------
# 3. 关键帧工具
# ---------------------------------------------------------------------------
ALL_CTRL = list(CTRL.values()) + list(ECHO_CTRL.values())

def clear_anim():
    for e in ALL_CTRL:
        e.animation_data_clear()

def kf(e, f, loc=None, rot=None, scale=None):
    if loc is not None:
        e.location = loc
        e.keyframe_insert('location', frame=f)
    if rot is not None:
        e.rotation_euler = tuple(math.radians(a) for a in rot)
        e.keyframe_insert('rotation_euler', frame=f)
    if scale is not None:
        e.scale = scale
        e.keyframe_insert('scale', frame=f)

def set_const(objs, paths=('location',)):
    """Blender 4.4+/5.x 分层 Action 与旧 fcurves 双兼容，把指定通道设为 CONSTANT"""
    done = 0
    for e in objs:
        ad = e.animation_data
        if not ad or not ad.action:
            continue
        act = ad.action
        fcs = []
        if hasattr(act, 'fcurves') and len(act.fcurves) > 0:
            fcs = list(act.fcurves)
        else:
            for layer in getattr(act, 'layers', []):
                for strip in layer.strips:
                    for bag in getattr(strip, 'channelbags', []):
                        fcs.extend(bag.fcurves)
        for fc in fcs:
            if any(fc.data_path == p for p in paths):
                for k in fc.keyframe_points:
                    k.interpolation = 'CONSTANT'
                done += 1
    return done

def rest_loc(name, dx=0.0, dy=0.0, dz=0.0):
    r = REST[name]
    return Vector((r.x + dx, r.y + dy, r.z + dz))

def set_echo(tag, f, group, dx=0.0, dy=0.0, dz=0.0, scale=None):
    e = ECHO_CTRL[(tag, group)]
    kf(e, f, loc=(dx, dy, dz), scale=scale)

def set_all_echo(f, scale=None, jitter=0.0):
    for (tag, group), e in ECHO_CTRL.items():
        kf(e, f, loc=(rnd.uniform(-jitter, jitter), rnd.uniform(-jitter, jitter),
                      rnd.uniform(-jitter, jitter)), scale=scale)

# 获取故障像素/扫描条对象
BARS = [bpy.data.objects[n] for n in ('ANOM_GlitchBars_C', 'ANOM_GlitchBars_V', 'ANOM_GlitchBars_W')]
PIXELS = [bpy.data.objects[n] for n in ('ANOM_GlitchPixels_C', 'ANOM_GlitchPixels_V', 'ANOM_GlitchPixels_W')]
DISK_OBJS = [bpy.data.objects[n] for n in ('ANOM_BH_Horizon', 'ANOM_BH_IrregularDisk')]

# ---------------------------------------------------------------------------
# 4. 分段动作编写
# ---------------------------------------------------------------------------
clear_anim()

# 初始化：所有控制器在 f=1 写入静止态，保证各段之间无缝
for name, e in CTRL.items():
    kf(e, 1, loc=REST[name], rot=(0, 0, 0), scale=(1, 1, 1))
for (tag, group), e in ECHO_CTRL.items():
    kf(e, 1, loc=(0, 0, 0), scale=(1, 1, 1))
for o in BARS + PIXELS + DISK_OBJS:
    o.location = (0, 0, 0)
    o.rotation_euler = (0, 0, 0)
    o.scale = (1, 1, 1)
    o.keyframe_insert('location', frame=1)
    o.keyframe_insert('rotation_euler', frame=1)
    o.keyframe_insert('scale', frame=1)

# ---------- 1) IDLE_UNOBSERVED (1-24)：悬浮 + 缓慢扫描 ----------
for f in (1, 8, 16, 24):
    bob = 0.014 * math.sin(2 * math.pi * (f - 1) / 24.0)
    kf(CTRL['ROOT'], f, loc=rest_loc('ROOT', dz=bob), rot=(0, 0, 1.2 * math.sin(2 * math.pi * (f-1)/24.0)))
    kf(CTRL['BODY'], f, rot=(1.5, 2.0, 0.0))  # 向缺臂侧微倾
    kf(CTRL['HEAD'], f, rot=(0.0, 0.0, 2.5 * math.sin(2 * math.pi * (f-1)/24.0)))
    kf(CTRL['ARM_R_FLOAT'], f, loc=rest_loc('ARM_R_FLOAT', dz=0.010 * math.sin(2*math.pi*(f-1)/24.0 + 0.8)),
       rot=(0, 0, 2.0 * math.sin(2*math.pi*(f-1)/24.0 + 0.8)))
    kf(CTRL['DISK'], f, rot=(0, 0, 18.0 * (f - 1) / 24.0))
    set_all_echo(f, jitter=0.002)
# 慢速扫过的扫描条
for f in range(1, 25, 4):
    for i, o in enumerate(BARS):
        o.location = (0.018 * math.sin(0.35 * f + i * 1.7), 0.0, 0.0)
        o.keyframe_insert('location', frame=f)
    for i, o in enumerate(PIXELS):
        o.scale = (1.0, 1.0, 0.85 + 0.25 * (0.5 + 0.5 * math.sin(0.9 * f + i)))
        o.keyframe_insert('scale', frame=f)

# ---------- 2) R1_OBSERVED_LIMP (25-96)：3 个 24 帧慢步循环 ----------
# 右腿承重、右腿推地 → 左腿残芯拖地；身体向缺臂侧（+X）倾斜；独眼始终对准玩家
CYCLE = 24
for c in range(3):
    f0 = 25 + c * CYCLE
    for k in range(5):
        f = f0 + k * (CYCLE // 4)
        p = k / 4.0                      # 0..1 步态相位
        a = 2 * math.pi * p
        # 每循环缓慢前挪 0.12 m（原地演示兼可见位移；引擎可只取循环段）
        kf(CTRL['ROOT'], f,
           loc=rest_loc('ROOT', dy=-0.12 * (c + p),
                        dz=0.016 * math.sin(a) - 0.008),
           rot=(0, 0, 2.0 * math.sin(a)))
        # 向缺臂侧倾斜 + 前倾，拖步时上下颠簸
        kf(CTRL['BODY'], f,
           rot=(5.0 + 2.5 * math.sin(a), 7.0 + 1.8 * math.sin(a + 0.5),
                3.0 * math.sin(a)))
        # 独眼锁定前方，头部反向补偿身体倾斜 + 迟滞点头
        kf(CTRL['HEAD'], f,
           rot=(-4.0 - 2.0 * math.sin(a - 0.9), -5.0 + 1.5 * math.sin(a - 0.9),
                -2.5 * math.sin(a)))
        # 右腿：承重/推地（大幅摆动 + 屈膝）
        kf(CTRL['LEG_R_UPPER'], f, rot=(19.0 * math.cos(a), 0.0, 0.0))
        kf(CTRL['LEG_R_LOWER'], f, rot=(max(0.0, 24.0 * math.sin(a)), 0.0, 0.0))
        # 左腿：残芯拖地（小幅摆动 + 外八拖曳）
        kf(CTRL['LEG_L_UPPER'], f, rot=(7.0 * math.cos(a + 0.3), 0.0, 4.0))
        kf(CTRL['LEG_L_LOWER'], f, rot=(4.0 + 3.0 * math.sin(a), 0.0, 9.0 + 2.0 * math.cos(a)))
        # 左残臂反向摆动
        kf(CTRL['ARM_L_UPPER'], f, rot=(-11.0 * math.cos(a), 0.0, -3.0))
        kf(CTRL['ARM_L_LOWER'], f, rot=(12.0 + 10.0 * max(0.0, -math.cos(a)), 0.0, 0.0))
        # 悬空右前臂：惯性滞后 + 轻微漂浮
        kf(CTRL['ARM_R_FLOAT'], f,
           loc=rest_loc('ARM_R_FLOAT', dx=0.012 * math.sin(a - 1.0),
                        dz=0.022 * math.sin(a - 0.7)),
           rot=(7.0 * math.sin(a - 0.8), 0.0, 10.0 * math.sin(a - 1.1)))
        kf(CTRL['BRIDGE'], f, rot=(0.0, 0.0, 3.0 * math.sin(a - 0.9)))
        # 吸积盘持续旋转
        kf(CTRL['DISK'], f, rot=(0.0, 0.0, 18.0 + 45.0 * (c + p)))
        # 残影错位随靠近略微增大
        amp = 0.006 + 0.014 * (c + p) / 3.0
        for tag, sgn in (('CYAN', 1.0), ('VIOLET', -1.0)):
            for group in ('BODY', 'HEAD', 'DISK', 'ARM_L_UPPER', 'ARM_L_LOWER',
                          'LEG_L_UPPER', 'LEG_L_LOWER', 'LEG_R_UPPER', 'LEG_R_LOWER', 'ARM_R_FLOAT'):
                set_echo(tag, f, group,
                         dx=sgn * amp * (0.9 + 0.2 * math.sin(a + 1.1)),
                         dy=amp * 0.7 * math.cos(a + 0.4),
                         dz=sgn * amp * 0.5 * math.sin(a + 0.8))
        # 故障像素与扫描条
        for i, o in enumerate(BARS):
            o.location = (rnd.uniform(-0.035, 0.035), 0.0, 0.0)
            o.keyframe_insert('location', frame=f)
        for i, o in enumerate(PIXELS):
            o.scale = (1.0, 1.0, rnd.uniform(0.75, 1.30))
            o.keyframe_insert('scale', frame=f)

# ---------- 3) R2_TELEPORT_BURST (97-108)：像素炸散 + ≤0.15s 骤灭 ----------
# 注意：ROOT 保持 scale=1，仅缩放各部位，避免整体放大导致镜头前冲；
# 97-100（4 帧 ≈ 0.167s）炸散，101 本体骤灭，102 像素与残影骤灭。
BODY_PARTS = [n for n in PIVOTS if n not in ('ROOT', 'GLITCH')]
for f, bs, es, gs, ox, oz in (
        (97, 1.00, 1.00, 1.15, 0.04, 0.02),
        (99, 1.04, 1.00, 1.55, 0.14, 0.09),
        (101, 0.001, 1.00, 1.45, 0.18, 0.12),
        (102, 0.001, 0.001, 0.001, 0.0, 0.0)):
    kf(CTRL['ROOT'], f, loc=REST['ROOT'], rot=(0, 0, 0), scale=(1, 1, 1))
    for name in BODY_PARTS:
        kf(CTRL[name], f, scale=(bs, bs, bs))
    kf(CTRL['GLITCH'], f, scale=(gs, gs, gs))
    set_all_echo(f, scale=(es, es, es), jitter=0.0 if f == 102 else 0.075)
    for o in BARS + PIXELS:
        o.scale = (1.0 + ox * 3.0, 1.0, 1.0 + oz * 3.0)
        o.location = (rnd.uniform(-ox, ox), 0.0, rnd.uniform(-oz, oz))
        o.keyframe_insert('scale', frame=f)
        o.keyframe_insert('location', frame=f)
kf(CTRL['ROOT'], 108, loc=REST['ROOT'], scale=(1, 1, 1))
set_all_echo(108, scale=(0.001, 0.001, 0.001))

# ---------- 4) R2_REAPPEAR (109-120)：先闪青紫双影再凝实 ----------
# 109：双影先出现（本体仍极小）；111：本体凝实；120：双影回落
for f, bs, es, jitter in ((109, 0.25, 1.00, 0.09), (111, 0.60, 1.00, 0.055),
                          (113, 1.00, 1.00, 0.025), (120, 1.00, 1.00, 0.006)):
    kf(CTRL['ROOT'], f, loc=REST['ROOT'], rot=(0, 0, 0), scale=(1, 1, 1))
    for name in BODY_PARTS:
        kf(CTRL[name], f, loc=REST[name], rot=(0, 0, 0), scale=(bs, bs, bs))
    kf(CTRL['GLITCH'], f, scale=(1.0, 1.0, 1.0))
    set_all_echo(f, scale=(es, es, es), jitter=jitter)
    for o in BARS + PIXELS:
        o.scale = (1.0, 1.0, 1.0)
        o.location = (rnd.uniform(-jitter, jitter), 0.0, 0.0)
        o.keyframe_insert('scale', frame=f)
        o.keyframe_insert('location', frame=f)

# ---------- 5) R3_DRAIN (121-168)：吸取中的持续压迫 ----------
for f in range(121, 169, 6):
    p = (f - 121) / 47.0
    a = 2 * math.pi * (f - 121) / 30.0
    kf(CTRL['ROOT'], f, loc=rest_loc('ROOT', dz=0.008 * math.sin(a)),
       rot=(0, 0, rnd.uniform(-0.8, 0.8)))
    kf(CTRL['BODY'], f, rot=(5.0, 8.0 + 1.5 * math.sin(a), rnd.uniform(-1.2, 1.2)))
    kf(CTRL['HEAD'], f, rot=(-4.0, -6.0, rnd.uniform(-1.0, 1.0)))  # 独眼死盯玩家
    kf(CTRL['ARM_R_FLOAT'], f,
       loc=rest_loc('ARM_R_FLOAT', dz=0.012 * math.sin(a - 0.6)),
       rot=(4.0 * math.sin(a - 0.6), 0.0, 5.0 * math.sin(a - 0.9)))
    kf(CTRL['DISK'], f, rot=(0, 0, 72.0 + 40.0 * p),
       scale=(1.0 + 0.05 * math.sin(a), 1.0 + 0.05 * math.sin(a), 1.0 + 0.05 * math.sin(a)))
    # 残影错位加大 + 高频故障
    amp = 0.022 + 0.010 * math.sin(a)
    for tag, sgn in (('CYAN', 1.0), ('VIOLET', -1.0)):
        for group in ('BODY', 'HEAD', 'DISK', 'ARM_L_UPPER', 'ARM_L_LOWER',
                      'LEG_L_UPPER', 'LEG_L_LOWER', 'LEG_R_UPPER', 'LEG_R_LOWER', 'ARM_R_FLOAT'):
            set_echo(tag, f, group, dx=sgn * amp, dy=amp * 0.6 * math.cos(a), dz=sgn * amp * 0.4)
    for o in BARS:
        o.location = (rnd.uniform(-0.07, 0.07), 0.0, 0.0)
        o.keyframe_insert('location', frame=f)
    for o in PIXELS:
        o.scale = (1.0, 1.0, rnd.uniform(0.65, 1.45))
        o.keyframe_insert('scale', frame=f)

# ---------- 6) R4_R5_BANISH (169-192)：自下而上溶解成像素 ----------
DISSOLVE = [
    (169, 177, ['LEG_L_LOWER', 'LEG_R_LOWER']),
    (173, 182, ['LEG_L_UPPER', 'LEG_R_UPPER']),
    (178, 187, ['ARM_L_LOWER', 'ARM_L_UPPER', 'ARM_R_FLOAT', 'BRIDGE']),
    (180, 189, ['BODY', 'HEAD']),
    (183, 191, ['DISK']),
]
for f0, f1, groups in DISSOLVE:
    for name in groups:
        kf(CTRL[name], f0, scale=(1.0, 1.0, 1.0))
        kf(CTRL[name], f1, scale=(0.001, 0.001, 0.001))
# 残影同步由下而上熄灭
for (tag, group), e in ECHO_CTRL.items():
    for f0, f1, groups in DISSOLVE:
        if group in groups:
            set_echo(tag, f0, group, scale=(1.0, 1.0, 1.0))
            set_echo(tag, f1, group, scale=(0.001, 0.001, 0.001))
# 像素向上飘散后归零
for f, sc_, dz in ((169, 1.0, 0.0), (178, 1.35, 0.16), (186, 1.15, 0.35), (192, 0.001, 0.45)):
    for o in BARS + PIXELS:
        o.scale = (sc_, sc_, sc_)
        o.location = (rnd.uniform(-0.12, 0.12), 0.0, dz)
        o.keyframe_insert('scale', frame=f)
        o.keyframe_insert('location', frame=f)
kf(CTRL['ROOT'], 192, loc=REST['ROOT'], rot=(0, 0, 0), scale=(1, 1, 1))

# 故障通道设为阶跃（CONSTANT），保留数字信号的硬切质感
print("CONSTANT fcurves", set_const(BARS + PIXELS, ('location', 'scale')))

# 时间轴标记
for f, name in ((1, 'IDLE_UNOBSERVED'), (25, 'R1_OBSERVED_LIMP'),
                (97, 'R2_TELEPORT_BURST'), (109, 'R2_REAPPEAR'),
                (121, 'R3_DRAIN'), (169, 'R4_R5_BANISH')):
    sc.timeline_markers.new(name, frame=f)

# 预览相机略拉远，容纳前移与像素炸散
cam = bpy.data.objects.get('_PreviewCam')
if cam:
    cam.location = (0.95, -3.85, 1.34)
    cam.rotation_euler = (Vector((-0.02, 0.0, 0.95)) - cam.location).to_track_quat('-Z', 'Y').to_euler()

# 还原 f=1 静止姿态，方便打开即看到原型
sc.frame_set(1)
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
print("SAVED", OUT_BLEND, os.path.getsize(OUT_BLEND))

# 导出带动画的 GLB（供引擎/预览使用）
# socket 模式下 bpy.context 可能缺 active_object，用完整窗口上下文 temp_override
w = bpy.context.window or bpy.context.window_manager.windows[0]
scr = w.screen
area = next((a for a in scr.areas if a.type == 'VIEW_3D'), None)
kw = {'window': w, 'screen': scr, 'scene': sc}
if area:
    kw.update({'area': area, 'region': next(r for r in area.regions if r.type == 'WINDOW')})
# 只导出幽灵本体 + 残影 + 故障 + 控制器，排除棚拍地面/灯/相机
studio = set(bpy.data.collections['_STUDIO_RIG'].objects)
for o in bpy.data.objects:
    o.select_set(o not in studio and o.name != '_StudioFloor')
with bpy.context.temp_override(**kw):
    bpy.ops.export_scene.gltf(
        filepath=OUT_GLB,
        export_format='GLB',
        use_selection=True,
        export_cameras=False,
        export_lights=False,
        export_animations=True,
        export_animation_mode='ACTIONS',
        export_frame_range=True,
        export_apply=False,
    )
print("EXPORTED", OUT_GLB, os.path.getsize(OUT_GLB))
