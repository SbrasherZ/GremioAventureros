"""Print motif masks for the cloth of Rare-and-up armour (DECISIONES 2026-12-08, estampados y Tinte Mágico).

Each mask is one tileable square of TILE metres, white where the thread goes, no colour: the shader
(Resources/Armaduras/TelaEstampada.shader) puts the piece's own thread colour on it, so one mask serves every colour.
Writes Juego/Assets/Resources/Armaduras/texturas/estampado_<motif>_mask.png. Order = ArmourPrints.Motifs (Core).
    python herramientas/estampados.py
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Juego", "Assets", "Resources", "Armaduras", "texturas")
SIZE = 1024          # px per tile
SS = 2               # supersampling
TILE = 0.25          # m per tile: TelaEstampada _PrintRep = 1 / TILE


def mask(draw):
    """Draw in metres with the 8 wrapped copies so the tile repeats both ways."""
    im = Image.new("L", (SIZE * SS, SIZE * SS), 0)
    d = ImageDraw.Draw(im)
    k = SIZE * SS / TILE
    for ox in (-TILE, 0, TILE):
        for oy in (-TILE, 0, TILE):
            draw(d, lambda x, y: ((x + ox) * k, (y + oy) * k), k)
    return im.resize((SIZE, SIZE), Image.LANCZOS)


def rombos(d, P, k):
    n = 5
    s = TILE / n
    for j in range(n):
        for i in range(n):
            cx, cy = (i + (0.5 if j % 2 else 0.0)) * s, j * s
            r = 0.38 * s
            d.polygon([P(cx, cy - r), P(cx + 0.7 * r, cy), P(cx, cy + r), P(cx - 0.7 * r, cy)], outline=255, width=max(2, int(0.0035 * k)))
            q = 0.09 * s
            d.ellipse([*P(cx - q, cy - q), *P(cx + q, cy + q)], fill=255)


def enredadera(d, P, k):
    for c in (0.25, 0.75):
        def stem_x(y):
            return c * TILE + 0.018 * math.sin(2 * math.pi * y / (TILE / 2))
        d.line([P(stem_x(y), y) for y in np.linspace(0, TILE, 80)], fill=255, width=max(2, int(0.003 * k)))
        for m in range(8):                      # pointed leaves off the stem, alternating sides
            y = (m + 0.5) * TILE / 8
            x = stem_x(y)
            sd = 1 if m % 2 else -1
            root, tip = np.array((x, y)), np.array((x + sd * 0.017, y + 0.011))
            ax = tip - root
            nrm = np.array((-ax[1], ax[0])) / np.linalg.norm(ax)
            side = [root + ax * t + nrm * 0.0055 * math.sin(math.pi * t) for t in np.linspace(0, 1, 9)]
            other = [root + ax * t - nrm * 0.0055 * math.sin(math.pi * t) for t in np.linspace(1, 0, 9)]
            d.polygon([P(*q) for q in side + other], fill=255)
            if m % 2 == 0:                      # three berries on the far side every other leaf
                for bx, by in ((-0.010, -0.004), (-0.014, 0.001), (-0.009, 0.004)):
                    cx, cy = x + sd * bx, y + by
                    d.ellipse([*P(cx - 0.0026, cy - 0.0026), *P(cx + 0.0026, cy + 0.0026)], fill=255)


def estrellas(d, P, k):
    n = 4
    s = TILE / n
    for j in range(n):
        for i in range(n):
            cx, cy = (i + (0.5 if j % 2 else 0.0)) * s, (j + 0.5) * s
            big = (i + j) % 2 == 0
            r = 0.022 if big else 0.011
            pts = [P(cx + (r if q % 2 == 0 else r * 0.45) * math.cos(-math.pi / 2 + q * math.pi / 7),
                     cy + (r if q % 2 == 0 else r * 0.45) * math.sin(-math.pi / 2 + q * math.pi / 7)) for q in range(14)]
            d.polygon(pts, fill=255)


MOTIFS = (("rombos", rombos), ("enredadera", enredadera), ("estrellas", estrellas))

if __name__ == "__main__":
    for name, fn in MOTIFS:
        im = mask(fn)
        a = np.asarray(im)
        assert a.max() > 200 and 0.02 < (a > 127).mean() < 0.35, (name, (a > 127).mean())   # thread present, cloth still shows
        im.save(os.path.join(OUT, f"estampado_{name}_mask.png"))
        print(name, "cover %.3f" % (a > 127).mean())
