"""Mage hats: the cloth piece of the head slot (author 2026-11-29: «el sombrero es el "casco", el mago necesita eso»), women
and men. One generator by rarity and seed; today only the Rare «de bruja» (bent crown, coloured lining, chain with a moon
and a star). The Common, Uncommon and Epic are new entries of STYLES and, for their own ornaments, of ORNAMENTS.

    blender -b --factory-startup --python sombrero_mago.py -- f|m [seed N] [medir] [fotos[=name,...]] [variantes] [save]
    blender -b --factory-startup --python sombrero_mago.py -- f|m conjunto=<kit.blend> [seed N] [fotos=...]
    blender -b --factory-startup --python sombrero_mago.py -- f|m export [save]         the FBX, ornaments as their own mesh
    python sombrero_mago.py hojas           the gallery sheets from the tiles (Pillow)
    python sombrero_mago.py                 self-check of the surface functions (numpy only)

Shape: everything lives in the hat's frame (origin = centre of the band's plane, tilted back with the head; azimuth 0 = front,
+ = left). The band R(a) is the head measured with rays (every face key at 1) plus EASE; the crown is rings along a bent
spine with folds at each bend; the brim is a function point(a, s). The grids are laid where the shape turns, malla_ligera only
trims the last few; normals are the dense surface's (custom). 100 % Head, no keys: raised arms do not move the brim.
Hair: tuck_hair (rule in its docstring, for Unity). Out: salida/Armaduras/sombrero_mago_<sex>[_vN].blend, tiles in
salida/Armaduras/_tiles_sombrero."""
import math
import os
import random
import sys

import numpy as np

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
TAU = 2 * math.pi

# ------------------------------------------------------------------ numbers

SIT = dict(drop=dict(f=0.090, m=0.074), back=0.006, tilt=5.0)      # (the cassock's tall collar lifts the men's) band plane's centre: m under the head's top, m behind its centre, deg back
EASE = 0.013                # m from the skin to the crown's outer cloth at the band
BAND_H = 0.036              # m: heights over the plane where the head is measured
THICK = 0.0034              # m of felt plus lining
BIND = 0.011                # m the edge binding folds over on each face
RIBBON = (0.0, 0.040)    # m over the plane: the ribbon's edges
CLOTH_REP = 5.0             # tiles per m of the felt and the lining
LINING_TOP = 0.088          # m over the plane the lining goes up inside
SEAM_W = 0.0068             # m half width of the back seam's lap
STITCH = 0.050              # m of ribbon or seam one stitch map covers along it
LINK = dict(step=0.0142, long=0.0184, wide=0.0116, r=0.00155, n=8, sides=3)
MOON = dict(r=0.030, w=0.0145, t=0.0050)
STAR = dict(r=0.0165, inner=0.45, t=0.0046, n=5)
TRIS = 6000
GRID = dict(nu=96, nv=144, step=3, rows=31, ring=64)       # dense crown; mesh: every step-th column, rows; brim's ring

# crown profile: radius share along the spine's share
PROFILE = [(0.0, 1.0), (0.05, 0.985), (0.14, 0.93), (0.26, 0.80), (0.40, 0.615), (0.54, 0.460), (0.68, 0.330), (0.82, 0.205),
           (0.93, 0.105), (1.0, 0.030)]

FELTS = [(0.155, 0.105, 0.235), (0.215, 0.085, 0.125), (0.085, 0.165, 0.150), (0.135, 0.125, 0.145), (0.255, 0.135, 0.205),
         (0.205, 0.145, 0.095)]          # plum, wine, forest, charcoal, berry, tobacco (night blue is the Epic's)
LININGS = [(0.70, 0.20, 0.38), (0.74, 0.50, 0.17), (0.16, 0.45, 0.45), (0.45, 0.22, 0.58), (0.60, 0.14, 0.14)]
RIBBONS = [(0.66, 0.50, 0.27), (0.45, 0.14, 0.24), (0.62, 0.62, 0.66), (0.28, 0.20, 0.36)]
SILVER, OLD_GOLD = (0.76, 0.78, 0.82), (0.72, 0.56, 0.30)

# every rarity: spine length, bends (share of the spine, width, degrees, azimuth it falls to), fold depth, brim (width front,
# side, back), edge (front lift, side droop, back droop, m), wave (count, m), colours, moon (azimuth, height), swags (where on the moon it starts, azimuth and height of its pin, sag), ornaments (names of ORNAMENTS)
STYLES = {
    "Raro": dict(
        juego="de bruja", length=0.395, scale=1.0,
        bends=((0.34, 0.20, 14, 0.2), (0.52, 0.22, 50, 2.75), (0.77, 0.24, 62, 2.35)),
        fold=0.0085, drape=0.0030,
        brim=(0.118, 0.132, 0.142), edge=(-0.008, 0.030, 0.016), wave=(3, 0.0115, 0.6), curl=0.007,
        felt=FELTS[0], lining=LININGS[0], ribbon=RIBBONS[0], metal=SILVER,
        moon=(0.24, 0.092), swags=((0.5, -0.92, 0.062, 0.016), (-0.6, -0.62, 0.028, 0.012), (2.1, 1.30, 0.062, 0.016)), star="copa",
        ornaments=("cadena", "luna", "estrella")),
}


def variant(seed, rarity="Raro"):
    """The seed's hat: colours, fall of the tip, brim and ornaments. Seed 0 is the base."""
    st = dict(STYLES[rarity], rarity=rarity)
    if not seed:
        return st
    r = random.Random("%s %d" % (rarity, seed))
    sg = r.choice((-1, 1))
    k = r.choice(("doblada", "caida", "torcida", "alta"))
    h1, h2 = r.uniform(2.1, 3.0) * sg, r.uniform(1.5, 2.8) * sg
    st["bends"] = {
        "doblada": ((0.34, 0.20, 14, 0.2), (0.52, 0.22, 50, h1), (0.77, 0.24, 62, h2)),
        "caida": ((0.40, 0.26, 40, h1), (0.63, 0.24, 62, h2), (0.85, 0.18, 34, h2)),
        "torcida": ((0.36, 0.20, 28, -h1 * 0.6), (0.60, 0.24, 66, h1), (0.83, 0.20, 46, h2)),
        "alta": ((0.46, 0.24, 18, h1), (0.74, 0.24, 72, h2)),
    }[k]
    st["caida"] = k
    st["length"] = r.uniform(0.36, 0.43)
    f = r.uniform(0.90, 1.10)
    st["brim"] = tuple(b * f * r.uniform(0.95, 1.05) for b in st["brim"])
    st["edge"] = (r.uniform(-0.012, 0.002), r.uniform(0.014, 0.036), r.uniform(0.006, 0.024))
    st["wave"] = (r.choice((2, 3, 4, 5)), r.uniform(0.006, 0.013), r.uniform(0, TAU))
    st["felt"], st["lining"], st["ribbon"] = r.choice(FELTS), r.choice(LININGS), r.choice(RIBBONS)
    st["metal"] = r.choice((SILVER, SILVER, OLD_GOLD))
    side = r.choice((-1, 1))
    st["moon"] = (side * r.uniform(0.15, 0.35), r.uniform(0.088, 0.094))
    st["swags"] = (((0.5, -side * r.uniform(0.8, 1.1), 0.062, 0.016), (2.1, side * r.uniform(1.15, 1.4), 0.062, 0.016))
                   + (((-0.6, -side * r.uniform(0.5, 0.7), 0.028, 0.012),) if r.random() < 0.6 else ()))
    st["star"] = r.choice(("copa", "ala"))
    return st


# ------------------------------------------------------------------ surfaces (hat frame, numpy only)

def ss(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rot(axis, g):
    x, y, z = axis
    c, s = math.cos(g), math.sin(g)
    K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) * c + s * K + (1 - c) * np.outer(axis, axis)


def radial(a):
    """Hat frame: x left, y back, z up; azimuth 0 = front (-y)."""
    a = np.asarray(a, float)
    return np.stack([np.sin(a), -np.cos(a), np.zeros_like(a)], -1)


class Hat:
    """Crown and brim surfaces of a style over the band R (callable of the azimuth, m)."""

    def __init__(self, st, R, size=1.0):
        self.st, self.R, self.size = st, R, size
        self.a = np.linspace(math.pi, -math.pi, GRID["nu"] + 1)       # the cut is the back seam (ends doubled)
        self.t = np.linspace(0, 1, GRID["nv"])
        self.spine()
        self.crown = self.crown_grid()
        self.cn = self.normals(self.crown)

    # crown
    def spine(self):
        n = 400
        L = self.st["length"] * self.size
        t = np.linspace(0, 1, n)
        M, c = np.eye(3), np.zeros(3)
        C, F = [c], [M]
        for i in range(1, n):
            for (t0, w, ang, head) in self.st["bends"]:
                d = ss(t0 - w / 2, t0 + w / 2, t[i]) - ss(t0 - w / 2, t0 + w / 2, t[i - 1])
                if d > 0:
                    r = radial(head)
                    ax = np.array([-r[1], r[0], 0.0])            # up x radial: turns the up axis toward `head`
                    M = M @ rot(ax, math.radians(ang) * d)
            c = c + M[:, 2] * L / (n - 1)
            C.append(c)
            F.append(M)
        self.st_t, self.st_C, self.st_F = t, np.array(C), np.array(F)

    def prof(self, t):
        x, y = np.array(PROFILE).T
        # monotone enough for a smoothed table: linear, then averaged
        q = np.linspace(-0.04, 1.04, 400)
        v = np.interp(q, x, y, left=1.0)
        for _ in range(60):
            v[1:-1] = 0.25 * v[:-2] + 0.5 * v[1:-1] + 0.25 * v[2:]
        return np.interp(t, q, v)

    def crown_grid(self):
        a, t = np.meshgrid(self.a, self.t, indexing="ij")
        R = self.R(self.a)
        Rm = R.mean()
        k = ss(0.15, 0.75, t)
        rho = (R[:, None] * (1 - k) + Rm * k) * self.prof(t)
        st = self.st
        for (t0, w, ang, head) in st["bends"]:       # cloth folds: a valley on the inside of the bend, a ridge on each side
            g = math.radians(ang)
            A = st["fold"] * min(g / 0.9, 1.2)
            cd = np.cos(a - head)
            inn = np.clip(cd, 0, 1) ** 1.2
            e = lambda c, s: np.exp(-((t - c) / (s * w)) ** 2)        # noqa: E731
            lim = np.minimum(1.0, rho / 0.05)
            rho = rho + lim * A * (-1.4 * inn * e(t0 + 0.03 * np.sin(2 * a), 0.26) + 0.45 * inn * e(t0 - 0.52 * w, 0.32) + 0.35 * inn * e(t0 + 0.50 * w, 0.28))
            side = np.exp(-((np.abs(cd) - 0.25) / 0.45) ** 2)
            rho = rho + lim * A * 0.22 * side * e(t0, 0.5) * np.sin(TAU * (t - t0) / (0.50 * w) + 1.5 * a)
        D = st["drape"]
        win = ss(0.10, 0.26, t) * (1 - ss(0.86, 1.0, t))
        rho = rho + D * win * (np.sin(3 * a + 13 * t + 0.7) * 0.7 + np.sin(2 * a - 19 * t + 2.0) * 0.6 + 0.15 * np.sin(5 * a + 9 * t))
        rho = np.maximum(rho, 0.0012) * np.sqrt(np.clip((1 - t) / 0.03, 0, 1))        # a rounded, closed tip
        c = np.stack([np.interp(t, self.st_t, self.st_C[:, i]) for i in range(3)], -1)
        F = np.stack([np.interp(t, self.st_t, self.st_F[:, i, j]) for i in range(3) for j in range(3)], -1).reshape(t.shape + (3, 3))
        r = radial(a)
        P = c + rho[..., None] * np.einsum("...ij,...j->...i", F, r)
        for _ in range(16):      # soft cloth (the rows are 3 mm apart)
            Q = P.copy()
            W = np.concatenate([P[-2:-1], P, P[1:2]])         # closed round the back
            Q[:, 1:-1] = 0.4 * P[:, 1:-1] + 0.15 * (W[:-2, 1:-1] + W[2:, 1:-1] + P[:, :-2] + P[:, 2:])
            P = Q
        P[-1] = P[0]
        return P

    @staticmethod
    def normals(P):
        W = np.concatenate([P[-2:-1], P, P[1:2]])
        du = (W[2:] - W[:-2])
        dv = np.gradient(P, axis=1)
        n = np.cross(dv, du)
        n /= np.maximum(np.linalg.norm(n, axis=2), 1e-12)[..., None]
        if (n[:, 3] * radial(np.linspace(math.pi, -math.pi, len(P)))).sum(-1).mean() < 0:
            n = -n
        d = P[0, -1] - P[:-1, -4].mean(0)       # the tip
        n[:, -1] = d / np.linalg.norm(d)
        return n

    def on_crown(self, a, t):
        """Point and normal of the crown's outer cloth."""
        a = (np.asarray(a, float) + math.pi) % TAU - math.pi
        t = np.clip(np.asarray(t, float), 0, 1)
        x = (math.pi - a) / TAU * GRID["nu"]
        y = t * (GRID["nv"] - 1)
        i, j = np.clip(x.astype(int), 0, GRID["nu"] - 1), np.clip(y.astype(int), 0, GRID["nv"] - 2)
        u, v = (x - i)[..., None], (y - j)[..., None]
        out = []
        for G in (self.crown, self.cn):
            out.append((1 - u) * (1 - v) * G[i, j] + u * (1 - v) * G[i + 1, j] + (1 - u) * v * G[i, j + 1] + u * v * G[i + 1, j + 1])
        n = out[1] / np.maximum(np.linalg.norm(out[1], axis=-1), 1e-12)[..., None]
        return out[0], n

    def t_of(self, h):
        """Spine share at a height over the plane (the crown's foot is straight)."""
        return np.asarray(h, float) / (self.st["length"] * self.size)

    def mesh_rows(self, j0):
        """Rows of the crown's grid the mesh keeps: closer where it bends."""
        t = self.t[j0:]
        d = 1 + sum(3.0 * np.exp(-((t - b[0]) / (0.65 * b[1])) ** 2) for b in self.st["bends"]) + 6.0 * ss(0.92, 1.0, t)
        c = np.concatenate([[0], np.cumsum(d[1:])])
        return np.unique(j0 + np.round(np.interp(np.linspace(0, c[-1], GRID["rows"]), c, np.arange(len(t)))).astype(int))

    # brim
    def width(self, a):
        f, s, b = (w * self.size for w in self.st["brim"])
        c = np.cos(a)
        return s + np.where(c > 0, (f - s) * c ** 2, (b - s) * c ** 2)

    def brim(self, a, s):
        """Top face."""
        a, s = np.broadcast_arrays(np.asarray(a, float), np.asarray(s, float))
        st = self.st
        lift, side, back = st["edge"]
        k, wa, ph = st["wave"]
        c, sn = np.cos(a), np.sin(a)
        h = s ** 1.6 * (np.where(c > 0, lift, -back) * c ** 2 - side * sn ** 2)
        h = h + wa * s ** 2 * (np.sin(k * a + ph) + 0.45 * np.sin((k + 2) * a + 2.3 * ph)) * (0.55 + 0.45 * sn ** 2)
        h = h + st["curl"] * ss(0.70, 1.0, s) * (0.4 + 0.6 * sn ** 2)
        h = h + 0.0010 * s * np.sin(11 * a + 5 * s)
        r = self.R(a) + self.width(a) * s
        h = h + 0.0020 * np.exp(-s * self.width(a) / 0.0030)
        return radial(a) * r[..., None] + np.stack([0 * h, 0 * h, h], -1)

    def brim_n(self, a, s, d=1e-3):
        s = np.clip(s, 0.0, 1.0)
        du = self.brim(a + d, s) - self.brim(a - d, s)
        dv = self.brim(a, np.minimum(s + d, 1.0)) - self.brim(a, np.maximum(s - d, 0.0))
        n = np.cross(dv, du)
        n /= np.maximum(np.linalg.norm(n, axis=-1), 1e-12)[..., None]
        return np.where(n[..., 2:] < 0, -n, n)

    def under(self, a, r):
        """Height of the brim's underside at a radius (past its edge: the edge's)."""
        s = np.clip((r - self.R(a)) / self.width(a), 0, 1)
        return self.brim(a, s)[..., 2] - THICK


class Mesh:
    """Grids and solids gathered into one mesh: position, normal (dense, or 0), UV, faces with material and smooth."""

    def __init__(self):
        self.V, self.N, self.U, self.F, self.M, self.S, self.X = [], [], [], [], [], [], []
        self.n = 0

    def add(self, V, F, mat, N=None, U=None, smooth=True, period=0.0):
        """period: the U's turn round a closed grid."""
        V = np.asarray(V, float).reshape(-1, 3)
        self.X.append(np.full(len(V), period))
        self.V.append(V)
        self.N.append(np.zeros_like(V) if N is None else np.asarray(N, float).reshape(-1, 3))
        self.U.append((V[:, :2] + V[:, 2:] * 0.7) if U is None else np.asarray(U, float).reshape(-1, 2))
        self.F += [tuple(int(self.n + i) for i in f) for f in F]
        self.M += [mat] * len(F)
        self.S += [smooth] * len(F)
        self.n += len(V)

    def grid(self, P, mat, N, U, turn=0.0, closed=False):
        """closed: the last column is the first one (welded: malla_ligera opened cracks along a doubled cut); its U turns by
        `turn` (0: the U is planar)."""
        nu, nv = P.shape[:2]
        N, U = np.broadcast_to(N, P.shape), np.asarray(U, float).reshape(nu, nv, 2)
        cols = nu - 1 if closed else nu
        F = [(i * nv + j, ((i + 1) % cols) * nv + j, ((i + 1) % cols) * nv + j + 1, i * nv + j + 1) for i in range(nu - 1) for j in range(nv - 1)]
        X, Y = P[:cols].reshape(-1, 3), N[:cols].reshape(-1, 3)
        q = F[len(F) // 2]          # outward by the normals given
        if np.cross(X[q[1]] - X[q[0]], X[q[2]] - X[q[0]]) @ Y[list(q)].mean(0) < 0:
            F = [f[::-1] for f in F]
        self.add(X, F, mat, Y, U[:cols].reshape(-1, 2), period=turn if closed else 0.0)


FELT, LINING, RIB, SEAM, METAL = range(5)


def arc(P):
    return np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])


def build_cloth(H, M):
    j0 = int(np.searchsorted(H.t, H.t_of(RIBBON[1] - 0.010)))         # from under the ribbon up: nothing to poke out of it
    J, k = H.mesh_rows(j0), GRID["step"]
    a, t = H.a[::k], H.t[J]
    P, N = H.crown[::k][:, J], H.cn[::k][:, J]
    share = (math.pi - a) / TAU
    turn = 3 / CLOTH_REP             # m of cloth round the crown: whole tiles
    u = np.tile((share * turn)[:, None], (1, len(t)))
    L = H.st["length"] * H.size
    M.grid(P[:, :-1], FELT, N[:, :-1], np.stack([u, np.tile(t * L, (len(a), 1))], -1)[:, :-1], turn, True)
    c, nv = len(a) - 1, len(t) - 1     # the tip: one point
    base = M.n - c * nv
    tip = M.n
    M.add(P[:1, -1], [(base + i * nv + nv - 1 - tip, base + ((i + 1) % c) * nv + nv - 1 - tip, 0) for i in range(c)], FELT, N[:1, -1], [(turn / 2, L)])
    V = np.vstack(M.V)
    q = M.F[-1]
    if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ M.N[0].reshape(-1, 3)[nv - 1 + nv * (c - 1)] < 0:
        M.F[-c:] = [f[::-1] for f in M.F[-c:]]
    # inside: a felt sweatband and facing (lining there caught the light as a bright ring over the hair)
    th = np.linspace(0.0, H.t_of(LINING_TOP), 3)
    Pi, Ni = H.on_crown(a[:, None], np.tile(th, (len(a), 1)))
    Pi = Pi - Ni * THICK
    Pi[:, 0, 2] -= 0.0008
    M.grid(Pi, FELT, -Ni, np.stack([u[:, :3], np.tile(th * L, (len(a), 1))], -1), turn, True)
    # brim: both faces
    b = np.linspace(math.pi, -math.pi, GRID["ring"] + 1)
    e = BIND / H.width(b)[:, None]          # a row at the binding's edge, the last one under it: nothing to poke out of it
    Q = np.concatenate([np.tile((0.0, 0.10, 0.36, 0.60, 0.79), (len(b), 1)), 1 - e, 1 - 0.6 * e], 1)
    A = np.tile(b[:, None], (1, Q.shape[1]))
    T = H.brim(A, Q)
    n = H.brim_n(A, Q)
    n[:, 0] = n[:, 1]
    M.grid(T, FELT, n, T[..., :2], closed=True)
    D = (T - n * THICK)[:, [0, 2, 3, 4, 5, 6]]
    inner = radial(b) * (H.R(b) - THICK - 0.0006)[:, None]          # under the crown's foot, to the sweatband
    inner[:, 2] = D[:, 0, 2] - 0.0002
    D = np.concatenate([inner[:, None], D], 1)
    nd = n[:, [0, 0, 2, 3, 4, 5, 6]]
    M.grid(D, LINING, -nd, D[..., :2], closed=True)
    # edge binding: folded over both faces
    w = H.width(b)
    pe, ne = H.brim(b, 1.0), H.brim_n(b, 1.0)
    out = pe - H.brim(b, 0.97)
    out /= np.linalg.norm(out, axis=1)[:, None]
    mid = pe - ne * THICK / 2
    rows, nrm = [], []
    for x, y in ((-BIND, 0.0007), (-0.004, 0.0016)):
        si = 1 + x / w
        p, q = H.brim(b, si), H.brim_n(b, si)
        rows.append(p + q * y), nrm.append(q)
    h2 = THICK / 2 + 0.0014
    for g in (40, -40):
        d = out * math.cos(math.radians(g)) + ne * math.sin(math.radians(g))
        rows.append(mid + d * h2), nrm.append(d)
    for x, y in ((-0.004, 0.0016), (-BIND, 0.0007)):
        si = 1 + x / w
        p, q = H.brim(b, si), H.brim_n(b, si)
        rows.append(p - q * (THICK + y)), nrm.append(-q)
    G, Gn = np.stack(rows, 1), np.stack(nrm, 1)
    v = arc(G[GRID["ring"] // 4])
    k = round(arc(pe)[-1] / STITCH)
    M.grid(G, RIB, Gn, np.stack(np.broadcast_arrays((np.linspace(0, k, len(b)))[:, None], (v / v[-1])[None]), -1), float(k), True)
    # ribbon round the crown's foot
    r0, r1 = RIBBON
    hh = np.array([r0, (r0 + r1) / 2, r1 - 0.0005, r1])
    off = np.array([0.0020, 0.0023, 0.0020, 0.0000])
    Pr, Nr = H.on_crown(a[:, None], np.tile(H.t_of(hh), (len(a), 1)))
    Pr = Pr + Nr * off[None, :, None]
    k = round(arc(Pr[:, 1])[-1] / STITCH)
    M.grid(Pr, RIB, Nr, np.stack(np.broadcast_arrays((share * k)[:, None], ((hh - r0) / (r1 - r0))[None]), -1), float(k), True)
    # lapped seam up the back, over the crown's cut
    tt = np.append(H.t_of(RIBBON[1] - 0.0002), t[(t > H.t_of(RIBBON[1] + 0.004)) & (t < 0.975)])          # the crown's own rows
    prof = ((-1.0, 0.0), (-0.84, 0.0016), (0.84, 0.0016), (1.0, 0.0))
    pc, nc = H.on_crown(np.full(len(tt), math.pi - 1e-6), tt)
    tang = np.gradient(pc, axis=0)
    tang /= np.linalg.norm(tang, axis=1)[:, None]
    nc = nc - tang * (nc * tang).sum(1)[:, None]
    nc /= np.linalg.norm(nc, axis=1)[:, None]
    sd = np.cross(tang, nc)
    hw = SEAM_W * np.minimum(1.0, 0.35 + 0.65 * (1 - ss(0.72, 1.0, tt)))
    fade = 1 - 0.8 * ss(0.85, 0.975, tt)          # it dies in the tip
    R_loc = np.maximum(np.linalg.norm(pc - np.stack([np.interp(tt, H.st_t, H.st_C[:, i]) for i in range(3)], -1), axis=1), 0.004)
    Gs = np.stack([pc + sd * (x * hw)[:, None] + nc * (y * fade - 0.5 * (x * hw) ** 2 / R_loc)[:, None] for x, y in prof], 1)
    Gn = np.stack([nc + sd * (0.5 * x) for x, _ in prof], 1)
    Gn /= np.linalg.norm(Gn, axis=2)[..., None]
    M.grid(Gs, SEAM, Gn, np.stack(np.broadcast_arrays((arc(pc) / STITCH)[:, None], np.array([0, 0.08, 0.92, 1.0])[None]), -1))


# ------------------------------------------------------------------ ornaments

def frame(n, up):
    n = n / np.linalg.norm(n)
    x = np.cross(up, n)
    x /= np.linalg.norm(x)
    return np.stack([x, np.cross(n, x), n], 1)       # columns: right, up, out


def moon(M, p, n, up, R_bend, size=1.0, turn=0.0, horns=1.0):
    """Domed crescent lying on the crown (bent to it), horns to its right."""
    B = frame(n, up)
    r, w, t = MOON["r"] * size, MOON["w"] * size, MOON["t"] * size
    k = 18
    V, F = [], []
    for i in range(k + 1):
        x = -1 + 2 * i / k
        g = x * 2.28
        wd = w * (1 - abs(x) ** 2.2) + 0.0006
        c = np.array([-math.cos(g) * horns, math.sin(g)]) * (r - w * 0.5)
        d = np.array([-math.cos(g) * horns, math.sin(g)])
        z = t * (0.35 + 0.65 * (1 - abs(x) ** 2))
        for off, h in ((0.5, 0.0), (0.5, z * 0.45), (0.06, z), (-0.5, z * 0.45), (-0.5, 0.0)):
            q = c + d * wd * off
            q = np.array([q[0] * math.cos(turn) - q[1] * math.sin(turn), q[0] * math.sin(turn) + q[1] * math.cos(turn)])
            V.append(p + B @ np.array([q[0], q[1], h - q[0] ** 2 / (2 * R_bend) + 0.0006]))
    for i in range(k):
        for j in range(4):
            F.append((i * 5 + j, i * 5 + j + 1, (i + 1) * 5 + j + 1, (i + 1) * 5 + j))
    F.append(tuple(range(5))[::-1]), F.append(tuple(range(k * 5, k * 5 + 5)))
    M.add(V, F if horns > 0 else [f[::-1] for f in F], METAL, smooth=False)
    return B


def star(M, p, n, up, size=1.0, turn=0.0, both=False):
    """Faceted five-point star, ridged in front (both: on the two faces)."""
    B = frame(n, up)
    r, t, k = STAR["r"] * size, STAR["t"] * size, STAR["n"] * 2
    out = []
    for i in range(k):
        g = math.pi / 2 + turn + TAU * i / k
        q = r * (1.0 if i % 2 == 0 else STAR["inner"])
        out.append((q * math.cos(g), q * math.sin(g)))
    V = [p + B @ np.array([x, y, 0.0008]) for x, y in out] + [p + B @ np.array([x, y, t * 0.35]) for x, y in out]
    V += [p + B @ np.array([0, 0, t])]
    F = [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)] + [(k + i, k + (i + 1) % k, 2 * k) for i in range(k)]
    V += [p + B @ np.array([0, 0, -t * 0.55 if both else 0.0006])]
    F += [((i + 1) % k, i, 2 * k + 1) for i in range(k)]
    M.add(V, F, METAL, smooth=False)
    return p + B @ np.array([0, r * 1.02, t * 0.35])


def torus(M, pts, wire, sides):
    """Closed wire through the points (flat loop)."""
    k = len(pts)
    c = pts.mean(0)
    T = np.roll(pts, -1, 0) - np.roll(pts, 1, 0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    nn = np.cross(pts[0] - c, pts[k // 4] - c)
    nn /= np.linalg.norm(nn)
    V, N, F = [], [], []
    for i in range(k):
        o = np.cross(T[i], nn)
        for j in range(sides):
            g = TAU * (j + 0.5) / sides
            d = math.cos(g) * o + math.sin(g) * nn
            V.append(pts[i] + wire * d), N.append(d)
    for i in range(k):
        for j in range(sides):
            F.append((i * sides + j, ((i + 1) % k) * sides + j, ((i + 1) % k) * sides + (j + 1) % sides, i * sides + (j + 1) % sides))
    q = F[0]
    if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ N[q[0]] < 0:
        F = [f[::-1] for f in F]
    M.add(V, F, METAL, N)


def chain(M, P, N, start=0):
    """Links along a path, flat and upright in turn."""
    L = arc(P)
    n = max(int(round(L[-1] / LINK["step"])), 1)
    s = (np.arange(n) + 0.5) * L[-1] / n
    C = np.stack([np.interp(s, L, P[:, i]) for i in range(3)], 1)
    E = np.stack([np.interp(s, L, N[:, i]) for i in range(3)], 1)
    T = np.stack([np.interp(np.minimum(s + 0.003, L[-1]), L, P[:, i]) - np.interp(np.maximum(s - 0.003, 0), L, P[:, i]) for i in range(3)], 1)
    for i in range(n):
        tg = T[i] / np.linalg.norm(T[i])
        e = E[i] - tg * (E[i] @ tg)
        e /= np.linalg.norm(e)
        wd = np.cross(tg, e)
        if (i + start) % 2:
            wd = e
        g = (np.arange(LINK["n"]) + 0.5) * TAU / LINK["n"]
        x = np.cos(g) * (LINK["long"] / 2 - LINK["r"])
        y = np.sin(g) * (LINK["wide"] / 2 - LINK["r"])
        torus(M, C[i] + x[:, None] * tg + y[:, None] * wd, LINK["r"], LINK["sides"])
    return n


def crown_path(H, a0, h0, a1, h1, sag, n=80):
    u = np.linspace(0, 1, n)
    a = a0 + (a1 - a0) * u
    h = h0 + (h1 - h0) * u - sag * 4 * u * (1 - u)
    P, N = H.on_crown(a, H.t_of(h))
    over = 0.0022 * (ss(RIBBON[1] + 0.006, RIBBON[1], h))
    return P + N * (0.0032 + over)[:, None], N


def moon_at(H, g, out=0.0):
    """(azimuth, height) of a point of the moon: g rad along the crescent (0 its back, +-2.28 the horns)."""
    a, h = H.st["moon"]
    side = float(np.sign(a))
    c = np.array([-math.cos(g) * side, math.sin(g)]) * (MOON["r"] - MOON["w"] * 0.5 + out)
    tr = -0.45 * side
    x, y = c[0] * math.cos(tr) - c[1] * math.sin(tr), c[0] * math.sin(tr) + c[1] * math.cos(tr)
    return a + x / (float(H.R(np.array(a))) * 0.93), h + y


def orn_moon(H, M):
    a, h = H.st["moon"]
    p, n = H.on_crown(np.array(a), H.t_of(h))
    q, _ = H.on_crown(np.array(a), H.t_of(h + 0.01))
    moon(M, p + n * 0.0004, n, q - p, float(H.R(np.array(a))) * 0.9, turn=-0.45 * np.sign(a), horns=float(np.sign(a)))


def orn_chain(H, M):
    a, h = H.st["moon"]
    side = float(np.sign(a))
    k = 0
    for (g0, a1, h1, sag) in H.st["swags"]:         # hung from the moon like a clasp, to a pin on each side
        P, N = crown_path(H, *moon_at(H, g0, MOON["w"] * 0.5), a1, h1, sag)
        k += chain(M, P, N)
        p, n = H.on_crown(np.array(a1), H.t_of(h1))          # the pin
        over = 0.0022 * float(ss(RIBBON[1] + 0.006, RIBBON[1], h1))
        g, _ = H.on_crown(np.array(a1), H.t_of(h1 + 0.01))
        star(M, p + n * (0.0010 + over), n, g - p, 0.62)
    print("cadena: %d eslabones" % k)


def orn_star(H, M):
    a, h = H.st["moon"]
    side = float(np.sign(a))
    if H.st["star"] == "copa":      # hangs from the moon over the ribbon
        hs = h - MOON["r"] - 0.012 - STAR["r"] * 0.85
        P, N = crown_path(H, a, h - MOON["r"] + MOON["w"] * 0.6, a, hs + STAR["r"] * 0.85, 0.0, 12)
        P = P + N * np.linspace(0.0005, 0.0040, 12)[:, None]           # it comes out to hang over the ribbon
        chain(M, P, N, 1)
        p, n = H.on_crown(np.array(a), H.t_of(hs))
        q, _ = H.on_crown(np.array(a), H.t_of(h))
        star(M, p + n * 0.0062, n, q - p, both=True)            # its back clears the ribbon, its points too (the crown is round)
        return
    # "ala": down the crown, across the brim and over its edge, the star hanging in the air beside the face
    b = a + side * 0.35
    P, N = crown_path(H, a, h - MOON["r"] + 0.004, b, 0.012, 0.0, 30)
    s = np.linspace(0.06, 1.0, 40)
    Q, n = H.brim(np.full(40, b), s), H.brim_n(np.full(40, b), s)
    Q = Q + n * (0.0030 + 0.0014 * ss(1 - 0.02 / H.width(b), 1.0, s))[:, None]
    down = H.down
    e = Q[-1] + radial(b) * 0.006 + down * 0.006
    D = np.array([e + down * x for x in np.linspace(0, 0.026, 8)])
    path = np.concatenate([P, Q, D])
    Nn = np.concatenate([N, n, np.tile(radial(b), (8, 1))])
    L = arc(path)
    x = np.linspace(0, L[-1], 120)
    path, Nn = (np.stack([np.interp(x, L, Z[:, i]) for i in range(3)], 1) for Z in (path, Nn))
    for _ in range(4):
        path[1:-1] = 0.25 * path[:-2] + 0.5 * path[1:-1] + 0.25 * path[2:]
    chain(M, path, Nn, 1)
    star(M, D[-1] + down * STAR["r"] * 1.05 * 1.15, radial(b) * 0.2 + radial(0.0), -down, 1.15, both=True)


ORNAMENTS = {"luna": orn_moon, "cadena": orn_chain, "estrella": orn_star}


# ------------------------------------------------------------------ Blender

GALLERY = os.path.join(DIR, "..", "..", "docs", "galeria", "personajes", "sombrero_mago")
Z = ("z_cara", "z_frente34", "z_ala", "z_nuca", "z_cadena", "z_cadena2", "z_punta", "z_costura", "z_forro", "z_arriba")
SHEETS = {      # file: rows of tiles (system Python with Pillow, after the Blender runs)
    "conjunto": [["f_cab_frente", "f_cab_34", "f_cab_perfil", "f_cab_34atras", "f_cab_espalda"], ["m_cab_frente", "m_cab_34", "m_cab_perfil", "m_cab_34atras", "m_cab_espalda"]],
    "trajes_f": [["f_%s_%s" % (k, v) for v in ("abajo0", "abajo-35", "abajo150", "guardia-25", "correr-55", "sentada-40")] for k in ("vestido_maga_f", "tunica_maga_f")],
    "traje_m": [["m_sotana_mago_m_" + v for v in ("abajo0", "abajo-35", "abajo150", "guardia-25", "correr-55", "sentada-40")]],
    "ampliaciones_f": [["f_" + z for z in Z[:5]], ["f_" + z for z in Z[5:]]],
    "ampliaciones_m": [["m_" + z for z in Z[:5]], ["m_" + z for z in Z[5:]]],
    "poses_f": [["f_pose_" + x for x in ("guardia", "sentada", "correr", "arriba")], ["f_pose_" + x for x in ("atras", "cabizbajo", "ladeada", "girada")]],
    "poses_m": [["m_pose_" + x for x in ("guardia", "sentada", "correr", "arriba")], ["m_pose_" + x for x in ("atras", "cabizbajo", "ladeada", "girada")]],
    "variacion_f": [["f_var%d_%s" % (k, v) for v in "fqpe"] for k in (4, 7, 14)],
    "variacion_m": [["m_var%d_%s" % (k, v) for v in "fqpe"] for k in (4, 7, 14)],
}
SHOW = dict(f=("alborotado", "media_melena", "lacio_largo", "coletas", "rodetes", "trenzas"),
            m=("engominado", "despeinado", "media_melena", "lacio_largo", "coletas", "flequillo"))
for _x in "fm":         # each style: before (no hat) and worn from four sides
    SHEETS["peinados_" + _x] = [["%s_pelo_%s_%s" % (_x, _k, _v) for _v in "sfqpe"] for _k in SHOW[_x]]


def sheets(h=640):
    from PIL import Image
    tiles = os.path.join(DIR, "salida", "Armaduras", "_tiles_sombrero")
    os.makedirs(GALLERY, exist_ok=True)
    for name, rows in SHEETS.items():
        rows = [[os.path.join(tiles, t + ".png") for t in r] for r in rows]
        if not all(os.path.exists(t) for r in rows for t in r):
            print("faltan fotos:", name)
            continue
        W = Image.new("RGB", (h * max(len(r) for r in rows), h * len(rows)), (184, 190, 200))
        for j, r in enumerate(rows):
            for i, t in enumerate(r):
                W.paste(Image.open(t).convert("RGB").resize((h, h), Image.LANCZOS), (i * h, j * h))
        W.save(os.path.join(GALLERY, "sombrero_mago_raro_%s.jpg" % name), quality=88)
        print(name, W.size)


if __name__ == "__main__" and "hojas" in sys.argv:
    sheets()
    sys.exit(0)

if __name__ == "__main__" and "bpy" not in sys.modules:
    try:
        import bpy      # noqa: F401
    except ImportError:         # self-check: the surfaces are sound
        for sd in (0, 1, 2, 3):
            H_ = Hat(variant(sd), lambda a: 0.125 + 0 * np.asarray(a, float))
            H_.down = np.array([0, 0, -1.0])
            M_ = Mesh()
            build_cloth(H_, M_)
            for o_ in H_.st["ornaments"]:
                ORNAMENTS[o_](H_, M_)
            V_ = np.vstack(M_.V)
            assert np.isfinite(V_).all() and max(max(f) for f in M_.F) < len(V_)
            assert abs(np.linalg.norm(H_.cn, axis=2) - 1).max() < 1e-6
            assert H_.under(np.array(0.0), np.array(0.2)) < H_.brim(np.array(0.0), np.array(0.5))[2]
            print("semilla", sd, "vertices", len(V_), "alto", round(V_[:, 2].max(), 3), "ancho", round(np.ptp(V_[:, 0]), 3))
        print("OK")
        sys.exit(0)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import abrigo_mago as am  # noqa: E402
import armadura_brazos as ab  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_tela as at  # noqa: E402
import armadura_piernas as al  # noqa: E402
import armadura_casco as ac  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_casco as fc  # noqa: E402
import femenina_peto as fp  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import malla_ligera as ml  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

EXPOSURE = -0.5           # the skin burned white and the felt lost its grain
TILES = os.path.join(ap.OUT, "_tiles_sombrero")
NEUTRAL = (0.62, 0.62, 0.62)         # mid grey: near white the overlay left no grain
CLOTHS = dict(
    fieltro=dict(src="caban", alb=True, col=NEUTRAL, metal=0.0, rough=(0.80, 1.0), rep=CLOTH_REP, nor=2.2, mix=0.75, grain=4.5, emit=0.0),
    forro=dict(src="floral_jacquard", alb=True, col=NEUTRAL, metal=0.0, rough=(0.38, 0.80), rep=CLOTH_REP, nor=1.6, mix=0.75, grain=5.5, emit=0.0),
    cinta=dict(src="rough_linen", alb=True, col=NEUTRAL, metal=0.0, rough=(0.40, 0.75), rep=1.0, nor=1.3, mix=0.45, grain=2.5, emit=0.0),
    costura=dict(src="caban", alb=True, col=NEUTRAL, metal=0.0, rough=(0.80, 1.0), rep=1.0, nor=1.6, mix=0.75, grain=4.5, emit=0.0),
)
METAL_SPEC = dict(pp.SOFT["acero_borde"], grain=5.0, mix=0.45, nor=2.0, rough=(0.15, 0.60), src="blue_metal_plate")
# stitched strips: where the thread rows run across the strip, the cloth's share of the thread's light (the tint is the
# thread's, the cloth is darker), ribs of the weave (0 = felt)
STRIPS = dict(cinta=dict(rows=(0.10, 0.90), cloth=1.0, ribs=34, w=0.026), costura=dict(rows=(0.22, 0.78), cloth=0.55, ribs=0, w=0.065))
STITCHES = 10               # per map (STITCH m): 5 mm a stitch


def strip_maps(name, s):
    """Base, ms and normal (2K) of a stitched strip: the Poly Haven cloth, ribs across and thread dashes along the rows."""
    maps = pp.unity_maps(name, s)
    img = bpy.data.images.load(maps["base"], check_existing=False)
    W, Hh = img.size
    px = np.array(img.pixels[:], np.float32).reshape(Hh, W, 4)
    v, u = (np.mgrid[0:Hh, 0:W] + 0.5) / np.array([Hh, W])[:, None, None]
    p = STRIPS[name.split("_")[-1]]
    px[..., :3] *= p["cloth"] ** (1 / 2.2)
    h = np.zeros((Hh, W), np.float32)
    if p["ribs"]:
        h += 0.35 * np.sin(TAU * p["ribs"] * u)
        px[..., :3] *= (0.94 + 0.06 * np.sin(TAU * p["ribs"] * u))[..., None]
    for r in p["rows"]:
        x = (u * STITCHES) % 1.0 - 0.5
        y = (v - r) / p["w"]
        d = np.hypot(np.maximum(np.abs(x) - 0.22, 0) / 0.12, y)          # a rounded dash
        th = np.clip(1.15 - d, 0, 1)
        twist = 0.85 + 0.15 * np.sin(TAU * (u * STITCHES * 5 + y * 0.6))
        k = np.clip(th * 3, 0, 1)[..., None]
        px[..., :3] = px[..., :3] * (1 - k) + (0.92 * twist)[..., None] * k
        px[..., :3] *= (1 - 0.45 * np.clip(1.5 - np.abs(d - 1.35) * 4, 0, 1))[..., None]         # shade where it pulls the cloth
        h += 6.0 * np.sqrt(th) - 2.0 * np.exp(-(y / 2.2) ** 2)
    px[..., 3] = 1
    img.pixels.foreach_set(np.clip(px, 0, 1).ravel())
    img.filepath_raw, img.file_format = maps["base"], "PNG"
    img.save()
    bpy.data.images.remove(img)
    nm = bpy.data.images.load(maps["nor"], check_existing=False)
    nm.colorspace_settings.name = "Non-Color"
    W2, H2 = nm.size
    q = np.array(nm.pixels[:], np.float32).reshape(H2, W2, 4)
    if (W2, H2) != (W, Hh):
        h = h[(np.arange(H2) * Hh // H2)][:, (np.arange(W2) * W // W2)]
    gy, gx = np.gradient(h)
    n2 = np.dstack([-gx * 0.35, -gy * 0.35, np.ones_like(h)])
    n1 = q[..., :3] * 2 - 1
    o = np.dstack([n1[..., 0] + n2[..., 0], n1[..., 1] + n2[..., 1], n1[..., 2]])
    o /= np.linalg.norm(o, axis=2, keepdims=True)
    q[..., :3], q[..., 3] = o * 0.5 + 0.5, 1
    nm.pixels.foreach_set(q.ravel())
    nm.filepath_raw, nm.file_format = maps["nor"], "PNG"
    nm.save()
    bpy.data.images.remove(nm)
    return maps


def cloth_mat(part, colour):
    name = "decor_sombrero_" + part
    m = bpy.data.materials.get(name)
    if m is None:
        s = CLOTHS[part]
        if part in STRIPS:
            s = dict(s, maps=strip_maps(name, s))
        m = pp.pbr_mat(name, s, sheen=0.12)
    tag = "%02x%02x%02x" % tuple(int(c * 255) for c in colour)
    k = NEUTRAL[0] ** 2.2 * STRIPS.get(part, {}).get("cloth", 1.0)
    colour = tuple(min((c ** 2.2 / k) ** (1 / 2.2), 1.0) for c in colour)         # the base is grey: the tint makes it up
    return bpy.data.materials.get(name + "_" + tag) or at.tinted(m, colour, tag)


def materials(st):
    tag = "plata" if st["metal"] == SILVER else "oro_viejo"
    rib = st["ribbon"]
    return [cloth_mat("fieltro", st["felt"]), cloth_mat("forro", st["lining"]), cloth_mat("cinta", rib),
            cloth_mat("costura", st["felt"]),
            bpy.data.materials.get("sombrero_metal_" + tag) or pp.pbr_mat("sombrero_metal_" + tag, dict(METAL_SPEC, col=st["metal"]))]


class Head:
    """The hat's frame on a head and the band round it (the skin with every face key at 1)."""

    def __init__(self, body, rig):
        pg.reset_pose(rig)
        me = body.data
        kb = me.shape_keys.key_blocks
        B = np.array([v.co for v in kb[0].data])
        g = body.vertex_groups["Head"].index
        w = np.array([next((x.weight for x in v.groups if x.group == g), 0.0) for v in me.vertices])
        me.calc_loop_triangles()
        T = [t.vertices[:] for t in me.loop_triangles if min(w[list(t.vertices)]) > 0.6]
        shapes = [B] + [np.array([v.co for v in kb[k].data]) for k in list(pv.KEYS_FACE) if k in kb]
        self.trees = [BVHTree.FromPolygons([tuple(p) for p in S], T) for S in shapes]
        idx = np.unique(np.array(T))
        top = B[idx, 2].max()
        hc = fc.HEAD_C if "humano_f" in body.name else ac.HEAD_C
        self.hc = np.array(hc)
        g = math.radians(SIT["tilt"])
        up = np.array([0, math.sin(g), math.cos(g)])
        bk = np.array([0, math.cos(g), -math.sin(g)])
        self.X = np.stack([[1, 0, 0], bk, up], 1)
        # x, back, up -> (1,0,0), bk, up is right handed
        y0 = (B[idx[B[idx, 2] > top - 0.10], 1].min() + B[idx[B[idx, 2] > top - 0.10], 1].max()) / 2
        self.C = np.array([0, y0 + SIT["back"], top - SIT["drop"]["f" if "humano_f" in body.name else "m"]])
        self.size = 1.0
        a = np.linspace(-math.pi, math.pi, 96, endpoint=False)
        r = np.array([max(self.ray(x, h) for h in np.linspace(0, BAND_H, 4)) for x in a])
        r = np.maximum(r, r[::-1].take(range(-1, len(r) - 1)))          # symmetric
        f = np.fft.rfft(r)
        f[6:] = 0
        low = np.fft.irfft(f, len(r))
        low = low + max(0.0, (r - low).max()) + EASE
        self.tab = (np.append(a, math.pi), np.append(low, low[0]))
        self.hz = np.linspace(-0.09, 0.10, 20)
        self.ha = a
        self.hair_floor = np.array([[self.ray(x, h, 1) for h in self.hz] for x in a])
        self.scalp = {h: np.array([self.ray(x, h) for x in a[::4]]) for h in (0.02, 0.04, 0.06)}
        print("cabeza %s: alto %.3f, centro de la banda %s, radio frente %.3f lado %.3f atras %.3f" % (
            body.name, top, np.round(self.C, 3), self.R(np.array(0.0)), self.R(np.array(1.57)), self.R(np.array(3.14))))

    def R(self, a):
        return np.interp((np.asarray(a, float) + math.pi) % TAU - math.pi, *self.tab)

    def floor(self, a, h):
        """Skin radius (basis) at azimuth, height: what hair may not go under."""
        x = ((np.asarray(a) + math.pi) % TAU) / TAU * len(self.ha)
        y = np.clip((np.asarray(h) - self.hz[0]) / (self.hz[1] - self.hz[0]), 0, len(self.hz) - 1.001)
        i, j = x.astype(int) % len(self.ha), y.astype(int)
        u, v = x - np.floor(x), y - j
        k = (i + 1) % len(self.ha)
        G = self.hair_floor
        return (1 - u) * (1 - v) * G[i, j] + u * (1 - v) * G[k, j] + (1 - u) * v * G[i, j + 1] + u * v * G[k, j + 1]

    def ray(self, a, h, n=None):
        d = self.X @ radial(a)
        o = self.C + self.X @ np.array([0, 0, h]) + d * 0.3
        best = 0.0
        for t in self.trees[:n]:
            hit = t.ray_cast(Vector(o), Vector(-d), 0.3)
            if hit[0] is not None:
                best = max(best, 0.3 - hit[3])
        return best

    def to_world(self, P):
        return self.C + np.asarray(P) @ self.X.T

    def to_hat(self, P):
        return (np.asarray(P) - self.C) @ self.X


def build(name, rig, head, st):
    H = Hat(st, head.R, st.get("scale", 1.0))
    H.down = head.X.T @ np.array([0, 0, -1.0])
    M = Mesh()
    build_cloth(H, M)
    for o in st["ornaments"]:
        ORNAMENTS[o](H, M)
    V, N, U = head.to_world(np.vstack(M.V)), np.vstack(M.N) @ head.X.T, np.vstack(M.U)
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in V], [], M.F)
    for m in materials(st):
        me.materials.append(m)
    me.polygons.foreach_set("material_index", M.M)
    me.polygons.foreach_set("use_smooth", M.S)
    me.attributes.new("vuelta", "FLOAT", "POINT").data.foreach_set("value", np.concatenate(M.X).astype(np.float32))
    nd = me.attributes.new("nd", "FLOAT_VECTOR", "POINT")
    nd.data.foreach_set("vector", N.astype(np.float32).ravel())
    uv = me.uv_layers.new(name="UVMap").data
    li = np.array([lp.vertex_index for lp in me.loops])
    uv.foreach_set("uv", U[li].astype(np.float32).ravel())
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ml.lighten(ob, [V], TRIS, uv_by_vertex=True, cap=0.0015)
    me = ob.data
    nd = np.zeros(len(me.vertices) * 3, np.float32)
    me.attributes["nd"].data.foreach_get("vector", nd)
    nd = nd.reshape(-1, 3)
    pn = np.array([p.normal for p in me.polygons])
    ln = np.zeros((len(me.loops), 3))
    for p in me.polygons:
        for l in p.loop_indices:
            q = nd[me.loops[l].vertex_index]
            ln[l] = q if p.use_smooth and (q @ q) > 0.25 else pn[p.index]
    me.normals_split_custom_set([tuple(x) for x in ln])
    per = np.zeros(len(me.vertices), np.float32)
    me.attributes["vuelta"].data.foreach_get("value", per)
    uvl = me.uv_layers.active.data
    for p in me.polygons:            # closed grids: the face over the turn takes the far side's U + one turn
        k = per[me.loops[p.loop_start].vertex_index]
        if k > 0:
            x = [uvl[l].uv[0] for l in p.loop_indices]
            for l, q in zip(p.loop_indices, x):
                if max(x) - q > k / 2:
                    uvl[l].uv[0] = q + k
    for nm in ("nd", "vuelta"):
        me.attributes.remove(me.attributes[nm])
    ob.vertex_groups.new(name="Head").add(range(len(me.vertices)), 1.0, "REPLACE")
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    ob["rareza"], ob["juego"], ob["material"], ob["pieza"] = st["rarity"], st["juego"], "Tela", "casco"
    ob["colores"] = "fieltro,forro,cinta"
    me.calc_loop_triangles()
    by = np.bincount([t.material_index for t in me.loop_triangles], minlength=5)
    print("%s: %d vertices, %d triangulos (fieltro %d, forro %d, cinta %d, costura %d, metal %d)" % (
        (name, len(me.vertices), len(me.loop_triangles)) + tuple(by)))
    for h, r in head.scalp.items():
        _, _ = h, r
        c, _ = H.on_crown(np.linspace(-math.pi, math.pi, 96, endpoint=False)[::4], np.full(24, float(H.t_of(h))))
        print("  copa - craneo a %.0f mm: minimo %.1f mm" % (h * 1000, ((np.linalg.norm(c[:, :2], axis=1) - r).min()) * 1000))
    ob.data.update()
    return ob, H


# ------------------------------------------------------------------ hair

HAIR = dict(margin=0.0055,      # m hair keeps inside the crown and under the brim
            flare=1.1,          # m hair may come out per m under the band
            press=0.009,
            near=(0.030, 0.060),        # m past the band: nearer hair goes into the crown, further hair under the brim
            root=0.004,         # m: ...if its root (its nearest fifth) is past the band too: a spike rooted on the head is not a tail
            far=0.030,          # a lock whose top stands this far past the band over the brim is a tail or a bun: it moves down whole
            bun=dict(locks=8, out=0.015, top=0.080, span=0.8, root=0.012),        # what is a bun: see buns()
            drop=0.11, smooth=8)


def islands(n, E):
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


def inner_r(H, a, h):
    """The crown's inner radius at a height over the plane (its foot is straight; over it the profile shrinks)."""
    t = H.t_of(np.clip(h, 0, 0.14))
    return H.R(a) * H.prof(t) - THICK


def tuck_rule(H, head, P):
    """Hat frame points -> where the hat lets them be. Radii are pressed between the skin and the cloth, not cut: the locks keep
    their order and none goes under the skin."""
    P = P.copy()
    a = np.arctan2(P[:, 0], -P[:, 1])
    r = np.hypot(P[:, 0], P[:, 1])
    h = P[:, 2]
    R = H.R(a)
    m = HAIR["margin"]
    near = 1 - ss(*HAIR["near"], r - R)
    cap = np.where(h >= 0, inner_r(H, a, h) - m, R - THICK - m + HAIR["flare"] * np.maximum(-h - 0.004, 0))
    low = np.minimum(head.floor(a, h) + 0.0008, cap - 0.0015)
    g = np.maximum(cap - low, 1e-4)
    k = np.minimum(HAIR["press"], g * 0.75)           # the outer part of the gap takes everything past it
    x = r - (cap - k)
    soft = np.where(x > 0, cap - k * np.exp(-np.maximum(x, 0) / k), r)
    r2 = np.where((x > 0) & (h > -0.10), r + (soft - r) * near, r)
    f = r2 / np.maximum(r, 1e-9)
    P[:, 0] *= f
    P[:, 1] *= f
    top = H.under(a, r2) - m
    over = (r2 > R - THICK - m) & (h > top) & (r2 < R + H.width(a) + 0.02)
    P[over, 2] = top[over]
    hi = (P[:, 2] > 0.125) & (np.hypot(P[:, 0], P[:, 1]) < R)         # what stands high in the crown: pressed down
    P[hi, 2] = 0.125 + 0.02 * (1 - np.exp(-(P[hi, 2] - 0.125) / 0.02))
    return P


def hat_tree(hat, only=None):
    dg = bpy.context.evaluated_depsgraph_get()
    e = hat.evaluated_get(dg)
    me = e.to_mesh()
    me.calc_loop_triangles()
    V = [tuple(e.matrix_world @ v.co) for v in me.vertices]
    T = [tuple(t.vertices) for t in me.loop_triangles if only is None or t.material_index in only]
    e.to_mesh_clear()
    return BVHTree.FromPolygons(V, T)


def crossing(P, T, bvh):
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


def hair_crossing(hair, hat):
    """Hair triangles crossing the hat's cloth, hair vertices outside it over the brim."""
    bvh = hat_tree(hat, (FELT, LINING, RIB, SEAM))
    return sum(crossing(*[x for i, x in enumerate(hair_arrays(o)) if i in (0, 2)], bvh)[1] for o in hair)


def buns(Q, x, a, lab):
    """Groups of locks that are a bun: many, from one same root (their top vertex) low on the head's side or back, each standing
    out of the head (median `out` m past the band) and narrow (`span` rad)."""
    k, out = HAIR["bun"], []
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


def tuck_hair(hair, hat, H, head):
    """Hair under the hat (Unity: once when it goes on, on the hair's bind pose, all in the hat's frame):
    0. a bun (buns()) comes down whole under the brim, keeping its shape;
    1. a lock (mesh island) standing over the brim further than `far` past the band is a tail, a bun or a loop: the whole lock
       comes down under the brim (at most `drop`), so the style is still there;
    2. over the band's plane hair goes into the crown (inner radius - margin); just under it, it may come out `flare` m per m
       (soft clamp): the fringe and the sides come out from under the hat and take their own shape again 2 cm lower;
    3. nothing stays over the brim's underside;
    4. the displacement is evened along the strands and the rule applied again; what still crosses the cloth is pulled in.
    Returns (vertices moved, locks lowered, triangles crossing before, after)."""
    bvh = hat_tree(hat, (FELT, LINING, RIB, SEAM))
    tot = [0, 0, 0, 0]
    for o in hair:
        P, E, T, Mw = hair_arrays(o)
        tot[2] += crossing(P, T, bvh)[1]
        Q0 = head.to_hat(P)
        lab = islands(len(Q0), E)
        Q = Q0.copy()
        a = np.arctan2(Q[:, 0], -Q[:, 1])
        r = np.hypot(Q[:, 0], Q[:, 1])
        ex = np.where(r > H.R(a) + HAIR["far"], Q[:, 2] - (H.under(a, r) - HAIR["margin"]), -1.0)
        ex[r > H.R(a) + H.width(a) + 0.02] = -1.0
        bun = np.zeros(len(Q), bool)
        for I in buns(Q, r - H.R(a), a, lab):
            d = float((Q[I, 2] - (H.under(a[I], r[I]) - HAIR["margin"]))[r[I] > H.R(a[I])].max())        # all that is out of the band
            Q[I, 2] -= np.clip(d, 0, HAIR["drop"])
            bun[I] = True
            tot[1] += 1
        for l in np.unique(lab[(ex > 0) & ~bun]):
            I = np.where(lab == l)[0]
            e = ex[I]
            # a lock that grazes the brim, or a spike rooted on the head, is the cap of hair itself (lowered, it bared the nape)
            if (e > 0).mean() < 0.12 or np.percentile(r[I] - H.R(a[I]), 20) < HAIR["root"]:
                continue
            Q[I, 2] -= min(float(e.max()), HAIR["drop"])
            tot[1] += 1
        Q1 = tuck_rule(H, head, Q)
        D = Q1 - Q0
        mv = np.linalg.norm(D, axis=1) > 1e-5
        cnt = np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1).astype(float)[:, None]
        for _ in range(HAIR["smooth"]):
            mean = np.stack([np.bincount(E[:, 0], D[E[:, 1], c], len(P)) + np.bincount(E[:, 1], D[E[:, 0], c], len(P)) for c in range(3)], 1) / cnt
            D[mv] += 0.5 * (mean[mv] - D[mv])
        Q = tuck_rule(H, head, Q0 + D)
        for k in range(40):
            bad, n = crossing(head.to_world(Q), T, bvh)
            if not n:
                break
            rr = np.hypot(Q[bad, 0], Q[bad, 1])
            aa = np.arctan2(Q[bad, 0], -Q[bad, 1])
            inn = rr < H.R(aa) + 0.02
            b = bad[inn]
            lo = head.floor(aa[inn], Q[b, 2]) + 0.0006
            Q[b, :2] *= (np.maximum(rr[inn] * 0.97, np.minimum(lo, rr[inn])) / np.maximum(rr[inn], 1e-9))[:, None]
            Q[bad[~inn], 2] -= 0.003
            if k > 14:          # long triangles over the band's edge
                Q[bad, 2] -= 0.002
        tot[3] += crossing(head.to_world(Q), T, bvh)[1]
        tot[0] += int((np.linalg.norm(Q - Q0, axis=1) > 1e-4).sum())
        W = head.to_world(Q)
        Mi = np.linalg.inv(Mw)
        o.data.vertices.foreach_set("co", (W @ Mi[:3, :3].T + Mi[:3, 3]).ravel())
        o.data.update()
    return tot


class Wig:
    """A hairstyle on the head; wear() tucks it under the hat, loose() gives it back."""

    def __init__(self, body, rig, style):
        pg.reset_pose(rig)
        before = set(bpy.data.objects)
        am.sheet_hair(body, style)
        self.new = [o for o in bpy.data.objects if o not in before]
        self.hair = [o for o in self.new if o.type == "MESH"]
        bpy.context.view_layer.update()
        self.co = [[c for v in o.data.vertices for c in v.co] for o in self.hair]
        self.style = style

    def loose(self):
        for o, co in zip(self.hair, self.co):
            o.data.vertices.foreach_set("co", co)
            o.data.update()

    def wear(self, hat, H, head):
        self.loose()
        tot = tuck_hair(self.hair, hat, H, head)
        print("PELO %-22s mueve %5d vertices, baja %3d mechones, triangulos que cruzan %4d -> %d" % ((self.style,) + tuple(tot)))
        return tot

    def remove(self):
        for o in self.new:
            bpy.data.objects.remove(o)


# ------------------------------------------------------------------ checks

def pose_run(r, k):
    pg.pose_arms_down(r, k)
    for b, a in (("Spine", -8), ("LeftUpperLeg", -62), ("LeftLowerLeg", 75), ("RightUpperLeg", 32), ("RightLowerLeg", 50)):
        pg.rotw(r, b, (1, 0, 0), a)
    for s, a in ((1, -35), (-1, 35)):
        pg.rotw(r, ("Left" if s > 0 else "Right") + "UpperArm", (1, 0, 0), -a)
        pg.rotw(r, ("Left" if s > 0 else "Right") + "LowerArm", (1, 0, 0), -70)


def poses(sex):
    out = dict(T=lambda r, k: None, abajo=fp.arms_down if sex == "f" else pg.pose_arms_down, correr=pose_run,
               arriba=pg.pose_overhead, adelante=ab.pose_forward)
    if sex == "f":
        out.update(guardia=fb.pose_guard, sentada=fl.pose_sit)
    else:
        out.update(guardia=al.pose_fight, sentada=al.pose_sit)

    def nod(ax, g):
        def f(r, k):
            out["abajo"](r, k)
            pg.rotw(r, "Neck", ax, g * 0.4)
            pg.rotw(r, "Head", ax, g * 0.6)
        return f
    out.update(atras=nod((1, 0, 0), -25), cabizbajo=nod((1, 0, 0), 25), ladeada=nod((0, 1, 0), 20), girada=nod((0, 0, 1), 55))
    return out


def measure(body, rig, hat, sex, head):
    """Hat against the skin in every pose (hat vertices under it and the worst depth, skin triangles that cross it by part),
    with the face keys one by one, and the gap from the crown's foot to the skin."""
    P = poses(sex)
    names = {g.index: g.name for g in body.vertex_groups}
    dom = [names[max(v.groups, key=lambda x: x.weight).group] if v.groups else "?" for v in body.data.vertices]
    body.data.calc_loop_triangles()
    T = [tuple(t.vertices) for t in body.data.loop_triangles]
    dg = bpy.context.evaluated_depsgraph_get

    def skin():
        e = body.evaluated_get(dg())
        me = e.to_mesh()
        V = [tuple(e.matrix_world @ v.co) for v in me.vertices]
        e.to_mesh_clear()
        return V
    print("MEDIDAS sombrero contra la piel (triangulos de piel que cruzan el sombrero, por hueso)")
    for label, fn in P.items():
        pg.reset_pose(rig)
        fn(rig, 1.0)
        V = skin()
        hits = {a for a, _ in BVHTree.FromPolygons(V, T).overlap(hat_tree(hat))}
        by = {}
        for k in hits:
            b = dom[T[k][0]]
            by[b] = by.get(b, 0) + 1
        print("  %-10s %d %s" % (label, len(hits), dict(sorted(by.items(), key=lambda x: -x[1])) if by else ""))
    pg.reset_pose(rig)
    kb = body.data.shape_keys.key_blocks
    for key in [k for k in list(pv.KEYS_FACE) + ["Weight_Heavy", "Muscle_High", "Bust_Max"] if k in kb]:
        kb[key].value = 1.0
        bpy.context.view_layer.update()
        n = len(BVHTree.FromPolygons(skin(), T).overlap(hat_tree(hat)))
        print("  clave %-13s cruces %d" % (key, n))
        kb[key].value = 0.0
    bpy.context.view_layer.update()
    V = skin()
    tree = BVHTree.FromPolygons(V, T)
    W = [hat.matrix_world @ v.co for v in hat.data.vertices]
    h = head.to_hat(np.array(W))
    foot = [i for i in range(len(W)) if abs(h[i, 2]) < 0.012 and np.hypot(h[i, 0], h[i, 1]) < head.R(math.atan2(h[i, 0], -h[i, 1])) + 0.004]
    d = np.array([tree.find_nearest(W[i])[3] for i in foot])
    print("  pie de la copa a la piel: %.1f a %.1f mm (mediana %.1f, %d puntos)" % (d.min() * 1000, d.max() * 1000, np.median(d) * 1000, len(d)))


def styles(sex):
    import glob
    out = []
    for p in sorted(glob.glob(os.path.join(ap.OUT, "..", "Personajes", "pelo_*_%s.fbx" % sex))):
        out.append(os.path.basename(p)[5:-6])
    return out


MAIN = dict(f="media_melena_larga", m="despeinado")


# ------------------------------------------------------------------ shots

def dress(body, sex):
    body.hide_render = False
    if bpy.context.scene.world.node_tree.nodes.get("sombrero_luz") is None:
        pp.review_light()
        bpy.context.scene.view_settings.exposure += EXPOSURE
        n = bpy.context.scene.world.node_tree.nodes.new("ShaderNodeValue")
        n.name = "sombrero_luz"


def shooter(rig, sex, want, px=1000):
    os.makedirs(TILES, exist_ok=True)
    bpy.context.scene.render.resolution_percentage = round(px / 420 * 100)
    P = poses(sex)
    K = 1.70 if sex == "f" else 1.80

    def shot(name, pose="abajo", rz=0, pivot=0.95, ortho=0.46, el=0.0):
        if want and not any(name.startswith(w) for w in want):
            return
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        path = os.path.join(TILES, "%s_%s.png" % (sex, name))
        if not el:
            ap.tile(rig, rz, "", path, pivot * K, ortho * K)
        else:
            tilted(rig, rz, el, path, pivot * K, ortho * K)
    return shot


def tilted(rig, rz, el, path, pivot_z, ortho):
    """ap.tile with the camera raised el degrees (under: negative)."""
    sc = bpy.context.scene
    rig.rotation_mode = "XYZ"
    rig.rotation_euler = (0, 0, math.radians(rz))
    cam = sc.camera
    cam.data.ortho_scale = ortho
    g = math.radians(el)
    cam.location = Vector((0, -20 * math.cos(g), pivot_z + 20 * math.sin(g)))
    cam.rotation_euler = (math.radians(90) - g, 0, 0)
    sc.render.resolution_x = sc.render.resolution_y = 420
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    rig.rotation_euler = (0, 0, 0)


def shots(body, rig, hat, H, head, sex, want):
    dress(body, sex)
    shot = shooter(rig, sex, want)
    main = Wig(body, rig, MAIN[sex])
    main.wear(hat, H, head)
    for n, rz in (("frente", 0), ("34", -35), ("perfil", -90), ("espalda", 180), ("34b", 35), ("34atras", 145)):
        shot("cab_" + n, "abajo", rz, 0.97, 0.50)
    hat.hide_render = True
    main.loose()
    shot("z_cara_s", "abajo", 0, 0.93, 0.20), shot("cab_espalda_s", "abajo", 180, 0.97, 0.50)         # before: what is the hairstyle's own
    hat.hide_render = False
    main.wear(hat, H, head)
    shot("z_cara", "abajo", 0, 0.93, 0.20), shot("z_frente34", "abajo", -30, 0.945, 0.22), shot("z_nuca", "abajo", 165, 0.93, 0.28)
    shot("z_cadena", "abajo", 40, 0.985, 0.24), shot("z_cadena2", "abajo", -10, 0.985, 0.24, 8)
    shot("z_punta", "abajo", 120, 1.06, 0.26), shot("z_costura", "abajo", 180, 1.02, 0.26, 10)
    shot("z_forro", "abajo", -20, 0.95, 0.32, -28), shot("z_arriba", "abajo", -20, 0.98, 0.46, 45), shot("z_ala", "abajo", -75, 0.955, 0.26)
    for p in ("guardia", "sentada", "correr", "arriba", "atras", "cabizbajo", "ladeada", "girada"):
        shot("pose_" + p, p, -30, 0.80 if p != "sentada" else 0.72, 0.75)
    shot("pose2_arriba", "arriba", 0, 0.95, 0.7)
    main.remove()
    for st in SHOW[sex]:
        if want and not any(("pelo_" + st).startswith(w) or w.startswith("pelo_" + st) for w in want):
            continue
        w = Wig(body, rig, st)
        w.wear(hat, H, head)
        for n, rz in (("f", 0), ("q", -35), ("p", -90), ("e", 180)):
            shot("pelo_%s_%s" % (st, n), "abajo", rz, 0.94, 0.46)
        w.loose()
        hat.hide_render = True
        shot("pelo_%s_s" % st, "abajo", -35, 0.94, 0.46)
        shot("pelo_%s_t" % st, "abajo", -90, 0.94, 0.46)
        hat.hide_render = False
        w.remove()
    pg.reset_pose(rig)


def export(rig, hat, head, sex):
    """sombrero_mago_<sex>.fbx: the hat and, as its own mesh, the metal ornaments (Unity hides them on the plain rarities and
    tints everything: colours are the tint's, so the material names carry none)."""
    name = hat.name
    C, J = head.C, np.array(rig.data.bones["Head"].head_local)
    print("UNITY %s: centro de la banda sobre Head (x, atras, arriba) %s" % (name, np.round(C - J, 4).tolist()))
    for i, m in enumerate(list(hat.data.materials)):
        plain = "sombrero_metal" if i == METAL else "_".join(m.name.split("_")[:3])
        old = bpy.data.materials.get(plain)
        if old not in (None, m):
            old.name += "_gris"
        m.name = plain
    orn = hat.copy()
    orn.data = hat.data.copy()
    orn.name = orn.data.name = name.replace("sombrero_mago", "sombrero_adornos")
    bpy.context.scene.collection.objects.link(orn)
    import bmesh
    for ob, metal in ((hat, False), (orn, True)):
        nrm = [tuple(c.vector) for c in ob.data.corner_normals]
        keep = [p.index for p in ob.data.polygons if (p.material_index == METAL) == metal]
        nrm = [nrm[l] for i in keep for l in ob.data.polygons[i].loop_indices]
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bm.faces.ensure_lookup_table()
        gone = set(range(len(bm.faces))) - set(keep)
        bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context="FACES")
        bm.to_mesh(ob.data)
        bm.free()
        if metal:
            while len(ob.data.materials) > 1:
                ob.data.materials.pop(index=0)
            ob.data.polygons.foreach_set("material_index", [0] * len(ob.data.polygons))
        else:
            ob.data.materials.pop(index=METAL)
        ob.data.normals_split_custom_set(nrm)
        ob.data.update()
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o not in (hat, orn):
            bpy.data.objects.remove(o)
    import gotica_casco as gc
    fbx = os.path.join(ap.OUT, name + ".fbx")
    gc.export(rig, [hat, orn], fbx)
    ap.verify(fbx, [hat.name, orn.name])


def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    sex = "m" if "m" in args else "f"
    seed = int(args[args.index("seed") + 1]) if "seed" in args else 0
    want = [w for a in args if a.startswith("fotos=") for w in a[6:].split(",")]
    if sex == "m":
        am.tb.use_male()
    kit = next((a[9:] for a in args if a.startswith("conjunto=")), None)
    name = "sombrero_mago_" + sex + ("_v%d" % seed if seed else "")
    if kit:
        bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, kit + ".blend"))
        body, rig = bpy.data.objects["humano_" + sex], bpy.data.objects["humano_%s_rig" % sex]
        for o in bpy.data.objects:
            o.select_set(False)
        turn = bpy.data.objects.get("giro_pelo")          # the kit's own hair
        for o in ([turn] + list(turn.children_recursive)) if turn else []:
            bpy.data.objects.remove(o)
        hair = [o for o in bpy.data.objects if o.type == "MESH" and any(m and "HAIR" in m.name.upper() for m in o.data.materials) and o != bpy.data.objects["humano_" + sex]]
        print("pelo del conjunto sacado:", [o.name for o in hair], "| quedan", [o.name for o in bpy.data.objects if o.type == "MESH" and o not in hair])
        for o in hair:
            bpy.data.objects.remove(o)
    else:
        body, rig = pg.open_sex(sex)
    head = Head(body, rig)
    if "variantes" in args:
        dress(body, sex)
        shot = shooter(rig, sex, want)
        w = Wig(body, rig, MAIN[sex])
        for sd in [int(a) for a in args if a.isdigit()] or (4, 7, 14):
            ob, H = build("%s_v%d" % (name, sd), rig, head, variant(sd))
            w.wear(ob, H, head)
            for n, rz in (("f", 0), ("q", -35), ("p", -90), ("e", 150)):
                shot("var%d_%s" % (sd, n), "abajo", rz, 0.97, 0.52)
            bpy.data.objects.remove(ob)
        return
    hat, H = build(name, rig, head, variant(seed))
    if kit:
        P = poses(sex)
        for p in ("abajo", "guardia", "sentada", "correr", "adelante", "arriba", "atras", "cabizbajo", "ladeada", "girada"):
            pg.reset_pose(rig)
            P[p](rig, 1.0)
            bvh = hat_tree(hat)
            if p == "abajo":            # where a tall collar stands over the brim's underside (azimuth deg, mm)
                for o in [o for o in bpy.data.objects if o.type == "MESH" and o not in (hat, body) and not o.hide_render]:
                    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
                    Z = head.to_hat(np.array([e.matrix_world @ v.co for v in e.data.vertices]))
                    az, rr = np.arctan2(Z[:, 0], -Z[:, 1]), np.hypot(Z[:, 0], Z[:, 1])
                    up_ = (Z[:, 2] - H.under(az, rr)) * 1000
                    ok = (rr > H.R(az) - 0.01) & (rr < H.R(az) + H.width(az)) & (up_ > -15)
                    for g0 in range(-180, 180, 20):
                        m_ = ok & (np.degrees(az) >= g0) & (np.degrees(az) < g0 + 20)
                        if m_.any():
                            print("   %s azimut %4d: sobre el ala %.0f mm, de %.0f a %.0f mm de la copa" % (
                                o.name, g0, up_[m_].max(), (rr - H.R(az))[m_].min() * 1000, (rr - H.R(az))[m_].max() * 1000))
            print("ROPA %-10s" % p, {o.name: len(hat_tree(o).overlap(bvh)) for o in bpy.data.objects if o.type == "MESH" and o not in (hat, body) and not o.hide_render})
        pg.reset_pose(rig)
        dress(body, sex)
        shot = shooter(rig, sex, want)
        w = Wig(body, rig, MAIN[sex])
        w.wear(hat, H, head)
        for p, rz in (("abajo", 0), ("abajo", -35), ("abajo", 150), ("guardia", -25), ("correr", -55), ("sentada", -40)):
            shot("%s_%s%d" % (kit, p, rz), p, rz, 0.57, 1.22)
        return
    if "save" in args:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
    if "medir" in args:
        measure(body, rig, hat, sex, head)
        for st in styles(sex):
            w = Wig(body, rig, st)
            w.wear(hat, H, head)
            w.remove()
    if any(a.startswith("fotos") for a in args):
        shots(body, rig, hat, H, head, sex, want)
    if "export" in args:
        export(rig, hat, head, sex)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
