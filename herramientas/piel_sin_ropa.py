"""Erases the underwear drawn in the VRoid body textures (humano_f_piel.png, humano_m_piel.png), filling it with the
surrounding skin, so the shader paints every garment (Underwear in AnimeToon). Idempotent: a clean texture has no
underwear texels left. Run: python -I herramientas/piel_sin_ropa.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
TEX = ROOT / "Juego/Assets/Resources/Personajes"
CLOTH_HUE = 0.10  # red minus blue below this is cloth (AnimeToon MARK_SKIN_HUE_HIGH); skin is clearly redder
DARK = 0.45  # the black boxers' grey rim lines, darker than any skin shade
GROW = 10  # px: the cloth's antialiased rim and the grey shading in the gutters next to it go too
MARGIN = 96  # px of skin around the cloth read for the fill


def grow(mask, n):
    m = mask.copy()
    for _ in range(n):
        g = m.copy()
        g[1:] |= m[:-1]; g[:-1] |= m[1:]; g[:, 1:] |= m[:, :-1]; g[:, :-1] |= m[:, 1:]
        m = g
    return m


def push_pull(rgb, known):
    """Fills unknown pixels from a pyramid of averages of the known ones: smooth, no streaks."""
    if min(known.shape) <= 1 or known.all():
        return rgb
    h, w = known.shape
    h2, w2 = (h + 1) // 2, (w + 1) // 2
    pad = lambda a: np.pad(a, [(0, h2 * 2 - h), (0, w2 * 2 - w)] + [(0, 0)] * (a.ndim - 2), mode="edge")
    k = pad(known.astype(np.float32))
    c = pad(rgb * known[..., None])
    ks = k.reshape(h2, 2, w2, 2).sum((1, 3))
    cs = c.reshape(h2, 2, w2, 2, 3).sum((1, 3))
    coarse = push_pull(cs / np.maximum(ks, 1e-9)[..., None], ks > 0)
    up = np.stack([np.asarray(Image.fromarray(coarse[..., i].astype(np.float32), "F").resize((w2 * 2, h2 * 2), Image.BILINEAR))
                   for i in range(3)], -1)[:h, :w]  # bilinear: no pyramid blocks
    return np.where(known[..., None], rgb, up)


def blur(a, n):
    for _ in range(n):
        a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5
    return a


for sex in "fm":
    path = TEX / f"texturas_{sex}/humano_{sex}_piel.png"
    im = Image.open(path)
    a = np.asarray(im).astype(np.float32) / 255.0
    cloth = grow((a[..., 0] - a[..., 2] < CLOTH_HUE) | (a[..., :3].mean(-1) < DARK), GROW)
    if not cloth.any():
        print(path.name, "already clean")
        continue
    rows, cols = np.nonzero(cloth)
    r0, r1 = max(rows.min() - MARGIN, 0), min(rows.max() + MARGIN, cloth.shape[0])
    c0, c1 = max(cols.min() - MARGIN, 0), min(cols.max() + MARGIN, cloth.shape[1])
    crop, hole = a[r0:r1, c0:c1, :3], cloth[r0:r1, c0:c1]  # only the band that holds cloth: the PC has little free RAM
    smooth = blur(push_pull(crop, ~hole), 4)
    a[r0:r1, c0:c1, :3] = np.where(hole[..., None], smooth, crop)
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), im.mode).save(path, optimize=True)
    print(path.name, "erased", int(cloth.sum()), "px")
