"""The woman's Common elven archer cloth armour (BASE, seed 0) and independent piece seed variants,
on bruja_maga's and cuero_juegos's machinery:

- pecho (`arquera_pecho_f`): fitted green linen tunic to the hips with a 10-point leaf hem and an
  embroidered cream vine band (`arquera_ribete` via gr.Cloth2K) above it (`top`: `tunic` | `crop`),
  four necklines (`neck`: `collar` stand collar with green-patinated brass leaf clasp | `v` deep V
  bridged cleanly across bust 0..100 with cream piping | `one_shoulder` right shoulder covered &
  left shoulder bare | `halter` neck band with bare shoulders & upper back), three sleeve options
  (`sleeves`: `wraps` close dark linen sleeves with crossed cream cord | `detached` mid-upper-arm
  with cream top band & crossed cord | `none`), and a short leaf-pointed wool capelet with fallen
  hood behind the shoulders and leaf clasp at the throat (`capelet`: `on` | `off`, forced `off` on
  `one_shoulder` and `halter`).
- brazales (`arquera_brazales_f`): leather archer's bracers on both forearms with a raised tooled
  leather leaf emblem on the outer forearm and laced front-inner seam with eyelets.
- piernas (`arquera_piernas_f`): close dark linen shorts (always, covering crotch/buttocks/painted
  briefs above `PANTY_TOP`), low leather belt on the hips with a green-patinated brass leaf buckle (only loincloth/slit with the pouch; the rest stitch the pouch to the waistband),
  optional right-hip leather pouch (`gear`: `pouch` | `none`), and hanging skirt (`skirt`: `leaf`
  overlapping leaf panels to mid-thigh | `mini` leaf panels high on thigh | `loincloth` long front
  & back panels to knee with bare hip sides showing shorts | `slit` calf-length front & back panels
  open high on both thighs).
- botas (`arquera_botas_f`): soft dark leather knee boots with a dark linen cuff cut in downward leaf
  points and two buckled leather straps.

Human style (seeds >= HUMAN_SEED0 = 100, author 2026-12-06): the same cuts and cloth without the elven marks (straight
hems, darker linen guard band, round toggles, plain buckle, cross-laced V, sleeves of the shirt's own linen without cords,
plain bracers, straight boot cuff, village dyes);
exported as arquera_pecho/piernas_s8..s11_f plus arquera_brazales_h_f and arquera_botas_h_f.
    blender ... arquera_comun.py -- seed=100 nokeys feet foto=semillas semillas=100,170,125,123 [bustosem=b100]   (arquera_humana_semillas*.png)
    blender ... arquera_comun.py -- seed=100 nosheet export        (then 170, 125, 123)

Run lines:
    blender --background --factory-startup --python arquera_comun.py -- [seed=N] [nosheet] [medir] [foto=...] [px=600] [semillas=0,25,...]
    blender --background --factory-startup --python arquera_comun.py -- seed=N nosheet export        (export each seed in SHEET_SEEDS; run 0 last or mapas alone)
    blender --background --factory-startup --python arquera_comun.py -- mapas                        (2K grey linen/wool & coloured maps only)
    blender --background --factory-startup --python arquera_comun.py -- solohoja foto=semillas [bustosem=b100] [px=600]
    blender --background --factory-startup --python arquera_comun.py -- [nokeys] [denso] [chest] [arms] [legs] [feet]

Out: salida/Armaduras/arquera_comun_f.blend, tiles in salida/Armaduras/_tiles_arquera_comun/,
sheets in docs/galeria/personajes/arquera_comun/ (`arquera_comun.png`, `arquera_semillas.png`,
`arquera_semillas_b100.png`), FBXs and 2K textures in Juego/Assets/Resources/Armaduras/.
"""
import itertools
import math
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_arquera_comun")
SHEET_DIR = os.path.join(GALLERY, "arquera_comun")

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

sys.path.insert(0, HERE)
import adornos  # noqa: E402
import comun  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit

RARITY, SETNAME = "Comun", "de Arquera Comun"
KIT = os.path.join(ap.OUT, "arquera_comun_f.blend")
GAME = os.environ.get("GAME_OUT") or os.path.normpath(
    os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras")
)
NAMES = dict(chest="pecho", arms="brazales", legs="piernas", feet="botas")
SLOTS = tuple(NAMES)

# Material slot indices (8 materials)
LINEN, LINEN2, WOOL, RIBETE, CORD, LEA, LEA2, HOJA = range(8)
TRIS = dict(chest=10600, arms=5200, legs=8600, feet=4600)

# ------------------------------------------------------------------ named geometry measures (metres / radians)

BODY = gu.BODY
VAR_BUST = None
BUST_DY_MAX = 0.095                           # nipple forward travel from Basis to Bust_Max

# Torso / neckline / tunic / crop measures
BODICE_EASE = 0.0068                          # fitted bodice clearance over skin
COLLAR_H = 0.044                              # stand collar height above Neck bone
COLLAR_PIPING_W = 0.0060                      # cream piping width along cut necklines / crop edge
COLLAR_PIPING_T = 0.0014                      # piping proud thickness
V_NECK_Z = (1.192, 1.402)                     # V neckline bottom apex (above crop valley) & shoulder top
V_NECK_W = 0.048                              # V half-width at shoulder top
V_NECK_GROW_W = 0.010                         # extra V width fraction across large bust
V_NECK_TIP_R = 0.006                          # rounded V bottom tip radius
V_NECK_NAPE_Z = 0.004                         # V neckline back nape drop relative to Neck bone
V_NECK_X_OUT = (0.125, 0.104)                 # bodice front reference outer width (lower, upper)
V_NECK_ZFADE = (1.06, 1.34)                   # vertical blend range for bridged V projection
V_NECK_ZFADE_CROP = 1.16                      # crop: bridge starts above the underbust hem (it jagged the hem and hid its piping)
V_NECK_NEAR_U = (0.35, 0.80)                  # across this V-to-side span the bridge target turns from front ray to nearest point

ONE_SH_Z_RIGHT = 0.008                        # right shoulder top offset above Neck bone (-X covered)
ONE_SH_Z_LEFT = 1.242                         # diagonal edge height at left armpit (+X bare)
ONE_SH_LEFT_CUT = 1.258                       # minimum diagonal clearance above left nipple

HALTER_BAND_LOW = -0.008                      # halter neck collar lower edge relative to Neck bone
HALTER_BAND_HI = 0.024                        # halter neck collar top edge relative to Neck bone
HALTER_BACK_Z = 1.186                         # bare back edge height below shoulder blades
HALTER_W_CHEST = 0.148                        # outer cup width at nipple height (keeps outer bust covered)
HALTER_W_NECK = 0.056                         # strap convergence width entering neck collar

TUNIC_POINTS = 10                             # leaf points round tunic bottom hem
TUNIC_VALLEY_Z = 0.910                        # valley between tunic leaf points
TUNIC_POINT_D = 0.040                         # leaf tip drop -> tip at 0.870 m
TUNIC_BELT_PINCH_Z = (0.938, 0.972)           # belt band where tunic tucks closer under hip belt
TUNIC_BELT_EASE = 0.0036                     # tunic ease under the hip belt (clear of skirt top & belt)
TUNIC_HEM_FLARE = 0.0158                      # outward tunic hem flare below belt over skirt
TUNIC_VINE_Z = (0.916, 0.938)                 # cream embroidered vine band height above tunic points
TUNIC_VINE_OFF = 0.0014                       # vine trim band proud height above tunic surface
TUNIC_VINE_NU = 81                            # columns along embroidered vine band
TUNIC_VINE_NV = 5                             # rows across embroidered vine band

# Tunic looks, two cuts (author 2026-12-08: «si es separada, que se vea el ombligo o algo de piel; si es junta, vestido»):
# cfg["cut"] "short" = a top over a separate skirt, cut above the navel; "dress" = one piece with its own skirt (arquera_vestido);
# "long" (no cut key) = the 2026-12-06 tunic over the skirt, kept for the old sheets.
CUT = ["short"]                               # the cut variant_chest gives tunic looks (main: `vestido` builds the dress)
NAVEL_Z = 1.045                               # measured on humano_f (deepest front point between 0.98 and 1.12)
SHORT_VALLEY_Z = NAVEL_Z + 0.040              # short elven tunic: valleys between the leaf points ...
SHORT_POINT_D = 0.032                         # ... and tips 8 mm above the navel: belly and navel bare over the skirt
SHORT_HUMAN_HEM_Z = NAVEL_Z + 0.020           # short human tunic: straight hem 2 cm above the navel
DRESS_HEM_Z = 0.945                           # dress bodice ends here, hidden under the skirt's top (SKIRT_TOP 0.962)
DRESS_TUCK_EASE = 0.0060                      # under the skirt's top the bodice goes in to this (inside the panels; the loincloth's bare sides: its hem)
DRESS_YOKE_RAMP = (0.020, 0.002)              # m over SKIRT_TOP: the bodice eases out to the built skirt's top edge, flush (dress_yoke_flush)
DRESS_SEAM_BAND = 0.016                       # m each side of SKIRT_TOP: cloth normals lean horizontal, no light line at the join
DRESS_SEAM_MIN_XY = 0.35                      # ... except corners facing mostly up or down (hems, rims), left as they are
DRESS_TRIM_W = 0.0055                        # vertical cream trims on the bodice: the skirt panels' bound sides (hang 5.5 mm) ...
DRESS_TRIM_T = 0.0014                         # ... proud this much, from the skirt top ...
DRESS_TRIM_TOP_H = 0.80                       # ... up to under the bust (normalized bust height; the crop hem's 0.775)
DRESS_TRIM_NZ = 36                            # rows along each trim

CROP_POINTS = 10                              # leaf points along crop underbust hem
CROP_BOT_H = 0.775                            # normalized bust height of crop valleys under bust
CROP_POINT_H = 0.115                          # normalized bust height drop for crop leaf tips

# Sleeves (wraps & detached) & crossed cream cords
SLEEVE_EASE = 0.0020                          # close sleeve ease (tucks inside forearm bracer)
SLEEVE_START_X = 0.016                        # inset past UpperArm bone inside covered armhole
SLEEVE_START_X_V = 0.000                      # V tunics: sleeve starts at the shoulder joint, tucked under the armhole, so
                                              # lowering the arm opens no skin lens at the shoulder tip
V_ARM_CUT = 0.85                              # sleeved V: bodice covers the shoulder tip up to this arm weight (other necks 0.48)
ARMHOLE_PIPE_X = 0.080                        # piping loops wholly past this |x| on one side are sleeved armholes
SLEEVE_DETACHED_T = 0.44                      # UpperArm->Elbow fraction where detached sleeve begins
SLEEVE_END_S = 0.36                           # Elbow->Hand fraction (tucks inside bracer s0=0.24)
SLEEVE_N = 28                                 # circumferential samples around arm
SLEEVE_ROWS = 22                              # longitudinal rings along sleeve
SLEEVE_THICK = 0.0014                         # rim thickness at detached / wrist openings
SLEEVE_BAND_LEN = 0.022                       # cream band height at top of detached / bare-shoulder sleeve
SLEEVE_BAND_LIFT = 0.0022                     # proud height of cream top band
SLEEVE_CORD_END_S = 0.18                      # crossed cord stops above bracer start (s=0.24)
SLEEVE_CORD_R = 0.0024                        # radius of crossed sleeve cords
SLEEVE_CORD_STEPS = 44                        # samples along each spiral cord pass
SLEEVE_CORD_TURNS = 2.0                       # full diagonal turns from top to cord end

# Wool capelet, fallen hood & leaf clasp
CAPE_AXIS = (0.0, 0.036)                      # shoulder ray axis (x, y)
CAPE_TOP_Z = 1.444                            # collar base height
CAPE_DROP = (0.145, 0.210, 0.225)             # capelet drop (front, shoulder, back)
CAPE_POINTS = 8                               # leaf points round capelet lower edge
CAPE_SUB = 6                                  # half-tooth columns
CAPE_POINT_D = 0.048                          # leaf tip depth around capelet hem
CAPE_EASE = 0.0110                            # capelet ease over shoulders & bodice
CAPE_NV = 16                                  # vertical grid rows on capelet
CAPE_OPEN_TOP = 0.16                          # closed throat V gap (rad)
CAPE_OPEN_BOT = 0.36                          # open front hem spread (rad)
CAPE_OPEN_V = (0.44, 0.68)                    # wider front V capelet opening when worn with V neck
CAPE_PIPE_W = 0.010                           # width of cream cord edging along capelet lower hem
CAPE_LOW_SKIN_Z = 1.24                        # arms-down skin below this is left out of the capelet's rays (the man lifts it by his neck)
CAPE_RAY_Z = (1.445, 1.12)                    # capelet ray rows, top to bottom
CAPE_AX_Z = 1.25                              # height of the capelet's outward axis

HOOD_NU = 31                                  # lateral columns of fallen hood
HOOD_NV = 18                                  # roll-down rows of fallen hood
HOOD_PHI = 1.05                               # half angle round neck back (rad)
HOOD_TOP_Z = 1.444                            # hood collar join height
HOOD_SIDE_DROP = 0.028                        # side drop from nape toward collarbones
HOOD_LEN = (0.115, 0.175)                     # hood length (sides, center back nape)
HOOD_COLLAR_EASE = 0.0065                     # hood base ease over collar
HOOD_COWL_MAX = 0.028                         # fallen cowl fold bulge
HOOD_TUCK_EASE = 0.0040                       # rolled lower rim ease against capelet back
HOOD_ROLL_TUCK = 0.80                         # u parameter where cowl rolls under

CLASP_Z = 1.386                               # leaf clasp height at front throat when capelet is on
COLLAR_CLASP_Z = 1.432                        # leaf clasp height on stand collar when capelet is off
CLASP_LIFT = 0.0028                           # outward clearance of leaf clasp backing
LEAF_CLASP_LEN = 0.034                        # bronze/patinated leaf clasp length
LEAF_CLASP_W = 0.013                          # leaf clasp half-width

# Forearm archer bracers (arquera_brazales_f)
BRACER_S0 = 0.24                              # Elbow->Hand start (~1/4 below elbow, over sleeve end)
BRACER_S1 = 0.88                              # stops 3 cm before wrist (hand & fingers stay bare)
BRACER_ZIG = 0.014                            # scalloped top cuff teeth depth
BRACER_EASE = 0.0046                          # clears dark sleeve (0.0020) cleanly
BRACER_CUFF_W = 0.0070                        # top/bottom leather border piping width
BRACER_CUFF_T = 0.0018                        # cuff piping proud thickness
BRACER_LACE_PHI = -1.70                       # front-inner seam angle for crossed lacing
BRACER_LACE_W = 0.014                         # lacing gap half-offset across inner seam
BRACER_LACE_CROSS = 5                         # X crossings along forearm bracer
BRACER_LACE_R = 0.0020                        # cord lace radius
BRACER_LEAF_PHI = 0.12                        # outer-radial forearm face for tooled leaf emblem
BRACER_LEAF_LEN = 0.072                       # tooled leaf emblem length along forearm
BRACER_LEAF_W = 0.022                         # tooled leaf half-width

# Piernas: dark shorts, low hip belt + leaf buckle, right-hip pouch, 4 skirt silhouettes
SHORTS_TOP = 0.976                            # >= PANTY_TOP (0.964) + 1.2 cm: hides painted briefs
SHORTS_IN = -0.026                            # inner thigh edge relative to crotch
SHORTS_OUT = 0.016                            # outer hip edge relative to crotch
SHORTS_EASE = 0.0022                          # snug dark linen shorts ease

SKIRT_TOP = 0.962                             # skirt yoke waist height inside hip belt
BELT_SKIRTS = ("loincloth", "slit")             # only these side-panel skirts (with the pouch) keep the hip belt (author 2026-12-06: belt off on most)
BELT_Z = 0.955                                # low hip belt centerline
BELT_W = 0.030                                # hip belt width
BELT_T = 0.0092                               # hip belt proud thickness over shorts (clears tunic waist)
HIP_RIGID_BAND = (0.912, 0.932, 0.978, 0.998)  # z: blend in, all-Hips from, all-Hips to, blend out (belt 0.940..0.970)
BELT_BUCKLE_LEN = 0.044                      # horizontal span of twin-leaf belt buckle
BELT_BUCKLE_H = 0.034                         # vertical height of belt buckle
POUCH_T = -1.05                               # right hip angle (-X side) for small archer pouch
POUCH_DIM = (0.068, 0.076, 0.030)             # pouch width, height, depth
POUCH_TOP_Z = 0.942                           # pouch top anchor height below belt
POUCH_BOT_Z = 0.866                           # pouch bottom reference height

VINE_U, VINE_V = 0.24, 0.024                  # 2K embroidered vine tile length & strip width

SKIRT_LEAF_VALLEY = 0.770                     # leaf skirt under-panel valley Z (mid-thigh)
SKIRT_LEAF_DROP = 0.072                       # leaf skirt sharp point depth -> tip ~0.698
SKIRT_MINI_VALLEY = 0.855                     # mini skirt valley Z (high on thigh)
SKIRT_MINI_DROP = 0.056                       # mini sharp leaf drop -> tip ~0.799
SKIRT_LOIN_HALF = 0.48                        # half angular span of loincloth front & back panels
SKIRT_LOIN_FRONT_Z = 0.575                    # front loincloth knee tip Z (sides ~0.635)
SKIRT_LOIN_BACK_Z = 0.545                     # back loincloth knee tip Z (sides ~0.605)
SKIRT_SLIT_Z = 0.445                          # calf-length slit skirt hem valley Z
SKIRT_SLIT_DROP = 0.036                       # gentle scalloped point depth on slit skirt
SKIRT_SLIT_HALF_F = 0.92                      # open high on both thighs: front panel half-angle
SKIRT_SLIT_HALF_B = 1.12                      # back panel half-angle (open sides on thighs)
SKIRT_SLIT_APEX_Z = 0.905                     # upper closed hip band splits open cleanly below 0.905

# Boots (arquera_botas_f)
BOOT_Z0 = 0.148                               # boot shaft ankle overlap with last_boot
BOOT_Z1 = 0.444                               # knee-high boot shaft top
BOOT_CUFF_Z0 = 0.362                          # leaf-pointed cuff bottom tips (valley ~0.404)
BOOT_CUFF_Z1 = 0.454                          # cloth cuff top edge
BOOT_CUFF_ZIG = (6, 0.042, "pico")            # 6 downward leaf points round each calf
BOOT_CUFF_EASE = 0.0102                       # cuff over leather shaft (0.0056)
BOOT_STRAPS = ((0.215, 0.015), (0.335, 0.015))  # ankle + upper calf buckled straps
BOOT_STRAP_T = 0.0026                         # boot strap leather thickness
BOOT_TOECAP_LIFT = 0.0022                     # lifts toe cap slightly over boot vamp
BOOT_HEEL = -0.0220                           # low flat archer boot heel

# Sit drape ("Sentada")
SIT_THIGH_LEN = 0.345                         # thigh arc length from belt to knee
SIT_KNEE_FWD = 0.025                          # y advance ahead of knee bone
SIT_KNEE_OUT = 0.028                          # forward bow past knee bend
SIT_THIGH_MID_X = 0.082                       # thigh crest X offset
SIT_THIGH_SPAN = 0.128                        # lateral half-span lying flat across thighs
SIT_LAP_GAP = 0.011                           # cloth clearance above thigh skin surface
SIT_LEG_CLEAR = 0.009                         # minimum clearance from posed leg BVH
SIT_LAP_RAMP = 0.048                          # distance below belt over which sit drape ramps in
SIT_SIDE_SPAN = (0.76, 1.38)                  # |t0| blend from thigh-top front panel to side/back
SIT_SLIT_FALL = 0.12                          # vertical fade below slit apex on outer side seams
SIT_SMOOTH_ITERS = 6                          # Laplacian smoothing rounds for Sentada drape

# ------------------------------------------------------------------ independent piece seed tables

BASE_CHEST = dict(top="tunic", neck="collar", sleeves="wraps", capelet="on")
BASE_LEGS = dict(skirt="leaf", gear="pouch")
BASE = dict(BASE_CHEST, **BASE_LEGS)
F_BASE_CHEST = ("tunic", "collar", "wraps", "on")
F_BASE_LEGS = ("leaf", "pouch")

TOPS = ("tunic", "crop")
NECKS = ("collar", "v", "one_shoulder", "halter")
SLEEVES = ("wraps", "detached", "none")
CAPELETS = ("on", "off")

SKIRTS = ("leaf", "mini", "loincloth", "slit")
GEARS = ("pouch", "none")

# 8 combined looks: first 6 cover FIGS[:6] of docs/galeria/personajes/bocetos/arquera_semillas.png,
# plus 2 looks so every chest & legs option appears at least twice.
SHEET_SEEDS = (0, 25, 58, 13, 70, 44, 23, 16)

# Human (not elven) style (author 2026-12-06: «versión ropa humana en vez de élfica… al menos una por tier y con
# semillas diferentes»): seeds >= HUMAN_SEED0 keep the same cloth, cuts and leather (a seed never changes the base
# material) but drop every elven mark: straight hems instead of leaf points, a darker linen guard band instead of the
# vine, round toggles and a plain buckle instead of leaf clasps, cross-laced V neck, plain bracers, straight boot cuff,
# village dye palettes. Exported after the elven ones (arquera_pecho_s8..s11_f; bracers/boots arquera_*_h_f).
HUMAN_SEED0 = 100
HUMAN_SHEET_SEEDS = (100, 170, 125, 123)      # tunic+hood+panels | laced V tunic+mini | crop V+mini | crop one shoulder+long slit
HUMAN_TUNIC_HEM_Z = 0.884                     # straight tunic hem (elven valleys 0.910, tips 0.870)
HUMAN_BAND = (0.006, 0.026)                   # darker linen guard band above the straight tunic hem (from, to)
HUMAN_CROP_BOT_H = 0.715                      # straight crop hem, normalized bust height (elven 0.775 valleys, 0.660 tips)
HUMAN_CAPE_DROP = 0.022                       # straight capelet hem drops this much more (about the elven teeth's mean)
HUMAN_LOIN_HEM = (0.040, 0.012)               # loincloth panel hem: lift over the tip z, corner rise (elven pointed 0.058)
HUMAN_BOOT_CUFF_Z0 = 0.386                    # straight folded boot cuff bottom (elven leaf tips 0.362, valleys ~0.404)
TOGGLE_R = 0.0080                             # round toggle button radius (throat, collar)
LACE_CROSSES = 4                              # cross-laced V neck crossings (human V only)
LACE_Z = (0.028, 0.130)                       # lacing span above the V apex (bottom, top)
LACE_INSET = 0.006                            # eyelet distance inside the V edge
LACE_R = 0.0019                               # lacing cord radius
_HUMAN = [False]


def human():
    """True while building a human-style seed (set by chest/arms/legs/feet from their cfg)."""
    return _HUMAN[0]


def _style(cfg):
    _HUMAN[0] = bool(cfg) and cfg.get("style") == "humana"


def _split(seed):
    """(design index, style) of a Blender seed: seeds >= HUMAN_SEED0 are the human style."""
    return (seed - HUMAN_SEED0, "humana") if seed >= HUMAN_SEED0 else (seed, "elfica")

_ORDER = {}


def _combos_chest():
    """All 36 valid chest combinations (one_shoulder and halter force capelet off)."""
    out = []
    for top, neck, slv, cap in itertools.product(TOPS, NECKS, SLEEVES, CAPELETS):
        if neck in ("one_shoulder", "halter") and cap != "off":
            continue
        out.append((top, neck, slv, cap))
    return out


def _combos_legs():
    """All 8 legs combinations."""
    return list(itertools.product(SKIRTS, GEARS))


def _order(combos, base):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and allc[0] == base
        n_rest = len(allc) - 1
        step, off = (17, 5) if n_rest == 35 else (3, 1)
        assert math.gcd(step, n_rest) == 1
        ordered = [base] + [allc[1 + ((k * step + off) % n_rest)] for k in range(n_rest)]
        assert len(ordered) == len(allc) and len(set(ordered)) == len(allc)
        _ORDER[key] = ordered
    return _ORDER[key]


def seeds(slot=None):
    """How many variants each independent piece has (chest=36, legs=8)."""
    if slot == "chest":
        return len(_order(_combos_chest, F_BASE_CHEST))
    if slot == "legs":
        return len(_order(_combos_legs, F_BASE_LEGS))
    return len(_order(_combos_chest, F_BASE_CHEST)), len(_order(_combos_legs, F_BASE_LEGS))


def default_sheet_seeds():
    """8 seeds for the variants sheet covering all 6 woman sketch figures and every option."""
    return list(SHEET_SEEDS)


# Palettes from herramientas/boceto_arquera.py PALS:
# 0 forest green (base), 1 moss, 2 teal green, 3 autumn rust
PALS = (
    dict(name="forest", linen=(0.145, 0.255, 0.115), linen2=(0.085, 0.165, 0.068), wool=(0.240, 0.305, 0.130)),
    dict(name="moss", linen=(0.205, 0.265, 0.145), linen2=(0.118, 0.172, 0.082), wool=(0.275, 0.320, 0.175)),
    dict(name="teal", linen=(0.080, 0.215, 0.185), linen2=(0.048, 0.135, 0.115), wool=(0.150, 0.255, 0.215)),
    dict(name="rust", linen=(0.310, 0.135, 0.070), linen2=(0.190, 0.080, 0.042), wool=(0.355, 0.210, 0.088)),
    # Human village dyes (4..7): undyed oatmeal & brown, woad blue, madder red, ochre & olive
    dict(name="crudo", linen=(0.470, 0.390, 0.270), linen2=(0.260, 0.185, 0.115), wool=(0.300, 0.205, 0.120)),
    dict(name="glasto", linen=(0.110, 0.165, 0.290), linen2=(0.062, 0.090, 0.160), wool=(0.280, 0.255, 0.215)),
    dict(name="rubia", linen=(0.370, 0.090, 0.068), linen2=(0.195, 0.058, 0.040), wool=(0.255, 0.180, 0.110)),
    dict(name="ocre", linen=(0.420, 0.300, 0.100), linen2=(0.230, 0.165, 0.068), wool=(0.205, 0.225, 0.130)),
)
N_ELF_PALS = 4

# Palette index matching FIGS[:6] (0, 1, 2, 3, 3, 0) plus 2 and 1 for looks 6 and 7; human sheet looks 4..7
_SHEET_PALS = {0: 0, 25: 1, 58: 2, 13: 3, 70: 3, 44: 0, 23: 2, 16: 1, 100: 4, 170: 5, 125: 6, 123: 7}


def palette_for(seed):
    """Deterministic cloth palette index (elven 0..3, human 4..7) used on Blender preview sheets."""
    if seed in _SHEET_PALS:
        return _SHEET_PALS[seed]
    s, style = _split(seed)
    k = 0 if s == 0 else ((s * 3 + 1) % N_ELF_PALS)
    return k + (N_ELF_PALS if style == "humana" else 0)


def variant_chest(seed=0):
    """Chest variant parameter dict for `seed` (seed 0 = base; wraps modulo 36; seeds >= HUMAN_SEED0 human style)."""
    o = _order(_combos_chest, F_BASE_CHEST)
    s, style = _split(seed)
    idx = s % len(o)
    top, neck, slv, cap = o[idx]
    return dict(BASE_CHEST, top=top, neck=neck, sleeves=slv, capelet=cap, pal=palette_for(seed), seed=idx, style=style, cut=CUT[0])


def variant_legs(seed=0):
    """Legs variant parameter dict for `seed` (seed 0 = base; wraps modulo 8; seeds >= HUMAN_SEED0 human style)."""
    o = _order(_combos_legs, F_BASE_LEGS)
    s, style = _split(seed)
    idx = s % len(o)
    skirt, gear = o[idx]
    return dict(BASE_LEGS, skirt=skirt, gear=gear, pal=palette_for(seed), seed=idx, style=style)


def variant(seed=0):
    """Combined chest + legs parameter dict at `seed`."""
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(c, **l, pal=palette_for(seed), seed=seed, seed_chest=c["seed"], seed_legs=l["seed"])


# ------------------------------------------------------------------ 2K PBR materials & vine embroidery

CLOTH_SHEEN = 0.12
RIBETE_SHEEN = 0.16

BASE_COL = dict(
    ribete=(0.82, 0.77, 0.62),                   # cream rough_linen for embroidered vine trim
    cord=(0.80, 0.75, 0.59),                     # warm cream linen cord / neck piping
    vine_dark=(0.24, 0.36, 0.16),                # deep olive green leaf & vine stitch (sRGB)
    vine_light=(0.40, 0.52, 0.25),               # warm sage green highlight leaf stitch (sRGB)
    vine_edge=(0.56, 0.47, 0.24),                # muted gold-tan edge dash (sRGB)
    leather=(0.26, 0.16, 0.085),                 # medium warm leather (bracers, belt, pouch, boot straps)
    leather2=(0.155, 0.092, 0.052),              # darker leather (boots, pouch flap, bracer leaf & trim)
    hoja=(0.38, 0.48, 0.27),                     # green-patinated brass for leaf clasps & belt buckle
)

PLAIN = {
    LINEN: "arquera_lino",
    LINEN2: "arquera_lino2",
    WOOL: "arquera_lana",
    RIBETE: "arquera_ribete",
    CORD: "arquera_cordon",
    LEA: "arquera_cuero",
    LEA2: "arquera_cuero2",
    HOJA: "arquera_hoja",
}
SHARED = {
    LINEN: "luchador_lino",
    LINEN2: "luchador_lino",
    WOOL: "placas_tela",
}
GREY = (0.50, 0.50, 0.50)

_MAT_CFG = [None]


def _on_vine(cv):
    """Embroider a flowing elven vine with alternating leaves & delicate cream-gold edge stitches onto 2K rough_linen."""
    c_stem = tuple(comun.srgb_to_linear(c) for c in BASE_COL["vine_dark"])
    c_leaf = tuple(comun.srgb_to_linear(c) for c in BASE_COL["vine_light"])
    c_edge = tuple(comun.srgb_to_linear(c) for c in BASE_COL["vine_edge"])
    W, H = cv.w, cv.h
    # Dashed edge stitch lines top and bottom
    n_dash = 16
    step = W / n_dash
    for k in range(n_dash):
        x0 = k * step + 0.0025
        for y in (0.0026, H - 0.0026):
            cv.leaf([(x0, y), (x0 + step * 0.55, y)], lambda t: 0.00055, c_edge, wrap=W)
    # Continuous flowing wave vine center
    xs = np.linspace(0.0, W, 97)
    pts_vine = [(float(x), 0.5 * H + 0.0040 * math.sin(2.0 * math.pi * x / (0.5 * W))) for x in xs]
    for a, b in zip(pts_vine, pts_vine[1:]):
        cv.leaf([a, b], lambda t: 0.00075, c_stem, wrap=W)
    # Alternating sprouted elven leaves along both sides of the vine
    for k in range(8):
        x = (k + 0.5) * W / 8.0
        yc = 0.5 * H + 0.0040 * math.sin(2.0 * math.pi * x / (0.5 * W))
        sg = 1.0 if k % 2 == 0 else -1.0
        dx = 0.0085
        dy = sg * 0.0062
        cv.leaf([(x - dx * 0.25, yc + sg * 0.0012), (x + dx * 0.85, yc + dy)],
                lambda t: 0.0019 * math.sin(math.pi * min(1.0, 0.12 + 0.88 * t)) + 0.00015, c_leaf, wrap=W)
        cv.leaf([(x - dx * 0.10, yc + sg * 0.0010), (x + dx * 0.45, yc + dy * 0.65)],
                lambda t: 0.00055, c_stem, wrap=W)
        # Small balancing bud on opposite curve
        cv.leaf([(x + dx * 0.55, yc - sg * 0.0010), (x + dx * 1.15, yc - dy * 0.60)],
                lambda t: 0.0011 * math.sin(math.pi * t) + 0.00012, c_stem, wrap=W)


def mats(_set=None):
    """Build the 8 PBR 2K materials for the active seed's colour palette."""
    cfg = _MAT_CFG[0] or {}
    pi = cfg.get("pal", 0)
    pal = PALS[pi % len(PALS)]
    ptag = "" if pi == 0 else "_p%d" % pi
    L = dict(adornos.LEATHER, **cl.GRAIN)
    cloth_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=4.5, nor=2.2, mix=0.55, grain=4.0, rough=(0.68, 0.96))
    wool_cfg = dict(at.DECOR_BORDE, emit=0.0, src="poly_wool_herringbone", rep=2.5, nor=2.2, mix=0.55, grain=4.0, rough=(0.72, 0.98))

    linen = pp.pbr_mat(PLAIN[LINEN] + ptag, dict(cloth_cfg, col=pal["linen"]), sheen=CLOTH_SHEEN)
    linen2 = pp.pbr_mat(PLAIN[LINEN2] + ptag, dict(cloth_cfg, col=pal["linen2"]), sheen=CLOTH_SHEEN)
    wool = pp.pbr_mat(PLAIN[WOOL] + ptag, dict(wool_cfg, col=pal["wool"]), sheen=CLOTH_SHEEN)
    cord = pp.pbr_mat(PLAIN[CORD], dict(cloth_cfg, col=BASE_COL["cord"], rep=6.5, nor=1.8, mix=0.45, grain=3.0), sheen=RIBETE_SHEEN)
    ribete_base = pp.pbr_mat("arquera_ribete_base", dict(cloth_cfg, col=BASE_COL["ribete"], rep=5.0, nor=1.8, mix=0.45), sheen=RIBETE_SHEEN)
    for m in (linen, linen2, wool, cord, ribete_base):
        adornos.wrinkle(m)

    vine_out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (PLAIN[RIBETE], k)) for k in ("base", "ms", "nor")}
    if not all(os.path.exists(x) for x in vine_out.values()) or "bordar" in sys.argv:
        cv = gr.Cloth2K(gr.maps_of(ribete_base), 5.0, VINE_U, VINE_V)
        _on_vine(cv)
        cv.save(vine_out)
    ribete = pp.pbr_mat(PLAIN[RIBETE], dict(maps=vine_out, rep=1.0, nor=1.6, metal=0.0, emit=0.0, col=(0.3, 0.3, 0.3)), sheen=RIBETE_SHEEN)

    lea = pp.pbr_mat(PLAIN[LEA], dict(L, col=BASE_COL["leather"]))
    lea2 = pp.pbr_mat(PLAIN[LEA2], dict(L, col=BASE_COL["leather2"]))
    hoja = pp.pbr_mat(PLAIN[HOJA], dict(
        pp.SOFT["acero_borde"], col=BASE_COL["hoja"], metal=0.68, grain=4.2, mix=0.52, nor=1.6, rough=(0.28, 0.62), emit=0.06
    ))
    return [linen, linen2, wool, ribete, cord, lea, lea2, hoja]


def _plain_mat_name(name):
    """Maps a runtime variant material name back to its plain FBX material name."""
    base = name.split(".", 1)[0]
    for prefix in (
        PLAIN[LINEN2],
        PLAIN[LINEN],
        PLAIN[WOOL],
        PLAIN[RIBETE],
        PLAIN[CORD],
        PLAIN[LEA2],
        PLAIN[LEA],
        PLAIN[HOJA],
    ):
        if base == prefix or base.startswith(prefix + "_"):
            return prefix
    raise AssertionError("Material desconocido en export: %s" % name)


# ------------------------------------------------------------------ small geometry & rigging helpers

def pose_v(V, W, M):
    """Linear blend skinning transform for rest vertices V using weights W and bone matrices M."""
    T = np.einsum("vj,jik->vik", W, M)
    return (T[:, :3, :3] @ V[:, :, None])[:, :, 0] + T[:, :3, 3]


def rrect(w, h, r, n=4):
    return np.array([
        (sx * (w / 2.0 - r) + r * math.cos(a), sy * (h / 2.0 - r) + r * math.sin(a))
        for sx, sy, a0 in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3))
        for a in a0 * math.pi / 2.0 + np.linspace(0.0, math.pi / 2.0, n)
    ])


def ngon(r, n, phase=0.0):
    a = np.linspace(0.0, 2.0 * math.pi, n, endpoint=False) + phase
    return np.stack([r * np.cos(a), r * np.sin(a)], 1)


def stack(secs, mat, axis=2):
    """Solid lofted through closed outlines [(height, outline nx2), ...] along z (axis=1 along y)."""
    n = len(secs[0][1])
    V = np.vstack([np.column_stack([o, np.full(n, z)]) for z, o in secs])
    if axis == 1:
        V = V[:, [0, 2, 1]] * (1.0, 1.0, -1.0)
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


def frame_at(n, up=(0.0, 0.0, 1.0)):
    z = unit(np.array(n, float))
    ref = np.array(up, float)
    if abs(float(z @ ref)) > 0.94:
        ref = np.array((0.0, -1.0, 0.0))
    x = unit(np.cross(ref, z))
    return np.stack([x, np.cross(z, x), z], 1)


def solid(car, part, W, p):
    car.knob(p, part[0], part[1], W)


def group_w(skin, **kw):
    W = np.zeros(len(skin.groups))
    for g, x in kw.items():
        W[skin.groups.index(g)] = x
    return W


def rigid_hips(ob, band=HIP_RIGID_BAND):
    """Belt band follows only the Hips bone: a raised thigh (sitting, running) no longer folds the skirt top or the
    tunic over the belt, nor drags the belt (author 2026-12-05). Weights blend back to the skin's outside the band."""
    me = ob.data
    names = [g.name for g in ob.vertex_groups]
    if "Hips" not in names:
        return
    hip = names.index("Hips")
    z = np.array([v.co.z for v in me.vertices])
    k = sst(band[0], band[1], z) * (1.0 - sst(band[2], band[3], z))
    for v, kv in zip(me.vertices, k):
        if kv <= 1e-4:
            continue
        old = {g.group: g.weight for g in v.groups}
        tot = sum(old.values()) or 1.0
        for gi, w in old.items():
            ob.vertex_groups[gi].add([v.index], w / tot * (1.0 - kv), "REPLACE")
        ob.vertex_groups[hip].add([v.index], old.get(hip, 0.0) / tot * (1.0 - kv) + kv, "REPLACE")


def gr_outward(faces, V, out):
    """Re-orient disconnected quad/tri runs outward relative to `out`."""
    return gr.face_out(faces, V, out)


def compact_part(V, F):
    """Prunes unreferenced vertices from (V, F) after face filtering."""
    used = sorted({i for q, _ in F for i in q})
    mp = {old: new for new, old in enumerate(used)}
    return V[used], [(tuple(mp[i] for i in q), m) for q, m in F]


def leaf_outline(length=0.034, half_w=0.013, n=12):
    """2D lanceolate elven leaf contour centered near origin along Y (-length/2 .. +length/2)."""
    pts = []
    # Right edge base -> tip
    for i in range(n + 1):
        u = i / float(n)
        y = (u - 0.5) * length
        w = half_w * (math.sin(math.pi * (u ** 0.72)) ** 0.95) * (1.0 - 0.12 * u)
        pts.append((w, y))
    # Left edge tip -> base
    for i in range(n - 1, 0, -1):
        u = i / float(n)
        y = (u - 0.5) * length
        w = half_w * (math.sin(math.pi * (u ** 0.72)) ** 0.95) * (1.0 - 0.12 * u)
        pts.append((-w, y))
    return np.array(pts)


def leaf_clasp_solid(mat, length=LEAF_CLASP_LEN, half_w=LEAF_CLASP_W, base_z=0.0):
    """Sculpted beveled bronze leaf clasp with a central raised midrib, lying on +Z."""
    out = leaf_outline(length, half_w, 12)
    vein = leaf_outline(length * 0.78, half_w * 0.18, 8) + np.array((0.0, length * 0.04))
    blade = stack([
        (base_z + 0.0000, out * 0.96),
        (base_z + 0.0018, out),
        (base_z + 0.0034, out * 0.72),
        (base_z + 0.0044, out * 0.28),
    ], mat)
    rib = stack([
        (base_z + 0.0032, vein),
        (base_z + 0.0052, vein * 0.65),
    ], mat)
    return join([blade, rib])


def twin_leaf_buckle(mat, w=BELT_BUCKLE_LEN, h=BELT_BUCKLE_H):
    """Twin horizontal elven leaves meeting at a small center ring for the belt buckle."""
    parts = []
    for sx in (-1.0, 1.0):
        lf = leaf_clasp_solid(mat, length=w * 0.56, half_w=h * 0.44, base_z=0.0)
        # Rotate horizontal: local Y along +X (sx < 0 points left, sx > 0 points right)
        R = np.array([[0.0, sx, 0.0], [-sx, 0.0, 0.0], [0.0, 0.0, 1.0]])
        parts.append((lf[0] @ R.T + np.array((sx * w * 0.24, 0.0, 0.0)), lf[1]))
    parts.append(stack([
        (0.0002, ngon(h * 0.26, 12)),
        (0.0030, ngon(h * 0.28, 12)),
        (0.0054, ngon(h * 0.18, 12)),
    ], mat))
    return join(parts)


# ------------------------------------------------------------------ assembly, cleanup & UVs

def own_uv(ob):
    """Restores custom UV islands (e.g. embroidered vine bands) from uv_propia after world_uv / lighten."""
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
            if q[0, 2] > 0 and np.ptp(q[:, 0]) > q[0, 2] * 0.5:
                q[q[:, 0] < q[:, 0].max() - q[0, 2] * 0.5, 0] += q[0, 2]
            for li, x in zip(p.loop_indices, q):
                layer[li].uv = x[:2]


def drop_unused_materials(ob):
    """Removes material slots not referenced by any polygon."""
    me = ob.data
    used = {p.material_index for p in me.polygons}
    for idx in reversed(range(len(me.materials))):
        if idx not in used:
            me.materials.pop(index=idx)


def clean_mesh(ob, merge_dist=1e-4, orient=False, skin=None):
    """Merges close duplicate verts, removes degenerate faces/loose verts, optionally orients solids outward."""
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
            comp, stack_f = [], [f0]
            seen.add(f0.index)
            while stack_f:
                f = stack_f.pop()
                comp.append(f)
                for e in f.edges:
                    for nf in e.link_faces:
                        if nf.index not in seen:
                            seen.add(nf.index)
                            stack_f.append(nf)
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
    """Assembles one armoured slot object on the female body/rig."""
    _MAT_CFG[0] = cfg
    cj.mats = mats
    ob = cj.piece("arquera_%s_f" % NAMES[slot], "comun", body, rig, skin, layers, decos, keys)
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
    own_uv(ob)
    drop_unused_materials(ob)
    return ob


# ------------------------------------------------------------------ chest (tunic/crop, necklines, sleeves, capelet+hood)

def bust_fraction(skin, P):
    """Normalized bust projection [0..1] for body shape P relative to Basis P0."""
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
    """Circle center offset above z0 tangent to straight V neckline sides."""
    k = w_top / (z1 - z0)
    return tip_r * math.sqrt(1.0 + k * k) / k, k


def v_half_width(z, z0, z1, w_top, tip_r=V_NECK_TIP_R):
    """Half-width of straight-sided V neckline with rounded bottom apex of radius tip_r."""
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
    """Fitted bodice that keeps the deep V neckline open on closed_ref's bust bridge across all bust sizes."""

    def __init__(self, *args, neck="collar", hipf=0.0, closed_ref=None, zfade=V_NECK_ZFADE[0], **kwargs):
        self.neck = neck
        self.zfade = zfade
        self.hipf = hipf
        self.closed_ref = closed_ref
        super().__init__(*args, **kwargs)
        # Keep bottom hem refinement out of upper neck-only edge passes when unneeded
        if self.passes:
            self.passes = [self.passes[0]]

    def shape(self, P, NP):
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if already or self.closed_ref is None or self.neck != "v":
            return G, wall

        G_ref, _ = self.closed_ref.shape(P, NP)
        G0 = G if self.base is None else self.base[0]
        bust_u = bust_fraction(self.skin, P)
        x0, y0, z0 = G0[:, 0], G0[:, 1], G0[:, 2]
        z0_v, z1_v = V_NECK_Z
        zc_v, _ = v_tip_zc(z0_v, z1_v, V_NECK_W)
        w_top = V_NECK_W + V_NECK_GROW_W * bust_u
        x_out = lerp(V_NECK_X_OUT[0], V_NECK_X_OUT[1], sst(1.24, 1.32, z0))
        hw0 = np.where(z0 - z0_v > zc_v - V_NECK_TIP_R, v_half_width(z0, z0_v, z1_v, V_NECK_W), 0.0)
        u = np.clip((np.abs(x0) - hw0) / np.maximum(x_out - hw0, 0.02), 0.0, 1.0)
        z_t = lerp(z0, G[:, 2], sst(0.0, 0.85, u))
        x_edge = np.where(z_t - z0_v > zc_v - V_NECK_TIP_R, v_half_width(z_t, z0_v, z1_v, w_top), 0.0)
        x_out_b = np.maximum(x_out, x_edge + 0.022)
        x_mon = lerp(x_edge, x_out_b, u)
        ax_t = lerp(x_mon, np.maximum(x_mon, np.abs(G[:, 0])), sst(0.25, 0.75, u))
        x_t = np.where(np.abs(x0) > 1e-6, np.sign(x0) * ax_t, 0.0)
        w_front = (
            sst(0.02, -0.02, y0 + self.hipf)
            * sst(self.zfade, z0_v, z0)
            * (1.0 - sst(z1_v, z1_v + 0.04, z0))
            * (1.0 - sst(0.85, 1.0, u))
        )
        ix = np.where(w_front > 1e-3)[0]
        if len(ix):
            bvh_ref = BVHTree.FromPolygons([tuple(p) for p in G_ref], [tuple(t) for t in self.closed_ref.cl.T])
            G_prev = G
            G = G.copy()
            # Out toward the sides the front ray landed on the bust's flank, cm ahead of the cloth, and pulled a
            # crease into the side under the arm: there take the nearest closed-reference point instead
            u_near = sst(V_NECK_NEAR_U[0], V_NECK_NEAR_U[1], u)
            for i in ix:
                hit = bvh_ref.ray_cast(Vector((float(x_t[i]), -0.50, float(z_t[i]))), Vector((0.0, 1.0, 0.0)), 0.80)
                if hit[0] is not None:
                    tgt = np.array(hit[0])
                else:
                    loc, _, _, _ = bvh_ref.find_nearest(Vector((float(x_t[i]), float(G[i, 1]), float(z_t[i]))))
                    tgt = np.array(loc)
                if u_near[i] > 0.0:
                    near = np.array(bvh_ref.find_nearest(Vector(G[i]))[0])
                    tgt = tgt + u_near[i] * (near - tgt)
                G[i] += w_front[i] * (tgt - G[i])
            Nc = bf.vnormals(G, self.cl.T)
            wall = wall + (G[self.bidx] - G_prev[self.bidx])
            self.last = (G, Nc)
            if P is self.skin.P0:
                self.base = (G, Nc, wall)
        return G, wall


def cut_bodice(C, cfg=None):
    """Fitted archer bodice SDF (> 0 inside) across top (tunic/crop) and 4 necklines."""
    cfg = cfg or BASE_CHEST
    top, neck = cfg["top"], cfg["neck"]
    z_neck = C.B["Neck"][2]

    def d(P, w):
        a, h, bt = C.torso(P)
        ang = np.arctan2(P[:, 0], -(P[:, 1] + C.M["hipf"]))

        # Lower edge: hip leaf-point tunic (short: above the navel; dress: straight, under the skirt) OR underbust leaf-point crop
        cut = cfg.get("cut", "long")
        if top == "tunic" and cut == "dress":
            d_bot = P[:, 2] - DRESS_HEM_Z
        elif top == "tunic" and human():
            d_bot = P[:, 2] - (SHORT_HUMAN_HEM_Z if cut == "short" else HUMAN_TUNIC_HEM_Z)
        elif top == "crop" and human():
            d_bot = (h - HUMAN_CROP_BOT_H) * C.M["nipH"]
        elif top == "tunic":
            u_hem = ang * TUNIC_POINTS / (2.0 * math.pi) + 0.5
            if cut == "short":
                hem_z = SHORT_VALLEY_Z - SHORT_POINT_D * cj.tooth(u_hem, "pico")
            else:
                hem_z = TUNIC_VALLEY_Z - TUNIC_POINT_D * cj.tooth(u_hem, "pico")
            d_bot = P[:, 2] - hem_z
        else:
            u_hem = ang * CROP_POINTS / (2.0 * math.pi) + 0.5
            bot_h = CROP_BOT_H - CROP_POINT_H * cj.tooth(u_hem, "pico")
            d_bot = (h - bot_h) * C.M["nipH"]

        # Upper neckline cut
        if neck == "collar":
            dd = np.minimum(z_neck + COLLAR_H - P[:, 2], d_bot)
            return cl.no_limbs(dd, w, 0.48)

        if neck == "v":
            z0, z1 = V_NECK_Z
            zc, _ = v_tip_zc(z0, z1, V_NECK_W)
            hw_front = np.where(P[:, 2] - z0 > zc - V_NECK_TIP_R, v_half_width(P[:, 2], z0, z1, V_NECK_W), -0.05)
            hw_back = V_NECK_W * sst(z1 - 0.05, z1, P[:, 2]) - 0.01
            o = lerp(hw_front, hw_back, bt)
            dd = np.minimum(a - o, d_bot)
            dd = np.minimum(dd, z_neck + V_NECK_NAPE_Z - P[:, 2])
            dd = np.minimum(dd, (0.45 - w("Neck")) * 0.06)
            return cl.no_limbs(dd, w, V_ARM_CUT if cfg["sleeves"] not in ("none", "detached") else 0.48)

        if neck == "one_shoulder":
            # Right shoulder (-X) covered, left shoulder (+X) and left collarbone bare cleanly above left breast
            u_os = sst(-0.070, 0.145, P[:, 0])
            z_diag = lerp(z_neck + ONE_SH_Z_RIGHT, ONE_SH_Z_LEFT, u_os)
            # Gentle front lift over left breast so left nipple (x=+0.066, z=1.244) stays > 6.5 cm below edge
            breast_shield = 0.028 * np.exp(-((P[:, 0] - 0.065) / 0.055) ** 2) * (1.0 - bt)
            top_z = np.maximum(z_diag + breast_shield, ONE_SH_LEFT_CUT - 0.014 * u_os)
            dd = np.minimum(top_z - P[:, 2], d_bot)
            # Trim bare left shoulder cap cleanly while keeping right shoulder armhole full
            # human sleeved: covered shoulder tip like the sleeved V, so the arms-down sleeve cap shows no skin lens
            cut_r = V_ARM_CUT if (cfg.get("style") == "humana" and cfg["sleeves"] not in ("none", "detached")) else 0.48
            arm_lim = lerp((cut_r - w("arm")) * 0.05, (0.16 - w("arm")) * 0.05, sst(-0.01, 0.03, P[:, 0]))
            dd = np.minimum(dd, arm_lim)
            return np.minimum(dd, (0.45 - w("Neck")) * 0.06)

        # neck == "halter": smooth collar band round the neck; shoulders and upper back bare
        u_t = np.clip((P[:, 2] - 1.255) / ((z_neck + HALTER_BAND_LOW) - 1.255), 0.0, 1.0)
        hw_front = lerp(HALTER_W_CHEST, HALTER_W_NECK, u_t ** 0.90)
        d_band = np.minimum(z_neck + HALTER_BAND_HI - P[:, 2], P[:, 2] - (z_neck + HALTER_BAND_LOW))
        d_bib = np.minimum(z_neck + HALTER_BAND_HI - P[:, 2], np.where(P[:, 2] > 1.255, hw_front - a, 0.06))
        d_back = HALTER_BACK_Z - P[:, 2]
        top_halt = np.maximum(d_band, lerp(d_bib, d_back, sst(0.18, 0.55, bt)))
        dd = np.minimum(top_halt, d_bot)
        # Keep the closed neck band intact while trimming bare shoulders cleanly off the arms
        return np.minimum(dd, (0.28 - w("arm")) * 0.05)

    return d


def bodice_folds(C, cfg=None):
    """Tunic waist ease pinch under belt, hip hem flare over skirt, and stand-collar crease."""
    cfg = cfg or BASE_CHEST
    top, neck = cfg["top"], cfg["neck"]

    def extra(G):
        z = G[:, 2]
        ang = np.arctan2(G[:, 0], -(G[:, 1] + C.M["hipf"]))
        o = np.zeros(len(G))
        if neck == "collar":
            zc = C.B["Neck"][2] + 0.004
            o += 0.0014 * np.exp(-((z - zc) / 0.011) ** 2) * (0.4 + 0.6 * np.sin(5.0 * ang) ** 2)
        cut = cfg.get("cut", "long")
        if top == "tunic" and cut == "dress":
            # One piece with the skirt: in under the skirt's top (dress_yoke_flush then eases it out to that edge)
            o += (DRESS_TUCK_EASE - BODICE_EASE) * sst(SKIRT_TOP + 0.001, SKIRT_TOP - 0.004, z)
        elif top == "tunic" and cut == "short":
            hem = SHORT_HUMAN_HEM_Z if human() else SHORT_VALLEY_Z - 0.5 * SHORT_POINT_D
            o += 0.0008 * np.exp(-((z - hem) / 0.018) ** 2) * (0.5 + 0.5 * np.sin(10.0 * ang))
        elif top == "tunic":
            # Tuck cleanly inside hip belt zone, flare out smoothly below belt to clear skirt leaf panels
            # full tuck over the whole belt band (BELT_Z +- BELT_W/2 = 0.940..0.970) plus 4 mm each side
            pinch_w = sst(0.990, 0.974, z) * (1.0 - sst(0.936, 0.926, z))
            o += (TUNIC_BELT_EASE - BODICE_EASE) * pinch_w
            below = sst(0.934, 0.865, z)
            o += TUNIC_HEM_FLARE * (below ** 1.15) + 0.0022 * below * np.sin(TUNIC_POINTS * ang)
        else:
            # Tiny tucked gather right above crop leaf hem
            d_hem = np.abs(z - C.z(CROP_BOT_H))
            o += 0.0008 * np.exp(-(d_hem / 0.018) ** 2) * (0.5 + 0.5 * np.sin(10.0 * ang))
        return o

    return extra


def tunic_vine_band(bodice, C, cut="long"):
    """Embroidered cream vine band (RIBETE) mapped cleanly via Pad right above tunic's leaf-point hem;
    human style: a plain darker linen guard band (LINEN2, own UVs) right above the straight hem."""
    pad = gr.Pad(bodice)
    G0 = bodice.base[0]
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in bodice.cl.T])
    ax = np.array((0.0, -C.M["hipf"]))
    nu, nv = TUNIC_VINE_NU, TUNIC_VINE_NV
    ts = np.linspace(-math.pi, math.pi, nu)
    if cut == "short":
        hem = SHORT_HUMAN_HEM_Z if human() else SHORT_VALLEY_Z
        lift = TUNIC_VINE_Z[0] - TUNIC_VALLEY_Z, TUNIC_VINE_Z[1] - TUNIC_VALLEY_Z
        band_z = (hem + HUMAN_BAND[0], hem + HUMAN_BAND[1]) if human() else (hem + lift[0], hem + lift[1])
    else:
        band_z = (HUMAN_TUNIC_HEM_Z + HUMAN_BAND[0], HUMAN_TUNIC_HEM_Z + HUMAN_BAND[1]) if human() else TUNIC_VINE_Z
    zs = np.linspace(band_z[1], band_z[0], nv)
    P = np.zeros((nu, nv, 3))
    for i, t in enumerate(ts):
        d = Vector((math.sin(t), -math.cos(t), 0.0))
        for j, z in enumerate(zs):
            hit = bvh.ray_cast(Vector((ax[0], ax[1], float(z))) + d * 0.45, -d, 0.45)
            if hit[0] is not None:
                P[i, j] = np.array(hit[0])
            else:
                loc, _, _, _ = bvh.find_nearest(Vector((ax[0] + math.sin(t) * 0.16, ax[1] - math.cos(t) * 0.16, float(z))))
                P[i, j] = np.array(loc)
    mid_ring = P[:-1, nv // 2]
    arc_tot = float(np.linalg.norm(np.diff(np.vstack([mid_ring, mid_ring[:1]]), axis=0), axis=1).sum())
    period = max(1, round(arc_tot / VINE_U))
    uv = np.zeros((nu, nv, 3))
    uv[:, :, 0] = np.linspace(0.0, float(period), nu)[:, None]
    uv[:, :, 1] = np.linspace(1.0, 0.0, nv)[None, :]
    uv[:, :, 2] = float(period)
    off = np.zeros((nu, nv))
    off[:, 1:-1] = TUNIC_VINE_OFF
    off[:, 0] = 0.0002
    off[:, -1] = 0.0002
    if human():
        pad.grid(P, off, LINEN2, uv=None, even=4)
    else:
        pad.grid(P, off, RIBETE, uv=uv, even=4)
    return pad.bind()


def dress_trim_angles(skirt_kind):
    """Where the skirt's outer panels have their bound (cream) sides at the top: (angle, side) with side +1 the trim lying at
    larger angles from the edge, -1 at smaller (build_skirt's spans; the leaf/mini over panels, the loincloth's two)."""
    two = 2.0 * math.pi
    if skirt_kind in ("leaf", "mini"):
        spans = ((0.25, 1.90), (2.38, 3.90), (4.38, two - 0.25))
    elif skirt_kind == "loincloth":
        hf = SKIRT_LOIN_HALF
        spans = ((-hf, hf), (math.pi - hf - 0.04, math.pi + hf + 0.04))
    else:
        spans = ((-SKIRT_SLIT_HALF_F, SKIRT_SLIT_HALF_F), (math.pi - SKIRT_SLIT_HALF_B, math.pi + SKIRT_SLIT_HALF_B))
    return [(a, 1.0) for a, _ in spans] + [(b, -1.0) for _, b in spans]


def dress_trims(bodice, C, skirt_kind):
    """The dress's cream trims: each outer skirt panel's bound side goes on up the bodice from the skirt top to under the bust,
    so skirt and bodice read as one cloth with long panels (author 2026-12-08)."""
    pad = gr.Pad(bodice)
    G0 = bodice.base[0]
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in bodice.cl.T])
    ax = np.array((0.0, -C.M["hipf"]))
    zs = np.linspace(SKIRT_TOP - 0.004, C.z(DRESS_TRIM_TOP_H), DRESS_TRIM_NZ)
    nw = 4

    def hit(t, z):
        d = Vector((math.sin(t), -math.cos(t), 0.0))
        h = bvh.ray_cast(Vector((ax[0], ax[1], float(z))) + d * 0.45, -d, 0.45)
        if h[0] is not None:
            return np.array(h[0])
        loc, _, _, _ = bvh.find_nearest(Vector((ax[0] + math.sin(t) * 0.16, ax[1] - math.cos(t) * 0.16, float(z))))
        return np.array(loc)

    for t0, side in dress_trim_angles(skirt_kind):
        P = np.zeros((DRESS_TRIM_NZ, nw, 3))
        for i, z in enumerate(zs):
            r = max(0.06, float(np.hypot(*(hit(t0, z)[:2] - ax))))
            for j in range(nw):
                P[i, j] = hit(t0 + side * DRESS_TRIM_W * j / (nw - 1) / r, z)
        off = np.full((DRESS_TRIM_NZ, nw), DRESS_TRIM_T)
        off[:, 0] = off[:, -1] = 0.0002
        off[-1, :] = 0.0002
        pad.grid(P, off, CORD, uv=None, even=4)
    return pad.bind()


def toggle_solid(mat, r=TOGGLE_R):
    """Human round toggle button: a domed disc lying on +Z (replaces the elven leaf clasp)."""
    return stack([
        (0.0000, ngon(r * 0.92, 16)),
        (0.0018, ngon(r, 16)),
        (0.0034, ngon(r * 0.80, 16)),
        (0.0042, ngon(r * 0.42, 16)),
    ], mat)


def plain_buckle(mat, w=BELT_BUCKLE_LEN, h=BELT_BUCKLE_H):
    """Human belt buckle: a rounded rectangular plate with a raised rim (replaces the twin-leaf buckle)."""
    return join([
        stack([(0.0002, rrect(w * 0.62, h * 0.86, 0.004, 4)), (0.0030, rrect(w * 0.64, h * 0.88, 0.004, 4)),
               (0.0040, rrect(w * 0.50, h * 0.66, 0.003, 4))], mat),
        stack([(0.0030, rrect(w * 0.10, h * 0.70, 0.002, 3)), (0.0056, rrect(w * 0.08, h * 0.62, 0.002, 3))], mat),
    ])


def v_lacing(car, skin, bodice):
    """Human V neck: cream cord cross-laced over the V (LACE_CROSSES crossings) between eyelets inside both edges."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in bodice.base[0]], [tuple(t) for t in bodice.cl.T])
    z0, z1 = V_NECK_Z
    rows = []
    for z in np.linspace(z0 + LACE_Z[0], z0 + LACE_Z[1], LACE_CROSSES + 1):
        hw = float(v_half_width(np.array([z]), z0, z1, V_NECK_W)[0])
        row = []
        for sx in (-1.0, 1.0):
            hit = bvh.ray_cast(Vector((sx * (hw + LACE_INSET), -0.45, float(z))), Vector((0.0, 1.0, 0.0)), 0.7)
            if hit[0] is None:
                break
            n = unit(np.array(hit[1]))
            n = n if n[1] < 0 else -n
            row.append((np.array(hit[0]) + n * 0.0016, n))
        if len(row) == 2:
            rows.append(row)
    for k in range(len(rows)):
        for p, n in rows[k]:
            ey = stack([(0.0, ngon(0.0030, 8)), (0.0012, ngon(0.0024, 8))], HOJA)
            solid(car, at_frame(ey, frame_at(n), p - n * 0.0010), gr.nearest_w(skin, p[None])[0], p)
    for k in range(len(rows) - 1):
        for (pa, na), (pb, nb) in ((rows[k][0], rows[k + 1][1]), (rows[k][1], rows[k + 1][0])):
            mid = 0.5 * (pa + pb) + unit(na + nb) * 0.0012
            Vt, Ft, out_t = gr.tube(np.vstack([pa, mid, pb]), LACE_R, 6, cap=True)
            car.put(Vt, gr_outward([(q, CORD) for q in Ft], Vt, out_t), gr.nearest_w(skin, Vt))
    print("LAZADA V: %d filas de ojales" % len(rows))


def arm_profile(skin, C, side, xs, phis):
    """Exact cross-sectional center line A[j] and radius grid R[i, j] of one arm along xs (T pose)."""
    side_T = skin.T[(skin.P0[skin.T][:, :, 0] * side > 0.0).all(1) & (skin.warm[skin.T] > 0.05).any(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in side_T])
    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    nx = len(xs)
    A = np.zeros((nx, 3))
    for j, x in enumerate(xs):
        if x <= E[0]:
            p = lerp(U, E, np.clip((x - U[0]) / max(E[0] - U[0], 1e-4), 0.0, 1.0))
        else:
            p = lerp(E, H, np.clip((x - E[0]) / max(H[0] - E[0], 1e-4), 0.0, 1.0))
        A[j] = (side * x, p[1], p[2])
    R = np.zeros((len(phis), nx))
    for j in range(nx):
        ax_pt = Vector(A[j])
        for i, f in enumerate(phis):
            d = Vector((0.0, math.sin(f), math.cos(f)))
            hit = bvh.ray_cast(ax_pt + d * 0.25, -d, 0.28)
            R[i, j] = max(0.018, 0.25 - hit[3]) if hit[0] is not None else 0.036
    # Recenter A gently inside arm cross-section
    for j in range(nx):
        pts = np.array([(A[j, 1] + R[i, j] * math.sin(f), A[j, 2] + R[i, j] * math.cos(f)) for i, f in enumerate(phis)])
        cy, cz = pts.mean(0)
        dy, dz = cy - A[j, 1], cz - A[j, 2]
        if abs(dy) > 1e-4 or abs(dz) > 1e-4:
            A[j, 1], A[j, 2] = cy, cz
            ax_pt = Vector(A[j])
            for i, f in enumerate(phis):
                d = Vector((0.0, math.sin(f), math.cos(f)))
                hit = bvh.ray_cast(ax_pt + d * 0.25, -d, 0.28)
                R[i, j] = max(0.018, 0.25 - hit[3]) if hit[0] is not None else 0.036
    return A, R


def sleeve_weights(skin, C, V, side):
    """Smooth arm skin weights from UpperArm -> LowerArm (no Finger bleed)."""
    W = gr.nearest_w(skin, V, side)
    ua = skin.groups.index(("Left" if side > 0 else "Right") + "UpperArm")
    la = skin.groups.index(("Left" if side > 0 else "Right") + "LowerArm")
    sh = skin.groups.index(("Left" if side > 0 else "Right") + "Shoulder")
    for i, g in enumerate(skin.groups):
        if i not in (ua, la, sh):
            W[:, ua] += W[:, i]
            W[:, i] = 0.0
    ex = C.B["LowerArm"][0]
    ax = np.abs(V[:, 0])
    s = np.clip((ax - (ex - 0.03)) / 0.06, 0.0, 1.0)
    move = W[:, la] + W[:, ua]
    W[:, la] = s * move
    W[:, ua] = (1.0 - s) * move
    return W / np.maximum(W.sum(1), 1e-9)[:, None]


def sleeves(car, skin, C, cfg=None):
    """Close dark linen sleeves (LINEN2) with crossed cream cord (CORD) & top band on detached/bare sides.
    Human style: the shirt's own linen, no cords, so it reads as one long-sleeved archer's shirt and not as a
    second shirt worn under it (author 2026-12-06: an under-shirt is the civil clothes' job)."""
    cfg = cfg or BASE_CHEST
    mode, neck = cfg["sleeves"], cfg["neck"]
    cloth = LINEN if cfg.get("style") == "humana" else LINEN2
    if mode == "none":
        return np.zeros((0, 3)), [], np.zeros((0, len(skin.groups)))

    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    xb = E[0] + SLEEVE_END_S * (H[0] - E[0])
    phis = np.linspace(-math.pi, math.pi, SLEEVE_N, endpoint=False)
    all_v, all_w = [], []

    for side in (1, -1):
        bare_side = (mode == "detached") or (neck == "halter") or (neck == "one_shoulder" and side > 0)
        tuck = neck == "v" or (neck == "one_shoulder" and cloth == LINEN)  # sleeve tucked under the covered armhole
        xa = lerp(U[0], E[0], SLEEVE_DETACHED_T) if bare_side else U[0] + (SLEEVE_START_X_V if tuck else SLEEVE_START_X)
        xs = (
            np.concatenate([[xa, xa + 0.5 * SLEEVE_BAND_LEN, xa + SLEEVE_BAND_LEN],
                            np.linspace(xa + SLEEVE_BAND_LEN, xb, SLEEVE_ROWS - 2)[1:]])
            if bare_side else np.linspace(xa, xb, SLEEVE_ROWS)
        )
        nv = len(xs)
        A, R = arm_profile(skin, C, side, xs, phis)
        G = np.zeros((SLEEVE_N, nv, 3))
        for i, f in enumerate(phis):
            for j, x in enumerate(xs):
                lift = SLEEVE_BAND_LIFT * (1.0 if j == 1 else 0.45) if (bare_side and j < 2) else 0.0
                ease = lerp(SLEEVE_EASE, SLEEVE_EASE * 0.90, float(sst(E[0], xb, x)))
                r = R[i, j] + ease + lift
                G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * r
        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - A[None]) * N).sum() < 0:
            N = -N
        G_in = G - N * SLEEVE_THICK
        V_raw = np.vstack([G.reshape(-1, 3), G_in.reshape(-1, 3)])
        o = SLEEVE_N * nv
        idx = lambda i, j: (i % SLEEVE_N) * nv + j  # noqa: E731
        F_raw = []
        for i in range(SLEEVE_N):
            for j in range(nv - 1):
                q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                m = CORD if (bare_side and j < 2) else cloth
                F_raw.append((q, m))
            F_raw.append(((idx(i, 0), idx(i + 1, 0), o + idx(i + 1, 0), o + idx(i, 0)), CORD if bare_side else cloth))
            F_raw.append(((idx(i, nv - 1), idx(i + 1, nv - 1), o + idx(i + 1, nv - 1), o + idx(i, nv - 1)), cloth))
        Nn = N.reshape(-1, 3)
        ax0, ax1 = G[:, 0] - G[:, 1], G[:, -1] - G[:, -2]
        F2 = []
        for q, m in F_raw:
            in_ = [k >= o for k in q]
            if not any(in_):
                nrm = Nn[list(q)].sum(0)
            else:
                nrm = ax0[q[0] // nv] if (q[0] % nv == 0) else ax1[q[0] // nv]
            p = np.cross(V_raw[q[1]] - V_raw[q[0]], V_raw[q[2]] - V_raw[q[0]])
            F2.append((q if p @ nrm >= 0 else q[::-1], m))
        V, F = compact_part(V_raw, F2)
        W = sleeve_weights(skin, C, V, side)
        car.put(V, F, W)
        all_v.append(V)
        all_w.append(W)

        # Crossed cream cords wrapping tightly from sleeve upper arm down above bracer edge
        xc_a = xa + (SLEEVE_BAND_LEN + 0.012 if bare_side else 0.036)
        xc_b = E[0] + SLEEVE_CORD_END_S * (H[0] - E[0])
        if xc_b > xc_a + 0.03 and cloth == LINEN2:
            xs_c = np.linspace(xc_a, xc_b, SLEEVE_CORD_STEPS)
            Ac, Rc = arm_profile(skin, C, side, xs_c, phis)
            us = np.linspace(0.0, 1.0, SLEEVE_CORD_STEPS)
            for sgn, phase in ((1.0, 0.25), (-1.0, 0.25 + math.pi)):
                pts = []
                for k, u in enumerate(us):
                    ang = phase + sgn * SLEEVE_CORD_TURNS * 2.0 * math.pi * u
                    phi_w = (ang + math.pi) % (2.0 * math.pi) - math.pi
                    r_interp = float(np.interp(phi_w, phis, Rc[:, k], period=2.0 * math.pi))
                    r_c = r_interp + SLEEVE_EASE + 0.0012
                    pts.append(Ac[k] + np.array((0.0, math.sin(phi_w), math.cos(phi_w))) * r_c)
                Vt, Ft, out_t = gr.tube(np.array(pts), SLEEVE_CORD_R, 6, cap=True)
                car.put(Vt, gr_outward([(q, CORD) for q in Ft], Vt, out_t), sleeve_weights(skin, C, Vt, side))

    return (np.vstack(all_v), [], np.vstack(all_w)) if all_v else (np.zeros((0, 3)), [], np.zeros((0, len(skin.groups))))


def cap_weights(skin, P_down, G, ts_grid):
    """Capelet weights in arms-down pose: torso core + limited shoulder/upper-arm share fading toward leaf tips."""
    nu, nv = G.shape[:2]
    W = cl.nearest_weights(skin, P_down, G.reshape(-1, 3)).reshape(nu, nv, -1)
    lu, ru = skin.groups.index("LeftUpperArm"), skin.groups.index("RightUpperArm")
    ls, rs = skin.groups.index("LeftShoulder"), skin.groups.index("RightShoulder")
    chest_i = skin.groups.index("UpperChest")
    for i, g in enumerate(skin.groups):
        if i in (lu, ru, ls, rs) or g in ("Chest", "UpperChest", "Spine", "Neck"):
            continue
        if "Leg" in g or g == "Hips" or "Head" in g:
            W[..., chest_i] += W[..., i]
            W[..., i] = 0.0
        elif g.startswith("Left"):
            W[..., lu] += W[..., i]
            W[..., i] = 0.0
        elif g.startswith("Right"):
            W[..., ru] += W[..., i]
            W[..., i] = 0.0
    left_mask = (ts_grid < math.pi)[:, None]
    W[..., chest_i] += np.where(left_mask, W[..., ru] + W[..., rs], W[..., lu] + W[..., ls])
    W[..., ru] = np.where(left_mask, 0.0, W[..., ru])
    W[..., rs] = np.where(left_mask, 0.0, W[..., rs])
    W[..., lu] = np.where(left_mask, W[..., lu], 0.0)
    W[..., ls] = np.where(left_mask, W[..., ls], 0.0)
    v_grid = np.linspace(0.0, 1.0, nv)[None, :]
    arm_cap = 0.42 * (1.0 - sst(0.25, 0.90, v_grid))
    for u_idx in (lu, ru):
        excess = np.maximum(0.0, W[..., u_idx] - arm_cap)
        W[..., u_idx] -= excess
        W[..., chest_i] += excess
    for _ in range(28):
        a = np.pad(W, ((1, 1), (1, 1), (0, 0)), mode="edge")
        W = 0.4 * W + 0.15 * (a[2:, 1:-1] + a[:-2, 1:-1] + a[1:-1, 2:] + a[1:-1, :-2])
    return W / W.sum(2)[..., None]


def cap_free_and_hood(car, skin, C, body, rig, bodice, slv_V, slv_W, cfg):
    """Short leaf-pointed wool capelet (with libre hem), fallen hood behind shoulders, and brass leaf clasp."""
    P_down = gu.posed(body, rig, fp.arms_down)
    M = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()

    bod_W = bf.mix(bodice.cl.S, skin.Wb, bodice.cl.n)
    bod_P = pose_v(bodice.base[0], bod_W, M)
    low_skin = (skin.warm > 0.5) & (P_down[:, 2] < CAPE_LOW_SKIN_Z)
    skin_polys = [tuple(t) for t in skin.T if not low_skin[t].any()]
    o1 = len(P_down)
    all_pts = [tuple(p) for p in np.vstack([P_down, bod_P])]
    all_polys = skin_polys + [tuple(int(v) + o1 for v in t) for t in bodice.cl.T]
    if len(slv_V):
        slv_P = pose_v(slv_V, slv_W, M)
        # No faces needed from sleeves except bounding proxy rays are primarily torso/arms
        _ = slv_P
    bvh = BVHTree.FromPolygons(all_pts, all_polys)

    c = np.array(CAPE_AXIS)
    zs = np.arange(CAPE_RAY_Z[0], CAPE_RAY_Z[1], -0.004)
    nu = CAPE_POINTS * CAPE_SUB * 2 + 1
    is_v = cfg["neck"] == "v"
    open_top, open_bot = CAPE_OPEN_V if is_v else (CAPE_OPEN_TOP, CAPE_OPEN_BOT)
    ts_base = np.linspace(open_top, 2.0 * math.pi - open_top, nu)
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

    nv = CAPE_NV
    half_nu = nu // 2
    prof = np.zeros((nu, 121, 2))
    vs = np.linspace(0.0, 1.0, 121)
    hem_z_col = np.zeros(nu)
    for j in range(nu):
        t = ts_base[j]
        front_back = (1.0 - math.cos(t)) / 2.0
        shoulder = math.sin(t) ** 2
        base_drop = lerp(CAPE_DROP[0], CAPE_DROP[2], front_back) + (CAPE_DROP[1] - 0.5 * (CAPE_DROP[0] + CAPE_DROP[2])) * shoulder
        phase = (j % (2 * CAPE_SUB)) / float(2 * CAPE_SUB)
        tooth = max(0.0, 1.0 - abs(2.0 * phase - 1.0)) ** 0.90
        front_fade = min(1.0, j / 5.0, (nu - 1 - j) / 5.0)
        if human():         # straight hem, a little longer (no leaf points)
            hem = CAPE_TOP_Z - base_drop - HUMAN_CAPE_DROP * (0.35 + 0.65 * front_fade)
        else:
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
        v_len = max(0.10, CAPE_TOP_Z - hem_z_col[j])
        vv = np.concatenate([np.linspace(0.0, 1.0 - CAPE_PIPE_W / v_len, nv - 1), [1.0]])
        side_front = max(0.0, 1.0 - min(j, nu - 1 - j) / float(CAPE_SUB))
        sg = 1.0 if j < half_nu else -1.0
        for k, v in enumerate(vv):
            t = t0 + sg * (open_bot - open_top) * sst(0.12, 0.85, v) * side_front
            r_, z_ = prof[j, int(round(v * 120))]
            flare = 0.018 * (v ** 1.35)
            fold = 0.0050 * sst(0.15, 0.90, v) * (0.5 + 0.5 * math.sin(CAPE_POINTS * t))
            r_ += flare + fold
            G[j, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)

    ax = np.array((c[0], c[1], CAPE_AX_Z))
    N = gu.grid_normals(G)
    if ((G - ax) * N).sum() < 0:
        N = -N

    W = cap_weights(skin, P_down, G, ts_base)
    V_flat = G.reshape(-1, 3)
    W_flat = W.reshape(-1, W.shape[2])
    assert np.isfinite(V_flat).all() and np.isfinite(W_flat).all() and (W_flat.sum(1) > 1e-6).all()

    faces = []
    for q, m in gr.grid_faces(nu, nv, WOOL, closed=False):
        j_min = min(k % nv for k in q)
        i_min = min(k // nv for k in q)
        i_max = max(k // nv for k in q)
        edge_cord = (j_min >= nv - 2) or (i_min == 0) or (i_max >= nu - 1)
        faces.append((q, CORD if edge_cord else m))
    faces = gr.face_out(faces, V_flat, N.reshape(-1, 3))

    v_grid = np.repeat(np.linspace(0.0, 1.0, nv)[None, :], nu, axis=0)
    free = sst(0.22, 1.0, v_grid).ravel()
    V_cape_T = gu.unpose(V_flat, W_flat, M)
    car.put(V_cape_T, faces, W_flat, free=free)

    # Fallen hood behind shoulders resting smoothly from collar onto capelet upper back
    phis_h = np.linspace(-HOOD_PHI, HOOD_PHI, HOOD_NU)
    Gh = np.zeros((HOOD_NU, HOOD_NV, 3))
    uc_i, nk_i = skin.groups.index("UpperChest"), skin.groups.index("Neck")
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
            u = k / float(HOOD_NV - 1)
            z_ = z_start - L_h * min(u / HOOD_ROLL_TUCK, 1.0)
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh_hood.ray_cast(Vector((c[0], c[1], z_)) + d * 0.40, -d, 0.40)
            r_base = 0.40 - hit[3] if hit[0] is not None else 0.068
            fold_s = (
                HOOD_COWL_MAX * math.sin(math.pi * min(u / 0.92, 1.0)) ** 0.8
                + 0.0045 * math.sin(3.0 * math.pi * u) * math.sin(math.pi * u)
            ) * (0.45 + 0.55 * cf)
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
    Fh = gr.face_out(gr.grid_faces(HOOD_NU, HOOD_NV, WOOL, closed=False), Vh, Nh.reshape(-1, 3))
    car.put(gu.unpose(Vh, Wh_flat, M), Fh, Wh_flat)

    # Green-patinated brass leaf clasp closing front capelet at throat (collar neck)
    if not is_v:
        i_l = 2
        k_c = int(np.argmin(np.abs(G[0, :, 2] - CLASP_Z)))
        p_l, p_r = G[i_l, k_c], G[nu - 1 - i_l, k_c]
        pc = 0.5 * (p_l + p_r)
        nc = unit(0.5 * (N[i_l, k_c] + N[nu - 1 - i_l, k_c]) + np.array((0.0, -0.7, 0.15)))
        W_l = 0.5 * (W[i_l, k_c] + W[nu - 1 - i_l, k_c])
        clasp = toggle_solid(LEA2) if human() else leaf_clasp_solid(HOJA, length=LEAF_CLASP_LEN, half_w=LEAF_CLASP_W)
        # Rotate leaf horizontally/angled slightly at throat
        clasp_placed = at_frame(clasp, frame_at(nc), pc + nc * CLASP_LIFT)
        Vc = gu.unpose(clasp_placed[0], np.tile(W_l, (len(clasp_placed[0]), 1)), M)
        pc_u = gu.unpose(pc[None], W_l[None], M)[0]
        car.knob(pc_u, Vc, clasp_placed[1], W_l)


def collar_clasp(car, skin, C, bodice):
    """Places a small patinated-brass leaf clasp at the front stand collar when capelet is off."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in bodice.base[0]], [tuple(t) for t in bodice.cl.T])
    z = C.B["Neck"][2] + COLLAR_H * 0.42
    hit = bvh.ray_cast(Vector((0.0, -0.45, z)), Vector((0.0, 1.0, 0.0)), 0.7)
    if hit[0] is None:
        return
    p = np.array(hit[0])
    n = unit(np.array(hit[1]) + np.array((0.0, -0.65, 0.0)))
    clasp = toggle_solid(LEA2, TOGGLE_R * 0.85) if human() else leaf_clasp_solid(HOJA, length=LEAF_CLASP_LEN * 0.85, half_w=LEAF_CLASP_W * 0.85)
    W_p = gr.nearest_w(skin, p[None])[0]
    solid(car, at_frame(clasp, frame_at(n), p + n * 0.0018), W_p, p)


def chest(C, body, rig, skin, keys, cfg=None):
    """Builds arquera_pecho_f across seed variants of top, neck, sleeves, and capelet."""
    cfg = cfg or variant_chest(0)
    _style(cfg)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)

    top, neck = cfg["top"], cfg["neck"]
    cut = cfg.get("cut", "long") if top == "tunic" else None
    low = {"long": (0.0, 0.94), "short": (SHORT_VALLEY_Z - 0.06, SHORT_VALLEY_Z + 0.04), "dress": (0.0, 1.0)}.get(cut, (1.10, 1.22))
    fine_fn = lambda G: ((G[:, 2] > 1.18) if neck != "collar" else np.zeros(len(G), bool)) | (
        (G[:, 2] > low[0]) & (G[:, 2] < low[1])
    )
    if neck == "collar":
        bodice = cj.layer(skin, C, cut_bodice(C, cfg), BODICE_EASE, NP, torso=True, split=False, trim=0,
                          mats=(LINEN, LINEN), extra=bodice_folds(C, cfg), fine=fine_fn)
    else:
        closed_ref = None
        if neck == "v":
            closed_ref = cj.layer(skin, C, cut_bodice(C, dict(cfg, neck="collar")), BODICE_EASE, NP,
                                  torso=True, split=False, trim=0, mats=(LINEN, LINEN),
                                  extra=bodice_folds(C, dict(cfg, neck="collar")))
        bodice = BodiceLayer(skin, C.M, cut_bodice(C, cfg), BODICE_EASE, torso=True, split=False, trim=0,
                             mats=(LINEN, LINEN), extra=bodice_folds(C, cfg), fine=fine_fn,
                             neck=neck, hipf=C.M["hipf"], closed_ref=closed_ref,
                             zfade=V_NECK_ZFADE_CROP if top == "crop" else V_NECK_ZFADE[0])
        bodice.shape(skin.P0, NP)
    bodice.wall_mat = LINEN

    decos = []
    if cut == "dress":
        decos.append(dress_trims(bodice, C, cfg["skirt"]))
    elif top == "tunic":
        decos.append(tunic_vine_band(bodice, C, cut))

    # Cream piping along cut necklines (v, one_shoulder, halter) and crop leaf hem
    if neck != "collar" or top == "crop" or cfg["sleeves"] == "none":
        def keep_pipe(pts):
            # A shoulder armhole loop a sleeve starts in: no cream ring there (it showed as a loose patch with skin
            # between it and the sleeve cap once the arms came down)
            # (V and human one-shoulder; the elven one-shoulder seeds were approved with their ring)
            sleeved = (neck == "v" or (neck == "one_shoulder" and cfg.get("style") == "humana"))                 and cfg["sleeves"] not in ("none", "detached")
            if sleeved and np.ptp(np.sign(pts[:, 0])) == 0 and np.abs(pts[:, 0]).min() > ARMHOLE_PIPE_X:
                return False
            if top == "crop" and pts[:, 2].max() < 1.215:
                return True
            if neck != "collar" and pts[:, 2].min() > 1.165 and abs(pts[:, 0].mean()) < 0.145:
                return True
            if cfg["sleeves"] == "none" and pts[:, 2].mean() > 1.23 and abs(pts[:, 0].mean()) > 0.105:
                return True
            return False

        ed_pipe = filter_edging(cj.edging(bodice, COLLAR_PIPING_W, CORD, t=COLLAR_PIPING_T), keep_pipe)
        if ed_pipe is not None:
            decos.append(ed_pipe)

    arm_car = gr.Car(ghost)
    slv_V, _, slv_W = sleeves(arm_car, skin, C, cfg)
    if cfg["sleeves"] != "none":
        decos.append(arm_car.bind())

    cape_car = gr.Car(ghost, (skin.warm < 0.5) & (skin.wleg < 0.5))
    cape_car.clear, cape_car.rounds = 0.008, 10
    if cfg["capelet"] == "on":
        cap_free_and_hood(cape_car, skin, C, body, rig, bodice, slv_V, slv_W, cfg)
        decos.append(cape_car.bind())
    elif neck == "collar":
        col_car = gr.Car(ghost, skin.warm < 0.5)
        collar_clasp(col_car, skin, C, bodice)
        decos.append(col_car.bind())
    if neck == "v" and human():
        lace_car = gr.Car(ghost, skin.warm < 0.5)
        v_lacing(lace_car, skin, bodice)
        decos.append(lace_car.bind())

    ob = piece("chest", body, rig, skin, [bodice, ghost], decos, keys, cfg=cfg)
    if cut in ("long", "dress"):
        rigid_hips(ob)
    # Mark tunic extension below hip belt (z < 0.945) as libre for cloth simulation & Sentada sit_drape
    if cut == "long" and at.FREE_ATTR in ob.data.color_attributes:
        me = ob.data
        ca = me.color_attributes[at.FREE_ATTR]
        V0 = np.array([v.co for v in me.vertices])
        free_t = sst(0.948, 0.870, V0[:, 2]) * 0.65
        old = np.array([d.color[0] for d in ca.data])
        merged = np.maximum(old, free_t)
        cols = np.column_stack([merged, merged, merged, np.ones(len(merged))]).ravel()
        ca.data.foreach_set("color", cols)
    return ob


# ------------------------------------------------------------------ brazales (Hands): laced leather archer bracers + tooled leaf

def arms(C, body, rig, skin, keys, cfg=None):
    """Builds arquera_brazales_f: leather forearm bracers on both arms, laced, with a tooled leather leaf
    (human style: straight cuffs, no leaf)."""
    _style(cfg)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    E, H = C.B["LowerArm"], C.B["Hand"]
    cut = dict(s0=BRACER_S0, s1=BRACER_S1) if human() else dict(s0=BRACER_S0, s1=BRACER_S1, zig=(4, BRACER_ZIG, "pico"))
    L = cj.layer(
        skin, C,
        cj.cut_arm(C, cut),
        BRACER_EASE, NP, mats=(LEA, LEA2), sharp=True,
    )
    L.wall_mat = LEA2
    D = cj.edging(L, BRACER_CUFF_W, LEA2, step=0.006, t=BRACER_CUFF_T)
    car = gr.Car(ghost, skin.warm > 0.25)

    phis = np.linspace(-math.pi, math.pi, 32, endpoint=False)
    for side in (1, -1):
        xs_b = np.linspace(lerp(E[0], H[0], BRACER_S0 + 0.04), lerp(E[0], H[0], BRACER_S1 - 0.03), 18)
        Ab, Rb = arm_profile(skin, C, side, xs_b, phis)

        # Raised tooled leather leaf motif conformed seamlessly along outer forearm face (phi = BRACER_LEAF_PHI)
        n_lf = 14
        us_l = np.linspace(0.0, 1.0, n_lf)
        r_leaf_b = np.interp(BRACER_LEAF_PHI, phis, Rb[:, 0], period=2.0 * math.pi)
        ang_w = BRACER_LEAF_W / max(r_leaf_b, 0.025)
        cen_s = np.linspace(E[0] + (BRACER_S0 + 0.14) * (H[0] - E[0]), E[0] + (BRACER_S1 - 0.10) * (H[0] - E[0]), n_lf)
        _, Rl = arm_profile(skin, C, side, cen_s, phis)
        # 5 longitudinal strip columns across leaf width: left base (-1), left mid (-0.5), spine (0), right mid (+0.5), right base (+1)
        Gl_top = np.zeros((n_lf, 5, 3))
        Gl_bot = np.zeros((n_lf, 5, 3))
        for k, u in enumerate(us_l):
            x_ = side * cen_s[k]
            w_scale = max(0.08, (math.sin(math.pi * (u ** 0.72)) ** 0.90) * (1.0 - 0.10 * u))
            tip_taper = math.sin(math.pi * (0.08 + 0.84 * u))
            for j, c_w in enumerate((-1.0, -0.5, 0.0, 0.5, 1.0)):
                phi = BRACER_LEAF_PHI + c_w * w_scale * ang_w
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
                q = (idxl(i, j), idxl(i + 1, j), idxl(i + 1, j + 1), idxl(i, j + 1))
                Fl.append((q, LEA2))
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
        if not human():         # the tooled leaf is elven; the human bracer stays plain
            car.put(Vl, Fl_out, sleeve_weights(skin, C, Vl, side))

        # Criss-cross cord lacing + eyelets along front-inner seam (phi = BRACER_LACE_PHI)
        n_rows = BRACER_LACE_CROSS + 1
        xs_l = np.linspace(lerp(E[0], H[0], BRACER_S0 + 0.07), lerp(E[0], H[0], BRACER_S1 - 0.05), n_rows)
        Al, R_lace = arm_profile(skin, C, side, xs_l, phis)
        pts_eye = [[], []]
        for k in range(n_rows):
            rk_m = float(np.interp(BRACER_LACE_PHI, phis, R_lace[:, k], period=2.0 * math.pi)) + BRACER_EASE
            dphi = BRACER_LACE_W / max(rk_m, 0.025)
            for s_idx, sg in enumerate((-1.0, 1.0)):
                phi = BRACER_LACE_PHI + sg * dphi
                rk = float(np.interp(phi, phis, R_lace[:, k], period=2.0 * math.pi)) + BRACER_EASE + 0.0008
                n_d = np.array((0.0, math.sin(phi), math.cos(phi)))
                pe = Al[k] + n_d * rk
                pts_eye[s_idx].append(pe)
                ey = stack([(0.0, ngon(0.0028, 8)), (0.0014, ngon(0.0022, 8))], HOJA)
                solid(car, at_frame(ey, frame_at(n_d), pe), sleeve_weights(skin, C, pe[None], side)[0], pe)
        for k in range(n_rows - 1):
            for p_a, p_b in ((pts_eye[0][k], pts_eye[1][k + 1]), (pts_eye[1][k], pts_eye[0][k + 1])):
                mid = 0.5 * (p_a + p_b)
                n_mid = unit(np.array((0.0, math.sin(BRACER_LACE_PHI), math.cos(BRACER_LACE_PHI))))
                pts_cr = np.vstack([p_a, mid + n_mid * 0.0014, p_b])
                Vt, Ft, out_t = gr.tube(pts_cr, BRACER_LACE_R, 6, cap=True)
                car.put(Vt, gr_outward([(q, CORD) for q in Ft], Vt, out_t), sleeve_weights(skin, C, Vt, side))

    return piece("arms", body, rig, skin, [L, ghost], [D, car.bind()], keys)


# ------------------------------------------------------------------ piernas (Legs): shorts, belt, pouch & 4 skirts

def hang_radius(hm, t, z):
    ax, zs, ts, R = hm
    i = int(np.argmin(np.abs(zs - z)))
    return float(np.interp((t + math.pi) % (2.0 * math.pi) - math.pi, ts, R[i], period=2.0 * math.pi))


def hip_frame(hm, t, z0, z1, off0, off1):
    """Anchor and local axes lying flush along hip radius between z0 and z1."""
    ax = hm[0]
    d = np.array((math.sin(t), -math.cos(t), 0.0))
    p0 = np.array((ax[0], ax[1], z0)) + d * (hang_radius(hm, t, z0) + off0)
    p1 = np.array((ax[0], ax[1], z1)) + d * (hang_radius(hm, t, z1) + off1)
    y = unit(p0 - p1)
    z = unit(d - y * (d @ y))
    x = np.cross(y, z)
    return p0, np.stack([x, y, z], 1)


def strap_loop(w, y0, y1, z):
    pts = [(0.0, y0, z), (0.0, y1, z)]
    V, F, out = gr.tube(np.array(pts), w * 0.48, 6, cap=True)
    return V, [(q, LEA2) for q in F]


def hang(C, skin, layer, hm, S):
    """cuero_juegos.sheet laid cleanly in metres with folded ribs, thick inner surface, edge binding, optional vine UV."""
    nu, nv = S["nu"], S["nv"]
    F = cj.sheet(C, skin, layer, hm, dict(S, folds=(1.0, 0.0), mats=(S["mat"], S["mat"]), band=(0, 0), bottom=0.30))
    V = F.V.reshape(nv, nu, 3)
    vine_row = S.get("vine", False)
    band_w = VINE_V if vine_row else 0.008
    for i in range(nu):
        L = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(V[:, i], axis=0), axis=1))])
        q = np.concatenate([np.linspace(0.0, max(0.01, L[-1] - band_w), nv - 1), [L[-1]]])
        V[:, i] = np.stack([np.interp(q, L, V[:, i, k]) for k in range(3)], 1)
    ax = np.array((hm[0][0], hm[0][1], 0.0))
    n = V - ax
    n[..., 2] = 0.0
    n /= np.linalg.norm(n, axis=2)[..., None]
    t = np.unwrap(np.arctan2(n[..., 0], -n[..., 1]), axis=1)
    top_ref = S.get("top_ref", S["top"])
    drop = top_ref - V[..., 2]
    f, dep, ph = S["fold"]
    w = t + 0.10 * np.sin(2.0 * t + ph) + 0.05 * np.sin(5.0 * t + 2.0 * ph)
    crest = (0.5 + 0.5 * np.sin(f * w + ph)) ** 1.5
    fine = 0.5 + 0.5 * np.sin(3.0 * f * w + 1.7 * ph)
    V = V + n * (dep * sst(0.015, 0.34, drop) * crest + 0.04 * dep * sst(0.04, 0.28, drop) * fine)[..., None]

    G = np.transpose(V, (1, 0, 2))
    N = gu.grid_normals(G)
    if (N * np.transpose(n, (1, 0, 2))).sum() < 0:
        N = -N
    Vs, Fs, _ = gu.shell(G, N, S.get("thick", 0.0018), S["mat"], skip=("lo",), inner=S.get("inner", 99))
    o = nu * nv
    hem_mat = RIBETE if vine_row else CORD
    edge_mat = CORD if S.get("bind_sides", True) else S["mat"]
    faces = []
    for q, m in Fs:
        js = [(k % o) % nv for k in q]
        is_ = [(k % o) // nv for k in q]
        inner = [k >= o for k in q]
        if max(js) == 0 and any(inner):
            continue
        if all(inner):
            m = S["mat"]
        elif any(inner):
            m = edge_mat if (max(is_) <= 1 or min(is_) >= nu - 2) else hem_mat
        elif min(js) >= nv - 2:
            m = hem_mat
        elif max(is_) == 1 or min(is_) == nu - 2:
            m = edge_mat
        else:
            m = S["mat"]
        faces.append((q, m))
    if S.get("bind_sides", True):
        for a, b in ((0, 1), (nu - 1, nu - 2)):
            d = Vs[b * nv:(b + 1) * nv] - Vs[a * nv:(a + 1) * nv]
            Vs[b * nv:(b + 1) * nv] = Vs[a * nv:(a + 1) * nv] + d / np.maximum(np.linalg.norm(d, axis=1), 1e-9)[:, None] * 0.0055
            Vs[o + b * nv:o + (b + 1) * nv] = Vs[b * nv:(b + 1) * nv] - N[b] * S.get("thick", 0.0018)
    Nn = np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)])
    faces = gr_outward(faces, Vs, Nn)

    uv = np.full((2 * o, 3), -9.0)
    if vine_row:
        hem_pts = Vs[:o].reshape(nu, nv, 3)[:, -1]
        arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(hem_pts, axis=0), axis=1))]) / VINE_U
        uv[np.arange(nu) * nv + nv - 1] = np.stack([arc, np.zeros(nu), np.zeros(nu)], 1)
        uv[np.arange(nu) * nv + nv - 2] = np.stack([arc, np.ones(nu), np.zeros(nu)], 1)

    T = np.arange(nv * nu).reshape(nv, nu).T.ravel()
    two = np.concatenate([T, T])
    shell0, fr = F.shell, np.asarray(F.free)
    F.V, F.uv, F.free = Vs, uv, fr[two]
    F.tri, F.bary, F.p0 = F.tri[two], F.bary[two], F.p0[two]
    inv = np.empty(o, int)
    inv[T] = np.arange(o)
    T_ = np.arctan2(V[..., 0], -(V[..., 1] - ax[1])).ravel()
    hip_joint = min(C.B["UpperLeg"][2], top_ref - 0.025)
    ramp = sst(0.0, 0.11, hip_joint - V[..., 2].ravel())
    share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_)) / 2.0) * ramp
    left = sst(-0.50, 0.50, np.sin(T_))
    gi = [skin.groups.index(g) for g in ("Hips", "LeftUpperLeg", "RightUpperLeg")]

    def weights(A):
        W = A[:o][inv] * (1.0 - ramp)[:, None]
        for g_i, w_ in zip(gi, (ramp - share, share * left, share * (1.0 - left))):
            W[:, g_i] += w_
        return W[two]

    F.W = weights
    F.shell = lambda P, G_: shell0(P, G_)[two]
    F.v = [0] * len(Vs)
    F.f = [(tuple(q), m, tuple(q), True) for q, m in faces]
    return F


def leaf_panel_hem(a, b, z_val, depth, points=2):
    """Sharp elven leaf-pointed panel hem across span [a, b] (human style: straight, at the teeth's mean)."""
    if human():
        return lambda t: z_val - 0.5 * depth

    def hem(t):
        u = np.clip((t - a) / max(b - a, 1e-4), 0.0, 1.0)
        return z_val - depth * float(cj.tooth(u * points, "pico"))
    return hem


def build_skirt(C, skin, shorts, hm, skirt_kind):
    """Builds one of the four archer skirt styles (leaf, mini, loincloth, slit) over the dark linen shorts."""
    sheets = []
    two = 2.0 * math.pi

    if skirt_kind in ("leaf", "mini"):
        is_mini = skirt_kind == "mini"
        z_v = SKIRT_MINI_VALLEY if is_mini else SKIRT_LEAF_VALLEY
        drop = SKIRT_MINI_DROP if is_mini else SKIRT_LEAF_DROP
        nv_p = 9 if is_mini else 12
        # Staggered overlapping leaf panels: 3 under-panels + 3 offset over-panels (>= 4 mm radial clearance)
        under_spans = (
            (-0.82, 0.82, 0.0044, 0.0075),
            (1.18, 2.86, 0.0044, 0.0075),
            (3.42, 5.10, 0.0044, 0.0075),
        )
        over_spans = (
            (0.25, 1.90, 0.0056, 0.0135),
            (2.38, 3.90, 0.0056, 0.0135),
            (4.38, two - 0.25, 0.0056, 0.0135),
        )
        for k, (a, b, e0, e1) in enumerate(under_spans):
            span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
            sheets.append(hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP, top_ref=SKIRT_TOP,
                hem=leaf_panel_hem(a + 0.04, b - 0.04, z_v, drop, points=2),
                nu=24, nv=nv_p, inner=2, ease=(e0, e1), flare=0.14 if not is_mini else 0.11,
                fold=(10, 0.016 if not is_mini else 0.011, 0.4 * k), mat=LINEN, bind_sides=True, vine=False,
            )))
        for k, (a, b, e0, e1) in enumerate(over_spans):
            span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
            sheets.append(hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP + 0.0004, top_ref=SKIRT_TOP,
                hem=leaf_panel_hem(a + 0.04, b - 0.04, z_v + 0.008, drop, points=2),
                nu=24, nv=nv_p, inner=2, ease=(e0, e1), flare=0.16 if not is_mini else 0.13,
                fold=(10, 0.018 if not is_mini else 0.012, 0.4 * k + 0.7), mat=LINEN, bind_sides=True, vine=False,
            )))
        return sheets

    if skirt_kind == "loincloth":
        # Long front and long back leaf-pointed panels to knee; hips bare at sides showing dark linen shorts
        hf = SKIRT_LOIN_HALF
        specs = (
            ((-hf, hf), SKIRT_LOIN_FRONT_Z, True),
            ((math.pi - hf - 0.04, math.pi + hf + 0.04), SKIRT_LOIN_BACK_Z, False),
        )
        for (a, b), z_tip, use_vine in specs:
            span = lambda v, a=a, b=b: (a + 0.07 * v, b - 0.07 * v)  # noqa: E731
            sheets.append(hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP, top_ref=SKIRT_TOP,
                hem=(lambda t, a=a + 0.07, b=b - 0.07, zt=z_tip: zt + HUMAN_LOIN_HEM[0] + HUMAN_LOIN_HEM[1] * (2.0 * np.clip((t - a) / max(b - a, 1e-4), 0.0, 1.0) - 1.0) ** 2)
                if human() else
                (lambda t, a=a + 0.07, b=b - 0.07, zt=z_tip: zt + 0.058 * (abs(2.0 * np.clip((t - a) / max(b - a, 1e-4), 0.0, 1.0) - 1.0) ** 1.3)),
                nu=22, nv=16, inner=2, ease=(0.0052, 0.0110), flare=0.12,
                fold=(8, 0.014, 0.3), mat=LINEN, bind_sides=True, vine=use_vine and not human(),
            )))
        return sheets

    # skirt_kind == "slit": calf-length skirt, closed hip top above SKIRT_SLIT_APEX_Z then open high on BOTH thighs
    # Upper closed hip band around sides (from SKIRT_TOP down to SKIRT_SLIT_APEX_Z)
    for k, (a, b) in enumerate(((SKIRT_SLIT_HALF_F - 0.06, math.pi - SKIRT_SLIT_HALF_B + 0.06),
                                (math.pi + SKIRT_SLIT_HALF_B - 0.06, two - SKIRT_SLIT_HALF_F + 0.06))):
        sheets.append(hang(C, skin, shorts, hm, dict(
            span=lambda v, a=a, b=b: (a, b), top=SKIRT_TOP, top_ref=SKIRT_TOP,
            hem=lambda t: SKIRT_SLIT_APEX_Z,
            nu=12, nv=4, inner=2, ease=(0.0038, 0.0044), flare=0.02,
            fold=(8, 0.003, 0.0), mat=LINEN, bind_sides=False, vine=False,
        )))
    # Front and back full calf-length panels with high slits along both outer thighs
    for a, b, use_vine in (
        (-SKIRT_SLIT_HALF_F, SKIRT_SLIT_HALF_F, True),
        (math.pi - SKIRT_SLIT_HALF_B, math.pi + SKIRT_SLIT_HALF_B, False),
    ):
        sheets.append(hang(C, skin, shorts, hm, dict(
            span=lambda v, a=a, b=b: (a + 0.08 * sst(0.10, 0.85, v), b - 0.08 * sst(0.10, 0.85, v)),
            top=SKIRT_TOP, top_ref=SKIRT_TOP,
            hem=leaf_panel_hem(a + 0.08, b - 0.08, SKIRT_SLIT_Z, SKIRT_SLIT_DROP, points=3),
            nu=28, nv=18, inner=2, ease=(0.0050, 0.0155), flare=0.14,
            fold=(10, 0.018, 0.6), mat=LINEN, bind_sides=True, vine=use_vine and not human(),
        )))
    return sheets


def legs(C, body, rig, skin, keys, cfg=None):
    """Builds arquera_piernas_f: dark shorts, hip belt with leaf buckle, right-hip pouch, and skirt."""
    cfg = cfg or variant_legs(0)
    _style(cfg)
    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)

    shorts = cj.layer(
        skin, C,
        cl.cut_shorts(C, dict(top=SHORTS_TOP - M["crotch"], in_=SHORTS_IN, out=SHORTS_OUT)),  # cut_shorts' top is over the crotch
        SHORTS_EASE, NP, torso=True, split=False, trim=0, seams=(C.side,), mats=(LINEN2, LINEN2),  # torso hull like the tunic: the belt rides over it, not in the small of the back
    )
    shorts.wall_mat = LINEN2

    hm = cj.hang_map(C, skin, SKIRT_TOP, 0.30, shorts)      # the same bottom the sheets ask for (cj.sheet bottom=0.30)
    sk_sheets = build_skirt(C, skin, shorts, hm, cfg["skirt"])

    belt = cfg["skirt"] in BELT_SKIRTS and cfg["gear"] == "pouch"
    D = Deco(shorts)
    c = np.array((0.0, -M["hipf"], BELT_Z))
    runs = D.ring(c, (0.0, 0.0, 1.0), n=120)
    for run, closed in (runs if belt else ()):
        D.strap(run, closed, BELT_W, LEA, t=BELT_T)
        # Stitched leather border ribs along belt edges
        for dy in (-1.0, 1.0):
            base = len(D.v)
            for i in run:
                y_off = dy * (BELT_W / 2.0 - 0.0024)
                D.v += [
                    (i, 0.0, y_off - 0.0010, BELT_T - 0.0004),
                    (i, 0.0, y_off, BELT_T + 0.0009),
                    (i, 0.0, y_off + 0.0010, BELT_T - 0.0004),
                ]
            m = len(run)
            for k in range(m if closed else m - 1):
                a, b = base + 3 * k, base + 3 * ((k + 1) % m)
                ref = tuple(range(a, a + 3)) + tuple(range(b, b + 3))
                for r in range(2):
                    D.f.append(((a + r, a + r + 1, b + r + 1, b + r), LEA2, ref, True))

    car = gr.Car(ghost, skin.warm < 0.5)
    Wh = group_w(skin, Hips=1.0)
    if belt:
        run = max(runs, key=lambda r: len(r[0]))[0]
        P0 = np.array([(D.G0[t] * b[:, None]).sum(0) for t, b in zip(D.tri, D.bary)])
        front = min(run, key=lambda i: abs(P0[i, 0]) + (P0[i, 1] > 0) * 9.0)
        nrm = unit(np.array((P0[front, 0], P0[front, 1] + M["hipf"], 0.0)))
        solid(car, at_frame(plain_buckle(HOJA) if human() else twin_leaf_buckle(HOJA), frame_at(nrm), P0[front] + nrm * (BELT_T + 0.0004)), Wh, P0[front])

    if cfg["gear"] == "pouch":
        side_w = lambda t, k=0.18: group_w(skin, Hips=1.0 - k, **{("LeftUpperLeg" if math.sin(t) > 0 else "RightUpperLeg"): k})  # noqa: E731
        pw, ph, pd = POUCH_DIM
        p_pos, Bp = hip_frame(hm, POUCH_T, POUCH_TOP_Z, POUCH_BOT_Z, 0.012, 0.022)
        fake = Deco(shorts)
        cj.pouch(fake, 0, pw, ph, pd, LEA, LEA2, HOJA)
        part_v = np.array(fake.v)[:, 1:]
        part_f = []
        for q, m, ref, _ in fake.f:
            nn_ = np.cross(part_v[q[1]] - part_v[q[0]], part_v[q[2]] - part_v[q[0]])
            part_f.append((q if nn_ @ (part_v[list(q)].mean(0) - part_v[list(ref)].mean(0)) >= 0 else q[::-1], m))
        # Hang slightly down from belt with two clean leather keeper straps
        pc = p_pos - Bp[:, 1] * (ph * 0.52) + Bp[:, 2] * (pd * 0.42)
        Wb = side_w(POUCH_T)
        solid(car, at_frame((part_v, part_f), Bp, pc), Wb, pc)
        ax2 = hm[0]
        for dx in ((-pw * 0.28, pw * 0.28) if belt else ()):   # no belt: sewn to the skirt (keeper straps went up into nothing)
            t_s = POUCH_T + dx / max(hang_radius(hm, POUCH_T, BELT_Z), 0.12)
            d_s = np.array((math.sin(t_s), -math.cos(t_s), 0.0))
            b_pt = np.array((ax2[0], ax2[1], BELT_Z - 0.004)) + d_s * (hang_radius(hm, t_s, SKIRT_TOP) + BELT_T + 0.0012)
            a_pt = pc + Bp[:, 0] * dx + Bp[:, 1] * (ph * 0.45)
            y_b = unit(b_pt - a_pt)
            x_b = unit(np.cross(y_b, d_s))
            fr_b = np.stack([x_b, y_b, np.cross(x_b, y_b)], 1)
            lg_b = np.linalg.norm(b_pt - a_pt) + 0.014
            strap_v, strap_f = stack([(0.0, rrect(0.010, lg_b, 0.002, 3)), (0.0024, rrect(0.009, lg_b - 0.001, 0.002, 3))], LEA2)
            solid(car, at_frame(shift((strap_v, strap_f), (0.0, lg_b / 2.0 - 0.002, -0.0006)), fr_b, a_pt), Wh, a_pt)
            stud = stack([(0.0010, ngon(0.0036, 10)), (0.0030, ngon(0.0022, 10))], HOJA)
            solid(car, at_frame(stud, fr_b, b_pt), Wh, b_pt)

    ob = piece("legs", body, rig, skin, [shorts, ghost], ([D] if belt else []) + sk_sheets + ([car.bind()] if car.V else []), keys, cfg=cfg)
    rigid_hips(ob)
    return ob


# ------------------------------------------------------------------ botas (Feet): leather knee boots, leaf cuff, 2 straps

def fix_boot_car(car, skin):
    """Lifts toe cap slightly over boot vamp and orients all boot components outward."""
    V = np.array(car.V, float)
    if not len(V) or not len(car.f):
        return
    # Upper boot shaft component contains ankles/vamp up past z > 0.06, while toe cap stays low (z.min < 0.018, z.max > 0.025)
    adj = {}
    lea2_faces = [(i, q) for i, (q, m, _, _) in enumerate(car.f) if m == LEA2]
    for idx_f, (_, q) in enumerate(lea2_faces):
        for v in q:
            adj.setdefault(v, []).append(idx_f)
    seen_f = set()
    comps = []
    for start in range(len(lea2_faces)):
        if start in seen_f:
            continue
        comp_f, comp_v, stack_q = [], set(), [start]
        seen_f.add(start)
        while stack_q:
            ci = stack_q.pop()
            comp_f.append(lea2_faces[ci][1])
            for v in lea2_faces[ci][1]:
                comp_v.add(v)
                for ni in adj.get(v, ()):
                    if ni not in seen_f:
                        seen_f.add(ni)
                        stack_q.append(ni)
        comps.append((comp_f, np.array(sorted(comp_v), int)))
    up_tris = []
    toe_comps = []
    for comp_f, iv in comps:
        if V[iv, 2].min() < 0.018 and 0.025 < V[iv, 2].max() < 0.065:
            toe_comps.append(iv)
        else:
            for q in comp_f:
                up_tris.append((q[0], q[1], q[2]))
                if len(q) == 4:
                    up_tris.append((q[0], q[2], q[3]))
    if up_tris and toe_comps:
        up_T = np.array(up_tris, int)
        up_N = bf.vnormals(V, up_T)
        bvh_up = BVHTree.FromPolygons([tuple(p) for p in V], [tuple(t) for t in up_T])
        for iv in toe_comps:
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
    for _, f0 in bm_faces:
        if f0 is None or f0.index in seen:
            continue
        comp, stack_q = [], [f0]
        seen.add(f0.index)
        while stack_q:
            f = stack_q.pop()
            comp.append(f)
            for e in f.edges:
                for nf in e.link_faces:
                    if nf.index not in seen:
                        seen.add(nf.index)
                        stack_q.append(nf)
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
    """Builds arquera_botas_f: soft leather knee boots with dark linen leaf-point cuff and two buckled straps
    (human style: straight folded cuff)."""
    _style(cfg)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    fold = cj.creases(lambda G: G[:, 2], ((0.185, 0.024),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0.0, 1.0))  # noqa: E731

    shaft = cj.layer(
        skin, C, cj.cut_legband(C, dict(z0=BOOT_Z0, z1=BOOT_Z1)), 0.0056, NP,
        trim=0, mats=(LEA2, LEA2), seams=[lambda G: np.abs(G[:, 0]) - legx(G)],
        extra=lambda G: 0.72 * fold(G) + 0.0022 * (1.0 - sst(0.150, 0.215, G[:, 2])),
    )
    shaft.wall_mat = LEA2

    cuff = cj.layer(
        skin, C,
        cj.cut_legband(C, dict(z0=HUMAN_BOOT_CUFF_Z0, z1=BOOT_CUFF_Z1) if human() else dict(z0=BOOT_CUFF_Z0, z1=BOOT_CUFF_Z1, zig0=BOOT_CUFF_ZIG)),
        BOOT_CUFF_EASE, NP, sharp=True, trim=0, mats=(LINEN2, LINEN2),
        extra=lambda G: 0.0032 * (1.0 - sst(BOOT_CUFF_Z0, BOOT_CUFF_Z1, G[:, 2])),
    )
    cuff.wall_mat = LINEN2

    D = Deco(shaft)
    keep_st = cl.STRAP_T
    try:
        cl.STRAP_T = BOOT_STRAP_T
        for side in (1, -1):
            for z_st, w_st in BOOT_STRAPS:
                p, ax = cl.limb_point(C, "Foot", "LowerLeg", (z_st - F_[2]) / (K[2] - F_[2]), side)
                cl.belt(D, p, ax, w_st, LEA, HOJA, buckle_at=0.68 if side > 0 else 0.32,
                        size=(0.019, 0.021), n=50, reach=0.14)
    finally:
        cl.STRAP_T = keep_st

    car = gu.Carrier(ghost, skin.wleg > 0.5)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = LEA2, LEA2, HOJA, LEA2
    gu.SOLE = dict(keep[4], heel=BOOT_HEEL, back=0.052, arch=-0.0020)
    gu.last_boot(car, skin, C)
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep
    fix_boot_car(car, skin)

    return piece("feet", body, rig, skin, [shaft, cuff, ghost], [D, car.bind()], keys, cfg=cfg)


# ------------------------------------------------------------------ sitting drape ("Sentada") & finalize

def sit_drape(ob, body, rig, skin, C=None, cfg=None, is_chest=False):
    """Drapes hanging skirt panels (or tunic hip points) onto the lap and down over the knees ("Sentada" key)."""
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
    V_posed = pose_v(V0, W, M)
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

    skirt_kind = (cfg or BASE_LEGS).get("skirt", "leaf")
    has_slits = (not is_chest) and (skirt_kind == "slit")
    y_front_knee = y_knee - SIT_KNEE_FWD
    t0_all = np.arctan2(V0[:, 0] - ax[0], -(V0[:, 1] - ax[1]))
    V_tgt = V_posed.copy()
    lap_gap = SIT_LAP_GAP + (0.008 if is_chest else 0.0)

    for i in np.where(mask)[0]:
        x0, y0, z0 = V0[i]
        t0 = float(t0_all[i])
        drop = z_top - z0
        s = max(0.0, drop - 0.028)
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
            z_f = z_surf + lap_gap + z_bend
        else:
            z_f = z0

        p_front = lerp(P_hips[i], np.array((x0, y_f, z_f)), float(sst(0.0, SIT_LAP_RAMP, s)))
        p_back = P_hips[i]
        w_side = 1.0 - float(sst(SIT_SIDE_SPAN[0], SIT_SIDE_SPAN[1], abs(t0)))
        if has_slits and z0 < SKIRT_SLIT_APEX_Z and abs(t0) > SKIRT_SLIT_HALF_F - 0.12:
            w_side *= float(sst(SKIRT_SLIT_APEX_Z - SIT_SLIT_FALL, SKIRT_SLIT_APEX_Z, z0))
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
            if y > y_knee - 0.05 and z > z_knee - 0.10 and abs(t0_all[i]) < 1.35:
                mid = lap(math.copysign(SIT_THIGH_MID_X, x), y)
                if mid > 0.0 and abs(x) < SIT_THIGH_SPAN:
                    z_min = max(lap(x, y), mid - 0.018) + SIT_LEG_CLEAR + (0.006 if is_chest else 0.0)
                    if z < z_min:
                        V_tgt[i, 2] = z_min
            loc, _, f_idx, _ = bvh.find_nearest(Vector(V_tgt[i]))
            tri = legs_[f_idx]
            nn = unit((N_leg[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0))
            d_leg = float((V_tgt[i] - np.array(loc)) @ nn)
            clr = SIT_LEG_CLEAR + (0.005 if is_chest else 0.0)
            if -0.05 < d_leg < clr:
                V_tgt[i] += nn * (clr - d_leg)

    if a_e is not None:
        for _ in range(SIT_SMOOTH_ITERS):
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
    """Decimate layered surfaces, drop loose faces, clean topology, restore UVs, mark sharp & add Sentada."""
    keep_cap = gr.LIGHT_CAP
    try:
        if not dense:
            own = np.zeros(len(ob.data.vertices))
            ob.data.attributes["propio"].data.foreach_get("value", own)
            ob.data.calc_loop_triangles()
            mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
            print("%s: capas %d, piezas sueltas %d" % (slot, len(ob.data.loop_triangles) - mine, mine))
            gr.LIGHT_CAP = 0.0010 if slot == "legs" else 0.0018
            gr.lighten(ob, rig, mine + TRIS[slot])
        gr.drop_loose(ob)
        clean_mesh(ob, orient=(slot == "feet"), skin=skin)
        own_uv(ob)
        drop_unused_materials(ob)
        ob.data.set_sharp_from_angle(angle=math.radians(42))
    finally:
        gr.LIGHT_CAP = keep_cap
    if sit and slot == "legs":
        sit_drape(ob, body, rig, skin, C=C, cfg=cfg, is_chest=False)
    elif sit and slot == "chest" and (cfg or BASE_CHEST).get("top") == "tunic" and (cfg or BASE_CHEST).get("cut", "long") == "long":
        sit_drape(ob, body, rig, skin, C=C, cfg=cfg, is_chest=True)


# ------------------------------------------------------------------ sheets & QA checks

def _wear_hair(body, rig):
    """Body without hat; crisp female hairstyle tucked cleanly for inspection sheets."""
    wig = cj.Wig(body, rig, "media_melena")
    wig.wear(None, [], "suelto")
    return wig


def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, wig=None):
    """Renders 8 combined seed looks (front & 3/4, no hat) to docs/galeria/personajes/arquera_comun/arquera_semillas[_bust].png."""
    import vestido_maga as vm
    bkey = VAR_BUST or "b35"
    suffix = ("_" + VAR_BUST) if VAR_BUST else ""
    tiles_dir = os.path.join(ap.OUT, "_tiles_arquera_semillas" + suffix)
    os.makedirs(tiles_dir, exist_ok=True)
    os.makedirs(SHEET_DIR, exist_ok=True)

    own_scene = body is None or rig is None or obs is None
    if own_scene:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["arquera_%s_f" % NAMES[s]] for s in SLOTS]
    own_wig = wig is None
    if own_wig:
        wig = _wear_hair(body, rig)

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
    for n in ("brazales", "botas"):
        if n in by:
            by[n].hide_render = False
    bracers, boots = by.get("brazales"), by.get("botas")

    s_list = list(semillas_list) if semillas_list is not None else default_sheet_seeds()
    tiles = []
    gear = {False: (bracers, boots)}       # human seeds wear their own plain bracers and straight-cuff boots
    for sd in s_list:
        cfg_c = variant_chest(sd)
        cfg_l = variant_legs(sd)
        pg.reset_pose(rig)
        cl.set_keys([body], {})
        is_h = cfg_c["style"] == "humana"
        if is_h not in gear:
            ha = arms(C, body, rig, skin, keys, cfg_c)
            finalize_piece("arms", ha, rig, skin, C, body, cfg=cfg_l, sit=False)
            hf = feet(C, body, rig, skin, keys, cfg_l)
            finalize_piece("feet", hf, rig, skin, C, body, cfg=cfg_l, sit=False)
            gear[is_h] = (ha, hf)
        for k_h, pair in gear.items():
            for o in pair:
                if o is not None:
                    o.hide_render = k_h != is_h
        bracers_sd, boots_sd = gear[is_h]
        ch = chest(C, body, rig, skin, keys, cfg_c)
        finalize_piece("chest", ch, rig, skin, C, body, cfg=cfg_c, sit=False)
        lg = legs(C, body, rig, skin, keys, cfg_l)
        finalize_piece("legs", lg, rig, skin, C, body, cfg=cfg_l, sit=False)
        objs = [o for o in (bracers_sd, boots_sd, ch, lg) if o is not None]
        cl.set_keys([body] + objs, BODY[bkey])
        gu.poses()["abajo"](rig, 1.0)
        for o in wig.meshes:
            o.hide_render = False
        f_path = os.path.join(tiles_dir, "s%d_f.png" % sd)
        q_path = os.path.join(tiles_dir, "s%d_34.png" % sd)
        lbl_f = "s%d%s: %s %s %s cap:%s" % (sd, " humana" if is_h else "", cfg_c["top"], cfg_c["neck"], cfg_c["sleeves"], cfg_c["capelet"])
        lbl_q = "%s | %s (%d/%d)" % (cfg_l["skirt"], cfg_l["gear"], cfg_c["seed"], cfg_l["seed"])
        ap.tile(rig, 0, lbl_f, f_path, 0.56 * H, 1.22 * H)
        ap.tile(rig, 30, lbl_q, q_path, 0.56 * H, 1.22 * H)
        tiles.append((f_path, lbl_f, q_path, lbl_q))
        for o in (ch, lg):
            me = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.meshes.remove(me)
        sys.stdout.flush()

    for k_h, pair in gear.items():
        if k_h:
            for o in pair:
                me = o.data
                bpy.data.objects.remove(o, do_unlink=True)
                bpy.data.meshes.remove(me)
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
    all_h = all(_split(sd)[1] == "humana" for sd in s_list)
    out_path = os.path.join(SHEET_DIR, "arquera_%ssemillas%s.png" % ("humana_" if all_h else "", suffix))
    pg.stitch(rows, out_path)
    print("semillas ->", out_path)
    return out_path


def shots(body, rig, obs, which=None, px=600, semillas=None):
    """Renders individual QA tiles, stitches docs/galeria/personajes/arquera_comun/arquera_comun.png & variant sheets."""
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
    wig = _wear_hair(body, rig)
    by = {o.name.split("_")[1]: o for o in obs}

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
        for slot_k in ("piernas", "pecho", "vestido"):
            if slot_k in by and by[slot_k].data.shape_keys and "Sentada" in by[slot_k].data.shape_keys.key_blocks:
                by[slot_k].data.shape_keys.key_blocks["Sentada"].value = float(pose == "sentada")
        path = os.path.join(TILES, name + ".png")
        ap.tile(rig, rz, label, path, pivot * H, ortho * H)
        return path

    # Base sheet tiles (front, three-quarter, back, sitting, running, bust 100) + detail & pose QA tiles
    p_front = shot("frente", "abajo", 0, label="frente")
    p_34 = shot("34", "abajo", 30, label="tres cuartos")
    p_back = shot("espalda", "abajo", 180, label="espalda")
    shot("perfil", "abajo", 90)
    shot("34izq", "abajo", -35)
    shot("34atras", "abajo", 145)
    shot("c_collar", "abajo", -15, 0.80, 0.34)
    shot("c_capa", "abajo", -135, 0.74, 0.44)
    shot("c_tunic", "abajo", 12, 0.53, 0.38)
    shot("c_brazal", "abajo", 72, 0.56, 0.38)
    shot("c_bolsa", "abajo", -65, 0.52, 0.36)
    shot("c_botas", "abajo", 30, 0.16, 0.40)

    p_sit = shot("p_sentada", "sentada", 35, 0.46, 1.05, label="sentada")
    p_run = shot("p_correr", "correr", -45, 0.56, 1.25, label="corriendo")
    shot("p_guardia", "guardia", 30, 0.56, 1.22)
    shot("p_arriba", "arriba", 20, 0.60, 1.32)
    shot("p_sentadafrente", "sentada", 0, 0.46, 1.05)

    p_b100 = shot("busto_b100_full", "abajo", 25, 0.56, 1.22, keys="b100", label="busto 100")
    for b in ("b0", "b35", "b70", "b100"):
        shot("busto_%s_f" % b, "abajo", 0, 0.735, 0.46, keys=b)
        shot("busto_%s_q" % b, "abajo", 35, 0.735, 0.46, keys=b)
        shot("busto_%s_p" % b, "abajo", 90, 0.735, 0.46, keys=b)
    shot("cuerpo_pesada", "abajo", 30, keys="pesada")
    shot("cuerpo_cadera", "abajo", 30, keys="cadera")
    shot("cuerpo_delgada", "abajo", 30, keys="delgada")

    for n in by:
        pv, oz = dict(pecho=(0.70, 0.52), brazales=(0.56, 0.40), piernas=(0.40, 0.62), botas=(0.16, 0.38), vestido=(0.55, 0.85))[n]
        for tag, rz in (("f", 20), ("e", 160)):
            shot("r_%s_%s" % (n, tag), "abajo", rz + 50 * (n == "brazales"), pv, oz, only=(n,), bare=True)

    if not which and all(x is not None for x in (p_front, p_34, p_back, p_sit, p_run, p_b100)):
        base_sheet = os.path.join(SHEET_DIR, "arquera_humana.png" if human() else "arquera_comun.png")
        pg.stitch([[p_front, p_34, p_back], [p_sit, p_run, p_b100]], base_sheet)
        print("hoja base ->", base_sheet)

    if not which or "semillas" in which:
        variants_sheet(semillas, px, body=body, rig=rig, obs=obs, wig=wig)

    wig.remove()
    body.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    """Logs skin poke count/depth across all body presets & poses plus 2.6 cm nipple coverage."""
    P = gu.poses()
    print("MEDIDAS: vertices bajo piel; PEZON sin tela")
    nip = np.where((skin.warm < 0.3) & (np.abs(skin.P0[:, 0]) > 0.03) & (np.abs(skin.P0[:, 1]) < 9))[0]
    nip = nip[np.argsort(skin.P0[nip, 1])]
    tips = [next(i for i in nip if skin.P0[i, 0] * s > 0) for s in (1, -1)]
    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "guardia", "correr", "arriba", "sentada"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join(
                "%s %d/%.1f" % ((o.name.split("_")[1],) + cl.inside(body, skin, o)) for o in obs
            )
            ch = next((o for o in obs if "pecho" in o.name), None)
            if ch:
                dg = bpy.context.evaluated_depsgraph_get()
                eb = body.evaluated_get(dg)
                mb = eb.to_mesh()
                B = np.array([v.co for v in mb.vertices])
                eb.to_mesh_clear()
                ec = ch.evaluated_get(dg)
                mc = ec.to_mesh()
                bvh = BVHTree.FromPolygons([tuple(v.co) for v in mc.vertices], [tuple(p.vertices) for p in mc.polygons])
                ec.to_mesh_clear()
                N = bf.vnormals(B, skin.T)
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


# ------------------------------------------------------------------ 2K Unity texture & FBX export

def export_maps():
    """Exports grey 2K maps for Unity tinting of linen and wool (reusing identical scan maps already
    in Juego/Assets/Resources/Armaduras/texturas), and coloured 2K maps for ribete, cord, leather and hoja."""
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

    # Grey maps for linen & wool (reuse shared scans if already present)
    if has(SHARED[LINEN]):
        used_map[LINEN] = used_map[LINEN2] = SHARED[LINEN]
    else:
        g_lin = pp.unity_maps(PLAIN[LINEN] + "_gris", cloth_cfg)
        put(g_lin, PLAIN[LINEN])
        put(g_lin, PLAIN[LINEN2])
        used_map[LINEN], used_map[LINEN2] = PLAIN[LINEN], PLAIN[LINEN2]

    if has(SHARED[WOOL]):
        used_map[WOOL] = SHARED[WOOL]
    else:
        grey_wool = pp.pbr_mat(PLAIN[WOOL] + "_gris", wool_cfg, sheen=CLOTH_SHEEN)
        adornos.wrinkle(grey_wool)
        put(gr.maps_of(grey_wool), PLAIN[WOOL])
        used_map[WOOL] = PLAIN[WOOL]

    # Coloured 2K maps for embroidered ribete, cord, leather, darker leather, and green-patinated brass leaf
    for slot_i in (RIBETE, CORD, LEA, LEA2, HOJA):
        put(gr.maps_of(M[slot_i]), PLAIN[slot_i])
        used_map[slot_i] = PLAIN[slot_i]

    for i, m in enumerate(M):
        tag = "shared:%s" % used_map[i] if used_map[i] != PLAIN[i] else "own:%s" % used_map[i]
        print("MAPA %s (%s): rep %s normal %s" % (
            PLAIN[i], tag,
            [round(n.inputs["Scale"].default_value[0], 2) for n in m.node_tree.nodes if n.type == "MAPPING"],
            [round(n.inputs["Strength"].default_value, 2) for n in m.node_tree.nodes if n.type == "NORMAL_MAP"],
        ))


def _export_one(src_blend, src_name, name):
    """Opens src_blend, keeps object src_name alone as `name` with plain material names, writes its FBX and copies it to GAME."""
    import gotica_casco as gc
    bpy.ops.wm.open_mainfile(filepath=src_blend)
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
    fbx = os.path.join(ap.OUT, name + ".fbx")
    gc.export(rig, [ob], fbx)
    ap.verify(fbx, [name])
    o2 = bpy.data.objects[name]
    o2.data.calc_loop_triangles()
    assert len(o2.data.loop_triangles) == tris, (name, len(o2.data.loop_triangles), tris)
    assert (len(o2.data.shape_keys.key_blocks) - 1 if o2.data.shape_keys else 0) == nkeys, name
    shutil.copyfile(fbx, os.path.join(GAME, name + ".fbx"))


def export(built=None, seed=0):
    """Exports arquera_pecho_s<k>_f.fbx and arquera_piernas_s<k>_f.fbx (k = SHEET_SEEDS.index(seed)),
    and only at k == 0 also arquera_brazales_f.fbx, arquera_botas_f.fbx, and 2K texture maps."""
    import gotica_casco as gc
    if isinstance(built, int):
        seed, built = built, None
    assert seed in SHEET_SEEDS + HUMAN_SHEET_SEEDS, "export requiere seed en %s (recibido %d)" % (SHEET_SEEDS + HUMAN_SHEET_SEEDS, seed)
    is_h = seed in HUMAN_SHEET_SEEDS
    k = len(SHEET_SEEDS) + HUMAN_SHEET_SEEDS.index(seed) if is_h else SHEET_SEEDS.index(seed)
    first_h = is_h and k == len(SHEET_SEEDS)
    slots = SLOTS if (k == 0 or first_h) else ("chest", "legs")
    os.makedirs(ap.OUT, exist_ok=True)
    os.makedirs(GAME, exist_ok=True)

    tmp = None
    if built is None and k == 0 and os.path.exists(KIT):
        src_blend = KIT
    else:
        if built is None:
            _build_all(seed)
        tmp = os.path.join(ap.OUT, "_tmp_export_arquera_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp

    try:
        for s in slots:
            src_name = "arquera_%s_f" % NAMES[s]
            name = ("arquera_%s_s%d_f" % (NAMES[s], k) if s in ("chest", "legs")
                    else "arquera_%s_h_f" % NAMES[s] if is_h else src_name)
            _export_one(src_blend, src_name, name)
    finally:
        if tmp and os.path.exists(tmp):
            os.remove(tmp)

    if k == 0:
        pg.open_sex("f")
        export_maps()


# ------------------------------------------------------------------ dress (one piece: short-less tunic + its own skirt)

DRESS_SEEDS = (0, 58, 70, 16, 100, 170)       # the tunic looks s0, s2, s4, s7 (elven) and s8, s9 (human): Unity ArcherDressLooks


def _look_of(seed):
    return len(SHEET_SEEDS) + HUMAN_SHEET_SEEDS.index(seed) if seed in HUMAN_SHEET_SEEDS else SHEET_SEEDS.index(seed)


def merge_slots_by_name(ob):
    """After a join: one material slot per plain name (arquera_lino and arquera_lino.001 are the same cloth)."""
    me = ob.data
    first, remap = {}, {}
    for i, m in enumerate(me.materials):
        n = _plain_mat_name(m.name) if m else ""
        remap[i] = first.setdefault(n, i)
    idx = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("material_index", idx)
    idx = np.array([remap[int(i)] for i in idx])
    me.polygons.foreach_set("material_index", idx)
    me.update()
    drop_unused_materials(ob)


def build_dress(seed):
    """arquera_vestido_f: the tunic look of `seed` cut as a dress (cfg cut "dress") joined with that seed's legs (shorts, skirt,
    pouch) into one object; both are finalized first (Sentada on the skirt), so the join keeps their keys by name."""
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = [n for n in names
            if (n.startswith("Bust_") and not n.startswith(cj.NO_KEYS)) or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")]
    cfg_l = variant_legs(seed)
    cfg_c = dict(variant_chest(seed), cut="dress", skirt=cfg_l["skirt"])
    assert cfg_c["top"] == "tunic", (seed, cfg_c)
    top = chest(C, body, rig, skin, keys, cfg_c)
    finalize_piece("chest", top, rig, skin, C, body, cfg=cfg_c, sit=True)
    low = legs(C, body, rig, skin, keys, cfg_l)
    finalize_piece("legs", low, rig, skin, C, body, cfg=cfg_l, sit=True)
    dress_yoke_flush(C, top, low)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    top.select_set(True)
    low.select_set(True)
    bpy.context.view_layer.objects.active = top
    with bpy.context.temp_override(active_object=top, selected_editable_objects=[top, low], selected_objects=[top, low]):
        assert bpy.ops.object.join() == {"FINISHED"}
    ob = bpy.context.view_layer.objects.active
    ob.name = ob.data.name = "arquera_vestido_f"
    merge_slots_by_name(ob)
    dress_seam_normals(ob)
    ob["semilla"] = cfg_c["seed"]
    ob.data.calc_loop_triangles()
    print("VESTIDO semilla %d: %d triangulos, claves %s" % (seed, len(ob.data.loop_triangles),
          [k.name for k in ob.data.shape_keys.key_blocks] if ob.data.shape_keys else []))
    return body, rig, skin, C, ob


def dress_yoke_flush(C, top, low):
    """Eases the bodice (and its trims) out over DRESS_YOKE_RAMP to the built skirt's top edge, so they meet flush: the hang map
    stands off the waist's hollows, so the skirt's real radius is measured. Every shape key moves by the basis's offset."""
    ax = np.array((0.0, -C.M["hipf"]))
    ts = np.linspace(-math.pi, math.pi, 360, endpoint=False)
    reach = 0.5

    def radii(ob, z):
        mw = ob.matrix_world
        bvh = BVHTree.FromPolygons([mw @ v.co for v in ob.data.vertices], [tuple(p.vertices) for p in ob.data.polygons])
        out = np.full(len(ts), np.nan)
        for j, t in enumerate(ts):
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((ax[0], ax[1], z)) + d * reach, -d, reach)
            if hit[0] is not None:
                out[j] = reach - hit[3]
        return out

    r_skirt = radii(low, SKIRT_TOP - 0.0015)
    zs = SKIRT_TOP + np.arange(-0.0005, DRESS_YOKE_RAMP[0] + 0.0015, 0.001)
    D = np.array([np.nan_to_num(sst(SKIRT_TOP + DRESS_YOKE_RAMP[0], SKIRT_TOP + DRESS_YOKE_RAMP[1], z)
                                * np.maximum(r_skirt + 0.0002 - radii(top, z), 0.0)) for z in zs])
    me = top.data
    mw = np.array(top.matrix_world)
    P = np.array([v.co for v in me.vertices]) @ mw[:3, :3].T + mw[:3, 3]
    t = np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1]))
    inside = (P[:, 2] >= zs[0]) & (P[:, 2] <= zs[-1])
    fz = np.clip((P[:, 2] - zs[0]) / 0.001, 0, len(zs) - 1.001)
    ft = (t + math.pi) / (2.0 * math.pi) * len(ts)
    i0, j0 = fz.astype(int), np.floor(ft).astype(int) % len(ts)
    j1, a, b = (j0 + 1) % len(ts), fz - fz.astype(int), ft - np.floor(ft)
    off = ((1 - a) * ((1 - b) * D[i0, j0] + b * D[i0, j1]) + a * ((1 - b) * D[i0 + 1, j0] + b * D[i0 + 1, j1])) * inside
    dv = np.stack([np.sin(t) * off, -np.cos(t) * off, np.zeros(len(t))], 1) @ np.linalg.inv(mw[:3, :3]).T
    blocks = me.shape_keys.key_blocks if me.shape_keys else []
    for kb in blocks:
        co = np.zeros(len(me.vertices) * 3)
        kb.data.foreach_get("co", co)
        kb.data.foreach_set("co", (co.reshape(-1, 3) + dv).ravel())
    co = np.zeros(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    me.vertices.foreach_set("co", (co.reshape(-1, 3) + dv).ravel())
    me.update()
    print("cinturilla: %d vertices, hasta %.1f mm hacia afuera" % (int((off > 0).sum()), 1000 * off.max()))


def dress_seam_normals(ob):
    """The bodice tucks in and the skirt flares out at SKIRT_TOP, so the light drew a line there (author, 2026-12-08): within
    DRESS_SEAM_BAND of it every cloth corner's normal leans to the horizontal (its own xy kept), shading one smooth band."""
    me = ob.data
    cloth = {i for i, m in enumerate(me.materials) if m and _plain_mat_name(m.name) in {PLAIN[k] for k in (LINEN, LINEN2, WOOL, RIBETE, CORD)}}
    N = np.array([c.vector for c in me.corner_normals])
    lv = np.zeros(len(me.loops), int)
    me.loops.foreach_get("vertex_index", lv)
    pm = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("material_index", pm)
    ls = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("loop_start", ls)
    lt = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("loop_total", lt)
    on = np.repeat(np.isin(pm, list(cloth)), lt)
    z = (np.array([v.co for v in me.vertices]) @ np.array(ob.matrix_world)[:3, :3].T + np.array(ob.matrix_world)[:3, 3])[lv, 2]
    xy = N.copy()
    xy[:, 2] = 0.0
    lxy = np.linalg.norm(xy, axis=1)
    w = sst(DRESS_SEAM_BAND, 0.0, np.abs(z - SKIRT_TOP)) * on * (lxy > DRESS_SEAM_MIN_XY)
    M = (1.0 - w)[:, None] * N + w[:, None] * xy / np.maximum(lxy, 1e-9)[:, None]
    M /= np.linalg.norm(M, axis=1)[:, None]
    me.normals_split_custom_set([tuple(x) for x in M])
    print("costura: %d esquinas de tela con la luz pareja" % int((w > 0).sum()))


def dress_sheet(body, rig, ob, seed):
    """QA sheet of one dress: front, three-quarter, back, profile, walking, sitting, running, bust 100 (and its close-up)."""
    tiles = ("frente", "34", "espalda", "perfil", "p_paso", "p_sentada", "p_correr", "busto_b100_full", "c_tunic")
    for t in tiles:
        p = os.path.join(TILES, t + ".png")
        if os.path.exists(p):
            os.remove(p)
    shots(body, rig, [ob], which=[t for t in tiles if t != "p_paso"], px=600)
    walk = _walk_tile(body, rig, ob)
    paths = [os.path.join(TILES, t + ".png") for t in tiles]
    paths[4] = walk
    out = os.path.join(SHEET_DIR, "vestido_s%d.png" % _look_of(seed))
    pg.stitch([paths[0:3], paths[3:6], paths[6:9]], out)
    print("hoja vestido ->", out)


def _walk_tile(body, rig, ob):
    """Walking tile (the base shots have none)."""
    import vestido_maga as vm
    vm.hide_bra(body)
    pp.review_light()
    wig = _wear_hair(body, rig)
    cl.set_keys([body, ob], BODY["b35"])
    pg.reset_pose(rig)
    gu.poses()["paso"](rig, 1.0)
    path = os.path.join(TILES, "p_paso.png")
    ap.tile(rig, 60, "caminando", path, 0.56 * 1.70, 1.22 * 1.70)
    wig.remove()
    pg.reset_pose(rig)
    return path


def export_dress(seed, ob):
    """arquera_vestido_s<k>_f.fbx (k = the look) into salida/Armaduras and the game."""
    k = _look_of(seed)
    tmp = os.path.join(ap.OUT, "_tmp_export_vestido_s%d.blend" % k)
    bpy.ops.wm.save_as_mainfile(filepath=tmp)
    try:
        _export_one(tmp, ob.name, "arquera_vestido_s%d_f" % k)
    finally:
        os.remove(tmp)


# ------------------------------------------------------------------ driver

def _build_all(seed=0, keys_arg=None, dense=False):
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    names = [k.name for k in body.data.shape_keys.key_blocks[1:]]
    keys = keys_arg if keys_arg is not None else [
        n for n in names
        if (n.startswith("Bust_") and not n.startswith(cj.NO_KEYS)) or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")
    ]
    cfg_c, cfg_l = variant_chest(seed), variant_legs(seed)
    built = {
        "chest": chest(C, body, rig, skin, keys, cfg_c),
        "arms": arms(C, body, rig, skin, keys, cfg_c),
        "legs": legs(C, body, rig, skin, keys, cfg_l),
        "feet": feet(C, body, rig, skin, keys, cfg_l),
    }
    for s, ob in built.items():
        finalize_piece(s, ob, rig, skin, C, body, cfg=cfg_c if s == "chest" else cfg_l, dense=dense, sit=True)
    return built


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

    if "vestido" in args:
        body, rig, skin, C, ob = build_dress(seed)
        if "medir" in args:
            gu.gaps(body, rig, skin, [ob])
        if "nosheet" not in args:
            dress_sheet(body, rig, ob, seed)
        if "export" in args:
            export_dress(seed, ob)
        return

    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["arquera_%s_f" % NAMES[s]] for s in SLOTS]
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
    keys = False if "nokeys" in args else [
        n for n in names
        if (n.startswith("Bust_") and not n.startswith(cj.NO_KEYS)) or n in ("Weight_Heavy", "Weight_Thin", "Hips_Wide")
    ]
    cfg_c, cfg_l = variant_chest(seed), variant_legs(seed)
    print("SEMILLA %d (chest %d/%d %s | legs %d/%d %s)" % (
        seed, cfg_c["seed"], seeds("chest"), cfg_c, cfg_l["seed"], seeds("legs"), cfg_l
    ))
    print("claves:", keys)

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
    print("JUEGO arquera_comun: %d triangulos" % tot)
    sys.stdout.flush()

    if len(only) == len(SLOTS) and seed == 0:
        os.makedirs(ap.OUT, exist_ok=True)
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
