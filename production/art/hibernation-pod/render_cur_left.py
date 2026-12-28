import bpy
import os
from mathutils import Vector

GLB = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Props\LabCustom\hibernation_pod.glb"
TEXDIR = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Props\LabCustom\HibernationPod"
RENDER_DIR = r"C:\Users\xiaoming\Downloads\FYP\production\art\hibernation-pod\preview"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=GLB)
for o in list(bpy.context.scene.objects):
    if o.type == 'MESH' and 'Body' in o.name:
        body = o
print("Body material:", body.data.materials[0].name if body.data.materials else None)

# Replace material with plain principled using the extracted textures (glTF import may have created its own)
mat = body.data.materials[0]
mat.use_nodes = True
nt = mat.node_tree
for n in list(nt.nodes):
    nt.nodes.remove(n)
out = nt.nodes.new("ShaderNodeOutputMaterial")
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
nt.links.new(bsdf.outputs[0], out.inputs[0])
tex = nt.nodes.new("ShaderNodeTexImage")
tex.image = bpy.data.images.load(os.path.join(TEXDIR, "HibernationPod_BaseColor.jpg"), check_existing=True)
nt.links.new(tex.outputs[0], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.55
bsdf.inputs["Metallic"].default_value = 0.25

# Hide canopy so we look at body left flank
for o in bpy.context.scene.objects:
    if o.type == 'MESH' and 'Canopy' in o.name:
        o.hide_render = True

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 24
scene.cycles.use_denoising = False
scene.render.resolution_x = 1000
scene.render.resolution_y = 1000

world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.72, 0.76, 0.80, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.85

for name, loc, energy in [("Key", (4, -5, 5), 900), ("Fill", (-4, 3, 4), 550)]:
    ld = bpy.data.lights.new(name, 'AREA')
    ld.energy = energy
    ld.size = 3.0
    lo = bpy.data.objects.new(name, ld)
    lo.location = loc
    lo.rotation_euler = (Vector((0, 0, 1.2)) - lo.location).to_track_quat('-Z', 'Y').to_euler()
    scene.collection.objects.link(lo)

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 70
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = Vector((-1.55, -0.45, 1.35))
cam.rotation_euler = (Vector((-0.05, 0.0, 1.28)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
scene.render.filepath = os.path.join(RENDER_DIR, "cur_left_mid.png")
bpy.ops.render.render(write_still=True)
print("DONE")
