"""Read-only Blender 5.x review of the saved articulated YF file.

Call audit(path) from Blender. No global operators, scene switches, writes,
or orphan purges. Data imported here is kept separate from the working scene.
"""
import hashlib
import math
import re
from collections import Counter
from pathlib import Path

import bpy

_AUTO = '["自动表情"]'
_CHOICE = '["表情编号"]'
_VIEW = '["审查机位"]'
_VIEW_IDS = {'01': 0, '07': 1, '02': 2, '03': 2, '04': 3, '05': 4, '06': 5}
_SIDES = ('L', 'R')
_DIGITS = ('thumb', 'index', 'middle', 'outer')
# Effective last sample of v05, including the closing pose of each clip.
_ORIGINALS = {'WALK  |  Root motion': 33, 'RUN  |  Root motion': 23,
              'SQUAT  |  Root motion': 91, 'Field test  |  WALK   RUN   SQUAT': 275,
              '18 Expressions  |  表情预览': 271}
_PATH = re.compile(r'^pose\.bones\["([^"]+)"\]\.(\w+)$')
_SUFFIX = re.compile(r'\.\d{3,}$')


def _skeleton():
    tree = dict(root=None, hips='root', waist='hips', chest='waist',
                neck='chest', head='neck')
    for side in _SIDES:
        for root, chain in [('hips', ('thigh', 'shin', 'foot')),
                            ('chest', ('upper', 'fore', 'hand')),
                            ('chest', ('drive',))]:
            for part in chain:
                key = part + '.' + side
                tree[key] = root
                root = key
        for digit in _DIGITS:
            root = 'hand.' + side
            for i in range(1, 4):
                key = f'{digit}.{i:02d}.{side}'
                tree[key] = root
                root = key
    return tree


_TREE = _skeleton()
_JOINTS = {k for k in _TREE if k.split('.')[0] in _DIGITS}
_DRIVES = {'drive.' + side for side in _SIDES}
_BODY = set(_TREE) - _JOINTS - _DRIVES


def _canonical(name):
    return ' '.join(_SUFFIX.sub('', name).replace('YF • ', '', 1).split())


def _view_id(name):
    key = _canonical(name)
    if key.startswith('18 Expressions'):
        return 7
    return _VIEW_IDS.get(key.partition(' ')[0], 6)


def _ids():
    # Embedded IDs are owned by their parent and must never be batch-removed.
    return {x for x in bpy.data.user_map() if not x.is_embedded_data}


def _issues(report, title, values):
    if values:
        report['errors'].append(f'{title} ({len(values)}): ' + ', '.join(map(str, values[:8])))


def _resources(created, path, report):
    missing, external, packed = [], [], []
    for item in created:
        if getattr(item, 'is_missing', False):
            missing.append(item.name_full)
        kind = item.bl_rna.identifier
        if kind not in {'Image', 'MovieClip', 'Sound', 'CacheFile', 'VectorFont', 'Volume', 'Library'}:
            continue
        raw = getattr(item, 'filepath', '')
        if not raw or raw == '<builtin>' or getattr(item, 'source', '') in {'GENERATED', 'VIEWER'}:
            continue
        if getattr(item, 'packed_file', None) or getattr(item, 'packed_files', ()):
            packed.append(item.name_full)
            continue
        local = Path(bpy.path.abspath(raw, start=str(path.parent)))
        if kind == 'Library' and (item.users == 0 or local.resolve() == path):
            # Some Blender builds retain a temporary source library after append.
            continue
        external.append(item.name_full)
        # Appended relative paths can have been rebased to the working blend.
        if not local.exists() and not Path(bpy.path.abspath(raw)).exists():
            missing.append(item.name_full)
    report['resources'] = dict(missing=sorted(set(missing)),
                               external=sorted(external), packed=sorted(packed))
    _issues(report, 'Missing resources', sorted(set(missing)))
    _issues(report, 'Unpacked external dependencies', sorted(external))


def _structure(scene, rig, report):
    actual = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}
    missing = sorted(set(_TREE) - set(actual))
    extra = sorted(set(actual) - set(_TREE))
    wrong = sorted(k for k in actual.keys() & _TREE.keys() if actual[k] != _TREE[k])
    counts = {side: sorted(k for k, parent in actual.items()
                          if parent == 'hand.' + side) for side in _SIDES}
    report['skeleton'] = dict(bones=len(actual), fingers=counts, missing=missing,
                              unexpected=extra, wrong_parent=wrong)
    _issues(report, 'Missing bones', missing)
    _issues(report, 'Unexpected bones', extra)
    _issues(report, 'Wrong bone parents', wrong)
    bound = Counter()
    broken = []
    hooks = 0
    for ob in scene.objects:
        if ob.parent_type == 'BONE':
            if ob.parent != rig or ob.parent_bone not in actual:
                broken.append(ob.name)
            else:
                bound[ob.parent_bone] += 1
        for mod in ob.modifiers:
            if mod.type == 'HOOK':
                hooks += 1
                if mod.object != rig or mod.subtarget not in actual:
                    broken.append(ob.name + '/' + mod.name)
    report['skeleton']['digit_mesh_bindings'] = {k: bound[k] for k in sorted(_JOINTS)}
    report['skeleton']['hook_count'] = hooks
    _issues(report, 'Broken rigid bindings', sorted(broken))
    _issues(report, 'Empty finger or shoulder joints',
            sorted(k for k in _JOINTS | _DRIVES if not bound[k]))


def _curves(action):
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                yield from bag.fcurves


def _clip(name, action, baseline_end, report):
    bad = []
    rotations, positions = {}, {}
    auto = []
    view_curves = []
    count = nkeys = 0
    body_keys = []
    for fc in _curves(action):
        n = len(fc.keyframe_points)
        count += 1
        nkeys += n
        path = fc.data_path
        if path == _VIEW:
            view_curves.append(fc)
            continue
        if not n or fc.mute:
            bad.append('empty or muted ' + path)
            continue
        if path == _AUTO:
            auto = [(float(k.co.x), float(k.co.y)) for k in fc.keyframe_points]
            if any(k.interpolation != 'CONSTANT' for k in fc.keyframe_points):
                bad.append('automatic expression not stepped')
            if any(not (1 <= i <= 18 and i == int(i)) for _, i in auto):
                bad.append('invalid expression index')
            continue
        if path == _CHOICE:
            bad.append('manual expression selector overridden')
            continue
        m = _PATH.match(path)
        if not m or m[1] not in _TREE:
            bad.append('unexpected channel ' + path)
            continue
        bone, prop = m.groups()
        if prop not in {'rotation_quaternion', 'location'}:
            bad.append('unexpected channel ' + path)
            continue
        axes = rotations if prop == 'rotation_quaternion' else positions
        axes.setdefault(bone, set()).add(fc.array_index)
        if baseline_end and bone in _BODY:
            body_keys.append(n)
            if (fc.keyframe_points[0].co.x > 1.001
                    or fc.keyframe_points[-1].co.x < baseline_end - .001):
                bad.append('truncated v05 curve ' + path)
    keyed = {k for k, axes in rotations.items() if axes == {0, 1, 2, 3}}
    absent = sorted(set(_TREE) - keyed)
    if absent:
        bad.append('missing full quaternion tracks ' + ', '.join(absent))
    for bone in ('root', 'hips'):
        if positions.get(bone) != {0, 1, 2}:
            bad.append('missing position ' + bone)
    fr = [float(x) for x in action.frame_range]
    if not all(map(math.isfinite, fr)) or fr[1] <= fr[0]:
        bad.append('invalid frame interval')
        fr = [1.0, 1.0]
    if not auto or auto[0][0] > fr[0] + .001:
        bad.append('no initial automatic expression')
    if len(action.slots) != 1:
        bad.append('expected one rig slot')
    # Blender clears the saved fake-user bit when appending data. A reliable
    # fake-user assertion belongs immediately before libraries.write().
    item = dict(name=name, frame_range=fr, frame_intervals=round(fr[1] - fr[0], 4),
                original=bool(baseline_end), fake_user_after_append=bool(action.use_fake_user),
                slots=[s.identifier for s in action.slots], channels=count, keys=nkeys,
                keyed_bones=len(keyed), finger_joints_keyed=len(keyed & _JOINTS),
                shoulder_drives_keyed=len(keyed & _DRIVES),
                auto_keys=len(auto), missing_quaternions=absent)
    if view_curves:
        item['camera_mode'] = None
        fc = view_curves[0]
        if (len(view_curves) != 1 or fc.array_index != 0 or fc.mute
                or len(fc.keyframe_points) != 1 or len(fc.modifiers)):
            bad.append('expected one unmodified scalar camera key')
        else:
            key = fc.keyframe_points[0]
            value = float(key.co.y)
            if key.co.x != fr[0] or key.interpolation != 'CONSTANT':
                bad.append('camera key must be stepped at the first frame')
            if not value.is_integer() or not 0 <= value <= 7:
                bad.append('camera mode must be an integer from 0 through 7')
            else:
                item['camera_mode'] = int(value)
                if int(value) != _view_id(name):
                    bad.append(f'camera mode {int(value)} does not match {_view_id(name)}')
    if baseline_end and body_keys:
        # v05 baked the locomotion reel four times per frame and the animated
        # facial preview once per frame. Detect loss of interior samples too.
        expected = (baseline_end - 1) * (1 if baseline_end == 271 else 4) + 1
        item['original_keys_per_body_axis'] = expected
        item['min_keys_per_body_axis'] = min(body_keys)
        if min(body_keys) < expected:
            report['warnings'].append(f'{name}: less densely sampled than the v05 original')
    report['actions'].append(item)
    _issues(report, name, sorted(set(bad)))
    return item


def _leds(scene, rig, report):
    leds = [ob for ob in scene.objects if ' • LED ' in ob.name]
    indices = sorted(int(ob.get('index', 0)) for ob in leds)
    report['leds'] = dict(count=len(leds), indices=indices, auto_samples=0, manual_samples=0)
    if indices != list(range(1, 19)):
        report['errors'].append('LED index set must be 1 through 18')
    for ob in leds:
        paths = {}
        if ob.animation_data:
            for fc in ob.animation_data.drivers:
                if fc.data_path == 'location' and fc.array_index == 1 and not fc.mute:
                    paths = {v.targets[0].data_path: v.targets[0].id
                             for v in fc.driver.variables if v.type == 'SINGLE_PROP'}
        if (ob.parent != rig or ob.parent_bone != 'chest'
                or paths != {_CHOICE: rig, _AUTO: rig}):
            report['errors'].append('Bad LED link or driver ' + ob.name)
    return leds


def _camera_links(cam, rig, report):
    """Check driver pointers on the appended object and lens, not the working rig."""
    drivers = []
    required = {('location', i) for i in range(3)} | {('rotation_euler', 0),
                                                    ('rotation_euler', 2), ('lens', 0)}
    head = cam.constraints.get('YF / head position')
    if head is not None:
        roots = [c for c in cam.constraints if c.type == 'COPY_LOCATION' and c.subtarget == 'root']
        if len(roots) != 1:
            report['errors'].append('Expected one root tracking constraint')
        tracks = cam.animation_data.drivers if cam.animation_data else ()
        for constraint in [head, *roots]:
            bone = 'head' if constraint == head else 'root'
            axes = (True, True, True) if bone == 'head' else (False, True, False)
            if (constraint.type != 'COPY_LOCATION' or constraint.mute
                    or constraint.target != rig or constraint.subtarget != bone
                    or not constraint.use_offset
                    or (constraint.use_x, constraint.use_y, constraint.use_z) != axes
                    or constraint.invert_x or constraint.invert_y or constraint.invert_z):
                report['errors'].append('Invalid review camera tracking: ' + bone)
            path = constraint.path_from_id('influence')
            required.add((path, 0))
            influences = [fc for fc in tracks if fc.data_path == path]
            if (len(influences) != 1 or influences[0].mute
                    or not any(v.type == 'SINGLE_PROP' and v.name == 'm'
                               and v.targets[0].id == rig and v.targets[0].data_path == _VIEW
                               for v in influences[0].driver.variables)):
                report['errors'].append('Invalid review camera influence driver: ' + bone)
    for owner in (cam, cam.data):
        for fc in (owner.animation_data.drivers if owner.animation_data else ()):
            label = f'{fc.data_path}[{fc.array_index}]'
            targets = [t for var in fc.driver.variables for t in var.targets]
            if not targets or any(t.id != rig for t in targets):
                report['errors'].append('Camera driver targets another ID: ' + label)
            if not any(v.type == 'SINGLE_PROP' and v.targets[0].data_path == _VIEW
                       for v in fc.driver.variables):
                report['errors'].append('Missing review mode in driver ' + label)
            if (fc.data_path == 'lens') == (owner == cam.data):
                required.discard((fc.data_path, fc.array_index))
            drivers.append((label, fc))
    _issues(report, 'Missing camera drivers', sorted(required))
    return drivers


def _camera_sample(cam, drivers, dg, evaluated, item, f, report, switch=False):
    """Sample live camera transforms. Repeated switch tests have a separate counter."""
    stats = report['camera']
    label = f"{item['name']} frame {f}"
    mode = evaluated.get('审查机位')
    if type(mode) is not int or mode != item['camera_mode'] or mode != _view_id(item['name']):
        report['errors'].append(f'{label}: unexpected evaluated camera mode {mode!r}')
        return
    view = cam.evaluated_get(dg)
    world = view.matrix_world
    if (not view.is_evaluated or view.original != cam or view.data.original != cam.data
            or not all(math.isfinite(v) for row in world for v in row)):
        report['errors'].append(label + ': invalid evaluated camera transform or ID')
        return
    lens = float(view.data.lens)
    if not math.isfinite(lens) or lens <= 0:
        report['errors'].append(label + ': invalid evaluated lens')
        return
    invalid = [n for n, fc in drivers if fc.mute or not fc.driver.is_valid]
    _issues(report, label + ' invalid camera drivers', invalid)
    if switch:
        stats['switches'].append(dict(action=item['name'], frame=f, mode=mode, lens_mm=lens,
                                      position=[world[i][3] for i in range(3)],
                                      forward=[-world[i][2] for i in range(3)]))
    else:
        stats['samples'] += 1
        counts = stats['samples_by_mode']
        counts[str(mode)] = counts.get(str(mode), 0) + 1
        stats['min_lens_mm'] = min(stats.get('min_lens_mm', lens), lens)
        stats['max_lens_mm'] = max(stats.get('max_lens_mm', lens), lens)


def _camera_switches(tmp, rig, camera, drivers, items, report):
    # A second pass leaves per-clip and LED counts unchanged. Check that
    # returning to the opening shot restores the original pose and lens.
    actions = {_canonical(n).partition(' ')[0]: (a, item) for n, a, item in items}
    stats = report['camera']
    seq = stats['switches']
    for code, frame in [('01', 52), ('07', 52), ('02', 25), ('05', 91), ('01', 52)]:
        if code not in actions:
            report['errors'].append('Missing camera switch clip ' + code)
            continue
        action, item = actions[code]
        if len(action.slots) != 1 or 'camera_mode' not in item:
            continue
        rig.animation_data.action = action
        rig.animation_data.action_slot = action.slots[0]
        rig['表情编号'] = 0
        rig.update_tag()
        tmp.frame_set(frame)
        dg = bpy.context.evaluated_depsgraph_get()
        if dg.scene != tmp:
            raise RuntimeError('Camera check escaped the temporary scene')
        _camera_sample(camera, drivers, dg, rig.evaluated_get(dg), item, frame, report, switch=True)
    if [p['mode'] for p in seq] != [0, 1, 2, 4, 0]:
        report['errors'].append('Incomplete camera switch sequence')
        return
    def distance(a, b):
        return max(math.dist(a['position'], b['position']),
                   math.dist(a['forward'], b['forward']), abs(a['lens_mm'] - b['lens_mm']))
    stats['restore_delta'] = distance(seq[0], seq[-1])
    if stats['restore_delta'] > 1.e-5 or any(distance(x, y) < 1.e-5 for x, y in zip(seq, seq[1:])):
        report['errors'].append('Camera did not switch and restore reliably')


def _play(tmp, rig, leds, items, report, camera=None):
    """Evaluate only the reloaded rig, LED objects and optional review camera."""
    for ob in [rig, *leds]:
        tmp.collection.objects.link(ob)
    if camera is not None:
        tmp.collection.objects.link(camera)
        tmp.camera = camera
        drivers = _camera_links(camera, rig, report)
        report['camera'] = dict(samples=0, expected_samples=len(items)*3,
                                driver_count=len(drivers), samples_by_mode={}, switches=[])
    with bpy.context.temp_override(scene=tmp, view_layer=tmp.view_layers[0]):
        def sample(f, override=0, wanted=None, check_camera=False):
            rig['表情编号'] = override
            rig.update_tag()
            tmp.frame_set(math.floor(f), subframe=f - math.floor(f))
            dg = bpy.context.evaluated_depsgraph_get()
            if dg.scene != tmp:
                raise RuntimeError('Verification scene did not isolate its dependency graph')
            evaluated = rig.evaluated_get(dg)
            if check_camera and camera is not None and 'camera_mode' in item:
                _camera_sample(camera, drivers, dg, evaluated, item, f, report)
            lit = [int(ob['index']) for ob in leds
                   if abs(ob.evaluated_get(dg).location.y) < .0001]
            expected = wanted or override or int(evaluated['自动表情'])
            if lit != [expected]:
                report['errors'].append(f'{name} frame {f}: LEDs {lit}, expected {expected}')
            key = 'manual_samples' if override else 'auto_samples'
            report['leds'][key] += 1
            return evaluated

        for name, action, item in items:
            ad = rig.animation_data
            ad.action = action
            if len(action.slots) != 1:
                continue
            ad.action_slot = action.slots[0]
            if ad.action_slot != action.slots[0]:
                report['errors'].append('Slot not selected ' + name)
                continue
            lo, hi = item['frame_range']
            for frame in (lo, (lo + hi) / 2, hi):
                evaluated = sample(frame, check_camera=True)
                invalid = [b.name for b in evaluated.pose.bones
                           if not all(math.isfinite(x) for row in b.matrix for x in row)]
                _issues(report, name + ' nonfinite poses', invalid)
            if _canonical(name) == _canonical('18 Expressions  |  表情预览'):
                for i in range(1, 19):
                    sample(1 + (i - 1) * 15, wanted=i)
                    sample(40 + i, override=i)
        bad = sorted(ob.name for ob in leds if ob.animation_data
                     and any(not fc.driver.is_valid for fc in ob.animation_data.drivers))
        _issues(report, 'Invalid LED drivers', bad)
        if camera is not None:
            stats = report['camera']
            stats['modes'] = sorted(map(int, stats['samples_by_mode']))
            if stats['samples'] != stats['expected_samples']:
                report['errors'].append('Incomplete review camera sampling')
            _camera_switches(tmp, rig, camera, drivers, items, report)


def _inspect(path, report, owned):
    before = _ids()
    try:
        with bpy.data.libraries.load(str(path), link=False) as (src, dst):
            data = {k: list(getattr(src, k, ())) for k in
                    ('scenes', 'objects', 'armatures', 'actions', 'texts', 'libraries')}
            report['file'] = {k: v for k, v in data.items() if k not in {'objects', 'actions'}}
            report['file']['object_count'] = len(data['objects'])
            report['file']['action_count'] = len(data['actions'])
            _issues(report, 'Unrelated objects',
                    sorted(n for n in data['objects'] if not n.startswith('YF')))
            _issues(report, 'Raw source actions',
                    sorted(n for n in data['actions'] if 'Armature|' in n))
            _issues(report, 'Linked libraries', data['libraries'])
            if len(data['scenes']) != 1 or len(data['armatures']) != 1:
                report['errors'].append('Expected exactly one robot scene and one armature')
                return
            dst.scenes = list(data['scenes'])
            dst.actions = list(data['actions'])
    finally:
        # Capture only the IDs created by this append, before evaluating frames.
        owned.update(_ids() - before)

    scene = dst.scenes[0]
    if not scene or scene not in owned:
        raise RuntimeError('Refusing to audit a pre-existing scene')
    rigs = [ob for ob in scene.objects if ob.type == 'ARMATURE']
    if len(rigs) != 1 or rigs[0] not in owned:
        raise RuntimeError('Expected one newly appended rig')
    rig = rigs[0]
    leds = _leds(scene, rig, report)
    if any(ob not in owned for ob in leds):
        raise RuntimeError('Refusing to re-use LED objects from another scene')
    if len(scene.objects) != len(data['objects']):
        report['errors'].append('Objects outside the saved scene')
    report['file']['fps'] = round(scene.render.fps / scene.render.fps_base, 6)
    report['file']['timeline'] = [scene.frame_start, scene.frame_end, scene.frame_current]
    if report['file']['fps'] != 30:
        report['errors'].append('Expected a 30 fps timebase')
    _resources(owned, path, report)
    _structure(scene, rig, report)
    if not rig.animation_data or not rig.animation_data.action:
        report['errors'].append('No default action on the saved rig')
        return
    default = rig.animation_data.action
    if any(not track.mute for track in rig.animation_data.nla_tracks):
        report['warnings'].append('Live NLA tracks may blend with the active action')
    originals = {_canonical(k): v for k, v in _ORIGINALS.items()}
    items = []
    seen = Counter()
    # Never look up appended datablocks by their names. Blender gives them
    # numeric suffixes when the working copy uses the same names.
    for name, action in zip(data['actions'], dst.actions):
        if not action or action not in owned:
            report['errors'].append('Could not independently append ' + name)
            continue
        if action == default:
            report['file']['active_action'] = name
        key = _canonical(name)
        if key in originals:
            seen[key] += 1
        item = _clip(name, action, originals.get(key), report)
        items.append((name, action, item))
    if 'active_action' not in report['file']:
        report['errors'].append('Default action not in the saved action inventory')
    report['originals'] = dict(found=len(seen), expected=len(originals))
    _issues(report, 'Missing or duplicated original actions',
            sorted(key for key in originals if seen[key] != 1))
    if len(items) <= len(originals):
        report['errors'].append('No additional actions found')
    camera = None
    if any('camera_mode' in item for _, _, item in items):
        _issues(report, 'Missing camera mode tracks',
                [name for name, _, item in items if 'camera_mode' not in item])
        if type(rig.get('审查机位')) is not int:
            report['errors'].append('Review mode must be an integer rig property')
        camera = scene.camera
        if (camera is None or camera.type != 'CAMERA' or camera not in owned
                or camera.data not in owned or camera.name not in scene.objects):
            report['errors'].append('Missing or non-isolated review camera')
            camera = None
    tmp = bpy.data.scenes.new('YF06 • file audit only')
    owned.add(tmp)
    for attr in ('fps', 'fps_base', 'resolution_x', 'resolution_y', 'resolution_percentage',
                 'pixel_aspect_x', 'pixel_aspect_y'):
        setattr(tmp.render, attr, getattr(scene.render, attr))
    _play(tmp, rig, leds, items, report, camera)


def audit(path):
    """Check a saved .blend and return plain JSON data, including all failures."""
    path = Path(path).resolve()
    report = dict(ok=False, filename=path.name, actions=[], errors=[], warnings=[])
    scene = bpy.context.scene
    current = (scene.frame_current, scene.frame_subframe)
    original = _ids()
    owned = set()
    try:
        if not path.is_file() or path.suffix.lower() != '.blend':
            raise FileNotFoundError('Expected a saved .blend file')
        digest = hashlib.sha256()
        with path.open('rb') as f:
            for chunk in iter(lambda: f.read(1048576), b''):
                digest.update(chunk)
        report['sha256'] = digest.hexdigest()
        _inspect(path, report, owned)
    except Exception as exc:
        report['errors'].append(f'{type(exc).__name__}: {exc}')
    finally:
        garbage = (owned - original) & _ids()
        report['cleanup'] = dict(owned_ids=len(garbage))
        if garbage:
            try:
                bpy.data.batch_remove(ids=list(garbage))
            except Exception as exc:
                report['errors'].append(f'Cleanup {type(exc).__name__}: {exc}')
        after = _ids()
        missing = len(original - after)
        left = len(after - original)
        unchanged = bpy.context.scene == scene and current == (scene.frame_current, scene.frame_subframe)
        report['cleanup'].update(original_ids_lost=missing, net_new_ids=left,
                                 active_scene_and_frame_unchanged=unchanged)
        if missing or not unchanged:
            report['errors'].append('Working context changed')
        if left:
            report['warnings'].append(f'{left} IDs created outside the isolated append')
    report['ok'] = not report['errors']
    return report
