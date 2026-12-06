"""The woman's Uncommon elven archer cloth set (BASE, seed 0) and independent piece seed variants,
reusing arquera_comun's machinery and base materials (finer linen, semi-transparent green gauze,
wide cream embroidered vine trim on every edge, cloth cords and tassels, green-patinated brass
leaf clasps, leather only on bracers and boots):

- pecho (`arquera_poco_pecho_f`): six fan-service/functional tops (`top`: `halter` high collar with
  front teardrop & open-back teardrop | `wrap` crossed V with waist side windows | `off_crop`
  off-shoulder underbust leaf crop | `laced` side-laced short leaf tunic with diamond neckline |
  `knot_crop` underbust wrapped crop with hanging knot tails | `body` high-cut body-tunic open at
  the hips), two sleeves (`sleeves`: `gauze` detached semi-transparent sleeves tied to the bracer |
  `none`), three capes (`cape`: `one_shoulder` asymmetric shoulder cape with fallen hood & leaf clasp
  | `veil` long semi-transparent gauze cape with leaf hem | `none`), optional leaf shoulder gorget
  (`gorget`: True/False, `laced` only), and neck scarf (`scarf`: `none` | `long` | `mask` over nose
  and mouth for «Encapuchada»).
- brazales (`arquera_poco_brazales_f`): leather archer's bracers with leaf-pointed cuffs, tooled
  leaf emblem, green-brass leaf clasp, and crossed cream lacing.
- piernas (`arquera_poco_piernas_f`): close dark linen shorts (always over the crotch/briefs), four
  skirts (`skirt`: `two_layer` short leaf mini over a long back leaf tail | `panels` five alternating
  leaf panels | `strips` loose semi-transparent gauze strips | `mini` overlapping leaf mini), soft
  cloth hip sash with knot & hanging tails (`sash`: True/False, NO leather belt), hanging cord
  tassels (`tassels`: True/False), and optional long front tabard (`tabard`: True/False over mini/panels).
- botas (`arquera_poco_botas_f`): leather knee boots with front cross-lacing and an embroidered
  leaf-pointed cuff.

Seeds >= 100 are RESERVED for a human-style version made by another session and raise
NotImplementedError('human style: see arquera_comun.HUMAN_SEED0').

Run lines:
    blender --background --factory-startup --python arquera_poco.py -- [seed=N] [nosheet] [medir] [foto=...] [px=600] [semillas=0,13,...] [bustosem=b100]
    blender --background --factory-startup --python arquera_poco.py -- seed=N nosheet export   (for N in 13 26 39 52 65 78 91 0; run 0 last)
    blender --background --factory-startup --python arquera_poco.py -- mapas                   (export 2K grey maps + gauze + sash maps only)
    blender --background --factory-startup --python arquera_poco.py -- solohoja [foto=...] [bustosem=b100] [px=600] | solomedir
    blender --background --factory-startup --python arquera_poco.py -- [nokeys] [denso] [chest] [arms] [legs] [feet]

Out: salida/Armaduras/arquera_poco_f.blend, tiles in salida/Armaduras/_tiles_arquera_poco/,
sheets in docs/galeria/personajes/arquera_poco/ (`arquera_poco.png`, `arquera_poco_semillas.png`,
`arquera_poco_semillas_b100.png`), FBXs and 2K textures in Juego/Assets/Resources/Armaduras/.
"""
import itertools
import math
import os
import random
import shutil
import sys
import types

HERE = os.path.dirname(os.path.abspath(__file__))
GALLERY = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes")
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_arquera_poco")
SHEET_DIR = os.path.join(GALLERY, "arquera_poco")

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

sys.path.insert(0, HERE)
import adornos  # noqa: E402
import arquera_comun as ac  # noqa: E402
import comun  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst, unit = cl.Deco, cl.lerp, bf.smoothstep, cl.unit

RARITY, SETNAME = "PocoComun", "de Arquera Poco Comun"
KIT = os.path.join(ap.OUT, "arquera_poco_f.blend")
GAME = os.environ.get("GAME_OUT") or os.path.normpath(
    os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras")
)
NAMES = ac.NAMES
SLOTS = ac.SLOTS
HUMAN_SEED0 = ac.HUMAN_SEED0

# Material slot indices: 0..7 align with arquera_comun so shared helpers (hang, clasps, etc.) match
LINEN, LINEN2, CAPE, RIBETE, CORD, LEA, LEA2, HOJA, CAPE2, SHORTS, GAUZE, SASH = range(12)
TRIS = dict(chest=11400, arms=5400, legs=9200, feet=4800)

# ------------------------------------------------------------------ named geometry measures (metres / radians)

BODY = ac.BODY
BUST_DY_MAX = ac.BUST_DY_MAX

# Bodice & six chest tops
BODICE_EASE = 0.0064                           # finer linen ease over skin
BODICE_BOT = 0.942                             # waist bottom tucked cleanly under sash / skirt top
HALTER_BAND_LOW = -0.008                       # halter neck collar lower edge relative to Neck bone
HALTER_BAND_HI = 0.026                         # halter neck collar upper edge relative to Neck bone
HALTER_W_CHEST = 0.146                         # outer cup coverage width at nipple height
HALTER_W_NECK = 0.056                          # strap width entering halter collar
KEYHOLE_Z = (1.258, 1.364)                     # chest teardrop keyhole bottom & top
KEYHOLE_HALF_W = 0.025                         # chest teardrop half-width at widest
KEYHOLE_GROW_W = 0.007                         # extra keyhole half-width across bust 100
KEYHOLE_LIP_DROP = 0.0016                      # inner keyhole trim lip drop (keeps skin clear at bust 100)
KEYHOLE_LIP_CJ_Z = 0.0026                      # default cj.edging inner lip depth replaced on keyholes
KEYHOLE_SKIN_CLEAR = 0.0038                    # minimum trim clearance over bust skin across shape keys
KEYHOLE_BRIDGE_PAD = 0.015                     # vertical margin around keyhole kept 100% on bust bridge
KEYHOLE_BRIDGE_FADE = 0.042                    # outer fade margin around keyhole bridge window
KEYHOLE_TRIM_Z = (1.18, 1.39)                  # Z span isolating chest keyhole/diamond cutout loops
KEYHOLE_TRIM_MAX_X = 0.065                     # |X| bound isolating chest keyhole/diamond loops
KEYHOLE_TRIM_MAX_Y = 0.02                      # Y bound isolating front chest cutout loops
EDGE_OUTER_LIFT = 0.0002                       # lift of outer trim rim seated on bodice surface
EDGE_CHEST_Z = 1.12                            # lower Z bound for trim-vs-skin chest check
EDGE_SKIN_REACH = 0.025                        # BVH search radius for trim-vs-skin chest clearance
CHEST_BRIDGE_OUT_MARGIN = 0.022                # minimum lateral width outside keyhole rim on bust bridge
CHEST_BRIDGE_Y_SPAN = 0.02                     # front-vs-back fade half-span on bust bridge
RAY_FRONT_Y = -0.50                            # front raycast start Y for chest surfaces
RAY_FRONT_LEN = 0.80                           # front raycast length for chest surfaces
BACK_TEARDROP_Z = (1.035, 1.360)               # open back teardrop from waist to nape
BACK_TEARDROP_W = 0.056                        # open back teardrop max half-width

WRAP_Z = (1.212, 1.402)                        # crossed wrap V bottom & shoulder top
WRAP_W = 0.048                                 # crossed wrap V half-width at shoulder top
WRAP_GROW_W = 0.010                            # extra V half-width at bust 100
WRAP_TIP_R = 0.008                             # rounded V apex radius
WRAP_WIN_ANG = 1.16                            # waist window center angle from front (+- rad)
WRAP_WIN_Z = 1.068                             # waist window center height
WRAP_WIN_HALF = (0.40, 0.044)                  # waist window (half-angle rad, half-height m)
WRAP_BAND_W = 0.014                            # width of diagonal wrap cross bands

OFF_TOP_Z = (1.294, 1.270)                     # off_crop upper edge (front over bust, back)
OFF_TOP_DIP = 0.006                            # subtle sweetheart dip at center front

DIAMOND_Z = (1.242, 1.374)                     # laced tunic chest diamond neckline bottom & top
DIAMOND_W = 0.030                              # diamond max half-width at center height
DIAMOND_GROW_W = 0.006                         # extra diamond half-width at bust 100
SIDE_LACE_ANG = 1.50                           # side lacing center angle from front (+- rad)
SIDE_LACE_Z = (1.005, 1.145)                   # side lacing bottom & top height
SIDE_LACE_W = 0.014                            # side lacing half-width across flank
SIDE_LACE_CROSS = 4                            # X-crossings on each tunic flank
SIDE_LACE_R = 0.0019                           # side lacing cord radius

KNOT_CROP_SCOOP_Z = 1.312                      # knot_crop front scoop bottom height
KNOT_CROP_BOT_H = 0.785                        # underbust crop height (normalized bust height)
KNOT_CROP_DIP_H = 0.028                        # slight center front dip into knot
KNOT_TAIL_LEN = (0.092, 0.076)                 # hanging knot tail lengths (left, right)
KNOT_TAIL_W = 0.018                            # hanging knot tail width

BODY_SCOOP_Z = 1.312                           # body-tunic front scoop height
BODY_ARCH_LOW_Z = 0.902                        # body-tunic front/back center bottom (over shorts)
BODY_ARCH_HIP_Z = 1.055                        # body-tunic high hip arch apex over outer hip

TRIM_W = 0.0110                                # wide cream embroidered vine contrast trim width
TRIM_T = 0.0020                                # trim proud thickness over bodice
KEYHOLE_TRIM_W = 0.0085                        # wide trim around chest keyholes & waist windows
ZFADE_CHEST = (1.16, 1.40)                     # vertical blend range for keyhole/diamond bridging

# Gauze sleeves (detached, tied to bracers)
SLEEVE_DETACHED_T = 0.44                       # UpperArm->LowerArm fraction where detached sleeve begins
SLEEVE_END_S = 0.34                            # Elbow->Hand fraction (tucks inside bracer s0=0.24)
SLEEVE_N = 28                                  # circumferential samples around arm
SLEEVE_ROWS = 22                               # longitudinal rings along sleeve
SLEEVE_EASE_TOP = 0.0032                       # ease under top cream band
SLEEVE_BILLOW = 0.0115                         # gentle gauze puff around elbow & forearm
SLEEVE_BAND_LEN = 0.022                        # embroidered cream band length at top opening
SLEEVE_BAND_LIFT = 0.0020                      # raised ridge on top band
SLEEVE_TIE_S = 0.21                            # Elbow->Hand fraction where cord ties sleeve to bracer
SLEEVE_TIE_R = 0.0022                          # wrist tie cord radius

# Capes (one_shoulder + fallen hood, and veil)
CAPE_AXIS = ac.CAPE_AXIS
CAPE_TOP_Z = 1.438                             # shoulder cape collar seam height
CAPE_DROP = (0.175, 0.275, 0.295)              # one_shoulder cape drop (front, right shoulder -X, back)
CAPE_POINTS = 6                                # leaf teeth along one_shoulder cape edge
CAPE_POINT_D = 0.044                           # leaf point depth on one_shoulder cape
CAPE_EASE = 0.0105                             # clearance over dressed shoulder & bodice
CAPE_SPAN_1SH = (-2.55, -0.14)                 # one_shoulder span around -X right shoulder (leaves center keyhole open)
CAPE_SPAN_1SH_BOT = (-2.68, -0.62)             # hem spread (diagonal cut clear of center cleavage)
CAPE_NU, CAPE_NV = 37, 16                      # one_shoulder grid resolution
CAPE_STRAP_Z = 1.395                           # diagonal collarbone strap height (above keyhole)
CAPE_STRAP_TARGET_X = 0.052                    # left collarbone anchor X for throat strap
CAPE_STRAP_TARGET_DZ = 0.014                   # vertical lift at left collarbone strap anchor
CAPE_STRAP_END_LIFT = 0.0030                   # end lift over bodice at left collarbone strap
CAPE_STRAP_LIFT = 0.0040                       # mid-arc throat strap clearance over chest
CAPE_STRAP_R = 0.0026                          # throat strap cord radius

VEIL_TOP_Z = 1.414                             # long gauze veil cape top at nape/collar
VEIL_TOP_Z_FRONT = 1.394                       # veil front corner height on shoulders
VEIL_BOT_Z = 0.435                             # long gauze veil calf-length valley Z
VEIL_POINT_D = 0.056                           # leaf point depth at veil bottom hem
VEIL_POINTS = 6                                # leaf points across veil bottom hem
VEIL_SPAN_TOP = (0.98, 2.0 * math.pi - 0.98)   # angular span at shoulders behind neck
VEIL_SPAN_BOT = (1.92, 2.0 * math.pi - 1.92)   # angular span behind legs (clears hanging arms)
VEIL_HALF_W_UPPER = 0.215                      # veil half-width behind upper arms & waist
VEIL_HALF_W_BOT = 0.265                        # veil half-width at calf hem
VEIL_BACK_Y = 0.095                            # minimum back Y offset behind upper back/arms
VEIL_BACK_Y_FLARE = 0.045                      # extra back Y sweep toward hem
VEIL_EASE_TOP = 0.0090                         # veil clearance at shoulder/collar attachment
VEIL_EASE_BODY = 0.0220                        # veil clearance behind back, waist, and bum
VEIL_FLARE = 0.048                             # flowing veil radial flare toward mid-calf
VEIL_FOLD_AMP = 0.0060                         # soft vertical gauze fold amplitude
VEIL_TRIM_W = 0.022                            # cream leaf trim width along veil bottom hem
VEIL_TRIM_MAX_FRAC = 0.15                      # max vertical fraction allocated to bottom veil trim
VEIL_SIDE_TRIM_FRAC = 0.036                    # lateral fraction for cream trim along front edges
VEIL_SIDE_FADE_MIN = 0.25                      # minimum point-depth factor near veil outer corners
VEIL_RAY_R = 0.42                              # veil cylindrical hull raycast radius
VEIL_RAY_MONOTONE = 0.0005                     # per-step downward envelope monotonicity tolerance
VEIL_SPAN_RAMP = (0.04, 0.24)                  # v range sweeping round upper shoulder hull
VEIL_WIDTH_RAMP = (0.04, 0.22)                 # v range widening X past upper arms before sweeping back
VEIL_BACK_RAMP = (0.10, 0.22)                  # v range sweeping Y behind torso once clear of ribcage
VEIL_EASE_RAMP = (0.0, 0.25)                   # v range blending shoulder ease to body ease
VEIL_FOLD_RAMP = (0.12, 0.85)                  # v range fading vertical gauze folds in
VEIL_WEIGHT_RAMP = (0.08, 0.40)                # v range transferring weight from UpperChest to Hips
VEIL_FREE_RAMP = (0.10, 1.0)                   # v range ramping libre attribute down the veil
VEIL_NU, VEIL_NV = 37, 28                      # veil grid resolution
VEIL_CLASP_SCALE = 0.85                        # twin leaf clasps at shoulder attachment
VEIL_CLASP_LIFT = 0.0022                       # clasp offset normal to shoulder attachment corner
VEIL_BUM_KEEP_Z = 0.78                         # lower Z bound of torso+bum skin tracked by veil carrier
VEIL_CLEAR = 0.012                             # minimum clearance over back & bum across bust 100 / Hips_Wide
VEIL_SIT_MIN_Z = 0.035                         # minimum veil hem height above floor when sitting
VEIL_SIT_BACK_PUSH = 0.080                     # trailing backward sweep zone near seat floor
VEIL_SIT_BACK_Y = 0.02                         # Y offset behind hip axis identifying back veil in sit_drape
VEIL_SIT_PUSH_Y_SHARE = 0.85                   # backward Y sweep factor for floor-level seated veil
VEIL_SIT_PUSH_Z_SHARE = 0.25                   # residual upward lift factor for floor-level seated veil

# Leaf gorget (laced only)
GORGET_ANGLES = (-1.10, -0.74, -0.38, 0.0, 0.38, 0.74, 1.10)  # 7 overlapping shoulder leaves (front/sides)
GORGET_BACK_ANGLES = (2.15, 2.65, math.pi, 3.63, 4.13)        # 5 overlapping back collar leaves
GORGET_LEAF_LEN = 0.096                        # leaf length down from neck collar
GORGET_LEAF_W = 0.036                          # leaf half-width
GORGET_EASE = 0.0055                           # clearance over bodice & collarbones
GORGET_LAYER_STEP = 0.0022                     # alternating radial offset preventing overlap z-fighting

# Neck scarf (long & mask)
SCARF_COLLAR_Z = (1.385, 1.438)                # wrapped neck collar height
SCARF_COLLAR_EASE = 0.0052                     # clearance over collar/neck
SCARF_TAIL_LEN = 0.340                         # long front scarf tail length
SCARF_TAIL_W = (0.044, 0.058)                  # long scarf tail width (top, bottom)
MASK_BRIDGE_T = 0.52                           # fraction from nose tip to eye line for mask top bridge
MASK_EYE_CLEAR = 0.022                         # clearance below eyes across cheekbones
MASK_CHIN_WRAP = 0.008                         # drop below chin tip before tucking under chin
MASK_CHIN_TUCK = 0.014                         # maximum inward tuck under chin (avoids throat jump)
MASK_CHEEKBONE_T = 0.72                        # cheek azimuth (rad) before tapering below ears
MASK_TIE_T = 1.30                              # azimuth (rad) where tie band passes below ears
MASK_TIE_Z = (1.446, 1.474)                    # tie band Z around back of head (below ears, above hood)
MASK_EASE = 0.0046                             # snug clearance over nose, lips, chin & cheeks
MASK_BRIDGE_LIFT = 0.0014                      # gentle nose-bridge relief over front face
MASK_CLEAR = 0.0038                            # minimum face-key clearance enforced by carrier
MASK_TRIM_FRAC = 0.14                          # relative row band for mask top/bottom vine trim
MASK_CHIN_NECK_W = 0.36                        # Neck weight share where mask falls under chin
MASK_BACK_NECK_W = 0.22                        # Neck weight share at lower edge of back head tie
MASK_CHIN_NECK_RAMP = (0.72, 1.0)              # vertical fraction ramping Head -> Neck under chin
MASK_CHIN_AZ_RAMP = (0.75, 1.15)               # azimuth fade limiting under-chin Neck ramp to front
MASK_BACK_NECK_RAMP = (0.55, 1.0)              # vertical fraction ramping Head -> Neck at nape tie
MASK_BACK_AZ_RAMP = (2.1, 2.7)                 # azimuth fade applying nape Neck ramp at back
MASK_EAR_X = 0.072                             # |X| threshold excluding ears from head skin
MASK_EAR_Y = -0.015                            # Y threshold excluding ears from head skin
MASK_EAR_Z = (1.476, 1.575)                    # Z span excluding ears from head skin
MASK_BODY_HDNK_MIN = 0.25                      # mean Head+Neck weight keeping body tris in head-only skin
MASK_MIN_WEIGHT = 0.001                        # minimum skin weight required on head-skin vertices
MASK_CANON_EPS = 1e-5                          # seam vertex welding radius for head skin
MASK_MID_X = 0.005                             # midline |X| tolerance for face landmark detection
MASK_LAND_PAD = 0.005                          # vertical pad between mouth/nose/eye landmark zones
MASK_CHIN_FRONT_PAD = 0.015                    # Y tolerance behind mouth locating chin bottom
MASK_DEF_MOUTH_Z = 1.488                       # fallback mouth height when FaceMouth mat is absent
MASK_DEF_MOUTH_Y = -0.095                      # fallback mouth Y when FaceMouth mat is absent
MASK_DEF_EYE_Z = 1.538                         # fallback eye height when EyeWhite mat is absent
MASK_DEF_NOSE_Z = 1.508                        # fallback nose tip height
MASK_DEF_CHIN_Z = 1.455                        # fallback chin bottom height
MASK_RAY_R = 0.25                              # cylindrical raycast radius around face & neck
MASK_SKIN_SEARCH = 0.03                        # BVH nearest search distance during mask clearance pass
MASK_TAIL_LEN = 0.145                          # short tail length hanging at side of neck
MASK_TAIL_W = (0.034, 0.044)                   # short neck tail width (top, bottom)
MASK_TAIL_ANG = 1.18                           # left-side neck azimuth for short mask tail (rad)
MASK_TAIL_DRIFT_X = 0.008                      # gentle outward X sweep down short mask tail
MASK_TAIL_CLEAR = 0.0065                       # clearance of mask tail over neck/bodice
MASK_TAIL_FLARE = 0.005                        # gentle outward flare down the short mask tail
MASK_TAIL_ARCH = 0.0012                        # subtle forward bow mid-tail
MASK_TAIL_POINT_D = 0.006                      # center-tip drop at bottom hem of short tail
MASK_TAIL_NU, MASK_TAIL_NV = 6, 12             # short mask tail grid resolution
MASK_TAIL_FREE_RAMP = (0.15, 1.0)              # v range ramping libre down the short mask tail
MASK_TAIL_WEIGHT_RAMP = (0.10, 0.65)           # v range transferring short tail Neck -> UpperChest
MASK_KNOT_R = 0.012                            # back head tie knot radius
MASK_KNOT_SCALE = (1.25, 0.72, 0.90)           # ellipsoid scaling of back head tie knot
MASK_KNOT_BACK_Y = 0.006                       # backward offset seating knot outside head tie
MASK_NU, MASK_NV = 40, 14                      # face mask grid resolution
FACE_KEY_PREFIXES = (
    "Jaw_", "Chin_", "Face_", "Nose_", "Cheeks_",
    "Mouth_", "Lips_", "Eyes_", "Ears_", "Madura_Cara",
)                                              # body shape keys that deform the head/face

# Legs: dark shorts, 4 skirts, cloth sash + tails, tassels, tabard
SHORTS_TOP = ac.SHORTS_TOP
SHORTS_IN = ac.SHORTS_IN
SHORTS_OUT = ac.SHORTS_OUT
SHORTS_EASE = ac.SHORTS_EASE

SKIRT_TOP = ac.SKIRT_TOP
SKIRT_TWO_BACK_Z = 0.440                       # two_layer back leaf tail center tip Z
SKIRT_TWO_BACK_SIDE_Z = 0.630                  # two_layer back layer side Z
SKIRT_TWO_BACK_DROP = 0.054                    # two_layer back leaf point depth
SKIRT_TWO_BACK_SPAN = (1.05, 2.0 * math.pi - 1.05)  # back layer angular span
SKIRT_TWO_FRONT_Z = 0.845                      # two_layer short front leaf skirt valley Z
SKIRT_TWO_FRONT_DROP = 0.052                   # two_layer front leaf point depth

SKIRT_PANEL_Z = 0.818                          # panels mini valley Z
SKIRT_PANEL_DROP = 0.044                       # panels pointed tip drop
SKIRT_PANEL_SPANS = (
    (-0.34, 0.34),
    (0.40, 1.06),
    (-1.06, -0.40),
    (1.16, 2.48),
    (-2.48, -1.16),
)                                              # 5 alternating leaf panels around waist

SKIRT_STRIP_Z = 0.595                          # strips calf-to-knee tip Z (center)
SKIRT_STRIP_SIDE_LIFT = 0.055                  # outer hip strips slightly shorter
SKIRT_STRIP_HALF = 0.088                       # angular half-width of each gauze strip
SKIRT_STRIP_CENTERS = (-0.58, -0.22, 0.22, 0.58, math.pi - 0.36, math.pi + 0.36)

SKIRT_MINI_Z = ac.SKIRT_MINI_VALLEY
SKIRT_MINI_DROP = ac.SKIRT_MINI_DROP

SASH_Z = 0.962                                 # cloth sash centerline height (covers SKIRT_TOP)
SASH_H = 0.042                                 # cloth sash band height
SASH_EASE = 0.0112                             # clears shorts & skirt top cleanly
SASH_KNOT_T = 1.05                             # left hip knot angle (rad from front)
SASH_TAIL_LENS = (0.230, 0.175)                # hanging sash tail lengths
SASH_TAIL_W = 0.046                            # sash tail width

WAIST_CORD_W = 0.016                           # slim woven cloth waistband when sash is off
WAIST_CORD_T = 0.0045                          # slim waistband thickness

TASSEL_LEN = 0.042                             # hanging tassel cord + brush total length
TASSEL_BRUSH_R = (0.0022, 0.0068)              # tassel brush radius (top, flared tip)

TABARD_TOP_Z = 0.968                           # front tabard anchor height
TABARD_BOT_Z = 0.525                           # front tabard V-point bottom height
TABARD_TIP_DROP = 0.055                        # front tabard V-point depth
TABARD_HALF_ANG = 0.32                         # front tabard angular half-width
TABARD_EASE = (0.0125, 0.0220)                 # clears mini/panels below

# Bracers & Boots
BRACER_S0 = ac.BRACER_S0
BRACER_S1 = ac.BRACER_S1
BRACER_ZIG = ac.BRACER_ZIG
BRACER_EASE = ac.BRACER_EASE
BRACER_CLASP_SCALE = 0.72                      # brass leaf clasp centered on bracer outer leaf

BOOT_Z0 = ac.BOOT_Z0
BOOT_Z1 = ac.BOOT_Z1
BOOT_CUFF_Z0 = ac.BOOT_CUFF_Z0
BOOT_CUFF_Z1 = ac.BOOT_CUFF_Z1
BOOT_CUFF_ZIG = ac.BOOT_CUFF_ZIG
BOOT_CUFF_EASE = ac.BOOT_CUFF_EASE
BOOT_LACE_Z = (0.205, 0.345)                   # front boot cross-lacing vertical span
BOOT_LACE_CROSS = 4                            # X crossings up boot shin
BOOT_LACE_W = 0.016                            # half-spacing of boot lacing eyelets
BOOT_LACE_R = 0.0019                           # boot lacing cord radius
BOOT_STRAP_Z = 0.190                           # single lower ankle strap with buckle

# ------------------------------------------------------------------ palettes & seed tables

def _hex_srgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


# Palettes from herramientas/boceto_arquera_poco.py PALS (0..4):
# 0 base green, 1 teal, 2 moss, 3 warm rust («aire humano»), 4 pale gauze
PALS = (
    dict(
        name="leaf",
        cloth=_hex_srgb("#4f7044"), cloth_d=_hex_srgb("#36522f"),
        cape=_hex_srgb("#5f7a48"), cape_d=_hex_srgb("#425a32"),
        sash=_hex_srgb("#8a6a3a"), gauze=_hex_srgb("#cfe0c2"),
    ),
    dict(
        name="teal",
        cloth=_hex_srgb("#2f5a52"), cloth_d=_hex_srgb("#20403a"),
        cape=_hex_srgb("#3e6658"), cape_d=_hex_srgb("#2a4a40"),
        sash=_hex_srgb("#5a3a5e"), gauze=_hex_srgb("#cde3dc"),
    ),
    dict(
        name="moss",
        cloth=_hex_srgb("#5e7046"), cloth_d=_hex_srgb("#435234"),
        cape=_hex_srgb("#5f7a48"), cape_d=_hex_srgb("#425a32"),
        sash=_hex_srgb("#b0603a"), gauze=_hex_srgb("#cfe0c2"),
    ),
    dict(
        name="rust",
        cloth=_hex_srgb("#8a4a2a"), cloth_d=_hex_srgb("#6a361e"),
        cape=_hex_srgb("#9a6a36"), cape_d=_hex_srgb("#6e4a24"),
        sash=_hex_srgb("#c98a2e"), gauze=_hex_srgb("#ead8b8"),
    ),
    dict(
        name="pale",
        cloth=_hex_srgb("#e6ead8"), cloth_d=_hex_srgb("#b8c4a0"),
        cape=_hex_srgb("#cfe0c2"), cape_d=_hex_srgb("#9fb490"),
        sash=_hex_srgb("#6e8a50"), gauze=_hex_srgb("#e4efd8"),
    ),
)

SHORTS_COL = _hex_srgb("#2c3624")
GAUZE_ALPHA = 0.76
CLOTH_SHEEN = 0.18
GAUZE_SHEEN = 0.25

BASE_CHEST = dict(top="halter", sleeves="gauze", cape="one_shoulder", gorget=False, scarf="none")
BASE_LEGS = dict(skirt="two_layer", sash=True, tassels=False, tabard=False)
BASE = dict(BASE_CHEST, **BASE_LEGS)
F_BASE_CHEST = ("halter", "gauze", "one_shoulder", False, "none")
F_BASE_LEGS = ("two_layer", True, False, False)

TOPS = ("halter", "wrap", "off_crop", "laced", "knot_crop", "body")
SLEEVES = ("gauze", "none")
CAPES = ("one_shoulder", "veil", "none")
GORGETS = (False, True)
SCARVES = ("none", "long", "mask")

SKIRTS = ("two_layer", "panels", "strips", "mini")
SASHES = (True, False)
TASSELS = (False, True)
TABARDS = (False, True)

# 8 sheet seeds (< 100): first 6 match the 6 sketch looks (base, Encapuchada, Mangas sueltas,
# Cordones, Cazadora del claro, Velo de gasa) plus 2 mixes covering mini & every option.
SHEET_SEEDS = (0, 13, 26, 39, 52, 65, 78, 91)
_SHEET_TARGETS = {
    0: (F_BASE_CHEST, F_BASE_LEGS, 0, "base"),
    13: (("wrap", "none", "one_shoulder", False, "mask"), ("panels", False, False, True), 1, "Encapuchada"),
    26: (("off_crop", "gauze", "none", False, "none"), ("panels", True, False, False), 2, "Mangas sueltas"),
    39: (("laced", "none", "none", True, "none"), ("two_layer", False, False, False), 0, "Cordones"),
    52: (("knot_crop", "none", "none", False, "long"), ("panels", True, True, False), 3, "Cazadora del claro"),
    65: (("body", "gauze", "veil", False, "none"), ("strips", False, False, False), 4, "Velo de gasa"),
    78: (("off_crop", "gauze", "veil", False, "none"), ("mini", True, True, False), 1, "Velo corto"),
    91: (("laced", "gauze", "none", False, "long"), ("mini", False, False, True), 4, "Cordones y gasa"),
}
_SHEET_PALS = {sd: spec[2] for sd, spec in _SHEET_TARGETS.items()}
_ORDER = {}


def _check_seed(seed):
    if seed >= HUMAN_SEED0:
        raise NotImplementedError("human style: see arquera_comun.HUMAN_SEED0")


def _combos_chest():
    """All valid Uncommon chest combos (gorget is laced-only without cape/scarf)."""
    out = []
    for top, slv, cap, gor, scf in itertools.product(TOPS, SLEEVES, CAPES, GORGETS, SCARVES):
        if gor and (top != "laced" or cap != "none" or scf != "none"):
            continue
        out.append((top, slv, cap, gor, scf))
    return out


def _combos_legs():
    """All valid Uncommon legs combos (tabard sits over mini or panels)."""
    out = []
    for sk, sa, ts, tb in itertools.product(SKIRTS, SASHES, TASSELS, TABARDS):
        if tb and sk not in ("mini", "panels"):
            continue
        out.append((sk, sa, ts, tb))
    return out


def _order(combos, base, slot_idx):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and allc[0] == base
        rest = list(allc[1:])
        random.Random(20261206 + slot_idx).shuffle(rest)
        ordered = [base] + rest
        # Place the 7 non-base SHEET_SEEDS targets at their exact modulo indices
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
    """8 seeds covering all 6 sketch looks plus 2 mixes."""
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
    top, slv, cap, gor, scf = o[idx]
    return dict(BASE_CHEST, top=top, sleeves=slv, cape=cap, gorget=gor, scarf=scf,
                pal=palette_for(seed), seed=idx)


def variant_legs(seed=0):
    """Legs variant dict for `seed` (raises NotImplementedError if seed >= 100)."""
    _check_seed(seed)
    o = _order(_combos_legs, F_BASE_LEGS, 1)
    idx = seed % len(o)
    sk, sa, ts, tb = o[idx]
    return dict(BASE_LEGS, skirt=sk, sash=sa, tassels=ts, tabard=tb,
                pal=palette_for(seed), seed=idx)


def variant(seed=0):
    """Combined chest + legs variant dict for `seed`."""
    _check_seed(seed)
    c = variant_chest(seed)
    l = variant_legs(seed)
    return dict(c, **l, pal=palette_for(seed), seed=seed, seed_chest=c["seed"], seed_legs=l["seed"])


# ------------------------------------------------------------------ 2K PBR materials & gauze / sash maps

PLAIN = {
    LINEN: "arquera_poco_lino",
    LINEN2: "arquera_poco_lino2",
    CAPE: "arquera_poco_capa",
    RIBETE: ac.PLAIN[ac.RIBETE],
    CORD: ac.PLAIN[ac.CORD],
    LEA: ac.PLAIN[ac.LEA],
    LEA2: ac.PLAIN[ac.LEA2],
    HOJA: ac.PLAIN[ac.HOJA],
    CAPE2: "arquera_poco_capa2",
    SHORTS: "arquera_poco_short",
    GAUZE: "arquera_poco_gasa",
    SASH: "arquera_poco_faja",
}
_MAT_CFG = [None]
GREY = (0.50, 0.50, 0.50)


def gauze_maps(name, col, alpha=GAUZE_ALPHA):
    """2K semi-transparent cross-woven gauze maps (RGBA base with alpha, ms, nor)."""
    out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (name, k)) for k in ("base", "ms", "nor")}
    if all(os.path.exists(p) for p in out.values()):
        return out
    os.makedirs(pp.MAPS, exist_ok=True)
    n = 2048
    res = pp._res("rough_linen")
    rough, _ = pp._pixels("rough_linen_rough_%s.jpg" % res, False)
    H, W = rough.shape[:2]
    y_i, x_i = np.meshgrid(np.arange(n), np.arange(n), indexing="ij")
    r_tex = rough[y_i % H, x_i % W, 0]
    # Delicate open gauze grid modulation
    warp = 0.5 + 0.5 * np.cos(2.0 * math.pi * x_i / 8.0)
    weft = 0.5 + 0.5 * np.cos(2.0 * math.pi * y_i / 8.0)
    thread = np.maximum(warp, weft)
    A = np.array([comun.srgb_to_linear(c) for c in col], np.float32)
    B = np.clip(0.5 + (r_tex - r_tex.mean()) * 2.2 + 0.08 * (thread - 0.5), 0.1, 0.9)
    ov = np.where(A[None, None, :] < 0.5, 2.0 * A[None, None, :] * B[..., None],
                  1.0 - 2.0 * (1.0 - A[None, None, :]) * (1.0 - B[..., None]))
    lin = np.clip(A[None, None, :] + 0.35 * (ov - A[None, None, :]), 0.0, 1.0)
    srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.maximum(lin, 1e-6) ** (1.0 / 2.4) - 0.055)
    al = np.clip(alpha + 0.10 * (thread - 0.5) + 0.06 * (r_tex - r_tex.mean()), 0.56, 0.92)
    im = bpy.data.images.new(os.path.basename(out["base"]), n, n, alpha=True)
    im.colorspace_settings.name, im.alpha_mode = "sRGB", "CHANNEL_PACKED"
    im.pixels.foreach_set(np.ascontiguousarray(np.dstack([srgb, al]), np.float32).ravel())
    im.filepath_raw, im.file_format = out["base"], "PNG"
    im.save()
    bpy.data.images.remove(im)
    smooth = 1.0 - (0.55 + 0.30 * r_tex)
    pp._save(np.dstack([np.zeros((n, n))] * 3 + [smooth]), (n, n), out["ms"], False)
    nor_src, _ = pp._pixels("rough_linen_nor_gl_%s.jpg" % res, False)
    nor_2k = nor_src[y_i % nor_src.shape[0], x_i % nor_src.shape[1], :3]
    pp._save(np.dstack([nor_2k, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def sash_maps(name, col):
    """2K finely ribbed twill weave maps for cloth sash, scarf, and mask."""
    out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (name, k)) for k in ("base", "ms", "nor")}
    if all(os.path.exists(p) for p in out.values()):
        return out
    os.makedirs(pp.MAPS, exist_ok=True)
    n = 2048
    res = pp._res("rough_linen")
    rough, _ = pp._pixels("rough_linen_rough_%s.jpg" % res, False)
    H, W = rough.shape[:2]
    y_i, x_i = np.meshgrid(np.arange(n), np.arange(n), indexing="ij")
    r_tex = rough[y_i % H, x_i % W, 0]
    twill = 0.5 + 0.5 * np.sin(2.0 * math.pi * (x_i + 2 * y_i) / 10.0)
    A = np.array([comun.srgb_to_linear(c) for c in col], np.float32)
    B = np.clip(0.5 + (r_tex - r_tex.mean()) * 3.0 + 0.10 * (twill - 0.5), 0.08, 0.92)
    ov = np.where(A[None, None, :] < 0.5, 2.0 * A[None, None, :] * B[..., None],
                  1.0 - 2.0 * (1.0 - A[None, None, :]) * (1.0 - B[..., None]))
    lin = np.clip(A[None, None, :] + 0.45 * (ov - A[None, None, :]), 0.0, 1.0)
    srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.maximum(lin, 1e-6) ** (1.0 / 2.4) - 0.055)
    pp._save(np.dstack([srgb, np.ones((n, n))]), (n, n), out["base"], True)
    smooth = 1.0 - (0.62 + 0.30 * r_tex)
    pp._save(np.dstack([np.zeros((n, n))] * 3 + [smooth]), (n, n), out["ms"], False)
    nor_src, _ = pp._pixels("rough_linen_nor_gl_%s.jpg" % res, False)
    nor_2k = nor_src[y_i % nor_src.shape[0], x_i % nor_src.shape[1], :3]
    pp._save(np.dstack([nor_2k, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def _gauze_mat(name, col, rep=2.5):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = pp.pbr_mat(name, dict(
        maps=gauze_maps(name, col), rep=rep, nor=1.1, metal=0.0, emit=0.0, col=col,
    ), sheen=GAUZE_SHEEN)
    nt = m.node_tree
    bsdf = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED")
    base = next(x for x in nt.nodes if x.type == "TEX_IMAGE" and x.image.filepath.endswith("_base.png"))
    if not any(lk.to_socket == bsdf.inputs["Alpha"] for lk in nt.links):
        nt.links.new(base.outputs["Alpha"], bsdf.inputs["Alpha"])
    if hasattr(m, "blend_method"):
        m.blend_method = "BLEND"
    return m


def mats(_set=None):
    """Build the 12 PBR 2K materials for the active Uncommon palette."""
    cfg = _MAT_CFG[0] or {}
    pi = cfg.get("pal", 0)
    pal = PALS[pi % len(PALS)]
    ptag = "" if pi == 0 else "_p%d" % pi

    # Reuse Common's rank-kept materials (ribete, cord, leather, leather2, hoja)
    ac._MAT_CFG[0] = None
    ac_m = ac.mats()

    fine_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=6.5, nor=1.5, mix=0.45, grain=3.2, rough=(0.64, 0.92))
    cape_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=5.8, nor=1.6, mix=0.48, grain=3.5, rough=(0.66, 0.94))

    linen = pp.pbr_mat(PLAIN[LINEN] + ptag, dict(fine_cfg, col=pal["cloth"]), sheen=CLOTH_SHEEN)
    linen2 = pp.pbr_mat(PLAIN[LINEN2] + ptag, dict(fine_cfg, col=pal["cloth_d"]), sheen=CLOTH_SHEEN)
    cape = pp.pbr_mat(PLAIN[CAPE] + ptag, dict(cape_cfg, col=pal["cape"]), sheen=CLOTH_SHEEN)
    cape2 = pp.pbr_mat(PLAIN[CAPE2] + ptag, dict(cape_cfg, col=pal["cape_d"]), sheen=CLOTH_SHEEN)
    shorts = pp.pbr_mat(PLAIN[SHORTS], dict(fine_cfg, col=SHORTS_COL), sheen=CLOTH_SHEEN * 0.7)
    sash = pp.pbr_mat(PLAIN[SASH] + ptag, dict(
        maps=sash_maps(PLAIN[SASH] + ptag, pal["sash"]), rep=5.5, nor=1.4, metal=0.0, emit=0.0, col=pal["sash"],
    ), sheen=CLOTH_SHEEN)
    for m in (linen, linen2, cape, cape2, shorts, sash):
        adornos.wrinkle(m)
    gauze = _gauze_mat(PLAIN[GAUZE] + ptag, pal["gauze"])

    return [
        linen, linen2, cape,
        ac_m[ac.RIBETE], ac_m[ac.CORD], ac_m[ac.LEA], ac_m[ac.LEA2], ac_m[ac.HOJA],
        cape2, shorts, gauze, sash,
    ]


def _plain_mat_name(name):
    """Map runtime variant material name back to its plain FBX name."""
    base = name.split(".", 1)[0]
    for prefix in (
        PLAIN[LINEN2], PLAIN[LINEN],
        PLAIN[CAPE2], PLAIN[CAPE],
        PLAIN[SHORTS], PLAIN[GAUZE], PLAIN[SASH],
        PLAIN[RIBETE], PLAIN[CORD],
        PLAIN[LEA2], PLAIN[LEA], PLAIN[HOJA],
    ):
        if base == prefix or base.startswith(prefix + "_"):
            return prefix
    raise AssertionError("Material desconocido en export: %s" % name)


# ------------------------------------------------------------------ assembly & embroidered vine UVs

def piece(slot, body, rig, skin, layers, decos, keys, cfg=None):
    """Assemble one Poco Común slot object with custom UVs and rarity tags."""
    _MAT_CFG[0] = cfg
    cj.mats = mats
    ob = cj.piece("arquera_poco_%s_f" % NAMES[slot], "poco", body, rig, skin, layers, decos, keys)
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


def add_vine_uv(E, w):
    """Assign continuous 2K embroidered vine UVs (u, v, period) along every loop of a cj.edging Deco."""
    if E is None or not E.v or not E.loops:
        return E
    anchor_uv = {}
    for run in E.loops:
        pts = np.array([(E.G0[E.tri[i]] * E.bary[i][:, None]).sum(0) for i in run])
        arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(np.vstack([pts, pts[:1]]), axis=0), axis=1))])
        tot = max(float(arc[-1]), 1e-4)
        period = float(max(1, round(tot / ac.VINE_U)))
        for idx, anc in enumerate(run):
            anchor_uv[int(anc)] = (float(arc[idx] / tot * period), period)
    uv = []
    for anc, _, ty, nz in E.v:
        u, per = anchor_uv.get(int(anc), (0.0, 1.0))
        v_val = 0.0 if nz < -0.0015 else (0.18 if abs(ty) < 0.0015 else (0.60 if abs(ty) < w * 0.7 else 1.0))
        uv.append((u, v_val, per))
    E.uv = uv
    return E


def _head_skin(body, skin, include_body=True):
    """Build a Skin-compatible namespace covering the face/head (and optionally body), keeping ears out."""
    me = body.data
    me.calc_loop_triangles()
    P0 = skin.P0
    mats_l = me.materials
    face_mats = {
        i for i, m in enumerate(mats_l)
        if m and (m.name.split(".")[0].endswith("Face_00_SKIN") or m.name.split(".")[0].endswith("FaceMouth"))
    }
    body_mat = next((i for i, m in enumerate(mats_l) if m and m.name.split(".")[0].endswith("Body_00_SKIN")), None)
    hd_nk_idx = [i for i, g in enumerate(skin.groups) if g in ("Head", "Neck")]
    hd_nk_w = skin.Wb[:, hd_nk_idx].sum(1) if hd_nk_idx else np.zeros(len(P0))
    has_w = (skin.Wb > MASK_MIN_WEIGHT).any(1)

    raw = []
    for t in me.loop_triangles:
        mi = t.material_index
        vs = list(t.vertices)
        if not has_w[vs].all():
            continue
        if mi in face_mats:
            raw.append(vs)
        elif mi == body_mat and (include_body or hd_nk_w[list(vs)].mean() > MASK_BODY_HDNK_MIN):
            raw.append(vs)
    if not raw:
        return skin
    T_raw = np.array(raw, dtype=int)
    ear = (
        (np.abs(P0[:, 0]) > MASK_EAR_X)
        & (P0[:, 1] > MASK_EAR_Y)
        & (P0[:, 2] > MASK_EAR_Z[0])
        & (P0[:, 2] < MASK_EAR_Z[1])
    )
    T_raw = T_raw[~ear[T_raw].any(1)]
    u_raw = np.unique(T_raw)
    kd = KDTree(len(u_raw))
    for i in u_raw:
        kd.insert(P0[i], int(i))
    kd.balance()
    canon = np.arange(len(P0))
    for i in u_raw:
        canon[i] = min(j for _, j, _ in kd.find_range(P0[i], MASK_CANON_EPS))
    T = canon[T_raw]
    T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
    used = np.unique(T)
    E = set()
    for a, b, c in T:
        E |= {(min(a, b), max(a, b)), (min(b, c), max(b, c)), (min(a, c), max(a, c))}
    return types.SimpleNamespace(
        P0=P0, T=T, used=used, groups=skin.groups, Wb=skin.Wb,
        wleg=skin.wleg, warm=skin.warm, E=np.array(sorted(E), dtype=int).reshape(-1, 2),
    )


class _MaskGhost:
    """Ghost layer over head/face + body skin so assemble() preserves face shape keys for the mask."""
    torso = False

    def __init__(self, head_skin):
        self.skin = head_skin
        u = np.asarray(head_skin.used, int)
        self.cl = types.SimpleNamespace(
            n=len(u), T=np.zeros((0, 3), int), hem_edges=[],
            S=(np.arange(len(u)), u, np.ones(len(u))),
        )
        self.mat, self.wall_mat, self.bidx = [], 0, np.zeros(0, int)
        self.shape(head_skin.P0, None)
        self.base = self.last

    def shape(self, P, NP):
        self.last = (P, NP)
        return P[self.cl.S[1]], np.zeros((0, 3))


def _chest_keys(body, keys, cfg):
    """Ensure face shape keys are included on the chest piece when scarf == 'mask'."""
    if not keys or (cfg or {}).get("scarf") != "mask" or not body.data.shape_keys:
        return keys
    if keys is True:
        return True
    out = list(keys)
    seen = set(out)
    for kb in body.data.shape_keys.key_blocks[1:]:
        n = kb.name
        if n not in seen and not n.startswith(cj.NO_KEYS) and n.startswith(FACE_KEY_PREFIXES):
            out.append(n)
            seen.add(n)
    return out


class PocoEdge(cj.Edge):
    """Edge trim that hugs the underlying curved bust surface and stays clear of skin at Bust 100."""

    def place(self):
        V = super().place()
        G, _ = self.L.last
        bvh_bod = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in self.L.cl.T])
        # Seat outer rim vertices (every 4th vertex starting at index 3) directly onto bodice surface
        for k in range(3, len(V), 4):
            loc, nn, _, _ = bvh_bod.find_nearest(Vector(V[k]))
            if loc is not None:
                V[k] = np.array(loc) + np.array(nn) * EDGE_OUTER_LIFT
        P = getattr(self.L, "shaped_P", None)
        if P is not None:
            skin = self.L.skin
            chest_mask = (skin.warm < 0.5) & (P[:, 2] > EDGE_CHEST_Z)
            T_ch = skin.T[chest_mask[skin.T].all(1)]
            if len(T_ch):
                bvh_sk = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T_ch])
                N_sk = bf.vnormals(P, T_ch)
                for k in range(len(V)):
                    loc, _, fi, _ = bvh_sk.find_nearest(Vector(V[k]), EDGE_SKIN_REACH)
                    if loc is None:
                        continue
                    tri = T_ch[fi]
                    nn = unit((N_sk[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0))
                    d = float((V[k] - np.array(loc)) @ nn)
                    if d < KEYHOLE_SKIN_CLEAR:
                        V[k] += nn * (KEYHOLE_SKIN_CLEAR - d)
        return V


def vine_edging(L, w, keep_fn=None, step=0.005, t=TRIM_T, keyhole_w=None):
    """Build embroidered vine trim (RIBETE) on selected boundary loops of layer L with continuous UVs."""
    E = cj.edging(L, w, RIBETE, step=step, t=t)
    if keep_fn is not None:
        E = ac.filter_edging(E, keep_fn)
    if E is not None:
        E.__class__ = PocoEdge
        if keyhole_w is not None and E.loops:
            scale_w = keyhole_w / max(w, 1e-6)
            for run in E.loops:
                pts = np.array([(E.G0[E.tri[i]] * E.bary[i][:, None]).sum(0) for i in run])
                is_interior_hole = (
                    pts[:, 1].max() < KEYHOLE_TRIM_MAX_Y
                    and pts[:, 2].min() > KEYHOLE_TRIM_Z[0]
                    and pts[:, 2].max() < KEYHOLE_TRIM_Z[1]
                    and np.abs(pts[:, 0]).max() < KEYHOLE_TRIM_MAX_X
                )
                if not is_interior_hole:
                    continue
                ok_anc = set(int(a) for a in run)
                for idx_v, tup in enumerate(E.v):
                    anc, vx, vy, vz = tup
                    if int(anc) in ok_anc:
                        if abs(vz + KEYHOLE_LIP_CJ_Z) < 1e-4:
                            vz = -KEYHOLE_LIP_DROP
                        if abs(vy) > 0.002:
                            vy = vy * scale_w
                        E.v[idx_v] = (anc, vx, vy, vz)
    return add_vine_uv(E, w)


# ------------------------------------------------------------------ chest: 6 tops, gauze sleeves, capes, gorget, scarf

def _teardrop_hw(z, z0, z1, max_w):
    """Half-width of a teardrop cutout spanning [z0, z1] (rounded bottom, pointed top)."""
    hz = 0.5 * (z1 - z0)
    zc = 0.5 * (z0 + z1)
    v = np.clip((z - zc) / hz, -1.0, 1.0)
    ok = (z > z0) & (z < z1)
    w = max_w * np.sqrt(np.maximum(0.0, 1.0 - v * v)) * (0.72 - 0.38 * v)
    return np.where(ok, w, 0.0)


def _diamond_hw(z, z0, z1, max_w):
    """Half-width of a diamond cutout spanning [z0, z1]."""
    hz = 0.5 * (z1 - z0)
    zc = 0.5 * (z0 + z1)
    u = np.abs(z - zc) / hz
    return np.where((z > z0) & (z < z1), max_w * np.maximum(0.0, 1.0 - u), 0.0)


class PocoBodiceLayer(cj.Even):
    """Fitted bodice bridging chest cutouts (halter keyhole, wrap V, laced diamond) cleanly at Bust 0..100."""

    def __init__(self, *args, top="halter", hipf=0.0, closed_ref=None, **kwargs):
        self.top = top
        self.hipf = hipf
        self.closed_ref = closed_ref
        super().__init__(*args, **kwargs)
        if self.passes:
            self.passes = [self.passes[0]]

    def _open_hw(self, z, bust_u):
        if self.top == "wrap":
            z0, z1 = WRAP_Z
            zc, _ = ac.v_tip_zc(z0, z1, WRAP_W)
            w_top = WRAP_W + WRAP_GROW_W * bust_u
            return np.where(z - z0 > zc - WRAP_TIP_R, ac.v_half_width(z, z0, z1, w_top, WRAP_TIP_R), 0.0)
        if self.top == "halter":
            return _teardrop_hw(z, KEYHOLE_Z[0], KEYHOLE_Z[1], KEYHOLE_HALF_W + KEYHOLE_GROW_W * bust_u)
        if self.top == "laced":
            return _diamond_hw(z, DIAMOND_Z[0], DIAMOND_Z[1], DIAMOND_W + DIAMOND_GROW_W * bust_u)
        return np.zeros_like(z)

    def shape(self, P, NP):
        self.shaped_P = P
        already = P is self.skin.P0 and self.base is not None
        G, wall = super().shape(P, NP)
        if already or self.closed_ref is None or self.top not in ("halter", "wrap", "laced"):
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

        if self.top == "wrap":
            z_lo, z_hi = WRAP_Z[0], WRAP_Z[1] + 0.04
            zfade = ac.V_NECK_ZFADE[0]
            z_win = sst(zfade, z_lo, gz0) * (1.0 - sst(WRAP_Z[1], z_hi, gz0))
        else:
            z_lo, z_hi = KEYHOLE_Z if self.top == "halter" else DIAMOND_Z
            z_win = sst(z_lo - KEYHOLE_BRIDGE_FADE, z_lo - KEYHOLE_BRIDGE_PAD, gz0) * (
                1.0 - sst(z_hi + KEYHOLE_BRIDGE_PAD, z_hi + KEYHOLE_BRIDGE_FADE, gz0)
            )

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


def cut_bodice(C, cfg=None):
    """Fitted Uncommon archer bodice SDF (> 0 inside) for all 6 tops."""
    cfg = cfg or BASE_CHEST
    top = cfg["top"]
    closed = bool(cfg.get("_closed", False))
    z_neck = C.B["Neck"][2]

    def d(P, w):
        a, h, bt = C.torso(P)
        ang = np.arctan2(P[:, 0], -(P[:, 1] + C.M["hipf"]))
        z = P[:, 2]

        if top == "halter":
            # High neck collar, bare shoulders, front teardrop keyhole, open-back teardrop to waist
            u_t = np.clip((z - 1.245) / ((z_neck + HALTER_BAND_LOW) - 1.245), 0.0, 1.0)
            hw_bib = lerp(HALTER_W_CHEST, HALTER_W_NECK, u_t ** 0.90)
            d_band = np.minimum(z_neck + HALTER_BAND_HI - z, z - (z_neck + HALTER_BAND_LOW))
            d_bib = np.minimum(z_neck + HALTER_BAND_HI - z, np.where(z > 1.245, hw_bib - a, 0.06))
            dd = np.minimum(np.maximum(d_band, d_bib), z - BODICE_BOT)
            if not closed:
                # Front teardrop keyhole
                zf0, zf1 = KEYHOLE_Z
                vf = np.clip((z - 0.5 * (zf0 + zf1)) / (0.5 * (zf1 - zf0)), -1.0, 1.0)
                wf = np.maximum(KEYHOLE_HALF_W * (0.72 - 0.38 * vf), 0.003)
                ell_f = np.hypot(a / wf, (z - 0.5 * (zf0 + zf1)) / (0.5 * (zf1 - zf0)))
                dd = np.where(bt < 0.45, np.minimum(dd, (ell_f - 1.0) * KEYHOLE_HALF_W), dd)
                # Back open teardrop down to waist
                zb0, zb1 = BACK_TEARDROP_Z
                vb = np.clip((z - 0.5 * (zb0 + zb1)) / (0.5 * (zb1 - zb0)), -1.0, 1.0)
                wb = np.maximum(BACK_TEARDROP_W * (0.78 - 0.32 * vb), 0.005)
                ell_b = np.hypot(a / wb, (z - 0.5 * (zb0 + zb1)) / (0.5 * (zb1 - zb0)))
                dd = np.where(bt > 0.55, np.minimum(dd, (ell_b - 1.0) * BACK_TEARDROP_W), dd)
            return np.minimum(dd, (0.28 - w("arm")) * 0.05)

        if top == "wrap":
            # Crossed V front, covered shoulders, two waist side windows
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
                # Waist side windows
                ell_w = np.hypot((np.abs(ang) - WRAP_WIN_ANG) / WRAP_WIN_HALF[0],
                                 (z - WRAP_WIN_Z) / WRAP_WIN_HALF[1])
                dd = np.minimum(dd, (ell_w - 1.0) * WRAP_WIN_HALF[1])
            return cl.no_limbs(dd, w, 0.48)

        if top == "off_crop":
            # Bare shoulders, cropped under the bust with leaf points
            u_hem = ang * ac.CROP_POINTS / (2.0 * math.pi) + 0.5
            bot_h = ac.CROP_BOT_H - ac.CROP_POINT_H * cj.tooth(u_hem, "pico")
            d_bot = (h - bot_h) * C.M["nipH"]
            top_z = lerp(OFF_TOP_Z[0] - OFF_TOP_DIP * np.maximum(0.0, np.cos(ang)), OFF_TOP_Z[1], bt)
            dd = np.minimum(top_z - z, d_bot)
            return np.minimum(dd, (0.28 - w("arm")) * 0.05)

        if top == "laced":
            # Short leaf-pointed tunic, diamond neckline, closed collar
            u_hem = ang * ac.TUNIC_POINTS / (2.0 * math.pi) + 0.5
            hem_z = ac.TUNIC_VALLEY_Z - ac.TUNIC_POINT_D * cj.tooth(u_hem, "pico")
            d_bot = z - hem_z
            dd = np.minimum(z_neck + 0.014 - z, d_bot)
            dd = np.minimum(dd, (0.48 - w("Neck")) * 0.06)
            if not closed:
                zd0, zd1 = DIAMOND_Z
                ud = np.abs(z - 0.5 * (zd0 + zd1)) / (0.5 * (zd1 - zd0))
                d_diam = (a / DIAMOND_W + ud - 1.0) * (0.7 * DIAMOND_W)
                dd = np.where(bt < 0.45, np.minimum(dd, d_diam), dd)
            return cl.no_limbs(dd, w, 0.48)

        if top == "knot_crop":
            # Sleeveless scoop top cropped under bust with slight front point for knot
            bot_h = KNOT_CROP_BOT_H - KNOT_CROP_DIP_H * np.exp(-(a / 0.042) ** 2) * (1.0 - bt)
            d_bot = (h - bot_h) * C.M["nipH"]
            scoop_f = lerp(KNOT_CROP_SCOOP_Z, z_neck + 0.010, sst(0.030, 0.078, a))
            scoop_b = lerp(KNOT_CROP_SCOOP_Z - 0.024, z_neck + 0.010, sst(0.032, 0.082, a))
            dd = np.minimum(lerp(scoop_f, scoop_b, bt) - z, d_bot)
            dd = np.minimum(dd, (0.48 - w("Neck")) * 0.06)
            return cl.no_limbs(dd, w, 0.44)

        # top == "body": scoop neckline, high hip cut over the dark shorts
        hip_arch = lerp(BODY_ARCH_LOW_Z, BODY_ARCH_HIP_Z, sst(0.032, 0.132, a) ** 0.85)
        d_bot = z - hip_arch
        scoop_f = lerp(BODY_SCOOP_Z, z_neck + 0.010, sst(0.030, 0.078, a))
        scoop_b = lerp(BODY_SCOOP_Z - 0.022, z_neck + 0.010, sst(0.032, 0.082, a))
        dd = np.minimum(lerp(scoop_f, scoop_b, bt) - z, d_bot)
        dd = np.minimum(dd, (0.48 - w("Neck")) * 0.06)
        return cl.no_limbs(dd, w, 0.44)

    return d


def bodice_folds(C, cfg=None):
    """Subtle tunic flare, waist pinch, or underbust gather per top."""
    cfg = cfg or BASE_CHEST
    top = cfg["top"]

    def extra(G):
        z = G[:, 2]
        ang = np.arctan2(G[:, 0], -(G[:, 1] + C.M["hipf"]))
        o = np.zeros(len(G))
        if top == "laced":
            pinch_w = sst(0.990, 0.974, z) * (1.0 - sst(0.936, 0.926, z))
            o += (ac.TUNIC_BELT_EASE - BODICE_EASE) * pinch_w
            below = sst(0.934, 0.865, z)
            o += ac.TUNIC_HEM_FLARE * (below ** 1.15) + 0.0020 * below * np.sin(ac.TUNIC_POINTS * ang)
        elif top in ("halter", "wrap"):
            # Tuck cleanly inside skirt top & sash while staying clear of shorts (0.0022)
            o += (0.0038 - BODICE_EASE) * sst(0.985, 0.955, z)
        elif top == "off_crop":
            d_hem = np.abs(z - C.z(ac.CROP_BOT_H))
            o += 0.0008 * np.exp(-(d_hem / 0.018) ** 2) * (0.5 + 0.5 * np.sin(10.0 * ang))
        return o

    return extra


def wrap_cross_bands(C, bodice):
    """Crossed cream embroidered vine bands along the wrap V and diagonally across the waist."""
    pad = gr.Pad(bodice)
    G0 = bodice.base[0]
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in bodice.cl.T])
    nu, nv = 28, 4
    for sgn in (1.0, -1.0):
        # Diagonal path from shoulder (+-0.052, 1.395) through sternum (0, 1.225) to opposite side (-+0.076, 1.075)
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
        pad.grid(P, off, RIBETE, uv=uv, even=4)
    return pad.bind()


def side_lacing(car, skin, C, bodice):
    """Crossed cream cords & brass eyelets along both waist flanks of the laced tunic."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in bodice.base[0]], [tuple(t) for t in bodice.cl.T])
    ax = np.array((0.0, -C.M["hipf"]))
    zs = np.linspace(SIDE_LACE_Z[0], SIDE_LACE_Z[1], SIDE_LACE_CROSS + 1)
    for sx in (1.0, -1.0):
        rows = []
        for z in zs:
            ang_c = sx * SIDE_LACE_ANG
            row = []
            for d_off in (-1.0, 1.0):
                ang = ang_c + d_off * (SIDE_LACE_W / 0.115)
                dv = Vector((math.sin(ang), -math.cos(ang), 0.0))
                hit = bvh.ray_cast(Vector((ax[0], ax[1], float(z))) + dv * 0.40, -dv, 0.42)
                if hit[0] is None:
                    break
                n = unit(np.array(hit[1]))
                if float(n @ np.array((dv.x, dv.y, 0.0))) < 0:
                    n = -n
                row.append((np.array(hit[0]) + n * 0.0014, n))
            if len(row) == 2:
                rows.append(row)
        for p, n in [pt for r in rows for pt in r]:
            ey = ac.stack([(0.0, ac.ngon(0.0028, 8)), (0.0013, ac.ngon(0.0022, 8))], HOJA)
            ac.solid(car, ac.at_frame(ey, ac.frame_at(n), p - n * 0.0008), gr.nearest_w(skin, p[None])[0], p)
        for k in range(len(rows) - 1):
            for (pa, na), (pb, nb) in ((rows[k][0], rows[k + 1][1]), (rows[k][1], rows[k + 1][0])):
                mid = 0.5 * (pa + pb) + unit(na + nb) * 0.0014
                Vt, Ft, out_t = gr.tube(np.vstack([pa, mid, pb]), SIDE_LACE_R, 6, cap=True)
                car.put(Vt, ac.gr_outward([(q, CORD) for q in Ft], Vt, out_t), gr.nearest_w(skin, Vt))


def knot_crop_tie(car, skin, C, bodice):
    """Cloth knot & two hanging tails knotted under the bust for knot_crop."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in bodice.base[0]], [tuple(t) for t in bodice.cl.T])
    z_k = C.z(KNOT_CROP_BOT_H - KNOT_CROP_DIP_H * 0.45)
    hit = bvh.ray_cast(Vector((0.0, -0.45, float(z_k))), Vector((0.0, 1.0, 0.0)), 0.70)
    if hit[0] is None:
        return
    p = np.array(hit[0])
    n = unit(np.array(hit[1]))
    if n[1] > 0:
        n = -n
    W_p = gr.nearest_w(skin, p[None])[0]
    # Sculpted cloth knot at underbust center
    kv, kf = gr.ico(p + n * 0.0065, 0.0115, 2)
    kv = p + n * 0.0065 + (kv - (p + n * 0.0065)) * np.array((1.25, 0.72, 0.85))
    car.knob(p, kv, ac.gr_outward([(q, LINEN2) for q in kf], kv, p + n * 0.0065), W_p)
    # Two hanging cloth tails with cream vine tips & libre
    bvh_s = BVHTree.FromPolygons([tuple(q) for q in skin.P0], [tuple(t) for t in skin.T])
    nu, nv = 5, 10
    for sgn, length in ((-1.0, KNOT_TAIL_LEN[0]), (1.0, KNOT_TAIL_LEN[1])):
        G = np.zeros((nv, nu, 3))
        uv = np.zeros((nv, nu, 3))
        free = np.zeros((nv, nu))
        for j in range(nv):
            v = j / float(nv - 1)
            z = p[2] - 0.004 - length * v
            x = sgn * (0.005 + 0.016 * (v ** 0.9))
            loc, nn, _, _ = bvh_s.find_nearest(Vector((x, p[1] - 0.012, z)))
            base_pt = np.array(loc) + unit(np.array(nn)) * (0.0065 + 0.006 * v)
            y_c = min(base_pt[1], p[1] + 0.005)
            cen = np.array((x, y_c, z))
            wd = KNOT_TAIL_W * (0.55 + 0.55 * v)
            for i, u_x in enumerate(np.linspace(-0.5, 0.5, nu)):
                G[j, i] = cen + np.array((u_x * wd, -0.0012 * abs(u_x), -0.005 * (1.0 - abs(u_x) * 2.0) * (j == nv - 1)))
                uv[j, i] = (v * length / ac.VINE_U, 0.5 + u_x, 0.0)
                free[j, i] = float(sst(0.12, 1.0, v))
        V = G.reshape(-1, 3)
        faces = [(q, RIBETE if (min(k // nu for k in q) >= nv - 2) else LINEN2)
                 for q, _ in gr.grid_faces(nv, nu, LINEN2, closed=False)]
        faces = ac.gr_outward(faces, V, np.tile(np.array((0.0, -1.0, 0.0)), (len(V), 1)))
        car.put(V, faces, np.tile(W_p, (len(V), 1)), nodes=gr.rigid(car, p, len(V)),
                free=free.ravel(), uv=uv.reshape(-1, 3))


def gauze_sleeves(car, skin, C):
    """Detached semi-transparent gauze sleeves from mid-upper-arm, tied with cord to the bracer."""
    U, E, H = C.B["UpperArm"], C.B["LowerArm"], C.B["Hand"]
    xb = E[0] + SLEEVE_END_S * (H[0] - E[0])
    phis = np.linspace(-math.pi, math.pi, SLEEVE_N, endpoint=False)
    all_v, all_w = [], []

    for side in (1, -1):
        xa = lerp(U[0], E[0], SLEEVE_DETACHED_T)
        xs = np.concatenate([
            [xa, xa + 0.45 * SLEEVE_BAND_LEN, xa + SLEEVE_BAND_LEN],
            np.linspace(xa + SLEEVE_BAND_LEN, xb, SLEEVE_ROWS - 2)[1:],
        ])
        nv = len(xs)
        A, R = ac.arm_profile(skin, C, side, xs, phis)
        G = np.zeros((SLEEVE_N, nv, 3))
        uv = np.full((SLEEVE_N, nv, 3), -9.0)
        for i, f in enumerate(phis):
            for j, x in enumerate(xs):
                u_s = (x - xa) / max(xb - xa, 1e-4)
                if j < 2:
                    ease = SLEEVE_EASE_TOP + SLEEVE_BAND_LIFT * (1.0 if j == 1 else 0.45)
                else:
                    # Gentle gauze billow past top band, gathering back cleanly into bracer
                    puff = SLEEVE_BILLOW * math.sin(math.pi * min(1.0, max(0.0, (u_s - 0.08) / 0.86))) ** 0.85
                    gather = 0.0018 * math.sin(6.0 * f) * math.sin(math.pi * u_s)
                    ease = lerp(SLEEVE_EASE_TOP, 0.0022, float(sst(0.75, 1.0, u_s))) + puff + gather
                G[i, j] = A[j] + np.array((0.0, math.sin(f), math.cos(f))) * (R[i, j] + ease)
        # Vine UV on top cream cuff (j=0..2); j>=3 stays -9 so world_uv projects gauze in metres
        cuff_arc = float(np.linalg.norm(np.diff(np.vstack([G[:, 1], G[:1, 1]]), axis=0), axis=1).sum())
        cuff_per = float(max(1, round(cuff_arc / ac.VINE_U)))
        for i in range(SLEEVE_N):
            for j in range(3):
                uv[i, j] = (i / float(SLEEVE_N) * cuff_per, j / 2.0, cuff_per)

        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - A[None]) * N).sum() < 0:
            N = -N
        # Single-layer gauze surface (no double-alpha overlap); top band has a neat turned wall
        V = G.reshape(-1, 3)
        idx = lambda i, j: (i % SLEEVE_N) * nv + j  # noqa: E731
        faces = []
        for i in range(SLEEVE_N):
            for j in range(nv - 1):
                q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                m = RIBETE if j < 2 else GAUZE
                faces.append((q, m))
        faces = ac.gr_outward(faces, V, N.reshape(-1, 3))
        W = ac.sleeve_weights(skin, C, V, side)
        car.put(V, faces, W, uv=uv.reshape(-1, 3))
        all_v.append(V)
        all_w.append(W)

        # Cream cord tie wrapping cleanly above the bracer edge (SLEEVE_TIE_S)
        x_tie = E[0] + SLEEVE_TIE_S * (H[0] - E[0])
        At, Rt = ac.arm_profile(skin, C, side, np.array([x_tie]), phis)
        pts_tie = [At[0] + np.array((0.0, math.sin(f), math.cos(f))) * (Rt[i, 0] + SLEEVE_EASE_TOP + 0.0020)
                   for i, f in enumerate(phis)]
        pts_tie.append(pts_tie[0])
        Vt, Ft, out_t = gr.tube(np.array(pts_tie), SLEEVE_TIE_R, 6, cap=False)
        car.put(Vt, ac.gr_outward([(q, CORD) for q in Ft], Vt, out_t), ac.sleeve_weights(skin, C, Vt, side))

    return np.vstack(all_v), [], np.vstack(all_w)


def _cap_bvh(skin, body, rig, bodice, include_arms=True):
    P_down = gu.posed(body, rig, fp.arms_down)
    M = gu.bone_mats(rig, skin.groups)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()
    bod_W = bf.mix(bodice.cl.S, skin.Wb, bodice.cl.n)
    bod_P = ac.pose_v(bodice.base[0], bod_W, M)
    if include_arms:
        low_skin = (skin.warm > 0.5) & (P_down[:, 2] < 1.24)
        skin_polys = [tuple(t) for t in skin.T if not low_skin[t].any()]
    else:
        no_arm = (skin.warm > 0.35) & (P_down[:, 2] < 1.33)
        skin_polys = [tuple(t) for t in skin.T if not no_arm[t].any()]
    o1 = len(P_down)
    all_pts = [tuple(p) for p in np.vstack([P_down, bod_P])]
    all_polys = skin_polys + [tuple(int(v) + o1 for v in t) for t in bodice.cl.T]
    return P_down, M, bod_P, BVHTree.FromPolygons(all_pts, all_polys)


def one_shoulder_cape(car, skin, C, body, rig, bodice):
    """Asymmetric half-cape over the right shoulder (-X) with leaf edge, embroidered trim, fallen hood & leaf clasp."""
    P_down, M, bod_P, bvh = _cap_bvh(skin, body, rig, bodice, include_arms=True)
    c = np.array(CAPE_AXIS)
    zs = np.arange(1.444, 1.06, -0.004)
    nu, nv = CAPE_NU, CAPE_NV
    # Span around -X (right shoulder, negative angles in [0 front, -pi/2 right, -pi back])
    ts_base = np.linspace(CAPE_SPAN_1SH[0], CAPE_SPAN_1SH[1], nu)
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
    R = R + CAPE_EASE

    prof = np.zeros((nu, 121, 2))
    vs = np.linspace(0.0, 1.0, 121)
    hem_z_col = np.zeros(nu)
    for j in range(nu):
        t = ts_base[j]
        front_back = (1.0 - math.cos(t)) / 2.0
        shoulder = math.sin(t) ** 2
        base_drop = lerp(CAPE_DROP[0], CAPE_DROP[2], front_back) + (CAPE_DROP[1] - 0.5 * (CAPE_DROP[0] + CAPE_DROP[2])) * shoulder
        u_hem = j / float(nu - 1)
        tooth = float(cj.tooth(u_hem * CAPE_POINTS, "pico"))
        side_fade = min(1.0, j / 3.0, (nu - 1 - j) / 3.0)
        hem = CAPE_TOP_Z - base_drop - CAPE_POINT_D * tooth * (0.25 + 0.75 * side_fade)
        hem_z_col[j] = hem
        sel = zs >= hem - 0.004
        pr = np.stack([R[sel, j], zs[sel]], 1)
        pr = pr[int(np.argmax((pr[:, 0] >= 0.068) | (pr[:, 1] <= CAPE_TOP_Z))):]
        q = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(pr, axis=0).T))])
        prof[j] = np.stack([np.interp(vs * q[-1], q, pr[:, k]) for k in (0, 1)], 1)

    G = np.zeros((nu, nv, 3))
    for j in range(nu):
        t0 = ts_base[j]
        t_bot = lerp(CAPE_SPAN_1SH_BOT[0], CAPE_SPAN_1SH_BOT[1], j / float(nu - 1))
        for k, v in enumerate(np.linspace(0.0, 1.0, nv)):
            t = lerp(t0, t_bot, float(sst(0.15, 0.88, v)))
            r_, z_ = prof[j, int(round(v * 120))]
            r_ += 0.016 * (v ** 1.35) + 0.0045 * sst(0.15, 0.90, v) * (0.5 + 0.5 * math.sin(CAPE_POINTS * t))
            G[j, k] = (c[0] + r_ * math.sin(t), c[1] - r_ * math.cos(t), z_)

    ax = np.array((c[0], c[1], 1.25))
    N = gu.grid_normals(G)
    if ((G - ax) * N).sum() < 0:
        N = -N

    ts_wrap = (ts_base + 2.0 * math.pi) % (2.0 * math.pi)
    W = ac.cap_weights(skin, P_down, G, ts_wrap)
    V_flat = G.reshape(-1, 3)
    W_flat = W.reshape(-1, W.shape[2])

    # Single-layer grid with wide RIBETE along bottom hem and diagonal front/back edges
    uv = np.full((nu, nv, 3), -9.0)
    hem_pts = G[:, -1]
    hem_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(hem_pts, axis=0), axis=1))])
    hem_per = float(max(1, round(hem_arc[-1] / ac.VINE_U)))
    for j in range(nu):
        for k in (nv - 2, nv - 1):
            uv[j, k] = (float(hem_arc[j] / max(hem_arc[-1], 1e-4) * hem_per), float(k - (nv - 2)), 0.0)
    for j_side in (0, 1, nu - 2, nu - 1):
        col_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[j_side], axis=0), axis=1))])
        col_per = float(max(1, round(col_arc[-1] / ac.VINE_U)))
        for k in range(nv - 2):
            uv[j_side, k] = (float(col_arc[k] / max(col_arc[-1], 1e-4) * col_per), float(j_side % 2), 0.0)

    faces = []
    for q, m in gr.grid_faces(nu, nv, CAPE, closed=False):
        j_min = min(k % nv for k in q)
        i_min = min(k // nv for k in q)
        i_max = max(k // nv for k in q)
        edge = (j_min >= nv - 2) or (i_min == 0) or (i_max >= nu - 1)
        faces.append((q, RIBETE if edge else m))
    faces = ac.gr_outward(faces, V_flat, N.reshape(-1, 3))

    v_grid = np.repeat(np.linspace(0.0, 1.0, nv)[None, :], nu, axis=0)
    free = sst(0.20, 1.0, v_grid).ravel()
    V_cape_T = gu.unpose(V_flat, W_flat, M)
    car.put(V_cape_T, faces, W_flat, free=free, uv=uv.reshape(-1, 3))

    # Fallen pointed hood behind shoulders (CAPE2 with RIBETE edge)
    phis_h = np.linspace(-ac.HOOD_PHI, ac.HOOD_PHI, ac.HOOD_NU)
    Gh = np.zeros((ac.HOOD_NU, ac.HOOD_NV, 3))
    uc_i, nk_i = skin.groups.index("UpperChest"), skin.groups.index("Neck")
    Wh = np.zeros((ac.HOOD_NU, ac.HOOD_NV, len(skin.groups)))
    hood_pts = [tuple(p) for p in bod_P] + [tuple(p) for p in V_flat]
    hood_polys = ([tuple(int(v) for v in t) for t in bodice.cl.T]
                  + [tuple(int(v) + len(bod_P) for v in q) for q, _ in faces])
    bvh_hood = BVHTree.FromPolygons(hood_pts, hood_polys)
    for i, phi in enumerate(phis_h):
        t = math.pi - phi
        cf = math.cos(phi / (2.0 * ac.HOOD_PHI / math.pi))
        z_start = ac.HOOD_TOP_Z - ac.HOOD_SIDE_DROP * (1.0 - max(0.0, math.cos(phi)))
        L_h = lerp(ac.HOOD_LEN[0], ac.HOOD_LEN[1] + 0.025, max(0.0, math.cos(phi)) ** 1.6)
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
            cowl = ac.HOOD_COLLAR_EASE + fold_s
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
    Fh = ac.gr_outward(gr.grid_faces(ac.HOOD_NU, ac.HOOD_NV, CAPE2, closed=False), Vh, Nh.reshape(-1, 3))
    car.put(gu.unpose(Vh, Wh_flat, M), Fh, Wh_flat)

    # Diagonal throat strap across front chest + green-patinated brass leaf clasp
    k_c = int(np.argmin(np.abs(G[-1, :, 2] - CAPE_STRAP_Z)))
    p_front = G[-1, k_c]
    hit_l = bvh.ray_cast(Vector((CAPE_STRAP_TARGET_X, RAY_FRONT_Y, CAPE_STRAP_Z + CAPE_STRAP_TARGET_DZ)), Vector((0.0, 1.0, 0.0)), RAY_FRONT_LEN)
    if hit_l[0] is not None:
        p_other = np.array(hit_l[0]) + unit(np.array(hit_l[1])) * CAPE_STRAP_END_LIFT
        pts_st = []
        for u in np.linspace(0.0, 1.0, 12):
            q = lerp(p_front, p_other, float(u))
            loc, nn, _, _ = bvh.find_nearest(Vector(q))
            pts_st.append(np.array(loc) + unit(np.array(nn)) * CAPE_STRAP_LIFT)
        Vt, Ft, out_t = gr.tube(np.array(pts_st), CAPE_STRAP_R, 6, cap=True)
        Wt = ac.cap_weights(skin, P_down, Vt[:, None, :], np.full(len(Vt), 0.1))[:, 0]
        car.put(gu.unpose(Vt, Wt, M), ac.gr_outward([(q, CORD) for q in Ft], Vt, out_t), Wt)
    nc = unit(N[-1, k_c] + np.array((0.0, -0.65, 0.15)))
    W_c = W[-1, k_c]
    clasp = ac.leaf_clasp_solid(HOJA, length=ac.LEAF_CLASP_LEN, half_w=ac.LEAF_CLASP_W)
    clasp_placed = ac.at_frame(clasp, ac.frame_at(nc), p_front + nc * ac.CLASP_LIFT)
    Vc = gu.unpose(clasp_placed[0], np.tile(W_c, (len(clasp_placed[0]), 1)), M)
    pc_u = gu.unpose(p_front[None], W_c[None], M)[0]
    car.knob(pc_u, Vc, clasp_placed[1], W_c)


def veil_cape(car, skin, C, body, rig, bodice):
    """Long semi-transparent gauze cape from shoulders/upper back to mid-calf with leaf-pointed cream edge."""
    _, M, _, bvh = _cap_bvh(skin, body, rig, bodice, include_arms=False)
    nu, nv = VEIL_NU, VEIL_NV
    c = np.array(CAPE_AXIS)
    zs = np.arange(VEIL_TOP_Z + 0.01, VEIL_BOT_Z - VEIL_POINT_D - 0.02, -0.01)
    ts = np.linspace(VEIL_SPAN_TOP[0], VEIL_SPAN_TOP[1], nu)
    R = np.zeros((len(zs), nu))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((c[0], c[1], z)) + d * VEIL_RAY_R, -d, VEIL_RAY_R)
            R[i, j] = VEIL_RAY_R - hit[3] if hit[0] is not None else 0.0
            if i:
                R[i, j] = max(R[i, j], R[i - 1, j] - VEIL_RAY_MONOTONE)
    for _ in range(6):
        R[:, 1:-1] = np.maximum(R[:, 1:-1], (R[:, 2:] + R[:, :-2]) / 2.0)

    u_cols = np.concatenate([
        [0.0, VEIL_SIDE_TRIM_FRAC],
        np.linspace(VEIL_SIDE_TRIM_FRAC, 1.0 - VEIL_SIDE_TRIM_FRAC, nu - 2)[1:-1],
        [1.0 - VEIL_SIDE_TRIM_FRAC, 1.0],
    ])
    G = np.zeros((nu, nv, 3))
    v_mat = np.zeros((nu, nv))
    uc_i = skin.groups.index("UpperChest")
    hp_i = skin.groups.index("Hips")
    W = np.zeros((nu, nv, len(skin.groups)))
    for j in range(nu):
        u_col = float(u_cols[j])
        tooth = float(cj.tooth(u_col * VEIL_POINTS, "pico"))
        side_fade = min(1.0, j / 2.0, (nu - 1 - j) / 2.0)
        z_top = lerp(VEIL_TOP_Z_FRONT, VEIL_TOP_Z, math.sin(math.pi * u_col) ** 0.7)
        z_bot = VEIL_BOT_Z - VEIL_POINT_D * tooth * (VEIL_SIDE_FADE_MIN + (1.0 - VEIL_SIDE_FADE_MIN) * side_fade)
        v_trim = min(VEIL_TRIM_MAX_FRAC, VEIL_TRIM_W / max(z_top - z_bot, 0.10))
        vs_col = np.concatenate([np.linspace(0.0, 1.0 - v_trim, nv - 1), [1.0]])
        v_mat[j] = vs_col
        t_top = lerp(VEIL_SPAN_TOP[0], VEIL_SPAN_TOP[1], u_col)
        t_bot = lerp(VEIL_SPAN_BOT[0], VEIL_SPAN_BOT[1], u_col)
        for k, v in enumerate(vs_col):
            v = float(v)
            z = lerp(z_top, z_bot, v)
            t = lerp(t_top, t_bot, float(sst(VEIL_SPAN_RAMP[0], VEIL_SPAN_RAMP[1], v)))
            zi = int(np.argmin(np.abs(zs - z)))
            r_hull = float(np.interp(t, ts, R[zi]))
            ease = lerp(VEIL_EASE_TOP, VEIL_EASE_BODY, float(sst(VEIL_EASE_RAMP[0], VEIL_EASE_RAMP[1], v)))
            flare = VEIL_FLARE * (v ** 1.15)
            fold = VEIL_FOLD_AMP * float(sst(VEIL_FOLD_RAMP[0], VEIL_FOLD_RAMP[1], v)) * math.sin(VEIL_POINTS * math.pi * u_col)
            r_ = r_hull + ease + flare + fold
            x_cyl = c[0] + r_ * math.sin(t)
            y_cyl = c[1] - r_ * math.cos(t)
            # Keep matching side (+X at u_col=0, -X at u_col=1) and sweep round torso hull before trailing behind back
            half_w = lerp(VEIL_HALF_W_UPPER, VEIL_HALF_W_BOT, float(sst(VEIL_WIDTH_RAMP[1], 1.0, v)))
            x = lerp(x_cyl, (0.5 - u_col) * 2.0 * half_w, float(sst(VEIL_WIDTH_RAMP[0], VEIL_WIDTH_RAMP[1], v)))
            y_min = VEIL_BACK_Y + VEIL_BACK_Y_FLARE * v
            y = max(y_cyl, lerp(y_cyl, y_min, float(sst(VEIL_BACK_RAMP[0], VEIL_BACK_RAMP[1], v))))
            G[j, k] = (x, y, z)
            wh = float(sst(VEIL_WEIGHT_RAMP[0], VEIL_WEIGHT_RAMP[1], v))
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
        for k in (nv - 2, nv - 1):
            uv[j, k] = (float(hem_arc[j] / max(hem_arc[-1], 1e-4) * hem_per), float(k - (nv - 2)), 0.0)
    for j_side in (0, 1, nu - 2, nu - 1):
        col_arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G[j_side], axis=0), axis=1))])
        col_per = float(max(1, round(col_arc[-1] / ac.VINE_U)))
        for k in range(nv - 2):
            uv[j_side, k] = (float(col_arc[k] / max(col_arc[-1], 1e-4) * col_per), float(j_side % 2), 0.0)

    faces = []
    for q, m in gr.grid_faces(nu, nv, GAUZE, closed=False):
        j_min = min(k % nv for k in q)
        i_min = min(k // nv for k in q)
        i_max = max(k // nv for k in q)
        edge = (j_min >= nv - 2) or (i_min == 0) or (i_max >= nu - 1)
        faces.append((q, RIBETE if edge else m))
    faces = ac.gr_outward(faces, V_flat, N.reshape(-1, 3))

    free = sst(VEIL_FREE_RAMP[0], VEIL_FREE_RAMP[1], v_mat).ravel()
    car.put(gu.unpose(V_flat, W_flat, M), faces, W_flat, free=free, uv=uv.reshape(-1, 3))

    # Twin brass leaf clasps at left & right shoulder attachment corners
    for j_c in (0, nu - 1):
        p_c = G[j_c, 0]
        n_c = unit(N[j_c, 0] + np.array((0.0, -0.45, 0.55)))
        W_c = W[j_c, 0]
        clasp = ac.leaf_clasp_solid(HOJA, length=ac.LEAF_CLASP_LEN * VEIL_CLASP_SCALE, half_w=ac.LEAF_CLASP_W * VEIL_CLASP_SCALE)
        cp = ac.at_frame(clasp, ac.frame_at(n_c), p_c + n_c * VEIL_CLASP_LIFT)
        car.knob(gu.unpose(p_c[None], W_c[None], M)[0], gu.unpose(cp[0], np.tile(W_c, (len(cp[0]), 1)), M), cp[1], W_c)


def leaf_gorget(car, skin, C, body, rig, bodice):
    """Overlapping cloth leaves fanning round the collarbones & shoulders (laced tunic only)."""
    P_down, M, _, bvh = _cap_bvh(skin, body, rig, bodice, include_arms=True)
    c = np.array(CAPE_AXIS)
    z_top = C.B["Neck"][2] + 0.004
    nu_l, nv_l = 7, 10
    all_angles = [(a, k % 2) for k, a in enumerate(GORGET_ANGLES)] + [(a, (k + 1) % 2) for k, a in enumerate(GORGET_BACK_ANGLES)]
    for ang_c, layer_parity in all_angles:
        lift_layer = GORGET_EASE + GORGET_LAYER_STEP * (layer_parity + (0.6 if abs(ang_c) < 0.1 else 0.0))
        G = np.zeros((nu_l, nv_l, 3))
        uv = np.full((nu_l, nv_l, 3), -9.0)
        for k in range(nv_l):
            v = k / float(nv_l - 1)
            w_scale = max(0.08, (math.sin(math.pi * (v ** 0.72)) ** 0.90) * (1.0 - 0.10 * v))
            z = z_top - GORGET_LEAF_LEN * v
            for i, u_x in enumerate(np.linspace(-1.0, 1.0, nu_l)):
                t = ang_c + u_x * w_scale * (GORGET_LEAF_W / 0.10)
                dv = Vector((math.sin(t), -math.cos(t), 0.0))
                hit = bvh.ray_cast(Vector((c[0], c[1], z)) + dv * 0.36, -dv, 0.38)
                r_ = (0.36 - hit[3]) if hit[0] is not None else 0.070
                arch = 0.0018 * (1.0 - abs(u_x)) * math.sin(math.pi * v)
                G[i, k] = (c[0] + (r_ + lift_layer + arch) * dv.x, c[1] + (r_ + lift_layer + arch) * dv.y, z)
                if i in (0, 1, nu_l - 2, nu_l - 1) or k >= nv_l - 2:
                    uv[i, k] = (v * GORGET_LEAF_LEN / ac.VINE_U, float(i % 2), 0.0)
        N = gu.grid_normals(G)
        if ((G - np.array((c[0], c[1], 1.32))) * N).sum() < 0:
            N = -N
        V_f = G.reshape(-1, 3)
        W_f = ac.cap_weights(skin, P_down, G, np.full(nu_l, (ang_c + 2.0 * math.pi) % (2.0 * math.pi)))
        W_f = W_f.reshape(-1, W_f.shape[2])
        faces = []
        for q, m in gr.grid_faces(nu_l, nv_l, LINEN2, closed=False):
            i_min = min(idx_ // nv_l for idx_ in q)
            i_max = max(idx_ // nv_l for idx_ in q)
            j_min = min(idx_ % nv_l for idx_ in q)
            edge = (i_min == 0) or (i_max >= nu_l - 1) or (j_min >= nv_l - 2)
            faces.append((q, RIBETE if edge else m))
        faces = ac.gr_outward(faces, V_f, N.reshape(-1, 3))
        car.put(gu.unpose(V_f, W_f, M), faces, W_f, uv=uv.reshape(-1, 3))


def _face_landmarks(body, skin, C):
    """Locate nose tip, eye line, mouth height, and chin bottom on body rest mesh P0."""
    me = body.data
    P0 = skin.P0
    mats_l = me.materials
    fidx = np.full(len(P0), -1, int)
    for p in me.polygons:
        fidx[list(p.vertices)] = p.material_index

    def verts_of(tag):
        ids = [i for i, m in enumerate(mats_l) if m and tag in m.name]
        return np.isin(fidx, ids)

    mouth_m = verts_of("FaceMouth")
    eye_m = verts_of("EyeWhite")
    face_m = verts_of("Face_00_SKIN")
    if not face_m.any():
        face_m = np.zeros(len(P0), bool)
        face_m[skin.used] = True

    mouth_z = float(P0[mouth_m, 2].mean()) if mouth_m.any() else MASK_DEF_MOUTH_Z
    mouth_y = float(P0[mouth_m, 1].mean()) if mouth_m.any() else MASK_DEF_MOUTH_Y
    eye_z = float(P0[eye_m, 2].mean()) if eye_m.any() else MASK_DEF_EYE_Z
    mid = face_m & (np.abs(P0[:, 0]) < MASK_MID_X)
    nz = mid & (P0[:, 2] > mouth_z + MASK_LAND_PAD) & (P0[:, 2] < eye_z - MASK_LAND_PAD)
    nose_z = float(P0[nz][np.argmin(P0[nz, 1]), 2]) if nz.any() else MASK_DEF_NOSE_Z
    ch_m = mid & (P0[:, 2] < mouth_z) & (P0[:, 1] < mouth_y + MASK_CHIN_FRONT_PAD)
    chin_z = float(P0[ch_m, 2].min()) if ch_m.any() else MASK_DEF_CHIN_Z
    return dict(nose_z=nose_z, eye_z=eye_z, mouth_z=mouth_z, chin_z=chin_z)


def neck_scarf(car, skin, C, body, rig, bodice, mode, head_skin=None):
    """Neck scarf ('long' with chest tail, or 'mask' over nose/mouth/chin, tied behind head + 1 neck tail)."""
    h_skin = head_skin or _head_skin(body, skin, include_body=True)
    bvh_s = BVHTree.FromPolygons([tuple(p) for p in h_skin.P0], [tuple(t) for t in h_skin.T])
    N_s = bf.vnormals(h_skin.P0, h_skin.T)
    bvh_b = BVHTree.FromPolygons([tuple(p) for p in bodice.base[0]], [tuple(t) for t in bodice.cl.T])
    nk_c = np.array((0.0, C.B["Neck"][1], 0.0))

    if mode == "mask":
        # Cloth mask band over nose bridge, mouth, and chin from cheek to cheek, tied behind head below ears
        lm = _face_landmarks(body, h_skin, C)
        z_bridge = lerp(lm["nose_z"], lm["eye_z"], MASK_BRIDGE_T)
        z_cheek = lm["eye_z"] - MASK_EYE_CLEAR
        z_chin_bot = lm["chin_z"] - MASK_CHIN_WRAP
        nu, nv = MASK_NU, MASK_NV
        ts = np.linspace(-math.pi, math.pi, nu, endpoint=False)
        vs = np.concatenate([
            [0.0, MASK_TRIM_FRAC],
            np.linspace(MASK_TRIM_FRAC, 1.0 - MASK_TRIM_FRAC, nv - 2)[1:-1],
            [1.0 - MASK_TRIM_FRAC, 1.0],
        ])
        G = np.zeros((nu, nv, 3))
        uv = np.full((nu, nv, 3), -9.0)
        W = np.zeros((nu, nv, len(h_skin.groups)))
        hd_i, nk_i = h_skin.groups.index("Head"), h_skin.groups.index("Neck")

        for i, t in enumerate(ts):
            at_ = abs(float(t))
            front_w = float(1.0 - sst(0.0, MASK_CHEEKBONE_T, at_))
            tie_w = float(sst(MASK_CHEEKBONE_T, MASK_TIE_T, at_))
            z_hi = lerp(lerp(z_cheek, z_bridge, front_w), MASK_TIE_Z[1], tie_w)
            z_lo = lerp(z_chin_bot, MASK_TIE_Z[0], tie_w)
            dv = Vector((math.sin(t), -math.cos(t), 0.0))
            r_prev = 0.0
            for k, v in enumerate(vs):
                z = lerp(z_hi, z_lo, float(v))
                hit = bvh_s.ray_cast(Vector((nk_c[0], nk_c[1], z)) + dv * MASK_RAY_R, -dv, MASK_RAY_R + 0.01)
                r_hit = (MASK_RAY_R - hit[3]) if hit[0] is not None else 0.065
                if k > 0 and z < lm["chin_z"] and at_ < MASK_TIE_T:
                    # Tuck gently under the chin instead of jumping straight back to the throat
                    r_hit = max(r_hit, r_prev - MASK_CHIN_TUCK)
                r_prev = r_hit
                lift = MASK_EASE + MASK_BRIDGE_LIFT * front_w * (1.0 - float(v))
                G[i, k] = (nk_c[0] + (r_hit + lift) * dv.x, nk_c[1] + (r_hit + lift) * dv.y, z)
                # 100% Head on face part, gently ramping to Neck where it falls under the chin (and back tie lower edge)
                chin_ramp = float(sst(MASK_CHIN_NECK_RAMP[0], MASK_CHIN_NECK_RAMP[1], float(v))) * (
                    1.0 - float(sst(MASK_CHIN_AZ_RAMP[0], MASK_CHIN_AZ_RAMP[1], at_))
                ) * MASK_CHIN_NECK_W
                back_ramp = float(sst(MASK_BACK_NECK_RAMP[0], MASK_BACK_NECK_RAMP[1], float(v))) * float(
                    sst(MASK_BACK_AZ_RAMP[0], MASK_BACK_AZ_RAMP[1], at_)
                ) * MASK_BACK_NECK_W
                w_neck = min(0.5, max(chin_ramp, back_ramp))
                W[i, k, hd_i] = 1.0 - w_neck
                W[i, k, nk_i] = w_neck

        # Stretch cloth smoothly over nostrils/lips, then guarantee strict face clearance
        for _ in range(4):
            R_g = G.copy()
            R_g[:, 1:-1] = 0.5 * G[:, 1:-1] + 0.25 * (G[:, :-2] + G[:, 2:])
            R_g[:, 1:-1] = 0.5 * R_g[:, 1:-1] + 0.25 * (np.roll(R_g, 1, 0)[:, 1:-1] + np.roll(R_g, -1, 0)[:, 1:-1])
            G = R_g
        for i in range(nu):
            for k in range(nv):
                loc, _, fi, _ = bvh_s.find_nearest(Vector(G[i, k]), MASK_SKIN_SEARCH)
                if loc is None:
                    continue
                tri = h_skin.T[fi]
                nn = unit((N_s[tri] * bf.bary_of(h_skin.P0, tri, np.array(loc))[:, None]).sum(0))
                d_s = float((G[i, k] - np.array(loc)) @ nn)
                if d_s < MASK_EASE:
                    G[i, k] += nn * (MASK_EASE - d_s)

        for k_pair, row_pair in (((0, 1), G[:, 0]), ((nv - 2, nv - 1), G[:, -1])):
            arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(np.vstack([row_pair, row_pair[:1]]), axis=0), axis=1))])
            per = float(max(1, round(arc[-1] / ac.VINE_U)))
            for i in range(nu):
                for k_idx, k in enumerate(k_pair):
                    uv[i, k] = (float(arc[i] / max(arc[-1], 1e-4) * per), float(k_idx), per)

        N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
        if ((G - np.array((nk_c[0], nk_c[1], lm["mouth_z"]))) * N).sum() < 0:
            N = -N
        V_f = G.reshape(-1, 3)
        faces = [
            (q, RIBETE if (min(idx_ % nv for idx_ in q) == 0 or max(idx_ % nv for idx_ in q) == nv - 1) else SASH)
            for q, _ in gr.grid_faces(nu, nv, SASH, closed=True)
        ]
        car.put(V_f, ac.gr_outward(faces, V_f, N.reshape(-1, 3)), W.reshape(-1, len(h_skin.groups)), uv=uv.reshape(-1, 3))

        # Tied cloth knot at the back of the head
        p_knot = G[0, nv // 2] + np.array((0.0, MASK_KNOT_BACK_Y, 0.0))
        kv, kf = gr.ico(p_knot, MASK_KNOT_R, 2)
        kv = p_knot + (kv - p_knot) * np.array(MASK_KNOT_SCALE)
        W_knot = ac.group_w(h_skin, Head=1.0)
        car.knob(p_knot, kv, ac.gr_outward([(q, SASH) for q in kf], kv, p_knot), W_knot)

        # One short tail hanging at the left side of the neck (+X, clear of right one_shoulder cape)
        G_bod, N_bod = bodice.base[:2]
        nu_t, nv_t = MASK_TAIL_NU, MASK_TAIL_NV
        i_tail = int(np.argmin(np.abs(ts - MASK_TAIL_ANG)))
        p_top = G[i_tail, -1]
        Gt = np.zeros((nv_t, nu_t, 3))
        uv_t = np.full((nv_t, nu_t, 3), -9.0)
        free_t = np.zeros((nv_t, nu_t))
        Wt = np.zeros((nv_t, nu_t, len(h_skin.groups)))
        uc_i = h_skin.groups.index("UpperChest")
        for j in range(nv_t):
            v = j / float(nv_t - 1)
            z = p_top[2] - MASK_TAIL_LEN * v
            wd = lerp(MASK_TAIL_W[0], MASK_TAIL_W[1], v)
            cx = p_top[0] + MASK_TAIL_DRIFT_X * math.sin(v * math.pi * 0.7)
            for i, ux in enumerate(np.linspace(-0.5, 0.5, nu_t)):
                x = cx + float(ux) * wd
                z_pt = z - MASK_TAIL_POINT_D * (1.0 - abs(float(ux)) * 2.0) * (j == nv_t - 1)
                h_b = bvh_b.ray_cast(Vector((x, RAY_FRONT_Y, z_pt)), Vector((0.0, 1.0, 0.0)), RAY_FRONT_LEN)
                h_s = bvh_s.ray_cast(Vector((x, RAY_FRONT_Y, z_pt)), Vector((0.0, 1.0, 0.0)), RAY_FRONT_LEN)
                clr = MASK_TAIL_CLEAR + MASK_TAIL_FLARE * v
                if h_b[0] is not None or h_s[0] is not None:
                    y_surf = min(h_b[0].y if h_b[0] is not None else 9.0, h_s[0].y if h_s[0] is not None else 9.0)
                    y_ = y_surf - clr
                else:
                    y_ = p_top[1] - clr * v
                pt = np.array((x, y_ - MASK_TAIL_ARCH * math.sin(v * math.pi), z_pt))
                for bvh_c, V_c, T_c, N_c in ((bvh_b, G_bod, bodice.cl.T, N_bod), (bvh_s, h_skin.P0, h_skin.T, N_s)):
                    loc, _, fi, _ = bvh_c.find_nearest(Vector(pt), MASK_SKIN_SEARCH)
                    if loc is not None:
                        tri = T_c[fi]
                        nn = unit((N_c[tri] * bf.bary_of(V_c, tri, np.array(loc))[:, None]).sum(0))
                        d_c = float((pt - np.array(loc)) @ nn)
                        if d_c < clr:
                            pt += nn * (clr - d_c)
                Gt[j, i] = pt
                free_t[j, i] = float(sst(MASK_TAIL_FREE_RAMP[0], MASK_TAIL_FREE_RAMP[1], v))
                w_uc = float(sst(MASK_TAIL_WEIGHT_RAMP[0], MASK_TAIL_WEIGHT_RAMP[1], v))
                Wt[j, i, nk_i] = 1.0 - w_uc
                Wt[j, i, uc_i] = w_uc
                if j >= nv_t - 2 or i in (0, 1, nu_t - 2, nu_t - 1):
                    uv_t[j, i] = (v * MASK_TAIL_LEN / ac.VINE_U, 0.5 + float(ux), 0.0)
        Vt = Gt.reshape(-1, 3)
        faces_t = [
            (q, RIBETE if (min(k // nu_t for k in q) >= nv_t - 2 or min(k % nu_t for k in q) == 0 or max(k % nu_t for k in q) == nu_t - 1) else SASH)
            for q, _ in gr.grid_faces(nv_t, nu_t, SASH, closed=False)
        ]
        faces_t = ac.gr_outward(faces_t, Vt, np.tile(unit(np.array((0.25, -0.95, 0.15))), (len(Vt), 1)))
        car.put(Vt, faces_t, Wt.reshape(-1, len(h_skin.groups)), free=free_t.ravel(), uv=uv_t.reshape(-1, 3))
        return

    # mode == "long": wrapped collar round the neck base + long front tail
    nu, nv = 36, 10
    ts = np.linspace(-math.pi, math.pi, nu, endpoint=False)
    G = np.zeros((nu, nv, 3))
    uv = np.full((nu, nv, 3), -9.0)
    for i, t in enumerate(ts):
        dv = Vector((math.sin(t), -math.cos(t), 0.0))
        for k, v in enumerate(np.linspace(0.0, 1.0, nv)):
            z = lerp(SCARF_COLLAR_Z[1], SCARF_COLLAR_Z[0], v)
            h_s = bvh_s.ray_cast(Vector((nk_c[0], nk_c[1], z)) + dv * 0.25, -dv, 0.26)
            h_b = bvh_b.ray_cast(Vector((nk_c[0], nk_c[1], z)) + dv * 0.25, -dv, 0.26)
            r_ = max(0.25 - h_s[3] if h_s[0] is not None else 0.0, 0.25 - h_b[3] if h_b[0] is not None else 0.0, 0.055)
            fold = 0.0022 * math.sin(3.0 * math.pi * v)
            G[i, k] = (nk_c[0] + (r_ + SCARF_COLLAR_EASE + fold) * dv.x, nk_c[1] + (r_ + SCARF_COLLAR_EASE + fold) * dv.y, z)
    for k_pair, row_pair in (((0, 1), G[:, 0]), ((nv - 2, nv - 1), G[:, -1])):
        arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(np.vstack([row_pair, row_pair[:1]]), axis=0), axis=1))])
        per = float(max(1, round(arc[-1] / ac.VINE_U)))
        for i in range(nu):
            for k_idx, k in enumerate(k_pair):
                uv[i, k] = (float(arc[i] / max(arc[-1], 1e-4) * per), float(k_idx), per)
    N = gu.grid_normals(np.concatenate([G[-1:], G, G[:1]]))[1:-1]
    if ((G - np.array((nk_c[0], nk_c[1], 1.40))) * N).sum() < 0:
        N = -N
    V_f = G.reshape(-1, 3)
    faces = [(q, RIBETE if (min(idx_ % nv for idx_ in q) == 0 or max(idx_ % nv for idx_ in q) == nv - 1) else SASH)
             for q, _ in gr.grid_faces(nu, nv, SASH, closed=True)]
    car.put(V_f, ac.gr_outward(faces, V_f, N.reshape(-1, 3)), gr.nearest_w(skin, V_f), uv=uv.reshape(-1, 3))
    tail_len, tail_z0, tail_x = SCARF_TAIL_LEN, SCARF_COLLAR_Z[0] + 0.004, 0.054

    # Hanging front scarf tail (+X left collarbone draping over bust)
    nu_t, nv_t = 6, 16
    Gt = np.zeros((nv_t, nu_t, 3))
    uv_t = np.full((nv_t, nu_t, 3), -9.0)
    free_t = np.zeros((nv_t, nu_t))
    for j in range(nv_t):
        v = j / float(nv_t - 1)
        z = tail_z0 - tail_len * v
        wd = lerp(SCARF_TAIL_W[0], SCARF_TAIL_W[1], v)
        cx = tail_x + 0.012 * math.sin(v * math.pi * 0.7)
        for i, ux in enumerate(np.linspace(-0.5, 0.5, nu_t)):
            x = cx + ux * wd
            h_b = bvh_b.ray_cast(Vector((x, -0.45, z)), Vector((0.0, 1.0, 0.0)), 0.70)
            h_s = bvh_s.ray_cast(Vector((x, -0.45, z)), Vector((0.0, 1.0, 0.0)), 0.70)
            y_surf = min(h_b[0].y if h_b[0] is not None else 0.0, h_s[0].y if h_s[0] is not None else 0.0)
            y_ = (y_surf - 0.0065 - 0.008 * v) if (h_b[0] is not None or h_s[0] is not None) else (-0.11 - 0.01 * v)
            Gt[j, i] = (x, y_ - 0.0015 * math.sin(v * math.pi), z - 0.008 * (1.0 - abs(ux) * 2.0) * (j == nv_t - 1))
            free_t[j, i] = float(sst(0.10, 1.0, v))
            if j >= nv_t - 2 or i in (0, 1, nu_t - 2, nu_t - 1):
                uv_t[j, i] = (v * tail_len / ac.VINE_U, 0.5 + ux, 0.0)
    Vt = Gt.reshape(-1, 3)
    faces_t = [(q, RIBETE if (min(k // nu_t for k in q) >= nv_t - 2 or min(k % nu_t for k in q) == 0 or max(k % nu_t for k in q) == nu_t - 1) else SASH)
               for q, _ in gr.grid_faces(nv_t, nu_t, SASH, closed=False)]
    faces_t = ac.gr_outward(faces_t, Vt, np.tile(np.array((0.0, -1.0, 0.0)), (len(Vt), 1)))
    car.put(Vt, faces_t, gr.nearest_w(skin, Vt), free=free_t.ravel(), uv=uv_t.reshape(-1, 3))


def chest(C, body, rig, skin, keys, cfg=None):
    """Build arquera_poco_pecho_f across the 6 tops, sleeves, capes, leaf gorget & scarves."""
    ac._HUMAN[0] = False
    cfg = cfg or variant_chest(0)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    top = cfg["top"]

    def fine_fn(G):
        m = np.zeros(len(G), bool)
        if top in ("halter", "wrap", "laced"):
            m |= (G[:, 2] > 1.20) & (G[:, 2] < 1.39) & (np.abs(G[:, 0]) < 0.085)
        if top == "halter":
            m |= (G[:, 1] > C.M["hipf"] * -1.0) & (G[:, 2] > 1.01) & (G[:, 2] < 1.37) & (np.abs(G[:, 0]) < 0.08)
        if top == "wrap":
            m |= (G[:, 2] > 0.99) & (G[:, 2] < 1.14) & (np.abs(G[:, 0]) > 0.06)
        if top == "laced":
            m |= G[:, 2] < 0.94
        if top in ("off_crop", "knot_crop"):
            m |= (G[:, 2] > 1.10) & (G[:, 2] < 1.24)
        if top == "body":
            m |= G[:, 2] < 1.08
        return m

    if top in ("halter", "wrap", "laced"):
        closed_ref = cj.layer(
            skin, C, cut_bodice(C, dict(cfg, _closed=True)), BODICE_EASE, NP,
            torso=True, split=False, trim=0, mats=(LINEN, LINEN), extra=bodice_folds(C, cfg), fine=fine_fn,
        )
        bodice = PocoBodiceLayer(
            skin, C.M, cut_bodice(C, cfg), BODICE_EASE,
            torso=True, split=False, trim=0, mats=(LINEN, LINEN),
            extra=bodice_folds(C, cfg), fine=fine_fn,
            top=top, hipf=C.M["hipf"], closed_ref=closed_ref,
        )
        bodice.shape(skin.P0, NP)
    else:
        bodice = cj.layer(
            skin, C, cut_bodice(C, cfg), BODICE_EASE, NP,
            torso=True, split=False, trim=0, mats=(LINEN, LINEN), extra=bodice_folds(C, cfg), fine=fine_fn,
        )
    bodice.wall_mat = LINEN

    decos = []
    # Wide embroidered vine trim on every edge (collar, keyhole, waist windows, crop/body hem, armholes)
    def keep_bodice_trim(pts):
        if top in ("laced", "halter", "wrap") and pts[:, 2].max() < 0.96:
            return False  # laced uses tunic_vine_band; halter/wrap tuck inside skirt/sash
        if len(pts) < 6:
            return False
        return True

    ed = vine_edging(bodice, TRIM_W, keep_fn=keep_bodice_trim, step=0.005, t=TRIM_T, keyhole_w=KEYHOLE_TRIM_W)
    if ed is not None:
        decos.append(ed)

    if top == "laced":
        decos.append(ac.tunic_vine_band(bodice, C))
        lace_car = gr.Car(ghost, skin.warm < 0.5)
        side_lacing(lace_car, skin, C, bodice)
        if lace_car.V:
            decos.append(lace_car.bind())

    if top == "wrap":
        decos.append(wrap_cross_bands(C, bodice))

    if top == "knot_crop":
        knot_car = gr.Car(ghost, skin.warm < 0.5)
        knot_crop_tie(knot_car, skin, C, bodice)
        if knot_car.V:
            decos.append(knot_car.bind())

    if cfg["sleeves"] == "gauze":
        slv_car = gr.Car(ghost)
        gauze_sleeves(slv_car, skin, C)
        if slv_car.V:
            decos.append(slv_car.bind())

    is_veil = cfg["cape"] == "veil"
    keep_cape = (skin.warm < 0.5) & ((skin.P0[:, 2] > VEIL_BUM_KEEP_Z) if is_veil else (skin.wleg < 0.5))
    cape_car = gr.Car(ghost, keep_cape)
    cape_car.clear, cape_car.rounds = VEIL_CLEAR if is_veil else 0.008, 10
    if cfg["cape"] == "one_shoulder":
        one_shoulder_cape(cape_car, skin, C, body, rig, bodice)
    elif is_veil:
        veil_cape(cape_car, skin, C, body, rig, bodice)
    if cfg.get("gorget") and top == "laced":
        leaf_gorget(cape_car, skin, C, body, rig, bodice)
    if cape_car.V:
        decos.append(cape_car.bind())

    layers = [bodice, ghost]
    keys = _chest_keys(body, keys, cfg)
    if cfg.get("scarf", "none") != "none":
        if cfg["scarf"] == "mask":
            mask_skin = _head_skin(body, skin, include_body=True)
            mask_ghost = _MaskGhost(mask_skin)
            layers.append(mask_ghost)
            scf_car = gr.Car(mask_ghost)
            scf_car.clear, scf_car.rounds = MASK_CLEAR, 4
            neck_scarf(scf_car, mask_skin, C, body, rig, bodice, cfg["scarf"], head_skin=mask_skin)
        else:
            scf_car = gr.Car(ghost)
            scf_car.clear = 0.004
            neck_scarf(scf_car, skin, C, body, rig, bodice, cfg["scarf"])
        if scf_car.V:
            decos.append(scf_car.bind())

    ob = piece("chest", body, rig, skin, layers, decos, keys, cfg=cfg)
    if top in ("laced", "body"):
        ac.rigid_hips(ob)
    if top == "laced" and at.FREE_ATTR in ob.data.color_attributes:
        me = ob.data
        ca = me.color_attributes[at.FREE_ATTR]
        V0 = np.array([v.co for v in me.vertices])
        free_t = sst(0.948, 0.870, V0[:, 2]) * 0.65
        old = np.array([d.color[0] for d in ca.data])
        merged = np.maximum(old, free_t)
        cols = np.column_stack([merged, merged, merged, np.ones(len(merged))]).ravel()
        ca.data.foreach_set("color", cols)
    return ob


# ------------------------------------------------------------------ brazales (Hands): leaf bracers + brass leaf clasp

def arms(C, body, rig, skin, keys, cfg=None):
    """Build arquera_poco_brazales_f: leather bracers with embroidered cuff rim, tooled leaf, brass leaf clasp & lacing."""
    ac._HUMAN[0] = False
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    E, H = C.B["LowerArm"], C.B["Hand"]
    cut = dict(s0=BRACER_S0, s1=BRACER_S1, zig=(4, BRACER_ZIG, "pico"))
    L = cj.layer(skin, C, cj.cut_arm(C, cut), BRACER_EASE, NP, mats=(LEA, LEA2), sharp=True)
    L.wall_mat = LEA2
    D = cj.edging(L, ac.BRACER_CUFF_W, RIBETE, step=0.006, t=ac.BRACER_CUFF_T)
    add_vine_uv(D, ac.BRACER_CUFF_W)
    car = gr.Car(ghost, skin.warm > 0.25)

    phis = np.linspace(-math.pi, math.pi, 32, endpoint=False)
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

        # Green-patinated brass leaf clasp centered on the outer tooled leaf (matches sketch)
        p_cl = Gl_top[n_lf // 2, 2]
        n_cl = unit(np.array((0.0, math.sin(ac.BRACER_LEAF_PHI), math.cos(ac.BRACER_LEAF_PHI))))
        clasp = ac.leaf_clasp_solid(HOJA, length=ac.LEAF_CLASP_LEN * BRACER_CLASP_SCALE, half_w=ac.LEAF_CLASP_W * BRACER_CLASP_SCALE)
        W_cl = ac.sleeve_weights(skin, C, p_cl[None], side)[0]
        ac.solid(car, ac.at_frame(clasp, ac.frame_at(n_cl, up=(side, 0.0, 0.0)), p_cl + n_cl * 0.0008), W_cl, p_cl)

        # Crossed cream lacing + brass eyelets along inner seam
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
                car.put(Vt, ac.gr_outward([(q, CORD) for q in Ft], Vt, out_t), ac.sleeve_weights(skin, C, Vt, side))

    return piece("arms", body, rig, skin, [L, ghost], [D, car.bind()], keys, cfg=cfg)


# ------------------------------------------------------------------ piernas (Legs): shorts, 4 skirts, cloth sash, tassels, tabard

def _poco_hang(C, skin, layer, hm, S, single_layer=False):
    """Hanging skirt/panel/strip/tabard with embroidered cream vine trim (RIBETE) on hem & side edges."""
    if single_layer:
        # Clean single-layer gauze sheet (no inner wall -> zero double-alpha sorting)
        nu, nv = S["nu"], S["nv"]
        F0 = cj.sheet(C, skin, layer, hm, dict(S, folds=(1.0, 0.0), mats=(S["mat"], S["mat"]), band=(0, 0), bottom=0.30))
        V = F0.V.reshape(nv, nu, 3)
        band_w = ac.VINE_V
        for i in range(nu):
            L = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(V[:, i], axis=0), axis=1))])
            q = np.concatenate([np.linspace(0.0, max(0.01, L[-1] - band_w), nv - 1), [L[-1]]])
            V[:, i] = np.stack([np.interp(q, L, V[:, i, k]) for k in range(3)], 1)
        ax = np.array((hm[0][0], hm[0][1], 0.0))
        n = V - ax
        n[..., 2] = 0.0
        n /= np.maximum(np.linalg.norm(n, axis=2), 1e-9)[..., None]
        t = np.unwrap(np.arctan2(n[..., 0], -n[..., 1]), axis=1)
        drop = S.get("top_ref", S["top"]) - V[..., 2]
        f, dep, ph = S["fold"]
        V = V + n * (dep * sst(0.015, 0.34, drop) * (0.5 + 0.5 * np.sin(f * t + ph)) ** 1.4)[..., None]
        G = np.transpose(V, (1, 0, 2))
        N = gu.grid_normals(G)
        if (N * np.transpose(n, (1, 0, 2))).sum() < 0:
            N = -N
        Vs = G.reshape(-1, 3)
        faces = []
        for q, m in gr.grid_faces(nu, nv, S["mat"], closed=False):
            j_min = min(k % nv for k in q)
            i_min = min(k // nv for k in q)
            i_max = max(k // nv for k in q)
            edge = (j_min >= nv - 2) or (S.get("bind_sides", True) and (i_min == 0 or i_max >= nu - 1))
            faces.append((q, RIBETE if edge else m))
        faces = ac.gr_outward(faces, Vs, N.reshape(-1, 3))
        uv = np.full((nu * nv, 3), -9.0)
        hem_pts = G[:, -1]
        arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(hem_pts, axis=0), axis=1))]) / ac.VINE_U
        uv[np.arange(nu) * nv + nv - 1] = np.stack([arc, np.zeros(nu), np.zeros(nu)], 1)
        uv[np.arange(nu) * nv + nv - 2] = np.stack([arc, np.ones(nu), np.zeros(nu)], 1)
        T = np.arange(nv * nu).reshape(nv, nu).T.ravel()
        shell0, fr = F0.shell, np.asarray(F0.free)
        F0.V, F0.uv, F0.free = Vs, uv, fr[T]
        F0.tri, F0.bary, F0.p0 = F0.tri[T], F0.bary[T], F0.p0[T]
        inv = np.empty(nu * nv, int)
        inv[T] = np.arange(nu * nv)
        T_ = np.arctan2(V[..., 0], -(V[..., 1] - ax[1])).ravel()
        hip_joint = min(C.B["UpperLeg"][2], S.get("top_ref", S["top"]) - 0.025)
        ramp = sst(0.0, 0.11, hip_joint - V[..., 2].ravel())
        share = lerp(1.0, cj.FOLLOW[1], (1.0 - np.cos(T_)) / 2.0) * ramp
        left = sst(-0.50, 0.50, np.sin(T_))
        gi = [skin.groups.index(g) for g in ("Hips", "LeftUpperLeg", "RightUpperLeg")]
        def weights(A):
            W = A[inv] * (1.0 - ramp)[:, None]
            for g_i, w_ in zip(gi, (ramp - share, share * left, share * (1.0 - left))):
                W[:, g_i] += w_
            return W[T]
        F0.W = weights
        F0.shell = lambda P, G_: shell0(P, G_)[T]
        F0.v = [0] * len(Vs)
        F0.f = [(tuple(q), m, tuple(q), True) for q, m in faces]
        return F0

    F = ac.hang(C, skin, layer, hm, dict(S, vine=True))
    # Upgrade side borders from CORD to RIBETE with vine UVs along side columns
    nu, nv = S["nu"], S["nv"]
    Vs = F.V
    new_f = []
    for q, m, ref, s in F.f:
        if m == CORD:
            m = RIBETE
        new_f.append((q, m, ref, s))
    F.f = new_f
    if S.get("bind_sides", True):
        for i_s in (0, 1, nu - 2, nu - 1):
            pts = np.array([Vs[i_s * nv + j] for j in range(nv)])
            arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]) / ac.VINE_U
            for j in range(nv - 1):
                F.uv[i_s * nv + j] = (arc[j], float(i_s % 2), 0.0)
    return F


def build_skirt(C, skin, shorts, hm, skirt_kind):
    """Build one of the four Uncommon skirts (two_layer, panels, strips, mini)."""
    sheets = []
    two = 2.0 * math.pi

    if skirt_kind == "two_layer":
        # Back layer: long leaf tail to mid-calf behind shorts
        a_b, b_b = SKIRT_TWO_BACK_SPAN
        def back_hem(t):
            u = np.clip((t - a_b) / max(b_b - a_b, 1e-4), 0.0, 1.0)
            arch = lerp(SKIRT_TWO_BACK_SIDE_Z, SKIRT_TWO_BACK_Z, math.sin(math.pi * u) ** 0.75)
            return arch - SKIRT_TWO_BACK_DROP * float(cj.tooth(u * 3.0, "pico"))

        sheets.append(_poco_hang(C, skin, shorts, hm, dict(
            span=lambda v: (a_b + 0.05 * v, b_b - 0.05 * v),
            top=SKIRT_TOP, top_ref=SKIRT_TOP,
            hem=back_hem, nu=32, nv=20, inner=2,
            ease=(0.0036, 0.0088), flare=0.14,
            fold=(8, 0.015, 0.3), mat=LINEN2, bind_sides=True,
        )))
        # Front/wrap short mini of leaf panels over back layer (>= 4 mm radial step at overlap)
        front_spans = (
            (-0.92, 0.92, 0.0062, 0.0145),
            (0.68, 1.98, 0.0054, 0.0120),
            (two - 1.98, two - 0.68, 0.0054, 0.0120),
        )
        for k, (a, b, e0, e1) in enumerate(front_spans):
            span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
            sheets.append(_poco_hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP + 0.0004, top_ref=SKIRT_TOP,
                hem=ac.leaf_panel_hem(a + 0.04, b - 0.04, SKIRT_TWO_FRONT_Z, SKIRT_TWO_FRONT_DROP, points=3 if k == 0 else 2),
                nu=24, nv=10, inner=2, ease=(e0, e1), flare=0.15,
                fold=(10, 0.012, 0.4 * k), mat=LINEN, bind_sides=True,
            )))
        return sheets

    if skirt_kind == "panels":
        # 5 alternating leaf panels around the hips (shows shorts cleanly at seams)
        for k, (a, b) in enumerate(SKIRT_PANEL_SPANS):
            span = lambda v, a=a, b=b: (a + 0.05 * v, b - 0.05 * v)  # noqa: E731
            z_off = 0.010 * (k % 2)
            mat_p = LINEN if k % 2 else LINEN2
            sheets.append(_poco_hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP + (0.0003 if k % 2 else 0.0), top_ref=SKIRT_TOP,
                hem=ac.leaf_panel_hem(a + 0.05, b - 0.05, SKIRT_PANEL_Z + z_off, SKIRT_PANEL_DROP, points=1),
                nu=18, nv=10, inner=2, ease=(0.0050 + 0.0012 * (k % 2), 0.0115 + 0.0020 * (k % 2)),
                flare=0.12, fold=(8, 0.009, 0.5 * k), mat=mat_p, bind_sides=True,
            )))
        return sheets

    if skirt_kind == "strips":
        # 6 narrow semi-transparent gauze strips to knee/calf, hips open high
        for k, tc in enumerate(SKIRT_STRIP_CENTERS):
            a, b = tc - SKIRT_STRIP_HALF, tc + SKIRT_STRIP_HALF
            z_tip = SKIRT_STRIP_Z + SKIRT_STRIP_SIDE_LIFT * (abs(math.sin(tc)) ** 1.4)
            span = lambda v, a=a, b=b: (a + 0.02 * v, b - 0.02 * v)  # noqa: E731
            sheets.append(_poco_hang(C, skin, shorts, hm, dict(
                span=span, top=SKIRT_TOP, top_ref=SKIRT_TOP,
                hem=ac.leaf_panel_hem(a + 0.02, b - 0.02, z_tip, 0.036, points=1),
                nu=11, nv=16, inner=0, ease=(0.0072, 0.0125), flare=0.10,
                fold=(6, 0.006, 0.3 * k), mat=GAUZE, bind_sides=True,
            ), single_layer=True))
        return sheets

    # skirt_kind == "mini": overlapping leaf mini skirt upgraded with vine trim on every edge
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
        sheets.append(_poco_hang(C, skin, shorts, hm, dict(
            span=span, top=SKIRT_TOP, top_ref=SKIRT_TOP,
            hem=ac.leaf_panel_hem(a + 0.04, b - 0.04, SKIRT_MINI_Z, SKIRT_MINI_DROP, points=2),
            nu=22, nv=9, inner=2, ease=(e0, e1), flare=0.11,
            fold=(10, 0.011, 0.4 * k), mat=LINEN2, bind_sides=True,
        )))
    for k, (a, b, e0, e1) in enumerate(over_spans):
        span = lambda v, a=a, b=b: (a + 0.04 * v, b - 0.04 * v)  # noqa: E731
        sheets.append(_poco_hang(C, skin, shorts, hm, dict(
            span=span, top=SKIRT_TOP + 0.0004, top_ref=SKIRT_TOP,
            hem=ac.leaf_panel_hem(a + 0.04, b - 0.04, SKIRT_MINI_Z + 0.008, SKIRT_MINI_DROP, points=2),
            nu=22, nv=9, inner=2, ease=(e0, e1), flare=0.13,
            fold=(10, 0.012, 0.4 * k + 0.7), mat=LINEN, bind_sides=True,
        )))
    return sheets


def cloth_sash(car, C, skin, shorts, hm, sk_sheets, has_sash):
    """Soft wrapped cloth hip sash with knot & hanging tails (or slim cloth waistband when sash=False)."""
    ax = hm[0]
    Wh = ac.group_w(skin, Hips=1.0)

    if not has_sash:
        # Slim woven cloth waistband + front brass leaf clasp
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
        faces = [(q, RIBETE if (min(idx_ % 4 for idx_ in q) == 1) else LINEN2)
                 for q, _ in gr.grid_faces(nu, 4, LINEN2, closed=True)]
        car.put(Vf, ac.gr_outward(faces, Vf, np.array((ax[0], ax[1], SKIRT_TOP))),
                np.tile(Wh, (len(Vf), 1)), uv=uv.reshape(-1, 3))
        # Front brass leaf clasp
        r_f = ac.hang_radius(hm, 0.0, SKIRT_TOP) + 0.0135
        pf = np.array((ax[0], ax[1] - r_f, SKIRT_TOP))
        ac.solid(car, ac.at_frame(ac.twin_leaf_buckle(HOJA, w=0.036, h=0.026), ac.frame_at((0.0, -1.0, 0.0)), pf), Wh, pf)
        return

    # Soft wrapped cloth sash (SASH + RIBETE edges)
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
            # Soft wrapped cloth pleats + tucked top/bottom edge
            tuck = -0.0035 if k in (0, nv - 1) else 0.0
            pleat = 0.0022 * math.sin(3.0 * math.pi * v + 1.2 * math.sin(2.0 * t))
            r_ = r_sk + SASH_EASE + pleat + tuck
            V[i, k] = (ax[0] + r_ * dv[0], ax[1] + r_ * dv[1], z)
            if k in (0, 1, nv - 2, nv - 1):
                uv[i, k] = (i / float(nu) * per, float(k % 2), per)
    Vf = V.reshape(-1, 3)
    faces = []
    for q, m in gr.grid_faces(nu, nv, SASH, closed=True):
        j_min = min(idx_ % nv for idx_ in q)
        j_max = max(idx_ % nv for idx_ in q)
        edge = (j_min <= 1) or (j_max >= nv - 2)
        faces.append((q, RIBETE if edge else m))
    car.put(Vf, ac.gr_outward(faces, Vf, np.array((ax[0], ax[1], SASH_Z))),
            np.tile(Wh, (len(Vf), 1)), uv=uv.reshape(-1, 3))

    # Front brass leaf clasp on sash
    r_f = ac.hang_radius(hm, 0.0, SASH_Z) + SASH_EASE + 0.0024
    pf = np.array((ax[0], ax[1] - r_f, SASH_Z))
    ac.solid(car, ac.at_frame(ac.twin_leaf_buckle(HOJA, w=0.042, h=0.030), ac.frame_at((0.0, -1.0, 0.0)), pf), Wh, pf)

    # Sculpted cloth knot on left hip (+X)
    rk = ac.hang_radius(hm, SASH_KNOT_T, SASH_Z) + SASH_EASE + 0.006
    dk = np.array((math.sin(SASH_KNOT_T), -math.cos(SASH_KNOT_T), 0.0))
    pk = np.array((ax[0], ax[1], SASH_Z)) + dk * rk
    kv, kf = gr.ico(pk, 0.018, 2)
    B_k = ac.frame_at(dk)
    kv_local = (kv - pk) @ B_k
    kv = pk + (kv_local * np.array((1.35, 1.05, 0.72))) @ B_k.T
    car.knob(pk, kv, ac.gr_outward([(q, SASH) for q in kf], kv, pk), Wh)

    # Two hanging cloth sash tails with embroidered vine trim & libre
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
    for dt_k, ln_t, lean, dr_off in ((-0.06, SASH_TAIL_LENS[0], 0.05, 0.011), (0.07, SASH_TAIL_LENS[1], -0.06, 0.005)):
        nu_t, nv_t = 6, 16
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
                pt_z = z - 0.010 * (1.0 - abs(ux) * 2.0) * (j == nv_t - 1)
                Gt[j, i] = (ax[0] + r_ * d_v.x, ax[1] + r_ * d_v.y, pt_z)
                free_t[j, i] = float(sst(0.08, 1.0, v))
                w_leg = 0.55 * float(sst(0.08, 0.55, v))
                Wt[j, i, hp_i] = 1.0 - w_leg
                Wt[j, i, lu_i] = w_leg
                if j >= nv_t - 2 or i in (0, nu_t - 1):
                    uv_t[j, i] = (v * ln_t / ac.VINE_U, 0.5 + ux, 0.0)
        Vt = Gt.reshape(-1, 3)
        out_t = Vt - np.array((ax[0], ax[1], 0.0))
        out_t[:, 2] = 0.0
        faces_t = [(q, RIBETE if (min(k // nu_t for k in q) >= nv_t - 2 or min(k % nu_t for k in q) == 0 or max(k % nu_t for k in q) == nu_t - 1) else SASH)
                   for q, _ in gr.grid_faces(nv_t, nu_t, SASH, closed=False)]
        car.put(Vt, ac.gr_outward(faces_t, Vt, out_t), Wt.reshape(-1, len(skin.groups)),
                free=free_t.ravel(), uv=uv_t.reshape(-1, 3))


def skirt_tassels(car, C, skin, hm, sk_sheets, skirt_kind):
    """Hanging cord & brush tassels attached to skirt panel tips (or left hip sash)."""
    ax = hm[0]
    lu_i, ru_i, hp_i = (skin.groups.index(n) for n in ("LeftUpperLeg", "RightUpperLeg", "Hips"))
    anchors = []
    if skirt_kind in ("panels", "mini"):
        for sh in sk_sheets:
            # Find bottom-most vertex of each panel (leaf tip)
            idx_tip = int(np.argmin(sh.V[:, 2]))
            anchors.append((sh.V[idx_tip], sh.W(np.tile(ac.group_w(skin, Hips=1.0), (len(sh.V), 1)))[idx_tip] if callable(sh.W) else ac.group_w(skin, Hips=1.0)))
    else:
        for dt in (-0.10, 0.10):
            t = SASH_KNOT_T + dt
            r = ac.hang_radius(hm, t, SASH_Z - 0.02) + SASH_EASE + 0.008
            p = np.array((ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), SASH_Z - 0.02))
            w = ac.group_w(skin, Hips=0.5, LeftUpperLeg=0.5)
            anchors.append((p, w))

    for p_top, W_top in anchors:
        n_seg = 8
        pts = np.array([p_top + np.array((0.0, 0.0, -TASSEL_LEN * (k / float(n_seg - 1)))) for k in range(n_seg)])
        pts[1:, :2] += (p_top[:2] - ax) * 0.04
        def r_fn(u):
            return 0.0018 if u < 0.45 else lerp(TASSEL_BRUSH_R[0], TASSEL_BRUSH_R[1], (u - 0.45) / 0.55)
        Vt, Ft, out_t = gr.tube(pts, r_fn, 8, cap=True)
        us = np.repeat(np.linspace(0.0, 1.0, n_seg), 8)
        free_t = sst(0.10, 1.0, us)
        car.put(Vt, ac.gr_outward([(q, CORD) for q in Ft], Vt, out_t), np.tile(W_top, (len(Vt), 1)), free=free_t)
        # Small brass bead cap at tassel top
        bead = ac.stack([(0.0, ac.ngon(0.0036, 8)), (0.004, ac.ngon(0.0028, 8))], HOJA)
        ac.solid(car, ac.at_frame(bead, np.eye(3), p_top + np.array((0.0, 0.0, -0.015))), W_top, p_top)


def front_tabard(C, skin, shorts, hm):
    """Long front cloth tabard over the mini/panels with wide vine border & center vine stripe."""
    a, b = -TABARD_HALF_ANG, TABARD_HALF_ANG
    def tab_hem(t):
        u = np.clip((t - a) / (b - a), 0.0, 1.0)
        return TABARD_BOT_Z + TABARD_TIP_DROP * abs(2.0 * u - 1.0) ** 1.1

    F = _poco_hang(C, skin, shorts, hm, dict(
        span=lambda v: (a + 0.04 * v, b - 0.04 * v),
        top=TABARD_TOP_Z, top_ref=TABARD_TOP_Z,
        hem=tab_hem, nu=15, nv=20, inner=2,
        ease=TABARD_EASE, flare=0.14,
        fold=(6, 0.005, 0.0), mat=LINEN2, bind_sides=True,
    ))
    # Embroider central vertical vine strip down middle column
    nu, nv = 15, 20
    mid_c = nu // 2
    pts_m = np.array([F.V[mid_c * nv + j] for j in range(nv)])
    arc_m = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(pts_m, axis=0), axis=1))]) / ac.VINE_U
    new_f = []
    for q, m, ref, s in F.f:
        cols = [(k % (nu * nv)) // nv for k in q]
        if all(c in (mid_c - 1, mid_c, mid_c + 1) for c in cols) and max(cols) - min(cols) <= 1 and min(cols) == mid_c - 1:
            m = RIBETE
        new_f.append((q, m, ref, s))
    F.f = new_f
    for j in range(nv):
        F.uv[(mid_c - 1) * nv + j] = (arc_m[j], 0.0, 0.0)
        F.uv[mid_c * nv + j] = (arc_m[j], 1.0, 0.0)
    return F


def legs(C, body, rig, skin, keys, cfg=None):
    """Build arquera_poco_piernas_f: dark shorts, 4 skirt variants, cloth sash, tassels, tabard."""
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

    hm = cj.hang_map(C, skin, SKIRT_TOP, 0.30, shorts)
    sk_sheets = build_skirt(C, skin, shorts, hm, cfg["skirt"])
    if cfg.get("tabard") and cfg["skirt"] in ("mini", "panels"):
        sk_sheets.append(front_tabard(C, skin, shorts, hm))

    car = gr.Car(ghost, skin.warm < 0.5)
    cloth_sash(car, C, skin, shorts, hm, sk_sheets, cfg["sash"])
    if cfg.get("tassels"):
        skirt_tassels(car, C, skin, hm, sk_sheets, cfg["skirt"])

    decos = sk_sheets + ([car.bind()] if car.V else [])
    ob = piece("legs", body, rig, skin, [shorts, ghost], decos, keys, cfg=cfg)
    ac.rigid_hips(ob)
    return ob


# ------------------------------------------------------------------ botas (Feet): leather knee boots, cross-lacing, leaf cuff

def feet(C, body, rig, skin, keys, cfg=None):
    """Build arquera_poco_botas_f: leather knee boots with embroidered leaf cuff and front cross-lacing."""
    ac._HUMAN[0] = False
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
        cj.cut_legband(C, dict(z0=BOOT_CUFF_Z0, z1=BOOT_CUFF_Z1, zig0=BOOT_CUFF_ZIG)),
        BOOT_CUFF_EASE, NP, sharp=True, trim=0, mats=(LINEN2, LINEN2),
        extra=lambda G: 0.0032 * (1.0 - sst(BOOT_CUFF_Z0, BOOT_CUFF_Z1, G[:, 2])),
    )
    cuff.wall_mat = LINEN2
    cuff_trim = vine_edging(cuff, 0.0085, step=0.005, t=0.0018)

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

    # Boot last + front cross-lacing along shin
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
    lace_car = gr.Car(ghost, skin.wleg > 0.5)
    for side in (1, -1):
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
                lace_car.put(Vt, ac.gr_outward([(q, CORD) for q in Ft], Vt, out_t), gu.foot_weights(skin, Vt, side))

    decos = [D, car.bind()]
    if cuff_trim is not None:
        decos.append(cuff_trim)
    if lace_car.V:
        decos.append(lace_car.bind())
    return piece("feet", body, rig, skin, [shaft, cuff, ghost], decos, keys, cfg=cfg)


# ------------------------------------------------------------------ sitting drape ("Sentada") & finalize

def sit_drape(ob, body, rig, skin, C=None, cfg=None, is_chest=False):
    """Drape hanging skirt/tabard/sash tails onto lap & clear posed legs for back veil/cape/tunic."""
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

    y_front_knee = y_knee - ac.SIT_KNEE_FWD
    t0_all = np.arctan2(V0[:, 0] - ax[0], -(V0[:, 1] - ax[1]))
    V_tgt = V_posed.copy()
    lap_gap = ac.SIT_LAP_GAP + (0.008 if is_chest else 0.0)
    is_veil = is_chest and (cfg or BASE_CHEST).get("cape") == "veil"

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
        # Keep back veil/cape behind hips & above floor instead of pulling onto lap
        if is_veil and y0 > ax[1] + VEIL_SIT_BACK_Y:
            if p_back[2] < VEIL_SIT_MIN_Z + VEIL_SIT_BACK_PUSH:
                dz_low = max(0.0, (VEIL_SIT_MIN_Z + VEIL_SIT_BACK_PUSH) - p_back[2])
                p_back[1] += dz_low * VEIL_SIT_PUSH_Y_SHARE
                p_back[2] = max(p_back[2], VEIL_SIT_MIN_Z + VEIL_SIT_PUSH_Z_SHARE * dz_low)
            w_side = 0.0
        else:
            w_side = 1.0 - float(sst(ac.SIT_SIDE_SPAN[0], ac.SIT_SIDE_SPAN[1], abs(t0)))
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
            if y > y_knee - 0.05 and z > z_knee - 0.10 and abs(t0_all[i]) < 1.35 and not (is_veil and V0[i, 1] > ax[1] + VEIL_SIT_BACK_Y):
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
    if sit and slot == "legs":
        sit_drape(ob, body, rig, skin, C=C, cfg=cfg, is_chest=False)
    elif sit and slot == "chest":
        sit_drape(ob, body, rig, skin, C=C, cfg=cfg, is_chest=True)


# ------------------------------------------------------------------ sheets & QA checks

def variants_sheet(semillas_list=None, px=600, body=None, rig=None, obs=None, wig=None, bust_key=None):
    """Render 8 seed looks (front & 3/4) to arquera_poco_semillas[_bust].png."""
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
        obs = [bpy.data.objects["arquera_poco_%s_f" % NAMES[s]] for s in SLOTS]
    own_wig = wig is None
    if own_wig:
        wig = ac._wear_hair(body, rig)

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
        lbl_f = "s%d %s: %s %s %s" % (sd, tag_name, cfg_c["top"], cfg_c["sleeves"], cfg_c["cape"])
        lbl_q = "%s%s%s" % (cfg_l["skirt"], " +fajin" if cfg_l["sash"] else "", " +tab" if cfg_l["tabard"] else "")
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
    if own_wig:
        wig.remove()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)

    rows = [
        [t[0], t[2]] + ([tiles[k + 1][0], tiles[k + 1][2]] if k + 1 < len(tiles) else [])
        for k, t in list(enumerate(tiles))[::2]
    ]
    out_path = os.path.join(SHEET_DIR, "arquera_poco_semillas%s.png" % suffix)
    pg.stitch(rows, out_path)
    print("semillas ->", out_path)
    return out_path


def shots(body, rig, obs, which=None, px=600, semillas=None, bust_sem=None):
    """Render QA tiles, base sheet `arquera_poco.png` (front, 3/4, back, sitting), & seed sheets (b35 + b100)."""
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
        ap.tile(rig, rz, label, path, pivot * H, ortho * H)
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
        pv, oz = dict(pecho=(0.70, 0.52), brazales=(0.56, 0.40), piernas=(0.40, 0.62), botas=(0.16, 0.38))[n]
        for tag, rz in (("f", 20), ("e", 160)):
            shot("r_%s_%s" % (n, tag), "abajo", rz + 50 * (n == "brazales"), pv, oz, only=(n,), bare=True)

    if not which and all(x is not None for x in (p_front, p_34, p_back, p_sit)):
        base_sheet = os.path.join(SHEET_DIR, "arquera_poco.png")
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
    """Measure skin pokes across body presets, bust 100 + Hips_Wide, face shape keys, and nipple coverage."""
    ac.measure(body, rig, skin, obs, C)
    ch = next((o for o in obs if "pecho" in o.name), None)
    if ch is None:
        return
    # Combined bust 100 + Hips_Wide check (especially for back veil clearance)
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
    # Head/face skin poke check across every face shape key
    head_skin = _head_skin(body, skin, include_body=False)
    k_names = [kb.name for kb in body.data.shape_keys.key_blocks[1:]] if body.data.shape_keys else []
    face_keys = [n for n in k_names if not n.startswith(cj.NO_KEYS) and n.startswith(FACE_KEY_PREFIXES)]
    if ch.data.shape_keys:
        own_face_keys = [n for n in face_keys if n in ch.data.shape_keys.key_blocks]
        for fk in own_face_keys:
            cl.set_keys([body, ch], {fk: 1.0})
            pg.reset_pose(rig)
            P["abajo"](rig, 1.0)
            bpy.context.view_layer.update()
            bad, worst = cl.inside(body, head_skin, ch)
            print("  CARA %-14s abajo  pecho %d/%.1f" % (fk, bad, worst))
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


# ------------------------------------------------------------------ 2K Unity texture & FBX export

def export_maps():
    """Export 2K grey maps for linen, cape, gauze (with alpha), and sash, plus coloured rank-kept maps."""
    tex = os.path.join(GAME, "texturas")
    os.makedirs(pp.MAPS, exist_ok=True)
    os.makedirs(tex, exist_ok=True)
    _MAT_CFG[0] = None
    M = mats()

    def put(src_maps, dst_name):
        for q, path in src_maps.items():
            shutil.copyfile(bpy.path.abspath(path), os.path.join(tex, "%s_%s.png" % (dst_name, q)))

    fine_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=6.5, nor=1.5, mix=0.45, grain=3.2, rough=(0.64, 0.92), col=GREY)
    cape_cfg = dict(at.DECOR_BORDE, emit=0.0, src="rough_linen", rep=5.8, nor=1.6, mix=0.48, grain=3.5, rough=(0.66, 0.94), col=GREY)

    g_lin = pp.unity_maps(PLAIN[LINEN] + "_gris", fine_cfg)
    for slot_i in (LINEN, LINEN2, SHORTS):
        put(g_lin, PLAIN[slot_i])

    g_cap = pp.unity_maps(PLAIN[CAPE] + "_gris", cape_cfg)
    for slot_i in (CAPE, CAPE2):
        put(g_cap, PLAIN[slot_i])

    put(gauze_maps(PLAIN[GAUZE] + "_gris", GREY), PLAIN[GAUZE])
    put(sash_maps(PLAIN[SASH] + "_gris", GREY), PLAIN[SASH])

    for slot_i in (RIBETE, CORD, LEA, LEA2, HOJA):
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
        or (cfg_c.get("scarf") == "mask" and not n.startswith(cj.NO_KEYS) and n.startswith(FACE_KEY_PREFIXES))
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
    """Export arquera_poco_pecho_s<k>_f.fbx and arquera_poco_piernas_s<k>_f.fbx (k = SHEET_SEEDS.index(seed)),
    and at k == 0 also arquera_poco_brazales_f.fbx, arquera_poco_botas_f.fbx, and 2K texture maps."""
    import gotica_casco as gc
    if isinstance(built, int):
        seed, built = built, None
    _check_seed(seed)
    assert seed in SHEET_SEEDS, "export requiere seed en %s (recibido %d)" % (SHEET_SEEDS, seed)
    k = SHEET_SEEDS.index(seed)
    slots = SLOTS if k == 0 else ("chest", "legs")
    os.makedirs(ap.OUT, exist_ok=True)
    os.makedirs(GAME, exist_ok=True)

    tmp = None
    if built is None and k == 0 and os.path.exists(KIT):
        src_blend = KIT
    else:
        if built is None:
            _build_all(seed)
        tmp = os.path.join(ap.OUT, "_tmp_export_arquera_poco_s%d.blend" % k)
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        src_blend = tmp

    try:
        for s in slots:
            bpy.ops.wm.open_mainfile(filepath=src_blend)
            src_name = "arquera_poco_%s_f" % NAMES[s]
            name = ("arquera_poco_%s_s%d_f" % (NAMES[s], k)) if s in ("chest", "legs") else src_name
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
        obs = [bpy.data.objects["arquera_poco_%s_f" % NAMES[s]] for s in SLOTS]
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
        or (cfg_c.get("scarf") == "mask" and not n.startswith(cj.NO_KEYS) and n.startswith(FACE_KEY_PREFIXES))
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
    print("JUEGO arquera_poco: %d triangulos" % tot)
    sys.stdout.flush()

    if len(only) == len(SLOTS) and seed == 0 and not keys is False:
        os.makedirs(ap.OUT, exist_ok=True)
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
