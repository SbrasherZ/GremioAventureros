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

RARITY = "Comun"
EASE = 0.0010        # m over the skin (author: 0.5-1 mm; with 0.7 the skin came through by 0.1-0.3 mm in 7 spots in T)
HEM = 0.0004         # m the band along every opening stands out more (a sewn hem)
HEM_W = 0.007        # m width of that band
BRIDGE_V = 0.07      # m: disc of the vertical closing (under-bust fold and gluteal fold bridged, the waist not)
LIFT_Z = (0.03, 0.09)    # m over the crotch: hull lift off at the first height, full at the second
LIFT_TOP = 0.03      # m over the nipple line the lift fades out by LIFT_TOP more (straps lie on the skin)
FACE_EASE = 0.0007    # m: the middle of every cloth triangle stays this far over the skin
FACE_ROUNDS = 4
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
MIN_KEY = 1e-4       # m: body keys that move the cloth less than this are left out
LIMB = ("UpperArm", "LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")
LEG = ("UpperLeg", "LowerLeg", "Foot", "Toes")

# AnimeToon constants (Suit branch)
BACK_SPAN, SLOPE_EPS, SCOOP_LIFT, ARMHOLE_DROP = 0.03, 0.001, 0.03, 0.02
# HumanBody.Underwear metrics
CROTCH_MID, HIP_H, HIP_SLAB = 0.05, 0.08, 0.03

SCHOOL_NAVY = (0.09, 0.12, 0.26)
KNIT = dict(src="rough_linen", rep=14.0, nor=0.9, mix=0.45, grain=2.5, rough=(0.62, 0.86))   # fine swimsuit knit, 2k (0.42-0.68 read as blotchy wet latex in Unity)
# UnderwearCatalog numbers (School*)
SCHOOL = dict(side=0.09, gus=(0.26, 0.42), taper=(0.60, 1.00), curve=(1.50, 1.20), neck=(0.08, 0.02), arm_u=0.80,
              strap_w=0.028, strap_off=0.0)
TAG_SMOOTH = 40      # rounds along the patch outline, corners fixed
TAG = dict(w=0.10, h=0.045, dz=0.035, col=(0.93, 0.93, 0.94))    # name patch: size, centre over the nipple line
SUITS = {
    "escolar": dict(name="banador_escolar_f", cut=SCHOOL, col=SCHOOL_NAVY, tag=True, flap=False),
    "escolar_antiguo": dict(name="banador_escolar_antiguo_f", cut=SCHOOL, col=SCHOOL_NAVY, tag=True, flap=True),
    "escolar_blanco": dict(name="banador_escolar_blanco_f", cut=SCHOOL, col=(0.93, 0.93, 0.94), tag=True, flap=False),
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
    M = dict(crotch=crotch, hipf=hipf, hipw=hipw, neck=neck, nipS=nipS, nipH=nipH)
    print("medidas: " + ", ".join("%s %.3f" % kv for kv in M.items()))
    return M


def suit_sdf(P, M, S):
    """AnimeToon UnderShapeSdf, Suit branch (not halter, not slingshot): > 0 inside the cut (m)."""
    a = np.abs(P[:, 0])
    h = P[:, 2] - M["crotch"]
    f = -P[:, 1] - M["hipf"]
    bt = smoothstep(-BACK_SPAN, BACK_SPAN, -f)
    lerp = lambda x, y: x + (y - x) * bt  # noqa: E731
    hw = M["hipw"]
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
    dleg = np.where(inner, np.minimum(h, (uat - u0) * hw), dleg)
    strap_s = M["nipS"] + S["strap_off"]
    scoop = SCOOP_LIFT * np.clip(a / max(strap_s, 0.05), 0, 1) ** 2
    dneck = M["nipH"] + lerp(*S["neck"]) + scoop - h
    darm = np.maximum(S["arm_u"] * hw - a, M["nipH"] - ARMHOLE_DROP - h)
    dbody = np.minimum(dleg, np.minimum(dneck, darm))
    fa = min(M["nipH"] + S["neck"][0], M["nipH"] - 0.01)
    ba = min(M["nipH"] + S["neck"][1], M["nipH"] - 0.01)
    dstrap = np.minimum(0.5 * S["strap_w"] - np.abs(a - strap_s), h - lerp(fa, ba))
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
    def __init__(self, skin, M, rows, tris, tagged=None):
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
        # the name patch's outline: edges between patch and swimsuit triangles (kept straight in every shape)
        side = {}
        for f, (a, b, c) in enumerate(tris):
            for e in ((a, b), (b, c), (c, a)):
                side.setdefault((min(e), max(e)), set()).add(bool(tagged[f]) if tagged is not None else False)
        tag_e = np.array([k for k, v in side.items() if len(v) == 2]).reshape(-1, 2)
        self.ti = np.concatenate([tag_e[:, 0], tag_e[:, 1]]) if len(tag_e) else np.zeros(0, int)
        self.tj = np.concatenate([tag_e[:, 1], tag_e[:, 0]]) if len(tag_e) else np.zeros(0, int)
        self.tag_fix = np.zeros(self.n, bool)     # the patch's 4 corners stay put while its sides are straightened
        if len(tag_e):
            B = mix(self.S, skin.P0, self.n)
            ov = np.unique(tag_e)
            zc = M["crotch"] + M["nipH"] + TAG["dz"]
            for cx in (-TAG["w"] / 2, TAG["w"] / 2):
                for cz in (zc - TAG["h"] / 2, zc + TAG["h"] / 2):
                    self.tag_fix[ov[np.argmin(np.hypot(B[ov, 0] - cx, B[ov, 2] - cz))]] = True
        self.border = np.zeros(self.n, bool)
        self.border[[v for e in self.hem_edges for v in e]] = True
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
        inner = np.where(~self.border)[0]
        for _ in range(SMOOTH):
            mean = np.stack([np.bincount(self.ei, G[self.ej, c], self.n) for c in range(3)], 1) / self.deg[:, None]
            G[inner] += 0.5 * (mean[inner] - G[inner])
        G = self.out_of_skin(G, P, tree)
        G = self.unfold(G, P, tree)
        G = self.straight_tag(G)
        return G, push

    def straight_tag(self, G):
        """Relax the name patch's outline along itself (the bust-100 spread left it ragged)."""
        if not len(self.ti):
            return G
        idx = np.unique(self.ti)
        idx = idx[~self.tag_fix[idx]]
        deg = np.bincount(self.ti, minlength=self.n).astype(float)
        G = G.copy()
        for _ in range(TAG_SMOOTH):
            m = np.stack([np.bincount(self.ti, G[self.tj, c], self.n) for c in range(3)], 1) / np.maximum(deg, 1)[:, None]
            G[idx] += 0.5 * (m[idx] - G[idx])
        return G

    def unfold(self, G, P, tree=None):
        """Triangle pairs folded over each other (the seam where the cloth leaves the big bust for the curtain under it):
        smooth them and two rings round them in 3D, then back over the skin."""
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
            bad = self.pairs[(n[self.pairs[:, 0]] * n[self.pairs[:, 1]]).sum(1) < 0]
            if not len(bad):
                break
            m = np.zeros(self.n, bool)
            m[T[bad.ravel()].ravel()] = True
            for _ in range(2):
                m[self.ej[m[self.ei]]] = True
            m &= ~self.border
            idx = np.where(m)[0]
            for _ in range(10):
                mean = np.stack([np.bincount(self.ei, G[self.ej, c], self.n) for c in range(3)], 1) / self.deg[:, None]
                G[idx] += 0.5 * (mean[idx] - G[idx])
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


def set_weights(ob, cl, skin, bidx, samples):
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
    Wv = np.vstack([W, W[bidx]]) / len(samples)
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


def cut_by(rows, tris, f, only, Q):
    """Split the triangles that `only` accepts along f = 0, keeping both sides (new vertices mix the rows; their
    positions Q are mixed the same way)."""
    rows = list(rows)
    f = list(f)
    Q = list(Q)
    made = {}

    def cross(a, b):
        k = (min(a, b), max(a, b))
        if k not in made:
            t = f[a] / (f[a] - f[b])
            r = {}
            for s_, w in rows[a].items():
                r[s_] = r.get(s_, 0.0) + (1 - t) * w
            for s_, w in rows[b].items():
                r[s_] = r.get(s_, 0.0) + t * w
            made[k] = len(rows)
            rows.append(r)
            f.append(0.0)
            Q.append(Q[a] * (1 - t) + Q[b] * t)
        return made[k]
    out = []
    for tri in tris:
        if not only(tri) or all(f[v] >= 0 for v in tri) or all(f[v] <= 0 for v in tri):
            out.append(tuple(tri))
            continue
        pos, neg = [], []
        for k in range(3):
            a, b = tri[k], tri[(k + 1) % 3]
            if f[a] >= 0:
                pos.append(a)
            if f[a] <= 0:
                neg.append(a)
            if (f[a] > 0 > f[b]) or (f[a] < 0 < f[b]):
                c = cross(a, b)
                pos.append(c)
                neg.append(c)
        for poly in (pos, neg):
            for k in range(1, len(poly) - 1):
                if len({poly[0], poly[k], poly[k + 1]}) == 3:
                    out.append((poly[0], poly[k], poly[k + 1]))
    return rows, np.array(out), np.array(Q)


def tag_cut(skin, rows, tris, M):
    """The white name patch is the cloth itself, cut along a rectangle on the chest and given its own material: a patch
    laid over the cloth broke into strips on the bust-100 bridge and sank under it with the arms down (author, 2026-11-27).
    Cut on the settled basis cloth, not on the skin: the sternum's bridge moves the cloth and bent a skin-cut outline."""
    zc = M["crotch"] + M["nipH"] + TAG["dz"]
    lines = (lambda B: B[:, 0] + TAG["w"] / 2, lambda B: TAG["w"] / 2 - B[:, 0],
             lambda B: B[:, 2] - (zc - TAG["h"] / 2), lambda B: (zc + TAG["h"] / 2) - B[:, 2])
    Q = Cloth(skin, M, rows, tris).shape(skin.P0)[0]
    for fn in lines:
        front = Q[:, 1] < pp.AXIS[1]
        rows, tris, Q = cut_by(rows, tris, fn(Q), lambda t: front[list(t)].all(), Q)
    C = Q[tris].mean(1)
    inside = C[:, 1] < pp.AXIS[1]
    for fn in lines:
        inside &= fn(C) > 0
    return rows, tris, inside


# ------------------------------------------------------------------ build

def build(body, rig, spec, keys=True):
    skin = Skin(body)
    M = metrics(skin, rig)
    d = np.full(len(skin.P0), -1.0)
    d[skin.used] = suit_sdf(skin.P0[skin.used], M, spec["cut"])
    d[skin.warm > 0.5] = -1.0          # Unity paints the arms too; the cut never reaches them
    head = skin.Wb[:, [i for i, g in enumerate(skin.groups) if g == "Head"]].sum(1)
    d[head > 0.3] = -1.0               # the straps' band went on up the scalp
    rows, tris = clip(skin, d)
    rows, tris = split(rows, tris)
    rows = smooth_border(skin, rows, tris)
    tagged = np.zeros(len(tris), bool)
    if spec.get("tag"):
        rows, tris, tagged = tag_cut(skin, rows, tris, M)
    cl = Cloth(skin, M, rows, tris, tagged)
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

    def full(G, N):
        return np.vstack([G + hemd, G[bidx] - N[bidx] * (EASE - 0.0001)])
    me = bpy.data.meshes.new(spec["name"])
    bm = bmesh.new()
    V = [bm.verts.new(p) for p in full(G0, N0)]
    for (a, b, c), t in zip(tris, tagged):
        bm.faces.new((V[a], V[b], V[c])).material_index = int(t)
    for a, b in cl.hem_edges:
        try:
            bm.faces.new((V[a], V[b], V[wall[b]], V[wall[a]]))
        except ValueError:
            pass
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(spec["name"], me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    mods = ob.modifiers.new("Armature", "ARMATURE")
    mods.object = rig
    me.materials.append(pp.pbr_mat("banador_" + ("blanco" if spec["col"][0] > 0.5 else "azul"),
                                   dict(at.DECOR_BORDE, col=spec["col"], emit=0.0, **KNIT), sheen=0.3))
    me.materials.append(pp.pbr_mat("banador_parche", dict(at.DECOR_BORDE, col=TAG["col"], emit=0.0, **KNIT), sheen=0.3))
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
    set_weights(ob, cl, skin, bidx, samples)
    return ob, cl, M


# ------------------------------------------------------------------ sheet and checks

BAR = {0: {"Bust_Small": 1.0}, 35: {"Bust_15": 0.44, "Bust_35": 0.56}, 70: {"Bust_55": 0.548, "Bust_75": 0.452},
       100: {"Bust_Max": 1.0}}


def set_bar(body, ob, bar):
    w = BAR[bar]
    for o in (body, ob):
        if o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]:
                k.value = w.get(k.name, 0.0)
    bpy.context.view_layer.update()


def sheet(body, rig, ob, path):
    body.hide_render = False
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
