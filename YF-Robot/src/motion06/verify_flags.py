"""Read action fake-user bits directly from a Blender 5.x file, without bpy.

Append clears the fake-user bit even when the original file contains it.
Usage: python -B verify_flags.py path/to/Motion06.blend [--expect 33] [--startup]
Read-only. Supports the project's little-endian 17-01 header and Zstandard.
"""
import argparse
import hashlib
import io
import json
import math
import os
import re
import struct
from pathlib import Path

_MAX_BYTES = 256 << 20
_FAKE_USER = 1 << 9  # Blender source/blender/makesdna/DNA_ID.h
_HEAD = struct.Struct('<4sIQQQ')


def _unpack(raw):
    if raw.startswith(b'BLENDER'):
        return raw
    if not raw.startswith(b'\x28\xb5\x2f\xfd'):
        raise ValueError('Expected a plain or Zstandard-compressed .blend')
    try:
        from compression import zstd
    except ImportError:
        # Python <3.14 on the production PC uses its Git for Windows library.
        import ctypes as c
        if os.name == 'nt':
            dll = Path(os.environ.get('ProgramFiles', r'C:\Program Files')) / 'Git/mingw64/bin/libzstd.dll'
            if not dll.is_file():
                raise RuntimeError('Use Python 3.14+ or a Git for Windows installation with libzstd')
            lib = c.CDLL(str(dll))
        else:
            from ctypes.util import find_library
            name = find_library('zstd')
            if not name:
                raise RuntimeError('Use Python 3.14+ or install libzstd')
            lib = c.CDLL(name)
        lib.ZSTD_decompressBound.argtypes = [c.c_char_p, c.c_size_t]
        lib.ZSTD_decompressBound.restype = c.c_uint64
        bound = lib.ZSTD_decompressBound(raw, len(raw))
        if not 0 < bound <= _MAX_BYTES:
            raise ValueError('Invalid or oversized compressed project')
        dst = c.create_string_buffer(bound)
        lib.ZSTD_decompress.argtypes = [c.c_void_p, c.c_size_t, c.c_char_p, c.c_size_t]
        lib.ZSTD_decompress.restype = c.c_size_t
        size = lib.ZSTD_decompress(dst, bound, raw, len(raw))
        if not 0 < size <= bound:
            raise ValueError('Zstandard decompression failed')
        return dst[:size]
    with zstd.ZstdFile(io.BytesIO(raw)) as stream:
        result = stream.read(_MAX_BYTES + 1)
    if len(result) > _MAX_BYTES:
        raise ValueError('Uncompressed project exceeds the review limit')
    return result


def _offsets(dna, startup):
    """Read the actual SDNA field sizes, never assume a fixed ID.name length."""
    cursor = 0
    layout = {}
    wanted = {b'ID'}
    if startup:
        wanted.update((b'Scene', b'RenderData', b'Object', b'AnimData', b'bAction',
                       b'ActionSlot', b'TimeMarker'))

    def take(tag):
        nonlocal cursor
        if dna[cursor:cursor+4] != tag:
            raise ValueError('Bad DNA section ' + repr(tag))
        cursor += 4

    def numbers(fmt):
        nonlocal cursor
        items = struct.unpack_from('<' + fmt, dna, cursor)
        cursor += struct.calcsize('<' + fmt)
        return items

    def table(tag):
        nonlocal cursor
        take(tag)
        rows = []
        for _ in range(numbers('I')[0]):
            end = dna.index(b'\0', cursor)
            rows.append(dna[cursor:end])
            cursor = end + 1
        cursor = (cursor + 3) & ~3
        return rows

    take(b'SDNA')
    names, types = table(b'NAME'), table(b'TYPE')
    take(b'TLEN')
    sizes = numbers(str(len(types)) + 'H')
    cursor = (cursor + 3) & ~3
    take(b'STRC')
    for _ in range(numbers('I')[0]):
        type_id, count = numbers('HH')
        if types[type_id] not in wanted:
            cursor += count * 4
            continue
        fields = {}
        offset = 0
        for _ in range(count):
            t, n = numbers('HH')
            label = names[n]
            width = 8 if b'*' in label else sizes[t]
            width *= math.prod(int(x) for x in re.findall(rb'\[(\d+)\]', label))
            fields[label.split(b'[')[0].lstrip(b'*')] = offset, width
            offset += width
        if offset != sizes[type_id]:
            raise ValueError('Unsupported DNA layout: ' + types[type_id].decode())
        layout[types[type_id]] = fields
    if set(layout) != wanted or layout[b'ID'][b'flag'][1] != 2:
        raise ValueError('Missing or unsupported SDNA details')
    return layout


def _startup(buf, positions, layout):
    """Follow the saved Object -> AnimData -> bAction pointer, never list order."""
    def field(base, kind, key, fmt):
        off, width = layout[kind][key]
        if width != struct.calcsize('<' + fmt):
            raise ValueError('Unsupported width for ' + key.decode())
        return struct.unpack_from('<' + fmt, buf, base + off)[0]

    def name(base, kind=b'ID'):
        off, width = layout[kind][b'name']
        return buf[base+off:base+off+width].split(b'\0', 1)[0].decode('utf8')

    def follow(ptr, code=b'DATA'):
        if not ptr or ptr not in positions or positions[ptr][0] != code:
            raise ValueError('Broken startup pointer for ' + code.decode().strip('\0'))
        return positions[ptr][1]

    scenes = [p for code, p in positions.values() if code == b'SC\0\0']
    rigs = [p for code, p in positions.values()
            if code == b'OB\0\0' and name(p) == 'OBYF • Motion']
    if len(scenes) != 1 or len(rigs) != 1:
        raise ValueError('Expected one scene and one YF • Motion object')
    ad = follow(field(rigs[0], b'Object', b'adt', 'Q'))
    act = follow(field(ad, b'AnimData', b'action', 'Q'), b'AC\0\0')
    active = name(act)[2:]
    handle = field(ad, b'AnimData', b'slot_handle', 'i')
    if field(act, b'bAction', b'slot_array_num', 'i') != 1:
        raise ValueError('Expected one slot for the opening action')
    slots = follow(field(act, b'bAction', b'slot_array', 'Q'))
    slot = follow(struct.unpack_from('<Q', buf, slots)[0])
    slot_ok = (field(slot, b'ActionSlot', b'handle', 'i') == handle
               and name(slot, b'ActionSlot') == name(rigs[0]))
    # The markers are local to the Action. The scene's global marker list is empty.
    markers = []
    marker = struct.unpack_from('<Q', buf, act + layout[b'bAction'][b'markers'][0])[0]
    while marker:
        if len(markers) >= 128:
            raise ValueError('Invalid startup marker chain')
        m = follow(marker)
        markers.append([field(m, b'TimeMarker', b'frame', 'i'), name(m, b'TimeMarker')])
        marker = field(m, b'TimeMarker', b'next', 'Q')
    render = scenes[0] + layout[b'Scene'][b'r'][0]
    start, end, frame = (field(render, b'RenderData', k, 'i')
                         for k in (b'sfra', b'efra', b'cfra'))
    subframe = field(render, b'RenderData', b'subframe', 'f')
    fps = field(render, b'RenderData', b'frs_sec', 'h') / field(render, b'RenderData', b'frs_sec_base', 'f')
    valid = (active.partition('|')[0].split() == ['01', '以下犯上']
             and (start, end, frame, subframe, fps) == (1, 101, 52, 0, 30)
             and slot_ok and [52, '展示'] in markers)
    return dict(ok=valid, scene=name(scenes[0])[2:], rig=name(rigs[0])[2:],
                active_action=active, slot_matches=slot_ok, markers=markers,
                frame_start=start, frame_end=end, frame_current=frame,
                subframe=subframe, fps=fps)



def verify(path, expected=None, *, startup=False):
    """Return a JSON-ready audit. expected optionally fixes the required AC count."""
    path = Path(path)
    if path.stat().st_size > _MAX_BYTES:
        raise ValueError('File exceeds the review limit')
    raw = path.read_bytes()
    buf = _unpack(raw)
    if not re.fullmatch(rb'BLENDER17-01v05\d\d', buf[:17]):
        raise ValueError('Unsupported Blender header ' + repr(buf[:17]))
    cursor, actions, dna = 17, [], None
    positions = {}
    while True:
        code, _, pointer, size, _ = _HEAD.unpack_from(buf, cursor)
        cursor += _HEAD.size
        if cursor + size > len(buf):
            raise ValueError('Truncated Blender block')
        if code == b'ENDB':
            break
        if startup and code in (b'DATA', b'OB\0\0', b'SC\0\0', b'AC\0\0'):
            positions[pointer] = (code, cursor)
        if code == b'AC\0\0':
            actions.append(buf[cursor:cursor+size])
        elif code == b'DNA1':
            dna = buf[cursor:cursor+size]
        cursor += size
    if dna is None:
        raise ValueError('Missing DNA1')
    layout = _offsets(dna, startup)
    name, width = layout[b'ID'][b'name']
    flag = layout[b'ID'][b'flag'][0]
    flags = {}
    for block in actions:
        value = block[name:name+width].split(b'\0', 1)[0]
        label = value[2:].decode('utf-8')
        if not value.startswith(b'AC') or not label or label in flags:
            raise ValueError('Missing or duplicate local action name')
        flags[label] = struct.unpack_from('<H', block, flag)[0]
    missing = [n for n, bits in flags.items() if not bits & _FAKE_USER]
    ok = bool(flags) and not missing and (expected is None or len(flags) == expected)
    report = dict(filename=path.name, sha256=hashlib.sha256(raw).hexdigest(),
                  ok=ok, expected=expected, action_count=len(flags),
                  fake_user_count=len(flags) - len(missing), missing=missing, flags=flags)
    if startup:
        try:
            report['startup'] = _startup(buf, positions, layout)
        except (ValueError, KeyError, struct.error, ZeroDivisionError) as exc:
            report['startup'] = dict(ok=False, error=str(exc))
        report['ok'] = ok and report['startup']['ok']
    return report


def verify_startup(path, expected=33):
    """Verify Motion 06 action retention and the saved gesture, slot and timing."""
    return verify(path, expected, startup=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('path', type=Path)
    parser.add_argument('--expect', type=int)
    parser.add_argument('--startup', action='store_true', help='Check Motion 06 opening pose, default 33 actions')
    args = parser.parse_args()
    if args.startup:
        result = verify_startup(args.path, 33 if args.expect is None else args.expect)
    else:
        result = verify(args.path, args.expect)
    print(json.dumps(result, ensure_ascii=True, indent=2))
    raise SystemExit(0 if result['ok'] else 1)
