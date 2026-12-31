"""Recheck the two surfaces in the saved Metro walkthrough. Requires Pillow and NumPy."""
from pathlib import Path

import numpy as np
from PIL import Image


def approach(points):
    eye = np.array([-11.72, 110.565, 116.52])
    forward = np.array([-14.54, 109.96, 115.53])-eye
    forward /= np.linalg.norm(forward)
    right = np.cross([0., 1., 0.], forward)
    right /= np.linalg.norm(right)
    up = np.cross(forward, right)
    origins = eye+np.outer(np.linspace(-.35, .35, 17), right)
    v = points[None, :, :]-origins[:, None, :]
    focal = 360/np.tan(np.deg2rad(59*.5))
    uv = np.stack([639.5+focal*(v@right)/(v@forward),
                   359.5-focal*(v@up)/(v@forward)], axis=-1)
    inside = (uv >= 1).all(2) & (uv < [1278, 718]).all(2)
    return uv[:, inside.all(0)]


def sample(folder, coords):
    values = []
    for i, uv in enumerate(coords):
        with Image.open(folder/f'Step{i:02d}.webp') as image:
            assert image.size == (1280, 720)
            rgb = np.array(image.convert('RGB'))
        x, y = uv.astype(int).T
        dx, dy = (uv-np.floor(uv)).T[:, :, None]
        top = (1-dx)*rgb[y, x]+dx*rgb[y, x+1]
        bottom = (1-dx)*rgb[y+1, x]+dx*rgb[y+1, x+1]
        values.append((1-dy)*top+dy*bottom)
    colors = np.asarray(values)
    brightness = colors @ np.array([.2126, .7152, .0722])
    delta = np.diff(brightness, axis=0)
    signs = np.where(abs(delta)>12, np.sign(delta), 0)
    reversals = (signs[1:]*signs[:-1] < 0).sum(axis=0)
    return int((reversals >= 2).sum()), np.percentile(np.ptp(colors, axis=0).max(1), 95)


if __name__ == '__main__':
    base = Path(__file__).resolve().parent
    x, y = np.meshgrid(np.linspace(-14.642, -14.438, 30), np.linspace(109.2, 111.185, 160))
    jamb = np.stack([x, y, np.full_like(x, 115.37)], -1)
    x, z = np.meshgrid(np.linspace(-17.2, -13.12, 144), np.linspace(115.90, 116.104, 18))
    floor = np.stack([x, np.full_like(x, 108.82), z], -1)
    for name, points in [('jamb', jamb), ('floor', floor)]:
        coords = approach(points.reshape(-1, 3))
        for phase in ('Before', 'After'):
            count, p95 = sample(base/phase, coords)
            print(f'{name} {phase}  {count}/{coords.shape[1]} repeated changes, P95 RGB range {p95:.2f}')
            if phase == 'After' and count:
                raise SystemExit('Inspect the moving view for shimmers')
