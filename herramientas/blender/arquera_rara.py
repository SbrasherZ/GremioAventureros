"""The woman's Rare elven archer cloth set (BASE, seed 0) and independent piece seed variants,
reusing arquera_poco and arquera_comun's machinery and rank-up materials (deep emerald silk with
lower roughness and fine weave normal, silver-leaf embroidery along every edge, green-patinated
brass leaf-scale pauldron on the left shoulder, leather only on bracers and boots):

- pecho (`arquera_rara_pecho_f`): four tops (`top`: `corset` sweetheart silk corset with
  leaf-shaped seams following the bust key directly without cleavage bridging | `corset_crop`
  underbust sweetheart corset with bare midriff | `halter_silk` high-neck halter with open back to
  the waist | `wrap_silk` crossed silk with deep V), optional left-shoulder 3-row leaf-scale
  pauldron (`pauldron`: True/False, rigid Shoulder/UpperArm weights), three capes (`cape`:
  `half_hood` half cape over right shoulder with fallen hood & large leaf brooch on right chest |
  `long_open` long silk cape from both shoulders to ankles, open front | `none`), and optional
  standing collar of small silver leaves (`collar`: `none` | `leaf_collar`).
- brazales (`arquera_rara_brazales_f`): long fingerless silk gloves to above the elbow ending in a
  leaf point with silver-leaf embroidery, plus leather archer bracers over the forearm with tooled
  leaf emblem, brass leaf clasp, silver-leaf cuff trim, and crossed silver lacing.
- piernas (`arquera_rara_piernas_f`): close dark silk shorts, four skirts (`skirt`: `petals`
  two-layer overlapping long petal panels open at the front sides to show the thighs |
  `petals_short` one short petal layer | `slit_long` ankle-length silk skirt with two high side
  slits | `tabard_petal` front and back petal tabards over the shorts), and optional silk sash
  with a silver-leaf buckle-free knot (`sash`: True/False).
- botas (`arquera_rara_botas_f`): over-the-knee leather boots with front cross-lacing, buckled
  ankle strap, dark silk leaf-pointed cuff with silver-leaf embroidery, and sculpted silver leaf
  on each cuff.

Seeds >= 100 are RESERVED for a human-style version made by another session and raise
NotImplementedError('human style: see arquera_comun.HUMAN_SEED0').

Run lines:
    blender --background --factory-startup --python arquera_rara.py -- [seed=N] [nosheet] [medir] [foto=...] [px=600] [semillas=0,11,...] [bustosem=b100]
    blender --background --factory-startup --python arquera_rara.py -- seed=N nosheet export   (for N in 11 22 33 44 55 66 77 0; run 0 last)
    blender --background --factory-startup --python arquera_rara.py -- mapas                   (export 2K grey silk + silver-leaf + brass scale maps only)
    blender --background --factory-startup --python arquera_rara.py -- solohoja [foto=...] [bustosem=b100] [px=600] | solomedir
    blender --background --factory-startup --python arquera_rara.py -- [nokeys] [denso] [chest] [arms] [legs] [feet]

Out: salida/Armaduras/arquera_rara_f.blend, tiles in salida/Armaduras/_tiles_arquera_rara/,
sheets in docs/galeria/personajes/arquera_rara/ (`arquera_rara.png`, `arquera_rara_semillas.png`,
`arquera_rara_semillas_b100.png`), FBXs and 2K textures (seda, plata, escamas) in
Juego/Assets/Resources/Armaduras/.
"""
import itertools
import math
import os
import random
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_arquera_rara")
SHEET_DIR = os.path.join(GALLERY, "arquera_rara")

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

sys.path.insert(0, HERE)
import adornos  # noqa: E402
import arquera_comun as ac  # noqa: E402
import arquera_poco as ap  # noqa: E402
import comun  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402

bf, pp, ape, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit

RARITY, SETNAME = "Raro", "de Arquera Rara"
KIT = os.path.join(ape.OUT, "arquera_rara_f.blend")
GAME = os.environ.get("GAME_OUT") or os.path.normpath(
    os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras")
)
NAMES = ac.NAMES
SLOTS = ac.SLOTS
HUMAN_SEED0 = ac.HUMAN_SEED0

# Material slots: 0..7 align with arquera_comun / arquera_poco so shared helpers match
SILK, SILK2, CAPE, PLATA, CORD, LEA, LEA2, HOJA, CAPE2, SHORTS, ESCAMAS, SASH = range(12)
LINEN, LINEN2, RIBETE = SILK, SILK2, PLATA
TRIS = dict(chest=13500, arms=6200, legs=10400, feet=5200)

# ------------------------------------------------------------------ named geometry measures (metres / radians)

BODY = ac.BODY
BUST_DY_MAX = ac.BUST_DY_MAX

# Bodice & four chest tops
BODICE_EASE = 0.0056                           # silk bodice ease over skin
BODICE_BOT = 0.942                             # waist bottom tucked inside skirt top / sash
CORSET_DIP_Z = 1.226                           # sweetheart center front dip (keeps sternum hugged)
CORSET_CUP_Z = 1.298                           # sweetheart cup arch peak (clears 2.6 cm nipple radius)
CORSET_SIDE_Z = 1.222                          # underarm side edge height
CORSET_BACK_Z = 1.206                          # back corset top height
CORSET_BACK_DIP = 0.014                        # subtle center-back sweetheart dip
CORSET_CUP_SPAN = 0.048                        # |x| where sweetheart arch reaches cup height
CORSET_SIDE_SPAN = (0.098, 0.132)              # |x| transition from cup arch to side underarm
CORSET_CROP_H = 0.775                          # underbust crop hem height (normalized bust height)
CORSET_CROP_POINT_H = 0.032                    # subtle center-front pointed corset hem drop
CORSET_SEAM_Z = (0.960, 1.285)                 # vertical span for curved leaf-shaped corset seams
CORSET_CROP_SEAM_Z = (1.145, 1.285)            # vertical span for leaf seams on corset_crop
CORSET_SEAM_GROOVE = 0.0011                    # recessed silk leaf-seam groove depth
CORSET_SEAM_PIPE_W = 0.0022                    # thin silver piping width along outer leaf seam
CORSET_SEAM_PIPE_T = 0.0009                    # thin silver piping proud height

HALTER_BAND_LOW = ap.HALTER_BAND_LOW
HALTER_BAND_HI = ap.HALTER_BAND_HI
HALTER_W_CHEST = 0.150                         # outer cup coverage width at nipple height
HALTER_W_NECK = 0.058                          # strap width entering halter neck collar
HALTER_BACK_OPEN_Z = (0.992, 1.372)            # open back teardrop/cutout from waist to nape
HALTER_BACK_OPEN_W = 0.084                     # open back max half-width

WRAP_Z = (1.202, 1.402)                        # crossed wrap deep V bottom & shoulder top
WRAP_W = 0.050                                 # crossed wrap V half-width at shoulder top
WRAP_GROW_W = 0.010                            # extra V half-width at bust 100
WRAP_TIP_R = 0.008                             # rounded V apex radius
WRAP_BAND_W = 0.013                            # width of diagonal wrap cross bands

TRIM_W = 0.0150                                # silver-leaf embroidered trim width along edges (wide enough to read the leaf row)
TRIM_T = 0.0018                                # trim proud thickness over silk
RAY_FRONT_Y = ap.RAY_FRONT_Y
RAY_FRONT_LEN = ap.RAY_FRONT_LEN
CHEST_BRIDGE_OUT_MARGIN = ap.CHEST_BRIDGE_OUT_MARGIN
CHEST_BRIDGE_Y_SPAN = ap.CHEST_BRIDGE_Y_SPAN

# Left-shoulder 3-row leaf-scale pauldron (ESCAMAS)
PAULDRON_BASE_EASE = 0.0030                    # clearance over dressed shoulder / cape (kept under 4 mm: sits ON the shoulder)
PAULDRON_CAPE_ADD = 0.0020                     # extra clearance when worn over long_open cape
PAULDRON_SCALE_THICK = 0.0018                  # solid scale thickness
PAULDRON_SCALE_FLARE = 0.0014                  # outward radial flare toward scale tip
PAULDRON_SCALE_CURV = 0.055                    # wrap radius ~ shoulder radius: scales hug the cap (0.110 left edges standing off)
PAULDRON_STEP_SAME_ROW = 0.0009                # odd/even radial step within row preventing intersection
PAULDRON_ROWS = (
    # (theta_rad from outward axis toward the arm's down axis (negative = over the top of the shoulder),
    #  max |psi| around the arm, scale_len, scale_half_w, row_ease (upper row rides higher: roof tiles),
    #  Shoulder bone share of the weights, rest goes to UpperArm)
    (-0.85, 1.85, 0.048, 0.019, 0.0064, 1.0),
    (-0.32, 1.85, 0.048, 0.019, 0.0048, 0.7),
    (0.20, 1.85, 0.048, 0.019, 0.0032, 0.3),
    (0.70, 1.85, 0.048, 0.019, 0.0, 0.0),
)
PAULDRON_COL_ARC = 0.0250                      # nominal arc between scale centres in a row (brick-staggered half a step per row)
PAULDRON_R_NOM = 0.060                         # nominal cap radius used to turn the arc into an angle
PAULDRON_GUIDE_PSI = 2.0                       # guide surface half-span in psi
PAULDRON_GUIDE_N = 41                          # guide samples across psi
PAULDRON_LONG_K = 1.0                          # lengthwise bend of a scale (1 = follows a sphere of the cap radius, fades down the arm)
PAULDRON_CURV_MUL = 1.7                        # across-curvature radius = ring radius x this (flatter scales, less tube-like)
PAULDRON_STRAP_GAP = 0.004                     # strap ring sits this far below the lowest row's tips
PAULDRON_ARM_W = 0.5                           # skin triangles with mean UpperArm+Shoulder weight above this form the arm guide BVH
PAULDRON_LAYER_MAX = 0.012                     # a cloth hit up to this much beyond the arm skin counts as a layer on the arm
PAULDRON_EDGE_PSI = 0.10                       # scales stop this far inside the valid psi range
PAULDRON_RIB_H = 0.0005                        # midrib height above the blade (subtle)
PAULDRON_TIP_EXP = 0.75                        # outline tip exponent (<1 = rounder, softer tip)
PAULDRON_CLEAR = 0.0030                        # minimum clearance over shoulder/arm skin
PAULDRON_STRAP_S = 0.065                       # strap ring distance below the shoulder joint along the upper arm
PAULDRON_STRAP_R = 0.0024                      # strap tube radius (leather)
PAULDRON_STRAP_N = 16                          # points around the strap ring
PAULDRON_STRAP_FALLBACK_R = 0.040              # arm radius used if a strap ray misses the skin

# Capes (half_hood + large leaf brooch on right chest, and long_open to ankles)
CAPE_AXIS = ac.CAPE_AXIS
CAPE_TOP_Z = 1.438
HALF_CAPE_DROP = (0.205, 0.340, 0.435)         # half cape drop (front, right shoulder -X, back)
HALF_CAPE_POINTS = 6                           # leaf points along half cape hem
HALF_CAPE_POINT_D = 0.052                      # leaf point depth on half cape
HALF_CAPE_EASE = 0.0108                        # clearance over right shoulder & bodice
HALF_CAPE_SPAN = (-2.55, -0.14)                # right-shoulder (-X) top span
HALF_CAPE_SPAN_BOT = (-2.75, -0.58)            # diagonal lower hem spread
HALF_CAPE_NU, HALF_CAPE_NV = 37, 20

BROOCH_LEN = 0.056                             # large leaf brooch length on right chest
BROOCH_HALF_W = 0.022                          # large leaf brooch half-width
BROOCH_LIFT = 0.0024                           # brooch normal lift over cape edge
CAPE_STRAP_Z = 1.396
CAPE_STRAP_TARGET_X = 0.054
CAPE_STRAP_R = 0.0022

LONG_CAPE_TOP_Z = 1.416                        # long open cape top at nape
LONG_CAPE_TOP_Z_FRONT = 1.396                  # front shoulder corner Z
LONG_CAPE_BOT_Z = 0.155                        # ankle-length valley Z
LONG_CAPE_POINT_D = 0.058                      # scalloped leaf point depth at ankle hem
LONG_CAPE_POINTS = 6                           # leaf points across ankle hem
LONG_CAPE_SPAN_TOP = (0.72, 2.0 * math.pi - 0.72)  # both shoulders, open front
LONG_CAPE_SPAN_BOT = (1.88, 2.0 * math.pi - 1.88)  # behind legs (clears hanging arms)
LONG_CAPE_HALF_W_UPPER = 0.225
LONG_CAPE_HALF_W_BOT = 0.335
LONG_CAPE_BACK_Y = 0.095
LONG_CAPE_BACK_Y_FLARE = 0.068
LONG_CAPE_EASE_TOP = 0.0095
LONG_CAPE_EASE_BODY = 0.0220
LONG_CAPE_FLARE = 0.055
LONG_CAPE_FOLD_AMP = 0.0075
LONG_CAPE_NU, LONG_CAPE_NV = 39, 32
LONG_CAPE_CLASP_SCALE = 0.92
LONG_CAPE_CLEAR = 0.012

CAPE_SIT_MIN_Z = 0.042                         # minimum back cape hem Z when sitting
CAPE_SIT_BACK_PUSH = 0.105                     # trailing backward sweep zone near seat floor
CAPE_SIT_BACK_Y = 0.02                         # Y behind hip axis identifying back cape in sit_drape

# Standing collar of small silver leaves (leaf_collar)
COLLAR_EASE = 0.0078                           # clearance over neck skin
COLLAR_HALTER_ADD = 0.0032                     # extra radius clearance over halter neck band
COLLAR_BAND_Z = (-0.006, 0.010)                # slim supporting collar band relative to Neck bone
COLLAR_LEAF_ANGLES = (
    -2.35, -1.90, -1.45, -1.00, -0.55,
    math.pi,
    0.55, 1.00, 1.45, 1.90, 2.35,
)                                              # 11 overlapping small silver leaves around neck/nape
COLLAR_LEAF_LEN = 0.036                        # leaf height up from collar base
COLLAR_LEAF_W = 0.013                          # leaf half-width
COLLAR_LEAF_FLARE = 0.012                      # gentle outward tilt away from neck/jaw
COLLAR_LEAF_STEP = 0.0024                      # alternating radial offset preventing overlap intersection

# Arms: long fingerless silk gloves to above elbow + leather bracers
GLOVE_S0 = -0.24                               # starts above elbow (~5.5 cm past LowerArm toward UpperArm)
GLOVE_POINT = 0.14                             # outer upper-arm leaf-point rise (fraction of forearm)
GLOVE_EASE = 0.0026                            # close silk glove ease over arm/hand skin
GLOVE_TOP_TRIM_W = 0.0078                      # silver-leaf trim width at upper leaf-pointed opening
GLOVE_HAND_TRIM_W = 0.0040                     # delicate silver piping at fingerless knuckle opening
BRACER_S0 = ac.BRACER_S0
BRACER_S1 = ac.BRACER_S1
BRACER_ZIG = ac.BRACER_ZIG
BRACER_EASE = 0.0056                           # clears silk glove (0.0026) cleanly
BRACER_CLASP_SCALE = 0.76                      # green-brass leaf clasp centered on tooled bracer leaf

# Legs: dark silk shorts, 4 skirts, silk sash + silver-leaf knot
SHORTS_TOP = ac.SHORTS_TOP
SHORTS_IN = ac.SHORTS_IN
SHORTS_OUT = ac.SHORTS_OUT
SHORTS_EASE = ac.SHORTS_EASE

SKIRT_TOP = ac.SKIRT_TOP
HANG_MAP_BOT = 0.30                            # must equal ac.hang's fixed cj.sheet bottom (shapes must match)
# shortcut: below 0.30 m the ankle skirt is not checked against the calves by hang_map; pass S["bottom"] through ac.hang when arquera_comun is free to edit

# Two-layer petal skirt (base: open at front sides +-0.48..0.95 rad to show thighs)
PETAL_UNDER_BACK_SPAN = (2.28, 2.0 * math.pi - 2.28)
PETAL_UNDER_BACK_Z = (0.625, 0.415)            # (side arch Z, petal tip Z)
PETAL_UNDER_SIDE_Z = (0.725, 0.545)
PETAL_UNDER_FRONT_Z = (0.745, 0.565)
PETAL_OVER_BACK_Z = (0.765, 0.620)
PETAL_OVER_SIDE_Z = (0.805, 0.685)
PETAL_OVER_FRONT_Z = (0.820, 0.700)

# Short one-layer petal skirt
PETAL_SHORT_Z = (0.850, 0.765)                 # (side arch Z, petal tip Z)

# Long ankle slit skirt
SLIT_LONG_Z = 0.175                            # ankle valley Z
SLIT_LONG_DROP = 0.032                         # gentle scalloped petal point depth
SLIT_LONG_APEX_Z = 0.905                       # high hip slit apex
SLIT_LONG_HALF_F = 0.90                        # front panel half-angle
SLIT_LONG_HALF_B = 1.12                        # back panel half-angle

# Front and back petal tabards
TABARD_TOP_Z = 0.968
TABARD_FRONT_Z = (0.745, 0.665)                # (side arch Z, petal tip Z): mid-thigh
TABARD_BACK_Z = (0.725, 0.645)
TABARD_HALF_ANG = 0.78                         # each tabard spans +-0.78 rad round the hips (~26 cm of cloth in front)
TABARD_PANELS = 3                              # overlapping petal panels per tabard
TABARD_OVERLAP = 0.12                          # rad of overlap between neighbouring panels
TABARD_SIDE_RISE = 0.030                       # outer panels' hems sit this much higher than the centre one
TABARD_EASE = (0.0085, 0.0165)                 # outer panels; the centre panel rides over them
TABARD_CENTRE_ADD = 0.0042                     # extra ease of the centre panel (overlaps its neighbours)

# Silk sash + buckle-free silver-leaf knot
SASH_Z = 0.962
SASH_H = 0.044
SASH_EASE = 0.0116
SASH_KNOT_T = 0.85                             # front-left hip knot angle (rad)
SASH_TAIL_LENS = (0.285, 0.215)
SASH_TAIL_W = 0.048
SASH_LEAF_LEN = 0.038                          # silver leaf on buckle-free sash knot
SASH_LEAF_W = 0.015

# Over-the-knee boots
BOOT_Z0 = ac.BOOT_Z0
BOOT_Z1 = 0.615                                # higher shaft extending over the knee (knee ~0.548)
BOOT_CUFF_Z0 = 0.538                           # leaf-pointed cuff bottom tips
BOOT_CUFF_Z1 = 0.628                           # dark silk cuff top edge
BOOT_CUFF_ZIG = (6, 0.044, "pico")
BOOT_CUFF_EASE = 0.0104                        # clears leather shaft (0.0056)
BOOT_CUFF_LEAF_Z = 0.586                       # silver leaf on boot cuff height
BOOT_CUFF_LEAF_PHI = 0.32                      # outer-front angle for cuff silver leaf
BOOT_CUFF_LEAF_LEN = 0.042
BOOT_CUFF_LEAF_W = 0.016
BOOT_LACE_Z = (0.215, 0.475)                   # front cross-lacing up shin (stops below knee bend)
BOOT_LACE_CROSS = 6
BOOT_LACE_W = 0.016
BOOT_LACE_R = 0.0019
BOOT_STRAP_Z = 0.192

# ------------------------------------------------------------------ palettes & seed tables

def _hex_srgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


# PALS 0..4:
# 0 emerald+silver (base), 1 night blue+silver, 2 wine red+silver,
# 3 forest green+bronze embroidery (warm, human air), 4 white silk+silver (high elf)
SILVER_THREAD = _hex_srgb("#dce2ea")
SILVER_THREAD_HI = _hex_srgb("#f4f7fb")
BRONZE_THREAD = _hex_srgb("#c8904c")
BRONZE_THREAD_HI = _hex_srgb("#ecc27e")

PALS = (
    dict(
        name="emerald",
        cloth=_hex_srgb("#196044"), cloth_d=_hex_srgb("#10402d"),
        cape=_hex_srgb("#144e37"), cape_d=_hex_srgb("#0d3525"),
        sash=_hex_srgb("#227554"),
        trim=SILVER_THREAD, trim_hi=SILVER_THREAD_HI, trim_mix=0.28,
    ),
    dict(
        name="night_blue",
        cloth=_hex_srgb("#1d2e54"), cloth_d=_hex_srgb("#111d38"),
        cape=_hex_srgb("#182647"), cape_d=_hex_srgb("#0f182e"),
        sash=_hex_srgb("#2c4478"),
        trim=SILVER_THREAD, trim_hi=SILVER_THREAD_HI, trim_mix=0.28,
    ),
    dict(
        name="wine_red",
        cloth=_hex_srgb("#61192a"), cloth_d=_hex_srgb("#3f0e1a"),
        cape=_hex_srgb("#4c1321"), cape_d=_hex_srgb("#310a14"),
        sash=_hex_srgb("#7a2439"),
        trim=SILVER_THREAD, trim_hi=SILVER_THREAD_HI, trim_mix=0.28,
    ),
    dict(
        name="forest_bronze",
        cloth=_hex_srgb("#334e28"), cloth_d=_hex_srgb("#21341a"),
        cape=_hex_srgb("#3f582e"), cape_d=_hex_srgb("#293c1d"),
        sash=_hex_srgb("#6d4e29"),
        trim=BRONZE_THREAD, trim_hi=BRONZE_THREAD_HI, trim_mix=0.28,
    ),
    dict(
        name="high_elf",
        cloth=_hex_srgb("#e8ece4"), cloth_d=_hex_srgb("#c6d0c1"),
        cape=_hex_srgb("#dce3d7"), cape_d=_hex_srgb("#b7c2b1"),
        sash=_hex_srgb("#cdd8c6"),
        trim=SILVER_THREAD, trim_hi=SILVER_THREAD_HI, trim_mix=0.16,
    ),
)

SHORTS_COL = _hex_srgb("#1c241f")
BRASS_SCALE_COL = _hex_srgb("#a8873a")     # bright antique brass: green patina read as moss/foliage
BRASS_SCALE_EDGE = _hex_srgb("#e3cb7c")
ESCAMAS_MOTTLE = 0.16                      # brass tone spread from the plate noise (was 0.45: mottled, crumpled)
ESCAMAS_NOR = 0.25                         # scale normal strength (was 1.4)
SILK_SHEEN = 0.45
SILK_UV_V_METAL = 0.11                         # v coordinate inside plata_maps pure metallic piping band

BASE_CHEST = dict(top="corset", pauldron=True, cape="half_hood", collar="none")
BASE_LEGS = dict(skirt="petals", sash=True)
BASE = dict(BASE_CHEST, **BASE_LEGS)
F_BASE_CHEST = ("corset", True, "half_hood", "none")
F_BASE_LEGS = ("petals", True)

TOPS = ("corset", "corset_crop", "halter_silk", "wrap_silk")
PAULDRONS = (True, False)
CAPES = ("half_hood", "long_open", "none")
COLLARS = ("none", "leaf_collar")

SKIRTS = ("petals", "petals_short", "slit_long", "tabard_petal")
SASHES = (True, False)

# 8 sheet seeds (< 100), every option appears at least twice and all 5 palettes appear
SHEET_SEEDS = (0, 11, 22, 33, 44, 55, 66, 77)
_SHEET_TARGETS = {
    0: (F_BASE_CHEST, F_BASE_LEGS, 0, "base"),
    11: (("corset_crop", True, "none", "none"), ("petals_short", True), 1, "Corsé corto"),
    22: (("halter_silk", False, "long_open", "none"), ("slit_long", False), 2, "Halter y capa larga"),
    33: (("wrap_silk", True, "none", "leaf_collar"), ("tabard_petal", True), 3, "Cruzado y collar"),
    44: (("corset", False, "long_open", "leaf_collar"), ("petals", False), 4, "Alta elfa"),
    55: (("corset_crop", False, "half_hood", "none"), ("slit_long", True), 1, "Capucha corta"),
    66: (("halter_silk", True, "none", "none"), ("petals_short", False), 0, "Halter con hombrera"),
    77: (("wrap_silk", False, "half_hood", "leaf_collar"), ("tabard_petal", False), 2, "Cruzado y capucha"),
}
_SHEET_PALS = {sd: spec[2] for sd, spec in _SHEET_TARGETS.items()}
_ORDER = {}


def _check_seed(seed):
    if seed >= HUMAN_SEED0:
        raise NotImplementedError("human style: see arquera_comun.HUMAN_SEED0")


def _combos_chest():
    """All 48 Rare chest combos."""
    return list(itertools.product(TOPS, PAULDRONS, CAPES, COLLARS))


def _combos_legs():
    """All 8 Rare legs combos."""
    return list(itertools.product(SKIRTS, SASHES))


def _order(combos, base, slot_idx):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and allc[0] == base
        rest = list(allc[1:])
        random.Random(20261206 + 71 + slot_idx).shuffle(rest)
        ordered = [base] + rest
        n = len(ordered)
        pinned = {0}
        for sd, spec in _SHEET_TARGETS.items():
            if sd == 0:
                continue
            target = spec[slot_idx]
            idx = sd % n
            assert idx not in pinned, (sd, idx)
            cur = ordered.index(target)
            ordered[idx], ordered[cur] = ordered[cur], ordered[idx]
            pinned.add(idx)
        assert len(ordered) == len(allc) and len(set(ordered)) == len(allc)
        _ORDER[key] = ordered
    return _ORDER[key]


def seeds(slot=None):
    """Number of variants per independent piece."""
    nc = len(_order(_combos_chest, F_BASE_CHEST, 0))
    nl = len(_order(_combos_legs, F_BASE_LEGS, 1))
    if slot == "chest":
        return nc
    if slot == "legs":
        return nl
    return nc, nl


def default_sheet_seeds():
    """8 seeds covering every Rare option and palette."""
    return list(SHEET_SEEDS)


def palette_for(seed):
    """Deterministic palette index 0..4."""
    _check_seed(seed)
    if seed in _SHEET_PALS:
        return _SHEET_PALS[seed]
    return 0 if seed == 0 else ((seed * 3 + 1) % len(PALS))


def variant_chest(seed=0):
    """Chest variant dict for `seed` (raises NotImplementedError if seed >= 100)."""
    _check_seed(seed)
    o = _order(_combos_chest, F_BASE_CHEST, 0)
    idx = seed % len(o)
    top, pld, cap, col = o[idx]
    return dict(BASE_CHEST, top=top, pauldron=pld, cape=cap, collar=col,
                pal=palette_for(seed), seed=idx)


def variant_legs(seed=0):
    """Legs variant dict for `seed` (raises NotImplementedError if seed >= 100)."""
    _check_seed(seed)
    o = _order(_combos_legs, F_BASE_LEGS, 1)
    idx = seed % len(o)
    sk, sa = o[idx]
    return dict(BASE_LEGS, skirt=sk, sash=sa, pal=palette_for(seed), seed=idx)


def variant(seed=0):
    """Combined chest + legs variant dict for `seed`."""
    _check_seed(seed)
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(c, **l, pal=palette_for(seed), seed=seed, seed_chest=c["seed"], seed_legs=l["seed"])


# ------------------------------------------------------------------ 2K PBR materials & maps (seda, plata, escamas)

PLAIN = {
    SILK: "arquera_rara_seda",
    SILK2: "arquera_rara_seda2",
    CAPE: "arquera_rara_capa",
    PLATA: "arquera_rara_plata",
    CORD: ac.PLAIN[ac.CORD],
    LEA: ac.PLAIN[ac.LEA],
    LEA2: ac.PLAIN[ac.LEA2],
    HOJA: ac.PLAIN[ac.HOJA],
    CAPE2: "arquera_rara_capa2",
    SHORTS: "arquera_rara_short",
    ESCAMAS: "arquera_rara_escamas",
    SASH: "arquera_rara_faja",
}
_MAT_CFG = [None]
GREY = (0.50, 0.50, 0.50)

SILK_NOR_STRENGTH = 0.22                       # low normal strength: smooth silk, folds come from geometry
SILK_CAPE_NOR_MUL = 1.2                        # capes a touch more textured than the rest
SILK_ROUGH = (0.38, 0.50)                      # satin, not latex: 0.20-0.30 read as wet vinyl
SILK_GRAIN = 1.0                               # scan contrast carried into the albedo (was 2.4)
SILK_WEAVE_PX = 8                              # fine weave period in pixels of the 2K normal map
SILK_WEAVE_SLOPE = 0.30                        # weave normal tilt (x, y) before normalising
SILK_NOR_FILE = "arquera_rara_seda_tejido_nor.png"
SILK_CFG = dict(
    at.DECOR_BORDE, emit=0.0, src="crepe_satin", alb=False,
    rep=4.2, nor=SILK_NOR_STRENGTH, mix=0.28, grain=SILK_GRAIN, rough=SILK_ROUGH,
)

PLATA_MAP_TAG = "_hojas"                       # cache-busting tag for the silver embroidery maps
PLATA_LEAF_N = 8                               # leaves per 0.24 m tile: one every 3 cm
PLATA_LEAF_L = 0.017                           # flat silver leaf length along the band (1.7 cm)
PLATA_LEAF_HW = 0.0036                         # leaf half-width
PLATA_LEAF_Y = 0.58                            # leaf row height as a fraction of the 2.4 cm band (inside the piping)


def silk_weave_nor():
    """2K tiling fine plain-weave normal map (shared by every silk material); returns its path."""
    path = os.path.join(pp.MAPS, SILK_NOR_FILE)
    if os.path.exists(path):
        return path
    os.makedirs(pp.MAPS, exist_ok=True)
    n = 2048
    a = 2.0 * math.pi * np.arange(n) / SILK_WEAVE_PX
    nx = np.broadcast_to(-SILK_WEAVE_SLOPE * np.sin(a)[None, :], (n, n))    # warp threads (columns)
    ny = np.broadcast_to(-SILK_WEAVE_SLOPE * np.sin(a)[:, None], (n, n))    # weft threads (rows)
    nrm = np.dstack([nx, ny, np.ones((n, n))])
    nrm = nrm / np.linalg.norm(nrm, axis=2, keepdims=True)
    pp._save(np.dstack([0.5 * nrm + 0.5, np.ones((n, n))]), (n, n), path, False)
    return path


def silk_mat(name, cfg, sheen):
    """Silk material: scan base and roughness maps, but the fine weave normal instead of the coarse scan one."""
    m = bpy.data.materials.get(name)
    if m:
        return m
    maps = dict(pp.unity_maps(name, cfg), nor=silk_weave_nor())
    return pp.pbr_mat(name, dict(cfg, maps=maps), sheen=sheen)


def plata_maps(name, silk_under, col_main, col_hi):
    """2K silver-leaf (or bronze) embroidery map: thin metallic piping rim + repeating leaf motif on silk."""
    out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (name, k)) for k in ("base", "ms", "nor")}
    if all(os.path.exists(p) for p in out.values()):
        return out
    os.makedirs(pp.MAPS, exist_ok=True)
    cv = gr.Cloth2K(gr.maps_of(silk_under), 4.2, ac.VINE_U, ac.VINE_V)
    c_main = tuple(comun.srgb_to_linear(c) for c in col_main)
    c_hi = tuple(comun.srgb_to_linear(c) for c in col_hi)
    W, H = cv.w, cv.h

    # Solid metallic piping band along outer rim (y in [0, 0.22 * H], sampled by uv v ~ 0.0..0.22)
    for y_pipe, w_pipe, col_p in ((0.0024, 0.0024, c_hi), (0.0048, 0.00075, c_main)):
        cv.leaf([(0.0, y_pipe), (W, y_pipe)], lambda t, wp=w_pipe: wp, col_p, wrap=W)

    # Delicate inner dashed stitch line near silk transition
    n_dash = 16
    step = W / n_dash
    for k in range(n_dash):
        x0 = k * step + 0.0025
        cv.leaf([(x0, H - 0.0024), (x0 + step * 0.52, H - 0.0024)], lambda t: 0.00050, c_main, wrap=W)

    # Thin silver stem just inside the piping, with a row of flat silver leaves along it
    yc = PLATA_LEAF_Y * H
    cv.leaf([(0.0, yc), (W, yc)], lambda t: 0.00045, c_main, wrap=W)
    for k in range(PLATA_LEAF_N):
        x0 = (k + 0.5) * W / PLATA_LEAF_N - 0.5 * PLATA_LEAF_L
        cv.leaf(
            [(x0, yc), (x0 + PLATA_LEAF_L, yc)],
            lambda t: PLATA_LEAF_HW * math.sin(math.pi * min(1.0, 0.10 + 0.90 * t)) ** 0.85 + 0.00018,
            c_hi, wrap=W,
        )
        cv.leaf(                                                           # leaf midrib
            [(x0 + 0.14 * PLATA_LEAF_L, yc), (x0 + 0.86 * PLATA_LEAF_L, yc)],
            lambda t: 0.00035, c_main, wrap=W,
        )

    # Give metallic thread glint on piping & embroidered leaves
    thread_mask = cv.hgt > 0.0001
    cv.maps["ms"][thread_mask, :3] = 0.68
    cv.maps["ms"][thread_mask, 3] = 0.72
    cv.save(out)
    return out


def escamas_maps(name, col=BRASS_SCALE_COL, edge_col=BRASS_SCALE_EDGE):
    """2K green-patinated brass leaf-scale maps (verdigris hollows, warm brass ridges & fine leaf grain)."""
    out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (name, k)) for k in ("base", "ms", "nor")}
    if all(os.path.exists(p) for p in out.values()):
        return out
    os.makedirs(pp.MAPS, exist_ok=True)
    n = 2048
    res = pp._res("blue_metal_plate")
    rough, _ = pp._pixels("blue_metal_plate_rough_%s.jpg" % res, False)
    nor_src, _ = pp._pixels("blue_metal_plate_nor_gl_%s.jpg" % res, False)
    H, W = rough.shape[:2]
    y_i, x_i = np.meshgrid(np.arange(n), np.arange(n), indexing="ij")
    r_tex = rough[y_i % H, x_i % W, 0]

    # Subtle brushed leaf-vein streaks + patina variation
    vein = 0.5 + 0.5 * np.sin(2.0 * math.pi * (x_i * 0.4 + y_i * 1.8) / 22.0)
    A = np.array([comun.srgb_to_linear(c) for c in col], np.float32)
    E = np.array([comun.srgb_to_linear(c) for c in edge_col], np.float32)
    patina = np.clip(0.5 + (r_tex - r_tex.mean()) * 2.8 + 0.08 * (vein - 0.5), 0.0, 1.0)
    lin = np.clip(A[None, None, :] * (0.86 + ESCAMAS_MOTTLE * (1.0 - r_tex[..., None])) + 0.28 * (1.0 - patina[..., None]) * (E[None, None, :] - A[None, None, :]), 0.0, 1.0)
    srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.maximum(lin, 1e-6) ** (1.0 / 2.4) - 0.055)
    pp._save(np.dstack([srgb, np.ones((n, n))]), (n, n), out["base"], True)

    r_val = 0.24 + 0.30 * r_tex
    smooth = np.clip(1.0 - r_val, 0.25, 0.85)
    metal = np.full((n, n), 0.78, np.float32)
    pp._save(np.dstack([metal, metal, metal, smooth]), (n, n), out["ms"], False)

    nor_2k = nor_src[y_i % nor_src.shape[0], x_i % nor_src.shape[1], :3]
    pp._save(np.dstack([nor_2k, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def mats(_set=None):
    """Build the 12 PBR 2K materials for the active Rare palette."""
    cfg = _MAT_CFG[0] or {}
    pi = cfg.get("pal", 0)
    pal = PALS[pi % len(PALS)]
    ptag = "" if pi == 0 else "_p%d" % pi

    ac._MAT_CFG[0] = None
    ac_m = ac.mats()

    s_cfg = dict(SILK_CFG, mix=pal.get("trim_mix", SILK_CFG["mix"]))
    c_cfg = dict(s_cfg, rep=3.8, nor=SILK_NOR_STRENGTH * SILK_CAPE_NOR_MUL)

    silk = silk_mat(PLAIN[SILK] + ptag, dict(s_cfg, col=pal["cloth"]), SILK_SHEEN)
    silk2 = silk_mat(PLAIN[SILK2] + ptag, dict(s_cfg, col=pal["cloth_d"]), SILK_SHEEN)
    cape = silk_mat(PLAIN[CAPE] + ptag, dict(c_cfg, col=pal["cape"]), SILK_SHEEN)
    cape2 = silk_mat(PLAIN[CAPE2] + ptag, dict(c_cfg, col=pal["cape_d"]), SILK_SHEEN)
    shorts = silk_mat(PLAIN[SHORTS], dict(s_cfg, col=SHORTS_COL), SILK_SHEEN * 0.7)
    sash = silk_mat(PLAIN[SASH] + ptag, dict(s_cfg, rep=4.6, col=pal["sash"]), SILK_SHEEN * 1.15)
    # no adornos.wrinkle on silk: it writes its crinkles into the shared weave map file and stacks every run (read as pebbled leather)

    plata = pp.pbr_mat(PLAIN[PLATA] + ptag, dict(
        maps=plata_maps(PLAIN[PLATA] + ptag + PLATA_MAP_TAG, silk2, pal["trim"], pal["trim_hi"]),
        rep=1.0, nor=1.5, metal=0.0, emit=0.0, col=pal["trim"],
    ), sheen=SILK_SHEEN)
    escamas = pp.pbr_mat(PLAIN[ESCAMAS], dict(
        maps=escamas_maps(PLAIN[ESCAMAS]),
        rep=4.0, nor=ESCAMAS_NOR, metal=0.50, emit=0.12, col=BRASS_SCALE_COL,
    ))

    return [
        silk, silk2, cape, plata,
        ac_m[ac.CORD], ac_m[ac.LEA], ac_m[ac.LEA2], ac_m[ac.HOJA],
        cape2, shorts, escamas, sash,
    ]


def _plain_mat_name(name):
    """Map runtime variant material name back to its plain FBX name."""
    base = name.split(".", 1)[0]
    for prefix in (
        PLAIN[SILK2], PLAIN[SILK],
        PLAIN[CAPE2], PLAIN[CAPE],
        PLAIN[SHORTS], PLAIN[PLATA], PLAIN[ESCAMAS], PLAIN[SASH],
        PLAIN[CORD], PLAIN[LEA2], PLAIN[LEA], PLAIN[HOJA],
    ):
        if base == prefix or base.startswith(prefix + "_"):
            return prefix
    raise AssertionError("Material desconocido en export: %s" % name)


# ------------------------------------------------------------------ assembly & UVs

def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    """Assemble one Rare slot object with custom UVs and rarity tags."""
    _MAT_CFG[0] = cfg
    keep_r = cl.RARITY
    cl.RARITY = RARITY
    try:
        cj.mats = mats
        ob = cj.piece("arquera_rara_%s_f" % NAMES[slot], "rara", body, rig, skin, layers, decos, keys)
    finally:
        cl.RARITY = keep_r
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, "Tela", "Ligera"
    if cfg is not None and slot in ("chest", "legs"):
        ob["semilla"], ob["variantes"] = cfg.get("seed", 0), seeds(slot)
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
    ac.own_uv(ob)
    ac.drop_unused_materials(ob)
    return ob


def silver_edging(L, w, keep_fn=None, step=0.005, t=TRIM_T):
    """Build silver-leaf embroidered trim (PLATA) on selected boundary loops of layer L."""
    return ap.vine_edging(L, w, keep_fn=keep_fn, step=step, t=t)


def _silver_uv_tuple():
    """UV inside the pure metallic silver piping band of plata_maps."""
    return (0.5, SILK_UV_V_METAL, 0.0)


def _solid_with_uv(car, part, W, p, uv_val=None):
    """Add a rigid sculpted solid to Car with optional custom uv_propia per vertex."""
    b = len(car.V)
    ac.solid(car, part, W, p)
    if uv_val is not None:
        n = len(part[0])
        car.uv3[b:b + n] = [uv_val] * n


# ------------------------------------------------------------------ chest: 4 tops, leaf-scale pauldron, capes, leaf collar

class RaraBodiceLayer(cj.Even):
    """Fitted Rare silk bodice:
    - corset / corset_crop: follows the bust shape keys directly (torso=False) without cleavage bridging.
    - halter_silk / wrap_silk: bridges cleanly onto closed_ref's bust bridge across Bust 0..100.
    """

    def __init__(self, *args, top="corset", hipf=0.0, closed_ref=None, **kwargs):
        self.top = top
        self.hipf = hipf
        self.closed_ref = closed_ref
        super().__init__(*args, **kwargs)
        if self.passes:
            self.passes = [self.passes[0]]

    def _open_hw(self, z, bust_u):
        if self.top == "wrap_silk":
            z0, z1 = WRAP_Z
            zc, _ = ac.v_tip_zc(z0, z1, WRAP_W, WRAP_TIP_R)
            w_top = WRAP_W + WRAP_GROW_W * bust_u
            return np.where(z - z0 > zc - WRAP_TIP_R, ac.v_half_width(z, z0, z1, w_top, WRAP_TIP_R), 0.0)
        return np.zeros_like(z)

    def shape(self, P, NP):
        self.shaped_P = P
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if already:
            return G, wall

        # Corsets follow the bust key directly without cleavage bridging, keeping skin clear at Bust 100
        if self.top in ("corset", "corset_crop"):
            if P is not self.skin.P0:
                G_prev = G
                bf.EASE = max(0.0025, self.ease - CORSET_SEAM_GROOVE - 0.0004)
                bf.FACE_EASE = max(0.0020, self.ease - CORSET_SEAM_GROOVE - 0.0008)
                G = self.cl.out_of_skin(G, P, None)
                Nc = bf.vnormals(G, self.cl.T)
                wall = wall + (G[self.bidx] - G_prev[self.bidx])
                self.last = (G, Nc)
            return G, wall

        if self.closed_ref is None:
            return G, wall

        G_ref, _ = self.closed_ref.shape(P, NP)
        G0 = G if self.base is None else self.base[0]
        bust_u = ac.bust_fraction(self.skin, P)
        x0, y0, gz0 = G0[:, 0], G0[:, 1], G0[:, 2]
        x_out = lerp(ac.V_NECK_X_OUT[0], ac.V_NECK_X_OUT[1], sst(1.24, 1.32, gz0))
        hw0 = self._open_hw(gz0, 0.0)
        u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.02), 0.0, 1.0)
        z_t = lerp(gz0, G[:, 2], sst(0.0, 0.85, u))
        x_edge = self._open_hw(z_t, bust_u)
        x_out_b = np.maximum(x_out, x_edge + CHEST_BRIDGE_OUT_MARGIN)
        x_mon = lerp(x_edge, x_out_b, u)
        ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.25, 0.75, u))
        x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)

        z_lo, z_hi = WRAP_Z[0], WRAP_Z[1] + 0.04
        z_win = sst(ac.V_NECK_ZFADE[0], z_lo, gz0) * (1.0 - sst(WRAP_Z[1], z_hi, gz0))
        w_front = (
            sst(CHEST_BRIDGE_Y_SPAN, -CHEST_BRIDGE_Y_SPAN, y0 + self.hipf)
            * z_win
            * (1.0 - sst(0.85, 1.0, u))
        )
        ix = np.where(w_front > 1e-3)[0]
        if len(ix):
            bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G_ref], [tuple(t) for t in self.closed_ref.cl.T])
            G_prev = G
            G = G.copy()
            u_near = sst(ac.V_NECK_NEAR_U[0], ac.V_NECK_NEAR_U[1], u)
            for i in ix:
                hit = bvh_ref.ray_cast(Vector((float(x_t[i]), RAY_FRONT_Y, float(z_t[i]))), Vector((0.0, 1.0, 0.0)), RAY_FRONT_LEN)
                if hit[0] is not None:
                    tgt = np.array(hit[0])
                else:
                    loc, _, _, _ = bvh_ref.find_nearest(Vector((float(x_t[i]), float(G[i, 1]), float(z_t[i]))))
                    tgt = np.array(loc)
                if u_near[i] > 0.0:
                    near = np.array(bvh_ref.find_nearest(Vector(G[i]))[0])
                    tgt = tgt + u_near[i] * (near - tgt)
                G[i] += w_front[i] * (tgt - G[i])
            if P is not self.skin.P0:
                bf.EASE, bf.FACE_EASE = self.ease, self.ease * 0.7
                G = self.cl.out_of_skin(G, P, None, sub=ix)
            Nc = bf.vnormals(G, self.cl.T)
            wall = wall + (G[self.bidx] - G_prev[self.bidx])
            self.last = (G, Nc)
            if P is self.skin.P0:
                self.base = (G, Nc, wall)
        return G, wall


def _corset_top_z(a, bt):
    """Sweetheart neckline top height across front sternum dip, bust cups, side & back."""
    cup_arc = lerp(CORSET_DIP_Z, CORSET_CUP_Z, sst(0.0, CORSET_CUP_SPAN, a) ** 0.85)
    front_top = lerp(cup_arc, CORSET_SIDE_Z, sst(CORSET_SIDE_SPAN[0], CORSET_SIDE_SPAN[1], a))
    back_top = CORSET_BACK_Z - CORSET_BACK_DIP * np.exp(-(a / 0.065) ** 2)
    return lerp(front_top, back_top, bt)


def cut_bodice(C, cfg=None):
    """Fitted Rare silk bodice SDF (> 0 inside) across all 4 chest tops."""
    cfg = cfg or BASE_CHEST
    top = cfg["top"]
    closed = bool(cfg.get("_closed", False))
    z_neck = C.B["Neck"][2]

    def d(P, w):
        a, h, bt = C.torso(P)
        z = P[:, 2]

        if top in ("corset", "corset_crop"):
            top_z = _corset_top_z(a, bt)
            if top == "corset":
                d_bot = z - BODICE_BOT
            else:
                bot_h = CORSET_CROP_H - CORSET_CROP_POINT_H * np.exp(-(a / 0.048) ** 2) * (1.0 - bt)
                d_bot = (h - bot_h) * C.M["nipH"]
            dd = np.minimum(top_z - z, d_bot)
            return np.minimum(dd, (0.28 - w("arm")) * 0.05)

        if top == "halter_silk":
            u_t = np.clip((z - 1.245) / ((z_neck + HALTER_BAND_LOW) - 1.245), 0.0, 1.0)
            hw_bib = lerp(HALTER_W_CHEST, HALTER_W_NECK, u_t ** 0.90)
            d_band = np.minimum(z_neck + HALTER_BAND_HI - z, z - (z_neck + HALTER_BAND_LOW))
            d_bib = np.minimum(z_neck + HALTER_BAND_HI - z, np.where(z > 1.245, hw_bib - a, 0.06))
            dd = np.minimum(np.maximum(d_band, d_bib), z - BODICE_BOT)
            if not closed:
                zb0, zb1 = HALTER_BACK_OPEN_Z
                vb = np.clip((z - 0.5 * (zb0 + zb1)) / (0.5 * (zb1 - zb0)), -1.0, 1.0)
                wb = np.maximum(HALTER_BACK_OPEN_W * (0.88 - 0.18 * vb) * np.sqrt(np.maximum(0.0, 1.0 - vb * vb)), 0.005)
                ell_b = np.hypot(a / wb, (z - 0.5 * (zb0 + zb1)) / (0.5 * (zb1 - zb0)))
                dd = np.where(bt > 0.50, np.minimum(dd, (ell_b - 1.0) * HALTER_BACK_OPEN_W), dd)
            return np.minimum(dd, (0.28 - w("arm")) * 0.05)

        # top == "wrap_silk"
        d_bot = z - BODICE_BOT
        if closed:
            dd = np.minimum(z_neck + 0.012 - z, d_bot)
        else:
            z0, z1 = WRAP_Z
            zc, _ = ac.v_tip_zc(z0, z1, WRAP_W, WRAP_TIP_R)
            hw_f = np.where(z - z0 > zc - WRAP_TIP_R, ac.v_half_width(z, z0, z1, WRAP_W, WRAP_TIP_R), -0.05)
            hw_b = WRAP_W * sst(z1 - 0.05, z1, z) - 0.01
            dd = np.minimum(a - lerp(hw_f, hw_b, bt), d_bot)
            dd = np.minimum(dd, z_neck + 0.006 - z)
            dd = np.minimum(dd, (0.45 - w("Neck")) * 0.06)
        return cl.no_limbs(dd, w, 0.44)

    return d


def _corset_seams(C, top):
    """Continuous signed-distance leaf-shaped seam functions for corset & corset_crop."""
    z0, z1 = CORSET_SEAM_Z if top == "corset" else CORSET_CROP_SEAM_Z
    dz = max(z1 - z0, 0.04)

    def leaf_arc(u, base_x, belly_x):
        return base_x + belly_x * (np.sin(math.pi * np.clip(u, 0.0, 1.0)) ** 0.78)

    def seam_front_in(G):
        u = (G[:, 2] - z0) / dz
        return np.abs(G[:, 0]) - leaf_arc(u, 0.020, 0.022) + 0.30 * np.maximum(0.0, C.side(G) + 0.01)

    def seam_front_out(G):
        u = (G[:, 2] - z0) / dz
        return np.abs(G[:, 0]) - leaf_arc(u, 0.042, 0.048) + 0.30 * np.maximum(0.0, C.side(G) + 0.01)

    def seam_back(G):
        u = (G[:, 2] - z0) / dz
        return np.abs(G[:, 0]) - leaf_arc(u, 0.036, 0.022) + 0.30 * np.maximum(0.0, -C.side(G) + 0.01)

    return (seam_front_in, seam_front_out, seam_back)


def _corset_seam_piping(C, bodice, top):
    """Thin silver piping (PLATA metallic band) tracing the front leaf-shaped seams."""
    z0, z1 = CORSET_SEAM_Z if top == "corset" else CORSET_CROP_SEAM_Z
    z_a = z0 + 0.018 if top == "corset" else z0 + 0.012
    z_b = z1 - 0.008
    G0 = bodice.base[0]
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in bodice.cl.T])
    pad = gr.Pad(bodice)
    nu, nv = 24, 3
    us = np.linspace(0.0, 1.0, nu)
    zs = lerp(z_a, z_b, us)
    uv_s = _silver_uv_tuple()
    for sx in (-1.0, 1.0):
        for base_x, belly_x in ((0.020, 0.022), (0.042, 0.048)):
            P = np.zeros((nu, nv, 3))
            off = np.zeros((nu, nv))
            for i in range(nu):
                u_f = (zs[i] - z0) / max(z1 - z0, 0.04)
                x = sx * (base_x + belly_x * (math.sin(math.pi * min(1.0, max(0.0, u_f))) ** 0.78))
                hit = bvh.ray_cast(Vector((x, -0.45, float(zs[i]))), Vector((0.0, 1.0, 0.0)), 0.70)
                if hit[0] is not None:
                    p, n = np.array(hit[0]), unit(np.array(hit[1]))
                else:
                    loc, _, _, _ = bvh.find_nearest(Vector((x, -0.09, float(zs[i]))))
                    p, n = np.array(loc), np.array((0.0, -1.0, 0.0))
                side = unit(np.cross(n, np.array((0.0, 0.0, 1.0))))
                for j, v in enumerate((-0.5, 0.0, 0.5)):
                    q = p + side * (v * CORSET_SEAM_PIPE_W)
                    loc2, _, _, _ = bvh.find_nearest(Vector(q))
                    P[i, j] = np.array(loc2)
                    off[i, j] = CORSET_SEAM_PIPE_T if j == 1 else 0.0002
            uv = np.tile(np.array(uv_s), (nu, nv, 1))
            pad.grid(P, off, PLATA, uv=uv, even=4)
    return pad.bind()


def bodice_folds(C, cfg=None):
    """Subtle waist tuck inside skirt/sash and underbust corset shaping."""
    cfg = cfg or BASE_CHEST
    top = cfg["top"]

    def extra(G):
        z = G[:, 2]
        o = np.zeros(len(G))
        if top in ("corset", "halter_silk", "wrap_silk"):
            o += (0.0038 - BODICE_EASE) * sst(0.985, 0.955, z)
        return o

    return extra


def wrap_cross_bands(C, bodice):
    """Crossed silver-leaf embroidered bands along the wrap_silk deep V and waist."""
    pad = gr.Pad(bodice)
    G0 = bodice.base[0]
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in bodice.cl.T])
    nu, nv = 28, 4
    for sgn in (1.0, -1.0):
        us = np.linspace(0.0, 1.0, nu)
        xs = lerp(sgn * 0.052, -sgn * 0.072, us)
        zs = lerp(1.392, 1.070, us)
        P = np.zeros((nu, nv, 3))
        off = np.zeros((nu, nv))
        for i in range(nu):
            hit = bvh.ray_cast(Vector((float(xs[i]), -0.45, float(zs[i]))), Vector((0.0, 1.0, 0.0)), 0.70)
            if hit[0] is None:
                loc, _, _, _ = bvh.find_nearest(Vector((float(xs[i]), -0.09, float(zs[i]))))
                p, n = np.array(loc), np.array((0.0, -1.0, 0.0))
            else:
                p, n = np.array(hit[0]), unit(np.array(hit[1]))
            side = unit(np.cross(n, np.array((-sgn * 0.12, 0.0, -0.32))))
            for j, v in enumerate(np.linspace(-0.5, 0.5, nv)):
                q = p + side * (v * WRAP_BAND_W)
                loc2, _, _, _ = bvh.find_nearest(Vector(q))
                P[i, j] = np.array(loc2)
                off[i, j] = 0.0003 if j in (0, nv - 1) else (0.0022 if sgn > 0 else 0.0014)
        arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P[:, 1], axis=0), axis=1))])
        uv = np.zeros((nu, nv, 3))
        uv[:, :, 0] = (arc / ac.VINE_U)[:, None]
        uv[:, :, 1] = np.linspace(0.0, 1.0, nv)[None, :]
        pad.grid(P, off, PLATA, uv=uv, even=4)
    return pad.bind()


def _scale_outline(length, half_w, n=10):
    """Closed round-tipped almond contour along Y (-length/2 .. +length/2), tip at +Y."""
    def side(u):
        return half_w * math.sin(math.pi * u ** PAULDRON_TIP_EXP) ** 0.7
    pts = [(side(i / n), (i / n - 0.5) * length) for i in range(n + 1)]
    pts += [(-side(i / n), (i / n - 0.5) * length) for i in range(n - 1, 0, -1)]
    return np.array(pts)


def _curved_leaf_scale(mat, length, half_w, thick=PAULDRON_SCALE_THICK, flare=PAULDRON_SCALE_FLARE, curv_r=PAULDRON_SCALE_CURV, long_k=0.0):
    """Beveled almond brass scale, bent across (curv_r) and along (long_k = 1/radius) to lie flush on the cap (tip along +Y)."""
    out = _scale_outline(length, half_w)
    vein = _scale_outline(length * 0.76, half_w * 0.16, 6) + np.array((0.0, length * 0.04))
    y_shift = 0.10 * length
    out = out + np.array((0.0, y_shift))
    vein = vein + np.array((0.0, y_shift))
    u_y = np.clip((out[:, 1] + 0.40 * length) / max(length, 1e-4), 0.0, 1.0)
    z_curve = flare * (u_y ** 1.2) - 0.5 * (out[:, 0] ** 2) / curv_r - 0.5 * long_k * out[:, 1] ** 2
    z_vein = flare * (np.clip((vein[:, 1] + 0.40 * length) / max(length, 1e-4), 0.0, 1.0) ** 1.2) - 0.5 * long_k * vein[:, 1] ** 2

    # Build 3D lofted leaf blade + raised midrib
    n_o = len(out)
    n_v = len(vein)
    V_b = np.vstack([
        np.column_stack([out * 0.94, z_curve]),
        np.column_stack([out, z_curve + thick * 0.45]),
        np.column_stack([out * 0.70, z_curve + thick * 0.90]),
        np.column_stack([out * 0.24, z_curve + thick]),
    ])
    F_b = [(k * n_o + i, k * n_o + (i + 1) % n_o, (k + 1) * n_o + (i + 1) % n_o, (k + 1) * n_o + i)
           for k in range(3) for i in range(n_o)]
    F_b += [tuple(range(n_o))[::-1], tuple(range(3 * n_o, 4 * n_o))]
    blade = (V_b, ac.gr_outward([(q, mat) for q in F_b], V_b, V_b.mean(0)))

    V_r = np.vstack([
        np.column_stack([vein, z_vein + thick * 0.72]),
        np.column_stack([vein * 0.60, z_vein + thick + PAULDRON_RIB_H]),
    ])
    F_r = [(i, (i + 1) % n_v, n_v + (i + 1) % n_v, n_v + i) for i in range(n_v)]
    F_r += [tuple(range(n_v))[::-1], tuple(range(n_v, 2 * n_v))]
    rib = (V_r, ac.gr_outward([(q, mat) for q in F_r], V_r, V_r.mean(0)))
    return ac.join([blade, rib])


def _large_leaf_brooch(length=BROOCH_LEN, half_w=BROOCH_HALF_W):
    """Layered large elven leaf brooch: patinated brass outer leaf + raised silver leaf inlay."""
    brass = ac.leaf_clasp_solid(HOJA, length=length, half_w=half_w, base_z=0.0)
    silver = ac.leaf_clasp_solid(PLATA, length=length * 0.74, half_w=half_w * 0.64, base_z=0.0024)
    return ac.join([brass, silver])


def _brooch_uvs(part, silver_mat=PLATA):
    """Assign metallic silver UV onto silver faces of a joined leaf brooch part."""
    uv_s = _silver_uv_tuple()
    uv = [(-9.0, -9.0, 0.0)] * len(part[0])
    for q, m in part[1]:
        if m == silver_mat:
            for vi in q:
                uv[vi] = uv_s
    return uv


def leaf_collar_deco(car, skin, C, body, rig, bodice, cfg):
    """Standing collar of 11 overlapping small silver leaves around the neck/nape (rigid Neck weights)."""
    _, M, _, bvh = ap._cap_bvh(skin, body, rig, bodice, include_arms=True)
    nk = C.B["Neck"]
    ease = COLLAR_EASE + (COLLAR_HALTER_ADD if cfg["top"] == "halter_silk" else 0.0)
    z0 = nk[2] + COLLAR_BAND_Z[0]
    z1 = nk[2] + COLLAR_BAND_Z[1]

    # Slim supporting neck band (SILK2 with silver piping top rim)
    nu_b, nv_b = 36, 4
    ts_b = np.linspace(-2.50, 2.50, nu_b)
    G_b = np.zeros((nu_b, nv_b, 3))
    uv_b = np.full((nu_b, nv_b, 3), -9.0)
    for i, phi in enumerate(ts_b):
        t = math.pi - phi
        dv = Vector((math.sin(t), -math.cos(t), 0.0))
        for k, v in enumerate(np.linspace(0.0, 1.0, nv_b)):
            z = lerp(z0, z1, float(v))
            hit = bvh.ray_cast(Vector((nk[0], nk[1], z)) + dv * 0.25, -dv, 0.26)
            r_ = (0.25 - hit[3]) if hit[0] is not None else 0.056
            G_b[i, k] = (nk[0] + (r_ + ease) * dv.x, nk[1] + (r_ + ease) * dv.y, z)
            if k in (nv_b - 2, nv_b - 1):
                uv_b[i, k] = _silver_uv_tuple()
    Nb = gu.grid_normals(G_b)
    if ((G_b - np.array((nk[0], nk[1], nk[2]))) * Nb).sum() < 0:
        Nb = -Nb
    Vb = G_b.reshape(-1, 3)
    W_nk = ac.group_w(skin, Neck=0.80, UpperChest=0.20)
    Wb = np.tile(W_nk, (len(Vb), 1))
    Fb = [(q, PLATA if min(idx_ % nv_b for idx_ in q) >= nv_b - 2 else SILK2)
          for q, _ in gr.grid_faces(nu_b, nv_b, SILK2, closed=False)]
    Fb = ac.gr_outward(Fb, Vb, Nb.reshape(-1, 3))
    car.put(gu.unpose(Vb, Wb, M), Fb, Wb, uv=uv_b.reshape(-1, 3))

    # 11 overlapping rigid small silver leaves fanning up around the collar
    W_leaf = ac.group_w(skin, Neck=1.0)
    uv_s = _silver_uv_tuple()
    for idx_l, phi in enumerate(COLLAR_LEAF_ANGLES):
        t = math.pi - phi
        dv = Vector((math.sin(t), -math.cos(t), 0.0))
        z_anchor = z0 + 0.008
        hit = bvh.ray_cast(Vector((nk[0], nk[1], z_anchor)) + dv * 0.25, -dv, 0.26)
        r_ = (0.25 - hit[3]) if hit[0] is not None else 0.056
        layer_off = COLLAR_LEAF_STEP * (idx_l % 2)
        p_base = np.array((nk[0] + (r_ + ease + 0.0018 + layer_off) * dv.x,
                           nk[1] + (r_ + ease + 0.0018 + layer_off) * dv.y, z_anchor))
        backness = max(0.0, math.cos(phi))
        leaf_len = COLLAR_LEAF_LEN * (0.76 + 0.24 * backness)
        n_out = unit(np.array((dv.x, dv.y, 0.0)) * COLLAR_LEAF_FLARE + np.array((0.0, 0.0, leaf_len)))
        # Frame with Z outward (radial from neck) and Y pointing up along standing leaf
        z_f = unit(np.array((dv.x, dv.y, 0.0)) - n_out * 0.28)
        x_f = unit(np.cross(n_out, z_f))
        y_f = np.cross(z_f, x_f)
        B = np.stack([x_f, y_f, z_f], 1)
        leaf = ac.leaf_clasp_solid(PLATA, length=leaf_len, half_w=COLLAR_LEAF_W, base_z=0.0)
        p_cen = p_base + y_f * (leaf_len * 0.42)
        placed = ac.at_frame(leaf, B, p_cen)
        Vc = gu.unpose(placed[0], np.tile(W_leaf, (len(placed[0]), 1)), M)
        pu = gu.unpose(p_cen[None], W_leaf[None], M)[0]
        _solid_with_uv(car, (Vc, placed[1]), W_leaf, pu, uv_val=uv_s)


def half_hood_cape(car, skin, C, body, rig, bodice, cfg):
    """Rare right-shoulder (-X) silk half cape with silver-leaf trim, fallen hood & large leaf brooch on right chest."""
    P_down, M, bod_P, bvh = ap._cap_bvh(skin, body, rig, bodice, include_arms=True)
    c = np.array(CAPE_AXIS)
    zs = np.arange(1.444, 0.94, -0.004)
    nu, nv = HALF_CAPE_NU, HALF_CAPE_NV
    ts_base = np.linspace(HALF_CAPE_SPAN[0], HALF_CAPE_SPAN[1], nu)
    R = np.zeros((len(zs), nu))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts_base):
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((c[0], c[1], z)) + d * 0.42, -d, 0.42)
            R[i, j] = 0.42 - hit[3] if hit[0] is not None else 0.0
            if i:
                R[i, j] = max(R[i, j], R[i - 1, j] - 0.0002)
    for _ in range(8):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], (R[:, 2:] + R[:, :-2]) / 2.0)
    for _ in range(5):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], 0.5 * R[:, 1:-1] + 0.25 * (R[:, 2:] + R[:, :-2]))
        R[1:-1] = np.maximum(R[1:-1], (R[2:] + R[:-2]) / 2.0)
    R = R + HALF_CAPE_EASE

    prof = np.zeros((nu, 121, 2))
    vs = np.linspace(0.0, 1.0, 121)
    for j in range(nu):
        t = ts_base[j]
        front_back = (1.0 - math.cos(t)) / 2.0
        shoulder = math.sin(t) ** 2
        base_drop = lerp(HALF_CAPE_DROP[0], HALF_CAPE_DROP[2], front_back) + (
            HALF_CAPE_DROP[1] - 0.5 * (HALF_CAPE_DROP[0] + HALF_CAPE_DROP[2])
        ) * shoulder
        u_hem = j / float(nu - 1)
        tooth = float(cj.tooth(u_hem * HALF_CAPE_POINTS, "pico"))
        side_fade = min(1.0, j / 3.0, (nu - 1 - j) / 3.0)
        hem = CAPE_TOP_Z - base_drop - HALF_CAPE_POINT_D * tooth * (0.25 + 0.75 * side_fade)
        sel = zs >= hem - 0.004
        pr = np.stack([R[sel, j], zs[sel]], 1)
        pr = pr[int(np.argmax((pr[:, 0] >= 0.068) | (pr[:, 1] <= CAPE_TOP_Z))):]
        q = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(pr, axis=0).T))])
        prof[j] = np.stack([np.interp(vs * q[-1], q, pr[:, k]) for k in (0, 1)], 1)

    G = np.zeros((nu, nv, 3))
    for j in range(nu):
        t0 = ts_base[j]
        t_bot = lerp(HALF_CAPE_SPAN_BOT[0], HALF_CAPE_SPAN_BOT[1], j / float(nu - 1))
        for k, v in enumerate(np.linspace(0.0, 1.0, nv)):
            t = lerp(t0, t_bot, float(sst(0.15, 0.88, v)))
            r_, z_ = prof[j, int(round(v * 120))]
            r_ += 0.018 * (v ** 1.35) + 0.0055 * sst(0.15, 0.90, v) * (0.5 + 0.5 * math.sin(HALF_CAPE_POINTS * t))
            G[j, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)

    ax = np.array((c[0], c[1], 1.25))
    N = gu.grid_normals(G)
    if ((G - ax) * N).sum() < 0:
        N = -N

    ts_wrap = (ts_base + 2.0 * math.pi) % (2.0 * math.pi)
    W = ac.cap_weights(skin, P_down, G, ts_wrap)
    V_flat = G.reshape(-1, 3)
    W_flat = W.reshape(-1, W.shape[2])

    uv = np.full((nu, nv, 3), -9.0)
    hem_pts = G[:, -1]
    hem_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(hem_pts, axis=0), axis=1))])
    hem_per = float(max(1, round(hem_arc[-1] / ac.VINE_U)))
    for j in range(nu):
        for k, v_uv in ((nv - 2, 1.0), (nv - 1, 0.0)):
            uv[j, k] = (float(hem_arc[j] / max(hem_arc[-1], 1e-4) * hem_per), v_uv, hem_per)
    for j_side, v_uv in ((0, 0.0), (1, 1.0), (nu - 2, 1.0), (nu - 1, 0.0)):
        col_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[j_side], axis=0), axis=1))])
        col_per = float(max(1, round(col_arc[-1] / ac.VINE_U)))
        for k in range(nv - 2):
            uv[j_side, k] = (float(col_arc[k] / max(col_arc[-1], 1e-4) * col_per), v_uv, col_per)

    faces = []
    for q, m in gr.grid_faces(nu, nv, CAPE, closed=False):
        j_min = min(k % nv for k in q)
        i_min = min(k // nv for k in q)
        i_max = max(k // nv for k in q)
        edge = (j_min >= nv - 2) or (i_min == 0) or (i_max >= nu - 1)
        faces.append((q, PLATA if edge else m))
    faces = ac.gr_outward(faces, V_flat, N.reshape(-1, 3))

    v_grid = np.repeat(np.linspace(0.0, 1.0, nv)[None, :], nu, axis=0)
    free = sst(0.20, 1.0, v_grid).ravel()
    car.put(gu.unpose(V_flat, W_flat, M), faces, W_flat, free=free, uv=uv.reshape(-1, 3))

    # Fallen pointed hood behind shoulders with silver-leaf embroidery edge
    phis_h = np.linspace(-ac.HOOD_PHI, ac.HOOD_PHI, ac.HOOD_NU)
    Gh = np.zeros((ac.HOOD_NU, ac.HOOD_NV, 3))
    uc_i, nk_i = skin.groups.index("UpperChest"), skin.groups.index("Neck")
    Wh = np.zeros((ac.HOOD_NU, ac.HOOD_NV, len(skin.groups)))
    hood_pts = [tuple(p) for p in bod_P] + [tuple(p) for p in V_flat]
    hood_polys = ([tuple(int(v) for v in t) for t in bodice.cl.T]
                  + [tuple(int(v) + len(bod_P) for v in q) for q, _ in faces])
    bvh_hood = BVHTree.FromPolygons(hood_pts, hood_polys)
    collar_off = 0.0055 if cfg["collar"] == "leaf_collar" else 0.0
    for i, phi in enumerate(phis_h):
        t = math.pi - phi
        cf = math.cos(phi / (2.0 * ac.HOOD_PHI / math.pi))
        z_start = ac.HOOD_TOP_Z - 0.006 - ac.HOOD_SIDE_DROP * (1.0 - max(0.0, math.cos(phi)))
        L_h = lerp(ac.HOOD_LEN[0], ac.HOOD_LEN[1] + 0.030, max(0.0, math.cos(phi)) ** 1.6)
        for k in range(ac.HOOD_NV):
            u = k / float(ac.HOOD_NV - 1)
            z_ = z_start - L_h * min(u / ac.HOOD_ROLL_TUCK, 1.0)
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh_hood.ray_cast(Vector((c[0], c[1], z_)) + d * 0.40, -d, 0.40)
            r_base = 0.40 - hit[3] if hit[0] is not None else 0.068
            fold_s = (
                ac.HOOD_COWL_MAX * math.sin(math.pi * min(u / 0.92, 1.0)) ** 0.8
                + 0.0045 * math.sin(3.0 * math.pi * u) * math.sin(math.pi * u)
            ) * (0.45 + 0.55 * cf)
            cowl = ac.HOOD_COLLAR_EASE + collar_off * (1.0 - sst(0.0, 0.45, u)) + fold_s
            if u > ac.HOOD_ROLL_TUCK:
                cowl = lerp(cowl, ac.HOOD_TUCK_EASE, (u - ac.HOOD_ROLL_TUCK) / (1.0 - ac.HOOD_ROLL_TUCK))
                z_ += 0.005 * ((u - ac.HOOD_ROLL_TUCK) / (1.0 - ac.HOOD_ROLL_TUCK))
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
    uv_h = np.full((ac.HOOD_NU, ac.HOOD_NV, 3), -9.0)
    roll_k = int(round(ac.HOOD_ROLL_TUCK * (ac.HOOD_NV - 1)))
    roll_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(Gh[:, roll_k], axis=0), axis=1))])
    roll_per = float(max(1, round(roll_arc[-1] / ac.VINE_U)))
    for i in range(ac.HOOD_NU):
        for k, v_uv in ((roll_k - 1, 1.0), (roll_k, 0.0)):
            uv_h[i, k] = (float(roll_arc[i] / max(roll_arc[-1], 1e-4) * roll_per), v_uv, roll_per)
    Fh = []
    for q, m in gr.grid_faces(ac.HOOD_NU, ac.HOOD_NV, CAPE2, closed=False):
        j_min = min(idx_ % ac.HOOD_NV for idx_ in q)
        j_max = max(idx_ % ac.HOOD_NV for idx_ in q)
        Fh.append((q, PLATA if (j_min == roll_k - 1 and j_max == roll_k) else m))
    Fh = ac.gr_outward(Fh, Vh, Nh.reshape(-1, 3))
    car.put(gu.unpose(Vh, Wh_flat, M), Fh, Wh_flat, uv=uv_h.reshape(-1, 3))

    # Silver throat cord across chest + LARGE leaf brooch on right chest (-X)
    k_c = int(np.argmin(np.abs(G[-1, :, 2] - CAPE_STRAP_Z)))
    p_front = G[-1, k_c]
    hit_l = bvh.ray_cast(Vector((CAPE_STRAP_TARGET_X, RAY_FRONT_Y, CAPE_STRAP_Z + 0.012)), Vector((0.0, 1.0, 0.0)), RAY_FRONT_LEN)
    if hit_l[0] is not None:
        p_other = np.array(hit_l[0]) + unit(np.array(hit_l[1])) * 0.0030
        pts_st = []
        for u in np.linspace(0.0, 1.0, 12):
            q = lerp(p_front, p_other, float(u))
            loc, nn, _, _ = bvh.find_nearest(Vector(q))
            pts_st.append(np.array(loc) + unit(np.array(nn)) * 0.0040)
        Vt, Ft, out_t = gr.tube(np.array(pts_st), CAPE_STRAP_R, 6, cap=True)
        Wt = ac.cap_weights(skin, P_down, Vt[:, None, :], np.full(len(Vt), 0.1))[:, 0]
        uv_st = np.tile(np.array(_silver_uv_tuple()), (len(Vt), 1))
        car.put(gu.unpose(Vt, Wt, M), ac.gr_outward([(q, PLATA) for q in Ft], Vt, out_t), Wt, uv=uv_st)

    nc = unit(N[-1, k_c] + np.array((0.0, -0.65, 0.15)))
    W_c = W[-1, k_c]
    brooch = _large_leaf_brooch()
    brooch_placed = ac.at_frame(brooch, ac.frame_at(nc), p_front + nc * BROOCH_LIFT)
    Vc = gu.unpose(brooch_placed[0], np.tile(W_c, (len(brooch_placed[0]), 1)), M)
    pc_u = gu.unpose(p_front[None], W_c[None], M)[0]
    b_idx = len(car.V)
    car.knob(pc_u, Vc, brooch_placed[1], W_c)
    uv_b = _brooch_uvs(brooch_placed, PLATA)
    car.uv3[b_idx:b_idx + len(Vc)] = uv_b


def long_open_cape(car, skin, C, body, rig, bodice, cfg):
    """Ankle-length flowing silk cape from both shoulders, open front, with silver-leaf embroidery."""
    _, M, _, bvh = ap._cap_bvh(skin, body, rig, bodice, include_arms=False)
    nu, nv = LONG_CAPE_NU, LONG_CAPE_NV
    c = np.array(CAPE_AXIS)
    zs = np.arange(LONG_CAPE_TOP_Z + 0.01, LONG_CAPE_BOT_Z - LONG_CAPE_POINT_D - 0.02, -0.01)
    ts = np.linspace(LONG_CAPE_SPAN_TOP[0], LONG_CAPE_SPAN_TOP[1], nu)
    R = np.zeros((len(zs), nu))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((c[0], c[1], z)) + d * 0.42, -d, 0.42)
            R[i, j] = 0.42 - hit[3] if hit[0] is not None else 0.0
            if i:
                R[i, j] = max(R[i, j], R[i - 1, j] - 0.0005)
    for _ in range(6):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], (R[:, 2:] + R[:, :-2]) / 2.0)

    side_frac = 0.032
    u_cols = np.concatenate([
        [0.0, side_frac],
        np.linspace(side_frac, 1.0 - side_frac, nu - 2)[1:-1],
        [1.0 - side_frac, 1.0],
    ])
    G = np.zeros((nu, nv, 3))
    v_mat = np.zeros((nu, nv))
    uc_i = skin.groups.index("UpperChest")
    hp_i = skin.groups.index("Hips")
    W = np.zeros((nu, nv, len(skin.groups)))
    for j in range(nu):
        u_col = float(u_cols[j])
        tooth = float(cj.tooth(u_col * LONG_CAPE_POINTS, "pico"))
        side_fade = min(1.0, j / 2.0, (nu - 1 - j) / 2.0)
        z_top = lerp(LONG_CAPE_TOP_Z_FRONT, LONG_CAPE_TOP_Z, math.sin(math.pi * u_col) ** 0.7)
        z_bot = LONG_CAPE_BOT_Z - LONG_CAPE_POINT_D * tooth * (0.25 + 0.75 * side_fade)
        v_trim = min(0.12, 0.022 / max(z_top - z_bot, 0.15))
        vs_col = np.concatenate([np.linspace(0.0, 1.0 - v_trim, nv - 1), [1.0]])
        v_mat[j] = vs_col
        t_top = lerp(LONG_CAPE_SPAN_TOP[0], LONG_CAPE_SPAN_TOP[1], u_col)
        t_bot = lerp(LONG_CAPE_SPAN_BOT[0], LONG_CAPE_SPAN_BOT[1], u_col)
        for k, v in enumerate(vs_col):
            v = float(v)
            z = lerp(z_top, z_bot, v)
            t = lerp(t_top, t_bot, float(sst(0.04, 0.22, v)))
            zi = int(np.argmin(np.abs(zs - z)))
            r_hull = float(np.interp(t, ts, R[zi]))
            ease = lerp(LONG_CAPE_EASE_TOP, LONG_CAPE_EASE_BODY, float(sst(0.0, 0.25, v)))
            flare = LONG_CAPE_FLARE * (v ** 1.12)
            fold = LONG_CAPE_FOLD_AMP * float(sst(0.12, 0.85, v)) * math.sin(LONG_CAPE_POINTS * math.pi * u_col)
            r_ = r_hull + ease + flare + fold
            x_cyl = c[0] + r_ * math.sin(t)
            y_cyl = c[1] - r_ * math.cos(t)
            half_w = lerp(LONG_CAPE_HALF_W_UPPER, LONG_CAPE_HALF_W_BOT, float(sst(0.22, 1.0, v)))
            x = lerp(x_cyl, (0.5 - u_col) * 2.0 * half_w, float(sst(0.04, 0.22, v)))
            y_min = LONG_CAPE_BACK_Y + LONG_CAPE_BACK_Y_FLARE * v
            y = max(y_cyl, lerp(y_cyl, y_min, float(sst(0.10, 0.22, v))))
            G[j, k] = (x, y, z)
            wh = float(sst(0.08, 0.40, v))
            W[j, k, uc_i] = 1.0 - wh
            W[j, k, hp_i] = wh

    ax = np.array((c[0], c[1], 1.0))
    N = gu.grid_normals(G)
    if ((G - ax) * N).sum() < 0:
        N = -N
    V_flat = G.reshape(-1, 3)
    W_flat = W.reshape(-1, W.shape[2])

    uv = np.full((nu, nv, 3), -9.0)
    hem_pts = G[:, -1]
    hem_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(hem_pts, axis=0), axis=1))])
    hem_per = float(max(1, round(hem_arc[-1] / ac.VINE_U)))
    for j in range(nu):
        for k, v_uv in ((nv - 2, 1.0), (nv - 1, 0.0)):
            uv[j, k] = (float(hem_arc[j] / max(hem_arc[-1], 1e-4) * hem_per), v_uv, hem_per)
    for j_side, v_uv in ((0, 0.0), (1, 1.0), (nu - 2, 1.0), (nu - 1, 0.0)):
        col_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[j_side], axis=0), axis=1))])
        col_per = float(max(1, round(col_arc[-1] / ac.VINE_U)))
        for k in range(nv - 2):
            uv[j_side, k] = (float(col_arc[k] / max(col_arc[-1], 1e-4) * col_per), v_uv, col_per)

    faces = []
    for q, m in gr.grid_faces(nu, nv, CAPE, closed=False):
        j_min = min(k % nv for k in q)
        i_min = min(k // nv for k in q)
        i_max = max(k // nv for k in q)
        edge = (j_min >= nv - 2) or (i_min == 0) or (i_max >= nu - 1)
        faces.append((q, PLATA if edge else m))
    faces = ac.gr_outward(faces, V_flat, N.reshape(-1, 3))

    free = sst(0.10, 1.0, v_mat).ravel()
    car.put(gu.unpose(V_flat, W_flat, M), faces, W_flat, free=free, uv=uv.reshape(-1, 3))

    # Shoulder leaf clasps (skip left shoulder corner when pauldron covers it)
    corners = (nu - 1,) if cfg.get("pauldron") else (0, nu - 1)
    for j_c in corners:
        p_c = G[j_c, 0]
        n_c = unit(N[j_c, 0] + np.array((0.0, -0.45, 0.55)))
        W_c = W[j_c, 0]
        clasp = ac.leaf_clasp_solid(HOJA, length=ac.LEAF_CLASP_LEN * LONG_CAPE_CLASP_SCALE,
                                    half_w=ac.LEAF_CLASP_W * LONG_CAPE_CLASP_SCALE)
        cp = ac.at_frame(clasp, ac.frame_at(n_c), p_c + n_c * 0.0022)
        car.knob(gu.unpose(p_c[None], W_c[None], M)[0],
                 gu.unpose(cp[0], np.tile(W_c, (len(cp[0]), 1)), M), cp[1], W_c)
    return V_flat, faces


def leaf_scale_pauldron(car, skin, C, body, rig, bodice, cape_posed=None, has_long_cape=False):
    """Rigid 3-row overlapping leaf-scale pauldron (ESCAMAS) on the LEFT shoulder (+X) only."""
    P_down, M, bod_P, _ = ap._cap_bvh(skin, body, rig, bodice, include_arms=True)
    low_skin = (skin.warm > 0.5) & (P_down[:, 2] < 1.24)
    skin_polys = [tuple(t) for t in skin.T if not low_skin[t].any()]
    o1 = len(P_down)
    pts = [P_down, bod_P]
    polys = skin_polys + [tuple(int(v) + o1 for v in t) for t in bodice.cl.T]
    if cape_posed is not None:
        V_c, F_c = cape_posed
        o2 = o1 + len(bod_P)
        pts.append(V_c)
        for q, _ in F_c:
            polys.append((o2 + q[0], o2 + q[1], o2 + q[2]))
            if len(q) == 4:
                polys.append((o2 + q[0], o2 + q[2], o2 + q[3]))
    bvh_p = BVHTree.FromPolygons([tuple(p) for p in np.vstack(pts)], polys)
    w_arm = skin.Wb[:, [skin.groups.index('LeftUpperArm'), skin.groups.index('LeftShoulder')]].sum(1)   # per-vertex arm weight
    arm_polys = [tuple(t) for t in skin.T if w_arm[t].mean() > PAULDRON_ARM_W and not low_skin[t].any()]
    bvh_arm = BVHTree.FromPolygons([tuple(p) for p in P_down], arm_polys)       # arm/shoulder skin only: rays never land on the chest

    w_ua = ac.group_w(skin, LeftUpperArm=1.0)
    w_sh = ac.group_w(skin, LeftShoulder=1.0)
    U_down = ac.pose_v(C.B["UpperArm"][None], w_ua[None], M)[0]
    L_down = ac.pose_v(C.B["LowerArm"][None], w_ua[None], M)[0]
    e_down = unit(L_down - U_down)
    e_front = unit(np.array((0.0, -1.0, 0.0)) - e_down * float(np.array((0.0, -1.0, 0.0)) @ e_down))
    e_out = unit(np.cross(e_front, e_down))

    base_ease = PAULDRON_BASE_EASE + (PAULDRON_CAPE_ADD if has_long_cape else 0.0)
    def d_at(th, psi):
        lat = math.cos(psi) * e_out + math.sin(psi) * e_front
        return unit(math.cos(th) * lat + math.sin(th) * e_down)

    # Guide cap: per row a dense psi curve of the surface radius (upper envelope of ray hits, then smoothed)
    psi_g = np.linspace(-PAULDRON_GUIDE_PSI, PAULDRON_GUIDE_PSI, PAULDRON_GUIDE_N)
    G = []
    lims = []                                                                 # per-row valid psi range (rays that stay on the arm)
    for th, _, s_len, s_w, _, _ in PAULDRON_ROWS:
        raw = []
        for psi in psi_g:
            d_rad = d_at(th, psi)
            t_down = unit(np.cross(unit(np.cross(d_rad, e_down)), d_rad))
            side_x = unit(np.cross(t_down, d_rad))
            r_arm, r_full = None, 0.0
            for off_vec in (np.zeros(3), t_down * (s_len * 0.45), -t_down * (s_len * 0.28), side_x * (s_w * 0.72), -side_x * (s_w * 0.72)):
                d_s = unit(d_rad * 0.10 + off_vec)
                hit = bvh_arm.ray_cast(Vector(U_down + d_s * 0.24), Vector(-d_s), 0.24)
                if hit[0] is not None:
                    r_arm = max(r_arm or 0.0, float((np.array(hit[0]) - U_down) @ d_rad))
                hit = bvh_p.ray_cast(Vector(U_down + d_s * 0.24), Vector(-d_s), 0.24)
                if hit[0] is not None:
                    r_full = max(r_full, float((np.array(hit[0]) - U_down) @ d_rad))
            if r_arm is not None and r_arm < r_full <= r_arm + PAULDRON_LAYER_MAX:
                r_arm = r_full                                                # cloth layer lying on the arm
            raw.append(r_arm)
        ok = np.array([r is not None for r in raw])
        c = int(np.argmin(np.abs(psi_g)))
        lo = hi = c
        while lo > 0 and ok[lo - 1]:
            lo -= 1
        while hi < len(psi_g) - 1 and ok[hi + 1]:
            hi += 1
        lims.append((psi_g[lo] + PAULDRON_EDGE_PSI, psi_g[hi] - PAULDRON_EDGE_PSI))
        print("PAULDRON row", th, "psi range", round(psi_g[lo], 2), round(psi_g[hi], 2), flush=True)
        med = float(np.median([r for r in raw if r is not None]))
        raw = np.array([med if r is None else r for r in raw])
        pad_r = np.pad(raw, 2, mode="edge")
        env = np.max([pad_r[j:j + len(raw)] for j in range(5)], axis=0)       # dilate +-2: never below a neighbour
        pad_e = np.pad(env, 2, mode="edge")
        sm = np.mean([pad_e[j:j + len(raw)] for j in range(5)], axis=0)       # box +-2 of the dilation stays >= raw
        G.append(np.array([U_down + d_at(th, p) * r for p, r in zip(psi_g, sm)]))

    def lerp_g(ri, psi):
        return np.array([np.interp(psi, psi_g, G[ri][:, c]) for c in range(3)])

    psis_rows = []                                                            # per-row scale psi lists, lone scales removed
    for r_idx, (th, psi_max, _, _, _, _) in enumerate(PAULDRON_ROWS):
        dpsi = PAULDRON_COL_ARC / (PAULDRON_R_NOM * max(math.cos(th), 0.45))
        off0 = 0.5 * dpsi if r_idx % 2 else 0.0                              # brick stagger
        n_k = int(psi_max // dpsi) + 1
        ps_ = [off0 + (k - n_k) * dpsi for k in range(2 * n_k + 1)]
        ps_ = [p for p in ps_ if abs(p) <= psi_max and lims[r_idx][0] <= p <= lims[r_idx][1]]
        prev = psis_rows[-1] if psis_rows else None
        ps_ = [p for p in ps_ if sum(abs(q - p) < 1.1 * dpsi and q != p for q in ps_) > 0
               and (prev is None or any(abs(q - p) < 1.1 * dpsi for q in prev))]   # neighbour in own row and the row above
        psis_rows.append(ps_)
    tips = []                                                                 # lowest-row tip positions along the arm
    for r_idx, (th, psi_max, s_len, s_w, row_ease, sh_share) in enumerate(PAULDRON_ROWS):
        W_row = sh_share * w_sh + (1.0 - sh_share) * w_ua
        psis = psis_rows[r_idx]
        ri_up, ri_dn = max(r_idx - 1, 0), min(r_idx + 1, len(PAULDRON_ROWS) - 1)
        for k, psi in enumerate(psis):
            h = 0.10
            t_psi = lerp_g(r_idx, psi + h) - lerp_g(r_idx, psi - h)
            t_th = lerp_g(ri_dn, psi) - lerp_g(ri_up, psi)                    # down the arm
            n_s = unit(np.cross(t_psi, t_th))
            if n_s @ d_at(th, psi) < 0:
                n_s = -n_s
            p_c = lerp_g(r_idx, psi)
            t_down = unit(t_th - n_s * float(t_th @ n_s))
            side_x = unit(np.cross(t_down, n_s))
            r_loc = float(np.linalg.norm(p_c - U_down))
            r_ring = max(r_loc * math.cos(th), 0.025)                         # radius of the ring the scale wraps
            long_k = PAULDRON_LONG_K * float(np.clip((0.55 - th) / 0.8, 0.0, 1.0)) / max(r_loc, 0.03)
            p_anchor = p_c + n_s * (base_ease + row_ease + (PAULDRON_STEP_SAME_ROW if k % 2 == 1 else 0.0))
            B = np.stack([side_x, t_down, n_s], 1)
            if r_idx == len(PAULDRON_ROWS) - 1:
                tips.append(float((p_anchor + t_down * 0.6 * s_len - U_down) @ e_down))
            scale_part = _curved_leaf_scale(ESCAMAS, s_len, s_w, curv_r=r_ring * PAULDRON_CURV_MUL, long_k=long_k)
            placed = ac.at_frame(scale_part, B, p_anchor)
            Vc = gu.unpose(placed[0], np.tile(W_row, (len(placed[0]), 1)), M)
            pu = gu.unpose(p_anchor[None], W_row[None], M)[0]
            car.knob(pu, Vc, placed[1], W_row)

    # Leather strap ring round the upper arm, under the lowest row's tips
    s_c = U_down + e_down * (float(np.mean(tips)) + PAULDRON_STRAP_GAP)
    ring = []
    for a in np.linspace(0.0, 2.0 * math.pi, PAULDRON_STRAP_N, endpoint=False):
        d_a = unit(math.cos(a) * e_out + math.sin(a) * e_front)
        hit = bvh_p.ray_cast(Vector(s_c + d_a * 0.12), Vector(-d_a), 0.12)
        r_a = 0.12 - hit[3] if hit[0] is not None else PAULDRON_STRAP_FALLBACK_R
        ring.append(s_c + d_a * (r_a + PAULDRON_STRAP_R * 0.8))
    ring = np.array(ring)
    Vt, Ft, out_t = gr.tube(np.vstack([ring, ring[:1]]), PAULDRON_STRAP_R, 6, cap=False)
    Vs = gu.unpose(Vt, np.tile(w_ua, (len(Vt), 1)), M)
    ps = gu.unpose(s_c[None], w_ua[None], M)[0]
    car.knob(ps, Vs, ac.gr_outward([(q, LEA) for q in Ft], Vt, out_t), w_ua)


def chest(C, body, rig, skin, keys, cfg=None):
    """Build arquera_rara_pecho_f across the 4 tops, pauldron, 3 capes, and leaf collar."""
    ac._HUMAN[0] = False
    cfg = cfg or variant_chest(0)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    top = cfg["top"]

    def fine_fn(G):
        m = np.zeros(len(G), bool)
        if top in ("corset", "corset_crop"):
            m |= (G[:, 2] > 1.16) & (G[:, 2] < 1.32)
        if top == "halter_silk":
            m |= (G[:, 1] > -C.M["hipf"]) & (G[:, 2] > 0.99) & (G[:, 2] < 1.38) & (np.abs(G[:, 0]) < 0.10)
        if top == "wrap_silk":
            m |= (G[:, 2] > 1.18) & (G[:, 2] < 1.40) & (np.abs(G[:, 0]) < 0.085)
        return m

    if top in ("corset", "corset_crop"):
        bodice = RaraBodiceLayer(
            skin, C.M, cut_bodice(C, cfg), BODICE_EASE,
            torso=False, split=False, trim=0,
            seams=_corset_seams(C, top), mats=(SILK, SILK2),
            extra=bodice_folds(C, cfg), fine=fine_fn,
            top=top, hipf=C.M["hipf"], closed_ref=None,
        )
        bodice.shape(skin.P0, NP)
    else:
        closed_ref = cj.layer(
            skin, C, cut_bodice(C, dict(cfg, _closed=True)), BODICE_EASE, NP,
            torso=True, split=False, trim=0, mats=(SILK, SILK), extra=bodice_folds(C, cfg), fine=fine_fn,
        )
        bodice = RaraBodiceLayer(
            skin, C.M, cut_bodice(C, cfg), BODICE_EASE,
            torso=True, split=False, trim=0, mats=(SILK, SILK),
            extra=bodice_folds(C, cfg), fine=fine_fn,
            top=top, hipf=C.M["hipf"], closed_ref=closed_ref,
        )
        bodice.shape(skin.P0, NP)
    bodice.wall_mat = SILK

    decos = []

    def keep_bodice_trim(pts):
        if top in ("corset", "halter_silk", "wrap_silk") and pts[:, 2].max() < 0.96:
            return False
        if len(pts) < 6:
            return False
        return True

    ed = silver_edging(bodice, TRIM_W, keep_fn=keep_bodice_trim, step=0.005, t=TRIM_T)
    if ed is not None:
        decos.append(ed)

    if top in ("corset", "corset_crop"):
        decos.append(_corset_seam_piping(C, bodice, top))
    elif top == "wrap_silk":
        decos.append(wrap_cross_bands(C, bodice))

    if cfg.get("collar") == "leaf_collar":
        col_car = gr.Car(ghost, skin.wleg < 0.5)
        col_car.clear, col_car.rounds = 0.006, 6
        leaf_collar_deco(col_car, skin, C, body, rig, bodice, cfg)
        if col_car.V:
            decos.append(col_car.bind())

    is_long_cape = cfg["cape"] == "long_open"
    cape_posed = None
    if cfg["cape"] != "none":
        keep_cape = (skin.warm < 0.5) & ((skin.P0[:, 2] > ap.VEIL_BUM_KEEP_Z) if is_long_cape else (skin.wleg < 0.5))
        cape_car = gr.Car(ghost, keep_cape)
        cape_car.clear, cape_car.rounds = LONG_CAPE_CLEAR if is_long_cape else 0.008, 10
        if cfg["cape"] == "half_hood":
            half_hood_cape(cape_car, skin, C, body, rig, bodice, cfg)
        elif is_long_cape:
            cape_posed = long_open_cape(cape_car, skin, C, body, rig, bodice, cfg)
        if cape_car.V:
            decos.append(cape_car.bind())

    if cfg.get("pauldron"):
        pld_car = gr.Car(ghost, (skin.warm > 0.25) | (skin.wleg < 0.5))
        pld_car.clear, pld_car.rounds = PAULDRON_CLEAR, 8
        leaf_scale_pauldron(pld_car, skin, C, body, rig, bodice, cape_posed=cape_posed, has_long_cape=is_long_cape)
        if pld_car.V:
            decos.append(pld_car.bind())

    ob = piece("chest", body, rig, skin, [bodice, ghost], decos, keys, cfg=cfg)
    if top in ("corset", "halter_silk", "wrap_silk"):
        ac.rigid_hips(ob)
    return ob


# ------------------------------------------------------------------ brazales (Hands): long fingerless silk gloves + leather bracer

def arms(C, body, rig, skin, keys, cfg=None):
    """Build arquera_rara_brazales_f: long fingerless silk gloves above elbow (leaf point) + leather forearm bracer."""
    ac._HUMAN[0] = False
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    E, H = C.B["LowerArm"], C.B["Hand"]

    # Long fingerless silk gloves to above the elbow ending in an outer leaf point
    # one inverted tooth: the opening rises GLOVE_POINT of the forearm on the outer face (arm_ang 0), notch inside
    glove_cut = cj.cut_arm(C, dict(s0=GLOVE_S0, zig=(1, -GLOVE_POINT * (H[0] - E[0]), "pico"), fingers=False))
    glove = cj.layer(
        skin, C, glove_cut, GLOVE_EASE, NP, sharp=True, trim=0, mats=(SILK, SILK2),
        extra=cj.creases(lambda G: np.abs(G[:, 0]), ((E[0], 0.026), (H[0] - 0.012, 0.022)), lambda G: np.arctan2(G[:, 1] - E[1], G[:, 2] - E[2])),
    )
    glove.wall_mat = SILK2
    glove_top_trim = silver_edging(
        glove, GLOVE_TOP_TRIM_W,
        keep_fn=lambda pts: np.abs(pts[:, 0]).mean() < H[0] - 0.02,
        step=0.005, t=0.0014,
    )
    glove_hand_trim = silver_edging(
        glove, GLOVE_HAND_TRIM_W,
        keep_fn=lambda pts: np.abs(pts[:, 0]).mean() >= H[0] - 0.02,
        step=0.005, t=0.0010,
    )

    # Leather archer bracer over the forearm (clears silk glove)
    bracer_cut = dict(s0=BRACER_S0, s1=BRACER_S1, zig=(4, BRACER_ZIG, "pico"))
    L = cj.layer(skin, C, cj.cut_arm(C, bracer_cut), BRACER_EASE, NP, mats=(LEA, LEA2), sharp=True)
    L.wall_mat = LEA2
    D = silver_edging(L, ac.BRACER_CUFF_W, step=0.006, t=ac.BRACER_CUFF_T)
    car = gr.Car(ghost, skin.warm > 0.25)

    phis = np.linspace(-math.pi, math.pi, 32, endpoint=False)
    uv_s = _silver_uv_tuple()
    for side in (1, -1):
        xs_b = np.linspace(lerp(E[0], H[0], BRACER_S0 + 0.04), lerp(E[0], H[0], BRACER_S1 - 0.03), 18)
        Ab, Rb = ac.arm_profile(skin, C, side, xs_b, phis)

        # Raised tooled leather leaf motif on outer forearm
        n_lf = 14
        us_l = np.linspace(0.0, 1.0, n_lf)
        r_leaf_b = np.interp(ac.BRACER_LEAF_PHI, phis, Rb[:, 0], period=2.0 * math.pi)
        ang_w = ac.BRACER_LEAF_W / max(r_leaf_b, 0.025)
        cen_s = np.linspace(E[0] + (BRACER_S0 + 0.14) * (H[0] - E[0]), E[0] + (BRACER_S1 - 0.10) * (H[0] - E[0]), n_lf)
        _, Rl = ac.arm_profile(skin, C, side, cen_s, phis)
        Gl_top = np.zeros((n_lf, 5, 3))
        Gl_bot = np.zeros((n_lf, 5, 3))
        for k, u in enumerate(us_l):
            x_ = side * cen_s[k]
            w_scale = max(0.08, (math.sin(math.pi * (u ** 0.72)) ** 0.90) * (1.0 - 0.10 * u))
            tip_taper = math.sin(math.pi * (0.08 + 0.84 * u))
            for j, c_w in enumerate((-1.0, -0.5, 0.0, 0.5, 1.0)):
                phi = ac.BRACER_LEAF_PHI + c_w * w_scale * ang_w
                phi_w = (phi + math.pi) % (2.0 * math.pi) - math.pi
                rk = float(np.interp(phi_w, phis, Rl[:, k], period=2.0 * math.pi)) + BRACER_EASE
                h_proud = 0.0004 if abs(c_w) > 0.8 else ((0.0022 if abs(c_w) < 0.1 else 0.0014) * tip_taper)
                nrm_d = np.array((0.0, math.sin(phi_w), math.cos(phi_w)))
                pt_arm = np.array((x_, float(np.interp(cen_s[k], xs_b, Ab[:, 1])), float(np.interp(cen_s[k], xs_b, Ab[:, 2]))))
                Gl_top[k, j] = pt_arm + nrm_d * (rk + h_proud)
                Gl_bot[k, j] = pt_arm + nrm_d * (rk - 0.0006)
        Vl = np.vstack([Gl_top.reshape(-1, 3), Gl_bot.reshape(-1, 3)])
        ol = n_lf * 5
        Fl = []
        idxl = lambda i, j: i * 5 + j  # noqa: E731
        for i in range(n_lf - 1):
            for j in range(4):
                Fl.append(((idxl(i, j), idxl(i + 1, j), idxl(i + 1, j + 1), idxl(i, j + 1)), LEA2))
            Fl.append(((idxl(i, 0), idxl(i + 1, 0), ol + idxl(i + 1, 0), ol + idxl(i, 0)), LEA2))
            Fl.append(((idxl(i, 4), idxl(i + 1, 4), ol + idxl(i + 1, 4), ol + idxl(i, 4)), LEA2))
        for j in range(4):
            Fl.append(((idxl(0, j), idxl(0, j + 1), ol + idxl(0, j + 1), ol + idxl(0, j)), LEA2))
            Fl.append(((idxl(n_lf - 1, j), idxl(n_lf - 1, j + 1), ol + idxl(n_lf - 1, j + 1), ol + idxl(n_lf - 1, j)), LEA2))
        leaf_ctr = 0.5 * (Gl_top[:, 2].mean(0) + Gl_bot[:, 2].mean(0))
        Fl_out = []
        for q, m in Fl:
            n_q = np.cross(Vl[q[1]] - Vl[q[0]], Vl[q[2]] - Vl[q[0]])
            out_q = Vl[list(q)].mean(0) - leaf_ctr
            Fl_out.append((q if (n_q @ out_q) >= 0.0 else q[::-1], m))
        car.put(Vl, Fl_out, ac.sleeve_weights(skin, C, Vl, side))

        # Green-patinated brass leaf clasp centered on outer tooled leaf
        p_cl = Gl_top[n_lf // 2, 2]
        n_cl = unit(np.array((0.0, math.sin(ac.BRACER_LEAF_PHI), math.cos(ac.BRACER_LEAF_PHI))))
        clasp = ac.leaf_clasp_solid(HOJA, length=ac.LEAF_CLASP_LEN * BRACER_CLASP_SCALE, half_w=ac.LEAF_CLASP_W * BRACER_CLASP_SCALE)
        W_cl = ac.sleeve_weights(skin, C, p_cl[None], side)[0]
        ac.solid(car, ac.at_frame(clasp, ac.frame_at(n_cl, up=(side, 0.0, 0.0)), p_cl + n_cl * 0.0008), W_cl, p_cl)

        # Crossed silver lacing + brass eyelets along inner forearm seam
        n_rows = ac.BRACER_LACE_CROSS + 1
        xs_l = np.linspace(lerp(E[0], H[0], BRACER_S0 + 0.07), lerp(E[0], H[0], BRACER_S1 - 0.05), n_rows)
        Al, R_lace = ac.arm_profile(skin, C, side, xs_l, phis)
        pts_eye = [[], []]
        for k in range(n_rows):
            rk_m = float(np.interp(ac.BRACER_LACE_PHI, phis, R_lace[:, k], period=2.0 * math.pi)) + BRACER_EASE
            dphi = ac.BRACER_LACE_W / max(rk_m, 0.025)
            for s_idx, sg in enumerate((-1.0, 1.0)):
                phi = ac.BRACER_LACE_PHI + sg * dphi
                rk = float(np.interp(phi, phis, R_lace[:, k], period=2.0 * math.pi)) + BRACER_EASE + 0.0008
                n_d = np.array((0.0, math.sin(phi), math.cos(phi)))
                pe = Al[k] + n_d * rk
                pts_eye[s_idx].append(pe)
                ey = ac.stack([(0.0, ac.ngon(0.0028, 8)), (0.0014, ac.ngon(0.0022, 8))], HOJA)
                ac.solid(car, ac.at_frame(ey, ac.frame_at(n_d), pe), ac.sleeve_weights(skin, C, pe[None], side)[0], pe)
        for k in range(n_rows - 1):
            for p_a, p_b in ((pts_eye[0][k], pts_eye[1][k + 1]), (pts_eye[1][k], pts_eye[0][k + 1])):
                mid = 0.5 * (p_a + p_b)
                n_mid = unit(np.array((0.0, math.sin(ac.BRACER_LACE_PHI), math.cos(ac.BRACER_LACE_PHI))))
                Vt, Ft, out_t = gr.tube(np.vstack([p_a, mid + n_mid * 0.0014, p_b]), ac.BRACER_LACE_R, 6, cap=True)
                car.put(Vt, ac.gr_outward([(q, PLATA) for q in Ft], Vt, out_t),
                        ac.sleeve_weights(skin, C, Vt, side), uv=np.tile(np.array(uv_s), (len(Vt), 1)))

    decos = [d for d in (glove_top_trim, glove_hand_trim, D) if d is not None] + [car.bind()]
    return piece("arms", body, rig, skin, [glove, L, ghost], decos, keys, cfg=cfg)


# ------------------------------------------------------------------ piernas (Legs): shorts, 4 skirts, silk sash + silver-leaf knot

def _petal_hem(a, b, z_side, z_tip):
    """Smooth arched elven flower/leaf petal hem across span [a, b]."""
    def hem(t):
        u = np.clip((t - a) / max(b - a, 1e-4), 0.0, 1.0)
        s = abs(2.0 * float(u) - 1.0)
        arch = (max(0.0, 1.0 - s ** 1.55)) ** 0.78
        return float(lerp(z_side, z_tip, arch))
    return hem


def _rara_hang(C, skin, layer, hm, S):
    """Hanging silk sheet with silver-leaf embroidery (PLATA) neatly oriented along hem & side borders."""
    F = ap._poco_hang(C, skin, layer, hm, dict(S, bottom=HANG_MAP_BOT), single_layer=False)
    nu, nv = S["nu"], S["nv"]
    Vs = F.V
    # Ensure bottom hem and both left/right side edges keep silver piping strictly outward (v=0 outer, v=1 inner)
    for i in range(nu):
        F.uv[i * nv + (nv - 1)] = (F.uv[i * nv + (nv - 1)][0], 0.0, 0.0)
        F.uv[i * nv + (nv - 2)] = (F.uv[i * nv + (nv - 2)][0], 1.0, 0.0)
    if S.get("bind_sides", True):
        for i_s, v_uv in ((0, 0.0), (1, 1.0), (nu - 2, 1.0), (nu - 1, 0.0)):
            pts = np.array([Vs[i_s * nv + j] for j in range(nv)])
            arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]) / ac.VINE_U
            for j in range(nv - 1):
                F.uv[i_s * nv + j] = (arc[j], v_uv, 0.0)
    return F


def build_skirt(C, skin, shorts, hm, skirt_kind):
    """Build one of the four Rare skirts (petals, petals_short, slit_long, tabard_petal)."""
    sheets = []
    two = 2.0 * math.pi

    if skirt_kind == "petals":
        # Two overlapping layers of long petal panels, open at the front sides (+-0.48..0.95 rad) to show thighs
        under_specs = (
            (PETAL_UNDER_BACK_SPAN[0], PETAL_UNDER_BACK_SPAN[1], PETAL_UNDER_BACK_Z, 0.0040, 0.0095, 28, 20),
            (0.95, 2.38, PETAL_UNDER_SIDE_Z, 0.0048, 0.0115, 22, 16),
            (two - 2.38, two - 0.95, PETAL_UNDER_SIDE_Z, 0.0048, 0.0115, 22, 16),
            (-0.48, 0.48, PETAL_UNDER_FRONT_Z, 0.0046, 0.0110, 20, 16),
        )
        for k, (a, b, z_pair, e0, e1, nu_p, nv_p) in enumerate(under_specs):
            span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
            sheets.append(_rara_hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP, top_ref=SKIRT_TOP,
                hem=_petal_hem(a + 0.04, b - 0.04, z_pair[0], z_pair[1]),
                nu=nu_p, nv=nv_p, inner=2, ease=(e0, e1), flare=0.14,
                fold=(8, 0.012, 0.35 * k), mat=SILK2, bind_sides=True,
            )))

        over_specs = (
            (2.48, 3.80, PETAL_OVER_BACK_Z, 0.0074, 0.0165, 24, 14),
            (1.02, 2.55, PETAL_OVER_SIDE_Z, 0.0080, 0.0175, 22, 12),
            (two - 2.55, two - 1.02, PETAL_OVER_SIDE_Z, 0.0080, 0.0175, 22, 12),
            (-0.42, 0.42, PETAL_OVER_FRONT_Z, 0.0078, 0.0165, 18, 12),
        )
        for k, (a, b, z_pair, e0, e1, nu_p, nv_p) in enumerate(over_specs):
            span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
            sheets.append(_rara_hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP + 0.0005, top_ref=SKIRT_TOP,
                hem=_petal_hem(a + 0.04, b - 0.04, z_pair[0], z_pair[1]),
                nu=nu_p, nv=nv_p, inner=2, ease=(e0, e1), flare=0.16,
                fold=(8, 0.011, 0.45 * k + 0.6), mat=SILK, bind_sides=True,
            )))
        return sheets

    if skirt_kind == "petals_short":
        # One short layer of alternating petal panels high on the thighs
        short_specs = (
            (-0.46, 0.46, True, 0.0),
            (0.42, 1.38, False, 0.008),
            (-1.38, -0.42, False, 0.008),
            (1.30, 2.65, True, 0.0),
            (-2.65, -1.30, True, 0.0),
            (2.55, 3.73, False, -0.012),
        )
        for k, (a, b, is_over, dz) in enumerate(short_specs):
            span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
            e0, e1 = (0.0064, 0.0145) if is_over else (0.0044, 0.0096)
            sheets.append(_rara_hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP + (0.0004 if is_over else 0.0), top_ref=SKIRT_TOP,
                hem=_petal_hem(a + 0.04, b - 0.04, PETAL_SHORT_Z[0] + dz, PETAL_SHORT_Z[1] + dz),
                nu=18, nv=10, inner=2, ease=(e0, e1), flare=0.14 if is_over else 0.11,
                fold=(8, 0.009, 0.5 * k), mat=SILK if is_over else SILK2, bind_sides=True,
            )))
        return sheets

    if skirt_kind == "slit_long":
        # Long silk skirt to the ankle with two high side slits
        for a, b in (
            (SLIT_LONG_HALF_F - 0.06, math.pi - SLIT_LONG_HALF_B + 0.06),
            (math.pi + SLIT_LONG_HALF_B - 0.06, two - SLIT_LONG_HALF_F + 0.06),
        ):
            sheets.append(_rara_hang(C, skin, shorts, hm, dict(
                span=lambda v, a=a, b=b: (a, b), top=SKIRT_TOP, top_ref=SKIRT_TOP,
                hem=lambda t: SLIT_LONG_APEX_Z,
                nu=12, nv=4, inner=2, ease=(0.0038, 0.0044), flare=0.02,
                fold=(8, 0.003, 0.0), mat=SILK, bind_sides=False,
            )))
        for a, b, mat_p in (
            (-SLIT_LONG_HALF_F, SLIT_LONG_HALF_F, SILK),
            (math.pi - SLIT_LONG_HALF_B, math.pi + SLIT_LONG_HALF_B, SILK2),
        ):
            sheets.append(_rara_hang(C, skin, shorts, hm, dict(
                span=lambda v, a=a, b=b: (a + 0.08 * sst(0.10, 0.85, v), b - 0.08 * sst(0.10, 0.85, v)),
                top=SKIRT_TOP, top_ref=SKIRT_TOP,
                hem=ac.leaf_panel_hem(a + 0.08, b - 0.08, SLIT_LONG_Z, SLIT_LONG_DROP, points=3),
                nu=29, nv=24, inner=2, ease=(0.0052, 0.0170), flare=0.14,
                fold=(10, 0.018, 0.5), mat=mat_p, bind_sides=True,
            )))
        return sheets

    # skirt_kind == "tabard_petal": front and back petal tabards over the shorts
    # Each tabard = TABARD_PANELS overlapping petal panels (outer ones under, the centre one over)
    step = 2.0 * TABARD_HALF_ANG / TABARD_PANELS
    for c0, z_pair, mat_c, mat_s in ((0.0, TABARD_FRONT_Z, SILK, SILK2), (math.pi, TABARD_BACK_Z, SILK2, SILK)):
        for i in range(TABARD_PANELS):
            a = max(c0 - TABARD_HALF_ANG, c0 - TABARD_HALF_ANG + i * step - 0.5 * TABARD_OVERLAP)
            b = min(c0 + TABARD_HALF_ANG, c0 - TABARD_HALF_ANG + (i + 1) * step + 0.5 * TABARD_OVERLAP)
            centre = i == TABARD_PANELS // 2
            rise = 0.0 if centre else TABARD_SIDE_RISE
            add = TABARD_CENTRE_ADD if centre else 0.0
            sheets.append(_rara_hang(C, skin, shorts, hm, dict(
                span=lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v),
                top=TABARD_TOP_Z + (0.0005 if centre else 0.0), top_ref=TABARD_TOP_Z,
                hem=_petal_hem(a + 0.04, b - 0.04, z_pair[0] + rise, z_pair[1] + rise),
                nu=12, nv=20, inner=2, ease=(TABARD_EASE[0] + add, TABARD_EASE[1] + add), flare=0.14,
                fold=(6, 0.005, 0.5 * i), mat=mat_c if centre else mat_s, bind_sides=True,
            )))
    return sheets


def silk_sash(car, C, skin, shorts, hm, sk_sheets, has_sash):
    """Silk sash with a silver-leaf buckle-free knot & petal tails (or slim silk waistband when sash=False)."""
    ax = hm[0]
    Wh = ac.group_w(skin, Hips=1.0)
    uv_s = _silver_uv_tuple()

    if not has_sash:
        nu = 72
        ts = np.linspace(-math.pi, math.pi, nu, endpoint=False)
        V = np.zeros((nu, 4, 3))
        uv = np.zeros((nu, 4, 3))
        per = float(max(1, round(0.85 / ac.VINE_U)))
        for i, t in enumerate(ts):
            r = ac.hang_radius(hm, t, SKIRT_TOP) + 0.0105
            dv = np.array((math.sin(t), -math.cos(t), 0.0))
            for k, (dz, dr) in enumerate(((-0.008, -0.002), (-0.008, 0.0028), (0.008, 0.0028), (0.008, -0.002))):
                V[i, k] = (ax[0] + (r + dr) * dv[0], ax[1] + (r + dr) * dv[1], SKIRT_TOP + dz)
                uv[i, k] = (i / float(nu) * per, k / 3.0, per)
        Vf = V.reshape(-1, 3)
        faces = [(q, PLATA if (min(idx_ % 4 for idx_ in q) == 1) else SILK2)
                 for q, _ in gr.grid_faces(nu, 4, SILK2, closed=True)]
        car.put(Vf, ac.gr_outward(faces, Vf, np.array((ax[0], ax[1], SKIRT_TOP))),
                np.tile(Wh, (len(Vf), 1)), uv=uv.reshape(-1, 3))
        return

    # Wrapped silk sash band (SASH + PLATA silver-leaf borders)
    nu, nv = 84, 9
    ts = np.linspace(-math.pi, math.pi, nu, endpoint=False)
    V = np.zeros((nu, nv, 3))
    uv = np.full((nu, nv, 3), -9.0)
    per = float(max(1, round(0.92 / ac.VINE_U)))
    for i, t in enumerate(ts):
        dv = np.array((math.sin(t), -math.cos(t), 0.0))
        r_sk = ac.hang_radius(hm, t, SASH_Z)
        for k, v in enumerate(np.linspace(0.0, 1.0, nv)):
            z = SASH_Z + (0.5 - v) * SASH_H
            tuck = -0.0035 if k in (0, nv - 1) else 0.0
            pleat = 0.0020 * math.sin(3.0 * math.pi * v + 1.2 * math.sin(2.0 * t))
            r_ = r_sk + SASH_EASE + pleat + tuck
            V[i, k] = (ax[0] + r_ * dv[0], ax[1] + r_ * dv[1], z)
            if k in (0, 1):
                uv[i, k] = (i / float(nu) * per, float(k), per)
            elif k in (nv - 2, nv - 1):
                uv[i, k] = (i / float(nu) * per, float(nv - 1 - k), per)
    Vf = V.reshape(-1, 3)
    faces = []
    for q, m in gr.grid_faces(nu, nv, SASH, closed=True):
        j_min = min(idx_ % nv for idx_ in q)
        j_max = max(idx_ % nv for idx_ in q)
        edge = (j_min <= 1) or (j_max >= nv - 2)
        faces.append((q, PLATA if edge else m))
    car.put(Vf, ac.gr_outward(faces, Vf, np.array((ax[0], ax[1], SASH_Z))),
            np.tile(Wh, (len(Vf), 1)), uv=uv.reshape(-1, 3))

    # Buckle-free silk knot on left hip adorned with a sculpted silver leaf
    rk = ac.hang_radius(hm, SASH_KNOT_T, SASH_Z) + SASH_EASE + 0.006
    dk = np.array((math.sin(SASH_KNOT_T), -math.cos(SASH_KNOT_T), 0.0))
    pk = np.array((ax[0], ax[1], SASH_Z)) + dk * rk
    kv, kf = gr.ico(pk, 0.018, 2)
    B_k = ac.frame_at(dk)
    kv_local = (kv - pk) @ B_k
    kv = pk + (kv_local * np.array((1.35, 1.05, 0.72))) @ B_k.T
    car.knob(pk, kv, ac.gr_outward([(q, SASH) for q in kf], kv, pk), Wh)

    leaf_pin = ac.leaf_clasp_solid(PLATA, length=SASH_LEAF_LEN, half_w=SASH_LEAF_W)
    p_leaf = pk + dk * 0.0145
    _solid_with_uv(car, ac.at_frame(leaf_pin, B_k, p_leaf), Wh, p_leaf, uv_val=uv_s)

    # Two hanging petal-tipped silk sash tails with silver-leaf embroidery & libre
    sk_pts = [shorts.base[0]] + [sh.V for sh in sk_sheets]
    sk_tris = [shorts.cl.T]
    off_u = len(shorts.base[0])
    for sh in sk_sheets:
        for q, _, _, _ in sh.f:
            sk_tris.append([(off_u + q[0], off_u + q[1], off_u + q[2]),
                            (off_u + q[0], off_u + q[2], off_u + q[3])] if len(q) == 4
                           else [(off_u + q[0], off_u + q[1], off_u + q[2])])
        off_u += len(sh.V)
    bvh_sk = BVHTree.FromPolygons([tuple(p) for p in np.vstack(sk_pts)],
                                  [tuple(t) for grp in sk_tris for t in grp])

    lu_i, hp_i = skin.groups.index("LeftUpperLeg"), skin.groups.index("Hips")
    for dt_k, ln_t, lean, dr_off in ((-0.06, SASH_TAIL_LENS[0], 0.05, 0.012), (0.07, SASH_TAIL_LENS[1], -0.06, 0.006)):
        nu_t, nv_t = 7, 16
        Gt = np.zeros((nv_t, nu_t, 3))
        uv_t = np.full((nv_t, nu_t, 3), -9.0)
        free_t = np.zeros((nv_t, nu_t))
        Wt = np.zeros((nv_t, nu_t, len(skin.groups)))
        for j in range(nv_t):
            v = j / float(nv_t - 1)
            z = SASH_Z - 0.012 - ln_t * v
            tc = SASH_KNOT_T + dt_k + lean * v
            wd = SASH_TAIL_W * (0.42 + 0.58 * float(sst(0.0, 0.35, v)))
            for i, ux in enumerate(np.linspace(-0.5, 0.5, nu_t)):
                t = tc + ux * (wd / max(rk, 0.12))
                d_v = Vector((math.sin(t), -math.cos(t), 0.0))
                hit = bvh_sk.ray_cast(Vector((ax[0], ax[1], z)) + d_v * 0.45, -d_v, 0.45)
                r_under = (0.45 - hit[3]) if hit[0] is not None else ac.hang_radius(hm, t, z)
                r_ = r_under + dr_off + 0.008 * v + 0.002 * math.sin(v * 8.0 + ux * 3.0)
                petal_tip = 0.012 * (1.0 - abs(ux) * 2.0) ** 0.85 * float(sst(0.80, 1.0, v))
                Gt[j, i] = (ax[0] + r_ * d_v.x, ax[1] + r_ * d_v.y, z - petal_tip)
                free_t[j, i] = float(sst(0.08, 1.0, v))
                w_leg = 0.55 * float(sst(0.08, 0.55, v))
                Wt[j, i, hp_i] = 1.0 - w_leg
                Wt[j, i, lu_i] = w_leg
                if j >= nv_t - 2:
                    uv_t[j, i] = (0.5 + ux, float(nv_t - 1 - j), 0.0)
                elif i in (0, nu_t - 1):
                    uv_t[j, i] = (v * ln_t / ac.VINE_U, 0.0, 0.0)
                elif i in (1, nu_t - 2):
                    uv_t[j, i] = (v * ln_t / ac.VINE_U, 1.0, 0.0)
        Vt = Gt.reshape(-1, 3)
        out_t = Vt - np.array((ax[0], ax[1], 0.0))
        out_t[:, 2] = 0.0
        faces_t = [(q, PLATA if (min(k // nu_t for k in q) >= nv_t - 2 or min(k % nu_t for k in q) == 0 or max(k % nu_t for k in q) == nu_t - 1) else SASH)
                   for q, _ in gr.grid_faces(nv_t, nu_t, SASH, closed=False)]
        car.put(Vt, ac.gr_outward(faces_t, Vt, out_t), Wt.reshape(-1, len(skin.groups)),
                free=free_t.ravel(), uv=uv_t.reshape(-1, 3))


def legs(C, body, rig, skin, keys, cfg=None):
    """Build arquera_rara_piernas_f: dark silk shorts, 4 skirt silhouettes, silk sash with silver-leaf knot."""
    ac._HUMAN[0] = False
    cfg = cfg or variant_legs(0)
    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)

    shorts = cj.layer(
        skin, C,
        cl.cut_shorts(C, dict(top=SHORTS_TOP - M["crotch"], in_=SHORTS_IN, out=SHORTS_OUT)),
        SHORTS_EASE, NP, torso=True, split=False, trim=0, seams=(C.side,), mats=(SHORTS, SHORTS),
    )
    shorts.wall_mat = SHORTS

    hm = cj.hang_map(C, skin, SKIRT_TOP, HANG_MAP_BOT, shorts)
    sk_sheets = build_skirt(C, skin, shorts, hm, cfg["skirt"])

    car = gr.Car(ghost, skin.warm < 0.5)
    silk_sash(car, C, skin, shorts, hm, sk_sheets, cfg["sash"])

    decos = sk_sheets + ([car.bind()] if car.V else [])
    ob = piece("legs", body, rig, skin, [shorts, ghost], decos, keys, cfg=cfg)
    ac.rigid_hips(ob)
    return ob


# ------------------------------------------------------------------ botas (Feet): over-the-knee leather boots, cuff silver leaf

def feet(C, body, rig, skin, keys, cfg=None):
    """Build arquera_rara_botas_f: over-the-knee leather boots with silk leaf cuff, silver leaf on cuff & lacing."""
    ac._HUMAN[0] = False
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.024),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0.0, 1.0))  # noqa: E731

    shaft = cj.layer(
        skin, C, cj.cut_legband(C, dict(z0=BOOT_Z0, z1=BOOT_Z1)),
        0.0056, NP, trim=0, mats=(LEA2, LEA2), seams=[lambda G: np.abs(G[:, 0]) - legx(G)],
        extra=lambda G: 0.72 * fold(G) + 0.0022 * (1.0 - sst(0.150, 0.215, G[:, 2])),
    )
    shaft.wall_mat = LEA2

    cuff = cj.layer(
        skin, C,
        cj.cut_legband(C, dict(z0=BOOT_CUFF_Z0, z1=BOOT_CUFF_Z1, zig0=BOOT_CUFF_ZIG)),
        BOOT_CUFF_EASE, NP, sharp=True, trim=0, mats=(SILK2, SILK2),
        extra=lambda G: 0.0032 * (1.0 - sst(BOOT_CUFF_Z0, BOOT_CUFF_Z1, G[:, 2])),
    )
    cuff.wall_mat = SILK2
    cuff_trim = silver_edging(cuff, 0.0085, step=0.005, t=0.0018)

    # Lower ankle buckled strap
    D = Deco(shaft)
    keep_st = cl.STRAP_T
    try:
        cl.STRAP_T = ac.BOOT_STRAP_T
        for side in (1, -1):
            p, ax = cl.limb_point(C, "Foot", "LowerLeg", (BOOT_STRAP_Z - F_[2]) / (K[2] - F_[2]), side)
            cl.belt(D, p, ax, 0.015, LEA, HOJA, buckle_at=0.68 if side > 0 else 0.32,
                    size=(0.019, 0.021), n=50, reach=0.14)
    finally:
        cl.STRAP_T = keep_st

    # Boot last + front cross-lacing + silver leaf on each cuff
    car = gu.Carrier(ghost, skin.wleg > 0.5)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    try:
        gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA2, LEA2, HOJA, LEA2
        gu.SOLE = dict(keep[4], heel=ac.BOOT_HEEL, back=0.052, arch=-0.0020)
        gu.last_boot(car, skin, C)
    finally:
        gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep
    ac.fix_boot_car(car, skin)

    bvh_sh = BVHTree.FromPolygons([tuple(p) for p in shaft.base[0]], [tuple(t) for t in shaft.cl.T])
    bvh_cf = BVHTree.FromPolygons([tuple(p) for p in cuff.base[0]], [tuple(t) for t in cuff.cl.T])
    lace_car = gr.Car(ghost, skin.wleg > 0.5)
    uv_s = _silver_uv_tuple()
    for side in (1, -1):
        # Crossed silver lacing along lower shin
        zs = np.linspace(BOOT_LACE_Z[0], BOOT_LACE_Z[1], BOOT_LACE_CROSS + 1)
        rows = []
        for z in zs:
            p_ax, _ = cl.limb_point(C, "Foot", "LowerLeg", (z - F_[2]) / (K[2] - F_[2]), side)
            row = []
            for sx in (-1.0, 1.0):
                hit = bvh_sh.ray_cast(Vector((float(p_ax[0] + sx * BOOT_LACE_W), -0.40, float(z))), Vector((0.0, 1.0, 0.0)), 0.55)
                if hit[0] is None:
                    break
                n = unit(np.array(hit[1]))
                if n[1] > 0:
                    n = -n
                row.append((np.array(hit[0]) + n * 0.0014, n))
            if len(row) == 2:
                rows.append(row)
        for p, n in [pt for r in rows for pt in r]:
            ey = ac.stack([(0.0, ac.ngon(0.0026, 8)), (0.0012, ac.ngon(0.0020, 8))], HOJA)
            ac.solid(lace_car, ac.at_frame(ey, ac.frame_at(n), p - n * 0.0006), gu.foot_weights(skin, p[None], side)[0], p)
        for k in range(len(rows) - 1):
            for (pa, na), (pb, nb) in ((rows[k][0], rows[k + 1][1]), (rows[k][1], rows[k + 1][0])):
                mid = 0.5 * (pa + pb) + unit(na + nb) * 0.0014
                Vt, Ft, out_t = gr.tube(np.vstack([pa, mid, pb]), BOOT_LACE_R, 6, cap=True)
                lace_car.put(Vt, ac.gr_outward([(q, PLATA) for q in Ft], Vt, out_t),
                             gu.foot_weights(skin, Vt, side), uv=np.tile(np.array(uv_s), (len(Vt), 1)))

        # Sculpted silver leaf ornament on outer-front of each over-the-knee cuff
        u_leg = (BOOT_CUFF_LEAF_Z - K[2]) / max(C.B["UpperLeg"][2] - K[2], 1e-4)
        p_leg = lerp(K, C.B["UpperLeg"], np.clip(u_leg, 0.0, 1.0))
        p_leg = np.array((side * p_leg[0], p_leg[1], BOOT_CUFF_LEAF_Z))
        phi = side * BOOT_CUFF_LEAF_PHI
        d_cf = Vector((math.sin(phi), -math.cos(phi), 0.0))
        hit_cf = bvh_cf.ray_cast(Vector(p_leg) + d_cf * 0.25, -d_cf, 0.25)
        if hit_cf[0] is not None:
            p_cf = np.array(hit_cf[0])
            n_cf = unit(np.array(hit_cf[1]))
            if float(n_cf @ np.array((d_cf.x, d_cf.y, 0.0))) < 0.0:
                n_cf = -n_cf
            cuff_leaf = ac.leaf_clasp_solid(PLATA, length=BOOT_CUFF_LEAF_LEN, half_w=BOOT_CUFF_LEAF_W)
            W_cf = gr.nearest_w(skin, p_cf[None], side)[0]
            _solid_with_uv(lace_car, ac.at_frame(cuff_leaf, ac.frame_at(n_cf), p_cf + n_cf * 0.0016), W_cf, p_cf, uv_val=uv_s)

    decos = [D, car.bind()]
    if cuff_trim is not None:
        decos.append(cuff_trim)
    if lace_car.V:
        decos.append(lace_car.bind())
    return piece("feet", body, rig, skin, [shaft, cuff, ghost], decos, keys, cfg=cfg)


# ------------------------------------------------------------------ sitting drape ("Sentada") & finalize

def sit_drape(ob, body, rig, skin, C=None, cfg=None, is_chest=False):
    """Drape hanging petals/slits/tabards/sash tails onto lap & clear posed legs for back capes."""
    me = ob.data
    ca = me.color_attributes.get(at.FREE_ATTR)
    if not ca:
        return
    free = np.array([d.color[0] for d in ca.data])
    V0 = np.array([v.co for v in (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices)])
    z_top = 0.942 if is_chest else SKIRT_TOP
    mask = (free > 0.02) & (V0[:, 2] < z_top)
    if not mask.any():
        return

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
    V_posed = ac.pose_v(V0, W, M)
    P_hips = (np.hstack([V0, np.ones((len(V0), 1))]) @ M_hips.T)[:, :3]

    legs_ = skin.T[(skin.wleg[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_])
    N_leg = bf.vnormals(P, skin.T)

    if C is not None:
        ax = np.array((0.0, -C.M["hipf"]))
    else:
        ring = V0[mask & (V0[:, 2] > z_top - 0.06)]
        ax = np.array((0.0, float(ring[:, 1].mean()))) if len(ring) else np.array((0.0, 0.0))

    def lap(x, y):
        hit = bvh.ray_cast(Vector((x, y, 1.5)), Vector((0.0, 0.0, -1.0)))
        return hit[0].z if hit[0] is not None else -9.0

    skirt_kind = (cfg or BASE_LEGS).get("skirt", "petals")
    has_slits = (not is_chest) and (skirt_kind == "slit_long")
    is_cape_back = is_chest and (cfg or BASE_CHEST).get("cape", "half_hood") in ("half_hood", "long_open")
    y_front_knee = y_knee - ac.SIT_KNEE_FWD
    t0_all = np.arctan2(V0[:, 0] - ax[0], -(V0[:, 1] - ax[1]))
    V_tgt = V_posed.copy()
    lap_gap = ac.SIT_LAP_GAP + (0.008 if is_chest else 0.0)

    for i in np.where(mask)[0]:
        x0, y0, z0 = V0[i]
        t0 = float(t0_all[i])
        drop = z_top - z0
        s = max(0.0, drop - 0.028)
        if s <= ac.SIT_THIGH_LEN:
            u = s / ac.SIT_THIGH_LEN
            y_f = lerp(y0, y_front_knee, u ** 0.88)
            z_bend = 0.0
        else:
            over = s - ac.SIT_THIGH_LEN
            y_f = y_front_knee - ac.SIT_KNEE_OUT * math.sin(min(over / 0.06, 1.0) * math.pi * 0.5) - 0.02 * over
            z_bend = -over

        y_sample = max(y_f, y_knee - 0.015)
        mid = lap(math.copysign(ac.SIT_THIGH_MID_X, x0), y_sample)
        if mid > 0.0:
            if abs(x0) < ac.SIT_THIGH_SPAN:
                z_surf = max(lap(x0, y_sample), mid - 0.018)
            else:
                z_surf = mid - 0.018 - min(0.95 * (abs(x0) - ac.SIT_THIGH_SPAN), 0.065)
            z_f = z_surf + lap_gap + z_bend
        else:
            z_f = z0

        p_front = lerp(P_hips[i], np.array((x0, y_f, z_f)), float(sst(0.0, ac.SIT_LAP_RAMP, s)))
        p_back = P_hips[i].copy()
        if is_cape_back and y0 > ax[1] + CAPE_SIT_BACK_Y:
            if p_back[2] < CAPE_SIT_MIN_Z + CAPE_SIT_BACK_PUSH:
                dz_low = max(0.0, (CAPE_SIT_MIN_Z + CAPE_SIT_BACK_PUSH) - p_back[2])
                p_back[1] += dz_low * 0.88
                p_back[2] = max(p_back[2], CAPE_SIT_MIN_Z + 0.25 * dz_low)
            w_side = 0.0
        else:
            w_side = 1.0 - float(sst(ac.SIT_SIDE_SPAN[0], ac.SIT_SIDE_SPAN[1], abs(t0)))
            if has_slits and z0 < SLIT_LONG_APEX_Z and abs(t0) > SLIT_LONG_HALF_F - 0.12:
                w_side *= float(sst(SLIT_LONG_APEX_Z - ac.SIT_SLIT_FALL, SLIT_LONG_APEX_Z, z0))
        V_tgt[i] = lerp(p_back, p_front, w_side)

    E = np.array([e.vertices for e in me.edges])
    E = E[(V0[E[:, 0], 2] < z_top) & (V0[E[:, 1], 2] < z_top) & mask[E].any(1)]
    if len(E):
        a_e = np.concatenate([E[:, 0], E[:, 1]])
        b_e = np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a_e, minlength=len(V_tgt)), 1)
    else:
        a_e = b_e = deg = None

    def clamp_legs():
        for i in np.where(mask)[0]:
            x, y, z = V_tgt[i]
            if y > y_knee - 0.05 and z > z_knee - 0.10 and abs(t0_all[i]) < 1.35 and not (is_cape_back and V0[i, 1] > ax[1] + CAPE_SIT_BACK_Y):
                mid = lap(math.copysign(ac.SIT_THIGH_MID_X, x), y)
                if mid > 0.0 and abs(x) < ac.SIT_THIGH_SPAN:
                    z_min = max(lap(x, y), mid - 0.018) + ac.SIT_LEG_CLEAR + (0.006 if is_chest else 0.0)
                    if z < z_min:
                        V_tgt[i, 2] = z_min
            loc, _, f_idx, _ = bvh.find_nearest(Vector(V_tgt[i]))
            tri = legs_[f_idx]
            nn = unit((N_leg[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0))
            d_leg = float((V_tgt[i] - np.array(loc)) @ nn)
            clr = ac.SIT_LEG_CLEAR + (0.005 if is_chest else 0.0)
            if -0.05 < d_leg < clr:
                V_tgt[i] += nn * (clr - d_leg)

    if a_e is not None:
        for _ in range(ac.SIT_SMOOTH_ITERS):
            m = np.stack([np.bincount(a_e, V_tgt[b_e, c], len(V_tgt)) for c in range(3)], 1) / deg[:, None]
            V_tgt[mask] = 0.5 * V_tgt[mask] + 0.5 * m[mask]
    clamp_legs()
    if a_e is not None:
        for _ in range(2):
            m = np.stack([np.bincount(a_e, V_tgt[b_e, c], len(V_tgt)) for c in range(3)], 1) / deg[:, None]
            V_tgt[mask] = 0.6 * V_tgt[mask] + 0.4 * m[mask]
    clamp_legs()

    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    rest_sentada = gu.unpose(V_tgt, W, M)
    k.data.foreach_set("co", np.where(mask[:, None], rest_sentada, V0).ravel())
    k.value = 0.0


def finalize_piece(slot, ob, rig, skin, C, body, cfg=None, dense=False, sit=True):
    """Decimate layered surfaces, drop loose faces, restore UVs, mark sharp & add Sentada."""
    keep_cap = gr.LIGHT_CAP
    try:
        if not dense:
            own = np.zeros(len(ob.data.vertices))
            ob.data.attributes["propio"].data.foreach_get("value", own)
            ob.data.calc_loop_triangles()
            mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
            print("%s: capas %d, piezas sueltas %d" % (slot, len(ob.data.loop_triangles) - mine, mine))
            gr.LIGHT_CAP = 0.0010 if slot == "legs" else 0.0016
            gr.lighten(ob, rig, mine + TRIS[slot])
        gr.drop_loose(ob)
        ac.clean_mesh(ob, orient=(slot == "feet"), skin=skin)
        ac.own_uv(ob)
        ac.drop_unused_materials(ob)
        ob.data.set_sharp_from_angle(angle=math.radians(42))
    finally:
        gr.LIGHT_CAP = keep_cap
    if sit and slot in ("legs", "chest"):
        sit_drape(ob, body, rig, skin, C=C, cfg=cfg, is_chest=(slot == "chest"))


# ------------------------------------------------------------------ sheets & QA checks

def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, wig=None, bust_key=None):
    """Render 8 seed looks (front & 3/4) to docs/galeria/personajes/arquera_rara/arquera_rara_semillas[_bust].png."""
    import vestido_maga as vm
    bkey = bust_key or "b35"
    suffix = ("_" + bust_key) if bust_key else ""
    tiles_dir = os.path.join(TILES, "semillas" + suffix)
    os.makedirs(tiles_dir, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)

    own_scene = body is None or rig is None or obs is None
    if own_scene:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["arquera_rara_%s_f" % NAMES[s]] for s in SLOTS]
    own_wig = wig is None
    if own_wig:
        wig = ac._wear_hair(body, rig)

    body.hide_render = False
    vm.hide_bra(body)
    if own_scene:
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

    by = {o.name.split("_")[2]: o for o in obs}
    for n in ("pecho", "piernas"):
        if n in by:
            by[n].hide_render = True
    for n in ("brazales", "botas"):
        if n in by:
            by[n].hide_render = False
    bracers, boots = by.get("brazales"), by.get("botas")

    s_list = list(semillas_list) if semillas_list is not None else default_sheet_seeds()
    tiles = []
    for sd in s_list:
        cfg_c = variant_chest(sd)
        cfg_l = variant_legs(sd)
        pg.reset_pose(rig)
        cl.set_keys([body], {})
        ch = chest(C, body, rig, skin, keys, cfg_c)
        finalize_piece("chest", ch, rig, skin, C, body, cfg=cfg_c, sit=False)
        lg = legs(C, body, rig, skin, keys, cfg_l)
        finalize_piece("legs", lg, rig, skin, C, body, cfg=cfg_l, sit=False)
        objs = [o for o in (bracers, boots, ch, lg) if o is not None]
        cl.set_keys([body] + objs, BODY[bkey])
        gu.poses()["abajo"](rig, 1.0)
        for o in wig.meshes:
            o.hide_render = False
        f_path = os.path.join(tiles_dir, "s%d_f.png" % sd)
        q_path = os.path.join(tiles_dir, "s%d_34.png" % sd)
        tag_name = _SHEET_TARGETS[sd][3] if sd in _SHEET_TARGETS else ("s%d" % sd)
        lbl_f = "s%d %s: %s%s %s" % (sd, tag_name, cfg_c["top"], " +homb" if cfg_c["pauldron"] else "", cfg_c["cape"])
        lbl_q = "%s%s%s" % (cfg_l["skirt"], " +fajin" if cfg_l["sash"] else "", " +col" if cfg_c["collar"] != "none" else "")
        ape.tile(rig, 0, lbl_f, f_path, 0.56 * H, 1.22 * H)
        ape.tile(rig, 30, lbl_q, q_path, 0.56 * H, 1.22 * H)
        tiles.append((f_path, lbl_f, q_path, lbl_q))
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

    rows = [
        [t[0], t[2]] + ([tiles[k + 1][0], tiles[k + 1][2]] if k + 1 < len(tiles) else [])
        for k, t in list(enumerate(tiles))[::2]
    ]
    out_path = os.path.join(SHEET_DIR, "arquera_rara_semillas%s.png" % suffix)
    pg.stitch(rows, out_path)
    print("semillas ->", out_path)
    return out_path


def shots(body, rig, obs, which=None, px=600, semillas=None, bust_sem=None):
    """Render QA tiles, base sheet `arquera_rara.png` (front, 3/4, back, sitting), & seed sheets (b35 + b100)."""
    import vestido_maga as vm
    os.makedirs(TILES, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)
    body.hide_render = False
    vm.hide_bra(body)
    pp.review_light()
    sc = bpy.context.scene
    sc.view_settings.exposure = -0.62
    sc.render.resolution_percentage = round(px / 420 * 100)
    P, H = gu.poses(), 1.70
    wig = ac._wear_hair(body, rig)
    by = {o.name.split("_")[2]: o for o in obs}

    def shot(name, pose, rz, pivot=0.56, ortho=1.22, keys="b35", only=None, hide=(), bare=False, label=""):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return None
        k = BODY[keys] if obs and obs[0].data.shape_keys else {}
        cl.set_keys([body] + obs, k)
        body.hide_render = bool(bare)
        for o in wig.meshes:
            o.hide_render = bool(bare) or "cabeza" in hide
        for n, o in by.items():
            o.hide_render = (only is not None and n not in only) or n in hide
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        for slot_k in ("piernas", "pecho"):
            if slot_k in by and by[slot_k].data.shape_keys and "Sentada" in by[slot_k].data.shape_keys.key_blocks:
                by[slot_k].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        path = os.path.join(TILES, name + ".png")
        ape.tile(rig, rz, label, path, pivot * H, ortho * H)
        return path

    p_front = shot("frente", "abajo", 0, label="frente")
    p_34 = shot("34", "abajo", 30, label="tres cuartos")
    p_back = shot("espalda", "abajo", 180, label="espalda")
    p_sit = shot("p_sentada", "sentada", 35, 0.46, 1.05, label="sentada")
    shot("p_correr", "correr", -45, 0.56, 1.25, label="corriendo")
    shot("p_guardia", "guardia", 30, 0.56, 1.22)
    shot("p_arriba", "arriba", 20, 0.60, 1.32)
    shot("busto_b100_full", "abajo", 25, 0.56, 1.22, keys="b100", label="busto 100")
    for b in ("b0", "b35", "b70", "b100"):
        shot("busto_%s_f" % b, "abajo", 0, 0.735, 0.46, keys=b)
        shot("busto_%s_q" % b, "abajo", 35, 0.735, 0.46, keys=b)
    for n in by:
        pv, oz = dict(pecho=(0.70, 0.52), brazales=(0.56, 0.40), piernas=(0.40, 0.62), botas=(0.20, 0.42))[n]
        for tag, rz in (("f", 20), ("e", 160)):
            shot("r_%s_%s" % (n, tag), "abajo", rz + 50 * (n == "brazales"), pv, oz, only=(n,), bare=True)

    if not which and all(x is not None for x in (p_front, p_34, p_back, p_sit)):
        base_sheet = os.path.join(SHEET_DIR, "arquera_rara.png")
        pg.stitch([[p_front, p_34], [p_back, p_sit]], base_sheet)
        print("hoja base ->", base_sheet)

    if bust_sem is not None:
        if not which or "semillas" in which or ("semillas_" + bust_sem) in which:
            variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig, bust_key=bust_sem)
    else:
        if not which or "semillas" in which:
            variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig, bust_key=None)
        if not which or "semillas_b100" in which:
            variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig, bust_key="b100")

    wig.remove()
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    """Measure skin pokes across body presets, bust 100 + Hips_Wide, and nipple coverage."""
    ac.measure(body, rig, skin, obs, C)
    ch = next((o for o in obs if "pecho" in o.name), None)
    if ch is None:
        return
    P = gu.poses()
    for pose in ("abajo", "sentada"):
        cl.set_keys([body] + obs, {"Bust_Max": 1.0, "Hips_Wide": 1.0})
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        if ch.data.shape_keys and "Sentada" in ch.data.shape_keys.key_blocks:
            ch.data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        bpy.context.view_layer.update()
        bad, worst = cl.inside(body, skin, ch)
        print("  b100+Hips_Wide %-8s pecho %d/%.1f" % (pose, bad, worst))
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


# ------------------------------------------------------------------ 2K Unity texture & FBX export

def export_maps():
    """Export 2K grey silk map (seda -> silk/cape/shorts/sash), silver-leaf embroidery (plata),
    green-patinated brass leaf scales (escamas), plus shared rank-kept ac maps."""
    tex = os.path.join(GAME, "texturas")
    os.makedirs(pp.MAPS, exist_ok=True)
    os.makedirs(tex, exist_ok=True)
    _MAT_CFG[0] = None
    M = mats()

    def put(src_maps, dst_name):
        for q, path in src_maps.items():
            shutil.copyfile(bpy.path.abspath(path), os.path.join(tex, "%s_%s.png" % (dst_name, q)))

    g_silk = dict(pp.unity_maps(PLAIN[SILK] + "_gris", dict(SILK_CFG, col=GREY)), nor=silk_weave_nor())
    for slot_i in (SILK, SILK2, CAPE, CAPE2, SHORTS, SASH):
        put(g_silk, PLAIN[slot_i])

    for slot_i in (PLATA, ESCAMAS, CORD, LEA, LEA2, HOJA):
        put(gr.maps_of(M[slot_i]), PLAIN[slot_i])

    for i, m in enumerate(M):
        print("MAPA %s: rep %s normal %s" % (
            PLAIN[i],
            [round(n.inputs["Scale"].default_value[0], 2) for n in m.node_tree.nodes if n.type == "MAPPING"],
            [round(n.inputs["Strength"].default_value, 2) for n in m.node_tree.nodes if n.type == "NORMAL_MAP"],
        ))


def _build_all(seed=0, keys_arg=None, dense=False):
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    cfg_c, cfg_l = variant_chest(seed), variant_legs(seed)
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = keys_arg if keys_arg is not None else [
        n for n in names
        if (n.startswith("Bust_") and not n.startswith(cj.NO_KEYS))
        or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")
    ]
    built = {
        "chest": chest(C, body, rig, skin, keys, cfg_c),
        "arms": arms(C, body, rig, skin, keys, cfg_c),
        "legs": legs(C, body, rig, skin, keys, cfg_l),
        "feet": feet(C, body, rig, skin, keys, cfg_l),
    }
    for s, ob in built.items():
        finalize_piece(s, ob, rig, skin, C, body, cfg=cfg_c if s == "chest" else cfg_l, dense=dense, sit=True)
    return built


def export(built=None, seed=0):
    """Export arquera_rara_pecho_s<k>_f.fbx and arquera_rara_piernas_s<k>_f.fbx (k = SHEET_SEEDS.index(seed)),
    and at k == 0 also arquera_rara_brazales_f.fbx, arquera_rara_botas_f.fbx, and 2K texture maps."""
    import gotica_casco as gc
    if isinstance(built, int):
        seed, built = built, None
    _check_seed(seed)
    assert seed in SHEET_SEEDS, "export requiere seed en %s (recibido %d)" % (SHEET_SEEDS, seed)
    k = SHEET_SEEDS.index(seed)
    slots = SLOTS if k == 0 else ("chest", "legs")
    os.makedirs(ape.OUT, exist_ok=True)
    os.makedirs(GAME, exist_ok=True)

    tmp = None
    if built is None and k == 0 and os.path.exists(KIT):
        src_blend = KIT
    else:
        if built is None:
            _build_all(seed)
        tmp = os.path.join(ape.OUT, "_tmp_export_arquera_rara_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp

    try:
        for s in slots:
            bpy.ops.wm.open_mainfile(filepath=src_blend)
            src_name = "arquera_rara_%s_f" % NAMES[s]
            name = ("arquera_rara_%s_s%d_f" % (NAMES[s], k)) if s in ("chest", "legs") else src_name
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
            names = [_plain_mat_name(m.name) for m in me.materials]
            assert len(set(names)) == len(names) and all(n.startswith("arquera_") for n in names), names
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
            tris = len(me.loop_triangles)
            nkeys = len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0
            print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (name, tris, len(me.vertices), nkeys, names))
            fbx = os.path.join(ape.OUT, name + ".fbx")
            gc.export(rig, [ob], fbx)
            ape.verify(fbx, [name])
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


# ------------------------------------------------------------------ driver

def main(args):
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 600)
    seed = next((int(a[5:]) for a in args if a.startswith("seed=")), 0)
    _check_seed(seed)
    semillas_arg = next((a[9:] for a in args if a.startswith("semillas=")), None)
    semillas = [int(x) for x in semillas_arg.split(",") if x] if semillas_arg else None
    bust_sem = next((a[9:] for a in args if a.startswith("bustosem=")), None)
    cl.RARITY = RARITY

    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return

    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["arquera_rara_%s_f" % NAMES[s]] for s in SLOTS]
        if "solomedir" in args:
            skin = bf.Skin(body)
            gu.gaps(body, rig, skin, obs)
            measure(body, rig, skin, obs, cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, which, px, semillas=semillas, bust_sem=bust_sem)
        return

    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    cfg_c, cfg_l = variant_chest(seed), variant_legs(seed)
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = False if "nokeys" in args else [
        n for n in names
        if (n.startswith("Bust_") and not n.startswith(cj.NO_KEYS))
        or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")
    ]
    print("SEMILLA %d (chest %d/%d %s | legs %d/%d %s)" % (
        seed, cfg_c["seed"], seeds("chest"), cfg_c, cfg_l["seed"], seeds("legs"), cfg_l
    ))

    only = [a for a in args if a in SLOTS] or SLOTS
    built = {}
    builders = {
        "chest": lambda: chest(C, body, rig, skin, keys, cfg_c),
        "arms": lambda: arms(C, body, rig, skin, keys, cfg_c),
        "legs": lambda: legs(C, body, rig, skin, keys, cfg_l),
        "feet": lambda: feet(C, body, rig, skin, keys, cfg_l),
    }
    for s in SLOTS:
        if s in only:
            built[s] = builders[s]()
            sys.stdout.flush()
    for s, ob in built.items():
        finalize_piece(
            s, ob, rig, skin, C, body,
            cfg=cfg_c if s == "chest" else cfg_l,
            dense=("denso" in args),
            sit=True,
        )

    obs = [built[s] for s in SLOTS if s in built]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO arquera_rara: %d triangulos" % tot)
    sys.stdout.flush()

    if len(only) == len(SLOTS) and seed == 0 and keys is not False:
        os.makedirs(ape.OUT, exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if "medir" in args:
        gu.gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px, semillas=semillas, bust_sem=bust_sem)
    if "export" in args and len(only) == len(SLOTS):
        export(built, seed)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
