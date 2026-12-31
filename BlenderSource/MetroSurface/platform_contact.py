"""Bake contact from stationary Blender meshes into one sparse, greyscale ground map.
Three non-overlapping rectangles use Unity metres and floor height. Never bake
pickup shadows, animated door leaves or anything belonging to another world.
"""
import json
import struct
import zlib
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

# Floor height, origin XZ, texels/m, pixel offset, extent. Same layout in MetroPlatform.
ISLAND = (94.033, (-50.75, 26), (20, 12), (0, 0), (128, 2048))
HALL = (108.806, (-24, 140), (14, 14), (132, 4), (376, 852))
TRAIN = (94.35, (-43.5, 169), (76, 76), (158, 932), (304, 948))


def blurred(a, sigma, axis):
    radius = max(1, round(3*sigma))
    w = np.exp(-.5 * (np.arange(-radius, radius+1, dtype=float) / sigma)**2)
    w /= w.sum()
    return np.apply_along_axis(lambda x: np.convolve(x, w, mode='same'), axis, a)


def bake(objects, placements, path):
    fields = {key: np.zeros((key[-1][1], key[-1][0]), dtype=np.float32)
              for key in (ISLAND, HALL, TRAIN)}
    basis = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
    upward = Vector((0, 1, 0))

    def trace(key, name, m):
        obj = objects.get(name)
        if not obj:
            return
        floor, origin, density, offset, extent = key
        coverage = fields[key]
        transform = m @ basis.inverted()
        v = [transform @ p.co for p in obj.data.vertices]
        pts = np.array([tuple(p) for p in v])
        if min(pts[:,1]) > floor + .7:
            return
        px = (pts[:,(0,2)] - origin) * density
        x0, z0 = np.maximum(0, np.floor(px.min(axis=0)).astype(int))
        x1, z1 = np.minimum(extent, np.ceil(px.max(axis=0)).astype(int))
        tree = BVHTree.FromPolygons(v, [tuple(poly.vertices) for poly in obj.data.polygons])
        for j in range(z0, z1):
            z = origin[1] + (j+.5)/density[1]
            for i in range(x0, x1):
                x = origin[0] + (i+.5)/density[0]
                # Start clear of the top skin of the carriage floor itself.
                start = .035 if key is TRAIN else .012
                d = tree.ray_cast((x, floor+start, z), upward, .8)[3]
                if d is not None:
                    coverage[j,i] = max(coverage[j,i], .90/(1+d*3.6))

    for name, row in json.loads(placements.read_text(encoding="utf-8-sig")):
        m = Matrix([row[k:k+4] for k in range(0,16,4)])
        if name in {"ArcadeBay", "ArcadeCabinet", "Charger", "ChargerBay", "DutyDesk",
                    "BaggageRack", "TapeCase", "VoltageSign", "PowerRelay",
                    "SouthTrench", "ServiceLanding", "ServiceCatwalk"}:
            trace(ISLAND, name, m)
        elif name == "PlatformGuide":
            for foot in ("Cab_Foot_L", "Cab_Foot_R", "Cab_Shin_L", "Cab_Shin_R"):
                trace(ISLAND, foot, m)
        elif name.startswith("Work"):
            trace(HALL, name, m)
        elif name == "TrainInterior":
            trace(TRAIN, name, m)

    # Cast very fine supports (clock poles and the two steel guards) that have
    # less than a texel of visible ground contact. Wider halos pool below cabinets.
    for field, x, z, radius in [(ISLAND, -46.6, 140.2, .13), (ISLAND, -48.9, 129, .13),
                                (ISLAND, -45.4, 127.9, .15), (ISLAND, -45.1, 173.2, .15)]:
        _, (x0, z0), (sx, sz), _, _ = field
        a = fields[field]
        yy, xx = np.ogrid[:a.shape[0], :a.shape[1]]
        r2 = (x0+(xx+.5)/sx-x)**2 + (z0+(yy+.5)/sz-z)**2
        np.maximum(a, .85*np.exp(-r2/(radius*radius)), out=a)

    full = np.ones((2048, 512), dtype=np.float32)
    for key, coverage in fields.items():
        _, _, (sx, sz), (x, z), (w, h) = key
        shade = np.zeros_like(coverage)
        for weight, width in ((.48,.046),(.55,.19),(.26,.48)):
            shade += weight*blurred(blurred(coverage, sx*width, 1), sz*width, 0)
        full[z:z+h,x:x+w] = np.clip(1-shade, .16, 1)
    # Grayscale PNG in the default sRGB import mode. Zero-filtered scanlines.
    a = np.round(255*(1.055*full**(1/2.4)-.055)).astype(np.uint8)
    raw = b''.join(b'\0'+row.tobytes() for row in a[::-1])

    def chunk(k, data):
        return struct.pack('>I',len(data))+k+data+struct.pack('>I',zlib.crc32(k+data))
    header = struct.pack('>IIBBBBB', 512, 2048, 8, 0, 0, 0, 0)
    out = b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',header)+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b'')
    path.write_bytes(out)
    print('Station contact', int((a<250).sum()), 'shaded texels')
