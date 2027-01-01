"""A single root path and support timeline for both versions of the skid.

    T = curve.transforms(t, skel, shift, rx, ry, rz, roller, sole)
    T0 = in_place(T, shift)
    export_csv(path, curve, roller, sole)

Pass the loaded slide_curve module as curve. At 30 Hz, RUN frame 12
matches the entry phase. Align the two roots at the splice. The original T
moves along -Y. With T0, apply the table's forward_m along the controller's
forward vector exactly once. Both retain vertical motion.

Ankles, contact limits and surface velocities in the table refer to the
moving clip. To reconstruct in-place Y, subtract root_y_m. Surface speed
measures the material point at the floor, not movement of the ankle or
the change of contact point while the shoe rocks. Positive means forward.
"""
import csv
from contextlib import nullcontext
from math import cos, radians, sin
from pathlib import Path


_EVENTS = {
    1: "run_12",
    9: "left_heel_skid_right_release",
    14: "right_skid",
    33: "right_catch",
    34: "left_release",
    47: "both_planted",
    48: "travel_stop",
    61: "ready",
}


def in_place(T, shift):
    """Return new bind-to-world matrices; remove the same XY from every link."""
    x, y, _ = T['root'].translation
    offset = shift((-x, -y, 0.))
    return {key: offset @ matrix for key, matrix in T.items()}


def _pitch(pose, side):
    rotations = pose['angles']
    return sum(rotations[k][0] for k in
               ('hips', 'thigh.' + side, 'shin.' + side, 'foot.' + side))


def _shoe(side, pose, before, after, points, fps):
    key = 'foot.' + side
    state = pose['ground'][key]
    pitch = _pitch(pose, side)
    a = radians(pitch)
    s, c = sin(a), cos(a)
    _, ankle_y, ankle_z = pose[key]
    # The fore and heel bands are separate on a flat sole. Report the
    # foremost and rearmost touching Y, not a fictitious midpoint in the arch.
    low = min(y*s + z*c for y, z in points)
    front = rear = velocity = None
    zone = 'air'
    if state != 'free':
        touch = [ankle_y + y*c - z*s for y, z in points if y*s + z*c <= low + 2e-6]
        front, rear = min(touch), max(touch)
        zone = 'heel' if pitch < -.01 else ('toe' if pitch > .01 else 'flat')
        # One-sided differences at release, touchdown and brake boundaries.
        p = before if before['ground'][key] == state else pose
        q = after if after['ground'][key] == state else pose
        dt = (q['frame'] - p['frame'])/fps
        if dt > 0:
            angle_delta = radians(_pitch(q, side) - _pitch(p, side))
            velocity = -(q[key][1] - p[key][1] - low*angle_delta)/dt
    return {
        'state_' + side: state,
        'zone_' + side: zone,
        'pitch_' + side + '_deg': pitch,
        'ankle_' + side + '_y_m': ankle_y,
        'ankle_' + side + '_z_m': ankle_z,
        'clearance_' + side + '_m': ankle_z + low,
        'contact_' + side + '_front_y_m': front,
        'contact_' + side + '_rear_y_m': rear,
        'surface_' + side + '_mps': velocity,
    }


def parameters(curve, roller=None, sole=None, subdiv=1):
    """Yield one shared row per sample, including both endpoint frames.

    subdiv=1 gives 61 rows. Use subdiv=4 for 241 quarter-frame samples.
    The source module's nominal hull is a fallback for numerical previews.
    Supply the evaluated sole and roller together for the final table.
    """
    if not isinstance(subdiv, int) or subdiv < 1:
        raise ValueError("subdiv must be a positive integer")
    source = curve._ROCKER if sole is None else sole
    points = tuple({(float(y), float(z)) for _, y, z in source})
    steps = (curve.FRAMES - 1)*subdiv
    derivative_step = .002/(curve.FRAMES - 1)
    previous = 0.
    for i in range(steps + 1):
        t = i/steps
        pose = curve.sample(t, roller, sole)
        before = curve.sample(max(0., t-derivative_step), roller, sole)
        after = curve.sample(min(1., t+derivative_step), roller, sole)
        frame = 1 + i/subdiv
        x, y, z = pose['root']
        row = {
            'frame': frame, 'seconds': (frame-1)/curve.FPS,
            'event': _EVENTS.get(frame, ''),
            'root_x_m': x, 'root_y_m': y, 'root_z_m': z,
            'forward_m': -y, 'step_forward_m': -y - previous,
            'forward_mps': pose['speed'], 'hips_z_m': pose['hips'][2],
            'hips_pitch_deg': pose['angles']['hips'][0],
        }
        for side in ('L', 'R'):
            row.update(_shoe(side, pose, before, after, points, curve.FPS))
        previous = -y
        yield row


def export_csv(path, curve, roller=None, sole=None, subdiv=1):
    """Write one UTF-8 track to a path or text stream. Return the row count."""
    target = (nullcontext(path) if hasattr(path, 'write') else
              Path(path).open('w', encoding='utf-8', newline=''))
    with target as stream:
        writer = None
        count = 0
        for row in parameters(curve, roller, sole, subdiv):
            if writer is None:
                writer = csv.DictWriter(stream, fieldnames=tuple(row))
                writer.writeheader()
            writer.writerow({k: round(float(v), 9) if v is not None and
                             not isinstance(v, str) else v for k, v in row.items()})
            count += 1
    return count

