"""Blender headless export for player humanoid animation.

Source: Tripo-rigged GLB with original Mixamo-style bone names.
Output: FBX for Unity ModelImporter (animationType=Human, CreateFromThisModel).
Usage: blender -b -P blender_export_autorig_fbx.py -- [output.fbx]
"""
import os
import sys
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.join(ROOT, "production", "art", "noname", "tripo_source", "noname_tripo_rigged.glb")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0]) if argv else os.path.join(ROOT, "Temp", "noname_autorig.fbx")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
# Export only the character mesh; the Tripo rig also carries a helper Icosphere.
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith("tripo_node_585c")]
assert len(arm.data.bones) == 67 and len(meshes) == 1, (len(arm.data.bones), len(meshes))
print("BONES", len(arm.data.bones), "MESH", meshes[0].name, len(meshes[0].data.vertices))
bpy.ops.object.select_all(action="DESELECT")
for o in meshes + [arm]:
    o.select_set(True)
bpy.context.view_layer.objects.active = arm
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False, bake_anim=False, bake_space_transform=False,
    mesh_smooth_type="FACE", path_mode="COPY", embed_textures=True,
)
print("EXPORTED", OUT, os.path.getsize(OUT))
