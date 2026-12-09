"""Light leather set (Armour.Leather; thieves, archers), woman first with three seeds, then a simpler man's set.

    blender --background --factory-startup --python cuero_ligero.py -- f s0 [comun|pococomun|raro|epico] [quick|nokeys] [nosheet] [save] [export]
    blender --background --factory-startup --python cuero_ligero.py -- m s0 save export
    blender --background --factory-startup --python cuero_ligero.py -- f raro zarza | f epico halcon   (cuero_juegos.py)
    blender --background --factory-startup --python cuero_ligero.py -- hoja f      (stitches the sheet from the saved tiles)

Method: banador_f's "cloth out of the skin" (book, Bitacora 2026-11-27): every leather vertex is a fixed mix of skin
vertices, so each body key (bust chain, nipples, creator sliders) is the same mix on that key; the torso pieces go through
bf.Cloth.shape (bridges over the cleavage, under the bust and the cleft), the limb pieces are the skin offset by its normal.
On top: panel seams (the cut sliced along each seam and sunk GROOVE), a trim band along every opening, and straps, buckles,
studs and pouches anchored on the leather (Deco), placed again on every key.
Pieces by gear slot (Chest, Hands, Legs, Feet), one object each; nothing hangs: no Cloth in Unity.
Out: salida/Armaduras/cuero_ligero_<sex>_s<seed>.blend (the kit, for calidad.py), <piece>.blend/.fbx, tiles in
salida/Armaduras/_tiles_cuero_ligero, sheet docs/galeria/personajes/cuero_ligero_<sex>.png.
"""
import math
import os
import random
import sys
import types

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import banador_f as bf  # noqa: E402  (Skin, clip, split, Cloth, mix: the cloth-out-of-skin machinery)
import adornos  # noqa: E402  (LEATHER, TRIM_FABRIC)

pp, ap, pg, fp, at = bf.pp, bf.ap, bf.pg, bf.fp, bf.at

RARITY = "Comun"
GROOVE = 0.0014             # m the panel seams sink (0.0020 of the 0.0032 ease: 1 cup vertex under the skin, bust 100 on guard)
SEAM_W = (0.0016, 0.0045)   # m from the seam line: flat bottom of the groove, where it is back at the surface
SEAM_REFINE = (0.006, 1)    # m round a seam line, rounds: the cut is refined there before the seam is sliced in
TRIM_W = 0.009             # m: band of darker leather along every opening
OVER = 0.0028               # m more ease where a piece lies over the one below (jerkin over the trousers' waist)
STRAP_T = 0.0026            # m strap thickness
SINK = 0.0008               # m the straps' underside sinks under the leather line (no gap on a curve)
TRIM_DARK = 0.42            # trim and straps: the tone times this
TONES = {"marron": (0.36, 0.21, 0.11), "negro": (0.10, 0.09, 0.085), "rojizo": (0.44, 0.17, 0.10),
         "oscuro": (0.24, 0.15, 0.09), "miel": (0.55, 0.36, 0.16), "gris": (0.30, 0.29, 0.28),
         "verde": (0.20, 0.24, 0.13), "hueso": (0.62, 0.57, 0.48), "vino": (0.30, 0.07, 0.09)}
TONE2 = {"marron": (0.52, 0.34, 0.18), "negro": (0.27, 0.20, 0.16), "rojizo": (0.28, 0.13, 0.085),
         "oscuro": (0.38, 0.26, 0.15), "miel": (0.33, 0.19, 0.10), "gris": (0.16, 0.15, 0.15),
         "verde": (0.36, 0.25, 0.13), "hueso": (0.40, 0.25, 0.14), "vino": (0.12, 0.09, 0.09)}     # second leather of each set: side panels, cuffs, pouches
GRAIN = dict(grain=6.5, nor=2.6)    # pores that read from 3 m (adornos.LEATHER's 5 / 2 looked flat brown on a whole set)
GRAIN["flat"] = 0.02    # the scan's patches (5-8 cm at 3 repeats a metre) out of colour, gloss and relief: with the front's planar
# UVs the same patch sat on every cup and read as a bump the shape fixes never touched (author 2026-12-09, «la C»)
FRONT_UV = dict(ny=0.7, z=(1.05, 1.45))   # front-facing leather in this band gets planar x/z UVs: smart_project cut a
                                          # 5 cm island at each cup tip whose grain turned (author 2026-12-08)
SCARF = (0.20, 0.30, 0.24)  # seed 2's cowl (linen; baked: no tint slot yet)
FINGERS = ("Thumb", "Index", "Middle", "Ring", "Little")
FOOT = dict(z=0.105, ease=0.006, rounds=80, sole=0.010, welt=0.020, lip=0.003, heel=(0.052, 0.050, 0.008), heel_y=0.004)   # boot foot: under z, more ease, smoothing, sole under the
                                                                    # lowest skin, the sole's dark edge up to welt
RARITIES = ("Comun", "PocoComun", "Raro", "Epico")
SET = {"Comun": "del Sendero", "PocoComun": "del Acecho", "Raro": "de la Zarza", "Epico": "del Halcon de Alba"}  # the set's
# name, shared by its pieces (DECISIONES 2026-11-28; Raro and Epico renamed 2026-11-29: the hand-made sets of cuero_juegos.py)
METAL = {"Comun": ("hierro", (0.40, 0.40, 0.43)), "PocoComun": ("bronce", (0.62, 0.40, 0.22)), "Raro": ("plata", adornos.SILVER),
         "Epico": ("oro", adornos.GOLD)}    # buckles and studs; all scratched (the kit's polished steel on flat buckles: white squares)
TONE_BY = (("marron", "oscuro", "miel", "gris"), ("rojizo", "negro", "verde"), (), ("hueso", "vino"))   # tones each rarity adds
CUPS = ("redonda", "partida", "media")      # the leather cups' three styles (author 2026-11-28), one per seed
CUP = dict(rx=0.054, up=0.058, lo=0.044, half=0.012, cover=0.006)   # m on the basis: half width, height over and under
# the nipple line, the half cup's seam over it, leather kept past the cup's seam whatever the cut
DOME = dict(fade=(0.004, 0.026), blur=(0.010, 0.025), back=3, vox=0.005, cap=0.016, mls=0.005, weld=0.002)   # m inside the cup's seam where the
# lift fades in, the gaussians that smooth the cup and give back its curve (passes), their sampling grid, most it lifts: a leather cup is rigid and rides over the nipple (author 2026-12-08: 'ese bulto rarisimo')
TILES = os.path.join(ap.OUT, "_tiles_cuero_ligero")


def lerp(a, b, t):
    return a + (b - a) * t


def unit(v):
    v = np.asarray(v, float)
    return v / max(np.linalg.norm(v), 1e-12)


# ------------------------------------------------------------------ topology: the skin clipped to a cut

def weights_fn(skin, S=None, n=None):
    """w(key): summed skin weights of the bones whose name holds key ("arm", "leg", "finger" are the limb sums), at the
    skin vertices or mixed onto garment rows."""
    if not hasattr(skin, "parts"):
        skin.parts = {"arm": skin.warm, "leg": skin.wleg}

    def w(key):
        if key not in skin.parts:
            keys = FINGERS if key == "finger" else (key,)
            skin.parts[key] = skin.Wb[:, [i for i, g in enumerate(skin.groups) if any(k in g for k in keys)]].sum(1)
        X = skin.parts[key]
        return X[skin.used] if S is None else bf.mix(S, X, n)
    return w


def topology(skin, dfun, split=True, fine=None):
    """bf.build's cut: clip wide, split, refine near the true cut, clip again, smooth the border."""
    d = np.full(len(skin.P0), -1.0)
    d[skin.used] = dfun(skin.P0[skin.used], weights_fn(skin))
    rows, tris = bf.clip(skin, d + bf.CUT_MARGIN)
    if split:       # not on the torso: its skin is already dense (70,000 triangles for a corset)
        rows, tris = bf.split(rows, tris)

    def cut_d(rows_):
        n1 = len(rows_)
        S1 = bf.sparse(rows_, n1)
        return dfun(bf.mix(S1, skin.P0, n1), weights_fn(skin, S1, n1))
    rows, tris = bf.refine(rows, tris, (np.abs(cut_d(rows)[tris]) < bf.CUT_REFINE).any(1))
    for _ in range(2 if fine else 0):       # thin bands of leather (lacing): finer still along the cut, where fine(G)
        G = bf.mix(bf.sparse(rows, len(rows)), skin.P0, len(rows))     # (along every cut: 365,000 triangles)
        rows, tris = bf.refine(rows, tris, ((np.abs(cut_d(rows)) < 0.006) & fine(G))[tris].any(1))
    d1 = bf.fill_holes(tris, cut_d(rows)) if not fine else cut_d(rows)
    rows2, tris = bf.clip(types.SimpleNamespace(E=bf.edges_of(tris), T=tris), d1)
    return bf.smooth_border(skin, bf.compose(rows2, rows), tris), tris


def slice_at(skin, rows, tris, fn):
    """Edge loop along fn(G, tris) = 0 (both sides kept). Returns rows, triangles, which triangles lie on fn < 0."""
    G = bf.mix(bf.sparse(rows, len(rows)), skin.P0, len(rows))
    r3, tris, low, _ = bf.slice_iso(tris, fn(G, tris))
    return bf.compose(r3, rows), tris, low


def blur_kernel(G0, rows, src, sigma):
    """A gaussian of sigma metres from the vertices src (averaged on a DOME['vox'] grid, so density drops out) to the
    vertices rows, as sparse weights measured on G0 and kept for every shape key."""
    key = np.floor(G0[src] / DOME["vox"]).astype(np.int64)
    _, vid, cnt = np.unique(key, axis=0, return_inverse=True, return_counts=True)
    vid = vid.ravel()
    C = np.stack([np.bincount(vid, G0[src, c]) for c in range(3)], 1) / cnt[:, None]
    ri, ci, vi = [], [], []
    for a in range(0, len(rows), 256):
        d2 = ((G0[rows[a:a + 256], None, :] - C[None]) ** 2).sum(2)
        i, j = np.nonzero(d2 < (2.5 * sigma) ** 2)
        ri.append(a + i)
        ci.append(j)
        vi.append(np.exp(-d2[i, j] / (2 * sigma ** 2)))
    ri, ci, vi = (np.concatenate(x) for x in (ri, ci, vi))
    vi /= np.bincount(ri, vi, len(rows))[ri]
    return types.SimpleNamespace(src=src, vid=vid, cnt=cnt, rows=ri, cols=ci, vals=vi, n=len(rows))


def blur(K, F):
    """F (by vertex) blurred by the kernel K: one value per row of K."""
    C = np.stack([np.bincount(K.vid, F[K.src, c]) for c in range(3)], 1) / K.cnt[:, None]
    return np.stack([np.bincount(K.rows, K.vals * C[K.cols, c], K.n) for c in range(3)], 1)


class Layer:
    """One sheet of leather cut out of the skin. torso: through bf.Cloth.shape (bridges); else the skin's offset."""

    def __init__(self, skin, M, dfun, ease, torso=False, seams=(), trim=TRIM_W, extra=None, mats=(0, 1), split=True,
                 dark=None, foot=None, panel=None, fine=None, dome=None):
        rows, tris = topology(skin, dfun, split, fine)
        for fn in seams:        # exact edge loops at the groove's bottom and rim
            for _ in range(SEAM_REFINE[1]):     # 2 mm loops across the torso's 1-2 cm triangles came out ragged
                G = bf.mix(bf.sparse(rows, len(rows)), skin.P0, len(rows))
                rows, tris = bf.refine(rows, tris, (np.abs(fn(G))[tris] < SEAM_REFINE[0]).any(1))
            for o in (-SEAM_W[1], -SEAM_W[0], 0.0, SEAM_W[0], SEAM_W[1]):     # (0: where two leathers meet)
                rows, tris, _ = slice_at(skin, rows, tris, lambda G, T, o=o: fn(G) - o)
        band = np.zeros(len(tris), bool)
        if trim:
            rows, tris, band = slice_at(skin, rows, tris, lambda G, T: bf.border_dist(G, T) - trim)
        self.skin, self.ease, self.torso = skin, ease, torso
        cl = self.cl = bf.Cloth(skin, M, rows, tris)
        G0 = bf.mix(cl.S, skin.P0, cl.n)
        self.off = np.zeros(cl.n)
        Gc = G0[tris].mean(1)   # materials by the triangle's centre: the loops snap onto near vertices (bf.TRIM_SNAP)
        seam = np.zeros(len(tris), bool)    # and a test on the vertices left the seam's dark line patchy and ragged
        for fn in seams:
            # the deepest groove, not their sum: where two seams cross the leather sank under the skin (a hole on the nipple)
            self.off = np.minimum(self.off, -GROOVE * (1 - bf.smoothstep(SEAM_W[0], SEAM_W[1], np.abs(fn(G0)))))
            seam |= np.abs(fn(Gc)) <= SEAM_W[0]
            cl.pin |= np.abs(fn(G0)) <= SEAM_W[1] + 5e-4    # out of bf's general smoothing: it slid the loops along the
            # surface and the panels' edges wobbled 1 cm on the back (bf pins its trim line for the same reason)
        if extra:
            self.off += extra(G0)
        if dark:        # leather of the trim's tone by a rule (the sole)
            band |= dark(Gc)
        self.mat = np.where(band | seam, mats[1], mats[0])
        if panel:       # panels of the second leather
            self.mat = np.where((self.mat == mats[0]) & panel(Gc), 3, self.mat)
        self.foot = foot
        self.dome = dome(G0) if dome else None     # 0..1 by vertex: where the cup goes rigid over the nipple
        if dome:
            self.didx = np.where(self.dome > 0)[0]
            r = 2.5 * DOME["blur"][1]
            lo, hi = G0[self.didx].min(0) - r, G0[self.didx].max(0) + r
            self.dsrc = np.where(((G0 >= lo) & (G0 <= hi)).all(1))[0]
            self.dpos = np.searchsorted(self.dsrc, self.didx)
            self.k1 = blur_kernel(G0, self.dsrc, self.dsrc, DOME["blur"][0])
            self.k2 = blur_kernel(G0, self.dsrc, self.dsrc, DOME["blur"][1])
            # the dense patches (the nipple's fan): vertices with 24+ others within DOME["mls"] on G0
            core = self.didx[self.dome[self.didx] > 0.5]
            ii, jj = [], []
            for a in range(0, len(core), 256):
                d2 = ((G0[core[a:a + 256], None, :] - G0[None, core, :]) ** 2).sum(2)
                i, j = np.nonzero(d2 < DOME["mls"] ** 2)
                ii.append(a + i)
                jj.append(j)
            ii, jj = np.concatenate(ii), np.concatenate(jj)
            cnt = np.bincount(ii, minlength=len(core))
            keep = cnt[ii] >= 25
            ii, jj = ii[keep], jj[keep]
            rows = np.unique(ii)
            remap = np.full(len(core), -1)
            remap[rows] = np.arange(len(rows))
            order = np.argsort(remap[ii], kind="stable")
            ii, jj = remap[ii][order], jj[order]
            d = np.linalg.norm(G0[core[rows]][ii] - G0[core[jj]], axis=1)
            self.mls = (core[rows], core[jj], np.exp(-(d / (0.5 * DOME["mls"])) ** 2)) if len(rows) else None
            self.mls_ptr = np.concatenate([[0], np.cumsum(np.bincount(ii, minlength=len(rows)))])
        self.g0x = G0[:, 0]
        self.nip = getattr(skin, "nip", None) if dome else None   # a body with a nipple (the woman); the game sets its
        # Pezon keys to 0 under a leather top (HeavyArmour: leatherTop): the cup is shaped over the bare breast, not the
        # nipple at its fullest (that lifted the cup up to 16 mm and puffed it out, author 2026-12-09)
        if foot:        # the VRoid foot has toes: the boot's foot is smoothed over them and its sole is flat
            self.foot_w = 1 - bf.smoothstep(foot["z"] - 0.03, foot["z"], G0[:, 2])
            self.foot_idx = np.where(self.foot_w > 0)[0]
            self.g0z = G0[:, 2]
            self.sole = np.where((bf.vnormals(skin.P0, skin.T)[[max(r, key=r.get) for r in rows]][:, 2] < -0.75) & (self.foot_w > 0.5))[0]
        self.wall_mat = mats[1]
        self.bidx = np.where(cl.border)[0]
        self.last = self.base = None

    def domed(self, G):
        """The cup goes rigid over the bare breast (the game zeroes the nipple keys under leather): G is blurred over the cup in metres (a gaussian on a 5 mm grid, so the
        skin's dense nipple, thousands of tiny triangles, weighs like any patch of its size; smoothing by edges barely
        touched it, author 2026-12-09), a wider gaussian gives the breast's curve back, the vertices move onto that
        blurred surface, then the whole cup is lifted from its seam just enough to cover the skin again. Linear in G, so the
        bust keys blend in Unity as they do here (a flattened disc read as a dark spot; a gaussian bump, as a dome)."""
        w, idx, cl = self.dome[self.didx], self.didx, self.cl
        S = blur(self.k1, G)                        # on the sources
        R = np.zeros_like(G)
        for _ in range(DOME["back"]):               # the curve the blur flattened, given back (one pass left 17 mm at Bust_Max)
            R[self.dsrc] = G[self.dsrc] - S
            S = S + blur(self.k2, R)
        target = S[self.dpos]
        Gt = G.copy()
        Gt[idx] = target
        N = blur(self.k1, bf.vnormals(Gt, cl.T))[self.dpos]    # blurred too: the nipple's tiny triangles gave noisy
        N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]   # normals and the lift threw them out as black specks
        d = ((target - G[idx]) * N).sum(1)          # down where the nipple stood out, a little up round it
        out = G.copy()      # the whole position, not only along N: the skin's dense nipple folded its tiny triangles (a star)
        out[idx] = G[idx] + (target - G[idx]) * w[:, None]
        for side in (-1, 1):
            sel = np.sign(self.g0x[idx]) == side
            core = sel & (w > 0.5)                  # the nipple is mid-cup: the seam's small w would blow -d / w up
            if core.any():
                h = min(max(-d[core].min(), 0.0), DOME["cap"])
                out[idx[sel]] += N[sel] * (h * w[sel])[:, None]
        if self.mls is not None:    # the blur leaves 0.05 mm of noise: on the nipple's sub-mm triangles that tilts normals
            # 3-10 degrees and the gloss drew a star (author 2026-12-09). Each dense vertex goes onto a quadric fitted to the
            # points within DOME["mls"] m (edge smoothing along N made it worse: the pole's fan biases the umbrella)
            vi, pi, wt = self.mls
            o, n = out[vi], N[np.searchsorted(idx, vi)]
            u = np.cross(n, [0.0, 0.0, 1.0])
            u /= np.maximum(np.linalg.norm(u, axis=1), 1e-12)[:, None]
            v = np.cross(n, u)
            rel = out[pi] - np.repeat(o, np.diff(self.mls_ptr), axis=0)
            k = np.repeat(np.arange(len(vi)), np.diff(self.mls_ptr))
            x, y, hh = (rel * u[k]).sum(1), (rel * v[k]).sum(1), (rel * n[k]).sum(1)
            F = np.stack([np.ones_like(x), x, y, x * x, x * y, y * y], 1)
            A = np.zeros((len(vi), 6, 6))
            np.add.at(A, k, wt[:, None, None] * F[:, :, None] * F[:, None, :])
            B = np.zeros((len(vi), 6))
            np.add.at(B, k, wt[:, None] * F * hh[:, None])
            c = np.linalg.solve(A + np.eye(6) * 1e-14, B[..., None])[..., 0]
            out[vi] += n * c[:, :1]
        return out

    def shape(self, P, NP):
        """Leather over the body shape P (NP: its skin normals): vertices, their normals, the hem wall at the skin."""
        cl = self.cl
        if P is self.skin.P0 and self.base is not None:     # the basis is asked for many times (6 s each on a torso)
            self.last = self.base[:2]
            return self.base[0], self.base[2]
        Ns = bf.mix(cl.S, NP, cl.n)
        Ns /= np.maximum(np.linalg.norm(Ns, axis=1), 1e-12)[:, None]
        if self.torso:
            bf.EASE, bf.FACE_EASE = self.ease, self.ease * 0.7
            G, _ = cl.shape(P)
            if self.dome is not None and self.nip is not None:
                G = self.domed(G)
        else:
            G = bf.mix(cl.S, P, cl.n) + Ns * self.ease
            if self.foot:
                f, idx = self.foot, self.foot_idx
                G += Ns * (f["ease"] * self.foot_w)[:, None]
                for _ in range(f["rounds"]):
                    mean = np.stack([np.bincount(cl.ei, G[cl.ej, c], cl.n) for c in range(3)], 1) / cl.deg[:, None]
                    G[idx] += (0.5 * self.foot_w[idx])[:, None] * (mean[idx] - G[idx])
                bf.EASE, bf.FACE_EASE = self.ease, self.ease * 0.7
                G = cl.out_of_skin(G, P, None, sub=idx)
                G[self.sole, 2] = P[self.skin.used, 2].min() - f["sole"]
        Nc = bf.vnormals(G, cl.T)
        G = G + Nc * self.off[:, None]
        if self.foot:
            f, idx = self.foot, self.foot_idx
            # the welt is a level line (after the lip: it moves along normals that tilt there): the smoothing above slides the foot's vertices and the sole's top edge came
            # out torn (1 cm teeth); the loop cut at the welt goes back to its height, the rest stays on its side
            zw, z0 = P[self.skin.used, 2].min() + f["welt"], self.g0z[idx] - f["welt"]
            G[idx, 2] = np.where(z0 < -0.0012, np.minimum(G[idx, 2], zw),
                                 np.where(z0 > 0.0012, np.maximum(G[idx, 2], zw), zw))
        wall = G[self.bidx] - Ns[self.bidx] * (self.ease + self.off[self.bidx] - 0.0001)[:, None]
        self.last = (G, Nc)
        if P is self.skin.P0:
            self.base = (G, Nc, wall)
        return G, wall


class Deco:
    """Straps, buckles, studs and pouches on a layer. Each vertex: an anchor on the leather (triangle + barycentric, found
    with a ray on the basis) and an offset in the anchor's frame (x along the strap, y across = the ring's axis, z out)."""

    def __init__(self, layer):
        self.L = layer
        G0, _ = layer.last
        self.G0 = G0
        self.bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in layer.cl.T])
        self.tri, self.bary, self.pv, self.nx = [], [], [], []
        self.rows, self.dz0 = [], None      # runs of the short front straps, bottom up (space)
        self.v, self.f = [], []     # (anchor, x, y, z); (vertices, material, vertices of its solid, smooth)

    def ring(self, c, axis, a0=-math.pi, a1=math.pi, n=72, reach=0.3, front=(0, -1, 0)):
        """Anchors where rays from c, round the axis, leave the leather (angle 0 = front, + toward axis x front).
        Returns the runs of hits as (anchor ids, closed)."""
        A = unit(axis)
        u = unit(np.array(front, float) - A * np.dot(front, A))
        w = np.cross(A, u)
        closed = a1 - a0 >= 2 * math.pi - 1e-6
        ids = []
        for a in np.linspace(a0, a1, n, endpoint=not closed):
            loc, _, fi, _ = self.bvh.ray_cast(Vector(c), Vector(u * math.cos(a) + w * math.sin(a)), reach)
            if loc is None:
                ids.append(None)
                continue
            tri = self.L.cl.T[fi]
            ids.append(len(self.tri))
            self.tri.append(tri)
            self.bary.append(bf.bary_of(self.G0, tri, np.array(loc)))
            self.pv.append(ids[-1])
            self.nx.append(ids[-1])
        runs, run = [], []
        for i in ids + [None]:
            if i is None:
                if len(run) > 1:
                    runs.append(run)
                run = []
            else:
                run.append(i)
        whole = closed and len(runs) == 1 and len(runs[0]) == n
        for run in runs:
            for k, i in enumerate(run):
                self.pv[i] = run[k - 1] if (k > 0 or whole) else i
                self.nx[i] = run[(k + 1) % len(run)] if (k < len(run) - 1 or whole) else i
        return [(run, whole) for run in runs]

    def strap(self, run, closed, w, mat, t=STRAP_T):
        base = len(self.v)
        for i in run:
            self.v += [(i, 0, -w / 2, -SINK), (i, 0, w / 2, -SINK), (i, 0, w / 2, t), (i, 0, -w / 2, t)]
        m = len(run)
        for k in range(m if closed else m - 1):
            a, b = base + 4 * k, base + 4 * ((k + 1) % m)
            ref = tuple(range(a, a + 4)) + tuple(range(b, b + 4))
            for q in ((a + 3, a + 2, b + 2, b + 3), (a + 1, a + 2, b + 2, b + 1), (a, a + 3, b + 3, b)):
                self.f.append((q, mat, ref, False))
        if not closed:
            for a, o in ((base, base + 4), (base + 4 * (m - 1), base + 4 * (m - 2))):
                self.f.append(((a, a + 1, a + 2, a + 3), mat, tuple(range(o, o + 4)), False))

    def box(self, i, size, off, mat):
        base = len(self.v)
        for iz in (0, 1):
            for iy in (0, 1):
                for ix in (0, 1):
                    self.v.append((i, off[0] + (ix - 0.5) * size[0], off[1] + (iy - 0.5) * size[1], off[2] + iz * size[2]))
        ref = tuple(range(base, base + 8))
        for q in ((4, 5, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5), (0, 1, 5, 4), (2, 3, 7, 6)):
            self.f.append((tuple(base + j for j in q), mat, ref, False))

    def buckle(self, i, w, h, mat, z=STRAP_T - 0.0006, bar=0.0046, t=0.0036):
        """Rectangular frame (w along the strap, h across) and its prong."""
        for sx in (-1, 1):
            self.box(i, (bar, h + bar, t), (sx * w / 2, 0, z), mat)
        for sy in (-1, 1):
            self.box(i, (w, bar, t), (0, sy * h / 2, z), mat)
        self.box(i, (w * 0.62, bar * 0.7, t * 0.8), (w * 0.2, 0, z + t * 0.5), mat)

    def stud(self, i, r, h, mat, off=(0, 0, 0), m=8):
        base = len(self.v)
        for k, (rr, zz) in enumerate(((r, 0.0), (r * 0.6, h))):
            for j in range(m):
                a = 2 * math.pi * j / m
                self.v.append((i, off[0] + rr * math.cos(a), off[1] + rr * math.sin(a), off[2] + zz))
        self.v.append((i, off[0], off[1], off[2] + h * 1.25))
        ref = tuple(range(base, base + 2 * m + 1))
        for j in range(m):
            k = (j + 1) % m
            self.f.append(((base + j, base + k, base + m + k, base + m + j), mat, ref, True))
            self.f.append(((base + m + j, base + m + k, base + 2 * m), mat, ref, True))

    def pouch(self, i, w, h, d, mat, metal, up=0.012):
        """Belt pouch hanging under the anchor: body, flap over its top, stud."""
        z = STRAP_T * 0.3
        self.box(i, (w, h + up, d), (0, (up - h) / 2, z), mat)
        self.box(i, (w + 0.005, h * 0.5 + up, d + 0.004), (0, up / 2 - h * 0.25 + 0.002, z), 1)
        self.stud(i, 0.004, 0.0025, metal, (0, -h * 0.42, z + d + 0.004))

    def place(self):
        G, Nc = self.L.last
        tri, ba = np.array(self.tri), np.array(self.bary)
        p = (G[tri] * ba[:, :, None]).sum(1)
        n = (Nc[tri] * ba[:, :, None]).sum(1)
        if len(self.rows) == 3:
            self.space(p, n, G, Nc)
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = p[self.nx] - p[self.pv]
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t)
        V = np.array(self.v)
        i = V[:, 0].astype(int)
        return p[i] + t[i] * V[:, 1:2] + b[i] * V[:, 2:3] + n[i] * V[:, 3:4]

    def space(self, p, n, G, Nc):
        """The middle one of three short straps kept half way between the other two in every body shape: a big bust takes up
        the leather under it and the two top buckles ran into each other."""
        z = [p[r[len(r) // 2], 2] for r in self.rows]
        dz = (z[0] + z[2]) / 2 - z[1]
        if G is self.G0 or self.dz0 is None:
            self.dz0 = dz
        dz -= self.dz0
        if abs(dz) < 1e-4:
            return
        bvh = BVHTree.FromPolygons([tuple(q) for q in G], [tuple(t) for t in self.L.cl.T])
        for i in self.rows[1]:
            loc, _, fi, _ = bvh.find_nearest(Vector(p[i] + (0, 0, dz)))
            tri = self.L.cl.T[fi]
            p[i], n[i] = loc, (Nc[tri] * np.array(bf.bary_of(G, tri, np.array(loc)))[:, None]).sum(0)


def belt(D, c, axis, w, mat, metal, buckle_at=0.5, size=(0.030, 0.034), **kw):
    """A strap round c with a buckle at the share buckle_at of its (first) run. Returns the runs."""
    runs = D.ring(c, axis, **kw)
    for run, closed in runs:
        D.strap(run, closed, w, mat)
    if runs and buckle_at is not None:
        run = max(runs, key=lambda r: len(r[0]))[0]
        D.buckle(run[int(round(buckle_at * (len(run) - 1)))], size[0], max(size[1], w + 0.008), metal)
    return runs


# ------------------------------------------------------------------ assembling one piece

def front_uv(ob):
    """Planar front projection (metres, as pp.world_uv) on the leather facing forward round the bust, one island per
    cup: the seam moves to the cup sides, where the grain change does not read."""
    me, (z0, z1) = ob.data, FRONT_UV["z"]
    uv = me.uv_layers.active.data
    leather = {i for i, m in enumerate(me.materials) if m and m.name.startswith("cuero_ligero") and "borde" not in m.name}
    for p in me.polygons:
        if p.material_index in leather and p.normal.y < -FRONT_UV["ny"] and z0 < p.center.z < z1:
            for li in p.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                uv[li].uv = (co.x, co.z)


def nipple_reach(body):
    """By body vertex, the most any nipple key (Pezon, Pezon_15 .. Pezon_Max: HumanBody shows the bust pair's one) moves it."""
    kb = body.data.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    out = np.zeros(len(P0))
    for k in kb:
        if k.name.startswith("Pezon"):
            out = np.maximum(out, np.linalg.norm(np.array([v.co for v in k.data]) - P0, axis=1))
    return out if out.max() > 0 else None     # the man has no nipple keys: no dome


def nearest_weights(skin, P, G):
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
    W = np.zeros((len(G), len(skin.groups)))
    for i, g in enumerate(G):
        loc, _, k, _ = bvh.find_nearest(Vector(g))
        tri = skin.T[k]
        W[i] = (skin.Wb[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0)
    return W


def assemble(name, body, rig, skin, layers, decos, mats, keys=True):
    kb = body.data.shape_keys.key_blocks
    P0 = skin.P0

    def full(P):
        NP = bf.vnormals(P, skin.T)
        parts = []
        for L in layers:
            parts += L.shape(P, NP)
        return np.vstack(parts + [D.place() for D in decos])

    decos = [D for D in decos if D.v]
    V0 = full(P0)
    assert np.isfinite(V0).all(), name
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    V = [bm.verts.new(p) for p in V0]
    off, loff = 0, []
    for L in layers:
        cl = L.cl
        loff.append(off)
        directed = {(t[k], t[(k + 1) % 3]) for t in cl.T for k in range(3)}
        for (a, b, c), m in zip(cl.T, L.mat):
            try:
                bm.faces.new((V[off + a], V[off + b], V[off + c])).material_index = int(m)
            except ValueError:      # a sliver the seam loops left twice
                pass
        wall = {v: off + cl.n + i for i, v in enumerate(L.bidx)}
        for a, b in cl.hem_edges:
            if (a, b) not in directed:      # the wall faces out: it runs the edge against its triangle
                a, b = b, a
            try:
                bm.faces.new((V[off + b], V[off + a], V[wall[a]], V[wall[b]])).material_index = L.wall_mat
            except ValueError:
                pass
        off += cl.n + len(L.bidx)
    doff = []
    for D in decos:
        doff.append(off)
        for q, m, ref, smooth in D.f:
            pts = V0[[off + j for j in q]]
            nrm = np.cross(pts[1] - pts[0], pts[2] - pts[0])
            if nrm @ (pts.mean(0) - V0[[off + j for j in ref]].mean(0)) < 0:
                q = q[::-1]
            try:
                f = bm.faces.new([V[off + j] for j in q])
            except ValueError:
                continue
            f.material_index, f.smooth = m, smooth
        off += len(D.v)
    bm.to_mesh(me)
    bm.free()
    ncloth = sum(L.cl.n + len(L.bidx) for L in layers)
    for p in me.polygons:       # leather smooth, walls and hardware flat (studs smooth, set above)
        if max(p.vertices) < ncloth:
            p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    for m in mats:
        me.materials.append(m)
    pp.world_uv(ob)
    front_uv(ob)
    ob["rareza"], ob["juego"], ob["material"] = RARITY, SET[RARITY], "Cuero"

    # weights: torso layers from the skin under them on Bust_Max (bf.set_weights), limbs from their own mix
    Ws = []
    for L in layers:
        if L.torso and "Bust_Max" in kb:
            Pm = np.array([v.co for v in kb["Bust_Max"].data])
            Ws.append(nearest_weights(skin, Pm, L.shape(Pm, bf.vnormals(Pm, skin.T))[0]))
        else:
            Ws.append(bf.mix(L.cl.S, skin.Wb, L.cl.n))
    rows = []
    for L, W in zip(layers, Ws):
        rows += [W, W[L.bidx]]
    for D in decos:
        W = Ws[layers.index(D.L)]
        if hasattr(D, "weights"):       # free geometry with its own rule (cuero_juegos.Free: hanging cloth, hoods)
            rows.append(D.weights(W))
            continue
        A = (W[np.array(D.tri)] * np.array(D.bary)[:, :, None]).sum(1)
        rows.append(A[[v[0] for v in D.v]])
    Wv = np.vstack(rows)
    for g in skin.groups:
        ob.vertex_groups.new(name=g)
    for i, w in enumerate(Wv):
        top = np.argsort(w)[::-1][:4]
        top = top[w[top] > 0.001]
        assert len(top), (name, i)
        for j in top:
            ob.vertex_groups[int(j)].add([i], float(w[j] / w[top].sum()), "REPLACE")
    used = {x.group for v in me.vertices for x in v.groups}
    for g in [g for g in ob.vertex_groups if g.index not in used][::-1]:
        ob.vertex_groups.remove(g)

    full(P0)
    if keys:
        ob.shape_key_add(name="Basis", from_mix=False)
        done = 0
        for k in kb[1:]:
            if keys is not True and k.name not in keys:
                continue
            if k.name.startswith("Pezon") and any(getattr(L, "nip", None) is not None for L in layers):
                continue    # a rigid cup: the nipple keys added on a bust key put the point and creases back (author 2026-12-08)
            P = np.array([v.co for v in k.data])
            if max(np.abs(bf.mix(L.cl.S, P - P0, L.cl.n)).max() for L in layers) < bf.MIN_KEY:
                continue
            sk = ob.shape_key_add(name=k.name, from_mix=False)
            sk.data.foreach_set("co", full(P).ravel())
            sk.value = 0.0
            done += 1
        full(P0)
        print("%s: %d claves" % (name, done))
    dense = [o + L.mls[0] for L, o in zip(layers, loff) if getattr(L, "mls", None) is not None]
    if dense:   # the nipple's fan of sub-mm triangles, welded to DOME["weld"]: Unity shades it from its own normals and drew a
        # light disc on every cup, seen from afar (author 2026-12-09, «se notan bastante los bultos de lejos»)
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.verts.ensure_lookup_table()
        nv = len(bm.verts)
        bmesh.ops.remove_doubles(bm, verts=[bm.verts[int(i)] for i in np.unique(np.concatenate(dense))], dist=DOME["weld"])
        print("%s: %d vertices del pezon soldados" % (name, nv - len(bm.verts)))
        bm.to_mesh(me)
        bm.free()
    me.calc_loop_triangles()
    print("%s: %d vertices, %d triangulos" % (name, len(me.vertices), len(me.loop_triangles)))
    return ob


# ------------------------------------------------------------------ the cuts (> 0 inside, metres)

class Ctx:
    """Body measures the cuts are written on: bf.metrics, left bone heads, torso coordinates."""

    def __init__(self, skin, rig, sex):
        self.M = bf.metrics(skin, rig)
        self.sex = sex
        self.B = {n: np.array(rig.data.bones[("Left" + n) if ("Left" + n) in rig.data.bones else n].head_local)
                  for n in ("UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Neck", "Hips")}
        u = skin.used[(skin.warm[skin.used] < 0.5) & (np.abs(skin.P0[skin.used, 0]) < 0.2)]
        z, y = skin.P0[u, 2], skin.P0[u, 1]     # side seam: mid depth of the body at each height (a level plane drifted
        self.sz = np.arange(0.0, z.max(), 0.02)  # onto the back at the hips)
        mid = [0.5 * (y[np.abs(z - c) < 0.02].min() + y[np.abs(z - c) < 0.02].max()) if (np.abs(z - c) < 0.02).any() else 0.0
               for c in self.sz]
        self.sy = np.convolve(np.pad(mid, 2, mode="edge"), np.ones(5) / 5, mode="valid")
        print("huesos: " + ", ".join("%s %s" % (k, np.round(v, 3)) for k, v in self.B.items()))

    def torso(self, P):
        """|x|, height over the crotch in bust heights (0 crotch, 1 nipple line), 0 front .. 1 back."""
        M = self.M
        f = -P[:, 1] - M["hipf"]
        return np.abs(P[:, 0]), (P[:, 2] - M["crotch"]) / M["nipH"], bf.smoothstep(-0.03, 0.03, -f)

    def side(self, G):
        return G[:, 1] - np.interp(G[:, 2], self.sz, self.sy)

    def z(self, u):
        return self.M["crotch"] + u * self.M["nipH"]


def no_limbs(d, w, arm=0.5):
    return np.minimum(d, np.minimum((arm - w("arm")) * 0.08, (0.3 - w("Head")) * 0.06))


def cut_corset(C, S):
    """Sweetheart corset: low between the breasts, up over them, down to the armpit; straps over the shoulders; pointed
    bottom."""
    def d(P, w):
        a, h, bt = C.torso(P)
        nS, nH = C.M["nipS"], C.M["nipH"]
        top = lerp(S["dip"], S["cup"], bf.smoothstep(0, nS * 0.8, a))
        top = lerp(top, S["side"], bf.smoothstep(nS * 1.3, nS * 1.8, a))
        top = lerp(top, S["back"], bt)
        dd = (top - h) * nH
        if S.get("strap"):
            dd = np.maximum(dd, np.minimum(S["strap"] / 2 - np.abs(a - nS * S.get("strap_x", 1.1)), (h - S["cup"] + 0.12) * nH))
        bot = S["bot"] + S["point"] * np.exp(-(a / 0.05) ** 2) * (1 - bt)
        dd = np.minimum(dd, (h - bot) * nH)
        if S.get("lace"):       # open front: skin between the two halves, crossed by bands of the leather itself
            g, pitch, bw = S["lace"]
            tri = np.abs(np.mod(P[:, 2] / pitch, 1.0) * 2 - 1)
            band = (bw / 2 - np.abs(a - g * tri) * pitch / np.hypot(pitch, 2 * g))
            dd = np.where(bt < 0.5, np.minimum(dd, np.maximum(a - g, band)), dd)
        return no_limbs(dd, w)
    return d


def cut_halter(C, S):
    """Crop halter: from the armpits up to a collar round the neck, bare back down to a band, keyhole over the cleavage,
    bare midriff."""
    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        xa, xn = C.B["UpperArm"][0] * 0.95, 0.035
        top = lerp(S["side"] + (S["neck"] - S["side"]) * np.clip((xa - a) / (xa - xn), 0, 1.4), S["back"], bt)
        dd = np.minimum(top - h, h - S["bot"]) * nH
        dd = np.maximum(dd, np.minimum((h - S["col"][0]) * nH, 0.060 - a))        # the collar goes round the nape
        dd = np.minimum(dd, (S["col"][1] - h) * nH)
        if S.get("key"):
            ell = np.hypot(a / S["key"][0], (h - S["key"][1]) * nH / S["key"][2])
            dd = np.where(bt < 0.5, np.minimum(dd, (ell - 1) * S["key"][0]), dd)
        return no_limbs(dd, w)
    return d


def cut_vest(C, S):
    """Vest: V neck from v[0] opening to half width v[2] at v[1], neck hole behind, armholes by the arm's weight."""
    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        v0, v1, vw = S["v"]
        o = lerp(np.minimum(vw * (h - v0) / (v1 - v0), vw * 1.15), S["nape"] * bf.smoothstep(v1 - 0.06, v1, h) - 0.01, bt)
        dd = np.minimum(a - o, (h - S["bot"]) * nH)
        dd = np.minimum(dd, (0.4 - w("Neck")) * 0.06)
        return no_limbs(dd, w, S["arm"])
    return d


def cut_cowl(C, S):
    """Scarf round the neck, lying on the collarbones and the nape."""
    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        lo = lerp(S["front"], S["back"], bt) + S["out"] * np.clip(a / 0.10, 0, 1) ** 2
        dd = np.minimum((h - lo) * nH, (S["top"] - h) * nH)
        dd = np.minimum(dd, S["x"] - a)
        return no_limbs(dd, w, 0.25)
    return d


def cut_bracer(C, S):
    def d(P, w):
        E, H = C.B["LowerArm"], C.B["Hand"]
        L = H[0] - E[0]
        s = (np.abs(P[:, 0]) - E[0]) / L
        s0 = S["s0"] - S["point"] * bf.smoothstep(-0.01, 0.03, P[:, 2] - E[2])      # points up the outer side
        dd = (s - s0) * L
        if S.get("hand"):       # glove: on over the hand; fingerless leaves the fingers out
            if not S.get("fingers"):
                dd = np.minimum(dd, (0.5 - w("finger")) * 0.05)
        else:
            dd = np.minimum(dd, (S["s1"] - s) * L)
        return np.minimum(dd, (w("arm") - 0.5) * 0.05)
    return d


def cut_shorts(C, S):
    """Waist at top; leg line from in_ (inner thigh) to out (hip side), or bf.leg_sdf's high cut (brief)."""
    def d(P, w):
        M = C.M
        a, h = np.abs(P[:, 0]), P[:, 2] - M["crotch"]
        _, _, bt = C.torso(P)
        if S.get("brief"):
            dleg = bf.leg_sdf(a, h, bt, M["hipw"], S["brief"])
        else:
            dleg = h - lerp(S["in_"], S["out"], bf.smoothstep(0.05, M["hipw"], a))
        return np.minimum(np.minimum(dleg, S["top"] - h), (0.5 - w("arm")) * 0.06)
    return d


def cut_flap(C, S):
    """Fauld: a leather panel over the hip side and the outer thigh, hung from under the belt, round bottom."""
    def d(P, w):
        M = C.M
        a, h = np.abs(P[:, 0]), P[:, 2] - M["crotch"]
        t = np.arctan2(a, -P[:, 1] - M["hipf"])
        u = (t - S["t"]) / S["half"]
        dd = np.minimum((1 - np.abs(u)) * S["half"] * 0.13, S["top"] - h)
        dd = np.minimum(dd, a - 0.075)      # the hip side only (near the body's axis, under the crotch, t is anything: a tail)
        return np.minimum(np.minimum(dd, h - (S["bot"] + S["round"] * u * u)), (0.5 - w("arm")) * 0.06)
    return d


def cut_boot(C, S):
    """Everything of the leg under the top; top higher on the outside (slant), a tab over the knee in front."""
    def d(P, w):
        a = np.abs(P[:, 0])
        _, _, bt = C.torso(P)
        K = C.B["LowerLeg"]
        top = S["top"] + S.get("slant", 0) * np.clip((a - C.B["UpperLeg"][0]) / 0.06, -1, 1)
        top = top + S.get("tab", 0) * np.exp(-((a - K[0]) / 0.04) ** 2) * (P[:, 1] < K[1])
        return np.minimum(np.minimum(top - P[:, 2], P[:, 2] - S.get("bot", -1.0)), (w("leg") - 0.5) * 0.06)
    return d


def cut_spaulder(C, S):
    """Shoulder cap: the skin inside a ball round the shoulder joint, over drop under it; side: +1 left, -1 right, 0 both."""
    def d(P, w):
        c = C.B["UpperArm"] + np.array((0.012, 0.0, 0.004))
        Q = np.abs(P[:, :1]) * (1, 0, 0) + P * (0, 1, 1)
        dd = np.minimum(S["r"] - np.linalg.norm(Q - c, axis=1), Q[:, 2] - (c[2] - S["drop"]))
        if S.get("side"):
            dd = np.where(P[:, 0] * S["side"] > 0, dd, -0.05)
        return np.minimum(dd, (0.3 - w("Head")) * 0.06)
    return d


def cup_ell(C):
    """Signed m from the cup's seam on the basis (< 0 inside the cup), front only."""
    def ell(G):
        dz = G[:, 2] - C.z(1.0)
        e = np.hypot((np.abs(G[:, 0]) - C.M["nipS"]) / CUP["rx"], dz / np.where(dz > 0, CUP["up"], CUP["lo"]))
        return np.where(C.side(G) < 0, (e - 1) * CUP["rx"], 0.05)
    return ell


def cups(C, style):
    """The cup's seams, its panel of the second leather and whether the princess seams run: redonda (one piece, no
    princess seam), partida (the princess seam runs through the nipple, the outer half of the second leather), media (a
    seam round the chest over the nipple line, the cup under it of the second leather).
    No seam is cut off with np.where: a jump in a seam's function is sliced as loops of its own (150,000-250,000
    triangles a chest)."""
    ell = cup_ell(C)
    if style == "partida":
        return [ell], lambda G: (ell(G) < 0) & (np.abs(G[:, 0]) > C.M["nipS"]), True
    if style == "media":
        line = C.z(1.0) + CUP["half"]
        return [ell, lambda G: G[:, 2] - line], lambda G: (ell(G) < 0) & (G[:, 2] < line), False
    return [ell], lambda G: ell(G) < 0, False


def seams_torso(C, princess=True, side=True):
    M = C.M
    out = [lambda G: G[:, 0]]
    if princess:
        out.append(lambda G: np.abs(G[:, 0]) - lerp(M["nipS"] * 0.62, M["nipS"],
                                                    np.clip(((G[:, 2] - M["crotch"]) / M["nipH"] - 0.3) / 0.7, 0, 1)))
    if side:
        out.append(C.side)
    return out


def limb_point(C, a, b, s, side):
    p = lerp(C.B[a], C.B[b], s).copy()
    ax = unit(C.B[b] - C.B[a])
    p[0] *= side
    ax[0] *= side
    return p, ax


# ------------------------------------------------------------------ the pieces

def mats_for(tone, scarf=False):
    col = TONES[tone]
    L = dict(adornos.LEATHER, **GRAIN)
    metal = METAL[RARITY]
    m = [pp.pbr_mat("cuero_ligero_" + tone, dict(L, col=col)),
         pp.pbr_mat("cuero_ligero_borde_" + tone, dict(L, col=tuple(c * TRIM_DARK for c in col))),
         pp.pbr_mat("cuero_ligero_metal_" + metal[0], dict(pp.SOFT["acero_borde"], col=metal[1], grain=5.0, mix=0.45,
                                                          nor=2.0, rough=(0.30, 0.70))),
         pp.pbr_mat("cuero_ligero_dos_" + tone, dict(L, col=TONE2[tone]))]
    if scarf:
        m.append(pp.pbr_mat("cuero_ligero_panuelo", dict(at.DECOR_BORDE, col=SCARF, emit=0.0, **adornos.TRIM_FABRIC), sheen=0.3))
    return m


def over_fn(z_edge, span=0.05):
    """More ease toward the piece's bottom edge, where it lies over the piece below."""
    return lambda G: OVER * (1 - bf.smoothstep(z_edge, z_edge + span, G[:, 2]))


def chest_parts(C, skin, spec):
    kind, S = spec["cut"]
    cut = {"corset": cut_corset, "halter": cut_halter, "vest": cut_vest}[kind](C, S)
    st = dict(spec.get("seams", {}))
    if spec.get("cups"):
        cs, cp, st["princess"] = cups(C, spec["cups"])
    sm = seams_torso(C, **st)
    princess = sm[1]
    panel = (lambda G: princess(G) > 0) if st.get("princess", True) and spec.get("side_panel", True) else None
    if spec.get("cups"):        # the cups are leather whatever the cut does there (no breast skin by mistake)
        cut0, ell = cut, cup_ell(C)
        cut = lambda P, w: np.maximum(cut0(P, w), no_limbs(CUP["cover"] - ell(P), w))  # noqa: E731
        sm, side = sm + cs, panel
        # no second leather inside the cup, whatever its style: half a cup in the darker leather read as a bump, a ball
        # on the breast (author 2026-12-09, «la C»); the cup's seams still tell the styles apart
        panel = lambda G: (cp(G) | (side(G) if side else False)) & (ell(G) > 0)  # noqa: E731
    L = Layer(skin, C.M, cut, spec.get("ease", 0.0032), torso=True, seams=sm, split=False, trim=spec.get("trim", TRIM_W),
              fine=(lambda G: (np.abs(G[:, 0]) < 0.035) & (C.side(G) < 0) & (G[:, 2] < C.z(0.92))) if S.get("lace") else None, panel=panel,
              extra=over_fn(C.z(S["bot"] + S.get("point", 0))) if spec.get("over", True) else None,
              dome=lambda G: bf.smoothstep(*DOME["fade"], -cup_ell(C)(G)))
    NP = bf.vnormals(skin.P0, skin.T)
    L.shape(skin.P0, NP)
    D = Deco(L)
    ax = np.array([0.0, -C.M["hipf"]])
    for u, half, w in spec.get("front_straps", ()):      # short straps buckled over the centre seam
        for run, closed in D.ring((ax[0], ax[1], C.z(u)), (0, 0, 1), -half, half, 25):
            D.strap(run, closed, w, 1)
            D.rows.append(run)
            D.buckle(run[len(run) // 2], 0.020, w + 0.007, 2)
            for k in (1, len(run) - 2):
                D.stud(run[k], 0.0028, 0.0018, 2, (0, 0, STRAP_T))
    for u, w, at_ in spec.get("belts", ()):
        belt(D, (ax[0], ax[1], C.z(u)), (0, 0, 1), w, 1, 2, buckle_at=at_, n=96)
    for u, x in spec.get("studs", ()):                   # rivets on the leather itself
        for sx in (-1, 1):
            for run, _ in D.ring((sx * x, ax[1], C.z(u)), (0, 0, 1), -0.02, 0.02, 3):
                D.stud(run[len(run) // 2], 0.0032, 0.002, 2)
    layers, decos = [L], [D]
    if spec.get("cowl"):
        W = spec["cowl"]

        def folds(G):
            a, h, bt = C.torso(G)
            hang = 1 - bf.smoothstep(W["front"], W["top"], h)
            return W["hang"] * hang + W["fold"] * np.sin((G[:, 2] - C.z(W["front"])) / W["pitch"] * 2 * math.pi
                                                         + 2.2 * np.sin(np.arctan2(G[:, 0], -G[:, 1]) * 2))
        Lc = Layer(skin, C.M, cut_cowl(C, W), W["ease"], trim=0, extra=folds, mats=(4, 4))
        Lc.shape(skin.P0, NP)
        layers.append(Lc)
    if spec.get("spaulder"):    # shoulder caps of the second leather over the straps, studs along the crest
        W = spec["spaulder"]
        Ls = Layer(skin, C.M, cut_spaulder(C, W), W["ease"], mats=(3, 1))
        Ls.shape(skin.P0, NP)
        layers.append(Ls)
        Ds = Deco(Ls)
        c = C.B["UpperArm"]
        for sx in (1, -1):
            for run, _ in Ds.ring((sx * (c[0] + 0.012), c[1], c[2] + 0.2), (0, 1, 0), -0.2, 0.2, 2 * W["studs"] + 1,
                                  front=(0, 0, -1)):
                for i in run[::2] if W["studs"] else ():
                    Ds.stud(i, 0.0034, 0.0022, 2)
        decos.append(Ds)
    return layers, decos


def chest(C, body, rig, skin, spec, tone, keys):
    layers, decos = chest_parts(C, skin, spec)
    return assemble(spec["name"], body, rig, skin, layers, decos, mats_for(tone, bool(spec.get("cowl"))), keys)


def bracers(C, body, rig, skin, spec, tone, keys):
    L = Layer(skin, C.M, cut_bracer(C, spec["cut"]), spec.get("ease", 0.003))
    NP = bf.vnormals(skin.P0, skin.T)
    L.shape(skin.P0, NP)
    D = Deco(L)
    S = spec["cut"]     # a cuff of the second leather over the elbow end
    Lc = Layer(skin, C.M, cut_bracer(C, dict(s0=S["s0"] - 0.012, s1=S["s0"] + spec.get("cuff", 0.16), point=S["point"])),
               spec.get("ease", 0.003) + 0.0035, mats=(3, 1))
    Lc.shape(skin.P0, NP)
    for side in (1, -1):
        for s, w in spec["straps"]:
            c, ax = limb_point(C, "LowerArm", "Hand", s, side)
            belt(D, c, ax, w, 1, 2, buckle_at=0.25 if side > 0 else 0.75, size=(0.018, 0.02), n=40, reach=0.08)
        for s in spec.get("studs", ()):
            c, ax = limb_point(C, "LowerArm", "Hand", s, side)
            a = -math.pi / 2 * side
            for run, _ in D.ring(c, ax, a - 0.05, a + 0.05, 3, reach=0.08):
                D.stud(run[len(run) // 2], 0.0032, 0.002, 2)
    return assemble(spec["name"], body, rig, skin, [L, Lc], [D], mats_for(tone), keys)


def legs(C, body, rig, skin, spec, tone, keys):
    M = C.M
    S = spec["cut"]
    L = Layer(skin, M, cut_shorts(C, S), spec.get("ease", 0.0022), torso=True,
              seams=[lambda G: G[:, 0], C.side] if spec.get("seams", True) else ())
    NP = bf.vnormals(skin.P0, skin.T)
    L.shape(skin.P0, NP)
    D = Deco(L)
    c = np.array([0.0, -M["hipf"], M["crotch"] + spec["belt"]["h"]])
    bw = spec["belt"]["w"]
    runs = belt(D, c, (0, 0, 1), bw, 1, 2, buckle_at=0.5, size=(0.034, bw + 0.012), n=120)
    run = max(runs, key=lambda r: len(r[0]))[0]
    for share, (w, h, d) in spec.get("pouches", ()):
        D.pouch(run[int(round(share * (len(run) - 1)))], w, h, d, 3, 2)
    if spec.get("hip_belt"):        # a second belt hanging aslant over one hip
        hb = spec["hip_belt"]
        t = math.radians(hb["tilt"])
        runs2 = belt(D, c + (0, 0, hb["dh"]), (math.sin(t), 0, math.cos(t)), hb["w"], 1, 2, buckle_at=0.42, n=120)
        run2 = max(runs2, key=lambda r: len(r[0]))[0]
        for share, (w, h, d) in hb.get("pouches", ()):
            D.pouch(run2[int(round(share * (len(run2) - 1)))], w, h, d, 3, 2)
    for side, s, w in spec.get("thigh_straps", ()):
        p, ax = limb_point(C, "LowerLeg", "UpperLeg", s, side)
        belt(D, p, ax, w, 1, 2, buckle_at=0.75 if side > 0 else 0.25, size=(0.022, 0.024), n=56, reach=0.14)
    layers = [L]
    if spec.get("flap"):
        Lf = Layer(skin, M, cut_flap(C, spec["flap"]), spec["flap"]["ease"], seams=())
        Lf.shape(skin.P0, NP)
        layers.append(Lf)
        Df = Deco(Lf)
        F = spec["flap"]
        for side in (1, -1):
            for dt in (-0.55, 0.0, 0.55):
                a = side * (F["t"] + dt * F["half"])
                for run2, _ in Df.ring(c + (0, 0, F["top"] - spec["belt"]["h"] - 0.016), (0, 0, 1), a - 0.02, a + 0.02, 3):
                    Df.stud(run2[len(run2) // 2], 0.0036, 0.0022, 2)
        return assemble(spec["name"], body, rig, skin, layers, [D, Df], mats_for(tone), keys)
    return assemble(spec["name"], body, rig, skin, layers, [D], mats_for(tone), keys)


def boots_parts(C, skin, spec):
    B = C.B
    legx = lambda G: lerp(B["Foot"][0], B["UpperLeg"][0], np.clip((G[:, 2] - B["Foot"][2]) / (B["UpperLeg"][2] - B["Foot"][2]), 0, 1))  # noqa: E731
    L = Layer(skin, C.M, cut_boot(C, spec["cut"]), spec.get("ease", 0.0045), dark=lambda G: G[:, 2] < FOOT["welt"],
              mats=spec.get("mats", (0, 1)),
              seams=[lambda G: np.where(G[:, 2] > FOOT["z"], np.abs(G[:, 0]) - legx(G), 0.05),     # front and back seams
                     lambda G: G[:, 2] - (B["Foot"][2] + 0.035),
                     lambda G: G[:, 2] - FOOT["welt"]],                                            # the welt
              extra=lambda G: FOOT["lip"] * (G[:, 2] < FOOT["welt"] + 0.001), foot=FOOT)                  # the sole's edge stands out
    NP = bf.vnormals(skin.P0, skin.T)
    L.shape(skin.P0, NP)
    D = Deco(L)
    for side in (1, -1):
        for z, w in spec["straps"]:
            K = C.B["LowerLeg"]
            if z > K[2]:
                p, ax = limb_point(C, "LowerLeg", "UpperLeg", (z - K[2]) / (C.B["UpperLeg"][2] - K[2]), side)
            else:
                p, ax = limb_point(C, "Foot", "LowerLeg", (z - C.B["Foot"][2]) / (K[2] - C.B["Foot"][2]), side)
            belt(D, p, ax, w, 1, 2, buckle_at=0.75 if side > 0 else 0.25, size=(0.022, 0.024), n=56, reach=0.14)
        h = FOOT["heel"]       # heel block under the sole (ray up from under the heel; frame: x back to front, z down)
        for run, _ in D.ring((side * B["Foot"][0], B["Foot"][1] + FOOT["heel_y"], -0.06), (1, 0, 0), -0.02, 0.02, 3,
                             front=(0, 0, 1)):
            D.box(run[len(run) // 2], h, (0, 0, 0), spec.get("mats", (0, 1))[1])
    layers = [L]
    if spec.get("cuff"):        # the top folded down: a second sheet over the first
        cz = spec["cuff"]
        cs = dict(spec["cut"], bot=spec["cut"]["top"] - cz, top=spec["cut"]["top"] + 0.003)
        Lc = Layer(skin, C.M, cut_boot(C, cs), spec.get("ease", 0.0045) + 0.004, mats=(3, 1))
        Lc.shape(skin.P0, NP)
        layers.append(Lc)
    return layers, [D]


def boots(C, body, rig, skin, spec, tone, keys):
    layers, decos = boots_parts(C, skin, spec)
    return assemble(spec["name"], body, rig, skin, layers, decos, mats_for(tone), keys)


# heights: chest cuts in bust heights over the crotch (C.torso), belts and leg lines in metres over the crotch,
# boots in metres from the floor (humano_f 1.70 m; the man's set has its own numbers)
SEEDS = {
    "m": {
        0: dict(tone="oscuro",
                chest=dict(name="cuero_jubon_m", cut=("vest", dict(v=(1.08, 1.34, 0.045), nape=0.062, bot=0.24, arm=0.35)),
                           seams=dict(princess=False, side=True), ease=0.0075,
                           front_straps=((0.45, 0.32, 0.018), (0.68, 0.32, 0.018), (0.91, 0.32, 0.018))),
                arms=dict(name="cuero_brazales_m", cut=dict(s0=0.18, s1=0.93, point=0.10), straps=((0.38, 0.016), (0.78, 0.016)),
                          studs=(0.58,)),
                legs=dict(name="cuero_pantalon_m", cut=dict(top=0.125, in_=-0.62, out=-0.62), ease=0.0045,
                          belt=dict(h=0.070, w=0.034), pouches=((0.74, (0.060, 0.065, 0.024)),)),
                feet=dict(name="cuero_botas_m", cut=dict(top=0.50, tab=0.045), ease=0.0085, cuff=0.05,
                          straps=((0.40, 0.018), (0.14, 0.018)))),
    },
}
def pick(r, table):
    """One name out of ((name, weight), ...): weak or odd options get a low weight, never dropped (author's rule)."""
    return r.choices([n for n, _ in table], [w for _, w in table])[0]


def variant(seed, rarity="Comun"):
    """The woman's set for a seed and a rarity: cut, cups, straps, buckles, studs, shoulder caps, leather tones, gloves,
    legs and boots. Rarity adds: tones, the metal (METAL), studs, shoulder caps, the cowl."""
    r = random.Random("cuero/%d/%s" % (seed, rarity))
    lvl = RARITIES.index(rarity)
    tag = "f_%s_%d" % (rarity.lower(), seed)
    tone = r.choice([t for ts in TONE_BY[:lvl + 1] for t in ts])
    # author, 2026-11-28: the chest covered and a moderate neckline at most; the open rolls (deep neckline, cleavage
    # keyhole, vest open to the belly) stay as very rare ones
    kind = pick(r, (("corse", 30), ("top", 22), ("lazo", 16), ("bustier", 16), ("palabra", 8), ("chaleco", 8)))
    studs = [(1.28, 0.075)] + [(0.36, 0.05), (0.36, 0.10), (0.50, 0.115)][:lvl]
    ch = dict(name="cuero_pecho_" + tag, cups=r.choice(CUPS), side_panel=r.random() < 0.5, studs=tuple(studs))
    nfs = r.choice((0, 2, 3, 3))
    fs = tuple((0.41 + 0.15 * k, 0.42, 0.016) for k in range(nfs))
    if kind in ("corse", "palabra", "bustier"):
        strap = 0 if kind == "palabra" else r.choice((0.028, 0.034, 0.042))
        crop = kind == "bustier"
        ch.update(cut=("corset", dict(dip=r.uniform(1.04, 1.10) if r.random() < 0.97 else 0.96, cup=1.105 + 0.02 * (not strap), side=1.06 + 0.02 * (not strap),
                                      back=1.0, bot=0.74 if crop else r.uniform(0.30, 0.34),
                                      point=-0.015 if crop else -r.uniform(0.02, 0.04), strap=strap)),   # (lower: the point crossed the belt, 442 faces)
                  front_straps=() if crop else fs, over=not crop,
                  belts=((0.775, 0.020, 0.62),) if crop and r.random() < 0.6 else ())
        if not strap:
            ch["studs"] = tuple(st for st in studs if st[0] < 1.2)
    elif kind == "lazo":
        ch.update(cut=("corset", dict(dip=1.16, cup=1.16, side=1.07, back=1.0, bot=0.31, point=-0.04,
                                      strap=r.choice((0.026, 0.030, 0.036)), lace=(0.022, r.choice((0.028, 0.034, 0.042)), 0.007))),
                  belts=((0.40, 0.022, 0.5),) if r.random() < 0.6 else ())
    elif kind == "top":
        key = pick(r, ((None, 55), ((0.026, 1.215, 0.030), 43), ((0.036, 1.06, 0.050), 2)))   # none, at the collarbones, cleavage
        ch.update(cut=("halter", dict(side=1.05, neck=1.44, back=r.uniform(0.92, 1.0), bot=r.uniform(0.70, 0.76),
                                      col=(1.40, 1.50), key=key)),
                  over=False, belts=((0.775, 0.020, 0.62),) if r.random() < 0.6 else (),
                  studs=tuple(st for st in studs if 0.8 < st[0] < 1.2))
    else:
        ch.update(cut=("vest", dict(v=(r.uniform(1.00, 1.08) if r.random() < 0.97 else 0.74, 1.40, 0.055), nape=0.058, bot=0.33, arm=0.35)),
                  belts=((0.56, r.choice((0.028, 0.040)), 0.5),), studs=())
        if r.random() < (0.25, 0.45, 0.6, 0.6)[lvl]:
            ch["cowl"] = dict(front=1.30, back=1.34, out=0.10, top=1.50, x=0.105, ease=0.006, hang=0.007, fold=0.0028,
                              pitch=0.024)
    if kind != "top" and r.random() < (0.15, 0.45, 0.70, 0.90)[lvl]:    # (the halter's collar lies where the cap would)
        ch["spaulder"] = dict(r=r.uniform(0.062, 0.074), drop=r.uniform(0.012, 0.028), ease=0.008,
                              side=pick(r, ((0, 50), (1, 30), (-1, 20))), studs=min(lvl, 2))

    s0 = pick(r, ((0.62, 35), (0.30, 40), (0.05, 20), (-0.42, 5)))      # wrist, half forearm, forearm, over the elbow
    gs = [x for x in (0.45, 0.66, 0.86) if x > s0 + 0.12]
    arms = dict(name="cuero_guantes_" + tag, cuff=r.uniform(0.10, 0.18),
                cut=dict(s0=s0, point=r.uniform(0.04, 0.12), hand=True, fingers=r.random() < 0.75),
                straps=tuple((x, 0.014) for x in r.sample(gs, r.randint(1, len(gs)))),
                studs=tuple(x + 0.10 for x in gs[:-1])[:lvl])

    lk = pick(r, (("short", 35), ("calzon_faldon", 30), ("bermuda", 25), ("calzon", 10)))
    pouch = ((0.66, (0.070, 0.080, 0.030)), (0.31, (0.050, 0.060, 0.024)), (0.62, (0.050, 0.058, 0.022)))
    legs_ = dict(name="cuero_piernas_" + tag, belt=dict(h=0.064, w=r.choice((0.026, 0.030, 0.034))),
                 pouches=tuple(r.sample(pouch[:2], r.randint(0, 2))))
    if lk == "short":
        legs_["cut"] = dict(top=0.125, in_=-r.uniform(0.035, 0.06), out=-r.uniform(0.0, 0.02))
    elif lk == "bermuda":
        legs_["cut"] = dict(top=0.125, in_=-0.135, out=-0.125)
        if r.random() < 0.5:
            legs_["thigh_straps"] = ((r.choice((1, -1)), 0.42, 0.018),)
    else:
        legs_["cut"] = dict(top=0.125, brief=dict(side=0.045, gus=(0.26, 0.40), taper=(0.6, 1.0), curve=(1.5, 1.2)))
        if lk == "calzon_faldon":
            legs_["flap"] = dict(t=1.50, half=r.uniform(0.65, 0.85), top=0.046, bot=-r.uniform(0.11, 0.17), round=0.055,
                                 ease=0.0062)
    if r.random() < 0.35:
        legs_["hip_belt"] = dict(tilt=r.choice((-11, 11)), dh=-0.012, w=0.022,
                                 pouches=(((0.84, pouch[2][1]),) if r.random() < 0.6 else ()))
    if "flap" in legs_:     # the pouches hung half behind the flaps
        legs_["pouches"] = ()
        legs_.pop("hip_belt", None)

    bk = pick(r, (("altas", 35), ("rodilla", 35), ("cortas", 30)))
    feet = dict(name="cuero_botas_" + tag, cuff=r.choice((0, 0.035, 0.045)))
    if bk == "altas":
        feet.update(cut=dict(top=r.uniform(0.69, 0.74), slant=0.022), straps=((0.66, 0.018), (0.13, 0.016))[:r.randint(1, 2)])
    elif bk == "rodilla":
        feet.update(cut=dict(top=0.505, tab=r.choice((0, 0.055))), straps=((0.40, 0.016), (0.22, 0.016))[:r.randint(1, 2)])
    else:
        feet.update(cut=dict(top=r.uniform(0.30, 0.36), slant=0.012),
                    straps=((0.27, 0.016), (0.19, 0.016), (0.11, 0.016))[:r.randint(1, 3)])
    print("variante %s: %s, pecho %s copas %s%s, guantes s0 %.2f %s, piernas %s, botas %s" % (
        tag, tone, kind, ch["cups"], " hombreras" if "spaulder" in ch else "", s0,
        "enteros" if arms["cut"]["fingers"] else "sin dedos", lk, bk))
    return dict(tone=tone, chest=ch, arms=arms, legs=legs_, feet=feet)


SLOTS = (("chest", chest), ("arms", bracers), ("legs", legs), ("feet", boots))


# ------------------------------------------------------------------ checks, sheet, export

BAR = dict(bf.BAR)
HEAVY = ("Weight_Heavy", "Hips_Wide", "Thighs_Thick", "Glutes_Big", "Muscle_High", "Waist_Wide")


def set_keys(obs, values):
    for o in obs:
        if o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]:
                k.value = values.get(k.name, 0.0)
    bpy.context.view_layer.update()


def inside(body, skin, ob, depth=0.0015):
    """Piece vertices deeper than depth behind the posed skin: (count, worst mm)."""
    dg = bpy.context.evaluated_depsgraph_get()
    eb, eo = body.evaluated_get(dg), ob.evaluated_get(dg)
    P = np.array([v.co for v in eb.to_mesh().vertices])
    eb.to_mesh_clear()
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
    N = bf.vnormals(P, skin.T)
    bad, worst = 0, 0.0
    for v in eo.to_mesh().vertices:
        loc, _, k, _ = bvh.find_nearest(v.co, 0.03)
        if loc is None:
            continue
        dd = (v.co - loc) @ Vector(N[skin.T[k]].sum(0)).normalized()
        if dd < -depth:
            bad, worst = bad + 1, max(worst, -dd)
    eo.to_mesh_clear()
    return bad, worst * 1000


def bare_cup(body, skin, ob, C):
    """Skin vertices of the cups (basis coordinates) with no leather of ob over them in the current shape and pose:
    a ray out along the skin's normal (or to the front) has to meet the piece. Has to be 0 on every bust bar."""
    dg = bpy.context.evaluated_depsgraph_get()
    eb, eo = body.evaluated_get(dg), ob.evaluated_get(dg)
    P = np.array([v.co for v in eb.to_mesh().vertices])
    eb.to_mesh_clear()
    me = eo.to_mesh()
    me.calc_loop_triangles()
    bvh = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], [tuple(t.vertices) for t in me.loop_triangles])
    eo.to_mesh_clear()
    N = bf.vnormals(P, skin.T)
    u = skin.used[(cup_ell(C)(skin.P0[skin.used]) < 0) & (skin.warm[skin.used] < 0.5)]
    front = Vector((0, -1, 0))      # (the walls of the cleavage look at each other: the bridge is in front of them)
    return sum(bvh.ray_cast(Vector(P[i] + N[i] * 0.0002), Vector(N[i]), 0.03)[0] is None
               and bvh.ray_cast(Vector(P[i]) + front * 0.0002, front, 0.15)[0] is None
               for i in u), len(u)


def poses(sex):
    import armadura_piernas as al
    out = [("T", lambda r, k: None), ("abajo", fp.arms_down), ("paso", al.pose_walk)]
    if sex == "f":
        import femenina_brazos as fb
        import femenina_piernas as fl
        out += [("guardia", fb.pose_guard), ("sentada", fl.pose_sit)]
    else:
        out += [("guardia", al.pose_fight), ("sentado", al.pose_sit)]
    return out


def measure(body, rig, skin, obs, sex, C=None):
    print("MEDIDAS: vertices de la pieza a mas de 1.5 mm bajo la piel (cantidad / peor mm)")
    bars = (0, 35, 70, 100) if sex == "f" else (0,)
    P = poses(sex)
    for bar in bars:
        set_keys([body] + obs, BAR[bar] if sex == "f" else {})
        for label, fn in P:
            pg.reset_pose(rig)
            fn(rig, 1.0)
            bpy.context.view_layer.update()
            print("  busto %3d %-8s " % (bar, label) + "  ".join("%s %d/%.1f" % ((o.name,) + inside(body, skin, o)) for o in obs))
            if sex == "f" and C and ("pecho" in obs[0].name or "jubon" in obs[0].name):
                bare = bare_cup(body, skin, obs[0], C)
                print("  busto %3d %-8s COPAS piel sin cuero %d de %d" % ((bar, label) + bare))
                assert bare[0] == 0, "breast skin without leather"
    pg.reset_pose(rig)
    for k in HEAVY:
        if k in body.data.shape_keys.key_blocks:
            set_keys([body] + obs, {k: 1.0})
            print("  clave %-13s T  " % k + "  ".join("%s %d/%.1f" % ((o.name,) + inside(body, skin, o)) for o in obs))
    set_keys([body] + obs, {})


def tiles_for(body, rig, obs, sex, seed, bust=True, tag=None):
    """Tiles of one kit: whole character (front, three quarters, back, stride, seated), close-ups, bust bar."""
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    if sex == "f":
        bf.hide_under(body)
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = 200    # ap.tile is 420 px: 840, to check each figure enlarged
    P = dict(poses(sex))
    H = 1.70 if sex == "f" else 1.80
    tag = tag or "%s%d" % (sex, seed)

    def shot(name, label, pose, rz, pivot=0.52, ortho=1.12):
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        return ap.tile(rig, rz, "%s %s" % (tag, label), os.path.join(TILES, "%s_%s.png" % (tag, name)), pivot * H, ortho * H)
    set_keys([body] + obs, BAR[35] if sex == "f" and bust else {})
    sit = "sentada" if sex == "f" else "sentado"
    shot("frente", "frente", "abajo", 0), shot("tc", "3/4", "abajo", -35), shot("espalda", "espalda", "abajo", 180)
    shot("paso", "paso", "paso", -60), shot("sit", sit, sit, -40, 0.40, 0.95), shot("guardia", "guardia", "guardia", -25)
    shot("c_pecho", "pecho", "abajo", -20, 0.70, 0.36), shot("c_cadera", "cadera", "abajo", -30, 0.53, 0.36)
    shot("c_brazo", "brazo T", "T", 0, 0.76, 0.74), shot("c_bota", "bota", "abajo", -30, 0.20, 0.44)
    shot("c_espalda", "espalda", "abajo", 160, 0.70, 0.40)
    if sex == "f" and bust:
        for bar in (0, 35, 70, 100):
            set_keys([body] + obs, BAR[bar])
            shot("b%d" % bar, "busto %d" % bar, "abajo", -35, 0.70, 0.46)
            shot("p%d" % bar, "busto %d perfil" % bar, "abajo", -90, 0.70, 0.46)
        shot("f100", "busto 100 frente", "abajo", 0, 0.72, 0.36)
        set_keys([body] + obs, {"Weight_Heavy": 1.0})
        shot("gorda", "Weight_Heavy", "abajo", -35)
    set_keys([body] + obs, {})
    pg.reset_pose(rig)


def stitch_sheet(sex):
    """The man's sheet (the woman's is stitched by cuero_hoja.py from the tiles of several seeds and rarities)."""
    t = lambda tag, names: [os.path.join(TILES, "%s_%s.png" % (tag, n)) for n in names]  # noqa: E731
    rows = []
    for seed in sorted(SEEDS[sex]):
        tag = "%s%d" % (sex, seed)
        rows += [t(tag, ("frente", "tc", "espalda", "paso", "sit", "guardia")),
                 t(tag, ("c_pecho", "c_espalda", "c_cadera", "c_brazo", "c_bota"))]
    rows = [[p for p in r if os.path.exists(p)] for r in rows]
    pg.stitch([r for r in rows if r], os.path.join(pg.GAL, "cuero_ligero_%s.png" % sex))


def export(kit, names, rename=lambda n: n):
    """One FBX per piece; rename: the object's name in the kit -> the file's and the mesh's."""
    import gotica_casco as gc
    for name in names:
        bpy.ops.wm.open_mainfile(filepath=kit)
        piece = bpy.data.objects[name]
        name = rename(name)
        piece.name = piece.data.name = name
        rig = piece.find_armature()
        for o in [o for o in bpy.data.objects if o.type == "MESH" and o != piece]:
            bpy.data.objects.remove(o)
        me = piece.data
        if me.shape_keys:       # the rest mesh is the basis key (uniforme_exportar)
            me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
            me.update()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
        fbx = os.path.join(ap.OUT, name + ".fbx")
        gc.export(rig, [piece], fbx)
        ap.verify(fbx, [name])
        o = bpy.data.objects[name]
        keys = [k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else []
        o.data.calc_loop_triangles()
        print("EXPORTADO %s: %d triangulos, %d claves (busto %d), materiales %s" % (
            name, len(o.data.loop_triangles), len(keys), sum(k.startswith("Bust") for k in keys),
            [m.name for m in o.data.materials]))


def main(args):
    global RARITY
    sex = "m" if "m" in args else "f"
    if "zarza" in args or "halcon" in args:     # the two hand-made sets (Raro, Epico)
        import cuero_juegos
        return cuero_juegos.main(args)
    if "hoja" in args:
        return stitch_sheet(sex)
    seed = next((int(a[1:]) for a in args if a[0] == "s" and a[1:].isdigit()), 0)
    RARITY = next((r for r in RARITIES if r.lower() in args), "Comun")
    spec = variant(seed, RARITY) if sex == "f" else SEEDS[sex][seed]
    tag = "f%d%s" % (seed, RARITY[0].lower()) if sex == "f" else None
    kit = os.path.join(ap.OUT, "cuero_ligero_%s_s%d%s.blend" % (sex, seed, "_" + RARITY.lower() if sex == "f" else ""))
    names = [spec[slot]["name"] for slot, _ in SLOTS]
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=kit)
        body = bpy.data.objects["humano_" + sex]
        rig = bpy.data.objects["humano_%s_rig" % sex]
        obs = [bpy.data.objects[n] for n in names]
        if "solomedir" in args:
            skin = bf.Skin(body)
            measure(body, rig, skin, obs, sex, Ctx(skin, rig, sex))
        else:
            tiles_for(body, rig, obs, sex, seed, tag=tag)
        return
    body, rig = pg.open_sex(sex)
    skin = bf.Skin(body)
    skin.nip = nipple_reach(body)
    C = Ctx(skin, rig, sex)
    kb = body.data.shape_keys.key_blocks
    keys = False if "nokeys" in args else True
    if "quick" in args:
        keys = [k.name for k in kb if k.name.startswith("Bust")] + ["Weight_Heavy"]
    only = [a for a in args if a in dict(SLOTS)] or list(spec.get("only", ()))
    obs = [fn(C, body, rig, skin, spec[slot], spec["tone"], keys) for slot, fn in SLOTS if not only or slot in only]
    sys.stdout.flush()
    if "save" in args or "export" in args:
        bpy.ops.wm.save_as_mainfile(filepath=kit)
    if keys and "nomedir" not in args:
        measure(body, rig, skin, obs, sex, C)
        sys.stdout.flush()
    if "nosheet" not in args:
        tiles_for(body, rig, obs, sex, seed, bust=bool(keys), tag=tag)
    if "export" in args:
        export(kit, [o.name for o in obs] if spec.get("only") else names)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
