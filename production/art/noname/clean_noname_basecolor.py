import bpy, numpy as np, math, os

P = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Characters\noname\Textures\Noname_BaseColor.png"
BAK = r"C:\Users\xiaoming\Downloads\FYP\production\art\noname\Noname_BaseColor_original_backup.png"
if not os.path.exists(BAK):
    import shutil
    shutil.copy2(P, BAK)

im = bpy.data.images.load(P, check_existing=False)
im.colorspace_settings.name = "Non-Color"
w, h = im.size
a = np.empty(w * h * 4, dtype=np.float32)
im.pixels.foreach_get(a)
bpy.data.images.remove(im)
src = a.reshape((h, w, 4)).copy()
cur = src[:, :, :3].copy()
orig_lum = cur[:, :, 0]*0.299 + cur[:, :, 1]*0.587 + cur[:, :, 2]*0.114
keep_mask = orig_lum < 0.035  # pure black UV padding islands stay untouched

R = 8
sig_s = 4.5
sig_r = 0.04

for it in range(2):
    acc = np.zeros_like(cur)
    wsum = np.zeros((h, w), dtype=np.float32)
    pad = np.pad(cur, ((R, R), (R, R), (0, 0)), mode='edge')
    for dy in range(-R, R+1):
        for dx in range(-R, R+1):
            w_sp = math.exp(-(dx*dx + dy*dy) / (2.0 * sig_s * sig_s))
            if w_sp < 0.01:
                continue
            nb = pad[R+dy:R+dy+h, R+dx:R+dx+w]
            nb_lum = nb[:, :, 0]*0.299 + nb[:, :, 1]*0.587 + nb[:, :, 2]*0.114
            valid = (nb_lum > 0.035).astype(np.float32)
            d2 = (nb[:, :, 0]-cur[:, :, 0])**2 + (nb[:, :, 1]-cur[:, :, 1])**2 + (nb[:, :, 2]-cur[:, :, 2])**2
            w_r = np.exp(-d2 / (2.0 * sig_r * sig_r))
            wt = w_sp * w_r * valid
            acc += nb * wt[:, :, None]
            wsum += wt
    out = np.where(wsum[:, :, None] > 1e-6, acc / np.maximum(wsum[:, :, None], 1e-6), cur)
    out[keep_mask] = cur[keep_mask]
    cur = out
    print(f"Bilateral pass {it+1} done")

res = np.zeros_like(src)
res[:, :, :3] = np.clip(cur, 0.0, 1.0)
res[:, :, 3] = 1.0
out_im = bpy.data.images.new("CleanBC", width=w, height=h, alpha=True)
out_im.colorspace_settings.name = "Non-Color"
out_im.pixels.foreach_set(res.ravel())
out_im.filepath_raw = P
out_im.file_format = "PNG"
out_im.save()
bpy.data.images.remove(out_im)

# Save a 1024 preview to check visually
pv = bpy.data.images.load(P, check_existing=False)
pv.scale(1024, 1024)
pv.filepath_raw = r"C:\Users\xiaoming\Downloads\FYP\production\art\noname\Noname_BaseColor_clean_preview.jpg"
pv.file_format = "JPEG"
pv.save()
bpy.data.images.remove(pv)
print("CLEAN NONAME BC DONE")
