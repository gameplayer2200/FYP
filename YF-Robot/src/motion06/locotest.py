"""Readback audit for the in-place UAL gait actions, including reverse Walk.

Load after locomotion.py and construct shoe = SoleCheck(geo, roller=roller).
Input keys are elapsed 30 Hz frames (fractional keys allowed), not scene
frame numbers. Each pose maps assembled coordinates to the observed pose.
No Blender state, input transforms or source clips are changed here.
"""


def gait_contact(state, frames):
    """Measure foot contact against a virtual moving floor in world metres.

    The sign of velocity_y_m_s is the actor's travel direction. The runner's
    two airborne phases are intentional. Determine support by source phase,
    not observed height, so a floating sole cannot hide its contact error.
    peak_slip_mm is measured per adjacent support sample. path_mm sums those
    distances over a foot's support spans, not over swing or the whole boot.
    """
    from math import floor, hypot, isfinite

    backward = state == 'Backward'
    period, belt, _, left, right = _GAIT06['Walk' if backward else state]
    vy = belt if backward else -belt
    rows = sorted(((float(f), T) for f, T in frames.items()), key=lambda p: p[0])
    if not rows or rows[0][0] != 0.:
        raise ValueError('gait_contact requires poses starting at frame 0')
    gaps = [b[0]-a[0] for a, b in zip(rows, rows[1:])]
    if any(not isfinite(f) for f, _ in rows) or any(dt <= 0. for dt in gaps):
        raise ValueError('Invalid frame sequence')
    result = dict(state=state, fps=30, period_frames=period, samples=len(rows),
                  last_frame=rows[-1][0], max_interval_frames=max(gaps, default=0.),
                  velocity_y_m_s=30.*vy, tolerance_mm=1., feet={})
    for bone, (strike, release) in (('foot.L', left), ('foot.R', right)):
        foot = dict(support_samples=0, support_pairs=0, missed_samples=0,
                    worst_contact_mm=0., worst_contact_frame=None,
                    peak_slip_mm=0., peak_slip_interval=None, path_mm=0.,
                    intervals=[])
        result['feet'][bone] = foot
        previous = None
        for f, T in rows:
            z = float(shoe.lowest(T, bone)['z'])*1000.
            if not isfinite(z):
                raise ValueError(('Nonfinite sole height', state, bone, f))
            if 'min_clearance_mm' not in foot or z < foot['min_clearance_mm']:
                foot.update(min_clearance_mm=z, lowest_frame=f)
            phase = period-f if backward else f
            cycle = floor((phase-strike+1.e-8)/period)
            if phase-strike-cycle*period > release-strike+1.e-8:
                previous = None
                continue
            foot['support_samples'] += 1
            if abs(z) > result['tolerance_mm']:
                foot['missed_samples'] += 1
            if foot['worst_contact_frame'] is None or abs(z) > foot['worst_contact_mm']:
                foot.update(worst_contact_mm=abs(z), worst_contact_frame=f)
            if previous is None or previous[0] != cycle:
                span = dict(start=f, end=f, path_mm=0., net_xy_mm=[0., 0.])
                foot['intervals'].append(span)
            else:
                _, old, T0 = previous
                # The controller displaces the root linearly. Add its Y
                # translation after measuring the calibrated rolling sole.
                dx, dy = shoe.slip(T0, T, bone)
                dx = float(dx)*1000.
                dy = (float(dy) + vy*(f-old))*1000.
                dist = hypot(dx, dy)
                if not isfinite(dist):
                    raise ValueError(('Nonfinite support slip', state, bone, old, f))
                foot['support_pairs'] += 1
                foot['path_mm'] += dist
                if foot['peak_slip_interval'] is None or dist > foot['peak_slip_mm']:
                    foot.update(peak_slip_mm=dist, peak_slip_interval=[old,f])
                span['end'] = f
                span['path_mm'] += dist
                span['net_xy_mm'][0] += dx
                span['net_xy_mm'][1] += dy
            previous = (cycle, f, T)
    feet = tuple(result['feet'].values())
    result.update(
        both_feet_sampled=all(x['support_pairs'] > 0 for x in feet),
        peak_slip_mm=max(x['peak_slip_mm'] for x in feet),
        worst_contact_mm=max(x['worst_contact_mm'] for x in feet),
        missed_samples=sum(x['missed_samples'] for x in feet),
        penetration_mm=max(0., -min(x['min_clearance_mm'] for x in feet)))
    return result

