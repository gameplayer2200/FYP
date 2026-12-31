"""Measure the evaluated meshes in qa.geometry() under bind-to-pose T matrices.

Capture geo once in the neutral pose, after installing the finger bones. T[b]
maps a point in the original assembly to a world point, including root travel.
For Blender readback with an identity armature transform, use
    T = {b.name: b.matrix @ b.bone.matrix_local.inverted() for b in rig.pose.bones}
    check = SoleCheck(geo, roller=roller)
    hit = check.lowest(T)
    summary = check.analyze((frame, T, ground) for frame, T, ground in poses)

Distances are metres unless a field ends in _mm. The ground plane faces +Z.
Ground labels per foot: support (fixed), skid (intentional), free (air).
Without labels, a foot near the plane is assumed to be supporting. Use the
labels for slides. No forces are inferred. Only supplied samples are checked.
"""
from math import atan2, degrees
import numpy as np

FEET = ('foot.L', 'foot.R')
ANKLES = {'foot.L': np.array((.158, 0., .137)),
          'foot.R': np.array((-.158, 0., .137))}


class SoleCheck:
    def __init__(self, geo, roller=None):
        self.roller = roller
        self.meshes = {}
        for name, (bone, part, vertices, tris, *_) in geo.items():
            if not len(tris):
                continue
            # Exclude loose vertices. The minimum of a linear functional over
            # any triangle occurs at a vertex, even for bevelled contact pads.
            indices = np.unique(np.asarray(tris, dtype=np.intp))
            xyz = np.asarray(vertices, dtype=float)
            if indices[0] < 0 or indices[-1] >= len(xyz):
                raise ValueError('Invalid triangle indices for ' + name)
            if len(indices) != len(xyz):
                xyz = xyz[indices]
            if not np.isfinite(xyz).all():
                raise ValueError('Nonfinite geometry for ' + name)
            self.meshes.setdefault(bone, []).append((name, part, xyz))
        if not self.meshes:
            raise ValueError('Empty geometry')
        self.bones = tuple(self.meshes)
        self.boxes = {}
        body_lo, body_hi = [], []
        for bone, meshes in self.meshes.items():
            lo = np.array([p.min(axis=0) for _, _, p in meshes])
            hi = np.array([p.max(axis=0) for _, _, p in meshes])
            self.boxes[bone] = ((hi+lo)*.5, (hi-lo)*.5)
            body_lo.append(lo.min(axis=0))
            body_hi.append(hi.max(axis=0))
        lo, hi = np.array(body_lo), np.array(body_hi)
        self.centers, self.half = (hi+lo)*.5, (hi-lo)*.5

    def _extreme(self, bone, n):
        """Return the exact support vertex using conservative part bounds."""
        centers, half = self.boxes[bone]
        bound = centers @ n - half @ np.abs(n)
        best = float('inf')
        for i in bound.argsort():
            if bound[i] > best + 1.e-10:
                break
            name, part, xyz = self.meshes[bone][i]
            z = np.einsum('ij,j->i', xyz, n)
            j = int(z.argmin())
            if z[j] < best:
                best = float(z[j])
                result = (xyz[j], name, part)
        return result

    def lowest(self, T, bones=None):
        """Lowest world point on all meshes or on a named bone / iterable."""
        if bones is None:
            keys = self.bones
        else:
            keys = (bones,) if isinstance(bones, str) else tuple(bones)
        if not keys:
            raise ValueError('No bones requested')
        mats = np.array([np.asarray(T[b], dtype=float)[:3, :4] for b in keys])
        if not np.isfinite(mats).all():
            raise ValueError('Nonfinite pose')
        if keys == self.bones:
            n = mats[:, 2, :3]
            bound = (np.einsum('ij,ij->i', self.centers, n) + mats[:, 2, 3]
                     - np.einsum('ij,ij->i', self.half, np.abs(n)))
            order = bound.argsort()
        else:
            bound = None
            order = range(len(keys))
        best = float('inf')
        for i in order:
            if bound is not None and bound[i] > best + 1.e-10:
                break
            m, bone = mats[i], keys[i]
            v, name, part = self._extreme(bone, m[2, :3])
            point = m[:, :3] @ v + m[:, 3]
            if point[2] < best:
                best = float(point[2])
                hit = dict(z=best, bone=bone, part=part, object=name,
                           point=point.tolist())
        return hit

    def slip(self, T0, T1, bone):
        """Horizontal material motion [X,Y] in metres for a grounded pair.

        Prefer the calibrated roller for the original sagittal stride. Outside
        its angle range, and for turning or banking, track the same material
        point through both poses, chosen at the interval's mean ground normal.
        This avoids counting a change of support vertex as foot drift. Sample
        at half frames or finer to reduce midpoint approximation error.
        """
        a, b = (np.asarray(T[bone], dtype=float)[:3, :4] for T in (T0, T1))
        d = b-a
        if self.roller is not None and bone in ANKLES:
            if (np.max(np.abs(a[0, :3]-(1., 0., 0.))) < 1.e-6 and
                    np.max(np.abs(b[0, :3]-(1., 0., 0.))) < 1.e-6):
                p, q = (degrees(atan2(m[2, 1], m[2, 2])) for m in (a, b))
                if min(p, q) >= -30. and max(p, q) <= 91.:
                    delta = d[:2, :3] @ ANKLES[bone] + d[:2, 3]
                    delta[1] -= self.roller(q)[0] - self.roller(p)[0]
                    return delta
        n = a[2, :3] + b[2, :3]
        if np.linalg.norm(n) < 1.e-8:
            raise ValueError('Ambiguous half-turn contact, sample more finely')
        v = self._extreme(bone, n)[0]
        return d[:2, :3] @ v + d[:2, 3]

    def analyze(self, samples, floor=0., tolerance=.001, feet=FEET):
        """Stream (frame,T) or (frame,T,ground) in strictly increasing order.

        A hit below the plane by more than tolerance is counted as penetration.
        All declared contacts, including a wrongly airborne support, contribute
        to the contact error. Slip needs two measured contacts. A switch from
        skid to support or vice versa belongs to the skid interval.
        """
        if tolerance < 0:
            raise ValueError('Negative contact tolerance')
        feet = tuple(feet)
        rows = {k: dict(support_samples=0, skid_samples=0, missed_samples=0,
                        worst_contact_mm=0., peak_slip_mm=0., support_path_mm=0.,
                        skid_path_mm=0., intervals=[]) for k in feet}
        prev, last, min_hit, penetrations, count = {}, None, None, [], 0
        for sample in samples:
            frame, T, *extra = sample
            frame = float(frame)
            if last is not None and frame <= last:
                raise ValueError('Samples must have increasing frame numbers')
            ground = extra[0] if extra else None
            hit = self.lowest(T)
            hit['frame'] = frame
            if min_hit is None or hit['z'] < min_hit['z']:
                min_hit = hit
            if hit['z'] < floor - tolerance:
                penetrations.append(frame)
            for k in feet:
                row = rows[k]
                error = self.lowest(T, k)['z'] - floor
                mode = (ground[k] if ground is not None else
                        ('support' if abs(error) <= tolerance else 'free'))
                if mode not in ('support', 'skid', 'free'):
                    raise ValueError('Unknown ground label for '+k+': '+str(mode))
                if mode == 'free':
                    prev.pop(k, None)
                    continue
                row[mode+'_samples'] += 1
                row['worst_contact_mm'] = max(row['worst_contact_mm'], abs(error)*1000.)
                if abs(error) > tolerance:
                    row['missed_samples'] += 1
                    prev.pop(k, None)
                    continue
                if k in prev:
                    oldmode, oldmat = prev[k]
                    label = 'skid' if 'skid' in (mode, oldmode) else 'support'
                    delta = self.slip({k: oldmat}, T, k)*1000.
                    ds = float(np.linalg.norm(delta))
                    row[label+'_path_mm'] += ds
                    if label == 'support':
                        row['peak_slip_mm'] = max(row['peak_slip_mm'], ds)
                    runs = row['intervals']
                    if not runs or runs[-1]['mode'] != label or runs[-1]['end'] != last:
                        runs.append(dict(mode=label, start=last, end=last, path_mm=0.,
                                         peak_step_mm=0., net_xy_mm=[0., 0.]))
                    run = runs[-1]
                    run['end'] = frame
                    run['path_mm'] += ds
                    run['peak_step_mm'] = max(run['peak_step_mm'], ds)
                    run['net_xy_mm'] = (run['net_xy_mm']+delta).tolist()
                # A generator can reuse its matrices, so retain independent copies.
                prev[k] = (mode, np.array(T[k], dtype=float, copy=True))
            count += 1
            last = frame
        if not count:
            raise ValueError('No poses supplied')
        clearance = float(min_hit['z']-floor)*1000.
        return dict(samples=count, lowest=min_hit, min_clearance_mm=clearance,
                    penetration_mm=max(0., -clearance), penetration_frames=penetrations,
                    tolerance_mm=tolerance*1000., feet=rows)
