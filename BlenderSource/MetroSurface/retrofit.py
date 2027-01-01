"""Build the station hardware in a private Scene. Run via Blender MCP or Blender -b -P.
The original hardparts export format uses Unity metres, +Y up. The fourth colour
byte selects a finish in MetroPlatform.shader. Each source owns a fresh namespace.
"""
from pathlib import Path
import bpy
import json
import random
import runpy

HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1] / "Library" / "MetroRetrofit"
SOURCES = ("guide", "power", "arcade", "tools", "audio", "archive", "salvage", "safety", "signals",
           "crossings", "rails", "island", "bays", "worksites", "baggage",
           "train", "interior", "bogies", "catwalk", "hallskin", "feeder", "trench", "way",
           "buffer", "fusebay", "switchwall", "piers", "lining")


def build(sources=SOURCES, save=True):
    prior = bpy.context.window.scene if bpy.context.window else None
    rng = random.getstate()
    stage = bpy.data.scenes.new("Metro | Platform 03")
    stage.unit_settings.system = 'METRIC'
    if prior:
        bpy.context.window.scene = stage
    else:
        bpy.context.window_manager.windows[0].scene = stage
    try:
        parts = {}
        repaint = runpy.run_path(str(HERE / "platform_paint.py"))["repaint"]
        groups = {}
        hardparts = HERE.parent / "MetroReverse" / "hardparts.py"
        for family in sources:
            filename = HERE / ("legacy_" + family + ".py")
            scope = dict(KEEP_BLENDER_SCENE=True, __file__=str(filename), __name__=family)
            exec(compile(hardparts.read_bytes(), str(hardparts), "exec"), scope)
            exec(compile(filename.read_bytes(), str(filename), "exec"), scope)
            for key, data in scope['geom'].items():
                if key in parts:
                    raise ValueError("Repeated mesh " + key)
                parts[key] = repaint(key, data)
                groups[key] = family

        # Compile once, so the Blender data blocks can share each finish.
        scope['geom'] = parts
        objects = scope['compile_parts']()
        counts = {}
        for key, obj in objects.items():
            m = obj.data
            if m.validate(verbose=True):
                raise ValueError("Invalid geometry " + key)
            m.calc_loop_triangles()
            counts[key] = len(m.loop_triangles)
        scope['export'](objects, OUTPUT)
        (OUTPUT / 'counts.json').write_text(json.dumps(counts, indent=2))

        if save:
            bake = runpy.run_path(str(HERE / "platform_contact.py"))["bake"]
            bake(objects, HERE / 'placement.json', OUTPUT / 'PlatformContact.png')
            # Layout is only for the .blend. Meshes in the binary files stay at
            # the exact local origin of their socket, including the pickup scales.
            layout(stage, objects, groups)
            bpy.data.libraries.write(str(HERE / 'Platform03.blend'), {stage},
                                     fake_user=True, compress=True)
        print("Platform 03:", sum(counts.values()), "triangles", counts)
    finally:
        if prior:
            bpy.context.window.scene = prior
        random.setstate(rng)
        # Remove only this build's data. No factory reset in an open artist file.
        blocks = set(stage.objects)
        meshes = {o.data for o in blocks if o.type == 'MESH'}
        materials = {s for mesh in meshes for s in mesh.materials}
        collections = set(stage.collection.children)
        bpy.data.batch_remove({stage} | blocks | meshes | materials | collections)


def layout(stage, objects, groups):
    """Reuse the Unity transforms, down to each cap, clock hand and far mesh.
    Center the Blender file at the station instead of its elevated world slot."""
    from mathutils import Matrix
    rows = json.loads((HERE / 'placement.json').read_text(encoding="utf-8-sig"))
    slots = {}
    for key, values in rows:
        slots.setdefault(key, []).append(Matrix([values[i:i+4] for i in range(0, 16, 4)]))

    basis = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
    world = Matrix.Diagonal((-1, 1, 1, 1)) @ basis @ Matrix.Translation((47.55, -94.034, -135.9))
    sets = {}
    for key, obj in objects.items():
        family = groups[key]
        if family not in sets:
            sets[family] = bpy.data.collections.new("03 / " + family.title())
            stage.collection.children.link(sets[family])
        mounts = slots['PlatformGuide' if family == "guide" else key]
        for i, m in enumerate(mounts):
            instance = obj if i == 0 else obj.copy()
            sets[family].objects.link(instance)
            instance["unity_key"] = key
            instance.matrix_world = world @ m @ basis.inverted()
            if key.endswith('Far'):
                instance.hide_viewport = instance.hide_render = True
        stage.collection.objects.unlink(obj)
    stage.display.shading.color_type = 'MATERIAL'
    stage.display.shading.show_cavity = True
    stage.display.shading.cavity_type = 'BOTH'
    stage.display.shading.show_shadows = True


if __name__ == "__main__":
    build()
