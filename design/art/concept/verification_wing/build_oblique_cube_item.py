# -*- coding: utf-8 -*-
"""
《门阈行动》异常物道具「斜转核验魔方 / OBLIQUE-03」Blender 建模
与球形圆魔方迷宫同构的掌心尺寸球化 3×3×3 魔方，三色轴环标出横/纵/斜三种转法。
导出 FBX（Unity 2022 原生）与 GLB，另出渲染预览。
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector, Matrix

ROOT = r"C:/Users/xiaoming/Downloads/FYP"
OUT_DIR = os.path.join(ROOT, "design", "art", "concept", "verification_wing")
BLEND_OUT = os.path.join(ROOT, "BlenderSource", "FYP_ObliqueCube_Item.blend")
FBX_OUT = os.path.join(OUT_DIR, "FYP_ObliqueCube_Item.fbx")
GLB_OUT = os.path.join(OUT_DIR, "FYP_ObliqueCube_Item.glb")
PREVIEW_OUT = os.path.join(OUT_DIR, "preview_item.png")

R_OUT, R_IN, S, GAP = 0.14, 0.115, 0.10, 0.005

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)
scene = bpy.context.scene

def make_mat(name, color, metallic=0.15, roughness=0.5, emission=None, strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = strength
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m

MShell = make_mat("ITEM_Shell",   (0.82, 0.84, 0.82), 0.12, 0.58)
MSide  = make_mat("ITEM_Side",    (0.24, 0.28, 0.30), 0.35, 0.45)
MCyan  = make_mat("ITEM_Axis_H",  (0.25, 0.86, 0.94), 0.05, 0.30, (0.18, 0.80, 0.92), 2.0)
MGreen = make_mat("ITEM_Axis_V",  (0.25, 0.94, 0.45), 0.05, 0.30, (0.16, 0.88, 0.36), 1.8)
MAmber = make_mat("ITEM_Axis_D",  (0.98, 0.48, 0.14), 0.05, 0.35, (0.95, 0.40, 0.08), 1.8)
MCore  = make_mat("ITEM_Core",    (0.66, 0.56, 0.42), 0.10, 0.70)

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c
C_BODY = coll("01_魔方块")
C_AXIS = coll("02_三色轴环")
C_RIG  = coll("03_渲染")

def sph(p, R):
    return p.normalized() * R

def bm_to_obj(name, bm, mat, collection, bevel=0.0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(mat)
    for poly in mesh.polygons: poly.use_smooth = True
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel; mod.segments = 2
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj

def add_spherified_tile(bm, x0, x1, y0, y1, z0, z1, n=3):
    x0 += GAP/2; x1 -= GAP/2; y0 += GAP/2; y1 -= GAP/2; z0 += GAP/2; z1 -= GAP/2
    faces = [
        (Vector((x0,y0,z1)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,y1-y0,0))),
        (Vector((x1,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y0,z0)), Vector((0,y1-y0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y1,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),
        (Vector((x0,y0,z0)), Vector((x1-x0,0,0)), Vector((0,0,z1-z0))),
    ]
    og_all, ig_all = [], []
    for o, u, v in faces:
        og, ig = [], []
        for i in range(n + 1):
            ro, ri = [], []
            for j in range(n + 1):
                p = o + u * (i / n) + v * (j / n)
                ro.append(bm.verts.new(sph(p, R_OUT)))
                ri.append(bm.verts.new(sph(p, R_IN)))
            og.append(ro); ig.append(ri)
        og_all.append(og); ig_all.append(ig)
        for i in range(n):
            for j in range(n):
                bm.faces.new((og[i][j], og[i+1][j], og[i+1][j+1], og[i][j+1]))
                bm.faces.new((ig[i][j+1], ig[i+1][j+1], ig[i+1][j], ig[i][j]))
    for og, ig in zip(og_all, ig_all):
        for side in range(4):
            seq = ([(0,j) for j in range(n+1)] if side==0 else
                   [(n,j) for j in range(n+1)] if side==1 else
                   [(i,0) for i in range(n+1)] if side==2 else
                   [(i,n) for i in range(n+1)])
            for k in range(n):
                a, b = seq[k], seq[k+1]
                bm.faces.new((og[a[0]][a[1]], og[b[0]][b[1]], ig[b[0]][b[1]], ig[a[0]][a[1]]))

def add_torus(bm, center, axis, major, minor, segs=48, tube=8):
    axis = Vector(axis).normalized()
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized(); v = axis.cross(u).normalized()
    rings = []
    for i in range(segs):
        a = math.tau * i / segs
        radial = u * math.cos(a) + v * math.sin(a)
        c = Vector(center) + radial * major
        ring = []
        for j in range(tube):
            b = math.tau * j / tube
            ring.append(bm.verts.new(c + radial * (minor*math.cos(b)) + axis * (minor*math.sin(b))))
        rings.append(ring)
    for i in range(segs):
        ni = (i+1) % segs
        for j in range(tube):
            nj = (j+1) % tube
            bm.faces.new((rings[i][j], rings[ni][j], rings[ni][nj], rings[i][nj]))

edges = [-S, -S/3, S/3, S]
bm_shell, bm_diag = bmesh.new(), bmesh.new()
for ix in range(3):
    for iy in range(3):
        for iz in range(3):
            if ix == 1 and iy == 1 and iz == 1:
                continue
            cx = (edges[ix]+edges[ix+1])/2
            cy = (edges[iy]+edges[iy+1])/2
            cz = (edges[iz]+edges[iz+1])/2
            if (ix + iy + iz) % 4 == 0 and not (ix == 2 and iy == 2 and iz == 2):
                continue  # 镂空通道格
            target = bm_diag if abs(cx - cz) < 0.075 else bm_shell
            add_spherified_tile(target, edges[ix], edges[ix+1],
                                edges[iy], edges[iy+1], edges[iz], edges[iz+1], 5)
bm_to_obj("OBLIQUE03_主壳", bm_shell, MShell, C_BODY, 0.0015)
bm_to_obj("OBLIQUE03_斜切层", bm_diag, MCore, C_BODY, 0.0015)

bm_h, bm_v, bm_d = bmesh.new(), bmesh.new(), bmesh.new()
add_torus(bm_h, (0,0,0), (0,0,1), R_OUT+0.012, 0.004)
add_torus(bm_v, (0,0,0), (1,0,0), R_OUT+0.012, 0.004)
add_torus(bm_v, (0,0,0), (0,1,0), R_OUT+0.012, 0.004)
add_torus(bm_d, (0,0,0), (1,0,1), R_OUT+0.012, 0.005)
add_torus(bm_d, (0,0,0), (1,0,-1), R_OUT+0.012, 0.005)
bm_to_obj("轴环_横向Z", bm_h, MCyan, C_AXIS)
bm_to_obj("轴环_纵向XY", bm_v, MGreen, C_AXIS)
bm_to_obj("轴环_斜向45", bm_d, MAmber, C_AXIS)

# 渲染预览
world = bpy.data.worlds.new("ItemStudio")
scene.world = world; world.use_nodes = True
wnt = world.node_tree; wnt.nodes.clear()
wout = wnt.nodes.new("ShaderNodeOutputWorld")
wbg = wnt.nodes.new("ShaderNodeBackground")
wbg.inputs["Color"].default_value = (0.20, 0.23, 0.26, 1.0)
wbg.inputs["Strength"].default_value = 0.85
wnt.links.new(wbg.outputs["Background"], wout.inputs["Surface"])

def area_light(name, loc, energy, size):
    ld = bpy.data.lights.new(name, "AREA")
    ld.energy = energy; ld.shape = "RECTANGLE"; ld.size = size[0]; ld.size_y = size[1]
    o = bpy.data.objects.new(name, ld); C_RIG.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o
area_light("主光", (-0.4, -0.5, 0.6), 18, (0.5, 0.4))
area_light("辅光", (0.5, 0.2, 0.3), 9, (0.4, 0.4))

cd = bpy.data.cameras.new("相机_道具")
cd.type = "PERSP"; cd.lens = 65
cam = bpy.data.objects.new("相机_道具", cd)
C_RIG.objects.link(cam); cam.location = (0.34, -0.42, 0.28)
cam.rotation_euler = (Vector((0,0,0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"; scene.cycles.samples = 48; scene.cycles.use_denoising = True
scene.render.resolution_x = 900; scene.render.resolution_y = 900
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = PREVIEW_OUT
bpy.ops.render.render(write_still=True)

bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
bpy.ops.object.select_all(action="DESELECT")
for c in (C_BODY, C_AXIS):
    for o in c.objects:
        o.select_set(True)
bpy.ops.export_scene.fbx(filepath=FBX_OUT, use_selection=True, global_scale=1.0,
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE",
                         object_types={"MESH"}, bake_space_transform=False)
bpy.ops.export_scene.gltf(filepath=GLB_OUT, export_format="GLB", use_selection=True,
                          export_cameras=False, export_lights=False)
print("DONE", len(bpy.data.objects), "objects ->", FBX_OUT, GLB_OUT, PREVIEW_OUT)
