"""The woman's Brawler set "de la Grulla Carmesi" (light, Monk school, Raro), reusing luchador_grulla's machinery:
deep crimson crossed top with deep V neckline, bare sides, open back with two crossing cords, collar tied at the nape,
waist cord with knot and radiating folds, gold crane embroidery; wide low sash with side knot and two hanging ends over
a black high-cut brief; front and back long panels to mid shin with ivory hems, gold embroidery and `libre` for Unity Cloth;
crimson thigh wraps with left outer knot; crimson arm wraps with gold cord; sandals with shin straps up to below the knee.

    blender --background --factory-startup --python luchador_rara_hydrogen.py -- [nokeys] [nomedir] [nosheet] [denso] [bordar] [foto=...] [px=1200]
    ... -- solohoja [foto=...] [px=1200] | solomedir     (on the saved kit)

Four objects: luchador_rara_{pecho,vendas,piernas,sandalias}_f.
Out: salida/Armaduras/luchador_rara_f.blend, tiles in _tiles_luchador_rara/."""
import math
import os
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
import luchador_grulla as lg

cl, cj, gu, ml = lg.cl, lg.cj, lg.gu, lg.ml
bf, pp, ap, pg, fp, at = lg.bf, lg.pp, lg.ap, lg.pg, lg.fp, lg.at
Deco, lerp, sst = lg.Deco, lg.lerp, bf.smoothstep

RARITY, SETNAME, WEIGHT = "Raro", "de la Grulla Carmesi", "Ligera"
KIT = os.path.join(ap.OUT, "luchador_rara_f.blend")
TILES = os.path.join(ap.OUT, "_tiles_luchador_rara")
NAMES = lg.NAMES
SLOTS = lg.SLOTS

# 0..11 match luchador_grulla's material slots so lg.knot / lg.arms / lg.feet work untouched
JACKET, COLLAR, SASH, PANTS, WRAP, WOOD, STRAW, CORD, CRANE, TAIL, HEM, SEAM = range(12)
GOLD_CORD, PANEL, PANEL_CRANE = 12, 13, 14

CRIMSON = (0.420, 0.040, 0.055)
CRIMSON_DARK = (0.260, 0.028, 0.038)
CRIMSON_WRAP = (0.400, 0.042, 0.056)
IVORY = (0.840, 0.800, 0.720)
GOLD_COL = (0.760, 0.560, 0.200)
GOLD_EMB = ((0.880, 0.700, 0.240), (0.600, 0.420, 0.120), (0.980, 0.880, 0.520))
BRIEF_COL = (0.055, 0.055, 0.065)

Z_BOT, Z_CORD, V_LOW = 1.138, 1.152, 1.192
CHEST_KNOT_T = -0.52
COLLAR_W, COLLAR_T = 0.022, 0.0015
HEM_W, HEM_T, PANEL_INSET = 0.0080, 0.0014, 0.0060
CHEST_CRANE = (0.085, 1.278, 0.087)       # x, z, box size (m) on upper front left panel (60% size)

SASH_H = (0.040, 0.125)                   # m over crotch: 85 mm tall, horizontal top and bottom
KNOT = 1.08                               # rad, side knot on her left hip
TAILS = (0.30, 0.23)
TAIL_W = 0.074
TAIL_LEAN = (0.11, -0.05)
PANEL_TOP, PANEL_HEM = 0.907, 0.320       # tucked 15 mm above sash lower edge to mid shin (m)
PANEL_W = (0.200, 0.260)                  # m width at top and bottom
PANEL_BOX_H = 0.320                       # m height of embroidered panel canvas
THIGH_Z = (0.640, 0.740)
SHIN_Z = (0.128, 0.452)

CHEST_TRIS, LEGS_TRIS = 7400, 2600
LIGHT_CAP = 0.0014
Y_AX, Z_AX, X_AX = lg.Y_AX, lg.Z_AX, lg.X_AX


# ------------------------------------------------------------------ materials and UVs

def mats(_set=None):
    pre = "luchador_rara_"
    base = dict(at.DECOR_BORDE, **cj.LINEN)
    base.update(emit=0.0, mix=0.58, grain=4.5, rough=(0.75, 1.0), rep=5.0, nor=2.0)
    mk = lambda n, col, sheen=0.15, **kw: pp.pbr_mat(pre + n, dict(base, col=col, **kw), sheen=sheen)  # noqa: E731
    jacket = mk("chaqueta", CRIMSON)
    sash = mk("faja", CRIMSON)
    panel = mk("pano", CRIMSON)
    ivory = mk("marfil", IVORY)
    brief = mk("calzon", BRIEF_COL, src="denim_fabric_06", rep=3.0, nor=1.8, mix=0.40, grain=3.0)
    wrap = mk("venda", CRIMSON_WRAP, 0.12, src="hessian_230", rep=7.0, nor=1.6, mix=0.40, grain=3.0)
    wood = mk("madera", (0.18, 0.08, 0.04), 0.0, src="brown_leather", rep=9.0, nor=0.8, mix=0.6, grain=3.5, rough=(0.30, 0.60))
    straw = mk("paja", (0.50, 0.38, 0.20), 0.0, src="poly_wool_herringbone", rep=9.0, nor=2.6, mix=0.75, grain=4.0)
    cord = mk("correa", CRIMSON_DARK, 0.10, src="hessian_230", rep=9.0, nor=2.0, mix=0.6, grain=3.5)
    seam = mk("costura", CRIMSON_DARK)
    gold_cord = mk("cordon_oro", GOLD_COL, 0.35, src="hessian_230", rep=9.0, nor=2.0, mix=0.55, grain=3.5, rough=(0.35, 0.65))
    for m in (jacket, sash, panel, ivory, brief):
        adornos.wrinkle(m)

    def stitched(name, under, w, h, draw, tag=""):
        key = pre + name
        out = {k: os.path.join(pp.MAPS, "%s_%s.png" % (key + tag, k)) for k in ("base", "ms", "nor")}
        if not all(os.path.exists(x) for x in out.values()) or "bordar" in sys.argv:
            cv = lg.Cloth2K(lg.maps_of(under), 5.0, w, h)
            draw(cv)
            cv.save(out)
        return pp.pbr_mat(key, dict(maps=out, rep=1.0, nor=2.0, metal=0.0, emit=0.0, col=(0.5, 0.5, 0.5)), sheen=0.15)

    def on_collar(cv):
        for i in range(3):
            lg.feather(cv, 0.006 + i * 0.04, 0.0095 if i % 2 else 0.0145, 0.28 if i % 2 else -0.28, 0.025, 0.0038,
                       GOLD_EMB[0], GOLD_EMB[1], IVORY, wrap=0.12)
        for y in (0.0028, COLLAR_W - 0.0028):
            cv.leaf([(-0.01, y), (0.13, y)], lambda t: 0.0007, GOLD_EMB[0])

    def on_tail(cv):
        lg.crane(cv, 0.048, 0.088, 0.245, GOLD_EMB)
        for y, c in ((0.044, IVORY), (0.049, GOLD_EMB[0])):
            cv.leaf([(-0.01, y), (0.11, y)], lambda t: 0.0008, c)

    def on_panel(cv):
        lg.crane(cv, PANEL_W[1] * 0.50, 0.140, 0.56, GOLD_EMB)
        for y, c in ((0.032, GOLD_EMB[0]), (0.038, IVORY)):
            cv.leaf([(-0.01, y), (PANEL_W[1] + 0.01, y)], lambda t: 0.0009, c)

    crane_m = stitched("grulla_pecho", jacket, CHEST_CRANE[2], CHEST_CRANE[2],
                       lambda cv: lg.crane(cv, CHEST_CRANE[2] * 0.50, CHEST_CRANE[2] * 0.44, 0.36 * 0.60, GOLD_EMB), tag="_60")
    collar_m = stitched("cuello_plumas", ivory, 0.12, COLLAR_W, on_collar)
    tail_m = stitched("faja_plumas", sash, 0.100, 0.42, on_tail)
    panel_m = stitched("pano_grulla", panel, PANEL_W[1], PANEL_BOX_H, on_panel)
    return [jacket, collar_m, sash, brief, wrap, wood, straw, cord, crane_m, tail_m, ivory, seam, gold_cord, panel, panel_m]


def own_uv(ob):
    """Restores grid/panel UVs (uv_propia) and lays out chest cloth + embroidery UVs after world_uv/malla_ligera."""
    me = ob.data
    uv = np.zeros(len(me.vertices) * 3)
    me.attributes["uv_propia"].data.foreach_get("vector", uv)
    uv = uv.reshape(-1, 3)
    layer = me.uv_layers.active.data
    slot = ob.name.split("_")[2]
    for p in me.polygons:
        q = uv[list(p.vertices)]
        if (q[:, 0] > -8).all() and p.material_index not in (PANEL, HEM):
            q = q.copy()
            if q[0, 2] > 0 and np.ptp(q[:, 0]) > q[0, 2] / 2:
                q[q[:, 0] < q[:, 0].max() - q[0, 2] / 2, 0] += q[0, 2]
            for li, x in zip(p.loop_indices, q):
                layer[li].uv = x[:2]
        elif p.material_index == JACKET and abs(p.normal.z) < 0.75 and slot == NAMES["chest"]:
            pts = np.array([me.vertices[v].co for v in p.vertices])
            t = np.arctan2(pts[:, 0], -(pts[:, 1] - 0.03))
            t = np.where(t < t.max() - math.pi, t + 2 * math.pi, t)
            for li, a, z in zip(p.loop_indices, t, pts[:, 2]):
                layer[li].uv = (0.155 * a, z)
        elif p.material_index == CRANE:
            for li, vi in zip(p.loop_indices, p.vertices):
                c = me.vertices[vi].co
                layer[li].uv = ((c.x - CHEST_CRANE[0]) / CHEST_CRANE[2] + 0.5, (c.z - CHEST_CRANE[1]) / CHEST_CRANE[2] + 0.5)


def piece(slot, body, rig, skin, layers, decos, keys):
    cj.mats = mats
    ob = cj.piece("luchador_rara_%s_f" % NAMES[slot], "rara", body, rig, skin, layers, decos, keys)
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


def lighten(ob, rig, target):
    """malla_ligera on the layers only; decos and hanging panels stay whole via `libre` swap."""
    keep = lg.own_uv
    lg.own_uv = own_uv
    try:
        lg.lighten(ob, rig, target)
    finally:
        lg.own_uv = keep


# ------------------------------------------------------------------ chest: crossed panels, collar, cords, back X-lacing

class PanelCloth(bf.Cloth):
    """Under-bust vertical bridge without horizontal cross-cleavage bridging; 12 mm Gaussian tip relaxation."""

    def hull_map(self, P):
        ax = np.array(pp.AXIS)
        T_t = self.skin.T[self.keep[self.skin.T].all(1)]
        bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T_t])
        R = np.zeros((len(self.zs), bf.NT))
        for i, z in enumerate(self.zs):
            for j, t in enumerate(self.ts):
                d = Vector((math.sin(t), -math.cos(t), 0.0))
                hit = bvh.ray_cast(Vector((ax[0], ax[1], z)) + d * 0.40, -d, 0.40)
                R[i, j] = 0.40 - hit[3] if hit[0] is not None else 0.0
        R = np.maximum(R, 0.5 * (np.roll(R, 1, 1) + np.roll(R, -1, 1)) - 0.002)
        z0 = self.M["crotch"]
        iz = np.where((self.zs >= z0 + 0.25) & (self.zs <= z0 + 0.48))[0]
        if len(iz):
            for side_m in (1, -1):
                jt = np.where((self.ts * side_m >= 0.15) & (self.ts * side_m <= 1.05))[0]
                if not len(jt):
                    continue
                sub_fwd = R[np.ix_(iz, jt)] * np.cos(self.ts[jt])[None, :]
                a_max, b_max = np.unravel_index(np.argmax(sub_fwd), sub_fwd.shape)
                i_tip, j_tip = iz[a_max], jt[b_max]
                r_tip = max(float(R[i_tip, j_tip]), 0.12)
                dz = self.zs[:, None] - self.zs[i_tip]
                dt = (np.remainder(self.ts[None, :] - self.ts[j_tip] + math.pi, 2 * math.pi) - math.pi) * r_tip
                w_tip = np.exp(-0.5 * (dz * dz + dt * dt) / (0.012 ** 2))
                w_tip *= (w_tip > 0.01)
                R_s = R.copy()
                for _ in range(4):
                    p = np.pad(R_s, ((1, 1), (0, 0)), mode="edge")
                    nb = 0.5 * R_s + 0.125 * (p[:-2] + p[2:] + np.roll(R_s, 1, 1) + np.roll(R_s, -1, 1))
                    R_s = R_s + w_tip * (nb - R_s)
                R = np.maximum(R, R_s)
        self.H = R.copy()
        k = int(bf.BRIDGE_V / bf.DZ)
        off = np.arange(-k, k + 1)
        cap = np.sqrt(np.maximum(bf.BRIDGE_V ** 2 - (off * bf.DZ) ** 2, 0))
        pad = np.pad(R, ((k, k), (0, 0)), mode="edge")
        D = np.max([pad[k + o:k + o + len(R)] + c for o, c in zip(off, cap)], 0)
        padD = np.pad(D, ((k, k), (0, 0)), mode="edge")
        C = np.min([padD[k + o:k + o + len(R)] - c for o, c in zip(off, cap)], 0)
        return np.maximum(C, R)

    def lift_r(self, Rm, G):
        r, share = super().lift_r(Rm, G)
        if hasattr(self, "G0_z") and len(G) == len(self.G0_z):
            share = share * sst(Z_CORD - 0.002, Z_CORD + 0.018, self.G0_z)
        return r, share


def panel_layer(skin, C, cut, ease, NP, **kw):
    keep = bf.BORDER_SMOOTH
    bf.BORDER_SMOOTH = 8
    L = cj.Even(skin, C.M, cut, ease, sharp=False, trim=0, **kw)
    bf.BORDER_SMOOTH = keep
    L.cl.__class__ = PanelCloth
    L.cl.G0_z = bf.mix(L.cl.S, skin.P0, L.cl.n)[:, 2]
    L.shape(skin.P0, NP)
    return L


def catmull_rom_resample_n(P, n_out=None, step=0.005):
    """Resamples a 2D or 3D polyline using a centripetal Catmull-Rom spline at uniform arc length."""
    P = np.asarray(P, float)
    if len(P) >= 2:
        keep = np.concatenate([[True], np.linalg.norm(np.diff(P, axis=0), axis=1) > 1e-6])
        P = P[keep]
    if len(P) < 2:
        n_ = n_out or 2
        return np.repeat(P[:1], n_, 0), np.zeros(n_)
    if len(P) == 2:
        L = float(np.linalg.norm(P[1] - P[0]))
        n_ = n_out or max(int(round(L / step)), 4) + 1
        u = np.linspace(0.0, 1.0, n_)
        return P[0] + (P[1] - P[0]) * u[:, None], u * L
    P_pad = np.vstack([2.0 * P[0] - P[1], P, 2.0 * P[-1] - P[-2]])
    segs = []
    for k in range(len(P) - 1):
        p0, p1, p2, p3 = P_pad[k], P_pad[k + 1], P_pad[k + 2], P_pad[k + 3]
        dt01 = max(float(np.linalg.norm(p1 - p0)) ** 0.5, 1e-4)
        dt12 = max(float(np.linalg.norm(p2 - p1)) ** 0.5, 1e-4)
        dt23 = max(float(np.linalg.norm(p3 - p2)) ** 0.5, 1e-4)
        t0, t1, t2, t3 = 0.0, dt01, dt01 + dt12, dt01 + dt12 + dt23
        ts = np.linspace(t1, t2, 12, endpoint=(k == len(P) - 2))[:, None]
        A1 = (t1 - ts) / dt01 * p0 + (ts - t0) / dt01 * p1
        A2 = (t2 - ts) / dt12 * p1 + (ts - t1) / dt12 * p2
        A3 = (t3 - ts) / dt23 * p2 + (ts - t2) / dt23 * p3
        B1 = (t2 - ts) / (t2 - t0) * A1 + (ts - t0) / (t2 - t0) * A2
        B2 = (t3 - ts) / (t3 - t1) * A2 + (ts - t1) / (t3 - t1) * A3
        segs.append((t2 - ts) / dt12 * B1 + (ts - t1) / dt12 * B2)
    Q = np.vstack(segs)
    s = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))])
    n_ = n_out or max(int(round(s[-1] / step)), 4) + 1
    u = np.linspace(0.0, s[-1], n_)
    return np.stack([np.interp(u, s, Q[:, d]) for d in range(P.shape[1])], 1), u


def poly_sdf(U, Z, pts, sign_in=1.0):
    """Signed distance (m) in (u, z) to a polyline pts; sign_in * (dz, -du) points inside."""
    P = np.array([(t * 0.130, z) for t, z in pts], float)
    Q = np.stack([U, Z], 1)
    best = np.full(len(Q), 1e9)
    sgn = np.ones(len(Q))
    en = []
    for k in range(len(P) - 1):
        d = P[k + 1] - P[k]
        en.append(np.array((d[1], -d[0])) / max(np.hypot(*d), 1e-9) * sign_in)
    vn = [en[0]] + [cl.unit(en[k - 1] + en[k]) for k in range(1, len(en))] + [en[-1]]
    for k in range(len(P) - 1):
        d = P[k + 1] - P[k]
        L2 = max(float(d @ d), 1e-12)
        u = np.clip(((Q - P[k]) @ d) / L2, 0.0, 1.0)
        proj = P[k] + u[:, None] * d
        r = np.linalg.norm(Q - proj, axis=1)
        n = np.where((u <= 1e-5)[:, None], vn[k], np.where((u >= 1.0 - 1e-5)[:, None], vn[k + 1], en[k]))
        m = r < best
        best[m] = r[m]
        sgn[m] = np.where(((Q[m] - proj[m]) * n[m]).sum(1) >= 0, 1.0, -1.0)
    return best * sgn


INNER_RAW = ((-0.68, 1.160), (-0.42, 1.170), (0.0, V_LOW), (0.140, 1.244), (0.280, 1.305), (0.440, 1.376), (0.600, 1.408), (0.760, 1.414))
OUTER_RAW = ((0.760, 1.414), (0.94, 1.404), (1.06, 1.355), (1.08, 1.245), (1.32, 1.196), (1.75, 1.186), (2.34, 1.174))


def _spline_tz(pts, n_out=64):
    P_uz = np.array([(t * 0.130, z) for t, z in pts], float)
    S_uz, _ = catmull_rom_resample_n(P_uz, n_out=n_out)
    return tuple((float(u / 0.130), float(z)) for u, z in S_uz)


INNER_PTS = _spline_tz(INNER_RAW, 64)
OUTER_PTS = _spline_tz(OUTER_RAW, 64)


def _fillet_min(a, b, r=0.010):
    return np.where((a < r) & (b < r), r - np.hypot(r - a, r - b), np.minimum(a, b))


def cut_panel(C, side):
    """Crossed top panel for `side` (+1 left / top, -1 right / under): inset 6 mm under the neck band, smooth fillet corners."""
    def d(P, w):
        t = np.arctan2(P[:, 0], -(P[:, 1] + C.M["hipf"])) * side
        u = t * 0.130
        z = P[:, 2]
        dd = poly_sdf(u, z, INNER_PTS, 1.0) - PANEL_INSET
        dd = np.minimum(dd, poly_sdf(u, z, OUTER_PTS, 1.0))
        dx_w = (t + 0.68) * 0.130
        dx_b = (2.34 - t) * 0.130
        dz_b = z - (Z_BOT + 0.010 * sst(1.30, 2.34, t))
        dd = np.minimum(dd, _fillet_min(dx_w, dz_b, 0.010))
        dd = np.minimum(dd, _fillet_min(dx_b, dz_b, 0.010))
        dd = np.minimum(dd, 1.425 - z)
        dd = np.minimum(dd, (0.62 - w("Neck")) * 0.05)
        return cl.no_limbs(dd, w, 0.44)
    return d


def panel_folds(C, side):
    """Visible 2-3 mm folds radiating from the waist knot and nape to the cups; left panel lifts cleanly over right."""
    kx = CHEST_KNOT_T * 0.130

    def extra(G):
        t = np.arctan2(G[:, 0], -(G[:, 1] + C.M["hipf"]))
        ang = t * 0.130
        z = G[:, 2]
        front = G[:, 1] < 0.04
        # gentle gather above the waist cord
        o = 0.0018 * np.exp(-((z - Z_CORD - 0.020) / 0.015) ** 2) * (0.5 + 0.5 * np.sin(20 * t + 1.1 * np.sin(3 * t)))
        # 6 folds radiating from the waist knot into the lower/mid cups
        rays = [
            ((kx, Z_CORD + 0.004), (kx - 0.055, Z_CORD + 0.078), 0.0085, 0.0025),
            ((kx, Z_CORD + 0.004), (kx - 0.008, Z_CORD + 0.108), 0.0085, 0.0027),
            ((kx, Z_CORD + 0.005), (kx + 0.052, Z_CORD + 0.118), 0.0090, 0.0028),
            ((kx, Z_CORD + 0.005), (kx + 0.105, Z_CORD + 0.126), 0.0095, 0.0029),
            ((kx, Z_CORD + 0.004), (kx + 0.148, Z_CORD + 0.100), 0.0095, 0.0027),
            ((kx, Z_CORD + 0.003), (kx + 0.178, Z_CORD + 0.058), 0.0090, 0.0024),
        ]
        # 6 folds radiating from the nape/shoulder down into each cup
        rays += [
            ((side * 0.078, 1.412), (side * 0.030, 1.305), 0.0075, 0.0023),
            ((side * 0.088, 1.414), (side * 0.048, 1.280), 0.0080, 0.0026),
            ((side * 0.098, 1.415), (side * 0.068, 1.262), 0.0085, 0.0028),
            ((side * 0.108, 1.414), (side * 0.090, 1.266), 0.0085, 0.0027),
            ((side * 0.118, 1.412), (side * 0.112, 1.284), 0.0080, 0.0025),
            ((side * 0.125, 1.408), (side * 0.134, 1.310), 0.0075, 0.0022),
        ]
        X = np.stack([ang, z], 1)
        for a_, b_, w, h in rays:
            a_, b_ = np.array(a_), np.array(b_)
            ab = b_ - a_
            u = np.clip(((X - a_) @ ab) / (ab @ ab), 0, 1)
            r = np.linalg.norm(X - a_ - u[:, None] * ab, axis=1)
            o += np.where(front, h * np.sin(math.pi * np.clip(u, 0.02, 0.98)) ** 0.65 * np.exp(-(r / (w * (0.65 + 0.70 * u))) ** 2), 0.0)
        if side > 0:
            over = sst(0.95, 0.45, t) * (1 - sst(1.22, 1.32, z))
            o = o + 0.0036 * over
        else:
            under = sst(-0.14, 0.22, t) * (1 - sst(1.22, 1.31, z))
            o = o * (1 - 0.85 * under) - 0.0006 * under
        return o
    return extra


def boundary_loop(L):
    """Ordered single closed boundary vertex loop of a panel layer."""
    nb = {}
    for a, b in L.cl.hem_edges:
        nb.setdefault(int(a), []).append(int(b))
        nb.setdefault(int(b), []).append(int(a))
    best = []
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
        if len(loop) > len(best):
            best = loop
    return best


def _closed_ribbon_faces(n_rows, n_prof, mat_top, mat_bot, flip=False):
    """Quad faces for a closed n_rows x n_prof ribbon loop (top faces 0..3, rim/underside faces 4..7)."""
    faces = []
    idx = lambda i, j: i * n_prof + (j % n_prof)  # noqa: E731
    for i in range(n_rows - 1):
        for j in range(n_prof):
            m = mat_top if j < 4 else mat_bot
            sm = (j < 4) or (j in (5, 6))
            q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
            faces.append((q[::-1] if flip else q, m, q, sm))
    for i_end, rev in ((0, False), (n_rows - 1, True)):
        q0 = (idx(i_end, 0), idx(i_end, 1), idx(i_end, 7))
        q1 = (idx(i_end, 1), idx(i_end, 3), idx(i_end, 5), idx(i_end, 7))
        q2 = (idx(i_end, 1), idx(i_end, 2), idx(i_end, 3))
        q3 = (idx(i_end, 3), idx(i_end, 4), idx(i_end, 5))
        q4 = (idx(i_end, 5), idx(i_end, 6), idx(i_end, 7))
        for q in (q0, q1, q2, q3, q4):
            qc = q[::-1] if (rev ^ flip) else q
            faces.append((qc, mat_bot, qc, False))
    return faces


def _ribbon_frame(G, N, border_ids, N_pts, near_r=0.045):
    """Rebuilds a smoothed border polyline (5 Laplacian passes, fixed ends) and its orthonormal (nrm, tan, side_v) frame."""
    P_b = G[border_ids].copy()
    N_b = N[border_ids].copy()
    for _ in range(5):
        P_b[1:-1] = 0.5 * P_b[1:-1] + 0.25 * (P_b[2:] + P_b[:-2])
        N_b[1:-1] = 0.5 * N_b[1:-1] + 0.25 * (N_b[2:] + N_b[:-2])
    s_b = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_b, axis=0), axis=1))])
    q = np.linspace(0.0, s_b[-1], N_pts)
    P_edge = np.stack([np.interp(q, s_b, P_b[:, d]) for d in range(3)], 1)
    nrm = np.stack([np.interp(q, s_b, N_b[:, d]) for d in range(3)], 1)
    for _ in range(8):
        nrm[1:-1] = 0.5 * nrm[1:-1] + 0.25 * (nrm[2:] + nrm[:-2])
    nrm /= np.maximum(np.linalg.norm(nrm, axis=1), 1e-9)[:, None]
    tan = np.gradient(P_edge, axis=0)
    tan -= nrm * (tan * nrm).sum(1)[:, None]
    tan /= np.maximum(np.linalg.norm(tan, axis=1), 1e-9)[:, None]
    side_v = np.cross(nrm, tan)
    side_v /= np.maximum(np.linalg.norm(side_v, axis=1), 1e-9)[:, None]
    mid_i = len(P_edge) // 2
    near_pts = G[np.linalg.norm(G - P_edge[mid_i], axis=1) < near_r]
    if len(near_pts) and (side_v[mid_i] @ (near_pts.mean(0) - P_edge[mid_i])) < 0:
        side_v = -side_v
    for _ in range(6):
        side_v[1:-1] = 0.5 * side_v[1:-1] + 0.25 * (side_v[2:] + side_v[:-2])
        side_v -= nrm * (side_v * nrm).sum(1)[:, None]
        side_v /= np.maximum(np.linalg.norm(side_v, axis=1), 1e-9)[:, None]
    return P_edge, nrm, tan, side_v, q


def _sample_ribbon_heights(P_edge, side_v, nrm, w_top, G, N, T, bvh_L, bvh_sk):
    """Samples panel and skin heights along nrm across the ribbon width via ray cast + nearest-with-normal."""
    n_pts, n_col = w_top.shape
    h_surf = np.zeros((n_pts, n_col))
    h_skin = np.zeros((n_pts, n_col))
    for i in range(n_pts):
        n = nrm[i]
        n_v = Vector(n)
        for j in range(n_col):
            q_ij = P_edge[i] + side_v[i] * w_top[i, j]
            hr_s = bvh_sk.ray_cast(Vector(q_ij) + n_v * 0.035, -n_v, 0.065)
            if hr_s[0] is not None and (np.array(hr_s[1]) @ n) > 0.15:
                hs = (np.array(hr_s[0]) - q_ij) @ n
            else:
                loc_sk, nn_sk, _, _ = bvh_sk.find_nearest(Vector(q_ij))
                if loc_sk is not None:
                    nn_s = np.array(nn_sk)
                    hs = ((np.array(loc_sk) - q_ij) @ nn_s / (n @ nn_s)) if (nn_s @ n) > 0.25 else ((np.array(loc_sk) - q_ij) @ n)
                else:
                    hs = -0.005
            h_skin[i, j] = hs

            hl_ray = None
            hr_l = bvh_L.ray_cast(Vector(q_ij) + n_v * 0.035, -n_v, 0.065)
            if hr_l[0] is not None:
                hit_p = np.array(hr_l[0])
                tri_h = T[hr_l[2]]
                n_hit = cl.unit((N[tri_h] * bf.bary_of(G, tri_h, hit_p)[:, None]).sum(0))
                if (n_hit @ n) > 0.15:
                    hl_ray = (hit_p - q_ij) @ n

            hl_near = -1e9
            loc_L, _, fi_L, d_L = bvh_L.find_nearest(Vector(q_ij))
            if loc_L is not None and d_L < 0.015:
                loc_a = np.array(loc_L)
                tri_n = T[fi_L]
                n_loc = cl.unit((N[tri_n] * bf.bary_of(G, tri_n, loc_a)[:, None]).sum(0))
                if (n_loc @ n) > 0.25:
                    hl_near = (loc_a - q_ij) @ n_loc / (n @ n_loc)

            if hl_ray is not None:
                hl = max(hl_ray, hl_near) if d_L < 0.004 else hl_ray
            else:
                hl = hl_near if hl_near > -1e8 else hs
            h_surf[i, j] = max(hl, hs)
    h_raw = h_surf.copy()
    for _ in range(3):
        h_surf[1:-1] = 0.5 * h_surf[1:-1] + 0.25 * (h_surf[2:] + h_surf[:-2])
    h_surf = np.maximum(h_surf, h_raw)
    return h_surf, h_skin


def _guard_panel_clearance(V_top, nrm, G, N, T, bvh_L, min_clear=0.0015, skip_mask=None):
    """Lifts any top ribbon vertex within `min_clear` of the panel surface of that key (ray + nearest-with-normal)."""
    n_pts, n_col, _ = V_top.shape
    for i in range(n_pts):
        n = nrm[i]
        n_v = Vector(n)
        for j in range(n_col):
            if skip_mask is not None and skip_mask[i, j]:
                continue
            v = V_top[i, j]
            hr = bvh_L.ray_cast(Vector(v) + n_v * 0.025, -n_v, 0.050)
            if hr[0] is not None:
                hit_p = np.array(hr[0])
                tri_h = T[hr[2]]
                n_hit = cl.unit((N[tri_h] * bf.bary_of(G, tri_h, hit_p)[:, None]).sum(0))
                if (n_hit @ n) > 0.15:
                    cl_r = (v - hit_p) @ n
                    if cl_r < min_clear:
                        v = v + n * (min_clear - cl_r)
            loc_L, _, fi_L, d_L = bvh_L.find_nearest(Vector(v))
            if loc_L is not None and d_L < 0.004:
                loc_a = np.array(loc_L)
                tri_n = T[fi_L]
                n_loc = cl.unit((N[tri_n] * bf.bary_of(G, tri_n, loc_a)[:, None]).sum(0))
                if (n_loc @ n) > 0.25:
                    cl_n = (v - loc_a) @ n_loc
                    if cl_n < min_clear:
                        v = v + n * min((min_clear - cl_n) / (n @ n_loc), 0.006)
            V_top[i, j] = v


class SplineCollar(lg.Pad):
    """22 mm ivory neck band along the smoothed panel neckline border, narrowing to 9 mm over the last 60 mm at the nape."""
    F_TOP = np.array([0.0, 0.22, 0.50, 0.78, 1.0])
    H_TOP = np.array([0.0016, 0.0018, 0.0019, 0.0018, 0.0016])
    F_BOT = np.array([0.82, 0.50, 0.18])

    def __init__(self, layer, ghost, C, side, is_top, top_layer=None):
        super().__init__(layer)
        self.ghost, self.skin, self.hipf = ghost, ghost.skin, C.M["hipf"]
        self.side, self.is_top, self.top_layer = side, is_top, top_layer
        self.sk_tris = self.skin.T[(self.skin.P0[self.skin.T][:, :, 2] > 1.05).any(1) & (self.skin.warm[self.skin.T] < 0.5).all(1)]
        G0, T = layer.base[0], layer.cl.T
        bvh0 = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T])
        loop = np.array(boundary_loop(layer))
        m = len(loop)
        P_lp = G0[loop]
        t_lp = np.arctan2(P_lp[:, 0], -(P_lp[:, 1] + self.hipf)) * side
        t_start = -0.64 if is_top else -0.24
        z_start = (Z_CORD - 0.004) if is_top else 1.178
        i0 = int(np.argmin(np.hypot(t_lp - t_start, (P_lp[:, 2] - z_start) / 0.13)))
        i1 = int(np.argmin(np.hypot(t_lp - 0.72, (P_lp[:, 2] - 1.410) / 0.13)))
        arc_a = np.roll(loop, -i0)[:(i1 - i0) % m + 1]
        arc_b = np.roll(loop, -i1)[:(i0 - i1) % m + 1]
        ta = np.arctan2(G0[arc_a, 0], -(G0[arc_a, 1] + self.hipf)) * side
        tb = np.arctan2(G0[arc_b, 0], -(G0[arc_b, 1] + self.hipf)) * side
        ids = arc_b if tb.max() < ta.max() else arc_a
        if G0[ids[0], 2] > G0[ids[-1], 2]:
            ids = ids[::-1]
        self.border_ids = ids
        P_b0 = G0[self.border_ids].copy()
        for _ in range(5):
            P_b0[1:-1] = 0.5 * P_b0[1:-1] + 0.25 * (P_b0[2:] + P_b0[:-2])
        s_b0 = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_b0, axis=0), axis=1))])
        self.N_pts = max(int(round(s_b0[-1] / 0.006)) + 1, 16)
        self.n_prof = 8
        G_top0 = top_layer.base[0] if top_layer is not None else None
        V0, nrm0, q0_len = self._build(G0, layer.base[1], self.skin.P0, G_top0)
        self.off = [0.0] * len(V0)
        self.uv = np.zeros((self.N_pts, self.n_prof, 3))
        self.uv[..., 0] = (q0_len / 0.12)[:, None]
        f_all = np.concatenate([self.F_TOP, self.F_BOT])
        self.uv[..., 1] = f_all[None, :]
        self.uv = [tuple(x) for x in self.uv.reshape(-1, 3)]
        v_hits = [bvh0.find_nearest(Vector(p)) for p in V0]
        self.v_tri = np.array([T[k] for _, _, k, _ in v_hits])
        self.v_bary = np.array([bf.bary_of(G0, t, np.array(loc)) for t, (loc, _, _, _) in zip(self.v_tri, v_hits)])
        raw_faces = _closed_ribbon_faces(self.N_pts, self.n_prof, COLLAR, HEM, flip=False)
        turned = lg.face_out([(q, m) for q, m, _, _ in raw_faces], V0, nrm0)
        self.f = [(qt, m, ref, sm) for (qt, m), (_, _, ref, sm) in zip(turned, raw_faces)]

    def _build(self, G, N, P_sk, G_top=None):
        T = self.L.cl.T
        P_edge, nrm, tan, side_v, q = _ribbon_frame(G, N, self.border_ids, self.N_pts, near_r=0.045)
        bvh_L = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
        bvh_sk = BVHTree.FromPolygons([tuple(p) for p in P_sk], [tuple(t) for t in self.sk_tris])
        bvh_top = BVHTree.FromPolygons([tuple(p) for p in G_top], [tuple(t) for t in self.top_layer.cl.T]) if G_top is not None else None

        t_nar = sst(0.060, 0.0, q[-1] - q)
        w_in = np.full(self.N_pts, -0.0020)
        w_out = 0.0200 * (1.0 - t_nar) + 0.0070 * t_nar
        w_top = w_in[:, None] + (w_out - w_in)[:, None] * self.F_TOP[None, :]
        w_bot = w_in[:, None] + (w_out - w_in)[:, None] * self.F_BOT[None, :]

        h_surf, h_skin = _sample_ribbon_heights(P_edge, side_v, nrm, w_top, G, N, T, bvh_L, bvh_sk)

        # Keep under-panel collar (DR) at least 1.8 mm beneath top panel (LL) only where LL directly covers it
        h_cap = np.full((self.N_pts, 5), 1.0)
        if bvh_top is not None and not self.is_top:
            t_p = np.arctan2(P_edge[:, 0], -(P_edge[:, 1] + self.hipf))
            cross_m = (t_p > -0.18) & (P_edge[:, 2] < 1.25)
            for i in np.where(cross_m)[0]:
                n_v = Vector(nrm[i])
                for j in range(5):
                    q_ij = P_edge[i] + side_v[i] * w_top[i, j]
                    ht = bvh_top.ray_cast(Vector(q_ij) + n_v * 0.035, -n_v, 0.065)
                    if ht[0] is not None and (np.array(ht[1]) @ nrm[i]) > 0.15:
                        h_cap[i, j] = min(h_cap[i, j], (np.array(ht[0]) - q_ij) @ nrm[i] - 0.0018)

        V_grid = np.zeros((self.N_pts, self.n_prof, 3))
        N_grid = np.zeros((self.N_pts, self.n_prof, 3))
        for j, ht in enumerate(self.H_TOP):
            h_eff = np.maximum(h_surf[:, j] + ht, h_skin[:, j] + ht)
            h_eff = np.maximum(np.minimum(h_eff, h_cap[:, j]), h_skin[:, j] + 0.0003)
            V_grid[:, j] = P_edge + side_v * w_top[:, j:j + 1] + nrm * h_eff[:, None]
            N_grid[:, j] = nrm
        _guard_panel_clearance(V_grid[:, :5], nrm, G, N, T, bvh_L, min_clear=0.0015, skip_mask=(h_cap < 0.5))
        for j, (j_ref, dh) in enumerate(((3, -0.0001), (2, -0.0001), (1, 0.0001)), start=5):
            h_b = np.maximum(np.minimum(h_surf[:, j_ref] + dh, h_cap[:, j_ref] - 0.0004), h_skin[:, j_ref] + 0.0002)
            V_grid[:, j] = P_edge + side_v * w_bot[:, j - 5:j - 4] + nrm * h_b[:, None]
            N_grid[:, j] = -nrm

        p_end = V_grid[-1, 2] - nrm[-1] * self.H_TOP[2]
        self.end_frame = (p_end.copy(), side_v[-1].copy(), nrm[-1].copy(), tan[-1].copy(), float(q[-1]))
        return V_grid.reshape(-1, 3), N_grid.reshape(-1, 3), q

    def place(self):
        G_top = self.top_layer.last[0] if self.top_layer is not None else None
        V, _, _ = self._build(self.L.last[0], self.L.last[1], self.ghost.last[0], G_top)
        return V

    def weights(self, Wl):
        return (Wl[self.v_tri] * self.v_bary[:, :, None]).sum(1)


class SplineHem(lg.Pad):
    """Constant 8 mm ivory hem rebuilt from the panel's border polyline in each key (2 mm outward overlap, >= 1.5 mm lift)."""
    W_TOP = np.array([-0.0020, 0.0007, 0.0034, 0.0060])
    H_TOP = np.array([0.0015, 0.0016, 0.0016, 0.0015])
    W_BOT = np.array([0.0060, 0.0020, -0.0020])

    def __init__(self, layer, ghost, C, side, border_ids):
        super().__init__(layer)
        self.ghost, self.skin, self.hipf = ghost, ghost.skin, C.M["hipf"]
        self.sk_tris = self.skin.T[(self.skin.P0[self.skin.T][:, :, 2] > 1.05).any(1) & (self.skin.warm[self.skin.T] < 0.5).all(1)]
        G0, T = layer.base[0], layer.cl.T
        bvh0 = BVHTree.FromPolygons([tuple(p) for p in G0], [tuple(t) for t in T])
        # Trim ends so the hem tucks cleanly at the shoulder and waist collar crossings
        P_raw = G0[border_ids]
        c0 = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_raw, axis=0), axis=1))])
        m_trim = (c0 >= 0.008) & (c0 <= c0[-1] - 0.008)
        self.border_ids = np.asarray(border_ids[m_trim] if m_trim.sum() >= 6 else border_ids, int)
        P_b0 = G0[self.border_ids].copy()
        for _ in range(5):
            P_b0[1:-1] = 0.5 * P_b0[1:-1] + 0.25 * (P_b0[2:] + P_b0[:-2])
        s_b0 = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(P_b0, axis=0), axis=1))])
        self.N_pts = max(int(round(s_b0[-1] / 0.0055)) + 1, 16)
        self.n_prof = 7
        V0, nrm0 = self._build(G0, layer.base[1], self.skin.P0)
        self.off = [0.0] * len(V0)
        self.uv = [(-9.0, -9.0, 0.0)] * len(V0)
        v_hits = [bvh0.find_nearest(Vector(p)) for p in V0]
        self.v_tri = np.array([T[k] for _, _, k, _ in v_hits])
        self.v_bary = np.array([bf.bary_of(G0, t, np.array(loc)) for t, (loc, _, _, _) in zip(self.v_tri, v_hits)])
        faces = []
        idx = lambda i, j: i * 7 + (j % 7)  # noqa: E731
        for i in range(self.N_pts - 1):
            for j in range(7):
                sm = (j < 3) or (j in (4, 5))
                q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                faces.append((q, HEM, q, sm))
        for i_end, rev in ((0, False), (self.N_pts - 1, True)):
            for q in ((idx(i_end, 0), idx(i_end, 1), idx(i_end, 6)),
                      (idx(i_end, 1), idx(i_end, 3), idx(i_end, 4), idx(i_end, 6)),
                      (idx(i_end, 1), idx(i_end, 2), idx(i_end, 3)),
                      (idx(i_end, 4), idx(i_end, 5), idx(i_end, 6))):
                qc = q[::-1] if rev else q
                faces.append((qc, HEM, qc, False))
        turned = lg.face_out([(q, m) for q, m, _, _ in faces], V0, nrm0)
        self.f = [(qt, m, ref, sm) for (qt, m), (_, _, ref, sm) in zip(turned, faces)]

    def _build(self, G, N, P_sk):
        T = self.L.cl.T
        P_mid, nrm, _, side_v, _ = _ribbon_frame(G, N, self.border_ids, self.N_pts, near_r=0.040)
        bvh_L = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
        bvh_sk = BVHTree.FromPolygons([tuple(p) for p in P_sk], [tuple(t) for t in self.sk_tris])
        w_top = np.broadcast_to(self.W_TOP[None, :], (self.N_pts, 4))
        h_surf, h_skin = _sample_ribbon_heights(P_mid, side_v, nrm, w_top, G, N, T, bvh_L, bvh_sk)

        V_grid = np.zeros((self.N_pts, 7, 3))
        N_grid = np.zeros((self.N_pts, 7, 3))
        for j, (w, ht) in enumerate(zip(self.W_TOP, self.H_TOP)):
            h_eff = np.maximum(h_surf[:, j] + ht, h_skin[:, j] + 0.0005)
            V_grid[:, j] = P_mid + side_v * w + nrm * h_eff[:, None]
            N_grid[:, j] = nrm
        _guard_panel_clearance(V_grid[:, :4], nrm, G, N, T, bvh_L, min_clear=0.0015)
        for j, (w, j_ref, dh) in enumerate(((self.W_BOT[0], 3, -0.0001), (self.W_BOT[1], 1, -0.0001), (self.W_BOT[2], 0, -0.0006)), start=4):
            h_b = np.maximum(h_surf[:, j_ref] + dh, h_skin[:, j_ref] + 0.0001)
            V_grid[:, j] = P_mid + side_v * w + nrm * h_b[:, None]
            N_grid[:, j] = -nrm
        return V_grid.reshape(-1, 3), N_grid.reshape(-1, 3)

    def place(self):
        V, _ = self._build(self.L.last[0], self.L.last[1], self.ghost.last[0])
        return V

    def weights(self, Wl):
        return (Wl[self.v_tri] * self.v_bary[:, :, None]).sum(1)


def split_panel_loop(L, C, side):
    """Returns the outer/armhole/back-wing/bottom boundary vertex indices for the 8 mm hem."""
    G = L.base[0]
    loop = np.array(boundary_loop(L))
    m = len(loop)
    P = G[loop]
    t_s = np.arctan2(P[:, 0], -(P[:, 1] + C.M["hipf"])) * side
    i0 = int(np.argmin(np.hypot(t_s - (-0.52 if side > 0 else -0.10), (P[:, 2] - Z_BOT) / 0.13)))
    i1 = int(np.argmin(np.hypot(t_s - 0.72, (P[:, 2] - 1.410) / 0.13)))
    a = np.roll(loop, -i0)[:(i1 - i0) % m + 1]
    b = np.roll(loop, -i1)[:(i0 - i1) % m + 1]
    Pa, Pb = G[a], G[b]
    ta = np.arctan2(Pa[:, 0], -(Pa[:, 1] + C.M["hipf"])) * side
    tb = np.arctan2(Pb[:, 0], -(Pb[:, 1] + C.M["hipf"])) * side
    # Arc passing through the back wing (t_s ~ 1.8)
    ids = b if tb.max() > ta.max() else a
    if G[ids[0], 2] < G[ids[-1], 2]:
        ids = ids[::-1]
    return ids


class NapeCollar(lg.Car):
    """C1-smooth 9 mm collar bridge around the nape matching DL and DR endpoints on the skin (2 mm) in every key."""
    W_TOP = np.array([-0.0045, -0.0027, 0.0, 0.0027, 0.0045])
    H_TOP = SplineCollar.H_TOP
    W_BOT = np.array([0.00288, 0.0, -0.00288])

    def bind_ends(self, DL, DR, C, skin, m_rows):
        self.DL, self.DR, self.C, self.skin_ref, self.m_rows = DL, DR, C, skin, m_rows
        self.n_prof = 8
        self.neck_tris = skin.T[(skin.P0[skin.T][:, :, 2] > 1.32).any(1) & (skin.warm[skin.T] < 0.5).all(1)]
        G0, _, _, _, _ = self._build_nape(self.skin.P0)
        self.rest_mid = G0[m_rows // 2].mean(0).copy()
        return self.bind()

    def _build_nape(self, P_sk):
        pL, sL, nL, tL, qL = self.DL.end_frame
        pR, sR, nR, tR, qR = self.DR.end_frame
        tris_n = getattr(self, "neck_tris", self.skin_ref.T)
        b_skin = BVHTree.FromPolygons([tuple(p) for p in P_sk], [tuple(t) for t in tris_n])
        nc_cen = np.array((0.0, self.C.B["Neck"][1] + 0.008, 0.5 * (pL[2] + pR[2]) - 0.004))
        aL = math.atan2(pL[0] - nc_cen[0], pL[1] - nc_cen[1])
        aR = math.atan2(pR[0] - nc_cen[0], pR[1] - nc_cen[1])

        def neck_pt(a, z_ref):
            d = np.array((math.sin(a), math.cos(a), 0.0))
            h = b_skin.ray_cast(Vector((nc_cen[0], nc_cen[1], z_ref)) + Vector(d) * 0.25, -Vector(d), 0.25)
            return (np.array(h[0]) + np.array(h[1]) * 0.0020) if h[0] is not None else np.array((0.05 * math.sin(a), nc_cen[1] + 0.05 * math.cos(a), z_ref))

        z_mid = 0.5 * (pL[2] + pR[2]) - 0.004
        ctrl = np.array([
            pL,
            neck_pt(aL * 0.70, z_mid),
            neck_pt(aL * 0.35, z_mid - 0.001),
            neck_pt(0.0, z_mid - 0.002),
            neck_pt(aR * 0.35, z_mid - 0.001),
            neck_pt(aR * 0.70, z_mid),
            pR,
        ])
        nape_p, _ = catmull_rom_resample_n(ctrl, n_out=self.m_rows)
        nape_p[0], nape_p[-1] = pL, pR
        locL, nnL, _, _ = b_skin.find_nearest(Vector(pL))
        locR, nnR, _, _ = b_skin.find_nearest(Vector(pR))
        h_pL = max(float((pL - np.array(locL)) @ np.array(nnL)), 0.0020) if locL is not None else 0.0020
        h_pR = max(float((pR - np.array(locR)) @ np.array(nnR)), 0.0020) if locR is not None else 0.0020
        for _ in range(14):
            nape_p[1:-1] = 0.5 * nape_p[1:-1] + 0.25 * (nape_p[2:] + nape_p[:-2])
            for i in range(1, self.m_rows - 1):
                f = i / (self.m_rows - 1)
                loc, nn, _, _ = b_skin.find_nearest(Vector(nape_p[i]))
                if loc is not None:
                    lift = lerp(h_pL, 0.0020, sst(0.0, 0.18, f)) if f < 0.5 else lerp(h_pR, 0.0020, sst(0.0, 0.18, 1.0 - f))
                    nape_p[i] = np.array(loc) + np.array(nn) * max(lift, 0.0020)
        arc_n = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(nape_p, axis=0), axis=1))])

        nape_n = np.zeros((self.m_rows, 3))
        nape_n[0], nape_n[-1] = nL, nR
        for i in range(1, self.m_rows - 1):
            f = i / (self.m_rows - 1)
            _, nn, _, _ = b_skin.find_nearest(Vector(nape_p[i]))
            nn_a = np.array(nn)
            blend = sst(0.05, 0.30, min(f, 1.0 - f))
            end_n = lerp(nL, nR, f)
            nape_n[i] = cl.unit(end_n * (1.0 - blend) + nn_a * blend)
        tan_n = np.gradient(nape_p, axis=0)
        tan_n[0], tan_n[-1] = tL, -tR
        side_n = np.zeros((self.m_rows, 3))
        side_n[0], side_n[-1] = sL, sR
        for i in range(1, self.m_rows - 1):
            f = i / (self.m_rows - 1)
            sv = np.cross(tan_n[i], nape_n[i])
            if (sv @ side_n[i - 1]) < 0:
                sv = -sv
            blend = sst(0.0, 0.25, min(f, 1.0 - f))
            sv_end = lerp(sL, sR, f)
            side_n[i] = cl.unit(sv_end * (1.0 - blend) + cl.unit(sv) * blend)
            side_n[i] = cl.unit(side_n[i] - nape_n[i] * (side_n[i] @ nape_n[i]))

        Gn = np.zeros((self.m_rows, self.n_prof, 3))
        for j, (w, ht) in enumerate(zip(self.W_TOP, self.H_TOP)):
            Gn[:, j] = nape_p + side_n * w + nape_n * ht
            for i in range(1, self.m_rows - 1):
                loc, nn, _, _ = b_skin.find_nearest(Vector(Gn[i, j]))
                if loc is not None:
                    nn_a = np.array(nn)
                    h_sk = (Gn[i, j] - np.array(loc)) @ nn_a
                    if h_sk < 0.0020:
                        Gn[i, j] += nn_a * (0.0020 - h_sk)
        for j, (w, dh) in enumerate(((self.W_BOT[0], -0.0001), (self.W_BOT[1], -0.0001), (self.W_BOT[2], 0.0001)), start=5):
            Gn[:, j] = nape_p + side_n * w + nape_n * dh
            for i in range(1, self.m_rows - 1):
                loc, nn, _, _ = b_skin.find_nearest(Vector(Gn[i, j]))
                if loc is not None:
                    nn_a = np.array(nn)
                    h_sk = (Gn[i, j] - np.array(loc)) @ nn_a
                    if h_sk < 0.0004:
                        Gn[i, j] += nn_a * (0.0004 - h_sk)
        return Gn, nape_p, nape_n, side_n, qL + arc_n

    def place(self):
        V = super().place()
        if not hasattr(self, "DL"):
            return V
        Gn, nape_p, _, _, _ = self._build_nape(self.L.last[0])
        nv = self.m_rows * self.n_prof
        V = V.copy()
        V[:nv] = Gn.reshape(-1, 3)
        if len(V) > nv:
            mid = self.m_rows // 2
            V[nv:] = self.Va[nv:] + (Gn[mid].mean(0) - self.rest_mid)
        return V


class ChestCordCar(lg.Car):
    """Underbust cord, bow, and back X-cords seated on the ribs/panels across every body shape."""
    under_fn = None

    def _ray_waist(self, P_sk, G_L, G_R, z_arr):
        b_sk = BVHTree.FromPolygons([tuple(p) for p in P_sk], [tuple(t) for t in self.sk_torso_tris])
        T_pan = [tuple(t) for t in self.LL.cl.T] + [tuple(t + len(G_L)) for t in self.LR.cl.T]
        b_pan = BVHTree.FromPolygons([tuple(p) for p in np.vstack([G_L, G_R])], T_pan)
        ax = self.ax_w
        n = len(self.ring_angles)
        R_s = np.zeros(n)
        R_c = np.zeros(n)
        Dirs = np.zeros((n, 3))
        Nrms = np.zeros((n, 3))
        for i, (a, z) in enumerate(zip(self.ring_angles, z_arr)):
            d_np = np.array((math.sin(a), -math.cos(a), 0.0))
            d_v = Vector(d_np)
            o = Vector((ax[0], ax[1], float(z))) + d_v * 0.40
            hs = b_sk.ray_cast(o, -d_v, 0.40)
            if hs[0] is None or hs[3] > 0.38:
                loc, n_sk, _, _ = b_sk.find_nearest(Vector((ax[0] + 0.14 * d_np[0], ax[1] + 0.14 * d_np[1], float(z))))
                p_sk, n_s = np.array(loc), np.array(n_sk)
            else:
                p_sk, n_s = np.array(hs[0]), np.array(hs[1])
            rs = float((p_sk[:2] - ax) @ d_np[:2])
            rp = rs
            hp = b_pan.ray_cast(o, -d_v, 0.40)
            if hp[0] is not None and hp[3] < 0.38:
                p_p = np.array(hp[0])
                rp_hit = float((p_p[:2] - ax) @ d_np[:2])
                if rp_hit > rs - 0.002:
                    rp = rp_hit
                    n_s = np.array(hp[1])
            R_s[i] = rs
            R_c[i] = max(rs + 0.0030, rp + 0.0032)
            Dirs[i] = d_np
            Nrms[i] = cl.unit(0.70 * n_s + 0.30 * d_np)
        R_sm = R_c.copy()
        for _ in range(3):
            R_sm = np.maximum(0.5 * R_sm + 0.25 * (np.roll(R_sm, 1) + np.roll(R_sm, -1)), R_c)
        pts = np.column_stack([ax[0] + Dirs[:, 0] * R_sm, ax[1] + Dirs[:, 1] * R_sm, z_arr])
        return pts, Nrms

    def place(self):
        V = super().place().copy()
        if self.under_fn is None or np.abs(self.L.last[0] - self.L.base[0]).max() < 1e-6:
            return V
        if hasattr(self, "waist_rings"):
            a, b, n_ring, m_pts = self.waist_rings
            n_ang = len(self.ring_angles)
            z_rings = V[a:a + n_ang * m_pts].reshape(n_ang, m_pts, 3).mean(1)[:, 2].copy()
            for _ in range(8):
                z_rings = 0.5 * z_rings + 0.25 * (np.roll(z_rings, 1) + np.roll(z_rings, -1))
            pts_k, nrms_k = self._ray_waist(self.L.last[0], self.LL.last[0], self.LR.last[0], z_rings)
            Vt_new, _, _ = lg.tube(np.vstack([pts_k, pts_k[:1]]), 0.0032, m_pts, False)
            V[a:b] = Vt_new
            if hasattr(self, "knot_bow"):
                ba, bb, ik = self.knot_bow
                p_new = pts_k[ik] + nrms_k[ik] * 0.0022
                n0 = self.bow_n0 / max(float(np.linalg.norm(self.bow_n0)), 1e-9)
                t0 = cl.unit(np.cross(Z_AX, n0))
                b0 = np.cross(n0, t0)
                n1 = nrms_k[ik] / max(float(np.linalg.norm(nrms_k[ik])), 1e-9)
                t1 = cl.unit(np.cross(Z_AX, n1))
                b1 = np.cross(n1, t1)
                R0 = np.column_stack([t0, b0, n0])
                R1 = np.column_stack([t1, b1, n1])
                bow_v = p_new + (self.bow_V0 - self.bow_p0) @ R0 @ R1.T
                b_sk = BVHTree.FromPolygons([tuple(p) for p in self.L.last[0]], [tuple(t) for t in self.sk_torso_tris])
                for j in range(len(bow_v)):
                    loc, nn, _, _ = b_sk.find_nearest(Vector(bow_v[j]))
                    if loc is not None:
                        nn_a = np.array(nn)
                        h = (bow_v[j] - np.array(loc)) @ nn_a
                        if h < 0.0005:
                            bow_v[j] += nn_a * (0.0008 - h)
                V[ba:bb] = bow_v
        bvh = self.under_fn()
        if hasattr(self, "xcord_slice"):
            xa, xb = self.xcord_slice
            for i in range(xa, xb):
                loc, nn, _, _ = bvh.find_nearest(Vector(V[i]))
                nn_a = np.array(nn)
                h = (V[i] - np.array(loc)) @ nn_a
                if h < 0.0004:
                    V[i] += nn_a * (0.0004 - h)
        return V


def taut_cord(b_skin, a, b, n, lift, cross_bump=0.0):
    """String path hugging the back skin at `lift` along the spine, with smooth crossing clearance."""
    P = np.linspace(a, b, n)
    ts = np.linspace(0.0, 1.0, n)
    bumps = cross_bump * np.exp(-((ts - 0.5) / 0.12) ** 2)
    for step in range(18):
        if step > 0:
            P[1:-1] = 0.45 * P[1:-1] + 0.55 * 0.5 * (P[:-2] + P[2:])
        for i in range(1, n - 1):
            loc, nn, _, _ = b_skin.find_nearest(Vector(P[i]))
            loc_a, nn_a = np.array(loc), np.array(nn)
            P[i] = loc_a + nn_a * (lift + bumps[i])
    return P


def chest(C, body, rig, skin, keys):
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    LL = panel_layer(skin, C, cut_panel(C, 1), 0.0026, NP, torso=True, split=True, mats=(JACKET, JACKET), extra=panel_folds(C, 1))
    LR = panel_layer(skin, C, cut_panel(C, -1), 0.0024, NP, torso=True, split=True, mats=(JACKET, JACKET), extra=panel_folds(C, -1))
    LL.wall_mat = LR.wall_mat = JACKET
    DL = SplineCollar(LL, ghost, C, 1, True)
    DR = SplineCollar(LR, ghost, C, -1, False, top_layer=LL)
    EL = SplineHem(LL, ghost, C, 1, split_panel_loop(LL, C, 1))
    ER = SplineHem(LR, ghost, C, -1, split_panel_loop(LR, C, -1))

    # Nape collar bridging DL and DR smoothly around the back of the neck on the skin (2 mm)
    m_nape = 28
    nape_car = NapeCollar(ghost, skin.warm < 0.6)
    nape_car.DL, nape_car.DR, nape_car.C, nape_car.skin_ref, nape_car.m_rows = DL, DR, C, skin, m_nape
    nape_car.n_prof = 8
    Gn, nape_p, nape_n, side_n, arc_tot = nape_car._build_nape(skin.P0)
    uv_n = np.zeros(Gn.shape)
    uv_n[..., 0] = (arc_tot / 0.12)[:, None]
    w_all = np.concatenate([NapeCollar.W_TOP, NapeCollar.W_BOT])
    uv_n[..., 1] = np.clip((w_all + 0.0045) / 0.009, 0.0, 1.0)[None, :]
    nape_faces = _closed_ribbon_faces(m_nape, 8, COLLAR, HEM, flip=False)
    nape_nrm = np.repeat(nape_n[:, None, :], 8, 1).reshape(-1, 3)
    nape_nrm[5::8] *= -1
    nape_nrm[6::8] *= -1
    nape_nrm[7::8] *= -1
    turned_n = lg.face_out([(q, m) for q, m, _, _ in nape_faces], Gn.reshape(-1, 3), nape_nrm)
    nape_car.put(Gn.reshape(-1, 3), turned_n, lg.nearest_w(skin, Gn.reshape(-1, 3)), uv=uv_n.reshape(-1, 3))
    k_nape = 0
    for idx_f, (_, _, _, sm) in enumerate(nape_faces):
        q, mt, ref, _ = nape_car.f[k_nape + idx_f]
        nape_car.f[k_nape + idx_f] = (q, mt, ref, sm)
    mid_n = len(nape_p) // 2
    lg.bow(nape_car, nape_p[mid_n] + side_n[mid_n] * 0.0015 + nape_n[mid_n] * (COLLAR_T + 0.0012),
           nape_n[mid_n], 0.022, lg.nearest_w(skin, nape_p[mid_n][None])[0], GOLD_CORD, (0.044, 0.036), 0.0065, free=0.10)

    # Waist cord + knot + back X-crossing cords
    arm_idx = [i for i, n in enumerate(skin.groups) if any(k in n for k in ("UpperArm", "Arm", "Hand"))]
    not_arm = (skin.Wb[:, arm_idx].sum(1) < 0.20) if arm_idx else np.ones(len(skin.P0), bool)
    sk_torso_tris = skin.T[(skin.P0[skin.T][:, :, 2] > 1.00).any(1) & (skin.warm[skin.T] < 0.5).all(1) & not_arm[skin.T].all(1)]
    b_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in sk_torso_tris])
    T_all = [tuple(t) for t in LL.cl.T] + [tuple(t + len(LL.base[0])) for t in LR.cl.T]
    o_sk = len(LL.base[0]) + len(LR.base[0])
    T_all += [tuple(t + o_sk) for t in sk_torso_tris]

    def under_all():
        return BVHTree.FromPolygons([tuple(p) for p in np.vstack([LL.last[0], LR.last[0], ghost.last[0]])], T_all)

    b_top = BVHTree.FromPolygons([tuple(p) for p in np.vstack([LL.base[0], LR.base[0]])],
                                 [tuple(t) for t in LL.cl.T] + [tuple(t + len(LL.base[0])) for t in LR.cl.T])
    ax_w = np.array((0.0, -C.M["hipf"]))
    cord_car = ChestCordCar(ghost, skin.warm < 0.6)
    cord_car.clear, cord_car.rounds = 0.0028, 6
    cord_car.under_fn = under_all
    cord_car.LL, cord_car.LR = LL, LR
    cord_car.sk_torso_tris = sk_torso_tris
    cord_car.ax_w = ax_w
    cord_car.ring_angles = np.linspace(-math.pi, math.pi, 96, endpoint=False)
    pts_w, nrm_w = cord_car._ray_waist(skin.P0, LL.base[0], LR.base[0], np.full(96, Z_CORD))
    Vt, Ft, out_t = lg.tube(np.vstack([pts_w, pts_w[:1]]), 0.0032, 6, False)
    w_a = len(cord_car.V)
    cord_car.put(Vt, lg.face_out([(f, GOLD_CORD) for f in Ft], Vt, out_t), lg.nearest_w(skin, Vt))
    n_ring = len(Vt) // 6
    cord_car.waist_rings = (w_a, w_a + len(Vt), n_ring, 6)
    # Waist knot + hanging ends at CHEST_KNOT_T (under her right breast)
    ik_pt = int(((CHEST_KNOT_T + math.pi) / (2 * math.pi)) * 96) % 96
    pk, nk = pts_w[ik_pt], nrm_w[ik_pt]
    bow_a = len(cord_car.V)
    lg.bow(cord_car, pk + nk * 0.0022, nk, 0.030, lg.nearest_w(skin, pk[None])[0], GOLD_CORD, (0.068, 0.056), 0.0085, free=0.14)
    cord_car.knot_bow = (bow_a, len(cord_car.V), ik_pt)
    cord_car.bow_V0 = np.array(cord_car.V[bow_a:], float).copy()
    cord_car.bow_p0 = (pk + nk * 0.0022).copy()
    cord_car.bow_n0 = nk.copy()

    # Open back X-crossing gold cords: from collar side-back to opposite back waist wing
    anchors = {}
    xa = len(cord_car.V)
    for s in (1, -1):
        i_up = int(len(nape_p) * (0.26 if s > 0 else 0.74))
        anchors["top", s] = nape_p[i_up] + nape_n[i_up] * 0.0014 + side_n[i_up] * 0.0035
        d = Vector((math.sin(s * 2.22), -math.cos(s * 2.22), 0.0))
        h = b_top.ray_cast(Vector((ax_w[0], ax_w[1], 1.168)) + d * 0.35, -d, 0.35)
        anchors["bot", s] = (np.array(h[0]) + np.array(h[1]) * 0.0028) if h[0] is not None else np.array(b_skin.ray_cast(Vector((ax_w[0], ax_w[1], 1.168)) + d * 0.35, -d, 0.35)[0])
        for key_p, r_ico in ((anchors["top", s], 0.0030), (anchors["bot", s], 0.0042)):
            Vi, Fi = lg.ico(key_p, r_ico, 1)
            cord_car.put(Vi, lg.face_out([(f, GOLD_CORD) for f in Fi], Vi, key_p), lg.nearest_w(skin, Vi))

    for s, bump in ((1, 0.0), (-1, 0.0040)):
        P_c = taut_cord(b_skin, anchors["top", s], anchors["bot", -s], 27, 0.0020, bump)
        Vc, Fc, oc = lg.tube(P_c, 0.0019, 6, True)
        cord_car.put(Vc, lg.face_out([(f, GOLD_CORD) for f in Fc], Vc, oc), lg.nearest_w(skin, Vc))
    cord_car.xcord_slice = (xa, len(cord_car.V))

    return piece("chest", body, rig, skin, [LL, LR, ghost], [DL, DR, EL, ER, nape_car.bind_ends(DL, DR, C, skin, m_nape), cord_car.bind()], keys)


def thick_ribbon(P, wdir, widths, nrm, thick, mat, uv_len=None, uv_w=0.016):
    """Closed solid two-sided ribbon along centerline P (n, 3) with half-widths widths (n,)."""
    n = len(P)
    e = np.array((-1.0, 0.0, 1.0))[None, :, None]
    V_out = P[:, None, :] + wdir[:, None, :] * (widths[:, None, None] * e)
    V_in = V_out - nrm[:, None, :] * thick
    M = n * 3
    V_all = np.vstack([V_out.reshape(-1, 3), V_in.reshape(-1, 3)])
    idx = lambda i, j: i * 3 + j  # noqa: E731
    tan = np.gradient(P, axis=0)
    flip = (np.cross(tan, wdir) * nrm).sum() < 0
    faces = []

    def add_q(q, sm):
        faces.append((q[::-1] if flip else q, mat, q, sm))

    for i in range(n - 1):
        for j in range(2):
            add_q((idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)), True)
            add_q((M + idx(i, j), M + idx(i, j + 1), M + idx(i + 1, j + 1), M + idx(i + 1, j)), True)
        add_q((idx(i, 0), M + idx(i, 0), M + idx(i + 1, 0), idx(i + 1, 0)), False)
        add_q((idx(i, 2), idx(i + 1, 2), M + idx(i + 1, 2), M + idx(i, 2)), False)
    for j in range(2):
        add_q((idx(0, j), idx(0, j + 1), M + idx(0, j + 1), M + idx(0, j)), False)
        add_q((idx(n - 1, j), M + idx(n - 1, j), M + idx(n - 1, j + 1), idx(n - 1, j + 1)), False)
    if uv_len is not None:
        uv = np.zeros((n, 3, 3))
        uv[..., 0] = uv_len[:, None]
        uv[..., 1] = np.array((0.0, 0.5 * uv_w, uv_w))[None, :]
        uv_all = np.vstack([uv.reshape(-1, 3), uv.reshape(-1, 3)])
    else:
        uv_all = np.full((len(V_all), 3), -9.0)
    return V_all, faces, uv_all


def add_ribbon(car, P, wdir, widths, nrm, thick, mat, W, nodes=None, free=None, uv_len=None, uv_w=0.016):
    """Puts a closed solid thick_ribbon into Car preserving face smoothness flags."""
    V_all, faces, uv_all = thick_ribbon(P, wdir, widths, nrm, thick, mat, uv_len, uv_w)
    m = len(V_all)
    b = car.put(V_all, [(q, mt) for q, mt, _, _ in faces], W, nodes=nodes, free=free, uv=uv_all)
    k0 = len(car.f) - len(faces)
    for idx_f, (_, _, _, sm) in enumerate(faces):
        q, mt, ref, _ = car.f[k0 + idx_f]
        car.f[k0 + idx_f] = (q, mt, ref, sm)
    return b, m


# ------------------------------------------------------------------ arms: crimson wraps + closed elbow ends + visible gold cord knot

def arms(C, body, rig, skin, keys):
    ghost = gu.Ghost(skin)
    Bo = {n: np.array(rig.data.bones["Left" + n].head_local) for n in (
        "LowerArm", "Hand", "MiddleProximal", "ThumbProximal", "ThumbIntermediate", "ThumbDistal", "IndexProximal", "LittleProximal")}
    sumw = lambda *ks: skin.Wb[:, [i for i, g in enumerate(skin.groups) if any(k in g for k in ks)]].sum(1)  # noqa: E731
    thumb, armw = sumw("Thumb"), sumw("Arm", "Hand", "Index", "Middle", "Ring", "Little")
    P0 = skin.P0
    car = lg.Car(ghost, skin.warm > 0.4)
    car.rounds = 1
    xk = max(Bo["IndexProximal"][0], Bo["MiddleProximal"][0]) + 0.004
    xe = Bo["LowerArm"][0] + 0.030
    nphi = 48
    for side in (1, -1):
        on = P0[:, 0] * side > 0
        T = skin.T[on[skin.T].all(1) & (armw[skin.T] > 0.4).all(1) & (thumb[skin.T] < 0.45).all(1)]
        xs = np.arange(xk + 0.008, xe - 0.014, -0.004)
        ctr, R, ph = lg.rings(skin, T, [np.array((x * side, Bo["Hand"][1], Bo["Hand"][2])) for x in xs], X_AX, Y_AX, Z_AX, nphi)
        rawR = R.copy()
        for _ in range(3):
            R[1:-1] = np.maximum(0.5 * R[1:-1] + 0.25 * (R[2:] + R[:-2]), rawR[1:-1])
            ctr[1:-1] = 0.5 * ctr[1:-1] + 0.25 * (ctr[2:] + ctr[:-2])
        st = xs[0] - xs
        W_, PT, LEN = 0.030, 0.0175, xs[0] - xe
        grids = []
        # 40 mm closed base band under the elbow end & gold cord so zero skin triangles show
        grids.append(lg.ring_band(st, ctr, R, ph, Y_AX, Z_AX, max(0.0, LEN - 0.038), 0.040, 0.0009, 0.0005) + (0.040, WRAP))
        turns = (LEN - W_ * 0.85 - 0.008) / PT
        G, N = lg.helix(st, ctr, R, ph, Y_AX, Z_AX, turns, W_, PT, 0.0011, 5 + (side < 0), n=22, sgn=side)
        # Tuck helix ends smoothly inside the base band and closed knuckle/elbow bands without dipping below skin
        t_hx = np.linspace(0.0, turns, len(G))
        tuck = 0.0006 * (1.0 - sst(0.0, 0.35, t_hx) + sst(turns - 0.35, turns, t_hx))
        G -= N * tuck[:, None, None]
        grids.append((G, N, W_, WRAP))
        for s_, w_, l_ in ((0.004, 0.018, 0.0010), (LEN - 0.020, 0.022, 0.0032)):
            G_b, N_b = lg.ring_band(st, ctr, R, ph, Y_AX, Z_AX, s_, w_, l_, 0.0011)
            if s_ > 0.01:
                G_b[:, -1] -= N_b[:, -1] * 0.0014
            grids.append((G_b, N_b, w_, WRAP))
        # Gold cord accent turn around the elbow cuff
        grids.append(lg.ring_band(st, ctr, R, ph, Y_AX, Z_AX, LEN - 0.012, 0.0045, 0.0044, 0.0013) + (0.0045, GOLD_CORD))
        # Thumb wraps & root turns
        a, e = Bo["ThumbProximal"] * (side, 1, 1), Bo["ThumbDistal"] * (side, 1, 1)
        ax_t, ln = cl.unit(e - a), np.linalg.norm(e - a)
        uu = cl.unit(np.cross(ax_t, Z_AX))
        vv = np.cross(uu, ax_t)
        Tt = skin.T[on[skin.T].all(1) & (thumb[skin.T] > 0.16).all(1)]
        ss = np.linspace(1.0, 0.24, 16) * ln
        ct, Rt, pht = lg.rings(skin, Tt, [a + ax_t * x for x in ss], ax_t, uu, vv, 24)
        for _ in range(2):
            Rt[1:-1] = 0.5 * Rt[1:-1] + 0.25 * (Rt[2:] + Rt[:-2])
        sr = ss[0] - ss
        grids.append(lg.helix(sr, ct, Rt, pht, uu, vv, max((sr[-1] - 0.011) / 0.0085, 2.0), 0.0130, 0.0085, 0.0009, 11, n=14, sgn=side) + (0.013, WRAP))
        grids.append(lg.ring_band(sr, ct, Rt, pht, uu, vv, 0.0, 0.009, 0.0005, 0.0009) + (0.009, WRAP))
        Tr = skin.T[on[skin.T].all(1) & (armw[skin.T] + thumb[skin.T] > 0.4).all(1)]
        for x0, lf in ((0.017, 0.0030), (-0.004, 0.0040)):
            xr = np.linspace(Bo["ThumbProximal"][0] + x0, Bo["ThumbProximal"][0] + x0 + 0.022, 6)
            cr, Rr, pr = lg.rings(skin, Tr, [np.array((x * side, Bo["Hand"][1], Bo["Hand"][2])) for x in xr], X_AX, Y_AX, Z_AX, 40)
            grids.append(lg.ring_band(xr - xr[0], cr, Rr, pr, Y_AX, Z_AX, 0.0, 0.022, lf, 0.0011) + (0.022, WRAP))
        for yaw, lf in ((0.62, 0.0046),):
            o = np.array((lerp(Bo["Hand"][0], xk, 0.50) * side, Bo["Hand"][1], Bo["Hand"][2]))
            nn = np.array((math.cos(yaw) * side, math.sin(yaw), 0))
            un = cl.unit(np.cross(Z_AX, nn))
            cc, Rr, p8 = lg.rings(skin, T, [o + nn * d for d in np.linspace(-0.011, 0.011, 5)], nn, un, Z_AX, 40)
            grids.append(lg.ring_band(np.linspace(0, 0.022, 5), cc, Rr, p8, un, Z_AX, 0.0, 0.022, lf, 0.0011) + (0.022, WRAP))
        for G, N, wd, mat in grids:
            nu, nv = G.shape[:2]
            V = G.reshape(-1, 3)
            uv = np.zeros((nu, nv, 3))
            uv[..., 0] = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[:, 1], axis=0), axis=1))])[:, None]
            uv[..., 1] = np.linspace(0, wd, nv)[None, :]
            car.put(V, lg.face_out(lg.grid_faces(nu, nv, mat), V, N.reshape(-1, 3)), lg.nearest_w(skin, V, side), uv=uv.reshape(-1, 3))
        # Thumb web under the turns
        t_, x_ = ((P0 - a) @ ax_t) / ln, P0[:, 0] * side
        web = on & (armw + thumb > 0.5) & (x_ < xk + 0.002) & (x_ > Bo["ThumbProximal"][0] - 0.030) & ((thumb < 0.5) | (t_ < 0.62))
        Tw = skin.T[web[skin.T].all(1)]
        ids, inv = np.unique(Tw, return_inverse=True)
        Nw = bf.vnormals(P0, skin.T)[ids]
        Vw = P0[ids] + Nw / np.linalg.norm(Nw, axis=1)[:, None] * 0.0010
        uvw = np.column_stack([Vw[:, 0], Vw[:, 1], np.zeros(len(Vw))])
        car.put(Vw, [(tuple(int(i) for i in q), WRAP) for q in inv.reshape(-1, 3)], skin.Wb[ids], uv=uvw)
        # Elbow crimson knot + closed two-sided ribbon ends + visible gold cord knot
        d = cl.unit(np.array((0.0, 0.75, 0.66)))
        k = int(((math.atan2(d[2], d[1]) + math.pi) / (2 * math.pi)) * nphi) % nphi
        s_ = LEN - 0.010
        p = lg.along(st, ctr, s_) + d * (lg.along(st, R, s_)[k] + 0.0044)
        Wp = lg.nearest_w(skin, p[None, :], side)[0]
        V, F = lg.ico(p + d * 0.001, 0.0062, 2)
        V = p + (V - p) * np.array((1.20, 0.85, 0.85))
        car.put(V, lg.face_out([(q, WRAP) for q in F], V, p + d * 0.001), np.tile(Wp, (len(V), 1)), nodes=lg.rigid(car, p, len(V)))
        for sp, L in ((0.26, 0.092), (-0.22, 0.068)):
            t = np.linspace(0, 1, 9)
            x = X_AX * side
            wdir = np.cross(d, x)
            mid = np.array([p + x * (L * q) + wdir * (sp * L * q) + d * (0.0022 + 0.0042 * math.sin(3 * q)) for q in t])
            mid[-1] -= x * 0.004
            wd = 0.0082 * (0.45 + 0.55 * sst(0, 0.25, t)) * (1.0 - 0.30 * sst(0.75, 1.0, t))
            add_ribbon(car, mid, np.tile(wdir, (9, 1)), wd, np.tile(d, (9, 1)), 0.0016, WRAP,
                       np.tile(Wp, (54, 1)), nodes=lg.rigid(car, p, 54), free=np.tile(np.repeat(sst(0.1, 1.0, t), 3), 2),
                       uv_len=t * L, uv_w=0.016)
        # Gold cord knot, two small loops and short ends visible on the outer-back elbow over the gold cord turn
        dg = cl.unit(np.array((0.0, 0.25, 0.97)))
        kg = int(((math.atan2(dg[2], dg[1]) + math.pi) / (2 * math.pi)) * nphi) % nphi
        sg = LEN - 0.010
        pg = lg.along(st, ctr, sg) + dg * (lg.along(st, R, sg)[kg] + 0.0055)
        Wg = lg.nearest_w(skin, pg[None, :], side)[0]
        Vg, Fg = lg.ico(pg + dg * 0.0010, 0.0044, 2)
        Vg = pg + (Vg - pg) * np.array((1.15, 0.90, 0.90))
        car.put(Vg, lg.face_out([(q, GOLD_CORD) for q in Fg], Vg, pg + dg * 0.0010),
                np.tile(Wg, (len(Vg), 1)), nodes=lg.rigid(car, pg, len(Vg)))
        arm_x = X_AX * side
        arm_w = cl.unit(np.cross(dg, arm_x))
        for sp in (1.0, -1.0):
            eg = cl.unit(arm_x * 0.42 + arm_w * sp)
            fg = np.cross(dg, eg)
            P_lp = np.array([
                pg + eg * (0.0085 * (1.0 - math.cos(q))) + fg * (0.0048 * math.sin(q) * math.sin(q * 0.5))
                + dg * (0.0014 + 0.0032 * math.sin(q * 0.5) + 0.0014 * math.sin(q))
                for q in np.linspace(0.0, 2 * math.pi, 13)
            ])
            Vt, Ft, ot = lg.tube(P_lp, 0.0014, 6, False)
            car.put(Vt, lg.face_out([(q, GOLD_CORD) for q in Ft], Vt, ot),
                    np.tile(Wg, (len(Vt), 1)), nodes=lg.rigid(car, pg, len(Vt)))
        for sp, L_g in ((0.24, 0.036), (-0.20, 0.028)):
            tg = np.linspace(0.0, 1.0, 7)
            P_ge = np.array([
                lg.along(st, ctr, sg - L_g * q)
                + dg * (lg.along(st, R, sg - L_g * q)[kg] + 0.0046 + 0.0014 * math.sin(2.6 * q))
                + arm_w * (sp * L_g * q)
                for q in tg
            ])
            Vt, Ft, ot = lg.tube(P_ge, 0.0014, 6, True)
            car.put(Vt, lg.face_out([(q, GOLD_CORD) for q in Ft], Vt, ot),
                    np.tile(Wg, (len(Vt), 1)), nodes=lg.rigid(car, pg, len(Vt)))
    return piece("arms", body, rig, skin, [ghost], [car.bind()], keys)


# ------------------------------------------------------------------ legs: brief, low sash, two long panels, thigh wraps

def panel_weights_xz(C, skin, X_ref, Z_ref, z_sash):
    """Smooth weights from rest (x, z): Hips everywhere by default, thigh total 0 at sash -> 0.45 at knee (0.50 beyond |x|>0.06),
    split smoothly across full panel width (0.5/0.5 at x=0), zero LowerLeg weights."""
    g = {n: skin.groups.index(n) for n in ("Hips", "LeftUpperLeg", "RightUpperLeg")}
    zk = C.B["LowerLeg"][2]
    hw = lerp(PANEL_W[0] * 0.5, PANEL_W[1] * 0.5, np.clip((PANEL_TOP - Z_ref) / (PANEL_TOP - PANEL_HEM), 0.0, 1.0))
    max_w = 0.45 + 0.05 * sst(0.06, hw, np.abs(X_ref))
    thigh_tot = max_w * sst(z_sash, zk, Z_ref)
    left = sst(-hw, hw, X_ref)
    W = np.zeros((len(X_ref), len(skin.groups)))
    W[:, g["Hips"]] = 1.0 - thigh_tot
    W[:, g["LeftUpperLeg"]] = thigh_tot * left
    W[:, g["RightUpperLeg"]] = thigh_tot * (1.0 - left)
    return W


def _orient_poly(q, V, ref_dir):
    n = np.cross(V[q[1]] - V[q[0]], V[q[2]] - V[q[0]])
    return q if (n @ ref_dir) >= 0 else q[::-1]


def long_panel(C, skin, brief, hm, is_front, hm_cache, z_sash, panel_top=PANEL_TOP, bvh_sash=None,
               sash_car=None, sash_slice=None, sash_T=None):
    """Hanging 2.4 mm panel tucked smoothly under sash (>=1.6 mm clearance at every key), ivory border starting 8 mm above sash bottom edge."""
    ax, zs, ts, R = hm
    P_sk = skin.P0
    T_sk = skin.T[(skin.warm[skin.T] < 0.5).all(1)]
    P_br, T_br = brief.base[0], brief.cl.T
    o_br = len(P_sk)
    bvh_body = BVHTree.FromPolygons(
        [tuple(p) for p in np.vstack([P_sk, P_br])],
        [tuple(t) for t in T_sk] + [tuple(t + o_br) for t in T_br],
    )
    nu, nv = 31, 36
    w_side, w_bot = 0.007, 0.014
    tc = 0.0 if is_front else math.pi
    sgn_y = -1.0 if is_front else 1.0
    sgn_x = 1.0 if is_front else -1.0
    V = np.zeros((nv, nu, 3))
    thick_grid = np.zeros((nv, nu))
    free = np.zeros((nv, nu))
    T_ = np.zeros((nv, nu))

    hw1 = PANEL_W[1] * 0.5
    e_bot = w_side / hw1
    u_cols = np.concatenate([[-1.0], np.linspace(-1.0 + e_bot, 1.0 - e_bot, nu - 2), [1.0]])
    z_below = z_sash - 0.006
    for j in range(nv):
        for i, ub in enumerate(u_cols):
            hem_z = PANEL_HEM + 0.018 * abs(ub) ** 1.6
            slope_b = 0.018 * 1.6 * (max(abs(ub), 1e-4) ** 0.6) / hw1
            dz_bot = w_bot * math.sqrt(1.0 + slope_b * slope_b)
            z_inner_bot = hem_z + dz_bot
            if j == 0:
                z = panel_top
            elif j == 1:
                z = z_sash + 0.008
            elif j == 2:
                z = z_sash
            elif j == 3:
                z = z_below
            elif j == nv - 1:
                z = hem_z
            else:
                f_b = (j - 3) / (nv - 5)
                z = lerp(z_below, z_inner_bot, f_b)
            v = 1.0 if j == nv - 1 else (panel_top - z) / (panel_top - hem_z)

            hw = lerp(PANEL_W[0] * 0.5, hw1, v)
            if i == 0:
                x_loc = -hw
            elif i == 1:
                x_loc = -hw + w_side
            elif i == nu - 2:
                x_loc = hw - w_side
            elif i == nu - 1:
                x_loc = hw
            else:
                f_in = (i - 1) / (nu - 3)
                x_loc = lerp(-hw + w_side, hw - w_side, f_in)
            u = x_loc / hw
            x = sgn_x * x_loc

            drop_sash = z_sash - z
            zi = int(np.argmin(np.abs(zs - z)))
            rc = float(np.interp(tc, ts, R[zi], period=2 * math.pi))
            ease = 0.0135 * sst(0.012, 0.085, drop_sash)
            flare = 0.048 * max(drop_sash - 0.015, 0.0)
            r_mid = rc + ease + flare
            y_mid = ax[1] + sgn_y * r_mid
            arch = 0.024 * (u * u) * lerp(1.0, 0.55, v)
            y = y_mid - sgn_y * arch

            t_cur = math.atan2(x - ax[0], -(y - ax[1]))
            r_hull = float(np.interp(t_cur, ts, R[zi], period=2 * math.pi)) + ease + 0.025 * max(drop_sash - 0.015, 0.0)
            r_cur = math.hypot(x - ax[0], y - ax[1])
            phase = 3.0 * math.pi * u + 0.45 * math.sin(2.0 * math.pi * u + (0.3 if is_front else 1.7)) + 0.6 * v + (0.0 if is_front else 1.2)
            fold = 0.0065 * sst(0.022, 0.140, drop_sash) * (1.0 + math.sin(phase))
            r_hang = max(r_cur, r_hull) + fold * abs(math.cos(t_cur - tc))

            if drop_sash < 0.036:
                d_v = Vector((math.sin(t_cur), -math.cos(t_cur), 0.0))
                o_v = Vector((ax[0], ax[1], z)) + d_v * 0.42
                hb = bvh_body.ray_cast(o_v, -d_v, 0.42)
                r_body = (0.42 - hb[3]) if hb[0] is not None else r_cur
                r_under = r_body + 0.0003
                if bvh_sash is not None and drop_sash <= 0.003:
                    o_s = Vector((ax[0], ax[1], max(z, z_sash + 0.001))) + d_v * 0.42
                    hs = bvh_sash.ray_cast(o_s, -d_v, 0.42)
                    if hs[0] is not None:
                        r_sash = 0.42 - hs[3]
                        r_under = min(r_under, max(r_body + 0.0002, r_sash - 0.0018))
                r_final = max(lerp(r_under, r_hang, sst(0.003, 0.036, drop_sash)), r_body + 0.00025)
            else:
                r_final = r_hang
            x = ax[0] + math.sin(t_cur) * r_final
            y = ax[1] - math.cos(t_cur) * r_final

            V[j, i] = (x, y, z)
            thick_grid[j, i] = lerp(0.00025, 0.0024, sst(0.002, 0.020, drop_sash))
            free[j, i] = sst(0.025, 0.65, max(drop_sash, 0.0) / max(z_sash - PANEL_HEM, 0.1))
            T_[j, i] = t_cur

    dv = np.gradient(V, axis=0)
    du = np.gradient(V, axis=1)
    nrm = np.cross(dv, du)
    nrm /= np.maximum(np.linalg.norm(nrm, axis=2), 1e-9)[..., None]
    out_dir = np.stack([np.sin(T_), -np.cos(T_), np.zeros_like(T_)], 2)
    nrm = np.where((nrm * out_dir).sum(2)[..., None] < 0, -nrm, nrm)
    Vin = V - nrm * thick_grid[..., None]

    M_grid = nv * nu
    V_out = V.reshape(-1, 3).copy()
    V_in = Vin.reshape(-1, 3).copy()
    nrm_f = nrm.reshape(-1, 3)

    seam_rc = [(j, 1) for j in range(3, nv - 1)] + [(nv - 2, i) for i in range(2, nu - 2)] + [(j, nu - 2) for j in range(nv - 2, 2, -1)]
    seam_idx = np.array([j * nu + i for j, i in seam_rc], int)
    K = len(seam_idx)
    V_seam_out = V_out[seam_idx].copy()
    V_seam_in = V_in[seam_idx].copy()
    seam_out_of = {int(g): 2 * M_grid + k for k, g in enumerate(seam_idx)}
    seam_in_of = {int(g): 2 * M_grid + K + k for k, g in enumerate(seam_idx)}

    band_mask = np.zeros((nv, nu), bool)
    band_mask[1:, :2] = True
    band_mask[1:, -2:] = True
    band_mask[-2:, :] = True
    bm_flat = band_mask.ravel()
    step_h = 0.0004 * sst(0.0, 0.014, z_sash - V_out[:, 2])
    V_out[bm_flat] += nrm_f[bm_flat] * step_h[bm_flat, None]
    V_in[bm_flat] -= nrm_f[bm_flat] * step_h[bm_flat, None]

    V_all = np.vstack([V_out, V_in, V_seam_out, V_seam_in])
    grid_id = np.concatenate([np.arange(M_grid), np.arange(M_grid), seam_idx, seam_idx])
    panel_center = V[nv // 2, nu // 2]

    faces = []  # (tuple_idx, mat, smooth)
    for j in range(nv - 1):
        for i in range(nu - 1):
            is_band = (j == nv - 2) or (j >= 1 and (i == 0 or i == nu - 2))
            a0, b0, c0, d0 = j * nu + i, (j + 1) * nu + i, (j + 1) * nu + i + 1, j * nu + i + 1
            n_q = nrm_f[[a0, b0, c0, d0]].mean(0)
            if is_band:
                if j == nv - 2 and i == 0:
                    for tq in ((a0, b0, d0), (b0, c0, d0)):
                        faces.append((_orient_poly(tq, V_all, n_q), HEM, True))
                    for tq in ((M_grid + a0, M_grid + d0, M_grid + b0), (M_grid + b0, M_grid + d0, M_grid + c0)):
                        faces.append((_orient_poly(tq, V_all, -n_q), HEM, True))
                elif j == nv - 2 and i == nu - 2:
                    for tq in ((a0, b0, c0), (a0, c0, d0)):
                        faces.append((_orient_poly(tq, V_all, n_q), HEM, True))
                    for tq in ((M_grid + a0, M_grid + c0, M_grid + b0), (M_grid + a0, M_grid + d0, M_grid + c0)):
                        faces.append((_orient_poly(tq, V_all, -n_q), HEM, True))
                else:
                    faces.append((_orient_poly((a0, b0, c0, d0), V_all, n_q), HEM, True))
                    faces.append((_orient_poly((M_grid + a0, M_grid + d0, M_grid + c0, M_grid + b0), V_all, -n_q), HEM, True))
            else:
                qo = tuple(seam_out_of.get(g, g) for g in (a0, b0, c0, d0))
                qi = tuple(seam_in_of.get(g, M_grid + g) for g in (a0, d0, c0, b0))
                z_max = max(V[j, i, 2], V[j + 1, i, 2], V[j + 1, i + 1, 2], V[j, i + 1, 2])
                mat = PANEL_CRANE if z_max <= PANEL_HEM + PANEL_BOX_H else PANEL
                mat_in = PANEL if j == 0 else HEM
                faces.append((_orient_poly(qo, V_all, n_q), mat, True))
                faces.append((_orient_poly(qi, V_all, -n_q), mat_in, True))

    s0_l, s1_r = int(seam_idx[0]), int(seam_idx[-1])
    p_l, p_r = 2 * nu + 1, 2 * nu + nu - 2
    faces.append((_orient_poly((p_l, s0_l, seam_out_of[s0_l]), V_all, panel_center - V_out[s0_l]), HEM, False))
    faces.append((_orient_poly((M_grid + p_l, seam_in_of[s0_l], M_grid + s0_l), V_all, panel_center - V_out[s0_l]), HEM, False))
    faces.append((_orient_poly((p_r, seam_out_of[s1_r], s1_r), V_all, panel_center - V_out[s1_r]), HEM, False))
    faces.append((_orient_poly((M_grid + p_r, M_grid + s1_r, seam_in_of[s1_r]), V_all, panel_center - V_out[s1_r]), HEM, False))
    for k in range(K - 1):
        s0, s1 = int(seam_idx[k]), int(seam_idx[k + 1])
        in_dir = panel_center - V_out[s0]
        faces.append((_orient_poly((s0, s1, seam_out_of[s1], seam_out_of[s0]), V_all, in_dir), HEM, False))
        faces.append((_orient_poly((M_grid + s0, seam_in_of[s0], seam_in_of[s1], M_grid + s1), V_all, in_dir), HEM, False))

    for i in range(nu - 1):
        faces.append((_orient_poly((i, i + 1, M_grid + i + 1, M_grid + i), V_all, Z_AX), PANEL, False))
        a, b = (nv - 1) * nu + i, (nv - 1) * nu + i + 1
        faces.append((_orient_poly((a, M_grid + a, M_grid + b, b), V_all, -Z_AX), HEM, False))

    for j in range(nv - 1):
        m_side = PANEL if j == 0 else HEM
        a, b = j * nu, (j + 1) * nu
        faces.append((_orient_poly((a, M_grid + a, M_grid + b, b), V_all, V[j, 0] - V[j, 1]), m_side, False))
        a, b = j * nu + nu - 1, (j + 1) * nu + nu - 1
        faces.append((_orient_poly((a, b, M_grid + b, M_grid + a), V_all, V[j, -1] - V[j, -2]), m_side, False))

    X_ref = V.reshape(-1, 3)[grid_id, 0]
    Z_ref = V.reshape(-1, 3)[grid_id, 2]
    T_f = T_.ravel()[grid_id]
    free_f = free.ravel()[grid_id]
    W_panel = panel_weights_xz(C, skin, X_ref, Z_ref, z_sash)

    F = cj.Free(brief, V_all, [(q, m) for q, m, _ in faces], W=lambda _A, _W=W_panel: _W, free=free_f)
    F.f = [(q, m, q, sm) for q, m, sm in faces]

    uv = np.full((nv, nu, 3), -9.0)
    uv[..., 0] = (u_cols[None, :] + 1.0) * 0.5
    uv[..., 1] = np.clip((V[..., 2] - PANEL_HEM) / PANEL_BOX_H, 0.0, 1.0)
    uv[..., 2] = 0.0
    uv_flat = uv.reshape(-1, 3)
    F.uv = np.vstack([uv_flat, np.full((M_grid, 3), -9.0), uv_flat[seam_idx], np.full((K, 3), -9.0)])

    zi_f = np.clip((zs[0] - Z_ref) / (zs[0] - zs[1]), 0, len(zs) - 1.001)
    ti_f = (T_f - ts[0]) / (ts[1] - ts[0])
    i0, j0 = zi_f.astype(int), np.floor(ti_f).astype(int)
    fi, fj = zi_f - i0, ti_f - j0

    is_in = (np.arange(len(V_all)) >= M_grid) & (np.arange(len(V_all)) < 2 * M_grid)
    w_tuck = sst(z_sash - 0.018, z_sash - 0.001, Z_ref)
    tuck_ids = np.where(w_tuck > 0.0)[0]

    def shell(P, G):
        if hm_cache.get("P") is not P:
            hm_cache["P"] = P
            hm_cache["D"] = cj.hang_map(C, skin, zs[0], 0.28, brief, P=P, G=G)[3] - R
            if sash_car is not None and sash_slice is not None and sash_T is not None:
                sa, sb = sash_slice
                V_s = sash_car.last_V[sa:sb]
                hm_cache["bvh_sash"] = BVHTree.FromPolygons([tuple(p) for p in V_s], sash_T)
                sk_t = skin.T[(skin.P0[skin.T][:, :, 2] > z_sash - 0.06).any(1) & (skin.P0[skin.T][:, :, 2] < z_sash + 0.12).any(1) & (skin.warm[skin.T] < 0.5).all(1)]
                br_t = brief.cl.T[brief.base[0][brief.cl.T][:, :, 2].max(1) > z_sash - 0.06]
                V_b = np.vstack([P, G])
                T_b = [tuple(t) for t in sk_t] + [tuple(t + len(P)) for t in br_t]
                hm_cache["bvh_body"] = BVHTree.FromPolygons([tuple(p) for p in V_b], T_b)
        D = hm_cache["D"]
        at_ = lambda ii, jj: D[np.minimum(ii, len(zs) - 1), jj % len(ts)]  # noqa: E731
        d = (at_(i0, j0) * (1 - fi) * (1 - fj) + at_(i0 + 1, j0) * fi * (1 - fj)
             + at_(i0, j0 + 1) * (1 - fi) * fj + at_(i0 + 1, j0 + 1) * fi * fj)
        disp = np.stack([d * np.sin(T_f), -d * np.cos(T_f), np.zeros(len(d))], 1)
        bvh_sa_key = hm_cache.get("bvh_sash")
        bvh_sk_key = hm_cache.get("bvh_body")
        if bvh_sa_key is not None and bvh_sk_key is not None and len(tuck_ids):
            V_cand = F.V + disp
            for idx_v in tuck_ids:
                p_v = V_cand[idx_v]
                t_v = T_f[idx_v]
                d_v = Vector((math.sin(t_v), -math.cos(t_v), 0.0))
                z_q = max(float(p_v[2]), z_sash + 0.001)
                hs = bvh_sa_key.ray_cast(Vector((ax[0], ax[1], z_q)) + d_v * 0.42, -d_v, 0.42)
                if hs[0] is not None:
                    r_sash_k = 0.42 - hs[3]
                    hb = bvh_sk_key.ray_cast(Vector((ax[0], ax[1], float(p_v[2]))) + d_v * 0.42, -d_v, 0.42)
                    r_body_k = (0.42 - hb[3]) if hb[0] is not None else 0.0
                    r_lo = r_body_k + (0.00005 if is_in[idx_v] else 0.00025)
                    r_hi = max(r_lo, r_sash_k - (0.00185 if is_in[idx_v] else 0.00160))
                    r_cur_k = math.hypot(p_v[0] - ax[0], p_v[1] - ax[1])
                    if r_cur_k > r_hi or r_cur_k < r_lo:
                        r_tgt = min(max(r_cur_k, r_lo), r_hi)
                        r_new = lerp(r_cur_k, r_tgt, float(w_tuck[idx_v]))
                        disp[idx_v, 0] = (ax[0] + r_new * math.sin(t_v)) - F.V[idx_v, 0]
                        disp[idx_v, 1] = (ax[1] - r_new * math.cos(t_v)) - F.V[idx_v, 1]
        return disp
    F.shell = shell
    return F


def _tilted_band(ss, ct, R, ph, s0, w, tilt_amp, side, lf_edge, lf_mid, t_thick):
    """Closed slightly tilted bandage band with borders tucked cleanly into the 0.8 mm base band."""
    prof = ((0.0, 0.0), (0.15, 0.7), (0.5, 1.0), (0.85, 0.7), (1.0, 0.0))
    nphi = len(ph)
    G = np.zeros((nphi + 1, len(prof), 3))
    N = np.zeros((nphi + 1, len(prof), 3))
    for i in range(nphi + 1):
        a = ph[i % nphi]
        d = X_AX * math.cos(a) + Y_AX * math.sin(a)
        sc = s0 + tilt_amp * math.sin(a + 0.55 * side)
        for q, (x, h) in enumerate(prof):
            s = sc + w * x
            c = lg.along(ss, ct, s)
            rr = lg.along(ss, R, s)[i % nphi]
            lf = lerp(lf_edge, lf_mid, h) + t_thick * h
            G[i, q] = c + d * (rr + lf)
            N[i, q] = d
    return G, N


def thigh_wraps(car, skin, C):
    """Crimson bandage wraps on both thighs: closed 0.8 mm base band, 1.2 mm helix turns over it with tucked ends, clean flat knot."""
    LEN = THIGH_Z[1] - THIGH_Z[0]
    for side in (1, -1):
        Tl = skin.T[(skin.P0[skin.T][:, :, 0] * side > 0).all(1) & (skin.wleg[skin.T] > 0.5).all(1)]
        zs = np.linspace(THIGH_Z[0] - 0.016, THIGH_Z[1] + 0.016, 28)
        st = [np.append((lerp(C.B["LowerLeg"], C.B["UpperLeg"], (z - C.B["LowerLeg"][2]) / (C.B["UpperLeg"][2] - C.B["LowerLeg"][2])) * (side, 1, 1))[:2], z) for z in zs]
        ct, R, ph = lg.rings(skin, Tl, st, Z_AX, X_AX, Y_AX, 56)
        rawR = R.copy()
        for _ in range(3):
            R[1:-1] = np.maximum(0.5 * R[1:-1] + 0.25 * (R[2:] + R[:-2]), rawR[1:-1])
            ct[1:-1] = 0.5 * ct[1:-1] + 0.25 * (ct[2:] + ct[:-2])
        ss = zs - THIGH_Z[0]
        nphi = len(ph)

        # Closed base band at 0.8 mm off the skin, with tucked top/bottom borders
        prof_b = ((0.003, 0.0002), (0.0, 0.0008), (0.25, 0.0008), (0.50, 0.0008), (0.75, 0.0008), (1.0, 0.0008), (0.997, 0.0002))
        G_base = np.zeros((nphi + 1, len(prof_b), 3))
        N_base = np.zeros((nphi + 1, len(prof_b), 3))
        for i in range(nphi + 1):
            a = ph[i % nphi]
            d = X_AX * math.cos(a) + Y_AX * math.sin(a)
            tilt = 0.0040 * math.sin(a + 0.55 * side)
            for q, (xf, lf_b) in enumerate(prof_b):
                s = 0.001 + (LEN - 0.002) * xf + tilt
                rr = lg.along(ss, R, s)[i % nphi]
                G_base[i, q] = lg.along(ss, ct, s) + d * (rr + lf_b)
                N_base[i, q] = d

        # Tilted irregular helix turns 1.2 mm over the 0.8 mm base band, ends & edges tucked cleanly into the base band
        rng = np.random.default_rng(21 + (side < 0))
        W_, PT = 0.025, 0.0165
        turns = (LEN - W_ * 0.85) / PT
        n_step = 26
        m = int(turns * n_step) + 1
        wob = rng.normal(0, 0.0012, int(turns) + 3)
        tilt_r = rng.normal(0, 0.0018, int(turns) + 3)
        prof_h = ((0.0, -0.30), (0.06, 0.85), (0.16, 1.0), (0.50, 0.80), (0.80, 0.35), (1.0, -0.30))
        G_hx = np.zeros((m, len(prof_h), 3))
        N_hx = np.zeros((m, len(prof_h), 3))
        for i in range(m):
            k = i / n_step
            a = 2 * math.pi * k * side
            j = int(k)
            w0 = lerp(wob[j], wob[j + 1], k - j) + tilt_r[j] * math.sin(a) * 0.55 + 0.0040 * math.sin(a + 0.55 * side)
            pa = (a + math.pi) % (2 * math.pi) / (2 * math.pi) * nphi
            p0 = int(pa) % nphi
            d = X_AX * math.cos(a) + Y_AX * math.sin(a)
            end_taper = sst(0.0, 0.35, k) * (1.0 - sst(turns - 0.35, turns, k))
            for q, (x, h) in enumerate(prof_h):
                s = float(np.clip(0.001 + PT * k + W_ * x + (w0 if 0.05 < x < 0.90 else 0.5 * w0), 0.001, LEN - 0.001))
                rr = lg.along(ss, R, s)
                r_at = rr[p0] * (1 - pa % 1) + rr[(p0 + 1) % nphi] * (pa % 1)
                lf = 0.0008 + (0.0012 * end_taper * h if h > 0 else h * 0.0008)
                G_hx[i, q] = lg.along(ss, ct, s) + d * (r_at + lf)
                N_hx[i, q] = d

        grids = [(G_base, N_base, LEN, WRAP), (G_hx, N_hx, W_, WRAP)]
        grids.append(_tilted_band(ss, ct, R, ph, 0.001, 0.018, 0.0040, side, 0.0006, 0.0016, 0.0005) + (0.018, WRAP))
        grids.append(_tilted_band(ss, ct, R, ph, LEN - 0.019, 0.018, 0.0040, side, 0.0006, 0.0017, 0.0006) + (0.018, WRAP))
        grids.append(_tilted_band(ss, ct, R, ph, LEN - 0.013, 0.0042, 0.0040, side, 0.0014, 0.0022, 0.0012) + (0.0042, GOLD_CORD))

        for G_, N_, wd, mat in grids:
            nu, nv = G_.shape[:2]
            V = G_.reshape(-1, 3)
            uv = np.zeros((nu, nv, 3))
            uv[..., 0] = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G_[:, 1], axis=0), axis=1))])[:, None]
            uv[..., 1] = np.linspace(0, wd, nv)[None, :]
            car.put(V, lg.face_out(lg.grid_faces(nu, nv, mat), V, N_.reshape(-1, 3)), lg.nearest_w(skin, V, side), uv=uv.reshape(-1, 3))

        # Small flat knot on the outer side of EACH thigh with two short hanging ends
        d = cl.unit(np.array((side * 0.98, -0.18, 0.0)))
        ang_k = math.atan2(d[1], d[0])
        k_idx = int(((ang_k + math.pi) / (2 * math.pi)) * nphi) % nphi
        s_k = LEN - 0.011 + 0.0040 * math.sin(ang_k + 0.55 * side)
        pk = lg.along(ss, ct, s_k) + d * (lg.along(ss, R, s_k)[k_idx] + 0.0024)
        Wp = lg.nearest_w(skin, pk[None], side)[0]
        down = -Z_AX
        wdir = cl.unit(np.cross(d, down))
        Vk0, Fk = lg.ico(np.zeros(3), 0.0080, 2)
        Vk = pk + d * 0.0014 + (Vk0[:, 0:1] * d * 0.34 + Vk0[:, 1:2] * wdir * 1.12 + Vk0[:, 2:3] * down * 0.85)
        car.put(Vk, lg.face_out([(q, WRAP) for q in Fk], Vk, pk - d * 0.01), np.tile(Wp, (len(Vk), 1)), nodes=lg.rigid(car, pk, len(Vk)))
        P_cinch = np.array([pk + d * (0.0036 * math.cos(a) + 0.0014) + down * (0.0074 * math.sin(a)) for a in np.linspace(-1.3, 1.3, 9)])
        Vc, Fc, oc = lg.tube(P_cinch, 0.0013, 5, True)
        car.put(Vc, lg.face_out([(q, GOLD_CORD) for q in Fc], Vc, oc), np.tile(Wp, (len(Vc), 1)), nodes=lg.rigid(car, pk, len(Vc)))

        for sp, L_end in ((0.22 * side, 0.052), (-0.18 * side, 0.040)):
            t = np.linspace(0, 1, 9)
            mid = []
            for q in t:
                z_q = pk[2] - L_end * q
                s_q = float(np.clip(z_q - THIGH_Z[0], ss[0], ss[-1]))
                r_q = lg.along(ss, R, s_q)[k_idx]
                c_q = lg.along(ss, ct, s_q)
                p_surf = np.array((c_q[0], c_q[1], z_q)) + d * (r_q + 0.0026 + 0.0008 * math.sin(math.pi * q)) + wdir * (sp * L_end * q)
                mid.append(p_surf)
            mid = np.array(mid)
            wd_t = 0.0068 * (0.50 + 0.50 * sst(0.0, 0.25, t)) * (1.0 - 0.35 * sst(0.75, 1.0, t))
            add_ribbon(car, mid, np.tile(wdir, (9, 1)), wd_t, np.tile(d, (9, 1)), 0.0014, WRAP,
                       np.tile(Wp, (54, 1)), nodes=lg.rigid(car, pk, 54), free=np.zeros(54), uv_len=t * L_end, uv_w=0.014)


def _hip_cords(car, skin, C, b_skin):
    """Two thin gold cords of the high-cut brief rising over each hip bone above the horizontal sash and tucking under it."""
    M = C.M
    ax = np.array((0.0, -M["hipf"]))
    z_top = M["crotch"] + SASH_H[1]
    r_fn = lambda q: lerp(0.0007, 0.0014, float(sst(0.0, 0.22, min(q, 1.0 - q))))  # noqa: E731
    for side in (1, -1):
        for z_peak, t_span in ((0.024, (0.60, 2.42)), (0.011, (0.68, 2.34))):
            us = np.linspace(0.0, 1.0, 25)
            pts = []
            for u in us:
                t = side * lerp(t_span[0], t_span[1], u)
                arch = math.sin(math.pi * u) ** 1.15
                z = z_top - 0.014 + (0.014 + z_peak) * arch
                d = Vector((math.sin(t), -math.cos(t), 0.0))
                h = b_skin.ray_cast(Vector((ax[0], ax[1], z)) + d * 0.35, -d, 0.35)
                if h[0] is not None:
                    loc, nn = np.array(h[0]), np.array(h[1])
                else:
                    loc, nn = np.array((ax[0], ax[1], z)) + np.array(d) * 0.14, np.array(d)
                lift = lerp(-0.0003, 0.0014, sst(0.08, 0.26, min(u, 1.0 - u)))
                pts.append(loc + nn * lift)
            Vc, Fc, oc = lg.tube(np.array(pts), r_fn, 6, True)
            car.put(Vc, lg.face_out([(q, GOLD_CORD) for q in Fc], Vc, oc), lg.nearest_w(skin, Vc, side))


class SashCar(lg.Car):
    """Legs carrier: keeps the sash body clear of brief & skin in every body key and exposes last_V for long_panel."""

    def place(self):
        V = super().place().copy()
        if hasattr(self, "sash_slice") and np.abs(self.L.last[0] - self.L.base[0]).max() > 1e-6:
            sa, sb = self.sash_slice
            P_sk = self.L.last[0]
            P_br = self.brief.last[0]
            V_un = np.vstack([P_sk, P_br])
            N_un = np.vstack([bf.vnormals(P_sk, self.skin.T), self.brief.last[1]])
            T_un = self.under_tris
            b_un = BVHTree.FromPolygons([tuple(p) for p in V_un], T_un.tolist())
            req_arr = self.sash_req
            for i in range(sa, sb):
                p = V[i]
                req = float(req_arr[i - sa])
                loc, _, fi, dist = b_un.find_nearest(Vector(p))
                if loc is not None and dist < 0.025:
                    loc_a = np.array(loc)
                    tri = T_un[fi]
                    n_loc = cl.unit((N_un[tri] * bf.bary_of(V_un, tri, loc_a)[:, None]).sum(0))
                    h = (p - loc_a) @ n_loc
                    if h < req:
                        V[i] = p + n_loc * (req - h)
        self.last_V = V
        return V


def build_sash(car, skin, C, brief, f_front, f_back, z_bot, z_top):
    """Closed base sash cylinder (>= 2.5 mm off skin, >= 2.0 mm off brief) + 3 overlapping turns closed cleanly at their ends."""
    M = C.M
    ax = np.array((0.0, -M["hipf"]))
    P_sk = skin.P0
    T_sk = skin.T[(skin.warm[skin.T] < 0.5).all(1)]
    P_br, T_br = brief.base[0], brief.cl.T
    parts_V = [P_sk, P_br]
    T_all = [tuple(t) for t in T_sk] + [tuple(t + len(P_sk)) for t in T_br]
    off = len(P_sk) + len(P_br)
    for fp in (f_front, f_back):
        if fp is not None:
            parts_V.append(fp.V)
            T_all.extend(tuple(int(i) + off for i in q) for q, _m, _, _ in fp.f)
            off += len(fp.V)
    V_all = np.vstack(parts_V)
    bvh_sk = BVHTree.FromPolygons([tuple(p) for p in P_sk], [tuple(t) for t in T_sk])
    bvh_un = BVHTree.FromPolygons([tuple(p) for p in V_all], T_all)

    nphi, nz = 72, 17
    ts = np.linspace(-math.pi, math.pi, nphi, endpoint=False)
    zs = np.linspace(z_bot - 0.002, z_top + 0.002, nz)
    R_sk = np.zeros((nz, nphi))
    R_base = np.zeros((nz, nphi))
    for i, z in enumerate(zs):
        for j, t in enumerate(ts):
            d = Vector((math.sin(t), -math.cos(t), 0.0))
            o = Vector((ax[0], ax[1], z)) + d * 0.42
            hs = bvh_sk.ray_cast(o, -d, 0.42)
            hu = bvh_un.ray_cast(o, -d, 0.42)
            rs = (0.42 - hs[3]) if hs[0] is not None else 0.12
            ru = (0.42 - hu[3]) if hu[0] is not None else rs
            R_sk[i, j] = rs
            R_base[i, j] = max(rs + 0.0025, ru + 0.0020)
    R_raw = R_base.copy()
    for _ in range(3):
        R_base = np.maximum(0.5 * R_base + 0.25 * (np.roll(R_base, 1, 1) + np.roll(R_base, -1, 1)), R_raw)

    def r_at(z_q, j_col):
        return np.interp(z_q, zs, R_base[:, j_col])

    def r_sk_at(z_q, j_col):
        return np.interp(z_q, zs, R_sk[:, j_col])

    sash_V, sash_T, sash_req = [], [], []

    def add_closed_ring(Z_grid, R_grid, N_grid, col_req):
        nu, nv = Z_grid.shape
        G = np.zeros((nu, nv, 3))
        for j in range(nu):
            d = np.array((math.sin(ts[j]), -math.cos(ts[j]), 0.0))
            G[j, :, 0] = ax[0] + d[0] * R_grid[j]
            G[j, :, 1] = ax[1] + d[1] * R_grid[j]
            G[j, :, 2] = Z_grid[j]
        Vf = G.reshape(-1, 3)
        F_raw = lg.grid_faces(nu, nv, SASH, closed=True)
        F_out = lg.face_out(F_raw, Vf, N_grid.reshape(-1, 3))
        b = len(sash_V)
        sash_V.extend(Vf)
        sash_req.extend(np.tile(col_req, nu))
        for q, _ in F_out:
            sash_T.append(tuple(b + k for k in q))
        car.put(Vf, F_out, lg.nearest_w(skin, Vf))

    # 1. Closed base cylinder, welded first-to-last column (closed=True), rims tucked cleanly
    nv_b = 9
    Zb = np.zeros((nphi, nv_b))
    Rb = np.zeros((nphi, nv_b))
    Nb = np.zeros((nphi, nv_b, 3))
    fracs = (0.006, 0.0, 0.14, 0.36, 0.50, 0.64, 0.86, 1.0, 0.994)
    for j in range(nphi):
        d = np.array((math.sin(ts[j]), -math.cos(ts[j]), 0.0))
        for q, f in enumerate(fracs):
            z_q = lerp(z_bot, z_top, f)
            Zb[j, q] = z_q
            if q in (0, nv_b - 1):
                Rb[j, q] = max(r_sk_at(z_q, j) + 0.0008, r_at(z_q, j) - 0.0008)
            else:
                Rb[j, q] = r_at(z_q, j)
            Nb[j, q] = d
    add_closed_ring(Zb, Rb, Nb, [0.0008 if q in (0, nv_b - 1) else 0.0020 for q in range(nv_b)])

    # 2. Three overlapping closed cloth turns over the base cylinder, tucked closed at their ends down to z_bot
    turns_spec = [
        # (top_fn, bot_fn, prof_off_over_rbase)
        (lambda t: z_top,
         lambda t: z_top - 0.036 - 0.004 * math.sin(t - KNOT) + 0.005 * math.exp(-((t - KNOT) / 0.28) ** 2),
         ((0.0, -0.0004), (0.08, 0.0012), (0.45, 0.0014), (0.82, 0.0018), (0.94, 0.0016), (1.0, -0.0002))),
        (lambda t: z_top - 0.017,
         lambda t: z_top - 0.058 - 0.004 * math.sin(t - KNOT + 0.9) + 0.006 * math.exp(-((t - KNOT) / 0.28) ** 2),
         ((0.0, -0.0002), (0.35, 0.0003), (0.60, 0.0009), (0.85, 0.0016), (0.95, 0.0014), (1.0, -0.0002))),
        (lambda t: z_top - 0.038,
         lambda t: z_bot,
         ((0.0, -0.0002), (0.35, 0.0002), (0.62, 0.0008), (0.86, 0.0014), (0.95, 0.0012), (1.0, -0.0006))),
    ]
    for zt_fn, zb_fn, prof_t in turns_spec:
        nv_t = len(prof_t)
        Zt = np.zeros((nphi, nv_t))
        Rt = np.zeros((nphi, nv_t))
        Nt = np.zeros((nphi, nv_t, 3))
        for j in range(nphi):
            t = ts[j]
            d = np.array((math.sin(t), -math.cos(t), 0.0))
            zt_j, zb_j = zt_fn(t), zb_fn(t)
            for q, (xf, dr) in enumerate(prof_t):
                z_q = lerp(zt_j, zb_j, xf)
                Zt[j, q] = z_q
                Rt[j, q] = r_at(z_q, j) + dr
                Nt[j, q] = d
        add_closed_ring(Zt, Rt, Nt, [0.0014 if q in (0, nv_t - 1) else 0.0020 for q in range(nv_t)])

    bvh_sash = BVHTree.FromPolygons([tuple(p) for p in sash_V], sash_T)
    return bvh_sash, np.array(sash_V), sash_T, np.array(sash_req, float)


def _sash_knot_and_ends(car, C, skin, bvh_sash, sash_V, sash_T, pk, n_k, W_knot):
    """Real folded sash knot at pk, closed under-knot piece joining both tails at root, and two clean hanging ends."""
    M = C.M
    ax = np.array((0.0, -M["hipf"], 0.0))
    up = Z_AX
    x_dir = cl.unit(np.cross(up, n_k))
    rigid_n = lg.rigid(car, pk, 1)

    def add_mesh(V_grid, O_grid):
        Vf = V_grid.reshape(-1, 3)
        car.put(Vf, lg.face_out(lg.grid_faces(*V_grid.shape[:2], SASH), Vf, O_grid.reshape(-1, 3)),
                np.tile(W_knot, (len(Vf), 1)), nodes=[rigid_n[0]] * len(Vf))

    # Center folded knot wrap
    nu_k, nv_k = 15, 13
    Vk, Ok = np.zeros((nu_k, nv_k, 3)), np.zeros((nu_k, nv_k, 3))
    for i, a in enumerate(np.linspace(-1, 1, nu_k)):
        for j, b in enumerate(np.radians(np.linspace(-118, 118, nv_k))):
            bul = 1.0 - 0.34 * abs(a) ** 2.4
            cr = 0.0018 * math.sin(7.5 * a + 0.8 * math.sin(b)) * math.cos(b * 0.5)
            edge = -0.004 * max(0.0, abs(a) - 0.86) / 0.14
            h = 0.0025 + ((0.0115 * bul + cr + edge) if math.cos(b) > 0 else 0.008) * math.cos(b)
            Vk[i, j] = pk + x_dir * (a * 0.020 * (1 + 0.10 * math.cos(2 * b)) + 0.003 * math.sin(b)) + up * ((0.026 * bul + cr) * math.sin(b)) + n_k * h
            Ok[i, j] = n_k * math.cos(b) + up * math.sin(b) + x_dir * a * 0.7
    add_mesh(Vk, Ok)

    # Gathering cloth folds entering the knot from both sides along the sash
    rk = math.hypot(pk[0] - ax[0], pk[1] - ax[1])
    for s in (1, -1):
        Vs, Os = np.zeros((9, 11, 3)), np.zeros((9, 11, 3))
        for i, a in enumerate(np.linspace(0, 1, 9)):
            for j, b in enumerate(np.linspace(-1, 1, 11)):
                t = KNOT + s * (0.010 + 0.056 * a) / rk
                d = np.array((math.sin(t), -math.cos(t), 0.0))
                z = pk[2] + b * lerp(0.019, 0.012, a ** 1.5) + 0.003 * s * a
                hit = bvh_sash.ray_cast(Vector(ax + d * 0.5 + Z_AX * z), Vector(-d), 0.5)
                loc = np.array(hit[0]) if hit[0] is not None else ax + d * rk + Z_AX * z
                h = (0.0095 * (1 - a) ** 1.2 + 0.0014 * (1 - a)) * (1 - abs(b) ** 3) + 0.0018 * math.sin(6.0 * b) * (1 - a) * (1 - abs(b)) - 0.0012 * max(a, abs(b) ** 4)
                Vs[i, j], Os[i, j] = loc + d * h, d
        add_mesh(Vs, Os)

    # Two closed two-sided cloth loops of different lengths emerging from the knot
    for ang_l, L_loop, w_loop, out_l in ((-0.42, 0.056, 0.015, 0.011), (0.50, 0.042, 0.013, 0.009)):
        dir_l = cl.unit(-up * math.cos(ang_l) + x_dir * math.sin(ang_l))
        w_vec = cl.unit(np.cross(n_k, dir_l))
        ts_l = np.linspace(0.0, 2 * math.pi, 21)
        P_loop = np.array([
            pk + dir_l * (L_loop * 0.5 * (1.0 - math.cos(q)))
            + n_k * (0.003 + out_l * math.sin(q * 0.5) * (0.65 + 0.50 * math.sin(q)))
            for q in ts_l
        ])
        tan_l = np.gradient(P_loop, axis=0)
        nrm_l = np.cross(tan_l, w_vec)
        nrm_l /= np.maximum(np.linalg.norm(nrm_l, axis=1), 1e-9)[:, None]
        wd_l = w_loop * 0.5 * (0.45 + 0.55 * np.sin(ts_l * 0.5))
        add_ribbon(car, P_loop, np.tile(w_vec, (len(ts_l), 1)), wd_l, nrm_l, 0.0020, SASH,
                   np.tile(W_knot, (len(ts_l) * 6, 1)), nodes=[rigid_n[0]] * (len(ts_l) * 6))

    sash_proxy = types.SimpleNamespace(base=(sash_V,), cl=types.SimpleNamespace(T=np.array(sash_T)))
    hm_t = cj.hang_map(C, skin, pk[2] + 0.006, 0.45, sash_proxy)
    ax_t, zs_t, ts_t, R_t = hm_t
    lu = skin.groups.index("LeftUpperLeg")
    hp = skin.groups.index("Hips")
    W_tail_low = np.zeros(len(skin.groups))
    W_tail_low[lu] = lg.TAIL_THIGH
    W_tail_low[hp] = 1.0 - lg.TAIL_THIGH

    # Closed piece under the knot joining both tails at their root so no white hole opens in guardia
    nu_g, nv_g = 7, 7
    V_g = np.zeros((nv_g, nu_g, 3))
    z_g0, z_g1 = pk[2] + 0.004, pk[2] - 0.092
    for j, vg in enumerate(np.linspace(0.0, 1.0, nv_g)):
        zg = lerp(z_g0, z_g1, vg)
        zi = int(np.argmin(np.abs(zs_t - zg)))
        w_g = lerp(0.046, 0.068, vg)
        r_cg = float(np.interp(KNOT, ts_t, R_t[zi], period=2 * math.pi))
        for i, ug in enumerate(np.linspace(0.0, 1.0, nu_g)):
            tg = KNOT + (ug - 0.5) * w_g / max(r_cg, 0.08)
            rg = float(np.interp(tg, ts_t, R_t[zi], period=2 * math.pi)) + 0.0020
            V_g[j, i] = (ax_t[0] + rg * math.sin(tg), ax_t[1] - rg * math.cos(tg), zg)
    dv_g, du_g = np.gradient(V_g, axis=0), np.gradient(V_g, axis=1)
    n_g = np.cross(dv_g, du_g)
    n_g /= np.maximum(np.linalg.norm(n_g, axis=2), 1e-9)[..., None]
    out_g = V_g - np.array((ax_t[0], ax_t[1], 0.0))[None, None, :]
    out_g[..., 2] = 0.0
    n_g = np.where((n_g * out_g).sum(2)[..., None] < 0, -n_g, n_g)
    Vin_g = V_g - n_g * 0.0020
    Mg = nv_g * nu_g
    Vg_both = np.vstack([V_g.reshape(-1, 3), Vin_g.reshape(-1, 3)])
    ng_both = np.vstack([n_g.reshape(-1, 3), -n_g.reshape(-1, 3)])
    fg = []
    for j in range(nv_g - 1):
        for i in range(nu_g - 1):
            qo = (j * nu_g + i, (j + 1) * nu_g + i, (j + 1) * nu_g + i + 1, j * nu_g + i + 1)
            qi = tuple(Mg + k for k in (qo[0], qo[3], qo[2], qo[1]))
            fg.append((_orient_poly(qo, Vg_both, ng_both[list(qo)].mean(0)), SASH, True))
            fg.append((_orient_poly(qi, Vg_both, ng_both[list(qi)].mean(0)), SASH, True))
    for i in range(nu_g - 1):
        fg.append((_orient_poly((i, i + 1, Mg + i + 1, Mg + i), Vg_both, Z_AX), SASH, False))
        a, b = (nv_g - 1) * nu_g + i, (nv_g - 1) * nu_g + i + 1
        fg.append((_orient_poly((a, Mg + a, Mg + b, b), Vg_both, -Z_AX), SASH, False))
    for j in range(nv_g - 1):
        a, b = j * nu_g, (j + 1) * nu_g
        fg.append((_orient_poly((a, Mg + a, Mg + b, b), Vg_both, V_g[j, 0] - V_g[j, 1]), SASH, False))
        a, b = j * nu_g + nu_g - 1, (j + 1) * nu_g + nu_g - 1
        fg.append((_orient_poly((a, b, Mg + b, Mg + a), Vg_both, V_g[j, -1] - V_g[j, -2]), SASH, False))
    bg = sst(pk[2] - 0.015, pk[2] - 0.145, V_g[:, :, 2].ravel())[:, None]
    Wg_both = np.tile(W_knot[None, :] * (1.0 - bg) + W_tail_low[None, :] * bg, (2, 1))
    nodes_g = []
    for idx_v in range(len(Vg_both)):
        if (idx_v % Mg) // nu_g == 0:
            nodes_g.append(rigid_n[0])
        else:
            car.Q.append(tuple(Vg_both[idx_v]))
            nodes_g.append(len(car.Q) - 1)
    for q, _, _ in fg:
        for a_g, b_g in zip(q, q[1:] + q[:1]):
            na, nb = nodes_g[a_g], nodes_g[b_g]
            if na != nb:
                car.links.append((min(na, nb), max(na, nb)))
    car.put(Vg_both, [(q, m) for q, m, _ in fg], Wg_both, nodes=nodes_g)
    k0_g = len(car.f) - len(fg)
    for idx_f, (_, _, sm) in enumerate(fg):
        q, m, ref, _ = car.f[k0_g + idx_f]
        car.f[k0_g + idx_f] = (q, m, ref, sm)

    # Two closed two-sided hanging sash ends separated cleanly so neither intersects or fragments the other's crane
    for dt, L_end, lf, lean, peak_k in ((0.09, TAILS[0], 0.004, TAIL_LEAN[0], 1.0),
                                        (-0.08, TAILS[1], 0.013, TAIL_LEAN[1], 0.90)):
        nu_e, nv_e = 11, 22
        thick_e = 0.0022
        us_e = np.linspace(0.0, 1.0, nu_e)
        vs_e = np.linspace(0.0, 1.0, nv_e)
        V_e = np.zeros((nv_e, nu_e, 3))
        free_e = np.zeros((nv_e, nu_e))
        z_top_e = pk[2] - 0.002
        t0_root = KNOT + dt * 0.45
        for j, v in enumerate(vs_e):
            t_c = KNOT + dt + lean * v
            w_cur = TAIL_W * (0.34 + 0.66 * sst(0.0, 0.32, v))
            for i, u in enumerate(us_e):
                x_hem = 2.0 * u - 1.0
                z_hem = z_top_e - L_end + 0.028 * abs(x_hem) * peak_k
                z = lerp(z_top_e, z_hem, v)
                zi = int(np.argmin(np.abs(zs_t - z)))
                r_c = float(np.interp(t_c, ts_t, R_t[zi], period=2 * math.pi))
                t_col = lerp(t0_root, t_c, sst(0.0, 0.25, v)) + (u - 0.5) * w_cur / max(r_c, 0.08)
                r_hull = float(np.interp(t_col, ts_t, R_t[zi], period=2 * math.pi))
                ease_e = lerp(0.003, 0.007 + lf, sst(0.04, 0.28, v)) + 0.014 * v
                pleat = (0.0020 * math.exp(-(v / 0.12) ** 2) * (math.sin(u * 7 * math.pi) ** 2)
                         + 0.0016 * sst(0.08, 0.45, v) * math.sin(2 * math.pi * 1.5 * u + 2.2 * v + 6 * dt))
                r = r_hull + ease_e + pleat
                V_e[j, i] = (ax_t[0] + r * math.sin(t_col), ax_t[1] - r * math.cos(t_col), z)
                free_e[j, i] = sst(0.08, 1.0, v)

        dv = np.gradient(V_e, axis=0)
        du = np.gradient(V_e, axis=1)
        nrm_e = np.cross(dv, du)
        nrm_e /= np.maximum(np.linalg.norm(nrm_e, axis=2), 1e-9)[..., None]
        out_e = V_e - np.array((ax_t[0], ax_t[1], 0.0))[None, None, :]
        out_e[..., 2] = 0.0
        nrm_e = np.where((nrm_e * out_e).sum(2)[..., None] < 0, -nrm_e, nrm_e)
        Vin_e = V_e - nrm_e * thick_e
        M_e = nv_e * nu_e
        V_both = np.vstack([V_e.reshape(-1, 3), Vin_e.reshape(-1, 3)])
        n_both = np.vstack([nrm_e.reshape(-1, 3), -nrm_e.reshape(-1, 3)])

        f_e = []
        for j in range(nv_e - 1):
            for i in range(nu_e - 1):
                qo = (j * nu_e + i, (j + 1) * nu_e + i, (j + 1) * nu_e + i + 1, j * nu_e + i + 1)
                qi = tuple(M_e + k for k in (qo[0], qo[3], qo[2], qo[1]))
                f_e.append((_orient_poly(qo, V_both, n_both[list(qo)].mean(0)), TAIL, True))
                f_e.append((_orient_poly(qi, V_both, n_both[list(qi)].mean(0)), SASH, True))
        for i in range(nu_e - 1):
            f_e.append((_orient_poly((i, i + 1, M_e + i + 1, M_e + i), V_both, Z_AX), SASH, False))
            a, b = (nv_e - 1) * nu_e + i, (nv_e - 1) * nu_e + i + 1
            f_e.append((_orient_poly((a, M_e + a, M_e + b, b), V_both, -Z_AX), SASH, False))
        for j in range(nv_e - 1):
            a, b = j * nu_e, (j + 1) * nu_e
            f_e.append((_orient_poly((a, M_e + a, M_e + b, b), V_both, V_e[j, 0] - V_e[j, 1]), SASH, False))
            a, b = j * nu_e + nu_e - 1, (j + 1) * nu_e + nu_e - 1
            f_e.append((_orient_poly((a, b, M_e + b, M_e + a), V_both, V_e[j, -1] - V_e[j, -2]), SASH, False))

        z_out = V_e[:, :, 2].ravel()
        blend = sst(pk[2] - 0.015, pk[2] - 0.145, z_out)[:, None]
        W_e = np.tile(W_knot[None, :] * (1.0 - blend) + W_tail_low[None, :] * blend, (2, 1))
        uv_o = np.stack([np.tile(us_e if dt > 0 else 1.0 - us_e, nv_e),
                         np.repeat((1.0 - vs_e) * L_end / 0.42, nu_e),
                         np.zeros(M_e)], 1)
        uv_i = np.full((M_e, 3), -9.0)
        uv_both = np.vstack([uv_o, uv_i])
        free_both = np.concatenate([free_e.ravel(), free_e.ravel()])

        nodes_e = []
        for idx_v in range(len(V_both)):
            j_row = (idx_v % M_e) // nu_e
            if j_row == 0:
                nodes_e.append(rigid_n[0])
            else:
                car.Q.append(tuple(V_both[idx_v]))
                nodes_e.append(len(car.Q) - 1)
        for q, _, _ in f_e:
            for a_e, b_e in zip(q, q[1:] + q[:1]):
                na, nb = nodes_e[a_e], nodes_e[b_e]
                if na != nb:
                    car.links.append((min(na, nb), max(na, nb)))
        car.put(V_both, [(q, m) for q, m, _ in f_e], W_e, nodes=nodes_e, free=free_both, uv=uv_both)
        k0 = len(car.f) - len(f_e)
        for idx_f, (_, _, sm) in enumerate(f_e):
            q, m, ref, _ = car.f[k0 + idx_f]
            car.f[k0 + idx_f] = (q, m, ref, sm)


def legs(C, body, rig, skin, keys):
    NP, M = bf.vnormals(skin.P0, skin.T), C.M
    ghost = gu.Ghost(skin)
    keep_cfg = (lg.SASH_H, lg.KNOT, dict(lg.VAR), cl.GROOVE)
    lg.SASH_H, lg.KNOT, lg.VAR, cl.GROOVE = SASH_H, KNOT, dict(lg.VAR, end="pico"), 0.0004
    try:
        brief_spec = dict(top=0.098, brief=dict(side=0.060, gus=(0.28, 0.46), taper=(0.6, 1.0), curve=(1.6, 1.3)))
        brief = cj.layer(skin, C, cl.cut_shorts(C, brief_spec), 0.0012, NP, torso=True, split=False, trim=0, mats=(PANTS, PANTS))
        brief.wall_mat = PANTS

        b_skin = BVHTree.FromPolygons([tuple(p) for p in skin.P0], [tuple(t) for t in skin.T])
        z_bot = M["crotch"] + SASH_H[0]
        z_top = M["crotch"] + SASH_H[1]
        panel_top = z_bot + 0.015

        # Keep brief's upper waist cleanly inside the sash & panel tops without pushing below skin
        Vb = brief.base[0].copy()
        for i in np.where(Vb[:, 2] > z_bot - 0.025)[0]:
            d = np.array((Vb[i, 0], Vb[i, 1] + M["hipf"], 0.0))
            ln = np.linalg.norm(d)
            if ln < 1e-6:
                continue
            d /= ln
            hs = b_skin.ray_cast(Vector((0, -M["hipf"], Vb[i, 2])), Vector(d), 0.4)
            if hs[0] is not None:
                r_skin = math.hypot(hs[0].x, hs[0].y + M["hipf"])
                lim = r_skin + 0.00015 + 0.35 * max(0.0, z_bot - 0.005 - Vb[i, 2])
                over = math.hypot(Vb[i, 0], Vb[i, 1] + M["hipf"]) - lim
                if over > 0:
                    brief.off[i] -= over
        brief.base = None
        brief.shape(skin.P0, NP)

        car = SashCar(ghost, skin.warm < 0.5)
        car.rounds, car.clear = 18, 0.0020
        car.brief = brief
        thigh_wraps(car, skin, C)
        _hip_cords(car, skin, C, b_skin)
        sash_a = len(car.V)
        bvh_sash, sash_V, sash_T, sash_req = build_sash(car, skin, C, brief, None, None, z_bot, z_top)
        sash_b = len(car.V)
        car.sash_slice = (sash_a, sash_b)
        car.sash_req = sash_req
        sk_hip_t = skin.T[(skin.P0[skin.T][:, :, 2] > z_bot - 0.06).any(1) & (skin.P0[skin.T][:, :, 2] < z_top + 0.06).any(1) & (skin.warm[skin.T] < 0.5).all(1)]
        br_hip_t = brief.cl.T[brief.base[0][brief.cl.T][:, :, 2].max(1) > z_bot - 0.06]
        car.under_tris = np.vstack([sk_hip_t, br_hip_t + len(skin.P0)])

        # Sash knot, under-knot root bridge, and two closed two-sided hanging ends on left hip
        zk = 0.5 * (z_bot + z_top)
        d_k = Vector((math.sin(KNOT), -math.cos(KNOT), 0.0))
        hit_k = bvh_sash.ray_cast(Vector((0.0, -M["hipf"], zk)) + d_k * 0.42, -d_k, 0.42)
        pk = np.array(hit_k[0]) if hit_k[0] is not None else np.array((0.14 * math.sin(KNOT), -M["hipf"] - 0.14 * math.cos(KNOT), zk))
        n_k = cl.unit(np.array((pk[0], pk[1] + M["hipf"], 0.0)))
        W_knot = lg.nearest_w(skin, pk[None], side=1)[0]
        _sash_knot_and_ends(car, C, skin, bvh_sash, sash_V, sash_T, pk, n_k, W_knot)

        car_deco = car.bind()
        # Shared hang_map over brief for the long panels (clipped 15 mm above sash lower edge, tucked under sash)
        hm = cj.hang_map(C, skin, panel_top + 0.005, 0.28, brief)
        hm_cache = {}
        f_front = long_panel(C, skin, brief, hm, True, hm_cache, z_bot, panel_top, bvh_sash=bvh_sash,
                             sash_car=car_deco, sash_slice=(sash_a, sash_b), sash_T=sash_T)
        f_back = long_panel(C, skin, brief, hm, False, hm_cache, z_bot, panel_top, bvh_sash=bvh_sash,
                            sash_car=car_deco, sash_slice=(sash_a, sash_b), sash_T=sash_T)

        return piece("legs", body, rig, skin, [brief, ghost], [car_deco, f_front, f_back], keys)
    finally:
        lg.SASH_H, lg.KNOT, lg.VAR, cl.GROOVE = keep_cfg


# ------------------------------------------------------------------ feet: Common sandals + crossing shin straps up to below the knee

def feet(C, body, rig, skin, keys):
    captured = {}
    keep_piece = lg.piece
    lg.piece = lambda slot, b, r, sk, layers, decos, k: captured.update(layers=layers, decos=decos) or None
    try:
        lg.feet(C, body, rig, skin, keys)
    finally:
        lg.piece = keep_piece
    ghost, decos = captured["layers"][0], list(captured["decos"])

    leg_car = lg.Car(ghost, skin.wleg > 0.4)
    P0 = skin.P0
    z0, z1 = SHIN_Z
    turns = 2.5
    pitch = (z1 - z0) / turns
    prof = ((-0.5, -0.5), (-0.5, 1.0), (0.0, 1.15), (0.5, 1.0), (0.5, -0.5))
    for side in (1, -1):
        Tl = skin.T[(P0[skin.T][:, :, 0] * side > 0).all(1) & (skin.wleg[skin.T] > 0.5).all(1)]
        zz = np.linspace(z0 - 0.008, z1 + 0.012, 48)
        st = [np.append((lerp(C.B["Foot"], C.B["LowerLeg"], (z - C.B["Foot"][2]) / (C.B["LowerLeg"][2] - C.B["Foot"][2])) * (side, 1, 1))[:2], z) for z in zz]
        ct, R, ph = lg.rings(skin, Tl, st, Z_AX, X_AX, Y_AX, 48)
        rawR = R.copy()
        for _ in range(3):
            R[1:-1] = np.maximum(0.5 * R[1:-1] + 0.25 * (R[2:] + R[:-2]), rawR[1:-1] - 0.0005)
            ct[1:-1] = 0.5 * ct[1:-1] + 0.25 * (ct[2:] + ct[:-2])
        ss = zz - zz[0]
        LEN = z1 - z0
        s_top = z1 - zz[0]
        m_pts = int(turns * 36) + 1
        nphi = len(ph)
        # Two opposing criss-cross shin straps (Strap 2 arches smoothly over Strap 1 at every crossing)
        for sgn in (1, -1):
            G = np.zeros((m_pts, len(prof), 3))
            N = np.zeros((m_pts, len(prof), 3))
            w_strap, t_strap = 0.0110, 0.0022
            for i in range(m_pts):
                k = i / 36.0
                lf = 0.0016 if sgn > 0 else 0.0016 + 0.0032 * (math.cos(2 * math.pi * k) ** 2)
                a = -math.pi / 2 + 2 * math.pi * k * sgn
                d = X_AX * math.cos(a) + Y_AX * math.sin(a)
                pa = (math.atan2(d[1], d[0]) + math.pi) % (2 * math.pi) / (2 * math.pi) * nphi
                p0 = int(pa) % nphi
                zc = (z0 - zz[0]) + pitch * k
                for q, (u_, h_) in enumerate(prof):
                    s = zc + w_strap * u_
                    rr = lg.along(ss, R, s)
                    r_at = rr[p0] * (1 - pa % 1) + rr[(p0 + 1) % nphi] * (pa % 1)
                    G[i, q] = lg.along(ss, ct, s) + d * (r_at + lf + t_strap * h_)
                    N[i, q] = d
            V = G.reshape(-1, 3)
            uv = np.zeros((m_pts, len(prof), 3))
            uv[..., 0] = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[:, 2], axis=0), axis=1))])[:, None]
            uv[..., 1] = np.linspace(0, w_strap, len(prof))[None, :]
            leg_car.put(V, lg.face_out(lg.grid_faces(m_pts, len(prof), CORD), V, N.reshape(-1, 3)),
                        lg.nearest_w(skin, V, side), uv=uv.reshape(-1, 3))
        # Top strap band below the knee + gold accent ring + outer bow
        for w_, lf, t_, mat in ((0.013, 0.0044, 0.0022, CORD), (0.0045, 0.0068, 0.0013, GOLD_CORD)):
            G, N = lg.ring_band(ss, ct, R, ph, X_AX, Y_AX, s_top - w_ * 0.5, w_, lf, t_)
            lg.band(leg_car, G, N, lg.nearest_w(skin, G.reshape(-1, 3), side), mat=mat)
        d = cl.unit(np.array((side * 0.86, -0.5, 0.0)))
        k = int(((math.atan2(d[1], d[0]) + math.pi) / (2 * math.pi)) * nphi) % nphi
        p = lg.along(ss, ct, s_top) + d * (lg.along(ss, R, s_top)[k] + 0.0076)
        lg.bow(leg_car, p, d, 0.020, lg.nearest_w(skin, p[None], side)[0], GOLD_CORD, (0.054, 0.044), 0.0065, free=0.0)
    return piece("feet", body, rig, skin, [ghost], decos + [leg_car.bind()], keys)


# ------------------------------------------------------------------ post-processing, checks and shots

def trim_unused(ob, min_faces=4):
    """Removes loose vertices and tiny stray disconnected face slivers (< min_faces) while keeping all shape keys."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.faces.ensure_lookup_table()
    seen = set()
    for f in bm.faces:
        if f in seen:
            continue
        comp, stack = [], [f]
        seen.add(f)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf not in seen:
                        seen.add(nf)
                        stack.append(nf)
        if len(comp) < min_faces:
            for df in comp:
                bm.faces.remove(df)
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)
    bm.to_mesh(ob.data)
    bm.free()


def settle_keys(ob, null):
    """Removes common Even smoothing bias from all keys and ensures sash tails clear brief & panels cleanly."""
    me = ob.data
    n, kb = len(me.vertices), me.shape_keys.key_blocks
    if null not in kb:
        return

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
    sash_all = np.where(mat == SASH)[0]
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
        w = sst(z0 - 0.09, z0 - 0.005, X0[:, 2]) * np.isin(mat, (SASH, PANTS, TAIL, PANEL, PANEL_CRANE, HEM))
        rider = np.where((w > 0) & (mp < 0))[0]
        near = np.array([kd.find(X0[v])[1] for v in rider])
    elif len(sash_all):
        z0 = X0[sash_all, 2].min()
    else:
        z0 = 0.90
    ends = np.where(np.isin(mat, (TAIL, SASH)) & (own > 0) & (X0[:, 2] < z0 - 0.01))[0] if len(sash_all) else np.zeros(0, int)
    pants = ([tuple(t) for q in me.polygons if q.material_index in (PANTS, PANEL, PANEL_CRANE, HEM)
              for t in ([q.vertices[0], q.vertices[j], q.vertices[j + 1]] for j in range(1, len(q.vertices) - 1))]
             if len(ends) else [])
    push = lg.clear_of(X0[ends], X0, pants, 0.0025) - X0[ends] if len(ends) and len(pants) else np.zeros((len(ends), 3))
    gone = []
    for k in list(kb)[1:]:
        D = get(k) - X0 - N
        if len(sash):
            S = D[sash]
            for _ in range(lg.SASH_EVEN):
                S = 0.5 * S + 0.5 * np.stack([np.bincount(a, S[b, c], len(sash)) for c in range(3)], 1) / deg
            D[sash] = S
            D[rider] += w[rider][:, None] * (S[near] - D[rider])
        if len(ends) and len(pants):
            D[ends] = lg.clear_of(X0[ends] + D[ends], X0 + D, pants, 0.0025) - X0[ends] - push
        k.data.foreach_set("co", (X0 + D).ravel())
        if np.linalg.norm(D, axis=1).max() < 0.00015:
            gone.append(k.name)
    for name in gone:
        ob.shape_key_remove(kb[name])
    print("CLAVES %s: lo comun a todas, %.1f mm; quedan %d (fuera: %s)" % (ob.name, np.linalg.norm(N, axis=1).max() * 1000, len(kb) - 1, " ".join(gone)))


def embroider(ob):
    """Assigns CRANE to the front left breast panel after decimation and restores all custom UVs."""
    me = ob.data
    if ob.name.split("_")[2] == NAMES["chest"]:
        hx = CHEST_CRANE[2] * 0.48
        for p in me.polygons:
            if (p.material_index == JACKET and p.normal.y < -0.35 and p.center.x > 0.020
                    and p.center.z > Z_CORD + 0.025
                    and all(abs(me.vertices[v].co.x - CHEST_CRANE[0]) < hx and abs(me.vertices[v].co.z - CHEST_CRANE[1]) < hx for v in p.vertices)):
                p.material_index = CRANE
    own_uv(ob)


def shots(body, rig, obs, which=None, px=1200):
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    bf.hide_under(body)
    pp.review_light()
    sc = bpy.context.scene
    sc.view_settings.exposure = -0.35
    sc.render.resolution_percentage = round(px / 420 * 100)
    P, H = lg.poses(), 1.70
    wig = cj.Wig(body, rig, "media_melena")
    has_keys = bool(obs[0].data.shape_keys and len(obs[0].data.shape_keys.key_blocks) > 1)

    def shot(name, pose, rz, pivot=0.52, ortho=1.12, keys="b35", hair=True):
        if which and name not in which and name.split("_")[0] + "_" not in which:
            return
        k = lg.BODY[keys] if has_keys else {}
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
    shot("c_pecho", "abajo", 10, 0.745, 0.36), shot("c_pechoizq", "abajo", -38, 0.745, 0.36), shot("c_escote", "abajo", 0, 0.745, 0.32)
    shot("c_espalda", "abajo", 180, 0.745, 0.38, hair=False), shot("c_espalda34", "abajo", 150, 0.745, 0.38, hair=False)
    shot("c_costado", "T", 90, 0.72, 0.36)
    shot("c_faja", "abajo", 35, 0.56, 0.36), shot("c_cadera", "abajo", 72, 0.54, 0.38), shot("c_fajaatras", "abajo", 170, 0.54, 0.36)
    shot("c_muslo", "abajo", 75, 0.41, 0.36), shot("c_musloizq", "abajo", -70, 0.41, 0.36)
    shot("c_panos", "abajo", 25, 0.36, 0.62), shot("c_panosatras", "abajo", 165, 0.36, 0.62)
    shot("c_venda", "abajo", 80, 0.54, 0.34), shot("c_mano", "guardia", 40, 0.74, 0.40), shot("c_manopalma", "abajo", -20, 0.47, 0.34)
    for k_, rz in (("frente", 0), ("lado", 60), ("atras", 180)):
        shot("c_puno" + k_, "puno", rz, 0.80, 0.95)
    shot("c_canilla", "abajo", 30, 0.16, 0.36), shot("c_canillaatras", "abajo", 160, 0.16, 0.36)
    shot("c_sandalia", "abajo", 25, 0.055, 0.24), shot("c_sandalialado", "abajo", 90, 0.055, 0.24)
    if has_keys:
        for b in ("b0", "b70", "b100", "pesada", "delgada", "cadera"):
            shot(b + "_34", "abajo", 25, keys=b), shot(b + "_pecho", "abajo", 10, 0.74, 0.42, keys=b)
            shot(b + "_guardia", "guardia", 25, 0.62, 0.75, keys=b), shot(b + "_perfil", "abajo", 90, 0.66, 0.62, keys=b)
            shot(b + "_sentada", "sentada", 10, 0.40, 0.95, keys=b)
    wig.remove()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def measure(body, rig, skin, obs, C):
    print("MEDIDAS: vertices a mas de 1.5 mm bajo la piel (cantidad / peor mm)")
    P = lg.poses()
    nip = np.where((skin.warm < 0.3) & (np.abs(skin.P0[:, 0]) > 0.03) & (np.abs(skin.P0[:, 1]) < 9))[0]
    nip = nip[np.argsort(skin.P0[nip, 1])]
    tips = [next(i for i in nip if skin.P0[i, 0] * s > 0) for s in (1, -1)]
    chest_ob = next((o for o in obs if o.name.split("_")[2] == NAMES["chest"]), None)
    for tag, k in lg.BODY.items():
        cl.set_keys([body] + obs, k)
        for pose in ("T", "abajo", "paso", "guardia", "sentada", "correr", "cuclillas", "patada", "arriba"):
            pg.reset_pose(rig)
            P[pose](rig, 1.0)
            bpy.context.view_layer.update()
            line = "  %-8s %-9s " % (tag, pose) + "  ".join("%s %d/%.1f" % ((o.name.split("_")[2],) + cl.inside(body, skin, o)) for o in obs)
            if chest_ob:
                dg = bpy.context.evaluated_depsgraph_get()
                e = body.evaluated_get(dg)
                B = np.array([v.co for v in e.to_mesh().vertices])
                e.to_mesh_clear()
                e = chest_ob.evaluated_get(dg)
                me = e.to_mesh()
                me.calc_loop_triangles()
                bvh = BVHTree.FromPolygons([tuple(v.co) for v in me.vertices], [tuple(t.vertices) for t in me.loop_triangles])
                e.to_mesh_clear()
                N = bf.vnormals(B, skin.T)
                bad = tot = 0
                for s in tips:
                    for i in np.where(np.linalg.norm(skin.P0 - skin.P0[s], axis=1) < 0.026)[0]:
                        tot += 1
                        bad += bvh.ray_cast(Vector(B[i] - N[i] * 0.002), Vector(N[i]), 0.06)[0] is None
                line += "  PEZON %d/%d" % (bad, tot)
            print(line)
        sys.stdout.flush()
    cl.set_keys([body] + obs, {})
    pg.reset_pose(rig)


def export_maps():
    import shutil
    tex = os.path.join(lg.GAME, "texturas")
    os.makedirs(tex, exist_ok=True)
    seen = set()
    for m in bpy.data.materials:
        if not m.name.startswith("luchador_rara_") or m.name in seen:
            continue
        seen.add(m.name)
        for k, q in lg.maps_of(m).items():
            if k in ("base", "ms", "nor") and os.path.exists(q):
                shutil.copyfile(q, os.path.join(tex, "%s_%s.png" % (m.name, k)))


RARE_LOOKS_F = (
    # (underbust_cord, front_panel, back_panel, thigh_wraps)
    (True,  "long",  "long",  "both"),  # s0: full Crimson Crane
    (False, "none",  "long",  "both"),  # s1: back panel only, open front
    (True,  "short", "short", "none"),  # s2: short mini panels, bare thighs
    (False, "long",  "none",  "left"),  # s3: front panel only, left thigh wrap
    (True,  "none",  "none",  "both"),  # s4: sash + brief + both thigh wraps
    (False, "short", "long",  "both"),  # s5: asymmetric (short front, long back)
    (True,  "short", "none",  "none"),  # s6: short front panel only, bare thighs
    (False, "none",  "short", "left"),  # s7: short back panel only, left thigh wrap
)


def _filter_faces_f(me, drop_fn):
    bm = bmesh.new()
    bm.from_mesh(me)
    drop = [f for f in bm.faces if drop_fn(f)]
    if drop:
        bmesh.ops.delete(bm, geom=drop, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
    bm.free()
    me.update()


def export():
    """Export luchador_{pecho,piernas}_rara_s0..7_f.fbx and luchador_{vendas,sandalias}_rara_f.fbx."""
    import shutil
    import gotica_casco as gc
    os.makedirs(lg.GAME, exist_ok=True)
    for s in ("arms", "feet"):
        bpy.ops.wm.open_mainfile(filepath=KIT)
        src_name = "luchador_rara_%s_f" % NAMES[s]
        name = "luchador_%s_rara_f" % NAMES[s]
        ob = bpy.data.objects[src_name]
        rig = ob.find_armature()
        for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
            bpy.data.objects.remove(o)
        me = ob.data
        ob.name = me.name = name
        me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
        me.update()
        used = {q.material_index for q in me.polygons}
        for i in reversed(range(len(me.materials))):
            if i not in used:
                me.materials.pop(index=i)
        fbx = os.path.join(ap.OUT, name + ".fbx")
        gc.export(rig, [ob], fbx)
        shutil.copyfile(fbx, os.path.join(lg.GAME, name + ".fbx"))

    for k, (ucord, fpanel, bpanel, twrap) in enumerate(RARE_LOOKS_F):
        for s in ("chest", "legs"):
            bpy.ops.wm.open_mainfile(filepath=KIT)
            src_name = "luchador_rara_%s_f" % NAMES[s]
            name = "luchador_%s_rara_s%d_f" % (NAMES[s], k)
            ob = bpy.data.objects[src_name]
            rig = ob.find_armature()
            for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
                bpy.data.objects.remove(o)
            me = ob.data
            ob.name = me.name = name
            me.vertices.foreach_set("co", [c for kb in me.shape_keys.reference_key.data for c in kb.co])
            me.update()
            if s == "chest" and not ucord:
                cord_i = next((i for i, m in enumerate(me.materials) if m and m.name == "luchador_rara_cordon_oro"), -1)
                if cord_i >= 0:
                    _filter_faces_f(me, lambda f: f.material_index == cord_i and f.calc_center_median().z < 1.24)
            if s == "legs":
                brief_idx = next((i for i, m in enumerate(me.materials) if m and m.name == "luchador_rara_calzon"), -1)
                if brief_idx >= 0:
                    brief_verts = {v for p in me.polygons if p.material_index == brief_idx for v in p.vertices}
                    for kb in me.shape_keys.key_blocks:
                        for vi in brief_verts:
                            co = kb.data[vi].co
                            if co.y < 0.0 and abs(co.x) < 0.115 and 0.83 < co.z < 0.92:
                                co.y += 0.0035
                    me.vertices.foreach_set("co", [c for kb in me.shape_keys.reference_key.data for c in kb.co])
                    me.update()
                panel_mats = {i for i, m in enumerate(me.materials) if m and m.name in ("luchador_rara_pano", "luchador_rara_pano_grulla", "luchador_rara_marfil")}
                cord_i = next((i for i, m in enumerate(me.materials) if m and m.name == "luchador_rara_cordon_oro"), -1)
                wrap_i = next((i for i, m in enumerate(me.materials) if m and m.name == "luchador_rara_venda"), -1)
                def _drop_legs(f):
                    c = f.calc_center_median()
                    is_p = f.material_index in panel_mats or (f.material_index == cord_i and c.z < 0.72)
                    if c.y < -0.02 and is_p:
                        if fpanel == "none" or (fpanel == "short" and c.z < 0.62):
                            return True
                    if c.y > 0.02 and is_p:
                        if bpanel == "none" or (bpanel == "short" and c.z < 0.62):
                            return True
                    if twrap == "none" and (f.material_index == wrap_i or (f.material_index == cord_i and c.z < 0.85)):
                        return True
                    if twrap == "left" and c.x < 0.0 and (f.material_index == wrap_i or (f.material_index == cord_i and c.z < 0.85)):
                        return True
                    return False
                _filter_faces_f(me, _drop_legs)
            out = [ob]
            if s == "legs" and at.FREE_ATTR in me.color_attributes:
                lib = np.array([d.color[0] for d in me.color_attributes[at.FREE_ATTR].data])
                if any(lib > 0):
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
                    new.name = new.data.name = name.replace("_rara", "_tela_rara")
                    out.append(new)
            for o in out:
                used = {q.material_index for q in o.data.polygons}
                for i in reversed(range(len(o.data.materials))):
                    if i not in used:
                        o.data.materials.pop(index=i)
                o.data.calc_loop_triangles()
            fbx = os.path.join(ap.OUT, name + ".fbx")
            gc.export(rig, out, fbx)
            shutil.copyfile(fbx, os.path.join(lg.GAME, name + ".fbx"))
            print("EXPORTADO %s" % name)
    bpy.ops.wm.open_mainfile(filepath=KIT)
    export_maps()


def main(args):
    global TILES
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 1200)
    cl.RARITY = RARITY
    if "export" in args:
        export()
        return
    if "solohoja" in args or "solomedir" in args:
        bpy.ops.wm.open_mainfile(filepath=KIT)
        body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
        obs = [bpy.data.objects["luchador_rara_%s_f" % NAMES[s]] for s in SLOTS if "luchador_rara_%s_f" % NAMES[s] in bpy.data.objects]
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
            keep_cap = lg.LIGHT_CAP
            lg.LIGHT_CAP = LIGHT_CAP
            try:
                lighten(ob, rig, mine + (CHEST_TRIS if s == "chest" else LEGS_TRIS))
            finally:
                lg.LIGHT_CAP = keep_cap
        trim_unused(ob)
    if keys:
        for s, ob in built.items():
            settle_keys(ob, "Thighs_Thin" if s == "chest" else "Jaw_Wide")
    if "chest" in built:
        embroider(built["chest"])
    if "legs" in built:
        own_uv(built["legs"])
    obs = [built[s] for s in SLOTS if s in built]
    tot = 0
    for o in obs:
        o.data.calc_loop_triangles()
        tot += len(o.data.loop_triangles)
        print("FINAL %s: %d triangulos, %d vertices" % (o.name, len(o.data.loop_triangles), len(o.data.vertices)))
    print("JUEGO luchador_rara: %d triangulos" % tot)
    sys.stdout.flush()
    if len(only) == len(SLOTS):
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if keys and "nomedir" not in args:
        gu.gaps(body, rig, skin, obs)
        measure(body, rig, skin, obs, C)
    if "nosheet" not in args:
        shots(body, rig, obs, which, px)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
