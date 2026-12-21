import bpy, os

SRC = r'C:/Users/xiaoming/Downloads/FYP/production/art/noname/tripo_source/noname_tripo_rigged.glb'
OUT = r'C:/Users/xiaoming/Downloads/FYP/production/art/noname/tripo_source/noname_player_bones.fbx'

# ---- Tripo(Mixamo风格) -> player(UE风格) 骨骼名映射 ----
# 躯干
MAP = {
    'Hips': 'pelvis',
    'Spine': 'spine_01',
    'Chest': 'spine_02',
    'UpperChest': 'spine_03',
    'Neck': 'neck_01',
    'Head': 'Head',
}
# 左右肢体
for side, s in [('Left','l'), ('Right','r')]:
    MAP.update({
        side+'_Shoulder': 'clavicle_'+s,
        side+'_UpperArm': 'upperarm_'+s,
        side+'_LowerArm': 'lowerarm_'+s,
        side+'_Hand': 'hand_'+s,
        side+'_UpperLeg': 'thigh_'+s,
        side+'_LowerLeg': 'calf_'+s,
        side+'_Foot': 'foot_'+s,
        side+'_Toes': 'ball_'+s,
        side+'_ToesEnd': 'ball_leaf_'+s,
    })
    for finger in ['Thumb','Index','Middle','Ring','Pinky']:
        f = finger.lower()
        MAP.update({
            side+'_'+finger+'Proximal': f+'_01_'+s,
            side+'_'+finger+'Intermediate': f+'_02_'+s,
            side+'_'+finger+'Distal': f+'_03_'+s,
            side+'_'+finger+'DistalEnd': f+'_04_leaf_'+s,
        })

# ---- 清空并导入 GLB ----
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=SRC)

# ---- 重命名骨骼 ----
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
renamed = 0
for bone in arm.data.bones:
    new = MAP.get(bone.name)
    if new:
        old = bone.name
        bone.name = new
        renamed += 1
        print('RENAME', old, '->', new)
print('renamed', renamed, 'of', len(arm.data.bones))
for bn in ['pelvis','spine_01','spine_03','clavicle_l','upperarm_l','thigh_l','calf_l','foot_l']:
    b=arm.data.bones.get(bn)
    if b: print('BONE',bn,'head=',tuple(round(v,3) for v in b.head_local),'tail=',tuple(round(v,3) for v in b.tail_local))

# 报告未映射的骨骼
unmapped = [b.name for b in arm.data.bones if b.name not in MAP.values()]
print('UNMAPPED', unmapped)

# ---- 检查玩家骨骼是否齐全 ----
required = ['pelvis','spine_01','spine_02','spine_03','neck_01','Head']
for s in ['l','r']:
    required += ['clavicle_'+s,'upperarm_'+s,'lowerarm_'+s,'hand_'+s,
                 'thigh_'+s,'calf_'+s,'foot_'+s,'ball_'+s]
    for f in ['thumb','index','middle','ring','pinky']:
        required += [f+'_01_'+s, f+'_02_'+s, f+'_03_'+s]
missing = [r for r in required if r not in arm.data.bones]
print('MISSING required:', missing)

# ---- 校正缩放：GLB 是米制，height≈2.0；player Mannequin 约 1.8m ----
# 先记录原始高度
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
coords = []
for o in meshes:
    for v in o.data.vertices:
        coords.append(o.matrix_world @ v.co)
mn_z = min(c.z for c in coords); mx_z = max(c.z for c in coords)
h = mx_z - mn_z
print('GLB height', round(h,3), 'min_z', round(mn_z,3))

# 让脚底落在 y=0：把整个 armature 下移 min_z
arm.location.z -= mn_z
bpy.context.view_layer.update()

# ---- 导出 FBX（Unity 原生支持，保留骨架） ----
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True)
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.gltf(
    filepath=OUT.replace('.fbx','.glb'),
    export_format='GLB',
    use_selection=True,
    export_animations=False,
    export_yup=True,
    export_apply=False,
)
print('EXPORTED', OUT, os.path.getsize(OUT))
