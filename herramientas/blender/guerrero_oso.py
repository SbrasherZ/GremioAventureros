"""The woman's Warrior set "del Oso Gris" (medium, Norse school, Raro), on cuero_ligero's and cuero_juegos's machinery:
thick leather cuirass in lames over short mail, one big steel pauldron on the weapon side (her right), grey bear fur on the
shoulders, wide belt with a round buckle, skirt of leather strips, steel bracers, boots wrapped in fur.

    blender --background --factory-startup --python guerrero_oso.py -- [juego] [nokeys] [seed=N] [denso] [nomedir] [nosheet] [foto=frente ...] [px=N]
    ... -- [juego] chest|shoulder|arms|legs|feet ... (build only those slots)
    ... -- [juego] solohoja [foto=...] [px=N] | solomedir          (on the saved kit)
    ... -- export [nofbx] [nomapas]                  (guerrero_oso_f_juego.blend -> FBX + grey maps -> Juego)

Five objects: guerrero_{pecho,hombrera,brazales,piernas,botas}_f_oso (FBX: guerrero_<slot>_oso_f, plus
guerrero_piernas_tela_oso_f separated by `libre`). Fur is geometry (curved alpha cards of 6 triangles lying on a thick shell),
its strand map is made here (numpy); what hangs carries `libre` for Unity Cloth.
Out: salida/Armaduras/guerrero_oso_f.blend (_juego.blend with `juego`), tiles in _tiles_guerrero_oso/."""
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

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import adornos
import armadura_brazos as ab
import cuero_ligero as cl
import cuero_juegos as cj
import femenina_piernas as fl
import malla_ligera as ml

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Deco, lerp, sst = cl.Deco, cl.lerp, bf.smoothstep

RARITY, SETNAME, WEIGHT = "Raro", "del Oso Gris", "Media"
KIT = os.path.join(ap.OUT, "guerrero_oso_f.blend")
KIT_JUEGO = KIT.replace(".blend", "_juego.blend")
ALL_KEYS = False
TILES = os.path.join(ap.OUT, "_tiles_guerrero_oso")
NAMES = dict(chest="pecho", shoulder="hombrera", arms="brazales", legs="piernas", feet="botas")
TRIS = dict(chest=21600, shoulder=21000, arms=6000, legs=11400, feet=14900)      # under 75,000: the fur is the set's identity
# material slots of every piece
LEATHER, TRIM, STEEL, LEATHER2, MAIL, FURBASE, FUR, DARK, WOOL, EDGE = range(10)

EASE_CUIRASS = 0.0050
LAME_LIFT = (0.0030, 0.0066, 0.0102)     # m over the cuirass's hull, lowest lame first (the upper ones lie over the lower)
EASE_BELT = 0.0150          # over the lowest lame (cuirass + corset lift + lame = 10.5 mm)
EASE_GLOVE = 0.0028
BRACER = dict(ease=0.0050, thick=0.0028, s=(0.07, 0.90), up=0.07, crease=0.10, flare=0.0045, cuff=0.003, ridge=0.004)
PAULDRON = dict(ab.HOMBRERA, ease=0.006, stand=0.019, cap=(-14, -6, 52), reach=(68, 58), dome=0.026, lames=3, lame_h=36,
                overlap=13, flare=0.004, wrap=2, front_drop=10, rib=0.006, rib_w=9, thick=0.0045)
MANTLE = dict(c=(0.0, 0.030, 1.285), gap=0.20, top=57.0, push=(0.0080, 0.0125), nu=76, nv=14,
              bot=((-math.pi, -18), (-2.4, 14), (-1.57, 47), (-0.9, 34), (-0.35, 18), (0.25, 12), (0.9, 6), (1.57, -3), (2.3, -15), (math.pi, -18)))
CARD = dict(len=0.044, w=0.0115, step=0.0092, lift=(0.0020, 0.0068), tip=(0.0010, 0.0060))   # m: fur cards: length, half width, spacing, height at the middle and tip
FUR_TILE = 0.12             # m one tile of the shell's fur map
STRIPS = dict(hem=(0.622, 0.598), under=(0.690, 0.668), wool=0.660, w=(0.051, 0.052))     # heights of the ends, widths


# ------------------------------------------------------------------ seeds and materials

def variant(seed):
    """Small variations only (the set is the same): tones of fur and leather, strips and their ends, lames, claws."""
    r = random.Random(seed)
    if not seed:
        return dict(n=12, end="pico", tone=0, fur=0, claws=4)
    return dict(n=r.choice((10, 12, 14)), end=r.choice(("pico", "redonda", "recta")), tone=r.randrange(3), fur=r.randrange(3),
                claws=r.choice((3, 4)))


TONE = (((0.215, 0.140, 0.092), (0.395, 0.250, 0.145)), ((0.150, 0.115, 0.095), (0.330, 0.215, 0.140)), ((0.270, 0.135, 0.085), (0.420, 0.270, 0.170)))
FURS = (((0.095, 0.074, 0.058), (0.345, 0.300, 0.255), (0.760, 0.710, 0.630)), ((0.070, 0.054, 0.042), (0.260, 0.215, 0.175), (0.660, 0.580, 0.490)),
        ((0.110, 0.102, 0.096), (0.375, 0.360, 0.345), (0.800, 0.790, 0.770)))      # root, body, silver tip: the grizzly's grey brown
VAR = variant(0)
IRON, IRON_EDGE = (0.345, 0.345, 0.365), (0.50, 0.50, 0.52)        # dark hammered iron, its worn rims


def strands(px, jobs, rng, cols, wrap):
    """Draws hairs (x0, x1, y0, length, half width, bend, light, shade; pixels, root at y0, growing up) into px: r g b a nx."""
    H, W = px.shape[:2]
    root, mid, tip = (np.array(c) for c in cols)
    for x0, x1, y0, L, hw, bend, light, shade in jobs:
        L = int(L)
        t = np.arange(L) / L
        xc = x0 + (x1 - x0) * t ** 1.35 + bend * np.sin(math.pi * t)
        w = hw * (1 - t) ** 0.55 + 0.6
        off = np.arange(-int(hw) - 2, int(hw) + 3)
        ci = np.floor(xc)[:, None].astype(int) + off[None, :]
        dx = ci + 0.5 - xc[:, None]
        cov = np.clip(w[:, None] - np.abs(dx) + 0.5, 0, 1)
        rows = np.repeat(((y0 + np.arange(L)) % H if wrap else y0 + np.arange(L)).astype(int)[:, None], len(off), 1)
        if wrap:
            ci = ci % W
        else:
            ok = (ci >= 0) & (ci < W) & (rows < H)
            cov = cov * ok
            ci, rows = np.clip(ci, 0, W - 1), np.clip(rows, 0, H - 1)
        q = np.clip(dx / w[:, None], -1, 1)
        g = t[:, None, None]
        col = np.where(g < 0.5, root + (mid - root) * sst(0.0, 0.5, g), mid + (tip * light + mid * (1 - light) - mid) * sst(0.55, 1.0, g))
        col = np.clip(col * shade * (1.0 - 0.30 * q[..., None] ** 2 + 0.10 * q[..., None]), 0, 1)
        old = px[rows, ci]
        new = old.copy()
        c = cov[..., None]
        new[..., :3] = old[..., :3] * (1 - c) + col * c
        new[..., 3] = np.maximum(old[..., 3], cov)
        new[..., 4] = old[..., 4] * (1 - cov) + q * cov
        px[rows, ci] = new


def save_maps(out, px, alpha):
    n = px.shape[0]
    a = px[..., 3] if alpha else np.ones((n, n))
    im = bpy.data.images.new("oso_tmp", n, n, alpha=True)       # (pp._save drops the alpha of a colour map)
    im.colorspace_settings.name, im.alpha_mode = "sRGB", "CHANNEL_PACKED"
    im.pixels.foreach_set(np.ascontiguousarray(np.dstack([px[..., :3], a]), np.float32).ravel())
    im.filepath_raw, im.file_format = out["base"], "PNG"
    im.save()
    bpy.data.images.remove(im)
    pp._save(np.dstack([np.zeros((n, n))] * 3 + [0.14 + 0.16 * px[..., :3].mean(2)]), (n, n), out["ms"], False)
    nx = 0.75 * px[..., 4]
    nv = np.dstack([nx, np.zeros_like(nx), np.sqrt(np.maximum(1 - nx * nx, 0.05))])
    pp._save(np.dstack([0.5 * nv + 0.5, np.ones((n, n))]), (n, n), out["nor"], False)


def fur_maps(name, cols):
    """2K atlas of eight locks of hair (4 x 2, root at the bottom of each tile, alpha cut at 0.4): hairs gathered in points."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    os.makedirs(pp.MAPS, exist_ok=True)
    rng = np.random.default_rng(7)
    n, W, H = 2048, 512, 1024
    px = np.zeros((n, n, 5))
    px[..., :3] = np.array(cols[1])
    for tile in range(8):
        sub = np.zeros((H, W, 5))
        sub[..., :3] = np.array(cols[0]) + (np.array(cols[1]) - np.array(cols[0])) * np.linspace(0.2, 1.0, H)[:, None, None]
        jobs = []
        for _ in range(120):        # undercoat
            x = rng.uniform(0.12, 0.88) * W
            jobs.append((x, x + rng.normal(0, 18), 0, rng.uniform(0.30, 0.58) * H, rng.uniform(4, 7), rng.normal(0, 10), 0.15, rng.uniform(0.55, 0.85)))
        for k in range(6):          # locks: their hairs gather toward one point
            xr, ln = (0.14 + 0.72 * (k + rng.uniform(0.2, 0.8)) / 6) * W, rng.uniform(0.62, 0.97)
            xt, be = xr + rng.normal(0, 0.09) * W, rng.normal(0, 22)
            for _ in range(30):
                jobs.append((xr + rng.normal(0, 0.065) * W, xt + rng.normal(0, 9), 0, ln * rng.uniform(0.72, 1.0) * H, rng.uniform(3.2, 6.0), be + rng.normal(0, 7),
                             rng.uniform(0.35, 1.0), rng.uniform(0.72, 1.22)))
        long_ = jobs[120:]
        rng.shuffle(long_)
        strands(sub, jobs[:120] + list(long_), rng, cols, False)
        r, c = tile // 4, tile % 4
        px[r * H:(r + 1) * H, c * W:(c + 1) * W] = sub
    save_maps(out, px, True)
    return out


def hide_maps(name, cols):
    """2K tiling map of the fur lying on the shell (FUR_TILE wide, hairs along +v)."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    os.makedirs(pp.MAPS, exist_ok=True)
    rng = np.random.default_rng(3)
    n = 2048
    px = np.zeros((n, n, 5))
    px[..., :3] = np.array(cols[0])
    jobs = []
    for _ in range(520):        # locks of hairs, as in the cards
        x, y, ln, lean = rng.uniform(0, n), rng.uniform(0, n), rng.uniform(380, 680), rng.normal(0, 60)
        be = rng.normal(0, 20)
        for _ in range(12):
            x0 = x + rng.normal(0, 30)
            jobs.append((x0, x + lean + rng.normal(0, 9), y + rng.normal(0, 40), ln * rng.uniform(0.7, 1.0), rng.uniform(3, 6), be + rng.normal(0, 7), rng.uniform(0.1, 0.7), rng.uniform(0.7, 1.1)))
    strands(px, jobs, rng, cols, True)
    save_maps(out, px, False)
    return out


def mail_maps(name):
    """The kit's mail (fl.mail_maps: 512 px, 12 rings) at 2K with 8 rings a tile, under its own names."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if not all(os.path.exists(p) for p in out.values()):
        keep, dst = (fl.MAIL_RINGS, pp.MAPS), pp.MAPS
        fl.MAIL_RINGS, pp.MAPS = (8, 2048, 0.25), os.path.join(dst, "_oso_tmp")
        try:
            made = fl.mail_maps()
        finally:
            fl.MAIL_RINGS, pp.MAPS = keep
        for q in out:
            os.replace(made[q], out[q])
    return out


def iron_maps(name, col, rough, seed):
    """2K tiling map of hammered iron (IRON_TILE wide): overlapping hammer dents, soot in the hollows, worn crests, fine scratches."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    rng = np.random.default_rng(seed)
    n = 2048
    h = np.full((n, n), 9.0)
    for _ in range(420):        # each blow a shallow bowl; where two meet, a soft ridge
        x, y, r, r1 = rng.integers(0, n), rng.integers(0, n), 260, rng.uniform(95, 150)
        q = np.arange(-r, r + 1)
        dx, dy = np.meshgrid(q + rng.normal(0, 0.3), q * rng.uniform(0.85, 1.18))
        ix = np.ix_((y + q) % n, (x + q) % n)
        h[ix] = np.minimum(h[ix], (dx ** 2 + dy ** 2) / r1 ** 2 + rng.uniform(0, 0.35))
    h = np.minimum(h, 2.2)
    f = np.fft.fftfreq(n)
    k = np.hypot(*np.meshgrid(f, f))

    def noise(scale, power):
        z = np.fft.ifft2(np.fft.fft2(rng.normal(size=(n, n))) * np.exp(-(k * scale) ** 2) / np.maximum(k, 1 / n) ** power).real
        return (z - z.mean()) / z.std()
    h = np.fft.ifft2(np.fft.fft2(h) * np.exp(-(k * 30) ** 2)).real
    h = (h - h.mean()) / h.std()
    cloud, grit = noise(3, 1.1), noise(2.2, 0.0)
    scr = np.fft.ifft2(np.fft.fft2((rng.random((n, n)) > 0.9993) * 1.0) * np.exp(-(np.outer(f, np.ones(n)) * 220) ** 2 - (np.outer(np.ones(n), f) * 1.6) ** 2)).real
    scr = np.clip(scr / scr.max() * 2 - 0.4, 0, 1)
    tone = 1.0 + 0.055 * np.clip(h, -2, 2) + 0.10 * np.clip(cloud, -2, 2) + 0.025 * grit + 0.25 * scr
    rgb = np.clip(np.array(col)[None, None] * tone[..., None] * (1 + 0.025 * np.clip(cloud, -1, 2)[..., None] * np.array((1.0, 0.2, -1.0))), 0, 1)
    pp._save(np.dstack([rgb, np.ones((n, n))]), (n, n), out["base"], True)
    smooth = 1 - (rough[0] + (rough[1] - rough[0]) * np.clip(0.5 - 0.08 * h + 0.20 * cloud + 0.10 * grit, 0, 1))
    pp._save(np.dstack([np.ones((n, n))] * 3 + [np.clip(smooth + 0.12 * scr, 0, 1)]), (n, n), out["ms"], False)
    H = h * 6.0 + 0.10 * grit - 0.8 * scr
    gx, gy = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) / 2, (np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2
    nv = np.dstack([-gx, -gy, np.ones_like(gx)])
    nv /= np.linalg.norm(nv, axis=2, keepdims=True)
    pp._save(np.dstack([0.5 * nv + 0.5, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


IRON_TILE = 0.16        # m


def mats(_set=None):
    d, l2 = TONE[VAR["tone"]]
    L = dict(adornos.LEATHER, **dict(cl.GRAIN, grain=5.5, nor=1.9, rough=(0.58, 0.95)))      # (nor 2.6 read as elephant skin on a big bust; rough 0.30 as plastic)
    tag = "_t%d" % VAR["tone"]      # every tone its own files: "oso_cuero" + "2" was the second leather's name, and a seed wrote over the set's maps
    ftag = "" if not VAR["fur"] else "_f%d" % VAR["fur"]
    steel = lambda n, col, rough: pp.pbr_mat("oso_" + n, dict(pp.SOFT["acero"], col=col, grain=4.0, mix=0.40, nor=1.2, rough=rough))  # noqa: E731
    root, mid, _ = FURS[VAR["fur"]]
    m = [pp.pbr_mat("oso_cuero" + tag, dict(L, col=d)),
         pp.pbr_mat("oso_ribete" + tag, dict(L, col=tuple(c * 0.50 for c in d), nor=1.4, mix=0.5)),
         pp.pbr_mat("oso_hierro", dict(pp.SOFT["acero"], col=IRON, maps=iron_maps("oso_hierro", IRON, (0.36, 0.70), 8), rep=1 / IRON_TILE, nor=0.45)),
         pp.pbr_mat("oso_cuero2" + tag, dict(L, col=l2)),
         pp.pbr_mat("oso_malla", dict(fl.MAIL_MAT, maps=mail_maps("oso_malla"), rep=15.0, nor=1.0, emit=0.0)),
         pp.pbr_mat("oso_piel_base" + ftag, dict(maps=hide_maps("oso_piel_base" + ftag, FURS[VAR["fur"]]), rep=1.0, nor=0.8, metal=0.0, emit=0.0, col=mid), sheen=0.15),
         pp.pbr_mat("oso_pelo" + ftag, dict(maps=fur_maps("oso_pelo" + ftag, FURS[VAR["fur"]]), rep=1.0, nor=0.8, metal=0.0, emit=0.0, col=mid), sheen=0.15),
         steel("acero_oscuro", (0.12, 0.12, 0.135), (0.45, 0.80)),
         pp.pbr_mat("oso_lana", dict(at.DECOR_BORDE, col=(0.12, 0.20, 0.32), emit=0.0, src="poly_wool_herringbone", rep=3.0, nor=2.0, mix=0.8, grain=4.0, rough=(0.7, 1.0)), sheen=0.3),
         pp.pbr_mat("oso_hierro_borde", dict(pp.SOFT["acero_borde"], col=IRON_EDGE, maps=iron_maps("oso_hierro_borde", IRON_EDGE, (0.40, 0.62), 9), rep=1 / IRON_TILE, nor=0.35))]
    nt = m[FUR].node_tree       # alpha clip (URP Lit: Alpha Clipping 0.4, two sides)
    if not any(x.type == "MATH" and x.operation == "GREATER_THAN" for x in nt.nodes):
        bsdf = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED")
        base = next(x for x in nt.nodes if x.type == "TEX_IMAGE" and x.image.filepath.endswith("_base.png"))
        cut = nt.nodes.new("ShaderNodeMath")
        cut.operation, cut.inputs[1].default_value = "GREATER_THAN", 0.4
        nt.links.new(base.outputs["Alpha"], cut.inputs[0])
        nt.links.new(cut.outputs[0], bsdf.inputs["Alpha"])
    return m


# ------------------------------------------------------------------ geometry carried by the skin

class Ghost:
    """The whole skin as a Layer without faces: what rides on the skin itself (plates, fur) finds the current body shape here.
    Its vertices are loose; malla_ligera.lighten drops them."""
    torso = False

    def __init__(self, skin):
        self.skin, u = skin, np.array(skin.used)
        self.cl = types.SimpleNamespace(n=len(u), T=np.zeros((0, 3), int), hem_edges=[], S=(np.arange(len(u)), u, np.ones(len(u))))
        self.mat, self.wall_mat, self.bidx = [], 0, np.zeros(0, int)
        self.shape(skin.P0, None)
        self.base = self.last

    def shape(self, P, NP):
        self.last = (P, NP)
        return P[self.cl.S[1]], np.zeros((0, 3))


class Carrier:
    """Free geometry (duck-typed cl.Deco) carried by nodes Q on the skin: each vertex moves with the mix (idx, w) of its nodes'
    skin displacement, evened over the nodes' links. W: weights per vertex (groups of the skin)."""

    def __init__(self, ghost, keep=None):
        self.L, self.skin = ghost, ghost.skin
        self.V, self.f, self.idx, self.W, self.uv, self.nrm = [], [], [], [], [], []
        self.Q, self.links, self.rounds, self.stiff = [], [], 0, []       # stiff: runs of vertices that move as one (a brooch)
        self.clear = 0.0        # m: in every body shape the vertices stay this far over the skin (a big bust came up through the fur)
        self.keep = keep        # faces of the skin the nodes may hold to

    @property
    def v(self):
        return self.V

    def add(self, V, F, nodes, W, uv=None, solid=True, nrm=None):
        """V n x 3 (rest), F [(tuple, mat)], nodes: node of each vertex, W n x groups."""
        b = len(self.V)
        ref = tuple(range(b, b + len(V)))
        self.V += [tuple(p) for p in V]
        self.idx += [int(k) for k in nodes]
        self.W += list(W)
        self.uv += list(uv) if uv is not None else [(-9.0, -9.0)] * len(V)
        self.nrm += list(nrm) if nrm is not None else [(0.0, 0.0, 0.0)] * len(V)
        self.f += [(tuple(b + i for i in q), m, ref if solid else tuple(b + i for i in q), True) for q, m in F]

    def bind(self):
        Q, T = np.array(self.Q), self.skin.T
        if self.keep is not None:
            T = T[self.keep[T].all(1)]
        P0 = self.skin.P0
        bvh = BVHTree.FromPolygons([tuple(p) for p in P0], [tuple(t) for t in T])
        hit = [bvh.find_nearest(Vector(q)) for q in Q]
        self.tri = np.array([T[k] for _, _, k, _ in hit])
        self.bary = np.array([bf.bary_of(P0, t, np.array(loc)) for t, (loc, _, _, _) in zip(self.tri, hit)])
        self.p0 = (P0[self.tri] * self.bary[:, :, None]).sum(1)
        self.Va, self.Wa, self.ia = np.array(self.V), np.array(self.W), np.array(self.idx)
        self.la = np.array(self.links).reshape(-1, 2).astype(int)
        self.Tk = T
        self.rest = self.over(P0, self.Va)[0] if self.clear else None
        return self

    def over(self, P, V):
        """Distance of V over the skin P (signed, along its normals) and those normals."""
        bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in self.Tk])
        N = bf.vnormals(P, self.skin.T)
        d, n = np.zeros(len(V)), np.zeros((len(V), 3))
        for k, v in enumerate(V):
            loc, _, f, _ = bvh.find_nearest(Vector(v))
            t = self.Tk[f]
            q = (N[t] * bf.bary_of(P, t, np.array(loc))[:, None]).sum(0)
            n[k] = q / max(np.linalg.norm(q), 1e-9)
            d[k] = (v - np.array(loc)) @ n[k]
        return d, n

    def place(self):
        D = (self.L.last[0][self.tri] * self.bary[:, :, None]).sum(1) - self.p0
        if self.rounds and len(self.la):
            a, b = np.concatenate([self.la[:, 0], self.la[:, 1]]), np.concatenate([self.la[:, 1], self.la[:, 0]])
            deg = np.maximum(np.bincount(a, minlength=len(D)), 1)
            for _ in range(self.rounds):
                D = 0.5 * D + 0.5 * np.stack([np.bincount(a, D[b, c], len(D)) for c in range(3)], 1) / deg[:, None]
        V = self.Va + D[self.ia]
        if self.clear and np.abs(D).max() > 1e-6:
            for _ in range(2):
                d, n = self.over(self.L.last[0], V)
                V = V + n * np.maximum(np.minimum(self.rest, self.clear) - d, 0)[:, None]
            for a, b in self.stiff:
                V[a:b] = self.Va[a:b] + (V[a:b] - self.Va[a:b]).mean(0)
        return V

    def weights(self, _):
        return self.Wa


def posed(body, rig, fn):
    """Skin vertices and bone matrices (by skin group) in a pose; leaves the rig posed."""
    pg.reset_pose(rig)
    fn(rig, 1.0)
    bpy.context.view_layer.update()
    e = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    P = np.array([v.co for v in e.to_mesh().vertices])
    e.to_mesh_clear()
    return P


def bone_mats(rig, groups):
    return np.array([np.array(rig.pose.bones[g].matrix @ rig.data.bones[g].matrix_local.inverted()) if g in rig.pose.bones else np.eye(4) for g in groups])


def unpose(V, W, M):
    A = np.einsum("ng,gij->nij", W / W.sum(1)[:, None], M)
    return np.einsum("nij,nj->ni", np.linalg.inv(A), np.hstack([V, np.ones((len(V), 1))]))[:, :3]


def grid_normals(G):
    du = np.gradient(G, axis=0)
    dv = np.gradient(G, axis=1)
    N = np.cross(du, dv)
    return N / np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9)


def shell(G, N, thick, mat, edge=None, closed=False, skip=(), inner=99):
    """Plate from its outer grid G (nu, nv, 3) and outward normals N: outer and inner faces and the walls. edge: material of the
    rim columns/rows faces (a worn bright edge). Returns V, F, node of each vertex (index into the grid)."""
    nu, nv = G.shape[:2]
    idx = lambda i, j: (i % nu) * nv + j   # noqa: E731
    V = np.vstack([G.reshape(-1, 3), (G - N * thick).reshape(-1, 3)])
    o, F = nu * nv, []
    for i in range(nu if closed else nu - 1):
        for j in range(nv - 1):
            q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
            rim = edge is not None and ((j == 0 and "lo" not in skip) or (j == nv - 2 and "hi" not in skip) or (not closed and i in (0, nu - 2)))
            F.append((q, edge if rim else mat))
            if j < inner or j >= nv - 1 - inner or (not closed and (i < inner or i >= nu - 1 - inner)):
                F.append((tuple(o + k for k in q[::-1]), mat))
    em = mat if edge is None else edge
    for i in range(nu if closed else nu - 1):
        for j in (0, nv - 1):
            F.append(((idx(i, j), idx(i + 1, j), o + idx(i + 1, j), o + idx(i, j)), em))
    if not closed:
        for j in range(nv - 1):
            for i in (0, nu - 1):
                F.append(((idx(i, j), idx(i, j + 1), o + idx(i, j + 1), o + idx(i, j)), em))
    node = np.tile(np.arange(nu * nv), 2)
    return V, F, node


def rim_cols(n, half, w=0.0045):
    """Column positions -1..1 of a plate of half width `half` (m): the first and last cells are the rim, w wide."""
    e = 1 - w / half
    return np.concatenate([[-1.0], np.linspace(-e, e, n - 2), [1.0]])


def sample(G, u, v, closed=False):
    nu, nv = G.shape[:2]
    i, j = int(math.floor(u)), int(min(max(v, 0), nv - 1.001))
    fu, fv = u - i, v - j
    at_ = (lambda k: k % nu) if closed else (lambda k: min(max(k, 0), nu - 1))
    a, b = at_(i), at_(i + 1)
    return (G[a, j] * (1 - fu) + G[b, j] * fu) * (1 - fv) + (G[a, j + 1] * (1 - fu) + G[b, j + 1] * fu) * fv


def inlay(G, N, pts, w, t, mat, closed=False):
    """A tapering raised line (roof section) along pts (u, v in grid cells): a claw's mark. V, F, nodes."""
    nu, nv = G.shape[:2]
    P = np.array([sample(G, u, v, closed) for u, v in pts])
    Q = np.array([sample(N, u, v, closed) for u, v in pts])
    d = np.gradient(P, axis=0)
    side = np.cross(Q, d)
    side /= np.linalg.norm(side, axis=1, keepdims=True)
    V, F, nd = [], [], []
    m = len(pts)
    for k in range(m):
        x = k / (m - 1)
        ww = w * (0.10 + math.sin(math.pi * min(1.0, 0.16 + 0.84 * x)) ** 0.8)
        V += [P[k] - side[k] * ww - Q[k] * 0.0006, P[k] + Q[k] * t * (0.3 + 0.7 * ww / w), P[k] + side[k] * ww - Q[k] * 0.0006]
        nd += [(int(round(pts[k][0])) % nu) * nv + int(round(min(max(pts[k][1], 0), nv - 1)))] * 3
    for k in range(m - 1):
        for r in range(2):
            F.append(((3 * k + r, 3 * k + 3 + r, 3 * k + 4 + r, 3 * k + 1 + r), mat))
    V = np.array(V)
    return V, outward(F, V, Q.mean(0)), nd


def disc(p, n, profile, m, mat):
    """A turned solid at p along n (rivet, boss, brooch)."""
    n = Vector(n).normalized()
    a = n.orthogonal().normalized()
    b = n.cross(a)
    V, F = [], []
    for r, z in profile:
        V += [np.array(Vector(p) + a * (r * math.cos(2 * math.pi * k / m)) + b * (r * math.sin(2 * math.pi * k / m)) + n * z) for k in range(m)]
    V.append(np.array(Vector(p) + n * profile[-1][1]))
    for j in range(len(profile) - 1):
        for k in range(m):
            F.append(((j * m + k, j * m + (k + 1) % m, (j + 1) * m + (k + 1) % m, (j + 1) * m + k), mat))
    o = (len(profile) - 1) * m
    for k in range(m):
        F.append(((o + k, o + (k + 1) % m, len(V) - 1), mat))
    V, c = np.array(V), np.array(Vector(p) - n * 0.002)
    return V, [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ (V[list(q)].mean(0) - c) > 0 else q[::-1], mt) for q, mt in F]


def card(r, path, L, w, k=1.0):
    """One lock of fur: a card of three quads lying along the surface. path(d) -> (point, normal, flow) at d metres from the
    root. V (8), F, uv, normals (the surface's: lit as one coat, not as leaves)."""
    L *= r.choice((0.62, 0.8, 0.95, 1.0, 1.1, 1.28)) * r.uniform(0.92, 1.08)
    w *= r.uniform(0.85, 1.2)
    lift, tip = r.uniform(*CARD["lift"]) * k, r.uniform(*CARD["tip"]) * k
    tile, flip = r.randrange(8), r.random() < 0.5
    u0, u1, v0 = (tile % 4) / 4 + 0.004, (tile % 4 + 1) / 4 - 0.004, (tile // 4) / 2 + 0.002
    V, uv, nrm, N0 = [], [], [], None
    for x in (0.0, 0.34, 0.68, 1.0):
        p, n, f = path(x * L)
        f = f - n * (f @ n)
        f /= max(np.linalg.norm(f), 1e-9)
        sd = np.cross(n, f)
        c = p + n * (-0.0012 * (1 - x) + lift * math.sin(math.pi * min(1.0, 0.15 + 0.85 * x)) + tip * x)
        ww = w * (0.85 + 0.15 * math.sin(math.pi * x))
        m = n * 0.85 + f * 0.22
        for e in (-1, 1):
            V.append(c + sd * (e * ww))
            uv.append((u1 if (e > 0) != flip else u0, v0 + 0.494 * x))
            nrm.append(m / np.linalg.norm(m))
        N0 = n if N0 is None else N0
    F = [((2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1), FUR) for i in range(3)]
    return np.array(V), outward(F, np.array(V), N0), uv, np.array(nrm)


def piece(slot, body, rig, skin, layers, decos, keys):
    cj.mats = mats
    ob = cj.piece("guerrero_%s_f_oso" % NAMES[slot], "oso", body, rig, skin, layers, decos, keys)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"] = RARITY, SETNAME, "Cuero", WEIGHT
    uv, nrm = np.full((len(ob.data.vertices), 2), -9.0), np.zeros((len(ob.data.vertices), 3))
    off = 0
    for L in layers:
        if hasattr(L, "fur_uv"):
            uv[off:off + L.cl.n] = L.fur_uv
            uv[off + L.cl.n:off + L.cl.n + len(L.bidx)] = L.fur_uv[L.bidx]
        off += L.cl.n + len(L.bidx)
    for D in [D for D in decos if D.v]:
        if getattr(D, "uv", None):
            uv[off:off + len(D.v)], nrm[off:off + len(D.v)] = D.uv, D.nrm
        off += len(D.v)
    ob.data.attributes.new("n_pelo", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", nrm.ravel())
    if slot in ("shoulder", "arms", "chest", "feet"):        # the plates' walls and linings all face out (Unity culls the back)
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.material_index in dict(chest=(DARK,), feet=(LEATHER2,)).get(slot, (STEEL, EDGE, FURBASE, LEATHER)) and len(f.verts) == 4])
        bm.to_mesh(ob.data)
        bm.free()
    tag = np.zeros((len(ob.data.vertices), 3))
    off = sum(L.cl.n + len(L.bidx) for L in layers)
    for D in [D for D in decos if D.v]:
        if hasattr(D, "tag"):
            tag[off:off + len(D.v), 0], tag[off:off + len(D.v), 1] = D.tag
            tag[off:off + len(D.v), 2] = getattr(D, "top", D.V[:, 2].max()) - D.V[:, 2]
        off += len(D.v)
    b = ob.data.attributes.new("tira", "FLOAT_VECTOR", "POINT")
    b.data.foreach_set("vector", tag.ravel())
    a = ob.data.attributes.new("uv_pelo", "FLOAT2", "POINT")      # malla_ligera re-projects the UVs: put back after it
    a.data.foreach_set("vector", uv.ravel())
    fur_uv(ob)
    return ob


def fur_uv(ob):
    """The fur's own UVs (malla_ligera projects every face again)."""
    me = ob.data
    uv = np.zeros(len(me.vertices) * 2)
    me.attributes["uv_pelo"].data.foreach_get("vector", uv)
    uv = uv.reshape(-1, 2)
    layer = me.uv_layers.active.data
    for p in me.polygons:
        if p.material_index in (FUR, FURBASE) and (uv[list(p.vertices)] > -8).all():
            q = uv[list(p.vertices)].copy()
            if p.material_index == FURBASE and np.ptp(q[:, 0]) > BOOT_TURNS / 2:      # the seam at the back of a leg
                q[q[:, 0] < q[:, 0].max() - BOOT_TURNS / 2, 0] += BOOT_TURNS
            for li, x in zip(p.loop_indices, q):
                layer[li].uv = x


def fur_normals(ob):
    """The cards take the coat's normals (custom normals: the FBX carries them)."""
    me = ob.data
    nrm = np.zeros(len(me.vertices) * 3)
    me.attributes["n_pelo"].data.foreach_get("vector", nrm)
    nrm = nrm.reshape(-1, 3)
    if not np.abs(nrm).max() > 0:
        return
    N = np.array([c.vector for c in me.corner_normals])
    li = np.array([x.vertex_index for x in me.loops])
    mine = np.linalg.norm(nrm[li], axis=1) > 0.5
    N[mine] = nrm[li][mine]
    me.normals_split_custom_set([tuple(x) for x in N])


BOOT_TURNS = 3      # tiles of the shell's fur round a leg


# ------------------------------------------------------------------ chest: mail, cuirass, waist lames

def cut_waist(C, lo, hi, point):
    """One lame round the waist between bust heights lo and hi, its lower edge dipping to a point in front."""
    def d(P, w):
        a, h, bt = C.torso(P)
        b = lo + point * np.exp(-(a / 0.075) ** 2) * (1 - bt)
        t = hi + 0.4 * point * np.exp(-(a / 0.075) ** 2) * (1 - bt)
        return cl.no_limbs(np.minimum(t - h, h - b) * C.M["nipH"], w)
    return d


LAMES = ((0.335, 0.50, -0.045), (0.455, 0.700, -0.045))      # waist
# cuirass, from under the bust up: lower edge and top (bust heights), drop of the edge in front, lift (m, over the corset's) at the edge and at the top
BANDS = ((0.635, 0.895, -0.030, 0.0078, 0.0), (0.862, 1.095, -0.022, 0.0048, 0.0), (1.070, 9.0, -0.025, 0.0048, 0.0030))


class Supple(cj.Even):
    """The cuirass: its change on a big bust evened over the cups and put out of the skin again (a crease ran across the left one)."""

    def shape(self, P, NP):
        G, wall = super().shape(P, NP)
        if self.base is None or P is self.skin.P0 or np.abs(G - self.base[0]).max() < 0.02:
            return G, wall
        G0, c = self.base[0], self.cl
        zone = (G0[:, 1] < 0.02) & (G0[:, 2] > 1.06) & (G0[:, 2] < 1.36) & ~c.border
        D = (G - G0) * sst(1.125, 1.185, G0[:, 2])[:, None]      # its foot stays under the top lame: a big bust hangs over it
        bf.EASE, bf.FACE_EASE = self.ease + 0.0035, self.ease * 0.7 + 0.0035        # (over the shirt and its own lift)
        for rounds in (40, 12, 4):
            for _ in range(rounds):
                mean = np.stack([np.bincount(c.ei, D[c.ej, k], c.n) for k in range(3)], 1) / c.deg[:, None]
                D[zone] = 0.4 * D[zone] + 0.6 * mean[zone]
            G = c.out_of_skin(G0 + D, P, None, sub=np.where(zone)[0])
            D = G - G0
        self.last = (G, bf.vnormals(G, c.T))
        return G, wall


class Band(cl.Layer):
    """A band of the cuirass, cut level out of the whole cuirass (master, not part of the piece) where field > 0 and lifted along its
    normals; in every body shape it moves with it, so the bands keep their overlaps. (Cut on the skin, each shaped on its own, the edges
    over the valley of the breasts came out with barbs and the bands would cross on a big bust.)"""
    torso = True

    def __init__(self, master, field, lift, mats, fine=0):
        self.master, self.skin, m = master, master.skin, master.cl
        G, T, base = master.base[0], m.T, [{i: 1.0} for i in range(m.n)]
        for _ in range(fine):       # finer triangles along the cut: on the master's, a plate's round corners came out as an octagon
            base, T = bf.refine(base, T, (np.abs(field(bf.mix(bf.sparse(base, len(base)), G, len(base)))[T]) < 0.005).any(1))
            T = np.array(T)
        E = np.unique(np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0)
        keep, bf.SNAP_T = bf.SNAP_T, 0.02       # (the skin's own snapping of near cuts leaves the edge jagged)
        rows, tris = bf.clip(types.SimpleNamespace(E=E, T=T), field(bf.mix(bf.sparse(base, len(base)), G, len(base))))[:2]
        bf.SNAP_T = keep
        out = []
        for r in rows:
            q = {}
            for k, w in r.items():
                for j, v in base[k].items():
                    q[j] = q.get(j, 0.0) + w * v
            out.append(q)
        rows = out
        self.Sm = bf.sparse(rows, len(rows))
        own = [{} for _ in range(m.n)]
        for i, j, v in zip(*m.S):
            own[i][j] = own[i].get(j, 0.0) + v
        skin_rows = []
        for r in rows:
            q = {}
            for k, w in r.items():
                for j, v in own[k].items():
                    q[j] = q.get(j, 0.0) + w * v
            skin_rows.append(q)
        self.cl = bf.Cloth(self.skin, master.cl.M, skin_rows, np.array(tris))
        self.ease, self.foot = master.ease, None
        self.mat, self.wall_mat = np.full(len(tris), mats[0]), mats[1]
        self.bidx = np.where(self.cl.border)[0]
        self.lift = lift(bf.mix(self.Sm, G, self.cl.n))
        self.off = self.lift + cj.CORSET_LIFT
        self.last = self.base = None
        self.shape(self.skin.P0, None)

    def shape(self, P, NP):
        m = self.master
        if P is self.skin.P0:
            Gm, Nm = m.base[:2]
        else:
            if m.shaped is not P:
                m.shape(P, NP)
            Gm, Nm = m.last
        N = bf.mix(self.Sm, Nm, self.cl.n)
        N /= np.linalg.norm(N, axis=1)[:, None]
        G = bf.mix(self.Sm, Gm, self.cl.n) + N * self.lift[:, None]
        self.last = (G, bf.vnormals(G, self.cl.T))
        wall = (G - N * (self.ease + self.off - 0.0001)[:, None])[self.bidx]
        if P is self.skin.P0:
            self.base = (*self.last, wall)
        return G, wall


class Plate(Band):
    """An iron plate riveted on a layer of leather: cut out of its surface and lifted over it."""

    def __init__(self, master, field, lift):
        self.depth = lift
        super().__init__(master, field, lambda G: np.full(len(G), lift), (STEEL, EDGE), 2)

    def shape(self, P, NP):
        G, wall = super().shape(P, NP)
        wall = G[self.bidx] - self.last[1][self.bidx] * (min(self.depth, 0.0045) + 0.0010)
        self.base = self.base and (*self.base[:2], wall if P is self.skin.P0 else self.base[2])
        return G, wall


def rim(L, w, t, mat=None):
    """Rolled rim over a plate's whole edge."""
    return cj.edging(L, w, EDGE if mat is None else mat, step=0.006, t=t)


def rivets(D, rays, r=0.0042, h=0.0026):
    """Round headed rivets where the rays (origin, direction) meet the plate."""
    for o, d in rays:
        loc, _, f, _ = D.bvh.ray_cast(Vector(o), Vector(d))
        if loc is None:
            print("remache sin placa", np.round(o, 3))
            continue
        t = D.L.cl.T[f]
        i = len(D.tri)
        b = bf.bary_of(D.G0, t, np.array(loc))
        D.tri += [t, t]
        D.bary += [b, 0.9 * b + 0.1 * np.array((1.0, 0, 0))]
        D.pv += [i, i]
        D.nx += [i + 1, i + 1]
        D.stud(i, r, h, EDGE, m=8)


def super_field(x, z, hx, hz, p=4.0):
    """Signed distance like field (m) of a rounded rectangle of half sides hx, hz."""
    return (1 - ((np.abs(x) / hx) ** p + (np.abs(z) / hz) ** p) ** (1 / p)) * min(hx, hz)


# iron on the chest: (middle height, half height, half width m, drop of the lower edge in front, lift m); the lower one first
CHEST_PLATES = ((1.085, 0.080, 0.122, -0.030, 0.0086), (1.235, 0.105, 0.102, -0.022, 0.0122))
# on the waist, each side: lame it lies on, heights, half angle and its middle angle, lift
SIDE_PLATES = ((0, 0.358, 0.447, 0.53, 1.03, 0.0034), (1, 0.484, 0.676, 0.50, 1.00, 0.0034))      # (no further back: the hanging bracers lie there)


class Still(cj.Even):
    """A lame that does not move with the bust (a key that leaves the hips alone): a big bust rests over its top edge; following
    the skin under it, it was crushed flat."""

    def shape(self, P, NP):
        hips = self.skin.used[np.abs(self.skin.P0[self.skin.used, 2] - 0.95) < 0.05]
        if np.abs(P[hips] - self.skin.P0[hips]).max() < 1e-4:
            P = self.skin.P0
        return super().shape(P, NP)


def lame_edge(L, C, ang, start, step):
    """Bust heights of a lame's real edge by angle (the cut is evened after: up to 12 mm off its formula), from outside inwards."""
    D = Deco(L)
    us = np.zeros(len(ang))
    for k, a in enumerate(ang):
        u = start
        while not cj.trace(D, C, [(a, u)]) and abs(u - start) < 0.2:
            u += step * 0.004
        us[k] = u
    for _ in range(6):
        us = 0.5 * us + 0.25 * (np.roll(us, 1) + np.roll(us, -1))
    return us


def claw_run(D, C, pts, w, t, mat):
    """Claw mark on leather: a tapering roof along anchors traced on the torso."""
    run = cj.trace(D, C, pts)
    base, m = len(D.v), len(run)
    for k, i in enumerate(run):
        ww = w * (0.10 + math.sin(math.pi * min(1.0, 0.16 + 0.84 * k / (m - 1))) ** 0.8)
        D.v += [(i, 0, -ww, -0.0006), (i, 0, 0, t * (0.3 + 0.7 * ww / w)), (i, 0, ww, -0.0006)]
    for k in range(m - 1):
        a, b = base + 3 * k, base + 3 * k + 3
        ref = tuple(range(a, b + 3))
        for r in range(2):
            D.f.append(((a + r, b + r, b + 1 + r, a + 1 + r), mat, ref, True))


def stitches(D, run, w=0.0015, t=0.0011, step=2):
    """A row of stitches along anchors: every other step a small roof."""
    for k in range(0, len(run) - 1, step):
        b = len(D.v)
        for i in run[k:k + 2]:
            D.v += [(i, 0, -w, -0.0004), (i, 0, 0, t), (i, 0, w, -0.0004)]
        for r in range(2):
            D.f.append(((b + r, b + 3 + r, b + 4 + r, b + 1 + r), LEATHER2, tuple(range(b, b + 6)), False))


def band_trim(L, C, lo, hi, pt, top=True, low_=True):
    """Bound lower edge, a row of stitches and a tooled line round a band."""
    D = Deco(L)
    ang = np.linspace(-math.pi, math.pi, 145)[:-1]
    low = lame_edge(L, C, ang, lo + min(pt, 0) - 0.02, 1)
    rows = [(low + 0.0085, 0.0062, 0.0020), (low + 0.052, 0.0022, 0.0017)]
    if top:
        rows.append((lame_edge(L, C, ang, hi + 0.03, -1) - 0.0075, 0.0050, 0.0018))
    for us, w, t in rows[0 if low_ else 1:]:
        run = cj.trace(D, C, list(zip(ang, us)))      # rings round the lame (the edge's own piping stood out as a thorn at the sides)
        D.pv[run[0]], D.nx[run[-1]] = run[-1], run[0]
        D.strap(run, True, w, TRIM, t=t)
    fine = np.linspace(-math.pi, math.pi, 161)[:-1]
    stitches(D, cj.trace(D, C, list(zip(fine, np.interp(fine, ang, low, period=2 * math.pi) + 0.032))))
    return D


def chest(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    shirt = cj.shirt_layer(C, skin, NP, dict(bot=0.95, front=1.135, collar=0.004), 0)
    sl = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=(-0.42, -0.42), arm=cj.SLEEVE_ARM)), 0.0030, NP, trim=0, mats=(MAIL, MAIL),
                  extra=lambda G: 0.006 * sst(-0.80, -0.42, (np.abs(G[:, 0]) - C.B["LowerArm"][0]) / (C.B["Hand"][0] - C.B["LowerArm"][0])))
    cc, x0 = cj.cut_sleeve(C, dict(s1=(-0.27, -0.27), arm=0.75)), C.B["LowerArm"][0] - 0.55 * (C.B["Hand"][0] - C.B["LowerArm"][0])      # (the whole sleeve came up through the mail at the armpit)
    cuff = cj.layer(skin, C, lambda P, w: np.minimum(cc(P, w), np.abs(P[:, 0]) - x0), 0.0018, NP, trim=0.006, mats=(WOOL, TRIM),
                    extra=lambda G: 0.0016 * sst(-0.42, -0.27, (np.abs(G[:, 0]) - C.B["LowerArm"][0]) / (C.B["Hand"][0] - C.B["LowerArm"][0])))
    shirt.mat = np.full(len(shirt.mat), MAIL)
    shirt.wall_mat = MAIL
    vest = dict(v=(1.16, 1.40, 0.060), nape=0.058, bot=0.585, arm=0.30)
    master = Supple(skin, C.M, cl.cut_vest(C, vest), EASE_CUIRASS, torso=True, split=False, trim=0, extra=lambda G: np.full(len(G), cj.CORSET_LIFT))     # (no panel seams: their dense
    master.shape(skin.P0, NP)                                                                                                      # loops pinched the middle on a big bust)
    Ls, Ds = [], []
    for k, (lo, hi, pt, l0, l1) in enumerate(BANDS):
        yoke = k == len(BANDS) - 1

        def field(G, lo=lo, hi=hi, pt=pt):
            a, h, bt = C.torso(G)
            dip = np.exp(-(a / 0.075) ** 2) * (1 - bt)
            return np.minimum(hi + 0.4 * pt * dip - h, h - lo - pt * dip) * C.M["nipH"]
        L = Band(master, field, lambda G, lo=lo, hi=min(hi, lo + 0.2), l0=l0, l1=l1: l1 + (l0 - l1) * (1 - sst(C.z(lo) + 0.004, C.z(hi) - 0.008, G[:, 2])), (LEATHER, TRIM))
        L.wall_mat = TRIM
        Ls.append(L)
        Ds.append(band_trim(L, C, lo, hi, pt, top=False, low_=not yoke))      # (the yoke's edging runs round it all)
        if yoke:
            Ds.append(cj.edging(L, 0.0070, TRIM))
        else:       # the seam up the back
            Ds[-1].strap(cj.trace(Ds[-1], C, [(math.pi, u) for u in np.linspace(lo + 0.056, hi - 0.030, 16)]), False, 0.0110, TRIM, t=0.0017)
    even, lames = cj.Even, []
    for k, (lo, hi, pt) in enumerate(LAMES):
        cj.Even = Still
        L = cj.layer(skin, C, cut_waist(C, lo, hi, pt), EASE_CUIRASS, NP, torso=True, split=False, trim=0, mats=(LEATHER2 if k % 2 else LEATHER, TRIM),
                     extra=lambda G, k=k, hi=hi: LAME_LIFT[k] - 0.0028 * sst(C.z(hi) - 0.060, C.z(hi) - 0.020, G[:, 2]))      # lower where it goes under the next
        cj.Even = even
        L.wall_mat = TRIM
        Ls.append(L)
        Dk = band_trim(L, C, lo, hi, pt)
        for a in (math.pi - 0.50, math.pi + 0.50) if k else ():      # tied behind with flat cords through eyelets (in front the iron is riveted)
            for tl in (-1, 1):
                r2 = cj.trace(Dk, C, [(a + tl * 0.060 * q, lo + 0.086 + 0.024 * q) for q in np.linspace(-1, 1, 7)])
                Dk.strap(r2, False, 0.0044, LEATHER2 if k % 2 == 0 else TRIM, t=0.0018 + 0.0010 * (tl > 0))
                for e in (r2[0], r2[-1]):
                    lathe(Dk, e, ((0.0046, -0.0006), (0.0044, 0.0016), (0.0030, 0.0024), (0.0020, 0.0014)), DARK, 10)
        Ds.append(Dk)
        lames.append(L)
    front, Pl, nip = Ds[-1], [], C.M["nipH"]
    for k, (hm, hh, hw, drop, lift) in enumerate(CHEST_PLATES):       # two iron lames across the top of the chest, under the fur
        def field(G, hm=hm, hh=hh, hw=hw, drop=drop):
            a, h, bt = C.torso(G)
            low = drop * np.exp(-(a / 0.055) ** 2)
            z = (h - hm - 0.5 * low) * nip / (1 - 0.5 * low / hh)
            return np.where(bt > 0.5, -0.02, super_field(a, z, hw, hh * nip, 7.0))
        L = Plate(master, field, lift)
        Pl.append(L)
        Ds.append(rim(L, 0.0058, 0.0022))
        R = Deco(L)
        rivets(R, [((sx * (hw - 0.017), -0.4, C.z(hm) + q * hh * nip), (0, 1, 0)) for sx in (-1, 1) for q in ((-0.3, 0.3) if k else (-0.1,))])
        if k == 0:      # the claws raked in it, small, on the sword's side
            for q_ in range(VAR["claws"]):
                x = q_ - (VAR["claws"] - 1) / 2
                claw_run(R, C, [(-0.36 + 0.048 * x - 0.030 * q - 0.02 * math.sin(math.pi * q), hm + 0.030 - 0.085 * q) for q in np.linspace(0, 1, 12)], 0.0026, 0.0013, DARK)
        Ds.append(R)
    for k, lo, hi, half, mid, lift in SIDE_PLATES:     # iron on the flanks, riveted on the waist lames
        for sx in (-1, 1):
            def field(G, lo=lo, hi=hi, half=half, mid=mid, sx=sx):
                x, f = G[:, 0] * sx, -G[:, 1] - C.M["hipf"]
                h = (G[:, 2] - C.M["crotch"]) / nip
                return np.where(x < 0, -0.02, super_field((np.arctan2(x, f) - mid) * 0.118, (h - (lo + hi) / 2) * nip, half * 0.118, (hi - lo) / 2 * nip, 5.0))
            L = Plate(lames[k], field, lift)
            Pl.append(L)
            Ds.append(rim(L, 0.0050, 0.0015))
            R = Deco(L)
            rivets(R, [((0, -C.M["hipf"], C.z((lo + hi) / 2 + q * (hi - lo))), (sx * math.sin(mid + e * half * 0.82), -math.cos(mid + e * half * 0.82), 0))
                       for e in (-1, 1) for q in ((-0.27, 0.05) if k else (-0.08,))], 0.0038, 0.0024)
            Ds.append(R)
    for k in range(VAR["claws"]):       # the bear's mark in front: claws raking down
        x = k - (VAR["claws"] - 1) / 2
        s = np.linspace(0, 1, 16)
        claw_run(front, C, [(0.105 * x + 0.05 * q + 0.03 * math.sin(math.pi * q), 0.547 - 0.080 * q + 0.008 * (1 - abs(x) / 2)) for q in s], 0.0046, 0.0022, TRIM)
    return piece("chest", body, rig, skin, Ls + Pl + [shirt, sl, cuff] + ([Ghost(skin)] if ALL_KEYS else []), Ds, keys)


# ------------------------------------------------------------------ pauldron and mantle

def rim_rows(nv, c):
    """Row positions: two tight rows at each end carry a rolled lip of height c. Returns v positions and their push."""
    body_ = np.linspace(0.10, 0.90, nv - 4)
    v = np.concatenate([[0.0, 0.035], body_, [0.965, 1.0]])
    push = np.zeros(nv)
    push[[0, -1]] = c * 0.75
    push[[1, -2]] = c
    return v, push


def pauldron(C, body, rig, skin, chest_ob, ghost):
    """Built over the posed left shoulder (fan frame of the kit), mirrored to her right."""
    st = PAULDRON
    pg.reset_pose(rig)
    fp.arms_down(rig, 1.0)
    bpy.context.view_layer.update()
    keep, ab.UNDER = ab.UNDER, [chest_ob]
    full, arm = ab.fan(body, chest_ob, rig)
    ab.UNDER = keep
    M = bone_mats(rig, skin.groups)
    gi = {g: skin.groups.index(g) for g in ("LeftShoulder", "LeftUpperArm", "RightShoulder", "RightUpperArm")}
    D2 = math.pi / 180
    rf, rb = (a * D2 for a in st["reach"])
    i0, i1, b0 = (a * D2 for a in st["cap"])
    reach = max(rf, rb)
    bot = lambda t: (12 * D2) * math.cos(0.5 * math.pi * min(1.0, abs(t) / reach)) + st["front_drop"] * D2 * max(t, 0) / rf  # noqa: E731
    cw = st["rib_w"] * D2
    o0 = np.array(full.origin(0, 0))
    parts, grids = [], []
    rib = lambda t: st["rib"] * max(0.0, 1 - abs(t) / cw) ** 0.8     # noqa: E731

    def build(Cv, t0, t1, nu, lo, hi, nv, push, lip):
        us = np.linspace(t0, t1, nu)
        vs, lp = rim_rows(nv, 0.0022)
        G = np.zeros((nu, nv, 3))
        for i, t in enumerate(us):
            e = min(i, nu - 1 - i)
            side = 0.0022 * (e < 2)
            for j, v in enumerate(vs):
                z = lo(t) + (hi(t) - lo(t)) * v
                G[i, j] = Cv.point(t, z, push(t, v) + (lp[j] if j > 1 or not lip else 0.0) + side)
        N = grid_normals(G)
        if ((G - o0) * N).sum() < 0:
            N = -N
        return G, N
    inner = lambda t: i0 + (i1 - i0) * (abs(t) / (rf if t > 0 else rb)) ** 2   # noqa: E731
    cap_hi = lambda t: b0 + bot(t)    # noqa: E731
    e, f = st["ease"], st["flare"]

    def cap_push(t, v):
        side = math.cos(0.5 * math.pi * min(1.0, abs(t) / reach)) ** 0.5
        return e + st["stand"] + f * v + st["dome"] * math.sin(math.pi * v) * side + rib(t) * sst(0.05, 0.25, v)
    G, N = build(full, -rb, rf, 44, inner, cap_hi, 16, cap_push, False)
    c = full.origin(0, 0)
    u = np.clip(np.arctan2(G[..., 0] - c.x, G[..., 2] - c.z) / b0, 0, 1)
    w = 0.25 * u * u * (3 - 2 * u)
    grids.append((G, N, w))
    h, ov = st["lame_h"] * D2, st["overlap"] * D2
    prev = cap_hi
    for k in range(st["lames"]):
        lo = (lambda p: lambda t: p(t) - ov)(prev)
        hi = (lambda p: lambda t: p(t) - ov + h)(prev)
        wr = st["wrap"] * D2 * (k + 1)
        G, N = build(arm, -(rb + wr), rf + wr, 38, lo, hi, 9, lambda t, v: e + st["stand"] + f * v + rib(t) * sst(0.15, 0.4, v), True)
        grids.append((G, N, np.ones(G.shape[:2])))
        prev = hi
    car = Carrier(ghost, skin.warm > 0.3)
    car.rounds = 40
    world = []      # posed left-side triangles, for the mantle's cover

    def put(V, F, w, node0, nodes):
        W = np.zeros((len(V), len(skin.groups)))
        W[:, gi["LeftShoulder"]], W[:, gi["LeftUpperArm"]] = 1 - w, w
        R = unpose(V, W, M) * (-1, 1, 1)
        Wr = np.zeros_like(W)
        Wr[:, gi["RightShoulder"]], Wr[:, gi["RightUpperArm"]] = 1 - w, w
        car.add(R, [(q[::-1], m) for q, m in F], np.asarray(nodes) + node0, Wr, solid=False)
        return R
    for k, (G, N, w) in enumerate(grids):
        node0 = len(car.Q)
        nu, nv = G.shape[:2]
        V, F, nd = shell(G, N, st["thick"], STEEL, edge=EDGE, skip=("lo",) if k else (), inner=99 if k else 4)
        R = put(V, F, np.tile(w.ravel(), 2), node0, nd)
        car.Q += [tuple(p) for p in R[:nu * nv]]
        car.links += [(node0 + i * nv + j, node0 + i * nv + j + 1) for i in range(nu) for j in range(nv - 1)]
        car.links += [(node0 + i * nv + j, node0 + (i + 1) * nv + j) for i in range(nu - 1) for j in range(nv)]
        world.append((V * (-1, 1, 1), [q for q, _ in F]))
        if k == 1:      # the bear's claws raked in the first lame, small
            for c_ in range(VAR["claws"]):
                x = c_ - (VAR["claws"] - 1) / 2
                pts = [(nu * 0.66 + x * 1.15 + 1.0 * q + 0.5 * math.sin(math.pi * q), 3.0 + 3.6 * q + 0.15 * abs(x)) for q in np.linspace(0, 1, 14)]
                V2, F2, nd2 = inlay(G, N, pts, 0.0022, 0.0010, DARK)
                put(V2, F2, w.ravel()[nd2], node0, nd2)
        if k == 0:      # a boss on the rib
            tb = (nu - 1) * rb / (rb + rf)
            p, n = sample(G, tb, 8.0), sample(N, tb, 8.0)
            V2, F2 = disc(p - n * 0.003, n, ((0.0165, 0), (0.0165, 0.0035), (0.0140, 0.0055), (0.0115, 0.0045), (0.0080, 0.0100), (0.0030, 0.0125)), 20, EDGE)
            ni = int(round(tb)) * nv + 8
            put(V2, F2, np.full(len(V2), w.ravel()[ni]), node0, np.full(len(V2), ni))
        for i in (2, nu - 3):       # where the plates are riveted
            for j in ((nv // 2,) if k else (nv - 4,)):
                p, n = G[i, j], N[i, j]
                V2, F2 = disc(p - n * 0.001, n, ((0.0048, 0), (0.0044, 0.0016), (0.0022, 0.0030)), 10, EDGE)
                put(V2, F2, np.full(len(V2), w[i, j]), node0, np.full(len(V2), i * nv + j))
    # one small lame on her left arm, out from under the fur: over the sleeve at rest, carried by the arm
    q = LEFT_LAME
    S_, E_ = C.B["UpperArm"], C.B["LowerArm"]
    L_ = np.linalg.norm(E_ - S_)
    ax = (E_ - S_) / L_
    up = np.array((0, 0, 1.0)) - ax * ax[2]
    up /= np.linalg.norm(up)
    bk = np.cross(ax, up)
    bk *= np.sign(bk[1])
    tree = BVHTree.FromPolygons([tuple(v.co) for v in chest_ob.data.vertices], [tuple(p.vertices) for p in chest_ob.data.polygons])
    us, (vs, lp) = rim_cols(25, 0.085), rim_rows(10, 0.0022)
    nu, nv = len(us), len(vs)
    R_ = np.zeros((nu, nv))
    ang = lambda u: q["turn"] + u * q["reach"]      # noqa: E731
    sat = lambda u, v: lerp(q["s"][0], q["s"][1] - 0.10 * abs(u) ** 2.2, v)     # noqa: E731
    for i, u in enumerate(us):
        for j, v in enumerate(vs):
            o = Vector(S_ + ax * L_ * sat(u, v))
            d = Vector(up * math.cos(ang(u)) + bk * math.sin(ang(u)))
            h = tree.ray_cast(o + d * 0.10, -d, 0.10)
            R_[i, j] = 0.10 - h[3] if h[0] is not None else 0.045
    for _ in range(8):
        A = np.pad(R_, 1, mode="edge")
        R_ = np.maximum(R_ - 0.001, (2 * R_ + A[2:, 1:-1] + A[:-2, 1:-1] + A[1:-1, 2:] + A[1:-1, :-2]) / 6)
    G = np.zeros((nu, nv, 3))
    for i, u in enumerate(us):
        for j, v in enumerate(vs):
            r_ = R_[i, j] + q["ease"] + 0.0015 * v + lp[j] * (j > 1) + 0.0045 * max(0.0, 1 - abs(u) / 0.22) * sst(0.1, 0.4, v) + 0.0018 * (i in (0, nu - 1))
            G[i, j] = S_ + ax * L_ * sat(u, v) + (up * math.cos(ang(u)) + bk * math.sin(ang(u))) * r_
    N = grid_normals(G)
    mid = S_ + ax * L_ * 0.5
    if ((G - mid) * N).sum() < 0:
        N = -N
    node0 = len(car.Q)
    W1 = np.zeros((1, len(skin.groups)))
    W1[0, gi["LeftUpperArm"]] = 1

    def left(V, F, nodes):
        car.add(V, F, np.asarray(nodes) + node0, np.repeat(W1, len(V), 0), solid=False)
    V, F, nd = shell(G, N, 0.0032, STEEL, edge=EDGE, skip=("lo",))
    F = turn(F, V, mid, nu * nv)
    left(V, F, nd)
    car.Q += [tuple(p) for p in G.reshape(-1, 3)]
    car.links += [(node0 + i * nv + j, node0 + i * nv + j + 1) for i in range(nu) for j in range(nv - 1)]
    car.links += [(node0 + i * nv + j, node0 + (i + 1) * nv + j) for i in range(nu - 1) for j in range(nv)]
    A_ = M[gi["LeftUpperArm"]]
    world.append((V @ A_[:3, :3].T + A_[:3, 3], [x for x, _ in F]))
    for i in (1, nu - 2):
        p, n = G[i, nv - 4], N[i, nv - 4]
        V2, F2 = disc(p - n * 0.001, n, ((0.0048, 0), (0.0044, 0.0016), (0.0022, 0.0030)), 10, EDGE)
        left(V2, F2, np.full(len(V2), i * nv + nv - 4))
    return car.bind(), world


LEFT_LAME = dict(s=(0.20, 0.66), turn=-0.10, reach=1.22, ease=0.0062)     # along the upper arm, middle angle (0 outwards, + backwards) and half span (rad), m over the sleeve


def mantle(C, body, rig, skin, chest_ob, ghost, world):
    """Fur shell over the dressed shoulders with the arms down (outermost rays to a centre in the chest), covered in tufts."""
    st = MANTLE
    P = posed(body, rig, fp.arms_down)
    M = bone_mats(rig, skin.groups)
    c = np.array(st["c"])
    hi = [i for i, g in enumerate(skin.groups) if g in ("Head",) or "Eye" in g]
    head = skin.Wb[:, hi].sum(1)
    T = skin.T[(head[skin.T] < 0.2).all(1)]
    trees = [BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T]), ab.tree(chest_ob)]
    trees += [BVHTree.FromPolygons([tuple(p) for p in V], F) for V, F in world]
    dirs = lambda f, e: np.array((math.sin(f) * math.cos(e), -math.cos(f) * math.cos(e), math.sin(e)))     # noqa: E731
    fs = np.linspace(-math.pi, math.pi, 144, endpoint=False)
    es = np.radians(np.arange(-40, 78, 2.0))
    R, B = np.zeros((len(es), len(fs))), np.zeros((len(es), len(fs)))      # all; skin and shirt alone (the collar dives to the neck)
    for i, e in enumerate(es):
        for j, f in enumerate(fs):
            d = Vector(dirs(f, e))
            o = Vector(c) + d * 0.34
            for k, t in enumerate(trees):
                h = t.ray_cast(o, -d, 0.34)
                if h[0] is not None:
                    R[i, j] = max(R[i, j], 0.34 - h[3])
                    if k < 2:
                        B[i, j] = max(B[i, j], 0.34 - h[3])
    raw = R.copy()
    for _ in range(10):     # taut: no hollows between neck and shoulder nor at the armpit
        R = np.maximum((np.roll(R, 1, 1) + np.roll(R, -1, 1)) / 2, raw)
        S = R.copy()
        S[1:-1] = (R[2:] + R[:-2]) / 2
        R = np.maximum(S, raw)
    def r_at(f, e, R=R):
        fi = ((f + math.pi) / (2 * math.pi) * len(fs)) % len(fs)
        j = int(fi)
        a = np.array([np.interp(e, es, R[:, j % len(fs)]), np.interp(e, es, R[:, (j + 1) % len(fs)])])
        return a[0] + (a[1] - a[0]) * (fi - j)
    bx, by = zip(*st["bot"])
    bfine = np.interp(np.linspace(-math.pi, math.pi, 361)[:-1], bx, by)
    for _ in range(60):
        bfine = 0.5 * bfine + 0.25 * (np.roll(bfine, 1) + np.roll(bfine, -1))
    e_bot = lambda f: math.radians(np.interp(f, np.linspace(-math.pi, math.pi, 361)[:-1], bfine, period=2 * math.pi))    # noqa: E731
    nu, nv = st["nu"], st["nv"]
    us = np.linspace(st["gap"], 2 * math.pi - st["gap"], nu)
    wrapf = lambda f: (f + math.pi) % (2 * math.pi) - math.pi     # noqa: E731
    G, In = np.zeros((nu, nv, 3)), np.zeros((nu, nv, 3))
    for i, f in enumerate(us):
        f = wrapf(f)
        et = math.radians(st["top"]) - math.radians(14) * math.exp(-(f / 0.45) ** 2)
        for j in range(nv):
            v = max(j - 2, 0) / (nv - 3)
            e = et + (e_bot(f) - et) * v + math.radians((11.0, 5.0)[j] if j < 2 else 0.0)
            d = dirs(f, e)
            r = max(lerp(r_at(f, e, B), r_at(f, e), 0.0 if j == 0 else 0.45 if j == 1 else 1.0), r_at(f, e, raw) * (j > 0))
            ends = sst(0, 2.5, min(i, nu - 1 - i))
            In[i, j] = c + d * (r + (0.0035 if j == 0 else 0.0045))
            G[i, j] = c + d * (r + (0.0065 if j == 0 else 0.0105 if j == 1 else st["push"][0] + st["push"][1] * ends * math.sin(math.pi * min(1.0, 0.12 + 0.80 * v)) ** 0.7))
    N = grid_normals(G)
    if ((G - c) * N).sum() < 0:
        N = -N
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T])
    gw = np.zeros((nu * nv, len(skin.groups)))
    for k, p in enumerate(G.reshape(-1, 3)):
        loc, _, fi, _ = bvh.find_nearest(Vector(p))
        t = T[fi]
        gw[k] = (skin.Wb[t] * bf.bary_of(P, t, np.array(loc))[:, None]).sum(0)
    gw[:, skin.groups.index("UpperChest")] += gw[:, hi].sum(1)
    gw[:, hi] = 0
    gw = gw.reshape(nu, nv, -1)
    for _ in range(8):
        A = np.pad(gw, ((1, 1), (1, 1), (0, 0)), mode="edge")
        gw = 0.4 * gw + 0.15 * (A[2:, 1:-1] + A[:-2, 1:-1] + A[1:-1, 2:] + A[1:-1, :-2])
    for sd in ("Left", "Right"):        # not all on the arm: raised, the fur stood like a fan beside the face (0.80 sank it in the raised shoulder: 697 vertices against 402)
        a, b = skin.groups.index(sd + "UpperArm"), skin.groups.index(sd + "Shoulder")
        more = np.maximum(gw[..., a] - 0.95, 0)
        gw[..., a] -= more
        gw[..., b] += more
    gw = gw.reshape(nu * nv, -1)
    car = Carrier(ghost, head < 0.2)
    car.rounds, car.clear = 24, 0.012
    car.Q = [tuple(p) for p in unpose(In.reshape(-1, 3), gw, M)]
    car.links = [(i * nv + j, i * nv + j + 1) for i in range(nu) for j in range(nv - 1)] + [(i * nv + j, (i + 1) * nv + j) for i in range(nu - 1) for j in range(nv)]
    rest = unpose(G.reshape(-1, 3), gw, M)
    resti = unpose(In.reshape(-1, 3), gw, M)
    o, F = nu * nv, []
    for i in range(nu - 1):
        for j in range(nv - 1):
            q = (i * nv + j, (i + 1) * nv + j, (i + 1) * nv + j + 1, i * nv + j + 1)
            F.append((q, FURBASE))
            if j >= nv - 4 or j == 0 or i in (0, nu - 2):
                F.append((tuple(o + k for k in q[::-1]), LEATHER))
        for j in (0, nv - 1):
            F.append(((i * nv + j, (i + 1) * nv + j, o + (i + 1) * nv + j, o + i * nv + j), FURBASE))
    for j in range(nv - 1):
        for i in (0, nu - 1):
            F.append(((i * nv + j, i * nv + j + 1, o + i * nv + j + 1, o + i * nv + j), FURBASE))
    # faces are turned by their own normal against the chest's centre
    car.add(np.vstack([rest, resti]), turn(F, np.vstack([G.reshape(-1, 3), In.reshape(-1, 3)]), c, nu * nv), np.tile(np.arange(nu * nv), 2), np.vstack([gw, gw]), uv=shell_uv(G), solid=False)
    r = random.Random(11)
    Wl = gw.reshape(nu, nv, -1)
    count = 0
    down, side = np.linalg.norm(np.diff(G, axis=1), axis=2), np.linalg.norm(np.diff(G, axis=0), axis=2)      # cell sizes
    wide = side.sum(0).max()
    for a in range(int(wide / CARD["step"])):       # columns of cards, as many as fit the widest row; fewer are kept where they crowd
        fi0 = (a + 0.5) / int(wide / CARD["step"]) * (nu - 1)
        fj = 0.7 + r.random() * 0.5
        while fj < nv - 1.02:
            i_, j_ = min(int(fi0), nu - 2), min(int(fj), nv - 2)
            if r.random() < side[:, j_].sum() / wide * 1.25:
                count += put_card(car, r, G, N, Wl, M, fi0 + r.uniform(-0.5, 0.5), fj, down, side)
            fj += CARD["step"] * r.uniform(0.8, 1.2) / down[i_, j_]
    for a in range(int(side[:, -1].sum() / 0.0060)):        # the fringe
        count += put_card(car, r, G, N, Wl, M, r.uniform(0.1, nu - 1.1), nv - 1.1 - 0.6 * r.random(), down, side, 1.1)
    for e, sg in ((0.1, -1), (nu - 1.1, 1)):                # the two front ends fall a little over their edge
        for j_ in np.linspace(1.5, nv - 1.5, 26):
            count += put_card(car, r, G, N, Wl, M, e, j_, down, side, 0.9, drift=sg * r.uniform(0.1, 0.5))
    print("manto: %d mechones" % count)
    # the strap that closes it, over the collarbones, two round brooches
    e0 = math.radians(33)
    fsx = np.linspace(-st["gap"] - 0.10, st["gap"] + 0.10, 15)
    S = np.array([c + dirs(f, e0) * (r_at(f, e0) + 0.0060 + 0.0050 * abs(f / fsx[-1]) ** 1.2) for f in fsx])
    d = np.gradient(S, axis=0)
    nn = np.array([dirs(f, e0 * 0.7) for f in fsx])
    sd = np.cross(nn, d)
    sd /= np.linalg.norm(sd, axis=1, keepdims=True)
    V, F = [], []
    for k in range(len(S)):
        for a, b in ((-1, 0), (1, 0), (1, 1), (-1, 1)):
            V.append(S[k] + sd[k] * a * 0.0085 + nn[k] * b * 0.0030)
    for k in range(len(S) - 1):
        for a in range(4):
            F.append(((4 * k + a, 4 * k + (a + 1) % 4, 4 * k + 4 + (a + 1) % 4, 4 * k + 4 + a), TRIM))
    extra = [(np.array(V), F)]
    k = len(S) // 2
    p, n = S[k] + nn[k] * 0.0010, nn[k]
    R = 0.0270
    extra.append(disc(p, n, ((R, -0.004), (R, 0.0045), (R * 0.94, 0.0070), (R * 0.86, 0.0070), (R * 0.82, 0.0045)), 32, EDGE))
    extra.append(disc(p, n, ((R * 0.84, 0.0040), (R * 0.60, 0.0066), (R * 0.10, 0.0082)), 32, STEEL))
    s_ = sd[k] / np.linalg.norm(sd[k])
    t_ = np.cross(n, s_)
    for q in range(VAR["claws"]):
        x0, V2 = (q - (VAR["claws"] - 1) / 2) * 0.0076, []
        for y in np.linspace(-1, 1, 11):
            w_ = 0.0020 * (0.12 + math.sin(math.pi * min(1.0, 0.16 + 0.42 * (y + 1))) ** 0.8)
            a, b = x0 + 0.0030 * math.cos(1.4 * y), y * R * 0.56
            m_ = p + t_ * a + s_ * b + n * (0.0080 - 0.0040 * min(1.0, math.hypot(a, b) / (R * 0.82)) ** 2)
            V2 += [m_ - t_ * w_ - n * 0.0008, m_ + n * 0.0014, m_ + t_ * w_ - n * 0.0008]
        extra.append((np.array(V2), [((3 * a + b, 3 * a + 3 + b, 3 * a + 4 + b, 3 * a + 1 + b), DARK) for a in range(10) for b in range(2)]))
    Gf = In.reshape(-1, 3)
    ends = [np.argmin(np.linalg.norm(Gf - S[0], axis=1)), np.argmin(np.linalg.norm(Gf - S[-1], axis=1))]
    b0 = len(car.V)
    for V, F in extra:      # rigid on the mean of the two ends
        w = np.tile((gw[ends[0]] + gw[ends[1]]) / 2, (len(V), 1))
        nodes = np.full(len(V), len(car.Q))     # a node of its own on the breastbone
        car.add(unpose(V, w, M), F, nodes, w)
    car.Q.append(tuple(unpose(S[len(S) // 2][None], w[:1], M)[0]))
    car.stiff.append((b0 + len(extra[0][0]), len(car.V)))
    return car.bind()


def turn(F, V, c, nout):
    """Faces turned outwards: outer sheet away from c, lining toward it."""
    out = []
    for q, m in F:
        p = V[list(q)]
        n = np.cross(p[1] - p[0], p[2] - p[0])
        s = 1.0 if n @ (p.mean(0) - c) > 0 else -1.0
        lining = all(k >= nout for k in q)
        out.append((q if (s > 0) != lining else q[::-1], m))
    return out


def shell_uv(G):
    """Fur map coordinates of a shell's grid (u round, v down), twice (outer and inner sheets)."""
    nu, nv = G.shape[:2]
    u = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G, axis=0), axis=2)[:, nv // 2])])
    v = np.stack([np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(g, axis=0), axis=1))]) for g in G])
    uv = np.stack([np.repeat(u[:, None], nv, 1), v], 2).reshape(-1, 2) / FUR_TILE
    return np.vstack([uv, uv])


def put_card(car, r, G, N, Wl, M, fi, fj, down, side, k=1.0, drift=None):
    """A card on the mantle, rooted at (fi, fj) and running down its columns; past the lower edge it hangs."""
    nu, nv = G.shape[:2]
    fi = min(max(fi, 0.02), nu - 1.02)
    drift = r.gauss(0, 0.22) if drift is None else drift
    curl = r.gauss(0, 0.25)

    def path(d):
        i_, j_ = min(int(fi), nu - 2), min(int(fj), nv - 2)
        a = fi + (drift + curl * d / 0.044) * d / max(side[i_, j_], 1e-4)
        a = min(max(a, 0.0), nu - 1.001)
        rest, b = d, fj
        while rest > 1e-9 and b < nv - 1:
            h = down[min(int(a), nu - 1), min(int(b + 1e-6), nv - 2)]
            stepb = min(math.floor(b + 1e-6) + 1 - b, rest / h)
            b, rest = b + stepb, rest - stepb * h
        bb = min(b, nv - 1.02)
        p, n = sample(G, a, bb), sample(N, a, bb)
        f = sample(G, a, min(bb + 0.5, nv - 1.01)) - sample(G, a, max(bb - 0.5, 0))
        n, f = n / np.linalg.norm(n), f / np.linalg.norm(f)
        if rest > 1e-9:
            f = f + np.array((0, 0, -0.45)) - n * 0.10
            f /= np.linalg.norm(f)
            p = p + f * rest
        return p, n, f
    w = sample(Wl, fi, min(fj, nv - 1.02))
    V, F, uv, nrm = card(r, path, CARD["len"] * k, CARD["w"])
    W = np.tile(w, (len(V), 1))
    node = min(int(round(fi)), nu - 1) * nv + min(int(round(fj)), nv - 1)
    A = np.einsum("g,gij->ij", w / w.sum(), M)[:3, :3]
    car.add(unpose(V, W, M), F, np.full(len(V), node), W, uv, solid=False, nrm=(np.linalg.inv(A) @ nrm.T).T)
    return 1


def outward(F, V, n):
    """Every face of a lock shows its outer side."""
    out = []
    for q, m in F:
        p = V[list(q)]
        out.append((q if np.cross(p[1] - p[0], p[2] - p[0]) @ n > 0 else q[::-1], m))
    return out


def shoulder(C, body, rig, skin, chest_ob, keys):
    ghost = Ghost(skin)
    pa, world = pauldron(C, body, rig, skin, chest_ob, ghost)
    ma = mantle(C, body, rig, skin, chest_ob, ghost, world)
    pg.reset_pose(rig)
    bpy.context.view_layer.update()
    return piece("shoulder", body, rig, skin, [ghost], [ma, pa], keys)


# ------------------------------------------------------------------ bracers

def bracer(C, skin, ghost, glove, side):
    """Closed steel tube round the forearm (T pose): longer over the elbow's outer side, cut down at the crease, flared."""
    st = BRACER
    E, H = C.B["LowerArm"] * (side, 1, 1), C.B["Hand"] * (side, 1, 1)
    L = np.linalg.norm(H - E)
    ax = (H - E) / L
    up = np.array((0, 0, 1.0))
    up -= ax * (up @ ax)
    up /= np.linalg.norm(up)
    bk = np.array((0, 1.0, 0)) - ax * ax[1]
    bk -= up * (bk @ up)
    bk /= np.linalg.norm(bk)
    G0, T0 = glove.base[0], glove.cl.T
    n0 = len(skin.P0)
    armT = skin.T[(skin.warm[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P0] + [tuple(p) for p in G0], [tuple(t) for t in armT] + [tuple(int(k) + n0 for k in t) for t in T0])
    nu, nv = 40, 14
    phis = np.linspace(-math.pi, math.pi, nu, endpoint=False)      # 0 outer (up in T), + to the back (elbow's tip)
    ss = np.linspace(-0.10, 0.98, 28)
    R = np.zeros((nu, len(ss)))
    for i, a in enumerate(phis):
        d = Vector(up * math.cos(a) + bk * math.sin(a))
        for j, s in enumerate(ss):
            o = Vector(E + ax * L * s) + d * 0.09
            h = bvh.ray_cast(o, -d, 0.09)
            R[i, j] = 0.09 - h[3] if h[0] is not None else 0.02
    raw = R.copy()
    for _ in range(6):
        R = np.maximum((np.roll(R, 1, 0) + np.roll(R, -1, 0) + 2 * R) / 4, raw)
        S = R.copy()
        S[:, 1:-1] = (R[:, 2:] + R[:, :-2] + 2 * R[:, 1:-1]) / 4
        R = np.maximum(S, raw)
    vs, lp = rim_rows(nv, 0.0020)
    G = np.zeros((nu, nv, 3))
    for i, a in enumerate(phis):
        s0 = st["s"][0] - st["up"] * max(0.0, math.cos(a - 0.35)) ** 2 + st["crease"] * max(0.0, math.cos(a + math.pi / 2)) ** 2
        for j, v in enumerate(vs):
            s = s0 + (st["s"][1] - s0) * v
            out = st["ease"] + st["thick"] + st["flare"] * (1 - sst(0, 0.30, v)) ** 1.5 + st["cuff"] * sst(0.75, 1.0, v) + lp[j]
            out += st["ridge"] * max(0.0, 1 - abs(a) / 0.30) ** 1.2 * sst(0.04, 0.2, v) * (1 - sst(0.80, 0.97, v))
            out += 0.0016 * (sst(0.17, 0.19, v) - sst(0.25, 0.27, v)) + 0.0016 * (sst(0.74, 0.76, v) - sst(0.82, 0.84, v))     # raised bands
            out = out * lerp(1.0, 0.62, sst(0.2, 1.0, -math.cos(a)))      # thin on the side that lies against the hip, arms down
            G[i, j] = E + ax * L * s + (up * math.cos(a) + bk * math.sin(a)) * (np.interp(s, ss, R[i]) + out)
    Gp = np.concatenate([G[-1:], G, G[:1]])
    N = grid_normals(Gp)[1:-1]
    axis_pt = E + ax * ((G - E) @ ax)[..., None]
    if ((G - axis_pt) * N).sum() < 0:
        N = -N
    car = Carrier(ghost, skin.warm > 0.5)
    car.rounds = 30
    car.Q = [tuple(p) for p in G.reshape(-1, 3)]
    car.links = [(i * nv + j, i * nv + j + 1) for i in range(nu) for j in range(nv - 1)] + [(i * nv + j, ((i + 1) % nu) * nv + j) for i in range(nu) for j in range(nv)]
    g = skin.groups.index(("Left" if side > 0 else "Right") + "LowerArm")

    def put(V, F, nd):
        W = np.zeros((len(V), len(skin.groups)))
        W[:, g] = 1
        car.add(V, F, nd, W, solid=False)
    flip = lambda V, F: [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ (V[list(q)].mean(0) - (E + ax * ((V[list(q)].mean(0) - E) @ ax))) > 0 else q[::-1], m) for q, m in F]  # noqa: E731
    V, F, nd = shell(G, N, st["thick"], STEEL, edge=EDGE, closed=True, inner=3)
    put(V, F, nd)
    i0 = nu // 2
    for c_ in range(VAR["claws"]):      # claws raking down the outer side, beside the ridge
        x = c_ - (VAR["claws"] - 1) / 2
        pts = [(i0 + x * 1.6 + 0.9 * math.sin(math.pi * q) - 0.5, 4.5 + 4.4 * q + 0.3 * abs(x)) for q in np.linspace(0, 1, 16)]
        V2, F2, nd2 = inlay(G, N, pts, 0.0026, 0.0012, DARK, closed=True)
        put(V2, flip(V2, F2), nd2)
    for j in (3, nv - 4):       # leather straps closing it, buckled on the palm side
        V2, F2 = [], []
        for i in range(nu):
            for dj, up_ in ((-0.45, -0.0004), (-0.45, 0.0022), (0.45, 0.0022), (0.45, -0.0004)):
                V2.append(sample(G, i, j + dj, True) + N[i, j] * up_)
        for i in range(nu):
            for k in range(3):
                a, b = 4 * i + k, 4 * ((i + 1) % nu) + k
                F2.append(((a, b, b + 1, a + 1), LEATHER))
        V2 = np.array(V2)
        put(V2, flip(V2, F2), np.repeat(np.arange(nu) * nv + j, 4))
        ib = nu // 4        # the thumb side
        p, n = G[ib, j] + N[ib, j] * 0.0022, N[ib, j]
        t = G[(ib + 1) % nu, j] - G[ib - 1, j]
        t /= np.linalg.norm(t)
        b = np.cross(n, t)
        for sx, sy, wx, wy in ((-1, 0, 0.0022, 0.0095), (1, 0, 0.0022, 0.0095), (0, -1, 0.0105, 0.0022), (0, 1, 0.0105, 0.0022), (0, 0, 0.0075, 0.0014)):
            o = p + t * sx * 0.0088 + b * sy * 0.0078
            V3 = np.array([o + t * (a * wx) + b * (q * wy) + n * z for z in (-0.0035, 0.0026) for q in (-1, 1) for a in (-1, 1)])
            F3 = [((4, 5, 7, 6), DARK), ((0, 2, 6, 4), DARK), ((1, 3, 7, 5), DARK), ((0, 1, 5, 4), DARK), ((2, 3, 7, 6), DARK)]
            ctr = V3.mean(0)
            F3 = [(q if np.cross(V3[q[1]] - V3[q[0]], V3[q[2]] - V3[q[0]]) @ (V3[list(q)].mean(0) - ctr) > 0 else q[::-1], m) for q, m in F3]
            put(V3, F3, np.full(8, ib * nv + j))
    return car.bind()


def cut_glove(C, S):
    """Fingerless glove: from s0 of the forearm to s1 (past the wrist, by length: cut by the fingers' weights the hem ran ragged)."""
    def d(P, w):
        E, H = C.B["LowerArm"], C.B["Hand"]
        s = (np.abs(P[:, 0]) - E[0]) / (H[0] - E[0])
        return np.minimum(np.minimum(s - S["s0"], S["s1"] - s) * (H[0] - E[0]), np.minimum((0.45 - w("Thumb")) * 0.05, (w("arm") - 0.5) * 0.05))
    return d


def arms(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = Ghost(skin)
    gl = cj.layer(skin, C, cut_glove(C, dict(s0=0.16, s1=1.345)), EASE_GLOVE, NP, trim=0.005, mats=(LEATHER, TRIM))
    decos = [bracer(C, skin, ghost, gl, s) for s in (1, -1)]
    return piece("arms", body, rig, skin, [ghost, gl], decos, keys)


# ------------------------------------------------------------------ belt, strips

def cut_belt(C, z0, z1):
    def d(P, w):
        _, _, bt = C.torso(P)
        return cl.no_limbs(np.minimum(z1 - P[:, 2], P[:, 2] - z0), w)
    return d


def lathe(D, i, profile, mat, m=32, off=(0, 0, 0)):
    """A turned solid on an anchor: profile (r, z)."""
    base = len(D.v)
    for r, z in profile:
        D.v += [(i, off[0] + r * math.cos(2 * math.pi * k / m), off[1] + r * math.sin(2 * math.pi * k / m), off[2] + z) for k in range(m)]
    D.v.append((i, off[0], off[1], off[2] + profile[-1][1]))
    ref = tuple(range(base, len(D.v)))
    for j in range(len(profile) - 1):
        for k in range(m):
            D.f.append(((base + j * m + k, base + j * m + (k + 1) % m, base + (j + 1) * m + (k + 1) % m, base + (j + 1) * m + k), mat, ref, True))
    o = base + (len(profile) - 1) * m
    for k in range(m):
        D.f.append(((o + k, o + (k + 1) % m, len(D.v) - 1), mat, ref, True))


def swing(t):
    """Flare of the skirt (m a metre): less at the sides, where the hands hang."""
    return lerp(0.046, 0.020, math.sin(t) ** 2)


# iron tassets, one a hip: middle angle and half span (clear of the buckle and of the hanging hand); per lame (lower first) top and lower edge
# over the belt's foot, rise of the edge at the ends, offset of the outer face over the hips (top, foot); thickness
TASSET = dict(t=0.80, half=0.46, lames=((-0.038, -0.138, 0.030, 0.0165, 0.0250), (0.012, -0.056, 0.010, 0.0086, 0.0262)), thick=0.0026, lap=0.0150)


def tasset(C, skin, layer, hm, z0, lo, sx):
    """Two iron lames over the strips of one hip, carried as they are: a list of cj.Free."""
    ax, zs, ts, R = hm
    st, out = TASSET, []
    us = rim_cols(15, 0.075)
    vs, lp = rim_rows(11, 0.0020)
    for k, (zt, zb, up, e0, e1) in enumerate(st["lames"]):
        G = np.zeros((len(us), len(vs), 3))
        for i, u in enumerate(us):
            t = sx * (st["t"] + st["half"] * (0.94 if k == 0 else 1.0) * u)
            zlow = z0 + zb + up * abs(u) ** 2.2
            for j, v in enumerate(vs):
                z = lerp(z0 + zt, zlow, v)
                rr = np.interp(t, ts, R[np.argmin(np.abs(zs - min(z, lo)))], period=2 * math.pi)
                side = 0.0018 * (min(i, len(us) - 1 - i) < 1) * sst(0.1, 0.3, v)
                rr += lerp(e0, e1, sst(0.0, 1.0, v)) + swing(t) * max(lo - z - 0.03, 0) + (lp[j] if j > 1 else 0.0) + side
                G[i, j] = (ax[0] + rr * math.sin(t), ax[1] - rr * math.cos(t), z)
        for _ in range(2):      # fair: the hips' rays ripple
            for j in range(G.shape[1]):
                G[1:-1, j] = 0.5 * G[1:-1, j] + 0.25 * (G[2:, j] + G[:-2, j])
        N = grid_normals(G)
        c = np.array((ax[0], ax[1], G[..., 2].mean()))
        if ((G - c) * N).sum() < 0:
            N = -N
        V, F, _ = shell(G, N, st["thick"], STEEL, edge=EDGE, skip=("lo",))
        parts = [(V, turn(F, V, c, G.shape[0] * G.shape[1]))]
        nu, nv = G.shape[:2]
        if k == 0:
            for c_ in range(VAR["claws"]):
                x = c_ - (VAR["claws"] - 1) / 2
                pts = [(nu / 2 - 0.5 + sx * (x * 0.95 + 0.7 * q + 0.35 * math.sin(math.pi * q)), 5.0 + 3.6 * q + 0.15 * abs(x)) for q in np.linspace(0, 1, 12)]
                parts.append(inlay(G, N, pts, 0.0022, 0.0011, DARK)[:2])
        for i, j in ((1, nv - 4), (nu - 2, nv - 4)) if k else ((1, 4), (nu - 2, 4)):
            p, n = G[i, j], N[i, j]
            parts.append(disc(p - n * 0.001, n, ((0.0046, 0), (0.0042, 0.0016), (0.0021, 0.0029)), 10, EDGE))
        if k:       # riveted under the belt
            for i in (4, nu - 5):
                p, n = G[i, 4], N[i, 4]
                parts.append(disc(p - n * 0.001, n, ((0.0046, 0), (0.0042, 0.0016), (0.0021, 0.0029)), 10, EDGE))
        Vs, Fs, b = [], [], 0
        for V2, F2 in parts:
            Vs.append(V2)
            Fs += [(tuple(b + i for i in q), m) for q, m in F2]
            b += len(V2)
        V = np.vstack(Vs)
        f = cj.Free(layer, V, Fs, free=np.zeros(len(V)))
        strip_weights(f, skin, C, sx * st["t"])
        f.tag, f.top = (sx * st["t"], TASSET["lap"]), lo
        out.append(f)
    return out


def strip(C, skin, layer, hm, t, w, top, bottom, end, ease, mt, lean):
    """One hanging strip of thick leather at the angle t: the same width all the way down, bowed across, its end shaped, leaning
    `lean` rad (cut by angle they widened downwards and read as a painted tube)."""
    ax, zs, ts, R = hm
    us = np.array((-1.0, -0.84, -0.42, 0.0, 0.42, 0.84, 1.0))
    nv = 10
    V, free = np.zeros((nv, len(us), 3)), np.zeros((nv, len(us)))
    tt = (t + math.pi) % (2 * math.pi) - math.pi
    for j in range(nv):
        v = j / (nv - 1)
        for i, u in enumerate(us):
            tip = {"pico": 0.026 * abs(u), "redonda": 0.026 * (1 - math.sqrt(max(0.0, 1 - 0.95 * u * u))), "recta": 0.003 * abs(u)}[end]
            z = top - v * (top - bottom - tip)
            drop = top - z
            rr = np.interp(tt, ts, R[np.argmin(np.abs(zs - z))], period=2 * math.pi)
            for _ in range(2):
                a = t + (u * w / 2 + lean * max(drop - 0.03, 0)) / rr
            rr = np.interp((a + math.pi) % (2 * math.pi) - math.pi, ts, R[np.argmin(np.abs(zs - z))], period=2 * math.pi)      # its own place's (with
            # the middle's, a strip toward the hip came through its neighbour)
            rr += lerp(ease[0], ease[1], sst(0.03, 0.12, drop)) + swing(t) * max(drop - 0.03, 0) + 0.0035 * (0.5 - u * u) * sst(0.05, 0.12, drop)
            V[j, i] = (ax[0] + rr * math.sin(a), ax[1] - rr * math.cos(a), z)
            free[j, i] = sst(0.42 if abs(abs(tt) - TASSET["t"]) < TASSET["half"] + 0.15 else 0.03, 1.0, v)      # held still under the tassets
    m = len(us)
    F = [((j * m + i, (j + 1) * m + i, (j + 1) * m + i + 1, j * m + i + 1), mt[1 if i in (0, m - 2) or j == nv - 2 else 0]) for j in range(nv - 1) for i in range(m - 1)]
    return cj.Free(layer, V.reshape(-1, 3), F, free=free.ravel())


def strip_weights(f, skin, C, t):
    """One strip, one thigh share all across (per column, the strips at the centres tore between the two thighs); those on the
    centres hang from both."""
    g = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    ramp = sst(cj.HIP_RAMP[0], cj.HIP_RAMP[1], C.B["UpperLeg"][2] - f.V[:, 2])
    share = lerp(cj.FOLLOW[0], cj.FOLLOW[1], (1 - math.cos(t)) / 2) * ramp

    def weights(A):
        W = A * (1 - ramp)[:, None]
        W[:, g["Hips"]] += ramp - share
        x = math.sin(t)
        for side, k in (("LeftUpperLeg", 1.0 if x > 1e-6 else 0.5 if x > -1e-6 else 0.0), ("RightUpperLeg", 1.0 if x < -1e-6 else 0.5 if x < 1e-6 else 0.0)):
            W[:, g[side]] += k * share
        return W
    f.W = weights


SIT_CLEAR = (0.0045, 0.0085, 0.0125)      # m over the lap, by row


def sit_keys(ob, body, rig, skin):
    """Sit_L / Sit_R (driven by the thigh, fl.drive_sit_keys and HeavyArmour.DriveSitKeys): seated, the strips of the front and the
    sides are let down onto the thighs (rays from above); skinned they stood 4 cm over the lap."""
    me = ob.data
    n = len(me.vertices)
    tag = np.zeros(n * 3)
    me.attributes["tira"].data.foreach_get("vector", tag)
    tag = tag.reshape(n, 3)         # angle, row + 1 (0: not a strip), drop from the belt
    cl.set_keys([body, ob], {})
    pg.reset_pose(rig)
    fl.pose_sit(rig, 1.0)
    bpy.context.view_layer.update()
    eb = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    P = np.array([v.co for v in eb.to_mesh().vertices])
    eb.to_mesh_clear()
    e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([v.co for v in e.to_mesh().vertices])
    e.to_mesh_clear()
    names = [g.name for g in ob.vertex_groups]
    M = bone_mats(rig, names)
    W = np.zeros((n, len(names)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    rest = np.array([v.co for v in me.vertices])
    hung = tag[:, 1] > 0
    # wholly with the thigh of their side...
    ramp = sst(cj.HIP_RAMP[0], cj.HIP_RAMP[1], rig.data.bones["LeftUpperLeg"].head_local.z - rest[:, 2])
    W2 = np.zeros_like(W)
    W2[:, names.index("Hips")] = 1 - ramp
    s_ = np.sin(tag[:, 0])
    for nm, k in (("LeftUpperLeg", np.where(np.abs(s_) < 1e-6, 0.5, s_ > 0)), ("RightUpperLeg", np.where(np.abs(s_) < 1e-6, 0.5, s_ < 0))):
        W2[:, names.index(nm)] += ramp * k
    Z = (np.einsum("nb,bij->nij", W2, M) @ np.concatenate([rest, np.ones((n, 1))], 1)[:, :, None])[:, :3, 0]
    # ...and laid on both thighs' outline (their hull, slice by slice: the ones between them bridge it), each row at its height
    T = skin.T[(skin.wleg[skin.T] > 0.05).all(1) & (skin.P0[skin.T][:, :, 2] > 0.50).all(1) & (skin.P0[skin.T][:, :, 2] < 0.93).all(1)]
    yh = P[np.unique(T), 1]
    ys = np.arange(yh.min() + 0.012, yh.max() - 0.012, 0.008)
    an = np.linspace(-math.pi, math.pi, 144, endpoint=False)
    dirs, nor = np.stack([np.sin(an), np.cos(an)], 1), np.linspace(-math.pi, math.pi, 360, endpoint=False)
    nor = np.stack([np.sin(nor), np.cos(nor)], 1)
    R, zc = np.zeros((len(ys), len(an))), np.zeros(len(ys))
    for i, y in enumerate(ys):
        Q = cut_points(P, T, np.array((0, y, 0)), np.array((0, 1.0, 0)))[:, [0, 2]]
        zc[i] = (Q[:, 1].min() + Q[:, 1].max()) / 2
    zc = np.convolve(np.pad(zc, 4, mode="edge"), np.ones(9) / 9, mode="valid")
    for i, y in enumerate(ys):
        Q = cut_points(P, T, np.array((0, y, 0)), np.array((0, 1.0, 0)))[:, [0, 2]]
        R[i] = hull_r(Q - (0, zc[i]), dirs, nor)
    raw = R.copy()
    for _ in range(4):
        q = np.pad(R, ((1, 1), (0, 0)), mode="edge")
        R = np.maximum((q[2:] + q[:-2] + 2 * R + np.roll(R, 1, 1) + np.roll(R, -1, 1)) / 6, raw)
    Y = X.copy()
    # the back's run down the buttocks and on under the thighs by their own length (skinned and pushed out, they tore in patches)
    hipsg = skin.groups.index("Hips")
    Ts = skin.T[((skin.wleg[skin.T] > 0.05) | (skin.Wb[:, hipsg][skin.T] > 0.3)).all(1) & (skin.P0[skin.T][:, :, 2] > 0.50).all(1)]
    seat = BVHTree.FromPolygons([tuple(p_) for p_ in P], [tuple(t) for t in Ts])
    hip = rig.pose.bones["LeftUpperLeg"].head
    yc, zc_, xs = hip.y, hip.z + 0.02, np.arange(-0.20, 0.2001, 0.01)
    up_, fw = np.radians(np.arange(-30, 101, 4.0)), np.arange(0.01, 0.36, 0.01)
    rr, zz = np.full((len(xs), len(up_)), np.nan), np.full((len(xs), len(fw)), np.nan)
    for i, x in enumerate(xs):
        for j, a in enumerate(up_):
            w_ = Vector((0, math.cos(a), -math.sin(a)))
            h = seat.ray_cast(Vector((x, yc, zc_)) + w_ * 0.4, -w_, 0.4)
            rr[i, j] = 0.4 - h[3] if h[0] is not None else np.nan
        y1 = yc + rr[i, -1] * math.cos(up_[-1])
        for j, f in enumerate(fw):
            h = seat.ray_cast(Vector((x, y1 - f, zc_ - 0.4)), Vector((0, 0, 1)), 0.5)
            zz[i, j] = h[0].z if h[0] is not None else np.nan
    for A in (rr, zz):      # outside the body: as at its side
        for j in range(A.shape[1]):
            ok = ~np.isnan(A[:, j])
            A[:, j] = np.interp(xs, xs[ok], A[ok, j]) if ok.any() else A[:, j - 1]
    for _ in range(14):     # taut over the cleft and between the thighs
        rr[1:-1] = np.maximum(rr[1:-1], (rr[2:] + rr[:-2]) / 2)
        zz[1:-1] = np.minimum(zz[1:-1], (zz[2:] + zz[:-2]) / 2)
    curves = []
    for i in range(len(xs)):
        c1 = np.stack([yc + rr[i] * np.cos(up_), zc_ - rr[i] * np.sin(up_)], 1)
        c2 = np.stack([c1[-1, 0] - fw, zz[i]], 1)
        c2[:, 1] = np.minimum(c2[:, 1], c2[0, 1] + 0.10)
        q = np.concatenate([c1, c2])
        for _ in range(8):
            q[1:-1] = 0.5 * q[1:-1] + 0.25 * (q[2:] + q[:-2])
        curves.append(q)
    curves = np.array(curves)

    def on_seat(x, z0, d, lap):
        fi = min(max((x - xs[0]) / 0.01, 0), len(xs) - 1.001)
        i = int(fi)
        q = lerp(curves[i], curves[i + 1], fi - i)
        g = np.gradient(q, axis=0)
        n_ = np.stack([-g[:, 1], g[:, 0]], 1)      # outwards: back, then down
        n_ /= np.linalg.norm(n_, axis=1)[:, None]
        n_ *= np.sign((n_ * (q - (yc, zc_))).sum(1))[:, None]
        q = q + n_ * lap
        s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))])
        s0 = np.interp(-z0, -q[:34, 1], s[:34])
        return np.interp(s0 + d, s, q[:, 0]), np.interp(s0 + d, s, q[:, 1])
    top_z = X[hung & (tag[:, 2] < 0.004) & (np.cos(tag[:, 0]) < -0.3), 2].mean()
    for k in np.where(hung & (np.cos(tag[:, 0]) < -0.3))[0]:
        yy, z2 = on_seat(rest[k, 0], top_z, tag[k, 2], tag[k, 1])
        Y[k] = lerp(X[k], np.array((rest[k, 0], yy, z2)), sst(0.0, 0.05, tag[k, 2]))
    for k in np.where(hung & (np.cos(tag[:, 0]) >= -0.3))[0]:
        x, y, z = Z[k]
        fi = min(max((y - ys[0]) / 0.008, 0), len(ys) - 1.001)
        i = int(fi)
        dz = z - lerp(zc[i], zc[i + 1], fi - i)
        a = math.atan2(x, dz)
        r_ = lerp(np.interp(a, an, R[i], period=2 * math.pi), np.interp(a, an, R[i + 1], period=2 * math.pi), fi - i) + tag[k, 1]
        to = np.array((r_ * math.sin(a), y, z - dz + r_ * math.cos(a)))
        u = sst(0.03, 0.11, tag[k, 2]) * (1 - sst(ys[-1] - 0.01, ys[-1] + 0.03, y))
        Y[k] = lerp(X[k], lerp(Z[k], to, u), sst(0.0, 0.05, tag[k, 2]))
    # out of the fold of the groin, where the blend cut through it
    Ns = bf.vnormals(P, skin.T)
    fold = np.where(hung & (np.cos(tag[:, 0]) >= -0.3) & (tag[:, 1] < 0.0140) & (tag[:, 2] > 0.012))[0]

    def lift(ids, off):
        for _ in range(4):
            for k, o in zip(ids, off):
                loc, _, f_, dist = seat.find_nearest(Vector(Y[k]))
                t_ = Ts[f_]
                nn = (Ns[t_] * bf.bary_of(P, t_, np.array(loc))[:, None]).sum(0)
                nn /= np.linalg.norm(nn)
                need = o - (Y[k] - np.array(loc)) @ nn
                if 0 < need < 0.06:
                    Y[k] += nn * need
    lift(fold, np.minimum(tag[fold, 1], 0.0005 + (tag[fold, 2] - 0.012) * 0.35))
    # the tassets are iron: each pair of lames turns as one on its upper edge and rests on the strips
    for sx in (1, -1):
        ids = np.where(hung & (tag[:, 1] > 0.0140) & (tag[:, 0] * sx > 0))[0]
        H = (M[names.index("Hips")] @ np.concatenate([rest[ids], np.ones((len(ids), 1))], 1)[:, :, None])[:, :3, 0]
        hi = H[:, 2] > H[:, 2].max() - 0.012
        hinge = np.array((0, H[hi, 1].min() * 0.6 + H[hi, 1].mean() * 0.4, H[hi, 2].mean()))
        d = H - hinge

        def short(Q):       # how far each vertex is inside the height it must keep over the thighs, its direction from their middle
            out, way = np.zeros(len(Q)), np.zeros(len(Q))
            for k, (x, y, z) in enumerate(Q):
                fi = min(max((y - ys[0]) / 0.008, 0), len(ys) - 1.001)
                i = int(fi)
                dz = z - lerp(zc[i], zc[i + 1], fi - i)
                way[k] = math.atan2(abs(x), dz)
                out[k] = lerp(np.interp(math.atan2(x, dz), an, R[i], period=2 * math.pi), np.interp(math.atan2(x, dz), an, R[i + 1], period=2 * math.pi), fi - i) + TASSET["lap"] - math.hypot(x, dz)
            return out, way
        def laid(seat, roll):
            c_, s2 = math.cos(math.radians(seat)), math.sin(math.radians(seat))
            q = np.stack([d[:, 0], d[:, 1] * c_ + d[:, 2] * s2, -d[:, 1] * s2 + d[:, 2] * c_], 1)
            m_, (c2, s3) = q[:, 0].mean(), (math.cos(math.radians(roll * sx)), math.sin(math.radians(roll * sx)))
            q = np.stack([m_ + (q[:, 0] - m_) * c2 + q[:, 2] * s3, q[:, 1], q[:, 2] * c2 - (q[:, 0] - m_) * s3], 1)
            Q = hinge + q
            for _ in range(4):
                need, way = short(Q)
                up, aside = way < 1.0, way >= 1.0
                Q[:, 2] += np.max(need[up] / np.cos(way[up]), initial=-0.05)
                need, way = short(Q)
                Q[:, 0] += sx * np.max(need[aside] / np.sin(way[aside]), initial=0.0)
            return Q, float(np.percentile(-short(Q)[0], 90))
        best = min((laid(a, b)[1], a, b) for a in range(60, 100, 5) for b in range(-6, 19, 6))
        print("escarcela sentada: giro %d, caida %d, separacion p90 %.1f mm" % (best[1], best[2], best[0] * 1000))
        hold = sst(0.0, 0.045, rest[ids, 2].max() - rest[ids, 2])[:, None]        # its upper edge stays at the belt
        Y[ids] = X[ids] * (1 - hold) + laid(*best[1:])[0] * hold
        edge = hold[:, 0] < 0.999
        lift(ids[edge], np.full(edge.sum(), 0.004))
    # the wool in the middle falls between the knees at its end: from in front one looked in under the strips
    cur = np.where(hung & (np.abs(s_) < 1e-6) & (np.cos(tag[:, 0]) > 0) & (np.abs(tag[:, 1] - SIT_CLEAR[0]) < 1e-4))[0]
    if len(cur):
        d = np.maximum(tag[cur, 2] - 0.150, 0)
        b = 1 - np.exp(-d / 0.030)
        yk = Y[cur, 1] + d * 0.94 * b
        Y[cur, 1], Y[cur, 2] = yk, Y[cur, 2] - d * 0.97 * b
        Y[cur, 0] *= 1 - 0.55 * b
    # the buckle tips up on the lap (its lower half was under the strips)
    metal = np.zeros(n, bool)
    metal[[v for p in me.polygons if p.material_index in (EDGE, STEEL, DARK) for v in p.vertices]] = True
    buck = np.where(metal & (tag[:, 1] == 0) & (np.abs(rest[:, 0]) < 0.0430) & (rest[:, 1] < 0))[0]
    py, pz = X[buck, 1].max(), X[buck, 2].max()
    dy, dz = X[buck, 1] - py, X[buck, 2] - pz
    c_, s2 = math.cos(math.radians(24)), math.sin(math.radians(24))      # (tipped 62 degrees it read as a squashed oval)
    Y[buck, 1], Y[buck, 2] = py + dy * c_ + dz * s2 - 0.004, pz - dy * s2 + dz * c_ + 0.010
    D = Y - X
    move = unpose(X + D, W, M) - unpose(X, W, M)
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    left = np.where(np.abs(np.sin(tag[:, 0])) < 1e-6, 0.5, (np.sin(tag[:, 0]) > 0) * 1.0)
    for nm, part in (("Sit_L", left), ("Sit_R", 1 - left)):
        sk = ob.shape_key_add(name=nm, from_mix=False)
        sk.data.foreach_set("co", (rest + move * part[:, None]).ravel())
        sk.value = 0.0
    pg.reset_pose(rig)
    print("Sit: %d vertices movidos, hasta %.0f mm" % ((np.linalg.norm(D, axis=1) > 5e-4).sum(), np.linalg.norm(D, axis=1).max() * 1000))


def legs(C, body, rig, skin, keys):
    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    sh = cj.layer(skin, C, cl.cut_shorts(C, dict(top=0.145, in_=-0.085, out=-0.085)), 0.0030, NP, torso=True, seams=(), trim=0.006, mats=(WOOL, TRIM))
    z0, z1 = M["crotch"] + 0.062, M["crotch"] + 0.134
    bl = cj.layer(skin, C, cut_belt(C, z0, z1), EASE_BELT, NP, torso=True, split=False, trim=0, mats=(LEATHER, TRIM),
                  extra=lambda G: -0.0018 * sst(0.10, 0.14, np.abs(G[:, 0])) + 0.009 * np.exp(-(G[:, 0] / 0.075) ** 2) * (G[:, 1] < 0.03) * (1 - sst(z0 + 0.01, z0 + 0.055, G[:, 2])))      # the belly goes in under the belt, the strips do not
    bl.wall_mat = TRIM
    D = Deco(bl)
    De = cj.edging(bl, 0.0085, TRIM, t=0.0022)
    c = np.array([0.0, -M["hipf"], (z0 + z1) / 2])
    runs = D.ring(c, (0, 0, 1), n=144)
    run = max(runs, key=lambda q: len(q[0]))[0]
    m = len(run)
    f = int(np.argmin([abs(math.remainder(k / m - 0.5, 1.0)) for k in range(m)]))
    for k in range(m):      # a row of small steel studs
        if k % 6 == 0 and min(abs(k - f), m - abs(k - f)) > 9:
            D.stud(run[k], 0.0052, 0.0030, STEEL, (0, 0, 0))
    up = max(D.ring(c + (0, 0, 0.024), (0, 0, 1), -0.3, 0.3, 13), key=lambda q: len(q[0]))[0]      # 19 mm up: seated it showed under the belt
    i = up[len(up) // 2]
    R = 0.037
    lathe(D, i, ((R, -0.010), (R, 0.0050), (R * 0.95, 0.0085), (R * 0.86, 0.0085), (R * 0.82, 0.0050)), EDGE, 40)
    lathe(D, i, ((R * 0.84, 0.0045), (R * 0.70, 0.0075), (R * 0.40, 0.0110), (R * 0.10, 0.0125)), STEEL, 40)
    for k in range(12):     # beads round the rim
        a = 2 * math.pi * k / 12
        D.stud(i, 0.0032, 0.0020, EDGE, (R * 0.905 * math.cos(a), R * 0.905 * math.sin(a), 0.0080))
    dome = lambda q: 0.0120 - 0.0075 * min(1.0, q / (R * 0.82)) ** 2.0     # noqa: E731
    for k in range(VAR["claws"]):       # the paw's rake across the disc
        x = k - (VAR["claws"] - 1) / 2
        base = len(D.v)
        sx = np.linspace(-1, 1, 13)
        ln = R * (0.60 - 0.07 * abs(x))
        for q, s in enumerate(sx):
            w = 0.0034 * (0.12 + math.sin(math.pi * min(1.0, 0.16 + 0.42 * (s + 1))) ** 0.8)
            px, py = x * 0.0125 + 0.0050 * math.cos(s * 1.4) + 0.004 * s, -s * ln
            z = dome(math.hypot(px, py))
            D.v += [(i, px - w, py, z - 0.0012), (i, px, py, z + 0.0020), (i, px + w, py, z - 0.0012)]
        for q in range(12):
            a = base + 3 * q
            for e in range(2):
                D.f.append(((a + e, a + 3 + e, a + 4 + e, a + 1 + e), DARK, tuple(range(a, a + 6)), True))
    lo = z0 + 0.028     # from under the belt
    hm = cj.hang_map(C, skin, lo, 0.50, sh)
    hang = []
    n, w = VAR["n"], 2 * math.pi / VAR["n"]
    back = lambda t: (1 - math.cos(t)) / 2    # noqa: E731
    Rh = hm[3][np.argmin(np.abs(hm[1] - (M["crotch"] - 0.02)))]      # angles at equal lengths round the hip (equal angles: the strips overlapped in front)
    th = np.append(hm[2], math.pi)
    arc = np.concatenate([[0], np.cumsum(np.hypot(np.append(Rh, Rh[0])[1:] * np.diff(th), np.diff(np.append(Rh, Rh[0]))))])
    half = arc[-1] / 2

    def even(u):       # 0 = the back centre, 0.5 = the front; the two halves mirror each other
        u = u % 1.0 if not -0.2 < u < 1.2 else u
        x = abs(u - 0.5) * 2
        a = np.interp(min(x, 1.0) * half, arc[len(arc) // 2:] - arc[len(arc) // 2], th[len(th) // 2:])
        a = a + (x - min(x, 1.0)) * math.pi
        return float(math.copysign(a, u - 0.5)) if u != 0.5 else 0.0
    # three rows: blue wool panels and dark strips on the same angles, tan strips over the gaps (a gap on the centres)
    r = random.Random(4)
    for row, (hems, wd, ease, mt, shift) in enumerate(((None, 0, (0.0022, 0.0060), (WOOL, WOOL), 0.0),
                                                       (STRIPS["under"], STRIPS["w"][1], (0.0042, 0.0108), (LEATHER, TRIM), 0.0),
                                                       (STRIPS["hem"], STRIPS["w"][0], (0.0066, 0.0165), (LEATHER2, TRIM), 0.5))):
        for k in range(n):
            t = even((k + shift) / n)
            if row:
                f = strip(C, skin, sh, hm, t, wd, lo, lerp(hems[0], hems[1], back(t)) + r.uniform(-0.020, 0.020), VAR["end"], (ease[0], ease[1] + r.uniform(-0.0015, 0.0020)), mt,
                          r.uniform(-0.045, 0.045))
            else:
                f = cj.sheet(C, skin, sh, hm, dict(span=lambda v, t=t, a=even((k - 0.53) / n), b=even((k + 0.53) / n): (a, b), top=lo, hem=lambda q: STRIPS["wool"], nu=7, nv=9, ease=ease, flare=swing(t),
                                                   folds=(0.0, 0.0), mats=mt, band=(0, 0), hold=0.03))
            strip_weights(f, skin, C, t)
            f.tag = (t, SIT_CLEAR[row])
            hang.append(f)
    for sx in (1, -1):
        hang += tasset(C, skin, sh, hm, z0, lo, sx)
    return piece("legs", body, rig, skin, [sh, bl] + ([Ghost(skin)] if ALL_KEYS else []), [D, De] + hang, keys)


# ------------------------------------------------------------------ boots

def foot_weights(skin, V, side):
    """The nearest skin's weights, on this side's bones (the inner edge of a welt is nearer the other foot: it stretched between both)."""
    W = cl.nearest_weights(skin, skin.P0, V)
    mine, other = ("Left", "Right") if side > 0 else ("Right", "Left")
    for i, g in enumerate(skin.groups):
        if g.startswith(other) and mine + g[len(other):] in skin.groups:
            W[:, skin.groups.index(mine + g[len(other):])] += W[:, i]
            W[:, i] = 0
    return W


LAST = dict(top=0.205, pivot=(-0.050, 0.118), ease=0.0048, nt=32, shaft=9, fan=15, vamp=10, toe=10, cap=0.058)      # m: top of the lower boot, centre of the bend (y from the ankle, height)
SOLE = dict(welt=((0.0070, -0.0100), (0.0066, 0.0022), (0.0056, 0.0036), (0.0012, 0.0036)), sole=((0.0012, 0.0024), (0.0015, 0.0022), (0.0, 0.0004)), ball=-0.0120, arch=-0.0040, heel=-0.0175,
            back=0.058, spring=0.004)       # (height, out from the upper's outline), heights of the bottom


WALL = (0.018, 0.040)       # m: heights between which the boot's side turns upright


def hull_r(Q, dirs, norms):
    """Distance from 0 to the convex hull of Q along each of dirs (least support over the sampled normals)."""
    sup = (Q @ norms.T).max(0)
    c = dirs @ norms.T
    return np.where(c > 0.08, sup / np.maximum(c, 0.08), np.inf).min(1)


def cut_points(P, T, o, n):
    """Points where the triangles T cross the plane (o, n)."""
    E = np.unique(np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0)
    d = (P - o) @ n
    a, b = E[:, 0], E[:, 1]
    m = d[a] * d[b] <= 0
    a, b = a[m], b[m]
    u = d[a] / np.where(d[a] == d[b], 1, d[a] - d[b])
    return P[a] + (P[b] - P[a]) * u[:, None]


def last_grid(C, skin, side):
    """The lower boot as a shoemaker's last: hulls of the foot's sections, fanned round the bend of the ankle, then down to the toes,
    then round the toe; evened. Returns G (stations x angles, angle 0 = the front and the instep), its outer normals."""
    S, P = LAST, skin.P0
    T = skin.T[(P[skin.T][:, :, 0] * side > 0).all(1) & (P[skin.T][:, :, 2] < 0.26).all(1) & (skin.wleg[skin.T] > 0.5).all(1)]
    tip = P[T.ravel()][P[T.ravel(), 2] < 0.06, 1].min()
    yp, zp = C.B["Foot"][1] + S["pivot"][0], S["pivot"][1]
    X, Y, Z = np.eye(3)
    st = [((0, yp, z), -Z, Y) for z in np.linspace(S["top"], zp, S["shaft"], endpoint=False)]       # (point, normal, the section's axis away from the front)
    for f in np.radians(np.linspace(0, 90, S["fan"])):
        st.append(((0, yp, zp), -Z * math.cos(f) - Y * math.sin(f), Y * math.cos(f) - Z * math.sin(f)))
    yc = tip + 0.034
    st += [((0, y, zp), -Y, -Z) for y in np.linspace(yp, yc, S["vamp"])[1:]]
    th = np.linspace(-math.pi, math.pi, S["nt"], endpoint=False)
    nor2 = np.linspace(-math.pi, math.pi, 240, endpoint=False)
    U2 = np.stack([np.sin(th), -np.cos(th)], 1)
    N2 = np.stack([np.sin(nor2), -np.cos(nor2)], 1)
    ctr, rad, ax = [], [], []
    for o, n, d in st:
        o = np.array(o, float)
        Q = cut_points(P, T, o, n) - o
        Q = np.stack([Q[:, 0], Q @ d], 1)
        if abs(n[2]) < 0.999:
            Q = Q[Q[:, 1] > -0.02]
        c = (Q.min(0) + Q.max(0)) / 2
        ctr.append(o + X * c[0] + d * c[1])
        ax.append(d)
        rad.append(hull_r(Q - c, U2, N2))
    ctr, rad, ax = np.array(ctr), np.array(rad), np.array(ax)
    low = P[np.unique(T)]
    low = low[low[:, 1] < yc + 0.012] - ctr[-1]
    sph = np.random.default_rng(2).normal(size=(1500, 3))
    sph /= np.linalg.norm(sph, axis=1)[:, None]
    base = U2[:, :1] * X + U2[:, 1:] * ax[-1]
    bet = np.radians(np.linspace(0, 86, S["toe"] + 1))[1:]
    toe = [base * math.cos(b) - Y * math.sin(b) for b in bet]
    dirs = np.array([U2[:, :1] * X + U2[:, 1:] * d for d in ax] + toe)
    rad = np.vstack([rad, [hull_r(low, t_, sph) for t_ in toe]])
    ctr = np.vstack([ctr, np.repeat(ctr[-1:], len(toe), 0)])
    for _ in range(4):
        c2 = ctr.copy()
        c2[1:-1] = 0.5 * ctr[1:-1] + 0.25 * (ctr[2:] + ctr[:-2])
        rad += ((ctr - c2)[:, None, :] * dirs).sum(2)
        ctr = c2
    raw = rad.copy()
    for q in range(16):
        pad = np.pad(rad, ((1, 1), (0, 0)), mode="edge")
        rad = 0.4 * rad + 0.2 * (pad[2:] + pad[:-2]) + 0.1 * (np.roll(rad, 1, 1) + np.roll(rad, -1, 1))
        rad = np.maximum(rad, raw - (0.0015 if q > 10 else 0.0))
    k0, k1 = S["shaft"], S["shaft"] + S["fan"]
    s = np.arange(len(rad))[:, None]
    ct = np.cos(th)[None, :]
    front, heel = ct ** 2 * (ct > 0), ct ** 2 * (ct < 0)
    ease = S["ease"] + (0.0020 + 0.0065 * front * (1 - sst(len(rad) - 8, len(rad) - 1, s))) * sst(len(rad) - 15, len(rad) - 6, s)     # the toe box is roomier, above all upwards
    ease = ease + 0.0030 * sst(k0 + 4, 0, s)        # so is the shaft
    fold = np.exp(-((s - k0 - 3.5) / 4.2) ** 2) * (0.35 + 0.65 * front) + 0.5 * np.exp(-((s - 4) / 4.0) ** 2) * (0.3 + 0.7 * heel)
    wob = 0.9 * np.sin(2 * th)[None, :] + 0.6 * np.sin(th + 0.7)[None, :]
    G = ctr[:, None, :] + dirs * (rad + ease + 0.0017 * fold * np.sin(2 * math.pi * s / 4.8 + wob))[..., None]
    Ns = bf.vnormals(P, skin.T)
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(x) for x in T])
    for _ in range(3):      # out of the skin, where the folds or the evening sank
        push = np.zeros(G.shape[:2])
        for i in range(len(G)):
            for k in range(S["nt"]):
                loc, _, f, _ = bvh.find_nearest(Vector(G[i, k]))
                nn = (Ns[T[f]] * bf.bary_of(P, T[f], np.array(loc))[:, None]).sum(0)
                push[i, k] = max(0.0034 - (G[i, k] - np.array(loc)) @ (nn / np.linalg.norm(nn)), 0)
        pad = np.pad(push, ((1, 1), (0, 0)), mode="edge")
        push = np.maximum(push, 0.5 * np.maximum.reduce([pad[2:], pad[:-2], np.roll(push, 1, 1), np.roll(push, -1, 1)]))
        G = G + dirs * push[..., None]
    # upright walls over the sole: below WALL the sides, heel and toe go straight down (the last's round underside left a wedge over the
    # welt at the heel, and the toe stood out over the sole as a beak)
    cx, rt = G[k1:, :, 0].mean(), 0.036
    yt, yh = G[..., 1].min() + rt, G[..., 1].max() - rt
    sp = np.stack([np.full(G.shape[:2], cx), np.clip(G[..., 1], yt, yh)], 2)       # the sole's outline as a capsule's: distance from its spine, place along it
    d2 = G[..., :2] - sp
    r2 = np.linalg.norm(d2, axis=2)
    sg = np.where(d2[..., 0] >= 0, 1, -1)
    toe_, heel_ = G[..., 1] < yt, G[..., 1] > yh
    key = np.where(toe_, rt * np.arctan2(np.abs(d2[..., 0]), -d2[..., 1]), np.where(heel_, rt * math.pi / 2 + yh - yt + rt * np.arctan2(d2[..., 1], np.abs(d2[..., 0])), rt * math.pi / 2 + G[..., 1] - yt))
    L_ = rt * math.pi + yh - yt
    key = np.where(sg > 0, key, 2 * L_ - key)      # round the whole boot
    lowz = G[..., 2] < 0.046
    bins = np.linspace(0, 2 * L_, 73)
    mid = (bins[1:] + bins[:-1]) / 2
    edge = np.array([r2[lowz & (key >= p_) & (key < q_)].max() if (lowz & (key >= p_) & (key < q_)).any() else np.nan for p_, q_ in zip(bins[:-1], bins[1:])])
    ok = ~np.isnan(edge)
    edge = np.interp(mid, mid[ok], edge[ok], period=2 * L_)
    for _ in range(5):
        edge = 0.5 * edge + 0.25 * (np.roll(edge, 1) + np.roll(edge, -1))
    want = np.interp(key, mid, edge, period=2 * L_) - 0.0006
    u = (1 - sst(WALL[0], WALL[1], G[..., 2])) * sst(0.62, 0.80, r2 / want) * sst(-0.002, 0.004, G[..., 2])
    G[..., :2] = sp + d2 * (1 + (np.maximum(want / np.maximum(r2, 1e-6), 1) - 1) * u)[..., None]
    N = grid_normals(np.concatenate([G[:, -1:], G, G[:, :1]], 1))[:, 1:-1]
    if ((G - ctr[:, None, :]) * N).sum() < 0:
        N = -N
    return G, N, k0, k1


def last_boot(car, skin, C):
    """Upper, toe cap, ankle strap, welt, sole and heel of both boots."""
    for side in (1, -1):
        G, N, k0, k1 = last_grid(C, skin, side)
        ns, nt = G.shape[:2]

        def put(V, F, at=None):
            """Adds geometry carried by its own nodes, its faces turned away from at(centre)."""
            V = np.array(V, float)
            if at is not None:
                F = [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ (V[list(q)].mean(0) - at(V[list(q)].mean(0))) > 0 else q[::-1], m) for q, m in F]
            b = len(car.Q)
            car.add(V, F, np.arange(len(V)) + b, foot_weights(skin, V, side), solid=False)
            car.Q += [tuple(p) for p in V]

        def tube(rows, nrm, mat, close=None):
            m = len(rows)
            V = np.concatenate(rows)
            F = []
            for j in range(m - 1):
                for k in range(nt):
                    q = (j * nt + k, j * nt + (k + 1) % nt, (j + 1) * nt + (k + 1) % nt, (j + 1) * nt + k)
                    F.append((q if np.cross(V[q[2]] - V[q[0]], V[q[3]] - V[q[1]]) @ (nrm[j][k] + nrm[j + 1][(k + 1) % nt]) > 0 else q[::-1], mat))
            if close is not None:
                V = np.vstack([V, close])
                o = (m - 1) * nt
                for k in range(nt):
                    q = (o + k, o + (k + 1) % nt, len(V) - 1)
                    F.append((q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])[1] < 0 else q[::-1], mat))
            put(V, F)
        tip = G[-1].mean(0) + (0, -0.0006, 0)
        tube(list(G), list(N), LEATHER, tip)
        # toe cap: the upper's own front, 2 mm over it, its edge rounded in
        ycap = G[:, :, 1].min() + LAST["cap"]
        kc = next(k for k in range(k1, ns) if G[k, nt // 2, 1] < ycap)
        rows = [G[kc] - N[kc] * 0.0015, G[kc] + N[kc] * 0.0016] + [G[k] + N[k] * 0.0024 for k in range(kc, ns)]
        rows[2] = rows[2] + (G[kc + 1] - G[kc]) * 0.18
        for q in rows:      # its underside stays inside the welt (it showed through it as teeth)
            q[:, :2] += (np.array((G[k1:, :, 0].mean(), ycap)) - q[:, :2]) * (0.16 * (1 - sst(0.0020, 0.0065, q[:, 2])))[:, None]
        tube(rows, [N[kc - 1], N[kc]] + [N[k] for k in range(kc, ns)], TRIM, tip + (0, -0.0026, 0))
        # ankle strap: a band round the bend, a round steel button outside
        s0, w = k0 - 1.2, 0.0155
        i = int(s0)
        g, n_ = lerp(G[i], G[i + 1], s0 - i), lerp(N[i], N[i + 1], s0 - i)
        al = G[i + 1] - G[i]
        al = al / np.linalg.norm(al, axis=1)[:, None]
        for _ in range(6):
            n_ = 0.5 * n_ + 0.25 * (np.roll(n_, 1, 0) + np.roll(n_, -1, 0))
        n_ /= np.linalg.norm(n_, axis=1)[:, None]
        prof = ((-0.5, -0.001), (-0.5, 0.0030), (-0.36, 0.0042), (0.36, 0.0042), (0.5, 0.0030), (0.5, -0.001))
        tube([g + al * (u * w) + n_ * h for u, h in prof], [n_ - al * 3, n_ - al, n_, n_, n_ + al, n_ + al * 3], TRIM)
        j = int(np.argmax(g[:, 0] * side))
        put(*disc(g[j] + n_[j] * 0.0030, n_[j], ((0.0105, 0), (0.0105, 0.0025), (0.0090, 0.0042), (0.0060, 0.0036), (0.0020, 0.0052)), 16, STEEL))
        # outline of the upper just over the welt
        F3 = [(i * nt + k, i * nt + (k + 1) % nt, (i + 1) * nt + (k + 1) % nt) for i in range(ns - 1) for k in range(nt)]
        F3 += [(i * nt + k, (i + 1) * nt + (k + 1) % nt, (i + 1) * nt + k) for i in range(ns - 1) for k in range(nt)]
        Qs = [cut_points(G.reshape(-1, 3), np.array(F3), np.array((0, 0, z)), np.array((0, 0, 1.0)))[:, :2] for z in (0.006, 0.012, 0.018, 0.024, 0.032, 0.040)]
        c = (Qs[0].min(0) + Qs[0].max(0)) / 2
        na = 44
        A = np.linspace(-math.pi, math.pi, na, endpoint=False)
        U = np.stack([np.sin(A), -np.cos(A)], 1)
        R = np.zeros(na)
        for Q in Qs:
            a, r = np.arctan2(Q[:, 0] - c[0], -(Q[:, 1] - c[1])), np.linalg.norm(Q - c, axis=1)
            o = np.argsort(a)
            R = np.maximum(R, np.interp(A, a[o], r[o], period=2 * math.pi))
        for _ in range(2):
            R = 0.5 * R + 0.25 * (np.roll(R, 1) + np.roll(R, -1))
        ring0 = c + U * R[:, None]
        y0, y1 = ring0[:, 1].max(), ring0[:, 1].min()
        v = (y0 - ring0[:, 1]) / (y0 - y1)      # 0 heel .. 1 toe
        zb = lerp(SOLE["arch"], SOLE["ball"], sst(0.36, 0.56, v)) + SOLE["spring"] * sst(0.80, 1.0, v) ** 2
        mid = lambda p: np.array((c[0], min(max(p[1], y1 + 0.035), y0 - 0.030), -0.003))    # noqa: E731
        rings = {"welt": [(np.full(na, z), o_) for z, o_ in SOLE["welt"]], "sole": [(np.full(na, SOLE["sole"][0][0]), SOLE["sole"][0][1])] + [(zb + z, o_) for z, o_ in SOLE["sole"][1:]]}
        for key, mat in (("welt", LEATHER2), ("sole", TRIM)):
            V = np.concatenate([np.column_stack([c + U * (R + o_)[:, None], z]) for z, o_ in rings[key]])
            m = len(rings[key])
            put(V, [((j * na + k, j * na + (k + 1) % na, (j + 1) * na + (k + 1) % na, (j + 1) * na + k), mat) for j in range(m - 1) for k in range(na)], mid)
            if key == "sole":       # its bottom: strips across (the arch's bend is in them)
                h = na // 2
                q_ = [(k, k + 1, na - k - 1, na - k) for k in range(1, h - 1)] + [(0, 1, na - 1), (h - 1, h, h + 1)]
                put(V[-na:], [(q, mat) for q in q_], lambda p: p + (0, 0, 0.01))
        hx = sorted(np.where(ring0[:, 1] >= y0 - SOLE["back"])[0], key=lambda k: math.remainder(A[k] - math.pi, 2 * math.pi))       # round the heel from one end to the other
        m = len(hx)
        V = np.concatenate([np.column_stack([c + U[hx] * (R[hx] + o_)[:, None], np.full(m, z)]) for z, o_ in ((SOLE["arch"] + 0.004, 0.0020), (SOLE["heel"] + 0.0012, 0.0004), (SOLE["heel"], -0.0010))])
        F = [((j * m + k, j * m + k + 1, (j + 1) * m + k + 1, (j + 1) * m + k), TRIM) for j in range(2) for k in range(m - 1)]
        F += [((j * m + m - 1, j * m, (j + 1) * m, (j + 1) * m + m - 1), TRIM) for j in range(2)]
        F += [((2 * m + k, 2 * m + k + 1, 2 * m + m - 2 - k, 2 * m + m - 1 - k), TRIM) for k in range((m - 1) // 2)]
        hc = np.array((*ring0[hx].mean(0), (SOLE["arch"] + SOLE["heel"]) / 2))
        put(V, [(tuple(dict.fromkeys(q)), mt) for q, mt in F], lambda p: hc)


def leg_map(C, V, T, z0, z1, side, rounds=3):
    """Axis point and radius of a surface round one leg by height and angle (0 front, + to her left)."""
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    bvh = BVHTree.FromPolygons([tuple(p) for p in V], [tuple(t) for t in T])
    zs, as_ = np.linspace(z0 + 0.001, z1 - 0.001, 70), np.linspace(-math.pi, math.pi, 72, endpoint=False)
    ax = [cl.limb_point(C, "Foot", "LowerLeg", (z - F_[2]) / (K[2] - F_[2]), side)[0] for z in zs]
    R = np.zeros((len(zs), len(as_)))
    for i, p in enumerate(ax):
        for j, a in enumerate(as_):
            h = bvh.ray_cast(Vector(p), Vector((math.sin(a), -math.cos(a), 0)), 0.14)      # from inside: the other leg is nearer than 14 cm
            R[i, j] = h[3] if h[0] is not None else (R[i - 1, j] if i else 0.05)
    for _ in range(rounds):
        R = 0.5 * R + 0.25 * (np.roll(R, 1, 1) + np.roll(R, -1, 1))

    def at(z, a):
        fz = min(max((z - zs[0]) / (zs[1] - zs[0]), 0), len(zs) - 1.001)
        fa = ((a + math.pi) / (2 * math.pi) * len(as_)) % len(as_)
        i, j = int(fz), int(fa)
        u, v = fz - i, fa - j
        q = lambda m: R[m, j] * (1 - v) + R[m, (j + 1) % len(as_)] * v    # noqa: E731
        return lerp(ax[i], ax[i + 1], u), q(i) * (1 - u) + q(i + 1) * u
    return at


# short greave: heights (lower edge at the shin, its rise at the ends, top), reach inwards and outwards (rad), outer face over the fur's shell
GREAVE = dict(z=(0.216, 0.026, 0.449), drop=0.045, reach=(1.12, 1.45), out=0.0105, ridge=0.0050, thick=0.0026)
# knee cop, fixed to the greave: heights of its foot, middle and top, half widths at the foot and the middle, outer face over what is under it, dome
KNEE = dict(z=(0.436, 0.530, 0.580), half=(0.025, 0.041), out=0.0060, dome=0.0120, thick=0.0026)


def in_greave(z, b):
    """b: angle outwards from the shin."""
    lo, up, hi = GREAVE["z"]
    e = GREAVE["reach"][int(b > 0)]
    return abs(b) < e and lo + up * (abs(b) / e) ** 2 < z < hi - GREAVE["drop"] * (abs(b) / e) ** 3


def greaves(car, skin, C, fb_, z0, z1):
    """Greave, knee cop and the thongs that tie them over the fur, both legs; rigid on the shin."""
    g0, gu, g1 = GREAVE["z"]
    for side in (1, -1):
        gi = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        fur = leg_map(C, fb_.base[0], fb_.cl.T, z0, z1, side)
        P0 = skin.P0
        bare = leg_map(C, P0, skin.T[(P0[skin.T][:, :, 0] * side > 0).all(1) & (skin.wleg[skin.T] > 0.6).all(1)], 0.40, 0.62, side)
        out = lambda a: np.array((math.sin(a), -math.cos(a), 0.0))     # noqa: E731

        def outer(z, a):
            """The greave's outer face (radius), without its lips."""
            b = a * side
            e = abs(b) / GREAVE["reach"][int(b > 0)]
            return fur(min(z, z1 - 0.012), a)[1] + GREAVE["out"] * lerp(1.0, 0.80, sst(0.75, 1.0, e)) * lerp(0.62, 1.0, sst(g0, g0 + 0.05, z)) + GREAVE["ridge"] * max(0.0, 1 - abs(b) / 0.34) ** 1.2 * sst(g0, g0 + 0.04, z)

        def put(V, F):
            V = np.array(V, float)
            W = np.zeros((len(V), len(skin.groups)))
            W[:, gi] = 1
            b = len(car.Q)
            ids = np.arange(len(V))
            car.add(V, F, ids + b, W, solid=False)
            car.Q += [tuple(p) for p in V]

        def plate(G, thick, claws=()):
            nu, nv = G.shape[:2]
            for _ in range(2):
                G[1:-1, 1:-1] = 0.6 * G[1:-1, 1:-1] + 0.1 * (G[2:, 1:-1] + G[:-2, 1:-1] + G[1:-1, 2:] + G[1:-1, :-2])
            N = grid_normals(G)
            c = np.array([*fur(G[..., 2].mean(), 0)[0][:2], G[..., 2].mean()])
            if ((G - c) * N * (1, 1, 0)).sum() < 0:
                N = -N
            V, F, _ = shell(G, N, thick, STEEL, edge=EDGE)
            put(V, turn(F, V, c, nu * nv))
            for pts, w in claws:
                put(*inlay(G, N, pts, w, 0.0012, DARK)[:2])
            return G, N
        # greave
        us, (vs, lp) = rim_cols(23, 0.075), rim_rows(16, 0.0020)
        G = np.zeros((len(us), len(vs), 3))
        for i, u in enumerate(us):
            b = u * GREAVE["reach"][int(u > 0)]
            for j, v in enumerate(vs):
                z = lerp(g1 - GREAVE["drop"] * abs(u) ** 3, g0 + gu * u * u, v)
                r_ = outer(z, b * side) + lp[j] + 0.0016 * (i in (0, len(us) - 1))
                G[i, j] = fur(z, 0)[0] * (1, 1, 0) + (0, 0, z) + out(b * side) * r_
        n_ = VAR["claws"]
        cl_ = [([(15.2 + 1.35 * (q - (n_ - 1) / 2) + 0.8 * x + 0.4 * math.sin(math.pi * x), 8.2 + 2.3 * x) for x in np.linspace(0, 1, 12)], 0.0022) for q in range(n_)]
        plate(G, GREAVE["thick"], cl_)
        # knee cop: an oval dome over the knee, its foot over the greave's top
        us, vs = rim_cols(19, 0.044, 0.004), np.concatenate([[0, 0.03], np.linspace(0.10, 0.90, 11), [0.97, 1.0]])
        k0_, km, k1_ = KNEE["z"]
        G = np.zeros((len(us), len(vs), 3))
        for i, u in enumerate(us):
            for j, v in enumerate(vs):
                z = lerp(k0_, k1_, v)
                y = (z - km) / ((k1_ - km) if z > km else (km - k0_))        # -1 foot, 0 the knee, 1 top
                w = KNEE["half"][1] * math.sqrt(max(0.0, 1 - 0.90 * y * y)) if y > 0 else lerp(KNEE["half"][1], KNEE["half"][0], sst(0.05, 0.95, -y))
                z += (0.011 if y > 0 else -0.008) * (1 - u * u) * sst(0.4, 1.0, abs(y))
                a = 0.0
                for _ in range(4):      # the angle whose point is u * w aside
                    a = math.asin(max(-0.95, min(0.95, u * w / max(bare(z, a * side)[1], 0.03))))
                a *= side
                under = bare(z, a)[1]
                under = max(under, (fur(min(z, z1 - 0.008), a)[1] + 0.0052) * (1 - sst(z1 - 0.002, z1 + 0.026, z)))
                if z < g1 + 0.02:
                    under = max(under, lerp(outer(z, a) + 0.0026, 0, sst(g1 + 0.002, g1 + 0.02, z)))
                rho = min(1.0, (abs(u) ** 2.4 + abs(y) ** 2.4) ** (1 / 2.4))
                lip = 0.0020 * (i in (0, len(us) - 1) or j in (0, len(vs) - 1))
                G[i, j] = bare(z, 0)[0] * (1, 1, 0) + (0, 0, z) + out(a) * (under + lerp(0.0030, KNEE["out"], sst(-1.0, -0.4, y)) * lerp(1.0, 0.60, abs(u) ** 2) + KNEE["dome"] * math.sqrt(max(0.0, 1 - rho * rho)) + 0.0030 * max(0.0, 1 - abs(u) / 0.25) * (1 - abs(y) ** 4) + lip)
        cu = []
        for _ in range(6):      # fair over the step from the fur's bound top to the skin, never inwards
            B = G.copy()
            B[1:-1, 1:-1] = 0.5 * G[1:-1, 1:-1] + 0.125 * (G[2:, 1:-1] + G[:-2, 1:-1] + G[1:-1, 2:] + G[1:-1, :-2])
            G = B
        G, N = plate(G, KNEE["thick"], cu)
        for i in (3, len(us) - 4):      # riveted to the greave
            put(*disc(G[i, 2] - N[i, 2] * 0.001, N[i, 2], ((0.0048, 0), (0.0044, 0.0016), (0.0022, 0.0030)), 10, EDGE))
        m_ = len(us) // 2
        put(*disc(G[m_, 10] - N[m_, 10] * 0.003, N[m_, 10], ((0.0125, 0), (0.0125, 0.0035), (0.0105, 0.0052), (0.0080, 0.0044), (0.0025, 0.0085)), 16, EDGE))
        leg_tree = BVHTree.FromPolygons([tuple(p) for p in P0], [tuple(t) for t in skin.T[(P0[skin.T][:, :, 0] * side > 0).all(1) & (skin.wleg[skin.T] > 0.6).all(1)]])
        # the strap that holds it, round the bare knee under the cop, carried by the skin
        na = 26
        as2 = np.linspace(-math.pi, math.pi, na, endpoint=False)
        V = []
        for a in as2:
            for dz, h in ((-0.0065, -0.0006), (-0.0065, 0.0024), (0.0065, 0.0024), (0.0065, -0.0006)):
                z = KNEE["z"][1] + dz
                loc, nn, _, _ = leg_tree.find_nearest(Vector(bare(z, 0)[0] * (1, 1, 0) + (0, 0, z) + out(a) * bare(z, a)[1]))
                nn = np.array(nn)
                if nn @ out(a) < 0:
                    nn = -nn
                V.append(np.array(loc) + nn * (0.0006 + h) + (0, 0, z - loc.z))
        V = np.array(V)
        F = [((4 * k + q, 4 * ((k + 1) % na) + q, 4 * ((k + 1) % na) + q + 1, 4 * k + q + 1), TRIM) for k in range(na) for q in range(3)]
        ctr = bare(KNEE["z"][1], 0)[0]
        F = [(q if np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]]) @ ((V[list(q)].mean(0) - ctr) * (1, 1, 0) if q[0] % 4 == 1 else np.array((0, 0, -1.0 if q[0] % 4 == 0 else 1.0))) > 0 else q[::-1], m) for q, m in F]
        b0_ = len(car.Q)
        car.add(V, F, np.arange(len(V)) + b0_, foot_weights(skin, V, side), solid=False)
        car.Q += [tuple(p) for p in V]
        # thongs wound in crosses over fur and greave
        for zc, tl in ((0.252, 0.34), (0.252, -0.34), (0.345, 0.34), (0.345, -0.34)):
            na = 36
            as2 = np.linspace(-math.pi, math.pi, na, endpoint=False)
            top = 0.0012 * (tl > 0)
            rr, z_ = np.zeros(na), np.zeros(na)
            for k, a in enumerate(as2):
                z_[k] = zc + math.tan(tl) * 0.055 * math.sin(a)
                rr[k] = fur(z_[k], a)[1] + 0.0066
                if in_greave(z_[k], a * side):
                    rr[k] = max(rr[k], outer(z_[k], a))
            raw = rr.copy()
            for _ in range(3):
                rr = np.maximum(0.5 * rr + 0.25 * (np.roll(rr, 1) + np.roll(rr, -1)), raw)
            V = []
            for k, a in enumerate(as2):
                p = fur(z_[k], a)[0] * (1, 1, 0) + (0, 0, z_[k])
                q = [p + out(a) * (rr[k] + h) + (0, 0, dz) for dz, h in ((-0.006, -0.0045), (-0.006, 0.0010 + top), (-0.0048, 0.0018 + top), (0.0048, 0.0018 + top), (0.006, 0.0010 + top), (0.006, -0.0045))]
                V += [q[0], q[1], q[1], q[2], q[2], q[3], q[3], q[4], q[4], q[5]]      # (hard edges: smooth, the thong read as a hose)
            V = np.array(V)
            F = [((10 * k + q, 10 * ((k + 1) % na) + q, 10 * ((k + 1) % na) + q + 1, 10 * k + q + 1), TRIM) for k in range(na) for q in (0, 2, 4, 6, 8)]
            ctr = fur(zc, 0)[0]
            fix = []
            for q, m in F:
                n = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
                mid = V[list(q)].mean(0)
                want = (mid - ctr) * (1, 1, 0)
                k = q[0] % 10
                want = np.array((0, 0, -1.0)) if k == 0 else np.array((0, 0, 1.0)) if k == 8 else want
                fix.append((q if n @ want > 0 else q[::-1], m))
            put(V, fix)


def boot_fur(car, skin, C, fb_, z0, z1):
    """Cards of fur down each leg, lying on the shell (a map of its radius by height and angle)."""
    zs = np.linspace(z0 + 0.001, z1 - 0.001, 70)
    r, count = random.Random(5), 0
    for side in (1, -1):
        g = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        at = leg_map(C, fb_.base[0], fb_.cl.T, z0, z1, side)
        for z in np.arange(z1 - 0.0055, z0 + 0.004, -0.0108):
            m = int(2 * math.pi * at(z, 0)[1] / 0.0105)
            for k in range(m):
                a0 = 2 * math.pi * (k + r.random()) / m
                zz = z - r.uniform(0, 0.0108) * (z < z1 - 0.01)
                drift, curl = r.gauss(0, 0.20), r.gauss(0, 0.25)
                b_ = math.remainder(a0, 2 * math.pi) * side
                e_ = GREAVE["reach"][int(b_ > 0)]
                if abs(b_) < e_ - 0.10 and zz > GREAVE["z"][0] + GREAVE["z"][1] * (b_ / e_) ** 2 + 0.024:
                    continue        # under the iron

                def path(d):
                    z_ = zz - d
                    a = a0 + (drift + curl * d / 0.04) * d / 0.055
                    low = max(zs[0] - z_, 0.0)
                    z_ = max(z_, zs[0])
                    (p, rad), (p2, rad2) = at(z_, a), at(min(z_ + 0.012, z1), a)
                    n = np.array((math.sin(a), -math.cos(a), 0.0))
                    flow = (p + n * rad) - (p2 + n * rad2)
                    flow = flow / max(np.linalg.norm(flow), 1e-6) if np.linalg.norm(flow) > 1e-4 else np.array((0, 0, -1.0))
                    nn = n - flow * (n @ flow)
                    nn /= np.linalg.norm(nn)
                    return p + n * (rad - 0.25 * low) + np.array((0, 0, -low)), nn, flow
                V, F, uv, nrm = card(r, path, CARD["len"] * (0.95 if z > 0.40 else 0.80), CARD["w"], 1.0 if z > 0.41 else 0.8)
                W = np.zeros((len(V), len(skin.groups)))
                W[:, g] = 1
                car.add(V, F, np.full(len(V), len(car.Q)), W, uv, solid=False, nrm=nrm)
                car.Q.append(tuple(path(0)[0]))
                count += 1
    return count


def feet(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = Ghost(skin)
    z0, z1 = 0.185, 0.462
    fb_ = cj.layer(skin, C, cj.cut_legband(C, dict(z0=z0, z1=z1)), 0.0085, NP, trim=0, mats=(FURBASE, FURBASE),
                   extra=lambda G: 0.0075 * sst(0.385, 0.43, G[:, 2]) * (1 - sst(0.437, z1, G[:, 2])) - 0.0035 * sst(0.45, z1, G[:, 2]))
    F_, K = C.B["Foot"], C.B["LowerLeg"]
    G0 = fb_.base[0]
    sd = np.sign(G0[:, 0])
    u = (G0[:, 2] - F_[2]) / (K[2] - F_[2])
    cx, cy = lerp(F_[0], K[0], u) * sd, lerp(F_[1], K[1], u)
    fb_.fur_uv = np.stack([(np.arctan2(G0[:, 0] - cx, -(G0[:, 1] - cy)) / (2 * math.pi) + 0.5) * BOOT_TURNS, -G0[:, 2] / FUR_TILE], 1)
    fb_.wall_mat = LEATHER
    car = Carrier(ghost, skin.wleg > 0.5)
    D = Deco(fb_)
    for side in (1, -1):
        p, ax = cl.limb_point(C, "Foot", "LowerLeg", (z1 - 0.009 - F_[2]) / (K[2] - F_[2]), side)      # bound top: the roots of the first cards show
        for run, closed in D.ring(p, ax, n=36, reach=0.14):
            D.strap(run, closed, 0.0130, TRIM, t=0.0052)
    count = boot_fur(car, skin, C, fb_, z0, z1)
    last_boot(car, skin, C)
    iron = Carrier(ghost, skin.wleg > 0.5)
    greaves(iron, skin, C, fb_, z0, z1)
    print("botas: %d mechones" % count)
    return piece("feet", body, rig, skin, [fb_, ghost], [D, car.bind(), iron.bind()], keys)


# ------------------------------------------------------------------ checks and shots

SLOTS = ("chest", "shoulder", "arms", "legs", "feet")
KEYS = ("Weight_Heavy", "Weight_Thin", "Hips_Wide", "Muscle_High", "Thighs_Thick")


def pose_run(r, k):
    """Running stride: left thigh up, right leg back, arms opposite with bent elbows."""
    pg.pose_arms_down(r, k)
    for b, a in (("Spine", -8), ("LeftUpperLeg", -62), ("LeftLowerLeg", 75), ("RightUpperLeg", 32), ("RightLowerLeg", 50)):
        pg.rotw(r, b, (1, 0, 0), a)
    for s, a in ((1, -35), (-1, 35)):
        pg.rotw(r, ("Left" if s > 0 else "Right") + "UpperArm", (1, 0, 0), -a)
        pg.rotw(r, ("Left" if s > 0 else "Right") + "LowerArm", (1, 0, 0), -70)


def poses():
    import personajes_galeria as pgal

    def squat(r, k):
        pg.pose_arms_down(r, 1.0)
        pg.rotw(r, "Spine", (1, 0, 0), -15)
        for sd in ("Left", "Right"):
            pg.rotw(r, sd + "UpperLeg", (1, 0, 0), -115)
            pg.rotw(r, sd + "LowerLeg", (1, 0, 0), 140)
    import armadura_brazos as ab_

    def wide(r, k):     # arms 24 degrees off the body (book 2026-11-23: wide hips need 22)
        fp.arms_down(r, k)
        for sd, a in (("Left", -6), ("Right", 6)):
            pg.rotw(r, sd + "UpperArm", (0, 1, 0), a)
    return dict(cl.poses("f") + [("arriba", pgal.pose_overhead), ("correr", pose_run), ("cuclillas", squat), ("adelante", ab_.pose_forward), ("abajo24", wide)])


def bust_uv(ob):
    """UVs projected on a bust near the biggest (projected on the half grown one, the grain came out enlarged at 100)."""
    kb = ob.data.shape_keys
    if not kb or "Bust_55" not in kb.key_blocks:
        return
    for n, x in (("Bust_55", 0.4), ("Bust_Max", 0.6)):
        kb.key_blocks[n].value = x
    tmp = ob.shape_key_add(name="uv_tmp", from_mix=True)
    ob.active_shape_key_index = kb.key_blocks.find("uv_tmp")       # edit mode (smart project) works on the active key
    pp.world_uv(ob)
    ob.shape_key_remove(kb.key_blocks["uv_tmp"])
    for n in ("Bust_55", "Bust_Max"):
        kb.key_blocks[n].value = 0.0
    ob.active_shape_key_index = 0


CAPS = dict(chest=0.004, legs=0.003, feet=0.0025)       # m: with cj's 6 mm the plates lost their round corners


def lighten(built, rig):
    P = poses()
    tot = [0, 0]
    for s, ob in built.items():
        r = ml.lighten(ob, ml.shapes_of(ob, rig, (P["guardia"], P["sentada"]), cj.BUST + ("Weight_Heavy", "Weight_Thin")), TRIS[s], cap=CAPS.get(s, cj.LIGHT_CAP))
        if s == "chest":
            bust_uv(ob)
        fur_uv(ob)
        fur_normals(ob)
        if s != "legs":
            ob.data.attributes.remove(ob.data.attributes["tira"])
        tot = [tot[0] + r[0], tot[1] + r[1]]
        print("  %s %d -> %d" % (s, r[0], r[1]))
    print("JUEGO oso: %d -> %d triangulos" % tuple(tot))


BODY = {"b35": cl.BAR[35], "b70": cl.BAR[70], "b100": cl.BAR[100], "b0": cl.BAR[0], "pesada": {"Weight_Heavy": 1.0}, "delgada": {"Weight_Thin": 1.0},
        "cadera": {"Hips_Wide": 1.0}}


def shots(body, rig, obs, which=None, px=1600):
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    bf.hide_under(body)
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = round(px / 420 * 100)
    P, H = poses(), 1.70
    wig = cj.Wig(body, rig, "alborotado")

    def shot(name, pose, rz, pivot=0.52, ortho=1.12, keys="b35"):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = BODY[keys] if obs[0].data.shape_keys and len(obs[0].data.shape_keys.key_blocks) > 1 else {}
        cl.set_keys([body] + obs, k)
        wig.wear(None, [], "suelto")
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        fl.drive_sit_keys(rig, obs)
        ap.tile(rig, rz, "", os.path.join(TILES, name + ".png"), pivot * H, ortho * H)
    shot("frente", "abajo", 0), shot("espalda", "abajo", 180), shot("34", "abajo", 30), shot("34izq", "abajo", -35), shot("perfil", "abajo", 90)
    shot("34atras", "abajo", 145), shot("perfilizq", "abajo", -90)
    shot("guardia", "guardia", 25), shot("guardiaatras", "guardia", 150), shot("sentada", "sentada", -40, 0.40, 0.95), shot("sentadafrente", "sentada", 10, 0.40, 0.95)
    shot("correr", "correr", -60), shot("correr2", "correr", 35), shot("arriba", "arriba", 15, 0.56, 1.25), shot("cuclillas", "cuclillas", -35, 0.55, 1.0), shot("T", "T", 0, 0.56, 1.1)
    shot("adelante", "adelante", 30)
    shot("c_pecho", "abajo", 10, 0.74, 0.40), shot("c_manto", "abajo", 45, 0.79, 0.32), shot("c_mantoizq", "abajo", -40, 0.79, 0.32), shot("c_mantoatras", "abajo", 170, 0.77, 0.36)
    shot("c_cinto", "abajo", 15, 0.53, 0.36), shot("c_tiras", "abajo", -25, 0.45, 0.36), shot("c_botas", "abajo", 30, 0.14, 0.34), shot("c_brazo", "abajo", 80, 0.60, 0.34), shot("c_costado", "T", 90, 0.70, 0.36)
    shot("c_atras", "abajo", 180, 0.62, 0.36)
    shot("c_botaslado", "abajo", 90, 0.10, 0.26), shot("c_botasatras", "abajo", 160, 0.10, 0.26), shot("c_suela", "correr", 35, 0.10, 0.34), shot("sentadaatras", "sentada", 150, 0.40, 0.95)
    shot("sentadalado", "sentada", -90, 0.36, 0.60)
    shot("c_grebas", "abajo", 30, 0.27, 0.40), shot("c_rodillas_sentada", "sentada", 40, 0.22, 0.46), shot("pesada_24", "abajo24", 25, keys="pesada"), shot("cadera_24", "abajo24", 25, keys="cadera")
    for b in ("b0", "b70", "b100", "pesada", "delgada", "cadera"):
        shot(b + "_34", "abajo", 25, keys=b), shot(b + "_pecho", "abajo", 10, 0.74, 0.42, keys=b), shot(b + "_guardia", "guardia", 25, 0.62, 0.75, keys=b), shot(b + "_perfil", "abajo", 90, 0.66, 0.62, keys=b)
        shot(b + "_sentada", "sentada", 10, 0.40, 0.95, keys=b)
    wig.remove()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def gaps(body, rig, skin, obs):
    """Per piece, arms down, bust 35: distance from its vertices to the nearest of skin or other piece (p50, p90, max, mm), and
    islands with no surface within 1.5 mm."""
    cl.set_keys([body] + obs, cl.BAR[35])
    P = posed(body, rig, fp.arms_down)
    tb = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
    dat = {}
    for o in obs:
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = e.to_mesh()
        me.calc_loop_triangles()
        dat[o.name] = (np.array([v.co for v in me.vertices]), [tuple(t.vertices) for t in me.loop_triangles], [m.material_index for m in me.loop_triangles])
        e.to_mesh_clear()
    for o in obs:
        V, T, mi = dat[o.name]
        T = np.array(T)
        lab = np.arange(len(V))
        while True:
            lo = lab[T].min(1)
            new = lab.copy()
            for k in range(3):
                np.minimum.at(new, T[:, k], lo)
            new = new[new]
            if (new == lab).all():
                break
            lab = new
        d = np.array([tb.find_nearest(Vector(p))[3] for p in V])
        others = [BVHTree.FromPolygons([tuple(p) for p in dat[q.name][0]], dat[q.name][1]) for q in obs if q is not o]
        lone = []
        for l in np.unique(lab[T.ravel()]):
            ids = np.where(lab == l)[0]
            best = d[ids].min()
            for b in others:
                best = min([best] + [h[3] for h in (b.find_nearest(Vector(V[i]), 0.03) for i in ids[::max(1, len(ids) // 24)]) if h[0] is not None])
            rest = T[lab[T[:, 0]] != l]
            if best > 0.0015 and len(rest):
                own = BVHTree.FromPolygons([tuple(p) for p in V], [tuple(t) for t in rest])
                mine = BVHTree.FromPolygons([tuple(p) for p in V], [tuple(t) for t in T[lab[T[:, 0]] == l]])
                best = 0.0 if own.overlap(mine) else min([best] + [h[3] for h in (own.find_nearest(Vector(V[i]), 0.03) for i in ids[::max(1, len(ids) // 24)]) if h[0] is not None])
            if best > 0.0015:
                lone.append((len(ids), round(best * 1000, 1), tuple(np.round(V[ids].mean(0), 2))))
        print("HUECOS %s: piel p50 %.1f p90 %.1f max %.1f mm; islas a mas de 1,5 mm de toda superficie: %d %s" % (o.name, *(np.percentile(d, q) * 1000 for q in (50, 90, 100)), len(lone), lone[:8]))
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm)")
    P = poses()
    for tag, k in BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "abajo24", "paso", "guardia", "sentada", "correr", "cuclillas", "arriba"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            fl.drive_sit_keys(rig, obs)
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[1],) + cl.inside(body, skin, o)) for o in obs)
            if obs[0].name.startswith("guerrero_pecho"):
                line += "  COPAS %d de %d" % cl.bare_cup(body, skin, obs[0], C)
            if pose in ("abajo", "abajo24", "paso", "correr"):     # hands against the skirt
                e = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
                P_ = [tuple(v.co) for v in e.to_mesh().vertices]
                e.to_mesh_clear()
                hg = [i for i, g in enumerate(skin.groups) if any(x in g for x in ("Hand",) + cl.FINGERS)]
                hand = BVHTree.FromPolygons(P_, [tuple(x) for x in skin.T[(skin.Wb[:, hg].sum(1)[skin.T] > 0.5).all(1)]])
                o = next(o for o in obs if o.name.startswith("guerrero_piernas"))
                e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
                mq = e.to_mesh()
                line += "  MANOS %d" % len(hand.overlap(BVHTree.FromPolygons([tuple(v.co) for v in mq.vertices], [tuple(p.vertices) for p in mq.polygons])))
                e.to_mesh_clear()
                hips = BVHTree.FromPolygons(P_, [tuple(x) for x in skin.T[((skin.wleg[skin.T] > 0.05) | (skin.Wb[:, skin.groups.index("Hips")][skin.T] > 0.3)).all(1)]])
                line += " (piel contra piel %d)" % len(hand.overlap(hips))
            print(line)
        sys.stdout.flush()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def drop_loose(ob):
    """Removes loose Ghost vertices when lighten() did not run (denso)."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    bm.to_mesh(ob.data)
    bm.free()


def settle_keys(ob, null):
    """Subtracts the unfolding change common to all non-basis keys and drops zero-delta keys (reuses placas_caballero.settle_keys)."""
    import placas_caballero as pc
    pc.settle_keys(ob, null)


GREY = (0.73,) * 3      # sRGB: under half in linear, where unity_maps only multiplies; Unity's tint over it is the rarity's colour
GREY_FUR = ((0.20,) * 3, GREY, (0.95,) * 3)     # root, mid (= GREY), tip: keeps root-to-tip contrast when Unity tints mid by rarity
GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Juego", "Assets", "Resources", "Armaduras"))
PLAIN = {LEATHER: "guerrero_cuero", TRIM: "guerrero_cuero_ribete", STEEL: "guerrero_hierro", LEATHER2: "guerrero_cuero2",
         MAIL: "guerrero_malla", FURBASE: "guerrero_piel_base", FUR: "guerrero_pelo", DARK: "guerrero_acero_oscuro",
         WOOL: "guerrero_lana", EDGE: "guerrero_hierro_borde"}
SHARED = {LEATHER: "placas_cuero", TRIM: "placas_cuero", LEATHER2: "placas_cuero",
          MAIL: "placas_malla", DARK: "placas_acero", WOOL: "placas_tela"}


def export_maps():
    """Exports grey maps (for Unity tinting) of materials unique to oso (iron, fur) and reuses Poly Haven / mail maps already
    in Juego/Assets/Resources/Armaduras/texturas; prints MAPA lines with tiling and normal strength."""
    import shutil
    tex = os.path.join(GAME, "texturas")
    os.makedirs(pp.MAPS, exist_ok=True)
    os.makedirs(tex, exist_ok=True)
    M = mats()
    has = lambda name: all(os.path.exists(os.path.join(tex, "%s_%s.png" % (name, q))) for q in ("base", "ms", "nor"))  # noqa: E731

    def put(src_maps, dst_name):
        for q, p in src_maps.items():
            shutil.copyfile(bpy.path.abspath(p), os.path.join(tex, "%s_%s.png" % (dst_name, q)))
    used_map = {}
    L = dict(adornos.LEATHER, **dict(cl.GRAIN, grain=5.5, nor=1.9, rough=(0.58, 0.95), col=GREY))
    if has(SHARED[LEATHER]):
        used_map[LEATHER] = used_map[TRIM] = used_map[LEATHER2] = SHARED[LEATHER]
    else:
        put(pp.unity_maps(PLAIN[LEATHER] + "_gris", L), PLAIN[LEATHER])
        used_map[LEATHER] = used_map[TRIM] = used_map[LEATHER2] = PLAIN[LEATHER]
    put(iron_maps(PLAIN[STEEL], GREY, (0.36, 0.70), 8), PLAIN[STEEL])
    used_map[STEEL] = used_map[EDGE] = PLAIN[STEEL]
    if has(SHARED[MAIL]):
        used_map[MAIL] = SHARED[MAIL]
    else:
        put(mail_maps("oso_malla"), PLAIN[MAIL])
        used_map[MAIL] = PLAIN[MAIL]
    put(hide_maps(PLAIN[FURBASE], GREY_FUR), PLAIN[FURBASE])
    used_map[FURBASE] = PLAIN[FURBASE]
    put(fur_maps(PLAIN[FUR], GREY_FUR), PLAIN[FUR])
    used_map[FUR] = PLAIN[FUR]
    if has(SHARED[DARK]):
        used_map[DARK] = SHARED[DARK]
    else:
        put(pp.unity_maps(PLAIN[DARK] + "_gris", dict(pp.SOFT["acero"], col=GREY, grain=4.0, mix=0.40, nor=1.2, rough=(0.45, 0.80))), PLAIN[DARK])
        used_map[DARK] = PLAIN[DARK]
    if has(SHARED[WOOL]):
        used_map[WOOL] = SHARED[WOOL]
    else:
        put(pp.unity_maps(PLAIN[WOOL] + "_gris", dict(at.DECOR_BORDE, col=GREY, emit=0.0, src="poly_wool_herringbone", rep=3.0, nor=2.0, mix=0.8, grain=4.0, rough=(0.7, 1.0))), PLAIN[WOOL])
        used_map[WOOL] = PLAIN[WOOL]
    for i, m in enumerate(M):
        tag = "shared:%s" % used_map[i] if used_map[i] != PLAIN[i] else "own:%s" % used_map[i]
        print("MAPA %s (%s): rep %s normal %s" % (
            PLAIN[i], tag,
            [round(n.inputs["Scale"].default_value[0], 2) for n in m.node_tree.nodes if n.type == "MAPPING"],
            [round(n.inputs["Strength"].default_value, 2) for n in m.node_tree.nodes if n.type == "NORMAL_MAP"]))


def export():
    """guerrero_<pecho|hombrera|brazales|piernas|botas>_oso_f.fbx in salida/Armaduras and Juego/Assets/Resources/Armaduras;
    hanging cloth separated by `libre` as guerrero_<slot>_tela_oso_f when present; verified with ap.verify and triangle/key counts."""
    import shutil
    import gotica_casco as gc
    kit = KIT_JUEGO if os.path.exists(KIT_JUEGO) else KIT
    if kit != KIT_JUEGO:
        print("AVISO: %s no existe, exportando desde %s" % (KIT_JUEGO, KIT))
    os.makedirs(GAME, exist_ok=True)
    for s in SLOTS:
        bpy.ops.wm.open_mainfile(filepath=kit)
        ob, name = bpy.data.objects["guerrero_%s_f_oso" % NAMES[s]], "guerrero_%s_oso_f" % NAMES[s]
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
        out = [ob]
        if at.FREE_ATTR in me.color_attributes:
            lib = np.array([d.color[0] for d in me.color_attributes[at.FREE_ATTR].data])
            sel = [any(lib[v] > 0 for v in q.vertices) for q in me.polygons]
            if any(sel):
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
                me.polygons.foreach_set("select", sel)
                bpy.ops.object.mode_set(mode="EDIT")
                bpy.ops.mesh.separate(type="SELECTED")
                bpy.ops.object.mode_set(mode="OBJECT")
                new = next(o for o in bpy.context.selected_objects if o != ob)
                new.name = new.data.name = name.replace("_oso", "_tela_oso")
                out.append(new)
        want = {}
        for o in out:       # no slot without faces (Unity makes a material of each)
            used = {q.material_index for q in o.data.polygons}
            for i in reversed(range(len(o.data.materials))):
                if i not in used:
                    o.data.materials.pop(index=i)
            o.data.calc_loop_triangles()
            nkeys = len(o.data.shape_keys.key_blocks) - 1 if o.data.shape_keys else 0
            want[o.name] = (len(o.data.loop_triangles), nkeys)
            print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (
                o.name, len(o.data.loop_triangles), len(o.data.vertices), nkeys, [m.name for m in o.data.materials]))
        fbx = os.path.join(ap.OUT, name + ".fbx")
        gc.export(rig, out, fbx)
        ap.verify(fbx, list(want))
        for n, (tris, nkeys) in want.items():
            o2 = bpy.data.objects[n]
            o2.data.calc_loop_triangles()
            got_tris = len(o2.data.loop_triangles)
            got_keys = len(o2.data.shape_keys.key_blocks) - 1 if o2.data.shape_keys else 0
            assert got_tris == tris, (n, got_tris, tris)
            assert got_keys == nkeys, (n, got_keys, nkeys)
        shutil.copyfile(fbx, os.path.join(GAME, name + ".fbx"))


def main(args):
    global VAR, ALL_KEYS
    VAR = variant(next((int(a[5:]) for a in args if a.startswith("seed=")), 0))
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 1600)
    juego = "juego" in args
    kit = KIT_JUEGO if juego else KIT
    cl.RARITY = RARITY
    if "export" in args:
        if "nofbx" not in args:
            export()
        if "nomapas" not in args:
            pg.open_sex("f")
            export_maps()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=kit)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["guerrero_%s_f_oso" % NAMES[s]] for s in SLOTS if "guerrero_%s_f_oso" % NAMES[s] in bpy.data.objects]
        if "solomedir" in args:
            skin = bf.Skin(body)
            gaps(body, rig, skin, obs)
            measure(body, rig, skin, obs, cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, which, px)
        return
    body, rig = pg.open_sex("f")
    cj.game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    all_keys = ALL_KEYS = juego and "nokeys" not in args
    try:
        keys = False if "nokeys" in args else [k.name for k in body.data.shape_keys.key_blocks[1:] if not k.name.startswith(cj.NO_KEYS)] if juego else [k.name for k in body.data.shape_keys.key_blocks if k.name.startswith("Bust") or k.name in KEYS]
        only = [a for a in args if a in SLOTS] or SLOTS
        built = {}
        if "chest" in only or "shoulder" in only:
            built["chest"] = chest(C, body, rig, skin, keys)
        if "shoulder" in only:
            built["shoulder"] = shoulder(C, body, rig, skin, built["chest"], keys)
        for s, fn in (("arms", arms), ("legs", legs), ("feet", feet)):
            if s in only:
                built[s] = fn(C, body, rig, skin, keys)
    finally:
        ALL_KEYS = False
    if "denso" not in args:
        lighten(built, rig)
    elif all_keys:
        for ob in built.values():
            drop_loose(ob)
    if all_keys:
        for s, ob in built.items():
            if ob.data.shape_keys:
                settle_keys(ob, "Thighs_Thin" if s == "chest" else "Jaw_Wide")
    if "legs" in built:
        sit_keys(built["legs"], body, rig, skin)
    obs = [built[s] for s in SLOTS if s in built]
    for o in obs:
        o.data.calc_loop_triangles()
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    sys.stdout.flush()
    if keys and len(only) == len(SLOTS) and not VAR_TEST(args):       # (a test without keys saved over the kit: the body's bust came out through it)
        bpy.ops.wm.save_as_mainfile(filepath=kit)
    if keys and "nomedir" not in args:
        gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px)


def VAR_TEST(args):
    return any(a.startswith("seed=") for a in args)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
