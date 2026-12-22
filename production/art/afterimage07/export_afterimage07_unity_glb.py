"""从 v16_anim.blend 导出供 Unity 使用的净版 GLB：
把所有控制器的 Action 放进同名 NLA track，glTF exporter 在 NLA_TRACKS 模式下
会把同名 track 合并成**一条**完整 192 帧动画（而不是 45/525 条碎 clip）。
"""
import bpy
import os

ROOT = r"C:\Users\xiaoming\Downloads\FYP"
BLEND = os.path.join(ROOT, "production", "art", "afterimage07", "AFTERIMAGE07_GHOST_v16_anim.blend")
OUT = os.path.join(ROOT, "Assets", "Art", "Characters", "Afterimage07", "AFTERIMAGE07_GHOST.glb")
TRACK = "AFTERIMAGE07_FULL"

bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene
sc.frame_start = 1
sc.frame_end = 192
sc.frame_set(1)

n = 0
for o in bpy.data.objects:
    ad = o.animation_data
    if ad is None or ad.action is None:
        continue
    act = ad.action
    for t in list(ad.nla_tracks):
        ad.nla_tracks.remove(t)
    track = ad.nla_tracks.new()
    track.name = TRACK
    strip = track.strips.new(name=act.name, start=1, action=act)
    strip.action_frame_start = 1.0
    strip.action_frame_end = 192.0
    strip.frame_start = 1.0
    strip.frame_end = 192.0
    ad.action = None
    n += 1
print("NLA STRIPS", n)

w = bpy.context.window or bpy.context.window_manager.windows[0]
scr = w.screen
area = next((a for a in scr.areas if a.type == 'VIEW_3D'), None)
kw = {'window': w, 'screen': scr, 'scene': sc}
if area:
    kw.update({'area': area, 'region': next(r for r in area.regions if r.type == 'WINDOW')})

studio = set(bpy.data.collections['_STUDIO_RIG'].objects)
for o in bpy.data.objects:
    o.select_set(o not in studio and o.name != '_StudioFloor')

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with bpy.context.temp_override(**kw):
    bpy.ops.export_scene.gltf(
        filepath=OUT,
        export_format='GLB',
        use_selection=True,
        export_cameras=False,
        export_lights=False,
        export_animations=True,
        export_animation_mode='NLA_TRACKS',
        export_frame_range=True,
        export_apply=False,
    )
print("EXPORTED", OUT, os.path.getsize(OUT))
