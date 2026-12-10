"""The two hand-made light leather sets of the woman, on cuero_ligero's machinery (Layer, Deco, assemble):
"de la Zarza" (Raro: assassin, thorns) and "del Halcon de Alba" (Epico: archer, feathers).

    blender --background --factory-startup --python cuero_ligero.py -- f raro zarza [quick|nokeys] [nosheet] [chest arms legs feet head]
    blender --background --factory-startup --python cuero_ligero.py -- f epico halcon ...
    ... -- f raro zarza solohoja | solomedir | export      (on the saved kit)

Each set: chest, gloves, legs, boots and a hood (head piece, its own object). Cloth under the leather is more skin
Layers (shirt, sleeves, leggings); what hangs (coat tail, skirt, feather tails) is a one-layer grid hung from the belt
(Free + sheet): weights Hips -> own thigh, vertex colour `libre` for Unity Cloth (book 19). The hood with its shoulder cape,
the hair rule under it and the face's shade are capucha_ligera.py.
Out: salida/Armaduras/cuero_ligero_f_<set>.blend, tiles in _tiles_cuero_ligero/<set>_*.png.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

import adornos
import capucha_ligera as ch
import cuero_ligero as cl
import malla_ligera as ml

bf, pp, ap, pg, fp, at = cl.bf, cl.pp, cl.ap, cl.pg, cl.fp, cl.at
Layer, Deco, lerp = cl.Layer, cl.Deco, cl.lerp

SETS = {"zarza": "Raro", "halcon": "Epico"}
# material slots of every piece: 0 leather, 1 trim (the accent), 2 metal, 3 second leather, 4 cloth, 5 second cloth, 6 gem
LINEN = dict(src="rough_linen", rep=5.0, nor=3.0, mix=0.8, grain=6.0, rough=(0.60, 0.95))   # 3 per m, grain 2.5: flat (plasticine)
VELVET = dict(src="velour_velvet", rep=4.0, nor=2.4, mix=0.7, grain=5.0, rough=(0.80, 1.0))
PALETTE = {
    "zarza": dict(leather=(0.10, 0.09, 0.085), trim=(0.36, 0.05, 0.08), trim_metal=False, metal=adornos.SILVER,
                  leather2=(0.20, 0.18, 0.18), cloth=(0.25, 0.25, 0.28), cloth2=(0.40, 0.06, 0.10), fabric2=LINEN, gem=None,
                  hood=(0.115, 0.11, 0.125), lining=(0.20, 0.045, 0.065), trim_w=0.006),
    "halcon": dict(leather=(0.62, 0.42, 0.20), trim=adornos.GOLD, trim_metal=True, metal=adornos.GOLD,
                   leather2=(0.42, 0.26, 0.13), cloth=(0.78, 0.72, 0.60), cloth2=(0.06, 0.12, 0.36), fabric2=VELVET,
                   gem=(0.10, 0.85, 0.80), hood=None, lining=(0.035, 0.07, 0.22), trim_w=0.0035),     # hood None: the second cloth; thin fillets of gold
}
HAIR = ["media_melena"]     # hairstyle of the shots (pelo=<style>)
STYLES = ("media_melena", "lacio_largo", "alborotado", "coletas", "trenzas")     # the hairstyles tried under the hood
TRIM = [0.006]              # m: trim band of the set being built (PALETTE trim_w)
GEM_GLOW = 2.0              # emission strength of the gem (its colour)
SHAFT = 0.0048              # m half width of a tail feather's shaft at its fullest
EASE_SHIRT = 0.0022         # m cloth over the skin (shirt body, leggings)
EASE_SLEEVE = 0.0024        # sleeves, under the shirt's armhole
EASE_CORSET = 0.0036        # leather over the shirt
CORSET_LIFT = 0.0033        # m more along the normal: on the bridges (cleavage, spine) both sheets lie on the same hull and
                            # the shirt showed through the corset's back
# UNDER_BOT, and `front` of each shirt: bust heights where the cloth under a corset ends, just under the corset's top edge (at
# bust 100 a lower front edge lay on the cups and came through them as a crease once the mesh was lightened)
UNDER_BOT = 0.97            # bust heights: the cloth under a corset ends just under the corset's top edge (down to the
                            # waist it came through the corset's flank as pale ragged streaks, arms down and walking)
SINK_IN = 0.0008           # m the inner edge of a piping sinks in the leather
UNFOLD = (0.55, 2)
EVEN, EVEN_MAX = 200, 0.012   # rounds and most m an edge line moves to run even (Even)
TOOTH_SMOOTH = 2            # bf.BORDER_SMOOTH for toothed edges (12 rounded the thorns into waves)
SHIRT_ARM = 0.66            # the shirt runs this far onto the arm (a point of skin showed in the armpit, hood down)
SLEEVE_ARM = 0.30           # arm share of the skin where the sleeve starts, inside the armhole
CREASE = (0.028, 0.0042)    # m: pitch and depth of the ring folds of cloth round a joint
EASE_GLOVE = 0.0046         # gloves over the sleeves
EASE_PLATE = 0.0085         # second leather over a glove or a boot (bracer plate, cuffs)
EASE_PAD = 0.0062           # thigh pad over the leggings
BELT_H, BELT_W = 0.085, 0.030   # m over the crotch, width: the belt everything hangs from
BELT_T = 0.0040             # m thickness of the archer's belt
OVER_BELT = 0.0022          # m thicker: a strap that crosses another one
REACH = 0.45                # m: rays from this far toward an axis
HANG_CLOSE = 0.10           # m per m a hanging sheet may close in under the widest section above
HIP_RAMP = (0.02, 0.14)     # m under the hip joint: a sheet goes from the hips' weights to its thigh's
FOLLOW = (0.9, 0.8)         # thigh share at the hem, front and back (book 13, faldon)
CENTRE = 0.35               # rad from the front and back centres where the thigh share fades to 0 (Hips)


def tooth(u, shape):
    """0..1 edge profile along u (one tooth per unit), 1 at the tip: pico (thorn: sharp tip and notch), pluma (feather:
    round tip, sharp notch)."""
    f = np.mod(u, 1.0)
    return 1 - np.abs(2 * f - 1) ** (1.0 if shape == "pico" else 1.25)     # (|sin|: the feathers read as waves)


def one_side(d, P, side):
    return d if not side else np.where(P[:, 0] * side > 0, d, -0.05)


def arm_ang(C, P):
    E = C.B["LowerArm"]
    return np.arctan2(P[:, 1] - E[1], P[:, 2] - E[2])       # T pose: 0 on top (the outer side, arms down), + to the back


def leg_ang(C, P):
    F, U = C.B["Foot"], C.B["UpperLeg"]
    u = np.clip((P[:, 2] - F[2]) / (U[2] - F[2]), 0, 1)
    return np.arctan2(np.abs(P[:, 0]) - lerp(F[0], U[0], u), -(P[:, 1] - lerp(F[1], U[1], u)))   # 0 front, + outside


# ------------------------------------------------------------------ cuts (> 0 inside, metres)

def cut_shirt(C, S):
    """Fitted cloth body: from bot (bust heights) up to a collar `collar` m over the neck's base, armholes by weight."""
    def d(P, w):
        _, h, bt = C.torso(P)
        return cl.no_limbs(np.minimum((h - lerp(S["front"], S["bot"], bt)) * C.M["nipH"], C.B["Neck"][2] + S["collar"] - P[:, 2]), w, SHIRT_ARM)
    return d


def cut_sleeve(C, S):
    """Sleeves from inside the armhole down to s1 = (left, right) of the forearm: under a glove only as far as it shows."""
    def d(P, w):
        E, H = C.B["LowerArm"], C.B["Hand"]
        s = (np.abs(P[:, 0]) - E[0]) / (H[0] - E[0])
        s1 = np.where(P[:, 0] > 0, *S["s1"])     # (left, right)
        return np.minimum((w("arm") - S.get("arm", 0.35)) * 0.05, (s1 - s) * (H[0] - E[0]))
    return d


def cut_arm(C, S):
    """Glove or forearm band on one side: from s0 of the forearm (< 0: over the elbow), its edge cut in teeth
    zig = (teeth round the arm, depth m, shape); to s1 or on over the hand."""
    def d(P, w):
        E, H = C.B["LowerArm"], C.B["Hand"]
        L = H[0] - E[0]
        s = (np.abs(P[:, 0]) - E[0]) / L
        s0 = S["s0"]
        if S.get("zig"):
            n, amp, shape = S["zig"]
            s0 = s0 + amp / L * (1 - tooth(arm_ang(C, P) * n / (2 * math.pi), shape))
        dd = (s - s0) * L
        if "s1" in S:
            dd = np.minimum(dd, (S["s1"] - s) * L)
        elif not S.get("fingers", True):
            dd = np.minimum(dd, (0.5 - w("finger")) * 0.05)
        return one_side(np.minimum(dd, (w("arm") - 0.5) * 0.05), P, S.get("side", 0))
    return d


def cut_legband(C, S):
    """Band round the leg from z0 to z1 (m from the floor); zig0 / zig1 = (teeth, depth, shape): teeth on the bottom
    edge pointing down, on the top edge pointing up."""
    def d(P, w):
        a = leg_ang(C, P) / (2 * math.pi)
        z0, z1 = S["z0"], S["z1"]
        if S.get("zig0"):
            z0 = z0 + S["zig0"][1] * (1 - tooth(a * S["zig0"][0], S["zig0"][2]))
        if S.get("zig1"):
            z1 = z1 - S["zig1"][1] * (1 - tooth(a * S["zig1"][0], S["zig1"][2]))
        dd = np.minimum(np.minimum(z1 - P[:, 2], P[:, 2] - z0), (w("leg") - 0.5) * 0.06)
        return one_side(dd, P, S.get("side", 0))
    return d


def cut_lame(C, S):
    """One lame of a layered shoulder piece: the skin over the shoulder inside a ball r, on down the arm for `len`,
    ending in teeth (zig), over `drop` under the joint (the top half in the T pose = the outer side, arms down)."""
    def d(P, w):
        c = C.B["UpperArm"] + np.array((0.012, 0.0, 0.004))
        Q = np.abs(P[:, :1]) * (1, 0, 0) + P * (0, 1, 1)
        n, amp, shape = S["zig"]
        xe = c[0] + S["len"] - amp * (1 - tooth(np.arctan2(Q[:, 1] - c[1], Q[:, 2] - c[2]) * n / (2 * math.pi) + 0.5, shape))
        dd = np.minimum(np.where(Q[:, 0] < c[0], S["r"] - np.linalg.norm(Q - c, axis=1), 0.05), xe - Q[:, 0])
        dd = np.minimum(dd, Q[:, 2] - (c[2] - S["drop"]))
        return one_side(np.minimum(dd, (0.3 - w("Head")) * 0.06), P, S["side"])
    return d


# ------------------------------------------------------------------ free geometry: hanging sheets, the hood's dome

class Free:
    """Geometry of its own inside a piece, duck-typed as a cl.Deco for cl.assemble. ride: every vertex moves with the
    nearest point of its layer (translation only: with the anchor's frame a hem 8 cm away wobbled on the body keys).
    W: weights (n x skin groups), or a function of the anchors' skin weights. free: `libre` per vertex."""

    def __init__(self, layer, V, faces, W=None, ride=True, free=None):
        self.L, self.V, self.W, self.free, self.shell = layer, np.asarray(V, float), W, free, None
        self.v = [0] * len(self.V)
        self.f = [(tuple(q), m, tuple(q), True) for q, m in faces]
        self.tri = None
        if ride:
            G0, T = layer.base[0], layer.cl.T
            bvh = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T])
            hit = [bvh.find_nearest(Vector(p)) for p in self.V]
            self.tri = np.array([T[k] for _, _, k, _ in hit])
            self.bary = np.array([bf.bary_of(G0, t, np.array(loc)) for t, (loc, _, _, _) in zip(self.tri, hit)])
            self.p0 = (G0[self.tri] * self.bary[:, :, None]).sum(1)

    def place(self):
        if self.tri is None:
            return self.V
        if self.shell:
            return self.V + self.shell(self.L.shaped, self.L.last[0])
        return self.V + (self.L.last[0][self.tri] * self.bary[:, :, None]).sum(1) - self.p0

    def weights(self, Wl):
        if self.tri is None:
            return self.W
        A = (Wl[self.tri] * self.bary[:, :, None]).sum(1)
        return self.W(A) if self.W else A


def hang_map(C, skin, top, bottom, under, nt=180, dz=0.01, P=None, G=None):
    """Radius of the hanging shell round the hips' axis by height and angle (0 front, + to her left): the outermost
    skin or layer `under` it (its bridges stand over the skin: it came through the sheet under the belt), never closing in under a wider section by more than HANG_CLOSE."""
    P, G = (skin.P0, under.base[0]) if P is None else (P, G)
    bvh = BVHTree.FromPolygons([tuple(p) for p in P] + [tuple(p) for p in G],
                               [tuple(t) for t in skin.T] + [tuple(int(v) + len(skin.P0) for v in t) for t in under.cl.T])
    ax = np.array((0.0, -C.M["hipf"]))
    zs = np.arange(top, bottom - dz, -dz)
    ts = np.linspace(-math.pi, math.pi, nt, endpoint=False)
    R = np.zeros((len(zs), nt))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            dv = Vector((math.sin(t), -math.cos(t), 0.0))
            hit = bvh.ray_cast(Vector((ax[0], ax[1], z)) + dv * REACH, -dv, REACH)
            R[i, j] = REACH - hit[3] if hit[0] is not None else 0.0
        if i:
            R[i] = np.maximum(R[i], R[i - 1] - HANG_CLOSE * dz)
        for _ in range(14):      # no dents between the legs or at the cleft
            R[i] = np.maximum(R[i], (np.roll(R[i], 1) + np.roll(R[i], -1)) / 2)
    return ax, zs, ts, R


def sheet(C, skin, layer, hm, S):
    """A one-layer hanging grid under the belt. S: span(v) -> (t0, t1), top z, hem(t) -> z, nu, nv, ease (top, body),
    flare m/m, folds (waves, depth), mats (cloth, band), band (rows of the hem, columns of the open edges), bottom (the map's; over
    an Even layer: follow the taut shell in the body keys)."""
    ax, zs, ts, R = hm
    nu, nv = S["nu"], S["nv"]
    V, free, T_ = np.zeros((nv, nu, 3)), np.zeros((nv, nu)), np.zeros((nv, nu))
    for j in range(nv):
        v = j / (nv - 1)
        t0, t1 = S["span"](v)
        for i, t in enumerate(np.linspace(t0, t1, nu)):
            tb = np.linspace(*S["span"](1.0), nu)[i]     # the hem's teeth are laid out on the hem's own angles
            z = S["top"] - v * (S["top"] - S["hem"](tb))
            tt = (t + math.pi) % (2 * math.pi) - math.pi
            r = np.interp(tt, ts, R[np.argmin(np.abs(zs - z))], period=2 * math.pi)
            drop = S["top"] - z + S.get("drop0", 0.0)      # drop0: a sheet that starts lower keeps the shell of the one above
            drop = max(drop - S.get("hold", 0.0), 0.0)     # hold: tight for that long (under a crossed strap)
            r += lerp(S["ease"][0], S["ease"][1], bf.smoothstep(0.03, 0.09, drop)) + S["flare"] * drop
            r += S["folds"][1] * bf.smoothstep(0.03, 0.30, drop) * (0.5 + 0.5 * math.sin(S["folds"][0] * t))
            V[j, i] = (ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z)
            free[j, i], T_[j, i] = bf.smoothstep(0.03, 1.0, v), tt
    bj, bi = S.get("band", (2, 0))
    shaft = set()
    if S.get("rachis"):     # the feathers' shafts, fine at the belt, fullest high up, tapering into the point: columns of the sheet
        N = np.cross(np.gradient(V, axis=1), np.gradient(V, axis=0))        # (on their own they flew off it in Unity's Cloth)
        N /= np.maximum(np.linalg.norm(N, axis=2), 1e-9)[:, :, None]
        N *= np.sign((N[:, :, :2] * (V[:, :, :2] - ax)).sum(2))[:, :, None]
        u = np.clip((np.arange(nv) - 1) / (nv - 2), 0, 1)
        w = (SHAFT * (0.16 + 0.84 * bf.smoothstep(0.0, 0.30, u)) * (1 - 0.92 * bf.smoothstep(0.30, 1.0, u)))[:, None]
        cols, fr, tt_ = [], [], []
        for c in range(nu):
            mid = c % S["rachis"] == S["rachis"] // 2
            if mid:
                side = V[:, c + 1] - V[:, c - 1]
                side /= np.maximum(np.linalg.norm(side, axis=1), 1e-9)[:, None]
                shaft |= {len(cols), len(cols) + 1}
            for k in ((-1, 0, 1) if mid else (0,)):
                cols.append(V[:, c] + side * w * k + N[:, c] * (0.0010 + 0.35 * w) * (k == 0) if mid else V[:, c])
                fr.append(free[:, c]), tt_.append(T_[:, c])
        V, free, T_ = np.stack(cols, 1), np.stack(fr, 1), np.stack(tt_, 1)
        nu = len(cols)
    faces = []
    for j in range(nv - 1):
        for i in range(nu - 1):
            edge = j >= nv - 1 - bj or i < bi or i >= nu - 1 - bi
            faces.append(((j * nu + i, (j + 1) * nu + i, (j + 1) * nu + i + 1, j * nu + i + 1),
                          2 if i in shaft else S["mats"][1 if edge else 0]))
    V, T_, free = V.reshape(-1, 3), T_.ravel(), free.ravel()
    g = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    zh = C.B["UpperLeg"][2]
    ramp = bf.smoothstep(HIP_RAMP[0], HIP_RAMP[1], zh - V[:, 2])
    share = (S["follow"](T_) if "follow" in S else lerp(FOLLOW[0], FOLLOW[1], (1 - np.cos(T_)) / 2)) * ramp     # follow: thigh share by angle
    if S.get("closed", True):   # no column follows two thighs: the centres hang from the hips (book 19)
        share = share * bf.smoothstep(0.0, CENTRE, np.minimum(np.abs(T_), math.pi - np.abs(T_)))

    def weights(A):
        W = A * (1 - ramp)[:, None]     # the top lies on the leggings: their weights (all on Hips, the raised thigh came through it)
        W[:, g["Hips"]] += ramp - share
        W[np.arange(len(V)), np.where(T_ > 0, g["LeftUpperLeg"], g["RightUpperLeg"])] += share
        return W
    F = Free(layer, V, faces, W=weights, free=free)
    zi = np.clip((zs[0] - V[:, 2]) / (zs[0] - zs[1]), 0, len(zs) - 1.001)
    ti = (T_ - ts[0]) / (ts[1] - ts[0])
    i0, j0 = zi.astype(int), np.floor(ti).astype(int)
    fi, fj = zi - i0, ti - j0

    def shell(P, G):
        """The body shape moves the sheet as it moves its taut shell: carried by the nearest point of the leggings it creased
        at the cleft of wide hips and big glutes, and they came through it."""
        D = hang_map(C, skin, zs[0], S["bottom"], layer, P=P, G=G)[3] - R
        at = lambda i, j: D[np.minimum(i, len(zs) - 1), j % len(ts)]     # noqa: E731
        d = (at(i0, j0) * (1 - fi) * (1 - fj) + at(i0 + 1, j0) * fi * (1 - fj) + at(i0, j0 + 1) * (1 - fi) * fj + at(i0 + 1, j0 + 1) * fi * fj)
        return np.stack([d * np.sin(T_), -d * np.cos(T_), np.zeros(len(d))], 1)
    F.shell = shell if "bottom" in S else None
    return F


# ------------------------------------------------------------------ assembling a piece

def mats(name):
    p = PALETTE[name]
    L = dict(adornos.LEATHER, **cl.GRAIN)
    pre = "cuero_%s_" % name
    metal = lambda n, col: pp.pbr_mat(pre + n, dict(pp.SOFT["acero_borde"], col=col, grain=3.0, mix=0.35, nor=1.0, rough=(0.30, 0.60), emit=0.32))  # noqa: E731
    cloth = lambda n, col, fab: pp.pbr_mat(pre + n, dict(at.DECOR_BORDE, col=col, emit=0.0, **fab), sheen=0.3)  # noqa: E731
    m = [pp.pbr_mat(pre + "cuero", dict(L, col=p["leather"])),
         metal("ribete", p["trim"]) if p["trim_metal"] else pp.pbr_mat(pre + "ribete", dict(L, col=p["trim"], nor=0.7, grain=2.5, mix=0.4)),
         metal("metal", p["metal"]), pp.pbr_mat(pre + "cuero2", dict(L, col=p["leather2"])),
         cloth("tela", p["cloth"], LINEN), cloth("tela2", p["cloth2"], p["fabric2"])]
    for c in m[4:6]:        # cloth that reads as cloth: fine crinkles on the weave's normal map
        adornos.wrinkle(c)
    if p["gem"]:
        m.append(pp.pbr_mat(pre + "gema", dict(pp.SOFT["acero_borde"], col=p["gem"], metal=0.0, rough=(0.05, 0.25), emit=GEM_GLOW)))
    return m


def piece(name, sset, body, rig, skin, layers, decos, keys):
    ob = cl.assemble(name, body, rig, skin, layers, decos, mats(sset), keys)
    free = np.zeros(len(ob.data.vertices))
    off = len(ob.data.vertices) - sum(len(D.v) for D in decos if D.v)    # from the end: assemble welds the cup's nipple fan
    for D in [D for D in decos if D.v]:
        if getattr(D, "free", None) is not None:
            free[off:off + len(D.v)] = D.free
        off += len(D.v)
    if free.any():      # what Unity Cloth simulates (HeavyArmour.SplitFitted: triangles with a free vertex)
        ca = ob.data.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
        for dd, x in zip(ca.data, free):
            dd.color = (x, x, x, 1.0)
        ob["tela"] = "Cloth"
    return ob


class Even(Layer):
    """A Layer whose edges (openings and material lines: trims, seams) run even: in every body shape each line is low-passed
    along itself (Taubin: no shrinking) and the leather next to it follows. Cut on 1-2 cm skin triangles and pushed about by
    the cloth's shaping they came out wavy, gold like melted metal (round 2). sharp: toothed edges keep their corners."""

    def __init__(self, *a, sharp=False, **kw):
        super().__init__(*a, **kw)
        E, hem = {}, {(min(e), max(e)) for e in self.cl.hem_edges}
        for t, m in zip(self.cl.T, self.mat):
            for k in range(3):
                e = (min(t[k], t[(k + 1) % 3]), max(t[k], t[(k + 1) % 3]))
                E.setdefault(e, set()).add(int(m))
        self.passes, self.on = [], np.zeros(self.cl.n, bool)     # the openings on their own first (a seam that ran into one
        for edges in ([], []) if sharp else ([e for e in E if e in hem], [e for e, m in E.items() if len(m) > 1 and e not in hem]):
            e = np.array(edges).reshape(-1, 2).astype(int)      # left a kink in it), then the lines inside
            deg = np.bincount(e.ravel(), minlength=self.cl.n)
            self.passes.append((np.where((deg == 2) & ~self.on)[0], np.concatenate([e[:, 0], e[:, 1]]), np.concatenate([e[:, 1], e[:, 0]])))
            self.on |= deg > 0

    def shape(self, P, NP):
        self.shaped = P
        if P is self.skin.P0 and self.base is not None:
            return super().shape(P, NP)
        G, wall = super().shape(P, NP)
        if self.on.any():
            n, D = self.cl.n, G.copy()
            for line, li, lj in self.passes:
                for k in range(2 * EVEN):
                    mean = np.stack([np.bincount(li, D[lj, c], n) for c in range(3)], 1) / 2
                    D[line] += (0.5 if k % 2 == 0 else -0.51) * (mean[line] - D[line])
            D -= G
            off = np.linalg.norm(D, axis=1)
            D *= np.minimum(1, EVEN_MAX / np.maximum(off, 1e-9))[:, None]
            for _ in range(10):      # the leather round the lines follows
                mean = np.stack([np.bincount(self.cl.ei, D[self.cl.ej, c], n) for c in range(3)], 1) / self.cl.deg[:, None]
                D[~self.on] = mean[~self.on]
            G = G + D
            wall = wall + D[self.bidx]
            if self.torso and P is not self.skin.P0:        # a fold left hidden under a big bust: the lightened mesh showed it
                bf.EASE, bf.FACE_EASE = self.ease, self.ease * 0.7
                for _ in range(UNFOLD[1]):
                    G = self.cl.unfold(G, P, None, keep=np.where(self.on)[0], dot=UNFOLD[0])
            Nc = bf.vnormals(G, self.cl.T)
            self.last = (G, Nc)
            if P is self.skin.P0:
                self.base = (G, Nc, wall)
        return G, wall


def layer(skin, C, cut, ease, NP, sharp=False, **kw):
    kw.setdefault("trim", TRIM[0])
    if sharp:       # teeth on 7 mm triangles came out round and wobbly
        kw.setdefault("fine", lambda G: np.ones(len(G), bool))
    keep = bf.BORDER_SMOOTH
    bf.BORDER_SMOOTH = TOOTH_SMOOTH if sharp else keep
    L = Even(skin, C.M, cut, ease, sharp=sharp, **kw)
    bf.BORDER_SMOOTH = keep
    L.shape(skin.P0, NP)
    return L


# bridge under the cups (author 2026-12-08: «el corsé aprieta el abdomen, no tiene sentido que se funda con el redondel del
# pecho», option A): on a bust key the leather under the breast is pushed forward only (y), per 1 cm column of rest |x|, out
# to the upper convex hull of the column's profile from the breast's front-most point down to `reach` m under its lowest:
# a straight, taut line from the breast to the ribs. moved: m a leather vertex must move to count as breast; nip: m of nipple
# travel over which it comes in (Bust_35 moves it ~28, Bust_Max 95); side: fades out between these multiples of nipS (further
# out the rest front face is already the flank and the push went 29 mm into the breast); face: torso front by bt; surf: m a
# vertex may sit behind its column's front-most one at rest (the flank behind it was pushed 10-17 cm)
BRIDGE = dict(moved=0.010, reach=0.08, nip=(0.006, 0.020), side=(1.1, 1.3), face=(0.2, 0.3), surf=0.015, bin=0.01)


class Bridge(Even):
    """The corset with its cups: on a bust key the path from the breast's lowest point back into the fold and down the ribs is
    replaced, column by column, by the taut line to where it touches the ribs again (the lower hull seen from the side).
    The vertices keep their order along the path: laid on the line by their basis height between its two ends."""
    C = None

    def shape(self, P, NP):
        G, wall = super().shape(P, NP)
        skin, C, S = self.skin, self.C, BRIDGE
        if P is skin.P0 or C is None or self.base is None:
            return G, wall
        if not hasattr(self, "_nips"):     # the two nipples: the front-most skin vertex of each breast
            m = (skin.warm < 0.5) & (skin.wleg < 0.5) & (skin.P0[:, 2] > 1.15) & (skin.P0[:, 2] < 1.32)
            self._nips = [int(np.flatnonzero(mm)[np.argmin(skin.P0[mm, 1])])
                          for mm in (m & (skin.P0[:, 0] > 0.03) & (skin.P0[:, 0] < 0.12), m & (skin.P0[:, 0] < -0.03) & (skin.P0[:, 0] > -0.12))]
        blend = bf.smoothstep(*S["nip"], float(np.mean(skin.P0[self._nips, 1] - P[self._nips, 1])))
        if blend <= 0:
            return G, wall
        G0 = self.base[0]
        nS = C.M["nipS"]
        a, h, bt = C.torso(G0)
        front = (bt < S["face"][1]) & (a < nS * S["side"][1])     # the torso's front face, not its flanks
        moved = np.linalg.norm(G - G0, axis=1) > S["moved"]
        f, z = -G[:, 1], G[:, 2]
        nb = int(nS * S["side"][1] / S["bin"]) + 2
        surf = np.zeros(len(G), bool)
        hulls = [None] * nb        # per 1 cm column of basis |x|: the front envelope (z, f) from the breast's front-most point down
        for k in range(nb):
            col = np.flatnonzero(front & (np.abs(a - k * S["bin"]) < 0.8 * S["bin"]))
            if not len(col):
                continue
            zb = np.floor(G0[col, 2] / S["bin"]).astype(int)
            zb -= zb.min()
            fmax = np.full(zb.max() + 1, -np.inf)
            np.maximum.at(fmax, zb, -G0[col, 1])
            col = col[-G0[col, 1] > fmax[zb] - S["surf"]]       # on the basis' front surface: the flank behind stays
            surf[col] = True
            br = col[moved[col] & (h[col] > 0.6) & (h[col] < 1.3)]
            if not len(br):
                continue
            zN = z[br[np.argmax(f[br])]]
            reg = col[(z[col] <= zN) & (z[col] >= z[br].min() - S["reach"])]
            hull = []                       # upper hull of (z, f), z ascending: the taut line under the breast
            for i in reg[np.argsort(z[reg])]:
                while len(hull) >= 2 and ((hull[-1][0] - hull[-2][0]) * (f[i] - hull[-2][1]) - (hull[-1][1] - hull[-2][1]) * (z[i] - hull[-2][0])) >= 0:
                    hull.pop()
                hull.append((z[i], f[i]))
            hulls[k] = np.array(hull)

        def envelope(k, zz):
            H = hulls[k] if 0 <= k < nb else None
            if H is None or len(H) < 2:
                return np.full(len(zz), np.nan)
            return np.where((zz >= H[0, 0]) & (zz <= H[-1, 0]), np.interp(zz, H[:, 0], H[:, 1]), np.nan)

        w = blend * surf * (1 - bf.smoothstep(nS * S["side"][0], nS * S["side"][1], a)) * (1 - bf.smoothstep(*S["face"], bt))
        on = np.flatnonzero(w > 1e-3)
        k0 = np.floor(a[on] / S["bin"]).astype(int)
        fr = a[on] / S["bin"] - k0
        e0 = np.array([envelope(k, z[[i]])[0] for k, i in zip(k0, on)])
        e1 = np.array([envelope(k + 1, z[[i]])[0] for k, i in zip(k0, on)])
        e = np.where(np.isnan(e0), e1, np.where(np.isnan(e1), e0, lerp(e0, e1, fr)))
        push = np.where(np.isnan(e), 0.0, np.maximum(e - f[on], 0.0))     # only forward, out to the envelope
        G_prev, G = G, G.copy()
        G[on, 1] -= w[on] * push
        assert np.isfinite(G).all()
        d = np.linalg.norm(G - G_prev, axis=1)
        print("  puente: %d vertices, hasta %.1f mm (pezon %.0f%%)" % ((d > 1e-4).sum(), d.max() * 1000, blend * 100))
        wall = wall + (G[self.bidx] - G_prev[self.bidx])
        self.last = (G, bf.vnormals(G, self.cl.T))
        return G, wall


def corset(C, skin, NP, spec):
    cl.Layer = Bridge if spec.get("bridge") else Even
    layers, decos = cl.chest_parts(C, skin, spec)
    cl.Layer = Layer
    layers[0].C = C
    layers[0].off = layers[0].off + CORSET_LIFT
    layers[0].base = None
    layers[0].shape(skin.P0, NP)
    return layers, decos


def spikes(D, run, mat, r, h, every=1, z=0.0):
    """The motif in metal along a run of anchors: thorns (tall studs)."""
    for i in run[::every]:
        D.stud(i, r, h, mat, (0, 0, z))


def creases(coord, spots, ang):
    """Layer `extra`: ring folds of cloth round a limb, near the (centre, width) spots of coord(G) (elbow, armpit...)."""
    def extra(G):
        x = coord(G)
        g = sum(np.exp(-((x - c) / w) ** 2) for c, w in spots)
        return CREASE[1] * g * (0.5 + 0.5 * np.sin(2 * math.pi * x / CREASE[0] + 1.5 * np.sin(2 * ang(G))))
    return extra


def loft(D, i, secs, mat, n=16, off=(0, 0, 0)):
    """A rounded solid lying on an anchor: elliptical sections (y, half width, half height) along the anchor's y."""
    base, m = len(D.v), len(secs)
    for y, rx, rz in secs:
        for k in range(n):
            a = 2 * math.pi * k / n
            D.v.append((i, off[0] + rx * math.cos(a), off[1] + y, off[2] + rz * (1 + math.sin(a))))
    for y, _, rz in (secs[0], secs[-1]):
        D.v.append((i, off[0], off[1] + y, off[2] + rz))
    ref = tuple(range(base, base + m * n + 2))
    for j in range(m - 1):
        for k in range(n):
            a, b = base + j * n + k, base + j * n + (k + 1) % n
            D.f.append(((a, b, b + n, a + n), mat, ref, True))
    for cap, row in ((base + m * n, 0), (base + m * n + 1, m - 1)):
        for k in range(n):
            D.f.append(((base + row * n + k, base + row * n + (k + 1) % n, cap), mat, ref, True))


def pouch(D, i, w, h, d, mat, flap, metal):
    """Belt pouch (cl.Deco.pouch is two boxes): a rounded bag hanging under the anchor, a flap over its top, a button."""
    loft(D, i, ((0.010, w * 0.40, d * 0.32), (0.0, w * 0.50, d * 0.46), (-h * 0.5, w * 0.53, d * 0.52),
                (-h * 0.85, w * 0.47, d * 0.46), (-h, w * 0.26, d * 0.26)), mat)
    loft(D, i, ((0.014, w * 0.44, d * 0.36), (0.0, w * 0.55, d * 0.52), (-h * 0.30, w * 0.56, d * 0.57),
                (-h * 0.46, w * 0.34, d * 0.56), (-h * 0.52, w * 0.10, d * 0.52)), flap)
    D.stud(i, 0.0045, 0.003, metal, (0, -h * 0.40, d * 1.13))


def dagger(D, i, sheath, grip, metal):
    """A sheathed dagger along the anchor's y (hilt up): tapered sheath with locket and chape, cross guard, grip, pommel."""
    loft(D, i, ((0.040, 0.0140, 0.0070), (-0.020, 0.0125, 0.0064), (-0.078, 0.0080, 0.0050), (-0.092, 0.0045, 0.0035)), sheath)
    loft(D, i, ((0.046, 0.0160, 0.0080), (0.032, 0.0156, 0.0078)), metal)                      # locket
    loft(D, i, ((-0.074, 0.0094, 0.0058), (-0.094, 0.0055, 0.0042), (-0.103, 0.0015, 0.0015)), metal)     # chape
    D.box(i, (0.062, 0.0065, 0.0105), (0, 0.0495, 0.0025), metal)                              # guard
    for sx in (-1, 1):
        D.stud(i, 0.0048, 0.004, metal, (sx * 0.031, 0.0495, 0.0085))
    loft(D, i, ((0.053, 0.0068, 0.0066), (0.078, 0.0082, 0.0078), (0.104, 0.0064, 0.0062)), grip, off=(0, 0, 0.0015))
    for y in (0.062, 0.078, 0.094):                                                            # wire round the grip
        loft(D, i, ((y - 0.0012, 0.0088, 0.0084), (y + 0.0012, 0.0088, 0.0084)), metal, off=(0, 0, 0.0010))
    loft(D, i, ((0.104, 0.0060, 0.0060), (0.112, 0.0095, 0.0090), (0.120, 0.0060, 0.0060)), metal, off=(0, 0, 0.0006))   # pommel


def knuckles(D, C, side):
    """A strap across the back of the hand and studs over the knuckles: the gloves read as the set's."""
    c, ax = cl.limb_point(C, "LowerArm", "Hand", 1.10, side)
    for run, closed in D.ring(c, ax, n=32, reach=0.06):
        D.strap(run, closed, 0.007, 1, t=0.0016)
    c, ax = cl.limb_point(C, "LowerArm", "Hand", 1.30, side)
    a = -side * math.pi / 2     # the back of the hand (T pose: up)
    for run, _ in D.ring(c, ax, a - 0.55, a + 0.55, 5, reach=0.06):
        for k in run:
            D.stud(k, 0.0032, 0.0022, 2)


def zarza_cape(phi):
    """Length of the assassin's cape (m) by the angle round the neck (0 front, + her left): short over the thorn piece, to a
    long point down the spine."""
    a = abs(phi)
    return 0.135 + (0.0 if phi > 0 else 0.015 * math.exp(-((a - 1.5) / 0.6) ** 2)) + 0.15 * math.exp(-((a - math.pi) / 0.55) ** 2)


def zarza_teeth(x):
    """Thorns of the hem, x 0 front .. 1 the spine (the last one is the point down the back)."""
    return 0.026 * bf.smoothstep(0.10, 0.16, x) * float(1 - tooth((x - 1) * 7 + 0.5, "pico"))


def halcon_cape(phi):
    """The archer's half cape: to the elbow on her left, short on the right (the feather piece shows), clean hem."""
    left = bf.smoothstep(-0.25, 1.1, phi) if phi > -1.6 else 0.62 * (1 - bf.smoothstep(-math.pi, -2.0, phi))
    back = 0.62 + 0.38 * (1 - bf.smoothstep(2.1, math.pi, phi)) if phi > 2.1 else 1.0
    return 0.100 + 0.145 * float(left * back)


def clasp_zarza(G, n, nck, bvh):
    """A strap over the opening under the chin, its silver thorn clasp in the middle."""
    nu = G.shape[0]
    a, b = G[3, nck - 5], G[nu - 4, nck - 5]
    nn = np.array((0.0, -0.94, 0.34))
    off = nn * 0.004
    yield ch.ribbon(a + off, b + off, 0.013, 0.0022, nn, sag=0.004) + (1,)
    c = (a + b) / 2 + nn * 0.0105
    yield ch.lathe(c, nn, (0, 0, 1), ((0.013, 0), (0.012, 0.002), (0.006, 0.0045), (0.0005, 0.011)), m=4) + (3,)
    for e, o in ((a, 1), (b, -1)):
        yield ch.lathe(e + off + nn * 0.002 + (b - a) * 0.06 * o, nn, (0, 0, 1), ((0.0042, 0), (0.0036, 0.002), (0.0008, 0.0032)), m=12) + (3,)


def clasp_halcon(G, n, nck, bvh):
    """The gem brooch that closes the cape on the collarbone: a gold ring round the gem, on a band of the cape's cloth."""
    nu = G.shape[0]
    a, b = G[2, nck - 8], G[nu - 3, nck - 8]
    nn = np.array((0.0, -0.93, 0.37))
    c = (a + b) / 2 + nn * 0.006
    yield ch.ribbon(a + nn * 0.003, b + nn * 0.003, 0.016, 0.0022, nn, sag=0.003) + (0,)
    yield ch.lathe(c, nn, (0, 0, 1), ((0.0165, 0), (0.0165, 0.003), (0.0145, 0.0048), (0.0118, 0.0040), (0.0118, 0.0030)), m=28) + (3,)
    yield ch.lathe(c, nn, (0, 0, 1), ((0.0118, 0.0028), (0.0105, 0.0062), (0.0068, 0.0088), (0.0015, 0.0096)), m=28) + (4,)


HOODS = {"zarza": dict(length=zarza_cape, teeth=zarza_teeth, parts=(clasp_zarza,)), "halcon": dict(length=halcon_cape, parts=(clasp_halcon,), line=(0.016, 0.0013))}


def hood(sset, chest, body, rig, skin, keys):
    """The hood worn (head piece), hood and shoulder cape in one (capucha_ligera), over the dressed shoulders."""
    p, M_ = PALETTE[sset], mats(sset)
    main = M_[5] if p["hood"] is None else pp.pbr_mat("cuero_%s_capucha" % sset, dict(at.DECOR_BORDE, col=p["hood"], emit=0.0, **LINEN), sheen=0.3)
    adornos.wrinkle(main)
    lin = pp.pbr_mat("cuero_%s_forro" % sset, dict(at.DECOR_BORDE, col=p["lining"], emit=0.0, **LINEN), sheen=0.2)
    return ch.build("cuero_capucha_f_" + sset, body, rig, skin, chest, (main, M_[1], lin, M_[2], M_[6] if len(M_) > 6 else M_[2]),
                    HOODS[sset], keys)


def keep_mat(L, keep, mat):
    """Triangles of the trim's material stay so only where keep(centres, distance to the opening) says."""
    G0 = bf.mix(L.cl.S, L.skin.P0, L.cl.n)
    c, d = G0[L.cl.T].mean(1), bf.border_dist(G0, L.cl.T)[L.cl.T].mean(1)
    L.mat = np.where((L.mat == 1) & ~keep(c, d), mat, L.mat)


def shirt_layer(C, skin, NP, S, trim):
    """Cloth body with its fine trim on the collar alone (round the armholes it read as loose snippets)."""
    L = layer(skin, C, cut_shirt(C, S), EASE_SHIRT, NP, torso=True, split=False, trim=trim, mats=(4, 1))
    keep_mat(L, lambda c, d: c[:, 2] > C.B["Neck"][2] + S["collar"] - 0.035, 4)
    L.wall_mat = 4
    G0 = bf.mix(L.cl.S, skin.P0, L.cl.n)
    zc = C.B["Neck"][2] + S["collar"]
    L.off = L.off + 0.0016 * bf.smoothstep(zc - 0.03, zc, G0[:, 2]) + 0.0012 * bf.smoothstep(C.z(1.14), C.z(1.22), G0[:, 2])
    L.base = None       # (off the skin at the neck: the VRoid neck's fold came through the collar's edge)
    L.shape(skin.P0, NP)
    return L


class Edge(Deco):
    """Deco whose closed runs (loops) are evened along themselves in every body shape."""
    loops = ()

    def place(self):
        G, Nc = self.L.last
        tri, ba = np.array(self.tri), np.array(self.bary)
        p = (G[tri] * ba[:, :, None]).sum(1)
        n = (Nc[tri] * ba[:, :, None]).sum(1)
        for run in self.loops:
            for k in range(60):
                p[run] += (0.5 if k % 2 == 0 else -0.51) * ((p[np.roll(run, 1)] + p[np.roll(run, -1)]) / 2 - p[run])
            for _ in range(6):
                n[run] += 0.5 * ((n[np.roll(run, 1)] + n[np.roll(run, -1)]) / 2 - n[run])
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        t = p[self.nx] - p[self.pv]
        t -= n * (t * n).sum(1)[:, None]
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
        b = np.cross(n, t)
        V = np.array(self.v)
        i = V[:, 0].astype(int)
        return p[i] + t[i] * V[:, 1:2] + b[i] * V[:, 2:3] + n[i] * V[:, 3:4]


def edging(L, w, mat, step=0.007, t=0.0015):
    """A piping of one width over every opening of the layer, on its edge run through a resampled, evened curve (as the
    edge's own faces it broke at the centre of the neckline, where the seams run into it)."""
    D = Edge(L)
    D.loops = []
    G, Nc = L.base[:2]
    nb = {}
    for a, b in L.cl.hem_edges:
        nb.setdefault(a, []).append(b)
        nb.setdefault(b, []).append(a)
    seen = set()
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
        if len(loop) < 20:
            continue
        P = G[loop + [loop[0]]]
        c = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
        q = np.linspace(0, c[-1], max(int(c[-1] / step), 24), endpoint=False)
        P = np.stack([np.interp(q, c, P[:, k]) for k in range(3)], 1)
        for k in range(50):
            P = P + (0.5 if k % 2 == 0 else -0.51) * ((np.roll(P, 1, 0) + np.roll(P, -1, 0)) / 2 - P)
        run = []
        for p in P:
            loc, _, fi, _ = D.bvh.find_nearest(Vector(p))
            tri = L.cl.T[fi]
            run.append(len(D.tri))
            D.tri.append(tri)
            D.bary.append(bf.bary_of(D.G0, tri, np.array(loc)))
            D.pv.append(0)
            D.nx.append(0)
        m = len(run)
        for k, i in enumerate(run):
            D.pv[i], D.nx[i] = run[k - 1], run[(k + 1) % m]
        base = len(D.v)
        for k, i in enumerate(run):     # on the leather's side of the edge, in each anchor's frame
            n = (Nc[D.tri[i]] * D.bary[i][:, None]).sum(0)
            near = np.unique(L.cl.T[np.isin(L.cl.T, D.tri[i]).any(1)])
            sg = 1.0 if np.cross(n, P[(k + 1) % m] - P[k - 1]) @ (G[near].mean(0) - P[k]) > 0 else -1.0
            D.v += [(i, 0, -sg * 0.0012, -0.0026), (i, 0, -sg * 0.0012, t * 0.8), (i, 0, sg * w * 0.45, t), (i, 0, sg * w, -SINK_IN)]
        for k in range(m):
            a, b = base + 4 * k, base + 4 * ((k + 1) % m)
            ref = tuple(range(a, a + 4)) + tuple(range(b, b + 4))
            for r in range(3):
                D.f.append(((a + r, a + r + 1, b + r + 1, b + r), mat, ref, True))
        D.loops.append(np.array(run))
    return D


def trace(D, C, pts):
    """Anchors along a drawn line on the torso: pts (angle round the body, 0 front; bust heights)."""
    run = []
    for a, u in pts:
        for r, _ in D.ring((0.0, -C.M["hipf"], C.z(u)), (0, 0, 1), a - 0.008, a + 0.008, 3)[:1]:
            run.append(r[len(r) // 2])
    for k, i in enumerate(run):
        D.pv[i], D.nx[i] = run[max(k - 1, 0)], run[min(k + 1, len(run) - 1)]
    return run


def gold_lines(D, C):
    """Fillets on the corset: the centre front and back, the half cup's line."""
    for a, u0, u1 in ((0.0, 0.36, 0.97), (math.pi, 0.37, 0.97)):
        D.strap(trace(D, C, [(a, u) for u in np.linspace(u0, u1, 60)]), False, 0.0034, 2, t=0.0024)
    for sx in (-1, 1):      # one line to a cup (through the valley between them it knotted)
        for run, cls in D.ring((0.0, -C.M["hipf"], C.z(1.0) + cl.CUP["half"]), (0, 0, 1), *sorted((sx * 0.14, sx * 1.15)), 46):
            D.strap(run, cls, 0.0034, 2, t=0.0026)


def filigree(D, C):
    """The set's emblem drawn in fine gold lines over the waist: a pair of wings opening from the centre seam."""
    for sx in (-1, 1):
        f = np.linspace(0, 1, 60)
        edge = [(sx * (0.07 + 0.62 * t), 0.47 + 0.20 * t ** 0.7 - 0.06 * t ** 4) for t in f]
        lines = [(edge, 0.0030)]
        for k, t0 in enumerate((0.30, 0.48, 0.66, 0.84, 1.0)):      # the feathers, hanging from the wing's edge
            a0, u0 = sx * (0.07 + 0.62 * t0), 0.47 + 0.20 * t0 ** 0.7 - 0.06 * t0 ** 4
            L = 0.10 + 0.035 * k
            lines.append(([(a0 - sx * 0.13 * q ** 1.6, u0 - L * q) for q in np.linspace(0, 1, 30)], 0.0022))
        lines.append(([(sx * (0.07 + 0.05 * math.sin(q * 4.2)), 0.47 - 0.05 * q * q + 0.012 * math.sin(q * 6)) for q in np.linspace(0, 1, 30)], 0.0026))
        for pts, w in lines:
            D.strap(trace(D, C, pts), False, w, 2, t=0.0017)


def shoulder(C, skin, NP, S):
    """Layered shoulder piece: lames from the longest (under) to the cap, each ending in the motif's teeth."""
    cx = C.B["UpperArm"][0]
    Ls = []
    for k, ln in enumerate(S["lens"]):
        e = S["ease"] + S["step"] * k
        # only the cap reaches the neck side, and lies down there: the stack's walls stood 3 cm high, a block of trim
        Ls.append(layer(skin, C, cut_lame(C, dict(S, len=ln, r=S["r"] + 0.008 if ln == S["lens"][-1] else 0.024)), e, NP, mats=(0 if k % 2 == 0 else 3, 1), sharp=True,
                        extra=lambda G, e=e: -(e - 0.0062) * (1 - bf.smoothstep(cx - 0.035, cx + 0.030, np.abs(G[:, 0])))
                        + S.get("flare", 0.0) * bf.smoothstep(cx, cx + S["lens"][0], np.abs(G[:, 0]))))      # flare: m the hem stands off (a bell)
    D = Deco(Ls[-1])
    c = C.B["UpperArm"]
    for run, _ in D.ring((S["side"] * (c[0] + 0.012), c[1], c[2] + 0.2), (0, 1, 0), -0.16, 0.16, S["studs"], front=(0, 0, -1)):
        S["stud"](D, run)
    Ds = [D]
    n, amp, _ = S["zig"]
    for L, ln in zip(Ls, S["lens"]) if S.get("rachis") else ():      # a shaft down the middle of every feather
        Dr = Deco(L)
        for m in (-1, 0, 1):
            a = 2 * math.pi * m / n
            for run, _ in Dr.ring((S["side"] * (c[0] + 0.012 + ln - amp * 0.75), c[1], c[2] + 0.004), (S["side"], 0, 0),
                                  a - 0.03, a + 0.03, 3, reach=0.10, front=(0, 0, 1)):
                Dr.box(run[1], (0.0024, amp * 0.60, 0.0012), (0, amp * 0.16, 0.0002), 2)
        Ds.append(Dr)
    return Ls, Ds


# ------------------------------------------------------------------ "de la Zarza" (Raro)

ZARZA = dict(
    corset=dict(name="x", cut=("corset", dict(dip=1.10, cup=1.125, side=1.08, back=1.02, bot=0.33, point=-0.03, strap=0)), trim=0,     # (straps stood off the shoulder and came through the cape)
                cups="partida", side_panel=True, ease=EASE_CORSET, bridge=True, studs=((0.40, 0.045), (0.40, 0.095)),
                front_straps=((0.43, 0.42, 0.016), (0.565, 0.42, 0.016), (0.70, 0.42, 0.016))),
    shirt=dict(bot=UNDER_BOT, front=1.045, collar=0.020), sleeves=(-0.04, 0.97),
    shoulder=dict(side=1, r=0.036, drop=0.022, lens=(0.130, 0.088, 0.045), zig=(8, 0.038, "pico"), ease=0.0075, step=0.004,
                  studs=3, stud=lambda D, run: None),
    glove_long=dict(side=1, s0=-0.28, zig=(6, 0.030, "pico")), glove_short=dict(side=-1, s0=0.66, zig=(6, 0.022, "pico")),
    plate=dict(side=1, s0=0.04, s1=0.86, zig=(6, 0.026, "pico")),
    leggings=dict(top=0.160, in_=-0.23, out=-0.23),
    pad=dict(side=-1, z0=0.705, z1=0.815, zig0=(6, 0.030, "pico")),
    tail=dict(t0=0.55, t1=4.10, hem=(0.66, 0.53, 0.13), teeth=12, depth=0.045, nv=24, sub=2, ease=(0.0017, 0.017),
              flare=0.10, folds=(9.0, 0.020)),
    boots=dict(name="x", cut=dict(top=0.67), straps=((0.44, 0.016), (0.13, 0.016)), cuff=0, mats=(0, 3)),
    boot_cuff=dict(z0=0.585, z1=0.673, zig0=(6, 0.040, "pico")),
)


def tail_span(S):
    return lambda v: (S["t0"], S["t1"])


def tail_hem(S):
    """Coat tail hem: from the left front edge down to the back, up again at the right end; thorn teeth."""
    h0, h1, up = S["hem"]

    def hem(t):
        z = lerp(h0, h1, bf.smoothstep(S["t0"], 2.6, t)) + up * bf.smoothstep(3.3, S["t1"], t)
        return z + S["depth"] * (1 - tooth((t - S["t0"]) / (S["t1"] - S["t0"]) * S["teeth"] + 0.5, "pico"))
    return hem


def zarza(C, body, rig, skin, keys, only):
    Z, NP, out = ZARZA, bf.vnormals(skin.P0, skin.T), {}
    M = C.M
    if "chest" in only:
        shirt = shirt_layer(C, skin, NP, Z["shirt"], 0.0045)
        sleeves = layer(skin, C, cut_sleeve(C, dict(s1=Z["sleeves"], arm=SLEEVE_ARM)), EASE_SLEEVE, NP, trim=0, mats=(4, 4),
                        extra=sleeve_creases(C, Z["sleeves"]))
        cors, decos = corset(C, skin, NP, Z["corset"])
        Ls, Ds = shoulder(C, skin, NP, Z["shoulder"])
        decos.append(edging(cors[0], 0.0075, 1))
        Dy = decos[0]       # the back laced in crosses, an eyelet at each end
        for u in np.linspace(0.42, 0.92, 8):
            c = Vector((0.0, -M["hipf"], C.z(u)))
            half = math.atan(0.026 / Dy.bvh.ray_cast(c, Vector((0, 1, 0)), 0.3)[3])
            for tl in (-1, 1):
                for run, cls in Dy.ring(c, (tl * math.sin(0.55), 0, math.cos(0.55)), math.pi - half, math.pi + half, 15):
                    Dy.strap(run, cls, 0.0050, 1, t=0.0020 + 0.0012 * (tl > 0))
                    for k in (run[0], run[-1]):
                        Dy.stud(k, 0.0036, 0.0018, 2, (0, 0, 0.0016))
        Dt = Deco(Ls[1])    # thorns on the lame the cape leaves in sight
        for a in (-0.9, 0.0, 0.9):
            for run, _ in Dt.ring((C.B["UpperArm"][0] + 0.070, C.B["UpperArm"][1], C.B["UpperArm"][2]), (1, 0, 0), a - 0.03, a + 0.03, 3, reach=0.12, front=(0, 0, 1)):
                spikes(Dt, run[1:2], 2, 0.0045, 0.015)
        Ds.append(Dt)
        out["chest"] = piece("cuero_pecho_f_zarza", "zarza", body, rig, skin, cors + [shirt, sleeves] + Ls, decos + Ds, keys)
    if "arms" in only:
        gl = layer(skin, C, cut_arm(C, Z["glove_long"]), EASE_GLOVE, NP, sharp=True)
        gs = layer(skin, C, cut_arm(C, Z["glove_short"]), EASE_GLOVE, NP, sharp=True)
        pl = layer(skin, C, cut_arm(C, Z["plate"]), EASE_PLATE, NP, mats=(3, 1), sharp=True)
        D = Deco(pl)
        for s in (0.22, 0.68):
            c, ax = cl.limb_point(C, "LowerArm", "Hand", s, 1)
            cl.belt(D, c, ax, 0.014, 1, 2, buckle_at=0.25, size=(0.018, 0.02), n=40, reach=0.08)
        for s in (0.34, 0.45, 0.56):        # thorns down the outer forearm
            c, ax = cl.limb_point(C, "LowerArm", "Hand", s, 1)
            for run, _ in D.ring(c, ax, -math.pi / 2 - 0.05, -math.pi / 2 + 0.05, 3, reach=0.08):
                spikes(D, run[1:2], 2, 0.004, 0.014)
        Dg = Deco(gs)
        c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.84, -1)
        cl.belt(Dg, c, ax, 0.012, 1, 2, buckle_at=0.75, size=(0.016, 0.018), n=40, reach=0.08)
        knuckles(Dg, C, -1)
        Dl = Deco(gl)
        knuckles(Dl, C, 1)
        out["arms"] = piece("cuero_guantes_f_zarza", "zarza", body, rig, skin, [gl, gs, pl], [D, Dg, Dl], keys)
    if "legs" in only:
        fold = creases(lambda G: G[:, 2], ((M["crotch"] - 0.015, 0.030),), lambda G: leg_ang(C, G))     # (none under the pad)
        lg = layer(skin, C, cl.cut_shorts(C, Z["leggings"]), EASE_SHIRT + 0.0008, NP, torso=True, seams=[C.side], trim=0, mats=(4, 4),
                   extra=lambda G: np.where((G[:, 0] < 0) & (G[:, 2] < 0.85), 0.5, 1.0) * fold(G))
        D = Deco(lg)
        c = np.array([0.0, -M["hipf"], M["crotch"] + BELT_H])
        runs = cl.belt(D, c, (0, 0, 1), BELT_W, 0, 2, buckle_at=0.5, size=(0.036, BELT_W + 0.012), n=120)
        run = max(runs, key=lambda r: len(r[0]))[0]
        for sh in np.linspace(0.04, 0.96, 25):      # studs: a grey band read as a loose plane on the back of the waist
            if abs(sh - 0.5) > 0.06:
                D.stud(run[int(sh * (len(run) - 1))], 0.0032, 0.0022, 2, (0, 0, cl.STRAP_T))
        spikes(D, run[len(run) // 2:len(run) // 2 + 1], 2, 0.0045, 0.015, z=cl.STRAP_T + 0.003)     # the buckle's thorn
        t = math.radians(-12)       # the crossed belt, hanging to her right, with the pouch
        runs2 = D.ring(c + (0, 0, -0.014), (math.sin(t), 0, math.cos(t)), n=120)
        for run2, closed in runs2:      # thicker: over the main belt where they cross (same thickness: z-fighting)
            D.strap(run2, closed, 0.022, 1, t=cl.STRAP_T + OVER_BELT)
        run2 = max(runs2, key=lambda r: len(r[0]))[0]
        D.buckle(run2[int(0.42 * (len(run2) - 1))], 0.030, 0.034, 2, z=cl.STRAP_T + OVER_BELT - 0.0006)
        pouch(D, run2[int(0.33 * (len(run2) - 1))], 0.060, 0.070, 0.030, 3, 1, 2)
        pad = layer(skin, C, cut_legband(C, Z["pad"]), EASE_PAD, NP, mats=(0, 1), sharp=True)
        Dp = Deco(pad)
        for s in (0.53, 0.645):      # straps of the thigh pad
            p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", s, -1)
            cl.belt(Dp, p, ax, 0.016, 1, 2, buckle_at=0.30, size=(0.020, 0.022), n=56, reach=0.14)
        p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.60, -1)
        for run3, _ in Dp.ring(p, ax, -math.pi / 2 - 0.05, -math.pi / 2 + 0.05, 3, reach=0.14):     # dagger on the outer side
            dagger(Dp, run3[1], 1, 3, 2)
        T_ = Z["tail"]
        top = M["crotch"] + BELT_H - BELT_W * 0.3       # from under the belt
        hm = hang_map(C, skin, top, 0.44, lg)
        tail = sheet(C, skin, lg, hm, dict(bottom=0.44, span=tail_span(T_), top=top, hem=tail_hem(T_),
                                           nu=T_["teeth"] * 2 * T_["sub"] + 1, nv=T_["nv"], ease=T_["ease"], flare=T_["flare"],
                                           folds=T_["folds"], mats=(0, 1), band=(2, 2), closed=True, hold=0.055))
        out["legs"] = piece("cuero_piernas_f_zarza", "zarza", body, rig, skin, [lg, pad], [D, Dp, tail], keys)
    if "feet" in only:
        Lb, Db = cl.boots_parts(C, skin, Z["boots"])
        cuff = layer(skin, C, cut_legband(C, Z["boot_cuff"]), 0.0045 + 0.0045, NP, mats=(3, 1), sharp=True)
        Dc = Deco(cuff)
        for side in (1, -1):        # a thorn on the front of each cuff
            p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.30, side)
            for run, _ in Dc.ring(p, ax, -0.05, 0.05, 3, reach=0.14):
                spikes(Dc, run[1:2], 2, 0.005, 0.017)
        out["feet"] = piece("cuero_botas_f_zarza", "zarza", body, rig, skin, Lb + [cuff], Db + [Dc], keys)
    if "head" in only and "chest" in out:
        out["head"] = hood("zarza", out["chest"], body, rig, skin, keys)
    return out


def sleeve_creases(C, s1):
    """Ring folds at the elbow and the armpit, none where a glove begins over the sleeve."""
    E, H = C.B["LowerArm"][0], C.B["Hand"][0]
    f = creases(lambda G: np.abs(G[:, 0]), ((E, 0.050), (E - 0.11, 0.030), (C.B["UpperArm"][0] + 0.035, 0.03)), lambda G: arm_ang(C, G))

    def extra(G):
        s = (np.abs(G[:, 0]) - E) / (H - E)
        end = np.where(G[:, 0] > 0, *s1)
        arm = 0.0014 * (1 - bf.smoothstep(C.B["UpperArm"][0] + 0.02, C.B["UpperArm"][0] + 0.07, np.abs(G[:, 0])))   # the armpit's fold
        return f(G) * (1 - bf.smoothstep(end - 0.36, end - 0.16, s)) + arm
    return extra


# ------------------------------------------------------------------ "del Halcon de Alba" (Epico)

HALCON = dict(
    corset=dict(name="x", cut=("corset", dict(dip=1.09, cup=1.125, side=1.07, back=1.0, bot=0.34, point=-0.025, strap=0)),
                cups="media", side_panel=True, ease=EASE_CORSET, bridge=True, studs=((1.26, 0.075), (0.42, 0.05), (0.42, 0.10), (0.56, 0.115)),
                front_straps=(), trim=0),
    shirt=dict(bot=UNDER_BOT, front=1.035, collar=0.016), sleeves=(0.80, 0.10),
    bell=dict(side=1, out=0.0075, folds=(9, 0.0050)),    # the loose left sleeve: room from the armpit down, gathered at the cuff, long
    # folds (a bulge over the forearm alone read as a balloon)
    shoulder=dict(side=-1, r=0.034, drop=0.030, lens=(0.165, 0.125, 0.085, 0.045), zig=(8, 0.046, "pluma"), ease=0.012, step=0.005, rachis=True,
                  studs=3, stud=lambda D, run: [D.stud(i, 0.0036, 0.0024, 2) for i in run]),
    bracer=dict(side=-1, s0=-0.16, zig=(6, 0.034, "pluma")), glove=dict(side=1, s0=0.54, zig=(6, 0.022, "pluma")),
    plates=(dict(side=-1, s0=0.06, s1=0.86, zig=(6, 0.030, "pluma")), dict(side=-1, s0=0.06, s1=0.52, zig=(6, 0.030, "pluma"))),
    brief=dict(top=0.160, in_=-0.12, out=-0.12),
    stockings=dict(z0=0.50, z1=0.800),
    garter=0.62,        # share of the thigh, from the knee
    pad=dict(side=-1, z0=0.700, z1=0.790, zig0=(6, 0.026, "pluma")),
    skirt=dict(slit=-0.62, gap=(0.035, 0.17), hem=(0.765, 0.640), lap=0.26, nv=16, ease=(0.0024, 0.010), flare=0.30, folds=(10.0, 0.026)),
    tails=(dict(half=1.20, hem=0.50, lobes=5, depth=0.075, more=0.005, mat=5), dict(half=0.82, hem=0.60, lobes=3, depth=0.065, more=0.010, mat=4)),
    boots=dict(name="x", cut=dict(top=0.67), straps=((0.13, 0.016),), cuff=0, mats=(0, 3)),
    boot_cuff=dict(z0=0.575, z1=0.673, zig0=(6, 0.045, "pluma")),
)


def halcon(C, body, rig, skin, keys, only):
    Z, NP, out = HALCON, bf.vnormals(skin.P0, skin.T), {}
    M = C.M
    E, H = C.B["LowerArm"], C.B["Hand"]
    if "chest" in only:
        shirt = shirt_layer(C, skin, NP, Z["shirt"], 0.0035)
        B, fold = Z["bell"], sleeve_creases(C, Z["sleeves"])

        def bell(G):        # a bishop sleeve: gathered at the cuff
            s = (np.abs(G[:, 0]) - E[0]) / (H[0] - E[0])
            w = (0.35 * bf.smoothstep(-0.95, -0.5, s) + 0.65 * bf.smoothstep(-0.35, 0.34, s)) * (1 - bf.smoothstep(0.42, 0.55, s))
            a = arm_ang(C, G)
            room = B["out"] + B["folds"][1] * (2 * np.abs(np.sin(B["folds"][0] / 2 * a + 2.0 * s)) - 1)
            return np.where(G[:, 0] * B["side"] > 0, w * room + fold(G) * (1 - w), fold(G))
        sleeves = layer(skin, C, cut_sleeve(C, dict(s1=Z["sleeves"], arm=SLEEVE_ARM)), EASE_SLEEVE, NP, trim=0, mats=(4, 4), extra=bell)
        cors, decos = corset(C, skin, NP, Z["corset"])
        keep_mat(cors[0], lambda c, d: np.zeros(len(c), bool), 0)      # the gold lines are straps of one width: as the seam's own
        decos.append(edging(cors[0], 0.0050, 1))                                     # faces they came out thick and thin
        gold_lines(decos[0], C)
        filigree(decos[0], C)
        Ls, Ds = shoulder(C, skin, NP, Z["shoulder"])
        out["chest"] = piece("cuero_pecho_f_halcon", "halcon", body, rig, skin, cors + [shirt, sleeves] + Ls, decos + Ds, keys)
    if "arms" in only:
        br = layer(skin, C, cut_arm(C, Z["bracer"]), EASE_GLOVE, NP, sharp=True)
        gl = layer(skin, C, cut_arm(C, Z["glove"]), EASE_GLOVE, NP, mats=(3, 1), sharp=True)
        pls = [layer(skin, C, cut_arm(C, S), EASE_PLATE + 0.004 * k, NP, mats=(3 if k == 0 else 0, 1), sharp=True) for k, S in enumerate(Z["plates"])]
        D = Deco(pls[0])
        c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.70, -1)
        cl.belt(D, c, ax, 0.014, 3, 2, buckle_at=0.75, size=(0.018, 0.02), n=40, reach=0.08)
        Dg = Deco(gl)
        c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.80, 1)
        cl.belt(Dg, c, ax, 0.012, 0, 2, buckle_at=0.25, size=(0.016, 0.018), n=40, reach=0.08)
        knuckles(Dg, C, 1)
        Db = Deco(br)
        knuckles(Db, C, -1)
        out["arms"] = piece("cuero_guantes_f_halcon", "halcon", body, rig, skin, [br, gl] + pls, [D, Dg, Db], keys)
    if "legs" in only:
        bri = layer(skin, C, cl.cut_shorts(C, Z["brief"]), EASE_SHIRT + 0.0008, NP, torso=True, seams=(), trim=0, mats=(5, 5))
        st = layer(skin, C, cut_legband(C, Z["stockings"]), 0.0016, NP, trim=0, mats=(5, 5),
                   extra=creases(lambda G: G[:, 2], ((0.745, 0.022),), lambda G: leg_ang(C, G)))
        Dg = Deco(st)       # garters: a strap with its buckle on top of each stocking
        for side in (1, -1):
            p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", Z["garter"], side)
            cl.belt(Dg, p, ax, 0.014, 3, 2, buckle_at=0.75 if side > 0 else 0.25, size=(0.018, 0.020), n=56, reach=0.14)
        pad = layer(skin, C, cut_legband(C, Z["pad"]), EASE_PAD, NP, mats=(0, 1), sharp=True)
        D = Deco(bri)
        c = np.array([0.0, -M["hipf"], M["crotch"] + BELT_H])
        runs = D.ring(c, (0, 0, 1), n=96)     # thicker than cl.belt's: the skirt's top lies under it
        for run, closed in runs:
            D.strap(run, closed, BELT_W, 0, t=BELT_T)
        run = max(runs, key=lambda r: len(r[0]))[0]
        n = len(run) - 1
        D.buckle(run[n // 2], 0.038, BELT_W + 0.012, 2, z=BELT_T - 0.0006)
        for sh in np.linspace(0.06, 0.94, 23):      # filigree: gold studs along the belt
            if abs(sh - 0.5) > 0.05:
                D.stud(run[int(sh * n)], 0.0034, 0.0022, 2, (0, 0, BELT_T))
        pouch(D, run[int(0.71 * n)], 0.060, 0.070, 0.030, 3, 0, 2)       # on her left hip (at the slit it read as a box)
        Dp = Deco(pad)
        p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.55, -1)
        cl.belt(Dp, p, ax, 0.016, 3, 2, buckle_at=0.30, size=(0.020, 0.022), n=56, reach=0.14)
        K = Z["skirt"]
        top = M["crotch"] + BELT_H - BELT_W * 0.3       # from under the belt
        hm = hang_map(C, skin, top, 0.40, bri)
        back = lambda t: (1 - np.cos(t)) / 2    # noqa: E731
        lap = math.pi - Z["tails"][0]["half"] + K["lap"]        # (not under the feather tail: a third layer there came through the others)
        gap = lambda v: lerp(K["gap"][0], K["gap"][1], v)    # noqa: E731
        fl = [sheet(C, skin, bri, hm, dict(bottom=0.40, span=span, top=top, hem=lambda t: lerp(K["hem"][0], K["hem"][1], back(t)), nu=n_, nv=K["nv"],
                                           ease=K["ease"], flare=K["flare"], folds=K["folds"], mats=(4, 1), band=(1, 1), hold=0.018))
              for span, n_ in ((lambda v: (K["slit"] + gap(v), lap), 33), (lambda v: (2 * math.pi - lap, K["slit"] + 2 * math.pi - gap(v)), 19))]
        for T_ in Z["tails"]:       # the feather tail: layers over the back of the skirt, the shortest on top
            a0, a1 = math.pi - T_["half"], math.pi + T_["half"]
            hemf = lambda t, T_=T_, a0=a0, a1=a1: (T_["hem"] + 0.10 * (1 - np.sin(math.pi * (t - a0) / (a1 - a0))) ** 2   # noqa: E731
                                                   + T_["depth"] * (1 - tooth((t - a0) / (a1 - a0) * T_["lobes"], "pluma")))
            low = BELT_W * 0.2 + 0.003      # from just under the belt's lower edge, lying on the skirt
            fl.append(sheet(C, skin, bri, hm, dict(bottom=0.40, span=lambda v, a0=a0, a1=a1: (a0, a1), top=top - low, drop0=low, hem=hemf,
                                                   nu=T_["lobes"] * 8 + 1, nv=K["nv"] + 6,
                                                   ease=(K["ease"][0] + T_["more"], K["ease"][1] + T_["more"]), flare=K["flare"], folds=K["folds"],
                                                   mats=(T_["mat"], 1), band=(1, 1), rachis=8, hold=0.018)))
        out["legs"] = piece("cuero_piernas_f_halcon", "halcon", body, rig, skin, [bri, st, pad], [D, Dg, Dp] + fl, keys)
    if "feet" in only:
        Lb, Db = cl.boots_parts(C, skin, Z["boots"])
        cuff = layer(skin, C, cut_legband(C, Z["boot_cuff"]), 0.0045 + 0.0045, NP, mats=(3, 1), sharp=True)
        out["feet"] = piece("cuero_botas_f_halcon", "halcon", body, rig, skin, Lb + [cuff], Db, keys)
    if "head" in only and "chest" in out:
        out["head"] = hood("halcon", out["chest"], body, rig, skin, keys)
    return out


BUILD = {"zarza": zarza, "halcon": halcon}
SLOTS = ("chest", "arms", "legs", "feet", "head")
NAMES = dict(chest="pecho", arms="guantes", legs="piernas", feet="botas", head="capucha")


TRIS = {"zarza": dict(chest=21000, arms=8500, legs=11500, feet=9000, head=10000),       # a whole set under 60.000: 25 full kits
        "halcon": dict(chest=22000, arms=8300, legs=11500, feet=8600, head=9500)}      # on screen cost 25 ms
LIGHT_CAP = 0.006
BUST = ("Bust_35", "Bust_Max", "Bust_Max", "Bust_Max")      # the big bust counts three times (a crease came out across the cups)
HIPS = ("Hips_Wide", "Thighs_Thick", "Glutes_Big", "Thighs_Thin")
COVER = dict(reach=0.014, off=0.0009, rounds=4)     # m: a piece lies this near over the skin it covers; off the skin at least
NO_KEYS = ("Pezon", "Bust_Lift")    # keys these pieces go without: under leather nothing shows, and the game has no lift


def samples(P, T):
    """Skin points to check: vertices, edge middles, triangle centres."""
    return np.concatenate([P[T].reshape(-1, 3), (P[T[:, [0, 1, 2]]] + P[T[:, [1, 2, 0]]]).reshape(-1, 3) / 2, P[T].mean(1)])


def sample_normals(P, T):
    N = samples(bf.vnormals(P, T), T)
    return N / np.maximum(np.linalg.norm(N, axis=1), 1e-9)[:, None]


def covered(X, T, Q, NQ):
    """Where the outermost surface of X, T lies along each sample's normal, from the skin (m; nan: nothing within reach),
    and its triangle. A surface that faces the other way (the other leg's) does not count."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in X], [tuple(t) for t in T])
    out, tri = np.full(len(Q), np.nan), np.full(len(Q), -1)
    c = COVER["reach"]
    for i in range(len(Q)):
        n, d = Vector(NQ[i]), 0.0
        o = Vector(Q[i]) + n * c
        for _ in range(4):
            hit = bvh.ray_cast(o - n * d, -n, 2 * c - d)
            if hit[0] is None:
                break
            d += hit[3]
            if abs(hit[1].dot(n)) > 0.3 and np.cross(X[T[hit[2]][1]] - X[T[hit[2]][0]], X[T[hit[2]][2]] - X[T[hit[2]][0]]) @ NQ[i] > 0:
                out[i], tri[i] = c - d, hit[2]
                break
            d += 1e-5
    return out, tri


def push_out(X, T, Q, NQ):
    """X with the triangles of T pushed until they lie COVER.off over the samples they cover."""
    for _ in range(COVER["rounds"]):
        h, tri = covered(X, T, Q, NQ)
        low = np.where(h < COVER["off"])[0]
        if not len(low):
            break
        need, way = np.zeros(len(X)), np.zeros((len(X), 3))
        for i in low:
            d = COVER["off"] - h[i]
            for v in T[tri[i]]:
                if d > need[v]:
                    need[v], way[v] = d, NQ[i]
        X = X + way * need[:, None]
    return X


def faces_of(ob, cloth=False):
    """Triangles of the piece off the Cloth (or on it) and their materials."""
    me = ob.data
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    m = np.array([me.polygons[t.polygon_index].material_index for t in me.loop_triangles])
    free = me.color_attributes.get("libre")
    hang = np.array([d.color[0] for d in free.data]) > 0 if free else np.zeros(len(me.vertices), bool)
    on = hang[T].any(1) == cloth
    return T[on], m[on]


TOGETHER = (("Hips_Wide", "Thighs_Thick", "Glutes_Big"), ("Weight_Heavy", "Hips_Wide", "Thighs_Thick"), ("Muscle_High", "Arms_Thick", "Shoulders_Wide"))


def recover(ob, skin, body, before):
    """What the collapses left under the skin comes back out, and what hangs over it out of that: in the basis, in every key
    and in the worst ones together (their push shared between them; a key's push adds up with the others' as the skin's own
    moves do). before: the skin samples the dense piece covered."""
    me, (T, m), (Th, _) = ob.data, faces_of(ob), faces_of(ob, True)
    Tc = T[m >= 4]      # the cloth under what hangs
    bk = body.data.shape_keys.key_blocks
    kb = list(me.shape_keys.key_blocks) if me.shape_keys else []
    get = lambda k: np.array([v.co for v in k.data])     # noqa: E731

    def out(X, P, over):
        X = push_out(X, T, samples(P, skin.T)[before], sample_normals(P, skin.T)[before])
        if len(Th) and len(Tc):
            Q, NQ = samples(X, Tc), sample_normals(X, Tc)
            if over is None:
                over = np.where(covered(X, Th, Q, NQ)[0] > 0.0002)[0]
            X = push_out(X, Th, Q[over], NQ[over])
        return X, over
    X0 = get(kb[0]) if kb else np.array([v.co for v in me.vertices])
    B, over = out(X0, skin.P0, None)
    push0, shape, total = B - X0, {}, {}
    for k in kb[1:]:
        X = get(k) + push0
        shape[k.name], _ = out(X, get(bk[k.name]), over)
        total[k.name] = round(float(np.linalg.norm(shape[k.name] - X, axis=1).max()) * 1000, 1)
    for names in TOGETHER:
        own = [n for n in names if n in shape]
        if len(own) < 2:
            continue
        X = B + sum(shape[n] - B for n in own)
        P = skin.P0 + sum(get(bk[n]) - skin.P0 for n in names)
        Y, _ = out(X, P, over)
        total["+".join(own)] = round(float(np.linalg.norm(Y - X, axis=1).max()) * 1000, 1)
        for n in own:
            shape[n] = shape[n] + (Y - X) / len(own)
    me.vertices.foreach_set("co", B.ravel())
    if kb:
        kb[0].data.foreach_set("co", B.ravel())
    for k in kb[1:]:
        k.data.foreach_set("co", shape[k.name].ravel())
    me.update()
    print("TAPAR %s: empuje mas grande (mm) base %.1f %s" % (ob.name, np.linalg.norm(push0, axis=1).max() * 1000, {k: v for k, v in total.items() if v > 0.5}))


ARMS_OUT = (0, 14)      # degrees the arms stand out from the sheets' arms down


def evaluated(ob):
    e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([v.co for v in e.to_mesh().vertices])
    e.to_mesh_clear()
    return X


def over_chest(hood, chest, body, rig):
    """The cape out of the dressed shoulders once both are light, arms down: in the basis, in every key and in the worst ones
    together (a loose sleeve came through it by the hem). Its lining, edges and clasp go with the cloth."""
    me = hood.data
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    T0 = T[np.array([me.polygons[t.polygon_index].material_index for t in me.loop_triangles]) == 0]
    chest.data.calc_loop_triangles()
    Tc = np.array([t.vertices[:] for t in chest.data.loop_triangles])
    cloth = np.unique(T0)
    kd = KDTree(len(cloth))
    for i in cloth:
        kd.insert(me.vertices[i].co, int(i))
    kd.balance()
    own = np.array([kd.find(v.co)[1] for v in me.vertices])
    names = [g.name for g in hood.vertex_groups]
    kb = list(me.shape_keys.key_blocks)
    objs = [body, chest, hood]

    def push(values, down):
        cl.set_keys(objs, values)
        pg.reset_pose(rig)
        fp.arms_down(rig, 1.0)
        for side in (1, -1):        # the game's stance holds the arms a little out
            pg.side(rig, side, "UpperArm", (0, 1, 0), -down)
        bpy.context.view_layer.update()
        X, Y = evaluated(hood), evaluated(chest)
        d = (push_out(X, T0, samples(Y, Tc), sample_normals(Y, Tc)) - X)[own]
        Ms = [np.array(rig.pose.bones[n].matrix @ rig.data.bones[n].matrix_local.inverted())[:3, :3] for n in names]
        for i in np.where(np.abs(d).max(1) > 1e-6)[0]:
            A = sum(Ms[g.group] * g.weight for g in me.vertices[i].groups)
            d[i] = np.linalg.solve(A, d[i])
        return d

    def add(k, d):
        X = np.array([v.co for v in k.data]) + d
        k.data.foreach_set("co", X.ravel())
        if k == kb[0]:
            me.vertices.foreach_set("co", X.ravel())
        me.update()
    total = {}
    for down in ARMS_OUT:
        d0 = push({}, down)
        for k in kb:
            add(k, d0)      # (the basis' push rides along in every key)
        total["base %d" % down] = np.abs(d0).max()
        for k in kb[1:]:
            d = push({k.name: 1.0}, down)
            add(k, d)
            total["%s %d" % (k.name, down)] = np.abs(d).max()
        for ns in TOGETHER:
            mine = [k for k in kb if k.name in ns]
            if len(mine) > 1:
                d = push({n: 1.0 for n in ns}, down)
                total["%s %d" % ("+".join(ns), down)] = np.abs(d).max()
                for k in mine:
                    add(k, d / len(mine))
    cl.set_keys(objs, {})
    pg.reset_pose(rig)
    print("CAPA %s: empuje mas grande (mm) %s" % (hood.name, {k: round(float(v) * 1000, 1) for k, v in total.items() if v > 0.0005}))


def lighten(built, rig, sset, body, skin):
    """Every piece down to its budget, the error measured over the basis, guard, seated, the big bust and the heavy body."""
    P = dict(cl.poses("f"))
    total = [0, 0]
    for s, ob in built.items():
        shapes = ml.shapes_of(ob, rig, (P["guardia"], P["sentada"]), BUST + ("Weight_Heavy",) + (HIPS if s == "legs" else ()))
        if s not in ("head", "arms"):     # (between the fingers the samples saw the next finger and pulled the glove 19 mm)
            h, _ = covered(shapes[0], faces_of(ob)[0], samples(skin.P0, skin.T), sample_normals(skin.P0, skin.T))
        r = ml.lighten(ob, shapes, TRIS[sset][s], cap=LIGHT_CAP, uv_by_vertex=s == "head")
        if s not in ("head", "arms"):
            recover(ob, skin, body, np.where(h > 0.0005)[0])
        total = [total[0] + r[0], total[1] + r[1]]
    if "head" in built and "chest" in built and built["head"].data.shape_keys:
        over_chest(built["head"], built["chest"], body, rig)
    print("JUEGO %s: %d -> %d triangulos" % (sset, *total))


# ------------------------------------------------------------------ checks and shots

SHOT_PX = 1600      # ap.tile renders 420 px squares x resolution_percentage


class Wig:
    """A hairstyle on the head for the sheets: loose, or under the hood by capucha_ligera.tuck_hair (bodied again for every
    body shape: the strands on the chest lie on that bust)."""

    def __init__(self, body, rig, style):
        import abrigo_mago as am
        pg.reset_pose(rig)
        before = set(bpy.data.objects)
        am.sheet_hair(body, style)
        self.new = [o for o in bpy.data.objects if o not in before]
        self.meshes = [o for o in self.new if o.type == "MESH"]
        self.co = [[tuple(v.co) for v in o.data.vertices] for o in self.meshes]
        self.style, self.rig, self.worn = style, rig, None

    def wear(self, hood_ob, garments, tag):
        if self.worn == tag:
            return
        for o, co in zip(self.meshes, self.co):
            o.data.vertices.foreach_set("co", [c for p in co for c in p])
            o.data.update()
        if hood_ob:
            pg.reset_pose(self.rig)
            fp.arms_down(self.rig, 1.0)
            bpy.context.view_layer.update()
            a = ch.hair_out(self.meshes, hood_ob, self.rig)
            n = ch.tuck_hair(self.meshes, hood_ob, garments, self.rig)
            b = ch.hair_out(self.meshes, hood_ob, self.rig)
            print("PELO %s %s: fuera de la capucha %d -> %d de %d puntos, triangulos que la cruzan %d -> %d, %d vertices movidos" % (
                self.style, tag, a[0], b[0], b[1], a[2], b[2], n))
        self.worn = tag

    def remove(self):
        for o in self.new:
            bpy.data.objects.remove(o)


def shots(body, rig, obs, sset, which=None):
    """Big tiles of the worn set, one file each (cuero_hoja.py `recortar` crops them to the figure)."""
    os.makedirs(cl.TILES, exist_ok=True)
    body.hide_render = False
    bf.hide_under(body)
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = round(SHOT_PX / 420 * 100)
    import personajes_galeria as pgal
    P = dict(cl.poses("f") + [("arriba", pgal.pose_overhead)])
    head = next((o for o in obs if "capucha" in o.name), None)
    chest = next((o for o in obs if "pecho" in o.name), None)
    H = 1.70
    wig = [None]

    def shot(name, pose, rz, pivot=0.52, ortho=1.12, keys=cl.BAR[35], hooded=True, style=None):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        if not obs[0].data.shape_keys or len(obs[0].data.shape_keys.key_blocks) < 2:      # built with nokeys
            keys = {}
        style = style or HAIR[0]
        if wig[0] is None or wig[0].style != style:
            if wig[0]:
                wig[0].remove()
            wig[0] = Wig(body, rig, style)
        cl.set_keys([body] + obs, keys)
        worn = head if hooded else None
        wig[0].wear(worn, [o for o in (head, chest, body) if o], "%s %s" % (style, sorted(keys.items())) if worn else "suelto")
        ch.face_shade(body, wig[0].meshes, rig, bool(worn))
        if head:
            head.hide_render = not hooded
        pg.reset_pose(rig)
        P[pose](rig, 1.0)
        ap.tile(rig, rz, "", os.path.join(cl.TILES, "%s_%s.png" % (sset, name)), pivot * H, ortho * H)
    shot("frente", "abajo", 0), shot("espalda", "abajo", 180), shot("34", "abajo", -35), shot("guardia", "guardia", -25)
    shot("capucha", "abajo", -25, 0.865, 0.50), shot("capucha_frente", "abajo", 0, 0.865, 0.46)
    shot("capucha_perfil", "abajo", -90, 0.865, 0.50), shot("capucha_atras", "abajo", 150, 0.85, 0.50)
    shot("perfil", "abajo", -90), shot("34atras", "abajo", 145), shot("paso", "paso", -60), shot("sentada", "sentada", -40, 0.40, 0.95)
    shot("arriba", "arriba", 0, 0.56, 1.25), shot("guardia_atras", "guardia", 150), shot("sincapucha", "abajo", -20, hooded=False)
    shot("sincapucha_atras", "abajo", 160, hooded=False)
    shot("c_pecho", "abajo", -15, 0.72, 0.42), shot("c_cadera", "abajo", -30, 0.52, 0.42), shot("c_bota", "abajo", -30, 0.20, 0.46)
    shot("c_brazo", "T", 0, 0.76, 0.80), shot("c_cadera_atras", "abajo", 160, 0.50, 0.46), shot("c_lado", "abajo", -90, 0.66, 0.46)
    shot("busto100", "abajo", -35, keys=cl.BAR[100]), shot("busto100frente", "abajo", 0, 0.70, 0.60, keys=cl.BAR[100])
    shot("busto100perfil", "abajo", -90, 0.70, 0.60, keys=cl.BAR[100]), shot("pesada", "abajo", -35, keys={"Weight_Heavy": 1.0})
    for st in STYLES:
        for v, rz in (("f", 0), ("q", -30), ("p", -90), ("e", 180)):
            shot("pelo_%s_%s" % (st, v), "abajo", rz, 0.845, 0.44, style=st)
    if wig[0]:
        ch.face_shade(body, wig[0].meshes, rig, False)
        wig[0].remove()
    if head:
        head.hide_render = False
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def game_keys(body):
    """Hips_Wide and Thighs_Thick as the game's body has them (femenina_controles.py remade both): a set built on
    humano_f.blend's own let the skin through at wide hips in Unity."""
    with bpy.data.libraries.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida", "madura", "humano_f_controles.blend")) as (src, dst):
        dst.objects = ["humano_f"]
    other = dst.objects[0]
    assert len(other.data.vertices) == len(body.data.vertices)
    for n in ("Hips_Wide", "Thighs_Thick"):
        co = np.empty(3 * len(other.data.vertices), np.float32)
        other.data.shape_keys.key_blocks[n].data.foreach_get("co", co)
        ref = np.empty_like(co)
        other.data.shape_keys.key_blocks[0].data.foreach_get("co", ref)
        own = np.empty_like(co)
        body.data.shape_keys.key_blocks[0].data.foreach_get("co", own)
        assert np.abs(own - ref).max() < 1e-4, n
        body.data.shape_keys.key_blocks[n].data.foreach_set("co", co)
    bpy.data.objects.remove(other)


def main(args):
    sset = next(s for s in SETS if s in args)
    cl.RARITY = SETS[sset]
    TRIM[0] = PALETTE[sset]["trim_w"]
    kit = os.path.join(ap.OUT, "cuero_ligero_f_%s.blend" % sset)
    which = [a[5:] for a in args if a.startswith("foto=")]
    HAIR[0] = next((a[5:] for a in args if a.startswith("pelo=")), HAIR[0])
    if "export" in args:     # the saved kit: cuero_<piece>_<set>_f.fbx, the kit's naming in Unity (sex last)
        return cl.export(kit, ["cuero_%s_f_%s" % (NAMES[s], sset) for s in SLOTS], lambda n: n.replace("_f_" + sset, "_%s_f" % sset))
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=kit)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["cuero_%s_f_%s" % (NAMES[s], sset)] for s in SLOTS if "cuero_%s_f_%s" % (NAMES[s], sset) in bpy.data.objects]
        if "solomedir" in args:
            skin = bf.Skin(body)
            cl.measure(body, rig, skin, obs, "f", cl.Ctx(skin, rig, "f"))
        else:
            shots(body, rig, obs, sset, which)
        return
    body, rig = pg.open_sex("f")
    game_keys(body)
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    keys = False if "nokeys" in args else [k.name for k in body.data.shape_keys.key_blocks[1:] if not k.name.startswith(NO_KEYS)]
    if "quick" in args:
        keys = [k.name for k in body.data.shape_keys.key_blocks if k.name.startswith("Bust")] + ["Weight_Heavy"]
    only = [a for a in args if a in SLOTS] or SLOTS
    built = BUILD[sset](C, body, rig, skin, keys, only)
    obs = [built[s] for s in SLOTS if s in built]
    if "denso" not in args:
        lighten(built, rig, sset, body, skin)
    sys.stdout.flush()
    if len(only) == len(SLOTS) or "save" in args:
        bpy.ops.wm.save_as_mainfile(filepath=kit)
    if keys and "nomedir" not in args:
        cl.measure(body, rig, skin, obs, "f", C if "chest" in built else None)
        sys.stdout.flush()
    if "nosheet" not in args:
        shots(body, rig, obs, sset, which)
