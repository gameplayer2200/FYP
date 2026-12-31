"""Check 03's station meshes as stored in Unity, without starting the editor.

Run python BlenderSource/MetroReverse/verify_station.py (requires NumPy).
Add --export after running claims.py to also check the Blender-to-Unity handoff.
"""
import argparse
from itertools import combinations
from pathlib import Path
import re
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Props/MetroReverse"
# These are the packed channels written by ClaimsImporter.MeshFor.
VERTEX = [("pos", "<3f"), ("normal", "<3f"), ("rgba", "u1", 4)]
PAINT = {bytes.fromhex(c) for c in ("cf943d00", "d5953600", "d3c5a000")}


def check(condition, message):
    if not condition:
        raise ValueError(message)


def load(name, compare_export):
    source = (ART / (name + ".asset")).read_text("utf-8-sig")

    def field(key):
        found = re.search(r"^\s*" + key + r": (\w+)", source, re.M)
        check(found, f"{name} needs a serialized Unity mesh with {key}")
        return found[1]

    vertices = np.frombuffer(bytes.fromhex(field("_typelessdata")), VERTEX + [("uv", "<2f")])
    check(len(vertices) == int(field("m_VertexCount")), f"{name} vertex layout changed")
    index_type = {"0": "<u2", "1": "<u4"}[field("m_IndexFormat")]
    indices = np.frombuffer(bytes.fromhex(field("m_IndexBuffer")), index_type)
    geometry = vertices[indices]
    if compare_export:
        path = ROOT / "Library/MetroReverse" / (name + ".bin")
        raw = np.fromfile(path, dtype=VERTEX + [("uv", "u1", 2)], offset=4)
        for key in ("pos", "normal", "rgba", "uv"):
            check(np.array_equal(raw[key], geometry[key]), f"{name} differs from Blender in {key}")
    return geometry.reshape(-1, 3)


def plan_overlap(a, b):
    # Strict separating axes. Adjoining triangles may share a line or vertex.
    for triangle in (a, b):
        for x, z in triangle - np.roll(triangle, 1, axis=0):
            axis = np.array([-z, x]) / np.hypot(x, z)
            u, v = a @ axis, b @ axis
            if min(u.max(), v.max()) - max(u.min(), v.min()) <= 1e-6:
                return False
    return True


def check_paint(triangles):
    # The nominal station shift reduces float32 precision along X.
    for offset in (0, -25000):
        p = triangles.copy()
        p[:, :, 0] = (p[:, :, 0] + offset).astype("f4").astype("f8") - offset
        up = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])[:, 1]
        check(np.all(up > 1e-7), f"Reversed or collapsed floor markings at X={offset}")
        for i, j in combinations(range(len(p)), 2):
            a, b = p[i], p[j]
            if abs(a[0, 1] - b[0, 1]) > .004:
                continue
            if plan_overlap(a[:, (0, 2)], b[:, (0, 2)]):
                raise ValueError(f"Floor marking overlap at X={offset} near {a.mean(0)}")


def horizontal_faces(tri, y):
    return tri[np.max(abs(tri[:, :, 1] - y), axis=1) < 1e-5]


def check_bridge(bridge):
    # Top of the two landings is 3.42 m. Strip end caps must miss the side walls.
    caps = horizontal_faces(bridge, 3.4295)
    for x, width, start, end, count in [(-4.1, 9.2, 32.118, 34.326, 12),
                                        (-7.274, 1.986, 34.326, 46.882, 71)]:
        strip = caps[(caps[:, :, 2].min(1) > start) & (caps[:, :, 2].max(1) < end)]
        check(len(strip) == count * 2, f"Expected {count} anti-slip strips near X={x}")
        inset = width / 2 - np.abs(strip[:, :, 0] - x).max()
        check(inset >= .0199, f"Strip ends too close to bridge edge at X={x} ({inset:.5f} m)")


def check_tracks(tracks):
    # Contact plane of NightTrainArt.Shell, in the station coordinate system.
    tops = horizontal_faces(tracks, -.771)
    east = tops[tops[:, :, 0].min(1) > 5]
    check(len(east) == 4, "Expected two east rail heads at Y=-0.771")
    for side in (-1, 1):
        center = 6.66 + side * .92 * .85
        rail = east[np.abs(east[:, :, 0].mean(1) - center) < .1]
        check(len(rail) == 2, f"Missing rail under tread at X={center}")
        x = rail[:, :, 0]
        check(abs((x.min() + x.max()) / 2 - center) < 1e-4, f"Rail offset at X={center}")
    floor = horizontal_faces(tracks, 0)
    bay = floor[(floor[:, :, 0].min(1) < -11.6) & (floor[:, :, 2].max(1) > 56.98)]
    check(len(bay) == 2 and abs(bay[:, :, 0].max() + 9) < 1e-4, "West bay seam moved")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--export", action="store_true", help="compare Library/MetroReverse/*.bin")
    args = parser.parse_args()
    patches = []
    for name, expected in [("ClaimsHall", 44), ("Footbridge", 38), ("Tracks", 24)]:
        mesh = load(name, args.export)
        tri = mesh["pos"].astype("f8")
        unique = {tuple(sorted(map(tuple, t))) for t in tri.round(5)}
        check(len(unique) == len(tri), f"{name} contains duplicate faces")
        paint = np.array([bytes(c) in PAINT for c in mesh["rgba"][:, 0]])
        floor = np.concatenate([horizontal_faces(tri[paint], y) for y in (.005, .010)])
        check(len(floor) == expected, f"{name} has {len(floor)} flat marking faces, expected {expected}")
        patches.extend(floor)
        if name == "Footbridge":
            check_bridge(tri)
        elif name == "Tracks":
            check_tracks(tri)
        else:
            flat = tri[np.ptp(tri[:, :, 1], axis=1) < 1e-5]
            plan = flat[:, :, (0, 2)]
            centers = (plan.min(1) + plan.max(1)) * .5
            for center in [(-9.14, 40), (9.14, 40), (0, 21), (0, 59)]:
                size = (.32, 38) if center[0] else (18.024, .32)
                at_beam = np.all(np.abs(centers - center) < .02, axis=1)
                spans = np.all(np.abs(np.ptp(plan, axis=1) - size) < .05, axis=1)
                heights = flat[at_beam & spans, 0, 1]
                check(np.count_nonzero(abs(heights + .015) < 1e-5) == 2 and heights.max() < -.014,
                      f"Missing, duplicated or protruding retaining beam at {center}")
    check_paint(np.array(patches))
    print("PASS: 106 marking faces, 83 bridge strips, west passage, east rail contacts")


if __name__ == "__main__":
    main()
