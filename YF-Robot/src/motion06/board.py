"""Lossless, row-major contact sheet from Blender viewport RGBA8 buffers."""
import struct
import zlib
from pathlib import Path

_ROOT = Path('E:/Github/FYP/YF-Robot').resolve()
_GRAY = bytes((31, 36, 42, 255))


def _rows(frames, W, H, cols, gutter):
    """Yield one top-down row at a time, without holding a second set of frames."""
    stride = W * 4
    gap = _GRAY * gutter
    blank = _GRAY * W
    divider = _GRAY * (cols * W + (cols - 1) * gutter)
    for start in range(0, len(frames), cols):
        if start:
            for _ in range(gutter):
                yield divider
        group = frames[start:start + cols]
        empty = [blank] * (cols - len(group))
        for y in reversed(range(H)):
            i = y * stride
            yield gap.join([frame[i:i + stride] for frame in group] + empty)


def _png(out, rows, width, height):
    def chunk(tag, data):
        out.write(struct.pack('>I', len(data)))
        out.write(tag)
        out.write(data)
        out.write(struct.pack('>I', zlib.crc32(data, zlib.crc32(tag))))

    out.write(b'\x89PNG\r\n\x1a\n')
    chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
    stream = zlib.compressobj(level=3)
    for row in rows:
        block = stream.compress(b'\0' + row)
        if block:
            chunk(b'IDAT', block)
    chunk(b'IDAT', stream.flush())
    chunk(b'IEND', b'')


def sheet(path, frames, W, H, cols=3, gutter=4):
    """Write one PNG. Inputs are consecutive bottom-up capture(raw=True) buffers.

    Frame 0 is top left. Unused cells and gaps are dark gray. Absolute paths
    must stay inside YF-Robot. A bare name goes in screenshots/v6, while a
    relative path with directories is resolved from YF-Robot.
    """
    if (not all(type(v) is int for v in (W, H, cols, gutter))
            or min(W, H, cols) < 1 or gutter < 0):
        raise ValueError('Expected positive integer W, H, cols and a nonnegative gutter')
    buffers = [memoryview(data).cast('B') for data in frames]
    if not buffers or any(len(buf) != W * H * 4 for buf in buffers):
        raise ValueError('Expected at least one W x H viewport frame in RGBA8')
    dest = Path(path)
    if not dest.is_absolute():
        dest = (_ROOT / 'screenshots/v6' if len(dest.parts) == 1 else _ROOT) / dest
    if not dest.suffix:
        dest = dest.with_suffix('.png')
    dest = dest.resolve()
    rel = dest.relative_to(_ROOT)
    if dest.suffix.lower() != '.png' or any(p.startswith('.') or ':' in p for p in rel.parts):
        raise ValueError('Expected a PNG destination inside YF-Robot')
    rows = (len(buffers) + cols - 1) // cols
    width = cols * W + (cols - 1) * gutter
    height = rows * H + (rows - 1) * gutter
    dest.parent.mkdir(exist_ok=True, parents=True)
    with dest.open('wb') as out:
        _png(out, _rows(buffers, W, H, cols, gutter), width, height)
    return str(dest)
