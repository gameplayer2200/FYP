"""Render the Blender-only service turntable to Library. Encode with ffmpeg at 24 fps."""
import bpy
from pathlib import Path
here=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(here/'XR17_Service.blend'),load_ui=False)
sc=bpy.context.scene
prefs=bpy.context.preferences.addons['cycles'].preferences
prefs.compute_device_type='OPTIX';prefs.get_devices()
for d in prefs.devices:d.use=d.type=='OPTIX'
if any(d.use for d in prefs.devices):
    sc.cycles.device='GPU'
    sc.cycles.denoiser='OPTIX'
sc.render.use_persistent_data=True
sc.cycles.samples=7
sc.cycles.max_bounces=4
sc.render.resolution_x=1280
sc.render.resolution_y=720
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.render.filepath=str(here.parents[1]/'Library/XRFrames/XR_')
bpy.ops.render.render(animation=True)
