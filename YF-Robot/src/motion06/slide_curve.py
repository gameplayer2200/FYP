"""Sprint, heel skid and recovery for the 05 chassis. No Blender dependency.

sample(t, roller, sole) accepts a normalized time (0..1), the original
motion.roller(angle_deg) and the evaluated sole points relative to the ankle
from motion.init_contact(). Omit both extra arguments for mathematical
previews using field/foot.py's un-bevelled contact hull. Use the evaluated
sole for baking. The leading heel rolls beyond the gait's -30 degree table.

Values keyed by a bone name are its head in world metres (+X left, -Y
forward, +Z up). angles[name] are relative rotations in degrees about the
original assembly axes, Rz @ Ry @ Rx. ground maps foot names to 'support',
'skid' (intentional displacement), or 'free'. Time is 60 intervals at 30 Hz.
Frame 1 joins RUN at phase 1/2. The right shoe pushes off, then the left
heel leads, then the right foot catches the weight before the left recovers.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

FPS = 30
FRAMES = 61
DURATION = (FRAMES - 1) / FPS
_RUN = 2.35 / 22  # metres/frame, same stride velocity as motion.split('run')
_BRAKE = 1.20 / FPS
_D8 = 8 * _RUN
_D32 = _D8 + 12 * (_RUN + _BRAKE)
TRAVEL = _D32 + 7.5 * _BRAKE
_ZERO = (0., 0., 0.)
_THIGH, _SHIN = hypot(.471, .043), hypot(.440, .043)
_ROCKER = tuple((0., y * .001, (z - 137) * .001) for y, z in (
    (-211,20), (-209,16), (-204,11), (-195,6), (-182,2), (-172,.35),
    (-166,0), (64,0), (75,1.8), (85,6), (91,12), (94,17)))


def _track(rows):
    """Shape-preserving Hermite interpolation. Columns vary independently."""
    times, *channels = zip(*rows)
    sections = []
    for values in channels:
        slopes = [(b-a)/(v-u) for a,b,u,v in
                  zip(values, values[1:], times, times[1:])]
        tangents = [slopes[0]]
        for left, right in zip(slopes, slopes[1:]):
            tangents.append(2*left*right/(left+right) if left*right > 0 else 0.)
        tangents.append(0.)
        sections.append((values,tangents))

    def read(f):
        i = next((j for j in range(len(times)-1) if f <= times[j+1]), len(times)-2)
        span = times[i+1]-times[i]
        u = max(0., min(1., (f-times[i])/span))
        mix = u*u*(3.-2.*u)
        return tuple(a[i]+(a[i+1]-a[i])*mix +
                     span*u*(1-u)*((1-u)*m[i]-u*m[i+1]) for a,m in sections)
    return read


def _travel(f):
    # Integrate a smooth opposing acceleration, leaving the support shoe
    # fixed on the ground after its catch. A linear position blend would
    # briefly drive the chassis backwards at the end.
    if f <= 8:
        return _RUN*f, _RUN
    if f >= 47:
        return TRAVEL, 0.
    if f <= 32:
        d, start, length, speed, end = _D8, 8, 24, _RUN, _BRAKE
    else:
        d, start, length, speed, end = _D32, 32, 15, _BRAKE, 0.
    u = (f-start)/length
    return (d + length*(speed*u + (end-speed)*u**3*(1-.5*u)),
            speed + (end-speed)*u*u*(3.-2.*u))


# Frame, pelvis height, pelvis pitch. The carrier tucks back beneath the
# spine on impact, so the folded leg can stay inside the 05 hip sweep.
_BODY = _track((
    (0,.960583163,0), (2,.900,0), (3,.878,-.6), (5,.827,-5),
    (7,.780,-9), (9,.716,-12), (11,.618,-19), (13,.509,-27),
    (14,.462,-30), (15.5,.443,-31), (19,.472,-27), (24,.457,-29),
    (29,.447,-30), (31,.461,-29), (32,.482,-28), (34,.552,-24),
    (36,.635,-19), (38,.710,-14), (40,.784,-10), (42,.846,-6),
    (44,.896,-3), (47,.943,0), (51,.991,0), (54,1.006,0), (60,.995,0)))

# Frame, ankle Y relative to pelvis, pitch, clearance of lowest tread.
_LEFT = _track((
    (0,.35637225,63.025483,.12357285), (1,.263,66,.183),
    (2,.160,61,.203), (3,.045,51,.198), (4,-.100,34,.164),
    (5,-.250,11,.122), (6,-.390,-8,.066), (7,-.510,-23,.019),
    (8,-.597,-35,0), (9,-.666,-40,0), (10,-.717,-44,0),
    (11,-.757,-48,0), (13,-.816,-53,0), (15.5,-.840,-54,0),
    (19,-.826,-57,0), (24,-.834,-55,0), (29,-.839,-53,0),
    (31,-.835,-52,0), (32,-.823,-50,0), (33,-.800,-47,0),
    (34,-.772,-42,.010), (35,-.727,-39,.026), (36,-.667,-33,.043),
    (38,-.533,-21,.067), (39,-.463,-15,.069), (40,-.403,-10,.064),
    (42,-.290,-4,.026), (44,-.195,-2,.003),
    (46,-.150+_travel(46)[0]-TRAVEL,0,0), (47,-.150,0,0), (60,-.150,0,0)))

# Right ankle Y is derived from the planted sole through frame 8 and
# from the brake point from frame 32 onward.
_RIGHT = _track((
    (0,0,-5,0), (1,0,-2,0), (1.76,0,0,0), (3,0,0,0), (4,0,5,0),
    (5,0,16,0), (6,0,30,0), (7,.286,46,0), (8,.32,62,0),
    (9,.240,63,.031), (10,.080,47,.016), (11,-.074,24,.005),
    (12,-.192,6,.001), (13,-.257,0,0), (15.5,-.290,0,0),
    (19,-.276,0,0), (24,-.295,0,0), (28,-.304,0,0),
    (30,-.336,0,0), (31,-.327,0,0), (32,-.295,0,0), (33,-.255,0,0)))

# Frame, pitch above pelvis, lateral inclination, twist, gaze pitch,
# left shoulder/elbow, right shoulder/elbow, left/right wrist.
_UPPER = _track((
    (0,17.642,.525,-9.492,1.5,-30.59,75.60,50.59,52.40,5,5),
    (3,21,1,-6,2,-19,81,35,65,5,4),
    (6,24,2,-1,3,10,70,9,72,3,1),
    (9,20,3,-4,3,40,44,-17,66,1,-2),
    (12,16,4,-7,2,54,26,-31,47,4,-5),
    (15,18,5,-9,2,55,20,-36,36,6,-6),
    (18,16,6,-10,1,46,22,-31,42,6,-4),
    (24,15,5,-9,1,43,23,-26,48,3,-2),
    (28,19,4,-8,2,40,26,-29,49,1,-2),
    (32,33,2,-5,4,30,41,-43,40,-3,-3),
    (36,35,0,-2,4,8,60,-50,28,-5,-3),
    (40,32,-2,2,3,-11,55,-38,24,-2,0),
    (45,23,-2,4,2,-4,41,-12,37,3,3),
    (50,10,0,3,1,10,27,1,29,4,4),
    (55,4,1,2,1,12,16,-1,19,3,2),
    (60,6,0,2,2,8,19,-5,24,2,2)))


def _height(angle, points):
    a = radians(angle)
    s,c = sin(a),cos(a)
    return -float(min(y*s+z*c for _,y,z in points))


def _contact(angle, roller, sole):
    if roller is not None and angle >= -30:
        return roller(angle)
    h = _height(angle, _ROCKER if sole is None else sole)
    if angle < -30:
        # The extended heel is never a fixed support. Only its height matters.
        return 0., h
    dy = -radians(angle)/48 * sum(_height(angle*(i+.5)/48, _ROCKER)
                                  for i in range(48))
    return dy,h


def _leg(h, tilt, y, z, pitch):
    d = hypot(h-z, y)
    if not abs(_THIGH-_SHIN) < d < _THIGH+_SHIN:
        raise ValueError(('Unreachable skid ankle', h, y, z, pitch))
    q = atan2(y, h-z)
    a = acos((_THIGH**2+d*d-_SHIN**2)/(2*_THIGH*d))
    b = acos((_SHIN**2+d*d-_THIGH**2)/(2*_SHIN*d))
    thigh = degrees(q-a+atan2(.043,.471))
    shin = degrees(q+b-atan2(.043,.440))
    return thigh-tilt, shin-thigh, pitch-shin


def _point(origin, offset, *rotations):
    """Compose assembly-axis rotations, outermost to innermost."""
    x,y,z = offset
    for a,b,c in reversed(rotations):
        a,b,c = map(radians, (a,b,c))
        y,z = y*cos(a)-z*sin(a), y*sin(a)+z*cos(a)
        x,z = x*cos(b)+z*sin(b), z*cos(b)-x*sin(b)
        x,y = x*cos(c)-y*sin(c), x*sin(c)+y*cos(c)
    return origin[0]+x, origin[1]+y, origin[2]+z


def sample(t, roller=None, sole=None):
    f = max(0.,min(1.,float(t)))*(FRAMES-1)
    dist,speed = _travel(f)
    h,tilt = _BODY(f)
    lean,roll,twist,gaze,ul,el,ur,er,wl,wr = _UPPER(f)
    angles = {'root':_ZERO, 'hips':(tilt,0.,0.),
              'waist':(.50*lean,.62*roll,.55*twist),
              'chest':(.50*lean,.38*roll,.45*twist),
              'neck':(0.,0.,-.88*twist),
              'head':(max(-21.5,min(13.,gaze-tilt-lean)),0.,0.)}
    out = {'root':(0.,-dist,0.), 'hips':(0.,-dist,h), 'angles':angles,
           'speed':speed*FPS, 'frame':f+1, 'ground':{}}
    pelvis = (angles['hips'],)
    waist = pelvis + (angles['waist'],)
    chest = waist + (angles['chest'],)
    out['waist'] = _point(out['hips'],(0.,0.,.082),*pelvis)
    out['chest'] = _point(out['waist'],(0.,0.,.247),*waist)
    out['neck'] = _point(out['chest'],(0.,0.,.287),*chest)
    out['head'] = _point(out['neck'],(0.,-.024,.113),*chest,angles['neck'])
    for side,sign,arm,elbow,wrist in (('.L',1,ul,el,wl), ('.R',-1,ur,er,wr)):
        y,pitch,lift = (_LEFT if sign > 0 else _RIGHT)(f)
        dy,base = _contact(pitch,roller,sole)
        if sign < 0:
            if f <= 8:
                y = -.315 + dist + dy
            elif f < 9:
                # Release from the *evaluated* toe point and its velocity,
                # merging into the free ankle arc over the next frame.
                u = f-8
                start_dy,start_z = _contact(62.,roller,sole)
                delta = -.315 + _D8 + start_dy - .320
                tangent = _RUN - start_z*radians(32/17)
                y += (1-u)**2*((1+2*u)*delta + u*tangent)
            elif f >= 32:
                y = -.295 + dist - _D32
            elif f > 31:
                u = f-31
                y += u*u*(u-1)*(_BRAKE - 2*.032*.040/(.032+.040))
        elif f >= 46:
            y = -.150 + dist - TRAVEL
        thigh,knee,ankle = _leg(h,tilt,y,base+lift,pitch)
        angles['thigh'+side] = (thigh,0.,0.)
        angles['shin'+side] = (knee,0.,0.)
        angles['foot'+side] = (ankle,0.,0.)
        out['thigh'+side] = (sign*.139,-dist,h)
        out['shin'+side] = _point(out['thigh'+side],(sign*.014,-.043,-.471),
                                  *pelvis,angles['thigh'+side])
        out['foot'+side] = (sign*.158,y-dist,base+lift)
        support = f >= 46 if sign > 0 else f <= 8 or f >= 32
        out['ground']['foot'+side] = 'support' if support else ('free' if lift > 0 else 'skid')
        angles['upper'+side] = (arm,0.,0.)
        angles['fore'+side] = (-elbow,0.,0.)
        angles['hand'+side] = (wrist,0.,sign*8.)
        out['upper'+side] = _point(out['chest'],(sign*.315,0.,.220),*chest)
        out['fore'+side] = _point(out['upper'+side],(sign*.050,.025,-.338),
                                  *chest,angles['upper'+side])
        out['hand'+side] = _point(out['fore'+side],(sign*.018,-.082,-.310),
                                  *chest,angles['upper'+side],angles['fore'+side])
    return out


def transforms(t, skel, shift, rx, ry, rz, roller=None, sole=None):
    """Return motion.apply_pose-compatible assembly transforms."""
    data = sample(t,roller,sole)
    angles = data['angles']
    T = {'root':shift(data['root']),
         'hips':shift(data['hips']) @ rx(angles['hips'][0]) @ shift(-skel['hips'][0])}
    for key,(a,_,parent) in skel.items():
        if key in T:
            continue
        x,y,z = angles.get(key,_ZERO)
        T[key] = T[parent] @ shift(a) @ rz(z) @ ry(y) @ rx(x) @ shift(-a)
    return T

