"""The plain clothes of the villagers, in cloth instead of paint on the skin (author 2026-12-28: «sigue el resto de ropas»):
linen shirt, doublet, trousers that go into the boots, boots and gloves, on the sheets of uniforme_arriba.py.

    ROPA_OUT=<folder> blender --background --factory-startup --python ropa_basica.py -- <piece> [hombre] [rapido]

Pieces: pantalon camisa jubon botas guantes; the trousers first, shirt and doublet are fitted over them. ROPA_OUT holds the
.blend files and maps (and uniforme_falda_f / pantalon_corto_f / uniforme_pantalon_m.blend, also worn under the tops).
Refs: doublets of the V&A (standing collar, rolls at the shoulder, waist seam and short skirts), peasant shirts laced at the V.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import adornos as ad  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_tela as at  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import ropa_tunica as rt  # noqa: E402
import tela_base as tb  # noqa: E402
import uniforme_arriba as ua  # noqa: E402
import uniforme_camisa as uc  # noqa: E402
import uniforme_zapatos as uz  # noqa: E402

ap.OUT = os.path.abspath(os.environ["ROPA_OUT"])
pp.MAPS = os.path.join(ap.OUT, "texturas")
MALE, ZK, XK, AX, SX, ss, unit = ua.MALE, ua.ZK, ua.XK, ua.AX, ua.SX, ua.ss, ua.unit
Z = (lambda f, m: m) if MALE else (lambda f, m: f)
TROUSERS = "pantalon_civil_" + SX
BASE = dict(at.DECOR_BORDE, emit=0.0)
WAIST = Z(1.078, 1.105)         # top of the trousers


def cloth(name, dye, col=0.80, sheen=0.12, **k):
    """A grey material the game dyes (dye: only for the sheets; None = its own colour)."""
    m = pp.pbr_mat(name, dict(BASE, col=(col,) * 3 if np.isscalar(col) else col, **k), sheen=sheen)
    return rt.dyed(m, dye) if dye else m


# ------------------------------------------------------------------ parts sewn on a layer

def on_body(layer, pts, n=40, c=None):
    """The line through (degrees from the front, height) points, on the layer."""
    u = np.linspace(0, 1, len(pts))
    th, z = (np.interp(np.linspace(0, 1, n), u, [p[i] for p in pts]) for i in (0, 1))
    c = AX if c is None else c
    P = []
    for a, h in zip(np.radians(th), z):
        way = Vector((math.sin(a), -math.cos(a), 0))
        o = Vector((*(c(h) if callable(c) else c), h))
        q = layer.bvh.ray_cast(o, way, 0.35)[0]
        if q is not None:
            P.append(q)
    P = np.array(P)
    for _ in range(3):
        P[1:-1] = 0.5 * P[1:-1] + 0.25 * (P[:-2] + P[2:])
    return P


SEAM = [(-3.6, -0.3), (-2.0, 1.4), (0, 0.1), (2.0, 1.4), (3.6, -0.3)]      # mm: a sewn seam with its two lips
PIPE = [(-2.0, -0.4), (-1.5, 1.6), (0, 2.4), (1.5, 1.6), (2.0, -0.4)]       # a cord


def trim(layer, path, prof, closed=False, step=0.012):
    """A strip along a line on the layer: prof = (mm across, mm out). (at, W, F, uv, normals)."""
    if closed:
        L = np.linalg.norm(np.roll(path, -1, 0) - path, axis=1).sum()
        path = ua.resample(path, max(16, round(L / step)), 3)[0]
    else:
        d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]
        u = np.linspace(0, d[-1], max(3, round(d[-1] / step) + 1))
        path = np.column_stack([np.interp(u, d, path[:, i]) for i in range(3)])
    n, m = len(path), len(prof)
    t = np.roll(path, -1, 0) - np.roll(path, 1, 0) if closed else np.gradient(path, axis=0)
    tri, b = layer.bind(path)
    N = unit((layer.N[tri] * b).sum(1))
    x = unit(np.cross(N, t))
    Q = np.array([p + x[i] * a * 1e-3 for i, p in enumerate(path) for a, _ in prof])
    Q = np.array([layer.bvh.find_nearest(Vector(q))[0] for q in Q])
    ride, W = layer.ride(Q, np.tile([h * 1e-3 for _, h in prof], n))
    F = ua.grid_faces(n + (1 if closed else 0), m, False) % (n * m)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.vstack([path, path[:1]]), axis=0), axis=1))]
    row, col = np.divmod(ua.grid_faces(n + (1 if closed else 0), m, False), m)
    uv = np.stack([d[row], np.array([a * 1e-3 for a, _ in prof])[col]], -1)
    return (lambda key: ride(key)[0]), W, F, uv, np.repeat(N, m, 0)[F].mean(1)


def sew(g, layer, path, prof, mat, **k):
    at_, W, F, uv, N = trim(layer, path, prof, **k)
    g.add(at_, W, F, mat, uv, N)


def place(g, layer, V, F, c, mat, up=(0, 0, 1.0), lift=0.0):
    """A small stiff part (x across, y out, z up) on the layer at c, moving with that spot."""
    tri, b = layer.bind(np.asarray(c)[None])
    p, N = (layer.P[tri] * b).sum(1)[0], unit((layer.N[tri] * b).sum(1))[0]
    s = unit(np.cross(up, N))
    e = np.cross(N, s)
    Q = p + V[:, :1] * s + (V[:, 1:2] + lift) * N + V[:, 2:] * e
    mv, W = ua.follow(layer, np.repeat(p[None], len(V), 0))
    P0 = mv("Basis")
    F = np.asarray(F)
    # out: away from a point sunk under the part
    nrm = np.cross(Q[F[:, 1]] - Q[F[:, 0]], Q[F[:, 2]] - Q[F[:, 0]])
    if (nrm * (Q[F].mean(1) - (p - N * 0.02))).sum() < 0:
        F = F[:, ::-1]
    g.add(lambda key: Q + mv(key) - P0, W, F, mat, V[:, [0, 2]][F])


def knob(r=0.0062, h=0.0045, n=9):
    """A domed button."""
    t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    V = np.vstack([np.column_stack([np.cos(t) * r * a, np.full(n, h * b), np.sin(t) * r * a]) for a, b in ((0.7, -0.1), (1, 0.3), (0.85, 0.75), (0.45, 1.0), (0.02, 1.05))])
    return V, ua.grid_faces(5, n, True)


def cord(g, whole, path, r, mat):
    """A round lace through free points, moving with the cloth that would be under it."""
    n = len(path)
    t = unit(np.gradient(path, axis=0))
    s = unit(np.cross(t, [0, -1.0, 0]))
    e = np.cross(s, t)
    a = np.linspace(0, 2 * np.pi, 5, endpoint=False)
    V = np.vstack([path + (s * math.cos(x) + e * math.sin(x)) * r for x in a])
    F = np.array([(i * n + j, i * n + j + 1, (i + 1) % 5 * n + j + 1, (i + 1) % 5 * n + j) for i in range(5) for j in range(n - 1)])
    c = np.tile(path, (5, 1))
    nrm = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 3]] - V[F[:, 0]])
    if (nrm * (V[F].mean(1) - c[F].mean(1))).sum() < 0:
        F = F[:, ::-1]
    mv, W = ua.follow(whole, c)
    P0 = mv("Basis")
    g.add(lambda key: V + mv(key) - P0, W, F, mat, np.stack([F // n * r, F % n * 0.01], -1))


# ------------------------------------------------------------------ shirt and doublet

SHIRT = "camisa" in sys.argv
ua.BOTTOM = TROUSERS
UNDER = ["uniforme_pantalon_m"] if MALE else ["pantalon_corto_f", "uniforme_falda_f"]


def top_numbers():
    ua.VOXEL = (0.0105 if SHIRT else 0.0108) * XK
    ua.HEM = dict(z=Z(0.943, 1.000) if SHIRT else Z(0.965, 1.020), over=0.0105 if SHIRT else 0.0080)
    ua.EASE, ua.LOOSE, ua.CENIDO = (0.0060, 0.010, Z(0.42, 0.15)) if SHIRT else (0.0055, 0.002, Z(0.75, 0.3))
    ua.CROP = (ua.HEM["z"] - 0.02, 1.445 * ZK, 0.80)
    ua.BUST_LOW = Z(1.03, 1.05) if SHIRT else Z(1.05, 1.08)
    ua.VEE = dict(tip=Z(1.300, 1.375), top=Z(1.395, 1.490), half=Z(0.056, 0.062), back=0.010)
    ua.NECK = dict(ua.NECK, z=ua.NECK["z"] + (-0.004 if SHIRT else 0.002))


class Top(ua.Shell):
    def __init__(self, *a):
        super().__init__(*a)
        # by the wrist the skin's own weights: smoothed ones left the glove 8 mm out of the cuff with the arm down
        raw = self.g.smooth((self.skin.W[self.tri] * self.bary[:, :, None]).sum(1), 1)
        w = ss(0.55, 0.75, self.s / (ua.SLEEVE["hem"] * self.L))[:, None]
        self.W = self.W * (1 - w) + raw * w

    def over_bottom(self, G):
        """Sleeves and waist, then out over everything it can be worn with; the trousers last (it takes their keys)."""
        far = self.s > 0.1      # the arm's weight ends at the hand: the wrist is sleeve too
        self.on_arm, self.armw = np.where(far, 1.0, self.on_arm), np.where(far, 1.0, self.armw)
        end = ua.SLEEVE["hem"] * self.L - self.s
        z = G[:, 2]
        body = 1 - ss(0.1, 0.4, self.armw)
        if SHIRT:
            full = 0.023 * ss(0.03, 0.20, self.s) * ss(rt.CUFF - 0.006, rt.CUFF + 0.055, end) + 0.008 * np.exp(-((end - rt.CUFF - 0.024) / 0.018) ** 2)
            sag = 0.7 + 0.6 * np.clip(-self.rad[:, 2], -1, 1)
        else:       # raised at the shoulder, close along the arm
            full = 0.007 * np.exp(-((self.s - 0.030) / 0.034) ** 2) * (0.4 + np.clip(self.rad[:, 2], 0, 1)) + 0.0045 * ss(0.05, 0.12, self.s) * ss(0.0, 0.10, end)
            sag = 1.0
        G = G + self.rad * (full * sag * self.on_arm)[:, None]
        r = np.linalg.norm(G[:, :2] - AX, axis=1)
        if not SHIRT:       # the short skirt under the waist seam stands off
            new = r + body * (0.010 * ss(0, 0.075, SEAM_Z - z) + 0.002 * ss(0.0, 0.006, SEAM_Z - z))
        else:
            n1 = np.sin(3 * self.t + 0.5) * np.sin(2 * self.t + 1.0) + 0.6 * np.sin(7 * self.t + 2.0)
            new = r + body * (0.004 + 0.0045 * n1) * ss(0, 0.12, WAIST + 0.03 - z)
        G = G.copy()
        G[:, :2] = AX + (G[:, :2] - AX) * (new / r)[:, None]
        G = self.g.smooth(G, 2)
        for b in [*UNDER, TROUSERS]:
            ua.BOTTOM = b
            G = ua.Shell.over_bottom(self, G)
        # room for the glove's cuff
        G = self.clear(G, self.skin.P, 0.0095 * (1 - ss(0.05, 0.09, end)) * self.on_arm)
        return self.round_cuff(G, end) if MALE else G

    def round_cuff(self, G, end):
        """His wrist bone stood out of the cuff: the sleeve's end no nearer to the arm's axis than the skin around it."""
        E, H = self.skin.joint("LeftLowerArm"), self.skin.joint("LeftHand")
        ax = unit(H - E)        # the forearm's own axis: the upper arm's leaves the wrist to one side

        def polar(X):
            sd = np.column_stack([np.where(X[:, 0] > 0, 1.0, -1.0), np.ones((len(X), 2))])
            M = X * sd - E
            s = M @ ax
            q = M - s[:, None] * ax
            return s, np.linalg.norm(q, axis=1), np.arctan2(q[:, 2], q[:, 1]), unit(q) * sd
        hem = np.linalg.norm(H - E) - 0.008
        tri = self.skin.P[self.skin.T]        # its faces, not its points: there are hardly any along the wrist
        tri = tri[np.abs(np.abs(tri[:, :, 0]).mean(1) - H[0] + 0.03) < 0.12]
        S, R, B, _ = polar(np.vstack([(tri * np.array([[i], [j], [10 - i - j]]) / 10).sum(1) for i in range(11) for j in range(11 - i)]))
        k = (S > hem - 0.11) & (S < hem + 0.03) & (R < 0.08)
        S, R, B = S[k], R[k], B[k]
        w = (1 - ss(0.05, 0.10, end)) * (self.on_arm > 0.5)
        for _ in range(6):      # its points bunched up and left a 60 degree chord over the bone: evened, then out again
            G = self.g.smooth(G, 4, w)
            s, rr, a, dirs = polar(G)
            floor = rr.copy()
            for i in np.where(w > 0)[0]:
                near_ = (np.abs(S - s[i]) < 0.008) & (np.cos(B - a[i]) > 0.95)
                if near_.any():
                    floor[i] = max(rr[i], R[near_].max() + 0.0070)
            G = G + dirs * ((floor - rr) * w)[:, None]
        return G


SEAM_Z = Z(1.062, 1.090)


def names_of(body, chest):
    """The creator keys a piece carries; the bust's only on what it moves."""
    skip = {"Bust_Big", "Bust_Lift"} | (set() if chest else set(tb.CHAIN) | set(tb.pv.NIPPLE_KEYS.values()))
    names = [k.name for k in body.data.shape_keys.key_blocks[1:] if k.name not in skip]
    if "camisa" not in sys.argv:
        names = [n for n in names if not n.startswith("Pezon")]
    if ua.FAST:
        names = [n for n in names if n in ("Bust_Small", "Bust_15", "Bust_35", "Bust_55", "Bust_75", "Bust_Max", "Weight_Heavy")]
    return names


def save(g, name, rig, body, mats, chest=False):
    ob = g.build(name, rig, names_of(body, chest), mats)
    if not SHIRT:
        del ob["pezon"]
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))


def near(layer):
    return lambda C: np.array([layer.N[layer.T[layer.bvh.find_nearest(Vector(c))[2]][0]] for c in C])


def top(body, rig, skin):
    top_numbers()
    A, E, H = skin.joint("LeftUpperArm"), skin.joint("LeftLowerArm"), skin.joint("LeftHand")
    ua.SLEEVE = dict(hem=(H - A) @ unit(E - A) / np.linalg.norm(E - A) - 0.035, ease=(0.0025, 0.0085), cuff=rt.CUFF)
    ua.CROP = (*ua.CROP[:2], abs(H[0]) + 0.03)
    sh = Top(body, rig, skin)
    print("lamina: %d vertices" % len(sh.G))
    fv, fa = ua.folds(sh)
    arm = ss(0.1, 0.4, sh.armw)
    end = ua.SLEEVE["hem"] * sh.L - sh.s
    if SHIRT:
        fold = 1.35 * np.maximum(np.maximum(fv, fa * 1.2), rt.gathers(sh) * arm)
    else:
        fold = np.maximum(fv * 0.45 * ss(SEAM_Z + 0.01, SEAM_Z + 0.04, sh.G[:, 2]), np.maximum(fa * 0.6, 0.8 * rt.gathers(sh) * arm * ss(0.05, 0.12, end)))
    fold = sh.g.smooth(fold, 1)
    neck = ua.fields(sh.G)[1] if SHIRT else ua.neck_field(sh.G) + 0.008
    phi = np.minimum(np.minimum(neck, sh.G[:, 2] - ua.HEM["z"]), end)
    cv = ua.Cut(sh.T, phi, whole=True)
    h = cv(fold)
    at_ = lambda key: (lambda PN: (cv(PN[0]) + unit(cv(PN[1])) * h[:, None], unit(cv(PN[1]))))(sh.at(key))  # noqa: E731
    lay = ua.Layer(cv.T, at_, cv(sh.W))
    whole = ua.Layer(sh.T, sh.at, sh.W)
    g = ua.Garment(skin)
    P = lay.P
    g.add(lambda key: at_(key)[0], lay.W, lay.T, 0, ua.flat_uv(P, lay.T, P[:, 1] - 0.036), None)
    C = skin.P[skin.T].mean(1)      # the armpit's own skin in the cloth, as the uniform's
    pit = np.linalg.norm((C * np.column_stack([np.sign(C[:, 0]), np.ones((len(C), 2))]) - ua.PIT) * [1, 0.55, 0.9], axis=1) < 0.078 * XK
    used = np.unique(skin.T[pit])
    PF = np.searchsorted(used, skin.T[pit])
    g.add(lambda key: skin.at(key)[used] + tb.vnormals(skin.at(key), skin.T)[used] * 0.0036, skin.W[used], PF, 0, skin.P[used][:, [1, 2]][PF], None)
    edge = {}
    for lp in ua.edge_loops(lay.T):
        c = P[lp].mean(0)
        kind = "puno" if abs(c[0]) > 0.2 else "ruedo" if c[2] < 1.2 * ZK else "cuello"
        if len(lp) < 12 or kind == "cuello" and "cuello" in edge:
            print("borde suelto: %d puntos" % len(lp))
            continue
        if kind == "cuello":
            edge[kind] = lp
            if not SHIRT:
                continue
        wd, th = dict(puno=(rt.CUFF if SHIRT else 0.030, 0.0022), ruedo=(0.018 if SHIRT else 0.012, 0.0016), cuello=(0.013, 0.0020))[kind]
        g.strip(ua.band(lay, lp, wd, th, turn=0.010, step=0.0095, rounds=8 if kind != "cuello" else 2), 0, near(lay))
    # the seam where the sleeve is set in
    hole = ua.Cut(lay.T, cv(sh.s - 0.026 - 0.3 * (1 - ss(0.02, 0.15, sh.armw))))
    for lp in ua.edge_loops(hole.T):
        q = hole(P)[lp]
        if len(lp) > 14 and 0.08 < abs(q[:, 0].mean()) < 0.24:
            sew(g, lay, q, SEAM if SHIRT else [(-5, -0.4), (-4, 2.6), (0, 4.6), (4, 2.6), (5, -0.4)], 0, closed=True)
    side_seams = [on_body(lay, [(s * 92, 1.26 * ZK), (s * 92, ua.HEM["z"] + 0.02)]) for s in (1, -1)]
    for q in side_seams:
        sew(g, lay, q, SEAM, 0, step=0.02)
    (shirt if SHIRT else doublet)(g, lay, whole, skin, edge["cuello"])
    if SHIRT:
        mats = [cloth("ropa_camisa_lino", (0.80, 0.74, 0.62), 0.86, src="rough_linen", rep=5.0, nor=1.3, mix=0.5, grain=2.0, rough=(0.70, 0.95)),
                ad.leather_mat()]
        save(g, "camisa_lino_" + SX, rig, body, mats, True)
    else:
        mats = [cloth("ropa_jubon", (0.20, 0.30, 0.55), 0.78, src="caban", rep=4.0, nor=1.2, mix=0.5, grain=2.0, rough=(0.70, 0.95)),
                cloth("ropa_jubon_ribete", None, (0.23, 0.14, 0.08), src="brown_leather", rep=6.0, nor=1.0, mix=0.4, grain=1.8, rough=(0.35, 0.60))]
        save(g, "jubon_civil_" + SX, rig, body, mats, True)


def shirt(g, lay, whole, skin, loop):
    """The lace crossing the V and its tied ends."""
    E = lay.P[loop]
    zt = ua.VEE["tip"]
    side = {s: E[(E[:, 0] * s > 0.002) & (E[:, 1] < 0.0) & (E[:, 2] < zt + 0.085)] for s in (1, -1)}

    def hole(s, z):
        q = side[s][np.abs(side[s][:, 2] - z).argmin()]
        return q + np.array([s * 0.007, -0.0030, 0])
    zs = [zt + 0.012, zt + 0.032, zt + 0.052, zt + 0.070]
    bvh = whole.bvh

    def lace(a, b, k):
        u = np.linspace(0, 1, 7)[:, None]
        Q = a * (1 - u) + b * u
        for q in Q:
            y = ua.front_on([bvh], q[0], q[2])
            if y is not None:
                q[1] = min(q[1], y - 0.0030)
        Q[:, 1] -= 0.0012 * k * np.sin(np.pi * u[:, 0])
        cord(g, whole, Q, 0.0015, 1)
    for i in range(3):
        lace(hole(-1, zs[i]), hole(1, zs[i + 1]), 0)
        lace(hole(1, zs[i]), hole(-1, zs[i + 1]), 2)
    for s in (1, -1):
        for z in zs:
            V, F = knob(0.0030, 0.0016, 7)
            place(g, lay, V, F, hole(s, z), 1, lift=0.0018)
    # a small bow on top, its ends falling on the cloth
    top_ = 0.5 * (hole(1, zs[3]) + hole(-1, zs[3]))
    for s in (1, -1):
        a = np.linspace(0, 1, 11)
        loop_ = top_ + np.column_stack([s * 0.026 * np.sin(np.pi * a), np.full(11, -0.004) - 0.004 * np.sin(np.pi * a), 0.010 * np.sin(2 * np.pi * a) - 0.012 * np.sin(np.pi * a)])
        tail = top_ + np.column_stack([s * (0.004 + 0.022 * a), np.zeros(11), -0.075 * a])
        for Q in (loop_, tail):
            for q in Q:
                y = ua.front_on([bvh], q[0], q[2])
                if y is not None:
                    q[1] = min(q[1], y - 0.0050)
            cord(g, whole, Q, 0.0016, 1)


def doublet(g, lay, whole, skin, loop):
    """Standing collar, front closure with its row of buttons, shaped seams, waist seam and piping."""
    P = lay.P
    n = 46
    A, Hd = skin.joint("Neck"), skin.joint("Head")
    axis = unit(Hd - A)
    th = np.linspace(0, 2 * np.pi, n, endpoint=False)
    E = P[loop]
    c0 = np.array([0, A[1] - 0.004, 0])
    a = np.arctan2(E[:, 0], -(E[:, 1] - c0[1])) % (2 * np.pi)
    o = np.argsort(a)
    B = np.column_stack([np.interp(th, a[o], E[o, i], period=2 * np.pi) for i in range(3)])
    B = uz.closed_smooth(B, 4)
    sk = BVHTree.FromPolygons(skin.P.tolist(), skin.T.tolist())
    front = np.exp(-((((th + np.pi) % (2 * np.pi)) - np.pi) / 0.16) ** 2)
    high = 0.034 * ZK * (1 - 0.32 * front)
    way = np.column_stack([np.sin(th), -np.cos(th), np.zeros(n)])
    B = B - axis * 0.008
    foot = B + way * 0.010 - axis * 0.020
    foot = np.array([np.array(q) + np.array(nr) * 0.0022 for q, nr in ((h[0], h[1]) for h in (whole.bvh.find_nearest(Vector(x)) for x in foot))])
    rows = [foot, B + way * 0.0045 - axis * 0.001]
    for u in (0.35, 0.7, 1.0):
        q = B + axis * (high * u)[:, None]
        r = np.zeros(n)
        for i in range(n):
            ctr = np.array(A) + axis * ((q[i] - A) @ axis)
            hit = sk.ray_cast(Vector(ctr + way[i] * 0.15), Vector(-way[i]), 0.15)[0]
            r[i] = np.linalg.norm(np.array(hit) - ctr) if hit is not None else 0.06
            q[i] = ctr
        r = uz.closed_smooth(np.minimum(r, 0.092 * ZK)[:, None], 6)[:, 0] + 0.0075
        full = q + way * r[:, None]
        v = ss(0, 0.8, u)
        rows.append(rows[1] * (1 - v) + (full) * v + axis * 0 if u < 0.6 else full)
    t = rows[-1]
    rows += [t - way * 0.0022 + axis * 0.0012, t - way * 0.0036 - axis * 0.002, rows[3] - way * 0.0036]
    V = np.vstack([uz.closed_smooth(q, 2) for q in rows])
    F = ua.grid_faces(len(rows), n, True)
    gr = ua.Graph(len(V), F)
    for _ in range(4):      # nowhere in the throat
        tri, b, d_ = tb.bary_bind(V, skin.P, skin.T)
        need = np.where(d_ > -0.04, np.maximum(0, 0.0055 - d_), 0)
        for _ in range(6):
            need = np.maximum(need, 0.9 * gr.mean(need)[:, 0])
        V = V + unit((tb.vnormals(skin.P, skin.T)[tri] * b[:, :, None]).sum(1)) * need[:, None]
    tri, b, _ = tb.bary_bind(V, skin.P, skin.T)
    W = gr.smooth((skin.W[tri] * b[:, :, None]).sum(1), 6)
    mv, W1 = ua.follow(lay, V)
    P0 = mv("Basis")
    k = np.repeat(np.array([0, 0.1, 0.5, 1, 1, 1, 1, 1.0]), n)[:, None]
    base = (skin.P[tri] * b[:, :, None]).sum(1)
    at_ = lambda key: V + (1 - k) * (mv(key) - P0) + k * gr.smooth((skin.at(key)[tri] * b[:, :, None]).sum(1) - base, 1)  # noqa: E731
    cols = np.arange(n + 1) / n * 0.40
    row, col = np.divmod(F, n)
    U = np.stack([cols[np.where((col == 0) & (np.roll(col, 1, 1) + np.roll(col, -1, 1) + np.roll(col, 2, 1) >= n - 1), n, col)], row * 0.010], -1)
    f = F[:n]
    nrm = np.cross(V[f[:, 1]] - V[f[:, 0]], V[f[:, 2]] - V[f[:, 0]])
    if (nrm * way).sum() < 0:
        F, U = F[:, ::-1], U[:, ::-1]
    g.add(at_, k * W + (1 - k) * W1, F, 0, U)
    collar = ua.Layer(ua.tri_of(F), lambda key: (at_(key), tb.vnormals(at_(key), ua.tri_of(F))), k * W + (1 - k) * W1)
    sew(g, whole, uz.closed_smooth(foot, 2), [(-2.6, 0.5), (-1.7, 3.8), (0, 4.6), (1.7, 3.8), (2.6, 0.5)], 0, closed=True)      # over the join
    sew(g, collar, V[4 * n:5 * n], PIPE, 1, closed=True)
    # closure
    z0, z1 = ua.HEM["z"] + 0.004, B[0, 2] - 0.004
    line = on_body(whole, [(0, z1), (0, z0)], 60)
    wide = 14
    sew(g, lay, line, [(-wide, -0.5), (-wide + 1, 1.5), (-wide + 3, 1.9), (-wide + 4, 1.1), (-wide + 5, 1.9), (wide - 5, 1.9), (wide - 4, 1.1), (wide - 3, 1.9), (wide - 1, 1.5), (wide, -0.5)], 0)
    for z in np.linspace(z1 - 0.012, SEAM_Z - 0.020, 9):
        q = line[np.abs(line[:, 2] - z).argmin()].copy()
        V1, F1 = knob()
        place(g, lay, V1, F1, q, 1, lift=0.0017)
    # shaped seams: from the armhole over the bust to the hem, and two behind
    for s in (1, -1):
        sew(g, lay, on_body(lay, [(s * 58, 1.315 * ZK), (s * 40, 1.24 * ZK), (s * 32, 1.14 * ZK), (s * 30, SEAM_Z), (s * 36, z0 + 0.01)]), SEAM, 0, step=0.013)
        sew(g, lay, on_body(lay, [(s * 128, 1.30 * ZK), (s * 146, 1.20 * ZK), (s * 156, SEAM_Z), (s * 150, z0 + 0.01)]), SEAM, 0, step=0.018)
    ring = np.vstack([on_body(lay, [(a, SEAM_Z), (a + 0.1, SEAM_Z)], 4)[:1] for a in np.arange(-180, 180, 6)])
    sew(g, lay, ring, PIPE, 1, closed=True)
    hem = np.vstack([on_body(lay, [(a, ua.HEM["z"] + 0.012), (a + 0.1, ua.HEM["z"] + 0.012)], 4)[:1] for a in np.arange(-180, 180, 6)])
    sew(g, lay, hem, PIPE, 1, closed=True)


# ------------------------------------------------------------------ trousers

ANKLE = Z(0.092, 0.100)


class Legs(ua.Shell):
    """Hips and legs of the body, eased out: G, N, W, at(key)."""

    def __init__(self, body, rig, skin):
        self.skin, self.body = skin, body
        ua.CROP, ua.VOXEL = (ANKLE - 0.02, WAIST + 0.03, 0.30), Z(0.0142, 0.0150)
        V, F = ua.trunk(skin)
        g = self.g = ua.Graph(len(V), F)
        V = g.smooth(V, 5)
        self.F, self.T = F, ua.tri_of(F)
        self.tri, self.bary, _ = tb.bary_bind(V, skin.P, skin.T)
        self.W = g.smooth((skin.W[self.tri] * self.bary[:, :, None]).sum(1), 6)
        H, K, A = (skin.joint("Left" + n) for n in ("UpperLeg", "LowerLeg", "Foot"))
        self.J = (H, K, A)
        z = V[:, 2]
        sd = np.where(V[:, 0] > 0, 1.0, -1.0)
        c = self.axis(z, sd)
        self.phi = np.arctan2((V[:, 0] - c[:, 0]) * sd, -(V[:, 1] - c[:, 1]))     # 0 in front, + outside
        self.r = np.maximum(np.linalg.norm(V[:, :2] - c, axis=1), 1e-3)
        inner = np.clip(-np.sin(self.phi), 0, 1) * (1 - ss(0.86 * H[2], 0.97 * H[2], z))
        ease = np.interp(z, (ANKLE, 0.20, 0.32, K[2], 0.66, H[2], WAIST), (0.0040, 0.0050, 0.0140, 0.0200, 0.0190, 0.0085, 0.0035))
        ease = np.where(z < 0.30, np.minimum(ease, 0.0055), ease)        # inside the boots
        ease = g.smooth(ease, 4)
        N = tb.vnormals(V, self.T)
        G = V + N * (ease * (1 - 0.60 * inner))[:, None]
        low = z < 0.90 * H[2]
        G[low, 0] = sd[low] * np.maximum(sd[low] * G[low, 0], 0.0015)
        self.G = self.clear(g.smooth(G, 3), skin.P, 0.0032)
        self.N = unit(g.smooth(tb.vnormals(self.G, self.T), 2))
        self.cache = {}

    def axis(self, z, sd):
        H, K, A = self.J
        return np.column_stack([sd * np.interp(z, (A[2], K[2], H[2]), (A[0], K[0], H[0])), np.interp(z, (A[2], K[2], H[2]), (A[1], K[1], H[1]))])

    def at(self, key):
        if key not in self.cache:
            PB = self.skin.at(key)
            d = ((PB - self.skin.P)[self.tri] * self.bary[:, :, None]).sum(1)
            self.cache[key] = (self.G, self.N) if np.abs(d).max() < 1e-5 else (self.clear(self.G + self.g.smooth(d, 6), PB, 0.0030), self.N)
        return self.cache[key]


def leg_folds(L):
    """Creases out of the crotch, round the knee and gathered over the boot (m)."""
    H, K, A = L.J
    z, h = L.G[:, 2], np.zeros(len(L.G))
    wrap = lambda a: (a + np.pi) % (2 * np.pi) - np.pi  # noqa: E731
    rng = np.random.default_rng(4)

    def fold(a0, a1, z0, z1, amp, w):
        nonlocal h
        k = wrap(L.phi - a0) / (a1 - a0)
        t = np.clip(k, 0, 1)
        dz = z - (z0 + (z1 - z0) * t)
        off = np.abs(k - t) * abs(a1 - a0) * L.r
        h = np.maximum(h, amp * np.sin(np.pi * (0.12 + 0.76 * t)) * np.exp(-(dz / np.where(dz < 0, w * 0.7, w * 1.4)) ** 2 - (off / 0.014) ** 2))
    cr = 0.965 * H[2]
    for i in range(4):
        fold(-1.3, 0.75 - 0.15 * i, cr - 0.015 - 0.034 * i, cr + 0.050 - 0.050 * i, 0.0080 - 0.0010 * i, 0.012)
        fold(-1.9, -3.1 + 0.1 * i, cr - 0.030 - 0.030 * i, cr - 0.005 - 0.046 * i, 0.0065 - 0.0008 * i, 0.012)
    for i, dz in enumerate((0.075, 0.040, 0.004, -0.034, -0.072)):
        j = rng.uniform(-0.006, 0.006, 2)
        fold(1.9, 4.3, K[2] + dz + j[0], K[2] + dz - 0.022 + j[0], 0.0085 - 0.0009 * abs(i - 2), 0.012)
        fold(-1.0 + 0.3 * i, 1.7, K[2] + dz - 0.012 + j[1], K[2] + dz + 0.018 + j[1], 0.0052, 0.011)
    for i, zz in enumerate((0.375, 0.345, 0.312)):     # slack over the boot's edge
        fold(-1.6 + 0.9 * i, 1.0 + 0.9 * i, zz, zz - 0.016, 0.0065, 0.010)
        fold(1.8 + 0.4 * i, 4.0 + 0.4 * i, zz - 0.008, zz - 0.020, 0.0055, 0.010)
    h *= ss(0.27, 0.31, z) * (1 - ss(WAIST - 0.10, WAIST - 0.05, z))
    return L.g.smooth(1.5 * h, 1)


def trousers(body, rig, skin):
    L = Legs(body, rig, skin)
    h0 = leg_folds(L)
    phi = np.minimum(WAIST - L.G[:, 2], L.G[:, 2] - ANKLE)
    cv = ua.Cut(L.T, phi, whole=True)
    h = cv(h0)
    at_ = lambda key: (lambda PN: (cv(PN[0]) + unit(cv(PN[1])) * h[:, None], unit(cv(PN[1]))))(L.at(key))  # noqa: E731
    lay = ua.Layer(cv.T, at_, cv(L.W))
    print("pantalon: %d caras" % len(lay.T))
    g = ua.Garment(skin)
    P = lay.P
    ph = cv(L.phi)
    g.add(lambda key: at_(key)[0], lay.W, lay.T, 0, ua.flat_uv(P, lay.T, P[:, 1] - L.axis(P[:, 2], 1.0)[:, 1]), None)
    for lp in ua.edge_loops(lay.T):
        up = P[lp][:, 2].mean() > 0.8
        if len(lp) > 10:
            g.strip(ua.band(lay, lp, 0.036 if up else 0.020, 0.0020 if up else 0.0012, turn=0.010, step=0.010, rounds=8), 0, near(lay))
    zt = WAIST - 0.040
    for s in (1, -1):
        c = lambda z, s=s: L.axis(np.array([z]), np.array([s]))[0]  # noqa: E731
        H = L.J[0][2]
        lines = [([(s * 94, z) for z in np.linspace(H - 0.02, 0.24, 6)], c)]
        for pts, ctr in lines:
            sew(g, lay, on_body(lay, pts, 40, ctr), SEAM, 0, step=0.030)
        sew(g, lay, on_body(lay, [(s * 92, zt), (s * 90, H - 0.03)], 14), SEAM, 0, step=0.025)
        sew(g, lay, on_body(lay, [(s * 48, zt - 0.002), (s * 62, zt - 0.045), (s * 76, zt - 0.080)], 20), SEAM, 0)      # pocket
        for a in (38, 100, 150):       # belt loops
            sew(g, lay, on_body(lay, [(s * a, WAIST - 0.001), (s * a, zt - 0.004)], 8), [(-4.5, -0.3), (-3.6, 3.6), (3.6, 3.6), (4.5, -0.3)], 0)
    # the fly, its stitched curve and the waistband's button
    zc = 0.925 * L.J[0][2] + 0.04
    sew(g, lay, on_body(lay, [(0, zt), (0, zt - 0.05), (0, zc)], 24), SEAM, 0)
    sew(g, lay, on_body(lay, [(12, zt), (12, zt - 0.06), (9, zt - 0.088), (1, zt - 0.100)], 24), SEAM, 0, step=0.010)
    V, F = knob(0.0070, 0.0035)
    place(g, lay, V, F, on_body(lay, [(4, WAIST - 0.018), (4.1, WAIST - 0.018)], 4)[0], 1, lift=0.0020)
    mats = [cloth("ropa_pantalon_civil", (0.32, 0.23, 0.15), 0.74, src="denim_fabric_06", rep=4.0, nor=1.1, mix=0.4, grain=1.8, rough=(0.72, 0.95)), pp.soft_mat("acero")]
    save(g, TROUSERS, rig, body, mats, False)


# ------------------------------------------------------------------ boots

BOOT_TOP = Z(0.300, 0.325)


def boot(skin, side, g):
    N = uz.N
    sg = 1.0 if side == "Left" else -1.0
    flip = np.array([sg, 1, 1])
    zk = Z(1.0, 1.10)
    ids = [i for i, n in enumerate(skin.names) if n in (side + "Foot", side + "Toes")]
    Q = skin.P[skin.W[:, ids].sum(1) > 0.5]
    Q = Q[Q[:, 2] < 0.05 * zk] * flip
    foot = skin.part({side + "Foot", side + "Toes", side + "LowerLeg"})
    O = uz.plan(Q)
    y0, y1 = O[:, 1].min(), O[:, 1].max()
    LN = y1 - y0
    leg = BVHTree.FromPolygons((skin.P * flip).tolist(), foot.tolist())
    K, A = skin.joint("LeftLowerLeg"), skin.joint("LeftFoot")
    off = O - [O[:, 0].mean(), 0]
    a = np.unwrap(np.arctan2(off[:, 0] / 0.040, -(O[:, 1] - (y0 + 0.62 * LN)) / (0.5 * LN)))
    fr = 0.5 + 0.5 * np.cos(a)
    even = a[0] + np.sign(a[N // 4] - a[0]) * 2 * np.pi * np.arange(N) / N      # up the leg the columns are even: behind, the heel's lie far apart
    heelw = ss(y0 + 0.56 * LN, y0 + 0.74 * LN, O[:, 1])
    zs = (uz.SOLE["h"] + (uz.SOLE["heel"] - uz.SOLE["h"]) * heelw) * zk
    turn = lambda v: a * (1 - v) + even * v  # noqa: E731

    def ring(z, room, v=1.0):
        """The leg's outline at the heights z (one per column), room out of it."""
        way = np.column_stack([np.sin(turn(v)), -np.cos(turn(v))])
        t = np.clip((z - A[2]) / (K[2] - A[2]), 0, 1)
        c = np.array(A)[None, :2] * (1 - t)[:, None] + np.array(K)[None, :2] * t[:, None]
        c = c + np.column_stack([0 * z, -0.014 * (1 - ss(0.07 * zk, 0.12 * zk, z))])
        r = np.zeros(N)
        for i in range(N):
            hit = leg.ray_cast(Vector((*(c[i] + way[i] * 0.16), z[i])), Vector((*-way[i], 0)), 0.16)[0]
            r[i] = np.linalg.norm(np.array(hit)[:2] - c[i]) if hit is not None else 0.045
        r = uz.closed_smooth(np.maximum(r, uz.closed_smooth(r, 3)), 4)
        return np.column_stack([c + way * (r + room)[:, None], z])
    zc = np.interp(fr, (0, 0.5, 1.0), (0.082, 0.092, 0.112)) * zk
    C = ring(zc, 0.0095, 0.45)
    toe = ss(0.45, 0.95, fr)     # in front: a toe box, then the instep's straight slope
    k = 12
    rows = []
    for u in np.linspace(0, 1, k):
        p = 1 - np.cos(u * math.pi / 2) ** (1.0 - 0.10 * fr)
        q = np.sin(u * math.pi / 2) ** (0.95 - 0.28 * fr)
        v = u / 0.45
        p1, h1 = ((0.20 * (1 - math.cos(v * math.pi / 2) ** 0.8), 0.40 * math.sin(v * math.pi / 2) ** 0.85) if v < 1 else
                  (0.20 + 0.80 * (u - 0.45) / 0.55, 0.40 + 0.60 * ((u - 0.45) / 0.55) ** 1.35))
        p, q = p * (1 - toe) + p1 * toe, q * (1 - toe) + h1 * toe
        rows.append(np.column_stack([O + (C[:, :2] - O) * p[:, None], zs + (zc - zs) * q]))
    m = 13
    for j in range(1, m + 1):
        u = j / m
        z = zc + (BOOT_TOP - zc) * u
        # the leather settles in soft rolls over the ankle
        slouch = 0.0058 * np.maximum(0, np.sin(2 * np.pi * (z / 0.041 + 0.10 * np.sin(a) + 0.2))) * (1 - ss(0.17, 0.215, z)) * (0.6 + 0.4 * np.cos(2 * a))
        rows.append(ring(z, 0.0095 + 0.0035 * u + slouch, 0.45 + 0.55 * ss(0, 0.4, u)))
    way = np.column_stack([np.sin(even), -np.cos(even)])
    G = np.array([uz.closed_smooth(r, 2) for r in rows])
    nr = len(G)

    def out_of_foot(G, gap):
        X = (G * flip).reshape(-1, 3)
        tri, b, d = tb.bary_bind(X, skin.P, foot)
        n = unit((tb.vnormals(skin.P, skin.T)[tri] * b[:, :, None]).sum(1)) * flip
        need = np.where(d < -0.03, 0, np.maximum(0, gap - d)).reshape(nr, N)
        for _ in range(3):
            q = np.pad(need, ((1, 1), (0, 0)), mode="edge")
            need = np.maximum(need, 0.25 * (q[:-2] + q[2:] + np.roll(need, 1, 1) + np.roll(need, -1, 1)))
        push = n.reshape(nr, N, 3) * need[..., None]
        push[0, :, 2] = 0
        return G + push
    for _ in range(6):
        G = out_of_foot(G, 0.0042)
        for i in range(1, k + 3):
            G[i] = 0.7 * G[i] + 0.15 * (G[i - 1] + G[i + 1])
        G[0] = uz.closed_smooth(G[0], 1)
    nn = unit(np.cross(np.roll(G, -1, 1) - np.roll(G, 1, 1), np.gradient(G, axis=0)))
    if (nn[6] * np.column_stack([off, np.zeros(N)])).sum() < 0:
        nn = -nn
    G[6] += nn[6] * (0.0022 * toe)[:, None]        # the toe cap's seam
    F = ua.grid_faces(nr, N, True)
    parts = [(G.reshape(-1, 3), F, 0)]
    ax, S, FS = uz.sole(G[0, :, :2], G[0, :, 2], heelw, y0, y1)
    parts.append((S, FS, 1))
    up = np.array([0, 0, 1.0])
    w3 = np.column_stack([way, np.zeros(N)])
    # the turned-down cuff, a little deeper outside
    at_z = lambda z: np.array([[np.interp(z[i], G[k:, i, 2], G[k:, i, c]) for c in range(3)] for i in range(N)])  # noqa: E731
    deep = 0.046 + 0.006 * np.sin(even)
    T = G[-1]
    low = at_z(BOOT_TOP - deep)
    mid = at_z(BOOT_TOP - deep * 0.5)
    cuff = [low + w3 * 0.0005 + up * 0.004, low + w3 * 0.0062, low + w3 * 0.0078 + up * 0.0030, mid + w3 * 0.0068, T + w3 * 0.0048 - up * 0.003,
            T + w3 * 0.0020 + up * 0.0012, T - w3 * 0.0016 - up * 0.001, T - w3 * 0.0020 - up * 0.022]
    parts.append((np.vstack(cuff), ua.grid_faces(len(cuff), N, True), 0))
    # strap round the ankle, its buckle on the outer side
    zb = 0.128 * zk + 0.010 * np.cos(even)
    r0 = at_z(zb)
    prof = [(-8, -0.0010), (-7.4, 0.0030), (-6, 0.0036), (6, 0.0036), (7.4, 0.0030), (8, -0.0010)]
    strap = []
    for x, h in prof:
        q = at_z(zb + x * 1e-3)
        q[:, :2] = np.maximum(((q[:, :2] - ax) * way).sum(1), ((r0[:, :2] - ax) * way).sum(1))[:, None] * way + ax + ((q[:, :2] - ax) - ((q[:, :2] - ax) * way).sum(1)[:, None] * way)
        strap.append(q + w3 * h)
    parts.append((np.vstack(strap), ua.grid_faces(len(strap), N, True), 0))
    i = int(np.abs((even - 1.35 + np.pi) % (2 * np.pi) - np.pi).argmin())
    o, t = w3[i], np.cross(w3[i], up)
    c = 0.5 * (strap[2][i] + strap[3][i])
    for V, Fb, mt in ((*rt.ring_tube(rt.rect(0.021, 0.024, 0.004, 3), 0.0032, 0.0034), 2), (*rt.rounded(0.012, 0.0024, 0.0030), 2)):
        V = V if len(V) != 169 else V.reshape(13, 13, 3)[::4, ::4].reshape(-1, 3)
        if len(V) == 16:
            Fb = ua.grid_faces(4, 4, False)
        parts.append((c + t * V[:, :1] + o * V[:, 1:2] + up * V[:, 2:], Fb, mt))
    uz.fasten(parts, flip, skin, foot, side, ids, ax, g, lambda X: 0.7 * (1 - ss(0.085 * zk, 0.125 * zk, X[:, 2])))


def boots(body, rig, skin):
    uz.N, uz.SIDE, uz.TOE, uz.HEEL = 44, 0.0065, 0.014, 0.007
    uz.SOLE = dict(h=0.011, heel=0.019, lip=0.0032)
    g = ua.Garment(skin)
    for side in ("Left", "Right"):
        boot(skin, side, g)
    lea = dict(src="brown_leather", rep=4.0, nor=1.0, grain=2.2)
    mats = [cloth("ropa_botas", (0.36, 0.22, 0.13), 0.70, 0, mix=0.55, rough=(0.36, 0.62), **lea),
            cloth("ropa_botas_suela", None, (0.09, 0.065, 0.05), 0, mix=0.5, rough=(0.6, 0.85), **lea), pp.soft_mat("acero")]
    save(g, "botas_civil_" + SX, rig, body, mats)


# ------------------------------------------------------------------ gloves

def gloves(body, rig, skin):
    g = ua.Garment(skin)
    # one point per place: the skin's UV cuts would open the leather
    _, first, inv = np.unique(np.round(skin.P / 2e-5).astype(int), axis=0, return_index=True, return_inverse=True)
    inv = inv.ravel()
    for side in ("Left", "Right"):
        sd = 1.0 if side == "Left" else -1.0
        hand = [i for i, n in enumerate(skin.names) if n.startswith(side) and any(k in n for k in ("Hand", "Thumb", "Index", "Middle", "Ring", "Little"))]
        H, E = skin.joint(side + "Hand"), skin.joint(side + "LowerArm")
        d = unit(H - E)
        ok = ((skin.P - H) @ d > -0.075) & (np.linalg.norm(skin.P - H, axis=1) < 0.30)
        T = inv[skin.T[ok[skin.T].all(1)]]
        T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
        used = np.unique(T)
        T = np.searchsorted(used, T)
        src = first[used]
        P0 = skin.P[src]
        gr = ua.Graph(len(P0), T)
        N = unit(gr.smooth(tb.vnormals(P0, T), 1))
        s = (P0 - H) @ d
        tip = ss(0.10, 0.16, s)
        h = 0.0016 + 0.0010 * (1 - ss(-0.02, 0.03, s)) + 0.0016 * tip
        W = skin.W[src]
        cv = ua.Cut(T, s + 0.040, whole=True)
        off = cv(N * h[:, None])
        Nc = unit(cv(N))
        lay = ua.Layer(cv.T, lambda key, cv=cv, src=src, off=off, Nc=Nc: (cv(skin.at(key)[src]) + off, Nc), cv(W))
        U = np.column_stack([lay.P[:, 0], lay.P[:, 1]])
        g.add(lambda key, lay=lay: lay.at(key)[0], lay.W, lay.T, 0, U[lay.T], None)
        for lp in ua.edge_loops(lay.T):
            if len(lp) > 8:
                g.strip(ua.band(lay, lp, 0.016, 0.0011, turn=0.008, step=0.008, rounds=4), 0, near(lay))
        # three stitched seams on the back of the hand
        kn = {f: skin.joint(side + f + "Proximal") for f in ("Index", "Middle", "Ring", "Little")}
        for f0, f1 in (("Index", "Middle"), ("Middle", "Ring"), ("Ring", "Little")):
            a = 0.5 * (kn[f0] + kn[f1])
            b = H + (a - H) * 0.30
            b[1] = H[1] + (a[1] - H[1]) * 0.75
            q = [lay.bvh.ray_cast(Vector(a * (1 - u) + b * u) + Vector((0, 0, 0.06)), Vector((0, 0, -1)), 0.08)[0] for u in np.linspace(0, 1, 9)]
            sew(g, lay, np.array([x for x in q if x is not None]), [(-1.9, -0.25), (-1.0, 0.9), (0, 0.1), (1.0, 0.9), (1.9, -0.25)], 0, step=0.007)
        print("guante %s: %d caras, dedos a %.1f mm" % (side, len(lay.T), 1000 * h.min()))
    mats = [cloth("ropa_guantes", (0.36, 0.22, 0.13), 0.74, 0, src="brown_leather", rep=7.0, nor=0.8, mix=0.45, grain=2.0, rough=(0.45, 0.70))]
    save(g, "guantes_civil_" + SX, rig, body, mats)


BUILD = dict(pantalon=trousers, camisa=top, jubon=top, botas=boots, guantes=gloves)

if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    if MALE:
        tb.use_male()
    piece = next(a for a in sys.argv[sys.argv.index("--") + 1:] if a in BUILD)
    b_, r_ = pg.open_sex(SX)
    BUILD[piece](b_, r_, uc.Skin(b_, r_))
