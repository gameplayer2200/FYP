import bpy, os
DIR = r"C:\Users\xiaoming\Downloads\FYP\production\art\afterimage07"
SEQ = os.path.join(DIR, "anim_preview", "seq")
os.makedirs(SEQ, exist_ok=True)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x = 540
sc.render.resolution_y = 660
sc.render.resolution_percentage = 100
sc.camera = bpy.data.objects['_PreviewCam']
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGB'
for f in range(1, 193):
    sc.frame_set(f)
    sc.render.filepath = os.path.join(SEQ, "frame_%04d.png" % f)
    bpy.ops.render.render(write_still=True)
    if f % 24 == 0:
        print("RENDERED", f)
print("SEQ DONE", len(os.listdir(SEQ)))
