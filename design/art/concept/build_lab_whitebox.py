# -*- coding: utf-8 -*-
"""Build the lab camp whitebox from concept v2 and render preview views.
Run: blender --background --python build_lab_whitebox.py
"""
import bpy
import math
import os
import random
from mathutils import Vector

OUT_DIR = os.path.dirname(os.path.abspath(__file__))
WB_DIR = os.path.join(OUT_DIR, "whitebox")
os.makedirs(WB_DIR, exist_ok=True)

# ---------------------------------------------------------------- reset
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
random.seed(7)

# ---------------------------------------------------------------- materials
def mat(name, color, rough=0.8, metal=0.0, emit=None, emit_strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emit is not None:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return m

CLAY = mat("Clay", (0.58, 0.60, 0.63), 0.82)
CLAY_DARK = mat("ClayDark", (0.22, 0.24, 0.27), 0.85)
CLAY_MID = mat("ClayMid", (0.40, 0.42, 0.46), 0.85)
FLOOR = mat("Floor", (0.18, 0.20, 0.23), 0.9)
WATER = mat("Water", (0.05, 0.16, 0.18), 0.15, 0.0)
GLASS = mat("Glass", (0.55, 0.75, 0.78), 0.1, 0.0)
CYAN = mat("EmitCyan", (0.1, 0.8, 0.95), 0.4, 0.0, (0.15, 0.85, 1.0), 5.0)
ORANGE = mat("EmitOrange", (1.0, 0.4, 0.12), 0.4, 0.0, (1.0, 0.32, 0.06), 5.0)
GREEN = mat("EmitGreen", (0.45, 0.8, 0.72), 0.4, 0.0, (0.4, 0.85, 0.75), 4.0)
CHALK = mat("Chalk", (0.85, 0.88, 0.9), 0.9, 0.0, (0.8, 0.86, 0.9), 1.2)

# ---------------------------------------------------------------- helpers
def add_box(name, loc, size, material, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.active_object
    ob.name = name
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if material:
        ob.data.materials.append(material)
    if bevel > 0:
        mod = ob.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = "ANGLE"
        mod.angle_limit = math.radians(40)
    return ob

def add_cyl(name, loc, radius, depth, material, rot=(0, 0, 0), verts=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    ob = bpy.context.active_object
    ob.name = name
    if material:
        ob.data.materials.append(material)
    return ob

def add_sphere(name, loc, radius, material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=radius, location=loc)
    ob = bpy.context.active_object
    ob.name = name
    if material:
        ob.data.materials.append(material)
    return ob

def add_plane(name, loc, size, material, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_plane_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.active_object
    ob.name = name
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if material:
        ob.data.materials.append(material)
    return ob

def add_text(name, text, loc, rot, size, material, align="CENTER"):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    ob = bpy.context.active_object
    ob.name = name
    ob.data.body = text
    ob.data.size = size
    ob.data.align_x = align
    ob.data.extrude = 0.002
    if material:
        ob.data.materials.append(material)
    return ob

def look_at(ob, target):
    d = Vector(target) - ob.location
    ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

# ---------------------------------------------------------------- room shell (irregular)
add_box("Floor", (0, 0, -0.1), (10.0, 8.2, 0.2), FLOOR)
# back wall
add_box("Wall_Back", (0.1, 3.75, 1.6), (10.2, 0.25, 3.2), CLAY)
# left wall leaning inward (rotated 5 deg)
add_box("Wall_Left", (-4.55, 0.1, 1.6), (0.26, 8.3, 3.2), CLAY, rot=(0, 0, math.radians(5.0)))
# right wall leaning outward
add_box("Wall_Right", (4.75, 0.1, 1.6), (0.26, 8.4, 3.2), CLAY, rot=(0, 0, math.radians(-6.0)))
# front wall behind camera (low cutaway)
add_box("Wall_Front_Low", (0, -4.15, 0.35), (10.0, 0.2, 0.7), CLAY)
# exposed ceiling beams
for i, x in enumerate([-3.2, -1.6, 0.0, 1.6, 3.2]):
    add_box(f"Beam_{i}", (x, 0.1, 3.05), (0.16, 8.0, 0.22), CLAY_MID, rot=(0, 0, math.radians(2.0 if i % 2 else -1.5)))
for i, y in enumerate([-2.4, 0.2, 2.6]):
    add_box(f"Pipe_{i}", (-0.2, y, 2.82), (9.6, 0.10, 0.10), CLAY_MID, rot=(0, math.radians(1.2 * (i - 1)), 0))

# floor detail: cable trays, hazard patches
add_box("Floor_Tile_Metro", (0.55, 0.55, 0.012), (2.1, 1.9, 0.02), CLAY_MID)
add_box("Floor_Plate_Factory", (-2.9, -0.3, 0.014), (1.7, 1.4, 0.02), CLAY_DARK, rot=(0, 0, math.radians(7)))
add_plane("Water_Flooded", (3.05, 2.35, 0.045), (2.6, 1.9, 1), WATER, rot=(0, 0, math.radians(14)))

# ---------------------------------------------------------------- door helper
def build_door(name, loc, rot_z, ajar_deg=18.0, frame=True, height=2.3, width=1.1, emit_mat=CYAN, sunk=0.0, leaf_scale=1.0):
    """Door frame + leaf + glowing seam. Local +Y is the direction the door faces into the room."""
    parent = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(parent)
    parent.location = (loc[0], loc[1], loc[2])
    parent.rotation_euler = (0, 0, math.radians(rot_z))

    def child_box(cname, cloc, csize, cmat, crot=(0, 0, 0), bevel=0.0):
        ob = add_box(f"{name}_{cname}", cloc, csize, cmat, crot, bevel)
        ob.parent = parent
        return ob

    z0 = -sunk
    if frame:
        # two posts + lintel
        child_box("PostL", (-width * 0.5 - 0.07, 0, z0 + height * 0.5), (0.14, 0.26, height + 0.1), CLAY, bevel=0.01)
        child_box("PostR", (width * 0.5 + 0.07, 0, z0 + height * 0.5), (0.14, 0.26, height + 0.1), CLAY, bevel=0.01)
        child_box("Lintel", (0, 0, z0 + height + 0.06), (width + 0.28, 0.30, 0.16), CLAY, bevel=0.01)
    # glowing opening plane behind
    glow = add_plane(f"{name}_Glow", (0, 0.10, z0 + height * 0.5), (width * 0.92, height * 0.94, 1), emit_mat, rot=(math.radians(90), 0, 0))
    glow.parent = parent
    # leaf, hinged on left post, rotated open
    hinge = bpy.data.objects.new(f"{name}_Hinge", None)
    bpy.context.collection.objects.link(hinge)
    hinge.parent = parent
    hinge.location = (-width * 0.5, 0, z0)
    hinge.rotation_euler = (0, 0, math.radians(ajar_deg))
    leaf = add_box(f"{name}_Leaf", (width * 0.5 * leaf_scale, 0.02, height * 0.5), (width * leaf_scale, 0.07, height * 0.98), CLAY_MID, bevel=0.01)
    leaf.parent = hinge
    # handle
    knob = add_cyl(f"{name}_Knob", (width * 0.86, -0.09, 1.05), 0.035, 0.12, ORANGE, rot=(math.radians(90), 0, 0))
    knob.parent = hinge
    return parent

# A: embedded in left wall, concrete scar chunks around
doorA = build_door("DoorA_Metro", (-3.95, 2.05, 0.0), 95.0, ajar_deg=14.0, emit_mat=CYAN)
# concrete scar: irregular chunks around frame
for i, (dx, dy, dz, sx, sy, sz, rz) in enumerate([
    (-0.25, 0.0, 2.45, 0.5, 0.34, 0.35, 8),
    (0.42, 0.0, 2.42, 0.45, 0.32, 0.4, -12),
    (-0.82, 0.02, 1.9, 0.36, 0.3, 0.7, 5),
    (0.86, 0.02, 1.75, 0.32, 0.3, 0.9, -7),
    (-0.5, 0.02, 2.58, 0.7, 0.3, 0.22, 3),
]):
    ob = add_box(f"ScarA_{i}", (0, 0, 0), (sx, sy, sz), CLAY_MID, rot=(0, 0, math.radians(rz)))
    ob.location = (-3.95 + dx * 0.35, 2.05 + dy, dz)
    ob.rotation_euler = (0, 0, math.radians(95 + rz))
# torn hazard tape strip
tape = add_box("TapeA", (-3.86, 2.05, 1.15), (0.03, 1.15, 0.10), ORANGE)
tape.rotation_euler = (math.radians(14), 0, math.radians(95))

# B: freestanding in middle of the room
doorB = build_door("DoorB_Factory", (0.55, 0.65, 0.0), rot_z=180.0, ajar_deg=-28.0, emit_mat=ORANGE)
# tile patch under door B already added as Floor_Tile_Metro; add a few debris
for i in range(6):
    a = random.uniform(0, math.tau)
    r = random.uniform(0.8, 1.4)
    add_box(f"DebrisB_{i}", (0.55 + math.cos(a) * r, 0.65 + math.sin(a) * r * 0.8, 0.03),
            (random.uniform(0.06, 0.16), random.uniform(0.06, 0.14), 0.04), CLAY_DARK,
            rot=(0, 0, random.uniform(0, 3)))

# C: sunk into floor at right-back
doorC = build_door("DoorC_Flooded", (3.15, 2.45, 0.0), rot_z=205.0, ajar_deg=55.0, emit_mat=GREEN, sunk=0.55)
# fallen leaf leaning beside door C
leafC = add_box("DoorC_FallenLeaf", (3.95, 1.95, 0.35), (1.05, 0.07, 1.5), CLAY_MID, rot=(math.radians(18), math.radians(-28), math.radians(40)), bevel=0.01)
# water reeds
for i in range(7):
    add_cyl(f"Reed_{i}", (3.15 + random.uniform(-0.9, 0.9), 2.45 + random.uniform(-0.7, 0.7), 0.18),
            random.uniform(0.012, 0.02), random.uniform(0.2, 0.45), CLAY_DARK,
            rot=(random.uniform(-0.25, 0.25), random.uniform(-0.25, 0.25), 0))

# D: chalk ghost door on back wall
gx, gy, gz = -1.35, 3.60, 0.0
for i, (cx, cz, sx, sz) in enumerate([
    (-0.5, 1.1, 0.025, 2.2), (0.5, 1.1, 0.025, 2.2),
    (0.0, 2.2, 1.02, 0.025),
]):
    add_box(f"ChalkDoor_{i}", (gx + cx, gy - 0.14, cz), (sx, 0.015, sz), CHALK)
add_text("ChalkNote", "not here yesterday", (gx, gy - 0.15, 2.55), (math.radians(90), 0, 0), 0.16, CHALK)

# ---------------------------------------------------------------- equipment
# charging alcove (back-right corner)
cx, cy = 3.55, 3.0
add_box("Alcove_Back", (cx, cy + 0.35, 1.25), (1.5, 0.12, 2.5), CLAY)
add_box("Alcove_L", (cx - 0.75, cy, 1.25), (0.12, 0.8, 2.5), CLAY)
add_box("Alcove_R", (cx + 0.75, cy, 1.25), (0.12, 0.8, 2.5), CLAY)
add_box("Alcove_Top", (cx, cy, 2.5), (1.62, 0.85, 0.12), CLAY)
add_box("Alcove_Base", (cx, cy, 0.12), (1.5, 0.8, 0.24), CLAY_DARK)
add_box("Alcove_LightStrip", (cx - 0.66, cy - 0.38, 1.35), (0.05, 0.04, 1.6), CYAN)
add_box("Alcove_Panel", (cx + 0.5, cy - 0.42, 1.4), (0.35, 0.05, 0.45), CLAY_MID)
add_box("Alcove_PanelScreen", (cx + 0.5, cy - 0.455, 1.45), (0.26, 0.02, 0.26), CYAN)

# containment table (right-front area)
tx, ty = 2.5, -1.35
add_box("ContainTable_Top", (tx, ty, 0.86), (1.5, 0.85, 0.08), CLAY, rot=(0, 0, math.radians(-8)))
for i, (ox, oy) in enumerate([(-0.62, -0.32), (0.62, -0.32), (-0.62, 0.32), (0.62, 0.32)]):
    add_box(f"ContainTable_Leg_{i}", (tx + ox, ty + oy, 0.42), (0.08, 0.08, 0.84), CLAY_DARK)
# specimen case
add_box("Specimen_Base", (tx, ty, 0.93), (0.52, 0.42, 0.08), CLAY_DARK)
add_box("Specimen_Case", (tx, ty, 1.18), (0.46, 0.36, 0.44), GLASS)
add_box("Specimen_Core", (tx, ty, 1.16), (0.16, 0.14, 0.22), CYAN)
# terminal desk (left-front, watching door A)
dx, dy = -1.85, 0.75
add_box("Desk_Top", (dx, dy, 0.76), (1.25, 0.62, 0.07), CLAY, rot=(0, 0, math.radians(18)))
for i, (ox, oy) in enumerate([(-0.52, -0.24), (0.52, -0.24), (-0.52, 0.24), (0.52, 0.24)]):
    add_box(f"Desk_Leg_{i}", (dx + ox, dy + oy, 0.38), (0.07, 0.07, 0.76), CLAY_DARK)
# CRT monitor
add_box("CRT_Body", (dx - 0.08, dy + 0.02, 1.06), (0.5, 0.42, 0.42), CLAY_MID, rot=(0, 0, math.radians(18)))
add_box("CRT_Screen", (dx - 0.19, dy + 0.12, 1.07), (0.36, 0.03, 0.3), CYAN, rot=(0, 0, math.radians(18)))
add_box("Desk_Keyboard", (dx + 0.18, dy - 0.1, 0.82), (0.42, 0.16, 0.03), CLAY_DARK, rot=(0, 0, math.radians(18)))

# salvage shop shelves (right wall near front)
sx, sy = 3.55, -0.2
add_box("Shop_Frame", (sx, sy, 1.0), (1.7, 0.35, 1.9), CLAY_MID, rot=(0, 0, math.radians(-8)))
for i, z in enumerate([0.35, 0.85, 1.35, 1.78]):
    add_box(f"Shop_Shelf_{i}", (sx, sy, z), (1.6, 0.42, 0.05), CLAY, rot=(0, 0, math.radians(-8)))
for i in range(9):
    add_box(f"Shop_Item_{i}", (sx + random.uniform(-0.65, 0.65), sy - 0.12, random.choice([0.52, 1.02, 1.52])),
            (random.uniform(0.12, 0.24), random.uniform(0.14, 0.22), random.uniform(0.18, 0.3)),
            random.choice([CLAY, CLAY_DARK, CLAY_MID]), rot=(0, 0, math.radians(-8 + random.uniform(-12, 12))))

# crates, cable spool, loose junk
add_box("Crate_1", (-2.7, -1.55, 0.32), (0.75, 0.65, 0.64), CLAY_MID, rot=(0, 0, math.radians(14)), bevel=0.015)
add_box("Crate_2", (-2.55, -1.35, 0.86), (0.52, 0.48, 0.44), CLAY, rot=(0, 0, math.radians(-8)), bevel=0.015)
add_cyl("Spool_1", (0.6, -2.55, 0.28), 0.28, 0.42, CLAY_MID, rot=(math.radians(90), 0, math.radians(20)))
add_cyl("Spool_1_Hub", (0.6, -2.55, 0.28), 0.12, 0.48, CLAY_DARK, rot=(math.radians(90), 0, math.radians(20)))
add_box("Crate_3", (2.6, 0.95, 0.26), (0.6, 0.5, 0.52), CLAY_DARK, rot=(0, 0, math.radians(32)), bevel=0.015)

# hanging lamp over center
add_cyl("Lamp_Cord", (-0.2, -0.4, 2.9), 0.015, 0.5, CLAY_DARK)
bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=0.34, radius2=0.10, depth=0.28, location=(-0.2, -0.4, 2.62))
lamp = bpy.context.active_object
lamp.name = "Lamp_Shade"
lamp.data.materials.append(CLAY)
add_cyl("Lamp_Bulb", (-0.2, -0.4, 2.5), 0.09, 0.08, CYAN)

# ---------------------------------------------------------------- robot noname (blockout)
def build_robot(loc, rot_z):
    root = bpy.data.objects.new("Robot_Noname", None)
    bpy.context.collection.objects.link(root)
    root.location = loc
    root.rotation_euler = (0, 0, math.radians(rot_z))

    def part(ob):
        ob.parent = root
        return ob

    # legs
    part(add_cyl("Robot_LegL", (-0.11, 0, 0.55), 0.055, 0.85, CLAY))
    part(add_cyl("Robot_LegR", (0.11, 0, 0.55), 0.055, 0.85, CLAY))
    part(add_box("Robot_FootL", (-0.11, 0.05, 0.05), (0.14, 0.26, 0.10), CLAY_DARK, bevel=0.01))
    part(add_box("Robot_FootR", (0.11, 0.05, 0.05), (0.14, 0.26, 0.10), CLAY_DARK, bevel=0.01))
    # torso
    part(add_box("Robot_Torso", (0, 0, 1.26), (0.46, 0.30, 0.56), CLAY, bevel=0.035))
    # chest screen
    part(add_box("Robot_Screen", (0, -0.155, 1.33), (0.30, 0.02, 0.22), CLAY_DARK))
    part(add_box("Robot_ScreenGlow", (0, -0.17, 1.33), (0.25, 0.012, 0.17), CYAN))
    # orange shoulder handles
    part(add_cyl("Robot_HandleL", (-0.28, 0, 1.46), 0.02, 0.14, ORANGE, rot=(0, math.radians(70), 0)))
    part(add_cyl("Robot_HandleR", (0.28, 0, 1.46), 0.02, 0.14, ORANGE, rot=(0, math.radians(70), 0)))
    # arms (right arm raised a bit toward door)
    part(add_cyl("Robot_ArmL", (-0.30, 0, 1.15), 0.045, 0.58, CLAY, rot=(math.radians(12), 0, 0)))
    part(add_cyl("Robot_ArmR", (0.32, 0.12, 1.24), 0.045, 0.62, CLAY, rot=(math.radians(-38), math.radians(10), 0)))
    # neck + head (tilted)
    part(add_cyl("Robot_Neck", (0, 0, 1.60), 0.05, 0.12, CLAY_DARK))
    head = add_sphere("Robot_Head", (0, 0, 1.76), 0.17, CLAY)
    head.parent = root
    head.rotation_euler = (0, math.radians(14), 0)
    eye = add_cyl("Robot_Eye", (0, -0.155, 1.76), 0.075, 0.05, CYAN, rot=(math.radians(90), 0, 0))
    eye.parent = root
    eye.location = (0.0, -0.16, 1.76)
    return root

build_robot((-0.75, -0.15, 0.0), rot_z=160.0)

# cables on floor (curves)
def cable(name, points, radius=0.018):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 3
    sp = curve.splines.new("BEZIER")
    sp.bezier_points.add(len(points) - 1)
    for i, p in enumerate(points):
        bp = sp.bezier_points[i]
        bp.co = p
        bp.handle_left_type = "AUTO"
        bp.handle_right_type = "AUTO"
    ob = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(ob)
    ob.data.materials.append(CLAY_DARK)
    return ob

cable("Cable_1", [(-1.8, 0.8, 0.03), (-1.2, 0.2, 0.03), (-0.4, 0.4, 0.03), (0.5, 0.5, 0.03)])
cable("Cable_2", [(0.8, -2.4, 0.03), (1.4, -1.8, 0.03), (2.2, -1.5, 0.03), (2.5, -1.2, 0.03)])
cable("Cable_3", [(3.0, 2.0, 0.03), (2.2, 1.6, 0.03), (1.5, 1.2, 0.03)])

# ---------------------------------------------------------------- lighting
world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.015, 0.022, 0.030, 1)
bg.inputs[1].default_value = 0.35

def area_light(name, loc, energy, size, color=(1, 1, 1), target=(0, 0, 0)):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.size = size
    data.color = color
    ob = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    look_at(ob, target)
    return ob

area_light("Key_Ceiling", (-0.2, -0.4, 2.45), 110, 1.2, (0.80, 0.90, 1.0), (-0.2, -0.4, 0))
area_light("Fill_Front", (0.0, -3.4, 2.2), 35, 3.0, (0.65, 0.78, 1.0), (0, 0.5, 1.0))
area_light("Rim_Cyan_A", (-3.2, 2.0, 1.3), 30, 0.8, (0.25, 0.85, 1.0), (-1.0, 1.0, 1.0))
area_light("Rim_Orange_B", (0.55, 0.9, 1.4), 30, 0.8, (1.0, 0.42, 0.15), (0.55, 0.2, 1.0))
area_light("Rim_Green_C", (3.1, 2.3, 1.1), 25, 0.9, (0.45, 0.9, 0.8), (2.0, 1.2, 0.8))
area_light("Back_Wash", (1.0, 3.3, 2.6), 35, 2.0, (0.7, 0.8, 0.9), (0, 0, 1.0))

# ---------------------------------------------------------------- render settings
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 20
scene.cycles.use_denoising = True
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
try:
    scene.view_settings.look = "Medium High Contrast"
except Exception:
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass
scene.view_settings.exposure = -0.55

def make_camera(name, loc, target, lens=24.0, ortho=None):
    cam_data = bpy.data.cameras.new(name)
    if ortho:
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = ortho
    else:
        cam_data.lens = lens
    cam = bpy.data.objects.new(name, cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = loc
    look_at(cam, target)
    return cam

views = [
    ("01_entry_view", make_camera("Cam_Entry", (-1.3, -3.55, 1.65), (0.2, 1.2, 1.1), lens=18.0)),
    ("02_doorB_robot", make_camera("Cam_Center", (-2.5, -2.4, 1.65), (0.55, 0.9, 1.1), lens=24.0)),
    ("03_doorC_flooded", make_camera("Cam_Flooded", (1.55, -1.0, 1.62), (3.2, 2.4, 0.75), lens=21.0)),
    ("04_top_plan", make_camera("Cam_Top", (0.1, 0.0, 13.0), (0.1, 0.0, 0.0), ortho=11.5)),
]

sun_data = bpy.data.lights.new("TopSun", "SUN")
sun_data.energy = 2.2
sun_data.color = (0.8, 0.9, 1.0)
sun = bpy.data.objects.new("TopSun", sun_data)
bpy.context.collection.objects.link(sun)
sun.rotation_euler = (math.radians(25), math.radians(10), 0)
sun.hide_render = True

for fname, cam in views:
    top = fname.startswith("04_")
    for ob in bpy.data.objects:
        if ob.name.startswith(("Beam_", "Pipe_", "Lamp_", "Wall_")):
            ob.hide_render = top
    sun.hide_render = not top
    scene.camera = cam
    scene.render.filepath = os.path.join(WB_DIR, fname + ".png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED:", scene.render.filepath)

# save .blend for later edits
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_DIR, "lab-camp-whitebox.blend"))
print("DONE")
