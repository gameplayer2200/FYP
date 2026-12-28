import bpy, numpy as np, math, os, shutil

TEX = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Characters\noname\Textures"
PROD = r"C:\Users\xiaoming\Downloads\FYP\production\art\noname"

def load_arr(path, non_color=True):
    im = bpy.data.images.load(path, check_existing=False)
    if non_color:
        im.colorspace_settings.name = "Non-Color"
    w, h = im.size
    a = np.empty(w * h * 4, dtype=np.float32)
    im.pixels.foreach_get(a)
    bpy.data.images.remove(im)
    return a.reshape((h, w, 4))

def save_arr(arr, path, non_color=True):
    h, w, _ = arr.shape
    im = bpy.data.images.new("tmp_save", width=w, height=h, alpha=True)
    if non_color:
        im.colorspace_settings.name = "Non-Color"
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.ascontiguousarray(arr, dtype=np.float32).ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()
    bpy.data.images.remove(im)

def box_blur(a, rad, axis):
    if rad <= 0: return a
    pad = [(0, 0)] * a.ndim; pad[axis] = (rad, rad)
    ap = np.pad(a, pad, mode='edge')
    cs = np.cumsum(ap, axis=axis, dtype=np.float64)
    z = list(cs.shape); z[axis] = 1
    cs = np.concatenate([np.zeros(z, dtype=np.float64), cs], axis=axis)
    hi = [slice(None)] * a.ndim; lo = [slice(None)] * a.ndim
    hi[axis] = slice(2*rad+1, 2*rad+1+a.shape[axis]); lo[axis] = slice(0, a.shape[axis])
    return ((cs[tuple(hi)] - cs[tuple(lo)]) / (2*rad+1)).astype(np.float32)

def blur2(a, rad):
    return box_blur(box_blur(a, rad, 0), rad, 1)

def luminance(rgb):
    return rgb[:, :, 0]*0.299 + rgb[:, :, 1]*0.587 + rgb[:, :, 2]*0.114

def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)

bak_bc = os.path.join(PROD, "Noname_BaseColor_original_backup.png")
bak_nm = os.path.join(PROD, "Noname_Normal_original_backup.png")
if not os.path.exists(bak_bc): shutil.copy2(os.path.join(TEX, "Noname_BaseColor.png"), bak_bc)
if not os.path.exists(bak_nm): shutil.copy2(os.path.join(TEX, "Noname_Normal.png"), bak_nm)
src = load_arr(bak_bc)
orig = src[:, :, :3].copy()
h, w = orig.shape[:2]
orig_lum = luminance(orig)
keep_mask = orig_lum < 0.035

# 1. Clean structural guide (bilateral x3)
cur = orig.copy()
R = 8; sig_s = 4.5
for sig_r in (0.035, 0.045, 0.055):
    acc = np.zeros_like(cur); wsum = np.zeros((h, w), dtype=np.float32)
    pad = np.pad(cur, ((R, R), (R, R), (0, 0)), mode='edge')
    for dy in range(-R, R+1):
        for dx in range(-R, R+1):
            w_sp = math.exp(-(dx*dx + dy*dy) / (2.0 * sig_s * sig_s))
            if w_sp < 0.01: continue
            nb = pad[R+dy:R+dy+h, R+dx:R+dx+w]
            nb_lum = luminance(nb)
            valid = (nb_lum > 0.035).astype(np.float32)
            d2 = ((nb - cur) ** 2).sum(axis=2)
            wt = w_sp * np.exp(-d2 / (2.0 * sig_r * sig_r)) * valid
            acc += nb * wt[:, :, None]; wsum += wt
    out = np.where(wsum[:, :, None] > 1e-6, acc / np.maximum(wsum[:, :, None], 1e-6), cur)
    out[keep_mask] = cur[keep_mask]
    cur = out
print("clean base done")

L = luminance(cur)
r, g, b = cur[:, :, 0], cur[:, :, 1], cur[:, :, 2]
warm = r - b
cy = np.minimum(g, b) - r

# 2. Crisp masks
copper_m = smoothstep(0.08, 0.20, warm) * smoothstep(0.20, 0.32, r) * smoothstep(0.0, 0.05, r - g)
cyan_m = smoothstep(0.16, 0.30, cy) * smoothstep(0.46, 0.60, np.minimum(g, b))
L_loc = blur2(L, 7)
groove = np.clip((L_loc * 0.86 - L) / np.maximum(L_loc * 0.30, 1e-4), 0.0, 1.0)
groove = smoothstep(0.25, 0.75, groove)

# 3. Edge/curvature lines from original normal map
nm_src = load_arr(bak_nm, True)[:, :, :3]
nxy0 = nm_src[:, :, :2] * 2.0 - 1.0
nx_s = blur2(nxy0[:, :, 0], 1); ny_s = blur2(nxy0[:, :, 1], 1)
gx = np.abs(np.gradient(nx_s, axis=1)) + np.abs(np.gradient(ny_s, axis=1))
gy = np.abs(np.gradient(nx_s, axis=0)) + np.abs(np.gradient(ny_s, axis=0))
grad = np.sqrt(gx * gx + gy * gy)
edge_raw = smoothstep(0.045, 0.16, grad)
edge_hi = smoothstep(0.10, 0.30, grad)
div = np.gradient(nx_s, axis=1) + np.gradient(ny_s, axis=0)
ridge_m = smoothstep(0.01, 0.09, div)
crease_m = smoothstep(0.01, 0.09, -div)
print("edge masks mean:", round(float(edge_raw.mean()), 4), round(float(ridge_m.mean()), 4), round(float(crease_m.mean()), 4))

# 4. Palette
INK       = np.array([0.055, 0.071, 0.078], np.float32)
GRAPHITE  = np.array([0.110, 0.137, 0.149], np.float32)
SLATE_D   = np.array([0.180, 0.239, 0.259], np.float32)
SLATE_L   = np.array([0.369, 0.451, 0.471], np.float32)
FROST     = np.array([0.835, 0.855, 0.851], np.float32)
FROST_HI  = np.array([0.965, 0.980, 0.980], np.float32)
COPPER    = np.array([0.702, 0.420, 0.235], np.float32)
CYAN      = np.array([0.498, 0.906, 0.949], np.float32)
CYAN_HOT  = np.array([0.870, 0.980, 1.000], np.float32)
STEEL_EDGE = np.array([0.56, 0.64, 0.70], np.float32)

w_dark = smoothstep(0.26, 0.16, L)
w_dark[copper_m > 0.5] = 0.0
w_dark[cyan_m > 0.5] = 0.0
w_dark[keep_mask] = 0.0

L_s = L + 0.85 * (L - blur2(L, 2)) + 0.35 * (L - blur2(L, 6))
L_s = np.clip(L_s, 0.0, 1.0)
L_flat_dark = 0.108 + (L - 0.108) * 0.15
L_use = L_s * (1 - w_dark) + np.clip(L_flat_dark, 0.06, 0.16) * w_dark

knots = [
    (0.045, 0.085, INK, GRAPHITE),
    (0.100, 0.170, GRAPHITE, SLATE_D),
    (0.190, 0.290, SLATE_D, SLATE_L),
    (0.400, 0.560, SLATE_L, FROST),
    (0.800, 0.900, FROST, FROST_HI),
]
paint = INK[None, None, :] * np.ones_like(cur)
for (a, bnd, c_lo, c_hi) in knots:
    t = smoothstep(a, bnd, L_use)
    paint = paint * (1 - t[:, :, None]) + c_hi[None, None, :] * t[:, :, None]

shade = np.clip(1.0 + (blur2(L, 10) - 0.30) * 0.20, 0.92, 1.08)
shade = shade * (1 - w_dark) + 1.0 * w_dark
paint = np.clip(paint * shade[:, :, None], 0.0, 1.0)

gr_w = 0.62 * (1 - w_dark) + 0.40 * w_dark
paint = paint * (1 - gr_w[:, :, None] * groove[:, :, None]) + INK[None, None, :] * (gr_w[:, :, None] * groove[:, :, None])

# Curvature-driven sharp bevel highlights & crease darkening
armor_w = (1 - w_dark) * (1 - copper_m) * (1 - cyan_m)
paint = paint * (1 - 0.42 * crease_m[:, :, None] * armor_w[:, :, None]) + INK[None, None, :] * (0.42 * crease_m[:, :, None] * armor_w[:, :, None])
hi_col = np.where((L_use > 0.42)[:, :, None], FROST_HI[None, None, :], SLATE_L[None, None, :])
paint = np.clip(paint + hi_col * (0.55 * ridge_m[:, :, None] * armor_w[:, :, None]) + FROST_HI[None, None, :] * (0.30 * edge_hi[:, :, None] * armor_w[:, :, None] * smoothstep(0.50, 0.65, L_use)[:, :, None]), 0.0, 1.0)

dark_w = w_dark * (1 - copper_m) * (1 - cyan_m)
paint = paint * (1 - 0.65 * crease_m[:, :, None] * dark_w[:, :, None]) + INK[None, None, :] * (0.65 * crease_m[:, :, None] * dark_w[:, :, None])
paint = paint * (1 - 0.62 * ridge_m[:, :, None] * dark_w[:, :, None]) + STEEL_EDGE[None, None, :] * (0.62 * ridge_m[:, :, None] * dark_w[:, :, None])

core_cu = smoothstep(0.40, 0.62, warm)
paint = paint * (1 - copper_m[:, :, None]) + (COPPER[None, None, :] * (1 - 0.25 * core_cu[:, :, None]) + FROST_HI[None, None, :] * 0.25 * core_cu[:, :, None]) * copper_m[:, :, None]
core_cy = smoothstep(0.60, 0.85, np.minimum(g, b))
paint = paint * (1 - cyan_m[:, :, None]) + (CYAN[None, None, :] * (1 - core_cy[:, :, None]) + CYAN_HOT[None, None, :] * core_cy[:, :, None]) * cyan_m[:, :, None]

paint[keep_mask] = orig[keep_mask]
paint = np.clip(paint, 0.0, 1.0)
res = np.ones_like(src); res[:, :, :3] = paint
save_arr(res, os.path.join(TEX, "Noname_BaseColor.png"))
print("Repainted BaseColor saved")

pv = bpy.data.images.load(os.path.join(TEX, "Noname_BaseColor.png"), check_existing=False)
pv.scale(1024, 1024)
pv.filepath_raw = os.path.join(PROD, "Noname_BaseColor_repaint_preview.jpg")
pv.file_format = "JPEG"; pv.save(); bpy.data.images.remove(pv)

# 5. Emission
cyan_em = np.clip(cyan_m, 0.0, 1.0)
em_s = np.clip(cyan_em + blur2(cyan_em, 3) * 0.55, 0.0, 1.0)
em = np.ones_like(src)
em[:, :, 0] = em_s * 0.42; em[:, :, 1] = em_s * 0.92; em[:, :, 2] = em_s * 1.00
save_arr(em, os.path.join(TEX, "Noname_Emission.png"))
print("Crisp Emission saved; frac:", round(float((em_s > 0.2).mean()), 4))

# 6. Normal
nxy = nm_src[:, :, :2].copy()
low_n = blur2(blur2(nxy, 3), 3)
w_dark_n = smoothstep(0.26, 0.16, L)
boosted_xy = nxy + (0.85 - 0.73 * w_dark_n)[:, :, None] * (nxy - low_n)
out_n = np.zeros_like(nm_src)
out_n[:, :, :2] = boosted_xy; out_n[:, :, 2] = nm_src[:, :, 2]
nvec = out_n * 2.0 - 1.0
ln = np.sqrt((nvec ** 2).sum(axis=2, keepdims=True)); ln[ln < 1e-4] = 1.0
out_n = np.clip((nvec / ln) * 0.5 + 0.5, 0.0, 1.0)
nm_res = np.ones((h, w, 4), dtype=np.float32); nm_res[:, :, :3] = out_n
save_arr(nm_res, os.path.join(TEX, "Noname_Normal.png"), True)
print("Normal saved (armor +0.85 / dark +0.12)")

# 7. MetallicSmoothness
Lp = luminance(paint)
copper2 = copper_m > 0.5; cyan2 = cyan_m > 0.5
is_white = Lp >= 0.55
is_mid = (Lp >= 0.22) & (Lp < 0.55)
is_dark = (Lp >= 0.055) & (Lp < 0.22)
is_ink = Lp < 0.055
metallic = np.zeros((h, w), np.float32); smooth = np.zeros((h, w), np.float32)
metallic[is_white] = 0.36; smooth[is_white] = 0.58
metallic[is_mid] = 0.50;   smooth[is_mid] = 0.58
metallic[is_dark] = 0.68;  smooth[is_dark] = 0.50
metallic[is_ink] = 0.04;   smooth[is_ink] = 0.26
metallic[copper2] = 0.85;  smooth[copper2] = 0.60
metallic[cyan2] = 0.12;    smooth[cyan2] = 0.66
metallic[keep_mask] = 0.05; smooth[keep_mask] = 0.30
edge_dark = ridge_m * dark_w
smooth = np.clip(smooth + edge_dark * 0.22, 0.15, 0.82)
metallic = np.clip(metallic + edge_dark * 0.15, 0.0, 0.9)
ms = np.zeros((h, w, 4), np.float32)
ms[:, :, 0] = metallic; ms[:, :, 3] = smooth
save_arr(ms, os.path.join(TEX, "Noname_MetallicSmoothness.png"), True)
print("MetallicSmoothness repainted; metal mean", round(float(metallic.mean()), 3), "smooth mean", round(float(smooth.mean()), 3))
print("REPAINT NONAME V2 DONE")
