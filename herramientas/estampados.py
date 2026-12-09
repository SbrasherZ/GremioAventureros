"""Print motif masks for the cloth of Rare-and-up armour (DECISIONES 2026-12-08, estampados y Tinte Mágico).

Each mask is one tileable square of TILE metres, white where the thread goes, no colour: the shader
(Resources/Armaduras/TelaEstampada.shader) puts the piece's own thread colour on it, so one mask serves every colour.
Writes Juego/Assets/Resources/Armaduras/texturas/estampado_<motif>_mask.png. Order = ArmourPrints.Motifs (Core), then the elven ones (ArmourPrints.ElvenMotifs: enredadera, hojas, helecho, flores).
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


def leaf(d, P, root, ang, length, width, vein=True):
    """A pointed leaf from root along angle ang (rad), filled, with a thin midrib cut out so it reads as a leaf."""
    ax = np.array((math.cos(ang), math.sin(ang)))
    nrm = np.array((-ax[1], ax[0]))
    ts = np.linspace(0, 1, 12)
    prof = lambda t: width * math.sin(math.pi * t ** 0.8) * (1 - 0.25 * t)
    side = [root + ax * length * t + nrm * prof(t) for t in ts]
    other = [root + ax * length * t - nrm * prof(t) for t in ts[::-1]]
    d.polygon([P(*q) for q in side + other], fill=255)
    if vein:
        d.line([P(*(root + ax * length * 0.12)), P(*(root + ax * length * 0.82))], fill=0, width=2)


def hojas(d, P, k):
    """Scattered leaves, each turned its own way, on a staggered grid."""
    rng = np.random.RandomState(7)
    n = 4
    s = TILE / n
    for j in range(n):
        for i in range(n):
            cx, cy = (i + (0.5 if j % 2 else 0.0) + 0.5) * s, (j + 0.5) * s
            ang = rng.uniform(0, 2 * math.pi)
            ln = s * rng.uniform(0.55, 0.75)
            root = np.array((cx, cy)) - np.array((math.cos(ang), math.sin(ang))) * ln / 2
            leaf(d, P, root, ang, ln, ln * 0.2)


def helecho(d, P, k):
    """Fern fronds: a gently arching stem with narrow leaflets in pairs that shorten toward the tip; two fronds per tile."""
    for (cx, flip) in ((0.25, 1), (0.75, -1)):
        pts = [(cx * TILE + flip * 0.012 * math.sin(math.pi * t), t * TILE) for t in np.linspace(0, 1, 60)]
        d.line([P(*q) for q in pts], fill=255, width=max(2, int(0.0025 * k)))
        pairs = 20
        for m in range(pairs):
            t = (m + 0.5) / pairs
            x, y = pts[int(t * 59)]
            ln = 0.007 + 0.017 * math.sin(math.pi * min(1.0, 0.15 + 0.9 * (1 - t) ** 0.8))
            for sd in (-1, 1):
                leaf(d, P, np.array((x, y)), math.pi / 2 - sd * 0.95, ln, ln * 0.17, False)


def flores(d, P, k):
    """A flowering branch winding down the tile with five-petal blossoms, buds and small leaves; two branches per tile."""
    for c in (0.25, 0.75):
        def bx(y):
            return c * TILE + 0.030 * math.sin(2 * math.pi * y / TILE)
        ys = np.linspace(0, TILE, 120)
        d.line([P(bx(y), y) for y in ys], fill=255, width=max(2, int(0.003 * k)))
        for m in range(4):                       # blossoms on alternating sides
            y = (m + 0.5) * TILE / 4
            sd = 1 if m % 2 else -1
            cx, cy = bx(y) + sd * 0.030, y
            d.line([P(bx(y), y), P(cx, cy)], fill=255, width=max(2, int(0.002 * k)))
            for q in range(5):
                a = q * 2 * math.pi / 5 - math.pi / 2
                px, py = cx + 0.0105 * math.cos(a), cy + 0.0105 * math.sin(a)
                d.ellipse([*P(px - 0.0068, py - 0.0068), *P(px + 0.0068, py + 0.0068)], fill=255)
            d.ellipse([*P(cx - 0.0030, cy - 0.0030), *P(cx + 0.0030, cy + 0.0030)], fill=0)
            y2 = y + TILE / 8                    # a leaf pair between blossoms
            leaf(d, P, np.array((bx(y2), y2)), (0.5 if sd > 0 else math.pi - 0.5), 0.022, 0.0052)
            leaf(d, P, np.array((bx(y2), y2)), (-0.5 if sd > 0 else math.pi + 0.5) + math.pi * 0, 0.015, 0.0038, False)
            d.ellipse([*P(bx(y2) - sd * 0.014 - 0.0028, y2 - 0.0125 - 0.0028), *P(bx(y2) - sd * 0.014 + 0.0028, y2 - 0.0125 + 0.0028)], fill=255)  # bud


MOTIFS = (("rombos", rombos), ("enredadera", enredadera), ("estrellas", estrellas), ("hojas", hojas), ("helecho", helecho), ("flores", flores))

if __name__ == "__main__":
    for name, fn in MOTIFS:
        im = mask(fn)
        a = np.asarray(im)
        assert a.max() > 200 and 0.02 < (a > 127).mean() < 0.35, (name, (a > 127).mean())   # thread present, cloth still shows
        im.save(os.path.join(OUT, f"estampado_{name}_mask.png"))
        print(name, "cover %.3f" % (a > 127).mean())
