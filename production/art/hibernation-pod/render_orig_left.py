import bpy
import os
import math
from mathutils import Vector

SRC_GLB = r"C:\Users\xiaoming\Downloads\AI实验室营地3D.glb"
RENDER_DIR = r"C:\Users\xiaoming\Downloads\FYP\production\art\hibernation-pod\preview"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC_GLB)
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
zs = [v.co.z for v in obj.data.vertices]
zmin, zmax = min(zs), max(zs)
S = 2.30 / (zmax - zmin)
for v in obj.data.vertices:
    v.co.x *= S
    v.co.y *= S
    v.co.z = (v.co.z - zmin) * S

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
cam_data.lens = 50
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

def render(name, loc, target, lens=50):
    cam_data.lens = lens
    cam.location = Vector(loc)
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(RENDER_DIR, name + ".png")
    bpy.ops.render.render(write_still=True)

# left flank full (x<0 side): camera at -X, slightly toward front (-Y)
render("orig_tex_left_full", (-3.2, -0.9, 1.25), (0, 0, 1.15), 50)
# close-up on the hazard decal / mid-left wall
render("orig_tex_left_mid", (-1.55, -0.45, 1.35), (-0.05, 0.0, 1.28), 70)
print("DONE")
