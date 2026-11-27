"""Light leather set (Armour.Leather; thieves, archers), woman first with three seeds, then a simpler man's set.

    blender --background --factory-startup --python cuero_ligero.py -- f s0 [quick|nokeys] [nosheet] [save] [export]
    blender --background --factory-startup --python cuero_ligero.py -- m s0 save export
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
GROOVE = 0.0014             # m the panel seams sink
SEAM_W = (0.0022, 0.0050)   # m from the seam line: flat bottom of the groove, where it is back at the surface
TRIM_W = 0.009              # m: band of darker leather along every opening
OVER = 0.0028               # m more ease where a piece lies over the one below (jerkin over the trousers' waist)
STRAP_T = 0.0026            # m strap thickness
SINK = 0.0008               # m the straps' underside sinks under the leather line (no gap on a curve)
TRIM_DARK = 0.55            # trim and straps: the tone times this
TONES = {"marron": (0.36, 0.21, 0.11), "negro": (0.10, 0.09, 0.085), "rojizo": (0.44, 0.17, 0.10),
         "oscuro": (0.24, 0.15, 0.09)}
SCARF = (0.20, 0.30, 0.24)  # seed 2's cowl (linen; baked: no tint slot yet)
FINGERS = ("Thumb", "Index", "Middle", "Ring", "Little")
FOOT = dict(z=0.105, ease=0.0035, rounds=30, sole=0.005, welt=0.014)   # boot foot: under z, more ease, smoothing, sole under the
                                                                    # lowest skin, the sole's dark edge up to welt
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


def topology(skin, dfun, split=True):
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
    d1 = bf.fill_holes(tris, cut_d(rows))
    rows2, tris = bf.clip(types.SimpleNamespace(E=bf.edges_of(tris), T=tris), d1)
    return bf.smooth_border(skin, bf.compose(rows2, rows), tris), tris


def slice_at(skin, rows, tris, fn):
    """Edge loop along fn(G, tris) = 0 (both sides kept). Returns rows, triangles, which triangles lie on fn < 0."""
    G = bf.mix(bf.sparse(rows, len(rows)), skin.P0, len(rows))
    r3, tris, low, _ = bf.slice_iso(tris, fn(G, tris))
    return bf.compose(r3, rows), tris, low


class Layer:
    """One sheet of leather cut out of the skin. torso: through bf.Cloth.shape (bridges); else the skin's offset."""

    def __init__(self, skin, M, dfun, ease, torso=False, seams=(), trim=TRIM_W, extra=None, mats=(0, 1), split=True,
                 dark=None, foot=None):
        rows, tris = topology(skin, dfun, split)
        for fn in seams:        # exact edge loops at the groove's bottom and rim
            for o in (-SEAM_W[1], -SEAM_W[0], SEAM_W[0], SEAM_W[1]):
                rows, tris, _ = slice_at(skin, rows, tris, lambda G, T, o=o: fn(G) - o)
        band = np.zeros(len(tris), bool)
        if trim:
            rows, tris, band = slice_at(skin, rows, tris, lambda G, T: bf.border_dist(G, T) - trim)
        self.skin, self.ease, self.torso = skin, ease, torso
        cl = self.cl = bf.Cloth(skin, M, rows, tris)
        G0 = bf.mix(cl.S, skin.P0, cl.n)
        self.off = np.zeros(cl.n)
        seam = np.zeros(cl.n, bool)
        for fn in seams:
            sv = np.abs(fn(G0))
            self.off -= GROOVE * (1 - bf.smoothstep(SEAM_W[0], SEAM_W[1], sv))
            seam |= sv <= SEAM_W[0] + 3e-4
        if extra:
            self.off += extra(G0)
        if dark:        # leather of the trim's tone by a rule (the sole)
            band |= dark(G0)[tris].all(1)
        self.mat = np.where(band | seam[tris].all(1), mats[1], mats[0])
        self.foot = foot
        if foot:        # the VRoid foot has toes: the boot's foot is smoothed over them and its sole is flat
            self.foot_w = 1 - bf.smoothstep(foot["z"] - 0.03, foot["z"], G0[:, 2])
            self.foot_idx = np.where(self.foot_w > 0)[0]
            self.sole = np.where((bf.vnormals(skin.P0, skin.T)[[max(r, key=r.get) for r in rows]][:, 2] < -0.75) & (self.foot_w > 0.5))[0]
        self.wall_mat = mats[1]
        self.bidx = np.where(cl.border)[0]
        self.last = self.base = None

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

    def buckle(self, i, w, h, mat, z=STRAP_T - 0.0006, bar=0.0034, t=0.0026):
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
        self.box(i, (w + 0.005, h * 0.5 + up, d + 0.004), (0, up / 2 - h * 0.25 + 0.002, z), mat)
        self.stud(i, 0.004, 0.0025, metal, (0, -h * 0.42, z + d + 0.004))

    def place(self):
        G, Nc = self.L.last
        tri, ba = np.array(self.tri), np.array(self.bary)
        p = (G[tri] * ba[:, :, None]).sum(1)
        n = (Nc[tri] * ba[:, :, None]).sum(1)
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = p[self.nx] - p[self.pv]
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t)
        V = np.array(self.v)
        i = V[:, 0].astype(int)
        return p[i] + t[i] * V[:, 1:2] + b[i] * V[:, 2:3] + n[i] * V[:, 3:4]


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
            bm.faces.new((V[off + a], V[off + b], V[off + c])).material_index = int(m)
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
    ob["rareza"] = RARITY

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
            P = np.array([v.co for v in k.data])
            if max(np.abs(bf.mix(L.cl.S, P - P0, L.cl.n)).max() for L in layers) < bf.MIN_KEY:
                continue
            sk = ob.shape_key_add(name=k.name, from_mix=False)
            sk.data.foreach_set("co", full(P).ravel())
            sk.value = 0.0
            done += 1
        full(P0)
        print("%s: %d claves" % (name, done))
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
        print("huesos: " + ", ".join("%s %s" % (k, np.round(v, 3)) for k, v in self.B.items()))

    def torso(self, P):
        """|x|, height over the crotch in bust heights (0 crotch, 1 nipple line), 0 front .. 1 back."""
        M = self.M
        f = -P[:, 1] - M["hipf"]
        return np.abs(P[:, 0]), (P[:, 2] - M["crotch"]) / M["nipH"], bf.smoothstep(-0.03, 0.03, -f)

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
        top = lerp(S["dip"], S["cup"], bf.smoothstep(0, nS * 1.05, a))
        top = lerp(top, S["side"], bf.smoothstep(nS * 1.3, nS * 1.8, a))
        top = lerp(top, S["back"], bt)
        dd = (top - h) * nH
        if S.get("strap"):
            dd = np.maximum(dd, np.minimum(S["strap"] / 2 - np.abs(a - nS * S.get("strap_x", 1.1)), (h - S["cup"] + 0.12) * nH))
        bot = S["bot"] + S["point"] * np.exp(-(a / 0.05) ** 2) * (1 - bt)
        return no_limbs(np.minimum(dd, (h - bot) * nH), w)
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
        if S.get("hand"):       # fingerless: on over the hand, the fingers left out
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


def seams_torso(C, princess=True, side=True):
    M = C.M
    out = [lambda G: G[:, 0]]
    if princess:
        out.append(lambda G: np.abs(G[:, 0]) - lerp(M["nipS"] * 0.62, M["nipS"],
                                                    np.clip(((G[:, 2] - M["crotch"]) / M["nipH"] - 0.3) / 0.7, 0, 1)))
    if side:
        out.append(lambda G: G[:, 1] + M["hipf"] - 0.012)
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
    L = dict(adornos.LEATHER)
    m = [pp.pbr_mat("cuero_ligero_" + tone, dict(L, col=col)),
         pp.pbr_mat("cuero_ligero_borde_" + tone, dict(L, col=tuple(c * TRIM_DARK for c in col))),
         pp.soft_mat("acero_borde")]
    if scarf:
        m.append(pp.pbr_mat("cuero_ligero_panuelo", dict(at.DECOR_BORDE, col=SCARF, emit=0.0, **adornos.TRIM_FABRIC), sheen=0.3))
    return m


def over_fn(z_edge, span=0.05):
    """More ease toward the piece's bottom edge, where it lies over the piece below."""
    return lambda G: OVER * (1 - bf.smoothstep(z_edge, z_edge + span, G[:, 2]))


def chest(C, body, rig, skin, spec, tone, keys):
    kind, S = spec["cut"]
    cut = {"corset": cut_corset, "halter": cut_halter, "vest": cut_vest}[kind](C, S)
    L = Layer(skin, C.M, cut, spec.get("ease", 0.0032), torso=True, seams=seams_torso(C, **spec.get("seams", {})), split=False,
              extra=over_fn(C.z(S["bot"] + S.get("point", 0))) if spec.get("over", True) else None)
    NP = bf.vnormals(skin.P0, skin.T)
    L.shape(skin.P0, NP)
    D = Deco(L)
    ax = np.array([0.0, -C.M["hipf"]])
    for u, half, w in spec.get("front_straps", ()):      # short straps buckled over the centre seam
        for run, closed in D.ring((ax[0], ax[1], C.z(u)), (0, 0, 1), -half, half, 25):
            D.strap(run, closed, w, 1)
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
        Lc = Layer(skin, C.M, cut_cowl(C, W), W["ease"], trim=0, extra=folds, mats=(3, 3))
        Lc.shape(skin.P0, NP)
        layers.append(Lc)
    return assemble(spec["name"], body, rig, skin, layers, decos, mats_for(tone, bool(spec.get("cowl"))), keys)


def bracers(C, body, rig, skin, spec, tone, keys):
    L = Layer(skin, C.M, cut_bracer(C, spec["cut"]), spec.get("ease", 0.003))
    L.shape(skin.P0, bf.vnormals(skin.P0, skin.T))
    D = Deco(L)
    for side in (1, -1):
        for s, w in spec["straps"]:
            c, ax = limb_point(C, "LowerArm", "Hand", s, side)
            belt(D, c, ax, w, 1, 2, buckle_at=0.25 if side > 0 else 0.75, size=(0.018, 0.02), n=40, reach=0.08)
        for s in spec.get("studs", ()):
            c, ax = limb_point(C, "LowerArm", "Hand", s, side)
            a = -math.pi / 2 * side
            for run, _ in D.ring(c, ax, a - 0.05, a + 0.05, 3, reach=0.08):
                D.stud(run[len(run) // 2], 0.0032, 0.002, 2)
    return assemble(spec["name"], body, rig, skin, [L], [D], mats_for(tone), keys)


def legs(C, body, rig, skin, spec, tone, keys):
    M = C.M
    S = spec["cut"]
    L = Layer(skin, M, cut_shorts(C, S), spec.get("ease", 0.0022), torso=True,
              seams=[lambda G: G[:, 0], lambda G: G[:, 1] + M["hipf"] - 0.012] if spec.get("seams", True) else ())
    NP = bf.vnormals(skin.P0, skin.T)
    L.shape(skin.P0, NP)
    D = Deco(L)
    c = np.array([0.0, -M["hipf"], M["crotch"] + spec["belt"]["h"]])
    bw = spec["belt"]["w"]
    runs = belt(D, c, (0, 0, 1), bw, 1, 2, buckle_at=0.5, size=(0.034, bw + 0.012), n=120)
    run = max(runs, key=lambda r: len(r[0]))[0]
    for share, (w, h, d) in spec.get("pouches", ()):
        D.pouch(run[int(round(share * (len(run) - 1)))], w, h, d, 0, 2)
    if spec.get("hip_belt"):        # a second belt hanging aslant over one hip
        hb = spec["hip_belt"]
        t = math.radians(hb["tilt"])
        runs2 = belt(D, c + (0, 0, hb["dh"]), (math.sin(t), 0, math.cos(t)), hb["w"], 1, 2, buckle_at=0.42, n=120)
        run2 = max(runs2, key=lambda r: len(r[0]))[0]
        for share, (w, h, d) in hb.get("pouches", ()):
            D.pouch(run2[int(round(share * (len(run2) - 1)))], w, h, d, 0, 2)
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


def boots(C, body, rig, skin, spec, tone, keys):
    B = C.B
    legx = lambda G: lerp(B["Foot"][0], B["UpperLeg"][0], np.clip((G[:, 2] - B["Foot"][2]) / (B["UpperLeg"][2] - B["Foot"][2]), 0, 1))  # noqa: E731
    L = Layer(skin, C.M, cut_boot(C, spec["cut"]), spec.get("ease", 0.0035), dark=lambda G: G[:, 2] < FOOT["welt"],
              seams=[lambda G: np.where(G[:, 2] > FOOT["z"], np.abs(G[:, 0]) - legx(G), 0.05),     # front and back seams
                     lambda G: G[:, 2] - (B["Foot"][2] + 0.035)], foot=FOOT)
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
    layers = [L]
    if spec.get("cuff"):        # the top folded down: a second sheet over the first
        cz = spec["cuff"]
        cs = dict(spec["cut"], bot=spec["cut"]["top"] - cz, top=spec["cut"]["top"] + 0.003)
        Lc = Layer(skin, C.M, cut_boot(C, cs), spec.get("ease", 0.0035) + 0.004, trim=0, mats=(1, 1))
        Lc.shape(skin.P0, NP)
        layers.append(Lc)
    return assemble(spec["name"], body, rig, skin, layers, [D], mats_for(tone), keys)


# heights: chest cuts in bust heights over the crotch (C.torso), belts and leg lines in metres over the crotch,
# boots in metres from the floor (humano_f 1.70 m; the man's set has its own numbers)
SEEDS = {
    "f": {
        0: dict(tone="marron",
                chest=dict(name="cuero_corse_f", cut=("corset", dict(dip=0.93, cup=1.13, side=1.05, back=1.0, bot=0.29,
                                                                    point=-0.055, strap=0.034)),
                           front_straps=((0.41, 0.42, 0.016), (0.56, 0.42, 0.016), (0.71, 0.40, 0.016)),
                           studs=((1.28, 0.075),)),
                arms=dict(name="cuero_brazales_f", cut=dict(s0=0.18, s1=0.93, point=0.10), straps=((0.38, 0.014), (0.78, 0.014)),
                          studs=(0.58,)),
                legs=dict(name="cuero_short_f", cut=dict(top=0.125, in_=-0.03, out=0.022), belt=dict(h=0.064, w=0.030),
                          pouches=((0.72, (0.055, 0.060, 0.022)), (0.17, (0.042, 0.050, 0.018)))),
                feet=dict(name="cuero_botas_altas_f", cut=dict(top=0.725, slant=0.022), straps=((0.69, 0.018), (0.13, 0.016)),
                          sole=0.004)),
        1: dict(tone="negro",
                chest=dict(name="cuero_top_f", cut=("halter", dict(side=1.05, neck=1.44, back=0.94, bot=0.72, col=(1.40, 1.50),
                                                                  key=(0.022, 1.06, 0.040))),
                           over=False, belts=((0.775, 0.020, 0.62),)),
                arms=dict(name="cuero_brazales_largos_f", cut=dict(s0=-0.42, s1=0.93, point=0.10),
                          straps=((0.30, 0.014), (0.82, 0.014))),
                legs=dict(name="cuero_calzon_f", cut=dict(top=0.125, brief=dict(side=0.045, gus=(0.26, 0.40), taper=(0.6, 1.0),
                                                                            curve=(1.5, 1.2))),
                          belt=dict(h=0.064, w=0.026), pouches=((0.80, (0.045, 0.052, 0.020)),),
                          flap=dict(t=1.50, half=0.80, top=0.046, bot=-0.150, round=0.055, ease=0.0062)),
                feet=dict(name="cuero_botas_rodilla_f", cut=dict(top=0.505, tab=0.055), straps=((0.40, 0.016), (0.22, 0.016)),
                          cuff=0.045)),
        2: dict(tone="rojizo",
                chest=dict(name="cuero_chaleco_f", cut=("vest", dict(v=(0.72, 1.40, 0.055), nape=0.058, bot=0.33, arm=0.35)),
                           belts=((0.56, 0.040, 0.5),),
                           cowl=dict(front=1.30, back=1.34, out=0.10, top=1.50, x=0.105, ease=0.006, hang=0.007, fold=0.0028,
                                     pitch=0.024)),
                arms=dict(name="cuero_mitones_f", cut=dict(s0=0.34, point=0.14, hand=True), straps=((0.86, 0.016),)),
                legs=dict(name="cuero_bermuda_f", cut=dict(top=0.125, in_=-0.135, out=-0.125), belt=dict(h=0.064, w=0.030),
                          hip_belt=dict(tilt=11, dh=-0.012, w=0.022, pouches=((0.84, (0.050, 0.058, 0.022)),)),
                          thigh_straps=((1, 0.42, 0.018),)),
                feet=dict(name="cuero_botas_cortas_f", cut=dict(top=0.335, slant=0.012), cuff=0.035,
                          straps=((0.27, 0.016), (0.19, 0.016), (0.11, 0.016)))),
    },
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


def measure(body, rig, skin, obs, sex):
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
    pg.reset_pose(rig)
    for k in HEAVY:
        if k in body.data.shape_keys.key_blocks:
            set_keys([body] + obs, {k: 1.0})
            print("  clave %-13s T  " % k + "  ".join("%s %d/%.1f" % ((o.name,) + inside(body, skin, o)) for o in obs))
    set_keys([body] + obs, {})


def tiles_for(body, rig, obs, sex, seed, bust=True):
    """Tiles of one kit: whole character (front, three quarters, back, stride, seated), close-ups, bust bar."""
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    if sex == "f":
        bf.hide_under(body)
    pp.review_light()
    P = dict(poses(sex))
    H = 1.70 if sex == "f" else 1.80
    tag = "%s%d" % (sex, seed)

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
        set_keys([body] + obs, {"Weight_Heavy": 1.0})
        shot("gorda", "Weight_Heavy", "abajo", -35)
    set_keys([body] + obs, {})
    pg.reset_pose(rig)


def stitch_sheet(sex):
    t = lambda tag, names: [os.path.join(TILES, "%s_%s.png" % (tag, n)) for n in names]  # noqa: E731
    whole = ("frente", "tc", "espalda", "paso", "sit", "guardia")
    close = ("c_pecho", "c_espalda", "c_cadera", "c_brazo", "c_bota")
    rows = []
    for seed in sorted(SEEDS[sex]):
        tag = "%s%d" % (sex, seed)
        rows += [t(tag, whole), t(tag, close + (("gorda",) if sex == "f" else ()))]
        if sex == "f":
            rows.append(t(tag, ("b0", "b35", "b70", "b100", "p0", "p100")))
    rows = [[p for p in r if os.path.exists(p)] for r in rows]
    pg.stitch([r for r in rows if r], os.path.join(pg.GAL, "cuero_ligero_%s.png" % sex))


def export(kit, names):
    import gotica_casco as gc
    for name in names:
        bpy.ops.wm.open_mainfile(filepath=kit)
        piece = bpy.data.objects[name]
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
    sex = "m" if "m" in args else "f"
    if "hoja" in args:
        return stitch_sheet(sex)
    seed = next((int(a[1:]) for a in args if a[0] == "s" and a[1:].isdigit()), 0)
    spec = SEEDS[sex][seed]
    kit = os.path.join(ap.OUT, "cuero_ligero_%s_s%d.blend" % (sex, seed))
    names = [spec[slot]["name"] for slot, _ in SLOTS]
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=kit)
        body = bpy.data.objects["humano_" + sex]
        rig = bpy.data.objects["humano_%s_rig" % sex]
        obs = [bpy.data.objects[n] for n in names]
        if "solomedir" in args:
            measure(body, rig, bf.Skin(body), obs, sex)
        else:
            tiles_for(body, rig, obs, sex, seed)
        return
    body, rig = pg.open_sex(sex)
    skin = bf.Skin(body)
    C = Ctx(skin, rig, sex)
    kb = body.data.shape_keys.key_blocks
    keys = False if "nokeys" in args else True
    if "quick" in args:
        keys = [k.name for k in kb if k.name.startswith("Bust")] + ["Weight_Heavy"]
    only = [a for a in args if a in dict(SLOTS)]
    obs = [fn(C, body, rig, skin, spec[slot], spec["tone"], keys) for slot, fn in SLOTS if not only or slot in only]
    sys.stdout.flush()
    if "save" in args or "export" in args:
        bpy.ops.wm.save_as_mainfile(filepath=kit)
    if keys and "nomedir" not in args:
        measure(body, rig, skin, obs, sex)
        sys.stdout.flush()
    if "nosheet" not in args:
        tiles_for(body, rig, obs, sex, seed, bust=bool(keys))
    if "export" in args:
        export(kit, names)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
