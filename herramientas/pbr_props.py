"""Copies downloaded Poly Haven props (2k FBX + maps, CC0) to where Game/ScannedProps.cs loads them.

For every <src>/<id>/ it writes <out>/<id>/: <id>_2k.fbx, <id>_diff_2k.jpg, <id>_nor_gl_2k.jpg and
<id>_mask.png (R = metal, alpha = smoothness = 1 - roughness, the URP Lit "Metallic Alpha" layout).

Usage: python -I herramientas/pbr_props.py <src> <out> <id> [<id>...]
"""
import os
import shutil
import sys

import numpy as np
from PIL import Image


def pack(src, out, asset):
    folder, dest = os.path.join(src, asset), os.path.join(out, asset)
    textures = os.path.join(folder, "textures")
    os.makedirs(dest, exist_ok=True)
    shutil.copyfile(os.path.join(folder, f"{asset}_2k.fbx"), os.path.join(dest, f"{asset}_2k.fbx"))
    for kind in ("diff", "nor_gl"):
        name = f"{asset}_{kind}_2k.jpg"
        shutil.copyfile(os.path.join(textures, name), os.path.join(dest, name))
    rough = np.asarray(Image.open(os.path.join(textures, f"{asset}_rough_2k.jpg")).convert("L"))
    mask = np.zeros(rough.shape + (4,), dtype=np.uint8)
    metal = os.path.join(textures, f"{asset}_metal_2k.jpg")
    if os.path.exists(metal):
        mask[..., 0] = np.asarray(Image.open(metal).convert("L").resize(rough.shape[1::-1]))
    mask[..., 3] = 255 - rough
    Image.fromarray(mask, "RGBA").save(os.path.join(dest, f"{asset}_mask.png"), optimize=True)
    print(asset, "metal" if os.path.exists(metal) else "no metal")


if __name__ == "__main__":
    for asset_id in sys.argv[3:]:
        pack(sys.argv[1], sys.argv[2], asset_id)
