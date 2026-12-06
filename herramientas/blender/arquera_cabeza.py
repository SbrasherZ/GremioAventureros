"""Head piece of the woman's Common elven archer set (`arquera_comun.py`), ONE item with four seed variants
(approved sketch: docs/galeria/personajes/bocetos/arquera_cabeza.png):

- seed 0 (`arquera_cabeza_s0_f`, vincha, base): green linen headband (`arquera_lino`) over the fringe around the head
  with a cream running stitch (`arquera_cordon`), sculpted green-patinated brass leaf on the brow (`arquera_hoja`),
  tied at the back-left with a knot and two long tails (`arquera_lino2`) hanging behind the left shoulder to the
  collarbone line; tails carry `libre` for Unity Cloth.
- seed 1 (`arquera_cabeza_s1_f`, gorro de cazadora): hunter's felt cap (`arquera_lana`), peak swept back and up,
  turned-up front brim with cream piping (`arquera_cordon`), and a long cream feather on the left side with its dark
  quill (`arquera_cuero2`) tucked into the band.
- seed 2 (`arquera_cabeza_s2_f`, capucha puesta): raised wool hood (`arquera_lana`) covering the top and back of the
  head and the neck down to the collar, leaf-point cream edge round the face opening (`arquera_cordon`), closed at the
  throat with the brass leaf clasp (`arquera_hoja`) under the chin; face and a little fringe remain visible.
- seed 3 (`arquera_cabeza_s3_f`, diadema de cazadora): 3-strand braided leather circlet (`arquera_cuero`) high on the
  head over the hair, brass leaf at the front (`arquera_hoja`), two short cream feathers and a string of 5 wooden beads
  (`arquera_madera`, coloured 2K map like cuero) at the left side.

Hair rule for Unity per variant (on the hair's bind pose):
- seed 0 (`vincha`): `none` (hair stays visible above and below the band; nothing squashed or hidden).
- seed 1 (`gorro`): `tuck under the band` (same rule as sombrero_mago.py: hair over the band plane tucks inside
  `inner_r - HAIR_CAP_MARGIN`, flaring smoothly back out below the brim).
- seed 2 (`capucha`): `hide the back and top hair` (same rule as capucha_ligera.py: back and top hair hidden/tucked
  inside the hood shell while front bangs/fringe and face-framing strands stay visible).
- seed 3 (`diadema`): `none` (circlet rides high over the hair; nothing squashed or hidden).

Run lines:
    blender --background --factory-startup --python arquera_cabeza.py
    blender --background --factory-startup --python arquera_cabeza.py -- [seed=k] [medir] [nosheet] [px=600]
    blender --background --factory-startup --python arquera_cabeza.py -- [seed=k] export
    blender --background --factory-startup --python arquera_cabeza.py -- mapas

Out: salida/Armaduras/arquera_cabeza_f.blend (or arquera_cabeza_s<k>_f.blend), close-up and variant tiles in
salida/Armaduras/_tiles_arquera_cabeza/, combined sheet in docs/galeria/personajes/arquera_comun/arquera_cabeza.png,
FBXs (`arquera_cabeza_s<k>_f.fbx`) in Juego/Assets/Resources/Armaduras/, and `arquera_madera` 2K maps in
Juego/Assets/Resources/Armaduras/texturas/.
"""
import math
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
TAU = 2.0 * math.pi

# ------------------------------------------------------------------ named constants & measures (metres / radians)

SEEDS = (0, 1, 2, 3)
VARIANTS = ("vincha", "gorro", "capucha", "diadema")
HAIR_RULES = {
    0: "none",
    1: "tuck under the band",
    2: "hide the back and top hair",
    3: "none",
}

# Material slot indices (base arquera_comun 8 slots + new WOOD slot)
LINEN, LINEN2, WOOL, RIBETE, CORD, LEA, LEA2, HOJA, WOOD = range(9)
MAT_NAMES = {
    LINEN: "arquera_lino",
    LINEN2: "arquera_lino2",
    WOOL: "arquera_lana",
    RIBETE: "arquera_ribete",
    CORD: "arquera_cordon",
    LEA: "arquera_cuero",
    LEA2: "arquera_cuero2",
    HOJA: "arquera_hoja",
    WOOD: "arquera_madera",
}

WOOD_COL = (0.58, 0.40, 0.20)             # warm medium wood sRGB for diadema beads
WOOD_REP = 6.0                            # tiles per metre for wood grain
WOOD_NOR = 1.0                            # normal strength for wood beads
WOOD_ROUGH = (0.35, 0.65)                 # roughness range for oiled wood

# Skull / head measurement constants (humano_f, 1.70 m)
SKULL = (0.0, 0.033, 1.575)               # female skull centre (x, y, z)
HEAD_MASK_MIN = 0.6                       # minimum Head vertex weight to count as skull/face
HEAD_RAY_LIM = 0.30                       # ray start radius from head axis
HEAD_BAND_N = 96                          # azimuthal samples for head band measurement
HEAD_FLOOR_NZ = 20                        # vertical samples for hair floor table
HEAD_FLOOR_Z = (-0.09, 0.11)              # height span around band plane for hair floor
HEAD_SCALP_H = (0.02, 0.04, 0.06, 0.08)   # heights above band plane checked against crown
FACE_SAMPLE_COLS = 4                      # vertical stations sampled across band height

# Seed 0: vincha (green linen headband + running stitch + brow leaf + back-left knot & 2 tails)
SIT_VINCHA = dict(drop=0.092, back=0.006, tilt=10.0)
VINCHA_EASE = 0.0040                      # inner surface clearance over skin (m)
VINCHA_THICK = 0.0028                     # cloth thickness (m)
VINCHA_W = 0.026                          # band vertical height (m)
VINCHA_ARCH = 0.0040                      # brow upward arch at front (m)
VINCHA_PILLOW = 0.0008                    # cross-sectional outer swell (m)
VINCHA_NU = 96                            # circumferential segments
VINCHA_NV = 7                             # vertical rows across band
VINCHA_KNOT_A = 2.40                      # azimuth of knot (rad, back-left +X/+Y)
VINCHA_PINCH_SPAN = 0.28                  # angular half-span where band gathers into knot (rad)
VINCHA_PINCH_SHARE = 0.32                 # width reduction at knot
VINCHA_STITCH_N = 34                      # cream running stitch dashes around band
VINCHA_STITCH_DUTY = 0.52                 # dash fraction of angular pitch
VINCHA_STITCH_R = (0.0011, 0.0009)        # half-width, half-height of stitch dash (m)
VINCHA_STITCH_SINK = 0.0002               # radial lift above outer band face (m)
VINCHA_LEAF_LEN = 0.028                   # brow leaf clasp length (m)
VINCHA_LEAF_W = 0.011                     # brow leaf clasp half-width (m)
VINCHA_KNOT_RAD = (0.015, 0.011, 0.012)   # knot semi-axes (tangent, radial, vertical) (m)
VINCHA_TAIL_SPEC = (                      # (length_z, dx_tip, dy_tip, w_root, w_mid, thick, y_bow)
    (0.228, 0.032, 0.044, 0.016, 0.023, 0.0022, 0.016),
    (0.205, 0.008, 0.026, 0.014, 0.020, 0.0022, 0.010),
)
VINCHA_TAIL_ROWS = 16                     # longitudinal rings per tail
VINCHA_TAIL_COLS = 5                      # lateral columns per tail
VINCHA_TAIL_CLEAR = 0.014                 # clearance behind neck/shoulder/capelet (m)
VINCHA_TAIL_HOOD_R = 0.125                # minimum radial clearance behind neck axis below z=1.45 (m)
VINCHA_TAIL_WEIGHT_Z = (1.535, 1.385)     # z range ramping weights Head -> Neck/UpperChest

# Seed 1: gorro de cazadora (felt cap, swept-back-up peak, turned-up front brim + piping, left feather)
SIT_GORRO = dict(drop=0.088, back=0.006, tilt=6.0)
GORRO_EASE = 0.0115                       # outer crown cloth clearance over skin at band (m)
GORRO_BAND_H = 0.036                      # head ray span above band plane (m)
GORRO_THICK = 0.0032                      # felt thickness (m)
GORRO_LINING_H = 0.068                    # inner sweatband height inside crown (m)
GORRO_LEN = 0.165                         # crown spine length (m); was 0.305, the author found it very big (2026-12-06); felt hunter caps stand ~10-24 cm
GORRO_BENDS = (                           # (spine share, width, angle deg, target azimuth rad)
    (0.66, 0.20, 34.0, 2.25),             # bends only above the skull top (crown was shortened 2026-12-06)
    (0.84, 0.18, 22.0, 2.35),
)
GORRO_FOLD = 0.0045                       # cloth bend fold depth (m)
GORRO_DRAPE = 0.0018                      # subtle crown ripple amplitude (m)
GORRO_PROFILE = (                         # (spine share, radius share)
    (0.0, 1.0), (0.15, 0.99), (0.35, 0.96), (0.50, 0.89), (0.62, 0.76),   # full over the skull: the short crown let it through
    (0.74, 0.54), (0.86, 0.30), (0.95, 0.11), (1.0, 0.024),
)
GORRO_NU = 96                             # dense crown angular columns
GORRO_NV = 96                             # dense crown spine rows
GORRO_STEP = 2                            # mesh column stride -> 48 cols
GORRO_ROWS = 28                           # mesh rows along crown
GORRO_BRIM_COLS = 64                      # turned-up brim columns
GORRO_BRIM_ROWS = 9                       # turned-up brim rows
GORRO_BRIM_H_MIN = 0.012                  # brim cuff height at back (m)
GORRO_BRIM_H_ADD = 0.025                  # extra brim height arched up at front (m)
GORRO_BRIM_OUT = 0.0110                   # mid-cuff outward bow (m)
GORRO_BRIM_FRONT_OUT = 0.0060             # extra front cuff stand-off (m)
GORRO_BRIM_TOP_IN = 0.0005                # brim top lip return toward crown (m)
GORRO_BRIM_THICK = 0.0028                 # turned-up cuff thickness (m)
GORRO_PIPE_R = 0.0024                     # cream piping tube radius on brim crest (m)
GORRO_FEATHER_A = 1.28                    # azimuth of feather on left side (rad, +X)
GORRO_FEATHER_LEN = 0.165                 # long cream feather length (m)
GORRO_FEATHER_W = 0.016                   # feather half-width (m)
GORRO_FEATHER_TILT = 14.0                 # initial shaft exit lean from vertical inside cuff pocket (deg)
GORRO_FEATHER_BACK = 0.42                 # backward azimuth bias for feather lean (rad)

# Seed 2: capucha puesta (raised wool hood + cream leaf-point edge + leaf clasp under chin)
HOOD_NET = (                              # left panel (6 x 6), m on humano_f at rest (from capucha_ligera.py)
    ((0.032, -0.050, 1.376), (0.094, -0.062, 1.454), (0.124, -0.064, 1.542), (0.106, -0.104, 1.608), (0.056, -0.132, 1.626), (0.0, -0.146, 1.618)),
    ((0.058, -0.022, 1.394), (0.126, -0.034, 1.460), (0.147, -0.036, 1.546), (0.130, -0.064, 1.646), (0.064, -0.088, 1.700), (0.0, -0.098, 1.694)),
    ((0.084,  0.022, 1.414), (0.142,  0.016, 1.464), (0.157,  0.020, 1.552), (0.140,  0.012, 1.662), (0.076,  0.004, 1.734), (0.0, -0.004, 1.750)),
    ((0.088,  0.072, 1.420), (0.134,  0.082, 1.464), (0.146,  0.092, 1.552), (0.130,  0.098, 1.660), (0.072,  0.100, 1.734), (0.0,  0.098, 1.762)),
    ((0.068,  0.112, 1.408), (0.092,  0.142, 1.464), (0.098,  0.170, 1.550), (0.088,  0.184, 1.640), (0.050,  0.190, 1.702), (0.0,  0.192, 1.738)),
    ((0.0,    0.132, 1.396), (0.0,    0.168, 1.462), (0.0,    0.204, 1.545), (0.0,    0.222, 1.606), (0.0,    0.243, 1.640), (0.0,  0.268, 1.660)),
)
HOOD_NS = 33                              # columns per half (s = rim .. back seam)
HOOD_NT = 28                              # rows along hood (t = neckline .. top seam)
HOOD_NC = 7                               # collar skirt rows below neckline down to collar
HOOD_SETTLE = 3                           # Catmull-Rom grid smoothing rounds
HOOD_SKIRT_DROP = 0.028                   # vertical skirt extension below neckline onto collar (m)
HOOD_SKIRT_FLARE = 0.012                  # radial outward flare of collar skirt (m)
HOOD_NECK_AXIS = (0.0, 0.045)             # neck vertical axis (x, y)
HOOD_NECK_MIN_R = 0.074                   # minimum inner radius around neck to clear stand collar (m)
HOOD_SKIN_CLEAR = 0.0085                  # minimum clearance over head/neck/ear skin across all keys (m)
HOOD_THICK = 0.0026                       # wool hood thickness (m)
HOOD_FOLDS = dict(neck=(9, 0.004), back=(0.007, 4.5), side=(0.008, 2.6))
HOOD_EDGE_TEETH = 15                      # leaf points around face opening (7 per side + 1 center brow)
HOOD_EDGE_SUB = 6                         # samples per tooth -> 91 rim points
HOOD_POINT_D = 0.0110                     # inward leaf-point protrusion (m)
HOOD_TRIM_W = 0.0075                      # cream border overlap width on wool hood (m)
HOOD_TRIM_LIFT = 0.0012                   # cream border proud thickness on outer/inner faces (m)
HOOD_THROAT_Z = (1.364, 1.392)            # throat closure tab z span under chin (m)
HOOD_THROAT_X = 0.038                     # throat closure tab half-width (m)
HOOD_CLASP_LEN = 0.030                    # brass leaf clasp length under chin (m)
HOOD_CLASP_W = 0.012                      # brass leaf clasp half-width (m)

# Seed 3: diadema de cazadora (3-strand braided leather circlet high over hair, brow leaf, 2 feathers, 5 beads)
SIT_DIADEMA = dict(drop=0.088, back=0.008, tilt=18.0)
DIADEMA_EASE = 0.0068                     # inner braid clearance over head skin (m)
DIADEMA_PLAITS = 22                       # integer braid cycles around closed head loop
DIADEMA_STEPS_PER_PLAIT = 7               # samples per cycle -> 154 closed ring steps
DIADEMA_STRAND_SIDES = 6                  # cross-section sides per braided leather strand
DIADEMA_STRAND_R = (0.0026, 0.0017)       # strand tube radii (across band, radial) (m)
DIADEMA_BRAID_AMP = (0.0048, 0.0019)      # weave amplitudes (across band, radial) (m)
DIADEMA_LEAF_LEN = 0.032                  # front bronze leaf length (m)
DIADEMA_LEAF_W = 0.012                    # front bronze leaf half-width (m)
DIADEMA_FEATHERS = (                      # (azimuth rad, len m, half_w m, tilt deg, back bias rad)
    (1.06, 0.095, 0.0125, 36.0, 0.25),
    (1.22, 0.082, 0.0110, 58.0, 0.42),
)
DIADEMA_BEADS_A = 1.14                    # azimuth of wooden bead string on left temple (rad, in front of ear)
DIADEMA_BEADS_N = 5                       # 5 wooden beads
DIADEMA_BEAD_R = 0.0046                   # wooden bead radius (m)
DIADEMA_BEAD_STEP = 0.0104                # center-to-center spacing down string (m)
DIADEMA_BEAD_OUT = 0.0022                 # slight outward splay per bead (m)
DIADEMA_BEAD_CLEAR = 0.0040               # minimum cheek/hair clearance outside head skin (m)
DIADEMA_CORD_R = 0.0013                   # bead string cord radius (m)

# Hair tucking constants (Blender sheet & QA checks)
HAIR_CAP = dict(margin=0.0055, flare=1.1, press=0.009, near=(0.030, 0.060), root=0.004,
                far=0.030, bun=dict(locks=8, out=0.015, top=0.080, span=0.8, root=0.012), drop=0.11, smooth=8)
HAIR_HOOD = dict(margin=0.0085, side=2.35, low=1.440, enter=(1.520, 1.462), fold=1.402, front=0.010, rim=0.011, smooth=6)
HAIR_BAND_MARGIN = 0.0016                 # hair tucked inside inner face of vincha / diadema (m)
HAIR_BAND_SMOOTH = 6                      # edge smoothing rounds for band tuck

# Paths & framing
TILES_REL = os.path.join("salida", "Armaduras", "_tiles_arquera_cabeza")
GALLERY_REL = os.path.join("docs", "galeria", "personajes", "arquera_comun")
SHEET_NAME = "arquera_cabeza.png"
FULL_PIVOT = 0.56                         # fraction of H (1.70 m) for full outfit sheet tiles
FULL_ORTHO = 1.22                         # fraction of H for full outfit sheet tiles
FACE_PIVOT = 0.91                         # fraction of H for face close-up tiles
FACE_ORTHO = 0.28                         # fraction of H for face close-up tiles
FACE_ORTHO_BACK = 0.30                    # fraction of H for back close-up tile
SHEET_PX = 600                            # default render tile resolution (px)
SHARP_ANGLE_DEG = 42.0                    # sharp edge split angle (deg)
GAP_MAX_MM = 15.0                         # sanity threshold for floating gap warning (mm)

# ------------------------------------------------------------------ numpy-only self-check when run without Blender

if __name__ == "__main__" and "bpy" not in sys.modules:
    try:
        import bpy  # noqa: F401
    except ImportError:
        import numpy as np
        assert len(VARIANTS) == len(SEEDS) == 4
        for sd in SEEDS:
            assert sd in HAIR_RULES
        print("arquera_cabeza.py: constantes y reglas OK (%d variantes)" % len(SEEDS))
        sys.exit(0)

# ------------------------------------------------------------------ Blender & kit imports

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import adornos  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_tela as at  # noqa: E402
import arquera_comun as ac  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402
import vestido_maga as vm  # noqa: E402

TILES = os.path.join(HERE, TILES_REL)
SHEET_OUT = os.path.join(ac.SHEET_DIR, SHEET_NAME)


# ------------------------------------------------------------------ math & surface helpers

def ss(a, b, x):
    """Smoothstep from a to b (supports both increasing and decreasing bounds)."""
    d = b - a
    if abs(d) < 1e-9:
        return np.zeros_like(np.asarray(x, float))
    t = np.clip((np.asarray(x, float) - a) / d, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def rot_axis(axis, rad):
    """3x3 Rodrigues rotation matrix about unit `axis` by `rad` radians."""
    x, y, z = axis
    c, s = math.cos(rad), math.sin(rad)
    K = np.array([[0.0, -z, y], [z, 0.0, -x], [-y, x, 0.0]])
    return np.eye(3) * c + s * K + (1.0 - c) * np.outer(axis, axis)


def radial(a):
    """Hat frame radial unit vector: x left, y back, z up; azimuth 0 = front (-y)."""
    a = np.asarray(a, float)
    return np.stack([np.sin(a), -np.cos(a), np.zeros_like(a)], -1)


def ang_diff(a, b):
    """Signed angular difference in [-pi, pi]."""
    return (np.asarray(a, float) - b + math.pi) % TAU - math.pi


def arc_len(P):
    """Cumulative arc length along polyline P (N x 3)."""
    P = np.asarray(P, float)
    return np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])


def resample_path(P, n_pts, closed=False):
    """Uniformly resample polyline P (or closed loop when closed=True) to n_pts points."""
    P = np.asarray(P, float)
    Q = np.vstack([P, P[:1]]) if closed else P
    c = arc_len(Q)
    q = np.linspace(0.0, c[-1], n_pts, endpoint=not closed)
    return np.stack([np.interp(q, c, Q[:, k]) for k in range(3)], 1)


def catmull(Q, t, g0=None, g1=None):
    """Catmull-Rom spline through rows of Q (k x ...) at parameter t in [0, 1]."""
    Q = np.asarray(Q, float)
    k = len(Q)
    g0 = 2.0 * Q[0] - Q[1] if g0 is None else g0
    g1 = 2.0 * Q[-1] - Q[-2] if g1 is None else g1
    P = np.concatenate([g0[None], Q, g1[None]])
    u = np.clip(np.asarray(t, float), 0.0, 1.0) * (k - 1)
    i = np.minimum(u.astype(int), k - 2)
    f = (u - i).reshape((-1,) + (1,) * (Q.ndim - 1))
    a, b, c, d = P[i], P[i + 1], P[i + 2], P[i + 3]
    return 0.5 * (2.0 * b + (c - a) * f + (2.0 * a - 5.0 * b + 4.0 * c - d) * f ** 2
                  + (3.0 * b - a - 3.0 * c + d) * f ** 3)


def unit(v):
    v = np.asarray(v, float)
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, 1e-9)


def frame_at(n, up=(0.0, 0.0, 1.0)):
    """Orthonormal basis (right, up, out=n) at surface normal n."""
    z = unit(np.asarray(n, float))
    ref = np.asarray(up, float)
    if abs(float(z @ ref)) > 0.94:
        ref = np.array((0.0, -1.0, 0.0))
    x = unit(np.cross(ref, z))
    return np.stack([x, np.cross(z, x), z], 1)


# ------------------------------------------------------------------ materials (base forest palette + wood)

def mats():
    """Return the 9 PBR 2K materials: the 8 base arquera_comun materials (palette 0, never varied by seed) + WOOD."""
    ac._MAT_CFG[0] = dict(pal=0)
    base = ac.mats()
    L = dict(adornos.LEATHER, **cl.GRAIN)
    wood_cfg = dict(L, col=WOOD_COL, rep=WOOD_REP, nor=WOOD_NOR, rough=WOOD_ROUGH)
    wood = bpy.data.materials.get(MAT_NAMES[WOOD]) or pp.pbr_mat(MAT_NAMES[WOOD], wood_cfg)
    return base + [wood]


def _plain_mat_name(name):
    """Map a runtime material name back to its plain FBX material name."""
    base = name.split(".", 1)[0]
    for prefix in sorted(MAT_NAMES.values(), key=len, reverse=True):
        if base == prefix or base.startswith(prefix + "_"):
            return prefix
    raise AssertionError("Material desconocido en export: %s" % name)


# ------------------------------------------------------------------ head measurement (all face/head keys at 1)

class Head:
    """Measures the female head across Basis and every face/head/neck shape key."""

    def __init__(self, body, rig):
        pg.reset_pose(rig)
        cl.set_keys([body], {})
        me = body.data
        kb = me.shape_keys.key_blocks
        B = np.array([v.co for v in kb[0].data])
        gi = {g.name: g.index for g in body.vertex_groups}

        def weight_sum(names):
            ids = [gi[n] for n in names if n in gi]
            return np.array([sum(x.weight for x in v.groups if x.group in ids) for v in me.vertices])

        w_head = weight_sum(("Head",))
        w_upper = weight_sum(("Head", "Neck", "UpperChest", "LeftShoulder", "RightShoulder"))
        me.calc_loop_triangles()
        T_head = [tuple(t.vertices) for t in me.loop_triangles if min(w_head[list(t.vertices)]) > HEAD_MASK_MIN]
        T_body = [tuple(t.vertices) for t in me.loop_triangles if min(w_upper[list(t.vertices)]) > 0.25]

        key_names = [k for k in list(pv.KEYS_FACE) + ["Madura_Cara", "Weight_Heavy", "Muscle_High", "Shoulders_Wide"] if k in kb]
        shapes = [B] + [np.array([v.co for v in kb[k].data]) for k in key_names]
        self.trees = [BVHTree.FromPolygons([tuple(p) for p in S], T_head) for S in shapes]
        self.body_trees = [BVHTree.FromPolygons([tuple(p) for p in S], T_body) for S in shapes]

        idx = np.unique(np.array(T_head))
        self.top = float(B[idx, 2].max())
        hi = B[idx, 2] > self.top - 0.10
        self.y0 = float((B[idx[hi], 1].min() + B[idx[hi], 1].max()) * 0.5)
        self.B = B
        self.T_head = T_head
        self.groups = [g.name for g in body.vertex_groups]
        self.head_v = idx
        self.ear_v = idx[(np.abs(B[idx, 0]) > 0.088) & (B[idx, 2] < SKULL[2] + 0.01)]
        print("cabeza %s: alto %.3f, y0 %.3f, claves medidas %d" % (body.name, self.top, self.y0, len(shapes) - 1))

    def frame(self, sit):
        """Return (origin C, 3x3 basis X) for a SIT spec dict(drop, back, tilt)."""
        g = math.radians(sit["tilt"])
        up = np.array([0.0, math.sin(g), math.cos(g)])
        bk = np.array([0.0, math.cos(g), -math.sin(g)])
        X = np.stack([[1.0, 0.0, 0.0], bk, up], 1)
        C = np.array([0.0, self.y0 + sit["back"], self.top - sit["drop"]])
        return C, X

    def ray(self, C, X, a, h, n_trees=None):
        """Outermost head radius at azimuth `a`, height `h` in frame (C, X) across `n_trees`."""
        d = X @ radial(a)
        o = C + X @ np.array([0.0, 0.0, h]) + d * HEAD_RAY_LIM
        best = 0.0
        for t in self.trees[:n_trees]:
            hit = t.ray_cast(Vector(o), Vector(-d), HEAD_RAY_LIM)
            if hit[0] is not None:
                best = max(best, HEAD_RAY_LIM - hit[3])
        return best

    def measure_band(self, sit, h_span, ease):
        """Symmetric low-pass-smoothed radial table R(a) >= raw max over all face/head keys + ease."""
        C, X = self.frame(sit)
        a = np.linspace(-math.pi, math.pi, HEAD_BAND_N, endpoint=False)
        hs = np.linspace(h_span[0], h_span[1], FACE_SAMPLE_COLS)
        r = np.array([max(self.ray(C, X, x, h) for h in hs) for x in a])
        r = np.maximum(r, np.roll(r[::-1], 1))
        f = np.fft.rfft(r)
        f[6:] = 0
        low = np.fft.irfft(f, len(r))
        low = low + max(0.0, float((r - low).max())) + ease
        tab = (np.append(a, math.pi), np.append(low, low[0]))

        hz = np.linspace(HEAD_FLOOR_Z[0], HEAD_FLOOR_Z[1], HEAD_FLOOR_NZ)
        floor_grid = np.array([[self.ray(C, X, x, h, n_trees=1) for h in hz] for x in a])
        scalp = {h: np.array([self.ray(C, X, x, h) for x in a[::4]]) for h in HEAD_SCALP_H}
        return HeadFrame(C, X, tab, a, hz, floor_grid, scalp)


class HeadFrame:
    """Measured band radius R(a), hair floor(a, h) and transforms for one SIT frame."""

    def __init__(self, C, X, tab, ha, hz, floor_grid, scalp):
        self.C, self.X = C, X
        self.tab = tab
        self.ha, self.hz, self.hair_floor = ha, hz, floor_grid
        self.scalp = scalp

    def R(self, a):
        return np.interp((np.asarray(a, float) + math.pi) % TAU - math.pi, *self.tab)

    def floor(self, a, h):
        x = ((np.asarray(a, float) + math.pi) % TAU) / TAU * len(self.ha)
        y = np.clip((np.asarray(h, float) - self.hz[0]) / (self.hz[1] - self.hz[0]), 0.0, len(self.hz) - 1.001)
        i = x.astype(int) % len(self.ha)
        j = y.astype(int)
        u, v = x - np.floor(x), y - j
        k = (i + 1) % len(self.ha)
        G = self.hair_floor
        return ((1.0 - u) * (1.0 - v) * G[i, j] + u * (1.0 - v) * G[k, j]
                + (1.0 - u) * v * G[i, j + 1] + u * v * G[k, j + 1])

    def to_world(self, P):
        return self.C + np.asarray(P, float) @ self.X.T

    def to_hat(self, P):
        return (np.asarray(P, float) - self.C) @ self.X


# ------------------------------------------------------------------ mesh accumulator (metric UVs, weights, libre)

class MeshBuilder:
    """Accumulates grids, tubes and solids with per-loop metric UVs, vertex weights and optional `libre`."""

    def __init__(self, groups):
        self.groups = list(groups)
        self.gh = self.groups.index("Head")
        self.V = []
        self.F = []
        self.M = []
        self.S = []
        self.UV = []     # per-face tuple of (u, v) pairs matching face corner count
        self.W = []
        self.L = []
        self.n = 0

    def _default_weights(self, nv, w_row=None):
        if w_row is None:
            W = np.zeros((nv, len(self.groups)), float)
            W[:, self.gh] = 1.0
            return W
        W = np.asarray(w_row, float)
        if W.ndim == 1:
            return np.tile(W[None, :], (nv, 1))
        assert len(W) == nv, (len(W), nv)
        return W

    def add(self, V, F, mat_list, smooth=True, uv_loops=None, W=None, libre=None):
        """Append vertices V (N x 3), faces F, per-face materials, smooth flags and per-loop UVs."""
        V = np.asarray(V, float).reshape(-1, 3)
        nv = len(V)
        if not nv or not len(F):
            return
        if isinstance(mat_list, int):
            mats_f = [mat_list] * len(F)
        else:
            mats_f = list(mat_list)
        if isinstance(smooth, bool):
            smooths = [smooth] * len(F)
        else:
            smooths = list(smooth)
        if uv_loops is None:
            uv_loops = []
            for q in F:
                pts = V[list(q)]
                nrm = np.cross(pts[1] - pts[0], pts[2] - pts[0])
                ax = int(np.argmax(np.abs(nrm)))
                keep = [k for k in range(3) if k != ax]
                uv_loops.append(tuple((float(pts[k, keep[0]]), float(pts[k, keep[1]])) for k in range(len(q))))
        b = self.n
        self.V.append(V)
        self.W.append(self._default_weights(nv, W))
        self.L.append(np.zeros(nv, float) if libre is None else np.asarray(libre, float).reshape(nv))
        for q, m, s, uv in zip(F, mats_f, smooths, uv_loops):
            self.F.append(tuple(b + int(i) for i in q))
            self.M.append(int(m))
            self.S.append(bool(s))
            self.UV.append(tuple((float(u), float(v)) for u, v in uv))
        self.n += nv

    def add_shell(self, G, N, thick, mat_out, mat_in=None, mat_rim=None, closed=False,
                  cap_lo=True, cap_hi=True, cap_sides=True, W=None, libre=None,
                  skip_inner=None, u_vals=None, v_vals=None):
        """Solidify grid G (nu, nv, 3) inward along N (nu, nv, 3) with outward-checked faces and metric UVs."""
        G = np.asarray(G, float)
        N = unit(np.asarray(N, float))
        nu, nv = G.shape[:2]
        mat_in = mat_out if mat_in is None else mat_in
        mat_rim = mat_out if mat_rim is None else mat_rim

        if u_vals is None:
            mid_j = nv // 2
            row = np.vstack([G[:, mid_j], G[:1, mid_j]]) if closed else G[:, mid_j]
            u_vals = arc_len(row)
        if v_vals is None:
            v_vals = arc_len(G[nu // 2])

        G_in = G - N * thick
        V = np.vstack([G.reshape(-1, 3), G_in.reshape(-1, 3)])
        off = nu * nv
        idx = lambda i, j: (i % nu) * nv + j  # noqa: E731

        # Determine outer winding from the grid's actual surface normal vs N
        e1 = G[1:, :-1] - G[:-1, :-1]
        e2 = G[:-1, 1:] - G[:-1, :-1]
        flip = float((np.cross(e1, e2) * N[:-1, :-1]).sum()) < 0.0

        F, mats_f, uvs = [], [], []
        cols = nu if closed else nu - 1
        for i in range(cols):
            u0, u1 = float(u_vals[i]), float(u_vals[i + 1])
            for j in range(nv - 1):
                v0, v1 = float(v_vals[j]), float(v_vals[j + 1])
                a, b, c, d = idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)
                q_out = (d, c, b, a) if flip else (a, b, c, d)
                uv_out = ((u0, v1), (u1, v1), (u1, v0), (u0, v0)) if flip else ((u0, v0), (u1, v0), (u1, v1), (u0, v1))
                F.append(q_out)
                mats_f.append(mat_out)
                uvs.append(uv_out)
                if skip_inner is None or not skip_inner(i, j):
                    q_in = (off + a, off + b, off + c, off + d) if flip else (off + d, off + c, off + b, off + a)
                    uv_in = ((u0, v0), (u1, v0), (u1, v1), (u0, v1)) if flip else ((u0, v1), (u1, v1), (u1, v0), (u0, v0))
                    F.append(q_in)
                    mats_f.append(mat_in)
                    uvs.append(uv_in)

        def add_wall(q, out_dir, uv_q):
            n_q = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
            if float(n_q @ out_dir) < 0.0:
                q, uv_q = q[::-1], uv_q[::-1]
            F.append(q)
            mats_f.append(mat_rim)
            uvs.append(uv_q)

        if cap_lo:
            for i in range(cols):
                u0, u1 = float(u_vals[i]), float(u_vals[i + 1])
                a, b = idx(i, 0), idx(i + 1, 0)
                out_dir = G[i % nu, 0] - G[i % nu, 1]
                add_wall((a, b, off + b, off + a), out_dir, ((u0, 0.0), (u1, 0.0), (u1, thick), (u0, thick)))
        if cap_hi:
            for i in range(cols):
                u0, u1 = float(u_vals[i]), float(u_vals[i + 1])
                a, b = idx(i, nv - 1), idx(i + 1, nv - 1)
                out_dir = G[i % nu, nv - 1] - G[i % nu, nv - 2]
                add_wall((a, b, off + b, off + a), out_dir, ((u0, 0.0), (u1, 0.0), (u1, thick), (u0, thick)))
        if cap_sides and not closed:
            for i, out_i in ((0, G[0, nv // 2] - G[1, nv // 2]), (nu - 1, G[-1, nv // 2] - G[-2, nv // 2])):
                for j in range(nv - 1):
                    v0, v1 = float(v_vals[j]), float(v_vals[j + 1])
                    a, b = idx(i, j), idx(i, j + 1)
                    add_wall((a, b, off + b, off + a), out_i, ((v0, 0.0), (v1, 0.0), (v1, thick), (v0, thick)))

        W2 = None if W is None else np.vstack([W.reshape(-1, len(self.groups)), W.reshape(-1, len(self.groups))])
        L2 = None if libre is None else np.concatenate([np.asarray(libre, float).ravel(), np.asarray(libre, float).ravel()])
        self.add(V, F, mats_f, smooth=True, uv_loops=uvs, W=W2, libre=L2)

    def add_tube(self, path, r_w, r_r=None, sides=6, mat=CORD, closed=False, cap=True,
                 ref_n=None, smooth=True, W=None, libre=None):
        """Swept elliptical tube along `path` (N x 3) with outward normals and metric UVs."""
        P = np.asarray(path, float)
        n = len(P)
        r_r = r_w if r_r is None else r_r
        T = (np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else np.gradient(P, axis=0)
        T = unit(T)
        if ref_n is None:
            up = np.array((0.31, 0.20, 0.93))
            if abs(float(T[0] @ up)) > 0.9:
                up = np.array((1.0, 0.0, 0.0))
            a_vec = unit(np.cross(T[0], up))
        else:
            a_vec = unit(np.asarray(ref_n[0], float) - T[0] * float(ref_n[0] @ T[0]))

        rings = np.zeros((n, sides, 3), float)
        for i in range(n):
            if ref_n is not None:
                a_vec = unit(np.asarray(ref_n[i], float) - T[i] * float(ref_n[i] @ T[i]))
            else:
                a_vec = unit(a_vec - T[i] * float(a_vec @ T[i]))
            b_vec = np.cross(T[i], a_vec)
            rw_i = r_w[i] if np.ndim(r_w) else r_w
            rr_i = r_r[i] if np.ndim(r_r) else r_r
            for k in range(sides):
                ang = TAU * k / sides
                rings[i, k] = P[i] + a_vec * (rr_i * math.cos(ang)) + b_vec * (rw_i * math.sin(ang))

        u_vals = arc_len(np.vstack([P, P[:1]]) if closed else P)
        circ = TAU * 0.5 * (np.mean(r_w) + np.mean(r_r))
        v_vals = np.linspace(0.0, circ, sides + 1)

        V = rings.reshape(-1, 3)
        F, uvs = [], []
        spans = n if closed else n - 1
        for i in range(spans):
            i2 = (i + 1) % n
            u0, u1 = float(u_vals[i]), float(u_vals[i + 1])
            for k in range(sides):
                k2 = (k + 1) % sides
                q = (i * sides + k, i2 * sides + k, i2 * sides + k2, i * sides + k2)
                uv_q = ((u0, float(v_vals[k])), (u1, float(v_vals[k])),
                        (u1, float(v_vals[k2])), (u0, float(v_vals[k2])))
                n_q = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
                out_q = V[list(q)].mean(0) - 0.5 * (P[i] + P[i2])
                if float(n_q @ out_q) < 0.0:
                    q, uv_q = q[::-1], uv_q[::-1]
                F.append(q)
                uvs.append(uv_q)
        if cap and not closed:
            for idx_end, t_dir in ((0, -T[0]), (n - 1, T[-1])):
                q = tuple(idx_end * sides + k for k in range(sides))
                n_q = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
                if float(n_q @ t_dir) < 0.0:
                    q = q[::-1]
                F.append(q)
                uvs.append(tuple((0.0, float(v_vals[k])) for k in range(sides)))

        W2 = None if W is None else np.repeat(np.asarray(W, float), sides, axis=0)
        L2 = None if libre is None else np.repeat(np.asarray(libre, float), sides, axis=0)
        self.add(V, F, mat, smooth=smooth, uv_loops=uvs, W=W2, libre=L2)

    def to_object(self, name, rig, mats_list, add_libre=False):
        """Build Blender Mesh & Object, attach to rig, mark sharp edges and drop unused materials."""
        V = np.vstack(self.V)
        W = np.vstack(self.W)
        L = np.concatenate(self.L)
        assert np.isfinite(V).all() and np.isfinite(W).all() and np.isfinite(L).all(), name

        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(p) for p in V], [], self.F)
        for m in mats_list:
            me.materials.append(m)
        me.polygons.foreach_set("material_index", self.M)
        me.polygons.foreach_set("use_smooth", self.S)

        uvl = me.uv_layers.new(name="UVMap").data
        for p, uv in zip(me.polygons, self.UV):
            for li, pair in zip(p.loop_indices, uv):
                uvl[li].uv = pair

        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)

        for g in self.groups:
            ob.vertex_groups.new(name=g)
        for i, w_row in enumerate(W):
            top = np.argsort(w_row)[::-1][:4]
            top = top[w_row[top] > 1e-3]
            assert len(top), (name, i)
            s_w = float(w_row[top].sum())
            for gi in top:
                ob.vertex_groups[int(gi)].add([i], float(w_row[gi] / s_w), "REPLACE")
        used = {x.group for v in me.vertices for x in v.groups}
        for vg in [g for g in ob.vertex_groups if g.index not in used][::-1]:
            ob.vertex_groups.remove(vg)

        if add_libre:
            ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
            cols = np.column_stack([L, L, L, np.ones_like(L)]).ravel()
            ca.data.foreach_set("color", cols)

        ob.parent = rig
        ob.modifiers.new("Armature", "ARMATURE").object = rig
        ac.drop_unused_materials(ob)
        me.set_sharp_from_angle(angle=math.radians(SHARP_ANGLE_DEG))
        me.update()
        return ob


# ------------------------------------------------------------------ shared ornament parts

def add_leaf(M, p_world, n_out, up_dir, r_bend, length, half_w, lift=0.0):
    """Place a curved green-patinated brass leaf clasp (`HOJA`) flush on surface normal `n_out`."""
    lf_v, lf_f = ac.leaf_clasp_solid(HOJA, length=length, half_w=half_w, base_z=0.0)
    B = frame_at(n_out, up=up_dir)
    V = lf_v.copy()
    V[:, 2] = V[:, 2] - (V[:, 0] ** 2) / (2.0 * max(r_bend, 0.05))
    V_w = V @ B.T + (np.asarray(p_world) + unit(n_out) * lift)
    F_only = [q for q, _ in lf_f]
    M.add(V_w, F_only, HOJA, smooth=False)


def add_feather(M, p_root, d_axis, d_normal, length, half_w, curve=0.018, notch_u=0.72):
    """Build a sculpted 3D cream feather (`CORD` vane, `LEA2` dark quill) from p_root along d_axis."""
    nu, nv = 20, 7
    us = np.linspace(0.0, 1.0, nu)
    ss_w = np.linspace(-1.0, 1.0, nv)
    ax = unit(d_axis)
    n0 = unit(d_normal - ax * float(d_normal @ ax))
    sd0 = np.cross(ax, n0)

    spine = np.array([
        p_root + ax * (length * u) + n0 * (curve * u * u) + sd0 * (0.06 * length * math.sin(math.pi * u))
        for u in us
    ])
    T = unit(np.gradient(spine, axis=0))
    N = np.zeros_like(T)
    S = np.zeros_like(T)
    for i in range(nu):
        ni = unit(n0 - T[i] * float(n0 @ T[i]))
        N[i] = ni
        S[i] = np.cross(T[i], ni)

    G_top = np.zeros((nu, nv, 3), float)
    G_bot = np.zeros((nu, nv, 3), float)
    for i, u in enumerate(us):
        if u < 0.14:
            w_u = 0.0005
        else:
            uu = (u - 0.14) / 0.86
            w_u = half_w * (math.sin(math.pi * (0.10 + 0.90 * uu)) ** 0.72)
        notch = 1.0 - 0.36 * math.exp(-((u - notch_u) / 0.038) ** 2)
        t_mid = 0.0011 * (1.0 - 0.6 * u)
        for j, s_val in enumerate(ss_w):
            w_side = w_u * (notch if s_val > 0.0 else 1.0)
            thick_profile = t_mid * (1.0 - 0.85 * s_val * s_val)
            base_pt = spine[i] + S[i] * (w_side * s_val)
            G_top[i, j] = base_pt + N[i] * thick_profile
            G_bot[i, j] = base_pt - N[i] * (thick_profile * 0.55)

    # Assemble closed bi-convex feather blade mesh
    V = np.vstack([G_top.reshape(-1, 3), G_bot.reshape(-1, 3)])
    off = nu * nv
    idx = lambda i, j: i * nv + j  # noqa: E731
    e1 = G_top[1:, :-1] - G_top[:-1, :-1]
    e2 = G_top[:-1, 1:] - G_top[:-1, :-1]
    flip = float((np.cross(e1, e2) * N[:-1, None, :]).sum()) < 0.0
    F, uvs = [], []
    u_len = arc_len(spine)
    for i in range(nu - 1):
        u0, u1 = float(u_len[i]), float(u_len[i + 1])
        for j in range(nv - 1):
            v0, v1 = float((ss_w[j] + 1.0) * half_w), float((ss_w[j + 1] + 1.0) * half_w)
            a, b, c, d = idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)
            q_top = (d, c, b, a) if flip else (a, b, c, d)
            q_bot = (off + a, off + b, off + c, off + d) if flip else (off + d, off + c, off + b, off + a)
            uv_t = ((u0, v1), (u1, v1), (u1, v0), (u0, v0)) if flip else ((u0, v0), (u1, v0), (u1, v1), (u0, v1))
            uv_b = ((u0, v0), (u1, v0), (u1, v1), (u0, v1)) if flip else ((u0, v1), (u1, v1), (u1, v0), (u0, v0))
            F.append(q_top)
            uvs.append(uv_t)
            F.append(q_bot)
            uvs.append(uv_b)

    def add_feather_rim(q, out_dir, uv_q):
        n_q = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
        if float(n_q @ out_dir) < 0.0:
            q, uv_q = q[::-1], uv_q[::-1]
        F.append(q)
        uvs.append(uv_q)

    for i in range(nu - 1):
        u0, u1 = float(u_len[i]), float(u_len[i + 1])
        for j_edge, s_dir in ((0, -S[i]), (nv - 1, S[i])):
            a, b = idx(i, j_edge), idx(i + 1, j_edge)
            add_feather_rim((a, b, off + b, off + a), s_dir, ((u0, 0.0), (u1, 0.0), (u1, 0.002), (u0, 0.002)))
    for i_end, t_dir in ((0, -T[0]), (nu - 1, T[-1])):
        for j in range(nv - 1):
            v0, v1 = float((ss_w[j] + 1.0) * half_w), float((ss_w[j + 1] + 1.0) * half_w)
            a, b = idx(i_end, j), idx(i_end, j + 1)
            add_feather_rim((a, b, off + b, off + a), t_dir, ((0.0, v0), (0.0, v1), (0.002, v1), (0.002, v0)))

    M.add(V, F, CORD, smooth=True, uv_loops=uvs)

    # Central dark leather quill shaft tucked at root
    q_end = int(round(0.92 * (nu - 1)))
    q_r = np.linspace(0.0015, 0.0004, q_end + 1)
    M.add_tube(spine[:q_end + 1], q_r, q_r, sides=6, mat=LEA2, closed=False, cap=True, ref_n=N[:q_end + 1])


# ------------------------------------------------------------------ Seed 0: vincha (base)

def _clear_body_point(trees, p, clear, min_r_neck=0.0):
    """Push world point `p` outward from neck/upper-back skin if closer than `clear`."""
    p = np.asarray(p, float).copy()
    for _ in range(3):
        for tr in trees:
            loc, n, _, _ = tr.find_nearest(Vector(p), 0.10)
            if loc is None:
                continue
            d = float((Vector(p) - loc).dot(n))
            if d < clear:
                out = np.array(n)
                if out[1] < 0.1:
                    out = unit(np.array((out[0], max(out[1], 0.35), out[2])))
                p = np.array(loc) + out * clear
    if min_r_neck > 0.0 and p[2] < 1.50:
        r_min = min_r_neck * float(ss(1.50, 1.43, p[2]))
        ax = np.array(HOOD_NECK_AXIS)
        d2 = p[:2] - ax
        r2 = float(np.linalg.norm(d2))
        if 1e-6 < r2 < r_min:
            p[:2] = ax + d2 / r2 * r_min
    return p


def build_vincha(head, rig):
    """Seed 0: green linen headband over fringe, cream running stitch, brow leaf, back-left knot & 2 tails."""
    hf = head.measure_band(SIT_VINCHA, (-VINCHA_W * 0.5, VINCHA_W * 0.5), VINCHA_EASE)
    M = MeshBuilder(head.groups)

    a = np.linspace(math.pi, -math.pi, VINCHA_NU, endpoint=False)
    v = np.linspace(0.0, 1.0, VINCHA_NV)
    G = np.zeros((VINCHA_NU, VINCHA_NV, 3), float)
    N = np.zeros((VINCHA_NU, VINCHA_NV, 3), float)
    R_band = hf.R(a) + VINCHA_THICK
    for i, ai in enumerate(a):
        h_mid = VINCHA_ARCH * math.cos(ai)
        pinch = 1.0 - VINCHA_PINCH_SHARE * math.exp(-(ang_diff(ai, VINCHA_KNOT_A) / VINCHA_PINCH_SPAN) ** 2)
        hw = 0.5 * VINCHA_W * pinch
        rd = radial(ai)
        for j, vj in enumerate(v):
            h = h_mid + (2.0 * vj - 1.0) * hw
            swell = VINCHA_PILLOW * (math.sin(math.pi * vj) ** 0.55)
            r = R_band[i] + swell
            G[i, j] = hf.to_world(rd * r + np.array([0.0, 0.0, h]))
            N[i, j] = hf.X @ rd

    M.add_shell(G, N, VINCHA_THICK, LINEN, mat_in=LINEN, mat_rim=LINEN, closed=True)

    # Cream running stitch dashes along the band centerline (skipping right under the knot)
    step_a = TAU / VINCHA_STITCH_N
    for k in range(VINCHA_STITCH_N):
        ac_k = -math.pi + (k + 0.5) * step_a
        if abs(float(ang_diff(ac_k, VINCHA_KNOT_A))) < 0.17:
            continue
        aa = np.linspace(ac_k - 0.5 * VINCHA_STITCH_DUTY * step_a,
                         ac_k + 0.5 * VINCHA_STITCH_DUTY * step_a, 5)
        pts = np.zeros((5, 3), float)
        refs = np.zeros((5, 3), float)
        for j, aj in enumerate(aa):
            rd = radial(aj)
            r = float(hf.R(aj)) + VINCHA_THICK + VINCHA_PILLOW + VINCHA_STITCH_SINK
            h = VINCHA_ARCH * math.cos(aj)
            pts[j] = hf.to_world(rd * r + np.array([0.0, 0.0, h]))
            refs[j] = hf.X @ rd
        M.add_tube(pts, VINCHA_STITCH_R[0], VINCHA_STITCH_R[1], sides=4, mat=CORD,
                   closed=False, cap=True, ref_n=refs, smooth=False)

    # Sculpted green-patinated brass leaf on the brow
    r0 = float(hf.R(0.0)) + VINCHA_THICK + VINCHA_PILLOW
    p_leaf = hf.to_world(radial(0.0) * r0 + np.array([0.0, 0.0, VINCHA_ARCH]))
    add_leaf(M, p_leaf, hf.X @ radial(0.0), hf.X[:, 2], r0, VINCHA_LEAF_LEN, VINCHA_LEAF_W, lift=0.0002)

    # Back-left fabric knot (`LINEN2`)
    rk = float(hf.R(VINCHA_KNOT_A)) + VINCHA_THICK
    hk = VINCHA_ARCH * math.cos(VINCHA_KNOT_A)
    rd_k = radial(VINCHA_KNOT_A)
    pk = hf.to_world(rd_k * (rk + 0.003) + np.array([0.0, 0.0, hk]))
    n_k = hf.X @ rd_k
    Bk = frame_at(n_k, up=hf.X[:, 2])
    bm_k = bmesh.new()
    bmesh.ops.create_icosphere(bm_k, subdivisions=2, radius=1.0)
    Vk_loc = np.array([v.co for v in bm_k.verts]) * np.array(VINCHA_KNOT_RAD)
    Fk = [tuple(v.index for v in f.verts) for f in bm_k.faces]
    bm_k.free()
    M.add(Vk_loc @ Bk.T + pk, Fk, LINEN2, smooth=True)

    # Two long tails (`LINEN2`) hanging behind the left shoulder down to the collarbone line
    gn_map = {n: i for i, n in enumerate(M.groups)}
    i_head = gn_map["Head"]
    i_neck = gn_map.get("Neck", i_head)
    i_chest = gn_map.get("UpperChest", i_neck)

    for t_idx, (ln_z, dx_tip, dy_tip, w_root, w_mid, th_t, y_bow) in enumerate(VINCHA_TAIL_SPEC):
        us = np.linspace(0.0, 1.0, VINCHA_TAIL_ROWS)
        vs = np.linspace(-0.5, 0.5, VINCHA_TAIL_COLS)
        side_off = (-0.006 if t_idx == 0 else 0.006)
        p_start = pk + Bk[:, 0] * side_off + np.array((0.0, 0.004, -0.006))
        C_tail = np.zeros((VINCHA_TAIL_ROWS, 3), float)
        for iu, u in enumerate(us):
            pt = np.array([
                p_start[0] + dx_tip * (u ** 0.85),
                p_start[1] + dy_tip * (u ** 0.70) + y_bow * math.sin(math.pi * u) + (0.004 if t_idx == 0 else 0.0),
                p_start[2] - ln_z * u,
            ])
            C_tail[iu] = _clear_body_point(head.body_trees, pt, VINCHA_TAIL_CLEAR + 0.004 * t_idx, VINCHA_TAIL_HOOD_R)
        for _ in range(4):
            C_tail[1:-1] = 0.25 * C_tail[:-2] + 0.5 * C_tail[1:-1] + 0.25 * C_tail[2:]

        T_t = unit(np.gradient(C_tail, axis=0))
        G_t = np.zeros((VINCHA_TAIL_ROWS, VINCHA_TAIL_COLS, 3), float)
        N_t = np.zeros((VINCHA_TAIL_ROWS, VINCHA_TAIL_COLS, 3), float)
        W_t = np.zeros((VINCHA_TAIL_ROWS, VINCHA_TAIL_COLS, len(M.groups)), float)
        L_t = np.zeros((VINCHA_TAIL_ROWS, VINCHA_TAIL_COLS), float)
        out_ref = unit(np.array((0.45, 0.88, 0.12)))
        for iu, u in enumerate(us):
            ni = unit(out_ref - T_t[iu] * float(out_ref @ T_t[iu]))
            si = unit(np.cross(T_t[iu], ni))
            if u < 0.80:
                w_u = w_root + (w_mid - w_root) * float(ss(0.0, 0.45, u))
            else:
                w_u = w_mid * max(0.18, 1.0 - 0.82 * float((u - 0.80) / 0.20))
            k_neck = float(ss(VINCHA_TAIL_WEIGHT_Z[0], VINCHA_TAIL_WEIGHT_Z[1], C_tail[iu, 2]))
            w_h = 1.0 - 0.75 * k_neck
            w_n = 0.45 * k_neck
            w_c = 0.30 * k_neck
            lib_u = float(ss(0.10, 0.90, u))
            for iv, v_val in enumerate(vs):
                G_t[iu, iv] = C_tail[iu] + si * (w_u * v_val) + ni * (0.0010 * math.cos(math.pi * v_val))
                N_t[iu, iv] = ni
                W_t[iu, iv, i_head] = w_h
                W_t[iu, iv, i_neck] = w_n
                W_t[iu, iv, i_chest] = w_c
                L_t[iu, iv] = lib_u

        M.add_shell(G_t, N_t, th_t, LINEN2, mat_in=LINEN2, mat_rim=LINEN2,
                    closed=False, cap_lo=True, cap_hi=True, cap_sides=True, W=W_t, libre=L_t)

    ob = M.to_object("arquera_cabeza_s0_f", rig, mats(), add_libre=True)
    return ob, dict(frame=hf, r_inner=lambda a: hf.R(a), h_span=(-VINCHA_W * 0.55, VINCHA_W * 0.55), arch=VINCHA_ARCH)


# ------------------------------------------------------------------ Seed 1: gorro de cazadora

class CapSurface:
    """Swept hunter's felt cap crown and turned-up front brim in the head frame."""

    def __init__(self, hf):
        self.hf = hf
        self.a = np.linspace(math.pi, -math.pi, GORRO_NU + 1)
        self.t = np.linspace(0.0, 1.0, GORRO_NV)
        self._build_spine()
        self.crown = self._build_crown()
        self.cn = self._normals(self.crown)

    def _build_spine(self):
        n = 300
        t = np.linspace(0.0, 1.0, n)
        M, c = np.eye(3), np.zeros(3)
        C, F = [c], [M]
        for i in range(1, n):
            for (t0, w, ang, az) in GORRO_BENDS:
                d = float(ss(t0 - w * 0.5, t0 + w * 0.5, t[i]) - ss(t0 - w * 0.5, t0 + w * 0.5, t[i - 1]))
                if d > 0.0:
                    r = radial(az)
                    ax = np.array([-r[1], r[0], 0.0])
                    M = M @ rot_axis(ax, math.radians(ang) * d)
            c = c + M[:, 2] * (GORRO_LEN / (n - 1))
            C.append(c)
            F.append(M)
        self.st_t, self.st_C, self.st_F = t, np.array(C), np.array(F)

    def prof(self, t):
        x, y = np.array(GORRO_PROFILE).T
        q = np.linspace(-0.04, 1.04, 300)
        v = np.interp(q, x, y, left=1.0)
        for _ in range(40):
            v[1:-1] = 0.25 * v[:-2] + 0.5 * v[1:-1] + 0.25 * v[2:]
        return np.interp(t, q, v)

    def _build_crown(self):
        a, t = np.meshgrid(self.a, self.t, indexing="ij")
        R = self.hf.R(self.a)
        Rm = R.mean()
        k = ss(0.15, 0.72, t)
        rho = (R[:, None] * (1.0 - k) + Rm * k) * self.prof(t)
        for (t0, w, ang, az) in GORRO_BENDS:
            A = GORRO_FOLD * min(math.radians(ang) / 0.8, 1.1)
            cd = np.cos(a - az)
            inn = np.clip(cd, 0.0, 1.0) ** 1.2
            lim = np.minimum(1.0, rho / 0.05)
            e = lambda c_, s_: np.exp(-((t - c_) / (s_ * w)) ** 2)  # noqa: E731
            rho = rho + lim * A * (-1.3 * inn * e(t0 + 0.02 * np.sin(2.0 * a), 0.28)
                                   + 0.42 * inn * e(t0 - 0.50 * w, 0.32)
                                   + 0.32 * inn * e(t0 + 0.48 * w, 0.28))
        win = ss(0.10, 0.26, t) * (1.0 - ss(0.84, 1.0, t))
        rho = rho + GORRO_DRAPE * win * (0.7 * np.sin(3.0 * a + 11.0 * t + 0.5)
                                         + 0.5 * np.sin(2.0 * a - 15.0 * t + 1.8))
        rho = np.maximum(rho, 0.0012) * np.sqrt(np.clip((1.0 - t) / 0.03, 0.0, 1.0))
        c = np.stack([np.interp(t, self.st_t, self.st_C[:, i]) for i in range(3)], -1)
        F = np.stack([np.interp(t, self.st_t, self.st_F[:, i, j]) for i in range(3) for j in range(3)], -1).reshape(t.shape + (3, 3))
        P = c + rho[..., None] * np.einsum("...ij,...j->...i", F, radial(a))
        for _ in range(12):
            Q = P.copy()
            W = np.concatenate([P[-2:-1], P, P[1:2]])
            Q[:, 1:-1] = 0.4 * P[:, 1:-1] + 0.15 * (W[:-2, 1:-1] + W[2:, 1:-1] + P[:, :-2] + P[:, 2:])
            P = Q
        P[-1] = P[0]
        return P

    @staticmethod
    def _normals(P):
        W = np.concatenate([P[-2:-1], P, P[1:2]])
        du = W[2:] - W[:-2]
        dv = np.gradient(P, axis=1)
        n = np.cross(dv, du)
        n /= np.maximum(np.linalg.norm(n, axis=2), 1e-12)[..., None]
        if (n[:, 3] * radial(np.linspace(math.pi, -math.pi, len(P)))).sum(-1).mean() < 0.0:
            n = -n
        d = P[0, -1] - P[:-1, -4].mean(0)
        n[:, -1] = d / np.linalg.norm(d)
        return n

    def on_crown(self, a, t):
        a = (np.asarray(a, float) + math.pi) % TAU - math.pi
        t = np.clip(np.asarray(t, float), 0.0, 1.0)
        x = (math.pi - a) / TAU * GORRO_NU
        y = t * (GORRO_NV - 1)
        i = np.clip(x.astype(int), 0, GORRO_NU - 1)
        j = np.clip(y.astype(int), 0, GORRO_NV - 2)
        u, v = (x - i)[..., None], (y - j)[..., None]
        p = ((1 - u) * (1 - v) * self.crown[i, j] + u * (1 - v) * self.crown[i + 1, j]
             + (1 - u) * v * self.crown[i, j + 1] + u * v * self.crown[i + 1, j + 1])
        n = ((1 - u) * (1 - v) * self.cn[i, j] + u * (1 - v) * self.cn[i + 1, j]
             + (1 - u) * v * self.cn[i, j + 1] + u * v * self.cn[i + 1, j + 1])
        return p, unit(n)

    def t_of(self, h):
        return np.asarray(h, float) / GORRO_LEN

    def brim_point(self, a, s):
        """Turned-up felt brim cuff outer surface in hat frame (s: 0 at crown base -> 1 at upper lip)."""
        a, s = np.broadcast_arrays(np.asarray(a, float), np.asarray(s, float))
        front_arch = np.maximum(0.0, (np.cos(a) + 0.35) / 1.35) ** 1.4
        h_top = GORRO_BRIM_H_MIN + GORRO_BRIM_H_ADD * front_arch
        h = -0.002 + (h_top + 0.002) * s
        bow = (GORRO_BRIM_OUT + GORRO_BRIM_FRONT_OUT * front_arch) * np.sin(math.pi * (s ** 0.72))
        lip = (GORRO_BRIM_OUT * 0.45 + GORRO_BRIM_FRONT_OUT * 0.4 * front_arch - GORRO_BRIM_TOP_IN * (s ** 2)) * s
        r = self.hf.R(a) + bow + lip
        return radial(a) * r[..., None] + np.stack([0 * h, 0 * h, h], -1)

    def brim_under_z(self, a, r):
        """Lowest outer cap/brim underside z in hat frame for hair tucking."""
        return np.where(r < self.hf.R(a) + 0.025, -0.004, 0.04)


def build_gorro(head, rig):
    """Seed 1: hunter's felt cap with swept-back-up peak, turned-up front brim + piping, and left feather."""
    hf = head.measure_band(SIT_GORRO, (0.0, GORRO_BAND_H), GORRO_EASE)
    H = CapSurface(hf)
    M = MeshBuilder(head.groups)

    # Outer felt crown + tip cap
    a_cols = H.a[::GORRO_STEP][:-1]
    J = np.unique(np.round(np.linspace(0, GORRO_NV - 2, GORRO_ROWS)).astype(int))
    P_c = H.crown[::GORRO_STEP][:-1][:, J]
    N_c = H.cn[::GORRO_STEP][:-1][:, J]
    P_w = hf.to_world(P_c)
    N_w = N_c @ hf.X.T
    nu_c, nv_c = len(a_cols), len(J)

    u_c = np.linspace(0.0, float(arc_len(np.vstack([P_w[:, 0], P_w[:1, 0]]))[-1]), nu_c + 1)
    v_c = arc_len(P_w[0])
    F_c, uv_c = [], []
    idx_c = lambda i, j: (i % nu_c) * nv_c + j  # noqa: E731
    e1 = P_w[1:, :-1] - P_w[:-1, :-1]
    e2 = P_w[:-1, 1:] - P_w[:-1, :-1]
    flip = float((np.cross(e1, e2) * N_w[:-1, :-1]).sum()) < 0.0
    for i in range(nu_c):
        for j in range(nv_c - 1):
            q = (idx_c(i, j), idx_c(i + 1, j), idx_c(i + 1, j + 1), idx_c(i, j + 1))
            uv_q = ((u_c[i], v_c[j]), (u_c[i + 1], v_c[j]), (u_c[i + 1], v_c[j + 1]), (u_c[i], v_c[j + 1]))
            if flip:
                q, uv_q = q[::-1], uv_q[::-1]
            F_c.append(q)
            uv_c.append(uv_q)
    tip_idx = nu_c * nv_c
    tip_pt = hf.to_world(H.crown[0, -1])
    tip_n = H.cn[0, -1] @ hf.X.T
    V_c = np.vstack([P_w.reshape(-1, 3), tip_pt[None, :]])
    for i in range(nu_c):
        a0, a1 = idx_c(i, nv_c - 1), idx_c(i + 1, nv_c - 1)
        q = (a0, a1, tip_idx)
        n_q = np.cross(V_c[q[1]] - V_c[q[0]], V_c[q[2]] - V_c[q[0]])
        if float(n_q @ tip_n) < 0.0:
            q = q[::-1]
        F_c.append(q)
        uv_c.append(((u_c[i], v_c[-1]), (u_c[i + 1], v_c[-1]), (0.5 * (u_c[i] + u_c[i + 1]), v_c[-1] + 0.01)))
    M.add(V_c, F_c, WOOL, smooth=True, uv_loops=uv_c)

    # Inner sweatband inside crown base (from bottom rim up to GORRO_LINING_H), inset 0.6 mm to avoid z-fighting
    th_in = np.linspace(0.0, float(H.t_of(GORRO_LINING_H)), 4)
    Pi, Ni = H.on_crown(a_cols[:, None], np.tile(th_in, (nu_c, 1)))
    Pi_in = Pi - Ni * GORRO_THICK
    M.add_shell(hf.to_world(Pi_in), -(Ni @ hf.X.T), GORRO_THICK - 0.0006, WOOL,
                mat_in=WOOL, mat_rim=WOOL, closed=True, cap_lo=True, cap_hi=False)

    # Turned-up front brim cuff (`WOOL`)
    b_a = np.linspace(math.pi, -math.pi, GORRO_BRIM_COLS, endpoint=False)
    b_s = np.linspace(0.0, 1.0, GORRO_BRIM_ROWS)
    A_b, S_b = np.meshgrid(b_a, b_s, indexing="ij")
    G_b = hf.to_world(H.brim_point(A_b, S_b))
    N_b = gu.grid_normals(np.concatenate([G_b[-1:], G_b, G_b[:1]]))[1:-1]
    ax_b = hf.to_world(np.array([0.0, 0.0, 0.015]))
    if float(((G_b - ax_b) * N_b).sum()) < 0.0:
        N_b = -N_b
    M.add_shell(G_b, N_b, GORRO_BRIM_THICK, WOOL, mat_in=WOOL, mat_rim=WOOL, closed=True)

    # Cream piping (`CORD`) along upper folded crest of the turned-up brim
    pipe_pts = hf.to_world(H.brim_point(b_a, np.ones_like(b_a)) + radial(b_a) * 0.0004)
    pipe_n = (radial(b_a) + np.array([0.0, 0.0, 0.4])) @ hf.X.T
    M.add_tube(pipe_pts, GORRO_PIPE_R, GORRO_PIPE_R, sides=6, mat=CORD, closed=True, ref_n=pipe_n)

    # Long cream feather on the left side, quill tucked inside the band/brim pocket
    af = GORRO_FEATHER_A
    rd_f = radial(af)
    r_pocket = float(hf.R(af)) + 0.0012
    p_root = hf.to_world(rd_f * r_pocket + np.array([0.0, 0.0, 0.007]))
    tilt_r = math.radians(GORRO_FEATHER_TILT)
    dir_local = (np.array([0.0, 0.0, math.cos(tilt_r)])
                 + radial(af + GORRO_FEATHER_BACK) * math.sin(tilt_r))
    dir_world = hf.X @ unit(dir_local)
    n_world = hf.X @ radial(af)
    add_feather(M, p_root, dir_world, n_world, GORRO_FEATHER_LEN, GORRO_FEATHER_W, curve=0.044, notch_u=0.72)

    ob = M.to_object("arquera_cabeza_s1_f", rig, mats(), add_libre=False)
    for h, r_sk in hf.scalp.items():
        c, _ = H.on_crown(np.linspace(-math.pi, math.pi, 96, endpoint=False)[::4], np.full(24, float(H.t_of(h))))
        print("  gorro copa - craneo a %.0f mm: min %.1f mm" % (h * 1000.0, (np.linalg.norm(c[:, :2], axis=1) - r_sk).min() * 1000.0))
    return ob, dict(frame=hf, hat=H)


# ------------------------------------------------------------------ Seed 2: capucha puesta

def _hood_left_panel():
    """Evaluate Catmull-Rom control net + soft folds for the left half of the raised wool hood."""
    net = np.array(HOOD_NET, float)
    mir = np.array((-1.0, 1.0, 1.0))
    s = np.linspace(0.0, 1.0, HOOD_NS)
    t = np.linspace(0.0, 1.0, HOOD_NT)
    A = catmull(net, s, g1=net[-2] * mir)
    A = np.stack([catmull(A[i], t, g1=A[i, -2] * mir) for i in range(HOOD_NS)])
    A[:, -1, 0] = 0.0
    A[-1, :, 0] = 0.0
    for _ in range(HOOD_SETTLE):
        L = A.copy()
        L[1:-1, 1:-1] = 0.25 * (A[:-2, 1:-1] + A[2:, 1:-1] + A[1:-1, :-2] + A[1:-1, 2:])
        A = L

    S, T = np.meshgrid(s, t, indexing="ij")
    N = gu.grid_normals(A)
    if float((N[HOOD_NS // 2, HOOD_NT // 2] @ (A[HOOD_NS // 2, HOOD_NT // 2] - np.array((0.0, 0.04, 1.57))))) < 0.0:
        N = -N
    edge = ss(0.03, 0.25, S) * (1.0 - ss(0.93, 1.0, S)) * ss(0.0, 0.06, T) * (1.0 - ss(0.66, 0.92, T))
    k_n, a_n = HOOD_FOLDS["neck"]
    d = a_n * np.exp(-((T - 0.06) / 0.13) ** 2) * np.sin(k_n * TAU * S + 0.8) * ss(0.12, 0.30, S)
    a_b, k_b = HOOD_FOLDS["back"]
    ang = np.arctan2(1.0 - T, np.maximum(1.0 - S, 1e-3)) / (math.pi * 0.5)
    rad = np.hypot(1.0 - S, 1.0 - T)
    d = d - a_b * ss(0.12, 0.30, rad) * (1.0 - ss(0.55, 0.90, rad)) * (0.5 + 0.5 * np.sin(TAU * k_b * ang + 1.0)) ** 2
    a_s, k_s = HOOD_FOLDS["side"]
    d = d - a_s * np.exp(-((S - 0.38) / 0.16) ** 2) * (0.5 + 0.5 * np.sin(TAU * k_s * (T + 0.35 * S))) * ss(0.10, 0.30, T)
    return A + N * (d * edge)[..., None]


def build_capucha(head, rig):
    """Seed 2: raised wool hood down to collar, cream leaf-point face edge, leaf clasp under the chin."""
    M = MeshBuilder(head.groups)

    A_l = _hood_left_panel()
    A_r = A_l[-2::-1] * np.array((-1.0, 1.0, 1.0))
    G_hood = np.concatenate([A_l, A_r], 0)          # (2*HOOD_NS - 1, HOOD_NT, 3)
    nu = G_hood.shape[0]

    # Short collar skirt extending downward from neckline row 0 onto the stand collar
    neck_ax = np.array(HOOD_NECK_AXIS)
    skirt = np.zeros((nu, HOOD_NC, 3), float)
    for i in range(nu):
        p0 = G_hood[i, 0]
        d2 = p0[:2] - neck_ax
        r0 = float(np.linalg.norm(d2))
        u2 = d2 / max(r0, 1e-6)
        r_base = max(r0, HOOD_NECK_MIN_R)
        for k in range(HOOD_NC):
            f = 1.0 - k / float(HOOD_NC)
            rk = r_base + HOOD_SKIRT_FLARE * (f ** 1.2)
            zk = p0[2] - HOOD_SKIRT_DROP * f
            skirt[i, k] = (neck_ax[0] + u2[0] * rk, neck_ax[1] + u2[1] * rk, zk)

    G = np.concatenate([skirt, G_hood], 1)          # (nu, HOOD_NC + HOOD_NT, 3)
    nv = G.shape[1]

    # Smooth across neckline join & ensure clearance over head/neck/ear skin across all face/neck keys
    for _ in range(5):
        R = G.copy()
        j0, j1 = max(1, HOOD_NC - 3), min(nv - 2, HOOD_NC + 4)
        R[1:-1, j0:j1] = 0.4 * G[1:-1, j0:j1] + 0.15 * (G[:-2, j0:j1] + G[2:, j0:j1]
                                                        + G[1:-1, j0 - 1:j1 - 1] + G[1:-1, j0 + 1:j1 + 1])
        G = R

    mid_i, mid_j = nu // 2 - 12, nv - 10
    N = gu.grid_normals(G)
    if float(N[mid_i, mid_j] @ (G[mid_i, mid_j] - np.array((0.0, 0.04, 1.56)))) < 0.0:
        N = -N

    # Push out any point closer than HOOD_SKIN_CLEAR to head/neck skin across all face/head/neck keys
    P_flat = G.reshape(-1, 3)
    N_flat = N.reshape(-1, 3)
    push = np.zeros(len(P_flat), float)
    for tr in head.body_trees:
        for k, pt in enumerate(P_flat):
            loc, nn, _, _ = tr.find_nearest(Vector(pt), 0.04)
            if loc is None:
                continue
            sd = float((Vector(pt) - loc).dot(nn))
            if sd < HOOD_SKIN_CLEAR + HOOD_THICK:
                push[k] = max(push[k], HOOD_SKIN_CLEAR + HOOD_THICK - sd)
    if (push > 0.0).any():
        push_g = push.reshape(nu, nv)
        for _ in range(4):
            R = push_g.copy()
            R[1:-1, 1:-1] = 0.4 * push_g[1:-1, 1:-1] + 0.15 * (push_g[:-2, 1:-1] + push_g[2:, 1:-1]
                                                               + push_g[1:-1, :-2] + push_g[1:-1, 2:])
            push_g = np.maximum(push_g, R)
        G = G + N * push_g[..., None]
        N = gu.grid_normals(G)
        if float(N[mid_i, mid_j] @ (G[mid_i, mid_j] - np.array((0.0, 0.04, 1.56)))) < 0.0:
            N = -N

    # Skip inner lining on the tiny 2-seam fold corner where outer & inner would cross
    skip_fn = lambda i, j: (abs(i - nu // 2) <= 2 and j >= nv - 4)  # noqa: E731
    M.add_shell(G, N, HOOD_THICK, WOOL, mat_in=WOOL, mat_rim=WOOL, closed=False,
                cap_lo=True, cap_hi=False, cap_sides=True, skip_inner=skip_fn)

    # Cream leaf-point edge folded round the face opening (from left jaw over brow to right jaw)
    j_jaw = HOOD_NC + 1
    rim_pts = np.concatenate([G[0, j_jaw:], G[-1, -2:j_jaw - 1:-1]], 0)
    rim_nrm = unit(np.concatenate([N[0, j_jaw:], N[-1, -2:j_jaw - 1:-1]], 0))
    n_edge = HOOD_EDGE_TEETH * HOOD_EDGE_SUB + 1
    c_rim = arc_len(rim_pts)
    q_rim = np.linspace(0.0, c_rim[-1], n_edge)
    P_e = np.stack([np.interp(q_rim, c_rim, rim_pts[:, k]) for k in range(3)], 1)
    N_e = unit(np.stack([np.interp(q_rim, c_rim, rim_nrm[:, k]) for k in range(3)], 1))
    T_e = unit(np.gradient(P_e, axis=0))
    in_e = unit(np.cross(T_e, N_e))
    mid_e = n_edge // 2
    if in_e[mid_e, 2] > 0.0:       # at center brow, inward into face opening points downward (-Z)
        in_e = -in_e

    prof = (
        (-HOOD_TRIM_W,  HOOD_TRIM_LIFT),
        (0.0,           HOOD_TRIM_LIFT * 1.1),
        (0.0022,        0.0002),
        (0.0022,       -HOOD_THICK - 0.0002),
        (0.0,          -HOOD_THICK - HOOD_TRIM_LIFT * 1.1),
        (-HOOD_TRIM_W, -HOOD_THICK - HOOD_TRIM_LIFT),
    )
    np_p = len(prof)
    G_edge = np.zeros((n_edge, np_p, 3), float)
    for k in range(n_edge):
        phase = (k % HOOD_EDGE_SUB) / float(HOOD_EDGE_SUB)
        tooth = (1.0 - abs(2.0 * phase - 1.0)) ** 0.85
        taper = min(1.0, k / float(HOOD_EDGE_SUB), (n_edge - 1 - k) / float(HOOD_EDGE_SUB))
        ext = HOOD_POINT_D * tooth * taper
        for j, (di, dn) in enumerate(prof):
            off_in = di + (ext if di >= 0.0 else 0.25 * ext)
            G_edge[k, j] = P_e[k] + in_e[k] * off_in + N_e[k] * dn

    V_e = G_edge.reshape(-1, 3)
    u_e = arc_len(P_e)
    v_e = np.linspace(0.0, 2.0 * (HOOD_TRIM_W + HOOD_POINT_D), np_p + 1)
    F_e, uv_e = [], []
    idx_e = lambda k, j: k * np_p + j  # noqa: E731
    for k in range(n_edge - 1):
        for j in range(np_p):
            j2 = (j + 1) % np_p
            q = (idx_e(k, j), idx_e(k + 1, j), idx_e(k + 1, j2), idx_e(k, j2))
            n_q = np.cross(V_e[q[1]] - V_e[q[0]], V_e[q[2]] - V_e[q[0]])
            out_q = V_e[list(q)].mean(0) - P_e[k]
            uv_q = ((u_e[k], v_e[j]), (u_e[k + 1], v_e[j]), (u_e[k + 1], v_e[j + 1]), (u_e[k], v_e[j + 1]))
            if float(n_q @ out_q) < 0.0:
                q, uv_q = q[::-1], uv_q[::-1]
            F_e.append(q)
            uv_e.append(uv_q)
    # Cap both jaw ends of the leaf-point trim
    for k_end, t_dir in ((0, -T_e[0]), (n_edge - 1, T_e[-1])):
        q = tuple(idx_e(k_end, j) for j in range(np_p))
        n_q = np.cross(V_e[q[1]] - V_e[q[0]], V_e[q[2]] - V_e[q[0]])
        if float(n_q @ t_dir) < 0.0:
            q = q[::-1]
        F_e.append(q)
        uv_e.append(tuple((u_e[k_end], v_e[j]) for j in range(np_p)))
    M.add(V_e, F_e, CORD, smooth=False, uv_loops=uv_e)

    # Throat closure tab bridging under the chin (`WOOL`) + bronze leaf clasp (`HOJA`)
    nu_t, nv_t = 9, 5
    xs_t = np.linspace(HOOD_THROAT_X, -HOOD_THROAT_X, nu_t)
    zs_t = np.linspace(HOOD_THROAT_Z[0], HOOD_THROAT_Z[1], nv_t)
    y_l = float(G[0, HOOD_NC, 1])
    Gt = np.zeros((nu_t, nv_t, 3), float)
    Nt = np.zeros((nu_t, nv_t, 3), float)
    for i, x in enumerate(xs_t):
        arch_f = 1.0 - (x / HOOD_THROAT_X) ** 2
        for j, z in enumerate(zs_t):
            v_f = j / float(nv_t - 1)
            y = y_l - 0.008 * arch_f + 0.004 * (1.0 - v_f)
            Gt[i, j] = (x, y, z)
            Nt[i, j] = unit(np.array((0.22 * x / HOOD_THROAT_X, -1.0, 0.12)))
    M.add_shell(Gt, Nt, HOOD_THICK, WOOL, mat_in=WOOL, mat_rim=WOOL, closed=False)

    p_clasp = np.array((0.0, y_l - 0.008, 0.5 * sum(HOOD_THROAT_Z)))
    n_clasp = unit(np.array((0.0, -0.96, 0.28)))
    add_leaf(M, p_clasp, n_clasp, (0.0, 0.0, 1.0), 0.06, HOOD_CLASP_LEN, HOOD_CLASP_W, lift=0.0004)

    # Rim array for capucha_ligera-style hair tucking (left opening monotonically upward to center brow)
    rim_half = G[0, HOOD_NC:]
    rim_mono = rim_half[:int(np.argmax(rim_half[:, 2])) + 1].copy()
    rim_mono[:, 2] = np.maximum.accumulate(rim_mono[:, 2])

    ob = M.to_object("arquera_cabeza_s2_f", rig, mats(), add_libre=False)
    ob["capucha"] = True
    ob["borde"] = [float(x) for x in rim_mono.ravel()]
    return ob, dict(rim=rim_mono, throat_z=HOOD_THROAT_Z[1])


# ------------------------------------------------------------------ Seed 3: diadema de cazadora

def build_diadema(head, rig):
    """Seed 3: 3-strand braided leather circlet high over hair, brow leaf, 2 short feathers, 5 wooden beads."""
    hf = head.measure_band(SIT_DIADEMA, (-0.010, 0.010), DIADEMA_EASE)
    M = MeshBuilder(head.groups)

    n_steps = DIADEMA_PLAITS * DIADEMA_STEPS_PER_PLAIT
    a = np.linspace(math.pi, -math.pi, n_steps, endpoint=False)
    r_c = hf.R(a) + DIADEMA_BRAID_AMP[1] + DIADEMA_STRAND_R[1]
    C_hat = radial(a) * r_c[:, None]
    C_w = hf.to_world(C_hat)
    T_w = unit(np.roll(C_w, -1, 0) - np.roll(C_w, 1, 0))
    N_w = radial(a) @ hf.X.T
    B_w = unit(np.cross(T_w, N_w))

    # 3 seamless braided leather strands (`LEA`)
    amp_w, amp_r = DIADEMA_BRAID_AMP
    for k in range(3):
        ph = DIADEMA_PLAITS * a + k * TAU / 3.0
        P_s = C_w + B_w * (amp_w * np.sin(ph))[:, None] + N_w * (amp_r * np.sin(2.0 * ph))[:, None]
        M.add_tube(P_s, DIADEMA_STRAND_R[0], DIADEMA_STRAND_R[1], sides=DIADEMA_STRAND_SIDES,
                   mat=LEA, closed=True, ref_n=N_w, smooth=True)

    # Green-patinated brass leaf at the front (`HOJA`)
    r_front = float(hf.R(0.0)) + 2.0 * DIADEMA_BRAID_AMP[1] + 2.0 * DIADEMA_STRAND_R[1]
    p_leaf = hf.to_world(radial(0.0) * r_front)
    add_leaf(M, p_leaf, hf.X @ radial(0.0), hf.X[:, 2], r_front, DIADEMA_LEAF_LEN, DIADEMA_LEAF_W, lift=0.0002)

    # Two short feathers at the left side (`+X`)
    for af, ln_f, hw_f, tilt_deg, bk_bias in DIADEMA_FEATHERS:
        r_f = float(hf.R(af)) + DIADEMA_BRAID_AMP[1] + DIADEMA_STRAND_R[1]
        p_f = hf.to_world(radial(af) * r_f + np.array([0.0, 0.0, -0.002]))
        tr = math.radians(tilt_deg)
        d_loc = np.array([0.0, 0.0, math.cos(tr)]) + radial(af + bk_bias) * math.sin(tr)
        add_feather(M, p_f, hf.X @ unit(d_loc), hf.X @ radial(af), ln_f, hw_f, curve=0.010, notch_u=0.70)

    # String of 5 wooden beads (`WOOD`) on a dark leather cord (`LEA2`) hanging at the left temple
    ab = DIADEMA_BEADS_A
    r_b = float(hf.R(ab)) + DIADEMA_BRAID_AMP[1] + DIADEMA_STRAND_R[1]
    p_top = hf.to_world(radial(ab) * r_b + np.array([0.0, 0.0, -0.002]))
    rd_b_w = hf.X @ radial(ab)

    bead_centers = []
    for k in range(DIADEMA_BEADS_N):
        pk = p_top + np.array((DIADEMA_BEAD_OUT * (k + 1), -0.001 * k, -(k + 1) * DIADEMA_BEAD_STEP))
        # Ensure each bead clears cheek/temple skin across all face keys
        for _ in range(2):
            for tr in head.trees:
                loc, nn, _, _ = tr.find_nearest(Vector(pk), 0.05)
                if loc is None:
                    continue
                sd = float((Vector(pk) - loc).dot(nn))
                if sd < DIADEMA_BEAD_R + DIADEMA_BEAD_CLEAR:
                    pk = np.array(loc) + unit(np.array(nn)) * (DIADEMA_BEAD_R + DIADEMA_BEAD_CLEAR)
        bead_centers.append(pk)

    cord_pts = np.vstack([p_top[None, :], np.array(bead_centers),
                          (bead_centers[-1] + np.array((0.0, 0.0, -DIADEMA_BEAD_R - 0.005)))[None, :]])
    M.add_tube(cord_pts, DIADEMA_CORD_R, DIADEMA_CORD_R, sides=6, mat=LEA2, closed=False, cap=True)

    # Lathed oblate wooden beads with clean cylindrical UVs so the 2K wood grain reads crisply
    n_seg = 12
    n_ring = 7
    phis_r = np.linspace(-0.46 * math.pi, 0.46 * math.pi, n_ring)
    prof_b = [(DIADEMA_BEAD_R * math.cos(ph), DIADEMA_BEAD_R * 0.90 * math.sin(ph)) for ph in phis_r]
    for bc in bead_centers:
        V_b, F_b, uv_b = [], [], []
        for j, (rb, zb) in enumerate(prof_b):
            v_uv = (j / float(n_ring - 1)) * (math.pi * DIADEMA_BEAD_R)
            for i in range(n_seg):
                ang = TAU * i / n_seg
                V_b.append(bc + np.array((rb * math.cos(ang), rb * math.sin(ang), zb)))
        V_b = np.array(V_b, float)
        for j in range(n_ring - 1):
            v0 = (j / float(n_ring - 1)) * (math.pi * DIADEMA_BEAD_R)
            v1 = ((j + 1) / float(n_ring - 1)) * (math.pi * DIADEMA_BEAD_R)
            for i in range(n_seg):
                i2 = (i + 1) % n_seg
                u0, u1 = (i / float(n_seg)) * (TAU * DIADEMA_BEAD_R), ((i + 1) / float(n_seg)) * (TAU * DIADEMA_BEAD_R)
                q = (j * n_seg + i, j * n_seg + i2, (j + 1) * n_seg + i2, (j + 1) * n_seg + i)
                F_b.append(q)
                uv_b.append(((u0, v0), (u1, v0), (u1, v1), (u0, v1)))
        # Top and bottom bead caps
        F_b.append(tuple(range(n_seg))[::-1])
        uv_b.append(tuple((i / float(n_seg) * 0.01, 0.0) for i in range(n_seg)))
        F_b.append(tuple((n_ring - 1) * n_seg + i for i in range(n_seg)))
        uv_b.append(tuple((i / float(n_seg) * 0.01, 0.02) for i in range(n_seg)))
        M.add(V_b, F_b, WOOD, smooth=True, uv_loops=uv_b)

    ob = M.to_object("arquera_cabeza_s3_f", rig, mats(), add_libre=False)
    return ob, dict(frame=hf, r_inner=lambda a: hf.R(a) + DIADEMA_BRAID_AMP[1] - DIADEMA_STRAND_R[1],
                    h_span=(-0.014, 0.014), arch=0.0)


BUILDERS = {0: build_vincha, 1: build_gorro, 2: build_capucha, 3: build_diadema}


def build(seed, body, rig, head=None):
    """Build one arquera_cabeza_s<k>_f object (k = seed % 4) with metadata and 100 % Head (plus tail weights on s0)."""
    k = int(seed) % len(SEEDS)
    head = head or Head(body, rig)
    ob, info = BUILDERS[k](head, rig)
    ob["rareza"] = ac.RARITY
    ob["juego"] = ac.SETNAME
    ob["material"] = "Tela"
    ob["peso"] = "Ligera"
    ob["pieza"] = "casco"
    ob["semilla"] = k
    ob["variantes"] = len(SEEDS)
    ob["regla_pelo"] = HAIR_RULES[k]
    ob.data.calc_loop_triangles()
    by = np.bincount([t.material_index for t in ob.data.loop_triangles], minlength=len(MAT_NAMES))
    print("OBJETO %s (%s): %d vertices, %d triangulos, materiales %s" % (
        ob.name, VARIANTS[k], len(ob.data.vertices), len(ob.data.loop_triangles),
        {m.name: int(by[i]) for i, m in enumerate(ob.data.materials)}))
    return ob, info


# ------------------------------------------------------------------ hair tucking & collision checks

def _islands(n, E):
    if not len(E):
        return np.arange(n)
    lab = np.arange(n)
    while True:
        m = np.minimum(lab[E[:, 0]], lab[E[:, 1]])
        new = lab.copy()
        np.minimum.at(new, E[:, 0], m)
        np.minimum.at(new, E[:, 1], m)
        new = new[new]
        if (new == lab).all():
            return lab
        lab = new


def _hair_arrays(o):
    me = o.data
    Mw = np.array(o.matrix_world)
    P = np.array([v.co for v in me.vertices]) @ Mw[:3, :3].T + Mw[:3, 3]
    E = np.array([e.vertices[:] for e in me.edges]) if len(me.edges) else np.zeros((0, 2), int)
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles]) if len(me.loop_triangles) else np.zeros((0, 3), int)
    return P, E, T, Mw


def _bvh_of(ob, only=None):
    dg = bpy.context.evaluated_depsgraph_get()
    e = ob.evaluated_get(dg)
    me = e.to_mesh()
    me.calc_loop_triangles()
    V = [tuple(e.matrix_world @ v.co) for v in me.vertices]
    T = [tuple(t.vertices) for t in me.loop_triangles if only is None or t.material_index in only]
    e.to_mesh_clear()
    return BVHTree.FromPolygons(V, T) if T else None


def _crossing(P, T, bvh):
    if bvh is None or not len(T):
        return np.zeros(0, int), 0
    hit = sorted({a for a, _ in BVHTree.FromPolygons([tuple(p) for p in P],
                                                     [tuple(int(v) for v in t) for t in T]).overlap(bvh)})
    return np.unique(T[hit]) if hit else np.zeros(0, int), len(hit)


def hair_crossing(hair_meshes, hat_ob):
    """Count hair triangles crossing `hat_ob`."""
    bvh = _bvh_of(hat_ob)
    return sum(_crossing(*[x for i, x in enumerate(_hair_arrays(o)) if i in (0, 2)], bvh)[1] for o in hair_meshes)


def _buns(Q, x, a, lab):
    k, out = HAIR_CAP["bun"], []
    for l in np.unique(lab):
        I = np.where(lab == l)[0]
        if Q[I, 2].max() > k["top"] or np.median(x[I]) < k["out"] or np.ptp((a[I] - a[I[0]] + math.pi) % TAU) > k["span"]:
            continue
        root = Q[I[Q[I, 2].argmax()]]
        for g in out:
            if np.linalg.norm(g[0] - root) < k["root"]:
                g[1].append(I)
                break
        else:
            out.append((root, [I]))
    return [np.concatenate(g) for _, g in out if len(g) >= k["locks"]]


def _tuck_cap_rule(H, hf, P):
    P = P.copy()
    a = np.arctan2(P[:, 0], -P[:, 1])
    r = np.hypot(P[:, 0], P[:, 1])
    h = P[:, 2]
    R = hf.R(a)
    m = HAIR_CAP["margin"]
    near = 1.0 - ss(*HAIR_CAP["near"], r - R)
    t_h = H.t_of(np.clip(h, 0.0, 0.14))
    inner_c = hf.R(a) * H.prof(t_h) - GORRO_THICK
    cap = np.where(h >= 0.0, inner_c - m, R - GORRO_THICK - m + HAIR_CAP["flare"] * np.maximum(-h - 0.004, 0.0))
    low = np.minimum(hf.floor(a, h) + 0.0008, cap - 0.0015)
    g = np.maximum(cap - low, 1e-4)
    k = np.minimum(HAIR_CAP["press"], g * 0.75)
    x = r - (cap - k)
    soft = np.where(x > 0.0, cap - k * np.exp(-np.maximum(x, 0.0) / k), r)
    r2 = np.where((x > 0.0) & (h > -0.10), r + (soft - r) * near, r)
    f = r2 / np.maximum(r, 1e-9)
    P[:, 0] *= f
    P[:, 1] *= f
    top = H.brim_under_z(a, r2) - m
    over = (r2 > R - GORRO_THICK - m) & (h > top) & (r2 < R + 0.04)
    P[over, 2] = top[over]
    hi = (P[:, 2] > 0.115) & (np.hypot(P[:, 0], P[:, 1]) < R)
    P[hi, 2] = 0.115 + 0.02 * (1.0 - np.exp(-(P[hi, 2] - 0.115) / 0.02))
    return P


def _smooth_disp(E, D, mv):
    if not len(E):
        return D
    cnt = np.maximum(np.bincount(E.ravel(), minlength=len(D)), 1).astype(float)[:, None]
    for _ in range(HAIR_CAP["smooth"]):
        mean = np.stack([
            np.bincount(E[:, 0], D[E[:, 1], c], len(D)) + np.bincount(E[:, 1], D[E[:, 0], c], len(D))
            for c in range(3)
        ], 1) / cnt
        D[mv] += 0.5 * (mean[mv] - D[mv])
    return D


def _hood_centre(p):
    return np.array((0.0, SKULL[1], min(p[2], SKULL[2])))


def _hood_clamp_in(bvh, p, margin):
    c = _hood_centre(p)
    d = p - c
    L = float(np.linalg.norm(d))
    if L < 1e-6:
        return p
    hit = bvh.ray_cast(Vector(c), Vector(d / L), 0.6)
    if hit[0] is None or L <= hit[3] - margin:
        return p
    return c + d / L * max(hit[3] - margin, 0.02)


def _hood_front_strand(p, shell, front_bvh):
    rz, rx, ry = shell
    z0, z1 = HAIR_HOOD["enter"]
    w = float(ss(z0, z1, p[2]))
    if w <= 0.0:
        return p
    p = p.copy()
    sx = 1.0 if p[0] >= 0.0 else -1.0
    half = float(np.interp(max(p[2], z1), rz, rx)) - HAIR_HOOD["rim"]
    p[0] += w * (sx * min(abs(p[0]), half) - p[0])
    lim = 9.0
    if front_bvh is not None:
        hit = front_bvh.ray_cast(Vector((p[0], -0.8, p[2])), Vector((0.0, 1.0, 0.0)), 1.2)
        if hit[0] is not None:
            lim = hit[0].y
    if p[2] > rz[0]:
        lim = min(lim, float(np.interp(p[2], rz, ry)))
    else:
        lim = min(lim, float(ry[0]) + (lim - float(ry[0])) * float(ss(rz[0], rz[0] - 0.09, p[2])))
    p[1] += w * (min(p[1], lim - HAIR_HOOD["front"]) - p[1])
    return p


def tuck_hair(hair_meshes, hat_ob, info, head, seed, garments=()):
    """Tuck `hair_meshes` for Blender inspection shots so 0 triangles cross `hat_ob`.
    Returns (verts_moved, tris_before, tris_after)."""
    k = int(seed) % len(SEEDS)
    bvh_all = _bvh_of(hat_ob)
    moved = before = after = 0

    if k == 1:
        hf, H = info["frame"], info["hat"]
        for o in hair_meshes:
            P, E, T, Mw = _hair_arrays(o)
            before += _crossing(P, T, bvh_all)[1]
            Q0 = hf.to_hat(P)
            lab = _islands(len(Q0), E)
            Q = Q0.copy()
            a = np.arctan2(Q[:, 0], -Q[:, 1])
            r = np.hypot(Q[:, 0], Q[:, 1])
            ex = np.where(r > hf.R(a) + HAIR_CAP["far"], Q[:, 2] - (H.brim_under_z(a, r) - HAIR_CAP["margin"]), -1.0)
            bun = np.zeros(len(Q), bool)
            for I in _buns(Q, r - hf.R(a), a, lab):
                d = float((Q[I, 2] - (H.brim_under_z(a[I], r[I]) - HAIR_CAP["margin"]))[r[I] > hf.R(a[I])].max())
                Q[I, 2] -= float(np.clip(d, 0.0, HAIR_CAP["drop"]))
                bun[I] = True
            for l in np.unique(lab[(ex > 0.0) & ~bun]):
                I = np.where(lab == l)[0]
                e = ex[I]
                if (e > 0.0).mean() < 0.12 or np.percentile(r[I] - hf.R(a[I]), 20) < HAIR_CAP["root"]:
                    continue
                Q[I, 2] -= min(float(e.max()), HAIR_CAP["drop"])
            Q1 = _tuck_cap_rule(H, hf, Q)
            D = _smooth_disp(E, Q1 - Q0, np.linalg.norm(Q1 - Q0, axis=1) > 1e-5)
            Q = _tuck_cap_rule(H, hf, Q0 + D)
            for it in range(40):
                bad, n_c = _crossing(hf.to_world(Q), T, bvh_all)
                if not n_c:
                    break
                rr = np.hypot(Q[bad, 0], Q[bad, 1])
                aa = np.arctan2(Q[bad, 0], -Q[bad, 1])
                inn = rr < hf.R(aa) + 0.025
                b = bad[inn]
                lo = hf.floor(aa[inn], Q[b, 2]) + 0.0006
                Q[b, :2] *= (np.maximum(rr[inn] * 0.97, np.minimum(lo, rr[inn])) / np.maximum(rr[inn], 1e-9))[:, None]
                Q[bad[~inn], 2] -= 0.003
                if it > 14:
                    Q[bad, 2] -= 0.002
            after += _crossing(hf.to_world(Q), T, bvh_all)[1]
            moved += int((np.linalg.norm(Q - Q0, axis=1) > 1e-4).sum())
            W = hf.to_world(Q)
            Mi = np.linalg.inv(Mw)
            o.data.vertices.foreach_set("co", (W @ Mi[:3, :3].T + Mi[:3, 3]).ravel())
            o.data.update()
        return moved, before, after

    if k == 2:
        # Capucha: capucha_ligera.py rule (back & top hair tucked inside hood, front strands & bangs out)
        rim = info["rim"]
        shell = (rim[:, 2], np.abs(rim[:, 0]), rim[:, 1])
        cloth_mats = {i for i, m in enumerate(hat_ob.data.materials) if m and m.name.split(".")[0] in (MAT_NAMES[WOOL], MAT_NAMES[CORD])}
        hood_bvh = _bvh_of(hat_ob, cloth_mats) or bvh_all
        front_bvh = None
        if garments:
            dg = bpy.context.evaluated_depsgraph_get()
            V_g, F_g = [], []
            for go in garments:
                e = go.evaluated_get(dg)
                me_g = e.to_mesh()
                me_g.calc_loop_triangles()
                b = len(V_g)
                V_g += [tuple(e.matrix_world @ v.co) for v in me_g.vertices]
                F_g += [tuple(b + i for i in t.vertices) for t in me_g.loop_triangles]
                e.to_mesh_clear()
            if F_g:
                front_bvh = BVHTree.FromPolygons(V_g, F_g)

        for o in hair_meshes:
            P, E, T, Mw = _hair_arrays(o)
            before += _crossing(P, T, bvh_all)[1]
            lab = _islands(len(P), E)
            frontal = np.zeros(len(P), bool)
            for l in np.unique(lab):
                I = np.where(lab == l)[0]
                low = P[I[P[I, 2] < HAIR_HOOD["low"]]]
                if len(low):
                    c = low.mean(0)
                    frontal[I] = math.atan2(abs(c[0]), -(c[1] - SKULL[1])) < HAIR_HOOD["side"]

            def rule(p, f):
                if f:
                    p = _hood_front_strand(p, shell, front_bvh)
                    if p[2] < HAIR_HOOD["enter"][1]:
                        return p
                elif p[2] < HAIR_HOOD["fold"]:
                    fk = min((HAIR_HOOD["fold"] - p[2]) / 0.4, 1.0)
                    p = np.array((np.clip(p[0], -0.05, 0.05) * (1.0 - 0.6 * fk),
                                  np.clip(p[1], 0.055, 0.10),
                                  HAIR_HOOD["fold"] + 0.012 + 0.02 * fk))
                return _hood_clamp_in(hood_bvh, p, HAIR_HOOD["margin"])

            Q = np.array([rule(p, f) for p, f in zip(P, frontal)])
            D = _smooth_disp(E, Q - P, np.linalg.norm(Q - P, axis=1) > 1e-5)
            Q = np.array([rule(p, f) for p, f in zip(P + D, frontal)])
            for _ in range(18):
                bad, n_c = _crossing(Q, T, bvh_all)
                if not n_c:
                    break
                for i in bad:
                    Q[i, 0] *= 0.94
                    Q[i, 1] = Q[i, 1] - 0.004 if frontal[i] and Q[i, 2] < HAIR_HOOD["enter"][0] else Q[i, 1] + 0.08 * (SKULL[1] - Q[i, 1])
            after += _crossing(Q, T, bvh_all)[1]
            moved += int((np.linalg.norm(Q - P, axis=1) > 1e-4).sum())
            Mi = np.linalg.inv(Mw)
            o.data.vertices.foreach_set("co", (Q @ Mi[:3, :3].T + Mi[:3, 3]).ravel())
            o.data.update()
        return moved, before, after

    # Seeds 0 (vincha) and 3 (diadema): Unity rule is `none`; in Blender tuck only stray vertices crossing the band
    hf = info["frame"]
    r_inner_fn = info["r_inner"]
    h_lo, h_hi = info["h_span"]
    arch = info["arch"]

    def tuck_band(Q_in):
        Q = Q_in.copy()
        a = np.arctan2(Q[:, 0], -Q[:, 1])
        r = np.hypot(Q[:, 0], Q[:, 1])
        h = Q[:, 2] - arch * np.cos(a)
        zone = ss(h_lo - 0.018, h_lo, h) * (1.0 - ss(h_hi, h_hi + 0.018, h))
        lim = np.maximum(hf.floor(a, Q[:, 2]) + 0.0005, r_inner_fn(a) - HAIR_BAND_MARGIN)
        over = (r > lim) & (zone > 0.01)
        r_new = np.where(over, r + (lim - r) * zone, r)
        f = r_new / np.maximum(r, 1e-9)
        Q[:, 0] *= f
        Q[:, 1] *= f
        return Q

    for o in hair_meshes:
        P, E, T, Mw = _hair_arrays(o)
        before += _crossing(P, T, bvh_all)[1]
        Q0 = hf.to_hat(P)
        Q1 = tuck_band(Q0)
        D = _smooth_disp(E, Q1 - Q0, np.linalg.norm(Q1 - Q0, axis=1) > 1e-5)
        Q = tuck_band(Q0 + D)
        for _ in range(28):
            bad, n_c = _crossing(hf.to_world(Q), T, bvh_all)
            if not n_c:
                break
            aa = np.arctan2(Q[bad, 0], -Q[bad, 1])
            rr = np.hypot(Q[bad, 0], Q[bad, 1])
            lo = hf.floor(aa, Q[bad, 2]) + 0.0004
            r_tgt = np.maximum(rr * 0.96, np.minimum(lo, rr))
            Q[bad, :2] *= (r_tgt / np.maximum(rr, 1e-9))[:, None]
        after += _crossing(hf.to_world(Q), T, bvh_all)[1]
        moved += int((np.linalg.norm(Q - Q0, axis=1) > 1e-4).sum())
        W = hf.to_world(Q)
        Mi = np.linalg.inv(Mw)
        o.data.vertices.foreach_set("co", (W @ Mi[:3, :3].T + Mi[:3, 3]).ravel())
        o.data.update()
    return moved, before, after


def measure(body, rig, ob, info, head, seed):
    """Measure gap to skin, skin poke-through across poses & every face/head key, ear exclusion, and weights."""
    k = int(seed) % len(SEEDS)
    pg.reset_pose(rig)
    cl.set_keys([body], {})

    body.data.calc_loop_triangles()
    T_body = [tuple(t.vertices) for t in body.data.loop_triangles]
    dg = bpy.context.evaluated_depsgraph_get

    def eval_verts(o):
        e = o.evaluated_get(dg())
        me_e = e.to_mesh()
        V = [tuple(e.matrix_world @ v.co) for v in me_e.vertices]
        e.to_mesh_clear()
        return V

    def nod(ax, deg):
        def fn(r, _):
            gu.poses()["abajo"](r, 1.0)
            pg.rotw(r, "Neck", ax, deg * 0.4)
            pg.rotw(r, "Head", ax, deg * 0.6)
        return fn

    head_poses = {
        "T": lambda r, _: None,
        "abajo": gu.poses()["abajo"],
        "atras": nod((1, 0, 0), -25),
        "cabizbajo": nod((1, 0, 0), 25),
        "ladeada": nod((0, 1, 0), 20),
        "girada": nod((0, 0, 1), 55),
    }

    print("MEDIDAS %s (semilla %d: %s):" % (ob.name, k, VARIANTS[k]))
    for lab, fn in head_poses.items():
        pg.reset_pose(rig)
        fn(rig, 1.0)
        bpy.context.view_layer.update()
        hits = len(BVHTree.FromPolygons(eval_verts(body), T_body).overlap(_bvh_of(ob)))
        print("  pose %-10s cruces piel: %d" % (lab, hits))

    pg.reset_pose(rig)
    kb = body.data.shape_keys.key_blocks
    check_keys = [kn for kn in list(pv.KEYS_FACE) + ["Madura_Cara", "Weight_Heavy", "Muscle_High"] if kn in kb]
    for kn in check_keys:
        kb[kn].value = 1.0
        bpy.context.view_layer.update()
        hits = len(BVHTree.FromPolygons(eval_verts(body), T_body).overlap(_bvh_of(ob)))
        print("  clave %-13s cruces piel: %d" % (kn, hits))
        kb[kn].value = 0.0
    bpy.context.view_layer.update()

    # Gap to skin measurement (sombrero_mago style)
    tree_skin = BVHTree.FromPolygons(eval_verts(body), T_body)
    W_ob = np.array([tuple(ob.matrix_world @ v.co) for v in ob.data.vertices])
    if "frame" in info:
        hf = info["frame"]
        h_loc = hf.to_hat(W_ob)
        if k == 0:
            band_i = [i for i in range(len(W_ob)) if abs(h_loc[i, 2] - VINCHA_ARCH * math.cos(math.atan2(h_loc[i, 0], -h_loc[i, 1]))) < 0.015]
        elif k == 1:
            band_i = [i for i in range(len(W_ob)) if abs(h_loc[i, 2]) < 0.015 and np.hypot(h_loc[i, 0], h_loc[i, 1]) < hf.R(math.atan2(h_loc[i, 0], -h_loc[i, 1])) + 0.005]
        else:
            band_i = [i for i in range(len(W_ob)) if abs(h_loc[i, 2]) < 0.014 and np.hypot(h_loc[i, 0], h_loc[i, 1]) < hf.R(math.atan2(h_loc[i, 0], -h_loc[i, 1])) + 0.014]
        pts = W_ob[band_i] if band_i else W_ob
    else:
        pts = W_ob[W_ob[:, 2] > 1.44]
    dists = np.array([tree_skin.find_nearest(Vector(p))[3] for p in pts])
    print("  hueco a la piel: %.1f a %.1f mm (mediana %.1f mm, p90 %.1f mm, %d pts)" % (
        dists.min() * 1000.0, dists.max() * 1000.0, np.median(dists) * 1000.0,
        np.percentile(dists, 90) * 1000.0, len(dists)))
    if np.median(dists) * 1000.0 > GAP_MAX_MM and k != 2:
        print("  AVISO: mediana de hueco > %.1f mm" % GAP_MAX_MM)

    # Check vertex weights (max 4, normalized, Head only except s0 tails)
    vgs = [g.name for g in ob.vertex_groups]
    assert "Head" in vgs and all(len(v.groups) <= 4 and abs(sum(g.weight for g in v.groups) - 1.0) < 1e-3 for v in ob.data.vertices)
    if k != 0:
        assert vgs == ["Head"], vgs


# ------------------------------------------------------------------ sheets & close-ups on archer base outfit

def _remove_leftover_hair():
    turn = bpy.data.objects.get("giro_pelo")
    for o in ([turn] + list(turn.children_recursive)) if turn else []:
        bpy.data.objects.remove(o)
    for o in [o for o in list(bpy.data.objects)
              if o.type == "MESH" and not o.name.startswith("humano_")
              and any(m and "HAIR" in m.name.upper() for m in o.data.materials)]:
        bpy.data.objects.remove(o)


def sheets(seeds_run=SEEDS, px=SHEET_PX, do_measure=False):
    """Load salida/Armaduras/arquera_comun_f.blend, render 4-variant sheet + face close-ups in _tiles_arquera_cabeza."""
    assert os.path.exists(ac.KIT), "Falta el conjunto base: %s" % ac.KIT
    bpy.ops.wm.open_mainfile(filepath=ac.KIT)
    body = bpy.data.objects["humano_f"]
    rig = bpy.data.objects["humano_f_rig"]
    _remove_leftover_hair()

    outfit = [bpy.data.objects.get("arquera_%s_f" % ac.NAMES[s]) for s in ac.SLOTS]
    outfit = [o for o in outfit if o is not None]
    for o in outfit:
        o.hide_render = False
    body.hide_render = False
    vm.hide_bra(body)
    pp.review_light()

    sc = bpy.context.scene
    sc.view_settings.exposure = -0.62
    sc.render.resolution_percentage = round(px / 420.0 * 100.0)
    H = 1.70

    pg.reset_pose(rig)
    cl.set_keys([body] + outfit, {})
    bpy.context.view_layer.update()

    head = Head(body, rig)
    wig = ac._wear_hair(body, rig)
    hair_co = [[c for v in o.data.vertices for c in v.co] for o in wig.meshes]

    os.makedirs(TILES, exist_ok=True)
    os.makedirs(ac.SHEET_DIR, exist_ok=True)
    garments = [body] + outfit

    for k in seeds_run:
        pg.reset_pose(rig)
        cl.set_keys([body] + outfit, {})
        for o, co in zip(wig.meshes, hair_co):
            o.data.vertices.foreach_set("co", co)
            o.data.update()
        bpy.context.view_layer.update()

        ob, info = build(k, body, rig, head=head)
        moved, before, after = tuck_hair(wig.meshes, ob, info, head, k, garments=garments)
        print("PELO s%d (%s): %d vertices movidos, cruces %d -> %d" % (k, VARIANTS[k], moved, before, after))

        if do_measure:
            measure(body, rig, ob, info, head, k)

        cl.set_keys([body] + outfit, gu.BODY["b35"])
        pg.reset_pose(rig)
        gu.poses()["abajo"](rig, 1.0)
        bpy.context.view_layer.update()

        tag = "s%d %s" % (k, VARIANTS[k])
        for v_lbl, v_tag, rz in (("frente", "frente", 0), ("tres cuartos", "34", -35), ("espalda", "espalda", 180)):
            ap.tile(rig, rz, "%s: %s" % (tag, v_lbl),
                    os.path.join(TILES, "s%d_%s.png" % (k, v_tag)),
                    FULL_PIVOT * H, FULL_ORTHO * H)

        for c_tag, rz, ortho in (("frente", 0, FACE_ORTHO), ("34", -35, FACE_ORTHO),
                                 ("perfil", -90, FACE_ORTHO), ("espalda", 180, FACE_ORTHO_BACK)):
            ap.tile(rig, rz, "%s: %s" % (tag, c_tag),
                    os.path.join(TILES, "c_s%d_%s.png" % (k, c_tag)),
                    FACE_PIVOT * H, ortho * H)

        me = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        bpy.data.meshes.remove(me)
        sys.stdout.flush()

    wig.remove()
    cl.set_keys([body] + outfit, {})
    pg.reset_pose(rig)

    rows = [
        [os.path.join(TILES, "s%d_%s.png" % (k, v_tag)) for v_tag in ("frente", "34", "espalda")]
        for k in SEEDS
    ]
    if all(os.path.exists(p) for row in rows for p in row):
        pg.stitch(rows, SHEET_OUT)
        print("hoja ->", SHEET_OUT)


# ------------------------------------------------------------------ export FBX & 2K maps

def export_maps():
    """Export `arquera_madera` 2K maps (and base arquera maps if absent) to Juego/Assets/Resources/Armaduras/texturas."""
    tex = os.path.join(ac.GAME, "texturas")
    os.makedirs(pp.MAPS, exist_ok=True)
    os.makedirs(tex, exist_ok=True)
    if not os.path.exists(os.path.join(tex, "%s_base.png" % MAT_NAMES[HOJA])):
        ac.export_maps()
    M = mats()
    wood_mat = M[WOOD]
    for q, path in gr.maps_of(wood_mat).items():
        shutil.copyfile(bpy.path.abspath(path), os.path.join(tex, "%s_%s.png" % (MAT_NAMES[WOOD], q)))
    print("MAPA %s -> %s" % (MAT_NAMES[WOOD], tex))


def export(seeds_run=SEEDS):
    """Export each variant arquera_cabeza_s<k>_f.fbx (one skinned mesh, verified) and arquera_madera 2K maps."""
    import gotica_casco as gc
    os.makedirs(ap.OUT, exist_ok=True)
    os.makedirs(ac.GAME, exist_ok=True)

    for k in seeds_run:
        body, rig = pg.open_sex("f")
        ob, _ = build(k, body, rig)
        name = "arquera_cabeza_s%d_f" % k
        ob.name = ob.data.name = name
        for o in [o for o in list(bpy.data.objects) if o.type == "MESH" and o != ob]:
            bpy.data.objects.remove(o)

        me = ob.data
        ac.drop_unused_materials(ob)
        names = [_plain_mat_name(m.name) for m in me.materials]
        assert len(set(names)) == len(names) and all(n.startswith("arquera_") for n in names), names
        for m in bpy.data.materials:
            m.name = "vieja_" + m.name
        for i, n in enumerate(names):
            me.materials[i] = bpy.data.materials.new(n)
        me.update()
        me.calc_loop_triangles()
        tris = len(me.loop_triangles)
        print("EXPORTADO %s: %d triangulos, %d vertices, materiales %s" % (
            name, tris, len(me.vertices), names))

        fbx = os.path.join(ap.OUT, name + ".fbx")
        gc.export(rig, [ob], fbx)
        ap.verify(fbx, [name])
        o2 = bpy.data.objects[name]
        o2.data.calc_loop_triangles()
        assert len(o2.data.loop_triangles) == tris, (name, len(o2.data.loop_triangles), tris)
        shutil.copyfile(fbx, os.path.join(ac.GAME, name + ".fbx"))

    pg.open_sex("f")
    export_maps()


# ------------------------------------------------------------------ driver

def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    px = next((int(a[3:]) for a in args if a.startswith("px=")), SHEET_PX)
    seed_arg = next((int(a[5:]) % len(SEEDS) for a in args if a.startswith("seed=")), None)
    seeds_run = (seed_arg,) if seed_arg is not None else SEEDS
    do_measure = "medir" in args

    if "mapas" in args:
        pg.open_sex("f")
        export_maps()
        return

    if "export" in args:
        export(seeds_run)
        return

    if "nosheet" not in args:
        sheets(seeds_run, px=px, do_measure=do_measure)

    # Build & save standalone .blend (base s0 when all seeds requested, or requested seed=k)
    save_k = 0 if seed_arg is None else seed_arg
    body, rig = pg.open_sex("f")
    head = Head(body, rig)
    ob, info = build(save_k, body, rig, head=head)
    if do_measure and "nosheet" in args:
        measure(body, rig, ob, info, head, save_k)
    os.makedirs(ap.OUT, exist_ok=True)
    blend_path = os.path.join(ap.OUT, "arquera_cabeza_f.blend" if seed_arg is None else "arquera_cabeza_s%d_f.blend" % save_k)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print("guardado ->", blend_path)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
