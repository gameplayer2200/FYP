"""Lower heel-led variant with the same timing and root path as slide_curve.

The base solver is loaded in a private namespace. Its original tracks, and
any other instance already used by the character, remain untouched.
"""
from math import atan2, cos, radians, sqrt
from pathlib import Path
from types import ModuleType

# Blender's text loader may omit __file__.
_source = Path(globals().get('__file__') or 'slide_low.py').with_name('slide_curve.py')
if not _source.is_absolute() or not _source.is_file():
    _source = Path('E:/Github/FYP/YF-Robot/src/motion06/slide_curve.py')
curve = ModuleType('slide_curve_low_base')
exec(compile(_source.read_text(encoding='utf-8-sig'), str(_source), 'exec'), curve.__dict__)
FPS, FRAMES, DURATION = curve.FPS, curve.FRAMES, curve.DURATION
TRAVEL, _ROCKER, _travel = curve.TRAVEL, curve._ROCKER, curve._travel
_BODY, _LEFT, _RIGHT, _UPPER = curve._BODY, curve._LEFT, curve._RIGHT, curve._UPPER

# Frame offsets (0..60), height in metres and X pitch in degrees.
_body = curve._track((
    (7,.780,-9), (9,.716,-12), (11,.618,-22), (12,.536,-31),
    (13,.446,-43), (14,.344,-54), (15,.266,-61), (16,.225,-64),
    (17,.214,-64.5), (20,.241,-61), (24,.222,-64), (26,.254,-59),
    (28,.319,-52), (30,.398,-41), (32,.482,-28), (34,.552,-24),
    (36,.635,-19), (38,.710,-14)))

# Front boot pitch and knee flexion. The full extension is set by the
# two link lengths instead of a fixed ankle Y so that the knee does not flip.
_lead = curve._track((
    (8,-35,37.5), (9,-40,25), (10,-45,18.4), (11,-51,16.5),
    (12,-56,13), (13,-61,11), (14,-67,8), (16,-75,6.5),
    (17,-76,6), (20,-73,7.5), (24,-75,6), (26,-72,7),
    (28,-68,9), (30,-61,11), (31,-55,15), (32,-50,17.5), (33,-47,22)))

# The right foot folds under the raised knee, then takes the weight flat.
_trail = curve._track((
    (9,.24,63), (10,.08,47), (11,-.074,24), (12,-.221,3),
    (13,-.331,0), (14,-.395,0), (15,-.415,-2), (17,-.405,-5),
    (20,-.400,-1.5), (24,-.403,-4), (26,-.398,0), (28,-.382,0),
    (30,-.350,0), (31,-.327,0), (32,-.295,0), (33,-.255,0)))

# Torso pitch above the carrier, roll, twist, gaze, left upper and elbow,
# right upper and elbow, left and right wrist. The trailing arm reaches low.
_upper = curve._track((
    (6,24,2,-1,3,10,70,9,72,3,1),
    (9,20,3,-4,3,40,44,-17,66,1,-2),
    (11,21,4,-6,2,55,34,-28,48,-2,-1),
    (13,26,5,-8,2,73,25,-33,31,-6,3),
    (15,33,5,-9,1,83,16,-36,19,-10,6),
    (17,35.5,5,-10,1,87.5,12,-37,17,-12,8),
    (20,34,4,-10,1,82.5,13,-36,21,-11,7),
    (24,35,5,-9,2,87,13,-34,17,-10,6),
    (26,35,4,-8,2,84.5,15,-33,19,-9,3),
    (28,35,3,-7,3,76,19,-34,22,-7,0),
    (30,35,2,-6,4,53,30,-38,32,-5,-1),
    (32,33,2,-5,4,30,41,-43,40,-3,-3),
    (36,35,0,-2,4,8,60,-50,28,-5,-3),
    (40,32,-2,2,3,-11,55,-38,24,-2,0)))

def _mix(a, b, value):
    u = min(1.,max(0.,value))
    w = u*u*(3.-2.*u)
    return tuple(x+(y-x)*w for x,y in zip(a,b))


def _carrier(f):
    return _mix(_BODY(f), _body(f), min((f-8)/2,(36-f)/3))


def _arms(f):
    return _mix(_UPPER(f), _upper(f), min((f-7)/2,(37-f)/4))


def _right(f):
    old = _RIGHT(f)
    y, pitch = _trail(f)
    return _mix(old, (y,pitch,old[2]), min((f-10)/2,(32-f)/1))


def _left(f):
    old = _LEFT(f)
    if f <= 9 or f >= 33:
        return old
    angle,knee = _lead(f)
    height = curve._height(angle, _ROCKER)
    h = _carrier(f)[0]
    bend = radians(knee) + atan2(.043,.471) + atan2(.043,.44)
    a,b = curve._THIGH,curve._SHIN
    y = -sqrt(a*a + b*b + 2*a*b*cos(bend) - (h-height)**2)
    return _mix(old, (y,angle,old[2]), min((f-9)/3,(33-f)/5))


curve._BODY = _carrier
curve._UPPER = _arms
curve._LEFT = _left
curve._RIGHT = _right
sample = curve.sample
transforms = curve.transforms

