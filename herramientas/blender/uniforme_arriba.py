"""School uniform top (vest, shirt, bow or tie), rebuilt from the body's own skin (author 2026-12-27: «esta arreglado,
pero se ve fea la ropa»). Replaces uniforme_f.py's patched VRoid vest: same item, names, keys and colours.

    blender --background --factory-startup --python uniforme_arriba.py -- [hombre] [dentro] [rapido]

One even shell over torso and upper arms (voxel remesh of the skin) carries everything: the shirt is a piece of it and
the vest is another piece a constant gap further out, with the same weights and the same key displacements, so the layers
cannot cross in any pose or mix of creator bars. Every open edge is a smooth level set covered by a thick knit band.
rapido: only the bust keys and a few creator ones. Out: salida/Armaduras/uniforme_arriba[_dentro]_{f,m}.blend.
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

import armadura_pesada as ap  # noqa: E402
import armadura_tela as at  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import femenina_venda as fvd  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402
import uniforme_camisa as uc  # noqa: E402

MALE, TUCK, FAST = ("hombre" in sys.argv), ("dentro" in sys.argv), ("rapido" in sys.argv)
SX = "m" if MALE else "f"
NAME = "uniforme_arriba_" + ("dentro_" if TUCK else "") + SX
BOTTOM = "uniforme_pantalon_m" if MALE else "uniforme_falda_f"
ZK = tb.NECK_M / tb.NECK_F if MALE else 1.0      # heights below are hers; his by the neck ratio
XK = 1.18 if MALE else 1.0                       # and widths by the shoulder joints'
AX = np.array(pp.AXIS)
VOXEL = 0.0074 * XK      # m: the shell's quads
EASE = 0.0035       # m: shirt over the skin
GAP = 0.0030        # m: vest over the shirt
LOOSE = 0.004       # m more over the hull under the arms
CENIDO = 0.55 if not MALE else 0.18     # m/m the vest may take in under the bust
FALL = (1.29 * ZK, 1.35 * ZK) if not MALE else (1.36, 1.44)   # over this the shell follows the skin, under it the hull's fall
ARMHOLE = dict(y=0.034, z=1.332 * ZK, ry=0.056 * XK, rz=0.074 * XK, x=0.114 if not MALE else 0.146, soft=0.022)
NECK = (dict(z=1.373, y=-0.004, slope=0.44, side=0.013, x=0.050) if not MALE else
        dict(z=1.462, y=-0.010, slope=0.42, side=0.024, x=0.057))      # shirt's neck edge: z = z + slope (y - y0) + side (x/x0)^2
VEE = (dict(tip=1.297, top=1.400, half=0.074, back=0.022) if not MALE else dict(tip=1.375, top=1.505, half=0.078, back=0.020))
SLEEVE = dict(hem=0.52, ease=(0.0, 0.0125), cuff=0.024)
HEM = dict(z=0.950 if not MALE else 1.017, over=0.0045)
CROP = (0.875 * ZK, 1.445 * ZK, 0.33 * XK)      # m: heights and half width of the shell
BUST_LOW = None     # where the bust's fall ends, when it is not the hem (a belt)
UNDERLAP = 0.017
PIT = np.array([0.120, 0.030, 1.305]) if not MALE else np.array([0.150, 0.034, 1.385])     # her and his armpit
SHIRT, KNIT, RIB, RED = (0.93, 0.94, 0.95), (0.115, 0.13, 0.245), (0.10, 0.115, 0.22), (0.62, 0.07, 0.09)
ss = tb.smoothstep


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def ang(P):
    return np.arctan2(P[:, 0] - AX[0], -(P[:, 1] - AX[1]))


# ------------------------------------------------------------------ the shell

def trunk(skin):
    """Even quads over the skin of torso and upper arms: voxel remesh of the body, cropped."""
    P, T = skin.P, skin.T
    me = bpy.data.meshes.new("tronco")
    me.from_pydata(P.tolist(), [], T.tolist())
    ob = bpy.data.objects.new("tronco", me)
    bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=2e-4)
    # eyes, brows, mouth: other islands
    seen, isl = set(), []
    for v0 in bm.verts:
        if v0 in seen:
            continue
        st, c = [v0], []
        seen.add(v0)
        while st:
            v = st.pop()
            c.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in seen:
                    seen.add(w)
                    st.append(w)
        isl.append(c)
    big = max(isl, key=len)
    bmesh.ops.delete(bm, geom=[v for c in isl if c is not big for v in c], context="VERTS")
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    m = ob.modifiers.new("r", "REMESH")
    m.mode, m.voxel_size, m.use_smooth_shade = "VOXEL", VOXEL, True
    dg = bpy.context.evaluated_depsgraph_get()
    r = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    V = np.array([v.co for v in r.vertices])
    F = np.array([p.vertices[:] for p in r.polygons])
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(r)
    # no caps
    C = V[F].mean(1)
    ok = (C[:, 2] > CROP[0]) & (C[:, 2] < CROP[1]) & (np.abs(C[:, 0]) < CROP[2])
    return compact(V, F[ok])


def compact(V, F):
    used = np.unique(F)
    back = np.full(len(V), -1)
    back[used] = np.arange(len(used))
    return V[used], back[F]


class Graph:
    def __init__(self, n, F):
        E = np.vstack([np.column_stack([F[:, i], F[:, (i + 1) % F.shape[1]]]) for i in range(F.shape[1])])
        E = np.unique(np.sort(E, 1), axis=0)
        E = E[E[:, 0] != E[:, 1]]
        self.n, self.E = n, E
        self.a, self.b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        self.deg = np.maximum(np.bincount(self.a, minlength=n), 1)

    def mean(self, X):
        X = X.reshape(self.n, -1)
        return np.column_stack([np.bincount(self.a, X[self.b, c], self.n) / self.deg for c in range(X.shape[1])])

    def smooth(self, X, rounds, w=None):
        one = X.ndim == 1
        X = X.reshape(self.n, -1).copy()
        for _ in range(rounds):
            Y = 0.5 * X + 0.5 * self.mean(X)
            X = Y if w is None else X + w[:, None] * (Y - X)
        return X[:, 0] if one else X


def tri_of(F):
    return F if F.shape[1] == 3 else np.vstack([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])


class Shell:
    """Base points G, normals N, weights W and, per key, the points G_k = at(key)."""

    def __init__(self, body, rig, skin):
        self.skin, self.body = skin, body
        V, F = trunk(skin)
        g = self.g = Graph(len(V), F)
        V = g.smooth(V, 6)
        self.F, self.T = F, tri_of(F)
        self.tri, self.bary, _ = tb.bary_bind(V, skin.P, skin.T)
        W = (skin.W[self.tri] * self.bary[:, :, None]).sum(1)
        self.W = g.smooth(W, 6)
        limb = [i for i, n in enumerate(skin.names) if any(k in n for k in fvd.LIMB)]
        self.armw = g.smooth(self.W[:, limb].sum(1), 6)
        # the arm: along it and round it
        self.side = np.where(V[:, 0] > 0, 1.0, -1.0)
        A, E = skin.joint("LeftUpperArm"), skin.joint("LeftLowerArm")
        self.L = np.linalg.norm(E - A)
        self.A, self.d = A, unit(E - A)
        M = V * np.column_stack([self.side, np.ones((len(V), 2))])
        self.s = (M - A) @ self.d
        rad = M - A - self.s[:, None] * self.d
        self.rad = unit(rad) * np.column_stack([self.side, np.ones((len(V), 2))])
        self.phi = np.arctan2(rad[:, 2], -rad[:, 1])       # 0 in front, +90 on top
        self.on_arm = ss(-0.01, 0.05, self.s) * ss(0.15, 0.6, self.armw)
        kb = body.data.shape_keys.key_blocks
        self.bE = np.array([e.vertices[:] for e in body.data.edges])
        bw = skin.W[:, limb].sum(1)
        self.keep = (bw < 0.5) & (np.abs(skin.P[:, 0]) < (tb.ARM_X_M if MALE else tb.ARM_X))
        self.ts = np.linspace(-math.pi, math.pi, tb.NT, endpoint=False)
        self.zs = np.arange(0.87 * ZK, FALL[1] + 0.02, 0.004)
        self.free = (1 - ss(*FALL, V[:, 2])) * (1 - ss(0.1, 0.5, self.armw))
        self.free = g.smooth(self.free, 6)
        self.t = ang(V)
        # base: the skin eased out, the fall of the hull under the arms, the sleeve's room
        N = tb.vnormals(V, self.T)
        G = V + N * EASE
        self.R0 = self.fall(skin.P)
        r = np.linalg.norm(G[:, :2] - AX, axis=1)
        want = np.maximum(self.look(self.R0, G[:, 2]), r)
        dirs = np.column_stack([np.sin(self.t), -np.cos(self.t)])
        G[:, :2] += dirs * ((want - r) * self.free)[:, None]
        u = np.clip(self.s / (SLEEVE["hem"] * self.L), 0, 1.3)
        G += self.rad * (np.interp(u, (0, 1.3), (SLEEVE["ease"][0], SLEEVE["ease"][1] * 1.3)) * self.on_arm)[:, None]
        G = g.smooth(G, 5)
        G = self.over_bottom(G)
        self.G = self.clear(G, skin.P, EASE * 0.8 * (1 - self.under) + 0.0002 * self.under)
        self.N = unit(g.smooth(tb.vnormals(self.G, self.T), 2))
        self.cache = {}

    def fall(self, PB):
        """Hull radius per height and angle: under the widest part it takes in no faster than CENIDO; evened out."""
        R = fvd.section_map(PB, self.keep, self.zs, self.ts, self.bE)
        R[~np.isfinite(R)] = 0
        R = R + EASE + LOOSE
        for i in range(len(R) - 2, -1, -1):
            R[i] = np.maximum(R[i], R[i + 1] - CENIDO * 0.004)
        R0 = R.copy()
        for _ in range(30):
            S = np.vstack([R[:1], R, R[-1:]])
            R = 0.5 * R + 0.25 * (S[:-2] + S[2:])
            R = 0.5 * R + 0.25 * (np.roll(R, 1, 1) + np.roll(R, -1, 1))
            R = np.maximum(R, R0 - 0.0015)
        return R

    def look(self, R, z):
        zi = np.clip((z - self.zs[0]) / 0.004, 0, len(self.zs) - 1.001)
        i = zi.astype(int)
        fz = zi - i
        ti = ((self.t - self.ts[0]) / (self.ts[1] - self.ts[0])) % tb.NT
        j = ti.astype(int) % tb.NT
        ft = ti - ti.astype(int)
        k = (j + 1) % tb.NT
        return (R[i, j] * (1 - ft) + R[i, k] * ft) * (1 - fz) + (R[i + 1, j] * (1 - ft) + R[i + 1, k] * ft) * fz

    under = 0.0     # how far each point is inside the bottom's band (worn tucked)

    def over_bottom(self, G):
        """Worn over (or tucked into) the uniform's bottom: its radius under this one and its keys near it (the weights
        stay the skin's: with the skirt's the raised thigh came through)."""
        with bpy.data.libraries.load(os.path.join(ap.OUT, BOTTOM + ".blend")) as (_, dst):
            dst.objects = [BOTTOM]
        o = dst.objects[0]
        me = o.data
        me.calc_loop_triangles()
        T = np.array([t.vertices[:] for t in me.loop_triangles])
        K = {k.name: np.array([v.co for v in k.data]) for k in me.shape_keys.key_blocks}
        B = K[me.shape_keys.key_blocks[0].name]
        top = self.top = B[:, 2].max()
        low = B[:, 2] > HEM["z"] - 0.09
        T = T[low[T].all(1)]
        bvh = BVHTree.FromPolygons(B.tolist(), T.tolist())
        z = G[:, 2]
        near = z < top + 0.03
        out = np.zeros(len(G))
        for i in np.where(near)[0]:
            way = Vector((math.sin(self.t[i]), -math.cos(self.t[i]), 0))
            q = Vector((AX[0], AX[1], min(z[i], top - 0.003)))
            hit = (bvh.ray_cast(q, way, 0.6) if TUCK else bvh.ray_cast(q + way * 0.6, -way, 0.59))[0]
            if hit is not None:
                out[i] = math.hypot(hit.x - AX[0], hit.y - AX[1])
        r = np.linalg.norm(G[:, :2] - AX, axis=1)
        if TUCK:
            w = 1 - ss(top + 0.002, top + 0.024, z)      # all of it inside by the rim: across it the two cut each other in teeth
            skin_r = r - EASE       # between the skin and the band: a millimetre and a half off the skin
            new = np.where(out > 0, np.minimum(skin_r + 0.0012, out - 0.0018), skin_r + 0.0012) * w + r * (1 - w)
            self.under = w
        else:
            w = 1 - ss(top + 0.004, top + 0.030, z)
            need = np.where(near & (out > 0), np.maximum(0, out + HEM["over"] - GAP - r), 0) * w
            for _ in range(10):
                need = np.maximum(need, self.g.mean(need)[:, 0])
            new = r + self.g.smooth(need, 8)
        G = G.copy()
        G[:, :2] = AX + (G[:, :2] - AX) * (new / r)[:, None]
        # hold: 1 where the bottom leads
        self.hold = np.where(near, 1 - ss(top - 0.02, top + 0.03, z), 0.0)
        ix = np.where(self.hold > 0)[0]
        tri, bary, _ = tb.bary_bind(G[ix], B, T)
        self.held = {n: (ix, ((k - B)[tri] * bary[:, :, None]).sum(1)) for n, k in K.items()}
        bpy.data.objects.remove(o)
        return G

    def clear(self, G, PB, gap, rounds=3):
        for _ in range(rounds):
            tri, bary, d = tb.bary_bind(G, PB, self.skin.T)
            need = np.where(d > -0.03, np.maximum(0, gap - d), 0)
            if need.max() < 1e-4:
                break
            N = unit((tb.vnormals(PB, self.skin.T)[tri] * bary[:, :, None]).sum(1))
            for _ in range(2):
                need = np.maximum(need, self.g.mean(need)[:, 0])
            G = G + N * need[:, None]
        return G

    def at(self, key):
        """(points, normals) on a key. Bust keys: the fall of that bust; the others: the skin's displacement, evened out,
        with the base normals (several bars at once add up to exactly this)."""
        if key in self.cache:
            return self.cache[key]
        sk = self.skin
        PB = sk.at(key)
        D = PB - sk.P
        if np.abs(D[np.unique(self.tri)]).max() < 1e-5:
            out = (self.G, self.N)
        else:
            d = (D[self.tri] * self.bary[:, :, None]).sum(1)
            if key.startswith("Bust"):
                d = self.g.smooth(d, 10)
                R = self.fall(PB)
                dr = self.look(R, self.G[:, 2]) - self.look(self.R0, self.G[:, 2])
                low = self.top - 0.055 if TUCK else BUST_LOW or HEM["z"]
                dr = dr * ss(low + (0.06 if TUCK else 0.03), low + 0.13, self.G[:, 2])     # the rib keeps to the hip, the tucked cloth to the band
                rad = np.column_stack([np.sin(self.t), -np.cos(self.t), np.zeros(len(self.t))]) * dr[:, None]
                d = d * (1 - self.free[:, None]) + rad * self.free[:, None]
                d = self.g.smooth(d, 6)
                G = self.clear(self.G + d, PB, EASE * 0.8 * (1 - self.under) + 0.0002 * self.under)
                out = (G, unit(self.g.smooth(tb.vnormals(G, self.T), 2)))
            else:
                d = self.g.smooth(d, 40 if key.startswith("Pezon") else 8)
                if key in self.held and not key.startswith("Bust"):
                    ix, hd = self.held[key]
                    h = self.hold[ix][:, None]
                    d[ix] = (1 - h) * d[ix] + h * hd
                    d = self.g.smooth(d, 3)
                out = (self.clear(self.G + d, PB, EASE * 0.7 * (1 - self.under) + 0.0002 * self.under), self.N)
        if not key.startswith("Pezon"):
            self.cache[key] = out
        return out


# ------------------------------------------------------------------ pieces of it

class Cut:
    """The part of a triangle mesh where phi > 0, cut on the level set: rows (i, j, t) of mixes."""

    def __init__(self, T, phi, snap=0.12, whole=False):
        phi = np.where(np.abs(phi) < 1e-9, 1e-9, phi)
        rows, ix, out = [], {}, []

        def vert(i, j=None):
            k = (i, i) if j is None else (min(i, j), max(i, j))
            if j is not None:
                t = phi[k[0]] / (phi[k[0]] - phi[k[1]])
                if t < snap or t > 1 - snap:
                    t = np.clip(t, snap, 1 - snap)      # no slivers: a hair off the line, evened out later
            else:
                t = 0.0
            if k not in ix:
                ix[k] = len(rows)
                rows.append((k[0], k[1], t))
            return ix[k]
        for a, b, c in T.tolist():
            s = [phi[a] > 0, phi[b] > 0, phi[c] > 0]
            if all(s):
                out.append((vert(a), vert(b), vert(c)))
            elif any(s):
                v = [a, b, c]
                poly = []
                for q in range(3):
                    if s[q]:
                        poly.append(vert(v[q]))
                    if s[q] != s[(q + 1) % 3]:
                        poly.append(vert(v[q], v[(q + 1) % 3]))
                for q in range(1, len(poly) - 1):
                    out.append((poly[0], poly[q], poly[q + 1]))
        r = np.array(rows)
        self.i, self.j, self.t = r[:, 0].astype(int), r[:, 1].astype(int), r[:, 2][:, None]
        T = np.array(out)
        T = T[largest(T)] if whole else T
        used = np.unique(T)
        self.i, self.j, self.t = self.i[used], self.j[used], self.t[used]
        self.T = np.searchsorted(used, T)

    def __call__(self, X):
        one = X.ndim == 1
        X = X.reshape(len(X), -1)
        Y = X[self.i] * (1 - self.t) + X[self.j] * self.t
        return Y[:, 0] if one else Y


def edge_loops(T):
    """Ordered boundary loops, the cloth on their left."""
    E = np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]])
    have = {tuple(e) for e in E.tolist()}
    nxt = {a: b for a, b in have if (b, a) not in have}
    out = []
    while nxt:
        a, b = nxt.popitem()
        lp = [a]
        while b != a and b in nxt:
            lp.append(b)
            b = nxt.pop(b)
        out.append(np.array(lp))
    return sorted(out, key=len, reverse=True)


class Layer:
    """A mesh with points and normals per key and weights: V(key) -> (P, N)."""

    def __init__(self, T, at_, W):
        self.T, self.at, self.W = T, at_, W
        self.P, self.N = at_("Basis")
        self.bvh = BVHTree.FromPolygons(self.P.tolist(), T.tolist())

    def bind(self, Q):
        tri, bary, _ = tb.bary_bind(Q, self.P, self.T)
        return tri, bary[:, :, None]

    def ride(self, Q, h):
        """Layer-bound points: Q's nearest place on this one, h out of it, on every key."""
        tri, b = self.bind(Q)
        h = np.broadcast_to(np.asarray(h, float), (len(Q),))[:, None]

        def at_(key):
            P, N = self.at(key)
            n = unit((N[tri] * b).sum(1))
            return (P[tri] * b).sum(1) + n * h, n
        return at_, (self.W[tri] * b).sum(1)


def follow(layer, Q, reach=1):
    """Free points Q moved with the place of the layer nearest to each (not turned)."""
    tri, b = layer.bind(Q)
    P0 = (layer.P[tri] * b).sum(1)
    return (lambda key: Q + (layer.at(key)[0][tri] * b).sum(1) - P0), (layer.W[tri] * b).sum(1)


def grid_faces(nr, nc, closed):
    return np.array(uc._grid(nr, nc, closed))


def resample(P, n, rounds=6):
    """Closed polyline P at n even steps, evened out along itself. Returns points and the length."""
    Q = P.copy()
    for _ in range(rounds):
        Q = 0.5 * Q + 0.25 * (np.roll(Q, 1, 0) + np.roll(Q, -1, 0))
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.roll(Q, -1, 0) - Q, axis=1))])
    u = np.linspace(0, L[-1], n, endpoint=False)
    C = np.vstack([Q, Q[:1]])
    return np.column_stack([np.interp(u, L, C[:, c]) for c in range(3)]), L[-1]


def band(layer, loop, width, thick=0.0018, turn=0.007, step=0.006, rounds=6, puff=0.0, corner=None):
    """A thick strip sewn over an open edge: from `width` inside it, over the edge, turned in behind. Returns
    (at, W, F, uv)."""
    P = layer.P[loop]
    n = max(24, round(np.linalg.norm(np.roll(P, -1, 0) - P, axis=1).sum() / step))
    E, L = resample(P, n, rounds)
    t = unit(np.roll(E, -1, 0) - np.roll(E, 1, 0))
    tri, b = layer.bind(E)
    N = unit((layer.N[tri] * b).sum(1))
    inn = unit(np.cross(N, t))          # the cloth lies to the left of its edge
    k = max(4, round(width / 0.006))
    ds = np.linspace(width, 0.0, k)
    rows, hs = [], []
    X = E.copy()
    walk = [E]
    for i in range(1, k):      # inward along the surface
        X = X + inn * (width / (k - 1))
        for q in range(n):
            loc, nor, _, _ = layer.bvh.find_nearest(Vector(X[q]))
            X[q] = loc
        for _ in range(3):
            X = 0.5 * X + 0.25 * (np.roll(X, 1, 0) + np.roll(X, -1, 0))
        walk.append(X.copy())
    walk = walk[::-1]
    for i, w in enumerate(walk):
        v = ds[i] / width
        h = thick * min(1.0, (1 - v) * (k - 1) / 1.0 + 0.0) + puff * math.sin(math.pi * v)
        if i == 0:
            h = -0.0012
        rows.append(w)
        hs.append(np.full(n, h))
    rows += [E - inn * thick * 0.7, E - inn * thick * 0.5, walk[-2], walk[max(0, k - 1 - max(1, round(turn / (width / (k - 1)))))]]
    off = [thick * 0.45, -thick * 0.7]
    hs += [np.full(n, off[0]), np.full(n, off[1]), np.full(n, -thick * 1.2), np.full(n, -thick * 1.2)]
    Q, h = np.vstack(rows), np.concatenate(hs)
    at0, W = layer.ride(Q, h)
    # what lies past the edge keeps its place off it
    tri2, b2 = layer.bind(Q)
    P0 = (layer.P[tri2] * b2).sum(1)
    extra = Q - P0
    at_ = lambda key: (at0(key)[0] + extra)  # noqa: E731
    F = grid_faces(len(rows), n, True)
    cols = np.tile(np.linspace(0, L, n, endpoint=False), len(rows))
    vv = np.repeat(np.concatenate([[0], np.cumsum([np.linalg.norm(rows[i + 1] - rows[i], axis=1).mean() for i in range(len(rows) - 1)])]), n)
    return at_, W, F, (np.column_stack([cols, vv]), L, n)


# ------------------------------------------------------------------ assembly

class Garment:
    """Collects parts (points per key, weights, faces, material, UVs per face corner) and writes the object."""

    def __init__(self, skin):
        self.skin, self.parts = skin, []

    def add(self, at_, W, F, mat, uv, out=None):
        """uv: per face corner, same shape as F + (2,). out: a layer whose normals the faces must agree with."""
        P = at_("Basis")
        F = np.asarray(F)
        if out is not None:
            t = F[:, :3]
            n = np.cross(P[t[:, 1]] - P[t[:, 0]], P[t[:, 2]] - P[t[:, 0]])
            if (n * out).sum() < 0:
                F, uv = F[:, ::-1], uv[:, ::-1]
        self.parts.append((at_, W, F, mat, uv))

    def strip(self, res, mat, layer_n=None):
        at_, W, F, (uv, L, n) = res
        U = uv[F]
        wrap = (U[..., 0].max(1) - U[..., 0].min(1)) > L / 2
        U[wrap] = np.where((U[wrap][..., 0] < L / 2)[..., None], U[wrap] + [L, 0], U[wrap])
        # faces out of the cloth: the first rows lie on it
        P = at_("Basis")
        t = F[:n, :3]
        fn = unit(np.cross(P[t[:, 1]] - P[t[:, 0]], P[t[:, 2]] - P[t[:, 0]]))
        if (fn * layer_n(P[F[:n]].mean(1))).sum() < 0:
            F, U = F[:, ::-1], U[:, ::-1]
        self.parts.append((at_, W, F, mat, U))

    def build(self, name, rig, names, mats):
        me = bpy.data.meshes.new(name)
        off, faces, uvs, mi, W = 0, [], [], [], []
        for at_, w, F, mat, uv in self.parts:
            faces += (F + off).tolist()
            uvs += [c for f in np.asarray(uv).tolist() for c in f]
            mi += [mat] * len(F)
            W.append(w)
            off += len(w)
        pts = lambda key: np.vstack([p[0](key) for p in self.parts])  # noqa: E731
        me.from_pydata(pts("Basis").tolist(), [], faces)
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        lay = me.uv_layers.new(name="UVMap")
        lay.data.foreach_set("uv", np.array(uvs).ravel())
        for m in mats:
            me.materials.append(m)
        me.polygons.foreach_set("material_index", mi)
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        W = np.vstack(W)
        W[W < 1e-3] = 0
        np.put_along_axis(W, np.argsort(W, 1)[:, :-tb.MAX_BONES], 0.0, 1)
        W /= np.maximum(W.sum(1), 1e-9)[:, None]
        for g, n in enumerate(self.skin.names):
            ix = np.where(W[:, g] > 1e-3)[0]
            if len(ix):
                vg = ob.vertex_groups.new(name=n)
                for i in ix:
                    vg.add([int(i)], float(W[i, g]), "REPLACE")
        ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
        ca.data.foreach_set("color", np.tile([0.0, 0.0, 0.0, 1.0], len(me.vertices)))
        ob.shape_key_add(name="Basis", from_mix=False)
        for n in names:
            k = ob.shape_key_add(name=n, from_mix=False)
            k.data.foreach_set("co", pts(n).ravel())
            k.value = 0.0
        ob.parent = rig
        ob.modifiers.new("Armature", "ARMATURE").object = rig
        ob["rareza"], ob["pezon"] = "Comun", 0.3
        me.update()
        me.calc_loop_triangles()
        print("%s: %d vertices, %d triangulos, %d claves" % (name, len(me.vertices), len(me.loop_triangles), len(names)))
        return ob


def flat_uv(P, T, seam):
    """UVs in metres, unwrapped by panels (front and back, cut where `seam` changes), each turned so the knit's columns run
    up the body."""
    me = bpy.data.meshes.new("uv")
    me.from_pydata(P.tolist(), [], T.tolist())
    ob = bpy.data.objects.new("uv", me)
    bpy.context.scene.collection.objects.link(ob)
    lab = seam[T].mean(1) > 0
    ed = {}
    for f, t in enumerate(T.tolist()):
        for a, b in zip(t, t[1:] + t[:1]):
            ed.setdefault((min(a, b), max(a, b)), []).append(f)
    me.uv_layers.new(name="UVMap")
    for e in me.edges:
        fs = ed[tuple(sorted(e.vertices[:]))]
        e.use_seam = bool(len(fs) == 2 and lab[fs[0]] != lab[fs[1]])
    for o in bpy.context.selected_objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=0.0)
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = np.array([d.uv for d in ob.data.uv_layers.active.data]).reshape(-1, 3, 2)
    bpy.data.objects.remove(ob)
    # islands
    par = np.arange(len(T))

    def root(x):
        while par[x] != x:
            par[x] = par[par[x]]
            x = par[x]
        return x
    for fs in ed.values():
        if len(fs) == 2 and lab[fs[0]] == lab[fs[1]]:
            par[root(fs[0])] = root(fs[1])
    lb = np.array([root(i) for i in range(len(T))])
    for k in np.unique(lb):
        m = np.where(lb == k)[0]
        q, p = uv[m], P[T[m]]
        a3 = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1).sum()
        d1, d2 = q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]
        det = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]
        q = q * math.sqrt(a3 / max(np.abs(det).sum(), 1e-12))
        d1, d2 = q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]
        det = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]
        if det.sum() < 0:
            q[..., 0] *= -1
            d1, d2, det = d1 * [-1, 1], d2 * [-1, 1], -det
        z1, z2 = p[:, 1, 2] - p[:, 0, 2], p[:, 2, 2] - p[:, 0, 2]
        g = np.array([(z1 * d2[:, 1] - z2 * d1[:, 1]).sum(), (z2 * d1[:, 0] - z1 * d2[:, 0]).sum()])     # sum of area x grad z
        g /= np.linalg.norm(g)
        uv[m] = np.stack([q @ np.array([g[1], -g[0]]), q @ g], -1)
    return uv


# ------------------------------------------------------------------ cloth maps

def knit_maps(name, colour, cols, rows, rib=False, size=2048):
    """Stocking stitch (or a 2x2 rib) drawn stitch by stitch, 2K, with the Poly Haven wool's fuzz on it."""
    os.makedirs(pp.MAPS, exist_ok=True)
    out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (name, k)) for k in ("base", "ms", "nor")}
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    u = (x * cols) % 1.0 * 2 - 1        # across a stitch
    leg = np.abs(u)
    v = (y * rows + 0.75 * leg) % 1.0       # the two legs of the V lean
    h = np.sqrt(np.clip(np.sin(np.pi * v), 0, 1)) * np.sqrt(np.clip(np.sin(np.pi * np.clip(leg * 0.94 + 0.03, 0, 1)), 0, 1))
    if rib:         # two columns up, two down
        w = 0.5 + 0.5 * np.clip(np.sin(2 * np.pi * x * cols / 4 + np.pi / 4) * 2.2, -1, 1)
        h = h * (0.35 + 0.65 * w) + 1.5 * w
    fuzz = pp._pixels("caban_albedo_2k.jpg", True)[0][..., :3].mean(2)
    fuzz = pp._highpass(fuzz, 0.02)
    fuzz = (fuzz - fuzz.mean()) / (fuzz.std() + 1e-6)
    fuzz = fuzz[np.arange(size) * fuzz.shape[0] // size][:, np.arange(size) * fuzz.shape[1] // size]
    hf = h + 0.05 * fuzz
    px = cols * 2 / size
    k = 0.42 / px / 3.2
    gx = (np.roll(hf, -1, 1) - np.roll(hf, 1, 1)) * 0.5 * k
    gy = (np.roll(hf, -1, 0) - np.roll(hf, 1, 0)) * 0.5 * k
    nz = 1 / np.sqrt(1 + gx ** 2 + gy ** 2)
    nor = np.dstack([-gx * nz * 0.5 + 0.5, -gy * nz * 0.5 + 0.5, nz * 0.5 + 0.5, np.ones_like(h)])
    tone = (0.50 + 0.72 * h / h.max()) * (1 + 0.07 * fuzz)
    base = np.clip(np.array(colour)[None, None] * tone[..., None], 0, 1)
    pp._save(np.dstack([base, np.ones_like(h)]), (size, size), out["base"], True)
    pp._save(np.dstack([np.zeros_like(h)] * 3 + [np.clip(0.12 + 0.12 * h / h.max() + 0.02 * fuzz, 0, 1)]), (size, size), out["ms"], False)
    pp._save(nor, (size, size), out["nor"], False)
    return out


KNIT_REP = 6.0      # tiles per metre: MaterialSpec uniforme_chaleco and uniforme_chaleco_rib in ArmourImport.cs


def materials():
    base = dict(at.DECOR_BORDE, emit=0.0)
    return [pp.pbr_mat("uniforme_chaleco", dict(base, col=KNIT, rep=KNIT_REP, nor=1.0, maps=knit_maps("uniforme_chaleco", KNIT, 30, 38)), sheen=0.2),
            pp.pbr_mat("uniforme_camisa", dict(base, col=SHIRT, src="rough_linen", rep=5.0, nor=1.0, mix=0.35, grain=1.6,
                                               rough=(0.62, 0.88)), sheen=0.1),
            pp.pbr_mat("uniforme_chaleco_rib", dict(base, col=RIB, rep=KNIT_REP, nor=1.0, maps=knit_maps("uniforme_chaleco_rib", RIB, 48, 38, rib=True)), sheen=0.2),
            pp.pbr_mat("uniforme_mono", dict(base, col=RED, src="rough_linen", rep=6.0, nor=1.3, mix=0.5, grain=2.2, rough=(0.45, 0.78)), sheen=0.25)]


# ------------------------------------------------------------------ folds

def folds(sh):
    """Height of the vest's and the sleeves' folds over the shell (m): crests drawn as lines on the body, sharp on one side."""
    rng = np.random.default_rng(5)
    lay = Layer(sh.T, lambda k: (sh.G, sh.N), sh.W)
    vest, arm = np.zeros(len(sh.G)), np.zeros(len(sh.G))

    def crest(P, H, width, amp):
        """One fold along polyline P: wide in the middle, dying at both ends, steeper under it."""
        n = len(P)
        seg = np.linspace(0, 1, n)
        tree = P
        D = np.linalg.norm(sh.G[:, None] - tree[None], axis=2)
        j = D.argmin(1)
        d = D[np.arange(len(D)), j]
        s = seg[j]
        w = width * (0.55 + 0.45 * np.sin(np.pi * np.clip(s, 0, 1)))
        a = amp * np.sin(np.pi * np.clip(0.08 + 0.84 * s, 0, 1)) ** 0.8
        below = sh.G[:, 2] < P[j][:, 2]
        w = np.where(below, w * 0.62, w * 1.25)
        np.maximum(H, a * np.exp(-(d / w) ** 2), out=H)

    def torso(pts, width, amp):
        th = np.interp(np.linspace(0, 1, 40), np.linspace(0, 1, len(pts)), [p[0] for p in pts])
        z = np.interp(np.linspace(0, 1, 40), np.linspace(0, 1, len(pts)), [p[1] * ZK for p in pts])
        P = []
        for a, h in zip(np.radians(th), z):
            way = Vector((math.sin(a), -math.cos(a), 0))
            hit = lay.bvh.ray_cast(Vector((AX[0], AX[1] - 0.02, h)), way, 0.4)[0]
            if hit is not None:
                P.append(hit)
        crest(np.array(P), vest, width, amp)

    lines = [([(66, 1.288), (50, 1.283), (36, 1.268)], 0.010, 0.0036), ([(74, 1.266), (58, 1.243), (44, 1.222)], 0.011, 0.0040),
             ([(82, 1.250), (72, 1.215), (62, 1.180)], 0.010, 0.0032),
             ([(20, 1.165), (17, 1.125), (12, 1.085)], 0.010, 0.0030), ([(44, 1.168), (46, 1.120), (52, 1.075)], 0.011, 0.0038),
             ([(66, 1.150), (76, 1.110), (92, 1.080)], 0.011, 0.0036),
             ([(70, 1.118), (100, 1.105), (132, 1.112)], 0.008, 0.0040), ([(84, 1.096), (116, 1.088), (150, 1.096)], 0.008, 0.0036),
             ([(120, 1.128), (150, 1.122), (174, 1.128)], 0.008, 0.0032),
             ([(118, 1.296), (134, 1.272), (150, 1.258)], 0.010, 0.0036), ([(112, 1.270), (126, 1.235), (138, 1.200)], 0.011, 0.0036)]
    for sg in (1, -1):
        for pts, w, a in lines:
            j = rng.normal(0, 1, 2) * (2.5, 0.005)
            torso([(sg * (t + j[0]), z + j[1]) for t, z in pts], w * 1.2, a * rng.uniform(2.3, 2.9))
    # knit blousing over the hem's rib
    top = HEM["z"] + 0.045 if not TUCK else sh.top + 0.012
    n1 = np.array([0.55 + 0.45 * math.sin(3 * t + 1.1) * math.sin(5 * t + 0.4) for t in sh.t])
    z = sh.G[:, 2]
    blouse = np.exp(-((z - top - 0.014) / np.where(z < top + 0.014, 0.010, 0.026)) ** 2) * (0.0035 + 0.0035 * n1)
    vest = sh.g.smooth(np.maximum(vest, blouse) * (1 - ss(0.0, 0.03, sh.s) * ss(0.1, 0.4, sh.armw)), 1)

    hem = SLEEVE["hem"] * sh.L
    for sg in (1, -1):
        for a, b, c, w, amp in (((0.16, 60), (0.40, 20), (0.70, -5), 0.009, 0.0040), ((0.10, 10), (0.32, -30), (0.62, -50), 0.010, 0.0042),
                                ((0.14, 120), (0.38, 165), (0.72, 190), 0.009, 0.0040), ((0.30, 95), (0.55, 60), (0.80, 40), 0.008, 0.0028),
                                ((0.12, 200), (0.36, 235), (0.60, 255), 0.010, 0.0042), ((0.45, 150), (0.66, 120), (0.85, 100), 0.008, 0.0026)):
            u = np.linspace(0, 1, 30)
            j = rng.normal(0, 6)
            s = np.interp(u, (0, .5, 1), (a[0], b[0], c[0])) * hem
            p = np.radians(np.interp(u, (0, .5, 1), (a[1], b[1], c[1])) + j)
            P = []
            for si, pi in zip(s, p):
                q = sh.A + sh.d * si
                way = np.array([0, -math.cos(pi), math.sin(pi)])
                hit = lay.bvh.ray_cast(Vector(q * [sg, 1, 1]), Vector(way), 0.2)[0]
                if hit is not None:
                    P.append(hit)
            crest(np.array(P), arm, w, amp * 1.6)
    arm = sh.g.smooth(arm * ss(0.0, 0.03, sh.s), 1)
    return vest, arm


# ------------------------------------------------------------------ collar, placket, bow

def neck_field(P):
    n = NECK
    return n["z"] + n["slope"] * (P[:, 1] - n["y"]) + n["side"] * (P[:, 0] / n["x"]) ** 2 - P[:, 2]


def collar(sh, whole, shirt, over, loop):
    """A shirt collar: a stand round the neck and a leaf that folds over it and falls on the vest, open in front with two
    points. over: the surface it falls on. Returns (at, W, F, uv corners)."""
    k = XK if MALE else 1.0
    n = 90
    A, H = sh.skin.joint("Neck"), sh.skin.joint("Head")
    up = unit(np.array([0, -0.10, 1.0]))
    c0 = np.array([0, A[1] - 0.004, 0])
    th = np.radians(np.linspace(1.5, 358.5, n))
    out = np.column_stack([np.sin(th), -np.cos(th), np.zeros(n)])
    E = shirt.P[loop]
    a = np.arctan2(E[:, 0], -(E[:, 1] - c0[1])) % (2 * np.pi)
    o = np.argsort(a)
    B = np.column_stack([np.interp(th, a[o], E[o, c], period=2 * np.pi) for c in range(3)])
    for _ in range(8):
        B[1:-1] = 0.5 * B[1:-1] + 0.25 * (B[:-2] + B[2:])
    away = np.abs((th + np.pi) % (2 * np.pi) - np.pi)       # 0 in front, pi behind
    f = 1 - ss(0, 1.5, away)
    high = (0.027 * (1 - f) + 0.020 * f) * k

    def off(X, bvh, gap, rounds=2):
        X = X.copy()
        for _ in range(rounds):
            for i, q in enumerate(X):
                loc, nor, _, d = bvh.find_nearest(Vector(q))
                g = (q - np.array(loc)) @ np.array(nor)
                if g < gap:
                    X[i] = np.array(loc) + (q - np.array(loc)) + np.array(nor) * (gap - g)
        return X
    skin = whole.bvh
    stand = []
    for u in np.linspace(0, 1, 6):
        X = B + up * (high * u)[:, None]
        X = off(X, skin, 0.0025 if u == 0 else 0.0045) - (out * 0.004 if u == 0 else 0)
        if u:
            for _ in range(3):
                X[1:-1] = 0.5 * X[1:-1] + 0.25 * (X[:-2] + X[2:])
        stand.append(X)
    top = stand[-1]
    fold = top + up * 0.0020 + out * 0.0016
    start = top + out * 0.0036 + up * 0.0004
    # the leaf falls from the fold
    long = np.interp(away, (0, 0.5, 1.1, 1.8, np.pi), np.array([0.074, 0.064, 0.050, 0.044, 0.042])) * k
    side = np.sign(np.sin(th))
    lat = 0.72 * (1 - ss(0.0, 1.0, away)) * side
    want = unit(-up + out * 0.35 + np.column_stack([lat, np.zeros((n, 2))]))
    m = 15
    X, leaf = start.copy(), [start]
    for i in range(1, m):
        X = X + want * (long / (m - 1))[:, None]
        X = off(X, over, 0.0042 + 0.0008 * (i < m - 1))
        X = off(X, skin, 0.005)
        for _ in range(3):
            X[1:-1] = 0.5 * X[1:-1] + 0.25 * (X[:-2] + X[2:])
        leaf.append(X.copy())
    G = np.array(leaf)
    for _ in range(3):
        G[1:-1, 1:-1] = 0.5 * G[1:-1, 1:-1] + 0.125 * (G[:-2, 1:-1] + G[2:, 1:-1] + G[1:-1, :-2] + G[1:-1, 2:])
    def sheet_normals():
        q = unit(np.cross(np.gradient(G, axis=0), np.gradient(G, axis=1)))
        return -q if (q.reshape(-1, 3) * np.tile(out, (m, 1))).sum() < 0 else q
    for _ in range(4):      # clear of what is under it, the push evened out over the sheet: point by point it left bites
        nn = sheet_normals()
        need = np.zeros((m, n))
        for i in range(2, m):
            for j in range(n):
                loc, nor, _, _ = over.find_nearest(Vector(G[i, j] - nn[i, j] * 0.0022))
                need[i, j] = max(0.0, 0.0012 - (G[i, j] - nn[i, j] * 0.0022 - np.array(loc)) @ np.array(nor))
        for _ in range(4):
            p = np.pad(need, 1, mode="edge")
            need = np.maximum(need, (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) / 4)
        need[:2] = 0
        G += nn * need[..., None]
    nn = sheet_normals()
    face = G + nn * 0.0
    s = np.linspace(0, 1, m)
    # the seam a presser foot leaves round the edge: a groove 5 mm in
    groove = np.zeros((m, n))
    groove[-3] = -0.0008
    groove[:-2, 2] = groove[:-2, -3] = -0.0008
    face = face + nn * groove[..., None]
    under = G - nn * 0.0022
    # the leaf's border rounds from one sheet to the other: closed round with a middle line
    rows = [stand[0]] + [x for x in stand[1:]] + [fold] + [face[i] for i in range(m)] + [G[-1] + unit(G[-1] - G[-2]) * 0.0011 - nn[-1] * 0.0011]
    rows += [under[i] for i in range(m - 1, 0, -1)]
    # the stand's outer sheet, behind the leaf (seen in front between the two points)
    rows += [x + out * 0.0022 for x in stand[::-1]]
    V = np.vstack(rows)
    nr = len(rows)
    F = grid_faces(nr, n, False)
    # the two ends in front are closed across the thickness
    ends = []
    i0 = len(stand) + 1
    for e, flip in ((0, False), (n - 1, True)):
        for i in range(m - 1):
            lo, hi = i0 + i, i0 + i + 1
            ulo, uhi = i0 + 2 * m - i, i0 + 2 * m - 1 - i       # under the first: the top of the stand's outer sheet
            quad = [lo * n + e, hi * n + e, uhi * n + e, ulo * n + e]
            ends.append(quad[::-1] if flip else quad)
    F = np.vstack([F, np.array(ends)])
    at_, W = follow(whole, V)
    W = W.reshape(nr, n, -1)
    for _ in range(4):
        W[1:-1, 1:-1] = 0.5 * W[1:-1, 1:-1] + 0.125 * (W[:-2, 1:-1] + W[2:, 1:-1] + W[1:-1, :-2] + W[1:-1, 2:])
    W = W.reshape(nr * n, -1)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(leaf[m // 2], axis=0), axis=1))])
    hgt = np.concatenate([[0], np.cumsum([np.linalg.norm(rows[i + 1] - rows[i], axis=1).mean() for i in range(nr - 1)])])
    uv = np.column_stack([np.tile(L, nr), np.repeat(hgt, n)])
    # which way the faces look: the leaf's outer sheet out of the neck
    t = F[(i0 + 3) * (n - 1) + n // 2]
    fn = np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]])
    if fn @ nn[3, n // 2] < 0:
        F = F[:, ::-1]
    return (at_, W, F, uv[F]), top


def front_on(surfaces, x, z, y0=-0.6):
    """The frontmost surface at (x, z): its y."""
    ys = [h.y for h in (s.ray_cast(Vector((x, y0, z)), Vector((0, 1, 0)), 1.0)[0] for s in surfaces) if h is not None]
    return min(ys) if ys else None


def placket(shirt, z0, z1):
    """The strip the buttons sit on, with a stitched groove by each side."""
    xs = np.array([-1.32, -1.25, -1.1, -0.95, -0.85, -0.5, 0, 0.5, 0.85, 0.95, 1.1, 1.25, 1.32]) * 0.0105
    hs = np.array([-0.4, 1.1, 1.5, 0.7, 1.4, 1.5, 1.5, 1.5, 1.4, 0.7, 1.5, 1.1, -0.4]) * 0.001
    zs = np.arange(z0, z1, 0.005)
    Q = np.array([(x, front_on([shirt.bvh], x, z) or 0, z) for z in zs for x in xs])
    at_, W = shirt.ride(Q, np.tile(hs, len(zs)))
    F = grid_faces(len(zs), len(xs), False)
    return (lambda key: at_(key)[0]), W, F, Q[:, [0, 2]][F]


def button(shirt, z, r=0.0048):
    """A flat shirt button with a rim and four holes' dip, rigid."""
    n = 20
    prof = [(1.0, -0.2), (1.0, 1.6), (0.92, 2.3), (0.72, 2.3), (0.62, 1.7), (0.30, 1.7), (0.22, 1.2), (0.02, 1.2)]
    c = np.array([0, front_on([shirt.bvh], 0, z), z])
    tri, b = shirt.bind(c[None])
    N = unit((shirt.N[tri] * b).sum(1))[0]
    e1 = unit(np.cross(N, (0, 0, 1.0)))
    e2 = np.cross(N, e1)
    t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    V = np.vstack([c + (np.cos(t)[:, None] * e1 + np.sin(t)[:, None] * e2) * r * p + N * h * 0.001 for p, h in prof])
    F = grid_faces(len(prof), n, True)
    f0 = F[2 * n]
    if np.cross(V[f0[1]] - V[f0[0]], V[f0[2]] - V[f0[0]]) @ N < 0:
        F = F[:, ::-1]
    mv, W = follow(shirt, np.repeat(c[None], len(V), 0))
    P0 = mv("Basis")
    at_ = lambda key: V + mv(key) - P0  # noqa: E731
    return at_, W, F, (V @ np.column_stack([e1, e2]))[F] * 0.4


def outward(V, F):
    """Faces of closed parts turned out."""
    me = bpy.data.meshes.new("o")
    me.from_pydata(V.tolist(), [], np.asarray(F).tolist())
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.faces.ensure_lookup_table()
    F = np.array([[v.index for v in f.verts] for f in bm.faces])
    bm.free()
    bpy.data.meshes.remove(me)
    return F


def pillow(front, back, nr, nc):
    """Two sheets of the same grid joined round their border, as one closed part."""
    V = np.vstack([front, back])
    F = grid_faces(nr, nc, False)
    B = [c for c in range(nc)] + [r * nc + nc - 1 for r in range(1, nr)] + [(nr - 1) * nc + c for c in range(nc - 2, -1, -1)] + \
        [r * nc for r in range(nr - 2, 0, -1)]
    k = nr * nc
    S = [(a, b, b + k, a + k) for a, b in zip(B, B[1:] + B[:1])]
    F = np.vstack([F, F[:, ::-1] + k, np.array(S)])
    return V, outward(V, F)


def bow_parts():
    """A tied ribbon in its own frame (x across, y out of the chest, z up): two loops, two tails, the knot. Per part (V, F)."""
    parts = []
    nu, nv = 17, 15
    u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(-1, 1, nv), indexing="ij")
    for sg in (1, -1):
        x = 0.0045 + 0.0475 * u - 0.0055 * v ** 2 * u ** 3       # the end bellies in the middle
        hh = 0.0075 + 0.0125 * ss(0.0, 0.85, u) + 0.0015 * np.sin(np.pi * u)
        droop = -0.0055 * u ** 1.6
        z = v * hh + droop + 0.0022 * u * (1 if sg > 0 else 0.4)
        round_ = np.sqrt(np.clip(1 - np.clip((u - 0.82) / 0.18, 0, 1) ** 2, 0, 1))
        puff = (0.0045 + 0.0085 * np.sin(np.pi * np.clip(u * 0.62 + 0.12, 0, 1))) * (1 - 0.72 * np.abs(v) ** 3) * (0.25 + 0.75 * round_)
        # pleats gathered at the knot, opening towards the end
        w = np.exp(-u * 2.3)
        pleat = 0.0030 * w * np.cos(np.pi * (3.2 * v + 0.25 * sg)) * ss(0.02, 0.10, u) + 0.0014 * (1 - w) * np.cos(np.pi * (2.0 * v + 0.6)) * (1 - ss(0.7, 1.0, u))
        f = np.column_stack([(sg * x).ravel(), (0.004 + puff + pleat).ravel(), z.ravel()])
        b = np.column_stack([(sg * x).ravel(), (0.002 - 0.0015 * round_ * (1 - v ** 2)).ravel(), z.ravel()])
        parts.append(pillow(f, b, nu, nv))
        # tail
        nt, nw = 16, 9
        a, q = np.meshgrid(np.linspace(0, 1, nt), np.linspace(-1, 1, nw), indexing="ij")
        ln = 0.056 if sg > 0 else 0.051
        half = 0.0055 + 0.0065 * a ** 0.8
        cut = 0.010 * (0.5 - 0.5 * q * sg) * a ** 3       # slanted end
        cx = 0.004 + 0.021 * a ** 1.15
        tx = sg * (cx + q * sg * half * 0.97)
        tz = -0.004 - ln * a + cut - 0.004 * a * q * sg
        ty = 0.0030 + 0.0026 * np.cos(np.pi * (1.5 * q + 0.35 * sg)) * (1 - 0.45 * a) + 0.0012 * np.sin(5 * a + sg)
        f = np.column_stack([tx.ravel(), (ty + 0.0009).ravel(), tz.ravel()])
        b = np.column_stack([tx.ravel(), (ty - 0.0007).ravel(), tz.ravel()])
        parts.append(pillow(f, b, nt, nw))
    n, m = 28, 11
    t, s = np.meshgrid(np.linspace(0, 2 * np.pi, n, endpoint=False), np.linspace(-1, 1, m))
    e = np.sqrt(np.clip(1 - np.abs(s) ** 3.5, 0, 1)) * 0.35 + 0.65
    rx, ry = 0.0088 * e * (1 - 0.10 * (1 - s ** 2)), 0.0100 * e
    crease = 1 - 0.09 * np.clip(np.cos(5 * t + 0.6 * s), 0, 1) ** 3
    V = np.column_stack([(rx * np.cos(t) * crease).ravel(), (0.0050 + ry * np.sin(t) * crease).ravel(), (s * 0.0098).ravel()])
    V = np.vstack([V, [[0, 0.005, -0.0098], [0, 0.005, 0.0098]]])
    k = m * n
    F = tri_of(grid_faces(m, n, True)).tolist()
    F += [(k, (c + 1) % n, c) for c in range(n)] + [(k + 1, (m - 1) * n + c, (m - 1) * n + (c + 1) % n) for c in range(n)]
    parts.append((V, outward(V, F)))
    return parts


def tie_parts(shirt, whole, z_top, z_tip):
    """His tie: a knot under the collar and the blade down the shirt, under the vest past the V. Points on the shirt."""
    nt, nw = 40, 11
    a, q = np.meshgrid(np.linspace(0, 1, nt), np.linspace(-1, 1, nw), indexing="ij")
    z = z_top - 0.016 - (z_top - 0.016 - z_tip + 0.02) * a
    half = np.interp(a, (0, 0.12, 1.0), (0.0085, 0.0115, 0.0245))
    x = q * half
    y0 = np.array([front_on([shirt.bvh, whole.bvh], xx, zz) for xx, zz in zip(x.ravel(), z.ravel())]).reshape(nt, nw)
    y0 = np.minimum(y0, y0[:, 4:7].mean(1)[:, None] + 0.4 * (y0 - y0[:, 4:7].mean(1)[:, None]))
    for _ in range(6):
        y0[1:-1] = np.minimum(y0[1:-1], 0.5 * y0[1:-1] + 0.25 * (y0[:-2] + y0[2:]))
    low = ss(z_tip + 0.004, z_tip + 0.028, z)       # flat where it goes in under the vest
    dimple = np.exp(-((a - 0.03) / 0.10) ** 2) * np.cos(np.pi * q * 1.5) * -0.0016
    lift = 0.0010 + low * (0.0014 + 0.0012 * (1 - q ** 2)) + dimple
    f = np.column_stack([x.ravel(), (y0 - lift).ravel(), z.ravel()])
    b = np.column_stack([x.ravel(), (y0 - 0.0004).ravel(), z.ravel()])
    parts = [pillow(f, b, nt, nw)]
    n, m = 32, 12
    t, s = np.meshgrid(np.linspace(0, 2 * np.pi, n, endpoint=False), np.linspace(0, 1, m))
    e = np.sqrt(np.clip(1 - np.abs(2 * s - 1) ** 5, 0, 1)) * 0.3 + 0.7
    w = np.interp(s, (0, 1), (0.0105, 0.0185)) * e
    sup = lambda c: np.sign(c) * np.abs(c) ** 0.75  # noqa: E731
    fold_ = 1 - 0.06 * np.clip(np.cos(3 * t + 5 * s), 0, 1) ** 4
    yk = y0[:6].min()
    V = np.column_stack([(w * sup(np.cos(t)) * fold_).ravel(), (yk - 0.0045 + 0.0085 * e * sup(np.sin(t))).ravel(),
                         (z_top - 0.024 + 0.032 * s).ravel()])
    k = m * n
    V = np.vstack([V, [[0, yk - 0.0045, z_top - 0.024], [0, yk - 0.0045, z_top + 0.008]]])
    F = tri_of(grid_faces(m, n, True)).tolist()
    F += [(k, (c + 1) % n, c) for c in range(n)] + [(k + 1, (m - 1) * n + c, (m - 1) * n + (c + 1) % n) for c in range(n)]
    parts.append((V, outward(V, F)))
    return parts


# ------------------------------------------------------------------ build

def smax(a, b, k):
    return 0.5 * (a + b + np.sqrt((a - b) ** 2 + k * k))


def fields(P):
    """Metres (roughly) inside the vest from its armholes and its neck, over each point."""
    h = ARMHOLE
    e = (np.sqrt(((P[:, 1] - h["y"]) / h["ry"]) ** 2 + ((P[:, 2] - h["z"]) / h["rz"]) ** 2) - 1) * 0.5 * (h["ry"] + h["rz"])
    hole = smax(e, h["x"] - np.abs(P[:, 0]), h["soft"])
    v = VEE
    m = v["half"] / (v["top"] - v["tip"])
    front = (np.sqrt(P[:, 0] ** 2 + 0.003 ** 2) - (P[:, 2] - v["tip"]) * m) / math.hypot(1, m)
    back = neck_field(P) - v["back"]
    w = ss(0.015, 0.075, P[:, 1])
    return hole, (1 - w) * front + w * back


def build():
    if MALE:
        tb.use_male()
    body, rig = pg.open_sex(SX)
    skin = uc.Skin(body, rig)
    names = [k.name for k in body.data.shape_keys.key_blocks[1:] if k.name not in ("Bust_Big", "Bust_Lift")]
    if FAST:
        names = [n for n in names if n in ("Bust_Small", "Bust_15", "Bust_35", "Bust_55", "Bust_75", "Bust_Max", "Weight_Heavy")]
    sh = Shell(body, rig, skin)
    print("lamina: %d vertices, %d caras" % (len(sh.G), len(sh.F)))
    hole, vee = fields(sh.G)
    z = sh.G[:, 2]
    cut_z = sh.top - 0.04 if TUCK else HEM["z"]
    hang = z - cut_z
    fv, fa = folds(sh)

    whole = Layer(sh.T, sh.at, sh.W)
    # vest
    phi = np.minimum(np.minimum(hole, vee), hang)
    cv = Cut(sh.T, phi, whole=True)
    out_v = (GAP + cv(fv)) * (1 - cv(np.zeros(len(sh.G)) + sh.under))
    vest_at = lambda key: (lambda PN: (cv(PN[0]) + unit(cv(PN[1])) * out_v[:, None], unit(cv(PN[1]))))(sh.at(key))  # noqa: E731
    vest = Layer(cv.T, vest_at, cv(sh.W))
    # shirt: what shows in the V and at the armholes, and a flap under the vest
    end = SLEEVE["hem"] * sh.L - sh.s
    neck = neck_field(sh.G)
    phi = np.minimum(np.minimum(np.maximum(UNDERLAP - hole, UNDERLAP - vee), neck), end)
    cs = Cut(sh.T, phi)
    out_s = cs(fa)
    shirt_at = lambda key: (lambda PN: (cs(PN[0]) + unit(cs(PN[1])) * out_s[:, None], unit(cs(PN[1]))))(sh.at(key))  # noqa: E731
    shirt = Layer(cs.T, shirt_at, cs(sh.W))
    g = Garment(skin)
    first = lambda f: (lambda key: f(key)[0])  # noqa: E731
    P = vest.P
    g.add(first(vest_at), vest.W, vest.T, 0, flat_uv(P, vest.T, P[:, 1] - 0.032 * XK), None)
    P = shirt.P
    g.add(first(shirt_at), shirt.W, shirt.T, 1, flat_uv(P, shirt.T, P[:, 1] - 0.036), None)

    near = lambda lay: (lambda C: np.array([lay.N[lay.T[lay.bvh.find_nearest(Vector(c))[2]][0]] for c in C]))  # noqa: E731
    surf = [vest]
    for lp in edge_loops(vest.T):
        c = vest.P[lp].mean(0)
        if len(lp) < 30:
            print("borde suelto del chaleco: %d puntos" % len(lp))
            continue
        kind = "sisa" if abs(c[0]) > 0.06 else "ruedo" if c[2] < 1.15 * ZK else "cuello"
        if kind == "ruedo" and TUCK:
            continue
        wd, th, pf = {"sisa": (0.015, 0.0020, 0.0), "cuello": (0.017, 0.0021, 0.0), "ruedo": (0.045, 0.0020, 0.0)}[kind]
        res = band(vest, lp, wd, th, puff=pf, rounds=10 if kind != "cuello" else 3)
        g.strip(res, 2, near(vest))
        surf.append(BVHTree.FromPolygons(res[0]("Basis").tolist(), res[2].tolist()))
        print("canale %s: %d puntos, %.0f cm" % (kind, res[3][2], res[3][1] * 100))
    for lp in edge_loops(shirt.T):
        c = shirt.P[lp].mean(0)
        r = np.abs(end_of(sh, shirt.P[lp])).max()
        if abs(c[0]) > 0.15 and r < 0.004:
            g.strip(band(shirt, lp, SLEEVE["cuff"], 0.0016, turn=0.014, rounds=8), 1, near(shirt))
    # the armpit's own skin in shirt white, close on it: with the arms across the chest it came through the sleeve
    C = skin.P[skin.T].mean(1)
    pit = np.linalg.norm((C * [1, 1, 1]) * np.column_stack([np.sign(C[:, 0]), np.ones((len(C), 2))]) - PIT, axis=1) < 0.05 * XK
    used = np.unique(skin.T[pit])
    pu = tb.vnormals(skin.P, skin.T)[used] * 0.0012
    PF = np.searchsorted(used, skin.T[pit])
    g.add(lambda key: skin.at(key)[used] + pu, skin.W[used], PF, 1, skin.P[used][:, [1, 2]][PF], None)
    # collar
    lp = min((l for l in edge_loops(shirt.T) if abs(shirt.P[l].mean(0)[0]) < 0.02 and len(l) > 30),
             key=lambda l: np.abs(neck_field(shirt.P[l])).mean())
    allv = np.vstack([vest.P, shirt.P] + [p[0]("Basis") for p in g.parts[2:]])
    T, off = [vest.T, shirt.T + len(vest.P)], len(vest.P) + len(shirt.P)
    for p in g.parts[2:]:
        T.append(tri_of(p[2]) + off)
        off += len(p[1])
    over = BVHTree.FromPolygons(allv.tolist(), np.vstack(T).tolist())
    col, top = collar(sh, whole, shirt, over, lp)
    g.add(*col[:3], 1, col[3])
    colb = BVHTree.FromPolygons(col[0]("Basis").tolist(), tri_of(col[2]).tolist())
    ztop = top[[0, -1], 2].mean()
    # placket and buttons
    z0 = VEE["tip"] - 0.003
    pl = placket(shirt, z0, ztop - 0.016)
    g.add(pl[0], pl[1], pl[2], 1, pl[3], np.tile([0, -1.0, 0], (len(pl[2]), 1)))
    for b in ((VEE["tip"] + 0.020,) if not MALE else ()):
        bt = button(shirt, b)
        g.add(*bt[:3], 1, bt[3])
    # bow or tie
    if MALE:
        for V, F in tie_parts(shirt, whole, ztop, VEE["tip"]):
            mv, W = follow(whole, V)
            uv = np.column_stack([V[:, 0], V[:, 2]])
            g.add(mv, W, F, 3, uv[F])
    else:
        c = np.array([0.0, 0.0, ztop - 0.012])
        parts = bow_parts()
        need = 9.0
        for i, (V, F) in enumerate(parts):
            for q in V[::3]:
                y = front_on([colb, over], q[0], c[2] + q[2])
                if y is not None and (i in (0, 2) or i == 4) and abs(q[0]) < 0.03:
                    need = min(need, y + min(q[1], 0.004) - 0.0015)
        c[1] = need
        ref = c[None] + [[0, 0, 0]]
        mv, W = follow(whole, ref)
        P0 = mv("Basis")
        for i, (V, F) in enumerate(parts):
            Q = np.column_stack([V[:, 0], c[1] - V[:, 1], c[2] + V[:, 2]])
            if i in (1, 3):     # the tails lie on what is under them
                ys = np.array([front_on([colb, over], x, zz) or c[1] for x, _, zz in Q]).reshape(2, 16, 9).min((0, 2))
                for _ in range(4):      # one line down each tail: point by point it tore on the collar's edges
                    ys[1:-1] = np.minimum(ys[1:-1], 0.5 * ys[1:-1] + 0.25 * (ys[:-2] + ys[2:]))
                ys = np.tile(np.repeat(ys, 9), 2)
                t = ss(0.004, 0.030, c[2] - Q[:, 2])
                Q[:, 1] = Q[:, 1] * (1 - t) + np.minimum(c[1] + 0.020 * t, ys - 0.0075 - V[:, 1] * 0.8) * t
            F = np.asarray(F)[:, ::-1]      # y is turned: so are the faces
            uv = np.column_stack([V[:, 0], V[:, 2]])
            at_ = (lambda Q: lambda key: Q + (mv(key) - P0))(Q)
            g.add(at_, np.repeat(W, len(Q), 0), F, 3, uv[F])
        print("mono: y %.3f, z %.3f" % (c[1], c[2]))
    ob = g.build(NAME, rig, names, materials())
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    return body, rig, ob


def end_of(sh, P):
    M = P * np.column_stack([np.where(P[:, 0] > 0, 1, -1), np.ones((len(P), 2))])
    return (M - sh.A) @ sh.d - SLEEVE["hem"] * sh.L


def largest(T):
    """Which triangles are in the biggest connected piece."""
    lab = tb.islands(T.max() + 1, np.vstack([T[:, [0, 1]], T[:, [1, 2]]]))[T[:, 0]]
    v, n = np.unique(lab, return_counts=True)
    print("piezas: %s" % sorted(n.tolist(), reverse=True)[:6])
    return lab == v[n.argmax()]


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    build()
