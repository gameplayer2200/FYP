"""Regression checks for Metro's static hall, after Blender exports the station.
Run with Python + NumPy. For line-of-sight tests, use Blender with -- --visible.
Distances in m, area in m². No Unity editor required.
"""
from pathlib import Path
from collections import Counter, defaultdict
import sys
import json
import struct
import numpy as np

FORMAT = np.dtype([('slot','<i4'), ('verts','<f4',(3,8))])
# Unity positions around z=120 have floating point resolution of about 8 µm.
EPS = 0.000045


def read_parts(folder):
    data = json.loads((folder / 'Hall.json').read_text('utf8'))
    for part in data['parts']:
        if part['kind'] != 'metal':
            continue
        name = part['key']
        mesh = folder / ('Hall_' + name + '.mesh')
        count, slots = struct.unpack_from('<ii', mesh.read_bytes())
        raw = np.fromfile(mesh, FORMAT, offset=8)
        assert len(raw) == count and slots == 1 and (raw['slot'] == 0).all(), name
        samples = np.fromfile(mesh.with_suffix('.lit'), '<f4').reshape((-1, 3, 2))
        assert len(samples) == count and np.isfinite(samples).all(), name
        assert (samples >= 0).all() and (samples <= 1).all(), name
        v = raw['verts']
        assert np.isfinite(v).all(), name
        pts = v[:, :, :3].astype('f8') + [part['x'], part['y'], part['z']]
        normal = v[:,0,3:6].astype('f8')
        yield name, pts, normal


def intersection(a, b):
    # Clip a triangle in the plane of its dominant normal component.
    poly = list(a)
    for i in range(3):
        start = b[i-1]
        u, v = b[i]-start
        normal = np.array([-v, u])
        if (b[(i+1)%3]-start) @ normal < 0:
            normal *= -1
        output = []
        for j, end in enumerate(poly):
            prev = poly[j-1]
            lo = (prev-start) @ normal
            hi = (end-start) @ normal
            if (lo < 0) != (hi < 0):
                output.append(prev+(end-prev)*(lo/(lo-hi)))
            if hi >= 0:
                output.append(end)
        if len(output) < 3:
            return 0, None
        poly = output
    q = np.asarray(poly)-poly[0]
    return abs((q[:-1,0]*q[1:,1]-q[1:,0]*q[:-1,1]).sum())*.5, np.asarray(poly)


def overlaps(pts, normals):
    # The broad phase uses the authored normal. The narrow phase checks
    # all six vertices against the same plane and then clips the triangles.
    groups = defaultdict(list)
    for i, n in enumerate(np.round(normals, 4)):
        groups[tuple(n)].append(i)
    for direction, rows in groups.items():
        axis = np.argmax(np.abs(direction))
        ids = np.array(rows)
        plane = pts[ids,0,:] @ direction
        order = plane.argsort()
        ids = ids[order]
        plane = plane[order]
        end = np.searchsorted(plane, plane+EPS, side='right')
        uv = np.delete(pts[ids], axis, axis=2)
        low, high = uv.min(1), uv.max(1)
        for j, last in enumerate(end):
            if last <= j+1:
                continue
            ii = slice(j+1,last)
            candidates = np.flatnonzero(((low[ii]<high[j]-1.e-6) & (high[ii]>low[j]+1.e-6)).all(1))
            for k in candidates+j+1:
                i1, i2 = ids[j], ids[k]
                if abs((pts[i2]-pts[i1,0]) @ normals[i1]).max() > EPS:
                    continue
                area, polygon = intersection(uv[j],uv[k])
                area /= abs(direction[axis])
                if area > 1.e-7:
                    yield i1, i2, area, polygon


def hall_views():
    # Head height on both floors, both stairs, the pump room and west entry.
    eyes = []
    for dx in [-26.8,-25,-23.48,-22.1,-20.24,-18.55,-17.25,-15.6,-14,-12.9,-11,-9,-7,-5,-3.6,-2,-1,.15]:
        for dz in np.arange(107.5,140.66,1.5):
            if not(-19<dx<-9 and 119.7<dz<131) and not((dx<-18 and 133.67<dz<137.34) or (dx>-10.5 and 108.36<dz<111.64)):
                eyes.append((dx,100.65,dz))
            if dx>=-6.76 or (-10.34<=dx and dz>=120) or (-24.85<=dx and 111.68<=dz<=120) or (-24.85<=dx<=-21.94 and 107.45<=dz<=111.68):
                eyes.append((dx,110.46,dz))
    for x1,x2,z,y in [(-22.6,-15.5,135.51,0),(-13.86,-6.76,135.51,4.895),(-6.1,-13.2,110,0),(-14.84,-21.94,110,4.895)]:
        for j in range(7):
            for e in [0,1.2,-1.2]:eyes.append((x1+(x2-x1)*j/6,100.77+y+4.895*j/6,z+e))
    for x in [-58.1,-59.4,-60,-61.7,-62.65,-63.55,-64.68,-65.36]:
        for z in np.arange(95.97,112.56,1.19):eyes.append((x,95.68,z))
    for x in np.arange(-31.7,-27.5,0.62):
        for z in [128.3,129.5,130.7]:eyes.append((x,100.6,z))
    return np.array(eyes)


def visibility(verts):
    """Optional Blender pass. Reject buried contacts before reporting defects."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    tree = BVHTree.FromPolygons(verts.reshape(-1, 3).tolist(),
                               np.arange(3*len(verts)).reshape(-1, 3).tolist(),
                               all_triangles=True)
    eyes = hall_views()
    print('Testing exposures from', len(eyes), 'camera positions')

    def visible(i, normal, area, polygon):
        axis = int(abs(normal).argmax())
        center = polygon.mean(0)
        for uv in [center] + [.2*center + .8*corner for corner in polygon]:
            point = np.insert(uv, axis, 0.)
            point[axis] = np.dot(verts[i,0]-point, normal)/normal[axis]
            offset = eyes-point
            facing = offset @ normal
            ids = np.flatnonzero(facing > .01)
            distances = np.linalg.norm(offset[ids], axis=1)
            # Limit work on subpixel seams. Forecast projected area at 900p.
            for k in np.argsort(distances)[:40]:
                j, length = ids[k], distances[k]
                if area*facing[j]*700000/(length**3) < 1.2:
                    continue
                hit = tree.ray_cast(Vector(eyes[j]), Vector(-offset[j]/length), length+.0008)
                if hit[2] is not None and abs(hit[3]-length) < .00025:
                    return True
        return False
    return visible


def scan(folder, full=False, visible=False):
    parts = list(read_parts(folder))
    names = [key for key, pts, normal in parts for _ in pts]
    verts = np.concatenate([pts for key,pts,n in parts])
    normals = np.concatenate([n for key,pts,n in parts])
    print(f'{len(parts)} static meshes, {len(verts)} triangles')
    ids = Counter(tuple(sorted(map(tuple,v)))+(tuple(n),) for v,n in zip(verts,normals))
    duplicates = sum(value-1 for value in ids.values())
    print('Exact duplicate triangles',duplicates)
    counts = Counter()
    samples = []
    exposed = visibility(verts) if visible else None
    for i,j,area,polygon in overlaps(verts,normals):
        if exposed and exposed(i, normals[i], area, polygon):
            counts['exposed'] += 1
            if counts['exposed'] <= 12:
                print('Visible overlap', names[i], names[j], verts[i].mean(0).round(4))
        a,b = sorted((names[i],names[j]))
        low = np.maximum(verts[i].min(0),verts[j].min(0))
        high = np.minimum(verts[i].max(0),verts[j].max(0))
        x,y,z = (low+high)/2
        nx,ny,nz = normals[i]
        if (a,b) == ('Gallery','SouthPortal') and ny > .99 and abs(y-108.82)<EPS:
            counts['gallery above shutter'] += 1
        if a == b == 'Dispatch' and abs(nz) > .99 and min(abs(z-u) for u in (115.37,117.67,117.70))<EPS and min(abs(x-u) for u in (-14.54,-22.2))<.4:
            counts['dispatch jambs'] += 1
        if ny > .99 and (a,b) in (('Gallery','Switchbacks'),('Switchbacks','Switchbacks')) and min(abs(y-u) for u in (108.82,103.925))<EPS:
            counts['stair landings'] += 1
        if a == b == 'StationOffice' and ny > .99 and abs(y-102.945)<EPS:
            counts['office roof'] += 1
        if full:
            samples.append((area,a,b,x,y,z,nx,ny,nz))
    for key in ('dispatch jambs','gallery above shutter','stair landings','office roof'):
        print(f'{key}: {counts[key]} overlapping triangle pairs')
    if exposed:
        print('Visible overlap candidates', counts['exposed'])
    if full:
        print('All candidate pairs including hidden surfaces',len(samples))
        for entry in sorted(samples, reverse=True):
            print('%.7f %s %s %.5f %.5f %.5f %.4f %.4f %.4f' % entry)
    return not (duplicates or sum(counts.values()))


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2]/'Library/MetroSurface')
    parser.add_argument('--full', action='store_true')
    parser.add_argument('--visible', action='store_true', help='requires Blender')
    args = parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else None)
    if not scan(args.folder, args.full, args.visible):
        raise SystemExit('Metro surface check failed')
