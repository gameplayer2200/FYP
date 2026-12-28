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
    pad = [(0, 0)] * a.ndim
    pad[axis] = (rad, rad)
    ap = np.pad(a, pad, mode='edge')
    cs = np.cumsum(ap, axis=axis, dtype=np.float64)
    z = list(cs.shape); z[axis] = 1
    cs = np.concatenate([np.zeros(z, dtype=np.float64), cs], axis=axis)
    hi = [slice(None)] * a.ndim; lo = [slice(None)] * a.ndim
    hi[axis] = slice(2*rad+1, 2*rad+1+a.shape[axis]); lo[axis] = slice(0, a.shape[axis])
    return ((cs[tuple(hi)] - cs[tuple(lo)]) / (2*rad+1)).astype(np.float32)

# ---------- 1. BaseColor from pristine backup: bilateral x3 + USM ----------
bak_bc = os.path.join(PROD, "Noname_BaseColor_original_backup.png")
if not os.path.exists(bak_bc):
    shutil.copy2(os.path.join(TEX, "Noname_BaseColor.png"), bak_bc)
src = load_arr(bak_bc)
cur = src[:, :, :3].copy()
orig = src[:, :, :3].copy()
orig_lum = orig[:, :, 0]*0.299 + orig[:, :, 1]*0.587 + orig[:, :, 2]*0.114
keep_mask = orig_lum < 0.035
h, w = cur.shape[:2]
R = 8
sig_s = 4.5
for it, sig_r in enumerate([0.035, 0.045, 0.055]):
    acc = np.zeros_like(cur); wsum = np.zeros((h, w), dtype=np.float32)
    pad = np.pad(cur, ((R, R), (R, R), (0, 0)), mode='edge')
    for dy in range(-R, R+1):
        for dx in range(-R, R+1):
            w_sp = math.exp(-(dx*dx + dy*dy) / (2.0 * sig_s * sig_s))
            if w_sp < 0.01: continue
            nb = pad[R+dy:R+dy+h, R+dx:R+dx+w]
            nb_lum = nb[:, :, 0]*0.299 + nb[:, :, 1]*0.587 + nb[:, :, 2]*0.114
            valid = (nb_lum > 0.035).astype(np.float32)
            d2 = (nb[:, :, 0]-cur[:, :, 0])**2 + (nb[:, :, 1]-cur[:, :, 1])**2 + (nb[:, :, 2]-cur[:, :, 2])**2
            wt = w_sp * np.exp(-d2 / (2.0 * sig_r * sig_r)) * valid
            acc += nb * wt[:, :, None]; wsum += wt
    out = np.where(wsum[:, :, None] > 1e-6, acc / np.maximum(wsum[:, :, None], 1e-6), cur)
    out[keep_mask] = cur[keep_mask]
    cur = out
    print("bilateral pass", it+1, "done")

blur = box_blur(box_blur(cur, 2, 0), 2, 1)
cur = np.clip(cur + 0.45 * (cur - blur), 0.0, 1.0)
cur[keep_mask] = src[:, :, :3][keep_mask]

# ---------- 2. Dark mechanical regions (feet / joints / undersuit): de-grime + cool steel tone ----------
def luminance(rgb):
    return rgb[:, :, 0]*0.299 + rgb[:, :, 1]*0.587 + rgb[:, :, 2]*0.114

lum = luminance(cur)
r, g, b = cur[:, :, 0], cur[:, :, 1], cur[:, :, 2]
# Copper pinstripes: warm, red-dominant -> protect from dark cleanup & treat as copper metal
copper_mask = ((r - b) > 0.10) & (r > 0.22) & (r > g)
# Dark region weight: full below 0.16, fade to 0 at 0.25
w_dark = np.clip((0.25 - lum) / 0.09, 0.0, 1.0)
w_dark = w_dark * w_dark * (3.0 - 2.0 * w_dark)
w_dark[copper_mask] = 0.0
w_dark[keep_mask] = 0.0
# Compress dirty mottling in dark zones, pull to clean cool gunmetal/graphite ramp
lum_clean = np.clip(0.105 + (lum - 0.105) * 0.42, 0.028, 0.19)
steel_tint = np.array([0.88, 0.98, 1.10], dtype=np.float32)  # cool blue-steel cast
clean_dark = lum_clean[:, :, None] * steel_tint[None, None, :]
cur = cur * (1.0 - w_dark[:, :, None]) + clean_dark * w_dark[:, :, None]
cur = np.clip(cur, 0.0, 1.0)
cur[keep_mask] = src[:, :, :3][keep_mask]
res = np.ones_like(src); res[:, :, :3] = cur
save_arr(res, os.path.join(TEX, "Noname_BaseColor.png"))
print("BaseColor region-cleaned saved")

pv = bpy.data.images.load(os.path.join(TEX, "Noname_BaseColor.png"), check_existing=False)
pv.scale(1024, 1024)
pv.filepath_raw = os.path.join(PROD, "Noname_BaseColor_clean2_preview.jpg")
pv.file_format = "JPEG"; pv.save(); bpy.data.images.remove(pv)

# ---------- 3. Normal map: high-frequency detail boost from backup ----------
bak_nm = os.path.join(PROD, "Noname_Normal_original_backup.png")
if not os.path.exists(bak_nm):
    shutil.copy2(os.path.join(TEX, "Noname_Normal.png"), bak_nm)
nm = load_arr(bak_nm, True)[:, :, :3].copy()
nxy = nm[:, :, :2]
low = box_blur(box_blur(box_blur(nxy, 3, 0), 3, 1), 3, 0)
# Calm noisy normal micro-bumps on dark metal/rubber zones (feet, joints); keep armor detail crisp
boosted_xy = nxy + (0.70 - 0.46 * w_dark)[:, :, None] * (nxy - low)
out_n = np.zeros_like(nm)
out_n[:, :, :2] = boosted_xy
out_n[:, :, 2] = nm[:, :, 2]
nvec = out_n * 2.0 - 1.0
ln = np.sqrt((nvec**2).sum(axis=2, keepdims=True)); ln[ln < 1e-4] = 1.0
nvec = nvec / ln
out_n = np.clip(nvec * 0.5 + 0.5, 0.0, 1.0)
nm_res = np.ones((h, w, 4), dtype=np.float32); nm_res[:, :, :3] = out_n
save_arr(nm_res, os.path.join(TEX, "Noname_Normal.png"), True)
print("Normal enhanced saved")

# ---------- 4. Region-aware clean MetallicSmoothness map ----------
lum2 = luminance(cur)
r2, g2, b2 = cur[:, :, 0], cur[:, :, 1], cur[:, :, 2]
copper2 = ((r2 - b2) > 0.10) & (r2 > 0.22) & (r2 > g2)
cyan2 = ((np.minimum(g2, b2) - r2) > 0.10) & (np.minimum(g2, b2) > 0.40)

metallic = np.zeros((h, w), dtype=np.float32)
smooth = np.zeros((h, w), dtype=np.float32)

# Default: painted metal armor by luminance band
is_white = lum2 >= 0.55
is_mid = (lum2 >= 0.22) & (lum2 < 0.55)
is_dark = (lum2 >= 0.055) & (lum2 < 0.22)
is_ink = lum2 < 0.055

metallic[is_white] = 0.34; smooth[is_white] = 0.52   # frost-white painted armor (clean semi-gloss)
metallic[is_mid] = 0.46;   smooth[is_mid] = 0.52     # slate armor
metallic[is_dark] = 0.74;  smooth[is_dark] = 0.56    # gunmetal steel joints / frames
metallic[is_ink] = 0.04;   smooth[is_ink] = 0.28     # rubber pads / ink undersuit
metallic[copper2] = 0.82;  smooth[copper2] = 0.58    # copper pinstripes
metallic[cyan2] = 0.12;    smooth[cyan2] = 0.62      # lens / glow rings
metallic[keep_mask] = 0.05; smooth[keep_mask] = 0.3  # UV padding

# Subtle organic variation (smooth, no blotches): +-0.04 from smoothed luminance
var = box_blur(box_blur(lum2, 4, 0), 4, 1) - lum2
smooth = np.clip(smooth + np.clip(var, -0.08, 0.08) * 0.5, 0.15, 0.78)
metallic = np.clip(metallic, 0.0, 0.9)

ms = np.zeros((h, w, 4), dtype=np.float32)
ms[:, :, 0] = metallic
ms[:, :, 1] = 0.0
ms[:, :, 2] = 0.0
ms[:, :, 3] = smooth
save_arr(ms, os.path.join(TEX, "Noname_MetallicSmoothness.png"), True)
print("Region-aware MetallicSmoothness saved; metallic mean", round(float(metallic.mean()), 3), "smooth mean", round(float(smooth.mean()), 3))

# Preview of MS map (RGB visualization: R=metallic, G=smoothness)
vis = np.ones((h, w, 4), dtype=np.float32)
vis[:, :, 0] = metallic
vis[:, :, 1] = smooth
vis[:, :, 2] = 0.1
vis_im = bpy.data.images.new("ms_vis", width=w, height=h, alpha=True)
vis_im.colorspace_settings.name = "Non-Color"
vis_im.pixels.foreach_set(np.ascontiguousarray(vis).ravel())
vis_im.scale(768, 768)
vis_im.filepath_raw = os.path.join(PROD, "Noname_MS_vis_preview.jpg")
vis_im.file_format = "JPEG"; vis_im.save(); bpy.data.images.remove(vis_im)
print("ENHANCE NONAME TEXTURES DONE")
