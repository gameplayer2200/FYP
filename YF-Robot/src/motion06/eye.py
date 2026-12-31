"""Single perspective viewport still from an observer or a robot eye (Blender, Z up)."""
from math import isfinite, radians, tan
from pathlib import Path

_ROOT = Path('E:/Github/FYP').resolve()
_ROBOT = _ROOT / 'YF-Robot'


def _destination(path):
    p = Path(path)
    if not p.is_absolute():
        p = _ROBOT / 'screenshots/v6' / p
    if not p.suffix:
        p = p.with_suffix('.png')
    p = p.resolve()
    rel = p.relative_to(_ROOT)
    if (p.suffix.lower() != '.png' or not rel.parts or
            rel.parts[0].lower() in {'assets', 'packages', 'projectsettings', 'library'} or
            any(part.startswith('.') or ':' in part for part in rel.parts)):
        raise ValueError('Expected a PNG file in a non-Unity FYP workspace folder')
    return p


def _projection(vfov, W, H):
    # PlayerMovement caps the main camera near plane at 5 cm.
    if not (isinstance(W, int) and isinstance(H, int) and W > 0 and H > 0 and 0 < vfov < 180):
        raise ValueError('Expected positive integer dimensions and vertical FOV in (0, 180)')
    n, f = .05, 1000.
    sy = 1 / tan(.5 * radians(vfov))
    return ((sy*H/W, 0, 0, 0), (0, sy, 0, 0),
            (0, 0, -(f+n)/(f-n), -2*f*n/(f-n)), (0, 0, -1, 0))


def capture(path, origin, target, vfov=60, W=1280, H=720, scene=None):
    """Save the current pose from origin looking at target, both in world metres.

    A relative name goes into YF-Robot/screenshots/v6. Absolute PNG paths are
    allowed inside the non-Unity portion of E:/Github/FYP. No camera is created.
    Position the robot's own viewpoint just outside the visor to avoid occlusion.
    """
    import bpy
    import gpu
    from mathutils import Matrix, Vector

    dest = _destination(path)
    projection = Matrix(_projection(vfov, W, H))
    eye, aim = Vector(origin), Vector(target)
    if (len(eye) != 3 or len(aim) != 3 or not all(map(isfinite, (*eye, *aim)))
            or (aim - eye).length < 1e-6):
        raise ValueError('Expected two distinct finite 3D world points')
    ahead = (aim - eye).normalized()
    right = ahead.cross(Vector((0, 0, 1)))
    if right.length < 1e-5:
        # Robot forward is -Y. Keep its left (+X) on screen left looking down.
        right = ahead.cross(Vector((0, -1 if ahead.z < 0 else 1, 0)))
    right.normalize()
    up = right.cross(ahead)
    view = Matrix((right, up, -ahead)).to_4x4() @ Matrix.Translation(-eye)

    # Support both package import and the MCP runner's isolated module loader.
    if globals().get('__package__') and '.' in __name__:
        from .viewport import _write_viewport_png
    else:
        from runpy import run_path
        _write_viewport_png = run_path(str(_ROBOT / 'src/motion06/viewport.py'))['_write_viewport_png']

    if bpy.app.is_job_running('RENDER'):
        raise RuntimeError('A Blender render job is already running')
    sc = bpy.context.scene if scene is None else scene
    areas = ((w, a, r) for w in bpy.context.window_manager.windows if w.scene == sc
             for a in w.screen.areas if a.type == 'VIEW_3D' and not a.spaces.active.local_view
             and a.spaces.active.shading.type in {'SOLID', 'WIREFRAME'}
             for r in a.regions if r.type == 'WINDOW')
    ctx = max(areas, key=lambda item: item[2].width * item[2].height, default=None)
    if not ctx:
        raise RuntimeError('Open a solid 3D viewport outside local view in the requested scene')
    win, area, reg = ctx
    space = area.spaces.active
    saved = []
    with bpy.context.temp_override(window=win, area=area, region=reg):
        try:
            win.view_layer.update()
            for obj, props in (
                    (space.overlay, dict(show_overlays=False)),
                    (space, dict(show_gizmo=False)),
                    (space.shading, dict(type='SOLID', light='STUDIO', color_type='MATERIAL',
                                         show_xray=False, show_cavity=True, cavity_type='BOTH',
                                         background_type='VIEWPORT', background_color=(.061, .077, .093)))):
                for key, new in props.items():
                    old = getattr(obj, key)
                    if key == 'background_color':
                        old = tuple(old)
                    if old != new:
                        saved.append((obj, key, old))
                        setattr(obj, key, new)
            off = gpu.types.GPUOffScreen(W, H)
            try:
                off.draw_view3d(sc, win.view_layer, space, reg, view, projection,
                                do_color_management=True, draw_background=True)
                with off.bind():
                    buf = gpu.state.active_framebuffer_get().read_color(0, 0, W, H, 4, 0, 'UBYTE')
                    buf.dimensions = W * H * 4
                    data = bytes(buf)
            finally:
                off.free()
        finally:
            for obj, key, old in reversed(saved):
                setattr(obj, key, old)

    dest.parent.mkdir(parents=True, exist_ok=True)
    with dest.open('wb') as out:
        _write_viewport_png(out, data, W, H)
    return str(dest)
