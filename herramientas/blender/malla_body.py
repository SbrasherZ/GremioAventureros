"""Woman's openwork mail body, high cut (Raro sample, author 2026-11-30: the skin shows through the rings): one image for his yes, not the
production piece (bust keys only, no FBX). Built on cuero_ligero's and cuero_juegos's layers.

    blender --background --factory-startup --python malla_body.py -- [nokeys] [nosheet] [solohoja] [solomedir] [foto=frente ...] [px=N]

`cut_body` the body's cut, `open_mail_maps` 2K ring maps with alpha, `open_mail` their material, `mail_uv` a continuous ring pattern.
Out: salida/Armaduras/malla_body_f.blend, tiles in _tiles_malla_body/."""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import adornos
import cuero_ligero as cl
import cuero_juegos as cj
import guerrero_oso as go

bf, pp, ap, pg = cl.bf, cl.pp, cl.ap, cl.pg
sst, lerp = bf.smoothstep, cl.lerp
KIT = os.path.join(ap.OUT, "malla_body_f.blend")
TILES = os.path.join(ap.OUT, "_tiles_malla_body")
OLD_KIT = os.path.join(ap.OUT, "placas_caballero_f_antes.blend")      # the mail the game's Plates set has under it
MAIL, LEATHER, STEEL, LEATHER2, SATIN = range(5)

RINGS = dict(nr=8, rows=14, R=0.485, wire=0.082, tilt=0.65, n=2048)      # across, rows, radius, wire radius (ring pitches), tilt (wires)
TILE = 0.080                # m a tile: rings of 10 mm
CUT = dict(leg=dict(side=0.215, gus=(0.19, 0.14), taper=(0.46, 0.25), curve=(1.00, 1.80)),      # leg_cut: height at the side (m), gusset, its widening, curve (front, back)
           v=(0.016, 0.084, 0.44),          # neckline: foot from the nipple line (m), half width at the neck, its curve (a V down into the
                                             # cleavage closed and curled on a big bust: under its foot the mail bridges the breasts)
           back=(0.150, 0.092, 2.6),        # open back: foot over the crotch (m), half width, superellipse power
           arm=0.50, sleeve=0.070)          # armhole (arm weight); the sleeve ends this far (m) short of the elbow
THONG = dict(side=0.145, gus=(0.18, 0.06), taper=(0.35, 0.15), curve=(0.95, 0.32))       # UnderwearCatalog's thong
PUSH = 0.0045              # m: most the mail is raised where a pose sinks it
EASE, EASE_SLEEVE, EASE_UNDER, EASE_STRAP = 0.0038, 0.0034, 0.0010, 0.0060


# ------------------------------------------------------------------ rings

def open_mail_maps(name, rg=RINGS):
    """2K tiling maps of linked rings with the holes in the base map's alpha (URP Alpha Clipping 0.5, two sides)."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    n, px, row = rg["n"], rg["n"] / rg["nr"], rg["n"] / rg["rows"]
    R, wr = rg["R"] * px, rg["wire"] * px
    q = np.arange(-int(R + wr) - 2, int(R + wr) + 3)
    h = np.full((n, n), -1.0)
    for j in range(rg["rows"]):
        sg = 1 if j % 2 else -1
        for i in range(rg["nr"]):
            cx, cy = (i + 0.5 + 0.5 * (j % 2)) * px, (j + 0.5) * row
            X, Y = int(cx) + q, int(cy) + q
            dx, dy = np.meshgrid(X + 0.5 - cx, Y + 0.5 - cy)
            t = wr * wr - (np.hypot(dx, dy) - R) ** 2
            ix = np.ix_(Y % n, X % n)
            h[ix] = np.maximum(h[ix], np.where(t > 0, np.sqrt(np.maximum(t, 0)) + wr * rg["tilt"] * (1 + sg * dx / R) + wr * 0.5, -1.0))
    ring = h > 0
    k = np.clip(h / h.max(), 0, 1)
    rgb = np.array((0.80, 0.81, 0.84)) * (0.22 + 0.78 * k ** 0.8)[..., None]
    im = bpy.data.images.new("malla_tmp", n, n, alpha=True)
    im.colorspace_settings.name, im.alpha_mode = "sRGB", "CHANNEL_PACKED"
    im.pixels.foreach_set(np.ascontiguousarray(np.dstack([rgb, ring * 1.0]), np.float32).ravel())
    im.filepath_raw, im.file_format = out["base"], "PNG"
    im.save()
    bpy.data.images.remove(im)
    pp._save(np.dstack([np.ones((n, n))] * 3 + [np.where(ring, 0.50 + 0.22 * k, 0.1)]), (n, n), out["ms"], False)
    H = np.where(ring, h, 0.0)
    gx, gy = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) / 2, (np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2
    nv = np.dstack([-np.clip(gx, -1.4, 1.4), -np.clip(gy, -1.4, 1.4), np.ones_like(gx)])
    nv /= np.linalg.norm(nv, axis=2, keepdims=True)
    pp._save(np.dstack([0.5 * nv + 0.5, np.ones((n, n))]), (n, n), out["nor"], False)
    print("CALADO %s: %.0f %% abierto" % (name, 100 * (1 - ring.mean())))
    return out


def open_mail(name):
    m = pp.pbr_mat(name, dict(col=(0.8, 0.81, 0.84), metal=0.85, rep=1 / TILE, nor=1.0, emit=0.10, maps=open_mail_maps(name)))
    nt = m.node_tree
    if not any(x.type == "MATH" and x.operation == "GREATER_THAN" for x in nt.nodes):
        bsdf = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED")
        base = next(x for x in nt.nodes if x.type == "TEX_IMAGE" and x.image.filepath.endswith("_base.png"))
        cut = nt.nodes.new("ShaderNodeMath")
        cut.operation, cut.inputs[1].default_value = "GREATER_THAN", 0.5
        nt.links.new(base.outputs["Alpha"], cut.inputs[0])
        nt.links.new(cut.outputs[0], bsdf.inputs["Alpha"])
    return m


def mats(_set=None):
    L = dict(adornos.LEATHER, **dict(cl.GRAIN, grain=5.0, nor=1.6, rough=(0.55, 0.90)))
    leather = pp.pbr_mat("malla_cuero", dict(L, col=(0.15, 0.085, 0.055)))
    return [open_mail("malla_calada"), leather,
            pp.pbr_mat("malla_acero", dict(pp.SOFT["acero_borde"], col=(0.56, 0.55, 0.53), grain=4.0, mix=0.3, nor=0.8, rough=(0.30, 0.50))),
            leather, pp.pbr_mat("malla_raso", dict(cl.at.DECOR_BORDE, **dict(bf.SATIN, col=(0.055, 0.045, 0.055), emit=0.0)))]


def flatten(P, T):
    """Unwrap of one open sheet at true scale, world z up: (n, 2) in metres."""
    me = bpy.data.meshes.new("malla_tmp")
    me.from_pydata([tuple(p) for p in P], [], [tuple(map(int, t)) for t in T])
    ob = bpy.data.objects.new("malla_tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    me.uv_layers.new(name="UVMap")
    for o in bpy.context.selected_objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    try:
        bpy.ops.uv.unwrap(method="MINIMUM_STRETCH", iterations=60, margin=0.0)
    except TypeError:
        bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=0.0)
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = np.empty(2 * len(me.loops), np.float32)
    me.uv_layers[0].data.foreach_get("uv", uv)
    vi = np.empty(len(me.loops), np.int32)
    me.loops.foreach_get("vertex_index", vi)
    U = np.zeros((len(P), 2))
    U[vi] = uv.reshape(-1, 2)
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(me)
    e = P[T]
    a3 = np.linalg.norm(np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]), axis=1)

    def area(U):
        d1, d2 = U[T[:, 1]] - U[T[:, 0]], U[T[:, 2]] - U[T[:, 0]]
        return d1, d2, d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]
    if area(U)[2].sum() < 0:
        U[:, 0] *= -1
    U *= np.sqrt(a3.sum() / np.abs(area(U)[2]).sum())
    d1, d2, a2 = area(U)
    z1, z2 = e[:, 1, 2] - e[:, 0, 2], e[:, 2, 2] - e[:, 0, 2]
    g = np.array([np.sum(z1 * d2[:, 1] - z2 * d1[:, 1]), np.sum(z2 * d1[:, 0] - z1 * d2[:, 0])])      # area-weighted gradient of z
    g /= np.linalg.norm(g)
    U = np.stack([U @ np.array((g[1], -g[0])), U @ g], 1)
    print("  anillos: escala %.2f a %.2f (5-95 %%)" % tuple(np.percentile(np.sqrt(np.abs(a2) / np.maximum(a3, 1e-12)), (5, 95))))
    return U


def mail_uv(ob, C, body, sleeve, off, G):
    """Rings that run on without breaks: the body as two sheets (front and back, joined under the side bands), the sleeves as
    cylinders of whole tiles. off: the sleeve's first vertex in ob; G: the body laid on a middling bust (on the basis' small one the rings
    came out twice their size at bust 100)."""
    uv = ob.data.uv_layers.active.data
    T = body.cl.T
    B = body.base[0]
    n, lab = body.cl.n, side(C, B[T].mean(1)) > 0
    flat = {}
    for q in (False, True):
        used, idx = np.unique(T[lab == q], return_inverse=True)
        U = np.zeros((n, 2))
        U[used] = flatten(G[used], idx.reshape(-1, 3))
        # the skin's dense poles at the breasts' tips fold in the unwrap: the rings run straight across them
        tip = np.where((np.hypot(np.abs(B[:, 0]) - C.M["nipS"], B[:, 2] - C.M["crotch"] - C.M["nipH"]) < 0.022) & (B[:, 1] < 0))[0]
        ei, ej, ww = [], [], []
        for k in range(3):      # cotangent weights: the poles' density does not bias the rings' size
            i, j, o = T[:, k], T[:, (k + 1) % 3], T[:, (k + 2) % 3]
            u, v = G[i] - G[o], G[j] - G[o]
            cot = np.clip((u * v).sum(1) / np.maximum(np.linalg.norm(np.cross(u, v), axis=1), 1e-12), 0.02, 20.0)
            ei, ej, ww = ei + [i, j], ej + [j, i], ww + [cot, cot]
        ei, ej, ww = np.concatenate(ei), np.concatenate(ej), np.concatenate(ww)
        sw = np.bincount(ei, ww, n)
        for _ in range(600 if not q else 0):
            U[tip] = np.stack([np.bincount(ei, ww * U[ej, j], n) / sw for j in (0, 1)], 1)[tip]
        flat[q] = U
    Gs = sleeve.base[0]
    ang, tiles = cj.arm_ang(C, Gs), 3
    for p in ob.data.polygons:
        v = np.array(p.vertices)
        if p.material_index != MAIL:
            continue
        if v.max() < n:
            U = flat[bool(side(C, B[v].mean(0)[None])[0] > 0)][v]
        elif off <= v.min() and v.max() < off + sleeve.cl.n:
            a = ang[v - off]
            a = np.where((a < 0) & (np.ptp(a) > math.pi), a + 2 * math.pi, a)
            U = np.stack([a / (2 * math.pi) * tiles * TILE, np.abs(Gs[v - off, 0])], 1)
        else:
            continue
        for lp, u in zip(p.loop_indices, U):
            uv[lp].uv = u


# ------------------------------------------------------------------ cuts

def leg_cut(a, h, bt, hw, us, S):
    """bf.leg_sdf with an edge that comes level at the side (u = us): its own runs on climbing and made a spike at the waist."""
    gus, cur = (lerp(x, y, bt) for x, y in (S["gus"], S["curve"]))
    gus = np.clip(gus + np.maximum(h, 0) * lerp(*S["taper"], bt), 0.01, us - 0.05)

    def edge(u):
        return S["side"] * np.sin(0.5 * math.pi * np.clip((u - gus) / (us - gus), 0, 1) ** cur)
    u, eps = a / hw, 0.001
    e0 = edge(u)
    slope = (edge(u + eps / hw) - e0) / eps
    at = gus + (us - gus) * (2 / math.pi * np.arcsin(np.clip(h / S["side"], 0, 1))) ** (1 / cur)
    return np.where((u <= gus) & (h > 0), np.minimum(h, (at - u) * hw), (h - e0) / np.sqrt(1 + slope ** 2))


def waist_u(C, skin):
    """Half width of the body where the leg line comes level, in hip half widths."""
    P = skin.P0[skin.used][skin.warm[skin.used] < 0.2]
    return 0.97 * np.abs(P[np.abs(P[:, 2] - C.M["crotch"] - CUT["leg"]["side"]) < 0.006, 0]).max() / C.M["hipw"]


def side(C, G):
    """> 0 behind the side seam (a straight line from hip to armpit: C.side's follows the bust and broke off under the arm)."""
    return G[:, 1] - np.interp(G[:, 2], (C.B["Hips"][2], C.B["UpperArm"][2]), (C.B["Hips"][1], C.B["UpperArm"][1]))


def torso(C, P):
    """|x|, height over the crotch (m), 0 front .. 1 back."""
    return np.abs(P[:, 0]), P[:, 2] - C.M["crotch"], sst(-bf.BACK_SPAN, bf.BACK_SPAN, P[:, 1] + C.M["hipf"])


def v_half(C, h):
    """The V's half width h metres over the crotch (0 under its foot)."""
    v0, vw, vp = CUT["v"]
    foot = C.M["nipH"] + v0
    return vw * np.clip((h - foot) / (C.M["neck"] - foot), 0, 1.2) ** vp


def cut_body(C, S=CUT, grow=0.0):
    """High-cut sleeveless body: leg openings, deep V, back open down to the loins. grow: that much (m) smaller all round."""
    M = C.M

    def d(P, w):
        a, h, bt = torso(C, P)
        foot = M["nipH"] + S["v"][0]
        front = np.where(h > foot, a - v_half(C, h), np.hypot(a, h - foot))
        hb, bw, p = S["back"]
        e = np.clip((M["nipH"] + 0.02 - h) / (M["nipH"] + 0.02 - hb), 0, None)
        back = (((a / bw) ** p + e ** p) ** (1 / p) - 1) * bw
        dd = np.minimum(lerp(front, back, bt), leg_cut(a, h, bt, M["hipw"], C.us, S["leg"]))
        return cl.no_limbs(np.minimum(dd, (0.4 - w("Neck")) * 0.06) - grow, w, S["arm"])
    return d


def cut_under(C):
    """Triangle cups with their band and straps, and a thong; always inside the mail's openings."""
    inside, M = cut_body(C, grow=0.003), C.M

    def d(P, w):
        a, h, bt = torso(C, P)
        dh, ds = h - M["nipH"], a - M["nipS"] + 0.10 * np.clip(h - M["nipH"], 0, 1)
        half = 0.046 * np.clip((0.070 - dh) / 0.095, 0.0, 1.15) ** 0.85        # a triangle with a round foot
        band = 0.0045 - np.abs(dh + 0.043)
        cup = np.maximum(np.minimum(half - np.abs(ds), dh + 0.046), np.minimum(0.0045 - np.abs(ds), dh - 0.03))
        top = np.maximum(band, np.where(bt < 0.5, cup, -0.05))
        waist = lerp(0.125 - 0.012 * np.exp(-(a / 0.06) ** 2), 0.150, bt)
        thong = np.minimum(bf.leg_sdf(a, h, bt, M["hipw"], THONG), waist - h)
        return np.minimum(np.maximum(top, thong), inside(P, w))
    return d


def cut_sleeve(C):
    return lambda P, w: np.minimum((w("arm") - CUT["arm"] + 0.12) * 0.05, C.B["LowerArm"][0] - CUT["sleeve"] - np.abs(P[:, 0]))


def cut_strap(C, z, wide, reach, back):
    """A strap across an opening at height z (m), out to |x| = reach."""
    def d(P, w):
        a, _, bt = torso(C, P)
        return np.minimum(np.minimum(wide / 2 - np.abs(P[:, 2] - z), reach - a), np.where((bt > 0.5) == back, 0.05, -0.05))
    return d


# ------------------------------------------------------------------ the pieces

class Body(cj.Even):
    """The foot of the neckline spans the cleavage in every body shape: it keeps its form of the basis and goes with the edge
    beside it (the skin it is mixed from goes down between the breasts and curled it into a lump)."""
    vfoot = None

    def shape(self, P, NP):
        if P is self.skin.P0 and self.base is not None:
            return super().shape(P, NP)
        G, wall = super().shape(P, NP)
        c = self.cl
        if self.vfoot is None:
            B = bf.mix(c.S, self.skin.P0, c.n)
            zone = c.border & (B[:, 1] < -0.02) & (np.abs(B[:, 2] - c.M["crotch"] - c.M["nipH"] - 0.05) < 0.06)
            x = np.abs(B[:, 0])
            self.vfoot, self.vref = np.where(zone & (x < 0.040))[0], np.where(zone & (x >= 0.040) & (x < 0.054))[0]
            assert len(self.vfoot) > 5 and len(self.vref) > 3
        if P is self.skin.P0:
            return G, wall
        f, q, B = self.vfoot, self.vref, self.base[0]
        D = np.zeros_like(G)
        k = (np.abs(G[q, 0]) / np.abs(B[q, 0])).mean()
        D[f] = np.stack([B[f, 0] * k, *(B[f, 1:] + (G[q, 1:] - B[q, 1:]).mean(0)).T], 1) - G[f]
        fixed = c.border.copy()
        for _ in range(25):
            mean = np.stack([np.bincount(c.ei, D[c.ej, j], c.n) for j in range(3)], 1) / c.deg[:, None]
            D[~fixed] = mean[~fixed]
        bf.EASE, bf.FACE_EASE = self.ease, self.ease * 0.7
        G = c.out_of_skin(G + D, P, None, sub=np.where(np.abs(D).sum(1) > 1e-4)[0])
        wall = wall + D[self.bidx]
        self.last = (G, bf.vnormals(G, c.T))
        return G, wall


class Strap(cj.Even):
    """A strap with straight edges: each of its two long edges at one height in every body shape."""
    edges = None

    def shape(self, P, NP):
        if P is self.skin.P0 and self.base is not None:
            return super().shape(P, NP)
        G, wall = super().shape(P, NP)
        c = self.cl
        if self.edges is None:
            B = bf.mix(c.S, self.skin.P0, c.n)
            z, a = B[:, 2], np.abs(B[:, 0])
            lo, hi, inn = z[c.border].min(), z[c.border].max(), a < a.max() - 0.002
            self.edges = [np.where(c.border & inn & (z < lo + 0.004))[0], np.where(c.border & inn & (z > hi - 0.004))[0]]
            self.lohi = lo, hi
        z0 = np.mean([G[e, 2].mean() for e in self.edges])
        D = np.zeros_like(G)
        for e, h in zip(self.edges, self.lohi):
            D[e, 2] = z0 + h - sum(self.lohi) / 2 - G[e, 2]
            D[e, 1] = np.polyval(np.polyfit(G[e, 0] ** 2, G[e, 1], 2), G[e, 0] ** 2) - G[e, 1]
        for _ in range(20):
            mean = np.stack([np.bincount(c.ei, D[c.ej, j], c.n) for j in range(3)], 1) / c.deg[:, None]
            D[~c.border] = mean[~c.border]
        G = G + D
        wall = wall + D[self.bidx]
        self.last = (G, bf.vnormals(G, c.T))
        if P is self.skin.P0:
            self.base = (*self.last, wall)
        return G, wall


def seams(D, C, n=70):
    """Thin straight seams down the sides and over the shoulders (where the front's and the back's rings meet)."""
    ya, yb = C.B["Hips"][1], C.B["UpperArm"][1]
    za, zb = C.B["Hips"][2], C.B["UpperArm"][2]
    for sx in (-1, 1):
        paths = [[((sx * 0.02, float(np.interp(z, (za, zb), (ya, yb))), z), (sx, 0, 0)) for z in np.linspace(C.M["crotch"] + 0.12, zb - 0.01, n)],
                 [((sx * x, yb, zb - 0.02), (0, 0, 1)) for x in np.linspace(0.05, 0.15, 24)]]
        for path in paths:
            run = []
            for o, d in path:
                loc, _, fi, _ = D.bvh.ray_cast(Vector(o), Vector(d), 0.25)
                if loc is None:
                    if run:
                        break
                    continue
                tri = D.L.cl.T[fi]
                run.append(len(D.tri))
                D.tri.append(tri)
                D.bary.append(bf.bary_of(D.G0, tri, np.array(loc)))
                D.pv.append(0), D.nx.append(0)
            for k, i in enumerate(run):
                D.pv[i], D.nx[i] = run[max(k - 1, 0)], run[min(k + 1, len(run) - 1)]
            if len(run) > 3:
                D.strap(run, False, 0.0035, STEEL, t=0.0012)
    return D


def own_depths(layers, V, S, N):
    """How far (m) each vertex of the layers (the piece's first ones, in order) stands over the skin it was cut from: where the arm lies on
    the chest the two skins pass through each other and the nearest one is not the one the mail is on."""
    out, off = [], 0
    for L in layers:
        Nq = bf.mix(L.cl.S, N, L.cl.n)
        Nq /= np.maximum(np.linalg.norm(Nq, axis=1), 1e-12)[:, None]
        out.append(((V[off:off + L.cl.n] - bf.mix(L.cl.S, S, L.cl.n)) * Nq).sum(1))
        off += L.cl.n + len(L.bidx)
    return out


def depths(Q, S, T, N):
    bvh, out = tree(S, T), np.zeros(len(Q))
    for k, q in enumerate(Q):
        loc, _, f, _ = bvh.find_nearest(Vector(q))
        out[k] = (Vector(q) - loc) @ Vector(N[T[f]].sum(0)).normalized()
    return out


def clear_poses(C, body, rig, skin, layers):
    """The normal offset of the mail raised where a pose put it under its own skin (PUSH at most)."""
    NP, P = bf.vnormals(skin.P0, skin.T), go.poses()
    tmp = cj.piece("malla_tmp", "malla", body, rig, skin, layers, [], False)
    worst = [np.zeros(L.cl.n) for L in layers]
    for name in ("abajo", "guardia", "correr", "sentada"):
        pg.reset_pose(rig)
        P[name](rig, 1.0)
        bpy.context.view_layer.update()
        S = posed(body)[0]
        for d, w in zip(own_depths(layers, posed(tmp)[0], S, bf.vnormals(S, skin.T)), worst):
            np.maximum(w, 0.0008 - d, out=w)
    pg.reset_pose(rig)
    bpy.data.objects.remove(tmp)
    for L, w in zip(layers, worst):
        c, w0 = L.cl, np.minimum(w, PUSH)
        w = w0.copy()
        for _ in range(8):
            w = np.maximum(w0, 0.5 * w + 0.5 * np.bincount(c.ei, w[c.ej], c.n) / c.deg)
        print("DESPEGUE: %d de %d vertices, hasta %.1f mm" % ((w0 > 0).sum(), c.n, 1000 * w.max()))
        L.off = L.off + w
        L.base = None
        L.shape(skin.P0, NP)


def build(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    def hug(G):     # lower by the openings, so that the piping lies on the skin
        d = cut_body(C)(G, lambda k: np.zeros(len(G)))
        return -0.0020 * (1 - sst(0.002, 0.016, d))
    even, cj.Even = cj.Even, Body
    mail = cj.layer(skin, C, cut_body(C), EASE, NP, torso=True, split=False, trim=0, mats=(MAIL, LEATHER), extra=hug)
    cj.Even = even
    sl = cj.layer(skin, C, cut_sleeve(C), EASE_SLEEVE, NP, trim=0, mats=(MAIL, LEATHER))
    cj.mats = mats
    clear_poses(C, body, rig, skin, [mail, sl])
    hb, hf = C.M["nipH"] + 0.030, C.M["nipH"] + 0.105        # the straps that hold the open back and the V together
    ends = {True: CUT["back"][1], False: float(v_half(C, np.array(hf)))}
    cj.Even = Strap
    straps = {b: cj.layer(skin, C, cut_strap(C, C.M["crotch"] + h, wide, ends[b] + 0.015, b), EASE_STRAP, NP, torso=True, trim=0, mats=(LEATHER, LEATHER))
              for b, h, wide in ((True, hb, 0.026), (False, hf, 0.018))}
    cj.Even = even
    D = [cj.edging(mail, 0.0085, LEATHER, t=0.0014), seams(cl.Deco(mail), C)]
    hem = sl.cl.hem_edges       # (the sleeve's other end lies under the armhole's piping)
    sl.cl.hem_edges = [e for e in hem if abs(sl.base[0][e[0], 0]) > C.B["LowerArm"][0] - CUT["sleeve"] - 0.02]
    D.append(cj.edging(sl, 0.0100, LEATHER, t=0.0022))
    sl.cl.hem_edges = hem
    for b, h in ((True, hb), (False, hf)):
        Dk, at = cl.Deco(straps[b]), math.pi if b else 0.0
        run = cj.trace(Dk, C, [(at + q, h / C.M["nipH"]) for q in np.linspace(-0.05, 0.05, 3)])
        if b:
            Dk.buckle(run[1], 0.026, 0.032, STEEL)
        else:       # the brooch that joins the two halves of the V
            go.lathe(Dk, run[1], ((0.0140, -0.0006), (0.0140, 0.0026), (0.0120, 0.0042), (0.0102, 0.0022), (0.0090, 0.0022), (0.0070, 0.0058), (0.0040, 0.0078), (0.0010, 0.0084)), STEEL, 28)
        for sx in (-1, 1):
            r = Dk.ring((sx * (ends[b] + 0.006), -C.M["hipf"], C.M["crotch"] + h), (0, 0, 1), at - 0.02, at + 0.02, 3)
            if r:
                Dk.stud(r[0][0][1], 0.0038, 0.0024, STEEL)
        D.append(Dk)
    ob = cj.piece("malla_body_f", "malla", body, rig, skin, [mail, sl, straps[True], straps[False]], D, keys)
    kb, Pm = body.data.shape_keys.key_blocks, skin.P0.copy()
    for b in (35, 70):
        for k, x in cl.BAR[b].items():
            Pm += 0.5 * x * (np.array([v.co for v in kb[k].data]) - skin.P0)
    mail_uv(ob, C, mail, sl, mail.cl.n + len(mail.bidx), mail.shape(Pm, bf.vnormals(Pm, skin.T))[0])
    mail.shape(skin.P0, NP)
    un = cj.layer(skin, C, cut_under(C), EASE_UNDER, NP, trim=0, mats=(SATIN, SATIN))
    C.layers = [mail, sl]
    return [ob, cj.piece("malla_ropa_f", "malla", body, rig, skin, [un], [], keys)]


def posed(ob):
    eo = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = eo.to_mesh()
    me.calc_loop_triangles()
    V, T = np.array([v.co for v in me.vertices]), np.array([t.vertices for t in me.loop_triangles])
    m = np.array([t.material_index for t in me.loop_triangles])
    eo.to_mesh_clear()
    return V, T, m


def tree(V, T):
    return BVHTree.FromPolygons([tuple(p) for p in V], [tuple(map(int, t)) for t in T])


def measure(body, rig, skin, obs, layers=()):
    """Signed distance (mm) of the mail's vertices and triangle middles to the skin, and how much skin the opaque cloth leaves bare
    within 22 mm of each nipple and on the pubis (both have to be 0). layers: those of obs[0], for the depth under their own skin."""
    P, M = go.poses(), bf.metrics(skin, rig)
    u = skin.used[skin.warm[skin.used] < 0.3]
    X = skin.P0[u]
    spots = [u[(np.hypot(X[:, 0] - s * M["nipS"], X[:, 2] - M["crotch"] - M["nipH"]) < 0.022) & (X[:, 1] < 0)] for s in (-1, 1)]
    spots.append(u[(np.abs(X[:, 0]) < 0.018) & (np.abs(X[:, 2] - M["crotch"] - 0.030) < 0.032) & (X[:, 1] < -0.02)])
    for bar in (0, 70, 100):
        cl.set_keys([body] + obs, cl.BAR[bar])
        for name in ("abajo", "arriba", "guardia", "correr", "sentada"):
            pg.reset_pose(rig)
            P[name](rig, 1.0)
            bpy.context.view_layer.update()
            S = posed(body)[0]
            N = bf.vnormals(S, skin.T)
            V, T, m = posed(obs[0])
            cloth = tree(*posed(obs[1])[:2])
            Tm = T[m == MAIL]
            own = 1000 * np.concatenate(own_depths(layers, V, S, N) or [np.zeros(1)])
            if (own < -1).any():
                G0 = np.vstack([L.base[0] for L in layers])[own < -1]
                print("  bajo su piel (%s): |x| %.3f..%.3f z %.3f..%.3f" % (name, np.abs(G0[:, 0]).min(), np.abs(G0[:, 0]).max(), G0[:, 2].min(), G0[:, 2].max()))
            dist = 1000 * depths(np.vstack([V[np.unique(Tm)], V[Tm].mean(1)]), S, skin.T, N)
            bare = [sum(cloth.ray_cast(Vector(S[i] - N[i] * 0.0005), Vector(N[i]), 0.02)[0] is None for i in g) for g in spots]
            print("MEDIDA busto %3d %-8s bajo su piel >1 mm: %d (peor %.1f) | bajo la piel >1 mm: %d de %d (peor %.1f) | afuera 50/99/max %.1f/%.1f/%.1f mm | sin tela: pezones %d %d de %d, pubis %d de %d" % (
                bar, name, (own < -1).sum(), -min(own.min(), 0), (dist < -1).sum(), len(dist), -min(dist.min(), 0), np.median(dist), np.percentile(dist, 99), dist.max(),
                bare[0], bare[1], len(spots[0]), bare[2], len(spots[2])))
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def old_mail(rig):
    """The mail under the game's Plates, without the plates."""
    with bpy.data.libraries.load(OLD_KIT) as (src, dst):
        dst.objects = [n for n in src.objects if n == "placas_pecho_f_caballero"]
    ob = dst.objects[0]
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    next(m for m in ob.modifiers if m.type == "ARMATURE").object = rig
    keep = {i for i, m in enumerate(ob.data.materials) if m and m.name.startswith("placas_malla")}
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index not in keep], context="FACES")
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def shots(body, rig, obs, which, px):
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = round(px / 420 * 100)
    for lamp in ("sol", "relleno"):       # (the skin burnt out to white and the rings lost their contrast)
        bpy.data.objects[lamp].data.energy *= 0.50
    bpy.context.scene.view_settings.exposure = -0.55
    P, H, old = go.poses(), 1.70, old_mail(rig)
    wig = cj.Wig(body, rig, "media_melena")
    wig.wear(None, [], "suelto")

    def shot(name, worn, pose, rz, pivot=0.52, ortho=1.12, bar=35):
        if which and name not in which:
            return
        for o in obs + [old]:
            o.hide_render = o not in worn
        cl.set_keys([body] + worn, cl.BAR[bar] if worn[0].data.shape_keys else {})
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        ap.tile(rig, rz, "", os.path.join(TILES, name + ".png"), pivot * H, ortho * H)
    shot("ahora_frente", [old], "abajo", 0), shot("ahora_espalda", [old], "abajo", 180)
    bf.hide_under(body)
    shot("frente", obs, "abajo", 0), shot("espalda", obs, "abajo", 180), shot("34", obs, "abajo", 35), shot("arriba", obs, "arriba", 20, 0.56, 1.25)
    shot("c_escote", obs, "abajo", 15, 0.75, 0.28), shot("c_pierna", obs, "abajo", 35, 0.55, 0.26), shot("c_espalda", obs, "abajo", 180, 0.72, 0.34)
    shot("c_manga", obs, "abajo", -60, 0.73, 0.26), shot("c_anillos", obs, "abajo", 10, 0.62, 0.14)
    shot("c_costado", obs, "arriba", 90, 0.585, 0.36), shot("c_cadera34", obs, "abajo", 145, 0.545, 0.28), shot("c_cadera", obs, "abajo", 180, 0.545, 0.28)
    for b in (0, 70, 100):
        shot("b%d" % b, obs, "abajo", 25, 0.69, 0.46, bar=b)
    shot("b100_perfil", obs, "abajo", 90, 0.69, 0.46, bar=100), shot("b100_frente", obs, "abajo", 0, 0.74, 0.28, bar=100)
    shot("b100_arriba", obs, "arriba", 0, 0.69, 0.60, bar=100)


def main(args):
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 1400)
    cl.RARITY, bf.LIFT_Z = "Raro", (0.005, 0.050)        # (the mail spans the cleft down to the crotch)
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects[n] for n in ("malla_body_f", "malla_ropa_f")]
        return measure(body, rig, bf.Skin(body), obs) if "solomedir" in args else shots(body, rig, obs, which, px)
    body, rig = pg.open_sex("f")
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    keys = False if "nokeys" in args else sorted({k for b in (0, 35, 70, 100) for k in cl.BAR[b]} | {"Bust_Max"})
    C.us = waist_u(C, skin)
    obs = build(C, body, rig, skin, keys)
    if keys:
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
        measure(body, rig, skin, obs, C.layers)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
