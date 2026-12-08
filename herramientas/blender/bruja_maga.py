"""The woman's Mage set "de la Bruja" (Raro, cloth), to go with the approved witch hat (sombrero_mago.py),
with independent seed variants for chest (bruja_pecho_f) and legs (bruja_piernas_f).
On cuero_ligero's, cuero_juegos's, guerrero_oso's and luchador_grulla's machinery (imported).

    blender --background --factory-startup --python bruja_maga.py -- [seed=N] [nokeys] [denso] [medir] [nosheet] [foto=frente ...] [px=600] [semillas=0,26,...] [bustosem=b100]
    blender --background --factory-startup --python bruja_maga.py -- seed=N nosheet export   (once per sheet seed; k=0 also exports gloves, boots and maps)
    blender --background --factory-startup --python bruja_maga.py -- mapas                   (maps only)
    ... -- solohoja [foto=...] [px=600] [semillas=0,26,...] [bustosem=b100] | solomedir     (on the saved kit)
    python bruja_maga.py laminas               (system Python with Pillow: the gallery sheets out of the tiles)

Four objects, bruja_{pecho,guantes,piernas,botas}_f, and the hat as it is. What hangs (cape, skirt) carries `libre` for Unity Cloth.
Out: salida/Armaduras/bruja_maga_f.blend, tiles in _tiles_bruja_maga/."""
import itertools
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_bruja_maga")
SHEET_DIR = os.path.join(GALLERY, "maga_bruja")


def sheets():
    """The gallery's four sheets and the mixed sets out of the tiles (under 1600 px)."""
    from PIL import Image, ImageDraw, ImageFont
    out = os.path.join(GALLERY, "maga_bruja")
    os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype("arial.ttf", 22)

    def cell(src, w, h, box=None):
        im = Image.open(src if os.path.isabs(src) else os.path.join(TILES, src + ".png")).convert("RGB")
        if box:
            im = im.crop(box)
        k = max(w / im.width, h / im.height)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        x, y = (im.width - w) // 2, (im.height - h) // 2
        return im.crop((x, y, x + w, y + h))

    def board(name, rows, w, h):
        B = Image.new("RGB", (max(len(r) for r in rows) * w, len(rows) * h), (196, 199, 205))
        d = ImageDraw.Draw(B)
        for j, r in enumerate(rows):
            for i, (src, text, *box) in enumerate(r):
                if src:
                    B.paste(cell(src, w, h, *box), (i * w, j * h))
                d.text((i * w + 8, j * h + h - 30), text, fill=(25, 25, 30), font=font)
        B.save(os.path.join(out, name), quality=90)
        print(name, B.size)
    now, tun = os.path.join(GALLERY, "vestido_maga_f.png"), os.path.join(GALLERY, "tunica_maga_f.png")
    board("maga_bruja.jpg", [[(now, "Ahora: vestido", (85, 415, 335, 815)), (now, "Ahora: vestido, tres cuartos", (505, 415, 755, 815)), (tun, "Ahora: túnica", (85, 415, 335, 815)), ("34izq", "La Bruja: otro tres cuartos")],
                             [("frente", "La Bruja: frente"), ("34", "tres cuartos"), ("espalda", "espalda"), ("perfil", "perfil")]], 400, 660)
    board("detalle.jpg", [[("c_corse", "corsé y escote"), ("c_broche", "broche"), ("c_capa", "media capa y manga")], [("c_espalda", "espalda abierta"), ("c_guante", "guante con runas"), ("c_mano", "runas de la mano")],
                          [("c_cinto", "grimorio con cadena"), ("c_cintofrente", "cinturón"), ("c_frascos", "frascos")], [("c_tajo", "tajo, media y liguero"), ("c_falda", "falda por detrás"), ("c_botas", "botas")]], 520, 520)
    t = dict(sombrero="Cabeza", pecho="Pecho", guantes="Manos", piernas="Piernas", botas="Pies")
    board("ranuras.jpg", [[("r_%s_%s" % (n, v), t[n] + (", detrás" if v == "e" else "")) for n in t] for v in "fe"], 318, 400)
    board("busto_y_poses.jpg", [[("busto_b%d_%s" % (b, v), "busto %d" % b) for b in (0, 35, 70, 100)] for v in "fqp"]
          + [[("p_guardia", "guardia"), ("p_correr", "correr"), ("p_arriba", "brazos arriba"), ("p_sentada", "sentada")]], 400, 400)
    board("mezclas.jpg", [[("m_grulla_f", "Bruja (cabeza, pecho, manos) con piernas de la Grulla"), ("m_grulla_e", "detrás"), ("m_civil_f", "ropa civil con guantes y botas"), ("m_civil_e", "detrás")]], 400, 660)


if "laminas" in sys.argv and "--" not in sys.argv:
    sheets()
    sys.exit(0)

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, HERE)
import adornos
import cuero_ligero as cl
import cuero_juegos as cj
import guerrero_oso as gu
import luchador_grulla as gr
import sombrero_mago as sm

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit

RARITY, SETNAME = "Raro", "de la Bruja"
KIT = os.path.join(ap.OUT, "bruja_maga_f.blend")
NAMES = dict(chest="pecho", arms="guantes", legs="piernas", feet="botas")
SLOTS = tuple(NAMES)
# material slots; 0-3 are cuero_ligero's own order, 8 is luchador_grulla.own_uv's embroidered square (never laid out by it here)
LEA, EDGE, GOLD, LEA2, CLOTH, SILK, GEM, LINING, CORK, BORDER, STOCK, PAPER, L1, L2, L3, RUNE, HANDR, SILK2, CORD = range(19)
TRIS = dict(chest=10400, arms=7600, legs=9400, feet=4600)      # of the layers; the grids come light already

BONE_W, BONE_T = 0.0040, 0.0016               # m: half width and height of a whalebone's channel
TOP = dict(dip=0.935, cup=1.110, side=1.075, bot=0.72)         # bust heights of the silk top (bot 0.80 left the breast's underside bare once the corset became a shelf)
CORSET = dict(dip=0.87, cup=0.955, side=1.03, back=0.56, wing=1.015, bot=0.405, point=-0.045, u=(0.048, 0.098))
BACK_LACE = (0.60, 0.97, 5)                   # bust heights of the cord's crossings over the open back, crossings
# puff (cape, no cape) 18/30 mm read as a balloon in Unity (author 2026-12-08); skew > 1 drops the fullness toward the elbow,
# gather = (fold count, amplitude) of the long folds down the middle (>= 5 columns per fold: 17 on 32 columns aliased into a
# saw that let the arm show), floor = least gap over the skin
SLEEVE = dict(x=(0.190, 0.196, 0.207, 0.295, 0.306, 0.314), puff=(0.012, 0.016), skew=1.4, gather=(9, 0.0035), floor=0.0040, n=48, rows=14)
CAPE = dict(c=(0.030, 0.036), t=(0.40, math.pi + 0.10), sweep=(1.58, 0.0), r0=0.082, nu=45, nv=22, ease=0.0140, hem=(1.165, 0.985, 0.905), t_thick=0.0014)
GLOVE = dict(s0=-0.150, zig=(6, 0.022, "pico"), ease=0.0026)
RUNE_BOX = (0.318, 0.566, 0.26)               # m: x from, to; circumference of the glove's canvas
HAND_BOX = (0.575, 0.665, 0.10)               # m: x from, to, side of the hand's canvas
BELT = dict(z=0.972, w=0.034, t=0.0086)
SKIRT_TOP = 0.961
STRIP_U, STRIP_V = 0.24, 0.022                # m: one tile of the embroidered border, its width
GARTER = 0.742                                # m: height of the stockings' top
BOOT = dict(z0=0.150, z1=0.478, cuff=0.428)

# variant measures (bust heights via C.torso, metres otherwise)
BUST_DY_MAX = 0.095                           # m: nipple forward travel from basis to Bust_Max
PLUNGE = dict(bot=0.860, top=1.110, w=0.044, grow_w=0.012, tip_r=0.006, drop_max=0.012,
              x_out=(0.125, 0.104), z_fade=(1.04, 1.32), closed_dip=1.05, side_u=(0.4, 0.7), face=(0.35, 0.65), face_smooth=12, face_rounds=4, face_cap=0.006)
# side_u, face: away from the V (u) the pull only takes silk facing forward (-normal y): on the breast's side its ray from the
# front landed on the breast's front and dragged the side silk there, baring the side and bunching its piping (bust 70-100);
# face_smooth: rounds of averaging that weight over neighbours; face_rounds, face_cap: rounds and m most a triangle's middle
# is pushed out of the skin in one round
CROP_BOT = 0.710                              # bust heights: cropped corset & bustier bottom (under bust)
CROP_POINT = -0.025                           # bust heights: front center point dip when cropped / bustier
CROP_BACK_LACED = 0.770                       # bust heights: open-back bottom height when cropped & laced
CROP_BACK_LACE = (0.80, 0.97, 3)              # bust heights of back cord crossings when cropped & laced, crossings
CROP_FRONT_LACE = (0.73, 0.84, 3)             # bust heights of front cord crossings when cropped, crossings
BACK_BARE = dict(full=0.540, crop=0.760)      # bust heights: low bare-back corset top edge (full, crop/bustier)
BUSTIER = dict(dip=0.945, cup=1.130, side=1.075, bot=CROP_BOT, point=CROP_POINT,
               lace=(0.73, 0.88, 4), bow=0.905, bone_max=0.955,
               cup_rx=0.044, cup_up=0.040, cup_lo=0.036, cup_cover=0.002)
# corset as a shelf (author 2026-12-08: «el corsé aprieta el abdomen, no tiene sentido que se funda con el redondel del pecho»):
# on bigger bust keys its front top comes down under the breast instead of wrapping its underside. margin: m below the breast's
# lowest point; min_h: m of band kept (a crop corset slides down the belly); moved: m a skin vertex must move to count as breast;
# full: bust fraction at which the top reaches the shelf; the silk top (cover) is never left open below
CORSET_SHELF = dict(margin=0.006, min_h=0.065, moved=0.010, full=0.75, overlap=0.008, clear=0.003, lean=(0.55, 1.0), bin=0.05, ramp=0.28, back=(1.9, 2.3))
# overlap: m over the silk's bottom edge, kept; clear: m the leather stays outside the silk (the silk follows the breast's underside
# along its normal, the leather along the torso's radius, so under the breast the silk poked through it at bust 35); side: the shelf
# bin: rad, the shelf's columns round the torso's axis; ramp: m/rad, how fast the top climbs back to the cut's own line past the
# breast's last column (a fade by |x| left the leather on the breast's side at bust 100 and its piping through the silk);
# back: rad, where the shelf hands over to the cut's own shape; lean: the corset's height fractions over which its top leans out to the silk's hem
SLEEVE_OFF = dict(x=(0.205, 0.212, 0.224, 0.312, 0.323, 0.331), band_x=(0.168, 0.210),
                  band_phi=(0.20 * math.pi, 0.85 * math.pi), band_half_w=0.013,
                  band_ease=0.0045, band_thick=0.0015, band_rows=8, band_n=18)

YOKE_TOP = 1.042                              # m: base yoke top (tucked under full corset)
YOKE_IN, YOKE_OUT = -0.016, 0.042             # m over crotch: base inner-thigh & outer-hip leg edge
RISE_DROP = 0.035                             # m: low-rise drop onto hip bones (skirt top, belt); at 6 cm the painted briefs showed above the belt
PANTY_TOP = 0.964                             # m: top of the body's painted briefs at the front (measured on the s11 tile)
PANTY_COVER = 0.006                           # m: the low yoke's top above it
YOKE_LOW_OUT = 0.020                          # m over crotch: outer-hip leg edge in low rise (under dropped belt)
SHORT_SKIRT_Z = (0.745, 0.710)                # m: mid-thigh underskirt hem (front, back)
SHORT_PANEL_Z = (0.765, 0.750, 0.745, 0.760, 0.775)  # m: mid-thigh velvet panel hems (k=0..4)
SHORT_POINT_DEP = 0.055                       # m: handkerchief point depth for short skirt
OPEN_FRONT_TOP = 0.08                         # rad: front opening half-angle at belt for open_front
OPEN_FRONT_OPEN = 0.82                        # rad: additional underskirt opening toward hem
OPEN_FRONT_VELVET = 0.66                      # rad: additional velvet panel opening toward hem
MINI_INNER_Z = 0.785                          # m: mini underskirt hem valley (points ~3 cm lower)
MINI_OUTER_Z = 0.818                          # m: mini outer velvet hem valley (~6 cm below yoke leg edge)
MINI_POINT_DEP = 0.032                        # m: handkerchief point depth for two-layer mini

PAL = dict(leather=(0.085, 0.078, 0.090), leather2=(0.165, 0.095, 0.205), edge=(0.055, 0.050, 0.060), gold=(0.66, 0.50, 0.24), cord=(0.60, 0.45, 0.21),
           cloth=(0.130, 0.105, 0.265), silk=(0.390, 0.270, 0.560), silk2=(0.235, 0.165, 0.390), lining=(0.400, 0.120, 0.270), stock=(0.085, 0.075, 0.105),
           gem=(0.22, 0.62, 0.80), liquids=((0.25, 0.72, 0.88), (0.62, 0.22, 0.60), (0.30, 0.62, 0.28)))

# ------------------------------------------------------------------ seed configuration & independent combos

BASE_CHEST = dict(top="full", neck="sweetheart", sleeves="puff", back="laced", cape="on")
BASE_LEGS = dict(skirt="knee", rise="waist", gear="full")
BASE = dict(BASE_CHEST, **BASE_LEGS)
F_BASE_CHEST = ("full", "sweetheart", "puff", "laced", "on")
F_BASE_LEGS = ("knee", "waist", "full")

TOPS = ("full", "crop", "bustier")
NECKS = ("sweetheart", "plunge")
SLEEVES = ("puff", "off_shoulder", "none")
BACKS = ("laced", "bare")
CAPES = ("on", "off")

SKIRTS = ("knee", "short", "open_front", "mini")
RISES = ("waist", "low")
GEARS = ("full", "light")

# 8 combined looks (0 first; 6 bare-belly; every chest & legs option shown at least twice)
SHEET_SEEDS = (0, 26, 9, 11, 44, 13, 54, 3)

_ORDER = {}


def _combos_chest():
    """All valid chest combinations (bustier has no silk top and forces off_shoulder or none sleeves)."""
    out = []
    for top in TOPS:
        necks = ("sweetheart",) if top == "bustier" else NECKS
        slvs = ("off_shoulder", "none") if top == "bustier" else SLEEVES
        for neck, slv, back, cape_ in itertools.product(necks, slvs, BACKS, CAPES):
            out.append((top, neck, slv, back, cape_))
    return out


def _combos_legs():
    """All valid legs combinations."""
    return list(itertools.product(SKIRTS, RISES, GEARS))


def _order(combos, base):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and allc[0] == base
        n_rest = len(allc) - 1
        step, off = (19, 7) if n_rest == 55 else (7, 4)
        assert math.gcd(step, n_rest) == 1
        o = [base] + [allc[1 + ((k * step + off) % n_rest)] for k in range(n_rest)]
        assert len(o) == len(allc) and len(set(o)) == len(o)
        _ORDER[key] = o
    return _ORDER[key]


def seeds(slot=None):
    """How many variants each independent piece has (chest=56, legs=16)."""
    if slot == "chest":
        return len(_order(_combos_chest, F_BASE_CHEST))
    if slot == "legs":
        return len(_order(_combos_legs, F_BASE_LEGS))
    return len(_order(_combos_chest, F_BASE_CHEST)), len(_order(_combos_legs, F_BASE_LEGS))


def default_sheet_seeds():
    """8 seeds for the variants sheet: seed 0 and 7 diverse seeds covering every option."""
    return list(SHEET_SEEDS)


def variant_chest(seed=0):
    """Chest variant parameter dict for `seed` (seed 0 = approved base; seed % 56)."""
    o = _order(_combos_chest, F_BASE_CHEST)
    idx = seed % len(o)
    top, neck, slv, back, cape_ = o[idx]
    return dict(BASE_CHEST, top=top, neck=neck, sleeves=slv, back=back, cape=cape_, seed=idx)


def variant_legs(seed=0):
    """Legs variant parameter dict for `seed` (seed 0 = approved base; seed % 16)."""
    o = _order(_combos_legs, F_BASE_LEGS)
    idx = seed % len(o)
    skirt, rise, gear = o[idx]
    return dict(BASE_LEGS, skirt=skirt, rise=rise, gear=gear, seed=idx)


def variant(seed=0):
    """Combined chest + legs variant parameter dict for `seed`."""
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(c, **l, seed=seed, seed_chest=c["seed"], seed_legs=l["seed"])


# ------------------------------------------------------------------ materials

GLYPHS = (((0, 0), (0, 1), None, (0, 1), (0.7, 0.6), (0, 0.35)), ((0, 0), (0, 1), None, (0, 1), (0.6, 0.72), None, (0, 0.7), (0.6, 0.42)),
          ((0.1, 0), (0.6, 0.5), (0.1, 1), None, (0.6, 0.5), (0.6, 1)), ((0, 0), (0, 1), (0.6, 0.45), (0.6, 1), None, (0.6, 0), (0.6, 0.45)),
          ((0.3, 0), (0.3, 1), None, (0, 0.65), (0.3, 1), (0.6, 0.65)), ((0.3, 0), (0.3, 1), None, (0, 0.75), (0.6, 0.35), None, (0, 0.35), (0.6, 0.75)),
          ((0, 0), (0.3, 0.5), (0, 1), None, (0.6, 0), (0.3, 0.5), (0.6, 1)), ((0.3, 0), (0.3, 1), None, (0.3, 1), (0.65, 0.7), (0.3, 0.45), (0.65, 0.15)))


def glyph(cv, k, x, y, h, ang, col, wrap=0.0):
    ca, sa = math.cos(ang), math.sin(ang)
    run = []
    for q in GLYPHS[k % len(GLYPHS)] + (None,):
        if q is None:
            for a, b in zip(run, run[1:]):
                cv.leaf([a, b], lambda t: h * 0.052, col, wrap=wrap)
            run = []
        else:
            u, v = (q[0] - 0.3) * h, (q[1] - 0.5) * h
            run.append((x + u * ca - v * sa, y + u * sa + v * ca))


def ring_pts(x, y, r, n=49):
    return [(x + r * math.cos(a), y + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n)]


def circle(cv, x, y, r, w, col):
    P = ring_pts(x, y, r)
    for k in range(0, 48, 8):
        cv.leaf(P[k:k + 9], lambda t: w, col)


def mats(_set=None):
    p = PAL
    L = dict(adornos.LEATHER, **cl.GRAIN)
    pre = "bruja_"
    lea = lambda n, col, **kw: pp.pbr_mat(pre + n, dict(L, col=col, **kw))      # noqa: E731
    cloth = lambda n, col, fab, sheen=0.3: pp.pbr_mat(pre + n, dict(at.DECOR_BORDE, col=col, emit=0.0, **fab), sheen=sheen)      # noqa: E731
    satin = dict(src="crepe_satin", rep=5.0, nor=2.4, mix=0.60, grain=4.5, rough=(0.46, 0.80))
    glass = lambda n, col, em: pp.pbr_mat(pre + n, dict(pp.SOFT["acero_borde"], col=col, metal=0.0, rough=(0.04, 0.22), emit=em))      # noqa: E731
    gold = pp.pbr_mat(pre + "oro", dict(pp.SOFT["acero_borde"], col=p["gold"], grain=3.0, mix=0.40, nor=1.2, rough=(0.28, 0.58), emit=0.16))
    velvet = cloth("terciopelo", p["cloth"], dict(cj.VELVET, nor=1.5, mix=0.55), 0.45)
    silk, silk2 = cloth("seda", p["silk"], satin), cloth("seda2", p["silk2"], satin)
    lining = cloth("forro", p["lining"], satin)
    stock = cloth("media", p["stock"], dict(src="crepe_satin", rep=9.0, nor=1.0, mix=0.45, grain=3.0, rough=(0.45, 0.75)), 0.5)
    cord = cloth("cordon", p["cord"], dict(src="rough_linen", rep=9.0, nor=2.2, mix=0.7, grain=4.0, rough=(0.40, 0.70)))
    for m in (velvet, silk, silk2, lining):
        adornos.wrinkle(m)
    glove = lea("guante", tuple(1.15 * c for c in p["leather"]), nor=1.8)

    def stitched(name, under, w, h, rep, draw):
        out = {k: os.path.join(pp.MAPS, "%s%s_%s.png" % (pre, name, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = gr.Cloth2K(gr.maps_of(under), rep, w, h)
            draw(cv)
            cv.save(out)
        return pp.pbr_mat(pre + name, dict(maps=out, rep=1.0, nor=1.6, metal=0.0, emit=0.0, col=(0.3, 0.3, 0.3)), sheen=0.15)
    g, g2 = p["cord"], tuple(0.72 * c for c in p["cord"])

    def on_border(cv):      # a tile: two edges, a wave with leaves, a lozenge in each turn
        for y, w in ((0.0016, 0.0010), (0.0204, 0.0010), (0.0044, 0.0004), (0.0176, 0.0004)):
            cv.leaf([(-0.01, y), (0.25, y)], lambda t, w=w: w, g)
        X = np.linspace(-0.03, 0.27, 121)
        f = 2 * math.pi / 0.06
        for a, b in zip(range(0, 120, 12), range(12, 121, 12)):
            cv.leaf([(x, 0.011 + 0.0036 * math.sin(f * x)) for x in X[a:b + 1]], lambda t: 0.0007, g)
        for k in range(8):
            x = 0.015 + 0.03 * k
            s = -1 if k % 2 else 1
            cv.leaf([(x - 0.0026, 0.011 - s * 0.0030), (x + 0.0026, 0.011 - s * 0.0030)], lambda t: 0.0017 * math.sin(math.pi * t) + 0.0001, g2)
            cv.leaf([(x - 0.006, 0.011 + s * 0.0022), (x - 0.0105, 0.011 - s * 0.0034)], lambda t: 0.0011 * math.sin(math.pi * min(1, 0.15 + 0.85 * t)), g2)

    def on_glove(cv):       # x round the arm (the outer side at w / 2), y from the top edge to the wrist
        W, H = cv.w, cv.h
        for y, w in ((0.052, 0.0011), (0.058, 0.0004), (H - 0.020, 0.0011), (H - 0.026, 0.0004)):
            cv.leaf([(-0.01, y), (W / 2, y), (W + 0.01, y)], lambda t, w=w: w, g)
        for k in range(16):
            glyph(cv, k, (k + 0.5) * W / 16, H - 0.0105, 0.0105, 0.0, g, wrap=W)
        for k in range(7):          # the column of runes on the outer side, big, between two lines of lozenges
            glyph(cv, k * 3 + 1, W / 2, 0.078 + k * 0.0235, 0.0175, 0.0, g)
        for s in (-1, 1):
            x = W / 2 + s * 0.0155
            cv.leaf([(x, 0.066), (x, 0.150), (x, H - 0.032)], lambda t: 0.0006, g)
            for k in range(13):
                y = 0.0715 + k * 0.0125
                cv.leaf([(x + s * 0.0048, y - 0.0034), (x + s * 0.0048, y + 0.0034)], lambda t: 0.0015 * math.sin(math.pi * t) + 0.0001, g2)

    def on_hand(cv):        # the circle on the back of the hand
        x = y = cv.w / 2
        for r, w in ((0.0335, 0.0008), (0.0250, 0.0006), (0.0115, 0.0006)):
            circle(cv, x, y, r, w, g)
        for k in range(10):
            a = 2 * math.pi * k / 10
            glyph(cv, k, x + 0.0292 * math.cos(a), y + 0.0292 * math.sin(a), 0.0062, a - math.pi / 2, g)
        star = [(x + 0.0240 * math.cos(a), y + 0.0240 * math.sin(a)) for a in np.radians(90 + 144 * np.arange(6))]
        for a, b in zip(star, star[1:]):
            cv.leaf([a, b], lambda t: 0.0006, g2)
    border = stitched("ribete", velvet, STRIP_U, STRIP_V, 5.0, on_border)
    rune = stitched("runas", glove, RUNE_BOX[2], RUNE_BOX[1] - RUNE_BOX[0], 3.0, on_glove)
    hand = stitched("runas_mano", glove, HAND_BOX[2], HAND_BOX[2], 3.0, on_hand)
    paper = cloth("papel", (0.72, 0.65, 0.50), dict(src="rough_linen", rep=9.0, nor=1.0, mix=0.5, grain=4.0, rough=(0.7, 0.95)), 0.0)
    cork = lea("corcho", (0.46, 0.31, 0.18), rep=9.0, nor=1.2)
    return [lea("cuero", p["leather"]), lea("cuero_borde", p["edge"]), gold, lea("cuero2", p["leather2"]), velvet, silk, glass("cristal", p["gem"], 0.14), lining, cork,
            border, stock, paper] + [glass("frasco%d" % i, c, 0.22) for i, c in enumerate(p["liquids"])] + [rune, hand, silk2, cord]


# ------------------------------------------------------------------ small solids

def rrect(w, h, r, n=4):
    return np.array([(sx * (w / 2 - r) + r * math.cos(a), sy * (h / 2 - r) + r * math.sin(a))
                     for sx, sy, a0 in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3)) for a in a0 * math.pi / 2 + np.linspace(0, math.pi / 2, n)])


def ngon(r, n, phase=0.0):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False) + phase
    return np.stack([r * np.cos(a), r * np.sin(a)], 1)


def stack(secs, mat, axis=2):
    """A solid through outlines of the same point count, [(height, outline n x 2)...], along its local z (axis 1: along y)."""
    n = len(secs[0][1])
    V = np.vstack([np.column_stack([o, np.full(n, z)]) for z, o in secs])
    if axis == 1:
        V = V[:, [0, 2, 1]] * (1, 1, -1)
    F = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(secs) - 1) for i in range(n)]
    F += [tuple(range(n))[::-1], tuple(range((len(secs) - 1) * n, len(secs) * n))]
    return V, gr.face_out([(q, mat) for q in F], V, V.mean(0))


def join(parts):
    V, F = [], []
    b = 0
    for v, f in parts:
        V.append(v)
        F += [(tuple(b + i for i in q), m) for q, m in f]
        b += len(v)
    return np.vstack(V), F


def at_frame(part, B, p):
    return part[0] @ B.T + p, part[1]


def shift(part, d):
    return part[0] + np.array(d), part[1]


def jewel(r, n=8):
    """A cut crystal in a gold setting, lying on z = 0."""
    parts = [stack([(-0.0015, ngon(r * 1.34, 20)), (0.0022, ngon(r * 1.34, 20)), (0.0040, ngon(r * 1.22, 20)), (0.0046, ngon(r * 1.02, 20)), (0.0030, ngon(r * 0.9, 20))], GOLD),
             stack([(0.0015, ngon(r, n)), (0.0052, ngon(r, n)), (0.0052 + r * 0.26, ngon(r * 0.84, n, math.pi / n)), (0.0052 + r * 0.46, ngon(r * 0.52, n))], GEM)]
    for k in range(4):      # claws
        a = math.pi / 4 + k * math.pi / 2
        v, f = stack([(0.002, rrect(0.0030, 0.0050, 0.0010, 2)), (0.0052 + r * 0.16, rrect(0.0024, 0.0040, 0.0008, 2))], GOLD)
        v = v + (r * 0.98, 0, 0)
        parts.append((v @ np.array(((math.cos(a), math.sin(a), 0), (-math.sin(a), math.cos(a), 0), (0, 0, 1))), f))
    return join(parts)


def frame_at(n, up=(0, 0, 1.0)):
    z = unit(np.array(n, float))
    x = unit(np.cross(np.array(up, float), z))
    return np.stack([x, np.cross(z, x), z], 1)


def links(car, skin, P, N, scale, W=None, node=None):
    """A gold chain along P (normals N) through sombrero_mago's links."""
    keep = dict(sm.LINK)
    sm.LINK.update(step=keep["step"] * scale, long=keep["long"] * scale, wide=keep["wide"] * scale, r=keep["r"] * scale * 1.1)
    M = sm.Mesh()
    sm.chain(M, np.array(P), np.array(N))
    sm.LINK.update(keep)
    V = np.vstack(M.V)
    W = gr.nearest_w(skin, V) if W is None else np.tile(W, (len(V), 1))
    car.put(V, [(q, GOLD) for q in M.F], W, nodes=None if node is None else gr.rigid(car, node, len(V)))


def solid(car, part, W, p):
    car.knob(p, part[0], part[1], W)


def group_w(skin, **kw):
    W = np.zeros(len(skin.groups))
    for g, x in kw.items():
        W[skin.groups.index(g)] = x
    return W


def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    cj.mats = mats
    ob = cj.piece("bruja_%s_f" % NAMES[slot], "grulla", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, "Tela", "Ligera"
    if cfg is not None and slot in ("chest", "legs"):
        ob["semilla"], ob["variantes"] = cfg.get("seed", 0), seeds(slot)
    uv, own = np.full((len(ob.data.vertices), 3), -9.0), np.zeros(len(ob.data.vertices))
    off = sum(L.cl.n + len(L.bidx) for L in layers)
    for D in [D for D in decos if D.v]:
        u = getattr(D, "uv", None)
        if u is not None and len(u) == len(D.v) and len(u[0]) == 3:      # (guerrero_oso.Carrier's own are pairs)
            uv[off:off + len(D.v)] = u
        own[off:off + len(D.v)] = 1
        off += len(D.v)
    ob.data.attributes.new("uv_propia", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", uv.ravel())
    ob.data.attributes.new("propio", "FLOAT", "POINT").data.foreach_set("value", own)
    gr.own_uv(ob)
    return ob


def embroider(ob):
    """UVs of the embroidered cloth on the layers (the gloves' runes): after malla_ligera projects every face again."""
    me = ob.data
    layer = me.uv_layers.active.data
    x0, x1, w = RUNE_BOX
    for p in me.polygons:
        if p.material_index not in (RUNE, HANDR):
            continue
        q = np.array([me.vertices[v].co for v in p.vertices])
        if p.material_index == RUNE:
            a = np.arctan2(q[:, 1] - 0.026, q[:, 2] - 1.3425) * np.sign(q[:, 0].mean())
            a = np.where(a < a.max() - math.pi, a + 2 * math.pi, a)
            uv = np.stack([a / (2 * math.pi) + 0.5, (np.abs(q[:, 0]) - x0) / (x1 - x0)], 1)
        else:
            uv = np.stack([0.5 - (q[:, 1] - 0.012) / HAND_BOX[2] * np.sign(q[:, 0].mean()), (np.abs(q[:, 0]) - (HAND_BOX[0] + HAND_BOX[1]) / 2) / HAND_BOX[2] + 0.5], 1)
        for li, x in zip(p.loop_indices, uv):
            layer[li].uv = x


# ------------------------------------------------------------------ chest

def bust_fraction(skin, P):
    """Normalized bust projection [0..1] for body shape P relative to basis P0."""
    if P is skin.P0:
        return 0.0
    if not hasattr(skin, "_nip_pair"):
        torso = (skin.warm < 0.5) & (skin.wleg < 0.5)
        nips = []
        for sx in (1.0, -1.0):
            m = torso & (sx * skin.P0[:, 0] > 0.03) & (sx * skin.P0[:, 0] < 0.12) & (skin.P0[:, 2] > 1.15) & (skin.P0[:, 2] < 1.32)
            nips.append(int(np.flatnonzero(m)[np.argmin(skin.P0[m, 1])]))
        skin._nip_pair = tuple(nips)
    nl, nr = skin._nip_pair
    dy = 0.5 * ((skin.P0[nl, 1] - P[nl, 1]) + (skin.P0[nr, 1] - P[nr, 1]))
    return float(np.clip(dy / BUST_DY_MAX, 0.0, 1.0))


def v_tip_zc(z0, z1, w_top, tip_r=PLUNGE["tip_r"]):
    """Circle center height offset above z0 tangent to straight V sides."""
    k = w_top / (z1 - z0)
    return tip_r * math.sqrt(1.0 + k * k) / k, k


def v_half_width(z, z0, z1, w_top, tip_r=PLUNGE["tip_r"]):
    """Half-width of straight-sided V neckline with rounded bottom point of radius tip_r."""
    zc, k = v_tip_zc(z0, z1, w_top, tip_r)
    h_v = z - z0
    hw_line = np.where(
        h_v >= zc / (1.0 + k * k),
        np.minimum(k * h_v, w_top * 1.15),
        np.sqrt(np.maximum(0.0, tip_r ** 2 - (h_v - zc) ** 2)),
    )
    return np.where(h_v > zc - tip_r, hw_line, 0.0)


def filter_edging(E, keep_fn):
    """Keeps only boundary loops of a cj.edging Deco where keep_fn(loop_pts) is True."""
    kept = []
    for run in E.loops:
        pts = np.array([(E.G0[E.tri[i]] * E.bary[i][:, None]).sum(0) for i in run])
        if len(pts) and keep_fn(pts):
            kept.append(run)
    if not kept:
        return None
    E.loops = kept
    ok = {int(i) for run in E.loops for i in run}
    E.f = [f for f in E.f if E.v[f[0][0]][0] in ok]
    used = sorted({k for f in E.f for k in f[0]})
    mp = {k: i for i, k in enumerate(used)}
    E.v = [E.v[k] for k in used]
    E.f = [(tuple(mp[k] for k in q), m, tuple(mp[k] for k in ref), s) for q, m, ref, s in E.f]
    return E


class BodiceLayer(cj.Even):
    """Silk top layer that keeps the plunge V open on the closed top's bust bridge across all bust keys."""

    def __init__(self, *args, neck="sweetheart", hipf=0.0, z0_b=1.19, z1_b=1.28, closed_ref=None, **kwargs):
        self.neck = neck
        self.hipf = hipf
        self.z0_b = z0_b
        self.z1_b = z1_b
        self.closed_ref = closed_ref
        super().__init__(*args, **kwargs)

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if already or self.closed_ref is None or self.neck != "plunge":
            return G, wall
        G_ref, _ = self.closed_ref.shape(P, NP)
        G0 = G if self.base is None else self.base[0]
        bust_u = bust_fraction(self.skin, P)
        x0, y0, z0 = G0[:, 0], G0[:, 1], G0[:, 2]
        z0_b, z1 = self.z0_b, self.z1_b
        z0_t = z0_b - PLUNGE["drop_max"] * bust_u
        w_top = PLUNGE["w"] + PLUNGE["grow_w"] * bust_u
        x_out = lerp(PLUNGE["x_out"][0], PLUNGE["x_out"][1], sst(1.24, 1.32, z0))
        hw0 = np.where(z0 > z0_b, v_half_width(z0, z0_b, z1, PLUNGE["w"], PLUNGE["tip_r"]), 0.0)
        u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.02), 0.0, 1.0)
        z_above = np.where(z0 <= z1, lerp(z0_t, z1, (z0 - z0_b) / (z1 - z0_b)), z0)
        z_below = z0 + (z0_t - z0_b) * sst(PLUNGE["z_fade"][0], z0_b, z0)
        z_edge = np.where(z0 >= z0_b, z_above, z_below)
        z_t = lerp(z_edge, G[:, 2], sst(0.0, 0.85, u))
        x_edge = np.where(z_t > z0_t, v_half_width(z_t, z0_t, z1, w_top, PLUNGE["tip_r"]), 0.0)
        x_out_b = np.maximum(x_out, x_edge + 0.022)
        x_mon = lerp(x_edge, x_out_b, u)
        ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.25, 0.75, u))
        x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)
        w_front = (sst(0.02, -0.02, y0 + self.hipf)
                   * sst(PLUNGE["z_fade"][0], z0_b - 0.02, z0)
                   * (1.0 - sst(z1, PLUNGE["z_fade"][1], z0))
                   * (1.0 - sst(0.85, 1.0, u)))
        facing = sst(PLUNGE["face"][0], PLUNGE["face"][1], -bf.vnormals(G, self.cl.T)[:, 1])
        for _ in range(PLUNGE["face_smooth"]):      # (vertex by vertex, neighbours pulled apart and the skin came through between them)
            facing = np.bincount(self.cl.ei, facing[self.cl.ej], len(facing)) / self.cl.deg
        w_front = w_front * (1.0 - sst(PLUNGE["side_u"][0], PLUNGE["side_u"][1], u) * (1.0 - facing))
        ix = np.where(w_front > 1e-3)[0]
        if len(ix):
            bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G_ref], [tuple(t) for t in self.closed_ref.cl.T])
            G_prev = G
            G = G.copy()
            for i in ix:
                hit = bvh_ref.ray_cast(Vector((float(x_t[i]), -0.50, float(z_t[i]))), Vector((0.0, 1.0, 0.0)), 0.80)
                if hit[0] is not None:
                    tgt = np.array(hit[0])
                else:
                    loc, _, _, _ = bvh_ref.find_nearest(Vector((float(x_t[i]), float(G[i, 1]), float(z_t[i]))))
                    tgt = np.array(loc)
                G[i] += w_front[i] * (tgt - G[i])
            if P is not self.skin.P0:       # the V's pull let skin specks through the lower breast (hidden while the corset wrapped it)
                bvh_k = BVHTree.FromPolygons([tuple(q) for q in P], [tuple(t) for t in self.skin.T])
                for i in ix:
                    loc, n, fi, _ = bvh_k.find_nearest(Vector(G[i]))
                    if loc is None:
                        continue
                    if n.dot(Vector(NP[list(self.skin.T[fi])].sum(0))) < 0:      # face winding is not trusted: the skin normals are
                        n = -n
                    if (Vector(G[i]) - loc).dot(n) < self.ease:
                        G[i] = np.array(loc + n * self.ease)
                T, lim = self.cl.T, 0.7 * self.ease
                for _ in range(PLUNGE["face_rounds"]):      # and the middle of the triangles: between clear corners the skin came through
                    push, cnt = np.zeros_like(G), np.zeros(len(G))  # the lower breast in patches once the side silk stayed put
                    for f, c in enumerate(G[T].mean(1)):
                        loc, n, fi, _ = bvh_k.find_nearest(Vector(c))
                        if loc is None:
                            continue
                        if n.dot(Vector(NP[list(self.skin.T[fi])].sum(0))) < 0:
                            n = -n
                        d = (Vector(c) - loc).dot(n)
                        if d < lim:
                            push[T[f]] += np.array(n) * min(lim - d, PLUNGE["face_cap"])
                            cnt[T[f]] += 1
                    m = cnt > 0
                    if not m.any():
                        break
                    G[m] += push[m] / cnt[m][:, None]
            Nc = bf.vnormals(G, self.cl.T)
            wall = wall + (G[self.bidx] - G_prev[self.bidx])
            self.last = (G, Nc)
            if P is self.skin.P0:
                self.base = (G, Nc, wall)
        return G, wall


class CorsetLayer(cj.Even):
    """The corset's leather: on every bust key its front is a band from its bottom up to just under the breast (CORSET_SHELF),
    laid on that key's ribs; the cut's own outline on the basis and at the sides."""

    def __init__(self, *args, C=None, cfg=None, **kwargs):
        self.C, self.cfg, self.cover = C, cfg, None
        super().__init__(*args, **kwargs)

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if P is self.skin.P0 or already or self.base is None:
            return G, wall
        C, S, skin = self.C, CORSET_SHELF, self.skin
        is_crop = self.cfg["top"] in ("crop", "bustier")
        nS, nH = C.M["nipS"], C.M["nipH"]
        G0 = self.base[0]
        a, h, bt = C.torso(G0)
        ax_y = -C.M["hipf"]
        phi = lambda Q: np.arctan2(np.abs(Q[:, 0]), ax_y - Q[:, 1])       # noqa: E731  (0 front, pi back, round the torso's axis)
        f0 = phi(G0)
        w = 1 - sst(S["back"][0], S["back"][1], f0)
        ix = np.where(w > 1e-3)[0]
        blend = sst(0.0, S["full"], bust_fraction(skin, P))
        if not len(ix) or blend <= 0:
            return G, wall
        # the breast's lowest point per column round the axis: the lowest skin vertex this key moves
        P0 = skin.P0
        moved = (np.linalg.norm(P - P0, axis=1) > S["moved"]) & (skin.warm < 0.3)
        fp = phi(P0)
        pgrid = np.arange(0.0, math.pi + 1e-6, S["bin"])
        low = np.array([P[moved & (np.abs(fp - g) < 0.6 * S["bin"]), 2].min(initial=9.0) for g in pgrid])
        low = np.where(low > 8.0, 9.0, low - S["margin"])
        low[1:-1] = np.minimum(low[1:-1], 0.5 * (low[:-2] + low[2:]))       # (a column the bins missed)
        for _ in range(len(pgrid)):     # past the breast the top climbs back at a set slope, behind it, not onto it
            low = np.minimum(low, np.minimum(np.r_[9.0, low[:-1]], np.r_[low[1:], 9.0]) + S["ramp"] * S["bin"])
        grid = np.arange(0.0, 0.20, 0.01)
        S_ = CORSET
        top_b = C.z(lerp(lerp(S_["dip"], S_["cup"], sst(0, nS * 0.90, a)), S_["side"], sst(nS * 1.3, nS * 1.85, a)))
        bot_b = C.z((CROP_BOT if is_crop else S_["bot"]) + (CROP_POINT if is_crop else S_["point"]) * np.exp(-(a / 0.045) ** 2) * (1 - bt))
        top_n = lerp(top_b, np.minimum(top_b, np.interp(f0, pgrid, low)), blend)
        bvh_s = None
        if self.cover is not None:      # the silk's bottom edge on this key: the leather stays over it
            L = self.cover
            keep = cj.bf.EASE, cj.bf.FACE_EASE     # Even.shape leaves its ease in these globals: the silk's 2.4 mm left skin specks
            Gs, _ = L.shape(P, NP)
            cj.bf.EASE, cj.bf.FACE_EASE = keep
            hs = C.torso(L.base[0])[1]
            e = L.bidx[(hs[L.bidx] < TOP["bot"] + 0.05) & (L.base[0][L.bidx, 1] < 0)]
            ae = np.abs(L.base[0][e, 0])        # binned by the basis x like the corset's own a (the bust spreads the keyed silk sideways)
            edge = np.array([Gs[e[np.abs(ae - g) < 0.01], 2].min(initial=-9.0) for g in grid])
            re = np.linalg.norm(Gs[e, :2] - np.array((0.0, -C.M["hipf"])), axis=1)
            fe = phi(L.base[0][e])        # (by angle: binned by |x| the front's radius pushed the sides out)
            redge = np.array([re[np.abs(fe - g) < 0.6 * S["bin"]].max(initial=0.0) for g in pgrid])
            top_n = np.maximum(top_n, np.interp(a, grid, edge) + S["overlap"])
            bvh_s = BVHTree.FromPolygons([tuple(q) for q in Gs], [tuple(t) for t in L.cl.T])
        bot_n = np.minimum(bot_b, top_n - S["min_h"])
        u = np.clip((G0[:, 2] - bot_b) / np.maximum(top_b - bot_b, 1e-4), 0.0, 1.0)
        z_t = G0[:, 2] + w * (bot_n + u * (top_n - bot_n) - G0[:, 2])
        # laid on this key's skin at the basis' distance from it, along the line from the torso's axis
        bvh0 = getattr(self, "_bvh0", None)
        if bvh0 is None:
            bvh0 = self._bvh0 = BVHTree.FromPolygons([tuple(q) for q in P0], [tuple(t) for t in skin.T])
        bvh = BVHTree.FromPolygons([tuple(q) for q in P], [tuple(t) for t in skin.T])
        ax = np.array((0.0, -C.M["hipf"]))
        G_prev, G = G, G.copy()
        for i in ix:
            d = G0[i, :2] - ax
            d = Vector((d[0], d[1], 0.0)).normalized()
            hit0 = bvh0.ray_cast(Vector((ax[0], ax[1], G0[i, 2])), d, 0.5)
            hit = bvh.ray_cast(Vector((ax[0], ax[1], z_t[i])), d, 0.5)
            if hit0[0] is None or hit[0] is None:
                continue
            off = (Vector(G0[i]) - hit0[0]).length
            n = hit[1] if hit[1].dot(d) > 0 else -hit[1]
            tgt = np.array(hit[0] + n * off)
            if bvh_s is not None:       # outside the silk at that height
                o = Vector((ax[0], ax[1], float(tgt[2])))
                hs_ = bvh_s.ray_cast(o, d, 0.5)
                r_s = (hs_[0] - o).length + S["clear"] if hs_[0] is not None else 0.0
                r_c = (Vector(tgt) - o).length
                if r_s > r_c:
                    tgt = tgt + np.array(d) * (r_s - r_c)
                    r_c = r_s
                r_h = float(np.interp(f0[i], pgrid, redge)) + S["clear"]       # its top leans out to the silk's hem: the breast sits on
                if r_h > r_c:                                                # it (a strip of skin showed under the breast between them)
                    tgt = tgt + np.array(d) * (r_h - r_c) * sst(S["lean"][0], S["lean"][1], u[i])
            G[i] = G_prev[i] + w[i] * (tgt - G_prev[i])
        assert np.isfinite(G).all()
        wall = wall + (G[self.bidx] - G_prev[self.bidx])
        self.last = (G, bf.vnormals(G, self.cl.T))
        return G, wall


def cut_top(C, cfg=None, dip_override=None):
    neck = (cfg or BASE_CHEST)["neck"]
    dip = TOP["dip"] if dip_override is None else dip_override
    z0_p, z1_p = C.z(PLUNGE["bot"]), C.z(PLUNGE["top"])
    zc_p, _ = v_tip_zc(z0_p, z1_p, PLUNGE["w"], PLUNGE["tip_r"])

    def d(P, w):
        a, h, bt = C.torso(P)
        nS, nH = C.M["nipS"], C.M["nipH"]
        top = lerp(dip, TOP["cup"], sst(0, nS * 0.85, a))
        top = lerp(top, TOP["side"], sst(nS * 1.35, nS * 1.9, a))
        top = lerp(top, 0.70, bt)
        dd = np.minimum(top - h, h - TOP["bot"]) * nH
        if neck == "plunge" and dip_override is None:
            hw_front = np.where(P[:, 2] - z0_p > zc_p - PLUNGE["tip_r"], v_half_width(P[:, 2], z0_p, z1_p, PLUNGE["w"], PLUNGE["tip_r"]), -0.05)
            dd = np.minimum(dd, a - lerp(hw_front, -0.05, bt))
        return cl.no_limbs(dd, w)
    return d


def top_folds(C, cfg=None):
    neck = (cfg or BASE_CHEST)["neck"]
    dip = PLUNGE["bot"] if neck == "plunge" else TOP["dip"]

    def extra(G):
        a, h, bt = C.torso(G)
        nH = C.M["nipH"]
        top = lerp(lerp(dip, TOP["cup"], sst(0, C.M["nipS"] * 0.85, a)), TOP["side"], sst(C.M["nipS"] * 1.35, C.M["nipS"] * 1.9, a))
        d = (top - h) * nH
        ang = np.arctan2(G[:, 0], -(G[:, 1] + C.M["hipf"]))
        o = 0.0022 * np.exp(-(d / 0.022) ** 2) * (0.5 + 0.5 * np.sin(46 * ang + 1.4 * np.sin(7 * ang)))     # gathered on its drawstring
        for s in (1, -1):       # drawn toward the cleavage and the side
            for p, q, w, t in (((0.012, 1.262), (0.075, 1.232), 0.006, 0.0016), ((0.012, 1.245), (0.060, 1.212), 0.006, 0.0014), ((0.128, 1.262), (0.085, 1.222), 0.006, 0.0014)):
                o += gr.ridge(G, (s * p[0], p[1]), (s * q[0], q[1]), w, t)
        return o * (1 - bt)
    return extra


def cut_corset(C, cfg=None):
    S = CORSET
    cfg = cfg or BASE_CHEST
    top_mode, back_mode = cfg["top"], cfg["back"]
    is_bustier = top_mode == "bustier"
    is_crop = top_mode in ("crop", "bustier")
    dip = BUSTIER["dip"] if is_bustier else S["dip"]
    cup = BUSTIER["cup"] if is_bustier else S["cup"]
    side = BUSTIER["side"] if is_bustier else S["side"]
    cup_k = 0.82 if is_bustier else 0.90
    bot_h = CROP_BOT if is_crop else S["bot"]
    pt_h = CROP_POINT if is_crop else S["point"]
    if back_mode == "bare":
        b_lo = b_hi = BACK_BARE["crop"] if is_crop else BACK_BARE["full"]
    else:
        b_lo = CROP_BACK_LACED if is_crop else S["back"]
        b_hi = S["wing"]

    def d(P, w):
        a, h, bt = C.torso(P)
        nS, nH = C.M["nipS"], C.M["nipH"]
        front = lerp(lerp(dip, cup, sst(0, nS * cup_k, a)), side, sst(nS * 1.3, nS * 1.85, a))
        back = lerp(b_lo, b_hi, sst(S["u"][0], S["u"][1], a))
        bot = bot_h + pt_h * np.exp(-(a / 0.045) ** 2) * (1 - bt)
        dd = np.minimum(lerp(front, back, bt) - h, h - bot) * nH
        if is_bustier:
            dz = P[:, 2] - C.z(1.0)
            ell = np.hypot((a - nS) / BUSTIER["cup_rx"], dz / np.where(dz > 0, BUSTIER["cup_up"], BUSTIER["cup_lo"]))
            d_cup = np.where(bt < 0.5, (1.0 - ell) * BUSTIER["cup_rx"] + BUSTIER["cup_cover"], -0.05)
            dd = np.maximum(dd, d_cup)
        return cl.no_limbs(dd, w)
    return d


def bones(L, C, angles, cfg=None):
    """Whalebones in their channels: rounded strips up the corset."""
    cfg = cfg or BASE_CHEST
    is_crop = cfg["top"] in ("crop", "bustier")
    is_bustier = cfg["top"] == "bustier"
    bot_h = CROP_BOT if is_crop else CORSET["bot"]
    G, T = L.base[0], L.cl.T
    bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
    D = gr.Pad(L)
    c = np.array((0.0, -C.M["hipf"]))
    for t0 in angles:
        z_hi = C.z(BUSTIER["bone_max"] if (is_bustier and abs(t0) < 1.0) else 1.04)
        rows = []
        for z in np.linspace(C.z(bot_h) - 0.020, z_hi, 46):
            row = []
            for dx in (-1.0, -0.55, 0.0, 0.55, 1.0):
                t = t0 * (1 - 0.10 * math.exp(-((z - 1.08) / 0.06) ** 2)) + dx * BONE_W / 0.11
                hit = bvh.ray_cast(Vector((c[0], c[1], z)), Vector((math.sin(t), -math.cos(t), 0)), 0.4)
                row.append(None if hit[0] is None else np.array(hit[0]))
            if all(q is not None for q in row):
                rows.append(np.array(row))
            elif rows:
                break
        if len(rows) < 6:
            continue
        rows = rows[1:-3]       # (off the edges' piping)
        P = np.stack(rows)
        for _ in range(6):
            P[1:-1] = 0.5 * P[1:-1] + 0.25 * (P[2:] + P[:-2])
        prof = np.array((-0.0007, BONE_T * 0.75, BONE_T, BONE_T * 0.75, -0.0007))
        off = np.tile(prof, (len(P), 1))
        off[[0, -1]] = -0.0007
        D.grid(P, off, EDGE)
    return D.bind()


def surface(bvh, N, T, G, p):
    loc, _, f, _ = bvh.find_nearest(Vector(p))
    return np.array(loc), unit((N[T[f]] * bf.bary_of(G, T[f], np.array(loc))[:, None]).sum(0))


def taut(skin, a, b, n, h, sag=0.0):
    """A cord pulled from a to b over the skin: straight, but never nearer than h."""
    P = np.array([lerp(a, b, u) for u in np.linspace(0, 1, n)])
    P[:, 2] -= sag * 4 * np.linspace(0, 1, n) * (1 - np.linspace(0, 1, n))
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    for _ in range(4):
        for i in range(n):
            loc, nn, _, _ = bvh.find_nearest(Vector(P[i]))
            d = (P[i] - np.array(loc)) @ np.array(nn)
            if d < h:
                P[i] += np.array(nn) * (h - d)
        P[1:-1] = 0.6 * P[1:-1] + 0.2 * (P[2:] + P[:-2])
    return P


def back_lace(car, D, L, C, skin, cfg=None):
    """The cord crossed over the bare back, between gold eyelets on the corset's wings."""
    cfg = cfg or BASE_CHEST
    if cfg["back"] == "bare":
        return
    lace = BACK_LACE if cfg["top"] == "full" else CROP_BACK_LACE
    G, N, T = L.base[0], L.base[1], L.cl.T
    c = np.array((0.0, -C.M["hipf"]))
    eye = {}
    for u in np.linspace(*lace):
        z = C.z(u)
        for s in (1, -1):       # the innermost leather at this height, 7 mm in from its edge
            best = None
            for a in np.linspace(0.02, 1.4, 160):
                t = math.pi - s * a
                hit = D.bvh.ray_cast(Vector((c[0], c[1], z)), Vector((math.sin(t), -math.cos(t), 0)), 0.4)
                if hit[0] is not None:
                    best = a + 0.0075 / hit[3]
                    break
            t = math.pi - s * best
            run = max(D.ring((c[0], c[1], z), (0, 0, 1), t - 0.02, t + 0.02, 3), key=lambda q: len(q[0]))[0]
            D.stud(run[1], 0.0046, 0.0022, GOLD, m=10)
            hit = D.bvh.ray_cast(Vector((c[0], c[1], z)), Vector((math.sin(t), -math.cos(t), 0)), 0.4)
            eye[u, s] = np.array(hit[0]) + np.array((math.sin(t), -math.cos(t), 0)) * 0.0030
    us = list(np.linspace(*lace))

    def cord(a, b, h, r=0.0019):
        P = taut(skin, a, b, 17, h)
        V, F, o = gr.tube(P, r, 6)
        car.put(V, gr.face_out([(q, CORD) for q in F], V, o), gr.nearest_w(skin, V))
    for u0, u1 in zip(us, us[1:]):
        cord(eye[u0, 1], eye[u1, -1], 0.0030)
        cord(eye[u0, -1], eye[u1, 1], 0.0064)
    cord(eye[us[0], 1], eye[us[0], -1], 0.0040)
    cord(eye[us[-1], 1], eye[us[-1], -1], 0.0040)
    p = (eye[us[0], 1] + eye[us[0], -1]) / 2        # tied under the last crossing
    loc, n = surface(BVHTree.FromPolygons([tuple(q) for q in G], [tuple(t) for t in T]), N, T, G, p - (0, 0, 0.012))
    gr.bow(car, loc + n * 0.0040, n, 0.034, gr.nearest_w(skin, loc[None, :])[0], CORD, (0.085, 0.070))


def arm_radius(skin, C, side, xs, phis):
    """Skin radius round the upper arm's axis at x (T pose), angle 0 on top, + to the back."""
    T = skin.T[(skin.P0[skin.T][:, :, 0] * side > 0.10).all(1) & (skin.warm[skin.T] > 0.3).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in T])
    U, E = C.B["UpperArm"], C.B["LowerArm"]
    R = np.zeros((len(phis), len(xs)))
    A = np.zeros((len(xs), 3))
    for j, x in enumerate(xs):
        A[j] = lerp(U, E, (x - U[0]) / (E[0] - U[0]))
        A[j, 0] = side * x
        for i, f in enumerate(phis):
            hit = bvh.ray_cast(Vector(A[j]), Vector((0, math.sin(f), math.cos(f))), 0.12)
            R[i, j] = hit[3] if hit[0] is not None else 0.040
    for _ in range(3):
        R = 0.5 * R + 0.25 * (np.roll(R, 1, 0) + np.roll(R, -1, 0))
    return A, R


def sleeves(car, skin, C, cfg=None):
    """Loose puffed sleeves (puff base, off_shoulder slid down with a back-of-arm band, or none)."""
    cfg = cfg or BASE_CHEST
    mode = cfg["sleeves"]
    if mode == "none":
        return
    S = SLEEVE
    xa, xb, xc, xd, xe, xf = SLEEVE_OFF["x"] if mode == "off_shoulder" else S["x"]
    puff_l = S["puff"][0] if cfg["cape"] == "on" else S["puff"][1]
    xs = np.concatenate([[xa], [xa + 0.4 * (xb - xa), xb, (xb + xc) / 2, xc], np.linspace(xc, xd, S["rows"])[1:], [(xd + xe) / 2, xe, xe + 0.5 * (xf - xe), xf]])
    phis = np.linspace(-math.pi, math.pi, S["n"], endpoint=False)
    for side in (1, -1):
        A, R = arm_radius(skin, C, side, xs, phis)
        G = np.zeros((S["n"], len(xs), 3))
        for i, f in enumerate(phis):
            outer = 0.16 + 0.84 * (0.5 + 0.5 * math.cos(f)) ** 0.8
            for j, x in enumerate(xs):
                u = np.clip((x - xc) / (xd - xc), 0, 1)
                off = 0.0036 + (puff_l if side > 0 else S["puff"][1]) * outer * math.sin(math.pi * u ** S["skew"]) ** 0.72
                ends = math.exp(-(u / 0.16) ** 2) + math.exp(-((1 - u) / 0.16) ** 2)
                if 0 < u < 1:
                    off += 0.0060 * (0.35 + 0.65 * outer) * ends * math.sin(17 * f + 1.3 * math.sin(3 * f)) * min(1.0, 6 * u, 6 * (1 - u))
                    off += 0.0052 * outer * math.sin(math.pi * u) * math.sin(6 * f + 3.2 * u + 1.2 * math.sin(2 * f + side))
                    off += S["gather"][1] * (0.4 + 0.6 * outer) * math.sin(math.pi * u) ** 0.5 * math.sin(S["gather"][0] * f + 0.7 * math.sin(2 * f))
                    off = max(off, S["floor"])
                fr = np.clip((xb - x) / (xb - xa), 0, 1) + np.clip((x - xe) / (xf - xe), 0, 1)       # the frills
                off += fr * (0.0050 + 0.0036 * math.sin(13 * f + 0.8 * math.sin(4 * f)))
                if xb - 1e-6 <= x <= xc + 1e-6 or xd - 1e-6 <= x <= xe + 1e-6:
                    off += 0.0010
                r = R[i, j] + off
                G[i, j] = A[j] + np.array((0, math.sin(f), math.cos(f))) * r
        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - A[None]) * N).sum() < 0:
            N = -N
        V, F, _ = gu.shell(G, N, 0.0015, SILK, closed=True, inner=4)
        nv = len(xs)
        jb = {j for j, x in enumerate(xs) if xb - 1e-6 <= x < xc - 1e-6 or xd - 1e-6 <= x < xe - 1e-6}
        F2 = []
        for q, m in F:
            js = [k % nv for k in q]
            F2.append((q, CORD if min(js) in jb and max(js) == min(js) + 1 and max(q) < S["n"] * nv else m))
        F2 = [(q, m) for q, m in gr_outward(F2, V, np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)]))]
        W = gr.nearest_w(skin, V, side)
        for k, g in enumerate(skin.groups):     # the puff hangs from the upper arm (its folds caught the ribs' and the forearm's weights)
            if "UpperArm" not in g:
                W[:, k] *= 0.0
        W[W.sum(1) < 1e-3, skin.groups.index(("Left" if side > 0 else "Right") + "UpperArm")] = 1.0
        W /= W.sum(1)[:, None]
        car.put(V, F2, W)
        j = int(np.argmin(np.abs(xs - (xd + xe) / 2)))      # a crystal on the cuff
        i = int(np.argmin(np.abs(phis)))
        p, n = G[i, j], N[i, j]
        solid(car, at_frame(jewel(0.0062, 6), frame_at(n, (side, 0, 0)), p), W[i * nv + j], p)

        if mode == "off_shoulder":
            nb_p, nb_r = SLEEVE_OFF["band_n"], SLEEVE_OFF["band_rows"]
            xs_b = np.linspace(SLEEVE_OFF["band_x"][0] - 0.02, SLEEVE_OFF["band_x"][1] + 0.02, 16)
            phis_b = np.linspace(SLEEVE_OFF["band_phi"][0], SLEEVE_OFF["band_phi"][1], nb_p)
            _, R_b = arm_radius(skin, C, side, xs_b, phis_b)
            U, E = C.B["UpperArm"], C.B["LowerArm"]
            G_b = np.zeros((nb_p, nb_r, 3))
            A_b = np.zeros((nb_p, nb_r, 3))
            for i_b, f_b in enumerate(phis_b):
                u_f = i_b / (nb_p - 1)
                xc_f = lerp(SLEEVE_OFF["band_x"][1], SLEEVE_OFF["band_x"][0], sst(0.0, 1.0, u_f))
                for j_b, s_r in enumerate(np.linspace(-1.0, 1.0, nb_r)):
                    x_b = xc_f + s_r * SLEEVE_OFF["band_half_w"]
                    a_pt = lerp(U, E, (x_b - U[0]) / (E[0] - U[0]))
                    a_pt[0] = side * x_b
                    r_b = float(np.interp(x_b, xs_b, R_b[i_b])) + SLEEVE_OFF["band_ease"]
                    A_b[i_b, j_b] = a_pt
                    G_b[i_b, j_b] = a_pt + np.array((0.0, math.sin(f_b), math.cos(f_b))) * r_b
            N_b = gu.grid_normals(G_b)
            if ((G_b - A_b) * N_b).sum() < 0:
                N_b = -N_b
            V_b, F_b, _ = gu.shell(G_b, N_b, SLEEVE_OFF["band_thick"], SILK, closed=False)
            o_b = nb_p * nb_r
            F_b2 = []
            for q, m in F_b:
                inner_b = [k >= o_b for k in q]
                js = [(k % o_b) % nb_r for k in q]
                if any(inner_b) and not all(inner_b):
                    m = CORD
                elif not any(inner_b) and (max(js) == 1 or min(js) == nb_r - 2):
                    m = CORD
                F_b2.append((q, m))
            F_b2 = gr_outward(F_b2, V_b, np.vstack([N_b.reshape(-1, 3), -N_b.reshape(-1, 3)]))
            W_b = gr.nearest_w(skin, V_b, side)
            for k, g in enumerate(skin.groups):
                if "UpperArm" not in g and "Shoulder" not in g:
                    W_b[:, k] = 0.0
            W_b[W_b.sum(1) < 1e-4, skin.groups.index(("Left" if side > 0 else "Right") + "UpperArm")] = 1.0
            W_b /= W_b.sum(1)[:, None]
            car.put(V_b, F_b2, W_b)


def gr_outward(F, V, N):
    """Each face turned to its vertices' normals."""
    return [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ N[list(q)].sum(0) >= 0 else q[::-1], m) for q, m in F]


def pose_v(V, W, M):
    A = np.einsum("ng,gij->nij", W / W.sum(1)[:, None], M)
    return np.einsum("nij,nj->ni", A, np.hstack([V, np.ones((len(V), 1))]))[:, :3]


def cape(car, skin, C, body, rig):
    """Half cape over her left shoulder, falling behind the arm (over it, a raised arm threw it up as a disc): the hull of the body with the
    arms down, evened, with folds; designed there and taken to the T pose."""
    S = CAPE
    P = gu.posed(body, rig, fp.arms_down)
    M = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()
    low = (skin.warm > 0.5) & (P[:, 2] < 1.295)
    polys, pts = [tuple(t) for t in skin.T if not low[t].any()], [tuple(p) for p in P]
    bvh = BVHTree.FromPolygons(pts, polys)
    c = np.array(S["c"])
    zs = np.arange(1.445, 0.86, -0.004)
    ts = np.linspace(S["t"][0], S["t"][1], S["nu"])
    R = np.zeros((len(zs), len(ts)))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            d = Vector((math.sin(t), -math.cos(t), 0))
            hit = bvh.ray_cast(Vector((c[0], c[1], z)) + d * 0.40, -d, 0.40)
            R[i, j] = 0.40 - hit[3] if hit[0] is not None else 0.0
            if i:
                R[i, j] = max(R[i, j], R[i - 1, j] - 0.0002)
    for _ in range(10):         # hull round and evened (no dent between the arm and the back)
        R[:, 1:-1] = np.maximum(R[:, 1:-1], (R[:, 2:] + R[:, :-2]) / 2)
    for _ in range(6):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], 0.5 * R[:, 1:-1] + 0.25 * (R[:, 2:] + R[:, :-2]))
        R[1:-1] = np.maximum(R[1:-1], (R[2:] + R[:-2]) / 2)
    R = R + S["ease"]
    nu, nv = len(ts), S["nv"]
    hemx = (0, 0.25, 0.50, 0.75, 1.0), (1.000, 0.960, 0.935, 0.915, 0.985)
    vs = np.concatenate([np.linspace(0, 1, 161)])
    prof = np.zeros((nu, 161, 2))       # (r, z) down the hull at every angle, to the hem
    for j in range(nu):
        x = j / (nu - 1)
        hem = np.interp(x, *hemx) + 0.030 * abs(math.sin(math.pi * 3.5 * x + 0.4))       # irregular points
        sel = zs >= hem - 0.004
        pr = np.stack([R[sel, j], zs[sel]], 1)
        pr = pr[int(np.argmax((pr[:, 0] >= S["r0"]) | (pr[:, 1] <= 1.372))):]      # (the back is nearer the axis than r0)
        q = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(pr, axis=0).T))])
        prof[j] = np.stack([np.interp(vs * q[-1], q, pr[:, k]) for k in (0, 1)], 1)
    G = np.zeros((nu, nv, 3))
    for j in range(nu):
        x = j / (nu - 1)
        L = 0.40
        vv = np.concatenate([np.linspace(0, 1 - STRIP_V / L, nv - 1), [1.0]])
        for k, v in enumerate(vv):      # both edges sweep away from the bust and the spine on the way down
            t = lerp(ts[0] + S["sweep"][0] * sst(0.02, 0.34, v), ts[-1] + S["sweep"][1] * v ** 1.2, x)
            f = (t - ts[0]) / (ts[-1] - ts[0]) * (nu - 1)
            i = min(int(f), nu - 2)
            r_, z_ = lerp(prof[i, int(round(v * 160))], prof[i + 1, int(round(v * 160))], f - i)
            r_ += 0.055 * v ** 1.6
            G[j, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)

    def normals(G):
        N = gu.grid_normals(G)
        return N if ((G - np.array((c[0], c[1], 1.15))) * N).sum() > 0 else -N

    def out_of(G, h):       # off the hull along the cloth's own normals, evened (point by point it crumpled)
        e = np.zeros((nu, nv))
        for i in range(nu):
            for k in range(nv):
                loc, nn, _, d = bvh.find_nearest(Vector(G[i, k]))
                if d < 0.05:
                    e[i, k] = np.clip(h - (G[i, k] - np.array(loc)) @ np.array(nn), 0, 0.006)     # (at the cut arm's edge the normals look aside)
        for q in range(9):
            a = np.pad(e, 1, mode="edge")
            m = 0.25 * (a[2:, 1:-1] + a[:-2, 1:-1] + a[1:-1, 2:] + a[1:-1, :-2])
            e = np.maximum(e, m) if q < 5 else 0.5 * e + 0.5 * m
        return G + normals(G) * e[..., None]
    for k_ in range(4):
        for _ in range(4):
            H = G.copy()
            H[1:-1, 1:-2] = 0.4 * G[1:-1, 1:-2] + 0.15 * (G[2:, 1:-2] + G[:-2, 1:-2] + G[1:-1, 2:-1] + G[1:-1, :-3])
            G = H
            G[0, 1:-1] = 0.5 * G[0, 1:-1] + 0.25 * (G[0, 2:] + G[0, :-2])
            G[-1, 1:-1] = 0.5 * G[-1, 1:-1] + 0.25 * (G[-1, 2:] + G[-1, :-2])
            G[1:-1, 0] = 0.5 * G[1:-1, 0] + 0.25 * (G[2:, 0] + G[:-2, 0])
        G = out_of(G, 0.0080)
    N = gu.grid_normals(G)
    ax = np.array((c[0], c[1], 1.15))
    if ((G - ax) * N).sum() < 0:
        N = -N
    x, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing="ij")
    fold = 0.5 + 0.5 * np.sin(2 * math.pi * 5.0 * (x + 0.018 * np.sin(5.0 * x * math.pi)) + 0.9 * np.sin(3.1 * v))
    amp = 0.0200 * sst(0.12, 0.95, v)
    near = 0.0040 * sst(0.0, 0.08, x) * np.exp(-(x / 0.22) ** 2) * sst(0.02, 0.16, v) * np.exp(-(v / 0.45) ** 2) * (0.5 + 0.5 * np.sin(2 * math.pi * 8 * x))       # gathered into the brooch
    G = G + N * (amp * fold ** 1.5 + near)[..., None]
    G = out_of(G, 0.0060)
    N = gu.grid_normals(G)
    if ((G - ax) * N).sum() < 0:
        N = -N
    W = cl.nearest_weights(skin, P, G.reshape(-1, 3))
    Lu = skin.groups.index("LeftUpperArm")
    chest = [i for i, g in enumerate(skin.groups) if g in ("Chest", "UpperChest", "Spine")]
    for i, g in enumerate(skin.groups):
        if i != Lu and (g.startswith("Left") and ("Arm" in g or "Hand" in g or any(f in g for f in cl.FINGERS)) or "Leg" in g or g == "Hips"):
            W[:, Lu if "Leg" not in g and g != "Hips" else chest[0]] += W[:, i]
            W[:, i] = 0
        elif g.startswith("Right"):
            W[:, chest[-1]] += W[:, i]
            W[:, i] = 0
    W = W.reshape(nu, nv, -1)
    k = W[..., Lu] * sst(0.16, 0.40, v)      # only the shoulder's own part goes with the arm
    W[..., Lu] -= k
    W[..., chest[-1]] += k
    for _ in range(40):
        a = np.pad(W, ((1, 1), (1, 1), (0, 0)), mode="edge")
        W = 0.4 * W + 0.15 * (a[2:, 1:-1] + a[:-2, 1:-1] + a[1:-1, 2:] + a[1:-1, :-2])
    W = W / W.sum(2)[..., None]
    V, F, _ = gu.shell(G, N, S["t_thick"], CLOTH, closed=False)
    o = nu * nv
    F2 = []
    for q, m in F:
        inner = [k >= o for k in q]
        js, is_ = [(k % o) % nv for k in q], [(k % o) // nv for k in q]
        if all(inner):
            m = LINING
        elif not any(inner):
            m = BORDER if min(js) >= nv - 2 else CORD if min(is_) == 0 and max(is_) == 1 or min(is_) == nu - 2 or min(js) == 0 and max(js) == 1 else CLOTH
        else:
            m = CORD
        F2.append((q, m))
    # the rim columns and the top row are a narrow binding
    for (a, b), w in (((0, 1), 0.007), ((nu - 1, nu - 2), 0.007)):
        d = V[b * nv:(b + 1) * nv] - V[a * nv:(a + 1) * nv]
        V[b * nv:(b + 1) * nv] = V[a * nv:(a + 1) * nv] + d / np.linalg.norm(d, axis=1)[:, None] * w
        V[o + b * nv:o + (b + 1) * nv] = V[b * nv:(b + 1) * nv] - N[b] * S["t_thick"]
    idx = np.arange(nu) * nv
    d = V[idx + 1] - V[idx]
    V[idx + 1] = V[idx] + d / np.linalg.norm(d, axis=1)[:, None] * 0.009
    V[o + idx + 1] = V[idx + 1] - N[:, 1] * S["t_thick"]
    W2 = np.tile(W.reshape(-1, W.shape[2]), (2, 1))
    assert np.isfinite(V).all() and np.isfinite(W2).all(), "capa"
    hem = G[:, -1]
    arc = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(hem, axis=0), axis=1))]) / STRIP_U
    uv = np.full((2 * o, 3), -9.0)
    uv[idx + nv - 1] = np.stack([arc, np.zeros(nu), np.zeros(nu)], 1)
    uv[idx + nv - 2] = np.stack([arc, np.ones(nu), np.zeros(nu)], 1)
    free = np.tile(sst(0.14, 1.0, v).ravel(), 2)
    car.put(gu.unpose(V, W2, M), gr_outward(F2, V, np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])), W2, free=free, uv=uv)
    # brooch on the front end
    i, k = 4, 2
    p, n, Wp = G[i, k] + N[i, k] * 0.002, unit(N[i, k] + np.array((0, -0.6, 0))), W[i, k]
    part = at_frame(jewel(0.0150, 8), frame_at(n), p)
    for s in (-1, 1):       # two gold leaves beside it
        o = np.array([(0.0165 * math.cos(q), 0.0062 * math.sin(q) * abs(math.sin(q)) ** 0.5) for q in np.linspace(0, 2 * math.pi, 16, endpoint=False)])
        leaf_ = stack([(0.0, o), (0.0016, o), (0.0036, o * (0.80, 0.12))], GOLD)
        B = frame_at(n) @ np.array(((math.cos(0.45), -s * math.sin(0.45), 0), (s * math.sin(0.45), math.cos(0.45), 0), (0, 0, 1)))
        part = join([part, at_frame(shift(leaf_, (s * 0.028, 0, -0.0005)), B, p)])
    drop = join([shift(stack([(0.0, ngon(0.0012, 6)), (0.012, ngon(0.0058, 6)), (0.018, ngon(0.0058, 6)), (0.026, ngon(0.0010, 6))], GEM, 1), (0, -0.026, 0.0065)),
                 shift(stack([(0.022, ngon(0.0040, 8)), (0.030, ngon(0.0030, 8))], GOLD, 1), (0, -0.026, 0.0065))])
    part = join([part, at_frame(shift(drop, (0, -0.022, 0)), frame_at(n), p)])
    V1 = gu.unpose(part[0], np.tile(Wp, (len(part[0]), 1)), M)
    car.knob(gu.unpose(p[None], Wp[None], M)[0], V1, part[1], Wp)
    pb = gu.unpose((G[-3, 2] + N[-3, 2] * 0.0015)[None], W[-3, 2][None], M)[0]
    return gu.unpose(p[None], Wp[None], M)[0], pb, (G, N)


def on_skin(skin, pts, h, front):
    """Points (x, z) laid on the skin from the front or the back, h over it: path and normals."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    s = -1 if front else 1
    P, N = [], []
    for x, z in pts:
        hit = bvh.ray_cast(Vector((x, s * 0.5, z)), Vector((0, -s, 0)), 0.8)
        P.append(np.array(hit[0]))
        N.append(np.array(hit[1]))
    P, N = np.array(P), np.array(N)
    for _ in range(4):
        P[1:-1] = 0.5 * P[1:-1] + 0.25 * (P[2:] + P[:-2])
        N[1:-1] = 0.5 * N[1:-1] + 0.25 * (N[2:] + N[:-2])
    N /= np.linalg.norm(N, axis=1)[:, None]
    return P + N * h, N


def swag(a, b, sag, n=40):
    u = np.linspace(0, 1, n)
    return [(lerp(a[0], b[0], x), lerp(a[1], b[1], x) - sag * 4 * x * (1 - x)) for x in u]


def chest(C, body, rig, skin, keys, cfg=None):
    cfg = cfg or variant_chest(0)
    top_mode, neck_mode = cfg["top"], cfg["neck"]
    is_bustier = top_mode == "bustier"
    is_crop = top_mode in ("crop", "bustier")
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)

    layers = []
    sm_ = cl.seams_torso(C)
    princess = sm_[1]
    bot_h = CROP_BOT if is_crop else CORSET["bot"]
    pt_h = CROP_POINT if is_crop else CORSET["point"]
    if is_bustier:      # its cups hold the bust: it keeps following it
        cors = cj.layer(skin, C, cut_corset(C, cfg), cj.EASE_CORSET, NP, torso=True, split=False, trim=0, seams=sm_, mats=(LEA, EDGE),
                        panel=lambda G: princess(G) > 0, extra=cl.over_fn(C.z(bot_h + pt_h)))
    else:
        cors = CorsetLayer(skin, C.M, cut_corset(C, cfg), cj.EASE_CORSET, torso=True, split=False, trim=0, seams=sm_, mats=(LEA, EDGE),
                           panel=lambda G: princess(G) > 0, extra=cl.over_fn(C.z(bot_h + pt_h)), C=C, cfg=cfg)
    cors.off = cors.off + cj.CORSET_LIFT
    cors.base = None
    cors.shape(skin.P0, NP)
    layers.append(cors)

    decos = [cj.edging(cors, 0.0072, CORD, t=0.0034)]
    if not is_bustier:
        if neck_mode == "plunge":
            closed_ref = cj.layer(skin, C, cut_top(C, dict(cfg, neck="sweetheart"), dip_override=PLUNGE["closed_dip"]), 0.0024, NP,
                                  torso=True, split=False, trim=0, mats=(SILK, SILK), extra=top_folds(C, dict(cfg, neck="sweetheart")))
            top = BodiceLayer(skin, C.M, cut_top(C, cfg), 0.0024, torso=True, split=False, trim=0, mats=(SILK, SILK),
                              extra=top_folds(C, cfg), fine=lambda G: (G[:, 2] > C.z(0.84)) & (np.abs(G[:, 0]) < 0.075),
                              neck=neck_mode, hipf=C.M["hipf"], z0_b=C.z(PLUNGE["bot"]), z1_b=C.z(PLUNGE["top"]), closed_ref=closed_ref)
            top.shape(skin.P0, NP)
        else:
            top = cj.layer(skin, C, cut_top(C, cfg), 0.0024, NP, torso=True, split=False, trim=0, mats=(SILK, SILK), extra=top_folds(C, cfg))
        top.wall_mat = SILK
        layers.append(top)
        cors.cover = top
        ed_top = cj.edging(top, 0.0052, CORD, t=0.0016)
        if top_mode == "crop":
            ed_top = filter_edging(ed_top, lambda pts: pts[:, 2].max() > C.z(0.84))
        if ed_top is not None:
            decos.append(ed_top)

    decos.append(bones(cors, C, [s * t for s in (1, -1) for t in (0.30, 0.78, 1.18, 1.95, 2.40)], cfg))
    D = Deco(cors)
    # front: the cord crossed over the busk, an eyelet at each end
    front_lace = BUSTIER["lace"] if is_bustier else (CROP_FRONT_LACE if is_crop else (0.43, 0.83, 7))
    bow_u = BUSTIER["bow"] if is_bustier else 0.865
    for k, u in enumerate(np.linspace(*front_lace)):
        c = Vector((0.0, -C.M["hipf"], C.z(u)))
        half = math.atan(0.0195 / D.bvh.ray_cast(c, Vector((0, -1, 0)), 0.3)[3])
        for tl in (-1, 1):
            for run, cls in D.ring(c, (tl * math.sin(0.50), 0, math.cos(0.50)), -half, half, 13):
                D.strap(run, cls, 0.0042, CORD, t=0.0024 + 0.0014 * (tl > 0))
                for i in (run[0], run[-1]):
                    D.stud(i, 0.0040, 0.0024, GOLD, (0, 0, 0.0016), m=10)
    run = D.ring((0, -C.M["hipf"], C.z(bow_u)), (0, 0, 1), -0.02, 0.02, 3)[0][0]
    car = gr.Car(ghost, skin.warm < 0.6)
    car.clear = 0.0030
    car.rounds = 8
    p, n = (D.G0[D.tri[run[1]]] * D.bary[run[1]][:, None]).sum(0), unit((cors.base[1][D.tri[run[1]]] * D.bary[run[1]][:, None]).sum(0))
    gr.bow(car, p + n * 0.0040, n, 0.022, gr.nearest_w(skin, p[None, :])[0], CORD, (0.046, 0.040))
    back_lace(car, D, cors, C, skin, cfg)
    decos.append(D)
    # the arms' things have their own carrier: its nodes may hold to the arms
    arm = gr.Car(ghost)
    sleeves(arm, skin, C, cfg)
    Ls, Ds = [], []
    if cfg["cape"] == "on":
        pa, pb, _ = cape(arm, skin, C, body, rig)
        # a small cap on the right shoulder, chained to the cape in front and behind
        cj.TRIM[0] = 0.005
        Ls, Ds = cj.shoulder(C, skin, NP, dict(side=-1, r=0.034, drop=0.030, lens=(0.058, 0.032), zig=(6, 0.016, "pico"), ease=0.0060, step=0.0040, studs=3,
                                               stud=lambda D_, run: cj.spikes(D_, run, GOLD, 0.0042, 0.0032)))
        cj.TRIM[0] = 0.006
        for L in Ls:
            L.mat[L.mat == 1] = CORD
        q = C.B["UpperArm"]
        for (x0, z0), front in (((pa[0], pa[2]), True), ((pb[0], pb[2]), False)):
            for sag, dz in ((0.022, 0.0), (0.042, -0.008)) if front else ((0.016, 0.0),):
                P, N = on_skin(skin, swag((x0 - 0.012 * front, z0), (-q[0] + 0.004, q[2] + 0.018 + dz), sag), 0.0040, front)
                links(arm, skin, P, N, 0.62)
                if front and sag > 0.03:        # a small crystal at the bottom of the swag
                    m = len(P) // 2
                    part = join([stack([(0.0, ngon(0.0010, 6)), (0.008, ngon(0.0044, 6)), (0.013, ngon(0.0044, 6)), (0.019, ngon(0.0010, 6))], GEM, 1), stack([(0.016, ngon(0.0032, 8)), (0.021, ngon(0.0026, 8))], GOLD, 1)])
                    solid(arm, at_frame(shift(part, (0, -0.024, 0.0030)), frame_at(N[m]), P[m]), gr.nearest_w(skin, P[m][None])[0], P[m])
    tail_decos = decos + Ds + [car.bind()] + ([arm.bind()] if arm.V else [])
    return piece("chest", body, rig, skin, layers + Ls + [ghost], tail_decos, keys, cfg=cfg)


# ------------------------------------------------------------------ gloves

def arms(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    E, H = C.B["LowerArm"], C.B["Hand"]
    f = cj.creases(lambda G: np.abs(G[:, 0]), ((E[0], 0.026), (H[0] - 0.012, 0.014)), lambda G: cj.arm_ang(C, G))
    L = cj.layer(skin, C, cj.cut_arm(C, GLOVE), GLOVE["ease"], NP, sharp=True, trim=0.0055, mats=(LEA, CORD), extra=lambda G: 0.55 * f(G))
    G0 = L.base[0]
    c = G0[L.cl.T].mean(1)
    n = bf.vnormals(G0, L.cl.T)[L.cl.T].mean(1)
    x = np.abs(c[:, 0])
    hand = (x > HAND_BOX[0] - 0.002) & (x < HAND_BOX[1]) & (n[:, 2] > 0.55) & (np.abs(c[:, 1] - 0.012) < 0.046)
    L.mat = np.where((L.mat == LEA) & (x < RUNE_BOX[1]), RUNE, np.where((L.mat == LEA) & hand, HANDR, L.mat))
    D = Deco(L)
    car = gr.Car(ghost)
    for side in (1, -1):
        for s, w in ((0.955, 0.0135),):
            p, ax = cl.limb_point(C, "LowerArm", "Hand", s, side)
            runs = cl.belt(D, p, ax, w, EDGE, GOLD, buckle_at=0.25 if side > 0 else 0.75, size=(0.017, 0.019), n=44, reach=0.08)
        i = int(np.argmin(np.where((np.sign(c[:, 0]) == side) & hand, np.abs(x - 0.620) + np.abs(c[:, 1] - 0.012), 9)))
        solid(car, at_frame(jewel(0.0068, 6), frame_at(n[i], (side, 0, 0)), c[i] + n[i] * 0.0006), gr.nearest_w(skin, c[i][None], side)[0], c[i])
    return piece("arms", body, rig, skin, [L, ghost], [D, car.bind()], keys)


# ------------------------------------------------------------------ skirt, belt and what hangs from it, stockings

def hang(C, skin, layer, hm, S):
    """cuero_juegos.sheet with the rows laid in metres (the embroidered border is one row STRIP_V wide), its own folds and a thick edge."""
    nu, nv = S["nu"], S["nv"]
    F = cj.sheet(C, skin, layer, hm, dict(S, folds=(1.0, 0.0), mats=(S["mat"], S["mat"]), band=(0, 0), bottom=0.30))
    V = F.V.reshape(nv, nu, 3)
    for i in range(nu):
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(V[:, i], axis=0), axis=1))])
        q = np.concatenate([np.linspace(0, L[-1] - STRIP_V, nv - 1), [L[-1]]])
        V[:, i] = np.stack([np.interp(q, L, V[:, i, k]) for k in range(3)], 1)
    ax = np.array((hm[0][0], hm[0][1], 0.0))
    n = V - ax
    n[..., 2] = 0
    n /= np.linalg.norm(n, axis=2)[..., None]
    t = np.unwrap(np.arctan2(n[..., 0], -n[..., 1]), axis=1)
    top_ref = S.get("top_ref", S["top"])
    drop = top_ref - V[..., 2]
    f, dep, ph = S["fold"]
    w = t + 0.10 * np.sin(2 * t + ph) + 0.05 * np.sin(5 * t + 2 * ph)       # (whole waves round the body: the panels nest)
    crest = (0.5 + 0.5 * np.sin(f * w + ph)) ** 1.6
    fine = 0.5 + 0.5 * np.sin(3 * f * w + 1.7 * ph)
    V = V + n * (dep * sst(0.015, 0.34, drop) * crest + 0.0010 * np.exp(-((drop - 0.020) / 0.022) ** 2) * fine + 0.05 * dep * sst(0.05, 0.3, drop) * fine)[..., None]
    G = np.transpose(V, (1, 0, 2))
    N = gu.grid_normals(G)
    if (N * np.transpose(n, (1, 0, 2))).sum() < 0:
        N = -N
    Vs, Fs, _ = gu.shell(G, N, S.get("thick", 0.0018), S["mat"], skip=("lo",), inner=S.get("inner", 99))
    o = nu * nv
    faces = []
    for q, m in Fs:
        js = [(k % o) % nv for k in q]
        is_ = [(k % o) // nv for k in q]
        inner = [k >= o for k in q]
        if max(js) == 0 and any(inner):
            continue        # no wall under the belt
        m = LINING if all(inner) else CORD if any(inner) else BORDER if min(js) >= nv - 2 else CORD if max(is_) == 1 or min(is_) == nu - 2 else S["mat"]
        faces.append((q, m))
    for a, b in ((0, 1), (nu - 1, nu - 2)):     # the open edges' binding, 6 mm
        d = Vs[b * nv:(b + 1) * nv] - Vs[a * nv:(a + 1) * nv]
        Vs[b * nv:(b + 1) * nv] = Vs[a * nv:(a + 1) * nv] + d / np.linalg.norm(d, axis=1)[:, None] * 0.006
        Vs[o + b * nv:o + (b + 1) * nv] = Vs[b * nv:(b + 1) * nv] - N[b] * S.get("thick", 0.0018)
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    faces = gr_outward(faces, Vs, Nn)
    arc = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(Vs[:o].reshape(nu, nv, 3)[:, -1], axis=0), axis=1))]) / STRIP_U
    uv = np.full((2 * o, 3), -9.0)
    uv[np.arange(nu) * nv + nv - 1] = np.stack([arc, 0 * arc, 0 * arc], 1)
    uv[np.arange(nu) * nv + nv - 2] = np.stack([arc, 0 * arc + 1, 0 * arc], 1)
    T = np.arange(nv * nu).reshape(nv, nu).T.ravel()       # (my columns first, the sheet's rows first)
    two = np.concatenate([T, T])
    shell0, fr = F.shell, np.asarray(F.free)
    F.V, F.uv, F.free = Vs, uv, fr[two]
    F.tri, F.bary, F.p0 = F.tri[two], F.bary[two], F.p0[two]
    inv = np.empty(o, int)
    inv[T] = np.arange(o)
    T_ = np.arctan2(V[..., 0], -(V[..., 1] - ax[1])).ravel()     # rows first, as the sheet's; the two thighs share the middle, in front and behind
    hip_joint = min(C.B["UpperLeg"][2], top_ref - 0.025)
    ramp = sst(0.0, 0.11, hip_joint - V[..., 2].ravel())
    share = lerp(1.0, cj.FOLLOW[1], (1 - np.cos(T_)) / 2) * ramp
    left = sst(-0.50, 0.50, np.sin(T_))
    gi = [skin.groups.index(g) for g in ("Hips", "LeftUpperLeg", "RightUpperLeg")]

    def weights(A):
        W = A[:o][inv] * (1 - ramp)[:, None]
        for g, w_ in zip(gi, (ramp - share, share * left, share * (1 - left))):
            W[:, g] += w_
        return W[two]
    F.W = weights
    F.shell = lambda P, G_: shell0(P, G_)[two]
    F.v = [0] * len(Vs)
    F.f = [(tuple(q), m, tuple(q), True) for q, m in faces]
    return F


def points(a, b, z, depth, n, seed):
    """A hem of n handkerchief points between the angles a and b, of uneven depth: t -> height."""
    r = np.random.default_rng(seed)
    dp = depth * r.uniform(0.6, 1.15, n)
    jit = np.concatenate([[0], (np.arange(1, n) + r.uniform(-0.14, 0.14, n - 1)) / n, [1]])

    def hem(t):
        x = np.clip((t - a) / (b - a), 0, 1)
        k = min(int(np.searchsorted(jit, x, side="right")) - 1, n - 1)
        u = (x - jit[k]) / (jit[k + 1] - jit[k])
        return float(z(t)) - dp[k] * (1 - abs(2 * u - 1)) ** 0.85
    return hem


def vial(h, r, liquid):
    """A flask: glass with its liquid, neck, cork, a leather holster with a gold ring. Local y up, 0 at the top of the cork."""
    A = lambda q: ngon(q, 12)       # noqa: E731
    parts = [stack([(-h, A(r * 0.55)), (-h + r * 0.35, A(r * 0.95)), (-h + r * 0.9, A(r)), (-h * 0.42, A(r)), (-h * 0.30, A(r * 0.62)), (-h * 0.24, A(r * 0.44))], liquid, 1),
             stack([(-h * 0.25, A(r * 0.45)), (-h * 0.13, A(r * 0.45)), (-h * 0.12, A(r * 0.60)), (-h * 0.09, A(r * 0.60))], GEM, 1),
             stack([(-h * 0.13, A(r * 0.36)), (0.0, A(r * 0.44))], CORK, 1),
             stack([(-h + r * 0.30, A(r * 1.00)), (-h + r * 0.30, A(r * 1.14)), (-h * 0.70, A(r * 1.14)), (-h * 0.70, A(r * 1.00))], EDGE, 1),
             stack([(-h * 0.36, A(r * 0.80)), (-h * 0.36, A(r * 0.98)), (-h * 0.30, A(r * 0.92)), (-h * 0.30, A(r * 0.7))], GOLD, 1)]
    return join(parts)


def strap_loop(w, top, bottom, depth):
    """A leather loop from over the belt to the thing under it: a thin vertical strip."""
    return shift(stack([(0.0, rrect(w, top - bottom, 0.0015, 2)), (0.0026, rrect(w - 0.0012, top - bottom - 0.001, 0.0015, 2))], EDGE), (0, (top + bottom) / 2, depth))


def grimoire():
    """The closed book, its cover outwards. Local x across, y up, z out of the cover; centred."""
    w, h, t = 0.092, 0.124, 0.030
    parts = []
    for z in (-t / 2, t / 2 - 0.0046):      # boards
        parts.append(shift(stack([(0.0, rrect(w - 0.002, h - 0.002, 0.004)), (0.0010, rrect(w, h, 0.005)), (0.0036, rrect(w, h, 0.005)), (0.0046, rrect(w - 0.002, h - 0.002, 0.004))], LEA2), (0, 0, z)))
    parts.append(shift(stack([(-t / 2 + 0.004, rrect(w - 0.010, h - 0.010, 0.001, 2)), (t / 2 - 0.004, rrect(w - 0.010, h - 0.010, 0.001, 2))], PAPER), (0.0015, 0, 0)))
    prof = [(-w / 2 + 0.004 - 0.0085 * math.cos(a), t / 2 * 1.02 * math.sin(a)) for a in np.linspace(-math.pi / 2, math.pi / 2, 9)]
    prof = np.array(prof + [(x + 0.0035, z * 0.80) for x, z in prof[::-1]])
    v, f = stack([(-h / 2, prof), (h / 2, prof)], LEA2)      # spine, along y
    v = v[:, [0, 2, 1]]
    parts.append((v, gr.face_out(f, v, v.mean(0))))
    for y in (-0.040, -0.014, 0.014, 0.040):        # raised bands of the spine
        pr = np.array([(x - 0.0012, z * 1.05) if k < 9 else (x, z) for k, (x, z) in enumerate(prof)])
        v, f = stack([(y - 0.003, pr), (y + 0.003, pr)], GOLD)
        v = v[:, [0, 2, 1]]
        parts.append((v, gr.face_out(f, v, v.mean(0))))
    z1 = t / 2
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):      # corners: on the front board
        tri = np.array(((0, 0), (-0.024 * sx, 0), (-0.021 * sx, -0.004 * sy), (-0.004 * sx, -0.021 * sy), (0, -0.024 * sy)))
        o = tri + np.array((sx * (w / 2 + 0.0008), sy * (h / 2 + 0.0008)))
        parts.append(stack([(z1 - 0.006, o), (z1 + 0.0014, o)], GOLD))
    ring = lambda r0, r1, n: join([stack([(z1 - 0.0006, ngon(r0, n)), (z1 + 0.0014, ngon(r0, n)), (z1 + 0.0014, ngon(r1, n)), (z1 - 0.0006, ngon(r1, n))], GOLD)])     # noqa: E731
    parts += [ring(0.0285, 0.0262, 32), shift(jewel(0.0105, 8), (0, 0, z1 - 0.0005))]
    for k in range(8):      # rays between the ring and the stone
        a = math.pi * k / 4
        v, f = stack([(z1 - 0.0004, rrect(0.0090, 0.0020, 0.0008, 2)), (z1 + 0.0012, rrect(0.0085, 0.0012, 0.0005, 2))], GOLD)
        v = v + (0.0205, 0, 0)
        parts.append((v @ np.array(((math.cos(a), math.sin(a), 0), (-math.sin(a), math.cos(a), 0), (0, 0, 1))), f))
    parts.append(shift(stack([(0.0, rrect(0.034, 0.015, 0.003)), (0.0022, rrect(0.032, 0.013, 0.003))], EDGE), (w / 2 - 0.014, 0, z1 - 0.0002)))      # clasp
    parts.append(shift(stack([(0.0, rrect(0.0028, 0.015, 0.001, 2)), (t + 0.001, rrect(0.0028, 0.015, 0.001, 2))], EDGE), (w / 2 + 0.0012, 0, -t / 2)))
    parts.append(shift(stack([(0.0, rrect(0.010, 0.010, 0.002, 3)), (0.0026, rrect(0.007, 0.007, 0.002, 3))], GOLD), (w / 2 - 0.026, 0, z1 + 0.0018)))
    return join(parts), (w, h, t)


def radius(hm, t, z):
    ax, zs, ts, R = hm
    return float(np.interp(math.remainder(t, 2 * math.pi), ts, R[int(np.argmin(np.abs(zs - z)))], period=2 * math.pi))


def hip_frame(hm, t, z0, z1, out0, out1):
    """Point and frame of a thing hanging at angle t between heights z0 (top) and z1, out from the hull by out0 and out1."""
    ax = hm[0]
    d = np.array((math.sin(t), -math.cos(t), 0.0))
    a, b = (np.array((ax[0], ax[1], z)) + d * (radius(hm, t, z) + o) for z, o in ((z0, out0), (z1, out1)))
    y = unit(a - b)
    x = unit(np.cross(y, d))
    return a, np.stack([x, y, np.cross(x, y)], 1)


def legs(C, body, rig, skin, keys, cfg=None):
    cfg = variant_legs(0) if cfg is None else cfg
    skirt, rise, gear = cfg["skirt"], cfg["rise"], cfg["gear"]
    dz = RISE_DROP if rise == "low" else 0.0
    belt_z = BELT["z"] - dz
    skirt_top = SKIRT_TOP - dz
    yoke_top = max(belt_z + BELT["w"] / 2 - 0.004, PANTY_TOP + PANTY_COVER) if dz else YOKE_TOP
    yoke_out = YOKE_LOW_OUT if dz else YOKE_OUT
    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)
    yoke = cj.layer(skin, C, cl.cut_shorts(C, dict(top=yoke_top - M["crotch"], in_=YOKE_IN, out=yoke_out)), 0.0026, NP, torso=True, split=False, trim=0, seams=(C.side,), mats=(CLOTH, EDGE),
                    extra=lambda G: 0.0012 * np.exp(-((G[:, 2] - (0.945 - dz)) / 0.02) ** 2))
    yoke.wall_mat = CLOTH
    # no stockings nor garters since 2026-12-03: they are civil clothes (author); garters() stays for the civil set
    decos = [cj.edging(yoke, 0.0042, CORD, t=0.0012)]
    hm = cj.hang_map(C, skin, skirt_top, 0.30, yoke)
    two = 2 * math.pi
    sheets = []
    za_knee = lambda t: lerp(0.600, 0.385, ((1 - math.cos(t)) / 2) ** 1.2)      # noqa: E731
    za_short = lambda t: lerp(SHORT_SKIRT_Z[0], SHORT_SKIRT_Z[1], (1 - math.cos(t)) / 2)      # noqa: E731
    za_mini = lambda t: MINI_INNER_Z      # noqa: E731
    if skirt == "open_front":
        u0 = OPEN_FRONT_TOP
        sheets.append(hang(C, skin, yoke, hm, dict(span=lambda v: (u0 + OPEN_FRONT_OPEN * v, two - u0 - OPEN_FRONT_OPEN * v),
                                                   top=skirt_top, top_ref=skirt_top,
                                                   hem=points(u0 + OPEN_FRONT_OPEN, two - u0 - OPEN_FRONT_OPEN, za_knee, 0.065, 9, 5),
                                                   nu=76, nv=14, ease=(0.0008, 0.0060), flare=0.16, fold=(13, 0.026, 0.8), mat=SILK2)))
    else:
        a0, a1 = 0.84, two + 0.56
        za, dep, nv_u, ease_u, flare_u, fold_u = {
            "knee": (za_knee, 0.065, 14, (0.0008, 0.0060), 0.16, (13, 0.026, 0.8)),
            "short": (za_short, SHORT_POINT_DEP, 11, (0.0008, 0.0045), 0.14, (13, 0.020, 0.8)),
            "mini": (za_mini, MINI_POINT_DEP, 9, (0.0008, 0.0032), 0.11, (13, 0.015, 0.8)),
        }[skirt]
        sheets.append(hang(C, skin, yoke, hm, dict(span=lambda v: (a0 + 0.26 * v ** 1.3, a1 - 0.16 * v),
                                                   top=skirt_top, top_ref=skirt_top,
                                                   hem=points(a0 + 0.26, a1 - 0.16, za, dep, 9, 5),
                                                   nu=82, nv=nv_u, ease=ease_u, flare=flare_u, fold=fold_u, mat=SILK2)))
    base_panels = (      # the velvet panels, the side and back ones under, the front one over
        (1.10, 2.10, 0.600, 0.075, 0.0160, 0.07),
        (1.90, 2.95, 0.515, 0.090, 0.0220, 0.05),
        (3.05, 4.10, 0.500, 0.095, 0.0160, 0.05),
        (3.95, 5.10, 0.590, 0.075, 0.0220, 0.05),
        (5.00, 6.80, 0.655, 0.085, 0.0280, 0.06),
    )
    e0 = (0.0028, 0.0050, 0.0028, 0.0050, 0.0072)
    for k, (b0, b1, z_base, dep_base, ease_base, open_) in enumerate(base_panels):
        if skirt == "open_front" and k == 4:
            ov = OPEN_FRONT_VELVET
            front_halves = (
                (lambda v: (OPEN_FRONT_TOP + ov * v, 1.28 - open_ * v), OPEN_FRONT_TOP + ov, 1.28 - open_, 4),
                (lambda v: (5.00 + open_ * v, two - OPEN_FRONT_TOP - ov * v), 5.00 + open_, two - OPEN_FRONT_TOP - ov, 5),
            )
            for idx, (sp, ha, hb, seed_p) in enumerate(front_halves):
                sheets.append(hang(C, skin, yoke, hm, dict(span=sp, top=skirt_top + 0.0005 * (k + idx), top_ref=skirt_top,
                                                           hem=points(ha, hb, lambda t, z=z_base: z, dep_base, 1, seed_p),
                                                           nu=20, nv=12, inner=2, ease=(e0[k], ease_base), flare=0.18, fold=(13, 0.026, 0.8), mat=CLOTH)))
            continue
        z_p, dep_p, nv_p, ease_hi, flare_p, fold_p = {
            "knee": (z_base, dep_base, 12, ease_base, 0.18, (13, 0.026, 0.8)),
            "open_front": (z_base, dep_base, 12, ease_base, 0.18, (13, 0.026, 0.8)),
            "short": (SHORT_PANEL_Z[k], SHORT_POINT_DEP, 10, ease_base * 0.75, 0.15, (13, 0.020, 0.8)),
            "mini": (MINI_OUTER_Z, MINI_POINT_DEP * 0.75, 8, min(ease_base, 0.014), 0.12, (13, 0.014, 0.8)),
        }[skirt]
        span = lambda v, b0=b0, b1=b1, o=open_: (b0 + o * v, b1 - o * v)      # noqa: E731
        sheets.append(hang(C, skin, yoke, hm, dict(span=span, top=skirt_top + 0.0005 * k, top_ref=skirt_top,
                                                   hem=points(b0 + open_, b1 - open_, lambda t, z=z_p: z, dep_p, 2 if k in (1, 2, 4) else 1, k),
                                                   nu=26, nv=nv_p, inner=2, ease=(e0[k], ease_hi), flare=flare_p, fold=fold_p, mat=CLOTH)))
    D = Deco(yoke)
    c = np.array((0.0, -M["hipf"], belt_z))
    runs = D.ring(c, (0, 0, 1), n=120)
    for run, closed in runs:
        D.strap(run, closed, BELT["w"], LEA, t=BELT["t"])
        for dy in (-1, 1):      # stitched edges: a thin raised cord each side
            base = len(D.v)
            for i in run:
                D.v += [(i, 0, dy * (BELT["w"] / 2 - 0.0026) - 0.0011, BELT["t"] - 0.0004), (i, 0, dy * (BELT["w"] / 2 - 0.0026), BELT["t"] + 0.0010), (i, 0, dy * (BELT["w"] / 2 - 0.0026) + 0.0011, BELT["t"] - 0.0004)]
            m = len(run)
            for k in range(m if closed else m - 1):
                a, b = base + 3 * k, base + 3 * ((k + 1) % m)
                ref = tuple(range(a, a + 3)) + tuple(range(b, b + 3))
                for r in range(2):
                    D.f.append(((a + r, a + r + 1, b + r + 1, b + r), CORD, ref, True))
    run = max(runs, key=lambda r: len(r[0]))[0]
    P0 = np.array([(D.G0[t] * b[:, None]).sum(0) for t, b in zip(D.tri, D.bary)])
    front = min(run, key=lambda i: abs(P0[i, 0]) + (P0[i, 1] > 0) * 9)
    car = gr.Car(ghost, skin.warm < 0.5)
    Wh = group_w(skin, Hips=1.0)
    nrm = unit(np.array((P0[front, 0], P0[front, 1] + M["hipf"], 0)))
    solid(car, at_frame(jewel(0.0165, 8), frame_at(nrm), P0[front] + nrm * (BELT["t"] + 0.0004)), Wh, P0[front])
    for s in (-1, 1):       # the clasp's plates
        i = run[(run.index(front) + s * 4) % len(run)]
        n_ = unit(np.array((P0[i, 0], P0[i, 1] + M["hipf"], 0)))
        plate = stack([(-0.001, rrect(0.024, BELT["w"] + 0.004, 0.004)), (0.0020, rrect(0.024, BELT["w"] + 0.004, 0.004)), (0.0032, rrect(0.020, BELT["w"], 0.003))], GOLD)
        solid(car, at_frame(plate, frame_at(n_), P0[i] + n_ * BELT["t"]), Wh, P0[i])
    for sh in np.linspace(0, 1, 30, endpoint=False):
        i = run[int(sh * len(run))]
        if abs(P0[i, 0]) > 0.045 or P0[i, 1] > 0:
            D.stud(i, 0.0034, 0.0022, GOLD, (0, 0, BELT["t"]), m=8)
    side_w = lambda t, k=0.25: group_w(skin, Hips=1 - k, **{("LeftUpperLeg" if math.sin(t) > 0 else "RightUpperLeg"): k})      # noqa: E731
    # grimoire on her right hip, two loops and a chain
    (book, (bw, bh, bt)) = grimoire()
    t = -0.86
    top_, B = hip_frame(hm, t, 0.930 - dz, 0.800 - dz, 0.0270, 0.0390)
    pc = top_ - B[:, 1] * bh / 2 + B[:, 2] * bt / 2
    Wb = side_w(t)
    solid(car, at_frame(book, B, pc), Wb, pc)
    for s in (-1, 1):       # strap round the book, up to the belt
        loop = join([strap_loop(0.012, bh / 2 + 0.002, -bh / 2 - 0.002, bt / 2 + 0.0002),
                     shift(stack([(0.0, rrect(0.012, bt + 0.004, 0.001, 2)), (0.0024, rrect(0.012, bt + 0.004, 0.001, 2))], EDGE, 1), (0, bh / 2, 0)),
                     shift(stack([(0.0, rrect(0.012, bt + 0.004, 0.001, 2)), (0.0024, rrect(0.012, bt + 0.004, 0.001, 2))], EDGE, 1), (0, -bh / 2 - 0.0024, 0))])
        solid(car, at_frame(shift(loop, (s * 0.026 + (0.004 if s > 0 else -0.006), 0, 0)), B, pc), Wb, pc)
        a = pc + B[:, 0] * (s * 0.026 + (0.004 if s > 0 else -0.006)) + B[:, 1] * bh / 2
        d = np.array((math.sin(t), -math.cos(t), 0))
        b = np.array((0, hm[0][1], belt_z - 0.004)) + d * (radius(hm, t, skirt_top) + BELT["t"] + 0.0012) + B[:, 0] * s * 0.026
        y = unit(b - a)
        fr = np.stack([unit(np.cross(y, d)), y, np.cross(unit(np.cross(y, d)), y)], 1)
        lg = np.linalg.norm(b - a) + 0.020
        solid(car, at_frame(shift(stack([(0.0, rrect(0.012, lg, 0.003, 3)), (0.0026, rrect(0.0108, lg - 0.001, 0.003, 3))], EDGE), (0, lg / 2 - 0.002, -0.0010)), fr, a), side_w(t, 0.12), a)
        solid(car, at_frame(stack([(0.0012, ngon(0.0040, 10)), (0.0034, ngon(0.0028, 10))], GOLD), fr, b), Wh, b)
    ta, tb = -0.20, -0.58       # the chain: belt's front plate to the book's top corner, a swag over the panel
    ax2 = hm[0]
    pts, nn = [], []
    for u in np.linspace(0, 1, 50):
        tt = lerp(ta, tb, u)
        z = lerp(0.952, 0.928, u) - dz - 0.050 * 4 * u * (1 - u)
        d = np.array((math.sin(tt), -math.cos(tt), 0))
        drop = skirt_top - z
        pts.append(np.array((ax2[0], ax2[1], z)) + d * (radius(hm, tt, z) + 0.016 + 0.034 * sst(0.0, 0.07, drop) + 0.006 * u))
        nn.append(d)
    links(car, skin, pts, nn, 0.72, W=side_w(tb, 0.14), node=pts[25])
    if gear == "full":
        # flasks on her left hip, pouch behind on her right
        for k, (tv, h, r) in enumerate(((1.00, 0.074, 0.0125), (1.18, 0.062, 0.0140), (1.36, 0.070, 0.0120))):
            p, Bv = hip_frame(hm, tv, 0.948 - dz, 0.870 - dz, 0.0150 + r, 0.0270 + r)
            solid(car, at_frame(vial(h, r, (L1, L2, L3)[k]), Bv, p), side_w(tv, 0.15), p)
            d = np.array((math.sin(tv), -math.cos(tv), 0))
            q = np.array((ax2[0], ax2[1], belt_z)) + d * (radius(hm, tv, skirt_top) + BELT["t"] + 0.0010)
            e = p - Bv[:, 1] * h * 0.33 + Bv[:, 2] * (r * 0.85)
            y = unit(q - e)
            x = unit(np.cross(y, d))
            lg = np.linalg.norm(q - e) + 0.016
            solid(car, at_frame(shift(stack([(0.0, rrect(0.0085, lg, 0.002, 3)), (0.0022, rrect(0.0075, lg - 0.001, 0.002, 3))], EDGE), (0, lg / 2, 0)), np.stack([x, y, np.cross(x, y)], 1), e), side_w(tv, 0.08), e)
        tp = -2.05
        p, Bp = hip_frame(hm, tp, 0.950 - dz, 0.870 - dz, 0.0090, 0.0300)
        fake = Deco(yoke)       # cuero_juegos.pouch, laid in my frame
        cj.pouch(fake, 0, 0.066, 0.074, 0.032, LEA2, LEA, GOLD)
        part = (np.array(fake.v)[:, 1:], [(q, m) for q, m, _, _ in fake.f])
        V = part[0]
        F_ = []
        for q, m, ref, _ in fake.f:
            nn_ = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
            F_.append((q if nn_ @ (V[list(q)].mean(0) - V[list(ref)].mean(0)) >= 0 else q[::-1], m))
        solid(car, at_frame((V, F_), Bp, p), side_w(tp, 0.15), p)
    return piece("legs", body, rig, skin, [yoke, ghost], decos + [D] + sheets + [car.bind()], keys, cfg=cfg)


def garters(car, skin, C, yoke, stock):
    """Suspender straps down the thighs, front and outer side, each with its gold clip on the stocking's band."""
    for side in (1, -1):
        T = skin.T[(skin.P0[skin.T][:, :, 0] * side > 0.0).all(1) & (skin.wleg[skin.T] > 0.05).any(1)]
        bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in T])
        by = BVHTree.FromPolygons([tuple(p) for p in yoke.base[0]], [tuple(t) for t in yoke.cl.T])
        Ns = bf.vnormals(skin.P0, skin.T)
        U, K = C.B["UpperLeg"], C.B["LowerLeg"]
        for a in (0.12, 1.25, 2.55):       # angle round the leg: front, outside, behind
            rows, nr = [], []
            for z in np.linspace(0.930, GARTER - 0.020, 24):
                o = lerp(U, K, (U[2] - z) / (U[2] - K[2])) * np.array((side, 1, 1))
                ang = a * side
                d = Vector((math.sin(ang), -math.cos(ang), 0))
                hit = bvh.ray_cast(Vector((o[0], o[1], z)) + d * 0.25, -d, 0.3)
                loc, f = np.array(hit[0]), hit[2]
                n = unit((Ns[T[f]] * bf.bary_of(skin.P0, T[f], loc)[:, None]).sum(0))
                h = 0.0016
                hy = by.ray_cast(Vector((o[0], o[1], z)) + d * 0.25, -d, 0.3)
                if hy[0] is not None and 0.25 - hy[3] > np.linalg.norm(loc[:2] - o[:2]):
                    h = 0.0007      # its start, tucked under the yoke
                if z < GARTER:
                    h = 0.0042
                rows.append(loc + n * h)
                nr.append(n)
            P, N = np.array(rows), np.array(nr)
            for _ in range(5):
                P[1:-1] = 0.5 * P[1:-1] + 0.25 * (P[2:] + P[:-2])
                N[1:-1] = 0.5 * N[1:-1] + 0.25 * (N[2:] + N[:-2])
            N /= np.linalg.norm(N, axis=1)[:, None]
            t = np.gradient(P, axis=0)
            x = np.cross(t, N)
            x /= np.linalg.norm(x, axis=1)[:, None]
            prof = ((-0.0062, -0.0004), (-0.0062, 0.0010), (0.0, 0.0017), (0.0062, 0.0010), (0.0062, -0.0004))
            V = np.stack([P + x * u + N * h for u, h in prof], 1)
            Vf = V.reshape(-1, 3)
            car.put(Vf, gr_outward(gr.grid_faces(len(P), 5, EDGE), Vf, np.repeat(N, 5, 0)), gr.nearest_w(skin, Vf, side))
            p, n = P[-1], N[-1]
            clip = join([stack([(0.0004, rrect(0.017, 0.024, 0.004)), (0.0024, rrect(0.017, 0.024, 0.004)), (0.0034, rrect(0.013, 0.020, 0.003))], GOLD), shift(stack([(0.0030, ngon(0.0040, 10)), (0.0056, ngon(0.0026, 10))], GEM), (0, 0, 0))])
            solid(car, at_frame(clip, frame_at(n, -t[-1]), p), gr.nearest_w(skin, p[None], side)[0], p)


# ------------------------------------------------------------------ boots

def feet(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.026),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0, 1))      # noqa: E731
    shaft = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["z0"], z1=BOOT["z1"])), 0.0058, NP, trim=0, mats=(LEA, EDGE),
                     seams=[lambda G: np.abs(G[:, 0]) - legx(G)], extra=lambda G: 0.8 * fold(G) + 0.0022 * (1 - sst(0.150, 0.195, G[:, 2])))
    shaft.wall_mat = LEA
    cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["cuff"] - 0.040, z1=BOOT["z1"] + 0.004, zig0=(5, 0.045, "pico"))), 0.0108, NP, sharp=True, trim=0.0055, mats=(LEA2, CORD),
                    extra=lambda G: 0.0034 * (1 - sst(0.39, 0.46, G[:, 2])))
    cuff.wall_mat = CORD
    D = Deco(shaft)
    Dc = Deco(cuff)
    car = gu.Carrier(ghost, skin.wleg > 0.5)
    gold = gr.Car(ghost, skin.wleg > 0.5)
    for side in (1, -1):
        for z, w in ((0.345, 0.0150), (0.285, 0.0150), (0.225, 0.0150)):
            p, ax = cl.limb_point(C, "Foot", "LowerLeg", (z - F_[2]) / (K[2] - F_[2]), side)
            cl.belt(D, p, ax, w, EDGE, GOLD, buckle_at=0.72 if side > 0 else 0.28, size=(0.021, 0.023), n=52, reach=0.14)
        p, ax = cl.limb_point(C, "Foot", "LowerLeg", (0.447 - F_[2]) / (K[2] - F_[2]), side)
        run = max(Dc.ring(p, ax, -0.05, 0.05, 3, reach=0.14), key=lambda q: len(q[0]))[0]
        q = (Dc.G0[Dc.tri[run[1]]] * Dc.bary[run[1]][:, None]).sum(0)
        n = unit((cuff.base[1][Dc.tri[run[1]]] * Dc.bary[run[1]][:, None]).sum(0))
        solid(gold, at_frame(jewel(0.0085, 6), frame_at(n), q + n * 0.0006), gr.nearest_w(skin, q[None], side)[0], q)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA, EDGE, GOLD, EDGE
    gu.SOLE = dict(keep[4], heel=-0.0230, back=0.050, arch=-0.0020)      # the low heel
    gu.last_boot(car, skin, C)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep
    return piece("feet", body, rig, skin, [shaft, cuff, ghost], [D, Dc, car.bind(), gold.bind()], keys)


def sit_drape(ob, body, rig, skin):
    """Key "Sentada" of the skirt: what hangs, laid on the lap (a stand-in for Unity's Cloth, for the sheets)."""
    me = ob.data
    ca = me.color_attributes[at.FREE_ATTR]
    free = np.array([d.color[0] for d in ca.data])
    P = gu.posed(body, rig, gu.poses()["sentada"])
    M = gu.bone_mats(rig, [g.name for g in ob.vertex_groups])
    src = me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices
    V0 = np.array([v.co for v in src])
    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V = pose_v(V0, W, M)
    pg.reset_pose(rig)
    legs_ = skin.T[(skin.wleg[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_])
    D = np.zeros(len(V))
    on = (free > 0.02) & (V[:, 2] > P[legs_.ravel(), 2].max() - 0.30) & (V0[:, 1] < 0.03)      # the front and the sides
    def lap(x, y):
        hit = bvh.ray_cast(Vector((x, y, 1.5)), Vector((0, 0, -1)))
        return hit[0].z if hit[0] is not None else -9.0
    for i in np.where(on)[0]:
        x, y, z = V[i]
        mid = lap(math.copysign(0.083, x), y)
        if mid < 0:
            continue
        z1 = max(lap(x, y), mid - 0.020) if abs(x) < 0.13 else mid - 0.020 - min(1.1 * (abs(x) - 0.13), 0.06)      # between the thighs the cloth spans, past them it falls
        h = z - z1 - 0.007
        D[i] = -0.80 * h if h > 0 else (-h * 0.97 if h > -0.10 and abs(x) < 0.15 else 0.0)
    E = np.array([e.vertices for e in me.edges])
    E = E[(free[E] > 0).all(1)]
    a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
    deg = np.maximum(np.bincount(a, minlength=len(D)), 1)
    for k in range(6):
        m = np.bincount(a, D[b], len(D)) / deg
        D = np.where(free > 0.02, np.where(on & (D != 0), 0.7 * D + 0.3 * m, 0.4 * D + 0.6 * m), D)
    V[:, 2] += D
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D) > 1e-6)[:, None], gu.unpose(V, W, M), V0).ravel())
    k.value = 0.0


def finalize_piece(s, ob, rig, skin, body, dense=False, sit=True):
    """Decimate layered surfaces (keeping custom geometry), drop loose bits, remap trim UVs, mark sharp and drape Seated key."""
    if not dense:
        own = np.zeros(len(ob.data.vertices))
        ob.data.attributes["propio"].data.foreach_get("value", own)
        ob.data.calc_loop_triangles()
        mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
        print("%s: capas %d, piezas sueltas %d" % (s, len(ob.data.loop_triangles) - mine, mine))
        gr.LIGHT_CAP = 0.0010 if s == "legs" else 0.0018      # (at 3 mm the leather came out through its piping)
        gr.lighten(ob, rig, mine + TRIS[s])
    gr.drop_loose(ob)
    embroider(ob)
    ob.data.set_sharp_from_angle(angle=math.radians(42))      # metal, stones and edges of cloth
    if sit and s == "legs":
        sit_drape(ob, body, rig, skin)


# ------------------------------------------------------------------ checks and shots

BODY = gu.BODY
VAR_BUST = None


def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, hat=None, wig=None):
    """Render 8 combined seed looks (front and 3/4, hat on) into SHEET_DIR/bruja_semillas[_bust].png."""
    import vestido_maga as vm
    bkey = VAR_BUST or "b35"
    suffix = ("_" + VAR_BUST) if VAR_BUST else ""
    tiles_dir = os.path.join(ap.OUT, "_tiles_bruja_semillas" + suffix)
    os.makedirs(tiles_dir, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)
    own_scene = body is None or rig is None or obs is None
    if own_scene:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["bruja_%s_f" % NAMES[s]] for s in SLOTS]
    own_hat = hat is None or wig is None
    if own_hat:
        hat, wig = wear_hat(body, rig)
    body.hide_render = False
    vm.hide_bra(body)
    pp.review_light()
    sc = bpy.context.scene
    sc.view_settings.exposure = -0.62
    sc.render.resolution_percentage = round(px / 420 * 100)
    H = 1.70
    pg.reset_pose(rig)
    cl.set_keys([body], {})
    bpy.context.view_layer.update()
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    k_names = [kb.name for kb in body.data.shape_keys.key_blocks[1:]]
    keys = [k for k in BODY[bkey] if k in k_names] or False
    by = {o.name.split("_")[1]: o for o in obs}
    for n in ("pecho", "piernas"):
        if n in by:
            by[n].hide_render = True
    for n in ("guantes", "botas"):
        if n in by:
            by[n].hide_render = False
    gloves, boots = by.get("guantes"), by.get("botas")
    s_list = list(semillas_list) if semillas_list is not None else default_sheet_seeds()
    tiles = []
    for sd in s_list:
        cfg_c = variant_chest(sd)
        cfg_l = variant_legs(sd)
        pg.reset_pose(rig)
        cl.set_keys([body], {})
        ch = chest(C, body, rig, skin, keys, cfg_c)
        finalize_piece("chest", ch, rig, skin, body, sit=False)
        lg = legs(C, body, rig, skin, keys, cfg_l)
        finalize_piece("legs", lg, rig, skin, body, sit=False)
        objs = [o for o in (gloves, boots, ch, lg) if o is not None]
        cl.set_keys([body] + objs, BODY[bkey])
        gu.poses()["abajo"](rig, 1.0)
        for o in wig.hair + [hat]:
            o.hide_render = False
        f_path = os.path.join(tiles_dir, "s%d_f.png" % sd)
        q_path = os.path.join(tiles_dir, "s%d_34.png" % sd)
        lbl_f = "s%d: %s %s %s %s %s" % (sd, cfg_c["top"], cfg_c["neck"], cfg_c["sleeves"], cfg_c["back"], cfg_c["cape"])
        lbl_q = "%s | %s | %s (%d/%d)" % (cfg_l["skirt"], cfg_l["rise"], cfg_l["gear"], cfg_c["seed"], cfg_l["seed"])
        ap.tile(rig, 0, lbl_f, f_path, 0.56 * H, 1.22 * H)
        ap.tile(rig, 30, lbl_q, q_path, 0.56 * H, 1.22 * H)
        tiles.append((f_path, lbl_f, q_path, lbl_q))
        for o in (ch, lg):
            me = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.meshes.remove(me)
        sys.stdout.flush()
    for o in by.values():
        o.hide_render = False
    if own_hat:
        wig.remove()
        bpy.data.objects.remove(hat)
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)
    rows = [[t[0], t[2]] + ([tiles[k + 1][0], tiles[k + 1][2]] if k + 1 < len(tiles) else []) for k, t in list(enumerate(tiles))[::2]]
    out_path = os.path.join(SHEET_DIR, "bruja_semillas%s.png" % suffix)
    pg.stitch(rows, out_path)      # (Blender's Python has no PIL)
    print("semillas ->", out_path)
    return out_path


def wear_hat(body, rig, style="media_melena"):
    """The approved hat, as it is, and a hairstyle tucked under it by its own rule."""
    head = sm.Head(body, rig)
    hat, H = sm.build("sombrero_mago_f", rig, head, sm.variant(0))
    wig = sm.Wig(body, rig, style)
    wig.wear(hat, H, head)
    return hat, wig


def append_kit(path, names, rig):
    """Pieces of another saved kit, worn by this rig."""
    with bpy.data.libraries.load(path) as (src, dst):
        dst.objects = [n for n in src.objects if any(n.startswith(x) for x in names)]
    out = []
    for o in dst.objects:
        if o is None or o.type != "MESH":
            continue
        bpy.context.scene.collection.objects.link(o)
        o.parent = rig
        o.hide_render = o.hide_viewport = False
        for m in o.modifiers:
            if m.type == "ARMATURE":
                m.object = rig
        out.append(o)
    print("MEZCLA", os.path.basename(path), [o.name for o in out])
    return out


def shots(body, rig, obs, which=None, px=600, semillas=None):
    os.makedirs(TILES, exist_ok=True)
    import vestido_maga as vm
    body.hide_render = False
    vm.hide_bra(body)
    pp.review_light()
    sc = bpy.context.scene
    sc.view_settings.exposure = -0.62
    sc.render.resolution_percentage = round(px / 420 * 100)
    P, H = gu.poses(), 1.70
    hat, wig = wear_hat(body, rig)
    by = {o.name.split("_")[1]: o for o in obs}
    extra = []

    def shot(name, pose, rz, pivot=0.56, ortho=1.22, keys="b35", only=None, hide=(), el=0.0, bare=False, extras=()):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs and obs[0].data.shape_keys else {}
        cl.set_keys([body] + obs + list(extra), k)
        body.hide_render = bool(bare)
        for o in wig.hair + [hat]:
            o.hide_render = bool(bare) or "cabeza" in hide
        if bare == "sombrero":
            hat.hide_render = False
        for n, o in by.items():
            o.hide_render = (only is not None and n not in only) or n in hide
        for o in extra:
            o.hide_render = o not in extras
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        if "piernas" in by and by["piernas"].data.shape_keys and "Sentada" in by["piernas"].data.shape_keys.key_blocks:
            by["piernas"].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        path = os.path.join(TILES, name + ".png")
        if el:
            sm.tilted(rig, rz, el, path, pivot * H, ortho * H)
        else:
            ap.tile(rig, rz, "", path, pivot * H, ortho * H)
    for n, rz in (("frente", 0), ("34", 30), ("perfil", 90), ("espalda", 180), ("34izq", -35), ("34atras", 145)):
        shot(n, "abajo", rz)
    shot("c_corse", "abajo", 10, 0.725, 0.36), shot("c_corseizq", "abajo", 45, 0.725, 0.36), shot("c_capa", "abajo", -125, 0.74, 0.44), shot("c_broche", "abajo", -22, 0.80, 0.22)
    shot("c_espalda", "abajo", 180, 0.72, 0.42, hide=("cabeza",)), shot("c_guante", "abajo", 75, 0.56, 0.42), shot("c_mano", "abajo", 82, 0.47, 0.24)
    shot("c_cinto", "abajo", 55, 0.53, 0.34), shot("c_frascos", "abajo", -65, 0.53, 0.34), shot("c_cintofrente", "abajo", 5, 0.54, 0.36), shot("c_tajo", "abajo", -30, 0.44, 0.46)
    shot("c_falda", "abajo", 150, 0.40, 0.52), shot("c_botas", "abajo", 30, 0.14, 0.36), shot("c_botaslado", "abajo", 90, 0.10, 0.28), shot("c_manga", "abajo", 60, 0.72, 0.32, hide=())
    shot("c_hombrera", "abajo", 45, 0.78, 0.30)
    for n, pose, rz, pv, oz in (("p_guardia", "guardia", 30, 0.56, 1.22), ("p_correr", "correr", -55, 0.56, 1.25), ("p_correr2", "correr", 35, 0.56, 1.25), ("p_arriba", "arriba", 20, 0.60, 1.32), ("p_sentada", "sentada", 35, 0.46, 1.05),
                                ("p_sentadafrente", "sentada", 0, 0.46, 1.05), ("p_guardiaatras", "guardia", 150, 0.56, 1.22), ("p_arribaatras", "arriba", 160, 0.60, 1.32)):
        shot(n, pose, rz, pv, oz)
    for b in ("b0", "b35", "b70", "b100"):
        shot("busto_%s_f" % b, "abajo", 0, 0.735, 0.46, keys=b), shot("busto_%s_q" % b, "abajo", 35, 0.735, 0.46, keys=b), shot("busto_%s_p" % b, "abajo", 90, 0.735, 0.46, keys=b)
        shot("busto_%s_g" % b, "guardia", 25, 0.70, 0.62, keys=b)
    shot("cuerpo_pesada", "abajo", 30, keys="pesada"), shot("cuerpo_cadera", "abajo", 30, keys="cadera"), shot("cuerpo_delgada", "abajo", 30, keys="delgada")
    for n in by:        # each slot alone, off the body, front and behind
        pv, oz = dict(pecho=(0.70, 0.52), guantes=(0.56, 0.40), piernas=(0.40, 0.62), botas=(0.15, 0.36))[n]
        for tag, rz in (("f", 20), ("e", 160)):
            shot("r_%s_%s" % (n, tag), "abajo", rz + 50 * (n == "guantes"), pv, oz, only=(n,), bare=True)
    shot("r_sombrero_f", "abajo", 20, 1.02, 0.42, only=(), bare="sombrero"), shot("r_sombrero_e", "abajo", 160, 1.02, 0.42, only=(), bare="sombrero")
    if not which or any(w.startswith("m_") for w in which):
        a = append_kit(os.path.join(ap.OUT, "luchador_grulla_f.blend"), ("luchador_piernas", "luchador_sandalias"), rig)
        b = append_kit(os.path.join(ap.OUT, "uniforme_arriba_f.blend"), ("uniforme_arriba_f",), rig)[:1]
        c = append_kit(os.path.join(ap.OUT, "uniforme_falda_f.blend"), ("uniforme_falda_f",), rig)[:1]
        extra += a + b + c
        for n, rz in (("f", 20), ("e", 155)):
            shot("m_grulla_" + n, "abajo", rz, only=("pecho", "guantes"), extras=a)
            shot("m_civil_" + n, "abajo", rz, only=("guantes", "botas"), extras=b + c)
    if not which or "semillas" in which:
        variants_sheet(semillas, px, body=body, rig=rig, obs=obs, hat=hat, wig=wig)
    wig.remove()
    bpy.data.objects.remove(hat)
    for o in extra:
        bpy.data.objects.remove(o)
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    """Skin through the pieces, bare cups, the nipple's cover, arms against the rest, pieces into each other."""
    P = gu.poses()
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm); COPAS: vertices de copa sin tela")
    nip = np.where((skin.warm < 0.3) & (np.abs(skin.P0[:, 0]) > 0.03) & (np.abs(skin.P0[:, 1]) < 9))[0]
    nip = nip[np.argsort(skin.P0[nip, 1])]
    tips = [next(i for i in nip if skin.P0[i, 0] * s > 0) for s in (1, -1)]
    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "guardia", "correr", "arriba", "sentada"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[1],) + cl.inside(body, skin, o)) for o in obs)
            ch = next((o for o in obs if "pecho" in o.name), None)
            if ch:
                dg = bpy.context.evaluated_depsgraph_get()
                e = body.evaluated_get(dg)
                B = np.array([v.co for v in e.to_mesh().vertices])
                e.to_mesh_clear()
                e = ch.evaluated_get(dg)
                me = e.to_mesh()
                bvh = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
                e.to_mesh_clear()
                N = bf.vnormals(B, skin.T)
                # 2.6 cm round each nipple, along the skin's normal: cloth within 2 cm
                bad = tot = 0
                for s in tips:
                    for i in np.where(np.linalg.norm(skin.P0 - skin.P0[s], axis=1) < 0.026)[0]:
                        tot += 1
                        bad += bvh.ray_cast(Vector(B[i] + N[i] * 1e-4 - N[i] * 0.002), Vector(N[i]), 0.06)[0] is None
                line += "  PEZON sin tela %d de %d" % (bad, tot)
            print(line)
        sys.stdout.flush()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras"))


def plain(name):
    """The FBX material name: the kit's own without Blender's .001."""
    return name.split(".", 1)[0]


def export_maps():
    """The colour maps as Blender renders them (no tint in Unity yet: one palette), texturas/<material>_<base|ms|nor>.png (skips bruja_media)."""
    import shutil
    tex = os.path.join(GAME, "texturas")
    os.makedirs(tex, exist_ok=True)
    for m in mats():
        if plain(m.name) == "bruja_media":
            continue
        for k, q in gr.maps_of(m).items():
            shutil.copyfile(q, os.path.join(tex, "%s_%s.png" % (plain(m.name), k)))
        print("MAPA %s: rep %s normal %s" % (plain(m.name),
              [round(n.inputs["Scale"].default_value[0], 2) for n in m.node_tree.nodes if n.type == "MAPPING"],
              [round(n.inputs["Strength"].default_value, 2) for n in m.node_tree.nodes if n.type == "NORMAL_MAP"]))


def _build_all(seed=0, keys_arg=None, dense=False):
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = keys_arg if keys_arg is not None else [n for n in names if n.startswith("Bust_") and not n.startswith(cj.NO_KEYS) or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")]
    cfg_c, cfg_l = variant_chest(seed), variant_legs(seed)
    built = {
        "chest": chest(C, body, rig, skin, keys, cfg_c),
        "arms": arms(C, body, rig, skin, keys),
        "legs": legs(C, body, rig, skin, keys, cfg_l),
        "feet": feet(C, body, rig, skin, keys),
    }
    for s, ob in built.items():
        finalize_piece(s, ob, rig, skin, body, dense=dense, sit=(s == "legs"))
    return built


def export(built=None, seed=0):
    """Export bruja_pecho_s<k>_f.fbx and bruja_piernas_s<k>_f.fbx (k = index in SHEET_SEEDS), and at k == 0 also gloves, boots and maps."""
    import shutil
    import gotica_casco as gc
    if isinstance(built, int):
        seed, built = built, None
    assert seed in SHEET_SEEDS, (seed, SHEET_SEEDS)
    k = SHEET_SEEDS.index(seed)
    slots = SLOTS if k == 0 else ("chest", "legs")
    tmp = None
    if built is None and k == 0 and os.path.exists(KIT):
        src_blend = KIT
    else:
        if built is None:
            _build_all(seed)
        tmp = os.path.join(ap.OUT, "_tmp_export_bruja_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp
    try:
        for s in slots:
            bpy.ops.wm.open_mainfile(filepath=src_blend)
            src_name = "bruja_%s_f" % NAMES[s]
            name = "bruja_%s_s%d_f" % (NAMES[s], k) if s in ("chest", "legs") else src_name
            ob = bpy.data.objects[src_name]
            ob.name = name
            rig = ob.find_armature()
            for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
                bpy.data.objects.remove(o)
            me = ob.data
            me.name = name
            used = {q.material_index for q in me.polygons}
            for i in reversed(range(len(me.materials))):
                if i not in used:
                    me.materials.pop(index=i)
            names = [plain(m.name) for m in me.materials]
            assert len(set(names)) == len(names) and all(n.startswith("bruja_") for n in names), names
            for m in bpy.data.materials:
                m.name = "vieja_" + m.name
            for i, n in enumerate(names):
                me.materials[i] = bpy.data.materials.new(n)
            if me.shape_keys:
                me.vertices.foreach_set("co", [c for kb in me.shape_keys.reference_key.data for c in kb.co])
                for kb in me.shape_keys.key_blocks:
                    kb.value = 0.0
            me.update()
            me.calc_loop_triangles()
            tris, nkeys = len(me.loop_triangles), (len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0)
            print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (name, tris, len(me.vertices), nkeys, names))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            gc.export(rig, [ob], fbx)
            ap.verify(fbx, [name])
            o2 = bpy.data.objects[name]
            o2.data.calc_loop_triangles()
            assert len(o2.data.loop_triangles) == tris, (name, len(o2.data.loop_triangles), tris)
            assert (len(o2.data.shape_keys.key_blocks) - 1 if o2.data.shape_keys else 0) == nkeys, name
            shutil.copyfile(fbx, os.path.join(GAME, name + ".fbx"))
    finally:
        if tmp and os.path.exists(tmp):
            os.remove(tmp)
    if k == 0:
        pg.open_sex("f")
        export_maps()


def main(args):
    global VAR_BUST
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 600)
    seed = next((int(a[5:]) for a in args if a.startswith("seed=")), 0)
    semillas_arg = next((a[9:] for a in args if a.startswith("semillas=")), None)
    semillas = [int(x) for x in semillas_arg.split(",") if x] if semillas_arg else None
    VAR_BUST = next((a[9:] for a in args if a.startswith("bustosem=")), None)
    cl.RARITY = RARITY
    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["bruja_%s_f" % NAMES[s]] for s in SLOTS]
        if "solomedir" in args:
            skin = bf.Skin(body)
            gu.gaps(body, rig, skin, obs)
            measure(body, rig, skin, obs, cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, which, px, semillas=semillas)
        return
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = False if "nokeys" in args else [n for n in names if n.startswith("Bust_") and not n.startswith(cj.NO_KEYS) or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")]
    cfg_c, cfg_l = variant_chest(seed), variant_legs(seed)
    print("SEMILLA %d (chest %d/%d %s | legs %d/%d %s)" % (
        seed, cfg_c["seed"], seeds("chest"), cfg_c, cfg_l["seed"], seeds("legs"), cfg_l))
    print("claves:", keys)
    only = [a for a in args if a in SLOTS] or SLOTS
    built = {}
    builders = {
        "chest": lambda: chest(C, body, rig, skin, keys, cfg_c),
        "arms": lambda: arms(C, body, rig, skin, keys),
        "legs": lambda: legs(C, body, rig, skin, keys, cfg_l),
        "feet": lambda: feet(C, body, rig, skin, keys),
    }
    for s in ("chest", "arms", "legs", "feet"):
        if s in only:
            built[s] = builders[s]()
            sys.stdout.flush()
    for s, ob in built.items():
        finalize_piece(s, ob, rig, skin, body, dense=("denso" in args), sit=(s == "legs"))
    obs = [built[s] for s in SLOTS if s in built]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO bruja: %d triangulos" % tot)
    sys.stdout.flush()
    if len(only) == len(SLOTS) and seed == 0:
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if "medir" in args:
        gu.gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px, semillas=semillas)
    if "export" in args and len(only) == len(SLOTS):
        export(built, seed)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
