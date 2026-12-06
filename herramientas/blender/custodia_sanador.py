"""The woman's Rare healer cloth set "de la Custodia" (Temple of the Seven Lamps),
with independent seed variants for chest (custodia_pecho_f) and legs (custodia_piernas_f),
and fixed gloves (custodia_guantes_f) and boots (custodia_botas_f).
On bruja_maga's, maga_comun's, cuero_ligero's, cuero_juegos's, guerrero_oso's and luchador_grulla's machinery.

    blender --background --factory-startup --python custodia_sanador.py -- [seed=N] [nokeys] [denso] [medir] [nosheet] [foto=frente|det_... ...] [px=600] [semillas=0,87,...] [bustosem=b100]
    blender --background --factory-startup --python custodia_sanador.py -- seed=N nosheet export   (once per sheet seed; k=0 also exports gloves, boots and maps)
    blender --background --factory-startup --python custodia_sanador.py -- mapas                   (maps only)
    ... -- solohoja [foto=...] [px=600] [semillas=0,87,...] [bustosem=b100] | solomedir         (on the saved kit)
    python custodia_sanador.py laminas                                                           (system Python with Pillow: gallery sheets from tiles)

Four objects: custodia_{pecho,guantes,piernas,botas}_f. What hangs (tabards, pleated skirt, lower stole, half-cape, flared sleeves)
carries `libre` for Unity Cloth. Out: salida/Armaduras/custodia_f.blend, tiles in salida/Armaduras/_tiles_custodia/,
sheets in docs/galeria/personajes/sanador_custodia/ (custodia.png, custodia_detalle.png, custodia_semillas.png).
"""
import itertools
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_custodia")
SHEET_DIR = os.path.join(GALLERY, "sanador_custodia")
TILE_BASE_PX = 420
DETAIL_PX = 1200
DETAIL_SPECS = (
    ("det_escote", 0, 0.745, 0.22, "cuerpo y gota (frente)"),
    ("det_corse", 25, 0.610, 0.24, "cintura y corselete (3/4)"),
    ("det_manga", 65, 0.540, 0.25, "bajo de manga y guante"),
    ("det_falda", 15, 0.430, 0.24, "bajo de falda y tabardo"),
)


def sheets():
    """The gallery's overview and detail sheets out of the rendered tiles (under 1600 px)."""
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
        B.save(os.path.join(SHEET_DIR, name))
        print(name, B.size)

    board("custodia.png",
          [[("frente", "La Custodia: frente"), ("34", "tres cuartos"), ("espalda", "espalda"), ("perfil", "perfil")],
           [("34izq", "tres cuartos izq."), ("34atras", "tres cuartos detrás"), ("p_guardia", "guardia"), ("p_sentada", "sentada")]],
          400, 660)
    board("custodia_detalle.png",
          [[(DETAIL_SPECS[0][0], DETAIL_SPECS[0][4]), (DETAIL_SPECS[1][0], DETAIL_SPECS[1][4])],
           [(DETAIL_SPECS[2][0], DETAIL_SPECS[2][4]), (DETAIL_SPECS[3][0], DETAIL_SPECS[3][4])]],
          DETAIL_PX, DETAIL_PX)
    board("detalle.png",
          [[("c_collar", "collar de las Siete Lámparas"), ("c_escote", "gota y cuello alto"), ("c_corse", "corselete blanco y llama")],
           [("c_tabardo", "tabardo y Siete Lámparas"), ("c_punta", "hoja de Ilmara"), ("c_espalda", "tabardo por detrás")],
           [("c_farol", "farol de latón"), ("c_libro", "devocionario con cadena"), ("c_manga", "manga suelta y cuentas")],
           [("c_falda", "falda plisada"), ("c_rodillera", "rodillera dorada"), ("c_botas", "botas blancas y puntera")]],
          520, 520)
    t = dict(pecho="Pecho", guantes="Manos", piernas="Piernas", botas="Pies")
    board("ranuras.png", [[("r_%s_%s" % (n, v), t[n] + (", detrás" if v == "e" else "")) for n in t] for v in "fe"], 360, 440)
    board("busto_y_poses.png",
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

sys.path.insert(0, HERE)
import adornos  # noqa: E402
import comun  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402
import sombrero_mago as sm  # noqa: E402

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit

RARITY, SETNAME = "Raro", "de la Custodia"
KIT = os.path.join(ap.OUT, "custodia_f.blend")
NAMES = dict(chest="pecho", arms="guantes", legs="piernas", feet="botas")
SLOTS = tuple(NAMES)

# Material slots; 0-3 follow cuero_ligero's convention (LEA, EDGE, GOLD, LEA2).
(LEA, EDGE, GOLD, LEA2, LINEN, SILK, GOLD_TRIM, GLASS, BRASS, BOOK_LEA, PAPER,
 AC_WHITE_GOLD, AC_SKY, AC_SAGE, AC_WINE, EM_WHITE_GOLD, EM_SKY, EM_SAGE, EM_WINE, CORSET_LEA,
 EM_SM_WHITE_GOLD, EM_SM_SKY, EM_SM_SAGE, EM_SM_WINE, GLOVE_SILK, LINEN_FACING) = range(26)

TRIS = dict(chest=10800, arms=7200, legs=9400, feet=4800)   # triangle budget per slot after decimation

# ------------------------------------------------------------------ named measurements & palette (metres, rad)

def _hex_srgb(h):
    """Hex '#rrggbb' -> sRGB [0..1] triple."""
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def _srgb_to_lin(col):
    """Convert sRGB triple to linear ONCE (used for gr.Cloth2K, which runs lin->sRGB once)."""
    return tuple(comun.srgb_to_linear(c) for c in col)


# Palette (sRGB): pp.pbr_mat converts sRGB->linear->sRGB once inside pp.unity_maps
PAL = dict(
    white_lea=(0.83, 0.80, 0.74),               # warm bone-white leather for corselet, gloves, boots
    white_lea2=(0.76, 0.72, 0.65),              # ivory leather for boot cuff
    edge_lea=(0.62, 0.56, 0.48),                # cream-taupe leather for straps, welt, soles
    linen=(0.86, 0.83, 0.76),                   # bone-white linen for bodice, sleeves, pleated skirt
    corset_lea=(0.86, 0.80, 0.68),              # warmer cream leather for the waist corselet (contrasts with bone linen)
    silk=(0.90, 0.87, 0.80),                    # bone-white silk for linings and yoke
    gold=(0.80, 0.64, 0.30),                    # rich gold metal
    gold_trim=(0.78, 0.62, 0.28),               # woven gold cloth trim
    brass=(0.68, 0.50, 0.24),                   # aged brass for lantern and censer
    glass=(0.96, 0.82, 0.48),                   # warm lantern/censer glow
    book=(0.48, 0.18, 0.18),                    # crimson leather prayer book cover
    paper=(0.78, 0.72, 0.58),                   # cream parchment pages
    leaf_sage=_hex_srgb("#6f8f5a"),             # Ilmara leaf sprig on white_gold tabard
    leaf_ivory=(0.94, 0.91, 0.84),              # Ilmara leaf sprig on sky/sage/wine tabards
)
ACCENT_NAMES = ("white_gold", "sky", "sage", "wine")
ACCENT_SRGB = dict(
    white_gold=(0.88, 0.85, 0.78),              # bone-white accent for base tabard & stole
    sky=_hex_srgb("#8fa8c8"),                   # sky blue accent (#8fa8c8 sRGB)
    sage=_hex_srgb("#8fae7e"),                  # sage green accent (#8fae7e sRGB)
    wine=_hex_srgb("#7a2f3a"),                  # deep wine accent (#7a2f3a sRGB)
)
ACCENT_SLOTS = dict(zip(ACCENT_NAMES, (AC_WHITE_GOLD, AC_SKY, AC_SAGE, AC_WINE)))
EMBLEM_SLOTS = dict(zip(ACCENT_NAMES, (EM_WHITE_GOLD, EM_SKY, EM_SAGE, EM_WINE)))
EMBLEM_SMALL_SLOTS = dict(zip(ACCENT_NAMES, (EM_SM_WHITE_GOLD, EM_SM_SKY, EM_SM_SAGE, EM_SM_WINE)))

# Bodice & necklines (1.70 m female VRoid body; bust peak at z=1.244, x=+-0.066)
BUST_DY_MAX = 0.095                             # m: nipple forward travel from basis to Bust_Max
COLLAR_H = 0.025                                # m over Neck bone head: high mandarin collar band
COLLAR_TRIM_W = 0.005                           # m: gold trim band along collar top
BODICE_BOT = 0.942                              # m: bodice bottom tucked inside the corselet
BODICE_EASE = 0.0054                            # m: bone-white linen ease over torso skin (>= 4 mm after decimation)
BODICE_MIN_CLEAR = 0.0054                       # m: minimum vertex/triangle clearance over skin across all bust keys
BODICE_ARM_W = 0.66                             # arm weight limit closing the bodice at the side bust/armpit
BODICE_BRIDGE_V = 0.072                         # m: under-bust bridge vertical closing so fabric hangs across crease
BODICE_CREASE_ZONE = (1.10, 1.21, 0.135)        # m (z_lo, z_hi, x_max) for under-bust crease bridge enforcement
BODICE_CREASE_FADE_Z = 0.025                    # m: smooth vertical blend at crease bridge boundaries
BODICE_CREASE_MIN = (0.0054, 0.0085)            # m: minimum under-bust crease clearance (b0 -> b100)
BODICE_CREASE_MAX = (0.0068, 0.0098)            # m: maximum under-bust crease clearance (4-10 mm target, more with bust)
BODICE_CREASE_CENTER_X = 0.042                  # m: keep center cleavage bridge un-clamped inside this |x|
BODICE_REMAP_U = 0.45                           # lateral blend u for keyhole/V bridge projection onto closed_ref
BODICE_BUST_SMOOTH = 8                          # Laplacian rounds flattening the nipple cone on front cups
BODICE_BUST_OUTWARD = 28                        # outward-only rounds bridging cups across the nipple halo
BODICE_BUST_ZONE = (1.10, 1.33, 0.148)          # m (z_min, z_max, x_max) for smoothed cup zone
CHEST_LIGHT_CAP = 0.0012                        # m: tighter chest decimation chord limit to preserve bust clearance
ARMS_LIGHT_CAP = 0.0004                         # m: tight gloves decimation cap preserving wrist/knuckle wrinkles
BODICE_WALL_CLEAR = 0.0002                     # m: minimum bodice boundary wall clearance over skin
YOKE_MIN_CLEAR = 0.0022                         # m: minimum yoke clearance over skin across all shapes
BODICE_OFF_EDGE_ROLL = 0.0026                   # m: rolled linen hem lip on off_shoulder top edge (>= 2.5 mm)
BODICE_OFF_ROLL_W = 0.0045                      # m: width of rolled hem lip on off_shoulder top edge
BODICE_OFF_ROLL_Z_MIN = 1.20                    # m: height floor distinguishing top edge from bottom hem
BODICE_CORS_FADE = 0.010                        # m: fade distance above corselet top (0 where corselet covers)
BODICE_COLLAR_RELIEF = 0.0016                   # m: mandarin collar band relief above Neck head
BODICE_CHEST_EASE = 0.0010                      # m: upper chest ease above bust
BODICE_FOLD_W = 0.0105                          # m: half-width of horizontal under-bust drag folds (wider valleys)
BODICE_FOLD_POWER = 1.0                         # smooth longitudinal taper exponent along each cloth fold
BODICE_FOLD_SMOOTH_ROUNDS = 2                   # neighbor smoothing passes on fold offset to prevent sub-triangle blotches
BODICE_DRAG_FOLDS = (
    (1.198, 0.098, 0.0022),
    (1.174, 0.104, 0.0020),
    (1.150, 0.100, 0.0017),
)                                               # (z_m, x_half_m, depth_m): 3 wide soft under-bust drag folds (>= 19 cm)
BODICE_TENSION_FOLDS = (
    ((0.078, 1.256), (0.138, 1.280), 0.0095, 0.0014),
)                                               # ((x0, z0), (x1, z1), width_m, depth_m): 1 wide bust-to-armpit tension fold/side (~6.5 cm)
BODICE_COMP_FOLDS = (
    (0.016, 0.112, 0.0110, 0.0012),
)                                               # (d_above_corset_m, x_half_m, width_m, depth_m): 1 wide soft roll above corselet
KEYHOLE = dict(z0=1.262, z1=1.356, half_w=0.024, grow_w=0.005,
               x_out=(0.072, 0.064), z_fade=(1.18, 1.39))        # teardrop keyhole between bust cups
KEYHOLE_MAX_BRIDGE_GAP = 0.004                  # m: max cleavage bridge lift off skin allowed at keyhole bottom
KEYHOLE_Z0_STEP = 0.002                         # m: height step when raising keyhole bottom onto bust top
KEYHOLE_Z0_MAX = 1.298                          # m: max raised keyhole bottom height on bust top
KEYHOLE_CLEAVAGE_DROP = 0.0                     # m: drop keyhole bottom into top of cleavage V (18 mm in pass 12 bent the bottom into two lobes and a notch over the bridge)
KEYHOLE_MIN_H = 0.064                           # m: minimum teardrop height when keyhole bottom is raised
KEYHOLE_Z1_FLAME_PAD = 0.014                    # m: minimum vertical gap below central collar flame
KEYHOLE_SKIN_BAND = 0.030                       # m: band around keyhole contour where no skin may cross bodice
KEYHOLE_SKIN_FALLOFF = 0.025                    # m: smooth falloff band outside KEYHOLE_SKIN_BAND
KEYHOLE_SKIN_PASSES = 3                         # clearance enforcement passes on final vertices
KEYHOLE_SKIN_SMOOTH = 4                         # neighbor smoothing passes on falloff push
KEYHOLE_SKIN_RAY_BACK = 0.012                   # m: ray start offset behind skin sample
KEYHOLE_SKIN_RAY_LEN = 0.045                    # m: ray length from behind skin sample onto bodice
KEYHOLE_SKIN_NDOT_MIN = 0.25                    # min normal alignment for skin-to-bodice clearance hit
KEYHOLE_SKIN_CHECK_POSES = ("T", "abajo", "guardia", "correr", "arriba", "sentada")
KEYHOLE_FACING_SHADE = 0.78                     # slightly darker shade of PAL["linen"] for turned-in facing
KEYHOLE_FACING_DEPTH = 0.0046                   # m: turned-in facing depth under keyhole rim (4-5 mm)
KEYHOLE_FACING_THICK = 0.0008                   # m: folded facing hem thickness
KEYHOLE_FACING_INSET = 0.0004                   # m: facing tuck inside inner gold rim edge
KEYHOLE_FACING_TUCK = 0.0006                    # m: inward curl of facing bottom lip under bodice
KEYHOLE_FACING_SKIN_CLEAR = 0.0006              # m: min clearance of keyhole facing over skin
VNECK = dict(z0=1.235, z1=1.424, w=0.032, grow_w=0.007, tip_r=0.006, drop_max=0.014,
             x_out=(0.072, 0.064), z_fade=(1.12, 1.43), closed_dip=1.08)   # moderate V; bridge stays closed at bust 100
OFF_TOP_Z = (1.292, 1.268)                      # m: off-shoulder top edge (front over upper bust, back)
NECK_PIPING_W = 0.0058                          # m: gold piping width on neckline and armhole edges
NECK_PIPING_T = 0.0028                          # m: gold piping thickness (>= 2.5 mm visible edge)
BODICE_RIM_STEP = 0.0032                        # m: uniform arc-length sample spacing along keyhole/collar/armhole rim
BODICE_RIM_SMOOTH = 6                           # light Taubin passes keeping designed round teardrop bottom
BODICE_RIM_PLACE_SMOOTH = 4                     # light Taubin passes in BodiceEdging.place (no flattening of curves)
BODICE_RIM_NRM_SMOOTH = 4                       # normal smoothing passes in BodiceEdging.place
BODICE_RIM_INSET = 0.0012                       # m: inner overhang of rolled piping into the opening
BODICE_RIM_IN_SINK = -0.0024                    # m: inner lip depth tucked inside opening wall
BODICE_RIM_OUT_SINK = -0.0008                   # m: outer lip depth tucked into bodice cloth
BODICE_HOLE_WALL_DEPTH = 0.0012                 # m: inner hem wall depth at keyhole/neck cut (enclosed inside gold rim)
BODICE_DESPIKE_DOT = 0.25                       # normal dot floor flagging severely creased/folded interior faces
BODICE_DESPIKE_ROUNDS = 4                       # relaxation passes for isolated spike/folded faces
BODICE_DESPIKE_SPIKE_MM = 0.0015                # m: only pull inward if an isolated spike protrudes past neighbors
KEYHOLE_SDF_N = 128                             # contour samples for smooth 2D Euclidean keyhole SDF
KEYHOLE_REFINE_PAD = 0.030                      # m: chest box padding around keyhole for closed_ref refinement
KEYHOLE_REFINE_BAND = 0.018                     # m: lateral padding around keyhole for final refinement pass
KEYHOLE_CUT_SNAP = 0.05                         # edge snap threshold for bf.slice_iso on keyhole
KEYHOLE_INNER_DROP_EPS = 0.0002                 # m: drop any residual bodice face whose centroid lies inside keyhole
KEYHOLE_WALL_DROP_MARGIN = 0.0015               # m: drop silk border wall faces inside/on keyhole rim
KEYHOLE_RIM_W = 0.0060                          # m: width of rolled gold keyhole rim centred on analytic contour
KEYHOLE_RIM_T = 0.0020                          # m: proud height of rolled gold keyhole rim
KEYHOLE_RIM_STEP = 0.0015                       # m: even arc-length sampling step along analytic teardrop
KEYHOLE_RIM_DENSE_N = 200                       # dense half-contour samples before arc-length resampling
KEYHOLE_RIM_IN_SINK = -0.0015                   # m: inner half tucked 1.5 mm down into keyhole (hides cut/wall)
KEYHOLE_RIM_OUT_SINK = -0.0006                  # m: outer half tucked into bodice surface
KEYHOLE_RIM_POS_SMOOTH = 8                      # Taubin passes along keyhole rim centerline (keeps bottom round, apex pinned)
KEYHOLE_RIM_BIN_SMOOTH = 4                      # binormal smoothing passes along keyhole rim (keeps bottom round, apex pinned)
KEYHOLE_RIM_NRM_SMOOTH = 4                      # normal smoothing passes along keyhole rim loop
KEYHOLE_RIM_APEX_IN_MAX = 0.0025                # m: max inward lip drop at sharp top teardrop apex
KEYHOLE_RIM_UPPER_TAPER_U = 0.50                # vertical fraction above which inner rim tapers toward apex (bottom stays round)

# Collar gold cord (3 mm round) + 7 flat gold flame appliques sewn onto the bodice
COLLAR_CORD_R = 0.0015                          # m: radius of 3 mm round gold cord
COLLAR_CORD_Z_OFF = -0.0020                     # m relative to Neck head: bottom edge of mandarin collar band
COLLAR_CORD_CENTER_OFF = 0.0009                 # m above bodice surface (0.9 mm proud center, 0.6 mm tucked, continuous)
COLLAR_CORD_EDGE_INSET = 0.0016                 # m inward from off_shoulder top neckline edge
COLLAR_CORD_STEP = 0.005                        # m: sample spacing along collar cord
COLLAR_CORD_SEC = 8                             # circular tube cross-section segments
COLLAR_CORD_REACH = 0.22                        # m: ray reach from neck axis onto bodice/shoulders
COLLAR_CORD_FALLBACK_R = 0.065                  # m: fallback find_nearest ring radius if a closed cord ray misses
COLLAR_CORD_RING_N = 96                         # angular samples around neck for collar bottom cord
COLLAR_CORD_SMOOTH = 8                          # gentle Taubin passes along collar cord path
COLLAR_CORD_NRM_SMOOTH = 4                      # normal smoothing passes along collar cord path
COLLAR_SMOOTH_BAND = 0.040                      # m: 4 cm pucker-free band below collar cord (zero fold depth)
COLLAR_SMOOTH_FADE = 0.015                      # m: smooth fold fade-in below the 4 cm collar band
COLLAR_SMOOTH_TOP_PAD = 0.012                   # m above collar cord included in band smoothing
COLLAR_SMOOTH_ROUNDS = 12                       # Taubin smoothing rounds in collar band (no shrinking)
COLLAR_FLAME_COUNT = 7                          # seven gold flame appliques sewn flat on bodice under cord/neckline
COLLAR_FLAME_H = 0.016                          # m: side flame applique height (1.6 cm)
COLLAR_FLAME_W = 0.010                          # m: side flame applique width (1.0 cm)
COLLAR_FLAME_CENTER_H = 0.022                   # m: central flame applique height (2.2 cm)
COLLAR_FLAME_CENTER_W = 0.014                   # m: central flame applique width (1.4 cm)
COLLAR_FLAME_THICK = 0.0015                     # m: flame applique thickness (1.5 mm)
COLLAR_FLAME_BACK_SINK = -0.0002                # m: back rim tucked 0.2 mm into bodice (no floating)
COLLAR_FLAME_RIM_H = 0.0007                     # m: outer bevel rim height over bodice
COLLAR_FLAME_BEVEL_SCALE = 0.78                 # outer bevel shoulder scale of flame outline
COLLAR_FLAME_MID_SCALE = 0.42                   # inner dome ring scale of flame outline
COLLAR_FLAME_PLATEAU_CLEAR = 0.0009             # m: min clearance of flame dome over curved bodice points
COLLAR_FLAME_RIM_FRAC = 0.55                    # min outer bevel rim height keeping bevel slope smooth (< 42 deg)
COLLAR_FLAME_RIM_SMOOTH = 4                     # cyclic smoothing passes on outer rim height along flame perimeter
COLLAR_FLAME_BEVEL_DROP = 0.00040               # m: uniform planar bevel rise from outer rim to bevel shoulder
COLLAR_FLAME_MID_DOME = 0.00030                 # m: dome rise from bevel shoulder to inner dome ring
COLLAR_FLAME_DOME = 0.00045                     # m: gentle center crown over bevel shoulder for smooth normals
COLLAR_FLAME_X_SPAN = 0.074                     # m: half-span across front bodice for keyhole/off_shoulder arc
COLLAR_FLAME_DROP_KEYHOLE = (0.020, 0.012)      # m below Neck head: (center drop, outer arc drop) for keyhole
COLLAR_FLAME_DROP_OFF = (0.019, 0.008)          # m below OFF_TOP_Z[0]: (center drop, outer arc drop) for off_shoulder
COLLAR_FLAME_V_CENTER_DROP = 0.019              # m below VNECK['z0']: central flame height on v neckline
COLLAR_FLAME_V_ZS = (1.268, 1.322, 1.374)       # m: side flame heights flanking the V-neckline
COLLAR_FLAME_V_X_PAD = (0.018, 0.020, 0.022)    # m: lateral clearance outside V-neck edge
COLLAR_FLAME_TILT = 0.16                        # rad: subtle outward fan tilt of side flames along arc
COLLAR_FLAME_V_TILT = 0.22                      # rad: tilt of side flames along V-neck edge
COLLAR_FLAME_N = 36                             # perimeter points of each flame applique
COLLAR_FLAME_TIP_POW = 0.65                     # rounded tip shaping exponent for teardrop outline
COLLAR_FLAME_TEARDROP_MAX = 0.76980036          # peak of sin(t)*|sin(t/2)| kept for reference

# Cream leather underbust-to-waist corselet (4 mm proud of bodice, 4 mm round gold cords, 3 cm flame + filigree S-curves)
CORSET = dict(bot=0.395, point=-0.032, top=0.730, dip=0.710, back=0.650,
              ease=0.0105, lift=0.0005)         # bust heights: ~4 cm below bust crease at b0 down to waist line
CORSET_PROUD = 0.0042                           # m: step height proud of bodice everywhere (> 4 mm)
CORSET_BUST_DROP = 0.042                        # m: top edge drops smoothly with bust keys to follow bust crease
CORSET_CORD_R = 0.0020                          # m: radius of 4 mm round-section gold cord on top and bottom edges
CORSET_FLAME_Z = 0.510                          # bust heights: center height of front corselet gold flame above tabard
CORSET_FLAME_H = 0.030                          # m: height of sculpted gold flame on corselet front (3.0 cm)
CORSET_FLAME_THICK = 0.0034                     # m: sculpted front flame thickness
CORSET_FILIGREE_HW = 0.0014                     # m: max half-width of thin gold filigree S-curves
CORSET_FILIGREE_T = 0.0018                      # m: raised thickness of filigree S-curves
CORSET_FILIGREE_STEPS = 28                      # samples along each filigree S-curve

# Tabards (small base: 11 cm front panel ending 6 cm below skirt hem; knee & long rare rolls)
TABARD_TOP_Z = 0.979                            # m: reference top height at sides/back tucked inside corselet bottom
TABARD_TUCK = 0.004                             # m: vertical tuck under corselet bottom edge
TABARD_WIDTH = dict(front=0.220, back=0.280)    # m: front 0.22 m wide, back 0.28 m wide (knee/long)
TABARD_SMALL_WIDTH = 0.110                      # m: narrow front panel 11 cm wide at top (small)
TABARD_SMALL_TAPER = 0.42                       # width taper toward bottom point on small tabard
TABARD_SMALL_BELOW_HEM = 0.060                  # m: small tabard ends 6 cm below mini_pleated skirt hem (mid thigh)
TABARD_SMALL_TIP_DROP = 0.050                   # m: V-point taper drop at bottom of small tabard
TABARD_TIP_DROP = 0.055                         # m: V-point taper drop at bottom (knee/long)
TABARD_THICK = 0.0028                           # m: tabard cloth thickness (>= 2.5 mm visible edge)
TABARD_HEM_BAND = 0.0010                        # m: rolled gold border step along visible tabard edges
TABARD_EASE = (-0.0022, 0.0220)                 # m: tucked under corselet at top, clearing pleated skirt below
TABARD_FLARE = 0.16                             # m/m: outward flare down the legs
TABARD_NU = 25                                  # columns across each tabard
TABARD_NV = dict(long=24, knee=18, small=20)    # rows along tabard length
TABARD_CANVAS = (0.24, 0.80)                    # m (W, H) of the 2K embroidered knee/long front tabard canvas
TABARD_SMALL_CANVAS = (0.12, 0.30)              # m (W, H) of the 2K embroidered small front tabard canvas
TABARD_SMALL_EMBLEM_R = 0.025                   # m: 5.0 cm diameter Seven Lamps emblem outer radius on small tabard

# Sleeves (detached, puff, bell, none with gold armlets) & left-wrist prayer beads
SLEEVE_DETACHED_T = 0.44                        # fraction UpperArm->LowerArm where detached sleeve begins
SLEEVE_START = 0.022                            # m past UpperArm head for full bell sleeve
SLEEVE_OFF_START = 0.048                        # m past UpperArm head when neck is off_shoulder
SLEEVE_FLARE_START = 0.015                      # m past LowerArm head where bell flare starts
SLEEVE_END_IN = 0.020                           # m short of Hand head at wrist
SLEEVE_BAND_LEN = 0.020                         # m: gold band width at top of detached sleeve
SLEEVE_BAND_LIFT = 0.0014                       # m: subtle raised ridge on top gold band
SLEEVE_CUFF_LEN = 0.042                         # m: gold cuff height at wrist
SLEEVE_BELL = (0.014, 0.052)                    # m: extra bell radius at wrist (inner floor, outer bonus)
SLEEVE_THICK = (0.0028, 0.0032)                 # m: wall thickness (arm/top, open wrist >= 2.5 mm)
SLEEVE_PUFF_THICK = 0.0028                      # m: puff sleeve shell thickness (>= 2.5 mm visible edge)
SLEEVE_TOP_TUCK = 0.0046                        # m: top sleeve edge clearance so inner shell clears arm skin
SLEEVE_CUFF_LIFT = 0.0026                       # m: raised step of gold cuff over sleeve cloth
SLEEVE_WRIST_ROLL = 0.0012                      # m: rolled lip added right at open wrist hem
SLEEVE_WRIST_ROLL_W = 0.010                     # m: longitudinal span of wrist rolled lip
SLEEVE_BELL_FOLDS = 4                           # soft vertical folds around the bell sleeve
SLEEVE_BELL_FOLD = 0.0060                       # m: bell vertical fold depth (up to 6 mm)
SLEEVE_BELL_TWIST = 0.90                        # rad: slight longitudinal twist along the bell
SLEEVE_BELL_PHASE = 0.40                        # rad: radial phase offset for bell folds
SLEEVE_BELL_OUTER_MIN = 0.35                    # inner-arm share of bell fold depth
SLEEVE_BELL_FOLD_POW = 1.25                     # crest shaping exponent for bell folds
SLEEVE_N, SLEEVE_ROWS = 36, 26                  # radial & longitudinal resolution
SLEEVE_PUFF = dict(x=(0.190, 0.196, 0.207, 0.295, 0.306, 0.314), puff=(0.022, 0.028), n=32, rows=14)
SLEEVE_OFF_PUFF = dict(x=(0.205, 0.212, 0.224, 0.312, 0.323, 0.331), band_x=(0.168, 0.210),
                       band_phi=(0.20 * math.pi, 0.85 * math.pi), band_half_w=0.012,
                       band_ease=0.0045, band_thick=0.0016, band_rows=8, band_n=18)
ARMLET_T = 0.36                                 # fraction UpperArm->LowerArm for gold armlets (sleeves=none)
ARMLET_HALF_W = 0.010                           # m: half-width of gold armlet band
ARMLET_THICK = 0.0026                           # m: radial thickness of gold armlet
BEADS_S = 0.87                                  # fraction LowerArm->Hand for left-wrist prayer beads (clears glove)
BEADS_COUNT = 7                                 # seven gold prayer beads on left wrist
BEADS_R = 0.0042                                # m: radius of each prayer bead
BEADS_CLEAR = 0.0072                            # m: ring clearance over skin (clears short glove)

# Extras (stole, half_cape over right shoulder -X)
STOLE_X = 0.070                                 # m: front centerline x of each stole tail
STOLE_W = 0.036                                 # m: width of stole band
STOLE_BOT_Z = 0.470                             # m: bottom tip height of hanging stole tails
STOLE_THICK = 0.0028                            # m: stole thickness (>= 2.5 mm visible edge)
STOLE_ROWS = 40                                 # vertical resolution of upper stole over bodice
STOLE_EASE_TOP = 0.0046                         # m: upper stole clearance over bodice/skin (no edge poke-through dots)
STOLE_MAX_GAP = 0.0068                          # m: max distance over bodice at Bust_Max (< 1 cm)
STOLE_EASE_HANG = (-0.0020, 0.0280)              # m: hanging stole tucked under corselet bottom, clearing skirt below
CAPE = dict(c=(-0.030, 0.036), t=(-0.20, -(math.pi + 0.22)), sweep=(-0.78, 0.06), r0=0.080,
            nu=49, nv=24, ease=0.0150, hem_x=(0.0, 0.30, 0.58, 0.85, 1.0),
            hem=(0.940, 0.910, 0.810, 0.720, 0.740), arm_cut_z=1.06, flare=0.052,
            t_thick=0.0028, strip_v=0.018, side_trim=0.009, arm_w_max=0.52)
CAPE_BROOCH = dict(r=0.016, h_flame=0.022, thick=0.0030)

# Corselet hangings: brass lantern / censer (left hip +X) and prayer book (right hip -X)
HANG_BOOK_T = -0.88                             # rad: right hip (-X)
HANG_LAMP_T = 0.88                              # rad: left hip (+X)
HANG_BOOK_TOP_Z = 0.928                         # m: top of hanging prayer book
HANG_BOOK_BOT_Z = 0.805                         # m: bottom reference height of prayer book
HANG_BOOK_OUT = (0.026, 0.038)                  # m: hull clearance (top, bottom) of prayer book
HANG_LAMP_TOP_Z = 0.892                         # m: top ring of hanging lantern/censer
HANG_LAMP_BOT_Z = 0.805                         # m: bottom reference height of lantern/censer
HANG_LAMP_OUT = (0.028, 0.042)                  # m: hull clearance (top, bottom) of lantern/censer
HANG_ATTACH_ABOVE_BOT = 0.006                   # m above corselet bottom edge for chain stud attachment
HANG_ATTACH_CLEAR = 0.0004                      # m: top attachment stud offset on corselet (< 3 mm)
HANG_CHAIN_TOP_OFF = 0.0012                     # m: top chain link offset on corselet (< 3 mm)
BOOK_SIZE = (0.088, 0.116, 0.026)               # m (w, h, t) of prayer book
BOOK_RING_R = 0.0042                            # m: gold top suspension ring radius on prayer book
BOOK_CHAIN_SCALE = 0.62                         # scale of short gold chain links for book and lantern
LANTERN_H, LANTERN_R = 0.082, 0.020             # m: brass lantern height and hex radius
CENSER_H, CENSER_R = 0.072, 0.018               # m: brass censer height and radius

# Gloves (fixed short white gloves with gold wrist band)
GLOVE = dict(s0=0.780, ease=0.0024, band_s=0.94, band_w=0.015)
GLOVE_WRIST_WRINKLE = (0.004, 0.013, 0.014, 0.0020)     # (dx_from_Hand_m, sigma_m, pitch_m, depth_m)
GLOVE_CUFF_WRINKLE = (-0.032, 0.013, 0.014, 0.0018)     # (dx_from_Hand_m, sigma_m, pitch_m, depth_m)
GLOVE_KNUCKLE_WRINKLE = (-0.007, 0.014, 0.013, 0.0018)  # (dx_from_knuckle_m, sigma_m, pitch_m, depth_m)
GLOVE_WRINKLE_INNER_SHARE = 0.35                        # palm/inner-wrist share of geometric wrinkle depth
GLOVE_WRINKLE_REFINE_PAD = (0.045, 0.015)               # m: (before Hand, past knuckle_x) refined for wrinkles
GLOVE_STITCH_COUNT = 3                                  # 3 raised pintuck stitch lines on back of each hand
GLOVE_STITCH_START_OFF = 0.027                          # m past Hand head (cleanly past gold flame stud)
GLOVE_STITCH_END_OFF = -0.007                           # m relative to knuckle head
GLOVE_STITCH_Y_CONVERGE = 0.62                          # wrist-end lateral convergence toward middle knuckle
GLOVE_STITCH_HW = 0.0007                                # m: half-width of each raised stitch line
GLOVE_STITCH_T = 0.0006                                 # m: raised height (0.6 mm) of each stitch line
GLOVE_STITCH_SINK = -0.0003                             # m: base edge tuck into glove surface
GLOVE_STITCH_STEPS = 14                                 # samples along each stitch line

# Legs: white pleated skirt over fitted yoke (matching bruja_maga.py body-fit rules)
BELT = dict(z=0.972, w=0.034, t=0.0086)         # m: reference waist height kept from bruja_maga.py
SKIRT_TOP = 0.961                               # m: waist pleated skirt top (tucked under corselet)
RISE_DROP = 0.035                               # m: low-rise drop onto hip bones
PANTY_TOP = 0.964                               # m: top of body's painted briefs at front
PANTY_COVER = 0.006                             # m: low yoke top above painted briefs
YOKE_TOP = 1.042                                # m: base yoke top tucked under corselet/bodice
YOKE_IN, YOKE_OUT, YOKE_LOW_OUT = -0.016, 0.042, 0.020
SKIRT_PLEATS = 16                               # crisp accordion pleats around the skirt
SKIRT_NU = 128                                  # columns around closed skirt (8 columns per pleat)
SKIRT_NV = 14                                   # vertical rows from waist to hem
SKIRT_HEM_Z = dict(mini_pleated=0.745, short_pleated=0.665)   # m: mid-thigh hems
TABARD_BOT_Z = dict(long=0.225, knee=0.500, small=SKIRT_HEM_Z["mini_pleated"] - TABARD_SMALL_BELOW_HEM)   # m: bottom point heights
SKIRT_HEM_LOW_DROP = 0.018                      # m: moderate extra drop in low rise
SKIRT_PLEAT_AMP = 0.0065                        # m: halved pleat depth at hem so skirt reads bone-white
SKIRT_PLEAT_SKEW = 0.15                         # gentle pleat wave skew avoiding dark crease valleys
SKIRT_FLARE = 0.16                              # m/m: outward flare of pleated skirt
SKIRT_THICK = 0.0028                            # m: pleated skirt thickness (>= 2.5 mm visible edge)
SKIRT_HEM_TRIM = 0.018                          # m: gold hem band width
SKIRT_HEM_WAVES = 7                             # slight hem waves around skirt circumference (6-8)
SKIRT_HEM_WAVE_AMP = 0.0060                     # m: +-6 mm skirt hem wave amplitude
SKIRT_HEM_LIFT = 0.0018                         # m: raised gold hem band step on outer skirt edge

# Seated drape & Spanish variants sheet labels
SIT_CHEST = dict(lap_clear=0.010, stole_lift=0.004, knee_r=0.026, knee_hang_clear=0.022,
                 knee_max_fwd=0.028, seat_clear=0.012, hang_clear=0.010, book_clear=0.012,
                 smooth_rounds=6, tabard_inner_clear=0.0038,
                 tabard_outer_clear=0.0038 + TABARD_THICK, tabard_settle=0.055,
                 tabard_thigh_x=0.083, tabard_thigh_bridge=0.008, tabard_nx=15, tabard_ny=48,
                 tabard_x_span=0.14, tabard_clamp=(0.0035, 0.0075))
SIT_SMALL_TABARD = dict(min_clear=0.0038, max_clear=0.0052,
                        relax_rounds=3, relax_alpha=0.50,
                        thigh_x=0.083, thigh_bridge=0.006, settle=0.055)
LABELS_ES = dict(
    neck=dict(keyhole="gota", v="V", off_shoulder="hombros"),
    sleeves=dict(detached="sueltas", puff="globo", bell="campana", none="sin"),
    tabard=dict(small="pequeño", none="sin", knee="rodilla", long="largo"),
    extra=dict(none="nada", stole="estola", half_cape="media capa"),
    hang=dict(lantern="farol", censer="incensario", book_only="libro"),
    accent=dict(white_gold="blanco y oro", sky="celeste", sage="salvia", wine="vino"),
    skirt=dict(mini_pleated="mini", short_pleated="corta"),
    rise=dict(waist="cintura", low="bajo"),
)
SHEET_LABEL = dict(h=38, ortho=4.20, size=0.120, max_w=4.00)

# Rigid / hardware part tags recorded into the vertex attribute "parte" for measure() GAP checks
PART_NAMES = (
    "none",
    "collar_plate",
    "collar_flame_0", "collar_flame_1", "collar_flame_2",
    "collar_flame_3", "collar_flame_4", "collar_flame_5", "collar_flame_6",
    "corselet",
    "corselet_flame",
    "sleeve_top_band_L", "sleeve_top_band_R",
    "armlet_L", "armlet_R",
    "cape_brooch",
    "book", "book_chain", "book_attach",
    "lantern", "lantern_chain", "lantern_attach",
    "censer", "censer_chain", "censer_attach",
    "gloves_band_L", "gloves_band_R",
    "glove_flame_L", "glove_flame_R",
    "boot_knee_guard_L", "boot_knee_guard_R",
    "knee_flame_L", "knee_flame_R",
    "boot_toe_cap_L", "boot_toe_cap_R",
    "bodice",
    "bodice_rim",
    "sleeves",
    "tabard",
    "skirt",
    "yoke",
    "stole",
    "cape",
)
PART_ID = {n: i for i, n in enumerate(PART_NAMES)}
PEN_DEPTH = 0.0015                              # m: penetration threshold (1.5 mm under skin) for medir

# Boots (fixed white leather knee boots with gold knee guard, flame, gold toe cap, witch heel)
BOOT = dict(z0=0.150, z1=0.480, cuff=0.422, heel=-0.0230, back=0.050, arch=-0.0020)
KNEE_GUARD = dict(z0=0.438, z1=0.530, tip=0.012, span=0.72, ease=0.0036, ridge=0.0035, thick=0.0024, flame_h=0.024)

# ------------------------------------------------------------------ seed configuration & independent combos

BASE_CHEST = dict(neck="keyhole", sleeves="detached", tabard="small", extra="none", hang="lantern", accent="white_gold")
BASE_LEGS = dict(skirt="mini_pleated", rise="waist")
BASE = dict(BASE_CHEST, **BASE_LEGS)
F_BASE_CHEST = ("keyhole", "detached", 0, "none", "lantern", "white_gold")
F_BASE_LEGS = ("mini_pleated", "waist")

NECKS = ("keyhole", "v", "off_shoulder")
SLEEVES = ("detached", "puff", "bell", "none")
TABARDS = ("small", "none", "knee", "long")
TABARD_ROLLS = ("small",) * 24 + ("none",) * 24 + ("knee", "long")   # knee and long ~1 seed in 50 each
EXTRAS = ("none", "stole", "half_cape")
HANGS = ("lantern", "censer", "book_only")
ACCENTS = ACCENT_NAMES

SKIRTS = ("mini_pleated", "short_pleated")
RISES = ("waist", "low")

# 8 combined target looks (chest | legs); seed 0 must be first
SHEET_TARGETS = (
    (dict(neck="keyhole", sleeves="detached", tabard="small", extra="none", hang="lantern", accent="white_gold"),
     dict(skirt="mini_pleated", rise="waist")),
    (dict(neck="v", sleeves="puff", tabard="none", extra="stole", hang="censer", accent="sky"),
     dict(skirt="mini_pleated", rise="low")),
    (dict(neck="off_shoulder", sleeves="bell", tabard="small", extra="half_cape", hang="book_only", accent="sage"),
     dict(skirt="mini_pleated", rise="waist")),
    (dict(neck="keyhole", sleeves="none", tabard="none", extra="stole", hang="lantern", accent="wine"),
     dict(skirt="mini_pleated", rise="low")),
    (dict(neck="v", sleeves="detached", tabard="knee", extra="half_cape", hang="censer", accent="wine"),
     dict(skirt="short_pleated", rise="low")),
    (dict(neck="off_shoulder", sleeves="puff", tabard="long", extra="none", hang="book_only", accent="sky"),
     dict(skirt="short_pleated", rise="waist")),
    (dict(neck="v", sleeves="bell", tabard="small", extra="stole", hang="lantern", accent="sage"),
     dict(skirt="short_pleated", rise="low")),
    (dict(neck="off_shoulder", sleeves="none", tabard="none", extra="none", hang="censer", accent="white_gold"),
     dict(skirt="short_pleated", rise="waist")),
)

_ORDER = {}


def _combos_chest():
    """All valid chest combinations weighted by TABARD_ROLLS (3 x 4 x 50 x 3 x 3 x 4 = 21600)."""
    return list(itertools.product(NECKS, SLEEVES, range(len(TABARD_ROLLS)), EXTRAS, HANGS, ACCENTS))


def _combos_legs():
    """All valid legs combinations (2 x 2 = 4)."""
    return list(itertools.product(SKIRTS, RISES))


def _order(combos, base):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and allc[0] == base
        n_rest = len(allc) - 1
        step, off = (5625, 17) if n_rest == 21599 else (1, 0)
        assert math.gcd(step, n_rest) == 1
        o = [base] + [allc[1 + ((k * step + off) % n_rest)] for k in range(n_rest)]
        assert len(o) == len(allc) and len(set(o)) == len(o)
        _ORDER[key] = o
    return _ORDER[key]


def seeds(slot=None):
    """How many variants each independent piece has (chest=21600, legs=4)."""
    if slot == "chest":
        return len(_order(_combos_chest, F_BASE_CHEST))
    if slot == "legs":
        return len(_order(_combos_legs, F_BASE_LEGS))
    return len(_order(_combos_chest, F_BASE_CHEST)), len(_order(_combos_legs, F_BASE_LEGS))


def variant_chest(seed=0):
    """Chest variant parameter dict for `seed` (seed 0 = approved base; seed % 21600)."""
    o = _order(_combos_chest, F_BASE_CHEST)
    idx = seed % len(o)
    neck, slv, tab_slot, extra, hang_, accent = o[idx]
    return dict(BASE_CHEST, neck=neck, sleeves=slv, tabard=TABARD_ROLLS[tab_slot], extra=extra, hang=hang_, accent=accent, seed=idx)


def variant_legs(seed=0):
    """Legs variant parameter dict for `seed` (seed 0 = approved base; seed % 4)."""
    o = _order(_combos_legs, F_BASE_LEGS)
    idx = seed % len(o)
    skirt, rise = o[idx]
    return dict(BASE_LEGS, skirt=skirt, rise=rise, seed=idx)


def variant(seed=0):
    """Combined chest + legs variant parameter dict for `seed`."""
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(c, **l, seed=seed, seed_chest=c["seed"], seed_legs=l["seed"])


def _matches_target(cfg, want):
    return all(cfg[k] == v for k, v in want.items())


def _legs_closeness(cfg_l, want_l):
    return (2 if cfg_l["skirt"] == want_l["skirt"] else 0) + (1 if cfg_l["rise"] == want_l["rise"] else 0)


def _find_sheet_seeds():
    """Search the real variant_chest and variant_legs tables for the first seed matching each target."""
    n_chest, n_legs = seeds()
    search_limit = max(n_chest * n_legs, n_chest)
    found = []
    notes = []
    for idx_t, (want_c, want_l) in enumerate(SHEET_TARGETS):
        exact = None
        best = None
        best_score = -1
        for sd in range(search_limit):
            cfg_c = variant_chest(sd)
            if not _matches_target(cfg_c, want_c):
                continue
            cfg_l = variant_legs(sd)
            if _matches_target(cfg_l, want_l):
                exact = sd
                break
            sc = _legs_closeness(cfg_l, want_l)
            if sc > best_score:
                best_score = sc
                best = sd
        if exact is not None:
            found.append(exact)
        else:
            assert best is not None, (idx_t, want_c, want_l)
            found.append(best)
            got_l = variant_legs(best)
            notes.append(
                "AVISO SHEET_SEEDS[%d]: imposible coincidir pecho+piernas (chest %d divisible por legs %d); "
                "usado seed=%d (%s/%s en lugar de %s/%s)"
                % (idx_t, n_chest, n_legs, best, got_l["skirt"], got_l["rise"], want_l["skirt"], want_l["rise"])
            )
    return tuple(found), tuple(notes)


SHEET_SEEDS, SHEET_SEED_NOTES = _find_sheet_seeds()


def default_sheet_seeds():
    """8 seeds for the variants sheet built by searching the real chest & legs seed tables."""
    return list(SHEET_SEEDS)


# ------------------------------------------------------------------ 2K materials & Seven Lamps embroidery

def circle(cv, x, y, r, w, col):
    P = [(x + r * math.cos(a), y + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 49)]
    for k in range(0, 48, 8):
        cv.leaf(P[k:k + 9], lambda t: w, col)


def draw_flame_2d(cv, cx, cy, h, ang, col):
    """Teardrop flame drawn on Cloth2K centred around (cx, cy), rotated by ang (0 = pointing +Y)."""
    ca, sa = math.cos(ang), math.sin(ang)
    pts_loc = [(0.0, -0.40 * h), (0.0, 0.60 * h)]
    pts = [(cx + u * ca - v * sa, cy + u * sa + v * ca) for u, v in pts_loc]
    hw = h * 0.24
    cv.leaf(pts, lambda t: hw * math.sin(math.pi * min(1.0, 0.12 + 0.88 * t)) * (1.0 - 0.55 * t ** 1.4) + 1e-4, col)


def draw_sprig_2d(cv, cx, cy, s, flip, col):
    """Ilmara leaf sprig drawn on Cloth2K (mirrors boceto_comun_mago_sanador.sprig)."""
    stem = [(cx, cy - 0.45 * s), (cx + flip * 0.18 * s, cy), (cx + flip * 0.06 * s, cy + 0.50 * s)]
    cv.leaf(stem, lambda t: 0.0009, col)
    for k in range(3):
        yy = cy - 0.25 * s + k * 0.26 * s
        bx = cx + flip * (0.14 - 0.03 * k) * s
        for side_ang, sc in ((-0.55, 0.36), (2.65, 0.32)):
            ang = side_ang if flip > 0 else math.pi - side_ang
            L = s * sc
            p1 = (bx + L * math.cos(ang), yy + L * math.sin(ang))
            cv.leaf([(bx, yy), p1], lambda t, L=L: L * 0.22 * math.sin(math.pi * t) + 1e-4, col)


LINEN_REP = 9.0          # weave repeats per metre (was 4.8: threads as thick as felt on white)
LINEN_NOR = 1.1          # weave relief (was 2.0)
LINEN_MIX = 0.28         # share of the photo albedo over the flat colour (was 0.45: blotches on white)
LINEN_GRAIN = 2.4        # fine grain noise (was 3.8)
LINEN_ROUGH = (0.55, 0.86)
LINEN_SHEEN = 0.32       # cloth sheen so folds catch light (was 0.20)

GLOVE_SILK_REP = 14.0    # fine crepe_satin weave repeats per metre on gloves
GLOVE_SILK_NOR = 1.15    # readable normal relief on crepe_satin gloves
GLOVE_SILK_MIX = 0.32    # albedo mix making weave readable at 1200 px
GLOVE_SILK_GRAIN = 2.0   # subtle grain noise on white silk
GLOVE_SILK_ROUGH = (0.54, 0.78)
GLOVE_SILK_SHEEN = 0.50
GLOVE_SILK_SPECULAR = 0.25
GLOVE_SILK_COAT = 0.0

WHITE_LEA_REP = 6.0      # finer brown_leather tiling on boots & white leather (~2x of 3.0)
WHITE_LEA_NOR = 0.6      # low normal relief so white leather reads smooth
WHITE_LEA_MIX = 0.20     # low albedo mix preventing grey blotches on white leather
WHITE_LEA_GRAIN = 2.4    # soft grain contrast on white leather
WHITE_LEA_ROUGH = (0.46, 0.74)


def mats(_set=None):
    p = PAL
    L_book = dict(adornos.LEATHER, **cl.GRAIN)
    L_white = dict(adornos.LEATHER, rep=WHITE_LEA_REP, nor=WHITE_LEA_NOR, mix=WHITE_LEA_MIX,
                   grain=WHITE_LEA_GRAIN, rough=WHITE_LEA_ROUGH)
    pre = "custodia_"
    lea_white = lambda n, col, **kw: pp.pbr_mat(pre + n, dict(L_white, col=col, **kw))      # noqa: E731
    lea_book = lambda n, col, **kw: pp.pbr_mat(pre + n, dict(L_book, col=col, **kw))        # noqa: E731
    cloth = lambda n, col, fab, sheen=0.25: pp.pbr_mat(pre + n, dict(at.DECOR_BORDE, col=col, emit=0.0, **fab), sheen=sheen)      # noqa: E731
    # author 2026-12-06: the coarse weave read as felt, «parece pegatina»: finer weave, softer relief, some sheen
    linen_cfg = dict(src="rough_linen", rep=LINEN_REP, nor=LINEN_NOR, mix=LINEN_MIX, grain=LINEN_GRAIN, rough=LINEN_ROUGH)
    satin_cfg = dict(src="crepe_satin", rep=5.0, nor=1.8, mix=0.40, grain=3.5, rough=(0.46, 0.78))
    glove_silk_cfg = dict(src="crepe_satin", rep=GLOVE_SILK_REP, nor=GLOVE_SILK_NOR, mix=GLOVE_SILK_MIX,
                          grain=GLOVE_SILK_GRAIN, rough=GLOVE_SILK_ROUGH)
    gold_cloth_cfg = dict(src="rough_linen", rep=5.5, nor=1.8, mix=0.45, grain=3.5, rough=(0.38, 0.68))

    gold = pp.pbr_mat(pre + "oro", dict(pp.SOFT["acero_borde"], col=p["gold"], grain=3.0, mix=0.40, nor=1.2, rough=(0.22, 0.48), emit=0.16))
    brass = pp.pbr_mat(pre + "laton", dict(pp.SOFT["acero_borde"], col=p["brass"], grain=3.2, mix=0.42, nor=1.3, rough=(0.26, 0.56), emit=0.12))
    glass = pp.pbr_mat(pre + "cristal", dict(pp.SOFT["acero_borde"], col=p["glass"], metal=0.0, rough=(0.06, 0.24), emit=0.55))
    linen = cloth("lino", p["linen"], linen_cfg, LINEN_SHEEN)
    linen_facing = cloth("lino_vista", tuple(KEYHOLE_FACING_SHADE * c for c in p["linen"]), linen_cfg, LINEN_SHEEN)
    silk = cloth("seda", p["silk"], satin_cfg, 0.32)
    glove_silk = cloth("guante", p["silk"], glove_silk_cfg, GLOVE_SILK_SHEEN)
    bsdf_g = next(n for n in glove_silk.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    for s_in in ("Specular IOR Level", "Specular"):
        if s_in in bsdf_g.inputs:
            bsdf_g.inputs[s_in].default_value = GLOVE_SILK_SPECULAR
    for c_in in ("Coat Weight", "Clearcoat"):
        if c_in in bsdf_g.inputs:
            bsdf_g.inputs[c_in].default_value = GLOVE_SILK_COAT
    gold_trim = cloth("ribete_oro", p["gold_trim"], gold_cloth_cfg, 0.35)
    corset_lea = cloth("corselete", p["corset_lea"], dict(src="brown_leather", rep=6.0, nor=0.9, mix=0.22, grain=2.4, rough=(0.46, 0.72)), 0.08)
    book_lea = lea_book("libro", p["book"], nor=1.8)
    paper = cloth("papel", p["paper"], dict(src="rough_linen", rep=8.0, nor=1.0, mix=0.45, grain=3.5, rough=(0.72, 0.96)), 0.0)

    accents = []
    for name in ACCENT_NAMES:
        m = cloth("acento_" + name, ACCENT_SRGB[name], linen_cfg, 0.22)
        accents.append(m)

    for m in [linen, linen_facing, silk, gold_trim, glove_silk] + accents:
        adornos.wrinkle(m)

    # 2K embroidered front tabards (Seven Lamps + Ilmara leaf sprig + inner gold pinstripe)
    gold_lin = _srgb_to_lin(p["gold_trim"])
    gold_d_lin = _srgb_to_lin(tuple(0.75 * c for c in p["gold_trim"]))
    emblems = []
    w_cv, h_cv = TABARD_CANVAS
    for name, ac_mat in zip(ACCENT_NAMES, accents):
        out = {k: os.path.join(pp.MAPS, "%semblema_%s_%s.png" % (pre, name, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = gr.Cloth2K(gr.maps_of(ac_mat), 4.8, w_cv, h_cv)
            leaf_lin = _srgb_to_lin(p["leaf_sage"] if name == "white_gold" else p["leaf_ivory"])
            # Inner gold pinstripes & dashed stitching along the sides
            for x in (0.020, w_cv - 0.020):
                cv.leaf([(x, 0.04), (x, h_cv - 0.02)], lambda t: 0.0011, gold_lin)
            for s in (-1, 1):
                x = w_cv / 2 + s * (w_cv / 2 - 0.028)
                for k in range(34):
                    y0 = 0.06 + k * 0.020
                    cv.leaf([(x, y0), (x, y0 + 0.010)], lambda t: 0.0006, gold_d_lin)
            # Seven Lamps emblem (upper-middle of front tabard)
            cx, cy = w_cv / 2, h_cv - 0.155
            circle(cv, cx, cy, 0.040, 0.0017, gold_lin)
            circle(cv, cx, cy, 0.045, 0.0006, gold_d_lin)
            draw_flame_2d(cv, cx, cy - 0.001, 0.030, 0.0, gold_lin)
            for i in range(7):
                a = math.pi / 2 + i * 2 * math.pi / 7
                fx, fy = cx + math.cos(a) * 0.027, cy + math.sin(a) * 0.027
                draw_flame_2d(cv, fx, fy, 0.0115, a - math.pi / 2, gold_lin)
            # Ilmara leaf sprig near the bottom point
            draw_sprig_2d(cv, w_cv / 2 - 0.016, 0.125, 0.060, 1, leaf_lin)
            draw_sprig_2d(cv, w_cv / 2 + 0.016, 0.125, 0.060, -1, leaf_lin)
            cv.save(out)
        em_mat = pp.pbr_mat(pre + "emblema_" + name, dict(maps=out, rep=1.0, nor=1.6, metal=0.0, emit=0.0, col=ACCENT_SRGB[name]), sheen=0.22)
        emblems.append(em_mat)

    # 2K embroidered small front tabards (5 cm Seven Lamps + Ilmara leaf sprig at the point)
    small_emblems = []
    ws_cv, hs_cv = TABARD_SMALL_CANVAS
    for name, ac_mat in zip(ACCENT_NAMES, accents):
        out = {k: os.path.join(pp.MAPS, "%semblema_chico_%s_%s.png" % (pre, name, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = gr.Cloth2K(gr.maps_of(ac_mat), 4.8, ws_cv, hs_cv)
            leaf_lin = _srgb_to_lin(p["leaf_sage"] if name == "white_gold" else p["leaf_ivory"])
            # 5 cm Seven Lamps emblem centered in upper-middle of small panel
            cx, cy = ws_cv / 2, 0.170
            r_out = TABARD_SMALL_EMBLEM_R
            r_in = 0.022
            circle(cv, cx, cy, r_in, 0.0012, gold_lin)
            circle(cv, cx, cy, r_out, 0.0005, gold_d_lin)
            draw_flame_2d(cv, cx, cy - 0.0005, 0.017, 0.0, gold_lin)
            for i in range(7):
                a = math.pi / 2 + i * 2 * math.pi / 7
                fx, fy = cx + math.cos(a) * 0.015, cy + math.sin(a) * 0.015
                draw_flame_2d(cv, fx, fy, 0.0065, a - math.pi / 2, gold_lin)
            # Ilmara leaf sprig at the bottom point
            draw_sprig_2d(cv, ws_cv / 2 - 0.009, 0.068, 0.036, 1, leaf_lin)
            draw_sprig_2d(cv, ws_cv / 2 + 0.009, 0.068, 0.036, -1, leaf_lin)
            cv.save(out)
        em_sm_mat = pp.pbr_mat(pre + "emblema_chico_" + name, dict(maps=out, rep=1.0, nor=1.6, metal=0.0, emit=0.0, col=ACCENT_SRGB[name]), sheen=0.22)
        small_emblems.append(em_sm_mat)

    return ([lea_white("cuero", p["white_lea"]), lea_white("cuero_borde", p["edge_lea"]), gold, lea_white("cuero2", p["white_lea2"]),
             linen, silk, gold_trim, glass, brass, book_lea, paper] + accents + emblems + [corset_lea] + small_emblems + [glove_silk, linen_facing])


# ------------------------------------------------------------------ small solids & helpers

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


def frame_at(n, up=(0, 0, 1.0)):
    z = unit(np.array(n, float))
    x = unit(np.cross(np.array(up, float), z))
    return np.stack([x, np.cross(z, x), z], 1)


def flame_solid(h, thick=0.0028, mat=GOLD, w=None):
    """3D teardrop flame pointing along local +y (sharp tip at +0.55*h, round base at -0.45*h)."""
    w = (0.625 * h) if w is None else w
    n = 20
    ts = np.linspace(0, 2 * math.pi, n, endpoint=False)
    xscale = (0.5 * w) / 0.76980036
    outline = np.array([(xscale * math.sin(t) * abs(math.sin(0.5 * t)),
                         h * (0.05 + 0.50 * math.cos(t))) for t in ts])
    return stack([(-thick * 0.25, outline * 0.78), (0.0, outline * 0.96), (thick * 0.55, outline * 0.72), (thick, outline * 0.22)], mat)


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


def gr_outward(F, V, N):
    """Each face turned to its vertices' normals (N must be per-vertex shape (len(V), 3))."""
    return [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ N[list(q)].sum(0) >= 0 else q[::-1], m) for q, m in F]


def pose_v(V, W, M):
    A = np.einsum("ng,gij->nij", W / W.sum(1)[:, None], M)
    return np.einsum("nij,nj->ni", A, np.hstack([V, np.ones((len(V), 1))]))[:, :3]


def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    cj.mats = mats
    ob = cj.piece("custodia_%s_f" % NAMES[slot], "grulla", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, "Tela", "Ligera"
    if cfg is not None and slot in ("chest", "legs"):
        ob["semilla"], ob["variantes"] = cfg.get("seed", 0), seeds(slot)
    uv = np.full((len(ob.data.vertices), 3), -9.0)
    own = np.zeros(len(ob.data.vertices))
    colg = np.zeros(len(ob.data.vertices))
    part = np.zeros(len(ob.data.vertices))
    off = 0
    for L in layers:
        n_l = L.cl.n + len(L.bidx)
        pt = getattr(L, "part_tag", None)
        if pt:
            part[off:off + n_l] = PART_ID[pt]
        off += n_l
    for D in [D for D in decos if D.v]:
        u = getattr(D, "uv", None)
        if u is not None and len(u) == len(D.v) and len(u[0]) == 3:
            uv[off:off + len(D.v)] = u
        for a, b, tag in getattr(D, "colgante_ranges", ()):
            colg[off + a:off + b] = tag
        pt = getattr(D, "part_tag", None)
        if pt:
            part[off:off + len(D.v)] = PART_ID[pt]
        for a, b, ptag in getattr(D, "part_ranges", ()):
            part[off + a:off + b] = PART_ID[ptag]
        for vi, ptag in getattr(D, "part_map", {}).items():
            part[off + vi] = PART_ID[ptag]
        own[off:off + len(D.v)] = 1.0
        off += len(D.v)
    ob.data.attributes.new("uv_propia", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", uv.ravel())
    ob.data.attributes.new("propio", "FLOAT", "POINT").data.foreach_set("value", own)
    ob.data.attributes.new("colgante", "FLOAT", "POINT").data.foreach_set("value", colg)
    ob.data.attributes.new("parte", "FLOAT", "POINT").data.foreach_set("value", part)
    gr.own_uv(ob)
    return ob


# ------------------------------------------------------------------ chest: bodice, necklines, collar, corselet, tabards, sleeves, hangings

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


def v_tip_zc(z0, z1, w_top, tip_r=VNECK["tip_r"]):
    """Circle center height offset above z0 tangent to straight V sides."""
    k = w_top / (z1 - z0)
    return tip_r * math.sqrt(1.0 + k * k) / k, k


def v_half_width(z, z0, z1, w_top, tip_r=VNECK["tip_r"]):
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


def enforce_skin_clear(G, tris, bvh_skin, min_clear, passes=2, skin_tris=None, skin_vnormals=None, skin_pts=None, vnormals_ref=None):
    """Push vertices and triangle centroids outward so every surface point clears `bvh_skin` by >= `min_clear`."""
    T = np.asarray(tris)
    use_vn = skin_tris is not None and skin_vnormals is not None

    def _clear_step(pt, ref_n=None):
        loc, ns, fi, d = bvh_skin.find_nearest(Vector(pt))
        if loc is None or d >= 0.045:
            return None
        loc_a = np.array(loc)
        if use_vn:
            tri_s = skin_tris[fi]
            if skin_pts is not None:
                bary_s = bf.bary_of(skin_pts, tri_s, loc_a)
                push_dir = unit((skin_vnormals[tri_s] * bary_s[:, None]).sum(0))
            else:
                push_dir = unit(skin_vnormals[tri_s].sum(0))
        else:
            push_dir = unit(np.array(ns))
        if ref_n is not None and float(push_dir @ ref_n) < 0.05:
            return None
        sd = float((pt - loc_a) @ push_dir)
        return push_dir * (min_clear - sd) if sd < min_clear else None

    for _ in range(passes):
        for k, p in enumerate(G):
            rn = vnormals_ref[k] if vnormals_ref is not None else None
            dv = _clear_step(p, rn)
            if dv is not None:
                G[k] += dv
        C_tri = G[T].mean(1)
        push = np.zeros_like(G)
        best = np.zeros(len(G))
        for ti, c in enumerate(C_tri):
            rn = unit(vnormals_ref[T[ti]].sum(0)) if vnormals_ref is not None else None
            dv = _clear_step(c, rn)
            if dv is not None:
                mag = float(np.linalg.norm(dv))
                for vi in T[ti]:
                    if mag > best[vi]:
                        best[vi] = mag
                        push[vi] = dv
        G += push


def clamp_wall_clear(wall, bvh_skin, skin_tris, skin_vnormals, min_clear, g_bidx=None):
    """Keep boundary hem wall vertices outside skin by >= min_clear, tethered under g_bidx."""
    for bi, p in enumerate(wall):
        loc, ns, fi, d = bvh_skin.find_nearest(Vector(p), 0.03)
        if loc is None:
            continue
        loc_a = np.array(loc)
        nv_a = unit(skin_vnormals[skin_tris[fi]].sum(0))
        sd = float((p - loc_a) @ nv_a)
        if sd < min_clear:
            if g_bidx is not None:
                g = g_bidx[bi]
                sd_g = float((g - loc_a) @ nv_a)
                if sd_g > sd + 1e-6:
                    t = min(1.0, max(0.0, (min_clear - sd) / (sd_g - sd)))
                    wall[bi] = p + t * (g - p)
                else:
                    wall[bi] = g
            else:
                wall[bi] = loc_a + nv_a * min_clear


def _despike_creases(G, cl_, min_dot=BODICE_DESPIKE_DOT, rounds=BODICE_DESPIKE_ROUNDS):
    """Relax only interior vertices on severely creased or degenerate triangles without denting convex bust surfaces."""
    T = cl_.T
    if not hasattr(cl_, "_int_pairs"):
        edge_faces = {}
        for fi, (a, b, c) in enumerate(T):
            for e in ((a, b), (b, c), (c, a)):
                edge_faces.setdefault((min(e), max(e)), []).append(fi)
        cl_._int_pairs = np.array([v for v in edge_faces.values() if len(v) == 2], int)
    pairs = cl_._int_pairs
    if not len(pairs):
        return False
    moved = False
    for _ in range(rounds):
        fn = np.cross(G[T[:, 1]] - G[T[:, 0]], G[T[:, 2]] - G[T[:, 0]])
        area2 = np.linalg.norm(fn, axis=1)
        fn = fn / np.maximum(area2, 1e-15)[:, None]
        bad = (fn[pairs[:, 0]] * fn[pairs[:, 1]]).sum(1) < min_dot
        bad |= (area2[pairs[:, 0]] < 1e-11) | (area2[pairs[:, 1]] < 1e-11)
        if not bad.any():
            break
        mask = np.zeros(cl_.n, bool)
        mask[T[pairs[bad].ravel()].ravel()] = True
        mask &= ~cl_.border
        if not mask.any():
            break
        Nc = bf.vnormals(G, T)
        mean = np.stack([np.bincount(cl_.ei, G[cl_.ej, c], cl_.n) for c in range(3)], 1) / cl_.deg[:, None]
        delta = mean - G
        dn = (delta * Nc).sum(1)
        delta_tan = delta - dn[:, None] * Nc
        # Lift inward dents outward, pull back only sharp outward spikes (> BODICE_DESPIKE_SPIKE_MM), never dent convex curves
        dn_fix = np.where(dn > 0.0, 0.60 * dn, np.where(dn < -BODICE_DESPIKE_SPIKE_MM, 0.50 * (dn + BODICE_DESPIKE_SPIKE_MM), 0.0))
        G[mask] += 0.50 * delta_tan[mask] + dn_fix[mask, None] * Nc[mask]
        moved = True
    return moved


class BodiceLayer(cj.Even):
    """Bodice layer keeping keyhole/V openings open, bridging under-bust, adding soft cloth folds, and clearing skin."""

    def __init__(self, *args, neck="keyhole", hipf=0.0, closed_ref=None, fold_fn=None, z_cord_ref=None, **kwargs):
        self.neck = neck
        self.hipf = hipf
        self.closed_ref = closed_ref
        self.fold_fn = fold_fn
        self.z_cord_ref = z_cord_ref
        self.fold_off = None
        self.top_roll = None
        super().__init__(*args, **kwargs)

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        prev_bv = bf.BRIDGE_V
        bf.BRIDGE_V = BODICE_BRIDGE_V
        try:
            G, wall = super().shape(P, NP)
        finally:
            bf.BRIDGE_V = prev_bv
        if already:
            return G, wall
        G_prev = G
        G = G.copy()
        bust_u = bust_fraction(self.skin, P)
        G_ref = self.closed_ref.shape(P, NP)[0] if self.closed_ref is not None else None
        if P is not self.skin.P0 and G_ref is not None and self.neck in ("v", "keyhole"):
            G0 = G if self.base is None else self.base[0]
            x0, y0, z0 = G0[:, 0], G0[:, 1], G0[:, 2]
            if self.neck == "v":
                V_ = VNECK
                x_out = lerp(V_["x_out"][0], V_["x_out"][1], sst(1.28, 1.39, z0))
                z0_b, z1 = V_["z0"], V_["z1"]
                z0_t = z0_b - V_["drop_max"] * bust_u
                w_top = V_["w"] + V_["grow_w"] * bust_u
                hw0 = np.where(z0 > z0_b, v_half_width(z0, z0_b, z1, V_["w"], V_["tip_r"]), 0.0)
                u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.016), 0.0, 1.0)
                z_above = np.where(z0 <= z1, lerp(z0_t, z1, (z0 - z0_b) / (z1 - z0_b)), z0)
                z_below = z0 + (z0_t - z0_b) * sst(V_["z_fade"][0], z0_b, z0)
                z_edge = np.where(z0 >= z0_b, z_above, z_below)
                z_t = lerp(z_edge, G[:, 2], sst(0.0, BODICE_REMAP_U, u))
                x_edge = np.where(z_t > z0_t, v_half_width(z_t, z0_t, z1, w_top, V_["tip_r"]), 0.0)
                x_out_b = np.maximum(x_out, x_edge + 0.018)
                x_mon = lerp(x_edge, x_out_b, u)
                ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.15, BODICE_REMAP_U, u))
                x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)
                w_front = (sst(0.02, -0.02, y0 + self.hipf)
                           * sst(V_["z_fade"][0], z0_b - 0.02, z0)
                           * (1.0 - sst(z1, V_["z_fade"][1], z0))
                           * (1.0 - sst(0.70, 1.0, u)))
            else:
                K_ = KEYHOLE
                x_out = lerp(K_["x_out"][0], K_["x_out"][1], sst(1.26, 1.36, z0))
                z0_k, z1_k = K_["z0"], K_["z1"]
                hw0 = np.where((z0 >= z0_k) & (z0 <= z1_k), keyhole_half_width(z0, z0_k, z1_k, K_["half_w"]), 0.0)
                u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.016), 0.0, 1.0)
                z_t = lerp(z0, G[:, 2], sst(0.0, BODICE_REMAP_U, u))
                x_edge = np.where((z_t >= z0_k) & (z_t <= z1_k),
                                  keyhole_half_width(z_t, z0_k, z1_k, K_["half_w"] + K_["grow_w"] * bust_u), 0.0)
                x_out_b = np.maximum(x_out, x_edge + 0.018)
                x_mon = lerp(x_edge, x_out_b, u)
                ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.15, BODICE_REMAP_U, u))
                x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)
                w_front = (sst(0.02, -0.02, y0 + self.hipf)
                           * sst(K_["z_fade"][0], z0_k - 0.02, z0)
                           * (1.0 - sst(z1_k + 0.01, K_["z_fade"][1], z0))
                           * (1.0 - sst(0.70, 1.0, u)))
            ix = np.where(w_front > 1e-3)[0]
            if len(ix):
                bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G_ref], [tuple(t) for t in self.closed_ref.cl.T])
                for i in ix:
                    hit = bvh_ref.ray_cast(Vector((float(x_t[i]), -0.50, float(z_t[i]))), Vector((0.0, 1.0, 0.0)), 0.80)
                    if hit[0] is not None:
                        tgt = np.array(hit[0])
                    else:
                        loc, _, _, _ = bvh_ref.find_nearest(Vector((float(x_t[i]), float(G[i, 1]), float(z_t[i]))))
                        tgt = np.array(loc)
                    G[i] += w_front[i] * (tgt - G[i])

        # Smooth front bust cups over nipples and guarantee >= BODICE_MIN_CLEAR over skin in every bust key
        cl_ = self.cl
        z_lo, z_hi, x_hi = BODICE_BUST_ZONE
        in_bust = (~cl_.border) & (G[:, 1] + self.hipf < -0.02) & (G[:, 2] > z_lo) & (G[:, 2] < z_hi) & (np.abs(G[:, 0]) < x_hi)
        if in_bust.any():
            for _ in range(BODICE_BUST_SMOOTH):
                mean = np.stack([np.bincount(cl_.ei, G[cl_.ej, c], cl_.n) for c in range(3)], 1) / cl_.deg[:, None]
                G[in_bust] += 0.50 * (mean[in_bust] - G[in_bust])
        torso_mask = (self.skin.warm[self.skin.T] < 0.72).any(1) & (self.skin.wleg[self.skin.T] < 0.72).any(1)
        skin_tris_b = self.skin.T[torso_mask] if torso_mask.any() else self.skin.T
        bvh_skin = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin_tris_b])
        N_skin = bf.vnormals(P, self.skin.T)
        enforce_skin_clear(G, cl_.T, bvh_skin, BODICE_MIN_CLEAR, passes=2,
                           skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, cl_.T))
        if in_bust.any():
            for _ in range(BODICE_BUST_OUTWARD):
                Nc = bf.vnormals(G, cl_.T)
                mean = np.stack([np.bincount(cl_.ei, G[cl_.ej, c], cl_.n) for c in range(3)], 1) / cl_.deg[:, None]
                delta = mean - G
                out_step = np.maximum(0.0, (delta * Nc).sum(1))[:, None] * Nc
                G[in_bust] += 0.65 * out_step[in_bust]
            enforce_skin_clear(G, cl_.T, bvh_skin, BODICE_MIN_CLEAR, passes=2,
                               skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, cl_.T))

        # Keep under-bust bridge smoothly 4-10 mm off skin in the crease (more with bigger bust keys)
        cr_lo, cr_hi, cr_x = BODICE_CREASE_ZONE
        in_crease = (~cl_.border) & (G[:, 1] + self.hipf < -0.02) & (G[:, 2] > cr_lo) & (G[:, 2] < cr_hi) & (np.abs(G[:, 0]) < cr_x)
        if in_crease.any():
            cr_min = lerp(BODICE_CREASE_MIN[0], BODICE_CREASE_MIN[1], bust_u)
            cr_max = lerp(BODICE_CREASE_MAX[0], BODICE_CREASE_MAX[1], bust_u)
            for k in np.flatnonzero(in_crease):
                loc, _, fi, _ = bvh_skin.find_nearest(Vector(G[k]), 0.045)
                if loc is None:
                    continue
                loc_a = np.array(loc)
                nv_a = unit(N_skin[skin_tris_b[fi]].sum(0))
                sd = float((G[k] - loc_a) @ nv_a)
                wz = float(sst(cr_lo, cr_lo + BODICE_CREASE_FADE_Z, G[k, 2]) * (1.0 - sst(cr_hi - BODICE_CREASE_FADE_Z, cr_hi, G[k, 2])))
                wx = float(1.0 - sst(cr_x * 0.68, cr_x, abs(G[k, 0])))
                w_cr = wz * wx
                if w_cr <= 1e-4:
                    continue
                if sd < cr_min:
                    G[k] += nv_a * (w_cr * (cr_min - sd))
                elif sd > cr_max and abs(G[k, 0]) >= BODICE_CREASE_CENTER_X:
                    w_pull = w_cr * float(sst(BODICE_CREASE_CENTER_X, BODICE_CREASE_CENTER_X + 0.020, abs(G[k, 0])))
                    G[k] -= nv_a * (w_pull * (sd - cr_max))
            enforce_skin_clear(G, cl_.T, bvh_skin, BODICE_MIN_CLEAR, passes=1,
                               skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, cl_.T))

        # Rolled linen lip on off_shoulder top edge + soft cloth folds (applied after bust smoothing)
        if self.neck == "off_shoulder":
            if self.top_roll is None:
                from mathutils.kdtree import KDTree
                top_b = np.flatnonzero(cl_.border & (G[:, 2] > BODICE_OFF_ROLL_Z_MIN))
                roll = np.zeros(cl_.n)
                if len(top_b):
                    kd = KDTree(len(top_b))
                    for idx_k, vi in enumerate(top_b):
                        kd.insert(G[vi], idx_k)
                    kd.balance()
                    for vi in range(cl_.n):
                        _, _, dist = kd.find(G[vi])
                        roll[vi] = BODICE_OFF_EDGE_ROLL * math.exp(-((dist / BODICE_OFF_ROLL_W) ** 2))
                self.top_roll = roll
            Nc = bf.vnormals(G, cl_.T)
            G += Nc * self.top_roll[:, None]

        if self.fold_fn is not None:
            if self.fold_off is None:
                fo = self.fold_fn(G).copy()
                fo[cl_.border] = 0.0
                for _ in range(BODICE_FOLD_SMOOTH_ROUNDS):
                    fo_m = np.bincount(cl_.ei, fo[cl_.ej], cl_.n) / cl_.deg
                    fo[~cl_.border] = 0.5 * fo[~cl_.border] + 0.5 * fo_m[~cl_.border]
                self.fold_off = fo
            Nc = bf.vnormals(G, cl_.T)
            G += Nc * self.fold_off[:, None]

        if _despike_creases(G, cl_):
            enforce_skin_clear(G, cl_.T, bvh_skin, BODICE_MIN_CLEAR, passes=1,
                               skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, cl_.T))

        if self.z_cord_ref is not None:
            in_col_band = (
                (~cl_.border)
                & (G[:, 2] >= self.z_cord_ref - COLLAR_SMOOTH_BAND)
                & (G[:, 2] <= self.z_cord_ref + COLLAR_SMOOTH_TOP_PAD)
            )
            if in_col_band.any():
                for it in range(2 * COLLAR_SMOOTH_ROUNDS):
                    wt = 0.5 if it % 2 == 0 else -0.51
                    mean = np.stack([np.bincount(cl_.ei, G[cl_.ej, c], cl_.n) for c in range(3)], 1) / cl_.deg[:, None]
                    G[in_col_band] += wt * (mean[in_col_band] - G[in_col_band])
                enforce_skin_clear(G, cl_.T, bvh_skin, BODICE_MIN_CLEAR, passes=1,
                                   skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, cl_.T))

        Nc = bf.vnormals(G, cl_.T)
        gb = G[self.bidx]
        is_neck_cut = (self.neck == "v") & (gb[:, 1] + self.hipf < 0.0) & (gb[:, 2] > VNECK["z0"] - 0.015) & (np.abs(gb[:, 0]) < VNECK["w"] + 0.020)
        wall_depth = np.where(is_neck_cut, BODICE_HOLE_WALL_DEPTH, max(self.ease - BODICE_WALL_CLEAR, 0.001))
        wall = gb - Nc[self.bidx] * wall_depth[:, None]
        clamp_wall_clear(wall, bvh_skin, skin_tris_b, N_skin, BODICE_WALL_CLEAR, g_bidx=gb)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


def _keyhole_bounds(closed_ref, skin, body, C):
    """Determine keyhole z0/z1 bounds: lower bottom into top of cleavage V while respecting KEYHOLE_MIN_H and flame pad."""
    torso_mask = (skin.warm[skin.T] < 0.72).any(1) & (skin.wleg[skin.T] < 0.72).any(1)
    skin_tris_b = skin.T[torso_mask] if torso_mask.any() else skin.T
    shapes = [(skin.P0, bf.vnormals(skin.P0, skin.T))]
    if body is not None and body.data.shape_keys:
        kb = body.data.shape_keys.key_blocks
        for kname in ("Bust_35", "Bust_Max"):
            if kname in kb:
                Pk = np.array([v.co for v in kb[kname].data])
                shapes.append((Pk, bf.vnormals(Pk, skin.T)))
    z0_k = float(KEYHOLE["z0"])
    base_clear = BODICE_EASE + BODICE_CHEST_EASE
    for Pk, NPk in shapes:
        G_ref, _ = closed_ref.shape(Pk, NPk)
        bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G_ref], [tuple(t) for t in closed_ref.cl.T])
        bvh_skin = BVHTree.FromPolygons([tuple(p) for p in Pk], [tuple(t) for t in skin_tris_b])
        while z0_k < KEYHOLE_Z0_MAX:
            hit = bvh_ref.ray_cast(Vector((0.0, -0.50, z0_k)), Vector((0.0, 1.0, 0.0)), 0.80)
            if hit[0] is None:
                break
            _, _, _, d_skin = bvh_skin.find_nearest(hit[0])
            if (d_skin - base_clear) <= KEYHOLE_MAX_BRIDGE_GAP:
                break
            z0_k += KEYHOLE_Z0_STEP
    z0_k = max(float(KEYHOLE["z0"]), min(z0_k, KEYHOLE_Z0_MAX) - KEYHOLE_CLEAVAGE_DROP)
    z_flame_lim = float(C.B["Neck"][2]) - COLLAR_FLAME_DROP_KEYHOLE[0] - 0.5 * COLLAR_FLAME_CENTER_H - KEYHOLE_Z1_FLAME_PAD
    z1_k = min(max(float(KEYHOLE["z1"]), z0_k + KEYHOLE_MIN_H), z_flame_lim)
    return z0_k, z1_k


class KeyholeBodiceLayer:
    """Bodice with teardrop keyhole cut directly on the final bridged/folded closed_ref surface."""

    def __init__(self, skin, M, rows, tris, closed_ref, S_cut, z0_k, z1_k, hipf=0.0, mat=LINEN):
        self.skin = skin
        self.ease = BODICE_EASE
        self.torso = True
        self.cl = bf.Cloth(skin, M, rows, tris)
        self.closed_ref = closed_ref
        self.S_cut = S_cut
        self.z0_k = z0_k
        self.z1_k = z1_k
        self.hipf = hipf
        self.mat = np.full(len(tris), mat, int)
        self.wall_mat = SILK
        self.bidx = np.where(self.cl.border)[0]
        self.part_tag = "bodice"
        self.last = None
        self.base = None
        self.last_skin = None
        self.base_skin = None

    def shape(self, P, NP):
        if P is self.skin.P0 and self.base is not None:
            if self.closed_ref.base is not None:
                self.closed_ref.last = self.closed_ref.base[:2]
            self.last = self.base[:2]
            self.last_skin = self.base_skin
            return self.base[0], self.base[2]
        G_ref, _ = self.closed_ref.shape(P, NP)
        G = bf.mix(self.S_cut, G_ref, self.cl.n)
        torso_mask = (self.skin.warm[self.skin.T] < 0.72).any(1) & (self.skin.wleg[self.skin.T] < 0.72).any(1)
        skin_tris_b = self.skin.T[torso_mask] if torso_mask.any() else self.skin.T
        bvh_skin = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin_tris_b])
        N_skin = bf.vnormals(P, self.skin.T)
        G_pre = G.copy()
        enforce_skin_clear(G, self.cl.T, bvh_skin, BODICE_MIN_CLEAR, passes=2,
                           skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, self.cl.T))
        front_g = (G_pre[:, 1] + self.hipf) < 0.0
        d_kh = np.where(front_g, _keyhole_sdf_2d(np.abs(G_pre[:, 0]), G_pre[:, 2], self.z0_k, self.z1_k, KEYHOLE["half_w"]), 9.0)
        w_band = np.where(front_g, 1.0 - sst(KEYHOLE_SKIN_BAND, KEYHOLE_SKIN_BAND + KEYHOLE_SKIN_FALLOFF, d_kh), 0.0)
        G = G_pre + w_band[:, None] * (G - G_pre)
        Nc = bf.vnormals(G, self.cl.T)
        gb = G[self.bidx]
        is_hole_b = (
            (gb[:, 1] + self.hipf < 0.0)
            & (gb[:, 2] > self.z0_k - 0.015)
            & (gb[:, 2] < self.z1_k + 0.015)
            & (np.abs(gb[:, 0]) < KEYHOLE["half_w"] + 0.025)
        )
        depth = np.where(is_hole_b, BODICE_HOLE_WALL_DEPTH, max(self.ease - BODICE_WALL_CLEAR, 0.001))
        wall = gb - Nc[self.bidx] * depth[:, None]
        clamp_wall_clear(wall, bvh_skin, skin_tris_b, N_skin, BODICE_WALL_CLEAR, g_bidx=gb)
        self.last = (G, Nc)
        self.last_skin = (P, bvh_skin, skin_tris_b, N_skin)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
            self.base_skin = self.last_skin
        return G, wall


def _layer_with_zone_refine(fn, passes):
    """Run layer builder `fn` while refining cl.topology on each `(zone_fn, rounds)` pair."""
    orig_top = cl.topology

    def wrapped_topology(skin, dfun, split=True, fine=None):
        rows, tris = orig_top(skin, dfun, split=split, fine=fine)
        for zone_fn, rounds in passes:
            for _ in range(rounds):
                G = bf.mix(bf.sparse(rows, len(rows)), skin.P0, len(rows))
                mark = zone_fn(G)[tris].any(1)
                if mark.any():
                    rows, tris = bf.refine(rows, tris, mark)
        return rows, tris

    cl.topology = wrapped_topology
    try:
        return fn()
    finally:
        cl.topology = orig_top


def slice_bodice_keyhole(closed_ref, skin, C, z0_k, z1_k, body=None):
    """Cut the teardrop keyhole on the final bridged/folded basis surface of closed_ref, preserving clean teardrop across bust keys."""
    G0_ref = closed_ref.base[0]
    front = G0_ref[:, 1] + C.M["hipf"] < 0.0
    d_hole = np.where(front, _keyhole_sdf_2d(np.abs(G0_ref[:, 0]), G0_ref[:, 2], z0_k, z1_k, KEYHOLE["half_w"]), 0.05)
    keep_snap = bf.TRIM_SNAP
    bf.TRIM_SNAP = KEYHOLE_CUT_SNAP
    try:
        rows_hole, tris_all, low, _ = bf.slice_iso(closed_ref.cl.T, d_hole)
    finally:
        bf.TRIM_SNAP = keep_snap
    tris_out = tris_all[~low]
    S_all = bf.sparse(rows_hole, len(rows_hole))
    G_hole = bf.mix(S_all, G0_ref, len(rows_hole))
    cent = G_hole[tris_out].mean(1)
    cent_front = cent[:, 1] + C.M["hipf"] < 0.0
    cent_d = _keyhole_sdf_2d(np.abs(cent[:, 0]), cent[:, 2], z0_k, z1_k, KEYHOLE["half_w"])
    v_front = G_hole[:, 1] + C.M["hipf"] < 0.0
    v_d = np.where(v_front, _keyhole_sdf_2d(np.abs(G_hole[:, 0]), G_hole[:, 2], z0_k, z1_k, KEYHOLE["half_w"]), 0.05)
    drop = (cent_front & (cent_d < -KEYHOLE_INNER_DROP_EPS)) | (v_d[tris_out] < KEYHOLE_INNER_DROP_EPS).all(1)
    tris_out = tris_out[~drop]
    used_v = np.unique(tris_out)
    remap = np.full(len(rows_hole), -1, int)
    remap[used_v] = np.arange(len(used_v))
    tris_kept = remap[tris_out]
    rows_kept = [rows_hole[int(v)] for v in used_v]
    S_cut = bf.sparse(rows_kept, len(rows_kept))
    rows_ref = [{} for _ in range(closed_ref.cl.n)]
    for ii, jj, vv in zip(*closed_ref.cl.S):
        rows_ref[int(ii)][int(jj)] = rows_ref[int(ii)].get(int(jj), 0.0) + float(vv)
    rows_bod = bf.compose(rows_kept, rows_ref)
    return KeyholeBodiceLayer(skin, C.M, rows_bod, tris_kept, closed_ref, S_cut, z0_k, z1_k, hipf=C.M["hipf"], mat=LINEN)


def _strip_keyhole_faces(ob, z0_k, z1_k, half_w, hipf):
    """Remove any non-rim/non-facing (cloth/wall) faces inside the analytic keyhole on Basis."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    keep_mats = {GOLD, GOLD_TRIM, LINEN_FACING}
    to_del = []
    for f in bm.faces:
        if f.material_index in keep_mats:
            continue
        pts = np.array([v.co[:] for v in f.verts], float)
        c = pts.mean(0)
        drop = False
        if c[1] + hipf < 0.0:
            dc = float(_keyhole_sdf_2d(np.array([abs(c[0])]), np.array([c[2]]), z0_k, z1_k, half_w)[0])
            if dc < -KEYHOLE_INNER_DROP_EPS or (f.material_index == SILK and dc < KEYHOLE_WALL_DROP_MARGIN):
                drop = True
        if not drop and (pts[:, 1] + hipf < 0.0).all():
            dv = _keyhole_sdf_2d(np.abs(pts[:, 0]), pts[:, 2], z0_k, z1_k, half_w)
            if (dv < KEYHOLE_INNER_DROP_EPS).all():
                drop = True
        if drop:
            to_del.append(f)
    if to_del:
        bmesh.ops.delete(bm, geom=to_del, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        me.update()
        print("keyhole_clean %s: eliminadas %d caras" % (ob.name, len(to_del)))
    bm.free()


def _enforce_keyhole_skin_clear(ob, rig, skin, body, z0_k, z1_k, hw_k, hipf_k):
    """Enforce >= BODICE_MIN_CLEAR over skin within KEYHOLE_SKIN_BAND of keyhole contour on final vertices across poses & busts."""
    from mathutils.kdtree import KDTree
    me = ob.data
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles], int)
    M_tri = np.array([me.polygons[t.polygon_index].material_index for t in me.loop_triangles], int)
    n_v = len(me.vertices)
    if not n_v or not len(T):
        return

    P_id = np.zeros(n_v, dtype=int)
    if "parte" in me.attributes:
        p_vals = np.zeros(n_v, dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", p_vals)
        P_id = np.round(p_vals).astype(int)

    kb = list(me.shape_keys.key_blocks) if me.shape_keys else []
    V0 = np.array([v.co for v in kb[0].data], float) if kb else np.array([v.co for v in me.vertices], float)
    front = (V0[:, 1] + hipf_k) < 0.0
    d_kh = np.where(front, _keyhole_sdf_2d(np.abs(V0[:, 0]), V0[:, 2], z0_k, z1_k, hw_k), 9.0)

    is_bod_t = (M_tri == LINEN) & (P_id[T] == PART_ID["bodice"]).all(1)
    bod_verts = np.zeros(n_v, bool)
    bod_verts[T[is_bod_t].ravel()] = True

    band_limit = KEYHOLE_SKIN_BAND + KEYHOLE_SKIN_FALLOFF
    in_falloff = bod_verts & front & (d_kh >= -0.005) & (d_kh <= band_limit)
    if not in_falloff.any():
        return
    in_band = in_falloff & (d_kh <= KEYHOLE_SKIN_BAND)
    falloff_w = np.where(in_falloff, 1.0 - sst(KEYHOLE_SKIN_BAND, band_limit, d_kh), 0.0)
    falloff_w[in_band] = 1.0

    T_bod_band = T[is_bod_t & in_falloff[T].any(1)]
    bod_ids = np.flatnonzero(in_falloff)
    bod_adj = [set() for _ in range(n_v)]
    for a, b, c in T[is_bod_t]:
        if in_falloff[a] or in_falloff[b] or in_falloff[c]:
            bod_adj[a].update((b, c))
            bod_adj[b].update((a, c))
            bod_adj[c].update((a, b))
    ei_b = np.array([u for u in bod_ids for _ in bod_adj[u]], int)
    ej_b = np.array([v for u in bod_ids for v in bod_adj[u]], int)
    deg_b = np.maximum(np.bincount(ei_b, minlength=n_v), 1).astype(float)

    # Keep gold rim and darker-linen facing riding flush with any pushed bodice vertices
    is_rider = (P_id == PART_ID["bodice_rim"]) & front & (d_kh <= band_limit)
    facing_t_mask = M_tri == LINEN_FACING
    if facing_t_mask.any():
        facing_v = np.zeros(n_v, bool)
        facing_v[T[facing_t_mask].ravel()] = True
        is_rider |= facing_v
    rider_ids = np.flatnonzero(is_rider & (~in_falloff))
    rider_refs = []
    if len(rider_ids):
        kd = KDTree(len(bod_ids))
        for idx_k, vi in enumerate(bod_ids):
            kd.insert(V0[vi], idx_k)
        kd.balance()
        for rvi in rider_ids:
            hits = kd.find_n(V0[rvi], 3)
            wts = np.array([1.0 / max(dist, 1e-4) for _, _, dist in hits], float)
            wts /= wts.sum()
            rider_refs.append((rvi, [int(bod_ids[idx_k]) for _, idx_k, _ in hits], wts))

    torso_mask = (skin.warm[skin.T] < 0.72).any(1) & (skin.wleg[skin.T] < 0.72).any(1)
    skin_tris_torso = skin.T[torso_mask] if torso_mask.any() else skin.T
    sk_c0 = skin.P0[skin_tris_torso].mean(1)
    sk_front = (sk_c0[:, 1] + hipf_k) < 0.02
    sk_d0 = np.where(sk_front, _keyhole_sdf_2d(np.abs(sk_c0[:, 0]), sk_c0[:, 2], z0_k, z1_k, hw_k), 9.0)
    skin_tris_near = skin_tris_torso[sk_front & (sk_d0 >= -0.025) & (sk_d0 <= band_limit + 0.025)]
    if not len(skin_tris_near):
        skin_tris_near = skin_tris_torso
    sk_near_v = np.unique(skin_tris_near)
    sk_near_d = np.where((skin.P0[sk_near_v, 1] + hipf_k) < 0.02,
                         _keyhole_sdf_2d(np.abs(skin.P0[sk_near_v, 0]), skin.P0[sk_near_v, 2], z0_k, z1_k, hw_k), 9.0)
    sk_near_v = sk_near_v[sk_near_d >= -0.002]
    sk_near_c_d = np.where((skin.P0[skin_tris_near].mean(1)[:, 1] + hipf_k) < 0.02,
                           _keyhole_sdf_2d(np.abs(skin.P0[skin_tris_near].mean(1)[:, 0]),
                                           skin.P0[skin_tris_near].mean(1)[:, 2], z0_k, z1_k, hw_k), 9.0)
    skin_tris_sample = skin_tris_near[sk_near_c_d >= -0.002]

    gnames = [g.name for g in ob.vertex_groups]
    W_ob = np.zeros((n_v, len(gnames)), float)
    for v in me.vertices:
        for g in v.groups:
            W_ob[v.index, g.group] = g.weight
    w_sum = np.maximum(W_ob.sum(1), 1e-9)[:, None]
    W_ob_n = W_ob / w_sum

    def _compute_push_world(X_w, B_w):
        N_s = bf.vnormals(B_w, skin.T)
        bvh_s = BVHTree.FromPolygons([tuple(p) for p in B_w], [tuple(t) for t in skin_tris_torso])
        bvh_b = BVHTree.FromPolygons([tuple(p) for p in X_w], [tuple(t) for t in T_bod_band])
        need = np.zeros(n_v, float)
        dir_p = np.zeros((n_v, 3), float)

        for vi in bod_ids:
            loc, _, fi, _ = bvh_s.find_nearest(Vector(X_w[vi]), 0.045)
            if loc is None:
                continue
            loc_a = np.array(loc)
            tri_s = skin_tris_torso[fi]
            ns = unit((N_s[tri_s] * bf.bary_of(B_w, tri_s, loc_a)[:, None]).sum(0))
            sd = float((X_w[vi] - loc_a) @ ns)
            if sd < BODICE_MIN_CLEAR:
                req = BODICE_MIN_CLEAR - sd
                if req > need[vi]:
                    need[vi] = req
                    dir_p[vi] = ns

        if len(sk_near_v):
            Q_pts = [B_w[sk_near_v]]
            Q_nrm = [N_s[sk_near_v]]
            if len(skin_tris_sample):
                Q_pts.append(B_w[skin_tris_sample].mean(1))
                N_c = N_s[skin_tris_sample].sum(1)
                N_c /= np.maximum(np.linalg.norm(N_c, axis=1), 1e-9)[:, None]
                Q_nrm.append(N_c)
                for a_i, b_i in ((0, 1), (1, 2), (2, 0)):
                    Q_pts.append(0.5 * (B_w[skin_tris_sample[:, a_i]] + B_w[skin_tris_sample[:, b_i]]))
                    N_e = N_s[skin_tris_sample[:, a_i]] + N_s[skin_tris_sample[:, b_i]]
                    N_e /= np.maximum(np.linalg.norm(N_e, axis=1), 1e-9)[:, None]
                    Q_nrm.append(N_e)
            Q_all = np.vstack(Q_pts)
            NQ_all = np.vstack(Q_nrm)
            for q, nq in zip(Q_all, NQ_all):
                nq_v = Vector(nq)
                hit = bvh_b.ray_cast(Vector(q) - nq_v * KEYHOLE_SKIN_RAY_BACK, nq_v, KEYHOLE_SKIN_RAY_LEN)
                if hit[0] is not None:
                    h = float(hit[3]) - KEYHOLE_SKIN_RAY_BACK
                    if h < BODICE_MIN_CLEAR and abs(float(hit[1] @ nq_v)) > KEYHOLE_SKIN_NDOT_MIN:
                        req = BODICE_MIN_CLEAR - h
                        for vi in T_bod_band[hit[2]]:
                            if in_falloff[vi] and req > need[vi]:
                                need[vi] = req
                                dir_p[vi] = nq

        for bi, si in bvh_b.overlap(bvh_s):
            tri_s = skin_tris_torso[si]
            ns = unit(N_s[tri_s].sum(0))
            p_s = B_w[tri_s].mean(0)
            for vi in T_bod_band[bi]:
                if in_falloff[vi]:
                    sd = float((X_w[vi] - p_s) @ ns)
                    req = max(BODICE_MIN_CLEAR - sd, BODICE_MIN_CLEAR * 0.5)
                    if req > need[vi]:
                        need[vi] = req
                        dir_p[vi] = ns

        if float(need.max()) < 1e-6:
            return None
        strict_need = need[in_band].copy()
        strict_dir = dir_p[in_band].copy()
        push_w = dir_p * need[:, None]
        if len(ei_b):
            outer_mask = in_falloff & (~in_band)
            outer_raw = push_w[outer_mask].copy()
            for _ in range(KEYHOLE_SKIN_SMOOTH):
                m_push = np.stack([np.bincount(ei_b, push_w[ej_b, c], n_v) for c in range(3)], 1) / deg_b[:, None]
                m_norm = np.linalg.norm(m_push[outer_mask], axis=1)
                p_norm = np.linalg.norm(push_w[outer_mask], axis=1)
                push_w[outer_mask] = np.where((m_norm > p_norm)[:, None], m_push[outer_mask], 0.5 * (push_w[outer_mask] + m_push[outer_mask]))
                cur_proj = (push_w[in_band] * strict_dir).sum(1)
                deficit = np.maximum(0.0, strict_need - cur_proj)
                push_w[in_band] += strict_dir * deficit[:, None]
            o_norm = np.linalg.norm(push_w[outer_mask], axis=1)
            r_norm = np.linalg.norm(outer_raw, axis=1)
            push_w[outer_mask] = np.where((r_norm > o_norm)[:, None], outer_raw, push_w[outer_mask]) * falloff_w[outer_mask, None]
        push_w[~in_falloff] = 0.0
        for rvi, b_list, wts in rider_refs:
            push_w[rvi] = sum(w * push_w[bi] for bi, w in zip(b_list, wts))
        return push_w

    kb_map = {k.name: k for k in kb}
    states = [("basis", {})]
    for btag in ("b0", "b35", "b70", "b100", "pesada", "delgada", "cadera"):
        bvals = BODY[btag]
        if any(kn in kb_map for kn in bvals):
            states.append((btag, bvals))

    P_poses = gu.poses()
    dg = bpy.context.evaluated_depsgraph_get()
    max_pushed_mm = 0.0
    for _ in range(KEYHOLE_SKIN_PASSES):
        moved_any = False
        for stag, bvals in states:
            for pose in KEYHOLE_SKIN_CHECK_POSES:
                cl.set_keys([body, ob], bvals)
                pg.reset_pose(rig)
                P_poses[pose](rig, 1.0)
                bpy.context.view_layer.update()
                eb = body.evaluated_get(dg)
                B_w = np.array([v.co for v in eb.to_mesh().vertices], float)
                eb.to_mesh_clear()
                eo = ob.evaluated_get(dg)
                X_w = np.array([v.co for v in eo.to_mesh().vertices], float)
                eo.to_mesh_clear()
                push_w = _compute_push_world(X_w, B_w)
                if push_w is None:
                    continue
                moved_idx = np.flatnonzero(np.abs(push_w).max(1) > 1e-6)
                if not len(moved_idx):
                    continue
                moved_any = True
                max_pushed_mm = max(max_pushed_mm, float(np.linalg.norm(push_w[moved_idx], axis=1).max()) * 1000.0)
                if pose == "T":
                    d_rest = push_w
                else:
                    M_b = gu.bone_mats(rig, gnames)
                    A_all = np.einsum("ng,gij->nij", W_ob_n[moved_idx], M_b)[:, :3, :3]
                    d_rest = np.zeros_like(push_w)
                    d_rest[moved_idx] = np.linalg.solve(A_all, push_w[moved_idx][..., None])[..., 0]   # numpy 2: batched b needs a column axis
                if not kb:
                    cur_v = np.array([v.co for v in me.vertices], float) + d_rest
                    me.vertices.foreach_set("co", cur_v.ravel())
                elif stag == "basis":
                    for k_item in kb:
                        cur_k = np.array([v.co for v in k_item.data], float) + d_rest
                        k_item.data.foreach_set("co", cur_k.ravel())
                else:
                    active_keys = [(kn, val) for kn, val in bvals.items() if kn in kb_map and val > 1e-4]
                    sum_w = sum(val for _, val in active_keys)
                    if sum_w > 1e-4:
                        step_k = d_rest / sum_w
                        for kn, _ in active_keys:
                            k_item = kb_map[kn]
                            cur_k = np.array([v.co for v in k_item.data], float) + step_k
                            k_item.data.foreach_set("co", cur_k.ravel())
        if not moved_any:
            break

    if kb:
        me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data], float).ravel())
    me.update()
    cl.set_keys([body, ob], {})
    pg.reset_pose(rig)
    if max_pushed_mm > 0.01:
        print("escote_clear %s: empuje max %.2f mm" % (ob.name, max_pushed_mm))


class KeyholeRim(Deco):
    """Rolled gold rim ribbon + turned-in darker-linen facing along the analytic teardrop contour projected onto closed_ref."""

    def __init__(self, bodice, closed_ref, ref_tri, ref_bary, bod_tri, bod_bary, m_half, sg, v_meta, f, part_ranges=()):
        self.L = bodice
        self.closed_ref = closed_ref
        self.ref_tri = np.asarray(ref_tri, int)
        self.ref_bary = np.asarray(ref_bary, float)
        self.bod_tri = np.asarray(bod_tri, int)
        self.bod_bary = np.asarray(bod_bary, float)
        self.m_half = m_half
        self.m_loop = len(ref_tri)
        self.sg = float(sg)
        self.v_meta = np.asarray(v_meta, float)
        self.v = [0] * len(v_meta)
        self.f = f
        self.part_tag = "bodice_rim"
        self.part_ranges = list(part_ranges)

    def place(self):
        G_ref, Nc_ref = self.closed_ref.last
        p = (G_ref[self.ref_tri] * self.ref_bary[:, :, None]).sum(1)
        n = (Nc_ref[self.ref_tri] * self.ref_bary[:, :, None]).sum(1)
        apex_k = self.m_half - 1
        p_apex = p[apex_k].copy()
        for k in range(2 * KEYHOLE_RIM_POS_SMOOTH):
            wt = 0.5 if k % 2 == 0 else -0.51
            p = p + wt * (0.5 * (np.roll(p, 1, 0) + np.roll(p, -1, 0)) - p)
            p[apex_k] = p_apex
        for _ in range(KEYHOLE_RIM_NRM_SMOOTH):
            n = 0.5 * n + 0.25 * (np.roll(n, 1, 0) + np.roll(n, -1, 0))
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = np.roll(p, -1, 0) - np.roll(p, 1, 0)
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t) * self.sg
        b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]
        b_apex = b[apex_k].copy()
        for _ in range(KEYHOLE_RIM_BIN_SMOOTH):
            b = 0.5 * b + 0.25 * (np.roll(b, 1, 0) + np.roll(b, -1, 0))
            b[apex_k] = b_apex
        b -= n * (b * n).sum(1)[:, None]
        b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]

        hw_in_max = 0.5 * KEYHOLE_RIM_W
        scale_in = np.ones(self.m_loop)
        z_span = max(float(p[apex_k, 2] - p[0, 2]), 1e-6)
        for k in range(self.m_loop):
            if k == 0:
                continue
            if k == apex_k:
                scale_in[k] = min(1.0, KEYHOLE_RIM_APEX_IN_MAX / max(hw_in_max, 1e-9))
                continue
            if float(p[k, 2] - p[0, 2]) <= KEYHOLE_RIM_UPPER_TAPER_U * z_span:
                continue
            s_x = 1.0 if k < apex_k else -1.0
            dx_in = -s_x * float(b[k, 0]) * hw_in_max
            if dx_in > abs(float(p[k, 0])):
                scale_in[k] = max(0.0, abs(float(p[k, 0])) / max(dx_in, 1e-9))

        li = self.v_meta[:, 0].astype(int)
        y_off = np.where(self.v_meta[:, 3] > 0.5, self.v_meta[:, 1] * scale_in[li], self.v_meta[:, 1])
        z_off = self.v_meta[:, 2]
        V_out = p[li] + b[li] * y_off[:, None] + n[li] * z_off[:, None]

        # Clamp turned-in facing vertices outside skin so they never penetrate chest skin
        if getattr(self.L, "last_skin", None) is not None:
            P_s, bvh_s, s_tris, N_s = self.L.last_skin
            for vi in np.flatnonzero(self.v_meta[:, 4] > 0.5):
                loc, _, fi, _ = bvh_s.find_nearest(Vector(V_out[vi]), 0.025)
                if loc is None:
                    continue
                loc_a = np.array(loc)
                tri_s = s_tris[fi]
                ns_a = unit((N_s[tri_s] * bf.bary_of(P_s, tri_s, loc_a)[:, None]).sum(0))
                sd = float((V_out[vi] - loc_a) @ ns_a)
                if sd < KEYHOLE_FACING_SKIN_CLEAR:
                    V_out[vi] = loc_a + ns_a * KEYHOLE_FACING_SKIN_CLEAR
        return V_out

    def weights(self, W_bod):
        W_loop = (W_bod[self.bod_tri] * self.bod_bary[:, :, None]).sum(1)
        return W_loop[self.v_meta[:, 0].astype(int)]


def keyhole_rim(bodice, closed_ref, z0_k, z1_k, half_w):
    """Build rolled gold rim mesh + 4-5 mm turned-in darker-linen facing along the analytic teardrop contour."""
    G0_ref, N0_ref = closed_ref.base[:2]
    bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G0_ref], [tuple(t) for t in closed_ref.cl.T])
    G0_bod = bodice.base[0]
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G0_bod], [tuple(t) for t in bodice.cl.T])

    th = np.linspace(0.0, math.pi, KEYHOLE_RIM_DENSE_N)
    u_c = 0.5 * (1.0 - np.cos(th))
    zc = z0_k + (z1_k - z0_k) * u_c
    hw = keyhole_half_width(zc, z0_k, z1_k, half_w)
    hw[0] = 0.0
    hw[-1] = 0.0

    def _proj(xs, zs):
        pts = []
        for xq, zq in zip(xs, zs):
            hit = bvh_ref.ray_cast(Vector((float(xq), -0.50, float(zq))), Vector((0.0, 1.0, 0.0)), 0.80)
            if hit[0] is not None:
                pts.append(np.array(hit[0]))
            else:
                loc, _, _, _ = bvh_ref.find_nearest(Vector((float(xq), float(G0_ref[:, 1].min()), float(zq))))
                pts.append(np.array(loc))
        return np.array(pts)

    P_r_raw = _proj(hw, zc)
    P_l_raw = _proj(-hw[::-1], zc[::-1])
    cr = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_r_raw, axis=0), axis=1))])
    m_half = max(int(round(cr[-1] / KEYHOLE_RIM_STEP)) + 1, 16)
    P_r = np.stack([np.interp(np.linspace(0.0, cr[-1], m_half), cr, P_r_raw[:, c]) for c in range(3)], 1)
    cl_l = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_l_raw, axis=0), axis=1))])
    P_l = np.stack([np.interp(np.linspace(0.0, cl_l[-1], m_half), cl_l, P_l_raw[:, c]) for c in range(3)], 1)
    P_loop = np.vstack([P_r, P_l[1:-1]])
    m_loop = len(P_loop)

    ref_tri, ref_bary, bod_tri, bod_bary = [], [], [], []
    for p in P_loop:
        loc_r, _, fi_r, _ = bvh_ref.find_nearest(Vector(p))
        tr_r = closed_ref.cl.T[fi_r]
        ref_tri.append(tr_r)
        ref_bary.append(bf.bary_of(G0_ref, tr_r, np.array(loc_r)))
        loc_b, _, fi_b, _ = bvh_bod.find_nearest(Vector(p))
        tr_b = bodice.cl.T[fi_b]
        bod_tri.append(tr_b)
        bod_bary.append(bf.bary_of(G0_bod, tr_b, np.array(loc_b)))
    ref_tri_a, ref_bary_a = np.array(ref_tri, int), np.array(ref_bary, float)
    p0 = (G0_ref[ref_tri_a] * ref_bary_a[:, :, None]).sum(1)
    n0 = (N0_ref[ref_tri_a] * ref_bary_a[:, :, None]).sum(1)
    n0 /= np.maximum(np.linalg.norm(n0, axis=1), 1e-12)[:, None]
    b0 = np.cross(n0, np.roll(p0, -1, 0) - np.roll(p0, 1, 0))
    sg = 1.0 if float((b0 * (p0.mean(0) - p0)).sum()) >= 0.0 else -1.0

    hw_rim, t_rim = 0.5 * KEYHOLE_RIM_W, KEYHOLE_RIM_T
    prof = (
        (-hw_rim, KEYHOLE_RIM_OUT_SINK, 0.0),
        (-hw_rim * 0.88, t_rim * 0.48, 0.0),
        (-hw_rim * 0.42, t_rim * 0.92, 0.0),
        (0.0, t_rim, 0.0),
        (hw_rim * 0.45, t_rim * 0.85, 1.0),
        (hw_rim * 0.92, t_rim * 0.25, 1.0),
        (hw_rim, KEYHOLE_RIM_IN_SINK, 1.0),
    )
    n_prof = len(prof)
    v_meta, f = [], []
    for k in range(m_loop):
        for py, pz, is_in in prof:
            v_meta.append((k, py, pz, is_in, 0.0))
    for k in range(m_loop):
        a, b = n_prof * k, n_prof * ((k + 1) % m_loop)
        ref = tuple(range(a, a + n_prof)) + tuple(range(b, b + n_prof))
        for r in range(n_prof):
            r1 = (r + 1) % n_prof
            q = (a + r, b + r, b + r1, a + r1) if sg > 0.0 else (a + r, a + r1, b + r1, b + r)
            f.append((q, GOLD_TRIM, ref, True))

    # Turned-in darker-linen facing under the rim's inner lip (4-5 mm depth toward skin)
    z_lip = KEYHOLE_RIM_IN_SINK
    d_f = KEYHOLE_FACING_DEPTH
    t_f = KEYHOLE_FACING_THICK
    ins_f = KEYHOLE_FACING_INSET
    tk_f = KEYHOLE_FACING_TUCK
    face_prof = (
        (hw_rim - ins_f, z_lip + 0.0004),
        (hw_rim + 0.0002, z_lip - 0.30 * d_f),
        (hw_rim, z_lip - 0.68 * d_f),
        (hw_rim - tk_f, z_lip - d_f),
        (hw_rim - tk_f - t_f, z_lip - d_f),
        (hw_rim - tk_f - t_f, z_lip - 0.45 * d_f),
        (hw_rim - ins_f - t_f, z_lip + 0.0004),
    )
    n_face = len(face_prof)
    face_base = len(v_meta)
    for k in range(m_loop):
        for py, pz in face_prof:
            v_meta.append((k, py, pz, 1.0, 1.0))
    for k in range(m_loop):
        a, b = face_base + n_face * k, face_base + n_face * ((k + 1) % m_loop)
        ref = tuple(range(a, a + n_face)) + tuple(range(b, b + n_face))
        for r in range(n_face):
            r1 = (r + 1) % n_face
            q = (a + r, b + r, b + r1, a + r1) if sg > 0.0 else (a + r, a + r1, b + r1, b + r)
            f.append((q, LINEN_FACING, ref, True))
    part_ranges = ((0, face_base, "bodice_rim"), (face_base, len(v_meta), "bodice"))
    return KeyholeRim(bodice, closed_ref, ref_tri_a, ref_bary_a, bod_tri, bod_bary, m_half, sg, v_meta, f, part_ranges=part_ranges)


def _keyhole_sdf_2d(a, z, z0, z1, half_w, n_pts=KEYHOLE_SDF_N):
    """Smooth 2D Euclidean signed distance (> 0 outside hole, < 0 inside) to teardrop keyhole in (|x|, z)."""
    th = np.linspace(0.0, math.pi, n_pts)
    u_c = 0.5 * (1.0 - np.cos(th))
    zc = z0 + (z1 - z0) * u_c
    xc = keyhole_half_width(zc, z0, z1, half_w)
    px0, pz0 = xc[:-1], zc[:-1]
    px1, pz1 = xc[1:], zc[1:]
    dx, dz = px1 - px0, pz1 - pz0
    seg_l2 = np.maximum(dx * dx + dz * dz, 1e-18)
    a_col = a[:, None]
    z_col = z[:, None]
    t = np.clip(((a_col - px0[None, :]) * dx[None, :] + (z_col - pz0[None, :]) * dz[None, :]) / seg_l2[None, :], 0.0, 1.0)
    dist = np.sqrt(np.min((a_col - (px0[None, :] + t * dx[None, :])) ** 2 + (z_col - (pz0[None, :] + t * dz[None, :])) ** 2, axis=1))
    hw_z = keyhole_half_width(z, z0, z1, half_w)
    inside = (z > z0) & (z < z1) & (a < hw_z)
    return np.where(inside, -dist, dist)


def cut_bodice(C, cfg=None, closed_only=False):
    """Fitted bodice SDF for keyhole, moderate V, or off-shoulder down to BODICE_BOT."""
    neck = "closed" if closed_only else (cfg or BASE_CHEST)["neck"]
    z_neck = C.B["Neck"][2]

    def d(P, w):
        a, _, bt = C.torso(P)
        if neck == "off_shoulder":
            top_z = lerp(OFF_TOP_Z[0], OFF_TOP_Z[1], bt)
            dd = np.minimum(top_z - P[:, 2], P[:, 2] - BODICE_BOT)
            return cl.no_limbs(dd, w, BODICE_ARM_W)
        z_top = z_neck + COLLAR_H
        dd = np.minimum(z_top - P[:, 2], P[:, 2] - BODICE_BOT)
        if neck == "keyhole":
            z0, z1 = KEYHOLE["z0"], KEYHOLE["z1"]
            d_hole = _keyhole_sdf_2d(a, P[:, 2], z0, z1, KEYHOLE["half_w"])
            dd = np.where(bt < 0.5, np.minimum(dd, d_hole), dd)
        elif neck == "v":
            z0, z1 = VNECK["z0"], z_top
            zc, _ = v_tip_zc(z0, z1, VNECK["w"], VNECK["tip_r"])
            hw_front = np.where(P[:, 2] - z0 > zc - VNECK["tip_r"], v_half_width(P[:, 2], z0, z1, VNECK["w"], VNECK["tip_r"]), -0.05)
            dd = np.where(bt < 0.5, np.minimum(dd, a - hw_front), dd)
        return cl.no_limbs(dd, w, BODICE_ARM_W)
    return d


def _cloth_fold(G, a, b, w, depth):
    """Symmetric cloth fold ridge from a to b in front (x, z) projection, tapering smoothly at both ends."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    ab = b - a
    L2 = float(ab @ ab)
    if L2 < 1e-12:
        return np.zeros(len(G))
    X = G[:, [0, 2]]
    t = np.clip(((X - a) @ ab) / L2, 0.0, 1.0)
    r = np.linalg.norm(X - a - t[:, None] * ab, axis=1)
    return depth * (np.sin(math.pi * t) ** BODICE_FOLD_POWER) * np.exp(-((r / w) ** 2))


def bodice_collar_relief(C, cfg=None):
    """Mandarin collar band relief above Neck head (applied before bust smoothing)."""
    has_collar = (cfg or BASE_CHEST)["neck"] in ("keyhole", "v")
    z_neck = C.B["Neck"][2]

    def extra(G):
        if not has_collar:
            return np.zeros(len(G))
        return BODICE_COLLAR_RELIEF * sst(z_neck - 0.004, z_neck + 0.006, G[:, 2])
    return extra


def bodice_folds(C, cfg=None):
    """Soft bodice cloth folds: under-bust horizontal drag folds, bust-to-armpit tension folds, and corselet compression folds."""
    neck_m = (cfg or BASE_CHEST)["neck"]
    z_cord_ref = OFF_TOP_Z[0] if neck_m == "off_shoulder" else (float(C.B["Neck"][2]) + COLLAR_CORD_Z_OFF)

    def extra(G):
        a, h, bt = C.torso(G)
        nS, nH = C.M["nipS"], C.M["nipH"]
        cors_front = lerp(CORSET["dip"], CORSET["top"], sst(0.0, nS * 1.2, a))
        cors_top_h = lerp(cors_front, CORSET["back"], bt)
        d_cors = (h - cors_top_h) * nH
        above_cors = sst(0.0, BODICE_CORS_FADE, d_cors)
        below_collar_band = 1.0 - sst(z_cord_ref - COLLAR_SMOOTH_BAND - COLLAR_SMOOTH_FADE, z_cord_ref - COLLAR_SMOOTH_BAND, G[:, 2])
        front = 1.0 - bt

        o = np.zeros(len(G))
        for z_f, x_half, dep in BODICE_DRAG_FOLDS:
            o += front * _cloth_fold(G, (-x_half, z_f), (x_half, z_f), BODICE_FOLD_W, dep)
        for s in (1.0, -1.0):
            for p_a, p_b, w_t, dep_t in BODICE_TENSION_FOLDS:
                o += front * _cloth_fold(G, (s * p_a[0], p_a[1]), (s * p_b[0], p_b[1]), w_t, dep_t)
        for d_c, x_half, w_c, dep_c in BODICE_COMP_FOLDS:
            side_fade = 1.0 - sst(x_half * 0.65, x_half, a)
            o += front * side_fade * dep_c * np.exp(-(((d_cors - d_c) / w_c) ** 2))
        o = o * below_collar_band + BODICE_CHEST_EASE * sst(C.z(1.10), C.z(1.22), G[:, 2])
        return o * above_cors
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


class BodiceEdging(Deco):
    """Rolled piping Deco with light smoothing that preserves exact cut curves and rounded teardrop bottoms."""
    loops = ()

    def place(self):
        G, Nc = self.L.last
        tri, ba = np.array(self.tri), np.array(self.bary)
        p = (G[tri] * ba[:, :, None]).sum(1)
        n = (Nc[tri] * ba[:, :, None]).sum(1)
        for run in self.loops:
            for k in range(BODICE_RIM_PLACE_SMOOTH):
                wt = 0.5 if k % 2 == 0 else -0.51
                p[run] += wt * (0.5 * (p[np.roll(run, 1)] + p[np.roll(run, -1)]) - p[run])
            for _ in range(BODICE_RIM_NRM_SMOOTH):
                n[run] += 0.5 * (0.5 * (n[np.roll(run, 1)] + n[np.roll(run, -1)]) - n[run])
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = p[self.nx] - p[self.pv]
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t)
        V = np.array(self.v)
        i = V[:, 0].astype(int)
        return p[i] + t[i] * V[:, 1:2] + b[i] * V[:, 2:3] + n[i] * V[:, 3:4]


def bodice_edging(L, w, mat, step=BODICE_RIM_STEP, t=0.0015, z_min=None):
    """Smooth closed rolled gold band along bodice openings, evenly resampled in arc length with consistent loop side."""
    D = BodiceEdging(L)
    D.loops = []
    G0, N0 = L.base[:2]
    nb = {}
    for a, b in L.cl.hem_edges:
        nb.setdefault(a, []).append(b)
        nb.setdefault(b, []).append(a)
    seen = set()
    for v0 in nb:
        if v0 in seen:
            continue
        loop, prev, v = [v0], None, v0
        seen.add(v0)
        while True:
            nx = [x for x in nb[v] if x != prev and x not in seen]
            if not nx:
                break
            prev, v = v, nx[0]
            loop.append(v)
            seen.add(v)
        if len(loop) < 20 or v0 not in nb[v]:
            continue
        if z_min is not None and G0[loop, 2].max() <= z_min:
            continue
        P_sm = _resample_curve(G0[loop], step, closed=True)
        for k in range(BODICE_RIM_SMOOTH):
            wt = 0.5 if k % 2 == 0 else -0.51
            P_sm = P_sm + wt * (0.5 * (np.roll(P_sm, 1, 0) + np.roll(P_sm, -1, 0)) - P_sm)
        P = _resample_curve(P_sm, step, closed=True)
        run = []
        for p in P:
            loc, _, fi, _ = D.bvh.find_nearest(Vector(p))
            tri = L.cl.T[fi]
            run.append(len(D.tri))
            D.tri.append(tri)
            D.bary.append(bf.bary_of(D.G0, tri, np.array(loc)))
            D.pv.append(0)
            D.nx.append(0)
        m = len(run)
        for k, i in enumerate(run):
            D.pv[i], D.nx[i] = run[k - 1], run[(k + 1) % m]
        sg_vote = 0.0
        for k, i in enumerate(run):
            n = (N0[D.tri[i]] * D.bary[i][:, None]).sum(0)
            near = np.unique(L.cl.T[np.isin(L.cl.T, D.tri[i]).any(1)])
            sg_vote += float(np.cross(n, P[(k + 1) % m] - P[k - 1]) @ (G0[near].mean(0) - P[k]))
        sg = 1.0 if sg_vote >= 0.0 else -1.0
        prof = (
            (-sg * BODICE_RIM_INSET, BODICE_RIM_IN_SINK),
            (-sg * BODICE_RIM_INSET * 1.15, 0.0),
            (-sg * BODICE_RIM_INSET * 0.75, t * 0.65),
            (sg * w * 0.14, t),
            (sg * w * 0.55, t * 0.85),
            (sg * w, BODICE_RIM_OUT_SINK),
        )
        n_prof = len(prof)
        base = len(D.v)
        for i in run:
            for py, pz in prof:
                D.v.append((i, 0.0, py, pz))
        for k in range(m):
            a, b = base + n_prof * k, base + n_prof * ((k + 1) % m)
            ref = tuple(range(a, a + n_prof)) + tuple(range(b, b + n_prof))
            for r in range(n_prof):
                r1 = (r + 1) % n_prof
                q = (a + r, b + r, b + r1, a + r1) if sg > 0.0 else (a + r, a + r1, b + r1, b + r)
                D.f.append((q, mat, ref, True))
        D.loops.append(np.array(run))
    return D if D.loops else None


def corselet_bot_h(x_abs, is_front):
    """Bust-height fraction of the corselet's lower edge at lateral offset x_abs."""
    S = CORSET
    return S["bot"] + (S["point"] * np.exp(-(x_abs / 0.055) ** 2) if is_front else 0.0)


class CorseletLayer(cj.Even):
    """Cream leather corselet: stays >= CORSET_PROUD outside bodice and tracks bust crease across bust keys."""

    def __init__(self, *args, bodice=None, C=None, **kwargs):
        self.bodice = bodice
        self.C = C
        super().__init__(*args, **kwargs)

    def shape(self, P, NP):
        if P is self.skin.P0 and self.base is not None:
            return super().shape(P, NP)
        G_prev, wall = super().shape(P, NP)
        if self.bodice is None or self.bodice.last is None:
            return G_prev, wall
        G = G_prev.copy()
        G_bod, N_bod = self.bodice.last
        T_bod = self.bodice.cl.T
        bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G_bod], [tuple(t) for t in T_bod])

        bust_u = bust_fraction(self.skin, P)
        drop_w = np.zeros(len(G))
        if bust_u > 1e-4 and self.base is not None and self.C is not None:
            G0 = self.base[0]
            z_bot_r = self.C.z(CORSET["bot"] + CORSET["point"])
            z_top_r = self.C.z(CORSET["top"])
            v_frac = sst(z_bot_r, z_top_r, G0[:, 2])
            front_w = sst(0.08, -0.04, G0[:, 1] + self.C.M["hipf"])
            drop_w = v_frac * front_w
            G[:, 2] -= CORSET_BUST_DROP * bust_u * drop_w

        for k in range(len(G)):
            loc, _, fi, d = bvh_bod.find_nearest(Vector(G[k]))
            if loc is not None and d < 0.055:
                tri = T_bod[fi]
                nb = (N_bod[tri] * bf.bary_of(G_bod, tri, np.array(loc))[:, None]).sum(0)
                nb /= max(np.linalg.norm(nb), 1e-9)
                sd = float((G[k] - np.array(loc)) @ nb)
                target = np.array(loc) + nb * CORSET_PROUD
                if sd < CORSET_PROUD:
                    G[k] = target
                elif drop_w[k] > 1e-3:
                    G[k] = lerp(G[k], target, drop_w[k])

        Nc = bf.vnormals(G, self.cl.T)
        wall = G[self.bidx] - Nc[self.bidx] * (CORSET_PROUD + 0.0012)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


def cut_corselet(C):
    """Cream leather underbust-to-waist corselet SDF (no vertical lines or lacing)."""
    S = CORSET

    def d(P, w):
        a, h, bt = C.torso(P)
        nS, nH = C.M["nipS"], C.M["nipH"]
        front = lerp(S["dip"], S["top"], sst(0.0, nS * 1.2, a))
        top = lerp(front, S["back"], bt)
        bot = S["bot"] + S["point"] * np.exp(-(a / 0.055) ** 2) * (1 - bt)
        dd = np.minimum(top - h, h - bot) * nH
        return cl.no_limbs(dd, w)
    return d


def corselet_cords(cors):
    """Raised 4 mm round-section gold cords along both the top and bottom edges of the corselet."""
    D = cj.edging(cors, CORSET_CORD_R * 2.0, GOLD, step=0.007, t=CORSET_CORD_R)
    r = CORSET_CORD_R
    m_sec = 8
    angs = np.linspace(0.0, 2.0 * math.pi, m_sec, endpoint=False)
    D.v, D.f = [], []
    for run in D.loops:
        base = len(D.v)
        m = len(run)
        for i in run:
            for a in angs:
                D.v.append((int(i), 0.0, r * math.cos(a), 0.55 * r + r * math.sin(a)))
        for k in range(m):
            a0 = base + m_sec * k
            b0 = base + m_sec * ((k + 1) % m)
            ref = tuple(range(a0, a0 + m_sec)) + tuple(range(b0, b0 + m_sec))
            for q in range(m_sec):
                q1 = (q + 1) % m_sec
                D.f.append(((a0 + q, a0 + q1, b0 + q1, b0 + q), GOLD, ref, True))
    return D


def corselet_decor(cors, C, skin):
    """Central sculpted 3 cm gold flame anchored rigidly on the front center of the corselet above the tabard."""
    G, T = cors.base[0], cors.cl.T
    bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
    c = np.array((0.0, -C.M["hipf"]))
    zf = C.z(CORSET_FLAME_Z)
    hit = bvh.ray_cast(Vector((c[0], c[1], zf)), Vector((0.0, -1.0, 0.0)), 0.35)
    if hit[0] is None:
        return None
    p = np.array(hit[0])
    n = np.array(hit[1])
    tri_i = T[hit[2]]
    bary = bf.bary_of(G, tri_i, p)
    p0 = (G[tri_i] * bary[:, None]).sum(0)
    part = at_frame(flame_solid(CORSET_FLAME_H, CORSET_FLAME_THICK, GOLD), frame_at(n), p + n * 0.0008)
    F = cj.Free(cors, part[0], part[1], ride=True)
    F.tri = np.tile(tri_i[None], (len(part[0]), 1))
    F.bary = np.tile(bary[None], (len(part[0]), 1))
    F.p0 = np.tile(p0[None], (len(part[0]), 1))
    return F


def corselet_filigree(cors, C):
    """Two thin raised gold filigree S-curves on each side of the central corselet flame."""
    D = Deco(cors)
    G0, T0 = cors.base[0], cors.cl.T
    ax_y = -C.M["hipf"]
    us = np.linspace(0.0, 1.0, CORSET_FILIGREE_STEPS)
    n_sec = 6

    for sx in (-1.0, 1.0):
        curves = (
            (sx * (0.14 + 0.28 * us + 0.055 * np.sin(2.0 * math.pi * us)),
             0.435 + 0.160 * us + 0.018 * np.sin(2.0 * math.pi * us)),
            (sx * (0.34 + 0.30 * us - 0.055 * np.sin(2.0 * math.pi * us)),
             0.430 + 0.155 * us - 0.018 * np.sin(2.0 * math.pi * us)),
        )
        for angs, hs in curves:
            run = []
            for a, hv in zip(angs, hs):
                d_ray = Vector((math.sin(float(a)), -math.cos(float(a)), 0.0))
                z_v = float(C.z(float(hv)))
                hit = D.bvh.ray_cast(Vector((0.0, ax_y, z_v)) + d_ray * 0.35, -d_ray, 0.35)
                if hit[0] is not None:
                    loc, fi = hit[0], hit[2]
                else:
                    loc, _, fi, _ = D.bvh.find_nearest(Vector((0.0, ax_y, z_v)) + d_ray * 0.12)
                tri = T0[fi]
                idx = len(D.tri)
                D.tri.append(tri)
                D.bary.append(bf.bary_of(G0, tri, np.array(loc)))
                D.pv.append(idx)
                D.nx.append(idx)
                run.append(idx)
            m = len(run)
            for k, idx in enumerate(run):
                D.pv[idx] = run[max(0, k - 1)]
                D.nx[idx] = run[min(m - 1, k + 1)]
            base = len(D.v)
            for k, (idx, u) in enumerate(zip(run, us)):
                hw = CORSET_FILIGREE_HW * (0.45 + 0.55 * math.sin(math.pi * float(u)))
                tt = CORSET_FILIGREE_T * (0.55 + 0.45 * math.sin(math.pi * float(u)))
                for sy, sz in ((-hw, -0.0005), (-0.55 * hw, 0.75 * tt), (0.0, tt), (0.55 * hw, 0.75 * tt), (hw, -0.0005), (0.0, -0.0008)):
                    D.v.append((idx, 0.0, sy, sz))
            for k in range(m - 1):
                a0, b0 = base + n_sec * k, base + n_sec * (k + 1)
                ref = tuple(range(a0, a0 + n_sec)) + tuple(range(b0, b0 + n_sec))
                for q in range(n_sec):
                    q1 = (q + 1) % n_sec
                    D.f.append(((a0 + q, a0 + q1, b0 + q1, b0 + q), GOLD, ref, True))
            D.f.append((tuple(range(base, base + n_sec)), GOLD, tuple(range(base, base + n_sec + n_sec)), True))
            end0 = base + n_sec * (m - 1)
            D.f.append((tuple(range(end0, end0 + n_sec)), GOLD, tuple(range(end0 - n_sec, end0 + n_sec)), True))
    return D


class CollarAppliques(Deco):
    """Flat gold collar cord (3 mm) and 7 flame appliques anchored directly on the bodice across all bust keys."""

    def __init__(self, bodice):
        super().__init__(bodice)
        self.cord_paths = []
        self.v_tri = []
        self.v_bary = []
        self.v_off = []
        self.flame_start = 0
        self.flames = []
        self.part_ranges = []

    def _anchor(self, p):
        loc, _, fi, _ = self.bvh.find_nearest(Vector(p))
        tri = self.L.cl.T[fi]
        return tri, bf.bary_of(self.G0, tri, np.array(loc))

    def add_cord(self, pts, closed, r=COLLAR_CORD_R, center_off=COLLAR_CORD_CENTER_OFF, sec_n=COLLAR_CORD_SEC):
        if len(pts) < 2:
            return
        tris, barys = [], []
        for p in pts:
            tri, bary = self._anchor(p)
            tris.append(tri)
            barys.append(bary)
        vs = len(self.v)
        m = len(pts)
        for k in range(m):
            for _ in range(sec_n):
                self.v.append((0, 0.0, 0.0, 0.0))
                self.v_tri.append(tris[k])
                self.v_bary.append(barys[k])
                self.v_off.append(center_off)
        for k in range(m if closed else m - 1):
            a0 = vs + sec_n * k
            b0 = vs + sec_n * ((k + 1) % m)
            ref = tuple(range(a0, a0 + sec_n)) + tuple(range(b0, b0 + sec_n))
            for q in range(sec_n):
                q1 = (q + 1) % sec_n
                self.f.append(((a0 + q, a0 + q1, b0 + q1, b0 + q), GOLD, ref, True))
        if not closed:
            ref0 = tuple(range(vs, vs + 2 * sec_n))
            self.f.append((tuple(range(vs, vs + sec_n)), GOLD, ref0, True))
            end0 = vs + sec_n * (m - 1)
            ref1 = tuple(range(end0 - sec_n, end0 + sec_n))
            self.f.append((tuple(range(end0, end0 + sec_n)), GOLD, ref1, True))
        self.cord_paths.append((np.array(tris, int), np.array(barys, float), closed, sec_n, r, center_off, vs, len(self.v)))

    def add_flame(self, p_c, n_c, h, w, tilt=0.0, tag="collar_flame_0"):
        n_pts = COLLAR_FLAME_N
        ts = np.linspace(0.0, 2.0 * math.pi, n_pts, endpoint=False)
        raw_x = np.sin(ts) * (np.abs(np.sin(0.5 * ts)) ** COLLAR_FLAME_TIP_POW)
        norm_x = max(float(np.max(np.abs(raw_x))), 1e-9)
        out_2d = np.stack([(0.5 * w / norm_x) * raw_x, h * (0.05 + 0.50 * np.cos(ts))], 1)
        ct, st = math.cos(tilt), math.sin(tilt)
        rot = np.array([[ct, -st], [st, ct]])
        out_2d = out_2d @ rot.T
        bev_2d = out_2d * COLLAR_FLAME_BEVEL_SCALE
        mid_2d = out_2d * COLLAR_FLAME_MID_SCALE

        B = frame_at(n_c)
        x_ax, y_ax = B[:, 0], B[:, 1]
        out_anch = [self._anchor(p_c + x_ax * uv[0] + y_ax * uv[1]) for uv in out_2d]
        bev_anch = [self._anchor(p_c + x_ax * uv[0] + y_ax * uv[1]) for uv in bev_2d]
        mid_anch = [self._anchor(p_c + x_ax * uv[0] + y_ax * uv[1]) for uv in mid_2d]
        ctr_anch = self._anchor(p_c)

        base = len(self.v)
        # Layout: back_rim (n_pts), outer_rim (n_pts), bevel_rim (n_pts), mid_dome (n_pts), back_ctr (1), front_ctr (1)
        for anch_list, off_h in (
            (out_anch, COLLAR_FLAME_BACK_SINK),
            (out_anch, COLLAR_FLAME_RIM_H),
            (bev_anch, COLLAR_FLAME_THICK),
            (mid_anch, COLLAR_FLAME_THICK + COLLAR_FLAME_MID_DOME),
            ([ctr_anch], COLLAR_FLAME_BACK_SINK),
            ([ctr_anch], COLLAR_FLAME_THICK + COLLAR_FLAME_DOME),
        ):
            for tri, bary in anch_list:
                self.v.append((0, 0.0, 0.0, 0.0))
                self.v_tri.append(tri)
                self.v_bary.append(bary)
                self.v_off.append(off_h)

        b0 = base
        o0 = base + n_pts
        v0 = base + 2 * n_pts
        m0 = base + 3 * n_pts
        bc = base + 4 * n_pts
        fc = bc + 1
        ref_out = (bc,)
        ref_back = (fc,)
        for i in range(n_pts):
            i1 = (i + 1) % n_pts
            self.f.append(((bc, b0 + i1, b0 + i), GOLD, ref_back, False))
            self.f.append(((b0 + i, b0 + i1, o0 + i1, o0 + i), GOLD, ref_out, True))
            self.f.append(((o0 + i, o0 + i1, v0 + i1, v0 + i), GOLD, ref_out, True))
            self.f.append(((v0 + i, v0 + i1, m0 + i1, m0 + i), GOLD, ref_out, True))
            self.f.append(((m0 + i, m0 + i1, fc), GOLD, ref_out, True))
        self.flames.append((base, n_pts, out_2d.copy(), bev_2d.copy(), mid_2d.copy()))
        self.part_ranges.append((base, len(self.v), tag))

    def finish(self):
        self.v_tri = np.array(self.v_tri, int)
        self.v_bary = np.array(self.v_bary, float)
        self.v_off = np.array(self.v_off, float)
        return self

    def place(self):
        G, Nc = self.L.last
        V_out = np.zeros((len(self.v), 3))
        bvh_cur = BVHTree.FromPolygons([tuple(pt) for pt in G], [tuple(t) for t in self.L.cl.T]) if self.cord_paths else None
        for c_tri, c_bary, closed, sec_n, rad, c_off, vs, ve in self.cord_paths:
            p = (G[c_tri] * c_bary[:, :, None]).sum(1)
            n = (Nc[c_tri] * c_bary[:, :, None]).sum(1)
            m = len(p)
            for k in range(2 * COLLAR_CORD_SMOOTH):
                w = 0.5 if k % 2 == 0 else -0.51
                if closed:
                    p = p + w * (0.5 * (np.roll(p, 1, 0) + np.roll(p, -1, 0)) - p)
                elif m > 2:
                    p[1:-1] = p[1:-1] + w * (0.5 * (p[2:] + p[:-2]) - p[1:-1])
            for k in range(m):
                loc, _, fi, _ = bvh_cur.find_nearest(Vector(p[k]))
                if loc is not None:
                    loc_a = np.array(loc)
                    tri = self.L.cl.T[fi]
                    ns = unit((Nc[tri] * bf.bary_of(G, tri, loc_a)[:, None]).sum(0))
                    if float((p[k] - loc_a) @ ns) < 0.0:
                        p[k] = loc_a
            for _ in range(COLLAR_CORD_NRM_SMOOTH):
                if closed:
                    n = 0.5 * n + 0.25 * (np.roll(n, 1, 0) + np.roll(n, -1, 0))
                elif m > 2:
                    n[1:-1] = 0.5 * n[1:-1] + 0.25 * (n[2:] + n[:-2])
            n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
            tan = (np.roll(p, -1, 0) - np.roll(p, 1, 0)) if closed else np.gradient(p, axis=0)
            tan -= n * (tan * n).sum(1)[:, None]
            tan /= np.maximum(np.linalg.norm(tan, axis=1), 1e-12)[:, None]
            b = np.cross(n, tan)
            b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]
            angs = np.linspace(0.0, 2.0 * math.pi, sec_n, endpoint=False)
            for k in range(m):
                for q, a in enumerate(angs):
                    V_out[vs + k * sec_n + q] = p[k] + b[k] * (rad * math.cos(float(a))) + n[k] * (c_off + rad * math.sin(float(a)))
        if self.flame_start < len(self.v):
            f_tri = self.v_tri[self.flame_start:]
            f_bary = self.v_bary[self.flame_start:]
            pf = (G[f_tri] * f_bary[:, :, None]).sum(1)
            nf = (Nc[f_tri] * f_bary[:, :, None]).sum(1)
            nf /= np.maximum(np.linalg.norm(nf, axis=1), 1e-12)[:, None]
            for base, n_pts, out_2d, bev_2d, mid_2d in self.flames:
                loc_b = base - self.flame_start
                l_b0, l_o0, l_v0, l_m0 = loc_b, loc_b + n_pts, loc_b + 2 * n_pts, loc_b + 3 * n_pts
                l_bc = loc_b + 4 * n_pts
                g_b0, g_o0, g_v0, g_m0 = base, base + n_pts, base + 2 * n_pts, base + 3 * n_pts
                g_bc = base + 4 * n_pts
                g_fc = g_bc + 1
                p_ctr = pf[l_bc]
                n_avg = unit(nf[loc_b:l_bc + 2].mean(0))
                B = frame_at(n_avg)
                x_ax, y_ax = B[:, 0], B[:, 1]
                V_out[g_b0:g_b0 + n_pts] = pf[l_b0:l_b0 + n_pts] + nf[l_b0:l_b0 + n_pts] * COLLAR_FLAME_BACK_SINK
                V_out[g_bc] = p_ctr + n_avg * COLLAR_FLAME_BACK_SINK
                h_v0_max = float(((pf[l_v0:l_v0 + n_pts] - p_ctr) @ n_avg).max())
                h_m0_max = float(((pf[l_m0:l_m0 + n_pts] - p_ctr) @ n_avg).max())
                h_o0 = (pf[l_o0:l_o0 + n_pts] - p_ctr) @ n_avg
                for _ in range(COLLAR_FLAME_RIM_SMOOTH):
                    h_o0 = 0.5 * h_o0 + 0.25 * (np.roll(h_o0, 1) + np.roll(h_o0, -1))
                h_bod_max = max(float(h_o0.max()), h_v0_max, h_m0_max, 0.0)
                d_rim = max(float(h_o0.max()) + COLLAR_FLAME_RIM_H, h_bod_max + 0.0003, COLLAR_FLAME_RIM_FRAC * COLLAR_FLAME_THICK)
                d_top = max(COLLAR_FLAME_THICK, d_rim + COLLAR_FLAME_BEVEL_DROP, h_bod_max + COLLAR_FLAME_PLATEAU_CLEAR)
                d_rim = max(d_rim, COLLAR_FLAME_RIM_FRAC * d_top)
                V_out[g_o0:g_o0 + n_pts] = p_ctr + out_2d[:, 0:1] * x_ax + out_2d[:, 1:2] * y_ax + d_rim * n_avg
                V_out[g_v0:g_v0 + n_pts] = p_ctr + bev_2d[:, 0:1] * x_ax + bev_2d[:, 1:2] * y_ax + d_top * n_avg
                V_out[g_m0:g_m0 + n_pts] = p_ctr + mid_2d[:, 0:1] * x_ax + mid_2d[:, 1:2] * y_ax + (d_top + COLLAR_FLAME_MID_DOME) * n_avg
                V_out[g_fc] = p_ctr + (d_top + COLLAR_FLAME_DOME) * n_avg
        return V_out

    def weights(self, W_bod):
        return (W_bod[self.v_tri] * self.v_bary[:, :, None]).sum(1)


def _resample_curve(P, step, closed=True):
    P = np.asarray(P, float)
    Q = np.vstack([P, P[:1]]) if closed else P
    c = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))])
    n_pts = max(int(round(c[-1] / step)), 16)
    u = np.linspace(0.0, c[-1], n_pts, endpoint=not closed)
    return np.stack([np.interp(u, c, Q[:, k]) for k in range(3)], 1)


def collar_appliques(bodice, C, neck_mode):
    """3 mm round gold cord along collar bottom (or off-shoulder neckline top) + 7 flat 1.5 mm flame appliques on bodice."""
    D = CollarAppliques(bodice)
    G0, N0 = bodice.base[:2]
    bvh_bod = D.bvh
    ay = float(C.B["Neck"][1])
    zn = float(C.B["Neck"][2])

    # 1. 3 mm round gold cord
    cord_b0 = len(D.v)
    if neck_mode == "off_shoulder":
        nb = {}
        for a, b in bodice.cl.hem_edges:
            nb.setdefault(a, []).append(b)
            nb.setdefault(b, []).append(a)
        seen, loops = set(), []
        for v0 in nb:
            if v0 in seen:
                continue
            loop, prev, v = [v0], None, v0
            seen.add(v0)
            while True:
                nx = [x for x in nb[v] if x != prev and x not in seen]
                if not nx:
                    break
                prev, v = v, nx[0]
                loop.append(v)
                seen.add(v)
            if len(loop) >= 20:
                loops.append(loop)
        top_loop = max(loops, key=lambda lp: G0[lp, 2].mean())
        P_loop = _resample_curve(G0[top_loop], COLLAR_CORD_STEP, closed=True)
        for k in range(COLLAR_CORD_SMOOTH):
            w = 0.5 if k % 2 == 0 else -0.51
            P_loop = P_loop + w * (0.5 * (np.roll(P_loop, 1, 0) + np.roll(P_loop, -1, 0)) - P_loop)
        m_lp = len(P_loop)
        P_in = np.zeros_like(P_loop)
        for k in range(m_lp):
            loc, _, fi, _ = bvh_bod.find_nearest(Vector(P_loop[k]))
            tri = bodice.cl.T[fi]
            nrm = unit((N0[tri] * bf.bary_of(G0, tri, np.array(loc))[:, None]).sum(0))
            tan = P_loop[(k + 1) % m_lp] - P_loop[k - 1]
            near = np.unique(bodice.cl.T[np.isin(bodice.cl.T, tri).any(1)])
            in_dir = np.cross(nrm, tan)
            if in_dir @ (G0[near].mean(0) - P_loop[k]) < 0:
                in_dir = -in_dir
            in_dir = unit(in_dir)
            loc_in, _, _, _ = bvh_bod.find_nearest(Vector(P_loop[k] + in_dir * COLLAR_CORD_EDGE_INSET))
            P_in[k] = np.array(loc_in) if loc_in is not None else P_loop[k]
        D.add_cord(P_in, closed=True)
    else:
        z_col = zn + COLLAR_CORD_Z_OFF
        closed_cord = (neck_mode == "keyhole")
        a_start, a_end = (-math.pi, math.pi) if closed_cord else (0.0, 2.0 * math.pi)
        ang_grid = np.linspace(a_start, a_end, COLLAR_CORD_RING_N, endpoint=not closed_cord)
        runs, run = [], []
        for a in ang_grid:
            dir_v = Vector((math.sin(float(a)), -math.cos(float(a)), 0.0))
            hit = bvh_bod.ray_cast(Vector((0.0, ay, z_col)), dir_v, COLLAR_CORD_REACH)
            if hit[0] is not None:
                run.append(np.array(hit[0]))
            elif closed_cord:
                loc, _, _, _ = bvh_bod.find_nearest(Vector((0.0, ay, z_col)) + dir_v * COLLAR_CORD_FALLBACK_R)
                if loc is not None:
                    run.append(np.array(loc))
            else:
                if len(run) > 1:
                    runs.append(run)
                run = []
        if len(run) > 1:
            runs.append(run)
        if runs:
            best_run = max(runs, key=len)
            P_cord = _resample_curve(best_run, COLLAR_CORD_STEP, closed=closed_cord)
            D.add_cord(P_cord, closed=closed_cord)
    D.part_ranges.append((cord_b0, len(D.v), "collar_plate"))

    # 2. Seven flat gold flame appliques sewn on the bodice under the cord/neckline
    D.flame_start = len(D.v)
    is_ctr = COLLAR_FLAME_COUNT // 2

    def _hit_bodice_front(x_q, z_q):
        hit = bvh_bod.ray_cast(Vector((float(x_q), -0.45, float(z_q))), Vector((0.0, 1.0, 0.0)), 0.70)
        if hit[0] is not None:
            loc, fi = np.array(hit[0]), hit[2]
        else:
            loc_v, _, fi, _ = bvh_bod.find_nearest(Vector((float(x_q), ay - 0.08, float(z_q))))
            loc = np.array(loc_v)
        tri = bodice.cl.T[fi]
        nrm = unit((N0[tri] * bf.bary_of(G0, tri, loc)[:, None]).sum(0))
        return loc, nrm

    if neck_mode == "v":
        z_top_v = zn + COLLAR_H
        specs = []
        for idx_s in reversed(range(3)):
            zv = COLLAR_FLAME_V_ZS[idx_s]
            xv = -(float(v_half_width(zv, VNECK["z0"], z_top_v, VNECK["w"], VNECK["tip_r"])) + COLLAR_FLAME_V_X_PAD[idx_s])
            specs.append((xv, zv, COLLAR_FLAME_V_TILT))
        specs.append((0.0, VNECK["z0"] - COLLAR_FLAME_V_CENTER_DROP, 0.0))
        for idx_s in range(3):
            zv = COLLAR_FLAME_V_ZS[idx_s]
            xv = float(v_half_width(zv, VNECK["z0"], z_top_v, VNECK["w"], VNECK["tip_r"])) + COLLAR_FLAME_V_X_PAD[idx_s]
            specs.append((xv, zv, -COLLAR_FLAME_V_TILT))
    else:
        z_base = (OFF_TOP_Z[0] - COLLAR_FLAME_DROP_OFF[0]) if neck_mode == "off_shoulder" else (zn - COLLAR_FLAME_DROP_KEYHOLE[0])
        z_drop = COLLAR_FLAME_DROP_OFF[1] if neck_mode == "off_shoulder" else COLLAR_FLAME_DROP_KEYHOLE[1]
        specs = []
        for k in range(COLLAR_FLAME_COUNT):
            u = lerp(-1.0, 1.0, k / (COLLAR_FLAME_COUNT - 1))
            specs.append((COLLAR_FLAME_X_SPAN * u, z_base - z_drop * (u * u), -COLLAR_FLAME_TILT * u))

    for k, (xf, zf, tilt) in enumerate(specs):
        fh = COLLAR_FLAME_CENTER_H if k == is_ctr else COLLAR_FLAME_H
        fw = COLLAR_FLAME_CENTER_W if k == is_ctr else COLLAR_FLAME_W
        p_c, n_c = _hit_bodice_front(xf, zf)
        D.add_flame(p_c, n_c, fh, fw, tilt=tilt, tag="collar_flame_%d" % k)

    return D.finish()


def hang_tabard(C, skin, layer, hm, side_name, cfg):
    """Front (small 0.11 m, or knee/long 0.22 m) or back (knee/long 0.28 m) tapered pointed tabard hung under corselet."""
    ax, zs, ts, R = hm
    is_front = side_name == "front"
    is_small = cfg["tabard"] == "small"
    center_t = 0.0 if is_front else math.pi
    w_top = TABARD_SMALL_WIDTH if is_small else TABARD_WIDTH[side_name]
    bot_z = TABARD_BOT_Z[cfg["tabard"]] - (0.010 if not is_front else 0.0)
    tip_drop = TABARD_SMALL_TIP_DROP if is_small else TABARD_TIP_DROP
    nu = TABARD_NU
    nv = TABARD_NV[cfg["tabard"]]
    accent = cfg["accent"]
    mat_outer = (EMBLEM_SMALL_SLOTS[accent] if is_small else EMBLEM_SLOTS[accent]) if is_front else ACCENT_SLOTS[accent]

    V = np.zeros((nu, nv, 3))
    T_ = np.zeros((nu, nv))
    free = np.zeros((nu, nv))
    uv_outer = np.full((nu, nv, 3), -9.0)
    us = np.linspace(-1.0, 1.0, nu)
    for j in range(nv):
        v = j / (nv - 1)
        if is_small:
            hw = 0.5 * w_top * (1.0 - TABARD_SMALL_TAPER * sst(0.25, 1.0, v))
        else:
            # Gentle hip swell then clean taper toward the pointed V tip
            hw = 0.5 * w_top * (1.0 + 0.06 * sst(0.05, 0.45, v)) * (1.0 - 0.14 * sst(0.76, 1.0, v))
        for i, u in enumerate(us):
            top_ij = float(C.z(corselet_bot_h(abs(u) * 0.5 * w_top, is_front))) + TABARD_TUCK
            z_end = bot_z + tip_drop * (abs(u) ** 1.08)
            z = lerp(top_ij, z_end, v)
            drop = top_ij - z
            r0 = float(np.interp(math.remainder(center_t, 2 * math.pi), ts, R[np.argmin(np.abs(zs - z))], period=2 * math.pi))
            ease = lerp(TABARD_EASE[0], TABARD_EASE[1], float(sst(0.012, 0.09, drop)))
            flare = TABARD_FLARE * max(0.0, drop - 0.025)
            r_mid = max(r0 + ease + flare, 0.09)
            t = center_t + (u * hw) / r_mid
            tt = math.remainder(t, 2 * math.pi)
            r = float(np.interp(tt, ts, R[np.argmin(np.abs(zs - z))], period=2 * math.pi)) + ease + flare
            # Subtle vertical drape crease down the center
            r += 0.0024 * float(sst(0.04, 0.25, drop)) * math.cos(math.pi * u)
            V[i, j] = (ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z)
            T_[i, j] = tt
            free[i, j] = float(sst(0.03, 0.20, drop))
            if is_front:
                if is_small:
                    ws_cv, hs_cv = TABARD_SMALL_CANVAS
                    y_phys = hs_cv - 0.015 - drop
                    uv_outer[i, j] = (0.5 + (u * hw) / ws_cv, y_phys / hs_cv, 0.0)
                else:
                    if v <= 0.38:
                        y_m = lerp(0.78, 0.54, v / 0.38)
                    elif v <= 0.68:
                        y_m = lerp(0.54, 0.23, (v - 0.38) / 0.30)
                    else:
                        y_m = lerp(0.23, 0.03, (v - 0.68) / 0.32)
                    uv_outer[i, j] = (0.5 + 0.45 * u, y_m / TABARD_CANVAS[1], 0.0)

    N = gu.grid_normals(V)
    cen = np.array((ax[0], ax[1], 0.5 * (TABARD_TOP_Z + bot_z)))
    if ((V - cen) * N).sum() < 0:
        N = -N
    Vs, Fs, _ = gu.shell(V, N, TABARD_THICK, mat_outer, closed=False, inner=99)
    o = nu * nv
    Vs_out = Vs[:o].reshape(nu, nv, 3).copy()
    for i in range(nu):
        for j in range(nv):
            if (i == 0 or i == nu - 1 or j == nv - 1) and j > 0:
                tuck_w = float(sst(0.0, 2.0, float(j)))
                Vs_out[i, j] += N[i, j] * (TABARD_HEM_BAND * tuck_w)
    Vs[:o] = Vs_out.reshape(-1, 3)
    faces = []
    for q, m in Fs:
        js = [(k % o) % nv for k in q]
        is_ = [(k % o) // nv for k in q]
        inner = [k >= o for k in q]
        if max(js) == 0 and any(inner):
            continue        # no top rim under corselet
        if all(inner):
            m = SILK
        elif not any(inner):
            is_border = (min(is_) == 0) or (max(is_) == nu - 1) or (max(js) == nv - 1)
            m = GOLD_TRIM if is_border else mat_outer
        else:
            m = GOLD_TRIM
        faces.append((q, m))
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    faces = gr_outward(faces, Vs, Nn)

    uv_all = np.vstack([uv_outer.reshape(-1, 3), np.full((o, 3), -9.0)])
    free_all = np.tile(free.ravel(), 2)
    T_flat = T_.ravel()
    V_z = V[..., 2].ravel()

    gi = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    hip_joint = min(C.B["UpperLeg"][2], TABARD_TOP_Z - 0.025)
    ramp = sst(0.0, 0.11, hip_joint - V_z)
    share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_flat)) / 2.0) * ramp
    left = sst(-0.50, 0.50, np.sin(T_flat))

    F = cj.Free(layer, Vs, faces, free=free_all)
    F.uv = uv_all
    F.part_tag = "tabard"

    def weights(A):
        W = A[:o] * (1.0 - ramp)[:, None]
        for g_name, w_ in (("Hips", ramp - share), ("LeftUpperLeg", share * left), ("RightUpperLeg", share * (1.0 - left))):
            W[:, gi[g_name]] += w_
        return np.vstack([W, W])
    F.W = weights

    ax0, zs0, ts0, R0 = hm
    zi = np.clip((zs0[0] - V_z) / (zs0[0] - zs0[1]), 0, len(zs0) - 1.001)
    ti = (T_flat - ts0[0]) / (ts0[1] - ts0[0])
    i0, j0 = zi.astype(int), np.floor(ti).astype(int)
    fi, fj = zi - i0, ti - j0

    def shell(P, G_):
        D = cj.hang_map(C, skin, zs0[0], 0.16, layer, P=P, G=G_)[3] - R0
        at_ = lambda i, j: D[np.minimum(i, len(zs0) - 1), j % len(ts0)]      # noqa: E731
        d = (at_(i0, j0) * (1 - fi) * (1 - fj) + at_(i0 + 1, j0) * fi * (1 - fj)
             + at_(i0, j0 + 1) * (1 - fi) * fj + at_(i0 + 1, j0 + 1) * fi * fj)
        delta = np.stack([d * np.sin(T_flat), -d * np.cos(T_flat), np.zeros(len(d))], 1)
        return np.vstack([delta, delta])

    F.shell = shell
    return F


def arm_radius(skin, C, side, xs, phis):
    """Skin radius round the arm axis at x (T pose): UpperArm -> LowerArm -> Hand."""
    T = skin.T[(skin.P0[skin.T][:, :, 0] * side > 0.10).all(1) & (skin.warm[skin.T] > 0.20).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in T])
    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    R = np.zeros((len(phis), len(xs)))
    ok = np.zeros((len(phis), len(xs)), bool)
    A = np.zeros((len(xs), 3))
    for j, x in enumerate(xs):
        if x <= E[0]:
            A[j] = lerp(U, E, (x - U[0]) / (E[0] - U[0]))
        else:
            A[j] = lerp(E, H, (x - E[0]) / (H[0] - E[0]))
        A[j, 0] = side * x
        for i, f in enumerate(phis):
            hit = bvh.ray_cast(Vector(A[j]), Vector((0.0, math.sin(f), math.cos(f))), 0.12)
            if hit[0] is not None:
                R[i, j] = hit[3]
                ok[i, j] = True
        if ok[:, j].all():
            continue
        elif ok[:, j].any():
            good = np.flatnonzero(ok[:, j])
            R[~ok[:, j], j] = np.interp(phis[~ok[:, j]], phis[good], R[good, j], period=2 * math.pi)
        else:
            R[:, j] = 0.036
    for _ in range(3):
        R = 0.5 * R + 0.25 * (np.roll(R, 1, 0) + np.roll(R, -1, 0))
    return A, R


def sleeve_weights(skin, C, V, side):
    """Weights along a long sleeve: 100% UpperArm smoothly blending to 100% LowerArm past the elbow."""
    W = np.zeros((len(V), len(skin.groups)))
    mine = "Left" if side > 0 else "Right"
    up_i = skin.groups.index(mine + "UpperArm")
    lo_i = skin.groups.index(mine + "LowerArm")
    E_x = C.B["LowerArm"][0]
    fore = sst(E_x - 0.035, E_x + 0.035, np.abs(V[:, 0]))
    W[:, up_i] = 1.0 - fore
    W[:, lo_i] = fore
    return W


def sleeves(car, skin, C, cfg):
    """Sleeves (detached base, puff, bell, or none with gold armlets) + left-wrist prayer beads."""
    mode = cfg["sleeves"]
    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    if not hasattr(car, "part_map"):
        car.part_map = {}
    slv0 = len(car.V)

    if mode == "none":
        # Gold armlets on both upper arms
        x_arm = lerp(U[0], E[0], ARMLET_T)
        xs = np.linspace(x_arm - ARMLET_HALF_W, x_arm + ARMLET_HALF_W, 6)
        phis = np.linspace(-math.pi, math.pi, 32, endpoint=False)
        for side in (1, -1):
            A, R = arm_radius(skin, C, side, xs, phis)
            G = np.zeros((len(phis), len(xs), 3))
            for i, f in enumerate(phis):
                for j, x in enumerate(xs):
                    u = j / (len(xs) - 1)
                    ridge = 0.0014 * math.sin(math.pi * u) + 0.0016 * math.exp(-((f) / 0.35) ** 2) * math.sin(math.pi * u)
                    r = R[i, j] + 0.0022 + ridge
                    G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * r
            N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
            if ((G - A[None]) * N).sum() < 0:
                N = -N
            V, F, _ = gu.shell(G, N, ARMLET_THICK, GOLD, closed=True, inner=99)
            Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
            W = np.tile(group_w(skin, **{("Left" if side > 0 else "Right") + "UpperArm": 1.0}), (len(V), 1))
            a0 = len(car.V)
            car.put(V, gr_outward(F, V, Nn), W)
            car.part_ranges.append((a0, len(car.V), "armlet_L" if side > 0 else "armlet_R"))

    elif mode == "puff":
        S = SLEEVE_PUFF
        off_sh = cfg["neck"] == "off_shoulder"
        xa, xb, xc, xd, xe, xf = SLEEVE_OFF_PUFF["x"] if off_sh else S["x"]
        puff_amp = S["puff"][0]
        xs = np.concatenate([[xa], [xa + 0.4 * (xb - xa), xb, (xb + xc) / 2, xc],
                             np.linspace(xc, xd, S["rows"])[1:], [(xd + xe) / 2, xe, xe + 0.5 * (xf - xe), xf]])
        phis = np.linspace(-math.pi, math.pi, S["n"], endpoint=False)
        for side in (1, -1):
            A, R = arm_radius(skin, C, side, xs, phis)
            G = np.zeros((S["n"], len(xs), 3))
            for i, f in enumerate(phis):
                outer = 0.18 + 0.82 * (0.5 + 0.5 * math.cos(f)) ** 0.8
                for j, x in enumerate(xs):
                    u = np.clip((x - xc) / (xd - xc), 0.0, 1.0)
                    off = 0.0036 + puff_amp * outer * math.sin(math.pi * u ** 1.15) ** 0.72
                    ends = math.exp(-(u / 0.16) ** 2) + math.exp(-((1 - u) / 0.16) ** 2)
                    if 0 < u < 1:
                        off += 0.0055 * (0.35 + 0.65 * outer) * ends * math.sin(17 * f + 1.2 * math.sin(3 * f)) * min(1.0, 6 * u, 6 * (1 - u))
                        off += 0.0048 * outer * math.sin(math.pi * u) * math.sin(6 * f + 3.0 * u + 1.0 * math.sin(2 * f + side))
                    fr = np.clip((xb - x) / (xb - xa), 0, 1) + np.clip((x - xe) / (xf - xe), 0, 1)
                    off += fr * (0.0046 + 0.0030 * math.sin(13 * f + 0.8 * math.sin(4 * f)))
                    if xb - 1e-6 <= x <= xc + 1e-6 or xd - 1e-6 <= x <= xe + 1e-6:
                        off += 0.0010
                    G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * (R[i, j] + off)
            N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
            if ((G - A[None]) * N).sum() < 0:
                N = -N
            V, F, _ = gu.shell(G, N, SLEEVE_PUFF_THICK, LINEN, closed=True, inner=4)
            nv = len(xs)
            jb = {j for j, x in enumerate(xs) if xb - 1e-6 <= x < xc - 1e-6 or xd - 1e-6 <= x < xe - 1e-6}
            F2 = []
            for q, m in F:
                js = [k % nv for k in q]
                F2.append((q, GOLD_TRIM if min(js) in jb and max(js) == min(js) + 1 and max(q) < S["n"] * nv else m))
            F2 = gr_outward(F2, V, np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)]))
            W = gr.nearest_w(skin, V, side)
            for k, g in enumerate(skin.groups):
                if "UpperArm" not in g:
                    W[:, k] = 0.0
            W[W.sum(1) < 1e-3, skin.groups.index(("Left" if side > 0 else "Right") + "UpperArm")] = 1.0
            W /= W.sum(1)[:, None]
            car.put(V, F2, W)

    else:
        # detached (base) or bell sleeves: flared to wrist, gold cuff, and gold top band when detached/off_shoulder
        xb, xc = E[0] + SLEEVE_FLARE_START, H[0] - SLEEVE_END_IN
        top_band = (mode == "detached") or (cfg["neck"] == "off_shoulder")
        if mode == "detached":
            xa = lerp(U[0], E[0], SLEEVE_DETACHED_T)
            xs = np.concatenate([
                [xa, xa + 0.5 * SLEEVE_BAND_LEN, xa + SLEEVE_BAND_LEN],
                np.linspace(xa + SLEEVE_BAND_LEN, xb, 6, endpoint=False)[1:],
                np.linspace(xb, xc - SLEEVE_CUFF_LEN, SLEEVE_ROWS - 12, endpoint=False),
                np.linspace(xc - SLEEVE_CUFF_LEN, xc, 5),
            ])
        elif cfg["neck"] == "off_shoulder":
            xa = U[0] + SLEEVE_OFF_START
            xs = np.concatenate([
                [xa, xa + 0.5 * SLEEVE_BAND_LEN, xa + SLEEVE_BAND_LEN],
                np.linspace(xa + SLEEVE_BAND_LEN, xb, 7, endpoint=False)[1:],
                np.linspace(xb, xc - SLEEVE_CUFF_LEN, SLEEVE_ROWS - 12, endpoint=False),
                np.linspace(xc - SLEEVE_CUFF_LEN, xc, 5),
            ])
        else:
            xa = U[0] + SLEEVE_START
            xs = np.concatenate([
                np.linspace(xa, xb, 9, endpoint=False),
                np.linspace(xb, xc - SLEEVE_CUFF_LEN, SLEEVE_ROWS - 12, endpoint=False),
                np.linspace(xc - SLEEVE_CUFF_LEN, xc, 5),
            ])
        phis = np.linspace(-math.pi, math.pi, SLEEVE_N, endpoint=False)
        nv = len(xs)
        thick_row = lerp(SLEEVE_THICK[0], SLEEVE_THICK[1], sst(nv - 8, nv - 4, np.arange(nv)))
        for side in (1, -1):
            A, R = arm_radius(skin, C, side, xs, phis)
            G = np.zeros((SLEEVE_N, nv, 3))
            free_grid = np.zeros((SLEEVE_N, nv))
            for i, f in enumerate(phis):
                outer = 0.22 + 0.78 * (0.5 + 0.5 * math.cos(f))
                for j, x in enumerate(xs):
                    s = max(0.0, (x - xb) / (xc - xb))
                    tuck = lerp(SLEEVE_TOP_TUCK, 0.0052, float(sst(xa, xa + 0.030, x)))
                    band_lift = SLEEVE_BAND_LIFT * (1.0 if j == 1 else 0.4) if (top_band and j < 2) else 0.0
                    cuff_lift = SLEEVE_CUFF_LIFT * float(sst(xc - SLEEVE_CUFF_LEN - 0.004, xc - SLEEVE_CUFF_LEN + 0.006, x))
                    wrist_roll = SLEEVE_WRIST_ROLL * float(sst(xc - SLEEVE_WRIST_ROLL_W, xc, x))
                    bell = (s ** 1.40) * (SLEEVE_BELL[0] + SLEEVE_BELL[1] * outer)
                    wave = 0.5 + 0.5 * math.sin(SLEEVE_BELL_FOLDS * f + side * SLEEVE_BELL_PHASE + side * SLEEVE_BELL_TWIST * s)
                    fold = SLEEVE_BELL_FOLD * (s ** 1.10) * lerp(SLEEVE_BELL_OUTER_MIN, 1.0, outer) * (wave ** SLEEVE_BELL_FOLD_POW)
                    G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * (R[i, j] + tuck + band_lift + cuff_lift + wrist_roll + bell + fold)
                    free_grid[i, j] = float(sst(0.18, 0.90, s))
            N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
            if ((G - A[None]) * N).sum() < 0:
                N = -N
            G_in = G - N * thick_row[None, :, None]
            V = np.vstack([G.reshape(-1, 3), G_in.reshape(-1, 3)])
            o = SLEEVE_N * nv
            idx = lambda i, j: (i % SLEEVE_N) * nv + j      # noqa: E731
            cuff_j0 = nv - 5
            F = []
            for i in range(SLEEVE_N):
                for j in range(nv - 1):
                    q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                    is_top_band = top_band and j < 2
                    is_cuff = j >= cuff_j0
                    m = GOLD_TRIM if (is_top_band or is_cuff) else LINEN
                    F.append((q, m))
                    if j >= cuff_j0 - 2:
                        F.append((tuple(o + k for k in q[::-1]), SILK))
            Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
            F = gr_outward(F, V, Nn)
            for i in range(SLEEVE_N):
                q_top = (idx(i, 0), idx(i + 1, 0), o + idx(i + 1, 0), o + idx(i, 0))
                d_top = G[i, 0] - G[i, 1]
                if np.cross(V[q_top[1]] - V[q_top[0]], V[q_top[2]] - V[q_top[0]]) @ d_top < 0:
                    q_top = q_top[::-1]
                F.append((q_top, GOLD_TRIM if top_band else LINEN))
                q_bot = (idx(i, nv - 1), idx(i + 1, nv - 1), o + idx(i + 1, nv - 1), o + idx(i, nv - 1))
                d_bot = G[i, nv - 1] - G[i, nv - 2]
                if np.cross(V[q_bot[1]] - V[q_bot[0]], V[q_bot[2]] - V[q_bot[0]]) @ d_bot < 0:
                    q_bot = q_bot[::-1]
                F.append((q_bot, GOLD_TRIM))
            # Keep only vertices used by faces
            used = sorted({k for q, _ in F for k in q})
            mp = {old: new for new, old in enumerate(used)}
            Vc = V[used]
            Fc = [(tuple(mp[k] for k in q), m) for q, m in F]
            fr_all = np.tile(free_grid.ravel(), 2)[used]
            Wc = sleeve_weights(skin, C, Vc, side)
            b_slv = len(car.V)
            car.put(Vc, Fc, Wc, free=fr_all)
            if top_band:
                band_tag = "sleeve_top_band_L" if side > 0 else "sleeve_top_band_R"
                for old in used:
                    if old < o and (old % o) % nv <= 2:
                        car.part_map[b_slv + mp[old]] = band_tag

    # Prayer beads (seven gold beads) on the left wrist (side = +1)
    side = 1
    p_w, ax_w = cl.limb_point(C, "LowerArm", "Hand", BEADS_S, side)
    xs_b = np.array([abs(p_w[0])])
    phis_b = np.linspace(-math.pi, math.pi, 24, endpoint=False)
    _, R_w = arm_radius(skin, C, side, xs_b, phis_b)
    ring_pts = np.array([p_w + np.array((0.0, math.sin(f), math.cos(f))) * (R_w[i, 0] + BEADS_CLEAR) for i, f in enumerate(phis_b)] + [p_w + np.array((0.0, math.sin(phis_b[0]), math.cos(phis_b[0]))) * (R_w[0, 0] + BEADS_CLEAR)])
    cv, cf, co = gr.tube(ring_pts, 0.0014, 6, cap=False)
    w_wrist = group_w(skin, LeftLowerArm=0.88, LeftHand=0.12)
    car.put(cv, gr.face_out([(q, GOLD) for q in cf], cv, co), np.tile(w_wrist, (len(cv), 1)))
    for k in range(BEADS_COUNT):
        f = -math.pi + 2 * math.pi * k / BEADS_COUNT
        r_b = float(np.interp(f, phis_b, R_w[:, 0], period=2 * math.pi)) + BEADS_CLEAR
        bp = p_w + np.array((0.0, math.sin(f), math.cos(f))) * r_b
        bv, bf_ = gr.ico(bp, BEADS_R, sub=2)
        car.knob(bp, bv, [(q, GOLD) for q in bf_], w_wrist)
    if len(car.V) > slv0:
        car.part_ranges.insert(0, (slv0, len(car.V), "sleeves"))


def on_skin(skin, pts, h, front):
    """Points (x, z) laid on the skin from the front or the back, h over it: path and normals."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    s = -1 if front else 1
    P, N = [], []
    for x, z in pts:
        hit = bvh.ray_cast(Vector((x, s * 0.5, z)), Vector((0, -s, 0)), 0.8)
        P.append(np.array(hit[0]) if hit[0] is not None else np.array((x, s * 0.08, z)))
        N.append(np.array(hit[1]) if hit[0] is not None else np.array((0.0, s, 0.0)))
    P, N = np.array(P), np.array(N)
    for _ in range(4):
        P[1:-1] = 0.5 * P[1:-1] + 0.25 * (P[2:] + P[:-2])
        N[1:-1] = 0.5 * N[1:-1] + 0.25 * (N[2:] + N[:-2])
    N /= np.linalg.norm(N, axis=1)[:, None]
    return P + N * h, N


class StolePad(gr.Pad):
    """Unified 5-column upper stole over the bodice, clamped within [STOLE_EASE_TOP, STOLE_MAX_GAP] and tucked inside corselet."""

    def __init__(self, layer, cors=None):
        super().__init__(layer)
        self.cors = cors

    def place(self):
        V = super().place()
        G, N = self.L.last
        is_basis = self.L.base is None or np.abs(G - self.L.base[0]).max() < 1e-6
        if not is_basis:
            T = self.L.cl.T
            bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
            for k in range(len(V)):
                loc, _, f, d = bvh.find_nearest(Vector(V[k]))
                if loc is not None and d < 0.06:
                    t_v = T[f]
                    nb = (N[t_v] * bf.bary_of(G, t_v, np.array(loc))[:, None]).sum(0)
                    nb /= max(np.linalg.norm(nb), 1e-9)
                    sd = float((V[k] - np.array(loc)) @ nb)
                    target = min(max(sd, float(self.oa[k])), STOLE_MAX_GAP)
                    V[k] = np.array(loc) + nb * target
        if self.cors is not None and self.cors.last is not None:
            Gc, Nc = self.cors.last
            Tc = self.cors.cl.T
            bvh_c = BVHTree.FromPolygons([tuple(p) for p in Gc], [tuple(t) for t in Tc])
            cors_z_max = float(Gc[Gc[:, 1] < 0.0, 2].max())
            for k in range(len(V)):
                if V[k, 2] < cors_z_max + 0.002:
                    loc, _, f, d = bvh_c.find_nearest(Vector(V[k]), 0.025)
                    if loc is not None:
                        tc = Tc[f]
                        nc = (Nc[tc] * bf.bary_of(Gc, tc, np.array(loc))[:, None]).sum(0)
                        nc /= max(np.linalg.norm(nc), 1e-9)
                        sd = float((V[k] - np.array(loc)) @ nc)
                        if sd > -0.0018:
                            V[k] = np.array(loc) - nc * 0.0018
        return V


def stole_parts(C, skin, bodice, car, cors, hm, cfg):
    """Long liturgical stole in the accent colour over both shoulders, tucked under the corselet, hanging over the front skirt."""
    accent = cfg["accent"]
    mat_ac = ACCENT_SLOTS[accent]
    is_off = cfg["neck"] == "off_shoulder"
    z_top = C.B["Neck"][2] - 0.022
    z_bot_up = C.z(CORSET["top"]) - CORSET_BUST_DROP - 0.012
    z_mid = OFF_TOP_Z[0] - 0.006

    # Unified 5-column upper stole over bodice (clears bodice by >= STOLE_EASE_TOP so zero white edge dots poke through)
    G_bod, T_bod = bodice.base[0], bodice.cl.T
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G_bod], [tuple(t) for t in T_bod])
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])

    pad = StolePad(bodice, cors=cors)
    z_pad_hi = z_mid if is_off else z_top
    xs = np.linspace(-0.5 * STOLE_W, 0.5 * STOLE_W, 5)
    col_off = np.array([STOLE_EASE_TOP, STOLE_EASE_TOP + 0.0005, STOLE_EASE_TOP + 0.0010,
                        STOLE_EASE_TOP + 0.0005, STOLE_EASE_TOP])
    for side in (1, -1):
        zs = np.linspace(z_pad_hi, z_bot_up, STOLE_ROWS)
        rows = []
        for z in zs:
            row = []
            for dx in xs:
                x = side * STOLE_X + dx
                hit = bvh_bod.ray_cast(Vector((x, -0.45, z)), Vector((0.0, 1.0, 0.0)), 0.7)
                row.append(None if hit[0] is None else np.array(hit[0]))
            if all(q is not None for q in row):
                rows.append(np.array(row))
        if len(rows) >= 3:
            P = np.stack(rows)
            off = np.tile(col_off, (len(P), 1))
            f0 = len(pad.f)
            pad.grid(P, off, mat_ac, even=6)
            for fi in range(f0, len(pad.f)):
                if (fi - f0) % 4 in (0, 3):
                    q, _, ref, s = pad.f[fi]
                    pad.f[fi] = (q, GOLD_TRIM, ref, s)

        # In off_shoulder, the upper collarbone section above OFF_TOP_Z rides skin via dedicated stole_car
        if is_off:
            zs_u = np.linspace(z_top, z_mid - 0.002, 12)
            u_rows = []
            for z in zs_u:
                row = []
                for dx in xs:
                    x = side * STOLE_X + dx
                    hit = bvh_skin.ray_cast(Vector((x, -0.45, z)), Vector((0.0, 1.0, 0.0)), 0.7)
                    row.append(None if hit[0] is None else np.array(hit[0]) + np.array(hit[1]) * STOLE_EASE_TOP)
                if all(q is not None for q in row):
                    u_rows.append(np.array(row))
            if len(u_rows) >= 2:
                Gu = np.transpose(np.stack(u_rows), (1, 0, 2))      # (5, nv, 3)
                for _ in range(COLLAR_CORD_NRM_SMOOTH):
                    Gu[:, 1:-1] = 0.5 * Gu[:, 1:-1] + 0.25 * (Gu[:, 2:] + Gu[:, :-2])
                Nu = gu.grid_normals(Gu)
                if (Nu[..., 1]).mean() > 0:
                    Nu = -Nu
                Vu, Fu, _ = gu.shell(Gu, Nu, STOLE_THICK, mat_ac, closed=False, inner=99)
                ou = Gu.shape[0] * Gu.shape[1]
                Fu2 = []
                for q, m in Fu:
                    is_ = [(k % ou) // Gu.shape[1] for k in q]
                    inner = [k >= ou for k in q]
                    if all(inner):
                        m = SILK
                    elif not any(inner):
                        m = GOLD_TRIM if (min(is_) == 0 or max(is_) == Gu.shape[0] - 1) else mat_ac
                    else:
                        m = GOLD_TRIM
                    Fu2.append((q, m))
                Fu2 = gr_outward(Fu2, Vu, np.vstack([Nu.reshape(-1, 3), -Nu.reshape(-1, 3)]))
                Wu = gr.nearest_w(skin, Vu)
                car.put(Vu, Fu2, Wu)
    pad.bind()

    # Hanging lower stole tails below the corselet (carried on cors/hm with libre for Unity Cloth)
    ax, zs_hm, ts_hm, R_hm = hm
    tails = []
    for side in (1, -1):
        nu_s, nv_s = 7, 16
        V = np.zeros((nu_s, nv_s, 3))
        T_ = np.zeros((nu_s, nv_s))
        free = np.zeros((nu_s, nv_s))
        us = np.linspace(-1.0, 1.0, nu_s)
        for j in range(nv_s):
            v = j / (nv_s - 1)
            for i, u in enumerate(us):
                top_ij = float(C.z(corselet_bot_h(abs(side * STOLE_X + u * 0.5 * STOLE_W), True))) + TABARD_TUCK
                z_end = STOLE_BOT_Z + 0.022 * abs(u)
                z = lerp(top_ij, z_end, v)
                drop = top_ij - z
                ease = lerp(STOLE_EASE_HANG[0], STOLE_EASE_HANG[1], float(sst(0.012, 0.09, drop))) + TABARD_FLARE * max(0.0, drop - 0.02)
                t_c = math.asin(np.clip(side * STOLE_X / 0.13, -0.9, 0.9))
                r0 = float(np.interp(t_c, ts_hm, R_hm[np.argmin(np.abs(zs_hm - z))], period=2 * math.pi)) + ease
                t = (side * STOLE_X + u * 0.5 * STOLE_W) / max(r0, 0.09)
                r = float(np.interp(math.remainder(t, 2 * math.pi), ts_hm, R_hm[np.argmin(np.abs(zs_hm - z))], period=2 * math.pi)) + ease
                V[i, j] = (ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z)
                T_[i, j] = math.remainder(t, 2 * math.pi)
                free[i, j] = float(sst(0.03, 0.22, drop))
        N = gu.grid_normals(V)
        cen = np.array((ax[0], ax[1], 0.5 * (TABARD_TOP_Z + STOLE_BOT_Z)))
        if ((V - cen) * N).sum() < 0:
            N = -N
        Vs, Fs, _ = gu.shell(V, N, STOLE_THICK, mat_ac, closed=False, inner=99)
        o = nu_s * nv_s
        faces = []
        for q, m in Fs:
            js = [(k % o) % nv_s for k in q]
            is_ = [(k % o) // nv_s for k in q]
            inner = [k >= o for k in q]
            if max(js) == 0 and any(inner):
                continue
            if all(inner):
                m = SILK
            elif not any(inner):
                m = GOLD_TRIM if (min(is_) == 0 or max(is_) == nu_s - 1 or max(js) == nv_s - 1) else mat_ac
            else:
                m = GOLD_TRIM
            faces.append((q, m))
        Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
        faces = gr_outward(faces, Vs, Nn)
        gi = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
        T_flat = T_.ravel()
        V_z = V[..., 2].ravel()
        ramp = sst(0.0, 0.11, min(C.B["UpperLeg"][2], TABARD_TOP_Z - 0.025) - V_z)
        share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_flat)) / 2.0) * ramp
        leg_k = 1.0 if side > 0 else 0.0
        F = cj.Free(cors, Vs, faces, free=np.tile(free.ravel(), 2))
        F.colgante_ranges = [(0, len(Vs), 3.0)]

        def weights(A, ramp=ramp, share=share, leg_k=leg_k):
            W = A[:o] * (1.0 - ramp)[:, None]
            W[:, gi["Hips"]] += ramp - share
            W[:, gi["LeftUpperLeg"]] += share * leg_k
            W[:, gi["RightUpperLeg"]] += share * (1.0 - leg_k)
            return np.vstack([W, W])
        F.W = weights
        tails.append(F)
    pad.part_tag = "stole"
    for tf in tails:
        tf.part_tag = "stole"
    return pad, tails


def half_cape(car, skin, C, body, rig, cfg):
    """Real half cape from collar & right shoulder (-X), over right arm and back, down to hip at side and mid thigh at back."""
    S = CAPE
    hc0 = len(car.V)
    accent = cfg["accent"]
    mat_ac = ACCENT_SLOTS[accent]
    P = gu.posed(body, rig, fp.arms_down)
    M = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()
    low = (skin.warm > 0.5) & (P[:, 2] < S["arm_cut_z"])
    polys, pts = [tuple(t) for t in skin.T if not low[t].any()], [tuple(p) for p in P]
    bvh = BVHTree.FromPolygons(pts, polys)
    c = np.array(S["c"])
    zs = np.arange(1.445, 0.66, -0.004)
    ts = np.linspace(S["t"][0], S["t"][1], S["nu"])
    R = np.zeros((len(zs), len(ts)))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            d = Vector((math.sin(t), -math.cos(t), 0))
            hit = bvh.ray_cast(Vector((c[0], c[1], z)) + d * 0.45, -d, 0.45)
            R[i, j] = 0.45 - hit[3] if hit[0] is not None else 0.0
            if i:
                R[i, j] = max(R[i, j], R[i - 1, j] - 0.0002)
    for _ in range(10):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], (R[:, 2:] + R[:, :-2]) / 2)
    for _ in range(6):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], 0.5 * R[:, 1:-1] + 0.25 * (R[:, 2:] + R[:, :-2]))
        R[1:-1] = np.maximum(R[1:-1], (R[2:] + R[:-2]) / 2)
    R = R + S["ease"]
    nu, nv = len(ts), S["nv"]
    hemx = S["hem_x"], S["hem"]
    vs = np.linspace(0, 1, 181)
    prof = np.zeros((nu, 181, 2))
    col_len = np.zeros(nu)
    for j in range(nu):
        x = j / (nu - 1)
        hem = np.interp(x, *hemx) + 0.016 * abs(math.sin(math.pi * 2.0 * x + 0.25))
        sel = zs >= hem - 0.004
        pr = np.stack([R[sel, j], zs[sel]], 1)
        pr = pr[int(np.argmax((pr[:, 0] >= S["r0"]) | (pr[:, 1] <= 1.372))):]
        q = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(pr, axis=0).T))])
        col_len[j] = max(float(q[-1]), 0.12)
        prof[j] = np.stack([np.interp(vs * q[-1], q, pr[:, k]) for k in (0, 1)], 1)
    G = np.zeros((nu, nv, 3))
    for j in range(nu):
        x = j / (nu - 1)
        L = col_len[j]
        vv = np.concatenate([np.linspace(0, 1.0 - S["strip_v"] / L, nv - 1), [1.0]])
        for k, v in enumerate(vv):
            t = lerp(ts[0] + S["sweep"][0] * sst(0.02, 0.38, v), ts[-1] + S["sweep"][1] * (v ** 1.15), x)
            f = np.clip((t - ts[0]) / (ts[-1] - ts[0]) * (nu - 1), 0.0, nu - 1.0001)
            i = int(f)
            vi = min(int(round(v * 180)), 180)
            r_, z_ = lerp(prof[i, vi], prof[i + 1, vi], f - i)
            r_ += S["flare"] * (v ** 1.35) + 0.0020 * (1.0 - sst(0.0, 0.12, v))
            G[j, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)

    def normals(G_):
        N_ = gu.grid_normals(G_)
        return N_ if ((G_ - np.array((c[0], c[1], 1.12))) * N_).sum() > 0 else -N_

    def out_of(G_, h):
        e = np.zeros((nu, nv))
        for i in range(nu):
            for k in range(nv):
                loc, nn, _, d = bvh.find_nearest(Vector(G_[i, k]))
                if d < 0.055:
                    e[i, k] = np.clip(h - (G_[i, k] - np.array(loc)) @ np.array(nn), 0, 0.008)
        for q in range(9):
            a = np.pad(e, 1, mode="edge")
            m = 0.25 * (a[2:, 1:-1] + a[:-2, 1:-1] + a[1:-1, 2:] + a[1:-1, :-2])
            e = np.maximum(e, m) if q < 5 else 0.5 * e + 0.5 * m
        return G_ + normals(G_) * e[..., None]

    for _ in range(4):
        for _ in range(4):
            H = G.copy()
            H[1:-1, 1:-2] = 0.4 * G[1:-1, 1:-2] + 0.15 * (G[2:, 1:-2] + G[:-2, 1:-2] + G[1:-1, 2:-1] + G[1:-1, :-3])
            G = H
            G[0, 1:-1] = 0.5 * G[0, 1:-1] + 0.25 * (G[0, 2:] + G[0, :-2])
            G[-1, 1:-1] = 0.5 * G[-1, 1:-1] + 0.25 * (G[-1, 2:] + G[-1, :-2])
            G[1:-1, 0] = 0.5 * G[1:-1, 0] + 0.25 * (G[2:, 0] + G[:-2, 0])
        G = out_of(G, 0.0090)
    N = normals(G)
    x_m, v_m = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing="ij")
    fold = 0.5 + 0.5 * np.sin(2 * math.pi * 5.0 * (x_m + 0.018 * np.sin(5.0 * x_m * math.pi)) + 0.9 * np.sin(3.1 * v_m))
    amp = 0.0140 * sst(0.14, 0.95, v_m)
    G = G + N * (amp * fold ** 1.4)[..., None]
    G = out_of(G, 0.0070)
    N = normals(G)

    W = cl.nearest_weights(skin, P, G.reshape(-1, 3))
    Ru = skin.groups.index("RightUpperArm")
    chest_g = [i for i, g in enumerate(skin.groups) if g in ("Chest", "UpperChest", "Spine")]
    for i, g in enumerate(skin.groups):
        if i != Ru and (g.startswith("Right") and ("Arm" in g or "Hand" in g or any(f in g for f in cl.FINGERS)) or "Leg" in g or g == "Hips"):
            W[:, Ru if "Leg" not in g and g != "Hips" else chest_g[0]] += W[:, i]
            W[:, i] = 0.0
        elif g.startswith("Left"):
            W[:, chest_g[-1]] += W[:, i]
            W[:, i] = 0.0
    W = W.reshape(nu, nv, -1)
    # Softly follow right upper arm at shoulder while fading cleanly into chest/back down the drape
    drop_arm = W[..., Ru] * (1.0 - S["arm_w_max"] * (1.0 - sst(0.14, 0.36, v_m)))
    W[..., Ru] -= drop_arm
    W[..., chest_g[-1]] += drop_arm
    for _ in range(40):
        a = np.pad(W, ((1, 1), (1, 1), (0, 0)), mode="edge")
        W = 0.4 * W + 0.15 * (a[2:, 1:-1] + a[:-2, 1:-1] + a[1:-1, 2:] + a[1:-1, :-2])
    W = W / W.sum(2)[..., None]

    V, F, _ = gu.shell(G, N, S["t_thick"], mat_ac, closed=False)
    o = nu * nv
    F2 = []
    for q, m in F:
        inner = [k_ >= o for k_ in q]
        js, is_ = [(k_ % o) % nv for k_ in q], [(k_ % o) // nv for k_ in q]
        if all(inner):
            m = SILK
        elif not any(inner):
            m = GOLD_TRIM if (min(js) >= nv - 2 or min(is_) == 0 and max(is_) == 1 or min(is_) == nu - 2 or min(js) == 0 and max(js) == 1) else mat_ac
        else:
            m = GOLD_TRIM
        F2.append((q, m))
    for (a, b), w in (((0, 1), S["side_trim"]), ((nu - 1, nu - 2), S["side_trim"])):
        d = V[b * nv:(b + 1) * nv] - V[a * nv:(a + 1) * nv]
        V[b * nv:(b + 1) * nv] = V[a * nv:(a + 1) * nv] + d / np.linalg.norm(d, axis=1)[:, None] * w
        V[o + b * nv:o + (b + 1) * nv] = V[b * nv:(b + 1) * nv] - N[b] * S["t_thick"]
    W2 = np.tile(W.reshape(-1, W.shape[2]), (2, 1))
    free = np.tile(sst(0.12, 0.90, v_m).ravel(), 2)
    car.put(gu.unpose(V, W2, M), gr_outward(F2, V, np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])), W2, free=free)

    # Gold flame brooch on front collarbone corner of the half cape
    p = G[3, 1] + N[3, 1] * 0.0025
    n = unit(N[3, 1] + np.array((0.0, -0.60, 0.15)))
    Wp = W[3, 1]
    br_r = CAPE_BROOCH["r"]
    brooch = join([stack([(-0.0010, ngon(br_r, 22)), (0.0024, ngon(br_r * 0.94, 22)), (0.0036, ngon(br_r * 0.68, 22))], GOLD),
                   shift(flame_solid(CAPE_BROOCH["h_flame"], CAPE_BROOCH["thick"], GOLD), (0.0, 0.0, 0.0032))])
    part = at_frame(brooch, frame_at(n), p)
    V1 = gu.unpose(part[0], np.tile(Wp, (len(part[0]), 1)), M)
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    br0 = len(car.V)
    car.knob(gu.unpose(p[None], Wp[None], M)[0], V1, part[1], Wp)
    car.part_ranges.append((hc0, br0, "cape"))
    car.part_ranges.append((br0, len(car.V), "cape_brooch"))


def prayer_book():
    """Small prayer book with crimson leather cover, gold corners and gold flame emblem (no crystal)."""
    w, h, t = BOOK_SIZE
    parts = []
    for z in (-t / 2, t / 2 - 0.0042):
        parts.append(shift(stack([(0.0, rrect(w - 0.002, h - 0.002, 0.0035)), (0.0010, rrect(w, h, 0.0045)),
                                  (0.0034, rrect(w, h, 0.0045)), (0.0042, rrect(w - 0.002, h - 0.002, 0.0035))], BOOK_LEA), (0, 0, z)))
    parts.append(shift(stack([(-t / 2 + 0.0036, rrect(w - 0.010, h - 0.010, 0.001, 2)),
                              (t / 2 - 0.0036, rrect(w - 0.010, h - 0.010, 0.001, 2))], PAPER), (0.0014, 0, 0)))
    prof = [(-w / 2 + 0.004 - 0.0075 * math.cos(a), t / 2 * 1.02 * math.sin(a)) for a in np.linspace(-math.pi / 2, math.pi / 2, 9)]
    prof = np.array(prof + [(x + 0.0032, z * 0.80) for x, z in prof[::-1]])
    v, f = stack([(-h / 2, prof), (h / 2, prof)], BOOK_LEA)
    v = v[:, [0, 2, 1]]
    parts.append((v, gr.face_out(f, v, v.mean(0))))
    for y in (-0.036, -0.012, 0.012, 0.036):
        pr = np.array([(x - 0.0012, z * 1.05) if k < 9 else (x, z) for k, (x, z) in enumerate(prof)])
        v, f = stack([(y - 0.0026, pr), (y + 0.0026, pr)], GOLD)
        v = v[:, [0, 2, 1]]
        parts.append((v, gr.face_out(f, v, v.mean(0))))
    z1 = t / 2
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        tri = np.array(((0, 0), (-0.022 * sx, 0), (-0.019 * sx, -0.004 * sy), (-0.004 * sx, -0.019 * sy), (0, -0.022 * sy)))
        o = tri + np.array((sx * (w / 2 + 0.0008), sy * (h / 2 + 0.0008)))
        parts.append(stack([(z1 - 0.0055, o), (z1 + 0.0014, o)], GOLD))
    # Central gold frame and raised flame emblem on the front cover
    ring = join([stack([(z1 - 0.0005, ngon(0.022, 24)), (z1 + 0.0014, ngon(0.022, 24)),
                        (z1 + 0.0014, ngon(0.0195, 24)), (z1 - 0.0005, ngon(0.0195, 24))], GOLD)])
    parts.append(ring)
    parts.append(shift(flame_solid(0.026, 0.0024, GOLD), (0, 0, z1 + 0.0005)))
    parts.append(shift(stack([(0.0, rrect(0.028, 0.013, 0.003)), (0.0020, rrect(0.026, 0.011, 0.003))], GOLD), (w / 2 - 0.012, 0, z1 - 0.0002)))
    # Top suspension ring centered on upper spine/edge for chain attachment
    parts.append(shift(stack([(-0.003, ngon(BOOK_RING_R, 10)), (0.003, ngon(BOOK_RING_R, 10))], GOLD, 1), (0.0, h / 2 + 0.001, 0.0)))
    return join(parts), (w, h, t)


def brass_lantern():
    """Hexagonal brass lantern with warm glowing amber glass core. Local y up, top ring at y = 0."""
    h, r = LANTERN_H, LANTERN_R
    parts = [
        stack([(-h, ngon(r * 0.85, 6)), (-h + 0.008, ngon(r * 1.05, 6)), (-h + 0.012, ngon(r * 1.02, 6))], BRASS, 1),
        stack([(-h + 0.012, ngon(r * 0.72, 6)), (-0.032, ngon(r * 0.82, 6))], GLASS, 1),
        stack([(-0.032, ngon(r * 1.06, 6)), (-0.022, ngon(r * 0.90, 6)), (-0.012, ngon(r * 0.42, 6)), (-0.006, ngon(r * 0.25, 6))], BRASS, 1),
        stack([(-0.008, ngon(0.0045, 10)), (0.002, ngon(0.0045, 10))], GOLD, 1),
    ]
    for k in range(6):
        a = k * math.pi / 3
        vx, vz = r * 0.94 * math.cos(a), r * 0.94 * math.sin(a)
        strut = stack([(-h + 0.011, ngon(0.0018, 6)), (-0.031, ngon(0.0018, 6))], BRASS, 1)
        parts.append(shift(strut, (vx, 0.0, vz)))
    return join(parts)


def brass_censer():
    """Turned brass thurible/censer with glowing ember band and gold finial. Local y up, top ring at y = 0."""
    h, r = CENSER_H, CENSER_R
    parts = [
        stack([(-h, ngon(r * 0.42, 16)), (-h + 0.008, ngon(r * 0.55, 16)), (-h + 0.016, ngon(r * 0.95, 16)), (-h * 0.52, ngon(r, 16))], BRASS, 1),
        stack([(-h * 0.52, ngon(r * 0.86, 16)), (-h * 0.42, ngon(r * 0.86, 16))], GLASS, 1),
        stack([(-h * 0.42, ngon(r, 16)), (-h * 0.24, ngon(r * 0.72, 16)), (-0.010, ngon(r * 0.30, 16)), (-0.002, ngon(0.004, 16))], BRASS, 1),
        shift(flame_solid(0.012, 0.0024, GOLD), (0.0, -0.004, 0.0)),
    ]
    return join(parts)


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


def _corselet_attach(bvh_cors, C, ax2, t_ang):
    """Exact point and outward normal on the corselet near its bottom edge at angle t_ang."""
    is_front = abs(t_ang) < 0.5 * math.pi
    d = np.array((math.sin(t_ang), -math.cos(t_ang), 0.0))
    z_bot = float(C.z(corselet_bot_h(abs(math.sin(t_ang)) * 0.14, is_front)))
    z_att = z_bot + HANG_ATTACH_ABOVE_BOT
    orig = Vector((ax2[0], ax2[1], z_att)) + Vector(d) * 0.35
    hit = bvh_cors.ray_cast(orig, Vector(-d), 0.35)
    if hit[0] is not None:
        return np.array(hit[0]), unit(np.array(hit[1]))
    loc, n_c, _, _ = bvh_cors.find_nearest(Vector((ax2[0], ax2[1], z_att)) + Vector(d) * 0.14)
    return (np.array(loc), unit(np.array(n_c))) if loc is not None else (np.array((ax2[0], ax2[1], z_att)) + d * 0.14, d)


def corselet_hangings(car, hm, skin, C, cfg, cors):
    """Prayer book on one short chain at right hip (-X) and brass lantern or censer on one short chain at left hip (+X)."""
    side_w = lambda t, k=0.22: group_w(skin, Hips=1.0 - k, **{("LeftUpperLeg" if math.sin(t) > 0 else "RightUpperLeg"): k})     # noqa: E731
    Wh = group_w(skin, Hips=1.0)
    ax2 = hm[0]
    bvh_cors = BVHTree.FromPolygons([tuple(p) for p in cors.base[0]], [tuple(t) for t in cors.cl.T])
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []

    def hang_chain(p_top, n_top, p_ring, t_ang, tag_chain, tag_attach, colg_tag):
        """Short gold suspension chain + top gold stud touching corselet (< 3 mm)."""
        d_c = np.array((math.sin(t_ang), -math.cos(t_ang), 0.0))
        p_stud = p_top + n_top * HANG_ATTACH_CLEAR
        c_pts, c_nn = [], []
        p_start = p_top + n_top * HANG_CHAIN_TOP_OFF
        for u in np.linspace(0.0, 1.0, 16):
            c_pts.append(lerp(p_start, p_ring, float(u)))
            c_nn.append(n_top)
        ch0 = len(car.V)
        links(car, skin, c_pts, c_nn, BOOK_CHAIN_SCALE, W=side_w(t_ang, 0.12), node=c_pts[len(c_pts) // 2])
        ch_link_end = len(car.V)
        att0 = len(car.V)
        solid(car, at_frame(stack([(0.0, ngon(0.0040, 10)), (0.0022, ngon(0.0026, 10))], GOLD), frame_at(n_top), p_stud), Wh, p_stud)
        att1 = len(car.V)
        car.part_ranges.append((ch0, ch_link_end, tag_chain))
        # Top attachment check measures both stud and top links against corselet
        n_top_verts = min(len(car.V) - ch0, 48)
        car.part_ranges.append((ch0, min(ch_link_end, ch0 + n_top_verts), tag_attach))
        car.part_ranges.append((att0, att1, tag_attach))
        car.colgante_ranges.append((ch0, att1, colg_tag))

    # Prayer book at right hip (-X, t = HANG_BOOK_T) hung from one short chain to corselet bottom edge
    b0 = len(car.V)
    (book, (bw, bh, bt)) = prayer_book()
    t = HANG_BOOK_T
    top_, B = hip_frame(hm, t, HANG_BOOK_TOP_Z, HANG_BOOK_BOT_Z, *HANG_BOOK_OUT)
    pc = top_ - B[:, 1] * bh / 2 + B[:, 2] * bt / 2
    Wb = side_w(t)
    solid(car, at_frame(book, B, pc), Wb, pc)
    b_book_end = len(car.V)
    car.colgante_ranges.append((b0, b_book_end, 1.0))
    car.part_ranges.append((b0, b_book_end, "book"))
    car.book_stand = (B, [(g, float(w)) for g, w in zip(skin.groups, Wb) if w > 1e-6])

    p_top_b, n_top_b = _corselet_attach(bvh_cors, C, ax2, t)
    p_book_ring = pc + B[:, 1] * (bh / 2 + 0.001)
    hang_chain(p_top_b, n_top_b, p_book_ring, t, "book_chain", "book_attach", 1.4)

    # Brass lantern or censer at left hip (+X, t = HANG_LAMP_T)
    if cfg["hang"] in ("lantern", "censer"):
        l0 = len(car.V)
        t_l = HANG_LAMP_T
        is_lantern = cfg["hang"] == "lantern"
        item = brass_lantern() if is_lantern else brass_censer()
        p_l, B_l = hip_frame(hm, t_l, HANG_LAMP_TOP_Z, HANG_LAMP_BOT_Z, *HANG_LAMP_OUT)
        solid(car, at_frame(item, B_l, p_l), side_w(t_l, 0.18), p_l)
        l_item_end = len(car.V)
        car.colgante_ranges.append((l0, l_item_end, 2.0))
        car.part_ranges.append((l0, l_item_end, "lantern" if is_lantern else "censer"))
        p_top_l, n_top_l = _corselet_attach(bvh_cors, C, ax2, t_l)
        p_lamp_ring = p_l + B_l[:, 2] * 0.002
        hang_chain(p_top_l, n_top_l, p_lamp_ring, t_l,
                   "lantern_chain" if is_lantern else "censer_chain",
                   "lantern_attach" if is_lantern else "censer_attach", 2.0)


def chest(C, body, rig, skin, keys, cfg=None):
    cfg = cfg or variant_chest(0)
    neck_mode = cfg["neck"]
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)

    # Closed bodice reference (smoothed nipples, closed bust bridge, used by keyhole/V and collar/stole)
    closed_passes = []
    if neck_mode == "keyhole":
        z_kh_hi = max(KEYHOLE["z1"], KEYHOLE_Z0_MAX + KEYHOLE_MIN_H)
        closed_passes = [
            (lambda G: (G[:, 1] + C.M["hipf"] < 0.0) & (G[:, 2] > KEYHOLE["z0"] - KEYHOLE_REFINE_PAD)
             & (G[:, 2] < z_kh_hi + KEYHOLE_REFINE_PAD) & (np.abs(G[:, 0]) < KEYHOLE["half_w"] + KEYHOLE_REFINE_PAD), 2),
            (lambda G: (G[:, 1] + C.M["hipf"] < 0.0) & (G[:, 2] > KEYHOLE["z0"] - KEYHOLE_REFINE_BAND)
             & (G[:, 2] < z_kh_hi + KEYHOLE_REFINE_BAND) & (np.abs(G[:, 0]) < KEYHOLE["half_w"] + KEYHOLE_REFINE_BAND), 1),
        ]
    z_cord_closed = float(C.B["Neck"][2]) + COLLAR_CORD_Z_OFF
    z_cord_ref = OFF_TOP_Z[0] if neck_mode == "off_shoulder" else z_cord_closed
    closed_ref = _layer_with_zone_refine(
        lambda: BodiceLayer(skin, C.M, cut_bodice(C, cfg, closed_only=True), BODICE_EASE,
                            torso=True, split=False, trim=0, mats=(LINEN, LINEN),
                            extra=bodice_collar_relief(C, dict(cfg, neck="keyhole")),
                            neck="closed", hipf=C.M["hipf"], closed_ref=None,
                            fold_fn=bodice_folds(C, dict(cfg, neck="keyhole")),
                            z_cord_ref=z_cord_closed),
        closed_passes,
    )
    closed_ref.wall_mat = LINEN
    closed_ref.shape(skin.P0, NP)

    if neck_mode == "keyhole":
        z0_k, z1_k = _keyhole_bounds(closed_ref, skin, body, C)
        closed_ref.shape(skin.P0, NP)
        bodice = slice_bodice_keyhole(closed_ref, skin, C, z0_k, z1_k, body=body)
        bodice.shape(skin.P0, NP)
    else:
        bodice = BodiceLayer(skin, C.M, cut_bodice(C, cfg), BODICE_EASE, torso=True, split=False, trim=0,
                             mats=(LINEN, LINEN), extra=bodice_collar_relief(C, cfg),
                             neck=neck_mode, hipf=C.M["hipf"], closed_ref=closed_ref,
                             fold_fn=bodice_folds(C, cfg), z_cord_ref=z_cord_ref)
        bodice.wall_mat = SILK
        bodice.part_tag = "bodice"
        bodice.shape(skin.P0, NP)

    # Cream leather underbust-to-waist corselet (4 mm proud of bodice, 4 mm round gold cords, 3 cm flame + filigree S-curves)
    cors = CorseletLayer(skin, C.M, cut_corselet(C), CORSET["ease"], torso=True, split=False, trim=0,
                         seams=(), mats=(CORSET_LEA, CORSET_LEA), extra=None, bodice=bodice, C=C)
    cors.wall_mat = CORSET_LEA
    cors.off = cors.off + CORSET["lift"]
    cors.part_tag = "corselet"
    cors.shape(skin.P0, NP)

    layers = [bodice, cors]
    decos = [corselet_cords(cors), corselet_filigree(cors, C)]
    cor_flame = corselet_decor(cors, C, skin)
    if cor_flame is not None:
        cor_flame.part_tag = "corselet_flame"
        decos.append(cor_flame)

    # Gold piping on neckline/armholes (keyhole rim is built separately by keyhole_rim; off_shoulder uses collar cord)
    if neck_mode != "off_shoulder":
        ed_bod = bodice_edging(bodice, NECK_PIPING_W, GOLD_TRIM, t=NECK_PIPING_T, z_min=C.z(0.85))
        if ed_bod is not None and neck_mode == "keyhole":
            ed_bod = filter_edging(ed_bod, lambda pts: (pts[:, 2].max() > z1_k + 0.025) or (np.abs(pts[:, 0]).max() > KEYHOLE["half_w"] + 0.035))
        if ed_bod is not None:
            ed_bod.part_tag = "bodice"
            decos.append(ed_bod)
    if neck_mode == "keyhole":
        decos.append(keyhole_rim(bodice, closed_ref, z0_k, z1_k, KEYHOLE["half_w"]))

    # Flat gold collar cord (3 mm) + 7 flat flame appliques sewn onto the bodice across all bust keys
    decos.append(collar_appliques(bodice, C, neck_mode))

    car = gr.Car(ghost, skin.warm < 0.6)
    car.clear = 0.0026
    car.rounds = 8
    car.colgante_ranges = []

    # Hanging hull map measured from corselet waist down to ankles (over skin + cors)
    hm = cj.hang_map(C, skin, TABARD_TOP_Z + 0.006, 0.16, cors)
    sheets_chest = []
    if cfg["tabard"] != "none":
        sheets_chest.append(hang_tabard(C, skin, cors, hm, "front", cfg))
        if cfg["tabard"] in ("knee", "long"):
            sheets_chest.append(hang_tabard(C, skin, cors, hm, "back", cfg))

    stole_car = None
    if cfg["extra"] == "stole":
        stole_car = gr.Car(ghost, skin.warm < 0.6)
        stole_car.clear = STOLE_EASE_TOP
        stole_car.rounds = 4
        stole_car.part_tag = "stole"
        stole_pad, stole_tails = stole_parts(C, skin, bodice, stole_car, cors, hm, cfg)
        if stole_pad.v:
            decos.append(stole_pad)
        sheets_chest += stole_tails

    corselet_hangings(car, hm, skin, C, cfg, cors)

    slv_car = gr.Car(ghost, skin.warm > 0.3)
    sleeves(slv_car, skin, C, cfg)
    arm = gr.Car(ghost)
    if cfg["extra"] == "half_cape":
        half_cape(arm, skin, C, body, rig, cfg)

    tail_decos = decos + sheets_chest + [car.bind()]
    if stole_car is not None and stole_car.V:
        tail_decos.append(stole_car.bind())
    if slv_car.V:
        tail_decos.append(slv_car.bind())
    if arm.V:
        tail_decos.append(arm.bind())
    ob = piece("chest", body, rig, skin, layers + [ghost], tail_decos, keys, cfg=cfg)
    if neck_mode == "keyhole":
        _strip_keyhole_faces(ob, z0_k, z1_k, KEYHOLE["half_w"], C.M["hipf"])
        ob["_kh_bounds"] = [float(z0_k), float(z1_k), float(KEYHOLE["half_w"]), float(C.M["hipf"])]
    if hasattr(car, "book_stand"):
        ob["book_B"] = [float(v) for row in car.book_stand[0] for v in row]
        ob["book_groups"] = [g for g, _ in car.book_stand[1]]
        ob["book_W"] = [w for _, w in car.book_stand[1]]
    return ob


# ------------------------------------------------------------------ gloves (fixed short white gloves with gold wrist band)

def arms(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    E, H = C.B["LowerArm"], C.B["Hand"]
    knuckle_x = (
        0.5 * (float(rig.data.bones["LeftIndexProximal"].head_local[0])
               + float(rig.data.bones["LeftMiddleProximal"].head_local[0]))
        if ("LeftIndexProximal" in rig.data.bones and "LeftMiddleProximal" in rig.data.bones)
        else (H[0] + 0.065)
    )
    band_x = lerp(E[0], H[0], GLOVE["band_s"])

    def glove_wrinkles(G):
        x = np.abs(G[:, 0])
        ang = cj.arm_ang(C, G)
        outer = lerp(GLOVE_WRINKLE_INNER_SHARE, 1.0, 0.5 + 0.5 * np.cos(ang))
        band_clear = sst(0.5 * GLOVE["band_w"], 0.5 * GLOVE["band_w"] + 0.006, np.abs(x - band_x))
        w_c, w_sig, w_pitch, w_dep = GLOVE_WRIST_WRINKLE
        c_c, c_sig, c_pitch, c_dep = GLOVE_CUFF_WRINKLE
        k_c, k_sig, k_pitch, k_dep = GLOVE_KNUCKLE_WRINKLE
        wrist = w_dep * np.exp(-(((x - (H[0] + w_c)) / w_sig) ** 2)) * (
            0.5 + 0.5 * np.sin(2.0 * math.pi * (x - (H[0] + w_c)) / w_pitch + 1.1 * np.sin(2.0 * ang))
        )
        cuff = c_dep * np.exp(-(((x - (H[0] + c_c)) / c_sig) ** 2)) * (
            0.5 + 0.5 * np.sin(2.0 * math.pi * (x - (H[0] + c_c)) / c_pitch + 1.0 * np.sin(2.0 * ang))
        )
        knuckle = k_dep * np.exp(-(((x - (knuckle_x + k_c)) / k_sig) ** 2)) * (
            0.5 + 0.5 * np.sin(2.0 * math.pi * (x - (knuckle_x + k_c)) / k_pitch + 0.9 * np.sin(2.0 * ang))
        )
        return outer * (band_clear * (wrist + cuff) + knuckle)

    L = _layer_with_zone_refine(
        lambda: cj.layer(skin, C, cj.cut_arm(C, GLOVE), GLOVE["ease"], NP, sharp=False, trim=0.0045,
                         mats=(GLOVE_SILK, GOLD_TRIM), extra=glove_wrinkles),
        [(lambda G: (np.abs(G[:, 0]) > H[0] - GLOVE_WRINKLE_REFINE_PAD[0])
          & (np.abs(G[:, 0]) < knuckle_x + GLOVE_WRINKLE_REFINE_PAD[1]), 1)],
    )
    L.wall_mat = GLOVE_SILK
    G0 = L.base[0]
    tri_n = bf.vnormals(G0, L.cl.T)[L.cl.T].mean(1)
    c = G0[L.cl.T].mean(1)
    n = tri_n
    x = np.abs(c[:, 0])
    D = Deco(L)
    D.part_ranges = []
    car = gr.Car(ghost)
    car.part_ranges = []
    for side in (1, -1):
        p, ax = cl.limb_point(C, "LowerArm", "Hand", GLOVE["band_s"], side)
        b0 = len(D.v)
        for run, closed in D.ring(p, ax, n=40, reach=0.08):
            D.strap(run, closed, GLOVE["band_w"], GOLD_TRIM, t=0.0018)
        D.part_ranges.append((b0, len(D.v), "gloves_band_L" if side > 0 else "gloves_band_R"))
        # Three thin raised pintuck stitch lines on the back of each hand (knuckles toward wrist)
        back_mask = (c[:, 0] * side > H[0] - 0.015) & (c[:, 0] * side < knuckle_x + 0.020) & (tri_n[:, 2] > 0.25)
        back_tris = L.cl.T[back_mask] if back_mask.any() else L.cl.T
        bvh_back = BVHTree.FromPolygons([tuple(pt) for pt in G0], [tuple(t) for t in back_tris])
        prefix = "Left" if side > 0 else "Right"
        mid_b = rig.data.bones.get(prefix + "MiddleProximal")
        y_mid = float(mid_b.head_local[1]) if mid_b is not None else float(H[1])
        finger_specs = (("IndexProximal", -0.016), ("MiddleProximal", 0.0), ("RingProximal", 0.016))
        for fname, y_off_fb in finger_specs[:GLOVE_STITCH_COUNT]:
            fb = rig.data.bones.get(prefix + fname)
            kx = abs(float(fb.head_local[0])) if fb is not None else knuckle_x
            ky = float(fb.head_local[1]) if fb is not None else (y_mid + y_off_fb)
            x0 = side * (H[0] + GLOVE_STITCH_START_OFF)
            x1 = side * (kx + GLOVE_STITCH_END_OFF)
            y0 = y_mid + GLOVE_STITCH_Y_CONVERGE * (ky - y_mid)
            y1 = ky
            run = []
            us = np.linspace(0.0, 1.0, GLOVE_STITCH_STEPS)
            for u in us:
                xq, yq = lerp(x0, x1, float(u)), lerp(y0, y1, float(u))
                hit = bvh_back.ray_cast(Vector((xq, yq, float(H[2]) + 0.20)), Vector((0.0, 0.0, -1.0)), 0.40)
                if hit[0] is not None:
                    loc, fi = hit[0], hit[2]
                else:
                    loc, _, fi, _ = bvh_back.find_nearest(Vector((xq, yq, float(H[2]) + 0.02)))
                tri = back_tris[fi]
                idx = len(D.tri)
                D.tri.append(tri)
                D.bary.append(bf.bary_of(G0, tri, np.array(loc)))
                D.pv.append(idx)
                D.nx.append(idx)
                run.append(idx)
            m = len(run)
            for k, idx in enumerate(run):
                D.pv[idx] = run[max(0, k - 1)]
                D.nx[idx] = run[min(m - 1, k + 1)]
            n_sec = 4
            s_base = len(D.v)
            for idx, u in zip(run, us):
                taper = 0.35 + 0.65 * math.sin(math.pi * float(u))
                hw = GLOVE_STITCH_HW * taper
                tt = GLOVE_STITCH_T * taper
                for sy, sz in ((-hw, GLOVE_STITCH_SINK), (0.0, tt), (hw, GLOVE_STITCH_SINK), (0.0, GLOVE_STITCH_SINK * 1.3)):
                    D.v.append((idx, 0.0, sy, sz))
            for k in range(m - 1):
                a0, b0_s = s_base + n_sec * k, s_base + n_sec * (k + 1)
                ref = tuple(range(a0, a0 + n_sec)) + tuple(range(b0_s, b0_s + n_sec))
                for q in range(n_sec):
                    q1 = (q + 1) % n_sec
                    D.f.append(((a0 + q, a0 + q1, b0_s + q1, b0_s + q), GLOVE_SILK, ref, True))
            D.f.append((tuple(range(s_base, s_base + n_sec)), GLOVE_SILK, tuple(range(s_base, s_base + 2 * n_sec)), True))
            end0 = s_base + n_sec * (m - 1)
            D.f.append((tuple(range(end0, end0 + n_sec)), GLOVE_SILK, tuple(range(end0 - n_sec, end0 + n_sec)), True))
        # Small gold flame stud on the back of each hand
        hand_back = (np.sign(c[:, 0]) == side) & (x > H[0] - 0.010) & (x < H[0] + 0.045) & (n[:, 2] > 0.55) & (np.abs(c[:, 1] - 0.012) < 0.042)
        i = int(np.argmin(np.where(hand_back, np.abs(x - (H[0] + 0.018)) + np.abs(c[:, 1] - 0.012), 9.0)))
        f0 = len(car.V)
        solid(car, at_frame(flame_solid(0.014, 0.0020, GOLD), frame_at(n[i], (side, 0, 0)), c[i] + n[i] * 0.0005),
              gr.nearest_w(skin, c[i][None], side)[0], c[i])
        car.part_ranges.append((f0, len(car.V), "glove_flame_L" if side > 0 else "glove_flame_R"))
    return piece("arms", body, rig, skin, [L, ghost], [D, car.bind()], keys)


# ------------------------------------------------------------------ legs: short white pleated skirt over fitted yoke

def pleated_skirt(C, skin, yoke, hm, skirt_top, hem_z):
    """Closed white pleated skirt with gold hem band, carried over yoke/hm with libre for Unity Cloth."""
    ax, zs_hm, ts_hm, R_hm = hm
    nu, nv = SKIRT_NU, SKIRT_NV
    nu_s = nu + 1
    F = cj.sheet(C, skin, yoke, hm, dict(
        span=lambda v: (-math.pi, math.pi),
        top=skirt_top,
        hem=lambda t, hz=hem_z: hz + SKIRT_HEM_WAVE_AMP * math.cos(SKIRT_HEM_WAVES * t),
        nu=nu_s,
        nv=nv,
        ease=(0.0036, 0.0068),
        flare=SKIRT_FLARE,
        folds=(1.0, 0.0),
        mats=(LINEN, LINEN),
        band=(0, 0),
        bottom=0.45,     # same bottom as the hang map hm in legs(), or the shell rows differ
    ))
    V = F.V.reshape(nv, nu_s, 3)[:, :-1, :]
    fr_grid = np.asarray(F.free).reshape(nv, nu_s)[:, :-1]
    for i in range(nu):
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(V[:, i], axis=0), axis=1))])
        q = np.concatenate([np.linspace(0, L[-1] - SKIRT_HEM_TRIM, nv - 1), [L[-1]]])
        V[:, i] = np.stack([np.interp(q, L, V[:, i, k]) for k in range(3)], 1)
    ax_p = np.array((ax[0], ax[1], 0.0))
    n = V - ax_p
    n[..., 2] = 0.0
    n /= np.linalg.norm(n, axis=2)[..., None]
    t = np.unwrap(np.arctan2(n[..., 0], -n[..., 1]), axis=1)
    drop = skirt_top - V[..., 2]
    pleat = 0.5 + 0.5 * np.sin(SKIRT_PLEATS * t + SKIRT_PLEAT_SKEW * np.sin(SKIRT_PLEATS * t))
    V = V + n * (SKIRT_PLEAT_AMP * sst(0.015, 0.16, drop) * pleat)[..., None]

    G = np.transpose(V, (1, 0, 2))
    Gp = np.concatenate([G[-1:], G, G[:1]])
    N = gu.grid_normals(Gp)[1:-1]
    if (N * np.transpose(n, (1, 0, 2))).sum() < 0:
        N = -N
    Vs, Fs, _ = gu.shell(G, N, SKIRT_THICK, LINEN, closed=True, inner=99)
    o = nu * nv
    Vs_out = Vs[:o].reshape(nu, nv, 3).copy()
    Vs_out[:, -2:, :] += N[:, -2:, :] * SKIRT_HEM_LIFT
    Vs[:o] = Vs_out.reshape(-1, 3)
    faces = []
    for q, m in Fs:
        js = [(k % o) % nv for k in q]
        inner = [k >= o for k in q]
        if max(js) == 0 and any(inner):
            continue
        if all(inner):
            m = SILK
        elif not any(inner):
            m = GOLD_TRIM if min(js) >= nv - 2 else LINEN
        else:
            m = GOLD_TRIM
        faces.append((q, m))
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    faces = gr_outward(faces, Vs, Nn)

    T_idx = (np.arange(nv)[None, :] * nu_s + np.arange(nu)[:, None]).ravel()
    two = np.concatenate([T_idx, T_idx])
    shell0 = F.shell
    F.V = Vs
    F.free = np.tile(fr_grid.T.ravel(), 2)
    F.tri, F.bary, F.p0 = F.tri[two], F.bary[two], F.p0[two]

    T_g = np.arctan2(G[..., 0] - ax[0], -(G[..., 1] - ax[1])).ravel()
    G_z = G[..., 2].ravel()
    hip_joint = min(C.B["UpperLeg"][2], skirt_top - 0.025)
    ramp = sst(0.0, 0.11, hip_joint - G_z)
    share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_g)) / 2.0) * ramp
    left = sst(-0.50, 0.50, np.sin(T_g))
    gi = [skin.groups.index(g) for g in ("Hips", "LeftUpperLeg", "RightUpperLeg")]

    def weights(A):
        W = A[:o] * (1.0 - ramp)[:, None]
        for g, w_ in zip(gi, (ramp - share, share * left, share * (1.0 - left))):
            W[:, g] += w_
        return np.vstack([W, W])
    F.W = weights
    F.shell = lambda P, G_: shell0(P, G_)[two]
    F.v = [0] * len(Vs)
    F.f = [(tuple(q), m, tuple(q), True) for q, m in faces]
    F.part_tag = "skirt"
    return F


class YokeLayer(cj.Even):
    """Fitted pelvic yoke keeping leg openings and hem wall outside the skin in every shape."""

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G_prev, wall = super().shape(P, NP)
        if already:
            return G_prev, wall
        G = G_prev.copy()
        bvh_skin = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in self.skin.T])
        N_skin = bf.vnormals(P, self.skin.T)
        enforce_skin_clear(G, self.cl.T, bvh_skin, YOKE_MIN_CLEAR, passes=2, skin_tris=self.skin.T, skin_vnormals=N_skin, skin_pts=P)
        wall = wall + (G[self.bidx] - G_prev[self.bidx])
        clamp_wall_clear(wall, bvh_skin, self.skin.T, N_skin, BODICE_WALL_CLEAR, g_bidx=G[self.bidx])
        Nc = bf.vnormals(G, self.cl.T)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


def legs(C, body, rig, skin, keys, cfg=None):
    cfg = variant_legs(0) if cfg is None else cfg
    skirt_mode, rise = cfg["skirt"], cfg["rise"]
    dz = RISE_DROP if rise == "low" else 0.0
    skirt_top = SKIRT_TOP - dz
    yoke_top = max(skirt_top + 0.020, PANTY_TOP + PANTY_COVER) if dz else YOKE_TOP
    yoke_out = YOKE_LOW_OUT if dz else YOKE_OUT

    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)
    keep_bs = bf.BORDER_SMOOTH
    yoke = YokeLayer(skin, C.M, cl.cut_shorts(C, dict(top=yoke_top - M["crotch"], in_=YOKE_IN, out=yoke_out)),
                     0.0026, torso=True, split=False, trim=0, seams=(C.side,), mats=(SILK, SILK),
                     extra=lambda G: 0.0012 * np.exp(-((G[:, 2] - (0.945 - dz)) / 0.02) ** 2))
    bf.BORDER_SMOOTH = keep_bs
    yoke.wall_mat = SILK
    yoke.part_tag = "yoke"
    yoke.shape(skin.P0, NP)

    hm = cj.hang_map(C, skin, skirt_top, 0.45, yoke)
    hem_z = SKIRT_HEM_Z[skirt_mode] - (SKIRT_HEM_LOW_DROP if dz else 0.0)
    skirt_f = pleated_skirt(C, skin, yoke, hm, skirt_top, hem_z)
    return piece("legs", body, rig, skin, [yoke, ghost], [skirt_f], keys, cfg=cfg)


# ------------------------------------------------------------------ boots (fixed white leather knee boots, gold knee guard + flame, gold toe cap)

def knee_guards(car, skin, C, cuff):
    """Gold knee guards with raised flame emblem at the top front of both boots (100% LowerLeg)."""
    S = KNEE_GUARD
    P0 = skin.P0
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    for side in (1, -1):
        gi = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        cuff_map = gu.leg_map(C, cuff.base[0], cuff.cl.T, 0.41, BOOT["z1"] + 0.005, side)
        bare_T = skin.T[(P0[skin.T][:, :, 0] * side > 0.0).all(1) & (skin.wleg[skin.T] > 0.55).all(1)]
        bare_map = gu.leg_map(C, P0, bare_T, 0.43, 0.56, side)
        nu, nv = 17, 11
        us = np.linspace(-1.0, 1.0, nu)
        vs = np.linspace(0.0, 1.0, nv)
        G = np.zeros((nu, nv, 3))
        ctr = np.zeros((nu, nv, 3))
        for i, u in enumerate(us):
            a = side * S["span"] * u
            d = np.array((math.sin(a), -math.cos(a), 0.0))
            z_lo = S["z0"] + 0.010 * (u * u)
            z_hi = S["z1"] + S["tip"] * (1.0 - abs(u) ** 1.4)
            for j, v in enumerate(vs):
                z = lerp(z_lo, z_hi, v)
                ax_p, r_bare = bare_map(z, a)
                if z <= BOOT["z1"] + 0.004:
                    _, r_cuff = cuff_map(min(z, BOOT["z1"] + 0.002), a)
                    r_under = max(r_bare, r_cuff)
                else:
                    r_under = r_bare
                ridge = S["ridge"] * max(0.0, 1.0 - abs(u) / 0.35) ** 1.3 * math.sin(math.pi * v)
                r = r_under + S["ease"] + ridge
                ctr[i, j] = np.array((ax_p[0], ax_p[1], z))
                G[i, j] = ctr[i, j] + d * r
        N = gu.grid_normals(G)
        if ((G - ctr) * N).sum() < 0:
            N = -N
        V, F, _ = gu.shell(G, N, S["thick"], GOLD, closed=False, inner=99)
        Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
        F = gr_outward(F, V, Nn)
        W = np.zeros((len(V), len(skin.groups)))
        W[:, gi] = 1.0
        kg0 = len(car.V)
        car.put(V, F, W)
        car.part_ranges.append((kg0, len(car.V), "boot_knee_guard_L" if side > 0 else "boot_knee_guard_R"))

        # Small gold flame emblem centered on the front of the knee guard
        im, jm = nu // 2, nv // 2
        p_f = G[im, jm] + N[im, jm] * 0.0005
        B = frame_at(N[im, jm])
        part = at_frame(flame_solid(S["flame_h"], 0.0026, GOLD), B, p_f)
        W_f = np.zeros(len(skin.groups))
        W_f[gi] = 1.0
        kf0 = len(car.V)
        solid(car, part, W_f, p_f)
        car.part_ranges.append((kf0, len(car.V), "knee_flame_L" if side > 0 else "knee_flame_R"))


def feet(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.026),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0, 1))      # noqa: E731
    shaft = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["z0"], z1=BOOT["z1"])), 0.0056, NP, trim=0, mats=(LEA, EDGE),
                     seams=[lambda G: np.abs(G[:, 0]) - legx(G)], extra=lambda G: 0.7 * fold(G) + 0.0020 * (1 - sst(0.150, 0.195, G[:, 2])))
    shaft.wall_mat = LEA
    cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["cuff"] - 0.036, z1=BOOT["z1"] + 0.004)),
                    0.0102, NP, sharp=False, trim=0.0050, mats=(LEA2, GOLD_TRIM),
                    extra=lambda G: 0.0028 * (1 - sst(0.41, 0.47, G[:, 2])))
    cuff.wall_mat = GOLD_TRIM
    car = gu.Carrier(ghost, skin.wleg > 0.5)
    gold_car = gr.Car(ghost, skin.wleg > 0.5)
    knee_guards(gold_car, skin, C, cuff)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA, GOLD, GOLD, EDGE
    gu.SOLE = dict(keep[4], heel=BOOT["heel"], back=BOOT["back"], arch=BOOT["arch"])
    gu.last_boot(car, skin, C)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep

    # Tag the left/right gold toe caps produced by gu.last_boot
    V_car = np.asarray(car.V, float)
    car.part_map = {}
    gold_faces = [q for q, m, _, _ in car.f if m == GOLD]
    if gold_faces:
        adj = [[] for _ in range(len(V_car))]
        for q in gold_faces:
            for u, v in zip(q, q[1:] + q[:1]):
                adj[u].append(v)
                adj[v].append(u)
        seen = np.zeros(len(V_car), bool)
        for v0 in {k for q in gold_faces for k in q}:
            if seen[v0]:
                continue
            comp, stack_ = [], [v0]
            seen[v0] = True
            while stack_:
                cur = stack_.pop()
                comp.append(cur)
                for nb in adj[cur]:
                    if not seen[nb]:
                        seen[nb] = True
                        stack_.append(nb)
            pts_c = V_car[comp]
            zc = float(pts_c[:, 2].mean())
            yc = float(pts_c[:, 1].mean())
            yspan = float(pts_c[:, 1].max() - pts_c[:, 1].min())
            if 0.012 < zc < 0.080 and yc < -0.02 and yspan < 0.14:
                tag = "boot_toe_cap_L" if pts_c[:, 0].mean() > 0 else "boot_toe_cap_R"
                for vi in comp:
                    car.part_map[vi] = tag

    return piece("feet", body, rig, skin, [shaft, cuff, ghost], [car.bind(), gold_car.bind()], keys)


# ------------------------------------------------------------------ finalization & seated pose key

def sit_drape(ob, body, rig, skin):
    """Key "Sentada" of the skirt: what hangs, laid on the lap (a stand-in for Unity Cloth, for the sheets)."""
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
    on = (free > 0.02) & (V[:, 2] > P[legs_.ravel(), 2].max() - 0.30) & (V0[:, 1] < 0.03)

    def lap(x, y):
        hit = bvh.ray_cast(Vector((x, y, 1.5)), Vector((0, 0, -1)))
        return hit[0].z if hit[0] is not None else -9.0

    for i in np.where(on)[0]:
        x, y, z = V[i]
        mid = lap(math.copysign(0.083, x), y)
        if mid < 0:
            continue
        z1 = max(lap(x, y), mid - 0.020) if abs(x) < 0.13 else mid - 0.020 - min(1.1 * (abs(x) - 0.13), 0.06)
        h = z - z1 - 0.007
        D[i] = -0.80 * h if h > 0 else (-h * 0.97 if h > -0.10 and abs(x) < 0.15 else 0.0)
    E = np.array([e.vertices for e in me.edges])
    E = E[(free[E] > 0).all(1)]
    a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
    deg = np.maximum(np.bincount(a, minlength=len(D)), 1)
    for _ in range(6):
        m = np.bincount(a, D[b], len(D)) / deg
        D = np.where(free > 0.02, np.where(on & (D != 0), 0.7 * D + 0.3 * m, 0.4 * D + 0.6 * m), D)
    V[:, 2] += D
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D) > 1e-6)[:, None], gu.unpose(V, W, M), V0).ravel())
    k.value = 0.0


def sit_drape_chest(ob, body, rig, skin, legs_ob=None):
    """Key 'Sentada' on chest: front tabard/stole lie on thighs and bend at knee front (<= 3 cm forward),
    back tabard/cape stay behind seat (never in front of shins), prayer book lies on outer right thigh."""
    me = ob.data
    ca = me.color_attributes.get(at.FREE_ATTR)
    free = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
    colg = np.zeros(len(me.vertices))
    if "colgante" in me.attributes:
        me.attributes["colgante"].data.foreach_get("value", colg)

    P = gu.posed(body, rig, gu.poses()["sentada"])
    M = gu.bone_mats(rig, [g.name for g in ob.vertex_groups])
    gnames = [g.name for g in ob.vertex_groups]
    hip_idx = gnames.index("Hips") if "Hips" in gnames else 0
    knee_z = 0.5 * (float(rig.pose.bones["LeftLowerLeg"].head[2]) + float(rig.pose.bones["RightLowerLeg"].head[2]))

    col_pts = [tuple(p) for p in P]
    legs_mask = (skin.wleg[skin.T] > 0.45).all(1)
    legs_t = skin.T[legs_mask]
    col_tris = [tuple(t) for t in legs_t]
    leg_verts = P[legs_t.ravel()]
    knee_band = np.abs(leg_verts[:, 2] - knee_z) < 0.055
    y_knee_front = float(np.percentile(leg_verts[knee_band, 1], 2)) if knee_band.any() else (
        min(float(rig.pose.bones[b].head[1]) for b in ("LeftLowerLeg", "RightLowerLeg")) - 0.045
    )

    hip_skin_i = skin.groups.index("Hips")
    hips_t = skin.T[(skin.Wb[:, hip_skin_i][skin.T] > 0.45).all(1)]
    seat_z = float(np.percentile(P[hips_t.ravel(), 2], 5)) if len(hips_t) else knee_z
    seat_y_back = float(np.percentile(P[hips_t.ravel(), 1], 98)) if len(hips_t) else 0.14
    r_thigh_pts = P[skin.Wb[:, skin.groups.index("RightUpperLeg")] > 0.5]

    torso_tris = skin.T[(skin.wleg[skin.T] < 0.2).all(1) & (skin.warm[skin.T] < 0.3).all(1)]
    bvh_torso = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in torso_tris])

    bvh_skirt_pose = None
    l_arr = None
    skirt_outer_tris = None
    N_skirt_outer = None
    if legs_ob is not None:
        lsk = legs_ob.data.shape_keys
        prev_s = lsk.key_blocks["Sentada"].value if (lsk and "Sentada" in lsk.key_blocks) else None
        if prev_s is not None:
            lsk.key_blocks["Sentada"].value = 1.0
        bpy.context.view_layer.update()
        ev = legs_ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        lme = ev.to_mesh()
        base_n = len(col_pts)
        l_pts = [tuple(v.co) for v in lme.vertices]
        col_pts += l_pts
        col_tris += [tuple(base_n + k for k in p.vertices) for p in lme.polygons]
        l_arr = np.array(l_pts)
        back_skirt = l_arr[(l_arr[:, 1] > 0.02) & (l_arr[:, 2] > seat_z - 0.05)]
        if len(back_skirt):
            seat_y_back = max(seat_y_back, float(np.percentile(back_skirt[:, 1], 98)))
        lme.calc_loop_triangles()
        silk_idx = next((i for i, m in enumerate(lme.materials) if m and "seda" in m.name), SILK)
        silk_verts = {k for p in lme.polygons if p.material_index == silk_idx for k in p.vertices}
        skirt_outer_tris = np.array(
            [lt.vertices[:] for lt in lme.loop_triangles
             if lme.polygons[lt.polygon_index].material_index != silk_idx
             and not any(k in silk_verts for k in lt.vertices)],
            dtype=int,
        )
        if len(skirt_outer_tris):
            bvh_skirt_pose = BVHTree.FromPolygons(l_pts, [tuple(t) for t in skirt_outer_tris])
            N_skirt_outer = bf.vnormals(l_arr, skirt_outer_tris)
        ev.to_mesh_clear()
        if prev_s is not None:
            lsk.key_blocks["Sentada"].value = prev_s
    bvh_col = BVHTree.FromPolygons(col_pts, col_tris)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()

    src = me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices
    V0 = np.array([v.co for v in src])
    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V = pose_v(V0, W, M)
    W_hips = np.zeros_like(W)
    W_hips[:, hip_idx] = 1.0
    V_hips = pose_v(V0, W_hips, M)

    part_arr = np.zeros(len(V0), dtype=int)
    if "parte" in me.attributes:
        p_vals = np.zeros(len(V0), dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", p_vals)
        part_arr = np.round(p_vals).astype(int)
    has_uv = np.zeros(len(V0), dtype=bool)
    if "uv_propia" in me.attributes:
        uv_raw = np.zeros(len(V0) * 3, dtype=np.float32)
        me.attributes["uv_propia"].data.foreach_get("vector", uv_raw)
        has_uv = uv_raw.reshape(-1, 3)[:, 0] > -8.0

    is_tab_front = (part_arr == PART_ID["tabard"]) & (V0[:, 1] < 0.0)
    is_stole_tail = np.abs(colg - 3.0) < 0.25
    is_front = (free > 0.02) & (V0[:, 1] < 0.0) & (V0[:, 2] <= TABARD_TOP_Z + 0.01) & (np.abs(V0[:, 0]) < 0.16) & (~is_tab_front)
    is_back = (free > 0.02) & (V0[:, 1] > 0.02) & (V0[:, 2] <= TABARD_TOP_Z + 0.01) & (np.abs(V0[:, 0]) < 0.19)
    is_cape = (free > 0.02) & (~is_front) & (~is_tab_front) & (~is_back) & (np.abs(V0[:, 0]) < 0.36) & (V0[:, 2] < 1.32)

    def lap(x, y):
        hit = bvh_col.ray_cast(Vector((float(x), float(y), 1.5)), Vector((0.0, 0.0, -1.0)), 2.0)
        return float(hit[0].z) if hit[0] is not None else -9.0

    V_new = V.copy()
    r_k = SIT_CHEST["knee_r"]
    arc_k = 0.5 * math.pi * r_k
    y_hang = y_knee_front - SIT_CHEST["knee_hang_clear"]
    y_fwd_limit = y_knee_front - SIT_CHEST["knee_max_fwd"]
    knee_y = y_hang + r_k
    z_top_knee_ref = max(lap(0.065, knee_y + 0.015), knee_z + 0.048) + SIT_CHEST["lap_clear"]

    # 1a. Front tabard: lay flat on top of thighs/skirt from corselet to point via lap height grid,
    # keeping small tabard 3..8 mm over skirt/skin with smooth Laplacian relax on free rows.
    mov_tab = is_tab_front & (free > 0.02)
    fix_tab = is_tab_front & (free <= 0.02)
    is_small_tab = bool(is_tab_front.any() and float(V0[is_tab_front, 2].min()) > 0.5 * (TABARD_BOT_Z["small"] + TABARD_BOT_Z["knee"]))
    if mov_tab.any() and fix_tab.any():
        fix_ids = np.flatnonzero(fix_tab)
        y_start_max = float(V[fix_ids, 1].max()) + 0.01
        xs_g = np.linspace(-SIT_CHEST["tabard_x_span"], SIT_CHEST["tabard_x_span"], SIT_CHEST["tabard_nx"])
        ys_g = np.linspace(y_start_max, knee_y, SIT_CHEST["tabard_ny"])
        bridge_g = SIT_SMALL_TABARD["thigh_bridge"] if is_small_tab else SIT_CHEST["tabard_thigh_bridge"]
        thigh_xg = SIT_SMALL_TABARD["thigh_x"] if is_small_tab else SIT_CHEST["tabard_thigh_x"]
        z_lap_g = np.full((len(xs_g), len(ys_g)), -9.0)
        for ix, xg in enumerate(xs_g):
            x_mid = math.copysign(thigh_xg, float(xg))
            for iy, yg in enumerate(ys_g):
                mid = lap(x_mid, float(yg))
                zc = lap(float(xg), float(yg))
                if mid < -5.0 and zc < -5.0:
                    continue
                if zc < -5.0:
                    z_lap_g[ix, iy] = mid - bridge_g
                elif mid < -5.0:
                    z_lap_g[ix, iy] = zc
                else:
                    z_lap_g[ix, iy] = max(zc, mid - bridge_g)
        for ix in range(len(xs_g)):
            valid = z_lap_g[ix] > -5.0
            if valid.any():
                z_lap_g[ix] = np.interp(np.arange(len(ys_g)), np.flatnonzero(valid), z_lap_g[ix, valid])
        valid_cols = (z_lap_g > -5.0).any(1)
        if valid_cols.any():
            for ix in np.flatnonzero(~valid_cols):
                nearest_ix = int(np.flatnonzero(valid_cols)[np.argmin(np.abs(np.flatnonzero(valid_cols) - ix))])
                z_lap_g[ix] = z_lap_g[nearest_ix]
        z_lap_raw = z_lap_g.copy()
        for _ in range(4):
            pad_z = np.pad(z_lap_g, ((1, 1), (1, 1)), mode="edge")
            z_lap_g = np.maximum(
                z_lap_raw,
                0.5 * z_lap_g + 0.125 * (pad_z[2:, 1:-1] + pad_z[:-2, 1:-1] + pad_z[1:-1, 2:] + pad_z[1:-1, :-2]),
            )

        def _lap_grid(x_q, y_q):
            fx = np.clip((x_q - xs_g[0]) / (xs_g[1] - xs_g[0]), 0.0, len(xs_g) - 1.001)
            fy = np.clip((y_q - ys_g[0]) / (ys_g[1] - ys_g[0]), 0.0, len(ys_g) - 1.001)
            i0, j0 = int(fx), int(fy)
            wx, wy = fx - i0, fy - j0
            return float(
                (z_lap_g[i0, j0] * (1.0 - wx) + z_lap_g[i0 + 1, j0] * wx) * (1.0 - wy)
                + (z_lap_g[i0, j0 + 1] * (1.0 - wx) + z_lap_g[i0 + 1, j0 + 1] * wx) * wy
            )

        def _march_lap(i, cand_ids, lift, settle_d):
            xi0 = V0[i, 0]
            dx_f = np.abs(V0[cand_ids, 0] - xi0)
            close_ids = cand_ids[dx_f <= float(dx_f.min()) + 0.008]
            j_top = int(close_ids[np.argmin(V0[close_ids, 2])])
            p_start = V[j_top]
            s_i = max(0.0, float(V0[j_top, 2] - V0[i, 2]))
            x_i = float(V_hips[i, 0])
            ys_m = np.linspace(float(p_start[1]), knee_y, SIT_CHEST["tabard_ny"])
            zs_m = np.zeros_like(ys_m)
            for im, ym in enumerate(ys_m):
                z_lap = _lap_grid(x_i, float(ym))
                w_set = float(sst(0.0, settle_d, float(p_start[1] - ym)))
                zs_m[im] = max(lerp(float(p_start[2]), z_lap + lift, w_set), z_lap + lift)
            ds_m = np.hypot(np.diff(ys_m), np.diff(zs_m))
            s_arc = np.concatenate([[0.0], np.cumsum(ds_m)])
            if s_i <= s_arc[-1]:
                y_t = float(np.interp(s_i, s_arc, ys_m))
                z_t = float(np.interp(s_i, s_arc, zs_m))
            else:
                past = s_i - float(s_arc[-1])
                top_k = float(zs_m[-1])
                if past <= arc_k:
                    a = past / r_k
                    y_t = knee_y - r_k * math.sin(a)
                    z_t = top_k - r_k * (1.0 - math.cos(a))
                else:
                    y_t = y_hang
                    z_t = max((top_k - r_k) - (past - arc_k), 0.035)
                pt = Vector((x_i, y_t, z_t))
                loc, nn, _, d = bvh_col.find_nearest(pt)
                if loc is not None and d < 0.05:
                    sd = float((pt - loc) @ nn)
                    if sd < lift:
                        out = unit(np.array((nn[0] * 0.25, min(nn[1], -0.45), max(nn[2], 0.15))))
                        pt = pt + Vector(out * (lift - sd))
                y_t = max(float(pt.y), y_fwd_limit)
                z_t = float(pt.z)
            return np.array((x_i, y_t, z_t))

        if is_small_tab:
            ST = SIT_SMALL_TABARD
            out_ids = np.flatnonzero(is_tab_front & has_uv)
            in_ids = np.flatnonzero(is_tab_front & (~has_uv))
            if len(out_ids) and len(in_ids):
                d_pair = np.linalg.norm(V0[out_ids][None, :, :] - V0[in_ids][:, None, :], axis=2)
                in_to_out = out_ids[np.argmin(d_pair, axis=1)]
                in_mov = free[in_ids] > 0.02
                in_fix = ~in_mov
                in_fix_ids = in_ids[in_fix] if in_fix.any() else fix_ids

                me.calc_loop_triangles()
                in_set = np.zeros(len(V0), dtype=bool)
                in_set[in_ids] = True
                glob_to_in = np.full(len(V0), -1, dtype=int)
                glob_to_in[in_ids] = np.arange(len(in_ids))
                in_tris = np.array(
                    [lt.vertices[:] for lt in me.loop_triangles
                     if in_set[lt.vertices[0]] and in_set[lt.vertices[1]] and in_set[lt.vertices[2]]],
                    dtype=int,
                )
                in_tris_local = glob_to_in[in_tris]

                me_edges = np.array([e.vertices for e in me.edges], dtype=int)
                in_e_mask = in_set[me_edges[:, 0]] & in_set[me_edges[:, 1]]
                e_pairs = glob_to_in[me_edges[in_e_mask]]
                ei_in = np.concatenate([e_pairs[:, 0], e_pairs[:, 1]])
                ej_in = np.concatenate([e_pairs[:, 1], e_pairs[:, 0]])
                deg_in = np.maximum(np.bincount(ei_in, minlength=len(in_ids)), 1)

                N_skin_pose = bf.vnormals(P, skin.T)
                leg_pose_mask = (skin.wleg[skin.T] > 0.45).any(1)
                body_skin_tris = skin.T[leg_pose_mask] if leg_pose_mask.any() else skin.T
                bvh_skin_pose = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in body_skin_tris])

                def _push_clear(p):
                    loc, _, fi, d = bvh_skin_pose.find_nearest(Vector(p))
                    if loc is not None and d < 0.04:
                        loc_a = np.array(loc)
                        tri = body_skin_tris[fi]
                        n_a = unit((N_skin_pose[tri] * bf.bary_of(P, tri, loc_a)[:, None]).sum(0))
                        sd = float((p - loc_a) @ n_a)
                        if sd < ST["min_clear"]:
                            p = loc_a + n_a * ST["min_clear"]
                    if bvh_skirt_pose is not None:
                        loc, _, fi, d = bvh_skirt_pose.find_nearest(Vector(p))
                        if loc is not None and d < 0.04:
                            loc_a = np.array(loc)
                            tri = skirt_outer_tris[fi]
                            n_a = unit((N_skirt_outer[tri] * bf.bary_of(l_arr, tri, loc_a)[:, None]).sum(0))
                            sd = float((p - loc_a) @ n_a)
                            if sd < ST["min_clear"]:
                                p = loc_a + n_a * ST["min_clear"]
                    z_lap = _lap_grid(float(p[0]), float(p[1]))
                    if z_lap > -5.0:
                        p[2] = float(np.clip(p[2], z_lap + ST["min_clear"], z_lap + ST["max_clear"]))
                    return p

                P_in = V[in_ids].copy()
                for m in np.flatnonzero(in_mov):
                    P_in[m] = _push_clear(_march_lap(int(in_ids[m]), in_fix_ids, ST["min_clear"], ST["settle"]))

                if len(e_pairs):
                    for _ in range(ST["relax_rounds"]):
                        mean = np.stack([np.bincount(ei_in, P_in[ej_in, c], len(in_ids)) for c in range(3)], 1) / deg_in[:, None]
                        P_in[in_mov] += ST["relax_alpha"] * (mean[in_mov] - P_in[in_mov])

                for m in np.flatnonzero(in_mov):
                    P_in[m] = _push_clear(P_in[m])

                if len(in_tris_local):
                    N_in = bf.vnormals(P_in, in_tris_local)
                    if in_fix.any() and (N_in[in_fix] * (V[in_to_out[in_fix]] - P_in[in_fix])).sum() < 0.0:
                        N_in = -N_in
                else:
                    N_in = np.tile(np.array((0.0, 0.0, 1.0)), (len(in_ids), 1))
                V_new[in_ids[in_mov]] = P_in[in_mov]
                V_new[in_to_out[in_mov]] = P_in[in_mov] + N_in[in_mov] * TABARD_THICK
                out_mov = free[out_ids] > 0.02
                if len(out_ids) != len(in_ids) and out_mov.any():
                    out_to_in = np.argmin(d_pair, axis=0)
                    V_new[out_ids[out_mov]] = P_in[out_to_in[out_mov]] + N_in[out_to_in[out_mov]] * TABARD_THICK
            else:
                for i in np.flatnonzero(mov_tab):
                    V_new[i] = _march_lap(i, fix_ids, ST["min_clear"], ST["settle"])
        else:
            is_out_tab = has_uv if has_uv[is_tab_front].any() else np.ones(len(V0), dtype=bool)
            for i in np.flatnonzero(mov_tab):
                same_shell = fix_ids[is_out_tab[fix_ids] == is_out_tab[i]]
                cand_ids = same_shell if len(same_shell) else fix_ids
                lift = SIT_CHEST["tabard_outer_clear"] if is_out_tab[i] else SIT_CHEST["tabard_inner_clear"]
                V_new[i] = _march_lap(i, cand_ids, lift, SIT_CHEST["tabard_settle"])

    # 1b. Lower stole tails: lie on thighs, round down at knee front (<= 3 cm forward), hang by shins
    for i in np.where(is_front)[0]:
        x, y, z = V[i]
        lift = SIT_CHEST["lap_clear"] + (SIT_CHEST["stole_lift"] if is_stole_tail[i] else 0.0)
        blend = float(sst(0.02, 0.14, free[i]))
        if y >= knee_y:
            mid = lap(math.copysign(0.083, x), y)
            if mid < -5.0:
                continue
            z1 = max(lap(x, y), mid - 0.014)
            V_new[i, 2] = lerp(z, z1 + lift, blend)
        else:
            past = knee_y - y
            top_k = max(lap(math.copysign(0.075, x), knee_y + 0.015) + lift, z_top_knee_ref)
            if past <= arc_k:
                a = past / r_k
                ny = knee_y - r_k * math.sin(a)
                nz = top_k - r_k * (1.0 - math.cos(a))
            else:
                ny = y_hang
                nz = max((top_k - r_k) - (past - arc_k), 0.035)
            pt = Vector((float(x), float(ny), float(nz)))
            loc, nn, _, d = bvh_col.find_nearest(pt)
            if loc is not None and d < 0.05:
                sd = float((pt - loc) @ nn)
                if sd < lift:
                    out = unit(np.array((nn[0] * 0.25, min(nn[1], -0.45), max(nn[2], 0.15))))
                    pt = pt + Vector(out * (lift - sd))
            pt.y = max(pt.y, y_fwd_limit)
            V_new[i] = lerp(V[i], np.array((pt.x, pt.y, pt.z)), blend)

    # 2. Back tabard: follow Hips only, strictly behind buttocks/seat & thighs, never between legs or in front of shins
    for i in np.where(is_back)[0]:
        x, y, z = V_hips[i]
        blend = float(sst(0.02, 0.10, free[i]))
        if z >= seat_z - 0.02:
            hit_b = bvh_col.ray_cast(Vector((float(x), 0.65, float(z))), Vector((0.0, -1.0, 0.0)), 1.0)
            if hit_b[0] is not None and hit_b[0].y + SIT_CHEST["seat_clear"] > y:
                y = hit_b[0].y + SIT_CHEST["seat_clear"]
            hit_t = bvh_torso.ray_cast(Vector((float(x), 0.65, float(z))), Vector((0.0, -1.0, 0.0)), 1.0)
            if hit_t[0] is not None and hit_t[0].y + SIT_CHEST["seat_clear"] > y:
                y = hit_t[0].y + SIT_CHEST["seat_clear"]
        else:
            drop_seat = seat_z - z
            y = max(y, seat_y_back + SIT_CHEST["seat_clear"] + 0.035 * float(sst(0.0, 0.28, drop_seat)))
        if z < 0.04:
            y += 0.65 * (0.04 - z)
            z = 0.04 + 0.012 * (1.0 - math.exp(-(0.04 - z) / 0.10))
        V_new[i] = lerp(V_hips[i], np.array((x, y, z)), blend)

    # 3. Half cape: clear seated body/skirt and drape lower back edge cleanly behind seat
    for i in np.where(is_cape)[0]:
        pt = Vector(V[i])
        if pt.z < seat_z - 0.01 and pt.y > -0.02:
            pt.y = max(pt.y, seat_y_back + SIT_CHEST["seat_clear"])
        loc, nn, _, d = bvh_col.find_nearest(pt)
        if loc is not None and d < 0.05:
            sd = float((pt - loc) @ nn)
            if sd < SIT_CHEST["seat_clear"]:
                pt = pt + nn * (SIT_CHEST["seat_clear"] - sd)
        loc2, nn2, _, d2 = bvh_torso.find_nearest(pt)
        if loc2 is not None and d2 < 0.05:
            sd2 = float((pt - loc2) @ nn2)
            if sd2 < SIT_CHEST["seat_clear"]:
                pt = pt + nn2 * (SIT_CHEST["seat_clear"] - sd2)
        V_new[i] = lerp(V[i], np.array((pt.x, pt.y, pt.z)), free[i])

    # Smooth cloth displacements along edges cleanly while leaving colgante and pre-smoothed front tabard untouched
    D = V_new - V
    cloth_mask = is_front | is_back | is_cape
    E = np.array([e.vertices for e in me.edges])
    E = E[(free[E] > 0.01).all(1) & cloth_mask[E].all(1)]
    if len(E):
        a_e, b_e = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a_e, minlength=len(D)), 1)
        for _ in range(SIT_CHEST["smooth_rounds"]):
            m = np.stack([np.bincount(a_e, D[b_e, c], len(D)) for c in range(3)], 1) / deg[:, None]
            D[cloth_mask] = 0.55 * D[cloth_mask] + 0.45 * m[cloth_mask]
    V_out = V + D
    for i in np.where(is_front & (free > 0.30))[0]:
        if V_out[i, 1] >= knee_y + 0.05:
            x, y = V_out[i, 0], V_out[i, 1]
            mid = lap(math.copysign(0.083, x), y)
            if mid > -5.0:
                z1 = max(lap(x, y), mid - 0.014)
                lift = SIT_CHEST["lap_clear"] + (SIT_CHEST["stole_lift"] if is_stole_tail[i] else 0.0)
                V_out[i, 2] = float(np.clip(V_out[i, 2], z1 + 0.004, z1 + lift + 0.005))
    if not is_small_tab:
        for i in np.flatnonzero(mov_tab & (free > 0.30)):
            if V_out[i, 1] >= knee_y + 0.03:
                x, y = V_out[i, 0], V_out[i, 1]
                mid = lap(math.copysign(SIT_CHEST["tabard_thigh_x"], x), y)
                if mid > -5.0:
                    zc = lap(x, y)
                    z1 = max(zc, mid - SIT_CHEST["tabard_thigh_bridge"]) if zc > -5.0 else (mid - SIT_CHEST["tabard_thigh_bridge"])
                    V_out[i, 2] = float(np.clip(V_out[i, 2], z1 + SIT_CHEST["tabard_clamp"][0], z1 + SIT_CHEST["tabard_clamp"][1]))

    # 4a. Prayer book at right hip (-X): move rigidly to lie on the outer side of the right thigh
    mask_book = np.abs(colg - 1.0) < 0.15
    mask_straps = np.abs(colg - 1.4) < 0.12
    mask_chain = np.abs(colg - 1.7) < 0.12
    if mask_book.any():
        B_pts = V[mask_book]
        c_old = B_pts.mean(0)
        piv_s = (V[mask_straps & (V[:, 2] >= np.percentile(V[mask_straps, 2], 90))].mean(0)
                 if mask_straps.any() else c_old + (0.0, 0.0, 0.12))
        thigh_y_mid = float(np.median(r_thigh_pts[:, 1])) if len(r_thigh_pts) else c_old[1] - 0.06
        thigh_z_mid = float(np.median(r_thigh_pts[:, 2])) if len(r_thigh_pts) else knee_z + 0.02
        y_tgt = min(piv_s[1] - 0.055, thigh_y_mid + 0.045)
        z_tgt = thigh_z_mid + 0.004
        x_outer = min(
            [hit[0].x for dy in (-0.03, 0.0, 0.03) for dz in (-0.02, 0.0, 0.02)
             for hit in (bvh_col.ray_cast(Vector((-0.45, y_tgt + dy, z_tgt + dz)), Vector((1.0, 0.0, 0.0)), 0.45),)
             if hit[0] is not None] or [-0.155]
        )
        c_new = np.array((x_outer - 0.5 * BOOK_SIZE[2] - SIT_CHEST["book_clear"], y_tgt, z_tgt))

        if "book_B" in ob and "book_W" in ob and "book_groups" in ob:
            B_stand = np.array(list(ob["book_B"]), float).reshape(3, 3)
            A_book = np.zeros((3, 3))
            tot_bw = 0.0
            for gn, gw in zip(ob["book_groups"], ob["book_W"]):
                if gn in gnames:
                    A_book += float(gw) * M[gnames.index(gn)][:3, :3]
                    tot_bw += float(gw)
            if tot_bw > 1e-6:
                A_book /= tot_bw
            else:
                A_book = np.eye(3)
            z_o = unit(A_book @ B_stand[:, 2])
            y_o = unit((A_book @ B_stand[:, 1]) - z_o * ((A_book @ B_stand[:, 1]) @ z_o))
            x_o = unit(np.cross(y_o, z_o))
            F_old = np.stack([x_o, y_o, z_o], 1)
            del ob["book_B"]
            del ob["book_groups"]
            del ob["book_W"]
        else:
            F_old = np.eye(3)
        z_n = unit(np.array((-0.95, -0.22, 0.22)))
        y_up = np.array((0.0, 0.32, 0.95))
        y_n = unit(y_up - z_n * (y_up @ z_n))
        x_n = unit(np.cross(y_n, z_n))
        F_new = np.stack([x_n, y_n, z_n], 1)
        R_delta = F_new @ F_old.T

        cand_book = c_new + (B_pts - c_old) @ R_delta.T
        min_sd = min(
            [float((Vector(p) - loc) @ nn) for p in cand_book
             for loc, nn, _, d in (bvh_col.find_nearest(Vector(p), 0.04),) if loc is not None] or [0.02]
        )
        if min_sd < SIT_CHEST["book_clear"] - 0.002:
            shift_b = np.array((-1.0, 0.0, 0.25)) * ((SIT_CHEST["book_clear"] - 0.002) - min_sd)
            c_new = c_new + shift_b
            cand_book = cand_book + shift_b
        V_out[mask_book] = cand_book

        def _seat_attach(pts_a, k_blend):
            tgt_a = c_new + (pts_a - c_old) @ R_delta.T
            out_a = pts_a * (1.0 - k_blend[:, None]) + tgt_a * k_blend[:, None]
            for idx_s, p in enumerate(out_a):
                loc, nn, _, _ = bvh_col.find_nearest(Vector(p), 0.04)
                if loc is not None:
                    sd = float((Vector(p) - loc) @ nn)
                    if sd < 0.006:
                        out_a[idx_s] = np.array(loc) + np.array(nn) * 0.006
            return out_a

        if mask_straps.any():
            S_pts = V[mask_straps]
            span_s = max(piv_s[2] - float(S_pts[:, 2].min()), 0.04)
            k_st = sst(0.0, 0.90, (piv_s[2] - S_pts[:, 2]) / span_s)
            V_out[mask_straps] = _seat_attach(S_pts, k_st)
        if mask_chain.any():
            C_pts = V[mask_chain]
            front_stud = C_pts[int(np.argmax(C_pts[:, 0]))]
            book_end = C_pts[int(np.argmin(np.linalg.norm(C_pts - c_old, axis=1)))]
            span_c = max(float(np.linalg.norm(book_end - front_stud)), 0.04)
            u_chain = np.linalg.norm(C_pts - front_stud, axis=1) / span_c
            V_out[mask_chain] = _seat_attach(C_pts, sst(0.05, 0.95, u_chain))

    # 4b. Swing lantern/censer at left hip (+X) outward from top corselet stud so it clears seated skirt & thigh
    mask_lamp = np.abs(colg - 2.0) < 0.25
    if mask_lamp.any():
        hz = float(np.percentile(V[mask_lamp, 2], 96))
        piv = V[mask_lamp & (V[:, 2] >= hz - 0.015)].mean(0)
        k_sw = sst(0.0, 0.032, piv[2] - V[mask_lamp, 2])
        rel = V[mask_lamp] - piv
        check_sub = np.flatnonzero(k_sw > 0.35)
        chosen_ang = 0.14
        for ang in np.linspace(0.14, 1.05, 11):
            th = -ang * k_sw
            cs, sn = np.cos(th), np.sin(th)
            cand = piv + np.column_stack([rel[:, 0] * cs + rel[:, 2] * sn, rel[:, 1], -rel[:, 0] * sn + rel[:, 2] * cs])
            clear_ok = True
            for ci in check_sub:
                loc, nn, _, d = bvh_col.find_nearest(Vector(cand[ci]))
                if loc is not None and d < 0.05 and float((Vector(cand[ci]) - loc) @ nn) < SIT_CHEST["hang_clear"]:
                    clear_ok = False
                    break
            chosen_ang = ang
            if clear_ok:
                break
        th = -chosen_ang * k_sw
        cs, sn = np.cos(th), np.sin(th)
        V_out[mask_lamp] = piv + np.column_stack([rel[:, 0] * cs + rel[:, 2] * sn, rel[:, 1], -rel[:, 0] * sn + rel[:, 2] * cs])

    D_tot = V_out - V
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D_tot).max(1) > 1e-6)[:, None], gu.unpose(V_out, W, M), V0).ravel())
    k.value = 0.0


def finalize_piece(s, ob, rig, skin, body, dense=False, sit=True, legs_ob=None):
    """Decimate layered surfaces (keeping custom geometry), drop loose bits, restore own UVs, mark sharp and drape Seated key."""
    if not dense:
        own = np.zeros(len(ob.data.vertices))
        ob.data.attributes["propio"].data.foreach_get("value", own)
        ob.data.calc_loop_triangles()
        mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
        print("%s: capas %d, piezas sueltas %d" % (s, len(ob.data.loop_triangles) - mine, mine))
        gr.LIGHT_CAP = 0.0010 if s == "legs" else (CHEST_LIGHT_CAP if s == "chest" else (ARMS_LIGHT_CAP if s == "arms" else 0.0018))
        gr.lighten(ob, rig, mine + TRIS[s])
    gr.drop_loose(ob)
    if s == "chest" and "_kh_bounds" in ob:
        z0_k, z1_k, hw_k, hipf_k = [float(v) for v in ob["_kh_bounds"]]
        _strip_keyhole_faces(ob, z0_k, z1_k, hw_k, hipf_k)
        _enforce_keyhole_skin_clear(ob, rig, skin, body, z0_k, z1_k, hw_k, hipf_k)
    gr.own_uv(ob)
    ob.data.set_sharp_from_angle(angle=math.radians(42))
    if sit and s == "legs":
        sit_drape(ob, body, rig, skin)
    elif sit and s == "chest":
        sit_drape_chest(ob, body, rig, skin, legs_ob=legs_ob)


# ------------------------------------------------------------------ checks and shots

BODY = gu.BODY
VAR_BUST = None


def wear_hair(body, rig, style="media_melena"):
    """Hairstyle on the head via sombrero_mago.Wig (no hat in Custodia)."""
    return sm.Wig(body, rig, style)


def _pair_with_label(f_path, q_path, lbl_text, out_path):
    """Combine front + 3/4 tiles with a single-line Spanish label strip across the bottom of the seed pair."""
    sc = bpy.context.scene
    cam = sc.camera
    f_im = bpy.data.images.load(f_path)
    fw, fh = f_im.size
    fa = np.empty(fw * fh * 4, dtype=np.float32)
    f_im.pixels.foreach_get(fa)
    bpy.data.images.remove(f_im)
    q_im = bpy.data.images.load(q_path)
    qw, qh = q_im.size
    qa = np.empty(qw * qh * 4, dtype=np.float32)
    q_im.pixels.foreach_get(qa)
    bpy.data.images.remove(q_im)
    top = np.concatenate([fa.reshape(fh, fw, 4), qa.reshape(qh, qw, 4)], axis=1)
    tw = fw + qw
    lh = max(24, round(SHEET_LABEL["h"] * fh / 420.0))

    prev_rx, prev_ry, prev_pct = sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage
    prev_loc, prev_rot, prev_ortho = cam.location.copy(), cam.rotation_euler.copy(), cam.data.ortho_scale
    vis = [(o, o.hide_render) for o in bpy.data.objects]
    for o, _ in vis:
        if o.type in ("MESH", "CURVE", "FONT"):
            o.hide_render = True
    lbl_ob = pg.label_obj(lbl_text)
    lbl_ob.data.align_y = "CENTER"
    lbl_ob.data.size = SHEET_LABEL["size"]
    lbl_ob.location = Vector((0.0, -5.0, 0.0))
    lbl_ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    cam.data.ortho_scale = SHEET_LABEL["ortho"]
    cam.location = Vector((0.0, -20.0, 0.0))
    cam.rotation_euler = (math.radians(90), 0.0, 0.0)
    sc.render.resolution_percentage = 100
    sc.render.resolution_x, sc.render.resolution_y = tw, lh
    bpy.context.view_layer.update()
    if lbl_ob.dimensions.x > SHEET_LABEL["max_w"]:
        lbl_ob.data.size *= SHEET_LABEL["max_w"] / lbl_ob.dimensions.x
        bpy.context.view_layer.update()
    l_path = out_path[:-4] + "_lbl.png"
    sc.render.filepath = l_path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(lbl_ob)
    for o, h_prev in vis:
        o.hide_render = h_prev
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = prev_rx, prev_ry, prev_pct
    cam.location, cam.rotation_euler, cam.data.ortho_scale = prev_loc, prev_rot, prev_ortho

    l_im = bpy.data.images.load(l_path)
    lw, lh_act = l_im.size
    la = np.empty(lw * lh_act * 4, dtype=np.float32)
    l_im.pixels.foreach_get(la)
    bpy.data.images.remove(l_im)
    if os.path.exists(l_path):
        os.remove(l_path)
    # Blender pixel rows start at bottom: label strip at bottom + tiles on top
    full = np.concatenate([la.reshape(lh_act, lw, 4), top], axis=0)
    h_tot, w_tot = full.shape[:2]
    img = bpy.data.images.new("_pair_tmp", w_tot, h_tot, alpha=False)
    img.pixels.foreach_set(full.ravel())
    img.filepath_raw, img.file_format = out_path, "PNG"
    img.save()
    bpy.data.images.remove(img)
    return out_path


def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, wig=None):
    """Render 8 combined seed looks (front and 3/4, hair on) with 1-line Spanish labels into SHEET_DIR/custodia_semillas[_b100].png."""
    import vestido_maga as vm
    bkey = VAR_BUST or "b35"
    suffix = ("_" + VAR_BUST) if VAR_BUST else ""
    tiles_dir = os.path.join(ap.OUT, "_tiles_custodia_semillas" + suffix)
    os.makedirs(tiles_dir, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)
    own_scene = body is None or rig is None or obs is None
    if own_scene:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["custodia_%s_f" % NAMES[s]] for s in SLOTS]
    own_wig = wig is None
    if own_wig:
        wig = wear_hair(body, rig)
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
    pairs = []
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
        for o in wig.hair:
            o.hide_render = False
        f_path = os.path.join(tiles_dir, "s%d_f.png" % sd)
        q_path = os.path.join(tiles_dir, "s%d_34.png" % sd)
        pair_path = os.path.join(tiles_dir, "s%d_pair.png" % sd)
        ap.tile(rig, 0, "", f_path, 0.56 * H, 1.22 * H)
        ap.tile(rig, 30, "", q_path, 0.56 * H, 1.22 * H)
        lbl = "s%d: %s / %s / %s / %s / %s / %s | %s / %s" % (
            sd,
            LABELS_ES["neck"][cfg_c["neck"]],
            LABELS_ES["sleeves"][cfg_c["sleeves"]],
            LABELS_ES["tabard"][cfg_c["tabard"]],
            LABELS_ES["extra"][cfg_c["extra"]],
            LABELS_ES["hang"][cfg_c["hang"]],
            LABELS_ES["accent"][cfg_c["accent"]],
            LABELS_ES["skirt"][cfg_l["skirt"]],
            LABELS_ES["rise"][cfg_l["rise"]],
        )
        pairs.append(_pair_with_label(f_path, q_path, lbl, pair_path))
        for o in (ch, lg):
            me = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.meshes.remove(me)
        sys.stdout.flush()
    for o in by.values():
        o.hide_render = False
    if own_wig:
        wig.remove()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)
    rows = [pairs[k:k + 2] for k in range(0, len(pairs), 2)]
    out_path = os.path.join(SHEET_DIR, "custodia_semillas%s.png" % suffix)
    pg.stitch(rows, out_path)
    print("semillas ->", out_path)
    return out_path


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
    os.makedirs(SHEET_DIR, exist_ok=True)
    import vestido_maga as vm
    body.hide_render = False
    vm.hide_bra(body)
    pp.review_light()
    sc = bpy.context.scene
    sc.view_settings.exposure = -0.62
    sc.render.resolution_percentage = round(px / 420 * 100)
    P, H = gu.poses(), 1.70
    wig = wear_hair(body, rig)
    by = {o.name.split("_")[1]: o for o in obs}
    extra = []

    def shot(name, pose, rz, pivot=0.56, ortho=1.22, keys="b35", only=None, hide=(), el=0.0, bare=False, extras=()):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs and obs[0].data.shape_keys else {}
        cl.set_keys([body] + obs + list(extra), k)
        body.hide_render = bool(bare)
        for o in wig.hair:
            o.hide_render = bool(bare) or "cabeza" in hide
        for n, o in by.items():
            o.hide_render = (only is not None and n not in only) or n in hide
        for o in extra:
            o.hide_render = o not in extras
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        for slot_n in ("pecho", "piernas"):
            if slot_n in by and by[slot_n].data.shape_keys and "Sentada" in by[slot_n].data.shape_keys.key_blocks:
                by[slot_n].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        path = os.path.join(TILES, name + ".png")
        if el:
            sm.tilted(rig, rz, el, path, pivot * H, ortho * H)
        else:
            ap.tile(rig, rz, "", path, pivot * H, ortho * H)

    for n, rz in (("frente", 0), ("34", 30), ("perfil", 90), ("espalda", 180), ("34izq", -35), ("34atras", 145)):
        shot(n, "abajo", rz)
    shot("c_collar", "abajo", 0, 0.80, 0.28)
    shot("c_escote", "abajo", 12, 0.74, 0.34)
    shot("c_corse", "abajo", 10, 0.59, 0.34)
    shot("c_tabardo", "abajo", 8, 0.44, 0.52)
    shot("c_punta", "abajo", 0, 0.22, 0.36)
    shot("c_espalda", "abajo", 180, 0.48, 0.62)
    shot("c_farol", "abajo", 55, 0.50, 0.36)
    shot("c_libro", "abajo", -55, 0.50, 0.36)
    shot("c_manga", "abajo", 55, 0.68, 0.44)
    shot("c_guante", "abajo", 75, 0.50, 0.34)
    shot("c_falda", "abajo", -30, 0.46, 0.42)
    shot("c_rodillera", "abajo", 20, 0.28, 0.32)
    shot("c_botas", "abajo", 30, 0.16, 0.40)

    for n, pose, rz, pv, oz in (
        ("p_guardia", "guardia", 30, 0.56, 1.22),
        ("p_correr", "correr", -55, 0.56, 1.25),
        ("p_correr2", "correr", 35, 0.56, 1.25),
        ("p_arriba", "arriba", 20, 0.60, 1.32),
        ("p_sentada", "sentada", 35, 0.46, 1.05),
        ("p_sentadafrente", "sentada", 0, 0.46, 1.05),
        ("p_guardiaatras", "guardia", 150, 0.56, 1.22),
        ("p_arribaatras", "arriba", 160, 0.60, 1.32),
    ):
        shot(n, pose, rz, pv, oz)

    for b in ("b0", "b35", "b70", "b100"):
        shot("busto_%s_f" % b, "abajo", 0, 0.735, 0.46, keys=b)
        shot("busto_%s_q" % b, "abajo", 35, 0.735, 0.46, keys=b)
        shot("busto_%s_p" % b, "abajo", 90, 0.735, 0.46, keys=b)
        shot("busto_%s_g" % b, "guardia", 25, 0.70, 0.62, keys=b)

    shot("cuerpo_pesada", "abajo", 30, keys="pesada")
    shot("cuerpo_cadera", "abajo", 30, keys="cadera")
    shot("cuerpo_delgada", "abajo", 30, keys="delgada")

    for n in by:
        pv, oz = dict(pecho=(0.56, 0.90), guantes=(0.52, 0.36), piernas=(0.48, 0.46), botas=(0.18, 0.40))[n]
        for tag, rz in (("f", 20), ("e", 160)):
            shot("r_%s_%s" % (n, tag), "abajo", rz + 50 * (n == "guantes"), pv, oz, only=(n,), bare=True)

    # Stitch base custodia.png directly in Blender when base views were rendered
    base_tiles = [os.path.join(TILES, x + ".png") for x in ("frente", "34", "espalda", "perfil", "34izq", "34atras", "p_guardia", "p_sentada")]
    if all(os.path.exists(p) for p in base_tiles):
        pg.stitch([base_tiles[:4], base_tiles[4:]], os.path.join(SHEET_DIR, "custodia.png"))

    # Detail close-up sheet at 1200 px (seed 0, bust 35)
    is_seed0 = all(o.get("semilla", 0) == 0 for o in obs if "semilla" in o)
    if (is_seed0 and not which) or any(w.startswith("det_") for w in which):
        prev_pct = sc.render.resolution_percentage
        sc.render.resolution_percentage = round(DETAIL_PX / TILE_BASE_PX * 100)
        try:
            for d_name, d_rz, d_pv, d_oz, _ in DETAIL_SPECS:
                shot(d_name, "abajo", d_rz, d_pv, d_oz, keys="b35")
        finally:
            sc.render.resolution_percentage = prev_pct
        det_tiles = [os.path.join(TILES, x[0] + ".png") for x in DETAIL_SPECS]
        if all(os.path.exists(p) for p in det_tiles):
            pg.stitch([det_tiles[:2], det_tiles[2:]], os.path.join(SHEET_DIR, "custodia_detalle.png"))

    if not which or "semillas" in which:
        variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig)

    wig.remove()
    for o in extra:
        bpy.data.objects.remove(o)
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    """Skin through the pieces, bare cups, nipple cover."""
    P = gu.poses()
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm); PEZON: vertices sin tela")
    nip = np.where((skin.warm < 0.3) & (np.abs(skin.P0[:, 0]) > 0.03) & (np.abs(skin.P0[:, 1]) < 9))[0]
    nip = nip[np.argsort(skin.P0[nip, 1])]
    tips = [next(i for i in nip if skin.P0[i, 0] * s > 0) for s in (1, -1)]

    ch_ref = next((o for o in obs if "pecho" in o.name), None)
    bod_band_tris = []
    skin_tris_kh = []
    if ch_ref is not None:
        ch_me = ch_ref.data
        ch_me.calc_loop_triangles()
        T_ch = np.array([t.vertices[:] for t in ch_me.loop_triangles], int)
        M_ch = np.array([ch_me.polygons[t.polygon_index].material_index for t in ch_me.loop_triangles], int)
        P_ch = np.zeros(len(ch_me.vertices), dtype=int)
        if "parte" in ch_me.attributes:
            pv_ch = np.zeros(len(ch_me.vertices), dtype=np.float32)
            ch_me.attributes["parte"].data.foreach_get("value", pv_ch)
            P_ch = np.round(pv_ch).astype(int)
        has_kh = ("_kh_bounds" in ch_ref) or (P_ch == PART_ID["bodice_rim"]).any()
        if has_kh and len(T_ch):
            if "_kh_bounds" in ch_ref:
                z0_k, z1_k, hw_k, hipf_k = [float(v) for v in ch_ref["_kh_bounds"]]
            else:
                z0_k, z1_k, hw_k, hipf_k = KEYHOLE_Z0_MAX - KEYHOLE_CLEAVAGE_DROP, float(KEYHOLE["z1"]), float(KEYHOLE["half_w"]), float(C.M["hipf"])
            V0_ch = np.array([v.co for v in ch_me.shape_keys.key_blocks[0].data], float) if ch_me.shape_keys else np.array([v.co for v in ch_me.vertices], float)
            front_ch = (V0_ch[:, 1] + hipf_k) < 0.0
            d_kh_ch = np.where(front_ch, _keyhole_sdf_2d(np.abs(V0_ch[:, 0]), V0_ch[:, 2], z0_k, z1_k, hw_k), 9.0)
            is_bod_ch = (M_ch == LINEN) & (P_ch[T_ch] == PART_ID["bodice"]).all(1)
            band_mask = is_bod_ch & front_ch[T_ch].all(1) & (d_kh_ch[T_ch] >= -0.005).all(1) & (d_kh_ch[T_ch] <= KEYHOLE_SKIN_BAND).any(1)
            bod_band_tris = [tuple(int(v) for v in t) for t in T_ch[band_mask]]
            torso_mask = (skin.warm[skin.T] < 0.72).any(1) & (skin.wleg[skin.T] < 0.72).any(1)
            skin_tris_kh = [tuple(int(v) for v in t) for t in (skin.T[torso_mask] if torso_mask.any() else skin.T)]

    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "guardia", "correr", "arriba", "sentada"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            for o in obs:
                if o.data.shape_keys and "Sentada" in o.data.shape_keys.key_blocks:
                    o.data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[1],) + cl.inside(body, skin, o)) for o in obs)
            ch = next((o for o in obs if "pecho" in o.name), None)
            n_cruces = None
            if ch:
                dg = bpy.context.evaluated_depsgraph_get()
                e = body.evaluated_get(dg)
                B = np.array([v.co for v in e.to_mesh().vertices])
                e.to_mesh_clear()
                e = ch.evaluated_get(dg)
                me = e.to_mesh()
                V_ch_eval = [tuple(v.co) for v in me.vertices]
                bvh = BVHTree.FromPolygons(V_ch_eval, [tuple(p.vertices) for p in me.polygons])
                e.to_mesh_clear()
                N = bf.vnormals(B, skin.T)
                bad = tot = 0
                for s in tips:
                    for i in np.where(np.linalg.norm(skin.P0 - skin.P0[s], axis=1) < 0.026)[0]:
                        tot += 1
                        bad += bvh.ray_cast(Vector(B[i] + N[i] * 1e-4 - N[i] * 0.002), Vector(N[i]), 0.06)[0] is None
                line += "  PEZON sin tela %d de %d" % (bad, tot)
                if bod_band_tris:
                    bvh_skin_kh = BVHTree.FromPolygons([tuple(p) for p in B], skin_tris_kh)
                    bvh_bod_kh = BVHTree.FromPolygons(V_ch_eval, bod_band_tris)
                    n_cruces = len(bvh_bod_kh.overlap(bvh_skin_kh))
            print(line)
            if n_cruces is not None:
                print("  %-8s %-9s escote piel: %d cruces" % (tag, pose, n_cruces))
        sys.stdout.flush()

    # Per-part skin penetration report in T and abajo (count / worst mm > 1.5 mm)
    dg = bpy.context.evaluated_depsgraph_get()
    for btag in ("b0", "b35", "b100"):
        cl.set_keys([body] + obs, BODY[btag])
        part_res = {}
        present_ids = set()
        for pose in ("T", "abajo"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            for o in obs:
                if o.data.shape_keys and "Sentada" in o.data.shape_keys.key_blocks:
                    o.data.shape_keys.key_blocks["Sentada"].value = 0.0
            bpy.context.view_layer.update()
            e_b = body.evaluated_get(dg)
            m_b = e_b.to_mesh()
            B_p = np.array([v.co for v in m_b.vertices])
            e_b.to_mesh_clear()
            bvh_s = BVHTree.FromPolygons([tuple(p) for p in B_p], [tuple(t) for t in skin.T])
            N_s = bf.vnormals(B_p, skin.T)
            counts, worst = {}, {}
            for o in obs:
                e_o = o.evaluated_get(dg)
                me_o = e_o.to_mesh()
                V_o = np.array([v.co for v in me_o.vertices])
                e_o.to_mesh_clear()
                P_id = np.zeros(len(V_o), dtype=int)
                if "parte" in o.data.attributes:
                    p_vals = np.zeros(len(o.data.vertices), dtype=np.float32)
                    o.data.attributes["parte"].data.foreach_get("value", p_vals)
                    if len(p_vals) == len(V_o):
                        P_id = np.round(p_vals).astype(int)
                present_ids.update(int(x) for x in np.unique(P_id) if x > 0)
                for vi, p_v in enumerate(V_o):
                    pid = int(P_id[vi])
                    if pid <= 0:
                        continue
                    loc, _, k_t, _ = bvh_s.find_nearest(Vector(p_v), 0.03)
                    if loc is None:
                        continue
                    dd = float((Vector(p_v) - loc) @ Vector(N_s[skin.T[k_t]].sum(0)).normalized())
                    if dd < -PEN_DEPTH:
                        counts[pid] = counts.get(pid, 0) + 1
                        worst[pid] = max(worst.get(pid, 0.0), -dd * 1000.0)
            part_res[pose] = (counts, worst)
        print("PENETRACION %s (T | abajo, vertices > %.1f mm bajo piel):" % (btag, PEN_DEPTH * 1000.0))
        cT, wT = part_res["T"]
        cA, wA = part_res["abajo"]
        for pn in PART_NAMES[1:]:
            pid = PART_ID[pn]
            if pid not in present_ids:
                continue
            print("  PEN %-22s T %4d/%5.1f  abajo %4d/%5.1f" % (
                pn, cT.get(pid, 0), wT.get(pid, 0.0), cA.get(pid, 0), wA.get(pid, 0.0)))
        sys.stdout.flush()

    # Rigid-part clearance report at b0 and b100: GAP <part> max_mm median_mm
    for btag in ("b0", "b100"):
        cl.set_keys([body] + obs, BODY[btag])
        pg.reset_pose(rig)
        P["abajo"](rig, 1.0)
        for o in obs:
            if o.data.shape_keys and "Sentada" in o.data.shape_keys.key_blocks:
                o.data.shape_keys.key_blocks["Sentada"].value = 0.0
        bpy.context.view_layer.update()

        e_b = body.evaluated_get(dg)
        m_b = e_b.to_mesh()
        B = np.array([v.co for v in m_b.vertices])
        e_b.to_mesh_clear()
        skin_pts = [tuple(p) for p in B]
        skin_tris = [tuple(t) for t in skin.T]
        bvh_skin = BVHTree.FromPolygons(skin_pts, skin_tris)

        dat = {}
        for o in obs:
            slot_key = o.name.split("_")[1]
            e_o = o.evaluated_get(dg)
            me_o = e_o.to_mesh()
            me_o.calc_loop_triangles()
            V_o = np.array([v.co for v in me_o.vertices])
            T_o = np.array([t.vertices[:] for t in me_o.loop_triangles])
            M_o = np.array([me_o.polygons[t.polygon_index].material_index for t in me_o.loop_triangles])
            e_o.to_mesh_clear()
            P_id = np.zeros(len(V_o), dtype=int)
            if "parte" in o.data.attributes:
                p_vals = np.zeros(len(o.data.vertices), dtype=np.float32)
                o.data.attributes["parte"].data.foreach_get("value", p_vals)
                if len(p_vals) == len(V_o):
                    P_id = np.round(p_vals).astype(int)
            dat[slot_key] = (V_o, T_o, M_o, P_id)

        def _merge_bvh(pairs):
            pts = list(skin_pts)
            tris = list(skin_tris)
            for V_x, T_x in pairs:
                if len(T_x):
                    b_x = len(pts)
                    pts += [tuple(p) for p in V_x]
                    tris += [tuple(b_x + int(k) for k in t) for t in T_x]
            return BVHTree.FromPolygons(pts, tris)

        ref_bvh = {}
        if "pecho" in dat:
            V_c, T_c, M_c, P_c = dat["pecho"]
            bodice_T = T_c[(M_c == LINEN) & np.isin(P_c[T_c[:, 0]], (0, PART_ID["bodice"]))] if len(T_c) else np.zeros((0, 3), int)
            cors_T = T_c[(P_c[T_c].max(1) == PART_ID["corselet"]) | (M_c == CORSET_LEA)] if len(T_c) else np.zeros((0, 3), int)
            cape_T = T_c[np.isin(P_c[T_c[:, 0]], (0, PART_ID["cape"])) & np.isin(M_c, (AC_WHITE_GOLD, AC_SKY, AC_SAGE, AC_WINE, GOLD_TRIM)) & (V_c[T_c, 2].mean(1) > 1.25)] if len(T_c) else np.zeros((0, 3), int)
            bvh_skin_bodice = _merge_bvh([(V_c, bodice_T)])
            bvh_cors = BVHTree.FromPolygons([tuple(p) for p in V_c], [tuple(t) for t in cors_T]) if len(cors_T) else bvh_skin_bodice
            bvh_cape_under = _merge_bvh([(V_c, bodice_T), (V_c, cape_T)])
            hang_pairs = [(V_c, bodice_T), (V_c, cors_T)]
            if "piernas" in dat:
                V_l, T_l, _, _ = dat["piernas"]
                hang_pairs.append((V_l, T_l))
            bvh_hang_under = _merge_bvh(hang_pairs)
            for pn in ("bodice_rim", "collar_plate", "corselet") + tuple("collar_flame_%d" % k for k in range(COLLAR_FLAME_COUNT)):
                ref_bvh[pn] = ("pecho", bvh_skin_bodice)
            ref_bvh["corselet_flame"] = ("pecho", bvh_cors)
            ref_bvh["cape_brooch"] = ("pecho", bvh_cape_under)
            for pn in ("sleeve_top_band_L", "sleeve_top_band_R", "armlet_L", "armlet_R"):
                ref_bvh[pn] = ("pecho", bvh_skin)
            for pn in ("book", "book_chain", "lantern", "lantern_chain", "censer", "censer_chain"):
                ref_bvh[pn] = ("pecho", bvh_hang_under)
            for pn in ("book_attach", "lantern_attach", "censer_attach"):
                ref_bvh[pn] = ("pecho", bvh_cors)

        if "guantes" in dat:
            V_a, T_a, M_a, P_a = dat["guantes"]
            glove_T = T_a[(M_a == GLOVE_SILK) & (P_a[T_a[:, 0]] == 0)] if len(T_a) else np.zeros((0, 3), int)
            bvh_glove_under = _merge_bvh([(V_a, glove_T)])
            for pn in ("gloves_band_L", "gloves_band_R", "glove_flame_L", "glove_flame_R"):
                ref_bvh[pn] = ("guantes", bvh_glove_under)

        if "botas" in dat:
            V_f, T_f, M_f, P_f = dat["botas"]
            boot_upper_T = T_f[(M_f == LEA) & (P_f[T_f[:, 0]] == 0)] if len(T_f) else np.zeros((0, 3), int)
            boot_cuff_T = T_f[np.isin(M_f, (LEA, LEA2)) & (P_f[T_f[:, 0]] == 0)] if len(T_f) else np.zeros((0, 3), int)
            kg_T = T_f[np.isin(P_f[T_f].max(1), (PART_ID["boot_knee_guard_L"], PART_ID["boot_knee_guard_R"]))] if len(T_f) else np.zeros((0, 3), int)
            bvh_boot_upper = _merge_bvh([(V_f, boot_upper_T)])
            bvh_boot_skin = _merge_bvh([(V_f, boot_cuff_T)])
            bvh_kg = BVHTree.FromPolygons([tuple(p) for p in V_f], [tuple(t) for t in kg_T]) if len(kg_T) else bvh_boot_skin
            for pn in ("boot_knee_guard_L", "boot_knee_guard_R"):
                ref_bvh[pn] = ("botas", bvh_boot_skin)
            for pn in ("knee_flame_L", "knee_flame_R"):
                ref_bvh[pn] = ("botas", bvh_kg)
            for pn in ("boot_toe_cap_L", "boot_toe_cap_R"):
                ref_bvh[pn] = ("botas", bvh_boot_upper)

        print("GAPS %s:" % btag)
        for pn in PART_NAMES[1:]:
            if pn not in ref_bvh:
                continue
            slot_key, bvh_ref = ref_bvh[pn]
            V_o, _, _, P_id = dat[slot_key]
            idx = np.flatnonzero(P_id == PART_ID[pn])
            if not len(idx):
                continue
            dists = np.array([bvh_ref.find_nearest(Vector(p))[3] for p in V_o[idx]]) * 1000.0
            print("  GAP %-22s %6.2f %6.2f" % (pn, float(dists.max()), float(np.median(dists))))
        sys.stdout.flush()

    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras"))


def plain(name):
    """The FBX material name: the kit's own without Blender's .001."""
    return name.split(".", 1)[0]


def export_maps():
    """The pre-coloured 2K maps as Blender renders them, texturas/<material>_<base|ms|nor>.png."""
    import shutil
    tex = os.path.join(GAME, "texturas")
    os.makedirs(tex, exist_ok=True)
    for m in mats():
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
    for s in ("legs", "arms", "feet", "chest"):
        finalize_piece(s, built[s], rig, skin, body, dense=dense, sit=(s in ("legs", "chest")), legs_ob=built.get("legs"))
    return built


def export(built=None, seed=0):
    """Export custodia_pecho_s<k>_f.fbx and custodia_piernas_s<k>_f.fbx (k = index in SHEET_SEEDS), and at k == 0 also gloves, boots and maps."""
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
        tmp = os.path.join(ap.OUT, "_tmp_export_custodia_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp
    try:
        for s in slots:
            bpy.ops.wm.open_mainfile(filepath=src_blend)
            src_name = "custodia_%s_f" % NAMES[s]
            name = "custodia_%s_s%d_f" % (NAMES[s], k) if s in ("chest", "legs") else src_name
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
            assert len(set(names)) == len(names) and all(n.startswith("custodia_") for n in names), names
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
    print("SHEET_SEEDS:", SHEET_SEEDS)
    for k_s, sd_s in enumerate(SHEET_SEEDS):
        cc_s, cl_s = variant_chest(sd_s), variant_legs(sd_s)
        print("  sheet[%d] seed=%d: %s/%s/%s/%s/%s/%s | %s/%s" % (
            k_s, sd_s, cc_s["neck"], cc_s["sleeves"], cc_s["tabard"], cc_s["extra"], cc_s["hang"], cc_s["accent"],
            cl_s["skirt"], cl_s["rise"]))
    for note in SHEET_SEED_NOTES:
        print(note)
    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["custodia_%s_f" % NAMES[s]] for s in SLOTS]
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
    for s in ("legs", "arms", "feet", "chest"):
        if s in built:
            finalize_piece(s, built[s], rig, skin, body, dense=("denso" in args), sit=(s in ("legs", "chest")), legs_ob=built.get("legs"))
    obs = [built[s] for s in SLOTS if s in built]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO custodia: %d triangulos" % tot)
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
