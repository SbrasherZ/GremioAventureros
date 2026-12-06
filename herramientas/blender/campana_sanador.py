"""The woman's civil village dress set ("Ropa civil femenina"),
with seed variants across chest (civil_vestido_pecho_f) and legs (civil_vestido_piernas_f),
and fixed forearm wraps (civil_vestido_guantes_f) and lace-up boots (civil_vestido_botas_f).

    python campana_sanador.py                                                                     (numpy self-check of seed tables & SHEET_SEEDS)
    python campana_sanador.py laminas                                                             (system Python with Pillow: gallery sheets from tiles)
    blender --background --factory-startup --python campana_sanador.py -- [seed=N] [nokeys] [denso] [medir] [nosheet] [foto=frente|det_... ...] [px=600] [semillas=0,...] [bustosem=b100]
    blender --background --factory-startup --python campana_sanador.py -- seed=N nosheet export   (once per sheet seed; k=0 also exports wraps, boots & maps)
    blender --background --factory-startup --python campana_sanador.py -- mapas                   (maps only)
    ... -- solohoja [foto=...] [px=600] [semillas=0,...] [bustosem=b100] | solomedir              (on the saved kit)

Four objects: civil_vestido_{pecho,guantes,piernas,botas}_f. Hanging sheets (skirt, lower half of apron,
apron bow tails) carry `libre` for Unity Cloth.
Out: salida/Armaduras/civil_vestido_f.blend, tiles in salida/Armaduras/_tiles_civil_vestido/,
sheets in docs/galeria/personajes/ropa_civil_f/ (civil_vestido.png, civil_vestido_detalle.png, civil_vestido_semillas.png, civil_vestido_semillas_b100.png).
"""
import itertools
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_civil_vestido")
SHEET_DIR = os.path.join(GALLERY, "ropa_civil_f")

TILE_BASE_PX = 420
DETAIL_PX = 1200
DETAIL_SPECS = (
    ("det_escote", 12, 0.740, 0.25, "escote, bandolera y viales"),
    ("det_cintura", 26, 0.600, 0.27, "cintura, delantal y bolsa"),
    ("det_vendas", 68, 0.540, 0.26, "mangas y vendas con broches"),
    ("det_botas", 24, 0.240, 0.36, "delantal, falda y botas"),
)


def sheets():
    """Build gallery overview and detail sheets from rendered tiles (under 1600 px)."""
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

    board("civil_vestido.png",
          [[("frente", "Ropa civil: frente"), ("34", "tres cuartos"), ("perfil", "perfil"), ("espalda", "espalda")],
           [("34izq", "tres cuartos izq."), ("34atras", "tres cuartos detrás"), ("p_correr", "correr"), ("p_sentada", "sentada")]],
          400, 660)
    board("civil_vestido_detalle.png",
          [[(DETAIL_SPECS[0][0], DETAIL_SPECS[0][4]), (DETAIL_SPECS[1][0], DETAIL_SPECS[1][4])],
           [(DETAIL_SPECS[2][0], DETAIL_SPECS[2][4]), (DETAIL_SPECS[3][0], DETAIL_SPECS[3][4])]],
          DETAIL_PX, DETAIL_PX)


if "laminas" in sys.argv and "--" not in sys.argv:
    sheets()
    sys.exit(0)


# ------------------------------------------------------------------ named measurements & palette (metres, rad)

def _hex_srgb(h):
    """Hex '#rrggbb' -> sRGB [0..1] triple."""
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


RARITY, SETNAME = "Comun", "Ropa civil femenina"
MATERIAL_TAG, WEIGHT_TAG = "Tela", "Ligera"
NAMES = dict(chest="pecho", arms="guantes", legs="piernas", feet="botas")
SLOTS = tuple(NAMES)

# Material slots (17 slots; unused slots popped on FBX export)
(LEA, LEA_DARK, BRASS, CREAM_LEA, LINEN_CREAM, PLUM,
 VIAL_RED, VIAL_GREEN, VIAL_BLUE, CORK, LEAF,
 AC_LAVENDER, AC_SLATE, AC_ROSE, AC_SAND,
 EM_HALF, EM_LONG) = range(17)

TRIS = dict(chest=11200, arms=7600, legs=8800, feet=5200)

# Palette (sRGB): pp.pbr_mat converts sRGB->linear->sRGB once inside pp.unity_maps
ACCENT_NAMES = ("lavender", "slate", "rose", "sand")
ACCENT_SRGB = dict(
    lavender=_hex_srgb("#8f82ad"),
    slate=_hex_srgb("#5c7896"),
    rose=_hex_srgb("#a86b7a"),
    sand=_hex_srgb("#b89f7d"),
)
ACCENT_SLOTS = dict(zip(ACCENT_NAMES, (AC_LAVENDER, AC_SLATE, AC_ROSE, AC_SAND)))

PAL = dict(
    lea=_hex_srgb("#7a5233"),                   # brown leather for bandolier, satchel, boots, low belt
    lea_dark=_hex_srgb("#4f3520"),              # dark brown leather for flaps, loops, soles, straps
    brass=_hex_srgb("#c4943a"),                 # warm brass for eyelets, buckles, clasps
    cream_lea=(0.86, 0.82, 0.73),               # light cream leather for boot cuffs
    linen_cream=_hex_srgb("#efe6d2"),           # cream linen for apron, bandages, laces, ruffles, trims
    linen_cream_d=_hex_srgb("#d9ccb0"),         # darker cream accent for stitching
    plum=_hex_srgb("#5b4a6e"),                  # plum trim, lining, and Seven Lamps embroidery
    plum_d=_hex_srgb("#3f324e"),                # darker plum outline thread
    vial_red=_hex_srgb("#b8443c"),
    vial_green=_hex_srgb("#5f9a52"),
    vial_blue=_hex_srgb("#4f7fb8"),
    cork=_hex_srgb("#c9a77a"),
    leaf=_hex_srgb("#5e7d4a"),
)
VIAL_MATS = (VIAL_RED, VIAL_GREEN, VIAL_BLUE, VIAL_RED, VIAL_GREEN)

# Texture config constants (only Poly Haven maps present in descargas/polyhaven)
LINEN_REP = 9.0
LINEN_NOR = 1.1
LINEN_MIX = 0.28
LINEN_GRAIN = 2.4
LINEN_ROUGH = (0.55, 0.86)
LINEN_SHEEN = 0.32

WHITE_LEA_REP = 6.0                             # rep x2 vs base leather (3.0) so light leather reads fine
WHITE_LEA_NOR = 0.6
WHITE_LEA_MIX = 0.20
WHITE_LEA_GRAIN = 2.4
WHITE_LEA_ROUGH = (0.46, 0.74)

BROWN_LEA_REP = 3.5
BROWN_LEA_NOR = 1.1
BROWN_LEA_MIX = 0.55
BROWN_LEA_GRAIN = 3.2
BROWN_LEA_ROUGH = (0.45, 0.78)

# Bodice & necklines (1.70 m female VRoid body; bust peak at z=1.244, x=+-0.066)
BUST_DY_MAX = 0.095                             # m: nipple forward travel from basis to Bust_Max
BODICE_BOT = 0.925                              # m: bodice bottom tucked inside skirt (even below low-rise)
BODICE_EASE = 0.0052                            # m: linen ease over torso skin (>= 4 mm after decimation)
BODICE_MIN_CLEAR = 0.0052                       # m: minimum vertex/triangle clearance over skin across bust keys
BODICE_ARM_W = 0.45                             # arm weight limit closing bodice at side bust/armpit
BODICE_BRIDGE_V = 0.072                         # m: under-bust vertical closing so cloth spans crease
BODICE_CREASE_ZONE = (1.10, 1.21, 0.135)        # m (z_lo, z_hi, x_max) for under-bust crease bridge
BODICE_CREASE_FADE_Z = 0.025
BODICE_CREASE_MIN = (0.0052, 0.0084)            # m: min under-bust crease clearance (b0 -> b100)
BODICE_CREASE_MAX = (0.0068, 0.0098)            # m: max under-bust crease clearance (b0 -> b100)
BODICE_CREASE_CENTER_X = 0.042                  # m: keep cleavage bridge un-clamped inside |x|
BODICE_REMAP_U = 0.45
BODICE_BUST_SMOOTH = 8
BODICE_BUST_OUTWARD = 28
BODICE_BUST_ZONE = (1.10, 1.33, 0.148)
BODICE_BUST_BORDER_FADE = 0.016                 # m from border over which outward bust push fades in
CHEST_LIGHT_CAP = 0.0012
ARMS_LIGHT_CAP = 0.0005
BODICE_WALL_CLEAR = 0.0002
YOKE_MIN_CLEAR = 0.0022
BODICE_OFF_EDGE_ROLL = 0.0026                   # >= 2.5 mm rolled hem lip
BODICE_OFF_ROLL_W = 0.0045
BODICE_OFF_ROLL_Z_MIN = 1.22
BODICE_BOT_FOLD_FADE = 0.022                    # m: fold fade above waist seam / cropped bottom hem
BODICE_CHEST_EASE = 0.0010
BODICE_FOLD_W = 0.0105
BODICE_FOLD_POWER = 1.0
BODICE_FOLD_SMOOTH_ROUNDS = 2
BODICE_DRAG_FOLDS = (
    (1.198, 0.098, 0.0022),
    (1.174, 0.104, 0.0020),
    (1.150, 0.100, 0.0017),
)                                               # 3 wide soft under-bust drag folds (>= 19 cm)
BODICE_TENSION_FOLDS = (
    ((0.078, 1.256), (0.138, 1.280), 0.0095, 0.0014),
)                                               # 1 wide bust-to-armpit tension fold/side

# Sweetheart neckline showing cleavage above center dip; bodice bridges smoothly under bust to waist seam
SWEETHEART = dict(
    dip_z=1.250,                                # m: center front sweetheart dip (top of cleavage)
    cup_z=1.312,                                # m: sweetheart crest over each breast peak (x = nipS)
    sh_z=1.382,                                 # m: shoulder rise at collarbone/armhole inner corner
    arm_z=1.235,                                # m: side armhole floor
    back_z=1.345,                               # m: back neckline height
    dip_drop_max=0.016,                         # m: dip lowering at Bust_Max
    x_out=(0.076, 0.068),
    z_fade=(1.12, 1.40),
)
CROP_BOT = dict(center=1.132, side=1.154, back=1.148, bust_drop=0.022)
OFF_TOP_Z = (1.286, 1.266)                      # m: off-shoulder top edge (front over upper bust, back)
NECK_PIPING_W = 0.0056
NECK_PIPING_T = 0.0026                          # >= 2.5 mm visible rolled edge
BODICE_RIM_STEP = 0.0032
BODICE_RIM_SMOOTH = 6
BODICE_RIM_PLACE_SMOOTH = 4
BODICE_RIM_NRM_SMOOTH = 4
BODICE_RIM_INSET = 0.0012
BODICE_RIM_IN_SINK = -0.0016
BODICE_RIM_OUT_SINK = -0.0006
BODICE_RIM_SKIN_CLEAR = 0.0022                  # m: min clearance of analytic neck rim over skin
BODICE_HOLE_WALL_DEPTH = 0.0012
BODICE_DESPIKE_DOT = 0.25
BODICE_DESPIKE_ROUNDS = 4
BODICE_DESPIKE_SPIKE_MM = 0.0015

# Back open laced slit (off_shoulder variant)
BACK_SLIT = dict(z0=1.158, z1=1.244, half_w=0.032, grow_w=0.004, pad=0.028, band=0.018)
BACK_SLIT_SDF_N = 96
BACK_SLIT_CUT_SNAP = 0.05
BACK_SLIT_INNER_DROP_EPS = 0.0002
BACK_SLIT_WALL_DROP_MARGIN = 0.0015
BACK_SLIT_RIM_W = 0.0055
BACK_SLIT_RIM_T = 0.0022
BACK_SLIT_RIM_STEP = 0.0018
BACK_SLIT_LACE_CROSSINGS = 3
BACK_SLIT_CORD_R = 0.0014
BACK_SLIT_CORD_SEC = 8
BACK_SLIT_CORD_OFF = (0.0009, 0.0015)
BACK_SLIT_CORD_STEPS = 10
BACK_SLIT_EYELET_R = 0.0028
BACK_SLIT_EYELET_R_IN = 0.0013
BACK_SLIT_EYELET_H = 0.0012
BACK_SLIT_EYELET_Z_PAD = 0.014
BACK_SLIT_EDGE_PAD = 0.0055

# Off-shoulder cream ruffle (off_shoulder variant)
RUFFLE = dict(
    nu=96, nv=10, drop=0.054, flare=0.016, waves=10, wave_amp=0.0068,
    thick=0.0024, ease=0.0024, clear=0.0035, hem_wave=0.0045,
)

# Sleeves (puff with 1 cm cream elastic cuff / elbow with turned-back cream cuff / none; 2.5 mm rolled hems)
SLEEVE_ROLLED_THICK = 0.0025                    # m: 2.5 mm rolled hem thickness on sleeves
SLEEVE_ROLLED_STEPS = 4                         # semicircular rolled lip segments at each rim
SLEEVE_PUFF = dict(
    x_top=0.165, x_band0=0.272, x_band1=0.282,
    puff=0.020, folds=6, fold_amp=0.0045,
    thick=SLEEVE_ROLLED_THICK, ease=0.0052, down_clear=0.0038, n=48, rows=18,
)
SLEEVE_ELBOW = dict(
    start_off=0.016, end_off=0.018, cuff_len=0.034, cuff_lift=(0.0028, 0.0052),
    fold_amp=0.0032, folds=4, thick=SLEEVE_ROLLED_THICK, ease=0.0058, down_clear=0.0038, n=48, rows=20,
)

# Bandolier (right shoulder to left hip, 5 glass vials, brass buckle) & 4-pouch belt & left-hip herb satchel
BANDOLIER_W = 0.026
BANDOLIER_T = 0.0032
BANDOLIER_EASE = 0.0014                         # tucked onto bodice/skin (gap < 3 mm)
BANDOLIER_SH_X = (-0.082, -0.074)               # m: right shoulder strap crossing X (front/back -> crest)
BANDOLIER_SH_SKIN_X = 0.125                     # m: |x| torso+shoulder mask for bandolier skin BVH
BANDOLIER_HIP_BELT_OFF = 0.018                  # m above pouch belt where bandolier meets left hip
BANDOLIER_BUCKLE = (0.022, 0.021, 0.0032, 0.0020)
BANDOLIER_BUCKLE_U = 0.19                       # normalized front diagonal position (flat upper chest)
BANDOLIER_BUCKLE_SINK = -0.0009                 # m relative to strap top surface (sewn flat, gap < 2 mm)
VIAL_COUNT = 5
VIAL_T_SPAN = (0.29, 0.65)                      # normalized path positions along front chest/bodice
VIAL_R = 0.0052
VIAL_H = 0.022
VIAL_NECK_R = 0.0038
VIAL_NECK_H = 0.0042
VIAL_CORK_R = 0.0030
VIAL_CORK_H = 0.0050
VIAL_LOOP_W = 0.0075
VIAL_LOOP_T = 0.0018

POUCH_BELT = dict(z_full=0.994, z_crop=0.954, w=0.024, t=0.0035, buckle=(0.036, 0.032, 0.0045, 0.0040))
POUCH_BELT_ANGLES = (-0.64, -0.32, 0.32, 0.64)  # 4 small pouches around front-sides
POUCH_SMALL = (0.042, 0.048, 0.020)             # (w, h, depth)
LOW_BELT = dict(z=0.954, w=0.020, t=0.0032, buckle=(0.032, 0.028, 0.0040, 0.0036))

SATCHEL_T = 1.06                                # rad: left hip (+X)
SATCHEL_Z_FULL = 0.946
SATCHEL_Z_CROP = 0.908
SATCHEL_SIZE = (0.068, 0.078, 0.028)            # (w, h, depth)
SATCHEL_OUT = (0.024, 0.032)
SATCHEL_STRAP_W = 0.011
SATCHEL_SPRIG_LEN = 0.038

# Forearm bandage wraps (gloves slot: cream linen spirals wrist -> under elbow, 2 brass clasps, hands bare)
WRAP_WIDTH = 0.028
WRAP_PITCH = 0.017                              # 11 mm overlap per spiral turn
WRAP_THICK = 0.0012
WRAP_LIFT = 0.0008
WRAP_LINER_EASE = 0.0014
WRAP_WRIST_OFF = -0.010                         # m relative to Hand head
WRAP_ELBOW_OFF = 0.034                          # m past LowerArm head (just under elbow)
WRAP_NPHI = 40
WRAP_STEPS_PER_TURN = 24
WRAP_CLASP_S = (0.26, 0.80)                     # normalized along forearm LowerArm -> Hand (2 clasps/arm)
WRAP_CLASP_SZ = (0.015, 0.011, 0.0026)

# Legs: skirt & apron
SKIRT_TOP = 0.975                               # m: waist seam skirt top (overlaps bodice bottom)
RISE_DROP = 0.022                               # m: low-rise drop for cropped variant (covers panty line under belt)
SKIRT_EASE_WAIST = (0.0054, 0.0082)             # m: waist skirt clears bodice cleanly at waist seam
SKIRT_EASE_LOW = (0.0038, 0.0076)
PANTY_TOP = 0.964
PANTY_COVER = 0.006
YOKE_TOP = 1.042
YOKE_LOW_TOP = 0.964
YOKE_IN, YOKE_OUT, YOKE_LOW_OUT = -0.016, 0.042, 0.018
SKIRT_HEM_Z = dict(mini=0.720, low=0.695, long_slit=0.490)
SKIRT_NU = 96
SKIRT_NV = dict(mini=14, low=14, long_slit=22)
SKIRT_FOLDS = 8                                 # wide soft folds (reads as linen dress, not stiff pleated skirt)
SKIRT_FOLD_AMP = 0.0085
SKIRT_FLARE = 0.18
SKIRT_THICK = 0.0028
SKIRT_HEM_TRIM = 0.018
SKIRT_HEM_WAVES = 7
SKIRT_HEM_WAVE_AMP = 0.0055
SKIRT_HEM_LIFT = 0.0016
SKIRT_SLIT_T = -0.68                            # rad: right hip/thigh high slit
SKIRT_SLIT_TOP_Z = 0.938                        # m: slit rises up to right hip
SKIRT_SLIT_HALF_OPEN = 0.26                     # rad: half opening of slit at knee hem
SKIRT_SLIT_TRIM_COLS = 2

APRON_TUCK = 0.0040                             # m below dress waist seam (tucked cleanly under cream band)
APRON_TUCK_EASE = 0.0009                        # m: tucked top clearance over skirt inside band
APRON_TUCK_RAMP = (0.006, 0.015)                # m drop over which apron clears band into full over-skirt ease
APRON_HALF_W = (0.195, 0.220)                   # m: (top, bottom) width of half apron
APRON_LONG_W = (0.205, 0.255)                   # m: (top, bottom) width of long knee apron
APRON_HALF_CLEAR_HEM = 0.030                    # m: ends 3 cm above skirt hem
APRON_LONG_CLEAR_HEM = 0.015                    # m: ends at knee (0.505 m) above skirt hem
APRON_THICK = 0.0024
APRON_OVER_SKIRT = (0.0032, 0.0056)             # m: clearance over skirt outer surface
APRON_EXTRA_FLARE = 0.015                       # gentle extra flare over skirt (hm_apron already has SKIRT_FLARE)
APRON_NU = 25
APRON_NV = dict(half=18, long=26)
APRON_HALF_CANVAS = (0.24, 0.30)
APRON_LONG_CANVAS = (0.28, 0.52)
APRON_EMBLEM_R = 0.032                          # m: Seven Lamps outer emblem radius
APRON_BAND_H = 0.016                            # m: cream waistband sewn along dress waist seam
APRON_BAND_WAIST_DROP = 0.0020                  # m below skirt_top so band straddles dress waist seam
APRON_BAND_EASE = 0.0013                        # m: flush over skirt & tucked apron top (< 3 mm gap)
APRON_BAND_THICK = 0.0015
APRON_BAND_DRESS_CLEAR = 0.0010                 # m: flush sewn clearance onto dress bodice (< 3 mm)
APRON_BAND_SMOOTH = 4
APRON_LOW_TIE_DROP = 0.011                      # m below low-rise skirt_top (just under LOW_BELT)
APRON_BOW_OFF = 0.0022
APRON_BOW_TAIL_LEN = 0.130

# Boots: knee-high brown leather boots with cream front laces & folded cream cuff
BOOT = dict(z0=0.150, z1=0.455, cuff_lo=0.402, cuff_hi=0.458, heel=-0.0200, back=0.048, arch=-0.0020)
BOOT_LACE_ZS = (0.215, 0.392)                   # m: front lacing span below cuff
BOOT_LACE_CROSSINGS = 7
BOOT_LACE_HALF = 0.015
BOOT_LACE_R = 0.0014
BOOT_EYELET_R = 0.0024

# Seated drape
SIT_LAP = dict(
    lap_clear=0.009, knee_r=0.026, knee_hang_clear=0.022, knee_max_fwd=0.028,
    seat_clear=0.012, hang_clear=0.010, thigh_x=0.083, thigh_bridge=0.007,
    nx=15, ny=48, x_span=0.14, relax_rounds=4, relax_alpha=0.50,
    min_clear=0.0036, max_clear=0.0062, settle=0.055,
)

# Per-part tags for measure() GAP & PEN
PART_NAMES = (
    "none",
    "bodice", "bodice_rim", "back_slit_rim", "back_laces", "back_eyelets",
    "ruffle",
    "sleeves", "sleeve_bands",
    "bandolier", "bandolier_buckle", "vials", "vial_loops",
    "pouch_belt", "pouches", "satchel", "satchel_sprig",
    "wraps", "wrap_clasps_L", "wrap_clasps_R",
    "yoke", "skirt", "low_belt", "apron", "apron_band", "apron_bow",
    "boots", "boot_cuff", "boot_laces", "boot_eyelets",
)
PART_ID = {n: i for i, n in enumerate(PART_NAMES)}
PEN_DEPTH = 0.0015

# ------------------------------------------------------------------ seed tables & SHEET_SEEDS (pure Python / numpy)

TOPS = ("sweetheart", "cropped", "off_shoulder")
SLEEVES = ("puff", "elbow", "none")
CARRIES = ("bandolier", "pouch_belt", "both")
APRONS = ("half", "long", "none")
APRON_ROLLS = ("half", "half", "long", "none", "none")         # 5 slots -> 2 * 5 = 10 (coprime with 27)
RISES = ("waist", "low")
ACCENTS = ACCENT_NAMES                                          # 4 colours shared across chest and legs

BASE_CHEST = dict(top="sweetheart", sleeves="puff", carry="bandolier", accent="lavender")
BASE_LEGS = dict(rise="waist", apron="half")

LABELS_ES = dict(
    top=dict(sweetheart="corazón", cropped="corto", off_shoulder="hombros"),
    sleeves=dict(puff="globo", elbow="codo", none="sin mangas"),
    carry=dict(bandolier="bandolera", pouch_belt="cinto bolsas", both="ambos"),
    apron=dict(half="delantal", long="delantal largo", none="sin delantal"),
    accent=dict(lavender="lavanda", slate="pizarra", rose="rosa", sand="arena"),
)
SHEET_LABEL = dict(h=38, ortho=4.20, size=0.118, max_w=4.00)

# 8 targets covering every axis value + the approved sketch variants (seed 0 first)
SHEET_TARGETS = (
    (dict(top="sweetheart", sleeves="puff", carry="bandolier", accent="lavender"),
     dict(rise="waist", apron="half")),
    (dict(top="cropped", sleeves="puff", carry="bandolier", accent="slate"),
     dict(rise="low", apron="half")),
    (dict(top="sweetheart", sleeves="elbow", carry="bandolier", accent="rose"),
     dict(rise="waist", apron="long")),
    (dict(top="off_shoulder", sleeves="none", carry="pouch_belt", accent="sand"),
     dict(rise="waist", apron="half")),
    (dict(top="sweetheart", sleeves="puff", carry="both", accent="lavender"),
     dict(rise="waist", apron="half")),
    (dict(top="cropped", sleeves="elbow", carry="pouch_belt", accent="rose"),
     dict(rise="low", apron="none")),
    (dict(top="off_shoulder", sleeves="elbow", carry="both", accent="slate"),
     dict(rise="waist", apron="long")),
    (dict(top="cropped", sleeves="none", carry="both", accent="sand"),
     dict(rise="low", apron="none")),
)

_SLOT_CACHE = {}


def _ordered_non_accent(combos, base, step, off):
    assert len(set(combos)) == len(combos) and combos[0] == base
    n_rest = len(combos) - 1
    assert math.gcd(step, n_rest) == 1
    o = [base] + [combos[1 + ((k * step + off) % n_rest)] for k in range(n_rest)]
    assert len(o) == len(combos) and len(set(o)) == len(o)
    return o


def _chest_non_accent():
    if "chest" not in _SLOT_CACHE:
        allc = list(itertools.product(TOPS, SLEEVES, CARRIES))          # 3 x 3 x 3 = 27
        _SLOT_CACHE["chest"] = _ordered_non_accent(allc, ("sweetheart", "puff", "bandolier"), 7, 3)
    return _SLOT_CACHE["chest"]


def _legs_non_accent():
    if "legs" not in _SLOT_CACHE:
        allc = list(itertools.product(RISES, range(len(APRON_ROLLS))))  # 2 x 5 = 10
        _SLOT_CACHE["legs"] = _ordered_non_accent(allc, ("waist", 0), 5, 1)
    return _SLOT_CACHE["legs"]


def seeds(slot=None):
    """Number of variants per independent seeded slot (chest=108, legs=40)."""
    nc = len(ACCENTS) * len(_chest_non_accent())
    nl = len(ACCENTS) * len(_legs_non_accent())
    if slot == "chest":
        return nc
    if slot == "legs":
        return nl
    return nc, nl


def variant_chest(seed=0):
    """Chest variant dict for `seed` (seed 0 = base; wraps mod 108)."""
    tbl = _chest_non_accent()
    n_na = len(tbl)
    a = int(seed) % len(ACCENTS)
    kc = ((int(seed) // len(ACCENTS)) + a * 5) % n_na
    idx = kc * len(ACCENTS) + a
    top, sleeves, carry = tbl[kc]
    return dict(BASE_CHEST, top=top, sleeves=sleeves, carry=carry, accent=ACCENTS[a], seed=idx)


def variant_legs(seed=0):
    """Legs variant dict for `seed` (seed 0 = base; wraps mod 40)."""
    tbl = _legs_non_accent()
    n_na = len(tbl)
    a = int(seed) % len(ACCENTS)
    kl = ((int(seed) // len(ACCENTS)) + a * 3) % n_na
    idx = kl * len(ACCENTS) + a
    rise, ap_slot = tbl[kl]
    apron = APRON_ROLLS[ap_slot]
    skirt = "long_slit" if apron == "long" else ("low" if rise == "low" else "mini")
    return dict(BASE_LEGS, rise=rise, apron=apron, skirt=skirt, accent=ACCENTS[a], seed=idx)


def variant(seed=0):
    """Combined chest + legs variant dict for `seed`."""
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(
        top=c["top"], sleeves=c["sleeves"], carry=c["carry"],
        rise=l["rise"], apron=l["apron"], skirt=l["skirt"],
        accent=c["accent"],
        seed=seed, seed_chest=c["seed"], seed_legs=l["seed"],
    )


def label_es(seed, cfg_c, cfg_l):
    """One-line Spanish label for civil_vestido_semillas.png."""
    return "s%d: %s / %s / %s / %s / %s" % (
        seed,
        LABELS_ES["top"][cfg_c["top"]],
        LABELS_ES["sleeves"][cfg_c["sleeves"]],
        LABELS_ES["apron"][cfg_l["apron"]],
        LABELS_ES["carry"][cfg_c["carry"]],
        LABELS_ES["accent"][cfg_c["accent"]],
    )


def _find_sheet_seeds():
    """Search the real chest & legs seed tables for the first seed matching each SHEET_TARGETS entry."""
    n_na_c = len(_chest_non_accent())
    n_na_l = len(_legs_non_accent())
    search_limit = len(ACCENTS) * n_na_c * n_na_l
    found = []
    for idx_t, (wc, wl) in enumerate(SHEET_TARGETS):
        match = None
        for sd in range(search_limit):
            cc = variant_chest(sd)
            if not all(cc[k] == v for k, v in wc.items()):
                continue
            cl_ = variant_legs(sd)
            if not all(cl_[k] == v for k, v in wl.items()):
                continue
            match = sd
            break
        assert match is not None, (idx_t, wc, wl)
        found.append(match)
    return tuple(found)


SHEET_SEEDS = _find_sheet_seeds()


def default_sheet_seeds():
    """Return the 8 sheet seeds searched from the real tables (seed 0 first)."""
    return list(SHEET_SEEDS)


def self_check():
    """Pure numpy/Python verification of seed tables, accent sync, and SHEET_SEEDS."""
    nc, nl = seeds()
    assert (nc, nl) == (108, 40), (nc, nl)
    assert math.gcd(nc // 4, nl // 4) == 1

    # Verify full coverage & uniqueness in each table
    seen_c = {(variant_chest(s)["top"], variant_chest(s)["sleeves"], variant_chest(s)["carry"], variant_chest(s)["accent"])
              for s in range(nc)}
    assert len(seen_c) == 3 * 3 * 3 * 4 == nc, len(seen_c)
    seen_l = {(variant_legs(s)["rise"], variant_legs(s)["apron"], variant_legs(s)["accent"]) for s in range(nl)}
    assert len(seen_l) == 2 * 3 * 4, len(seen_l)

    # Verify seed 0 is exact base
    c0, l0 = variant_chest(0), variant_legs(0)
    assert c0["top"] == "sweetheart" and c0["sleeves"] == "puff" and c0["carry"] == "bandolier" and c0["accent"] == "lavender"
    assert l0["rise"] == "waist" and l0["apron"] == "half" and l0["skirt"] == "mini"

    # Verify accent coherence across all slots for a full cycle
    for s in range(500):
        assert variant_chest(s)["accent"] == variant_legs(s)["accent"], s

    # Verify SHEET_SEEDS match SHEET_TARGETS and cover every value
    assert len(SHEET_SEEDS) == 8 and SHEET_SEEDS[0] == 0, SHEET_SEEDS
    cov = {k: set() for k in ("top", "sleeves", "carry", "apron", "rise", "accent")}
    print("SELF-CHECK civil_vestido: tables chest=%d, legs=%d (combined=%d)" % (nc, nl, 4 * 27 * 10))
    for k, sd in enumerate(SHEET_SEEDS):
        wc, wl = SHEET_TARGETS[k]
        cc, cl_ = variant_chest(sd), variant_legs(sd)
        assert all(cc[x] == v for x, v in wc.items()), (k, sd, cc, wc)
        assert all(cl_[x] == v for x, v in wl.items()), (k, sd, cl_, wl)
        for ax in ("top", "sleeves", "carry", "accent"):
            cov[ax].add(cc[ax])
        for ax in ("apron", "rise"):
            cov[ax].add(cl_[ax])
        print("  [%d] seed=%5d -> %s" % (k, sd, label_es(sd, cc, cl_)))
    assert cov["top"] == set(TOPS)
    assert cov["sleeves"] == set(SLEEVES)
    assert cov["carry"] == set(CARRIES)
    assert cov["apron"] == set(APRONS)
    assert cov["rise"] == set(RISES)
    assert cov["accent"] == set(ACCENTS)
    print("SELF-CHECK OK: todas las tablas y los 8 SHEET_SEEDS verificados.")


try:
    import bmesh  # noqa: E402
    import bpy  # noqa: E402
    from mathutils import Matrix, Vector  # noqa: E402
    from mathutils.bvhtree import BVHTree  # noqa: E402
    from mathutils.kdtree import KDTree  # noqa: E402
    IN_BLENDER = True
except ImportError:
    IN_BLENDER = False

if not IN_BLENDER:
    if __name__ == "__main__":
        self_check()
    sys.exit(0)


# ------------------------------------------------------------------ Blender-side imports & materials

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

KIT = os.path.join(ap.OUT, "civil_vestido_f.blend")


def _srgb_to_lin(col):
    """Convert sRGB triple to linear ONCE (used for gr.Cloth2K, which runs lin->sRGB once)."""
    return tuple(comun.srgb_to_linear(c) for c in col)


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
    """Ilmara leaf sprig drawn on Cloth2K."""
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


def mats(_set=None):
    p = PAL
    pre = "civil_vestido_"
    lea_brown = dict(adornos.LEATHER, rep=BROWN_LEA_REP, nor=BROWN_LEA_NOR, mix=BROWN_LEA_MIX,
                     grain=BROWN_LEA_GRAIN, rough=BROWN_LEA_ROUGH)
    lea_light = dict(adornos.LEATHER, rep=WHITE_LEA_REP, nor=WHITE_LEA_NOR, mix=WHITE_LEA_MIX,
                     grain=WHITE_LEA_GRAIN, rough=WHITE_LEA_ROUGH)
    linen_cfg = dict(src="rough_linen", rep=LINEN_REP, nor=LINEN_NOR, mix=LINEN_MIX,
                     grain=LINEN_GRAIN, rough=LINEN_ROUGH)
    cloth = lambda n, col, sheen=LINEN_SHEEN: pp.pbr_mat(pre + n, dict(at.DECOR_BORDE, col=col, emit=0.0, **linen_cfg), sheen=sheen)  # noqa: E731

    m_lea = pp.pbr_mat(pre + "cuero", dict(lea_brown, col=p["lea"]))
    m_lea_d = pp.pbr_mat(pre + "cuero_oscuro", dict(lea_brown, col=p["lea_dark"]))
    m_brass = pp.pbr_mat(pre + "laton", dict(pp.SOFT["acero_borde"], col=p["brass"], grain=3.2, mix=0.40,
                                             nor=1.2, rough=(0.26, 0.54), emit=0.10))
    m_cream_lea = pp.pbr_mat(pre + "cuero_crema", dict(lea_light, col=p["cream_lea"]))
    m_linen_cream = cloth("lino_crema", p["linen_cream"], LINEN_SHEEN)
    m_plum = cloth("ciruela", p["plum"], 0.28)
    m_vred = pp.pbr_mat(pre + "vial_rojo", dict(pp.SOFT["acero_borde"], col=p["vial_red"], metal=0.0,
                                                rough=(0.08, 0.24), emit=0.35))
    m_vgreen = pp.pbr_mat(pre + "vial_verde", dict(pp.SOFT["acero_borde"], col=p["vial_green"], metal=0.0,
                                                   rough=(0.08, 0.24), emit=0.35))
    m_vblue = pp.pbr_mat(pre + "vial_azul", dict(pp.SOFT["acero_borde"], col=p["vial_blue"], metal=0.0,
                                                 rough=(0.08, 0.24), emit=0.35))
    m_cork = pp.pbr_mat(pre + "corcho", dict(at.DECOR_BORDE, col=p["cork"], emit=0.0, src="rough_linen",
                                             rep=10.0, nor=1.4, mix=0.45, grain=3.5, rough=(0.75, 0.96)), sheen=0.0)
    m_leaf = pp.pbr_mat(pre + "hoja", dict(at.DECOR_BORDE, col=p["leaf"], emit=0.0, src="rough_linen",
                                           rep=8.0, nor=0.8, mix=0.30, grain=2.2, rough=(0.55, 0.85)), sheen=0.15)
    accents = [cloth("acento_" + name, ACCENT_SRGB[name], LINEN_SHEEN) for name in ACCENT_NAMES]

    for m in [m_linen_cream, m_plum] + accents:
        adornos.wrinkle(m)

    # 2K embroidered cream aprons (plum Seven Lamps emblem + Ilmara leaf sprigs + subtle plum stitch border)
    plum_lin = _srgb_to_lin(p["plum"])
    plum_d_lin = _srgb_to_lin(p["plum_d"])
    cream_d_lin = _srgb_to_lin(p["linen_cream_d"])
    leaf_lin = _srgb_to_lin(p["leaf"])

    def _build_apron_emblem(tag, canvas_sz, cy_emblem, y_sprig):
        w_cv, h_cv = canvas_sz
        out = {k: os.path.join(pp.MAPS, "%s%s_%s.png" % (pre, tag, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = gr.Cloth2K(gr.maps_of(m_linen_cream), 4.8, w_cv, h_cv)
            for x in (0.016, w_cv - 0.016):
                cv.leaf([(x, 0.03), (x, h_cv - 0.02)], lambda t: 0.0010, cream_d_lin)
            cv.leaf([(0.016, 0.028), (w_cv - 0.016, 0.028)], lambda t: 0.0014, plum_lin)
            cx = w_cv / 2.0
            r_out = APRON_EMBLEM_R
            r_in = r_out * 0.86
            circle(cv, cx, cy_emblem, r_in, 0.0016, plum_lin)
            circle(cv, cx, cy_emblem, r_out, 0.0007, plum_d_lin)
            draw_flame_2d(cv, cx, cy_emblem - 0.001, r_out * 0.62, 0.0, plum_lin)
            for i in range(7):
                a = math.pi / 2 + i * 2 * math.pi / 7
                fx, fy = cx + math.cos(a) * (r_out * 0.56), cy_emblem + math.sin(a) * (r_out * 0.56)
                draw_flame_2d(cv, fx, fy, r_out * 0.25, a - math.pi / 2, plum_lin)
            draw_sprig_2d(cv, cx - 0.015, y_sprig, 0.046, 1, leaf_lin)
            draw_sprig_2d(cv, cx + 0.015, y_sprig, 0.046, -1, leaf_lin)
            cv.save(out)
        return pp.pbr_mat(pre + tag, dict(maps=out, rep=1.0, nor=1.5, metal=0.0, emit=0.0,
                                          col=p["linen_cream"]), sheen=LINEN_SHEEN)

    em_half = _build_apron_emblem("delantal_chico", APRON_HALF_CANVAS, 0.145, 0.068)
    em_long = _build_apron_emblem("delantal_largo", APRON_LONG_CANVAS, 0.295, 0.120)

    return ([m_lea, m_lea_d, m_brass, m_cream_lea, m_linen_cream, m_plum,
             m_vred, m_vgreen, m_vblue, m_cork, m_leaf]
            + accents + [em_half, em_long])


# ------------------------------------------------------------------ small solids & helpers

def rrect(w, h, r, n=4):
    return np.array([(sx * (w / 2 - r) + r * math.cos(a), sy * (h / 2 - r) + r * math.sin(a))
                     for sx, sy, a0 in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3))
                     for a in a0 * math.pi / 2 + np.linspace(0, math.pi / 2, n)])


def ngon(r, n, phase=0.0):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False) + phase
    return np.stack([r * np.cos(a), r * np.sin(a)], 1)


def stack(secs, mat, axis=2):
    """Closed solid through 2D outlines of equal ring count: [(height, outline n x 2)...]."""
    n = len(secs[0][1])
    assert all(len(o) == n for _, o in secs), "stack() requires identical point count in every section"
    V = np.vstack([np.column_stack([np.asarray(o, float), np.full(n, float(z))]) for z, o in secs])
    if axis == 1:
        V = V[:, [0, 2, 1]] * (1, 1, -1)
    F = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i)
         for k in range(len(secs) - 1) for i in range(n)]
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
    u = np.array(up, float)
    if abs(float(np.dot(z, u))) > 0.96:
        u = np.array((0.0, 1.0, 0.0))
    x = unit(np.cross(u, z))
    return np.stack([x, np.cross(z, x), z], 1)


def solid(car, part, W, p):
    car.knob(p, part[0], part[1], W)


def group_w(skin, **kw):
    W = np.zeros(len(skin.groups))
    for g, x in kw.items():
        W[skin.groups.index(g)] = x
    return W


def gr_outward(F, V, N):
    """Orient each face outward against per-vertex normals N of shape (len(V), 3)."""
    N = np.asarray(N, float)
    assert N.shape == (len(V), 3), (N.shape, len(V))
    return [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ N[list(q)].sum(0) >= 0 else q[::-1], m) for q, m in F]


def pose_v(V, W, M):
    A = np.einsum("ng,gij->nij", W / np.maximum(W.sum(1), 1e-9)[:, None], M)
    return np.einsum("nij,nj->ni", A, np.hstack([V, np.ones((len(V), 1))]))[:, :3]


def _resample_curve(P, step, closed=True):
    P = np.asarray(P, float)
    Q = np.vstack([P, P[:1]]) if closed else P
    c = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))])
    n_pts = max(int(round(c[-1] / step)), 16)
    u = np.linspace(0.0, c[-1], n_pts, endpoint=not closed)
    return np.stack([np.interp(u, c, Q[:, k]) for k in range(3)], 1)


def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    cj.mats = mats
    ob = cj.piece("civil_vestido_%s_f" % NAMES[slot], "civil_vestido", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, MATERIAL_TAG, WEIGHT_TAG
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


# ------------------------------------------------------------------ chest: bodice, sleeves, bandolier, pouches, satchel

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
        loc, _, fi, _ = bvh_skin.find_nearest(Vector(p), 0.03)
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
        dn_fix = np.where(dn > 0.0, 0.60 * dn, np.where(dn < -BODICE_DESPIKE_SPIKE_MM, 0.50 * (dn + BODICE_DESPIKE_SPIKE_MM), 0.0))
        G[mask] += 0.50 * delta_tan[mask] + dn_fix[mask, None] * Nc[mask]
        moved = True
    return moved


def sweetheart_top_z(a, nipS):
    """Smooth sweetheart neckline z: two rounded breast arches meeting in a gentle center dip at top of cleavage."""
    S = SWEETHEART
    u = np.clip(a / max(nipS, 0.03), 0.0, 1.0)
    heart = 1.0 - (1.0 - u) ** 2
    z_cup = lerp(S["dip_z"], S["cup_z"], heart)
    return lerp(z_cup, S["sh_z"], sst(nipS * 1.05, nipS * 1.65, a))


def back_slit_half_width(z, z0, z1, half_w):
    """Half-width of almond back cutout in off_shoulder variant."""
    u = np.clip((z - z0) / max(z1 - z0, 1e-6), 0.0, 1.0)
    return half_w * np.sin(math.pi * u) ** 0.72


def _back_slit_sdf_2d(a, z, z0, z1, half_w, n_pts=BACK_SLIT_SDF_N):
    """Smooth 2D Euclidean signed distance (> 0 outside slit, < 0 inside) on the back."""
    th = np.linspace(0.0, math.pi, n_pts)
    zc = z0 + (z1 - z0) * 0.5 * (1.0 - np.cos(th))
    xc = back_slit_half_width(zc, z0, z1, half_w)
    px0, pz0, px1, pz1 = xc[:-1], zc[:-1], xc[1:], zc[1:]
    dx, dz = px1 - px0, pz1 - pz0
    seg_l2 = np.maximum(dx * dx + dz * dz, 1e-18)
    t = np.clip(((a[:, None] - px0[None, :]) * dx[None, :] + (z[:, None] - pz0[None, :]) * dz[None, :]) / seg_l2[None, :], 0.0, 1.0)
    dist = np.sqrt(np.min((a[:, None] - (px0[None, :] + t * dx[None, :])) ** 2 + (z[:, None] - (pz0[None, :] + t * dz[None, :])) ** 2, axis=1))
    hw_z = back_slit_half_width(z, z0, z1, half_w)
    inside = (z > z0) & (z < z1) & (a < hw_z)
    return np.where(inside, -dist, dist)


class BodiceLayer(cj.Even):
    """Fitted linen bodice with under-bust bridge, bust cup smoothing, wide folds, and skin clearance."""

    def __init__(self, *args, top_mode="sweetheart", hipf=0.0, closed_ref=None, fold_fn=None, **kwargs):
        self.top_mode = top_mode
        self.hipf = hipf
        self.closed_ref = closed_ref
        self.fold_fn = fold_fn
        self.fold_off = None
        self.top_roll = None
        self._bdist = None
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
        G = G.copy()
        bust_u = bust_fraction(self.skin, P)
        G_ref = self.closed_ref.shape(P, NP)[0] if self.closed_ref is not None else None

        if P is not self.skin.P0 and G_ref is not None and self.top_mode in ("sweetheart", "cropped"):
            G0 = G if self.base is None else self.base[0]
            x0, y0, z0 = G0[:, 0], G0[:, 1], G0[:, 2]
            S = SWEETHEART
            nipS = self.M["nipS"] if hasattr(self, "M") else 0.066
            x_out = lerp(S["x_out"][0], S["x_out"][1], sst(1.20, 1.35, z0))
            u = np.clip(np.abs(x0) / np.maximum(x_out, 0.020), 0.0, 1.0)
            drop_c = S["dip_drop_max"] * bust_u * (1.0 - sst(0.0, nipS * 0.85, np.abs(x0)))
            z_t = G[:, 2] - drop_c * sst(S["z_fade"][0], S["dip_z"], z0) * (1.0 - sst(1.30, S["z_fade"][1], z0))
            w_front = (sst(0.02, -0.02, y0 + self.hipf)
                       * sst(S["z_fade"][0], S["dip_z"] - 0.02, z0)
                       * (1.0 - sst(S["sh_z"], S["z_fade"][1], z0))
                       * (1.0 - sst(0.75, 1.0, u)))
            ix = np.where(w_front > 1e-3)[0]
            if len(ix):
                bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G_ref], [tuple(t) for t in self.closed_ref.cl.T])
                for i in ix:
                    hit = bvh_ref.ray_cast(Vector((float(G[i, 0]), -0.50, float(z_t[i]))), Vector((0.0, 1.0, 0.0)), 0.80)
                    if hit[0] is not None:
                        tgt = np.array(hit[0])
                    else:
                        loc, _, _, _ = bvh_ref.find_nearest(Vector((float(G[i, 0]), float(G[i, 1]), float(z_t[i]))))
                        tgt = np.array(loc)
                    G[i] += w_front[i] * (tgt - G[i])

        if P is not self.skin.P0 and self.top_mode == "cropped" and bust_u > 1e-4:
            front_w = sst(0.05, -0.03, G[:, 1] + self.hipf)
            bot_w = 1.0 - sst(CROP_BOT["center"], CROP_BOT["center"] + 0.055, G[:, 2])
            G[:, 2] -= CROP_BOT["bust_drop"] * bust_u * front_w * bot_w

        cl_ = self.cl
        if self._bdist is None:
            G_bd = bf.mix(cl_.S, self.skin.P0, cl_.n)
            self._bdist = bf.border_dist(G_bd, cl_.T)
        bust_fade = sst(0.0, BODICE_BUST_BORDER_FADE, self._bdist)[:, None]
        z_lo, z_hi, x_hi = BODICE_BUST_ZONE
        in_bust = (~cl_.border) & (G[:, 1] + self.hipf < -0.02) & (G[:, 2] > z_lo) & (G[:, 2] < z_hi) & (np.abs(G[:, 0]) < x_hi)
        if in_bust.any():
            for _ in range(BODICE_BUST_SMOOTH):
                mean = np.stack([np.bincount(cl_.ei, G[cl_.ej, c], cl_.n) for c in range(3)], 1) / cl_.deg[:, None]
                G[in_bust] += 0.50 * bust_fade[in_bust] * (mean[in_bust] - G[in_bust])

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
                G[in_bust] += 0.65 * bust_fade[in_bust] * out_step[in_bust]
            enforce_skin_clear(G, cl_.T, bvh_skin, BODICE_MIN_CLEAR, passes=2,
                               skin_tris=skin_tris_b, skin_vnormals=N_skin, skin_pts=P, vnormals_ref=bf.vnormals(G, cl_.T))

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

        if self.top_mode == "off_shoulder":
            if self.top_roll is None:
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

        Nc = bf.vnormals(G, cl_.T)
        gb = G[self.bidx]
        wall_depth = np.full(len(gb), max(self.ease - BODICE_WALL_CLEAR, 0.0012))
        wall = gb - Nc[self.bidx] * wall_depth[:, None]
        clamp_wall_clear(wall, bvh_skin, skin_tris_b, N_skin, BODICE_WALL_CLEAR, g_bidx=gb)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


class BackSlitBodiceLayer:
    """Off-shoulder bodice with almond back slit sliced cleanly on the final closed_ref surface."""

    def __init__(self, skin, M, rows, tris, closed_ref, S_cut, hipf=0.0, mat=AC_LAVENDER):
        self.skin = skin
        self.ease = BODICE_EASE
        self.torso = True
        self.cl = bf.Cloth(skin, M, rows, tris)
        self.closed_ref = closed_ref
        self.S_cut = S_cut
        self.hipf = hipf
        self.mat = np.full(len(tris), mat, int)
        self.wall_mat = mat
        self.bidx = np.where(self.cl.border)[0]
        self.part_tag = "bodice"
        self.last = None
        self.base = None

    def shape(self, P, NP):
        if P is self.skin.P0 and self.base is not None:
            if self.closed_ref.base is not None:
                self.closed_ref.last = self.closed_ref.base[:2]
            self.last = self.base[:2]
            return self.base[0], self.base[2]
        G_ref, _ = self.closed_ref.shape(P, NP)
        G = bf.mix(self.S_cut, G_ref, self.cl.n)
        Nc = bf.vnormals(G, self.cl.T)
        gb = G[self.bidx]
        is_slit_b = (
            (gb[:, 1] + self.hipf > 0.0)
            & (gb[:, 2] > BACK_SLIT["z0"] - 0.015)
            & (gb[:, 2] < BACK_SLIT["z1"] + 0.015)
            & (np.abs(gb[:, 0]) < BACK_SLIT["half_w"] + 0.025)
        )
        depth = np.where(is_slit_b, BODICE_HOLE_WALL_DEPTH, max(self.ease - BODICE_WALL_CLEAR, 0.0012))
        wall = gb - Nc[self.bidx] * depth[:, None]
        torso_mask = (self.skin.warm[self.skin.T] < 0.72).any(1) & (self.skin.wleg[self.skin.T] < 0.72).any(1)
        skin_tris_b = self.skin.T[torso_mask] if torso_mask.any() else self.skin.T
        bvh_skin = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin_tris_b])
        N_skin = bf.vnormals(P, self.skin.T)
        clamp_wall_clear(wall, bvh_skin, skin_tris_b, N_skin, BODICE_WALL_CLEAR, g_bidx=gb)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


def _layer_with_zone_refine(fn, passes):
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


def slice_bodice_back_slit(closed_ref, skin, C, mat_cloth):
    """Cut the almond back slit on the final basis surface of closed_ref."""
    G0_ref = closed_ref.base[0]
    back = G0_ref[:, 1] + C.M["hipf"] > 0.0
    z0_s, z1_s, hw_s = BACK_SLIT["z0"], BACK_SLIT["z1"], BACK_SLIT["half_w"]
    d_hole = np.where(back, _back_slit_sdf_2d(np.abs(G0_ref[:, 0]), G0_ref[:, 2], z0_s, z1_s, hw_s), 0.05)
    keep_snap = bf.TRIM_SNAP
    bf.TRIM_SNAP = BACK_SLIT_CUT_SNAP
    try:
        rows_hole, tris_all, low, _ = bf.slice_iso(closed_ref.cl.T, d_hole)
    finally:
        bf.TRIM_SNAP = keep_snap
    tris_out = tris_all[~low]
    S_all = bf.sparse(rows_hole, len(rows_hole))
    G_hole = bf.mix(S_all, G0_ref, len(rows_hole))
    cent = G_hole[tris_out].mean(1)
    cent_back = cent[:, 1] + C.M["hipf"] > 0.0
    cent_d = _back_slit_sdf_2d(np.abs(cent[:, 0]), cent[:, 2], z0_s, z1_s, hw_s)
    drop = cent_back & (cent_d < -BACK_SLIT_INNER_DROP_EPS)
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
    return BackSlitBodiceLayer(skin, C.M, rows_bod, tris_kept, closed_ref, S_cut, hipf=C.M["hipf"], mat=mat_cloth)


def _strip_back_slit_faces(ob, hipf, mat_cloth):
    """Remove any cloth/wall faces inside the analytic back slit after decimation."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    z0_s, z1_s, hw_s = BACK_SLIT["z0"], BACK_SLIT["z1"], BACK_SLIT["half_w"]
    to_del = []
    for f in bm.faces:
        if f.material_index != mat_cloth:
            continue
        pts = np.array([v.co[:] for v in f.verts], float)
        c = pts.mean(0)
        if c[1] + hipf > 0.0:
            dc = float(_back_slit_sdf_2d(np.array([abs(c[0])]), np.array([c[2]]), z0_s, z1_s, hw_s)[0])
            if dc < -BACK_SLIT_INNER_DROP_EPS:
                to_del.append(f)
            elif (pts[:, 1] + hipf > 0.0).all():
                dv = _back_slit_sdf_2d(np.abs(pts[:, 0]), pts[:, 2], z0_s, z1_s, hw_s)
                if (dv < BACK_SLIT_INNER_DROP_EPS).all():
                    to_del.append(f)
    if to_del:
        bmesh.ops.delete(bm, geom=to_del, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        me.update()
    bm.free()


class BackSlitRim(Deco):
    """Rolled rim ribbon along the analytic almond back slit projected onto closed_ref per shape key."""

    def __init__(self, bodice, closed_ref, ref_tri, ref_bary, bod_tri, bod_bary, m_half, sg, v_meta, f):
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
        self.part_tag = "back_slit_rim"

    def place(self):
        G_ref, Nc_ref = self.closed_ref.last
        p = (G_ref[self.ref_tri] * self.ref_bary[:, :, None]).sum(1)
        n = (Nc_ref[self.ref_tri] * self.ref_bary[:, :, None]).sum(1)
        apex_k = self.m_half - 1
        p_bot, p_top = p[0].copy(), p[apex_k].copy()
        for k in range(12):
            wt = 0.5 if k % 2 == 0 else -0.51
            p = p + wt * (0.5 * (np.roll(p, 1, 0) + np.roll(p, -1, 0)) - p)
            p[0], p[apex_k] = p_bot, p_top
        for _ in range(4):
            n = 0.5 * n + 0.25 * (np.roll(n, 1, 0) + np.roll(n, -1, 0))
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = np.roll(p, -1, 0) - np.roll(p, 1, 0)
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t) * self.sg
        b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]
        li = self.v_meta[:, 0].astype(int)
        return p[li] + b[li] * self.v_meta[:, 1:2] + n[li] * self.v_meta[:, 2:3]

    def weights(self, W_bod):
        W_loop = (W_bod[self.bod_tri] * self.bod_bary[:, :, None]).sum(1)
        return W_loop[self.v_meta[:, 0].astype(int)]


def back_slit_rim(bodice, closed_ref, mat_rim):
    """Analytic rolled rim along the almond back opening."""
    G0_ref, N0_ref = closed_ref.base[:2]
    bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G0_ref], [tuple(t) for t in closed_ref.cl.T])
    G0_bod = bodice.base[0]
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G0_bod], [tuple(t) for t in bodice.cl.T])
    z0_s, z1_s, hw_s = BACK_SLIT["z0"], BACK_SLIT["z1"], BACK_SLIT["half_w"]
    th = np.linspace(0.0, math.pi, 120)
    zc = z0_s + (z1_s - z0_s) * 0.5 * (1.0 - np.cos(th))
    hw = back_slit_half_width(zc, z0_s, z1_s, hw_s)
    hw[0] = hw[-1] = 0.0

    def _proj(xs, zs):
        pts = []
        for xq, zq in zip(xs, zs):
            hit = bvh_ref.ray_cast(Vector((float(xq), 0.50, float(zq))), Vector((0.0, -1.0, 0.0)), 0.80)
            if hit[0] is not None:
                pts.append(np.array(hit[0]))
            else:
                loc, _, _, _ = bvh_ref.find_nearest(Vector((float(xq), float(G0_ref[:, 1].max()), float(zq))))
                pts.append(np.array(loc))
        return np.array(pts)

    P_r = _resample_curve(_proj(hw, zc), BACK_SLIT_RIM_STEP, closed=False)
    P_l = _resample_curve(_proj(-hw[::-1], zc[::-1]), BACK_SLIT_RIM_STEP, closed=False)
    m_half = len(P_r)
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

    hw_r, t_r = 0.5 * BACK_SLIT_RIM_W, BACK_SLIT_RIM_T
    prof = (
        (-hw_r, -0.0005), (-hw_r * 0.85, t_r * 0.50), (-hw_r * 0.40, t_r * 0.92),
        (0.0, t_r), (hw_r * 0.45, t_r * 0.85), (hw_r * 0.90, t_r * 0.25), (hw_r, -0.0014),
    )
    n_prof = len(prof)
    v_meta, f = [], []
    for k in range(m_loop):
        for py, pz in prof:
            v_meta.append((k, py, pz))
    for k in range(m_loop):
        a, b = n_prof * k, n_prof * ((k + 1) % m_loop)
        ref = tuple(range(a, a + n_prof)) + tuple(range(b, b + n_prof))
        for r in range(n_prof):
            r1 = (r + 1) % n_prof
            q = (a + r, b + r, b + r1, a + r1) if sg > 0.0 else (a + r, a + r1, b + r1, b + r)
            f.append((q, mat_rim, ref, True))
    return BackSlitRim(bodice, closed_ref, ref_tri_a, ref_bary_a, bod_tri, bod_bary, m_half, sg, v_meta, f)


def cut_bodice(C, cfg=None, closed_only=False):
    """Fitted bodice SDF for sweetheart, cropped underbust, or off_shoulder."""
    top_mode = "closed" if closed_only else (cfg or BASE_CHEST)["top"]
    z_sh_back = float(C.B["Neck"][2]) - 0.045
    nipS = C.M["nipS"]

    def d(P, w):
        a, _, bt = C.torso(P)
        if top_mode == "off_shoulder":
            top_z = lerp(OFF_TOP_Z[0], OFF_TOP_Z[1], bt)
            dd = np.minimum(top_z - P[:, 2], P[:, 2] - BODICE_BOT)
            return cl.no_limbs(dd, w, BODICE_ARM_W)
        if top_mode == "closed":
            top_z = lerp(sweetheart_top_z(a, nipS), z_sh_back, bt)
            dd = np.minimum(top_z - P[:, 2], P[:, 2] - BODICE_BOT)
            return cl.no_limbs(dd, w, BODICE_ARM_W)
        top_z = lerp(sweetheart_top_z(a, nipS), z_sh_back, bt)
        if top_mode == "cropped":
            bot_front = lerp(CROP_BOT["center"], CROP_BOT["side"], sst(0.0, 0.11, a))
            bot_z = lerp(bot_front, CROP_BOT["back"], bt)
        else:
            bot_z = BODICE_BOT
        dd = np.minimum(top_z - P[:, 2], P[:, 2] - bot_z)
        return cl.no_limbs(dd, w, BODICE_ARM_W)
    return d


def _cloth_fold(G, a, b, w, depth):
    a, b = np.asarray(a, float), np.asarray(b, float)
    ab = b - a
    L2 = float(ab @ ab)
    if L2 < 1e-12:
        return np.zeros(len(G))
    X = G[:, [0, 2]]
    t = np.clip(((X - a) @ ab) / L2, 0.0, 1.0)
    r = np.linalg.norm(X - a - t[:, None] * ab, axis=1)
    return depth * (np.sin(math.pi * t) ** BODICE_FOLD_POWER) * np.exp(-((r / w) ** 2))


def bodice_folds(C, cfg=None):
    """Soft bodice cloth folds: 3 wide under-bust drag folds and bust-to-armpit tension folds."""
    top_mode = (cfg or BASE_CHEST)["top"]
    z_fade_bot = CROP_BOT["center"] if top_mode == "cropped" else SKIRT_TOP

    def extra(G):
        _, _, bt = C.torso(G)
        front = 1.0 - bt
        o = np.zeros(len(G))
        for z_f, x_half, dep in BODICE_DRAG_FOLDS:
            o += front * _cloth_fold(G, (-x_half, z_f), (x_half, z_f), BODICE_FOLD_W, dep)
        for s in (1.0, -1.0):
            for p_a, p_b, w_t, dep_t in BODICE_TENSION_FOLDS:
                o += front * _cloth_fold(G, (s * p_a[0], p_a[1]), (s * p_b[0], p_b[1]), w_t, dep_t)
        o = o + BODICE_CHEST_EASE * sst(C.z(1.10), C.z(1.22), G[:, 2])
        return o * sst(z_fade_bot, z_fade_bot + BODICE_BOT_FOLD_FADE, G[:, 2])
    return extra


class BodiceEdging(Deco):
    """Rolled piping Deco preserving exact neckline & armhole curves (pins front/back center on sweetheart loops)."""
    loops = ()
    pins = ()

    def place(self):
        G, Nc = self.L.last
        tri, ba = np.array(self.tri), np.array(self.bary)
        p = (G[tri] * ba[:, :, None]).sum(1)
        n = (Nc[tri] * ba[:, :, None]).sum(1)
        for idx_r, run in enumerate(self.loops):
            pin_ids = self.pins[idx_r] if idx_r < len(self.pins) else ()
            saved = {k: p[k].copy() for k in pin_ids}
            for k in range(BODICE_RIM_PLACE_SMOOTH):
                wt = 0.5 if k % 2 == 0 else -0.51
                p[run] += wt * (0.5 * (p[np.roll(run, 1)] + p[np.roll(run, -1)]) - p[run])
                for pk, pv in saved.items():
                    p[pk] = pv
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


def _analytic_neck_contour(L, C, top_mode):
    """Sample the analytic neckline contour on the bodice surface (front sweetheart/off_shoulder -> back neck)."""
    G0, T0 = L.base[0], L.cl.T
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T0])
    hipf = C.M["hipf"]
    nipS = C.M["nipS"]
    z_sh_back = float(C.B["Neck"][2]) - 0.045
    ax = np.array((0.0, -hipf))

    if top_mode == "off_shoulder":
        phis = np.linspace(-math.pi, math.pi, 180, endpoint=False)
        pts = []
        for phi in phis:
            bt = float(sst(-bf.BACK_SPAN, bf.BACK_SPAN, -0.14 * math.cos(float(phi))))
            zq = lerp(OFF_TOP_Z[0], OFF_TOP_Z[1], bt)
            d = Vector((math.sin(float(phi)), -math.cos(float(phi)), 0.0))
            hit = bvh.ray_cast(Vector((ax[0], ax[1], zq)) + d * 0.35, -d, 0.35)
            if hit[0] is not None:
                pts.append(np.array(hit[0]))
            else:
                loc, _, _, _ = bvh.find_nearest(Vector((ax[0] + d.x * 0.14, ax[1] + d.y * 0.14, zq)))
                pts.append(np.array(loc))
        return _resample_curve(np.array(pts), BODICE_RIM_STEP, closed=True), True

    # Sweetheart / cropped: follow the neck opening boundary loop, snapping front contour onto sweetheart_top_z
    nb = {}
    for a, b in L.cl.hem_edges:
        nb.setdefault(a, []).append(b)
        nb.setdefault(b, []).append(a)
    seen, neck_loop = set(), None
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
        pts_l = G0[loop]
        if pts_l[:, 2].max() > C.z(0.95) and np.abs(pts_l[:, 0]).min() < 0.03:
            neck_loop = loop
            break
    if neck_loop is None:
        return None, False

    P_raw = G0[neck_loop].copy()
    # Snap front points cleanly onto the analytic sweetheart curve projected onto bodice
    for idx_p, p in enumerate(P_raw):
        if p[1] + hipf < 0.02 and abs(p[0]) < nipS * 1.75:
            bt = float(sst(-bf.BACK_SPAN, bf.BACK_SPAN, p[1] + hipf))
            zq = float(lerp(sweetheart_top_z(np.array([abs(p[0])]), nipS)[0], z_sh_back, bt))
            hit = bvh.ray_cast(Vector((float(p[0]), -0.45, zq)), Vector((0.0, 1.0, 0.0)), 0.65)
            if hit[0] is not None:
                P_raw[idx_p] = np.array(hit[0])
            else:
                loc, _, _, _ = bvh.find_nearest(Vector((float(p[0]), float(p[1]), zq)))
                P_raw[idx_p] = np.array(loc)
    P_sm = _resample_curve(P_raw, BODICE_RIM_STEP, closed=True)
    # Pin front center dip and back center while Taubin-smoothing the two symmetric arches
    k_dip = int(np.argmin(np.where(P_sm[:, 1] + hipf < 0.0, np.abs(P_sm[:, 0]), 9.0)))
    k_back = int(np.argmin(np.where(P_sm[:, 1] + hipf > 0.0, np.abs(P_sm[:, 0]), 9.0)))
    dip_p, back_p = P_sm[k_dip].copy(), P_sm[k_back].copy()
    for k in range(BODICE_RIM_SMOOTH):
        wt = 0.5 if k % 2 == 0 else -0.51
        P_sm = P_sm + wt * (0.5 * (np.roll(P_sm, 1, 0) + np.roll(P_sm, -1, 0)) - P_sm)
        P_sm[k_dip], P_sm[k_back] = dip_p, back_p
    for k_i, p in enumerate(P_sm):
        loc, _, _, _ = bvh.find_nearest(Vector(p))
        P_sm[k_i] = np.array(loc)
    return P_sm, True


def bodice_edging(L, w, mat, step=BODICE_RIM_STEP, t=NECK_PIPING_T, z_min=None, loop_filter=None,
                  C=None, top_mode=None, include_armholes=True):
    """Smooth closed rolled trim band along analytic neckline (and optional armhole) openings."""
    D = BodiceEdging(L)
    D.loops = []
    D.pins = []
    G0, N0 = L.base[:2]

    def _add_contour(P, pin_front_back=False):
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
        if pin_front_back and C is not None:
            hipf = C.M["hipf"]
            k_dip = int(np.argmin(np.where(P[:, 1] + hipf < 0.0, np.abs(P[:, 0]), 9.0)))
            k_back = int(np.argmin(np.where(P[:, 1] + hipf > 0.0, np.abs(P[:, 0]), 9.0)))
            D.pins.append((run[k_dip], run[k_back]))
        else:
            D.pins.append(())

    if C is not None and top_mode in ("sweetheart", "cropped", "off_shoulder"):
        P_neck, ok_neck = _analytic_neck_contour(L, C, top_mode)
        if ok_neck and P_neck is not None:
            _add_contour(P_neck, pin_front_back=(top_mode in ("sweetheart", "cropped")))

    if include_armholes:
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
            if C is not None and top_mode in ("sweetheart", "cropped", "off_shoulder") and np.abs(G0[loop, 0]).min() < 0.03:
                continue
            if loop_filter is not None and not loop_filter(G0[loop]):
                continue
            P_sm = _resample_curve(G0[loop], step, closed=True)
            for k in range(BODICE_RIM_SMOOTH):
                wt = 0.5 if k % 2 == 0 else -0.51
                P_sm = P_sm + wt * (0.5 * (np.roll(P_sm, 1, 0) + np.roll(P_sm, -1, 0)) - P_sm)
            _add_contour(_resample_curve(P_sm, step, closed=True), pin_front_back=False)
    return D if D.loops else None


class SurfaceCords(Deco):
    """Round cords and brass eyelets anchored tightly on a Layer across all body keys."""

    def __init__(self, layer, part_cord="back_laces", part_eye="back_eyelets"):
        super().__init__(layer)
        self.cords = []
        self.eyelets = []
        self.part_ranges = []
        self.part_cord = part_cord
        self.part_eye = part_eye

    def _anchor(self, p):
        loc, _, fi, _ = self.bvh.find_nearest(Vector(p))
        tri = self.L.cl.T[fi]
        return tri, bf.bary_of(self.G0, tri, np.array(loc))

    def add_cord(self, pts, r, c_off, mat, sec_n=BACK_SLIT_CORD_SEC, tag=None):
        if len(pts) < 2:
            return -1
        tris, barys = zip(*[self._anchor(p) for p in pts])
        vs = len(self.v)
        m = len(pts)
        for _ in range(m * sec_n):
            self.v.append((0, 0.0, 0.0, 0.0))
        for k in range(m - 1):
            a0, b0 = vs + sec_n * k, vs + sec_n * (k + 1)
            ref = tuple(range(a0, a0 + sec_n)) + tuple(range(b0, b0 + sec_n))
            for q in range(sec_n):
                q1 = (q + 1) % sec_n
                self.f.append(((a0 + q, a0 + q1, b0 + q1, b0 + q), mat, ref, True))
        self.f.append((tuple(range(vs, vs + sec_n)), mat, tuple(range(vs, vs + 2 * sec_n)), True))
        end0 = vs + sec_n * (m - 1)
        self.f.append((tuple(range(end0, end0 + sec_n)), mat, tuple(range(end0 - sec_n, end0 + sec_n)), True))
        cid = len(self.cords)
        self.cords.append((np.array(tris, int), np.array(barys, float), sec_n, r, c_off, vs, len(self.v)))
        self.part_ranges.append((vs, len(self.v), tag or self.part_cord))
        return cid

    def add_eyelet(self, p_c, mat=BRASS, r_out=BACK_SLIT_EYELET_R, r_in=BACK_SLIT_EYELET_R_IN, h=BACK_SLIT_EYELET_H, tag=None):
        tri, bary = self._anchor(p_c)
        n_seg = 12
        ang = np.linspace(0.0, 2.0 * math.pi, n_seg, endpoint=False)
        ring_out = np.stack([r_out * np.cos(ang), r_out * np.sin(ang)], 1)
        ring_in = np.stack([r_in * np.cos(ang), r_in * np.sin(ang)], 1)
        vs = len(self.v)
        prof_pts = []
        for rr, zz in (
            (ring_out * 0.96, -0.0002),
            (ring_out, h * 0.75),
            (0.5 * (ring_out + ring_in), h),
            (ring_in, h * 0.70),
            (ring_in * 0.96, -0.0002),
        ):
            for x2, y2 in rr:
                prof_pts.append((x2, y2, zz))
                self.v.append((0, 0.0, 0.0, 0.0))
        n_p = 5
        ref = tuple(range(vs, vs + n_p * n_seg))
        for j in range(n_p):
            j1 = (j + 1) % n_p
            for k in range(n_seg):
                k1 = (k + 1) % n_seg
                q = (vs + j * n_seg + k, vs + j * n_seg + k1, vs + j1 * n_seg + k1, vs + j1 * n_seg + k)
                self.f.append((q, mat, ref, True))
        eid = len(self.eyelets)
        self.eyelets.append((tri, bary, np.array(prof_pts, float), vs, len(self.v)))
        self.part_ranges.append((vs, len(self.v), tag or self.part_eye))
        return eid

    def finish(self):
        return self

    def place(self):
        G, Nc = self.L.last
        V_out = np.zeros((len(self.v), 3))
        for c_tri, c_bary, sec_n, rad, c_off, vs, ve in self.cords:
            p = (G[c_tri] * c_bary[:, :, None]).sum(1)
            n = (Nc[c_tri] * c_bary[:, :, None]).sum(1)
            n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
            tan = np.gradient(p, axis=0)
            tan -= n * (tan * n).sum(1)[:, None]
            tan /= np.maximum(np.linalg.norm(tan, axis=1), 1e-12)[:, None]
            b = np.cross(n, tan)
            b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]
            angs = np.linspace(0.0, 2.0 * math.pi, sec_n, endpoint=False)
            for k in range(len(p)):
                for q, a in enumerate(angs):
                    V_out[vs + k * sec_n + q] = p[k] + b[k] * (rad * math.cos(float(a))) + n[k] * (c_off + rad * math.sin(float(a)))

        for tri, bary, prof_pts, vs, ve in self.eyelets:
            p0 = (G[tri] * bary[:, None]).sum(0)
            n0 = unit((Nc[tri] * bary[:, None]).sum(0))
            B = frame_at(n0)
            V_out[vs:ve] = p0 + prof_pts @ B.T
        return V_out

    def weights(self, W_l):
        W_out = np.zeros((len(self.v), W_l.shape[1]))
        for c_tri, c_bary, sec_n, _, _, vs, ve in self.cords:
            W_pts = (W_l[c_tri] * c_bary[:, :, None]).sum(1)
            for k in range(len(W_pts)):
                W_out[vs + k * sec_n:vs + (k + 1) * sec_n] = W_pts[k]
        for tri, bary, _, vs, ve in self.eyelets:
            W_out[vs:ve] = (W_l[tri] * bary[:, None]).sum(0)
        return W_out


def _back_slit_lacing(bodice, C):
    """3 criss-cross cream cords + 8 brass eyelets across the open back slit in off_shoulder."""
    D = SurfaceCords(bodice, part_cord="back_laces", part_eye="back_eyelets")
    G0, T0 = bodice.base[0], bodice.cl.T
    bvh_b = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T0])
    z0_s, z1_s, hw_s = BACK_SLIT["z0"], BACK_SLIT["z1"], BACK_SLIT["half_w"]
    zs = np.linspace(z0_s + BACK_SLIT_EYELET_Z_PAD, z1_s - BACK_SLIT_EYELET_Z_PAD, BACK_SLIT_LACE_CROSSINGS + 1)

    def _hit_edge(sx, z_q):
        hw = float(back_slit_half_width(np.array([z_q]), z0_s, z1_s, hw_s)[0]) + BACK_SLIT_EDGE_PAD
        hit = bvh_b.ray_cast(Vector((sx * hw, 0.35, float(z_q))), Vector((0.0, -1.0, 0.0)), 0.50)
        if hit[0] is not None:
            return np.array(hit[0])
        loc, _, _, _ = bvh_b.find_nearest(Vector((sx * hw, 0.14, float(z_q))))
        return np.array(loc)

    pts_e = []
    for z_e in zs:
        p_l = _hit_edge(-1.0, float(z_e))
        p_r = _hit_edge(1.0, float(z_e))
        D.add_eyelet(p_l, BRASS, r_out=BACK_SLIT_EYELET_R, r_in=BACK_SLIT_EYELET_R_IN, h=BACK_SLIT_EYELET_H)
        D.add_eyelet(p_r, BRASS, r_out=BACK_SLIT_EYELET_R, r_in=BACK_SLIT_EYELET_R_IN, h=BACK_SLIT_EYELET_H)
        pts_e.append((p_l, p_r))
    for k in range(BACK_SLIT_LACE_CROSSINGS):
        pl0, pr0 = pts_e[k]
        pl1, pr1 = pts_e[k + 1]
        for strand_i, (pa, pb) in enumerate(((pl0, pr1), (pr0, pl1))):
            pts = np.array([lerp(pa, pb, float(u)) for u in np.linspace(0.0, 1.0, BACK_SLIT_CORD_STEPS)])
            D.add_cord(pts, BACK_SLIT_CORD_R, BACK_SLIT_CORD_OFF[strand_i], LINEN_CREAM)
    return D.finish()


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


def _build_off_shoulder_ruffle(car, skin, C, body, rig, bodice):
    """Wide cream ruffled neckline sitting flush on the off-shoulder bodice top & hugging upper arms."""
    P_down = gu.posed(body, rig, fp.arms_down)
    M = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()

    W_bod = bf.mix(bodice.cl.S, skin.Wb, bodice.cl.n)
    V_bod_down = pose_v(bodice.base[0], W_bod, M)
    keep_t = (P_down[skin.T, 2] > 1.10).any(1) & (skin.wleg[skin.T] < 0.3).all(1)
    skin_sub_t = skin.T[keep_t]
    pts_bvh = [tuple(p) for p in P_down] + [tuple(p) for p in V_bod_down]
    tris_bvh = [tuple(t) for t in skin_sub_t] + [tuple(len(P_down) + int(k) for k in t) for t in bodice.cl.T]
    bvh = BVHTree.FromPolygons(pts_bvh, tris_bvh)

    S = RUFFLE
    nu, nv = S["nu"], S["nv"]
    ts = np.linspace(-math.pi, math.pi, nu, endpoint=False)
    ax = np.array((0.0, 0.036))
    zs = np.arange(OFF_TOP_Z[0] + 0.006, OFF_TOP_Z[1] - S["drop"] - 0.025, -0.004)
    R = np.zeros((len(zs), nu))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            dv = Vector((math.sin(float(t)), -math.cos(float(t)), 0.0))
            hit = bvh.ray_cast(Vector((ax[0], ax[1], float(z))) + dv * 0.45, -dv, 0.45)
            R[i, j] = 0.45 - hit[3] if hit[0] is not None else 0.0
        if i:
            R[i] = np.maximum(R[i], R[i - 1] - 0.0004)
    for _ in range(8):
        R = np.maximum(R, 0.5 * R + 0.25 * (np.roll(R, 1, 1) + np.roll(R, -1, 1)))

    G = np.zeros((nu, nv, 3))
    for i, t in enumerate(ts):
        cs = math.cos(float(t))
        z_top = lerp(OFF_TOP_Z[0], OFF_TOP_Z[1], 0.5 * (1.0 - cs))
        for j in range(nv):
            v = j / (nv - 1)
            hem_w = S["hem_wave"] * math.sin(S["waves"] * float(t)) * (v ** 1.2)
            z = z_top - v * (S["drop"] + hem_w)
            zi = int(np.argmin(np.abs(zs - z)))
            r_hull = R[zi, i]
            wave = S["wave_amp"] * (sst(0.10, 0.90, v) ** 1.1) * (0.5 + 0.5 * math.sin(S["waves"] * float(t)))
            r = r_hull + S["ease"] + S["flare"] * (v ** 1.1) + wave
            G[i, j] = (ax[0] + r * math.sin(float(t)), ax[1] - r * math.cos(float(t)), z)

    Gp = np.concatenate([G[-1:], G, G[:1]])
    N = gu.grid_normals(Gp)[1:-1]
    if ((G - np.array((ax[0], ax[1], 1.26))) * N).sum() < 0:
        N = -N
    V, F, _ = gu.shell(G, N, S["thick"], LINEN_CREAM, closed=True, inner=4)
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    F = gr_outward(F, V, Nn)

    W = cl.nearest_weights(skin, P_down, V)
    for k, g in enumerate(skin.groups):
        if "Leg" in g or g == "Hips":
            W[:, skin.groups.index("UpperChest")] += W[:, k]
            W[:, k] = 0.0
    W /= np.maximum(W.sum(1), 1e-9)[:, None]
    r0 = len(car.V)
    car.put(gu.unpose(V, W, M), F, W)
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    car.part_ranges.append((r0, len(car.V), "ruffle"))


def _shell_with_rolled_hems(G, N, thick, mat_outer, mat_band=None, band_j0=None, roll_steps=SLEEVE_ROLLED_STEPS):
    """Watertight closed sleeve shell with smooth 2.5 mm semicircular rolled hems at both ends."""
    nu, nv = G.shape[:2]
    G_in = G - N * thick
    r_hem = 0.5 * thick
    M_0 = 0.5 * (G[:, 0] + G_in[:, 0])
    M_1 = 0.5 * (G[:, -1] + G_in[:, -1])

    def _out_tan(edge_dir, n_row):
        d = edge_dir - n_row * (edge_dir * n_row).sum(1)[:, None]
        d /= np.maximum(np.linalg.norm(d, axis=1), 1e-12)[:, None]
        return d

    dv_0 = _out_tan(G[:, 0] - G[:, 1], N[:, 0])
    dv_1 = _out_tan(G[:, -1] - G[:, -2], N[:, -1])

    angs_bot = np.linspace(0.5 * math.pi, -0.5 * math.pi, roll_steps + 1)[1:-1]
    angs_top = np.linspace(-0.5 * math.pi, 0.5 * math.pi, roll_steps + 1)[1:-1]

    rings = [G[:, j] for j in range(nv)]
    n_rings = [N[:, j] for j in range(nv)]
    for a in angs_bot:
        ca, sa = math.cos(float(a)), math.sin(float(a))
        dir_r = N[:, -1] * sa + dv_1 * ca
        rings.append(M_1 + dir_r * r_hem)
        n_rings.append(dir_r)
    for j in range(nv - 1, -1, -1):
        rings.append(G_in[:, j])
        n_rings.append(-N[:, j])
    for a in angs_top:
        ca, sa = math.cos(float(a)), math.sin(float(a))
        dir_r = N[:, 0] * sa + dv_0 * ca
        rings.append(M_0 + dir_r * r_hem)
        n_rings.append(dir_r)

    G_ring = np.stack(rings, 1)
    N_ring = np.stack(n_rings, 1)
    n_r = G_ring.shape[1]
    n_mid = len(angs_bot)
    in_start = nv + n_mid
    idx = lambda i, k: (i % nu) * n_r + (k % n_r)  # noqa: E731

    faces = []
    for i in range(nu):
        for k in range(n_r):
            q = (idx(i, k), idx(i + 1, k), idx(i + 1, k + 1), idx(i, k + 1))
            if band_j0 is not None and mat_band is not None:
                if k < nv - 1:
                    m = mat_band if k >= band_j0 else mat_outer
                elif k < in_start:
                    m = mat_band
                elif k < in_start + nv - 1:
                    j_in = nv - 1 - (k - in_start) - 1
                    m = mat_band if j_in >= band_j0 else mat_outer
                else:
                    m = mat_outer
            else:
                m = mat_outer
            faces.append((q, m))

    V = G_ring.reshape(-1, 3)
    Nn = N_ring.reshape(-1, 3)
    faces = gr_outward(faces, V, Nn)
    node_j = np.array(
        list(range(nv)) + [nv - 1] * n_mid + list(range(nv - 1, -1, -1)) + [0] * n_mid,
        dtype=int,
    )
    node = (np.arange(nu)[:, None] * nv + node_j[None, :]).ravel()
    return V, faces, node, n_r


def _sleeve_weights(skin, V_grid, side, n_u, n_v):
    """Nearest skin weights keeping Shoulder/UpperChest/UpperArm/LowerArm on this side, smoothed along sleeve grid."""
    W = gr.nearest_w(skin, V_grid, side)
    mine = "Left" if side > 0 else "Right"
    up_i = skin.groups.index(mine + "UpperArm")
    keep = {i for i, g in enumerate(skin.groups)
            if (g.startswith(mine) and ("Shoulder" in g or "UpperArm" in g or "LowerArm" in g))
            or g in ("UpperChest", "Chest", "Spine")}
    for k in range(len(skin.groups)):
        if k not in keep:
            W[:, up_i] += W[:, k]
            W[:, k] = 0.0
    W[W.sum(1) < 1e-3, up_i] = 1.0
    W /= W.sum(1)[:, None]
    Wg = W.reshape(n_u, n_v, -1)
    for _ in range(4):
        Wg[:, 1:-1] = 0.5 * Wg[:, 1:-1] + 0.125 * (
            np.roll(Wg[:, 1:-1], 1, 0) + np.roll(Wg[:, 1:-1], -1, 0) + Wg[:, :-2] + Wg[:, 2:]
        )
    Wg /= np.maximum(Wg.sum(2), 1e-9)[:, :, None]
    return Wg.reshape(n_u * n_v, -1)


def _sleeve_clear_down(V, W, skin, P_down, M_down, bvh_down, N_down, bvh_rest, N_rest, down_clear, n_u, n_ring):
    """Push sleeve vertices out of arms-down skin (ribcage/underarm/shoulder) and unpose cleanly back to T-pose."""
    V0_down = pose_v(V, W, M_down)
    V_down = V0_down.copy()
    for _ in range(2):
        for k, p in enumerate(V_down):
            loc, _, fi, _ = bvh_down.find_nearest(Vector(p), 0.045)
            if loc is None:
                continue
            ns = unit(N_down[skin.T[fi]].sum(0))
            sd = float((p - np.array(loc)) @ ns)
            if sd < down_clear:
                V_down[k] += ns * (down_clear - sd)
        D_d = (V_down - V0_down).reshape(n_u, n_ring, 3)
        for _ in range(2):
            D_d = 0.5 * D_d + 0.125 * (
                np.roll(D_d, 1, 0) + np.roll(D_d, -1, 0) + np.roll(D_d, 1, 1) + np.roll(D_d, -1, 1)
            )
        V_down = V0_down + D_d.reshape(-1, 3)
    for k, p in enumerate(V_down):
        loc, _, fi, _ = bvh_down.find_nearest(Vector(p), 0.045)
        if loc is not None:
            ns = unit(N_down[skin.T[fi]].sum(0))
            sd = float((p - np.array(loc)) @ ns)
            if sd < down_clear:
                V_down[k] += ns * (down_clear - sd)
    V_out = gu.unpose(V_down, W, M_down)
    for k, p in enumerate(V_out):
        loc, _, fi, _ = bvh_rest.find_nearest(Vector(p), 0.03)
        if loc is not None:
            ns = unit(N_rest[skin.T[fi]].sum(0))
            sd = float((p - np.array(loc)) @ ns)
            if sd < 0.0020:
                V_out[k] += ns * (0.0020 - sd)
    return V_out


def sleeves(car, skin, C, cfg, body=None, rig=None):
    """Sleeves: puff with 1 cm cream elastic band, rolled elbow sleeve with cream cuff, or none; 2.5 mm rolled hems."""
    mode = cfg["sleeves"]
    if mode == "none":
        return
    U, E, _ = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    if not hasattr(car, "part_map"):
        car.part_map = {}
    mat_cloth = ACCENT_SLOTS[cfg["accent"]]
    slv0 = len(car.V)

    has_down = body is not None and rig is not None
    if has_down:
        P_down = gu.posed(body, rig, fp.arms_down)
        M_down = gu.bone_mats(rig, skin.groups)
        pg.reset_pose(rig)
        bpy.context.view_layer.update()
        bvh_down = BVHTree.FromPolygons([tuple(p) for p in P_down], [tuple(t) for t in skin.T])
        N_down = bf.vnormals(P_down, skin.T)
        bvh_rest = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
        N_rest = bf.vnormals(skin.P0, skin.T)

    if mode == "puff":
        S = SLEEVE_PUFF
        xa, xb, xc = S["x_top"], S["x_band0"], S["x_band1"]
        xs = np.concatenate([
            np.linspace(xa, xb, S["rows"] - 4, endpoint=False),
            np.linspace(xb, xc, 5),
        ])
        phis = np.linspace(-math.pi, math.pi, S["n"], endpoint=False)
        nv = len(xs)
        band_j0 = nv - 5
        for side in (1, -1):
            A, R = arm_radius(skin, C, side, xs, phis)
            G = np.zeros((S["n"], nv, 3))
            for i, f in enumerate(phis):
                outer = 0.25 + 0.75 * (0.5 + 0.5 * math.cos(f)) ** 0.8
                under = 0.5 - 0.5 * math.cos(f)
                for j, x in enumerate(xs):
                    u = np.clip((x - xa) / (xb - xa), 0.0, 1.0)
                    under_lift = 0.0020 * under * (1.0 - float(sst(0.18, 0.26, x)))
                    puff_shape = S["puff"] * outer * (math.sin(math.pi * u ** 1.08) ** 0.78)
                    fold = S["fold_amp"] * outer * math.sin(math.pi * u) * (0.5 + 0.5 * math.sin(S["folds"] * f + 1.8 * u))
                    band_step = 0.0008 * float(sst(xb - 0.003, xb + 0.002, x))
                    G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * (R[i, j] + S["ease"] + under_lift + puff_shape + fold + band_step)
            N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
            if ((G - A[None]) * N).sum() < 0:
                N = -N
            V, F2, node, n_ring = _shell_with_rolled_hems(G, N, S["thick"], mat_cloth, mat_band=LINEN_CREAM, band_j0=band_j0)
            W_base = _sleeve_weights(skin, G.reshape(-1, 3), side, S["n"], nv)
            W = W_base[node]
            if has_down:
                V = _sleeve_clear_down(V, W, skin, P_down, M_down, bvh_down, N_down, bvh_rest, N_rest, S["down_clear"], S["n"], n_ring)
            b_slv = len(car.V)
            car.put(V, F2, W)
            car.part_ranges.append((b_slv, len(car.V), "sleeves"))

    elif mode == "elbow":
        S = SLEEVE_ELBOW
        xa = U[0] + S["start_off"]
        xc = E[0] + S["end_off"]
        cuff_x = xc - S["cuff_len"]
        xs = np.concatenate([
            np.linspace(xa, cuff_x, S["rows"] - 4, endpoint=False),
            np.linspace(cuff_x, xc, 5),
        ])
        phis = np.linspace(-math.pi, math.pi, S["n"], endpoint=False)
        nv = len(xs)
        cuff_j0 = nv - 5
        for side in (1, -1):
            A, R = arm_radius(skin, C, side, xs, phis)
            G = np.zeros((S["n"], nv, 3))
            for i, f in enumerate(phis):
                outer = 0.25 + 0.75 * (0.5 + 0.5 * math.cos(f))
                under = 0.5 - 0.5 * math.cos(f)
                for j, x in enumerate(xs):
                    u = max(0.0, (x - xa) / (xc - xa))
                    under_lift = 0.0024 * under * (1.0 - float(sst(U[0] + 0.03, U[0] + 0.11, x)))
                    cuff_u = max(0.0, (x - cuff_x) / max(S["cuff_len"], 1e-6))
                    cuff_lift = lerp(S["cuff_lift"][0], S["cuff_lift"][1], 1.0 - cuff_u) * float(sst(cuff_x - 0.004, cuff_x + 0.003, x))
                    fold = S["fold_amp"] * sst(0.15, 0.85, u) * outer * (0.5 + 0.5 * math.sin(S["folds"] * f + 0.8 * side))
                    G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * (R[i, j] + S["ease"] + under_lift + cuff_lift + fold)
            N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
            if ((G - A[None]) * N).sum() < 0:
                N = -N
            V, F2, node, n_ring = _shell_with_rolled_hems(G, N, S["thick"], mat_cloth, mat_band=LINEN_CREAM, band_j0=cuff_j0)
            W_base = _sleeve_weights(skin, G.reshape(-1, 3), side, S["n"], nv)
            W = W_base[node]
            if has_down:
                V = _sleeve_clear_down(V, W, skin, P_down, M_down, bvh_down, N_down, bvh_rest, N_rest, S["down_clear"], S["n"], n_ring)
            b_slv = len(car.V)
            car.put(V, F2, W)
            car.part_ranges.append((b_slv, len(car.V), "sleeves"))

    if len(car.V) > slv0 and not any(t == "sleeves" for _, _, t in car.part_ranges):
        car.part_ranges.append((slv0, len(car.V), "sleeves"))


def _vial_solid(mat_glass):
    """Small glass potion vial with brass neck collar and cork stopper (local +Y up, center at 0)."""
    h, r = VIAL_H, VIAL_R
    parts = [
        stack([(-0.5 * h, ngon(r * 0.72, 12)), (-0.42 * h, ngon(r, 12)),
               (0.18 * h, ngon(r, 12)), (0.30 * h, ngon(VIAL_NECK_R * 0.90, 12))], mat_glass, 1),
        stack([(0.30 * h, ngon(VIAL_NECK_R * 1.15, 12)), (0.30 * h + VIAL_NECK_H, ngon(VIAL_NECK_R * 1.15, 12))], BRASS, 1),
        stack([(0.30 * h + VIAL_NECK_H, ngon(VIAL_CORK_R, 10)),
               (0.30 * h + VIAL_NECK_H + VIAL_CORK_H, ngon(VIAL_CORK_R * 0.85, 10))], CORK, 1),
    ]
    return join(parts)


def _buckle_solid(w, h, frame, depth, mat=BRASS):
    """Rectangular brass buckle frame + prong (local Z out, X along strap, Y across)."""
    parts = []
    for sx in (-1.0, 1.0):
        V, F = stack([(-0.5 * depth, rrect(frame, h + frame, 0.0008, 2)), (0.5 * depth, rrect(frame, h + frame, 0.0008, 2))], mat)
        parts.append(shift((V, F), (sx * 0.5 * w, 0.0, 0.0)))
    for sy in (-1.0, 1.0):
        V, F = stack([(-0.5 * depth, rrect(w, frame, 0.0008, 2)), (0.5 * depth, rrect(w, frame, 0.0008, 2))], mat)
        parts.append(shift((V, F), (0.0, sy * 0.5 * h, 0.0)))
    V, F = stack([(-0.35 * depth, rrect(0.60 * w, 0.70 * frame, 0.0006, 2)),
                  (0.35 * depth, rrect(0.60 * w, 0.70 * frame, 0.0006, 2))], mat)
    parts.append(shift((V, F), (0.14 * w, 0.0, 0.30 * depth)))
    return join(parts)


def _satchel_solid(w, h, d, with_sprig=True):
    """Rounded brown leather herb satchel with flap, brass buckle, and green leaf sprig sticking out."""
    parts = []
    # Main rounded leather pouch body (local Y up, top at y=0, front +Z)
    secs = [
        (0.006, rrect(w * 0.84, d * 0.78, 0.004)),
        (0.0, rrect(w * 0.96, d * 0.94, 0.005)),
        (-0.55 * h, rrect(w, d, 0.006)),
        (-0.88 * h, rrect(w * 0.92, d * 0.88, 0.006)),
        (-h, rrect(w * 0.58, d * 0.56, 0.004)),
    ]
    parts.append(shift(stack(secs, LEA, 1), (0.0, 0.0, 0.5 * d)))
    # Top folded flap (darker leather)
    flap_secs = [
        (0.010, rrect(w * 0.90, d * 0.86, 0.004)),
        (0.0, rrect(w * 1.04, d * 1.06, 0.005)),
        (-0.34 * h, rrect(w * 1.04, d * 1.08, 0.005)),
        (-0.50 * h, rrect(w * 0.62, d * 1.04, 0.004)),
    ]
    parts.append(shift(stack(flap_secs, LEA_DARK, 1), (0.0, 0.0, 0.5 * d + 0.001)))
    # Brass clasp on flap front
    parts.append(shift(_buckle_solid(0.013, 0.012, 0.0028, 0.0032, BRASS), (0.0, -0.44 * h, d + 0.003)))
    sat_end = len(join(parts)[0])
    if with_sprig:
        # 3D green Ilmara leaf sprig sticking out from under the satchel flap
        sp = []
        L = SATCHEL_SPRIG_LEN
        stem = stack([(0.0, ngon(0.0014, 6)), (L * 0.92, ngon(0.0008, 6))], LEAF, 1)
        sp.append(shift(stem, (-0.014, -0.004, 0.45 * d)))
        for k, (lx, ly, tilt) in enumerate(((-0.014, 0.012, 0.55), (-0.008, 0.020, -0.50),
                                            (-0.018, 0.024, 0.48), (-0.012, 0.032, -0.35))):
            lf_pts = np.array([(0.0055 * math.sin(a), 0.0022 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 10, endpoint=False)])
            lv, lf = stack([(0.0, lf_pts * 0.35), (0.008, lf_pts), (0.016, lf_pts * 0.25)], LEAF, 1)
            ct, st = math.cos(tilt), math.sin(tilt)
            R_t = np.array([[ct, -st, 0], [st, ct, 0], [0, 0, 1.0]])
            sp.append((lv @ R_t.T + np.array((lx, ly, 0.48 * d + 0.002 * k)), lf))
        parts += sp
    full = join(parts)
    return full, sat_end


def _pouch_solid(w, h, d):
    """Small rounded leather belt pouch with flap and brass stud."""
    parts = [
        shift(stack([
            (0.005, rrect(w * 0.85, d * 0.78, 0.003)),
            (0.0, rrect(w * 0.98, d * 0.96, 0.004)),
            (-0.55 * h, rrect(w, d, 0.005)),
            (-0.90 * h, rrect(w * 0.88, d * 0.82, 0.004)),
            (-h, rrect(w * 0.52, d * 0.48, 0.003)),
        ], LEA, 1), (0.0, 0.0, 0.5 * d)),
        shift(stack([
            (0.008, rrect(w * 0.92, d * 0.86, 0.003)),
            (0.0, rrect(w * 1.05, d * 1.08, 0.004)),
            (-0.36 * h, rrect(w * 1.04, d * 1.08, 0.004)),
            (-0.52 * h, rrect(w * 0.58, d * 1.02, 0.003)),
        ], LEA_DARK, 1), (0.0, 0.0, 0.5 * d + 0.001)),
        shift(stack([(0.0, ngon(0.0032, 10)), (0.0024, ngon(0.0022, 10))], BRASS), (0.0, -0.44 * h, d + 0.002)),
    ]
    return join(parts)


def _trace_hull_point(bvh_list, c_axis, z, t_ang):
    """Outermost surface hit + normal across a list of BVHTrees at height z and torso angle t_ang (0=front)."""
    d = Vector((math.sin(float(t_ang)), -math.cos(float(t_ang)), 0.0))
    orig = Vector((c_axis[0], c_axis[1], float(z))) + d * 0.45
    best_r = -1.0
    best_pt, best_n = None, None
    for bvh in bvh_list:
        hit = bvh.ray_cast(orig, -d, 0.45)
        if hit[0] is not None:
            r = 0.45 - hit[3]
            if r > best_r:
                best_r = r
                best_pt = np.array(hit[0])
                best_n = unit(np.array(hit[1]))
    if best_pt is None:
        return np.array((c_axis[0], c_axis[1], float(z))) + np.array((d.x, d.y, 0.0)) * 0.12, np.array((d.x, d.y, 0.0))
    return best_pt, best_n


class SurfaceCarrierDeco(Deco):
    """Bandolier, vials, pouch belt, pouches, and herb satchel anchored onto live bodice/skin across body keys."""

    def __init__(self, bodice, ghost, skin, C):
        super().__init__(bodice)
        self.ghost = ghost
        self.skin = skin
        self.C = C
        torso_mask = (skin.wleg[skin.T] < 0.65).any(1) & (
            (skin.warm[skin.T] < 0.65).any(1) | (np.abs(skin.P0[skin.T][:, :, 0]) < BANDOLIER_SH_SKIN_X).all(1)
        )
        self._skin_tris = skin.T[torso_mask] if torso_mask.any() else skin.T
        self._layers = {"bod": bodice}
        self._bvh0 = {
            "bod": BVHTree.FromPolygons([tuple(p) for p in bodice.base[0]], [tuple(t) for t in bodice.cl.T]),
            "skn": BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in self._skin_tris]),
        }
        self.part_ranges = []
        self.colgante_ranges = []
        self._W_blocks = []
        self._loops = []
        self._curve_solids = []
        self._anchor_solids = []
        self._satchels = []

    def _bind(self, pt, order=("bod", "skn"), garment_max=0.010):
        best = None
        for tag in order:
            bvh = self._bvh0[tag]
            loc, _, fi, _ = bvh.find_nearest(Vector(pt))
            if loc is None:
                continue
            loc_a = np.array(loc)
            d = float(np.linalg.norm(pt - loc_a))
            if tag == "skn":
                P0, N0, T0 = self.skin.P0, bf.vnormals(self.skin.P0, self.skin.T), self._skin_tris
            else:
                L = self._layers[tag]
                P0, N0, T0 = L.base[0], L.base[1], L.cl.T
            tri = T0[fi]
            bary = bf.bary_of(P0, tri, loc_a)
            n0 = unit((N0[tri] * bary[:, None]).sum(0))
            off_n = float((pt - loc_a) @ n0)
            cand = (tag, tri, bary, off_n, d)
            if tag == "bod" and d <= garment_max:
                return cand
            if best is None or d < best[4]:
                best = cand
        return best

    def _eval_bind(self, bind, live):
        tag, tri, bary, off_n, _ = bind
        P, N = live[tag]
        p = (P[tri] * bary[:, None]).sum(0)
        n = unit((N[tri] * bary[:, None]).sum(0))
        return p + n * off_n, n

    def add_loop(self, pts, nrms, prof_2d, mat, tag, W_pts, up_axis=False, order=("bod", "skn"), smooth_closed=True):
        m = len(pts)
        binds = [self._bind(pts[k], order=order) for k in range(m)]
        binds_tri = [b[1] for b in binds]
        binds_bary = [b[2] for b in binds]
        n_p = len(prof_2d)
        V0, Nn0 = [], []
        for k in range(m):
            tan = unit(pts[(k + 1) % m] - pts[k - 1])
            if up_axis:
                n = unit(nrms[k])
                b = unit(np.array((0.0, 0.0, 1.0)) - n * float(n[2]))
            else:
                n = unit(nrms[k] - tan * float(nrms[k] @ tan))
                b = unit(np.cross(n, tan))
            for by, bz in prof_2d:
                V0.append(pts[k] + b * by + n * bz)
                Nn0.append(n)
        V0, Nn0 = np.array(V0), np.array(Nn0)
        vs = len(self.v)
        for _ in range(len(V0)):
            self.v.append((0, 0.0, 0.0, 0.0))
        ve = len(self.v)
        F_raw = []
        for k in range(m):
            a0, b0 = n_p * k, n_p * ((k + 1) % m)
            for q in ((a0 + 3, a0 + 2, b0 + 2, b0 + 3), (a0 + 1, a0 + 2, b0 + 2, b0 + 1), (a0, a0 + 3, b0 + 3, b0)):
                F_raw.append((q, mat))
        F_out = gr_outward(F_raw, V0, Nn0)
        for k in range(m):
            a0, b0 = vs + n_p * k, vs + n_p * ((k + 1) % m)
            ref = tuple(range(a0, a0 + n_p)) + tuple(range(b0, b0 + n_p))
            for f_i in range(3):
                q_loc, m_i = F_out[3 * k + f_i]
                self.f.append((tuple(vs + idx for idx in q_loc), m_i, ref, True))
        self.part_ranges.append((vs, ve, tag))
        self._W_blocks.append(np.repeat(W_pts, n_p, axis=0))
        loop_idx = len(self._loops)
        self._loops.append((binds, binds_tri, binds_bary, np.asarray(prof_2d, float), bool(up_axis), bool(smooth_closed), order, vs, ve))
        return loop_idx

    def add_curve_solid(self, loop_idx, k_station, part, n_offset, upright_tilt, W_pt, tag, clear_push=False, conform_loop=False):
        V_loc, F_loc = part
        vs = len(self.v)
        for _ in range(len(V_loc)):
            self.v.append((0, 0.0, 0.0, 0.0))
        ve = len(self.v)
        ref = tuple(range(vs, ve))
        for q, m in F_loc:
            self.f.append((tuple(vs + idx for idx in q), m, ref, True))
        self.part_ranges.append((vs, ve, tag))
        self._W_blocks.append(np.tile(W_pt, (len(V_loc), 1)))
        self._curve_solids.append((loop_idx, int(k_station), np.asarray(V_loc, float), float(n_offset), bool(upright_tilt), bool(clear_push), bool(conform_loop), vs, ve))
        return vs, ve

    def add_anchor_solid(self, pt, part, n_offset, W_pt, tag, order=("bod",)):
        bind = self._bind(pt, order=order)
        V_loc, F_loc = part
        vs = len(self.v)
        for _ in range(len(V_loc)):
            self.v.append((0, 0.0, 0.0, 0.0))
        ve = len(self.v)
        ref = tuple(range(vs, ve))
        for q, m in F_loc:
            self.f.append((tuple(vs + idx for idx in q), m, ref, True))
        self.part_ranges.append((vs, ve, tag))
        self._W_blocks.append(np.tile(W_pt, (len(V_loc), 1)))
        self._anchor_solids.append((bind, np.asarray(V_loc, float), float(n_offset), vs, ve))
        return vs, ve

    def add_satchel(self, pt_belt, pt_hip, dz_sat, out_dist, strap_off, strap_dx_pair, strap_w, part_full, sat_end, W_sat, W_strap, order=("bod", "skn")):
        bind_b = self._bind(pt_belt, order=order)
        bind_h = self._bind(pt_hip, order=order)
        V_loc, F_loc = part_full
        vs = len(self.v)
        for _ in range(len(V_loc)):
            self.v.append((0, 0.0, 0.0, 0.0))
        ve = len(self.v)
        ref = tuple(range(vs, ve))
        for q, m in F_loc:
            self.f.append((tuple(vs + idx for idx in q), m, ref, True))
        self.part_ranges.append((vs, vs + sat_end, "satchel"))
        self.part_ranges.append((vs + sat_end, ve, "satchel_sprig"))
        self._W_blocks.append(np.tile(W_sat, (len(V_loc), 1)))

        # Two straight 6-station connecting leather straps (satchel slot, included in colgante_ranges for Sit drape)
        p_b0 = np.asarray(pt_belt, float)
        n_b0 = unit(p_b0[:2] - np.array((0.0, -self.C.M["hipf"])))
        d0 = unit(np.array((n_b0[0], n_b0[1], 0.0)))
        s0 = unit(np.cross(np.array((0.0, 0.0, 1.0)), d0))
        strap_blocks = []
        for dx in strap_dx_pair:
            svs = len(self.v)
            p_a0 = p_b0 + s0 * dx + d0 * strap_off
            p_s0 = p_b0 + d0 * (out_dist + 0.3 * SATCHEL_SIZE[2]) + s0 * dx + np.array((0.0, 0.0, dz_sat + 0.004))
            st_pts0 = np.array([lerp(p_a0, p_s0, u) for u in np.linspace(0.0, 1.0, 6)])
            st_v0 = np.array([
                kp + s0 * d_x + d0 * d_n
                for kp in st_pts0
                for d_x, d_n in ((-0.5 * strap_w, -0.0005), (0.5 * strap_w, -0.0005), (0.5 * strap_w, 0.0024), (-0.5 * strap_w, 0.0024))
            ])
            st_f_raw = []
            for k in range(5):
                a0, b0 = 4 * k, 4 * (k + 1)
                for q in ((a0 + 2, a0 + 3, b0 + 3, b0 + 2), (a0 + 1, a0 + 2, b0 + 2, b0 + 1), (a0, a0 + 3, b0 + 3, b0)):
                    st_f_raw.append((q, LEA_DARK))
            st_f_out = gr_outward(st_f_raw, st_v0, np.tile(d0, (len(st_v0), 1)))
            for _ in range(len(st_v0)):
                self.v.append((0, 0.0, 0.0, 0.0))
            sve = len(self.v)
            sref = tuple(range(svs, sve))
            for q, m in st_f_out:
                self.f.append((tuple(svs + idx for idx in q), m, sref, True))
            self.part_ranges.append((svs, sve, "satchel"))
            self._W_blocks.append(np.tile(W_strap, (len(st_v0), 1)))
            strap_blocks.append((float(dx), svs, sve))
        self.colgante_ranges.append((vs, len(self.v), 2.0))
        self._satchels.append((bind_b, bind_h, float(dz_sat), float(out_dist), float(strap_off), float(strap_w),
                               np.asarray(V_loc, float), vs, ve, strap_blocks))

    def finish(self):
        self._W_all = np.vstack(self._W_blocks) if self._W_blocks else np.zeros((0, len(self.skin.groups)))
        return self

    def place(self):
        P_sk, N_sk = self.ghost.last if self.ghost.last is not None else (self.skin.P0, bf.vnormals(self.skin.P0, self.skin.T))
        G_bod, N_bod = self.L.last
        live = {"bod": (G_bod, N_bod), "skn": (P_sk, N_sk)}
        is_basis = self.L.base is None or np.abs(G_bod - self.L.base[0]).max() < 1e-6
        bvh_live = None
        if not is_basis:
            bvh_live = {
                "bod": (BVHTree.FromPolygons([tuple(p) for p in G_bod], [tuple(t) for t in self.L.cl.T]), G_bod, N_bod, self.L.cl.T),
                "skn": (BVHTree.FromPolygons([tuple(p) for p in P_sk], [tuple(t) for t in self._skin_tris]), P_sk, N_sk, self._skin_tris),
            }

        def _clear_point(pt, n_ref, layers_chk, min_sd):
            if bvh_live is None:
                return pt
            for tag in layers_chk:
                bvh, Gs, Ns, Ts = bvh_live[tag]
                loc, _, fi, d = bvh.find_nearest(Vector(pt), 0.025)
                if loc is None:
                    continue
                loc_a = np.array(loc)
                tri = Ts[fi]
                ns = unit((Ns[tri] * bf.bary_of(Gs, tri, loc_a)[:, None]).sum(0))
                if float(ns @ n_ref) < 0.20:
                    continue
                sd = float((pt - loc_a) @ ns)
                if sd < min_sd:
                    pt = loc_a + ns * min_sd
            return pt

        V_out = np.zeros((len(self.v), 3))
        loop_frames = []

        for binds, _, _, prof_2d, up_axis, smooth_closed, order, vs, ve in self._loops:
            m = len(binds)
            pts = np.zeros((m, 3))
            nrms = np.zeros((m, 3))
            for k, bnd in enumerate(binds):
                pts[k], nrms[k] = self._eval_bind(bnd, live)
            if smooth_closed:
                for _ in range(2 if not is_basis else 1):
                    pts = 0.65 * pts + 0.175 * (np.roll(pts, 1, 0) + np.roll(pts, -1, 0))
                    nrms = 0.65 * nrms + 0.175 * (np.roll(nrms, 1, 0) + np.roll(nrms, -1, 0))
                    nrms /= np.maximum(np.linalg.norm(nrms, axis=1), 1e-12)[:, None]
            if not is_basis:
                for k in range(m):
                    pts[k] = _clear_point(pts[k], nrms[k], order, 0.0014)
            frames = []
            n_p = len(prof_2d)
            hw_edge = max(abs(float(by)) for by, _ in prof_2d) if not up_axis else 0.0
            for k in range(m):
                tan = unit(pts[(k + 1) % m] - pts[k - 1])
                if up_axis:
                    n = unit(nrms[k])
                    b = unit(np.array((0.0, 0.0, 1.0)) - n * float(n[2]))
                else:
                    n = unit(nrms[k] - tan * float(nrms[k] @ tan))
                    b = unit(np.cross(n, tan))
                    if not is_basis and hw_edge > 0.004:
                        for s_edge in (-1.0, 1.0):
                            ep = pts[k] + b * (s_edge * hw_edge)
                            ep_c = _clear_point(ep, n, order, 0.0012)
                            push_e = float((ep_c - ep) @ n)
                            if push_e > 0.0:
                                pts[k] += n * push_e
                frames.append((pts[k], tan, b, n))
                for r_i, (by, bz) in enumerate(prof_2d):
                    V_out[vs + k * n_p + r_i] = pts[k] + b * float(by) + n * float(bz)
            loop_frames.append(frames)

        for loop_idx, ks, V_loc, n_off, upright_tilt, clear_push, conform_loop, vs, ve in self._curve_solids:
            frames_l = loop_frames[loop_idx]
            pt, tan, b, n = frames_l[ks]
            if conform_loop:
                m_l = len(frames_l)
                pts_l = np.array([fr[0] for fr in frames_l])
                bs_l = np.array([fr[2] for fr in frames_l])
                ns_l = np.array([fr[3] for fr in frames_l])
                seg = np.linalg.norm(np.diff(np.vstack([pts_l, pts_l[:1]]), axis=0), axis=1)
                s_cum = np.concatenate([[0.0], np.cumsum(seg)])
                perim = s_cum[-1]
                s0 = s_cum[ks]
                Vp = np.zeros_like(V_loc)
                for vi, (lx, ly, lz) in enumerate(V_loc):
                    sq = (s0 + float(lx)) % perim
                    k0 = int(np.searchsorted(s_cum, sq, side="right") - 1)
                    k0 = max(0, min(m_l - 1, k0))
                    k1 = (k0 + 1) % m_l
                    ds = max(seg[k0], 1e-9)
                    f_s = (sq - s_cum[k0]) / ds
                    p_s = lerp(pts_l[k0], pts_l[k1], f_s)
                    b_s = unit(lerp(bs_l[k0], bs_l[k1], f_s))
                    n_s = unit(lerp(ns_l[k0], ns_l[k1], f_s))
                    Vp[vi] = p_s + b_s * float(ly) + n_s * (n_off + float(lz))
                V_out[vs:ve] = Vp
                continue
            if upright_tilt:
                up_v = unit(b * 0.72 + np.array((0.0, 0.0, 0.70)))
                right_v = unit(np.cross(up_v, n))
                up_v = unit(np.cross(n, right_v))
                B = np.stack([right_v, up_v, n], 1)
            else:
                tan_p = unit(tan - n * float(tan @ n))
                b_p = unit(np.cross(n, tan_p))
                B = np.stack([tan_p, b_p, n], 1)
            Vp = V_loc @ B.T + (pt + n * n_off)
            if clear_push and not is_basis:
                min_sd = 1e9
                for vi in range(0, len(Vp), 3):
                    bvh, Gs, Ns, Ts = bvh_live["bod"]
                    loc, _, fi, d = bvh.find_nearest(Vector(Vp[vi]), 0.025)
                    if loc is not None:
                        tri = Ts[fi]
                        ns = unit((Ns[tri] * bf.bary_of(Gs, tri, np.array(loc))[:, None]).sum(0))
                        if float(ns @ n) > 0.25:
                            min_sd = min(min_sd, float((Vp[vi] - np.array(loc)) @ ns))
                if min_sd < 0.0005:
                    Vp = Vp + n * (0.0008 - min_sd)
            V_out[vs:ve] = Vp

        for bnd, V_loc, n_off, vs, ve in self._anchor_solids:
            pt, n = self._eval_bind(bnd, live)
            side = unit(np.cross(np.array((0.0, 0.0, 1.0)), n))
            up_p = unit(np.cross(n, side))
            B = np.stack([side, up_p, n], 1)
            V_out[vs:ve] = V_loc @ B.T + (pt + n * n_off)

        for bind_b, bind_h, dz_sat, out_dist, strap_off, strap_w, V_loc, vs, ve, strap_blocks in self._satchels:
            p_b, n_b = self._eval_bind(bind_b, live)
            p_h, n_h = self._eval_bind(bind_h, live)
            d_out = unit(0.6 * n_b + 0.4 * n_h)
            side_s = unit(np.cross(np.array((0.0, 0.0, 1.0)), d_out))
            up_s = unit(np.cross(d_out, side_s))
            B_s = np.stack([side_s, up_s, d_out], 1)
            p_sat = p_b + d_out * out_dist + np.array((0.0, 0.0, dz_sat))
            sd_h = float((p_sat - p_h) @ d_out)
            if sd_h < 0.0025:
                p_sat = p_sat + d_out * (0.0025 - sd_h)
            V_out[vs:ve] = V_loc @ B_s.T + p_sat
            for dx, svs, sve in strap_blocks:
                p_a = p_b + side_s * dx + d_out * strap_off
                p_s = p_sat + side_s * dx + d_out * (0.3 * SATCHEL_SIZE[2]) + np.array((0.0, 0.0, 0.004))
                st_pts = np.array([lerp(p_a, p_s, u) for u in np.linspace(0.0, 1.0, 6)])
                k_v = svs
                for kp in st_pts:
                    for d_x, d_n in ((-0.5 * strap_w, -0.0005), (0.5 * strap_w, -0.0005),
                                     (0.5 * strap_w, 0.0024), (-0.5 * strap_w, 0.0024)):
                        V_out[k_v] = kp + side_s * d_x + d_out * d_n
                        k_v += 1
        return V_out

    def weights(self, W_l):
        return self._W_all[:, :W_l.shape[1]]


def _trace_shoulder_crest(bvh_list, x_q, y_q):
    """Highest surface hit + normal casting downward (-Z) onto shoulder crest."""
    orig = Vector((float(x_q), float(y_q), 1.56))
    best_z = -9.0
    best_pt, best_n = None, None
    for bvh in bvh_list:
        hit = bvh.ray_cast(orig, Vector((0.0, 0.0, -1.0)), 0.45)
        if hit[0] is not None and hit[0].z > best_z:
            best_z = float(hit[0].z)
            best_pt = np.array(hit[0])
            best_n = unit(np.array(hit[1]))
    if best_pt is None:
        return np.array((float(x_q), float(y_q), 1.385)), np.array((0.0, 0.0, 1.0))
    return best_pt, best_n


def _bandolier_parts(car_dec, skin, C, bodice, cfg):
    """Diagonal brown leather bandolier (right shoulder -> left hip) with brass buckle + 5 glass vials in loops."""
    if cfg["carry"] not in ("bandolier", "both"):
        return
    cropped = cfg["top"] == "cropped"
    ax = np.array((0.0, -C.M["hipf"]))

    G_bod, T_bod = bodice.base[0], bodice.cl.T
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G_bod], [tuple(t) for t in T_bod])
    torso_mask = (skin.wleg[skin.T] < 0.65).any(1) & (
        (skin.warm[skin.T] < 0.65).any(1) | (np.abs(skin.P0[skin.T][:, :, 0]) < BANDOLIER_SH_SKIN_X).all(1)
    )
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T[torso_mask]])
    bvh_skin_all = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])

    bvhs = [bvh_bod, bvh_skin]
    z_hip = (POUCH_BELT["z_crop"] if cropped else POUCH_BELT["z_full"]) + BANDOLIER_HIP_BELT_OFF
    n_f, n_b, n_sh = 34, 24, 10
    pts, nrms = [], []

    # Front diagonal: right collarbone (-0.82 rad) across bodice cleavage bridge down to left hip (+1.12 rad)
    for u in np.linspace(0.0, 1.0, n_f, endpoint=False):
        t_a = lerp(-0.82, 1.12, float(u))
        z_a = lerp(1.335, z_hip, float(u)) + 0.010 * math.sin(math.pi * float(u)) * (1.0 - float(u))
        p, n = _trace_hull_point(bvhs, ax, z_a, t_a)
        pts.append(p)
        nrms.append(n)

    # Back diagonal: left hip (+1.12 rad) across back up to right shoulder blade (2*pi - 1.50 rad)
    for u in np.linspace(0.0, 1.0, n_b, endpoint=False):
        t_a = lerp(1.12, 2.0 * math.pi - 1.50, float(u))
        z_a = lerp(z_hip, 1.325, float(u))
        p, n = _trace_hull_point(bvhs, ax, z_a, t_a)
        pts.append(p)
        nrms.append(n)

    # Right shoulder crest: trace downward (-Z) from back shoulder blade to front collarbone
    p_back_end = pts[-1]
    p_front_start = pts[0]
    for u in np.linspace(0.0, 1.0, n_sh, endpoint=False):
        v_u = float(u)
        xq = lerp(float(p_back_end[0]), float(p_front_start[0]), v_u)
        xq = lerp(xq, BANDOLIER_SH_X[1], math.sin(math.pi * v_u))
        yq = lerp(float(p_back_end[1]), float(p_front_start[1]), v_u)
        p, n = _trace_shoulder_crest([bvh_bod, bvh_skin], xq, yq)
        pts.append(p)
        nrms.append(n)

    pts, nrms = np.array(pts), np.array(nrms)
    for _ in range(4):
        pts = 0.5 * pts + 0.25 * (np.roll(pts, 1, 0) + np.roll(pts, -1, 0))
        nrms = 0.5 * nrms + 0.25 * (np.roll(nrms, 1, 0) + np.roll(nrms, -1, 0))
        nrms /= np.maximum(np.linalg.norm(nrms, axis=1), 1e-12)[:, None]

    for k in range(len(pts)):
        if nrms[k, 2] > 0.45 and pts[k, 2] > 1.31:
            p, n = _trace_shoulder_crest([bvh_bod, bvh_skin], pts[k, 0], pts[k, 1])
        else:
            p, n = _trace_hull_point(bvhs, ax, pts[k, 2], math.atan2(pts[k, 0] - ax[0], -(pts[k, 1] - ax[1])))
        pts[k] = 0.25 * pts[k] + 0.75 * p
        nrms[k] = unit(0.25 * nrms[k] + 0.75 * n)

    hw, thick = 0.5 * BANDOLIER_W, BANDOLIER_T
    # Push center and both strap edges clear of underlying skin/bodice
    N_sk_all = bf.vnormals(skin.P0, skin.T)
    for _ in range(2):
        for k in range(len(pts)):
            tan = unit(pts[(k + 1) % len(pts)] - pts[k - 1])
            n = unit(nrms[k] - tan * float(nrms[k] @ tan))
            b = unit(np.cross(n, tan))
            for q_pt in (pts[k], pts[k] - b * hw, pts[k] + b * hw):
                loc, _, fi, _ = bvh_skin_all.find_nearest(Vector(q_pt), 0.03)
                if loc is not None:
                    ns = unit(N_sk_all[skin.T[fi]].sum(0))
                    sd = float((q_pt - np.array(loc)) @ ns)
                    if sd < BANDOLIER_EASE:
                        pts[k] += ns * (BANDOLIER_EASE - sd)
            loc, n_g, _, d = bvh_bod.find_nearest(Vector(pts[k]), 0.025)
            if loc is not None and float(np.array(n_g) @ nrms[k]) > 0.25:
                sd = float((pts[k] - np.array(loc)) @ np.array(n_g))
                if sd < BANDOLIER_EASE:
                    pts[k] += np.array(n_g) * (BANDOLIER_EASE - sd)

    prof = ((-hw, -0.0004), (hw, -0.0004), (hw * 0.90, thick), (-hw * 0.90, thick))
    W_s = gr.nearest_w(skin, pts)
    loop_idx = car_dec.add_loop(pts, nrms, prof, LEA, "bandolier", W_s, up_axis=False, order=("bod", "skn"), smooth_closed=True)

    k_bk = int(round(BANDOLIER_BUCKLE_U * n_f))
    bw, bh, bf_t, bd = BANDOLIER_BUCKLE
    bk_off = thick + BANDOLIER_BUCKLE_SINK + 0.5 * bd
    car_dec.add_curve_solid(loop_idx, k_bk, _buckle_solid(bw, bh, bf_t, bd, BRASS), bk_off, False, W_s[k_bk], "bandolier_buckle", clear_push=False, conform_loop=True)

    u_vials = np.linspace(VIAL_T_SPAN[0], VIAL_T_SPAN[1], VIAL_COUNT)
    for iv, uv_t in enumerate(u_vials):
        kf = int(round(float(uv_t) * n_f))
        car_dec.add_curve_solid(loop_idx, kf, _vial_solid(VIAL_MATS[iv]), thick + VIAL_R * 0.85, True, W_s[kf], "vials", clear_push=True)
        lp_secs = [
            (-0.5 * VIAL_LOOP_W, rrect(VIAL_R * 2.25, VIAL_R * 1.95, 0.0025)),
            (0.5 * VIAL_LOOP_W, rrect(VIAL_R * 2.25, VIAL_R * 1.95, 0.0025)),
        ]
        car_dec.add_curve_solid(loop_idx, kf, stack(lp_secs, LEA_DARK, 1), thick + VIAL_R * 0.70, True, W_s[kf], "vial_loops", clear_push=True)


def _pouch_belt_and_satchel(car_dec, skin, C, bodice, cfg):
    """Optional 4-pouch belt (carry=pouch_belt|both) + fixed left-hip herb satchel with leaf sprig."""
    cropped = cfg["top"] == "cropped"
    has_pouch_belt = cfg["carry"] in ("pouch_belt", "both")
    ax = np.array((0.0, -C.M["hipf"]))

    G_bod, T_bod = bodice.base[0], bodice.cl.T
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G_bod], [tuple(t) for t in T_bod])
    torso_mask = (skin.warm[skin.T] < 0.65).any(1) & (skin.wleg[skin.T] < 0.65).any(1)
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T[torso_mask]])
    bvhs = [bvh_skin] if cropped else [bvh_bod, bvh_skin]
    order_attach = ("skn",) if cropped else ("bod", "skn")

    z_belt = POUCH_BELT["z_crop"] if cropped else POUCH_BELT["z_full"]
    Wh = group_w(skin, Hips=1.0)

    if has_pouch_belt:
        ts_b = np.linspace(-math.pi, math.pi, 96, endpoint=False)
        bw, bt = POUCH_BELT["w"], POUCH_BELT["t"]
        pts_b, nrms_b = [], []
        for t_a in ts_b:
            p, n = _trace_hull_point(bvhs, ax, z_belt, float(t_a))
            pts_b.append(p)
            nrms_b.append(n)
        pts_b, nrms_b = np.array(pts_b), np.array(nrms_b)
        prof_b = ((-0.5 * bw, -0.0004), (0.5 * bw, -0.0004), (0.5 * bw, bt), (-0.5 * bw, bt))
        W_b = np.tile(Wh, (len(pts_b), 1))
        belt_idx = car_dec.add_loop(pts_b, nrms_b, prof_b, LEA_DARK, "pouch_belt", W_b, up_axis=True, order=order_attach, smooth_closed=False)
        k_front = int(np.argmin(np.abs(ts_b)))
        bkw, bkh, bkf, bkd = POUCH_BELT["buckle"]
        car_dec.add_curve_solid(belt_idx, k_front, _buckle_solid(bkw, bkh, bkf, bkd, BRASS), bt + 0.0008, False, Wh, "pouch_belt", clear_push=False)

        pw, ph, pd = POUCH_SMALL
        for tp in POUCH_BELT_ANGLES:
            pp_pt, _ = _trace_hull_point(bvhs, ax, z_belt, tp)
            W_p = group_w(skin, Hips=0.88, **{("LeftUpperLeg" if tp > 0 else "RightUpperLeg"): 0.12})
            car_dec.add_anchor_solid(pp_pt, _pouch_solid(pw, ph, pd), bt + 0.0004, W_p, "pouches", order=order_attach)

    t_s = SATCHEL_T
    z_top_s = SATCHEL_Z_CROP if cropped else SATCHEL_Z_FULL
    p_belt, _ = _trace_hull_point(bvhs, ax, z_belt, t_s)
    p_hip, _ = _trace_hull_point(bvhs, ax, z_top_s - 0.04, t_s)
    W_sat = group_w(skin, Hips=0.78, LeftUpperLeg=0.22)
    sw, sh, sd = SATCHEL_SIZE
    sat_full, sat_end = _satchel_solid(sw, sh, sd, with_sprig=True)
    strap_off = 0.0010 if not has_pouch_belt else POUCH_BELT["t"]
    car_dec.add_satchel(p_belt, p_hip, z_top_s - z_belt, SATCHEL_OUT[0], strap_off, (-0.28 * sw, 0.28 * sw), SATCHEL_STRAP_W, sat_full, sat_end, W_sat, Wh, order=order_attach)


def chest(C, body, rig, skin, keys, cfg=None):
    cfg = cfg or variant_chest(0)
    top_mode = cfg["top"]
    mat_cloth = ACCENT_SLOTS[cfg["accent"]]
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)

    bodice_passes = []
    if top_mode == "off_shoulder":
        bodice_passes = [
            (lambda G: (G[:, 1] + C.M["hipf"] > 0.0)
             & (G[:, 2] > BACK_SLIT["z0"] - BACK_SLIT["pad"]) & (G[:, 2] < BACK_SLIT["z1"] + BACK_SLIT["pad"])
             & (np.abs(G[:, 0]) < BACK_SLIT["half_w"] + BACK_SLIT["pad"]), 2),
            (lambda G: (G[:, 1] + C.M["hipf"] > 0.0)
             & (G[:, 2] > BACK_SLIT["z0"] - BACK_SLIT["band"]) & (G[:, 2] < BACK_SLIT["z1"] + BACK_SLIT["band"])
             & (np.abs(G[:, 0]) < BACK_SLIT["half_w"] + BACK_SLIT["band"]), 1),
        ]
    else:
        z_sh_b = float(C.B["Neck"][2]) - 0.045
        bodice_passes = [
            (lambda G: np.abs(G[:, 2] - np.where(G[:, 1] + C.M["hipf"] < 0.02,
                                                  sweetheart_top_z(np.abs(G[:, 0]), C.M["nipS"]),
                                                  z_sh_b)) < 0.018, 1),
        ]

    closed_ref = _layer_with_zone_refine(
        lambda: BodiceLayer(skin, C.M, cut_bodice(C, cfg, closed_only=(top_mode != "off_shoulder")), BODICE_EASE,
                            torso=True, split=False, trim=0, mats=(mat_cloth, mat_cloth),
                            extra=None, top_mode=("off_shoulder" if top_mode == "off_shoulder" else "closed"),
                            hipf=C.M["hipf"], closed_ref=None, fold_fn=bodice_folds(C, cfg)),
        bodice_passes,
    )
    closed_ref.wall_mat = mat_cloth
    closed_ref.M = C.M
    closed_ref.shape(skin.P0, NP)

    if top_mode == "off_shoulder":
        bodice = slice_bodice_back_slit(closed_ref, skin, C, mat_cloth)
        bodice.shape(skin.P0, NP)
    else:
        bodice = _layer_with_zone_refine(
            lambda: BodiceLayer(skin, C.M, cut_bodice(C, cfg), BODICE_EASE, torso=True, split=False, trim=0,
                                mats=(mat_cloth, mat_cloth), extra=None,
                                top_mode=top_mode, hipf=C.M["hipf"], closed_ref=closed_ref,
                                fold_fn=bodice_folds(C, cfg)),
            bodice_passes,
        )
        bodice.M = C.M
        bodice.wall_mat = mat_cloth
        bodice.part_tag = "bodice"
        bodice.shape(skin.P0, NP)

    layers = [bodice]
    decos = []

    if top_mode == "off_shoulder":
        decos.append(back_slit_rim(bodice, closed_ref, PLUM))
        decos.append(_back_slit_lacing(bodice, C))
        ed_bod = bodice_edging(
            bodice, NECK_PIPING_W, PLUM, t=NECK_PIPING_T, z_min=C.z(0.85),
            C=C, top_mode=top_mode, include_armholes=False,
        )
        if ed_bod is not None:
            ed_bod.part_tag = "bodice_rim"
            decos.append(ed_bod)
    else:
        ed_bod = bodice_edging(
            bodice, NECK_PIPING_W, PLUM, t=NECK_PIPING_T, z_min=C.z(0.85),
            C=C, top_mode=top_mode, include_armholes=(cfg["sleeves"] == "none"),
        )
        if ed_bod is not None:
            ed_bod.part_tag = "bodice_rim"
            decos.append(ed_bod)

    car_dec = SurfaceCarrierDeco(bodice, ghost, skin, C)
    _bandolier_parts(car_dec, skin, C, bodice, cfg)
    _pouch_belt_and_satchel(car_dec, skin, C, bodice, cfg)
    car_dec.finish()

    car_arm = gr.Car(ghost, skin.warm > 0.30)
    car_arm.clear = 0.0032
    sleeves(car_arm, skin, C, cfg, body=body, rig=rig)

    car_ruffle = None
    if top_mode == "off_shoulder":
        car_ruffle = gr.Car(ghost)
        car_ruffle.clear = RUFFLE["clear"]
        car_ruffle.rounds = 6
        _build_off_shoulder_ruffle(car_ruffle, skin, C, body, rig, bodice)

    tail_decos = decos + ([car_dec] if car_dec.v else [])
    if car_arm.V:
        tail_decos.append(car_arm.bind())
    if car_ruffle is not None and car_ruffle.V:
        tail_decos.append(car_ruffle.bind())

    ob = piece("chest", body, rig, skin, layers + [ghost], tail_decos, keys, cfg=cfg)
    if top_mode == "off_shoulder":
        ob["_back_slit_strip"] = int(mat_cloth)
    return ob


# ------------------------------------------------------------------ forearm wraps (gloves slot: bare hands, spirals + 2 brass clasps)

def _rings_arm(skin, T, st, ax, u, v, nphi):
    ph = np.linspace(-math.pi, math.pi, nphi, endpoint=False)
    dirs = np.stack([np.cos(ph), np.sin(ph)], 1)
    nn = np.linspace(0, 2 * math.pi, 180, endpoint=False)
    nor = np.stack([np.cos(nn), np.sin(nn)], 1)
    ctr, R = [], []
    for o in st:
        Q = gu.cut_points(skin.P0, T, o, ax) - o
        if not len(Q):
            ctr.append(o)
            R.append(np.full(nphi, 0.025))
            continue
        Q = np.stack([Q @ u, Q @ v], 1)
        c = (Q.min(0) + Q.max(0)) / 2
        ctr.append(o + u * c[0] + v * c[1])
        R.append(gu.hull_r(Q - c, dirs, nor))
    return np.array(ctr), np.array(R), ph


def _along_arm(st, A, s):
    f = np.interp(min(max(s, st[0]), st[-1]), st, np.arange(len(st)))
    k = min(int(f), len(st) - 2)
    return A[k] * (1.0 - f + k) + A[k + 1] * (f - k)


def arms(C, body, rig, skin, keys):
    """Cream linen forearm bandage wraps spiralling from wrist to under elbow + two brass clasps per arm; hands bare."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    E, H = C.B["LowerArm"], C.B["Hand"]
    X_AX = np.array((1.0, 0.0, 0.0))
    Y_AX = np.array((0.0, 1.0, 0.0))
    Z_AX = np.array((0.0, 0.0, 1.0))

    # Thin cream inner sleeve liner under the spiral overlaps so twisting forearm never exposes skin gaps
    s0_arm = WRAP_ELBOW_OFF / max(H[0] - E[0], 0.1)
    s1_arm = 1.0 + WRAP_WRIST_OFF / max(H[0] - E[0], 0.1)
    liner = cj.layer(skin, C, cj.cut_arm(C, dict(s0=s0_arm, s1=s1_arm)), WRAP_LINER_EASE, NP,
                     sharp=False, trim=0.0, mats=(LINEN_CREAM, LINEN_CREAM))
    liner.wall_mat = LINEN_CREAM
    liner.part_tag = "wraps"

    car = gr.Car(ghost, skin.warm > 0.4)
    car.rounds = 1
    car.part_ranges = []
    armw = skin.Wb[:, [i for i, g in enumerate(skin.groups) if "Arm" in g or "Hand" in g]].sum(1)
    P0 = skin.P0
    x_wrist = H[0] + WRAP_WRIST_OFF
    x_elbow = E[0] + WRAP_ELBOW_OFF

    for side in (1, -1):
        on = P0[:, 0] * side > 0
        T = skin.T[on[skin.T].all(1) & (armw[skin.T] > 0.4).all(1)]
        xs = np.arange(x_wrist, x_elbow - 0.004, -0.004)
        ctr, R, ph = _rings_arm(skin, T, [np.array((x * side, H[1], H[2])) for x in xs], X_AX, Y_AX, Z_AX, WRAP_NPHI)
        for _ in range(3):
            R[1:-1] = 0.5 * R[1:-1] + 0.25 * (R[2:] + R[:-2])
            ctr[1:-1] = 0.5 * ctr[1:-1] + 0.25 * (ctr[2:] + ctr[:-2])
        st = xs[0] - xs
        total_len = float(st[-1])
        turns = max(2.0, (total_len - WRAP_WIDTH * 0.65) / WRAP_PITCH)

        # Spiral bandage ribbon with slight overlap & stepped thickness edge
        G_sp, N_sp = gr.helix(st, ctr, R, ph, Y_AX, Z_AX, turns, WRAP_WIDTH, WRAP_PITCH,
                              WRAP_THICK, 11 + (side < 0), n=WRAP_STEPS_PER_TURN, sgn=side, lift=WRAP_LIFT)
        grids = [(G_sp, N_sp, WRAP_WIDTH)]
        # Clean closed turns at wrist and below elbow so ends terminate cleanly
        grids.append(gr.ring_band(st, ctr, R, ph, Y_AX, Z_AX, 0.0, 0.016, WRAP_LIFT + 0.0004, WRAP_THICK) + (0.016,))
        grids.append(gr.ring_band(st, ctr, R, ph, Y_AX, Z_AX, max(0.0, total_len - 0.018), 0.018, WRAP_LIFT + 0.0006, WRAP_THICK) + (0.018,))

        w0 = len(car.V)
        for G, N, wd in grids:
            nu, nv = G.shape[:2]
            V = G.reshape(-1, 3)
            uv = np.zeros((nu, nv, 3))
            uv[..., 0] = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[:, 1], axis=0), axis=1))])[:, None]
            uv[..., 1] = np.linspace(0.0, wd, nv)[None, :]
            car.put(V, gr.face_out(gr.grid_faces(nu, nv, LINEN_CREAM), V, N.reshape(-1, 3)),
                    gr.nearest_w(skin, V, side), uv=uv.reshape(-1, 3))
        car.part_ranges.append((w0, len(car.V), "wraps"))

        # Two brass clasps on the outer side of each forearm
        cl_tag = "wrap_clasps_L" if side > 0 else "wrap_clasps_R"
        cw, ch_, cd = WRAP_CLASP_SZ
        for s_frac in WRAP_CLASP_S:
            s_pos = float(s_frac) * total_len
            c_arm = _along_arm(st, ctr, s_pos)
            r_arm = float(_along_arm(st, R, s_pos)[WRAP_NPHI // 2])     # phi=0 -> +Z (outer side in arms_down)
            # Outer direction (+Z in T pose -> outer forearm when arms hang down)
            d_out = np.array((0.0, 0.0, 1.0))
            p_cl = c_arm + d_out * (r_arm + WRAP_LIFT + WRAP_THICK * 2.1)
            B_cl = np.stack([X_AX * side, Y_AX, d_out], 1)
            cl_v, cl_f = stack([(-0.0004, rrect(cw, ch_, 0.0018, 3)),
                                (cd * 0.70, rrect(cw * 0.94, ch_ * 0.94, 0.0016, 3)),
                                (cd, rrect(cw * 0.72, ch_ * 0.72, 0.0012, 3))], BRASS)
            c0 = len(car.V)
            solid(car, at_frame((cl_v, cl_f), B_cl, p_cl), gr.nearest_w(skin, p_cl[None], side)[0], p_cl)
            car.part_ranges.append((c0, len(car.V), cl_tag))

    return piece("arms", body, rig, skin, [liner, ghost], [car.bind()], keys)


# ------------------------------------------------------------------ legs: skirt (mini / low / knee with right-hip slit) + cream apron + back bow

class YokeLayer(cj.Even):
    """Fitted pelvic yoke keeping leg openings and hem wall outside skin in every shape."""

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G_prev, wall = super().shape(P, NP)
        if already:
            return G_prev, wall
        G = G_prev.copy()
        bvh_skin = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in self.skin.T])
        N_skin = bf.vnormals(P, self.skin.T)
        enforce_skin_clear(G, self.cl.T, bvh_skin, YOKE_MIN_CLEAR, passes=2,
                           skin_tris=self.skin.T, skin_vnormals=N_skin, skin_pts=P)
        wall = wall + (G[self.bidx] - G_prev[self.bidx])
        clamp_wall_clear(wall, bvh_skin, self.skin.T, N_skin, BODICE_WALL_CLEAR, g_bidx=G[self.bidx])
        Nc = bf.vnormals(G, self.cl.T)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


def dress_skirt(C, skin, yoke, hm, skirt_top, cfg_l):
    """Linen skirt (mini, low-rise mini, or knee-length with high slit to right hip) with soft wide folds & cream hem trim."""
    skirt_mode = cfg_l["skirt"]
    mat_cloth = ACCENT_SLOTS[cfg_l["accent"]]
    ax, zs_hm, ts_hm, R_hm = hm
    hem_z = SKIRT_HEM_Z[skirt_mode]
    has_slit = skirt_mode == "long_slit"
    nu = SKIRT_NU
    nv = SKIRT_NV[skirt_mode]
    closed = not has_slit
    nu_s = nu + 1

    if closed:
        span_fn = lambda v: (-math.pi, math.pi)
    else:
        # Open around right-hip slit (SKIRT_SLIT_T = -0.68 rad)
        t_slit = SKIRT_SLIT_T
        def span_fn(v):
            open_a = SKIRT_SLIT_HALF_OPEN * sst(0.12, 1.0, v)
            return (t_slit + open_a, t_slit + 2.0 * math.pi - open_a)

    F = cj.sheet(C, skin, yoke, hm, dict(
        span=span_fn,
        top=skirt_top,
        hem=lambda t, hz=hem_z: hz + SKIRT_HEM_WAVE_AMP * math.cos(SKIRT_HEM_WAVES * t),
        nu=nu_s,
        nv=nv,
        ease=SKIRT_EASE_WAIST if cfg_l["rise"] == "waist" else SKIRT_EASE_LOW,
        flare=SKIRT_FLARE,
        folds=(1.0, 0.0),
        mats=(mat_cloth, mat_cloth),
        band=(0, 0),
        bottom=0.38,
        closed=closed,
    ))
    V = F.V.reshape(nv, nu_s, 3)
    fr_grid = np.asarray(F.free).reshape(nv, nu_s)
    if closed:
        V = V[:, :-1, :]
        fr_grid = fr_grid[:, :-1]
        nu_act = nu
    else:
        nu_act = nu_s

    for i in range(nu_act):
        L = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(V[:, i], axis=0), axis=1))])
        q = np.concatenate([np.linspace(0.0, L[-1] - SKIRT_HEM_TRIM, nv - 1), [L[-1]]])
        V[:, i] = np.stack([np.interp(q, L, V[:, i, k]) for k in range(3)], 1)

    ax_p = np.array((ax[0], ax[1], 0.0))
    n = V - ax_p
    n[..., 2] = 0.0
    n /= np.maximum(np.linalg.norm(n, axis=2), 1e-9)[..., None]
    t = np.unwrap(np.arctan2(n[..., 0], -n[..., 1]), axis=1)
    drop = skirt_top - V[..., 2]
    fold_wave = 0.5 + 0.5 * np.sin(SKIRT_FOLDS * t + 0.45 * np.sin(2.0 * t))
    V = V + n * (SKIRT_FOLD_AMP * sst(0.025, 0.18, drop) * fold_wave)[..., None]

    G = np.transpose(V, (1, 0, 2))
    if closed:
        Gp = np.concatenate([G[-1:], G, G[:1]])
        N = gu.grid_normals(Gp)[1:-1]
    else:
        N = gu.grid_normals(G)
    if (N * np.transpose(n, (1, 0, 2))).sum() < 0:
        N = -N
    Vs, Fs, _ = gu.shell(G, N, SKIRT_THICK, mat_cloth, closed=closed, inner=99)
    o = nu_act * nv
    Vs_out = Vs[:o].reshape(nu_act, nv, 3).copy()
    Vs_out[:, -2:, :] += N[:, -2:, :] * SKIRT_HEM_LIFT
    if has_slit:
        Vs_out[:SKIRT_SLIT_TRIM_COLS, :, :] += N[:SKIRT_SLIT_TRIM_COLS, :, :] * (0.7 * SKIRT_HEM_LIFT)
        Vs_out[-SKIRT_SLIT_TRIM_COLS:, :, :] += N[-SKIRT_SLIT_TRIM_COLS:, :, :] * (0.7 * SKIRT_HEM_LIFT)
    Vs[:o] = Vs_out.reshape(-1, 3)

    faces = []
    for q, m in Fs:
        js = [(k % o) % nv for k in q]
        is_ = [(k % o) // nv for k in q]
        inner = [k >= o for k in q]
        if max(js) == 0 and any(inner):
            continue
        is_slit_edge = has_slit and (min(is_) < SKIRT_SLIT_TRIM_COLS or max(is_) >= nu_act - SKIRT_SLIT_TRIM_COLS)
        if all(inner):
            m = PLUM if (min(js) >= nv - 2 or is_slit_edge) else mat_cloth
        elif not any(inner):
            m = LINEN_CREAM if (min(js) >= nv - 2 or is_slit_edge) else mat_cloth
        else:
            m = LINEN_CREAM
        faces.append((q, m))
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    faces = gr_outward(faces, Vs, Nn)

    if closed:
        T_idx = (np.arange(nv)[None, :] * nu_s + np.arange(nu)[:, None]).ravel()
    else:
        T_idx = (np.arange(nv)[None, :] * nu_s + np.arange(nu_s)[:, None]).ravel()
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
    if closed:
        share = share * sst(0.0, cj.CENTRE, np.minimum(np.abs(T_g), math.pi - np.abs(T_g)))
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
    return F, G


def _sample_hm(zs, ts, R, z, t):
    """Bilinear interpolation of hang_map radius R(z, t) without 1 cm bin stair-stepping."""
    z0, z1 = float(zs[0]), float(zs[-1])
    fz = np.clip((z0 - float(z)) / max(z0 - z1, 1e-9), 0.0, 1.0) * (len(zs) - 1)
    i0 = min(int(fz), len(zs) - 2)
    wz = fz - i0
    tt = math.remainder(float(t), 2.0 * math.pi)
    r0 = float(np.interp(tt, ts, R[i0], period=2.0 * math.pi))
    r1 = float(np.interp(tt, ts, R[i0 + 1], period=2.0 * math.pi))
    return lerp(r0, r1, wz)


def build_apron(C, skin, yoke, hm_yoke, hm_apron, skirt_top, cfg_l):
    """Cream apron (half or long to knee) with 2K plum Seven Lamps embroidery, libre on lower half, over skirt front."""
    mode = cfg_l["apron"]
    if mode == "none":
        return None
    ax, zs, ts, R = hm_apron
    hem_z = SKIRT_HEM_Z[cfg_l["skirt"]]
    is_long = mode == "long"
    is_waist = cfg_l["rise"] == "waist"
    bot_z = hem_z + (APRON_LONG_CLEAR_HEM if is_long else APRON_HALF_CLEAR_HEM)
    w_top, w_bot = APRON_LONG_W if is_long else APRON_HALF_W
    nu, nv = APRON_NU, APRON_NV[mode]
    mat_em = EM_LONG if is_long else EM_HALF

    V = np.zeros((nu, nv, 3))
    T_ = np.zeros((nu, nv))
    free = np.zeros((nu, nv))
    uv_outer = np.full((nu, nv, 3), -9.0)
    us = np.linspace(-1.0, 1.0, nu)
    for i, u in enumerate(us):
        z_top_u = (skirt_top - APRON_TUCK) if is_waist else (skirt_top - APRON_LOW_TIE_DROP)
        z_end = bot_z + 0.012 * (u * u)
        for j in range(nv):
            v = j / (nv - 1)
            w_cur = lerp(w_top, w_bot, float(sst(0.05, 0.90, v)))
            z = lerp(z_top_u, z_end, v)
            drop = max(0.0, z_top_u - z)
            r0 = _sample_hm(zs, ts, R, z, 0.0)
            base_ease = lerp(APRON_TUCK_EASE, APRON_OVER_SKIRT[0], float(sst(APRON_TUCK_RAMP[0], APRON_TUCK_RAMP[1], drop)))
            ease = lerp(base_ease, APRON_OVER_SKIRT[1], float(sst(0.015, 0.12, drop)))
            flare = APRON_EXTRA_FLARE * max(0.0, drop - 0.03)
            r_mid = max(r0 + ease + flare, 0.09)
            t = (u * 0.5 * w_cur) / r_mid
            tt = math.remainder(t, 2 * math.pi)
            r = _sample_hm(zs, ts, R, z, tt) + ease + flare
            r += 0.0018 * float(sst(0.05, 0.25, drop)) * math.cos(math.pi * u)
            V[i, j] = (ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z)
            T_[i, j] = tt
            # libre group on lower half of apron for Unity Cloth
            free[i, j] = float(sst(0.45, 1.0, v))
            uv_outer[i, j] = (0.5 + 0.44 * u, 1.0 - 0.03 - 0.94 * v, 0.0)

    N = gu.grid_normals(V)
    cen = np.array((ax[0], ax[1], 0.5 * (skirt_top + bot_z)))
    if ((V - cen) * N).sum() < 0:
        N = -N
    Vs, Fs, _ = gu.shell(V, N, APRON_THICK, mat_em, closed=False, inner=99)
    o = nu * nv
    faces = []
    for q, m in Fs:
        js = [(k % o) % nv for k in q]
        inner = [k >= o for k in q]
        if max(js) == 0 and any(inner):
            continue
        m_out = LINEN_CREAM if any(inner) else mat_em
        faces.append((q, m_out))
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    faces = gr_outward(faces, Vs, Nn)

    uv_all = np.vstack([uv_outer.reshape(-1, 3), np.full((o, 3), -9.0)])
    free_all = np.tile(free.ravel(), 2)
    T_flat = T_.ravel()
    V_z = V[..., 2].ravel()

    gi = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    hip_joint = min(C.B["UpperLeg"][2], skirt_top - 0.025)
    ramp = sst(0.0, 0.11, hip_joint - V_z)
    share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_flat)) / 2.0) * ramp
    left = sst(-0.50, 0.50, np.sin(T_flat))

    F = cj.Free(yoke, Vs, faces, free=free_all)
    F.uv = uv_all
    F.part_tag = "apron"

    def weights(A):
        W = A[:o] * (1.0 - ramp)[:, None]
        for g_name, w_ in (("Hips", ramp - share), ("LeftUpperLeg", share * left), ("RightUpperLeg", share * (1.0 - left))):
            W[:, gi[g_name]] += w_
        return np.vstack([W, W])

    F.W = weights
    ax0, zs0, ts0, R0 = hm_yoke
    zi = np.clip((zs0[0] - V_z) / (zs0[0] - zs0[1]), 0, len(zs0) - 1.001)
    ti = (T_flat - ts0[0]) / (ts0[1] - ts0[0])
    i0, j0 = zi.astype(int), np.floor(ti).astype(int)
    fi, fj = zi - i0, ti - j0

    def shell(P, G_):
        D = cj.hang_map(C, skin, zs0[0], 0.38, yoke, P=P, G=G_)[3] - R0
        at_ = lambda i, j: D[np.minimum(i, len(zs0) - 1), j % len(ts0)]  # noqa: E731
        d = (at_(i0, j0) * (1 - fi) * (1 - fj) + at_(i0 + 1, j0) * fi * (1 - fj)
             + at_(i0, j0 + 1) * (1 - fi) * fj + at_(i0 + 1, j0 + 1) * fi * fj)
        delta = np.stack([d * np.sin(T_flat), -d * np.cos(T_flat), np.zeros(len(d))], 1)
        return np.vstack([delta, delta])

    F.shell = shell
    return F


def _apron_ties_and_bow(car, skin, C, hm_apron, skirt_top, cfg_l, chest_ob=None):
    """Cream apron waistband sewn flush onto dress waist seam (apron top tucked underneath) + bow at center back."""
    if cfg_l["apron"] == "none":
        return
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    ax, zs, ts, R = hm_apron
    is_waist = cfg_l["rise"] == "waist"
    Wh = group_w(skin, Hips=1.0)

    bvh_bod = None
    if is_waist and chest_ob is not None:
        me_ch = chest_ob.data
        me_ch.calc_loop_triangles()
        src_co = me_ch.shape_keys.reference_key.data if me_ch.shape_keys else me_ch.vertices
        V_ch = np.array([v.co for v in src_co], float)
        T_ch = np.array([t.vertices[:] for t in me_ch.loop_triangles], int)
        if "parte" in me_ch.attributes and len(T_ch):
            pv = np.zeros(len(V_ch), dtype=np.float32)
            me_ch.attributes["parte"].data.foreach_get("value", pv)
            pids = np.round(pv).astype(int)
            T_bod = T_ch[(pids[T_ch] == PART_ID["bodice"]).all(1)]
            if len(T_bod):
                bvh_bod = BVHTree.FromPolygons([tuple(p) for p in V_ch], [tuple(t) for t in T_bod])

    def _bod_r(t_a, z_q):
        if bvh_bod is None:
            return 0.0
        dv = Vector((math.sin(t_a), -math.cos(t_a), 0.0))
        hit = bvh_bod.ray_cast(Vector((ax[0], ax[1], float(z_q))) + dv * 0.45, -dv, 0.45)
        return (0.45 - hit[3]) if hit[0] is not None else 0.0

    # Continuous cream waistband sewn flush onto dress waist seam around to back bow
    n_band = 72
    t_span = np.linspace(-math.pi, math.pi, n_band, endpoint=False)
    hw_b = 0.5 * APRON_BAND_H
    z_t = (skirt_top - APRON_BAND_WAIST_DROP) if is_waist else (skirt_top - APRON_LOW_TIE_DROP)
    z_band = np.full(n_band, z_t)
    r_bot = np.zeros(n_band)
    r_top = np.zeros(n_band)
    for k, t_a in enumerate(t_span):
        r_sk_hi = _sample_hm(zs, ts, R, z_t + hw_b, float(t_a))
        r_sk_md = _sample_hm(zs, ts, R, z_t, float(t_a))
        r_sk_lo = _sample_hm(zs, ts, R, z_t - hw_b, float(t_a))
        r_top_base = r_sk_hi + APRON_BAND_EASE
        r_bot_base = max(r_sk_lo, r_sk_md) + APRON_BAND_EASE
        rb_top = _bod_r(float(t_a), z_t + 0.65 * hw_b)
        rb_bot = _bod_r(float(t_a), z_t - 0.20 * hw_b)
        r_top[k] = (rb_top + APRON_BAND_DRESS_CLEAR) if rb_top > 0.0 else r_top_base
        r_bot[k] = max(r_bot_base, rb_bot + APRON_BAND_DRESS_CLEAR) if rb_bot > 0.0 else r_bot_base

    for _ in range(APRON_BAND_SMOOTH):
        r_top = np.maximum(r_top, 0.5 * r_top + 0.25 * (np.roll(r_top, 1) + np.roll(r_top, -1)))
        r_bot = np.maximum(r_bot, 0.5 * r_bot + 0.25 * (np.roll(r_bot, 1) + np.roll(r_bot, -1)))

    V_t, F_t, N_t = [], [], []
    for k, t_a in enumerate(t_span):
        d = np.array((math.sin(float(t_a)), -math.cos(float(t_a)), 0.0))
        xy_ax = np.array((ax[0], ax[1], z_band[k]))
        for dz, rr in ((-hw_b, r_bot[k] - 0.0004), (hw_b, r_top[k] - 0.0004),
                       (hw_b, r_top[k] + APRON_BAND_THICK), (-hw_b, r_bot[k] + APRON_BAND_THICK)):
            V_t.append(xy_ax + np.array((0.0, 0.0, dz)) + d * rr)
            N_t.append(d)
    for k in range(n_band):
        a0, b1 = 4 * k, 4 * ((k + 1) % n_band)
        for q in ((a0 + 2, a0 + 3, b1 + 3, b1 + 2), (a0 + 1, a0 + 2, b1 + 2, b1 + 1), (a0, a0 + 3, b1 + 3, b1)):
            F_t.append((q, LINEN_CREAM))
    V_t = np.array(V_t)
    F_t = gr_outward(F_t, V_t, np.array(N_t))
    band0 = len(car.V)
    car.put(V_t, F_t, np.tile(Wh, (len(V_t), 1)))
    car.part_ranges.append((band0, len(car.V), "apron_band"))

    # Back center knot + 2 folded bow loops + 2 hanging ribbon tails
    z_tie = float(z_band[0])
    r_bk = max(_sample_hm(zs, ts, R, z_tie, math.pi), float(r_top[0]), float(r_bot[0])) + APRON_BOW_OFF
    p_knot = np.array((ax[0], ax[1] + r_bk, z_tie))
    bow0 = len(car.V)
    knot_v, knot_f = stack([(-0.006, rrect(0.014, 0.011, 0.003, 3)),
                            (0.0, rrect(0.017, 0.013, 0.0035, 3)),
                            (0.006, rrect(0.014, 0.011, 0.003, 3))], LINEN_CREAM)
    solid(car, (knot_v + p_knot, knot_f), Wh, p_knot)

    for s in (-1.0, 1.0):
        # Bow loop extending sideways & snug against back
        loop_pts = []
        for a in np.linspace(0.0, 2.0 * math.pi, 16, endpoint=False):
            lx = s * (0.018 + 0.016 * math.cos(float(a)))
            lz = 0.009 * math.sin(float(a)) + 0.003 * (1.0 - math.cos(float(a)))
            ly = 0.004 * math.sin(float(a)) ** 2
            loop_pts.append(p_knot + np.array((lx, ly, lz)))
        lv, lf, lo = gr.tube(np.vstack([loop_pts, loop_pts[:1]]), 0.0036, 6, cap=False)
        car.put(lv, gr.face_out([(q, LINEN_CREAM) for q in lf], lv, lo), np.tile(Wh, (len(lv), 1)))

        # Hanging ribbon tail down back of skirt (libre on lower tail)
        nt_r = 10
        tail_v, tail_n, tail_fr = [], [], []
        for j in range(nt_r):
            v = j / (nt_r - 1)
            zt = z_tie - 0.006 - APRON_BOW_TAIL_LEN * v
            t_t = math.pi - s * (0.09 + 0.12 * v)
            rt = _sample_hm(zs, ts, R, zt, t_t) + APRON_BOW_OFF + 0.003 * v
            pt_c = np.array((ax[0] + rt * math.sin(t_t), ax[1] - rt * math.cos(t_t), zt))
            side_d = np.array((math.cos(t_t), math.sin(t_t), 0.0))
            d_n = np.array((math.sin(t_t), -math.cos(t_t), 0.0))
            tw = 0.010 + 0.004 * v
            for ew in (-0.5, 0.5):
                tail_v.append(pt_c + side_d * (ew * tw))
                tail_n.append(d_n)
                tail_fr.append(float(sst(0.15, 1.0, v)))
        tail_v = np.array(tail_v)
        tail_f = [((2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2), LINEN_CREAM) for j in range(nt_r - 1)]
        tail_f = gr_outward(tail_f, tail_v, np.array(tail_n))
        car.put(tail_v, tail_f, np.tile(Wh, (len(tail_v), 1)), free=tail_fr)

    car.part_ranges.append((bow0, len(car.V), "apron_bow"))


def _low_rise_belt(car, skin, C, yoke, skirt_top):
    """Brown leather waist belt with rectangular brass buckle at the top of the low-rise skirt."""
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    ax = np.array((0.0, -C.M["hipf"]))
    G_y, T_y = yoke.base[0], yoke.cl.T
    bvh_y = BVHTree.FromPolygons([tuple(p) for p in G_y], [tuple(t) for t in T_y])
    bvh_s = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    z_b = skirt_top - 0.002
    bw, bt = LOW_BELT["w"], LOW_BELT["t"]
    ts_b = np.linspace(-math.pi, math.pi, 96, endpoint=False)
    pts, nrms = [], []
    for t_a in ts_b:
        p, n = _trace_hull_point([bvh_y, bvh_s], ax, z_b, float(t_a))
        pts.append(p)
        nrms.append(n)
    pts, nrms = np.array(pts), np.array(nrms)
    V_b, F_b = [], []
    m_b = len(pts)
    for k in range(m_b):
        for dz, dr in ((-0.5 * bw, -0.0004), (0.5 * bw, -0.0004), (0.5 * bw, bt + 0.0040), (-0.5 * bw, bt + 0.0040)):
            V_b.append(pts[k] + np.array((0.0, 0.0, dz)) + nrms[k] * dr)
    V_b = np.array(V_b)
    for k in range(m_b):
        a0, b0 = 4 * k, 4 * ((k + 1) % m_b)
        for q in ((a0 + 2, a0 + 3, b0 + 3, b0 + 2), (a0 + 1, a0 + 2, b0 + 2, b0 + 1), (a0, a0 + 3, b0 + 3, b0)):
            F_b.append((q, LEA))
    F_b = gr_outward(F_b, V_b, np.repeat(nrms, 4, axis=0))
    Wh = group_w(skin, Hips=1.0)
    lb0 = len(car.V)
    car.put(V_b, F_b, np.tile(Wh, (len(V_b), 1)))
    p0, n0 = _trace_hull_point([bvh_y, bvh_s], ax, z_b, 0.0)
    B0 = np.stack([unit(np.cross(np.array((0.0, 0.0, 1.0)), n0)), np.array((0.0, 0.0, 1.0)), n0], 1)
    bkw, bkh, bkf, bkd = LOW_BELT["buckle"]
    solid(car, at_frame(_buckle_solid(bkw, bkh, bkf, bkd, BRASS), B0, p0 + n0 * (bt + 0.0048)), Wh, p0)
    car.part_ranges.append((lb0, len(car.V), "low_belt"))


def legs(C, body, rig, skin, keys, cfg=None, chest_ob=None):
    cfg = variant_legs(0) if cfg is None else cfg
    rise = cfg["rise"]
    mat_cloth = ACCENT_SLOTS[cfg["accent"]]
    dz = RISE_DROP if rise == "low" else 0.0
    skirt_top = SKIRT_TOP - dz
    yoke_top = YOKE_LOW_TOP if dz else YOKE_TOP
    yoke_out = YOKE_LOW_OUT if dz else YOKE_OUT

    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)
    keep_bs = bf.BORDER_SMOOTH
    yoke = YokeLayer(skin, C.M, cl.cut_shorts(C, dict(top=yoke_top - M["crotch"], in_=YOKE_IN, out=yoke_out)),
                     0.0024, torso=True, split=False, trim=0, seams=(C.side,), mats=(mat_cloth, mat_cloth),
                     extra=lambda G: 0.0010 * np.exp(-((G[:, 2] - (0.945 - dz)) / 0.02) ** 2))
    bf.BORDER_SMOOTH = keep_bs
    yoke.wall_mat = mat_cloth
    yoke.part_tag = "yoke"
    yoke.shape(skin.P0, NP)

    hm = cj.hang_map(C, skin, skirt_top, 0.38, yoke)
    skirt_f, G_skirt = dress_skirt(C, skin, yoke, hm, skirt_top, cfg)

    # Measure hang_map over yoke + skirt so the apron never dips inside the skirt
    class _SkirtProxy:
        def __init__(self, G_grid):
            nu_, nv_ = G_grid.shape[:2]
            V_p = G_grid.reshape(-1, 3)
            T_p = np.array([[i * nv_ + j, (i + 1) * nv_ + j, (i + 1) * nv_ + j + 1, i * nv_ + j + 1]
                            for i in range(nu_ - 1) for j in range(nv_ - 1)], int)
            tris_p = np.vstack([T_p[:, [0, 1, 2]], T_p[:, [0, 2, 3]]])
            self.base = (np.vstack([yoke.base[0], V_p]),)
            self.cl = type("CL", (), dict(T=np.vstack([yoke.cl.T, tris_p + len(yoke.base[0])])))()

    hm_apron = cj.hang_map(C, skin, skirt_top, 0.38, _SkirtProxy(G_skirt))
    decos = [skirt_f]
    apron_f = build_apron(C, skin, yoke, hm, hm_apron, skirt_top, cfg)
    if apron_f is not None:
        decos.append(apron_f)

    car = gr.Car(ghost, skin.warm < 0.6)
    car.colgante_ranges = []
    if rise == "low":
        _low_rise_belt(car, skin, C, yoke, skirt_top)
    _apron_ties_and_bow(car, skin, C, hm_apron, skirt_top, cfg, chest_ob=chest_ob)
    if car.V:
        decos.append(car.bind())

    return piece("legs", body, rig, skin, [yoke, ghost], decos, keys, cfg=cfg)


# ------------------------------------------------------------------ boots (knee-high brown leather, cream laces, cream folded cuff)

def _boot_laces_and_eyelets(car, skin, C, shaft):
    """Cream criss-cross front laces and brass eyelets down the front of both brown leather boots."""
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    G0, N0, T0 = shaft.base[0], shaft.base[1], shaft.cl.T
    bvh_sh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T0])
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    zs = np.linspace(BOOT_LACE_ZS[0], BOOT_LACE_ZS[1], BOOT_LACE_CROSSINGS + 1)

    for side in (1, -1):
        gi = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        W_l = np.zeros(len(skin.groups))
        W_l[gi] = 1.0

        def _hit_boot(dx_off, z_q):
            u = np.clip((z_q - F_[2]) / (K[2] - F_[2]), 0.0, 1.0)
            cx = side * lerp(F_[0], K[0], u) + dx_off
            cy = lerp(F_[1], K[1], u)
            hit = bvh_sh.ray_cast(Vector((cx, cy - 0.30, float(z_q))), Vector((0.0, 1.0, 0.0)), 0.45)
            if hit[0] is not None:
                p = np.array(hit[0])
                tri = T0[hit[2]]
                nrm = unit((N0[tri] * bf.bary_of(G0, tri, p)[:, None]).sum(0))
                return p, nrm
            loc, _, fi, _ = bvh_sh.find_nearest(Vector((cx, cy - 0.05, float(z_q))))
            p = np.array(loc)
            tri = T0[fi]
            nrm = unit((N0[tri] * bf.bary_of(G0, tri, p)[:, None]).sum(0))
            return p, nrm

        e0 = len(car.V)
        eyelets_p = []
        for z_e in zs:
            pl, nl = _hit_boot(-BOOT_LACE_HALF, float(z_e))
            pr, nr = _hit_boot(BOOT_LACE_HALF, float(z_e))
            eyelets_p.append((pl, nl, pr, nr))
            for p_e, n_e in ((pl, nl), (pr, nr)):
                ev, ef = stack([(-0.0003, ngon(BOOT_EYELET_R, 10)),
                                (0.0014, ngon(BOOT_EYELET_R * 0.72, 10))], BRASS)
                solid(car, at_frame((ev, ef), frame_at(n_e), p_e), W_l, p_e)
        car.part_ranges.append((e0, len(car.V), "boot_eyelets"))

        l0 = len(car.V)
        for k in range(BOOT_LACE_CROSSINGS):
            pl0, nl0, pr0, nr0 = eyelets_p[k]
            pl1, nl1, pr1, nr1 = eyelets_p[k + 1]
            for s_i, (pa, na, pb, nb) in enumerate(((pl0, nl0, pr1, nr1), (pr0, nr0, pl1, nl1))):
                off_l = 0.0011 + 0.0004 * s_i
                pts = []
                for u in np.linspace(0.0, 1.0, 8):
                    p_u = lerp(pa, pb, float(u))
                    n_u = unit(lerp(na, nb, float(u)))
                    p_surf, n_surf = _hit_boot(p_u[0] - side * lerp(F_[0], K[0], np.clip((p_u[2] - F_[2]) / (K[2] - F_[2]), 0.0, 1.0)), float(p_u[2]))
                    pts.append(p_surf + n_surf * off_l)
                lv, lf, lo = gr.tube(np.array(pts), BOOT_LACE_R, 6, cap=True)
                car.put(lv, gr.face_out([(q, LINEN_CREAM) for q in lf], lv, lo), np.tile(W_l, (len(lv), 1)))
        car.part_ranges.append((l0, len(car.V), "boot_laces"))


def feet(C, body, rig, skin, keys):
    """Knee-high brown leather boots with cream front laces, brass eyelets, and cream folded cuff."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.026),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0, 1))  # noqa: E731
    shaft = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["z0"], z1=BOOT["z1"])), 0.0054, NP, trim=0,
                     mats=(LEA, LEA_DARK),
                     seams=[lambda G: np.abs(G[:, 0]) - legx(G)],
                     extra=lambda G: 0.7 * fold(G) + 0.0018 * (1.0 - sst(0.150, 0.195, G[:, 2])))
    shaft.wall_mat = LEA
    shaft.part_tag = "boots"

    cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["cuff_lo"], z1=BOOT["cuff_hi"])),
                    0.0098, NP, sharp=False, trim=0.0048, mats=(CREAM_LEA, CREAM_LEA),
                    extra=lambda G: 0.0024 * (1.0 - sst(BOOT["cuff_lo"], BOOT["cuff_hi"], G[:, 2])))
    cuff.wall_mat = CREAM_LEA
    cuff.part_tag = "boot_cuff"

    car = gu.Carrier(ghost, skin.wleg > 0.5)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA, LEA_DARK, LEA_DARK, LEA_DARK
    gu.SOLE = dict(keep[4], heel=BOOT["heel"], back=BOOT["back"], arch=BOOT["arch"])
    gu.last_boot(car, skin, C)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep

    lace_car = gr.Car(ghost, skin.wleg > 0.5)
    _boot_laces_and_eyelets(lace_car, skin, C, shaft)

    return piece("feet", body, rig, skin, [shaft, cuff, ghost], [car.bind(), lace_car.bind()], keys)


# ------------------------------------------------------------------ seated drape (custodia pass 6 method)

def sit_drape(ob, body, rig, skin):
    """Key 'Sentada' on legs: skirt & apron laid smoothly onto seated thighs & knee arc."""
    me = ob.data
    ca = me.color_attributes.get(at.FREE_ATTR)
    free = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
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

    legs_t = skin.T[(skin.wleg[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_t])
    knee_z = 0.5 * (float(rig.pose.bones["LeftLowerLeg"].head[2]) + float(rig.pose.bones["RightLowerLeg"].head[2]))
    leg_verts = P[legs_t.ravel()]
    knee_band = np.abs(leg_verts[:, 2] - knee_z) < 0.055
    y_knee_front = float(np.percentile(leg_verts[knee_band, 1], 2)) if knee_band.any() else -0.35

    part_arr = np.zeros(len(V0), dtype=int)
    if "parte" in me.attributes:
        p_vals = np.zeros(len(V0), dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", p_vals)
        part_arr = np.round(p_vals).astype(int)

    is_apron = part_arr == PART_ID["apron"]
    is_skirt = (part_arr == PART_ID["skirt"]) | ((free > 0.02) & (~is_apron))

    def lap(x, y):
        hit = bvh.ray_cast(Vector((float(x), float(y), 1.5)), Vector((0.0, 0.0, -1.0)), 2.0)
        return float(hit[0].z) if hit[0] is not None else -9.0

    # 1. Skirt drape over thighs + knee arc bend for knee-length skirt
    V_new = V.copy()
    D = np.zeros(len(V))
    on_sk = is_skirt & (free > 0.02) & (V[:, 2] > P[legs_t.ravel(), 2].max() - 0.55) & (V0[:, 1] < 0.03)
    for i in np.where(on_sk)[0]:
        x, y, z = V[i]
        mid = lap(math.copysign(SIT_LAP["thigh_x"], x), y)
        if mid < -5.0:
            continue
        z1 = max(lap(x, y), mid - 0.018) if abs(x) < 0.13 else mid - 0.018 - min(1.1 * (abs(x) - 0.13), 0.06)
        h = z - z1 - 0.007
        D[i] = -0.82 * h if h > 0 else (-h * 0.97 if h > -0.10 and abs(x) < 0.15 else 0.0)
    E = np.array([e.vertices for e in me.edges])
    E_sk = E[(free[E] > 0).all(1) & is_skirt[E].all(1)]
    if len(E_sk):
        a, b = np.concatenate([E_sk[:, 0], E_sk[:, 1]]), np.concatenate([E_sk[:, 1], E_sk[:, 0]])
        deg = np.maximum(np.bincount(a, minlength=len(D)), 1)
        for _ in range(6):
            m = np.bincount(a, D[b], len(D)) / deg
            D = np.where(is_skirt & (free > 0.02), np.where(on_sk & (D != 0), 0.7 * D + 0.3 * m, 0.4 * D + 0.6 * m), D)
    V_new[:, 2] += D

    # 2. Apron drape: build lap height grid over thighs + draped skirt so apron clears skirt cleanly
    mov_ap = is_apron & (free > 0.02)
    fix_ap = is_apron & (free <= 0.02)
    if mov_ap.any() and fix_ap.any():
        me.calc_loop_triangles()
        sk_tris = np.array([lt.vertices[:] for lt in me.loop_triangles if is_skirt[lt.vertices].all()], int)
        col_pts = [tuple(p) for p in P]
        col_tris = [tuple(t) for t in legs_t]
        if len(sk_tris):
            b_sk = len(col_pts)
            col_pts += [tuple(p) for p in V_new]
            col_tris += [tuple(b_sk + int(k) for k in t) for t in sk_tris]
        bvh_lap = BVHTree.FromPolygons(col_pts, col_tris)

        def lap_sk(x, y):
            hit = bvh_lap.ray_cast(Vector((float(x), float(y), 1.5)), Vector((0.0, 0.0, -1.0)), 2.0)
            return float(hit[0].z) if hit[0] is not None else -9.0

        fix_ids = np.flatnonzero(fix_ap)
        y_start_max = float(V[fix_ids, 1].max()) + 0.01
        r_k = SIT_LAP["knee_r"]
        arc_k = 0.5 * math.pi * r_k
        y_hang = y_knee_front - SIT_LAP["knee_hang_clear"]
        y_fwd_lim = y_knee_front - SIT_LAP["knee_max_fwd"]
        knee_y = y_hang + r_k
        xs_g = np.linspace(-SIT_LAP["x_span"], SIT_LAP["x_span"], SIT_LAP["nx"])
        ys_g = np.linspace(y_start_max, knee_y, SIT_LAP["ny"])
        z_lap_g = np.full((len(xs_g), len(ys_g)), -9.0)
        for ix, xg in enumerate(xs_g):
            x_mid = math.copysign(SIT_LAP["thigh_x"], float(xg))
            for iy, yg in enumerate(ys_g):
                mid = lap_sk(x_mid, float(yg))
                zc = lap_sk(float(xg), float(yg))
                if mid > -5.0 or zc > -5.0:
                    z_lap_g[ix, iy] = mid - SIT_LAP["thigh_bridge"] if zc < -5.0 else (zc if mid < -5.0 else max(zc, mid - SIT_LAP["thigh_bridge"]))
        for ix in range(len(xs_g)):
            valid = z_lap_g[ix] > -5.0
            if valid.any():
                z_lap_g[ix] = np.interp(np.arange(len(ys_g)), np.flatnonzero(valid), z_lap_g[ix, valid])

        def _lap_grid(xq, yq):
            fx = np.clip((xq - xs_g[0]) / (xs_g[1] - xs_g[0]), 0.0, len(xs_g) - 1.001)
            fy = np.clip((yq - ys_g[0]) / (ys_g[1] - ys_g[0]), 0.0, len(ys_g) - 1.001)
            i0, j0 = int(fx), int(fy)
            wx, wy = fx - i0, fy - j0
            return float((z_lap_g[i0, j0] * (1 - wx) + z_lap_g[i0 + 1, j0] * wx) * (1 - wy)
                         + (z_lap_g[i0, j0 + 1] * (1 - wx) + z_lap_g[i0 + 1, j0 + 1] * wx) * wy)

        for i in np.flatnonzero(mov_ap):
            dx_f = np.abs(V0[fix_ids, 0] - V0[i, 0])
            close_ids = fix_ids[dx_f <= float(dx_f.min()) + 0.010]
            j_top = int(close_ids[np.argmin(V0[close_ids, 2])])
            p_start = V[j_top]
            s_i = max(0.0, float(V0[j_top, 2] - V0[i, 2]))
            x_i = float(V[i, 0])
            ys_m = np.linspace(float(p_start[1]), knee_y, SIT_LAP["ny"])
            zs_m = np.array([max(lerp(float(p_start[2]), _lap_grid(x_i, float(ym)) + SIT_LAP["min_clear"],
                                      float(sst(0.0, SIT_LAP["settle"], float(p_start[1] - ym)))),
                                 _lap_grid(x_i, float(ym)) + SIT_LAP["min_clear"]) for ym in ys_m])
            s_arc = np.concatenate([[0.0], np.cumsum(np.hypot(np.diff(ys_m), np.diff(zs_m)))])
            if s_i <= s_arc[-1]:
                y_t, z_t = float(np.interp(s_i, s_arc, ys_m)), float(np.interp(s_i, s_arc, zs_m))
            else:
                past = s_i - float(s_arc[-1])
                top_k = float(zs_m[-1])
                if past <= arc_k:
                    a = past / r_k
                    y_t, z_t = knee_y - r_k * math.sin(a), top_k - r_k * (1.0 - math.cos(a))
                else:
                    y_t, z_t = max(y_hang, y_fwd_lim), max((top_k - r_k) - (past - arc_k), 0.035)
            V_new[i] = (x_i, y_t, z_t)

    D_tot = V_new - V
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D_tot).max(1) > 1e-6)[:, None], gu.unpose(V_new, W, M), V0).ravel())
    k.value = 0.0


def sit_drape_chest(ob, body, rig, skin):
    """Key 'Sentada' on chest: swings left-hip herb satchel slightly outward to clear seated thigh."""
    me = ob.data
    colg = np.zeros(len(me.vertices))
    if "colgante" in me.attributes:
        me.attributes["colgante"].data.foreach_get("value", colg)
    mask_sat = np.abs(colg - 2.0) < 0.25
    if not mask_sat.any():
        return
    P = gu.posed(body, rig, gu.poses()["sentada"])
    M = gu.bone_mats(rig, [g.name for g in ob.vertex_groups])
    pg.reset_pose(rig)
    src = me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices
    V0 = np.array([v.co for v in src])
    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V = pose_v(V0, W, M)
    legs_t = skin.T[(skin.wleg[skin.T] > 0.45).all(1)]
    bvh_col = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_t])

    V_new = V.copy()
    hz = float(np.percentile(V[mask_sat, 2], 96))
    piv = V[mask_sat & (V[:, 2] >= hz - 0.015)].mean(0)
    k_sw = sst(0.0, 0.032, piv[2] - V[mask_sat, 2])
    rel = V[mask_sat] - piv
    chosen = 0.14
    for ang in np.linspace(0.14, 0.95, 10):
        th = -ang * k_sw
        cs, sn = np.cos(th), np.sin(th)
        cand = piv + np.column_stack([rel[:, 0] * cs + rel[:, 2] * sn, rel[:, 1], -rel[:, 0] * sn + rel[:, 2] * cs])
        if all((loc is None or d > 0.05 or float((Vector(pt) - loc) @ nn) >= SIT_LAP["hang_clear"])
               for pt in cand[k_sw > 0.35] for loc, nn, _, d in (bvh_col.find_nearest(Vector(pt)),)):
            chosen = ang
            break
    th = -chosen * k_sw
    cs, sn = np.cos(th), np.sin(th)
    V_new[mask_sat] = piv + np.column_stack([rel[:, 0] * cs + rel[:, 2] * sn, rel[:, 1], -rel[:, 0] * sn + rel[:, 2] * cs])
    D_tot = V_new - V
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D_tot).max(1) > 1e-6)[:, None], gu.unpose(V_new, W, M), V0).ravel())
    k.value = 0.0


def finalize_piece(s, ob, rig, skin, body, dense=False, sit=True):
    if not dense:
        own = np.zeros(len(ob.data.vertices))
        ob.data.attributes["propio"].data.foreach_get("value", own)
        ob.data.calc_loop_triangles()
        mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
        gr.LIGHT_CAP = 0.0010 if s == "legs" else (CHEST_LIGHT_CAP if s == "chest" else (ARMS_LIGHT_CAP if s == "arms" else 0.0018))
        gr.lighten(ob, rig, mine + TRIS[s])
    gr.drop_loose(ob)
    if s == "chest" and "_back_slit_strip" in ob:
        _strip_back_slit_faces(ob, float(bf.metrics(skin, rig)["hipf"]), int(ob["_back_slit_strip"]))
        del ob["_back_slit_strip"]
    gr.own_uv(ob)
    ob.data.set_sharp_from_angle(angle=math.radians(42))
    if sit and s == "legs":
        sit_drape(ob, body, rig, skin)
    elif sit and s == "chest":
        sit_drape_chest(ob, body, rig, skin)


# ------------------------------------------------------------------ checks, measure(), sheets, export & CLI

BODY = gu.BODY
VAR_BUST = None


def wear_hair(body, rig, style="media_melena"):
    return sm.Wig(body, rig, style)


def _pair_with_label(f_path, q_path, lbl_text, out_path):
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
    full = np.concatenate([la.reshape(lh_act, lw, 4), top], axis=0)
    h_tot, w_tot = full.shape[:2]
    img = bpy.data.images.new("_pair_tmp", w_tot, h_tot, alpha=False)
    img.pixels.foreach_set(full.ravel())
    img.filepath_raw, img.file_format = out_path, "PNG"
    img.save()
    bpy.data.images.remove(img)
    return out_path


def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, wig=None, bust_tag=None):
    """Render 8 combined seed looks into SHEET_DIR/civil_vestido_semillas[_b100].png."""
    import vestido_maga as vm
    bkey = bust_tag or VAR_BUST or "b35"
    suffix = ("_" + bkey) if (bust_tag or VAR_BUST) else ""
    tiles_dir = os.path.join(ap.OUT, "_tiles_civil_vestido_semillas" + suffix)
    os.makedirs(tiles_dir, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)
    own_scene = body is None or rig is None or obs is None
    if own_scene:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["civil_vestido_%s_f" % NAMES[s]] for s in SLOTS if "civil_vestido_%s_f" % NAMES[s] in bpy.data.objects]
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
    by = {o.name.split("_")[2]: o for o in obs}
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
        cfg_c, cfg_l = variant_chest(sd), variant_legs(sd)
        pg.reset_pose(rig)
        cl.set_keys([body], {})
        ch_ob = chest(C, body, rig, skin, keys, cfg_c)
        finalize_piece("chest", ch_ob, rig, skin, body, sit=False)
        lg_ob = legs(C, body, rig, skin, keys, cfg_l, chest_ob=ch_ob)
        finalize_piece("legs", lg_ob, rig, skin, body, sit=False)

        objs = [o for o in (gloves, boots, ch_ob, lg_ob) if o is not None]
        cl.set_keys([body] + objs, BODY[bkey])
        gu.poses()["abajo"](rig, 1.0)
        for o in wig.hair:
            o.hide_render = False
        f_path = os.path.join(tiles_dir, "s%d_f.png" % sd)
        q_path = os.path.join(tiles_dir, "s%d_34.png" % sd)
        pair_path = os.path.join(tiles_dir, "s%d_pair.png" % sd)
        ap.tile(rig, 0, "", f_path, 0.56 * H, 1.22 * H)
        ap.tile(rig, 30, "", q_path, 0.56 * H, 1.22 * H)
        pairs.append(_pair_with_label(f_path, q_path, label_es(sd, cfg_c, cfg_l), pair_path))

        for o in (ch_ob, lg_ob):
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
    out_path = os.path.join(SHEET_DIR, "civil_vestido_semillas%s.png" % suffix)
    pg.stitch(rows, out_path)
    print("semillas ->", out_path)
    return out_path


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
    by = {o.name.split("_")[2]: o for o in obs}

    def shot(name, pose, rz, pivot=0.56, ortho=1.22, keys="b35", only=None, hide=(), bare=False):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs and obs[0].data.shape_keys else {}
        cl.set_keys([body] + obs, k)
        body.hide_render = bool(bare)
        for o in wig.hair:
            o.hide_render = bool(bare) or "cabeza" in hide
        for n, o in by.items():
            o.hide_render = (only is not None and n not in only) or n in hide
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        for slot_n in ("pecho", "piernas"):
            if slot_n in by and by[slot_n].data.shape_keys and "Sentada" in by[slot_n].data.shape_keys.key_blocks:
                by[slot_n].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        path = os.path.join(TILES, name + ".png")
        ap.tile(rig, rz, "", path, pivot * H, ortho * H)

    for n, rz in (("frente", 0), ("34", 30), ("perfil", 90), ("espalda", 180), ("34izq", -35), ("34atras", 145)):
        shot(n, "abajo", rz)
    for n, pose, rz, pv, oz in (
        ("p_guardia", "guardia", 30, 0.56, 1.22),
        ("p_correr", "correr", -55, 0.56, 1.25),
        ("p_arriba", "arriba", 20, 0.60, 1.32),
        ("p_sentada", "sentada", 35, 0.46, 1.05),
    ):
        shot(n, pose, rz, pv, oz)

    base_tiles = [os.path.join(TILES, x + ".png") for x in ("frente", "34", "perfil", "espalda", "34izq", "34atras", "p_correr", "p_sentada")]
    if all(os.path.exists(p) for p in base_tiles):
        pg.stitch([base_tiles[:4], base_tiles[4:]], os.path.join(SHEET_DIR, "civil_vestido.png"))

    is_seed0 = all(o.get("semilla", 0) == 0 for o in obs if "semilla" in o)
    if (is_seed0 and not which) or any(w.startswith("det_") for w in (which or ())):
        prev_pct = sc.render.resolution_percentage
        sc.render.resolution_percentage = round(DETAIL_PX / TILE_BASE_PX * 100)
        try:
            for d_name, d_rz, d_pv, d_oz, _ in DETAIL_SPECS:
                shot(d_name, "abajo", d_rz, d_pv, d_oz, keys="b35")
        finally:
            sc.render.resolution_percentage = prev_pct
        det_tiles = [os.path.join(TILES, x[0] + ".png") for x in DETAIL_SPECS]
        if all(os.path.exists(p) for p in det_tiles):
            pg.stitch([det_tiles[:2], det_tiles[2:]], os.path.join(SHEET_DIR, "civil_vestido_detalle.png"))

    if not which or "semillas" in which:
        variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig, bust_tag=VAR_BUST)
    if not which and VAR_BUST is None:
        variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig, bust_tag="b100")

    wig.remove()
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    """Skin penetration, nipple cover, per-part PEN, and per-part GAP at b0 and b100."""
    P = gu.poses()
    print("MEDIDAS: vertices > 1.5 mm bajo piel (cantidad / peor mm); PEZON: vertices sin tela")
    nip = np.where((skin.warm < 0.3) & (np.abs(skin.P0[:, 0]) > 0.03) & (np.abs(skin.P0[:, 1]) < 9))[0]
    nip = nip[np.argsort(skin.P0[nip, 1])]
    tips = [next(i for i in nip if skin.P0[i, 0] * s > 0) for s in (1, -1)]
    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "guardia", "correr", "arriba", "sentada"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            for o in obs:
                if o.data.shape_keys and "Sentada" in o.data.shape_keys.key_blocks:
                    o.data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[2],) + cl.inside(body, skin, o)) for o in obs)
            ch_o = next((o for o in obs if "pecho" in o.name), None)
            if ch_o:
                dg = bpy.context.evaluated_depsgraph_get()
                e = body.evaluated_get(dg)
                B = np.array([v.co for v in e.to_mesh().vertices])
                e.to_mesh_clear()
                e = ch_o.evaluated_get(dg)
                me = e.to_mesh()
                bvh = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
                e.to_mesh_clear()
                N = bf.vnormals(B, skin.T)
                bad = tot = 0
                for s in tips:
                    for i in np.where(np.linalg.norm(skin.P0 - skin.P0[s], axis=1) < 0.026)[0]:
                        tot += 1
                        bad += bvh.ray_cast(Vector(B[i] + N[i] * 1e-4 - N[i] * 0.002), Vector(N[i]), 0.06)[0] is None
                line += "  PEZON sin tela %d de %d" % (bad, tot)
            print(line)
        sys.stdout.flush()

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
            slot_key = o.name.split("_")[2]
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
            V_c, T_c, _, P_c = dat["pecho"]
            bod_T = T_c[P_c[T_c].max(1) == PART_ID["bodice"]] if len(T_c) else np.zeros((0, 3), int)
            band_T = T_c[P_c[T_c].max(1) == PART_ID["bandolier"]] if len(T_c) else np.zeros((0, 3), int)
            pb_T = T_c[P_c[T_c].max(1) == PART_ID["pouch_belt"]] if len(T_c) else np.zeros((0, 3), int)
            bvh_bod_s = _merge_bvh([(V_c, bod_T)])
            bvh_band = BVHTree.FromPolygons([tuple(p) for p in V_c], [tuple(t) for t in band_T]) if len(band_T) else bvh_bod_s
            bvh_pb = BVHTree.FromPolygons([tuple(p) for p in V_c], [tuple(t) for t in pb_T]) if len(pb_T) else bvh_bod_s
            for pn in ("bodice_rim", "back_slit_rim", "back_laces", "back_eyelets", "ruffle",
                       "bandolier", "pouch_belt", "satchel", "satchel_sprig"):
                ref_bvh[pn] = ("pecho", bvh_bod_s)
            for pn in ("bandolier_buckle", "vials", "vial_loops"):
                ref_bvh[pn] = ("pecho", bvh_band)
            ref_bvh["pouches"] = ("pecho", bvh_pb)
            ref_bvh["sleeves"] = ("pecho", bvh_skin)

        if "guantes" in dat:
            V_a, T_a, _, P_a = dat["guantes"]
            wr_T = T_a[P_a[T_a].max(1) == PART_ID["wraps"]] if len(T_a) else np.zeros((0, 3), int)
            bvh_wr = _merge_bvh([(V_a, wr_T)])
            for pn in ("wrap_clasps_L", "wrap_clasps_R"):
                ref_bvh[pn] = ("guantes", bvh_wr)

        if "piernas" in dat:
            V_l, T_l, _, P_l = dat["piernas"]
            sk_T = T_l[P_l[T_l].max(1) == PART_ID["skirt"]] if len(T_l) else np.zeros((0, 3), int)
            bvh_sk = _merge_bvh([(V_l, sk_T)])
            for pn in ("apron", "apron_bow", "low_belt"):
                ref_bvh[pn] = ("piernas", bvh_sk)
            if "pecho" in dat:
                V_c, T_c, _, P_c = dat["pecho"]
                bod_T = T_c[P_c[T_c].max(1) == PART_ID["bodice"]] if len(T_c) else np.zeros((0, 3), int)
                ref_bvh["apron_band"] = ("piernas", _merge_bvh([(V_c, bod_T), (V_l, sk_T)]))
            else:
                ref_bvh["apron_band"] = ("piernas", bvh_sk)

        if "botas" in dat:
            V_f, T_f, M_f, P_f = dat["botas"]
            boot_T = T_f[P_f[T_f].max(1) == PART_ID["boots"]] if len(T_f) else np.zeros((0, 3), int)
            bvh_bt = _merge_bvh([(V_f, boot_T)])
            for pn in ("boot_cuff", "boot_laces", "boot_eyelets"):
                ref_bvh[pn] = ("botas", bvh_bt)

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
            print("  GAP %-22s max %6.2f mm  med %6.2f mm" % (pn, float(dists.max()), float(np.median(dists))))
        sys.stdout.flush()

    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras"))


def plain(name):
    return name.split(".", 1)[0]


def export_maps():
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
    ch_ob = chest(C, body, rig, skin, keys, cfg_c)
    built = {
        "chest": ch_ob,
        "arms": arms(C, body, rig, skin, keys),
        "legs": legs(C, body, rig, skin, keys, cfg_l, chest_ob=ch_ob),
        "feet": feet(C, body, rig, skin, keys),
    }
    for s in ("legs", "arms", "feet", "chest"):
        finalize_piece(s, built[s], rig, skin, body, dense=dense, sit=(s in ("legs", "chest")))
    return built


def export(built=None, seed=0):
    """Export civil_vestido_{pecho,piernas}_s<k>_f.fbx (k in SHEET_SEEDS), and at k==0 also wraps, boots & maps."""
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
        tmp = os.path.join(ap.OUT, "_tmp_export_civil_vestido_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp
    try:
        for s in slots:
            bpy.ops.wm.open_mainfile(filepath=src_blend)
            src_name = "civil_vestido_%s_f" % NAMES[s]
            name = "civil_vestido_%s_s%d_f" % (NAMES[s], k) if s in ("chest", "legs") else src_name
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
            mnames = [plain(m.name) for m in me.materials]
            assert len(set(mnames)) == len(mnames) and all(n.startswith("civil_vestido_") for n in mnames), mnames
            for m in bpy.data.materials:
                m.name = "vieja_" + m.name
            for i, n in enumerate(mnames):
                me.materials[i] = bpy.data.materials.new(n)
            if me.shape_keys:
                me.vertices.foreach_set("co", [c for kb in me.shape_keys.reference_key.data for c in kb.co])
                for kb in me.shape_keys.key_blocks:
                    kb.value = 0.0
            me.update()
            me.calc_loop_triangles()
            tris, nkeys = len(me.loop_triangles), (len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0)
            print("EXPORTADO %s: %d tris, %d verts, %d claves, %s, props=(%s, %s, %s)" % (
                name, tris, len(me.vertices), nkeys, mnames, ob.get("rareza"), ob.get("juego"), ob.get("material")))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            gc.export(rig, [ob], fbx)
            ap.verify(fbx, [name])
            o2 = bpy.data.objects[name]
            o2.data.calc_loop_triangles()
            assert len(o2.data.loop_triangles) == tris, (name, len(o2.data.loop_triangles), tris)
            assert (len(o2.data.shape_keys.key_blocks) - 1 if o2.data.shape_keys else 0) == nkeys, name
            assert o2.get("rareza") == RARITY and o2.get("juego") == SETNAME and o2.get("material") == MATERIAL_TAG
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
    self_check()

    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["civil_vestido_%s_f" % NAMES[s]] for s in SLOTS if "civil_vestido_%s_f" % NAMES[s] in bpy.data.objects]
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
    print("SEMILLA %d (chest %d/%d | legs %d/%d): %s" % (
        seed, cfg_c["seed"], seeds("chest"), cfg_l["seed"], seeds("legs"),
        label_es(seed, cfg_c, cfg_l)))
    only = [a for a in args if a in SLOTS] or SLOTS
    built = {}
    if "chest" in only:
        built["chest"] = chest(C, body, rig, skin, keys, cfg_c)
    if "arms" in only:
        built["arms"] = arms(C, body, rig, skin, keys)
    if "legs" in only:
        built["legs"] = legs(C, body, rig, skin, keys, cfg_l, chest_ob=built.get("chest"))
    if "feet" in only:
        built["feet"] = feet(C, body, rig, skin, keys)

    for s in ("legs", "arms", "feet", "chest"):
        if s in built:
            finalize_piece(s, built[s], rig, skin, body, dense=("denso" in args), sit=(s in ("legs", "chest")))
    obs = [built[s] for s in SLOTS if s in built and s in only]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO civil_vestido: %d triangulos" % tot)
    sys.stdout.flush()
    if set(only) == set(SLOTS) and seed == 0:
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if "medir" in args:
        gu.gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px, semillas=semillas)
    if "export" in args and set(only) == set(SLOTS):
        export(built, seed)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
