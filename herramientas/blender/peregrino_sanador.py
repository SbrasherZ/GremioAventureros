"""The woman's Uncommon healer cloth set "del Peregrino" (Pass 1: base + Custodia-reused axes),
with independent seed variants for chest (peregrino_pecho_f) and legs (peregrino_piernas_f),
and fixed gloves (peregrino_guantes_f) and boots (peregrino_botas_f).
Re-themed on custodia_sanador.py's machinery, tocado_custodia.py's capelet mould, and campana_sanador.py's pouch belt.

    python peregrino_sanador.py                                                                     (numpy self-check of seed tables & SHEET_SEEDS)
    python peregrino_sanador.py laminas                                                             (system Python with Pillow: gallery sheets from tiles)
    blender --background --factory-startup --python peregrino_sanador.py -- [seed=N] [nokeys] [denso] [medir] [nosheet] [foto=frente|det_... ...] [px=600] [semillas=0,...] [bustosem=b100]
    blender --background --factory-startup --python peregrino_sanador.py -- seed=N nosheet export   (once per sheet seed; k=0 also exports gloves, boots and maps)
    blender --background --factory-startup --python peregrino_sanador.py -- mapas                   (maps only)
    ... -- solohoja [foto=...] [px=600] [semillas=0,...] [bustosem=b100] | solomedir              (on the saved kit)

Four objects: peregrino_{pecho,guantes,piernas,botas}_f. What hangs (skirt, slit rims, hem band, lower stole,
bell/detached sleeves) carries `libre` for Unity Cloth. Out: salida/Armaduras/peregrino_f.blend,
tiles in salida/Armaduras/_tiles_peregrino/,
sheets in docs/galeria/personajes/sanador_peregrino/ (peregrino.png, peregrino_detalle.png, peregrino_semillas.png, peregrino_semillas_b100.png).
"""
import itertools
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_peregrino")
SHEET_DIR = os.path.join(GALLERY, "sanador_peregrino")
TILE_BASE_PX = 420
DETAIL_PX = 1200
DETAIL_SPECS = (
    ("det_muceta", 15, 0.755, 0.25, "muceta, botones y estola"),
    ("det_espalda", 165, 0.690, 0.26, "espalda abierta en rombo"),
    ("det_cintura", -40, 0.560, 0.28, "cinto, bolsa y estuche"),
    ("det_botas", 24, 0.250, 0.36, "cenefa de plata y botas"),
)


def sheets():
    """The gallery's overview and detail sheets out of the rendered tiles (under 1600 px)."""
    from PIL import Image, ImageDraw, ImageFont
    os.makedirs(SHEET_DIR, exist_ok=True)
    try:
        font = ImageFont.truetype("arial.ttf", 22)
    except OSError:
        font = ImageFont.load_default()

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

    board("peregrino.png",
          [[("frente", "Del Peregrino: frente"), ("34", "tres cuartos"), ("espalda", "espalda"), ("perfil", "perfil")],
           [("34izq", "tres cuartos izq."), ("34atras", "tres cuartos detrás"), ("p_guardia", "guardia"), ("p_sentada", "sentada")]],
          400, 660)
    board("peregrino_detalle.png",
          [[(DETAIL_SPECS[0][0], DETAIL_SPECS[0][4]), (DETAIL_SPECS[1][0], DETAIL_SPECS[1][4])],
           [(DETAIL_SPECS[2][0], DETAIL_SPECS[2][4]), (DETAIL_SPECS[3][0], DETAIL_SPECS[3][4])]],
          DETAIL_PX, DETAIL_PX)
    board("detalle.png",
          [[("c_muceta", "muceta y botones de plata"), ("c_espalda", "rombo abierto en espalda"), ("c_estola", "estola y Siete Lámparas")],
           [("c_cinto", "cinto de cuero y hebilla"), ("c_bolsa", "bolsa de medicina"), ("c_estuche", "estuche de pergamino")],
           [("c_cenefa", "cenefa de plata y tajo"), ("c_manga", "manga suelta y puño"), ("c_guante", "guante y muñeca")],
           [("c_libro", "devocionario con cadena"), ("c_incensario", "incensario de plata"), ("c_botas", "botas de cuero y banda")]],
          520, 520)
    t = dict(pecho="Pecho", guantes="Manos", piernas="Piernas", botas="Pies")
    board("ranuras.png", [[("r_%s_%s" % (n, v), t[n] + (", detrás" if v == "e" else "")) for n in t] for v in "fe"], 360, 440)
    board("busto_y_poses.png",
          [[("busto_b%d_%s" % (b, v), "busto %d" % b) for b in (0, 35, 70, 100)] for v in "fqp"]
          + [[("p_guardia", "guardia"), ("p_correr", "correr"), ("p_arriba", "brazos arriba"), ("p_sentada", "sentada")]],
          400, 400)


if ("laminas" in sys.argv or "hojas" in sys.argv) and "--" not in sys.argv:
    sheets()
    sys.exit(0)


# ------------------------------------------------------------------ named measurements & palette (metres, rad)

def _hex_srgb(h):
    """Hex '#rrggbb' -> sRGB [0..1] triple."""
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


RARITY, SETNAME = "PocoComun", "del Peregrino"
MATERIAL_TAG, WEIGHT_TAG = "Tela", "Ligera"
NAMES = dict(chest="pecho", arms="guantes", legs="piernas", feet="botas")
SLOTS = tuple(NAMES)

# Material slots (28 slots; unused materials pruned per finished FBX)
(LEA, EDGE, SILVER, LEA2, LINEN, SILK, SILVER_TRIM, GLASS, BOOK_LEA, PAPER, LEAF,
 DYED_SKY, DYED_DEEP_BLUE, DYED_WINE, DYED_TEAL,
 FACING_SKY, FACING_DEEP_BLUE, FACING_WINE, FACING_TEAL,
 HEM_SKY, HEM_DEEP_BLUE, HEM_WINE, HEM_TEAL,
 EM_STOLE, GLOVE_SILK, MOZ_BORDER, MOZ_EMBLEM, DRESS_BAND) = range(28)

TRIS = dict(chest=10800, arms=7200, legs=8800, feet=4800)   # triangle budget per slot after decimation

COLOUR_NAMES = ("sky", "deep_blue", "wine", "teal")
COLOUR_SRGB = dict(
    sky=_hex_srgb("#7fa6c9"),                   # base pilgrim sky-blue linen
    deep_blue=_hex_srgb("#3b5c87"),             # deep pilgrim blue linen
    wine=_hex_srgb("#7a2f3a"),                  # deep wine linen
    teal=_hex_srgb("#2f6f73"),                  # teal linen
)
DYED_SLOTS = dict(zip(COLOUR_NAMES, (DYED_SKY, DYED_DEEP_BLUE, DYED_WINE, DYED_TEAL)))
FACING_SLOTS = dict(zip(COLOUR_NAMES, (FACING_SKY, FACING_DEEP_BLUE, FACING_WINE, FACING_TEAL)))
HEM_SLOTS = dict(zip(COLOUR_NAMES, (HEM_SKY, HEM_DEEP_BLUE, HEM_WINE, HEM_TEAL)))

# Palette (sRGB): pp.pbr_mat converts sRGB->linear->sRGB once inside pp.unity_maps
PAL = dict(
    lea=_hex_srgb("#7a5233"),                   # brown leather for boots, belt, pouch, scroll case
    lea2=_hex_srgb("#5c3b22"),                  # medium-dark brown leather for boot cuff
    edge_lea=_hex_srgb("#3f2918"),              # dark brown leather for soles, welt, flaps, straps
    linen=(0.95, 0.95, 0.93),                   # white linen for mozzetta, stole, bell sleeves, cuffs, trims
    silk=(0.94, 0.93, 0.90),                    # white silk for linings
    silver=_hex_srgb("#c4cad4"),                # cool polished slightly worn silver metal (not chrome, not gold)
    silver_trim=_hex_srgb("#bcc3ce"),           # woven silver thread cloth trim / embroidery
    silver_thread=_hex_srgb("#8f98a6"),         # silver embroidery on white linen (darker than the metal so it reads against the cloth)
    silver_thread_dark=_hex_srgb("#656e7c"),    # its shaded outline
    glass=(0.86, 0.88, 0.92),                   # cool pale pearl glow inside silver censer
    book=(0.48, 0.18, 0.18),                    # crimson leather prayer book cover
    paper=(0.82, 0.76, 0.62),                   # cream parchment pages & scroll roll
    leaf=_hex_srgb("#5e7d4a"),                  # green medicinal herb sprig on pouch
)

# Texture config constants (Custodia LINEN_* preserved; brown leather from campana_sanador)
LINEN_REP = 9.0
LINEN_NOR = 1.1
LINEN_MIX = 0.28
LINEN_GRAIN = 2.4
LINEN_ROUGH = (0.55, 0.86)
LINEN_SHEEN = 0.32

GLOVE_SILK_REP = 14.0
GLOVE_SILK_NOR = 1.15
GLOVE_SILK_MIX = 0.32
GLOVE_SILK_GRAIN = 2.0
GLOVE_SILK_ROUGH = (0.54, 0.78)
GLOVE_SILK_SHEEN = 0.50
GLOVE_SILK_SPECULAR = 0.25
GLOVE_SILK_COAT = 0.0

BROWN_LEA_REP = 3.5
BROWN_LEA_NOR = 1.1
BROWN_LEA_MIX = 0.55
BROWN_LEA_GRAIN = 3.2
BROWN_LEA_ROUGH = (0.45, 0.78)

SILVER_MIX = 0.35
SILVER_NOR = 1.1
SILVER_GRAIN = 3.0
SILVER_ROUGH = (0.24, 0.48)                     # slightly worn polished silver (not chrome mirror)
SILVER_EMIT = 0.06

# Bodice & closed round neckline (1.70 m female VRoid body; bust peak at z=1.244, x=+-0.066)
BUST_DY_MAX = 0.095                             # m: nipple forward travel from basis to Bust_Max
NECK_FRONT_DROP = 0.022                         # m below Neck head at front center (closed round neck)
NECK_BACK_DROP = 0.012                          # m below Neck head at back center
NECK_ROUND_RX = 0.072                           # m: lateral width of round neck scoop
BODICE_BOT = 0.942                              # m: bodice bottom tucked inside waist belt & skirt
BODICE_EASE = 0.0054                            # m: linen ease over torso skin (>= 4 mm after decimation)
BODICE_MIN_CLEAR = 0.0054                       # m: minimum vertex/triangle clearance over skin across all bust keys
BODICE_ARM_W = 0.66                             # arm weight limit closing the bodice at the side bust/armpit
BODICE_BRIDGE_V = 0.072                         # m: under-bust bridge vertical closing so fabric hangs across crease
BODICE_CREASE_ZONE = (1.10, 1.21, 0.135)        # m (z_lo, z_hi, x_max) for under-bust crease bridge enforcement
BODICE_CREASE_FADE_Z = 0.025                    # m: smooth vertical blend at crease bridge boundaries
BODICE_CREASE_MIN = (0.0054, 0.0085)            # m: minimum under-bust crease clearance (b0 -> b100)
BODICE_CREASE_MAX = (0.0068, 0.0098)            # m: maximum under-bust crease clearance (4-10 mm target, more with bust)
BODICE_CREASE_CENTER_X = 0.042                  # m: keep center cleavage bridge un-clamped inside |x|
BODICE_BUST_SMOOTH = 8                          # Laplacian rounds flattening the nipple cone on front cups
BODICE_BUST_OUTWARD = 28                        # outward-only rounds bridging cups across the nipple halo
BODICE_BUST_ZONE = (1.10, 1.33, 0.148)          # m (z_min, z_max, x_max) for smoothed cup zone
CHEST_LIGHT_CAP = 0.0012                        # m: tighter chest decimation chord limit to preserve bust clearance
BODICE_WALL_CLEAR = 0.0002                      # m: minimum bodice boundary wall clearance over skin
YOKE_MIN_CLEAR = 0.0022                         # m: minimum yoke clearance over skin across all shapes
BODICE_WAIST_FADE = 0.014                       # m: fold fade above waist belt top
BODICE_CHEST_EASE = 0.0010                      # m: upper chest ease above bust
BODICE_FOLD_W = 0.0105                          # m: half-width of horizontal under-bust drag folds (wider valleys)
BODICE_FOLD_POWER = 1.0                         # smooth longitudinal taper exponent along each cloth fold
BODICE_FOLD_SMOOTH_ROUNDS = 2                   # neighbor smoothing passes on fold offset
BODICE_DRAG_FOLDS = (
    (1.198, 0.098, 0.0022),
    (1.174, 0.104, 0.0020),
    (1.150, 0.100, 0.0017),
)                                               # (z_m, x_half_m, depth_m): 3 wide soft under-bust drag folds (>= 19 cm)
BODICE_TENSION_FOLDS = (
    ((0.078, 1.256), (0.138, 1.280), 0.0095, 0.0014),
)                                               # ((x0, z0), (x1, z1), width_m, depth_m): 1 wide bust-to-armpit tension fold/side
BODICE_COMP_FOLDS = (
    (0.018, 0.112, 0.0110, 0.0012),
)                                               # (d_above_belt_m, x_half_m, width_m, depth_m): 1 wide soft roll above belt

# Neckline & armhole piping
NECK_PIPING_W = 0.0052                          # m: rolled piping width on round neckline & armholes
NECK_PIPING_T = 0.0025                          # m: rolled piping thickness (>= 2.5 mm visible edge)
BODICE_RIM_STEP = 0.0032                        # m: uniform arc-length sample spacing along neckline/armhole rim
BODICE_RIM_SMOOTH = 6                           # light Taubin passes
BODICE_RIM_PLACE_SMOOTH = 4                     # light Taubin passes in BodiceEdging.place
BODICE_RIM_NRM_SMOOTH = 4                       # normal smoothing passes in BodiceEdging.place
BODICE_RIM_INSET = 0.0012                       # m: inner overhang of rolled piping into opening
BODICE_RIM_IN_SINK = -0.0020                    # m: inner lip depth tucked inside opening wall
BODICE_RIM_OUT_SINK = -0.0008                   # m: outer lip depth tucked into bodice cloth
BODICE_HOLE_WALL_DEPTH = 0.0012                 # m: inner hem wall depth at diamond/neck cut
BODICE_DESPIKE_DOT = 0.25                       # normal dot floor flagging severely creased interior faces
BODICE_DESPIKE_ROUNDS = 4                       # relaxation passes for isolated spike/folded faces
BODICE_DESPIKE_SPIKE_MM = 0.0015                # m: only pull inward if an isolated spike protrudes past neighbors

# Analytic open diamond in the back (between shoulder blades and waist belt)
DIAMOND = dict(z0=1.050, z1=1.266, half_w=0.056, pad=0.030, band=0.018, exp=0.96)
DIAMOND_SDF_N = 128                             # contour samples for smooth 2D Euclidean diamond SDF
DIAMOND_CUT_SNAP = 0.05                         # edge snap threshold for bf.slice_iso on back diamond
DIAMOND_INNER_DROP_EPS = 0.0002                 # m: drop any residual bodice face whose centroid lies inside diamond
DIAMOND_WALL_DROP_MARGIN = 0.0015               # m: drop border wall faces inside/on diamond rim
DIAMOND_SKIN_BAND = 0.030                       # m: band around diamond contour where no skin may cross bodice
DIAMOND_SKIN_FALLOFF = 0.025                    # m: smooth falloff band outside DIAMOND_SKIN_BAND
DIAMOND_SKIN_PASSES = 3                         # clearance enforcement passes on final vertices
DIAMOND_SKIN_SMOOTH = 4                         # neighbor smoothing passes on falloff push
DIAMOND_SKIN_RAY_BACK = 0.012                   # m: ray start offset inside skin sample
DIAMOND_SKIN_RAY_LEN = 0.045                    # m: ray length from skin sample onto back bodice
DIAMOND_SKIN_NDOT_MIN = 0.25                    # min normal alignment for skin-to-bodice clearance hit
DIAMOND_SKIN_CHECK_POSES = ("T", "abajo", "guardia", "correr", "arriba", "sentada")
DIAMOND_FACING_SHADE = 0.78                     # darker shade of dyed linen for turned-in diamond facing
DIAMOND_FACING_DEPTH = 0.0046                   # m: turned-in facing depth under diamond rim (4-5 mm)
DIAMOND_FACING_THICK = 0.0008                   # m: folded facing hem thickness
DIAMOND_FACING_INSET = 0.0004                   # m: facing tuck inside inner rim edge
DIAMOND_FACING_TUCK = 0.0006                    # m: inward curl of facing bottom lip under bodice
DIAMOND_FACING_SKIN_CLEAR = 0.0006              # m: min clearance of diamond facing over back skin
DIAMOND_RIM_W = 0.0060                          # m: width of rolled rim ribbon centred on analytic diamond contour
DIAMOND_RIM_T = 0.0025                          # m: proud height of rolled rim ribbon (2.5 mm)
DIAMOND_RIM_STEP = 0.0018                       # m: even arc-length sampling step along analytic diamond
DIAMOND_RIM_DENSE_N = 180                       # dense half-contour samples before arc-length resampling
DIAMOND_RIM_IN_SINK = -0.0014                   # m: inner half tucked into diamond opening
DIAMOND_RIM_OUT_SINK = -0.0006                  # m: outer half tucked into bodice surface
DIAMOND_RIM_POS_SMOOTH = 6                      # Taubin passes along diamond rim (apexes pinned)
DIAMOND_RIM_BIN_SMOOTH = 4                      # binormal smoothing passes along diamond rim
DIAMOND_RIM_NRM_SMOOTH = 4                      # normal smoothing passes along diamond rim loop
DIAMOND_RIM_APEX_IN_MAX = 0.0022                # m: max inward lip drop at sharp top/bottom diamond apexes
DIAMOND_RIM_TAPER_END = 0.24                    # vertical fraction from top/bottom apex where inner rim tapers

# Short white round mozzetta (built with capelet mould from arms_down dressed hull)
MOZZETTA_NU = 64                                # angular columns around 360-deg mozzetta
MOZZETTA_NV = 18                                # radial rows from neck collar to bottom hem
MOZZETTA_AXIS_Y = 0.045                         # world Y neck axis for radial capelet columns
MOZZETTA_COLLAR_Z_BACK = 1.404                  # m: back/side collar height around Neck head
MOZZETTA_COLLAR_FRONT_DROP = 0.016              # m: gentle front collar dip at throat
MOZZETTA_NECK_EASE = 0.0042                     # m: collar ease over neck skin/bodice
MOZZETTA_FRONT_Z = 1.292                        # m: front hem just above bust line
MOZZETTA_SIDE_Z = 1.306                         # m: side hem over upper shoulder cap (bare upper arm below)
MOZZETTA_BACK_Z = 1.282                         # m: back hem above back diamond top (1.266 m), room for the badge
MOZZETTA_CLEAR = 0.0068                         # m: clearance over dressed body/bodice/stole
MOZZETTA_SH_CLEAR = 0.0068                      # m: clearance over shoulder upper hull
MOZZETTA_SH_MAX_R = 0.168                       # m: radial cap over shoulders in arms_down
MOZZETTA_FRONT_MAX_R = 0.155                    # m: radial scan limit front/back
MOZZETTA_SH_DROP_MAX = 0.12                     # m: max vertical drop below collar base for shoulder scan
MOZZETTA_COL_STEP_R = 0.004                     # m: radial step in upper_hull scan
MOZZETTA_COL_STEP_Z = 0.005                     # m: vertical step in cape_panel descent
MOZZETTA_NAPE_HANG = 0.28                       # m/m: gentle slope from collar to shoulder base
MOZZETTA_HANG_SLOPE = 0.08                      # m/m: gentle drape slope in Stage 3 fall
MOZZETTA_RAY_START = 0.48                       # m: inward horizontal ray start radius
MOZZETTA_HORIZ_MARGIN = 0.032                   # m: horizontal hit acceptance band in Stage 3
MOZZETTA_THICK = 0.0026                         # m: rolled mozzetta shell thickness (>= 2.5 mm)
MOZZETTA_ROLL_STEPS = 4                         # semicircular rolled edge segments at neck & hem
MOZZETTA_FOLD_WAVES = 4                         # soft radial linen folds around mozzetta (2 to 4, growing to the hem)
MOZZETTA_FOLD_AMP = 0.0058                      # m: soft fold crest depth at the hem
MOZZETTA_HEM_WAVE = 0.0032                      # m: gentle hem wave following folds
MOZZETTA_OUT_ROUNDS = 3                         # cape_out + smooth passes
MOZZETTA_ARM_W_MAX = 0.42                       # max UpperArm weight on outer shoulder cap
MOZZETTA_WEIGHT_SMOOTH = 20                     # smoothing rounds on mozzetta bone weights
MOZZETTA_BUTTONS = 5                            # 5 small silver buttons closing front center
MOZZETTA_BTN_PAD = (0.016, 0.036)               # m: button row margin below the neck band and above the hem border
MOZZETTA_BTN_R = 0.0050                         # m: button radius (10 mm diameter)
MOZZETTA_BTN_H = 0.0024                         # m: button dome height
MOZZETTA_BTN_SINK = -0.0004                     # m: button base tucked into mozzetta front (gap < 1.5 mm)
MOZZETTA_PLACKET_LIFT = 0.0012                  # m: subtle center-front overlap ridge under buttons
MOZZETTA_BAND_H = 0.014                         # m: height of the narrow standing band round the neck
MOZZETTA_BAND_ROWS = 2                          # grid rows stacked above the collar line for that band
MOZZETTA_SMOOTH_ROUNDS = 12                     # azimuth smoothing passes over every row, neck and hem edges included
MOZZETTA_PUSH_SMOOTH = 3                        # azimuth/radial passes spreading each clearance push over its neighbours
MOZZETTA_ROLL_LINING = 2                        # hem roll faces (of 4) turned to the lining colour
MOZZETTA_TRIM_T = 0.0011                        # m: flat silver embroidery (border, badge) thickness
MOZZETTA_TRIM_SINK = -0.0003                    # m: its base tucked into the cloth (gap < 1.5 mm)
MOZZETTA_BORDER_H = 0.020                       # m: wide silver embroidered border along the hem
MOZZETTA_BORDER_OFF = 0.004                     # m above the hem edge where the border starts (the roll shows)
MOZZETTA_BORDER_CANVAS = (0.60, 0.020)          # m (W, H) of the border canvas: leaf-and-flame pattern, period 0.03 m
MOZZETTA_BORDER_PERIOD = 0.030                  # m: pattern repeat of the border
MOZZETTA_BADGE_R = 0.050                        # m: Seven Lamps badge radius on the back (10 cm)
MOZZETTA_BADGE_N = 25                           # badge grid nodes per side
MOZZETTA_BADGE_GAP = 0.008                      # m: badge top below the neck band and above the border
MOZZETTA_BADGE_CANVAS = 0.104                   # m: square badge canvas side
MOZZETTA_PLACKET_W = 0.010                      # m: half-width of center-front placket blend
MOZZETTA_KEY_CLEAR = 0.0030                     # m: min clearance of mozzetta over bodice+stole across bust keys

# Hair drape over mozzetta on rendered sheets
HAIR_MOZZETTA_Z_MAX = 1.430                     # m: hair below this height drapes outside mozzetta/bodice
HAIR_MOZZETTA_CLEAR = 0.0045                    # m: clearance of hair outside mozzetta/bodice surface
HAIR_MOZZETTA_SMOOTH = 4                        # smoothing rounds along hair edges after pushing outside mozzetta

# White stole hanging from neck under mozzetta to mid-thigh with Seven Lamps emblem in silver at each end
STOLE_X = 0.068                                 # m: centre x of each stole band (inner edge clear of the dress front band)
STOLE_W = 0.065                                 # m: width of stole band (6 to 7 cm)
STOLE_NU = 7                                    # columns across the band
STOLE_BOT_Z = 0.740                             # m: straight-cut bottom edge of the hanging stole (mid-thigh)
STOLE_THICK = 0.0026                            # m: stole thickness (>= 2.5 mm visible silver edge)
STOLE_ROWS = 68                                 # rows from the neck to the bottom edge
STOLE_EASE_TOP = 0.0042                         # m: stole clearance over bodice/skin above the belt
STOLE_SKIRT_GAP = 0.0040                        # m: stole over the skirt's fold crests below the belt
STOLE_BELT_GAP = 0.0025                         # m: stole over the belt where it crosses it
STOLE_TOP_DROP = 0.018                          # m: the stole starts this far under the neck bone head (hidden by the mozzetta)
STOLE_SMOOTH = 4                                # row smoothing passes on the bridged front line
STOLE_POSED_Z0 = 1.15                           # m: stole above this height is handed to the mozzetta as posed geometry
STOLE_CLOSE = 0.04                              # m per m the sheet may close in under the bust apex (bridges, never follows the under-bust)
STOLE_HULL_REACH = 0.60                         # m: rays for the front depth start this far in front
STOLE_CANVAS = (STOLE_W, 0.740)                 # m (W, H) of the 2K white stole canvas with silver edge, lamp emblem and hem lines
STOLE_EMBLEM_CY = 0.062                         # m above the bottom edge: Seven Lamps emblem centre
STOLE_EMBLEM_SIZE = 0.040                       # m: emblem width (lamp with seven small flames in an arc)
STOLE_FRINGE_LEN = 0.014                        # m: short silver fringe below the straight cut
STOLE_FRINGE_N = 13                             # strands per stole end
STOLE_FRINGE_W = 0.0030                         # m: strand width
STOLE_FRINGE_SINK = 0.0006                      # m: strand top tucked behind the cut edge

# Dress front band: vertical silver leaves on white linen, neck to hem like a habit's front panel, under the stole and the belt
DRESS_BAND_W = 0.050                            # m: band width
DRESS_BAND_CANVAS = (DRESS_BAND_W, 0.800)       # m (W, H) of its 2K canvas (H = 16 pattern periods)
DRESS_BAND_PERIOD = 0.050                       # m: leaf pair repeat along the band
DRESS_BAND_T = 0.0011                           # m: flat band thickness
DRESS_BAND_COLS = 7                             # columns across the band on the bodice and on the skirt
DRESS_BAND_STEP = 0.0050                        # m: rows along the bodice band
DRESS_BAND_NECK_DROP = 0.0045                   # m: the band starts this far under the neck piping
DRESS_BAND_Z0 = 0.58                            # m: height of the canvas bottom edge (the canvas runs up from here)

# Sleeves (detached base, none with silver armlets, or white bell sleeves with silver edge trim only)
SLEEVE_DETACHED_T = 0.44                        # fraction UpperArm->LowerArm where detached sleeve begins
SLEEVE_START = 0.022                            # m past UpperArm head for bell sleeve
SLEEVE_FLARE_START = 0.015                      # m past LowerArm head where bell flare starts
SLEEVE_END_IN = 0.020                           # m short of Hand head at wrist
SLEEVE_BAND_LEN = 0.020                         # m: band width at top of detached sleeve (polished silver, then white turn with thread)
SLEEVE_BAND_METAL = 0.010                       # m: polished silver metal part of that top band
SLEEVE_BAND_LIFT = 0.0014                       # m: subtle raised ridge on top band
SLEEVE_CUFF_LEN = 0.040                         # m: white turned cuff height at wrist (4 cm)
SLEEVE_THREAD_OFF = 0.0030                      # m: silver thread line below the cuff top edge and below the sleeve-top metal band
SLEEVE_THREAD_W = 0.0016                        # m: width of that flat silver thread line
SLEEVE_BELL_EDGE_LEN = 0.016                    # m: white turned edge with silver thread at the bell wrist
SLEEVE_DETACHED_BELL = (0.004, 0.010)           # m: gentle fitted wrist ease for detached sleeves
SLEEVE_BELL = (0.014, 0.052)                    # m: extra bell flare at wrist (inner floor, outer bonus)
SLEEVE_THICK = (0.0028, 0.0032)                 # m: wall thickness (>= 2.5 mm)
SLEEVE_TOP_TUCK = 0.0046                        # m: top sleeve edge clearance so inner shell clears arm skin
SLEEVE_CUFF_LIFT = 0.0022                       # m: raised step of cuff over sleeve cloth
SLEEVE_WRIST_ROLL = 0.0012                      # m: rolled lip added right at open wrist hem
SLEEVE_WRIST_ROLL_W = 0.010                     # m: longitudinal span of wrist rolled lip
SLEEVE_BELL_FOLDS = 4                           # soft vertical folds around bell sleeve
SLEEVE_BELL_FOLD = 0.0060                       # m: bell vertical fold depth
SLEEVE_BELL_TWIST = 0.90                        # rad: slight longitudinal twist along bell
SLEEVE_BELL_PHASE = 0.40                        # rad: radial phase offset for bell folds
SLEEVE_BELL_OUTER_MIN = 0.35                    # inner-arm share of bell fold depth
SLEEVE_BELL_FOLD_POW = 1.25                     # crest shaping exponent for bell folds
SLEEVE_N, SLEEVE_ROWS = 36, 26                  # radial & longitudinal resolution
ARMLET_T = 0.36                                 # fraction UpperArm->LowerArm for silver armlets (sleeves=none)
ARMLET_HALF_W = 0.010                           # m: half-width of silver armlet band
ARMLET_THICK = 0.0026                           # m: radial thickness of silver armlet

# Brown leather waist belt & carry accessories (pouch+scroll / silver censer / prayer book)
BELT = dict(z=0.995, w=0.028, t=0.0038, ease=0.0024, buckle=(0.036, 0.032, 0.0045, 0.0040))
BELT_HIP_SKIN_X = 0.135                         # m: |x| torso mask for belt skin BVH
POUCH_T = -1.10                                 # rad: right hip (-X) medicine pouch, behind the slit
POUCH_TOP_Z = 0.960                             # m: top of medicine pouch just below belt
POUCH_SIZE = (0.068, 0.078, 0.028)              # m (w, h, depth) of medicine pouch
POUCH_BEND_R = 0.19                             # m: the pouch is bent round the hip with this radius so its whole back lies on the skirt
POUCH_STRAP_W = 0.011                           # m: hanging leather belt loop width
POUCH_SPRIG_LEN = 0.036                         # m: medicinal herb sprig sticking out of pouch
SCROLL_T = 1.10                                 # rad: left hip (+X) scroll case, behind the slit
SCROLL_TOP_Z = 0.964                            # m: top of scroll case below belt
SCROLL_L = 0.165                                # m: cylindrical leather scroll case length
SCROLL_R = 0.017                                # m: cylindrical leather scroll case radius
SCROLL_TILT = 0.12                              # rad: diagonal lean of the scroll case in the tangent plane (top forward, foot back)
SCROLL_STRAP_W = 0.011                          # m: hanging leather strap width
SCROLL_STRAP_AT = 0.024                         # m below the case top where the straps loop round its silver band
HANG_BOOK_T = -1.25                             # rad: right hip (-X) prayer book
HANG_BOOK_TOP_Z = 0.946                         # m: top of hanging prayer book below belt
HANG_BOOK_BOT_Z = 0.822                         # m: bottom reference height of prayer book
HANG_CENSER_T = 1.25                            # rad: left hip (+X) silver censer
HANG_CENSER_TOP_Z = 0.916                       # m: top ring of hanging silver censer
HANG_CENSER_BOT_Z = 0.824                       # m: bottom reference height of silver censer
HANG_ATTACH_CLEAR = 0.0004                      # m: top attachment stud offset on belt (< 3 mm)
HANG_CHAIN_TOP_OFF = 0.0012                     # m: top chain link offset on belt (< 3 mm)
BOOK_SIZE = (0.088, 0.116, 0.026)               # m (w, h, t) of prayer book
BOOK_RING_R = 0.0042                            # m: silver top suspension ring radius on prayer book
BOOK_CHAIN_SCALE = 0.62                         # scale of short silver chain links
CENSER_H, CENSER_R = 0.072, 0.018               # m: silver censer height and radius
CENSER_RING_UP = 0.0115                         # m above the censer origin where its short chain hooks on

# Waist cord: white-and-silver twisted cord knotted over the belt at the left front, two tails with a tassel each
CORD_X = 0.108                                  # m: knot centre across the front (the blue between the left stole's edge and the side slit: white on blue reads)
CORD_R = 0.0040                                 # m: cord radius (8 mm thick)
CORD_SIDES = 6                                  # sides of the cord tube (half white, half silver: a spiral)
CORD_STEP = 0.010                               # m: station spacing along a tail
CORD_START_DROP = 0.006                         # m under the belt middle where the tails leave the knot
CORD_TAILS = ((0.106, 0.800), (0.117, 0.762))   # (x across the front, z of the tassel head): the tassels end at mid-thigh
CORD_KNOT = (0.026, 0.020, 0.015)               # m (along the belt, across, out) of the knot
CORD_KNOT_BANDS = (0.30, 0.62)                  # height fractions of the two silver bands round the knot
CORD_KNOT_BAND_H = 0.0030                       # m: silver band height
CORD_BEAD_Z = 0.86                              # m: height of the silver bead on the first tail
CORD_BEAD_R = 0.0058                            # m: silver bead radius
CORD_TASSEL_HEAD_R = 0.0070                     # m: tassel head radius
CORD_TASSEL_STRANDS = 7                         # flat strands in the tassel fringe
CORD_TASSEL_LEN = 0.032                         # m: fringe length under the head
CORD_TASSEL_SPREAD = 0.5                        # fringe opening toward its tips
CORD_TASSEL_STRAND_W = 0.0024                   # m: fringe strand width

# Gloves object: bare hands, it only carries the polished silver wrist bands (the glove surface is removed after the build)
GLOVE = dict(s0=0.780, ease=0.0024, band_s=0.95, band_w=0.014)
GLOVE_BAND_T = 0.0018                           # m: silver wrist band thickness

# Legs: A-line tunic skirt with soft folds, side slits up to hip, rolled slit rims, and silver embroidered hem band
SKIRT_TOP = 0.996                               # m: tucked cleanly inside waist belt (BELT_Z = 0.995)
PANTY_TOP = 0.964                               # m: top of body's painted briefs at front
PANTY_COVER = 0.006                             # m: low yoke top above painted briefs
YOKE_TOP = 1.028                                # m: yoke top tucked inside belt & skirt
YOKE_IN, YOKE_OUT = -0.016, 0.042
SKIRT_HEM_Z = dict(mid_thigh=0.620, short=0.700)    # m: mid-thigh 9 cm above the knee crease (knee bone 0.54) vs short 8 cm higher
SKIRT_SLIT_TOP_Z = 0.955                        # m: side slits up to the hip bone (3 cm below the belt)
SKIRT_SLIT_SHIFT = 0.62                         # rad: slits moved forward of the exact sides so they read in front and 3/4 views
SKIRT_SLIT_HALF_OPEN = 0.26                     # rad: half angular opening of each hip slit at hem (widens toward the hem)
SKIRT_SLIT_EXP = 0.72                           # arch shaping exponent from slit top down to hem
SKIRT_NU = dict(front=41, back=63)              # columns of the front and of the (wider) back panel
SKIRT_NV = dict(mid_thigh=18, short=16)         # vertical rows from belt to hem
SKIRT_EASE = (0.0024, 0.0080)                   # m: tucked under belt at top, clearing thighs below
SKIRT_FOLDS = 8                                 # wide soft A-line folds (not stiff pleats)
SKIRT_FOLD_AMP = 0.0085                         # m: soft wide fold depth
SKIRT_FLARE = 0.18                              # m/m: A-line outward flare
SKIRT_THICK = 0.0028                            # m: skirt cloth thickness (>= 2.5 mm)
SKIRT_HIP_FLAT = (1.28, 0.30, 0.30)            # rad: (|t| centre, flat half width, blend) where folds fade so pouch/scroll/book/censer lie flat on the skirt
SKIRT_YOKE_EASE = 0.0030                        # m: yoke over the skin (not in the chest's hang map) that the skirt rides on
SKIRT_CONTACT = 0.0010                          # m: what hangs at the hip rests this far over the skirt cloth
SKIRT_PROBE_R = 0.60                            # m: the ray that finds the built skirt cloth starts this far from the hips' axis
SKIRT_HEM_WAVES = 8                             # gentle hem waves around circumference
SKIRT_HEM_WAVE_AMP = 0.0055                     # m: +-5.5 mm skirt hem wave amplitude
HEM_BAND_H = 0.026                              # m: height of silver embroidered ribbon sewn at skirt hem
HEM_BAND_T = 0.0011                             # m: embroidered hem ribbon thickness
HEM_BAND_SINK = -0.0002                         # m: inner base tuck into skirt outer surface (gap < 1.5 mm)
HEM_BAND_CANVAS = (0.24, 0.030)                 # m (W, H) of 2K silver-embroidered hem ribbon
SLIT_RIM_W = 0.0100                             # m: rolled slit rim ribbon width (a white trim that reads from the front)
SLIT_RIM_THREAD_SEG = 3                         # rim profile segment (the roll's crest) carrying the silver thread line
SLIT_RIM_T = 0.0025                             # m: rolled slit rim proud thickness (2.5 mm)
SLIT_RIM_STEP = 0.0050                          # m: arc-length spacing along slit contour
SLIT_RIM_IN_SINK = -0.0006                      # m: inner edge tucked into slit cut
SLIT_RIM_OUT_SINK = -0.0004                     # m: outer edge tucked into skirt outer face

# Seated drape
SIT_CHEST = dict(lap_clear=0.010, stole_lift=0.004, knee_r=0.026, knee_hang_clear=0.022,
                 knee_max_fwd=0.028, seat_clear=0.012, hang_clear=0.010, book_clear=0.012,
                 smooth_rounds=6)
SIT_SKIRT = dict(thigh_x=0.083, lap_clear=0.007, smooth_rounds=6,
                 front_y=-0.02, bridge=0.020, outer_x=0.13, outer_slope=1.1, outer_drop=0.06,    # front panel marched over the lap
                 x_span=0.26, grid_nx=27, march_ny=48, settle=0.055, knee_r=0.026, knee_hang_clear=0.022, knee_max_fwd=0.028,
                 seat_clear=0.004, seat_pct=5, seat_spread=0.25, seat_droop=0.20, min_clear=0.004, relax_rounds=2, relax_alpha=0.5, push_reach=0.04, floor_z=0.035, same_col=0.008)

# Boots (fixed brown leather knee boots with darker leather cuff & sole, silver knee band, no gold, no chrome)
BOOT = dict(z0=0.150, z1=0.478, cuff=0.420, heel=-0.0220, back=0.050, arch=-0.0020)
BOOT_KNEE_BAND = dict(z0=0.436, z1=0.456, ease=0.0024, thick=0.0024, ridge=0.0014, buckle_w=0.018, buckle_h=0.016, buckle_t=0.0026)

# Spanish variants sheet labels
LABELS_ES = dict(
    dress=dict(mid_thigh="túnica muslo", short="corta"),
    mantle=dict(mozzetta="muceta", none="sin muceta"),
    sleeves=dict(detached="mangas sueltas", none="brazaletes", bell="campana"),
    stole=dict(hanging="estola", none="sin estola"),
    carry=dict(pouch_scroll="bolsa y estuche", censer="incensario", book="devocionario"),
    back=dict(open_diamond="espalda rombo", closed="espalda cerrada"),
    colour=dict(sky="celeste", deep_blue="azul profundo", wine="vino", teal="cerceta"),
)
SHEET_LABEL = dict(h=38, ortho=4.20, size=0.118, max_w=4.00)

# Per-part tags recorded into vertex attribute "parte" for measure() GAP & PEN checks
PART_NAMES = (
    "none",
    "bodice",
    "bodice_rim",
    "back_diamond_rim",
    "mozzetta",
    "mozzetta_buttons",
    "stole",
    "sleeves",
    "sleeve_top_band_L", "sleeve_top_band_R",
    "armlet_L", "armlet_R",
    "waist_belt",
    "belt_buckle",
    "pouch",
    "pouch_sprig",
    "scroll_case",
    "scroll_attach",
    "book", "book_chain", "book_attach",
    "censer", "censer_chain", "censer_attach",
    "gloves_band_L", "gloves_band_R",
    "yoke",
    "skirt",
    "slit_rim",
    "skirt_hem_band",
    "boot_knee_band_L", "boot_knee_band_R",
    "mozzetta_trim", "dress_band", "dress_band_skirt", "cord", "tassel",
)
PART_ID = {n: i for i, n in enumerate(PART_NAMES)}
PEN_DEPTH = 0.0015                              # m: penetration threshold (1.5 mm under skin) for medir


# ------------------------------------------------------------------ seed axes, coprime modular tables & SHEET_SEEDS

DRESSES = ("mid_thigh", "short")
MANTLES = ("mozzetta", "none")
SLEEVES = ("detached", "none", "bell")
STOLES = ("hanging", "none")
CARRIES = ("pouch_scroll", "censer", "book")
BACKS = ("open_diamond", "closed")
COLOURS = COLOUR_NAMES

BASE_CHEST = dict(mantle="mozzetta", sleeves="detached", stole="hanging", carry="pouch_scroll", back="open_diamond", colour="sky")
BASE_LEGS = dict(dress="mid_thigh", colour="sky")
F_BASE_CHEST = ("mozzetta", "detached", "hanging", "pouch_scroll", "open_diamond")
F_BASE_LEGS = ("mid_thigh",)

# 8 target looks covering every value of all 7 axes (seed 0 must be first)
SHEET_TARGETS = (
    (dict(mantle="mozzetta", sleeves="detached", stole="hanging", carry="pouch_scroll", back="open_diamond", colour="sky"),
     dict(dress="mid_thigh")),
    (dict(mantle="none", sleeves="none", stole="hanging", carry="pouch_scroll", back="open_diamond", colour="deep_blue"),
     dict(dress="short")),
    (dict(mantle="mozzetta", sleeves="bell", stole="none", carry="book", back="closed", colour="wine"),
     dict(dress="mid_thigh")),
    (dict(mantle="mozzetta", sleeves="none", stole="hanging", carry="censer", back="open_diamond", colour="teal"),
     dict(dress="short")),
    (dict(mantle="none", sleeves="bell", stole="hanging", carry="censer", back="open_diamond", colour="sky"),
     dict(dress="mid_thigh")),
    (dict(mantle="none", sleeves="detached", stole="none", carry="book", back="closed", colour="wine"),
     dict(dress="short")),
    (dict(mantle="mozzetta", sleeves="bell", stole="none", carry="pouch_scroll", back="open_diamond", colour="deep_blue"),
     dict(dress="short")),
    (dict(mantle="none", sleeves="detached", stole="hanging", carry="book", back="closed", colour="teal"),
     dict(dress="mid_thigh")),
)

_SLOT_CACHE = {}


def _chest_non_accent():
    """Ordered 73-slot chest table (72 unique combos + 1 extra base copy -> prime 73, coprime to legs=2 and colours=4)."""
    if "chest" not in _SLOT_CACHE:
        allc = list(itertools.product(MANTLES, SLEEVES, STOLES, CARRIES, BACKS))   # 2*3*2*3*2 = 72
        assert len(set(allc)) == len(allc) and allc[0] == F_BASE_CHEST
        n_rest = len(allc) - 1                                                     # 71 (prime)
        step, off = 23, 5
        assert math.gcd(step, n_rest) == 1
        ordered = [F_BASE_CHEST] + [allc[1 + ((k * step + off) % n_rest)] for k in range(n_rest)] + [F_BASE_CHEST]
        assert len(ordered) == 73
        _SLOT_CACHE["chest"] = tuple(ordered)
    return _SLOT_CACHE["chest"]


def _legs_non_accent():
    """Ordered 2-slot legs table (mid_thigh, short)."""
    if "legs" not in _SLOT_CACHE:
        _SLOT_CACHE["legs"] = (F_BASE_LEGS, ("short",))
    return _SLOT_CACHE["legs"]


def seeds(slot=None):
    """How many variants each independent piece has (chest=292, legs=8; synchronized total=584)."""
    nc = len(COLOURS) * len(_chest_non_accent())
    nl = len(COLOURS) * len(_legs_non_accent())
    if slot == "chest":
        return nc
    if slot == "legs":
        return nl
    return nc, nl


def variant_chest(seed=0):
    """Chest variant parameter dict for `seed` (seed 0 = approved base; wraps mod 292)."""
    tbl = _chest_non_accent()
    n_na = len(tbl)
    a = int(seed) % len(COLOURS)
    kc = ((int(seed) // len(COLOURS)) + a * 19) % n_na
    idx = kc * len(COLOURS) + a
    mantle, sleeves_, stole, carry, back = tbl[kc]
    return dict(BASE_CHEST, mantle=mantle, sleeves=sleeves_, stole=stole, carry=carry, back=back,
                colour=COLOURS[a], seed=idx)


def variant_legs(seed=0):
    """Legs variant parameter dict for `seed` (seed 0 = approved base; wraps mod 8)."""
    tbl = _legs_non_accent()
    n_na = len(tbl)
    a = int(seed) % len(COLOURS)
    kl = ((int(seed) // len(COLOURS)) + a) % n_na
    idx = kl * len(COLOURS) + a
    (dress,) = tbl[kl]
    return dict(BASE_LEGS, dress=dress, colour=COLOURS[a], seed=idx)


def variant(seed=0):
    """Combined chest + legs variant parameter dict for `seed`."""
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(c, **l, seed=seed, seed_chest=c["seed"], seed_legs=l["seed"])


def label_es(seed, cfg_c, cfg_l):
    """One-line Spanish label for peregrino_semillas.png."""
    return "s%d: %s / %s / %s / %s / %s / %s / %s" % (
        seed,
        LABELS_ES["dress"][cfg_l["dress"]],
        LABELS_ES["mantle"][cfg_c["mantle"]],
        LABELS_ES["sleeves"][cfg_c["sleeves"]],
        LABELS_ES["stole"][cfg_c["stole"]],
        LABELS_ES["carry"][cfg_c["carry"]],
        LABELS_ES["back"][cfg_c["back"]],
        LABELS_ES["colour"][cfg_c["colour"]],
    )


def _find_sheet_seeds():
    """Search the real variant_chest and variant_legs tables for the first seed matching each target."""
    n_na_c = len(_chest_non_accent())
    n_na_l = len(_legs_non_accent())
    search_limit = len(COLOURS) * n_na_c * n_na_l
    found = []
    for idx_t, (want_c, want_l) in enumerate(SHEET_TARGETS):
        match = None
        for sd in range(search_limit):
            cfg_c = variant_chest(sd)
            if not all(cfg_c[k] == v for k, v in want_c.items()):
                continue
            cfg_l = variant_legs(sd)
            if not all(cfg_l[k] == v for k, v in want_l.items()):
                continue
            match = sd
            break
        assert match is not None, (idx_t, want_c, want_l)
        found.append(match)
    return tuple(found)


SHEET_SEEDS = _find_sheet_seeds()


def default_sheet_seeds():
    """8 seeds for the variants sheet built by searching the real chest & legs seed tables."""
    return list(SHEET_SEEDS)


# ------------------------------------------------------------------ pure-numpy analytic contour & mould helpers

def diamond_half_width(z, z0=DIAMOND["z0"], z1=DIAMOND["z1"], half_w=DIAMOND["half_w"]):
    """Half-width of analytic back diamond opening (straight facets meeting at top/bottom points)."""
    u = np.clip((np.asarray(z, float) - z0) / max(z1 - z0, 1e-6), 0.0, 1.0)
    tent = np.maximum(0.0, 1.0 - np.abs(2.0 * u - 1.0))
    return half_w * (tent ** DIAMOND["exp"])


def _diamond_sdf_2d(a, z, z0=DIAMOND["z0"], z1=DIAMOND["z1"], half_w=DIAMOND["half_w"], n_pts=DIAMOND_SDF_N):
    """Smooth 2D Euclidean signed distance (> 0 outside hole, < 0 inside) to back diamond in (|x|, z)."""
    a = np.asarray(a, float)
    z = np.asarray(z, float)
    th = np.linspace(0.0, math.pi, n_pts)
    zc = z0 + (z1 - z0) * 0.5 * (1.0 - np.cos(th))
    xc = diamond_half_width(zc, z0, z1, half_w)
    px0, pz0, px1, pz1 = xc[:-1], zc[:-1], xc[1:], zc[1:]
    dx, dz = px1 - px0, pz1 - pz0
    seg_l2 = np.maximum(dx * dx + dz * dz, 1e-18)
    a_col, z_col = a[:, None], z[:, None]
    t = np.clip(((a_col - px0[None, :]) * dx[None, :] + (z_col - pz0[None, :]) * dz[None, :]) / seg_l2[None, :], 0.0, 1.0)
    dist = np.sqrt(np.min((a_col - (px0[None, :] + t * dx[None, :])) ** 2 + (z_col - (pz0[None, :] + t * dz[None, :])) ** 2, axis=1))
    hw_z = diamond_half_width(z, z0, z1, half_w)
    inside = (z > z0) & (z < z1) & (a < hw_z)
    return np.where(inside, -dist, dist)


def _upper_hull_2d(P):
    """Upper concave/convex hull of 2D points sorted by increasing r (ported from tocado_custodia / capucha_ligera)."""
    H = []
    for p in P:
        while len(H) >= 2 and (H[-1][0] - H[-2][0]) * (p[1] - H[-2][1]) - (H[-1][1] - H[-2][1]) * (p[0] - H[-2][0]) >= 0.0:
            H.pop()
        H.append(p)
    return np.array(H, float)


def _walk_2d(H, L, n):
    """Resample 2D polyline H along arc length 0..L into n points (ported from tocado_custodia / capucha_ligera)."""
    seg = np.linalg.norm(np.diff(H, axis=0), axis=1)
    c = np.concatenate([[0.0], np.cumsum(seg)])
    L_use = min(float(L), float(c[-1]))
    q = np.linspace(0.0, L_use, n)
    return np.stack([np.interp(q, c, H[:, k]) for k in (0, 1)], 1)


def self_check():
    """Pure numpy/Python verification of seed tables, coprimality, colour sync, SHEET_SEEDS, and analytic diamond."""
    nc, nl = seeds()
    n_na_c, n_na_l = len(_chest_non_accent()), len(_legs_non_accent())
    assert math.gcd(n_na_c, n_na_l) == 1, (n_na_c, n_na_l)
    assert math.gcd(n_na_c, len(COLOURS)) == 1, (n_na_c, len(COLOURS))

    # Full coverage in each independent slot
    seen_c = {(variant_chest(s)["mantle"], variant_chest(s)["sleeves"], variant_chest(s)["stole"],
               variant_chest(s)["carry"], variant_chest(s)["back"], variant_chest(s)["colour"])
              for s in range(nc)}
    assert len(seen_c) == 2 * 3 * 2 * 3 * 2 * 4, len(seen_c)
    seen_l = {(variant_legs(s)["dress"], variant_legs(s)["colour"]) for s in range(nl)}
    assert len(seen_l) == 2 * 4, len(seen_l)

    # Exact base at seed 0
    c0, l0 = variant_chest(0), variant_legs(0)
    assert all(c0[k] == v for k, v in BASE_CHEST.items()), c0
    assert all(l0[k] == v for k, v in BASE_LEGS.items()), l0

    # Colour synchronization across all combined seeds
    for s in range(len(COLOURS) * n_na_c * n_na_l):
        assert variant_chest(s)["colour"] == variant_legs(s)["colour"], s

    # Verify SHEET_SEEDS cover every axis value & match SHEET_TARGETS
    assert len(SHEET_SEEDS) == 8 and SHEET_SEEDS[0] == 0, SHEET_SEEDS
    cov = {k: set() for k in ("dress", "mantle", "sleeves", "stole", "carry", "back", "colour")}
    print("SELF-CHECK peregrino: chest=%d (73x4), legs=%d (2x4), combined=%d" % (nc, nl, 72 * 2 * 4))
    for k, sd in enumerate(SHEET_SEEDS):
        wc, wl = SHEET_TARGETS[k]
        cc, cl_ = variant_chest(sd), variant_legs(sd)
        assert all(cc[x] == v for x, v in wc.items()), (k, sd, cc, wc)
        assert all(cl_[x] == v for x, v in wl.items()), (k, sd, cl_, wl)
        for ax in ("mantle", "sleeves", "stole", "carry", "back", "colour"):
            cov[ax].add(cc[ax])
        cov["dress"].add(cl_["dress"])
        print("  [%d] seed=%5d -> %s" % (k, sd, label_es(sd, cc, cl_)))
    assert cov == dict(
        dress=set(DRESSES), mantle=set(MANTLES), sleeves=set(SLEEVES),
        stole=set(STOLES), carry=set(CARRIES), back=set(BACKS), colour=set(COLOURS),
    ), cov

    # Verify analytic back diamond SDF & numpy 2 batched linalg.solve
    d_in = _diamond_sdf_2d(np.array([0.0]), np.array([0.5 * (DIAMOND["z0"] + DIAMOND["z1"])]))[0]
    d_out = _diamond_sdf_2d(np.array([0.12]), np.array([0.5 * (DIAMOND["z0"] + DIAMOND["z1"])]))[0]
    assert d_in < -0.02 and d_out > 0.02, (d_in, d_out)
    A = np.broadcast_to(np.eye(3), (5, 3, 3)).copy()
    b = np.arange(15.0).reshape(5, 3)
    assert np.allclose(np.linalg.solve(A, b[..., None])[..., 0], b)
    # Brief dimensions: stole 6 to 7 cm wide ending at mid-thigh, cord 8 mm thick with its tassels ending at mid-thigh, hangings centred on a hip
    assert 0.060 <= STOLE_W <= 0.070 and STOLE_BOT_Z < BELT["z"], STOLE_W
    assert abs(2.0 * CORD_R - 0.008) < 1e-6 and all(0.70 < z < 0.85 for _, z in CORD_TAILS), CORD_TAILS
    assert POUCH_T < 0.0 < SCROLL_T and HANG_BOOK_T < 0.0 < HANG_CENSER_T
    assert SKIRT_PROBE_R > 0.5, SKIRT_PROBE_R
    print("SELF-CHECK OK: tablas, 8 SHEET_SEEDS y rombo analítico verificados.")


try:
    import bmesh  # noqa: E402
    import bpy  # noqa: E402
    from mathutils import Vector  # noqa: E402
    from mathutils.bvhtree import BVHTree  # noqa: E402
    from mathutils.kdtree import KDTree  # noqa: E402
    IN_BLENDER = True
except ImportError:
    IN_BLENDER = False

if not IN_BLENDER:
    if __name__ == "__main__":
        self_check()
    sys.exit(0)


# ------------------------------------------------------------------ Blender-side imports & 2K materials

sys.path.insert(0, HERE)
import adornos  # noqa: E402
import comun  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import femenina_peto as fp  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402
import sombrero_mago as sm  # noqa: E402

bf, pp, ap, pg, fp_mod, at = cl.bf, cl.pp, cl.ap, cl.pg, fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit
KIT = os.path.join(ap.OUT, "peregrino_f.blend")


def _srgb_to_lin(col):
    """Convert sRGB triple to linear ONCE (used for gr.Cloth2K, which runs lin->sRGB once)."""
    return tuple(comun.srgb_to_linear(c) for c in col)


def circle(cv, x, y, r, w, col):
    P = [(x + r * math.cos(a), y + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 49)]
    for k in range(0, 48, 8):
        cv.leaf(P[k:k + 9], lambda t: w, col)


def draw_flame_2d(cv, cx, cy, h, ang, col):
    """Teardrop lamp flame drawn on Cloth2K centred around (cx, cy), rotated by ang (0 = pointing +Y)."""
    ca, sa = math.cos(ang), math.sin(ang)
    pts_loc = [(0.0, -0.40 * h), (0.0, 0.60 * h)]
    pts = [(cx + u * ca - v * sa, cy + u * sa + v * ca) for u, v in pts_loc]
    hw = h * 0.24
    cv.leaf(pts, lambda t: hw * math.sin(math.pi * min(1.0, 0.12 + 0.88 * t)) * (1.0 - 0.55 * t ** 1.4) + 1e-4, col)


def draw_seven_lamps(cv, cx, cy, size, col, col_dk):
    """Seven Lamps emblem on a Cloth2K canvas: a small oil lamp (boat bowl, spout, stem, foot) under seven flames in an arc."""
    w = size
    boat = lambda a, b: cv.leaf([a, b], lambda t: 0.085 * w * math.sin(math.pi * t) ** 0.7 + 1e-4, col)   # noqa: E731
    boat((cx - 0.26 * w, cy - 0.20 * w), (cx + 0.26 * w, cy - 0.20 * w))                                   # bowl
    cv.leaf([(cx + 0.24 * w, cy - 0.17 * w), (cx + 0.36 * w, cy - 0.12 * w)], lambda t: 0.020 * w * (1.0 - 0.6 * t), col)   # spout
    cv.leaf([(cx, cy - 0.27 * w), (cx, cy - 0.38 * w)], lambda t: 0.020 * w, col_dk)                       # stem
    boat((cx - 0.15 * w, cy - 0.40 * w), (cx + 0.15 * w, cy - 0.40 * w))                                   # foot
    for k in range(7):
        a = math.radians(160.0 - k * (140.0 / 6.0))
        draw_flame_2d(cv, cx + 0.40 * w * math.cos(a), cy - 0.02 * w + 0.40 * w * math.sin(a), 0.26 * w, a - 0.5 * math.pi, col)
    cv.leaf([(cx, cy - 0.17 * w), (cx, cy - 0.01 * w)], lambda t: 0.012 * w, col_dk)                       # wick


def mats(_set=None):
    p = PAL
    pre = "peregrino_"
    L_brown = dict(adornos.LEATHER, rep=BROWN_LEA_REP, nor=BROWN_LEA_NOR, mix=BROWN_LEA_MIX,
                   grain=BROWN_LEA_GRAIN, rough=BROWN_LEA_ROUGH)
    L_book = dict(adornos.LEATHER, **cl.GRAIN)
    cloth = lambda n, col, fab, sheen=LINEN_SHEEN: pp.pbr_mat(pre + n, dict(at.DECOR_BORDE, col=col, emit=0.0, **fab), sheen=sheen)  # noqa: E731

    linen_cfg = dict(src="rough_linen", rep=LINEN_REP, nor=LINEN_NOR, mix=LINEN_MIX, grain=LINEN_GRAIN, rough=LINEN_ROUGH)
    satin_cfg = dict(src="crepe_satin", rep=5.0, nor=1.8, mix=0.40, grain=3.5, rough=(0.46, 0.78))
    glove_silk_cfg = dict(src="crepe_satin", rep=GLOVE_SILK_REP, nor=GLOVE_SILK_NOR, mix=GLOVE_SILK_MIX,
                          grain=GLOVE_SILK_GRAIN, rough=GLOVE_SILK_ROUGH)
    silver_cloth_cfg = dict(src="rough_linen", rep=7.5, nor=1.5, mix=0.38, grain=3.0, rough=(0.36, 0.66))

    m_lea = pp.pbr_mat(pre + "cuero", dict(L_brown, col=p["lea"]))
    m_edge = pp.pbr_mat(pre + "cuero_borde", dict(L_brown, col=p["edge_lea"]))
    m_silver = pp.pbr_mat(pre + "plata", dict(pp.SOFT["acero_borde"], col=p["silver"], grain=SILVER_GRAIN,
                                              mix=SILVER_MIX, nor=SILVER_NOR, rough=SILVER_ROUGH, emit=SILVER_EMIT))
    m_lea2 = pp.pbr_mat(pre + "cuero2", dict(L_brown, col=p["lea2"]))
    m_linen = cloth("lino", p["linen"], linen_cfg, LINEN_SHEEN)
    m_silk = cloth("seda", p["silk"], satin_cfg, 0.32)
    m_silver_trim = cloth("ribete_plata", p["silver_trim"], silver_cloth_cfg, 0.36)
    m_glass = pp.pbr_mat(pre + "cristal", dict(pp.SOFT["acero_borde"], col=p["glass"], metal=0.0, rough=(0.08, 0.26), emit=0.45))
    m_book = pp.pbr_mat(pre + "libro", dict(L_book, col=p["book"], nor=1.8))
    m_paper = cloth("papel", p["paper"], dict(src="rough_linen", rep=8.0, nor=1.0, mix=0.45, grain=3.5, rough=(0.72, 0.96)), 0.0)
    m_leaf = cloth("hoja", p["leaf"], dict(src="rough_linen", rep=8.0, nor=0.8, mix=0.30, grain=2.2, rough=(0.55, 0.85)), 0.15)

    dyed = [cloth("tela_" + cname, COLOUR_SRGB[cname], linen_cfg, LINEN_SHEEN) for cname in COLOUR_NAMES]
    facings = [cloth("vista_" + cname, tuple(DIAMOND_FACING_SHADE * c for c in COLOUR_SRGB[cname]), linen_cfg, LINEN_SHEEN)
               for cname in COLOUR_NAMES]

    glove_silk = cloth("guante", p["silk"], glove_silk_cfg, GLOVE_SILK_SHEEN)
    bsdf_g = next(n for n in glove_silk.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    for s_in in ("Specular IOR Level", "Specular"):
        if s_in in bsdf_g.inputs:
            bsdf_g.inputs[s_in].default_value = GLOVE_SILK_SPECULAR
    for c_in in ("Coat Weight", "Clearcoat"):
        if c_in in bsdf_g.inputs:
            bsdf_g.inputs[c_in].default_value = GLOVE_SILK_COAT

    for m in [m_linen, m_silk, m_silver_trim, glove_silk] + dyed + facings:
        adornos.wrinkle(m)

    thr_lin = _srgb_to_lin(p["silver_thread"])
    thr_dk_lin = _srgb_to_lin(p["silver_thread_dark"])

    # 2K silver-embroidered hem ribbons: white linen finish with silver thread, one per colour slot
    hem_mats = []
    wh_cv, hh_cv = HEM_BAND_CANVAS
    for cname in COLOUR_NAMES:
        out = {k: os.path.join(pp.MAPS, "%scenefa_%s_%s.png" % (pre, cname, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = gr.Cloth2K(gr.maps_of(m_linen), 4.8, wh_cv, hh_cv)
            for y_b in (0.004, hh_cv - 0.004, hh_cv - 0.008):
                cv.leaf([(0.0, y_b), (wh_cv, y_b)], lambda t: 0.0010, thr_lin, wrap=wh_cv)
            step = 0.030
            n_rep = int(round(wh_cv / step))
            ym = hh_cv * 0.45
            for i in range(n_rep):
                x0 = (i + 0.5) * step
                pts = [(x0 - 0.011, ym), (x0, ym + 0.006), (x0 + 0.011, ym), (x0, ym - 0.006), (x0 - 0.011, ym)]
                cv.leaf(pts, lambda t: 0.0008, thr_lin, wrap=wh_cv)
                cv.leaf([(x0, ym - 0.0022), (x0, ym + 0.0022)], lambda t: 0.0014, thr_lin, wrap=wh_cv)
            cv.save(out)
        hem_mats.append(pp.pbr_mat(pre + "cenefa_" + cname,
                                   dict(maps=out, rep=1.0, nor=1.5, metal=0.0, emit=0.0, col=p["linen"]),
                                   sheen=LINEN_SHEEN))

    def embroidered(name, size, draw):
        """A white-linen 2K canvas of size (w, h) m with silver stitching drawn by draw(cv); cached, redone with the `bordar` flag."""
        out_f = {k: os.path.join(pp.MAPS, "%s%s_%s.png" % (pre, name, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out_f.values()) or "bordar" in sys.argv:
            cv = gr.Cloth2K(gr.maps_of(m_linen), 4.8, *size)
            draw(cv)
            cv.save(out_f)
        return pp.pbr_mat(pre + name, dict(maps=out_f, rep=1.0, nor=1.5, metal=0.0, emit=0.0, col=p["linen"]), sheen=LINEN_SHEEN)

    def draw_stole(cv):
        ws, hs = STOLE_CANVAS
        for bx in (0.0022, ws - 0.0022):
            cv.leaf([(bx, 0.0), (bx, hs)], lambda t: 0.0008, thr_lin)
        for yb in (0.011, 0.016, 0.1075, 0.1125):
            cv.leaf([(0.004, yb), (ws - 0.004, yb)], lambda t: 0.0007, thr_lin)
        draw_seven_lamps(cv, 0.5 * ws, STOLE_EMBLEM_CY, STOLE_EMBLEM_SIZE, thr_lin, thr_dk_lin)

    def draw_border(cv):
        wb, hb = MOZZETTA_BORDER_CANVAS
        for yb in (0.0022, hb - 0.0022):
            cv.leaf([(0.0, yb), (wb, yb)], lambda t: 0.00055, thr_lin, wrap=wb)
        ym, per = 0.5 * hb, MOZZETTA_BORDER_PERIOD
        for i in range(int(round(wb / per))):
            x0 = (i + 0.5) * per
            cv.leaf([(x0 - 0.0105, ym - 0.0020), (x0 - 0.0035, ym + 0.0042), (x0 + 0.0010, ym + 0.0010)],
                    lambda t: 0.0022 * math.sin(math.pi * min(1.0, 0.1 + 0.9 * t)), thr_lin, wrap=wb)
            cv.leaf([(x0 - 0.0105, ym - 0.0020), (x0 + 0.0010, ym + 0.0010)], lambda t: 0.00035, thr_lin, wrap=wb)
            cv.leaf([(x0 + 0.0105, ym - 0.0020), (x0 + 0.0035, ym + 0.0042), (x0 - 0.0010, ym + 0.0010)],
                    lambda t: 0.0022 * math.sin(math.pi * min(1.0, 0.1 + 0.9 * t)), thr_lin, wrap=wb)
            draw_flame_2d(cv, x0, ym - 0.0030, 0.0125, 0.0, thr_lin)

    def draw_badge(cv):
        cx = cy = 0.5 * MOZZETTA_BADGE_CANVAS
        circle(cv, cx, cy, MOZZETTA_BADGE_R - 0.0028, 0.0009, thr_lin)
        circle(cv, cx, cy, MOZZETTA_BADGE_R - 0.0070, 0.0005, thr_dk_lin)
        draw_seven_lamps(cv, cx, cy + 0.003, 0.074, thr_lin, thr_dk_lin)

    def draw_band(cv):
        wd, hd = DRESS_BAND_CANVAS
        cx, per = 0.5 * wd, DRESS_BAND_PERIOD
        for bx in (0.0022, wd - 0.0022):
            cv.leaf([(bx, 0.0), (bx, hd)], lambda t: 0.0007, thr_lin)
        cv.leaf([(cx, 0.0), (cx, hd)], lambda t: 0.00075, thr_lin)
        for i in range(int(round(hd / per))):
            y0 = (i + 0.5) * per
            for sx in (-1.0, 1.0):
                cv.leaf([(cx + sx * 0.0015, y0 - 0.006), (cx + sx * 0.0125, y0 + 0.0020), (cx + sx * 0.0200, y0 + 0.0100)],
                        lambda t: 0.0044 * math.sin(math.pi * min(1.0, 0.08 + 0.92 * t)), thr_lin)
                cv.leaf([(cx + sx * 0.0015, y0 - 0.006), (cx + sx * 0.0200, y0 + 0.0100)], lambda t: 0.00030, thr_lin)
            circle(cv, cx, y0 + 0.0125, 0.0022, 0.0008, thr_lin)

    em_stole = embroidered("estola_emblema", STOLE_CANVAS, draw_stole)
    m_moz_border = embroidered("muceta_cenefa", MOZZETTA_BORDER_CANVAS, draw_border)
    m_moz_emblem = embroidered("muceta_emblema", (MOZZETTA_BADGE_CANVAS,) * 2, draw_badge)
    m_dress_band = embroidered("pechera", DRESS_BAND_CANVAS, draw_band)

    return ([m_lea, m_edge, m_silver, m_lea2, m_linen, m_silk, m_silver_trim, m_glass, m_book, m_paper, m_leaf]
            + dyed + facings + hem_mats + [em_stole, glove_silk, m_moz_border, m_moz_emblem, m_dress_band])


# ------------------------------------------------------------------ small solids & helpers

def rrect(w, h, r, n=4):
    return np.array([(sx * (w / 2 - r) + r * math.cos(a), sy * (h / 2 - r) + r * math.sin(a))
                     for sx, sy, a0 in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3))
                     for a in a0 * math.pi / 2 + np.linspace(0, math.pi / 2, n)])


def ngon(r, n, phase=0.0):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False) + phase
    return np.stack([r * np.cos(a), r * np.sin(a)], 1)


def stack(secs, mat, axis=2):
    """A solid through outlines of identical point count, [(height, outline n x 2)...], along local z (axis 1: along y)."""
    n = len(secs[0][1])
    assert all(len(o) == n for _, o in secs), "stack() requires identical point count per section"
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


def button_solid(r, h, mat=SILVER):
    """Small turned domed silver button with subtle outer bevel (local +Z out)."""
    ring = ngon(1.0, 16)
    return stack([
        (-0.0002, ring * (r * 0.96)),
        (0.0, ring * r),
        (h * 0.45, ring * (r * 0.92)),
        (h * 0.85, ring * (r * 0.60)),
        (h, ring * (r * 0.22)),
    ], mat)


def buckle_solid(w, h, frame, depth, mat=SILVER):
    """Rectangular silver buckle frame + prong (local Z out, X along strap, Y across)."""
    parts = []
    for sx in (-1.0, 1.0):
        V, F = stack([(-0.5 * depth, rrect(frame, h + frame, 0.0008, 2)),
                      (0.5 * depth, rrect(frame, h + frame, 0.0008, 2))], mat)
        parts.append(shift((V, F), (sx * 0.5 * w, 0.0, 0.0)))
    for sy in (-1.0, 1.0):
        V, F = stack([(-0.5 * depth, rrect(w, frame, 0.0008, 2)),
                      (0.5 * depth, rrect(w, frame, 0.0008, 2))], mat)
        parts.append(shift((V, F), (0.0, sy * 0.5 * h, 0.0)))
    V, F = stack([(-0.35 * depth, rrect(0.60 * w, 0.70 * frame, 0.0006, 2)),
                  (0.35 * depth, rrect(0.60 * w, 0.70 * frame, 0.0006, 2))], mat)
    parts.append(shift((V, F), (0.14 * w, 0.0, 0.30 * depth)))
    return join(parts)


def links(car, skin, P, N, scale, W=None, node=None, mat=SILVER):
    """A silver chain along P (normals N) through sombrero_mago's links."""
    keep = dict(sm.LINK)
    sm.LINK.update(step=keep["step"] * scale, long=keep["long"] * scale, wide=keep["wide"] * scale, r=keep["r"] * scale * 1.1)
    M = sm.Mesh()
    sm.chain(M, np.array(P), np.array(N))
    sm.LINK.update(keep)
    V = np.vstack(M.V)
    W = gr.nearest_w(skin, V) if W is None else np.tile(W, (len(V), 1))
    car.put(V, [(q, mat) for q in M.F], W, nodes=None if node is None else gr.rigid(car, node, len(V)))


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
    A = np.einsum("ng,gij->nij", W / np.maximum(W.sum(1), 1e-9)[:, None], M)
    return np.einsum("nij,nj->ni", A, np.hstack([V, np.ones((len(V), 1))]))[:, :3]


def _resample_curve(P, step, closed=True):
    P = np.asarray(P, float)
    Q = np.vstack([P, P[:1]]) if closed else P
    c = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))])
    n_pts = max(int(round(c[-1] / step)), 16)
    u = np.linspace(0.0, c[-1], n_pts, endpoint=not closed)
    return np.stack([np.interp(u, c, Q[:, k]) for k in range(3)], 1)


def _slot_key(o):
    return o.name.split("_")[1]


def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    cj.mats = mats
    ob = cj.piece("peregrino_%s_f" % NAMES[slot], "peregrino", body, rig, skin, layers, decos, keys)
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


# ------------------------------------------------------------------ chest: bodice, back diamond, mozzetta, stole, sleeves, belt & carry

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


def round_neck_z(a, z_neck, bt):
    """Closed round neckline height (m): gentle collarbone scoop in front, level at shoulders and back."""
    z_front = z_neck - NECK_FRONT_DROP * (1.0 - sst(0.0, NECK_ROUND_RX, a))
    z_back = z_neck - NECK_BACK_DROP * (1.0 - sst(0.0, NECK_ROUND_RX, a))
    return lerp(z_front, z_back, bt)


def cut_bodice(C):
    """Fitted tunic bodice SDF with closed round neck down to BODICE_BOT."""
    z_neck = float(C.B["Neck"][2])

    def d(P, w):
        a, _, bt = C.torso(P)
        z_top = round_neck_z(a, z_neck, bt)
        dd = np.minimum(z_top - P[:, 2], P[:, 2] - BODICE_BOT)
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


def bodice_folds(C):
    """Soft bodice cloth folds: 3 wide under-bust drag folds, bust-to-armpit tension fold, and soft roll above belt."""
    belt_top = BELT["z"] + 0.5 * BELT["w"]

    def extra(G):
        a, _, bt = C.torso(G)
        d_belt = G[:, 2] - belt_top
        above_belt = sst(0.0, BODICE_WAIST_FADE, d_belt)
        front = 1.0 - bt

        o = np.zeros(len(G))
        for z_f, x_half, dep in BODICE_DRAG_FOLDS:
            o += front * _cloth_fold(G, (-x_half, z_f), (x_half, z_f), BODICE_FOLD_W, dep)
        for s in (1.0, -1.0):
            for p_a, p_b, w_t, dep_t in BODICE_TENSION_FOLDS:
                o += front * _cloth_fold(G, (s * p_a[0], p_a[1]), (s * p_b[0], p_b[1]), w_t, dep_t)
        for d_c, x_half, w_c, dep_c in BODICE_COMP_FOLDS:
            side_fade = 1.0 - sst(x_half * 0.65, x_half, a)
            o += front * side_fade * dep_c * np.exp(-(((d_belt - d_c) / w_c) ** 2))
        o = o + BODICE_CHEST_EASE * sst(C.z(1.10), C.z(1.22), G[:, 2])
        return o * above_belt
    return extra


class BodiceLayer(cj.Even):
    """Closed tunic bodice layer bridging under-bust, adding soft wide folds, and clearing skin across bust keys."""

    def __init__(self, *args, hipf=0.0, fold_fn=None, **kwargs):
        self.hipf = hipf
        self.fold_fn = fold_fn
        self.fold_off = None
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
        wall_depth = np.full(len(gb), max(self.ease - BODICE_WALL_CLEAR, 0.001))
        wall = gb - Nc[self.bidx] * wall_depth[:, None]
        clamp_wall_clear(wall, bvh_skin, skin_tris_b, N_skin, BODICE_WALL_CLEAR, g_bidx=gb)
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


class BackDiamondBodiceLayer:
    """Bodice with open diamond cut in the back on the bridged/folded closed_ref surface (mirrored keyhole machinery)."""

    def __init__(self, skin, M, rows, tris, closed_ref, S_cut, z0_d, z1_d, half_w, hipf=0.0, mat=DYED_SKY):
        self.skin = skin
        self.ease = BODICE_EASE
        self.torso = True
        self.cl = bf.Cloth(skin, M, rows, tris)
        self.closed_ref = closed_ref
        self.S_cut = S_cut
        self.z0_d = z0_d
        self.z1_d = z1_d
        self.half_w = half_w
        self.hipf = hipf
        self.mat = np.full(len(tris), mat, int)
        self.wall_mat = mat
        self.bidx = np.where(self.cl.border)[0]
        self.part_tag = "bodice"
        self.last = None
        self.base = None
        self.last_skin = None
        self.base_skin = None

    def shape(self, P, NP):
        self.shaped = P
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
        back_g = (G_pre[:, 1] + self.hipf) > 0.0
        d_dm = np.where(back_g, _diamond_sdf_2d(np.abs(G_pre[:, 0]), G_pre[:, 2], self.z0_d, self.z1_d, self.half_w), 9.0)
        w_band = np.where(back_g, 1.0 - sst(DIAMOND_SKIN_BAND, DIAMOND_SKIN_BAND + DIAMOND_SKIN_FALLOFF, d_dm), 0.0)
        G = G_pre + w_band[:, None] * (G - G_pre)
        Nc = bf.vnormals(G, self.cl.T)
        gb = G[self.bidx]
        is_hole_b = (
            (gb[:, 1] + self.hipf > 0.0)
            & (gb[:, 2] > self.z0_d - 0.015)
            & (gb[:, 2] < self.z1_d + 0.015)
            & (np.abs(gb[:, 0]) < self.half_w + 0.025)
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


def slice_bodice_back_diamond(closed_ref, skin, C, z0_d, z1_d, half_w, mat_cloth):
    """Cut the open back diamond on the final bridged/folded basis surface of closed_ref."""
    G0_ref = closed_ref.base[0]
    back = G0_ref[:, 1] + C.M["hipf"] > 0.0
    d_hole = np.where(back, _diamond_sdf_2d(np.abs(G0_ref[:, 0]), G0_ref[:, 2], z0_d, z1_d, half_w), 0.05)
    keep_snap = bf.TRIM_SNAP
    bf.TRIM_SNAP = DIAMOND_CUT_SNAP
    try:
        rows_hole, tris_all, low, _ = bf.slice_iso(closed_ref.cl.T, d_hole)
    finally:
        bf.TRIM_SNAP = keep_snap
    tris_out = tris_all[~low]
    S_all = bf.sparse(rows_hole, len(rows_hole))
    G_hole = bf.mix(S_all, G0_ref, len(rows_hole))
    cent = G_hole[tris_out].mean(1)
    cent_back = cent[:, 1] + C.M["hipf"] > 0.0
    cent_d = _diamond_sdf_2d(np.abs(cent[:, 0]), cent[:, 2], z0_d, z1_d, half_w)
    v_back = G_hole[:, 1] + C.M["hipf"] > 0.0
    v_d = np.where(v_back, _diamond_sdf_2d(np.abs(G_hole[:, 0]), G_hole[:, 2], z0_d, z1_d, half_w), 0.05)
    drop = (cent_back & (cent_d < -DIAMOND_INNER_DROP_EPS)) | (v_d[tris_out] < DIAMOND_INNER_DROP_EPS).all(1)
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
    return BackDiamondBodiceLayer(skin, C.M, rows_bod, tris_kept, closed_ref, S_cut, z0_d, z1_d, half_w, hipf=C.M["hipf"], mat=mat_cloth)


def _strip_diamond_faces(ob, z0_d, z1_d, half_w, hipf, mat_cloth, mat_facing):
    """Remove any non-rim/non-facing bodice faces inside the analytic back diamond on Basis."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    to_del = []
    for f in bm.faces:
        if f.material_index != mat_cloth:
            continue
        pts = np.array([v.co[:] for v in f.verts], float)
        c = pts.mean(0)
        drop = False
        if c[1] + hipf > 0.0:
            dc = float(_diamond_sdf_2d(np.array([abs(c[0])]), np.array([c[2]]), z0_d, z1_d, half_w)[0])
            if dc < -DIAMOND_INNER_DROP_EPS:
                drop = True
        if not drop and (pts[:, 1] + hipf > 0.0).all():
            dv = _diamond_sdf_2d(np.abs(pts[:, 0]), pts[:, 2], z0_d, z1_d, half_w)
            if (dv < DIAMOND_INNER_DROP_EPS).all():
                drop = True
        if drop:
            to_del.append(f)
    if to_del:
        bmesh.ops.delete(bm, geom=to_del, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        me.update()
        print("diamond_clean %s: eliminadas %d caras" % (ob.name, len(to_del)))
    bm.free()


def _enforce_diamond_skin_clear(ob, rig, skin, body, z0_d, z1_d, hw_d, hipf_d, mat_cloth, mat_facing):
    """Enforce >= BODICE_MIN_CLEAR over back skin around the back diamond across poses & body keys."""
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
    back = (V0[:, 1] + hipf_d) > 0.0
    d_dm = np.where(back, _diamond_sdf_2d(np.abs(V0[:, 0]), V0[:, 2], z0_d, z1_d, hw_d), 9.0)

    is_bod_t = (M_tri == mat_cloth) & (P_id[T] == PART_ID["bodice"]).all(1)
    bod_verts = np.zeros(n_v, bool)
    bod_verts[T[is_bod_t].ravel()] = True

    band_limit = DIAMOND_SKIN_BAND + DIAMOND_SKIN_FALLOFF
    in_falloff = bod_verts & back & (d_dm >= -0.005) & (d_dm <= band_limit)
    if not in_falloff.any():
        return
    in_band = in_falloff & (d_dm <= DIAMOND_SKIN_BAND)
    falloff_w = np.where(in_falloff, 1.0 - sst(DIAMOND_SKIN_BAND, band_limit, d_dm), 0.0)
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

    is_rider = (P_id == PART_ID["back_diamond_rim"]) & back & (d_dm <= band_limit)
    facing_t_mask = M_tri == mat_facing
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
    sk_back = (sk_c0[:, 1] + hipf_d) > -0.02
    sk_d0 = np.where(sk_back, _diamond_sdf_2d(np.abs(sk_c0[:, 0]), sk_c0[:, 2], z0_d, z1_d, hw_d), 9.0)
    skin_tris_near = skin_tris_torso[sk_back & (sk_d0 >= -0.025) & (sk_d0 <= band_limit + 0.025)]
    if not len(skin_tris_near):
        skin_tris_near = skin_tris_torso
    sk_near_v = np.unique(skin_tris_near)
    sk_near_d = np.where((skin.P0[sk_near_v, 1] + hipf_d) > -0.02,
                         _diamond_sdf_2d(np.abs(skin.P0[sk_near_v, 0]), skin.P0[sk_near_v, 2], z0_d, z1_d, hw_d), 9.0)
    sk_near_v = sk_near_v[sk_near_d >= -0.002]
    sk_near_c_d = np.where((skin.P0[skin_tris_near].mean(1)[:, 1] + hipf_d) > -0.02,
                           _diamond_sdf_2d(np.abs(skin.P0[skin_tris_near].mean(1)[:, 0]),
                                           skin.P0[skin_tris_near].mean(1)[:, 2], z0_d, z1_d, hw_d), 9.0)
    skin_tris_sample = skin_tris_near[sk_near_c_d >= -0.002]

    gnames = [g.name for g in ob.vertex_groups]
    W_ob = np.zeros((n_v, len(gnames)), float)
    for v in me.vertices:
        for g in v.groups:
            W_ob[v.index, g.group] = g.weight
    W_ob_n = W_ob / np.maximum(W_ob.sum(1), 1e-9)[:, None]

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
                hit = bvh_b.ray_cast(Vector(q) - nq_v * DIAMOND_SKIN_RAY_BACK, nq_v, DIAMOND_SKIN_RAY_LEN)
                if hit[0] is not None:
                    h = float(hit[3]) - DIAMOND_SKIN_RAY_BACK
                    if h < BODICE_MIN_CLEAR and abs(float(hit[1] @ nq_v)) > DIAMOND_SKIN_NDOT_MIN:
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
            for _ in range(DIAMOND_SKIN_SMOOTH):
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
    for _ in range(DIAMOND_SKIN_PASSES):
        moved_any = False
        for stag, bvals in states:
            for pose in DIAMOND_SKIN_CHECK_POSES:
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
                    d_rest[moved_idx] = np.linalg.solve(A_all, push_w[moved_idx][..., None])[..., 0]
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
        print("rombo_clear %s: empuje max %.2f mm" % (ob.name, max_pushed_mm))


class DiamondRim(Deco):
    """Rolled cloth rim ribbon + turned-in darker-linen facing along the analytic back diamond contour."""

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
        self.part_tag = "back_diamond_rim"
        self.part_ranges = list(part_ranges)

    def place(self):
        G_ref, Nc_ref = self.closed_ref.last
        p = (G_ref[self.ref_tri] * self.ref_bary[:, :, None]).sum(1)
        n = (Nc_ref[self.ref_tri] * self.ref_bary[:, :, None]).sum(1)
        bot_k, top_k = 0, self.m_half - 1
        p_bot, p_top = p[bot_k].copy(), p[top_k].copy()
        for k in range(2 * DIAMOND_RIM_POS_SMOOTH):
            wt = 0.5 if k % 2 == 0 else -0.51
            p = p + wt * (0.5 * (np.roll(p, 1, 0) + np.roll(p, -1, 0)) - p)
            p[bot_k], p[top_k] = p_bot, p_top
        for _ in range(DIAMOND_RIM_NRM_SMOOTH):
            n = 0.5 * n + 0.25 * (np.roll(n, 1, 0) + np.roll(n, -1, 0))
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = np.roll(p, -1, 0) - np.roll(p, 1, 0)
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t) * self.sg
        b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]
        b_bot, b_top = b[bot_k].copy(), b[top_k].copy()
        for _ in range(DIAMOND_RIM_BIN_SMOOTH):
            b = 0.5 * b + 0.25 * (np.roll(b, 1, 0) + np.roll(b, -1, 0))
            b[bot_k], b[top_k] = b_bot, b_top
        b -= n * (b * n).sum(1)[:, None]
        b /= np.maximum(np.linalg.norm(b, axis=1), 1e-12)[:, None]

        hw_in_max = 0.5 * DIAMOND_RIM_W
        scale_in = np.ones(self.m_loop)
        z_span = max(float(p[top_k, 2] - p[bot_k, 2]), 1e-6)
        for k in range(self.m_loop):
            if k in (bot_k, top_k):
                scale_in[k] = min(1.0, DIAMOND_RIM_APEX_IN_MAX / max(hw_in_max, 1e-9))
                continue
            u_z = float(p[k, 2] - p[bot_k, 2]) / z_span
            if min(u_z, 1.0 - u_z) <= DIAMOND_RIM_TAPER_END:
                s_x = 1.0 if k < top_k else -1.0
                dx_in = -s_x * float(b[k, 0]) * hw_in_max
                if dx_in > abs(float(p[k, 0])):
                    scale_in[k] = max(0.0, abs(float(p[k, 0])) / max(dx_in, 1e-9))

        li = self.v_meta[:, 0].astype(int)
        y_off = np.where(self.v_meta[:, 3] > 0.5, self.v_meta[:, 1] * scale_in[li], self.v_meta[:, 1])
        z_off = self.v_meta[:, 2]
        V_out = p[li] + b[li] * y_off[:, None] + n[li] * z_off[:, None]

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
                if sd < DIAMOND_FACING_SKIN_CLEAR:
                    V_out[vi] = loc_a + ns_a * DIAMOND_FACING_SKIN_CLEAR
        return V_out

    def weights(self, W_bod):
        W_loop = (W_bod[self.bod_tri] * self.bod_bary[:, :, None]).sum(1)
        return W_loop[self.v_meta[:, 0].astype(int)]


def diamond_rim(bodice, closed_ref, z0_d, z1_d, half_w, mat_rim, mat_facing):
    """Build rolled cloth rim ribbon + turned-in darker-linen facing along the analytic back diamond contour."""
    G0_ref, N0_ref = closed_ref.base[:2]
    bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G0_ref], [tuple(t) for t in closed_ref.cl.T])
    G0_bod = bodice.base[0]
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G0_bod], [tuple(t) for t in bodice.cl.T])

    th = np.linspace(0.0, math.pi, DIAMOND_RIM_DENSE_N)
    zc = z0_d + (z1_d - z0_d) * 0.5 * (1.0 - np.cos(th))
    hw = diamond_half_width(zc, z0_d, z1_d, half_w)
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

    P_r_raw = _proj(hw, zc)
    P_l_raw = _proj(-hw[::-1], zc[::-1])
    cr = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_r_raw, axis=0), axis=1))])
    m_half = max(int(round(cr[-1] / DIAMOND_RIM_STEP)) + 1, 16)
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

    hw_rim, t_rim = 0.5 * DIAMOND_RIM_W, DIAMOND_RIM_T
    prof = (
        (-hw_rim, DIAMOND_RIM_OUT_SINK, 0.0),
        (-hw_rim * 0.88, t_rim * 0.48, 0.0),
        (-hw_rim * 0.42, t_rim * 0.92, 0.0),
        (0.0, t_rim, 0.0),
        (hw_rim * 0.45, t_rim * 0.85, 1.0),
        (hw_rim * 0.92, t_rim * 0.25, 1.0),
        (hw_rim, DIAMOND_RIM_IN_SINK, 1.0),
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
            f.append((q, mat_rim, ref, True))

    z_lip = DIAMOND_RIM_IN_SINK
    d_f, t_f, ins_f, tk_f = DIAMOND_FACING_DEPTH, DIAMOND_FACING_THICK, DIAMOND_FACING_INSET, DIAMOND_FACING_TUCK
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
            f.append((q, mat_facing, ref, True))
    part_ranges = ((0, face_base, "back_diamond_rim"), (face_base, len(v_meta), "bodice"))
    return DiamondRim(bodice, closed_ref, ref_tri_a, ref_bary_a, bod_tri, bod_bary, m_half, sg, v_meta, f, part_ranges=part_ranges)


class BodiceEdging(Deco):
    """Rolled piping Deco with light smoothing preserving exact round neckline and armhole curves."""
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


def bodice_edging(L, w, mat, step=BODICE_RIM_STEP, t=NECK_PIPING_T, z_min=None, include_armholes=True):
    """Smooth closed rolled trim band along neckline & armhole openings."""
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
        pts_l = G0[loop]
        if z_min is not None and pts_l[:, 2].max() <= z_min:
            continue
        is_armhole = np.abs(pts_l[:, 0]).min() > 0.08
        if is_armhole and not include_armholes:
            continue
        P_sm = _resample_curve(pts_l, step, closed=True)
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


# ------------------------------------------------------------------ mozzetta (capelet mould from tocado_custodia / capucha_ligera)

def _moz_axis():
    return np.array((0.0, MOZZETTA_AXIS_Y))


def _smooth_azimuth(G, rounds):
    """Low-pass every row of a closed azimuth grid in (radius, tangent, z) about the neck axis: the neck and hem edges stay
    level and round and nothing shrinks (a Cartesian average pulled each ring inward a few mm)."""
    nu = G.shape[0]
    phi = np.linspace(0.0, 2.0 * math.pi, nu, endpoint=False)
    u_r = np.stack([np.sin(phi), -np.cos(phi)], 1)[:, None, :]
    u_t = np.stack([np.cos(phi), np.sin(phi)], 1)[:, None, :]
    d = G[:, :, :2] - _moz_axis()
    X = np.stack([(d * u_r).sum(2), (d * u_t).sum(2), G[:, :, 2]], 2)
    for _ in range(rounds):
        X = 0.25 * np.roll(X, 1, 0) + 0.5 * X + 0.25 * np.roll(X, -1, 0)
    xy = _moz_axis() + X[:, :, :1] * u_r + X[:, :, 1:2] * u_t
    return np.concatenate([xy, X[:, :, 2:]], 2)


def _smooth_rows(G, rounds):
    """Vertical neighbour average on the inner rows (the two edge rows only follow the azimuth smoothing)."""
    for _ in range(rounds):
        G[:, 1:-1] = 0.5 * G[:, 1:-1] + 0.25 * (G[:, :-2] + G[:, 2:])
    return G


def _cape_out(bvh, G, clear, fix_rows=1):
    """Push hanging mozzetta rows (j >= fix_rows) out of the dressed hull along the smoothed grid normals. The push is a
    smooth upper envelope over its neighbours (a push per vertex tore the neck and hem edges into zigzags)."""
    nu, nv = G.shape[:2]
    G_pad = np.concatenate([G[-1:], G, G[:1]], axis=0)
    d_phi = 0.5 * (G_pad[2:] - G_pad[:-2])
    d_v = np.gradient(G, axis=1)
    n = np.cross(d_phi, d_v)
    n /= np.maximum(np.linalg.norm(n, axis=2), 1e-12)[:, :, None]
    if ((G[:, -2, :2] - _moz_axis()) * n[:, -2, :2]).sum() < 0.0:
        n = -n
    for _ in range(4):
        n_pad = np.concatenate([n[-1:], n, n[:1]], axis=0)
        n[:, 1:-1] = 0.5 * n[:, 1:-1] + 0.125 * (
            n_pad[:-2, 1:-1] + n_pad[2:, 1:-1] + n[:, :-2] + n[:, 2:]
        )
        n /= np.maximum(np.linalg.norm(n, axis=2), 1e-12)[:, :, None]
    push = np.zeros((nu, nv))
    for i in range(nu):
        for j in range(fix_rows, nv):
            loc, nn, _, _ = bvh.find_nearest(Vector(G[i, j]), 0.05)
            if loc is not None:
                push[i, j] = min(max(clear - float((Vector(G[i, j]) - loc).dot(nn)), 0.0), 0.012)
    for _ in range(MOZZETTA_PUSH_SMOOTH):
        mean = 0.2 * (np.roll(push, 1, 0) + np.roll(push, -1, 0) + np.pad(push, ((0, 0), (1, 0)), mode="edge")[:, :-1]
                      + np.pad(push, ((0, 0), (0, 1)), mode="edge")[:, 1:] + push)
        push = np.maximum(push, mean)
    return G + n * push[:, :, None]


def _mozzetta_panel(bvh, C, nu, nv):
    """Build 360-deg round mozzetta columns in arms_down dressed world space via upper_hull_2d + walk_2d."""
    axis = np.array((float(C.B["Neck"][0]), MOZZETTA_AXIS_Y), float)
    phis = np.linspace(0.0, 2.0 * math.pi, nu, endpoint=False)
    out = np.zeros((nu, nv, 3))

    for i, phi in enumerate(phis):
        cs = math.cos(float(phi))
        sn = math.sin(float(phi))
        u_dir = np.array((sn, -cs), float)
        w_front = max(0.0, cs)
        w_side = abs(sn)
        z_collar = MOZZETTA_COLLAR_Z_BACK - MOZZETTA_COLLAR_FRONT_DROP * (w_front ** 1.2)
        z_sh_base = lerp(1.348, 1.364, 0.5 * (1.0 - cs))
        z_hem = lerp(lerp(MOZZETTA_FRONT_Z, MOZZETTA_BACK_Z, 0.5 * (1.0 - cs)), MOZZETTA_SIDE_Z, w_side ** 1.4)
        r_max_col = lerp(MOZZETTA_FRONT_MAX_R, MOZZETTA_SH_MAX_R, w_side ** 1.3)

        # Stage 1: collar ring down to trapezius/collarbone base
        q0 = axis + u_dir * MOZZETTA_RAY_START
        hit0 = bvh.ray_cast(Vector((float(q0[0]), float(q0[1]), z_collar)),
                            Vector((-float(u_dir[0]), -float(u_dir[1]), 0.0)), MOZZETTA_RAY_START)
        r0 = ((MOZZETTA_RAY_START - float(hit0[3])) if hit0[0] is not None else 0.055) + MOZZETTA_NECK_EASE
        z = z_collar
        r = r0
        upper = [(r, z)]
        while z - MOZZETTA_COL_STEP_Z > z_sh_base:
            z -= MOZZETTA_COL_STEP_Z
            q = axis + u_dir * MOZZETTA_RAY_START
            hit = bvh.ray_cast(Vector((float(q[0]), float(q[1]), z)),
                               Vector((-float(u_dir[0]), -float(u_dir[1]), 0.0)), MOZZETTA_RAY_START)
            r_b = (MOZZETTA_RAY_START - float(hit[3])) if (hit[0] is not None and MOZZETTA_RAY_START - float(hit[3]) < r_max_col) else 0.0
            r = max(r_b + MOZZETTA_CLEAR, r - MOZZETTA_NAPE_HANG * MOZZETTA_COL_STEP_Z)
            upper.append((r, z))

        # Stage 2: taut upper hull over collarbone / shoulders / upper back
        pts = [np.array((r, z))]
        for r_scan in np.arange(r + MOZZETTA_COL_STEP_R, r_max_col + 0.5 * MOZZETTA_COL_STEP_R, MOZZETTA_COL_STEP_R):
            q = axis + u_dir * float(r_scan)
            hit = bvh.ray_cast(Vector((float(q[0]), float(q[1]), z_collar + 0.02)), Vector((0.0, 0.0, -1.0)), 0.45)
            if hit[0] is not None and float(hit[0].z) >= z_hem - 0.015 and z - float(hit[0].z) < MOZZETTA_SH_DROP_MAX:
                pts.append(np.array((float(r_scan), float(hit[0].z) + MOZZETTA_SH_CLEAR)))
        H_sh = _upper_hull_2d(np.array(pts))
        end = H_sh[-1]

        # Stage 3: drape down to target hem height (front above bust, sides on upper shoulder, back above diamond)
        r_f = float(end[0])
        z_f = float(end[1])
        fall = []
        while z_f > z_hem:
            z_f = max(z_hem, z_f - MOZZETTA_COL_STEP_Z)
            q = axis + u_dir * MOZZETTA_RAY_START
            hit = bvh.ray_cast(Vector((float(q[0]), float(q[1]), z_f)),
                               Vector((-float(u_dir[0]), -float(u_dir[1]), 0.0)), MOZZETTA_RAY_START)
            r_hit_raw = (MOZZETTA_RAY_START - float(hit[3])) if hit[0] is not None else 0.0
            r_hit = (r_hit_raw + MOZZETTA_CLEAR) if (hit[0] is not None and r_hit_raw < r_f + MOZZETTA_HORIZ_MARGIN) else 0.0
            r_f = max(r_hit, r_f - MOZZETTA_HANG_SLOPE * MOZZETTA_COL_STEP_Z)
            fall.append((r_f, z_f))
            if z_f <= z_hem + 1e-6:
                break

        H_all = np.vstack([np.array(upper, float), H_sh[1:], np.array(fall, float)]) if fall else np.vstack([np.array(upper, float), H_sh[1:]])
        seg = np.linalg.norm(np.diff(H_all, axis=0), axis=1)
        L_tot = float(seg.sum())
        rz_col = _walk_2d(H_all, L_tot, nv)
        out[i] = np.column_stack([axis[0] + rz_col[:, 0] * sn, axis[1] - rz_col[:, 0] * cs, rz_col[:, 1]])
    return out


def _grid_at(G, N, S, j0, i_f, s):
    """Point and normal on the mozzetta grid at fractional column i_f (closed) and arc length s down the column from row j0."""
    nu = G.shape[0]
    i0 = int(math.floor(i_f))
    f = i_f - i0
    p, n = [], []
    for i in (i0 % nu, (i0 + 1) % nu):
        p.append(np.array([np.interp(s, S[i], G[i, j0:, c]) for c in range(3)]))
        n.append(np.array([np.interp(s, S[i], N[i, j0:, c]) for c in range(3)]))
    return lerp(p[0], p[1], f), unit(lerp(n[0], n[1], f))


def _flat_loop(rows, closed_cols, mat, uv_rows, normals):
    """A flat 4-row ribbon strip (sunk bottom, sunk top, raised top, raised bottom) over columns of points.
    rows: (4, m, 3) positions; uv_rows: (4, m, 3); normals: (m, 3). Returns V, faces, UV, N for car.put."""
    m = rows.shape[1]
    V = rows.reshape(-1, 3)
    UV = uv_rows.reshape(-1, 3)
    N = np.concatenate([-normals, -normals, normals, normals], 0)
    F = []
    for i in range(m - 1):
        for r in range(4):
            r1 = (r + 1) % 4
            F.append(((r * m + i, r * m + i + 1, r1 * m + i + 1, r1 * m + i), mat))
    return V, gr_outward(F, V, N), UV


def build_mozzetta(car, skin, C, body, rig, bodice, stole_pts_tris=None):
    """Short white round mozzetta: smooth neck edge with a narrow standing band, smooth rolled hem with the lining on the turned
    edge, 4 soft folds growing to the hem, 5 silver buttons on the cloth, a silver embroidered border and a Seven Lamps badge."""
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    nu = MOZZETTA_NU
    phis = np.linspace(0.0, 2.0 * math.pi, nu, endpoint=False)

    kb = body.data.shape_keys.key_blocks
    old_kb = [k.value for k in kb]
    pg.reset_pose(rig)
    for k in kb[1:]:
        k.value = 0.0
    fp.arms_down(rig, 1.0)
    bpy.context.view_layer.update()

    try:
        M_down = gu.bone_mats(rig, skin.groups)
        dg = bpy.context.evaluated_depsgraph_get()
        ev_b = body.evaluated_get(dg)
        me_b = ev_b.to_mesh()
        try:
            mw_b = ev_b.matrix_world
            P_down = np.array([tuple(mw_b @ v.co) for v in me_b.vertices], float)
        finally:
            ev_b.to_mesh_clear()

        W_bod = bf.mix(bodice.cl.S, skin.Wb, bodice.cl.n)
        V_bod_down = pose_v(bodice.base[0], W_bod, M_down)
        bvh_pts = [tuple(p) for p in P_down] + [tuple(p) for p in V_bod_down]
        bvh_tris = [tuple(t) for t in skin.T] + [tuple(len(P_down) + int(k) for k in t) for t in bodice.cl.T]
        if stole_pts_tris is not None:
            V_st_down, T_st = stole_pts_tris(M_down)
            if len(V_st_down) and len(T_st):
                b0_st = len(bvh_pts)
                bvh_pts += [tuple(p) for p in V_st_down]
                bvh_tris += [tuple(b0_st + int(k) for k in t) for t in T_st]
        bvh_dressed = BVHTree.FromPolygons(bvh_pts, bvh_tris)

        G = _smooth_azimuth(_mozzetta_panel(bvh_dressed, C, nu, MOZZETTA_NV), MOZZETTA_SMOOTH_ROUNDS)
        for _ in range(MOZZETTA_OUT_ROUNDS):
            G = _smooth_rows(_smooth_azimuth(_cape_out(bvh_dressed, G, MOZZETTA_CLEAR, fix_rows=1), 2), 2)
        G = _smooth_azimuth(_cape_out(bvh_dressed, G, MOZZETTA_CLEAR, fix_rows=0), 2)

        # Narrow standing band round the neck: vertical rows stacked above the collar line
        band = [G[:, 0] + np.array((0.0, 0.0, MOZZETTA_BAND_H * (k + 1) / MOZZETTA_BAND_ROWS)) for k in range(MOZZETTA_BAND_ROWS)]
        G = np.concatenate([np.stack(band[::-1], 1), G], 1)
        nv = G.shape[1]
        j_b = MOZZETTA_BAND_ROWS            # first row below the band

        # Soft radial folds (growing toward the hem) + subtle center-front overlap ridge for the button placket
        G_pad = np.concatenate([G[-1:], G, G[:1]], axis=0)
        N = gu.grid_normals(G_pad)[1:-1]
        axis_xy = np.array((0.0, MOZZETTA_AXIS_Y, 0.0))
        if ((G[:, -2, :2] - axis_xy[:2]) * N[:, -2, :2]).sum() < 0.0:
            N = -N

        phi_g, v_g = np.meshgrid(phis, np.linspace(0.0, 1.0, nv), indexing="ij")
        ang_front = np.minimum(phi_g, 2.0 * math.pi - phi_g)
        placket_w = 1.0 - sst(0.0, 0.16, ang_front)
        fold_fade = (sst(0.10, 0.95, v_g) ** 1.3) * (1.0 - placket_w)
        c_wave = np.cos(MOZZETTA_FOLD_WAVES * phi_g)
        G = G + N * (MOZZETTA_FOLD_AMP * fold_fade * (0.35 + 0.65 * c_wave) + MOZZETTA_PLACKET_LIFT * placket_w * sst(0.05, 0.25, v_g))[:, :, None]
        G[:, -1, 2] -= MOZZETTA_HEM_WAVE * fold_fade[:, -1] * c_wave[:, -1]
        G = _smooth_azimuth(_cape_out(bvh_dressed, G, MOZZETTA_CLEAR, fix_rows=0), 2)

        # Symmetrize X=0 cleanly (column i <-> (nu - i) % nu)
        sym_idx = [(-i) % nu for i in range(nu)]
        G[:, :, 0] = 0.5 * (G[:, :, 0] - G[sym_idx, :, 0])
        G[:, :, 1:] = 0.5 * (G[:, :, 1:] + G[sym_idx, :, 1:])

        G_pad = np.concatenate([G[-1:], G, G[:1]], axis=0)
        N = gu.grid_normals(G_pad)[1:-1]
        if ((G[:, -2, :2] - axis_xy[:2]) * N[:, -2, :2]).sum() < 0.0:
            N = -N

        # Build watertight 2-sided shell with 2.5 mm semicircular rolled neck and bottom hem edges
        G_in = G - N * MOZZETTA_THICK
        r_hem = 0.5 * MOZZETTA_THICK
        M_0 = 0.5 * (G[:, 0] + G_in[:, 0])
        M_1 = 0.5 * (G[:, -1] + G_in[:, -1])

        def _out_tan(edge_dir, n_row):
            d = edge_dir - n_row * (edge_dir * n_row).sum(1)[:, None]
            return d / np.maximum(np.linalg.norm(d, axis=1), 1e-12)[:, None]

        dv_0 = _out_tan(G[:, 0] - G[:, 1], N[:, 0])
        dv_1 = _out_tan(G[:, -1] - G[:, -2], N[:, -1])
        angs_bot = np.linspace(0.5 * math.pi, -0.5 * math.pi, MOZZETTA_ROLL_STEPS + 1)[1:-1]
        angs_top = np.linspace(-0.5 * math.pi, 0.5 * math.pi, MOZZETTA_ROLL_STEPS + 1)[1:-1]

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
        top_start = in_start + nv - 1
        idx = lambda i, k: (i % nu) * n_r + (k % n_r)  # noqa: E731
        faces = []
        for i in range(nu):
            for k in range(n_r):
                q = (idx(i, k), idx(i + 1, k), idx(i + 1, k + 1), idx(i, k + 1))
                lining = (in_start <= k < top_start or nv + n_mid - MOZZETTA_ROLL_LINING <= k < in_start
                          or top_start <= k < top_start + MOZZETTA_ROLL_LINING)
                faces.append((q, SILK if lining else LINEN))
        V_sh = G_ring.reshape(-1, 3)
        Nn_sh = N_ring.reshape(-1, 3)
        faces = gr_outward(faces, V_sh, Nn_sh)

        # Nearest weights on posed arms_down skin: cap UpperArm on shoulder tops, fold Hand/Finger/Bust/Leg into UpperChest
        W_grid = cl.nearest_weights(skin, P_down, G.reshape(-1, 3)).reshape(nu, nv, -1)
        uc_i = skin.groups.index("UpperChest")
        lu_i = skin.groups.index("LeftUpperArm")
        ru_i = skin.groups.index("RightUpperArm")
        for gi, gname in enumerate(skin.groups):
            if any(tok in gname for tok in ("Hand", "Bust", "Thumb", "Index", "Middle", "Ring", "Little", "Leg", "Hips", "LowerArm")):
                target_i = lu_i if ("LeftLowerArm" in gname) else (ru_i if ("RightLowerArm" in gname) else uc_i)
                W_grid[:, :, target_i] += W_grid[:, :, gi]
                W_grid[:, :, gi] = 0.0
        sh_cap = MOZZETTA_ARM_W_MAX * (np.abs(np.sin(phi_g)) ** 1.4) * sst(0.15, 0.55, v_g)
        for arm_i in (lu_i, ru_i):
            excess = np.maximum(0.0, W_grid[:, :, arm_i] - sh_cap)
            W_grid[:, :, arm_i] -= excess
            W_grid[:, :, uc_i] += excess
        for _ in range(MOZZETTA_WEIGHT_SMOOTH):
            W_pad = np.concatenate([W_grid[-1:], W_grid, W_grid[:1]], axis=0)
            W_grid[:, 1:-1] = 0.5 * W_grid[:, 1:-1] + 0.125 * (
                W_pad[:-2, 1:-1] + W_pad[2:, 1:-1] + W_grid[:, :-2] + W_grid[:, 2:]
            )
        mirror_idx = [skin.groups.index(
            gn.replace("Left", "Right") if "Left" in gn else (gn.replace("Right", "Left") if "Right" in gn else gn)
        ) for gn in skin.groups]
        W_grid = 0.5 * (W_grid + W_grid[sym_idx][:, :, mirror_idx])
        W_grid /= np.maximum(W_grid.sum(2), 1e-9)[:, :, None]

        node_j = np.array(
            list(range(nv)) + [nv - 1] * n_mid + list(range(nv - 1, -1, -1)) + [0] * n_mid,
            dtype=int,
        )
        node_idx = (np.arange(nu)[:, None] * nv + node_j[None, :]).ravel()
        W_sh = W_grid.reshape(-1, len(skin.groups))[node_idx]

        # Arc length down every column from the band bottom, and the grid the flat embroidery rides on
        S = np.concatenate([np.zeros((nu, 1)), np.cumsum(np.linalg.norm(np.diff(G[:, j_b:], axis=1), axis=2), axis=1)], 1)
        s_hem = S[:, -1]

        # 5 small silver buttons sewn along front center (phi = 0, i = 0), every one entirely on the cloth
        s_btns = np.linspace(MOZZETTA_BTN_PAD[0], float(s_hem[0]) - MOZZETTA_BTN_PAD[1], MOZZETTA_BUTTONS)
        btn_parts = []
        for s_b in s_btns:
            pb, nb = _grid_at(G, N, S, j_b, 0.0, float(s_b))
            wb = W_grid[0, j_b + int(np.argmin(np.abs(S[0] - s_b)))]
            bv, bf_ = at_frame(button_solid(MOZZETTA_BTN_R, MOZZETTA_BTN_H, SILVER), frame_at(nb), pb + nb * MOZZETTA_BTN_SINK)
            btn_parts.append((pb, bv, bf_, wb))

        # Silver embroidered border sewn flat along the hem (leaf-and-flame canvas, u along the hem, v up the border)
        m_b = nu + 1
        rows_b, uv_b, W_b_nodes = [], [], []
        ring_lo = np.array([_grid_at(G, N, S, j_b, float(i), float(s_hem[i % nu]) - MOZZETTA_BORDER_OFF) for i in range(m_b)], dtype=object)
        arc_u = np.concatenate([[0.0], np.cumsum([np.linalg.norm(ring_lo[i + 1][0] - ring_lo[i][0]) for i in range(m_b - 1)])])
        for off_s, off_n, v_uv in ((MOZZETTA_BORDER_OFF, MOZZETTA_TRIM_SINK, 0.04),
                                   (MOZZETTA_BORDER_OFF + MOZZETTA_BORDER_H, MOZZETTA_TRIM_SINK, 0.96),
                                   (MOZZETTA_BORDER_OFF + MOZZETTA_BORDER_H, MOZZETTA_TRIM_T, 0.96),
                                   (MOZZETTA_BORDER_OFF, MOZZETTA_TRIM_T, 0.04)):
            pts = [_grid_at(G, N, S, j_b, float(i), float(s_hem[i % nu]) - off_s) for i in range(m_b)]
            rows_b.append([p + n * off_n for p, n in pts])
            uv_b.append([(arc_u[i] / MOZZETTA_BORDER_CANVAS[0], v_uv, 0.0) for i in range(m_b)])
        nrm_b = np.array([n for _, n in ring_lo])
        V_bd, F_bd, UV_bd = _flat_loop(np.array(rows_b), True, MOZ_BORDER, np.array(uv_b), nrm_b)
        W_bd = np.array([W_grid[i % nu, int(np.clip(round(float(np.interp(s_hem[i % nu] - (MOZZETTA_BORDER_OFF + 0.5 * MOZZETTA_BORDER_H),
                                                                         S[i % nu], np.arange(S.shape[1])))) + j_b, 0, nv - 1))]
                         for r in range(4) for i in range(m_b)])

        # Seven Lamps badge: a round patch of 10 cm sewn on the middle of the back, between the neck band and the border
        i_c = nu // 2
        s_top = MOZZETTA_BADGE_GAP
        s_bot = float(s_hem[i_c]) - MOZZETTA_BORDER_OFF - MOZZETTA_BORDER_H - MOZZETTA_BADGE_GAP
        s_c = 0.5 * (s_top + s_bot)
        R_b = min(MOZZETTA_BADGE_R, 0.5 * (s_bot - s_top))
        p_c, _ = _grid_at(G, N, S, j_b, float(i_c), s_c)
        r_row = float(np.hypot(*(p_c[:2] - axis_xy[:2])))
        d_phi = 2.0 * math.pi / nu
        n_rho, n_th = MOZZETTA_BADGE_N // 2, 36
        bd_V, bd_UV, bd_N, bd_W = [], [], [], []

        def _badge_pt(rho, th, off_n):
            i_f = i_c + rho * math.cos(th) / r_row / d_phi
            p, n_ = _grid_at(G, N, S, j_b, i_f, s_c - rho * math.sin(th))
            return p + n_ * off_n, n_

        c_p, c_n = _badge_pt(0.0, 0.0, MOZZETTA_TRIM_T)
        bd_V.append(c_p)
        bd_N.append(c_n)
        bd_UV.append((0.5, 0.5, 0.0))
        for k in range(1, n_rho + 1):
            rho = R_b * k / n_rho
            for m in range(n_th):
                th = 2.0 * math.pi * m / n_th
                p, n_ = _badge_pt(rho, th, MOZZETTA_TRIM_T)
                bd_V.append(p)
                bd_N.append(n_)
                bd_UV.append((0.5 + rho * math.cos(th) / MOZZETTA_BADGE_CANVAS, 0.5 + rho * math.sin(th) / MOZZETTA_BADGE_CANVAS, 0.0))
        for m in range(n_th):
            th = 2.0 * math.pi * m / n_th
            p, n_ = _badge_pt(R_b, th, MOZZETTA_TRIM_SINK)
            bd_V.append(p)
            bd_N.append(-n_)
            bd_UV.append((0.5 + R_b * math.cos(th) / MOZZETTA_BADGE_CANVAS, 0.5 + R_b * math.sin(th) / MOZZETTA_BADGE_CANVAS, 0.0))
        bd_F = [((0, 1 + m, 1 + (m + 1) % n_th), MOZ_EMBLEM) for m in range(n_th)]
        for k in range(n_rho - 1):
            a0, b0 = 1 + k * n_th, 1 + (k + 1) * n_th
            bd_F += [((a0 + m, b0 + m, b0 + (m + 1) % n_th, a0 + (m + 1) % n_th), MOZ_EMBLEM) for m in range(n_th)]
        a0, w0 = 1 + (n_rho - 1) * n_th, 1 + n_rho * n_th
        bd_F += [((a0 + m, w0 + m, w0 + (m + 1) % n_th, a0 + (m + 1) % n_th), MOZ_EMBLEM) for m in range(n_th)]
        bd_V, bd_N, bd_UV = np.array(bd_V), np.array(bd_N), np.array(bd_UV)
        bd_F = gr_outward(bd_F, bd_V, bd_N)
        bd_W = np.tile(W_grid[i_c, j_b + int(np.argmin(np.abs(S[i_c] - s_c)))], (len(bd_V), 1))

        # Unpose mozzetta, buttons, border and badge from arms_down back to T-pose
        V_rest = gu.unpose(V_sh, W_sh, M_down)
        m0 = len(car.V)
        car.put(V_rest, faces, W_sh)
        car.part_ranges.append((m0, len(car.V), "mozzetta"))

        b0 = len(car.V)
        for pb, bv, bf_, wb in btn_parts:
            bv_rest = gu.unpose(bv, np.tile(wb, (len(bv), 1)), M_down)
            pb_rest = gu.unpose(pb[None], wb[None], M_down)[0]
            solid(car, (bv_rest, bf_), wb, pb_rest)
        car.part_ranges.append((b0, len(car.V), "mozzetta_buttons"))

        t0 = len(car.V)
        car.put(gu.unpose(V_bd, W_bd, M_down), F_bd, W_bd, uv=UV_bd)
        car.put(gu.unpose(bd_V, bd_W, M_down), bd_F, bd_W, uv=bd_UV)
        car.part_ranges.append((t0, len(car.V), "mozzetta_trim"))
    finally:
        pg.reset_pose(rig)
        for k, v in zip(kb, old_kb):
            k.value = v
        bpy.context.view_layer.update()


# ------------------------------------------------------------------ sleeves & armlets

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
    """Sleeves: detached dyed linen with a silver metal top band, white turns and white 4 cm cuffs with a silver thread line (base),
    none with silver armlets, or white bell with a white thread-lined edge."""
    mode = cfg["sleeves"]
    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    if not hasattr(car, "part_map"):
        car.part_map = {}
    slv0 = len(car.V)

    if mode == "none":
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
            V, F, _ = gu.shell(G, N, ARMLET_THICK, SILVER, closed=True, inner=99)
            Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
            W = np.tile(group_w(skin, **{("Left" if side > 0 else "Right") + "UpperArm": 1.0}), (len(V), 1))
            a0 = len(car.V)
            car.put(V, gr_outward(F, V, Nn), W)
            car.part_ranges.append((a0, len(car.V), "armlet_L" if side > 0 else "armlet_R"))
        return

    is_detached = mode == "detached"
    mat_body = DYED_SLOTS[cfg["colour"]] if is_detached else LINEN
    xb, xc = E[0] + SLEEVE_FLARE_START, H[0] - SLEEVE_END_IN
    top_band = is_detached
    if is_detached:
        xa = lerp(U[0], E[0], SLEEVE_DETACHED_T)
        cuff_len = SLEEVE_CUFF_LEN
        x_c0 = xc - cuff_len
        cuff_rows = [x_c0, x_c0 + SLEEVE_THREAD_OFF, x_c0 + SLEEVE_THREAD_OFF + SLEEVE_THREAD_W,
                     0.5 * (x_c0 + SLEEVE_THREAD_OFF + SLEEVE_THREAD_W + xc), xc]
        t0 = xa + SLEEVE_BAND_METAL
        xs = np.concatenate([
            [xa, t0, t0 + SLEEVE_THREAD_OFF, t0 + SLEEVE_THREAD_OFF + SLEEVE_THREAD_W, xa + SLEEVE_BAND_LEN],
            np.linspace(xa + SLEEVE_BAND_LEN, xb, 6, endpoint=False)[1:],
            np.linspace(xb, x_c0, SLEEVE_ROWS - 12, endpoint=False),
            cuff_rows,
        ])
        cuff_j0 = len(xs) - len(cuff_rows)
        strip_mat = {0: SILVER, 1: LINEN, 2: SILVER_TRIM, 3: LINEN,
                     cuff_j0: LINEN, cuff_j0 + 1: SILVER_TRIM, cuff_j0 + 2: LINEN, cuff_j0 + 3: LINEN}
        flare_spec = SLEEVE_DETACHED_BELL
    else:
        # Bell sleeve: white linen with silver trim band ONLY at the wrist edge
        xa = U[0] + SLEEVE_START
        cuff_len = SLEEVE_BELL_EDGE_LEN
        x_c0 = xc - cuff_len
        cuff_rows = [x_c0, x_c0 + SLEEVE_THREAD_OFF, x_c0 + SLEEVE_THREAD_OFF + SLEEVE_THREAD_W, xc]
        xs = np.concatenate([
            np.linspace(xa, xb, 9, endpoint=False),
            np.linspace(xb, x_c0, SLEEVE_ROWS - 11, endpoint=False),
            cuff_rows,
        ])
        cuff_j0 = len(xs) - len(cuff_rows)
        strip_mat = {cuff_j0: LINEN, cuff_j0 + 1: SILVER_TRIM, cuff_j0 + 2: LINEN}
        flare_spec = SLEEVE_BELL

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
                cuff_lift = SLEEVE_CUFF_LIFT * float(sst(xc - cuff_len - 0.004, xc - cuff_len + 0.006, x)) if is_detached else 0.0
                wrist_roll = SLEEVE_WRIST_ROLL * float(sst(xc - SLEEVE_WRIST_ROLL_W, xc, x))
                bell = (s ** 1.40) * (flare_spec[0] + flare_spec[1] * outer)
                wave = 0.5 + 0.5 * math.sin(SLEEVE_BELL_FOLDS * f + side * SLEEVE_BELL_PHASE + side * SLEEVE_BELL_TWIST * s)
                fold_scale = 0.35 if is_detached else 1.0
                fold = fold_scale * SLEEVE_BELL_FOLD * (s ** 1.10) * lerp(SLEEVE_BELL_OUTER_MIN, 1.0, outer) * (wave ** SLEEVE_BELL_FOLD_POW)
                G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * (R[i, j] + tuck + band_lift + cuff_lift + wrist_roll + bell + fold)
                free_grid[i, j] = float(sst(0.18, 0.90, s)) * (0.35 if is_detached else 1.0)
        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - A[None]) * N).sum() < 0:
            N = -N
        G_in = G - N * thick_row[None, :, None]
        V = np.vstack([G.reshape(-1, 3), G_in.reshape(-1, 3)])
        o = SLEEVE_N * nv
        idx = lambda i, j: (i % SLEEVE_N) * nv + j  # noqa: E731
        F = []
        for i in range(SLEEVE_N):
            for j in range(nv - 1):
                q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                F.append((q, strip_mat.get(j, mat_body)))
                if j >= cuff_j0 - 2:
                    F.append((tuple(o + k for k in q[::-1]), SILK))
        Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
        F = gr_outward(F, V, Nn)
        for i in range(SLEEVE_N):
            q_top = (idx(i, 0), idx(i + 1, 0), o + idx(i + 1, 0), o + idx(i, 0))
            d_top = G[i, 0] - G[i, 1]
            if np.cross(V[q_top[1]] - V[q_top[0]], V[q_top[2]] - V[q_top[0]]) @ d_top < 0:
                q_top = q_top[::-1]
            F.append((q_top, SILVER if top_band else mat_body))
            q_bot = (idx(i, nv - 1), idx(i + 1, nv - 1), o + idx(i + 1, nv - 1), o + idx(i, nv - 1))
            d_bot = G[i, nv - 1] - G[i, nv - 2]
            if np.cross(V[q_bot[1]] - V[q_bot[0]], V[q_bot[2]] - V[q_bot[0]]) @ d_bot < 0:
                q_bot = q_bot[::-1]
            F.append((q_bot, LINEN))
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
                if old < o and (old % o) % nv <= 1:
                    car.part_map[b_slv + mp[old]] = band_tag
    if len(car.V) > slv0:
        car.part_ranges.append((slv0, len(car.V), "sleeves"))


# ------------------------------------------------------------------ white stole (hanging under mozzetta / on dress to mid-thigh)

def skirt_extra(t, drop, edge_fade=1.0, crest=False):
    """Radial distance (m) of the skirt cloth over its hull at angle t and drop m under the skirt top: ease, flare and the soft folds
    (flat over the hips so what hangs there lies on it; crest: the fold at its full depth)."""
    flat = float(sst(SKIRT_HIP_FLAT[1], SKIRT_HIP_FLAT[1] + SKIRT_HIP_FLAT[2], abs(abs(math.remainder(t, 2.0 * math.pi)) - SKIRT_HIP_FLAT[0])))
    fold = 1.0 if crest else 0.5 + 0.5 * math.cos(SKIRT_FOLDS * t)
    return (lerp(SKIRT_EASE[0], SKIRT_EASE[1], float(sst(0.03, 0.09, drop))) + SKIRT_FLARE * drop
            + SKIRT_FOLD_AMP * float(sst(0.025, 0.18, drop)) * edge_fade * fold * flat)


SKIRT_SURFACE = {"bvh": None}                   # BVH of the built skirt cloth: the legs are built first so hangings rest on it, not on its estimate


def set_skirt_surface(legs_ob):
    """Remember the skirt cloth of the built legs piece (rest shape) for skirt_r."""
    me = legs_ob.data
    part = np.zeros(len(me.vertices), dtype=np.float32)
    me.attributes["parte"].data.foreach_get("value", part)
    is_skirt = np.round(part).astype(int) == PART_ID["skirt"]
    V = np.array([v.co for v in me.vertices])
    me.calc_loop_triangles()
    tris = [tuple(t.vertices) for t in me.loop_triangles if is_skirt[list(t.vertices)].all()]
    SKIRT_SURFACE["bvh"] = BVHTree.FromPolygons([tuple(p) for p in V], tris)


def skirt_r(hm, t, z, crest=False):
    """Radius of the skirt surface round the hips' axis at angle t (0 front, + her left) and height z: the built cloth when the legs
    exist, else the estimate from the chest's hull map."""
    bvh = SKIRT_SURFACE["bvh"]
    if bvh is not None:
        ax = hm[0]
        d = np.array((math.sin(t), -math.cos(t)))
        hit = bvh.ray_cast(Vector((ax[0] + SKIRT_PROBE_R * d[0], ax[1] + SKIRT_PROBE_R * d[1], z)), Vector((-d[0], -d[1], 0.0)), SKIRT_PROBE_R)
        if hit[0] is not None:
            return float(math.hypot(hit[0].x - ax[0], hit[0].y - ax[1]))
    return radius(hm, t, z) + SKIRT_YOKE_EASE + skirt_extra(t, max(0.0, SKIRT_TOP - z), crest=crest)


def _stole_zs(C):
    return np.linspace(float(C.B["Neck"][2]) - STOLE_TOP_DROP, STOLE_BOT_Z, STOLE_ROWS)


def _stole_off(zs):
    """How far in front of the front-most skin/bodice each stole row stands: ease above the belt, over the belt, then over the skirt's fold crests."""
    drop = np.maximum(SKIRT_TOP - zs, 0.0)
    low = np.array([SKIRT_YOKE_EASE + skirt_extra(0.0, d, crest=True) + STOLE_SKIRT_GAP for d in drop])
    low = np.maximum(low, (BELT["t"] + BELT["ease"] + STOLE_BELT_GAP) * (1.0 - sst(BELT["z"] + 0.5 * BELT["w"], BELT["z"] + 0.5 * BELT["w"] + 0.010, zs)))
    return lerp(low, STOLE_EASE_TOP, sst(BELT["z"] + 0.5 * BELT["w"] + 0.004, BELT["z"] + 0.5 * BELT["w"] + 0.020, zs))


def _stole_front_y(skin, P, G, T_bod, xs, zs):
    """Bridged front y (rows x cols) of the stole: the front-most skin or bodice minus the offset, closing in down the body by at
    most STOLE_CLOSE per metre (bridges over the bust from its apex, never follows the under-bust curve)."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in P] + [tuple(p) for p in G],
                               [tuple(t) for t in skin.T] + [tuple(int(v) + len(P) for v in t) for t in T_bod])
    y_t = np.zeros((len(zs), len(xs)))
    for j, z in enumerate(zs):
        for i, x in enumerate(xs):
            hit = bvh.ray_cast(Vector((float(x), -STOLE_HULL_REACH, float(z))), Vector((0.0, 1.0, 0.0)), 2.0 * STOLE_HULL_REACH)
            y_t[j, i] = hit[0].y if hit[0] is not None else (y_t[j - 1, i] if j else 0.0)
    y_t -= _stole_off(zs)[:, None]
    y_b = y_t.copy()
    for j in range(1, len(zs)):
        y_b[j] = np.minimum(y_t[j], y_b[j - 1] + STOLE_CLOSE * (zs[j - 1] - zs[j]))
    for _ in range(STOLE_SMOOTH):
        y_b[1:-1] = 0.25 * y_b[:-2] + 0.5 * y_b[1:-1] + 0.25 * y_b[2:]
    return np.minimum(y_b, y_t)


def stole_parts(C, skin, bodice, hm):
    """White liturgical stole: one band per side from the neck under the mozzetta, bridging the bust and hanging as its own sheet
    over the belt to a straight cut at mid-thigh with a short silver fringe and the Seven Lamps emblem; silver edges."""
    zs = _stole_zs(C)
    nv_s = len(zs)
    z_belt_top = BELT["z"] + 0.004
    u_cols = np.linspace(-1.0, 1.0, STOLE_NU)
    gi = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    sheets, posed = [], []
    for side in (1, -1):
        xs = side * STOLE_X + u_cols * 0.5 * STOLE_W
        y0 = _stole_front_y(skin, skin.P0, bodice.base[0], bodice.cl.T, xs, zs)
        V = np.zeros((STOLE_NU, nv_s, 3))
        for i in range(STOLE_NU):
            V[i, :, 0], V[i, :, 1], V[i, :, 2] = xs[i], y0[:, i], zs
        N = gu.grid_normals(V)
        if (N[..., 1]).sum() > 0:
            N = -N
        Vs, Fs, _ = gu.shell(V, N, STOLE_THICK, EM_STOLE, closed=False, inner=99)
        o = STOLE_NU * nv_s
        faces = []
        for q, m in Fs:
            inner = [k >= o for k in q]
            if max((k % o) % nv_s for k in q) == 0 and any(inner):
                continue
            faces.append((q, SILK if all(inner) else (EM_STOLE if not any(inner) else SILVER_TRIM)))
        faces = gr_outward(faces, Vs, np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)]))

        # Short silver fringe: flat strands hanging from behind the straight cut, both faces
        fx = np.linspace(-0.5 * STOLE_W + 0.5 * STOLE_FRINGE_W + 0.002, 0.5 * STOLE_W - 0.5 * STOLE_FRINGE_W - 0.002, STOLE_FRINGE_N)
        yb = y0[-1, STOLE_NU // 2] - 0.5 * STOLE_THICK
        fv, ff, f_src = [], [], []
        for x_f in fx:
            i_f = int(np.argmin(np.abs(xs - (side * STOLE_X + x_f))))
            b = len(Vs) + len(fv)
            for dx, dz in ((-0.5, STOLE_FRINGE_SINK), (0.5, STOLE_FRINGE_SINK), (0.5, -STOLE_FRINGE_LEN), (-0.5, -STOLE_FRINGE_LEN)):
                fv.append((side * STOLE_X + x_f + dx * STOLE_FRINGE_W, yb, STOLE_BOT_Z + dz))
                f_src.append(i_f * nv_s + nv_s - 1)
            ff += [((b, b + 1, b + 2, b + 3), SILVER_TRIM), ((b + 3, b + 2, b + 1, b), SILVER_TRIM)]
        Vs_all = np.vstack([Vs, np.array(fv)])
        faces = faces + ff
        src = np.concatenate([np.tile(np.arange(o), 2), np.array(f_src)])

        # canvas coordinates: u across, v up from the cut edge (the fringe has none)
        uv = np.full((len(Vs_all), 3), -9.0)
        uvg = np.stack([np.repeat(0.5 + 0.5 * u_cols, nv_s), np.tile((zs - STOLE_BOT_Z) / STOLE_CANVAS[1], STOLE_NU), np.zeros(o)], 1)
        uv[:o] = uvg

        z_all = Vs_all[:, 2]
        free = sst(0.03, 0.22, z_belt_top - z_all)
        ramp = sst(0.0, 0.11, min(C.B["UpperLeg"][2], z_belt_top - 0.025) - z_all)
        T_all = np.arctan2(Vs_all[:, 0], -(Vs_all[:, 1] + C.M["hipf"]))
        share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_all)) / 2.0) * ramp
        leg_k = 1.0 if side > 0 else 0.0

        def weights(A, ramp=ramp, share=share, leg_k=leg_k):
            W = A * (1.0 - ramp)[:, None]
            W[:, gi["Hips"]] += ramp - share
            W[:, gi["LeftUpperLeg"]] += share * leg_k
            W[:, gi["RightUpperLeg"]] += share * (1.0 - leg_k)
            return W

        def shell(P, G_, xs=xs, y0=y0, src=src):
            d = (_stole_front_y(skin, P, G_, bodice.cl.T, xs, zs) - y0).T.ravel()
            return np.stack([np.zeros(len(src)), d[src], np.zeros(len(src))], 1)

        F = cj.Free(bodice, Vs_all, faces, free=free)
        F.W = weights
        F.shell = shell
        F.uv = uv
        F.colgante_ranges = [(0, len(Vs_all), 3.0)]
        F.part_tag = "stole"
        sheets.append(F)

        up = np.flatnonzero(Vs_all[:o, 2] > STOLE_POSED_Z0)
        remap = -np.ones(len(Vs_all), int)
        remap[up] = np.arange(len(up))
        quads = [q for q, _ in faces if max(q) < o]
        t_up = remap[np.array([(q[0], q[1], q[2]) for q in quads] + [(q[0], q[2], q[3]) for q in quads], int)]
        posed.append((Vs_all[up], cl.nearest_weights(skin, skin.P0, Vs_all[up]), t_up[(t_up >= 0).all(1)]))

    def upper_stole_posed(M_pose):
        """The stole above STOLE_POSED_Z0 posed by M_pose: (vertices, triangles) for the mozzetta's clearance."""
        V_out, T_out, base = [], [], 0
        for V_u, W_u, T_u in posed:
            V_out.append(pose_v(V_u, W_u, M_pose))
            T_out.append(T_u + base)
            base += len(V_u)
        return np.vstack(V_out), np.vstack(T_out)

    return sheets, upper_stole_posed


# ------------------------------------------------------------------ waist belt & carry (pouch + scroll case / censer / book)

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
    """Waist belt, silver buckle, pouch, and scroll case anchored onto live bodice/skin across all body keys."""

    def __init__(self, bodice, ghost, skin, C):
        super().__init__(bodice)
        self.ghost = ghost
        self.skin = skin
        self.C = C
        torso_mask = (skin.wleg[skin.T] < 0.65).any(1) & (
            (skin.warm[skin.T] < 0.65).any(1) | (np.abs(skin.P0[skin.T][:, :, 0]) < BELT_HIP_SKIN_X).all(1)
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
        self._hip_hangs = []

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

    def add_curve_solid(self, loop_idx, k_station, part, n_offset, W_pt, tag, conform_loop=False):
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
        self._curve_solids.append((loop_idx, int(k_station), np.asarray(V_loc, float), float(n_offset), bool(conform_loop), vs, ve))
        return vs, ve

    def add_hip_hang(self, pt_belt, pt_ref, tilt, ref_local, strap_end, part_full, item_tags, strap_tag, W_item, W_strap, colg_tag,
                     strap_dx_pair, strap_w, strap_off, item_d_ref):
        """Hang a pouch or scroll case from two straps sewn onto the waist belt with its back lying on the skirt: pt_ref is where its
        back point ref_local touches the skirt, tilt the lean of the skirt cone there, strap_end the local point the straps reach."""
        bind_b = self._bind(pt_belt, order=("bod", "skn"))
        bind_r = self._bind(pt_ref, order=("bod", "skn"))
        V_loc, F_loc = part_full
        vs = len(self.v)
        for _ in range(len(V_loc)):
            self.v.append((0, 0.0, 0.0, 0.0))
        ve = len(self.v)
        ref = tuple(range(vs, ve))
        for q, m in F_loc:
            self.f.append((tuple(vs + idx for idx in q), m, ref, True))
        for a_t, b_t, ptag in item_tags:
            self.part_ranges.append((vs + a_t, vs + b_t, ptag))
        self._W_blocks.append(np.tile(W_item, (len(V_loc), 1)))

        ref_local = np.asarray(ref_local, float)
        strap_end = np.asarray(strap_end, float)
        p_b0, p_r0 = np.asarray(pt_belt, float), np.asarray(pt_ref, float)
        d0 = unit(np.array((p_r0[0], p_r0[1] + self.C.M["hipf"], 0.0)))
        B0 = _cone_frame(d0, tilt)
        strap_blocks = []
        for dx in strap_dx_pair:
            st_v0, st_n0 = self._strap_verts(p_b0, p_r0, d0, B0, dx, strap_off, strap_w, ref_local, strap_end)
            st_f_raw = []
            for k in range(5):
                a0, b0 = 4 * k, 4 * (k + 1)
                for q in ((a0 + 2, a0 + 3, b0 + 3, b0 + 2), (a0 + 1, a0 + 2, b0 + 2, b0 + 1), (a0, a0 + 3, b0 + 3, b0)):
                    st_f_raw.append((q, EDGE))
            st_f_out = gr_outward(st_f_raw, st_v0, st_n0)
            svs = len(self.v)
            for _ in range(len(st_v0)):
                self.v.append((0, 0.0, 0.0, 0.0))
            sve = len(self.v)
            sref = tuple(range(svs, sve))
            for q, m in st_f_out:
                self.f.append((tuple(svs + idx for idx in q), m, sref, True))
            self.part_ranges.append((svs, sve, strap_tag))
            self._W_blocks.append(np.tile(W_strap, (len(st_v0), 1)))
            strap_blocks.append((float(dx), svs))
        self.colgante_ranges.append((vs, len(self.v), float(colg_tag)))
        self._hip_hangs.append((bind_b, bind_r, float(tilt), ref_local, strap_end, float(strap_off), float(strap_w),
                                np.asarray(V_loc, float), vs, ve, strap_blocks))

    @staticmethod
    def _strap_verts(p_b, p_r, d_r, B, dx, strap_off, strap_w, ref_local, strap_end):
        """One belt-loop strap: 6 stations from the belt surface to the item's strap point, 4 vertices each; plus their outward normals."""
        side, nrm = B[:, 0], B[:, 2]
        p_a = p_b + side * dx + d_r * strap_off
        p_s = p_r + B @ (strap_end + np.array((dx, 0.0, 0.0)) - ref_local) + B[:, 1] * 0.004
        stations = np.array([lerp(p_a, p_s, u) for u in np.linspace(0.0, 1.0, 6)])
        V = np.array([kp + side * d_x + nrm * d_n for kp in stations
                      for d_x, d_n in ((-0.5 * strap_w, -0.0005), (0.5 * strap_w, -0.0005), (0.5 * strap_w, 0.0024), (-0.5 * strap_w, 0.0024))])
        return V, np.tile(nrm, (len(V), 1))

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
                loc, _, fi, _ = bvh.find_nearest(Vector(pt), 0.025)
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
            for k in range(m):
                tan = unit(pts[(k + 1) % m] - pts[k - 1])
                if up_axis:
                    n = unit(nrms[k])
                    b = unit(np.array((0.0, 0.0, 1.0)) - n * float(n[2]))
                else:
                    n = unit(nrms[k] - tan * float(nrms[k] @ tan))
                    b = unit(np.cross(n, tan))
                frames.append((pts[k], tan, b, n))
                for r_i, (by, bz) in enumerate(prof_2d):
                    V_out[vs + k * n_p + r_i] = pts[k] + b * float(by) + n * float(bz)
            loop_frames.append(frames)

        for loop_idx, ks, V_loc, n_off, conform_loop, vs, ve in self._curve_solids:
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
                    k0 = max(0, min(m_l - 1, int(np.searchsorted(s_cum, sq, side="right") - 1)))
                    k1 = (k0 + 1) % m_l
                    f_s = (sq - s_cum[k0]) / max(seg[k0], 1e-9)
                    p_s = lerp(pts_l[k0], pts_l[k1], f_s)
                    b_s = unit(lerp(bs_l[k0], bs_l[k1], f_s))
                    n_s = unit(lerp(ns_l[k0], ns_l[k1], f_s))
                    Vp[vi] = p_s + b_s * float(ly) + n_s * (n_off + float(lz))
                V_out[vs:ve] = Vp
            else:
                tan_p = unit(tan - n * float(tan @ n))
                b_p = unit(np.cross(n, tan_p))
                B = np.stack([tan_p, b_p, n], 1)
                V_out[vs:ve] = V_loc @ B.T + (pt + n * n_off)

        ax0 = np.array((0.0, -self.C.M["hipf"]))
        for bind_b, bind_r, tilt, ref_local, strap_end, strap_off, strap_w, V_loc, vs, ve, strap_blocks in self._hip_hangs:
            p_b, _ = self._eval_bind(bind_b, live)
            p_r, _ = self._eval_bind(bind_r, live)
            d_r = unit(np.array((p_r[0] - ax0[0], p_r[1] - ax0[1], 0.0)))
            B = _cone_frame(d_r, tilt)
            V_out[vs:ve] = (V_loc - ref_local) @ B.T + p_r
            for dx, svs in strap_blocks:
                st_v, _ = self._strap_verts(p_b, p_r, d_r, B, dx, strap_off, strap_w, ref_local, strap_end)
                V_out[svs:svs + len(st_v)] = st_v
        return V_out

    def weights(self, W_l):
        return self._W_all[:, :W_l.shape[1]]


def _cone_frame(d_r, tilt):
    """Columns (side, up, out) of a flat thing lying on the skirt cone where the outward horizontal direction is d_r, its lower end leaning out by tilt."""
    z = np.array((0.0, 0.0, 1.0))
    c, s = math.cos(tilt), math.sin(tilt)
    return np.stack([unit(np.cross(z, d_r)), z * c - d_r * s, d_r * c + z * s], 1)


def _medicine_pouch_solid(w, h, d):
    """Rounded brown leather medicine pouch with dark flap, silver clasp, and green herb sprig."""
    parts = []
    flat_back = lambda w_, d_, r_: rrect(w_, d_, r_) + np.array((0.0, 0.5 * (d - d_)))      # noqa: E731  every section keeps its back at z = 0
    secs = [
        (0.006, flat_back(w * 0.84, d * 0.78, 0.004)),
        (0.0, flat_back(w * 0.96, d * 0.94, 0.005)),
        (-0.55 * h, flat_back(w, d, 0.006)),
        (-0.88 * h, flat_back(w * 0.92, d * 0.88, 0.006)),
        (-h, flat_back(w * 0.58, d * 0.56, 0.004)),
    ]
    parts.append(shift(stack(secs, LEA, 1), (0.0, 0.0, 0.5 * d)))
    flap_secs = [
        (0.010, rrect(w * 0.90, d * 0.86, 0.004)),
        (0.0, rrect(w * 1.04, d * 1.06, 0.005)),
        (-0.34 * h, rrect(w * 1.04, d * 1.08, 0.005)),
        (-0.50 * h, rrect(w * 0.62, d * 1.04, 0.004)),
    ]
    parts.append(shift(stack(flap_secs, EDGE, 1), (0.0, 0.0, 0.5 * d + 0.001)))
    parts.append(shift(buckle_solid(0.013, 0.012, 0.0028, 0.0032, SILVER), (0.0, -0.44 * h, d + 0.003)))
    pouch_end = len(join(parts)[0])

    # Green herb sprig tucked under pouch flap
    sp = []
    L = POUCH_SPRIG_LEN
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
    V, F = join(parts)
    V[:, 2] -= V[:, 0] ** 2 / (2.0 * POUCH_BEND_R)
    return (V, F), pouch_end


def _scroll_case_solid():
    """Cylindrical brown leather scroll case with silver bands, dark cap collar, and cream parchment roll."""
    r, L = SCROLL_R, SCROLL_L
    parts = [
        # Main leather tube (y=0 top -> y=-L bottom)
        stack([(-L, ngon(r * 0.92, 16)), (-L + 0.008, ngon(r, 16)), (-0.006, ngon(r, 16)), (0.0, ngon(r * 0.95, 16))], LEA, 1),
        # Dark leather bottom & top reinforced collars
        stack([(-L - 0.006, ngon(r * 0.90, 16)), (-L + 0.014, ngon(r * 1.08, 16))], EDGE, 1),
        stack([(-0.018, ngon(r * 1.08, 16)), (0.004, ngon(r * 1.06, 16))], EDGE, 1),
        # Two silver band rings for hanging straps
        stack([(-0.028, ngon(r * 1.12, 16)), (-0.020, ngon(r * 1.12, 16))], SILVER, 1),
        stack([(-L + 0.026, ngon(r * 1.12, 16)), (-L + 0.034, ngon(r * 1.12, 16))], SILVER, 1),
        # Rolled cream parchment scroll peeking cleanly out of the top collar
        stack([(-0.004, ngon(r * 0.72, 14)), (0.016, ngon(r * 0.70, 14)), (0.018, ngon(r * 0.42, 14))], PAPER, 1),
    ]
    V, F = join(parts)
    # Tilt bottom slightly backward (+X_local = backward on left hip +X) and shift outward so tube rests against hip
    ct, st = math.cos(SCROLL_TILT), math.sin(SCROLL_TILT)
    R_tilt = np.array([[ct, -st, 0.0], [st, ct, 0.0], [0.0, 0.0, 1.0]])
    V = V @ R_tilt.T + np.array((0.0, 0.0, r))
    return V, F


def prayer_book():
    """Small prayer book with crimson leather cover and silver corners/bands/emblem (no gold)."""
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
        v, f = stack([(y - 0.0026, pr), (y + 0.0026, pr)], SILVER)
        v = v[:, [0, 2, 1]]
        parts.append((v, gr.face_out(f, v, v.mean(0))))
    z1 = t / 2
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        tri = np.array(((0, 0), (-0.022 * sx, 0), (-0.019 * sx, -0.004 * sy), (-0.004 * sx, -0.019 * sy), (0, -0.022 * sy)))
        o = tri + np.array((sx * (w / 2 + 0.0008), sy * (h / 2 + 0.0008)))
        parts.append(stack([(z1 - 0.0055, o), (z1 + 0.0014, o)], SILVER))
    ring = join([stack([(z1 - 0.0005, ngon(0.022, 24)), (z1 + 0.0014, ngon(0.022, 24)),
                        (z1 + 0.0014, ngon(0.0195, 24)), (z1 - 0.0005, ngon(0.0195, 24))], SILVER)])
    parts.append(ring)
    # Central silver pilgrim diamond boss on front cover
    dia_pts = np.array([(0.0, 0.012), (0.008, 0.0), (0.0, -0.012), (-0.008, 0.0)])
    parts.append(stack([(z1 - 0.0004, dia_pts), (z1 + 0.0020, dia_pts * 0.65), (z1 + 0.0028, dia_pts * 0.25)], SILVER))
    parts.append(shift(stack([(0.0, rrect(0.028, 0.013, 0.003)), (0.0020, rrect(0.026, 0.011, 0.003))], SILVER), (w / 2 - 0.012, 0, z1 - 0.0002)))
    parts.append(shift(stack([(-0.003, ngon(BOOK_RING_R, 10)), (0.003, ngon(BOOK_RING_R, 10))], SILVER, 1), (0.0, h / 2 + 0.001, 0.0)))
    return join(parts), (w, h, t)


def silver_censer():
    """Turned silver thurible/censer with glowing cool pearl band and silver finial (Custodia censer recoloured)."""
    h, r = CENSER_H, CENSER_R
    parts = [
        stack([(-h, ngon(r * 0.42, 16)), (-h + 0.008, ngon(r * 0.55, 16)), (-h + 0.016, ngon(r * 0.95, 16)), (-h * 0.52, ngon(r, 16))], SILVER, 1),
        stack([(-h * 0.52, ngon(r * 0.86, 16)), (-h * 0.42, ngon(r * 0.86, 16))], GLASS, 1),
        stack([(-h * 0.42, ngon(r, 16)), (-h * 0.24, ngon(r * 0.72, 16)), (-0.010, ngon(r * 0.30, 16)), (-0.002, ngon(0.004, 16))], SILVER, 1),
        stack([(0.0, ngon(0.0045, 10)), (0.006, ngon(0.0035, 10)), (0.011, ngon(0.0012, 10))], SILVER, 1),
    ]
    return join(parts)


def radius(hm, t, z):
    ax, zs, ts, R = hm
    return float(np.interp(math.remainder(t, 2 * math.pi), ts, R[int(np.argmin(np.abs(zs - z)))], period=2 * math.pi))


def _skirt_point(hm, t, z, lift=0.0, crest=False):
    """World point on the skirt surface at angle t and height z, lifted off it by lift plus the resting contact."""
    ax = hm[0]
    r = skirt_r(hm, t, z, crest) + SKIRT_CONTACT + lift
    return np.array((ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z))


def _cone_tilt(hm, t, z, dz=0.04):
    """Lean (rad) of the skirt surface at (t, z): how far it goes out per metre going down."""
    return math.atan((skirt_r(hm, t, z - dz) - skirt_r(hm, t, z + dz)) / (2.0 * dz))


def hip_frame(hm, t, z0, z1):
    """Point and frame (side, up, out) of a flat thing hanging against the skirt at angle t between heights z0 (top) and z1."""
    d = np.array((math.sin(t), -math.cos(t), 0.0))
    a, b = _skirt_point(hm, t, z0), _skirt_point(hm, t, z1)
    y = unit(a - b)
    x = unit(np.cross(y, d))
    return a, np.stack([x, y, np.cross(x, y)], 1)


def _belt_attach(bvh_belt, ax2, t_ang):
    """Exact point and outward normal on the waist belt at angle t_ang."""
    d = np.array((math.sin(t_ang), -math.cos(t_ang), 0.0))
    orig = Vector((ax2[0], ax2[1], BELT["z"])) + Vector(d) * 0.35
    hit = bvh_belt.ray_cast(orig, Vector(-d), 0.35)
    if hit[0] is not None:
        return np.array(hit[0]), unit(np.array(hit[1]))
    loc, n_c, _, _ = bvh_belt.find_nearest(Vector((ax2[0], ax2[1], BELT["z"])) + Vector(d) * 0.14)
    return (np.array(loc), unit(np.array(n_c))) if loc is not None else (np.array((ax2[0], ax2[1], BELT["z"])) + d * 0.14, d)


def _skirt_t_at_x(hm, x, z, rounds=3):
    """Angle on the skirt (0 front, + her left) where its surface at height z is x across."""
    t = math.asin(min(x / 0.20, 0.99))
    for _ in range(rounds):
        t = math.asin(min(x / skirt_r(hm, t, z), 0.99))
    return t


def waist_cord(car_dec, car_hang, belt_idx, pts_b, hm, skin, Wh):
    """White-and-silver twisted cord knotted over the belt at the left front; two tails with a tassel each (the first with a silver
    bead) hang over the skirt to mid-thigh and lie on the thigh when she sits."""
    kd, kc, kh = CORD_KNOT
    prof = ((0.0, 0.80), (0.35, 1.0), (0.70, 0.90), (1.0, 0.45))        # (height fraction, width fraction) of the knot
    ring = lambda f: ngon(1.0, 12) * np.array((0.5 * kd * f, 0.5 * kc * f))    # noqa: E731
    knot = [stack([(kh * h, ring(f)) for h, f in prof], LINEN)]
    for h_b in CORD_KNOT_BANDS:
        f = float(np.interp(h_b, [p[0] for p in prof], [p[1] for p in prof])) * 1.05
        knot.append(stack([(kh * h_b, ring(f)), (kh * h_b + CORD_KNOT_BAND_H, ring(f))], SILVER_TRIM))
    car_dec.add_curve_solid(belt_idx, int(np.argmin(np.where(pts_b[:, 1] < hm[0][1], np.abs(pts_b[:, 0] - CORD_X), np.inf))), join(knot), BELT["t"] + 0.0004, Wh, "cord")

    z_belt_top = BELT["z"] + 0.004
    z0 = BELT["z"] - CORD_START_DROP
    free_of = lambda V: sst(0.03, 0.22, z_belt_top - V[:, 2])               # noqa: E731
    for n_tail, (x_end, z_end) in enumerate(CORD_TAILS):
        t_end = _skirt_t_at_x(hm, x_end, z_end)
        v_len = max(int(round((z0 - z_end) / CORD_STEP)), 4)
        v_s = np.linspace(0.0, 1.0, v_len + 1)
        zs_t = lerp(z0, z_end, v_s)
        ts_t = np.array([_skirt_t_at_x(hm, x, z) for x, z in zip(lerp(CORD_X, x_end, v_s), zs_t)])
        rad = np.full(len(zs_t), CORD_R)
        bead = np.zeros(len(zs_t), bool)
        if n_tail == 0:
            k_b = int(np.argmin(np.abs(zs_t - CORD_BEAD_Z)))
            bead[k_b - 1:k_b + 2] = True
            rad[k_b - 1:k_b + 2] = CORD_BEAD_R * np.array((0.8, 1.0, 0.8))
        # head of the tassel: three more stations bulging out and closing again
        z_h = z_end - CORD_STEP * np.arange(1, 4)
        zs_t = np.concatenate([zs_t, z_h])
        ts_t = np.concatenate([ts_t, np.full(3, t_end)])
        rad = np.concatenate([rad, CORD_TASSEL_HEAD_R * np.array((0.8, 1.0, 0.55))])
        bead = np.concatenate([bead, np.zeros(3, bool)])
        P = np.array([_skirt_point(hm, t, z, CORD_R, crest=True) for t, z in zip(ts_t, zs_t)])
        r_of = lambda v, rad=rad: float(np.interp(v, np.linspace(0.0, 1.0, len(rad)), rad))      # noqa: E731
        V, F, out = gr.tube(P, r_of, CORD_SIDES, cap=False)
        F_mat = []
        for q in F:
            k, i = q[0] // CORD_SIDES, q[0] % CORD_SIDES
            m = SILVER if (bead[k] or bead[k + 1]) else (LINEN if (i + k) % CORD_SIDES < CORD_SIDES // 2 else SILVER_TRIM)
            F_mat.append((q, m))
        F_mat = gr.face_out(F_mat, V, out)
        # fringe of the tassel: flat strands fanning out below the head
        d_end = np.array((math.sin(t_end), -math.cos(t_end), 0.0))
        B = _cone_frame(d_end, _cone_tilt(hm, t_end, z_end))
        top = P[-1] - B[:, 1] * 0.5 * CORD_STEP
        sv, sf = [], []
        for k_s, x_s in enumerate(np.linspace(-1.0, 1.0, CORD_TASSEL_STRANDS)):
            b = len(V) + len(sv)
            for fx, fy in ((-0.5, 0.0), (0.5, 0.0), (0.5, -CORD_TASSEL_LEN), (-0.5, -CORD_TASSEL_LEN)):
                spread = 1.0 + CORD_TASSEL_SPREAD * (-fy / CORD_TASSEL_LEN)
                sv.append(top + B[:, 0] * (x_s * 0.5 * CORD_TASSEL_HEAD_R * 1.6 * spread + fx * CORD_TASSEL_STRAND_W) + B[:, 1] * fy)
            m = LINEN if k_s % 2 == 0 else SILVER_TRIM
            sf += [((b, b + 1, b + 2, b + 3), m), ((b + 3, b + 2, b + 1, b), m)]
        V_all = np.vstack([V, np.array(sv)])
        W_all = gr.nearest_w(skin, V_all)
        b0 = car_hang.put(V_all, F_mat + sf, W_all, free=free_of(V_all))
        car_hang.part_ranges.append((b0, b0 + len(V), "cord"))
        car_hang.part_ranges.append((b0 + len(V), b0 + len(V_all), "tassel"))
        car_hang.colgante_ranges.append((b0, b0 + len(V_all), 3.0))


def waist_belt_and_carry(car_dec, car_hang, hm, skin, C, bodice, cfg):
    """Brown leather waist belt with silver buckle + carry (pouch + scroll case / silver censer / prayer book)."""
    ax = np.array((0.0, -C.M["hipf"]))
    G_bod, T_bod = bodice.base[0], bodice.cl.T
    bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G_bod], [tuple(t) for t in T_bod])
    torso_mask = (skin.warm[skin.T] < 0.65).any(1) & (skin.wleg[skin.T] < 0.65).any(1)
    bvh_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T[torso_mask]])
    bvhs = [bvh_bod, bvh_skin]
    Wh = group_w(skin, Hips=1.0)

    # 1. Brown leather waist belt (always present) + rectangular silver buckle
    ts_b = np.linspace(-math.pi, math.pi, 96, endpoint=False)
    bw, bt, be = BELT["w"], BELT["t"], BELT["ease"]
    pts_b, nrms_b = [], []
    for t_a in ts_b:
        p, n = _trace_hull_point(bvhs, ax, BELT["z"], float(t_a))
        pts_b.append(p + n * be)
        nrms_b.append(n)
    pts_b, nrms_b = np.array(pts_b), np.array(nrms_b)
    prof_b = ((-0.5 * bw, -0.0004), (0.5 * bw, -0.0004), (0.5 * bw, bt), (-0.5 * bw, bt))
    W_b = np.tile(Wh, (len(pts_b), 1))
    belt_idx = car_dec.add_loop(pts_b, nrms_b, prof_b, LEA, "waist_belt", W_b, up_axis=True, order=("bod", "skn"), smooth_closed=True)
    k_front = int(np.argmin(np.abs(ts_b)))
    bkw, bkh, bkf, bkd = BELT["buckle"]
    car_dec.add_curve_solid(belt_idx, k_front, buckle_solid(bkw, bkh, bkf, bkd, SILVER), bt + 0.0004, Wh, "belt_buckle", conform_loop=True)

    # Compute placed belt surface BVH for exact chain-stud attachment when censer/book
    V_belt_placed = car_dec.place()
    belt_vs, belt_ve = car_dec.part_ranges[0][0], car_dec.part_ranges[0][1]
    belt_tris = [(q[0], q[1], q[2]) for q, _, _, _ in car_dec.f if belt_vs <= q[0] < belt_ve] + \
                [(q[0], q[2], q[3]) for q, _, _, _ in car_dec.f if belt_vs <= q[0] < belt_ve]
    bvh_belt = BVHTree.FromPolygons([tuple(p) for p in V_belt_placed], belt_tris) if belt_tris else bvh_bod

    carry_mode = cfg["carry"]
    if not hasattr(car_hang, "part_ranges"):
        car_hang.part_ranges = []
    waist_cord(car_dec, car_hang, belt_idx, pts_b, hm, skin, Wh)
    if carry_mode == "pouch_scroll":
        # Medicine pouch at the right hip (-X): two belt-loop straps, its back lying on the skirt
        pw, ph, pd = POUCH_SIZE
        p_belt_r, _ = _trace_hull_point(bvhs, ax, BELT["z"], POUCH_T)
        z_p = POUCH_TOP_Z - 0.5 * ph
        pouch_part, pouch_end = _medicine_pouch_solid(pw, ph, pd)
        car_dec.add_hip_hang(
            p_belt_r, _skirt_point(hm, POUCH_T, z_p), _cone_tilt(hm, POUCH_T, z_p), (0.0, -0.5 * ph, 0.0), (0.0, 0.010, 0.35 * pd),
            pouch_part, ((0, pouch_end, "pouch"), (pouch_end, len(pouch_part[0]), "pouch_sprig")), "pouch",
            group_w(skin, Hips=0.78, RightUpperLeg=0.22), Wh, 4.0, (-0.26 * pw, 0.26 * pw), POUCH_STRAP_W, bt + be - 0.0005, pd,
        )
        # Scroll case at the left hip (+X), diagonal, hung from two belt-loop straps, touching the skirt
        p_belt_l, _ = _trace_hull_point(bvhs, ax, BELT["z"], SCROLL_T)
        st, ct = math.sin(SCROLL_TILT), math.cos(SCROLL_TILT)
        z_s = SCROLL_TOP_Z - 0.5 * SCROLL_L * ct
        scroll_part = _scroll_case_solid()
        car_dec.add_hip_hang(
            p_belt_l, _skirt_point(hm, SCROLL_T, z_s), _cone_tilt(hm, SCROLL_T, z_s),
            (0.5 * SCROLL_L * st, -0.5 * SCROLL_L * ct, 0.0), (SCROLL_STRAP_AT * st, -SCROLL_STRAP_AT * ct, 2.0 * SCROLL_R + 0.002),
            scroll_part, ((0, len(scroll_part[0]), "scroll_case"),), "scroll_attach",
            group_w(skin, Hips=0.78, LeftUpperLeg=0.22), Wh, 2.0, (-0.020, 0.020), SCROLL_STRAP_W, bt + be - 0.0005, 2.0 * SCROLL_R,
        )
        return

    # Chain hangings (book on right hip -X, or silver censer on left hip +X), resting against the skirt
    side_w = lambda t, k=0.22: group_w(skin, Hips=1.0 - k, **{("LeftUpperLeg" if math.sin(t) > 0 else "RightUpperLeg"): k})  # noqa: E731

    def hang_chain(p_top, n_top, p_ring, t_ang, tag_chain, tag_attach, colg_tag):
        p_stud = p_top + n_top * HANG_ATTACH_CLEAR
        c_pts, c_nn = [], []
        p_start = p_top + n_top * HANG_CHAIN_TOP_OFF
        for u in np.linspace(0.0, 1.0, 14):
            c_pts.append(lerp(p_start, p_ring, float(u)))
            c_nn.append(n_top)
        ch0 = len(car_hang.V)
        links(car_hang, skin, c_pts, c_nn, BOOK_CHAIN_SCALE, W=side_w(t_ang, 0.12), node=c_pts[len(c_pts) // 2], mat=SILVER)
        ch_link_end = len(car_hang.V)
        att0 = len(car_hang.V)
        solid(car_hang, at_frame(stack([(0.0, ngon(0.0040, 10)), (0.0022, ngon(0.0026, 10))], SILVER), frame_at(n_top), p_stud), Wh, p_stud)
        att1 = len(car_hang.V)
        car_hang.part_ranges.append((ch0, ch_link_end, tag_chain))
        n_top_verts = min(len(car_hang.V) - ch0, 48)
        car_hang.part_ranges.append((ch0, min(ch_link_end, ch0 + n_top_verts), tag_attach))
        car_hang.part_ranges.append((att0, att1, tag_attach))
        car_hang.colgante_ranges.append((ch0, att1, colg_tag))

    if carry_mode == "book":
        b0 = len(car_hang.V)
        (book, (bw_b, bh_b, bt_b)) = prayer_book()
        t = HANG_BOOK_T
        top_, B = hip_frame(hm, t, HANG_BOOK_TOP_Z, HANG_BOOK_BOT_Z)
        pc = top_ - B[:, 1] * bh_b / 2 + B[:, 2] * bt_b / 2
        Wb = side_w(t)
        solid(car_hang, at_frame(book, B, pc), Wb, pc)
        b_book_end = len(car_hang.V)
        car_hang.colgante_ranges.append((b0, b_book_end, 1.0))
        car_hang.part_ranges.append((b0, b_book_end, "book"))
        car_hang.book_stand = (B, [(g, float(w)) for g, w in zip(skin.groups, Wb) if w > 1e-6])
        p_top_b, n_top_b = _belt_attach(bvh_belt, ax, t)
        p_book_ring = pc + B[:, 1] * (bh_b / 2 + 0.001)
        hang_chain(p_top_b, n_top_b, p_book_ring, t, "book_chain", "book_attach", 1.7)
    elif carry_mode == "censer":
        l0 = len(car_hang.V)
        t_l = HANG_CENSER_T
        item = silver_censer()
        p_l, B_l = hip_frame(hm, t_l, HANG_CENSER_TOP_Z, HANG_CENSER_BOT_Z)
        p_c = p_l + B_l[:, 2] * CENSER_R
        solid(car_hang, at_frame(item, B_l, p_c), side_w(t_l, 0.18), p_c)
        l_item_end = len(car_hang.V)
        car_hang.colgante_ranges.append((l0, l_item_end, 2.0))
        car_hang.part_ranges.append((l0, l_item_end, "censer"))
        p_top_l, n_top_l = _belt_attach(bvh_belt, ax, t_l)
        hang_chain(p_top_l, n_top_l, p_c + B_l[:, 1] * CENSER_RING_UP, t_l, "censer_chain", "censer_attach", 2.0)


def _dress_band_uv(x, z):
    """Canvas coordinates of the front band at (x, z): u across, v up (the same on the bodice and on the skirt)."""
    return ((x + 0.5 * DRESS_BAND_W) / DRESS_BAND_W, (z - DRESS_BAND_Z0) / DRESS_BAND_CANVAS[1], 0.0)


def _flat_quads(n_rows, n_cols, mat, V, out):
    """Quads of an n_rows x n_cols vertex grid (row-major) wound to look toward out."""
    F = [((j * n_cols + i, j * n_cols + i + 1, (j + 1) * n_cols + i + 1, (j + 1) * n_cols + i), mat)
         for j in range(n_rows - 1) for i in range(n_cols - 1)]
    return gr_outward(F, V, np.tile(out, (len(V), 1)))


def dress_band_bodice(bodice, C):
    """Vertical silver-leaf band down the bodice centre front, from just under the neck piping to the belt middle, sewn flat on the cloth."""
    D = Deco(bodice)
    xs = np.linspace(-0.5 * DRESS_BAND_W, 0.5 * DRESS_BAND_W, DRESS_BAND_COLS)
    z_top = float(C.B["Neck"][2]) - NECK_FRONT_DROP - DRESS_BAND_NECK_DROP
    rows = []
    for z in np.arange(z_top, BELT["z"] - 1e-6, -DRESS_BAND_STEP):
        hits = [D.bvh.ray_cast(Vector((float(x), -0.5, float(z))), Vector((0.0, 1.0, 0.0)), 1.0) for x in xs]
        if all(h[0] is not None for h in hits):
            rows.append((float(z), hits))
    uv, V0 = [], []
    for z, hits in rows:
        for x, h in zip(xs, hits):
            tri = D.L.cl.T[h[2]]
            idx = len(D.tri)
            D.tri.append(tri)
            D.bary.append(bf.bary_of(D.G0, tri, np.array(h[0])))
            D.pv.append(max(idx - len(xs), 0))
            D.nx.append(idx + len(xs))
            D.v.append((idx, 0.0, 0.0, DRESS_BAND_T))
            V0.append(np.array(h[0]))
            uv.append(_dress_band_uv(float(x), z))
    last = len(D.tri) - 1
    D.nx = [min(k, last) for k in D.nx]
    for q, m in _flat_quads(len(rows), len(xs), DRESS_BAND, np.array(V0), np.array((0.0, -1.0, 0.0))):
        D.f.append((q, m, tuple(q), True))
    D.uv = np.array(uv, float)
    D.part_tag = "dress_band"
    return D


def chest(C, body, rig, skin, keys, cfg=None):
    cfg = cfg or variant_chest(0)
    cname = cfg["colour"]
    mat_cloth = DYED_SLOTS[cname]
    mat_facing = FACING_SLOTS[cname]
    has_diamond = cfg["back"] == "open_diamond"
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)

    # Closed bodice reference (smoothed nipples, under-bust bridge, soft wide folds)
    closed_passes = []
    if has_diamond:
        z0_d, z1_d, hw_d = DIAMOND["z0"], DIAMOND["z1"], DIAMOND["half_w"]
        closed_passes = [
            (lambda G: (G[:, 1] + C.M["hipf"] > 0.0) & (G[:, 2] > z0_d - DIAMOND["pad"])
             & (G[:, 2] < z1_d + DIAMOND["pad"]) & (np.abs(G[:, 0]) < hw_d + DIAMOND["pad"]), 2),
            (lambda G: (G[:, 1] + C.M["hipf"] > 0.0) & (G[:, 2] > z0_d - DIAMOND["band"])
             & (G[:, 2] < z1_d + DIAMOND["band"]) & (np.abs(G[:, 0]) < hw_d + DIAMOND["band"]), 1),
        ]

    closed_ref = _layer_with_zone_refine(
        lambda: BodiceLayer(skin, C.M, cut_bodice(C), BODICE_EASE,
                            torso=True, split=False, trim=0, mats=(mat_cloth, mat_cloth),
                            extra=None, hipf=C.M["hipf"], fold_fn=bodice_folds(C)),
        closed_passes,
    )
    closed_ref.wall_mat = mat_cloth
    closed_ref.part_tag = "bodice"
    closed_ref.shape(skin.P0, NP)

    if has_diamond:
        bodice = slice_bodice_back_diamond(closed_ref, skin, C, DIAMOND["z0"], DIAMOND["z1"], DIAMOND["half_w"], mat_cloth)
        bodice.shape(skin.P0, NP)
    else:
        bodice = closed_ref

    layers = [bodice]
    decos = []

    # Rolled piping on round neckline (and armholes when sleeves are detached/none)
    include_arms_pipe = cfg["sleeves"] in ("detached", "none")
    ed_bod = bodice_edging(bodice, NECK_PIPING_W, SILVER_TRIM, t=NECK_PIPING_T, z_min=C.z(0.85), include_armholes=include_arms_pipe)
    if ed_bod is not None:
        ed_bod.part_tag = "bodice_rim"
        decos.append(ed_bod)
    if has_diamond:
        decos.append(diamond_rim(bodice, closed_ref, DIAMOND["z0"], DIAMOND["z1"], DIAMOND["half_w"], mat_cloth, mat_facing))

    # White stole (when hanging)
    hm = cj.hang_map(C, skin, BELT["z"] + 0.020, 0.18, bodice)
    decos.append(dress_band_bodice(bodice, C))
    sheets_chest, upper_stole_posed = stole_parts(C, skin, bodice, hm) if cfg["stole"] == "hanging" else ([], None)

    # Brown leather waist belt + pouch/scroll case or censer/book
    car_dec = SurfaceCarrierDeco(bodice, ghost, skin, C)
    car_hang = gr.Car(ghost, skin.warm < 0.6)
    car_hang.clear = 0.0020
    car_hang.rounds = 4
    car_hang.colgante_ranges = []
    waist_belt_and_carry(car_dec, car_hang, hm, skin, C, bodice, cfg)
    car_dec.finish()

    # Sleeves / silver armlets
    slv_car = gr.Car(ghost, skin.warm > 0.3)
    sleeves(slv_car, skin, C, cfg)

    # Short white round mozzetta (built with capelet mould over arms_down dressed hull)
    moz_car = None
    if cfg["mantle"] == "mozzetta":
        moz_car = gr.Car(ghost, skin.warm < 0.3)
        moz_car.clear = 0.0        # preserve exact arms_down capelet mould; bust clearance checked in finalize_piece
        moz_car.rounds = 0
        build_mozzetta(moz_car, skin, C, body, rig, bodice, stole_pts_tris=upper_stole_posed)

    tail_decos = decos + sheets_chest
    if car_dec.v:
        tail_decos.append(car_dec)
    if car_hang.V:
        tail_decos.append(car_hang.bind())
    if slv_car.V:
        tail_decos.append(slv_car.bind())
    if moz_car is not None and moz_car.V:
        tail_decos.append(moz_car.bind())

    ob = piece("chest", body, rig, skin, layers + [ghost], tail_decos, keys, cfg=cfg)
    if has_diamond:
        _strip_diamond_faces(ob, DIAMOND["z0"], DIAMOND["z1"], DIAMOND["half_w"], C.M["hipf"], mat_cloth, mat_facing)
        ob["_dm_bounds"] = [float(DIAMOND["z0"]), float(DIAMOND["z1"]), float(DIAMOND["half_w"]),
                            float(C.M["hipf"]), int(mat_cloth), int(mat_facing)]
    if hasattr(car_hang, "book_stand"):
        ob["book_B"] = [float(v) for row in car_hang.book_stand[0] for v in row]
        ob["book_groups"] = [g for g, _ in car_hang.book_stand[1]]
        ob["book_W"] = [w for _, w in car_hang.book_stand[1]]
    return ob


# ------------------------------------------------------------------ gloves object (bare hands, polished silver wrist bands only)

def arms(C, body, rig, skin, keys):
    """Bare hands: the glove object only carries the polished silver wrist bands (the glove layer is cut away after the build)."""
    NP = bf.vnormals(skin.P0, skin.T)
    L = cj.layer(skin, C, cj.cut_arm(C, GLOVE), GLOVE["ease"], NP, sharp=False, trim=0.0045, mats=(GLOVE_SILK, SILVER))
    L.wall_mat = GLOVE_SILK
    D = Deco(L)
    D.part_ranges = []
    for side in (1, -1):
        p, ax = cl.limb_point(C, "LowerArm", "Hand", GLOVE["band_s"], side)
        b0 = len(D.v)
        for run, closed in D.ring(p, ax, n=40, reach=0.08):
            D.strap(run, closed, GLOVE["band_w"], SILVER, t=GLOVE_BAND_T)
        D.part_ranges.append((b0, len(D.v), "gloves_band_L" if side > 0 else "gloves_band_R"))
    return piece("arms", body, rig, skin, [L, gu.Ghost(skin)], [D], keys)


def drop_glove_layer(ob):
    """Remove every layer vertex (propio == 0) so only the silver bands remain on the bare hands."""
    own = np.zeros(len(ob.data.vertices))
    ob.data.attributes["propio"].data.foreach_get("value", own)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    for v in [bm.verts[i] for i in np.flatnonzero(own <= 0)]:
        bm.verts.remove(v)
    bm.to_mesh(ob.data)
    bm.free()


# ------------------------------------------------------------------ legs: A-line tunic skirt with soft folds, hip side slits, rolled slit rims, embroidered hem band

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


def slit_open_angle(z, hem_z):
    """Analytic half angular opening (rad) of each hip side slit from 0 at SKIRT_SLIT_TOP_Z to SKIRT_SLIT_HALF_OPEN at hem_z."""
    u = np.clip((SKIRT_SLIT_TOP_Z - np.asarray(z, float)) / max(SKIRT_SLIT_TOP_Z - hem_z, 1e-4), 0.0, 1.0)
    return SKIRT_SLIT_HALF_OPEN * (u ** SKIRT_SLIT_EXP)


class SkirtRiderFree(cj.Free):
    """Attachment geometry (slit rim ribbons & embroidered hem band) riding flush on the skirt across all body keys."""

    def __init__(self, layer, skirt_f, V, faces, W_ride, free_ride, uv=None, part_tag="slit_rim"):
        super().__init__(layer, V, faces, W=None, ride=False, free=free_ride)
        self.skirt_f = skirt_f
        self.uv = uv
        self.part_tag = part_tag
        V_sk0 = skirt_f.V
        sk_tris = np.array(
            [(q[0], q[1], q[2]) for q, _, _, _ in skirt_f.f] + [(q[0], q[2], q[3]) for q, _, _, _ in skirt_f.f],
            dtype=int,
        )
        bvh_sk = BVHTree.FromPolygons([tuple(p) for p in V_sk0], [tuple(t) for t in sk_tris])
        sk_t, sk_b = [], []
        for p in self.V:
            loc, _, fi, _ = bvh_sk.find_nearest(Vector(p))
            tr = sk_tris[fi]
            sk_t.append(tr)
            sk_b.append(bf.bary_of(V_sk0, tr, np.array(loc)))
        self.sk_tri = np.array(sk_t, int)
        self.sk_bary = np.array(sk_b, float)
        self.W_fixed = (W_ride[self.sk_tri] * self.sk_bary[:, :, None]).sum(1)
        self.free = (np.asarray(free_ride, float)[self.sk_tri] * self.sk_bary).sum(1)   # per rider vertex, not per skirt vertex

    def place(self):
        V_now = getattr(self.skirt_f, "last_V", self.skirt_f.V)
        delta = V_now - self.skirt_f.V
        return self.V + (delta[self.sk_tri] * self.sk_bary[:, :, None]).sum(1)

    def weights(self, Wl):
        return self.W_fixed[:, :Wl.shape[1]]


def hem_wave(t):
    """Hem height offset of the tunic skirt at angle t (other sets swap it: the man archer's leaf points)."""
    return SKIRT_HEM_WAVE_AMP * math.cos(SKIRT_HEM_WAVES * t)


def tunic_skirt(C, skin, yoke, hm, skirt_top, cfg_l):
    """A-line dyed-linen tunic skirt with soft folds, high side slits to the hip bone (forward of the sides so they read from the front),
    white slit rims with a silver thread line, a silver embroidered hem band and the silver-leaf front band."""
    dress_mode = cfg_l["dress"]
    cname = cfg_l["colour"]
    mat_cloth = DYED_SLOTS[cname]
    mat_facing = FACING_SLOTS[cname]
    mat_hem = HEM_SLOTS[cname]
    ax, zs_hm, ts_hm, R_hm = hm
    hem_z = SKIRT_HEM_Z[dress_mode]
    nv = SKIRT_NV[dress_mode]
    ax_p = np.array((ax[0], ax[1], 0.0))
    h_f = 0.5 * math.pi - SKIRT_SLIT_SHIFT          # half angle of the front panel above the slit top
    h_b = math.pi - h_f                             # the same for the back panel

    # Front panel (centre 0) and back panel (centre pi); each side slit lies between them
    def _build_panel(t_center, h_top, nu):
        F_p = cj.sheet(C, skin, yoke, hm, dict(
            span=lambda v: (t_center - h_top, t_center + h_top),
            top=skirt_top,
            hem=lambda t, hz=hem_z: hz + hem_wave(t),
            nu=nu,
            nv=nv,
            ease=SKIRT_EASE,
            flare=SKIRT_FLARE,
            folds=(1.0, 0.0),
            mats=(mat_cloth, mat_cloth),
            band=(0, 0),
            bottom=0.45,
            closed=False,
        ))
        V_g = F_p.V.reshape(nv, nu, 3)
        fr_g = np.asarray(F_p.free).reshape(nv, nu)
        T_g = np.zeros((nv, nu))
        us = np.linspace(-1.0, 1.0, nu)
        for j in range(nv):
            open_a = float(slit_open_angle(float(V_g[j, :, 2].mean()), hem_z))
            half_span = max(0.25, h_top - open_a)
            for i, u in enumerate(us):
                t_col = t_center + u * half_span
                tb = t_center + u * max(0.25, h_top - float(slit_open_angle(hem_z, hem_z)))
                z_v = skirt_top - (j / (nv - 1)) * (skirt_top - (hem_z + hem_wave(tb)))
                tt = math.remainder(t_col, 2.0 * math.pi)
                r = float(np.interp(tt, ts_hm, R_hm[int(np.argmin(np.abs(zs_hm - z_v)))], period=2.0 * math.pi))
                # soft folds fade toward the slit edges so the rims sit flush, and flat over the hips for what hangs there
                r += skirt_extra(t_col, max(0.0, skirt_top - z_v), float(sst(0.0, 0.16, 1.0 - abs(u))))
                V_g[j, i] = (ax[0] + r * math.sin(t_col), ax[1] - r * math.cos(t_col), z_v)
                T_g[j, i] = tt
        G_p = np.transpose(V_g, (1, 0, 2))
        N_p = gu.grid_normals(G_p)
        n_rad = G_p - ax_p
        n_rad[..., 2] = 0.0
        n_rad /= np.maximum(np.linalg.norm(n_rad, axis=2), 1e-9)[..., None]
        if (N_p * n_rad).sum() < 0.0:
            N_p = -N_p
        Vs, Fs, _ = gu.shell(G_p, N_p, SKIRT_THICK, mat_cloth, closed=False, inner=99)
        o = nu * nv
        faces = []
        for q, m in Fs:
            js = [(k % o) % nv for k in q]
            is_ = [(k % o) // nv for k in q]
            inner = [k >= o for k in q]
            # Skip top wall (under belt) and side wall above slit top (where front/back meet seamlessly)
            if max(js) == 0 and any(inner):
                continue
            if any(inner) and not all(inner) and (min(is_) == 0 or max(is_) == nu - 1):
                z_face = float(Vs[list(q), 2].mean())
                if z_face >= SKIRT_SLIT_TOP_Z - 0.004:
                    continue
            faces.append((q, mat_facing if all(inner) else mat_cloth))
        Nn = np.vstack([N_p.reshape(-1, 3), -N_p.reshape(-1, 3)])
        faces = gr_outward(faces, Vs, Nn)

        # Update F_p shell interpolation coordinates to match refined T_g & G_p
        zi = np.clip((zs_hm[0] - G_p[..., 2].ravel()) / (zs_hm[0] - zs_hm[1]), 0, len(zs_hm) - 1.001)
        ti = (T_g.T.ravel() - ts_hm[0]) / (ts_hm[1] - ts_hm[0])
        i0, j0 = zi.astype(int), np.floor(ti).astype(int)
        fi, fj = zi - i0, ti - j0
        R0 = R_hm

        def shell_fn(P, G_):
            D = cj.hang_map(C, skin, zs_hm[0], 0.45, yoke, P=P, G=G_)[3] - R0
            at_ = lambda ii, jj: D[np.minimum(ii, len(zs_hm) - 1), jj % len(ts_hm)]  # noqa: E731
            d = (at_(i0, j0) * (1 - fi) * (1 - fj) + at_(i0 + 1, j0) * fi * (1 - fj)
                 + at_(i0, j0 + 1) * (1 - fi) * fj + at_(i0 + 1, j0 + 1) * fi * fj)
            Tf = T_g.T.ravel()
            delta = np.stack([d * np.sin(Tf), -d * np.cos(Tf), np.zeros(len(d))], 1)
            return np.vstack([delta, delta])

        # Weights: Hips near waist, blending to own thigh away from center
        T_flat = T_g.T.ravel()
        G_z = G_p[..., 2].ravel()
        hip_joint = min(C.B["UpperLeg"][2], skirt_top - 0.025)
        ramp = sst(0.0, 0.11, hip_joint - G_z)
        share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_flat)) / 2.0) * ramp
        share = share * sst(0.0, cj.CENTRE, np.minimum(np.abs(T_flat), math.pi - np.abs(T_flat)))
        left = sst(-0.50, 0.50, np.sin(T_flat))
        gi = [skin.groups.index(g) for g in ("Hips", "LeftUpperLeg", "RightUpperLeg")]
        A_yoke = cl.nearest_weights(skin, skin.P0, G_p.reshape(-1, 3))
        W_out = A_yoke * (1.0 - ramp)[:, None]
        for g_idx, w_ in zip(gi, (ramp - share, share * left, share * (1.0 - left))):
            W_out[:, g_idx] += w_
        W_both = np.vstack([W_out, W_out])
        free_both = np.tile(fr_g.T.ravel(), 2)
        return G_p, N_p, Vs, faces, W_both, free_both, shell_fn

    G_f, N_f, Vs_f, faces_f, W_f, fr_f, sh_f = _build_panel(0.0, h_f, SKIRT_NU["front"])
    G_b, N_b, Vs_b, faces_b, W_b, fr_b, sh_b = _build_panel(math.pi, h_b, SKIRT_NU["back"])
    nf, nb = len(G_f), len(G_b)

    off_b = len(Vs_f)
    Vs_all = np.vstack([Vs_f, Vs_b])
    faces_all = faces_f + [(tuple(off_b + k for k in q), m) for q, m in faces_b]
    W_all = np.vstack([W_f, W_b])
    fr_all = np.concatenate([fr_f, fr_b])

    skirt_free = cj.Free(yoke, Vs_all, faces_all, W=None, ride=True, free=fr_all)
    skirt_free.W = lambda _A: W_all[:, :_A.shape[1]]
    skirt_free.part_tag = "skirt"

    def combined_shell(P, G_):
        return np.vstack([sh_f(P, G_), sh_b(P, G_)])

    skirt_free.shell = combined_shell

    orig_place = skirt_free.place

    def tracked_place():
        res = orig_place()
        skirt_free.last_V = res
        return res

    skirt_free.place = tracked_place
    skirt_free.last_V = Vs_all

    # Rolled slit rim ribbons on both hip slit arches (left +, right -): white with a silver thread line along the crest
    j_slit = int(np.argmin(np.abs(G_f[nf // 2, :, 2] - SKIRT_SLIT_TOP_Z)))
    slit_V, slit_F, slit_N = [], [], []
    for side_x in (1.0, -1.0):
        if side_x > 0.0:
            P_arch = np.vstack([G_f[-1, nv - 1:j_slit - 1 if j_slit > 0 else None:-1],
                                G_b[0, j_slit + 1:]])
            N_arch = np.vstack([N_f[-1, nv - 1:j_slit - 1 if j_slit > 0 else None:-1],
                                N_b[0, j_slit + 1:]])
            in_dir = G_f[nf // 2, nv - 1] - G_f[-1, nv - 1]
        else:
            P_arch = np.vstack([G_b[-1, nv - 1:j_slit - 1 if j_slit > 0 else None:-1],
                                G_f[0, j_slit + 1:]])
            N_arch = np.vstack([N_b[-1, nv - 1:j_slit - 1 if j_slit > 0 else None:-1],
                                N_f[0, j_slit + 1:]])
            in_dir = G_b[nb // 2, nv - 1] - G_b[-1, nv - 1]
        c_raw = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_arch, axis=0), axis=1))])
        m_pts = max(int(round(c_raw[-1] / SLIT_RIM_STEP)) + 1, 18)
        s_q = np.linspace(0.0, c_raw[-1], m_pts)
        P_s = np.stack([np.interp(s_q, c_raw, P_arch[:, k]) for k in range(3)], 1)
        N_s = np.stack([np.interp(s_q, c_raw, N_arch[:, k]) for k in range(3)], 1)
        N_s /= np.maximum(np.linalg.norm(N_s, axis=1), 1e-12)[:, None]
        for _ in range(3):
            N_s[1:-1] = 0.5 * N_s[1:-1] + 0.25 * (N_s[:-2] + N_s[2:])
            N_s /= np.maximum(np.linalg.norm(N_s, axis=1), 1e-12)[:, None]
        T_s = np.gradient(P_s, axis=0)
        T_s -= N_s * (T_s * N_s).sum(1)[:, None]
        T_s /= np.maximum(np.linalg.norm(T_s, axis=1), 1e-12)[:, None]
        B_s = np.cross(N_s, T_s)
        B_s /= np.maximum(np.linalg.norm(B_s, axis=1), 1e-12)[:, None]
        # Orient binormal inward onto the cloth panel (away from slit opening)
        if float(B_s[0] @ in_dir) < 0.0:
            B_s = -B_s

        # 6-point semicircular rolled edge profile straddling the slit border
        w_r, t_r = SLIT_RIM_W, SLIT_RIM_T
        prof = (
            (-0.22 * w_r, SLIT_RIM_IN_SINK),
            (-0.28 * w_r, 0.0),
            (-0.14 * w_r, 0.72 * t_r),
            (0.24 * w_r, t_r),
            (0.66 * w_r, 0.70 * t_r),
            (w_r, SLIT_RIM_OUT_SINK),
        )
        n_pr = len(prof)
        base_v = len(slit_V)
        for k in range(m_pts):
            for py, pz in prof:
                slit_V.append(P_s[k] + B_s[k] * py + N_s[k] * pz)
                slit_N.append(N_s[k])
        for k in range(m_pts - 1):
            a0, b0 = base_v + n_pr * k, base_v + n_pr * (k + 1)
            for r in range(n_pr):
                r1 = (r + 1) % n_pr
                slit_F.append(((a0 + r, a0 + r1, b0 + r1, b0 + r), SILVER_TRIM if r == SLIT_RIM_THREAD_SEG else LINEN))
        slit_F.append((tuple(range(base_v, base_v + n_pr)), LINEN))
        end0 = base_v + n_pr * (m_pts - 1)
        slit_F.append((tuple(range(end0, end0 + n_pr)), LINEN))

    slit_V = np.array(slit_V, float)
    slit_F = gr_outward(slit_F, slit_V, np.array(slit_N, float))
    slit_rim_f = SkirtRiderFree(yoke, skirt_free, slit_V, slit_F, W_all, fr_all, part_tag="slit_rim")

    # Flat 2K silver-embroidered ribbon sewn at the bottom hem of both front and back panels (gap < 1.5 mm)
    hem_V, hem_F, hem_N, hem_UV = [], [], [], []
    for G_p, N_p in ((G_f, N_f), (G_b, N_b)):
        n_c = len(G_p)
        P_bot = G_p[:, -1, :]
        P_up = G_p[:, -2, :]
        dir_up = P_up - P_bot
        dir_up /= np.maximum(np.linalg.norm(dir_up, axis=1), 1e-12)[:, None]
        P_top = P_bot + dir_up * HEM_BAND_H
        N_bot = N_p[:, -1, :]
        s_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_bot, axis=0), axis=1))])
        b_h = len(hem_V)
        # 4 rows across height: outer-bot, outer-top, inner-top, inner-bot (sewn flat onto skirt outer surface)
        for j_r, (P_r, off_n, v_uv) in enumerate((
            (P_bot, HEM_BAND_SINK, 0.04),
            (P_top, HEM_BAND_SINK, 0.96),
            (P_top, HEM_BAND_T, 0.96),
            (P_bot, HEM_BAND_T, 0.04),
        )):
            for i_c in range(n_c):
                hem_V.append(P_r[i_c] + N_bot[i_c] * off_n)
                hem_N.append(-N_bot[i_c] if j_r < 2 else N_bot[i_c])
                hem_UV.append((s_arc[i_c] / HEM_BAND_CANVAS[0], v_uv, 0.0))
        for i_c in range(n_c - 1):
            for j_r in range(4):
                j1 = (j_r + 1) % 4
                p00 = b_h + j_r * n_c + i_c
                p10 = b_h + j_r * n_c + (i_c + 1)
                p11 = b_h + j1 * n_c + (i_c + 1)
                p01 = b_h + j1 * n_c + i_c
                hem_F.append(((p00, p10, p11, p01), mat_hem))
        # Cap ends at slit corners
        hem_F.append(((b_h, b_h + n_c, b_h + 2 * n_c, b_h + 3 * n_c), mat_hem))
        e_h = b_h + n_c - 1
        hem_F.append(((e_h, e_h + n_c, e_h + 2 * n_c, e_h + 3 * n_c), mat_hem))

    hem_V = np.array(hem_V, float)
    hem_F = gr_outward(hem_F, hem_V, np.array(hem_N, float))
    hem_band_f = SkirtRiderFree(yoke, skirt_free, hem_V, hem_F, W_all, fr_all, uv=np.array(hem_UV, float), part_tag="skirt_hem_band")

    # Front band of silver leaves, from the belt to the top of the hem band, one flat sheet over the centre of the front panel
    xs = np.linspace(-0.5 * DRESS_BAND_W, 0.5 * DRESS_BAND_W, DRESS_BAND_COLS)
    z_cut = float(G_f[nf // 2, nv - 1, 2]) + HEM_BAND_H

    def band_row(j):
        P_r, N_r = [], []
        for x in xs:
            f_i = float(np.interp(x, G_f[:, j, 0], np.arange(nf)))
            i0 = min(int(f_i), nf - 2)
            w = f_i - i0
            P_r.append(lerp(G_f[i0, j], G_f[i0 + 1, j], w))
            N_r.append(unit(lerp(N_f[i0, j], N_f[i0 + 1, j], w)))
        return np.array(P_r), np.array(N_r)

    rows = [band_row(0)]
    for j in range(1, nv):
        P_j, N_j = band_row(j)
        if P_j[:, 2].mean() < z_cut:
            f_c = (rows[-1][0][:, 2].mean() - z_cut) / max(rows[-1][0][:, 2].mean() - P_j[:, 2].mean(), 1e-9)
            rows.append((lerp(rows[-1][0], P_j, f_c), lerp(rows[-1][1], N_j, f_c)))
            break
        rows.append((P_j, N_j))
    band_V = np.vstack([P + N * DRESS_BAND_T for P, N in rows])
    band_uv = np.array([_dress_band_uv(float(v[0]), float(v[2])) for v in band_V], float)
    band_F = _flat_quads(len(rows), len(xs), DRESS_BAND, band_V, np.array((0.0, -1.0, 0.0)))
    band_f = SkirtRiderFree(yoke, skirt_free, band_V, band_F, W_all, fr_all, uv=band_uv, part_tag="dress_band_skirt")
    return skirt_free, slit_rim_f, hem_band_f, band_f


def legs(C, body, rig, skin, keys, cfg=None):
    cfg = variant_legs(0) if cfg is None else cfg
    mat_cloth = DYED_SLOTS[cfg["colour"]]

    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)
    keep_bs = bf.BORDER_SMOOTH
    yoke = YokeLayer(skin, C.M, cl.cut_shorts(C, dict(top=YOKE_TOP - M["crotch"], in_=YOKE_IN, out=YOKE_OUT)),
                     0.0026, torso=True, split=False, trim=0, seams=(C.side,), mats=(mat_cloth, mat_cloth),
                     extra=lambda G: 0.0012 * np.exp(-((G[:, 2] - 0.945) / 0.02) ** 2))
    bf.BORDER_SMOOTH = keep_bs
    yoke.wall_mat = mat_cloth
    yoke.part_tag = "yoke"
    yoke.shape(skin.P0, NP)

    hm = cj.hang_map(C, skin, SKIRT_TOP, 0.45, yoke)
    skirt_f, slit_rim_f, hem_band_f, band_f = tunic_skirt(C, skin, yoke, hm, SKIRT_TOP, cfg)
    return piece("legs", body, rig, skin, [yoke, ghost], [skirt_f, slit_rim_f, hem_band_f, band_f], keys, cfg=cfg)


# ------------------------------------------------------------------ boots (fixed brown leather knee boots with silver knee band, no gold, no chrome)

def boot_knee_bands(car, skin, C, cuff):
    """Silver knee band around the upper boot cuff with a small silver front clasp (100% LowerLeg, no gold)."""
    S = BOOT_KNEE_BAND
    P0 = skin.P0
    if not hasattr(car, "part_ranges"):
        car.part_ranges = []
    for side in (1, -1):
        gi = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        cuff_map = gu.leg_map(C, cuff.base[0], cuff.cl.T, 0.40, BOOT["z1"] + 0.005, side)
        nu, nv = 36, 7
        phis = np.linspace(-math.pi, math.pi, nu, endpoint=False)
        vs = np.linspace(0.0, 1.0, nv)
        G = np.zeros((nu, nv, 3))
        ctr = np.zeros((nu, nv, 3))
        for i, a in enumerate(phis):
            d = np.array((math.sin(float(a)), -math.cos(float(a)), 0.0))
            for j, v in enumerate(vs):
                z = lerp(S["z0"], S["z1"], v)
                ax_p, r_cuff = cuff_map(z, float(a))
                ridge = S["ridge"] * math.sin(math.pi * v)
                r = r_cuff + S["ease"] + ridge
                ctr[i, j] = np.array((ax_p[0], ax_p[1], z))
                G[i, j] = ctr[i, j] + d * r
        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - ctr) * N).sum() < 0:
            N = -N
        V, F, _ = gu.shell(G, N, S["thick"], SILVER, closed=True, inner=99)
        Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
        F = gr_outward(F, V, Nn)
        W = np.zeros((len(V), len(skin.groups)))
        W[:, gi] = 1.0
        kb0 = len(car.V)
        car.put(V, F, W)

        # Small rectangular silver buckle at front center of the knee band
        im = int(np.argmin(np.abs(phis)))
        jm = nv // 2
        p_b = G[im, jm] + N[im, jm] * 0.0002
        B = frame_at(N[im, jm])
        bk_part = at_frame(buckle_solid(S["buckle_w"], S["buckle_h"], 0.0028, S["buckle_t"], SILVER), B, p_b)
        W_b = np.zeros(len(skin.groups))
        W_b[gi] = 1.0
        solid(car, bk_part, W_b, p_b)
        car.part_ranges.append((kb0, len(car.V), "boot_knee_band_L" if side > 0 else "boot_knee_band_R"))


def feet(C, body, rig, skin, keys):
    """Fixed brown leather knee boots with darker brown cuff & sole, and silver knee band (no gold, no chrome)."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_ = C.B["Foot"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.026),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0, 1))  # noqa: E731
    shaft = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["z0"], z1=BOOT["z1"])), 0.0056, NP, trim=0, mats=(LEA, EDGE),
                     seams=[lambda G: np.abs(G[:, 0]) - legx(G)], extra=lambda G: 0.7 * fold(G) + 0.0020 * (1 - sst(0.150, 0.195, G[:, 2])))
    shaft.wall_mat = LEA
    cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=BOOT["cuff"] - 0.036, z1=BOOT["z1"] + 0.004)),
                    0.0102, NP, sharp=False, trim=0.0050, mats=(LEA2, EDGE),
                    extra=lambda G: 0.0028 * (1 - sst(0.41, 0.47, G[:, 2])))
    cuff.wall_mat = EDGE
    car = gu.Carrier(ghost, skin.wleg > 0.5)
    silver_car = gr.Car(ghost, skin.wleg > 0.5)
    boot_knee_bands(silver_car, skin, C, cuff)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA, EDGE, EDGE, LEA2
    gu.SOLE = dict(keep[4], heel=BOOT["heel"], back=BOOT["back"], arch=BOOT["arch"])
    gu.last_boot(car, skin, C)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep
    return piece("feet", body, rig, skin, [shaft, cuff, ghost], [car.bind(), silver_car.bind()], keys)


# ------------------------------------------------------------------ finalization, bust clearance & seated pose key

def _sit_pusher(P, skin):
    """Returns push(p): lifts a seated cloth point out of the seated skin to SIT_SKIRT min_clear along the skin normal."""
    S = SIT_SKIRT
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
    Ns = bf.vnormals(P, skin.T)

    def push(p):
        loc, _, fi, _ = bvh.find_nearest(Vector(p), S["push_reach"])
        if loc is not None:
            tri = skin.T[fi]
            n = unit((Ns[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0))
            sd = float((p - np.array(loc)) @ n)
            if sd < S["min_clear"]:
                p = np.array(loc) + n * S["min_clear"]
        return p
    return push


def _sit_seat_march(V0, V, Vh, rest, fixed, outer, push, seat_z):
    """Side and back skirt vertices that would hang below the seat: they drop from the belt to the seat plane, then lie on it
    spreading outward and sagging at its edge (seat_spread / seat_droop of the remaining cloth length, the rest gathers in folds). Returns the new posed positions."""
    S = SIT_SKIRT
    out = V.copy()
    fix_ids = np.flatnonzero(fixed)
    cen = Vh[fixed][:, :2].mean(0)
    z_s = seat_z + S["seat_clear"]
    for i in np.flatnonzero(rest):
        cand = fix_ids[outer[fix_ids] == outer[i]]
        d0 = np.linalg.norm(V0[cand, :2] - V0[i, :2], axis=1)
        close = cand[d0 <= d0.min() + S["same_col"]]
        j = int(close[np.argmin(V0[close, 2])])
        s_i = float(np.linalg.norm(V0[i] - V0[j]))
        h0 = max(float(V[j, 2]) - z_s, 0.0)
        past = max(s_i - h0, 0.0)
        xy = Vh[i, :2] + unit(Vh[i, :2] - cen) * past * S["seat_spread"]
        z = max(float(V[j, 2]) - s_i, z_s) - past * S["seat_droop"]
        out[i] = push(np.array((xy[0], xy[1], z + (SKIRT_THICK if outer[i] else 0.0))))
    return out


def _sit_front_march(V0, V, Vh, front, outer, free, E, P, push, lap, knee_z, y_knee_front):
    """Seated front panel: every free vertex is laid along its column over the lap (belt -> thigh top -> knee front -> shin),
    by cloth length from the belt, so the front lies as one cloth whatever the weights did. Returns the new posed positions."""
    S = SIT_SKIRT
    mov, fix = front & (free > 0.02), front & (free <= 0.02)
    out = V.copy()
    if not mov.any() or not fix.any():
        return out
    fix_ids = np.flatnonzero(fix)
    r_k = S["knee_r"]
    arc_k = 0.5 * math.pi * r_k
    y_hang = y_knee_front - S["knee_hang_clear"]
    y_lim = y_knee_front - S["knee_max_fwd"]
    knee_y = y_hang + r_k
    xs = np.linspace(-S["x_span"], S["x_span"], S["grid_nx"])
    ys = np.linspace(float(V[fix_ids, 1].max()) + 0.01, knee_y, S["march_ny"])
    zg = np.full((len(xs), len(ys)), -9.0)
    for ix, x in enumerate(xs):
        xm = math.copysign(S["thigh_x"], x if x else 1.0)
        drop = min(S["outer_slope"] * max(abs(x) - S["outer_x"], 0.0), S["outer_drop"])
        for iy, y in enumerate(ys):
            zg[ix, iy] = max(lap(x, y), lap(xm, y) - S["bridge"] - drop)
    ok = zg > -5.0
    for ix in range(len(xs)):
        if ok[ix].any():
            zg[ix] = np.interp(np.arange(len(ys)), np.flatnonzero(ok[ix]), zg[ix, ok[ix]])
    for ix in np.flatnonzero(~ok.any(1)):
        zg[ix] = zg[np.flatnonzero(ok.any(1))[np.argmin(np.abs(np.flatnonzero(ok.any(1)) - ix))]]
    z_raw = zg.copy()
    for _ in range(4):
        pad = np.pad(zg, ((1, 1), (1, 1)), mode="edge")
        zg = np.maximum(z_raw, 0.5 * zg + 0.125 * (pad[2:, 1:-1] + pad[:-2, 1:-1] + pad[1:-1, 2:] + pad[1:-1, :-2]))

    def grid(x, y):
        fx = np.clip((x - xs[0]) / (xs[1] - xs[0]), 0.0, len(xs) - 1.001)
        fy = np.clip((y - ys[0]) / (ys[1] - ys[0]), 0.0, len(ys) - 1.001)
        i0, j0 = int(fx), int(fy)
        wx, wy = fx - i0, fy - j0
        return float((zg[i0, j0] * (1 - wx) + zg[i0 + 1, j0] * wx) * (1 - wy) + (zg[i0, j0 + 1] * (1 - wx) + zg[i0 + 1, j0 + 1] * wx) * wy)

    def march(i):
        cand = fix_ids[outer[fix_ids] == outer[i]]
        if not len(cand):
            cand = fix_ids
        dx = np.abs(V0[cand, 0] - V0[i, 0])
        close = cand[dx <= dx.min() + S["same_col"]]
        j = int(close[np.argmin(V0[close, 2])])
        s_i = float(np.linalg.norm(V0[i] - V0[j]))
        x = float(Vh[i, 0])
        ym = np.linspace(float(V[j, 1]), knee_y, S["march_ny"])
        zm = np.array([max(lerp(float(V[j, 2]), grid(x, y) + S["lap_clear"], float(sst(0.0, S["settle"], float(V[j, 1]) - y))),
                           grid(x, y) + S["lap_clear"]) for y in ym])
        arc = np.concatenate([[0.0], np.cumsum(np.hypot(np.diff(ym), np.diff(zm)))])
        if s_i <= arc[-1]:
            y_t, z_t = float(np.interp(s_i, arc, ym)), float(np.interp(s_i, arc, zm))
            k = min(int(np.searchsorted(arc, s_i)), len(ym) - 1)
            ty, tz = unit(np.array((ym[k] - ym[max(k - 1, 0)], zm[k] - zm[max(k - 1, 0)])))
            ny, nz = tz, -ty
        else:
            past = s_i - float(arc[-1])
            if past <= arc_k:
                a = past / r_k
                y_t, z_t, ny, nz = knee_y - r_k * math.sin(a), zm[-1] - r_k * (1.0 - math.cos(a)), -math.sin(a), math.cos(a)
            else:
                y_t, z_t, ny, nz = y_hang, max((zm[-1] - r_k) - (past - arc_k), S["floor_z"]), -1.0, 0.0
        p = push(np.array((x, y_t, z_t)))
        p[1] = max(p[1], y_lim)
        return p + (SKIRT_THICK * np.array((0.0, ny, nz)) if outer[i] else 0.0)

    ids = np.flatnonzero(mov)
    for i in ids:
        out[i] = march(i)
    if len(E):
        a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a, minlength=len(V)), 1)
        for _ in range(S["relax_rounds"]):
            m = np.stack([np.bincount(a, out[b, c], len(V)) for c in range(3)], 1) / deg[:, None]
            out[ids] += S["relax_alpha"] * (m[ids] - out[ids])
    for i in ids:
        out[i] = push(out[i])
    return out


def sit_drape(ob, body, rig, skin):
    """Key 'Sentada' on legs: skirt hangs smoothly on seated thighs, slit rims & hem band follow flush."""
    me = ob.data
    ca = me.color_attributes.get(at.FREE_ATTR)
    free = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
    P = gu.posed(body, rig, gu.poses()["sentada"])
    M = gu.bone_mats(rig, [g.name for g in ob.vertex_groups])
    knee_z = 0.5 * (float(rig.pose.bones["LeftLowerLeg"].head[2]) + float(rig.pose.bones["RightLowerLeg"].head[2]))
    src = me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices
    V0 = np.array([v.co for v in src])
    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V = pose_v(V0, W, M)
    W_hips = np.zeros_like(W)
    W_hips[:, [g.name for g in ob.vertex_groups].index("Hips")] = 1.0
    Vh = pose_v(V0, W_hips, M)
    pg.reset_pose(rig)

    part_arr = np.zeros(len(V0), dtype=int)
    if "parte" in me.attributes:
        p_vals = np.zeros(len(V0), dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", p_vals)
        part_arr = np.round(p_vals).astype(int)

    is_skirt = part_arr == PART_ID["skirt"]
    is_rider = np.isin(part_arr, [PART_ID[n] for n in ("slit_rim", "skirt_hem_band", "dress_band_skirt")])

    legs_ = skin.T[(skin.wleg[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_])
    D = np.zeros(len(V))
    push = _sit_pusher(P, skin)
    front = is_skirt & (V0[:, 1] < SIT_SKIRT["front_y"])
    on = is_skirt & (free > 0.02) & (V[:, 2] > P[legs_.ravel(), 2].max() - 0.30) & (V0[:, 1] < 0.03) & ~front

    def lap(x, y):
        hit = bvh.ray_cast(Vector((x, y, 1.5)), Vector((0, 0, -1)))
        return hit[0].z if hit[0] is not None else -9.0

    for i in np.where(on)[0]:
        x, y, z = V[i]
        mid = lap(math.copysign(SIT_SKIRT["thigh_x"], x), y)
        if mid < 0:
            continue
        z1 = max(lap(x, y), mid - 0.020) if abs(x) < 0.13 else mid - 0.020 - min(1.1 * (abs(x) - 0.13), 0.06)
        h = z - z1 - SIT_SKIRT["lap_clear"]
        D[i] = -0.80 * h if h > 0 else (-h * 0.97 if h > -0.10 and abs(x) < 0.15 else 0.0)
    E = np.array([e.vertices for e in me.edges])
    E = E[(free[E] > 0).all(1) & is_skirt[E].all(1)]
    if len(E):
        a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a, minlength=len(D)), 1)
        for _ in range(SIT_SKIRT["smooth_rounds"]):
            m = np.bincount(a, D[b], len(D)) / deg
            D = np.where(is_skirt & (free > 0.02) & ~front, np.where(on & (D != 0), 0.7 * D + 0.3 * m, 0.4 * D + 0.6 * m), D)
    V_new = V.copy()
    V_new[:, 2] += D
    if front.any():
        me.calc_loop_triangles()
        sk_t = np.array([t.vertices[:] for t in me.loop_triangles if is_skirt[t.vertices].all()], int)
        cen = V0[is_skirt][:, :2].mean(0)
        outer = (bf.vnormals(V0, sk_t)[:, :2] * (V0[:, :2] - cen)).sum(1) > 0.0
        y_knee = float(np.percentile(P[legs_.ravel()][np.abs(P[legs_.ravel(), 2] - knee_z) < 0.055, 1], 2))
        Ef = np.array([e.vertices for e in me.edges])
        Ef = Ef[front[Ef].all(1)]
        for i in np.flatnonzero((is_skirt | (part_arr == PART_ID["yoke"])) & ~(front & (free > 0.02))):
            V_new[i] = push(V_new[i])
        V_new[front] = _sit_front_march(V0, V_new, Vh, front, outer, free, Ef, P, push, lap, knee_z, y_knee)[front]
        hips_t = skin.T[(skin.Wb[:, skin.groups.index("Hips")][skin.T] > 0.45).all(1)]
        seat_z = float(np.percentile(P[hips_t.ravel(), 2], SIT_SKIRT["seat_pct"]))
        rest = is_skirt & ~front & (free > 0.02) & (V_new[:, 2] < seat_z + SIT_SKIRT["seat_clear"])
        fixed = is_skirt & ~front & (free <= 0.02)
        if rest.any() and fixed.any():
            print("SENTADA asiento z=%.3f, %d vertices de lado/espalda sobre el asiento" % (seat_z, rest.sum()))
            V_new[rest] = _sit_seat_march(V0, V_new, Vh, rest, fixed, outer, push, seat_z)[rest]

    # Keep slit rims, hem band and front band riding flush on the draped skirt
    if is_rider.any() and is_skirt.any():
        me.calc_loop_triangles()
        sk_tris = np.array([t.vertices[:] for t in me.loop_triangles if is_skirt[t.vertices].all()], int)
        if len(sk_tris):
            bvh_sk0 = BVHTree.FromPolygons([tuple(p) for p in V0], [tuple(t) for t in sk_tris])
            D_vec = V_new - V
            for vi in np.flatnonzero(is_rider):
                loc, _, fi, _ = bvh_sk0.find_nearest(Vector(V0[vi]))
                if loc is not None:
                    tr = sk_tris[fi]
                    bar = bf.bary_of(V0, tr, np.array(loc))
                    V_new[vi] = V[vi] + (D_vec[tr] * bar[:, None]).sum(0)

    D_tot = V_new - V
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D_tot).max(1) > 1e-6)[:, None], gu.unpose(V_new, W, M), V0).ravel())
    k.value = 0.0


def sit_drape_chest(ob, body, rig, skin, legs_ob=None):
    """Key 'Sentada' on chest: stole lies on seated thighs/skirt, book lies on right thigh, censer/scroll/pouch swing clear."""
    me = ob.data
    ca = me.color_attributes.get(at.FREE_ATTR)
    free = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
    colg = np.zeros(len(me.vertices))
    if "colgante" in me.attributes:
        me.attributes["colgante"].data.foreach_get("value", colg)

    P = gu.posed(body, rig, gu.poses()["sentada"])
    M = gu.bone_mats(rig, [g.name for g in ob.vertex_groups])
    gnames = [g.name for g in ob.vertex_groups]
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
    r_thigh_pts = P[skin.Wb[:, skin.groups.index("RightUpperLeg")] > 0.5]

    if legs_ob is not None:
        lsk = legs_ob.data.shape_keys
        prev_s = lsk.key_blocks["Sentada"].value if (lsk and "Sentada" in lsk.key_blocks) else None
        if prev_s is not None:
            lsk.key_blocks["Sentada"].value = 1.0
        bpy.context.view_layer.update()
        ev = legs_ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        lme = ev.to_mesh()
        base_n = len(col_pts)
        col_pts += [tuple(v.co) for v in lme.vertices]
        col_tris += [tuple(base_n + k for k in p.vertices) for p in lme.polygons]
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

    is_stole_tail = np.abs(colg - 3.0) < 0.25
    is_front = is_stole_tail & (free > 0.02)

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

    # 1. Lower stole tails: lie smoothly on seated thighs/skirt
    for i in np.where(is_front)[0]:
        x, y, z = V[i]
        lift = SIT_CHEST["lap_clear"] + SIT_CHEST["stole_lift"]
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

    D = V_new - V
    E = np.array([e.vertices for e in me.edges])
    E = E[(free[E] > 0.01).all(1) & is_front[E].all(1)]
    if len(E):
        a_e, b_e = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a_e, minlength=len(D)), 1)
        for _ in range(SIT_CHEST["smooth_rounds"]):
            m = np.stack([np.bincount(a_e, D[b_e, c], len(D)) for c in range(3)], 1) / deg[:, None]
            D[is_front] = 0.55 * D[is_front] + 0.45 * m[is_front]
    V_out = V + D
    for i in np.where(is_front & (free > 0.30))[0]:
        if V_out[i, 1] >= knee_y + 0.05:
            x, y = V_out[i, 0], V_out[i, 1]
            mid = lap(math.copysign(0.083, x), y)
            if mid > -5.0:
                z1 = max(lap(x, y), mid - 0.014)
                lift = SIT_CHEST["lap_clear"] + SIT_CHEST["stole_lift"]
                V_out[i, 2] = float(np.clip(V_out[i, 2], z1 + 0.004, z1 + lift + 0.005))

    # 2. Prayer book at right hip (-X): move to lie cleanly on outer right thigh
    mask_book = np.abs(colg - 1.0) < 0.15
    mask_chain = np.abs(colg - 1.7) < 0.12
    if mask_book.any():
        B_pts = V[mask_book]
        c_old = B_pts.mean(0)
        thigh_y_mid = float(np.median(r_thigh_pts[:, 1])) if len(r_thigh_pts) else c_old[1] - 0.06
        thigh_z_mid = float(np.median(r_thigh_pts[:, 2])) if len(r_thigh_pts) else knee_z + 0.02
        y_tgt = min(c_old[1] - 0.04, thigh_y_mid + 0.045)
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
            A_book = (A_book / tot_bw) if tot_bw > 1e-6 else np.eye(3)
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
        R_delta = np.stack([x_n, y_n, z_n], 1) @ F_old.T
        cand_book = c_new + (B_pts - c_old) @ R_delta.T
        min_sd = min(
            [float((Vector(p) - loc) @ nn) for p in cand_book
             for loc, nn, _, _ in (bvh_col.find_nearest(Vector(p), 0.04),) if loc is not None] or [0.02]
        )
        if min_sd < SIT_CHEST["book_clear"] - 0.002:
            shift_b = np.array((-1.0, 0.0, 0.25)) * ((SIT_CHEST["book_clear"] - 0.002) - min_sd)
            c_new = c_new + shift_b
            cand_book = cand_book + shift_b
        V_out[mask_book] = cand_book
        if mask_chain.any():
            C_pts = V[mask_chain]
            front_stud = C_pts[int(np.argmax(C_pts[:, 0]))]
            book_end = C_pts[int(np.argmin(np.linalg.norm(C_pts - c_old, axis=1)))]
            span_c = max(float(np.linalg.norm(book_end - front_stud)), 0.04)
            k_blend = sst(0.05, 0.95, np.linalg.norm(C_pts - front_stud, axis=1) / span_c)
            tgt_a = c_new + (C_pts - c_old) @ R_delta.T
            out_a = C_pts * (1.0 - k_blend[:, None]) + tgt_a * k_blend[:, None]
            for idx_s, p in enumerate(out_a):
                loc, nn, _, _ = bvh_col.find_nearest(Vector(p), 0.04)
                if loc is not None and float((Vector(p) - loc) @ nn) < 0.006:
                    out_a[idx_s] = np.array(loc) + np.array(nn) * 0.006
            V_out[mask_chain] = out_a

    # 3. Swing left-hip items (+X: censer, scroll case) outward (-rot around Y) and right-hip items (-X: pouch) outward (+rot around Y)
    for colg_val, sign_out in ((2.0, -1.0), (4.0, 1.0)):
        mask_h = np.abs(colg - colg_val) < 0.25
        if not mask_h.any():
            continue
        hz = float(np.percentile(V[mask_h, 2], 96))
        piv = V[mask_h & (V[:, 2] >= hz - 0.015)].mean(0)
        k_sw = sst(0.0, 0.032, piv[2] - V[mask_h, 2])
        rel = V[mask_h] - piv
        check_sub = np.flatnonzero(k_sw > 0.35)
        chosen_ang = 0.14
        for ang in np.linspace(0.14, 1.05, 11):
            th = sign_out * ang * k_sw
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
        th = sign_out * chosen_ang * k_sw
        cs, sn = np.cos(th), np.sin(th)
        V_out[mask_h] = piv + np.column_stack([rel[:, 0] * cs + rel[:, 2] * sn, rel[:, 1], -rel[:, 0] * sn + rel[:, 2] * cs])

    D_tot = V_out - V
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    k = ob.shape_key_add(name="Sentada", from_mix=False)
    k.data.foreach_set("co", np.where((np.abs(D_tot).max(1) > 1e-6)[:, None], gu.unpose(V_out, W, M), V0).ravel())
    k.value = 0.0


def _enforce_mozzetta_clear(ob, rig, skin, body):
    """Ensure mozzetta clears underlying bodice & stole by >= MOZZETTA_KEY_CLEAR across bust keys (keeping buttons riding)."""
    me = ob.data
    if "parte" not in me.attributes:
        return
    n_v = len(me.vertices)
    P_id = np.zeros(n_v, dtype=int)
    p_vals = np.zeros(n_v, dtype=np.float32)
    me.attributes["parte"].data.foreach_get("value", p_vals)
    P_id = np.round(p_vals).astype(int)
    moz_mask = P_id == PART_ID["mozzetta"]
    btn_mask = np.isin(P_id, (PART_ID["mozzetta_buttons"], PART_ID["mozzetta_trim"]))
    if not moz_mask.any():
        return

    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles], int)
    under_t = T[np.isin(P_id[T], (PART_ID["bodice"], PART_ID["stole"])).all(1)]
    if not len(under_t):
        return

    kb = list(me.shape_keys.key_blocks) if me.shape_keys else []
    V0 = np.array([v.co for v in kb[0].data], float) if kb else np.array([v.co for v in me.vertices], float)
    moz_ids = np.flatnonzero(moz_mask)
    btn_ids = np.flatnonzero(btn_mask)
    btn_refs = []
    if len(btn_ids):
        kd = KDTree(len(moz_ids))
        for k_i, vi in enumerate(moz_ids):
            kd.insert(V0[vi], k_i)
        kd.balance()
        for bi in btn_ids:
            hits = kd.find_n(V0[bi], 3)
            wts = np.array([1.0 / max(dist, 1e-4) for _, _, dist in hits], float)
            wts /= wts.sum()
            btn_refs.append((bi, [int(moz_ids[k_i]) for _, k_i, _ in hits], wts))

    gnames = [g.name for g in ob.vertex_groups]
    W_ob = np.zeros((n_v, len(gnames)), float)
    for v in me.vertices:
        for g in v.groups:
            W_ob[v.index, g.group] = g.weight
    W_ob /= np.maximum(W_ob.sum(1), 1e-9)[:, None]
    E_moz = np.array([e.vertices for e in me.edges], int).reshape(-1, 2)
    E_moz = E_moz[moz_mask[E_moz].all(1)]
    a_m, b_m = np.concatenate([E_moz[:, 0], E_moz[:, 1]]), np.concatenate([E_moz[:, 1], E_moz[:, 0]])
    deg_m = np.maximum(np.bincount(a_m, minlength=n_v), 1)

    kb_map = {k.name: k for k in kb}
    states = [(btag, BODY[btag]) for btag in ("b0", "b35", "b70", "b100") if any(kn in kb_map for kn in BODY[btag])]
    if not states:
        return
    dg = bpy.context.evaluated_depsgraph_get()
    for _, bvals in states:
        cl.set_keys([body, ob], bvals)
        pg.reset_pose(rig)
        fp.arms_down(rig, 1.0)
        bpy.context.view_layer.update()
        eo = ob.evaluated_get(dg)
        X_w = np.array([v.co for v in eo.to_mesh().vertices], float)
        eo.to_mesh_clear()
        bvh_under = BVHTree.FromPolygons([tuple(p) for p in X_w], [tuple(t) for t in under_t])
        N_under = bf.vnormals(X_w, under_t)
        push_w = np.zeros((n_v, 3), float)
        for vi in moz_ids:
            loc, _, fi, d = bvh_under.find_nearest(Vector(X_w[vi]), 0.03)
            if loc is not None:
                tri = under_t[fi]
                nu = unit((N_under[tri] * bf.bary_of(X_w, tri, np.array(loc))[:, None]).sum(0))
                sd = float((X_w[vi] - np.array(loc)) @ nu)
                if sd < MOZZETTA_KEY_CLEAR:
                    push_w[vi] = nu * (MOZZETTA_KEY_CLEAR - sd)
        if not (np.abs(push_w).max(1) > 1e-6).any():
            continue
        for _ in range(MOZZETTA_PUSH_SMOOTH):       # spread each push over its neighbours (never less than what clearance needs)
            avg = np.stack([np.bincount(a_m, push_w[b_m, c], n_v) for c in range(3)], 1) / deg_m[:, None]
            smooth = np.where(moz_mask[:, None], 0.5 * push_w + 0.5 * avg, push_w)
            push_w = np.where((np.linalg.norm(smooth, axis=1) > np.linalg.norm(push_w, axis=1))[:, None], smooth, push_w)
        for bi, m_list, wts in btn_refs:
            push_w[bi] = sum(w * push_w[mi] for mi, w in zip(m_list, wts))
        all_idx = np.flatnonzero(np.abs(push_w).max(1) > 1e-6)
        M_b = gu.bone_mats(rig, gnames)
        A_all = np.einsum("ng,gij->nij", W_ob[all_idx], M_b)[:, :3, :3]
        d_rest = np.zeros_like(push_w)
        d_rest[all_idx] = np.linalg.solve(A_all, push_w[all_idx][..., None])[..., 0]
        active_keys = [(kn, val) for kn, val in bvals.items() if kn in kb_map and val > 1e-4]
        sum_w = sum(val for _, val in active_keys)
        if sum_w > 1e-4:
            step_k = d_rest / sum_w
            for kn, _ in active_keys:
                k_item = kb_map[kn]
                cur_k = np.array([v.co for v in k_item.data], float) + step_k
                k_item.data.foreach_set("co", cur_k.ravel())
    if kb:
        me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data], float).ravel())
    me.update()
    cl.set_keys([body, ob], {})
    pg.reset_pose(rig)


def finalize_piece(s, ob, rig, skin, body, dense=False, sit=True, legs_ob=None):
    """Decimate layered surfaces (keeping custom geometry), drop loose bits, restore own UVs, mark sharp and drape Seated key."""
    if s == "arms":
        drop_glove_layer(ob)
    elif not dense:
        own = np.zeros(len(ob.data.vertices))
        ob.data.attributes["propio"].data.foreach_get("value", own)
        ob.data.calc_loop_triangles()
        mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
        print("%s: capas %d, piezas sueltas %d" % (s, len(ob.data.loop_triangles) - mine, mine))
        gr.LIGHT_CAP = 0.0010 if s == "legs" else (CHEST_LIGHT_CAP if s == "chest" else 0.0018)
        gr.lighten(ob, rig, mine + TRIS[s])
    gr.drop_loose(ob)
    if s == "chest":
        if "_dm_bounds" in ob:
            z0_d, z1_d, hw_d, hipf_d, mat_cloth, mat_facing = ob["_dm_bounds"]
            _strip_diamond_faces(ob, float(z0_d), float(z1_d), float(hw_d), float(hipf_d), int(mat_cloth), int(mat_facing))
            _enforce_diamond_skin_clear(ob, rig, skin, body, float(z0_d), float(z1_d), float(hw_d), float(hipf_d), int(mat_cloth), int(mat_facing))
        _enforce_mozzetta_clear(ob, rig, skin, body)
    gr.own_uv(ob)
    ob.data.set_sharp_from_angle(angle=math.radians(42))
    if sit and s == "legs":
        sit_drape(ob, body, rig, skin)
    elif sit and s == "chest":
        sit_drape_chest(ob, body, rig, skin, legs_ob=legs_ob)


# ------------------------------------------------------------------ hair drape, checks, measure(), sheets & export

BODY = gu.BODY
VAR_BUST = None


def wear_hair(body, rig, style="media_melena"):
    """Hairstyle on the head via sombrero_mago.Wig."""
    return sm.Wig(body, rig, style)


def drape_hair_over_chest(wig, chest_ob):
    """Lay hair strands below HAIR_MOZZETTA_Z_MAX cleanly outside the mozzetta/bodice so hair never clips the capelet."""
    if wig is None or chest_ob is None:
        return
    wig.loose()
    dg = bpy.context.evaluated_depsgraph_get()
    e_ch = chest_ob.evaluated_get(dg)
    me_ch = e_ch.to_mesh()
    me_ch.calc_loop_triangles()
    V_ch = np.array([tuple(e_ch.matrix_world @ v.co) for v in me_ch.vertices], float)
    T_ch = np.array([tuple(t.vertices) for t in me_ch.loop_triangles], int)
    e_ch.to_mesh_clear()
    if not len(T_ch):
        return
    N_ch = bf.vnormals(V_ch, T_ch)
    bvh_ch = BVHTree.FromPolygons([tuple(p) for p in V_ch], [tuple(t) for t in T_ch])

    for o in wig.hair:
        me = o.data
        Mw = np.array(o.matrix_world)
        Mi = np.linalg.inv(Mw)
        P = np.array([v.co for v in me.vertices], float) @ Mw[:3, :3].T + Mw[:3, 3]
        Q = P.copy()
        E = np.array([e.vertices[:] for e in me.edges], int)
        moved = np.zeros(len(Q), bool)
        for i, p in enumerate(Q):
            if p[2] > HAIR_MOZZETTA_Z_MAX:
                continue
            loc, _, fi, d = bvh_ch.find_nearest(Vector(p), 0.045)
            if loc is None:
                continue
            loc_a = np.array(loc)
            tri = T_ch[fi]
            nc = unit((N_ch[tri] * bf.bary_of(V_ch, tri, loc_a)[:, None]).sum(0))
            sd = float((p - loc_a) @ nc)
            if sd < HAIR_MOZZETTA_CLEAR:
                Q[i] = loc_a + nc * HAIR_MOZZETTA_CLEAR
                moved[i] = True
        if moved.any() and len(E):
            D = Q - P
            cnt = np.maximum(np.bincount(E.ravel(), minlength=len(Q)), 1).astype(float)[:, None]
            for _ in range(HAIR_MOZZETTA_SMOOTH):
                mean = np.stack([
                    np.bincount(E[:, 0], D[E[:, 1], c], len(Q)) + np.bincount(E[:, 1], D[E[:, 0], c], len(Q))
                    for c in range(3)
                ], 1) / cnt
                D = np.where((Q[:, 2] <= HAIR_MOZZETTA_Z_MAX + 0.02)[:, None], 0.5 * D + 0.5 * mean, D)
            Q = P + D
            for i, p in enumerate(Q):
                if p[2] > HAIR_MOZZETTA_Z_MAX:
                    continue
                loc, _, fi, _ = bvh_ch.find_nearest(Vector(p), 0.045)
                if loc is not None:
                    loc_a = np.array(loc)
                    tri = T_ch[fi]
                    nc = unit((N_ch[tri] * bf.bary_of(V_ch, tri, loc_a)[:, None]).sum(0))
                    if float((p - loc_a) @ nc) < HAIR_MOZZETTA_CLEAR:
                        Q[i] = loc_a + nc * HAIR_MOZZETTA_CLEAR
        R = Q @ Mi[:3, :3].T + Mi[:3, 3]
        me.vertices.foreach_set("co", R.ravel())
        me.update()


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
    full = np.concatenate([la.reshape(lh_act, lw, 4), top], axis=0)
    h_tot, w_tot = full.shape[:2]
    img = bpy.data.images.new("_pair_tmp", w_tot, h_tot, alpha=False)
    img.pixels.foreach_set(full.ravel())
    img.filepath_raw, img.file_format = out_path, "PNG"
    img.save()
    bpy.data.images.remove(img)
    return out_path


def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, wig=None):
    """Render 8 combined seed looks (front and 3/4, hair on) with 1-line Spanish labels into SHEET_DIR/peregrino_semillas[_b100].png."""
    import vestido_maga as vm
    bkey = VAR_BUST or "b35"
    suffix = ("_" + VAR_BUST) if VAR_BUST else ""
    tiles_dir = os.path.join(ap.OUT, "_tiles_peregrino_semillas" + suffix)
    os.makedirs(tiles_dir, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)
    own_scene = body is None or rig is None or obs is None
    if own_scene:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["peregrino_%s_f" % NAMES[s]] for s in SLOTS]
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
    by = {_slot_key(o): o for o in obs}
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
        lg = legs(C, body, rig, skin, keys, cfg_l)
        set_skirt_surface(lg)
        ch = chest(C, body, rig, skin, keys, cfg_c)
        finalize_piece("chest", ch, rig, skin, body, sit=False)
        finalize_piece("legs", lg, rig, skin, body, sit=False)
        objs = [o for o in (gloves, boots, ch, lg) if o is not None]
        cl.set_keys([body] + objs, BODY[bkey])
        gu.poses()["abajo"](rig, 1.0)
        bpy.context.view_layer.update()
        drape_hair_over_chest(wig, ch)
        for o in wig.hair:
            o.hide_render = False
        f_path = os.path.join(tiles_dir, "s%d_f.png" % sd)
        q_path = os.path.join(tiles_dir, "s%d_34.png" % sd)
        pair_path = os.path.join(tiles_dir, "s%d_pair.png" % sd)
        ap.tile(rig, 0, "", f_path, 0.56 * H, 1.22 * H)
        ap.tile(rig, 30, "", q_path, 0.56 * H, 1.22 * H)
        pairs.append(_pair_with_label(f_path, q_path, label_es(sd, cfg_c, cfg_l), pair_path))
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
    out_path = os.path.join(SHEET_DIR, "peregrino_semillas%s.png" % suffix)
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
    by = {_slot_key(o): o for o in obs}

    def shot(name, pose, rz, pivot=0.56, ortho=1.22, keys="b35", only=None, hide=(), bare=False):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs and obs[0].data.shape_keys else {}
        cl.set_keys([body] + obs, k)
        body.hide_render = bool(bare)
        for n, o in by.items():
            o.hide_render = (only is not None and n not in only) or n in hide
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        for slot_n in ("pecho", "piernas"):
            if slot_n in by and by[slot_n].data.shape_keys and "Sentada" in by[slot_n].data.shape_keys.key_blocks:
                by[slot_n].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        bpy.context.view_layer.update()
        if not bare and "cabeza" not in hide:
            drape_hair_over_chest(wig, by.get("pecho"))
        for o in wig.hair:
            o.hide_render = bool(bare) or "cabeza" in hide
        path = os.path.join(TILES, name + ".png")
        ap.tile(rig, rz, "", path, pivot * H, ortho * H)

    for n, rz in (("frente", 0), ("34", 30), ("perfil", 90), ("espalda", 180), ("34izq", -35), ("34atras", 145)):
        shot(n, "abajo", rz)
    shot("c_muceta", "abajo", 12, 0.77, 0.32)
    shot("c_espalda", "abajo", 168, 0.69, 0.34)
    shot("c_estola", "abajo", 10, 0.44, 0.44)
    shot("c_cinto", "abajo", 0, 0.58, 0.34)
    shot("c_bolsa", "abajo", -65, 0.54, 0.34)
    shot("c_estuche", "abajo", 65, 0.54, 0.34)
    shot("c_cenefa", "abajo", 28, 0.42, 0.38)
    shot("c_manga", "abajo", 55, 0.66, 0.44)
    shot("c_guante", "abajo", 75, 0.50, 0.34)
    shot("c_libro", "abajo", -55, 0.50, 0.36)
    shot("c_incensario", "abajo", 55, 0.50, 0.36)
    shot("c_botas", "abajo", 30, 0.18, 0.40)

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

    base_tiles = [os.path.join(TILES, x + ".png") for x in ("frente", "34", "espalda", "perfil", "34izq", "34atras", "p_guardia", "p_sentada")]
    if all(os.path.exists(p) for p in base_tiles):
        pg.stitch([base_tiles[:4], base_tiles[4:]], os.path.join(SHEET_DIR, "peregrino.png"))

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
            pg.stitch([det_tiles[:2], det_tiles[2:]], os.path.join(SHEET_DIR, "peregrino_detalle.png"))

    if not which or "semillas" in which:
        variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig)

    wig.remove()
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    """Skin penetration per piece & part (PEN), nipple cover, and sewn-on GAP clearances (< 3 mm)."""
    P = gu.poses()
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm); PEZON: vertices sin tela")
    nip = np.where((skin.warm < 0.3) & (np.abs(skin.P0[:, 0]) > 0.03) & (np.abs(skin.P0[:, 1]) < 9))[0]
    nip = nip[np.argsort(skin.P0[nip, 1])]
    tips = [next(i for i in nip if skin.P0[i, 0] * s > 0) for s in (1, -1)]

    ch_ref = next((o for o in obs if "pecho" in o.name), None)
    bod_band_tris = []
    skin_tris_dm = []
    if ch_ref is not None and "_dm_bounds" in ch_ref:
        z0_d, z1_d, hw_d, hipf_d, mat_cloth, _ = ch_ref["_dm_bounds"]
        z0_d, z1_d, hw_d, hipf_d, mat_cloth = float(z0_d), float(z1_d), float(hw_d), float(hipf_d), int(mat_cloth)
        ch_me = ch_ref.data
        ch_me.calc_loop_triangles()
        T_ch = np.array([t.vertices[:] for t in ch_me.loop_triangles], int)
        M_ch = np.array([ch_me.polygons[t.polygon_index].material_index for t in ch_me.loop_triangles], int)
        P_ch = np.zeros(len(ch_me.vertices), dtype=int)
        if "parte" in ch_me.attributes:
            pv_ch = np.zeros(len(ch_me.vertices), dtype=np.float32)
            ch_me.attributes["parte"].data.foreach_get("value", pv_ch)
            P_ch = np.round(pv_ch).astype(int)
        if len(T_ch):
            V0_ch = np.array([v.co for v in ch_me.shape_keys.key_blocks[0].data], float) if ch_me.shape_keys else np.array([v.co for v in ch_me.vertices], float)
            back_ch = (V0_ch[:, 1] + hipf_d) > 0.0
            d_dm_ch = np.where(back_ch, _diamond_sdf_2d(np.abs(V0_ch[:, 0]), V0_ch[:, 2], z0_d, z1_d, hw_d), 9.0)
            is_bod_ch = (M_ch == mat_cloth) & (P_ch[T_ch] == PART_ID["bodice"]).all(1)
            band_mask = is_bod_ch & back_ch[T_ch].all(1) & (d_dm_ch[T_ch] >= -0.005).all(1) & (d_dm_ch[T_ch] <= DIAMOND_SKIN_BAND).any(1)
            bod_band_tris = [tuple(int(v) for v in t) for t in T_ch[band_mask]]
            torso_mask = (skin.warm[skin.T] < 0.72).any(1) & (skin.wleg[skin.T] < 0.72).any(1)
            skin_tris_dm = [tuple(int(v) for v in t) for t in (skin.T[torso_mask] if torso_mask.any() else skin.T)]

    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "guardia", "correr", "arriba", "sentada"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            for o in obs:
                if o.data.shape_keys and "Sentada" in o.data.shape_keys.key_blocks:
                    o.data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((_slot_key(o),) + cl.inside(body, skin, o)) for o in obs)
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
                    bvh_skin_dm = BVHTree.FromPolygons([tuple(p) for p in B], skin_tris_dm)
                    bvh_bod_dm = BVHTree.FromPolygons(V_ch_eval, bod_band_tris)
                    n_cruces = len(bvh_bod_dm.overlap(bvh_skin_dm))
            print(line)
            if n_cruces is not None:
                print("  %-8s %-9s rombo espalda piel: %d cruces" % (tag, pose, n_cruces))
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

    # Rigid-part and sewn-on clearance report at b0 and b100: GAP <part> max_mm median_mm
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
            slot_key = _slot_key(o)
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
            bodice_T = T_c[(P_c[T_c].max(1) == PART_ID["bodice"])] if len(T_c) else np.zeros((0, 3), int)
            stole_T = T_c[(P_c[T_c].max(1) == PART_ID["stole"])] if len(T_c) else np.zeros((0, 3), int)
            moz_T = T_c[(P_c[T_c].max(1) == PART_ID["mozzetta"])] if len(T_c) else np.zeros((0, 3), int)
            belt_T = T_c[(P_c[T_c].max(1) == PART_ID["waist_belt"])] if len(T_c) else np.zeros((0, 3), int)
            pouch_T = T_c[(P_c[T_c].max(1) == PART_ID["pouch"])] if len(T_c) else np.zeros((0, 3), int)

            bvh_skin_bodice = _merge_bvh([(V_c, bodice_T)])
            bvh_skin_bodice_stole = _merge_bvh([(V_c, bodice_T), (V_c, stole_T)])
            bvh_moz = BVHTree.FromPolygons([tuple(p) for p in V_c], [tuple(t) for t in moz_T]) if len(moz_T) else bvh_skin_bodice
            bvh_belt = BVHTree.FromPolygons([tuple(p) for p in V_c], [tuple(t) for t in belt_T]) if len(belt_T) else bvh_skin_bodice
            bvh_pouch = BVHTree.FromPolygons([tuple(p) for p in V_c], [tuple(t) for t in pouch_T]) if len(pouch_T) else bvh_belt
            hang_pairs = [(V_c, bodice_T), (V_c, belt_T)]
            if "piernas" in dat:
                V_l, T_l, _, _ = dat["piernas"]
                hang_pairs.append((V_l, T_l))
            bvh_hang_under = _merge_bvh(hang_pairs)

            ref_bvh["bodice_rim"] = ("pecho", bvh_skin_bodice)
            ref_bvh["back_diamond_rim"] = ("pecho", bvh_skin_bodice)
            ref_bvh["mozzetta"] = ("pecho", bvh_skin_bodice_stole)
            ref_bvh["mozzetta_buttons"] = ("pecho", bvh_moz)
            ref_bvh["mozzetta_trim"] = ("pecho", bvh_moz)
            ref_bvh["dress_band"] = ("pecho", bvh_skin_bodice)
            ref_bvh["stole"] = ("pecho", bvh_hang_under)
            for pn in ("cord", "tassel"):
                ref_bvh[pn] = ("pecho", bvh_hang_under)
            ref_bvh["waist_belt"] = ("pecho", bvh_skin_bodice)
            ref_bvh["belt_buckle"] = ("pecho", bvh_belt)
            ref_bvh["pouch"] = ("pecho", bvh_hang_under)
            ref_bvh["pouch_sprig"] = ("pecho", bvh_pouch)
            ref_bvh["scroll_case"] = ("pecho", bvh_hang_under)
            ref_bvh["scroll_attach"] = ("pecho", bvh_belt)
            for pn in ("sleeve_top_band_L", "sleeve_top_band_R", "armlet_L", "armlet_R"):
                ref_bvh[pn] = ("pecho", bvh_skin)
            for pn in ("book", "book_chain", "censer", "censer_chain"):
                ref_bvh[pn] = ("pecho", bvh_hang_under)
            for pn in ("book_attach", "censer_attach"):
                ref_bvh[pn] = ("pecho", bvh_belt)

        for pn in ("gloves_band_L", "gloves_band_R"):
            ref_bvh[pn] = ("guantes", bvh_skin)

        if "piernas" in dat:
            V_l, T_l, _, P_l = dat["piernas"]
            skirt_T = T_l[(P_l[T_l].max(1) == PART_ID["skirt"])] if len(T_l) else np.zeros((0, 3), int)
            bvh_skirt = BVHTree.FromPolygons([tuple(p) for p in V_l], [tuple(t) for t in skirt_T]) if len(skirt_T) else bvh_skin
            ref_bvh["slit_rim"] = ("piernas", bvh_skirt)
            ref_bvh["skirt_hem_band"] = ("piernas", bvh_skirt)
            ref_bvh["dress_band_skirt"] = ("piernas", bvh_skirt)

        if "botas" in dat:
            V_f, T_f, M_f, P_f = dat["botas"]
            boot_cuff_T = T_f[np.isin(M_f, (LEA, LEA2)) & (P_f[T_f[:, 0]] == 0)] if len(T_f) else np.zeros((0, 3), int)
            bvh_boot_skin = _merge_bvh([(V_f, boot_cuff_T)])
            for pn in ("boot_knee_band_L", "boot_knee_band_R"):
                ref_bvh[pn] = ("botas", bvh_boot_skin)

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
            print("  GAP %-22s %6.2f %6.2f  contact(p25) %6.2f  closest %5.2f" % (pn, float(dists.max()), float(np.median(dists)), float(np.percentile(dists, 25)), float(dists.min())))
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
    built = {"legs": legs(C, body, rig, skin, keys, cfg_l)}
    set_skirt_surface(built["legs"])
    built.update({
        "chest": chest(C, body, rig, skin, keys, cfg_c),
        "arms": arms(C, body, rig, skin, keys),
        "feet": feet(C, body, rig, skin, keys),
    })
    for s in ("legs", "arms", "feet", "chest"):
        finalize_piece(s, built[s], rig, skin, body, dense=dense, sit=(s in ("legs", "chest")), legs_ob=built.get("legs"))
    return built


def export(built=None, seed=0):
    """Export peregrino_pecho_s<k>_f.fbx and peregrino_piernas_s<k>_f.fbx (k = index in SHEET_SEEDS), and at k == 0 also gloves, boots and maps."""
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
        tmp = os.path.join(ap.OUT, "_tmp_export_peregrino_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp
    try:
        for s in slots:
            bpy.ops.wm.open_mainfile(filepath=src_blend)
            src_name = "peregrino_%s_f" % NAMES[s]
            name = "peregrino_%s_s%d_f" % (NAMES[s], k) if s in ("chest", "legs") else src_name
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
            assert len(set(names)) == len(names) and all(n.startswith("peregrino_") for n in names), names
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
        print("  sheet[%d] seed=%d: %s" % (k_s, sd_s, label_es(sd_s, cc_s, cl_s)))
    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["peregrino_%s_f" % NAMES[s]] for s in SLOTS]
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
    for s in ("legs", "chest", "arms", "feet"):
        if s in only or (s == "legs" and "chest" in only):
            built[s] = builders[s]()
            if s == "legs":
                set_skirt_surface(built[s])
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
    print("JUEGO peregrino: %d triangulos" % tot)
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
