# -*- coding: utf-8 -*-
"""Detailed lab camp concept scene (no robot). Run with Blender:
blender -b --factory-startup --python build_lab_detail.py
"""
import bpy
import math
import os
import sys
import random
from mathutils import Vector

OUT_DIR = os.path.dirname(os.path.abspath(__file__))
DET_DIR = os.path.join(OUT_DIR, "detail")
os.makedirs(DET_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
random.seed(23)

# ---------------------------------------------------------------- materials
def pmat(name, color, rough=0.85, metal=0.0, emit=None, emit_strength=0.0,
         noise_scale=0.0, bump=0.0, color2=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emit is not None:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    if noise_scale > 0:
        tex = nt.nodes.new("ShaderNodeTexNoise")
        tex.inputs["Scale"].default_value = noise_scale
        tex.inputs["Detail"].default_value = 6.0
        tex.inputs["Roughness"].default_value = 0.65
        if color2 is not None:
            ramp = nt.nodes.new("ShaderNodeValToRGB")
            ramp.color_ramp.elements[0].position = 0.35
            ramp.color_ramp.elements[0].color = (*color, 1)
            ramp.color_ramp.elements[1].position = 0.72
            ramp.color_ramp.elements[1].color = (*color2, 1)
            nt.links.new(tex.outputs["Fac"], ramp.inputs["Fac"])
            nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
        if bump > 0:
            bmp = nt.nodes.new("ShaderNodeBump")
            bmp.inputs["Strength"].default_value = bump
            bmp.inputs["Distance"].default_value = 0.02
            nt.links.new(tex.outputs["Fac"], bmp.inputs["Height"])
            nt.links.new(bmp.outputs["Normal"], bsdf.inputs["Normal"])
    return m

WALL = pmat("ConcreteWall", (0.46, 0.49, 0.52), 0.92, noise_scale=7.0, bump=0.35, color2=(0.34, 0.37, 0.40))
WALL_PANEL = pmat("WallPanel", (0.54, 0.57, 0.60), 0.82, noise_scale=14.0, bump=0.18, color2=(0.44, 0.47, 0.50))
FLOOR = pmat("FloorConcrete", (0.22, 0.24, 0.27), 0.95, noise_scale=5.0, bump=0.45, color2=(0.15, 0.17, 0.19))
TILE = pmat("Tile", (0.50, 0.53, 0.56), 0.55, noise_scale=18.0, bump=0.08, color2=(0.40, 0.43, 0.46))
GROUT = pmat("Grout", (0.10, 0.11, 0.13), 0.95)
STEEL = pmat("Steel", (0.42, 0.45, 0.48), 0.45, metal=0.75, noise_scale=22.0, bump=0.12, color2=(0.32, 0.35, 0.38))
STEEL_DARK = pmat("SteelDark", (0.18, 0.20, 0.23), 0.55, metal=0.6, noise_scale=16.0, bump=0.15, color2=(0.12, 0.14, 0.16))
CLAY = pmat("Clay", (0.62, 0.64, 0.67), 0.80)
CLAY_MID = pmat("ClayMid", (0.44, 0.47, 0.50), 0.85)
CLAY_DARK = pmat("ClayDark", (0.20, 0.22, 0.25), 0.88)
RUST = pmat("Rust", (0.42, 0.24, 0.15), 0.9, noise_scale=20.0, bump=0.3, color2=(0.25, 0.13, 0.08))
WATER = pmat("Water", (0.03, 0.13, 0.15), 0.08, noise_scale=3.0, bump=0.25, color2=(0.05, 0.19, 0.21))
MOSS = pmat("Moss", (0.16, 0.24, 0.16), 0.95, noise_scale=30.0, bump=0.4, color2=(0.10, 0.16, 0.10))
GLASS = pmat("Glass", (0.55, 0.78, 0.80), 0.05, 0.0)
CYAN = pmat("EmitCyan", (0.1, 0.8, 0.95), 0.4, emit=(0.15, 0.85, 1.0), emit_strength=4.5)
ORANGE = pmat("EmitOrange", (1.0, 0.4, 0.12), 0.4, emit=(1.0, 0.32, 0.06), emit_strength=4.5)
GREEN = pmat("EmitGreen", (0.25, 0.62, 0.55), 0.4, emit=(0.28, 0.72, 0.62), emit_strength=2.0)
AMBER = pmat("EmitAmber", (1.0, 0.65, 0.2), 0.4, emit=(1.0, 0.6, 0.18), emit_strength=3.0)
CHALK = pmat("Chalk", (0.85, 0.88, 0.9), 0.95, emit=(0.8, 0.86, 0.9), emit_strength=0.6)
PAPER = pmat("Paper", (0.72, 0.74, 0.74), 0.95)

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
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=radius, location=loc)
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

def add_torus(name, loc, major, minor, material, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=24, minor_segments=8, location=loc, rotation=rot)
    ob = bpy.context.active_object
    ob.name = name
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
    ob.data.extrude = 0.003
    if material:
        ob.data.materials.append(material)
    return ob

def cable(name, points, radius=0.018, material=None, sag=0.0):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 4
    sp = curve.splines.new("BEZIER")
    sp.bezier_points.add(len(points) - 1)
    for i, p in enumerate(points):
        bp = sp.bezier_points[i]
        bp.co = (p[0], p[1], p[2] - (sag if i not in (0, len(points) - 1) else 0))
        bp.handle_left_type = "AUTO"
        bp.handle_right_type = "AUTO"
    ob = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(ob)
    if material:
        ob.data.materials.append(material)
    return ob

def look_at(ob, target):
    d = Vector(target) - ob.location
    ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

# ---------------------------------------------------------------- room shell
add_box("Floor_Slab", (0, 0, -0.15), (10.6, 8.8, 0.3), FLOOR)
# back wall with concrete panel seams
add_box("Wall_Back", (0.1, 3.75, 1.6), (10.4, 0.3, 3.2), WALL)
# wall paneling (raised plates) on back wall
for i in range(6):
    x = -4.4 + i * 1.55
    add_box(f"BackPanel_{i}", (x, 3.56, 1.55), (1.35, 0.06, 2.5), WALL_PANEL, bevel=0.012)
# left wall leaning inward
add_box("Wall_Left", (-4.62, 0.1, 1.6), (0.28, 8.6, 3.2), WALL, rot=(0, 0, math.radians(5.0)))
add_box("LeftPanel_0", (-4.48, -1.9, 1.55), (0.06, 2.3, 2.5), WALL_PANEL, rot=(0, 0, math.radians(5.0)), bevel=0.012)
add_box("LeftPanel_1", (-4.30, 0.6, 1.55), (0.06, 1.6, 2.5), WALL_PANEL, rot=(0, 0, math.radians(5.0)), bevel=0.012)
# right wall leaning outward
add_box("Wall_Right", (4.82, 0.1, 1.6), (0.28, 8.8, 3.2), WALL, rot=(0, 0, math.radians(-6.0)))
for i, y in enumerate([-2.4, -0.4, 1.6]):
    add_box(f"RightPanel_{i}", (4.64, y, 1.55), (0.06, 1.7, 2.5), WALL_PANEL, rot=(0, 0, math.radians(-6.0)), bevel=0.012)
# front low wall
add_box("Wall_FrontLow", (0, -4.3, 0.35), (10.4, 0.22, 0.7), WALL)

# skirting boards
add_box("Skirting_Back", (0, 3.58, 0.12), (10.0, 0.05, 0.24), STEEL_DARK)
add_box("Skirting_Right", (4.62, 0, 0.12), (0.05, 8.0, 0.24), STEEL_DARK, rot=(0, 0, math.radians(-6.0)))
add_box("Skirting_Left", (-4.45, 0, 0.12), (0.05, 8.0, 0.24), STEEL_DARK, rot=(0, 0, math.radians(5.0)))

# ceiling beams / pipes / ducts
for i, x in enumerate([-3.3, -1.65, 0.0, 1.65, 3.3]):
    add_box(f"Beam_{i}", (x, 0.1, 3.02), (0.16, 8.2, 0.24), STEEL_DARK, rot=(0, 0, math.radians(2.0 if i % 2 else -1.5)), bevel=0.01)
for i, y in enumerate([-2.6, -0.6, 1.4, 3.0]):
    add_cyl(f"Pipe_{i}", (-0.1, y, 2.80), 0.07, 9.8, STEEL, rot=(0, math.radians(90), 0))
    for j in range(4):
        add_cyl(f"PipeFlange_{i}_{j}", (-4.2 + j * 2.8, y, 2.80), 0.105, 0.05, STEEL_DARK, rot=(0, math.radians(90), 0))
# duct
add_box("Duct", (1.2, 2.9, 2.62), (6.5, 0.55, 0.42), STEEL, rot=(0, 0, math.radians(1)), bevel=0.02)
for i in range(5):
    add_box(f"DuctSeam_{i}", (-1.8 + i * 1.5, 2.9, 2.62), (0.05, 0.60, 0.46), STEEL_DARK, rot=(0, 0, math.radians(1)))
# cable tray
add_box("CableTray", (-1.6, -2.8, 2.72), (5.2, 0.28, 0.06), STEEL_DARK)
for i in range(3):
    cable(f"TrayCable_{i}", [(-4.2, -2.8 + i * 0.07, 2.76), (-2.0, -2.8 + i * 0.07, 2.76), (0.8, -2.8 + i * 0.07, 2.76)], 0.02, STEEL_DARK)

# ---------------------------------------------------------------- floor detail
# tile grid on the metro patch (under door B)
for i in range(6):
    for j in range(5):
        tx = -0.35 + i * 0.38
        ty = -0.35 + j * 0.38
        if (i, j) in ((0, 0), (5, 4)):
            continue
        add_box(f"TileB_{i}_{j}", (tx, ty, 0.018), (0.36, 0.36, 0.03), TILE,
                rot=(0, 0, math.radians(random.uniform(-1.2, 1.2))), bevel=0.006)
# factory steel plate patch
add_box("Plate_Factory", (-2.95, -0.15, 0.02), (1.9, 1.6, 0.035), STEEL_DARK, rot=(0, 0, math.radians(7)), bevel=0.01)
for i in range(8):
    a = i * math.pi / 4
    add_cyl(f"PlateBolt_{i}", (-2.95 + math.cos(a) * 0.82, -0.15 + math.sin(a) * 0.68, 0.045), 0.03, 0.02, STEEL)
# floor drain with bars
add_cyl("Drain_Ring", (1.3, -1.0, 0.012), 0.28, 0.02, STEEL_DARK)
add_cyl("Drain_Hole", (1.3, -1.0, 0.02), 0.22, 0.015, GROUT)
for i in range(6):
    add_box(f"DrainBar_{i}", (1.3 - 0.18 + i * 0.072, -1.0, 0.03), (0.022, 0.42, 0.02), STEEL)
# hazard floor tape strips near doors
add_box("Hazard_1", (-3.4, 2.0, 0.012), (0.14, 1.8, 0.02), AMBER, rot=(0, 0, math.radians(85)))
add_box("Hazard_2", (0.5, -0.9, 0.012), (1.8, 0.10, 0.02), AMBER, rot=(0, 0, math.radians(-3)))
# floor cracks (thin dark strips)
for i, pts in enumerate([
    [(-1.0, -3.2), (-0.5, -2.6), (-0.7, -2.0), (-0.2, -1.5)],
    [(1.8, 0.8), (2.2, 1.2), (2.0, 1.8), (2.6, 2.2)],
]):
    for j in range(len(pts) - 1):
        x1, y1 = pts[j]
        x2, y2 = pts[j + 1]
        mx, my = (x1 + x2) / 2, (y1 + y2) / 2
        length = math.hypot(x2 - x1, y2 - y1)
        ang = math.atan2(y2 - y1, x2 - x1)
        add_box(f"Crack_{i}_{j}", (mx, my, 0.008), (length, 0.018, 0.006), GROUT, rot=(0, 0, ang))

# ---------------------------------------------------------------- door builder (detailed)
def build_door(name, loc, rot_z, ajar_deg=18.0, frame=True, height=2.3, width=1.1, emit_mat=CYAN, sunk=0.0):
    parent = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(parent)
    parent.location = loc
    parent.rotation_euler = (0, 0, math.radians(rot_z))

    def child_box(cname, cloc, csize, cmat, crot=(0, 0, 0), bevel=0.0):
        ob = add_box(f"{name}_{cname}", cloc, csize, cmat, crot, bevel)
        ob.parent = parent
        return ob

    def child_cyl(cname, cloc, r, d, cmat, crot=(0, 0, 0)):
        ob = add_cyl(f"{name}_{cname}", cloc, r, d, cmat, crot)
        ob.parent = parent
        return ob

    z0 = -sunk
    if frame:
        # outer frame (thicker, stepped)
        child_box("PostL", (-width * 0.5 - 0.10, 0, z0 + height * 0.5), (0.20, 0.34, height + 0.14), CLAY, bevel=0.015)
        child_box("PostR", (width * 0.5 + 0.10, 0, z0 + height * 0.5), (0.20, 0.34, height + 0.14), CLAY, bevel=0.015)
        child_box("Lintel", (0, 0, z0 + height + 0.09), (width + 0.40, 0.38, 0.20), CLAY, bevel=0.015)
        # inner stepped trim
        child_box("TrimL", (-width * 0.5 - 0.02, -0.17, z0 + height * 0.5), (0.06, 0.06, height), STEEL_DARK)
        child_box("TrimR", (width * 0.5 + 0.02, -0.17, z0 + height * 0.5), (0.06, 0.06, height), STEEL_DARK)
        # bolts on posts
        for side in (-1, 1):
            for k in range(4):
                child_cyl(f"Bolt_{side}_{k}", (side * (width * 0.5 + 0.10), -0.18, z0 + 0.35 + k * 0.55), 0.022, 0.03, STEEL_DARK,
                          crot=(math.radians(90), 0, 0))
        # base plates
        child_box("BaseL", (-width * 0.5 - 0.10, 0, z0 + 0.03), (0.30, 0.42, 0.06), STEEL_DARK, bevel=0.008)
        child_box("BaseR", (width * 0.5 + 0.10, 0, z0 + 0.03), (0.30, 0.42, 0.06), STEEL_DARK, bevel=0.008)
    # glowing opening
    glow = add_plane(f"{name}_Glow", (0, 0.12, z0 + height * 0.5), (width * 0.92, height * 0.94, 1), emit_mat, rot=(math.radians(90), 0, 0))
    glow.parent = parent
    # hinges + leaf
    hinge = bpy.data.objects.new(f"{name}_Hinge", None)
    bpy.context.collection.objects.link(hinge)
    hinge.parent = parent
    hinge.location = (-width * 0.5, 0, z0)
    hinge.rotation_euler = (0, 0, math.radians(ajar_deg))
    leaf = add_box(f"{name}_Leaf", (width * 0.5, 0.02, height * 0.5), (width, 0.08, height * 0.98), CLAY_MID, bevel=0.012)
    leaf.parent = hinge
    # leaf details: recessed panels, kick plate, handle, hinges, label plate
    p1 = add_box(f"{name}_PanelTop", (width * 0.5, -0.026, height * 0.66), (width * 0.68, 0.012, height * 0.34), CLAY, bevel=0.008)
    p1.parent = hinge
    p2 = add_box(f"{name}_PanelBottom", (width * 0.5, -0.026, height * 0.30), (width * 0.68, 0.012, height * 0.30), CLAY, bevel=0.008)
    p2.parent = hinge
    kick = add_box(f"{name}_KickPlate", (width * 0.5, -0.03, 0.13), (width * 0.94, 0.014, 0.22), STEEL_DARK)
    kick.parent = hinge
    label = add_box(f"{name}_Label", (width * 0.5, -0.032, height * 0.80), (0.34, 0.012, 0.09), STEEL)
    label.parent = hinge
    knob = child_cyl(f"{name}_Knob", (width * 0.86, -0.10, 1.05), 0.032, 0.14, ORANGE, crot=(math.radians(90), 0, 0))
    knob.parent = hinge
    # hinges (on the left edge of leaf)
    for k in range(3):
        h = add_cyl(f"{name}_HingePin_{k}", (0.02, -0.02, 0.45 + k * 0.72), 0.028, 0.16, STEEL_DARK)
        h.parent = hinge
    # door status lamp above frame
    lamp = add_box(f"{name}_TopLamp", (0, -0.20, z0 + height + 0.26), (0.26, 0.06, 0.07), emit_mat)
    lamp.parent = parent
    return parent

# A: embedded in left wall with concrete scar + rebar
doorA = build_door("DoorA_Metro", (-3.92, 2.05, 0.0), rot_z=95.0, ajar_deg=15.0, emit_mat=CYAN)
# concrete scar chunks around door A
for i, (dy, dz, sy, sz, rz) in enumerate([
    (-0.62, 1.55, 0.42, 1.3, 4), (0.68, 1.65, 0.38, 1.1, -6),
    (-0.48, 2.55, 0.85, 0.30, 2), (0.52, 2.58, 0.75, 0.28, -3),
    (-0.85, 0.95, 0.28, 0.5, 8), (0.86, 1.05, 0.26, 0.6, -9),
]):
    ob = add_box(f"ScarA_{i}", (0, 0, 0), (0.22, sy, sz), CLAY_MID, rot=(0, 0, 0), bevel=0.02)
    ob.location = (-3.90 + random.uniform(-0.02, 0.05), 2.05 + dy, dz)
    ob.rotation_euler = (math.radians(rz), 0, math.radians(95))
# rebar sticking out of the scar
for i, (dy, dz, rx, ry, rz) in enumerate([
    (-0.75, 2.25, 0.3, 0.8, 0.4), (-0.55, 2.72, -0.4, 0.5, -0.3),
    (0.72, 2.35, 0.2, -0.6, 0.5), (0.60, 1.35, 0.5, 0.3, -0.4),
]):
    add_cyl(f"RebarA_{i}", (-3.82, 2.05 + dy, dz), 0.014, 0.45, RUST, rot=(rx, ry, rz))
# torn hazard tape across door A
add_box("TapeA_1", (-3.78, 2.12, 1.12), (0.02, 1.0, 0.11), AMBER, rot=(math.radians(12), 0, math.radians(95)))
add_box("TapeA_2", (-3.78, 2.22, 1.22), (0.02, 0.5, 0.11), AMBER, rot=(math.radians(-18), 0, math.radians(95)))
# cables from door A to floor
cable("DoorA_Cable1", [(-3.85, 2.05, 0.35), (-3.7, 1.7, 0.06), (-3.2, 1.2, 0.04), (-2.6, 0.9, 0.04)], 0.025, STEEL_DARK, sag=0.05)
cable("DoorA_Cable2", [(-3.85, 2.05, 2.35), (-3.5, 2.4, 2.6), (-2.6, 2.8, 2.55), (-1.8, 3.2, 2.5)], 0.02, STEEL_DARK)

# B: freestanding door in the middle
doorB = build_door("DoorB_Factory", (0.55, 0.65, 0.0), rot_z=180.0, ajar_deg=-27.0, emit_mat=ORANGE)
# extra base anchors + debris around B
for i in range(6):
    a = random.uniform(0, math.tau)
    r = random.uniform(0.9, 1.45)
    add_box(f"DebrisB_{i}", (0.55 + math.cos(a) * r, 0.65 + math.sin(a) * r * 0.8, 0.04),
            (random.uniform(0.08, 0.2), random.uniform(0.06, 0.16), 0.05), CLAY_DARK,
            rot=(random.uniform(-0.1, 0.1), random.uniform(-0.1, 0.1), random.uniform(0, 3)), bevel=0.008)
# torn paper scraps near B
for i in range(4):
    add_box(f"PaperB_{i}", (0.55 + random.uniform(-1.0, 1.0), 0.65 + random.uniform(-0.9, 0.9), 0.02),
            (0.16, 0.22, 0.006), PAPER, rot=(0, 0, random.uniform(0, 3)))
# orange smoke wisps: thin vertical curves inside doorway
for i in range(3):
    cable(f"SmokeB_{i}", [(0.4 + i * 0.12, 0.68, 0.1), (0.38 + i * 0.14, 0.62, 0.8), (0.45 + i * 0.1, 0.58, 1.5), (0.4 + i * 0.13, 0.62, 2.1)], 0.012, ORANGE, sag=0.05)

# C: sunk into floor / water
doorC = build_door("DoorC_Flooded", (3.15, 2.45, 0.0), rot_z=205.0, ajar_deg=52.0, emit_mat=GREEN, sunk=0.58)
# fallen leaf leaning
add_box("DoorC_FallenLeaf", (3.95, 1.9, 0.36), (1.05, 0.08, 1.55), CLAY_MID,
        rot=(math.radians(16), math.radians(-30), math.radians(42)), bevel=0.012)
# water plane with slight ripple ring
add_plane("Water", (3.05, 2.35, 0.05), (3.1, 2.4, 1), WATER, rot=(0, 0, math.radians(14)))
for i in range(3):
    add_torus(f"Ripple_{i}", (3.15, 2.45, 0.052 + i * 0.002), 0.35 + i * 0.22, 0.006, WATER, rot=(0, 0, math.radians(14)))
# reeds and moss clumps
for i in range(12):
    a = random.uniform(0, math.tau)
    r = random.uniform(0.6, 1.35)
    add_cyl(f"Reed_{i}", (3.15 + math.cos(a) * r, 2.45 + math.sin(a) * r * 0.8, 0.16),
            random.uniform(0.01, 0.022), random.uniform(0.18, 0.42), CLAY_DARK,
            rot=(random.uniform(-0.3, 0.3), random.uniform(-0.3, 0.3), 0))
for i in range(6):
    add_sphere(f"Moss_{i}", (3.15 + random.uniform(-1.3, 1.3), 2.45 + random.uniform(-1.0, 1.0), 0.05), random.uniform(0.08, 0.18), MOSS)
# wet floor patches around C
for i in range(4):
    add_plane(f"WetPatch_{i}", (3.0 + random.uniform(-1.5, 1.5), 2.1 + random.uniform(-1.2, 1.2), 0.056),
              (random.uniform(0.4, 1.0), random.uniform(0.3, 0.8), 1), WATER, rot=(0, 0, random.uniform(0, 3)))

# D: chalk ghost door on back wall
gx, gy = -1.45, 3.58
for i, (cx, cz, sx, sz) in enumerate([(-0.52, 1.1, 0.03, 2.2), (0.52, 1.1, 0.03, 2.2), (0.0, 2.2, 1.07, 0.03)]):
    add_box(f"ChalkDoor_{i}", (gx + cx, gy - 0.05, cz), (sx, 0.02, sz), CHALK)
add_text("ChalkNote", "not here yesterday", (gx, gy - 0.06, 2.52), (math.radians(90), 0, 0), 0.15, CHALK)
# damp stain under chalk door
add_plane("ChalkDamp", (gx, gy - 0.03, 0.05), (1.4, 0.5, 1), GROUT, rot=(math.radians(90), 0, 0))

# ---------------------------------------------------------------- equipment: charging alcove
cx, cy = 3.6, 3.1
add_box("Alcove_Back", (cx, cy + 0.38, 1.3), (1.75, 0.14, 2.6), CLAY)
add_box("Alcove_L", (cx - 0.86, cy, 1.3), (0.14, 0.95, 2.6), CLAY, bevel=0.012)
add_box("Alcove_R", (cx + 0.86, cy, 1.3), (0.14, 0.95, 2.6), CLAY, bevel=0.012)
add_box("Alcove_Top", (cx, cy, 2.62), (1.9, 1.0, 0.14), CLAY, bevel=0.015)
add_box("Alcove_Base", (cx, cy, 0.14), (1.75, 0.95, 0.28), STEEL_DARK, bevel=0.015)
add_box("Alcove_BackPanel", (cx, cy + 0.30, 1.45), (1.35, 0.05, 1.7), CLAY_MID, bevel=0.01)
# interior: charging clamps / cables / screen / vent / strip light
add_box("Alcove_LightStrip", (cx - 0.76, cy - 0.45, 1.4), (0.05, 0.05, 1.7), CYAN)
add_box("Alcove_Screen", (cx + 0.45, cy - 0.47, 1.5), (0.42, 0.05, 0.34), STEEL_DARK)
add_box("Alcove_ScreenGlow", (cx + 0.45, cy - 0.50, 1.5), (0.34, 0.02, 0.24), CYAN)
add_box("Alcove_Vent", (cx, cy + 0.20, 2.25), (1.0, 0.06, 0.35), STEEL_DARK)
for i in range(6):
    add_box(f"Alcove_VentSlat_{i}", (cx - 0.4 + i * 0.16, cy + 0.15, 2.25), (0.07, 0.03, 0.30), CLAY_DARK)
for i, x in enumerate([cx - 0.42, cx + 0.42]):
    add_cyl(f"Alcove_Clamp_{i}", (x, cy + 0.05, 1.35), 0.07, 0.42, STEEL, rot=(math.radians(90), 0, 0))
cable("Alcove_Cable1", [(cx - 0.4, cy - 0.3, 0.9), (cx - 0.2, cy - 0.7, 0.05), (cx + 0.5, cy - 1.1, 0.04)], 0.03, STEEL_DARK, sag=0.06)
cable("Alcove_Cable2", [(cx + 0.5, cy + 0.1, 2.1), (cx + 0.9, cy + 0.2, 2.7), (cx + 1.6, cy + 0.1, 2.75)], 0.02, STEEL_DARK)

# ---------------------------------------------------------------- equipment: containment table
tx, ty, trot = 2.55, -1.45, math.radians(-8)
add_box("ContainTable_Top", (tx, ty, 0.86), (1.65, 0.9, 0.08), CLAY, rot=(0, 0, trot), bevel=0.012)
add_box("ContainTable_Apron", (tx, ty, 0.78), (1.45, 0.72, 0.10), STEEL_DARK, rot=(0, 0, trot))
for i, (ox, oy) in enumerate([(-0.68, -0.34), (0.68, -0.34), (-0.68, 0.34), (0.68, 0.34)]):
    add_box(f"ContainTable_Leg_{i}", (tx + ox, ty + oy, 0.42), (0.09, 0.09, 0.84), STEEL_DARK, rot=(0, 0, trot), bevel=0.008)
add_box("ContainTable_Shelf", (tx, ty, 0.36), (1.3, 0.65, 0.05), CLAY_MID, rot=(0, 0, trot))
# specimen case
add_box("Specimen_Base", (tx - 0.15, ty, 0.94), (0.58, 0.46, 0.10), STEEL_DARK, rot=(0, 0, trot), bevel=0.01)
add_box("Specimen_Case", (tx - 0.15, ty, 1.20), (0.5, 0.38, 0.46), GLASS, rot=(0, 0, trot))
add_box("Specimen_Core", (tx - 0.15, ty, 1.17), (0.18, 0.15, 0.24), CYAN, rot=(0, 0, trot))
add_cyl("Specimen_LampArm", (tx + 0.45, ty + 0.25, 1.25), 0.025, 0.7, STEEL_DARK)
add_cyl("Specimen_LampHead", (tx + 0.38, ty + 0.12, 1.58), 0.09, 0.12, CYAN, rot=(math.radians(35), 0, 0))
# tools on table
add_box("Tool_Tray", (tx + 0.35, ty - 0.18, 0.92), (0.42, 0.28, 0.04), STEEL, rot=(0, 0, trot))
for i in range(4):
    add_cyl(f"Tool_{i}", (tx + 0.22 + i * 0.08, ty - 0.18, 0.95), 0.015, 0.22, STEEL_DARK, rot=(0, math.radians(90), trot))
add_box("Tablet_1", (tx - 0.45, ty - 0.25, 0.91), (0.24, 0.16, 0.02), STEEL_DARK, rot=(0, 0, trot + 0.3))
add_box("Tablet_1_Glow", (tx - 0.45, ty - 0.25, 0.925), (0.2, 0.12, 0.006), CYAN, rot=(0, 0, trot + 0.3))

# ---------------------------------------------------------------- equipment: terminal desk
dx, dy, drot = -2.0, 0.75, math.radians(16)
add_box("Desk_Top", (dx, dy, 0.76), (1.35, 0.68, 0.07), CLAY, rot=(0, 0, drot), bevel=0.01)
add_box("Desk_Drawer", (dx + 0.35, dy + 0.05, 0.55), (0.45, 0.55, 0.3), STEEL_DARK, rot=(0, 0, drot), bevel=0.01)
for i, (ox, oy) in enumerate([(-0.58, -0.27), (0.58, -0.27), (-0.58, 0.27), (0.58, 0.27)]):
    add_box(f"Desk_Leg_{i}", (dx + ox, dy + oy, 0.38), (0.07, 0.07, 0.76), STEEL_DARK, rot=(0, 0, drot))
# CRT with details
add_box("CRT_Body", (dx - 0.10, dy + 0.04, 1.08), (0.55, 0.44, 0.45), CLAY_MID, rot=(0, 0, drot), bevel=0.03)
add_box("CRT_Bezel", (dx - 0.10, dy - 0.18, 1.09), (0.42, 0.05, 0.36), STEEL_DARK, rot=(0, 0, drot), bevel=0.01)
add_box("CRT_Screen", (dx - 0.10, dy - 0.215, 1.09), (0.34, 0.02, 0.28), CYAN, rot=(0, 0, drot))
add_box("CRT_Stand", (dx - 0.10, dy + 0.04, 0.83), (0.28, 0.24, 0.08), STEEL_DARK, rot=(0, 0, drot))
add_box("Desk_Keyboard", (dx + 0.18, dy - 0.12, 0.82), (0.46, 0.17, 0.035), STEEL_DARK, rot=(0, 0, drot), bevel=0.008)
for i in range(4):
    add_box(f"KeyRow_{i}", (dx + 0.18, dy - 0.16 + i * 0.035, 0.842), (0.40, 0.022, 0.012), CLAY_MID, rot=(0, 0, drot))
add_cyl("Mug", (dx - 0.58, dy - 0.18, 0.87), 0.045, 0.11, CLAY)
for i in range(3):
    add_box(f"PaperDesk_{i}", (dx + 0.5 + random.uniform(-0.1, 0.1), dy + 0.15 + random.uniform(-0.1, 0.1), 0.80 + i * 0.006),
            (0.22, 0.30, 0.005), PAPER, rot=(0, 0, drot + random.uniform(-0.3, 0.3)))
cable("Desk_Cable1", [(dx - 0.1, dy + 0.1, 1.0), (dx - 0.2, dy + 0.4, 0.5), (dx - 0.4, dy + 0.7, 0.04), (dx - 1.0, dy + 0.4, 0.04)], 0.022, STEEL_DARK, sag=0.05)

# ---------------------------------------------------------------- equipment: salvage shop shelves
sx, sy, srot = 3.65, -0.15, math.radians(-8)
add_box("Shop_Back", (sx + 0.05, sy, 1.05), (1.85, 0.10, 2.05), CLAY_MID, rot=(0, 0, srot), bevel=0.01)
for i, z in enumerate([0.28, 0.78, 1.28, 1.76]):
    add_box(f"Shop_Shelf_{i}", (sx, sy, z), (1.78, 0.48, 0.055), CLAY, rot=(0, 0, srot), bevel=0.008)
    add_box(f"Shop_ShelfEdge_{i}", (sx, sy - 0.25, z + 0.04), (1.78, 0.03, 0.07), STEEL_DARK, rot=(0, 0, srot))
for side in (-1, 1):
    add_box(f"Shop_Side_{side}", (sx + side * 0.88, sy, 1.05), (0.06, 0.5, 2.05), STEEL_DARK, rot=(0, 0, srot), bevel=0.008)
for i in range(14):
    shelf_z = random.choice([0.28, 0.78, 1.28, 1.76]) + 0.12
    ox = random.uniform(-0.72, 0.72)
    item = random.choice(["box", "cyl", "box"])
    if item == "box":
        add_box(f"ShopItem_{i}", (sx + ox, sy - 0.08, shelf_z + random.uniform(0.05, 0.12)),
                (random.uniform(0.12, 0.26), random.uniform(0.16, 0.28), random.uniform(0.16, 0.34)),
                random.choice([CLAY, CLAY_DARK, CLAY_MID, RUST]), rot=(0, 0, srot + random.uniform(-0.2, 0.2)), bevel=0.01)
    else:
        add_cyl(f"ShopItem_{i}", (sx + ox, sy - 0.08, shelf_z + 0.12), random.uniform(0.06, 0.09), random.uniform(0.18, 0.28),
                random.choice([CLAY, STEEL, RUST]))
# price tags
for i in range(5):
    add_box(f"ShopTag_{i}", (sx - 0.6 + i * 0.3, sy - 0.27, random.choice([0.86, 1.36, 1.84])), (0.08, 0.012, 0.05), AMBER, rot=(0, 0, srot))

# ---------------------------------------------------------------- clutter: crates, barrels, toolbox, extinguisher, spool
add_box("Crate_1", (-2.8, -1.6, 0.34), (0.8, 0.7, 0.68), CLAY_MID, rot=(0, 0, math.radians(14)), bevel=0.02)
add_box("Crate_1_Band", (-2.8, -1.6, 0.34), (0.82, 0.08, 0.70), STEEL_DARK, rot=(0, 0, math.radians(14)))
add_box("Crate_2", (-2.65, -1.4, 0.90), (0.55, 0.5, 0.44), CLAY, rot=(0, 0, math.radians(-8)), bevel=0.02)
add_box("Crate_3", (4.0, 1.25, 0.28), (0.65, 0.55, 0.56), CLAY_DARK, rot=(0, 0, math.radians(32)), bevel=0.02)
add_box("Crate_4", (-0.4, 2.9, 0.30), (0.7, 0.55, 0.6), CLAY_MID, rot=(0, 0, math.radians(-12)), bevel=0.02)
# barrel
add_cyl("Barrel_1", (-3.55, -2.4, 0.45), 0.30, 0.9, STEEL_DARK, verts=28)
for z in (0.18, 0.72):
    add_torus(f"BarrelRing_{z}", (-3.55, -2.4, z), 0.30, 0.025, STEEL)
add_cyl("Barrel_2", (-3.55, -3.05, 0.45), 0.30, 0.9, RUST, verts=28)
# toolbox
add_box("Toolbox", (1.35, -2.35, 0.16), (0.55, 0.28, 0.28), STEEL, rot=(0, 0, math.radians(-22)), bevel=0.02)
add_box("Toolbox_Handle", (1.35, -2.35, 0.33), (0.26, 0.04, 0.05), STEEL_DARK, rot=(0, 0, math.radians(-22)))
# fire extinguisher on wall
add_cyl("Extinguisher", (4.55, 1.1, 0.75), 0.09, 0.52, RUST, verts=20)
add_cyl("Extinguisher_Top", (4.55, 1.1, 1.04), 0.045, 0.12, STEEL_DARK)
add_box("Extinguisher_Bracket", (4.68, 1.1, 0.85), (0.08, 0.16, 0.3), STEEL_DARK)
# cable spool
add_cyl("Spool_1", (0.55, -2.75, 0.30), 0.30, 0.44, CLAY_MID, rot=(math.radians(90), 0, math.radians(20)), verts=28)
add_cyl("Spool_1_Hub", (0.55, -2.75, 0.30), 0.13, 0.50, STEEL_DARK, rot=(math.radians(90), 0, math.radians(20)))
for i in range(3):
    add_torus(f"SpoolWrap_{i}", (0.55, -2.75 + (i - 1) * 0.06, 0.30), 0.30, 0.035, STEEL_DARK, rot=(math.radians(90), 0, math.radians(20)))
# electrical box on right wall
add_box("ElecBox", (4.55, 2.05, 1.6), (0.12, 0.5, 0.7), STEEL, rot=(0, 0, math.radians(-6)), bevel=0.01)
add_box("ElecBox_Lamp", (4.47, 2.05, 1.85), (0.02, 0.06, 0.06), ORANGE)
# wall vent on back wall
add_box("BackVent", (2.6, 3.54, 2.35), (0.9, 0.08, 0.55), STEEL_DARK, bevel=0.01)
for i in range(5):
    add_box(f"BackVentSlat_{i}", (2.6, 3.49, 2.18 + i * 0.09), (0.8, 0.04, 0.035), CLAY_MID)
# posters / notices on walls
for i, (px, py, pz, w, h, rz) in enumerate([
    (-2.7, 3.56, 1.85, 0.42, 0.56, 0), (1.9, 3.56, 1.9, 0.36, 0.5, 0), (-3.95, -0.9, 1.7, 0.4, 0.55, 95)
]):
    add_box(f"Notice_{i}", (px, py, pz), (w, 0.015, h), PAPER, rot=(0, 0, math.radians(rz)))
    add_box(f"NoticeLine_{i}", (px, py - 0.02 if rz == 0 else py, pz + 0.1), (w * 0.7, 0.01, 0.025), STEEL_DARK,
            rot=(0, 0, math.radians(rz)))
# ceiling hanging lamps (3)
for i, (lx, ly, drop) in enumerate([(-0.2, -0.5, 0.55), (-2.6, 1.6, 0.75), (2.2, -0.9, 0.85)]):
    add_cyl(f"LampCord_{i}", (lx, ly, 3.0 - drop * 0.5), 0.014, drop, STEEL_DARK)
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=0.34, radius2=0.10, depth=0.28, location=(lx, ly, 3.0 - drop - 0.14))
    shade = bpy.context.active_object
    shade.name = f"LampShade_{i}"
    shade.data.materials.append(CLAY)
    add_cyl(f"LampBulb_{i}", (lx, ly, 3.0 - drop - 0.27), 0.09, 0.07, CYAN if i == 0 else AMBER)
# loose floor cables
cable("FloorCable_1", [(-2.2, 0.6, 0.03), (-1.4, 0.1, 0.03), (-0.4, 0.2, 0.03), (0.4, 0.4, 0.03)], 0.025, STEEL_DARK)
cable("FloorCable_2", [(1.2, -2.6, 0.03), (1.8, -2.0, 0.03), (2.4, -1.7, 0.03), (2.6, -1.3, 0.03)], 0.022, STEEL_DARK)
cable("FloorCable_3", [(3.0, 2.1, 0.03), (2.4, 1.7, 0.03), (1.6, 1.2, 0.03), (0.9, 0.9, 0.03)], 0.02, STEEL_DARK)
cable("FloorCable_4", [(-0.4, -3.0, 0.03), (0.0, -2.2, 0.03), (0.9, -1.8, 0.03), (1.5, -1.5, 0.03)], 0.02, STEEL_DARK)

# ---------------------------------------------------------------- lighting
world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.012, 0.018, 0.026, 1)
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

area_light("Key_Main", (-0.2, -0.5, 2.35), 85, 0.9, (0.82, 0.92, 1.0), (-0.2, -0.5, 0))
area_light("Key_Left", (-2.6, 1.5, 2.15), 50, 0.9, (1.0, 0.86, 0.68), (-2.6, 1.6, 0.6))
area_light("Key_Right", (2.2, -1.0, 2.05), 50, 0.9, (0.82, 0.92, 1.0), (2.2, -0.9, 0.6))
area_light("Fill_Entry", (0.0, -3.6, 2.3), 30, 3.0, (0.6, 0.74, 1.0), (0, 0.5, 1.0))
area_light("Rim_Cyan_A", (-3.1, 2.0, 1.3), 26, 0.8, (0.25, 0.85, 1.0), (-1.0, 1.0, 1.0))
area_light("Rim_Orange_B", (0.55, 0.9, 1.5), 28, 0.8, (1.0, 0.42, 0.15), (0.55, 0.2, 1.0))
area_light("Rim_Green_C", (3.1, 2.2, 1.0), 22, 0.9, (0.45, 0.9, 0.8), (2.0, 1.2, 0.8))
area_light("Back_Wash", (1.2, 3.3, 2.6), 28, 2.0, (0.7, 0.8, 0.9), (0, 0, 1.0))

# ---------------------------------------------------------------- render settings
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
try:
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    try:
        scene.view_settings.look = "Medium High Contrast"
    except Exception:
        pass
scene.view_settings.exposure = -0.45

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
    ("01_entry_view", make_camera("Cam_Entry", (-1.35, -3.55, 1.62), (0.25, 1.2, 1.1), lens=18.0)),
    ("02_doorB_center", make_camera("Cam_Center", (-2.4, -2.3, 1.65), (0.55, 0.8, 1.05), lens=24.0)),
    ("03_doorA_scar", make_camera("Cam_DoorA", (-0.7, 2.55, 1.5), (-3.9, 2.0, 1.05), lens=20.0)),
    ("04_doorC_flooded", make_camera("Cam_Flooded", (1.3, -1.1, 1.6), (3.15, 2.35, 0.75), lens=21.0)),
    ("05_terminal_corner", make_camera("Cam_Terminal", (-0.45, -1.25, 1.5), (-2.05, 0.7, 0.95), lens=26.0)),
    ("06_top_plan", make_camera("Cam_Top", (0.1, 0.0, 13.0), (0.1, 0.0, 0.0), ortho=11.8)),
]

sun_data = bpy.data.lights.new("TopSun", "SUN")
sun_data.energy = 2.0
sun_data.color = (0.8, 0.9, 1.0)
sun = bpy.data.objects.new("TopSun", sun_data)
bpy.context.collection.objects.link(sun)
sun.rotation_euler = (math.radians(25), math.radians(10), 0)
sun.hide_render = True

only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for fname, cam in views:
    if only and not any(fname.startswith(o) for o in only):
        continue
    top = fname.startswith("06_")
    for ob in bpy.data.objects:
        if ob.name.startswith(("Beam_", "Pipe", "Duct", "CableTray", "TrayCable", "Lamp", "Wall_", "Skirting", "LeftPanel", "RightPanel", "BackPanel", "Alcove_Top", "Alcove_Back")):
            ob.hide_render = top
    sun.hide_render = not top
    scene.camera = cam
    scene.render.filepath = os.path.join(DET_DIR, fname + ".png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED:", scene.render.filepath)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_DIR, "lab-camp-detail.blend"))
print("DONE")
