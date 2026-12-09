"""The woman's Brawler set "de la Grulla" (light, Monk school, Raro), on cuero_ligero's, cuero_juegos's and guerrero_oso's machinery:
short crossed sleeveless jacket with a crane embroidered on the back, wide sash with a real knot and two hanging ends, wraps from
the knuckles to the elbow, wide trousers tied on the shin, wooden beads, sandals. No metal.

    blender --background --factory-startup --python luchador_grulla.py -- [nokeys] [seed=N] [denso] [nomedir] [nosheet] [foto=frente ...] [px=1200]
    ... -- solohoja [foto=...] | solomedir | export  (on the saved kit; export: the FBX and maps Unity takes)

Four objects: luchador_{pecho,vendas,piernas,sandalias}_f_grulla. What hangs (jacket skirt, sash ends, cord ends) carries `libre`
for Unity Cloth. Out: salida/Armaduras/luchador_grulla_f.blend, tiles in _tiles_luchador_grulla/."""
import math
import os
import random
import sys
import types

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import adornos
import cuero_ligero as cl
import cuero_juegos as cj
import guerrero_oso as gu
import malla_ligera as ml

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst = cl.Deco, cl.lerp, bf.smoothstep

RARITY, SETNAME, WEIGHT = "Raro", "de la Grulla", "Ligera"
KIT = os.path.join(ap.OUT, "luchador_grulla_f.blend")
TILES = os.path.join(ap.OUT, "_tiles_luchador_grulla")
NAMES = dict(chest="pecho", arms="vendas", legs="piernas", feet="sandalias")
SLOTS = tuple(NAMES)
JACKET, COLLAR, SASH, PANTS, WRAP, WOOD, STRAW, CORD, CRANE, TAIL, HEM, SEAM = range(12)      # material slots

Z_CORD, V_LOW, V_TOP, V_W = 1.168, 1.272, 1.385, 0.066      # m: underbust cord, crossing of the neckline, its shoulder height and half width there
BACK = (0.0, 1.268, 0.30)                     # m: centre and side of the embroidered square on the back
SASH_H = (0.070, 0.166)                       # m over the crotch
TAIL_THIGH = 0.65         # share of the thigh in the sash ends, the rest hangs from the hips (Unity's Cloth drapes them)
KNOT = 0.74                                   # rad, her left front
CORD_FREE = 0.15          # `libre` of the jacket bow's ends: these thin tubes came loose and swelled on Unity's Cloth (the shins' have none: the capsules pushed them off)
COLLAR_W, COLLAR_T = 0.027, 0.0030
JACKET_TRIS, SASH_TRIS = 9300, 5600
SASH_EVEN = 14            # rounds the sash's own move in a key is evened
LIGHT_CAP = 0.0030          # m (the sets' 6 mm let the trousers through the sash)
NECK_BACK_Z = 1.368       # m: the jacket's back neckline
JACKET_ARM = 0.44          # arm weight where the jacket's shoulder ends
BEAD_RING = (0.086, 0.105, 1.372, 1.285)     # m: the beads' ring round the neck: half width, half depth, height at the nape and at the front
CHEST_PARTS = dict(cord=True, skirt=True, beads=True)     # the man's jacket goes tucked under the sash: no cord nor skirt (luchador_comun_m.py)
Y_AX, Z_AX, X_AX = np.array((0.0, 1, 0)), np.array((0.0, 0, 1)), np.array((1.0, 0, 0))


# ------------------------------------------------------------------ seeds and materials

PAL = (      # jacket, collar, sash, trousers, beads, thread (body, tips, crown)
    ((0.080, 0.190, 0.220), (0.78, 0.74, 0.65), (0.46, 0.055, 0.065), (0.80, 0.77, 0.70), (0.20, 0.095, 0.050), ((0.88, 0.86, 0.80), (0.30, 0.40, 0.43), (0.66, 0.08, 0.08))),
    ((0.185, 0.070, 0.130), (0.74, 0.70, 0.63), (0.52, 0.34, 0.10), (0.52, 0.49, 0.46), (0.11, 0.075, 0.060), ((0.88, 0.85, 0.82), (0.46, 0.36, 0.42), (0.70, 0.12, 0.10))),
    ((0.105, 0.175, 0.095), (0.74, 0.72, 0.60), (0.22, 0.095, 0.060), (0.66, 0.61, 0.48), (0.30, 0.17, 0.08), ((0.90, 0.88, 0.78), (0.36, 0.42, 0.30), (0.64, 0.10, 0.07))),
    ((0.66, 0.63, 0.57), (0.085, 0.085, 0.095), (0.46, 0.055, 0.065), (0.115, 0.120, 0.135), (0.14, 0.06, 0.04), ((0.22, 0.22, 0.24), (0.05, 0.05, 0.06), (0.62, 0.07, 0.07))))
WRAPS = (0.76, 0.70, 0.59)


def variant(seed):
    """Small variations: palette, ends of the sash, beads."""
    if not seed:
        return dict(pal=0, end="pico", big=3, tails=(0.44, 0.37), lean=(0.34, -0.44), bead=0.0066)
    r = random.Random(seed * 7919)
    return dict(pal=r.randrange(len(PAL)), end=r.choice(("pico", "recta", "cola")), big=r.choice((1, 3, 5)), tails=r.choice(((0.44, 0.37), (0.52, 0.34), (0.40, 0.36))), lean=(0.38, -0.54),
                bead=r.choice((0.0058, 0.0066, 0.0074)))


VAR = variant(0)


class Cloth2K:
    """A metric canvas over a tiling cloth: the cloth's own 2K maps sampled at size (w, h) metres, stitched shapes drawn over it."""

    def __init__(self, src, rep, w, h, px=2048):
        self.w, self.h, self.n = w, h, px
        self.X, self.Y = np.meshgrid((np.arange(px) + 0.5) / px * w, (np.arange(px) + 0.5) / px * h)
        self.maps = {}
        for k in ("base", "ms", "nor"):
            im = bpy.data.images.load(src[k], check_existing=True)
            W, H = im.size
            a = np.empty(W * H * 4, np.float32)
            im.pixels.foreach_get(a)
            a = a.reshape(H, W, 4)
            self.maps[k] = a[(self.Y * rep * H).astype(int) % H, (self.X * rep * W).astype(int) % W].copy()
        self.hgt = np.zeros((px, px), np.float32)

    def leaf(self, pts, width, col, tip=None, at_=0.6, wrap=0.0):
        """A stitched shape along the line pts with half width width(t); tip: colour past at_. Satin thread across it."""
        P = np.array(pts, float)
        c = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))])
        q = np.linspace(0, c[-1], 25)
        P = np.stack([np.interp(q, c, P[:, k]) for k in range(2)], 1)
        tt = np.linspace(0, 1, 65)
        ww = np.array([width(t) for t in tt])
        wm = ww.max() + 0.002
        for sx in ((-wrap, 0, wrap) if wrap else (0,)):
            x0, x1, y0, y1 = P[:, 0].min() - wm + sx, P[:, 0].max() + wm + sx, P[:, 1].min() - wm, P[:, 1].max() + wm
            i0, i1 = (int(np.clip(v / self.w * self.n, 0, self.n)) for v in (x0, x1))
            j0, j1 = (int(np.clip(v / self.h * self.n, 0, self.n)) for v in (y0, y1))
            if i1 <= i0 or j1 <= j0:
                continue
            X, Y = self.X[j0:j1, i0:i1] - sx, self.Y[j0:j1, i0:i1]
            best, tb, sb = np.full(X.shape, 9.0), np.zeros(X.shape), np.zeros(X.shape)
            for k in range(24):
                d = P[k + 1] - P[k]
                L = max(np.hypot(*d), 1e-9)
                u = np.clip(((X - P[k, 0]) * d[0] + (Y - P[k, 1]) * d[1]) / L ** 2, 0, 1)
                dx, dy = X - P[k, 0] - u * d[0], Y - P[k, 1] - u * d[1]
                r = np.hypot(dx, dy)
                m = r < best
                best[m], tb[m], sb[m] = r[m], ((k + u) / 24)[m], ((d[0] * dy - d[1] * dx) / L)[m]
            wv = np.interp(tb, tt, ww)
            cov = np.clip((wv - best) / (self.w / self.n) + 0.5, 0, 1)[..., None]
            x = np.abs(sb) / np.maximum(wv, 1e-6)
            thread = 0.86 + 0.14 * np.cos(2 * math.pi * (tb * c[-1] + 0.6 * np.abs(sb)) / 0.0011)
            rgb = np.array(col)[None, None, :] if tip is None else np.where((tb > at_ + 0.05 * np.abs(np.sin(sb / 0.0008)))[..., None], np.array(tip), np.array(col))
            rgb = rgb * (thread * (1.0 - 0.25 * (x > 0.88)))[..., None]
            srgb = np.where(rgb <= 0.0031308, rgb * 12.92, 1.055 * np.maximum(rgb, 1e-6) ** (1 / 2.4) - 0.055)
            b = self.maps["base"][j0:j1, i0:i1]
            b[..., :3] = b[..., :3] * (1 - cov) + srgb * cov
            s = self.maps["ms"][j0:j1, i0:i1]
            s[..., 3:] = s[..., 3:] * (1 - cov) + 0.40 * cov
            h = self.hgt[j0:j1, i0:i1]
            h[...] = np.where(cov[..., 0] > 0.5, 0.00055 * np.sqrt(np.clip(1 - x * x, 0, 1)) + 0.0001 * thread + 0.0002, h)

    def save(self, out):
        gx = np.gradient(self.hgt, self.w / self.n, axis=1)
        gy = np.gradient(self.hgt, self.h / self.n, axis=0)
        m = self.hgt > 0
        N = self.maps["nor"][..., :3] * 2 - 1
        N[..., 0] = np.where(m, 0.25 * N[..., 0], N[..., 0]) - 0.8 * gx
        N[..., 1] = np.where(m, 0.25 * N[..., 1], N[..., 1]) - 0.8 * gy
        N /= np.linalg.norm(N, axis=2, keepdims=True)
        size = (self.n, self.n)
        pp._save(np.dstack([self.maps["base"][..., :3], np.ones(size)]), size, out["base"], True)
        pp._save(self.maps["ms"], size, out["ms"], False)
        pp._save(np.dstack([0.5 * N + 0.5, np.ones(size)]), size, out["nor"], False)


def maps_of(mat):
    t = [bpy.path.abspath(n.image.filepath) for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]
    return {k: next(p for p in t if p.endswith("_%s.png" % k)) for k in ("base", "ms", "nor")}


def feather(cv, x, y, ang, L, w, col, tip, quill, wrap=0.0):
    """One feather: curved vane with a dark tip and its quill."""
    d, e = np.array((math.cos(ang), math.sin(ang))), np.array((-math.sin(ang), math.cos(ang)))
    P = [np.array((x, y)) + d * L * t + e * 0.10 * L * math.sin(math.pi * t) for t in np.linspace(0, 1, 9)]
    cv.leaf(P, lambda t: w * (math.sin(math.pi * min(1.0, 0.10 + 0.90 * t) ** 1.5) ** 0.75 + 0.02), col, tip, 0.66, wrap)
    cv.leaf(P[:8], lambda t: 0.0007 * (1 - 0.6 * t), quill, None, 0.6, wrap)


def crane(cv, cx, cy, k, th):
    """A crane taking flight: wings fanned up, neck forward (to -x), legs trailing."""
    body, tip, crown = th
    grey = tuple(0.55 * a + 0.45 * b for a, b in zip(body, tip))
    P = lambda *q: [(cx + k * a, cy + k * b) for a, b in q]      # noqa: E731
    bump = lambda t, a, b, p: math.sin(math.pi * min(1.0, max(0.0, a + b * t))) ** p + 1e-4      # noqa: E731
    for q in (((0.055, -0.030), (0.10, -0.050), (0.150, -0.060)), ((0.058, -0.022), (0.105, -0.036), (0.150, -0.040))):      # legs
        cv.leaf(P(*q), lambda t: k * 0.0016, tip)
    for a in np.radians((-4, -14, -24, -34)):      # tail
        feather(cv, cx + k * 0.045, cy - k * 0.012, a, k * 0.052, k * 0.0075, tip, tip, grey)
    for i in range(8):      # far wing
        feather(cv, cx + k * 0.022, cy + k * 0.004, math.radians(38 + 8.5 * i), k * (0.125 - 0.0035 * abs(i - 5) ** 1.6), k * 0.0090, grey, tip, body)
    for i in range(9):      # near wing, over it
        feather(cv, cx - k * 0.008 + k * 0.0016 * i, cy + k * 0.008, math.radians(172 - 9.2 * i), k * (0.135 - 0.0030 * abs(i - 4) ** 1.7), k * 0.0098, body, tip, grey)
    for i in range(7):      # its coverts
        feather(cv, cx - k * 0.008, cy + k * 0.004, math.radians(165 - 10.5 * i), k * 0.066, k * 0.0078, body, body, grey)
    cv.leaf(P((-0.040, 0.006), (-0.005, 0.000), (0.035, -0.010), (0.068, -0.024)), lambda t: k * 0.0215 * bump(t, 0.12, 0.86, 0.8), body)
    for i, (bx, by) in enumerate(((0.045, -0.016), (0.026, -0.011), (0.006, -0.008), (-0.014, -0.004))):      # feathers of the flank
        for j in (-1, 0, 1):
            feather(cv, cx + k * (bx - 0.004 * abs(j)), cy + k * (by + 0.0105 * j - 0.003), math.radians(-14 + 8 * j), k * 0.030, k * 0.0062, body, body, grey)
    cv.leaf(P((-0.028, 0.002), (-0.060, -0.010), (-0.088, -0.006), (-0.108, 0.016), (-0.126, 0.026)), lambda t: k * (0.0125 * (1 - t) ** 1.2 + 0.0050), body)
    cv.leaf(P((-0.062, -0.010), (-0.088, -0.006), (-0.106, 0.012)), lambda t: k * 0.0034 * bump(t, 0, 1, 0.6), tip)      # dark throat
    cv.leaf(P((-0.116, 0.023), (-0.136, 0.028)), lambda t: k * 0.0082 * bump(t, 0.2, 0.7, 1), body)      # head
    cv.leaf(P((-0.138, 0.027), (-0.172, 0.024)), lambda t: k * (0.0042 * (1 - t) + 0.0004), tip)         # beak
    cv.leaf(P((-0.118, 0.032), (-0.134, 0.034)), lambda t: k * 0.0045 * bump(t, 0.15, 0.8, 1), crown)    # crown


def mats(_set=None):
    jk, co, sa, pa, be, th = PAL[VAR["pal"]]
    tag = "_c%d" % VAR["pal"]
    pre = "luchador_"
    base = dict(at.DECOR_BORDE, **cj.LINEN)
    base.update(emit=0.0, mix=0.62, grain=4.5, rough=(0.75, 1.0), nor=2.6)
    mk = lambda n, col, sheen=0.15, **kw: pp.pbr_mat(pre + n, dict(base, col=col, **kw), sheen=sheen)  # noqa: E731
    jacket, collar, sash = mk("chaqueta" + tag, jk), mk("cuello" + tag, co), mk("faja" + tag, sa)
    pants = mk("pantalon" + tag, pa, src="denim_fabric_06", rep=3.0, nor=1.8, mix=0.40, grain=3.0)
    wrap = mk("venda", WRAPS, 0.1, src="hessian_230", rep=7.0, nor=1.6, mix=0.40, grain=3.0)
    for m in (jacket, sash, pants, collar):
        adornos.wrinkle(m)
    wood = mk("madera" + tag, be, 0.0, src="brown_leather", rep=9.0, nor=0.8, mix=0.6, grain=3.5, rough=(0.30, 0.60))
    straw = mk("paja", (0.50, 0.38, 0.20), 0.0, src="poly_wool_herringbone", rep=9.0, nor=2.6, mix=0.75, grain=4.0)
    cord = mk("cordon" + tag, tuple(0.55 * c for c in sa), 0.1, src="hessian_230", rep=9.0, nor=2.0, mix=0.6, grain=3.5)
    seam = mk("costura" + tag, tuple(0.55 * c for c in jk))

    def stitched(name, under, w, h, draw):
        key = pre + name + tag
        out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (key, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = Cloth2K(maps_of(under), 5.0, w, h)
            draw(cv)
            cv.save(out)
        return pp.pbr_mat(key, dict(maps=out, rep=1.0, nor=1.6, metal=0.0, emit=0.0, col=(0.5, 0.5, 0.5)), sheen=0.15)

    def on_collar(cv):      # a run of small feathers along the band
        for i in range(3):
            feather(cv, 0.006 + i * 0.04, 0.0105 if i % 2 else 0.0165, 0.30 if i % 2 else -0.30, 0.026, 0.0040, jk, tuple(0.35 * c for c in jk), co, wrap=0.12)
        for y in (0.0030, 0.0240):
            cv.leaf([(-0.01, y), (0.13, y)], lambda t: 0.0007, sa)

    def on_tail(cv):
        lt = (0.86, 0.83, 0.76)
        crane(cv, 0.0555, 0.088, 0.285, (lt, (0.05, 0.05, 0.06), (0.72, 0.30, 0.10)))
        for y in (0.048, 0.053):
            cv.leaf([(-0.01, y), (0.12, y)], lambda t: 0.0008, lt)
    crane_m = stitched("grulla", jacket, BACK[2], BACK[2], lambda cv: crane(cv, 0.168, 0.114, 0.77, th))
    collar_m = stitched("cuello_plumas", collar, 0.12, COLLAR_W, on_collar)
    tail_m = stitched("faja_plumas", sash, 0.104, 0.42, on_tail)
    return [jacket, collar_m, sash, pants, wrap, wood, straw, cord, crane_m, tail_m, collar, seam]


# ------------------------------------------------------------------ geometry on the cloth and on the skin

class Pad:
    """Grids lying on a layer (duck-typed cl.Deco): every vertex has its own anchor on the layer and a height over it."""

    def __init__(self, layer):
        self.L, self.f, self.off, self.uv, self.tgt, self.runs = layer, [], [], [], [], []

    @property
    def v(self):
        return self.off

    def grid(self, P, off, mat, uv=None, even=0):
        nu, nv = P.shape[:2]
        b = len(self.off)
        self.tgt += [tuple(p) for p in P.reshape(-1, 3)]
        self.off += list(np.asarray(off, float).ravel())
        self.uv += [tuple(x) for x in uv.reshape(-1, 3)] if uv is not None else [(-9.0, -9.0, 0.0)] * (nu * nv)
        for q, m in grid_faces(nu, nv, mat):
            self.f.append((tuple(b + i for i in q), m, q, True))
        if even:
            self.runs.append((b + np.arange(nu * nv).reshape(nu, nv), even))

    def bind(self):
        G0, T = self.L.base[0], self.L.cl.T
        bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T])
        hit = [bvh.find_nearest(Vector(p)) for p in self.tgt]
        self.tri = np.array([T[k] for _, _, k, _ in hit])
        self.bary = np.array([bf.bary_of(G0, t, np.array(loc)) for t, (loc, _, _, _) in zip(self.tri, hit)])
        slip = np.array(self.tgt) - (G0[self.tri] * self.bary[:, :, None]).sum(1)      # (an edge a little past the cloth's own)
        self.slip = np.where(np.linalg.norm(slip, axis=1)[:, None] < 0.004, slip, 0)
        self.oa = np.array(self.off)
        V = self.place()
        turned = face_out([(q, m) for q, m, _, _ in self.f], V, self.last_n)
        self.f = [(q, m, q, True) for q, m in turned]
        return self

    def place(self):
        G, N = self.L.last
        p = (G[self.tri] * self.bary[:, :, None]).sum(1) + self.slip
        n = (N[self.tri] * self.bary[:, :, None]).sum(1)
        for ids, rounds in self.runs:
            for k in range(rounds):
                for a in (p, n):
                    q = a[ids]
                    c = (np.roll(q, 1, 0) + np.roll(q, -1, 0)) / 2 - q
                    c[0] = c[-1] = 0
                    a[ids] = q + (0.5 if k % 2 == 0 else -0.51) * c
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
        self.last_n = n
        return p + n * self.oa[:, None]

    def weights(self, W):
        return (W[self.tri] * self.bary[:, :, None]).sum(1)


class Band(Pad):
    """One grid (rows along a path) whose first column is anchored; the others are laid at their width over the current cloth: carried
    column by column the band closed to a third of its width between two big breasts."""

    def place(self):
        V0 = super().place()
        if not hasattr(self, "width"):
            return V0
        ids, _ = self.runs[0]
        G, N, T = *self.L.last, self.L.cl.T
        path = V0[ids[:, 1]] - self.last_n[ids[:, 1]] * self.oa[ids[:, 1]][:, None]
        n = self.last_n[ids[:, 1]].copy()
        for _ in range(10):
            n[1:-1] = 0.5 * n[1:-1] + 0.25 * (n[2:] + n[:-2])
        n /= np.linalg.norm(n, axis=1)[:, None]
        tan = np.gradient(path, axis=0)
        side = np.cross(n, tan) * self.sign
        side /= np.maximum(np.linalg.norm(side, axis=1), 1e-9)[:, None]
        for _ in range(6):
            side[1:-1] = 0.5 * side[1:-1] + 0.25 * (side[2:] + side[:-2])
        bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
        w = self.width - self.width[1]
        for j in range(2, ids.shape[1]):
            P, M = np.zeros_like(path), np.zeros_like(path)
            for i in range(len(path)):
                q = path[i] + side[i] * w[j] + cl.unit(tan[i]) * self.shear[i, j]
                loc, _, f, _ = bvh.find_nearest(Vector(q))
                P[i], M[i] = loc, (N[T[f]] * bf.bary_of(G, T[f], np.array(loc))[:, None]).sum(0)
            for k in range(8):
                P[1:-1] += (0.5 if k % 2 == 0 else -0.51) * ((P[2:] + P[:-2]) / 2 - P[1:-1])
                M[1:-1] = 0.5 * M[1:-1] + 0.25 * (M[2:] + M[:-2])
            M /= np.linalg.norm(M, axis=1)[:, None]
            V0[ids[:, j]] = P + M * self.oa[ids[:, j]][:, None]
            self.last_n[ids[:, j]] = M
        return V0


class Car(gu.Carrier):
    """gu.Carrier with `libre` and own UVs per vertex; faces already turned (put) are kept as they come."""

    def __init__(self, ghost, keep=None):
        super().__init__(ghost, keep)
        self.free, self.uv3 = [], []

    def put(self, V, F, W, nodes=None, free=None, uv=None):
        V = np.asarray(V, float)
        if nodes is None:
            q0 = len(self.Q)
            self.Q += [tuple(p) for p in V]
            nodes = q0 + np.arange(len(V))
            self.links += sorted({(q0 + min(a, c), q0 + max(a, c)) for q, _ in F for a, c in zip(q, q[1:] + q[:1])})
        b = len(self.V)
        self.add(V, F, nodes, W)
        for k in range(len(self.f) - len(F), len(self.f)):      # cl.assemble turns a face away from its solid: here from a point behind it
            q, m, _, s = self.f[k]
            self.f[k] = (q, m, None, s)
        self.free += list(free) if free is not None else [0.0] * len(V)
        self.uv3 += [tuple(u) for u in uv] if uv is not None else [(-9.0, -9.0, 0.0)] * len(V)
        return b

    def knob(self, p, V, F, W):
        """A rigid solid: one node at p."""
        b = self.put(V, F, np.tile(W, (len(V), 1)), nodes=rigid(self, p, len(V)))
        self.stiff.append((b, b + len(V)))

    def bind(self):
        self.uv = self.uv3
        V = np.array(self.V)        # a ghost vertex behind every face is not at hand: cl.assemble compares with the mean of ref
        self.f = [(q, m, q, s) for q, m, _, s in self.f]       # (ref = the face itself: the test is 0 and the winding stays)
        assert len(V) == len(self.free) == len(self.uv3)
        return super().bind()


class BeadCar(Car):
    """Beads (rigid) and their cord, put back on whatever is under them (skin, jacket, band) in every body shape."""
    under = None

    def place(self):
        V = super().place()
        if self.under is None or np.abs(self.L.last[0] - self.L.base[0]).max() < 1e-6:
            return V
        bvh = self.under()
        old = np.array([V[a:b].mean(0) for a, b in self.stiff])
        cen = np.array([lift(bvh, c, r) for c, r in zip(old, self.radii)])
        for _ in range(4):      # evened along the string, then laid again
            cen = 0.5 * cen + 0.25 * (np.roll(cen, 1, 0) + np.roll(cen, -1, 0))
            cen = np.array([lift(bvh, c, r, False) for c, r in zip(cen, self.radii)])
        for (a, b), d in zip(self.stiff, cen - old):
            V[a:b] += d
        a = self.cord
        ring = np.vstack([cen, cen[:1]])
        V[a:a + 5 * len(ring)] = tube(ring, 0.0016, 5, False)[0]
        return V


def lift(bvh, p, r, both=True):
    """The bead's centre r over every surface near it (both: also brought down onto it)."""
    for _ in range(12):
        loc, nn, _, d = bvh.find_nearest(Vector(p))
        out = np.array(p) - np.array(loc)
        inner = out @ np.array(nn) < 0 and d < 0.03
        if not both and not inner and d >= r:
            break
        p = np.array(loc) + (np.array(nn) if inner or d < 1e-6 else out / d) * r
    return np.array(p)


def rigid(car, p, n):
    car.Q.append(tuple(p))
    return [len(car.Q) - 1] * n


def grid_faces(nu, nv, mat, closed=False):
    idx = lambda i, j: (i % nu) * nv + j      # noqa: E731
    return [((idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)), mat) for i in range(nu if closed else nu - 1) for j in range(nv - 1)]


def face_out(F, V, out):
    """One surface wound one way, turned whole so it looks along out (n x 3 directions at the vertices, or a point it looks away from)."""
    side = 0.0
    for q, _ in F:
        k = list(q)
        n = np.cross(V[k[1]] - V[k[0]], V[k[2]] - V[k[0]]) + np.cross(V[k[2]] - V[k[0]], V[k[-1]] - V[k[0]])
        side += n @ (out[k].mean(0) if np.ndim(out) == 2 else V[k].mean(0) - out)
    return [(tuple(q) if side > 0 else tuple(q[::-1]), m) for q, m in F]


def ico(p, r, sub=2):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    V = np.array([v.co for v in bm.verts])
    F = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    return V + np.array(p), F


def tube(P, r, m=6, cap=True):
    """V, faces (no material), outward directions of a tube along P with radius r (number or function of 0..1)."""
    P = np.array(P)
    d = np.gradient(P, axis=0)
    d /= np.linalg.norm(d, axis=1)[:, None]
    u = np.cross(d[0], (0.31, 0.2, 0.93))
    V, out = [], []
    for k in range(len(P)):
        u = u - d[k] * (u @ d[k])
        u /= np.linalg.norm(u)
        w = np.cross(d[k], u)
        for a in np.linspace(0, 2 * math.pi, m, endpoint=False):
            e = u * math.cos(a) + w * math.sin(a)
            V.append(P[k] + (r(k / (len(P) - 1)) if callable(r) else r) * e)
            out.append(e + (d[k] * (1.0 if k == len(P) - 1 else -1.0 if k == 0 else 0.0) if cap else 0))
    F = [(k * m + i, (k + 1) * m + i, (k + 1) * m + (i + 1) % m, k * m + (i + 1) % m) for k in range(len(P) - 1) for i in range(m)]
    if cap:
        F += [tuple(range(m)), tuple(range((len(P) - 1) * m, len(P) * m))[::-1]]
    return np.array(V), F, np.array(out)


def nearest_w(skin, V, side=0):
    """Nearest skin's weights, on this side's bones."""
    W = cl.nearest_weights(skin, skin.P0, V)
    if side:
        mine, other = ("Left", "Right") if side > 0 else ("Right", "Left")
        for i, g in enumerate(skin.groups):
            if g.startswith(other) and mine + g[len(other):] in skin.groups:
                W[:, skin.groups.index(mine + g[len(other):])] += W[:, i]
                W[:, i] = 0
    return W


def piece(slot, body, rig, skin, layers, decos, keys):
    cj.mats = mats
    ob = cj.piece("luchador_%s_f_grulla" % NAMES[slot], "grulla", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, "Tela", WEIGHT
    uv, own = np.full((len(ob.data.vertices), 3), -9.0), np.zeros(len(ob.data.vertices))
    off = sum(L.cl.n + len(L.bidx) for L in layers)
    for D in [D for D in decos if D.v]:
        u = getattr(D, "uv", None)
        if u is not None and len(u) == len(D.v):
            uv[off:off + len(D.v)] = u
        own[off:off + len(D.v)] = 1
        off += len(D.v)
    ob.data.attributes.new("uv_propia", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", uv.ravel())
    ob.data.attributes.new("propio", "FLOAT", "POINT").data.foreach_set("value", own)
    own_uv(ob)
    return ob


def own_uv(ob):
    """The grids' own UVs (u, v, period of u) and the back panel's: malla_ligera projects every face again."""
    me = ob.data
    uv = np.zeros(len(me.vertices) * 3)
    me.attributes["uv_propia"].data.foreach_get("vector", uv)
    uv = uv.reshape(-1, 3)
    layer = me.uv_layers.active.data
    for p in me.polygons:
        q = uv[list(p.vertices)]
        if (q[:, 0] > -8).all():
            q = q.copy()
            if q[0, 2] > 0 and np.ptp(q[:, 0]) > q[0, 2] / 2:
                q[q[:, 0] < q[:, 0].max() - q[0, 2] / 2, 0] += q[0, 2]
            for li, x in zip(p.loop_indices, q):
                layer[li].uv = x[:2]
        elif p.material_index == JACKET and abs(p.normal.z) < 0.75 and ob.name.split("_")[1] == NAMES["chest"]:
            q = np.array([me.vertices[v].co for v in p.vertices])      # one wrap round the body: in raking light the weave told smart project's islands apart on the breasts
            t = np.arctan2(q[:, 0], -(q[:, 1] - 0.03))
            t = np.where(t < t.max() - math.pi, t + 2 * math.pi, t)
            for li, a, z in zip(p.loop_indices, t, q[:, 2]):
                layer[li].uv = (0.155 * a, z)
        elif p.material_index == CRANE:
            for li, vi in zip(p.loop_indices, p.vertices):
                c = me.vertices[vi].co
                layer[li].uv = ((BACK[0] - c.x) / BACK[2] + 0.5, (c.z - BACK[1]) / BACK[2] + 0.5)


def lighten(ob, rig, target):
    """malla_ligera on the layers only: the grids are made light already (they go in as `libre`, put back after)."""
    me = ob.data
    own = np.zeros(len(me.vertices))
    me.attributes["propio"].data.foreach_get("value", own)
    ca = me.color_attributes.get(at.FREE_ATTR)
    real = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
    me.attributes.new("libre_real", "FLOAT", "POINT").data.foreach_set("value", real)
    ca = me.color_attributes.get(at.FREE_ATTR) or me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    for d, x in zip(ca.data, own):
        d.color = (x, x, x, 1)
    P = gu.poses()
    kb = [k for k in cj.BUST + ("Weight_Heavy", "Weight_Thin") if me.shape_keys and k in me.shape_keys.key_blocks]
    ml.lighten(ob, ml.shapes_of(ob, rig, (P["guardia"], P["sentada"]), kb), target, cap=LIGHT_CAP)
    ca, rv = me.color_attributes[at.FREE_ATTR], np.zeros(len(me.vertices))
    me.attributes["libre_real"].data.foreach_get("value", rv)
    for d, x in zip(ca.data, rv):
        d.color = (x, x, x, 1)
    me.attributes.remove(me.attributes["libre_real"])
    own_uv(ob)


# ------------------------------------------------------------------ chest: jacket, collar, cord, beads

def cut_jacket(C):
    def d(P, w):
        a, h, bt = C.torso(P)
        z = P[:, 2]
        o = lerp(np.minimum(V_W * (z - V_LOW) / (V_TOP - V_LOW), V_W * 1.1), np.clip((z - NECK_BACK_Z) / 0.35, -0.02, V_W * 1.1), bt)
        dd = np.minimum(a - o, z - (Z_CORD - 0.006))
        dd = np.minimum(dd, (0.72 - w("Neck")) * 0.06)
        return cl.no_limbs(dd, w, JACKET_ARM)
    return d


def ridge(G, a, b, w, h):
    """Fold of cloth from a to b (front projection x, z), tapering to both ends."""
    a, b = np.array(a), np.array(b)
    X = G[:, [0, 2]]
    t = np.clip(((X - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
    r = np.linalg.norm(X - a - t[:, None] * (b - a), axis=1)
    return 2.2 * h * np.sin(math.pi * np.clip(t, 0.02, 0.98)) ** 0.7 * np.exp(-(r / (w * (0.6 + 0.8 * t))) ** 2)


def jacket_folds(G):
    ang = np.arctan2(G[:, 0], -(G[:, 1] - 0.03))
    o = 0.0042 * np.exp(-((G[:, 2] - Z_CORD - 0.030) / 0.017) ** 2) * (0.5 + 0.5 * np.sin(22 * ang + 1.3 * np.sin(3 * ang)))      # gathered at the cord
    front = G[:, 1] < 0.03
    for s in (1, -1):
        for a, b, w, h in (((0.150, 1.345), (0.105, 1.262), 0.006, 0.0019), ((0.155, 1.315), (0.118, 1.225), 0.005, 0.0016), ((0.135, 1.285), (0.092, 1.190), 0.006, 0.0019),
                           ((0.090, 1.370), (0.075, 1.300), 0.005, 0.0020)):
            o += np.where(front, ridge(G, (s * a[0], a[1]), (s * b[0], b[1]), w, h), 0)
        for a, b, w, h in (((0.125, 1.330), (0.060, 1.215), 0.007, 0.0030), ((0.140, 1.275), (0.085, 1.195), 0.006, 0.0026)):
            o += np.where(front, 0, ridge(G, (s * a[0], a[1]), (s * b[0], b[1]), w, h))
    return o


def neck_path(J):
    """The neckline's edge from its crossing up her left side, round the nape, down her right side."""
    G = J.base[0]
    nb = {}
    for a, b in J.cl.hem_edges:
        nb.setdefault(a, []).append(b)
        nb.setdefault(b, []).append(a)
    best, seen = [], set()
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
        P = G[loop]
        if abs(P[:, 0].mean()) < 0.03 and P[:, 2].mean() > Z_CORD + 0.06 and len(loop) > len(best):
            best = loop
    P = G[best]
    P = np.roll(P, -int(np.argmin(P[:, 2] + 10 * (P[:, 1] > 0.02))), 0)
    if P[len(P) // 6, 0] < P[-len(P) // 6, 0]:
        P = np.roll(P[::-1], 1, 0)
    return P


def resample(P, step):
    c = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    q = np.linspace(0, c[-1], max(int(round(c[-1] / step)), 4) + 1)
    return np.stack([np.interp(q, c, P[:, k]) for k in range(3)], 1), q


def collar(J):
    """The band: from the cord up the crossing edge, her left neck edge, the nape, her right edge and under the crossing."""
    G, N, T = J.base[0], J.base[1], J.cl.T
    bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
    P = neck_path(J)
    sl = V_W / (V_TOP - V_LOW)
    dia = []
    for z in np.linspace(Z_CORD - 0.002, V_LOW - 0.004, 24):
        h = bvh.ray_cast(Vector((sl * (z - V_LOW) * 0.95, -0.6, z)), Vector((0, 1, 0)))
        if h[0] is not None:
            dia.append(np.array(h[0]))
    P, _ = resample(P[2:-1], 0.004)
    P = P[:-4]      # (the crossing's rounded bottom turned the hidden end down, into sight)
    e_ = cl.unit(P[-1] - P[-9])
    path, q = resample(np.vstack([dia, P, P[-1] + e_ * np.linspace(0.006, 0.022, 4)[:, None]]), 0.0065)
    for k in range(140):
        c = (path[:-2] + path[2:]) / 2 - path[1:-1]
        path[1:-1] += (0.5 if k % 2 == 0 else -0.51) * c
    for _ in range(10):
        path[1:-1] = 0.5 * path[1:-1] + 0.25 * (path[2:] + path[:-2])
    nrm = []
    for p in path:
        loc, _, f, _ = bvh.find_nearest(Vector(p))
        nrm.append((N[T[f]] * bf.bary_of(G, T[f], np.array(loc))[:, None]).sum(0))
    nrm = np.array(nrm)
    for _ in range(14):
        nrm[1:-1] = 0.5 * nrm[1:-1] + 0.25 * (nrm[2:] + nrm[:-2])
    side = np.cross(nrm, np.gradient(path, axis=0))
    side /= np.linalg.norm(side, axis=1)[:, None]
    if side[int(np.argmax(path[:, 1]))][2] > 0:        # at the nape the cloth lies below the edge
        side = -side
    fall = 1 - sst(0.0, 0.045, q[-1] - q)             # her right band goes under the crossing one
    Lz = q[int(np.argmin(np.linalg.norm(path - dia[-1], axis=1)))]
    top = COLLAR_T * (1 - 1.3 * (1 - sst(0.0, 0.012, q[-1] - q))) + 0.0016 * (1 - sst(Lz, Lz + 0.05, q))
    prof = ((-0.0015, 0.0), (-0.0015, 1.0), (0.004, 1.12), (COLLAR_W * 0.5, 1.1), (COLLAR_W - 0.0015, 1.1), (COLLAR_W, 0.9), (COLLAR_W, -0.35))
    W = np.array([a for a, _ in prof])
    X = path[:, None, :] + side[:, None, :] * W[None, :, None]
    shear = 0.35 * W[None, :] * fall[:, None]
    X = X + cl.unit(path[-1] - path[-5]) * shear[:, :, None]
    off = np.array([[top[i] * h if h > 0 and top[i] > 0 else -0.0040 if top[i] <= 0 else (-0.0004 if h < 0 else 0.0002) for _, h in prof] for i in range(len(path))])
    uv = np.zeros(X.shape)
    uv[..., 0] = (q / 0.12)[:, None]
    uv[..., 1] = np.clip(W / COLLAR_W, 0.0, 1)[None, :]
    D = Band(J)
    D.grid(X, off, COLLAR, uv=uv, even=10)
    D.bind()
    n1 = D.last_n[D.runs[0][0][:, 1]]
    D.sign = 1.0 if (np.cross(n1, np.gradient(path, axis=0)) * side).sum() > 0 else -1.0
    D.width, D.shear = W, shear
    return D


def bow(car, p, n, size, W, mat, ends=(0.075, 0.060), w=0.008, free=CORD_FREE):
    """A small tied bow lying at p: two loops, a knot, two hanging ends (libre times free)."""
    n, loose = cl.unit(n), free
    down = np.array((0, 0, -1.0))
    down = cl.unit(down - n * (down @ n))
    x = np.cross(down, n)

    def add(P, r, m, cap=True, free=None):
        Vt, F, out = tube(P, r, m, cap)
        car.put(Vt, face_out([(f, mat) for f in F], Vt, out), np.tile(W, (len(Vt), 1)), nodes=rigid(car, p, len(Vt)), free=None if free is None else np.repeat(free * loose, m))
    for s in (1, -1):
        e = cl.unit(x * s + down * 0.42)
        f = np.cross(n, e)
        add(np.array([p + e * (size * 0.55 * (1 - math.cos(t))) + f * (size * 0.30 * math.sin(t) * math.sin(t / 2)) + n * (0.0035 + 0.0045 * math.sin(t / 2) + 0.0022 * math.sin(t))
                      for t in np.linspace(0, 2 * math.pi, 15)]), w * 0.24, 6, False)
        L = ends[0] if s > 0 else ends[1]
        t = np.linspace(0, 1, 9)
        add(np.array([p + x * (s * (0.004 + 0.022 * u)) + down * (L * u) + n * (0.005 + 0.004 * math.sin(2.4 * u)) for u in t]), lambda u: w * 0.24 * (1.0 + 0.35 * (u > 0.92)), 6, True, sst(0.12, 1.0, t))
    V, F = ico(p + n * 0.0060, w * 0.62, 2)
    car.put(V, face_out([(f, mat) for f in F], V, p + n * 0.0060), np.tile(W, (len(V), 1)), nodes=rigid(car, p, len(V)))


def beads(car, skin, J, D):
    """Wooden beads on a cord, each touching what is under it (skin, jacket or collar)."""
    P0 = skin.P0
    far = skin.Wb[:, [i for i, g in enumerate(skin.groups) if "Arm" in g or "Hand" in g or "Head" in g]].sum(1)
    T = [tuple(t) for t in skin.T[(far[skin.T] < 0.4).all(1)]] + [tuple(t + len(P0)) for t in J.cl.T]
    o = len(P0) + len(J.base[0])
    for q, _, _, _ in D.f:
        T += [(o + q[0], o + q[1], o + q[2]), (o + q[0], o + q[2], o + q[3])]

    def under():
        return BVHTree.FromPolygons([tuple(p) for p in np.vstack([car.L.last[0], J.last[0], D.place()])], T)
    bvh = under()
    pts = []
    for t in np.linspace(0, 2 * math.pi, 240, endpoint=False):      # round the base of the neck, lying on the collarbones
        f = (1 + math.cos(t)) / 2
        q = np.array((BEAD_RING[0] * math.sin(t), lerp(BEAD_RING[1], -BEAD_RING[1], f), lerp(BEAD_RING[2], BEAD_RING[3], f ** 1.2) + 0.030 * math.sin(t) ** 2))
        pts.append(np.array(bvh.find_nearest(Vector(q))[0]))
    pts = np.array(pts)
    r = VAR["bead"]
    for k in range(60):
        pts += (0.5 if k % 2 == 0 else -0.505) * ((np.roll(pts, 1, 0) + np.roll(pts, -1, 0)) / 2 - pts)

    C0, _ = resample(np.vstack([pts, pts[:1]]), 0.002)
    C0 = np.array([lift(bvh, p, r * 0.97) for p in C0])
    for _ in range(3):
        C0[1:-1] = 0.5 * C0[1:-1] + 0.25 * (C0[2:] + C0[:-2])
    seg = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C0, axis=0), axis=1))])
    L, big = seg[-1], VAR["big"]
    size = lambda i: r * (1.75 if i == 0 else 1.45 if i <= big // 2 else 1.0)      # noqa: E731
    pos, x, i = [], 0.0, 0        # distance along the string from the front centre, both ways
    while x < L / 2 - r * 0.4:
        pos.append((x, size(i)))
        x += size(i) + size(i + 1) + 0.0004
        i += 1
    cen = []
    for a, s in pos + [(L - a, s) for a, s in pos[:0:-1]]:
        p = lift(bvh, np.array([np.interp(a % L, seg, C0[:, k]) for k in range(3)]), s * 0.97)
        cen.append((a, p))
        Vb, F = ico(p, s, 2)
        W = nearest_w(skin, p[None, :])[0]
        car.knob(p, Vb, face_out([(f, WOOD) for f in F], Vb, p), W)
    car.cord = len(car.V)
    car.radii = [s * 0.97 for _, s in pos + pos[:0:-1]]
    car.under = under
    Vt, F, out = tube(np.array([p for _, p in cen] + [cen[0][1]]), 0.0016, 5, False)
    car.put(Vt, face_out([(f, CORD) for f in F], Vt, out), nearest_w(skin, Vt))
    print("cuentas: %d, collar de %.2f m" % (len(cen), L))


def over(X, P, T):
    """Height of every X over the surface P, T, and the surface's normal there."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(int(i) for i in t) for t in T])
    hit = [bvh.find_nearest(Vector(p))[:2] for p in X]
    N = np.array([tuple(n) for _, n in hit])
    return ((X - np.array([tuple(loc) for loc, _ in hit])) * N).sum(1), N


def clear_of(X, P, T, d):
    """X at least d over the surface P, T."""
    for _ in range(2):
        h, N = over(X, P, T)
        X = X + N * np.maximum(d - h, 0)[:, None]
    return X


class JacketSkirt(cj.Free):
    """The jacket's skirt: where a big bust brings the cord down it is shorter (it came down to the sash) and stands out less (a tent)."""
    grid = (8, 121)

    def place(self):
        V = super().place()
        A, B = V.reshape(*self.grid, 3), np.asarray(self.V).reshape(*self.grid, 3)
        v = np.linspace(0, 1, self.grid[0])[:, None]
        L = B[0, :, 2] - B[-1, :, 2]
        k = np.clip(1 - 0.80 * np.maximum(B[0, :, 2] - A[0, :, 2], 0) / L, 0.55, 1)
        out = (A - B)[:, :, :2]
        fwd = np.minimum(out[:, :, 1], 0) * (k < 1)      # (pinned at the cord, its hem keeps part of what the bust pushed it forwards)
        A[:, :, 1] -= fwd * 0.45 * sst(0.1, 1.0, v)
        A[:, :, 2] = A[0, :, 2] + (A[:, :, 2] - A[0, :, 2]) * k
        skin = self.L.skin      # as far over the skin as on the basis: several keys at once each took a part of that room (a heavy belly came out)
        if not hasattr(self, "room"):
            self.room = np.minimum(over(np.asarray(self.V), skin.P0, skin.T)[0], 0.012)
        return clear_of(A.reshape(-1, 3), self.L.shaped, skin.T, self.room)


def arm_binding(J):
    """An even piping on the armholes (the neckline has its band, the hem its cord)."""
    E = cj.edging(J, 0.0072, HEM, t=0.0022)
    E.loops = [run for run in E.loops if abs(np.mean([(E.G0[E.tri[i]] * E.bary[i][:, None]).sum(0)[0] for i in run])) > 0.06]
    ok = {int(i) for run in E.loops for i in run}
    E.f = [f for f in E.f if E.v[f[0][0]][0] in ok]
    used = sorted({k for f in E.f for k in f[0]})
    mp = {k: i for i, k in enumerate(used)}
    E.v = [E.v[k] for k in used]
    E.f = [(tuple(mp[k] for k in q), m, tuple(mp[k] for k in ref), s) for q, m, ref, s in E.f]
    return E


def chest(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    J = cj.layer(skin, C, cut_jacket(C), 0.0036, NP, torso=True, seams=(C.side,), trim=0.0, mats=(JACKET, SEAM), extra=jacket_folds)
    J.wall_mat = JACKET
    D, E = collar(J), arm_binding(J)
    decos, cars = [D, E], []
    car, car2 = Car(ghost, skin.warm < 0.6), BeadCar(ghost, skin.warm < 0.6)
    if CHEST_PARTS["cord"]:
        S = cj.Edge(J)
        S.loops = []
        c = np.array([0.0, -C.M["hipf"], Z_CORD])
        for dz, tl in ((0.0048, 0.022), (-0.0044, -0.012)):
            for run, closed in S.ring(c + (0, 0, dz), cl.unit((tl, 0.02, 1)), n=96):
                S.loops.append(np.array(run))
                S.strap(run, len(run) > 88, 0.0084, CORD, t=0.0054 + 0.0008 * (dz > 0))
        Pa = np.array([(S.G0[t] * b[:, None]).sum(0) for t, b in zip(S.tri, S.bary)])
        i = int(np.argmin(np.abs(np.arctan2(Pa[:, 0], -Pa[:, 1]) + 0.50)))
        n0 = (J.base[1][S.tri[i]] * S.bary[i][:, None]).sum(0)
        car.clear = 0.0035
        bow(car, Pa[i] + n0 * 0.0048, n0, 0.030, nearest_w(skin, Pa[i][None, :])[0], CORD, (0.056, 0.046))
        decos.append(S)
        cars.append(car)
    if CHEST_PARTS["beads"]:
        beads(car2, skin, J, D)
        cars.append(car2)
    if CHEST_PARTS["skirt"]:
        # the jacket's skirt: hangs open from the cord
        hm = cj.hang_map(C, skin, Z_CORD + 0.002, Z_CORD - 0.16, J, dz=0.006)
        t0, gap = -0.34, 0.10

        def hem(t):
            u = math.remainder(t - t0, 2 * math.pi)
            return Z_CORD - 0.066 - 0.034 * (1 - math.cos(t)) / 2 - 0.020 * math.exp(-(abs(u) / 0.35) ** 2)
        F = cj.sheet(C, skin, J, hm, dict(span=lambda v: (t0 + 0.03 + gap * v, t0 + 2 * math.pi - 0.03 - gap * v), top=Z_CORD - 0.0035, hem=hem, nu=121, nv=8, ease=(-0.0004, 0.0070),
                                          flare=0.26, folds=(13, 0.0), mats=(JACKET, HEM), band=(1, 1), hold=0.010))
        F.__class__ = JacketSkirt
        Wb, down = cl.nearest_weights(skin, skin.P0, F.V), sst(0.0, 0.20, np.repeat(np.linspace(0, 1, 8), 121))[:, None]
        F.W = lambda A: A * (1 - down) + Wb * down      # (the cord's all the way down: a turned waist came out through it)
        v, u = np.repeat(np.linspace(0, 1, 8), 121), np.tile(np.linspace(0, 1, 121), 8)
        n = F.V - np.array((0, -C.M["hipf"], 0))
        n[:, 2] = 0
        F.V = F.V + n / np.linalg.norm(n, axis=1)[:, None] * (0.0085 * sst(0.10, 0.9, v) * (0.5 + 0.5 * np.sin(2 * math.pi * 11 * u + 1.2 * np.sin(17 * u))))[:, None]
        decos.append(F)
    return piece("chest", body, rig, skin, [J, ghost], decos + [c.bind() for c in cars], keys)


# ------------------------------------------------------------------ wraps

def rings(skin, T, st, ax, u, v, nphi):
    """Hull radius of the sections of the triangles T at the stations st across ax, by angle in (u, v)."""
    ph = np.linspace(-math.pi, math.pi, nphi, endpoint=False)
    dirs = np.stack([np.cos(ph), np.sin(ph)], 1)
    nn = np.linspace(0, 2 * math.pi, 180, endpoint=False)
    nor = np.stack([np.cos(nn), np.sin(nn)], 1)
    ctr, R = [], []
    for o in st:
        Q = gu.cut_points(skin.P0, T, o, ax) - o
        Q = np.stack([Q @ u, Q @ v], 1)
        c = (Q.min(0) + Q.max(0)) / 2
        ctr.append(o + u * c[0] + v * c[1])
        R.append(gu.hull_r(Q - c, dirs, nor))
    return np.array(ctr), np.array(R), ph


def along(st, A, s):
    f = np.interp(min(max(s, st[0]), st[-1]), st, np.arange(len(st)))
    k = min(int(f), len(st) - 2)
    return A[k] * (1 - f + k) + A[k + 1] * (f - k)


def helix(st, ctr, R, ph, u, v, turns, width, pitch, t, seed, n=30, sgn=1, lift=0.0007):
    """A bandage wound along the stations (s metres): every turn lies over the one before, with its edge's thickness."""
    r = np.random.default_rng(seed)
    wob, tilt = r.normal(0, 0.0011, int(turns) + 3), r.normal(0, 0.0016, int(turns) + 3)
    m = int(turns * n) + 1
    prof = ((0.0, 0.2), (0.0, 2.6), (0.09, 2.85), (0.45, 2.4), (0.60, 1.35), (1.0, 0.4))
    G, N = np.zeros((m, len(prof), 3)), np.zeros((m, len(prof), 3))
    nphi = len(ph)
    for i in range(m):
        k = i / n
        a = 2 * math.pi * k * sgn
        j = int(k)
        w0 = lerp(wob[j], wob[j + 1], k - j) + tilt[j] * math.sin(a) * 0.5
        pa = (a + math.pi) % (2 * math.pi) / (2 * math.pi) * nphi
        p0 = int(pa) % nphi
        d = u * math.cos(a) + v * math.sin(a)
        for q, (x, h) in enumerate(prof):
            s = pitch * k + width * x + (w0 if x < 0.5 else 0)
            rr = along(st, R, s)
            G[i, q] = along(st, ctr, s) + d * (rr[p0] * (1 - pa % 1) + rr[(p0 + 1) % nphi] * (pa % 1) + lift + t * h)
            N[i, q] = d
    return G, N


def ring_band(st, ctr, R, ph, u, v, s0, width, lift, t):
    """One closed turn of bandage or strap: grid (angles + 1 x 5), edges with thickness."""
    prof = ((0.0, -1.2), (0.0, 1.0), (0.5, 1.15), (1.0, 1.0), (1.0, -1.2))
    nphi = len(ph)
    G, N = np.zeros((nphi + 1, len(prof), 3)), np.zeros((nphi + 1, len(prof), 3))
    for q, (x, h) in enumerate(prof):
        c, rr = along(st, ctr, s0 + width * x), along(st, R, s0 + width * x)
        for i in range(nphi + 1):
            d = u * math.cos(ph[i % nphi]) + v * math.sin(ph[i % nphi])
            G[i, q], N[i, q] = c + d * (rr[i % nphi] + lift + t * h), d
    return G, N


def arms(C, body, rig, skin, keys):
    ghost = gu.Ghost(skin)
    Bo = {n: np.array(rig.data.bones["Left" + n].head_local) for n in ("LowerArm", "Hand", "MiddleProximal", "ThumbProximal", "ThumbIntermediate", "ThumbDistal", "IndexProximal", "LittleProximal")}
    print("mano:", {k: np.round(v, 3).tolist() for k, v in Bo.items()})
    sumw = lambda *ks: skin.Wb[:, [i for i, g in enumerate(skin.groups) if any(k in g for k in ks)]].sum(1)      # noqa: E731
    thumb, armw = sumw("Thumb"), sumw("Arm", "Hand", "Index", "Middle", "Ring", "Little")
    P0 = skin.P0
    car = Car(ghost, skin.warm > 0.4)
    car.rounds = 1
    xk = max(Bo["IndexProximal"][0], Bo["MiddleProximal"][0]) + 0.004       # past the knuckles
    xe = Bo["LowerArm"][0] + 0.030
    nphi = 48
    for side in (1, -1):
        on = P0[:, 0] * side > 0
        T = skin.T[on[skin.T].all(1) & (armw[skin.T] > 0.4).all(1) & (thumb[skin.T] < 0.45).all(1)]
        xs = np.arange(xk + 0.008, xe - 0.014, -0.004)      # from the knuckles to the elbow
        ctr, R, ph = rings(skin, T, [np.array((x * side, Bo["Hand"][1], Bo["Hand"][2])) for x in xs], X_AX, Y_AX, Z_AX, nphi)
        for _ in range(3):
            R[1:-1] = 0.5 * R[1:-1] + 0.25 * (R[2:] + R[:-2])
            ctr[1:-1] = 0.5 * ctr[1:-1] + 0.25 * (ctr[2:] + ctr[:-2])
        st = xs[0] - xs
        W_, PT, LEN = 0.030, 0.0175, xs[0] - xe
        grids = []
        G, N = helix(st, ctr, R, ph, Y_AX, Z_AX, (LEN - W_ * 0.75 - 0.006) / PT, W_, PT, 0.0011, 5 + (side < 0), n=22, sgn=side)
        G = G + X_AX * 0
        grids.append((G, N, W_))
        # a closed turn at the knuckles and one at the elbow: the spiral's ends leave no notch
        for s_, w_, l_ in ((0.004, 0.018, 0.0010), (LEN - 0.020, 0.021, 0.0030)):
            grids.append(ring_band(st, ctr, R, ph, Y_AX, Z_AX, s_, w_, l_, 0.0011) + (w_,))
        # the thumb, to its first joint
        a, e = Bo["ThumbProximal"] * (side, 1, 1), Bo["ThumbDistal"] * (side, 1, 1)
        ax, ln = cl.unit(e - a), np.linalg.norm(e - a)
        uu = cl.unit(np.cross(ax, Z_AX))
        vv = np.cross(uu, ax)
        Tt = skin.T[on[skin.T].all(1) & (thumb[skin.T] > 0.16).all(1)]
        ss = np.linspace(1.0, 0.24, 16) * ln
        ct, Rt, pht = rings(skin, Tt, [a + ax * x for x in ss], ax, uu, vv, 24)
        for _ in range(2):
            Rt[1:-1] = 0.5 * Rt[1:-1] + 0.25 * (Rt[2:] + Rt[:-2])
        sr = ss[0] - ss
        grids.append(helix(sr, ct, Rt, pht, uu, vv, max((sr[-1] - 0.011) / 0.0085, 2.0), 0.0130, 0.0085, 0.0009, 11, n=14, sgn=side) + (0.013,))
        grids.append(ring_band(sr, ct, Rt, pht, uu, vv, 0.0, 0.009, 0.0005, 0.0009) + (0.009,))
        # a turn over the root of the thumb
        Tr = skin.T[on[skin.T].all(1) & (armw[skin.T] + thumb[skin.T] > 0.4).all(1)]
        for x0, lf in ((0.017, 0.0030), (-0.004, 0.0040)):
            xr = np.linspace(Bo["ThumbProximal"][0] + x0, Bo["ThumbProximal"][0] + x0 + 0.022, 6)
            cr, Rr, pr = rings(skin, Tr, [np.array((x * side, Bo["Hand"][1], Bo["Hand"][2])) for x in xr], X_AX, Y_AX, Z_AX, 40)
            grids.append(ring_band(xr - xr[0], cr, Rr, pr, Y_AX, Z_AX, 0.0, 0.022, lf, 0.0011) + (0.022,))
        # a turn from the web of the thumb across the back of the hand to the wrist
        for yaw, lf in ((0.62, 0.0046),):
            o = np.array((lerp(Bo["Hand"][0], xk, 0.50) * side, Bo["Hand"][1], Bo["Hand"][2]))
            nn = np.array((math.cos(yaw) * side, math.sin(yaw), 0))
            un = cl.unit(np.cross(Z_AX, nn))
            cc, Rr, p8 = rings(skin, T, [o + nn * d for d in np.linspace(-0.011, 0.011, 5)], nn, un, Z_AX, 40)
            grids.append(ring_band(np.linspace(0, 0.022, 5), cc, Rr, p8, un, Z_AX, 0.0, 0.022, lf, 0.0011) + (0.022,))
        for G, N, wd in grids:
            nu, nv = G.shape[:2]
            V = G.reshape(-1, 3)
            uv = np.zeros((nu, nv, 3))
            uv[..., 0] = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[:, 1], axis=0), axis=1))])[:, None]
            uv[..., 1] = np.linspace(0, wd, nv)[None, :]
            car.put(V, face_out(grid_faces(nu, nv, WRAP), V, N.reshape(-1, 3)), nearest_w(skin, V, side), uv=uv.reshape(-1, 3))
        # under the turns, the hand from the wrist to the knuckles and the thumb's first bone in the same cloth: the skin's own faces, a little
        # out (its weights: it closes in a fist). Between the turns the web, the ball of the thumb and, in a fist, the knuckles showed
        t_, x_ = ((P0 - a) @ ax) / ln, P0[:, 0] * side
        web = on & (armw + thumb > 0.5) & (x_ < xk + 0.002) & (x_ > Bo["ThumbProximal"][0] - 0.030) & ((thumb < 0.5) | (t_ < 0.62))
        Tw = skin.T[web[skin.T].all(1)]
        ids, inv = np.unique(Tw, return_inverse=True)
        Nw = bf.vnormals(P0, skin.T)[ids]
        Vw = P0[ids] + Nw / np.linalg.norm(Nw, axis=1)[:, None] * 0.0010
        uvw = np.column_stack([Vw[:, 0], Vw[:, 1], np.zeros(len(Vw))])
        car.put(Vw, [(tuple(int(i) for i in q), WRAP) for q in inv.reshape(-1, 3)], skin.Wb[ids], uv=uvw)
        print("membrana del pulgar: %d triangulos" % len(Tw))
        # the loose end at the elbow: a knot and two ends
        d = cl.unit(np.array((0, 0.75, 0.66)))
        k = int(((math.atan2(d[2], d[1]) + math.pi) / (2 * math.pi)) * nphi) % nphi
        s_ = LEN - 0.010
        p = along(st, ctr, s_) + d * (along(st, R, s_)[k] + 0.0042)
        Wp = nearest_w(skin, p[None, :], side)[0]
        V, F = ico(p + d * 0.001, 0.0066, 2)
        V = p + (V - p) * np.array((1.25, 0.9, 0.9))
        car.put(V, face_out([(q, WRAP) for q in F], V, p + d * 0.001), np.tile(Wp, (len(V), 1)), nodes=rigid(car, p, len(V)))
        for sp, L in ((0.28, 0.095), (-0.22, 0.070)):
            t = np.linspace(0, 1, 9)
            x = X_AX * side
            wdir = np.cross(d, x)
            mid = np.array([p + x * (L * q) + wdir * (sp * L * q) + d * (0.0020 + 0.0045 * math.sin(3 * q)) for q in t])
            V = np.stack([mid + wdir * e_ * 0.0085 * (0.45 + 0.55 * sst(0, 0.25, t))[:, None] + d * 0.0014 * abs(e_) for e_ in (-1, 0, 1)], 1)
            V[-1, 1] -= x * 0.008
            uv = np.zeros((9, 3, 3))
            uv[..., 0], uv[..., 1] = (t * L)[:, None], np.array((0, 0.0085, 0.017))[None, :]
            car.put(V.reshape(-1, 3), face_out(grid_faces(9, 3, WRAP), V.reshape(-1, 3), np.tile(d, (27, 1))), np.tile(Wp, (27, 1)), nodes=rigid(car, p, 27), free=np.repeat(sst(0.1, 1.0, t), 3), uv=uv.reshape(-1, 3))
    return piece("arms", body, rig, skin, [ghost], [car.bind()], keys)


# ------------------------------------------------------------------ trousers and sash

TIE = (0.196, 0.160)      # m: the tie on the shin (top, bottom of the bound part)
RAD = ((0.80, 0.106), (0.62, 0.112), (0.46, 0.118), (0.34, 0.119), (0.275, 0.108), (0.235, 0.086))


TROUSER = {}


def trousers(C, skin):
    """Both legs as one tube mesh joined at a dropped crotch, pleated under the sash, wide, gathered on the shin; then settled as
    cloth on the skin. Returns V, faces, side of every vertex, uv (u, v, period)."""
    M, B = C.M, C.B
    top, zc = M["crotch"] + SASH_H[1] - 0.018, M["crotch"] - 0.036
    none = types.SimpleNamespace(base=(np.zeros((0, 3)),), cl=types.SimpleNamespace(T=np.zeros((0, 3), int)))
    ax, zs, ts, R = cj.hang_map(C, skin, top, zc - 0.02, none)
    m, k, npel = 48, 13, 8
    V, side, uv, pin, F, pel = [], [], [], [], [], {}
    for i in range(npel):
        z = lerp(top, zc, i / (npel - 1))
        d = top - z
        for j in range(2 * m):
            t = math.pi * j / m
            t = t if j <= m else t - 2 * math.pi
            r = np.interp(t, ts, R[np.argmin(np.abs(zs - z))], period=2 * math.pi)
            r += 0.0030 + 0.020 * sst(0.045, 0.17, d) * (0.6 + 0.4 * abs(math.sin(t))) + 0.0075 * sst(0.02, 0.10, d) * (0.5 + 0.5 * math.cos(15 * t)) * (0.55 + 0.45 * math.cos(t))
            pel[i, j] = len(V)
            V.append((ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z))
            side.append(0 if j in (0, m) else (1 if j < m else -1))
            uv.append((j / (2 * m), z, 1.0))
            pin.append(1 - sst(0.05, 0.11, d))
    for i in range(npel - 1):
        for j in range(2 * m):
            jj = (j + 1) % (2 * m)
            F.append((pel[i, j], pel[i, jj], pel[i + 1, jj], pel[i + 1, j]))
    TROUSER["pelvis"] = len(F)
    fr, bk = np.array(V[pel[npel - 1, 0]]), np.array(V[pel[npel - 1, m]])
    cro = []
    for c in range(1, k):
        cro.append(len(V))
        V.append((0.0, (bk + (fr - bk) * c / k)[1], zc - 0.010 * math.sin(math.pi * c / k)))
        side.append(0)
        uv.append((0.5 + 0.25 * c / k, zc, 0.75))
        pin.append(0.0)
    zrow = np.concatenate([np.linspace(zc, 0.30, 20)[1:], np.linspace(0.30, TIE[0] + 0.006, 14)[1:], [TIE[0], (TIE[0] + TIE[1]) / 2, TIE[1], TIE[1] - 0.012, TIE[1] - 0.026, TIE[1] - 0.034]])
    nor = np.linspace(0, 2 * math.pi, 180, endpoint=False)
    N2 = np.stack([np.sin(nor), -np.cos(nor)], 1)
    for s in (1, -1):
        ring = [pel[npel - 1, j if s > 0 else (2 * m - j) % (2 * m)] for j in range(m + 1)] + cro
        n = len(ring)
        D0 = np.array([V[q] for q in ring])
        c0 = np.array((B["UpperLeg"][0] * s, D0[:, 1].mean()))
        th = np.arctan2(D0[:, 0] - c0[0], -(D0[:, 1] - c0[1]))
        U2 = np.stack([np.sin(th), -np.cos(th)], 1)
        Tl = skin.T[(skin.P0[skin.T][:, :, 0] * s > 0).all(1) & (skin.wleg[skin.T] > 0.5).all(1)]
        prev, hem = ring, None

        def row(P, z, pw):
            nonlocal prev
            cur = list(range(len(V), len(V) + n))
            V.extend((a, b, zz) for (a, b), zz in zip(P, np.broadcast_to(z, n)))
            side.extend([s] * n)
            uv.extend(((0.5 - s * 0.5) + s * (q / (2 * m) if q <= m else 0.5 + 0.25 * (q - m) / k), float(zz), 0.75) for q, zz in enumerate(np.broadcast_to(z, n)))
            pin.extend([pw] * n)
            F.extend((prev[q], prev[(q + 1) % n], cur[(q + 1) % n], cur[q]) for q in range(n))
            prev = cur
        for z in zrow:
            a, b = ("UpperLeg", "LowerLeg") if z > B["LowerLeg"][2] else ("LowerLeg", "Foot")
            c = lerp(B[a], B[b], (B[a][2] - z) / (B[a][2] - B[b][2]))
            c = lerp(c0, np.array((c[0] * s, c[1])), sst(zc, zc - 0.20, z))
            skinr = gu.hull_r(gu.cut_points(skin.P0, Tl, np.array((0, 0, z)), Z_AX)[:, :2] - c, U2, N2)
            if z > TIE[0] + 0.001:
                near = 1 - sst(TIE[0], TIE[0] + 0.085, z)
                rr = lerp(np.interp(z, [q for q, _ in RAD][::-1], [q for _, q in RAD][::-1]) * np.ones(n), skinr + 0.022, near ** 1.5)
                fold = 0.006 * np.sin(6 * th + 0.8 * s) * sst(zc, 0.55, z) * (1 - near) + 0.0075 * near * np.sin(11 * th)
            else:
                x = max(0.0, (TIE[1] - z) / 0.034)
                rr, fold = skinr + 0.0050 + 0.014 * x, (0.0012 + 0.0055 * x) * np.sin(11 * th)
            r = np.maximum(rr + fold, skinr + 0.004)
            w = sst(zc, zc - 0.26, z)
            p = D0[:, :2] * (1 - w) + (c + U2 * r[:, None]) * w + U2 * (0.010 * math.sin(math.pi * w))
            p[:, 0] = s * np.maximum(p[:, 0] * s, 0.0006)
            before, hem = hem if z < zrow[0] - 1e-9 else p, p
            row(p, z + (0.0035 * np.sin(11 * th + 1.0) * x if z < TIE[1] else 0.0), 1.0 - sst(TIE[0] + 0.004, TIE[0] + 0.020, z))
        for P_, z_ in ((hem, zrow[-1] + 0.0006 + 0.0035 * np.sin(11 * th + 1.0)), (before, zrow[-2])):      # the cuff turned in
            row(P_ - (P_ - c) / np.linalg.norm(P_ - c, axis=1)[:, None] * 0.0026, z_, 1.0)
    TROUSER["leg"] = (len(F) - TROUSER["pelvis"]) // 2
    V, side, pin = np.array(V), np.array(side), np.array(pin)
    return settle(skin, V, F, pin, side, zc), F, side, uv


def settle(skin, V0, F, pin, side, zc):
    """Blender cloth on the bare skin (T pose): the slack cloth sags over the tie and hangs from the hips."""
    sc = bpy.context.scene
    sc.render.fps, sc.render.fps_base = 24, 1.0
    obs = []

    def mesh(name, P, T):
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(p) for p in P], [], [tuple(int(i) for i in t) for t in T])
        o = bpy.data.objects.new(name, me)
        sc.collection.objects.link(o)
        obs.append(o)
        return o
    u = skin.T[(skin.warm[skin.T] < 0.5).all(1)]
    b = mesh("_col", skin.P0, u)
    b.modifiers.new("Collision", "COLLISION")
    b.collision.thickness_outer = 0.003
    c = mesh("_tela", V0, F)
    slack = sst(0.55, 0.80, V0[:, 2])
    slack = (1 - slack) * (0.55 + 0.45 * (1 - sst(0.30, 0.50, V0[:, 2]))) * (1 - pin)
    for name, w in (("pin", pin), ("slack", slack)):
        g = c.vertex_groups.new(name=name)
        for i in np.where(w > 1e-3)[0]:
            g.add([int(i)], float(w[i]), "REPLACE")
    m = c.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = 8, 0.25, 2.0
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = 18
    s.bending_stiffness = 1.2
    s.vertex_group_mass, s.pin_stiffness = "pin", 1.0
    s.vertex_group_shrink, s.shrink_min, s.shrink_max = "slack", 0.0, -0.085
    m.collision_settings.distance_min = 0.004
    m.collision_settings.use_self_collision = False
    m.point_cache.frame_start, m.point_cache.frame_end = 1, 40
    for f in range(1, 41):
        sc.frame_set(f)
    e = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([v.co for v in e.to_mesh().vertices])
    e.to_mesh_clear()
    for o in obs:
        bpy.data.objects.remove(o)
    sc.frame_set(1)
    assert np.isfinite(X).all()
    print("tela del pantalon: se movio p50 %.1f p95 %.1f max %.1f mm" % tuple(np.percentile(np.linalg.norm(X - V0, axis=1), (50, 95, 100)) * 1000))
    a, b_, deg = graph(F, len(X))
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in u])
    leg = side != 0
    for _ in range(3):
        for sg in (0.5, -0.52):
            mean = np.stack([np.bincount(a, X[b_, k], len(X)) for k in range(3)], 1) / deg
            X = X + sg * (1 - pin)[:, None] * (mean - X)
        for i, p in enumerate(X):
            loc, n, _, _ = bvh.find_nearest(Vector(p))
            h = (Vector(p) - loc) @ n
            if h < 0.0035:
                X[i] = p + np.array(n) * (0.0035 - h)
        lim = 0.0006 * sst(0.0, 0.02, zc - X[:, 2])
        X[leg, 0] = (side * np.maximum(X[:, 0] * side, lim))[leg]
        X[~leg, 0] = 0.0
    X = X + drapes(X, side)
    soft = (sst(TIE[0] - 0.002, TIE[0] + 0.010, X[:, 2]) * (1 - sst(0.30, 0.36, X[:, 2])))[:, None]
    for k in range(10):
        X = X + (0.5 if k % 2 == 0 else -0.45) * soft * (np.stack([np.bincount(a, X[b_, c], len(X)) for c in range(3)], 1) / deg - X)
    return X


def drapes(X, side):
    """Folds of the hanging cloth, over the simulated shape: long ones down each leg, gathers over the tie."""
    r = random.Random(11)
    D = np.zeros_like(X)
    for s in (1, -1):
        on = (side == s) & (X[:, 2] > TIE[0] - 0.001)
        z = X[on, 2]
        c = np.stack([s * np.interp(z, [0.1, 0.58, 0.92], [0.062, 0.066, 0.083]), np.interp(z, [0.1, 0.58, 0.92], [0.07, 0.045, 0.027])], 1)
        d = X[on, :2] - c
        th = np.arctan2(s * d[:, 0], -d[:, 1])      # 0 front, + outwards
        d /= np.linalg.norm(d, axis=1)[:, None]
        a = np.zeros(len(z))
        for t0, tw, w, h, z0, z1 in ((0.18, 0.25, 0.10, 0.013, 0.25, 0.84), (0.62, -0.35, 0.12, 0.012, 0.22, 0.70), (1.10, 0.45, 0.13, 0.013, 0.24, 0.78), (1.62, -0.30, 0.13, 0.012, 0.26, 0.62),
                                     (2.15, 0.35, 0.12, 0.013, 0.22, 0.80), (2.70, -0.20, 0.11, 0.011, 0.24, 0.74), (-0.35, 0.30, 0.10, 0.009, 0.22, 0.55), (0.40, 0.10, 0.08, 0.009, 0.20, 0.42),
                                     (1.36, 0.2, 0.09, 0.009, 0.20, 0.40), (1.90, -0.1, 0.09, 0.009, 0.20, 0.42), (0.86, 0.0, 0.08, 0.008, 0.20, 0.38)):
            t0, z0 = t0 + r.uniform(-0.06, 0.06), z0 + r.uniform(-0.01, 0.03)
            u = np.clip((z - z0) / (z1 - z0), 0, 1)
            x = np.abs(np.remainder(th - t0 - tw * (u - 0.4) + math.pi, 2 * math.pi) - math.pi)
            a += h * np.sin(math.pi * u) ** 0.7 * np.exp(-(x / (w * (1.25 - 0.5 * u))) ** 2)
        near = 1 - sst(TIE[0] + 0.005, TIE[0] + 0.090, z)
        a += 0.0075 * near * sst(TIE[0], TIE[0] + 0.014, z) * (np.cos(13 * th + 1.5 * np.sin(2 * th)) ** 2 * 2 - 0.8)
        D[on, :2] = d * (a * sst(0.004, 0.03, s * X[on, 0]))[:, None]      # the two legs meet at the middle
    return D


def trouser_parts(F):
    """Pelvis, left leg, right leg: runs of quads in the order trousers() makes them."""
    a, b = TROUSER["pelvis"], TROUSER["leg"]
    return F[:a], F[a:a + b], F[a + b:]


def graph(F, n):
    E = np.array(sorted({(min(a, c), max(a, c)) for q in F for a, c in zip(q, q[1:] + q[:1])}))
    a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
    return a, b, np.bincount(a, minlength=n)[:, None]


def trouser_weights(C, skin, V, F, side):
    """The skin's, each leg on its own side, feet to the shin, evened (the cloth bends wider than the limb)."""
    G = skin.groups
    W = cl.nearest_weights(skin, skin.P0, V)
    for i, g in enumerate(G):
        for mine, other, s in (("Left", "Right", 1), ("Right", "Left", -1)):
            if g.startswith(other) and "Leg" in g:
                W[side == s, G.index(mine + g[len(other):])] += W[side == s, i]
                W[side == s, i] = 0
    for i, g in enumerate(G):
        if "Foot" in g or "Toe" in g:
            W[:, G.index(g.split("Foot")[0].split("Toe")[0] + "LowerLeg")] += W[:, i]
            W[:, i] = 0
        elif not ("Leg" in g or g in ("Hips", "Spine", "Chest")):
            W[:, G.index("Hips")] += W[:, i]
            W[:, i] = 0
    l, r = G.index("LeftUpperLeg"), G.index("RightUpperLeg")      # the centre seam belongs to both thighs alike
    W[side == 0, l] = W[side == 0, r] = (W[side == 0, l] + W[side == 0, r]) / 2
    a, b, deg = graph(F, len(V))
    tight = sst(C.M["crotch"] + SASH_H[0], C.M["crotch"] + SASH_H[0] + 0.03, V[:, 2])[:, None]
    Ws = W.copy()
    for _ in range(26):
        Ws = 0.5 * Ws + 0.5 * np.stack([np.bincount(a, Ws[b, k], len(V)) for k in range(W.shape[1])], 1) / deg
    W = W * tight + Ws * (1 - tight)
    return W / W.sum(1)[:, None]


def cut_sash(C):
    z0, z1 = C.M["crotch"] + SASH_H[0], C.M["crotch"] + SASH_H[1]

    def d(P, w):
        t = np.arctan2(P[:, 0], -(P[:, 1] + C.M["hipf"]))
        n = 0.016 * np.exp(-((t - KNOT) / 0.20) ** 2)
        return cl.no_limbs(np.minimum(z1 - n - P[:, 2], P[:, 2] - z0 - 0.15 * n), w)
    return d


def sash_lines(C):
    """The turns of the sash: three slanted edges that gather at the knot."""
    zm, h = C.M["crotch"] + (SASH_H[0] + SASH_H[1]) / 2, SASH_H[1] - SASH_H[0]

    def line(x):
        def fn(G):
            t = np.arctan2(G[:, 0], -(G[:, 1] + C.M["hipf"]))
            sq = 1 - 0.36 * np.exp(-((t - KNOT) / 0.26) ** 2)
            return G[:, 2] - zm - h * sq * x - 0.0085 * np.sin(t - KNOT) * (1 if abs(x) < 0.2 else 0.6) - 0.0022 * np.sin(3 * t + 9 * x)
        return fn
    return [line(x) for x in (-0.24, 0.02, 0.27)]


def legs(C, body, rig, skin, keys):
    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)
    lines = sash_lines(C)

    def turns(G):        # every turn stands out at its lower edge, over the one below
        low = np.full(len(G), 0.030)
        for q in (fn(G) for fn in lines):
            low = np.where((q >= 0) & (q < low), q, low)
        t = np.arctan2(G[:, 0], -(G[:, 1] + M["hipf"]))
        return 0.0066 * np.exp(-low / 0.011) + 0.0010 * np.sin(5 * t + 40 * G[:, 2]) ** 2
    sh = cj.layer(skin, C, cut_sash(C), 0.0112, NP, torso=True, split=False, seams=lines, trim=0, mats=(SASH, SASH), extra=turns)
    sh.wall_mat = SASH
    V, F, side, uv = trousers(C, skin)
    bs = BVHTree.FromPolygons([tuple(p) for p in sh.base[0]], [tuple(t) for t in sh.cl.T])      # their top stays inside the sash
    z0 = M["crotch"] + SASH_H[0]
    for i in np.where(V[:, 2] > z0 - 0.035)[0]:
        d = np.array((V[i, 0], V[i, 1] + M["hipf"], 0))
        d /= np.linalg.norm(d)
        h = bs.ray_cast(Vector((0, -M["hipf"], max(V[i, 2], z0 + 0.004))), Vector(d), 0.4)
        if h[0] is not None:
            lim = math.hypot(h[0].x, h[0].y + M["hipf"]) - 0.0080 + 0.35 * max(0.0, z0 - 0.003 - V[i, 2])
            over = math.hypot(V[i, 0], V[i, 1] + M["hipf"]) - lim
            if over > 0:
                V[i] -= d * over
    car = Car(ghost, skin.warm < 0.5)
    car.rounds, car.clear = 24, 0.0034
    cen = np.stack([side * np.interp(V[:, 2], [0.1, 0.58, 0.92], [C.B["Foot"][0], C.B["LowerLeg"][0], 0.03]), np.full(len(V), 0.03), V[:, 2]], 1)
    Fp = []
    for group in trouser_parts(F):      # each part is wound one way: turned whole (face by face the undersides of the folds came out inside out)
        n = np.array([np.cross(V[q[1]] - V[q[0]], V[q[3]] - V[q[0]]) for q in group])
        out = np.array([(V - cen)[list(q)].mean(0) for q in group])
        Fp += [(q if (n * out).sum() > 0 else q[::-1], PANTS) for q in group]
    Wt = trouser_weights(C, skin, V, F, side)
    car.put(V, Fp, Wt, uv=uv)
    ties(car, skin, C)
    D = Deco(sh)
    zk = M["crotch"] + (SASH_H[0] + SASH_H[1]) / 2
    run = max(D.ring(np.array((0, -M["hipf"], zk)), (0, 0, 1), KNOT - 0.12, KNOT + 0.12, 9), key=lambda q: len(q[0]))[0]
    i = run[len(run) // 2]
    p = (D.G0[D.tri[i]] * D.bary[i][:, None]).sum(0)
    knot(car, p, cl.unit(np.array((p[0], p[1] + M["hipf"], 0))), nearest_w(skin, p[None, :])[0], sh.base[0], sh.cl.T, np.array((0.0, -M["hipf"], 0.0)))
    # what the ends hang over
    Vu = np.vstack([V, sh.base[0]])
    Tu = [t for q in F for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))] + [tuple(t + len(V)) for t in sh.cl.T]
    hm = cj.hang_map(C, skin, zk - 0.012, 0.36, types.SimpleNamespace(base=(Vu,), cl=types.SimpleNamespace(T=np.array(Tu))))
    kd = KDTree(len(V))
    for i, q in enumerate(V):
        kd.insert(q, i)
    kd.balance()
    for dt, L, wd, lf, lean in (
            (0.02, VAR["tails"][0], 0.104, 0.019, VAR["lean"][0]), (-0.10, VAR["tails"][1], 0.104, 0.003, VAR["lean"][1])):
        f = tail(C, skin, sh, hm, KNOT + dt, zk - 0.012, L, wd, lf, lean)
        near = [kd.find(q)[1] for q in f.V]      # an end goes where the trousers under it go, in every pose and body shape
        W = Wt[near].copy()
        for i, g in enumerate(skin.groups):      # both ends hang on her left thigh (half on each, guard tore the cloth)
            if g.startswith("Right"):
                W[:, skin.groups.index("Left" + g[5:])] += W[:, i]
                W[:, i] = 0
        hip = sst(M["crotch"] + SASH_H[0] - 0.05, M["crotch"] + SASH_H[0], f.V[:, 2])[:, None]
        W = W * (1 - hip) + np.array([1.0 if g == "Hips" else 0.0 for g in skin.groups])[None, :] * hip
        W = W * TAIL_THIGH      # (on the thigh alone a running knee threw them up over the chest)
        W[:, skin.groups.index("Hips")] += 1 - TAIL_THIGH
        out = f.V + np.array((0, M["hipf"], 0))
        out[:, 2] = 0
        car.put(f.V, face_out([(q, TAIL) for q, _, _, _ in f.f], f.V, out), W, nodes=near, free=f.free, uv=f.uv)
    return piece("legs", body, rig, skin, [sh, ghost], [car.bind()], keys)


def tail(C, skin, layer, hm, t, top, L, wd, lift, lean):
    """One hanging end of the sash: narrow and gathered under the knot, opening downwards; its embroidery has its own UVs."""
    nu, nv = 11, 24
    ax, zs, ts, R = hm
    r0 = np.interp(t, ts, R[min(20, len(zs) - 1)], period=2 * math.pi)
    half = lambda v: 0.5 * wd * (0.20 + 0.80 * sst(0, 0.38, v)) / r0      # noqa: E731
    span = lambda v: (t + lean * v - half(v), t + lean * v + half(v))      # noqa: E731
    a, b = span(1.0)

    def hem(tt):
        x = (tt - a) / (b - a)
        return top - L + dict(pico=0.030 * abs(2 * x - 1), cola=0.026 * (1 - abs(2 * x - 1)), recta=0.022 * x)[VAR["end"]]
    F = cj.sheet(C, skin, layer, hm, dict(span=span, top=top, hem=hem, nu=nu, nv=nv, ease=(0.004 + lift * 0.4, 0.006 + lift), flare=0.02, folds=(26, 0.007), mats=(TAIL, TAIL), band=(0, 0)))
    v, u = np.repeat(np.linspace(0, 1, nv), nu), np.tile(np.linspace(0, 1, nu), nv)
    V = F.V
    n = V - np.array((ax[0], ax[1], 0))
    n[:, 2] = 0
    n /= np.linalg.norm(n, axis=1)[:, None]
    F.V = V + n * (0.0055 * np.exp(-(v / 0.10) ** 2) * np.sin(u * 9 * math.pi) ** 2 + (0.0045 * np.sin(2 * math.pi * 1.5 * u + 2.5 * v + 9 * t) + 0.003 * np.sin(v * 7 + u * 2.0)) * sst(0.05, 0.45, v))[:, None]      # pinched pleats under the knot
    F.uv = np.stack([u if lean > 0 else 1 - u, (1 - v) * L / 0.42, 0 * u], 1)
    return F


def knot(car, p, n, W, sash, T, ax):
    """The sash's knot: a folded band wrapped over, and the strands that go into it from both sides."""
    up = Z_AX
    x = np.cross(up, n)

    def add(V, O):
        Vf = V.reshape(-1, 3)
        car.put(Vf, face_out(grid_faces(*V.shape[:2], SASH), Vf, O.reshape(-1, 3)), np.tile(W, (len(Vf), 1)), nodes=rigid(car, p, len(Vf)))
    nu, nv = 17, 15
    V, O = np.zeros((nu, nv, 3)), np.zeros((nu, nv, 3))
    for i, a in enumerate(np.linspace(-1, 1, nu)):
        for j, b in enumerate(np.radians(np.linspace(-118, 118, nv))):
            bul = 1 - 0.34 * abs(a) ** 2.4
            cr = 0.0022 * math.sin(7.5 * a + 0.8 * math.sin(b)) * math.cos(b * 0.5)
            edge = -0.006 * max(0, abs(a) - 0.86) / 0.14
            h = 0.0035 + ((0.0175 * bul + cr + edge) if math.cos(b) > 0 else 0.012) * math.cos(b)
            V[i, j] = p + 1.22 * (x * (a * 0.0240 * (1 + 0.10 * math.cos(2 * b)) + 0.004 * math.sin(b)) + up * ((0.0330 * bul + cr) * math.sin(b)) + n * h)
            O[i, j] = n * math.cos(b) + up * math.sin(b) + x * a * 0.7
    add(V, O)
    bvh = BVHTree.FromPolygons([tuple(q) for q in sash], [tuple(t) for t in T])
    rk = math.hypot(p[0] - ax[0], p[1] - ax[1])
    for s in (1, -1):       # these lie on the sash, gathering toward the knot
        V, O = np.zeros((9, 11, 3)), np.zeros((9, 11, 3))
        for i, a in enumerate(np.linspace(0, 1, 9)):
            for j, b in enumerate(np.linspace(-1, 1, 11)):
                t = KNOT + s * (0.012 + 0.062 * a) / rk
                d = np.array((math.sin(t), -math.cos(t), 0.0))
                z = p[2] + b * lerp(0.0235, 0.0150, a ** 1.5) + 0.004 * s * a
                hit = bvh.ray_cast(Vector(ax + d * 0.5 + Z_AX * z), Vector(-d), 0.5)
                loc, m = (np.array(hit[0]) if hit[0] is not None else ax + d * rk + Z_AX * z), d
                h = (0.0135 * (1 - a) ** 1.2 + 0.0016 * (1 - a)) * (1 - abs(b) ** 3) + 0.0022 * math.sin(6.0 * b) * (1 - a) * (1 - abs(b)) - 0.0022 * max(a, abs(b) ** 4)
                V[i, j], O[i, j] = loc + m * h, m
        add(V, O)


def ties(car, skin, C):
    """The cords round the shin, over the gathered trousers, with a small bow outside."""
    for s in (1, -1):
        Tl = skin.T[(skin.P0[skin.T][:, :, 0] * s > 0).all(1) & (skin.wleg[skin.T] > 0.5).all(1)]
        zz = np.linspace(TIE[1] - 0.004, TIE[0] + 0.004, 12)
        st = [np.append((lerp(C.B["LowerLeg"], C.B["Foot"], (C.B["LowerLeg"][2] - z) / (C.B["LowerLeg"][2] - C.B["Foot"][2])) * (s, 1, 1))[:2], z) for z in zz]
        ct, R, ph = rings(skin, Tl, st, Z_AX, X_AX, Y_AX, 40)
        for s0, lf in ((0.002, 0.0062), (0.0135, 0.0068), (0.025, 0.0064)):
            G, N = ring_band(zz - zz[0], ct, R, ph, X_AX, Y_AX, s0, 0.0105, lf, 0.0022)
            G[..., 2] += 0.0016 * np.sin(np.arctan2(G[..., 1] - ct[0, 1], G[..., 0] - ct[0, 0]) + s0 * 300)
            band(car, G, N, nearest_w(skin, G.reshape(-1, 3), s))
        d = cl.unit(np.array((s * 0.86, -0.5, 0)))
        k = int(((math.atan2(d[1], d[0]) + math.pi) / (2 * math.pi)) * 40) % 40
        p = ct[6] + d * (R[6][k] + 0.0090)
        bow(car, p, d, 0.022, nearest_w(skin, p[None, :], s)[0], CORD, (0.062, 0.050), 0.0075, 0.0)


def band(car, G, N, W, mat=CORD):
    V = G.reshape(-1, 3)
    uv = np.zeros(G.shape)
    uv[..., 0] = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[:, 2], axis=0), axis=1))])[:, None]
    uv[..., 1] = np.linspace(0, 0.015, G.shape[1])[None, :]
    car.put(V, face_out(grid_faces(*G.shape[:2], mat), V, N.reshape(-1, 3)), W, uv=uv.reshape(-1, 3))


# ------------------------------------------------------------------ sandals

def feet(C, body, rig, skin, keys):
    ghost = gu.Ghost(skin)
    car = Car(ghost, skin.wleg > 0.4)
    P0 = skin.P0
    for s in (1, -1):
        Tl = skin.T[(P0[skin.T][:, :, 0] * s > 0).all(1) & (skin.wleg[skin.T] > 0.5).all(1) & (P0[skin.T][:, :, 2] < 0.20).all(1)]
        bl = BVHTree.FromPolygons([tuple(p) for p in P0], [tuple(t) for t in Tl])
        low = P0[np.unique(Tl)]
        zmin = low[:, 2].min()
        pl = low[low[:, 2] < zmin + 0.030]
        c = (pl[:, :2].min(0) + pl[:, :2].max(0)) / 2
        n = 56
        a = np.linspace(-math.pi, math.pi, n, endpoint=False)
        dirs = np.stack([np.sin(a), -np.cos(a)], 1)
        nn = np.linspace(0, 2 * math.pi, 360, endpoint=False)
        r = gu.hull_r(pl[:, :2] - c, dirs, np.stack([np.sin(nn), -np.cos(nn)], 1)) + 0.0050
        for _ in range(3):
            r = 0.5 * r + 0.25 * (np.roll(r, 1) + np.roll(r, -1))
        rho = (0.0, 0.30, 0.55, 0.75, 0.90, 1.0)
        top = []
        for q in rho:       # the footbed follows the foot
            xy = c + dirs * (r * q)[:, None]
            z = []
            for p in xy:
                h = bl.ray_cast(Vector((p[0], p[1], zmin - 0.05)), Vector((0, 0, 1)), 0.09)
                z.append(min(h[0].z - 0.0004, zmin + 0.0150) if h[0] is not None else (min(top[-1][len(z), 2], zmin + 0.0125) if top else zmin + 0.0045))
            top.append(np.column_stack([xy, z]))
        top = np.array(top)
        for _ in range(6):
            t2 = top[:, :, 2].copy()
            t2[1:-1] = 0.5 * t2[1:-1] + 0.125 * (t2[2:] + t2[:-2] + np.roll(t2, 1, 1)[1:-1] + np.roll(t2, -1, 1)[1:-1])
            t2[-1] = 0.5 * t2[-1] + 0.25 * (np.roll(t2[-1], 1) + np.roll(t2[-1], -1))
            t2[0] = t2[0].mean()
            top[:, :, 2] = np.minimum(t2, top[:, :, 2])
        edge = top[-1, :, 2]
        toe, heel = low[:, 1].min(), low[:, 1].max()
        base = zmin - 0.0125 + 0.005 * (1 - sst(0.0, 0.16, (top[-1, :, 1] - toe) / (heel - toe)))
        G = list(top)
        for dr, f in ((0.0015, None), (0.0030, 0.80), (0.0022, 0.45), (0.0030, 0.12), (0.0012, 0.0), (-0.0040, 0.0)):
            G.append(np.column_stack([c + dirs * (r + dr)[:, None], edge + 0.0005 if f is None else base + (edge - base) * f]))
        G.append(np.column_stack([c + dirs * (r * 0.5)[:, None], base]))
        G.append(np.column_stack([np.repeat(c[None, :], n, 0), np.full(n, base.mean())]))
        G = np.array(G).transpose(1, 0, 2)
        nv = G.shape[1]
        V = G.reshape(-1, 3)
        F = []
        for q, _ in grid_faces(n, nv, STRAW, True):
            j = min(k % nv for k in q)
            F.append((q, CORD if len(rho) < j < len(rho) + 3 else STRAW))
        N = (V - np.array((c[0], c[1], zmin - 0.006))) * (1, 1, 6)
        uv = np.zeros((n, nv, 3))
        uv[..., :2] = G[..., :2]
        uv[:, len(rho):-2, 0] = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(top[-1], axis=0), axis=1))])[:, None]
        uv[:, len(rho):-2, 1] = G[:, len(rho):-2, 2]
        car.put(V, face_out(F, V, N), gu.foot_weights(skin, V, s), uv=uv.reshape(-1, 3))
        strap = lambda g, N_: band(car, g, N_, gu.foot_weights(skin, g.reshape(-1, 3), s))      # noqa: E731
        # straps: closed bands round the foot, their underside inside the sole
        Fo = C.B["Foot"] * (s, 1, 1)
        toes = rig.data.bones.get("LeftToes") or rig.data.bones.get("LeftToeBase")
        ball = toes.head_local[1] + 0.010
        mid = lerp(ball, Fo[1], 0.46)

        def ring(o, n_, w, lf, u_=None):
            n_ = cl.unit(n_)
            u_ = cl.unit(np.cross(n_, Z_AX)) if u_ is None else u_
            v_ = np.cross(u_, n_)
            cc, R, ph = rings(skin, Tl, [np.array(o) + n_ * d for d in np.linspace(-w / 2, w / 2, 4)], n_, u_, v_, 36)
            strap(*ring_band(np.linspace(0, w, 4), cc, R, ph, u_, v_, 0.0, w, lf, 0.0024))
        ring((c[0], ball - 0.006, zmin + 0.02), (0.10 * s, -1, 0.05), 0.016, 0.0013)
        topz = lambda x, y: bl.ray_cast(Vector((x, y, 0.3)), Vector((0, 0, -1)), 0.4)[0]      # noqa: E731
        for k, dx in enumerate((1, -1)):      # crossed over the instep, from the sole by the ball to the ankle on the other side
            hw = (pl[:, 0].max() - pl[:, 0].min()) / 2 + 0.004
            M_ = np.array(topz(c[0], mid) or (c[0], mid, 0.07))
            ctl = [np.array((c[0] - dx * hw, ball + 0.026, zmin + 0.002)), np.array((c[0] - dx * hw * 0.75, lerp(ball, mid, 0.60), zmin + 0.030)), M_ + (0, 0, 0.001),
                   np.array((Fo[0] + dx * 0.030, lerp(mid, Fo[1], 0.62), lerp(M_[2], Fo[2], 0.72))), np.array((Fo[0] + dx * 0.036, Fo[1] + 0.006, Fo[2] - 0.002))]
            path, _ = resample(np.array(ctl), 0.006)
            for _ in range(8):
                path[1:-1] = 0.5 * path[1:-1] + 0.25 * (path[2:] + path[:-2])
            near = [bl.find_nearest(Vector(p)) for p in path]
            P_, N_ = np.array([np.array(h[0]) for h in near]), np.array([np.array(h[1]) for h in near])
            for _ in range(5):
                P_[1:-1] = 0.5 * P_[1:-1] + 0.25 * (P_[2:] + P_[:-2])
                N_[1:-1] = 0.5 * N_[1:-1] + 0.25 * (N_[2:] + N_[:-2])
            N_ /= np.linalg.norm(N_, axis=1)[:, None]
            S_ = np.cross(N_, np.gradient(P_, axis=0))
            S_ /= np.linalg.norm(S_, axis=1)[:, None]
            lf = 0.0016 + 0.0024 * k * np.exp(-(np.linalg.norm(P_ - M_, axis=1) / 0.022) ** 2)
            rows = []
            for x, h in ((-0.0062, -0.0022), (-0.0060, 0.0018), (0, 0.0024), (0.0060, 0.0018), (0.0062, -0.0022)):      # its edges lie on the foot too
                rows.append(np.array([np.array(bl.find_nearest(Vector(q))[0]) for q in P_ + S_ * x]) + N_ * (lf + h)[:, None])
            strap(np.stack(rows, 1), np.repeat(N_[:, None, :], 5, 1))
        for dz, tl, lf in ((0.0, 0.22, 0.0008), (0.011, 0.10, 0.0014)):       # twice round the ankle, tilted
            ring((Fo[0], Fo[1], Fo[2] - 0.004 + dz), (0.0, tl, 1.0), 0.011, lf, X_AX)
        for dx in (1, -1, 0):      # cords from the ankle to the sole, inside, outside and at the heel
            pts = []
            for z in np.linspace(Fo[2] - 0.002, zmin + 0.0015, 11):
                o, dv = ((Fo[0] + dx * 0.10, Fo[1] + 0.004, z), (-dx, 0, 0)) if dx else ((Fo[0], Fo[1] + 0.12, z), (0, -1, 0))
                h = bl.ray_cast(Vector(o), Vector(dv), 0.15)
                if h[0] is not None:
                    pts.append(np.array(h[0]) + np.array(h[1]) * 0.0022)
            if len(pts) < 5:
                continue
            out = np.array((dx, 0 if dx else 1, 0)) * 0.003
            pts = np.array(pts + [pts[-1] + out + (0, 0, -0.004)])
            for _ in range(2):
                pts[1:-1] = 0.5 * pts[1:-1] + 0.25 * (pts[2:] + pts[:-2])
            d = Y_AX if dx else X_AX
            g = np.stack([pts - d * 0.0055 - out * 0.5, pts - d * 0.0050 + out * 0.5, pts + out * 0.6, pts + d * 0.0050 + out * 0.5, pts + d * 0.0055 - out * 0.5], 1)
            strap(g, np.tile(out, (g.shape[0], 5, 1)))
    return piece("feet", body, rig, skin, [ghost], [car.bind()], keys)


# ------------------------------------------------------------------ checks and shots

def pose_kick(r, k):
    import femenina_brazos as fb
    fb.pose_guard(r, k)
    pg.rotw(r, "Spine", (1, 0, 0), 10)
    pg.rotw(r, "RightUpperLeg", (1, 0, 0), -100)
    pg.rotw(r, "RightLowerLeg", (1, 0, 0), 12)


BODY = gu.BODY


def pose_fists(r, k):
    """Closed fists as the punches' clips, in the rest pose (the close-ups look at the hands only)."""
    import animacion_correr_armas as ar
    for sd in ("Left", "Right"):
        ar.curl_hand(r, sd, ar.FIST, thumb_in=44)


def poses():
    return dict(gu.poses(), patada=pose_kick, puno=pose_fists)


def shots(body, rig, obs, which=None, px=1200):
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    bf.hide_under(body)
    pp.review_light()
    sc = bpy.context.scene
    sc.view_settings.exposure = -0.35
    sc.render.resolution_percentage = round(px / 420 * 100)
    P, H = poses(), 1.70
    wig = cj.Wig(body, rig, "media_melena")

    def shot(name, pose, rz, pivot=0.52, ortho=1.12, keys="b35", hair=True):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs[0].data.shape_keys and len(obs[0].data.shape_keys.key_blocks) > 1 else {}
        cl.set_keys([body] + obs, k)
        wig.wear(None, [], "suelto")
        for o in wig.meshes:
            o.hide_render = not hair
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        ap.tile(rig, rz, "", os.path.join(TILES, name + ".png"), pivot * H, ortho * H)
    shot("frente", "abajo", 0), shot("espalda", "abajo", 180), shot("34", "abajo", 30), shot("34izq", "abajo", -35), shot("perfil", "abajo", 90)
    shot("34atras", "abajo", 145), shot("perfilizq", "abajo", -90)
    shot("guardia", "guardia", 25), shot("guardiaatras", "guardia", 150), shot("sentada", "sentada", -40, 0.40, 0.95), shot("sentadafrente", "sentada", 10, 0.40, 0.95)
    shot("correr", "correr", -60), shot("correr2", "correr", 35), shot("arriba", "arriba", 15, 0.56, 1.25), shot("cuclillas", "cuclillas", -35, 0.55, 1.0), shot("T", "T", 0, 0.56, 1.1)
    shot("patada", "patada", -55, 0.52, 1.2), shot("patadafrente", "patada", 30, 0.52, 1.2)
    shot("c_pecho", "abajo", 10, 0.755, 0.36), shot("c_pechoizq", "abajo", -40, 0.75, 0.36), shot("c_grulla", "abajo", 180, 0.74, 0.34, hair=False), shot("c_costado", "T", 90, 0.74, 0.36)
    shot("c_cuentas", "abajo", 0, 0.80, 0.26, hair=False)
    shot("c_faja", "abajo", 30, 0.56, 0.36), shot("c_puntas", "abajo", 35, 0.44, 0.42), shot("c_fajaatras", "abajo", 170, 0.54, 0.36), shot("c_tiro", "guardia", 0, 0.44, 0.42)
    shot("c_venda", "abajo", 80, 0.54, 0.34), shot("c_mano", "guardia", 40, 0.74, 0.40), shot("c_manopalma", "abajo", -20, 0.47, 0.34)
    for k_, rz in (("frente", 0), ("lado", 60), ("atras", 180)):
        shot("c_puno" + k_, "puno", rz, 0.80, 0.95)
    shot("c_canilla", "abajo", 30, 0.14, 0.30), shot("c_sandalia", "abajo", 25, 0.045, 0.22), shot("c_sandalialado", "abajo", 90, 0.045, 0.22), shot("c_sandaliaatras", "abajo", 165, 0.06, 0.22)
    for b in ("b0", "b70", "b100", "pesada", "delgada", "cadera"):
        shot(b + "_34", "abajo", 25, keys=b), shot(b + "_pecho", "abajo", 10, 0.74, 0.42, keys=b), shot(b + "_guardia", "guardia", 25, 0.62, 0.75, keys=b), shot(b + "_perfil", "abajo", 90, 0.66, 0.62, keys=b)
        shot(b + "_sentada", "sentada", 10, 0.40, 0.95, keys=b)
    wig.remove()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm)")
    P = poses()
    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "paso", "guardia", "sentada", "correr", "cuclillas", "patada", "arriba"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[1],) + cl.inside(body, skin, o)) for o in obs)
            if "pecho" in obs[0].name:
                line += "  COPAS %d de %d" % cl.bare_cup(body, skin, obs[0], C)
            print(line)
        sys.stdout.flush()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def drop_loose(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    bm.to_mesh(ob.data)
    bm.free()


def settle_keys(ob, null):
    """Every key without what the layers' smoothing adds to all of them (it runs on every shape but the basis: 8 mm on the sash even in
    Jaw_Wide, and a body with six bars moved wore it six times, in ridges): null is a key that does not touch the piece. The sash's own moves,
    evened; the knot, the top of the trousers and of the hanging ends go with it. Keys that move nothing go."""
    me = ob.data
    n, kb = len(me.vertices), me.shape_keys.key_blocks

    def get(k):
        a = np.empty(3 * n)
        k.data.foreach_get("co", a)
        return a.reshape(-1, 3)
    X0 = get(kb[0])
    N = get(kb[null]) - X0
    own = np.zeros(n)
    me.attributes["propio"].data.foreach_get("value", own)
    mat = np.full(n, -1)
    for q in me.polygons:
        mat[list(q.vertices)] = q.material_index
    sash = np.where((mat == SASH) & (own == 0))[0]
    if len(sash):
        mp = np.full(n, -1)
        mp[sash] = np.arange(len(sash))
        E = np.array([e.vertices[:] for e in me.edges])
        E = mp[E[(mp[E] >= 0).all(1)]]
        a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a, minlength=len(sash)), 1)[:, None]
        kd = KDTree(len(sash))
        for i, v in enumerate(sash):
            kd.insert(X0[v], i)
        kd.balance()
        z0 = X0[sash, 2].min()
        w = np.where(mat == SASH, 1.0, sst(z0 - 0.09, z0 - 0.005, X0[:, 2])) * np.isin(mat, (SASH, PANTS, TAIL))
        rider = np.where((w > 0) & (mp < 0))[0]
        near = np.array([kd.find(X0[v])[1] for v in rider])
        ends = np.where((mat == TAIL) & (X0[:, 2] < z0 - 0.01))[0]
        pants = [tuple(t) for q in me.polygons if q.material_index == PANTS for t in ([q.vertices[0], q.vertices[j], q.vertices[j + 1]] for j in range(1, len(q.vertices) - 1))]
        push = clear_of(X0[ends], X0, pants, 0.004) - X0[ends]      # (what the basis itself is short of, again in every key)
    gone = []
    for k in list(kb)[1:]:
        D = get(k) - X0 - N
        if len(sash):
            S = D[sash]
            for _ in range(SASH_EVEN):
                S = 0.5 * S + 0.5 * np.stack([np.bincount(a, S[b, c], len(sash)) for c in range(3)], 1) / deg
            D[sash] = S
            D[rider] += w[rider][:, None] * (S[near] - D[rider])
            D[ends] = clear_of(X0[ends] + D[ends], X0 + D, pants, 0.004) - X0[ends] - push      # (wide thighs came out through the hanging ends)
        k.data.foreach_set("co", (X0 + D).ravel())
        if np.linalg.norm(D, axis=1).max() < 0.00015:
            gone.append(k.name)
    for name in gone:
        ob.shape_key_remove(kb[name])
    print("CLAVES %s: lo comun a todas, %.1f mm; quedan %d (fuera: %s)" % (ob.name, np.linalg.norm(N, axis=1).max() * 1000, len(kb) - 1, " ".join(gone)))


def embroider(ob):
    """The back panel takes the embroidered cloth (after the mesh is light: its faces are not a material line of their own)."""
    me = ob.data
    h = BACK[2] / 2 - 0.004
    for p in me.polygons:
        if p.material_index == JACKET and p.normal.y > 0.45 and p.center.z > Z_CORD + 0.01 and all(abs(me.vertices[v].co.x - BACK[0]) < h and abs(me.vertices[v].co.z - BACK[1]) < h for v in p.vertices):
            p.material_index = CRANE
    own_uv(ob)


GREY = (0.73,) * 3       # sRGB: under half in linear, where unity_maps only multiplies: Unity's tint over it is the palette's colour
GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Juego", "Assets", "Resources", "Armaduras"))
PLAIN = {JACKET: "luchador_lino_chaqueta", COLLAR: "luchador_plumas_cuello", SASH: "luchador_lino_faja", PANTS: "luchador_pantalon", WRAP: "luchador_venda",
         WOOD: "luchador_madera", STRAW: "luchador_paja", CORD: "luchador_cordon", CRANE: "luchador_grulla", TAIL: "luchador_plumas_faja",
         HEM: "luchador_lino_cuello", SEAM: "luchador_lino_costura"}     # the linens share one set of maps (luchador_lino)


def export_maps():
    """Grey maps the game tints, the two that stay (wraps, straw), and the three embroidered ones with a base per palette (_c1.._c3)."""
    import shutil
    global VAR, PAL
    tex = os.path.join(GAME, "texturas")

    def put(mat, name, keys=("base", "ms", "nor"), suffix=""):
        for k, q in maps_of(mat).items():
            if k in keys:
                shutil.copyfile(q, os.path.join(tex, "%s%s_%s.png" % (name, suffix, k)))
    for c in range(len(PAL)):
        VAR = dict(variant(0), pal=c)
        M = mats()
        for i in (COLLAR, CRANE, TAIL):
            put(M[i], PLAIN[i], ("base", "ms", "nor") if c == 0 else ("base",), "" if c == 0 else "_c%d" % c)
        if c == 0:
            put(M[WRAP], PLAIN[WRAP])
            put(M[STRAW], PLAIN[STRAW])
    keep, PAL = PAL, PAL + ((GREY, GREY, tuple(x / 0.55 for x in GREY), GREY, GREY, PAL[0][5]),)      # (the cord is 0.55 of the sash)
    VAR = dict(variant(0), pal=len(keep))
    M = mats()
    put(M[JACKET], "luchador_lino")
    for i in (PANTS, WOOD, CORD):
        put(M[i], PLAIN[i])
    PAL = keep


def export():
    """luchador_<pecho|vendas|piernas|sandalias>_grulla_f.fbx; what hangs on Cloth is its own mesh (luchador_<x>_tela_grulla_f) in
    the same file, so the rest keeps its far mesh."""
    import shutil
    import gotica_casco as gc
    for s in SLOTS:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        ob, name = bpy.data.objects["luchador_%s_f_grulla" % NAMES[s]], "luchador_%s_grulla_f" % NAMES[s]
        rig = ob.find_armature()
        for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
            bpy.data.objects.remove(o)
        me = ob.data
        ob.name = me.name = name
        for i, m in enumerate(me.materials):
            m.name = PLAIN[i]
        me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
        me.update()
        out = [ob]
        if s in ("chest", "legs"):
            lib = np.array([d.color[0] for d in me.color_attributes[at.FREE_ATTR].data])
            bpy.context.view_layer.objects.active = ob
            for o in bpy.context.selected_objects:
                o.select_set(False)
            ob.hide_set(False)
            ob.select_set(True)
            ob.active_shape_key_index = 0
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_mode(type="FACE")
            bpy.ops.mesh.select_all(action="DESELECT")
            bpy.ops.object.mode_set(mode="OBJECT")
            me.polygons.foreach_set("select", [any(lib[v] > 0 for v in q.vertices) for q in me.polygons])
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.separate(type="SELECTED")
            bpy.ops.object.mode_set(mode="OBJECT")
            new = next(o for o in bpy.context.selected_objects if o != ob)
            new.name = new.data.name = name.replace("_grulla", "_tela_grulla")
            out.append(new)
        for o in out:       # no slot without faces (Unity makes a material of each)
            used = {q.material_index for q in o.data.polygons}
            for i in reversed(range(len(o.data.materials))):
                if i not in used:
                    o.data.materials.pop(index=i)
            o.data.calc_loop_triangles()
            print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (o.name, len(o.data.loop_triangles), len(o.data.vertices),
                                                                               len(o.data.shape_keys.key_blocks) - 1, [m.name for m in o.data.materials]))
        fbx = os.path.join(ap.OUT, name + ".fbx")
        gc.export(rig, out, fbx)
        shutil.copyfile(fbx, os.path.join(GAME, name + ".fbx"))


def seed_of(args):
    return next((int(a[5:]) for a in args if a.startswith("seed=")), 0)


def main(args):
    global VAR, TILES
    VAR = variant(seed_of(args))
    TILES += "" if not seed_of(args) else "_s%d" % seed_of(args)
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 1200)
    cl.RARITY = RARITY
    if "export" in args:
        export()
        if "nomapas" not in args:
            pg.open_sex("f")
            export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["luchador_%s_f_grulla" % NAMES[s]] for s in SLOTS]
        if "solomedir" in args:
            skin = bf.Skin(body)
            gu.gaps(body, rig, skin, obs)
            measure(body, rig, skin, obs, cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, which, px)
        return
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    print("M", {k: round(float(v), 3) for k, v in C.M.items() if np.ndim(v) == 0})
    keys = False if "nokeys" in args else [k.name for k in body.data.shape_keys.key_blocks[1:] if not k.name.startswith(cj.NO_KEYS)]
    only = [a for a in args if a in SLOTS] or SLOTS
    built = {}
    for s, fn in (("chest", chest), ("arms", arms), ("legs", legs), ("feet", feet)):
        if s in only:
            built[s] = fn(C, body, rig, skin, keys)
            sys.stdout.flush()
    for s, ob in built.items():
        if s in ("chest", "legs") and "denso" not in args:
            own = np.zeros(len(ob.data.vertices))
            ob.data.attributes["propio"].data.foreach_get("value", own)
            ob.data.calc_loop_triangles()
            mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
            lighten(ob, rig, mine + (JACKET_TRIS if s == "chest" else SASH_TRIS))
    for s in ("arms", "feet"):      # the ghost's loose vertices (malla_ligera drops the others')
        if s in built:
            drop_loose(built[s])
    if keys:
        for s, ob in built.items():
            settle_keys(ob, "Thighs_Thin" if s == "chest" else "Jaw_Wide")
    if "chest" in built:
        embroider(built["chest"])
    obs = [built[s] for s in SLOTS if s in built]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO grulla: %d triangulos" % tot)
    sys.stdout.flush()
    if len(only) == len(SLOTS) and not any(a.startswith("seed=") for a in args):
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if keys and "nomedir" not in args:
        gu.gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
