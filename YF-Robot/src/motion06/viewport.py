"""Single solid-view PNG for the YF Blender scene. No automatic work on import."""


def _write_viewport_png(out, data, width, height):
    """Stream the bottom-up RGBA8 framebuffer to a top-down PNG."""
    import struct
    import zlib

    def chunk(kind, payload):
        out.write(struct.pack('>I', len(payload)))
        out.write(kind)
        out.write(payload)
        out.write(struct.pack('>I', zlib.crc32(payload, zlib.crc32(kind))))

    stride = width * 4
    if len(data) != stride * height:
        raise ValueError('Unexpected GPU framebuffer size')
    out.write(b'\x89PNG\r\n\x1a\n')
    chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
    stream = zlib.compressobj(level=3)
    for i in reversed(range(height)):
        block = stream.compress(b'\x00' + data[stride*i:stride*(i+1)])
        if block:
            chunk(b'IDAT', block)
    chunk(b'IDAT', stream.flush())
    chunk(b'IEND', b'')


def capture(path, center=(0, 0, .98), height=2.15, az=0, el=0, W=1000, H=1200,
            *, scene=None, frame=None, raw=False):
    """Capture the current pose as seen in a solid, orthographic Blender viewport.

    Center is a world point in metres, including any root motion. Height is the
    vertical field in metres. At az=0 the viewer is on -Y, at az=90 on +X.
    Positive el looks down from above. Both angles are in degrees.
    An optional frame is evaluated temporarily on the current action.
    A relative name goes under screenshots/v6. An absolute PNG path must stay
    inside YF-Robot. Return the destination string or, with raw=True, bottom-up
    RGBA bytes suitable for the previous version's write_triptych function.
    """
    import math
    from pathlib import Path

    import bpy
    import gpu
    from mathutils import Matrix, Vector

    project = Path('E:/Github/FYP/YF-Robot').resolve()
    dest = Path(path)
    if not dest.is_absolute():
        dest = project / 'screenshots/v6' / dest
    if not dest.suffix:
        dest = dest.with_suffix('.png')
    dest = dest.resolve()
    if dest.suffix.lower() != '.png' or not dest.is_relative_to(project):
        raise ValueError('Expected a PNG destination inside YF-Robot')
    if not (isinstance(W, int) and isinstance(H, int) and W > 0 and H > 0):
        raise ValueError('Positive integer viewport width and height required')
    center = Vector(center)
    if (len(center) != 3 or height <= 0 or
            not all(math.isfinite(x) for x in (*center, height, az, el))):
        raise ValueError('Expected a finite xyz center, positive height and finite angles')
    if bpy.app.is_job_running('RENDER'):
        raise RuntimeError('A Blender render job is already running')
    sc = bpy.context.scene if scene is None else scene
    # A material preview or rendered area could restart its engine on restore.
    views = [(w, a, r) for w in bpy.context.window_manager.windows if w.scene == sc
             for a in w.screen.areas if a.type == 'VIEW_3D'
             and a.spaces.active.shading.type in {'SOLID', 'WIREFRAME'}
             and not a.spaces.active.local_view
             for r in a.regions if r.type == 'WINDOW']
    if not views:
        raise RuntimeError('Open a solid 3D viewport outside local view in the requested scene')
    win, area, region = max(views, key=lambda v: v[2].width * v[2].height)
    space = area.spaces.active
    shade = space.shading
    # Explicit view basis keeps world +X on screen right at az=0, without
    # the 180-degree roll ambiguity of a tracking quaternion at the poles.
    rot = (Matrix.Rotation(math.radians(az), 4, 'Z') @
           Matrix.Rotation(math.radians(90 - el), 4, 'X'))
    view = (Matrix.Translation(center) @ rot @ Matrix.Translation((0, 0, 5))).inverted()
    proj = Matrix.Diagonal((2*H/(W*height), 2/height, -.1, 1))
    proj[2][3] = -1
    prior = []

    def change(obj, prop, new):
        old = getattr(obj, prop)
        if prop == 'background_color':
            old = tuple(old)
        if old != new:
            prior.append((obj, prop, old))
            setattr(obj, prop, new)

    with bpy.context.temp_override(window=win, area=area, region=region):
        old_frame = (sc.frame_current, sc.frame_subframe)
        try:
            if frame is not None:
                f = math.floor(frame)
                sc.frame_set(f, subframe=frame-f)
            win.view_layer.update()
            change(space.overlay, 'show_overlays', False)
            change(space, 'show_gizmo', False)
            change(shade, 'type', 'SOLID')
            change(shade, 'light', 'STUDIO')
            change(shade, 'color_type', 'MATERIAL')
            change(shade, 'show_xray', False)
            change(shade, 'show_cavity', True)
            change(shade, 'cavity_type', 'BOTH')
            change(shade, 'background_type', 'VIEWPORT')
            change(shade, 'background_color', (.061, .077, .093))
            off = gpu.types.GPUOffScreen(W, H)
            try:
                off.draw_view3d(sc, win.view_layer, space, region, view, proj,
                                do_color_management=True, draw_background=True)
                with off.bind():
                    buf = gpu.state.active_framebuffer_get().read_color(
                        0, 0, W, H, 4, 0, 'UBYTE')
                    buf.dimensions = W * H * 4
                    data = bytes(buf)
            finally:
                off.free()
        finally:
            for obj, prop, old in reversed(prior):
                setattr(obj, prop, old)
            if frame is not None:
                sc.frame_set(old_frame[0], subframe=old_frame[1])
                win.view_layer.update()
    dest.parent.mkdir(parents=True, exist_ok=True)
    with dest.open('wb') as out:
        _write_viewport_png(out, data, W, H)
    return data if raw else str(dest)
