"""Builds the 2K weave maps of the painted underwear from the downloaded Poly Haven scans.

uv run -q --with pillow --with numpy python -I herramientas/ropa_interior_texturas.py

<fabric>_detalle.png: R = weave light and shade around 0.5 (high-passed, so it tiles and carries no big blotches),
G = roughness around 0.5. <fabric>_normal.jpg: the scan's OpenGL normal. The knit and the nylon reuse the stocking
normals (same scans). The jerseys have no 2K colour or roughness on disk, so both come from their 2K displacement.
"""
import os
import shutil

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SCANS = os.path.join(HERE, 'blender', 'descargas')
PH = os.path.join(SCANS, 'polyhaven')
JERSEY = os.path.join(SCANS, 'medias_2026-11-25', 'polyhaven_2k')
OUT = os.path.join(HERE, '..', 'Juego', 'Assets', 'Resources', 'Personajes', 'ropa_interior')
SIZE = 2048
HIGH_PASS = 48.0  # texels: shading wider than this is removed
SPREAD = 0.17     # standard deviation of the written channels

# fabric: (colour or height scan, roughness scan or None, normal scan to copy or None)
FABRICS = {
    'punto': (os.path.join(JERSEY, 'jersey_melange_disp_2k.png'), None, None),
    'nylon': (os.path.join(JERSEY, 'cotton_jersey_disp_2k.png'), None, None),
    'raso': (os.path.join(PH, 'crepe_satin_albedo_2k.jpg'), os.path.join(PH, 'crepe_satin_rough_2k.jpg'),
             os.path.join(PH, 'crepe_satin_nor_gl_2k.jpg')),
    'lino': (os.path.join(PH, 'rough_linen_albedo_2k.jpg'), os.path.join(PH, 'rough_linen_rough_2k.jpg'),
             os.path.join(PH, 'rough_linen_nor_gl_2k.jpg')),
}


def grey(path):
    img = Image.open(path)
    if img.mode.startswith('I'):  # 16-bit height
        img = Image.fromarray(np.asarray(img, np.float32) / 65535.0, 'F')
    else:
        img = Image.fromarray(np.asarray(img.convert('L'), np.float32) / 255.0, 'F')
    # the scans are not square
    return np.asarray(img.resize((SIZE, SIZE), Image.LANCZOS), np.float32)


def weave(a):
    """High-pass with a wrapped gaussian (FFT, so the tile stays seamless), spread around 0.5."""
    fy = np.fft.fftfreq(a.shape[0])[:, None]
    fx = np.fft.rfftfreq(a.shape[1])[None, :]
    low = np.exp(-2.0 * (np.pi * HIGH_PASS) ** 2 * (fx * fx + fy * fy))
    high = a - np.fft.irfft2(np.fft.rfft2(a) * low, s=a.shape)
    return np.clip(0.5 + high / max(high.std(), 1e-6) * SPREAD, 0.0, 1.0)


for name, (colour, rough, normal) in FABRICS.items():
    detail = weave(grey(colour))
    # without a roughness scan the raised threads are the smoother ones
    gloss = weave(grey(rough)) if rough else 1.0 - detail
    rgb = np.dstack([detail, gloss, np.full_like(detail, 0.5)])
    Image.fromarray((rgb * 255.0 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '_detalle.png'))
    if normal:
        shutil.copyfile(normal, os.path.join(OUT, name + '_normal.jpg'))
    assert abs(detail.mean() - 0.5) < 0.02, (name, detail.mean())
    print(name, 'ok', round(float(detail.std()), 3), round(float(gloss.std()), 3))
