"""Retarget the three UAL gait loops to the 05 rigid boot and hip bearings.

Loaded after motion.py and kin.py in Blender. Frames start at 0, at 30 Hz.
A stationary root lets a character controller drive the actor. To inspect
foot contact in world space, apply a virtual -Y speed of 30 * belt m/s.
"""

# period, belt (m/frame), sole centre at mid-stance, L/R strike & roll-off.
# Fractional endpoints bracket the 30 Hz contact samples of the source.
_GAIT06 = {
    'Walk':       (40, .033, .015, (0., 22.5), (20., 42.5)),
    'Run':        (20, .139, .036, (.45, 4.8), (11.1, 14.95)),
    'CrouchWalk': (60, .018, .112, (0., 37.5), (30., 64.5)),
}


def _gait_shoe(state, f, m, s):
    period, belt, center, left, right = _GAIT06[state]
    strike, release = left if s > 0 else right
    stance = release - strike
    age = (f - strike) % period
    suffix = '_l' if s > 0 else '_r'
    ankle = m['foot' + suffix].translation
    ball = m['ball' + suffix].translation
    # Neutral UAL ankle and ball at 104 and 15 mm. This is the angle
    # of that link in A_TPose, independent of the YF boot's own rocker.
    src = degrees(atan2(ankle.z - ball.z, ankle.y - ball.y)) - 30.7086
    source_lift = max(0., min(ankle.z - .104, ball.z - .015))
    heel, toe, top, floor, limit = {
        'Walk':       (-13., 25., 48., .046, .105),
        'Run':        ( -4., 36., 72., .110, .219),
        'CrouchWalk': ( -5., 41., 46., .035, .067),
    }[state]
    planted = age <= stance
    if planted:
        # Heel, tread and toe touch in sequence. The unrolled distance
        # stays linear even while the contact patch shifts along the sole.
        u = age / stance
        push = {'Walk': .54, 'Run': .18, 'CrouchWalk': .30}[state]
        a = heel * (1. - soft(u/.22)) + toe * soft((u-push)/(1.-push))
        y = center + belt * (age - .5*stance)
        lift = 0.
    else:
        swing = period - stance
        u = (age - stance) / swing
        # A Hermite bridge matches belt velocity at both ends. Only the
        # airborne segment borrows the human ankle's fore/aft displacement.
        lead = center - belt * stance * .5
        trail = center + belt * stance * .5
        y = herm(u, trail, lead, belt*swing, belt*swing)
        w = soft(u/.24) * soft((1.-u)/.24)
        a = toe + (top-toe)*soft(u/.29) + (heel-top)*soft((u-.29)/.62)
        a = mix(a, clamp(src, -21., top), .44*w)
        lift = floor*sin(pi*u)**2 + min(limit-floor, source_lift*.58)*w
    dy, z = roller(a)
    y += dy
    if not planted:
        y = mix(y, ankle.y, .47*w)
    return y, z+lift, a, lift, planted


def _gait_ik(state, f, m):
    z = m['pelvis'].translation.z
    if state == 'Walk':
        h, offset = .981 + .83*(z-.89), .012
    elif state == 'Run':
        h, offset = .922 + .76*(z-.86), .012
    else:
        h, offset = .711 + .63*(z-.49), .151
    shoes = {s:_gait_shoe(state, f, m, s) for s in (1,-1)}
    for y, floor, *_ in shoes.values():
        # Avoid a straight-knee singularity at the leading heel strike.
        h = min(h, floor + sqrt(max(0., .909**2 - (y-offset)**2)))
    a = math.hypot(.471, .043)
    b = math.hypot(.440, .043)
    joints = {}
    for s,(y,floor,pitch,lift,planted) in shoes.items():
        d = math.hypot(y-offset, h-floor)
        if not abs(a-b) < d < a+b:
            raise ValueError(('Unreachable UAL ankle', state, f, s, d))
        theta = atan2(y-offset,h-floor)
        alpha = acos(clamp((a*a+d*d-b*b)/(2*a*d), -1., 1.))
        beta = acos(clamp((b*b+d*d-a*a)/(2*b*d), -1., 1.))
        thigh = degrees(theta-alpha+atan2(.043,.471))
        shin = degrees(theta+beta-atan2(.043,.440))
        joints[s] = (thigh, shin-thigh, pitch-shin)
    return h,offset,joints,shoes


def locomotion(state, f, m):
    """Return root, hips and both leg transforms in bind-space convention."""
    h,offset,joints,_ = _gait_ik(state, f, m)
    T = start_body(pelvis=(0.,offset,h))
    for s,pitch in joints.items():
        for k,a in zip(('thigh','shin','foot'),pitch):
            chain(T,side(k,s),rx(a))
    return T

