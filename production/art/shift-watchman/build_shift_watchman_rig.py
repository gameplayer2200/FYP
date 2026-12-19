"""发条更夫「倒班钟」绑定 + 动作生成 + FBX 导出脚本。
先执行 build_shift_watchman.py 生成零件，再按零件名做 100% 刚性权重绑定，
最后生成 Idle / Walk / Run / Attack1 四个动作并导出带骨骼动画的 FBX。
"""
import bpy, bmesh, math, os
from mathutils import Vector, Quaternion, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"C:\Users\xiaoming\Downloads\FYP\production\art\shift-watchman"
BUILD = os.path.join(HERE, "build_shift_watchman.py")
ROOT = r"C:\Users\xiaoming\Downloads\FYP"
BRANCH_DIR = os.path.join(ROOT, "production", "art", "shift-watchman")
ASSET_DIR = os.path.join(ROOT, "Assets", "Art", "Characters", "ShiftWatchman")
BLEND_PATH = os.path.join(BRANCH_DIR, "ShiftWatchman_LowPoly.blend")
FBX_PATH = os.path.join(ASSET_DIR, "ShiftWatchman_LowPoly.fbx")
os.makedirs(BRANCH_DIR, exist_ok=True)
os.makedirs(ASSET_DIR, exist_ok=True)

# ── 1. 重建全部零件 ──────────────────────────────────────────
exec(compile(open(BUILD, encoding="utf-8").read(), BUILD, "exec"), globals())
col = bpy.data.collections["ShiftWatchman"]
parts = list(col.objects)
print("REBUILT parts=", len(parts))

# 清理上一次运行可能残留的骨架 / 动作（同一 Blender 会话重复运行时不产生 .001 副本）
for o in list(bpy.data.objects):
    if o.name.startswith("ShiftWatchman_Rig") or o.name.startswith("ShiftWatchman_LowPoly") or o.name == "ShiftWatchmanLantern":
        bpy.data.objects.remove(o, do_unlink=True)
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)

# ── 2. 骨骼定义 ──────────────────────────────────────────────
HC = Vector((0.0, -0.015, 1.96))
KEY_DIR = Vector((0.0, 0.82, 0.57)).normalized()
KEY_BASE = Vector((0.0, 0.175, 1.42))
SL = Vector((0.348, 0.0, 1.528))
EL = Vector((0.505, -0.115, 1.275))
WL = Vector((0.560, -0.335, 1.060))
LAMP = Vector((WL.x, WL.y, WL.z - 0.325))
SR = Vector((-0.348, 0.0, 1.528))
ER = Vector((-0.505, -0.195, 1.300))
WR = Vector((-0.480, -0.495, 1.135))
HIP_L = Vector((0.158, 0.01, 0.94))
KNEE_L = Vector((0.225, -0.16, 0.555))
ANK_L = Vector((0.205, -0.10, 0.165))
HIP_R = Vector((-0.158, 0.01, 0.94))
KNEE_R = Vector((-0.225, 0.155, 0.56))
ANK_R = Vector((-0.205, 0.285, 0.165))

arm_data = bpy.data.armatures.new("ShiftWatchman_Rig")
arm_obj = bpy.data.objects.new("ShiftWatchman_Rig", arm_data)
col.objects.link(arm_obj)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='EDIT')

def add_bone(name, head, tail, parent=None):
    b = arm_data.edit_bones.new(name)
    b.head = Vector(head)
    b.tail = Vector(tail)
    if parent:
        b.parent = arm_data.edit_bones[parent]
        b.use_connect = False
    return b

add_bone("root", (0, 0, 0), (0, 0, 0.25))
add_bone("body", (0, 0.01, 0.94), (0, 0.01, 1.45), "root")
add_bone("head", (0, 0.01, 1.70), (0, 0.01, 2.18), "body")
add_bone("hand_hour", HC, HC + Vector((0, -0.14, 0)), "head")
add_bone("hand_min", HC, HC + Vector((0, -0.14, 0)), "head")
add_bone("key", KEY_BASE, KEY_BASE + KEY_DIR * 0.44, "body")
add_bone("arm_L_upper", SL, EL, "body")
add_bone("arm_L_fore", EL, WL, "arm_L_upper")
add_bone("lantern", WL, LAMP, "arm_L_fore")
add_bone("arm_R_upper", SR, ER, "body")
add_bone("arm_R_fore", ER, WR, "arm_R_upper")
add_bone("leg_L_upper", HIP_L, KNEE_L, "body")
add_bone("leg_L_lower", KNEE_L, ANK_L, "leg_L_upper")
add_bone("leg_L_foot", ANK_L, (ANK_L.x, ANK_L.y - 0.20, 0.08), "leg_L_lower")
add_bone("leg_R_upper", HIP_R, KNEE_R, "body")
add_bone("leg_R_lower", KNEE_R, ANK_R, "leg_R_upper")
add_bone("leg_R_foot", ANK_R, (ANK_R.x, ANK_R.y - 0.20, 0.08), "leg_R_lower")
bpy.ops.object.mode_set(mode='OBJECT')
for pb in arm_obj.pose.bones:
    pb.rotation_mode = 'QUATERNION'

# ── 3. 零件 → 骨骼 权重映射 ─────────────────────────────────
def bone_for(name):
    n = name
    if n.startswith("ClockHandHour"):
        return "hand_hour"
    if n.startswith("ClockHandMinute"):
        return "hand_min"
    if n.startswith("Key"):
        return "key"
    if n.startswith(("Clock", "Tick", "Bezel", "Bell", "BellHammer")):
        return "head"
    # 左臂
    if n.startswith(("ShoulderSocketL", "ShoulderRimL", "ShoulderBallL",
                     "ArmBoneUpperL", "ArmPistonUpperL", "ArmRingUpperL",
                     "ElbowL", "ElbowRingL", "ElbowBoltL")):
        return "arm_L_upper"
    if n.startswith(("ArmBoneForeL", "ArmPistonForeL", "ArmRingForeL", "WristL", "WristRingL")):
        return "arm_L_fore"
    if n.startswith("Lamp"):
        return "lantern"
    # 右臂
    if n.startswith(("ShoulderSocketR", "ShoulderRimR", "ShoulderBallR",
                     "ArmBoneUpperR", "ArmPistonUpperR", "ArmRingUpperR",
                     "ElbowR", "ElbowRingR", "ElbowBoltR")):
        return "arm_R_upper"
    if n.startswith(("ArmBoneForeR", "ArmPistonForeR", "ArmRingForeR", "WristR", "WristRingR", "Needle")):
        return "arm_R_fore"
    # 左腿
    if n.startswith(("ThighL", "ThighRingAL", "ThighRingBL", "ThighPistonL", "LegCableL")):
        return "leg_L_upper"
    if n.startswith(("KneeDiscL", "KneeCapOutL", "KneeRingL", "KneeBoltL",
                     "ShinL", "ShinRingAL", "ShinRingBL", "ShinPistonL", "AnkleL", "AnkleRingL")):
        return "leg_L_lower"
    if n.startswith(("ToeA_L", "ToeB_L", "ToeJoint_L", "Claw_L")):
        return "leg_L_foot"
    # 右腿
    if n.startswith(("ThighR", "ThighRingAR", "ThighRingBR", "ThighPistonR", "LegCableR")):
        return "leg_R_upper"
    if n.startswith(("KneeDiscR", "KneeCapOutR", "KneeRingR", "KneeBoltR",
                     "ShinR", "ShinRingAR", "ShinRingBR", "ShinPistonR", "AnkleR", "AnkleRingR")):
        return "leg_R_lower"
    if n.startswith(("ToeA_R", "ToeB_R", "ToeJoint_R", "Claw_R")):
        return "leg_R_foot"
    # 躯干 / 腰胯 / 管线 / 皮带 / 颈部与支架 / 线缆
    if n.startswith(("Hip", "Boiler", "Band", "Rivet", "Chest", "Gauge", "Oil", "Pipe", "Stack",
                     "Waist", "Belt", "Card", "Punch", "TimeCard", "Neck", "Yoke", "CableArm")):
        return "body"
    return None

unmatched = []
for o in parts:
    bone = bone_for(o.name)
    if bone is None:
        unmatched.append(o.name)
        bone = "body"
    vg = o.vertex_groups.new(name=bone)
    vg.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
print("UNMATCHED_PARTS=", unmatched)

# ── 3.5 单独复制一份提灯本体，供玩家拾取后手持 ───────────────
LANTERN_FBX = os.path.join(ASSET_DIR, "ShiftWatchmanLantern.fbx")
lamp_src_names = ("LampBail", "LampGlow", "LampCapTop", "LampBase", "LampFinial",
                  "LampRingTop", "LampRingBot", "LampBar")
lamp_parts = [o for o in parts if o.name.startswith(lamp_src_names)]
lamp_obj = None
if lamp_parts:
    copies = []
    for o in lamp_parts:
        c = o.copy()
        c.data = o.data.copy()
        col.objects.link(c)
        copies.append(c)
    bpy.ops.object.select_all(action='DESELECT')
    for c in copies:
        c.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    lamp_obj = bpy.context.view_layer.objects.active
    lamp_obj.name = "ShiftWatchmanLantern"
    lamp_obj.data.name = "ShiftWatchmanLantern"
    pivot = Vector((LAMP.x, LAMP.y, LAMP.z + 0.268))   # 提梁顶端 = 握点（局部原点）
    for v in lamp_obj.data.vertices:
        v.co = v.co - pivot
    lamp_obj.location = (0, 0, 0)
    lamp_obj.rotation_euler = (0, 0, 0)
    lamp_obj.scale = (1, 1, 1)

# ── 4. 合并网格并挂骨架 ──────────────────────────────────────
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
mesh_obj = bpy.context.view_layer.objects.active
mesh_obj.name = "ShiftWatchman_LowPoly"
mesh_obj.data.name = "ShiftWatchman_LowPoly"
mesh_obj.parent = arm_obj
mod = mesh_obj.modifiers.new("Armature", 'ARMATURE')
mod.object = arm_obj
print("JOINED verts=", len(mesh_obj.data.vertices), "tris=", sum(len(p.vertices) - 2 for p in mesh_obj.data.polygons),
      "vgroups=", [g.name for g in mesh_obj.vertex_groups])

# ── 5. 动作 ───────────────────────────────────────────────────
bpy.context.scene.render.fps = 30
arm_obj.animation_data_create()

ANIM_BONES = ["body", "arm_L_upper", "arm_L_fore", "lantern",
              "arm_R_upper", "arm_R_fore",
              "leg_L_upper", "leg_L_lower", "leg_L_foot",
              "leg_R_upper", "leg_R_lower", "leg_R_foot"]

REST_Q = {b.name: b.matrix_local.to_quaternion() for b in arm_data.bones}

def set_pose(bone, rotations=None, offset=None):
    pb = arm_obj.pose.bones[bone]
    rq = REST_Q[bone]
    R = Quaternion()
    if rotations:
        for axis, ang in rotations:
            R = Quaternion(Vector(axis).normalized(), ang) @ R
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = rq.inverted() @ R @ rq
    if offset is not None:
        pb.location = rq.inverted() @ Vector(offset)
    else:
        pb.location = (0, 0, 0)

def reset_pose():
    for bn in ANIM_BONES:
        pb = arm_obj.pose.bones[bn]
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)

X = (1, 0, 0)
Y = (0, 1, 0)
Z = (0, 0, 1)

def key_action(name, frames, sampler):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm_obj.animation_data.action = act
    try:
        # Blender 4.4+/5.x 槽位接口：确保 action 绑定到当前 armature
        if hasattr(arm_obj.animation_data, "action_slot") and hasattr(act, "slots"):
            if len(act.slots) == 0:
                slot = act.slots.new(id_type='OBJECT', name=arm_obj.name)
                arm_obj.animation_data.action_slot = slot
    except Exception as e:
        print("slot_setup_skipped:", e)
    for f in frames:
        reset_pose()
        sampler(f)
        for bn in ANIM_BONES:
            pb = arm_obj.pose.bones[bn]
            pb.keyframe_insert("rotation_quaternion", frame=f, group=bn)
            pb.keyframe_insert("location", frame=f, group=bn)
    try:
        act.use_frame_range = True
        act.frame_start = min(frames)
        act.frame_end = max(frames)
    except Exception:
        pass
    print("ACTION", name, "frames", min(frames), max(frames), "fcurves", len(act.fcurves) if hasattr(act, "fcurves") else "?")
    return act

# ── Idle：3 秒，微幅重心摆动 + 提灯轻晃 ─────────────────────
def sample_idle(f):
    T = 90.0
    p = 2 * math.pi * f / T
    set_pose("body", [(X, 0.025 * math.sin(p)), (Y, 0.020 * math.sin(p + 0.7)), (Z, 0.020 * math.sin(p + 1.4))],
             offset=(0, 0, 0.008 * math.sin(p * 2)))
    set_pose("arm_L_upper", [(X, 0.03 * math.sin(p + 0.3))])
    set_pose("arm_L_fore", [(X, 0.02 * math.sin(p + 0.8))])
    set_pose("lantern", [(X, 0.11 * math.sin(p + 0.5)), (Y, 0.04 * math.sin(p + 0.2))])
    set_pose("arm_R_upper", [(X, 0.025 * math.sin(p + 1.1))])
    set_pose("arm_R_fore", [(X, 0.035 * math.sin(p + 0.6))])
    set_pose("leg_L_upper", [(X, 0.015 * math.sin(p))])
    set_pose("leg_L_lower", [(X, 0.015 * math.sin(p + 0.4))])
    set_pose("leg_L_foot", [(X, -0.015 * math.sin(p))])
    set_pose("leg_R_upper", [(X, -0.015 * math.sin(p))])
    set_pose("leg_R_lower", [(X, 0.015 * math.sin(p + 0.4))])
    set_pose("leg_R_foot", [(X, 0.015 * math.sin(p))])

# ── Walk：32 帧 ≈ 1.07 秒，原地机械步态 ──────────────────────
def sample_walk(f, run=False):
    T = 22.0 if run else 32.0
    p = 2 * math.pi * f / T
    A = 0.58 if run else 0.36
    B = 1.05 if run else 0.62
    lean = 0.17 if run else 0.07
    bob = 0.018 if run else 0.012
    # 腿：绕世界 X 轴摆动（负角度 = 向前 -Y）
    thL = -A * math.sin(p)
    thR = A * math.sin(p)
    knL = 0.12 + B * max(0.0, math.cos(p))
    knR = 0.12 + B * max(0.0, -math.cos(p))
    set_pose("leg_L_upper", [(X, thL)])
    set_pose("leg_R_upper", [(X, thR)])
    set_pose("leg_L_lower", [(X, knL)])
    set_pose("leg_R_lower", [(X, knR)])
    set_pose("leg_L_foot", [(X, -(thL + knL) * 0.55 + 0.10)])
    set_pose("leg_R_foot", [(X, -(thR + knR) * 0.55 + 0.10)])
    # 躯干：前倾 + 左右摇摆 + 反向扭腰
    set_pose("body", [(X, lean + 0.02 * math.sin(2 * p)),
                      (Y, (0.055 if run else 0.035) * math.sin(p)),
                      (Z, (0.09 if run else 0.055) * math.sin(p))],
             offset=(0, 0, bob * math.sin(2 * p)))
    # 提灯臂 & 提灯摆动（滞后）
    set_pose("arm_L_upper", [(X, (0.26 if run else 0.15) * math.sin(p) + (0.20 if run else 0.05))])
    set_pose("arm_L_fore", [(X, 0.10 * math.sin(p + 0.5))])
    set_pose("lantern", [(X, (0.46 if run else 0.26) * math.sin(p - 0.45)),
                         (Y, 0.07 * math.sin(p + 0.3))])
    # 钟针刃臂：反向小幅摆动
    rr = -1 if True else 1
    set_pose("arm_R_upper", [(X, -(0.34 if run else 0.18) * math.sin(p) - (0.16 if run else 0.03)),
                             (Z, (0.16 if run else 0.04) * math.sin(p))])
    set_pose("arm_R_fore", [(X, (0.34 if run else 0.15) * math.sin(p + 0.35) + (0.22 if run else 0.05))])

# ── Attack1：30 帧 ≈ 1.0 秒，钟针刃劈砍（0.45s 落刃与 attackHitDelay 对齐）──
def sample_attack(f):
    # 分段插值（先用采样函数形式）
    if f <= 8:
        u = f / 8.0
        u = u * u * (3 - 2 * u)
        armX = 1.65 * u
        foreX = 0.65 * u
        twist = -0.34 * u
        lean = -0.09 * u
        armLift = -0.22 * u
        lanternX = -0.20 * u
        knee = 0.16 * u
    elif f <= 13:
        u = (f - 8) / 5.0
        armX = 1.65 + (-0.55 - 1.65) * u
        foreX = 0.65 + (-0.42 - 0.65) * u
        twist = -0.34 + (0.42 + 0.34) * u
        lean = -0.09 + (0.24 + 0.09) * u
        armLift = -0.22 + (0.10 + 0.22) * u
        lanternX = -0.20 + (0.36 + 0.20) * u
        knee = 0.16 + (0.20 - 0.16) * u
    elif f <= 20:
        u = (f - 13) / 7.0
        u = u * u * (3 - 2 * u)
        armX = -0.55 + (0.18 + 0.55) * u
        foreX = -0.42 + (0.22 + 0.42) * u
        twist = 0.42 + (0.48 - 0.42) * u
        lean = 0.24 + (0.17 - 0.24) * u
        armLift = 0.10 + (-0.06 - 0.10) * u
        lanternX = 0.36 + (0.22 - 0.36) * u
        knee = 0.20 + (0.12 - 0.20) * u
    else:
        u = (f - 20) / 10.0
        u = u * u * (3 - 2 * u)
        armX = 0.18 * (1 - u)
        foreX = 0.22 * (1 - u)
        twist = 0.48 * (1 - u)
        lean = 0.17 * (1 - u)
        armLift = -0.06 * (1 - u)
        lanternX = 0.22 * (1 - u)
        knee = 0.12 * (1 - u)
    set_pose("body", [(X, lean), (Z, twist)], offset=(0, 0, 0.02 * math.sin(f * 0.4)))
    set_pose("arm_R_upper", [(X, armX), (Z, twist * 0.5)])
    set_pose("arm_R_fore", [(X, foreX)])
    set_pose("arm_L_upper", [(X, armLift)])
    set_pose("arm_L_fore", [(X, -0.10)])
    set_pose("lantern", [(X, lanternX), (Y, 0.08 * math.sin(f * 0.3))])
    # 双腿撑地，攻击瞬间微蹲
    set_pose("leg_L_upper", [(X, -0.08), (Y, -0.04)])
    set_pose("leg_R_upper", [(X, 0.08), (Y, 0.04)])
    set_pose("leg_L_lower", [(X, knee)])
    set_pose("leg_R_lower", [(X, knee)])
    set_pose("leg_L_foot", [(X, -knee * 0.6)])
    set_pose("leg_R_foot", [(X, -knee * 0.6)])

# ── Kneel：48 帧 ≈ 1.6 秒，血量耗尽后单膝跪地、前倾垂臂，末帧定格 ──
def sample_kneel(f):
    if f <= 30:
        u = f / 30.0
        u = u * u * (3 - 2 * u)
    else:
        u = 1.0
    settle = 0.010 * math.sin((f - 30) * 0.3) if f > 30 else 0.0
    # 躯干下沉（髋部从 0.94 降到 0.46）+ 略前倾
    set_pose("body", [(X, 0.16 * u), (Z, 0.05 * u)], offset=(0, 0.0, -0.48 * u - settle))
    # 左腿：前踏、脚掌踩地、膝盖顶起（大腿近水平，小腿斜落回地面）
    set_pose("leg_L_upper", [(X, -0.81 * u), (Y, -0.08 * u)])
    set_pose("leg_L_lower", [(X, 1.75 * u)])
    set_pose("leg_L_foot", [(X, -0.94 * u)])
    # 右腿：膝盖真正落地（髋 0.46 - 腿长 0.38 ≈ 0.08），小腿向后平贴地面
    set_pose("leg_R_upper", [(X, 0.05 * u), (Y, 0.04 * u)])
    set_pose("leg_R_lower", [(X, 1.22 * u)])
    set_pose("leg_R_foot", [(X, 1.01 * u)])
    # 钟针刃臂垂在身侧，刃尖撑地
    set_pose("arm_R_upper", [(X, 0.15 * u)])
    set_pose("arm_R_fore", [(X, 0.15 * u)])
    # 提灯臂向前外侧伸出（让提灯探出身体轮廓），提灯保持竖直下垂
    set_pose("arm_L_upper", [(X, -0.85 * u), (Y, -0.30 * u)])
    set_pose("arm_L_fore", [(X, -0.15 * u)])
    set_pose("lantern", [(X, 1.00 * u), (Y, 0.30 * u)])

act_idle = key_action("Idle", list(range(0, 91, 10)), sample_idle)
act_walk = key_action("Walk", list(range(0, 33, 4)), sample_walk)
act_run = key_action("Run", list(range(0, 23, 3)), lambda f: sample_walk(f, run=True))
act_atk = key_action("Attack1", [0, 4, 8, 10, 11, 12, 13, 15, 18, 20, 25, 30], sample_attack)
act_kneel = key_action("Kneel", list(range(0, 49, 4)), sample_kneel)

# 回默认静止姿态
arm_obj.animation_data.action = None
for pb in arm_obj.pose.bones:
    pb.rotation_quaternion = (1, 0, 0, 0)
    pb.location = (0, 0, 0)

# 确保动作进 NLA 以便 FBX 导出为多条 Take（同时保留 fake user）
for act in (act_idle, act_walk, act_run, act_atk, act_kneel):
    try:
        track = arm_obj.animation_data.nla_tracks.new()
        track.name = act.name
        strip = track.strips.new(act.name, int(act.frame_start), act)
        strip.name = act.name
        track.mute = True
    except Exception as e:
        print("nla_skip", act.name, e)

# ── 6. 保存并导出 ────────────────────────────────────────────
bpy.ops.object.select_all(action='DESELECT')
mesh_obj.select_set(True)
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj

bpy.ops.export_scene.fbx(
    filepath=FBX_PATH, use_selection=True, global_scale=1.0, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
    object_types={'ARMATURE', 'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True,
    bake_anim_step=1.0, bake_anim_simplify_factor=0.0, add_leaf_bones=False)
print("exported_fbx=", FBX_PATH, "bytes=", os.path.getsize(FBX_PATH))
print("ACTIONS=", [a.name for a in bpy.data.actions])

# ── 7. 导出可拾取提灯（去掉手爪/链环，只留提灯本体） ─────────
if lamp_obj is not None:
    bpy.ops.object.select_all(action='DESELECT')
    lamp_obj.select_set(True)
    bpy.context.view_layer.objects.active = lamp_obj
    bpy.ops.export_scene.fbx(
        filepath=LANTERN_FBX, use_selection=True, global_scale=1.0, apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
        object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
    print("exported_lantern=", LANTERN_FBX, "bytes=", os.path.getsize(LANTERN_FBX),
          "verts=", len(lamp_obj.data.vertices))
    bpy.data.objects.remove(lamp_obj, do_unlink=True)
    lamp_obj = None
else:
    print("NO_LANTERN_PARTS")

# 参考 blend 不保留提灯副本，只保留本体网格 + 骨架 + 动作
bpy.ops.object.select_all(action='DESELECT')
mesh_obj.select_set(True)
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, compress=True)
print("saved_blend=", BLEND_PATH)
