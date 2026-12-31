"""Fit the Metro shell ends in Blender before packing Interchange.blend.

Dimensions use Unity metres. A modular tunnel section is extruded along -X,
with 48 distinct points at each end. Match the next profile instead of scaling
the whole section or changing the collision mesh. Retain the original UVs.
"""
from pathlib import Path
import struct

import bpy


def build_tunnel_joints(folder):
    folder = Path(folder)
    stock = list(struct.iter_unpack('<8f', (folder/'tunnel.raw').read_bytes()[4:]))
    start = {v[:3] for v in stock if v[0] > 4.99}
    end = {v[:3] for v in stock if v[0] < -4.99}
    assert len(start) == len(end) == 48
    collection = bpy.data.collections.new('Tunnel returns · render only')
    bpy.context.scene.collection.children.link(collection)
    collection.hide_render = collection.hide_viewport = True

    def write(key, rows):
        # Include the five reusable lengths and two cutaway shells as editable
        # meshes, keeping their axis conversion separate from the hall bake.
        mesh = bpy.data.meshes.new(key)
        pts = list(dict.fromkeys(v[:3] for v in rows))
        idx = {p: i for i, p in enumerate(pts)}
        tri = [(idx[rows[j+2][:3]], idx[rows[j+1][:3]], idx[rows[j][:3]])
               for j in range(0, len(rows), 3)]
        mesh.from_pydata([(x, z, y) for x, y, z in pts], [], tri)
        mesh.update()
        layer = mesh.uv_layers.new()
        for poly in mesh.polygons:
            for loop in poly.loop_indices:
                layer.data[loop].uv = rows[poly.index*3+2-loop%3][6:]
        collection.objects.link(bpy.data.objects.new(key, mesh))
        with (folder/(key+'.mesh')).open('wb') as f:
            f.write(struct.pack('<ii', len(tri), 1))
            for j, row in enumerate(rows):
                if j % 3 == 0:
                    f.write(struct.pack('<i', 0))
                f.write(struct.pack('<8f', *row))

    def fit(name, length, cross, rise, cut_in=0):
        # Local Y/Z describe the transverse ring. Successive pieces in the
        # source scene have a small lateral offset at the four long joins.
        lookup = {}
        for x, y, z in end:
            u, v, w = min(start, key=lambda q: (q[1]-y)**2+(q[2]-z)**2)
            assert abs(v-y)+abs(w-z) < .0001
            lookup[(x,y,z)] = (u-length, v+rise, w+cross)
        rows = []
        for row in stock:
            p = row[:3]
            if p in lookup:
                p = lookup[p]
            elif cut_in:
                p = (p[0]-cut_in, p[1], p[2])
            rows.append((*p, *row[3:]))
        write(name, rows)

    fit('TunnelRun9599', 9.599004, -.001008, .000035)
    fit('TunnelRun9970', 9.969997, -.000008, .000036)
    fit('TunnelRun9960', 9.960010, -.000008, .000036)
    # The maintenance entrance uses a different cross-section. Trim the
    # adjoining ends longitudinally only, leaving its raised sill untouched.
    write('TunnelSouthLanding', [(x+.00196 if x<0 else x, *tail)
                                for x, *tail in stock])
    fit('TunnelNorthLanding', 9.959990, -.000008, .000036, .03781)

    # These two pieces are exported in world space, with the pump openings
    # already cut. Move only the last ring, never the cutout or its jambs.
    for i, trim in enumerate((.029884, .03987)):
        raw = (folder/f'HallShell{i}.mesh').read_bytes()
        rows = []
        for tri in struct.iter_unpack('<i24f', raw[8:]):
            rows.extend((tri[1:9], tri[9:17], tri[17:25]))
        high = max(p[2] for p in rows)
        for k, (x, y, z, *tail) in enumerate(rows):
            if z > high-.001:
                rows[k] = (x-.000009, y+.000034, z-trim, *tail)
        write(f'TunnelPumpReturn{i}', rows)
