import bpy, os
from mathutils import Vector

OUT = r'C:/Users/xiaoming/Downloads/FYP/production/art/noname'
GLB = r'C:/Users/xiaoming/Downloads/FYP/production/art/noname/tripo_source/noname_tripo_rigged.glb'

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=GLB)

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
coords = []
for o in meshes:
    if not o.data.vertices:
        continue
    for v in o.data.vertices:
        coords.append(o.matrix_world @ v.co)
mn = Vector((min(c.x for c in coords), min(c.y for c in coords), min(c.z for c in coords)))
mx = Vector((max(c.x for c in coords), max(c.y for c in coords), max(c.z for c in coords)))
center = (mn + mx) / 2
height = mx.z - mn.z
print('BBOX min', tuple(round(v, 3) for v in mn), 'max', tuple(round(v, 3) for v in mx), 'height', round(height, 3))

def area(name, loc, target, energy, size):
    d = bpy.data.lights.new(name, 'AREA'); d.energy = energy; d.shape = 'DISK'; d.size = size
    o = bpy.data.objects.new(name, d); bpy.context.scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector(target) - o.location).to_track_quat('-Z', 'Y').to_euler()

area('Key',  (center.x - 2.5, center.y - 3.0, center.z + 2.0), center, 850, 4.0)
area('Fill', (center.x + 2.5, center.y - 2.0, center.z + 1.2), center, 450, 4.0)
area('Back', (center.x + 0.5, center.y + 3.0, center.z + 2.2), center, 650, 3.0)

world = bpy.data.worlds.new('Preview_World')
world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.bl_idname == 'ShaderNodeBackground')
bg.inputs[0].default_value = (0.16, 0.17, 0.18, 1)
bg.inputs[1].default_value = 0.7
bpy.context.scene.world = world

def camera(name, loc, target, scale):
    d = bpy.data.cameras.new(name); d.type = 'ORTHO'; d.ortho_scale = scale
    o = bpy.data.objects.new(name, d); bpy.context.scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector(target) - o.location).to_track_quat('-Z', 'Y').to_euler()
    return o

r = 4.0
scale = 1.55
cams = [
    ('dir_py', camera('Prev_PY', center + Vector((0,  r, 0)), center, scale)),
    ('dir_ny', camera('Prev_NY', center + Vector((0, -r, 0)), center, scale)),
    ('dir_px', camera('Prev_PX', center + Vector(( r, 0, 0)), center, scale)),
    ('dir_nx', camera('Prev_NX', center + Vector((-r, 0, 0)), center, scale)),
    ('hero_pxpy', camera('Prev_HeroPXPY', center + Vector((r*0.75, r*0.75, height*0.2)), center, scale)),
    ('hero_nxny', camera('Prev_HeroNXNY', center + Vector((-r*0.75, -r*0.75, height*0.2)), center, scale)),
]

scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 800
scene.render.resolution_y = 1100
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'

for tag, cam in cams:
    scene.camera = cam
    scene.render.filepath = os.path.join(OUT, 'tripo_' + tag + '.png')
    bpy.ops.render.render(write_still=True)
    print('RENDERED', tag)
print('DONE')
