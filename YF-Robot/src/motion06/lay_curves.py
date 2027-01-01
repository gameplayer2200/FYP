"""Read the project's UAL2_LayToIdle Humanoid clip without Unity or a YAML package.

Source frames start at 0. To bake into Blender starting at 1, query frame f - 1.
sample(f) gives 130 raw Unity scalar channels. targets(f) gives body and limb
reference points in robot axes. The body centre is not the anatomical hip.
Muscles are normalized parameters, not angles. Several exceed [-1, 1].
"""
from bisect import bisect_right
from functools import lru_cache
from math import isfinite, sqrt
from pathlib import Path
import re

FPS = 30
LAST_FRAME = 46
CLIP = Path("Assets/Art/Animations/UAL/Clips/UAL2_LayToIdle.anim")
# Frames from this clip, in source coordinates.
PHASES = {
    0: "仰卧，双臂分开，左膝接近伸直",
    10: "右膝先收，双肘弯曲，胸向前卷",
    14: "胸部前屈最大，右手开始离地，右脚已着地",
    20: "重心侧移，左肘伸直，左手最后支撑",
    24: "左脚着地稳定，左手抬起，右手前摆",
    28: "上胸扭转最大，右手扫过中线，右脚即将移步",
    34: "双腿准备伸展，右脚向后移到最高点附近",
    40: "右脚重新落地，双手回到身体两侧",
    46: "恢复站姿，手指收拢",
}
_KEY = re.compile(
    r"^        time: (\S+)\n        value: (\S+)\n"
    r"        inSlope: (\S+)\n        outSlope: (\S+)$", re.MULTILINE
)
_EFFECTORS = {"LeftFoot": "foot.L", "RightFoot": "foot.R",
              "LeftHand": "hand.L", "RightHand": "hand.R"}


def load(path=None):
    """Return {channel: tuple((seconds, value, in_slope, out_slope), ...)}."""
    if path is None:
        source = globals().get("__file__")
        # The module may also be evaluated from Blender's text editor.
        parents = Path(source).resolve().parents if source else ()
        root = parents[3] if len(parents) >= 4 else Path.cwd()
        path = root / CLIP
        if not path.is_file():
            path = Path("E:/Github/FYP") / CLIP
    data = Path(path).read_text(encoding="utf-8-sig")
    if "  m_Name: UAL2_LayToIdle\n" not in data:
        raise ValueError(f"Expected UAL2_LayToIdle in {path}")
    if (float(re.search(r"  m_SampleRate: (\S+)", data)[1]) != FPS
            or float(re.search(r"    m_StartTime: (\S+)", data)[1]) != 0.0
            or abs(float(re.search(r"    m_StopTime: (\S+)", data)[1]) * FPS - LAST_FRAME) > 1e-4):
        raise ValueError("Source time range changed")
    data = data.split("  m_FloatCurves:\n", 1)[1].split("  m_PPtrCurves:", 1)[0]
    curves = {}
    for record in data.split("  - serializedVersion: 2\n    curve:\n")[1:]:
        channel = record.split("    attribute: ", 1)[1].splitlines()[0]
        if channel in curves or "\n    classID: 95\n" not in record:
            raise ValueError(f"Unexpected Animator binding for {channel}")
        keys = tuple(tuple(map(float, k)) for k in _KEY.findall(record))
        if (not keys or len(keys) != record.count("\n        time: ")
                or len(keys) != record.count("\n        weightedMode: 0\n")
                or any(a[0] >= b[0] for a, b in zip(keys, keys[1:]))):
            raise ValueError(f"Unsupported key format for {channel}")
        curves[channel] = keys
    if len(curves) != 130:
        raise ValueError(f"Expected 130 Animator curves, read {len(curves)}")
    return curves


_default = lru_cache(maxsize=1)(load)


def _scalar(keys, seconds):
    i = bisect_right(keys, (seconds, float("inf")))
    if i == 0:
        return keys[0][1]
    if i == len(keys):
        return keys[-1][1]
    t0, a, _, da = keys[i - 1]
    t1, b, db, _ = keys[i]
    # At integer frames, respect the exact source value despite float32 times.
    if seconds - t0 < 2e-7:
        return a
    if t1 - seconds < 2e-7:
        return b
    if not (isfinite(da) and isfinite(db)):
        return a
    dt = t1 - t0
    u = (seconds - t0) / dt
    v = 1 - u
    return (v*v*((1 + 2*u)*a + dt*u*da) +
            u*u*((1 + 2*v)*b - dt*v*db))


def sample_seconds(seconds, curves=None):
    """Sample unweighted cubic Hermite curves, holding each end outside its range."""
    if curves is None:
        curves = _default()
    return {name: _scalar(keys, seconds) for name, keys in curves.items()}


def sample(frame, curves=None):
    """Sample a source frame, including fractional frames, with no muscle clipping."""
    return sample_seconds(frame / FPS, curves)


def targets(frame, curves=None, scale=1.0):
    """Estimate IK references in YF coordinates (+X left, -Y forward, +Z up).

    RootT is the normalized body centre. Each stored limb goal is relative to
    that body. Returned positions include root displacement. Multiply by the
    chosen character scale to use metres. The reference stance faces Unity -Z,
    hence (x, y, z) maps to (x, z, y) after rotating the source into view.
    root_q is a normalized wxyz orientation, relative to that reference stance.
    The goals still require mechanical joint limits and sole/wrist offsets.
    """
    s = sample(frame, curves)
    rx, ry, rz = (s["RootT." + axis] for axis in "xyz")
    q = tuple(s["RootQ." + axis] for axis in "xyzw")
    norm = sqrt(sum(a*a for a in q))
    x, y, z, w = (a / norm for a in q)
    out = {"root": (scale*rx, scale*rz, scale*ry), "root_q": (y, -z, x, w)}
    for name, bone in _EFFECTORS.items():
        a, b, c = (s[name + "T." + axis] for axis in "xyz")
        # v' = v + 2*w*(q.xyz cross v) + 2*(q.xyz cross (q.xyz cross v))
        u, v, k = 2*(y*c-z*b), 2*(z*a-x*c), 2*(x*b-y*a)
        px = rx + a + w*u + y*k - z*v
        py = ry + b + w*v + z*u - x*k
        pz = rz + c + w*k + x*v - y*u
        out[bone] = (scale*px, scale*pz, scale*py)
    return out

