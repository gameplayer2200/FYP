"""Rebuild the Unity source packages from the open YF robot.blend in Blender 5.x.

Blender MCP: execute this script in a fresh namespace with __file__ set to its
absolute path, then call rebuild_source(). No file opening, saving, selection,
mode switch or Unity import is performed. Outputs stay in YF-Robot/work/07.
"""
from contextlib import contextmanager
from pathlib import Path
import gzip
import json
import math
import shutil
import struct
import tempfile

import bpy
from mathutils import Matrix


def export_player_shell(rig, sc, w7, bones7, geometry):
    import bpy, json
    saved=[]
    try:
        for ob in sc.objects:
            if ob.parent != rig or ob.parent_type != 'BONE' or ob.get('part')=='emote':continue
            # Keep the hand silhouette and thumb-pad geometry exact. Small fasteners
            # get one chamfer segment. Large enamel panels retain their rolled edges.
            if ob.parent_bone.startswith(('thumb.','index.','middle.','outer.','hand.')):continue
            mat=ob.active_material.name if ob.active_material else ''
            hero=any(t in mat for t in ('Engine enamel','Deep sea','Porcelain','fascia','patina','lime'))
            for m in ob.modifiers:
                if m.type != 'BEVEL':continue
                saved.append((m,m.segments,m.show_viewport))
                if hero or m.width>=.0016:m.segments=3 if m.width>=.00085 else 2
                elif m.width>=.001 or ob.parent_bone=='head' and m.width>=.0006:m.segments=2
                elif m.width>=.00063 or max(ob.dimensions)>=.060:m.segments=1
                else:m.show_viewport=False
        bpy.context.view_layer.update()
        out=geometry['export_geometry'](rig,sc,w7,bones7)
        (w7/'geometry.json').write_text(json.dumps(out, ensure_ascii=False,indent=2),encoding='utf8')
        return out
    finally:
        for m,s,on in saved:m.segments=s;m.show_viewport=on
        bpy.context.view_layer.update()


def pack_game_model(out_dir):
    import gzip, struct, shutil
    from pathlib import Path
    out_dir=Path(out_dir)
    with (out_dir/'motion.bin').open('rb') as src:
        magic,n=struct.unpack('<4si',src.read(8))
        assert magic==b'YFM1' and n==44
        for k in range(n):
            size=struct.unpack('<i',src.read(4))[0]
            assert 0<size<128
            src.read(size+16)
        length=src.tell()
        src.seek(0)
        header=src.read(length)
    with (out_dir/'YF.yfmesh').open('wb') as raw,gzip.GzipFile(filename='',mode='wb',fileobj=raw,compresslevel=6,mtime=0) as dst:
        dst.write(header)
        with (out_dir/'geometry.bin').open('rb') as src:shutil.copyfileobj(src,dst)
        ao=(out_dir/'ao.bin').read_bytes()
        with (out_dir/'geometry.bin').open('rb') as f:
            assert len(ao)==struct.unpack('<4siiii',f.read(20))[3]
        dst.write(b'AO01')
        dst.write(struct.pack('<i',len(ao)))
        dst.write(ao)
    return (out_dir/'YF.yfmesh').stat().st_size



class _Tool(dict):
    """Keep each sibling module isolated, including its own __file__."""
    def __getattr__(self, key):
        try:
            return self[key]
        except KeyError as exc:
            raise AttributeError(key) from exc


def _tool(path, **imports):
    scope = _Tool(__name__='yf07_' + path.stem, __file__=str(path), **imports)
    exec(compile(path.read_text(encoding='utf-8-sig'), str(path), 'exec'), scope)
    return scope


def _source():
    path = Path(bpy.data.filepath).resolve()
    if path.name != 'YF robot.blend' or not path.is_file():
        raise ValueError('Open YF-Robot/YF robot.blend in Blender first.')
    root = path.parent
    work = root / 'work' / '07'
    source = root / 'src' / 'unity07'
    if len(bpy.data.scenes) != 1 or bpy.context.scene != bpy.data.scenes[0]:
        raise ValueError('Expected just the open robot scene.')
    scene = bpy.context.scene
    rigs = [ob for ob in scene.objects if ob.type == 'ARMATURE']
    if len(rigs) != 1 or len(bpy.data.actions) != 33:
        raise ValueError('Expected one armature and 33 source actions.')
    rig = rigs[0]
    if rig.mode not in {'OBJECT', 'POSE'} or bpy.context.mode not in {'OBJECT', 'POSE'}:
        raise ValueError('Finish editing the active object before evaluating the shell.')
    if not rig.animation_data or rig.animation_data.use_tweak_mode:
        raise ValueError('Expected the Motion 06 rig outside NLA tweak mode.')
    if abs(scene.render.fps / scene.render.fps_base - 30.) > 1.e-6:
        raise ValueError('YF actions must be sampled at 30 fps.')
    actions = tuple(bpy.data.actions)
    audit = _tool(root / 'src' / 'motion06' / 'audit_file.py')
    report = dict(errors=[], warnings=[], actions=[])
    audit._structure(scene, rig, report)
    audit._leds(scene, rig, report)
    for action in actions:
        audit._clip(action.name, action, None, report)
    if report['errors']:
        raise ValueError('Invalid Motion 06 source: ' + ' | '.join(report['errors'][:6]))
    return source, work, scene, rig, actions


_CHANNELS = ('location', 'rotation_quaternion', 'rotation_euler', 'rotation_axis_angle', 'scale')
_BEVEL = ('show_viewport', 'show_render', 'segments', 'width', 'angle_limit', 'harden_normals')


@contextmanager
def _neutral(rig, scene):
    """Use the live graph only for the neutral geometry pass. No duplicate scene or mesh."""
    ad = rig.animation_data
    action, slot = ad.action, ad.action_slot
    settings = {k: getattr(ad, k) for k in
                ('use_nla', 'action_blend_type', 'action_extrapolation', 'action_influence')}
    frame = (scene.frame_current, scene.frame_subframe)
    props = {k: rig[k] for k in ('表情编号', '自动表情', '审查机位') if k in rig}
    if not {'表情编号', '自动表情'} <= props.keys():
        raise ValueError('Missing Motion 06 expression selectors.')
    bones = [(b, b.rotation_mode, {k: tuple(getattr(b, k)) for k in _CHANNELS})
             for b in rig.pose.bones]
    bevels = [(m, {k: getattr(m, k) for k in _BEVEL})
              for ob in scene.objects if ob.parent == rig
              for m in ob.modifiers if m.type == 'BEVEL']
    layer = bpy.context.view_layer
    try:
        if ad.use_nla:
            ad.use_nla = False
        ad.action = None
        for bone, _, _ in bones:
            bone.rotation_mode = 'QUATERNION'
            bone.matrix_basis = Matrix.Identity(4)
        rig['表情编号'] = 0
        rig['自动表情'] = 1
        rig.update_tag()
        scene.frame_set(1)
        layer.update()
        yield
    finally:
        # The shell exporter restores its own bevels. Keep this independent
        # fallback so an exception in one cleanup cannot strand the armature.
        errors = []

        def attempt(fn, *args, **kwargs):
            try:
                fn(*args, **kwargs)
            except Exception as exc:
                errors.append(str(exc))

        def restore(owner, key, value):
            if getattr(owner, key) != value:
                setattr(owner, key, value)

        for modifier, values in bevels:
            for key, value in values.items():
                attempt(restore, modifier, key, value)
        attempt(restore, ad, 'action', action)
        if action is not None:
            attempt(restore, ad, 'action_slot', slot)
        for key, value in settings.items():
            attempt(restore, ad, key, value)
        if frame != (scene.frame_current, scene.frame_subframe):
            attempt(scene.frame_set, frame[0], subframe=frame[1])
        # Restore the exact sampled channels, including unkeyed pose edits.
        for bone, mode, values in bones:
            attempt(restore, bone, 'rotation_mode', mode)
            for key, value in values.items():
                if tuple(getattr(bone, key)) != value:
                    attempt(setattr, bone, key, value)
        for key, value in props.items():
            if rig.get(key) != value:
                attempt(rig.__setitem__, key, value)
        attempt(rig.update_tag)
        attempt(layer.update)
        if (ad.action != action or ad.action_slot != slot or
                frame != (scene.frame_current, scene.frame_subframe) or
                any(getattr(ad, k) != v for k, v in settings.items()) or
                any(rig.get(k) != v for k, v in props.items())):
            errors.append('Action, slot, NLA, clock or rig property mismatch.')
        for bone, mode, values in bones:
            if bone.rotation_mode != mode or any(
                    abs(a - b) > 1.e-6 for k, v in values.items()
                    for a, b in zip(getattr(bone, k), v)):
                errors.append('Pose channel changed: ' + bone.name)
        if errors:
            raise RuntimeError('Could not restore the YF rig: ' + ' | '.join(errors[:8]))


def _pack_motion(folder):
    with (folder / 'motion.bin').open('rb') as src, (folder / 'YF.yfmotion').open('wb') as raw:
        with gzip.GzipFile(filename='', mode='wb', fileobj=raw, compresslevel=9, mtime=0) as out:
            shutil.copyfileobj(src, out, 1 << 20)


def _verify_packages(folder, names, vertices):
    """Stream-compare both gzip payloads with their actual sources, including the AO trailer."""
    def compare(packed, path):
        with path.open('rb') as src:
            while block := src.read(1 << 20):
                if packed.read(len(block)) != block:
                    raise ValueError('Packed bytes differ from ' + path.name)

    motion = folder / 'motion.bin'
    with motion.open('rb') as src:
        if src.read(8) != struct.pack('<4si', b'YFM1', 44):
            raise ValueError('Invalid motion header.')
        for i, expected in enumerate(names):
            size, = struct.unpack('<i', src.read(4))
            if not 0 < size <= 128 or src.read(size).decode('utf-8') != expected:
                raise ValueError('Unexpected joint at index ' + str(i))
            parent, *local = struct.unpack('<i3f', src.read(16))
            if not (parent == -1 if i == 0 else 0 <= parent < i) or not all(map(math.isfinite, local)):
                raise ValueError('Invalid rest transform: ' + expected)
        size = src.tell()
        if src.read(4) != struct.pack('<i', 33):
            raise ValueError('Missing source actions.')
        src.seek(0)
        skeleton = src.read(size)
    with gzip.open(folder / 'YF.yfmotion', 'rb') as packed:
        compare(packed, motion)
        if packed.read(1):
            raise ValueError('Trailing animation data.')
    with gzip.open(folder / 'YF.yfmesh', 'rb') as packed:
        if packed.read(len(skeleton)) != skeleton:
            raise ValueError('Mesh and motion have different bind tables.')
        compare(packed, folder / 'geometry.bin')
        if packed.read(8) != struct.pack('<4si', b'AO01', vertices):
            raise ValueError('Invalid model visibility trailer.')
        compare(packed, folder / 'ao.bin')
        if packed.read(1):
            raise ValueError('Trailing mesh data.')


def rebuild_source():
    """Blender MCP entry point. Validate first and publish only complete, checked exports."""
    if not callable(globals().get('export_player_shell')) or not callable(globals().get('pack_game_model')):
        raise RuntimeError('Missing export_player_shell or pack_game_model implementation.')
    source, work, sc, rig, actions = _source()
    motion = _tool(source / 'motion_export.py')
    weights = _tool(source / 'lead_weights.py')
    geometry = _tool(source / 'geometry_export.py', lead_weights=weights.lead_weights)
    occlusion = _tool(source / 'bake_occlusion.py')
    bones7 = tuple(b.name for b in motion._skeleton(rig)[0])
    if len(bones7) != 44 or bones7[3] != 'chest':
        raise ValueError('Unexpected YF game skeleton.')
    work.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='build-', dir=str(work)) as folder:
        w7 = Path(folder)
        anim = motion.export_motion(rig, actions, w7)
        with _neutral(rig, sc):
            shell = export_player_shell(rig, sc, w7, bones7, geometry)
        # Nothing below this point depends on a temporary pose or Blender context.
        body = shell['blocks'][0]
        if len(shell['blocks']) != 19 or body['leads'] != 8:
            raise ValueError('Expected 18 glyphs and 8 sensor leads.')
        if (body['vertices'], body['triangles']) != (704158, 853200):
            raise ValueError('Motion 06 mesh has changed. Check the bevel settings and export source.')
        ao = occlusion.bake_ao(w7)
        if ao['vertices'] != body['vertices'] or (w7 / 'ao.bin').stat().st_size != body['vertices']:
            raise ValueError('Visibility data does not match the body.')
        mesh_bytes = pack_game_model(w7)
        _pack_motion(w7)
        _verify_packages(w7, bones7, body['vertices'])
        if mesh_bytes != (w7 / 'YF.yfmesh').stat().st_size:
            raise ValueError('Packed model size mismatch.')
        for name, info in (('geometry', shell), ('ao', ao), ('motion', anim)):
            info['path'] = str(work / (name + '.bin'))
            if name != 'motion':
                (w7 / (name + '.json')).write_text(
                    json.dumps(info, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
        for name in ('geometry.bin', 'motion.bin', 'ao.bin', 'geometry.json', 'ao.json',
                     'YF.yfmesh', 'YF.yfmotion'):
            (w7 / name).replace(work / name)
    return dict(folder=str(work), restored=True, bones=len(bones7), actions=anim['clips'],
                motion_samples=anim['samples'], body=body, glyphs=18, ao=ao,
                mesh_bytes=mesh_bytes, motion_bytes=(work / 'YF.yfmotion').stat().st_size)
