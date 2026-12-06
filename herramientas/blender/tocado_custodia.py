"""Head slot piece (healer priestess headdress) of the woman's Rare set "de la Custodia".

    blender -b --factory-startup --python tocado_custodia.py -- [seed N | seed=N] [medir] [fotos[=name,...]] [variantes] [save] [nosheet] [export] [px=N]
    blender -b --factory-startup --python tocado_custodia.py -- [seed=N] export     export tocado_custodia_s<k>_f.fbx (k in SHEET_SEEDS)
    blender -b --factory-startup --python tocado_custodia.py -- export=all           export all 8 SHEET_SEEDS FBXs
    blender -b --factory-startup --python tocado_custodia.py -- solohoja | solomedir on saved kit tocado_custodia_f.blend
    python tocado_custodia.py hojas                                                 gallery sheets from tiles (Pillow)
    python tocado_custodia.py                                                       self-check of surfaces and seeds (numpy only)

Built on sombrero_mago.py's head measurement (rays + EASE, tilted band frame, tuck_hair rule, styles("f") test)
and custodia_sanador.py's material palette (custodia_oro, custodia_lino with LINEN_*, custodia_seda, custodia_ribete_oro,
custodia_acento_{sky,sage,wine}, plus 2K Poly Haven amber cabochon). Single-layer veil with exact 1 cm border and `libre`
attribute/group for Unity Cloth on its lower hanging part. Women only for now.

Out: salida/Armaduras/tocado_custodia_f.blend, salida/Armaduras/tocado_custodia_s<k>_f.fbx,
tiles salida/Armaduras/_tiles_tocado_custodia/, gallery docs/galeria/personajes/sanador_custodia/tocado.png and
tocado_semillas.png.
"""
import itertools
import math
import os
import sys

import numpy as np

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
TAU = 2.0 * math.pi
D2R = math.pi / 180.0

# ------------------------------------------------------------------ named constants (metres, radians, degrees)

RARITY = "Raro"
SETNAME = "de la Custodia"
MATERIAL_TAG = "Tela"
SLOT_NAME = "casco"
WEIGHT_TAG = "Ligera"

# Headdress band frame relative to humano_f head (top ~1.70 m, skull centre ~ (0, 0.033, 1.575))
SIT = dict(drop=0.095, back=0.005, tilt=-2.0)     # band plane: lowered at front hairline, level/slightly higher at back
BAND_MEASURE_H = (-0.004, 0.004, 5)             # height span (m) and sample count for band skin+hair rays
HEAD_RAY_START = 0.35                           # m: inward ray start radius
HEAD_FFT_KEEP = 10                              # Fourier harmonics kept for smooth diadem ring
ENV_AZ_N = 96                                   # spherical skull envelope azimuth samples
ENV_EL_MIN = -0.65                              # rad: lowest elevation of skull collision dome (~-37 deg, nape)
ENV_EL_MAX = 0.5 * math.pi                      # rad: crown zenith (+90 deg)
ENV_EL_N = 48                                   # spherical skull envelope elevation samples
ENV_SKULL_CLOSE_EL = -0.95                      # rad: bottom taper ring closing skull collider watertight inside neck
BODY_FLOOR_HZ = (-0.44, 0.12, 57)               # hat-frame z range for full head+neck+back skin floor

# Diadem (gold band round the head at the hairline)
DIADEM_H = 0.0080                               # m: band height (8 mm)
DIADEM_T = 0.0024                               # m: band radial thickness (2.4 mm)
DIADEM_BEVEL = 0.0007                           # m: bevel chamfer on band edges
DIADEM_CROWN_BOW = 0.0002                       # m: subtle outward bow at band mid-height
DIADEM_EASE = 0.0014                            # m: inner clearance over bare skull at band (gap <= 3 mm)
DIADEM_OVER_VEIL = 0.0010                       # m: upper-rim lift over tucked front veil edge
DIADEM_FRONT_SWELL_A = 0.24                     # rad: half-span of front centre swell for cabochon seat
DIADEM_FRONT_SWELL_H = 0.0022                   # m: extra band height at front centre
DIADEM_NU = 72                                  # columns around closed diadem ring (light from the start)

# Central amber cabochon & bezel
CAB_W = 0.0076                                  # m: cabochon oval width
CAB_H = 0.0092                                  # m: cabochon oval height
CAB_D = 0.0036                                  # m: cabochon dome projection
CAB_Z_OFF = -0.0006                             # m: slight downward offset so amber cabochon sits cleanly below central flame
CAB_BEZEL_PAD = 0.0012                          # m: gold bezel rim width around cabochon
CAB_BEZEL_H = 0.0018                            # m: gold bezel projection over band
CAB_SEGS = 24                                   # perimeter points of cabochon & bezel
CAB_RINGS = 6                                   # dome rings of cabochon

# Diadem flames & drop ornaments
TEARDROP_MAX = 0.76980036                       # peak of sin(t)*|sin(t/2)| normalizing teardrop width
FLAME_N = 18                                    # perimeter points of each 3D teardrop flame (light from the start)
FLAME_MAIN_H = 0.0278                           # m: central flame outline height (~2.65 cm above band after sink & tilt)
FLAME_MAIN_W = 0.0155                           # m: central flame width
FLAME_MAIN_T = 0.0032                           # m: central flame thickness
FLAME_MAIN_Z_SINK = 0.0010                      # m: flame root tucked into top of band (no gap)
FLAME_MAIN_TILT_MIN = 4.0                       # deg: subtle backward tilt so flame clears veil & reads 2.6 cm tall
FLAME_MAIN_TILT_MAX = 9.0                       # deg: max backward tilt keeping tip clear in front of veil
FLAME_SLOPE_DZ = 0.026                          # m: vertical span above band used to sample forehead slope
FLAME_CURVE_R = 0.145                           # m: gentle skull curvature radius for flame bending
FLAME_VEIL_CLEAR = 0.0018                       # m: minimum radial clearance of flame surface ahead of veil
FLAME_VEIL_TILT_CAP_DEG = 14.0                  # deg: max forward clearance tilt if veil ease raises forehead
FLAME_SIDE_A = 0.94                             # rad (~54 deg): temple flame azimuth
FLAME_SIDE_H = 0.0162                           # m: temple flame outline height (~1.52 cm above band after sink & tilt)
FLAME_SIDE_W = 0.0092                           # m: temple flame width
FLAME_SIDE_T = 0.0024                           # m: temple flame thickness
FLAME_SIDE_Z_SINK = 0.0008                      # m: temple flame root tucked into top of band
FLAME_SIDE_TILT_MIN = 4.0                       # deg: subtle backward tilt on temple flames
FLAME_SIDE_TILT_MAX = 9.0                       # deg: max backward tilt on temple flames

SEVEN_ANGLES = (0.0, 0.17, -0.17, 0.34, -0.34, 0.51, -0.51)     # rad: seven flames in forehead arc
SEVEN_HEIGHTS = (0.0185, 0.0150, 0.0150, 0.0125, 0.0125, 0.0105, 0.0105)
SEVEN_WIDTH_RATIO = 0.54
SEVEN_THICK = 0.0022
SEVEN_TILT_K = 0.22                             # rad fan per rad azimuth

DROP_BAND_H = 0.0058                            # m: slimmer circlet height for "drop" style
DROP_BAND_T = 0.0022                            # m: slimmer circlet thickness
DROP_H = 0.0135                                 # m: hanging forehead drop height
DROP_W = 0.0074                                 # m: hanging forehead drop width
DROP_T = 0.0024                                 # m: hanging forehead drop thickness
DROP_Z_OFF = -0.0095                            # m: centre below band (hangs on forehead)
DROP_CLEAR_OUT = 0.0018                         # m: clearance ahead of forehead surface below band
DROP_RING_R = 0.0016                            # m: gold jump-ring radius connecting bezel and drop
DROP_RING_WIRE = 0.00055                        # m: jump-ring wire radius

# Veil (crown pinned on skull+ease; hanging part moulded over dressed shoulders & upper back like capucha_ligera)
VEIL_SKULL_EASE = 0.0120                        # m: fixed ease over bare skull on crown & back (sombrero_mago is 13 mm)
VEIL_FRONT_EASE = 0.0030                        # m: forehead ease just above diadem (ramps to VEIL_SKULL_EASE up crown)
VEIL_EAR_EASE = 0.0055                          # m: ease over protruding ear flap behind/above ears
VEIL_EASE_EL_RAMP = (0.36, 0.78)                # rad: elevation ramp from above diadem/flames up to full crown ease
VEIL_EASE_AZ_RAMP = (78.0 * D2R, 114.0 * D2R)   # rad: azimuth ramp from forehead/temples to behind ears/back
VEIL_SKULL_SMOOTH = 6                           # smoothing passes on skull collision surface
VEIL_CROWN_SMOOTH = 3                           # smoothing passes on crown dome rows above pin strip
VEIL_FRONT_W = 0.460                            # m: front arc span behind diadem
VEIL_FRONT_MAX_A = 122.0 * D2R                  # rad: outer front border ends behind ears (face open, ~45.6 cm arc)
VEIL_FRONT_MAX_A_IN = 116.0 * D2R               # rad: inner mesh front edge inside 1 cm side border
VEIL_OCC_EL = -0.05                             # rad: occiput elevation at back centre where crown seam meets mould
VEIL_EAR_OCC_EL = 0.02                          # rad: elevation behind ears where side edge meets mould
VEIL_EDGE_MID_Z_MIN = 0.24                      # min unit-dir z at mid-crown side edge (smoothly descends behind ear)
VEIL_PIN_MID_S = 0.008                          # m: first row right above diadem top (prevents forehead chord dip)
VEIL_PIN_W = 0.020                              # m: 2 cm front strip pinned on skull along band path behind diadem
VEIL_PIN_BLEND_T = (0.005, 0.035)               # crown path t ramp blending tucked front edge onto skull+ease
VEIL_PIN_SKIN_CLEAR = 0.0018                    # m: min clearance of front tuck edge (j=0) over bare skull
VEIL_ABOVE_BAND_CLEAR = 0.0030                  # m: min clearance of first row above diadem (j=1) over bare skull
VEIL_UNDER_BAND_Z = 0.0014                      # m below DROP_BAND_H/2 where veil front edge tucks under diadem back half
VEIL_UNDER_BAND_R = 0.0004                      # m radially inside diadem inner upper face at front tuck
VEIL_BORDER_W = 0.0100                          # m: 1 cm border sewn along the entire curved free edge
VEIL_CROWN_PATH_N = 72                          # crown Bezier path samples before resampling to VEIL_CROWN_NV
VEIL_NU = 43                                    # mesh columns across width (odd: centre spine, 42 quads wide)
VEIL_CROWN_NV = 18                              # crown rows from front tuck to occiput/behind-ear seam (smooth profile)
VEIL_HANG_NC = dict(short=16, long=19)          # hanging mould rows from crown seam down to hem (before 1 cm border)

# Hanging veil mould constants (ported from capucha_ligera.py)
VEIL_AXIS = (0.0, 0.045)                        # world XY neck axis for radial mould columns (same as capucha_ligera)
VEIL_CLEAR = 0.0085                             # m: clearance over dressed upper back (~14 mm over skin, room for back hair)
VEIL_SH_CLEAR = 0.0085                          # m: clearance on shoulder upper-hull scan (~14 mm over bare shoulder skin)
VEIL_NAPE_ROOM = 0.0175                         # m: room at nape behind neck skin at VEIL_NAPE_Z (~24 mm max gap)
VEIL_SIDE_NAPE_ROOM = 0.0100                    # m: side-neck room behind ears tapering into nape room
VEIL_NAPE_Z = 1.422                             # m (world): neck-base / trapezius height where shoulder upper hull starts
VEIL_NAPE_FADE_Z = (1.432, 1.390)               # m (world): height ramp tapering nape room down to shoulder/back clearance
VEIL_NAPE_HANG = 0.30                           # m/m: gentle inward closing slope from crown seam to nape
VEIL_SIDE_PHI = (2.05, 2.75)                    # rad: azimuth ramp from shoulder side edge to back nape
VEIL_SH_PHI = 98.0 * D2R                        # rad: outer column azimuth fanning onto top of shoulders (~3-4 cm inside tip)
VEIL_HEM_PHI = 114.0 * D2R                      # rad: outer column azimuth below shoulders draping behind arms
VEIL_PHI_EXP = 0.95                             # exponent distributing column azimuths across shoulder width
VEIL_PHI_HEM_DZ = 0.080                         # m below shoulder top over which outer columns ease behind arms
VEIL_SH_RAY_MAX = 0.24                          # m: max radial scan from neck axis for shoulder/deltoid top
VEIL_SH_MAX_R = 0.140                           # m: inner-mesh shoulder edge (~30 cm total width w/ border, 3.5 cm inside tip)
VEIL_SIDE_FALL_PAD = 0.014                      # m: extra radial allowance for arm avoidance during Stage 3 fall
VEIL_SH_DROP_MAX = 0.15                         # m: max vertical drop below VEIL_NAPE_Z for shoulder hits
VEIL_COL_STEP_R = 0.004                         # m: radial ray step over shoulders
VEIL_COL_STEP_Z = 0.006                         # m: vertical step along falling drape
VEIL_COL_RAY_Z_PAD = 0.015                      # m: downward ray start offset above VEIL_NAPE_Z
VEIL_COL_RAY_DIST = 0.75                        # m: downward ray cast length
VEIL_COL_MAX_DROP = 0.56                        # m: max vertical drop below crown seam in profile builder
VEIL_RAY_START = 0.50                           # m: inward horizontal ray start radius from VEIL_AXIS
VEIL_HORIZ_MARGIN = 0.035                       # m: horizontal body hit acceptance band relative to current radius
VEIL_MOULD_LEN = dict(short=0.310, long=0.470)  # m: pre-cut 3D column arc length from crown seam to hem
VEIL_HEM_CUT = dict(short=0.042, long=0.072)    # m: curved hem cut shortening outer columns at end
VEIL_HEM_CUT_EXP = 1.85                         # exponent shaping smooth curved priestess veil hem
VEIL_HEM_MIN_LEN = 0.040                        # m: minimum remaining column length after hem cut
VEIL_HANG_BACK = 0.10                           # m/m: gentle inward closing slope along back toward hem
VEIL_HANG_SIDE = dict(short=0.03, long=-0.06)   # m/m: side column drape (vertical/gentle taper on short, gentle flare on long)
VEIL_HANG_SIDE_POW = 1.5                        # blend exponent between side drape and back closing
VEIL_PUSH_MAX = 0.012                           # m: max single cape_out displacement
VEIL_FIND_NEAR_MAX = 0.05                       # m: find_nearest search radius in push_out
VEIL_NORMAL_MIN_DOT = 0.35                      # min normal dot keeping push_out along sheet normal vs collider normal
VEIL_NORM_SMOOTH = 6                            # smoothing passes on sheet normals in cape_out
VEIL_NORM_CHECK_ROW = 4                         # rows below crown seam sampled to orient sheet normals outward
VEIL_SEAM_NO_NORM_ROWS = 3                      # rows below crown seam using surface normal (prevents spikes)
VEIL_FOLD_WAVES = 2.5                           # half-span cycles -> 5 symmetric soft vertical linen folds across back
VEIL_FOLD_AMP = dict(short=0.0100, long=0.0120) # m: crest outward fold depth (13.0 / 15.6 mm peak-to-trough at hem)
VEIL_FOLD_CREST_SHARE = 0.65                    # wave range [-0.30 .. +1.00] * VEIL_FOLD_AMP (1.30x peak-to-trough)
VEIL_FOLD_POW = 1.55                            # fold growth exponent from nape (near 0) to hem (1)
VEIL_FOLD_EDGE_FADE = (0.82, 1.00)              # |u| smoothstep fading folds cleanly to 0 at side edges
VEIL_HEM_FOLD_Z = dict(short=0.0045, long=0.0055)  # m: gentle vertical hem wave following the 5 linen folds
VEIL_FOLD_POST_SMOOTH = 1                       # light polish pass after adding folds (preserves 10-16 mm fold depth)
VEIL_FOLD_POST_ALPHA = 0.12                     # neighbor weight in post-fold polish pass
VEIL_COL_SMOOTH = 14                            # smoothing passes across columns on hanging mould
VEIL_SEAM_SMOOTH = 4                            # 2D smoothing passes softening crown-to-mould transition
VEIL_SEAM_SPAN = (1, 4)                         # row window (before, after) around crown seam for seam smoothing
VEIL_OUT_ROUNDS = 3                             # cape_out + 2D smooth passes
VEIL_FINAL_SMOOTH = 4                           # final smoothing passes before hem cut
VEIL_FINAL_CLEAR = 0.0072                       # m: minimum body/bodice clearance during final smoothing
VEIL_HEM_SMOOTH = 4                             # across-column smoothing passes after cutting curved hem (before folds)
VEIL_BORDER_SMOOTH = 18                         # smoothing passes along side borders across crown seam
VEIL_BORDER_PROP_COLS = 4                       # inner columns blended smoothly with side border smoothing
VEIL_BORDER_CROWN_ROWS = 3                      # crown rows before seam included in border curve smoothing
VEIL_BORDER_CROWN_CLEAR = 0.0040                # m: minimum ear/skull clearance behind ears after border smoothing
VEIL_BORDER_CLEAR = 0.0070                      # m: minimum body/bodice clearance after border smoothing
VEIL_MITER_MIN_DENOM = 0.25                     # denominator floor for corner border miter offset
VEIL_FREE_V_START = 0.34                        # v fraction where Unity Cloth `libre` ramps 0 -> 1
VEIL_FREE_Z = (1.46, 1.38)                      # world z ramp ensuring `libre = 0` on crown & shoulder top
VEIL_SHOULDER_MEASURE_Z = (1.34, 1.43)          # m (world): shoulder/trapezius region for gap measurement
VEIL_FALLBACK_HEM_Z = dict(short=(-0.315, -0.255), long=(-0.470, -0.380))
VEIL_FALLBACK_HEM_W = dict(short=0.300, long=0.340)

# Tall priestess coif (rare roll ~1 in 30: stiff white linen cap rising 9 cm + gold flame + short veil)
COIF_H = 0.090                                  # m: height rising above front band (9 cm)
COIF_BACK_H = 0.086                             # m: back dome height clearing skull collision head
COIF_EASE = 0.0032                              # m: clearance outside skull collision head (same as veil)
COIF_TAPER_R = 0.84                             # top radius ratio relative to band
COIF_THICK = 0.0022                             # m: stiff linen cap thickness
COIF_FLAME_H = 0.040                            # m: bold gold flame on front of tall coif
COIF_FLAME_W = 0.021                            # m: gold flame width on coif
COIF_FLAME_T = 0.0034                            # m: gold flame thickness on coif
COIF_FLAME_Z_OFF = 0.040                        # m: centre height of coif front flame above band
COIF_NU = 48                                    # columns around coif (light from the start)
COIF_NV = 12                                    # rows up coif dome

# Decimation & bone weighting (like capucha_ligera: Head on top, smoothed nearest skin below neck, UpperChest/Shoulder lower)
TRIS = 6000
WEIGHT_HEAD_Z = (1.53, 1.43)                    # world z ramp Head -> smoothed nearest skin below neck
WEIGHT_SMOOTH_ROUNDS = 16                       # smoothing passes on nearest skin weights below crown seam
WEIGHT_MIN = 0.002                              # minimum bone weight retained per vertex
WEIGHT_MAX_BONES = 4                            # Unity max bones per vertex

# Hair tucking (ported directly from capucha_ligera.tuck_hair + smooth hem exit & stretch guard)
SKULL_CENTRE = (0.0, 0.033, 1.575)              # humano_f skull centre (same as capucha_ligera.SKULL)
LONG_OUT_HAIRS = ("lacio_largo", "lacio_cintura", "melena_larga", "trenzas", "despeinado_largo")
HAIR = dict(
    margin=0.009,                               # m the hair keeps inside the veil / coif (capucha_ligera)
    diadem_margin=0.0015,                       # m hair keeps inside diadem band
    side=1.75,                                  # rad from front: strand below `low` before this (in front of ear) is front strand
    low=1.440,                                  # m: under chin, where a strand's side is told
    enter=(1.520, 1.462),                       # heights where front strand enters opening & passes in front of veil/bodice
    nape_fold=1.455,                            # m: height below which back hair gathers inside veil width at nape
    nape_ramp=0.040,                            # m: vertical ramp gathering back hair inside nape width
    nape_gather=0.068,                          # m: minimum gathered half-width at nape behind neck
    nape_side_pad=0.024,                        # m: lateral inward margin inside veil side border for back hair
    nape_y_min=0.065,                           # m (world): minimum y behind neck axis when gathering at nape
    nape_y_min_z=1.400,                         # m (world): height above which nape_y_min guards neck skin
    back_clear=0.0040,                          # m: min clearance behind body/bodice back inside veil
    hem_back_clear=0.0045,                      # m: min clearance lying over bodice back below veil hem
    hem_tuck_up=0.014,                          # m above hem where gathered back hair stays tucked inside veil
    hem_exit=0.100,                             # m below veil hem where long back hair exits smoothly over bodice
    hem_clamp_dz=0.002,                         # m above hem height where continuous exit anchor is clamped inside veil
    front=0.012,                                # m clearance before veil, bodice & chest (capucha_ligera)
    rim=0.012,                                  # m inward width inside veil side opening (capucha_ligera)
    floor_pad=0.0005,                           # m min clearance outside bare skull / body floor
    smooth=6,                                   # smoothing rounds along strand edges before re-applying rule
    cross_iters=16,                             # max rounds pulling crossing triangles inward
    post_stretch_iters=6,                       # extra crossing polish rounds after edge stretch relaxation
    cross_x_shrink=0.94,                        # lateral shrink per crossing polish step (capucha_ligera)
    cross_y_step=0.004,                         # forward step for front strands below enter[0]
    cross_in_k=0.06,                            # inward pull factor toward head axis per crossing step
)
HAIR_RAY_DIST = 0.60                            # m: clamp_in ray length from head axis
HAIR_RAY_MIN_R = 0.020                          # m: minimum radial distance from head axis in clamp_in
HAIR_FRONT_RAY_Y = -0.80                        # m: forward ray start y for front_strand
HAIR_FRONT_RAY_DIST = 1.20                      # m: forward ray cast distance
HAIR_FRONT_FADE_DZ = 0.090                      # m below veil bottom where front veil limit fades to chest/bodice
HAIR_NO_HIT_Y = 9.0                             # m: sentinel fallback y when forward ray misses
HAIR_BACK_RAY_Y = 0.60                          # m: backward ray start y for back skin/bodice floor
HAIR_BACK_RAY_DIST = 1.00                       # m: backward ray cast distance
HAIR_BACK_AZ_PAD = 0.40                         # rad inside VEIL_FRONT_MAX_A treated as back hair below nape_fold
HAIR_BACK_Y_PAD = 0.010                         # m behind side border y treated as back hair below nape_fold
HAIR_SKULL_FLOOR_Z_PAD = 0.010                  # m below SKULL_CENTRE[2] using spherical bare-skull envelope
HAIR_DIADEM_BAND_Z = (-0.007, 0.015)            # hat-frame z span for diadem inner radius clamp
HAIR_DIADEM_BLEND = 0.006                       # m: smooth fade width above/below diadem band clamp
HAIR_DIADEM_CLIP_H = 0.005                      # m: hat-frame z clamp when sampling diadem_inner
HAIR_DIADEM_CHECK_Z = 0.035                     # m world z window around band centre for floor diadem clamp
HAIR_CROWN_TOP_Z_PAD = 0.040                    # m above skull centre where crossing pull also moves z inward
HAIR_SMOOTH_EPS = 1e-5                          # m: threshold activating edge-smoothing D update
HAIR_SMOOTH_ALPHA = 0.50                        # edge-smoothing blend factor
HAIR_STRETCH_CAP = 0.22                         # max edge stretch ratio allowed (< 30 % target)
HAIR_FRONT_RELAX_CAP = 0.10                     # tighter stretch cap for stretched front strands (keep rest length)
HAIR_STRETCH_ITERS = 64                         # degree-normalized strand relaxation iterations
HAIR_STRETCH_POST_ITERS = 32                    # post-crossing visible-edge strand relaxation iterations
HAIR_STRETCH_SWEEPS = 6                         # outer wavefront + Jacobi + body-floor relaxation cycles
HAIR_STRETCH_MIN_SUB_ITERS = 4                  # minimum Jacobi polish steps per outer relaxation sweep
HAIR_STRETCH_RELAX = 0.65                       # damping factor per stretch-follow sweep
HAIR_STRETCH_PARENT_BLEND = 0.90                # wavefront chain projection factor toward parent within cap
HAIR_STRETCH_ROOT_W = 0.20                      # Jacobi correction weight on root-ward vertex (tip-ward gets 1 - w)
HAIR_STRETCH_SAME_HOP_W = 0.50                  # Jacobi correction weight between vertices at equal strand hop
HAIR_STRETCH_ROOT_TIE_Z = 1e-3                  # z tie-breaker weight picking highest unmoved root anchor
HAIR_STRETCH_PIN_W = 0.15                       # fraction of correction applied to tucked/pinned vertices
HAIR_STRETCH_FLOOR_EVERY = 16                   # re-enforce body/bodice floors every N relaxation sweeps
HAIR_CROSS_RELAX_ROUNDS = 6                     # alternating crossing-polish & strand-relaxation rounds
HAIR_CROSS_FINAL_ITERS = 16                     # crossing-polish rounds per post-stretch check
HAIR_VIS_HEM_PAD = 0.002                        # m below veil hem considered visible outside veil
HAIR_VIS_IN_TOL = 0.001                         # m radial tolerance inside veil/coif considered hidden
HAIR_HEM_X_PAD = 0.015                          # m lateral pad around veil hem span for puntas bajo el ruedo check
HAIR_HEM_Z_TOL = 0.001                          # m vertical tolerance below hem for puntas bajo el ruedo check
HAIR_DRESS_EPS = 0.0005                         # m tolerance inside dress back/front for puntas bajo el ruedo check
HAIR_EDGE_MIN_LEN = 0.0001                      # m: min rest edge length included in stretch check & guard
HAIR_MOVE_EPS = 0.0001                          # m: threshold for counting moved vertices

# Materials (reusing custodia_sanador.py mats() constants and 2K Poly Haven maps)
def _hex_srgb(h):
    """Hex '#rrggbb' -> sRGB [0..1] triple."""
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


LINEN_REP = 9.0
LINEN_NOR = 1.1
LINEN_MIX = 0.28
LINEN_GRAIN = 2.4
LINEN_ROUGH = (0.55, 0.86)
LINEN_SHEEN = 0.32

PAL = dict(
    linen=(0.86, 0.83, 0.76),                   # bone-white linen (custodia_sanador.py)
    silk=(0.90, 0.87, 0.80),                    # bone-white silk lining (custodia_sanador.py)
    gold=(0.80, 0.64, 0.30),                    # rich gold metal (custodia_sanador.py)
    gold_trim=(0.78, 0.62, 0.28),               # woven gold cloth trim (custodia_sanador.py)
    amber=(0.88, 0.46, 0.06),                   # warm amber cabochon
)
ACCENT_NAMES = ("sky", "sage", "wine")
ACCENT_SRGB = dict(
    sky=_hex_srgb("#8fa8c8"),
    sage=_hex_srgb("#8fae7e"),
    wine=_hex_srgb("#7a2f3a"),
)
GOLD, AMBER, LINEN, SILK, BORDER_GOLD, BORDER_SKY, BORDER_SAGE, BORDER_WINE = range(8)
BORDER_SLOTS = dict(gold=BORDER_GOLD, sky=BORDER_SKY, sage=BORDER_SAGE, wine=BORDER_WINE)
SOLID_SHARP_DEG = 42.0

# Paths & rendering
OUT_DIR = os.path.join(DIR, "salida", "Armaduras")
KIT = os.path.join(OUT_DIR, "tocado_custodia_f.blend")
TILES = os.path.join(OUT_DIR, "_tiles_tocado_custodia")
GALLERY = os.path.join(DIR, "..", "..", "docs", "galeria", "personajes", "sanador_custodia")
EXPOSURE = -0.55
MAIN_HAIR = "media_melena_larga"
SHEET_HAIRS = ("media_melena_larga", "lacio_largo", "coletas", "rodetes")
HEAD_VIEW = dict(pivot=0.925, ortho=0.32)      # fraction of H=1.70: head + upper shoulders
CUSTODIA_VIEW = dict(pivot=0.845, ortho=0.39)   # fraction of H=1.70: head to bust + shoulders & back drape
SIT_VIEW = dict(pivot=0.78, ortho=0.68)         # fraction of H=1.70: sitting pose with veil
SEED_VIEW = dict(pivot=0.85, ortho=0.38)        # fraction of H=1.70: tall coif to long veil hem
SOLO_VIEW = dict(pivot=0.90, ortho=0.36)
CUSTODIA_BLEND = os.path.join(OUT_DIR, "custodia_f.blend")
CUSTODIA_CHEST_NAME = "custodia_pecho_f"
SHEET_LABEL = dict(h=34, ortho=4.20, size=0.115, max_w=4.00)
FREE_ATTR = "libre"
PART_NAMES = ("none", "diadem", "cabochon", "flame", "coif", "veil")
PART_ID = {n: i for i, n in enumerate(PART_NAMES)}
PEN_DEPTH = 0.0015

# ------------------------------------------------------------------ seed table & SHEET_SEEDS

DIADEMS = ("flame", "seven_flames", "drop")
VEILS = ("short", "long", "none")
BORDERS = ("gold", "sky", "sage", "wine")
COIF_PERIOD = 30                                # ~1 seed in 30 rolls tall_coif
COIF_ROLLS = (False,) * (COIF_PERIOD - 1) + (True,)
BASE_CFG = dict(diadem="flame", veil="short", border="gold", coif=False)
F_BASE = ("flame", "short", "gold", 0)
SEED_STEP = 317                                 # coprime with 1079 = 13 * 83
SEED_OFF = 7

LABELS_ES = dict(
    diadem=dict(flame="diadema llama", seven_flames="diadema siete llamas", drop="diadema gota"),
    veil=dict(short="velo corto", long="velo largo", none="velo sin"),
    border=dict(gold="ribete oro", sky="ribete celeste", sage="ribete salvia", wine="ribete vino"),
    coif="toca alta",
)

SHEET_TARGETS = (
    dict(diadem="flame", veil="short", border="gold", coif=False),
    dict(diadem="seven_flames", veil="short", border="sky", coif=False),
    dict(diadem="drop", veil="long", border="sage", coif=False),
    dict(diadem="flame", veil="long", border="wine", coif=False),
    dict(diadem="seven_flames", veil="none", border="gold", coif=False),
    dict(diadem="drop", veil="none", border="sky", coif=False),
    dict(diadem="seven_flames", veil="long", border="wine", coif=False),
    dict(diadem="flame", veil="short", border="sage", coif=True),
)

_ORDER_CACHE = None


def _combos():
    """All seed tuples (3 x 3 x 4 x 30 = 1080)."""
    return list(itertools.product(DIADEMS, VEILS, BORDERS, range(COIF_PERIOD)))


def _order():
    global _ORDER_CACHE
    if _ORDER_CACHE is None:
        allc = _combos()
        assert len(set(allc)) == len(allc) and allc[0] == F_BASE
        n_rest = len(allc) - 1
        assert math.gcd(SEED_STEP, n_rest) == 1
        o = [F_BASE] + [allc[1 + ((k * SEED_STEP + SEED_OFF) % n_rest)] for k in range(n_rest)]
        assert len(o) == len(allc) and len(set(o)) == len(o)
        _ORDER_CACHE = o
    return _ORDER_CACHE


def seeds():
    """Total number of variants in the headdress seed table (1080)."""
    return len(_order())


def variant(seed=0):
    """Headdress variant dict for `seed` (seed 0 = approved base; wraps mod 1080)."""
    o = _order()
    idx = int(seed) % len(o)
    diadem, veil, border, coif_slot = o[idx]
    coif = COIF_ROLLS[coif_slot]
    if coif:
        veil = "short"          # tall_coif always carries the short veil behind
    return dict(
        rarity=RARITY,
        juego=SETNAME,
        diadem=diadem,
        veil=veil,
        border=border,
        coif=coif,
        seed=idx,
    )


def _find_sheet_seeds():
    """Search the real seed table for the first seed matching each of the 8 SHEET_TARGETS."""
    n = seeds()
    found = []
    for idx_t, want in enumerate(SHEET_TARGETS):
        match = None
        for sd in range(n):
            cfg = variant(sd)
            if all(cfg[k] == v for k, v in want.items()):
                match = sd
                break
        assert match is not None, (idx_t, want)
        found.append(match)
    return tuple(found)


SHEET_SEEDS = _find_sheet_seeds()


def default_sheet_seeds():
    """Return the 8 sheet seeds (seed 0 first)."""
    return list(SHEET_SEEDS)


def label_es(seed, cfg):
    """One-line Spanish label for tocado_semillas.png."""
    parts = [LABELS_ES["diadem"][cfg["diadem"]], LABELS_ES["veil"][cfg["veil"]]]
    if cfg["veil"] != "none":
        parts.append(LABELS_ES["border"][cfg["border"]])
    if cfg["coif"]:
        parts.append(LABELS_ES["coif"])
    return "s%d: %s" % (seed, " / ".join(parts))


# ------------------------------------------------------------------ numpy surfaces & mesh builder

def ss(a, b, x):
    """Smoothstep from a to b (supports ascending a < b, descending a > b, scalar or array)."""
    a_arr = np.asarray(a, float)
    span = np.asarray(b, float) - a_arr
    safe = np.where(np.abs(span) >= 1e-12, span, 1e-12)
    t = np.clip((np.asarray(x, float) - a_arr) / safe, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def rot(axis, g):
    """Rodrigues rotation matrix around unit axis by g radians."""
    x, y, z = axis
    c, s = math.cos(g), math.sin(g)
    K = np.array([[0.0, -z, y], [z, 0.0, -x], [-y, x, 0.0]])
    return np.eye(3) * c + s * K + (1.0 - c) * np.outer(axis, axis)


def radial(a):
    """Hat frame radial unit vector: +x left, +y back, +z up; azimuth 0 = front (-y)."""
    a = np.asarray(a, float)
    return np.stack([np.sin(a), -np.cos(a), np.zeros_like(a)], -1)


def arc(P):
    """Cumulative arc length along polyline P."""
    P = np.asarray(P, float)
    return np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])


def frame_at(n, up=(0.0, 0.0, 1.0)):
    """Right-handed basis columns (right, up, out) given outward normal n."""
    z = np.asarray(n, float)
    z = z / max(float(np.linalg.norm(z)), 1e-12)
    u = np.asarray(up, float)
    if abs(float(np.dot(z, u))) > 0.96:
        u = np.array([0.0, 1.0, 0.0])
    x = np.cross(u, z)
    x = x / max(float(np.linalg.norm(x)), 1e-12)
    return np.stack([x, np.cross(z, x), z], 1)


def vnormals(V, F):
    """Area-weighted smooth per-vertex normals of shape (len(V), 3)."""
    V = np.asarray(V, float)
    N = np.zeros_like(V)
    for f in F:
        p0, p1, p2 = V[f[0]], V[f[1]], V[f[2]]
        fn = np.cross(p1 - p0, p2 - p0)
        if len(f) == 4:
            fn = fn + np.cross(V[f[2]] - p0, V[f[3]] - p0)
        for vi in f:
            N[vi] += fn
    lens = np.linalg.norm(N, axis=1)
    return N / np.maximum(lens, 1e-12)[:, None]


def outward_by_normals(F, V, N):
    """Orient each face outward against per-vertex normals N (shape (len(V), 3))."""
    V = np.asarray(V, float)
    N = np.asarray(N, float)
    assert N.shape == V.shape, (N.shape, V.shape)
    out = []
    for q in F:
        tri_n = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
        if float(tri_n @ N[list(q)].sum(0)) < 0.0:
            out.append(q[::-1])
        else:
            out.append(q)
    return out


def stack_sections(secs):
    """Closed solid through 2D outlines of equal ring count: [(z, outline (n, 2)), ...]."""
    n = len(secs[0][1])
    assert all(len(o) == n for _, o in secs), "stack_sections requires identical point count per section"
    V = np.vstack([np.column_stack([np.asarray(o, float), np.full(n, float(z))]) for z, o in secs])
    F = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i)
         for k in range(len(secs) - 1) for i in range(n)]
    F += [tuple(range(n))[::-1], tuple(range((len(secs) - 1) * n, len(secs) * n))]
    ctr = V.mean(0)
    out = []
    for q in F:
        tri_n = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
        fc = V[list(q)].mean(0)
        out.append(q[::-1] if float(tri_n @ (fc - ctr)) < 0.0 else q)
    return V, out


class Mesh:
    """Grids and solids gathered into one mesh with per-vertex dense normals, metric UVs, libre and part tags."""

    def __init__(self):
        self.V, self.N, self.U, self.F, self.M, self.S, self.X, self.L, self.P = [], [], [], [], [], [], [], [], []
        self.n = 0

    def add(self, V, F, mat, N=None, U=None, smooth=True, period=0.0, libre=0.0, part="none"):
        """Append vertices and faces; N if provided must have shape (len(V), 3)."""
        V = np.asarray(V, float).reshape(-1, 3)
        nv = len(V)
        if N is None:
            N_arr = np.zeros_like(V)
        else:
            N_arr = np.asarray(N, float).reshape(-1, 3)
            assert N_arr.shape == V.shape
        if U is None:
            U_arr = np.column_stack([V[:, 0] + 0.7 * V[:, 2], V[:, 1] + 0.7 * V[:, 2]])
        else:
            U_arr = np.asarray(U, float).reshape(-1, 2)
        if np.ndim(libre) == 0:
            L_arr = np.full(nv, float(libre))
        else:
            L_arr = np.asarray(libre, float).reshape(-1)
            assert len(L_arr) == nv
        pid = PART_ID[part] if isinstance(part, str) else int(part)
        self.V.append(V)
        self.N.append(N_arr)
        self.U.append(U_arr)
        self.X.append(np.full(nv, float(period)))
        self.L.append(L_arr)
        self.P.append(np.full(nv, pid, dtype=int))
        self.F += [tuple(int(self.n + i) for i in f) for f in F]
        if isinstance(mat, (list, tuple, np.ndarray)):
            assert len(mat) == len(F)
            self.M += [int(m) for m in mat]
        else:
            self.M += [int(mat)] * len(F)
        self.S += [bool(smooth)] * len(F)
        self.n += nv

    def grid(self, P, mat, N, U, turn=0.0, closed=False, smooth=True, libre=0.0, part="none"):
        """Add a structured quad grid P (nu, nv, 3) with outward winding from per-vertex normals N."""
        nu, nv = P.shape[:2]
        N = np.broadcast_to(np.asarray(N, float), P.shape)
        U = np.asarray(U, float).reshape(nu, nv, 2)
        cols = nu - 1 if closed else nu
        F = [(i * nv + j, ((i + 1) % cols) * nv + j, ((i + 1) % cols) * nv + j + 1, i * nv + j + 1)
             for i in range(nu - 1) for j in range(nv - 1)]
        X = P[:cols].reshape(-1, 3)
        Y = N[:cols].reshape(-1, 3)
        q = F[len(F) // 2]
        if float(np.cross(X[q[1]] - X[q[0]], X[q[2]] - X[q[0]]) @ Y[list(q)].mean(0)) < 0.0:
            F = [f[::-1] for f in F]
        if isinstance(mat, np.ndarray):
            M_list = mat[:nu - 1, :nv - 1].ravel().tolist()
        else:
            M_list = int(mat)
        if np.ndim(libre) > 0:
            L_arr = np.asarray(libre, float)[:cols].ravel()
        else:
            L_arr = float(libre)
        self.add(X, F, M_list, Y, U[:cols].reshape(-1, 2), smooth=smooth,
                 period=turn if closed else 0.0, libre=L_arr, part=part)


class Tocado:
    """Custodia headdress surfaces in the tilted head band frame (moulded veil + skull-fitted diadem & coif)."""

    def __init__(self, st, R_scalp, body_back_fn=None, full_back_fn=None, band_r_fn=None, env_r_fn=None,
                 shoulder_top_fn=None, skull_hat=None, band_z_world=1.605, veil_sim_fn=None, veil_mould_fn=None):
        self.st = st
        self.R_scalp = R_scalp              # callable(a) -> bare max-face-key scalp radius at band (m)
        self.body_back_fn = body_back_fn    # optional analytical fallback back y_hat (m)
        self.full_back_fn = full_back_fn    # optional analytical fallback full-body y_hat (m)
        self.band_r_fn = band_r_fn          # callable(a, h) -> sampled bare skull radius along band path
        self.env_r_fn = env_r_fn            # callable(dirs) -> veil skull collision radius from skull_hat
        self.shoulder_top_fn = shoulder_top_fn
        self.skull_hat = np.array([0.0, -0.005, -0.030], float) if skull_hat is None else np.asarray(skull_hat, float)
        self.band_z_world = float(band_z_world)
        self.veil_mould_fn = veil_mould_fn if veil_mould_fn is not None else veil_sim_fn
        self.veil_grid = None
        self.veil_nrm = None
        self.veil_yc = None
        self.veil_libre = None
        self.veil_weights = None
        self.coif_grid = None
        self.coif_nrm = None
        self._build_band_table()
        if st["coif"]:
            self._build_coif_grid()
        if st["veil"] != "none":
            self._build_veil_grid()

    def _band_surface_r(self, a, h):
        """Sampled bare skull radius along the band path at azimuth a, hat-frame height h."""
        a = (np.asarray(a, float) + math.pi) % TAU - math.pi
        h = np.asarray(h, float)
        if self.band_r_fn is not None:
            return np.asarray(self.band_r_fn(a, h), float)
        r0 = np.asarray(self.R_scalp(a), float)
        return r0 * np.maximum(0.85, 1.0 - 0.85 * np.maximum(h, 0.0) - 0.35 * np.maximum(-h, 0.0))

    def _build_band_table(self):
        a = np.linspace(-math.pi, math.pi, DIADEM_NU + 1)
        hs = np.linspace(*BAND_MEASURE_H)
        aa, hh = np.meshgrid(a, hs, indexing="ij")
        rs_grid = self._band_surface_r(aa, hh)
        sm_grid = np.zeros_like(rs_grid)
        for j in range(len(hs)):
            row = rs_grid[:-1, j]
            f = np.fft.rfft(row)
            f[HEAD_FFT_KEEP:] = 0
            sm_row = np.fft.irfft(f, len(row))
            sm_row = np.append(sm_row, sm_row[0])
            sm_grid[:, j] = np.maximum(rs_grid[:, j], sm_row)
        self._ba = a
        self._bh = hs
        self._br_grid = sm_grid + DIADEM_EASE

    def diadem_band_height(self, a):
        """Band vertical height at azimuth a (rad)."""
        is_drop = self.st["diadem"] == "drop"
        bh = DROP_BAND_H if is_drop else DIADEM_H
        if self.st["coif"]:
            return np.full_like(np.asarray(a, float), bh, dtype=float)
        a = (np.asarray(a, float) + math.pi) % TAU - math.pi
        swell = np.where(np.abs(a) < DIADEM_FRONT_SWELL_A,
                         DIADEM_FRONT_SWELL_H * (0.5 + 0.5 * np.cos(math.pi * a / DIADEM_FRONT_SWELL_A)), 0.0)
        return bh + swell

    def diadem_inner(self, a, h=0.0):
        """Inner radius of the gold diadem at azimuth a (rad) and hat-frame height h (m)."""
        a_arr = (np.asarray(a, float) + math.pi) % TAU - math.pi
        h_arr = np.asarray(h, float)
        a_b, h_b = np.broadcast_arrays(a_arr, h_arr)
        ax = ((a_b + math.pi) / TAU) * DIADEM_NU
        ai0 = np.clip(np.floor(ax).astype(int), 0, DIADEM_NU - 1)
        ai1 = ai0 + 1
        af = ax - ai0
        hz0, hz1 = self._bh[0], self._bh[-1]
        hy = np.clip((h_b - hz0) / max(hz1 - hz0, 1e-9), 0.0, 1.0) * (len(self._bh) - 1)
        hi0 = np.clip(np.floor(hy).astype(int), 0, len(self._bh) - 2)
        hi1 = hi0 + 1
        hf = hy - hi0
        r00 = self._br_grid[ai0, hi0]
        r10 = self._br_grid[ai1, hi0]
        r01 = self._br_grid[ai0, hi1]
        r11 = self._br_grid[ai1, hi1]
        r_in = (1.0 - af) * ((1.0 - hf) * r00 + hf * r01) + af * ((1.0 - hf) * r10 + hf * r11)
        if self.st["veil"] != "none" and not self.st["coif"]:
            w_front = 1.0 - ss(VEIL_FRONT_MAX_A - 0.12, VEIL_FRONT_MAX_A + 0.08, np.abs(a_b))
            w_up = ss(-0.001, 0.003, h_b)
            r_in = r_in + w_front * w_up * DIADEM_OVER_VEIL
        return r_in

    def diadem_outer(self, a, h=0.0):
        """Outer radius of the gold diadem at azimuth a (rad) and height h (m)."""
        bt = DROP_BAND_T if self.st["diadem"] == "drop" else DIADEM_T
        return self.diadem_inner(a, h) + bt

    def env_r(self, dirs):
        """Skull + VEIL_SKULL_EASE radius along unit direction(s) from skull_hat (m)."""
        D = np.asarray(dirs, float)
        lens = np.linalg.norm(D, axis=-1, keepdims=True)
        U = D / np.maximum(lens, 1e-12)
        if self.env_r_fn is not None:
            return np.asarray(self.env_r_fn(U), float)
        az = np.arctan2(U[..., 0], -U[..., 1])
        el = np.arcsin(np.clip(U[..., 2], -1.0, 1.0))
        r_band = np.asarray(self.R_scalp(az), float)
        xy = np.hypot(U[..., 0], U[..., 1])
        el_scale = 1.0 - 0.06 * np.maximum(U[..., 2], 0.0) ** 2
        r_bare = r_band * el_scale / np.maximum(np.hypot(xy, U[..., 2] * 0.96), 1e-6)
        w = np.maximum(ss(VEIL_EASE_EL_RAMP[0], VEIL_EASE_EL_RAMP[1], el),
                       ss(VEIL_EASE_AZ_RAMP[0], VEIL_EASE_AZ_RAMP[1], np.abs(az)))
        return r_bare + VEIL_FRONT_EASE + (VEIL_SKULL_EASE - VEIL_FRONT_EASE) * w

    def _head_shell_r(self, a, h):
        """Skull envelope radius in cylindrical hat coordinates (a, h) from z=0 axis."""
        a_arr = np.asarray(a, float)
        h_arr = np.asarray(h, float)
        a_b, h_b = np.broadcast_arrays(a_arr, h_arr)
        r0 = self._band_surface_r(a_b, 0.0)
        p_approx = np.stack([r0 * np.sin(a_b), -r0 * np.cos(a_b), h_b], -1)
        d = p_approx - self.skull_hat
        r_sph = self.env_r(d)
        p_hit = self.skull_hat + (d / np.maximum(np.linalg.norm(d, axis=-1, keepdims=True), 1e-9)) * r_sph[..., None]
        return np.hypot(p_hit[..., 0], p_hit[..., 1])

    def coif_height(self, a):
        """Top height of tall_coif in hat frame at azimuth a (m)."""
        a = np.asarray(a, float)
        h_base = COIF_BACK_H + (COIF_H - COIF_BACK_H) * (0.5 + 0.5 * np.cos(a)) ** 1.20
        r_top = self.env_r(np.array([0.0, 0.0, 1.0]))
        z_top_req = float(self.skull_hat[2] + r_top + COIF_EASE + 0.004)
        return np.maximum(h_base, z_top_req)

    def _build_coif_grid(self):
        nu, nv = COIF_NU + 1, COIF_NV
        a = np.linspace(math.pi, -math.pi, nu)
        v = np.linspace(0.0, 1.0, nv)
        aa, vv = np.meshgrid(a, v, indexing="ij")
        h_top = self.coif_height(aa)
        z = vv * h_top
        r0 = self.diadem_inner(aa, 0.0)
        prof = 1.0 - (1.0 - COIF_TAPER_R) * ss(0.15, 0.88, vv)
        cap = np.sqrt(np.clip((1.0 - vv) / 0.14, 0.0, 1.0))
        rho_nom = r0 * prof * cap
        rad = radial(aa)
        p_nom = rad * np.maximum(rho_nom, 0.0015)[..., None]
        p_nom[..., 2] = z
        d_sk = p_nom - self.skull_hat
        r_env_sk = self.env_r(d_sk) + COIF_EASE
        d_len = np.linalg.norm(d_sk, axis=-1)
        need_push = (vv > 0.04) & (vv < 0.96) & (d_len < r_env_sk)
        p_push = self.skull_hat + (d_sk / np.maximum(d_len, 1e-9)[..., None]) * r_env_sk[..., None]
        P = np.where(need_push[..., None], p_push, p_nom)
        P[:, 0, 2] = 0.0
        P[:, -1, :2] = 0.0
        P[:, -1, 2] = h_top[:, -1]
        P[-1] = P[0]
        self.coif_a = a
        self.coif_h_top = h_top[:, 0]
        self.coif_grid = P
        self.coif_nrm = self._grid_normals(P, closed=True)

    @staticmethod
    def _perp_out(v_out, v_edge):
        e_len2 = max(float(v_edge @ v_edge), 1e-12)
        d = v_out - v_edge * (float(v_out @ v_edge) / e_len2)
        dl = float(np.linalg.norm(d))
        if dl < 1e-9:
            dl = max(float(np.linalg.norm(v_out)), 1e-9)
            return v_out / dl
        return d / dl

    def veil_crown_grid(self):
        """Build crown grid (nu, VEIL_CROWN_NV, 3) in hat frame: front tuck behind diadem -> occiput & behind ears,
        including the 1 cm side border columns (everything above the nape)."""
        nu = VEIL_NU
        nv_c = VEIL_CROWN_NV
        nu_in = nu - 2
        u_vals = np.linspace(-1.0, 1.0, nu_in)

        az0 = u_vals * VEIL_FRONT_MAX_A_IN
        z_front = 0.5 * DROP_BAND_H - VEIL_UNDER_BAND_Z
        r_skin_f = self._band_surface_r(az0, z_front)
        r_front = np.maximum(r_skin_f + VEIL_PIN_SKIN_CLEAR, self.diadem_inner(az0, z_front) - VEIL_UNDER_BAND_R)
        p_front = np.stack([r_front * np.sin(az0), -r_front * np.cos(az0), np.full_like(az0, z_front)], -1)

        d_front = p_front - self.skull_hat
        d_front /= np.maximum(np.linalg.norm(d_front, axis=-1, keepdims=True), 1e-9)

        az_occ = np.where(u_vals >= 0.0,
                          math.pi - (math.pi - VEIL_FRONT_MAX_A) * u_vals,
                          -math.pi - (math.pi - VEIL_FRONT_MAX_A) * u_vals)
        el_occ = VEIL_OCC_EL + (VEIL_EAR_OCC_EL - VEIL_OCC_EL) * (u_vals * u_vals)
        d_occ = np.stack([np.cos(el_occ) * np.sin(az_occ), -np.cos(el_occ) * np.cos(az_occ), np.sin(el_occ)], -1)

        xy_mid = 0.5 * (d_front[:, :2] + d_occ[:, :2])
        z_dome = np.sqrt(np.maximum(0.01, 1.0 - (xy_mid ** 2).sum(axis=1)))
        w_edge = ss(0.65, 1.0, np.abs(u_vals))
        z_edge_mid = np.maximum(0.5 * (d_front[:, 2] + d_occ[:, 2]), VEIL_EDGE_MID_Z_MIN)
        z_mid = z_dome * (1.0 - w_edge) + z_edge_mid * w_edge
        d_mid = np.column_stack([xy_mid, z_mid])
        d_mid /= np.maximum(np.linalg.norm(d_mid, axis=-1, keepdims=True), 1e-9)
        c_ctrl = 2.0 * d_mid - 0.5 * (d_front + d_occ)
        c_ctrl /= np.maximum(np.linalg.norm(c_ctrl, axis=-1, keepdims=True), 1e-9)

        t_vals = np.linspace(0.0, 1.0, VEIL_CROWN_PATH_N)
        Q = np.zeros((nu_in, nv_c, 3))
        for i in range(nu_in):
            df, dc, dn = d_front[i], c_ctrl[i], d_occ[i]
            dp = (((1.0 - t_vals) ** 2)[:, None] * df
                  + (2.0 * (1.0 - t_vals) * t_vals)[:, None] * dc
                  + (t_vals ** 2)[:, None] * dn)
            dp /= np.maximum(np.linalg.norm(dp, axis=1, keepdims=True), 1e-9)
            r0_len = float(np.linalg.norm(p_front[i] - self.skull_hat))
            r_sk = self.env_r(dp)
            z_approx = float(self.skull_hat[2]) + dp[:, 2] * r_sk
            w_pin_blend = ss(VEIL_PIN_BLEND_T[0], VEIL_PIN_BLEND_T[1], t_vals) * ss(
                0.5 * DIADEM_H - 0.001, 0.5 * DIADEM_H + 0.003, z_approx)
            w_pin_blend = np.maximum(w_pin_blend, ss(0.35, 0.55, t_vals))
            r_path = r_sk - (float(r_sk[0]) - r0_len) * (1.0 - w_pin_blend)
            p_path = self.skull_hat + dp * r_path[:, None]
            s_path = arc(p_path)
            s_occ = float(s_path[-1])
            s_mid_v = min(VEIL_PIN_MID_S, 0.08 * s_occ)
            s_pin_v = min(VEIL_PIN_W, 0.16 * s_occ)
            s_samples = np.concatenate([[0.0, s_mid_v], np.linspace(s_pin_v, s_occ, nv_c - 2)])
            Q[i] = np.column_stack([np.interp(s_samples, s_path, p_path[:, c]) for c in range(3)])

        for _ in range(VEIL_CROWN_SMOOTH):
            Qm = Q.copy()
            Qm[1:-1, 2:-1] = 0.5 * Q[1:-1, 2:-1] + 0.125 * (
                Q[:-2, 2:-1] + Q[2:, 2:-1] + Q[1:-1, 1:-2] + Q[1:-1, 3:]
            )
            d_q = Qm[:, 2:-1] - self.skull_hat
            dl_q = np.linalg.norm(d_q, axis=-1)
            du_q = d_q / np.maximum(dl_q, 1e-9)[..., None]
            r_min = self.env_r(du_q)
            Qm[:, 2:-1] = np.where((dl_q < r_min)[..., None], self.skull_hat + du_q * r_min[..., None], Qm[:, 2:-1])
            Q = Qm

        P_crown = np.zeros((nu, nv_c, 3))
        P_crown[1:-1] = Q
        for side_i, az_e in ((0, -VEIL_FRONT_MAX_A), (nu - 1, VEIL_FRONT_MAX_A)):
            r_sk_e = float(self._band_surface_r(az_e, z_front))
            r_fe = max(r_sk_e + VEIL_PIN_SKIN_CLEAR, float(self.diadem_inner(az_e, z_front)) - VEIL_UNDER_BAND_R)
            P_crown[side_i, 0] = np.array([r_fe * math.sin(az_e), -r_fe * math.cos(az_e), z_front])

        for j in range(1, nv_c):
            v_out = Q[0, j] - Q[1, j]
            v_edge = Q[0, min(j + 1, nv_c - 1)] - Q[0, max(j - 1, 0)]
            d_L = self._perp_out(v_out, v_edge)
            p_L = Q[0, j] + VEIL_BORDER_W * d_L
            d_s = p_L - self.skull_hat
            dl_s = float(np.linalg.norm(d_s))
            if dl_s > 1e-6:
                du_s = d_s / dl_s
                r_env = float(self.env_r(du_s))
                if dl_s < r_env:
                    p_L = self.skull_hat + du_s * r_env
            P_crown[0, j] = p_L
            P_crown[nu - 1, j] = np.array([-p_L[0], p_L[1], p_L[2]])
        return P_crown

    def _fallback_veil_grid(self, kind):
        """Lightweight numpy-only analytical fallback for self-checks when Blender is not running."""
        P_crown = self.veil_crown_grid()
        nu, nv_c = P_crown.shape[:2]
        nc_hang = VEIL_HANG_NC[kind]
        nu_in = nu - 2
        u_vals = np.linspace(-1.0, 1.0, nu_in)
        z_hem_c, z_hem_s = VEIL_FALLBACK_HEM_Z[kind]
        x_hem_half = 0.5 * VEIL_FALLBACK_HEM_W[kind] - VEIL_BORDER_W
        G_in = np.zeros((nu_in, nv_c + nc_hang - 1, 3))
        G_in[:, :nv_c] = P_crown[1:-1]
        for i in range(nu_in):
            p_occ = P_crown[i + 1, -1]
            u = float(u_vals[i])
            x_hem = u * x_hem_half
            z_hem = z_hem_c + (z_hem_s - z_hem_c) * (u * u)
            ts = np.linspace(0.0, 1.0, nc_hang)[1:]
            xp = p_occ[0] + (x_hem - p_occ[0]) * ss(0.0, 0.55, ts)
            zp = p_occ[2] + (z_hem - p_occ[2]) * ts
            y_back = 0.088 + 0.035 * ss(-0.08, -0.22, zp)
            yp = p_occ[1] * (1.0 - ss(0.0, 0.45, ts)) + (y_back + VEIL_CLEAR) * ss(0.0, 0.45, ts)
            G_in[i, nv_c:] = np.column_stack([xp, yp, zp])
        nv = G_in.shape[1] + 1
        P = np.zeros((nu, nv, 3))
        P[1:-1, :-1] = G_in
        P[0, :nv_c] = P_crown[0]
        P[-1, :nv_c] = P_crown[-1]
        for j in range(nv_c, nv - 1):
            d_L = self._perp_out(G_in[0, j] - G_in[1, j], G_in[0, min(j + 1, nv - 2)] - G_in[0, j - 1])
            p_L = G_in[0, j] + VEIL_BORDER_W * d_L
            P[0, j] = p_L
            P[-1, j] = np.array([-p_L[0], p_L[1], p_L[2]])
        for i_in in range(nu_in):
            d_B = self._perp_out(G_in[i_in, -1] - G_in[i_in, -2],
                                 G_in[min(i_in + 1, nu_in - 1), -1] - G_in[max(i_in - 1, 0), -1])
            P[i_in + 1, -1] = G_in[i_in, -1] + VEIL_BORDER_W * d_B
        d_sc = self._perp_out(G_in[0, -1] - G_in[1, -1], G_in[0, -1] - G_in[0, -2])
        d_hc = self._perp_out(G_in[0, -1] - G_in[0, -2], G_in[1, -1] - G_in[0, -1])
        n_mit = (d_sc + d_hc) / max(1.0 + float(d_sc @ d_hc), VEIL_MITER_MIN_DENOM)
        p_cL = G_in[0, -1] + VEIL_BORDER_W * n_mit
        P[0, -1] = p_cL
        P[-1, -1] = np.array([-p_cL[0], p_cL[1], p_cL[2]])
        N = self._grid_normals(P, closed=False)
        yc = np.stack([arc(P[i]) for i in range(nu)])
        v_frac = np.tile(np.linspace(0.0, 1.0, nv)[None, :], (nu, 1))
        zw = P[:, :, 2] + self.band_z_world
        libre = np.where(np.arange(nv)[None, :] < nv_c, 0.0,
                         ss(VEIL_FREE_V_START, 1.0, v_frac) * ss(VEIL_FREE_Z[0], VEIL_FREE_Z[1], zw))
        libre[:, :2] = 0.0
        return P, N, yc, libre, None

    def _build_veil_grid(self):
        kind = self.st["veil"]
        if self.veil_mould_fn is not None:
            P, N, yc, libre, w_info = self.veil_mould_fn(kind, self.veil_crown_grid)
        else:
            P, N, yc, libre, w_info = self._fallback_veil_grid(kind)
        self.veil_grid = P
        self.veil_nrm = N
        self.veil_yc = yc
        self.veil_libre = libre
        self.veil_weights = w_info

    @staticmethod
    def _grid_normals(P, closed=False):
        P = np.asarray(P, float)
        nu, nv = P.shape[:2]
        fn = -np.cross(P[1:, 1:] - P[:-1, :-1], P[:-1, 1:] - P[1:, :-1])
        N = np.zeros_like(P)
        N[:-1, :-1] += fn
        N[1:, :-1] += fn
        N[1:, 1:] += fn
        N[:-1, 1:] += fn
        if closed:
            N[0] += N[-1]
            N[-1] = N[0]
        n = N / np.maximum(np.linalg.norm(N, axis=2), 1e-12)[..., None]
        if closed:
            if (n[:, 1] * radial(np.linspace(math.pi, -math.pi, nu))).sum(-1).mean() < 0.0:
                n = -n
        else:
            if n[nu // 2, -2, 1] < 0.0:
                n = -n
        return n


# ------------------------------------------------------------------ solid ornament & cloth builders

def _flame_outline(h, w):
    ts = np.linspace(0.0, TAU, FLAME_N, endpoint=False)
    xscale = (0.5 * w) / TEARDROP_MAX
    return np.stack([xscale * np.sin(ts) * np.abs(np.sin(0.5 * ts)),
                     h * (0.05 + 0.50 * np.cos(ts))], 1)


def _flame_solid(h, w, thick, tilt_back=0.0, curve_r=FLAME_CURVE_R):
    """3D bevelled teardrop flame curved slightly to hug the skull."""
    out = _flame_outline(h, w)
    secs = [
        (-thick * 0.22, out * 0.80),
        (0.0, out * 1.00),
        (thick * 0.42, out * 0.82),
        (thick * 0.78, out * 0.46),
        (thick * 1.00, out * 0.14),
    ]
    V, F = stack_sections(secs)
    # Curve back along local x and y, and tilt top back toward the crown (-local z = +Y in head frame)
    tb = math.radians(tilt_back)
    y_old = V[:, 1].copy()
    z_old = V[:, 2].copy()
    bend = 0.5 * (V[:, 0] ** 2 + np.maximum(y_old, 0.0) ** 2) / curve_r
    V[:, 1] = y_old * math.cos(tb) + z_old * math.sin(tb)
    V[:, 2] = -y_old * math.sin(tb) + z_old * math.cos(tb) - bend
    return V, F


def _cabochon_and_bezel():
    """Oval domed amber cabochon + thin gold bezel sitting on the diadem front."""
    ts = np.linspace(0.0, TAU, CAB_SEGS, endpoint=False)
    unit_ring = np.stack([np.cos(ts), np.sin(ts)], 1)
    # Amber cabochon dome
    cab_secs = [(-0.0004, unit_ring * (0.5 * CAB_W, 0.5 * CAB_H))]
    for j in range(CAB_RINGS):
        u = j / (CAB_RINGS - 1)
        r_sc = math.sqrt(max(0.006, 1.0 - 0.94 * u * u))
        z_v = CAB_D * math.sin(0.5 * math.pi * u)
        cab_secs.append((z_v, unit_ring * (0.5 * CAB_W * r_sc, 0.5 * CAB_H * r_sc)))
    Vc, Fc = stack_sections(cab_secs)
    # Gold bezel ring around the cabochon
    ro = (0.5 * CAB_W + CAB_BEZEL_PAD, 0.5 * CAB_H + CAB_BEZEL_PAD)
    ri = (0.5 * CAB_W - 0.0003, 0.5 * CAB_H - 0.0003)
    pts_in = unit_ring * ri
    pts_out = unit_ring * ro
    pts_mid = unit_ring * (0.5 * (ri[0] + ro[0]), 0.5 * (ri[1] + ro[1]))
    Vb = np.vstack([
        np.column_stack([pts_in, np.full(CAB_SEGS, -0.0003)]),
        np.column_stack([pts_out, np.full(CAB_SEGS, -0.0003)]),
        np.column_stack([pts_out, np.full(CAB_SEGS, CAB_BEZEL_H * 0.72)]),
        np.column_stack([pts_mid, np.full(CAB_SEGS, CAB_BEZEL_H)]),
        np.column_stack([pts_in, np.full(CAB_SEGS, CAB_BEZEL_H * 0.72)]),
    ])
    n = CAB_SEGS
    Fb = []
    for k in range(4):
        k1 = (k + 1) % 5 if k == 3 else k + 1
        for i in range(n):
            i1 = (i + 1) % n
            Fb.append((k * n + i, k * n + i1, k1 * n + i1, k1 * n + i))
    for i in range(n):
        i1 = (i + 1) % n
        Fb.append((4 * n + i, 4 * n + i1, i1, i))
    Nb = vnormals(Vb, Fb)
    if float(Nb[3 * n:4 * n, 2].mean()) < 0.0:
        Fb = [f[::-1] for f in Fb]
        Nb = -Nb
    return (Vc, Fc), (Vb, Fb, Nb)


def _torus_ring(centre, axis_out, axis_up, r_major, r_minor, segs=18, sides=8):
    """Small gold jump ring connecting bezel to hanging drop."""
    B = frame_at(axis_out, axis_up)
    pts = np.array([centre + B @ np.array([r_major * math.cos(g), r_major * math.sin(g), 0.0])
                    for g in np.linspace(0.0, TAU, segs, endpoint=False)])
    T = np.roll(pts, -1, 0) - np.roll(pts, 1, 0)
    T = T / np.maximum(np.linalg.norm(T, axis=1), 1e-12)[:, None]
    nn = B[:, 2]
    V, N, F = [], [], []
    for i in range(segs):
        o = np.cross(T[i], nn)
        for j in range(sides):
            w = TAU * j / sides
            d = math.cos(w) * o + math.sin(w) * nn
            V.append(pts[i] + r_minor * d)
            N.append(d)
    for i in range(segs):
        i1 = (i + 1) % segs
        for j in range(sides):
            j1 = (j + 1) % sides
            F.append((i * sides + j, i1 * sides + j, i1 * sides + j1, i * sides + j1))
    V, N = np.array(V), np.array(N)
    F = outward_by_normals(F, V, N)
    return V, F, N


def build_diadem(H, M):
    """Bevelled gold band built vertex-by-vertex on the sampled head+hair surface at the hairline."""
    st = H.st
    is_drop = st["diadem"] == "drop"
    bh = DROP_BAND_H if is_drop else DIADEM_H
    bt = DROP_BAND_T if is_drop else DIADEM_T
    bev = min(DIADEM_BEVEL, 0.35 * bh, 0.35 * bt)

    a = np.linspace(math.pi, -math.pi, DIADEM_NU + 1)
    share = (math.pi - a) / TAU
    rad = radial(a)
    h_a = H.diadem_band_height(a)

    # 9-point closed cross-section (first == last for clean closed ring wrap)
    prof_u = np.array([
        (0.0, -0.5 + bev / bh),
        (0.0, 0.5 - bev / bh),
        (bev, 0.5),
        (bt - bev, 0.5),
        (bt, 0.5 - bev / bh),
        (bt + DIADEM_CROWN_BOW, 0.0),
        (bt, -0.5 + bev / bh),
        (bt - bev, -0.5),
        (bev, -0.5),
        (0.0, -0.5 + bev / bh),
    ])

    nv = len(prof_u)
    P = np.zeros((len(a), nv, 3))
    for j in range(nv):
        dr, fz = prof_u[j]
        z_j = fz * h_a
        rr = H.diadem_inner(a, z_j) + dr
        P[:, j] = rad * rr[:, None]
        P[:, j, 2] = z_j
    P[-1] = P[0]
    N = H._grid_normals(P, closed=True)

    circ = float(arc(P[:, 5])[-1])
    v_arc = np.concatenate([[0.0], np.cumsum(np.hypot(np.diff(prof_u[:, 0]), np.diff(prof_u[:, 1] * bh)))])
    U = np.stack(np.broadcast_arrays((share * circ)[:, None], v_arc[None, :]), -1)
    M.grid(P, GOLD, N, U, turn=circ, closed=True, smooth=True, libre=0.0, part="diadem")


def _forehead_tilt_deg(H, a, min_deg=FLAME_MAIN_TILT_MIN, max_deg=FLAME_MAIN_TILT_MAX):
    """Backward tilt angle (deg) so flames stand proud in front of the veil while following forehead slope."""
    bh = float(H.diadem_band_height(a))
    r_bot = float(H.diadem_outer(a, -0.5 * bh))
    r_top = float(H.diadem_outer(a, 0.5 * bh))
    r_up = float(H._head_shell_r(a, 0.5 * bh + FLAME_SLOPE_DZ))
    slope_up = math.degrees(math.atan2(max(0.0, r_top - r_up), FLAME_SLOPE_DZ))
    slope_band = math.degrees(math.atan2(max(0.0, r_bot - r_top), max(bh, 1e-4)))
    return float(np.clip(max(slope_up, 0.65 * slope_band), min_deg, max_deg))


def _clear_flame_over_veil(H, V_w, a_rad, r_root, z_root):
    """Tilt a placed flame slightly forward around its band-top root if any upper vertex enters FLAME_VEIL_CLEAR."""
    above = V_w[:, 2] > z_root + 0.0025
    if not above.any():
        return V_w
    az_v = np.arctan2(V_w[above, 0], -V_w[above, 1])
    r_v = np.hypot(V_w[above, 0], V_w[above, 1])
    r_need = H._head_shell_r(az_v, V_w[above, 2]) + FLAME_VEIL_CLEAR
    deficit = r_need - r_v
    if deficit.max() <= 0.0:
        return V_w
    dz = np.maximum(V_w[above, 2] - z_root, 0.006)
    ang = min(math.radians(FLAME_VEIL_TILT_CAP_DEG), float(np.max(deficit / dz)) + 0.015)
    n_r = radial(a_rad)
    piv = n_r * r_root + np.array([0.0, 0.0, z_root])
    rel = V_w - piv
    dr = rel @ n_r
    dz_all = rel[:, 2]
    ca, sa = math.cos(ang), math.sin(ang)
    dr_new = dr * ca + dz_all * sa
    dz_new = -dr * sa + dz_all * ca
    return piv + rel + np.outer(dr_new - dr, n_r) + np.column_stack([np.zeros(len(V_w)), np.zeros(len(V_w)), dz_new - dz_all])


def build_ornaments(H, M):
    """Central flame + amber cabochon + temple flames (or seven_flames, drop, or tall_coif flame)."""
    st = H.st
    bh0 = float(H.diadem_band_height(0.0))
    cab_z = CAB_Z_OFF if (not st["coif"] and st["diadem"] != "drop") else 0.0
    r_front_mid = float(H.diadem_outer(0.0, cab_z))
    r_front_top = float(H.diadem_outer(0.0, 0.5 * bh0))
    r_front_bot = float(H.diadem_outer(0.0, -0.5 * bh0))
    band_slope = math.atan2(r_front_bot - r_front_top, max(bh0, 1e-4))
    n_front = np.array([0.0, -math.cos(band_slope), math.sin(band_slope)])
    p_front = np.array([0.0, -r_front_mid, cab_z])
    B_front = frame_at(n_front)

    # Central amber cabochon + bezel on diadem front (all styles)
    (Vc, Fc), (Vb, Fb, Nb) = _cabochon_and_bezel()
    Vc_w = Vc @ B_front.T + p_front
    Vb_w = Vb @ B_front.T + p_front
    M.add(Vc_w, Fc, AMBER, vnormals(Vc_w, Fc), smooth=True, part="cabochon")
    M.add(Vb_w, Fb, GOLD, Nb @ B_front.T, smooth=True, part="diadem")

    if st["coif"]:
        i_f = COIF_NU // 2
        z_grid = H.coif_grid[i_f, :, 2]
        j_f = int(np.argmin(np.abs(z_grid - COIF_FLAME_Z_OFF)))
        p_cf = H.coif_grid[i_f, j_f].copy()
        n_cf = H.coif_nrm[i_f, j_f]
        p_cf = p_cf - n_cf * 0.0005
        B_cf = frame_at(n_cf)
        Vf, Ff = _flame_solid(COIF_FLAME_H, COIF_FLAME_W, COIF_FLAME_T, tilt_back=2.0, curve_r=0.14)
        Vf_w = Vf @ B_cf.T + p_cf
        M.add(Vf_w, Ff, GOLD, smooth=False, part="flame")
        return

    mode = st["diadem"]
    if mode == "flame":
        tilt_c = _forehead_tilt_deg(H, 0.0)
        Vf, Ff = _flame_solid(FLAME_MAIN_H, FLAME_MAIN_W, FLAME_MAIN_T, tilt_back=tilt_c)
        z_anchor = 0.5 * bh0 - FLAME_MAIN_Z_SINK + 0.45 * FLAME_MAIN_H
        p_base = np.array([0.0, -r_front_top + 0.0004, z_anchor])
        Vf_w = Vf @ frame_at(np.array([0.0, -1.0, 0.0])).T + p_base
        Vf_w = _clear_flame_over_veil(H, Vf_w, 0.0, r_front_top - 0.0004, 0.5 * bh0)
        M.add(Vf_w, Ff, GOLD, smooth=False, part="flame")
        for s in (1.0, -1.0):
            a_s = s * FLAME_SIDE_A
            bh_s = float(H.diadem_band_height(a_s))
            r_s = float(H.diadem_outer(a_s, 0.5 * bh_s))
            n_s = radial(a_s)
            z_s = 0.5 * bh_s - FLAME_SIDE_Z_SINK + 0.45 * FLAME_SIDE_H
            p_s = n_s * (r_s - 0.0004) + np.array([0.0, 0.0, z_s])
            Bs = frame_at(n_s)
            tilt_s = _forehead_tilt_deg(H, a_s, min_deg=FLAME_SIDE_TILT_MIN, max_deg=FLAME_SIDE_TILT_MAX)
            Vs, Fs = _flame_solid(FLAME_SIDE_H, FLAME_SIDE_W, FLAME_SIDE_T, tilt_back=tilt_s)
            Vs_w = Vs @ Bs.T + p_s
            Vs_w = _clear_flame_over_veil(H, Vs_w, a_s, r_s - 0.0004, 0.5 * bh_s)
            M.add(Vs_w, Fs, GOLD, smooth=False, part="flame")

    elif mode == "seven_flames":
        for a_k, h_k in zip(SEVEN_ANGLES, SEVEN_HEIGHTS):
            bh_k = float(H.diadem_band_height(a_k))
            r_k = float(H.diadem_outer(a_k, 0.5 * bh_k))
            n_k = radial(a_k)
            z_k = 0.5 * bh_k - FLAME_MAIN_Z_SINK + 0.45 * h_k
            p_k = n_k * (r_k - 0.0006) + np.array([0.0, 0.0, z_k])
            Bk = frame_at(n_k)
            tilt_k = _forehead_tilt_deg(H, a_k)
            Vk, Fk = _flame_solid(h_k, h_k * SEVEN_WIDTH_RATIO, SEVEN_THICK, tilt_back=tilt_k)
            if a_k != 0.0:
                ang_f = -a_k * SEVEN_TILT_K
                cf, sf = math.cos(ang_f), math.sin(ang_f)
                x0, y0 = Vk[:, 0].copy(), Vk[:, 1].copy()
                Vk[:, 0] = x0 * cf - y0 * sf
                Vk[:, 1] = x0 * sf + y0 * cf
            Vk_w = Vk @ Bk.T + p_k
            Vk_w = _clear_flame_over_veil(H, Vk_w, a_k, r_k - 0.0006, 0.5 * bh_k)
            M.add(Vk_w, Fk, GOLD, smooth=False, part="flame")

    elif mode == "drop":
        p_ring = np.array([0.0, -r_front_bot - 0.0005, -0.5 * bh0 - 0.0012])
        Vr, Fr, Nr = _torus_ring(p_ring, np.array([1.0, 0.0, 0.0]), np.array([0.0, 0.0, 1.0]),
                                 DROP_RING_R, DROP_RING_WIRE)
        M.add(Vr, Fr, GOLD, Nr, smooth=True, part="flame")
        r_below = float(H._band_surface_r(0.0, DROP_Z_OFF)) + DROP_CLEAR_OUT
        Vd, Fd = _flame_solid(DROP_H, DROP_W, DROP_T, tilt_back=-6.0, curve_r=0.20)
        Vd[:, 1] = -Vd[:, 1]
        Fd = [f[::-1] for f in Fd]
        Vd_w = Vd @ frame_at(np.array([0.0, -1.0, 0.0])).T + np.array([0.0, -r_below, DROP_Z_OFF])
        M.add(Vd_w, Fd, GOLD, smooth=False, part="flame")


def build_coif(H, M):
    """Tall stiff white linen priestess coif rising 9 cm (tall_coif rare roll)."""
    P, N = H.coif_grid, H.coif_nrm
    nu, nv = P.shape[:2]
    a = H.coif_a
    share = (math.pi - a) / TAU
    circ = float(arc(P[:, 0])[-1])
    v_len = np.zeros((nu, nv))
    for i in range(nu):
        v_len[i] = arc(P[i])
    U = np.stack([np.tile((share * circ)[:, None], (1, nv)), v_len], -1)

    # Outer white linen + top border band along front crest
    M.grid(P[:, :-1], LINEN, N[:, :-1], U[:, :-1], turn=circ, closed=True, smooth=True, libre=0.0, part="coif")
    # Closed top pole at exact apex centre
    c = nu - 1
    nv_m = nv - 1
    base = M.n - c * nv_m
    tip = M.n
    pole_f = [(base + i * nv_m + nv_m - 1 - tip, base + ((i + 1) % c) * nv_m + nv_m - 1 - tip, 0) for i in range(c)]
    pole_pt = np.array([[0.0, 0.0, float(P[:, -1, 2].mean())]])
    pole_n = np.array([[0.0, 0.0, 1.0]])
    M.add(pole_pt, pole_f, LINEN, pole_n, [(circ * 0.5, float(v_len[0, -1]))], smooth=True, part="coif")
    V_all = np.vstack(M.V)
    q = M.F[-1]
    if float(np.cross(V_all[q[1]] - V_all[q[0]], V_all[q[2]] - V_all[q[0]])[2]) < 0.0:
        M.F[-c:] = [f[::-1] for f in M.F[-c:]]

    # Inner silk lining on lower 4 cm so underside never looks hollow
    rows_in = min(5, nv - 1)
    Pi = (P[:, :rows_in] - N[:, :rows_in] * COIF_THICK).copy()
    Pi[:, 0, 2] -= 0.0005
    M.grid(Pi, SILK, -N[:, :rows_in], U[:, :rows_in], turn=circ, closed=True, smooth=True, libre=0.0, part="coif")


def build_veil(H, M):
    """Single-layer bone-white linen veil with exact 1 cm border along free edges and `libre` for Unity Cloth."""
    P, N = H.veil_grid, H.veil_nrm
    nu, nv = P.shape[:2]
    bmat = BORDER_SLOTS[H.st["border"]]

    # Metric UV across (u, v)
    U = np.zeros((nu, nv, 2))
    for j in range(nv):
        U[:, j, 0] = arc(P[:, j])
    for i in range(nu):
        U[i, :, 1] = arc(P[i, :])

    # Face materials: 1 cm border sewn along the entire curved free edge (left, hem, right); front tucked under diadem
    mat_grid = np.full((nu - 1, nv - 1), LINEN, dtype=int)
    mat_grid[0, :] = bmat
    mat_grid[-1, :] = bmat
    mat_grid[:, -1] = bmat

    M.grid(P, mat_grid, N, U, turn=0.0, closed=False, smooth=True, libre=H.veil_libre, part="veil")


def assemble_mesh(st, R_scalp, body_back_fn=None, full_back_fn=None, band_r_fn=None, env_r_fn=None,
                  shoulder_top_fn=None, skull_hat=None, band_z_world=1.605, veil_sim_fn=None, veil_mould_fn=None):
    """Assembly of the headdress mesh in hat frame."""
    H = Tocado(
        st,
        R_scalp,
        body_back_fn=body_back_fn,
        full_back_fn=full_back_fn,
        band_r_fn=band_r_fn,
        env_r_fn=env_r_fn,
        shoulder_top_fn=shoulder_top_fn,
        skull_hat=skull_hat,
        band_z_world=band_z_world,
        veil_sim_fn=veil_sim_fn,
        veil_mould_fn=veil_mould_fn,
    )
    M = Mesh()
    build_diadem(H, M)
    if st["coif"]:
        build_coif(H, M)
    build_ornaments(H, M)
    if st["veil"] != "none":
        build_veil(H, M)
    return H, M


# ------------------------------------------------------------------ Pillow sheets (system Python)

def sheets(h=480):
    """Assemble tocado.png and tocado_semillas.png from rendered tiles using Pillow."""
    from PIL import Image, ImageDraw, ImageFont
    os.makedirs(GALLERY, exist_ok=True)
    try:
        font = ImageFont.truetype("arial.ttf", max(14, round(h * 0.042)))
    except OSError:
        font = ImageFont.load_default()

    def paste_grid(name, rows, labels=None, cell_w=None, cell_h=None):
        cw = cell_w or h
        ch = cell_h or h
        missing = [t for r in rows for t in r if not os.path.exists(os.path.join(TILES, t + ".png"))]
        if missing:
            print("faltan fotos para %s:" % name, missing[:5])
            return
        lh = max(24, round(ch * 0.085)) if labels else 0
        cols = max(len(r) for r in rows)
        W = Image.new("RGB", (cw * cols, (ch + lh) * len(rows)), (192, 196, 204))
        d = ImageDraw.Draw(W)
        for j, r in enumerate(rows):
            for i, t in enumerate(r):
                im = Image.open(os.path.join(TILES, t + ".png")).convert("RGB").resize((cw, ch), Image.LANCZOS)
                W.paste(im, (i * cw, j * (ch + lh)))
                if labels and labels[j][i]:
                    d.text((i * cw + 8, j * (ch + lh) + ch + 4), labels[j][i], fill=(25, 25, 30), font=font)
        out = os.path.join(GALLERY, name)
        W.save(out)
        print(name, W.size)

    # tocado.png: row 0 solo + custodia s0 (3/4 and espalda if rendered) or sit; rows 1..4 hairstyles (front, 3/4, profile, back, sitting)
    has_cust_q = os.path.exists(os.path.join(TILES, "custodia_q.png"))
    has_cust_e = os.path.exists(os.path.join(TILES, "custodia_e.png"))
    if has_cust_q and has_cust_e:
        row0 = ["solo_f", "solo_q", "solo_p", "solo_e", "custodia_q", "custodia_e"]
        lbl0 = ["solo frente", "solo 3/4", "solo perfil", "solo espalda", "custodia s0: 3/4", "custodia s0: espalda"]
        cw = 260
    else:
        col4_tile = "custodia_q" if has_cust_q else ("pelo_%s_s" % SHEET_HAIRS[0])
        col4_lbl = "custodia s0: 3/4" if has_cust_q else ("sentada (%s)" % SHEET_HAIRS[0])
        row0 = ["solo_f", "solo_q", "solo_p", "solo_e", col4_tile]
        lbl0 = ["solo frente", "solo 3/4", "solo perfil", "solo espalda", col4_lbl]
        cw = 310
    rows_main = [row0]
    labs_main = [lbl0]
    for st_h in SHEET_HAIRS:
        rows_main.append(["pelo_%s_%s" % (st_h, v) for v in ("f", "q", "p", "e", "s")])
        labs_main.append(["%s: %s" % (st_h, lv) for lv in ("frente", "3/4", "perfil", "espalda", "sentada")])
    paste_grid("tocado.png", rows_main, labs_main, cell_w=cw, cell_h=cw)

    # tocado_semillas.png: 8 seeds (front + 3/4 paired + 1 Spanish label line per seed)
    pairs = []
    for sd in SHEET_SEEDS:
        f_p = os.path.join(TILES, "sem_s%d_f.png" % sd)
        q_p = os.path.join(TILES, "sem_s%d_34.png" % sd)
        if not (os.path.exists(f_p) and os.path.exists(q_p)):
            print("faltan fotos de semillas:", sd)
            return
        im_f = Image.open(f_p).convert("RGB").resize((370, 370), Image.LANCZOS)
        im_q = Image.open(q_p).convert("RGB").resize((370, 370), Image.LANCZOS)
        lh = 34
        pair = Image.new("RGB", (740, 370 + lh), (192, 196, 204))
        pair.paste(im_f, (0, 0))
        pair.paste(im_q, (370, 0))
        d = ImageDraw.Draw(pair)
        d.text((10, 370 + 6), label_es(sd, variant(sd)), fill=(25, 25, 30), font=font)
        pairs.append(pair)
    board = Image.new("RGB", (1480, len(pairs) // 2 * (370 + 34)), (192, 196, 204))
    for idx, pr in enumerate(pairs):
        board.paste(pr, ((idx % 2) * 740, (idx // 2) * (370 + 34)))
    out_s = os.path.join(GALLERY, "tocado_semillas.png")
    board.save(out_s)
    print("tocado_semillas.png", board.size)


if __name__ == "__main__" and "hojas" in sys.argv and "--" not in sys.argv:
    sheets()
    sys.exit(0)


# ------------------------------------------------------------------ numpy-only self-check

if __name__ == "__main__" and "bpy" not in sys.modules:
    try:
        import bpy      # noqa: F401
    except ImportError:
        assert len(SHEET_SEEDS) == 8 and SHEET_SEEDS[0] == 0, SHEET_SEEDS
        covered = {k: set() for k in ("diadem", "veil", "border", "coif")}
        for sd in SHEET_SEEDS:
            cfg = variant(sd)
            for k in covered:
                covered[k].add(cfg[k])
            H_, M_ = assemble_mesh(cfg, lambda a: 0.104 + 0.008 * (1.0 - np.cos(a)) / 2.0)
            V_ = np.vstack(M_.V)
            N_ = np.vstack(M_.N)
            assert np.isfinite(V_).all() and np.isfinite(N_).all()
            assert max(max(f) for f in M_.F) < len(V_) and min(min(f) for f in M_.F) >= 0
            nz = (N_ * N_).sum(1) > 0.25
            assert abs(np.linalg.norm(N_[nz], axis=1) - 1.0).max() < 1e-6
            print("semilla %4d: %-38s  verts %4d  caras %4d" % (
                sd, label_es(sd, cfg), len(V_), len(M_.F)))
        assert covered["diadem"] == set(DIADEMS)
        assert covered["veil"] == set(VEILS)
        assert covered["border"] == set(BORDERS)
        assert covered["coif"] == {False, True}
        coif_count = sum(1 for sd in range(seeds()) if variant(sd)["coif"])
        print("OK: %d semillas (toca alta %d/%d = %.2f%%), SHEET_SEEDS=%s" % (
            seeds(), coif_count, seeds(), 100.0 * coif_count / seeds(), SHEET_SEEDS))
        sys.exit(0)


# ------------------------------------------------------------------ Blender runtime

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import abrigo_mago as am  # noqa: E402
import adornos  # noqa: E402
import armadura_brazos as ab  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_tela as at  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_casco as fc  # noqa: E402
import femenina_peto as fp  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import gotica_casco as gc  # noqa: E402
import malla_ligera as ml  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402


def mats():
    """Reuse custodia_sanador.py materials (gold, gold_trim, linen with LINEN_*, silk, accents) + amber cabochon."""
    pre = "custodia_"
    cloth = lambda n, col, fab, sheen=0.25: pp.pbr_mat(pre + n, dict(at.DECOR_BORDE, col=col, emit=0.0, **fab), sheen=sheen)     # noqa: E731
    linen_cfg = dict(src="rough_linen", rep=LINEN_REP, nor=LINEN_NOR, mix=LINEN_MIX, grain=LINEN_GRAIN, rough=LINEN_ROUGH)
    satin_cfg = dict(src="crepe_satin", rep=5.0, nor=1.8, mix=0.40, grain=3.5, rough=(0.46, 0.78))
    gold_cloth_cfg = dict(src="rough_linen", rep=5.5, nor=1.8, mix=0.45, grain=3.5, rough=(0.38, 0.68))

    gold = pp.pbr_mat(pre + "oro", dict(pp.SOFT["acero_borde"], col=PAL["gold"], grain=3.0, mix=0.40, nor=1.2, rough=(0.22, 0.48), emit=0.16))
    amber = pp.pbr_mat(pre + "ambar", dict(pp.SOFT["acero_borde"], col=PAL["amber"], metal=0.0, grain=1.8, mix=0.22, nor=0.4, rough=(0.06, 0.22), emit=0.28))
    linen = cloth("lino", PAL["linen"], linen_cfg, LINEN_SHEEN)
    silk = cloth("seda", PAL["silk"], satin_cfg, 0.32)
    gold_trim = cloth("ribete_oro", PAL["gold_trim"], gold_cloth_cfg, 0.35)
    accents = [cloth("acento_" + name, ACCENT_SRGB[name], linen_cfg, 0.22) for name in ACCENT_NAMES]

    for m in [linen, silk, gold_trim] + accents:
        adornos.wrinkle(m)

    return [gold, amber, linen, silk, gold_trim] + accents


def _upper_hull_2d(P):
    """Upper concave hull of 2D points sorted by increasing r (ported from capucha_ligera.upper_hull)."""
    H = []
    for p in P:
        while len(H) >= 2 and (H[-1][0] - H[-2][0]) * (p[1] - H[-2][1]) - (H[-1][1] - H[-2][1]) * (p[0] - H[-2][0]) >= 0.0:
            H.pop()
        H.append(p)
    return np.array(H)


def _walk_2d(H, L, n):
    """Resample 2D polyline H along arc length 0..L into n points (ported from capucha_ligera.walk)."""
    seg = np.linalg.norm(np.diff(H, axis=0), axis=1)
    c = np.concatenate([[0.0], np.cumsum(seg)])
    L_use = min(float(L), float(c[-1]))
    q = np.linspace(0.0, L_use, n)
    return np.stack([np.interp(q, c, H[:, k]) for k in (0, 1)], 1)


def _posed_bvh(objs, extra=()):
    """Evaluated world-space BVHTree of objs + optional (V, T) extras."""
    dg = bpy.context.evaluated_depsgraph_get()
    V, F = [], []
    for o in objs:
        e = o.evaluated_get(dg)
        me = e.to_mesh()
        me.calc_loop_triangles()
        b = len(V)
        V += [tuple(e.matrix_world @ v.co) for v in me.vertices]
        F += [tuple(b + int(i) for i in t.vertices) for t in me.loop_triangles]
        e.to_mesh_clear()
    for Vx, Tx in extra:
        b = len(V)
        V += [tuple(p) for p in Vx]
        F += [tuple(b + int(i) for i in t) for t in Tx]
    return BVHTree.FromPolygons(V, F), np.array(V), np.array(F)


def _bary_of(P, tri, loc):
    """Barycentric weights of point `loc` on triangle `tri` in `P`."""
    a, b, c = P[tri[0]], P[tri[1]], P[tri[2]]
    v0, v1, v2 = b - a, c - a, loc - a
    d00 = float(v0 @ v0)
    d01 = float(v0 @ v1)
    d11 = float(v1 @ v1)
    d20 = float(v2 @ v0)
    d21 = float(v2 @ v1)
    denom = d00 * d11 - d01 * d01
    if abs(denom) > 1e-16:
        v = (d11 * d20 - d01 * d21) / denom
        w = (d00 * d21 - d01 * d20) / denom
        u = 1.0 - v - w
        if u >= -1e-4 and v >= -1e-4 and w >= -1e-4:
            bw = np.clip([u, v, w], 0.0, 1.0)
            s = float(bw.sum())
            if s > 1e-9:
                return bw / s
    return np.full(3, 1.0 / 3.0)


def _push_out_bvh(bvh, V, clear, N=None):
    """Push points inside `clear` of `bvh` out along `N` (when aligned) else collider normal (capucha_ligera.push_out)."""
    V = V.copy()
    for k, p in enumerate(V):
        loc, n, _, _ = bvh.find_nearest(Vector(p), VEIL_FIND_NEAR_MAX)
        if loc is None:
            continue
        sd = float((Vector(p) - loc).dot(n))
        if sd < clear:
            out = n if N is None or float(Vector(N[k]).dot(n)) < VEIL_NORMAL_MIN_DOT else Vector(N[k])
            V[k] = np.array(Vector(p) + out * min(clear - sd, VEIL_PUSH_MAX))
    return V


def _cape_out(bvh, G, nck, clear):
    """Push hanging veil rows (j > nck) out of dressed body/bodice along smoothed sheet normals (capucha_ligera.cape_out)."""
    nu, nv = G.shape[:2]
    n = np.cross(np.gradient(G, axis=0), np.gradient(G, axis=1))
    n = n / np.maximum(np.linalg.norm(n, axis=2), 1e-12)[:, :, None]
    mid_i = nu // 2
    mid_j = min(nck + VEIL_NORM_CHECK_ROW, nv - 2)
    if float(n[mid_i, mid_j, 1]) < 0.0:
        n = -n
    for _ in range(VEIL_NORM_SMOOTH):
        n[1:-1, 1:-1] = 0.2 * (n[1:-1, 1:-1] + n[:-2, 1:-1] + n[2:, 1:-1] + n[1:-1, :-2] + n[1:-1, 2:])
    n /= np.maximum(np.linalg.norm(n, axis=2), 1e-12)[:, :, None]
    n[:, :nck + VEIL_SEAM_NO_NORM_ROWS] = 0.0   # near the crown seam use surface normal (prevents spikes)
    G = G.copy()
    hang_slice = slice(nck + 1, nv)
    nh = nv - (nck + 1)
    if nh > 0:
        G[:, hang_slice] = _push_out_bvh(
            bvh, G[:, hang_slice].reshape(-1, 3), clear, n[:, hang_slice].reshape(-1, 3)
        ).reshape(nu, nh, 3)
    return G


def _veil_cape_panel(bvh, seam_w, kind, nc):
    """Build hanging veil columns from crown seam `seam_w` (nu_in, 3) over dressed shoulders & upper back (arms down).
    Outer columns fan laterally from behind the ears over the trapezius onto the shoulder tops, then fall behind arms."""
    axis = np.array(VEIL_AXIS, float)
    nu_in = len(seam_w)
    out = np.zeros((nu_in, nc, 3))
    max_len = VEIL_MOULD_LEN[kind]
    hang_side = VEIL_HANG_SIDE[kind]
    u_cols = np.linspace(-1.0, 1.0, nu_in)

    def room_at(z_val, back_w):
        w_down = float(ss(VEIL_NAPE_FADE_Z[0], VEIL_NAPE_FADE_Z[1], z_val))
        nape_r = VEIL_SIDE_NAPE_ROOM + (VEIL_NAPE_ROOM - VEIL_SIDE_NAPE_ROOM) * back_w
        return nape_r * (1.0 - w_down) + VEIL_CLEAR * w_down

    for i, p in enumerate(seam_w):
        d = p[:2] - axis
        rho0 = float(np.linalg.norm(d))
        phi_seam = math.atan2(abs(float(d[0])), -float(d[1]))
        u_c = float(u_cols[i])
        sx = 1.0 if u_c > 0.0 else (-1.0 if u_c < 0.0 else (1.0 if d[0] >= 0.0 else -1.0))
        u_abs = abs(u_c)
        phi_sh = math.pi - (math.pi - VEIL_SH_PHI) * (u_abs ** VEIL_PHI_EXP)
        phi_hem = math.pi - (math.pi - VEIL_HEM_PHI) * (u_abs ** VEIL_PHI_EXP)
        back_w = float(ss(VEIL_SIDE_PHI[0], VEIL_SIDE_PHI[1], phi_sh))
        hang_col = hang_side + (VEIL_HANG_BACK - hang_side) * (back_w ** VEIL_HANG_SIDE_POW)

        def u_at_phi(phi_v):
            return np.array((sx * math.sin(phi_v), -math.cos(phi_v)), float)

        # Stage 1: descend from crown seam to VEIL_NAPE_Z while fanning side azimuths out over the trapezius
        r, z = rho0, float(p[2])
        upper = [(r, z, phi_seam)]
        while z - VEIL_COL_STEP_Z > VEIL_NAPE_Z:
            z -= VEIL_COL_STEP_Z
            w_phi = float(ss(float(p[2]), VEIL_NAPE_Z, z))
            phi_z = phi_seam + (phi_sh - phi_seam) * w_phi
            u_z = u_at_phi(phi_z)
            q = axis + u_z * VEIL_RAY_START
            hit = bvh.ray_cast(Vector((float(q[0]), float(q[1]), z)), Vector((-float(u_z[0]), -float(u_z[1]), 0.0)), VEIL_RAY_START)
            r_b = (VEIL_RAY_START - float(hit[3])) if (hit[0] is not None and VEIL_RAY_START - float(hit[3]) < VEIL_SH_RAY_MAX) else 0.0
            r = max(r_b + room_at(z, back_w), r - VEIL_NAPE_HANG * VEIL_COL_STEP_Z)
            upper.append((r, z, phi_z))
        u_sh = u_at_phi(phi_sh)
        q_nape = axis + u_sh * VEIL_RAY_START
        hit_nape = bvh.ray_cast(Vector((float(q_nape[0]), float(q_nape[1]), VEIL_NAPE_Z)),
                                Vector((-float(u_sh[0]), -float(u_sh[1]), 0.0)), VEIL_RAY_START)
        r_bn = (VEIL_RAY_START - float(hit_nape[3])) if (hit_nape[0] is not None and VEIL_RAY_START - float(hit_nape[3]) < VEIL_SH_RAY_MAX) else 0.0
        r_nape = max(r_bn + room_at(VEIL_NAPE_Z, back_w), r - VEIL_NAPE_HANG * max(z - VEIL_NAPE_Z, 0.0))

        # Stage 2: taut upper hull of the dressed shoulders & trapezius seen from above (capped at VEIL_SH_MAX_R)
        pts = [np.array((r_nape, VEIL_NAPE_Z))]
        for r_scan in np.arange(r_nape + VEIL_COL_STEP_R, VEIL_SH_MAX_R + 0.5 * VEIL_COL_STEP_R, VEIL_COL_STEP_R):
            q = axis + u_sh * float(r_scan)
            hit = bvh.ray_cast(Vector((float(q[0]), float(q[1]), VEIL_NAPE_Z + VEIL_COL_RAY_Z_PAD)),
                               Vector((0.0, 0.0, -1.0)), VEIL_COL_RAY_DIST)
            if hit[0] is not None and VEIL_NAPE_Z - float(hit[0].z) < VEIL_SH_DROP_MAX:
                pts.append(np.array((float(r_scan), float(hit[0].z) + VEIL_SH_CLEAR)))
        H_sh = _upper_hull_2d(np.array(pts))
        end = H_sh[-1]

        # Stage 3: fall & drape behind the arms over the shoulder blades toward hem
        r_f = float(end[0]) + (VEIL_COL_STEP_R if len(H_sh) > 1 else 0.0)
        z_f = float(end[1]) - VEIL_COL_STEP_Z
        z_sh_end = float(end[1])
        sh_pts = [(float(pt[0]), float(pt[1]), phi_sh) for pt in H_sh]
        fall = []
        r_cap_side = VEIL_SH_MAX_R + VEIL_SIDE_FALL_PAD * (1.0 - back_w)
        while z_f > float(p[2]) - VEIL_COL_MAX_DROP:
            w_hem_phi = float(ss(z_sh_end, z_sh_end - VEIL_PHI_HEM_DZ, z_f))
            phi_z = phi_sh + (phi_hem - phi_sh) * w_hem_phi
            u_z = u_at_phi(phi_z)
            q = axis + u_z * VEIL_RAY_START
            hit = bvh.ray_cast(Vector((float(q[0]), float(q[1]), z_f)), Vector((-float(u_z[0]), -float(u_z[1]), 0.0)), VEIL_RAY_START)
            r_hit_raw = (VEIL_RAY_START - float(hit[3])) if hit[0] is not None else 0.0
            r_hit = (r_hit_raw + room_at(z_f, back_w)) if (
                hit[0] is not None and r_hit_raw < min(r_f + VEIL_HORIZ_MARGIN, r_cap_side)) else 0.0
            r_f = max(r_hit, r_f - hang_col * VEIL_COL_STEP_Z)
            fall.append((r_f, z_f, phi_z))
            z_f -= VEIL_COL_STEP_Z

        all_pts = upper + sh_pts + fall
        P_3d = np.array([
            (axis[0] + r_k * sx * math.sin(phi_k), axis[1] - r_k * math.cos(phi_k), z_k)
            for r_k, z_k, phi_k in all_pts
        ], float)
        s_3d = arc(P_3d)
        L_use = min(max_len, float(s_3d[-1]))
        q_s = np.linspace(0.0, L_use, nc)
        out[i] = np.column_stack([np.interp(q_s, s_3d, P_3d[:, k]) for k in range(3)])
    return out


class Head:
    """Head frame on humano_f: bare skull dome + moulded veil over dressed shoulders + capucha_ligera hair tuck."""

    def __init__(self, body, rig):
        pg.reset_pose(rig)
        self.body = body
        self.rig = rig
        self._veil_mould_cache = {}
        self._chest_down_cache = None
        self._chest_down_loaded = False
        me = body.data
        kb = me.shape_keys.key_blocks
        B = np.array([v.co for v in kb[0].data])
        self.skin_groups = [g.name for g in body.vertex_groups]
        ng = len(self.skin_groups)
        Wb = np.zeros((len(B), ng), float)
        for vi, v in enumerate(me.vertices):
            for x in v.groups:
                Wb[vi, x.group] = x.weight
        w_sum = Wb.sum(1)
        nz = w_sum > 1e-9
        Wb[nz] /= w_sum[nz, None]
        self.skin_Wb = Wb

        g_head = body.vertex_groups["Head"].index
        w_head = Wb[:, g_head]
        arm_groups = {body.vertex_groups[n].index for n in (
            "LeftUpperArm", "RightUpperArm",
            "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand"
        ) if n in body.vertex_groups}
        w_arm = np.array([sum(x.weight for x in v.groups if x.group in arm_groups) for v in me.vertices])
        me.calc_loop_triangles()
        T_head = [t.vertices[:] for t in me.loop_triangles if min(w_head[list(t.vertices)]) > 0.6]
        T_body = [t.vertices[:] for t in me.loop_triangles if max(w_arm[list(t.vertices)]) < 0.45]
        T_full = [t.vertices[:] for t in me.loop_triangles]

        shapes = [B] + [np.array([v.co for v in kb[k].data]) for k in list(pv.KEYS_FACE) if k in kb]
        self.trees = [BVHTree.FromPolygons([tuple(p) for p in S], T_head) for S in shapes]
        self.body_tree = BVHTree.FromPolygons([tuple(p) for p in B], T_body)
        self.full_body_tree = BVHTree.FromPolygons([tuple(p) for p in B], T_full)
        self.full_body_verts = B
        self.full_body_tris = np.array(T_full, dtype=int)
        self.full_body_nrm = vnormals(B, T_full)
        self.scalp_tree = self.trees[0]

        idx = np.unique(np.array(T_head))
        top = float(B[idx, 2].max())
        self.hc = np.array(fc.HEAD_C)
        g = math.radians(SIT["tilt"])
        up = np.array([0.0, math.sin(g), math.cos(g)])
        bk = np.array([0.0, math.cos(g), -math.sin(g)])
        self.X = np.stack([[1.0, 0.0, 0.0], bk, up], 1)
        y0 = 0.5 * (float(B[idx[B[idx, 2] > top - 0.10], 1].min()) + float(B[idx[B[idx, 2] > top - 0.10], 1].max()))
        self.C = np.array([0.0, y0 + SIT["back"], top - SIT["drop"]])
        self.skull_hat = self.to_hat(self.hc)

        a = np.linspace(-math.pi, math.pi, DIADEM_NU, endpoint=False)
        hs_band = np.linspace(*BAND_MEASURE_H)
        r_skin_band = np.array([[self.ray(x, h) for h in hs_band] for x in a])
        r_skin_band = np.maximum(r_skin_band, r_skin_band[::-1].take(range(-1, len(r_skin_band) - 1), axis=0))
        r_mid = r_skin_band[:, len(hs_band) // 2]
        self.tab = (np.append(a, math.pi), np.append(r_mid, r_mid[0]))
        self.band_grid = r_skin_band
        self.band_hs = hs_band
        self.band_as = a

        # Spherical skull collision envelope (az, el) around skull centre hc (bare skull + fixed ease, smoothed)
        self.env_az = np.linspace(-math.pi, math.pi, ENV_AZ_N, endpoint=False)
        self.env_el = np.linspace(ENV_EL_MIN, ENV_EL_MAX, ENV_EL_N)
        az_g, el_g = np.meshgrid(self.env_az, self.env_el, indexing="ij")
        dirs_hat = np.stack([np.cos(el_g) * np.sin(az_g), -np.cos(el_g) * np.cos(az_g), np.sin(el_g)], -1)
        dirs_world = dirs_hat @ self.X.T

        env_skin = np.zeros(dirs_world.shape[:2])
        for i in range(dirs_world.shape[0]):
            for j in range(dirs_world.shape[1]):
                dw = dirs_world[i, j]
                o = self.hc + dw * HEAD_RAY_START
                best = 0.0
                for t in self.trees:
                    hit = t.ray_cast(Vector(o), Vector(-dw), HEAD_RAY_START)
                    if hit[0] is not None:
                        best = max(best, HEAD_RAY_START - hit[3])
                env_skin[i, j] = best
        env_skin = np.maximum(env_skin, env_skin[::-1].take(range(-1, len(env_skin) - 1), axis=0))
        self.env_skin_grid = env_skin

        # Skull + VEIL_SKULL_EASE over crown & back, tapering smoothly to VEIL_FRONT_EASE behind diadem/flame
        w_el = ss(VEIL_EASE_EL_RAMP[0], VEIL_EASE_EL_RAMP[1], el_g)
        w_az = ss(VEIL_EASE_AZ_RAMP[0], VEIL_EASE_AZ_RAMP[1], np.abs(az_g))
        w_crown_back = np.maximum(w_el, w_az)
        w_ear = (ss(88.0 * D2R, 102.0 * D2R, np.abs(az_g))
                 * (1.0 - ss(112.0 * D2R, 124.0 * D2R, np.abs(az_g)))
                 * (1.0 - ss(-0.05, 0.18, el_g)))
        ease_grid = VEIL_FRONT_EASE + (VEIL_SKULL_EASE - VEIL_FRONT_EASE) * w_crown_back
        ease_grid = ease_grid * (1.0 - w_ear) + VEIL_EAR_EASE * w_ear
        skull_raw = env_skin + ease_grid
        skull_sm = skull_raw.copy()
        for _ in range(VEIL_SKULL_SMOOTH):
            W = np.concatenate([skull_sm[-1:], skull_sm, skull_sm[:1]], axis=0)
            skull_sm[:, 1:-1] = 0.5 * skull_sm[:, 1:-1] + 0.125 * (
                W[:-2, 1:-1] + W[2:, 1:-1] + skull_sm[:, :-2] + skull_sm[:, 2:]
            )
            skull_sm[:, -1] = float(skull_raw[:, -1].max())
        self.env_grid = np.maximum(skull_sm, env_skin + VEIL_FRONT_EASE)

        # Extended floor (head + neck + upper back) for hair tucking
        self.ha = a
        self.hz = np.linspace(*BODY_FLOOR_HZ)
        self.hair_floor = np.array([[self.ray(x, h, 1, body=True) for h in self.hz] for x in a])

        print("cabeza %s: alto %.3f, centro diadema %s, radio frente %.3f lado %.3f atras %.3f (craneo+holgura=%.1f mm)" % (
            body.name, top, np.round(self.C, 3), self.R(0.0), self.R(1.57), self.R(3.14), VEIL_SKULL_EASE * 1000.0))

    def dressed_chest_down(self):
        """Cached (V_world, T) of custodia_pecho_f in arms_down rest shape keys (if custodia_f.blend exists)."""
        if self._chest_down_loaded:
            return self._chest_down_cache
        self._chest_down_loaded = True
        if not os.path.exists(CUSTODIA_BLEND):
            return None
        kb = self.body.data.shape_keys.key_blocks
        old_kb = [k.value for k in kb]
        before_objs = set(bpy.data.objects)
        before_meshes = set(bpy.data.meshes)
        before_mats = set(bpy.data.materials)
        before_imgs = set(bpy.data.images)
        before_arms = set(bpy.data.armatures)
        res = None
        try:
            pg.reset_pose(self.rig)
            for k in kb[1:]:
                k.value = 0.0
            with bpy.data.libraries.load(CUSTODIA_BLEND, link=False) as (data_from, data_to):
                if CUSTODIA_CHEST_NAME in data_from.objects:
                    data_to.objects = [CUSTODIA_CHEST_NAME]
            chest_ob = next((o for o in data_to.objects if o is not None), None)
            if chest_ob is not None:
                if chest_ob.name not in bpy.context.scene.collection.objects:
                    bpy.context.scene.collection.objects.link(chest_ob)
                chest_ob.parent = self.rig
                if chest_ob.data.shape_keys:
                    for ckb in chest_ob.data.shape_keys.key_blocks:
                        ckb.value = 0.0
                arm_m = next((m for m in chest_ob.modifiers if m.type == "ARMATURE"), None)
                if arm_m is None:
                    arm_m = chest_ob.modifiers.new("Armature", "ARMATURE")
                arm_m.object = self.rig
                fp.arms_down(self.rig, 1.0)
                bpy.context.view_layer.update()
                dg = bpy.context.evaluated_depsgraph_get()
                ev = chest_ob.evaluated_get(dg)
                me_ev = ev.to_mesh()
                me_ev.calc_loop_triangles()
                V_c = np.array([tuple(ev.matrix_world @ v.co) for v in me_ev.vertices], float)
                T_c = np.array([tuple(t.vertices) for t in me_ev.loop_triangles], int)
                ev.to_mesh_clear()
                if len(V_c) and len(T_c):
                    res = (V_c, T_c)
        finally:
            pg.reset_pose(self.rig)
            for k, v in zip(kb, old_kb):
                k.value = v
            for o in [o for o in bpy.data.objects if o not in before_objs]:
                bpy.data.objects.remove(o, do_unlink=True)
            for m in [m for m in bpy.data.meshes if m not in before_meshes and m.users == 0]:
                bpy.data.meshes.remove(m)
            for m in [m for m in bpy.data.materials if m not in before_mats and m.users == 0]:
                bpy.data.materials.remove(m)
            for im in [im for im in bpy.data.images if im not in before_imgs and im.users == 0]:
                bpy.data.images.remove(im)
            for ar in [ar for ar in bpy.data.armatures if ar not in before_arms and ar.users == 0]:
                bpy.data.armatures.remove(ar)
            bpy.context.view_layer.update()
        self._chest_down_cache = res
        return res

    def build_veil_mould(self, kind, crown_fn):
        """Mould hanging veil over dressed shoulders & upper back (arms down), smooth, cut hem, weight & unpose to T."""
        if kind in self._veil_mould_cache:
            return self._veil_mould_cache[kind]

        P_crown_hat = crown_fn()
        nu, nv_c = P_crown_hat.shape[:2]
        nu_in = nu - 2
        nc_hang = VEIL_HANG_NC[kind]
        u_vals = np.linspace(-1.0, 1.0, nu_in)

        chest_extra = self.dressed_chest_down()
        kb = self.body.data.shape_keys.key_blocks
        old_kb = [k.value for k in kb]
        pg.reset_pose(self.rig)
        for k in kb[1:]:
            k.value = 0.0
        fp.arms_down(self.rig, 1.0)
        bpy.context.view_layer.update()

        try:
            extra_list = [chest_extra] if chest_extra is not None else ()
            bvh_dressed, _, _ = _posed_bvh([self.body], extra=extra_list)

            # Crown seam in arms_down world space -> hanging capelet columns via upper_hull & walk
            P_crown_w = self.to_world(P_crown_hat.reshape(-1, 3)).reshape(nu, nv_c, 3)
            seam_in = P_crown_w[1:-1, -1, :]
            C_in = _veil_cape_panel(bvh_dressed, seam_in, kind, nc_hang)
            G_in = np.concatenate([P_crown_w[1:-1], C_in[:, 1:, :]], axis=1)
            nv_in = G_in.shape[1]
            nck = nv_c - 1

            # Smooth hanging columns across width, then soften crown seam transition
            for j in range(nck + 1, nv_in):
                for _ in range(VEIL_COL_SMOOTH):
                    R = G_in[:, j].copy()
                    R[1:-1] = 0.25 * G_in[:-2, j] + 0.5 * G_in[1:-1, j] + 0.25 * G_in[2:, j]
                    G_in[:, j] = R
            j_s0, j_s1 = max(1, nck - VEIL_SEAM_SPAN[0]), min(nv_in - 1, nck + VEIL_SEAM_SPAN[1])
            for _ in range(VEIL_SEAM_SMOOTH):
                R = G_in.copy()
                R[1:-1, j_s0:j_s1] = 0.5 * G_in[1:-1, j_s0:j_s1] + 0.125 * (
                    G_in[:-2, j_s0:j_s1] + G_in[2:, j_s0:j_s1]
                    + G_in[1:-1, j_s0 - 1:j_s1 - 1] + G_in[1:-1, j_s0 + 1:j_s1 + 1]
                )
                G_in = R

            # Push hanging sheet out of dressed shoulders/upper back & smooth before adding linen folds
            for _ in range(VEIL_OUT_ROUNDS):
                G_in = _cape_out(bvh_dressed, G_in, nck, VEIL_CLEAR)
                R = G_in.copy()
                R[1:-1, nck + 1:-1] = 0.6 * G_in[1:-1, nck + 1:-1] + 0.1 * (
                    G_in[:-2, nck + 1:-1] + G_in[2:, nck + 1:-1]
                    + G_in[1:-1, nck:-2] + G_in[1:-1, nck + 2:]
                )
                G_in = R
            G_in = _cape_out(bvh_dressed, G_in, nck, VEIL_CLEAR)
            for _ in range(VEIL_FINAL_SMOOTH):
                R = G_in.copy()
                R[1:-1, nck + 1:-1] = 0.4 * G_in[1:-1, nck + 1:-1] + 0.15 * (
                    G_in[:-2, nck + 1:-1] + G_in[2:, nck + 1:-1]
                    + G_in[1:-1, nck:-2] + G_in[1:-1, nck + 2:]
                )
                G_in = R
                G_in = _cape_out(bvh_dressed, G_in, nck, VEIL_FINAL_CLEAR)

            # Cut curved hem at the end by shortening columns, then smooth base shape between columns
            for i in range(nu_in):
                cut = VEIL_HEM_CUT[kind] * (abs(float(u_vals[i])) ** VEIL_HEM_CUT_EXP)
                col = G_in[i, nck:]
                c = arc(col)
                q = np.linspace(0.0, max(float(c[-1]) - cut, VEIL_HEM_MIN_LEN), nv_in - nck)
                G_in[i, nck:] = np.column_stack([np.interp(q, c, col[:, k]) for k in range(3)])

            for _ in range(VEIL_HEM_SMOOTH):
                R = G_in.copy()
                R[1:-1, nck + 1:] = 0.25 * G_in[:-2, nck + 1:] + 0.5 * G_in[1:-1, nck + 1:] + 0.25 * G_in[2:, nck + 1:]
                G_in = R
            G_in = _cape_out(bvh_dressed, G_in, nck, VEIL_FINAL_CLEAR)

            # Add 5 soft vertical linen folds growing from nape toward hem (zero at crown seam) + gentle wavy hem
            n = Tocado._grid_normals(G_in, closed=False)
            S_g, J_g = np.meshgrid(u_vals, np.arange(nv_in), indexing="ij")
            down = np.clip((J_g - nck) / max(nv_in - 1 - nck, 1), 0.0, 1.0)
            edge_fade = 1.0 - ss(VEIL_FOLD_EDGE_FADE[0], VEIL_FOLD_EDGE_FADE[1], np.abs(S_g))
            fold_mask = (down ** VEIL_FOLD_POW) * edge_fade
            c_wave = np.cos(TAU * VEIL_FOLD_WAVES * S_g)
            wave = (1.0 - VEIL_FOLD_CREST_SHARE) + VEIL_FOLD_CREST_SHARE * c_wave
            G_in = G_in + n * (VEIL_FOLD_AMP[kind] * fold_mask * wave)[:, :, None]
            G_in[:, nck + 1:, 2] -= VEIL_HEM_FOLD_Z[kind] * fold_mask[:, nck + 1:] * c_wave[:, nck + 1:]
            for _ in range(VEIL_FOLD_POST_SMOOTH):
                R = G_in.copy()
                a_f = VEIL_FOLD_POST_ALPHA
                R[1:-1, nck + 1:] = (1.0 - 2.0 * a_f) * G_in[1:-1, nck + 1:] + a_f * (
                    G_in[:-2, nck + 1:] + G_in[2:, nck + 1:]
                )
                G_in = R
            G_in = _cape_out(bvh_dressed, G_in, nck, VEIL_FINAL_CLEAR)

            # Exact 1 cm border around hanging side edges & curved bottom hem (crown side edges kept from v6)
            nv = nv_in + 1
            G_w = np.zeros((nu, nv, 3))
            G_w[1:-1, :-1] = G_in
            G_w[0, :nv_c] = P_crown_w[0]
            G_w[-1, :nv_c] = P_crown_w[-1]

            for j in range(nv_c, nv_in):
                v_out = G_in[0, j] - G_in[1, j]
                v_edge = G_in[0, min(j + 1, nv_in - 1)] - G_in[0, j - 1]
                d_L = Tocado._perp_out(v_out, v_edge)
                p_L = G_in[0, j] + VEIL_BORDER_W * d_L
                G_w[0, j] = p_L
                G_w[nu - 1, j] = np.array([-p_L[0], p_L[1], p_L[2]])

            for i_in in range(nu_in):
                v_out = G_in[i_in, -1] - G_in[i_in, -2]
                v_edge = G_in[min(i_in + 1, nu_in - 1), -1] - G_in[max(i_in - 1, 0), -1]
                d_B = Tocado._perp_out(v_out, v_edge)
                G_w[i_in + 1, nv - 1] = G_in[i_in, -1] + VEIL_BORDER_W * d_B

            d_sc = Tocado._perp_out(G_in[0, -1] - G_in[1, -1], G_in[0, -1] - G_in[0, -2])
            d_hc = Tocado._perp_out(G_in[0, -1] - G_in[0, -2], G_in[1, -1] - G_in[0, -1])
            n_mit = (d_sc + d_hc) / max(1.0 + float(d_sc @ d_hc), VEIL_MITER_MIN_DENOM)
            p_cL = G_in[0, -1] + VEIL_BORDER_W * n_mit
            G_w[0, nv - 1] = p_cL
            G_w[nu - 1, nv - 1] = np.array([-p_cL[0], p_cL[1], p_cL[2]])

            # Smooth side border curves across crown seam & protect crown behind ears + push hanging borders clear
            j_b0 = max(1, nck - VEIL_BORDER_CROWN_ROWS)
            for col, sg in ((0, 1), (nu - 1, -1)):
                for _ in range(VEIL_BORDER_SMOOTH):
                    e = G_w[col].copy()
                    e[1:-1] = 0.25 * G_w[col, :-2] + 0.5 * G_w[col, 1:-1] + 0.25 * G_w[col, 2:]
                    D = np.zeros((nv, 3))
                    D[j_b0:-1] = (e - G_w[col])[j_b0:-1]
                    for k in range(VEIL_BORDER_PROP_COLS):
                        G_w[col + sg * k] += D * (1.0 - k / float(VEIL_BORDER_PROP_COLS))
                for k in range(VEIL_BORDER_PROP_COLS):
                    ci = col + sg * k
                    for j in range(j_b0, nck + 1):
                        p_h = self.to_hat(G_w[ci, j])
                        d_s = p_h - self.skull_hat
                        dl_s = float(np.linalg.norm(d_s))
                        if dl_s > 1e-6:
                            du_s = d_s / dl_s
                            r_min_cr = max(float(self.skin_env_r(du_s)) + VEIL_BORDER_CROWN_CLEAR, float(self.env_r(du_s)))
                            if dl_s < r_min_cr:
                                G_w[ci, j] = self.to_world(self.skull_hat + du_s * r_min_cr)
            G_w = _cape_out(bvh_dressed, G_w, nck, VEIL_BORDER_CLEAR)
            G_w[:, :, 0] = 0.5 * (G_w[:, :, 0] - G_w[::-1, :, 0])
            G_w[:, :, 1:] = 0.5 * (G_w[:, :, 1:] + G_w[::-1, :, 1:])
            N_w = Tocado._grid_normals(G_w, closed=False)

            # Weights like capucha_ligera: Head on top, smoothed nearest skin below neck, UpperChest & Shoulder lower
            dg = bpy.context.evaluated_depsgraph_get()
            e_body = self.body.evaluated_get(dg)
            me_b = e_body.to_mesh()
            Pp = np.array([tuple(e_body.matrix_world @ v.co) for v in me_b.vertices], float)
            e_body.to_mesh_clear()
            sb = BVHTree.FromPolygons([tuple(p) for p in Pp], [tuple(t) for t in self.full_body_tris])

            ng = len(self.skin_groups)
            gh = self.skin_groups.index("Head")
            gc = self.skin_groups.index("UpperChest")
            Wg = np.zeros((nu, nv, ng), float)
            for i in range(nu):
                for j in range(nv):
                    jj = min(j, nck) if j <= nck else j
                    loc, _, k, _ = sb.find_nearest(Vector(G_w[i, jj]))
                    if loc is not None:
                        tri = self.full_body_tris[k]
                        bar = _bary_of(Pp, tri, np.array(loc))
                        Wg[i, j] = (self.skin_Wb[tri] * bar[:, None]).sum(0)
                    if j >= nck:
                        Wg[i, j, gh] = 0.0

            # Smooth nearest skin weights below the crown seam (16 rounds, avoiding jumps between chest/shoulder/arm)
            for _ in range(WEIGHT_SMOOTH_ROUNDS):
                R = Wg.copy()
                R[1:-1, nck + 1:-1] = 0.5 * Wg[1:-1, nck + 1:-1] + 0.125 * (
                    Wg[:-2, nck + 1:-1] + Wg[2:, nck + 1:-1] + Wg[1:-1, nck:-2] + Wg[1:-1, nck + 2:]
                )
                R[0, nck:] = 0.5 * Wg[0, nck:] + 0.5 * Wg[1, nck:]
                R[-1, nck:] = 0.5 * Wg[-1, nck:] + 0.5 * Wg[-2, nck:]
                R[:, -1] = 0.5 * Wg[:, -1] + 0.5 * Wg[:, -2]
                Wg = R

            # Fold Arm/Hand/Bust/Finger weights into UpperChest so swinging arms & jiggle never pull the veil
            drop_idx = [idx for idx, gn in enumerate(self.skin_groups)
                        if any(tok in gn for tok in ("Arm", "Hand", "Bust", "Thumb", "Index", "Middle", "Ring", "Little", "Eye"))]
            if drop_idx:
                lost = Wg[:, :, drop_idx].sum(2)
                Wg[:, :, drop_idx] = 0.0
                Wg[:, :, gc] += lost

            # Blend Head weight on top (100% Head on crown & seam, ramping down across nape)
            zw = G_w[:, :, 2]
            h_head = np.where(np.arange(nv)[None, :] <= nck, 1.0, ss(WEIGHT_HEAD_Z[1], WEIGHT_HEAD_Z[0], zw))
            Wg = Wg / np.maximum(Wg.sum(2), 1e-9)[:, :, None] * (1.0 - h_head)[:, :, None]
            Wg[:, :, gh] += h_head

            # Symmetrize weights across X=0 (swapping Left<->Right group indices)
            mirror_idx = [self.skin_groups.index(
                gn.replace("Left", "Right") if "Left" in gn else (gn.replace("Right", "Left") if "Right" in gn else gn)
            ) for gn in self.skin_groups]
            Wg = 0.5 * (Wg + Wg[::-1][:, :, mirror_idx])

            # Keep top 4 bones > WEIGHT_MIN and unpose from arms_down back to T-pose
            pose = {pb.name: np.array(pb.matrix @ self.rig.data.bones[pb.name].matrix_local.inverted())
                    for pb in self.rig.pose.bones}
            Ms = np.array([pose.get(g, np.eye(4)) for g in self.skin_groups])
            Wg_flat = Wg.reshape(-1, ng)
            W_clean = np.zeros_like(Wg_flat)
            G_flat = G_w.reshape(-1, 3)
            N_flat = N_w.reshape(-1, 3)
            rest_w = np.zeros_like(G_flat)
            rest_n_w = np.zeros_like(N_flat)
            for k in range(len(G_flat)):
                w = Wg_flat[k]
                top_ = np.argsort(w)[::-1][:WEIGHT_MAX_BONES]
                top_ = top_[w[top_] > WEIGHT_MIN]
                if not len(top_):
                    top_ = np.array([gh], int)
                    ww = np.array([1.0])
                else:
                    ww = w[top_] / w[top_].sum()
                W_clean[k, top_] = ww
                A_k = (Ms[top_] * ww[:, None, None]).sum(0)
                rest_w[k] = (np.linalg.inv(A_k) @ np.append(G_flat[k], 1.0))[:3]
                rn = np.linalg.solve(A_k[:3, :3], N_flat[k])
                rest_n_w[k] = rn / max(float(np.linalg.norm(rn)), 1e-12)

            v_frac = np.tile(np.linspace(0.0, 1.0, nv)[None, :], (nu, 1))
            libre = np.where(np.arange(nv)[None, :] <= nck, 0.0,
                             ss(VEIL_FREE_V_START, 1.0, v_frac) * ss(VEIL_FREE_Z[0], VEIL_FREE_Z[1], zw))
            libre[:, :2] = 0.0

            print("MOLDE VELO %-5s (%dx%d): z=%.3f..%.3f m, ancho hombros=%.1f cm, ancho hem=%.1f cm" % (
                kind, nu, nv, float(zw.min()), float(zw.max()),
                float(G_w[-1, nck + max(1, nc_hang // 2), 0] - G_w[0, nck + max(1, nc_hang // 2), 0]) * 100.0,
                float(G_w[-1, -1, 0] - G_w[0, -1, 0]) * 100.0,
            ))
        finally:
            pg.reset_pose(self.rig)
            for k, v in zip(kb, old_kb):
                k.value = v
            bpy.context.view_layer.update()

        P_hat = self.to_hat(rest_w).reshape(nu, nv, 3)
        N_hat = (rest_n_w @ self.X).reshape(nu, nv, 3)
        yc = np.stack([arc(P_hat[i]) for i in range(nu)])
        res = (P_hat, N_hat, yc, libre, (W_clean.reshape(nu, nv, ng), G_w))
        self._veil_mould_cache[kind] = res
        return res

    def _ray_trees(self, trees, a, h):
        d = self.X @ radial(a)
        o = self.C + self.X @ np.array([0.0, 0.0, float(h)]) + d * HEAD_RAY_START
        best = 0.0
        for t in trees:
            hit = t.ray_cast(Vector(o), Vector(-d), HEAD_RAY_START)
            if hit[0] is not None:
                best = max(best, HEAD_RAY_START - hit[3])
        return best

    def R(self, a):
        """Max-face-key scalp radius at band azimuth a (rad)."""
        return np.interp((np.asarray(a, float) + math.pi) % TAU - math.pi, *self.tab)

    def band_r(self, a, h):
        """Sampled head+hair radius along the band path at azimuth a (rad), hat height h (m)."""
        a_b, h_b = np.broadcast_arrays((np.asarray(a, float) + math.pi) % TAU - math.pi, np.asarray(h, float))
        ax = ((a_b + math.pi) / TAU) * len(self.band_as)
        ai0 = np.floor(ax).astype(int) % len(self.band_as)
        ai1 = (ai0 + 1) % len(self.band_as)
        af = ax - np.floor(ax)
        hy = np.clip((h_b - self.band_hs[0]) / max(self.band_hs[-1] - self.band_hs[0], 1e-9), 0.0, 1.0) * (len(self.band_hs) - 1)
        hi0 = np.clip(np.floor(hy).astype(int), 0, len(self.band_hs) - 2)
        hi1 = hi0 + 1
        hf = hy - hi0
        G = self.band_grid
        return (1.0 - af) * ((1.0 - hf) * G[ai0, hi0] + hf * G[ai0, hi1]) + af * ((1.0 - hf) * G[ai1, hi0] + hf * G[ai1, hi1])

    def _interp_env(self, grid, dirs_hat):
        """Bilinear spherical interpolation of `grid` (az, el) along unit hat-frame directions."""
        U = np.asarray(dirs_hat, float)
        az = np.arctan2(U[..., 0], -U[..., 1])
        el = np.arcsin(np.clip(U[..., 2], -1.0, 1.0))
        ax = ((az + math.pi) % TAU) / TAU * len(self.env_az)
        ai0 = np.floor(ax).astype(int) % len(self.env_az)
        ai1 = (ai0 + 1) % len(self.env_az)
        af = ax - np.floor(ax)
        ey = np.clip((el - self.env_el[0]) / max(self.env_el[-1] - self.env_el[0], 1e-9), 0.0, 1.0) * (len(self.env_el) - 1)
        ei0 = np.clip(np.floor(ey).astype(int), 0, len(self.env_el) - 2)
        ei1 = ei0 + 1
        ef = ey - ei0
        return (1.0 - af) * ((1.0 - ef) * grid[ai0, ei0] + ef * grid[ai0, ei1]) + af * ((1.0 - ef) * grid[ai1, ei0] + ef * grid[ai1, ei1])

    def env_r(self, dirs_hat):
        """Interpolated head+hair envelope radius from skull_hat along unit hat-frame directions."""
        return self._interp_env(self.env_grid, dirs_hat)

    def skin_env_r(self, dirs_hat):
        """Interpolated bare scalp envelope radius from skull_hat along unit hat-frame directions."""
        return self._interp_env(self.env_skin_grid, dirs_hat)

    def body_back_y(self, x_hat, z_hat):
        """Interpolated body back y in hat frame."""
        x = np.asarray(x_hat, float)
        z = np.asarray(z_hat, float)
        xi = np.clip((x - self.bx[0]) / (self.bx[1] - self.bx[0]), 0.0, len(self.bx) - 1.001)
        zi = np.clip((z - self.bz[0]) / (self.bz[1] - self.bz[0]), 0.0, len(self.bz) - 1.001)
        i, j = xi.astype(int), zi.astype(int)
        u, v = xi - i, zi - j
        G = self.by
        return (1 - u) * (1 - v) * G[i, j] + u * (1 - v) * G[i + 1, j] + (1 - u) * v * G[i, j + 1] + u * v * G[i + 1, j + 1]

    def full_back_y(self, x_hat, z_hat):
        """Interpolated full body (including T-pose shoulders/arms) back y in hat frame."""
        x = np.asarray(x_hat, float)
        z = np.asarray(z_hat, float)
        xi = np.clip((x - self.bx[0]) / (self.bx[1] - self.bx[0]), 0.0, len(self.bx) - 1.001)
        zi = np.clip((z - self.bz[0]) / (self.bz[1] - self.bz[0]), 0.0, len(self.bz) - 1.001)
        i, j = xi.astype(int), zi.astype(int)
        u, v = xi - i, zi - j
        G = self.by_full
        return (1 - u) * (1 - v) * G[i, j] + u * (1 - v) * G[i + 1, j] + (1 - u) * v * G[i, j + 1] + u * v * G[i + 1, j + 1]

    def shoulder_top_z(self, x_hat, y_hat):
        """Interpolated trapezius / shoulder top z in hat frame."""
        x = np.asarray(x_hat, float)
        y = np.asarray(y_hat, float)
        xi = np.clip((x - self.sx[0]) / (self.sx[1] - self.sx[0]), 0.0, len(self.sx) - 1.001)
        yi = np.clip((y - self.sy[0]) / (self.sy[1] - self.sy[0]), 0.0, len(self.sy) - 1.001)
        i, j = xi.astype(int), yi.astype(int)
        u, v = xi - i, yi - j
        G = self.sz
        return (1 - u) * (1 - v) * G[i, j] + u * (1 - v) * G[i + 1, j] + (1 - u) * v * G[i, j + 1] + u * v * G[i + 1, j + 1]

    def floor(self, a, h):
        """Basis skin radius at azimuth a, height h (hat frame): what hair may not go under."""
        x = ((np.asarray(a, float) + math.pi) % TAU) / TAU * len(self.ha)
        y = np.clip((np.asarray(h, float) - self.hz[0]) / (self.hz[1] - self.hz[0]), 0.0, len(self.hz) - 1.001)
        i, j = x.astype(int) % len(self.ha), y.astype(int)
        u, v = x - np.floor(x), y - j
        k = (i + 1) % len(self.ha)
        G = self.hair_floor
        return (1 - u) * (1 - v) * G[i, j] + u * (1 - v) * G[k, j] + (1 - u) * v * G[i, j + 1] + u * v * G[k, j + 1]

    def ray(self, a, h, n=None, body=False):
        trees = [self.body_tree] if body else self.trees[:n]
        return self._ray_trees(trees, a, h)

    def to_world(self, P):
        return self.C + np.asarray(P, float) @ self.X.T

    def to_hat(self, P):
        return (np.asarray(P, float) - self.C) @ self.X


def _assign_weights_and_libre(ob, rig, libre_vals, part_ids, head=None, H=None):
    """Assign smoothed nearest-skin + Head weights (like capucha_ligera) and `libre` color+group."""
    me = ob.data
    V = np.array([v.co for v in me.vertices])
    is_veil = (part_ids == PART_ID["veil"])

    for g in list(ob.vertex_groups):
        if g.name != FREE_ATTR:
            ob.vertex_groups.remove(g)

    if H is not None and H.veil_weights is not None and head is not None and int(is_veil.sum()) == H.veil_weights[0].shape[0] * H.veil_weights[0].shape[1]:
        W_veil = H.veil_weights[0].reshape(-1, len(head.skin_groups))
        veil_idx = np.flatnonzero(is_veil)
        other_idx = np.flatnonzero(~is_veil)
        if len(other_idx) and "Head" in rig.data.bones:
            vg_h = ob.vertex_groups.new(name="Head")
            for vi in other_idx:
                vg_h.add([int(vi)], 1.0, "REPLACE")
        for gi, gname in enumerate(head.skin_groups):
            if gname not in rig.data.bones:
                continue
            nz = np.flatnonzero(W_veil[:, gi] > WEIGHT_MIN)
            if not len(nz):
                continue
            vg = ob.vertex_groups.get(gname) or ob.vertex_groups.new(name=gname)
            for k_v in nz:
                vg.add([int(veil_idx[k_v])], float(W_veil[k_v, gi]), "REPLACE")
    else:
        zw = V[:, 2]
        t_neck = np.where(is_veil, ss(WEIGHT_HEAD_Z[0], WEIGHT_HEAD_Z[1], zw), 0.0)
        w_head = 1.0 - t_neck
        w_upper = t_neck
        for bname, arr in (("Head", w_head), ("UpperChest", w_upper)):
            if (arr > WEIGHT_MIN).any() and bname in rig.data.bones:
                vg = ob.vertex_groups.new(name=bname)
                for vi in np.flatnonzero(arr > WEIGHT_MIN):
                    vg.add([int(vi)], float(arr[vi]), "REPLACE")

    if "Head" not in ob.vertex_groups:
        ob.vertex_groups.new(name="Head").add(range(len(V)), 1.0, "REPLACE")

    # Unity Cloth vertex color attribute `libre` (R channel) + Blender vertex group `libre`
    if FREE_ATTR in me.color_attributes:
        me.color_attributes.remove(me.color_attributes[FREE_ATTR])
    ca = me.color_attributes.new(FREE_ATTR, "FLOAT_COLOR", "POINT")
    for k, d in zip(libre_vals, ca.data):
        v = float(np.clip(k, 0.0, 1.0))
        d.color = (v, v, v, 1.0)
    me.color_attributes.active_color = ca
    me.color_attributes.render_color_index = me.color_attributes.find(FREE_ATTR)

    if FREE_ATTR in ob.vertex_groups:
        ob.vertex_groups.remove(ob.vertex_groups[FREE_ATTR])
    if (libre_vals > 1e-4).any():
        vg_free = ob.vertex_groups.new(name=FREE_ATTR)
        for vi in np.flatnonzero(libre_vals > 1e-4):
            vg_free.add([int(vi)], float(np.clip(libre_vals[vi], 0.0, 1.0)), "REPLACE")


def build(name, rig, head, st):
    """Build the headdress Blender object parented to rig."""
    H, M = assemble_mesh(
        st,
        head.R,
        band_r_fn=head.band_r,
        env_r_fn=head.env_r,
        skull_hat=head.skull_hat,
        band_z_world=float(head.C[2]),
        veil_mould_fn=head.build_veil_mould,
    )
    V = head.to_world(np.vstack(M.V))
    N = np.vstack(M.N) @ head.X.T
    U = np.vstack(M.U)
    per_arr = np.concatenate(M.X).astype(np.float32)
    libre_arr = np.concatenate(M.L).astype(np.float32)
    part_arr = np.concatenate(M.P).astype(np.float32)

    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in V], [], M.F)
    for m in mats():
        me.materials.append(m)
    me.polygons.foreach_set("material_index", M.M)
    me.polygons.foreach_set("use_smooth", M.S)

    me.attributes.new("vuelta", "FLOAT", "POINT").data.foreach_set("value", per_arr)
    nd_attr = me.attributes.new("nd", "FLOAT_VECTOR", "POINT")
    nd_attr.data.foreach_set("vector", N.astype(np.float32).ravel())
    me.attributes.new("parte", "FLOAT", "POINT").data.foreach_set("value", part_arr)
    ca_tmp = me.color_attributes.new(FREE_ATTR, "FLOAT_COLOR", "POINT")
    for k, d in zip(libre_arr, ca_tmp.data):
        d.color = (float(k), float(k), float(k), 1.0)

    uv = me.uv_layers.new(name="UVMap").data
    li = np.array([lp.vertex_index for lp in me.loops])
    uv.foreach_set("uv", U[li].astype(np.float32).ravel())

    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)

    _assign_weights_and_libre(ob, rig, libre_arr, np.round(part_arr).astype(int), head=head, H=H)

    me.calc_loop_triangles()
    n_tris_before = len(me.loop_triangles)
    if n_tris_before > TRIS:
        ml.lighten(ob, [V], TRIS, uv_by_vertex=True, cap=0.0015)
        me = ob.data
        fa = me.color_attributes.get(FREE_ATTR)   # absent on «velo sin» (no hanging part)
        libre_now = np.array([d.color[0] for d in fa.data], dtype=np.float32) if fa else np.zeros(len(me.vertices), np.float32)
        if FREE_ATTR in ob.vertex_groups:
            ob.vertex_groups.remove(ob.vertex_groups[FREE_ATTR])
        if (libre_now > 1e-4).any():
            vg_free = ob.vertex_groups.new(name=FREE_ATTR)
            for vi in np.flatnonzero(libre_now > 1e-4):
                vg_free.add([int(vi)], float(np.clip(libre_now[vi], 0.0, 1.0)), "REPLACE")
    else:
        print("%s: %d -> %d triangulos" % (ob.name, n_tris_before, n_tris_before))

    used = {x.group for v in me.vertices for x in v.groups}
    for g in [g for g in ob.vertex_groups if g.index not in used][::-1]:
        ob.vertex_groups.remove(g)

    nd_vals = np.zeros(len(me.vertices) * 3, np.float32)
    me.attributes["nd"].data.foreach_get("vector", nd_vals)
    nd_vals = nd_vals.reshape(-1, 3)
    pn = np.array([p.normal for p in me.polygons])
    ln = np.zeros((len(me.loops), 3))
    for p in me.polygons:
        for l_idx in p.loop_indices:
            q = nd_vals[me.loops[l_idx].vertex_index]
            ln[l_idx] = q if p.use_smooth and (q @ q) > 0.25 else pn[p.index]
    me.normals_split_custom_set([tuple(x) for x in ln])

    per = np.zeros(len(me.vertices), np.float32)
    me.attributes["vuelta"].data.foreach_get("value", per)
    uvl = me.uv_layers.active.data
    for p in me.polygons:
        k = per[me.loops[p.loop_start].vertex_index]
        if k > 0.0:
            xs = [uvl[l_idx].uv[0] for l_idx in p.loop_indices]
            for l_idx, q in zip(p.loop_indices, xs):
                if max(xs) - q > k * 0.5:
                    uvl[l_idx].uv[0] = q + k

    for nm in ("nd", "vuelta"):
        me.attributes.remove(me.attributes[nm])

    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    ob["rareza"] = RARITY
    ob["juego"] = SETNAME
    ob["material"] = MATERIAL_TAG
    ob["pieza"] = SLOT_NAME
    ob["peso"] = WEIGHT_TAG
    ob["semilla"] = st.get("seed", 0)
    ob["variantes"] = seeds()

    me.calc_loop_triangles()
    by = np.bincount([t.material_index for t in me.loop_triangles], minlength=8)
    print("%s: %d vertices, %d triangulos (oro %d, ambar %d, lino %d, seda %d, rib_oro %d, sky %d, sage %d, wine %d)" % (
        (name, len(me.vertices), len(me.loop_triangles)) + tuple(by)))
    ob.data.update()
    return ob, H


# ------------------------------------------------------------------ hair tucking (ported from capucha_ligera.tuck_hair)

def islands(n, E):
    """Connected component id per vertex along edges E."""
    lab = np.arange(n)
    if not len(E):
        return lab
    while True:
        m = np.minimum(lab[E[:, 0]], lab[E[:, 1]])
        new = lab.copy()
        np.minimum.at(new, E[:, 0], m)
        np.minimum.at(new, E[:, 1], m)
        new = new[new]
        if (new == lab).all():
            return lab
        lab = new


def tocado_tree(ob, only_parts=None):
    """Evaluated BVHTree of the headdress (or only selected PART_NAMES)."""
    dg = bpy.context.evaluated_depsgraph_get()
    e = ob.evaluated_get(dg)
    me = e.to_mesh()
    me.calc_loop_triangles()
    V = [tuple(e.matrix_world @ v.co) for v in me.vertices]
    if only_parts is None:
        T = [tuple(t.vertices) for t in me.loop_triangles]
    else:
        want_ids = {PART_ID[p] for p in only_parts}
        p_vals = np.zeros(len(me.vertices), dtype=np.float32)
        src_attr = me.attributes.get("parte") or ob.data.attributes.get("parte")
        if src_attr is not None and len(src_attr.data) == len(me.vertices):
            src_attr.data.foreach_get("value", p_vals)
        pids = np.round(p_vals).astype(int)
        T = [tuple(t.vertices) for t in me.loop_triangles if any(int(pids[vi]) in want_ids for vi in t.vertices)]
    e.to_mesh_clear()
    return BVHTree.FromPolygons(V, T)


def crossing(P, T, bvh):
    if not len(T):
        return np.zeros(0, int), 0
    hit = sorted({a for a, _ in BVHTree.FromPolygons([tuple(p) for p in P], [tuple(int(v) for v in t) for t in T]).overlap(bvh)})
    return np.unique(T[hit]) if hit else np.zeros(0, int), len(hit)


def hair_arrays(o):
    me = o.data
    Mw = np.array(o.matrix_world)
    P = np.array([v.co for v in me.vertices]) @ Mw[:3, :3].T + Mw[:3, 3]
    E = np.array([e.vertices[:] for e in me.edges])
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    return P, E, T, Mw


def hair_crossing(hair, tocado, only_parts=None):
    bvh = tocado_tree(tocado, only_parts=only_parts)
    return sum(crossing(*[x for i, x in enumerate(hair_arrays(o)) if i in (0, 2)], bvh)[1] for o in hair)


def _centre_of(p, skull):
    """Where the test ray of a hair point starts: skull centre, under it the head's axis at p's height."""
    return np.array((0.0, float(skull[1]), min(float(p[2]), float(skull[2]))))


def _clamp_in(bvh, p, margin, skull, floor_r_fn=None, back_y_floor=None):
    """Ray from head axis through `p` back inside `bvh` by `margin` (floored outside skin/bodice)."""
    c = _centre_of(p, skull)
    d = p - c
    L = float(np.linalg.norm(d))
    if L < 1e-6:
        return p, 0.0
    du = d / L
    hit = bvh.ray_cast(Vector(c), Vector(du), HAIR_RAY_DIST)
    if hit[0] is None or L <= float(hit[3]) - margin:
        return p, 0.0
    r_lim = max(float(hit[3]) - margin, HAIR_RAY_MIN_R)
    if floor_r_fn is not None:
        r_lim = max(r_lim, float(floor_r_fn(c, du, p)))
    q = c + du * r_lim
    if back_y_floor is not None and q[1] < back_y_floor:
        q[1] = back_y_floor
    return q, L - r_lim


def _front_strand(p, shell, front_bvh):
    """A front strand's point: in to opening width, then before the veil edge, bodice & chest (capucha_ligera)."""
    rz, rx, ry = shell
    z0, z1 = HAIR["enter"]
    w = float(ss(z0, z1, p[2]))
    if w <= 0.0:
        return p
    p = p.copy()
    sx = 1.0 if p[0] >= 0.0 else -1.0
    half = float(np.interp(max(float(p[2]), z1), rz, rx)) - HAIR["rim"]
    p[0] += w * (sx * min(abs(float(p[0])), half) - p[0])
    hit = front_bvh.ray_cast(Vector((float(p[0]), HAIR_FRONT_RAY_Y, float(p[2]))), Vector((0.0, 1.0, 0.0)), HAIR_FRONT_RAY_DIST)
    lim = float(hit[0].y) if hit[0] is not None else HAIR_NO_HIT_Y
    if p[2] > rz[0]:
        lim = min(lim, float(np.interp(float(p[2]), rz, ry)))
    else:
        lim = min(lim, float(ry[0]) + (lim - float(ry[0])) * float(ss(rz[0], rz[0] - HAIR_FRONT_FADE_DZ, p[2])))
    p[1] += w * (min(float(p[1]), lim - HAIR["front"]) - p[1])
    return p


def _strand_hops(n_v, E_v, anchors):
    """BFS hop distance from `anchors` along edges `E_v` (-1 if unreachable)."""
    hop = np.full(n_v, -1, dtype=int)
    if anchors is not None:
        hop[anchors] = 0
    if not len(E_v) or not (hop == 0).any():
        return hop
    u0, v0 = E_v[:, 0], E_v[:, 1]
    d = 0
    while True:
        hu, hv = hop[u0], hop[v0]
        to_v = (hu == d) & (hv == -1)
        to_u = (hv == d) & (hu == -1)
        if not (to_v.any() or to_u.any()):
            break
        d += 1
        if to_v.any():
            hop[v0[to_v]] = d
        if to_u.any():
            hop[u0[to_u]] = d
    return hop


def _has_over_stretch(Q, E, L0, vis_mask, cap):
    """True if any visible hair edge exceeds `cap` stretch ratio."""
    if not len(E):
        return False
    valid_e = (L0 > HAIR_EDGE_MIN_LEN) & (vis_mask[E[:, 0]] | vis_mask[E[:, 1]])
    if not valid_e.any():
        return False
    L1 = np.linalg.norm(Q[E[valid_e, 1]] - Q[E[valid_e, 0]], axis=1)
    return bool((L1 > L0[valid_e] * (1.0 + cap)).any())


def _follow_stretch(Q, P0, E, L0, pin_mask=None, anchor_mask=None, edge_mask=None, cap_arr=None,
                    iters=HAIR_STRETCH_ITERS, pin_weight=HAIR_STRETCH_PIN_W, floor_fn=None):
    """Relax stretched hair edges along strands via BFS wavefront chain projection + hop-weighted Jacobi."""
    if not len(E):
        return Q
    valid = L0 > HAIR_EDGE_MIN_LEN
    if edge_mask is not None:
        valid = valid & edge_mask
    if not valid.any():
        return Q
    Q = Q.copy()
    E_v = E[valid]
    if cap_arr is None:
        L_cap = L0[valid] * (1.0 + HAIR_STRETCH_CAP)
    else:
        L_cap = L0[valid] * (1.0 + cap_arr[valid])
    disp = np.linalg.norm(Q - P0, axis=1)
    n_v = len(Q)

    anchors = np.zeros(n_v, dtype=bool)
    if pin_mask is not None:
        anchors |= pin_mask
    if anchor_mask is not None:
        anchors |= anchor_mask
    hard_anchors = anchors.copy()
    hop = _strand_hops(n_v, E_v, anchors)
    unreached_e = (hop[E_v[:, 0]] < 0) | (hop[E_v[:, 1]] < 0)
    if unreached_e.any():
        comp = islands(n_v, E_v)
        un_v = np.unique(E_v[unreached_e])
        for c_id in np.unique(comp[un_v]):
            I_c = un_v[comp[un_v] == c_id]
            best = I_c[int(np.argmin(disp[I_c] - HAIR_STRETCH_ROOT_TIE_Z * P0[I_c, 2]))]
            anchors[best] = True
        hop = _strand_hops(n_v, E_v, anchors)

    hu_all, hv_all = hop[E_v[:, 0]], hop[E_v[:, 1]]
    fwd = (hu_all >= 0) & (hu_all < hv_all)
    bwd = (hv_all >= 0) & (hv_all < hu_all)
    p_all = np.concatenate([E_v[fwd, 0], E_v[bwd, 1]])
    c_all = np.concatenate([E_v[fwd, 1], E_v[bwd, 0]])
    l_all = np.concatenate([L_cap[fwd], L_cap[bwd]])
    h_c = hop[c_all] if len(c_all) else np.zeros(0, dtype=int)
    max_d = int(h_c.max()) if len(h_c) else 0
    layers = []
    for d in range(1, max_d + 1):
        m = h_c == d
        if m.any():
            po, co, lo = p_all[m], c_all[m], l_all[m]
            free = ~hard_anchors[co]
            if not free.any():
                continue
            layers.append((po[free], co[free], lo[free]))

    def _wavefront_pass(Q_arr, blend):
        for po, co, lo in layers:
            vec = Q_arr[co] - Q_arr[po]
            dist = np.linalg.norm(vec, axis=1)
            over = dist > lo
            if not over.any():
                continue
            target = Q_arr[po[over]] + vec[over] * (lo[over] / np.maximum(dist[over], 1e-12))[:, None]
            acc = np.zeros_like(Q_arr)
            cnt = np.zeros(n_v, float)
            np.add.at(acc, co[over], target)
            np.add.at(cnt, co[over], 1.0)
            upd = cnt > 0.0
            Q_arr[upd] = (1.0 - blend) * Q_arr[upd] + blend * (acc[upd] / cnt[upd, None])
        return Q_arr

    def _jacobi_pass(Q_arr, n_steps):
        for _ in range(n_steps):
            d = Q_arr[E_v[:, 1]] - Q_arr[E_v[:, 0]]
            L = np.linalg.norm(d, axis=1)
            over = L > L_cap
            if not over.any():
                break
            u = E_v[over, 0]
            v = E_v[over, 1]
            du = d[over] / np.maximum(L[over], 1e-12)[:, None]
            step = (L[over] - L_cap[over])[:, None] * du
            hu, hv = hop[u], hop[v]
            wu = np.where(hu < hv, HAIR_STRETCH_ROOT_W,
                          np.where(hv < hu, 1.0 - HAIR_STRETCH_ROOT_W, HAIR_STRETCH_SAME_HOP_W))
            wv = 1.0 - wu
            if anchor_mask is not None:
                au = hard_anchors[u]
                av = hard_anchors[v]
                wu = np.where(au & (~av), 0.0, np.where((~au) & av, 1.0, wu))
                wv = np.where(av & (~au), 0.0, np.where((~av) & au, 1.0, wv))
            if pin_mask is not None:
                pu = pin_mask[u]
                pv = pin_mask[v]
                wu = np.where(pu & (~pv), pin_weight, np.where((~pu) & pv, 1.0 - pin_weight, np.where(pu & pv, pin_weight, wu)))
                wv = np.where(pv & (~pu), pin_weight, np.where((~pv) & pu, 1.0 - pin_weight, np.where(pu & pv, pin_weight, wv)))
            corr = np.zeros_like(Q_arr)
            deg = np.zeros(n_v, float)
            np.add.at(corr, u, wu[:, None] * step)
            np.add.at(corr, v, -wv[:, None] * step)
            np.add.at(deg, u, 1.0)
            np.add.at(deg, v, 1.0)
            active = deg > 0.0
            Q_arr[active] += HAIR_STRETCH_RELAX * (corr[active] / np.maximum(deg[active], 1.0)[:, None])
        return Q_arr

    sweeps = HAIR_STRETCH_SWEEPS if floor_fn is not None else 1
    sub_iters = max(HAIR_STRETCH_MIN_SUB_ITERS, iters // sweeps)
    for _ in range(sweeps):
        if layers:
            Q = _wavefront_pass(Q, HAIR_STRETCH_PARENT_BLEND)
        Q = _jacobi_pass(Q, sub_iters)
        if floor_fn is not None:
            Q = floor_fn(Q)
    if layers:
        Q = _wavefront_pass(Q, 1.0)
    Q = _jacobi_pass(Q, sub_iters)
    if floor_fn is not None and len(Q):
        Q_fl = floor_fn(Q)
        if float(np.linalg.norm(Q_fl - Q, axis=1).max()) > HAIR_MOVE_EPS:
            Q = Q_fl
            if layers:
                Q = _wavefront_pass(Q, 1.0)
            Q = _jacobi_pass(Q, sub_iters)
    return Q


def _visible_mask(Q, skull, has_hood, has_veil, bvh_hood, hx, hz):
    """True for hair vertices visible outside the veil/coif (not hidden inside the hood volume)."""
    if not has_hood:
        return np.ones(len(Q), dtype=bool)
    vis = np.ones(len(Q), dtype=bool)
    hx_lo, hx_hi = (float(hx[0]), float(hx[-1])) if (has_veil and hx is not None) else (0.0, 0.0)
    for idx, p in enumerate(Q):
        if has_veil and hx is not None and hx_lo - HAIR_HEM_X_PAD <= p[0] <= hx_hi + HAIR_HEM_X_PAD:
            hem_z = float(np.interp(np.clip(float(p[0]), hx_lo, hx_hi), hx, hz))
            if p[2] < hem_z - HAIR_VIS_HEM_PAD:
                continue
        c = _centre_of(p, skull)
        d = p - c
        L = float(np.linalg.norm(d))
        if L < 1e-6:
            vis[idx] = False
            continue
        hit = bvh_hood.ray_cast(Vector(c), Vector(d / L), HAIR_RAY_DIST)
        if hit[0] is not None and L <= float(hit[3]) + HAIR_VIS_IN_TOL:
            vis[idx] = False
    return vis


def _tips_under_hem(Q, has_veil, hx, hz, dress_bvh):
    """Count hair vertices below the veil hem and inside the dress/body (target 0)."""
    if not has_veil or hx is None:
        return 0
    hx_lo, hx_hi = float(hx[0]), float(hx[-1])
    count = 0
    for p in Q:
        if not (hx_lo - HAIR_HEM_X_PAD <= p[0] <= hx_hi + HAIR_HEM_X_PAD):
            continue
        hem_z = float(np.interp(np.clip(float(p[0]), hx_lo, hx_hi), hx, hz))
        if p[2] >= hem_z - HAIR_HEM_Z_TOL:
            continue
        hit_b = dress_bvh.ray_cast(Vector((float(p[0]), HAIR_BACK_RAY_Y, float(p[2]))),
                                   Vector((0.0, -1.0, 0.0)), HAIR_BACK_RAY_DIST)
        if hit_b[0] is None or p[1] >= float(hit_b[0].y) - HAIR_DRESS_EPS:
            continue
        hit_f = dress_bvh.ray_cast(Vector((float(p[0]), HAIR_FRONT_RAY_Y, float(p[2]))),
                                   Vector((0.0, 1.0, 0.0)), HAIR_FRONT_RAY_DIST)
        if hit_f[0] is not None and p[1] <= float(hit_f[0].y) + HAIR_DRESS_EPS:
            continue
        count += 1
    return count


def _cross_verts(Q, T, bvh):
    """Vertices of hair triangles that cross `bvh`."""
    if not len(T):
        return np.zeros(0, int)
    hits = {a for a, _ in BVHTree.FromPolygons([tuple(p) for p in Q], [tuple(int(v) for v in t) for t in T]).overlap(bvh)}
    return np.unique(T[sorted(hits)]) if hits else np.zeros(0, int)


def tuck_hair(hair, tocado, H, head, stats=None, style=None):
    """Ported capucha_ligera.tuck_hair: gathered hair stays inside veil; long hair exits smoothly over bodice back."""
    skull = np.array(SKULL_CENTRE, float)
    is_long_out = style in LONG_OUT_HAIRS
    kb = head.body.data.shape_keys.key_blocks
    old_kb = [k.value for k in kb]
    chest_extra = head.dressed_chest_down()
    pg.reset_pose(head.rig)
    for k in kb[1:]:
        k.value = 0.0
    fp.arms_down(head.rig, 1.0)
    bpy.context.view_layer.update()

    try:
        bvh_all = tocado_tree(tocado)
        has_veil = H.st["veil"] != "none"
        has_coif = H.st["coif"]
        has_hood = has_veil or has_coif
        bvh_hood = tocado_tree(tocado, only_parts=("veil", "coif")) if has_hood else bvh_all
        extra_chest = [chest_extra] if chest_extra is not None else ()
        front_bvh, _, _ = _posed_bvh([head.body, tocado], extra=extra_chest)
        back_bvh, _, _ = _posed_bvh([head.body], extra=extra_chest)

        shell = None
        hx = hz = None
        if has_veil:
            G_w = H.veil_weights[1] if (H.veil_weights is not None and len(H.veil_weights) > 1) else head.to_world(
                H.veil_grid.reshape(-1, 3)).reshape(H.veil_grid.shape)
            rim_L = G_w[0, ::-1]
            rz = rim_L[:, 2]
            order_r = np.argsort(rz)
            rz = rz[order_r]
            rx = np.abs(rim_L[order_r, 0])
            ry = rim_L[order_r, 1]
            shell = (rz, rx, ry)
            hem_w = G_w[:, -1, :]
            ox = np.argsort(hem_w[:, 0])
            hx, hz = hem_w[ox, 0], hem_w[ox, 2]

        def skull_floor(c, du, p):
            if p[2] >= skull[2] - HAIR_SKULL_FLOOR_Z_PAD:
                du_hat = du @ head.X
                return float(head.skin_env_r(du_hat)) + HAIR["floor_pad"]
            hit_s = head.body_tree.ray_cast(Vector(c + du * HEAD_RAY_START), Vector(-du), HEAD_RAY_START)
            if hit_s[0] is not None:
                return max(HEAD_RAY_START - float(hit_s[3]) + HAIR["floor_pad"], HAIR_RAY_MIN_R)
            return HAIR_RAY_MIN_R

        def diadem_clamp(p):
            p_hat = head.to_hat(p)
            h_hat = float(p_hat[2])
            z_lo, z_hi = HAIR_DIADEM_BAND_Z
            w_d = float(ss(z_lo - HAIR_DIADEM_BLEND, z_lo, h_hat) * (1.0 - ss(z_hi, z_hi + HAIR_DIADEM_BLEND, h_hat)))
            if w_d > 0.0:
                a_hat = math.atan2(float(p_hat[0]), -float(p_hat[1]))
                r_hat = math.hypot(float(p_hat[0]), float(p_hat[1]))
                r_dia = float(H.diadem_inner(a_hat, np.clip(h_hat, -HAIR_DIADEM_CLIP_H, HAIR_DIADEM_CLIP_H))) - HAIR["diadem_margin"]
                r_fl = float(head.floor(a_hat, h_hat)) + HAIR["floor_pad"]
                r_cap = max(r_dia, r_fl)
                r_goal = r_hat + w_d * (r_cap - r_hat)
                if r_hat > r_goal and r_hat > 1e-6:
                    sc = r_goal / r_hat
                    p_hat[0] *= sc
                    p_hat[1] *= sc
                    return head.to_world(p_hat)
            return p

        def back_floor_y(p, clear=None):
            pad = HAIR["back_clear"] if clear is None else clear
            hit_b = back_bvh.ray_cast(Vector((float(p[0]), HAIR_BACK_RAY_Y, float(p[2]))),
                                      Vector((0.0, -1.0, 0.0)), HAIR_BACK_RAY_DIST)
            return float(hit_b[0].y) + pad if hit_b[0] is not None else None

        tot = [0, 0, 0, 0]
        max_stretch_all = 0.0
        tips_under_all = 0
        for o in hair:
            P, E, T, Mw = hair_arrays(o)
            tot[2] += crossing(P, T, bvh_all)[1]
            L0 = np.linalg.norm(P[E[:, 1]] - P[E[:, 0]], axis=1) if len(E) else np.zeros(0, float)
            lab = islands(len(P), E)
            frontal = np.zeros(len(P), bool)
            for l in np.unique(lab):
                I = np.where(lab == l)[0]
                low = P[I[P[I, 2] < HAIR["low"]]]
                if len(low):
                    c = low.mean(0)
                    frontal[I] = math.atan2(abs(float(c[0])), -(float(c[1]) - float(skull[1]))) < HAIR["side"]

            def rule(p, f):
                p = np.asarray(p, float).copy()
                if not has_hood:
                    p = diadem_clamp(p)
                    return _clamp_in(bvh_all, p, HAIR["diadem_margin"], skull, skull_floor)[0]
                if f:
                    if has_veil:
                        p = _front_strand(p, shell, front_bvh)
                        if p[2] < HAIR["enter"][1]:
                            return p
                    p = diadem_clamp(p)
                    return _clamp_in(bvh_hood, p, HAIR["margin"], skull, skull_floor)[0]

                if has_veil and p[2] < HAIR["nape_fold"]:
                    az_sk = math.atan2(abs(float(p[0])), -(float(p[1]) - float(skull[1])))
                    rz_min, rz_max = float(rz[0]), float(rz[-1])
                    z_clip = np.clip(float(p[2]), rz_min, rz_max)
                    ry_edge = float(np.interp(z_clip, rz, ry))
                    rx_edge = float(np.interp(z_clip, rz, rx))
                    if az_sk >= VEIL_FRONT_MAX_A - HAIR_BACK_AZ_PAD or (
                        p[1] > ry_edge - HAIR_BACK_Y_PAD and abs(float(p[0])) <= rx_edge + HAIR_BACK_Y_PAD
                    ):
                        hem_z_i = float(np.interp(np.clip(float(p[0]), float(hx[0]), float(hx[-1])), hx, hz))
                        rx_z = float(np.interp(np.clip(max(float(p[2]), hem_z_i), rz_min, rz_max), rz, rx))
                        x_lim = max(rx_z - HAIR["nape_side_pad"], HAIR["nape_gather"])
                        if not is_long_out:
                            z_floor = hem_z_i + HAIR["hem_tuck_up"]
                            h_avail = max(HAIR["nape_fold"] - z_floor, 0.02)
                            d_below = HAIR["nape_fold"] - p[2]
                            p[2] = HAIR["nape_fold"] - h_avail * math.tanh(d_below / h_avail)
                            y_fl = back_floor_y(p, HAIR["back_clear"])
                            w_g = float(ss(HAIR["nape_fold"], HAIR["nape_fold"] - HAIR["nape_ramp"], p[2]))
                            p[0] = p[0] + w_g * (float(np.clip(p[0], -x_lim, x_lim)) - p[0])
                            if p[2] > HAIR["nape_y_min_z"] and p[1] < HAIR["nape_y_min"]:
                                p[1] = HAIR["nape_y_min"]
                            if y_fl is not None and p[1] < y_fl:
                                p[1] = y_fl
                            return _clamp_in(bvh_hood, p, HAIR["margin"], skull, skull_floor, back_y_floor=y_fl)[0]

                        if p[2] >= hem_z_i:
                            y_fl = back_floor_y(p, HAIR["back_clear"])
                            w_g = float(ss(HAIR["nape_fold"], HAIR["nape_fold"] - HAIR["nape_ramp"], p[2]))
                            p[0] = p[0] + w_g * (float(np.clip(p[0], -x_lim, x_lim)) - p[0])
                            if p[2] > HAIR["nape_y_min_z"] and p[1] < HAIR["nape_y_min"]:
                                p[1] = HAIR["nape_y_min"]
                            if y_fl is not None and p[1] < y_fl:
                                p[1] = y_fl
                            return _clamp_in(bvh_hood, p, HAIR["margin"], skull, skull_floor, back_y_floor=y_fl)[0]

                        y_fl_out = back_floor_y(p, HAIR["hem_back_clear"])
                        t_out = float(ss(hem_z_i, hem_z_i - HAIR["hem_exit"], p[2]))
                        if t_out < 1.0:
                            y_hem_seed = max(float(p[1]), y_fl_out) if y_fl_out is not None else float(p[1])
                            p_hem = np.array((float(np.clip(p[0], -x_lim, x_lim)), y_hem_seed, hem_z_i + HAIR["hem_clamp_dz"]))
                            p_hem_in = _clamp_in(bvh_hood, p_hem, HAIR["margin"], skull, skull_floor, back_y_floor=y_fl_out)[0]
                            p[0] = p_hem_in[0] + (p[0] - p_hem_in[0]) * t_out
                            y_nat = max(float(p[1]), y_fl_out) if y_fl_out is not None else float(p[1])
                            p[1] = p_hem_in[1] + (y_nat - p_hem_in[1]) * t_out
                        if y_fl_out is not None and p[1] < y_fl_out:
                            p[1] = y_fl_out
                        return p

                p = diadem_clamp(p)
                return _clamp_in(bvh_hood, p, HAIR["margin"], skull, skull_floor)[0]

            Q = np.array([rule(p, f) for p, f in zip(P, frontal)])
            D = Q - P
            mv = np.linalg.norm(D, axis=1) > HAIR_SMOOTH_EPS
            if len(E):
                cnt = np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1).astype(float)[:, None]
                for _ in range(HAIR["smooth"]):
                    mean = np.stack([
                        np.bincount(E[:, 0], D[E[:, 1], c], len(P)) + np.bincount(E[:, 1], D[E[:, 0], c], len(P))
                        for c in range(3)
                    ], 1) / cnt
                    D[mv] += HAIR_SMOOTH_ALPHA * (mean[mv] - D[mv])
            Q = np.array([rule(p, f) for p, f in zip(P + D, frontal)])

            def enforce_body_floors(Q_arr):
                Q_arr = Q_arr.copy()
                rz_min, rz_max = (float(rz[0]), float(rz[-1])) if has_veil else (0.0, 0.0)
                hx_lo, hx_hi = (float(hx[0]), float(hx[-1])) if has_veil else (0.0, 0.0)
                band_z = float(head.C[2])
                for i in range(len(Q_arr)):
                    p = Q_arr[i]
                    if abs(float(p[2]) - band_z) < HAIR_DIADEM_CHECK_Z:
                        p = diadem_clamp(p)
                        Q_arr[i] = p
                    if not has_veil:
                        continue
                    if frontal[i]:
                        if p[2] < HAIR["enter"][1]:
                            hit_f = back_bvh.ray_cast(Vector((float(p[0]), HAIR_FRONT_RAY_Y, float(p[2]))),
                                                      Vector((0.0, 1.0, 0.0)), HAIR_FRONT_RAY_DIST)
                            if hit_f[0] is not None:
                                lim_y = float(hit_f[0].y) - HAIR["front"]
                                if p[1] > lim_y:
                                    hit_b = back_bvh.ray_cast(Vector((float(p[0]), HAIR_BACK_RAY_Y, float(p[2]))),
                                                              Vector((0.0, -1.0, 0.0)), HAIR_BACK_RAY_DIST)
                                    if hit_b[0] is None or p[1] < float(hit_b[0].y) + HAIR["back_clear"]:
                                        Q_arr[i, 1] = lim_y
                        continue
                    if p[2] < HAIR["nape_fold"]:
                        az_sk = math.atan2(abs(float(p[0])), -(float(p[1]) - float(skull[1])))
                        z_clip = np.clip(float(p[2]), rz_min, rz_max)
                        ry_edge = float(np.interp(z_clip, rz, ry))
                        rx_edge = float(np.interp(z_clip, rz, rx))
                        if az_sk >= VEIL_FRONT_MAX_A - HAIR_BACK_AZ_PAD or (
                            p[1] > ry_edge - HAIR_BACK_Y_PAD and abs(float(p[0])) <= rx_edge + HAIR_BACK_Y_PAD
                        ):
                            hem_z_i = float(np.interp(np.clip(float(p[0]), hx_lo, hx_hi), hx, hz))
                            if not is_long_out and p[2] < hem_z_i + HAIR["hem_tuck_up"]:
                                p[2] = hem_z_i + HAIR["hem_tuck_up"]
                            clr = HAIR["hem_back_clear"] if p[2] < hem_z_i else HAIR["back_clear"]
                            y_fl = back_floor_y(p, clr)
                            if y_fl is not None and p[1] < y_fl:
                                p[1] = y_fl
                return Q_arr

            def polish_cross(Q_arr, rounds):
                Q_arr = Q_arr.copy()
                moved_in = np.zeros(len(Q_arr), dtype=bool)
                bad = _cross_verts(Q_arr, T, bvh_all)
                for _ in range(rounds):
                    if not len(bad):
                        break
                    for i in bad:
                        Q_arr[i, 0] *= HAIR["cross_x_shrink"]
                        if frontal[i] and Q_arr[i, 2] < HAIR["enter"][0]:
                            Q_arr[i, 1] -= HAIR["cross_y_step"]
                        else:
                            moved_in[i] = True
                            Q_arr[i, 1] += HAIR["cross_in_k"] * (skull[1] - Q_arr[i, 1])
                            if Q_arr[i, 2] > skull[2] + HAIR_CROWN_TOP_Z_PAD:
                                Q_arr[i, 2] += HAIR["cross_in_k"] * (skull[2] - Q_arr[i, 2])
                            elif Q_arr[i, 2] < HAIR["nape_fold"]:
                                y_fl_i = back_floor_y(Q_arr[i], HAIR["back_clear"])
                                if y_fl_i is not None and Q_arr[i, 1] < y_fl_i:
                                    Q_arr[i, 1] = y_fl_i
                    bad = _cross_verts(Q_arr, T, bvh_all)
                return enforce_body_floors(Q_arr), moved_in

            crossed_in_pin = np.zeros(len(Q), dtype=bool)
            Q, moved_in = polish_cross(Q, HAIR["cross_iters"])
            crossed_in_pin |= moved_in
            vis_mask = _visible_mask(Q, skull, has_hood, has_veil, bvh_hood, hx, hz)

            edge_cap = np.full(len(E), HAIR_STRETCH_CAP, float)
            if len(E):
                L_now = np.linalg.norm(Q[E[:, 1]] - Q[E[:, 0]], axis=1)
                vis_e_now = vis_mask[E[:, 0]] | vis_mask[E[:, 1]]
                front_e_now = frontal[E[:, 0]] | frontal[E[:, 1]]
                over_f = (L0 > HAIR_EDGE_MIN_LEN) & vis_e_now & front_e_now & (L_now > L0 * (1.0 + HAIR_STRETCH_CAP))
                if over_f.any():
                    bad_islands = np.unique(lab[E[over_f].ravel()])
                    in_bad_f = np.isin(lab, bad_islands)
                    edge_cap[in_bad_f[E[:, 0]] & in_bad_f[E[:, 1]]] = HAIR_FRONT_RELAX_CAP

            Q = _follow_stretch(Q, P, E, L0, pin_mask=~vis_mask, anchor_mask=crossed_in_pin,
                                cap_arr=edge_cap, iters=HAIR_STRETCH_ITERS,
                                pin_weight=HAIR_STRETCH_PIN_W, floor_fn=enforce_body_floors)

            for _ in range(HAIR_CROSS_RELAX_ROUNDS):
                n_cross = crossing(Q, T, bvh_all)[1]
                vis_mask = _visible_mask(Q, skull, has_hood, has_veil, bvh_hood, hx, hz)
                has_over = _has_over_stretch(Q, E, L0, vis_mask, HAIR_STRETCH_CAP)
                if n_cross == 0 and not has_over:
                    break
                if n_cross > 0:
                    Q, moved_in = polish_cross(Q, HAIR_CROSS_FINAL_ITERS)
                    crossed_in_pin |= moved_in
                    vis_mask = _visible_mask(Q, skull, has_hood, has_veil, bvh_hood, hx, hz)
                if len(E):
                    vis_edge_mask = vis_mask[E[:, 0]] | vis_mask[E[:, 1]]
                    Q = _follow_stretch(Q, P, E, L0, pin_mask=~vis_mask, anchor_mask=crossed_in_pin,
                                        edge_mask=vis_edge_mask, cap_arr=edge_cap,
                                        iters=HAIR_STRETCH_POST_ITERS, pin_weight=0.0,
                                        floor_fn=enforce_body_floors)

            vis_mask = _visible_mask(Q, skull, has_hood, has_veil, bvh_hood, hx, hz)
            if len(E):
                valid_e = (L0 > HAIR_EDGE_MIN_LEN) & (vis_mask[E[:, 0]] | vis_mask[E[:, 1]])
                if valid_e.any():
                    L1 = np.linalg.norm(Q[E[valid_e, 1]] - Q[E[valid_e, 0]], axis=1)
                    max_stretch_all = max(max_stretch_all, max(0.0, float(np.max((L1 - L0[valid_e]) / L0[valid_e])) * 100.0))

            tips_under_all += _tips_under_hem(Q, has_veil, hx, hz, back_bvh)
            tot[3] += crossing(Q, T, bvh_all)[1]
            tot[0] += int((np.linalg.norm(Q - P, axis=1) > HAIR_MOVE_EPS).sum())
            Mi = np.linalg.inv(Mw)
            R = Q @ Mi[:3, :3].T + Mi[:3, 3]
            o.data.vertices.foreach_set("co", R.ravel())
            o.data.update()
    finally:
        pg.reset_pose(head.rig)
        for k, v in zip(kb, old_kb):
            k.value = v
        bpy.context.view_layer.update()

    if stats is not None:
        stats["max_stretch_pct"] = max_stretch_all
        stats["tips_under_hem"] = tips_under_all
    return tot


class Wig:
    """A female VRoid hairstyle on the head; wear() tucks it under the headdress, loose() restores it."""

    def __init__(self, body, rig, style):
        pg.reset_pose(rig)
        am.tb.SEX = "f"
        before = set(bpy.data.objects)
        am.sheet_hair(body, style)
        self.new = [o for o in bpy.data.objects if o not in before]
        self.hair = [o for o in self.new if o.type == "MESH"]
        bpy.context.view_layer.update()
        self.co = [[c for v in o.data.vertices for c in v.co] for o in self.hair]
        self.style = style
        self.last_stats = {}

    def loose(self):
        for o, co in zip(self.hair, self.co):
            o.data.vertices.foreach_set("co", co)
            o.data.update()

    def wear(self, tocado, H, head):
        self.loose()
        stats = {}
        tot = tuck_hair(self.hair, tocado, H, head, stats=stats, style=self.style)
        self.last_stats = stats
        print("PELO %-22s mueve %5d vertices, baja %3d mechones, cruces %4d -> %d, estira max %5.1f%%, puntas bajo el ruedo: %d" % (
            self.style, tot[0], tot[1], tot[2], tot[3], stats.get("max_stretch_pct", 0.0), stats.get("tips_under_hem", 0)))
        return tot

    def remove(self):
        for o in self.new:
            if o.name in bpy.data.objects:
                bpy.data.objects.remove(o, do_unlink=True)


def styles(sex="f"):
    import glob
    out = []
    for p in sorted(glob.glob(os.path.join(ap.OUT, "..", "Personajes", "pelo_*_%s.fbx" % sex))):
        out.append(os.path.basename(p)[5:-6])
    return out


# ------------------------------------------------------------------ measurements (medir)

def poses():
    """Female test poses including head turns/nods, arms down, guard, run, overhead, sit."""
    out = dict(
        T=lambda r, k: None,
        abajo=fp.arms_down,
        guardia=fb.pose_guard,
        sentada=fl.pose_sit,
        adelante=ab.pose_forward,
        arriba=pg.pose_overhead,
    )

    def pose_run(r, k):
        fp.arms_down(r, k)
        for b, a in (("Spine", -8), ("LeftUpperLeg", -62), ("LeftLowerLeg", 75), ("RightUpperLeg", 32), ("RightLowerLeg", 50)):
            pg.rotw(r, b, (1, 0, 0), a)
        for s, a in ((1, -35), (-1, 35)):
            pg.rotw(r, ("Left" if s > 0 else "Right") + "UpperArm", (1, 0, 0), -a)
            pg.rotw(r, ("Left" if s > 0 else "Right") + "LowerArm", (1, 0, 0), -70)

    def nod(ax, g):
        def f(r, k):
            out["abajo"](r, k)
            pg.rotw(r, "Neck", ax, g * 0.4)
            pg.rotw(r, "Head", ax, g * 0.6)
        return f

    out.update(
        correr=pose_run,
        atras=nod((1, 0, 0), -25),
        cabizbajo=nod((1, 0, 0), 25),
        ladeada=nod((0, 1, 0), 20),
        girada=nod((0, 0, 1), 55),
    )
    return out


def _diadem_gaps(body, tocado, head, H, hair_objs=None):
    """Measure diadem inner band gaps (max and median mm) to hair or skin across the entire band."""
    me = tocado.data
    V = np.array([tocado.matrix_world @ v.co for v in me.vertices])
    pids = np.zeros(len(V), np.float32)
    if "parte" in me.attributes:
        me.attributes["parte"].data.foreach_get("value", pids)
    dia_idx = np.flatnonzero(np.round(pids).astype(int) == PART_ID["diadem"])
    Vh = head.to_hat(V[dia_idx])
    aa = np.arctan2(Vh[:, 0], -Vh[:, 1])
    rr = np.hypot(Vh[:, 0], Vh[:, 1])
    inner_mask = (np.abs(Vh[:, 2]) < 0.006) & (rr <= H.diadem_inner(aa, Vh[:, 2]) + 0.0005)
    pts_w = V[dia_idx[inner_mask]] if inner_mask.any() else V[dia_idx]

    body.data.calc_loop_triangles()
    T_skin = [tuple(t.vertices) for t in body.data.loop_triangles]
    B_skin = [tuple(body.matrix_world @ v.co) for v in body.data.vertices]
    bvh_skin = BVHTree.FromPolygons(B_skin, T_skin)
    N_skin = vnormals(B_skin, T_skin)

    d_skin = []
    signed_d = []
    for p in pts_w:
        loc, _, fi, d = bvh_skin.find_nearest(Vector(p))
        if loc is not None:
            d_skin.append(float(d) * 1000.0)
            tri = T_skin[fi]
            ns = N_skin[list(tri)].sum(0)
            ns = ns / max(float(np.linalg.norm(ns)), 1e-12)
            signed_d.append(float((p - np.array(loc)) @ ns) * 1000.0)
    d_skin_arr = np.array(d_skin) if d_skin else np.zeros(1)
    signed_d_arr = np.array(signed_d) if signed_d else np.zeros(1)
    if not hair_objs:
        print("  DIADEMA a cuero cabelludo (sin pelo): min %.2f mm, mediana %.2f mm, max %.2f mm (%d pts)" % (
            float(signed_d_arr.min()), float(np.median(signed_d_arr)), float(signed_d_arr.max()), len(pts_w)))
        return float(np.median(d_skin_arr)), float(d_skin_arr.max())

    h_pts, h_tris = [], []
    for o in hair_objs:
        P_h, _, T_h, _ = hair_arrays(o)
        b_o = len(h_pts)
        h_pts += [tuple(p) for p in P_h]
        h_tris += [tuple(b_o + int(k) for k in t) for t in T_h]
    if not h_tris:
        return float(np.median(d_skin_arr)), float(d_skin_arr.max())

    bvh_hair = BVHTree.FromPolygons(h_pts, h_tris)
    d_hair_or_skin = []
    for p, ds in zip(pts_w, d_skin_arr):
        loc, _, _, d = bvh_hair.find_nearest(Vector(p), 0.05)
        dh = float(d) * 1000.0 if loc is not None else 99.0
        d_hair_or_skin.append(min(ds, dh))
    d_hs = np.array(d_hair_or_skin)
    print("    diadema a pelo o piel (banda): mediana %.2f mm, max %.2f mm (%d pts)" % (
        float(np.median(d_hs)), float(d_hs.max()), len(d_hs)))
    return float(np.median(d_hs)), float(d_hs.max())


def _veil_shoulder_gap(body, rig, tocado, pose_fn=None):
    """Measure veil clearance at shoulders/trapezius (min, median, max mm over skin)."""
    pg.reset_pose(rig)
    if pose_fn is not None:
        pose_fn(rig, 1.0)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    eb = body.evaluated_get(dg)
    mb = eb.to_mesh()
    mb.calc_loop_triangles()
    V_s = np.array([eb.matrix_world @ v.co for v in mb.vertices])
    T_s = [tuple(t.vertices) for t in mb.loop_triangles]
    eb.to_mesh_clear()
    bvh_s = BVHTree.FromPolygons([tuple(p) for p in V_s], T_s)
    N_s = vnormals(V_s, T_s)

    et = tocado.evaluated_get(dg)
    mt = et.to_mesh()
    Vt = np.array([et.matrix_world @ v.co for v in mt.vertices])
    pids = np.zeros(len(Vt), np.float32)
    src_attr = mt.attributes.get("parte") or tocado.data.attributes.get("parte")
    if src_attr is not None and len(src_attr.data) == len(Vt):
        src_attr.data.foreach_get("value", pids)
    et.to_mesh_clear()

    z_lo, z_hi = VEIL_SHOULDER_MEASURE_Z
    veil_sh_idx = np.flatnonzero(
        (np.round(pids).astype(int) == PART_ID["veil"])
        & (Vt[:, 2] >= z_lo) & (Vt[:, 2] <= z_hi)
    )
    signed_sh = []
    for p in Vt[veil_sh_idx]:
        loc, _, fi, _ = bvh_s.find_nearest(Vector(p))
        if loc is not None:
            ns = N_s[list(T_s[fi])].sum(0)
            ns = ns / max(float(np.linalg.norm(ns)), 1e-12)
            signed_sh.append(float((p - np.array(loc)) @ ns) * 1000.0)
    arr = np.array(signed_sh) if signed_sh else np.zeros(1)
    return float(arr.min()), float(np.median(arr)), float(arr.max()), len(arr)


def measure(body, rig, tocado, head, H):
    """Full QA measurement: poses (total + veil skin crossings), face/body keys, diadem gaps, shoulder veil gap, hair crossings per hairstyle."""
    P = poses()
    names = {g.index: g.name for g in body.vertex_groups}
    dom = [names[max(v.groups, key=lambda x: x.weight).group] if v.groups else "?" for v in body.data.vertices]
    body.data.calc_loop_triangles()
    T = [tuple(t.vertices) for t in body.data.loop_triangles]
    dg = bpy.context.evaluated_depsgraph_get

    def skin_eval():
        e = body.evaluated_get(dg())
        me = e.to_mesh()
        V = [tuple(e.matrix_world @ v.co) for v in me.vertices]
        e.to_mesh_clear()
        return V

    print("MEDIDAS tocado contra la piel (triangulos de piel que cruzan el tocado / solo velo, por hueso)")
    bvh_tocado = tocado_tree(tocado)
    for label, fn in P.items():
        pg.reset_pose(rig)
        fn(rig, 1.0)
        V = skin_eval()
        bvh_t = tocado_tree(tocado)
        bvh_v = tocado_tree(tocado, only_parts=("veil",)) if H.st["veil"] != "none" else None
        bvh_skin_pose = BVHTree.FromPolygons(V, T)
        hits = {a for a, _ in bvh_skin_pose.overlap(bvh_t)}
        hits_v = len({a for a, _ in bvh_skin_pose.overlap(bvh_v)}) if bvh_v is not None else 0
        by = {}
        for k in hits:
            b = dom[T[k][0]]
            by[b] = by.get(b, 0) + 1
        print("  %-10s total=%d (velo=%d) %s" % (
            label, len(hits), hits_v, dict(sorted(by.items(), key=lambda x: -x[1])) if by else ""))

    pg.reset_pose(rig)
    kb = body.data.shape_keys.key_blocks
    for key in [k for k in list(pv.KEYS_FACE) + ["Weight_Heavy", "Muscle_High", "Bust_Max", "Shoulders_Wide"] if k in kb]:
        kb[key].value = 1.0
        bpy.context.view_layer.update()
        n = len(BVHTree.FromPolygons(skin_eval(), T).overlap(bvh_tocado))
        print("  clave %-15s cruces %d" % (key, n))
        kb[key].value = 0.0
    bpy.context.view_layer.update()

    _diadem_gaps(body, tocado, head, H)

    Vt_w = np.array([tocado.matrix_world @ v.co for v in tocado.data.vertices])
    Vt_h = head.to_hat(Vt_w)
    pids_m = np.zeros(len(Vt_h), np.float32)
    if "parte" in tocado.data.attributes:
        tocado.data.attributes["parte"].data.foreach_get("value", pids_m)
    pid_i = np.round(pids_m).astype(int)
    az_m = np.arctan2(Vt_h[:, 0], -Vt_h[:, 1])
    dia_m = pid_i == PART_ID["diadem"]
    flm_m = pid_i == PART_ID["flame"]
    if H.st["diadem"] == "flame" and not H.st["coif"] and dia_m.any() and flm_m.any():
        c_band = dia_m & (np.abs(az_m) < 0.12)
        c_flm = flm_m & (np.abs(az_m) < 0.25)
        s_band = dia_m & (np.abs(np.abs(az_m) - FLAME_SIDE_A) < 0.15)
        s_flm = flm_m & (np.abs(az_m) > 0.50)
        h_c_cm = (float(Vt_h[c_flm, 2].max()) - float(Vt_h[c_band, 2].max())) * 100.0 if (c_band.any() and c_flm.any()) else 0.0
        h_s_cm = (float(Vt_h[s_flm, 2].max()) - float(Vt_h[s_band, 2].max())) * 100.0 if (s_band.any() and s_flm.any()) else 0.0
        print("  LLAMAS medidas (sobre banda): central %.2f cm, laterales %.2f cm" % (h_c_cm, h_s_cm))

    if H.st["veil"] != "none":
        veil_m = pid_i == PART_ID["veil"]
        if veil_m.any():
            z_v_min = float(Vt_h[veil_m, 2].min())
            low_v = Vt_h[veil_m & (Vt_h[:, 2] <= z_v_min + 0.08)]
            print("  VELO ancho dobladillo: %.1f cm (z_hat %.3f..%.3f m)" % (
                (float(low_v[:, 0].max()) - float(low_v[:, 0].min())) * 100.0, z_v_min, float(Vt_h[veil_m, 2].max())))
        sh_min_a, sh_med_a, sh_max_a, sh_n_a = _veil_shoulder_gap(body, rig, tocado, pose_fn=fp.arms_down)
        sh_min_t, sh_med_t, sh_max_t, sh_n_t = _veil_shoulder_gap(body, rig, tocado, pose_fn=None)
        print("  VELO en hombros (abajo, z %.2f-%.2f): min %.2f mm, mediana %.2f mm, max %.2f mm (%d pts)" % (
            VEIL_SHOULDER_MEASURE_Z[0], VEIL_SHOULDER_MEASURE_Z[1], sh_min_a, sh_med_a, sh_max_a, sh_n_a))
        print("  VELO en hombros (T,     z %.2f-%.2f): min %.2f mm, mediana %.2f mm, max %.2f mm (%d pts)" % (
            VEIL_SHOULDER_MEASURE_Z[0], VEIL_SHOULDER_MEASURE_Z[1], sh_min_t, sh_med_t, sh_max_t, sh_n_t))

    print("PELO por peinado (cruces velo / total tocado, estira max, puntas bajo el ruedo, diadema a pelo o piel):")
    summary = []
    for st_h in styles("f"):
        w = Wig(body, rig, st_h)
        _, _, before_all, after_all = w.wear(tocado, H, head)
        after_veil = hair_crossing(w.hair, tocado, only_parts=("veil",)) if H.st["veil"] != "none" else 0
        med_d, max_d = _diadem_gaps(body, tocado, head, H, hair_objs=w.hair)
        st_pct = w.last_stats.get("max_stretch_pct", 0.0)
        tips_n = w.last_stats.get("tips_under_hem", 0)
        summary.append((st_h, after_veil, before_all, after_all, st_pct, tips_n, med_d, max_d))
        print("  %-22s cruces velo: %3d  total tocado: %3d -> %3d  estira max: %5.1f%%  puntas bajo el ruedo: %2d  diadema med/max: %.2f / %.2f mm" % (
            st_h, after_veil, before_all, after_all, st_pct, tips_n, med_d, max_d))
        w.remove()
    pg.reset_pose(rig)
    return summary


# ------------------------------------------------------------------ rendering & gallery sheets

def dress(body):
    body.hide_render = False
    try:
        import vestido_maga as vm
        vm.hide_bra(body)
    except Exception:
        pass
    if bpy.context.scene.world.node_tree.nodes.get("tocado_luz") is None:
        pp.review_light()
        bpy.context.scene.view_settings.exposure += EXPOSURE
        n = bpy.context.scene.world.node_tree.nodes.new("ShaderNodeValue")
        n.name = "tocado_luz"


def _pair_with_label(f_path, q_path, lbl_text, out_path):
    """Combine front + 3/4 tiles with a single-line Spanish label strip across the bottom."""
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


def variants_sheet(body, rig, head, tocado_base=None, semillas_list=None, px=380):
    """Render 8 seeds (front + 3/4, hair worn) with 1-line Spanish labels into GALLERY/tocado_semillas.png."""
    os.makedirs(TILES, exist_ok=True)
    os.makedirs(GALLERY, exist_ok=True)
    dress(body)
    if tocado_base is not None:
        tocado_base.hide_render = True
    sc = bpy.context.scene
    sc.render.resolution_percentage = round(px / 420 * 100)
    H_f = 1.70
    s_list = list(semillas_list) if semillas_list is not None else default_sheet_seeds()
    wig = Wig(body, rig, MAIN_HAIR)
    pairs = []
    for sd in s_list:
        cfg = variant(sd)
        ob, H_sd = build("tocado_custodia_var_%d" % sd, rig, head, cfg)
        wig.wear(ob, H_sd, head)
        pg.reset_pose(rig)
        fp.arms_down(rig, 1.0)
        f_path = os.path.join(TILES, "sem_s%d_f.png" % sd)
        q_path = os.path.join(TILES, "sem_s%d_34.png" % sd)
        pair_path = os.path.join(TILES, "sem_s%d_pair.png" % sd)
        ap.tile(rig, 0, "", f_path, SEED_VIEW["pivot"] * H_f, SEED_VIEW["ortho"] * H_f)
        ap.tile(rig, -42, "", q_path, SEED_VIEW["pivot"] * H_f, SEED_VIEW["ortho"] * H_f)
        pairs.append(_pair_with_label(f_path, q_path, label_es(sd, cfg), pair_path))
        me = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        bpy.data.meshes.remove(me)
    wig.remove()
    if tocado_base is not None:
        tocado_base.hide_render = False
    pg.reset_pose(rig)
    rows = [pairs[k:k + 2] for k in range(0, len(pairs), 2)]
    out_path = os.path.join(GALLERY, "tocado_semillas.png")
    pg.stitch(rows, out_path)
    print("semillas ->", out_path)
    return out_path


def shots(body, rig, tocado, H, head, want=None, px=420, semillas=None):
    """Render seed 0 across hairstyles (front, 3/4, profile, back, sitting) -> tocado.png + tocado_semillas.png."""
    os.makedirs(TILES, exist_ok=True)
    os.makedirs(GALLERY, exist_ok=True)
    dress(body)
    sc = bpy.context.scene
    sc.render.resolution_percentage = round(px / 420 * 100)
    H_f = 1.70
    P = poses()

    def render_one(name, pose_name, rz, view, label=""):
        if want and not any(name.startswith(w) for w in want):
            return None
        pg.reset_pose(rig)
        P[pose_name](rig, 1.0)
        path = os.path.join(TILES, name + ".png")
        ap.tile(rig, rz, label, path, view["pivot"] * H_f, view["ortho"] * H_f)
        return path

    # Row 0: seed 0 solo (body hidden) + seed 0 with custodia_pecho_f (if custodia_f.blend exists)
    body.hide_render = True
    solo_row = []
    for tag, rz, lbl in (("f", 0, "solo frente"), ("q", -38, "solo 3/4"), ("p", -90, "solo perfil"), ("e", 180, "solo espalda")):
        p_out = render_one("solo_" + tag, "abajo", rz, SOLO_VIEW, lbl)
        if p_out:
            solo_row.append(p_out)
    body.hide_render = False

    custodia_tiles = []
    want_cust = (not want) or any("custodia_q".startswith(w) or "custodia_e".startswith(w) for w in want)
    if os.path.exists(CUSTODIA_BLEND) and want_cust:
        with bpy.data.libraries.load(CUSTODIA_BLEND, link=False) as (data_from, data_to):
            if CUSTODIA_CHEST_NAME in data_from.objects:
                data_to.objects = [CUSTODIA_CHEST_NAME]
        chest_ob = next((o for o in data_to.objects if o is not None), None)
        if chest_ob is not None:
            if chest_ob.name not in bpy.context.scene.collection.objects:
                bpy.context.scene.collection.objects.link(chest_ob)
            chest_ob.parent = rig
            chest_ob.hide_render = False
            if chest_ob.data.shape_keys:
                for kb in chest_ob.data.shape_keys.key_blocks:
                    kb.value = 0.0
            arm_m = next((m for m in chest_ob.modifiers if m.type == "ARMATURE"), None)
            if arm_m is None:
                arm_m = chest_ob.modifiers.new("Armature", "ARMATURE")
            arm_m.object = rig
            w_c = Wig(body, rig, MAIN_HAIR)
            w_c.wear(tocado, H, head)
            for tag_c, rz_c, lbl_c in (("custodia_q", -38, "custodia s0: 3/4"), ("custodia_e", 180, "custodia s0: espalda")):
                p_c = render_one(tag_c, "abajo", rz_c, CUSTODIA_VIEW, lbl_c)
                if p_c:
                    custodia_tiles.append(p_c)
            w_c.remove()
            c_me = chest_ob.data
            bpy.data.objects.remove(chest_ob, do_unlink=True)
            if c_me.users == 0:
                bpy.data.meshes.remove(c_me)

    # Hairstyles rows: front, 3/4, profile, back, sitting
    hair_rows = []
    first_sit = None
    for st_h in SHEET_HAIRS:
        if want and not any(("pelo_" + st_h).startswith(w) or w.startswith("pelo_" + st_h) for w in want):
            continue
        w = Wig(body, rig, st_h)
        w.wear(tocado, H, head)
        row = []
        for tag, pose_n, rz, vw, lv in (
            ("f", "abajo", 0, HEAD_VIEW, "frente"),
            ("q", "abajo", -38, HEAD_VIEW, "3/4"),
            ("p", "abajo", -90, HEAD_VIEW, "perfil"),
            ("e", "abajo", 180, HEAD_VIEW, "espalda"),
            ("s", "sentada", -38, SIT_VIEW, "sentada"),
        ):
            p_out = render_one("pelo_%s_%s" % (st_h, tag), pose_n, rz, vw, "%s: %s" % (st_h, lv))
            if p_out:
                row.append(p_out)
                if tag == "s" and first_sit is None:
                    first_sit = p_out
        if row:
            hair_rows.append(row)
        w.remove()

    row0_extra = custodia_tiles if custodia_tiles else ([first_sit] if first_sit is not None else [])
    if len(solo_row) == 4 and row0_extra and len(hair_rows) == len(SHEET_HAIRS):
        all_rows = [solo_row + row0_extra] + hair_rows
        out_main = os.path.join(GALLERY, "tocado.png")
        pg.stitch(all_rows, out_main)
        print("tocado ->", out_main)

    if not want or any(w.startswith("sem") for w in want):
        variants_sheet(body, rig, head, tocado_base=tocado, semillas_list=semillas, px=min(px, 380))
    pg.reset_pose(rig)


# ------------------------------------------------------------------ FBX export

def plain(name):
    return name.split(".", 1)[0]


def export_seed(seed=0, src_blend=None):
    """Export tocado_custodia_s<k>_f.fbx (k = index in SHEET_SEEDS) with custom properties and ap.verify."""
    assert seed in SHEET_SEEDS, (seed, SHEET_SEEDS)
    k = SHEET_SEEDS.index(seed)
    name = "tocado_custodia_s%d_f" % k
    if src_blend and os.path.exists(src_blend):
        bpy.ops.wm.open_mainfile(filepath=src_blend)
        ob = bpy.data.objects["tocado_custodia_f"]
        rig = ob.find_armature()
    else:
        body, rig = pg.open_sex("f")
        head = Head(body, rig)
        ob, _ = build(name, rig, head, variant(seed))
    ob.name = ob.data.name = name
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
        bpy.data.objects.remove(o, do_unlink=True)
    me = ob.data
    used = {q.material_index for q in me.polygons}
    for i in reversed(range(len(me.materials))):
        if i not in used:
            me.materials.pop(index=i)
    mnames = [plain(m.name) for m in me.materials]
    assert len(set(mnames)) == len(mnames) and all(n.startswith("custodia_") for n in mnames), mnames
    for m in bpy.data.materials:
        m.name = "vieja_" + m.name
    for i, mn in enumerate(mnames):
        me.materials[i] = bpy.data.materials.new(mn)
    me.update()
    me.calc_loop_triangles()
    tris = len(me.loop_triangles)
    print("EXPORTANDO %s (seed=%d): %d tris, %d verts, mats=%s, props=(%s, %s, %s)" % (
        name, seed, tris, len(me.vertices), mnames, ob.get("rareza"), ob.get("juego"), ob.get("material")))
    os.makedirs(OUT_DIR, exist_ok=True)
    fbx = os.path.join(OUT_DIR, name + ".fbx")
    gc.export(rig, [ob], fbx)
    ap.verify(fbx, [name])
    o2 = bpy.data.objects[name]
    o2.data.calc_loop_triangles()
    assert len(o2.data.loop_triangles) == tris, (name, len(o2.data.loop_triangles), tris)
    print("VERIFY props %s: rareza=%s juego=%s material=%s" % (
        name, o2.get("rareza"), o2.get("juego"), o2.get("material")))
    return fbx


# ------------------------------------------------------------------ CLI

def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    seed = next((int(a[5:]) for a in args if a.startswith("seed=")), None)
    if seed is None and "seed" in args:
        seed = int(args[args.index("seed") + 1])
    if seed is None:
        seed = 0
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 420)
    want = [w for a in args if a.startswith("fotos=") or a.startswith("foto=") for w in a.split("=", 1)[1].split(",") if w]
    semillas_arg = next((a[9:] for a in args if a.startswith("semillas=")), None)
    semillas = [int(x) for x in semillas_arg.split(",") if x] if semillas_arg else None

    print("SHEET_SEEDS:", SHEET_SEEDS)
    for k_s, sd_s in enumerate(SHEET_SEEDS):
        print("  sheet[%d] seed=%d: %s" % (k_s, sd_s, label_es(sd_s, variant(sd_s))))

    if "export=all" in args or ("export" in args and "todos" in args):
        for sd_s in SHEET_SEEDS:
            export_seed(sd_s)
        return

    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        tocado = bpy.data.objects["tocado_custodia_f"]
        head = Head(body, rig)
        H, _ = assemble_mesh(
            variant(0),
            head.R,
            band_r_fn=head.band_r,
            env_r_fn=head.env_r,
            skull_hat=head.skull_hat,
            band_z_world=float(head.C[2]),
            veil_mould_fn=head.build_veil_mould,
        )
        if "solomedir" in args:
            measure(body, rig, tocado, head, H)
        else:
            shots(body, rig, tocado, H, head, want=want, px=px, semillas=semillas)
        return

    body, rig = pg.open_sex("f")
    head = Head(body, rig)
    cfg = variant(seed)
    name = "tocado_custodia_f" if seed == 0 else "tocado_custodia_f_v%d" % seed
    tocado, H = build(name, rig, head, cfg)

    if ("save" in args or seed == 0) and "nosave" not in args:
        os.makedirs(OUT_DIR, exist_ok=True)
        out_blend = KIT if seed == 0 else os.path.join(OUT_DIR, name + ".blend")
        bpy.ops.wm.save_as_mainfile(filepath=out_blend)
        print("GUARDADO", out_blend)

    if "medir" in args:
        measure(body, rig, tocado, head, H)

    if "variantes" in args:
        variants_sheet(body, rig, head, tocado_base=tocado, semillas_list=semillas, px=min(px, 380))
    elif "nosheet" not in args and ("fotos" in args or any(a.startswith(("fotos=", "foto=")) for a in args) or seed == 0):
        shots(body, rig, tocado, H, head, want=want, px=px, semillas=semillas)

    if "export" in args:
        src = KIT if (seed == 0 and os.path.exists(KIT)) else None
        export_seed(seed, src_blend=src)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
