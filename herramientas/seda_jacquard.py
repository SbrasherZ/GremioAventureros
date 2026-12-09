"""Builds the sorceress dress's silk maps as a tone-on-tone jacquard (author 2026-12-08: the baked linen read as «lámina
pintada», then as «pegatina»; jacquard chosen). Overwrites what vestido_exportar.py baked for decor_vestido_seda_arana.

    python herramientas/seda_jacquard.py

Run it again after re-exporting the dress in Blender. Unity: reimport the three PNG and vestido_maga_s*_f.fbx.
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "herramientas/blender/descargas/polyhaven/quatrefoil_jacquard_fabric_"   # Poly Haven, CC0 (Terceros/LEEME.md)
DST = ROOT / "Juego/Assets/Resources/Armaduras/texturas/decor_vestido_seda_arana_"
SIZE = 2048
SILK_COLOUR = (40.0, 25.0, 65.0)   # the approved purple: mean of the Blender bake
PATTERN_DEPTH = 0.45               # how much the jacquard's light and dark move the colour
SMOOTHNESS = 0.85                  # times (1 - roughness): matte, so it reads as cloth and not as a sticker


def gray(name):
    return np.asarray(Image.open(f"{SRC}{name}_2k.jpg").convert("L").resize((SIZE, SIZE))).astype(np.float32) / 255


def main():
    lum = gray("albedo")
    lum /= lum.mean()
    base = np.array(SILK_COLOUR) * (1 - PATTERN_DEPTH + PATTERN_DEPTH * lum)[..., None]
    Image.fromarray(np.clip(base, 0, 255).astype(np.uint8)).save(f"{DST}base.png")
    Image.open(f"{SRC}nor_gl_2k.jpg").convert("RGB").resize((SIZE, SIZE)).save(f"{DST}nor.png")
    ms = np.zeros((SIZE, SIZE, 4), np.uint8)   # metallic 0, smoothness in alpha
    ms[..., 3] = np.clip((1 - gray("rough")) * 255 * SMOOTHNESS, 0, 255).astype(np.uint8)
    Image.fromarray(ms, "RGBA").save(f"{DST}ms.png")
    assert abs(np.asarray(Image.open(f"{DST}base.png")).reshape(-1, 3).mean(0) - SILK_COLOUR).max() < 3, "colour drifted"
    print("seda jacquard escrita:", DST.name + "{base,nor,ms}.png")


if __name__ == "__main__":
    main()
