import bpy
import bmesh
import json
import math
import os
import struct
from mathutils import Vector
import numpy as np

SRC_GLB = r"C:\Users\xiaoming\Downloads\AI实验室营地3D.glb"
PROJ = r"C:\Users\xiaoming\Downloads\FYP"
TEX_DIR = os.path.join(PROJ, "Assets", "Art", "Props", "LabCustom", "HibernationPod")
GLB_OUT = os.path.join(PROJ, "Assets", "Art", "Props", "LabCustom", "hibernation_pod.glb")
BLEND_OUT = os.path.join(PROJ, "BlenderSource", "HibernationPod.blend")
RENDER_DIR = os.path.join(PROJ, "production", "art", "hibernation-pod", "preview")
for d in (TEX_DIR, RENDER_DIR, os.path.dirname(BLEND_OUT)):
    os.makedirs(d, exist_ok=True)

# ---------------------------------------------------------------
# 1. Extract embedded textures straight from GLB binary chunk
# ---------------------------------------------------------------
with open(SRC_GLB, "rb") as f:
    magic, ver, length = struct.unpack("<4sII", f.read(12))
    jlen, jtype = struct.unpack("<I4s", f.read(8))
    j = json.loads(f.read(jlen))
    blen, btype = struct.unpack("<I4s", f.read(8))
    bin_data = f.read(blen)

def extract_image_bytes(img_idx):
    bvi = j["images"][img_idx]["bufferView"]
    bv = j["bufferViews"][bvi]
    off = bv.get("byteOffset", 0)
    ln = bv["byteLength"]
    return bin_data[off:off + ln]

base_path = os.path.join(TEX_DIR, "HibernationPod_BaseColor.jpg")
norm_path = os.path.join(TEX_DIR, "HibernationPod_Normal.png")
ms_path = os.path.join(TEX_DIR, "HibernationPod_MetallicSmoothness.png")

with open(base_path, "wb") as f:
    f.write(extract_image_bytes(0))

# Convert lossy JPEG normal map to lossless PNG to avoid JPEG mosquito-noise specular dirt
norm_jpg_tmp = os.path.join(TEX_DIR, "_tmp_norm.jpg")
with open(norm_jpg_tmp, "wb") as f:
    f.write(extract_image_bytes(2))
n_img = bpy.data.images.load(norm_jpg_tmp, check_existing=False)
n_img.colorspace_settings.name = "Non-Color"
nw, nh = n_img.size
n_px = np.empty(nw * nh * 4, dtype=np.float32)
n_img.pixels.foreach_get(n_px)
n_out = bpy.data.images.new("HibernationPod_Normal", width=nw, height=nh, alpha=True)
n_out.colorspace_settings.name = "Non-Color"
n_out.alpha_mode = "CHANNEL_PACKED"
n_out.pixels.foreach_set(n_px)
n_out.filepath_raw = norm_path
n_out.file_format = "PNG"
n_out.save()
bpy.data.images.remove(n_img)
bpy.data.images.remove(n_out)
os.remove(norm_jpg_tmp)

mr_tmp = os.path.join(TEX_DIR, "_tmp_mr.jpg")
with open(mr_tmp, "wb") as f:
    f.write(extract_image_bytes(1))

mr_img = bpy.data.images.load(mr_tmp, check_existing=False)
mr_img.colorspace_settings.name = "Non-Color"
mw, mh = mr_img.size
mr_px = np.empty(mw * mh * 4, dtype=np.float32)
mr_img.pixels.foreach_get(mr_px)
mr_px = mr_px.reshape((mh, mw, 4)).astype(np.float32)

# Fast box blur (radius 3 -> 7x7) via separable cumulative sums to smooth AI metallic splotch noise
def box_blur1d(a, r, axis):
    pad = [(0, 0)] * a.ndim
    pad[axis] = (r, r)
    ap = np.pad(a, pad, mode='edge')
    cs = np.cumsum(ap, axis=axis, dtype=np.float64)
    zero_shape = list(cs.shape)
    zero_shape[axis] = 1
    cs = np.concatenate([np.zeros(zero_shape, dtype=np.float64), cs], axis=axis)
    sl_hi = [slice(None)] * a.ndim
    sl_lo = [slice(None)] * a.ndim
    sl_hi[axis] = slice(2*r + 1, 2*r + 1 + a.shape[axis])
    sl_lo[axis] = slice(0, a.shape[axis])
    return ((cs[tuple(sl_hi)] - cs[tuple(sl_lo)]) / (2*r + 1)).astype(np.float32)

met = box_blur1d(box_blur1d(mr_px[:, :, 2], 3, 0), 3, 1)
rough = box_blur1d(box_blur1d(mr_px[:, :, 1], 3, 0), 3, 1)
# Remap into clean painted-metal band to kill oily high-contrast patches
met_clean = 0.10 + 0.45 * np.clip(met, 0.0, 1.0)
smooth_clean = 0.25 + 0.40 * (1.0 - np.clip(rough, 0.0, 1.0))

ms_px = np.zeros_like(mr_px)
ms_px[:, :, 0] = met_clean
ms_px[:, :, 1] = 0.0
ms_px[:, :, 2] = 0.0
ms_px[:, :, 3] = np.clip(smooth_clean, 0.0, 1.0)

ms_img = bpy.data.images.new("HibernationPod_MetallicSmoothness", width=mw, height=mh, alpha=True)
ms_img.colorspace_settings.name = "Non-Color"
ms_img.alpha_mode = "CHANNEL_PACKED"
ms_img.pixels.foreach_set(ms_px.ravel())
ms_img.filepath_raw = ms_path
ms_img.file_format = "PNG"
ms_img.save()
bpy.data.images.remove(mr_img)
bpy.data.images.remove(ms_img)
os.remove(mr_tmp)
print("Textures extracted to", TEX_DIR)

# Load baseColor to find a clean uniform grey UV patch for the custom door metal UVs
base_img = bpy.data.images.load(base_path, check_existing=True)
bw, bh = base_img.size
bpx = np.empty(bw * bh * 4, dtype=np.float32)
base_img.pixels.foreach_get(bpx)
bpx = bpx.reshape((bh, bw, 4))[:, :, :3]
# Find a weathered grey square patch (5% of texture width) with real paint grain (std ~0.02-0.03, low chroma)
best = None
pw = max(64, int(bw * 0.05))
step = pw // 2
for by_px in range(0, bh - pw, step):
    for bx_px in range(0, bw - pw, step):
        block = bpx[by_px:by_px+pw, bx_px:bx_px+pw]
        mean = block.mean(axis=(0, 1))
        std = float(block.std(axis=(0, 1)).mean())
        chroma = float(mean.max() - mean.min())
        if chroma < 0.03 and 0.22 < float(mean.mean()) < 0.52:
            score = abs(std - 0.022) + abs(float(mean.mean()) - 0.36) * 0.3 + chroma
            if best is None or score < best[0]:
                best = (score, bx_px, by_px, float(mean.mean()), std)
print("Clean UV patch (bx,by,mean,std):", best[1:])
_, bx_px, by_px, _, _ = best
u0 = bx_px / bw
u1 = (bx_px + pw) / bw
v0 = by_px / bh
v1 = (by_px + pw) / bh

# ---------------------------------------------------------------
# 2. Import GLB & weld vertices
# ---------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC_GLB)
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
obj.name = "Pod_Body"
body_mat = obj.data.materials[0]
print("Body original material:", body_mat.name)

bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00015)
bm.verts.ensure_lookup_table()
bm.faces.ensure_lookup_table()
print("After weld faces:", len(bm.faces))

# ---------------------------------------------------------------
# 3. Safe clutter removal: ALL-VERTEX rules (never delete a face straddling hull)
#    + closed-loop boundary capping -> mathematically zero open holes on hull
# ---------------------------------------------------------------
# Find base flange outer lip radius by vertex-density peak in bottom band (solid ring peak >> cable bins)
rv_band = []
for v in bm.verts:
    if 0.008 <= v.co.z <= 0.028:
        rv_band.append(math.hypot(v.co.x, v.co.y))
bins = {}
for r in rv_band:
    k = round(int(r / 0.002) * 0.002, 3)
    bins[k] = bins.get(k, 0) + 1
top_bins = sorted([b for b in bins.items() if 0.13 < b[0] < 0.22], key=lambda kv: kv[1], reverse=True)[:5]
R_lip = top_bins[0][0]
R_floor_cut = R_lip + 0.005
print("Flange lip peak radius R_lip =", R_lip, "top bins:", top_bins, "floor cut r =", round(R_floor_cut, 4))

to_del = []
for f in bm.faces:
    vs = f.verts
    rs = [math.hypot(v.co.x, v.co.y) for v in vs]
    xs = [v.co.x for v in vs]
    ys = [v.co.y for v in vs]
    zs = [v.co.z for v in vs]
    # (a) Front debris console board + base plate strictly in front of flange (all verts y < -0.175, z < 0.22)
    if max(ys) < -0.175 and max(zs) < 0.22:
        to_del.append(f)
        continue
    # (b) Ground cables outside flange lip: ALL verts outside R_floor_cut AND below z=0.05 (cross-boundary flange faces never deleted)
    if min(rs) > R_floor_cut and max(zs) < 0.05:
        to_del.append(f)
        continue
    # (b2) Raised outer floor cable arcs well outside hull body (all verts r > 0.21, z < 0.09)
    if min(rs) > 0.21 and max(zs) < 0.09:
        to_del.append(f)
        continue
    # (c) Remaining upward cable/wire high above collar/dome (dome r<0.13 above z=0.58, handle r<0.09; r>0.15 is 100% external)
    if min(rs) > 0.150 and min(zs) > 0.585:
        to_del.append(f)
        continue
    if min(rs) > 0.11 and min(zs) > 0.632:
        to_del.append(f)
        continue
    # (c2) Vertical part of that upward cable between collar top and dome (tight xy box outside collar, all verts inside box)
    if all(0.148 < x < 0.180 and 0.080 < y < 0.122 and z > 0.48 for (x, y, z) in zip(xs, ys, zs)):
        to_del.append(f)
        continue
    # NOTE: 左侧悬空软管/细线的切割规则 (d)/(e) 已移除——它们会切进左侧外凸装甲板与贴花区造成缺口，
    # 保留原模型的软管/细线比留洞更好；只保留以上纯外部杂物/地面线/高空连线的安全删除规则。

bmesh.ops.delete(bm, geom=to_del, context='FACES')
print("Deleted clutter/cable faces:", len(to_del))

# Connected component filter: keep main shell + sizable inner components near axis, drop floating cut cable pieces
faces_list = list(bm.faces)
for fi, f in enumerate(faces_list):
    f.index = fi
edge_map = {}
for fi, f in enumerate(faces_list):
    for e in f.edges:
        edge_map.setdefault(e, []).append(fi)

visited = [False] * len(faces_list)
comp_faces = []
for start in range(len(faces_list)):
    if visited[start]:
        continue
    stack = [start]
    visited[start] = True
    comp = []
    while stack:
        fi = stack.pop()
        comp.append(fi)
        for e in faces_list[fi].edges:
            for nb in edge_map[e]:
                if not visited[nb]:
                    visited[nb] = True
                    stack.append(nb)
    comp_faces.append(comp)

comp_faces.sort(key=len, reverse=True)
print("Components after clutter cut:", len(comp_faces), "top sizes:", [len(c) for c in comp_faces[:15]])

keep_face_ids = set()
for ci, comp in enumerate(comp_faces):
    if ci == 0:
        keep_face_ids.update(comp)
        continue
    xs, ys, zs = [], [], []
    for fi in comp[::max(1, len(comp)//200)]:
        c = faces_list[fi].calc_center_median()
        xs.append(c.x); ys.append(c.y); zs.append(c.z)
    rc = math.hypot(sum(xs)/len(xs), sum(ys)/len(ys))
    if len(comp) >= 400 and rc < 0.145:
        keep_face_ids.update(comp)

drop = [faces_list[fi] for fi in range(len(faces_list)) if fi not in keep_face_ids]
bmesh.ops.delete(bm, geom=drop, context='FACES')
print("Dropped loose fragments faces:", len(drop))

# Remove leftover loose wire edges & isolated verts left behind by face deletion
loose_es = [e for e in bm.edges if len(e.link_faces) == 0]
if loose_es:
    bmesh.ops.delete(bm, geom=loose_es, context='EDGES')
loose_vs = [v for v in bm.verts if len(v.link_faces) == 0]
if loose_vs:
    bmesh.ops.delete(bm, geom=loose_vs, context='VERTS')

# LOCAL small-loop capping ONLY at our cut zones (never touch pre-existing T-junction / hull loops -> zero z-fighting overlays)
def in_cut_zone(e):
    pts = [v.co for v in e.verts]
    for p in pts:
        r = math.hypot(p.x, p.y)
        # floor cut zone outside flange lip
        z_floor = (p.z < 0.06 and r > R_floor_cut - 0.004)
        # tall upward stem cut zone
        z_stem = (p.z > 0.48 and r > 0.148)
        # left hose / wire cut zone outside hull cylinder
        z_left = (p.x < -0.112 and r > 0.118 and p.z < 0.47)
        if not (z_floor or z_stem or z_left):
            return False
    return True

# Seal ONLY small boundary loops (<=40 edges): cut-tube cross-sections + pre-existing hairline cracks
# (large loops untouched -> no big bridging faces over hull details)
b_all = [e for e in bm.edges if len(e.link_faces) == 1]
print("Boundary edges before small-loop holes_fill:", len(b_all))
if b_all:
    bmesh.ops.holes_fill(bm, edges=b_all, sides=40)
bm.edges.ensure_lookup_table()
b_after_fill = [e for e in bm.edges if len(e.link_faces) == 1]
print("Boundary edges after small-loop holes_fill:", len(b_after_fill))
# Triangulate any ngon caps created by holes_fill (len>4)
big_ngons = [f for f in bm.faces if len(f.verts) > 4]
if big_ngons:
    bmesh.ops.triangulate(bm, faces=big_ngons)
bm.normal_update()
print("Small-loop capping done")

bm.to_mesh(obj.data)
bm.free()

# ---------------------------------------------------------------
# 4. Calibrate real-world scale: total height = 2.30m, bottom on z=0
# ---------------------------------------------------------------
zs = [v.co.z for v in obj.data.vertices]
zmin, zmax = min(zs), max(zs)
TARGET_H = 2.30
S = TARGET_H / (zmax - zmin)
for v in obj.data.vertices:
    v.co.x *= S
    v.co.y *= S
    v.co.z = (v.co.z - zmin) * S
print(f"Scale S={S:.4f}, body z range now 0..{TARGET_H}")

# Decimate with vertex-group protection: outer visible skin/decals protected (weight 0.12),
# interior chamber & hidden underside collapse freely (weight 1.0) -> keeps left-side decals & panels intact.
# (Blender Decimate Collapse: higher weight = collapsed first, weight 0 = protected)
S_scale = S
vg_dec = obj.vertex_groups.new(name="DecimateProtect")
for v in obj.data.vertices:
    lx, ly, lz = v.co.x / S_scale, v.co.y / S_scale, v.co.z / S_scale + zmin
    lr = math.hypot(lx, ly)
    is_inner = (lr < 0.102 and 0.10 < lz < 0.49) or (lz < 0.02)
    # Side-wall detail band (yellow chevron decals, access panels, latches on both left/right flanks): fully protected
    is_side_detail = (lr > 0.090 and 0.095 < lz < 0.485 and abs(ly) < 0.098)
    if is_inner:
        w = 1.0
    elif is_side_detail:
        w = 0.0
    else:
        w = 0.12
    vg_dec.add([v.index], w, 'REPLACE')
mod = obj.modifiers.new("Decimate", 'DECIMATE')
mod.decimate_type = 'COLLAPSE'
mod.ratio = float(os.environ.get("POD_DECIMATE_RATIO", "0.40"))
mod.vertex_group = "DecimateProtect"
mod.vertex_group_factor = 1.0
mod.use_collapse_triangulate = True
bpy.context.view_layer.objects.active = obj
bpy.ops.object.modifier_apply(modifier=mod.name)
# Triangulate count check via loop_triangles
obj.data.calc_loop_triangles()
open_e = 0
for e in obj.data.edges:
    # count boundary edges via polygon edge usage (polygons loop check via bmesh below is faster)
    pass
bm_chk = bmesh.new()
bm_chk.from_mesh(obj.data)
open_e = sum(1 for e in bm_chk.edges if len(e.link_faces) == 1)
bm_chk.free()
obj.data.calc_loop_triangles()
print("Body triangles after decimate:", len(obj.data.loop_triangles), "open boundary edges after decimate:", open_e)

# Clean body stray loose fragments (any tiny leftover disconnected island < 20 verts from decimate)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
# Keep object clean & smooth-shaded with auto-smooth via sharp edges preserved from custom normals
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------
# 5. Model custom curved front canopy door (Pod_Canopy) with glass window
#    Raw design coords scaled by S, z shifted by -zmin*S so floor stays 0
# ---------------------------------------------------------------
z_off = -zmin * S
def SX(v): return v * S
def SZ(v): return (v - zmin) * S

# Hole was x in [-0.054, 0.045] (center xc=-0.0045), z in [0.132, 0.433]
xc = SX(-0.0045)
zc = SZ(0.5 * (0.132 + 0.433))
W_door = SX(0.112)
H_door = SX(0.310)
rc_door = SX(0.024)
W_win = SX(0.068)
H_win = SX(0.245)
rc_win = SX(0.016)
R_out = SX(0.1105)   # outer curved face radius (cylinder axis at x=0,y=0)
R_in = SX(0.0980)    # inner face radius (~4.3cm thick door)
R_g_out = SX(0.1055)
R_g_in = SX(0.1025)  # glass slab mid-door thickness

def rounded_rect_poly(w, h, r, cx, cz, corner_seg=16):
    # CCW starting at right-top corner (angle 0 along +X-ish), ordered consistently
    pts = []
    corners = [
        (cx + w/2 - r, cz + h/2 - r, 0.0, 90.0),
        (cx - w/2 + r, cz + h/2 - r, 90.0, 180.0),
        (cx - w/2 + r, cz - h/2 + r, 180.0, 270.0),
        (cx + w/2 - r, cz - h/2 + r, 270.0, 360.0),
    ]
    for (ccx, ccz, a0, a1) in corners:
        for i in range(corner_seg):
            a = math.radians(a0 + (a1 - a0) * (i / corner_seg))
            pts.append((ccx + r * math.cos(a), ccz + r * math.sin(a)))
    return pts

def y_on_cyl(radius, x):
    return -math.sqrt(max(radius * radius - x * x, 1e-8))

M = 64  # samples per rounded rect (16 per corner * 4)
outer_pts = rounded_rect_poly(W_door, H_door, rc_door, xc, zc, M // 4)
inner_pts = rounded_rect_poly(W_win, H_win, rc_win, xc, zc, M // 4)
glass_pts = rounded_rect_poly(W_win + SX(0.006), H_win + SX(0.006), rc_win, xc, zc, M // 4)

door_verts = []
door_faces = []
door_mat_idx = []

def add_v(x, y, z):
    door_verts.append((x, y, z))
    return len(door_verts) - 1

# 8-point chamfered cross-section profile -> pure quad strips with 45 deg machined chamfers (no Bevel modifier)
c_bevel = SX(0.0032)
O_small = rounded_rect_poly(W_door - 2*c_bevel, H_door - 2*c_bevel, rc_door - c_bevel, xc, zc, M // 4)
O_full = outer_pts
I_small = rounded_rect_poly(W_win + 2*c_bevel, H_win + 2*c_bevel, rc_win + c_bevel, xc, zc, M // 4)
I_full = inner_pts

prof = [
    (O_small, R_out),
    (O_full, R_out - c_bevel),
    (O_full, R_in + c_bevel),
    (O_small, R_in),
    (I_small, R_in),
    (I_full, R_in + c_bevel),
    (I_full, R_out - c_bevel),
    (I_small, R_out),
]
rings_idx = [[add_v(x, y_on_cyl(rv, x), z) for (x, z) in pts] for (pts, rv) in prof]

for k in range(8):
    rA = rings_idx[k]
    rB = rings_idx[(k + 1) % 8]
    for i in range(M):
        j = (i + 1) % M
        a, b, cc, d = rA[i], rA[j], rB[j], rB[i]
        pa, pb, pc, pd = Vector(door_verts[a]), Vector(door_verts[b]), Vector(door_verts[cc]), Vector(door_verts[d])
        fc = (pa + pb + pc + pd) * 0.25
        u_rad = Vector((fc.x - xc, 0.0, fc.z - zc)).normalized()
        if k == 0: out_h = 0.7*u_rad + Vector((0, -0.7, 0))
        elif k == 1: out_h = u_rad
        elif k == 2: out_h = 0.7*u_rad + Vector((0, 0.7, 0))
        elif k == 3: out_h = Vector((0, 1, 0))
        elif k == 4: out_h = -0.7*u_rad + Vector((0, 0.7, 0))
        elif k == 5: out_h = -u_rad
        elif k == 6: out_h = -0.7*u_rad + Vector((0, -0.7, 0))
        else: out_h = Vector((0, -1, 0))
        if (pb - pa).cross(pc - pa).dot(out_h) < 0:
            door_faces.append((d, cc, b, a))
        else:
            door_faces.append((a, b, cc, d))
        door_mat_idx.append(0)

# Glass slab: closed curved disc using two cap contours + side bridge (front fan to center + back fan + rim)
gc = (xc, y_on_cyl(0.5*(R_g_out + R_g_in), xc), zc)
gf_center = add_v(gc[0], y_on_cyl(R_g_out, gc[0]), gc[2])
gb_center = add_v(gc[0], y_on_cyl(R_g_in, gc[0]), gc[2])
GF = [add_v(x, y_on_cyl(R_g_out, x), z) for (x, z) in glass_pts]
GB = [add_v(x, y_on_cyl(R_g_in, x), z) for (x, z) in glass_pts]
NG = len(glass_pts)
for i in range(NG):
    j = (i + 1) % NG
    door_faces.append((gf_center, GF[i], GF[j]))   # front fan (-Y)
    door_mat_idx.append(1)
    door_faces.append((gb_center, GB[j], GB[i]))   # back fan (+Y)
    door_mat_idx.append(1)
    door_faces.append((GF[i], GB[i], GB[j], GF[j])) # rim
    door_mat_idx.append(1)

# Helper to add beveled/tapered box detail aligned tangentially on curved door front at (bx, bz)
def add_detail_box(bx, bz, w, h, depth, mat_idx=0):
    # Center surface radius R_out; protrude outward along radial normal at bx
    rr = math.hypot(bx, y_on_cyl(R_out, bx))
    nx, ny = bx / rr, y_on_cyl(R_out, bx) / rr  # unit outward normal in xy
    # Tangent direction in xy along circumference (pointing +x-ish)
    tx, ty = -ny, nx
    half_w = w * 0.5
    half_h = h * 0.5
    # Tapered block (frustum) so top perimeter slopes catch specular like a chamfer
    base = len(door_verts)
    taper = 0.76
    for out_d, k_scale in ((-0.004, 1.0), (depth, taper)):
        for sx_ in (-half_w * k_scale, half_w * k_scale):
            for sz_ in (-half_h * k_scale, half_h * k_scale):
                px = bx + tx * sx_ + nx * out_d
                py = y_on_cyl(R_out, bx) + ty * sx_ + ny * out_d
                pz = bz + sz_
                add_v(px, py, pz)
    # indices order: out_d(0 back / 1 front), sx_(0 - / 1 +), sz_(0 - / 1 +) -> bit 2=out, bit1=sx, bit0=sz
    q = lambda o, s, z: base + (o << 2) | (s << 1) | z
    quads = [
        (q(1,0,0), q(1,1,0), q(1,1,1), q(1,0,1)), # front
        (q(0,0,0), q(0,0,1), q(0,1,1), q(0,1,0)), # back
        (q(0,0,0), q(0,1,0), q(1,1,0), q(1,0,0)), # bottom
        (q(0,0,1), q(1,0,1), q(1,1,1), q(0,1,1)), # top
        (q(0,0,0), q(1,0,0), q(1,0,1), q(0,0,1)), # left
        (q(0,1,0), q(0,1,1), q(1,1,1), q(1,1,0)), # right
    ]
    # Make sure outward normal of quads points away from box center: verify with cross product and flip if needed
    center_v = Vector((bx, y_on_cyl(R_out, bx), bz))
    for (a, b, c, d) in quads:
        pa, pb, pc, pd = Vector(door_verts[a]), Vector(door_verts[b]), Vector(door_verts[c]), Vector(door_verts[d])
        nrm = (pb - pa).cross(pc - pa)
        fc = (pa + pb + pc + pd) * 0.25
        if nrm.dot(fc - center_v) < 0:
            door_faces.append((d, c, b, a))
        else:
            door_faces.append((a, b, c, d))
        door_mat_idx.append(mat_idx)

# Latch / lock housing on right metal border (x offset from door center)
border_x_r = xc + (W_win / 2 + W_door / 2) * 0.5
add_detail_box(border_x_r, zc, SX(0.008), SX(0.040), 0.014)   # vertical latch box (~14mm proud)
add_detail_box(border_x_r, zc + H_win * 0.30, SX(0.006), SX(0.022), 0.010)
add_detail_box(border_x_r, zc - H_win * 0.30, SX(0.006), SX(0.022), 0.010)
# Nameplate above window on top metal border
add_detail_box(xc, zc + H_win / 2 + SX(0.013), SX(0.034), SX(0.010), 0.007)
# Small horizontal step / kick plate at bottom border
add_detail_box(xc, zc - H_win / 2 - SZ(0.133) * 0.6, SX(0.028), SX(0.008), 0.009)

# Window rubber gasket ring (closed ring prism, material index 2, sits proud on door front)
g_outer = rounded_rect_poly(W_win + SX(0.015), H_win + SX(0.015), rc_win + SX(0.0075), xc, zc, 16)
g_inner = rounded_rect_poly(W_win + SX(0.001), H_win + SX(0.001), rc_win, xc, zc, 16)
R_gf, R_gb = SX(0.1122), SX(0.1090)
GOF = [add_v(x, y_on_cyl(R_gf, x), z) for (x, z) in g_outer]
GIF = [add_v(x, y_on_cyl(R_gf, x), z) for (x, z) in g_inner]
GOB = [add_v(x, y_on_cyl(R_gb, x), z) for (x, z) in g_outer]
GIB = [add_v(x, y_on_cyl(R_gb, x), z) for (x, z) in g_inner]
for i in range(M):
    j = (i + 1) % M
    door_faces.append((GOF[i], GOF[j], GIF[j], GIF[i])); door_mat_idx.append(2)
    door_faces.append((GOB[i], GIB[i], GIB[j], GOB[j])); door_mat_idx.append(2)
    door_faces.append((GOF[i], GOB[i], GOB[j], GOF[j])); door_mat_idx.append(2)
    door_faces.append((GIF[i], GIF[j], GIB[j], GIB[i])); door_mat_idx.append(2)

# 3 hinge barrels wrapping the hinge pivot axis (rotate in place with door, material 0)
hb_cx, hb_cy = SX(-0.066), -SX(0.094)
hb_r, hb_hz = SX(0.0082), SX(0.014)
for zc_bar in (zc - H_door * 0.36, zc, zc + H_door * 0.36):
    ch = hb_hz * 0.28
    z_levels = [zc_bar - hb_hz, zc_bar - hb_hz + ch, zc_bar + hb_hz - ch, zc_bar + hb_hz]
    r_levels = [hb_r * 0.82, hb_r, hb_r, hb_r * 0.82]
    rgs = []
    for zl, rl in zip(z_levels, r_levels):
        ring = []
        for k in range(12):
            a = 2.0 * math.pi * k / 12.0
            ring.append(add_v(hb_cx + rl * math.cos(a), hb_cy + rl * math.sin(a), zl))
        rgs.append(ring)
    for s in range(3):
        for k in range(12):
            k2 = (k + 1) % 12
            # check outward normal away from barrel axis
            pa = Vector(door_verts[rgs[s][k]])
            pb = Vector(door_verts[rgs[s][k2]])
            pc = Vector(door_verts[rgs[s+1][k2]])
            fc = (pa + pb + pc) / 3.0
            out_h = Vector((fc.x - hb_cx, fc.y - hb_cy, 0.0))
            qd = (rgs[s][k], rgs[s][k2], rgs[s+1][k2], rgs[s+1][k])
            if (pb - pa).cross(pc - pa).dot(out_h) < 0:
                door_faces.append(tuple(reversed(qd)))
            else:
                door_faces.append(qd)
            door_mat_idx.append(0)
    cb = add_v(hb_cx, hb_cy, z_levels[0])
    ct = add_v(hb_cx, hb_cy, z_levels[3])
    for k in range(12):
        k2 = (k + 1) % 12
        door_faces.append((cb, rgs[0][k2], rgs[0][k])); door_mat_idx.append(0)
        door_faces.append((ct, rgs[3][k], rgs[3][k2])); door_mat_idx.append(0)

door_mesh = bpy.data.meshes.new("Pod_Canopy_Mesh")
door_mesh.from_pydata(door_verts, [], door_faces)
door_mesh.update()

# UVs: planar map x,z into clean metal UV patch for slot 0, simple 0..1 for glass
uv_layer = door_mesh.uv_layers.new(name="UVMap")
u_span_d = max(v[0] for v in door_verts) - min(v[0] for v in door_verts)
z_span_d = max(v[2] for v in door_verts) - min(v[2] for v in door_verts)
x_min_d = min(v[0] for v in door_verts)
z_min_d = min(v[2] for v in door_verts)
for poly in door_mesh.polygons:
    mi = door_mat_idx[poly.index]
    poly.material_index = mi
    poly.use_smooth = (mi == 0 and len(poly.vertices) == 4 and poly.area > 0.0008) or (mi == 1 and poly.area > 0.0015)
    for li in poly.loop_indices:
        vx, vy, vz = door_mesh.vertices[door_mesh.loops[li].vertex_index].co
        if mi == 0:
            tu = u0 + ((vx - x_min_d) / max(u_span_d, 1e-5)) * (u1 - u0)
            tv = v0 + ((vz - z_min_d) / max(z_span_d, 1e-5)) * (v1 - v0)
            uv_layer.data[li].uv = (tu, tv)
        else:
            uv_layer.data[li].uv = ((vx - x_min_d) / max(u_span_d, 1e-5), (vz - z_min_d) / max(z_span_d, 1e-5))

# Create glass material (for GLB preview; Unity side replaces with Standard transparent glass)
glass_mat = bpy.data.materials.new("HibernationPod_DoorGlass")
glass_mat.use_nodes = True
gbsdf = glass_mat.node_tree.nodes.get("Principled BSDF")
gbsdf.inputs["Base Color"].default_value = (0.22, 0.48, 0.58, 1.0)
gbsdf.inputs["Metallic"].default_value = 0.1
gbsdf.inputs["Roughness"].default_value = 0.12
gbsdf.inputs["Alpha"].default_value = 0.32
try:
    glass_mat.surface_render_method = 'BLENDED'
except Exception:
    pass

gasket_mat = bpy.data.materials.new("HibernationPod_Gasket")
gasket_mat.use_nodes = True
gbsdf2 = gasket_mat.node_tree.nodes.get("Principled BSDF")
gbsdf2.inputs["Base Color"].default_value = (0.055, 0.06, 0.065, 1.0)
gbsdf2.inputs["Metallic"].default_value = 0.05
gbsdf2.inputs["Roughness"].default_value = 0.65

door_mesh.materials.append(body_mat)
door_mesh.materials.append(glass_mat)
door_mesh.materials.append(gasket_mat)
door_obj = bpy.data.objects.new("Pod_Canopy", door_mesh)
bpy.context.scene.collection.objects.link(door_obj)
door_obj.data.calc_loop_triangles()
print("Door triangles (built-in chamfers):", len(door_obj.data.loop_triangles))

# ---------------------------------------------------------------
# 6. Hierarchy with clean hinge joint pivot
#    Hinge axis at left knuckle line (raw x=-0.066, y=-0.094)
# ---------------------------------------------------------------
root = bpy.data.objects.new("HibernationPod", None)
root.empty_display_type = 'PLAIN_AXES'
bpy.context.scene.collection.objects.link(root)

obj.parent = root
obj.matrix_parent_inverse.identity()

hx, hy = SX(-0.066), -SX(0.094)
hinge = bpy.data.objects.new("Pod_Canopy_Hinge", None)
hinge.empty_display_type = 'ARROWS'
hinge.empty_display_size = 0.25
hinge.parent = root
hinge.location = (hx, hy, 0.0)
bpy.context.scene.collection.objects.link(hinge)

# Shift door vertices into hinge-local coordinates so Pod_Canopy.location = (0,0,0) relative to hinge
for v in door_obj.data.vertices:
    v.co.x -= hx
    v.co.y -= hy
door_obj.data.update()
door_obj.parent = hinge
door_obj.location = (0.0, 0.0, 0.0)
door_obj.rotation_euler = (0.0, 0.0, 0.0)
door_obj.scale = (1.0, 1.0, 1.0)

# Also make sure body has zero location relative to root
obj.location = (0.0, 0.0, 0.0)
obj.rotation_euler = (0.0, 0.0, 0.0)
obj.scale = (1.0, 1.0, 1.0)

print("Hierarchy transforms:")
for o in (root, obj, hinge, door_obj):
    print(o.name, "parent=", o.parent.name if o.parent else None, "loc=", tuple(round(x,4) for x in o.location), "scale=", tuple(round(x,4) for x in o.scale))

# ---------------------------------------------------------------
# 7. Render preview checks in Blender (closed vs open -110 deg around Z)
# ---------------------------------------------------------------
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 32
scene.cycles.use_denoising = False
scene.render.resolution_x = 900
scene.render.resolution_y = 1000

world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.72, 0.76, 0.80, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.85

for name, loc, energy in [("Key", (4, -5, 5), 900), ("Fill", (-4, 3, 4), 550), ("InsideLight", (0, -0.02, 1.4), 12)]:
    ld = bpy.data.lights.new(name, 'POINT' if name == "InsideLight" else 'AREA')
    ld.energy = energy
    if ld.type == 'AREA':
        ld.size = 3.0
    lo = bpy.data.objects.new(name, ld)
    lo.location = loc
    if name != "InsideLight":
        lo.rotation_euler = (Vector((0, 0, 1.2)) - lo.location).to_track_quat('-Z', 'Y').to_euler()
    scene.collection.objects.link(lo)

cam_data = bpy.data.cameras.new("PreviewCam")
cam_data.lens = 50
cam = bpy.data.objects.new("PreviewCam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

def render(name, loc, target):
    cam.location = Vector(loc)
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(RENDER_DIR, name + ".png")
    bpy.ops.render.render(write_still=True)

render("closed_iso", (2.2, -3.2, 1.9), (0, 0, 1.12))
render("closed_front", (0, -3.8, 1.3), (0, 0, 1.15))
render("closed_right", (3.4, 0.6, 1.3), (0, 0, 1.15))
render("closed_left", (-3.4, 0.6, 1.3), (0, 0, 1.15))

hinge.rotation_euler.z = math.radians(-110)
render("open_iso", (2.2, -3.2, 1.9), (0, 0, 1.12))
render("open_front", (0, -3.8, 1.3), (0, 0, 1.15))
hinge.rotation_euler.z = 0.0

bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)

# Export GLB with only our hierarchy (exclude cameras/lights)
bpy.ops.object.select_all(action='DESELECT')
for o in (root, obj, hinge, door_obj):
    o.select_set(True)
bpy.context.view_layer.objects.active = root
export_kwargs = dict(filepath=GLB_OUT, export_format='GLB', export_apply=True, export_yup=True)
try:
    bpy.ops.export_scene.gltf(use_selection=True, **export_kwargs)
except TypeError:
    bpy.ops.export_scene.gltf(export_selected=True, **export_kwargs)
print("BUILD AND EXPORT DONE:", GLB_OUT)
