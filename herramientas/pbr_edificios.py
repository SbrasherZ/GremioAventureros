"""Packs Poly Haven 2k sets into the three maps Game/PbrSets.cs loads for buildings, furniture and ground.

For every folder <src>/<id>/ holding <id>_{diff|col|albedo}_2k.jpg, _nor_gl_2k.jpg, _rough_2k.jpg and (optional) _ao_2k.jpg
it writes <out>/<id>/:
  <id>_base.jpg  colour, mostly desaturated and brought to one common brightness (the game tints it), AO baked in
  <id>_nor.jpg   OpenGL normal map (the original file, or rotated with its vectors when the set is turned)
  <id>_mask.png  RGB 0 (no metal), alpha = smoothness = 1 - roughness (URP Lit "Metallic Alpha")

Usage: python -I herramientas/pbr_edificios.py <src> <out>
Defaults: herramientas/blender/descargas/edificios -> Juego/Assets/Resources/Terceros/Edificios
"""
import glob
import os
import shutil
import sys

import numpy as np
from PIL import Image

TARGET_MEAN = 0.60    # linear mean brightness of every base map: the old code-drawn greys averaged about this
KEEP_CHROMA = 0.35    # share of the scan's own colour kept; the rest comes from the game's tint
AO_BAKE = 0.6         # how much of the AO map darkens the base (no _OCCLUSIONMAP shader variant needed in builds)
CLIP_PERCENTILE = 99.5
JPG_QUALITY = 92

# Sets turned 90 degrees so the grain or the boards run along U, like the textures they replace (FurnitureKit lays U along
# a part's longest side).
ROTATED = {"oak_veneer_01", "rough_wood", "weathered_planks"}
# Sets whose own colour is dropped completely: dyed cloth and roof tiles take the hue of the game tint only.
GREY = {"rough_linen", "clay_roof_tiles_02", "hessian_230"}


def find(folder, set_id, *kinds):
    for kind in kinds:
        hits = glob.glob(os.path.join(folder, f"{set_id}_{kind}_2k.jpg"))
        if hits:
            return hits[0]
    return None


def to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 0), 1 / 2.4) - 0.055)


def pack(src, out, set_id):
    folder = os.path.join(src, set_id)
    diff = find(folder, set_id, "diff", "col", "albedo")
    nor = find(folder, set_id, "nor_gl")
    rough = find(folder, set_id, "rough")
    ao = find(folder, set_id, "ao")
    if not (diff and nor and rough):
        print(f"skip {set_id}: needs colour, nor_gl and rough")
        return
    os.makedirs(os.path.join(out, set_id), exist_ok=True)
    turn = set_id in ROTATED

    rgb = to_linear(np.asarray(Image.open(diff).convert("RGB"), dtype=np.float32) / 255)
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)).sum(axis=2, keepdims=True)
    rgb = lum + (0 if set_id in GREY else KEEP_CHROMA) * (rgb - lum)
    if ao:
        occ = np.asarray(Image.open(ao).convert("L").resize(rgb.shape[1::-1]), dtype=np.float32)[..., None] / 255
        rgb = rgb * (1 - AO_BAKE + AO_BAKE * occ)
    mean = float((rgb * np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)).sum(axis=2).mean())
    gain = min(TARGET_MEAN / max(mean, 1e-4), 1 / max(float(np.percentile(rgb, CLIP_PERCENTILE)), 1e-4))
    base = Image.fromarray((np.clip(to_srgb(np.clip(rgb * gain, 0, 1)), 0, 1) * 255 + 0.5).astype(np.uint8))
    if turn:
        base = base.transpose(Image.ROTATE_90)
    base.save(os.path.join(out, set_id, f"{set_id}_base.jpg"), quality=JPG_QUALITY)

    nor_out = os.path.join(out, set_id, f"{set_id}_nor.jpg")
    if turn:
        n = np.asarray(Image.open(nor).convert("RGB").transpose(Image.ROTATE_90))
        # the picture turned a quarter counter-clockwise, so its tangent vectors do too: (x, y) -> (-y, x)
        turned = np.stack([255 - n[..., 1], n[..., 0], n[..., 2]], axis=2)
        Image.fromarray(turned).save(nor_out, quality=95)
    else:
        shutil.copyfile(nor, nor_out)

    smooth = 255 - np.asarray(Image.open(rough).convert("L"), dtype=np.uint8)
    mask = np.zeros(smooth.shape + (4,), dtype=np.uint8)
    mask[..., 3] = smooth
    img = Image.fromarray(mask, "RGBA")
    if turn:
        img = img.transpose(Image.ROTATE_90)
    img.save(os.path.join(out, set_id, f"{set_id}_mask.png"), optimize=True)
    print(f"{set_id}: gain {gain:.2f}, mean smoothness {smooth.mean() / 255:.2f}{', turned' if turn else ''}")


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(root, "herramientas", "blender", "descargas", "edificios")
    out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(root, "Juego", "Assets", "Resources", "Terceros", "Edificios")
    for set_id in sorted(os.listdir(src)):
        if os.path.isdir(os.path.join(src, set_id)):
            pack(src, out, set_id)


if __name__ == "__main__":
    main()
