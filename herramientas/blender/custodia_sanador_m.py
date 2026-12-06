"""Rare cloth set "de la Custodia" (Healer class) on the male body (humano_m, 1.80 m).

    blender --background --factory-startup --python custodia_sanador_m.py
    python custodia_sanador_m.py                     # pure-numpy self-check of seed tables & SHEET_SEEDS
    python custodia_sanador_m.py laminas             # re-stitch gallery PNGs from existing tiles
    blender --background --factory-startup --python custodia_sanador_m.py -- medir
    blender --background --factory-startup --python custodia_sanador_m.py -- semillas
    blender --background --factory-startup --python custodia_sanador_m.py -- detalle
    blender --background --factory-startup --python custodia_sanador_m.py -- seed N

Design & variants (matching docs/galeria/personajes/bocetos/sanador_raro.png base, seed 0):
  - Habit body & split skirt built directly on tela_base.py (tb.use_male + long_skirt +
    drape + skirt_weights + Dress keys, same machinery as tunica_maga.py's male tunic):
      * One continuous A-line skirt around both legs (no leg-tube jumpsuit).
      * Walking slits front & sides from mid-thigh (closed / sleeveless), side slits only
        from knee (short), or open front with wide gold revers over a fitted under-tunic (surcoat).
      * Visible tailored yoke seam across upper chest & back + twin back box pleats.
  - Surface trims & appliques anchored directly to the habit triangles via barycentric binding
    (<= 1.2 mm gap, following every pose and male creator shape key):
      * Standing mandarin collar with gold top trim, 3 mm gold collar cord, and 7 small flat
        gold flame appliques across the front upper chest.
      * Cream/white leather waist corselet with 4 mm gold top/bottom cords, 3 cm central gold
        flame emblem, and symmetric gold S-filigree.
  - Hanging sheets built over hang_map (skin + habit + corselet) and bound to seated thighs in
    Sentada via sit_drape_chest:
      * Front tabard (2K Seven Lamps circular sanctuary emblem + Ilmara leaf sprig) & back tabard.
      * Gold-edged liturgical stole from collar nape under corselet down to the knee.
      * Crossed liturgical sash (sash mode) and posed shoulder/half mantles.
      * Hip chains with brass lantern / censer (+X) and crimson prayer book (-X).
  - Fixed pieces:
      * White silk articulated gloves with dorsal pintucks, gold band, flame stud, 7 prayer beads.
      * White leather knee boots with brown welt/sole, gold toe cap, folded cuff, brass buckle,
        and sculpted gold knee cops with raised flame crest everywhere.

Outputs:
  - salida/Armaduras/custodia_m.blend
  - salida/Armaduras/custodia_{pecho,guantes,botas}_m.fbx (Raro, de la Custodia, Tela, Ligera)
  - salida/Armaduras/_tiles_custodia_m/
  - docs/galeria/personajes/sanador_custodia/custodia_m{,_detalle,_semillas}.png
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(DIR))
if DIR not in sys.path:
    sys.path.insert(0, DIR)

import numpy as np  # noqa: E402

try:
    import bmesh  # noqa: E402
    import bpy  # noqa: E402
    from mathutils import Matrix, Vector  # noqa: E402
    from mathutils.bvhtree import BVHTree  # noqa: E402
    from mathutils.kdtree import KDTree  # noqa: E402
    HAS_BLENDER = True
except ImportError:
    bmesh = bpy = Matrix = Vector = BVHTree = KDTree = None
    HAS_BLENDER = False

if HAS_BLENDER:
    import adornos  # noqa: E402
    import armadura_pesada as ap  # noqa: E402
    import armadura_peto_placas as pp  # noqa: E402
    import armadura_piernas as al  # noqa: E402
    import armadura_tela as at  # noqa: E402
    import banador_f as bf  # noqa: E402
    import cuero_ligero as cl  # noqa: E402
    import guerrero_oso as gu  # noqa: E402
    import personajes_galeria as pg  # noqa: E402
    import tela_base as tb  # noqa: E402
    import tunica_maga as tm  # noqa: E402
else:
    adornos = ap = pp = al = at = bf = cl = gu = pg = tb = tm = None


# ------------------------------------------------------------------ paths & kit metadata

SET_NAME = "de la Custodia"
SET_RARITY = "Raro"
SET_MATERIAL = "Tela"
SET_WEIGHT = "Ligera"

OUT_DIR = os.path.join(DIR, "salida", "Armaduras")
BLEND_PATH = os.path.join(OUT_DIR, "custodia_m.blend")
TILES_DIR = os.path.join(OUT_DIR, "_tiles_custodia_m")
MAPS_DIR = os.path.join(OUT_DIR, "texturas")
TEX_DIR = os.path.join(DIR, "descargas", "polyhaven")
GAL_DIR = os.path.join(ROOT, "docs", "galeria", "personajes", "sanador_custodia")

SHEET_MAIN = os.path.join(GAL_DIR, "custodia_m.png")
SHEET_DETAIL = os.path.join(GAL_DIR, "custodia_m_detalle.png")
SHEET_SEEDS_PATH = os.path.join(GAL_DIR, "custodia_m_semillas.png")

PIECE_CHEST = "custodia_pecho_m"
PIECE_GLOVES = "custodia_guantes_m"
PIECE_BOOTS = "custodia_botas_m"
ALL_PIECES = (PIECE_CHEST, PIECE_GLOVES, PIECE_BOOTS)

SHEET_HAIR_MALE = "despeinado"
HAIR_FBX_MALE = os.path.join(DIR, "salida", "Personajes", "pelo_%s_m.fbx" % SHEET_HAIR_MALE)
HAIR_TINT_RGB = (0.55, 0.36, 0.22)


# ------------------------------------------------------------------ seed axes, constraints & SHEET_SEEDS

COATS = ("closed", "surcoat", "sleeveless", "short")
SLEEVES = ("fitted", "bell", "rolled", "armlets")
MANTLES = ("none", "shoulder_cape", "half_cape")
STOLE_TABARDS = ("both", "stole_only", "tabard_only", "sash")
HANGS = ("lantern", "censer", "book_only")
ACCENTS = ("white_gold", "sky", "sage", "wine")

COAT_VALID_SLEEVES = {
    "closed": ("fitted", "bell"),
    "surcoat": ("fitted", "bell", "rolled"),
    "short": ("fitted", "bell", "rolled"),
    "sleeveless": ("armlets",),
}

BASE_CFG = ("closed", "fitted", "none", "both", "lantern", "white_gold")
SEED_SHUFFLE = 20261206


def _combos_chest():
    """Return all valid distinct male Custodia chest combinations, seed 0 = BASE_CFG first."""
    rest = []
    for coat in COATS:
        for slv in COAT_VALID_SLEEVES[coat]:
            for mantle in MANTLES:
                for st in STOLE_TABARDS:
                    for hang in HANGS:
                        for accent in ACCENTS:
                            cfg = (coat, slv, mantle, st, hang, accent)
                            if cfg != BASE_CFG:
                                rest.append(cfg)
    rng = random.Random(SEED_SHUFFLE)
    rng.shuffle(rest)
    return [BASE_CFG] + rest


CHEST_TABLE = _combos_chest()


def variant_for_seed(seed):
    """Map an integer seed cleanly into CHEST_TABLE and return a readable dictionary."""
    idx = int(seed) % len(CHEST_TABLE)
    coat, slv, mantle, st, hang, accent = CHEST_TABLE[idx]
    return {
        "seed": idx,
        "coat": coat,
        "sleeves": slv,
        "mantle": mantle,
        "stole_tabard": st,
        "hang": hang,
        "accent": accent,
    }


SHEET_TARGETS = [
    (BASE_CFG, "Base: hábito cerrado, puños oro, estola, linterna"),
    (("surcoat", "bell", "none", "tabard_only", "censer", "sky"),
     "Sobrevesta celeste, mangas campana, tabardo e incensario"),
    (("sleeveless", "armlets", "half_cape", "stole_only", "book_only", "sage"),
     "Sin mangas salvia, media capa izq., brazales y estola"),
    (("short", "rolled", "shoulder_cape", "sash", "lantern", "wine"),
     "Hábito corto vino, mangas remangadas, esclavina y banda"),
    (("closed", "bell", "shoulder_cape", "sash", "censer", "sky"),
     "Cerrado celeste, campana, esclavina, banda e incensario"),
    (("surcoat", "rolled", "half_cape", "both", "book_only", "wine"),
     "Sobrevesta vino, remangada, media capa izq. y estola"),
    (("short", "fitted", "none", "tabard_only", "censer", "sage"),
     "Hábito corto salvia, puños oro, tabardo e incensario"),
    (("sleeveless", "armlets", "shoulder_cape", "both", "lantern", "white_gold"),
     "Sin mangas blanco y oro, esclavina, brazales y linterna"),
]


def _find_sheet_seeds(table):
    """Find SHEET_SEEDS by searching the real seed table; seed 0 strictly first."""
    index_by_cfg = {cfg: i for i, cfg in enumerate(table)}
    found = []
    for cfg, label in SHEET_TARGETS:
        if cfg not in index_by_cfg:
            raise ValueError("Target config %s missing from CHEST_TABLE" % (cfg,))
        found.append((index_by_cfg[cfg], cfg, label))
    if found[0][0] != 0:
        raise AssertionError("First sheet seed must be 0, got %d" % found[0][0])
    return found


SHEET_SEEDS = _find_sheet_seeds(CHEST_TABLE)


# ------------------------------------------------------------------ humano_m proportions & tela_base tuning

HUMAN_M_H = 1.80
TORSO_AX = (0.0, 0.04)              # matches pp.AXIS / tela_base axis (body faces -Y, +X = left)
NECK_Z = 1.495
KNEE_Z = 0.580
WAIST_Z = 1.035

# tela_base habit parameters (on top of tb.ST + tunica_maga.MALE)
HABIT_EASE = 0.0040
HABIT_LOOSE = 0.0075                # tailored male chest without boxy waist bulge
HABIT_CENIDO = 0.16                 # gentle taper from chest down to waist sash belt
HABIT_FOLDS = 0.0005
HABIT_FLARE = 0.078
HABIT_GORES = 6
HABIT_GORE_AMP = 0.018
HABIT_SKIRT_COLS = 72
HABIT_SKIRT_DZ = 0.020
HABIT_BACK_WELD = 0.050
HABIT_SKIRT_FOLLOW = (0.96, 0.90)   # tela_base skirt follow with tighter front/back slit center
HABIT_SKIRT_CENTRE = 0.14

SEED_SUBDIV = 1                     # cheaper internal subdivision for 8-seed preview sheet (< 30 min full run)
SEED_SKIRT_SUBDIV = 0
SEED_SKIRT_COLS = 44
SEED_SKIRT_DZ = 0.028
SEED_SIM_FRAMES = 24
SEED_SIM_QUALITY = 5

HABIT_HEM_LONG_Z = 0.165            # drapes down ~3 cm to ~0.135 over ankle boots
HABIT_HEM_SHORT_Z = 0.515           # drapes down ~2.5 cm to ~0.490 at knee (revealing knee cops)
HABIT_SLIT_LONG_Z = 0.780           # front & side walking slits from mid-thigh
HABIT_SLIT_SHORT_Z = 0.730          # side walking slits on short knee-length habit

# Under-tunic & surcoat opening
UNDER_TUNIC_Z = 0.640
UNDER_TUNIC_EASE = 0.0032
UNDER_TUNIC_LOOSE = 0.0055
SURCOAT_EASE = 0.0075
SURCOAT_LOOSE = 0.0145
SURCOAT_CLEAR_UNDER = 0.0028
SURCOAT_OPEN_W0 = 0.044
SURCOAT_OPEN_SPREAD = 0.064
REVERS_W = 0.048
REVERS_TOP_Z = 1.495
REVERS_BOT_Z = 1.071
REVERS_ROWS = 28
REVERS_COLS = 6
REVERS_PROUD = 0.0014
REVERS_EDGE_SINK = -0.0002
REVERS_INBOARD_PAD = 0.0030

# Sleeve configurations for tela_base
SLEEVE_FITTED_CUT = 0.195           # m past LowerArm head -> just above wrist band & prayer beads
SLEEVE_FITTED_OFF = 0.0070
SLEEVE_FITTED_CUFF_X = 0.535        # start of wide gold wrist cuff (Hand head = 0.640)
SLEEVE_FITTED_CUFF_LIFT = 0.0012
SLEEVE_BELL_CFG = dict(
    cut=0.03,
    length=0.31,
    r_out=0.088,
    r_in=0.025,
    outer=1.0,
    shape=1.4,
    rows=16,
    free=0.15,
)
SLEEVE_BELL_TRIM_FR = 0.84          # outer gold edge band starts at 84% of bell length
SLEEVE_BELL_LINE_FR = 0.14          # inner gold lining starts at 14% of bell length
SLEEVE_BELL_LINE_IN_MIN = 0.0012    # min inward offset at inner edge of gold lining (no z-fighting)
SLEEVE_BELL_THICK = 0.0022
SLEEVE_BELL_X_MIN = 0.380           # T-pose |x| threshold isolating bell sleeve polygons from collar
SLEEVE_ROLLED_CUT = 0.045           # m past LowerArm head (just below elbow)
SLEEVE_ROLLED_R = 0.0050
BANDAGE_S0 = 0.600
BANDAGE_S1 = 0.860                  # ends cleanly before glove cuff (0.870)
BANDAGE_TURNS = 5
BANDAGE_W = 0.011
BANDAGE_EASE = 0.0024
ARMLET_S0 = 0.250                   # mid-upper arm gold armlet (0.50 = elbow)
ARMLET_S1 = 0.340
ARMLET_EASE = 0.0035
ARMLET_THICK = 0.0024
BRACER_S0 = 0.585                   # forearm bracer strictly below elbow (0.50) and before glove cuff (0.870)
BRACER_S1 = 0.865
BRACER_EASE = 0.0038
BRACER_THICK = 0.0024

# Tailored yoke seam & twin back box pleats
YOKE_Z_FRONT = 1.388
YOKE_Z_BACK = 1.384
YOKE_RIBBON_W = 0.0075
YOKE_RIBBON_H = 0.0012
YOKE_RIBBON_SINK = -0.0002
YOKE_TUCK_DEPTH = 0.0012
PLEAT_THETA_OFF = 0.23
PLEAT_HALF_RAD = 0.075
PLEAT_WALL_RAD = 0.028
PLEAT_DEPTH = 0.0085

# Mandarin collar, gold collar cord & 7 small flame appliques
COLLAR_FIND_Z_MIN = 1.430
COLLAR_BASE_Z = 1.480
COLLAR_TOP_Z = 1.546
COLLAR_NAPE_LIFT = 0.006
COLLAR_FRONT_DIP = 0.005
COLLAR_RINGS = 4
COLLAR_EASE = 0.0068
COLLAR_CORD_R = 0.0017
COLLAR_CORD_OFF = 0.0012            # center 1.2 mm proud -> max gap <= 1.5 mm, clears neck skin cleanly
COLLAR_CORD_Z_OFF = 0.0015
COLLAR_FLAME_H = 0.019
COLLAR_FLAME_W = 0.012
COLLAR_FLAME_CTR_H = 0.025
COLLAR_FLAME_CTR_W = 0.016
COLLAR_FLAME_BACK_SINK = -0.0002
COLLAR_FLAME_RIM_H = 0.0007
COLLAR_FLAME_THICK = 0.0015
COLLAR_FLAME_DOME = 0.0004
COLLAR_FLAME_XS = (0.0, -0.027, 0.027, -0.054, 0.054, -0.081, 0.081)
COLLAR_FLAME_Z_DROP = 0.024         # m below front collar base cord

# Fitted wide white-and-gold waist sash belt (strictly above UpperLeg z=0.983) & hip hangings
CORSET_Z0 = 1.005
CORSET_Z1 = 1.090
CORSET_DIP_Z = 0.005
CORSET_EASE = 0.0024                # fitted sash belt sewn flush on habit waist (< 2.5 mm proud)
CORSET_TRIM_ROWS = 2                # top & bottom gold trim border rows on the belt
CORSET_CORD_R = 0.0016
CORSET_CORD_OFF = 0.0010
CORSET_FLAME_H = 0.032
CORSET_FLAME_W = 0.020
FILIGREE_HW = 0.0014
FILIGREE_H = 0.0011

# Hang map & hanging sheets (tabards, stole, crossed sash, mantles)
HANG_TOP_Z = 1.045
HANG_BOT_Z = 0.140
HANG_DZ = 0.010
HANG_NT = 144
HANG_CLOSE = 0.06                   # m/m max closing rate downward
HANG_RAY_R = 0.45

STOLE_X = 0.098                     # clears front tabard and armhole cleanly down to knee
STOLE_X_NECK = 0.080
STOLE_W = 0.042
STOLE_BOT_Z = 0.495
STOLE_EASE_CHEST = 0.0040
STOLE_THICK = 0.0024
STOLE_BORDER_FR = 0.20              # outer gold edge band share on each side of stole

TABARD_TOP_Z = 1.025                # tucks cleanly under fitted sash belt (1.005..1.090)
TABARD_FRONT_BOT_LONG = 0.355
TABARD_FRONT_BOT_SHORT = 0.445
TABARD_FRONT_W = 0.160
TABARD_FRONT_H_REF = 0.640
TABARD_NU = 17
TABARD_BACK_BOT = 0.545
TABARD_BACK_W = 0.172
TABARD_TIP_DROP = 0.048
TABARD_EASE_TOP = 0.0010            # strictly < CORSET_EASE (0.0024) so top tucks cleanly inside belt
TABARD_EASE_BOT = 0.0150
TABARD_THICK = 0.0025

SASH_W = 0.066
SASH_EASE = 0.0038
SASH_TAIL_BOT = 0.560
SASH_TAIL_TH = -1.04

CAPE_SHOULDER_BOT = 1.245
CAPE_HALF_BOT = 0.940
CAPE_EASE = 0.012
CAPE_THICK = 0.0026

HANG_BOOK_TH = -1.18                # outer-front right hip (-X), clear of thigh flexion & lowered arm
HANG_LAMP_TH = 1.18                 # outer-front left hip (+X)
HANG_BOOK_Z = 0.905
HANG_LAMP_Z = 0.892
HANG_CENSER_Z = 0.882
HANG_BOOK_CLEAR = 0.006
HANG_LAMP_CLEAR = 0.007
HANG_ATTACH_DZ = 0.008              # stud sewn directly onto bottom belt rim (CORSET_Z0 + 0.008)
BOOK_SIZE = (0.028, 0.086, 0.116)

# Fixed pieces: gloves & boots
GLOVE_WRIST_S = 0.920               # near wrist joint (Hand = 1.0, LowerArm = 0.5)
GLOVE_CUFF_S = 0.870                # flared cuff starts cleanly past fitted sleeve cuff (0.878)
GLOVE_BAND_S0 = 0.925
GLOVE_BAND_S1 = 0.955
GLOVE_BEADS_S = 0.915
GLOVE_EASE = 0.0022
GLOVE_BEADS_N = 7
GLOVE_BEAD_R = 0.0038

BOOT_TOP_Z = 0.485                  # meets bottom of knee cop cleanly
BOOT_CUFF_Z = 0.432
BOOT_SHAFT_Z0 = 0.185               # overlaps lasted boot top (0.225) cleanly
BOOT_LAST_TOP = 0.225
BOOT_LAST_PIVOT_DY = -0.052
BOOT_LAST_PIVOT_DZ = 0.022
BOOT_LAST_EASE = 0.0048   # m: leather off the foot skin (guerrero_oso LAST)
BOOT_SOLE_H = 0.017
BOOT_SOLE_BOT_Z = -0.014
BOOT_HEEL_DROP = -0.004
BOOT_ARCH_Z = -0.009
BOOT_WELT_OUT = 0.0028
BOOT_HEEL_Y = 0.035
BOOT_BUCKLE_W = 0.016
BOOT_BUCKLE_H = 0.020
BOOT_BUCKLE_OUT = 0.0025
BOOT_BUCKLE_IN = 0.0005
EASE_BOOT = 0.0054
BOOT_CUFF_EASE = 0.0098
KNEE_COP_Z0 = 0.475
KNEE_COP_Z1 = 0.570                 # strictly below KNEE_Z (0.580) so 100% LowerLeg never pokes thigh in Sentado
KNEE_COP_EASE = 0.0054
KNEE_COP_DOME = 0.0075

# Seated drape & measurements
SIT_LAP_CLEAR = 0.0085
SIT_TABARD_CLEAR = 0.0110
SIT_STOLE_CLEAR = 0.0135
SIT_THIGH_X = 0.085
SIT_THIGH_BRIDGE = 0.010
SIT_LAP_NX = 15
SIT_LAP_NY = 44
SIT_LAP_X_SPAN = 0.160
SIT_KNEE_R = 0.028
SIT_KNEE_HANG_CLEAR = 0.020
SIT_KNEE_MAX_FWD = 0.028
SIT_SEAT_CLEAR = 0.012
SIT_HANG_CLEAR = 0.010
SIT_BOOK_CLEAR = 0.012

MAX_PEN_MM = 1.5
SEWN_MAX_GAP_MM = 3.0
RIM_RADIUS = 0.0018
REVIEW_EXPOSURE = -0.62


# ------------------------------------------------------------------ material slots & palettes (sRGB)

M_LINEN = 0
M_SILK = 1
M_ACCENT = 2
M_ACCENT_DARK = 3
M_GOLD = 4
M_GOLD_TRIM = 5
M_WHITE_LEA = 6
M_SOLE_LEA = 7
M_BRASS = 8
M_GLASS = 9
M_BOOK_COV = 10
M_PAGES = 11
M_GLOVE_SILK = 12
M_TABARD_EMB = 13
M_BANDAGE = 14
M_GOLD_DARK = 15

MAT_SUFFIXES = (
    "lino", "seda", "acento", "acento_osc", "oro", "oro_borde",
    "cuero_blanco", "cuero_suela", "laton", "vidrio", "libro", "paginas",
    "seda_guante", "tabardo_emblema", "venda", "oro_oscuro",
)

TEX_LINEN = "rough_linen"
TEX_SILK = "crepe_satin"
TEX_LEATHER = "brown_leather"
TEX_METAL = "blue_metal_plate"
TEX_HDRI = "cobblestone_parish_road_1k.hdr"

LINEN_REP = 9.0
LINEN_NOR = 1.1
LINEN_MIX = 0.28
LINEN_GRAIN = 2.4
LINEN_ROUGH = (0.55, 0.86)
LINEN_SHEEN = 0.32
GOLD_CLOTH_REP = 5.5
GOLD_CLOTH_NOR = 1.8
GOLD_CLOTH_MIX = 0.45
GOLD_CLOTH_GRAIN = 3.5
GOLD_CLOTH_ROUGH = (0.38, 0.68)
GOLD_CLOTH_SHEEN = 0.35
WHITE_LEA_REP = 6.0
WHITE_LEA_NOR = 0.65
WHITE_LEA_MIX = 0.20
WHITE_LEA_GRAIN = 2.4
WHITE_LEA_ROUGH = (0.46, 0.74)
GLOVE_SILK_REP = 14.0
GLOVE_SILK_NOR = 1.15
GLOVE_SILK_MIX = 0.32
GLOVE_SILK_GRAIN = 2.0
GLOVE_SILK_ROUGH = (0.54, 0.78)
GLOVE_SILK_SHEEN = 0.50
GLOVE_SPECULAR = 0.24

ACCENT_PALETTES = {
    "white_gold": {
        "accent": (0.95, 0.94, 0.91),     # second luminous liturgical white, distinct from habit bone-white linen
        "accent_dark": (0.78, 0.69, 0.42),
        "book": (0.48, 0.18, 0.18),
        "leaf": (0.36, 0.52, 0.26),       # crisp sage healing herb sprig on white tabard
    },
    "sky": {
        "accent": (0.561, 0.659, 0.784),   # #8fa8c8
        "accent_dark": (0.34, 0.44, 0.58),
        "book": (0.20, 0.28, 0.42),
        "leaf": (0.94, 0.91, 0.84),        # ivory sprig for contrast
    },
    "sage": {
        "accent": (0.561, 0.682, 0.494),   # #8fae7e
        "accent_dark": (0.36, 0.48, 0.31),
        "book": (0.24, 0.33, 0.21),
        "leaf": (0.94, 0.91, 0.84),
    },
    "wine": {
        "accent": (0.478, 0.184, 0.227),   # #7a2f3a
        "accent_dark": (0.31, 0.10, 0.14),
        "book": (0.36, 0.11, 0.15),
        "leaf": (0.94, 0.91, 0.84),
    },
}

BASE_COLORS = {
    "linen": (0.86, 0.83, 0.76),           # matches woman's custodia PAL["linen"] exactly
    "silk": (0.90, 0.87, 0.80),
    "gold": (0.82, 0.65, 0.28),
    "gold_trim": (0.80, 0.64, 0.28),
    "gold_dark": (0.58, 0.42, 0.15),
    "white_lea": (0.85, 0.82, 0.76),
    "sole_lea": (0.30, 0.22, 0.17),
    "brass": (0.72, 0.54, 0.24),
    "glass": (0.96, 0.82, 0.46),
    "pages": (0.82, 0.77, 0.65),
    "glove_silk": (0.90, 0.88, 0.83),
    "bandage": (0.85, 0.82, 0.76),
    "civil_trousers": (0.11, 0.16, 0.28),  # deep navy trousers visible only in skirt walking slits
}

# Part IDs recorded on vertex attribute `parte` for per-part PEN/GAP checks
PART_NAMES = (
    "none",
    "habit",
    "under_tunic",
    "collar",
    "collar_cord",
    "collar_flame",
    "yoke_seam",
    "revers",
    "corselet",
    "corselet_cord",
    "corselet_flame",
    "corselet_filigree",
    "stole_upper",
    "stole_tail",
    "tabard_front",
    "tabard_back",
    "sash",
    "mantle",
    "cape_brooch",
    "cuff",
    "bell_lining",
    "armlet",
    "bracer",
    "bandages",
    "book",
    "book_chain",
    "lamp",
    "lamp_chain",
    "glove",
    "glove_band",
    "glove_flame",
    "prayer_beads",
    "boot_upper",
    "boot_sole",
    "boot_toe_cap",
    "knee_cop",
    "knee_flame",
)
PART_ID = {n: i for i, n in enumerate(PART_NAMES)}


# ------------------------------------------------------------------ color & math helpers

def _srgb_to_lin(c):
    """Convert scalar or array from sRGB (0..1) to linear (0..1) once."""
    arr = np.asarray(c, dtype=np.float64)
    out = np.where(arr <= 0.04045, arr / 12.92, ((arr + 0.055) / 1.055) ** 2.4)
    return float(out) if np.isscalar(c) else out


def _lin_to_srgb(c):
    """Convert scalar or array from linear (0..1) to sRGB (0..1) once."""
    arr = np.clip(np.asarray(c, dtype=np.float64), 0.0, 1.0)
    out = np.where(arr <= 0.0031308, arr * 12.92, 1.055 * (arr ** (1.0 / 2.4)) - 0.055)
    return float(out) if np.isscalar(c) else out


def _sst(edge0, edge1, x):
    t = np.clip((x - edge0) / max(edge1 - edge0, 1e-9), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def _lerp(a, b, t):
    return a + (b - a) * t


def _norm_rows(v):
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-12)


def _wrap_angle(theta):
    return (theta + math.pi) % (2.0 * math.pi) - math.pi


def _per_vertex_normals(V, tris):
    """Compute smooth unit per-vertex normals of shape (len(V), 3)."""
    N = np.zeros_like(V, dtype=np.float64)
    if len(tris) == 0:
        return N
    p0 = V[tris[:, 0]]
    p1 = V[tris[:, 1]]
    p2 = V[tris[:, 2]]
    fn = np.cross(p1 - p0, p2 - p0)
    np.add.at(N, tris[:, 0], fn)
    np.add.at(N, tris[:, 1], fn)
    np.add.at(N, tris[:, 2], fn)
    return _norm_rows(N)


def _triangulate_faces(faces_with_mats):
    """Split quad/tri `(vert_tuple, mat_id)` pairs into tri indices and material array."""
    tris = []
    mats = []
    for f, m in faces_with_mats:
        if len(f) == 3:
            tris.append(f)
            mats.append(m)
        elif len(f) == 4:
            tris.append((f[0], f[1], f[2]))
            tris.append((f[0], f[2], f[3]))
            mats.append(m)
            mats.append(m)
    return np.asarray(tris, dtype=np.int32), np.asarray(mats, dtype=np.int32)


def _ensure_outward(V, faces_with_mats, center_fn):
    """Flip face winding when face normal points toward `center_fn(face_center)`."""
    out = []
    for f, m in faces_with_mats:
        pts = V[list(f)]
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        c = pts.mean(axis=0)
        ref = center_fn(c)
        if np.dot(n, c - ref) < 0.0:
            out.append((tuple(reversed(f)), m))
        else:
            out.append((f, m))
    return out


# ------------------------------------------------------------------ 2K Seven Lamps + leaf sprig baker

TABARD_RES_W = 1024
TABARD_RES_H = 2048


def _write_png_rgba(path, rgba_u8):
    """Write an (H, W, 4) uint8 array as RGBA PNG using zlib (pure stdlib + numpy)."""
    import struct
    import zlib
    h, w, _ = rgba_u8.shape

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    raw = b"".join(b"\x00" + rgba_u8[y].tobytes() for y in range(h))
    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as fp:
        fp.write(png)


def _bake_tabard_maps(accent_name):
    """Bake 2K-aspect tabard canvas PNGs (`_base`, `_ms`, `_nor`) for the Seven Lamps + leaf sprig."""
    os.makedirs(MAPS_DIR, exist_ok=True)
    stem = "custodia_m_%s_tabardo_emblema" % accent_name
    p_base = os.path.join(MAPS_DIR, stem + "_base.png")
    p_ms = os.path.join(MAPS_DIR, stem + "_ms.png")
    p_nor = os.path.join(MAPS_DIR, stem + "_nor.png")

    h, w = TABARD_RES_H, TABARD_RES_W
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    u = xx / (w - 1.0)
    v = 1.0 - yy / (h - 1.0)

    pal = ACCENT_PALETTES[accent_name]
    bg_lin = _srgb_to_lin(pal["accent"])
    edge_dark_lin = _srgb_to_lin(pal["accent_dark"])
    gold_lin = _srgb_to_lin(BASE_COLORS["gold_trim"])
    gold_bright_lin = _srgb_to_lin((0.94, 0.80, 0.42))
    gold_out_lin = _srgb_to_lin(BASE_COLORS["gold_dark"])
    leaf_lin = _srgb_to_lin(pal["leaf"])

    weave = 0.014 * (np.sin(xx * 0.90) * 0.5 + np.sin(yy * 0.90) * 0.5)
    col = np.broadcast_to(bg_lin, (h, w, 3)).copy() + weave[..., None]
    height = np.zeros((h, w), dtype=np.float64)
    metal = np.zeros((h, w), dtype=np.float64)
    smooth = np.full((h, w), 0.24, dtype=np.float64)

    border_outer = (u < 0.055) | (u > 0.945) | (v > 0.978) | (v < 0.032)
    pinstripe = (
        ((np.abs(u - 0.110) < 0.015) | (np.abs(u - 0.890) < 0.015) | (np.abs(v - 0.064) < 0.008))
        & (u > 0.095) & (u < 0.905) & (v > 0.054) & (v < 0.960)
    )

    def paint_gold(mask, h_val=0.80, met=0.65, sm=0.62, bright=False):
        col[mask] = gold_bright_lin if bright else gold_lin
        height[mask] = np.maximum(height[mask], h_val)
        metal[mask] = met
        smooth[mask] = sm

    paint_gold(border_outer, 0.70, 0.60, 0.58)
    paint_gold(pinstripe, 0.66, 0.60, 0.58)

    panel_ring = (np.abs(u - 0.145) < 0.008) | (np.abs(u - 0.855) < 0.008)
    panel_ring &= (v > 0.085) & (v < 0.94)
    col[panel_ring] = edge_dark_lin

    # True circular Seven Lamps sanctuary emblem in upper-middle (u=0.50, v=0.68), matching custodia.png
    phys_aspect = TABARD_FRONT_H_REF / TABARD_FRONT_W
    du = u - 0.50
    dv = (v - 0.68) * phys_aspect
    r_hub = np.hypot(du, dv)
    outer_ring = np.abs(r_hub - 0.265) < 0.022
    inner_ring = np.abs(r_hub - 0.295) < 0.010
    medallion_bg = r_hub < 0.265
    if accent_name == "white_gold":
        col[medallion_bg] = _srgb_to_lin((0.91, 0.88, 0.80))
    col[inner_ring] = gold_out_lin
    height[inner_ring] = np.maximum(height[inner_ring], 0.68)
    paint_gold(outer_ring, 0.88, 0.75, 0.66)

    def draw_flame(cx, cy, fh, fw, ang=0.0):
        ca, sa = math.cos(ang), math.sin(ang)
        lx = (du - cx) * ca + (dv - cy) * sa
        ly = -(du - cx) * sa + (dv - cy) * ca
        fx = lx / max(fw, 1e-5)
        fy = ly / max(fh, 1e-5)
        w_env = np.clip(1.0 - 0.56 * fy, 0.04, 1.35) * np.sqrt(np.clip(1.0 - fy * fy, 0.0, 1.0))
        fl = (fy > -0.95) & (fy < 0.98) & (np.abs(fx) < 0.66 * w_env)
        fl_c = (fy > -0.52) & (fy < 0.52) & (np.abs(fx) < 0.30 * w_env)
        fl_r = (fy > -1.05) & (fy < 1.06) & (np.abs(fx) < 0.84 * w_env) & ~fl
        col[fl_r] = gold_out_lin
        paint_gold(fl, 0.92, 0.82, 0.72)
        paint_gold(fl_c, 1.0, 0.90, 0.80, bright=True)

    # Central tall flame + 7 smaller radial flames around the circle
    draw_flame(0.0, 0.0, 0.120, 0.062, 0.0)
    for idx in range(7):
        ang = idx * 2.0 * math.pi / 7.0
        draw_flame(-0.180 * math.sin(ang), 0.180 * math.cos(ang), 0.058, 0.032, ang)

    # Ilmara healing leaf sprig near bottom tip (u=0.50, v=0.22)
    su = u - 0.50
    sv = (v - 0.22) * phys_aspect
    stem_curve = su - 0.020 * np.sin(sv * 14.0)
    sprig_stem = (np.abs(stem_curve) < 0.012) & (sv > -0.22) & (sv < 0.25)
    col[sprig_stem] = leaf_lin
    height[sprig_stem] = np.maximum(height[sprig_stem], 0.58)

    for k in range(5):
        sy = -0.14 + 0.080 * k
        for side in (-1.0, 1.0):
            ang = side * 0.62
            ca, sa = math.cos(ang), math.sin(ang)
            lu = (su - side * 0.058) * ca + (sv - sy - 0.022) * sa
            lv = -(su - side * 0.058) * sa + (sv - sy - 0.022) * ca
            leaf = ((lu / 0.056) ** 2 + (lv / 0.024) ** 2) <= 1.0
            col[leaf] = leaf_lin
            height[leaf] = np.maximum(height[leaf], 0.56)

    srgb_rgb = (_lin_to_srgb(col) * 255.0 + 0.5).astype(np.uint8)
    alpha = np.full((h, w, 1), 255, dtype=np.uint8)
    _write_png_rgba(p_base, np.concatenate([srgb_rgb, alpha], axis=2))

    ms_rgba = np.zeros((h, w, 4), dtype=np.uint8)
    m_u8 = np.clip(metal * 255.0 + 0.5, 0, 255).astype(np.uint8)
    ms_rgba[..., 0] = m_u8
    ms_rgba[..., 1] = m_u8
    ms_rgba[..., 2] = m_u8
    ms_rgba[..., 3] = np.clip(smooth * 255.0 + 0.5, 0, 255).astype(np.uint8)
    _write_png_rgba(p_ms, ms_rgba)

    gx = np.gradient(height, axis=1) * 2.2
    gy = -np.gradient(height, axis=0) * 2.2
    nx, ny = -gx, -gy
    nz = np.ones_like(nx)
    nlen = np.sqrt(nx * nx + ny * ny + nz * nz)
    nor_rgba = np.zeros((h, w, 4), dtype=np.uint8)
    nor_rgba[..., 0] = np.clip((nx / nlen * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    nor_rgba[..., 1] = np.clip((ny / nlen * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    nor_rgba[..., 2] = np.clip((nz / nlen * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    nor_rgba[..., 3] = 255
    _write_png_rgba(p_nor, nor_rgba)
    return p_base, p_ms, p_nor


# ------------------------------------------------------------------ Blender materials

def _make_baked_image_mat(mat_name, p_base, p_ms, p_nor):
    """Build Principled BSDF material from custom baked 2K base/ms/normal textures."""
    mat = bpy.data.materials.new(mat_name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs["Surface"])

    def load_img(path, colorspace):
        img = bpy.data.images.load(path, check_existing=True)
        img.colorspace_settings.name = colorspace
        img.alpha_mode = "CHANNEL_PACKED"
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        return tex

    t_col = load_img(p_base, "sRGB")
    t_ms = load_img(p_ms, "Non-Color")
    t_nor = load_img(p_nor, "Non-Color")
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nmap.inputs["Strength"].default_value = 1.35
    bsdf.inputs["Sheen Weight"].default_value = 0.25

    nt.links.new(t_col.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(t_ms.outputs["Color"], bsdf.inputs["Metallic"])
    nt.links.new(t_ms.outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs["Value"], bsdf.inputs["Roughness"])
    nt.links.new(t_nor.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def build_materials(accent_name):
    """Create the 16 materials matching woman's custodia WHITE linen & rich gold via Poly Haven sets + grain."""
    pal = ACCENT_PALETTES[accent_name]
    specs = {
        M_LINEN: dict(col=BASE_COLORS["linen"], metal=0.0, rough=LINEN_ROUGH, grain=LINEN_GRAIN, src=TEX_LINEN,
                      alb=False, mix=LINEN_MIX, rep=LINEN_REP, nor=LINEN_NOR, emit=0.0, sheen=LINEN_SHEEN),
        M_SILK: dict(col=BASE_COLORS["silk"], metal=0.0, rough=(0.46, 0.78), grain=3.5, src=TEX_SILK,
                     alb=False, mix=0.40, rep=5.0, nor=1.8, emit=0.0, sheen=0.32),
        M_ACCENT: dict(col=pal["accent"], metal=0.0, rough=LINEN_ROUGH, grain=LINEN_GRAIN, src=TEX_LINEN,
                       alb=False, mix=LINEN_MIX, rep=LINEN_REP, nor=LINEN_NOR, emit=0.0, sheen=0.22),
        M_ACCENT_DARK: dict(col=pal["accent_dark"], metal=0.0, rough=LINEN_ROUGH, grain=LINEN_GRAIN, src=TEX_LINEN,
                            alb=False, mix=LINEN_MIX, rep=LINEN_REP, nor=LINEN_NOR, emit=0.0, sheen=0.22),
        M_GOLD: dict(col=BASE_COLORS["gold"], metal=0.92, rough=(0.22, 0.48), grain=3.0, src=TEX_METAL,
                     alb=False, mix=0.40, rep=4.0, nor=1.2, emit=0.16, sheen=0.0),
        M_GOLD_TRIM: dict(col=BASE_COLORS["gold_trim"], metal=0.0, rough=GOLD_CLOTH_ROUGH, grain=GOLD_CLOTH_GRAIN, src=TEX_LINEN,
                          alb=False, mix=GOLD_CLOTH_MIX, rep=GOLD_CLOTH_REP, nor=GOLD_CLOTH_NOR, emit=0.0, sheen=GOLD_CLOTH_SHEEN),
        M_WHITE_LEA: dict(col=BASE_COLORS["white_lea"], metal=0.0, rough=WHITE_LEA_ROUGH, grain=WHITE_LEA_GRAIN, src=TEX_LEATHER,
                          alb=False, mix=WHITE_LEA_MIX, rep=WHITE_LEA_REP, nor=WHITE_LEA_NOR, emit=0.0, sheen=0.0),
        M_SOLE_LEA: dict(col=BASE_COLORS["sole_lea"], metal=0.0, rough=(0.55, 0.82), grain=4.0, src=TEX_LEATHER,
                         alb=True, mix=0.55, rep=4.0, nor=1.2, emit=0.0, sheen=0.0),
        M_BRASS: dict(col=BASE_COLORS["brass"], metal=0.90, rough=(0.26, 0.56), grain=3.2, src=TEX_METAL,
                      alb=False, mix=0.42, rep=4.0, nor=1.3, emit=0.12, sheen=0.0),
        M_GLASS: dict(col=BASE_COLORS["glass"], metal=0.0, rough=(0.06, 0.24), grain=0.5, src=TEX_SILK,
                      alb=False, mix=0.05, rep=4.0, nor=0.05, emit=0.55, sheen=0.0),
        M_BOOK_COV: dict(col=pal["book"], metal=0.0, rough=(0.48, 0.72), grain=4.0, src=TEX_LEATHER,
                         alb=True, mix=0.35, rep=6.0, nor=1.8, emit=0.0, sheen=0.0),
        M_PAGES: dict(col=BASE_COLORS["pages"], metal=0.0, rough=(0.72, 0.96), grain=3.5, src=TEX_LINEN,
                      alb=False, mix=0.45, rep=8.0, nor=1.0, emit=0.0, sheen=0.0),
        M_GLOVE_SILK: dict(col=BASE_COLORS["glove_silk"], metal=0.0, rough=GLOVE_SILK_ROUGH, grain=GLOVE_SILK_GRAIN, src=TEX_SILK,
                           alb=False, mix=GLOVE_SILK_MIX, rep=GLOVE_SILK_REP, nor=GLOVE_SILK_NOR,
                           emit=0.0, sheen=GLOVE_SILK_SHEEN, spec=GLOVE_SPECULAR),
        M_BANDAGE: dict(col=BASE_COLORS["bandage"], metal=0.0, rough=LINEN_ROUGH, grain=LINEN_GRAIN, src=TEX_LINEN,
                        alb=False, mix=LINEN_MIX, rep=12.0, nor=LINEN_NOR, emit=0.0, sheen=0.25),
        M_GOLD_DARK: dict(col=BASE_COLORS["gold_dark"], metal=0.88, rough=(0.30, 0.50), grain=3.0, src=TEX_METAL,
                          alb=False, mix=0.36, rep=4.0, nor=1.0, emit=0.06, sheen=0.0),
    }

    mats = [None] * len(MAT_SUFFIXES)
    for idx, suffix in enumerate(MAT_SUFFIXES):
        mname = "custodia_m_%s_%s" % (accent_name, suffix)
        old = bpy.data.materials.get(mname)
        if old is not None:
            bpy.data.materials.remove(old)
        if idx == M_TABARD_EMB:
            p_base, p_ms, p_nor = _bake_tabard_maps(accent_name)
            mats[idx] = _make_baked_image_mat(mname, p_base, p_ms, p_nor)
            continue
        cfg = dict(specs[idx])
        spec_ior = cfg.pop("spec", None)
        sheen_val = cfg.pop("sheen", 0.0)
        mat = pp.pbr_mat(mname, cfg, sheen=sheen_val)
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        if spec_ior is not None:
            sinp = bsdf.inputs.get("Specular IOR Level") or bsdf.inputs.get("Specular")
            if sinp is not None:
                sinp.default_value = spec_ior
        if idx in (M_LINEN, M_SILK, M_ACCENT, M_ACCENT_DARK, M_BANDAGE, M_GLOVE_SILK, M_GOLD_TRIM):
            adornos.wrinkle(mat)
        mats[idx] = mat
    return mats


# ------------------------------------------------------------------ MeshPart & geometry helpers

class MeshPart:
    """Collector for procedural garment parts carrying UVs, freedom mask, skinning, and part tag."""

    def __init__(self, name, V, faces, uv=None, free=None, rigid=False,
                 weight_mode="torso", leg_bias=None, side=0, part_tag="none",
                 weights=None, key_deltas=None):
        self.name = name
        self.V = np.asarray(V, dtype=np.float64).reshape(-1, 3)
        self.faces = faces                     # list of (vert_tuple, mat_id)
        self.uv = np.asarray(uv, dtype=np.float64) if uv is not None else None
        self.free = np.asarray(free, dtype=np.float64) if free is not None else np.zeros(len(self.V))
        self.rigid = rigid
        self.weight_mode = weight_mode
        self.leg_bias = leg_bias
        self.side = side
        self.part_tag = part_tag
        self.weights = weights                 # optional explicit (N, G) weight matrix
        self.key_deltas = key_deltas           # optional dict key_name -> (N, 3) displacement


def _skin_region(skin, names):
    """Return boolean mask of skin vertices weighted (>0.35) onto any bone in `names`."""
    cols = [i for i, n in enumerate(skin.groups) if n in names]
    if not cols:
        return np.zeros(len(skin.P0), dtype=bool)
    return skin.Wb[:, cols].sum(axis=1) > 0.35


def _add_tube_ring_strip(pts, nrms, radii, mat, n_seg=10, closed_loop=False):
    """Build an outward-oriented tube strip along polyline `pts`."""
    m = len(pts)
    if m < 2:
        return np.zeros((0, 3)), [], np.zeros((0, 2))
    ang = np.linspace(0.0, 2.0 * math.pi, n_seg, endpoint=False)
    ca, sa = np.cos(ang), np.sin(ang)

    V = np.zeros((m, n_seg, 3), dtype=np.float64)
    UV = np.zeros((m, n_seg, 2), dtype=np.float64)
    arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))])
    for i in range(m):
        tang = pts[(i + 1) % m] - pts[i - 1] if closed_loop else pts[min(i + 1, m - 1)] - pts[max(i - 1, 0)]
        tang = tang / max(np.linalg.norm(tang), 1e-9)
        n = nrms[i] - tang * np.dot(nrms[i], tang)
        if np.linalg.norm(n) < 1e-6:
            up = np.array((0.0, 0.0, 1.0)) if abs(tang[2]) < 0.9 else np.array((1.0, 0.0, 0.0))
            n = np.cross(up, tang)
        n = n / max(np.linalg.norm(n), 1e-9)
        b = np.cross(tang, n)
        r = radii if np.isscalar(radii) else radii[i]
        V[i] = pts[i] + r * (ca[:, None] * n + sa[:, None] * b)
        UV[i, :, 0] = arc[i]
        UV[i, :, 1] = ang / (2.0 * math.pi) * 0.06

    Vf = V.reshape(-1, 3)
    faces = []
    lim = m if closed_loop else m - 1
    for i in range(lim):
        ni = (i + 1) % m
        c_seg = 0.5 * (pts[i] + pts[ni])
        for j in range(n_seg):
            nj = (j + 1) % n_seg
            q = (i * n_seg + j, ni * n_seg + j, ni * n_seg + nj, i * n_seg + nj)
            p_q = Vf[list(q)]
            if np.dot(np.cross(p_q[1] - p_q[0], p_q[2] - p_q[0]), p_q.mean(0) - c_seg) < 0.0:
                q = tuple(reversed(q))
            faces.append((q, mat))
    if not closed_loop:
        c0 = len(Vf)
        Va = np.vstack([Vf, pts[0:1], pts[-1:]])
        UVa = np.vstack([UV.reshape(-1, 2), [[0.0, 0.0]], [[arc[-1], 0.0]]])
        t0 = (pts[1] - pts[0]) / max(np.linalg.norm(pts[1] - pts[0]), 1e-9)
        t1 = (pts[-1] - pts[-2]) / max(np.linalg.norm(pts[-1] - pts[-2]), 1e-9)
        for j in range(n_seg):
            nj = (j + 1) % n_seg
            qa = (c0, nj, j)
            if np.dot(np.cross(Va[qa[1]] - Va[qa[0]], Va[qa[2]] - Va[qa[0]]), -t0) < 0.0:
                qa = tuple(reversed(qa))
            faces.append((qa, mat))
            qb = (c0 + 1, (m - 1) * n_seg + j, (m - 1) * n_seg + nj)
            if np.dot(np.cross(Va[qb[1]] - Va[qb[0]], Va[qb[2]] - Va[qb[0]]), t1) < 0.0:
                qb = tuple(reversed(qb))
            faces.append((qb, mat))
        return Va, faces, UVa
    return Vf, faces, UV.reshape(-1, 2)


def _loft_rings(rings, mat, cap_a=False, cap_b=False, closed_u=True, free_rings=None,
                back_mat=None, thick=0.0, ref_center=None):
    """Loft uniform-count rings with verified outward normals BEFORE inward thickening."""
    nr = len(rings)
    nu = len(rings[0])
    assert all(len(r) == nu for r in rings), "loft_rings: every ring must have identical vertex count"
    G = np.asarray(rings, dtype=np.float64)

    arc_v = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[:, nu // 2], axis=0), axis=1))])
    arc_u = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[nr // 2], axis=0), axis=1))])
    UV = np.zeros((nr, nu, 2), dtype=np.float64)
    UV[:, :, 0] = arc_u[None, :]
    UV[:, :, 1] = arc_v[:, None]

    V_out = G.reshape(-1, 3)
    UV_out = UV.reshape(-1, 2)
    free_out = np.asarray(free_rings, dtype=np.float64).ravel() if free_rings is not None else np.zeros(nr * nu)

    ring_centers = G.mean(axis=1)
    if ref_center is None:
        def _ref_fn(c):
            d2 = np.sum((ring_centers - c) ** 2, axis=1)
            return ring_centers[int(np.argmin(d2))]
        center_fn = _ref_fn
    else:
        center_fn = ref_center

    faces = []
    u_lim = nu if closed_u else nu - 1
    for j in range(nr - 1):
        for i in range(u_lim):
            ni = (i + 1) % nu
            q = (j * nu + i, j * nu + ni, (j + 1) * nu + ni, (j + 1) * nu + i)
            faces.append((q, mat))
    faces = _ensure_outward(V_out, faces, center_fn)

    if thick > 0.0 and back_mat is not None:
        tris, _ = _triangulate_faces(faces)
        VN = _per_vertex_normals(V_out, tris).reshape(nr, nu, 3)
        G_in = G - thick * VN
        off = nr * nu
        V_out = np.vstack([V_out, G_in.reshape(-1, 3)])
        UV_out = np.vstack([UV_out, UV.reshape(-1, 2)])
        free_out = np.concatenate([free_out, free_out])
        for q, _ in list(faces):
            faces.append((tuple(off + k for k in reversed(q)), back_mat))
        # Stitch top and bottom rims facing away from the shell interior
        mid_top = 0.5 * (ring_centers[0] + ring_centers[min(1, nr - 1)]) - (G[0] - G[min(1, nr - 1)]).mean(0) * 0.5
        mid_bot = 0.5 * (ring_centers[-1] + ring_centers[max(0, nr - 2)]) - (G[-1] - G[max(0, nr - 2)]).mean(0) * 0.5
        for i in range(u_lim):
            ni = (i + 1) % nu
            qt = (i, off + i, off + ni, ni)
            pt = V_out[list(qt)]
            if np.dot(np.cross(pt[1] - pt[0], pt[2] - pt[0]), pt.mean(0) - mid_top) < 0.0:
                qt = tuple(reversed(qt))
            faces.append((qt, back_mat))

            b0, b1 = (nr - 1) * nu + i, (nr - 1) * nu + ni
            qb = (b0, b1, off + b1, off + b0)
            pb = V_out[list(qb)]
            if np.dot(np.cross(pb[1] - pb[0], pb[2] - pb[0]), pb.mean(0) - mid_bot) < 0.0:
                qb = tuple(reversed(qb))
            faces.append((qb, mat))

    if cap_a and closed_u:
        ca = G[0].mean(axis=0, keepdims=True)
        ci = len(V_out)
        V_out = np.vstack([V_out, ca])
        UV_out = np.vstack([UV_out, [[0.5, 0.0]]])
        free_out = np.concatenate([free_out, [free_out[:nu].mean()]])
        cap_f = []
        for i in range(nu):
            ni = (i + 1) % nu
            cap_f.append(((ci, ni, i), mat))
        faces.extend(_ensure_outward(V_out, cap_f, lambda c: ring_centers[min(1, nr - 1)]))

    if cap_b and closed_u:
        cb = G[-1].mean(axis=0, keepdims=True)
        ci = len(V_out)
        V_out = np.vstack([V_out, cb])
        UV_out = np.vstack([UV_out, [[0.5, arc_v[-1]]]])
        free_out = np.concatenate([free_out, [free_out[(nr - 1) * nu:nr * nu].mean()]])
        base = (nr - 1) * nu
        cap_f = []
        for i in range(nu):
            ni = (i + 1) % nu
            cap_f.append(((ci, base + i, base + ni), mat))
        faces.extend(_ensure_outward(V_out, cap_f, lambda c: ring_centers[max(0, nr - 2)]))

    return V_out, faces, UV_out, free_out


def _build_sheet_panel(G, mat, back_mat=None, uv=None, free_grid=None,
                       rim_borders=(), rim_mat=M_GOLD_TRIM, rim_r=RIM_RADIUS,
                       thick=TABARD_THICK, ref_center=None, edge_mat_cols=0, edge_mat_rows_bot=0):
    """Build single or double-sided cloth panel from `(nu, nv, 3)` grid with verified outward normals."""
    nu, nv, _ = G.shape
    if uv is None:
        arc_u = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[:, nv // 2], axis=0), axis=1))])
        arc_v = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[nu // 2], axis=0), axis=1))])
        uv = np.zeros((nu, nv, 2), dtype=np.float64)
        uv[:, :, 0] = arc_u[:, None]
        uv[:, :, 1] = arc_v[None, :]

    fg = np.asarray(free_grid, dtype=np.float64) if free_grid is not None else np.zeros((nu, nv))
    V_front = G.reshape(-1, 3)
    front_faces = []
    for i in range(nu - 1):
        for j in range(nv - 1):
            q = (i * nv + j, (i + 1) * nv + j, (i + 1) * nv + j + 1, i * nv + j + 1)
            is_edge_col = edge_mat_cols > 0 and (i < edge_mat_cols or i >= nu - 1 - edge_mat_cols)
            is_edge_bot = edge_mat_rows_bot > 0 and (j >= nv - 1 - edge_mat_rows_bot)
            front_faces.append((q, rim_mat if (is_edge_col or is_edge_bot) else mat))

    if ref_center is not None:
        front_faces = _ensure_outward(V_front, front_faces, ref_center)

    tris, _ = _triangulate_faces(front_faces)
    N = _per_vertex_normals(V_front, tris).reshape(nu, nv, 3)

    V_list = [V_front]
    UV_list = [uv.reshape(-1, 2)]
    F_list = list(front_faces)
    free_list = [fg.ravel()]

    if back_mat is not None:
        off = nu * nv
        G_back = G - thick * N
        V_list.append(G_back.reshape(-1, 3))
        UV_list.append(uv.reshape(-1, 2))
        free_list.append(fg.ravel())
        for q, _ in front_faces:
            F_list.append((tuple(off + k for k in reversed(q)), back_mat))

    border_slices = {
        "top": (G[:, 0], N[:, 0], fg[:, 0]),
        "bot": (G[:, -1], N[:, -1], fg[:, -1]),
        "left": (G[0, :], N[0, :], fg[0, :]),
        "right": (G[-1, :], N[-1, :], fg[-1, :]),
    }
    base_v = sum(len(x) for x in V_list)
    for bname in rim_borders:
        pts, bn, bfree = border_slices[bname]
        rt_v, rt_f, rt_uv = _add_tube_ring_strip(pts - 0.30 * thick * bn, bn, rim_r, rim_mat, n_seg=8)
        if len(rt_v) == 0:
            continue
        V_list.append(rt_v)
        UV_list.append(rt_uv)
        tube_free = np.repeat(bfree, 8)
        if len(rt_v) > len(tube_free):
            tube_free = np.concatenate([tube_free, [bfree[0], bfree[-1]]])
        free_list.append(tube_free)
        for q, m in rt_f:
            F_list.append((tuple(base_v + k for k in q), m))
        base_v += len(rt_v)

    return np.vstack(V_list), F_list, np.vstack(UV_list), np.concatenate(free_list)


def _flame_solid(center, normal, up, height, width, depth, mat=M_GOLD):
    """Build a crisp 3D Sanctuary Flame solid oriented along `(normal, up)`."""
    n = _norm_rows(np.asarray(normal, dtype=np.float64).reshape(1, 3))[0]
    u = np.asarray(up, dtype=np.float64)
    u = u - n * np.dot(u, n)
    u = u / max(np.linalg.norm(u), 1e-9)
    r = np.cross(u, n)

    nv = 9
    nu = 10
    ts = np.linspace(0.0, 1.0, nv)
    rings = []
    for t in ts:
        w = width * 0.5 * math.sin(math.pi * max(t, 0.03) ** 0.72) * (1.0 - 0.35 * t)
        x_off = 0.06 * width * math.sin(2.0 * math.pi * t) * (1.0 - t)
        y_pos = (t - 0.38) * height
        d = depth * (0.25 + 0.75 * math.sin(math.pi * max(t, 0.02)))
        ring = []
        for a in np.linspace(0.0, 2.0 * math.pi, nu, endpoint=False):
            sx = math.cos(a) * w + x_off
            sz = max(-0.0002, math.sin(a) * d)
            ring.append(center + r * sx + u * y_pos + n * sz)
        rings.append(ring)
    return _loft_rings(rings, mat, cap_a=True, cap_b=True, closed_u=True,
                       ref_center=lambda c: center - n * 0.01)


def _chain_links(p_start, p_end, n_links, mat=M_GOLD_DARK, link_r=0.0062, wire_r=0.0017):
    """Build alternating perpendicular oval chain links between two 3D points."""
    V_all, F_all, UV_all = [], [], []
    base = 0
    span = p_end - p_start
    axis = span / max(np.linalg.norm(span), 1e-9)
    ref = np.array((0.0, -1.0, 0.0)) if abs(axis[1]) < 0.9 else np.array((1.0, 0.0, 0.0))
    u0 = np.cross(axis, ref)
    u0 = u0 / max(np.linalg.norm(u0), 1e-9)
    v0 = np.cross(axis, u0)

    n_seg = 12
    for idx in range(n_links):
        c = p_start + span * ((idx + 0.5) / n_links)
        side_v = u0 if idx % 2 == 0 else v0
        nrm_v = v0 if idx % 2 == 0 else u0
        pts, nrms = [], []
        for t in np.linspace(0.0, 2.0 * math.pi, n_seg, endpoint=False):
            pts.append(c + axis * (link_r * 1.15 * math.cos(t)) + side_v * (link_r * 0.72 * math.sin(t)))
            nrms.append(nrm_v)
        lv, lf, luv = _add_tube_ring_strip(np.array(pts), np.array(nrms), wire_r, mat, n_seg=6, closed_loop=True)
        V_all.append(lv)
        UV_all.append(luv)
        for q, m in lf:
            F_all.append((tuple(base + k for k in q), m))
        base += len(lv)
    return np.vstack(V_all), F_all, np.vstack(UV_all)


# ------------------------------------------------------------------ barycentric surface & skin binders

class HostSurface:
    """Barycentric surface query & shape-key/weight binder onto a Blender mesh object."""

    def __init__(self, ob, subset_mask=None):
        self.ob = ob
        me = ob.data
        me.calc_loop_triangles()
        kb = me.shape_keys.key_blocks if me.shape_keys else None
        self.G0 = np.array([v.co for v in (kb[0].data if kb else me.vertices)], dtype=np.float64)
        all_T = np.array([t.vertices[:] for t in me.loop_triangles], dtype=np.int32)
        if subset_mask is not None:
            all_T = all_T[subset_mask]
        self.T = all_T
        self.N0 = tb.vnormals(self.G0, self.T)
        self.bvh = BVHTree.FromPolygons([tuple(p) for p in self.G0], [tuple(t) for t in self.T])
        self.groups = [vg.name for vg in ob.vertex_groups]
        self.W = np.zeros((len(self.G0), len(self.groups)), dtype=np.float64)
        for v in me.vertices:
            for g in v.groups:
                self.W[v.index, g.group] = g.weight
        self.keys = {}
        if kb:
            for k in kb[1:]:
                Gk = np.array([v.co for v in k.data], dtype=np.float64)
                self.keys[k.name] = (Gk, tb.vnormals(Gk, self.T))

    def bind(self, P, off_n=0.0):
        """Bind points P to host triangles with normal offset `off_n` (scalar or per-point)."""
        tri, bary, _ = tb.bary_bind(P, self.G0, self.T)
        off_arr = np.broadcast_to(np.asarray(off_n, dtype=np.float64), (len(P),))
        n0 = _norm_rows((self.N0[tri] * bary[:, :, None]).sum(1))
        V0 = (self.G0[tri] * bary[:, :, None]).sum(1) + n0 * off_arr[:, None]
        W_out = (self.W[tri] * bary[:, :, None]).sum(1)
        kd_out = {}
        for kname, (Gk, Nk) in self.keys.items():
            nk = _norm_rows((Nk[tri] * bary[:, :, None]).sum(1))
            Vk = (Gk[tri] * bary[:, :, None]).sum(1) + nk * off_arr[:, None]
            kd_out[kname] = Vk - V0
        return V0, W_out, kd_out


def _build_sewn_ribbon(host, P_ctrl, w, h, sink, mat, part_tag, closed=False, n_cross=5):
    """Build a flat-backed sewn ribbon anchored to `host` (< 1.2 mm gap, follows all keys/poses)."""
    m = len(P_ctrl)
    if m < 2:
        return None
    tri_c, bary_c, _ = tb.bary_bind(P_ctrl, host.G0, host.T)
    p_surf = (host.G0[tri_c] * bary_c[:, :, None]).sum(1)
    n_surf = _norm_rows((host.N0[tri_c] * bary_c[:, :, None]).sum(1))

    cross_u = np.linspace(-1.0, 1.0, n_cross)
    # Smooth arch profile: outer edges tucked into cloth (`sink`), center crown at `h`
    prof_z = np.where(np.abs(cross_u) > 0.99, sink, sink + (h - sink) * (1.0 - (cross_u * 0.88) ** 2))

    P_grid = np.zeros((m, n_cross, 3), dtype=np.float64)
    off_grid = np.zeros((m, n_cross), dtype=np.float64)
    UV_grid = np.zeros((m, n_cross, 2), dtype=np.float64)
    arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(p_surf, axis=0), axis=1))])

    for i in range(m):
        tang = p_surf[(i + 1) % m] - p_surf[i - 1] if closed else p_surf[min(i + 1, m - 1)] - p_surf[max(i - 1, 0)]
        tang = tang - n_surf[i] * np.dot(tang, n_surf[i])
        tang /= max(np.linalg.norm(tang), 1e-9)
        binrm = np.cross(n_surf[i], tang)
        binrm /= max(np.linalg.norm(binrm), 1e-9)
        taper = 1.0 if closed else _sst(0.0, 0.08, i / max(m - 1, 1)) * _sst(0.0, 0.08, 1.0 - i / max(m - 1, 1))
        for j, (cu, pz) in enumerate(zip(cross_u, prof_z)):
            P_grid[i, j] = p_surf[i] + binrm * (0.5 * w * cu)
            off_grid[i, j] = pz * (0.15 + 0.85 * taper) if not closed else pz
            UV_grid[i, j] = (arc[i], 0.5 * (cu + 1.0) * w)

    V0, W_out, kd_out = host.bind(P_grid.reshape(-1, 3), off_grid.ravel())
    faces = []
    lim = m if closed else m - 1
    for i in range(lim):
        ni = (i + 1) % m
        for j in range(n_cross - 1):
            q = (i * n_cross + j, ni * n_cross + j, ni * n_cross + j + 1, i * n_cross + j + 1)
            p_q = V0[list(q)]
            n_ref = n_surf[i]
            if np.dot(np.cross(p_q[1] - p_q[0], p_q[2] - p_q[0]), n_ref) < 0.0:
                q = tuple(reversed(q))
            faces.append((q, mat))
    return MeshPart(part_tag, V0, faces, UV_grid.reshape(-1, 2), part_tag=part_tag,
                    weights=W_out, key_deltas=kd_out)


def _build_sewn_cord(host, P_ctrl, r, center_off, mat, part_tag, closed=False, n_sec=8):
    """Build a round-section gold cord anchored directly onto `host` (< 1.5 mm gap)."""
    m = len(P_ctrl)
    if m < 2:
        return None
    tri_c, bary_c, _ = tb.bary_bind(P_ctrl, host.G0, host.T)
    p_surf = (host.G0[tri_c] * bary_c[:, :, None]).sum(1)
    n_surf = _norm_rows((host.N0[tri_c] * bary_c[:, :, None]).sum(1))

    # Anchor tube centerlines on host, then offset radial section vertices relative to anchor normal
    angs = np.linspace(0.0, 2.0 * math.pi, n_sec, endpoint=False)
    P_pts = np.zeros((m, n_sec, 3), dtype=np.float64)
    off_pts = np.zeros((m, n_sec), dtype=np.float64)
    UV_pts = np.zeros((m, n_sec, 2), dtype=np.float64)
    arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(p_surf, axis=0), axis=1))])

    for i in range(m):
        tang = p_surf[(i + 1) % m] - p_surf[i - 1] if closed else p_surf[min(i + 1, m - 1)] - p_surf[max(i - 1, 0)]
        tang -= n_surf[i] * np.dot(tang, n_surf[i])
        tang /= max(np.linalg.norm(tang), 1e-9)
        binrm = np.cross(n_surf[i], tang)
        binrm /= max(np.linalg.norm(binrm), 1e-9)
        for j, a in enumerate(angs):
            P_pts[i, j] = p_surf[i] + binrm * (r * math.cos(a))
            off_pts[i, j] = center_off + r * math.sin(a)
            UV_pts[i, j] = (arc[i], a / (2.0 * math.pi) * 0.02)

    V0, W_out, kd_out = host.bind(P_pts.reshape(-1, 3), off_pts.ravel())
    faces = []
    lim = m if closed else m - 1
    for i in range(lim):
        ni = (i + 1) % m
        for j in range(n_sec):
            nj = (j + 1) % n_sec
            q = (i * n_sec + j, ni * n_sec + j, ni * n_sec + nj, i * n_sec + nj)
            p_q = V0[list(q)]
            if np.dot(np.cross(p_q[1] - p_q[0], p_q[2] - p_q[0]), p_q.mean(0) - (p_surf[i] + n_surf[i] * center_off)) < 0.0:
                q = tuple(reversed(q))
            faces.append((q, mat))
    if not closed:
        c0_v, c0_w, c0_kd = host.bind(p_surf[0:1], [center_off])
        c1_v, c1_w, c1_kd = host.bind(p_surf[-1:], [center_off])
        base = len(V0)
        V0 = np.vstack([V0, c0_v, c1_v])
        W_out = np.vstack([W_out, c0_w, c1_w])
        for kn in kd_out:
            kd_out[kn] = np.vstack([kd_out[kn], c0_kd[kn], c1_kd[kn]])
        UV_pts = np.vstack([UV_pts.reshape(-1, 2), [[0.0, 0.0]], [[arc[-1], 0.0]]])
        for j in range(n_sec):
            nj = (j + 1) % n_sec
            faces.append(((base, nj, j), mat))
            faces.append(((base + 1, (m - 1) * n_sec + j, (m - 1) * n_sec + nj), mat))
    else:
        UV_pts = UV_pts.reshape(-1, 2)
    return MeshPart(part_tag, V0, faces, UV_pts, part_tag=part_tag, weights=W_out, key_deltas=kd_out)


def _build_sewn_flame(host, p_center, height, width, tilt=0.0, mat=M_GOLD, part_tag="collar_flame"):
    """Build a crisp flat-backed beveled 3D gold flame applique anchored to `host` (< 1.5 mm gap)."""
    tri_c, bary_c, _ = tb.bary_bind(np.asarray([p_center]), host.G0, host.T)
    p0 = (host.G0[tri_c] * bary_c[:, :, None]).sum(1)[0]
    n0 = _norm_rows((host.N0[tri_c] * bary_c[:, :, None]).sum(1))[0]

    up = np.array((0.0, 0.0, 1.0))
    up = up - n0 * np.dot(up, n0)
    up /= max(np.linalg.norm(up), 1e-9)
    right = np.cross(up, n0)

    n_pts = 28
    ts = np.linspace(0.0, 2.0 * math.pi, n_pts, endpoint=False)
    raw_x = np.sin(ts) * (np.abs(np.sin(0.5 * ts)) ** 0.65)
    norm_x = max(float(np.max(np.abs(raw_x))), 1e-9)
    out_2d = np.stack([(0.5 * width / norm_x) * raw_x, height * (0.05 + 0.50 * np.cos(ts))], axis=1)
    ct, st = math.cos(tilt), math.sin(tilt)
    out_2d = out_2d @ np.array([[ct, -st], [st, ct]]).T
    bev_2d = out_2d * 0.76
    mid_2d = out_2d * 0.40

    pts_2d = np.vstack([out_2d, out_2d, bev_2d, mid_2d, [[0.0, 0.0]], [[0.0, 0.0]]])
    offs = np.concatenate([
        np.full(n_pts, COLLAR_FLAME_BACK_SINK),
        np.full(n_pts, COLLAR_FLAME_RIM_H),
        np.full(n_pts, COLLAR_FLAME_THICK),
        np.full(n_pts, COLLAR_FLAME_THICK + COLLAR_FLAME_DOME * 0.7),
        [COLLAR_FLAME_BACK_SINK, COLLAR_FLAME_THICK + COLLAR_FLAME_DOME],
    ])
    pts_3d = p0 + right[None, :] * pts_2d[:, 0:1] + up[None, :] * pts_2d[:, 1:2]
    V0, W_out, kd_out = host.bind(pts_3d, offs)

    b0, o0, v0, m0 = 0, n_pts, 2 * n_pts, 3 * n_pts
    bc, fc = 4 * n_pts, 4 * n_pts + 1
    faces = []
    for i in range(n_pts):
        i1 = (i + 1) % n_pts
        faces.append(((bc, b0 + i1, b0 + i), mat))
        faces.append(((b0 + i, b0 + i1, o0 + i1, o0 + i), mat))
        faces.append(((o0 + i, o0 + i1, v0 + i1, v0 + i), mat))
        faces.append(((v0 + i, v0 + i1, m0 + i1, m0 + i), mat))
        faces.append(((m0 + i, m0 + i1, fc), mat))
    faces = _ensure_outward(V0, faces, lambda c: p0 - n0 * 0.01)
    uv = pts_2d * 2.0
    return MeshPart(part_tag, V0, faces, uv, rigid=False, part_tag=part_tag,
                    weights=W_out, key_deltas=kd_out)


# ------------------------------------------------------------------ tela_base habit & surcoat builders

def _habit_st(coat, sleeves, fast_seed=False):
    """Build tela_base parameter dictionary matching tunica_maga.py male tunic."""
    st = dict(
        tb.ST,
        cenido=HABIT_CENIDO,
        back_weld=HABIT_BACK_WELD,
        ease=HABIT_EASE,
        loose=HABIT_LOOSE,
        folds=HABIT_FOLDS,
        flare=HABIT_FLARE,
        gores=HABIT_GORES,
        gore_amp=HABIT_GORE_AMP,
        follow=HABIT_SKIRT_FOLLOW,
        centre=HABIT_SKIRT_CENTRE,
        subdiv=SEED_SUBDIV if fast_seed else tb.ST["subdiv"],
        skirt_subdiv=SEED_SKIRT_SUBDIV if fast_seed else tb.ST["skirt_subdiv"],
        skirt_cols=SEED_SKIRT_COLS if fast_seed else HABIT_SKIRT_COLS,
        skirt_dz=SEED_SKIRT_DZ if fast_seed else HABIT_SKIRT_DZ,
        nipple=0.0,
        hem_z=HABIT_HEM_SHORT_Z if coat == "short" else HABIT_HEM_LONG_Z,
        slit_z=HABIT_SLIT_SHORT_Z if coat == "short" else HABIT_SLIT_LONG_Z,
    )
    if coat in ("closed", "sleeveless"):
        st["front_open"] = HABIT_SLIT_LONG_Z
    if coat == "surcoat":
        st["ease"] = SURCOAT_EASE
        st["loose"] = SURCOAT_LOOSE

    if coat == "sleeveless":
        st.pop("sleeve", None)
        st["sleeveless"] = tm.SLEEVELESS_SHARE
    elif sleeves == "fitted":
        st["sleeve"] = dict(bone="LowerArm", cut=SLEEVE_FITTED_CUT, rows=0)
        st["fit_sleeves"] = SLEEVE_FITTED_OFF
    elif sleeves == "bell":
        st["sleeve"] = dict(tb.ST.get("sleeve", {}), **SLEEVE_BELL_CFG)
    elif sleeves == "rolled":
        st["sleeve"] = dict(bone="LowerArm", cut=SLEEVE_ROLLED_CUT, rows=0)
    return st


def _extrude_mandarin_collar(ob, body_obj):
    """Extrude a seamless standing mandarin collar from `ob`'s neck loop across Basis & keys."""
    me = ob.data
    kb = me.shape_keys.key_blocks if me.shape_keys else None
    P0 = np.array([v.co for v in (kb[0].data if kb else me.vertices)], dtype=np.float64)

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    neck_loop = [
        v.index for v in bm.verts
        if v.is_boundary and abs(P0[v.index, 0]) < 0.085 and P0[v.index, 2] > COLLAR_FIND_Z_MIN
    ]
    if len(neck_loop) < 8:
        bm.free()
        return
    ang = np.arctan2(P0[neck_loop, 0] - TORSO_AX[0], -(P0[neck_loop, 1] - TORSO_AX[1]))
    order = np.argsort(ang)
    loop = [neck_loop[int(k)] for k in order]
    n_lp = len(loop)

    # Compute target collar top Z per vertex around the neck (raised at nape, gentle front dip)
    th_lp = ang[order]
    z_top = COLLAR_TOP_Z + COLLAR_NAPE_LIFT * (1.0 - np.cos(th_lp)) * 0.5 - COLLAR_FRONT_DIP * np.exp(-(th_lp / 0.55) ** 2)

    # Read existing weights on loop vertices
    n_grp = len(ob.vertex_groups)
    gi = {vg.name: vg.index for vg in ob.vertex_groups}
    W_lp = np.zeros((n_lp, n_grp), dtype=np.float64)
    for k, vi in enumerate(loop):
        for g in me.vertices[vi].groups:
            W_lp[k, g.group] = g.weight
        if "Neck" in gi:
            W_lp[k] *= 0.45
            W_lp[k, gi["Neck"]] += 0.55

    # Read existing `libre` (0 on collar)
    ca = me.color_attributes.get(at.FREE_ATTR)
    old_free = np.zeros(len(P0), dtype=np.float32)
    if ca:
        rgba = np.zeros(len(P0) * 4, dtype=np.float32)
        ca.data.foreach_get("color", rgba)
        old_free = rgba.reshape(-1, 4)[:, 0]

    # Build rings on Basis and record key displacements
    key_names = [k.name for k in kb[1:]] if kb else []
    key_coords = {kn: np.array([v.co for v in kb[kn].data], dtype=np.float64) for kn in key_names}

    # Neck axis center and neck skin BVH so extruded collar clears neck skin cleanly
    body_neck_pts = np.array([v.co for v in body_obj.data.vertices if v.co.z > COLLAR_BASE_Z - 0.04 and abs(v.co.x) < 0.09], dtype=np.float64)
    neck_cx = float(body_neck_pts[:, 0].mean()) if len(body_neck_pts) else 0.0
    neck_cy = float(body_neck_pts[:, 1].mean()) if len(body_neck_pts) else 0.05

    body_obj.data.calc_loop_triangles()
    P_body0 = np.array([v.co for v in (body_obj.data.shape_keys.key_blocks[0].data if body_obj.data.shape_keys else body_obj.data.vertices)], dtype=np.float64)
    all_body_tris = np.array([t.vertices[:] for t in body_obj.data.loop_triangles], dtype=np.int32)
    neck_tri_mask = (P_body0[all_body_tris][:, :, 2].min(1) > COLLAR_FIND_Z_MIN - 0.14) & (np.abs(P_body0[all_body_tris][:, :, 0]).max(1) < 0.16)
    T_body = all_body_tris[neck_tri_mask] if neck_tri_mask.any() else all_body_tris
    N_body0 = tb.vnormals(P_body0, T_body)

    # Push base neck loop vertices cleanly out of neck skin BEFORE extruding rings so collar_cord never penetrates neck
    loop_pts = P0[loop].copy()
    btri, bbary, bd = tb.bary_bind(loop_pts, P_body0, T_body)
    bn = _norm_rows((N_body0[btri] * bbary[:, :, None]).sum(1))
    bpush = np.maximum(0.0, COLLAR_EASE - bd)
    if (bpush > 1e-6).any():
        delta_lp = bn * bpush[:, None]
        P0[loop] += delta_lp
        for k, vi in enumerate(loop):
            bm.verts[vi].co = Vector(P0[vi])
            me.vertices[vi].co = Vector(P0[vi])
        if kb:
            for kn in key_names:
                key_coords[kn][loop] += delta_lp

    prev_verts = [bm.verts[vi] for vi in loop]
    new_rings_basis = []
    new_rings_keys = {kn: [] for kn in key_names}
    new_rings_w = []

    for r_idx in range(1, COLLAR_RINGS + 1):
        f = r_idx / float(COLLAR_RINGS)
        pts_raw = []
        for k, vi in enumerate(loop):
            p_base = P0[vi]
            dz = max(0.015, z_top[k] - p_base[2]) * f
            rad_v = np.array((p_base[0] - neck_cx, p_base[1] - neck_cy))
            r_len = max(float(np.linalg.norm(rad_v)), 1e-6)
            u_rad = rad_v / r_len
            r_target = max(0.056 + COLLAR_EASE, r_len * (1.0 - 0.06 * f))
            xy = np.array((neck_cx, neck_cy)) + u_rad * r_target
            pts_raw.append(np.array((xy[0], xy[1], p_base[2] + dz)))
        pts_raw = np.asarray(pts_raw, dtype=np.float64)
        # Guarantee collar ring clears neck skin by COLLAR_EASE
        ctri, cbary, cd = tb.bary_bind(pts_raw, P_body0, T_body)
        cn = _norm_rows((N_body0[ctri] * cbary[:, :, None]).sum(1))
        push = np.maximum(0.0, COLLAR_EASE - cd)
        pts_raw += cn * push[:, None]

        ring_v = []
        for k, vi in enumerate(loop):
            pt = pts_raw[k]
            p_base = P0[vi]
            ring_v.append(bm.verts.new(pt))
            for kn in key_names:
                pk_base = key_coords[kn][vi]
                new_rings_keys[kn].append(pt + (pk_base - p_base))
        for k in range(n_lp):
            k1 = (k + 1) % n_lp
            vs = [prev_verts[k], prev_verts[k1], ring_v[k1], ring_v[k]]
            c_f = sum((v.co for v in vs), Vector()) / 4.0
            n_f = (vs[1].co - vs[0].co).cross(vs[2].co - vs[0].co)
            if n_f.dot(Vector((c_f.x - neck_cx, c_f.y - neck_cy, 0.0))) < 0.0:
                vs = list(reversed(vs))
            qf = bm.faces.new(vs)
            qf.smooth = True
            qf.material_index = M_GOLD_TRIM if r_idx == COLLAR_RINGS else M_LINEN
        prev_verts = ring_v
        new_rings_basis.extend(pts_raw)
        new_rings_w.append(W_lp)

    bm.to_mesh(me)
    bm.free()

    # Re-write shape keys & weights cleanly on expanded mesh without shifting n_cuerpo / n_falda
    n_new = COLLAR_RINGS * n_lp
    if kb:
        kb[0].data.foreach_set("co", np.vstack([P0, np.asarray(new_rings_basis)]).astype(np.float32).ravel())
        for kn in key_names:
            kb[kn].data.foreach_set("co", np.vstack([key_coords[kn], np.asarray(new_rings_keys[kn])]).astype(np.float32).ravel())
        me.vertices.foreach_set("co", np.vstack([P0, np.asarray(new_rings_basis)]).astype(np.float32).ravel())

    W_new = np.vstack(new_rings_w)
    off = len(P0)
    for k_i in range(n_new):
        for gi_idx in range(n_grp):
            val = float(W_new[k_i, gi_idx])
            if val > 1e-4:
                ob.vertex_groups[gi_idx].add([off + k_i], val, "REPLACE")

    ca = me.color_attributes.get(at.FREE_ATTR)   # re-fetch: to_mesh invalidates the old handle
    if ca:
        new_free = np.concatenate([old_free, np.zeros(n_new, dtype=np.float32)])
        rgba_out = np.zeros((len(new_free), 4), dtype=np.float32)
        rgba_out[:, 0] = rgba_out[:, 1] = rgba_out[:, 2] = new_free
        rgba_out[:, 3] = 1.0
        ca.data.foreach_set("color", rgba_out.ravel())

    ob["collar_base_front_z"] = float(np.interp(0.0, th_lp, P0[loop, 2], period=2.0 * math.pi))
    ob["collar_base_back_z"] = float(np.interp(math.pi, th_lp, P0[loop, 2], period=2.0 * math.pi))
    pp.world_uv(ob)
    me.update()


def _sculpt_back_box_pleats(ob):
    """Add crisp twin vertical box pleats on the back bodice/skirt and subtle yoke tuck."""
    me = ob.data
    kb = me.shape_keys.key_blocks if me.shape_keys else None
    P0 = np.array([v.co for v in (kb[0].data if kb else me.vertices)], dtype=np.float64)

    nc0 = ob.get("n_falda", len(P0))
    idx = np.arange(len(P0))
    # Only back bodice & skirt (exclude bell sleeves and arms)
    ang = np.arctan2(P0[:, 0] - TORSO_AX[0], -(P0[:, 1] - TORSO_AX[1]))
    d_back = np.abs(_wrap_angle(ang - math.pi))
    mask = (idx < nc0) & (P0[:, 1] > TORSO_AX[1] + 0.01) & (d_back < 0.70) & (np.abs(P0[:, 0]) < 0.22)

    # Box pleat profile: twin flat-topped pleats at pi +- PLEAT_THETA_OFF
    pleat_prof = np.zeros(len(P0), dtype=np.float64)
    for sign in (-1.0, 1.0):
        d_p = np.abs(_wrap_angle(ang - (math.pi + sign * PLEAT_THETA_OFF)))
        in_p = 1.0 - _sst(PLEAT_HALF_RAD - PLEAT_WALL_RAD, PLEAT_HALF_RAD + PLEAT_WALL_RAD, d_p)
        pleat_prof += in_p

    z = P0[:, 2]
    yoke_fade = 1.0 - _sst(YOKE_Z_BACK - 0.032, YOKE_Z_BACK + 0.008, z)
    # Tuck slightly at corselet waist (z ~ 0.96..1.10), then bloom cleanly down the back skirt
    waist_tuck = 1.0 - 0.72 * np.exp(-((z - WAIST_Z) / 0.065) ** 2)
    # Gentle horizontal yoke tuck right along YOKE_Z_BACK and YOKE_Z_FRONT
    yoke_groove = -YOKE_TUCK_DEPTH * (
        np.where(P0[:, 1] > TORSO_AX[1], np.exp(-((z - YOKE_Z_BACK) / 0.012) ** 2),
                 np.exp(-((z - YOKE_Z_FRONT) / 0.012) ** 2))
    ) * (1.0 - _sst(0.16, 0.21, np.abs(P0[:, 0])))

    radial_xy = _norm_rows(np.column_stack([P0[:, 0] - TORSO_AX[0], P0[:, 1] - TORSO_AX[1], np.zeros(len(P0))]))
    disp_mag = np.where(mask, PLEAT_DEPTH * pleat_prof * yoke_fade * waist_tuck, 0.0) + np.where(idx < nc0, yoke_groove, 0.0)
    disp = radial_xy * disp_mag[:, None]

    if kb:
        for k in kb:
            Pk = np.array([v.co for v in k.data], dtype=np.float64)
            k.data.foreach_set("co", (Pk + disp).astype(np.float32).ravel())
        me.vertices.foreach_set("co", (P0 + disp).astype(np.float32).ravel())
    else:
        me.vertices.foreach_set("co", (P0 + disp).astype(np.float32).ravel())
    me.update()


def _enforce_surcoat_over_undertunic(surcoat_ob, under_ob):
    """Push surcoat vertices out of under_ob across Basis & shared shape keys."""
    me_s = surcoat_ob.data
    me_u = under_ob.data
    kb_s = me_s.shape_keys.key_blocks if me_s.shape_keys else None
    kb_u = me_u.shape_keys.key_blocks if me_u.shape_keys else None
    me_u.calc_loop_triangles()
    T_u = np.array([t.vertices[:] for t in me_u.loop_triangles], dtype=np.int32)

    keys = ["Basis"] + [k.name for k in kb_s[1:]] if (kb_s and kb_u) else ["Basis"]
    for kname in keys:
        if kname == "Basis":
            Ps = np.array([v.co for v in (kb_s[0].data if kb_s else me_s.vertices)], dtype=np.float64)
            Pu = np.array([v.co for v in (kb_u[0].data if kb_u else me_u.vertices)], dtype=np.float64)
        else:
            if kname not in kb_u:
                continue
            Ps = np.array([v.co for v in kb_s[kname].data], dtype=np.float64)
            Pu = np.array([v.co for v in kb_u[kname].data], dtype=np.float64)

        bvh_u = BVHTree.FromPolygons([tuple(p) for p in Pu], [tuple(t) for t in T_u])
        Nu = tb.vnormals(Pu, T_u)
        for i in range(len(Ps)):
            if abs(Ps[i, 0]) > 0.22 or Ps[i, 2] < UNDER_TUNIC_Z - 0.03:
                continue
            loc, _, fi, dist = bvh_u.find_nearest(Vector(Ps[i]), 0.04)
            if loc is None:
                continue
            tri = T_u[fi]
            loc_a = np.array(loc)
            # Compute interpolated normal
            p0, p1, p2 = Pu[tri[0]], Pu[tri[1]], Pu[tri[2]]
            v0, v1, v2 = p1 - p0, p2 - p0, loc_a - p0
            d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
            den = d00 * d11 - d01 * d01
            y = (d11 * d20 - d01 * d21) / den if den > 1e-20 else 0.0
            z = (d00 * d21 - d01 * d20) / den if den > 1e-20 else 0.0
            bary = np.array((1.0 - y - z, y, z))
            nu = _norm_rows((Nu[tri] * bary[:, None]).sum(0).reshape(1, 3))[0]
            sd = float((Ps[i] - loc_a) @ nu)
            if sd < SURCOAT_CLEAR_UNDER:
                Ps[i] += nu * (SURCOAT_CLEAR_UNDER - sd)
        if kb_s:
            kb_s[kname].data.foreach_set("co", Ps.astype(np.float32).ravel())
            if kname == "Basis":
                me_s.vertices.foreach_set("co", Ps.astype(np.float32).ravel())
        else:
            me_s.vertices.foreach_set("co", Ps.astype(np.float32).ravel())
    me_s.update()


def _color_habit_trims(ob, cfg):
    """Assign M_GOLD_TRIM to skirt hem/slit boundary rings and bell sleeve cuff band."""
    me = ob.data
    nf = ob.get("n_cuerpo", len(me.vertices))
    nk = ob.get("n_falda", len(me.vertices))
    kb = me.shape_keys.key_blocks if me.shape_keys else None
    P = np.array([v.co for v in (kb[0].data if kb else me.vertices)], dtype=np.float64)

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    # 1. Skirt hem & slit boundary faces (skip top waist seam above nk_zmax - 0.05)
    skirt_zmax = P[nf:nk, 2].max() if nk > nf else 1.0
    front_verts = {
        v for v in bm.verts
        if v.is_boundary and nf <= v.index < nk and P[v.index, 2] < skirt_zmax - 0.05
    }
    trim_faces = {f for v in front_verts for f in v.link_faces}

    # On surcoat, also gold-trim the open front bodice edge down to waist
    if cfg["coat"] == "surcoat":
        open_bod = {
            v for v in bm.verts
            if v.is_boundary and v.index < nf and P[v.index, 1] < TORSO_AX[1]
            and abs(P[v.index, 0]) < 0.16 and P[v.index, 2] < COLLAR_BASE_Z
        }
        trim_faces |= {f for v in open_bod for f in v.link_faces}

    # 2. Outer bell cuff gold band (last 2 face rings of bell sleeves only)
    if cfg["sleeves"] == "bell" and len(P) > nk:
        bell_bnd = {
            v for v in bm.verts
            if v.is_boundary and v.index >= nk and abs(P[v.index, 0]) > 0.45
        }
        ring1 = {f for v in bell_bnd for f in v.link_faces if all(u.index >= nk and abs(P[u.index, 0]) > SLEEVE_BELL_X_MIN for u in f.verts)}
        next_v = {u for f in ring1 for u in f.verts}
        ring2 = {f for v in next_v for f in v.link_faces if all(u.index >= nk and abs(P[u.index, 0]) > SLEEVE_BELL_X_MIN for u in f.verts)}
        trim_faces |= ring1 | ring2

    trim_idx = {f.index for f in trim_faces}
    bm.free()

    for p in me.polygons:
        if p.index in trim_idx:
            p.material_index = M_GOLD_TRIM
        elif p.material_index >= len(MAT_SUFFIXES):
            p.material_index = M_LINEN
    me.update()


def _build_bell_lining(ob, rig):
    """Build gold lining STRICTLY ON THE INSIDE of white linen bell sleeves + gold cuff lip."""
    nk = ob.get("n_falda", len(ob.data.vertices))
    if nk >= len(ob.data.vertices):
        return []
    me = ob.data
    kb = me.shape_keys.key_blocks if me.shape_keys else None
    P0 = np.array([v.co for v in (kb[0].data if kb else me.vertices)], dtype=np.float64)
    key_names = [k.name for k in kb[1:]] if kb else []
    key_coords = {kn: np.array([v.co for v in kb[kn].data], dtype=np.float64) for kn in key_names}

    ca = me.color_attributes.get(at.FREE_ATTR)
    libre0 = np.zeros(len(P0), dtype=np.float64)
    if ca:
        rgba = np.zeros(len(P0) * 4, dtype=np.float32)
        ca.data.foreach_get("color", rgba)
        libre0 = rgba.reshape(-1, 4)[:, 0].astype(np.float64)

    n_grp = len(ob.vertex_groups)
    W_ob = np.zeros((len(P0), n_grp), dtype=np.float64)
    for v in me.vertices:
        for g in v.groups:
            W_ob[v.index, g.group] = g.weight

    # Extract strictly bell sleeve polygons (never collar or bodice)
    bell_polys = [
        p for p in me.polygons
        if all(vi >= nk and abs(P0[vi, 0]) > SLEEVE_BELL_X_MIN for vi in p.vertices)
    ]
    if not bell_polys:
        return []

    parts = []
    for side in (1.0, -1.0):
        el = np.asarray(rig.matrix_world @ rig.data.bones[("Left" if side > 0 else "Right") + "LowerArm"].head_local, dtype=np.float64)
        ha = np.asarray(rig.matrix_world @ rig.data.bones[("Left" if side > 0 else "Right") + "Hand"].head_local, dtype=np.float64)
        ax = (ha - el) / max(np.linalg.norm(ha - el), 1e-9)

        side_polys = [p for p in bell_polys if P0[p.vertices[0], 0] * side > 0.0]
        if not side_polys:
            continue

        # Only line inside the flare (beyond SLEEVE_BELL_LINE_FR of bell span)
        x_vals = P0[np.unique([vi for p in side_polys for vi in p.vertices]), 0] * side
        x_min, x_max = float(x_vals.min()), float(x_vals.max())
        x_cut = _lerp(x_min, x_max, SLEEVE_BELL_LINE_FR)
        kept_polys = [p for p in side_polys if np.mean([P0[vi, 0] * side for vi in p.vertices]) >= x_cut]
        if not kept_polys:
            continue

        used = sorted({vi for p in kept_polys for vi in p.vertices})
        vmap = {old: i for i, old in enumerate(used)}
        V_sub = P0[used].copy()
        F_sub = [tuple(vmap[vi] for vi in p.vertices) for p in kept_polys]
        tris_sub = []
        for f in F_sub:
            if len(f) == 3:
                tris_sub.append(f)
            elif len(f) == 4:
                tris_sub.append((f[0], f[1], f[2]))
                tris_sub.append((f[0], f[2], f[3]))
        tris_sub = np.asarray(tris_sub, dtype=np.int32)
        N_sub = tb.vnormals(V_sub, tris_sub)
        # Ensure N_sub strictly points OUTWARD away from forearm axis (el -> ha)
        radial = V_sub - (el + np.outer((V_sub - el) @ ax, ax))
        flip = (N_sub * radial).sum(axis=1) < 0.0
        N_sub[flip] = -N_sub[flip]

        # Inner offset stays >= SLEEVE_BELL_LINE_IN_MIN (no z-fighting with outer linen)
        u_bell = np.clip((V_sub[:, 0] * side - x_cut) / max(x_max - x_cut, 1e-4), 0.0, 1.0)
        in_off = _lerp(SLEEVE_BELL_LINE_IN_MIN, SLEEVE_BELL_THICK, _sst(0.0, 0.25, u_bell))
        V_in = V_sub - N_sub * in_off[:, None]

        # Inner faces MUST face inward (reverse winding relative to outward-facing F_sub)
        faces_in = []
        for f in F_sub:
            pts = V_sub[list(f)]
            fn = np.cross(pts[1] - pts[0], pts[2] - pts[0])
            c_f = pts.mean(0)
            rad_f = c_f - (el + ax * ((c_f - el) @ ax))
            if np.dot(fn, rad_f) > 0.0:
                faces_in.append((tuple(reversed(f)), M_GOLD_TRIM))
            else:
                faces_in.append((f, M_GOLD_TRIM))

        # Add closed cuff rim bridging outer boundary edge to inner lining boundary
        edge_count = {}
        for f in F_sub:
            for a, b in zip(f, f[1:] + f[:1]):
                key_e = (min(a, b), max(a, b))
                edge_count[key_e] = edge_count.get(key_e, 0) + 1
        cuff_edges = [
            e for e, cnt in edge_count.items()
            if cnt == 1 and 0.5 * (V_sub[e[0], 0] + V_sub[e[1], 0]) * side > x_max - 0.015
        ]
        n_sub = len(V_sub)
        V_tot = np.vstack([V_in, V_sub])
        W_tot = np.vstack([W_ob[used], W_ob[used]])
        free_tot = np.concatenate([libre0[used], libre0[used]])
        for a, b in cuff_edges:
            q = (n_sub + a, n_sub + b, b, a)
            pq = V_tot[list(q)]
            if np.dot(np.cross(pq[1] - pq[0], pq[2] - pq[0]), ax) < 0.0:
                q = tuple(reversed(q))
            faces_in.append((q, M_GOLD_TRIM))

        kd_in = {}
        for kn in key_names:
            Vk_sub = key_coords[kn][used]
            Vk_in = Vk_sub - N_sub * in_off[:, None]
            kd_in[kn] = np.vstack([Vk_in, Vk_sub]) - V_tot

        parts.append(MeshPart(
            "bell_lining_%s" % ("L" if side > 0 else "R"),
            V_tot, faces_in, uv=V_tot[:, [0, 2]],
            free=free_tot, part_tag="bell_lining",
            weights=W_tot, key_deltas=kd_in,
        ))
    return parts


def _build_habit_tela_base(body_obj, rig, cfg, mats, fast_seed=False):
    """Build habit body and split skirt on tela_base (+ under-tunic for surcoat)."""
    tb.use_male()
    coat = cfg["coat"]
    slv = cfg["sleeves"]
    st = _habit_st(coat, slv, fast_seed=fast_seed)
    use_keys = not fast_seed
    sim_keep = (tb.SIM["frames"], tb.SIM["quality"])
    if fast_seed:
        tb.SIM["frames"] = SEED_SIM_FRAMES
        tb.SIM["quality"] = SEED_SIM_QUALITY
    try:
        under_ob = None
        if coat == "surcoat":
            st_u = dict(st, hem_z=UNDER_TUNIC_Z, slit_z=-1.0, ease=UNDER_TUNIC_EASE,
                        loose=UNDER_TUNIC_LOOSE, sleeveless=tm.SLEEVELESS_SHARE)
            st_u.pop("sleeve", None)
            st_u.pop("front_open", None)
            under_ob = tb.build(body_obj, rig, st_u, keys=use_keys)
            under_ob.name = "custodia_under_tmp"
            under_ob.data.materials.clear()
            for m in mats:
                under_ob.data.materials.append(m)
            for p in under_ob.data.polygons:
                p.material_index = M_SILK
            _extrude_mandarin_collar(under_ob, body_obj)
            # Gold hem trim on under-tunic
            bm_u = bmesh.new()
            bm_u.from_mesh(under_ob.data)
            nf_u, nk_u = under_ob["n_cuerpo"], under_ob["n_falda"]
            hem_f = {f.index for v in bm_u.verts if v.is_boundary and nf_u <= v.index < nk_u and v.co.z < UNDER_TUNIC_Z + 0.08 for f in v.link_faces}
            bm_u.free()
            for p in under_ob.data.polygons:
                if p.index in hem_f:
                    p.material_index = M_GOLD_TRIM

        ob = tb.build(body_obj, rig, st, keys=use_keys)
    finally:
        tb.SIM["frames"], tb.SIM["quality"] = sim_keep

    ob.name = PIECE_CHEST
    ob.data.materials.clear()
    for m in mats:
        ob.data.materials.append(m)
    for p in ob.data.polygons:
        p.material_index = M_LINEN

    _extrude_mandarin_collar(ob, body_obj)
    if coat == "surcoat":
        adornos.open_front(ob, SURCOAT_OPEN_W0, SURCOAT_OPEN_SPREAD, COLLAR_TOP_Z + 0.02)
        if ob.data.shape_keys:
            ob.data.vertices.foreach_set("co", np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data], dtype=np.float32).ravel())
        _enforce_surcoat_over_undertunic(ob, under_ob)

    _sculpt_back_box_pleats(ob)
    _color_habit_trims(ob, cfg)
    return ob, under_ob


# ------------------------------------------------------------------ surface-bound details on habit

def _ray_host_front(host, x_q, z_q):
    """Raycast front (-Y -> +Y) onto front half of host surface, never shooting through to back."""
    ray_dist = 0.45 + TORSO_AX[1] + 0.02
    hit = host.bvh.ray_cast(Vector((float(x_q), -0.45, float(z_q))), Vector((0.0, 1.0, 0.0)), ray_dist)
    if hit[0] is not None and hit[1].y < -0.05:
        return np.array(hit[0], dtype=np.float64)
    loc, _, _, _ = host.bvh.find_nearest(Vector((float(x_q), TORSO_AX[1] - 0.14, float(z_q))))
    return np.array(loc, dtype=np.float64)


def _ray_host_ring(host, z_fn, th0, th1, n_pts, closed=False):
    """Sample ring of points around host torso at height `z_fn(th)`."""
    ths = np.linspace(th0, th1, n_pts, endpoint=not closed)
    pts = []
    for th in ths:
        z = float(z_fn(th))
        d = Vector((math.sin(th), -math.cos(th), 0.0))
        o = Vector((TORSO_AX[0], TORSO_AX[1], z)) + d * 0.35
        hit = host.bvh.ray_cast(o, -d, 0.35)
        if hit[0] is not None:
            pts.append(np.array(hit[0], dtype=np.float64))
        elif closed:
            loc, _, _, _ = host.bvh.find_nearest(Vector((TORSO_AX[0], TORSO_AX[1], z)) + d * 0.10)
            if loc is not None:
                pts.append(np.array(loc, dtype=np.float64))
    return np.asarray(pts, dtype=np.float64)


def _build_yoke_seams(host, cfg):
    """Visible tailored yoke seam sewn flush onto upper chest & upper back (< 1.2 mm gap)."""
    parts = []
    # Back yoke seam across upper back
    pts_b = _ray_host_ring(host, lambda t: YOKE_Z_BACK, math.pi - 1.02, math.pi + 1.02, 26, closed=False)
    rb_b = _build_sewn_ribbon(host, pts_b, YOKE_RIBBON_W, YOKE_RIBBON_H, YOKE_RIBBON_SINK, M_GOLD_TRIM, "yoke_seam")
    if rb_b:
        parts.append(rb_b)

    # Front yoke seam (split left/right if open surcoat)
    if cfg["coat"] == "surcoat":
        for sx in (1.0, -1.0):
            th_a, th_b = sorted((sx * 0.24, sx * 0.98))
            pts_f = _ray_host_ring(host, lambda t: YOKE_Z_FRONT, th_a, th_b, 14, closed=False)
            rb_f = _build_sewn_ribbon(host, pts_f, YOKE_RIBBON_W, YOKE_RIBBON_H, YOKE_RIBBON_SINK, M_GOLD_TRIM, "yoke_seam")
            if rb_f:
                parts.append(rb_f)
    else:
        pts_f = _ray_host_ring(host, lambda t: YOKE_Z_FRONT, -0.98, 0.98, 26, closed=False)
        rb_f = _build_sewn_ribbon(host, pts_f, YOKE_RIBBON_W, YOKE_RIBBON_H, YOKE_RIBBON_SINK, M_GOLD_TRIM, "yoke_seam")
        if rb_f:
            parts.append(rb_f)
    return parts


def _build_collar_cord_and_flames(host, under_host, cfg):
    """4 mm gold collar cord at collar base + 7 flat gold flame appliques sewn flush onto bodice."""
    parts = []
    is_surcoat = (cfg["coat"] == "surcoat") and (under_host is not None)
    front_base_z = float(host.ob.get("collar_base_front_z", COLLAR_BASE_Z))
    back_base_z = float(host.ob.get("collar_base_back_z", COLLAR_BASE_Z + 0.015))
    cord_z_fn = lambda t: _lerp(front_base_z, back_base_z, 0.5 * (1.0 - math.cos(t))) + COLLAR_CORD_Z_OFF

    # 1. Gold cord at collar base
    if is_surcoat:
        u_fz = float(under_host.ob.get("collar_base_front_z", front_base_z))
        u_bz = float(under_host.ob.get("collar_base_back_z", back_base_z))
        u_z_fn = lambda t: _lerp(u_fz, u_bz, 0.5 * (1.0 - math.cos(t))) + COLLAR_CORD_Z_OFF
        pts_u = _ray_host_ring(under_host, u_z_fn, -math.pi, math.pi, 56, closed=True)
        cd_u = _build_sewn_cord(under_host, pts_u, COLLAR_CORD_R, COLLAR_CORD_OFF, M_GOLD, "collar_cord", closed=True)
        if cd_u:
            parts.append(cd_u)
        pts_s = _ray_host_ring(host, cord_z_fn, 0.30, 2.0 * math.pi - 0.30, 52, closed=False)
        cd_s = _build_sewn_cord(host, pts_s, COLLAR_CORD_R, COLLAR_CORD_OFF, M_GOLD, "collar_cord", closed=False)
        if cd_s:
            parts.append(cd_s)
    else:
        pts_c = _ray_host_ring(host, cord_z_fn, -math.pi, math.pi, 60, closed=True)
        cd = _build_sewn_cord(host, pts_c, COLLAR_CORD_R, COLLAR_CORD_OFF, M_GOLD, "collar_cord", closed=True)
        if cd:
            parts.append(cd)

    # 2. Seven flat gold flame appliques across front upper chest below collar cord
    for idx, x_f in enumerate(COLLAR_FLAME_XS):
        is_ctr = (idx == 0)
        u_f = abs(x_f) / max(abs(COLLAR_FLAME_XS[-1]), 1e-4)
        z_f = front_base_z - COLLAR_FLAME_Z_DROP + 0.006 * (u_f * u_f)
        h_f = COLLAR_FLAME_CTR_H if is_ctr else COLLAR_FLAME_H
        w_f = COLLAR_FLAME_CTR_W if is_ctr else COLLAR_FLAME_W
        tilt = -0.14 * math.copysign(u_f, x_f) if not is_ctr else 0.0

        if is_surcoat and abs(x_f) < 0.040:
            target_h = under_host
            x_q = x_f * 0.65
            z_f = float(under_host.ob.get("collar_base_front_z", front_base_z)) - COLLAR_FLAME_Z_DROP + 0.004 * (u_f * u_f)
        else:
            target_h = host
            if is_surcoat:
                # Keep outer surcoat flames cleanly outside the gold revers on white linen shoulders
                x_edge = SURCOAT_OPEN_W0 + SURCOAT_OPEN_SPREAD * (COLLAR_TOP_Z + 0.02 - z_f)
                step_out = 0.015 if abs(x_f) < 0.068 else 0.036
                x_q = math.copysign(x_edge + REVERS_W + step_out, x_f)
            else:
                x_q = x_f
        p_c = _ray_host_front(target_h, x_q, z_f)
        fl = _build_sewn_flame(target_h, p_c, h_f, w_f, tilt=tilt, mat=M_GOLD, part_tag="collar_flame")
        parts.append(fl)
    return parts


def _build_surcoat_revers(host):
    """Wide gold embroidered revers along the open front edges of the surcoat, anchored to host."""
    parts = []
    zs = np.linspace(REVERS_TOP_Z, REVERS_BOT_Z, REVERS_ROWS)
    for sx in (1.0, -1.0):
        P_grid = np.zeros((REVERS_ROWS, REVERS_COLS, 3), dtype=np.float64)
        off_grid = np.zeros((REVERS_ROWS, REVERS_COLS), dtype=np.float64)
        UV_grid = np.zeros((REVERS_ROWS, REVERS_COLS, 2), dtype=np.float64)
        for ri, z in enumerate(zs):
            u_v = ri / float(REVERS_ROWS - 1)
            x_edge = SURCOAT_OPEN_W0 + SURCOAT_OPEN_SPREAD * (COLLAR_TOP_Z + 0.02 - z)
            w_here = REVERS_W * (0.76 + 0.24 * math.sin(math.pi * min(1.0, u_v * 1.1))) * (1.0 - 0.30 * _sst(0.75, 1.0, u_v))
            for ci, wf in enumerate(np.linspace(0.0, 1.0, REVERS_COLS)):
                xq = sx * (x_edge + REVERS_INBOARD_PAD + wf * (w_here - REVERS_INBOARD_PAD))
                P_grid[ri, ci] = _ray_host_front(host, xq, z)
                off_grid[ri, ci] = REVERS_EDGE_SINK if ci in (0, REVERS_COLS - 1) else REVERS_PROUD * math.sin(math.pi * wf) ** 0.5
                UV_grid[ri, ci] = (wf * w_here, z)

        V0, W_out, kd_out = host.bind(P_grid.reshape(-1, 3), off_grid.ravel())
        faces = []
        for ri in range(REVERS_ROWS - 1):
            for ci in range(REVERS_COLS - 1):
                q = (ri * REVERS_COLS + ci, (ri + 1) * REVERS_COLS + ci,
                     (ri + 1) * REVERS_COLS + ci + 1, ri * REVERS_COLS + ci + 1)
                p_q = V0[list(q)]
                if np.dot(np.cross(p_q[1] - p_q[0], p_q[2] - p_q[0]), p_q.mean(0) - np.array((TORSO_AX[0], TORSO_AX[1], p_q[:, 2].mean()))) < 0.0:
                    q = tuple(reversed(q))
                is_piping = ci in (0, REVERS_COLS - 2)
                faces.append((q, M_GOLD if is_piping else M_GOLD_TRIM))
        parts.append(MeshPart(
            "surcoat_revers_%s" % ("L" if sx > 0 else "R"),
            V0, faces, UV_grid.reshape(-1, 2), part_tag="revers",
            weights=W_out, key_deltas=kd_out,
        ))
    return parts


def _build_fitted_cuffs(host, rig):
    """Wide gold wrist cuffs + piping ring bound to fitted sleeve wrists of `host`."""
    parts = []
    nf = host.ob.get("n_cuerpo", len(host.G0))
    P0 = host.G0[:nf]
    for side in (1.0, -1.0):
        tag = "L" if side > 0 else "R"
        el = np.asarray(rig.matrix_world @ rig.data.bones[("Left" if side > 0 else "Right") + "LowerArm"].head_local, dtype=np.float64)
        ha = np.asarray(rig.matrix_world @ rig.data.bones[("Left" if side > 0 else "Right") + "Hand"].head_local, dtype=np.float64)
        ax = (ha - el) / max(np.linalg.norm(ha - el), 1e-9)

        x_end = float(P0[P0[:, 0] * side > 0.35, 0].max() * side) if (P0[:, 0] * side > 0.35).any() else float(ha[0] * side - 0.03)
        x_start = min(SLEEVE_FITTED_CUFF_X, x_end - 0.032)
        xs = np.linspace(x_start, x_end - 0.002, 6)
        angs = np.linspace(-math.pi, math.pi, 24, endpoint=False)
        up = np.array((0.0, 0.0, 1.0))
        b_dir = np.cross(ax, up)
        b_dir /= max(np.linalg.norm(b_dir), 1e-9)
        n_dir = np.cross(b_dir, ax)

        P_grid = np.zeros((len(xs), len(angs), 3), dtype=np.float64)
        off_grid = np.zeros((len(xs), len(angs)), dtype=np.float64)
        for j, x_abs in enumerate(xs):
            t_ax = (x_abs - el[0] * side) / max(abs(ax[0]), 1e-4)
            c_x = el + ax * t_ax
            for i, a in enumerate(angs):
                d = Vector(math.cos(a) * b_dir + math.sin(a) * n_dir)
                hit = host.bvh.ray_cast(Vector(c_x) + d * 0.14, -d, 0.14)
                P_grid[j, i] = np.array(hit[0]) if hit[0] is not None else (c_x + np.array(d) * 0.04)
                off_grid[j, i] = -0.0002 if j == 0 else SLEEVE_FITTED_CUFF_LIFT
        V0, W_out, kd_out = host.bind(P_grid.reshape(-1, 3), off_grid.ravel())
        faces = []
        nr, nu = len(xs), len(angs)
        for j in range(nr - 1):
            for i in range(nu):
                ni = (i + 1) % nu
                q = (j * nu + i, j * nu + ni, (j + 1) * nu + ni, (j + 1) * nu + i)
                faces.append((q, M_GOLD_TRIM))
        faces = _ensure_outward(V0, faces, lambda c: el + ax * ((c - el) @ ax))
        parts.append(MeshPart("cuff_%s" % tag, V0, faces, uv=V0[:, [0, 2]], part_tag="cuff",
                              weights=W_out, key_deltas=kd_out))

        # Gold cord at upper cuff transition
        cd = _build_sewn_cord(host, P_grid[0], 0.0018, 0.0010, M_GOLD, "cuff", closed=True, n_sec=8)
        if cd:
            parts.append(cd)
    return parts


def _skin_bary_bind_part(skin, body_obj, P_pts, off_n=0.0, side=None):
    """Bind skin-hugging geometry (armlets, bracers, bandages, boots, gloves) to `body_obj` keys & weights.
    When `side` is +1 or -1, filter skin triangles strictly to that side and remap opposite-leg weights."""
    if side is not None:
        side_mask = (skin.P0[skin.T][:, :, 0] * side > -0.002).all(1)
        T_use = skin.T[side_mask] if side_mask.any() else skin.T
    else:
        T_use = skin.T
    tri, bary, _ = tb.bary_bind(P_pts, skin.P0, T_use)
    N0 = tb.vnormals(skin.P0, skin.T)
    n0 = _norm_rows((N0[tri] * bary[:, :, None]).sum(1))
    off_arr = np.broadcast_to(np.asarray(off_n, dtype=np.float64), (len(P_pts),))
    V0 = (skin.P0[tri] * bary[:, :, None]).sum(1) + n0 * off_arr[:, None]
    W_out = (skin.Wb[tri] * bary[:, :, None]).sum(1)
    if side is not None:
        mine, other = ("Left", "Right") if side > 0 else ("Right", "Left")
        for i, gn in enumerate(skin.groups):
            if gn.startswith(other) and (mine + gn[len(other):]) in skin.groups:
                W_out[:, skin.groups.index(mine + gn[len(other):])] += W_out[:, i]
                W_out[:, i] = 0.0

    kd_out = {}
    kb = body_obj.data.shape_keys.key_blocks if body_obj.data.shape_keys else None
    if kb:
        for k in kb[1:]:
            Pk = np.array([v.co for v in k.data], dtype=np.float64)
            Nk = tb.vnormals(Pk, skin.T)
            nk = _norm_rows((Nk[tri] * bary[:, :, None]).sum(1))
            Vk = (Pk[tri] * bary[:, :, None]).sum(1) + nk * off_arr[:, None]
            kd_out[k.name] = Vk - V0
    return V0, W_out, kd_out


def _skin_ray_ring(bvh_skin, C, side, s, ease, n_seg=22):
    """Sample radial skin ring around limb axis UpperArm->LowerArm->Hand cleanly via BVH."""
    sh = np.asarray(C.B["UpperArm"]) * np.array((side, 1.0, 1.0))
    el = np.asarray(C.B["LowerArm"]) * np.array((side, 1.0, 1.0))
    ha = np.asarray(C.B["Hand"]) * np.array((side, 1.0, 1.0))
    if s <= 0.5:
        t = s / 0.5
        c = sh + (el - sh) * t
        ax = (el - sh) / max(np.linalg.norm(el - sh), 1e-9)
    else:
        t = (s - 0.5) / 0.5
        c = el + (ha - el) * t
        ax = (ha - el) / max(np.linalg.norm(ha - el), 1e-9)
    up = np.array((0.0, 0.0, 1.0))
    b_dir = np.cross(ax, up)
    b_dir /= max(np.linalg.norm(b_dir), 1e-9)
    n0 = np.cross(b_dir, ax)
    ang = np.linspace(0.0, 2.0 * math.pi, n_seg, endpoint=False)
    ring = np.zeros((n_seg, 3), dtype=np.float64)
    for k, a in enumerate(ang):
        d = math.cos(a) * b_dir + math.sin(a) * n0
        hit = bvh_skin.ray_cast(Vector(c + d * 0.24), Vector(-d), 0.25)
        r_skin = max(0.025, (0.24 - hit[3]) if hit[0] is not None else 0.045)
        ring[k] = c + d * (r_skin + ease)
    return ring, c, ax


def _build_rolled_cuffs_and_bandages(host, skin, body_obj, rig, C):
    """Rolled elbow shirt cuffs bound to `host` + spiral linen forearm bandages bound to skin."""
    parts = []
    nf = host.ob.get("n_cuerpo", len(host.G0))
    P0 = host.G0[:nf]
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])

    bm = bmesh.new()
    bm.from_mesh(host.ob.data)
    bm.verts.ensure_lookup_table()
    bnd = [v.index for v in bm.verts if v.is_boundary and v.index < nf and abs(P0[v.index, 0]) > 0.30]
    bm.free()

    for side in (1.0, -1.0):
        tag = "L" if side > 0 else "R"
        el = np.asarray(C.B["LowerArm"]) * np.array((side, 1.0, 1.0))
        ha = np.asarray(C.B["Hand"]) * np.array((side, 1.0, 1.0))
        ax = (ha - el) / max(np.linalg.norm(ha - el), 1e-9)

        side_bnd = [vi for vi in bnd if P0[vi, 0] * side > 0.30]
        if len(side_bnd) >= 6:
            pts_lp = P0[side_bnd]
            c_lp = pts_lp.mean(axis=0)
            up = np.array((0.0, 0.0, 1.0))
            b_dir = np.cross(ax, up)
            b_dir /= max(np.linalg.norm(b_dir), 1e-9)
            n_dir = np.cross(b_dir, ax)
            ang_lp = np.arctan2((pts_lp - c_lp) @ n_dir, (pts_lp - c_lp) @ b_dir)
            pts_ord = pts_lp[np.argsort(ang_lp)]
            cd = _build_sewn_cord(host, pts_ord, SLEEVE_ROLLED_R, 0.0020, M_LINEN, "cuff", closed=True, n_sec=8)
            if cd:
                parts.append(cd)

        # Spiral forearm bandages
        n_strip = BANDAGE_TURNS * 14
        t_band = np.linspace(0.0, 1.0, n_strip)
        up = np.array((0.0, 0.0, 1.0))
        b_dir = np.cross(ax, up)
        b_dir /= max(np.linalg.norm(b_dir), 1e-9)
        n_dir = np.cross(b_dir, ax)
        G_band = np.zeros((3, n_strip, 3), dtype=np.float64)
        for k, tb_ in enumerate(t_band):
            sc = BANDAGE_S0 + (BANDAGE_S1 - BANDAGE_S0) * tb_
            ang = BANDAGE_TURNS * 2.0 * math.pi * tb_ + 0.12 * math.sin(7.0 * tb_)
            c_pos = el + (ha - el) * ((sc - 0.5) / 0.5)
            d = math.cos(ang) * b_dir + math.sin(ang) * n_dir
            hit = bvh_skin.ray_cast(Vector(c_pos + d * 0.20), Vector(-d), 0.21)
            r_skin = max(0.025, (0.20 - hit[3]) if hit[0] is not None else 0.038)
            r_b = r_skin + BANDAGE_EASE + 0.0004 * (k % 2)
            for wj, w_off in enumerate((-BANDAGE_W, 0.0, BANDAGE_W)):
                G_band[wj, k] = c_pos + ax * w_off + d * r_b

        vb_f, fb_f, uvb_f, _ = _build_sheet_panel(
            G_band, M_BANDAGE, back_mat=M_BANDAGE, rim_borders=(), thick=0.0012,
            ref_center=lambda c, el=el, ax=ax: el + ax * ((c - el) @ ax),
        )
        V0_b, W_b, kd_b = _skin_bary_bind_part(skin, body_obj, vb_f, off_n=0.0)
        parts.append(MeshPart("forearm_bandages_%s" % tag, vb_f, fb_f, uvb_f,
                              part_tag="bandages", weights=W_b, key_deltas=kd_b))
    return parts


def _build_sleeveless_rims_and_armlets(host, skin, body_obj, C):
    """Gold armhole trims on sleeveless bodice + sculpted gold upper armlets + leather/gold bracers."""
    parts = []
    nf = host.ob.get("n_cuerpo", len(host.G0))
    P0 = host.G0[:nf]
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])

    # 1. Flat sewn gold armhole trims on sleeveless bodice boundary
    bm = bmesh.new()
    bm.from_mesh(host.ob.data)
    bm.verts.ensure_lookup_table()
    arm_bnd = [
        v.index for v in bm.verts
        if v.is_boundary and v.index < nf and abs(P0[v.index, 0]) > 0.115 and P0[v.index, 2] > 1.24 and P0[v.index, 2] < 1.49
    ]
    bm.free()

    for side in (1.0, -1.0):
        tag = "L" if side > 0 else "R"
        sb = [vi for vi in arm_bnd if P0[vi, 0] * side > 0.115]
        if len(sb) >= 8:
            pts_lp = P0[sb]
            c_lp = pts_lp.mean(axis=0)
            ang_lp = np.arctan2(pts_lp[:, 2] - c_lp[2], -(pts_lp[:, 1] - c_lp[1]))
            pts_ord = pts_lp[np.argsort(ang_lp)]
            rb = _build_sewn_ribbon(host, pts_ord, 0.0055, 0.0012, -0.0002, M_GOLD_TRIM, "cuff", closed=True)
            if rb:
                parts.append(rb)

        # 2. Bare upper arm -> sculpted gold armlet + flame relief
        rings_armlet = []
        for s in np.linspace(ARMLET_S0, ARMLET_S1, 7):
            u = (s - ARMLET_S0) / (ARMLET_S1 - ARMLET_S0)
            ring, c_ax, ax = _skin_ray_ring(bvh_skin, C, side, s, ARMLET_EASE + 0.0020 * math.sin(math.pi * u))
            rings_armlet.append(ring)
        va, fa, uva, _ = _loft_rings(
            rings_armlet, M_GOLD, back_mat=M_GOLD_DARK, thick=ARMLET_THICK,
            ref_center=lambda c, sh=np.asarray(C.B["UpperArm"]) * (side, 1, 1), ax=ax: sh + ax * ((c - sh) @ ax),
        )
        V0_a, W_a, kd_a = _skin_bary_bind_part(skin, body_obj, va, off_n=0.0)
        parts.append(MeshPart("armlet_%s" % tag, va, fa, uva, part_tag="armlet", weights=W_a, key_deltas=kd_a))

        # Outer flame on armlet (pointing toward shoulder along -ax when arms hang down)
        mid_r = rings_armlet[3]
        out_idx = int(np.argmax(mid_r[:, 2]))
        p_fl = mid_r[out_idx]
        n_fl = _norm_rows((p_fl - mid_r.mean(axis=0)).reshape(1, 3))[0]
        fv, ff, fuv, _ = _flame_solid(p_fl, n_fl, -ax, 0.022, 0.012, 0.0025, M_GOLD)
        _, W_f, kd_f = _skin_bary_bind_part(skin, body_obj, fv, off_n=0.0)
        parts.append(MeshPart("armlet_flame_%s" % tag, fv, ff, fuv, rigid=True, part_tag="armlet",
                              weights=W_f, key_deltas=kd_f))

        # 3. Bare forearm -> white leather + gold trim bracer
        rings_br = []
        for s in np.linspace(BRACER_S0, BRACER_S1, 10):
            ring, _, ax_b = _skin_ray_ring(bvh_skin, C, side, s, BRACER_EASE)
            rings_br.append(ring)
        el = np.asarray(C.B["LowerArm"]) * np.array((side, 1.0, 1.0))
        vb, fb, uvb, _ = _loft_rings(
            rings_br, M_WHITE_LEA, back_mat=M_SOLE_LEA, thick=BRACER_THICK,
            ref_center=lambda c, el=el, ax_b=ax_b: el + ax_b * ((c - el) @ ax_b),
        )
        V0_b, W_b, kd_b = _skin_bary_bind_part(skin, body_obj, vb, off_n=0.0)
        parts.append(MeshPart("bracer_%s" % tag, vb, fb, uvb, part_tag="bracer", weights=W_b, key_deltas=kd_b))

        for r_edge in (rings_br[1], rings_br[-2]):
            bn = _norm_rows(r_edge - r_edge.mean(axis=0))
            tv, tf, tuv = _add_tube_ring_strip(r_edge, bn, 0.0022, M_GOLD, n_seg=8, closed_loop=True)
            _, W_t, kd_t = _skin_bary_bind_part(skin, body_obj, tv, off_n=0.0)
            parts.append(MeshPart("bracer_trim_%s" % tag, tv, tf, tuv, part_tag="bracer", weights=W_t, key_deltas=kd_t))
    return parts


# ------------------------------------------------------------------ corselet, stole, tabards, hangings, mantles

def _build_corselet_and_hangings(host, hm, skin, C, cfg):
    """Build fitted wide white-and-gold waist sash belt sewn onto habit (< 2.5 mm) & grounded hip hangings."""
    parts = []
    nu, nv = 52, 12
    ths = np.linspace(-math.pi, math.pi, nu, endpoint=False)
    P_grid = np.zeros((nu, nv, 3), dtype=np.float64)
    UV_grid = np.zeros((nu, nv, 2), dtype=np.float64)
    off_grid = np.zeros((nu, nv), dtype=np.float64)

    for i, th in enumerate(ths):
        dip = CORSET_DIP_Z * math.exp(-(th / 0.44) ** 2)
        zt = CORSET_Z1 + 0.004 * math.exp(-(th / 0.50) ** 2)
        zb = CORSET_Z0 - dip
        zs = np.linspace(zt, zb, nv)
        for j, z in enumerate(zs):
            d = Vector((math.sin(th), -math.cos(th), 0.0))
            o = Vector((TORSO_AX[0], TORSO_AX[1], float(z))) + d * 0.35
            hit = host.bvh.ray_cast(o, -d, 0.35)
            p_h = np.array(hit[0]) if hit[0] is not None else np.array((TORSO_AX[0] + 0.14 * d.x, TORSO_AX[1] + 0.14 * d.y, z))
            P_grid[i, j] = p_h
            # Fitted sash profile: hugs habit edges flush, gentle 2.4 mm crown in middle
            edge_arch = math.sin(math.pi * j / float(nv - 1)) ** 0.55
            off_grid[i, j] = -0.0002 if j in (0, nv - 1) else CORSET_EASE * edge_arch
            UV_grid[i, j] = (th * 0.14, z)

    V0_c, W_c, kd_c = host.bind(P_grid.reshape(-1, 3), off_grid.ravel())
    G_cors = V0_c.reshape(nu, nv, 3)

    # Outer sash belt faces: gold woven trim borders on top & bottom rows, luminous white leather/silk body
    belt_body_mat = M_WHITE_LEA if cfg["accent"] == "white_gold" else M_ACCENT
    faces_c = []
    for i in range(nu):
        ni = (i + 1) % nu
        for j in range(nv - 1):
            q = (i * nv + j, ni * nv + j, ni * nv + j + 1, i * nv + j + 1)
            is_trim = (j < CORSET_TRIM_ROWS) or (j >= nv - 1 - CORSET_TRIM_ROWS)
            faces_c.append((q, M_GOLD_TRIM if is_trim else belt_body_mat))
    faces_c = _ensure_outward(V0_c, faces_c, lambda c: np.array((TORSO_AX[0], TORSO_AX[1], c[2])))

    parts.append(MeshPart("corselet", V0_c, faces_c, UV_grid.reshape(-1, 2), part_tag="corselet",
                          weights=W_c, key_deltas=kd_c))

    # Build temporary HostSurface of the belt so cords & flame stay < 1.2 mm gap
    cors_tris, _ = _triangulate_faces(faces_c)
    cors_bvh = BVHTree.FromPolygons([tuple(p) for p in V0_c], [tuple(t) for t in cors_tris])
    N_cors = tb.vnormals(V0_c, cors_tris)

    def bind_on_corselet(P, off_n):
        tri, bary, _ = tb.bary_bind(P, V0_c, cors_tris)
        n_a = _norm_rows((N_cors[tri] * bary[:, :, None]).sum(1))
        off_a = np.broadcast_to(np.asarray(off_n, dtype=np.float64), (len(P),))
        V_out = (V0_c[tri] * bary[:, :, None]).sum(1) + n_a * off_a[:, None]
        W_out = (W_c[tri] * bary[:, :, None]).sum(1)
        kd_out = {}
        for kn in kd_c:
            V_k0 = V0_c + kd_c[kn]
            Nk = tb.vnormals(V_k0, cors_tris)
            nk_a = _norm_rows((Nk[tri] * bary[:, :, None]).sum(1))
            V_k = (V_k0[tri] * bary[:, :, None]).sum(1) + nk_a * off_a[:, None]
            kd_out[kn] = V_k - V_out
        return V_out, W_out, kd_out

    class _CorseletHost:
        pass
    ch = _CorseletHost()
    ch.G0 = V0_c
    ch.T = cors_tris
    ch.N0 = N_cors
    ch.bvh = cors_bvh
    ch.W = W_c
    ch.keys = {kn: (V0_c + kd_c[kn], tb.vnormals(V0_c + kd_c[kn], cors_tris)) for kn in kd_c}
    ch.bind = bind_on_corselet

    # Top and bottom gold piping cords framing the sash belt (< 1.5 mm gap)
    for row_idx in (1, nv - 2):
        cd = _build_sewn_cord(ch, G_cors[:, row_idx], CORSET_CORD_R, CORSET_CORD_OFF, M_GOLD,
                              "corselet_cord", closed=True, n_sec=8)
        if cd:
            parts.append(cd)

    # Central Sanctuary gold flame emblem on front of sash belt
    p_ctr = G_cors[nu // 2, nv // 2]
    fl_c = _build_sewn_flame(ch, p_ctr, CORSET_FLAME_H, CORSET_FLAME_W, tilt=0.0, mat=M_GOLD, part_tag="corselet_flame")
    parts.append(fl_c)

    # Hip hangings: continuous short overlapping chain/strap touching the belt (< 2 mm) down to book (-X) & lamp (+X)
    hang = cfg["hang"]
    hip_z_attach = CORSET_Z0 + HANG_ATTACH_DZ

    def _add_belt_stud_and_chain(th_a, p_end, w_mode, chain_tag):
        d_vec = Vector((math.sin(th_a), -math.cos(th_a), 0.0))
        hit_a = cors_bvh.ray_cast(Vector((TORSO_AX[0], TORSO_AX[1], hip_z_attach)) + d_vec * 0.35, -d_vec, 0.35)
        p_stud = np.array(hit_a[0]) if hit_a[0] is not None else G_cors[int((th_a + math.pi) / (2 * math.pi) * nu) % nu, nv - 2]
        out_v = np.array((d_vec.x, d_vec.y, 0.0))
        # Sewn gold attachment stud embedded directly into belt (< 1 mm gap)
        sv, sf, suv, _ = _flame_solid(p_stud - out_v * 0.0005, out_v, (0.0, 0.0, 1.0), 0.014, 0.012, 0.0032, M_GOLD)
        parts.append(MeshPart(chain_tag + "_stud", sv, sf, suv, rigid=True, weight_mode=w_mode, part_tag=chain_tag))
        # Continuous overlapping links from stud center into prop top ring
        p_top_link = p_stud + out_v * 0.0020 - np.array((0.0, 0.0, 0.003))
        span = float(np.linalg.norm(p_end - p_top_link))
        link_r = 0.0052
        n_l = max(4, int(math.ceil(span / (link_r * 1.15))))
        cv, cf, cuv = _chain_links(p_top_link, p_end, n_l, M_GOLD, link_r=link_r, wire_r=0.0018)
        parts.append(MeshPart(chain_tag, cv, cf, cuv, rigid=False, weight_mode=w_mode, part_tag=chain_tag))
        return p_stud, out_v

    # Prayer book on right outer-front hip (-X), lying snug against hip skirt
    bw, bd, bh = BOOK_SIZE
    out_r = np.array((math.sin(HANG_BOOK_TH), -math.cos(HANG_BOOK_TH), 0.0))
    r_book_skirt = _hm_r(hm, HANG_BOOK_TH, HANG_BOOK_Z)
    r_book_inner = r_book_skirt + HANG_BOOK_CLEAR
    bc = np.array((TORSO_AX[0] + out_r[0] * (r_book_inner + bw * 0.5),
                   TORSO_AX[1] + out_r[1] * (r_book_inner + bw * 0.5), HANG_BOOK_Z))
    p_book_ring = bc + np.array((0.0, 0.0, bh * 0.50 + 0.003))
    _add_belt_stud_and_chain(HANG_BOOK_TH, p_book_ring, "hip_R", "book_chain")

    up_r = np.array((0.0, 0.0, 1.0))
    fwd_r = np.cross(up_r, out_r)
    fwd_r /= max(np.linalg.norm(fwd_r), 1e-9)

    def _box(center, ux, uy, uz, sx, sy, sz, mat):
        corners = np.array([
            center + ux * (dx * sx) + uy * (dy * sy) + uz * (dz * sz)
            for dx in (-0.5, 0.5) for dy in (-0.5, 0.5) for dz in (-0.5, 0.5)
        ])
        faces = [
            ((0, 1, 3, 2), mat), ((4, 6, 7, 5), mat),
            ((0, 4, 5, 1), mat), ((2, 3, 7, 6), mat),
            ((0, 2, 6, 4), mat), ((1, 5, 7, 3), mat),
        ]
        faces = _ensure_outward(corners, faces, lambda c: center)
        return corners, faces, np.zeros((8, 2))

    vb1, fb1, uvb1 = _box(bc, out_r, fwd_r, up_r, bw, bd, bh, M_BOOK_COV)
    parts.append(MeshPart("prayer_book_cover", vb1, fb1, uvb1, rigid=True, weight_mode="hip_R", part_tag="book"))
    vb2, fb2, uvb2 = _box(bc - fwd_r * 0.004, out_r, fwd_r, up_r, bw * 0.72, bd * 0.94, bh * 0.92, M_PAGES)
    parts.append(MeshPart("prayer_book_pages", vb2, fb2, uvb2, rigid=True, weight_mode="hip_R", part_tag="book"))
    bfv, bff, bfuv, _ = _flame_solid(bc + out_r * (0.5 * bw + 0.0006), out_r, up_r, 0.038, 0.022, 0.0030, M_GOLD)
    parts.append(MeshPart("prayer_book_flame", bfv, bff, bfuv, rigid=True, weight_mode="hip_R", part_tag="book"))
    # Top suspension eyelet ring on book spine
    brv, brf, bruv, _ = _flame_solid(p_book_ring, out_r, up_r, 0.012, 0.010, 0.0035, M_GOLD)
    parts.append(MeshPart("prayer_book_ring", brv, brf, bruv, rigid=True, weight_mode="hip_R", part_tag="book"))

    if hang in ("lantern", "censer"):
        out_l = np.array((math.sin(HANG_LAMP_TH), -math.cos(HANG_LAMP_TH), 0.0))
        hz = HANG_LAMP_Z if hang == "lantern" else HANG_CENSER_Z
        r_lamp_skirt = _hm_r(hm, HANG_LAMP_TH, hz)
        r_lamp_ctr = r_lamp_skirt + HANG_LAMP_CLEAR + 0.032
        hang_l = np.array((TORSO_AX[0] + out_l[0] * r_lamp_ctr, TORSO_AX[1] + out_l[1] * r_lamp_ctr, hz))
        _add_belt_stud_and_chain(HANG_LAMP_TH, hang_l + np.array((0.0, 0.0, 0.070)), "hip_L", "lamp_chain")

        if hang == "lantern":
            h_ang = np.linspace(0.0, 2.0 * math.pi, 6, endpoint=False)
            profile = [
                (-0.068, 0.018), (-0.060, 0.032), (-0.052, 0.032),
                (0.034, 0.035), (0.044, 0.039), (0.068, 0.016), (0.078, 0.006),
            ]
            r_base = [[hang_l + np.array((r * math.cos(a), r * math.sin(a), z)) for a in h_ang] for z, r in profile[:3]]
            vlb, flb, uvlb, _ = _loft_rings(r_base, M_BRASS, cap_a=True, cap_b=True, ref_center=lambda c: hang_l)
            parts.append(MeshPart("lantern_base", vlb, flb, uvlb, rigid=True, weight_mode="hip_L", part_tag="lamp"))
            r_dome = [[hang_l + np.array((r * math.cos(a), r * math.sin(a), z)) for a in h_ang] for z, r in profile[3:]]
            vld, fld, uvld, _ = _loft_rings(r_dome, M_BRASS, cap_a=True, cap_b=True, ref_center=lambda c: hang_l + np.array((0, 0, 0.048)))
            parts.append(MeshPart("lantern_dome", vld, fld, uvld, rigid=True, weight_mode="hip_L", part_tag="lamp"))
            r_gl = [[hang_l + np.array((r * math.cos(a), r * math.sin(a), z)) for a in h_ang] for z, r in ((-0.052, 0.027), (0.034, 0.031))]
            vlg, flg, uvlg, _ = _loft_rings(r_gl, M_GLASS, cap_a=True, cap_b=True, ref_center=lambda c: hang_l)
            parts.append(MeshPart("lantern_glass", vlg, flg, uvlg, rigid=True, weight_mode="hip_L", part_tag="lamp"))
            for a in h_ang:
                pts_r = np.array([
                    hang_l + np.array((0.032 * math.cos(a), 0.032 * math.sin(a), -0.054)),
                    hang_l + np.array((0.036 * math.cos(a), 0.036 * math.sin(a), 0.038)),
                ])
                nr = np.tile(np.array((math.cos(a), math.sin(a), 0.0)), (2, 1))
                rv, rf, ruv = _add_tube_ring_strip(pts_r, nr, 0.0022, M_BRASS, n_seg=6)
                parts.append(MeshPart("lantern_rib", rv, rf, ruv, rigid=True, weight_mode="hip_L", part_tag="lamp"))
        else:
            c_ang = np.linspace(0.0, 2.0 * math.pi, 8, endpoint=False)
            c_prof = [(-0.070, 0.008), (-0.054, 0.026), (-0.020, 0.038), (0.005, 0.040),
                      (0.028, 0.034), (0.056, 0.016), (0.076, 0.006)]
            r_cen = [[hang_l + np.array((r * math.cos(a), r * math.sin(a), z)) for a in c_ang] for z, r in c_prof]
            vc_, fc_, uvc_, _ = _loft_rings(r_cen, M_BRASS, cap_a=True, cap_b=True, ref_center=lambda c: hang_l)
            parts.append(MeshPart("censer_body", vc_, fc_, uvc_, rigid=True, weight_mode="hip_L", part_tag="lamp"))
            r_emb = [[hang_l + np.array((r * math.cos(a), r * math.sin(a), z)) for a in c_ang] for z, r in ((-0.004, 0.042), (0.008, 0.042))]
            ve_, fe_, uve_, _ = _loft_rings(r_emb, M_GLASS, ref_center=lambda c: hang_l)
            parts.append(MeshPart("censer_embers", ve_, fe_, uve_, rigid=True, weight_mode="hip_L", part_tag="lamp"))

    return parts, G_cors, cors_tris


def _build_hang_map(skin, host, under_host=None):
    """Build cylindrical hanging shell map `R(z, theta)` over skin + habit skirt (+ under-tunic)."""
    pts = [tuple(p) for p in skin.P0]
    tris = [tuple(int(k) for k in t) for t in skin.T]
    off = len(pts)
    pts += [tuple(p) for p in host.G0]
    tris += [tuple(off + int(k) for k in t) for t in host.T]
    if under_host is not None:
        off2 = len(pts)
        pts += [tuple(p) for p in under_host.G0]
        tris += [tuple(off2 + int(k) for k in t) for t in under_host.T]
    bvh = BVHTree.FromPolygons(pts, tris)

    zs = np.arange(HANG_TOP_Z, HANG_BOT_Z - 1e-6, -HANG_DZ)
    ts = np.linspace(-math.pi, math.pi, HANG_NT, endpoint=False)
    R = np.zeros((len(zs), HANG_NT), dtype=np.float64)
    for zi, z in enumerate(zs):
        for ti, t in enumerate(ts):
            dv = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((TORSO_AX[0], TORSO_AX[1], float(z))) + dv * HANG_RAY_R, -dv, HANG_RAY_R)
            R[zi, ti] = (HANG_RAY_R - hit[3]) if hit[0] is not None else 0.0
        if zi > 0:
            R[zi] = np.maximum(R[zi], R[zi - 1] - HANG_CLOSE * HANG_DZ)
        for _ in range(10):
            R[zi] = np.maximum(R[zi], 0.5 * (np.roll(R[zi], 1) + np.roll(R[zi], -1)))
    return zs, ts, R


def _hm_r(hm, th, z):
    zs, ts, R = hm
    zi = int(np.clip(round((zs[0] - z) / HANG_DZ), 0, len(zs) - 1))
    return float(np.interp(_wrap_angle(th), ts, R[zi], period=2.0 * math.pi))


def _build_stole_tabard_sash(host, hm, skin, body_obj, cfg):
    """Build front/back tabards, upper+lower gold-edged stole, or crossed liturgical sash."""
    parts = []
    st = cfg["stole_tabard"]
    coat = cfg["coat"]
    torso_ref = lambda c: np.array((TORSO_AX[0], TORSO_AX[1], c[2]))

    # 1. Front & back tabards on hang_map
    if st in ("both", "tabard_only"):
        z_bot_f = TABARD_FRONT_BOT_SHORT if coat == "short" else TABARD_FRONT_BOT_LONG
        nu, nv = TABARD_NU, 30
        G_ft = np.zeros((nu, nv, 3), dtype=np.float64)
        uv_ft = np.zeros((nu, nv, 2), dtype=np.float64)
        fg_ft = np.zeros((nu, nv), dtype=np.float64)
        us = np.linspace(-1.0, 1.0, nu)
        vs = np.linspace(0.0, 1.0, nv)
        for j, v in enumerate(vs):
            for i, u in enumerate(us):
                tip_drop = TABARD_TIP_DROP * (1.0 - abs(u))
                z = _lerp(TABARD_TOP_Z, z_bot_f + TABARD_TIP_DROP - tip_drop, v)
                w = TABARD_FRONT_W * 0.5 * (1.0 + 0.08 * _sst(0.1, 0.7, v)) * (1.0 - 0.12 * _sst(0.75, 1.0, v))
                ease = _lerp(TABARD_EASE_TOP, TABARD_EASE_BOT, 1.0 - _sst(0.720, CORSET_Z0 + 0.005, z))
                r0 = _hm_r(hm, 0.0, z) + ease
                th = (u * w) / max(r0, 0.09)
                r = _hm_r(hm, th, z) + ease + 0.0020 * (1.0 - _sst(0.780, CORSET_Z0, z)) * math.cos(math.pi * u)
                G_ft[i, j] = (TORSO_AX[0] + r * math.sin(th), TORSO_AX[1] - r * math.cos(th), z)
                uv_ft[i, j] = (0.5 * (u + 1.0), 1.0 - v)
                fg_ft[i, j] = 1.0 - _sst(0.760, CORSET_Z0, z)

        vt, ft, uvt, frt = _build_sheet_panel(
            G_ft, M_TABARD_EMB, back_mat=M_SILK, uv=uv_ft, free_grid=fg_ft,
            rim_borders=("bot", "left", "right"), rim_mat=M_GOLD_TRIM, rim_r=RIM_RADIUS,
            thick=TABARD_THICK, ref_center=torso_ref, edge_mat_cols=1, edge_mat_rows_bot=1,
        )
        parts.append(MeshPart("tabard_front", vt, ft, uvt, frt, weight_mode="skirt", leg_bias=0.0,
                              part_tag="tabard_front"))

        # Shorter back tabard over back box pleats
        G_bt = np.zeros((13, 20, 3), dtype=np.float64)
        fg_bt = np.zeros((13, 20), dtype=np.float64)
        for j, v in enumerate(np.linspace(0.0, 1.0, 20)):
            for i, u in enumerate(np.linspace(-1.0, 1.0, 13)):
                tip_drop = 0.034 * (1.0 - abs(u))
                z = _lerp(TABARD_TOP_Z, TABARD_BACK_BOT + 0.034 - tip_drop, v)
                w = TABARD_BACK_W * 0.5 * (1.0 + 0.05 * v)
                ease = _lerp(TABARD_EASE_TOP, TABARD_EASE_BOT, 1.0 - _sst(0.740, CORSET_Z0 + 0.005, z))
                r0 = _hm_r(hm, math.pi, z) + ease
                th = math.pi + (u * w) / max(r0, 0.09)
                r = _hm_r(hm, th, z) + ease
                G_bt[i, j] = (TORSO_AX[0] + r * math.sin(th), TORSO_AX[1] - r * math.cos(th), z)
                fg_bt[i, j] = 1.0 - _sst(0.780, CORSET_Z0, z)
        vbt, fbt, uvbt, frbt = _build_sheet_panel(
            G_bt, M_ACCENT, back_mat=M_SILK, free_grid=fg_bt,
            rim_borders=("bot", "left", "right"), rim_mat=M_GOLD_TRIM, rim_r=RIM_RADIUS,
            thick=TABARD_THICK, ref_center=torso_ref, edge_mat_cols=1, edge_mat_rows_bot=1,
        )
        parts.append(MeshPart("tabard_back", vbt, fbt, uvbt, frbt, weight_mode="skirt", leg_bias=0.0,
                              part_tag="tabard_back"))

    # 2. Liturgical stole: upper band bound directly to bodice chest/neck + lower hanging tails on hang_map
    if st in ("both", "stole_only"):
        front_base_z = float(host.ob.get("collar_base_front_z", COLLAR_BASE_Z))
        for sx in (1.0, -1.0):
            tag = "L" if sx > 0 else "R"
            # Upper stole on bodice (from side/back of collar base down into sash belt top, clear of 7 flames)
            nu_u, nv_u = 9, 26
            P_up = np.zeros((nu_u, nv_u, 3), dtype=np.float64)
            off_up = np.zeros((nu_u, nv_u), dtype=np.float64)
            UV_up = np.zeros((nu_u, nv_u, 2), dtype=np.float64)
            us_u = np.linspace(-1.0, 1.0, nu_u)
            vs_u = np.linspace(0.0, 1.0, nv_u)
            for j, v in enumerate(vs_u):
                zc = _lerp(front_base_z + 0.004, CORSET_Z1 - 0.015, v)
                xc = sx * _lerp(STOLE_X_NECK, STOLE_X, _sst(0.0, 0.45, v))
                for i, u in enumerate(us_u):
                    xq = xc + u * 0.5 * STOLE_W
                    if v < 0.20:
                        th_q = sx * _lerp(math.pi * 0.82, 0.56, _sst(0.0, 0.20, v)) + u * 0.14
                        d = Vector((math.sin(th_q), -math.cos(th_q), 0.0))
                        hit = host.bvh.ray_cast(Vector((TORSO_AX[0], TORSO_AX[1], zc)) + d * 0.35, -d, 0.35)
                        P_up[i, j] = np.array(hit[0]) if hit[0] is not None else _ray_host_front(host, xq, zc)
                    else:
                        P_up[i, j] = _ray_host_front(host, xq, zc)
                    # Tuck cleanly inside belt top (`CORSET_Z1`, where sash belt is 2.4 mm proud)
                    tuck = 1.0 - _sst(CORSET_Z1 - 0.016, CORSET_Z1 + 0.012, zc)
                    off_up[i, j] = _lerp(STOLE_EASE_CHEST, 0.0008, tuck)
                    UV_up[i, j] = (0.5 * (u + 1.0) * STOLE_W, zc)

            V0_s, W_s, kd_s = host.bind(P_up.reshape(-1, 3), off_up.ravel())
            G_up = V0_s.reshape(nu_u, nv_u, 3)
            # Add thickness and gold edge bands along left & right edges
            tris_u = []
            for i in range(nu_u - 1):
                for j in range(nv_u - 1):
                    q = (i * nv_u + j, (i + 1) * nv_u + j, (i + 1) * nv_u + j + 1, i * nv_u + j + 1)
                    tris_u.append((q, M_GOLD_TRIM if i in (0, nu_u - 2) else M_ACCENT))
            tris_u = _ensure_outward(V0_s, tris_u, torso_ref)
            t_arr, _ = _triangulate_faces(tris_u)
            N_u = _per_vertex_normals(V0_s, t_arr)
            V_back = V0_s - N_u * (STOLE_THICK * 0.75)   # scalar thickness
            V_tot = np.vstack([V0_s, V_back])
            W_tot = np.vstack([W_s, W_s])
            kd_tot = {kn: np.vstack([kd_s[kn], kd_s[kn]]) for kn in kd_s}
            UV_tot = np.vstack([UV_up.reshape(-1, 2), UV_up.reshape(-1, 2)])
            o_u = len(V0_s)
            faces_u = list(tris_u) + [(tuple(o_u + k for k in reversed(q)), M_SILK) for q, _ in tris_u]
            # Side walls in gold trim
            for j in range(nv_u - 1):
                for i_edge in (0, nu_u - 1):
                    a, b = i_edge * nv_u + j, i_edge * nv_u + j + 1
                    qw = (a, b, o_u + b, o_u + a) if i_edge == 0 else (b, a, o_u + a, o_u + b)
                    faces_u.append((qw, M_GOLD_TRIM))
            parts.append(MeshPart("stole_upper_%s" % tag, V_tot, faces_u, UV_tot,
                                  part_tag="stole_upper", weights=W_tot, key_deltas=kd_tot))

            # Lower hanging stole tail (from inside sash belt bottom down to knee on hang_map, strictly single-leg!)
            nu_t, nv_t = 9, 24
            G_t = np.zeros((nu_t, nv_t, 3), dtype=np.float64)
            fg_t = np.zeros((nu_t, nv_t), dtype=np.float64)
            for j, v in enumerate(np.linspace(0.0, 1.0, nv_t)):
                for i, u in enumerate(np.linspace(-1.0, 1.0, nu_t)):
                    z_tip = STOLE_BOT_Z - 0.018 * u * sx
                    z = _lerp(TABARD_TOP_Z, z_tip, v)
                    ease = _lerp(TABARD_EASE_TOP, TABARD_EASE_BOT + 0.0045, 1.0 - _sst(0.720, CORSET_Z0 + 0.004, z))
                    r0 = _hm_r(hm, sx * 0.60, z) + ease
                    th = (sx * STOLE_X + u * 0.5 * STOLE_W) / max(r0, 0.09)
                    r = _hm_r(hm, th, z) + ease
                    G_t[i, j] = (TORSO_AX[0] + r * math.sin(th), TORSO_AX[1] - r * math.cos(th), z)
                    fg_t[i, j] = 0.85 * (1.0 - _sst(0.760, CORSET_Z0, z))

            vst, fst, uvst, frst = _build_sheet_panel(
                G_t, M_ACCENT, back_mat=M_SILK, free_grid=fg_t,
                rim_borders=("bot", "left", "right"), rim_mat=M_GOLD_TRIM, rim_r=RIM_RADIUS,
                thick=STOLE_THICK, ref_center=torso_ref, edge_mat_cols=1, edge_mat_rows_bot=1,
            )
            parts.append(MeshPart("stole_tail_%s" % tag, vst, fst, uvst, frst,
                                  weight_mode="skirt", leg_bias=sx, part_tag="stole_tail"))

    # 3. Crossed liturgical sash
    if st == "sash":
        nu_d, nv_d = 7, 36
        P_d = np.zeros((nu_d, nv_d, 3), dtype=np.float64)
        off_d = np.zeros((nu_d, nv_d), dtype=np.float64)
        UV_d = np.zeros((nu_d, nv_d, 2), dtype=np.float64)
        for j, t in enumerate(np.linspace(0.0, 1.0, nv_d)):
            if t <= 0.55:
                q = t / 0.55
                th_c = _lerp(0.80, -1.20, q)
                zc = _lerp(1.43, CORSET_Z0 + 0.04, q)
            else:
                q = (t - 0.55) / 0.45
                th_c = _lerp(-1.20, -math.pi * 1.15, q)
                zc = _lerp(CORSET_Z0 + 0.04, 1.43, q)
            for i, u in enumerate(np.linspace(-1.0, 1.0, nu_d)):
                z_i = zc + u * SASH_W * 0.36
                th_i = th_c + u * 0.16
                d = Vector((math.sin(th_i), -math.cos(th_i), 0.0))
                hit = host.bvh.ray_cast(Vector((TORSO_AX[0], TORSO_AX[1], z_i)) + d * 0.35, -d, 0.35)
                P_d[i, j] = np.array(hit[0]) if hit[0] is not None else _ray_host_front(host, 0.0, z_i)
                off_d[i, j] = SASH_EASE + (0.0030 if z_i < CORSET_Z1 + 0.01 else 0.0)
                UV_d[i, j] = (u * SASH_W, t)
        V0_d, W_d, kd_d = host.bind(P_d.reshape(-1, 3), off_d.ravel())
        tris_d = []
        for i in range(nu_d - 1):
            for j in range(nv_d - 1):
                q = (i * nv_d + j, (i + 1) * nv_d + j, (i + 1) * nv_d + j + 1, i * nv_d + j + 1)
                tris_d.append((q, M_GOLD_TRIM if i in (0, nu_d - 2) else M_ACCENT))
        tris_d = _ensure_outward(V0_d, tris_d, torso_ref)
        parts.append(MeshPart("crossed_sash", V0_d, tris_d, UV_d.reshape(-1, 2), part_tag="sash",
                              weights=W_d, key_deltas=kd_d))

        # Hanging hip sash tail on hang_map, strictly RightUpperLeg
        G_tl = np.zeros((7, 18, 3), dtype=np.float64)
        fg_tl = np.zeros((7, 18), dtype=np.float64)
        for j, v in enumerate(np.linspace(0.0, 1.0, 18)):
            for i, u in enumerate(np.linspace(-1.0, 1.0, 7)):
                zc = _lerp(TABARD_TOP_Z, SASH_TAIL_BOT - 0.015 * abs(u), v)
                ease = _lerp(TABARD_EASE_TOP, TABARD_EASE_BOT + 0.0040, 1.0 - _sst(0.720, CORSET_Z0 + 0.004, zc))
                th_i = SASH_TAIL_TH + (u * 0.036 + 0.015 * v) / max(_hm_r(hm, SASH_TAIL_TH, zc), 0.10)
                r = _hm_r(hm, th_i, zc) + ease
                G_tl[i, j] = (TORSO_AX[0] + r * math.sin(th_i), TORSO_AX[1] - r * math.cos(th_i), zc)
                fg_tl[i, j] = 1.0 - _sst(0.760, CORSET_Z0, zc)
        vt2, ft2, uvt2, frt2 = _build_sheet_panel(
            G_tl, M_ACCENT, back_mat=M_ACCENT_DARK, free_grid=fg_tl,
            rim_borders=("bot", "left", "right"), rim_mat=M_GOLD_TRIM, rim_r=RIM_RADIUS,
            thick=STOLE_THICK, ref_center=torso_ref, edge_mat_cols=1, edge_mat_rows_bot=1,
        )
        parts.append(MeshPart("sash_tail", vt2, ft2, uvt2, frt2, weight_mode="skirt", leg_bias=-1.0, part_tag="sash"))

        p_br = _ray_host_front(host, -0.02, 1.24)
        fl_s = _build_sewn_flame(host, p_br, 0.030, 0.020, tilt=0.0, mat=M_GOLD, part_tag="cape_brooch")
        parts.append(fl_s)

    return parts


def _build_mantle(host, body_obj, rig, skin, cfg):
    """Build shoulder_cape or left-shoulder (+X) half_cape over posed arms-down body + habit, unposed to T."""
    mantle = cfg["mantle"]
    if mantle == "none":
        return []
    parts = []

    # Pose body + habit to arms_down so shoulder capes drape smoothly over lowered arms without wings
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    be = body_obj.evaluated_get(dg)
    he = host.ob.evaluated_get(dg)
    b_me = be.to_mesh()
    h_me = he.to_mesh()
    b_me.calc_loop_triangles()
    h_me.calc_loop_triangles()
    P_b = np.array([v.co for v in b_me.vertices], dtype=np.float64)
    T_b = np.array([t.vertices[:] for t in b_me.loop_triangles], dtype=np.int32)
    P_h = np.array([v.co for v in h_me.vertices], dtype=np.float64)
    T_h = np.array([t.vertices[:] for t in h_me.loop_triangles], dtype=np.int32)
    be.to_mesh_clear()
    he.to_mesh_clear()

    # Keep only upper body/habit above waist for cape collision
    pts_all = [tuple(p) for p in P_b] + [tuple(p) for p in P_h]
    off_h = len(P_b)
    tris_all = [tuple(int(k) for k in t) for t in T_b if min(P_b[t, 2]) > 0.90]
    tris_all += [tuple(off_h + int(k) for k in t) for t in T_h if min(P_h[t, 2]) > 0.90]
    bvh_down = BVHTree.FromPolygons(pts_all, tris_all)

    M_bones = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()

    torso_ref = lambda c: np.array((TORSO_AX[0], TORSO_AX[1], c[2]))

    def sample_cape(ths, z_bot_fn, mat_out, mat_in, name_tag, free_max):
        nu, nv = len(ths), 18
        G_posed = np.zeros((nu, nv, 3), dtype=np.float64)
        fg = np.zeros((nu, nv), dtype=np.float64)
        for i, th in enumerate(ths):
            zt = COLLAR_BASE_Z + 0.008 + 0.006 * (1.0 - math.cos(th)) * 0.5
            zb = float(z_bot_fn(th))
            zs = np.linspace(zt, zb, nv)
            d = Vector((math.sin(th), -math.cos(th), 0.0))
            r_prev = 0.0
            for j, z in enumerate(zs):
                hit = bvh_down.ray_cast(Vector((TORSO_AX[0], TORSO_AX[1], float(z))) + d * 0.45, -d, 0.45)
                r_hit = (0.45 - hit[3]) if hit[0] is not None else r_prev
                r_hit = max(r_hit, r_prev - 0.004)
                r_prev = r_hit
                u_v = j / float(nv - 1)
                fold = 0.0055 * _sst(0.25, 1.0, u_v) * math.cos(8.0 * th)
                r = r_hit + CAPE_EASE + 0.014 * (u_v ** 1.2) + fold
                G_posed[i, j] = (TORSO_AX[0] + r * d.x, TORSO_AX[1] + r * d.y, z)
                fg[i, j] = free_max * _sst(0.25, 1.0, u_v)

        # Smooth slightly and verify clearance
        for _ in range(3):
            G_posed[1:-1, 1:-1] = 0.5 * G_posed[1:-1, 1:-1] + 0.125 * (
                G_posed[2:, 1:-1] + G_posed[:-2, 1:-1] + G_posed[1:-1, 2:] + G_posed[1:-1, :-2]
            )

        # Compute clean chest + upper-arm weights in posed space, then unpose to T-pose rest
        kd_p = KDTree(len(P_b))
        for idx_k, p in enumerate(P_b):
            kd_p.insert(p, idx_k)
        kd_p.balance()

        allow_names = {"UpperChest", "Chest", "Spine", "Neck", "LeftShoulder", "RightShoulder", "LeftUpperArm", "RightUpperArm"}
        allow_idx = np.array([k for k, g in enumerate(skin.groups) if g in allow_names], dtype=int)
        g_up = skin.groups.index("UpperChest")

        W_grid = np.zeros((nu, nv, len(skin.groups)), dtype=np.float64)
        for i in range(nu):
            for j in range(nv):
                u_v = j / float(nv - 1)
                acc = np.zeros(len(skin.groups), dtype=np.float64)
                for _, si, dist in kd_p.find_n(G_posed[i, j], 6):
                    acc += (1.0 / (dist + 0.012)) * skin.Wb[si]
                mask_a = np.zeros(len(skin.groups), dtype=bool)
                mask_a[allow_idx] = True
                acc *= mask_a
                # Fade arm influence down the cape so hem swings with chest/back
                for arm_g in ("LeftUpperArm", "RightUpperArm"):
                    if arm_g in skin.groups:
                        gi_a = skin.groups.index(arm_g)
                        drop = acc[gi_a] * _sst(0.15, 0.55, u_v) * 0.70
                        acc[gi_a] -= drop
                        acc[g_up] += drop
                s_tot = acc.sum()
                W_grid[i, j] = acc / s_tot if s_tot > 1e-9 else np.eye(1, len(skin.groups), g_up)[0]

        V_rest_grid = gu.unpose(G_posed.reshape(-1, 3), W_grid.reshape(-1, len(skin.groups)), M_bones).reshape(nu, nv, 3)
        V_m, F_m, UV_m, fr_m = _build_sheet_panel(
            V_rest_grid, mat_out, back_mat=mat_in, free_grid=fg,
            rim_borders=("bot", "left", "right"), rim_mat=M_GOLD_TRIM, rim_r=RIM_RADIUS,
            thick=CAPE_THICK, ref_center=torso_ref,
        )
        # Recompute weights for rim/back vertices from nearest grid point
        kd_g = KDTree(nu * nv)
        for idx_k, p in enumerate(V_rest_grid.reshape(-1, 3)):
            kd_g.insert(p, idx_k)
        kd_g.balance()
        W_flat = W_grid.reshape(-1, len(skin.groups))
        W_m = np.array([W_flat[kd_g.find(p)[1]] for p in V_m], dtype=np.float64)
        parts.append(MeshPart(name_tag, V_m, F_m, UV_m, fr_m, part_tag="mantle", weights=W_m))
        return V_rest_grid

    if mantle == "shoulder_cape":
        ths = np.linspace(0.24, 2.0 * math.pi - 0.24, 36)
        G_c = sample_cape(ths, lambda th: CAPE_SHOULDER_BOT - 0.040 * (1.0 - math.cos(th)) * 0.5,
                          M_LINEN, M_ACCENT_DARK, "shoulder_cape", 0.35)
        pL, pR = G_c[1, 5], G_c[-2, 5]
        pc = _ray_host_front(host, 0.0, float(0.5 * (pL[2] + pR[2]))) + np.array((0.0, -0.0025, 0.0))
        pts_cl = np.array([pL, 0.5 * (pL + pc), pc, 0.5 * (pc + pR), pR])
        cd_cl = _build_sewn_cord(host, pts_cl, 0.0022, 0.0012, M_GOLD, "cape_brooch", closed=False, n_sec=8)
        if cd_cl:
            parts.append(cd_cl)
        parts.append(_build_sewn_flame(host, pc, 0.024, 0.015, tilt=0.0, mat=M_GOLD, part_tag="cape_brooch"))
    elif mantle == "half_cape":
        ths = np.linspace(0.18, 2.82, 28)
        G_c = sample_cape(ths, lambda th: 1.15 - 0.21 * math.sin(math.pi * (th - 0.18) / (2.82 - 0.18)) ** 0.85,
                          M_ACCENT, M_ACCENT_DARK, "half_cape_L", 0.72)
        p_br = G_c[2, 5]
        p_rt = _ray_host_front(host, -0.085, float(p_br[2]) + 0.010)
        mid = 0.5 * (p_br + p_rt)
        pts_st = np.array([p_br, 0.5 * (p_br + mid), mid, 0.5 * (mid + p_rt), p_rt])
        cd_st = _build_sewn_cord(host, pts_st, 0.0020, 0.0011, M_GOLD, "cape_brooch", closed=False, n_sec=8)
        if cd_st:
            parts.append(cd_st)
        parts.append(_build_sewn_flame(host, p_br, 0.025, 0.015, tilt=0.0, mat=M_GOLD, part_tag="cape_brooch"))
    return parts


# ------------------------------------------------------------------ fixed pieces: gloves & boots

def build_gloves(skin, body_obj, C):
    """Fixed piece `custodia_guantes_m`: silk articulated 5-finger gloves, pintuck stitches,
    wrist/knuckle wrinkles, gold wrist band, flame stud, and 7 gold prayer beads on left wrist."""
    parts = []
    hand_groups = ("Hand", "ThumbProximal", "ThumbIntermediate", "ThumbDistal",
                   "IndexProximal", "IndexIntermediate", "IndexDistal",
                   "MiddleProximal", "MiddleIntermediate", "MiddleDistal",
                   "RingProximal", "RingIntermediate", "RingDistal",
                   "LittleProximal", "LittleIntermediate", "LittleDistal")
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    N_skin = tb.vnormals(skin.P0, skin.T)

    for side in (1.0, -1.0):
        tag = "L" if side > 0 else "R"
        pfx = "Left" if side > 0 else "Right"
        el = np.asarray(C.B["LowerArm"]) * np.array((side, 1.0, 1.0))
        ha = np.asarray(C.B["Hand"]) * np.array((side, 1.0, 1.0))
        ax = (ha - el) / max(np.linalg.norm(ha - el), 1e-9)
        hand_len = np.linalg.norm(ha - el)

        valid_g = {pfx + g for g in hand_groups} | {pfx + "LowerArm"}
        arm_mask = _skin_region(skin, valid_g)
        s_proj = ((skin.P0 - el) @ ax) / max(hand_len, 1e-9) * 0.5 + 0.5
        vert_keep = arm_mask & (s_proj >= GLOVE_WRIST_S - 0.015) & ((skin.P0[:, 0] * side) > ha[0] * side - 0.080)

        old_to_new = {}
        new_V, new_N, new_s, hand_tris = [], [], [], []
        for f in skin.T:
            if all(vert_keep[vi] for vi in f):
                tri = []
                for vi in f:
                    if vi not in old_to_new:
                        old_to_new[vi] = len(new_V)
                        new_V.append(skin.P0[vi].copy())
                        new_N.append(N_skin[vi].copy())
                        new_s.append(s_proj[vi])
                    tri.append(old_to_new[vi])
                hand_tris.append(tuple(tri))

        V_g = np.asarray(new_V, dtype=np.float64)
        N_g = _norm_rows(np.asarray(new_N, dtype=np.float64))
        s_g = np.asarray(new_s, dtype=np.float64)

        wrinkle_wrist = 0.00055 * np.sin((s_g - 0.95) * 190.0) * np.exp(-((s_g - 0.95) / 0.035) ** 2)
        wrinkle_knuck = 0.00050 * np.sin((s_g - 1.16) * 210.0) * np.exp(-((s_g - 1.16) / 0.030) ** 2)
        dorsum = _sst(0.98, 1.03, s_g) * (1.0 - _sst(1.13, 1.19, s_g)) * _sst(0.0, 0.5, N_g[:, 2])
        y_off = V_g[:, 1] - ha[1]
        pintuck = 0.00085 * dorsum * np.sum([np.exp(-((y_off - yc) / 0.0032) ** 2) for yc in (-0.016, 0.0, 0.016)], axis=0)
        V_g = V_g + N_g * (GLOVE_EASE + wrinkle_wrist + wrinkle_knuck + pintuck)[:, None]
        uv_g = np.stack([s_g * 0.35, V_g[:, 1] * 1.4], axis=1)
        faces_g = [(t, M_GLOVE_SILK) for t in hand_tris]
        _, W_gh, kd_gh = _skin_bary_bind_part(skin, body_obj, V_g, off_n=0.0)
        parts.append(MeshPart("glove_hand_%s" % tag, V_g, faces_g, uv_g, weight_mode="glove",
                              side=side, part_tag="glove", weights=W_gh, key_deltas=kd_gh))

        # Flared wrist cuff + gold trim edge
        rings_c = [_skin_ray_ring(bvh_skin, C, side, s, GLOVE_EASE + 0.0020 + 0.0036 * _sst(GLOVE_WRIST_S, GLOVE_CUFF_S, s), n_seg=18)[0]
                   for s in np.linspace(GLOVE_CUFF_S, GLOVE_WRIST_S + 0.008, 6)]
        vc, fc, uvc, _ = _loft_rings(rings_c, M_GLOVE_SILK, back_mat=M_SILK, thick=0.0018,
                                     ref_center=lambda c, el=el, ax=ax: el + ax * ((c - el) @ ax))
        _, W_gc, kd_gc = _skin_bary_bind_part(skin, body_obj, vc, off_n=0.0)
        parts.append(MeshPart("glove_cuff_%s" % tag, vc, fc, uvc, weight_mode="glove",
                              side=side, part_tag="glove", weights=W_gc, key_deltas=kd_gc))

        bn = _norm_rows(rings_c[0] - rings_c[0].mean(axis=0))
        trv, trf, truv = _add_tube_ring_strip(rings_c[0], bn, 0.0018, M_GOLD_TRIM, n_seg=8, closed_loop=True)
        _, W_gt, kd_gt = _skin_bary_bind_part(skin, body_obj, trv, off_n=0.0)
        parts.append(MeshPart("glove_cuff_trim_%s" % tag, trv, trf, truv, weight_mode="glove",
                              side=side, part_tag="glove_band", weights=W_gt, key_deltas=kd_gt))

        # Gold wrist band + flush dorsal flame stud
        r_band = [_skin_ray_ring(bvh_skin, C, side, s, GLOVE_EASE + 0.0032, n_seg=18)[0]
                  for s in (GLOVE_BAND_S0, GLOVE_BAND_S1)]
        vb, fb, uvb, _ = _loft_rings(r_band, M_GOLD, back_mat=M_GOLD_DARK, thick=0.0014,
                                     ref_center=lambda c, el=el, ax=ax: el + ax * ((c - el) @ ax))
        _, W_gb, kd_gb = _skin_bary_bind_part(skin, body_obj, vb, off_n=0.0)
        parts.append(MeshPart("glove_wrist_band_%s" % tag, vb, fb, uvb, weight_mode="glove",
                              side=side, part_tag="glove_band", weights=W_gb, key_deltas=kd_gb))

        top_idx = int(np.argmax(r_band[0][:, 2]))
        p_stud = 0.5 * (r_band[0][top_idx] + r_band[1][top_idx]) - np.array((0.0, 0.0, 0.0004))
        fv, ff, fuv, _ = _flame_solid(p_stud, (0.0, 0.0, 1.0), ax, 0.015, 0.009, 0.0018, M_GOLD)
        _, W_gf, kd_gf = _skin_bary_bind_part(skin, body_obj, fv, off_n=0.0)
        parts.append(MeshPart("glove_flame_%s" % tag, fv, ff, fuv, rigid=True, weight_mode="glove",
                              side=side, part_tag="glove_flame", weights=W_gf, key_deltas=kd_gf))

        # Left wrist prayer beads seated right on wrist band/cord (< 2 mm gap)
        if side > 0:
            ring_b, _, _ = _skin_ray_ring(bvh_skin, C, side, GLOVE_BEADS_S, GLOVE_EASE + 0.0044, n_seg=GLOVE_BEADS_N * 2)
            bn_b = _norm_rows(ring_b - ring_b.mean(axis=0))
            cv_b, cf_b, cuv_b = _add_tube_ring_strip(ring_b, bn_b, 0.0012, M_GOLD_DARK, n_seg=6, closed_loop=True)
            _, W_bc, kd_bc = _skin_bary_bind_part(skin, body_obj, cv_b, off_n=0.0)
            parts.append(MeshPart("prayer_bead_cord", cv_b, cf_b, cuv_b, weight_mode="glove",
                                  side=side, part_tag="prayer_beads", weights=W_bc, key_deltas=kd_bc))
            for bi in range(GLOVE_BEADS_N):
                c_b = ring_b[bi * 2]
                rings_sp = []
                for phi in np.linspace(-0.46 * math.pi, 0.46 * math.pi, 5):
                    rr = GLOVE_BEAD_R * math.cos(phi)
                    zz = GLOVE_BEAD_R * math.sin(phi)
                    rings_sp.append([c_b + np.array((rr * math.cos(a), rr * math.sin(a), zz))
                                     for a in np.linspace(0.0, 2.0 * math.pi, 8, endpoint=False)])
                vbd, fbd, uvbd, _ = _loft_rings(rings_sp, M_GOLD, cap_a=True, cap_b=True, ref_center=lambda c, c_b=c_b: c_b)
                _, W_bd, kd_bd = _skin_bary_bind_part(skin, body_obj, vbd, off_n=0.0)
                parts.append(MeshPart("prayer_bead_%d" % bi, vbd, fbd, uvbd, rigid=True, weight_mode="glove",
                                      side=side, part_tag="prayer_beads", weights=W_bd, key_deltas=kd_bd))

    return parts


def build_boots(skin, body_obj, C):
    """Fixed piece `custodia_botas_m`: lasted white leather boots (per-side BVH, zero cross-leg hits),
    brown welt/sole, gold toe cap, folded white cuff with gold cord/brass buckle, and 100% LowerLeg gold knee cops."""
    parts = []
    leg_groups = {"LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg",
                  "LeftFoot", "RightFoot", "LeftToes", "RightToes"}
    leg_mask = _skin_region(skin, leg_groups)

    # Temporarily configure guerrero_oso shoemaker's last for male proportions
    keep_last = gu.LAST
    gu.LAST = dict(
        top=BOOT_LAST_TOP,
        pivot=(BOOT_LAST_PIVOT_DY, float(C.B["Foot"][2]) + BOOT_LAST_PIVOT_DZ),
        ease=BOOT_LAST_EASE, nt=32, shaft=9, fan=15, vamp=10, toe=10, cap=0.064,
    )
    try:
        for side in (1.0, -1.0):
            tag = "L" if side > 0 else "R"
            pfx = "Left" if side > 0 else "Right"
            side_tri_mask = (skin.P0[skin.T][:, :, 0] * side > 0.002).all(1) & (skin.wleg[skin.T] > 0.40).all(1)
            side_tris = skin.T[side_tri_mask] if side_tri_mask.any() else skin.T
            bvh_side = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in side_tris])
            N_side = tb.vnormals(skin.P0, side_tris)

            side_pts = skin.P0[leg_mask & (skin.P0[:, 0] * side > 0.005)]
            z_foot_min = float(side_pts[:, 2].min()) if len(side_pts) else 0.0
            cx_ankle = float(side_pts[side_pts[:, 2] < 0.16, 0].mean())
            cy_ankle = float(side_pts[side_pts[:, 2] < 0.16, 1].mean())

            # 1. Lasted lower boot + toe cap + ankle strap/button + welt + sole + heel (strictly THIS side!)
            G, N_g, k0, k1 = gu.last_grid(C, skin, side)
            ns, nt = G.shape[:2]

            def _bind_side_part(name_p, V_in, F_in, uv_in=None, rigid=False, part_tag="boot_upper"):
                # Enforce skin clearance strictly against bvh_side so no vertex starts under foot skin
                V_clr = np.asarray(V_in, dtype=np.float64).copy()
                if part_tag != "boot_sole":
                    for vi in range(len(V_clr)):
                        loc, _, fi, _ = bvh_side.find_nearest(Vector(V_clr[vi]), 0.04)
                        if loc is not None:
                            loc_a = np.array(loc)
                            nn = _norm_rows(N_side[side_tris[fi]].sum(0).reshape(1, 3))[0]
                            sd = float((V_clr[vi] - loc_a) @ nn)
                            if sd < 0.0028:
                                V_clr[vi] += nn * (0.0028 - sd)
                _, W_p, kd_p = _skin_bary_bind_part(skin, body_obj, V_clr, off_n=0.0, side=side)
                if uv_in is None:
                    uv_in = V_clr[:, [0, 2]]
                parts.append(MeshPart(name_p, V_clr, F_in, uv_in, rigid=rigid, weight_mode="boot",
                                      side=side, part_tag=part_tag, weights=W_p, key_deltas=kd_p))

            # 1a. Lasted boot upper (white leather)
            tip = G[-1].mean(0) + np.array((0.0, -0.0006, 0.0))
            V_up = np.vstack([G.reshape(-1, 3), tip.reshape(1, 3)])
            N_up = N_g.reshape(-1, 3)
            F_up = []
            for j in range(ns - 1):
                for k in range(nt):
                    q = (j * nt + k, j * nt + (k + 1) % nt, (j + 1) * nt + (k + 1) % nt, (j + 1) * nt + k)
                    n_q = N_up[j * nt + k] + N_up[(j + 1) * nt + (k + 1) % nt]
                    if np.cross(V_up[q[2]] - V_up[q[0]], V_up[q[3]] - V_up[q[1]]) @ n_q < 0:
                        q = q[::-1]
                    F_up.append((q, M_WHITE_LEA))
            o_last = (ns - 1) * nt
            ti_last = len(V_up) - 1
            for k in range(nt):
                q = (o_last + k, o_last + (k + 1) % nt, ti_last)
                if np.cross(V_up[q[1]] - V_up[q[0]], V_up[q[2]] - V_up[q[0]])[1] > 0:
                    q = q[::-1]
                F_up.append((q, M_WHITE_LEA))
            _bind_side_part("boot_lower_%s" % tag, V_up, F_up, part_tag="boot_upper")

            # 1b. Gold toe cap over front toe box (M_GOLD)
            ycap = float(G[:, :, 1].min()) + gu.LAST["cap"]
            kc = next((k for k in range(k1, ns) if G[k, nt // 2, 1] < ycap), max(k1, ns - 6))
            if kc < ns - 1:
                tc_rows = [G[max(0, kc - 1)] - N_g[max(0, kc - 1)] * 0.0012,
                           G[kc] + N_g[kc] * 0.0016] + [G[k] + N_g[k] * 0.0024 for k in range(kc, ns)]
                if len(tc_rows) > 2:
                    tc_rows[2] = tc_rows[2] + (G[min(ns - 1, kc + 1)] - G[kc]) * 0.16
                for q in tc_rows:
                    q[:, :2] += (np.array((G[k1:, :, 0].mean(), ycap)) - q[:, :2]) * (0.16 * (1.0 - _sst(0.0020, 0.0065, q[:, 2])))[:, None]
                V_tc = np.vstack([np.concatenate(tc_rows), (tip + np.array((0.0, -0.0022, 0.0))).reshape(1, 3)])
                F_tc = []
                n_tc = len(tc_rows)
                for j in range(n_tc - 1):
                    for k in range(nt):
                        q = (j * nt + k, j * nt + (k + 1) % nt, (j + 1) * nt + (k + 1) % nt, (j + 1) * nt + k)
                        n_q = N_g[min(ns - 1, kc + j)][k]
                        if np.cross(V_tc[q[2]] - V_tc[q[0]], V_tc[q[3]] - V_tc[q[1]]) @ n_q < 0:
                            q = q[::-1]
                        F_tc.append((q, M_GOLD))
                o_tc = (n_tc - 1) * nt
                ti_tc = len(V_tc) - 1
                for k in range(nt):
                    q = (o_tc + k, o_tc + (k + 1) % nt, ti_tc)
                    if np.cross(V_tc[q[1]] - V_tc[q[0]], V_tc[q[2]] - V_tc[q[0]])[1] > 0:
                        q = q[::-1]
                    F_tc.append((q, M_GOLD))
                _bind_side_part("boot_toe_cap_%s" % tag, V_tc, F_tc, part_tag="boot_toe_cap")

            # 1c. Ankle gold trim strap + outer brass disc button
            s0 = max(1, int(k0 - 1))
            g_st = 0.8 * G[s0] + 0.2 * G[min(ns - 1, s0 + 1)]
            n_st = _norm_rows(0.8 * N_g[s0] + 0.2 * N_g[min(ns - 1, s0 + 1)])
            al_st = _norm_rows(G[min(ns - 1, s0 + 1)] - G[s0])
            st_rows = [g_st + al_st * (u * 0.015) + n_st * h
                       for u, h in ((-0.5, -0.0006), (-0.5, 0.0026), (-0.36, 0.0036), (0.36, 0.0036), (0.5, 0.0026), (0.5, -0.0006))]
            V_as, F_as, UV_as, _ = _loft_rings(
                st_rows, M_GOLD_TRIM, closed_u=True,
                ref_center=lambda c, cx=cx_ankle, cy=cy_ankle: np.array((cx, cy, c[2])),
            )
            _bind_side_part("boot_ankle_strap_%s" % tag, V_as, F_as, UV_as, part_tag="boot_upper")

            j_btn = int(np.argmax(g_st[:, 0] * side))
            vb, fb_list = gu.disc(
                g_st[j_btn] + n_st[j_btn] * 0.0028, n_st[j_btn],
                ((0.010, 0.0), (0.010, 0.0024), (0.0085, 0.0038), (0.0055, 0.0032), (0.0018, 0.0046)), 14, M_BRASS,
            )
            _bind_side_part("boot_ankle_btn_%s" % tag, np.asarray(vb, dtype=np.float64), fb_list, part_tag="boot_upper")

            # 1d. Clean grounded welt + sole + heel strictly below foot bottom (z_foot_min)
            z_sole_shift = min(0.0, z_foot_min - 0.0025)
            sole_cfg = gu.SOLE
            F3 = np.array(
                [(i * nt + k, i * nt + (k + 1) % nt, (i + 1) * nt + (k + 1) % nt) for i in range(ns - 1) for k in range(nt)]
                + [(i * nt + k, (i + 1) * nt + (k + 1) % nt, (i + 1) * nt + k) for i in range(ns - 1) for k in range(nt)],
                dtype=np.int32,
            )
            G_flat = G.reshape(-1, 3)
            z_low = max(float(G_flat[:, 2].min()) + 0.004, 0.008)
            Qs = [gu.cut_points(G_flat, F3, np.array((0.0, 0.0, zc)), np.array((0.0, 0.0, 1.0)))[:, :2]
                  for zc in (z_low, z_low + 0.006, z_low + 0.012, z_low + 0.020, z_low + 0.028)]
            Qs = [q for q in Qs if len(q) >= 4]
            c2 = (Qs[0].min(0) + Qs[0].max(0)) * 0.5
            na = 44
            A_s = np.linspace(-math.pi, math.pi, na, endpoint=False)
            U_s = np.stack([np.sin(A_s), -np.cos(A_s)], 1)
            R_s = np.zeros(na)
            for Q_s in Qs:
                a_q = np.arctan2(Q_s[:, 0] - c2[0], -(Q_s[:, 1] - c2[1]))
                r_q = np.linalg.norm(Q_s - c2, axis=1)
                o_q = np.argsort(a_q)
                R_s = np.maximum(R_s, np.interp(A_s, a_q[o_q], r_q[o_q], period=2.0 * math.pi))
            for _ in range(2):
                R_s = 0.5 * R_s + 0.25 * (np.roll(R_s, 1) + np.roll(R_s, -1))
            ring0 = c2 + U_s * R_s[:, None]
            y0_s, y1_s = ring0[:, 1].max(), ring0[:, 1].min()
            v_s = (y0_s - ring0[:, 1]) / max(y0_s - y1_s, 1e-4)
            zb_s = _lerp(sole_cfg["arch"], sole_cfg["ball"], _sst(0.36, 0.56, v_s)) + sole_cfg["spring"] * _sst(0.80, 1.0, v_s) ** 2 + z_sole_shift
            mid_s = lambda p, c2=c2, y1_s=y1_s, y0_s=y0_s, z_off=z_sole_shift: np.array((c2[0], min(max(p[1], y1_s + 0.035), y0_s - 0.030), -0.003 + z_off))

            welt_rows = ((0.0085, -0.0012),) + tuple(sole_cfg["welt"][1:])
            sole_rings_def = {
                "welt": (M_SOLE_LEA, [(np.full(na, z + z_sole_shift), o_) for z, o_ in welt_rows]),
                "sole": (M_SOLE_LEA, [(np.full(na, sole_cfg["sole"][0][0] + z_sole_shift), sole_cfg["sole"][0][1])]
                         + [(zb_s + z, o_) for z, o_ in sole_cfg["sole"][1:]]),
            }
            for s_key, (s_mat, s_rings) in sole_rings_def.items():
                V_sl = np.concatenate([np.column_stack([c2 + U_s * (R_s + o_)[:, None], zr]) for zr, o_ in s_rings])
                m_sr = len(s_rings)
                F_sl = _ensure_outward(
                    V_sl,
                    [((j * na + k, j * na + (k + 1) % na, (j + 1) * na + (k + 1) % na, (j + 1) * na + k), s_mat)
                     for j in range(m_sr - 1) for k in range(na)],
                    mid_s,
                )
                _bind_side_part("boot_%s_%s" % (s_key, tag), V_sl, F_sl, part_tag="boot_sole")
                if s_key == "sole":
                    h_na = na // 2
                    q_bot = [(k, k + 1, na - k - 1, na - k) for k in range(1, h_na - 1)] + [(0, 1, na - 1), (h_na - 1, h_na, h_na + 1)]
                    V_sb = V_sl[-na:]
                    F_sb = _ensure_outward(V_sb, [(q, M_SOLE_LEA) for q in q_bot], lambda p: p + np.array((0.0, 0.0, 0.01)))
                    _bind_side_part("boot_sole_bot_%s" % tag, V_sb, F_sb, part_tag="boot_sole")

            # Heel block
            hx = sorted(np.where(ring0[:, 1] >= y0_s - sole_cfg["back"])[0],
                        key=lambda k: math.remainder(A_s[k] - math.pi, 2.0 * math.pi))
            if len(hx) >= 4:
                m_h = len(hx)
                V_hl = np.concatenate([
                    np.column_stack([c2 + U_s[hx] * (R_s[hx] + o_)[:, None], np.full(m_h, zr + z_sole_shift)])
                    for zr, o_ in ((sole_cfg["arch"] + 0.004, 0.0020), (sole_cfg["heel"] + 0.0012, 0.0004), (sole_cfg["heel"], -0.0010))
                ])
                F_hl = [((j * m_h + k, j * m_h + k + 1, (j + 1) * m_h + k + 1, (j + 1) * m_h + k), M_SOLE_LEA)
                        for j in range(2) for k in range(m_h - 1)]
                F_hl += [((j * m_h + m_h - 1, j * m_h, (j + 1) * m_h, (j + 1) * m_h + m_h - 1), M_SOLE_LEA) for j in range(2)]
                F_hl += [((2 * m_h + k, 2 * m_h + k + 1, 2 * m_h + m_h - 2 - k, 2 * m_h + m_h - 1 - k), M_SOLE_LEA)
                         for k in range((m_h - 1) // 2)]
                hc = np.array((*ring0[hx].mean(0), 0.5 * (sole_cfg["arch"] + sole_cfg["heel"]) + z_sole_shift))
                F_hl = _ensure_outward(V_hl, [(tuple(dict.fromkeys(q)), m) for q, m in F_hl if len(dict.fromkeys(q)) >= 3],
                                       lambda p, hc=hc: hc)
                _bind_side_part("boot_heel_%s" % tag, V_hl, F_hl, part_tag="boot_sole")

            # 2. Tall white-leather shaft + folded cuff (outward raycast from leg axis against bvh_side!)
            F_b, K_b = C.B["Foot"], C.B["LowerLeg"]
            n_ring = 32
            zs_sh = np.linspace(BOOT_TOP_Z, BOOT_SHAFT_Z0, 18)
            ang_sh = np.linspace(-math.pi, math.pi, n_ring, endpoint=False)
            R_sh = np.zeros((len(zs_sh), n_ring), dtype=np.float64)
            axes_sh = []
            for zi, z in enumerate(zs_sh):
                u_leg = np.clip((z - F_b[2]) / max(K_b[2] - F_b[2], 1e-4), 0.0, 1.0)
                p_ax, _ = cl.limb_point(C, "Foot", "LowerLeg", float(u_leg), side)
                axes_sh.append(np.asarray(p_ax, dtype=np.float64))
                for ai, a in enumerate(ang_sh):
                    d = Vector((math.sin(a), -math.cos(a), 0.0))
                    # Raycast OUTWARD from bone axis inside THIS side's leg only -> zero cross-leg hits!
                    hit_out = bvh_side.ray_cast(Vector(p_ax), d, 0.14)
                    if hit_out[0] is not None:
                        r_s = hit_out[3]
                    else:
                        hit_in = bvh_side.ray_cast(Vector(p_ax) + d * 0.14, -d, 0.15)
                        r_s = (0.14 - hit_in[3]) if hit_in[0] is not None else 0.052
                    R_sh[zi, ai] = max(0.036, r_s)
            for _ in range(3):
                R_sh = 0.5 * R_sh + 0.25 * (np.roll(R_sh, 1, 1) + np.roll(R_sh, -1, 1))

            rings_shaft = []
            for zi, z in enumerate(zs_sh):
                crease = 0.0016 * math.sin((z - 0.21) * 95.0) * math.exp(-((z - 0.23) / 0.030) ** 2)
                cuff = (BOOT_CUFF_EASE - EASE_BOOT) * _sst(BOOT_CUFF_Z - 0.015, BOOT_CUFF_Z + 0.008, z)
                p_ax = axes_sh[zi]
                ring = [p_ax + np.array((math.sin(a), -math.cos(a), 0.0)) * (R_sh[zi, ai] + EASE_BOOT + cuff + crease)
                        for ai, a in enumerate(ang_sh)]
                rings_shaft.append(ring)

            # White leather inner cuff lining (never M_SOLE_LEA!) so no dark shards show at boot top
            vsh, fsh, uvsh, _ = _loft_rings(
                rings_shaft, M_WHITE_LEA, back_mat=M_WHITE_LEA, thick=0.0022,
                ref_center=lambda c, axes_sh=axes_sh, zs_sh=zs_sh: axes_sh[int(np.argmin(np.abs(zs_sh - c[2])))],
            )
            _bind_side_part("boot_shaft_%s" % tag, vsh, fsh, uvsh, part_tag="boot_upper")

            # Folded top gold trim cuff band + cord + brass outer buckle
            cuff_band = [
                [p + np.array((math.sin(a), -math.cos(a), 0.0)) * 0.0012 for a, p in zip(ang_sh, rings_shaft[0])],
                [p + np.array((math.sin(a), -math.cos(a), 0.0)) * 0.0012 for a, p in zip(ang_sh, rings_shaft[1])],
            ]
            vcf, fcf, uvcf, _ = _loft_rings(
                cuff_band, M_GOLD_TRIM, back_mat=M_WHITE_LEA, thick=0.0018,
                ref_center=lambda c, ax0=axes_sh[0]: np.array((ax0[0], ax0[1], c[2])),
            )
            _bind_side_part("boot_cuff_trim_%s" % tag, vcf, fcf, uvcf, part_tag="boot_upper")

            r0_sh = np.asarray(rings_shaft[0], dtype=np.float64)
            bn = _norm_rows(r0_sh - axes_sh[0])
            trv, trf, truv = _add_tube_ring_strip(r0_sh, bn, 0.0022, M_GOLD, n_seg=8, closed_loop=True)
            _bind_side_part("boot_cuff_cord_%s" % tag, trv, trf, truv, part_tag="boot_upper")

            cuff_ring = np.asarray(rings_shaft[2], dtype=np.float64)
            out_b_idx = int(np.argmax(cuff_ring[:, 0] * side))
            p_bk = cuff_ring[out_b_idx]
            n_bk = _norm_rows((p_bk - axes_sh[2]).reshape(1, 3))[0]
            up_bk = np.array((0.0, 0.0, 1.0))
            fwd_bk = np.cross(up_bk, n_bk)
            fwd_bk /= max(np.linalg.norm(fwd_bk), 1e-9)
            bk_pts = np.array([
                p_bk + n_bk * BOOT_BUCKLE_OUT + fwd_bk * (dx * BOOT_BUCKLE_W) + up_bk * (dz * BOOT_BUCKLE_H)
                for dx in (-0.5, 0.5) for dz in (-0.5, 0.5)
            ] + [
                p_bk - n_bk * BOOT_BUCKLE_IN + fwd_bk * (dx * BOOT_BUCKLE_W) + up_bk * (dz * BOOT_BUCKLE_H)
                for dx in (-0.5, 0.5) for dz in (-0.5, 0.5)
            ])
            bk_faces = _ensure_outward(
                bk_pts,
                [((0, 1, 3, 2), M_BRASS), ((4, 6, 7, 5), M_BRASS),
                 ((0, 4, 5, 1), M_BRASS), ((2, 3, 7, 6), M_BRASS),
                 ((0, 2, 6, 4), M_BRASS), ((1, 5, 7, 3), M_BRASS)],
                lambda c, p_bk=p_bk: p_bk,
            )
            _bind_side_part("boot_buckle_%s" % tag, bk_pts, bk_faces, np.zeros((8, 2)), rigid=True, part_tag="boot_upper")

            # 3. Sculpted gold knee cop (100% LowerLeg, strictly per-side bvh_side)
            knee_ax = np.asarray(K_b, dtype=np.float64) * np.array((side, 1.0, 1.0))
            kx, ky = float(knee_ax[0]), float(knee_ax[1])
            nu_k, nv_k = 13, 10
            G_knee = np.zeros((nu_k, nv_k, 3), dtype=np.float64)
            ths_k = np.linspace(-1.02, 1.02, nu_k)
            zs_k = np.linspace(KNEE_COP_Z1, KNEE_COP_Z0, nv_k)
            for j, z in enumerate(zs_k):
                vj = j / float(nv_k - 1)
                for i, a in enumerate(ths_k):
                    ui = i / float(nu_k - 1) * 2.0 - 1.0
                    z_mod = z + 0.012 * (1.0 - ui * ui) * (1.0 - 2.0 * vj)
                    d = Vector((math.sin(a), -math.cos(a), 0.0))
                    hit_o = bvh_side.ray_cast(Vector((kx, ky, z_mod)), d, 0.14)
                    r_s = hit_o[3] if hit_o[0] is not None else 0.058
                    r_s = max(0.044, r_s)
                    dome = KNEE_COP_DOME * (1.0 - ui * ui) * math.sin(math.pi * vj)
                    G_knee[i, j] = np.array((kx, ky, z_mod)) + np.array((d.x, d.y, 0.0)) * (r_s + KNEE_COP_EASE + dome)

            vk, fk, uvk, _ = _build_sheet_panel(
                G_knee, M_GOLD, back_mat=M_GOLD_DARK, rim_borders=("top", "bot", "left", "right"),
                rim_mat=M_GOLD_DARK, rim_r=0.0018, thick=0.0022,
                ref_center=lambda c, kx=kx, ky=ky: np.array((kx, ky, c[2])),
            )
            gi_ll = skin.groups.index(pfx + "LowerLeg")
            W_kn = np.zeros((len(vk), len(skin.groups)), dtype=np.float64)
            W_kn[:, gi_ll] = 1.0
            _, _, kd_kn = _skin_bary_bind_part(skin, body_obj, vk, off_n=0.0, side=side)
            parts.append(MeshPart("knee_cop_%s" % tag, vk, fk, uvk, weight_mode="knee",
                                  side=side, part_tag="knee_cop", weights=W_kn, key_deltas=kd_kn))

            p_kf = G_knee[nu_k // 2, nv_k // 2] - np.array((0.0, 0.0002, 0.0))
            fv, ff, fuv, _ = _flame_solid(p_kf, (0.0, -0.98, 0.15), (0.0, 0.15, 0.98), 0.032, 0.019, 0.0026, M_GOLD)
            W_kf = np.zeros((len(fv), len(skin.groups)), dtype=np.float64)
            W_kf[:, gi_ll] = 1.0
            _, _, kd_kf = _skin_bary_bind_part(skin, body_obj, fv, off_n=0.0, side=side)
            parts.append(MeshPart("knee_flame_%s" % tag, fv, ff, fuv, rigid=True, weight_mode="knee",
                                  side=side, part_tag="knee_flame", weights=W_kf, key_deltas=kd_kf))

            # Clean leather knee strap hugging back of THIS LowerLeg (never shoots across to opposite leg!)
            strap_r = []
            for s_z in (KNEE_COP_Z1 - 0.012, KNEE_COP_Z1 - 0.034):
                row_s = []
                for a in np.linspace(0.95, 2.0 * math.pi - 0.95, 16):
                    d = Vector((math.sin(a), -math.cos(a), 0.0))
                    hit_s = bvh_side.ray_cast(Vector((kx, ky, s_z)), d, 0.14)
                    r_s = hit_s[3] if hit_s[0] is not None else 0.056
                    r_s = max(0.044, r_s)
                    row_s.append(np.array((kx, ky, s_z)) + np.array((d.x, d.y, 0.0)) * (r_s + 0.0046))
                strap_r.append(row_s)
            vst, fst, uvst, _ = _loft_rings(
                strap_r, M_WHITE_LEA, closed_u=False, back_mat=M_WHITE_LEA, thick=0.0020,
                ref_center=lambda c, kx=kx, ky=ky: np.array((kx, ky, c[2])),
            )
            W_st = np.zeros((len(vst), len(skin.groups)), dtype=np.float64)
            W_st[:, gi_ll] = 1.0
            _, _, kd_st = _skin_bary_bind_part(skin, body_obj, vst, off_n=0.0, side=side)
            parts.append(MeshPart("knee_strap_%s" % tag, vst, fst, uvst, weight_mode="knee",
                                  side=side, part_tag="boot_upper", weights=W_st, key_deltas=kd_st))
    finally:
        gu.LAST = keep_last

    return parts


# ------------------------------------------------------------------ assembly & weight/key transfer

def _default_part_weights(part, skin, C):
    """Compute fallback (N, G) skin weights for parts without explicit weights (tabards, tails, hip props)."""
    groups = list(skin.groups)
    gidx = {n: i for i, n in enumerate(groups)}
    n_v = len(part.V)
    W = np.zeros((n_v, len(groups)), dtype=np.float64)
    V = part.V
    mode = part.weight_mode

    if mode == "skirt":
        hip_joint = min(float(C.B["UpperLeg"][2]), TABARD_TOP_Z - 0.020)
        ramp = _sst(0.0, 0.11, hip_joint - V[:, 2])
        if part.leg_bias is not None and abs(part.leg_bias) > 0.5:
            # Stole tails & sash tail belong strictly to ONE leg (zero weight on opposite leg)
            target_leg = "LeftUpperLeg" if part.leg_bias > 0.0 else "RightUpperLeg"
            W[:, gidx["Hips"]] = 1.0 - ramp
            W[:, gidx[target_leg]] = ramp
        else:
            # Center front/back tabard: waist follows Hips, each side blends only toward its own leg (never both legs)
            side_follow = 0.28 * ramp * _sst(0.015, 0.065, np.abs(V[:, 0] - TORSO_AX[0]))
            is_left = V[:, 0] >= TORSO_AX[0]
            W[:, gidx["Hips"]] = 1.0 - side_follow
            W[is_left, gidx["LeftUpperLeg"]] = side_follow[is_left]
            W[~is_left, gidx["RightUpperLeg"]] = side_follow[~is_left]
    elif mode in ("hip_L", "hip_R"):
        side_b = "LeftUpperLeg" if mode == "hip_L" else "RightUpperLeg"
        leg_f = 0.36 * (1.0 - _sst(CORSET_Z0 - 0.070, CORSET_Z0 - 0.004, V[:, 2]))
        W[:, gidx["Hips"]] = 1.0 - leg_f
        W[:, gidx[side_b]] = leg_f
    else:
        # Torso fallback via nearest skin
        kd = KDTree(len(skin.P0))
        for i, co in enumerate(skin.P0):
            kd.insert(co, i)
        kd.balance()
        torso_b = {"Hips", "Spine", "Chest", "UpperChest", "Neck", "LeftShoulder", "RightShoulder"}
        allow = np.array([g in torso_b for g in groups], dtype=bool)
        for vi, pt in enumerate(V):
            acc = np.zeros(len(groups), dtype=np.float64)
            for _, si, dist in kd.find_n(pt, 6):
                acc += (1.0 / (dist + 0.010)) * skin.Wb[si]
            acc *= allow
            s = acc.sum()
            if s > 1e-9:
                W[vi] = acc / s
            else:
                W[vi, gidx["UpperChest"]] = 1.0
    return W


def _append_parts_to_object(base_ob, parts, skin, body_obj, rig, C, base_part_tag="habit", under_ob=None):
    """Append `under_ob` (if surcoat) and all `MeshPart`s cleanly onto `base_ob`, keeping exact base weights & keys."""
    me = base_ob.data
    kb = me.shape_keys.key_blocks if me.shape_keys else None
    key_names = [k.name for k in kb[1:]] if kb else []
    n_base = len(me.vertices)

    V_base = np.array([v.co for v in (kb[0].data if kb else me.vertices)], dtype=np.float64)
    tris_base = []
    mats_base = []
    for p in me.polygons:
        vs = tuple(p.vertices)
        if len(vs) == 3:
            tris_base.append(vs)
            mats_base.append(p.material_index)
        elif len(vs) == 4:
            tris_base.append((vs[0], vs[1], vs[2]))
            tris_base.append((vs[0], vs[2], vs[3]))
            mats_base.extend([p.material_index, p.material_index])

    uv_layer_base = me.uv_layers.active
    UV_base = np.zeros((n_base, 2), dtype=np.float64)
    if uv_layer_base:
        for p in me.polygons:
            for li, vi in zip(p.loop_indices, p.vertices):
                UV_base[vi] = uv_layer_base.data[li].uv[:]

    ca_base = me.color_attributes.get(at.FREE_ATTR)
    free_base = np.zeros(n_base, dtype=np.float64)
    if ca_base:
        rgba = np.zeros(n_base * 4, dtype=np.float32)
        ca_base.data.foreach_get("color", rgba)
        free_base = rgba.reshape(-1, 4)[:, 0].astype(np.float64)

    groups = list(skin.groups)
    gidx = {n: i for i, n in enumerate(groups)}
    W_base = np.zeros((n_base, len(groups)), dtype=np.float64)
    ob_gnames = [vg.name for vg in base_ob.vertex_groups]
    for v in me.vertices:
        for g in v.groups:
            gn = ob_gnames[g.group]
            if gn in gidx:
                W_base[v.index, gidx[gn]] = g.weight

    part_id_arr = [np.full(n_base, PART_ID[base_part_tag], dtype=np.float32)]
    V_chunks = [V_base]
    tris_chunks = [np.asarray(tris_base, dtype=np.int32)] if tris_base else []
    mats_chunks = [np.asarray(mats_base, dtype=np.int32)] if mats_base else []
    UV_chunks = [UV_base]
    free_chunks = [free_base]
    W_chunks = [W_base]
    key_chunks = {kn: [np.array([v.co for v in kb[kn].data], dtype=np.float64)] for kn in key_names}
    v_off = n_base

    # Merge under_ob when present (surcoat)
    if under_ob is not None:
        mu = under_ob.data
        kbu = mu.shape_keys.key_blocks if mu.shape_keys else None
        nu = len(mu.vertices)
        Vu = np.array([v.co for v in (kbu[0].data if kbu else mu.vertices)], dtype=np.float64)
        tu, mu_idx = [], []
        for p in mu.polygons:
            vs = tuple(p.vertices)
            if len(vs) == 3:
                tu.append(tuple(v_off + x for x in vs))
                mu_idx.append(p.material_index)
            elif len(vs) == 4:
                tu.append((v_off + vs[0], v_off + vs[1], v_off + vs[2]))
                tu.append((v_off + vs[0], v_off + vs[2], v_off + vs[3]))
                mu_idx.extend([p.material_index, p.material_index])
        UVu = np.zeros((nu, 2), dtype=np.float64)
        if mu.uv_layers.active:
            for p in mu.polygons:
                for li, vi in zip(p.loop_indices, p.vertices):
                    UVu[vi] = mu.uv_layers.active.data[li].uv[:]
        fru = np.zeros(nu, dtype=np.float64)
        cau = mu.color_attributes.get(at.FREE_ATTR)
        if cau:
            rgba = np.zeros(nu * 4, dtype=np.float32)
            cau.data.foreach_get("color", rgba)
            fru = rgba.reshape(-1, 4)[:, 0].astype(np.float64)
        Wu = np.zeros((nu, len(groups)), dtype=np.float64)
        ugnames = [vg.name for vg in under_ob.vertex_groups]
        for v in mu.vertices:
            for g in v.groups:
                gn = ugnames[g.group]
                if gn in gidx:
                    Wu[v.index, gidx[gn]] = g.weight

        V_chunks.append(Vu)
        if tu:
            tris_chunks.append(np.asarray(tu, dtype=np.int32))
            mats_chunks.append(np.asarray(mu_idx, dtype=np.int32))
        UV_chunks.append(UVu)
        free_chunks.append(fru)
        W_chunks.append(Wu)
        part_id_arr.append(np.full(nu, PART_ID["under_tunic"], dtype=np.float32))
        for kn in key_names:
            if kbu and kn in kbu:
                key_chunks[kn].append(np.array([v.co for v in kbu[kn].data], dtype=np.float64))
            else:
                key_chunks[kn].append(Vu)
        v_off += nu

    # Prepare skin barycentric displacements for hanging/rigid parts lacking explicit key_deltas
    skin_kd = {}
    if key_names and body_obj.data.shape_keys:
        bkb = body_obj.data.shape_keys.key_blocks
        for kn in key_names:
            if kn in bkb:
                skin_kd[kn] = np.array([v.co for v in bkb[kn].data], dtype=np.float64) - skin.P0

    for p in parts:
        nv = len(p.V)
        if nv == 0 or not p.faces:
            continue
        tris_p, mats_p = _triangulate_faces(p.faces)
        V_chunks.append(p.V)
        tris_chunks.append(tris_p + v_off)
        mats_chunks.append(mats_p)
        UV_chunks.append(p.uv if p.uv is not None and len(p.uv) == nv else p.V[:, [0, 2]])
        free_chunks.append(p.free if len(p.free) == nv else np.zeros(nv))
        part_id_arr.append(np.full(nv, PART_ID.get(p.part_tag, 0), dtype=np.float32))

        if p.weights is not None:
            Wp = np.zeros((nv, len(groups)), dtype=np.float64)
            if p.weights.shape[1] == len(groups):
                Wp = p.weights
            else:
                for gi_src, gn in enumerate(ob_gnames):
                    if gn in gidx:
                        Wp[:, gidx[gn]] = p.weights[:, gi_src]
            W_chunks.append(Wp)
        else:
            W_chunks.append(_default_part_weights(p, skin, C))

        if key_names:
            if p.key_deltas is not None:
                for kn in key_names:
                    d = p.key_deltas.get(kn)
                    key_chunks[kn].append(p.V + d if d is not None else p.V)
            else:
                # Bind hanging/rigid parts to skin triangles for clean creator key tracking
                tri_s, bary_s, _ = tb.bary_bind(p.V, skin.P0, skin.T)
                for kn in key_names:
                    if kn in skin_kd:
                        d = (skin_kd[kn][tri_s] * bary_s[:, :, None]).sum(1)
                        if p.rigid:
                            d = np.broadcast_to(d.mean(axis=0, keepdims=True), p.V.shape)
                        key_chunks[kn].append(p.V + d)
                    else:
                        key_chunks[kn].append(p.V)
        v_off += nv

    V_all = np.vstack(V_chunks)
    T_all = np.vstack(tris_chunks)
    M_all = np.concatenate(mats_chunks)
    UV_all = np.vstack(UV_chunks)
    free_all = np.concatenate(free_chunks)
    W_all = np.vstack(W_chunks)
    part_all = np.concatenate(part_id_arr)

    # Rebuild mesh in place on base_ob preserving material list (MUST append materials BEFORE material_index!)
    mats_keep = list(me.materials)
    if base_ob.data.shape_keys:
        base_ob.shape_key_clear()
    me.clear_geometry()
    me.materials.clear()
    for m in mats_keep:
        me.materials.append(m)

    me.from_pydata(V_all.tolist(), [], T_all.tolist())
    me.polygons.foreach_set("material_index", M_all.tolist())
    for p in me.polygons:
        p.use_smooth = True

    uv_l = me.uv_layers.new(name="UVMap")
    uv_l.data.foreach_set("uv", UV_all[T_all.ravel()].ravel().tolist())

    ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    rgba = np.zeros((len(V_all), 4), dtype=np.float32)
    rgba[:, 0] = rgba[:, 1] = rgba[:, 2] = free_all
    rgba[:, 3] = 1.0
    ca.data.foreach_set("color", rgba.ravel())
    me.color_attributes.active_color = ca
    me.color_attributes.render_color_index = me.color_attributes.find(at.FREE_ATTR)

    p_attr = me.attributes.new("parte", "FLOAT", "POINT")
    p_attr.data.foreach_set("value", part_all.tolist())

    # Normalize <= 4 weights per vertex
    W_all = np.maximum(W_all, 0.0)
    np.put_along_axis(W_all, np.argsort(W_all, 1)[:, :-4], 0.0, 1)
    W_all[W_all < 1e-3] = 0.0
    W_all /= np.maximum(W_all.sum(1), 1e-9)[:, None]

    base_ob.vertex_groups.clear()
    vg_map = {n: base_ob.vertex_groups.new(name=n) for n in groups}
    for k, gn in enumerate(groups):
        col = W_all[:, k]
        for vi in np.where(col > 1e-3)[0]:
            vg_map[gn].add([int(vi)], float(col[vi]), "REPLACE")
    for vg in [g for g in base_ob.vertex_groups if not np.any(W_all[:, g.index] > 1e-3)]:
        base_ob.vertex_groups.remove(vg)

    if key_names:
        base_ob.shape_key_add(name="Basis", from_mix=False)
        for kn in key_names:
            sk = base_ob.shape_key_add(name=kn, from_mix=False)
            sk.value = 0.0
            sk.data.foreach_set("co", np.vstack(key_chunks[kn]).astype(np.float32).ravel())

    base_ob["rareza"] = SET_RARITY
    base_ob["juego"] = SET_NAME
    base_ob["material"] = SET_MATERIAL
    base_ob["peso"] = SET_WEIGHT
    me.update()
    return base_ob


def _assemble_new_piece(name, parts, mats, body_obj, rig, skin, C):
    """Assemble a standalone fixed piece (`custodia_guantes_m` or `custodia_botas_m`)."""
    me = bpy.data.meshes.new(name)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for m in mats:
        me.materials.append(m)
    for vg in body_obj.vertex_groups:
        ob.vertex_groups.new(name=vg.name)
    if body_obj.data.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
        for k in body_obj.data.shape_keys.key_blocks[1:]:
            sk = ob.shape_key_add(name=k.name, from_mix=False)
            sk.value = 0.0

    # Create dummy 0-vertex base arrays via _append_parts_to_object logic directly
    V_list, tris_list, mats_list, UV_list, free_list, W_list, part_list = [], [], [], [], [], [], []
    key_names = [k.name for k in body_obj.data.shape_keys.key_blocks[1:]] if body_obj.data.shape_keys else []
    key_lists = {kn: [] for kn in key_names}
    v_off = 0
    for p in parts:
        nv = len(p.V)
        if nv == 0 or not p.faces:
            continue
        tris_p, mats_p = _triangulate_faces(p.faces)
        V_list.append(p.V)
        tris_list.append(tris_p + v_off)
        mats_list.append(mats_p)
        UV_list.append(p.uv if p.uv is not None and len(p.uv) == nv else p.V[:, [0, 2]])
        free_list.append(p.free if len(p.free) == nv else np.zeros(nv))
        W_list.append(p.weights if p.weights is not None else _default_part_weights(p, skin, C))
        part_list.append(np.full(nv, PART_ID.get(p.part_tag, 0), dtype=np.float32))
        for kn in key_names:
            d = p.key_deltas.get(kn) if p.key_deltas else None
            key_lists[kn].append(p.V + d if d is not None else p.V)
        v_off += nv

    V_all = np.vstack(V_list)
    T_all = np.vstack(tris_list)
    M_all = np.concatenate(mats_list)
    UV_all = np.vstack(UV_list)
    free_all = np.concatenate(free_list)
    W_all = np.vstack(W_list)
    part_all = np.concatenate(part_list)

    ob.shape_key_clear()
    me.from_pydata(V_all.tolist(), [], T_all.tolist())
    me.polygons.foreach_set("material_index", M_all.tolist())
    for poly in me.polygons:
        poly.use_smooth = True

    uv_l = me.uv_layers.new(name="UVMap")
    uv_l.data.foreach_set("uv", UV_all[T_all.ravel()].ravel().tolist())

    ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    rgba = np.zeros((len(V_all), 4), dtype=np.float32)
    rgba[:, 0] = rgba[:, 1] = rgba[:, 2] = free_all
    rgba[:, 3] = 1.0
    ca.data.foreach_set("color", rgba.ravel())
    me.color_attributes.active_color = ca
    me.color_attributes.render_color_index = me.color_attributes.find(at.FREE_ATTR)

    p_attr = me.attributes.new("parte", "FLOAT", "POINT")
    p_attr.data.foreach_set("value", part_all.tolist())

    W_all = np.maximum(W_all, 0.0)
    np.put_along_axis(W_all, np.argsort(W_all, 1)[:, :-4], 0.0, 1)
    W_all[W_all < 1e-3] = 0.0
    W_all /= np.maximum(W_all.sum(1), 1e-9)[:, None]
    for k, gn in enumerate(skin.groups):
        vg = ob.vertex_groups[gn]
        col = W_all[:, k]
        for vi in np.where(col > 1e-3)[0]:
            vg.add([int(vi)], float(col[vi]), "REPLACE")
    for vg in [g for g in ob.vertex_groups if not np.any(W_all[:, g.index] > 1e-3)]:
        ob.vertex_groups.remove(vg)

    if key_names:
        ob.shape_key_add(name="Basis", from_mix=False)
        for kn in key_names:
            sk = ob.shape_key_add(name=kn, from_mix=False)
            sk.value = 0.0
            sk.data.foreach_set("co", np.vstack(key_lists[kn]).astype(np.float32).ravel())

    ob["rareza"] = SET_RARITY
    ob["juego"] = SET_NAME
    ob["material"] = SET_MATERIAL
    ob["peso"] = SET_WEIGHT
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    me.update()
    return ob


# ------------------------------------------------------------------ Sentada drape & measurement

def sit_drape_chest(chest_ob, body_obj, rig, skin):
    """Drape skirt, front/back tabards, stole tails, sash & hip props cleanly in Sentada."""
    me = chest_ob.data
    if me.shape_keys is None:
        chest_ob.shape_key_add(name="Basis", from_mix=False)
    sks = me.shape_keys.key_blocks
    if "Custodia_SitDrape" in sks:
        chest_ob.shape_key_remove(sks["Custodia_SitDrape"])

    ca = me.color_attributes.get(at.FREE_ATTR)
    free = np.zeros(len(me.vertices), dtype=np.float64)
    if ca:
        rgba = np.zeros(len(me.vertices) * 4, dtype=np.float32)
        ca.data.foreach_get("color", rgba)
        free = rgba.reshape(-1, 4)[:, 0].astype(np.float64)

    part_arr = np.zeros(len(me.vertices), dtype=int)
    if "parte" in me.attributes:
        pv = np.zeros(len(me.vertices), dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", pv)
        part_arr = np.round(pv).astype(int)

    V0 = np.array([v.co for v in sks[0].data], dtype=np.float64)
    gnames = [g.name for g in chest_ob.vertex_groups]
    W = np.zeros((len(V0), len(gnames)), dtype=np.float64)
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    w_sum = W.sum(1)
    if (w_sum < 1e-6).any() and "Hips" in gnames:
        W[w_sum < 1e-6, gnames.index("Hips")] = 1.0
        w_sum = W.sum(1)
    W_norm = W / np.maximum(w_sum, 1e-9)[:, None]

    # Pose to Sentada
    pg.reset_pose(rig)
    al.pose_sit(rig, 1.0)
    bpy.context.view_layer.update()

    dg = bpy.context.evaluated_depsgraph_get()
    be = body_obj.evaluated_get(dg)
    b_me = be.to_mesh()
    P_sit = np.array([v.co for v in b_me.vertices], dtype=np.float64)
    be.to_mesh_clear()

    M_bones = gu.bone_mats(rig, gnames)
    A_all = np.einsum("ng,gij->nij", W_norm, M_bones)
    V = np.einsum("nij,nj->ni", A_all, np.hstack([V0, np.ones((len(V0), 1))]))[:, :3]

    legs_mask = (skin.wleg[skin.T] > 0.45).all(1)
    legs_tris = skin.T[legs_mask] if legs_mask.any() else skin.T
    bvh_legs = BVHTree.FromPolygons([tuple(p) for p in P_sit], [tuple(t) for t in legs_tris])
    N_legs = tb.vnormals(P_sit, legs_tris)
    bvh_body = BVHTree.FromPolygons([tuple(p) for p in P_sit], [tuple(t) for t in skin.T])

    leg_pts = P_sit[legs_tris.ravel()]
    knee_z = 0.5 * (float(rig.pose.bones["LeftLowerLeg"].head[2]) + float(rig.pose.bones["RightLowerLeg"].head[2]))
    knee_band = np.abs(leg_pts[:, 2] - knee_z) < 0.055
    y_knee_front = float(np.percentile(leg_pts[knee_band, 1], 2)) if knee_band.any() else -0.40
    hip_skin_i = skin.groups.index("Hips")
    hips_t = skin.T[(skin.Wb[:, hip_skin_i][skin.T] > 0.45).all(1)]
    seat_z = float(np.percentile(P_sit[hips_t.ravel(), 2], 5)) if len(hips_t) else knee_z
    seat_y_back = float(np.percentile(P_sit[hips_t.ravel(), 1], 98)) if len(hips_t) else 0.14

    def lap_z(x, y):
        hit = bvh_legs.ray_cast(Vector((float(x), float(y), 1.5)), Vector((0.0, 0.0, -1.0)), 2.0)
        return float(hit[0].z) if hit[0] is not None else -9.0

    y_hang = y_knee_front - SIT_KNEE_HANG_CLEAR
    y_fwd_lim = y_knee_front - SIT_KNEE_MAX_FWD
    knee_y = y_hang + SIT_KNEE_R
    arc_k = 0.5 * math.pi * SIT_KNEE_R
    z_top_knee_ref = max(lap_z(SIT_THIGH_X, knee_y + 0.015), knee_z + 0.048) + SIT_LAP_CLEAR

    V_new = V.copy()
    is_skirt = ((part_arr == PART_ID["habit"]) | (part_arr == PART_ID["under_tunic"])) & (free > 0.02)
    is_tab_f = (part_arr == PART_ID["tabard_front"]) & (free > 0.02)
    is_tab_b = (part_arr == PART_ID["tabard_back"]) & (free > 0.02)
    is_stole_t = (part_arr == PART_ID["stole_tail"]) & (free > 0.02)
    is_sash_t = (part_arr == PART_ID["sash"]) & (free > 0.02)

    W_hips = np.zeros_like(W_norm)
    if "Hips" in gnames:
        W_hips[:, gnames.index("Hips")] = 1.0
    A_hips = np.einsum("ng,gij->nij", W_hips, M_bones)
    V_hips = np.einsum("nij,nj->ni", A_hips, np.hstack([V0, np.ones((len(V0), 1))]))[:, :3]

    leg_cols = [gnames.index(n) for n in ("LeftUpperLeg", "RightUpperLeg") if n in gnames]
    leg_w = W_norm[:, leg_cols].sum(1) if leg_cols else np.zeros(len(V0))

    is_front_hang = (is_skirt & (V0[:, 1] < 0.02) & (np.abs(V0[:, 0]) < 0.22)) | is_tab_f | is_stole_t | is_sash_t
    is_back_hang = (is_skirt & (V0[:, 1] >= 0.02)) | is_tab_b

    # Build smooth thigh-bridged lap height grid so tabards, stole tails & front skirt march along lap & over knees
    xs_g = np.linspace(-SIT_LAP_X_SPAN, SIT_LAP_X_SPAN, SIT_LAP_NX)
    ys_g = np.linspace(float(V[is_front_hang, 1].max()) + 0.02 if is_front_hang.any() else -0.05, knee_y, SIT_LAP_NY)
    z_lap_g = np.full((len(xs_g), len(ys_g)), -9.0)
    for ix, xg in enumerate(xs_g):
        x_mid = math.copysign(SIT_THIGH_X, float(xg))
        for iy, yg in enumerate(ys_g):
            mid = lap_z(x_mid, float(yg))
            zc = lap_z(float(xg), float(yg))
            if mid < -5.0 and zc < -5.0:
                continue
            z_lap_g[ix, iy] = mid - SIT_THIGH_BRIDGE if zc < -5.0 else (zc if mid < -5.0 else max(zc, mid - SIT_THIGH_BRIDGE))
    for ix in range(len(xs_g)):
        valid = z_lap_g[ix] > -5.0
        if valid.any():
            z_lap_g[ix] = np.interp(np.arange(len(ys_g)), np.flatnonzero(valid), z_lap_g[ix, valid])
    valid_cols = (z_lap_g > -5.0).any(1)
    if valid_cols.any():
        for ix in np.flatnonzero(~valid_cols):
            nearest_ix = int(np.flatnonzero(valid_cols)[np.argmin(np.abs(np.flatnonzero(valid_cols) - ix))])
            z_lap_g[ix] = z_lap_g[nearest_ix]

    def _lap_grid(x_q, y_q):
        step_x = abs(xs_g[1] - xs_g[0]) if len(xs_g) > 1 else 1e-6
        step_y = abs(ys_g[1] - ys_g[0]) if len(ys_g) > 1 else 1e-6
        fx = np.clip((x_q - xs_g[0]) / max(step_x, 1e-6), 0.0, len(xs_g) - 1.001)
        fy = np.clip((ys_g[0] - y_q) / max(step_y, 1e-6), 0.0, len(ys_g) - 1.001)
        i0, j0 = int(fx), int(fy)
        wx, wy = fx - i0, fy - j0
        return float(
            (z_lap_g[i0, j0] * (1.0 - wx) + z_lap_g[i0 + 1, j0] * wx) * (1.0 - wy)
            + (z_lap_g[i0, j0 + 1] * (1.0 - wx) + z_lap_g[i0 + 1, j0 + 1] * wx) * wy
        )

    def _march_lap(i, fix_ids, lift):
        xi0 = V0[i, 0]
        dx_f = np.abs(V0[fix_ids, 0] - xi0)
        close_ids = fix_ids[dx_f <= float(dx_f.min()) + 0.012]
        j_top = int(close_ids[np.argmin(V0[close_ids, 2])])
        p_start = V[j_top]
        s_i = max(0.0, float(V0[j_top, 2] - V0[i, 2]))
        x_i = float(V_hips[i, 0])
        ys_m = np.linspace(float(p_start[1]), knee_y, SIT_LAP_NY)
        zs_m = np.zeros_like(ys_m)
        for im, ym in enumerate(ys_m):
            z_lap = _lap_grid(x_i, float(ym))
            w_set = float(_sst(0.0, 0.055, float(p_start[1] - ym)))
            zs_m[im] = max(_lerp(float(p_start[2]), z_lap + lift, w_set), z_lap + lift)
        ds_m = np.hypot(np.diff(ys_m), np.diff(zs_m))
        s_arc = np.concatenate([[0.0], np.cumsum(ds_m)])
        if s_i <= s_arc[-1]:
            return np.array((x_i, float(np.interp(s_i, s_arc, ys_m)), float(np.interp(s_i, s_arc, zs_m))))
        past = s_i - float(s_arc[-1])
        top_k = float(zs_m[-1])
        if past <= arc_k:
            a = past / SIT_KNEE_R
            ny = knee_y - SIT_KNEE_R * math.sin(a)
            nz = top_k - SIT_KNEE_R * (1.0 - math.cos(a))
        else:
            ny = y_hang
            nz = max((top_k - SIT_KNEE_R) - (past - arc_k), 0.05)
        pt = Vector((x_i, ny, nz))
        loc, nn, _, _ = bvh_legs.find_nearest(pt, 0.06)
        if loc is not None:
            sd = float((pt - loc) @ nn)
            if sd < lift:
                out = _norm_rows(np.array([[nn[0] * 0.25, min(nn[1], -0.45), max(nn[2], 0.15)]]))[0]
                pt = pt + Vector(out * (lift - sd))
        return np.array((float(pt.x), max(float(pt.y), y_fwd_lim), float(pt.z)))

    # 1a. March front tabard, stole tails, sash tail & Hips-dominated front skirt center forward along lap
    for mask_p, base_lift, thick_p in (
        (is_tab_f, SIT_TABARD_CLEAR, TABARD_THICK),
        (is_stole_t, SIT_STOLE_CLEAR, STOLE_THICK),
        (is_sash_t, SIT_STOLE_CLEAR, STOLE_THICK),
    ):
        if not mask_p.any():
            continue
        pid_here = part_arr[mask_p][0]
        fix_p = np.flatnonzero((part_arr == pid_here) & (free <= 0.02))
        if not len(fix_p):
            fix_p = np.flatnonzero(is_tab_f | is_stole_t | is_sash_t)
        # Distinguish outer vs inner face of double-sided panel via radial distance in V0
        r_panel = np.linalg.norm(V0[mask_p, :2] - np.array(TORSO_AX), axis=1)
        r_med = float(np.median(r_panel))
        for idx_loc, i in enumerate(np.flatnonzero(mask_p)):
            lift = base_lift + (thick_p if r_panel[idx_loc] >= r_med else 0.0)
            blend = float(_sst(0.02, 0.18, free[i]))
            V_new[i] = _lerp(V[i], _march_lap(int(i), fix_p, lift), blend)

    # 1b. Habit & under-tunic front/side skirt: march ALL free front skirt panels smoothly along lap & down over knees
    fix_sk = np.flatnonzero((part_arr == PART_ID["habit"]) & (free <= 0.02) & (V0[:, 1] < 0.02))
    for i in np.flatnonzero(is_skirt & (V0[:, 1] < 0.02) & (np.abs(V0[:, 0]) < 0.24)):
        blend = float(_sst(0.02, 0.18, free[i]))
        if len(fix_sk):
            outer_side = max(0.0, (abs(V0[i, 0]) - 0.14) / 0.10)
            p_m = _march_lap(int(i), fix_sk, SIT_LAP_CLEAR - 0.004 * outer_side)
            V_new[i] = _lerp(V[i], p_m, blend)
        x, y, z = V_new[i]
        if y >= knee_y:
            mid = lap_z(math.copysign(SIT_THIGH_X, x), y)
            if mid > -5.0:
                zc = lap_z(x, y)
                z1 = max(zc, mid - SIT_THIGH_BRIDGE) if abs(x) < 0.15 else mid - 0.022
                if z < z1 + SIT_LAP_CLEAR:
                    V_new[i, 2] = _lerp(z, z1 + SIT_LAP_CLEAR, blend)

    # 2. Back skirt & back tabard: strictly behind buttocks & seat (starting from V_hips so thigh bones don't pull them in)
    for i in np.flatnonzero(is_back_hang):
        x, y, z = V_hips[i]
        blend = float(_sst(0.02, 0.15, free[i]))
        if z >= seat_z - 0.02:
            hit_b = bvh_body.ray_cast(Vector((float(x), 0.65, float(z))), Vector((0.0, -1.0, 0.0)), 1.0)
            if hit_b[0] is not None and hit_b[0].y + SIT_SEAT_CLEAR > y:
                y = hit_b[0].y + SIT_SEAT_CLEAR
        else:
            y = max(y, seat_y_back + SIT_SEAT_CLEAR + 0.030 * float(_sst(0.0, 0.28, seat_z - z)))
        V_new[i] = _lerp(V_hips[i], np.array((x, y, z)), blend)

    # 3. Ensure ALL free skirt/tabard vertices stay >= SIT_LAP_CLEAR outside seated leg skin
    for i in np.flatnonzero((is_skirt | is_tab_f | is_tab_b | is_stole_t | is_sash_t)):
        loc, _, fi, d = bvh_legs.find_nearest(Vector(V_new[i]), 0.08)
        if loc is None:
            continue
        loc_a = np.array(loc)
        ns = _norm_rows((N_legs[legs_tris[fi]].sum(0)).reshape(1, 3))[0]
        sd = float((V_new[i] - loc_a) @ ns)
        if sd < SIT_LAP_CLEAR:
            push = ns if ns[2] >= 0.15 or abs(V0[i, 0]) > 0.12 else _norm_rows(np.array([[ns[0] * 0.4, ns[1] * 0.4, 0.90]]))[0]
            V_new[i] += push * (SIT_LAP_CLEAR - sd)

    # Smooth displacements across free cloth edges
    D = V_new - V
    cloth_mask = is_skirt | is_tab_f | is_tab_b | is_stole_t | is_sash_t
    E = np.array([e.vertices for e in me.edges], dtype=np.int32)
    E = E[(free[E] > 0.01).all(1) & cloth_mask[E].all(1)]
    if len(E):
        a_e = np.concatenate([E[:, 0], E[:, 1]])
        b_e = np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a_e, minlength=len(D)), 1)
        for _ in range(5):
            m = np.stack([np.bincount(a_e, D[b_e, c], len(D)) for c in range(3)], 1) / deg[:, None]
            D[cloth_mask] = 0.55 * D[cloth_mask] + 0.45 * m[cloth_mask]
    V_out = V + D

    # Final safety clamp on seated leg skin after smoothing
    for i in np.flatnonzero(cloth_mask):
        loc, _, fi, d = bvh_legs.find_nearest(Vector(V_out[i]), 0.08)
        if loc is None:
            continue
        loc_a = np.array(loc)
        ns = _norm_rows((N_legs[legs_tris[fi]].sum(0)).reshape(1, 3))[0]
        sd = float((V_out[i] - loc_a) @ ns)
        if sd < SIT_LAP_CLEAR * 0.85:
            V_out[i] += ns * (SIT_LAP_CLEAR * 0.85 - sd)

    # 4. Swing prayer book (-X) & chain and lantern/censer (+X) & chain jointly from their belt stud onto outer thigh
    for prop_pid, chain_pid, side_s in (
        (PART_ID["book"], PART_ID["book_chain"], -1.0),
        (PART_ID["lamp"], PART_ID["lamp_chain"], 1.0),
    ):
        m_prop = part_arr == prop_pid
        m_chain = part_arr == chain_pid
        mask = m_prop | m_chain
        if not mask.any():
            continue
        stud_mask = m_chain if m_chain.any() else mask
        hz = float(np.percentile(V[stud_mask, 2], 97))
        piv = V[stud_mask & (V[:, 2] >= hz - 0.015)].mean(0)
        k_sw = _sst(0.012, 0.085, piv[2] - V[mask, 2])
        rel = V[mask] - piv
        chosen_ang = 0.25
        for ang in np.linspace(0.20, 1.15, 14):
            th = -side_s * ang * k_sw
            cs, sn = np.cos(th), np.sin(th)
            # Swing outward laterally (+side_s * x) around Z-Y belt hinge while keeping top stud glued to belt
            cand = piv + np.column_stack([rel[:, 0] * cs - rel[:, 2] * sn, rel[:, 1], rel[:, 0] * sn + rel[:, 2] * cs])
            ok = True
            for pt in cand[::2]:
                loc, nn, _, _ = bvh_body.find_nearest(Vector(pt), 0.05)
                if loc is not None and float((Vector(pt) - loc) @ nn) < SIT_BOOK_CLEAR:
                    ok = False
                    break
            chosen_ang = ang
            if ok:
                break
        th = -side_s * chosen_ang * k_sw
        cs, sn = np.cos(th), np.sin(th)
        cand = piv + np.column_stack([rel[:, 0] * cs - rel[:, 2] * sn, rel[:, 1], rel[:, 0] * sn + rel[:, 2] * cs])
        # Final safety lift above outer seated thigh so book/lamp rest atop thigh cleanly
        for idx_l in range(len(cand)):
            if float(k_sw[idx_l]) > 0.25:
                loc, nn, _, _ = bvh_legs.find_nearest(Vector(cand[idx_l]), 0.04)
                if loc is not None:
                    sd = float((Vector(cand[idx_l]) - loc) @ nn)
                    if sd < SIT_BOOK_CLEAR:
                        cand[idx_l] += np.array(nn) * (SIT_BOOK_CLEAR - sd)
        V_out[mask] = cand

    # Unpose delta back to rest space cleanly via A_all[:3, :3] inverse
    D_world = V_out - V
    moved = np.flatnonzero(np.abs(D_world).max(1) > 1e-6)
    D_rest = np.zeros_like(V0)
    if len(moved):
        D_rest[moved] = np.linalg.solve(A_all[moved, :3, :3], D_world[moved][..., None])[..., 0]
    sk_sit = chest_ob.shape_key_add(name="Custodia_SitDrape", from_mix=False)
    sk_sit.value = 0.0
    sk_sit.data.foreach_set("co", (V0 + D_rest).astype(np.float32).ravel())
    pg.reset_pose(rig)


POSE_DRAPE_KEYS = ("paso", "guardia", "correr")


def _pose_drape_free(chest_ob, body_obj, rig, skin, pose_name, pose_fn):
    """Cloth-standin drape for `libre > 0` skirt/tabard/stole/sash in dynamic walking/combat/run poses.
    Only moves free cloth vertices outside posed legs; fixed rigging (belt, chains, collar, cuffs) untouched.
    Removed before FBX export alongside Custodia_SitDrape."""
    me = chest_ob.data
    if me.shape_keys is None:
        chest_ob.shape_key_add(name="Basis", from_mix=False)
    sk_name = "Custodia_Pose_" + pose_name
    sks = me.shape_keys.key_blocks
    if sk_name in sks:
        chest_ob.shape_key_remove(sks[sk_name])

    ca = me.color_attributes.get(at.FREE_ATTR)
    free = np.zeros(len(me.vertices), dtype=np.float64)
    if ca:
        rgba = np.zeros(len(me.vertices) * 4, dtype=np.float32)
        ca.data.foreach_get("color", rgba)
        free = rgba.reshape(-1, 4)[:, 0].astype(np.float64)

    part_arr = np.zeros(len(me.vertices), dtype=int)
    if "parte" in me.attributes:
        pv = np.zeros(len(me.vertices), dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", pv)
        part_arr = np.round(pv).astype(int)

    cloth_ids = {PART_ID["habit"], PART_ID["under_tunic"], PART_ID["tabard_front"],
                 PART_ID["tabard_back"], PART_ID["stole_tail"], PART_ID["sash"]}
    cloth_mask = np.isin(part_arr, list(cloth_ids)) & (free > 0.02)
    if not cloth_mask.any():
        return

    V0 = np.array([v.co for v in sks[0].data], dtype=np.float64)
    gnames = [g.name for g in chest_ob.vertex_groups]
    W = np.zeros((len(V0), len(gnames)), dtype=np.float64)
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    w_sum = W.sum(1)
    if (w_sum < 1e-6).any() and "Hips" in gnames:
        W[w_sum < 1e-6, gnames.index("Hips")] = 1.0
        w_sum = W.sum(1)
    W_norm = W / np.maximum(w_sum, 1e-9)[:, None]

    pg.reset_pose(rig)
    pose_fn(rig, 1.0)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    be = body_obj.evaluated_get(dg)
    b_me = be.to_mesh()
    P_pose = np.array([v.co for v in b_me.vertices], dtype=np.float64)
    be.to_mesh_clear()

    M_bones = gu.bone_mats(rig, gnames)
    A_all = np.einsum("ng,gij->nij", W_norm, M_bones)
    V = np.einsum("nij,nj->ni", A_all, np.hstack([V0, np.ones((len(V0), 1))]))[:, :3]

    legs_mask = (skin.wleg[skin.T] > 0.35).all(1)
    legs_tris = skin.T[legs_mask] if legs_mask.any() else skin.T
    bvh_legs = BVHTree.FromPolygons([tuple(p) for p in P_pose], [tuple(t) for t in legs_tris])
    N_legs = tb.vnormals(P_pose, legs_tris)

    V_new = V.copy()
    is_tab_f = (part_arr == PART_ID["tabard_front"]) & cloth_mask
    is_stole = (part_arr == PART_ID["stole_tail"]) & cloth_mask
    is_sk = (part_arr == PART_ID["habit"]) & cloth_mask

    # Gently billow center-front tabard forward over the striding leg before contact relaxation
    if is_tab_f.any() and (skin.wleg > 0.5).any():
        front_leg_y = float(np.percentile(P_pose[skin.wleg > 0.5, 1], 2))
        if front_leg_y < -0.16:
            V_new[is_tab_f, 1] = np.minimum(V_new[is_tab_f, 1], front_leg_y - SIT_TABARD_CLEAR * free[is_tab_f])

    def _clear_cloth(arr, idxs, base_clr, min_y_bias=0.0):
        for i in idxs:
            clr = base_clr + (0.003 if is_tab_f[i] else (0.005 if is_stole[i] else 0.0))
            loc, _, fi, _ = bvh_legs.find_nearest(Vector(arr[i]), 0.09)
            if loc is None:
                continue
            loc_a = np.array(loc)
            ns = _norm_rows((N_legs[legs_tris[fi]].sum(0)).reshape(1, 3))[0]
            sd = float((arr[i] - loc_a) @ ns)
            if sd < clr:
                if min_y_bias != 0.0 and abs(ns[1]) < 0.25:
                    ns = _norm_rows(np.array([[ns[0] * 0.35, min_y_bias, ns[2] * 0.25]]))[0]
                arr[i] += ns * (clr - sd)

    cloth_idx = np.flatnonzero(cloth_mask)
    _clear_cloth(V_new, np.flatnonzero(is_sk), SIT_LAP_CLEAR)
    _clear_cloth(V_new, np.flatnonzero(is_tab_f), SIT_TABARD_CLEAR, min_y_bias=-0.92)
    _clear_cloth(V_new, np.flatnonzero(is_stole), SIT_STOLE_CLEAR, min_y_bias=-0.85)
    _clear_cloth(V_new, cloth_idx, SIT_LAP_CLEAR)

    D = V_new - V
    E = np.array([e.vertices for e in me.edges], dtype=np.int32)
    E = E[(free[E] > 0.01).all(1) & cloth_mask[E].all(1)]
    if len(E):
        a_e = np.concatenate([E[:, 0], E[:, 1]])
        b_e = np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a_e, minlength=len(D)), 1)
        for _ in range(6):
            m = np.stack([np.bincount(a_e, D[b_e, c], len(D)) for c in range(3)], 1) / deg[:, None]
            D[cloth_mask] = 0.50 * D[cloth_mask] + 0.50 * m[cloth_mask]
    V_out = V + D
    _clear_cloth(V_out, cloth_idx, SIT_LAP_CLEAR * 0.85)

    D_world = V_out - V
    moved = np.flatnonzero(np.abs(D_world).max(1) > 1e-6)
    D_rest = np.zeros_like(V0)
    if len(moved):
        D_rest[moved] = np.linalg.solve(A_all[moved, :3, :3], D_world[moved][..., None])[..., 0]
    sk_p = chest_ob.shape_key_add(name=sk_name, from_mix=False)
    sk_p.value = 0.0
    sk_p.data.foreach_set("co", (V0 + D_rest).astype(np.float32).ravel())
    pg.reset_pose(rig)


def _poses_m():
    return {
        "T": None,
        "abajo": pg.pose_arms_down,
        "paso": al.pose_walk,
        "guardia": al.pose_fight,
        "correr": gu.pose_run,
        "arriba": pg.pose_overhead,
        "sentada": al.pose_sit,
    }


def measure(body_obj, rig, objs):
    """Measure GAP and PEN across poses for every piece + per-part PEN/GAP & sewn attachment gaps."""
    poses = _poses_m()
    report = {}
    for pname in ("abajo", "paso", "guardia", "correr", "arriba", "sentada"):
        pg.reset_pose(rig)
        if poses[pname]:
            poses[pname](rig, 1.0)
        for ob in objs:
            if ob.data.shape_keys:
                for kn in ("Custodia_SitDrape",) + tuple("Custodia_Pose_" + p for p in POSE_DRAPE_KEYS):
                    if kn in ob.data.shape_keys.key_blocks:
                        target_val = 1.0 if ((kn == "Custodia_SitDrape" and pname == "sentada")
                                             or kn == "Custodia_Pose_" + pname) else 0.0
                        ob.data.shape_keys.key_blocks[kn].value = target_val
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get()
        be = body_obj.evaluated_get(dg)
        bvh = BVHTree.FromObject(be, dg)

        pose_stats = {}
        part_pen = {}
        for ob in objs:
            ev = ob.evaluated_get(dg)
            me = ev.to_mesh()
            P_id = np.zeros(len(me.vertices), dtype=int)
            if "parte" in ob.data.attributes:
                pv = np.zeros(len(ob.data.vertices), dtype=np.float32)
                ob.data.attributes["parte"].data.foreach_get("value", pv)
                if len(pv) == len(me.vertices):
                    P_id = np.round(pv).astype(int)
            pen_count = 0
            max_pen_mm = 0.0
            gaps_mm = []
            for vi, v in enumerate(me.vertices):
                loc, nrm, _, _ = bvh.find_nearest(v.co, 0.16)
                if loc is None:
                    continue
                signed_mm = ((v.co - loc).dot(nrm)) * 1000.0
                if signed_mm < -MAX_PEN_MM:
                    pen_count += 1
                    max_pen_mm = max(max_pen_mm, -signed_mm)
                    pid = int(P_id[vi])
                    if pid > 0:
                        pn = PART_NAMES[pid]
                        cnt_p, mx_p = part_pen.get(pn, (0, 0.0))
                        part_pen[pn] = (cnt_p + 1, max(mx_p, -signed_mm))
                if 0.0 <= signed_mm < 35.0:
                    gaps_mm.append(signed_mm)
            ev.to_mesh_clear()
            mean_gap = float(np.mean(gaps_mm)) if gaps_mm else 0.0
            p95_gap = float(np.percentile(gaps_mm, 95)) if gaps_mm else 0.0
            pose_stats[ob.name] = (pen_count, max_pen_mm, mean_gap, p95_gap)
        report[pname] = pose_stats
        print("measure %-8s %s" % (
            pname,
            " | ".join("%s: PEN %d(max %.1fmm) GAP %.1f/%.1fmm" % (k.replace("custodia_", ""), *v)
                       for k, v in pose_stats.items()),
        ))
        if part_pen:
            print("  PEN per part (%s): %s" % (
                pname, ", ".join("%s=%d(%.1fmm)" % (pn, c, m) for pn, (c, m) in sorted(part_pen.items()))
            ))

    for ob in objs:
        if ob.data.shape_keys:
            for kb in ob.data.shape_keys.key_blocks:
                if kb.name == "Custodia_SitDrape" or kb.name.startswith("Custodia_Pose_"):
                    kb.value = 0.0
    pg.reset_pose(rig)

    # Per-part sewn attachment gaps in rest pose (< 1.5 mm target on trims/flames/cords)
    sewn_gaps_mm = []
    for ob in objs:
        me = ob.data
        P_id = np.zeros(len(me.vertices), dtype=int)
        if "parte" in me.attributes:
            pv = np.zeros(len(me.vertices), dtype=np.float32)
            me.attributes["parte"].data.foreach_get("value", pv)
            P_id = np.round(pv).astype(int)
        base_tris = [tuple(p.vertices) for p in me.polygons
                     if p.material_index in (M_LINEN, M_SILK, M_WHITE_LEA, M_ACCENT, M_GLOVE_SILK, M_GOLD_TRIM)]
        deco_verts = [me.vertices[vi].co for p in me.polygons
                      if p.material_index == M_GOLD for vi in p.vertices]
        if base_tris and deco_verts:
            bvh_host = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], base_tris)
            dists = [d * 1000.0 for co in deco_verts[::4]
                     for loc, _, _, d in (bvh_host.find_nearest(co, 0.05),) if loc is not None]
            if dists:
                sewn_gaps_mm.append((ob.name, float(np.median(dists))))

        # Explicit per-part GAP report against host cloth/leather
        if ob.name == PIECE_CHEST:
            habit_tris = [tuple(p.vertices) for p in me.polygons
                          if all(P_id[vi] in (PART_ID["habit"], PART_ID["under_tunic"], PART_ID["collar"]) for vi in p.vertices)]
            cors_tris = [tuple(p.vertices) for p in me.polygons
                         if any(P_id[vi] == PART_ID["corselet"] for vi in p.vertices)]
            if habit_tris:
                bvh_hab = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], habit_tris)
                bvh_cor = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], cors_tris) if cors_tris else bvh_hab
                for pn, ref_b in (("collar_cord", bvh_hab), ("collar_flame", bvh_hab), ("yoke_seam", bvh_hab),
                                  ("revers", bvh_hab), ("corselet_cord", bvh_cor), ("corselet_flame", bvh_cor),
                                  ("corselet_filigree", bvh_cor)):
                    idx = np.flatnonzero(P_id == PART_ID[pn])
                    if len(idx):
                        ds = np.array([ref_b.find_nearest(me.vertices[int(vi)].co)[3] * 1000.0 for vi in idx])
                        print("  GAP %-18s max %.2fmm  median %.2fmm" % (pn, float(ds.max()), float(np.median(ds))))

    if sewn_gaps_mm:
        print("sewn median gap:", ", ".join("%s=%.2fmm" % x for x in sewn_gaps_mm))
    return report


# ------------------------------------------------------------------ civil trousers shader & sheet hair

def _paint_civil_trousers(body_obj):
    """Paint dark grey civil trousers ONLY on leg/hip vertices (via attribute `es_pierna`, never bare arms)."""
    me = body_obj.data
    leg_names = {"Hips", "LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg", "LeftFoot", "RightFoot"}
    leg_cols = {vg.index for vg in body_obj.vertex_groups if vg.name in leg_names}
    is_leg = np.zeros(len(me.vertices), dtype=np.float32)
    for v in me.vertices:
        if v.co.z < 0.945 and v.co.z > 0.045:
            lw = sum(g.weight for g in v.groups if g.group in leg_cols)
            if lw > 0.5:
                is_leg[v.index] = 1.0
    if "es_pierna" in me.attributes:
        me.attributes.remove(me.attributes["es_pierna"])
    attr = me.attributes.new("es_pierna", "FLOAT", "POINT")
    attr.data.foreach_set("value", is_leg.tolist())

    col_lin = tuple(_srgb_to_lin(c) for c in BASE_COLORS["civil_trousers"]) + (1.0,)
    for mat in me.materials:
        if mat is None or not mat.use_nodes or "Face" in mat.name:
            continue
        nt = mat.node_tree
        if "custodia_trousers" in nt.nodes:
            continue
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None or not bsdf.inputs["Base Color"].is_linked:
            continue
        orig_link = bsdf.inputs["Base Color"].links[0]
        orig_socket = orig_link.from_socket
        nt.links.remove(orig_link)

        attr_n = nt.nodes.new("ShaderNodeAttribute")
        attr_n.attribute_name = "es_pierna"
        gt = nt.nodes.new("ShaderNodeMath")
        gt.operation = "GREATER_THAN"
        gt.inputs[1].default_value = 0.5
        mix = nt.nodes.new("ShaderNodeMix")
        mix.name = "custodia_trousers"
        mix.data_type = "RGBA"
        mix.inputs[7].default_value = col_lin

        nt.links.new(attr_n.outputs["Fac"], gt.inputs[0])
        nt.links.new(gt.outputs["Value"], mix.inputs["Factor"])
        nt.links.new(orig_socket, mix.inputs[6])
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])


def _attach_sheet_hair(body_obj, rig):
    """Attach male `despeinado` hair cleanly on Head bone, rotated pi to face -Y, tinted brown."""
    if not os.path.isfile(HAIR_FBX_MALE):
        raise FileNotFoundError("Missing male sheet hair FBX: %s" % HAIR_FBX_MALE)
    pg.reset_pose(rig)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.normpath(HAIR_FBX_MALE))
    added = [o for o in bpy.data.objects if o not in before]

    turn = bpy.data.objects.new("giro_pelo", None)
    bpy.context.scene.collection.objects.link(turn)
    turn.rotation_euler = (0.0, 0.0, math.pi)
    bpy.context.view_layer.update()
    keep = turn.matrix_world.copy()
    turn.parent = rig
    turn.parent_type = "BONE"
    turn.parent_bone = "Head"
    bpy.context.view_layer.update()
    turn.matrix_world = keep

    for o in added:
        if o.parent is None:
            o.parent = turn

    tint_lin = tuple(_srgb_to_lin(c) for c in HAIR_TINT_RGB) + (1.0,)
    for mat in {m for o in added if o.type == "MESH" for m in o.data.materials if m and m.use_nodes}:
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is not None and "custodia_hair_tint" not in nt.nodes:
            mix = nt.nodes.new("ShaderNodeMix")
            mix.name = "custodia_hair_tint"
            mix.data_type = "RGBA"
            mix.blend_type = "MULTIPLY"
            mix.inputs["Factor"].default_value = 1.0
            if bsdf.inputs["Base Color"].is_linked:
                nt.links.new(bsdf.inputs["Base Color"].links[0].from_socket, mix.inputs[6])
            mix.inputs[7].default_value = tint_lin
            nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    return [turn] + added


# ------------------------------------------------------------------ rendering & gallery sheets

def _setup_world_light():
    """Configure review HDRI lighting cleanly with studio exposure matching female sheets."""
    hdri_path = os.path.join(TEX_DIR, TEX_HDRI)
    if os.path.isfile(hdri_path) and hasattr(pp, "review_light"):
        try:
            pp.review_light()
            bpy.context.scene.view_settings.exposure = REVIEW_EXPOSURE
            return
        except Exception:
            pass
    scene = bpy.context.scene
    if scene.world is None:
        scene.world = bpy.data.worlds.new("CustodiaWorld")
    scene.world.use_nodes = True
    nt = scene.world.node_tree
    bg = next((n for n in nt.nodes if n.type == "BACKGROUND"), None)
    if bg:
        bg.inputs["Color"].default_value = (0.38, 0.40, 0.44, 1.0)
        bg.inputs["Strength"].default_value = 0.85
    scene.view_settings.exposure = REVIEW_EXPOSURE


def _render_tile(rig, objs, rz, label, out_path, pivot_z=0.92, ortho=2.05,
                 res_w=540, res_h=720, show_body=True, body_obj=None, pose_name="abajo",
                 hide_objs=()):
    """Render one crisp studio orthographic tile with properly positioned bottom label."""
    poses = _poses_m()
    pg.reset_pose(rig)
    if pose_name and poses.get(pose_name):
        poses[pose_name](rig, 1.0)
    for ob in objs:
        if ob.data.shape_keys:
            for kn in ("Custodia_SitDrape",) + tuple("Custodia_Pose_" + p for p in POSE_DRAPE_KEYS):
                if kn in ob.data.shape_keys.key_blocks:
                    target_val = 1.0 if ((kn == "Custodia_SitDrape" and pose_name == "sentada")
                                         or kn == "Custodia_Pose_" + pose_name) else 0.0
                    ob.data.shape_keys.key_blocks[kn].value = target_val
    if body_obj is not None:
        body_obj.hide_render = not show_body
    prev_hide = [(o, o.hide_render) for o in hide_objs]
    for o in hide_objs:
        o.hide_render = True

    scene = bpy.context.scene
    scene.render.resolution_x = res_w
    scene.render.resolution_y = res_h
    rig.rotation_mode = "XYZ"
    rig.rotation_euler = (0.0, 0.0, math.radians(rz))
    bpy.context.view_layer.update()

    cam = scene.camera
    if cam is None:
        cdata = bpy.data.cameras.new("CustodiaCam")
        cam = bpy.data.objects.new("CustodiaCam", cdata)
        scene.collection.objects.link(cam)
        scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = ortho
    pivot = Vector((0.0, 0.0, pivot_z))
    cam.location = pivot + Vector((0.0, -14.0, 0.0))
    cam.rotation_euler = (math.radians(90.0), 0.0, 0.0)

    # In Blender AUTO ortho_scale applies to max(res_x, res_y)
    h_view = ortho if res_h >= res_w else ortho * (res_h / float(res_w))
    w_view = ortho * (res_w / float(res_h)) if res_h >= res_w else ortho
    lbl = pg.label_obj(label)
    lbl.data.size = min(h_view * 0.036, w_view * 0.90 / max(len(label) * 0.55, 1.0))
    lbl.location = pivot + Vector((0.0, -5.0, -0.5 * h_view + h_view * 0.025))
    lbl.rotation_euler = (math.radians(90.0), 0.0, 0.0)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)

    bpy.data.objects.remove(lbl)
    rig.rotation_euler = (0.0, 0.0, 0.0)
    if body_obj is not None:
        body_obj.hide_render = False
    for o, h_prev in prev_hide:
        o.hide_render = h_prev
    for ob in objs:
        if ob.data.shape_keys:
            for kb in ob.data.shape_keys.key_blocks:
                if kb.name == "Custodia_SitDrape" or kb.name.startswith("Custodia_Pose_"):
                    kb.value = 0.0
    pg.reset_pose(rig)
    return out_path


def build_kit_for_seed(seed, body_obj, rig, skin, C, mats=None, only=None, fast_seed=False):
    """Build chest (on tela_base), gloves, and boots for the given variant seed."""
    cfg = variant_for_seed(seed)
    if mats is None:
        mats = build_materials(cfg["accent"])

    objs = []
    if only is None or PIECE_CHEST in only:
        chest_ob, under_ob = _build_habit_tela_base(body_obj, rig, cfg, mats, fast_seed=fast_seed)
        host = HostSurface(chest_ob)
        under_host = HostSurface(under_ob) if under_ob is not None else None
        hm = _build_hang_map(skin, host, under_host)

        chest_parts = []
        chest_parts += _build_bell_lining(chest_ob, rig)
        chest_parts += _build_yoke_seams(host, cfg)
        chest_parts += _build_collar_cord_and_flames(host, under_host, cfg)
        if cfg["coat"] == "surcoat":
            chest_parts += _build_surcoat_revers(host)
        if cfg["sleeves"] == "fitted":
            chest_parts += _build_fitted_cuffs(host, rig)
        elif cfg["sleeves"] == "rolled":
            chest_parts += _build_rolled_cuffs_and_bandages(host, skin, body_obj, rig, C)
        elif cfg["coat"] == "sleeveless":
            chest_parts += _build_sleeveless_rims_and_armlets(host, skin, body_obj, C)

        cors_parts, _, _ = _build_corselet_and_hangings(host, hm, skin, C, cfg)
        chest_parts += cors_parts
        chest_parts += _build_stole_tabard_sash(host, hm, skin, body_obj, cfg)
        chest_parts += _build_mantle(host, body_obj, rig, skin, cfg)

        _append_parts_to_object(chest_ob, chest_parts, skin, body_obj, rig, C,
                                base_part_tag="habit", under_ob=under_ob)
        if under_ob is not None:
            me_u = under_ob.data
            bpy.data.objects.remove(under_ob, do_unlink=True)
            bpy.data.meshes.remove(me_u)

        chest_ob["semilla"] = cfg["seed"]
        chest_ob["variantes"] = len(CHEST_TABLE)
        if not fast_seed:
            sit_drape_chest(chest_ob, body_obj, rig, skin)
            pose_map = _poses_m()
            for pname in POSE_DRAPE_KEYS:
                _pose_drape_free(chest_ob, body_obj, rig, skin, pname, pose_map[pname])
        objs.append(chest_ob)

    if only is None or PIECE_GLOVES in only:
        glove_ob = _assemble_new_piece(PIECE_GLOVES, build_gloves(skin, body_obj, C), mats, body_obj, rig, skin, C)
        objs.append(glove_ob)

    if only is None or PIECE_BOOTS in only:
        boot_ob = _assemble_new_piece(PIECE_BOOTS, build_boots(skin, body_obj, C), mats, body_obj, rig, skin, C)
        objs.append(boot_ob)

    return objs, cfg


def render_main_sheet(body_obj, rig, objs):
    os.makedirs(TILES_DIR, exist_ok=True)
    os.makedirs(GAL_DIR, exist_ok=True)
    specs_row1 = [
        ("Frente", 0, "abajo", True),
        ("Tres cuartos", -34, "abajo", True),
        ("Perfil izq.", -90, "abajo", True),
        ("Espalda", 180, "abajo", True),
    ]
    specs_row2 = [
        ("Paso", -35, "paso", True),
        ("Guardia", -30, "guardia", True),
        ("Brazos arriba", 0, "arriba", True),
        ("Sentado", -40, "sentada", True),
    ]
    rows = []
    for r_i, spec_row in enumerate((specs_row1, specs_row2)):
        line = []
        for c_i, (lbl, rz, pose, wb) in enumerate(spec_row):
            p = os.path.join(TILES_DIR, "m_%d_%d.png" % (r_i, c_i))
            line.append(_render_tile(rig, objs, rz, lbl, p, pivot_z=0.92, ortho=2.05,
                                     show_body=wb, body_obj=body_obj, pose_name=pose))
        rows.append(line)
    pg.stitch(rows, SHEET_MAIN)
    print("sheet:", SHEET_MAIN)


def render_detail_sheet(body_obj, rig, objs):
    os.makedirs(TILES_DIR, exist_ok=True)
    os.makedirs(GAL_DIR, exist_ok=True)
    chest_ob = next((o for o in objs if o.name == PIECE_CHEST), None)
    views = [
        [("Cuello y llamas", -18, 1.44, 0.54, ()),
         ("Corsete, tabardo y estola", 18, 0.78, 0.92, ()),
         ("Espalda: canesú y pliegues", 180, 1.14, 0.92, ())],
        [("Linterna izq.", -72, 0.86, 0.56, ()),
         ("Libro der. y guante", 68, 0.90, 0.56, ()),
         ("Botas blancas y rodilleras", -28, 0.34, 0.72, (chest_ob,) if chest_ob else ())],
    ]
    rows = []
    for r_i, row in enumerate(views):
        line = []
        for c_i, (lbl, rz, pz, sc, hide_l) in enumerate(row):
            p = os.path.join(TILES_DIR, "det_%d_%d.png" % (r_i, c_i))
            line.append(_render_tile(rig, objs, rz, lbl, p, pivot_z=pz, ortho=sc,
                                     res_w=600, res_h=600, show_body=True, body_obj=body_obj,
                                     pose_name="abajo", hide_objs=hide_l))
        rows.append(line)
    pg.stitch(rows, SHEET_DETAIL)
    print("sheet:", SHEET_DETAIL)


def render_variants_sheet(body_obj, rig, skin, C, fixed_gloves, fixed_boots, mats_cache=None):
    """Render all 8 SHEET_SEEDS variants into docs/galeria/personajes/sanador_custodia/custodia_m_semillas.png.
    Reuses body, gloves, boots & cached accent materials, building chest only at SEED_SUBDIV for speed."""
    os.makedirs(TILES_DIR, exist_ok=True)
    os.makedirs(GAL_DIR, exist_ok=True)
    if mats_cache is None:
        mats_cache = {}
    rows = [[], []]
    for idx, (seed, cfg, label) in enumerate(SHEET_SEEDS):
        accent = cfg[5]
        if accent not in mats_cache:
            mats_cache[accent] = build_materials(accent)
        var_objs, _ = build_kit_for_seed(seed, body_obj, rig, skin, C,
                                         mats=mats_cache[accent], only=(PIECE_CHEST,), fast_seed=True)
        all_v = var_objs + [fixed_gloves, fixed_boots]
        p = os.path.join(TILES_DIR, "var_%d.png" % idx)
        title = "Semilla %d · %s" % (seed, label)
        _render_tile(rig, all_v, -26, title, p, pivot_z=0.92, ortho=2.10,
                     res_w=540, res_h=760, show_body=True, body_obj=body_obj, pose_name="abajo")
        rows[idx // 4].append(p)
        for o in var_objs:
            me_o = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.meshes.remove(me_o)
    pg.stitch(rows, SHEET_SEEDS_PATH)
    print("sheet:", SHEET_SEEDS_PATH)


def laminas_from_tiles():
    """Re-stitch existing PNG tiles into gallery sheets without running Blender."""
    try:
        from PIL import Image
    except ImportError as exc:
        raise RuntimeError("Pillow is required for `laminas` mode outside Blender") from exc

    def stitch_grid(grid_names, out_path):
        imgs = [[Image.open(os.path.join(TILES_DIR, fn)) for fn in row] for row in grid_names]
        w, h = imgs[0][0].size
        canvas = Image.new("RGBA", (w * len(imgs[0]), h * len(imgs)), (255, 255, 255, 255))
        for r, row in enumerate(imgs):
            for c, im in enumerate(row):
                canvas.paste(im.resize((w, h)), (c * w, r * h))
        os.makedirs(os.path.dirname(out_path), exist_ok=True)
        canvas.save(out_path)
        print("stitched:", out_path)

    if os.path.isfile(os.path.join(TILES_DIR, "m_0_0.png")):
        stitch_grid([["m_%d_%d.png" % (r, c) for c in range(4)] for r in range(2)], SHEET_MAIN)
    if os.path.isfile(os.path.join(TILES_DIR, "det_0_0.png")):
        stitch_grid([["det_%d_%d.png" % (r, c) for c in range(3)] for r in range(2)], SHEET_DETAIL)
    if os.path.isfile(os.path.join(TILES_DIR, "var_0.png")):
        stitch_grid([["var_%d.png" % (r * 4 + c) for c in range(4)] for r in range(2)], SHEET_SEEDS_PATH)


# ------------------------------------------------------------------ export (textures + FBX)

def export_maps_and_fbx(rig, objs):
    """Bake/export Unity PBR maps and clean modular FBX files with verified kit custom properties."""
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(MAPS_DIR, exist_ok=True)

    for ob in objs:
        if ob.data.shape_keys:
            for kb_name in [k.name for k in ob.data.shape_keys.key_blocks
                            if k.name == "Custodia_SitDrape" or k.name.startswith("Custodia_Pose_")]:
                ob.shape_key_remove(ob.data.shape_keys.key_blocks[kb_name])
        me = ob.data
        used_mats = sorted({p.material_index for p in me.polygons})
        if len(used_mats) < len(me.materials):
            remap = {old_i: new_i for new_i, old_i in enumerate(used_mats)}
            kept_mats = [me.materials[i] for i in used_mats]
            new_idx = np.array([remap[p.material_index] for p in me.polygons], dtype=np.int32)
            me.materials.clear()
            for km in kept_mats:
                me.materials.append(km)
            me.polygons.foreach_set("material_index", new_idx)
        ob["rareza"] = SET_RARITY
        ob["juego"] = SET_NAME
        ob["material"] = SET_MATERIAL
        ob["peso"] = SET_WEIGHT

    rot_y = Matrix.Rotation(math.pi, 4, "Z")
    for ob in objs:
        ob.data.transform(rot_y, shape_keys=True)
    rig.data.transform(rot_y)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    pg.reset_pose(rig)

    want_stats = {ob.name: ap.mesh_stats(ob) for ob in objs}
    exported = []
    for ob in objs:
        fbx_path = os.path.join(OUT_DIR, ob.name + ".fbx")
        for o in bpy.context.scene.objects:
            o.select_set(o == ob or o == rig)
        bpy.ops.export_scene.fbx(
            filepath=fbx_path, use_selection=True, object_types={"MESH", "ARMATURE"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
            bake_space_transform=False, axis_forward="-Z", axis_up="Y",
            mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=False,
            add_leaf_bones=False, use_armature_deform_only=True,
            armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
            bake_anim=False, use_custom_props=True, use_metadata=False,
        )
        exported.append((ob.name, fbx_path))

    for name, fbx_path in exported:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=fbx_path)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
        assert len(arms) == 1, arms
        assert [o.name for o in meshes] == [name], ([o.name for o in meshes], name)
        m_ob = meshes[0]
        bad = ap.check_stats(want_stats[name], ap.mesh_stats(m_ob))
        assert not bad, (name, bad)
        assert m_ob.get("rareza") == SET_RARITY and m_ob.get("juego") == SET_NAME, dict(m_ob.items())
        assert m_ob.get("material") == SET_MATERIAL and m_ob.get("peso") == SET_WEIGHT, dict(m_ob.items())
        print("verify OK:", fbx_path, "props OK")


# ------------------------------------------------------------------ numpy self-check (works without Blender)

def _self_check():
    """Validate CHEST_TABLE, axis rules, uniqueness and SHEET_SEEDS strictly via numpy/Python."""
    assert len(CHEST_TABLE) == 1296, "Expected 1296 valid variants, got %d" % len(CHEST_TABLE)
    assert len(set(CHEST_TABLE)) == len(CHEST_TABLE), "Duplicate configs found in CHEST_TABLE"
    assert CHEST_TABLE[0] == BASE_CFG, "Seed 0 must equal BASE_CFG"

    for cfg in CHEST_TABLE:
        coat, slv, mantle, st, hang, accent = cfg
        if slv == "rolled":
            assert coat in ("short", "surcoat"), "Invalid rolled sleeve on %s" % (cfg,)
        if coat == "sleeveless":
            assert slv == "armlets", "Sleeveless must pair with armlets on %s" % (cfg,)
        else:
            assert slv != "armlets", "Non-sleeveless cannot use armlets on %s" % (cfg,)

    assert len(SHEET_SEEDS) == 8, "SHEET_SEEDS must contain exactly 8 seeds"
    assert SHEET_SEEDS[0][0] == 0 and SHEET_SEEDS[0][1] == BASE_CFG

    covered = [set() for _ in range(6)]
    for seed, cfg, lbl in SHEET_SEEDS:
        assert CHEST_TABLE[seed] == cfg
        assert "\n" not in lbl and len(lbl) > 8, "Label must be a single descriptive Spanish line"
        for k, val in enumerate(cfg):
            covered[k].add(val)

    expected = (set(COATS), set(SLEEVES), set(MANTLES), set(STOLE_TABARDS), set(HANGS), set(ACCENTS))
    for k, (got_set, want_set) in enumerate(zip(covered, expected)):
        assert got_set == want_set, "Axis %d missing values: %s" % (k, want_set - got_set)

    A = np.broadcast_to(np.eye(3, dtype=np.float64), (4, 3, 3)).copy()
    b = np.ones((4, 3), dtype=np.float64)
    sol = np.linalg.solve(A, b[..., None])[..., 0]
    assert sol.shape == (4, 3) and np.allclose(sol, 1.0)

    sample = np.linspace(0.0, 1.0, 17)
    rt = _lin_to_srgb(_srgb_to_lin(sample))
    assert np.max(np.abs(rt - sample)) < 1e-6

    print("SELF-CHECK OK: %d seeds in CHEST_TABLE" % len(CHEST_TABLE))
    for seed, cfg, lbl in SHEET_SEEDS:
        print("  seed %4d  %-62s | %s" % (seed, str(cfg), lbl))


# ------------------------------------------------------------------ CLI entry

def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "selfcheck" in args or not HAS_BLENDER:
        if "laminas" in args:
            laminas_from_tiles()
            return
        _self_check()
        return

    if "laminas" in args:
        laminas_from_tiles()
        return

    sys.stdout.reconfigure(line_buffering=True)
    seed = int(args[args.index("seed") + 1]) if "seed" in args else 0
    _self_check()

    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(TILES_DIR, exist_ok=True)
    os.makedirs(GAL_DIR, exist_ok=True)

    tb.use_male()
    body_obj, rig = pg.open_sex("m")
    skin = bf.Skin(body_obj)
    C = cl.Ctx(skin, rig, "m")

    _setup_world_light()
    objs, cfg = build_kit_for_seed(seed, body_obj, rig, skin, C)
    print("built seed %d: %s" % (seed, cfg))

    if seed == 0 and not any(a in args for a in ("medir", "semillas", "detalle")):
        bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

    measure(body_obj, rig, objs)
    if "medir" in args:
        return

    _paint_civil_trousers(body_obj)
    hair_objs = _attach_sheet_hair(body_obj, rig)

    if "semillas" in args or "variantes" in args:
        gloves_ob = next(o for o in objs if o.name == PIECE_GLOVES)
        boots_ob = next(o for o in objs if o.name == PIECE_BOOTS)
        render_variants_sheet(body_obj, rig, skin, C, gloves_ob, boots_ob,
                              mats_cache={cfg["accent"]: list(objs[0].data.materials)})
    elif "detalle" in args:
        render_detail_sheet(body_obj, rig, objs)
    else:
        render_main_sheet(body_obj, rig, objs)
        render_detail_sheet(body_obj, rig, objs)
        gloves_ob = next(o for o in objs if o.name == PIECE_GLOVES)
        boots_ob = next(o for o in objs if o.name == PIECE_BOOTS)
        render_variants_sheet(body_obj, rig, skin, C, gloves_ob, boots_ob,
                              mats_cache={cfg["accent"]: list(objs[0].data.materials)})

    for ho in hair_objs:
        if ho.name in bpy.data.objects:
            bpy.data.objects.remove(ho, do_unlink=True)

    if seed == 0 and not any(a in args for a in ("semillas", "variantes", "detalle")):
        export_maps_and_fbx(rig, objs)


if __name__ == "__main__":
    main()
