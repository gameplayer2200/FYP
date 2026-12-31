"""Read-only audit of Motion-Review.html and the RGBA8 stills from viewport.py."""
import json
import re
import struct
import zlib
from collections import Counter
from pathlib import Path


def _strip_frame(pixels, w, h, bg):
    """Check the silhouette independently of the slanted strip crossing both sides."""
    stride = 4*w+1

    def rgb(x, y):
        i = y*stride + x*4 + 1
        return pixels[i:i+3]

    # Fit the pitch from two columns just inside the edge. A shoe extending
    # past the strip cannot expand the mask by changing the border itself.
    inset = w//32
    limits = []
    for x in (inset, w-1-inset):
        ys = [y for y in range(h) if rgb(x, y) != bg]
        if not ys or ys[0] < .70*h or not .02*h < len(ys) < .16*h or ys[-1]-ys[0]+1 != len(ys):
            raise ValueError('expected one continuous metre strip near the bottom')
        limits.append((ys[0], ys[-1]))

    def band(x):
        t = (x-inset)/(w-1-2*inset)
        return tuple(round(a+(b-a)*t) for a, b in zip(*limits))

    if abs((limits[0][1]-limits[0][0]) - (limits[1][1]-limits[1][0])) > 3:
        raise ValueError('uneven strip width or clipped foot')
    for x in range(w):
        if any(rgb(x, y) != bg for y in (0, 1, 2, h-3, h-2, h-1)):
            raise ValueError('head or foot reaches top or bottom edge')
    deck = rgb(inset, sum(limits[0])//2)
    for x in (*range(8), *range(w-8, w)):
        lo, hi = band(x)
        if any(rgb(x, y) != bg for y in range(2*h//3)):
            raise ValueError('upper body or shoulder reaches side border')
        if any(rgb(x, y) != bg for y in (*range(2*h//3, lo-2), *range(hi+3, h))):
            raise ValueError('lower limb reaches side border')
        # Check even within the band. The inner deck is unmarked blue-grey.
        pad = (hi-lo)//4
        delta = [max(abs(a-b) for a, b in zip(rgb(x, y), deck))
                 for y in range(lo+pad, hi-pad)]
        # A single weakly shaded pixel may be an antialiased ruler mark.
        if max(delta) > 16 or sum(d > 9 for d in delta) > 1:
            raise ValueError('object overlaps the deck at the side border')

    # The strip alone must never qualify as a visible robot.
    body = [y for x in range(0, w, 10) for y in range(0, band(x)[0]-3, 10) if rgb(x, y) != bg]
    if len(body) < w*h*.0001 or max(body)-min(body) < .30*h:
        raise ValueError('too little subject above the strip')


def inspect_png(path):
    data = Path(path).read_bytes()
    if not data.startswith(b'\x89PNG\r\n\x1a\n'):
        raise ValueError('missing PNG signature')
    pos, blocks = 8, []
    while True:
        n, tag = struct.unpack_from('>I4s', data, pos)
        end = pos + 8 + n
        if end + 4 > len(data) or zlib.crc32(data[pos+4:end]) != struct.unpack_from('>I', data, end)[0]:
            raise ValueError('truncated chunk or bad CRC')
        if pos == 8:
            if tag != b'IHDR' or data[24:end] != b'\x08\x06\0\0\0':
                raise ValueError('expected viewport RGBA8')
            w, h = struct.unpack_from('>II', data, 16)
            if not (192 <= min(w, h) <= max(w, h) <= 4096 and .25 <= w/h <= 4):
                raise ValueError(f'unexpected dimensions {w}x{h}')
        elif tag == b'IDAT':
            blocks.append(data[pos+8:end])
        elif tag == b'IEND':
            if n or end + 4 != len(data):
                raise ValueError('invalid IEND')
            break
        pos = end + 4
    stride = w*4 + 1
    z = zlib.decompressobj()
    pixels = z.decompress(b''.join(blocks), stride*h+1)
    if not z.eof or z.unused_data or len(pixels) != stride*h or any(pixels[::stride]):
        raise ValueError('incomplete pixels or unexpected scanline filter')
    samples = [y*stride + x*4 + 1 for y in range(0, h, max(1, h//80))
               for x in range(0, w, max(1, w//80))]
    visible = [pixels[i:i+3] for i in samples if pixels[i+3] >= 128]
    if len(set(visible)) < 16 or len(visible) < len(samples)//100:
        raise ValueError('blank or transparent viewport')
    # Detect a blank viewport even if the background is slightly dithered.
    bg = Counter(visible).most_common(1)[0][0]
    if sum(max(abs(a-b) for a, b in zip(c, bg)) > 16 for c in visible) < len(samples)*.01:
        raise ValueError('insufficient visible foreground')
    # Body views should have clear borders. The gesture deliberately cuts
    # across the legs near the centre. The thumb macro views are exempt.
    group = Path(path).parent.name
    if group in {'jump', 'slide'} or Path(path).name == 'slide-detail.png':
        _strip_frame(pixels, w, h, bg)
    elif group in {'gesture', 'door'}:
        edges = [y*stride+x*4+1 for y in range(h) for x in (0, w-1)]
        edges += [x*4+1 for x in range(w)]
        edges += [(h-1)*stride+x*4+1 for x in range(w) if group == 'door' or abs(x/w-.5) > .15]
        if sum(pixels[i:i+3] != bg for i in edges) > 3:
            raise ValueError('subject touches viewport edge')
    return f'{w}x{h}'


def verify(root=None):
    root = Path(root) if root else (Path(__file__).resolve().parents[2] if '__file__' in globals()
                                    else Path('E:/Github/FYP/YF-Robot'))
    html = (root/'Motion-Review.html').read_text(encoding='utf-8')
    counts = re.search(r'\bconst counts\s*=\s*\{([^}]+)\}', html)
    if not counts or not re.search(r'\bplayer\s*:\s*states\.length\b', counts[1]):
        raise ValueError('expected numbered sequences and the Player state list')
    seq = {name:int(n) for name,n in re.findall(r'([\w-]+)\s*:\s*(\d+)', counts[1])}
    if seq != {'gesture': 15, 'slide': 13, 'door': 9, 'jump': 11}:
        raise ValueError('unexpected review sequence lengths')
    base = 'screenshots/v6/'
    poses = {f'{base}{key}/{i}.png' for key,n in seq.items() for i in range(n)}
    details = {'grip', 'grip-reverse', 'hand', 'three-quarter', 'slide-detail',
               'first-person', 'jump-strip'}
    angles = set(re.findall(r'data-angle="([\w-]+)"', html))
    if angles != {'hand', 'grip', 'grip-reverse', 'three-quarter'}:
        raise ValueError('unexpected gesture detail buttons')
    shots = poses | {base+name+'.png' for name in details}
    # Player anchors also work without JavaScript. Compare the key and href
    # individually to prevent two swapped poses from passing a set check.
    catalog = json.loads((root/'src/motion06/player_clips.json').read_text(encoding='utf-8-sig'))
    expected = {s['state']: base+'player/'+s['state']+'.png' for s in catalog['states']}
    anchors = [dict(re.findall(r'([\w-]+)="([^"]*)"', tag))
               for tag in re.findall(r'<a\b[^>]*\bdata-state="[^"]+"[^>]*>', html)]
    if (len(anchors) != 21 or len(expected) != 21 or
            {a['data-state']:a.get('href') for a in anchors} != expected):
        raise ValueError('Player thumbnails do not match the 21 catalog states')
    web = shots | set(expected.values())
    fallback = '\n'.join(re.findall(r'<noscript>(.*?)</noscript>', html, re.S))
    for label, text, required in [('noscript', fallback, shots), ('review', html, web)]:
        links = set(re.findall(r'(?:src|href)="([^"]+\.png)"', text))
        if not required <= links or not links <= web:
            raise ValueError(f'{label} PNG links differ: {sorted((required-links)|(links-web))}')
    extras = {base+'door-detail.png', base+'player-sheet.png'}
    refs = web | extras
    readme = (root/'README.md').read_text(encoding='utf-8')
    listed = set(re.findall(r'screenshots/v6/[\w./-]+\.png', readme))
    sizes, errors = Counter(), []
    for ref in sorted(refs):
        try:
            sizes[inspect_png(root/ref)] += 1
        except (OSError, ValueError, zlib.error, struct.error) as err:
            errors.append(ref + ' ' + (str(err) if not isinstance(err, FileNotFoundError) else 'missing'))
    if errors:
        raise ValueError(f'{len(errors)} of {len(refs)} stills failed\n' + '\n'.join(errors))
    result = {'count': len(refs), 'web': len(web), 'player': len(expected),
              'readme_extra': len(extras & listed), 'sizes': dict(sizes)}
    if not extras <= listed:
        result['readme_missing_links'] = sorted(extras-listed)
    return result


if __name__ == '__main__':
    print(verify())
