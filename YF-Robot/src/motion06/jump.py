"""Vertical jumps for the 05 chassis. Load after motion.py and motion06/kin.py.

All frame arguments are zero-based and can be fractional. The 18 base links
are returned in world space. The preview root carries only ballistic height.
Horizontal travel, if needed, belongs to the moving player.
"""


def jump_end(charged=False):
    return 143 if charged else 58


def _jump_curve(rows, t):
    """Monotone Hermite channels, with zero end slopes and no overshoot."""
    if t <= rows[0][0]:
        return rows[0][1:]
    if t >= rows[-1][0]:
        return rows[-1][1:]
    i = next(j for j in range(len(rows)-1) if t <= rows[j+1][0])
    a, b = rows[i:i+2]
    n = b[0]-a[0]
    u = (t-a[0])/n

    def tangent(j, k):
        if j <= 0 or j >= len(rows)-1:
            return 0.
        p, q, r = rows[j-1:j+2]
        x = (q[k]-p[k])/(q[0]-p[0])
        y = (r[k]-q[k])/(r[0]-q[0])
        return 2*x*y/(x+y) if x*y > 0. else 0.

    return tuple(herm(u, a[k], b[k], n*tangent(i,k), n*tangent(i+1,k))
                 for k in range(1, len(a)))


# Frame, pelvis Z above root, pelvis aft shift, toe pitch, trunk lean,
# trunk yaw, head aim, L shoulder/elbow and R shoulder/elbow. Arms trail
# the loading hips, then drive forward before the knees unlock.
_JUMP_STANCE = (1.021,.004,0,3,0,0, 3,10, 3,10)
_JUMP_PREP = (
    (0,*_JUMP_STANCE),
    (3,.952,.045,0,9,0,-3, 11,16, 15,14),
    (7,.702,.139,0,28,2,-5, 35,15, 39,14),
    (9,.765,.116,0,24,3,-6, 10,22, 6,22),
    (11,.945,.034,6,12,2,-7, -36,32, -46,36),
    (12,1.077,-.023,19,5,1,-7, -59,30, -74,33))
_JUMP_CHARGE = (
    (0,*_JUMP_STANCE),
    (7,.885,.080,0,14,1,-3, -7,29, -10,35),
    (16,.726,.127,0,25,3,-5, -28,34, -23,38),
    (29,.684,.148,0,29,4,-5, -21,25, -12,28),
    (43,.659,.157,0,30,1,-6, 11,22, 18,19),
    (51,.629,.166,0,33,-2,-7, 32,17, 37,14),
    (56,.597,.173,0,35,-3,-8, 42,11, 45,10),
    (58,.719,.125,0,27,0,-9, 5,25, -3,25),
    (59,.863,.061,2,17,1,-9, -35,36, -48,40),
    (60,1.086,-.029,23,5,1,-9, -71,31, -88,32))
_JUMP_RELEASE = (
    (0,1.040,-.013,11,12,1,8, -18,34, -31,37),
    (1,.907,.051,6,18,1,10, -25,32, -39,34),
    (2,.819,.095,3,23,1,10, -34,28, -47,30),
    (5,.672,.148,0,31,0,9, -55,19, -62,21),
    (9,.817,.093,0,24,-2,5, -38,23, -42,21),
    (15,1.029,.002,0,2,-1,-1, 9,12, 6,14),
    (19,*_JUMP_STANCE))
_JUMP_HEAVY = (
    (0,1.046,-.017,14,14,2,9, -22,32, -36,35),
    (1,.854,.081,5,22,2,12, -41,29, -52,30),
    (2,.715,.130,0,30,1,13, -52,25, -61,26),
    (4,.592,.172,0,35,0,13, -64,21, -69,23),
    (7,.629,.163,0,34,-1,11, -60,25, -63,25),
    (12,.824,.090,0,24,-2,6, -29,25, -34,27),
    (19,1.031,.001,0,2,-1,-2, 11,12, 8,12),
    (24,*_JUMP_STANCE))


def _jump_support(hz, hy, toe):
    """Solve hinge rotations against the measured sole support curve."""
    y, z = roller(toe)
    dy, dz = y-hy, hz-z
    a = math.hypot(.471, .043)
    b = math.hypot(.440, .043)
    d = math.hypot(dy, dz)
    if not abs(a-b) < d < a+b:
        raise ValueError(('jump: ankle outside leg reach', d, hz, hy, toe))
    q = math.atan2(dy, dz)
    u = math.acos((a*a+d*d-b*b)/(2*a*d))
    v = math.acos((b*b+d*d-a*a)/(2*b*d))
    thigh = math.degrees(q-u-math.atan2(-.043,.471))
    shin = math.degrees(q+v-math.atan2(.043,.440))
    return thigh, shin-thigh, toe


def jump(f, charged=False):
    """Pose a standing jump or the two-second charge, using a 30 Hz clock."""
    f = clamp(float(f), 0., jump_end(charged))
    prep = _JUMP_CHARGE if charged else _JUMP_PREP
    recovery = _JUMP_HEAVY if charged else _JUMP_RELEASE
    takeoff = prep[-1][0]
    length = 59 if charged else 27
    age = f-takeoff
    altitude = 0.
    wrist_follow = 0.

    if age <= 0 or age >= length:
        row = (_jump_curve(prep, f) if age <= 0 else
               _jump_curve(recovery, age-length))
        left = right = _jump_support(*row[:3])
        # Let the arms settle one frame after the deepest compression.
        # Keep the original foot/hip solve and the exact recovery endpoint.
        t = age-length
        if t > 2:
            low = 4 if charged else 5
            lag = soft((t-2)/(low-1))*(1.-soft((t-low-2)/(recovery[-1][0]-low-3)))
            row = row[:6] + _jump_curve(recovery,t-lag)[6:]
    else:
        # Put the apex on a whole sample. The two half-parabolas meet
        # with zero vertical speed, retaining the exact requested peak.
        apex = 30 if charged else 14
        span = apex if age <= apex else length-apex
        altitude = (7.26 if charged else 1.50)*(1.-((age-apex)/span)**2)
        wrist_follow = 4.*soft(1.-abs(age-apex)/span)
        p, q = prep[-1][1:], recovery[0][1:]
        start, end = _jump_support(*p[:3]), _jump_support(*q[:3])
        # The raised left knee counters the forward right arm. The
        # extended shoe drops first, then both soles prepare for impact.
        row = _jump_curve((
            (0,*p),
            (4,1.030,-.025,0,4,3,-8, -62,30, -92,31),
            (apex-5,.992,-.008,0,10,6,-3, 9,51, -76,53),
            (apex,.971,.006,0,15,7,1, 46,48, -69,62),
            (length-7,.991,.012,0,14,5,6, 23,48, -41,54),
            (length,*q)), age)
        legs = _jump_curve((
            (0,*start,*start),
            (4,-34,52,33, -7,31,31),
            (apex-5,-61,83,28, -6,47,47),
            (apex,-71,99,21, -9,56,50),
            (length-7,-51,75,19, -12,39,32),
            (length-3,-26,47,15, -14,27,19),
            (length,*end,*end)), age)
        left, right = legs[:3], legs[3:]

    hz,hy,_,lean,yaw,aim,ul,el,ur,er = row
    T = start_body((0,0,altitude), (0,hy,altitude+hz))
    chain(T,'waist',rz(.55*yaw)@rx(.5*lean))
    chain(T,'chest',rz(.45*yaw)@rx(.5*lean))
    chain(T,'neck',rz(-.89*yaw))
    chain(T,'head',rx(clamp(aim-lean,-21.5,15.)))
    for s,leg,upper,elbow in ((1,left,ul,el),(-1,right,ur,er)):
        thigh,knee,toe = leg
        chain(T,side('thigh',s),rx(thigh))
        chain(T,side('shin',s),rx(knee))
        chain(T,side('foot',s),rx(toe-thigh-knee))
        chain(T,side('upper',s),rx(upper))
        chain(T,side('fore',s),rx(-elbow))
        chain(T,side('hand',s),rx(2+s*wrist_follow)@rz(s*8))
    return T

