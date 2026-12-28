import bpy, json, os, struct
import numpy as np

SRC = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Characters\noname\noname_player_bones.glb"
OUT = r"C:\Users\xiaoming\Downloads\FYP\Assets\Art\Characters\noname\Textures"
os.makedirs(OUT, exist_ok=True)

with open(SRC, "rb") as f:
    f.read(12)
    jlen, _ = struct.unpack("<I4s", f.read(8))
    j = json.loads(f.read(jlen))
    blen, _ = struct.unpack("<I4s", f.read(8))
    b = f.read(blen)

def get_bytes(idx):
    bv = j["bufferViews"][j["images"][idx]["bufferView"]]
    off = bv.get("byteOffset", 0)
    return b[off:off + bv["byteLength"]]

# GLB images: 0=normal(jpg), 1=baseColor(jpg), 2=metallicRoughness(png)
tmp_n = os.path.join(OUT, "_tmp_n.jpg")
with open(tmp_n, "wb") as f:
    f.write(get_bytes(0))

def load_arr(path_or_bytes, non_color=False, ext=".png"):
    p = os.path.join(OUT, "_tmp_load" + ext)
    with open(p, "wb") as f:
        f.write(path_or_bytes)
    im = bpy.data.images.load(p, check_existing=False)
    if non_color:
        im.colorspace_settings.name = "Non-Color"
    w, h = im.size
    arr = np.empty(w * h * 4, dtype=np.float32)
    im.pixels.foreach_get(arr)
    bpy.data.images.remove(im)
    os.remove(p)
    return arr.reshape((h, w, 4))

def save_arr(arr, name, non_color=False):
    h, w, _ = arr.shape
    im = bpy.data.images.new(name, width=w, height=h, alpha=True)
    if non_color:
        im.colorspace_settings.name = "Non-Color"
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(arr.ravel())
    im.filepath_raw = os.path.join(OUT, name + ".png")
    im.file_format = "PNG"
    im.save()
    bpy.data.images.remove(im)

# BaseColor: load sRGB JPEG, save PNG (keep sRGB colorspace conversion off so values match original bytes)
bc_raw = get_bytes(1)
p_tmp_bc = os.path.join(OUT, "_tmp_bc.jpg")
with open(p_tmp_bc, "wb") as f:
    f.write(bc_raw)
bc_im = bpy.data.images.load(p_tmp_bc, check_existing=False)
bc_im.colorspace_settings.name = "Non-Color"  # keep exact 0..1 byte values without linearization
w, h = bc_im.size
bc = np.empty(w * h * 4, dtype=np.float32)
bc_im.pixels.foreach_get(bc)
bc = bc.reshape((h, w, 4))
bpy.data.images.remove(bc_im)
os.remove(p_tmp_bc)

# Save baseColor with Raw color mode via byte save (write via image with sRGB and exact float? use sRGB after storing raw floats with Raw space)
out_bc = bpy.data.images.new("Noname_BaseColor", width=w, height=h, alpha=True)
out_bc.colorspace_settings.name = "Non-Color"
out_bc.pixels.foreach_set(bc.ravel())
out_bc.filepath_raw = os.path.join(OUT, "Noname_BaseColor.png")
out_bc.file_format = "PNG"
out_bc.save()
bpy.data.images.remove(out_bc)

# Normal -> PNG Non-Color
norm = load_arr(get_bytes(0), non_color=True, ext=".jpg")
save_arr(norm, "Noname_Normal", non_color=True)
os.remove(tmp_n)

# MR (PNG original) -> Non-Color array
mr = load_arr(get_bytes(2), non_color=True, ext=".png")
met = mr[:, :, 2]
rough = mr[:, :, 1]
print("BaseColor mean RGB:", bc[:, :, :3].mean(axis=(0, 1)), "percentiles lum:", np.percentile(bc[:, :, :3].mean(axis=2), [10, 50, 90]))
print("Metallic mean/p10/p50/p90:", float(met.mean()), np.percentile(met, [10, 50, 90]).tolist())
print("Roughness mean/p10/p50/p90:", float(rough.mean()), np.percentile(rough, [10, 50, 90]).tolist())

# Emission mask: bright cold-cyan pixels (G,B high, R lower) -> glow lens & joint rings
r, g, bl = bc[:, :, 0], bc[:, :, 1], bc[:, :, 2]
cyan = np.clip((np.minimum(g, bl) - r * 1.15) * 4.0, 0.0, 1.0) * np.clip((np.minimum(g, bl) - 0.42) * 4.0, 0.0, 1.0)
# Slight glow spread via box blur (7x7) + core
def box_blur(a, rad):
    cs = np.cumsum(np.pad(a, ((rad, rad), (0, 0)), mode='edge'), axis=0, dtype=np.float64)
    cs = np.concatenate([np.zeros((1, cs.shape[1]), dtype=np.float64), cs], axis=0)
    a1 = (cs[2*rad+1:] - cs[:-2*rad-1]) / (2*rad+1)
    cs2 = np.cumsum(np.pad(a1, ((0, 0), (rad, rad)), mode='edge'), axis=1, dtype=np.float64)
    cs2 = np.concatenate([np.zeros((cs2.shape[0], 1), dtype=np.float64), cs2], axis=1)
    return (cs2[:, 2*rad+1:] - cs2[:, :-2*rad-1]) / (2*rad+1)

em_strength = np.clip(cyan * 1.15 + box_blur(cyan, 3) * 0.7, 0.0, 1.0)
em = np.zeros_like(bc)
# Cold cyan #7FE7F2 color in emission RGB
em[:, :, 0] = em_strength * 0.38
em[:, :, 1] = em_strength * 0.90
em[:, :, 2] = em_strength * 1.0
em[:, :, 3] = 1.0
save_arr(em, "Noname_Emission", non_color=False)
print("Emission active pixel fraction (>0.2):", float((em_strength > 0.2).mean()))
print("EXTRACT NONAME DONE")
