"""The woman's Common mage set (BASE, seed 0) and seed variants, on bruja_maga's and cuero_juegos's machinery:
seed 0 = closed slate-blue linen tunic flaring to mid-calf with high side slits to mid-thigh, low stand collar,
long bell sleeves with turned-back cream cuffs, cream trim along the slits and hem, a short pointed
lighter-slate wool capelet with a dashed cream stitch line along its edge, a fallen hood behind the neck,
a round brass clasp, a raw pale-blue hexagonal crystal on a leather cord, a wide leather belt with a square
brass buckle, a cream cord with a tassel hanging on the left, a small strapped leather book on the right hip,
a leather pouch with flap and scroll case behind it on the left hip, and plain calf-high leather boots with
a folded cuff and one brass buckle strap. No civil clothes, no gold, no cut gems, no runes, no embroidery.

    blender --background --factory-startup --python maga_comun.py -- [seed=N] [nosheet] [medir] [foto=...] [px=600] [semillas=0,5,...]
    blender --background --factory-startup --python maga_comun.py -- seed=N nosheet export   (once per sheet seed)
    blender --background --factory-startup --python maga_comun.py -- mapas                   (maps only)
    ... -- [nokeys] [denso] [chest] [feet]
    ... -- solohoja [foto=...] [px=600] [semillas=0,5,...] | solomedir     (on the saved kit)
    python maga_comun.py laminas                         (system Python with Pillow: gallery sheets from tiles)

Two objects, maga_comun_pecho_f and maga_comun_botas_f. What hangs (skirt below the hips, capelet, sash tail)
carries `libre` for Unity Cloth. Out: salida/Armaduras/maga_comun_f.blend, tiles in
salida/Armaduras/_tiles_maga_comun/, sheets in docs/galeria/personajes/maga_comun/.
"""
import itertools
import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_maga_comun")
SHEET_DIR = os.path.join(GALLERY, "maga_comun")


def sheets():
    """The gallery's four sheets out of the rendered tiles (under 1600 px)."""
    from PIL import Image, ImageDraw, ImageFont
    os.makedirs(SHEET_DIR, exist_ok=True)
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
        B.save(os.path.join(SHEET_DIR, name), quality=90)
        print(name, B.size)

    tun = os.path.join(GALLERY, "tunica_maga_f.png")
    board("maga_comun.jpg",
          [[(tun, "Ahora: túnica", (85, 415, 335, 815)), ("34izq", "Maga Común: tres cuartos izq."),
            ("frente", "Maga Común: frente"), ("34", "tres cuartos")],
           [("espalda", "espalda"), ("perfil", "perfil"), ("34atras", "tres cuartos detrás"), ("p_guardia", "guardia")]],
          400, 660)
    board("detalle.jpg",
          [[("c_cristal", "cristal, broche y cuello"), ("c_capa", "capa en puntas y capucha"), ("c_manga", "manga y puño vuelto")],
           [("c_cinto", "cinturón y cordón con borla"), ("c_libro", "libro en cadera derecha"), ("c_bolsa", "bolsa y portarrollos")],
           [("c_tajo", "tajo alto y ribete"), ("c_falda", "falda por detrás"), ("c_botas", "botas con hebilla")]],
          520, 520)
    t = dict(pecho="Pecho", botas="Pies")
    board("ranuras.jpg", [[("r_%s_%s" % (n, v), t[n] + (", detrás" if v == "e" else "")) for n in t] for v in "fe"], 400, 520)
    board("busto_y_poses.jpg",
          [[("busto_b%d_%s" % (b, v), "busto %d" % b) for b in (0, 35, 70, 100)] for v in "fqp"]
          + [[("p_guardia", "guardia"), ("p_correr", "correr"), ("p_arriba", "brazos arriba"), ("p_sentada", "sentada")]],
          400, 400)


if "laminas" in sys.argv and "--" not in sys.argv:
    sheets()
    sys.exit(0)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

sys.path.insert(0, HERE)
import adornos  # noqa: E402
import bruja_maga as bm  # noqa: E402
import comun  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit

RARITY, SETNAME = "Comun", "de Maga Comun"
KIT = os.path.join(ap.OUT, "maga_comun_f.blend")
NAMES = dict(chest="pecho", feet="botas")
SLOTS = tuple(NAMES)

# material slots (10 slots; unused slots are popped after assembly)
LINEN, TRIM, BRASS, LEA, LEA2, CAPE, CAPE_HEM, CRYSTAL, PAPER, SASH = range(10)
TRIS = dict(chest=10500, feet=4600)
TRIS_WAIST_EXTRA = 1500             # extra tris budget when corset or sash layer is present

# ------------------------------------------------------------------ measurements (metres, rad)

COLLAR_H = 0.022                    # m over Neck bone head: low stand collar
BODICE_BOT = 0.950                  # m: bottom of fitted bodice (1 cm below BELT["z"], hidden under waist band)
BODICE_EASE = 0.0036                # m: linen ease over the torso skin
OFF_TOP_Z = (1.292, 1.262)          # m: off-shoulder top edge (front over upper bust, back)
KEYHOLE_Z = (1.270, 1.360)          # m: teardrop keyhole bottom and top (~9 cm tall)
KEYHOLE_HALF_W = 0.030              # m: teardrop keyhole half-width (~6 cm wide)
KEYHOLE_GROW_W = 0.006              # m: extra keyhole half-width at bust 100 so opening stays open
V_NECK_Z = (1.198, 1.392)           # m: deep V bottom (just under bust) and top at neck side
V_NECK_W = 0.058                    # m: deep V half-width at top
V_NECK_GROW_W = 0.020               # m: extra deep V half-width at collarbone at bust 100
V_NECK_DROP_MAX = 0.028             # m: deep V point drop at bust 100 (just under bust, above corset)
V_NECK_TIP_R = 0.008                # m: rounded point radius at bottom of deep V
V_NECK_NAPE_Z = 0.006               # m over Neck head: nape height for V neckline
V_NECK_X_OUT = (0.128, 0.106)       # m: front remap outer |x| at (bust, collarbone) heights (keeps armhole covered)
V_NECK_Z_FADE = (1.060, 1.415)      # m: bottom and top height fade limits of front neckline remap
NECK_PIPING_W = 0.0065              # m: width of cream piping on variant necklines/armholes
NECK_PIPING_T = 0.0032              # m: height of cream piping (cleanly wraps V cut edge with zero poke-through)
KEYHOLE_PIPING_W = 0.0028           # m: thin cream piping ring width on keyhole edge
KEYHOLE_PIPING_T = 0.0020           # m: height of keyhole piping ring (>= 2 mm to prevent z-fighting)
KEYHOLE_PIPING_DROP = 0.0014        # m: inner lip drop flush on keyhole cut edge
BUST_DY_MAX = 0.095                 # m: nipple forward travel from basis to Bust_Max

SLEEVE_START = 0.022                # m past UpperArm head where the sleeve begins inside the armhole
SLEEVE_OFF_START = 0.048            # m past UpperArm head for off-shoulder bell sleeve
SLEEVE_DETACHED_T = 0.45            # fraction from UpperArm to LowerArm where detached sleeve starts
SLEEVE_BAND_LEN = 0.018             # m width of cream band at top of detached/off-shoulder sleeve
SLEEVE_BAND_LIFT = 0.0012           # m raised ridge on top cream band
SLEEVE_FLARE_START = 0.015          # m past LowerArm (elbow) where the bell flare begins
SLEEVE_END_IN = 0.022               # m short of Hand bone head at the wrist
SLEEVE_BELL = (0.018, 0.068)        # m extra radius at wrist: (inner floor, outer bonus)
SLEEVE_CUFF_LEN = 0.048             # m height of the turned-back cream cuff
SLEEVE_THICK_SHOULDER = 0.0014      # m: sleeve wall thickness at shoulder inside armhole
SLEEVE_THICK_WRIST = 0.0025         # m: bell thickness at wrist (>= 2 mm so inner lining never z-fights)
SLEEVE_INNER_WRIST = 5              # rings of inner bell lining visible at the open cuff
SLEEVE_CUFF_LIFT = (0.0026, 0.0060) # m: turned-back cuff lift over bell (wrist fold, top edge)
SLEEVE_CUFF_IN_OFF = (0.0002, 0.0005)  # m: inner rim wall offset over bell (wrist fold, top edge)
SLEEVE_N, SLEEVE_ROWS = 36, 28

SKIRT_TOP = 0.968                   # m: skirt top tucked inside the wide belt
SKIRT_TOP_EASE = 0.0062             # m: skirt top ease (>= 2.6 mm over bodice under waist band)
SKIRT_HEM_Z = 0.325                 # m: mid-calf tunic hem
SKIRT_MINI_Z = 0.675                # m: mid-thigh hem for mini variant
SKIRT_SHORT_FRONT_Z = 0.650         # m: center-front mid-thigh bottom for short_front curved hem
SKIRT_SHORT_CORNER_DROP = 0.040     # m: drop below slit apex at side corners of short_front curve
SKIRT_SLIT_Z = 0.720                # m: mid-thigh start of the two side slits
SKIRT_SLIT_T = 1.10                 # rad from front centre where the slits begin
SKIRT_OPEN = (0.62, 1.58)           # rad at hem: (front panel edge, back panel edge)
SKIRT_TRIM_W = 0.018                # m width of cream trim along slits and hem
SKIRT_FLARE = 0.15                  # m/m outward flare below the belt
SKIRT_NV_HI, SKIRT_NV_LO = 10, 14   # row subdivisions above and below the slit top
SKIRT_NU_F, SKIRT_NU_B = 30, 46     # columns on front and back panels

CAPE_AXIS = (0.0, 0.036)            # m (x, y) vertical axis for capelet ray hull in arms-down pose
CAPE_TOP_Z = 1.404                  # m: collar seam height of the capelet
CAPE_OPEN_TOP = 0.065               # rad half-opening at the front throat
CAPE_OPEN_BOT = 0.195               # rad half-opening at the front hem V
CAPE_OPEN_VAR = (0.48, 0.58)        # rad half-opening (top, bot) when keyhole is open
CAPE_OPEN_V = (0.76, 0.82)          # rad half-opening (top, bot) when deep V is open
CAPE_EASE = 0.0095                  # m clearance over dressed shoulders and sleeves
CAPE_POINTS = 8                     # total hem points around the capelet (4 per side)
CAPE_SUB = 6                        # columns per half-tooth so every peak and valley sits on a column
CAPE_NV = 16
CAPE_DROP = (0.125, 0.145, 0.175)   # m drop from CAPE_TOP_Z at (front, shoulder, back)
CAPE_POINT_D = 0.036                # m depth of each pointed tooth
CAPE_STRIP_U, CAPE_STRIP_V = 0.24, 0.020   # m: one dashed-stitch tile (length, width)

HOOD_PHI = 1.28                     # rad half-span of the fallen hood around the back of the neck
HOOD_NU, HOOD_NV = 33, 14
HOOD_LEN = (0.070, 0.130)           # m drape length over the capelet back (sides, center back)
HOOD_TOP_Z = CAPE_TOP_Z + 0.008     # m center-back height where the hood meets the stand collar
HOOD_SIDE_DROP = 0.020              # m drop of hood seam toward the shoulder sides
HOOD_COLLAR_EASE = 0.0025           # m clearance of hood seam over collar/capelet (>= 2 mm)
HOOD_TUCK_EASE = 0.0025             # m clearance of rolled bottom edge over capelet (>= 2 mm)
HOOD_COWL_MAX = 0.024               # m cowl fold depth across the hood back
HOOD_ROLL_TUCK = 0.90               # u fraction where the bottom edge rolls inward

CLASP_Z = 1.362                     # m: center height of the round brass clasp
CLASP_R = 0.0145                    # m: radius of the round brass clasp
CLASP_LIFT = 0.0026                 # m: clasp lift over capelet (>= 2 mm)

CRYSTAL_V_Z = 1.275                 # m: top apex of chest crystal at mid-chest between the busts
CRYSTAL_V_Z_KEYHOLE = 1.335         # m: top apex when hanging inside keyhole opening
CRYSTAL_V_Z_V = 1.285               # m: top apex when hanging inside deep V opening
CRYSTAL_R = 0.0076                  # m: radius of the raw hexagonal crystal
CRYSTAL_H = 0.030                   # m: length of the crystal point (3 cm)
CRYSTAL_CORD_EASE = 0.0042          # m: cord clearance over the capelet/bodice/skin (>= 2.4 mm over r)
CRYSTAL_CLEAR = 0.0045              # m: back clearance of crystal in front of the bodice bridge
CORD_NECK_R = 0.0018                # m: radius of the leather pendant cord

BELT = dict(z=0.960, w=0.052, t=0.0074, buckle=(0.058, 0.058, 0.0085, 0.0055))
BELT_RIDGE_OFF = (0.0002, 0.0024)   # m over belt outer face: (base, peak) for LEA2 trim ridges
WAIST_CORD = dict(z=0.928, r=0.0036, knot_t=0.52, knot_r=0.0095, drop=0.205, brush_len=0.055, brush_r=(0.0042, 0.0115))

CORSET_BOT_Z = 0.945                # m: waist cincher bottom (covers SKIRT_TOP)
CORSET_TOP_Z = 1.150                # m: waist cincher top (just under the bust)
CORSET_EASE = 0.0094                # m: leather ease (>= 3.2 mm over bodice and skirt top)
CORSET_BODICE_CLEAR = CORSET_EASE - BODICE_EASE   # m: clearance of corset over bodice
CORSET_TRIM_W = 0.0075              # m: darker leather trim band along corset edges
CORSET_BUST_DIP = 0.016             # m: smooth front dip under the bust at bust 100
CORSET_DIP_ANG = (0.55, 1.25)       # rad: front span over which corset top dips under bust
CORSET_REMAP_Z0 = 1.040             # m: height above which corset rows track smooth top edge
CORSET_REMAP_R_Z1 = 1.100           # m: height where corset radial clearance reaches full under-bust envelope
CORSET_MAP_DZ = 0.004               # m: vertical step of corset under-surface radial map
CORSET_MAP_NT = 144                 # angular columns of corset under-surface radial map
CORSET_MAP_REACH = 0.45             # m: ray origin radius for corset under-surface map
CORSET_EDGE_SMOOTH = 6              # radial smoothing rounds along corset top edge and trim seam
CORSET_LACE_ROWS = 4                # X-crossings on corset front
CORSET_LACE_HALF = 0.020            # m: half-spacing of lacing eyelets across front center
CORSET_LACE_W = 0.0042              # m: width of cream lacing ribbon
CORSET_LACE_T = (0.0024, 0.0046)    # m: lacing lift over corset (>= 2 mm, separated between crossing layers)
CORSET_TIE_LEN = 0.045              # m: hanging cord tails at bottom of corset lacing

SASH_BOT_Z = 0.928                  # m: bottom of wide cloth sash
SASH_TOP_Z = 0.992                  # m: top of wide cloth sash
SASH_Z = 0.5 * (SASH_BOT_Z + SASH_TOP_Z)
SASH_EASE = 0.0094                  # m: sash ease (>= 3.2 mm over bodice and skirt top)
SASH_KNOT_T = -0.62                 # rad: sash knot angle on right hip (book off)
SASH_KNOT_T_BOOK = -0.32            # rad: sash knot shifted forward on right hip when book is on
SASH_KNOT_SZ = (0.044, 0.022, 0.036)  # m: (width, depth, height) of sash knot
SASH_TAIL_LEN = 0.250               # m: length of single hanging tail on right hip
SASH_TAIL_W = (0.026, 0.056)        # m: tail width (at knot, at bottom)
SASH_TAIL_EASE = (0.0085, 0.0155)   # m: tail clearance over skirt
SASH_SIT_LIFT = 0.006               # m: extra upward clearance of seated sash tail over skirt

BOOK_T = -0.88                      # rad (right hip)
BOOK_W = 0.130                      # m: width of book (13 cm, front-to-back)
BOOK_H = 0.170                      # m: height of book (17 cm)
BOOK_THICK = 0.030                  # m: thickness of book (3 cm)
BOOK_COVER_T = 0.0045               # m: leather cover board thickness
BOOK_OVERHANG = 0.0045              # m: cover overhang past the page block on three open sides
BOOK_SPINE_OUT = 0.0085             # m: raised spine projection beyond the back board edge
BOOK_SPINE_BANDS = 4                # raised horizontal ribs across the spine
BOOK_TOP_Z = 0.912                  # m: top height of book hanging below the belt
BOOK_HIP_CLEAR = 0.005              # m: clearance of book back cover outside the right-hip skirt
BOOK_STRAP_DX = 0.036               # m: half-spacing between the two belt suspension straps
BOOK_STRAP_W = 0.013                # m: width of the book suspension straps
BOOK_STRAP_CLEAR = 0.0024           # m: strap clearance over leather book covers (>= 2 mm)
BOOK_BUCKLE_SZ = (0.020, 0.022, 0.0040, 0.0030)   # m (w, h, frame, depth) brass strap buckle on belt
POUCH_T = 1.05                      # rad (left hip)
SCROLL_T = (1.50, 1.76)             # rad (left hip behind pouch: top, bottom)
SCROLL_Z = (0.935, 0.755)           # m: top, bottom heights of scroll case
SCROLL_R = 0.0185                   # m: outer radius of leather scroll tube
SCROLL_RING_SCALE = 1.12            # cap & strap ring outer scale (>= 2.2 mm over tube radius)

BOOT = dict(z0=0.150, z1=0.385, cuff=0.325, strap_z=0.352, strap_w=0.018, heel=-0.0180)
BOOT_SHAFT_LIFT = 0.0058            # m: extra shaft clearance below z=0.220 over last_boot upper
BOOT_CUFF_EASE = 0.0112             # m: boot cuff ease (>= 5.6 mm over shaft)
BOOT_STRAP_T = 0.0038               # m: boot strap thickness over cuff (>= 2 mm after decimation)
BOOT_TOECAP_LIFT = 0.0014           # m: extra lift of toe cap over upper (>= 3.8 mm total)

SIT_LAP_RAMP = 0.075                # m drop below belt over which skirt transitions onto the lap
SIT_THIGH_LEN = 0.365               # m skirt arc from pinned waist along thighs to front of knees
SIT_KNEE_FWD = 0.052                # m forward of LowerLeg head to front of kneecap
SIT_KNEE_OUT = 0.014                # m gentle forward bow as the hem bends over the knees
SIT_LAP_GAP = 0.010                 # m clearance of seated front panel above thighs
SIT_THIGH_SPAN = 0.130              # m half-width across both thighs bridged by front panel
SIT_THIGH_MID_X = 0.083             # m thigh centerline x used to bridge the gap between thighs
SIT_LEG_CLEAR = 0.008               # m minimum outward clearance from leg skin when seated
SIT_SIDE_SPAN = (0.75, 1.55)        # rad transition from front lap drape to hanging back panel
SIT_BACK_FALL = 0.180               # m drop below slit top over which back edges settle downward
SIT_SMOOTH_ITERS = 8                # edge-smoothing rounds for seated skirt drape

# ------------------------------------------------------------------ seed configuration & combos

BASE = dict(
    neck="collar",
    sleeves="bell",
    hem="long",
    belt="leather",
    capelet="on",
    book="on",
)
F_BASE = ("collar", "bell", "long", "leather", "on", "on")

NECKS = ("collar", "off", "keyhole", "v")
SLEEVES = ("bell", "detached", "none")
HEMS = ("long", "short_front", "mini")
BELTS = ("leather", "corset", "sash")
CAPELETS = ("on", "off")
BOOKS = ("on", "off")

# Muted robe colours (sRGB) for the variants sheet; Unity tints by seed later
ROBE_COLOURS = (
    (0.105, 0.155, 0.295),          # slate blue (base seed 0)
    (0.245, 0.115, 0.220),          # plum
    (0.105, 0.225, 0.140),          # forest green
    (0.145, 0.150, 0.165),          # charcoal
    (0.295, 0.095, 0.115),          # wine
)
SASH_COLOURS = (
    (0.440, 0.100, 0.120),          # muted wine
    (0.140, 0.220, 0.380),          # muted slate blue
    (0.140, 0.280, 0.170),          # muted forest green
    (0.300, 0.140, 0.260),          # muted plum
    (0.420, 0.210, 0.115),          # muted rust ochre
)

# 8 targets for the variants sheet: seed 0 (base) + 7 diverse seeds covering every option at least once
SHEET_TARGETS = (
    ("collar", "bell", "long", "leather", "on", "on"),
    ("off", "detached", "short_front", "corset", "off", "off"),
    ("keyhole", "none", "long", "sash", "off", "on"),
    ("v", "bell", "mini", "leather", "on", "on"),
    ("keyhole", "bell", "short_front", "sash", "on", "off"),
    ("v", "detached", "long", "corset", "off", "off"),
    ("off", "none", "mini", "sash", "off", "on"),
    ("collar", "none", "short_front", "corset", "on", "off"),
)
SHEET_SEEDS = (0, 234, 117, 110, 230, 361, 297, 351)

_ORDER = {}


def _combos_f():
    """All valid female mage outfit combinations (off-shoulder forces capelet off)."""
    out = []
    for neck, slv, hem, belt, book in itertools.product(NECKS, SLEEVES, HEMS, BELTS, BOOKS):
        caps = ("off",) if neck == "off" else CAPELETS
        for cap in caps:
            out.append((neck, slv, hem, belt, cap, book))
    return out


def _order(combos, base):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and base in allc
        random.Random(20261125).shuffle(allc)
        allc.remove(base)
        _ORDER[key] = [base] + allc
    return _ORDER[key]


def seeds():
    """How many variants the piece has (the seed cap)."""
    return len(_order(_combos_f, F_BASE))


def default_sheet_seeds():
    """8 seeds for the variants sheet: seed 0 and 7 diverse seeds covering every option."""
    return list(SHEET_SEEDS)


def variant(seed=0):
    """Variant parameter dict for `seed` (seed 0 = approved base; seed % count)."""
    o = _order(_combos_f, F_BASE)
    idx = seed % len(o)
    neck, slv, hem, belt, cap, book = o[idx]
    if idx == 0:
        col = ROBE_COLOURS[0]
        cape_col = PAL["cape"]
        sash_col = SASH_COLOURS[0]
    else:
        rc = random.Random(idx * 7919 + 17)
        col = rc.choice(ROBE_COLOURS)
        cape_col = PAL["cape"] if col == ROBE_COLOURS[0] else tuple(min(1.0, c * 1.35 + 0.03) for c in col)
        sash_choices = [s for s in SASH_COLOURS if sum(abs(a - b) for a, b in zip(s, col)) > 0.25] or list(SASH_COLOURS)
        sash_col = rc.choice(sash_choices)
    return dict(
        BASE,
        neck=neck,
        sleeves=slv,
        hem=hem,
        belt=belt,
        capelet=cap,
        book=book,
        colour=col,
        cape_colour=cape_col,
        sash_colour=sash_col,
        seed=idx,
    )


# ------------------------------------------------------------------ palette & 2K PBR materials

CLOTH_SHEEN = 0.12
TRIM_SHEEN = 0.16

PAL = dict(
    linen=(0.105, 0.155, 0.295),                 # dark slate blue linen robe (sRGB)
    cape=(0.170, 0.235, 0.405),                  # medium-dark slate blue for the wool capelet & hood (sRGB)
    sash=(0.440, 0.100, 0.120),                  # muted wine linen sash (sRGB)
    trim=(0.84, 0.79, 0.67),                     # warm cream trim, cuffs, cord & tassel
    brass=(0.64, 0.46, 0.22),                    # aged brass (no gold)
    leather=(0.34, 0.20, 0.11),                  # warm brown leather
    leather2=(0.22, 0.13, 0.075),                # darker brown leather (boot cuff, pouch flap, book, case cap)
    crystal=(0.52, 0.76, 0.92),                  # pale blue raw crystal
    paper=(0.76, 0.70, 0.56),                    # cream paper pages
)

_MAT_CFG = [None]


def mats(_set=None):
    p = PAL
    cfg = _MAT_CFG[0] or {}
    col_linen = cfg.get("colour", p["linen"])
    col_cape = cfg.get("cape_colour", p["cape"])
    col_sash = cfg.get("sash_colour", p["sash"])
    ci = ROBE_COLOURS.index(col_linen) if col_linen in ROBE_COLOURS else 0
    si = SASH_COLOURS.index(col_sash) if col_sash in SASH_COLOURS else 0
    tag = "" if ci == 0 else "_c%d" % ci
    stag = "" if si == 0 else "_s%d" % si
    pre = "maga_comun_"
    L = dict(adornos.LEATHER, **cl.GRAIN)
    cloth_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=4.5, nor=2.2, mix=0.55, grain=4.0, rough=(0.68, 0.96))
    wool_cfg = dict(at.DECOR_BORDE, emit=0.0, src="poly_wool_herringbone", rep=2.5, nor=2.2, mix=0.55, grain=4.0, rough=(0.72, 0.98))

    linen = pp.pbr_mat(pre + "lino" + tag, dict(cloth_cfg, col=col_linen), sheen=CLOTH_SHEEN)
    trim = pp.pbr_mat(pre + "crema", dict(cloth_cfg, col=p["trim"], rep=5.0, nor=1.8, mix=0.45, grain=3.0), sheen=TRIM_SHEEN)
    cape = pp.pbr_mat(pre + "capa" + tag, dict(wool_cfg, col=col_cape), sheen=CLOTH_SHEEN)
    sash = pp.pbr_mat(pre + "faja" + stag, dict(cloth_cfg, col=col_sash), sheen=CLOTH_SHEEN)
    for m in (linen, trim, cape, sash):
        adornos.wrinkle(m)

    brass = pp.pbr_mat(pre + "laton", dict(pp.SOFT["acero_borde"], col=p["brass"], grain=3.5, mix=0.45, nor=1.4, rough=(0.26, 0.62), emit=0.12))
    lea = pp.pbr_mat(pre + "cuero", dict(L, col=p["leather"]))
    lea2 = pp.pbr_mat(pre + "cuero2", dict(L, col=p["leather2"]))
    crystal = pp.pbr_mat(pre + "cristal", dict(pp.SOFT["acero_borde"], col=p["crystal"], metal=0.0, grain=2.5, mix=0.22, nor=0.8, rough=(0.06, 0.24), emit=0.12))
    paper = pp.pbr_mat(pre + "papel", dict(cloth_cfg, col=p["paper"], rep=8.0, nor=1.0, mix=0.45, grain=3.5, rough=(0.70, 0.95)), sheen=0.0)

    # 2K stitched hem for the capelet: dashed cream stitch line over the wrinkled wool maps
    hem_out = {k: os.path.join(pp.MAPS, "%s%s_%s.png" % (pre, "capa_pespunte" + tag, k)) for k in ("base", "ms", "nor")}
    if not all(os.path.exists(x) for x in hem_out.values()) or "bordar" in sys.argv:
        cv = gr.Cloth2K(gr.maps_of(cape), 2.5, CAPE_STRIP_U, CAPE_STRIP_V)
        col = tuple(comun.srgb_to_linear(c) for c in p["trim"])
        n_dash = 10
        step = CAPE_STRIP_U / n_dash
        for k in range(n_dash):
            x0 = k * step + 0.004
            cv.leaf([(x0, 0.010), (x0 + 0.013, 0.010)], lambda t: 0.0014, col, wrap=CAPE_STRIP_U)
        cv.save(hem_out)
    cape_hem = pp.pbr_mat(pre + "capa_pespunte" + tag, dict(maps=hem_out, rep=1.0, nor=1.6, metal=0.0, emit=0.0, col=col_cape), sheen=CLOTH_SHEEN)

    return [linen, trim, brass, lea, lea2, cape, cape_hem, crystal, paper, sash]


# ------------------------------------------------------------------ assembly & UVs

def own_uv(ob):
    """Restores custom UV islands (e.g., capelet dashed-stitch hem) from uv_propia after world_uv / lighten."""
    me = ob.data
    if "uv_propia" not in me.attributes:
        return
    uv = np.zeros(len(me.vertices) * 3)
    me.attributes["uv_propia"].data.foreach_get("vector", uv)
    uv = uv.reshape(-1, 3)
    layer = me.uv_layers.active.data
    for p in me.polygons:
        q = uv[list(p.vertices)]
        if (q[:, 0] > -8).all():
            q = q.copy()
            if q[0, 2] > 0 and np.ptp(q[:, 0]) > q[0, 2] / 2:
                q[q[:, 0] < q[:, 0].max() - q[0, 2] / 2, 0] += q[0, 2]
            for li, x in zip(p.loop_indices, q):
                layer[li].uv = x[:2]


def drop_unused_materials(ob):
    """Removes material slots not referenced by any polygon (A3)."""
    me = ob.data
    used = {p.material_index for p in me.polygons}
    for idx in reversed(range(len(me.materials))):
        if idx not in used:
            me.materials.pop(index=idx)


def clean_mesh(ob, merge_dist=1e-4, orient=False, skin=None):
    """Merges duplicate vertices cleanly, drops collapsed/loose geo (A4), and optionally orients components outward (A2)."""
    me = ob.data
    bm_m = bmesh.new()
    bm_m.from_mesh(me)
    bmesh.ops.remove_doubles(bm_m, verts=bm_m.verts[:], dist=merge_dist)
    bad_f = [f for f in bm_m.faces if len({v.index for v in f.verts}) < 3 or f.calc_area() < 1e-10]
    if bad_f:
        bmesh.ops.delete(bm_m, geom=bad_f, context="FACES_ONLY")
    loose = [v for v in bm_m.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm_m, geom=loose, context="VERTS")
    if orient and len(bm_m.faces):
        bm_m.faces.ensure_lookup_table()
        bm_m.normal_update()
        bvh_s = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T]) if skin is not None else None
        NP_s = bf.vnormals(skin.P0, skin.T) if skin is not None else None
        seen = set()
        for f0 in bm_m.faces:
            if f0.index in seen:
                continue
            comp, stack = [], [f0]
            seen.add(f0.index)
            while stack:
                f = stack.pop()
                comp.append(f)
                for e in f.edges:
                    for nf in e.link_faces:
                        if nf.index not in seen:
                            seen.add(nf.index)
                            stack.append(nf)
            bmesh.ops.recalc_face_normals(bm_m, faces=comp)
            bm_m.normal_update()
            if bvh_s is not None:
                vote = 0.0
                for f in comp:
                    c = f.calc_center_median()
                    loc, _, fi, _ = bvh_s.find_nearest(c)
                    t = skin.T[fi]
                    nn = (NP_s[t] * bf.bary_of(skin.P0, t, np.array(loc))[:, None]).sum(0)
                    ln = float(np.linalg.norm(nn))
                    if ln > 1e-9:
                        vote += f.calc_area() * float(f.normal.dot(Vector(nn / ln)))
                if vote < 0.0:
                    bmesh.ops.reverse_faces(bm_m, faces=comp)
    bm_m.to_mesh(me)
    bm_m.free()
    me.update()


def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    """Assembles one slot object on the female body/rig, tagging Common attributes and custom UVs."""
    _MAT_CFG[0] = cfg
    cj.mats = mats
    ob = cj.piece("maga_comun_%s_f" % NAMES[slot], "comun", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, "Tela", "Ligera"
    if cfg is not None:
        ob["semilla"], ob["variantes"] = cfg.get("seed", 0), seeds()
    uv = np.full((len(ob.data.vertices), 3), -9.0)
    own = np.zeros(len(ob.data.vertices))
    off = sum(L.cl.n + len(L.bidx) for L in layers)
    for D in [D for D in decos if D.v]:
        u = getattr(D, "uv", None)
        if u is not None and len(u) == len(D.v) and len(u[0]) == 3:
            uv[off:off + len(D.v)] = u
        own[off:off + len(D.v)] = 1.0
        off += len(D.v)
    ob.data.attributes.new("uv_propia", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", uv.ravel())
    ob.data.attributes.new("propio", "FLOAT", "POINT").data.foreach_set("value", own)
    own_uv(ob)
    drop_unused_materials(ob)
    return ob


def compact_part(V, F):
    """Prunes unreferenced vertices from a (V, F) solid after face filtering."""
    used = sorted({i for q, _ in F for i in q})
    mp = {old: new for new, old in enumerate(used)}
    return V[used], [(tuple(mp[i] for i in q), m) for q, m in F]


# ------------------------------------------------------------------ bodice & bell sleeves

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


def v_tip_zc(z0, z1, w_top, tip_r=V_NECK_TIP_R):
    """Circle center height offset above z0 tangent to straight V sides."""
    k = w_top / (z1 - z0)
    return tip_r * math.sqrt(1.0 + k * k) / k, k


def v_half_width(z, z0, z1, w_top, tip_r=V_NECK_TIP_R):
    """Half-width of straight-sided V neckline with rounded bottom point of radius tip_r."""
    zc, k = v_tip_zc(z0, z1, w_top, tip_r)
    h_v = z - z0
    hw_line = np.where(
        h_v >= zc / (1.0 + k * k),
        np.minimum(k * h_v, w_top * 1.15),
        np.sqrt(np.maximum(0.0, tip_r ** 2 - (h_v - zc) ** 2)),
    )
    return np.where(h_v > zc - tip_r, hw_line, 0.0)


def keyhole_half_width(z, z0, z1, half_w):
    """Half-width of teardrop keyhole opening at height z."""
    u = np.clip((z - z0) / (z1 - z0), 0.0, 1.0)
    return half_w * 1.25 * np.sqrt(np.sin(math.pi * u)) * ((1.0 - 0.999 * u) ** 0.35)


class BodiceLayer(cj.Even):
    """Bodice layer that keeps V/keyhole openings open on the closed bodice's bust bridge across all bust keys."""

    def __init__(self, *args, neck="off", hipf=0.0, closed_ref=None, **kwargs):
        self.neck = neck
        self.hipf = hipf
        self.closed_ref = closed_ref
        super().__init__(*args, **kwargs)

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if already or self.closed_ref is None or self.neck not in ("v", "keyhole"):
            return G, wall
        G_ref, _ = self.closed_ref.shape(P, NP)
        G0 = G if self.base is None else self.base[0]
        bust_u = bust_fraction(self.skin, P)
        x0, y0, z0 = G0[:, 0], G0[:, 1], G0[:, 2]
        x_out = lerp(V_NECK_X_OUT[0], V_NECK_X_OUT[1], sst(1.28, 1.39, z0))
        if self.neck == "v":
            z0_b, z1 = V_NECK_Z
            z0_t = z0_b - V_NECK_DROP_MAX * bust_u
            w_top = V_NECK_W + V_NECK_GROW_W * bust_u
            hw0 = np.where(z0 > z0_b, v_half_width(z0, z0_b, z1, V_NECK_W), 0.0)
            u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.02), 0.0, 1.0)
            z_above = np.where(z0 <= z1, lerp(z0_t, z1, (z0 - z0_b) / (z1 - z0_b)), z0)
            z_below = z0 + (z0_t - z0_b) * sst(V_NECK_Z_FADE[0], z0_b, z0)
            z_edge = np.where(z0 >= z0_b, z_above, z_below)
            z_t = lerp(z_edge, G[:, 2], sst(0.0, 0.85, u))
            x_edge = np.where(z_t > z0_t, v_half_width(z_t, z0_t, z1, w_top), 0.0)
            x_out_b = np.maximum(x_out, x_edge + 0.022)
            x_mon = lerp(x_edge, x_out_b, u)
            ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.25, 0.75, u))
            x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)
            w_front = (sst(0.02, -0.02, y0 + self.hipf)
                       * sst(V_NECK_Z_FADE[0], z0_b - 0.02, z0)
                       * (1.0 - sst(z1, V_NECK_Z_FADE[1], z0))
                       * (1.0 - sst(0.45, 1.0, u)))
        else:
            z0_k, z1_k = KEYHOLE_Z
            hw0 = np.where((z0 >= z0_k) & (z0 <= z1_k), keyhole_half_width(z0, z0_k, z1_k, KEYHOLE_HALF_W), 0.0)
            u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.02), 0.0, 1.0)
            z_t = lerp(z0, G[:, 2], sst(0.0, 0.85, u))
            x_edge = np.where((z_t >= z0_k) & (z_t <= z1_k),
                              keyhole_half_width(z_t, z0_k, z1_k, KEYHOLE_HALF_W + KEYHOLE_GROW_W * bust_u), 0.0)
            x_out_b = np.maximum(x_out, x_edge + 0.022)
            x_mon = lerp(x_edge, x_out_b, u)
            ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.25, 0.75, u))
            x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)
            w_front = (sst(0.02, -0.02, y0 + self.hipf)
                       * sst(z0_k - 0.04, z0_k - 0.01, z0)
                       * (1.0 - sst(z1_k + 0.01, z1_k + 0.04, z0))
                       * (1.0 - sst(0.85, 1.0, u)))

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
            # Smooth the outer transition band so no sharp vertical pinch forms along the lower sides of the bust.
            if self.neck == "v" and bust_u > 0.05:
                band = (w_front > 0.02) & (w_front < 0.98)
                if band.any():
                    adj = {}
                    for tri in self.cl.T:
                        a, b, c = int(tri[0]), int(tri[1]), int(tri[2])
                        for u0, v0 in ((a, b), (b, c), (c, a)):
                            adj.setdefault(u0, set()).add(v0)
                            adj.setdefault(v0, set()).add(u0)
                    band_ix = np.where(band)[0]
                    for step in range(6):
                        lam = 0.45 if step % 2 == 0 else -0.47  # Taubin smooth: removes pinch without shrinking cloth into skin
                        Gn = G.copy()
                        for bi in band_ix:
                            nbs = adj.get(int(bi))
                            if nbs:
                                Gn[bi] = G[bi] + lam * (G[list(nbs)].mean(axis=0) - G[bi])
                        G = Gn
            Nc = bf.vnormals(G, self.cl.T)
            wall = wall + (G[self.bidx] - G_prev[self.bidx])
            self.last = (G, Nc)
            if P is self.skin.P0:
                self.base = (G, Nc, wall)
        return G, wall


def cut_bodice(C, cfg=None):
    """Fitted bodice SDF for the four necklines (collar, off, keyhole, v) down to BODICE_BOT."""
    neck = (cfg or BASE)["neck"]
    z_neck = C.B["Neck"][2]

    def d(P, w):
        a, _, bt = C.torso(P)
        if neck == "off":
            top_z = lerp(OFF_TOP_Z[0], OFF_TOP_Z[1], bt)
            dd = np.minimum(top_z - P[:, 2], P[:, 2] - BODICE_BOT)
            return cl.no_limbs(dd, w, 0.48)
        if neck == "v":
            z0, z1 = V_NECK_Z
            z_nape = z_neck + V_NECK_NAPE_Z
            zc, _ = v_tip_zc(z0, z1, V_NECK_W)
            hw_front = np.where(P[:, 2] - z0 > zc - V_NECK_TIP_R, v_half_width(P[:, 2], z0, z1, V_NECK_W), -0.05)
            hw_back = V_NECK_W * sst(z1 - 0.05, z1, P[:, 2]) - 0.01
            o = lerp(hw_front, hw_back, bt)
            dd = np.minimum(a - o, P[:, 2] - BODICE_BOT)
            dd = np.minimum(dd, z_nape - P[:, 2])
            dd = np.minimum(dd, (0.45 - w("Neck")) * 0.06)
            return cl.no_limbs(dd, w, 0.48)
        z_top = z_neck + COLLAR_H
        dd = np.minimum(z_top - P[:, 2], P[:, 2] - BODICE_BOT)
        if neck == "keyhole":
            z0, z1 = KEYHOLE_Z
            hw = keyhole_half_width(P[:, 2], z0, z1, KEYHOLE_HALF_W)
            dz_out = np.maximum(z0 - P[:, 2], P[:, 2] - z1)
            d_hole = np.where((P[:, 2] >= z0) & (P[:, 2] <= z1), a - hw, np.hypot(a, dz_out))
            dd = np.where(bt < 0.5, np.minimum(dd, d_hole), dd)
        return cl.no_limbs(dd, w, 0.48)
    return d


def bodice_folds(C, cfg=None):
    """Subtle stand-collar ridge (collar/keyhole only) and gathered linen ease above the belt."""
    neck = (cfg or BASE)["neck"]
    has_collar = neck in ("collar", "keyhole")
    z_neck = C.B["Neck"][2]

    def extra(G):
        ang = np.arctan2(G[:, 0], -(G[:, 1] + C.M["hipf"]))
        collar = 0.0018 * sst(z_neck - 0.005, z_neck + 0.006, G[:, 2]) if has_collar else 0.0
        waist = 0.0016 * np.exp(-((G[:, 2] - 0.975) / 0.032) ** 2) * (0.5 + 0.5 * np.sin(24 * ang + 1.1 * np.sin(4 * ang)))
        chest_ease = 0.0012 * sst(C.z(1.10), C.z(1.22), G[:, 2])
        return collar + waist + chest_ease
    return extra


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


def arm_profile(skin, C, side, xs, phis):
    """Piecewise arm axis and skin radius round the arm (UpperArm -> LowerArm -> Hand)."""
    T = skin.T[(skin.P0[skin.T][:, :, 0] * side > 0.10).all(1) & (skin.warm[skin.T] > 0.3).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in T])
    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    R = np.zeros((len(phis), len(xs)))
    A = np.zeros((len(xs), 3))
    for j, x in enumerate(xs):
        if x <= E[0]:
            A[j] = lerp(U, E, (x - U[0]) / (E[0] - U[0]))
        else:
            A[j] = lerp(E, H, (x - E[0]) / (H[0] - E[0]))
        A[j, 0] = side * x
        for i, f in enumerate(phis):
            hit = bvh.ray_cast(Vector(A[j]), Vector((0, math.sin(f), math.cos(f))), 0.12)
            R[i, j] = hit[3] if hit[0] is not None else 0.036
    for _ in range(3):
        R = 0.5 * R + 0.25 * (np.roll(R, 1, 0) + np.roll(R, -1, 0))
    return A, R


def shell_oriented(G, N, thick, mat, closed=True, inner=6):
    """Thickened grid shell with explicit outward winding on outer, inner and open rim faces."""
    nu, nv = G.shape[:2]
    V, F, _ = gu.shell(G, N, thick, mat, closed=closed, inner=inner)
    o = nu * nv
    Nn = N.reshape(-1, 3)
    ax0 = G[:, 0] - G[:, 1]
    ax1 = G[:, -1] - G[:, -2]
    F2 = []
    for q, m in F:
        in_ = [k >= o for k in q]
        if not any(in_):
            nrm = Nn[list(q)].sum(0)
        elif all(in_):
            nrm = -Nn[[k - o for k in q]].sum(0)
        else:
            j0 = min((k % o) % nv for k in q)
            i0 = (q[0] % o) // nv
            nrm = ax0[i0] if j0 == 0 else ax1[i0]
        p = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
        F2.append((q if p @ nrm >= 0 else q[::-1], m))
    return compact_part(V, F2)


def sleeve_weights(skin, C, V, side):
    """Weights along the sleeve: shoulder/armhole from skin, blending smoothly to 100% LowerArm past the elbow."""
    W = gr.nearest_w(skin, V, side)
    mine = "Left" if side > 0 else "Right"
    up_i = skin.groups.index(mine + "UpperArm")
    lo_i = skin.groups.index(mine + "LowerArm")
    sh_i = skin.groups.index(mine + "Shoulder")
    for k, g in enumerate(skin.groups):
        if k not in (up_i, lo_i, sh_i):
            W[:, up_i] += W[:, k]
            W[:, k] = 0.0
    E_x = C.B["LowerArm"][0]
    fore = sst(E_x - 0.035, E_x + 0.035, np.abs(V[:, 0]))
    W_fore = np.zeros_like(W)
    W_fore[:, lo_i] = 1.0
    W = W * (1.0 - fore[:, None]) + W_fore * fore[:, None]
    bad = W.sum(1) < 1e-4
    W[bad, up_i] = 1.0
    return W / W.sum(1)[:, None]


def sleeves(car, skin, C, cfg=None):
    """Bell sleeves (full, off-shoulder, detached at mid upper arm, or none) with turned-back cream cuffs."""
    cfg = cfg or BASE
    mode = cfg["sleeves"]
    if mode == "none":
        return np.zeros((0, 3)), [], np.zeros((0, len(skin.groups)))

    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    xb, xc = E[0] + SLEEVE_FLARE_START, H[0] - SLEEVE_END_IN
    top_band = (mode == "detached") or (cfg["neck"] == "off")
    if mode == "detached":
        xa = lerp(U[0], E[0], SLEEVE_DETACHED_T)
        xs = np.concatenate([
            [xa, xa + 0.5 * SLEEVE_BAND_LEN, xa + SLEEVE_BAND_LEN],
            np.linspace(xa + SLEEVE_BAND_LEN, xb, 6, endpoint=False)[1:],
            np.linspace(xb, xc, SLEEVE_ROWS - 10),
        ])
    elif cfg["neck"] == "off":
        xa = U[0] + SLEEVE_OFF_START
        xs = np.concatenate([
            [xa, xa + 0.5 * SLEEVE_BAND_LEN, xa + SLEEVE_BAND_LEN],
            np.linspace(xa + SLEEVE_BAND_LEN, xb, 7, endpoint=False)[1:],
            np.linspace(xb, xc, SLEEVE_ROWS - 10),
        ])
    else:
        xa = U[0] + SLEEVE_START
        xs = np.concatenate([np.linspace(xa, xb, 10, endpoint=False), np.linspace(xb, xc, SLEEVE_ROWS - 10)])
    phis = np.linspace(-math.pi, math.pi, SLEEVE_N, endpoint=False)
    nv = len(xs)
    cuff_k = 5
    thick_row = lerp(SLEEVE_THICK_SHOULDER, SLEEVE_THICK_WRIST, sst(nv - 8, nv - 5, np.arange(nv)))

    all_verts, all_weights = [], []
    for side in (1, -1):
        A, R = arm_profile(skin, C, side, xs, phis)
        G = np.zeros((SLEEVE_N, nv, 3))
        for i, f in enumerate(phis):
            outer = 0.22 + 0.78 * (0.5 + 0.5 * math.cos(f))
            for j, x in enumerate(xs):
                s = max(0.0, (x - xb) / (xc - xb))
                tuck = lerp(0.0018, 0.0056, float(sst(xa, xa + 0.032, x)))
                band_lift = SLEEVE_BAND_LIFT * (1.0 if j == 1 else 0.4) if (top_band and j < 2) else 0.0
                bell = (s ** 1.45) * (SLEEVE_BELL[0] + SLEEVE_BELL[1] * outer)
                fold = 0.0055 * (s ** 1.2) * outer * math.sin(6 * f + 0.8 * side + 1.5 * s)
                r = R[i, j] + tuck + band_lift + bell + fold
                G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * r
        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - A[None]) * N).sum() < 0:
            N = -N

        # Bell sleeve: inner lining at open wrist (>= 2.5 mm thick), no hidden shoulder inner faces
        G_in = G - N * thick_row[None, :, None]
        V_raw = np.vstack([G.reshape(-1, 3), G_in.reshape(-1, 3)])
        o = SLEEVE_N * nv
        idx = lambda i, j: (i % SLEEVE_N) * nv + j  # noqa: E731
        F_raw = []
        for i in range(SLEEVE_N):
            for j in range(nv - 1):
                q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                m = TRIM if (top_band and j < 2) else LINEN
                F_raw.append((q, m))
                if j >= nv - 1 - SLEEVE_INNER_WRIST:
                    F_raw.append((tuple(o + k for k in q[::-1]), LINEN))
            F_raw.append(((idx(i, 0), idx(i + 1, 0), o + idx(i + 1, 0), o + idx(i, 0)), TRIM if top_band else LINEN))
            F_raw.append(((idx(i, nv - 1), idx(i + 1, nv - 1), o + idx(i + 1, nv - 1), o + idx(i, nv - 1)), LINEN))
        Nn = N.reshape(-1, 3)
        ax0 = G[:, 0] - G[:, 1]
        ax1 = G[:, -1] - G[:, -2]
        F2 = []
        for q, m in F_raw:
            in_ = [k >= o for k in q]
            if not any(in_):
                nrm = Nn[list(q)].sum(0)
            elif all(in_):
                nrm = -Nn[[k - o for k in q]].sum(0)
            else:
                j0 = min((k % o) % nv for k in q)
                i0 = (q[0] % o) // nv
                nrm = ax0[i0] if j0 == 0 else ax1[i0]
            p = np.cross(V_raw[q[1]] - V_raw[q[0]], V_raw[q[2]] - V_raw[q[0]])
            F2.append((q if p @ nrm >= 0 else q[::-1], m))
        V, F = compact_part(V_raw, F2)
        W = sleeve_weights(skin, C, V, side)
        car.put(V, F, W)
        all_verts.append(V)
        all_weights.append(W)

        # Turned-back cream cuff over the last cuff_k rings of the bell (>= 2.6 mm over bell, closed rims, no hidden inner sheet)
        Gc = np.zeros((SLEEVE_N, cuff_k, 3))
        Gc_in = np.zeros((SLEEVE_N, cuff_k, 3))
        for k in range(cuff_k):
            u = k / (cuff_k - 1)
            j = nv - 1 - k
            lift = lerp(SLEEVE_CUFF_LIFT[0], SLEEVE_CUFF_LIFT[1], u ** 0.85)
            in_off = lerp(SLEEVE_CUFF_IN_OFF[0], SLEEVE_CUFF_IN_OFF[1], u)
            Gc[:, k] = G[:, j] + N[:, j] * lift
            Gc_in[:, k] = G[:, j] + N[:, j] * in_off
        Nc = gu.grid_normals(np.concatenate([Gc[-1:], Gc, Gc[:1]]))[1:-1]
        if ((Gc - A[-cuff_k:][::-1][None]) * Nc).sum() < 0:
            Nc = -Nc
        Vc_raw = np.vstack([Gc.reshape(-1, 3), Gc_in.reshape(-1, 3)])
        oc = SLEEVE_N * cuff_k
        idxc = lambda i, k: (i % SLEEVE_N) * cuff_k + k  # noqa: E731
        Fc_raw = []
        for i in range(SLEEVE_N):
            for k in range(cuff_k - 1):
                Fc_raw.append(((idxc(i, k), idxc(i + 1, k), idxc(i + 1, k + 1), idxc(i, k + 1)), TRIM))
            Fc_raw.append(((idxc(i, 0), idxc(i + 1, 0), oc + idxc(i + 1, 0), oc + idxc(i, 0)), TRIM))
            Fc_raw.append(((idxc(i, cuff_k - 1), idxc(i + 1, cuff_k - 1), oc + idxc(i + 1, cuff_k - 1), oc + idxc(i, cuff_k - 1)), TRIM))
        Ncn = Nc.reshape(-1, 3)
        axc0 = Gc[:, 0] - Gc[:, 1]
        axc1 = Gc[:, -1] - Gc[:, -2]
        Fc2 = []
        for q, m in Fc_raw:
            in_ = [k >= oc for k in q]
            if not any(in_):
                nrm = Ncn[list(q)].sum(0)
            else:
                j0 = min((k % oc) % cuff_k for k in q)
                i0 = (q[0] % oc) // cuff_k
                nrm = axc0[i0] if j0 == 0 else axc1[i0]
            p = np.cross(Vc_raw[q[1]] - Vc_raw[q[0]], Vc_raw[q[2]] - Vc_raw[q[0]])
            Fc2.append((q if p @ nrm >= 0 else q[::-1], m))
        Vc, Fc = compact_part(Vc_raw, Fc2)
        Wc = sleeve_weights(skin, C, Vc, side)
        car.put(Vc, Fc, Wc)
        all_verts.append(Vc)
        all_weights.append(Wc)
    return np.vstack(all_verts), [q for q, _, _, _ in car.f], np.vstack(all_weights)


# ------------------------------------------------------------------ skirt (long, short_front, mini)

def skirt(C, skin, bodice, hm, cfg):
    """Linen skirt under the belt: long with side slits, short curved front + long back, or closed mini at mid-thigh."""
    ax, zs_hm, ts_hm, R_hm = hm
    hem_mode = cfg["hem"]
    top = SKIRT_TOP
    slit_t = SKIRT_SLIT_T
    front_t, back_t = SKIRT_OPEN
    trim_w = SKIRT_TRIM_W
    has_slits = hem_mode != "mini"

    if hem_mode == "mini":
        zs_all = np.concatenate([np.linspace(top, SKIRT_MINI_Z + trim_w, SKIRT_NV_HI + SKIRT_NV_LO + 1), [SKIRT_MINI_Z]])
        nv = len(zs_all)
        j_slit = nv
        hem_z_long = SKIRT_MINI_Z
    else:
        zs_hi = np.linspace(top, SKIRT_SLIT_Z, SKIRT_NV_HI + 1)[:-1]
        zs_lo = np.linspace(SKIRT_SLIT_Z, SKIRT_HEM_Z + trim_w, SKIRT_NV_LO + 1)
        zs_all = np.concatenate([zs_hi, zs_lo, [SKIRT_HEM_Z]])
        nv = len(zs_all)
        j_slit = SKIRT_NV_HI
        hem_z_long = SKIRT_HEM_Z

    def build_panel(nu, t_lo_fn, t_hi_fn, col_hem_fn=None):
        V = np.zeros((nv, nu, 3))
        T_ = np.zeros((nv, nu))
        free = np.zeros((nv, nu))
        if col_hem_fn is None:
            Z_grid = np.repeat(zs_all[:, None], nu, axis=1)
        else:
            Z_grid = np.zeros((nv, nu))
            for i in range(nu):
                u_i = 2.0 * i / (nu - 1) - 1.0
                zh = col_hem_fn(u_i)
                Z_grid[:j_slit, i] = zs_all[:j_slit]
                Z_grid[j_slit:-1, i] = np.linspace(SKIRT_SLIT_Z, zh + trim_w, SKIRT_NV_LO + 1)
                Z_grid[-1, i] = zh
        for j in range(nv):
            z_row = float(Z_grid[j].mean())
            t0, t1 = t_lo_fn(z_row), t_hi_fn(z_row)
            if has_slits:
                r_approx = max(0.14, float(np.interp(0.5 * (t0 + t1), ts_hm, R_hm[np.argmin(np.abs(zs_hm - z_row))], period=2 * math.pi)) + SKIRT_FLARE * max(0.0, top - z_row - 0.032))
                dt = min(trim_w / r_approx, 0.25 * (t1 - t0))
                ts_row = np.concatenate([[t0], np.linspace(t0 + dt, t1 - dt, nu - 2), [t1]])
            else:
                ts_row = np.linspace(t0, t1, nu)
            for i, t in enumerate(ts_row):
                z = float(Z_grid[j, i])
                z_col_hem = float(Z_grid[-1, i])
                drop = top - z
                flare = SKIRT_FLARE * max(0.0, drop - 0.032)
                ease = lerp(SKIRT_TOP_EASE, 0.0090, float(sst(0.032, 0.11, drop)))
                tt = (t + math.pi) % (2 * math.pi) - math.pi
                r0 = float(np.interp(tt, ts_hm, R_hm[np.argmin(np.abs(zs_hm - z))], period=2 * math.pi))
                fold = 0.016 * float(sst(0.04, 0.30, drop)) * (0.5 + 0.5 * math.sin(10 * t + 0.8))
                fold += 0.004 * float(sst(0.05, 0.25, drop)) * math.sin(20 * t)
                r = r0 + ease + flare + fold
                V[j, i] = (ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z)
                T_[j, i] = tt
                free[j, i] = float(sst(0.032, max(0.20, top - z_col_hem), drop))
        return V, T_, free

    def edge_f(z):
        return lerp(slit_t, front_t, float(sst(SKIRT_SLIT_Z, hem_z_long, z))) if (has_slits and z < SKIRT_SLIT_Z) else slit_t

    def edge_b(z):
        return lerp(slit_t, back_t, float(sst(SKIRT_SLIT_Z, hem_z_long, z))) if (has_slits and z < SKIRT_SLIT_Z) else slit_t

    front_hem_fn = (lambda u: lerp(SKIRT_SHORT_FRONT_Z, SKIRT_SLIT_Z - SKIRT_SHORT_CORNER_DROP, u * u)) if hem_mode == "short_front" else None
    Vf, Tf, ff = build_panel(SKIRT_NU_F, lambda z: -edge_f(z), lambda z: edge_f(z), col_hem_fn=front_hem_fn)
    Vb, Tb, fb = build_panel(SKIRT_NU_B, lambda z: edge_b(z), lambda z: 2 * math.pi - edge_b(z))

    # Build shared vertex buffer, welding the front and back boundary columns where closed
    off_b = nv * SKIRT_NU_F
    V_all = np.vstack([Vf.reshape(-1, 3), Vb.reshape(-1, 3)])
    T_all = np.concatenate([Tf.ravel(), Tb.ravel()])
    free_all = np.concatenate([ff.ravel(), fb.ravel()])

    idx_b = np.arange(nv * SKIRT_NU_B).reshape(nv, SKIRT_NU_B) + off_b
    weld_rows = range(nv) if not has_slits else range(j_slit + 1)
    for j in weld_rows:
        idx_b[j, 0] = j * SKIRT_NU_F + (SKIRT_NU_F - 1)   # +slit_t seam
        idx_b[j, -1] = j * SKIRT_NU_F + 0                 # -slit_t seam

    faces = []
    for nu, idx_fn in ((SKIRT_NU_F, lambda j, i: j * SKIRT_NU_F + i),
                       (SKIRT_NU_B, lambda j, i: int(idx_b[j, i]))):
        for j in range(nv - 1):
            for i in range(nu - 1):
                is_hem = (j == nv - 2)
                is_slit = has_slits and (j >= j_slit) and (i == 0 or i == nu - 2)
                mat = TRIM if (is_hem or is_slit) else LINEN
                q = (idx_fn(j, i), idx_fn(j + 1, i), idx_fn(j + 1, i + 1), idx_fn(j, i + 1))
                faces.append((q, mat))

    used = sorted({k for q, _ in faces for k in q})
    remap = np.full(len(V_all), -1, int)
    remap[used] = np.arange(len(used))
    V = V_all[used]
    T_ = T_all[used]
    free = free_all[used]
    faces = [(tuple(int(remap[k]) for k in q), m) for q, m in faces]

    rad_out = V - np.array((ax[0], ax[1], 0.0))
    rad_out[:, 2] = 0.0
    faces = gr.face_out(faces, V, rad_out)

    g = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    zh = C.B["UpperLeg"][2]
    ramp = sst(cj.HIP_RAMP[0], cj.HIP_RAMP[1], zh - V[:, 2])
    share = lerp(cj.FOLLOW[0], cj.FOLLOW[1], (1.0 - np.cos(T_)) / 2.0) * ramp
    share = share * sst(0.0, cj.CENTRE, np.minimum(np.abs(T_), math.pi - np.abs(T_)))

    def weights(A):
        W = A * (1.0 - ramp)[:, None]
        W[:, g["Hips"]] += ramp - share
        W[np.arange(len(V)), np.where(T_ > 0, g["LeftUpperLeg"], g["RightUpperLeg"])] += share
        return W

    F = cj.Free(bodice, V, faces, W=weights, free=free)
    zi = np.clip((zs_hm[0] - V[:, 2]) / (zs_hm[0] - zs_hm[1]), 0, len(zs_hm) - 1.001)
    ti = (T_ - ts_hm[0]) / (ts_hm[1] - ts_hm[0])
    i0, j0 = zi.astype(int), np.floor(ti).astype(int)
    fi, fj = zi - i0, ti - j0

    def shell(P, G):
        D = cj.hang_map(C, skin, zs_hm[0], 0.28, bodice, P=P, G=G)[3] - R_hm
        at_ = lambda i, j: D[np.minimum(i, len(zs_hm) - 1), j % len(ts_hm)]  # noqa: E731
        d = (at_(i0, j0) * (1 - fi) * (1 - fj) + at_(i0 + 1, j0) * fi * (1 - fj)
             + at_(i0, j0 + 1) * (1 - fi) * fj + at_(i0 + 1, j0 + 1) * fi * fj)
        return np.stack([d * np.sin(T_), -d * np.cos(T_), np.zeros(len(d))], 1)

    F.shell = shell
    return F


# ------------------------------------------------------------------ capelet, fallen hood & brass clasp

def cap_weights(skin, P_down, G, ts_grid):
    """Capelet weights in arms-down pose: torso + limited shoulder/upper-arm on each side, fading down."""
    nu, nv = G.shape[:2]
    W = cl.nearest_weights(skin, P_down, G.reshape(-1, 3)).reshape(nu, nv, -1)
    lu = skin.groups.index("LeftUpperArm")
    ru = skin.groups.index("RightUpperArm")
    ls = skin.groups.index("LeftShoulder")
    rs = skin.groups.index("RightShoulder")
    chest = [i for i, g in enumerate(skin.groups) if g in ("Chest", "UpperChest", "Spine")]
    uc = skin.groups.index("UpperChest")
    for i, g in enumerate(skin.groups):
        if i in (lu, ru, ls, rs) or g in ("Chest", "UpperChest", "Spine", "Neck"):
            continue
        if "Leg" in g or g == "Hips" or "Head" in g:
            W[..., chest[-1]] += W[..., i]
            W[..., i] = 0.0
        elif g.startswith("Left"):
            W[..., lu] += W[..., i]
            W[..., i] = 0.0
        elif g.startswith("Right"):
            W[..., ru] += W[..., i]
            W[..., i] = 0.0
    # Keep Left arm weights only on left half (t < pi) and Right on right half (t > pi)
    left_mask = (ts_grid < math.pi)[:, None]
    W[..., uc] += np.where(left_mask, W[..., ru] + W[..., rs], W[..., lu] + W[..., ls])
    W[..., ru] = np.where(left_mask, 0.0, W[..., ru])
    W[..., rs] = np.where(left_mask, 0.0, W[..., rs])
    W[..., lu] = np.where(left_mask, W[..., lu], 0.0)
    W[..., ls] = np.where(left_mask, W[..., ls], 0.0)
    # Limit UpperArm share to 0.45 and fade toward the pointed hem so raised arms do not lift a disc
    v_grid = np.linspace(0.0, 1.0, nv)[None, :]
    arm_cap = 0.45 * (1.0 - sst(0.25, 0.90, v_grid))
    for u_idx in (lu, ru):
        excess = np.maximum(0.0, W[..., u_idx] - arm_cap)
        W[..., u_idx] -= excess
        W[..., uc] += excess
    for _ in range(30):
        a = np.pad(W, ((1, 1), (1, 1), (0, 0)), mode="edge")
        W = 0.4 * W + 0.15 * (a[2:, 1:-1] + a[:-2, 1:-1] + a[1:-1, 2:] + a[1:-1, :-2])
    return W / W.sum(2)[..., None]


def capelet_and_hood(car, skin, C, body, rig, bodice, slv_V, slv_F, slv_W, cfg):
    """Short pointed shoulder capelet with dashed cream stitch hem, fallen hood behind neck, and brass clasp."""
    P_down = gu.posed(body, rig, fp.arms_down)
    M = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()

    # Pose bodice & sleeves in arms_down to build the dressed shoulder hull
    bod_W = bf.mix(bodice.cl.S, skin.Wb, bodice.cl.n)
    bod_P = bm.pose_v(bodice.base[0], bod_W, M)
    slv_P = bm.pose_v(slv_V, slv_W, M) if len(slv_V) else np.zeros((0, 3))

    low_skin = (skin.warm > 0.5) & (P_down[:, 2] < 1.24)
    skin_polys = [tuple(t) for t in skin.T if not low_skin[t].any()]
    o1 = len(P_down)
    o2 = o1 + len(bod_P)
    all_pts = [tuple(p) for p in np.vstack([P_down, bod_P, slv_P])]
    all_polys = (skin_polys
                 + [tuple(int(v) + o1 for v in t) for t in bodice.cl.T]
                 + [tuple(int(v) + o2 for v in q) for q in slv_F])
    bvh = BVHTree.FromPolygons(all_pts, all_polys)

    c = np.array(CAPE_AXIS)
    zs = np.arange(1.445, 1.12, -0.004)
    nu = CAPE_POINTS * CAPE_SUB * 2 + 1       # 97 columns: every peak and valley lands on a column
    open_var = cfg["neck"] in ("keyhole", "v")
    open_top, open_bot = (CAPE_OPEN_V if cfg["neck"] == "v" else CAPE_OPEN_VAR) if open_var else (CAPE_OPEN_TOP, CAPE_OPEN_BOT)
    ts_base = np.linspace(open_top, 2 * math.pi - open_top, nu)
    R = np.zeros((len(zs), nu))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts_base):
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((c[0], c[1], z)) + d * 0.40, -d, 0.40)
            R[i, j] = 0.40 - hit[3] if hit[0] is not None else 0.0
            if i:
                R[i, j] = max(R[i, j], R[i - 1, j] - 0.0002)
    for _ in range(8):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], (R[:, 2:] + R[:, :-2]) / 2.0)
    for _ in range(5):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], 0.5 * R[:, 1:-1] + 0.25 * (R[:, 2:] + R[:, :-2]))
        R[1:-1] = np.maximum(R[1:-1], (R[2:] + R[:-2]) / 2.0)
    R = R + CAPE_EASE

    # Pointed hem height per column: peaks at columns 6, 18, 30, 42, 54, 66, 78, 90; valleys at 0, 12, ..., 96
    nv = CAPE_NV
    half_nu = nu // 2
    prof = np.zeros((nu, 121, 2))
    vs = np.linspace(0.0, 1.0, 121)
    hem_z_col = np.zeros(nu)
    for j in range(nu):
        t = ts_base[j]
        front_back = (1.0 - math.cos(t)) / 2.0       # 0 front .. 1 back
        shoulder = math.sin(t) ** 2
        base_drop = lerp(CAPE_DROP[0], CAPE_DROP[2], front_back) + (CAPE_DROP[1] - 0.5 * (CAPE_DROP[0] + CAPE_DROP[2])) * shoulder
        # Sharp triangular points along the lower edge
        phase = (j % (2 * CAPE_SUB)) / (2 * CAPE_SUB)    # 0 valley .. 0.5 peak .. 1 valley
        tooth = max(0.0, 1.0 - abs(2.0 * phase - 1.0)) ** 0.95
        front_fade = min(1.0, abs(j - 0) / 5.0, abs(nu - 1 - j) / 5.0)
        hem = CAPE_TOP_Z - base_drop - CAPE_POINT_D * tooth * (0.35 + 0.65 * front_fade)
        hem_z_col[j] = hem
        sel = zs >= hem - 0.004
        pr = np.stack([R[sel, j], zs[sel]], 1)
        pr = pr[int(np.argmax((pr[:, 0] >= 0.068) | (pr[:, 1] <= CAPE_TOP_Z))):]
        q = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(pr, axis=0).T))])
        prof[j] = np.stack([np.interp(vs * q[-1], q, pr[:, k]) for k in (0, 1)], 1)

    G = np.zeros((nu, nv, 3))
    for j in range(nu):
        t0 = ts_base[j]
        # Widen the front V slightly downward below the clasp
        v_len = max(0.10, CAPE_TOP_Z - hem_z_col[j])
        vv = np.concatenate([np.linspace(0.0, 1.0 - CAPE_STRIP_V / v_len, nv - 1), [1.0]])
        side_front = max(0.0, 1.0 - min(j, nu - 1 - j) / float(CAPE_SUB))
        sg = 1.0 if j < half_nu else -1.0
        for k, v in enumerate(vv):
            t = t0 + sg * (open_bot - open_top) * sst(0.12, 0.85, v) * side_front
            r_, z_ = prof[j, int(round(v * 120))]
            flare = 0.018 * (v ** 1.4)
            fold = 0.0055 * sst(0.15, 0.90, v) * (0.5 + 0.5 * math.sin(CAPE_POINTS * t))
            r_ += flare + fold
            G[j, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)

    ax = np.array((c[0], c[1], 1.25))
    N = gu.grid_normals(G)
    if ((G - ax) * N).sum() < 0:
        N = -N

    W = cap_weights(skin, P_down, G, ts_base)
    V_flat = G.reshape(-1, 3)
    W_flat = W.reshape(-1, W.shape[2])
    assert np.isfinite(V_flat).all() and np.isfinite(W_flat).all() and (W_flat.sum(1) > 1e-6).all()

    faces = []
    for q, m in gr.grid_faces(nu, nv, CAPE, closed=False):
        j_min = min(k % nv for k in q)
        faces.append((q, CAPE_HEM if j_min >= nv - 2 else m))
    faces = gr.face_out(faces, V_flat, N.reshape(-1, 3))

    hem_pts = G[:, -1]
    arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(hem_pts, axis=0), axis=1))]) / CAPE_STRIP_U
    uv = np.full((nu * nv, 3), -9.0)
    idx_col = np.arange(nu) * nv
    uv[idx_col + nv - 1] = np.stack([arc, np.zeros(nu), np.zeros(nu)], 1)
    uv[idx_col + nv - 2] = np.stack([arc, np.ones(nu), np.zeros(nu)], 1)

    v_grid = np.repeat(np.linspace(0.0, 1.0, nv)[None, :], nu, axis=0)
    free = sst(0.18, 1.0, v_grid).ravel()
    V_cape_T = gu.unpose(V_flat, W_flat, M)
    car.put(V_cape_T, faces, W_flat, free=free, uv=uv)

    # Fallen hood behind the neck resting smoothly from the stand collar onto the upper back of the capelet
    if cfg.get("hood", True):
        phis_h = np.linspace(-HOOD_PHI, HOOD_PHI, HOOD_NU)
        Gh = np.zeros((HOOD_NU, HOOD_NV, 3))
        uc_i = skin.groups.index("UpperChest")
        nk_i = skin.groups.index("Neck")
        Wh = np.zeros((HOOD_NU, HOOD_NV, len(skin.groups)))
        hood_pts = [tuple(p) for p in bod_P] + [tuple(p) for p in V_flat]
        hood_polys = ([tuple(int(v) for v in t) for t in bodice.cl.T]
                      + [tuple(int(v) + len(bod_P) for v in q) for q, _ in faces])
        bvh_hood = BVHTree.FromPolygons(hood_pts, hood_polys)
        for i, phi in enumerate(phis_h):
            t = math.pi - phi
            cf = math.cos(phi / (2.0 * HOOD_PHI / math.pi))
            z_start = HOOD_TOP_Z - HOOD_SIDE_DROP * (1.0 - max(0.0, math.cos(phi)))
            L_h = lerp(HOOD_LEN[0], HOOD_LEN[1], max(0.0, math.cos(phi)) ** 1.6)
            for k in range(HOOD_NV):
                u = k / (HOOD_NV - 1)
                z_ = z_start - L_h * min(u / HOOD_ROLL_TUCK, 1.0)
                d = Vector((math.sin(t), -math.cos(t), 0.0))
                hit = bvh_hood.ray_cast(Vector((c[0], c[1], z_)) + d * 0.40, -d, 0.40)
                r_base = 0.40 - hit[3] if hit[0] is not None else 0.068
                # Smoothly hug the collar at u = 0, swell into cowl folds, and tuck under at u = 1
                fold_s = (HOOD_COWL_MAX * math.sin(math.pi * min(u / 0.92, 1.0)) ** 0.8
                          + 0.005 * math.sin(3 * math.pi * u) * math.sin(math.pi * u)) * (0.45 + 0.55 * cf)
                cowl = HOOD_COLLAR_EASE + fold_s
                if u > HOOD_ROLL_TUCK:
                    cowl = lerp(cowl, HOOD_TUCK_EASE, (u - HOOD_ROLL_TUCK) / (1.0 - HOOD_ROLL_TUCK))
                    z_ += 0.005 * ((u - HOOD_ROLL_TUCK) / (1.0 - HOOD_ROLL_TUCK))
                r_ = r_base + cowl
                Gh[i, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)
                wk = float(sst(0.0, 0.35, u))
                Wh[i, k, nk_i] = 1.0 - wk
                Wh[i, k, uc_i] = wk
        Nh = gu.grid_normals(Gh)
        if ((Gh - ax) * Nh).sum() < 0:
            Nh = -Nh
        Vh = Gh.reshape(-1, 3)
        Wh_flat = Wh.reshape(-1, len(skin.groups))
        Fh = gr.face_out(gr.grid_faces(HOOD_NU, HOOD_NV, CAPE, closed=False), Vh, Nh.reshape(-1, 3))
        car.put(gu.unpose(Vh, Wh_flat, M), Fh, Wh_flat)

    # Round brass clasp at the front throat closing the two front capelet edges (closed collar only)
    if not open_var:
        i_l = 2
        k_c = int(np.argmin(np.abs(G[0, :, 2] - CLASP_Z)))
        p_l, p_r = G[i_l, k_c], G[nu - 1 - i_l, k_c]
        pc = 0.5 * (p_l + p_r)
        nc = unit(0.5 * (N[i_l, k_c] + N[nu - 1 - i_l, k_c]) + np.array((0.0, -0.7, 0.15)))
        W_l = 0.5 * (W[i_l, k_c] + W[nu - 1 - i_l, k_c])
        clasp_parts = [
            bm.stack([(0.0, bm.ngon(CLASP_R, 24)), (0.0024, bm.ngon(CLASP_R, 24)), (0.0042, bm.ngon(CLASP_R * 0.78, 24)),
                      (0.0052, bm.ngon(CLASP_R * 0.36, 24)), (0.0062, bm.ngon(CLASP_R * 0.14, 24))], BRASS),
            bm.shift(bm.stack([(0.0004, bm.rrect(0.044, 0.007, 0.002, 2)), (0.0022, bm.rrect(0.042, 0.006, 0.002, 2))], BRASS), (0.0, 0.0, 0.0)),
        ]
        clasp = bm.at_frame(bm.join(clasp_parts), bm.frame_at(nc), pc + nc * CLASP_LIFT)
        Vc = gu.unpose(clasp[0], np.tile(W_l, (len(clasp[0]), 1)), M)
        pc_unposed = gu.unpose(pc[None], W_l[None], M)[0]
        car.knob(pc_unposed, Vc, clasp[1], W_l)
    return V_cape_T, faces


# ------------------------------------------------------------------ chest crystal on leather cord

def crystal_pendant(skin, C, bodice, cfg, cape_surf=None):
    """Raw pale-blue hexagonal crystal hanging at mid-chest between the busts on a leather cord."""
    bod_V, bod_T = bodice.base[0], bodice.cl.T
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in bod_V], [tuple(t) for t in bod_T])
    torso_T = skin.T[(skin.warm[skin.T] < 0.5).all(1) & (skin.wleg[skin.T] < 0.5).all(1)]
    chest_pts = [tuple(p) for p in bod_V] + [tuple(p) for p in skin.P0]
    chest_polys = [tuple(int(v) for v in t) for t in bod_T] + [tuple(int(v) + len(bod_V) for v in t) for t in torso_T]
    bvh_chest = BVHTree.FromPolygons(chest_pts, chest_polys)
    front_pts = list(chest_pts)
    front_polys = list(chest_polys)
    if cape_surf is not None:
        cape_V, cape_faces = cape_surf
        off_c = len(front_pts)
        front_pts += [tuple(p) for p in cape_V]
        front_polys += [tuple(int(v) + off_c for v in q) for q, _ in cape_faces]
    bvh_front = BVHTree.FromPolygons(front_pts, front_polys)

    def bod_front(x, z):
        hit = bvh_chest.ray_cast(Vector((x, -0.5, z)), Vector((0.0, 1.0, 0.0)), 0.8)
        if hit[0] is not None:
            return np.array(hit[0]), unit(np.array(hit[1]))
        return np.array((x, -0.10, z)), np.array((0.0, -1.0, 0.0))

    neck = cfg["neck"]
    v_z = CRYSTAL_V_Z_KEYHOLE if neck == "keyhole" else (CRYSTAL_V_Z_V if neck == "v" else CRYSTAL_V_Z)

    # Crystal & bail anchor at mid-chest between the busts
    p_top, n_top = bod_front(0.0, v_z)
    p_mid, n_mid = bod_front(0.0, v_z - CRYSTAL_H * 0.45)
    y_clear = min(p_top[1], p_mid[1]) - CRYSTAL_R - CRYSTAL_CLEAR
    p_crys = np.array((0.0, y_clear, v_z))
    n_crys = unit(0.5 * (n_top + n_mid) + np.array((0.0, -0.65, 0.0)))

    # Front V cord lying cleanly over the capelet/bodice/skin down to the crystal bail
    if abs(v_z - CRYSTAL_V_Z) < 1e-4:
        pts_front = [
            (0.044, 1.396), (0.035, 1.362), (0.022, 1.322), (0.010, 1.294),
            (0.0, v_z),
            (-0.010, 1.294), (-0.022, 1.322), (-0.035, 1.362), (-0.044, 1.396),
        ]
    else:
        z1, z2, z3 = lerp(1.396, v_z, 0.28), lerp(1.396, v_z, 0.61), lerp(1.396, v_z, 0.84)
        pts_front = [
            (0.044, 1.396), (0.035, z1), (0.022, z2), (0.010, z3),
            (0.0, v_z),
            (-0.010, z3), (-0.022, z2), (-0.035, z1), (-0.044, 1.396),
        ]
    P_f = []
    for k, (x, z) in enumerate(pts_front):
        if k == 4:
            P_f.append(p_crys + np.array((0.0, 0.001, 0.001)))
            continue
        hit = bvh_front.ray_cast(Vector((x, -0.5, z)), Vector((0.0, 1.0, 0.0)), 0.8)
        if hit[0] is not None:
            pt = np.array(hit[0]) + unit(np.array(hit[1]) + np.array((0.0, -0.25, 0.0))) * CRYSTAL_CORD_EASE
        else:
            pt, nn = bod_front(x, z)
            pt = pt + nn * CRYSTAL_CORD_EASE
        # Never dip inward behind the crystal bail near the capelet front V opening
        if abs(x) < 0.015:
            pt[1] = min(pt[1], p_crys[1] + 0.003)
        P_f.append(pt)
    P_f = np.array(P_f)

    # Loop cleanly around the collar/neck base behind
    pts_back = [(-0.044, 1.404), (-0.024, 1.410), (0.0, 1.412), (0.024, 1.410), (0.044, 1.404)]
    P_b = []
    for x, z in pts_back:
        hit = bvh_chest.ray_cast(Vector((x, 0.5, z)), Vector((0.0, -1.0, 0.0)), 0.8)
        P_b.append(np.array(hit[0]) + np.array(hit[1]) * CRYSTAL_CORD_EASE if hit[0] is not None else np.array((x, 0.09, z)))
    P_b = np.array(P_b)

    top_pts = []
    for s in (-1, 1):
        hit = bvh_front.ray_cast(Vector((s * 0.046, 0.016, 1.65)), Vector((0.0, 0.0, -1.0)), 0.5)
        top_pts.append(np.array(hit[0]) + np.array(hit[1]) * CRYSTAL_CORD_EASE if hit[0] is not None else np.array((s * 0.046, 0.016, 1.404)))

    P_loop = np.vstack([P_f, top_pts[:1], P_b, top_pts[1:], P_f[:1]])
    Vt, Ft, out = gr.tube(P_loop, CORD_NECK_R, 6, cap=False)
    cord_deco = cj.Free(bodice, Vt, bm.gr_outward([(q, LEA2) for q in Ft], Vt, out), ride=True)

    # Raw 3 cm hexagonal crystal + small dark-leather bail, centered symmetrically at x=0 across V/keyhole openings
    bail = bm.shift(bm.stack([(-0.0035, bm.rrect(0.007, 0.007, 0.0018, 2)), (0.0035, bm.rrect(0.007, 0.007, 0.0018, 2))], LEA2), (0.0, 0.001, 0.0))
    crys = bm.stack([
        (0.002, bm.ngon(CRYSTAL_R * 0.72, 6, 0.2)),
        (-0.003, bm.ngon(CRYSTAL_R, 6, 0.2)),
        (-CRYSTAL_H * 0.70, bm.ngon(CRYSTAL_R * 0.88, 6, 0.2)),
        (-CRYSTAL_H, bm.ngon(0.0008, 6, 0.2)),
    ], CRYSTAL, axis=1)
    Vc, Fc = bm.at_frame(bm.join([bail, crys]), bm.frame_at(n_crys), p_crys)
    crys_deco = cj.Free(bodice, Vc, Fc, ride=True)
    if neck in ("v", "keyhole"):
        loc_l, _, f_l, _ = bvh_bod.find_nearest(Vector((0.015, float(p_mid[1]), float(p_mid[2]))))
        loc_r, _, f_r, _ = bvh_bod.find_nearest(Vector((-0.015, float(p_mid[1]), float(p_mid[2]))))
        tri_l, tri_r = bod_T[f_l], bod_T[f_r]
        bary_l, bary_r = bf.bary_of(bod_V, tri_l, np.array(loc_l)), bf.bary_of(bod_V, tri_r, np.array(loc_r))
        p0_sym = 0.5 * ((bod_V[tri_l] * bary_l[:, None]).sum(0) + (bod_V[tri_r] * bary_r[:, None]).sum(0))

        def crys_shell(_P, G, tl=tri_l, bl=bary_l, tr=tri_r, br=bary_r, p0s=p0_sym, nv=len(Vc)):
            p_now = 0.5 * ((G[tl] * bl[:, None]).sum(0) + (G[tr] * br[:, None]).sum(0))
            d = p_now - p0s
            d[0] = 0.0
            return np.broadcast_to(d, (nv, 3)).copy()

        crys_deco.shell = crys_shell
        w_cord = (1.0 - sst(0.008, 0.024, np.abs(Vt[:, 0]))) * (Vt[:, 1] < 0.0) * (Vt[:, 2] < 1.38)
        if w_cord.any():
            c_tri, c_bary, c_p0 = cord_deco.tri, cord_deco.bary, cord_deco.p0

            def cord_shell(_P, G, ct=c_tri, cb=c_bary, cp=c_p0, wc=w_cord[:, None],
                           tl=tri_l, bl=bary_l, tr=tri_r, br=bary_r, p0s=p0_sym):
                d_free = (G[ct] * cb[:, :, None]).sum(1) - cp
                d_crys = 0.5 * ((G[tl] * bl[:, None]).sum(0) + (G[tr] * br[:, None]).sum(0)) - p0s
                d_crys[0] = 0.0
                return d_free + wc * (d_crys[None, :] - d_free)

            cord_deco.shell = cord_shell
    else:
        loc_m, _, f_m, _ = bvh_bod.find_nearest(Vector(p_mid))
        tri_m = bod_T[f_m]
        bary_m = bf.bary_of(bod_V, tri_m, np.array(loc_m))
        p0_m = (bod_V[tri_m] * bary_m[:, None]).sum(0)
        crys_deco.tri = np.tile(tri_m, (len(Vc), 1))
        crys_deco.bary = np.tile(bary_m, (len(Vc), 1))
        crys_deco.p0 = np.tile(p0_m, (len(Vc), 1))
    return [cord_deco, crys_deco]


# ------------------------------------------------------------------ belt, cord with tassel, book, pouch, scroll case

def common_book():
    """Real small leather-bound book (13 x 17 x 3 cm) with raised ribbed spine and 3-sided page block."""
    w, h, t, ct = BOOK_W, BOOK_H, BOOK_THICK, BOOK_COVER_T
    parts = []
    # Front and back leather boards
    for z in (-t / 2.0, t / 2.0 - ct):
        parts.append(bm.shift(bm.stack([
            (0.0, bm.rrect(w - 0.002, h - 0.002, 0.004)),
            (0.0012, bm.rrect(w, h, 0.005)),
            (ct - 0.0012, bm.rrect(w, h, 0.005)),
            (ct, bm.rrect(w - 0.002, h - 0.002, 0.004)),
        ], LEA2), (0.0, 0.0, z)))

    # Cream page block recessed inside the boards on three sides (top, bottom, fore-edge +x); drop hidden caps inside covers
    pw = w - BOOK_OVERHANG - 0.003
    ph = h - 2.0 * BOOK_OVERHANG
    pt = t - 2.0 * ct
    vp_blk, fp_blk = bm.stack([
        (-pt / 2.0, bm.rrect(pw, ph, 0.0015, 2)),
        (-pt / 4.0, bm.rrect(pw - 0.0005, ph - 0.0005, 0.0015, 2)),
        (0.0, bm.rrect(pw, ph, 0.0015, 2)),
        (pt / 4.0, bm.rrect(pw - 0.0005, ph - 0.0005, 0.0015, 2)),
        (pt / 2.0, bm.rrect(pw, ph, 0.0015, 2)),
    ], PAPER)
    parts.append(bm.shift((vp_blk, fp_blk[:-2]), (0.0015, 0.0, 0.0)))

    # Curved raised leather spine along -x
    prof = [(-w / 2.0 + 0.004 - BOOK_SPINE_OUT * math.cos(a), (t / 2.0) * 1.02 * math.sin(a))
            for a in np.linspace(-math.pi / 2.0, math.pi / 2.0, 11)]
    prof = np.array(prof + [(x + 0.004, z * 0.80) for x, z in prof[::-1]])
    vs, fs = bm.stack([(-h / 2.0, prof), (h / 2.0, prof)], LEA2)
    vs = vs[:, [0, 2, 1]]
    parts.append((vs, gr.face_out(fs, vs, vs.mean(0))))

    # Raised horizontal spine bands
    for yb in np.linspace(-h * 0.34, h * 0.34, BOOK_SPINE_BANDS):
        pr = np.array([(x - 0.0016, z * 1.05) if k < 11 else (x, z) for k, (x, z) in enumerate(prof)])
        vb, fb = bm.stack([(yb - 0.0032, pr), (yb + 0.0032, pr)], LEA)
        vb = vb[:, [0, 2, 1]]
        parts.append((vb, gr.face_out(fb, vb, vb.mean(0))))

    # Horizontal leather binding strap around the fore-edge and small brass clasp stud on front cover
    parts.append(bm.shift(bm.stack([
        (-t / 2.0 - BOOK_STRAP_CLEAR, bm.rrect(w + 0.003, 0.015, 0.002, 2)),
        (t / 2.0 + BOOK_STRAP_CLEAR, bm.rrect(w + 0.003, 0.015, 0.002, 2)),
    ], LEA), (0.0015, 0.0, 0.0)))
    parts.append(bm.shift(bm.stack([
        (0.0, bm.ngon(0.0042, 10)),
        (0.0024, bm.ngon(0.0030, 10)),
    ], BRASS), (w / 2.0 - 0.014, 0.0, t / 2.0 + BOOK_STRAP_CLEAR)))
    return bm.join(parts), (w, h, t)


def scroll_case():
    """Cylindrical leather scroll case with removable cap and two strap rings. Local y up, top at 0."""
    L = SCROLL_Z[0] - SCROLL_Z[1]
    r = SCROLL_R
    s_out = SCROLL_RING_SCALE
    A = lambda q: bm.ngon(q, 16)  # noqa: E731
    parts = [
        bm.stack([(-L, A(r * 0.90)), (-L + 0.008, A(r)), (-0.025, A(r))], LEA, 1),
        bm.stack([(-0.036, A(r * s_out)), (0.0, A(r * s_out)), (0.004, A(r * 1.02))], LEA2, 1),
        bm.stack([(-L, A(r * s_out)), (-L + 0.010, A(r * s_out))], LEA2, 1),
    ]
    for y in (-0.055, -L * 0.65):
        parts.append(bm.stack([(y - 0.006, A(r * s_out)), (y + 0.006, A(r * s_out))], LEA2, 1))
        parts.append(bm.shift(bm.stack([(0.0, bm.ngon(0.0036, 10)), (0.0022, bm.ngon(0.0026, 10))], BRASS), (0.0, y, r * s_out)))
    return bm.join(parts)


class CorsetLayer(cj.Even):
    """Corset layer whose top edge and stitch seam stay smooth under the bust over the bodice across all bust keys."""

    def __init__(self, *args, bodice=None, hipf=0.0, **kwargs):
        self.bodice = bodice
        self.hipf = hipf
        super().__init__(*args, **kwargs)
        G0 = bf.mix(self.cl.S, self.skin.P0, self.cl.n)
        self.z0 = G0[:, 2].copy()
        self.ang0 = np.arctan2(G0[:, 0], -(G0[:, 1] + self.hipf))
        z_mid = 0.5 * (CORSET_BOT_Z + CORSET_TOP_Z)
        self.top_mask = self.cl.border & (self.z0 > z_mid)
        self.trim_top_mask = self.on & ~self.cl.border & (self.z0 > z_mid)
        self.top_bidx = self.z0[self.bidx] > z_mid

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if already or P is self.skin.P0 or self.bodice is None:
            return G, wall
        G_prev = G
        G = G.copy()
        bust_u = bust_fraction(self.skin, P)
        if bust_u > 1e-4:
            dip_mask = 1.0 - sst(CORSET_DIP_ANG[0], CORSET_DIP_ANG[1], np.abs(self.ang0))
            z_top = CORSET_TOP_Z - CORSET_BUST_DIP * bust_u * dip_mask
            s_z = sst(CORSET_REMAP_Z0, CORSET_TOP_Z - CORSET_TRIM_W - 0.005, self.z0)
            G[:, 2] = lerp(G[:, 2], z_top - (CORSET_TOP_Z - self.z0), s_z)

        # Radial envelope of bodice + torso skin so the corset top never dips under bodice or bust
        G_bod = self.bodice.last[0]
        skin = self.skin
        torso_T = skin.T[(skin.warm[skin.T] < 0.5).all(1) & (skin.wleg[skin.T] < 0.5).all(1)]
        pts = [tuple(p) for p in G_bod] + [tuple(p) for p in P]
        o_sk = len(G_bod)
        polys = [tuple(int(v) for v in t) for t in self.bodice.cl.T] + [tuple(int(v) + o_sk for v in t) for t in torso_T]
        bvh = BVHTree.FromPolygons(pts, polys)

        zs_c = np.arange(CORSET_BOT_Z - 0.012, CORSET_TOP_Z + 0.016, CORSET_MAP_DZ)
        ts_c = np.linspace(-math.pi, math.pi, CORSET_MAP_NT, endpoint=False)
        R_u = np.zeros((len(zs_c), CORSET_MAP_NT))
        for iz, z in enumerate(zs_c):
            for it, t in enumerate(ts_c):
                d = Vector((math.sin(t), -math.cos(t), 0.0))
                hit = bvh.ray_cast(Vector((0.0, -self.hipf, float(z))) + d * CORSET_MAP_REACH, -d, CORSET_MAP_REACH)
                R_u[iz, it] = CORSET_MAP_REACH - hit[3] if hit[0] is not None else 0.0
        R_raw = R_u.copy()
        for _ in range(4):
            R_u = np.maximum(R_u, 0.5 * (np.roll(R_u, 1, 1) + np.roll(R_u, -1, 1)))
        for _ in range(2):
            R_u = np.maximum(R_raw, 0.5 * R_u + 0.25 * (np.roll(R_u, 1, 1) + np.roll(R_u, -1, 1)))

        ang = np.arctan2(G[:, 0], -(G[:, 1] + self.hipf))
        zi = np.clip((G[:, 2] - zs_c[0]) / CORSET_MAP_DZ, 0.0, len(zs_c) - 1.001)
        ti = (ang + math.pi) / (2.0 * math.pi) * CORSET_MAP_NT
        i0, j0 = zi.astype(int), np.floor(ti).astype(int) % CORSET_MAP_NT
        i1, j1 = np.minimum(i0 + 1, len(zs_c) - 1), (j0 + 1) % CORSET_MAP_NT
        fi, fj = zi - i0, ti - np.floor(ti)
        r_under = ((R_u[i0, j0] * (1 - fj) + R_u[i0, j1] * fj) * (1 - fi)
                   + (R_u[i1, j0] * (1 - fj) + R_u[i1, j1] * fj) * fi)
        r_cur = np.hypot(G[:, 0], G[:, 1] + self.hipf)
        r_min = r_under + CORSET_BODICE_CLEAR + np.maximum(self.off, 0.0)
        s_r = sst(CORSET_REMAP_Z0, CORSET_REMAP_R_Z1, self.z0)
        r_new = lerp(np.maximum(r_cur, r_min), r_min, s_r)

        for mask in (self.top_mask, self.trim_top_mask):
            idx_m = np.where(mask)[0]
            if len(idx_m) > 3:
                order = idx_m[np.argsort(ang[idx_m])]
                rr = r_new[order].copy()
                rr_min = r_min[order]
                for _ in range(CORSET_EDGE_SMOOTH):
                    rr = np.maximum(rr_min, 0.5 * rr + 0.25 * (np.roll(rr, 1) + np.roll(rr, -1)))
                r_new[order] = rr
        band = (self.z0 > CORSET_REMAP_Z0) & ~self.top_mask & ~self.trim_top_mask
        for _ in range(4):
            mean_r = np.bincount(self.cl.ei, r_new[self.cl.ej], self.cl.n) / self.cl.deg
            r_new[band] = np.maximum(r_min[band], 0.5 * r_new[band] + 0.5 * mean_r[band])

        G[:, 0] = r_new * np.sin(ang)
        G[:, 1] = -self.hipf - r_new * np.cos(ang)
        Nc = bf.vnormals(G, self.cl.T)
        wall = wall.copy()
        rad_b = np.stack([np.sin(ang[self.bidx]), -np.cos(ang[self.bidx]), np.zeros(len(self.bidx))], 1)
        wall[self.top_bidx] = G[self.bidx[self.top_bidx]] - rad_b[self.top_bidx] * (CORSET_BODICE_CLEAR * 0.65)
        bot_b = ~self.top_bidx
        wall[bot_b] = wall[bot_b] + (G[self.bidx[bot_b]] - G_prev[self.bidx[bot_b]])
        self.last = (G, Nc)
        return G, wall


def corset_cincher(C, skin, NP, car, hm, bodice=None):
    """Laced leather waist cincher from under the bust to the waist with crossed cream front lacing and eyelets."""
    M = C.M

    def cut_corset(P, w):
        return cl.no_limbs(np.minimum(CORSET_TOP_Z - P[:, 2], P[:, 2] - CORSET_BOT_Z), w, 0.48)

    def extra_cors(G):
        ang = np.arctan2(G[:, 0], -(G[:, 1] + M["hipf"]))
        rib = 0.0008 * sst(0.35, 0.60, np.abs(ang)) * (0.5 + 0.5 * np.sin(10 * ang))
        rim = 0.0010 * (1.0 - sst(CORSET_BOT_Z, CORSET_BOT_Z + 0.015, G[:, 2]) + sst(CORSET_TOP_Z - 0.015, CORSET_TOP_Z, G[:, 2]))
        return rib + rim

    cors = CorsetLayer(skin, C.M, cut_corset, CORSET_EASE, torso=True, split=False,
                       trim=CORSET_TRIM_W, mats=(LEA, LEA2), extra=extra_cors,
                       bodice=bodice, hipf=M["hipf"])
    cors.shape(skin.P0, NP)
    cors.wall_mat = LEA

    Dc = Deco(cors)
    zs_lace = np.linspace(CORSET_BOT_Z + 0.025, CORSET_TOP_Z - 0.025, CORSET_LACE_ROWS)
    step_z = (CORSET_TOP_Z - CORSET_BOT_Z - 0.050) / max(CORSET_LACE_ROWS - 1, 1)
    half_dz = 0.34 * step_z
    tilt = math.atan(half_dz / CORSET_LACE_HALF)
    for z_c in zs_lace:
        c_row = np.array((0.0, -M["hipf"], z_c))
        hit_f = Dc.bvh.ray_cast(Vector(c_row), Vector((0.0, -1.0, 0.0)), 0.30)
        r_f = hit_f[3] if hit_f[0] is not None else 0.12
        half = math.atan(CORSET_LACE_HALF / max(r_f, 0.06))
        for tl in (-1, 1):
            for run, cls in Dc.ring(c_row, (tl * math.sin(tilt), 0.0, math.cos(tilt)), -half, half, 13):
                Dc.strap(run, cls, CORSET_LACE_W, TRIM, t=CORSET_LACE_T[1 if tl > 0 else 0])
                for k in (run[0], run[-1]):
                    Dc.stud(k, 0.0034, 0.0016, BRASS, (0.0, 0.0, 0.0012))

    # Two short hanging lace ends below the lowest front eyelets
    ax = hm[0]
    Wh = bm.group_w(skin, Hips=1.0)
    z_tie = zs_lace[0] - half_dz
    for sx in (-1, 1):
        t_tie = sx * 0.06
        r_tie = bm.radius(hm, t_tie, z_tie) + (CORSET_EASE - BODICE_EASE) + 0.003
        p0_t = np.array((ax[0] + r_tie * math.sin(t_tie), ax[1] - r_tie * math.cos(t_tie), z_tie))
        pts_tie = np.array([
            p0_t,
            p0_t + np.array((sx * 0.006, -0.003, -CORSET_TIE_LEN * 0.45)),
            p0_t + np.array((sx * 0.011, -0.005, -CORSET_TIE_LEN)),
        ])
        Vt_t, Ft_t, out_t = gr.tube(pts_tie, 0.0018, 6, cap=True)
        car.put(Vt_t, bm.gr_outward([(q, TRIM) for q in Ft_t], Vt_t, out_t), np.tile(Wh, (len(Vt_t), 1)))
    return [cors], [Dc]


def sash_waist(C, skin, NP, bodice, hm, cfg):
    """Wide linen waist sash in second colour with a right-hip knot and single cloth tail."""
    M = C.M
    ax = hm[0]

    def cut_sash(P, w):
        return cl.no_limbs(np.minimum(SASH_TOP_Z - P[:, 2], P[:, 2] - SASH_BOT_Z), w, 0.48)

    def extra_sash(G):
        ang = np.arctan2(G[:, 0], -(G[:, 1] + M["hipf"]))
        u = np.clip((G[:, 2] - SASH_BOT_Z) / (SASH_TOP_Z - SASH_BOT_Z), 0.0, 1.0)
        return 0.0016 * (0.5 + 0.5 * np.sin(2.5 * math.pi * u + 0.8 * np.sin(2.0 * ang)))

    sash = cj.layer(skin, C, cut_sash, SASH_EASE, NP, torso=True, split=False, trim=0,
                    mats=(SASH, SASH), extra=extra_sash)
    sash.wall_mat = SASH

    knot_t = SASH_KNOT_T_BOOK if cfg["book"] == "on" else SASH_KNOT_T
    rk = bm.radius(hm, knot_t, SASH_Z) + (SASH_EASE - BODICE_EASE) + 0.002
    n_k = np.array((math.sin(knot_t), -math.cos(knot_t), 0.0))
    x_k = np.array((math.cos(knot_t), math.sin(knot_t), 0.0))
    y_k = np.array((0.0, 0.0, 1.0))
    Bk = np.stack([x_k, y_k, n_k], 1)
    pk = np.array((ax[0] + rk * math.sin(knot_t), ax[1] - rk * math.cos(knot_t), SASH_Z))

    V_raw, F_raw = gr.ico(np.zeros(3), 1.0, 2)
    rx, ry, rz = SASH_KNOT_SZ[0] * 0.5, SASH_KNOT_SZ[2] * 0.5, SASH_KNOT_SZ[1] * 0.5
    V_k = (V_raw * np.array((rx, ry, rz))) @ Bk.T + pk
    knot_part = (V_k, gr.face_out([(q, SASH) for q in F_raw], V_k, pk))
    V_band, F_band = bm.at_frame(bm.shift(bm.stack([
        (-SASH_KNOT_SZ[2] * 0.28, bm.rrect(SASH_KNOT_SZ[0] * 0.52, SASH_KNOT_SZ[1] * 1.06, 0.004, 2)),
        (SASH_KNOT_SZ[2] * 0.28, bm.rrect(SASH_KNOT_SZ[0] * 0.52, SASH_KNOT_SZ[1] * 1.06, 0.004, 2)),
    ], SASH, axis=1), (0.0, 0.0, 0.002)), Bk, pk)
    Vj, Fj = bm.join([knot_part, (V_band, F_band)])
    knot_deco = cj.Free(sash, Vj, Fj, ride=True)

    sash_top = SASH_BOT_Z + 0.014
    tail_bot = sash_top - SASH_TAIL_LEN
    hm_tail = cj.hang_map(C, skin, sash_top, tail_bot, sash)

    def hw_at(v):
        return lerp(SASH_TAIL_W[0], SASH_TAIL_W[1], v) / (2.0 * max(rk, 0.12))

    tail_deco = cj.sheet(C, skin, sash, hm_tail, dict(
        bottom=tail_bot,
        drop0=SKIRT_TOP - sash_top,
        span=lambda v: (knot_t + 0.04 * v - hw_at(v), knot_t + 0.04 * v + hw_at(v)),
        top=sash_top,
        hem=lambda t: tail_bot + 0.032 * ((t - (knot_t + 0.04)) / max(hw_at(1.0), 0.05)),
        nu=9,
        nv=14,
        ease=(SASH_TAIL_EASE[0] - (SASH_EASE - BODICE_EASE), SASH_TAIL_EASE[1]),
        flare=SKIRT_FLARE,
        folds=(0, 0.0),
        mats=(SASH, SASH),
        band=(0, 0),
        closed=False,
    ))
    return [sash], [knot_deco, tail_deco]


def belt_and_gear(car, skin, C, bodice, hm, cfg, sk_free=None):
    """Waist belt with cord & tassel (leather mode) plus hip gear (optional book on right, pouch & scroll on left)."""
    M = C.M
    ax = hm[0]
    belt = cfg["belt"]
    decos = []
    Wh = bm.group_w(skin, Hips=1.0)

    if belt == "leather":
        D = Deco(bodice)
        c = np.array((0.0, -M["hipf"], BELT["z"]))
        runs = D.ring(c, (0.0, 0.0, 1.0), n=120)
        for run, closed in runs:
            D.strap(run, closed, BELT["w"], LEA, t=BELT["t"])
            for dy in (-1, 1):
                base = len(D.v)
                y0 = dy * (BELT["w"] / 2.0 - 0.0032)
                for i in run:
                    D.v += [
                        (i, 0, y0 - 0.0014, BELT["t"] - BELT_RIDGE_OFF[0]),
                        (i, 0, y0, BELT["t"] + BELT_RIDGE_OFF[1]),
                        (i, 0, y0 + 0.0014, BELT["t"] - BELT_RIDGE_OFF[0]),
                    ]
                m = len(run)
                for k in range(m if closed else m - 1):
                    a, b = base + 3 * k, base + 3 * ((k + 1) % m)
                    ref = tuple(range(a, a + 3)) + tuple(range(b, b + 3))
                    for r in range(2):
                        D.f.append(((a + r, a + r + 1, b + r + 1, b + r), LEA2, ref, True))

        run = max(runs, key=lambda r: len(r[0]))[0]
        P0 = np.array([(D.G0[t] * b[:, None]).sum(0) for t, b in zip(D.tri, D.bary)])
        front = min(run, key=lambda i: abs(P0[i, 0]) + (P0[i, 1] > 0) * 9)
        nrm = unit(np.array((P0[front, 0], P0[front, 1] + M["hipf"], 0.0)))
        bw, bh, bf_w, bd = BELT["buckle"]
        b_parts = [
            bm.shift(bm.stack([(0.0, bm.rrect(bf_w, bh, 0.0015, 2)), (bd, bm.rrect(bf_w * 0.85, bh, 0.0015, 2))], BRASS), (sx * (bw - bf_w) / 2.0, 0.0, 0.0))
            for sx in (-1, 1)
        ] + [
            bm.shift(bm.stack([(0.0, bm.rrect(bw - 2 * bf_w, bf_w, 0.0015, 2)), (bd, bm.rrect(bw - 2 * bf_w, bf_w * 0.85, 0.0015, 2))], BRASS), (0.0, sy * (bh - bf_w) / 2.0, 0.0))
            for sy in (-1, 1)
        ] + [
            bm.shift(bm.stack([(0.0, bm.rrect(bw * 0.56, bf_w * 0.55, 0.001, 2)), (bd * 0.7, bm.rrect(bw * 0.56, bf_w * 0.55, 0.001, 2))], BRASS), (bw * 0.14, 0.0, bd * 0.45)),
            bm.shift(bm.stack([(-0.002, bm.rrect(0.014, BELT["w"] + 0.006, 0.002, 2)), (0.003, bm.rrect(0.012, BELT["w"] + 0.005, 0.002, 2))], LEA2), (-bw * 0.72, 0.0, 0.0)),
        ]
        bm.solid(car, bm.at_frame(bm.join(b_parts), bm.frame_at(nrm), P0[front] + nrm * BELT["t"]), Wh, P0[front])
        decos.append(D)

        # Cream cord under the belt with a knot and hanging tassel on the left
        ts_c = np.linspace(-math.pi, math.pi, 97)
        knot_t = WAIST_CORD["knot_t"]
        pts_c = []
        for t in ts_c:
            z_c = WAIST_CORD["z"] - 0.010 * max(0.0, math.cos(t - knot_t)) ** 2
            r_c = bm.radius(hm, t, z_c) + 0.0055
            pts_c.append((ax[0] + r_c * math.sin(t), ax[1] - r_c * math.cos(t), z_c))
        Vt, Ft, out_t = gr.tube(np.array(pts_c), WAIST_CORD["r"], 7, cap=False)
        car.put(Vt, bm.gr_outward([(q, TRIM) for q in Ft], Vt, out_t), np.tile(Wh, (len(Vt), 1)))

        zk = WAIST_CORD["z"] - 0.010
        rk = bm.radius(hm, knot_t, zk) + 0.0065
        pk = np.array((ax[0] + rk * math.sin(knot_t), ax[1] - rk * math.cos(knot_t), zk))
        Vk, Fk = gr.ico(pk, WAIST_CORD["knot_r"], 2)
        Vk = pk + (Vk - pk) * np.array((1.1, 0.9, 0.85))
        car.put(Vk, bm.gr_outward([(q, TRIM) for q in Fk], Vk, Vk - pk), np.tile(Wh, (len(Vk), 1)), nodes=gr.rigid(car, pk, len(Vk)))

        # Hanging tassel cord down the left front of the skirt
        n_tas = 22
        drop_tot = WAIST_CORD["drop"]
        bl = WAIST_CORD["brush_len"]
        b0, b1 = WAIST_CORD["brush_r"]
        zs_t = np.linspace(zk - WAIST_CORD["knot_r"] * 0.5, zk - drop_tot, n_tas)
        pts_tas, rad_tas = [], []
        for k, z_ in enumerate(zs_t):
            u = k / (n_tas - 1)
            tt = knot_t + 0.08 * u
            rr = bm.radius(hm, tt, z_) + 0.0075 + SKIRT_FLARE * max(0.0, SKIRT_TOP - z_ - 0.032)
            pts_tas.append((ax[0] + rr * math.sin(tt), ax[1] - rr * math.cos(tt), z_))
            if u < 1.0 - bl / drop_tot:
                rad_tas.append(WAIST_CORD["r"] * 0.90)
            else:
                bu = (u - (1.0 - bl / drop_tot)) / (bl / drop_tot)
                rad_tas.append(b0 + (b1 - b0) * bu)
        pts_tas = np.array(pts_tas)
        collar_i = int(round((1.0 - bl / drop_tot) * (n_tas - 1)))
        Vt2, Ft2, out2 = gr.tube(pts_tas, lambda u: rad_tas[min(int(round(u * (n_tas - 1))), n_tas - 1)], 8, cap=True)
        W_tas = np.tile(Wh, (len(Vt2), 1))
        lu = skin.groups.index("LeftUpperLeg")
        hi_i = skin.groups.index("Hips")
        sh_t = sst(0.89, 0.72, Vt2[:, 2]) * 0.45
        W_tas[:, hi_i] = 1.0 - sh_t
        W_tas[:, lu] = sh_t
        car.put(Vt2, bm.gr_outward([(q, TRIM) for q in Ft2], Vt2, out2), W_tas)
        Vb_k, Fb_k = gr.ico(pts_tas[collar_i], b0 * 1.35, 1)
        bm.solid(car, (Vb_k, [(q, TRIM) for q in Fb_k]), W_tas[collar_i * 8], pts_tas[collar_i])

    waist_t = BELT["t"] if belt == "leather" else (max(CORSET_EASE, SASH_EASE) - BODICE_EASE + 0.0024)
    side_w = lambda t, k=0.25: bm.group_w(skin, Hips=1.0 - k, **{("LeftUpperLeg" if math.sin(t) > 0 else "RightUpperLeg"): k})  # noqa: E731

    if cfg["book"] == "on":
        book, (bw, bh, bt) = common_book()
        z0_b, z1_b = BOOK_TOP_Z, BOOK_TOP_Z - bh
        bvh_sk = BVHTree.FromPolygons([tuple(p) for p in sk_free.V], [tuple(q) for q, _, _, _ in sk_free.f]) if sk_free is not None else None

        def skirt_hip_r(t_center, z_val):
            r_max = bm.radius(hm, t_center, z_val) + 0.012
            if bvh_sk is not None:
                for dt in np.linspace(-0.32, 0.32, 7):
                    d_s = Vector((math.sin(t_center + dt), -math.cos(t_center + dt), 0.0))
                    hit = bvh_sk.ray_cast(Vector((ax[0], ax[1], z_val)) + d_s * 0.45, -d_s, 0.45)
                    if hit[0] is not None:
                        r_max = max(r_max, 0.45 - hit[3])
            return r_max

        r0_b = skirt_hip_r(BOOK_T, z0_b) + BOOK_HIP_CLEAR
        r1_b = skirt_hip_r(BOOK_T, z1_b) + BOOK_HIP_CLEAR
        d_book = np.array((math.sin(BOOK_T), -math.cos(BOOK_T), 0.0))
        top_b = np.array((ax[0], ax[1], z0_b)) + d_book * r0_b
        bot_b = np.array((ax[0], ax[1], z1_b)) + d_book * r1_b
        y_bk = unit(top_b - bot_b)
        x_bk = unit(np.cross(y_bk, d_book))
        Bb = np.stack([x_bk, y_bk, np.cross(x_bk, y_bk)], 1)
        pc = top_b - Bb[:, 1] * (bh / 2.0) + Bb[:, 2] * (bt / 2.0)
        Wb = side_w(BOOK_T)
        bm.solid(car, bm.at_frame(book, Bb, pc), Wb, pc)

        kbw, kbh, kbf, kbd = BOOK_BUCKLE_SZ
        r_belt_b = bm.radius(hm, BOOK_T, BELT["z"])
        strap_d = 2.0 * BOOK_STRAP_CLEAR
        for dx in (-BOOK_STRAP_DX, BOOK_STRAP_DX):
            sl_raw = bm.strap_loop(BOOK_STRAP_W, bh / 2.0 + BOOK_STRAP_CLEAR, -bh / 2.0 - BOOK_STRAP_CLEAR, bt / 2.0 + BOOK_STRAP_CLEAR)
            sl_part = (sl_raw[0], [(q, LEA) for q, _ in sl_raw[1]])
            loop = bm.join([
                sl_part,
                bm.shift(bm.stack([(0.0, bm.rrect(BOOK_STRAP_W, bt + strap_d, 0.001, 2)), (0.0024, bm.rrect(BOOK_STRAP_W, bt + strap_d, 0.001, 2))], LEA, 1), (0.0, bh / 2.0, 0.0)),
                bm.shift(bm.stack([(0.0, bm.rrect(BOOK_STRAP_W, bt + strap_d, 0.001, 2)), (0.0024, bm.rrect(BOOK_STRAP_W, bt + strap_d, 0.001, 2))], LEA, 1), (0.0, -bh / 2.0 - BOOK_STRAP_CLEAR, 0.0)),
            ])
            bm.solid(car, bm.at_frame(bm.shift(loop, (dx, 0.0, 0.0)), Bb, pc), Wb, pc)
            a_pt = pc + Bb[:, 0] * dx + Bb[:, 1] * (bh / 2.0)
            t_s = BOOK_T + dx / max(r_belt_b, 0.12)
            d_s = np.array((math.sin(t_s), -math.cos(t_s), 0.0))
            b_pt = np.array((ax[0], ax[1], BELT["z"] - 0.004)) + d_s * (bm.radius(hm, t_s, SKIRT_TOP) + waist_t + 0.0015)
            y_b = unit(b_pt - a_pt)
            x_b = unit(np.cross(y_b, d_s))
            fr_b = np.stack([x_b, y_b, np.cross(x_b, y_b)], 1)
            lg_b = np.linalg.norm(b_pt - a_pt) + 0.016
            bm.solid(car, bm.at_frame(bm.shift(bm.stack([
                (0.0, bm.rrect(BOOK_STRAP_W, lg_b, 0.002, 3)),
                (0.0026, bm.rrect(BOOK_STRAP_W - 0.001, lg_b - 0.001, 0.002, 3)),
            ], LEA), (0.0, lg_b / 2.0 - 0.002, -0.0006)), fr_b, a_pt), side_w(BOOK_T, 0.12), a_pt)
            bk_parts = [
                bm.shift(bm.stack([(0.0, bm.rrect(kbf, kbh, 0.001, 2)), (kbd, bm.rrect(kbf * 0.85, kbh, 0.001, 2))], BRASS), (sx * (kbw - kbf) / 2.0, 0.0, 0.0))
                for sx in (-1, 1)
            ] + [
                bm.shift(bm.stack([(0.0, bm.rrect(kbw - 2 * kbf, kbf, 0.001, 2)), (kbd, bm.rrect(kbw - 2 * kbf, kbf * 0.85, 0.001, 2))], BRASS), (0.0, sy * (kbh - kbf) / 2.0, 0.0))
                for sy in (-1, 1)
            ] + [
                bm.shift(bm.stack([(0.0, bm.rrect(kbf * 0.7, kbh * 0.55, 0.0008, 2)), (kbd * 0.7, bm.rrect(kbf * 0.7, kbh * 0.55, 0.0008, 2))], BRASS), (0.0, 0.0, kbd * 0.35)),
                bm.shift(bm.stack([(-0.001, bm.rrect(BOOK_STRAP_W + 0.004, 0.008, 0.0015, 2)), (0.003, bm.rrect(BOOK_STRAP_W + 0.003, 0.007, 0.0015, 2))], LEA2), (0.0, -kbh * 0.72, 0.0)),
            ]
            bm.solid(car, bm.at_frame(bm.join(bk_parts), bm.frame_at(d_s), b_pt), Wh, b_pt)

    # Leather pouch with flap on the left hip
    p_po, Bp = bm.hip_frame(hm, POUCH_T, 0.932, 0.852, 0.014, 0.028)
    fake = Deco(bodice)
    cj.pouch(fake, 0, 0.064, 0.072, 0.032, LEA, LEA2, BRASS)
    Vp = np.array(fake.v)[:, 1:]
    Fp = []
    for q, m, ref, _ in fake.f:
        nn_ = np.cross(Vp[q[1]] - Vp[q[0]], Vp[q[2]] - Vp[q[0]])
        Fp.append((q if nn_ @ (Vp[list(q)].mean(0) - Vp[list(ref)].mean(0)) >= 0 else q[::-1], m))
    bm.solid(car, bm.at_frame((Vp, Fp), Bp, p_po), side_w(POUCH_T, 0.18), p_po)
    d_p = np.array((math.sin(POUCH_T), -math.cos(POUCH_T), 0.0))
    q_p = np.array((ax[0], ax[1], BELT["z"])) + d_p * (bm.radius(hm, POUCH_T, SKIRT_TOP) + waist_t + 0.0010)
    y_p = unit(q_p - p_po)
    x_p = unit(np.cross(y_p, d_p))
    lg_p = np.linalg.norm(q_p - p_po) + 0.016
    bm.solid(car, bm.at_frame(bm.shift(bm.stack([(0.0, bm.rrect(0.014, lg_p, 0.002, 3)), (0.0024, bm.rrect(0.012, lg_p - 0.001, 0.002, 3))], LEA2), (0.0, lg_p / 2.0, 0.001)), np.stack([x_p, y_p, np.cross(x_p, y_p)], 1), p_po), Wh, p_po)

    # Scroll case behind the pouch on the left hip
    d0 = np.array((math.sin(SCROLL_T[0]), -math.cos(SCROLL_T[0]), 0.0))
    d1 = np.array((math.sin(SCROLL_T[1]), -math.cos(SCROLL_T[1]), 0.0))
    a_s = np.array((ax[0], ax[1], SCROLL_Z[0])) + d0 * (bm.radius(hm, SCROLL_T[0], SCROLL_Z[0]) + 0.025)
    b_s = np.array((ax[0], ax[1], SCROLL_Z[1])) + d1 * (bm.radius(hm, SCROLL_T[1], SCROLL_Z[1]) + 0.036)
    y_s = unit(a_s - b_s)
    x_s = unit(np.cross(y_s, d0))
    Bs = np.stack([x_s, y_s, np.cross(x_s, y_s)], 1)
    bm.solid(car, bm.at_frame(scroll_case(), Bs, a_s), side_w(SCROLL_T[0], 0.22), a_s)
    q_s = np.array((ax[0], ax[1], BELT["z"])) + d0 * (bm.radius(hm, SCROLL_T[0], SKIRT_TOP) + waist_t + 0.0012)
    e_s = a_s - Bs[:, 1] * 0.048 + Bs[:, 2] * (SCROLL_R * 0.90)
    ys_l = unit(q_s - e_s)
    xs_l = unit(np.cross(ys_l, d0))
    lg_s = np.linalg.norm(q_s - e_s) + 0.016
    bm.solid(car, bm.at_frame(bm.shift(bm.stack([(0.0, bm.rrect(0.010, lg_s, 0.002, 3)), (0.0024, bm.rrect(0.009, lg_s - 0.001, 0.002, 3))], LEA2), (0.0, lg_s / 2.0, 0.0)), np.stack([xs_l, ys_l, np.cross(xs_l, ys_l)], 1), e_s), Wh, e_s)
    return decos


def chest(C, body, rig, skin, keys, cfg=None):
    """Builds maga_comun_pecho_f across seed variants of neck, sleeves, hem, belt, capelet, and book."""
    cfg = cfg or variant(0)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)

    neck = cfg["neck"]
    if neck == "collar":
        bodice = cj.layer(skin, C, cut_bodice(C, cfg), BODICE_EASE, NP, torso=True, split=False, trim=0,
                          mats=(LINEN, LINEN), extra=bodice_folds(C, cfg))
    else:
        closed_ref = None
        if neck in ("keyhole", "v"):
            closed_ref = cj.layer(skin, C, cut_bodice(C, dict(cfg, neck="collar")), BODICE_EASE, NP,
                                  torso=True, split=False, trim=0, mats=(LINEN, LINEN),
                                  extra=bodice_folds(C, dict(cfg, neck="off")))
        fine_fn = (lambda G: (G[:, 2] > 1.16) & (np.abs(G[:, 0]) < 0.095)) if neck in ("keyhole", "v") else None
        bodice = BodiceLayer(skin, C.M, cut_bodice(C, cfg), BODICE_EASE, torso=True, split=False, trim=0,
                             mats=(LINEN, LINEN), extra=bodice_folds(C, cfg), fine=fine_fn,
                             neck=neck, hipf=C.M["hipf"], closed_ref=closed_ref)
        bodice.shape(skin.P0, NP)
    bodice.wall_mat = LINEN

    piping_decos = []
    if neck != "collar" or cfg["sleeves"] == "none":
        is_arm_loop = lambda pts: pts[:, 2].mean() > 1.24 and abs(pts[:, 0].mean()) > 0.10  # noqa: E731
        is_key_loop = lambda pts: pts[:, 2].min() > 1.22 and pts[:, 2].max() < 1.40 and abs(pts[:, 0].mean()) < 0.06  # noqa: E731

        def keep_pipe(pts):
            if cfg["sleeves"] == "none" and is_arm_loop(pts):
                return True
            if neck == "off":
                return pts[:, 2].min() > 1.15 and abs(pts[:, 0].mean()) < 0.09
            if neck == "v":
                return pts[:, 2].min() > 1.15 and abs(pts[:, 0].mean()) < 0.08
            return False

        if neck == "keyhole":
            ed_key = filter_edging(cj.edging(bodice, KEYHOLE_PIPING_W, TRIM, t=KEYHOLE_PIPING_T), is_key_loop)
            if ed_key is not None:
                # Keep keyhole piping flush on the cloth edge (zero inward overhang into the skin opening)
                verts = list(ed_key.v)
                for k in range(0, len(verts), 4):
                    i0, x0, _, _ = verts[k]
                    i1, x1, _, z1 = verts[k + 1]
                    verts[k] = (i0, x0, 0.0, -KEYHOLE_PIPING_DROP)
                    verts[k + 1] = (i1, x1, 0.0, z1)
                ed_key.v = verts
                piping_decos.append(ed_key)
        pipe_step = 0.004 if neck == "v" else 0.007
        ed_pipe = filter_edging(cj.edging(bodice, NECK_PIPING_W, TRIM, step=pipe_step, t=NECK_PIPING_T), keep_pipe)
        if ed_pipe is not None:
            if neck == "v":
                # cj.edging computes the inward sign `sg` per vertex, which can flip +-1 on a steep bust curve and
                # twist the ribbon inside-out (dark notches). Force every vertex in each loop to use the loop's
                # majority sign so the V-neck piping is a single continuous, untwisted ribbon.
                verts = list(ed_pipe.v)
                n_loops = len(verts) // 4
                signs = [1.0 if verts[4 * k + 2][2] >= 0.0 else -1.0 for k in range(n_loops)]
                maj = 1.0 if sum(signs) >= 0.0 else -1.0
                for k in range(n_loops):
                    i0, x0, y0, _ = verts[4 * k]
                    i1, x1, y1, _ = verts[4 * k + 1]
                    i2, x2, y2, _ = verts[4 * k + 2]
                    i3, x3, y3, z3 = verts[4 * k + 3]
                    verts[4 * k] = (i0, x0, -maj * 0.0018, -0.0028)
                    verts[4 * k + 1] = (i1, x1, -maj * 0.0018, NECK_PIPING_T * 0.90)
                    verts[4 * k + 2] = (i2, x2, maj * NECK_PIPING_W * 0.45, NECK_PIPING_T)
                    verts[4 * k + 3] = (i3, x3, maj * NECK_PIPING_W, z3)
                ed_pipe.v = verts
            piping_decos.append(ed_pipe)

    arm_car = gr.Car(ghost)
    slv_V, slv_F, slv_W = sleeves(arm_car, skin, C, cfg)

    cape_car = gr.Car(ghost, (skin.warm < 0.5) & (skin.wleg < 0.5))
    cape_car.clear = 0.008
    cape_car.rounds = 10
    cape_surf = capelet_and_hood(cape_car, skin, C, body, rig, bodice, slv_V, slv_F, slv_W, cfg) if cfg["capelet"] == "on" else None

    crys_decos = crystal_pendant(skin, C, bodice, cfg, cape_surf)

    hm = cj.hang_map(C, skin, SKIRT_TOP, 0.28, bodice)
    sk_free = skirt(C, skin, bodice, hm, cfg)

    gear_car = gr.Car(ghost, skin.warm < 0.6)
    gear_car.clear = 0.0035
    gear_car.rounds = 8
    waist_layers, waist_decos = ([], [])
    if cfg["belt"] == "corset":
        waist_layers, waist_decos = corset_cincher(C, skin, NP, gear_car, hm, bodice=bodice)
    elif cfg["belt"] == "sash":
        waist_layers, waist_decos = sash_waist(C, skin, NP, bodice, hm, cfg)
    belt_decos = belt_and_gear(gear_car, skin, C, bodice, hm, cfg, sk_free=sk_free)

    decos = belt_decos + waist_decos + piping_decos + crys_decos + [sk_free]
    if cfg["sleeves"] != "none":
        decos.append(arm_car.bind())
    if cfg["capelet"] == "on":
        decos.append(cape_car.bind())
    decos.append(gear_car.bind())

    return piece("chest", body, rig, skin, [bodice] + waist_layers + [ghost], decos, keys, cfg=cfg)


# ------------------------------------------------------------------ boots

def fix_boot_car(car, skin):
    """Lifts toe cap over upper (A1) and orients all boot carrier components outward (A2)."""
    V = np.array(car.V, float)
    if not len(V) or not len(car.f):
        return
    up_tris = []
    for q, m, _, _ in car.f:
        if m == LEA:
            up_tris.append((q[0], q[1], q[2]))
            if len(q) == 4:
                up_tris.append((q[0], q[2], q[3]))
    if up_tris:
        up_T = np.array(up_tris, int)
        up_N = bf.vnormals(V, up_T)
        bvh_up = BVHTree.FromPolygons([tuple(p) for p in V], [tuple(t) for t in up_T])
        # Find LEA2 face components belonging to the toe caps (low toe z < 0.018 and dome top z > 0.025)
        adj = {}
        lea2_faces = [(i, q) for i, (q, m, _, _) in enumerate(car.f) if m == LEA2]
        for idx_f, (_, q) in enumerate(lea2_faces):
            for v in q:
                adj.setdefault(v, []).append(idx_f)
        seen_f = set()
        for start in range(len(lea2_faces)):
            if start in seen_f:
                continue
            comp_v, stack = set(), [start]
            seen_f.add(start)
            while stack:
                ci = stack.pop()
                for v in lea2_faces[ci][1]:
                    comp_v.add(v)
                    for ni in adj.get(v, ()):
                        if ni not in seen_f:
                            seen_f.add(ni)
                            stack.append(ni)
            iv = np.array(sorted(comp_v), int)
            if V[iv, 2].min() < 0.018 and V[iv, 2].max() > 0.025:
                for vi in iv:
                    loc, _, fi, _ = bvh_up.find_nearest(Vector(V[vi]))
                    t = up_T[fi]
                    nn = (up_N[t] * bf.bary_of(V, t, np.array(loc))[:, None]).sum(0)
                    nn_len = float(np.linalg.norm(nn))
                    if nn_len > 1e-9:
                        nn = nn / nn_len
                        if float((V[vi] - np.array(loc)) @ nn) > 0.0:
                            V[vi] += nn * BOOT_TOECAP_LIFT
        car.V = [tuple(p) for p in V]
        car.Q = [tuple(p) for p in V]

    bm_c = bmesh.new()
    verts = [bm_c.verts.new(tuple(p)) for p in V]
    bm_faces = []
    for i, (q, _, _, _) in enumerate(car.f):
        try:
            f = bm_c.faces.new([verts[k] for k in q])
            f.index = i
            bm_faces.append((i, f))
        except ValueError:
            bm_faces.append((i, None))
    bm_c.faces.ensure_lookup_table()
    bm_c.normal_update()
    bvh_s = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    NP_s = bf.vnormals(skin.P0, skin.T)
    seen = set()
    for i, f0 in bm_faces:
        if f0 is None or f0.index in seen:
            continue
        comp, stack = [], [f0]
        seen.add(f0.index)
        while stack:
            f = stack.pop()
            comp.append(f)
            for e in f.edges:
                for nf in e.link_faces:
                    if nf.index not in seen:
                        seen.add(nf.index)
                        stack.append(nf)
        bmesh.ops.recalc_face_normals(bm_c, faces=comp)
        bm_c.normal_update()
        vote = 0.0
        for f in comp:
            loc, _, fi, _ = bvh_s.find_nearest(f.calc_center_median())
            t = skin.T[fi]
            nn = (NP_s[t] * bf.bary_of(skin.P0, t, np.array(loc))[:, None]).sum(0)
            ln = float(np.linalg.norm(nn))
            if ln > 1e-9:
                vote += f.calc_area() * float(f.normal.dot(Vector(nn / ln)))
        if vote < 0.0:
            bmesh.ops.reverse_faces(bm_c, faces=comp)
    bm_c.normal_update()
    new_f = []
    for i, f in bm_faces:
        q, m, ref, s = car.f[i]
        if f is not None and len(q) >= 3:
            nq = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
            if float(f.normal.dot(Vector(nq))) < 0.0:
                q = q[::-1]
        new_f.append((q, m, ref, s))
    car.f = new_f
    bm_c.free()


def feet(C, body, rig, skin, keys, cfg=None):
    """Builds maga_comun_botas_f: calf-high leather boots with folded cuff and one brass-buckled strap."""
    cfg = cfg or variant(0)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.026),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0, 1))  # noqa: E731
    shaft = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["z0"], z1=BOOT["z1"])), 0.0056, NP, trim=0, mats=(LEA, LEA2),
                     seams=[lambda G: np.abs(G[:, 0]) - legx(G)],
                     extra=lambda G: 0.75 * fold(G) + BOOT_SHAFT_LIFT * (1 - sst(0.150, 0.220, G[:, 2])))
    shaft.wall_mat = LEA

    cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["cuff"], z1=BOOT["z1"] + 0.004)), BOOT_CUFF_EASE, NP, trim=0,
                    mats=(LEA2, LEA2), extra=lambda G: 0.0032 * (1 - sst(BOOT["cuff"], BOOT["z1"], G[:, 2])))
    cuff.wall_mat = LEA2

    Dc = Deco(cuff)
    car = gu.Carrier(ghost, skin.wleg > 0.5)
    keep_st = cl.STRAP_T
    try:
        cl.STRAP_T = BOOT_STRAP_T
        for side in (1, -1):
            p, ax = cl.limb_point(C, "Foot", "LowerLeg", (BOOT["strap_z"] - F_[2]) / (K[2] - F_[2]), side)
            cl.belt(Dc, p, ax, BOOT["strap_w"], LEA, BRASS, buckle_at=0.55 if side > 0 else 0.45,
                    size=(0.022, 0.024), n=52, reach=0.14)
    finally:
        cl.STRAP_T = keep_st

    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA, LEA2, BRASS, LEA2
    gu.SOLE = dict(keep[4], heel=BOOT["heel"], back=0.052, arch=-0.0020)
    gu.last_boot(car, skin, C)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep
    fix_boot_car(car, skin)

    return piece("feet", body, rig, skin, [shaft, cuff, ghost], [Dc, car.bind()], keys, cfg=cfg)


# ------------------------------------------------------------------ seated sheet pose, shots & checks

BODY = gu.BODY


def sit_drape_chest(ob, body, rig, skin, C=None, cfg=None):
    """Drapes ONLY the skirt (below SKIRT_TOP) onto the lap and down over the knees for the seated pose ("Sentada")."""
    cfg = cfg or variant(0)
    has_slits = cfg["hem"] != "mini"
    me = ob.data
    ca = me.color_attributes.get(at.FREE_ATTR)
    if not ca:
        return
    free = np.array([d.color[0] for d in ca.data])
    V0 = np.array([v.co for v in (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices)])
    skirt_mask = (free > 0.02) & (V0[:, 2] < SKIRT_TOP)
    if not skirt_mask.any():
        return
    sash_mats = {i for i, m in enumerate(me.materials) if m and "faja" in m.name}
    sash_mask = np.zeros(len(V0), bool)
    if sash_mats:
        for p in me.polygons:
            if p.material_index in sash_mats:
                sash_mask[list(p.vertices)] = True
        sash_mask &= skirt_mask

    P = gu.posed(body, rig, gu.poses()["sentada"])
    grp_names = [g.name for g in ob.vertex_groups]
    M = gu.bone_mats(rig, grp_names)
    y_knee = float(0.5 * (rig.pose.bones["LeftLowerLeg"].head.y + rig.pose.bones["RightLowerLeg"].head.y))
    z_knee = float(0.5 * (rig.pose.bones["LeftLowerLeg"].head.z + rig.pose.bones["RightLowerLeg"].head.z))
    M_hips = M[grp_names.index("Hips")]
    pg.reset_pose(rig)

    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V_posed = bm.pose_v(V0, W, M)
    P_hips = (np.hstack([V0, np.ones((len(V0), 1))]) @ M_hips.T)[:, :3]

    legs_ = skin.T[(skin.wleg[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_])
    N_leg = bf.vnormals(P, skin.T)

    if C is not None:
        ax = np.array((0.0, -C.M["hipf"]))
    else:
        hip_ring = V0[skirt_mask & (V0[:, 2] > SKIRT_TOP - 0.06)]
        ax = np.array((0.0, float(hip_ring[:, 1].mean()))) if len(hip_ring) else np.array((0.0, 0.0))

    def lap(x, y):
        hit = bvh.ray_cast(Vector((x, y, 1.5)), Vector((0.0, 0.0, -1.0)))
        return hit[0].z if hit[0] is not None else -9.0

    y_front_knee = y_knee - SIT_KNEE_FWD
    t0_all = np.arctan2(V0[:, 0] - ax[0], -(V0[:, 1] - ax[1]))
    V_tgt = V_posed.copy()

    for i in np.where(skirt_mask)[0]:
        x0, y0, z0 = V0[i]
        t0 = float(t0_all[i])
        drop = SKIRT_TOP - z0
        s = max(0.0, drop - 0.032)

        # Front-panel drape: advance along the thighs to the knees, then bend vertically down over the shins
        if s <= SIT_THIGH_LEN:
            u = s / SIT_THIGH_LEN
            y_f = lerp(y0, y_front_knee, u ** 0.88)
            z_bend = 0.0
        else:
            over = s - SIT_THIGH_LEN
            y_f = y_front_knee - SIT_KNEE_OUT * math.sin(min(over / 0.06, 1.0) * math.pi * 0.5) - 0.02 * over
            z_bend = -over

        y_sample = max(y_f, y_knee - 0.015)
        mid = lap(math.copysign(SIT_THIGH_MID_X, x0), y_sample)
        if mid > 0.0:
            if abs(x0) < SIT_THIGH_SPAN:
                z_surf = max(lap(x0, y_sample), mid - 0.018)
            else:
                z_surf = mid - 0.018 - min(0.95 * (abs(x0) - SIT_THIGH_SPAN), 0.065)
            z_f = z_surf + SIT_LAP_GAP + z_bend
        else:
            z_f = z0

        p_front = lerp(P_hips[i], np.array((x0, y_f, z_f)), float(sst(0.0, SIT_LAP_RAMP, s)))
        p_back = P_hips[i]

        # Blend smoothly across the upper closed skirt and fall back panel edges downward below the slit apex
        w_side = 1.0 - float(sst(SIT_SIDE_SPAN[0], SIT_SIDE_SPAN[1], abs(t0)))
        if has_slits and z0 < SKIRT_SLIT_Z and abs(t0) > SKIRT_SLIT_T:
            w_side *= float(sst(SKIRT_SLIT_Z - SIT_BACK_FALL, SKIRT_SLIT_Z, z0))
        V_tgt[i] = lerp(p_back, p_front, w_side)

    # Smooth along skirt edges (slit trims share the same vertices and follow their panel edges)
    E = np.array([e.vertices for e in me.edges])
    E = E[(V0[E[:, 0], 2] < SKIRT_TOP) & (V0[E[:, 1], 2] < SKIRT_TOP) & skirt_mask[E].any(1)]
    a_e = np.concatenate([E[:, 0], E[:, 1]])
    b_e = np.concatenate([E[:, 1], E[:, 0]])
    deg = np.maximum(np.bincount(a_e, minlength=len(V_tgt)), 1)

    def clamp_legs():
        for i in np.where(skirt_mask)[0]:
            x, y, z = V_tgt[i]
            if y > y_knee - 0.05 and z > z_knee - 0.10 and abs(t0_all[i]) < 1.35:
                mid = lap(math.copysign(SIT_THIGH_MID_X, x), y)
                if mid > 0.0 and abs(x) < SIT_THIGH_SPAN:
                    z_min = max(lap(x, y), mid - 0.018) + SIT_LEG_CLEAR
                    if z < z_min:
                        V_tgt[i, 2] = z_min
            loc, _, f_idx, _ = bvh.find_nearest(Vector(V_tgt[i]))
            tri = legs_[f_idx]
            nn = unit((N_leg[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0))
            d_leg = float((V_tgt[i] - np.array(loc)) @ nn)
            if -0.05 < d_leg < SIT_LEG_CLEAR:
                V_tgt[i] += nn * (SIT_LEG_CLEAR - d_leg)

    for _ in range(SIT_SMOOTH_ITERS):
        m = np.stack([np.bincount(a_e, V_tgt[b_e, c], len(V_tgt)) for c in range(3)], 1) / deg[:, None]
        V_tgt[skirt_mask] = 0.5 * V_tgt[skirt_mask] + 0.5 * m[skirt_mask]
    clamp_legs()
    for _ in range(2):
        m = np.stack([np.bincount(a_e, V_tgt[b_e, c], len(V_tgt)) for c in range(3)], 1) / deg[:, None]
        V_tgt[skirt_mask] = 0.6 * V_tgt[skirt_mask] + 0.4 * m[skirt_mask]
    clamp_legs()
    if sash_mask.any():
        for i in np.where(sash_mask)[0]:
            d_rad = unit(np.array((V_tgt[i, 0] - ax[0], V_tgt[i, 1] - ax[1], 0.0)))
            V_tgt[i] += d_rad * (0.5 * SASH_SIT_LIFT) + np.array((0.0, 0.0, SASH_SIT_LIFT))

    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    rest_sentada = gu.unpose(V_tgt, W, M)
    k.data.foreach_set("co", np.where(skirt_mask[:, None], rest_sentada, V0).ravel())
    k.value = 0.0


def finalize_piece(slot, ob, rig, skin, C, body, cfg, dense=False, sit=True):
    """Applies decimation budget, mesh cleanup (A2/A4), UV restore, material cleanup (A3), sharp edges, and seated drape."""
    keep_cap = gr.LIGHT_CAP
    try:
        if not dense:
            own = np.zeros(len(ob.data.vertices))
            ob.data.attributes["propio"].data.foreach_get("value", own)
            ob.data.calc_loop_triangles()
            mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
            print("%s: capas %d, piezas sueltas %d" % (slot, len(ob.data.loop_triangles) - mine, mine))
            gr.LIGHT_CAP = 0.0018
            budget = TRIS[slot] + (TRIS_WAIST_EXTRA if slot == "chest" and cfg["belt"] != "leather" else 0)
            gr.lighten(ob, rig, mine + budget)
        gr.drop_loose(ob)
        clean_mesh(ob, orient=(slot == "feet"), skin=skin)
        own_uv(ob)
        drop_unused_materials(ob)
        ob.data.set_sharp_from_angle(angle=math.radians(42))
    finally:
        gr.LIGHT_CAP = keep_cap
    if slot == "chest" and sit:
        sit_drape_chest(ob, body, rig, skin, C, cfg)


VAR_BUST = None   # bust key name ("b100") for the variants sheet; arg bustosem=b100 (keys built, slower)


def variants_sheet(semillas_list=None, px=600):
    """Renders 8 seeds (or `semillas_list`) front and 3/4 views into docs/galeria/personajes/maga_comun/maga_comun_semillas.png."""
    import vestido_maga as vm
    seeds_list = list(SHEET_SEEDS) if not semillas_list else [int(s) for s in semillas_list]
    tiles_var = os.path.join(ap.OUT, "_tiles_maga_comun_semillas" + ("_" + VAR_BUST if VAR_BUST else ""))
    os.makedirs(tiles_var, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)
    H = 1.70
    rows, row = [], []
    for sd in seeds_list:
        cfg_s = variant(sd)
        body_s, rig_s = pg.open_sex("f")
        skin_s = bf.Skin(body_s)
        C_s = cl.Ctx(skin_s, rig_s, "f")
        keys_s = False
        if VAR_BUST:
            cj.game_keys(body_s)
            keys_s = [k.name for k in body_s.data.shape_keys.key_blocks[1:] if k.name.startswith("Bust_") and not k.name.startswith(cj.NO_KEYS)]
        ob_c = chest(C_s, body_s, rig_s, skin_s, keys_s, cfg_s)
        finalize_piece("chest", ob_c, rig_s, skin_s, C_s, body_s, cfg_s, dense=False, sit=False)
        ob_f = feet(C_s, body_s, rig_s, skin_s, keys_s, cfg_s)
        finalize_piece("feet", ob_f, rig_s, skin_s, C_s, body_s, cfg_s, dense=False, sit=False)

        body_s.hide_render = False
        vm.hide_bra(body_s)
        pp.review_light()
        sc = bpy.context.scene
        sc.view_settings.exposure = -0.62
        sc.render.resolution_percentage = round(px / 420 * 100)
        wig_s = cj.Wig(body_s, rig_s, "media_melena")
        wig_s.wear(None, [], "suelto")
        cl.set_keys([body_s, ob_c, ob_f], BODY[VAR_BUST] if VAR_BUST else {})
        for idx_v, (lab, rz) in enumerate((("frente", 0), ("3/4", 30))):
            pg.reset_pose(rig_s)
            fp.arms_down(rig_s, 1.0)
            out_p = os.path.join(tiles_var, "s%d_%d.png" % (sd, idx_v))
            row.append(ap.tile(rig_s, rz, "semilla %d %s" % (sd, lab), out_p, 0.54 * H, 1.18 * H))
        wig_s.remove()
        if len(row) == 4:
            rows.append(row)
            row = []
    if row:
        rows.append(row)
    out_sheet = os.path.join(SHEET_DIR, "maga_comun_semillas%s.png" % ("_" + VAR_BUST if VAR_BUST else ""))
    pg.stitch(rows, out_sheet)
    print("semillas:", seeds_list, "->", out_sheet)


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
    wig = cj.Wig(body, rig, "media_melena")
    by = {o.name.split("_")[2]: o for o in obs}

    def shot(name, pose, rz, pivot=0.54, ortho=1.18, keys="b35", only=None, hide=(), bare=False, hair=True):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs[0].data.shape_keys else {}
        cl.set_keys([body] + obs, k)
        wig.wear(None, [], "suelto")
        body.hide_render = bool(bare)
        for o in wig.meshes:
            o.hide_render = bool(bare) or not hair or "cabeza" in hide
        for n, o in by.items():
            o.hide_render = (only is not None and n not in only) or n in hide
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        if "pecho" in by and by["pecho"].data.shape_keys and "Sentada" in by["pecho"].data.shape_keys.key_blocks:
            by["pecho"].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        ap.tile(rig, rz, "", os.path.join(TILES, name + ".png"), pivot * H, ortho * H)

    for n, rz in (("frente", 0), ("34", 30), ("perfil", 90), ("espalda", 180), ("34izq", -35), ("34atras", 145)):
        shot(n, "abajo", rz)
    shot("c_cristal", "abajo", 10, 0.785, 0.28)
    shot("c_capa", "abajo", 145, 0.78, 0.38, hair=False)
    shot("c_espalda", "abajo", 180, 0.77, 0.40, hair=False)
    shot("c_manga", "abajo", 55, 0.60, 0.36)
    shot("c_cinto", "abajo", -15, 0.52, 0.36)
    shot("c_libro", "abajo", -55, 0.51, 0.32)
    shot("c_bolsa", "abajo", 70, 0.51, 0.32)
    shot("c_tajo", "abajo", -40, 0.35, 0.50)
    shot("c_falda", "abajo", 150, 0.35, 0.52)
    shot("c_botas", "abajo", 30, 0.14, 0.34)
    shot("c_botaslado", "abajo", 90, 0.11, 0.28)

    for n, pose, rz, pv, oz in (("p_guardia", "guardia", 30, 0.54, 1.18), ("p_correr", "correr", -55, 0.54, 1.22),
                                ("p_arriba", "arriba", 20, 0.58, 1.28), ("p_sentada", "sentada", 35, 0.44, 1.05)):
        shot(n, pose, rz, pv, oz)
    for b in ("b0", "b35", "b70", "b100"):
        shot("busto_%s_f" % b, "abajo", 0, 0.74, 0.46, keys=b)
        shot("busto_%s_q" % b, "abajo", 35, 0.74, 0.46, keys=b)
        shot("busto_%s_p" % b, "abajo", 90, 0.74, 0.46, keys=b)
    shot("cuerpo_pesada", "abajo", 30, keys="pesada")
    shot("cuerpo_cadera", "abajo", 30, keys="cadera")
    shot("cuerpo_delgada", "abajo", 30, keys="delgada")

    for n in by:
        pv, oz = dict(pecho=(0.51, 0.85), botas=(0.15, 0.36))[n]
        for tag, rz in (("f", 20), ("e", 160)):
            shot("r_%s_%s" % (n, tag), "abajo", rz, pv, oz, only=(n,), bare=True)

    wig.remove()
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)

    if not which:
        try:
            sheets()
        except ImportError:
            os.makedirs(SHEET_DIR, exist_ok=True)
            rows = [[os.path.join(TILES, n + ".png") for n in r if os.path.exists(os.path.join(TILES, n + ".png"))]
                    for r in (("frente", "34", "espalda", "perfil"), ("c_cristal", "c_capa", "c_cinto", "c_tajo"),
                              ("p_guardia", "p_correr", "p_arriba", "p_sentada"))]
            rows = [r for r in rows if r]
            if rows:
                pg.stitch(rows, os.path.join(SHEET_DIR, "maga_comun.png"))
    if not which or "semillas" in which:
        variants_sheet(semillas, px)


GREY = (0.73,) * 3      # sRGB: under half in linear, where unity_maps only multiplies; Unity's tint over it is the colour
GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras"))
PLAIN = {
    LINEN: "maga_comun_lino",
    TRIM: "maga_comun_crema",
    BRASS: "maga_comun_laton",
    LEA: "maga_comun_cuero",
    LEA2: "maga_comun_cuero2",
    CAPE: "maga_comun_lana",
    CAPE_HEM: "maga_comun_pespunte",
    CRYSTAL: "maga_comun_cristal",
    PAPER: "maga_comun_papel",
    SASH: "maga_comun_faja",
}
SHARED = {
    LINEN: "luchador_lino",
    TRIM: "luchador_lino",
    SASH: "luchador_lino",
    PAPER: "luchador_lino",
    CAPE: "placas_tela",
    LEA: "placas_cuero",
    LEA2: "placas_cuero",
    BRASS: "placas_acero",
}


def _plain_mat_name(name):
    """Maps a runtime variant material name back to its plain PLAIN FBX material name."""
    base = name.split(".", 1)[0]
    for prefix, plain in (
        ("maga_comun_capa_pespunte", PLAIN[CAPE_HEM]),
        ("maga_comun_capa", PLAIN[CAPE]),
        ("maga_comun_lino", PLAIN[LINEN]),
        ("maga_comun_crema", PLAIN[TRIM]),
        ("maga_comun_laton", PLAIN[BRASS]),
        ("maga_comun_cuero2", PLAIN[LEA2]),
        ("maga_comun_cuero", PLAIN[LEA]),
        ("maga_comun_cristal", PLAIN[CRYSTAL]),
        ("maga_comun_papel", PLAIN[PAPER]),
        ("maga_comun_faja", PLAIN[SASH]),
    ):
        if base == prefix or base.startswith(prefix + "_"):
            return plain
    raise AssertionError("Material desconocido en export: %s" % name)


def export_maps():
    """Exports grey maps (for Unity tinting) at 2K into Juego/Assets/Resources/Armaduras/texturas, reusing existing scan maps
    where already present (luchador_lino, placas_tela, placas_cuero, placas_acero) and keeping dedicated maps for crystal and stitched cape hem."""
    import shutil
    tex = os.path.join(GAME, "texturas")
    os.makedirs(pp.MAPS, exist_ok=True)
    os.makedirs(tex, exist_ok=True)
    _MAT_CFG[0] = None
    M = mats()
    has = lambda name: all(os.path.exists(os.path.join(tex, "%s_%s.png" % (name, q))) for q in ("base", "ms", "nor"))  # noqa: E731

    def put(src_maps, dst_name):
        for q, path in src_maps.items():
            shutil.copyfile(bpy.path.abspath(path), os.path.join(tex, "%s_%s.png" % (dst_name, q)))

    used_map = {}
    cloth_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=4.5, nor=2.2, mix=0.55, grain=4.0, rough=(0.68, 0.96), col=GREY)
    wool_cfg = dict(at.DECOR_BORDE, emit=0.0, src="poly_wool_herringbone", rep=2.5, nor=2.2, mix=0.55, grain=4.0, rough=(0.72, 0.98), col=GREY)
    lea_cfg = dict(adornos.LEATHER, **dict(cl.GRAIN, col=GREY))
    brass_cfg = dict(pp.SOFT["acero_borde"], col=GREY, grain=3.5, mix=0.45, nor=1.4, rough=(0.26, 0.62), emit=0.0)
    crystal_cfg = dict(pp.SOFT["acero_borde"], col=GREY, metal=0.0, grain=2.5, mix=0.22, nor=0.8, rough=(0.06, 0.24), emit=0.0)

    if has(SHARED[LINEN]):
        used_map[LINEN] = used_map[TRIM] = used_map[SASH] = used_map[PAPER] = SHARED[LINEN]
    else:
        put(pp.unity_maps(PLAIN[LINEN] + "_gris", cloth_cfg), PLAIN[LINEN])
        used_map[LINEN] = used_map[TRIM] = used_map[SASH] = used_map[PAPER] = PLAIN[LINEN]

    if has(SHARED[LEA]):
        used_map[LEA] = used_map[LEA2] = SHARED[LEA]
    else:
        put(pp.unity_maps(PLAIN[LEA] + "_gris", lea_cfg), PLAIN[LEA])
        used_map[LEA] = used_map[LEA2] = PLAIN[LEA]

    if has(SHARED[BRASS]):
        used_map[BRASS] = SHARED[BRASS]
    else:
        put(pp.unity_maps(PLAIN[BRASS] + "_gris", brass_cfg), PLAIN[BRASS])
        used_map[BRASS] = PLAIN[BRASS]

    grey_wool = pp.pbr_mat(PLAIN[CAPE] + "_gris", wool_cfg, sheen=CLOTH_SHEEN)
    adornos.wrinkle(grey_wool)
    if has(SHARED[CAPE]):
        used_map[CAPE] = SHARED[CAPE]
    else:
        put(gr.maps_of(grey_wool), PLAIN[CAPE])
        used_map[CAPE] = PLAIN[CAPE]

    hem_gris = {q: os.path.join(pp.MAPS, "%s_gris_%s.png" % (PLAIN[CAPE_HEM], q)) for q in ("base", "ms", "nor")}
    cv = gr.Cloth2K(gr.maps_of(grey_wool), 2.5, CAPE_STRIP_U, CAPE_STRIP_V)
    stitch_col = tuple(comun.srgb_to_linear(c) for c in (0.98, 0.96, 0.90))
    n_dash = 10
    step = CAPE_STRIP_U / n_dash
    for idx_d in range(n_dash):
        x0 = idx_d * step + 0.004
        cv.leaf([(x0, 0.010), (x0 + 0.013, 0.010)], lambda t: 0.0014, stitch_col, wrap=CAPE_STRIP_U)
    cv.save(hem_gris)
    put(hem_gris, PLAIN[CAPE_HEM])
    used_map[CAPE_HEM] = PLAIN[CAPE_HEM]

    put(pp.unity_maps(PLAIN[CRYSTAL] + "_gris", crystal_cfg), PLAIN[CRYSTAL])
    used_map[CRYSTAL] = PLAIN[CRYSTAL]

    for i, m in enumerate(M):
        tag = "shared:%s" % used_map[i] if used_map[i] != PLAIN[i] else "own:%s" % used_map[i]
        print("MAPA %s (%s): rep %s normal %s" % (
            PLAIN[i], tag,
            [round(n.inputs["Scale"].default_value[0], 2) for n in m.node_tree.nodes if n.type == "MAPPING"],
            [round(n.inputs["Strength"].default_value, 2) for n in m.node_tree.nodes if n.type == "NORMAL_MAP"]))


def export(built, seed):
    """Exports maga_comun_pecho_s<k>_f.fbx (k = index of seed in SHEET_SEEDS) and, when k == 0, maga_comun_botas_f.fbx
    to salida/Armaduras and Juego/Assets/Resources/Armaduras, verified with ap.verify and triangle/shape-key counts.
    Keeps all shape keys (including Sentada) on one skinned mesh per slot without separating libre cloth."""
    import shutil
    import gotica_casco as gc
    assert seed in SHEET_SEEDS, "export requiere seed en SHEET_SEEDS %s (recibido %d)" % (SHEET_SEEDS, seed)
    k = SHEET_SEEDS.index(seed)
    slots = [s for s in (("chest", "feet") if k == 0 else ("chest",)) if s in built]
    assert slots, "No hay piezas construidas para exportar"
    os.makedirs(ap.OUT, exist_ok=True)
    os.makedirs(GAME, exist_ok=True)
    snap = os.path.join(ap.OUT, "_maga_comun_export_tmp.blend")
    if len(slots) > 1:
        bpy.ops.wm.save_as_mainfile(filepath=snap)
    try:
        for idx, s in enumerate(slots):
            if idx > 0:
                bpy.ops.wm.open_mainfile(filepath=snap)
            ob = bpy.data.objects["maga_comun_%s_f" % NAMES[s]]
            rig = ob.find_armature()
            for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
                bpy.data.objects.remove(o)
            me = ob.data
            name = "maga_comun_%s_s%d_f" % (NAMES[s], k) if s == "chest" else "maga_comun_%s_f" % NAMES[s]
            ob.name = me.name = name

            used = {q.material_index for q in me.polygons}
            for i in reversed(range(len(me.materials))):
                if i not in used:
                    me.materials.pop(index=i)
            pnames = [_plain_mat_name(m.name) for m in me.materials]
            assert len(set(pnames)) == len(pnames), pnames
            for m in bpy.data.materials:
                m.name = "vieja_" + m.name
            for i, pname in enumerate(pnames):
                me.materials[i] = bpy.data.materials.new(pname)

            if me.shape_keys:
                me.vertices.foreach_set("co", [c for kv in me.shape_keys.reference_key.data for c in kv.co])
                for kb in me.shape_keys.key_blocks:
                    kb.value = 0.0
            me.update()

            me.calc_loop_triangles()
            tris = len(me.loop_triangles)
            nkeys = len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0
            print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (
                ob.name, tris, len(me.vertices), nkeys, [m.name for m in me.materials]))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            gc.export(rig, [ob], fbx)
            ap.verify(fbx, [name])
            o2 = bpy.data.objects[name]
            o2.data.calc_loop_triangles()
            got_tris = len(o2.data.loop_triangles)
            got_keys = len(o2.data.shape_keys.key_blocks) - 1 if o2.data.shape_keys else 0
            assert got_tris == tris, (name, got_tris, tris)
            assert got_keys == nkeys, (name, got_keys, nkeys)
            shutil.copyfile(fbx, os.path.join(GAME, name + ".fbx"))
    finally:
        if len(slots) > 1 and os.path.exists(snap):
            os.remove(snap)


def main(args):
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 600)
    seed = next((int(a[5:]) for a in args if a.startswith("seed=")), 0)
    sem_arg = next((a[9:] for a in args if a.startswith("semillas=")), None)
    global VAR_BUST
    VAR_BUST = next((a[9:] for a in args if a.startswith("bustosem=")), None)
    semillas = [int(s) for s in sem_arg.split(",") if s.strip()] if sem_arg is not None else None
    cl.RARITY = RARITY
    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["maga_comun_%s_f" % NAMES[s]] for s in SLOTS]
        if "solomedir" in args:
            skin = bf.Skin(body)
            gu.gaps(body, rig, skin, obs)
            bm.measure(body, rig, skin, obs, cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, which, px, semillas)
        return

    cfg = variant(seed)
    print("semilla %d/%d:" % (seed % seeds(), seeds()), {k: cfg[k] for k in ("neck", "sleeves", "hem", "belt", "capelet", "book")})
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = False if "nokeys" in args else [n for n in names if n.startswith("Bust_") and not n.startswith(cj.NO_KEYS) or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")]
    print("claves:", keys)
    only = [a for a in args if a in SLOTS] or SLOTS
    built = {}
    for s, fn in (("chest", chest), ("feet", feet)):
        if s in only:
            built[s] = fn(C, body, rig, skin, keys, cfg)
            sys.stdout.flush()

    for s, ob in built.items():
        finalize_piece(s, ob, rig, skin, C, body, cfg, dense="denso" in args, sit=True)

    obs = [built[s] for s in SLOTS if s in built]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO maga_comun: %d triangulos" % tot)
    sys.stdout.flush()

    if len(only) == len(SLOTS) and seed == 0:
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if "medir" in args:
        gu.gaps(body, rig, skin, obs)
        bm.measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px, semillas)
    if "export" in args:
        export(built, seed)
        if "nomapas" not in args and seed == SHEET_SEEDS[0]:
            pg.open_sex("f")
            export_maps()


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
