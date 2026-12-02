"""One-piece swimsuits as thin 3D cloth (author, 2026-11-25, option A: «tela finita, muy finita, que esté pegada a la piel
y que actúe con las lógicas de la tela»). Painted on the skin they followed every curve of the body; this cloth bridges
the cleft of the buttocks, the cleavage and under the bust, and reads taut.

    blender --background --factory-startup --python banador_f.py [-- escolar|escolar_antiguo|escolar_blanco ... nosheet save export]

The cut is the painted one (AnimeToon `UnderShapeSdf`, Suit branch, with the UnderwearCatalog numbers), so the 3D piece
and its painted fallback match. Steps, for the basis and again for every body shape key (same topology, so each run is
the key: the bust chain, nipples and creator keys all come "by the cloth's fall"):
1. the skin triangles clipped to the cut (each garment vertex is a fixed mix of skin vertices), split once;
2. EASE over the skin along its normal;
3. lift: each torso section's convex hull (the cloth spans the cleavage and the cleft), then a vertical closing with a
   disc of BRIDGE_V per column (the cloth spans the fold under the bust, not the waist), faded out at the crotch and
   above the neckline (the straps lie on the skin);
4. a few rounds of relaxing where it was lifted (the walls of the cleft pile up on the bridge), then never under the
   skin.
One layer of cloth with a hem wall down to the skin at every opening. Weights: the skin's, mixed the same way.
Out: salida/Armaduras/<name>.blend/.fbx, docs/galeria/personajes/<name>.png.
"""
import math
import os
import sys
import types

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import armadura_peto_placas as pp  # noqa: E402  (AXIS, pbr_mat, world_uv, review_light)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, verify)
import armadura_tela as at  # noqa: E402  (DECOR_BORDE)
import femenina_peto as fp  # noqa: E402  (arms_down)
import femenina_venda as fvd  # noqa: E402  (hull_radius)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402  (base_image, raster, grow, blur, skin_fill)

RARITY = "Comun"
EASE = 0.0010        # m over the skin (author: 0.5-1 mm; with 0.7 the skin came through by 0.1-0.3 mm in 7 spots in T)
HEM = 0.0004         # m the band along every opening stands out more (a sewn hem)
HEM_W = 0.007        # m width of that band
BRIDGE_V = 0.07      # m: disc of the vertical closing (under-bust fold and gluteal fold bridged, the waist not)
LIFT_Z = (0.03, 0.09)    # m over the crotch: hull lift off at the first height, full at the second
LIFT_TOP = 0.03      # m over the nipple line the lift fades out by LIFT_TOP more (straps lie on the skin)
FACE_EASE = 0.0007    # m: the middle of every cloth triangle stays this far over the skin
FACE_ROUNDS = 4
UNFOLD_DOT = 0.5     # neighbour triangles' normals closer than this (60 degrees) are a crease to smooth
UNFOLD_ROUNDS = 12   # (tela_base's basis angle on the bridge, tried here, folded a seam where the bridge meets the
                     # bust at bar 100: 283 pairs; without it, 0-1)
SMOOTH = 4           # rounds of neighbour mean over the whole cloth before it is put back over the skin
RELAX = 50           # rounds of neighbour mean of the lifted cloth's surface parameters (relax_on_surface)
RELAX_FROM = 0.0005  # m of lift
BRIDGE_FROM = 0.003  # m of lift: cloth smoothed as a taut bridge
BRIDGE_SMOOTH = 30   # rounds of it
RELAX_RINGS = 6      # rings of cloth round the lifted part that spread with it (2: a seam of folds under the bust)
ARM_X = 0.16         # |x| past this is arm (T pose)
NT, DZ = 180, 0.004  # hull map: angles, row step
WEIGHT_KEYS = ("Bust_Max",)   # body shapes the weights are taken on (skin under the cloth there; arms down, skin through:
                              # source skin 12/145 spots at bust 0/100, mean of basis+35+75+max 0/31, max alone 4/0)
BORDER_SMOOTH = 12   # rounds along the openings
BORDER_RINGS = 3     # rings of cloth next to them that follow
SNAP_T = 0.25        # a cut crossing an edge this close to a vertex moves onto the vertex (no slivers)
CUT_MARGIN = 0.015   # m: first cut this much wider on the skin, the true cut on the split cloth (the competition suit's
                     # 12 mm straps vanished between 2 cm skin triangles)
HOLE_MAX = 40        # vertices: bigger outside islands are meant (the 2 cm gap between the corset and its briefs)
CUT_REFINE = 0.012   # m: cloth triangles this close to the cut are split once more first (the racerback's diagonal 12 mm
                     # straps crossed 1.5 cm triangles between their corners and broke into bits)
MIN_KEY = 1e-4       # m: body keys that move the cloth less than this are left out
LIMB = ("UpperArm", "LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")
LEG = ("UpperLeg", "LowerLeg", "Foot", "Toes")

# AnimeToon constants (Suit branch)
BACK_SPAN, SLOPE_EPS, SCOOP_LIFT, ARMHOLE_DROP = 0.03, 0.001, 0.03, 0.02
SLINGSHOT_ARMHOLE_MAX, SLINGSHOT_ATTACH, RACER_BACK_S = 0.20, 0.08, 0.025
# AnimeToon constants (Corset branch, lace trim): sweetheart dip and its width, back lacing slit half width, cord pitch
# and half width, scalloped edge pitch and depth
CORSET_DIP, CORSET_DIP_W, LACE_HALF, LACE_PITCH, LACE_CORD = 0.016, 0.04, 0.018, 0.022, 0.0014
SCALLOP_PITCH, SCALLOP_DEPTH = 0.018, 0.005
LACE_UP = 0.0012     # m the cords stand over the cloth line between their ends (over the spine's groove)
LACE_SEG = 6         # points along each straight cord segment
# HumanBody.Underwear metrics
CROTCH_MID, HIP_H, HIP_SLAB = 0.05, 0.08, 0.03

SCHOOL_NAVY = (0.09, 0.12, 0.26)
KNIT = dict(src="rough_linen", rep=14.0, nor=0.9, mix=0.45, grain=2.5, rough=(0.62, 0.86))   # fine swimsuit knit, 2k (0.42-0.68 read as blotchy wet latex in Unity)
NYLON = dict(KNIT, grain=1.8, rough=(0.55, 0.80))     # smoother, a little more sheen (UnderFabric.Nylon)
SATIN = dict(src="crepe_satin", rep=3.0, nor=0.8, mix=0.25, rough=(0.58, 0.78))   # the skirts' raso scan; their 0.22-0.45
                                                                                    # read as black latex on the body, 0.42-0.62 still did in URP
# UnderwearCatalog numbers (School*)
SCHOOL = dict(side=0.09, gus=(0.26, 0.42), taper=(0.60, 1.00), curve=(1.50, 1.20), neck=(0.08, 0.02), arm_u=0.80,
              strap_w=0.028, strap_off=0.0)
TAG_UP = 0.0008      # m the patch stands over the cloth it is laid on
TAG_NU, TAG_NV = 21, 10     # patch grid
TAG_BORDER = 0.002   # m: the patch's stitched border ring (AnimeToon UNDER_NAMETAG_BORDER)
TAG_BORDER_DARK = 0.22   # its darkening on the white suit, where white on white would not read (UNDER_NAMETAG_BORDER_DARK)
TAG_NECK = 0.008     # m the patch's top stays under the front neckline
TAG_MIN_SCALE = 0.5
TAG = dict(w=0.10, h=0.045, dz=0.035, col=(0.93, 0.93, 0.94))    # name patch: size, centre over the nipple line
TRIM_REFINE = (0.006, 2)   # m round the trim's inner line, rounds: refined there first (a 7 mm trim cut across 1 cm
#                            back triangles zigzagged by a few mm: the competition suit's back edge read torn)
TRIM_SNAP = 0.1      # the trim line is cut into the cloth: barely any snapping (its edge reads)
# UnderwearCatalog numbers: Bañador entero (16), de competición (17, racerback), slingshot (18)
ENTERO = dict(side=0.12, gus=(0.24, 0.36), taper=(0.50, 0.90), curve=(1.40, 1.10), neck=(0.05, -0.10), arm_u=0.76,
              strap_w=0.022, strap_off=0.005)
COMP = dict(side=0.16, gus=(0.22, 0.30), taper=(0.50, 0.70), curve=(1.10, 0.90), neck=(0.08, -0.04), arm_u=0.72,
            strap_w=0.012, strap_off=0.0, halter=True)
# Corsé (13) and bustier (14): Lace briefs + the Corset top (UnderwearCatalog)
CORSET = dict(side=0.12, gus=(0.22, 0.30), taper=(0.50, 0.70), curve=(1.40, 1.10), waist=(0.12, 0.14), low=0.14,
              cup_r=0.078, cup_lo=0.85, cup_up=0.80, cup_depth=0.11, strap_w=0.010, strap_off=0.0, scallop=True)
BUSTIER = dict(CORSET, low=0.21, cup_up=0.78, strap_w=0.0)
SLING = dict(side=0.34, gus=(0.20, 0.06), taper=(0.0, 0.10), curve=(0.60, 0.32), neck=(-0.24, -0.24), arm_u=0.06,
             strap_w=0.048, strap_off=0.0)
# old school suit's front flap (UnderwearCatalog SchoolFlapHeight): band over the seam, how far its hanging edge stands out,
# how deep its top and sides sink under the cloth, from where (share of the band) it sinks, the side fade (share of angle)
FLAP = dict(span=0.045, up=0.0025, sink=0.0, ramp=0.3, side=0.88)
FLAP_NU, FLAP_NV = 81, 10    # flap grid (a clean grid: the cloth's own triangles clipped on the seam left slivers whose
                             # normals drew light teeth along the edge)
SUITS = {
    "escolar": dict(name="banador_escolar_f", mat="banador_azul", cut=SCHOOL, col=SCHOOL_NAVY, tag=True, flap=None),
    "escolar_antiguo": dict(name="banador_escolar_antiguo_f", mat="banador_azul", cut=SCHOOL, col=SCHOOL_NAVY, tag=True,
                            flap=0.07),
    "escolar_blanco": dict(name="banador_escolar_blanco_f", mat="banador_blanco", cut=SCHOOL, col=(0.93, 0.93, 0.94),
                           tag=True, tag_border=True, flap=None),
    "entero": dict(name="banador_entero_f", mat="banador_marino", cut=ENTERO, col=(0.11, 0.15, 0.30), fabric=NYLON),
    # trims: ThinElasticWidth in CottonWhite; MicroCordWidth in the main colour lightened 0.14 toward white (HumanBody)
    "competicion": dict(name="banador_competicion_f", mat="banador_real", cut=COMP, col=(0.14, 0.34, 0.76), fabric=NYLON,
                        trim=dict(w=0.007, col=(0.93, 0.93, 0.94), mat="banador_ribete_blanco")),
    "slingshot": dict(name="banador_slingshot_f", mat="banador_rojo", cut=SLING, col=(0.68, 0.10, 0.16), fabric=NYLON,
                      trim=dict(w=0.004, col=(0.725, 0.226, 0.278), mat="banador_ribete_rojo")),
    # lace trim (LaceTrimWidth) in the main colour lightened 0.14 toward white; the cords take the trim colour too
    "corse": dict(name="corse_f", mat="corse_negro", cut=CORSET, col=(0.075, 0.075, 0.085), fabric=SATIN, corset=True,
                  trim=dict(w=0.018, col=(0.204, 0.204, 0.213), mat="corse_ribete_negro")),
    "bustier": dict(name="bustier_f", mat="corse_vino", cut=BUSTIER, col=(0.42, 0.07, 0.13), fabric=SATIN, corset=True,
                    trim=dict(w=0.018, col=(0.501, 0.200, 0.252), mat="corse_ribete_vino")),
}


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ the body and its cut

class Skin:
    """humano_f's body skin: welded vertex indices (VRoid splits them at UV seams), triangles, weights."""

    def __init__(self, body):
        me = body.data
        skin = next(i for i, m in enumerate(me.materials) if m and m.name.split(".")[0].endswith("Body_00_SKIN"))
        me.calc_loop_triangles()
        T = np.array([t.vertices[:] for t in me.loop_triangles if t.material_index == skin])
        P = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
        kd = KDTree(len(P))
        for i, p in enumerate(P):
            kd.insert(p, i)
        kd.balance()
        canon = np.arange(len(P))
        for i in np.unique(T):
            canon[i] = min(j for _, j, _ in kd.find_range(P[i], 1e-5))
        T = canon[T]
        self.T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
        self.P0 = P
        self.used = np.unique(self.T)
        gi = {g.index: g.name for g in body.vertex_groups}
        self.groups = [g.name for g in body.vertex_groups]
        self.Wb = np.zeros((len(P), len(self.groups)), np.float32)
        for v in me.vertices:
            for g in v.groups:
                self.Wb[v.index, g.group] = g.weight
        part = lambda names: self.Wb[:, [i for i, n in gi.items() if any(k in n for k in names)]].sum(1)  # noqa: E731
        self.wleg, self.warm = part(LEG), part(LIMB)
        E = set()
        for a, b, c in self.T:
            E |= {(min(a, b), max(a, b)), (min(b, c), max(b, c)), (min(a, c), max(a, c))}
        self.E = np.array(sorted(E))


def metrics(skin, rig):
    """HumanBody.MeasureUnderwearMetrics on the basis: crotch height, hip centre forward, hip half width, neck, nipple."""
    P, u = skin.P0, skin.used
    torso = np.zeros(len(P), bool)
    torso[u] = (skin.wleg[u] < 0.5) & (skin.warm[u] < 0.5)
    f = -P[:, 1]
    mid = torso & (np.abs(P[:, 0]) <= CROTCH_MID)
    crotch = P[mid, 2].min()
    slab = np.zeros(len(P), bool)
    slab[u] = (np.abs(P[u, 2] - crotch - HIP_H) < HIP_SLAB) & (skin.warm[u] < 0.5)
    hipw = 0.5 * (P[slab, 0].max() - P[slab, 0].min())
    hipf = 0.5 * (f[slab].max() + f[slab].min())
    neck = rig.data.bones["Neck"].head_local.z - crotch
    pos = (P[:, 2] - crotch) / neck
    nip = []
    for side in (-1, 1):
        m = torso & (pos > 0.45) & (pos < 0.85) & (P[:, 0] * side > 0.03)
        i = np.where(m)[0][np.argmax(f[m])]
        nip.append(i)
    nipS = np.abs(P[nip, 0]).mean()
    nipH = P[nip, 2].mean() - crotch
    nipF = f[nip].mean() - hipf
    M = dict(crotch=crotch, hipf=hipf, hipw=hipw, neck=neck, nipS=nipS, nipH=nipH, nipF=nipF)
    print("medidas: " + ", ".join("%s %.3f" % kv for kv in M.items()))
    return M


def leg_sdf(a, h, bt, hw, S):
    """AnimeToon UnderBottomLegSdf (no leg drop): > 0 above the leg opening (m)."""
    lerp = lambda x, y: x + (y - x) * bt  # noqa: E731
    gus = np.clip(lerp(*S["gus"]) + np.maximum(h, 0) * lerp(*S["taper"]), 0.01, 0.95)
    cur = np.maximum(lerp(*S["curve"]), 0.05)

    def edge(u):
        t = np.clip((u - gus) / np.maximum(1 - gus, 1e-4), 0, 1)
        return S["side"] * np.where(t > 1e-6, t ** cur, 0.0)
    u0 = a / hw
    e0, e1 = edge(u0), edge((a + SLOPE_EPS) / hw)
    slope = (e1 - e0) / SLOPE_EPS
    dleg = (h - e0) / np.sqrt(1 + slope ** 2)
    inner = (u0 <= gus) & (h > 0)
    ht = np.clip(h / S["side"], 0, 1)
    uat = gus + (1 - gus) * np.where(ht > 1e-6, ht ** (1 / cur), 0.0)
    return np.where(inner, np.minimum(h, (uat - u0) * hw), dleg)


def corset_sdf(P, M, S):
    """AnimeToon UnderShapeSdf, Corset branch, with its briefs, the back lacing slit and the lace trim's scallops: > 0
    inside the cut (m)."""
    a = np.abs(P[:, 0])
    h = P[:, 2] - M["crotch"]
    f = -P[:, 1] - M["hipf"]
    bt = smoothstep(-BACK_SPAN, BACK_SPAN, -f)
    lerp = lambda x, y: x + (y - x) * bt  # noqa: E731
    dbottom = np.minimum(leg_sdf(a, h, bt, M["hipw"], S), lerp(*S["waist"]) - h)
    rx, dh, ds = S["cup_r"], h - M["nipH"], a - M["nipS"]
    ry = rx * np.where(dh >= 0, S["cup_up"], S["cup_lo"])
    ell = np.hypot(ds / rx, dh / ry)
    g = np.hypot(ds / rx ** 2, dh / ry ** 2)
    dcup = np.where(ell > 0.05, (1 - ell) / np.maximum(g, 1e-4), np.minimum(rx, ry))
    dcup = np.minimum(dcup, f - (M["nipF"] - S["cup_depth"]))
    top = M["nipH"] + rx * S["cup_up"] * 0.15 - (1 - bt) * CORSET_DIP * np.exp(-(a / CORSET_DIP_W) ** 2)
    dband = np.minimum(h - S["low"], top - h)
    dtop = np.maximum(dband, dcup)
    if S["strap_w"] > 0:
        fa = M["nipH"] + rx * S["cup_up"] * 0.45
        dtop = np.maximum(dtop, np.minimum(0.5 * S["strap_w"] - np.abs(a - M["nipS"] - S["strap_off"]), h - lerp(fa, top - 0.02)))
    slit = (f < 0) & (h > S["low"] + 0.01)
    dtop = np.where(slit, np.minimum(dtop, a - LACE_HALF), dtop)
    return np.maximum(dbottom, dtop) + scallop(P, M, S)


def scallop(P, M, S):
    """The lace trim's scalloped edge (AnimeToon dOuter): lobes pushed out past the cut (m), 0 without lace."""
    if not S.get("scallop"):
        return np.zeros(len(P))
    f = -P[:, 1] - M["hipf"]
    arc = np.arctan2(np.abs(P[:, 0]), f) * M["hipw"] + (P[:, 2] - M["crotch"]) * 0.6
    x = np.mod(arc / SCALLOP_PITCH, 1.0) * 2 - 1
    return np.sqrt(np.maximum(0, 1 - x * x)) * SCALLOP_DEPTH


def suit_sdf(P, M, S):
    """AnimeToon UnderShapeSdf, Suit branch, with UnderStrapSdf's slingshot and racerback (halter) straps: > 0 inside
    the cut (m)."""
    a = np.abs(P[:, 0])
    h = P[:, 2] - M["crotch"]
    f = -P[:, 1] - M["hipf"]
    bt = smoothstep(-BACK_SPAN, BACK_SPAN, -f)
    lerp = lambda x, y: x + (y - x) * bt  # noqa: E731
    hw = M["hipw"]
    dleg = leg_sdf(a, h, bt, hw, S)
    strap_s = M["nipS"] + S["strap_off"]
    sling = S["arm_u"] < SLINGSHOT_ARMHOLE_MAX
    scoop = 0.0 if sling else SCOOP_LIFT * np.clip(a / max(strap_s, 0.05), 0, 1) ** 2
    dneck = M["nipH"] + lerp(*S["neck"]) + scoop - h
    darm = np.maximum(S["arm_u"] * hw - a, M["nipH"] - ARMHOLE_DROP - h)
    dbody = np.minimum(dleg, np.minimum(dneck, darm))
    fa = SLINGSHOT_ATTACH if sling else min(M["nipH"] + S["neck"][0], M["nipH"] - 0.01)
    ba = SLINGSHOT_ATTACH if sling else min(M["nipH"] + S["neck"][1], M["nipH"] - 0.01)
    ss, cos = strap_s, 1.0
    if sling:       # from the crotch V up over the nipples
        crotch_s = lerp(*S["gus"]) * hw * 0.5
        dy = max(M["nipH"], 0.1)
        ss = crotch_s + (strap_s - crotch_s) * np.clip(h / dy, 0, 1)
        cos = np.where(h < M["nipH"], dy / np.sqrt((strap_s - crotch_s) ** 2 + dy * dy), 1.0)
    elif S.get("halter"):   # racerback: on the back the straps run in to RACER_BACK_S
        dy = max(M["neck"] - ba, 0.05)
        back_s = strap_s + (RACER_BACK_S - strap_s) * np.clip((M["neck"] - h) / dy, 0, 1)
        ss = lerp(strap_s, back_s)
        dx = (RACER_BACK_S - strap_s) * bt
        cos = dy / np.sqrt(dx * dx + dy * dy)
    dstrap = np.minimum((0.5 * S["strap_w"] - np.abs(a - ss)) * cos, h - lerp(fa, ba))
    return np.maximum(dbody, dstrap)


# ------------------------------------------------------------------ garment topology: skin clipped to the cut

def clip(skin, d):
    """Garment triangles as rows of a skin mix: returns (W rows as {skin vertex: share}, triangles)."""
    d = d.copy()
    for _ in range(3):     # snap cut crossings near a vertex onto it
        for a, b in skin.E:
            if (d[a] > 0) != (d[b] > 0) and d[a] != 0 and d[b] != 0:
                t = d[a] / (d[a] - d[b])
                if t < SNAP_T:
                    d[a] = 0.0
                elif t > 1 - SNAP_T:
                    d[b] = 0.0
    rows, idx = [], {}

    def vid(key, row):
        if key not in idx:
            idx[key] = len(rows)
            rows.append(row)
        return idx[key]

    tris = []
    for tri in skin.T:
        if not any(d[v] > 0 for v in tri):
            continue
        poly = []
        for k in range(3):
            a, b = tri[k], tri[(k + 1) % 3]
            if d[a] >= 0:
                poly.append(vid(("v", a), {a: 1.0}))
            if (d[a] > 0 and d[b] < 0) or (d[a] < 0 and d[b] > 0):
                t = d[a] / (d[a] - d[b])
                key = ("e", min(a, b), max(a, b))
                poly.append(vid(key, {a: 1 - t, b: t}))
        poly = [p for i, p in enumerate(poly) if p != poly[i - 1]]
        for k in range(1, len(poly) - 1):
            if len({poly[0], poly[k], poly[k + 1]}) == 3:
                tris.append((poly[0], poly[k], poly[k + 1]))
    return rows, np.array(tris)


def split(rows, tris):
    """Each triangle into four (midpoints mix the rows): cloth vertices every ~7 mm."""
    rows = list(rows)
    mids, out = {}, []

    def mid(a, b):
        k = (min(a, b), max(a, b))
        if k not in mids:
            r = {}
            for s, w in list(rows[a].items()) + list(rows[b].items()):
                r[s] = r.get(s, 0.0) + 0.5 * w
            mids[k] = len(rows)
            rows.append(r)
        return mids[k]
    for a, b, c in tris:
        ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
        out += [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]
    return rows, np.array(out)


def refine(rows, tris, mark):
    """Split the marked triangles into four and their neighbours into two or three along the shared split edges (no
    cracks). Midpoints mix the rows, like split()."""
    rows = list(rows)
    mids = {}

    def mid(a, b):
        k = (min(a, b), max(a, b))
        if k not in mids:
            r = {}
            for s_, w in list(rows[a].items()) + list(rows[b].items()):
                r[s_] = r.get(s_, 0.0) + 0.5 * w
            mids[k] = len(rows)
            rows.append(r)
        return mids[k]
    cut = {(min(e), max(e)) for t in tris[mark] for e in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0]))}
    out = []
    for t in tris:
        a, b, c = t
        on = [(min(x, y), max(x, y)) in cut for x, y in ((a, b), (b, c), (c, a))]
        n = sum(on)
        if n == 0:
            out.append((a, b, c))
        elif n == 3:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            out += [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]
        else:
            k = on.index(True) if n == 1 else on.index(False)
            a, b, c = (t[k], t[(k + 1) % 3], t[(k + 2) % 3])
            if n == 1:          # a-b split
                m = mid(a, b)
                out += [(a, m, c), (m, b, c)]
            else:               # a-b whole, b-c and c-a split
                m1, m2 = mid(b, c), mid(c, a)
                out += [(a, b, m1), (a, m1, m2), (m2, m1, c)]
    return rows, np.array(out)


def edges_of(tris):
    return np.array(sorted({(min(a, b), max(a, b)) for t in tris for a, b in ((t[0], t[1]), (t[1], t[2]), (t[0], t[2]))}))


def compose(rows2, rows):
    """Rows over rows -> rows over the skin."""
    out = []
    for r in rows2:
        o = {}
        for k, w in r.items():
            for j, v in rows[k].items():
                o[j] = o.get(j, 0.0) + w * v
        out.append(o)
    return out


def fill_holes(tris, d):
    """Outside islands that do not reach the mesh's edge are filled (d set inside): the armhole's level corner cut a
    hole in the side of the bust once the cut was fine enough to see it."""
    cnt = {}
    for a, b, c in tris:
        for e in ((a, b), (b, c), (c, a)):
            k = (min(e), max(e))
            cnt[k] = cnt.get(k, 0) + 1
    edge = np.zeros(len(d), bool)
    for (a, b), c in cnt.items():
        if c == 1:
            edge[a] = edge[b] = True
    nb = [[] for _ in d]
    for a, b in cnt:
        if d[a] <= 0 and d[b] <= 0:
            nb[a].append(b)
            nb[b].append(a)
    seen = np.zeros(len(d), bool)
    d = d.copy()
    filled = 0
    for v in np.where((d <= 0) & np.isin(np.arange(len(d)), tris))[0]:
        if seen[v]:
            continue
        comp, stack = [], [v]
        seen[v] = True
        while stack:
            u = stack.pop()
            comp.append(u)
            for w in nb[u]:
                if not seen[w]:
                    seen[w] = True
                    stack.append(w)
        if not edge[comp].any() and len(comp) <= HOLE_MAX:
            d[comp] = 1e-3
            filled += len(comp)
    if filled:
        print("agujeros rellenados: %d vertices" % filled)
    return d


def border_dist(G, tris):
    """Distance from each vertex to the mesh's open edges (segments): the trim follows the smoothed border at an even
    width (the paint's distance left islands round a filled hole and wobbled along the neckline)."""
    cnt = {}
    for a, b, c in tris:
        for e in ((a, b), (b, c), (c, a)):
            k = (min(e), max(e))
            cnt[k] = cnt.get(k, 0) + 1
    hem = [k for k, c in cnt.items() if c == 1]
    segs = {}
    for a, b in hem:
        segs.setdefault(a, []).append((a, b))
        segs.setdefault(b, []).append((a, b))
    bv = list(segs)
    kd = KDTree(len(bv))
    for i, v in enumerate(bv):
        kd.insert(G[v], i)
    kd.balance()
    out = np.zeros(len(G))
    for i, g in enumerate(G):
        best = 1.0
        for _, j, _ in kd.find_n(g, 4):
            for a, b in segs[bv[j]]:
                e = G[b] - G[a]
                t = np.clip((g - G[a]) @ e / max(e @ e, 1e-12), 0, 1)
                best = min(best, np.linalg.norm(g - G[a] - t * e))
        out[i] = best
    return out


def slice_iso(tris, s_):
    """Cut the triangles along s_ = 0 keeping both sides: rows over the vertices, triangles, and which lie on s_ < 0."""
    s_ = s_.copy()
    for a, b in edges_of(tris):
        if s_[a] * s_[b] < 0:
            t = s_[a] / (s_[a] - s_[b])
            if t < TRIM_SNAP:
                s_[a] = 0.0
            elif t > 1 - TRIM_SNAP:
                s_[b] = 0.0
    rows, idx = [], {}

    def vid(key, row):
        if key not in idx:
            idx[key] = len(rows)
            rows.append(row)
        return idx[key]
    out, low = [], []
    for tri in tris:
        pos, neg = [], []
        for k in range(3):
            a, b = tri[k], tri[(k + 1) % 3]
            if s_[a] >= 0:
                pos.append(vid(("v", a), {a: 1.0}))
            if s_[a] <= 0:
                neg.append(vid(("v", a), {a: 1.0}))
            if s_[a] * s_[b] < 0:
                t = s_[a] / (s_[a] - s_[b])
                c = vid(("e", min(a, b), max(a, b)), {a: 1 - t, b: t})
                pos.append(c)
                neg.append(c)
        for poly, side in ((pos, False), (neg, True)):
            poly = [q for i, q in enumerate(poly) if q != poly[i - 1]]
            for k in range(1, len(poly) - 1):
                if len({poly[0], poly[k], poly[k + 1]}) == 3:
                    out.append((poly[0], poly[k], poly[k + 1]))
                    low.append(side)
    line = [i for k, i in idx.items() if k[0] == "e" or s_[k[1]] == 0]
    return rows, np.array(out), np.array(low), line


def sparse(rows, n):
    """Rows as dense-index arrays for fast mixing: (vertex index, skin index, share)."""
    I, J, V = [], [], []
    for i, r in enumerate(rows):
        for j, w in r.items():
            I.append(i)
            J.append(j)
            V.append(w)
    return np.array(I), np.array(J), np.array(V)


def mix(S, X, n):
    I, J, V = S
    out = np.zeros((n,) + X.shape[1:])
    np.add.at(out, I, X[J] * V.reshape((-1,) + (1,) * (X.ndim - 1)))
    return out


def smooth_border(skin, rows, tris):
    """The cut on 2 cm skin triangles (and the snapping) leaves the openings jagged: relax the border along itself
    and the cloth next to it, then bind each moved vertex again to the skin triangle under it."""
    n = len(rows)
    G = mix(sparse(rows, n), skin.P0, n)
    cnt = {}
    for a, b, c in tris:
        for e in ((a, b), (b, c), (c, a)):
            k = (min(e), max(e))
            cnt[k] = cnt.get(k, 0) + 1
    hem = np.array([k for k, c in cnt.items() if c == 1])
    border = np.zeros(n, bool)
    border[hem.ravel()] = True
    E = np.array([k for k in cnt])
    bi = np.concatenate([hem[:, 0], hem[:, 1]])
    bj = np.concatenate([hem[:, 1], hem[:, 0]])
    ai = np.concatenate([E[:, 0], E[:, 1]])
    aj = np.concatenate([E[:, 1], E[:, 0]])
    near = border.copy()
    for _ in range(BORDER_RINGS):
        near[aj[near[ai]]] = True
    inner = near & ~border
    bdeg = np.bincount(bi, minlength=n).astype(float)
    adeg = np.bincount(ai, minlength=n).astype(float)
    for _ in range(BORDER_SMOOTH):
        bm = np.stack([np.bincount(bi, G[bj, c], n) for c in range(3)], 1) / np.maximum(bdeg, 1)[:, None]
        G[border] += 0.5 * (bm[border] - G[border])
        am = np.stack([np.bincount(ai, G[aj, c], n) for c in range(3)], 1) / np.maximum(adeg, 1)[:, None]
        G[inner] += 0.5 * (am[inner] - G[inner])
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
    rows = list(rows)
    for i in np.where(near)[0]:
        loc, _, k, _ = bvh.find_nearest(Vector(G[i]))
        tri = skin.T[k]
        a, b, c = (skin.P0[q] for q in tri)
        v0, v1, v2 = b - a, c - a, np.array(loc) - a
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        y = (d11 * d20 - d01 * d21) / den if den > 1e-20 else 0.0
        z = (d00 * d21 - d01 * d20) / den if den > 1e-20 else 0.0
        rows[i] = {int(tri[0]): 1 - y - z, int(tri[1]): y, int(tri[2]): z}
    return rows


# ------------------------------------------------------------------ the cloth for one body shape

class Cloth:
    def __init__(self, skin, M, rows, tris):
        self.skin, self.M, self.T = skin, M, tris
        self.n = len(rows)
        self.S = sparse(rows, self.n)
        nb = [set() for _ in range(self.n)]
        for a, b, c in tris:
            nb[a] |= {b, c}
            nb[b] |= {a, c}
            nb[c] |= {a, b}
        self.nb = [np.array(sorted(s)) for s in nb]
        self.ei = np.concatenate([np.full(len(x), i) for i, x in enumerate(self.nb)])
        self.ej = np.concatenate(self.nb)
        self.deg = np.bincount(self.ei, minlength=self.n).astype(float)
        # open edges: the hem
        cnt = {}
        for a, b, c in tris:
            for e in ((a, b), (b, c), (c, a)):
                k = (min(e), max(e))
                cnt[k] = cnt.get(k, 0) + 1
        self.hem_edges = [k for k, c in cnt.items() if c == 1]
        self.border = np.zeros(self.n, bool)
        self.border[[v for e in self.hem_edges for v in e]] = True
        self.pin = self.border.copy()     # left out of the general smoothing (+ the trim line, which it made wobble)
        keep = np.zeros(len(skin.P0), bool)
        keep[skin.used] = (skin.warm[skin.used] < 0.5) & (skin.wleg[skin.used] < 0.5) & (np.abs(skin.P0[skin.used, 0]) < ARM_X)
        self.keep = keep
        self.ts = np.linspace(-math.pi, math.pi, NT, endpoint=False)
        self.zs = np.arange(M["crotch"], M["crotch"] + M["nipH"] + LIFT_TOP * 2 + 0.06, DZ)

    def hull_map(self, P):
        ax = np.array(pp.AXIS)
        E = self.skin.E[self.keep[self.skin.E[:, 0]] & self.keep[self.skin.E[:, 1]]]
        za, zb = P[E[:, 0], 2], P[E[:, 1], 2]
        R = np.zeros((len(self.zs), NT))
        for i, z in enumerate(self.zs):
            m = ((za - z) * (zb - z) <= 0) & (za != zb)
            if m.sum() < 3:
                continue
            u = (z - za[m]) / (zb[m] - za[m])
            Q = P[E[m, 0], :2] + (P[E[m, 1], :2] - P[E[m, 0], :2]) * u[:, None]
            R[i] = fvd.hull_radius(Q - ax, self.ts)
        R[~np.isfinite(R)] = 0
        self.H = R.copy()    # the section hulls alone: the horizontal bridges (lift_h)
        # vertical closing per column with a disc of BRIDGE_V: dilate then erode in the (z, r) plane
        k = int(BRIDGE_V / DZ)
        off = np.arange(-k, k + 1)
        cap = np.sqrt(np.maximum(BRIDGE_V ** 2 - (off * DZ) ** 2, 0))
        pad = np.pad(R, ((k, k), (0, 0)), mode="edge")
        D = np.max([pad[k + o: k + o + len(R)] + c for o, c in zip(off, cap)], 0)
        padD = np.pad(D, ((k, k), (0, 0)), mode="edge")
        C = np.min([padD[k + o: k + o + len(R)] - c for o, c in zip(off, cap)], 0)
        return np.maximum(C, R)

    def lift_r(self, Rm, G):
        """Lifted radius at each cloth vertex (bilinear on the hull map), and how much of the lift it takes."""
        ax = np.array(pp.AXIS)
        t = np.arctan2(G[:, 0] - ax[0], -(G[:, 1] - ax[1]))
        fi = (t + math.pi) / (2 * math.pi) * NT
        i0 = np.floor(fi).astype(int) % NT
        i1 = (i0 + 1) % NT
        wt = fi - np.floor(fi)
        fz = np.clip((G[:, 2] - self.zs[0]) / DZ, 0, len(self.zs) - 1.001)
        z0 = np.floor(fz).astype(int)
        wz = fz - z0
        r = ((Rm[z0, i0] * (1 - wt) + Rm[z0, i1] * wt) * (1 - wz) + (Rm[z0 + 1, i0] * (1 - wt) + Rm[z0 + 1, i1] * wt) * wz)
        h = G[:, 2] - self.M["crotch"]
        top = self.M["nipH"] + LIFT_TOP
        share = smoothstep(LIFT_Z[0], LIFT_Z[1], h) * (1 - smoothstep(top, top + LIFT_TOP, h))
        return r, share

    def lifted(self, G, Rm):
        """Cloth under the lifted surface goes to its nearest point on it, in the vertical plane of its column (z, r).
        Pushed out level (same z) the underside of a big bust, which goes down and back up into the fold, folded over
        itself on the curtain (429 flipped triangles at bust 100)."""
        ax = np.array(pp.AXIS)
        r_at, share = self.lift_r(Rm, G)
        d = G[:, :2] - ax
        rc = np.linalg.norm(d, axis=1)
        idx = np.where((rc < r_at + EASE) & (share > 0))[0]
        G = G.copy()
        push = np.zeros(len(G))
        if not len(idx):
            return G, push
        t = np.arctan2(d[idx, 0], -d[idx, 1])
        fi = (t + math.pi) / (2 * math.pi) * NT
        i0 = np.floor(fi).astype(int) % NT
        wt = fi - np.floor(fi)
        z = G[idx, 2]
        r = rc[idx]
        k = int(BRIDGE_V / DZ) + 2
        z0 = np.round((z - self.zs[0]) / DZ).astype(int)
        rows = np.clip(z0[:, None] + np.arange(-k, k + 1)[None, :], 0, len(self.zs) - 1)
        tz = np.zeros(len(idx))
        tr = np.zeros(len(idx))
        for col, w in ((i0, 1 - wt), ((i0 + 1) % NT, wt)):
            Az, Ar = self.zs[rows[:, :-1]], Rm[rows[:, :-1], col[:, None]]
            Bz, Br = self.zs[rows[:, 1:]], Rm[rows[:, 1:], col[:, None]]
            ez, er = Bz - Az, Br - Ar
            L = np.maximum(ez * ez + er * er, 1e-12)
            u = np.clip(((z[:, None] - Az) * ez + (r[:, None] - Ar) * er) / L, 0, 1)
            qz, qr = Az + u * ez, Ar + u * er
            j = np.argmin((qz - z[:, None]) ** 2 + (qr - r[:, None]) ** 2, 1)
            tz += w * qz[np.arange(len(idx)), j]
            tr += w * qr[np.arange(len(idx)), j]
        tr += EASE
        sh = share[idx]
        out = tr > r
        nz = z + sh * (tz - z) * out
        nr = r + sh * (tr - r) * out
        G[idx, :2] = ax + np.stack([np.sin(t), -np.cos(t)], 1) * nr[:, None]
        G[idx, 2] = nz
        push[idx] = np.hypot(nz - z, nr - r)
        return G, push

    def lift_h(self, G):
        """Cloth under its section's hull goes straight out to it, level (the bridges between the breasts and over the
        cleft stay taut sheets)."""
        ax = np.array(pp.AXIS)
        r_h, share = self.lift_r(self.H, G)
        d = G[:, :2] - ax
        rc = np.linalg.norm(d, axis=1)
        push = np.maximum(r_h + EASE - rc, 0) * share
        G = G.copy()
        G[:, :2] += d / np.maximum(rc, 1e-9)[:, None] * push[:, None]
        return G

    def relax_on_surface(self, G, idx, Rm):
        """Even out the lifted cloth inside the lifted surface: neighbour means of its parameters (angle round the
        axis, height), then the radius from the surface. A fold-free spread with the unlifted cloth as a fixed rim (3D
        means pushed back level folded the underside of a big bust)."""
        if not len(idx):
            return G
        ax = np.array(pp.AXIS)
        d = G[:, :2] - ax
        r0 = np.linalg.norm(d, axis=1)
        c, s_, z = d[:, 0] / np.maximum(r0, 1e-9), d[:, 1] / np.maximum(r0, 1e-9), G[:, 2].copy()
        for _ in range(RELAX):
            mc = np.bincount(self.ei, c[self.ej], self.n) / self.deg
            ms = np.bincount(self.ei, s_[self.ej], self.n) / self.deg
            mz = np.bincount(self.ei, z[self.ej], self.n) / self.deg
            c[idx] += 0.5 * (mc[idx] - c[idx])
            s_[idx] += 0.5 * (ms[idx] - s_[idx])
            z[idx] += 0.5 * (mz[idx] - z[idx])
            k = np.hypot(c[idx], s_[idx])
            c[idx] /= k
            s_[idx] /= k
        G = G.copy()
        G[idx, 2] = z[idx]
        G[idx, :2] = ax + np.stack([c[idx], s_[idx]], 1) * r0[idx, None]
        r_at, share = self.lift_r(Rm, G)
        r = r0[idx] + share[idx] * (r_at[idx] + EASE - r0[idx])
        G[idx, :2] = ax + np.stack([c[idx], s_[idx]], 1) * r[:, None]
        return G

    def shape(self, P, tree=None):
        """Cloth positions over the body shape P (all body vertices)."""
        skin = self.skin
        tree = tree or BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
        N = vnormals(P, skin.T)
        B = mix(self.S, P, self.n)
        Nn = mix(self.S, N, self.n)
        Nn /= np.maximum(np.linalg.norm(Nn, axis=1), 1e-12)[:, None]
        G = B + Nn * EASE
        Rm = self.hull_map(P)
        G, push = self.lifted(G, Rm)
        moved = push > RELAX_FROM
        for _ in range(RELAX_RINGS):
            moved[self.ej[moved[self.ei]]] = True
        idx = np.where(moved & ~self.border)[0]
        G = self.relax_on_surface(G, idx, Rm)
        # the bridge itself is a taut sheet: plain 3D means over the clearly lifted cloth (the cleavage walls laid on the
        # bust-100 bridge read as vertical light streaks, author 2026-11-27)
        lifted = np.where((push > BRIDGE_FROM) & ~self.border)[0]
        for _ in range(BRIDGE_SMOOTH):
            mean = np.stack([np.bincount(self.ei, G[self.ej, c], self.n) for c in range(3)], 1) / self.deg[:, None]
            G[lifted] += 0.5 * (mean[lifted] - G[lifted])
        G, _ = self.lifted(G, Rm)     # smoothing sagged it into the cleavage: back onto the taut surface
        # taut cloth is smooth: it does not copy the body mesh's poles (dark dots on the belly)
        inner = np.where(~self.pin)[0]
        for _ in range(SMOOTH):
            mean = np.stack([np.bincount(self.ei, G[self.ej, c], self.n) for c in range(3)], 1) / self.deg[:, None]
            G[inner] += 0.5 * (mean[inner] - G[inner])
        # every smoothing sags the bridge into the cleavage (the V and groove under the patch, author 2026-11-27): back
        # out level onto the section hulls after each (the full lift here folded the under-bust curtain: 456 pairs)
        G = self.lift_h(G)
        G = self.out_of_skin(G, P, tree)
        G = self.unfold(G, P, tree)
        G = self.lift_h(G)
        return G, push

    def unfold(self, G, P, tree=None, keep=None, dot=None):
        """Triangle pairs folded over each other or creased sharply (UNFOLD_DOT; the seams where the cloth leaves the big
        bust for the bridge and the curtain read as thin light lines, author 2026-11-27): smooth them and two rings round
        them in 3D, back out level onto the section hulls and over the skin. `keep`: vertices left alone (the patch)."""
        if not hasattr(self, "pairs"):
            E = {}
            for f, (a, b, c) in enumerate(self.T):
                for e in ((a, b), (b, c), (c, a)):
                    E.setdefault((min(e), max(e)), []).append(f)
            self.pairs = np.array([v for v in E.values() if len(v) == 2])
        T = self.T
        for _ in range(UNFOLD_ROUNDS):
            n = np.cross(G[T[:, 1]] - G[T[:, 0]], G[T[:, 2]] - G[T[:, 0]])
            n /= np.maximum(np.linalg.norm(n, axis=1), 1e-15)[:, None]
            bad = self.pairs[(n[self.pairs[:, 0]] * n[self.pairs[:, 1]]).sum(1) < (UNFOLD_DOT if dot is None else dot)]
            if not len(bad):
                break
            m = np.zeros(self.n, bool)
            m[T[bad.ravel()].ravel()] = True
            for _ in range(2):
                m[self.ej[m[self.ei]]] = True
            m &= ~self.border
            if keep is not None:
                m[keep] = False
            idx = np.where(m)[0]
            for _ in range(10):
                mean = np.stack([np.bincount(self.ei, G[self.ej, c], self.n) for c in range(3)], 1) / self.deg[:, None]
                G[idx] += 0.5 * (mean[idx] - G[idx])
            G = self.lift_h(G)
            G = self.out_of_skin(G, P, tree, sub=idx)
        return G

    def out_of_skin(self, G, P, tree=None, sub=None):
        """Never under the skin: vertices first, then the middle of every triangle and edge (a flat cloth triangle
        laid over a curve dipped 1-3 mm into it between outside vertices: skin showing in patches)."""
        skin = self.skin
        bvh = tree or BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
        N = vnormals(P, skin.T)
        T = self.T

        def depth(Q):
            out = np.zeros(len(Q))
            nrm = np.zeros((len(Q), 3))
            for i, q in enumerate(Q):
                loc, _, k, _ = bvh.find_nearest(Vector(q), 0.03)
                if loc is None:
                    out[i] = 1.0
                    continue
                a, b, c = skin.T[k]
                n = N[a] + N[b] + N[c]
                n /= max(np.linalg.norm(n), 1e-12)
                out[i] = (q - np.array(loc)) @ n
                nrm[i] = n
            return out, nrm
        G = G.copy()
        vs = np.arange(len(G)) if sub is None else sub
        fs = np.arange(len(T)) if sub is None else np.where(np.isin(T, sub).any(1))[0]
        s, n = depth(G[vs])
        low = s < EASE
        G[vs[low]] += n[low] * (EASE - s[low])[:, None]
        for _ in range(FACE_ROUNDS):
            C = G[T[fs]].mean(1)
            s, n = depth(C)
            low = fs[s < FACE_EASE]
            n = dict(zip(fs, n))
            s = dict(zip(fs, s))
            if not len(low):
                break
            push = np.zeros_like(G)
            cnt = np.zeros(len(G))
            for f in low:
                for v in T[f]:
                    push[v] += n[f] * (FACE_EASE - s[f])
                    cnt[v] += 1
            m = cnt > 0
            G[m] += push[m] / cnt[m][:, None] * 1.5
        return G


def vnormals(P, T):
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    N = np.zeros_like(P)
    for k in range(3):
        np.add.at(N, T[:, k], n)
    return N / np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]


def hem_offset(cl, G, Nn):
    """Band along the openings: a little further out (a hem)."""
    B = G[cl.border]
    kd = KDTree(len(B))
    for i, p in enumerate(B):
        kd.insert(p, i)
    kd.balance()
    out = G.copy()
    for i, g in enumerate(G):
        _, _, dist = kd.find(g)
        out[i] += Nn[i] * HEM * (1 - smoothstep(0.6 * HEM_W, HEM_W, dist))
    return out


def set_weights(ob, cl, skin, bidx, samples, extra=()):
    """Each cloth vertex takes the weights of the skin under it on the WEIGHT_KEYS shapes (averaged).
    From its source skin alone, the cloth that a bust-100 bridge laid over the armhole kept the bust bones while the
    skin under it follows the arm: arms down, that skin came through (author, 2026-11-27; 145 spots)."""
    W = np.zeros((cl.n, len(skin.groups)))
    for P, G in samples:
        bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
        for i, g in enumerate(G):
            loc, _, k, _ = bvh.find_nearest(Vector(g))
            tri = skin.T[k]
            W[i] += (skin.Wb[tri] * bary_of(P, tri, np.array(loc))[:, None]).sum(0)
    W /= len(samples)
    # extra vertices (patch, flap) after the cloth and its hem wall: (cloth vertices, shares) each
    Wv = np.vstack([W, W[bidx]] + ([np.array([(W[t] * b[:, None]).sum(0) for t, b in extra])] if len(extra) else []))
    me = ob.data
    for g in skin.groups:
        ob.vertex_groups.new(name=g)
    for i, w in enumerate(Wv):
        top = np.argsort(w)[::-1][:4]
        top = top[w[top] > 0.001]
        s_ = w[top].sum()
        for j in top:
            ob.vertex_groups[int(j)].add([i], float(w[j] / s_), "REPLACE")
    used = {x.group for v in me.vertices for x in v.groups}
    for g in list(ob.vertex_groups):
        if g.index not in used:
            ob.vertex_groups.remove(g)
            used = {x.group for v in me.vertices for x in v.groups}


def bary_of(P, tri, q):
    a, b, c = (P[i] for i in tri)
    v0, v1, v2 = b - a, c - a, q - a
    d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
    den = d00 * d11 - d01 * d01
    y = (d11 * d20 - d01 * d21) / den if den > 1e-20 else 0.0
    z = (d00 * d21 - d01 * d20) / den if den > 1e-20 else 0.0
    return np.array((1 - y - z, y, z))


def tag_axis(n, size):
    """n grid stops over 0..1 with the outer cells TAG_BORDER wide (the stitched border ring)."""
    b = TAG_BORDER / size
    return np.concatenate([[0.0], b + np.linspace(0, 1, n - 2) * (1 - 2 * b), [1.0]])


def patch_place(G, cl, zc0):
    """The white name patch: a separate grid laid over the cloth shape G as a rigid rectangle, upright and facing front,
    centred on x = 0 at TAG["dz"] over this shape's nipple line (never higher than in the basis), TAG_UP over the
    cloth, shrunk evenly if the neckline comes down to it (author, 2026-11-27: a sewn patch does not stretch; «más derecho
    y más al centro del busto»). Cut into the cloth and moved there, it dragged the cloth round it into a crease arc.
    Returns the points and, for each, the cloth triangle and barycentrics it sits on (its weights)."""
    M = cl.M
    h = G[:, 2] - M["crotch"]
    chest = (~cl.border) & (np.abs(G[:, 0]) > 0.03) & (np.abs(G[:, 0]) < 0.15) & (h > 0.25) & (h < M["neck"])
    nip_z = G[chest][np.argmin(G[chest, 1]), 2]
    zc = min(zc0, nip_z + TAG["dz"])
    neck = cl.border & (G[:, 1] < pp.AXIS[1]) & (np.abs(G[:, 0]) < TAG["w"] / 2) & (h > M["nipH"] - 0.05)
    scale = 1.0
    if neck.any():
        scale = float(np.clip((G[neck, 2].min() - TAG_NECK - zc) / (TAG["h"] / 2), TAG_MIN_SCALE, 1.0))
    bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in cl.T])
    pts, on = [], []
    us, vs = tag_axis(TAG_NU, TAG["w"] * scale), tag_axis(TAG_NV, TAG["h"] * scale)
    for j in range(TAG_NV):
        for i in range(TAG_NU):
            x = (us[i] - 0.5) * TAG["w"] * scale
            z = zc + (vs[j] - 0.5) * TAG["h"] * scale
            hit, hn, k, _ = bvh.ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)))
            assert hit is not None, (x, z)
            pts.append(np.array(hit) + np.array(hn) * TAG_UP)
            on.append((cl.T[k], bary_of(G, cl.T[k], np.array(hit))))
    return np.array(pts), on


def flap_layer(cl, G0, flap_h):
    """The old school swimsuit's front flap: the front panel's lower edge hangs over the crotch piece at flap_h over the
    crotch. A separate layer (like the name patch; never cut into the cloth): a grid over the front of the cloth, from the
    seam up by FLAP["span"] and round to where the seam meets the leg openings, cast from the body axis onto the basis
    cloth and bound to the triangle it lands on (a sewn panel stretches with the suit). Its hanging edge stands FLAP["up"]
    out; its top and sides sink under the cloth, so only the edge reads. Returns the grid's binding and offsets."""
    ax = np.array(pp.AXIS)
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in cl.T])
    z0 = cl.M["crotch"] + flap_h

    def cast(t, z):
        return bvh.ray_cast(Vector((ax[0], ax[1], z)), Vector((math.sin(t), -math.cos(t), 0)))
    tmax = math.pi
    for side in (1, -1):        # round each side while the seam line is on cloth
        t = 0.0
        while t < math.pi and cast(side * (t + 0.005), z0)[0] is not None:
            t += 0.005
        tmax = min(tmax, t)
    on, off = [], []
    for j in range(FLAP_NV):
        z = z0 + 0.0005 + FLAP["span"] * j / (FLAP_NV - 1)
        for i in range(FLAP_NU):
            u = 2 * i / (FLAP_NU - 1) - 1
            hit, _, k, _ = cast(u * tmax, z)
            assert hit is not None, (u, z)
            on.append((cl.T[k], bary_of(G0, cl.T[k], np.array(hit))))
            sink = max(smoothstep(FLAP["ramp"] * FLAP["span"], FLAP["span"], z - z0), smoothstep(FLAP["side"], 1.0, abs(u)))
            off.append(FLAP["up"] * (1 - sink) - FLAP["sink"] * sink)
    off = np.array(off)
    hang = [i for i in range(FLAP_NU - 1) if min(off[i], off[i + 1]) > 0.0002]
    print("solapa: %.0f grados por lado, %d columnas que cuelgan" % (math.degrees(tmax), len(hang)))
    return dict(on=on, off=off, hang=hang)


def lacing_layer(cl, G0, S):
    """The corset's back lacing: two cords zigzag across the slit, crossing every LACE_PITCH (AnimeToon's criss-cross),
    each straight segment running from just inside one edge of the slit to the other, its ends bound to the basis cloth
    there (the cords follow the corset; between the ends they stand over the spine's groove)."""
    M = cl.M
    bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in cl.T])
    z0 = M["crotch"] + S["low"] + 0.01 + LACE_PITCH / 4
    z1 = M["crotch"] + M["nipH"] + S["cup_r"] * S["cup_up"] * 0.15 - 0.012
    zs = np.arange(z0, z1, LACE_PITCH / 2)
    ends = {}
    for k, z in enumerate(zs):
        for side in (-1, 1):
            hit, _, f_, _ = bvh.ray_cast(Vector((side * (LACE_HALF + 0.003), 0.5, z)), Vector((0, -1, 0)))
            assert hit is not None, (side, z)
            ends[k, side] = (cl.T[f_], bary_of(G0, cl.T[f_], np.array(hit)))
    segs = [((k, (-1) ** (k + c)), (k + 1, (-1) ** (k + 1 + c))) for c in (0, 1) for k in range(len(zs) - 1)]
    print("cordon: %d tramos" % len(segs))
    return dict(ends=ends, segs=segs)


def lacing_place(G, Nc, lc, w):
    """Cord ribbons over the cloth shape G: per segment LACE_SEG points across, two rows LACE_CORD either side."""
    out = []
    for a, b in lc["segs"]:
        pa, na = [((G[t] * bb[:, None]).sum(0), (Nc[t] * bb[:, None]).sum(0)) for t, bb in (lc["ends"][a],)][0]
        pb, nb = [((G[t] * bb[:, None]).sum(0), (Nc[t] * bb[:, None]).sum(0)) for t, bb in (lc["ends"][b],)][0]
        n = na + nb
        n /= max(np.linalg.norm(n), 1e-12)
        side = np.cross(n, pb - pa)
        side /= max(np.linalg.norm(side), 1e-12)
        for i in range(LACE_SEG):
            t = i / (LACE_SEG - 1)
            c = pa + (pb - pa) * t + n * LACE_UP
            out += [c - side * w, c + side * w]
    return np.array(out)


def lacing_weights(lc):
    """(cloth vertices, shares) per cord vertex: its segment's two ends mixed along it."""
    out = []
    for a, b in lc["segs"]:
        (ta, ba), (tb, bb) = lc["ends"][a], lc["ends"][b]
        for i in range(LACE_SEG):
            t = i / (LACE_SEG - 1)
            out += [(np.concatenate([ta, tb]), np.concatenate([ba * (1 - t), bb * t]))] * 2
    return out


def flap_place(G, Nc, fl):
    """The flap grid over the cloth shape G (Nc: its vertex normals), then its hanging edge's wall: the bottom row again
    (own vertices, so the wall does not bend the flap's normals) and down under the cloth."""
    T = np.array([t for t, _ in fl["on"]])
    B = np.array([b for _, b in fl["on"]])
    P = (G[T] * B[:, :, None]).sum(1)
    N = (Nc[T] * B[:, :, None]).sum(1)
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
    top = P + N * fl["off"][:, None]
    return np.vstack([top, top[:FLAP_NU], P[:FLAP_NU] - N[:FLAP_NU] * 0.0002])


# ------------------------------------------------------------------ build

def build(body, rig, spec, keys=True):
    skin = Skin(body)
    M = metrics(skin, rig)
    d = np.full(len(skin.P0), -1.0)
    sdf = corset_sdf if spec.get("corset") else suit_sdf
    d[skin.used] = sdf(skin.P0[skin.used], M, spec["cut"])
    d[skin.warm > 0.5] = -1.0          # Unity paints the arms too; the cut never reaches them
    head = skin.Wb[:, [i for i, g in enumerate(skin.groups) if g == "Head"]].sum(1)
    d[head > 0.3] = -1.0               # the straps' band went on up the scalp
    rows_split, tris = split(*clip(skin, d + CUT_MARGIN))

    def cut_d(rows_):
        S1 = sparse(rows_, len(rows_))
        n1 = len(rows_)
        d_ = sdf(mix(S1, skin.P0, n1), M, spec["cut"])
        d_[(mix(S1, skin.warm, n1) > 0.5) | (mix(S1, head, n1) > 0.3)] = -1.0
        return d_
    d1 = cut_d(rows_split)
    rows_split, tris = refine(rows_split, tris, (np.abs(d1[tris]) < CUT_REFINE).any(1))
    d1 = fill_holes(tris, cut_d(rows_split))
    rows2, tris = clip(types.SimpleNamespace(E=edges_of(tris), T=tris), d1)
    rows = smooth_border(skin, compose(rows2, rows_split), tris)
    band = np.zeros(len(tris), bool)
    if spec.get("trim"):    # the trim is the cloth itself, cut along a line its width in from the border
        def trim_s(rows_, tris_):
            Gs = mix(sparse(rows_, len(rows_)), skin.P0, len(rows_))
            # its inner line is level with the cut, not with the lace's scallops (as the paint's band)
            return border_dist(Gs, tris_) - scallop(Gs, M, spec["cut"]) - spec["trim"]["w"]
        for _ in range(TRIM_REFINE[1]):
            rows, tris = refine(rows, tris, (np.abs(trim_s(rows, tris)[tris]) < TRIM_REFINE[0]).any(1))
        rows3, tris, band, line = slice_iso(tris, trim_s(rows, tris))
        rows = compose(rows3, rows)
    cl = Cloth(skin, M, rows, tris)
    if spec.get("trim"):
        cl.pin[line] = True
    print("tela: %d vertices, %d triangulos, %d aristas de borde" % (cl.n, len(tris), len(cl.hem_edges)))
    kb = body.data.shape_keys.key_blocks
    P0 = skin.P0
    G0, push = cl.shape(P0)
    samples = []            # (body shape, cloth on it) for the weights (set_weights)
    print("puente: %d vertices levantados > 2 mm, max %.1f mm" % ((push > 0.002).sum(), push.max() * 1000))
    N0 = mix(cl.S, vnormals(P0, skin.T), cl.n)
    N0 /= np.maximum(np.linalg.norm(N0, axis=1), 1e-12)[:, None]
    hemd = hem_offset(cl, G0, N0) - G0
    # hem wall: every border vertex again, down at the skin (the opening's edge closes on the skin)
    bidx = np.where(cl.border)[0]
    wall = {v: cl.n + i for i, v in enumerate(bidx)}

    zc0 = M["crotch"] + M["nipH"] + TAG["dz"]
    tag0 = cl.n + len(bidx)
    fl = flap_layer(cl, G0, spec["flap"]) if spec.get("flap") else None
    flap0 = tag0 + (TAG_NU * TAG_NV if spec.get("tag") else 0)
    tr = spec.get("trim")
    lc = lacing_layer(cl, G0, spec["cut"]) if spec.get("corset") else None
    lace0 = flap0 + (FLAP_NU * (FLAP_NV + 2) if fl else 0)
    border = spec.get("tag_border")
    mats = ([spec["mat"]] + (["banador_parche"] if spec.get("tag") else []) + (["banador_parche_borde"] if border else [])
            + ([spec["trim"]["mat"]] if tr else []))

    def full(G, N):
        parts = [G + hemd, G[bidx] - N[bidx] * (EASE - 0.0001)]
        if spec.get("tag"):
            parts.append(patch_place(G, cl, zc0)[0])
        if fl:
            parts.append(flap_place(G + hemd, vnormals(G, cl.T), fl))
        if lc:
            parts.append(lacing_place(G + hemd, vnormals(G, cl.T), lc, LACE_CORD))
        return np.vstack(parts)
    me = bpy.data.meshes.new(spec["name"])
    bm = bmesh.new()
    V = [bm.verts.new(p) for p in full(G0, N0)]
    for (a, b, c), trim in zip(tris, band):
        bm.faces.new((V[a], V[b], V[c])).material_index = len(mats) - 1 if trim else 0
    for a, b in cl.hem_edges:
        try:
            bm.faces.new((V[a], V[b], V[wall[b]], V[wall[a]])).material_index = len(mats) - 1 if tr else 0
        except ValueError:
            pass
    for j in range(TAG_NV - 1 if spec.get("tag") else 0):
        for i in range(TAG_NU - 1):
            a = tag0 + j * TAG_NU + i
            ring = border and (i in (0, TAG_NU - 2) or j in (0, TAG_NV - 2))
            bm.faces.new((V[a], V[a + 1], V[a + TAG_NU + 1], V[a + TAG_NU])).material_index = 2 if ring else 1
    if fl:
        for j in range(FLAP_NV - 1):
            for i in range(FLAP_NU - 1):
                a = flap0 + j * FLAP_NU + i
                bm.faces.new((V[a], V[a + 1], V[a + FLAP_NU + 1], V[a + FLAP_NU]))
        w0 = flap0 + FLAP_NU * FLAP_NV
        for i in fl["hang"]:
            bm.faces.new((V[w0 + i + 1], V[w0 + i], V[w0 + FLAP_NU + i], V[w0 + FLAP_NU + i + 1]))
    if lc:
        for sgi in range(len(lc["segs"])):
            for i in range(LACE_SEG - 1):
                a = lace0 + (sgi * LACE_SEG + i) * 2
                bm.faces.new((V[a], V[a + 1], V[a + 3], V[a + 2])).material_index = len(mats) - 1
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(spec["name"], me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    mods = ob.modifiers.new("Armature", "ARMATURE")
    mods.object = rig
    fabric = spec.get("fabric", KNIT)
    me.materials.append(pp.pbr_mat(spec["mat"], dict(at.DECOR_BORDE, col=spec["col"], emit=0.0, **fabric), sheen=0.3))
    if spec.get("tag"):
        me.materials.append(pp.pbr_mat("banador_parche", dict(at.DECOR_BORDE, col=TAG["col"], emit=0.0, **KNIT), sheen=0.3))
    if border:
        me.materials.append(pp.pbr_mat("banador_parche_borde", dict(at.DECOR_BORDE, col=tuple(c * (1 - TAG_BORDER_DARK)
                                       for c in TAG["col"]), emit=0.0, **KNIT), sheen=0.3))
    if tr:
        me.materials.append(pp.pbr_mat(spec["trim"]["mat"], dict(at.DECOR_BORDE, col=spec["trim"]["col"], emit=0.0, **KNIT),
                                       sheen=0.3))
    for p in me.polygons:
        p.use_smooth = True
    pp.world_uv(ob)
    ob["rareza"] = RARITY
    if keys:
        ob.shape_key_add(name="Basis", from_mix=False)
        done = 0
        for k in kb[1:]:
            if keys is not True and k.name not in keys:     # keys: True (all) or a list of names (quick looks)
                continue
            P = np.array([v.co for v in k.data])
            if np.abs(P[skin.used] - P0[skin.used]).max() < MIN_KEY:
                continue
            Bk = mix(cl.S, P, cl.n)
            if np.abs(Bk - mix(cl.S, P0, cl.n)).max() < MIN_KEY:
                continue
            G, _ = cl.shape(P)
            if k.name in WEIGHT_KEYS:
                samples.append((P, G))
            N = mix(cl.S, vnormals(P, skin.T), cl.n)
            N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
            sk = ob.shape_key_add(name=k.name, from_mix=False)
            sk.data.foreach_set("co", full(G, N).ravel())
            sk.value = 0.0
            done += 1
        print("claves copiadas por la tela: %d" % done)
    for n in WEIGHT_KEYS:       # quick looks without these keys still weigh by them
        if not any(n == k.name for k in (ob.data.shape_keys.key_blocks if ob.data.shape_keys else [])):
            P = np.array([v.co for v in kb[n].data])
            samples.append((P, cl.shape(P)[0]))
    extra = [(np.array(t), b) for t, b in patch_place(G0, cl, zc0)[1]] if spec.get("tag") else []
    if fl:
        extra += fl["on"] + fl["on"][:FLAP_NU] * 2
    if lc:
        extra += lacing_weights(lc)
    set_weights(ob, cl, skin, bidx, samples, extra)
    return ob, cl, M


# ------------------------------------------------------------------ sheet and checks

BAR = {0: {"Bust_Small": 1.0}, 35: {"Bust_15": 0.44, "Bust_35": 0.56}, 70: {"Bust_55": 0.548, "Bust_75": 0.452},
       100: {"Bust_Max": 1.0}}


UNDER_HIDE = dict(tone=-0.10, grow=6, feather=4)   # = vestido_maga.BRA_HIDE
UNDER_Z = ((1.10, 1.47), (0.78, 1.08))   # m on humano_f: the painted bra (personajes_vroid.BRA_Z) and briefs


def hide_under(body):
    """Sheets only (author, 2026-11-27: «no tiene que tener sujetador si tiene traje de baño»; in Unity the swimsuit is
    the whole underwear look): the Blender body's painted bra and briefs filled with the skin round them, on a copy of
    its skin texture (vestido_maga.hide_bra for both bands; not imported: another chat edits that file)."""
    me = body.data
    mi = next(i for i, m in enumerate(me.materials) if m and m.name.endswith("Body_00_SKIN"))
    img = pv.base_image(me.materials[mi])
    if img.name.endswith("_sin_ropa_interior"):
        return
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    uvs = me.uv_layers.active.data
    me.calc_loop_triangles()
    size = np.array([w, h], float)
    tris = [(np.array([uvs[lp].uv for lp in t.loops]) * size, np.mean([me.vertices[v].co.z for v in t.vertices]))
            for t in me.loop_triangles if t.material_index == mi]
    for z0, z1 in UNDER_Z:
        region = np.zeros((h, w), bool)
        other = np.zeros((h, w), bool)
        for uv, z in tris:
            pv.raster(region if z0 < z < z1 else other, uv)
        rgb = px[..., :3]
        area = pv.grow(region, 6) & ~other
        under = area & (rgb[..., 2] - rgb[..., 0] > UNDER_HIDE["tone"])
        cover = pv.grow(under, UNDER_HIDE["grow"]) & area
        known = region & ~pv.grow(under, UNDER_HIDE["grow"] + 4)
        fill = pv.skin_fill(rgb, known, rgb[known].mean(0), pv.BRA_NEAR)
        f = UNDER_HIDE["feather"]
        alpha = np.clip(pv.blur(pv.grow(cover, f).astype(np.float32), f, f) * 1.5, 0, 1)
        alpha = (np.maximum(alpha, cover) * ~other)[..., None]
        px[..., :3] = rgb * (1 - alpha) + fill * alpha
        print("ropa interior pintada tapada: %d px" % int(under.sum()))
    new = img.copy()
    new.name = img.name + "_sin_ropa_interior"
    new.pixels.foreach_set(px.ravel())
    for n in me.materials[mi].node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image == img:
            n.image = new


def set_bar(body, ob, bar):
    w = BAR[bar]
    for o in (body, ob):
        if o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]:
                k.value = w.get(k.name, 0.0)
    bpy.context.view_layer.update()


def sheet(body, rig, ob, path):
    body.hide_render = False
    hide_under(body)
    pp.review_light()
    tiles = os.path.join(ap.OUT, "_tiles_banador")
    os.makedirs(tiles, exist_ok=True)
    rows = []
    for bar in (0, 100):
        set_bar(body, ob, bar)
        for pose in ("T", "abajo"):
            pg.reset_pose(rig)
            if pose == "abajo":
                fp.arms_down(rig, 1.0)
            rows.append([ap.tile(rig, rz, "busto %d %s %s" % (bar, pose, lab), os.path.join(tiles, "%d%s%d.png" % (bar, pose, i)),
                                 1.08, 0.9) for i, (lab, rz) in enumerate((("frente", 0), ("3/4", -35), ("perfil", -90),
                                                                           ("espalda", 180)))])
    pg.reset_pose(rig)
    set_bar(body, ob, 0)
    pg.stitch(rows, path)


def main(args):
    which = [a for a in args if a in SUITS] or ["escolar"]
    for w in which:
        spec = SUITS[w]
        if "solohoja" in args:      # sheet again from the saved .blend
            bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, spec["name"] + ".blend"))
            body = next(o for o in bpy.data.objects if o.name.startswith("humano_f"))
            rig = body.parent or next(o for o in bpy.data.objects if o.type == "ARMATURE")
            sheet(body, rig, bpy.data.objects[spec["name"]], os.path.join(pg.GAL, spec["name"] + ".png"))
            continue
        body, rig = pg.open_sex("f")
        ob, cl, M = build(body, rig, spec, keys="nokeys" not in args)
        if "nosheet" not in args:
            sheet(body, rig, ob, os.path.join(pg.GAL, spec["name"] + ".png"))
        if "save" in args or "export" in args:
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, spec["name"] + ".blend"))
        if "export" in args:
            import gotica_casco as gc
            for o in [o for o in bpy.data.objects if o.type == "MESH" and o.name != spec["name"]]:
                bpy.data.objects.remove(o)
            fbx = os.path.join(ap.OUT, spec["name"] + ".fbx")
            gc.export(rig, [bpy.data.objects[spec["name"]]], fbx)
            ap.verify(fbx, [spec["name"]])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
