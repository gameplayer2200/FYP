"""Read-only audit of baked YF Player actions (Blender 5, 30 fps).

verify(actions) takes {controller state: Action}. Pass source_samples=samples
from source.py for the original FBX endpoints, rig=rig for rigid-link FK.
Does not switch actions, evaluate a scene, or change the current frame.
"""
import json
import math
import re
from pathlib import Path

_HERE = Path(globals().get("__file__", ".")).resolve().parent
if not (_HERE / "player_clips.json").is_file():
    _HERE = Path(globals().get("M", "E:/Github/FYP/YF-Robot/src/motion06"))
_BONE = re.compile(r'^pose\.bones\["([^"]+)"\]\.(\w+)$')
_KEY = re.compile(r"^        time: (\S+)\n        value: (\S+)$", re.M)
_EPS_F = 1e-4
_EPS_DEG = 0.002
_EPS_MM = 0.02
_IDENTITY = (1., 0., 0., 0.)
_ZERO = (0., 0., 0.)


def _unit(q):
    norm = math.hypot(*q)
    if not math.isfinite(norm) or norm < 1e-10:
        raise ValueError("Invalid zero or non-finite quaternion")
    return tuple(x / norm for x in q)


def _angle(a, b):
    # q and -q are the same rotation. A half-angle chord is more accurate
    # than acos(dot) when single-precision key values are almost identical.
    a, b = _unit(a), _unit(b)
    d = math.dist(a, b)
    s = math.hypot(*(x + y for x, y in zip(a, b)))
    return math.degrees(4 * math.atan2(min(d, s), max(d, s)))


def _delta(a, b):
    """Two maps of bone -> (quaternion, position in metres)."""
    if not a or a.keys() != b.keys():
        raise ValueError("Incompatible bone channels")
    da, ba = max((_angle(a[k][0], b[k][0]), k) for k in a)
    dp, bp = max((1000 * math.dist(a[k][1], b[k][1]), k) for k in a)
    return dict(deg=da, rotation_bone=ba, mm=dp, position_bone=bp,
                continuous=da <= _EPS_DEG and dp <= _EPS_MM)


def _matrix_pose(matrices):
    return {k: (tuple(m.to_quaternion()), tuple(m.translation))
            for k, m in matrices.items()}


def _fk(rig, pose):
    """Rest hierarchy + local rigid transforms, in armature space."""
    from mathutils import Matrix, Quaternion, Vector
    matrices = {}

    def resolve(bone):
        if bone.name not in matrices:
            q, t = pose.get(bone.name, (_IDENTITY, _ZERO))
            basis = Matrix.LocRotScale(Vector(t), Quaternion(_unit(q)), None)
            parent = bone.parent
            rest = bone.matrix_local
            if parent:
                rest = resolve(parent) @ parent.matrix_local.inverted() @ rest
            matrices[bone.name] = rest @ basis
        return matrices[bone.name]

    for bone in rig.data.bones:
        resolve(bone)
    if pose.keys() - matrices.keys():
        raise ValueError("Action references bones missing from rig")
    return _matrix_pose(matrices)


def _unity_endpoints(row):
    """Read the actual Unity muscle / goal curves, with no assumption of a loop."""
    path = _HERE.parents[2] / row["path"]
    data = path.read_text(encoding="utf-8-sig")
    data = data.split("  m_FloatCurves:\n", 1)[1].split("  m_PPtrCurves:", 1)[0]
    ends = {}
    for block in data.split("  - serializedVersion: 2\n    curve:\n")[1:]:
        channel = block.split("    attribute: ", 1)[1].splitlines()[0]
        keys = _KEY.findall(block)
        if (not keys or abs(float(keys[0][0]) - row["start_time"]) > 1e-5
                or abs(float(keys[-1][0]) - row["stop_time"]) > 1e-5):
            raise ValueError("Source endpoint changed: " + channel)
        ends[channel] = (float(keys[0][1]), float(keys[-1][1]))
    deltas = {"goal_deg": {}, "goal_native_units": {}, "muscle_native_units": {}}
    for name, (v0, v1) in ends.items():
        if name.endswith(("Q.x", "T.x")):
            stem = name[:-1]
            quat = stem.endswith("Q.")
            axes = "xyzw" if quat else "xyz"
            a, b = zip(*(ends[stem + axis] for axis in axes))
            key = "goal_deg" if quat else "goal_native_units"
            deltas[key][stem[:-1]] = _angle(a, b) if quat else math.dist(a, b)
        elif not re.search(r"[QT]\.[xyzw]$", name):
            deltas["muscle_native_units"][name] = abs(v0 - v1)
    out = {}
    for key, values in deltas.items():
        peak = max(values, key=values.get)
        out[key] = values[peak]
        out[key + "_channel"] = peak
    out["different"] = (out["goal_deg"] > _EPS_DEG or
                        max(out["goal_native_units"], out["muscle_native_units"]) > 2e-5)
    return out


class _Take:
    def __init__(self, action):
        self.action = action
        self.curves = {}
        self.keys = set()
        self.key_times = set()
        self.gaps = {}
        self.start, self.end = map(float, action.frame_range)
        bags = [bag for layer in getattr(action, "layers", ())
                for strip in layer.strips for bag in strip.channelbags]
        if len(bags) > 1:
            raise ValueError("Expected one baked action channel bag")
        for fc in (bags[0] if bags else action).fcurves:
            match = _BONE.fullmatch(fc.data_path)
            if not match:
                continue
            bone, prop = match.groups()
            if prop not in ("rotation_quaternion", "location", "scale"):
                if prop.startswith("rotation_"):
                    raise ValueError("Non-quaternion channel: " + fc.data_path)
                continue
            group = self.curves.setdefault((bone, prop), {})
            if fc.array_index in group or getattr(fc, "mute", False):
                raise ValueError("Duplicate or muted channel: " + fc.data_path)
            group[fc.array_index] = fc
            points = []
            for p in fc.keyframe_points:
                f, value = p.co
                if not math.isfinite(f) or not math.isfinite(value):
                    raise ValueError("Non-finite key in " + fc.data_path)
                if prop == "scale" and abs(value - 1) > 1e-5:
                    raise ValueError("Expected rigid bones: " + bone)
                points.append((f, value))
            if prop == "scale":
                continue
            # author.bake06 only elides interior keys for near-constant
            # quaternion components. Another channel must not hide a gap.
            times = {f for f, _ in points}
            self.key_times.update(times)
            whole = {round(f) for f in times if abs(f - round(f)) <= _EPS_F}
            self.keys.update(whole)
            constant = (prop == "rotation_quaternion" and len(points) == 2
                        and abs(points[0][1] - points[-1][1]) < 1e-7)
            required = {round(self.start), round(self.end)}
            if not constant:
                required.update(range(round(self.start), round(self.end) + 1))
            if required - whole:
                self.gaps[f"{bone}.{prop}[{fc.array_index}]"] = sorted(required - whole)
        if not any(p == "rotation_quaternion" for _, p in self.curves):
            raise ValueError("No baked bone rotations")
        for (_, prop), group in self.curves.items():
            if set(group) != set(range(4 if prop == "rotation_quaternion" else 3)):
                raise ValueError("Incomplete component group: " + prop)
        self.bones = {k for k, _ in self.curves}

    def pose(self, frame):
        def read(k, prop, default):
            group = self.curves.get((k, prop))
            if not group:
                return default
            v = tuple(float(group[i].evaluate(frame)) for i in range(len(default)))
            if not all(map(math.isfinite, v)):
                raise ValueError("Non-finite sample for " + k)
            return v
        result = {}
        for k in self.bones:
            q = read(k, "rotation_quaternion", _IDENTITY)
            result[k] = (_unit(q), read(k, "location", _ZERO))
        return result

    def timing(self, row):
        n = row["frames"]
        expected = set(range(1, n + 2))
        lost = sorted(expected - self.keys)
        source_frames = (row["stop_time"] - row["start_time"]) * row["fps"]
        cyclic = bool(self.action.use_cyclic)
        actual = [min(self.key_times), max(self.key_times)] if self.key_times else []
        good = (abs(self.start - 1) <= _EPS_F and abs(self.end - n - 1) <= _EPS_F
                and abs(source_frames - n) <= _EPS_F and not lost and not self.gaps
                and bool(actual) and abs(actual[0] - 1) <= _EPS_F
                and abs(actual[1] - n - 1) <= _EPS_F
                and abs(row["fps"] - 30) < _EPS_F and abs(row["speed"]) == 1)
        return dict(action=self.action.name, source=row["clip"], source_seconds=row["duration"],
                    source_order=[row["stop_time"], row["start_time"]] if row["reverse"]
                    else [row["start_time"], row["stop_time"]],
                    range=[self.start, self.end], keyed_range=actual, expected_range=[1, n + 1],
                    cyclic=cyclic, expected_cyclic=row["loop"], loop_flag_ok=cyclic == row["loop"],
                    channels_with_gaps=len(self.gaps), gap_examples=dict(list(self.gaps.items())[:3]),
                    duration_at_30_fps=(self.end - self.start) / 30,
                    integer_samples=len(expected & self.keys), expected_samples=n + 1,
                    missing_samples=lost, timing_ok=good)


def _reverse(walk, back, n):
    if walk.curves.keys() != back.curves.keys():
        raise ValueError("Walk and Backward channel groups differ")
    tests = []
    offsets = {i / 2 for i in range(2 * n + 1)}
    offsets.update(f - back.start for f in back.key_times)
    offsets.update(walk.end - f for f in walk.key_times)
    for u in sorted(offsets):
        d = _delta(back.pose(back.start + u), walk.pose(walk.end - u))
        d["backward_frame"] = back.start + u
        d["walk_frame"] = walk.end - u
        tests.append(d)
    return dict(samples=len(tests), ok=all(d["continuous"] for d in tests),
                peak_rotation=max(tests, key=lambda d: d["deg"]),
                peak_translation=max(tests, key=lambda d: d["mm"]))


def verify(actions, source_samples=None, rig=None):
    """Return plain JSON-ready data. Seam warnings are distinct from bake errors."""
    catalog = json.loads((_HERE / "player_clips.json").read_text(encoding="utf-8-sig"))
    rows = {r["state"]: r for r in catalog["states"]}
    report = dict(states={}, missing=sorted(rows.keys() - actions.keys()),
                  extra=sorted(actions.keys() - rows.keys()), errors={}, seams={},
                  tolerance=dict(deg=_EPS_DEG, mm=_EPS_MM, frame=_EPS_F))
    takes, source = {}, {}
    for state, row in rows.items():
        if state not in actions:
            continue
        try:
            take = _Take(actions[state])
            if rig is not None:
                expected = {(b.name, "rotation_quaternion") for b in rig.data.bones}
                expected.update({("root", "location"), ("hips", "location")})
                missing = expected - take.curves.keys()
                if missing:
                    raise ValueError(f"Missing YF channels: {sorted(missing)!r}")
            takes[state] = take
            report["states"][state] = take.timing(row)
            if source_samples is not None and state in source_samples:
                if len(source_samples[state]) != row["frames"] + 1:
                    raise ValueError("Source FBX sample count differs from catalog")
            if not row["loop"]:
                continue
            a, b = take.pose(take.start), take.pose(take.end)
            seam = {"local": _delta(a, b)}
            if rig is not None:
                seam["armature"] = _delta(_fk(rig, a), _fk(rig, b))
            seam["continuous"] = all(v["continuous"] for v in seam.values())
            if row["path"] not in source:
                source[row["path"]] = _unity_endpoints(row)
            seam["source_anim"] = source[row["path"]]
            if source_samples is not None and state in source_samples:
                seq = source_samples[state]
                seam["source_fbx"] = _delta(_matrix_pose(seq[0]), _matrix_pose(seq[-1]))
            if seam["continuous"]:
                seam["status"] = "closed"
            elif "source_fbx" in seam and not seam["source_fbx"]["continuous"]:
                seam["status"] = "review_FBX_endpoints_also_differ"
            elif "source_fbx" not in seam and seam["source_anim"]["different"]:
                seam["status"] = "review_anim_endpoints_also_differ"
            else:
                seam["status"] = "review_baked_endpoints"
            report["seams"][state] = seam
        except (AttributeError, ValueError, KeyError, IndexError, OSError, TypeError) as e:
            report["errors"][state] = str(e)
    if {"Walk", "Backward"} <= takes.keys():
        try:
            report["reverse"] = _reverse(takes["Walk"], takes["Backward"], rows["Walk"]["frames"])
        except (ValueError, KeyError, TypeError) as e:
            report["errors"]["reverse"] = str(e)
    report["timing_ok"] = (len(report["states"]) == len(rows)
                           and all(x["timing_ok"] for x in report["states"].values()))
    report["wrong_loop_flags"] = [k for k, v in report["states"].items() if not v["loop_flag_ok"]]
    report["seams_continuous"] = (len(report["seams"]) == sum(r["loop"] for r in rows.values())
                                  and all(v["continuous"] for v in report["seams"].values()))
    report["review"] = [k for k, v in report["seams"].items() if not v["continuous"]]
    report["ok"] = (report["timing_ok"] and not report["errors"] and not report["wrong_loop_flags"]
                    and report.get("reverse", {}).get("ok", False)
                    and report["seams_continuous"])
    return report
