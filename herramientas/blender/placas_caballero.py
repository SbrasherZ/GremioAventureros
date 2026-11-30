"""The woman's Knight set "Placas" (heavy), made anew as one suit: open helm with a lifted visor, gorget, keeled breastplate and
cusped plackart, backplate, fauld and tassets, layered pauldrons (the shield side bigger), full arms with fingered gauntlets, cuisses,
knees, greaves and sabatons over leather boots; the pleated cloth skirt is a garment of its own. One object per slot, each whole by itself:
yelmo, pecho (with pauldrons and arms down to the elbow), guanteletes, piernas (belt, fauld, tassets, cuisses, knees), botas (greaves,
sabatons) and falda (civil). The game keeps its kit (femenina_*) until the author says.

    blender --background --factory-startup --python placas_caballero.py -- [head chest arms legs feet skirt] [look=Epico] [seed=N]
            [nokeys] [denso] [nomedir] [nosheet] [foto=frente ...] [px=N]
    ... -- solohoja [foto=...] | solomedir          (on the saved kit)
    ... -- look=Juego nosheet, then: ... -- export   (the game's: every creator key, the ornaments of every rarity in slots of their own;
                                                      export: the FBX and the maps Unity takes)

Every plate is a clean grid measured over the body (hulls of its sections round the torso, the limbs and the shoulder) and measured again
in every body shape, so the overlaps hold with any bust. Rolled edges, rigid weights per plate.
Out: salida/Armaduras/placas_caballero_f.blend, tiles in _tiles_placas_caballero/."""
import math
import os
import random
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import armadura_casco as ac
import femenina_casco as fca
import guerrero_oso as go

cl, cj, bf, pp, ap, pg, fp, fl, ml, at = go.cl, go.cj, go.bf, go.pp, go.ap, go.pg, go.fp, go.fl, go.ml, go.at
lerp, sst, D2 = cl.lerp, bf.smoothstep, math.pi / 180

SETNAME, WEIGHT = "de Placas", "Pesada"
KIT = os.path.join(ap.OUT, "placas_caballero_f.blend")
TILES = os.path.join(ap.OUT, "_tiles_placas_caballero")
NAMES = dict(chest="pecho", head="yelmo", arms="guanteletes", legs="piernas", feet="botas", skirt="falda")
SLOTS = tuple(NAMES)
TRIS = dict(head=8200, chest=28500, arms=13500, legs=16500, feet=9000, skirt=3400)
CAP = dict(head=0.0009, chest=0.0010, arms=0.0009, legs=0.0015, feet=0.0015, skirt=0.0017)      # m: how far decimation may leave the dense plate
KEYS = go.KEYS
# material slots: guerrero_oso's numbers (its boots are reused), other looks
LEATHER, TRIM, STEEL, BUCKLE, MAIL, CLOTH2, GOLD, DARK, CLOTH, EDGE, PAD = range(11)
INK, ADORN, WING, WING_EDGE, WING_ADORN = range(11, 16)     # look=Juego: lines (dark or gold), and, last, what only richer rarities show (HeavyArmour.Knight)
FLAT = 100      # + material: flat shaded

LOOKS = dict(        # what rarity enriches: the metal, its edges, the cloth, how much of it, the ornaments
    Comun=dict(steel=(0.62, 0.64, 0.68), rough=(0.28, 0.56), edge=(0.80, 0.82, 0.86), erough=(0.22, 0.45), gold=(0.52, 0.46, 0.36),
               cloth=(0.065, 0.135, 0.330), cloth2=(0.46, 0.43, 0.36), leather=(0.22, 0.135, 0.080), pad=(0.085, 0.085, 0.095),
               hem=(0.740, 0.500), stocking=0.690, engraved=False, wings=False, src="poly_wool_herringbone"),
    Epico=dict(steel=(0.150, 0.165, 0.215), rough=(0.26, 0.50), edge=(0.78, 0.57, 0.22), erough=(0.20, 0.40), gold=(0.80, 0.58, 0.22),
               cloth=(0.330, 0.010, 0.026), cloth2=(0.62, 0.45, 0.18), leather=(0.075, 0.060, 0.058), pad=(0.050, 0.048, 0.055),
               hem=(0.775, 0.430), stocking=0.655, engraved=True, wings=True, src="velour_velvet"))
LOOKS["Juego"] = dict(LOOKS["Comun"], engraved=True, wings=True)
LOOK = "Comun"


def gold(m=ADORN):
    return m if LOOK == "Juego" else GOLD


def ink():
    return INK if LOOK == "Juego" else GOLD if LOOKS[LOOK]["engraved"] else DARK


def knob():
    return GOLD if LOOK != "Juego" and LOOKS[LOOK]["engraved"] else EDGE


def variant(seed):
    """Seed: things that change the outline, not millimetres."""
    r = random.Random(seed * 7919)
    if not seed:
        return dict(lames=(4, 3), comb=0.026, flutes=2, cloth=0)
    return dict(lames=(r.choice((3, 4)), r.choice((2, 3))), comb=r.choice((0.012, 0.026, 0.040)), flutes=r.choice((0, 2, 3)), cloth=r.randrange(4))


VAR = variant(0)
CLOTHS = ((1, 1, 1), (4.6, 0.30, 0.18), (0.90, 1.35, 0.40), (1.9, 0.85, 0.45))     # x the look's cloth, by seed


# ------------------------------------------------------------------ materials

def steel_maps(name, col, rough):
    """Worn steel at 2K: the kit's scan (blue_metal_plate) with shallow hammer dents, polishing strokes and nicks."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(p) for p in out.values()):
        return out
    pp.unity_maps(name, dict(pp.SOFT["acero"], col=col, grain=1.2, mix=0.12, rough=tuple(sum(rough) / 2 + (x - sum(rough) / 2) * 0.45 for x in rough)))

    def load(q):
        im = bpy.data.images.load(out[q], check_existing=False)
        im.colorspace_settings.name = "Non-Color"
        im.alpha_mode = "CHANNEL_PACKED"
        n = im.size[0]
        a = np.empty(n * n * 4, np.float32)
        im.pixels.foreach_get(a)
        bpy.data.images.remove(im)
        return a.reshape(n, n, 4)
    base, ms, nor = load("base"), load("ms"), load("nor")
    n = len(base)
    r = np.random.default_rng(11)
    H, S = np.zeros((n, n), np.float32), np.zeros((n, n), np.float32)
    mm = n / 500.0      # px per mm (rep 2: a tile is 0.5 m)
    for _ in range(420):        # hammer dents, planished: wide and very shallow
        R = r.uniform(5, 13) * mm
        x, y, k = r.uniform(0, n), r.uniform(0, n), int(R * 2.2)
        ix, iy = np.arange(int(x) - k, int(x) + k + 1), np.arange(int(y) - k, int(y) + k + 1)
        g = np.exp(-((ix - x) ** 2)[None, :] / R ** 2 - ((iy - y) ** 2)[:, None] / R ** 2)
        H[np.ix_(iy % n, ix % n)] -= (g * r.uniform(0.10, 0.30) * R / mm / 8).astype(np.float32)
    for _ in range(1500):       # strokes of the polish and nicks
        x, y, L, a = r.uniform(0, n), r.uniform(0, n), r.uniform(8, 60) * mm, r.normal(0.5, 0.5)
        t = np.arange(0, L)
        S[(y + t * math.sin(a)).astype(int) % n, (x + t * math.cos(a)).astype(int) % n] += r.uniform(-0.5, 1.0) * np.sin(math.pi * t / max(L, 1))
    S = np.clip(0.5 * S + 0.25 * (np.roll(S, 1, 0) + np.roll(S, -1, 0)), -1, 1.2)
    v = nor[..., :3] * 2 - 1
    for c, ax in ((0, 1), (1, 0)):
        v[..., c] = v[..., c] * 0.22 - (np.roll(H, -1, ax) - np.roll(H, 1, ax)) / 2 * mm * 0.55 - (np.roll(S, -1, ax) - np.roll(S, 1, ax)) * 0.035
    v[..., 2] = np.maximum(v[..., 2], 0.2)
    nor[..., :3] = v / np.linalg.norm(v, axis=2, keepdims=True) * 0.5 + 0.5
    dirt = np.clip(-H / max(-H.min(), 1e-6), 0, 1)
    ms[..., 3] = np.clip(ms[..., 3] + 0.05 * S - 0.05 * dirt, 0.05, 0.95)
    base[..., :3] = np.clip(base[..., :3] * (1 - 0.10 * dirt[..., None]) + 0.025 * S[..., None], 0, 1)
    base[..., 3] = nor[..., 3] = 1.0
    for q, a in (("base", base), ("ms", ms), ("nor", nor)):
        pp._save(a, (n, n), out[q], False)
    return out


def mats(_set=None):
    k, tag = LOOKS[LOOK], "" if LOOK in ("Comun", "Juego") else "_" + LOOK.lower()
    ctag = tag + ("_c%d" % VAR["cloth"] if VAR["cloth"] else "")
    c1 = tuple(min(a * b, 0.9) for a, b in zip(k["cloth"], CLOTHS[VAR["cloth"]]))
    L = dict(go.adornos.LEATHER, **dict(cl.GRAIN, grain=5.5, nor=1.6, rough=(0.55, 0.92)))

    def st(n, col, rough):
        return pp.pbr_mat("placas_" + n + tag, dict(pp.SOFT["acero"], col=col, rough=rough, nor=0.8, maps=steel_maps("placas_" + n + tag, col, rough)))

    def cloth(n, col, src, rep=4.0, nor=1.4, t=tag, grain=4.0):
        return pp.pbr_mat("placas_" + n + t, dict(at.DECOR_BORDE, col=col, emit=0.0, src=src, rep=rep, nor=nor, mix=0.7, grain=grain, rough=(0.72, 1.0)), sheen=0.25 if not tag else 0.03)
    M = [pp.pbr_mat("placas_cuero" + tag, dict(L, col=k["leather"])),
            pp.pbr_mat("placas_ribete" + tag, dict(L, col=tuple(c * 0.50 for c in k["leather"]), nor=1.2, mix=0.5)),
            st("acero", k["steel"], k["rough"]),
            st("hebilla", (0.36, 0.34, 0.31) if LOOK == "Comun" else k["gold"], (0.35, 0.60)),
            pp.pbr_mat("placas_malla", dict(fl.MAIL_MAT, maps=go.mail_maps("oso_malla"), rep=15.0, nor=1.0, emit=0.0)),
            cloth("tela2", k["cloth2"], "caban", grain=1.6),
            st("bronce", k["gold"], k["erough"]),
            st("oscuro", tuple(c * 0.30 for c in k["steel"]), (0.50, 0.85)),
            cloth("tela", c1, k["src"], t=ctag),
            st("borde", k["edge"], k["erough"]),
            cloth("acolchado", k["pad"], "rough_linen", 5.0, 1.2)]
    return M if LOOK != "Juego" else M + [M[DARK], M[GOLD], M[STEEL], M[EDGE], M[GOLD]]


# ------------------------------------------------------------------ the body, measured in each shape

NT = 120
TH = np.linspace(-math.pi, math.pi, NT, endpoint=False)       # 0 front (torso) or outer side (limbs)
ZS = np.arange(0.60, 1.425, 0.010)
CLEFT, UNDER_K, OVER_K = 0.10, 1.15, 1.10      # how much of the valleys' depth the plates keep; steepest fall of the plates under / over the bust (m/m)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def section(Q, th=TH):
    """Hull radius and (smoothed) polar radius of a section Q (k x 2: sine, cosine side) about the origin."""
    U = np.stack([np.sin(th), np.cos(th)], 1)
    a2 = np.linspace(-math.pi, math.pi, 180, endpoint=False)
    R = go.hull_r(Q, U, np.stack([np.sin(a2), np.cos(a2)], 1))
    a, r = np.arctan2(Q[:, 0], Q[:, 1]), np.linalg.norm(Q, axis=1)
    k = np.floor((a + math.pi) / (2 * math.pi) * 72).astype(int) % 72
    b = np.zeros(72)
    np.maximum.at(b, k, r)
    ok = b > 0
    ctr = (np.arange(72) + 0.5) / 72 * 2 * math.pi - math.pi
    S = np.interp(th, ctr[ok], b[ok], period=2 * math.pi)
    for _ in range(3):
        S = 0.5 * S + 0.25 * (np.roll(S, 1) + np.roll(S, -1))
    return R, np.minimum(S, R)


def bil(R, fi, th):
    """R (stations x angles) at fractional station fi and angle th."""
    i = np.clip(np.floor(fi).astype(int), 0, len(R) - 2)
    u = np.clip(fi - i, 0, 1)
    fa = (th + math.pi) / (2 * math.pi) * R.shape[1]
    j = np.floor(fa).astype(int)
    v = fa - j
    j0, j1 = j % R.shape[1], (j + 1) % R.shape[1]
    return (R[i, j0] * (1 - v) + R[i, j1] * v) * (1 - u) + (R[i + 1, j0] * (1 - v) + R[i + 1, j1] * v) * u


def relax(R, raw, rounds, sink):
    for _ in range(rounds):
        R = 0.5 * R + 0.25 * (np.roll(R, 1, 1) + np.roll(R, -1, 1))
        R[1:-1] = 0.5 * R[1:-1] + 0.25 * (R[2:] + R[:-2])
        R = np.maximum(R, raw - sink)
    return R


class Form:
    """The body in one shape (key mix): maps of its torso, limbs, shoulder and neck, made when asked."""
    skin = C = rig = None
    down = None         # bone matrices, arms down
    cache = {}

    @classmethod
    def of(cls, P):
        k = hash(np.round(P[cls.skin.used], 6).tobytes())
        if k not in cls.cache:
            cls.cache[k] = cls(P)
        return cls.cache[k]

    def __init__(self, P):
        self.P, self.m = P, {}

    def get(self, k, fn):
        if k not in self.m:
            self.m[k] = fn()
        return self.m[k]

    # torso ---------------------------------------------------------
    def torso(self):
        return self.get("torso", self._torso)

    def _torso(self):
        sk, C, P = self.skin, self.C, self.P
        T = sk.T[(sk.warm[sk.T] < 0.5).all(1)]
        cy = np.interp(np.clip(ZS, 0.80, 1.33), C.sz, C.sy)
        for _ in range(12):
            cy[1:-1] = 0.5 * cy[1:-1] + 0.25 * (cy[2:] + cy[:-2])
        R, S = np.zeros((len(ZS), NT)), np.zeros((len(ZS), NT))
        for i, z in enumerate(ZS):
            Q = go.cut_points(P, T, np.array((0, 0, z)), np.array((0, 0, 1.0)))
            R[i], S[i] = section(np.stack([Q[:, 0], -(Q[:, 1] - cy[i])], 1))
        A = R - CLEFT * (R - S)
        dz = ZS[1] - ZS[0]
        chest = ZS > C.B["Hips"][2] + 0.06
        for i in range(len(ZS) - 2, -1, -1):        # under the bust the plate falls in no faster than UNDER_K; over it, OVER_K
            if chest[i]:
                A[i] = np.maximum(A[i], A[i + 1] - UNDER_K * dz)
        for i in range(1, len(ZS)):
            if chest[i]:
                A[i] = np.maximum(A[i], A[i - 1] - OVER_K * dz)
        return relax(A, A.copy(), 8, 0.0015), cy

    def on_torso(self, t, z, push):
        A, cy = self.torso()
        r = bil(A, (z - ZS[0]) / (ZS[1] - ZS[0]), t) + push
        return np.stack([r * np.sin(t), np.interp(z, ZS, cy) - r * np.cos(t), z * np.ones_like(r)], -1)

    def mid(self, X):
        return np.stack([0 * X[..., 0], np.interp(X[..., 2], ZS, self.torso()[1]), X[..., 2]], -1)

    # limbs ---------------------------------------------------------
    def limb(self, name):
        return self.get(name, lambda: self._limb(*LIMBS[name]))

    def _limb(self, a, b, s0, s1, ns, outer, front, arm):
        """Sections across the bone a -> b of the left limb, s in bone lengths; angle 0 = outer, + towards the front."""
        sk, P = self.skin, self.P
        A0, A1 = BONE[a], BONE[b]
        L = np.linalg.norm(A1 - A0)
        n = (A1 - A0) / L
        ex = np.array(outer, float)
        ex = unit(ex - n * (ex @ n))
        ey = np.array(front, float)
        ey = unit(ey - n * (ey @ n) - ex * (ey @ ex))
        w = sk.warm if arm else sk.wleg
        T = sk.T[(w[sk.T] > (0.35 if arm else 0.30)).all(1) & (P[sk.T][:, :, 0] > 0).all(1)]
        R = np.zeros((ns, NT))
        for i, s in enumerate(np.linspace(s0, s1, ns)):
            o = A0 + n * L * s
            Q = go.cut_points(P, T, o, n) - o
            Q = np.stack([Q @ ey, Q @ ex], 1)
            Q = Q[np.linalg.norm(Q, axis=1) < (0.085 if arm else 0.15)]
            R[i] = section(Q)[0] if len(Q) > 8 else R[i - 1]
        return dict(o=A0, n=n, L=L, ex=ex, ey=ey, s0=s0, ds=(s1 - s0) / (ns - 1), R=relax(R, R.copy(), 4, 0.0008))

    def on_limb(self, name, a, s, push):
        """a: angle (0 outer, + front), s: bone lengths."""
        m = self.limb(name)
        r = bil(m["R"], (s - m["s0"]) / m["ds"], a) + push
        s = s * np.ones_like(r)
        return m["o"] + m["n"] * (m["L"] * s)[..., None] + m["ex"] * (r * np.cos(a))[..., None] + m["ey"] * (r * np.sin(a))[..., None]

    def axis(self, name, X):
        m = self.limb(name)
        return m["o"] + m["n"] * ((X - m["o"]) @ m["n"])[..., None]

    # shoulder (arms down) -------------------------------------------
    def posed(self):
        def f():
            A = np.einsum("ng,gij->nij", self.skin.Wb / np.maximum(self.skin.Wb.sum(1), 1e-6)[:, None], self.down)
            return np.einsum("nij,nj->ni", A, np.hstack([self.P, np.ones((len(self.P), 1))]))[:, :3]
        return self.get("posed", f)

    def fan(self):
        return self.get("fan", self._fan)

    def _fan(self):
        """Radii round the left shoulder's joint: psi (along the arm's side, + front) x theta (0 up, + out and down); whole body and arm alone."""
        sk, X = self.skin, self.posed()
        ps, th = np.radians(np.arange(-96, 96.1, 4)), np.radians(np.arange(-72, 170.1, 4))
        left = (X[sk.T][:, :, 0] > 0).all(1)
        out = []
        for mask in (left, left & (sk.warm[sk.T] > 0.5).all(1)):
            bvh = BVHTree.FromPolygons([tuple(p) for p in X], [tuple(t) for t in sk.T[mask]])
            R = np.full((len(ps), len(th)), np.nan)
            for i, p in enumerate(ps):
                for j, h in enumerate(th):
                    hit = bvh.ray_cast(Vector(JOINT), Vector(fan_dir(p, h)), 0.16)
                    if hit[0] is not None:
                        R[i, j] = hit[3]
                ok = ~np.isnan(R[i])
                R[i] = np.interp(th, th[ok], R[i, ok]) if ok.any() else 0.05
            raw = R.copy()
            for _ in range(10):
                q = np.pad(R, 1, mode="edge")
                R = np.maximum(0.4 * R + 0.15 * (q[2:, 1:-1] + q[:-2, 1:-1] + q[1:-1, 2:] + q[1:-1, :-2]), raw - 0.001)
            out.append(R)
        return ps, th, out

    def on_fan(self, which, p, h, push):
        ps, th, R = self.fan()
        R = R[which]
        fi, fj = (p - ps[0]) / (ps[1] - ps[0]), (h - th[0]) / (th[1] - th[0])
        i, j = np.clip(np.floor(fi).astype(int), 0, len(ps) - 2), np.clip(np.floor(fj).astype(int), 0, len(th) - 2)
        u, v = np.clip(fi - i, 0, 1), np.clip(fj - j, 0, 1)
        r = (R[i, j] * (1 - v) + R[i, j + 1] * v) * (1 - u) + (R[i + 1, j] * (1 - v) + R[i + 1, j + 1] * v) * u
        return JOINT + fan_dir(p, h) * (r + push)[..., None]


def fan_dir(p, h):
    p, h = np.asarray(p, float), np.asarray(h, float)
    return np.stack([np.sin(h) * np.cos(p), -np.sin(p), np.cos(h) * np.cos(p)], -1)


BONE, JOINT, LIMBS = {}, None, {}


def prepare(rig, skin, C):
    global JOINT
    Form.skin, Form.C, Form.rig, Form.cache = skin, C, rig, {}
    for b in rig.data.bones:
        if not b.name.startswith("Right"):
            BONE[b.name[4:] if b.name.startswith("Left") else b.name] = np.array(b.head_local)
    up, fwd, out = (0, 0, 1), (0, -1, 0), (1, 0, 0)
    LIMBS.update(uarm=("UpperArm", "LowerArm", 0.10, 1.15, 30, up, fwd, True), farm=("LowerArm", "Hand", -0.25, 1.10, 36, up, fwd, True),
                 thigh=("UpperLeg", "LowerLeg", 0.15, 1.12, 34, out, fwd, False), shin=("LowerLeg", "Foot", -0.25, 1.00, 40, out, fwd, False))
    pg.reset_pose(rig)
    fp.arms_down(rig, 1.0)
    bpy.context.view_layer.update()
    Form.down = go.bone_mats(rig, skin.groups)
    JOINT = np.array(rig.pose.bones["LeftUpperArm"].head)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()


# ------------------------------------------------------------------ solids

def quads(nu, nv, mat, closed=False, rev=False):
    F = []
    for i in range(nu if closed else nu - 1):
        for j in range(nv - 1):
            q = (i * nv + j, ((i + 1) % nu) * nv + j, ((i + 1) % nu) * nv + j + 1, i * nv + j + 1)
            F.append((q[::-1] if rev else q, mat))
    return F


def normals(G, ref, closed=False):
    """Outward normals of a grid (away from ref) and whether its own winding already faces out."""
    Gp = np.concatenate([G[-1:], G, G[:1]]) if closed else G
    N = go.grid_normals(Gp)
    if closed:
        N = N[1:-1]
    ok = ((G - ref) * N).sum() > 0
    return (N if ok else -N), ok


def out_of(V, F, mat, ctr):
    """Faces turned away from ctr (one point per face)."""
    V = np.asarray(V)
    R = []
    for q, c in zip(F, ctr):
        p = V[list(q)]
        R.append((q if np.cross(p[2] - p[0], p[3 if len(q) > 3 else 1] - p[1 if len(q) > 3 else 0]) @ (p.mean(0) - c) * (1 if len(q) > 3 else -1) > 0 else q[::-1], mat))
    return R


class Mesh:
    """Grows vertices and faces."""

    def __init__(self):
        self.V, self.F, self.n = [], [], 0

    def add(self, V, F):
        V = np.asarray(V, float).reshape(-1, 3)
        self.V.append(V)
        self.F += [(tuple(self.n + int(k) for k in q), m) for q, m in F]
        self.n += len(V)

    def out(self):
        return np.vstack(self.V), self.F


def tube(M, V, C, mat, closed=False, around=False):
    """Skin of sections V (m, k, 3) about the centres C (m, 3); around: the sections are closed too."""
    m, k = V.shape[:2]
    X, F, ctr = V.reshape(-1, 3), [], []
    for i in range(m if closed else m - 1):
        for j in range(k if around else k - 1):
            F.append((i * k + j, ((i + 1) % m) * k + j, ((i + 1) % m) * k + (j + 1) % k, i * k + (j + 1) % k))
            ctr.append((C[i] + C[(i + 1) % m]) / 2)
    M.add(X, out_of(X, F, mat, ctr))


def tangent(P, closed):
    return unit(np.roll(P, -1, 0) - np.roll(P, 1, 0) if closed else np.gradient(P, axis=0))


def roll(M, P, N, inward, r, th, mat, closed):
    """A rolled edge along P: most of a tube round the rim. inward: direction from the rim into the plate, per point."""
    b = unit(np.cross(tangent(P, closed), N))
    s = np.sign((b * inward).sum(1))
    b = -b * np.where(s == 0, 1, s)[:, None]
    for _ in range(2):
        pad = np.concatenate([b[-1:], b, b[:1]]) if closed else np.concatenate([b[:1], b, b[-1:]])
        b = unit(0.5 * pad[1:-1] + 0.25 * (pad[2:] + pad[:-2]))
    c = P - N * (th / 2)
    tube(M, np.stack([c + b * (r * math.cos(a)) + N * (r * math.sin(a)) for a in np.radians((172, 112, 56, 0, -56, -112) if r > 0.00225 else (168, 84, 0, -84))], 1), c, mat, closed)


def wall(M, G, I, idx, mat, closed, inn):     # noqa: E741
    A, B = np.array([G[i] for i in idx]), np.array([I[i] for i in idx])
    inner = np.array([G[i + inn[0], j + inn[1]] for i, j in idx])
    m = len(idx)
    V = np.vstack([A, B])
    F = [(k, (k + 1) % m, m + (k + 1) % m, m + k) for k in range(m if closed else m - 1)]
    M.add(V, out_of(V, F, mat, [inner[q[0]] for q in F]))


def plate(M, G, ref, th=0.0025, mat=STEEL, bead=0.0020, sides="btlr", closed=False, lining=3, edge=EDGE):
    """A plate from its outer grid G: outer face, lining (rows from each edge, 99 = all), and on the sides named a rolled edge; plain walls
    on the others. Sides: b / t = first / last of the second index, l / r = first / last of the first. Returns the normals."""
    nu, nv = G.shape[:2]
    N, ok = normals(G, ref, closed)
    M.add(G, quads(nu, nv, mat, closed, not ok))
    I = G - N * th      # noqa: E741
    F = []
    for q, m in quads(nu, nv, mat, closed, ok):
        js, is_ = [k % nv for k in q], [k // nv for k in q]
        if min(min(js), nv - 1 - max(js)) < lining or (not closed and min(min(is_), nu - 1 - max(is_)) < lining):
            F.append((q, m))
    M.add(I, F)
    ii, jj = np.arange(nu), np.arange(nv)
    runs = {"b": [(i, 0) for i in ii], "r": [(nu - 1, j) for j in jj], "t": [(i, nv - 1) for i in ii[::-1]], "l": [(0, j) for j in jj[::-1]]}
    inn = {"b": (0, 1), "t": (0, -1), "l": (1, 0), "r": (-1, 0)}

    def rim(idx, shut):
        P = np.array([G[i] for i in idx])
        inw = np.array([G[i if closed else min(max(i, 1), nu - 2), min(max(j, 1), nv - 2)] for i, j in idx]) - P
        inw = np.where(np.linalg.norm(inw, axis=1)[:, None] < 1e-6, G.reshape(-1, 3).mean(0) - P, inw)
        roll(M, P, np.array([N[i] for i in idx]), inw, bead, th, edge, shut)
    if closed:
        for s in "bt":
            if s in sides and bead:
                rim(runs[s], True)
            else:
                wall(M, G, I, runs[s], mat, True, inn[s])
        return N
    if set(sides) >= set("btlr") and bead:
        rim([p for s in "brtl" for p in runs[s][:-1]], True)
        return N
    start = next(k for k in range(4) if "brtl"[k] not in sides or not bead)
    chain = []
    for s in ["brtl"[(start + k) % 4] for k in range(4)] + [None]:      # chains of neighbouring sides
        if s is not None and s in sides and bead:
            chain += runs[s] if not chain else runs[s][1:]
            continue
        if chain:
            rim(chain, False)
            chain = []
        if s is not None:
            wall(M, G, I, runs[s], mat, False, inn[s])
    return N


def ribbon(M, P, N, w, t, mat, closed=False, lift=0.0):
    """A strap lying along P with normals N: crowned section, its edges in."""
    P = P + N * lift
    A = unit(np.cross(N, tangent(P, closed)))
    prof = ((-1.0, -0.0006), (-0.90, t), (0.90, t), (1.0, -0.0006))
    V = np.stack([P + A * (a * w / 2) + N * h for a, h in prof], 1)
    tube(M, V, P - N * 0.02, mat, closed)
    if not closed:
        for i, s in ((0, 1), (len(P) - 1, -1)):
            M.add(V[i], out_of(V[i], [(0, 1, 2, 3)], mat, [V[i].mean(0) + tangent(P, False)[i] * s]))


def loopt(M, P, n, r, mat, sides=4):
    B = unit(np.cross(tangent(P, True), n))
    tube(M, np.stack([P + B * (r * math.cos(a)) + n * (r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, sides, endpoint=False)], 1), P, mat, True, True)


def bar(M, a, b, n, r, mat):
    s = np.cross(n, unit(b - a))
    V = np.array([q + s * (r * math.cos(k)) + n * (r * math.sin(k)) for q in (a, b) for k in np.radians((20, 90, 160, 270))])
    F = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (0, 1, 2, 3), (4, 5, 6, 7)]
    M.add(V, out_of(V, F, mat, [(a + b) / 2] * 6))


def buckle(M, p, n, along, w, h, mat=BUCKLE, r=0.0017, z=0.0030):
    """A real buckle on a strap: rounded frame, bar and tongue. along: the strap's direction; w along it, h across."""
    n = unit(np.asarray(n, float))
    x = unit(along - n * (along @ n))
    y = np.cross(n, x)
    c = 0.28 * min(w, h)
    pts = [p + x * (sx * (w / 2 - c) + c * math.cos(a * D2)) + y * (sy * (h / 2 - c) + c * math.sin(a * D2)) + n * z
           for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for a in (a0 + 14, a0 + 76)]
    loopt(M, np.array(pts), n, r, mat)
    bar(M, p - y * h / 2 + n * z, p + y * h / 2 + n * z, n, r * 0.8, mat)
    bar(M, p + n * (z + 0.0012), p + x * (w / 2 + 0.001) + n * (z + 0.0018), n, r * 0.75, mat)


def rivet(M, p, n, mat=EDGE, r=0.0040, h=0.0024, m=7):
    M.add(*go.disc(p - n * 0.0008, n, ((r, 0), (r * 0.80, h * 0.75)), m, mat))


def at_grid(G, u, v):
    """Point of a grid at fractions u, v (0..1)."""
    return go.sample(G, u * (G.shape[0] - 1), v * (G.shape[1] - 1))


def line(G, N, us, vs):
    return np.array([at_grid(G, u, v) for u, v in zip(us, vs)]), unit(np.array([at_grid(N, u, v) for u, v in zip(us, vs)]))


def groove(M, G, N, us, vs, w=0.0012, t=0.0006, mat=DARK):
    """A thin raised line on a plate (engraving, slit, inlay), tapering at both ends."""
    P, Q = line(G, N, us, vs)
    A = unit(np.cross(Q, np.gradient(P, axis=0)))
    k = w * np.sin(math.pi * np.linspace(0.06, 0.94, len(P)))[:, None] ** 0.6
    tube(M, np.stack([P - A * k - Q * 0.0009, P + Q * (t + 0.0006), P + A * k - Q * 0.0009], 1), P - Q * 0.01, mat + FLAT)


class Kit:
    """Duck-typed cl.Deco: items (functions of a Form), each with its weights."""

    def __init__(self, ghost):
        self.L, self.skin = ghost, ghost.skin
        self.items, self.v, self.f, self.W, self.tag, self.free = [], [], [], [], [], []
        self.S0 = Form.of(self.skin.P0)

    def add(self, fn, w, tag=0, free=None):
        V, F = fn(self.S0)
        b = len(self.v)
        self.items.append(fn)
        self.v += [tuple(p) for p in V]
        for q, m in F:
            q = tuple(b + k for k in dict.fromkeys(q))
            if len(q) > 2:
                self.f.append((q, m % FLAT, q, m < FLAT))
        self.W.append(w(V) if callable(w) else self.const(w, len(V)))
        self.tag += [tag] * len(V)
        self.free += list(free) if free is not None else [0.0] * len(V)
        return V

    def const(self, w, n, side=1):
        W = np.zeros((n, len(self.skin.groups)))
        for k, x in w.items():
            W[:, self.skin.groups.index(k if k in self.skin.groups else ("Left" if side > 0 else "Right") + k)] = x
        return W

    def both(self, fn, w, tag=0, sides=(1, -1)):
        """fn builds the left one; the right is its mirror (fn takes the side for what differs)."""
        for s in sides:
            def g(S, s=s):
                V, F = fn(S, s)
                return (V, F) if s > 0 else (V * (-1, 1, 1), [(q[::-1], m) for q, m in F])
            self.add(g, (lambda V, s=s: w(V, s)) if callable(w) else (lambda V, s=s: self.const(w, len(V), s)), tag if s > 0 else -tag)

    def place(self):
        S = Form.of(self.L.last[0])
        return np.vstack([fn(S)[0] for fn in self.items])

    def weights(self, _):
        return np.vstack(self.W)


def made(fn):
    """fn(M, S, side) that fills a Mesh -> fn(S, side=1) -> (V, F)."""
    def g(S, side=1):
        M = Mesh()
        fn(M, S, side)
        return M.out()
    return g


# ------------------------------------------------------------------ chest: arming clothes, cuirass, gorget

E_BREAST, E_BACK, E_PLACK = 0.0100, 0.0080, 0.0148      # m from the measured body to the outer face
CHEST_W, PLACK_W = {"UpperChest": 0.65, "Chest": 0.35}, {"Chest": 0.65, "Spine": 0.35}
T_SIDE = 1.60       # rad: where breast and back meet


def cols(a, b, n, at=(), tight=0.35):
    """n column positions from a to b, closer round each of `at`."""
    x = np.linspace(a, b, 400)
    d = 1 + sum(np.exp(-((x - c) / (0.10 * abs(b - a))) ** 2) / tight for c in at)
    s = np.concatenate([[0], np.cumsum((d[1:] + d[:-1]) / 2)])
    return np.interp(np.linspace(0, s[-1], n), s, x)


def rowsv(n, k=0.06):
    """Row positions 0..1 with a tight row at each end."""
    return np.concatenate([[0.0], np.linspace(k, 1 - k, n - 2), [1.0]])


def tent(x, w):
    return np.maximum(0, 1 - np.abs(x) / w)


def soft(x, w):
    """A rounded ridge of half width w."""
    return np.exp(-(x / w) ** 2)


def torso_grid(S, us, vs, lo, hi, push):
    t, v = np.meshgrid(us, vs, indexing="ij")
    z = lo(t) + (hi(t) - lo(t)) * v
    return S.on_torso(t, z, push(t, z, v))


def side_in(t):
    """The cuirass thins out under the arms."""
    return 0.0024 * soft(wrap(t) - 1.57, 0.30)


def breast_lo(t):
    return 1.060 + 0 * t


def breast_hi(t):
    """Neckline, up to the shoulder, then the armhole down to the side."""
    a = np.abs(t)
    neck = 1.336 + 0.024 * sst(0.10, 0.72, a)
    return neck - 0.136 * sst(0.84, 1.40, a) - 0.008 * sst(1.2, T_SIDE, a)


def back_hi(t):
    a = np.abs(math.pi - np.abs(t))      # 0 at the spine
    return 1.372 - 0.004 * sst(0.0, 0.6, a) - 0.142 * sst(0.72, 1.32, a) - 0.010 * sst(1.2, 1.6, a)


def keel(t, z):
    """The breastplate's ridge: crisp, highest under the bust line, fading to the neck."""
    return 0.0075 * tent(t, 0.20) ** 1.5 * sst(1.345, 1.26, z) + 0.0020 * tent(t, 0.05) * sst(1.335, 1.30, z)


def breast_grid(S):
    us = cols(-T_SIDE, T_SIDE, 89, (0.0,), 0.5)

    def push(t, z, v):
        hi = breast_hi(t)
        band = sst(0.022, 0.018, hi - z) - sst(0.0, -0.004, hi - z)        # a raised border along the neck and the armholes
        f = 0
        for c in (0.42, 0.86):        # flutes fanning up from the waist over the bust (they break the globes into planes)
            f = f + 0.0030 * soft(np.abs(t) - c * (0.45 + 0.55 * sst(1.12, 1.30, z)), 0.050) * sst(1.13, 1.19, z) * sst(1.335, 1.27, z + 0.02 * (c > 0.5))
        room = 0.0050 * soft(np.abs(t) - 1.05, 0.24) * sst(0.10, 0.03, hi - z)      # the armhole's corner: with the arms up the breast rises into it
        return E_BREAST - side_in(t) + keel(t, z) + f + room + 0.0013 * np.clip(band, 0, 1)
    vs = np.concatenate([np.linspace(0, 0.80, 25), np.linspace(0.83, 0.955, 7), [0.975, 1.0]])
    return torso_grid(S, us, vs, breast_lo, breast_hi, push)


def plack_hi(t):
    """Cusped top edge: an ogee up between the breasts, a scallop under each, up again at the sides."""
    a = np.abs(t)
    return 1.140 + 0.060 * tent(a, 0.42) ** 1.6 + 0.012 * sst(0.45, 1.0, a)


def plack_lo(t):
    return 1.062 - 0.012 * soft(t, 0.34)


def plack_grid(S):
    us = cols(-T_SIDE + 0.02, T_SIDE - 0.02, 79, (0.0,), 0.3)

    def push(t, z, v):
        f = 0
        k = (z - 1.045) / 0.10
        for c in np.linspace(0.30, 0.95, VAR["flutes"]) if VAR["flutes"] else ():      # flutes fanning out of the waist's point
            f = f + 0.0030 * soft(np.abs(t) - c * (0.35 + 0.65 * k), 0.055) * sst(1.0, 0.80, v) * sst(0.0, 0.18, v)
        edge = sst(0.014, 0.011, plack_hi(t) - z)
        return E_PLACK - side_in(t) + 0.85 * keel(t, z) + f + 0.0012 * edge + 0.0052 * (1 - sst(0.0, 0.35, v)) ** 2
    return torso_grid(S, us, rowsv(20, 0.04), plack_lo, plack_hi, push)


def back_grid(S):
    us = cols(T_SIDE - 0.08, 2 * math.pi - T_SIDE + 0.08, 57, (math.pi,), 0.5)

    def push(t, z, v):
        a = t - math.pi
        return E_BACK - side_in(t) + 0.0030 * tent(a, 0.14) ** 1.3 + 0.0022 * soft(np.abs(a) - 0.62 - 0.55 * (1.30 - z), 0.06) * sst(1.36, 1.28, z) * sst(1.09, 1.16, z) \
            + 0.0090 * (1 - sst(0.0, 0.25, v)) ** 2
    vs = np.concatenate([[0, 0.03], np.linspace(0.09, 0.94, 22), [0.975, 1.0]])
    return torso_grid(S, us, vs, lambda t: 1.064 + 0.012 * soft(t - math.pi, 0.5), back_hi, push)


TOP_C = np.array((0.0, 0.030, 1.285))


def top_map(S):
    """Skin of the shoulders and the neck's foot round TOP_C: azimuth x elevation, rays from outside; evened."""
    def f():
        sk, P = S.skin, S.P
        H = [i for i, g in enumerate(sk.groups) if g == "Head"]
        T = sk.T[(sk.Wb[sk.T][:, :, H].sum(2) < 0.3).all(1) & (P[sk.T][:, :, 2] > 1.10).all(1)]
        bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T])
        es = np.linspace(-5, 72, 40) * D2
        R = np.zeros((40, 96))
        for j, t in enumerate(np.linspace(-math.pi, math.pi, 96, endpoint=False)):
            for i, e in enumerate(es):
                d = Vector(sph(t, e))
                h = bvh.ray_cast(Vector(TOP_C) + d * 0.25, -d, 0.25)
                R[i, j] = min(0.25 - h[3] if h[0] is not None else 0.0, 0.145)
            R[:, j] = np.where(R[:, j] > 0.02, R[:, j], R[R[:, j] > 0.02, j].min())
        return es, relax(R, R.copy(), 12, 0.0012)
    return S.get("top", f)


def top_pt(S, t, e, ease):
    es, R = top_map(S)
    G = TOP_C + sph(t, e) * bil(R, (e - es[0]) / (es[1] - es[0]), (t + math.pi) % (2 * math.pi) - math.pi)[..., None]
    N, _ = normals(G, TOP_C, True)
    for _ in range(4):
        q = np.pad(N, ((0, 0), (1, 1), (0, 0)), mode="edge")
        N = unit(0.4 * N + 0.15 * (np.roll(N, 1, 0) + np.roll(N, -1, 0) + q[:, 2:] + q[:, :-2]))
    return G + N * np.asarray(ease)[..., None]


def neck_map(S):
    """Hulls of the neck's sections along Neck -> Head."""
    def f():
        sk, P = S.skin, S.P
        a, b = BONE["Neck"], BONE["Head"]
        n = unit(b - a)
        ey = unit(np.array((0, -1.0, 0)) - n * -n[1])
        ex = np.array((1.0, 0, 0))
        T = sk.T[(np.abs(P[sk.T][:, :, 0]) < 0.085).all(1) & (P[sk.T][:, :, 2] > 1.34).all(1) & (sk.warm[sk.T] < 0.4).all(1)]
        hs = np.linspace(-0.030, 0.070, 14)
        R = np.zeros((14, NT))
        for i, h in enumerate(hs):
            Q = go.cut_points(P, T, a + n * h, n) - (a + n * h)
            Q = np.stack([Q @ ex, Q @ ey], 1)
            R[i] = section(Q[np.linalg.norm(Q, axis=1) < 0.085])[0]
        R = np.clip(R, 0.030, 0.056)
        return a, n, ex, ey, hs, relax(R, R.copy(), 4, 0.0005)
    return S.get("neck", f)


def on_neck(S, t, h, push):
    a, n, ex, ey, hs, R = neck_map(S)
    r = bil(R, (h - hs[0]) / (hs[1] - hs[0]), t) + push
    return a + n * (h * np.ones_like(r))[..., None] + ex * (r * np.sin(t))[..., None] + ey * (r * np.cos(t))[..., None]


def flange_e(t):
    """Elevation of the gorget's lower edge: a point down the front and the back, short on the shoulders."""
    a = np.abs(t)
    return (47.2 - 28.2 * soft(a, 0.62) - 20.2 * soft(math.pi - a, 0.70)) * D2


def gorget(M, S, side=1):
    us = np.linspace(-math.pi, math.pi, 65)[:-1]
    t, v = np.meshgrid(us, rowsv(9, 0.07), indexing="ij")
    F = top_pt(S, t, flange_e(t) + (50 * D2 - flange_e(t)) * v, 0.0138 - 0.0034 * (1 - v) * soft(np.abs(t) - 1.57, 0.5))      # close to the shoulder at the sides
    t2, h = np.meshgrid(us, np.array((0.010, 0.016, 0.021, 0.026)), indexing="ij")
    N2 = on_neck(S, t2, h, 0.0132 - 0.0022 * (h - 0.010) / 0.016)
    k = np.array((0.30, 0.62, 0.86))[None, :, None]      # the sweep from one to the other
    A, B = F[:, -1:], N2[:, :1]
    Ta, Tb = (F[:, -1:] - F[:, -2:-1]) * 3.0, (N2[:, 1:2] - N2[:, :1]) * 4.0
    mid_ = (2 * k ** 3 - 3 * k ** 2 + 1) * A + (k ** 3 - 2 * k ** 2 + k) * Ta + (3 * k ** 2 - 2 * k ** 3) * B + (k ** 3 - k ** 2) * Tb
    G = np.concatenate([F, mid_, N2], 1)
    for _ in range(2):
        Q = 0.5 * G + 0.25 * (np.roll(G, 1, 0) + np.roll(G, -1, 0))
        G[:, 9:12] = (0.5 * Q + 0.25 * (np.roll(Q, 1, 1) + np.roll(Q, -1, 1)))[:, 9:12]
    N = plate(M, G, np.array((0, 0.045, 1.36)) * np.ones_like(G) * (1, 1, 0) + G * (0, 0, 1) - (0, 0, 0.03), bead=0.0022, sides="bt", closed=True, lining=2)
    for a in np.radians((-36, 36, 180)):
        i = int(round((a + math.pi) / (2 * math.pi) * 64)) % 64
        rivet(M, G[i, 2], N[i, 2], r=0.0046)
    v = rowsv(7, 0.10)[None, :]
    h = 0.012 + (0.039 + 0.010 * (1 - np.cos(us)) / 2 - 0.012)[:, None] * v        # the inner lame, higher behind
    G = on_neck(S, np.repeat(us[:, None], 7, 1), h, 0.0072 + 0.0014 * v)
    plate(M, G, G * (0, 0, 1) + (0, 0.045, 0), th=0.0022, bead=0.0019, sides="t", closed=True, lining=3)


def shoulder_strap(M, S, side=1):
    """Leather strap over the shoulder, from the back to the breastplate, with its buckle in front."""
    f = np.linspace(84, -66, 25) * D2
    d = np.stack([np.full(25, 0.64), -0.768 * np.sin(f), 0.768 * np.cos(f)], 1)
    es, R = top_map(S)
    X = TOP_C + d * bil(R, (np.arcsin(d[:, 2]) - es[0]) / (es[1] - es[0]), np.arctan2(d[:, 0], -d[:, 1]))[:, None]
    Tn = unit(np.gradient(X, axis=0))
    N = unit(d - Tn * (d * Tn).sum(1)[:, None])
    for _ in range(3):
        N = unit(N + np.roll(N, 1, 0) * (np.arange(25) > 0)[:, None] + np.roll(N, -1, 0) * (np.arange(25) < 24)[:, None])
    X = X + N * np.interp(np.arange(25), (0, 4, 8, 17, 21, 24), (0.0135, 0.0118, 0.0068, 0.0068, 0.0096, 0.0104))[:, None]
    ribbon(M, X, N, 0.022, 0.0024, LEATHER)
    buckle(M, X[3], N[3], Tn[3], 0.020, 0.026)
    rivet(M, X[0] + N[0] * 0.0018, N[0], BUCKLE, r=0.0040)


def cuirass(K):
    K.add(made(lambda M, S, s: cuirass_back(M, S)), CHEST_W)
    K.add(made(lambda M, S, s: cuirass_breast(M, S)), CHEST_W)
    K.add(made(lambda M, S, s: cuirass_plackart(M, S)), PLACK_W)
    K.add(made(gorget), {"UpperChest": 0.80, "Neck": 0.20})
    K.both(made(shoulder_strap), {"UpperChest": 0.55, "Shoulder": 0.45})


def cuirass_back(M, S):
    G = back_grid(S)
    N = plate(M, G, S.mid(G), bead=0.0021, sides="bt", lining=3)
    for x in (-0.72, 0.72):
        groove(M, G, N, np.full(16, 0.5 + x * 0.36), np.linspace(0.10, 0.80, 16), 0.0009, 0.0005)


def cuirass_breast(M, S):
    G = breast_grid(S)
    N = plate(M, G, S.mid(G), bead=0.0024, sides="rtl", lining=3)
    groove(M, G, N, np.linspace(0.05, 0.95, 70), np.full(70, 0.79), 0.0011, 0.0004, ink())
    if LOOKS[LOOK]["engraved"]:
        for s in (1, -1):
            scroll(M, G, N, 0.5 + s * 0.175, 0.80, s * 0.085, 0.16)
            groove(M, G, N, 0.5 + s * np.linspace(0.012, 0.30, 40), 0.915 - 0.03 * np.sin(np.linspace(0, math.pi, 40)), 0.0011, 0.0008, gold())


def cuirass_plackart(M, S):
    G = plack_grid(S)
    N = plate(M, G, S.mid(G), bead=0.0023, lining=3)
    rivet(M, at_grid(G, 0.5, 0.90), unit(at_grid(N, 0.5, 0.90)), knob(), r=0.0058, h=0.0040, m=12)
    for s in (1, -1):
        for v in (0.30, 0.78):
            rivet(M, at_grid(G, 0.5 + s * 0.455, v), unit(at_grid(N, 0.5 + s * 0.455, v)))
        if LOOKS[LOOK]["engraved"]:
            scroll(M, G, N, 0.5 + s * 0.13, 0.55, s * 0.07, 0.34)
            scroll(M, G, N, 0.5 + s * 0.27, 0.45, s * 0.06, 0.30)
    # side straps that close it on the backplate
    for s in (1, -1):
        for z in (1.100, 1.135):
            t = s * np.linspace(1.36, 1.95, 13)
            e = np.interp(np.abs(t), (1.36, T_SIDE - 0.04, T_SIDE + 0.02, 1.95), (E_PLACK + 0.0002, E_PLACK + 0.0002, E_PLACK - 0.001, E_BACK + 0.0004)) - side_in(t) * 0.8
            P = S.on_torso(t, np.full(13, z), e)
            Q = unit(P - S.mid(P))
            ribbon(M, P, Q, 0.013, 0.0020, LEATHER)
            buckle(M, P[3], Q[3], P[4] - P[2], 0.014, 0.017, r=0.0014, z=0.0026)


def scroll(M, G, N, u, v, du, dv):
    """An S scroll inlaid on a plate: two spirals turned half round from each other, and two leaves."""
    k = np.linspace(0, 1, 30)
    a = -0.5 * math.pi + 3.1 * math.pi * k
    r = 1 - 0.86 * k ** 0.85
    x, y = r * np.cos(a), 1 + r * np.sin(a)       # from (0, 0), curling up
    X, Y = np.concatenate([-x[::-1], x[1:]]), np.concatenate([-y[::-1], y[1:]])
    groove(M, G, N, u + du * 0.36 * X + du * 0.16 * Y, v + dv * 0.36 * Y, 0.0017, 0.0010, gold())
    for s in (1, -1):
        q = np.linspace(0, 1, 14)
        groove(M, G, N, u + s * du * (0.50 * q - 0.30 * q ** 2), v + s * dv * (-0.10 - 0.55 * q), 0.0019, 0.0008, gold())


def cut_arming(C):
    """Collar and armholes of the arming coat: what the cuirass leaves in sight (under a breastplate that bridges the bust it came through)."""
    def d(P, w):
        a, h, bt = C.torso(P)
        lo = lerp(1.19 - 0.37 * sst(0.055, 0.105, a), 0.90, bt)
        return cl.no_limbs(np.minimum((h - lo) * C.M["nipH"], C.B["Neck"][2] + 0.004 - P[:, 2]), w, cj.SHIRT_ARM)
    return d


def arming(C, skin, NP):
    """Mail collar and sleeves under the plates."""
    return [cj.layer(skin, C, cut_arming(C), 0.0034, NP, torso=True, split=False, trim=0, mats=(MAIL, MAIL)),
            cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=(0.36, 0.36), arm=cj.SLEEVE_ARM)), 0.0042, NP, trim=0.009, mats=(MAIL, TRIM))]


def arming_hem(M, S, side=1):
    """Padded hem under the cuirass: its lower edge is finished when nothing is worn below."""
    us = np.linspace(-math.pi, math.pi, 65)[:-1]
    G = torso_grid(S, us, np.array((0, 0.06, 0.5, 1.0)), lambda t: (1.040 if LOOK != "Juego" else 1.012) + 0 * t, lambda t: 1.112 + 0 * t, lambda t, z, v: 0.0040 + 0 * t)
    plate(M, G, S.mid(G), th=0.0016, mat=PAD, bead=0.0016, sides="b", closed=True, lining=2, edge=TRIM)


def skin_w(K, bones):
    """The skin's own weights, only these bones."""
    sk = K.skin

    def w(V):
        A = cl.nearest_weights(sk, sk.P0, V)
        A[:, [i for i, g in enumerate(sk.groups) if g not in bones]] = 0
        return A / np.maximum(A.sum(1), 1e-6)[:, None]
    return w


def chest(C, body, rig, skin, keys):
    """The whole slot: cuirass, gorget, pauldrons and the arms down to the elbow."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = go.Ghost(skin)
    K = Kit(ghost)
    cuirass(K)
    K.add(made(arming_hem), skin_w(K, ("Hips", "Spine", "Chest", "UpperChest")))
    pauldrons(K, skin)
    K.both(made(rerebrace), {"UpperArm": 1.0})
    K.both(made(couter_lames(True)), {"UpperArm": 1.0})
    K.both(made(couter_lames(False)), {"LowerArm": 1.0})
    K.both(made(couter), {"UpperArm": 0.5, "LowerArm": 0.5})
    ob = piece("chest", body, rig, skin, arming(C, skin, NP) + [ghost], [K], keys)
    still_mail(ob)
    return ob


def still_mail(ob):
    """The mail under the plates turns with them: with the skin's weights an arm forward or up pushed it through the breastplate."""
    me = ob.data
    S = Form.of(Form.skin.P0)
    cy = S.torso()[1]
    g = {v.index: v for v in ob.vertex_groups}
    for i in {i for p in me.polygons if me.materials[p.material_index].name.startswith("placas_malla") for i in p.vertices}:
        x, y, z = me.vertices[i].co
        t = math.atan2(x, np.interp(z, ZS, cy) - y)
        a = abs(wrap(t))
        f = float(sst(0.022, 0.055, (breast_hi(np.array(t)) if a < T_SIDE else back_hi(np.array(t))) - z))
        if f <= 0 or z < 1.06:
            continue
        w = {g[x_.group].name: x_.weight * (1 - f) for x_ in me.vertices[i].groups}
        for n, q in CHEST_W.items():
            w[n] = w.get(n, 0) + q * f
        top = dict(sorted(w.items(), key=lambda e: -e[1])[:4])
        for n in w:
            ob.vertex_groups[n].remove([i])
        for n, q in top.items():
            ob.vertex_groups[n].add([i], q / sum(top.values()), "REPLACE")


# ------------------------------------------------------------------ pauldrons

PAUL = dict(L=dict(cap=(-9, -8, 66), reach=(80, 68), dome=0.027, stand=0.020, h=27, ov=11, wrap=0.5),
            R=dict(cap=(-18, -8, 62), reach=(72, 64), dome=0.024, stand=0.020, h=28, ov=11, wrap=0.5))


def pauldron_parts(S, side):
    st = PAUL["L" if side > 0 else "R"]
    n = VAR["lames"][0 if side > 0 else 1]
    rf, rb = (a * D2 for a in st["reach"])
    i0, i1, b0 = (a * D2 for a in st["cap"])
    reach = max(rf, rb)

    def bot(p):
        return b0 + 13 * D2 * np.cos(0.5 * math.pi * np.minimum(1, np.abs(p) / reach)) + (24 * D2 if side > 0 else 14 * D2) * np.maximum(p, 0) / rf

    def inner(p):
        return i0 + (i1 - i0) * (np.abs(p) / np.where(p > 0, rf, rb)) ** 2
    out = []
    ps = cols(-rb, rf, 41, (0.0,), 0.4)
    p, v = np.meshgrid(ps, np.concatenate([[0, 0.03], np.linspace(0.09, 0.91, 15), [0.965, 1.0]]), indexing="ij")
    h = inner(p) + (bot(p) - inner(p)) * v
    sideways = np.cos(0.5 * math.pi * np.minimum(1, np.abs(p) / reach)) ** 0.5
    rib = 0.0058 * tent(p, 9 * D2) ** 1.2
    band = np.clip(sst(0.80, 0.83, v) - sst(0.985, 1.0, v), 0, 1)
    push = 0.008 + st["stand"] * (0.42 + 0.58 * sst(0.0, 0.40, v)) + 0.005 * v + st["dome"] * np.sin(math.pi * np.minimum(v, 1)) ** 0.9 * sideways + rib * sst(0.05, 0.25, v) + 0.0013 * band
    out.append((S.on_fan(0, p, h, push), None, "brtl"))
    prev = bot
    for k in range(n):
        lo = (lambda q: lambda p: q(p) - st["ov"] * D2)(prev)
        wr = st["wrap"] * D2 * (k + 1)
        w0, w1 = -(rb + wr), rf + wr
        x = lambda p, w0=w0, w1=w1: np.where(p > 0, p / w1, p / w0)       # noqa: E731
        hi = (lambda q, x=x: lambda p: q(p) + (st["h"] - st["ov"]) * D2 * (0.78 + 0.22 * oval(x(p), 0, 1.0, 2.4)))(prev)      # crescents: riveted together at the ends
        ps = cols(w0, w1, 35, (0.0,), 0.4)
        p, v = np.meshgrid(ps, np.concatenate([np.linspace(0, 0.86, 7), [0.95, 1.0]]), indexing="ij")
        h = lo(p) + (hi(p) - lo(p)) * v
        push = 0.008 + st["stand"] - 0.0055 + 0.0036 * k + 0.0120 * v * (0.35 + 0.65 * oval(x(p), 0, 1.02, 2.4)) + 0.0052 * tent(p, 9 * D2) ** 1.2 * sst(0.1, 0.4, v)
        out.append((S.on_fan(1, p, h, push), 1.0, "rtl"))
        prev = hi
    return out


def pauldrons(K, skin):
    M4 = Form.down
    gi = {g: skin.groups.index("Left" + g) for g in ("Shoulder", "UpperArm")}

    def cap_w(X):       # posed: the cap leans a little with the arm
        u = np.clip(np.arctan2(X[:, 0] - JOINT[0], X[:, 2] - JOINT[2]) / (50 * D2), 0, 1)
        return 0.25 * u * u * (3 - 2 * u)
    for side in (1, -1):
        n = VAR["lames"][0 if side > 0 else 1]
        for k in range(n + 1):
            share = lerp(0.32, 0.66, (k - 1) / max(n - 1, 1))      # more and the lames end in the cheek with the arms up

            def build(S, k=k, side=side):
                G, w, sides = pauldron_parts(S, side)[k]
                M = Mesh()
                ref = JOINT * np.ones_like(G) - (0.03, 0, 0)
                N = plate(M, G, ref, th=0.0032, bead=0.0026, sides=sides, lining=99 if k in (0, n) else 3)
                for u in (0.055, 0.945):
                    rivet(M, at_grid(G, u, 0.80 if k else 0.86), unit(at_grid(N, u, 0.80 if k else 0.86)), r=0.0046)
                if k == 0:
                    c = np.interp(0, (-PAUL["L" if side > 0 else "R"]["reach"][1], PAUL["L" if side > 0 else "R"]["reach"][0]), (0, 1))
                    P, Q = at_grid(G, 0.5, 0.90), unit(at_grid(N, 0.5, 0.90))
                    M.add(*go.disc(P - Q * 0.002, Q, ((0.0125, 0), (0.0125, 0.0034), (0.0105, 0.0050), (0.0085, 0.0042), (0.0050, 0.0078), (0.0018, 0.0090)), 18, EDGE))
                    if LOOKS[LOOK]["engraved"]:
                        for x, d in ((0.27, 0.13), (0.73, -0.13)):
                            scroll(M, G, N, x, 0.62, d, 0.25)
                elif LOOKS[LOOK]["engraved"]:
                    groove(M, G, N, np.linspace(0.08, 0.92, 50), np.full(50, 0.74), 0.0010, 0.0008, gold())
                return M.out()

            def rest(S, k=k, side=side, build=build, share=share):
                V, F = build(S)
                w = cap_w(V) if k == 0 else np.full(len(V), share)
                W = np.zeros((len(V), len(skin.groups)))
                W[:, gi["Shoulder"]], W[:, gi["UpperArm"]] = 1 - w, w
                R = go.unpose(V, W, M4)
                return (R, F) if side > 0 else (R * (-1, 1, 1), [(q[::-1], m) for q, m in F])

            def weights(V, k=k, side=side, build=build, share=share):
                X = build(K.S0)[0]
                w = cap_w(X) if k == 0 else np.full(len(X), share)
                W = np.zeros((len(X), len(skin.groups)))
                s = "Left" if side > 0 else "Right"
                W[:, skin.groups.index(s + "Shoulder")], W[:, skin.groups.index(s + "UpperArm")] = 1 - w, w
                return W
            K.add(rest, weights)


# ------------------------------------------------------------------ arms: rerebrace and couter (chest), vambrace and gauntlet (hands)

def limb_grid(S, name, aa, vs, lo, hi, push, wrist=None):
    """wrist: from this s on the plate keeps that section (the hulls past it take the thumb's root in)."""
    a, v = np.meshgrid(aa, vs, indexing="ij")
    s = lo(a) + (hi(a) - lo(a)) * v
    G = S.on_limb(name, a, s if wrist is None else np.minimum(s, wrist), push(a, s, v))
    if wrist is not None:
        m = S.limb(name)
        G = G + m["n"] * (m["L"] * np.maximum(s - wrist, 0))[..., None]
    return G


def oval(a, c, w, e=2.6):
    """1 in the middle to 0 at the ends of a lens of half width w."""
    return np.maximum(1 - np.minimum(np.abs((a - c) / w), 1) ** e, 0) ** (1 / e)


def strap_round(M, S, name, s, a0, a1, push, w=0.012, at=None, n=17, closed=False):
    """A strap round a limb at s between two angles, its buckle at `at` (0..1)."""
    a = np.linspace(a0, a1, n, endpoint=not closed)
    P = S.on_limb(name, a, np.full(n, s), push(a) if callable(push) else np.full(n, push))
    Q = unit(P - S.axis(name, P))
    ribbon(M, P, Q, w, 0.0020, LEATHER, closed)
    if at is not None:
        k = int(round(at * (n - 1)))
        buckle(M, P[k], Q[k], P[min(k + 1, n - 1)] - P[max(k - 1, 0)], w * 1.15, w * 1.35, r=0.0014, z=0.0026)


def rerebrace(M, S, side):
    aa = np.linspace(-100, 100, 25) * D2
    G = limb_grid(S, "uarm", aa, rowsv(10), lambda a: 0.40 + 0 * a, lambda a: 0.800 - 0.035 * (np.abs(a) / 1.75) ** 2,
                  lambda a, s, v: 0.0085 - 0.0025 * (np.abs(a) / 1.75) ** 3 + 0.0025 * sst(0.80, 1.0, v) + 0.0020 * tent(a, 0.22) * sst(0.0, 0.2, v))
    plate(M, G, S.axis("uarm", G), bead=0.0019, sides="rtl")
    strap_round(M, S, "uarm", 0.66, 96 * D2, 264 * D2, lambda a: np.interp(np.degrees(a), (96, 108, 252, 264), (0.0064, 0.0044, 0.0044, 0.0064)), at=0.12)


ELBOW_A = -58 * D2      # the cop's middle: between the outer side (0) and the elbow's tip (-90)


def couter(M, S, side):
    # cop
    aa = np.concatenate([[-1.0], np.linspace(-0.95, 0.95, 25), [1.0]]) * 1.35 + ELBOW_A
    ov = lambda a: 0.30 + 0.70 * oval(a, ELBOW_A, 1.36, 2.2)     # noqa: E731
    G = limb_grid(S, "farm", aa, rowsv(15, 0.05), lambda a: 0.005 - 0.205 * ov(a), lambda a: 0.005 + 0.205 * ov(a),
                  lambda a, s, v: 0.0120 + 0.0085 * (1 - ((a - ELBOW_A) / 1.36) ** 2) * np.maximum(1 - (2 * v - 1) ** 2, 0) ** 0.8
                  + 0.0035 * tent(a - ELBOW_A, 0.30) * np.sin(math.pi * v) + 0.0030 * tent(v - 0.5, 0.09) * oval(a, ELBOW_A, 1.36, 2.2))
    N = plate(M, G, S.axis("farm", G), bead=0.0021)
    # small wing on the outer front, riveted on the cop
    a0, a1 = ELBOW_A + 0.95, ELBOW_A + 2.05
    aa = np.linspace(a0, a1, 13)
    x = lambda a: (a - a0) / (a1 - a0)       # noqa: E731
    half = lambda a: (0.170 * np.sin(math.pi * (0.12 + 0.78 * np.clip(x(a), 0, 1))) ** 0.75)      # noqa: E731
    G = limb_grid(S, "farm", aa, rowsv(11, 0.07), lambda a: 0.005 - half(a), lambda a: 0.005 + half(a) * 0.92,
                  lambda a, s, v: 0.0185 - 0.0015 * x(a) + 0.0032 * tent(v - 0.5, 0.16))
    N = plate(M, G, S.axis("farm", G), bead=0.0020, lining=99)
    rivet(M, at_grid(G, 0.13, 0.5), unit(at_grid(N, 0.13, 0.5)), knob(), r=0.0062, h=0.0040, m=12)
    strap_round(M, S, "farm", 0.005, a1 - 0.15, 2 * math.pi + ELBOW_A - 1.22, lambda a: np.interp(a, (a1 - 0.15, a1 + 0.2, 2 * math.pi + ELBOW_A - 1.5, 2 * math.pi + ELBOW_A - 1.22),
                                                                                         (0.0150, 0.0050, 0.0050, 0.0110)), at=0.5, w=0.011)


def couter_lames(up):
    """The lame each side of the cop, rigid with its own bone, slid under the cop as far as the cop turns."""
    def f(M, S, side):
        aa = np.linspace(-1.28, 1.28, 21) + ELBOW_A
        ov = lambda a: 0.45 + 0.55 * oval(a, ELBOW_A, 1.32, 2.2)     # noqa: E731
        lo, hi = ((lambda a: -0.245 * ov(a) + 0.005), (lambda a: 0.020 + 0 * a)) if up else ((lambda a: -0.010 + 0 * a), (lambda a: 0.245 * ov(a) + 0.005))
        G = limb_grid(S, "farm", aa, rowsv(7), lo, hi, lambda a, s, v: 0.0098 - 0.0030 * sst(0.25, 1.0, v if up else 1 - v) + (0 if up else 0.0024 * sst(0.4, 1.0, v)))
        plate(M, G, S.axis("farm", G), th=0.0022, bead=0.0018, sides="brl" if up else "rtl")
    return f


def vambrace(M, S, side):
    aa = np.linspace(-math.pi, math.pi, 41)[:-1]
    G = limb_grid(S, "farm", aa, np.concatenate([[0, 0.03], np.linspace(0.10, 0.90, 10), [0.97, 1.0]]),
                  lambda a: 0.185 - 0.030 * np.cos(a - ELBOW_A) ** 2 * (np.cos(a - ELBOW_A) > 0) + 0.075 * np.maximum(np.cos(a - ELBOW_A - math.pi), 0) ** 2, lambda a: 0.93 + 0 * a,
                  lambda a, s, v: (0.0074 + 0.0006 * sst(0.1, 0.3, v) + 0.0032 * tent(a, 0.30) ** 1.2 * sst(0.12, 0.3, v)) * lerp(1.0, 0.75, sst(0.2, 1.0, -np.cos(a))))
    N = plate(M, G, S.axis("farm", G), bead=0.0020, sides="bt", closed=True)
    for s in (0.36, 0.60):
        strap_round(M, S, "farm", s, -math.pi, math.pi, lambda a: (0.0084 + 0.0032 * tent(a, 0.30) ** 1.2) * lerp(1.0, 0.77, sst(0.2, 1.0, -np.cos(a))), closed=True, n=40)
    P = S.on_limb("farm", np.array([math.pi / 2]), np.array([0.36]), np.array([0.0082]))[0]
    for s in (0.36, 0.60):
        P = S.on_limb("farm", np.array([1.65, 1.55]), np.array([s, s]), np.array([0.0078, 0.0078]))
        buckle(M, P[0], unit(P[0] - S.axis("farm", P[0])), P[1] - P[0], 0.0150, 0.0180, r=0.0014, z=0.0028)
    if LOOKS[LOOK]["engraved"]:
        for x in (0.38, 0.62):
            scroll(M, G, N, x, 0.35, 0.05, 0.35)


def cuff(M, S, side):
    """The gauntlet's bell, over the vambrace's end."""
    aa = np.linspace(-math.pi, math.pi, 37)[:-1]
    G = limb_grid(S, "farm", aa, np.concatenate([np.linspace(0, 0.9, 10), [0.97, 1.0]]), lambda a: 0.66 - 0.070 * np.maximum(np.cos(a), 0) ** 2 + 0.03 * np.maximum(-np.cos(a), 0),
                  lambda a: 1.005 - 0.03 * np.maximum(-np.cos(a), 0),
                  lambda a, s, v: (0.0120 + 0.0125 * (1 - sst(0.0, 0.85, v)) ** 1.6 * lerp(1.0, 0.0, sst(-0.3, 0.8, -np.cos(a)))) * lerp(1.0, 0.72, sst(0.2, 1.0, -np.cos(a))) - 0.0020 * sst(0.75, 1, v) + 0.0028 * tent(a, 0.26) * (1 - v),
                  wrist=0.93)
    N = plate(M, G, S.axis("farm", G), th=0.0024, bead=0.0023, sides="bt", closed=True, lining=99)
    for x in (0.34, 0.66):
        rivet(M, at_grid(G, x, 0.2), unit(at_grid(N, x, 0.2)))
    if LOOKS[LOOK]["engraved"]:
        scroll(M, G, N, 0.44, 0.25, 0.10, 0.30)


def hand_map(S):
    """Height of the back of the left hand (T pose, palm down): x along, y across."""
    def f():
        sk, P = S.skin, S.P
        T = sk.T[(P[sk.T][:, :, 0] > BONE["Hand"][0] - 0.05).all(1)]
        bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T])
        xs, ys = np.linspace(BONE["Hand"][0] - 0.02, BONE["MiddleProximal"][0] + 0.03, 28), np.linspace(-0.060, 0.070, 40)
        Z = np.full((28, 40), np.nan)
        for i, x in enumerate(xs):
            for j, y in enumerate(ys):
                h = bvh.ray_cast(Vector((x, y, BONE["Hand"][2] + 0.08)), Vector((0, 0, -1)), 0.14)
                if h[0] is not None:
                    Z[i, j] = h[0].z
        return xs, ys, Z
    return S.get("hand", f)


def hand_grid(S, x0, x1, nx, ny, over, wide=1.0, bow=0.0):
    """Plate on the back of the hand between x0 and x1 (fractions of Hand -> knuckles): across from the index's side to the little's."""
    xs, ys, Z = hand_map(S)
    h, kn = BONE["Hand"], {f: BONE[f + "Proximal"] for f in ("Index", "Middle", "Ring", "Little")}
    L = kn["Middle"][0] - h[0]
    G = np.zeros((ny, nx, 3))
    for j, v in enumerate(np.linspace(0, 1, nx)):
        for i, u in enumerate(np.linspace(0, 1, ny)):
            f = x0 + (x1 - x0) * v
            ya = lerp(h[1] - 0.023, kn["Index"][1] - 0.0115, sst(0, 1, f)) if f < 1 else kn["Index"][1] - 0.0115
            yb = lerp(h[1] + 0.023, kn["Little"][1] + 0.0105, sst(0, 1, f)) if f < 1 else kn["Little"][1] + 0.0105
            y = lerp(ya, yb, 0.5 + (u - 0.5) * wide)
            kx = np.interp(y, [kn[q][1] for q in ("Index", "Middle", "Ring", "Little")], [kn[q][0] - kn["Middle"][0] for q in ("Index", "Middle", "Ring", "Little")])
            x = h[0] + L * f + kx * max(f, 0) ** 2
            z = []
            for dx in (-0.006, 0, 0.006):
                i_ = np.clip((x + dx - xs[0]) / (xs[1] - xs[0]), 0, len(xs) - 1.001)
                j_ = np.clip((y - ys[0]) / (ys[1] - ys[0]), 0, len(ys) - 1.001)
                q = Z[int(round(i_)), max(int(j_) - 1, 0):int(j_) + 3]
                if not np.isnan(q).all():
                    z.append(np.nanmax(q))
            G[i, j] = (x, y, max(z) if z else np.nan)
    z = G[..., 2]
    for j in range(nx):      # the edges fall with the hand's side
        ok = ~np.isnan(z[:, j])
        z[:, j] = np.interp(np.arange(ny), np.where(ok)[0], z[ok, j])
    raw = z.copy()
    for _ in range(6):
        q = np.pad(z, 1, mode="edge")
        z = np.maximum(0.4 * z + 0.15 * (q[2:, 1:-1] + q[:-2, 1:-1] + q[1:-1, 2:] + q[1:-1, :-2]), raw - 0.0010)
    u = np.abs(np.linspace(-1, 1, ny))[:, None]
    G[..., 2] = z + over - 0.006 * u ** 3 + bow
    return G


FINGERS = (("Index", "Proximal", "Intermediate", "Distal"), ("Middle", "Proximal", "Intermediate", "Distal"), ("Ring", "Proximal", "Intermediate", "Distal"),
           ("Little", "Proximal", "Intermediate", "Distal"), ("Thumb", "Proximal", "Intermediate", "Distal"))


def metacarpal(M, S, side):
    G = hand_grid(S, 0.06, 0.93, 11, 15, 0.0066)
    v = np.linspace(0, 1, 11)[None, :]
    u = np.linspace(-1, 1, 15)[:, None]
    G[..., 2] += 0.0022 * np.exp(-(u / 0.16) ** 2) * sst(0.0, 0.3, v) + 0.0008
    ref = G - (0, 0, 0.05)
    N = plate(M, G, ref, th=0.0020, bead=0.0017)
    G2 = hand_grid(S, 0.84, 1.13, 7, 17, 0.0092)       # knuckle lame, over it
    u = np.linspace(0, 1, 17)[:, None]
    G2[..., 2] += 0.0016 * np.abs(np.sin(u * 4 * math.pi)) ** 0.7 * np.sin(math.pi * np.linspace(0, 1, 7))[None, :]
    plate(M, G2, G2 - (0, 0, 0.05), th=0.0020, bead=0.0016)
    for x in (0.10, 0.90):
        rivet(M, at_grid(G, x, 0.16), unit(at_grid(N, x, 0.16)), r=0.0030, h=0.0018)


def wrist_lame(M, S, side):
    G = hand_grid(S, -0.20, 0.20, 6, 15, 0.0084)
    plate(M, G, G - (0, 0, 0.05), th=0.0020, bead=0.0016, sides="rtl")


def wrist_pad(M, S, side):
    """Padded leather round the wrist: it fills the bell's mouth when the hand bends."""
    aa = np.linspace(-math.pi, math.pi, 33)[:-1]
    G = limb_grid(S, "farm", aa, np.linspace(0, 1, 8), lambda a: 0.86 + 0 * a, lambda a: 1.06 + 0 * a,
                  lambda a, s, v: 0.0062 - 0.0030 * np.abs(2 * v - 1) ** 3 + 0.0011 * np.sin(v * 6 * math.pi), wrist=0.97)
    plate(M, G, S.axis("farm", G), th=0.0020, mat=TRIM, bead=0.0015, sides="t", closed=True, lining=2, edge=LEATHER)


def phalanx(f, k):
    """Half tube over one finger bone, flared over the next joint."""
    names = FINGERS[[x[0] for x in FINGERS].index(f)][1:]
    a_ = BONE[f + names[k]]
    if k + 1 < len(names):
        b_ = BONE[f + names[k + 1]]
    else:
        p_ = BONE[f + names[k - 1]]
        b_ = a_ + unit(a_ - p_) * np.linalg.norm(a_ - p_) * 1.02

    def g(M, S, side):
        n = unit(b_ - a_)
        L = np.linalg.norm(b_ - a_)
        up = np.array((0, 0, 1.0)) if f != "Thumb" else unit(np.array((0.25, -0.55, 0.80)))
        up = unit(up - n * (up @ n))
        sd = np.cross(n, up)
        sk = S.skin
        gi = sk.groups.index("Left" + f + names[k])
        X = S.P[sk.used[sk.Wb[sk.used, gi] > 0.45]] - a_
        q = X - (X @ n)[:, None] * n
        c = np.array([np.percentile(q @ e, 50) for e in (up, sd)])
        c = np.array([(np.percentile(q @ e, 4) + np.percentile(q @ e, 96)) / 2 for e in (up, sd)])
        ru, rs = (np.percentile(q @ e, 97) - np.percentile(q @ e, 3) for e in (up, sd))
        ru, rs = ru / 2 + 0.0046, rs / 2 + 0.0030
        ss = np.array(((0.08, 0.16) if k == 0 else (-0.10, 0.0)) + (0.50, 0.95, 1.0))
        tip = k == len(names) - 1
        flare = np.array((0.0002, 0.0004, 0.0, 0.0014, 0.0015)) if not tip else np.array((0.0002, 0.0003, -0.0002, -0.0026, -0.0034))
        aa = np.linspace(-1, 1, 9) * (50 if f == "Thumb" and k == 0 else 82) * D2      # the thumb's root lies on the palm: a narrower plate
        G = np.array([[a_ + n * (L * s * (1.0 - (0.06 * (abs(a) / 1.7) ** 2 if s > 0.5 else 0))) + up * (c[0] + (ru + fl_ + 0.0006 * k * 0) * math.cos(a)) + sd * (c[1] + (rs + fl_) * math.sin(a))
                       for s, fl_ in zip(ss, flare)] for a in aa])
        G = G + up * (0.0007 * tent(aa, 0.45))[:, None, None]
        ref = a_ + n * ((G - a_) @ n)[..., None] + up * c[0] + sd * c[1]
        plate(M, G, ref, th=0.0015, bead=0.0011, sides="t", lining=1)
    return g


def wrist_w(K, V, s):
    """From the forearm to the hand across the wrist pad."""
    g = K.skin.groups
    W = np.zeros((len(V), len(g)))
    h = sst(BONE["Hand"][0] - 0.020, BONE["Hand"][0] + 0.016, np.abs(V[:, 0]))
    sd = "Left" if s > 0 else "Right"
    W[:, g.index(sd + "Hand")], W[:, g.index(sd + "LowerArm")] = h, 1 - h
    return W


def arms(C, body, rig, skin, keys):
    """The hands' slot: forearm and gauntlet."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = go.Ghost(skin)
    gl = cj.layer(skin, C, cj.cut_arm(C, dict(s0=0.24)), 0.0026, NP, trim=0.008, mats=(LEATHER, TRIM))
    K = Kit(ghost)
    K.both(made(vambrace), {"LowerArm": 1.0})
    K.both(made(cuff), {"LowerArm": 1.0})
    K.both(made(wrist_lame), {"Hand": 0.5, "LowerArm": 0.5})
    K.both(made(wrist_pad), lambda V, s: wrist_w(K, V, s))
    K.both(made(metacarpal), {"Hand": 1.0})
    for f in FINGERS:
        for k, nm in enumerate(f[1:]):
            K.both(made(phalanx(f[0], k)), {f[0] + nm: 1.0})
    ob = piece("arms", body, rig, skin, [ghost, gl], [K], keys)
    return ob


# ------------------------------------------------------------------ fauld, belt, tassets, skirt

FAULD = ((1.088, 1.030), (1.040, 0.982), (0.993, 0.932))      # z of each lame, the upper over the lower
FAULD_W = ({"Spine": 0.6, "Hips": 0.4}, {"Spine": 0.2, "Hips": 0.8}, {"Hips": 1.0})
SK_TOP, SK_BAND = 0.990, 1.038      # where the pleats start, top of the waistband


def fauld_push(k, t, v):
    w = v if k else 1.1 * sst(0.38, 1.0, v)      # the first one stays under the cuirass
    return (0.0078 if k == 0 else 0.0095) + 0.0065 * w * (0.35 + 0.65 * hip(t)) + 0.0024 * tent(t, 0.16) * sst(0.4 if k == 0 else 0.1, 0.8 if k == 0 else 0.5, v) + 0.0010 * np.clip(sst(0.62, 0.66, v) - sst(0.97, 1.0, v), 0, 1)


def fauld_lame(k):
    z1, z0 = FAULD[k]

    def f(M, S, side):
        us = np.linspace(-math.pi, math.pi, 81)[:-1]
        dip = lambda t: z0 - 0.010 * soft(np.abs(t) - 0.0, 0.30) * (k < 2) + (0.016 * soft(np.abs(t) - 0.50, 0.40) if k == 2 else 0)      # noqa: E731  (the last one arches over the thighs)
        G = torso_grid(S, us, np.array((0, 0.04, 0.16, 0.36, 0.56, 0.76, 0.92, 1.0)), lambda t: z1 + 0 * t, dip,
                       lambda t, z, v: fauld_push(k, t, v))
        N = plate(M, G, S.mid(G), th=0.0023, bead=0.0020 if k else 0.0016, sides="t" if k else "bt", closed=True, lining=3)
        for s in (1, -1):       # riveted at the sides, front and back of the seam
            for a in (1.38, 1.78):
                i = int(round((s * a + math.pi) / (2 * math.pi) * 80)) % 80
                rivet(M, G[i, 5], N[i, 5], r=0.0038)
    return f


def belt(M, S, side):
    us = np.linspace(-math.pi, math.pi, 97)[:-1]
    zc = lambda t: 1.001 - 0.003 * np.cos(t - 0.5)     # noqa: E731  (lower on her left front)
    z1, z0 = FAULD[1]        # a band lying on the second lame, sloped as it is (a vertical one stood off the hips) and moving with it
    G = torso_grid(S, us, np.array((0, 0.12, 0.5, 0.88, 1.0)), lambda t: zc(t) - 0.0135, lambda t: zc(t) + 0.0135,
                   lambda t, z, v: fauld_push(1, t, (z1 - z) / (z1 - z0)) + 0.0006 + 0.0034 * np.where((v < 0.05) | (v > 0.95), 0.55, 1))
    N = plate(M, G, S.mid(G), th=0.0032, mat=LEATHER, bead=0, closed=True, lining=1)
    P, Q, up = G[:, 2], N[:, 2], unit(G[:, -1] - G[:, 0])
    f = lambda t: int(round((t + math.pi) / (2 * math.pi) * 96)) % 96      # noqa: E731
    i = f(0.0)
    buckle(M, P[i] - Q[i] * 0.0020, Q[i], P[i + 1] - P[i - 1], 0.040, 0.042, BUCKLE, r=0.0030, z=0.0042)
    i = f(0.22)
    ribbon(M, np.array([P[i] - Q[i] * 0.0030] * 2) + np.array([up[i] * 0.0150, up[i] * -0.0150]), np.array([Q[i]] * 2), 0.009, 0.0052, TRIM)      # keeper
    for k in range(4):      # eyelets
        j = f(-0.18 - 0.085 * k)
        M.add(*go.disc(P[j] - Q[j] * 0.0004, Q[j], ((0.0036, 0), (0.0034, 0.0012), (0.0020, 0.0014)), 10, BUCKLE))
    # the free end, hanging from the keeper
    z = np.linspace(0, 1, 12)
    t = 0.30 + 0.06 * z
    T = S.on_torso(t, zc(0.3) + 0.004 - 0.066 * z, 0.0184 + 0.0030 * sst(0.05, 0.4, z) + 0.0020 * z)
    Qt = unit(T - S.mid(T))
    ribbon(M, T, Qt, 0.024, 0.0028, LEATHER)
    tip = T[-1]
    M.add(*box(tip - Qt[-1] * 0.0004, unit(T[-1] - T[-2]), Qt[-1], 0.016, 0.026, 0.0046, BUCKLE))


def box(p, x, n, lx, ly, lz, mat):
    """A little chamfered block: centre p, x its length, n up."""
    y = np.cross(n, x)
    V = np.array([p + x * (a * lx / 2 * (1 if c < 0 else 0.86)) + y * (b * ly / 2 * (1 if c < 0 else 0.90)) + n * (lz * (0 if c < 0 else 1))
                  for c in (-1, 1) for b in (-1, 1) for a in (-1, 1)])
    F = [(4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]
    return V, out_of(V, F, mat, [V.mean(0)] * 5)


def hip(t):
    """1 in front and behind, 0 where the hands hang."""
    return 1 - soft(np.abs(wrap(t)) - 1.55, 0.42)


def flare(z, t=0.0):
    return 0.10 * np.maximum(0.955 - z, 0) * (0.15 + 0.85 * hip(t))


def pleat(x):
    """Knife pleat: a slow face, a quick return."""
    u = (x / (2 * math.pi)) % 1.0
    return np.where(u < 0.72, -1 + 2 * u / 0.72, 1 - 2 * (u - 0.72) / 0.28) * 0.8


def skirt_pleats(t, z):
    d = np.maximum(SK_TOP - z, 0)
    return (0.0110 * sst(0.02, 0.20, d) * (0.25 + 0.75 * np.maximum(hip(t), sst(0.80, 0.72, z))) + 0.0110 * sst(0.20, 0.50, d)) * pleat(24 * t + 0.5 * np.sin(3 * t))


def skirt_push(t, z):
    return 0.0046 + 1.10 * flare(z, t) + skirt_pleats(t, z)


def skirt_hem(t):
    f, b = LOOKS[LOOK]["hem"]        # short in front, a tail behind
    return lerp(f - 0.012 * sst(0.6, 1.5, np.abs(t)), b, sst(1.75, 3.00, np.abs(t)))


SK_FRONT, SK_BACK = 0.40, 0.35
SK_ROWS = 9     # the game's: the grid as it is, for Cloth to bend


def skirt(M, S, side):
    us = np.linspace(-math.pi, math.pi, 145)[:-1]
    vs = np.concatenate([np.linspace(0, 0.80, SK_ROWS if LOOK == "Juego" else 7), [0.915, 1.0]])
    n = len(vs) + 3
    t = np.repeat(us[:, None], n, 1)
    z = np.concatenate([np.repeat([[SK_BAND, SK_BAND - 0.004, SK_TOP + 0.003]], 144, 0), SK_TOP + (skirt_hem(us)[:, None] - SK_TOP) * vs], 1)
    G = S.on_torso(t, z, skirt_push(t, z) + 0.0010 * (z > SK_TOP))      # the waistband stands a little over the pleats
    N, ok = normals(G, S.mid(G), True)
    band = lambda Fs: [(q, CLOTH2 if min(k % n for k in q) >= n - 2 or max(k % n for k in q) <= 2 else m) for q, m in Fs]     # noqa: E731
    M.add(G, band(quads(144, n, CLOTH, True, not ok)))
    if LOOK != "Juego":     # (on Cloth: one layer, seen from both sides)
        M.add(G - N * 0.0011, [(q, CLOTH) for q, m in quads(144, n, CLOTH, True, ok)])


def skirt_trim(M, S, side):
    """The waistband's rolled top and its two buttons on the left."""
    us = np.linspace(-math.pi, math.pi, 145)[:-1]
    P = S.on_torso(us, np.full(144, SK_BAND), np.full(144, 0.0056))
    roll(M, P, unit(P - S.mid(P)), np.tile((0, 0, -1.0), (144, 1)), 0.0013, 0.0011, CLOTH2, True)
    for z in (1.025, 1.004):
        P = S.on_torso(np.array([1.30]), np.array([z]), np.array([0.0056]))[0]
        rivet(M, P, unit(P - S.mid(P)), BUCKLE, r=0.0058, h=0.0030, m=10)


def thigh_share(z):
    """How much of the thigh's turn cloth and tassets take at height z."""
    return 0.95 * sst(-0.03, 0.10, BONE["UpperLeg"][2] - z)


def skirt_w(K):
    sk = K.skin

    def w(V):
        g = {n: sk.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg")}
        W = np.zeros((len(V), len(sk.groups)))
        s = thigh_share(V[:, 2])
        if LOOK == "Juego":     # behind it hangs from the hips and Cloth does the rest (HeavyArmour.HangBackFromHips: on both thighs a run bunched the tail)
            s = s * lerp(1.0, SK_BACK, sst(1.75, 2.5, np.abs(np.arctan2(V[:, 0], -V[:, 1]))))
        L = sst(-0.025, 0.025, V[:, 0])
        low = 0.4 * sst(0.10, -0.02, V[:, 2] - BONE["LowerLeg"][2]) * sst(1.6, 2.2, np.abs(np.arctan2(V[:, 0], -V[:, 1])))      # the tail goes back with the calf
        W[:, g["Hips"]] = 1 - s
        for sd, q in (("Left", s * L), ("Right", s * (1 - L))):
            W[:, g[sd + "UpperLeg"]], W[:, g[sd + "LowerLeg"]] = q * (1 - low), q * low
        A = cl.nearest_weights(sk, sk.P0, V)
        A[:, [i for i in range(len(sk.groups)) if i not in list(g.values())[:3]]] = 0
        A /= np.maximum(A.sum(1), 1e-6)[:, None]
        A = A.reshape(1 if LOOK == "Juego" else 2, 144, -1, len(sk.groups))
        for _ in range(5):
            A = 0.5 * A + 0.25 * (np.roll(A, 1, 1) + np.roll(A, -1, 1))
        k = (sst(0.80, 0.88, V[:, 2]) * sst(1.7, 2.3, np.abs(np.arctan2(V[:, 0], -V[:, 1]))))[:, None]      # in front and at the sides it moves as the tassets do
        return A.reshape(len(V), -1) * k + W * (1 - k)
    return w


# tassets: (centre, half width, z of each lame (top, bottom), x the cloth's thigh share, tag)
TASSET = dict(front=(0.50, 0.335, ((0.948, 0.872), (0.888, 0.818), (0.834, 0.752)), 1.0, 1),
              side=(1.43, 0.46, ((0.956, 0.878), (0.894, 0.802)), 0.8, 4))


def tasset(name, k):
    c, hw, zz, _, _ = TASSET[name]
    z1, z0 = zz[k]
    last = k == len(zz) - 1

    def f(M, S, side):
        w = hw * (1 - 0.035 * k)
        us = cols(c - w, c + w, 19, (c,), 0.6)
        x = lambda t: (t - c) / w        # noqa: E731
        lo = lambda t: z0 + (0.030 * np.abs(x(t)) ** 1.5 if last else 0.006 * x(t) ** 2) + 0.020 * np.maximum(np.abs(x(t)) - 0.82, 0) / 0.18 * (1 if last else 0.25)     # noqa: E731
        hi = lambda t: z1 - 0.010 * np.maximum(np.abs(x(t)) - 0.80, 0) / 0.20     # noqa: E731
        base = 0.0208 - 0.0024 * k
        G = torso_grid(S, us, rowsv(9, 0.06), lo, hi, lambda t, z, v: base + flare(z, t) + 0.0058 * (1 - v) * (0.3 + 0.7 * hip(t)) + 0.0026 * tent(x(t), 0.16) * (0.4 + 0.6 * hip(t)) + 0.0035 * (1 - x(t) ** 2) * hip(t) - 0.0062 * (1 - hip(t))
                       + 0.0011 * np.clip(sst(0.30, 0.25, v) - sst(0.05, 0.0, v), 0, 1) * last)
        N = plate(M, G, S.mid(G), th=0.0025, bead=0.0021, sides="btlr" if k == 0 else "brl", lining=99 if last else 3)
        for u in (0.09, 0.91):
            rivet(M, at_grid(G, u, 0.22), unit(at_grid(N, u, 0.22)))
        if k == 0:      # hung from the fauld by two straps with their buckles
            for d in (-0.50, 0.50):
                t = np.full(9, c + d * w)
                z = np.linspace(z1 + 0.020, z1 - 0.034, 9)
                P = S.on_torso(t, z, np.where(z > z1 + 0.003, 0.0172 - 0.0045 * (1 - hip(t)), base + flare(z, t) + 0.0046 + 0.0035 * (1 - d * d) * hip(t) - 0.0062 * (1 - hip(t))))
                P[:, :2] = np.stack([np.convolve(np.pad(P[:, q], 1, mode="edge"), (0.25, 0.5, 0.25), mode="valid") for q in (0, 1)], 1)
                Q = unit(P - S.mid(P))
                ribbon(M, P, Q, 0.015, 0.0022, LEATHER)
                buckle(M, P[6], Q[6], P[7] - P[5], 0.015, 0.019, r=0.0015, z=0.0028)
        if last:
            q = np.linspace(0.10, 0.90, 24)
            groove(M, G, N, q, 0.16 + 0.10 * np.abs(2 * q - 1) ** 2, 0.0010, 0.0005, ink())
        if LOOKS[LOOK]["engraved"] and last:
            for s in (1, -1):
                scroll(M, G, N, 0.5 + s * 0.16, 0.50, s * 0.16, 0.26)
    return f


def culet(M, S, side):
    us = np.linspace(math.pi - 0.98, math.pi + 0.98, 29)
    x = lambda t: (t - math.pi) / 0.98        # noqa: E731
    G = torso_grid(S, us, rowsv(8, 0.07), lambda t: 0.872 + 0.030 * np.abs(x(t)) ** 2, lambda t: 0.950 - 0.012 * np.abs(x(t)) ** 4,
                   lambda t, z, v: 0.0104 + flare(z, t) + 0.0150 * (1 - v) + 0.0016 * tent(x(t), 0.1))
    plate(M, G, S.mid(G), th=0.0023, bead=0.0020, sides="brl", lining=99)


def tasset_w(K, part):
    """The lames bend with the cloth under them (same thigh share at each height): they never cross it nor each other."""
    g = K.skin.groups

    def w(V, s):
        W = np.zeros((len(V), len(g)))
        u = part * thigh_share(V[:, 2])
        W[:, g.index("Hips")], W[:, g.index(("Left" if s > 0 else "Right") + "UpperLeg")] = 1 - u, u
        return W
    return w


def skirt_piece(C, body, rig, skin, keys):
    """The civil garment: worn under the tassets or on its own."""
    ghost = go.Ghost(skin)
    K = Kit(ghost)
    V0 = made(skirt)(K.S0)[0]
    free = sst(0.05, 1.0, (SK_TOP - 0.05 - V0[:, 2]) / 0.25)
    if LOOK == "Juego":     # under the tassets, in front and at the sides, half as free as the tail
        free = free * lerp(SK_FRONT, 1.0, sst(1.75, 2.4, np.abs(np.arctan2(V0[:, 0], -V0[:, 1]))))
    K.add(made(skirt), skirt_w(K), 100, free)
    K.add(made(skirt_trim), skin_w(K, ("Hips",)))
    return piece("skirt", body, rig, skin, [ghost], [K], keys)


def sit_keys(ob, body, rig, skin):
    """Sit_L / Sit_R (fl.drive_sit_keys, HeavyArmour.DriveSitKeys): seated, each tasset lame as a rigid plate resting over its thigh,
    the skirt out of the lap."""
    me = ob.data
    n = len(me.vertices)
    tag = np.zeros(n)
    me.attributes["sit"].data.foreach_get("value", tag)
    cl.set_keys([body, ob], {})
    pg.reset_pose(rig)
    fl.pose_sit(rig, 1.0)
    bpy.context.view_layer.update()
    P = cj.evaluated(body)
    X = cj.evaluated(ob)
    rest = np.array([v.co for v in me.vertices])
    legs_ = skin.T[(skin.wleg[skin.T] > 0.3).all(1) & (skin.P0[skin.T][:, :, 2] > 0.47).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_])

    def over(V):
        d, nn = np.full(len(V), 0.06), np.zeros((len(V), 3))
        for i, p in enumerate(V):
            loc, nr, _, q = bvh.find_nearest(Vector(p), 0.06)
            if loc is not None:
                d[i], nn[i] = (Vector(p) - loc).dot(nr), nr
        return d, nn
    Y = X.copy()
    cloth = np.where(tag == 100)[0]
    W = np.zeros((n, len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    names = [g.name for g in ob.vertex_groups]
    M4 = go.bone_mats(rig, names)
    drop = np.maximum(BONE["UpperLeg"][2] - rest[cloth, 2], 0)
    short = rest[cloth].copy()
    cy = np.interp(short[:, 2], ZS, Form.of(skin.P0).torso()[1])
    t = np.arctan2(short[:, 0], cy - short[:, 1])
    flat = -0.95 * skirt_pleats(t, short[:, 2])      # in the lap the pleats lie flat (they stuck out as points under the belt)
    short[:, 0] += flat * np.sin(t)
    short[:, 1] -= flat * np.cos(t)
    short[:, 2] += np.maximum(drop - np.minimum(drop, 0.20 + 0.35 * np.maximum(drop - 0.20, 0)), 0)
    Wc = W[cloth].copy()        # in the lap the tail lies along the thighs, not down the calves
    for sd in ("Left", "Right"):
        if sd + "LowerLeg" in names:
            Wc[:, names.index(sd + "UpperLeg")] += Wc[:, names.index(sd + "LowerLeg")]
            Wc[:, names.index(sd + "LowerLeg")] = 0
    A = np.einsum("nb,bij->nij", Wc, M4)
    Y[cloth] = np.einsum("nij,nj->ni", A, np.hstack([short, np.ones((len(cloth), 1))]))[:, :3]
    for _ in range(4):
        d, nn = over(Y[cloth])
        Y[cloth] += nn * np.where((d < 0.0035) & (rest[cloth, 2] < 0.95), np.maximum(0.0035 - d, 0), 0)[:, None]
    for k in sorted({int(x) for x in np.round(tag) if x and x != 100}):
        ids = np.where(np.round(tag) == k)[0]
        a, b = rest[ids], X[ids]
        ca, cb = a.mean(0), b.mean(0)
        U, _, Vt = np.linalg.svd((a - ca).T @ (b - cb))
        R = Vt.T @ np.diag((1, 1, np.sign(np.linalg.det(Vt.T @ U.T)))) @ U.T
        hip_ = abs(k) >= TASSET["side"][4]
        if hip_:        # the hip's lames hang on beside the seat, as they stand (turned with the thigh they went into the hand)
            R = np.array(M4[names.index("Hips")])[:3, :3]
            y = a @ R.T + M4[names.index("Hips")][:3, 3]
        else:
            top = a[:, 2] > np.percentile(a[:, 2], 80)      # hung from their upper edge
            y = (a - a[top].mean(0)) @ R.T + b[top].mean(0)
        for _ in range(1 if hip_ else 4):
            d, nn = over(y)
            m = d < 0.055
            if not m.any():
                break
            u = unit(nn[m].mean(0))
            worst = (0.0055 if hip_ else 0.0125) - np.percentile(d[m], 2)
            y = y + u * np.clip(worst, 0.0 if hip_ else -0.02, 0.007 if hip_ else 0.03)
        Y[ids] = y
    move = go.unpose(Y, W, M4) - go.unpose(X, W, M4)
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    left = np.where(tag == 100, sst(-0.045, 0.045, rest[:, 0]), tag > 0)
    for nm, part in (("Sit_L", left), ("Sit_R", 1 - left)):
        sk = ob.shape_key_add(name=nm, from_mix=False)
        sk.data.foreach_set("co", (rest + move * part[:, None]).ravel())
        sk.value = 0.0
    pg.reset_pose(rig)
    print("Sit: hasta %.0f mm" % (np.linalg.norm(Y - X, axis=1).max() * 1000))


# ------------------------------------------------------------------ legs: cuisse, knee, greave, sabaton

FR = 90 * D2        # the front of a leg map


def cuisse(M, S, side):
    c, w = 62 * D2, 128 * D2
    aa = np.linspace(c - w, c + w, 35)
    x = lambda a: (a - c) / w        # noqa: E731
    up = lambda a: 0.575 - 0.085 * np.cos(a - 0.35) * (np.cos(a - 0.35) > 0) + 0.045 * sst(0.5, 1.0, x(a)) + 0.05 * np.maximum(np.abs(x(a)) - 0.86, 0) / 0.14     # noqa: E731
    G = limb_grid(S, "thigh", aa, np.concatenate([[0, 0.03], np.linspace(0.10, 0.92, 12), [1.0]]), up, lambda a: 0.895 + 0 * a,
                  lambda a, s, v: 0.0078 + 0.0040 * (1 - sst(0, 0.16, v)) ** 1.5 + 0.0030 * tent(a - FR, 0.22) * sst(0.06, 0.25, v) + 0.0012 * np.clip(sst(0.10, 0.12, v) - sst(0.19, 0.21, v), 0, 1))
    N = plate(M, G, S.axis("thigh", G), bead=0.0022, sides="blr", lining=3)
    groove(M, G, N, np.linspace(0.06, 0.94, 40), np.full(40, 0.245), 0.0010, 0.0005, ink())
    for s in (0.68, 0.81):
        strap_round(M, S, "thigh", s, c + w - 0.14, c - w + 2 * math.pi + 0.14, lambda a: np.interp(a, (c + w - 0.14, c + w + 0.25, c - w + 2 * math.pi - 0.25, c - w + 2 * math.pi + 0.14), (0.0082, 0.0042, 0.0042, 0.0082)),
                    w=0.015, at=0.86)
    if LOOKS[LOOK]["engraved"]:
        for s_ in (1, -1):
            scroll(M, G, N, 0.61 + s_ * 0.13, 0.38, s_ * 0.10, 0.26)


def knee(M, S, side):
    half = 1.36
    aa = np.concatenate([[-1.0], np.linspace(-0.95, 0.95, 25), [1.0]]) * half + FR
    ov = lambda a: 0.34 + 0.66 * oval(a, FR, half * 1.01, 2.1)     # noqa: E731
    G = limb_grid(S, "shin", aa, rowsv(17, 0.05), lambda a: -0.012 - 0.118 * ov(a) - 0.018 * tent(a - FR, 0.5), lambda a: -0.012 + 0.112 * ov(a) + 0.022 * tent(a - FR, 0.5),
                  lambda a, s, v: 0.0135 + 0.0130 * (1 - ((a - FR) / half) ** 2) * np.maximum(1 - (2 * v - 1) ** 2, 0) ** 0.8 + 0.0048 * tent(a - FR, 0.26) ** 1.2 * np.sin(math.pi * v)
                  + 0.0028 * tent(v - 0.5, 0.08) * oval(a, FR, half, 2.2))
    plate(M, G, S.axis("shin", G), bead=0.0023)
    # side wing, on the outer side
    a1, a0 = FR - 0.92, FR - 2.00
    aa = np.linspace(a0, a1, 13)
    x = lambda a: (a1 - a) / (a1 - a0)       # noqa: E731
    h = lambda a: 0.094 * np.sin(math.pi * (0.12 + 0.78 * np.clip(x(a), 0, 1))) ** 0.75      # noqa: E731
    G = limb_grid(S, "shin", aa, rowsv(11, 0.07), lambda a: -0.012 - h(a), lambda a: -0.012 + h(a) * 0.95,
                  lambda a, s, v: 0.0208 - 0.0050 * x(a) + 0.0036 * tent(v - 0.5, 0.15))
    N = plate(M, G, S.axis("shin", G), bead=0.0021, lining=99)
    rivet(M, at_grid(G, 0.87, 0.5), unit(at_grid(N, 0.87, 0.5)), knob(), r=0.0068, h=0.0044, m=12)


def knee_lames(up, k):
    """Two lames each side of the cop, rigid with their own bone."""
    def f(M, S, side):
        half = 1.40 + 0.05 * k
        aa = np.linspace(-half, half, 25) + FR
        ov = lambda a: 0.52 + 0.48 * oval(a, FR, half * 1.02, 2.2)     # noqa: E731
        if up:
            lo, hi = (lambda a: -0.012 - (0.152 + 0.030 * k) * ov(a) - 0.006 * tent(a - FR, 0.4)), (lambda a: 0.018 + 0 * a)
        else:
            lo, hi = (lambda a: -0.045 + 0 * a), (lambda a: -0.012 + (0.148 + 0.032 * k) * ov(a) + 0.010 * tent(a - FR, 0.4))
        G = limb_grid(S, "shin", aa, rowsv(8, 0.08), lo, hi,
                      lambda a, s, v: 0.0116 - 0.0014 * k - 0.0034 * sst(0.25, 1.0, v if up else 1 - v) + 0.0026 * tent(a - FR, 0.26))
        N = plate(M, G, S.axis("shin", G), th=0.0022, bead=0.0019, sides="brl" if up else "rtl")
        for u in (0.06, 0.94):
            rivet(M, at_grid(G, u, 0.45), unit(at_grid(N, u, 0.45)), r=0.0034)
    return f


def greave(M, S, side):
    aa = np.linspace(-math.pi, math.pi, 49)[:-1]
    G = limb_grid(S, "shin", aa, np.concatenate([[0, 0.02], np.linspace(0.07, 0.93, 16), [0.98, 1.0]]),
                  lambda a: 0.112 + 0.060 * np.maximum(-np.sin(a), 0) ** 2, lambda a: 0.893 - 0.030 * np.maximum(-np.sin(a), 0) ** 2 + 0.006 * np.sin(a),
                  lambda a, s, v: 0.0052 + 0.0028 * sst(0.10, 0.30, v) + 0.0040 * sst(0.60, 0.80, s) + 0.0030 * sst(0.90, 1.0, v) + 0.0036 * tent(a - FR, 0.24) ** 1.2 * sst(0.03, 0.12, v) * sst(1.0, 0.85, v)
                  + 0.0016 * soft(a + FR, 0.10) + 0.0016 * (soft(a, 0.035) + soft(np.abs(a) - math.pi, 0.035)))        # the seams where front and back shells meet
    N = plate(M, G, S.axis("shin", G), bead=0.0018, sides="bt", closed=True, lining=3)
    for s in (0.32, 0.56, 0.78):      # straps over the outer seam, buckled
        a = np.linspace(-0.42, 0.42, 9)
        P = S.on_limb("shin", a, np.full(9, s), 0.0084 + 0.0040 * sst(0.60, 0.80, s) + 0.0016 * soft(a, 0.05))
        Q = unit(P - S.axis("shin", P))
        ribbon(M, P, Q, 0.013, 0.0021, LEATHER)
        buckle(M, P[3], Q[3], P[4] - P[2], 0.0145, 0.0175, r=0.0014, z=0.0028)
    for s in (0.22, 0.45, 0.66, 0.86):      # hinge rivets on the inner one
        P = S.on_limb("shin", np.array([math.pi]), np.array([s]), np.array([0.0096 + 0.0040 * float(sst(0.60, 0.80, s))]))[0]
        rivet(M, P, unit(P - S.axis("shin", P)), r=0.0036)
    if LOOKS[LOOK]["engraved"]:
        for s_ in (1, -1):
            scroll(M, G, N, 0.75 + s_ * 0.07, 0.18, s_ * 0.06, 0.10)
            scroll(M, G, N, 0.75 + s_ * 0.06, 0.42, s_ * 0.05, 0.09)


def sabaton(car, skin, C):
    """Lames over the boot's last, from the instep to the toes, and a toe cap; carried as the boot is."""
    for side in (1, -1):
        G, N, k0, k1 = go.last_grid(C, skin, side)
        ns, nt = G.shape[:2]
        ycap = G[:, :, 1].min() + 0.060
        kc = next(k for k in range(k1, ns) if G[k, nt // 2, 1] < ycap)
        half = 8        # columns each side of the instep's middle (12 deg each)
        js = nt // 2 + np.arange(-half, half + 1)
        a = np.arange(-half, half + 1) / half
        st = np.linspace(k0 + 4.0, kc + 0.6, 7)

        def row(s):
            i = min(int(s), ns - 2)
            return lerp(G[i], G[i + 1], s - i)[js], unit(lerp(N[i], N[i + 1], s - i)[js])
        ref = G[k0:].reshape(-1, 3).mean(0)

        def put(M):
            V, F = M.out()
            same = {}       # the toe cap's tip is one point
            for i, p in enumerate(V):
                if (np.abs(V - p).max(1) < 1e-9).sum() > 8:
                    same.setdefault(tuple(np.round(p, 7)), []).append(i)
            to = {i: v[0] for v in same.values() for i in v}
            F = [(tuple(dict.fromkeys(to.get(k, k) for k in q)), m) for q, m in F]
            F = [(q, m) for q, m in F if len(q) > 2]
            b = len(car.Q)
            W = go.foot_weights(skin, V, side)
            car.add(V, F, np.arange(len(V)) + b, np.tile(W.mean(0), (len(V), 1)), solid=False)
            car.Q += [tuple(p) for p in V]
        for k in range(6):      # each lame's front edge lies over the next one's back
            M = Mesh()
            rows = []
            for v in (-0.36, -0.15, 0.15, 0.50, 0.82, 1.0):
                s = st[k] + (st[k + 1] - st[k]) * v
                P, Q = row(s)
                low = 0.0020 * np.abs(a) ** 3
                rows.append(P + Q * (0.0042 + 0.0034 * sst(-0.36, 1.0, v) + 0.0022 * tent(a, 0.22) - low)[:, None])
            g = np.stack(rows, 1)
            n_ = plate(M, g, np.array([ref[0], 0, ref[2] - 0.02]) + g * (0, 1, 0), th=0.0020, bead=0.0017, sides="rtl", lining=2)
            for u in (0.07, 0.93):
                rivet(M, at_grid(g, u, 0.72), unit(at_grid(n_, u, 0.72)), r=0.0030, h=0.0018)
            put(M)
        M = Mesh()      # toe cap: closed round the toe, its underside inside the sole, drawn out to a blunt point
        g = []
        al = np.arange(nt) / nt * 2 * math.pi - math.pi
        for s in np.linspace(kc + 0.1, ns - 1, 11):
            i = min(int(s), ns - 2)
            P, Q = lerp(G[i], G[i + 1], s - i), unit(lerp(N[i], N[i + 1], s - i))
            f = (s - kc) / (ns - 1 - kc)
            p = P + Q * (0.0046 + 0.0022 * tent(al, 0.40) * (1 - f))[:, None] + np.array((0, -0.010, 0.0)) * f ** 3
            p[:, 2] = np.maximum(p[:, 2], 0.0006)
            g.append(p)
        g.append(np.tile(g[-1].mean(0) - (0, 0.0004, 0), (nt, 1)))
        plate(M, np.stack(g, 1), np.stack(g, 1).mean(0)[None] + (0, 0.004, 0), th=0.0020, bead=0.0020, sides="b", closed=True, lining=1)
        put(M)


def legs(C, body, rig, skin, keys):
    """The legs' slot: padded breeches, belt, fauld, culet, tassets, cuisses and knees over padded stockings."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = go.Ghost(skin)
    top = LOOKS[LOOK]["stocking"]
    sh = cj.layer(skin, C, cl.cut_shorts(C, dict(top=1.076 - C.M["crotch"], in_=-0.070, out=-0.060)), 0.0028, NP, torso=True, seams=(), trim=0.006, mats=(PAD, TRIM))
    hose = cj.layer(skin, C, cj.cut_legband(C, dict(z0=0.456, z1=top)), 0.0026, NP, trim=0.010, mats=(PAD, CLOTH2))
    K = Kit(ghost)
    for k, w in enumerate(FAULD_W):
        K.add(made(fauld_lame(k)), w)
    K.add(made(culet), {"Hips": 1.0})
    K.add(made(belt), FAULD_W[1])
    for nm, (_, _, zz, part, tag) in TASSET.items():
        for k in range(len(zz)):
            K.both(made(tasset(nm, k)), tasset_w(K, part), tag + k)
    K.both(made(cuisse), {"UpperLeg": 1.0})
    for k in (1, 0):
        K.both(made(knee_lames(True, k)), {"UpperLeg": 1.0})
        K.both(made(knee_lames(False, k)), {"LowerLeg": 1.0})
    K.both(made(knee), {"UpperLeg": 0.5, "LowerLeg": 0.5})
    return piece("legs", body, rig, skin, [sh, hose, ghost], [K], keys)


def feet(C, body, rig, skin, keys):
    """The feet's slot: greaves, sabatons, the boots under them and their padded stockings."""
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = go.Ghost(skin)
    hose = cj.layer(skin, C, cj.cut_legband(C, dict(z0=0.150, z1=0.512)), 0.0016, NP, trim=0.010, mats=(PAD, TRIM))
    keep = dict(go.LAST)
    go.LAST.update(top=0.175, ease=0.0044)
    car = go.Carrier(ghost, skin.wleg > 0.5)
    go.last_boot(car, skin, C)
    sabaton(car, skin, C)
    go.LAST.update(keep)
    K = Kit(ghost)
    K.both(made(greave), {"LowerLeg": 1.0})
    return piece("feet", body, rig, skin, [hose, ghost], [K, car.bind()], keys)


# ------------------------------------------------------------------ helm

HC = np.array(fca.HEAD_C)
E_HAIR = 0.0160     # m of hair under the bowl


def sph(t, e):
    return np.stack([np.sin(t) * np.cos(e), -np.cos(t) * np.cos(e), np.sin(e)], -1)


def head_map(S):
    """Hull of the skull and the face round HC (the ears cut off): one radius per direction."""
    def f():
        sk = S.skin
        body = bpy.data.objects["humano_f"]
        co = np.array([v.co for v in body.data.shape_keys.key_blocks[0].data])
        X = co[sk.Wb[:, sk.groups.index("Head")] > 0.8] - HC
        X = X[(np.abs(X[:, 0]) < 0.101) & (X[:, 2] > -0.135)]
        s = np.random.default_rng(3).normal(size=(2500, 3))
        s /= np.linalg.norm(s, axis=1)[:, None]
        ts, es = np.linspace(-math.pi, math.pi, 96, endpoint=False), np.linspace(-80 * D2, 90 * D2, 44)
        T, E = np.meshgrid(ts, es, indexing="xy")
        R = go.hull_r(X, sph(T, E).reshape(-1, 3), s).reshape(44, 96)
        R[-1] = R[-1].mean()
        return ts, es, relax(R, R.copy(), 6, 0.0005)
    return S.get("head", f)


def on_head(S, t, e, push):
    ts, es, R = head_map(S)
    r = bil(R, (e - es[0]) / (es[1] - es[0]), (t + math.pi) % (2 * math.pi) - math.pi) + push
    return HC + sph(t, e) * r[..., None]


def head_grid(S, us, vs, lo, hi, push):
    t, v = np.meshgrid(us, vs, indexing="ij")
    e = lo(t) + (hi(t) - lo(t)) * v
    return on_head(S, t, e, push(t, e, v))


def wrap(t):
    return np.abs((t + math.pi) % (2 * math.pi) - math.pi)


def bowl_lo(t):
    a = wrap(t)
    return (17 - 27 * sst(0.75, 1.55, a) - 4 * sst(2.0, math.pi, a)) * D2


def helm(M, S, side):
    """Bowl with its comb, lifted visor, neck lames and cheek guards."""
    look = LOOKS[LOOK]
    us = np.linspace(-math.pi, math.pi, 97)[:-1]
    vs = np.concatenate([[0, 0.02, 0.05, 0.10, 0.13], np.linspace(0.19, 0.995, 18)])
    G = head_grid(S, us, vs, bowl_lo, lambda t: 89.6 * D2 + 0 * t, lambda t, e, v: E_HAIR + 0.0018 * (sst(0.12, 0.09, v)) + 0.0022 * (soft(np.abs(wrap(t) - 1.95), 0.07) + soft(np.abs(wrap(t) - 1.45), 0.07) + soft(np.abs(wrap(t) - 2.45), 0.07)) * sst(0.16, 0.30, v) * sst(0.90, 0.62, v) + 0.0025 * np.maximum(-np.cos(t), 0) * sst(0.2, 0.6, v) * sst(1.0, 0.7, v))
    N = plate(M, G, HC * np.ones_like(G), th=0.0026, bead=0.0024, sides="b", closed=True, lining=99)
    for k in range(2, 96, 6):
        if wrap(us[k]) > 0.9:
            rivet(M, G[k, 2], N[k, 2], r=0.0034)
    # comb along the middle, from the brow to the nape
    e = np.concatenate([np.linspace(42, 89, 14), np.linspace(91, 190, 24)]) * D2
    P = np.where((e < math.pi / 2)[:, None], on_head(S, 0 * e, np.minimum(e, math.pi / 2), np.full(len(e), E_HAIR)), on_head(S, math.pi + 0 * e, np.minimum(math.pi - e, math.pi / 2), np.full(len(e), E_HAIR)))
    n = unit(P - HC)
    x = np.linspace(0, 1, len(e))
    h = VAR["comb"] * np.sin(math.pi * np.clip(0.10 + 0.88 * x, 0, 1)) ** 0.9 + 0.003
    X = np.array((1.0, 0, 0))
    V = np.stack([P + X * a + n * (b * h)[:, None] - n * c for a, b, c in ((-0.0072, 0, 0.0020), (-0.0046, 0.30, 0), (-0.0026, 0.86, 0), (-0.0030, 0.98, 0), (0, 1.08, 0), (0.0030, 0.98, 0), (0.0026, 0.86, 0), (0.0046, 0.30, 0), (0.0072, 0, 0.0020))], 1)
    tube(M, V[:, :4], P - n * 0.01 + X * 0.004, STEEL)
    tube(M, V[:, 5:], P - n * 0.01 - X * 0.004, STEEL)
    tube(M, V[:, 2:7], P, EDGE)
    # neck lames, round the back
    for k, (e0, e1, p0, p1, w) in enumerate(((-6, -35, 0.0165, 0.0240, 1.28), (-28, -57, 0.0185, 0.0380, 1.40))):
        us2 = np.linspace(w, 2 * math.pi - w, 41)
        y = lambda t: np.abs(t - math.pi) / (math.pi - w)      # noqa: E731
        G2 = head_grid(S, us2, rowsv(9, 0.06), lambda t: (e1 + (8 + 12 * k) * y(t) ** 2.2) * D2, lambda t: e0 * D2 + 0 * t, lambda t, e, v: p1 * (1 - 0.30 * k * y(t) ** 2) + (p0 - p1 * (1 - 0.30 * k * y(t) ** 2)) * v ** 0.8)
        N2 = plate(M, G2, HC * np.ones_like(G2), th=0.0024, bead=0.0022, sides="brl", lining=99)
        for u in (0.05, 0.95):
            rivet(M, at_grid(G2, u, 0.55), unit(at_grid(N2, u, 0.55)))
    for s in (1, -1):       # cheek guards: rounded tongues under the bowl
        us3 = np.linspace(1.08, 1.86, 17) * s
        y = lambda t: (np.abs(t) - 1.08) / 0.78      # noqa: E731
        lo = lambda t: (-16 - 32 * oval(y(t), 0.46, 0.54, 2.6)) * D2      # noqa: E731
        G3 = head_grid(S, us3, rowsv(13, 0.05), lo, lambda t: (2 - 5 * y(t)) * D2, lambda t, e, v: 0.0090 + 0.0055 * v + 0.0022 * soft(y(t) - 0.46, 0.16) * sst(1.0, 0.8, v))
        N3 = plate(M, G3, HC * np.ones_like(G3), th=0.0023, bead=0.0020, sides="brl", lining=99)
        rivet(M, at_grid(G3, 0.5, 0.16), unit(at_grid(N3, 0.5, 0.16)), r=0.0042)
        groove(M, G3, N3, 0.5 + 0.34 * np.cos(np.linspace(math.pi, 2 * math.pi, 24)), 0.50 + 0.36 * np.sin(np.linspace(math.pi, 2 * math.pi, 24)), 0.0010, 0.0006, ink())
    # the visor, lifted: a prow over the brow, narrowing to its pivots
    w = 1.30
    us4 = cols(-w, w, 45, (0.0,), 0.35)
    y = lambda t: np.abs(t) / w      # noqa: E731
    lo = lambda t: (25 - 7 * tent(t, 0.5) - 24 * y(t) ** 2.4) * D2     # noqa: E731
    hi = lambda t: (57 - 52 * y(t) ** 2.2 + 3 * tent(t, 0.5)) * D2    # noqa: E731
    vs4 = np.concatenate([[0, 0.03], np.linspace(0.09, 0.91, 13), [0.97, 1.0]])
    prow = lambda t, v: (0.044 * (1 - y(t) ** 1.2) * (1 - v) ** 1.1 + 0.0045 * np.sin(math.pi * v)) * (1 - y(t) ** 4)      # noqa: E731
    G4 = head_grid(S, us4, vs4, lo, hi, lambda t, e, v: E_HAIR + 0.0062 + prow(t, v) + 0.0036 * tent(t, 0.14) * np.sin(math.pi * np.clip(v, 0.05, 1)))
    N4 = plate(M, G4, HC * np.ones_like(G4) + (0, 0, 0.02), th=0.0026, bead=0.0024, lining=99)
    for s in (1, -1):
        uu = np.interp(np.linspace(0.05, 0.66, 20) * s, us4, np.linspace(0, 1, 45))
        for dv, w_, t_, m_ in ((0.0, 0.0030, 0.0005, DARK), (0.075, 0.0013, 0.0011, EDGE), (-0.075, 0.0013, 0.0011, EDGE)):
            groove(M, G4, N4, uu, np.full(20, 0.36 + dv), w_, t_, m_)      # the sight and its raised lips
        for i in range(6):      # breaths: upright slots
            a = np.interp((0.12 + 0.085 * i) * s, us4, np.linspace(0, 1, 45))
            groove(M, G4, N4, np.full(6, a), np.linspace(0.58, 0.72, 6), 0.0013, 0.0004, DARK)
        p = on_head(S, np.array([1.33 * s]), np.array([2.5 * D2]), np.array([E_HAIR + 0.0040]))[0]      # pivot
        M.add(*go.disc(p - unit(p - HC) * 0.002, unit(p - HC), ((0.0150, 0), (0.0150, 0.0060), (0.0130, 0.0078), (0.0100, 0.0070), (0.0060, 0.0105), (0.0020, 0.0118)), 20, knob()))
        if look["engraved"]:
            scroll(M, G4, N4, 0.5 + 0.22 * s, 0.22, 0.10 * s, 0.10)
            groove(M, G4, N4, 0.5 + s * np.linspace(0.015, 0.44, 40), np.full(40, 0.10), 0.0011, 0.0008, gold())
        if look["wings"]:       # three feathers of plate on each pivot
            for k in range(3):
                feather(M, S, s, k)


def feather(M, S, s, k):
    b = on_head(S, np.array([1.42 * s]), np.array([(4 + 3 * k) * D2]), np.array([E_HAIR + 0.0085 + 0.0030 * (2 - k)]))[0]
    d = unit(np.array((0.14 * s, 0.92 - 0.20 * k, 0.26 + 0.30 * k)))
    n = np.array((s * 1.0, -0.10, 0.0))
    n = unit(n - d * (n @ d))
    c = np.cross(n, d)
    L, wd = 0.168 - 0.026 * k, 0.0230
    us, vs = np.linspace(-1, 1, 7), np.linspace(0, 1, 15)
    G = np.zeros((7, 15, 3))
    for i, u in enumerate(us):
        for j, v in enumerate(vs):
            ww = wd * (0.45 + 0.75 * math.sin(math.pi * (0.10 + 0.62 * v))) * (1 - v ** 5 * 0.93)
            G[i, j] = b + d * (L * v) + c * (u * ww) * s + n * (0.020 * v ** 2 + 0.0030 * (1 - u * u)) + d * (-0.010 * abs(u) * v ** 3)
    game = LOOK == "Juego"
    N = plate(M, G, G - n * 0.05, th=0.0022, mat=WING if game else STEEL, bead=0.0016, lining=99, edge=WING_EDGE if game else EDGE)
    groove(M, G, N, np.full(16, 0.5), np.linspace(0.06, 0.92, 16), 0.0010, 0.0008, gold(WING_ADORN))


def head(C, body, rig, skin, keys):
    ghost = go.Ghost(skin)
    K = Kit(ghost)
    K.add(made(helm), {"Head": 1.0})
    K.place = lambda: np.array(K.v)     # rigid: no body shapes
    return piece("head", body, rig, skin, [ghost], [K], False)


# ------------------------------------------------------------------ the objects, checks and shots

def piece(slot, body, rig, skin, layers, decos, keys):
    cj.mats = mats
    ob = cj.piece("placas_%s_f_caballero" % NAMES[slot], "placas", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = LOOK, SETNAME, "Acero", WEIGHT
    tag = np.zeros(len(ob.data.vertices))
    off = sum(L.cl.n + len(L.bidx) for L in layers)
    for D in [D for D in decos if D.v]:
        if isinstance(D, Kit):
            tag[off:off + len(D.v)] = D.tag
        off += len(D.v)
    if slot in ("skirt", "legs"):
        ob.data.attributes.new("sit", "FLOAT", "POINT").data.foreach_set("value", tag)
    return ob


def poses():
    P = go.poses()
    import femenina_brazos as fb

    P["escudo"] = fb.pose_guard
    return P


def loose(ob):
    """Without the ghost's vertices (malla_ligera drops the others')."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    bm.to_mesh(ob.data)
    bm.free()


def lighten(built, rig):
    """Fewer triangles; the shading stays the dense plates' (their vertex normals travel with the vertices)."""
    P = poses()
    tot = [0, 0]
    small, ml.SMALL = ml.SMALL, 24
    for s, ob in built.items():
        if LOOK == "Juego" and s == "skirt":
            loose(ob)
            continue
        more = sum(len(p.vertices) - 2 for p in ob.data.polygons if p.material_index >= ADORN)
        n = np.array([v.normal for v in ob.data.vertices])
        a = ob.data.attributes.get("n_pelo") or ob.data.attributes.new("n_pelo", "FLOAT_VECTOR", "POINT")
        a.data.foreach_set("vector", n.ravel())
        r = ml.lighten(ob, ml.shapes_of(ob, rig, (P["guardia"], P["sentada"]), cj.BUST + ("Weight_Heavy", "Weight_Thin")), TRIS[s] + more, cap=CAP[s])
        go.fur_normals(ob)
        ob.data.attributes.remove(ob.data.attributes["n_pelo"])
        tot = [tot[0] + r[0], tot[1] + r[1]]
    ml.SMALL = small
    print("JUEGO placas: %d -> %d triangulos" % tuple(tot))


BODY = dict(go.BODY, base={})


class Wig(cj.Wig):
    def helm(self, ob):
        """The hair pressed under the helm (the Unity rule, ac.squash_hair)."""
        if self.worn == "yelmo":
            return
        pg.reset_pose(self.rig)
        bpy.context.view_layer.update()
        ac.HEAD_C = fca.HEAD_C
        for o in self.meshes:
            ac.squash_hair(o, ob, rig=self.rig)
        self.worn = "yelmo"


def shots(body, rig, obs, which=None, px=1400):
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    bf.hide_under(body)
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = round(px / 420 * 100)
    P, H = poses(), 1.70
    wig = Wig(body, rig, "alborotado")
    hd = next((o for o in obs if "yelmo" in o.name), None)
    pre = "" if LOOK == "Comun" else LOOK.lower() + "_"

    def shot(name, pose, rz, pivot=0.52, ortho=1.12, keys="b35", bare=False):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys]
        if not any(o.data.shape_keys and set(k) <= set(o.data.shape_keys.key_blocks.keys()) for o in obs):      # built with nokeys
            k = {}
        cl.set_keys([body] + obs, k)
        if hd:
            hd.hide_render = bare
        if hd and not bare:
            wig.helm(hd)
        else:
            wig.wear(None, [], "suelto")
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        fl.drive_sit_keys(rig, obs)
        ap.tile(rig, rz, "", os.path.join(TILES, pre + name + ".png"), pivot * H, ortho * H)
    shot("frente", "abajo", 0), shot("34", "abajo", 30), shot("perfil", "abajo", 90), shot("espalda", "abajo", 180), shot("34izq", "abajo", -35), shot("34atras", "abajo", 145)
    shot("sinyelmo", "abajo", 25, bare=True)
    for n, rz in (("frente", 0), ("34", 30), ("perfil", 90), ("espalda", 180)):      # beside the old kit, whose body has no bust bar
        shot("base_" + n, "abajo", rz, keys="base")
    shot("guardia", "escudo", 25), shot("guardiaatras", "escudo", 150), shot("sentada", "sentada", -40, 0.40, 0.95), shot("sentadafrente", "sentada", 10, 0.40, 0.95)
    shot("correr", "correr", -60), shot("correr2", "correr", 35), shot("arriba", "arriba", 15, 0.56, 1.25), shot("cuclillas", "cuclillas", -35, 0.55, 1.0), shot("T", "T", 0, 0.56, 1.1)
    shot("c_pecho", "abajo", 10, 0.74, 0.36), shot("c_pechoatras", "abajo", 175, 0.72, 0.38), shot("c_yelmo", "abajo", 30, 0.92, 0.28), shot("c_yelmolado", "abajo", 95, 0.92, 0.28), shot("c_yelmofrente", "abajo", 0, 0.92, 0.28)
    shot("c_yelmoatras", "abajo", 150, 0.91, 0.28)
    shot("c_hombroizq", "abajo", -45, 0.79, 0.28), shot("c_hombroder", "abajo", 45, 0.79, 0.28), shot("c_gorjal", "abajo", 15, 0.83, 0.22, bare=True), shot("c_cinto", "abajo", 10, 0.60, 0.30)
    shot("c_faldar", "abajo", 25, 0.52, 0.36), shot("c_faldarlado", "abajo", 85, 0.52, 0.36), shot("c_brazo", "abajo", -70, 0.60, 0.36), shot("c_mano", "abajo", -60, 0.47, 0.18), shot("c_codo", "escudo", -50, 0.66, 0.30)
    shot("c_manoT", "T", 0, 0.835, 0.16)
    shot("c_rodilla", "abajo", 20, 0.35, 0.30), shot("c_rodillalado", "abajo", -80, 0.33, 0.32), shot("c_pies", "abajo", 30, 0.10, 0.26), shot("c_pieslado", "abajo", -90, 0.10, 0.28), shot("c_piernasatras", "abajo", 165, 0.22, 0.50)
    shot("c_rodillasentada", "sentada", -60, 0.30, 0.40)
    for b in ("b0", "b35", "b70", "b100", "pesada", "delgada", "cadera"):
        shot(b + "_34", "abajo", 25, keys=b), shot(b + "_pecho", "abajo", 10, 0.70, 0.42, keys=b), shot(b + "_perfil", "abajo", 90, 0.66, 0.62, keys=b), shot(b + "_guardia", "escudo", 25, 0.62, 0.75, keys=b)
        shot(b + "_sentada", "sentada", 10, 0.40, 0.95, keys=b)
    wig.remove()
    if hd:
        hd.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def old_kit(px):
    """The kit the game wears today, same poses, light and hair (tiles vieja_*)."""
    bpy.ops.wm.open_mainfile(filepath=fca.ALL_BLEND)
    ob = bpy.data.objects
    body, rig = ob["humano_f"], ob["humano_f_rig"]
    obs = [ob[fp.NAME], ob[fca.NAME]] + [ob[n] for n in fca.KIT_NAMES if n in ob]
    for o in ob:
        if o.type == "MESH":
            o.hide_render = o not in obs and o is not body
    print("KIT VIEJO", [o.name for o in obs], "claves del cuerpo que faltan:", [k for k in BODY["b35"] if k not in body.data.shape_keys.key_blocks], BODY["b35"])
    fl.heel_lift(body, rig)
    os.makedirs(TILES, exist_ok=True)
    bf.hide_under(body)
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = round(px / 420 * 100)
    P, H = poses(), 1.70
    wig = Wig(body, rig, "alborotado")
    wig.helm(ob[fca.NAME])
    for name, pose, rz, pivot, ortho in (("frente", "abajo", 0, 0.52, 1.12), ("34", "abajo", 30, 0.52, 1.12), ("perfil", "abajo", 90, 0.52, 1.12), ("espalda", "abajo", 180, 0.52, 1.12),
                                         ("guardia", "escudo", 25, 0.52, 1.12), ("c_pecho", "abajo", 10, 0.74, 0.36)):
        cl.set_keys([body] + obs, BODY["b35"])
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        fl.heel(rig)
        fl.drive_sit_keys(rig, obs)
        ap.tile(rig, rz, "", os.path.join(TILES, "vieja_%s.png" % name), pivot * H, ortho * H)


def measure(body, rig, skin, obs, C):
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm)")
    P = poses()
    for tag, k in go.BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "paso", "escudo", "sentada", "correr", "cuclillas", "arriba"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            fl.drive_sit_keys(rig, obs)
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[1],) + cl.inside(body, skin, o)) for o in obs)
            ch = next((o for o in obs if "pecho" in o.name), None)
            if ch and pose == "abajo":
                line += "  COPAS %d de %d" % cl.bare_cup(body, skin, ch, C)
            print(line)
        sys.stdout.flush()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


BUILD = dict(chest=chest, head=head, arms=arms, skirt=skirt_piece, legs=legs, feet=feet)


def settle_keys(ob, null):
    """What the layers' smoothing adds to every key but the basis (luchador_grulla.settle_keys): null is a key that does not touch the piece.
    Keys that move nothing go."""
    me = ob.data
    n, kb = len(me.vertices), me.shape_keys.key_blocks

    def get(k):
        a = np.empty(3 * n)
        k.data.foreach_get("co", a)
        return a.reshape(-1, 3)
    X0 = get(kb[0])
    N = get(kb[null]) - X0
    gone = []
    for k in list(kb)[1:]:
        D = get(k) - X0 - N
        k.data.foreach_set("co", (X0 + D).ravel())
        if np.linalg.norm(D, axis=1).max() < 0.00015:
            gone.append(k.name)
    for name in gone:
        ob.shape_key_remove(kb[name])
    print("CLAVES %s: lo comun a todas, %.1f mm; quedan %d: %s (fuera: %s)" % (ob.name, np.linalg.norm(N, axis=1).max() * 1000, len(kb) - 1, " ".join(k.name for k in kb), " ".join(gone)))


GREY = (0.73,) * 3      # the game's maps: under half in linear, where unity_maps only multiplies; Unity's tint over it is the rarity's colour
GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Juego", "Assets", "Resources", "Armaduras"))
PLAIN = {LEATHER: "placas_cuero", TRIM: "placas_cuero_ribete", STEEL: "placas_acero", BUCKLE: "placas_acero_hebilla", MAIL: "placas_malla", CLOTH2: "placas_lienzo_ribete",
         GOLD: "placas_acero_bronce", DARK: "placas_acero_oscuro", CLOTH: "placas_tela", EDGE: "placas_acero_borde", PAD: "placas_lienzo", INK: "placas_acero_tinta",
         ADORN: "placas_acero_adorno", WING: "placas_acero_ala", WING_EDGE: "placas_acero_ala_borde", WING_ADORN: "placas_acero_ala_adorno"}
OWN_MAPS = (LEATHER, STEEL, MAIL, CLOTH, PAD)       # the others take these (ArmourImport's prefix match)


def export_maps():
    import shutil
    global LOOK
    tex = os.path.join(GAME, "texturas")
    LOOK = "Gris"
    LOOKS[LOOK] = dict(LOOKS["Juego"], **{k: GREY for k in ("steel", "edge", "gold", "cloth", "cloth2", "leather", "pad")})
    M = mats()
    for i in OWN_MAPS:
        for n in M[i].node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image:
                p = bpy.path.abspath(n.image.filepath)
                shutil.copyfile(p, os.path.join(tex, "%s_%s.png" % (PLAIN[i], p[:-4].split("_")[-1])))
    for m in M:
        print("MAPA %s: rep %s normal %s" % (m.name, [round(n.inputs["Scale"].default_value[0], 2) for n in m.node_tree.nodes if n.type == "MAPPING"],
                                             [round(n.inputs["Strength"].default_value, 2) for n in m.node_tree.nodes if n.type == "NORMAL_MAP"]))


def export():
    """placas_<x>_caballero_f.fbx: one per slot, each material a name of PLAIN's, the rarities' ornaments last."""
    import shutil
    import gotica_casco as gc
    for s in SLOTS:
        bpy.ops.wm.open_mainfile(filepath=KIT.replace(".blend", "_juego0.blend"))
        ob, name = bpy.data.objects["placas_%s_f_caballero" % NAMES[s]], "placas_%s_caballero_f" % NAMES[s]
        rig = ob.find_armature()
        for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
            bpy.data.objects.remove(o)
        me = ob.data
        ob.name = me.name = name
        assert len(me.materials) == len(PLAIN), (s, [m.name for m in me.materials])
        for m in bpy.data.materials:
            m.name = "vieja_" + m.name
        for i in range(len(me.materials)):
            me.materials[i] = bpy.data.materials.new(PLAIN[i])
        if me.shape_keys:
            me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
            for k in me.shape_keys.key_blocks:
                k.value = 0.0
        me.update()
        used = {q.material_index for q in me.polygons}
        for i in reversed(range(len(me.materials))):       # no slot without faces (Unity makes a material of each)
            if i not in used:
                me.materials.pop(index=i)
        me.calc_loop_triangles()
        print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (name, len(me.loop_triangles), len(me.vertices), len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0, [m.name for m in me.materials]))
        fbx = os.path.join(ap.OUT, name + ".fbx")
        gc.export(rig, [ob], fbx)
        shutil.copyfile(fbx, os.path.join(GAME, name + ".fbx"))


def finish(built, body, rig, skin, light=True):
    if light:
        lighten(built, rig)
    for s, ob in built.items():
        if LOOK == "Juego" and ob.data.shape_keys:
            settle_keys(ob, "Thighs_Thin" if s == "chest" else "Jaw_Wide")
        if s == "chest":
            fl.knee_keys(ob, rig, skip_mat=("placas_malla", "placas_ribete"), prefix="Elbow_")
        if s == "legs":
            fl.knee_keys(ob, rig, skip_mat=("placas_acolchado", "placas_tela2", "placas_ribete"), prefix="Knee_")
        if s in ("skirt", "legs"):
            sit_keys(ob, body, rig, skin)
            ob.data.attributes.remove(ob.data.attributes["sit"])


def main(args):
    global VAR, LOOK
    LOOK = next((a[5:] for a in args if a.startswith("look=")), "Comun")
    seed = next((int(a[5:]) for a in args if a.startswith("seed=")), 0)
    VAR = variant(seed)
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 1400)
    cl.RARITY = "Comun" if LOOK == "Juego" else LOOK
    kit = KIT if LOOK == "Comun" and not seed else KIT.replace(".blend", "_%s%d.blend" % (LOOK.lower(), seed))
    if "export" in args:
        if "nofbx" not in args:
            export()
        pg.open_sex("f")
        return export_maps()
    if "vieja" in args:
        return old_kit(px)
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=kit)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects[n] for n in ("placas_%s_f_caballero" % NAMES[s] for s in SLOTS) if n in bpy.data.objects]
        if "solomedir" in args:
            skin = bf.Skin(body)
            go.gaps(body, rig, skin, obs)
            measure(body, rig, skin, obs, cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, which, px)
        return
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    prepare(rig, skin, C)
    keys = False if "nokeys" in args else [k.name for k in body.data.shape_keys.key_blocks[1:] if not k.name.startswith(cj.NO_KEYS)] if LOOK == "Juego" else list(BODY["b35"]) if "k35" in args else [k.name for k in body.data.shape_keys.key_blocks if k.name.startswith("Bust") or k.name in KEYS]
    only = [a for a in args if a in SLOTS] or SLOTS
    built = {s: BUILD[s](C, body, rig, skin, keys) for s in SLOTS if s in only}
    finish(built, body, rig, skin, "denso" not in args)
    obs = [built[s] for s in SLOTS if s in built]
    for o in obs:
        o.data.calc_loop_triangles()
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    sys.stdout.flush()
    if len(only) == len(SLOTS):
        bpy.ops.wm.save_as_mainfile(filepath=kit)
    if keys and len(keys) > 3 and "nomedir" not in args:
        go.gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
