"""Builds the painted-stocking texture masks and normal maps in Juego/Assets/Resources/Personajes/medias/
from the CC0 downloads in herramientas/blender/descargas/medias_2026-11-25/ (outside git; origins in
Juego/Assets/Terceros/LEEME.md). Masks are grey with the 1st..99th percentile stretched to 0..255.
Run: python -I herramientas/medias_mascaras.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "herramientas/blender/descargas/medias_2026-11-25"
DST = ROOT / "Juego/Assets/Resources/Personajes/medias"
STRETCH_LOW, STRETCH_HIGH = 1, 99  # percentiles mapped to black and white
NORMAL_JPG_QUALITY = 95  # normal maps as JPG: the 2k PNGs are 21 MB each


def mask(src, dst, channel=None):
    im = Image.open(src)
    a = np.asarray(im.getchannel(channel) if channel else im).astype(np.float64)
    lo, hi = np.percentile(a, [STRETCH_LOW, STRETCH_HIGH])
    out = np.clip((a - lo) / max(hi - lo, 1e-9) * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(out, "L").save(dst, optimize=True)
    print(dst.name, out.shape)


def normal(src, dst):
    Image.open(src).convert("RGB").save(dst, quality=NORMAL_JPG_QUALITY)
    print(dst.name)


mask(SRC / "polyhaven_2k/jersey_melange_disp_2k.png", DST / "medias_punto.png")
mask(SRC / "polyhaven_2k/cotton_jersey_disp_2k.png", DST / "medias_acanalado.png")
mask(SRC / "3dtextures_lace049/Fabric_Lace_049_opacity.png", DST / "medias_encaje_ondas.png", "R")
normal(SRC / "polyhaven_2k/jersey_melange_nor_gl_2k.png", DST / "medias_punto_normal.jpg")
normal(SRC / "polyhaven_2k/cotton_jersey_nor_gl_2k.png", DST / "medias_acanalado_normal.jpg")
