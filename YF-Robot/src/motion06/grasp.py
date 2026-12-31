"""UAL1 hand transfer for the YF mechanical linkage. Execute beside kin.py.

No armature writes or time changes. Measurements are local to a single
sample, so reversed, interpolated and repeatedly sampled clips agree.
"""
import math as _gr_math

_GR_DIGITS = ('thumb', 'index', 'middle', 'ring', 'pinky')
_GR_REST = (.21, .145, .17, .205)
_GR_CAP = (.64, .64, .64, .54)
_GR_REF = {}


def _gr_sat(x):
    return max(0., min(1., x))


def _gr_ease(x):
    x = _gr_sat(x)
    return x*x*(3.-2.*x)


def _gr_mix(a, b, t):
    return tuple(x+(y-x)*t for x, y in zip(a, b))


def _gr_angle(p, q, r):
    if p is None or q is None or r is None:
        return None
    a, b = q-p, r-q
    length = a.length*b.length
    if length < 1e-12:
        return None
    return _gr_math.degrees(_gr_math.acos(max(-1., min(1., a.dot(b)/length))))


def _gr_measure(m, s):
    """Segment direction changes are independent of wrist pose and bone roll."""
    end = '_l' if s > 0 else '_r'

    def point(name):
        bone = m.get(name + end)
        return bone.translation if bone is not None else None

    wrist = point('hand')
    raw = []
    for d in _GR_DIGITS:
        a, b, c = (point(d + k) for k in ('_01', '_02', '_03'))
        tip = point(d + '_04_leaf')
        if tip is None:
            tip = point(d + '_04')
        # Proximal bend has a small weight because hand fans and thumb
        # opposition contribute to that angle. Never assume a missing leaf
        # is at the world origin or count it as an extended distal joint.
        terms = ((.18, _gr_angle(wrist, a, b)), (.53, _gr_angle(a, b, c)),
                 (.29, _gr_angle(b, c, tip)))
        valid = [(w, v) for w, v in terms if v is not None]
        raw.append(sum(w*v for w, v in valid)/sum(w for w, v in valid) if valid else None)
    reach = 0.
    shoulder, elbow = point('upperarm'), point('lowerarm')
    if shoulder is not None and elbow is not None and wrist is not None:
        span = (elbow-shoulder).length + (wrist-elbow).length
        if span > 1e-6:
            reach = _gr_ease(((shoulder.y-wrist.y)/span - .09)/.50)
    return raw, reach


def _gr_bounds(s):
    # UAL1 Idle is a tightly curled humanoid hand. Normalize against it
    # and the actual open takes instead of copying its fist onto YF Idle.
    bank = globals().get('samples') or {}
    refs = [bank[k][0] for k in ('Idle', 'JumpLoop', 'Charging') if bank.get(k)]
    token = tuple(id(x) for x in refs)
    cached = _GR_REF.get(s)
    if cached and cached[0] == token:
        return cached[1]
    rows = [_gr_measure(m, s)[0] for m in refs]
    bounds = []
    for i in range(5):
        values = [row[i] for row in rows if row[i] is not None]
        if len(values) >= 2 and max(values)-min(values) > 8.:
            bounds.append((min(values), max(values)))
        else:
            bounds.append((6., 66.))
    _GR_REF[s] = token, bounds
    return bounds


def _grasp_controls(m, s, state):
    raw, reach = _gr_measure(m, s)
    norm = [None if v is None else _gr_sat((v-lo)/(hi-lo))
            for v, (lo, hi) in zip(raw, _gr_bounds(s))]
    thumb, index, middle, ring, pinky = norm
    outer = (.62*ring + .38*pinky if ring is not None and pinky is not None
             else ring if ring is not None else pinky)
    q = tuple(.72 if x is None else x for x in (thumb, index, middle, outer))
    t, i, mid, o = q
    grip = .43*i + .37*mid + .20*o
    # Start in a loose mechanical arc. Preserve individual segment timing.
    c = tuple(base*(.48+.52*x) for base, x in zip(_GR_REST, q))
    fan = .08
    if state in ('SpellEnter', 'Charging', 'SpellExit', 'Door'):
        # Only the player's left palm faces the door. The other hand eases.
        opened = (.045, .016, .038, .079) if s > 0 else (.15, .085, .12, .16)
        c = tuple(a+(b-a)*x for a, b, x in zip(opened, _GR_REST, q))
        if s > 0:
            fan -= .63*(1.-grip)
    elif state in ('JumpStart', 'JumpLoop', 'JumpLand', 'Air', 'Jump'):
        c = tuple(a+(b-a)*x for a, b, x in zip((.09, .052, .074, .105), _GR_REST, q))
        fan -= .47*(1.-grip)
    elif state == 'PickUp' and s > 0:
        # The fingers close before the arm retracts. Reach distinguishes
        # the loaded fist from the identical source pose at rest.
        closed = _gr_mix(_GR_REST, (.57, .55, .606, .53), reach)
        c = tuple(a+(b-a)*_gr_ease((x-.12)/.86)
                  for a, b, x in zip((.085, .047, .063, .109), closed, q))
        fan = .28*grip
    elif state == 'Interact' and s > 0:
        tip = _gr_ease(max(reach, 1.-i))
        c = _gr_mix(c, (.38, .016, .446, .495), tip)
        fan = -.18*tip
    elif state == 'TorchIdle' and s > 0:
        c = tuple(a+.06*x for a, x in zip((.458, .426, .465, .455), q))
        fan = .24
    elif state == 'Hit':
        # Hit_Chest is a recoil. Its brief opening is a tension cue, not a
        # held weapon grip. The final source hand returns to neutral.
        force = _gr_ease((1.-grip)*3.45)
        c = _gr_mix(c, (.425, .44, .48, .49), force)
    elif state in ('Strike', 'Attack', 'Punch'):
        c = _gr_mix(c, (.60, .615, .64, .54), .72+.28*grip)
    elif state in ('Run', 'Roll'):
        c = _gr_mix(c, (.35, .325, .385, .422), .46+.45*grip)
    elif state in ('Walk', 'Backward', 'CrouchWalk', 'CrouchIdle'):
        c = tuple(x+reach*.032 for x in c)
    elif state in ('Dead', 'GetUp'):
        c = tuple(a+(b-a)*x for a, b, x in zip((.085, .055, .078, .12), _GR_REST, q))
    # Outer grip drives one physical finger, never a fifth chain. Its first
    # segment is limited to 35.1 degrees absolute flexion (65 * .54).
    return tuple(min(limit, max(0., x)) for x, limit in zip(c, _GR_CAP)), fan


def player_fingers(T, m, s, state):
    """Update exactly the twelve finger transforms for side s (+1 L, -1 R)."""
    curl, fan = _grasp_controls(m, s, state)
    fingers(T, s, curl, converge=fan)
    return T

