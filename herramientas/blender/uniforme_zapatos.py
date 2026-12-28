"""The uniform's penny loafers, built from the foot (replaces uniforme_zapatos_f.py: VRoid's shoe was ~30 loose pieces with a
dark liner showing through in patches; author 2026-12-27, «se ve fea»). Same item, names and materials, both sexes.

    blender --background --factory-startup --python uniforme_zapatos.py -- [hombre]

Out: salida/Armaduras/uniforme_zapatos_{f,m}.blend.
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

import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_tela as at  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402
import uniforme_arriba as ua  # noqa: E402     (reads "hombre" too)
import uniforme_camisa as uc  # noqa: E402

SX = ua.SX
NAME = "uniforme_zapatos_" + SX
N = 72              # columns round the shoe
SIDE, TOE, HEEL = 0.0050, 0.013, 0.005        # m of room over the foot
CLOSE = 0.0042       # m: the top line off the skin (painted stockings add nothing)
SOLE = dict(h=0.011, heel=0.020, lip=0.0028)       # sole and heel height, how far the welt stands out
OPEN = dict(back=0.060, side=0.047, front=0.058)    # m: height of the top line behind, at the sides and at the vamp
LEATHER = dict(at.DECOR_BORDE, col=(0.17, 0.09, 0.05), emit=0.0, src="brown_leather", rep=4.0, nor=1.0, mix=0.5, grain=2.2,
               rough=(0.24, 0.50))
RUBBER = dict(LEATHER, col=(0.05, 0.04, 0.035), rough=(0.6, 0.85), grain=1.5)
ss = tb.smoothstep


def closed_smooth(X, rounds):
    for _ in range(rounds):
        X = 0.5 * X + 0.25 * (np.roll(X, 1, 0) + np.roll(X, -1, 0))
    return X


def plan(F):
    """The foot's outline from above with room, N points from the toe tip round by its outer side: (points, centre line x)."""
    y0, y1 = F[:, 1].min(), F[:, 1].max()
    ys = np.linspace(y0, y1, 26)
    lo = np.array([F[np.abs(F[:, 1] - y) < 0.010][:, 0].min() for y in ys]) - SIDE
    hi = np.array([F[np.abs(F[:, 1] - y) < 0.010][:, 0].max() for y in ys]) + SIDE
    for _ in range(3):
        lo[1:-1], hi[1:-1] = 0.5 * lo[1:-1] + 0.25 * (lo[:-2] + lo[2:]), 0.5 * hi[1:-1] + 0.25 * (hi[:-2] + hi[2:])
    mid = 0.5 * (lo + hi)
    # a round toe and heel: the widths close on an ellipse past the foot's ends
    n = 400
    y = np.linspace(y0 - TOE, y1 + HEEL, n)
    w = np.interp(y, ys, 0.5 * (hi - lo))
    m = np.interp(y, ys, mid)
    t = np.clip((y - y[0]) / 0.042, 0, 1)
    h = np.clip((y[-1] - y) / 0.026, 0, 1)
    w = np.maximum(w, 0.031 * (F[:, 0].max() - F[:, 0].min()) / 0.08) * np.sqrt(1 - (1 - t) ** 2.3) * np.sqrt(1 - (1 - h) ** 2.2)
    A = np.column_stack([m + w, y])
    B = np.column_stack([m - w, y])[::-1]
    L = np.vstack([A, B[1:-1]])
    d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.vstack([L, L[:1]]), axis=0), axis=1))])
    s = np.linspace(0, d[-1], N, endpoint=False)
    C = np.vstack([L, L[:1]])
    return closed_smooth(np.column_stack([np.interp(s, d, C[:, k]) for k in (0, 1)]), 1)


def sole(O, zs, heelw, y0, y1):
    """Welt, side and bottom under the outline O: (its centre, points, triangles)."""
    # sole: welt, side, bottom; the heel block a hair wider and taller
    ax = np.array([O[:, 0].mean(), 0.5 * (y0 + y1)])
    outn = np.column_stack([np.roll(O, -1, 0)[:, 1] - np.roll(O, 1, 0)[:, 1], -(np.roll(O, -1, 0)[:, 0] - np.roll(O, 1, 0)[:, 0])])
    outn = ua.unit(outn)
    if (outn * (O - ax)).sum() < 0:
        outn = -outn
    ring = lambda r, z: np.column_stack([O + outn * np.broadcast_to(r, N)[:, None], np.broadcast_to(z, N)])  # noqa: E731
    lip = SOLE["lip"]
    step = zs * 0.55
    S = [ring(-0.004, zs + 0.0002), ring(lip * 0.8, zs + 0.0004), ring(lip, zs - 0.001), ring(lip, step), ring(lip * 0.45 + 0.0010 * heelw, step - 0.0008),
         ring(lip * 0.45 + 0.0012 * heelw, 0.0004), ring(lip * 0.2, -0.0004), ring(-0.018, -0.0004)]
    S = np.vstack(S)
    m = len(S) // N
    FS = ua.tri_of(ua.grid_faces(m, N, True)).tolist()
    S = np.vstack([S, [[*ax, -0.0004]]])
    FS += [(len(S) - 1, (m - 1) * N + c, (m - 1) * N + (c + 1) % N) for c in range(N)]
    return ax, S, np.array(FS)


def fasten(parts, flip, skin, foot, side, ids, ax, g, hold):
    """Each part onto the garment g with the weights and keys of the foot under it; hold: share of the shin the foot takes."""
    for X, Fc, mat in parts:
        X = X * flip
        Fc = np.asarray(Fc)
        tri, b, _ = tb.bary_bind(X, skin.P, foot)
        P = (skin.P[tri] * b[:, :, None]).sum(1)
        W = (skin.W[tri] * b[:, :, None]).sum(1)
        gr = ua.Graph(len(X), Fc)
        W = gr.smooth(W, 8)
        leg = [i for i, nme in enumerate(skin.names) if nme == side + "LowerLeg"]
        h = hold(X)
        W[:, ids[0]] += W[:, leg].sum(1) * h
        W[:, leg] *= (1 - h)[:, None]
        move = {}

        def at_(key, X=X, tri=tri, b=b, P=P, gr=gr, move=move):
            if key not in move:
                move[key] = gr.smooth((skin.at(key)[tri] * b[:, :, None]).sum(1) - P, 4)
            return X + move[key]
        n = np.cross(X[Fc[:, 1]] - X[Fc[:, 0]], X[Fc[:, 2]] - X[Fc[:, 0]])
        c = X[Fc[:, :3]].mean(1) - np.array([ax[0] * flip[0], ax[1], 0.012])
        first = slice(0, N * 8) if mat == 0 and len(Fc) > N * 8 else slice(N * 2, N * 4) if mat == 1 else slice(None)
        if (n[first] * c[first]).sum() < 0:
            Fc = Fc[:, ::-1]
        uv = X[Fc]
        big = np.abs(np.cross(uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0])).argmax(1)      # flat from its own side, in metres
        pick = np.array([[1, 2], [0, 2], [0, 1]])[big]
        U = np.take_along_axis(uv, np.repeat(pick[:, None], uv.shape[1], 1), 2)
        g.add(at_, W, Fc, mat, U)


def shoe(skin, side, g):
    sg = 1.0 if side == "Left" else -1.0
    zk = 1.0 if SX == "f" else 1.10
    ids = [i for i, n in enumerate(skin.names) if n in (side + "Foot", side + "Toes")]
    F = skin.P[skin.W[:, ids].sum(1) > 0.5]
    F = F[F[:, 2] < 0.05 * zk] * [sg, 1, 1]
    foot = skin.part({side + "Foot", side + "Toes", side + "LowerLeg"})
    O = plan(F)
    y0, y1 = O[:, 1].min(), O[:, 1].max()
    LN = y1 - y0
    body = BVHTree.FromPolygons((skin.P * [sg, 1, 1]).tolist(), foot.tolist())
    cx, cy = O[:, 0].mean() + 0.001, 0.045 * zk      # inside the ankle
    # columns go from the outline to the opening keeping their share of the way round
    off = O - [O[:, 0].mean(), 0]
    a = np.arctan2(off[:, 0] / 0.040, -(O[:, 1] - (y0 + 0.62 * LN)) / (0.5 * LN))
    fr = 0.5 + 0.5 * np.cos(a)          # 1 at the vamp, 0 behind
    zc = np.interp(fr, (0, 0.30, 0.62, 1.0), (OPEN["back"], OPEN["side"] + 0.004, OPEN["side"], OPEN["front"])) * zk
    zc = closed_smooth(zc, 6)
    # the top line lies on the foot (or its stocking) all round: a ray out of the ankle at its height
    rad = np.zeros(N)
    for i in range(N):
        way = Vector((math.sin(a[i]), -math.cos(a[i]), 0))
        hit = body.ray_cast(Vector((cx, cy, zc[i])) + way * 0.2, -way, 0.2)[0]
        rad[i] = math.hypot(hit.x - cx, hit.y - cy)
    rad = closed_smooth(np.maximum(rad, closed_smooth(rad, 3)), 6) + CLOSE
    C = np.column_stack([cx + rad * np.sin(a), cy - rad * np.cos(a)])
    heelw = ss(y0 + 0.56 * LN, y0 + 0.74 * LN, O[:, 1])
    zs = (SOLE["h"] + (SOLE["heel"] - SOLE["h"]) * heelw) * zk
    rows, k = [], 17
    P0 = np.column_stack([O, zs])
    for u in np.linspace(0, 1, k):
        p = 1 - np.cos(u * math.pi / 2) ** (1.0 - 0.12 * fr)
        q = np.sin(u * math.pi / 2) ** (0.95 - 0.27 * fr)
        rows.append(np.column_stack([O + (C - O) * p[:, None], zs + (zc - zs) * q]))
    G = np.array(rows)
    G = np.array([closed_smooth(r, 2) for r in G])
    flip = np.array([sg, 1, 1])
    def out_of_foot(G, gap, spread):
        X = (G * flip).reshape(-1, 3)
        tri, b, d = tb.bary_bind(X, skin.P, foot)
        n = ua.unit((tb.vnormals(skin.P, skin.T)[tri] * b[:, :, None]).sum(1)) * flip
        need = np.where(d < -0.03, 0, np.maximum(0, gap - d)).reshape(k, N)
        for _ in range(spread):     # over the leather round it
            q = np.pad(need, ((1, 1), (0, 0)), mode="edge")
            need = np.maximum(need, 0.25 * (q[:-2] + q[2:] + np.roll(need, 1, 1) + np.roll(need, -1, 1)))
        push = n.reshape(k, N, 3) * need[..., None]
        push[0, :, 2] = 0       # the welt keeps its height
        return G + push
    for _ in range(5):
        G = out_of_foot(G, 0.0035, 3)
        for i in range(1, k - 1):
            G[i] = 0.8 * G[i] + 0.1 * (G[i - 1] + G[i + 1])
    for _ in range(4):      # the top line runs clean, and off the foot
        G[-1], G[-2] = closed_smooth(G[-1], 3), closed_smooth(G[-2], 2)
        G[0] = closed_smooth(G[0], 1)
        G = out_of_foot(G, CLOSE, 2)
    dn = lambda G: ua.unit(np.cross(np.roll(G, -1, 1) - np.roll(G, 1, 1), np.gradient(G, axis=0)))  # noqa: E731
    nn = dn(G)
    if (nn[k // 2] * np.column_stack([off, np.zeros(N)])).sum() < 0:
        nn = -nn
    # the moccasin seam round the toe: a ridge of leather, and the opening's piping
    front = ss(0.42, 0.62, fr)
    ridge = np.zeros((k, N))
    ridge[9], ridge[10], ridge[11] = 0.0010, 0.0024, 0.0006
    G = G + nn * (ridge * front)[..., None]
    outer = [G[i] for i in range(k)]
    top, up = G[-1], np.array([0, 0, 1.0])
    inw = ua.unit(np.column_stack([C - closed_smooth(O, 0), np.zeros(N)]))
    inside = [top - inw * 0.0012 + up * 0.0006, top + up * 0.0016 + inw * 0.0004, top + inw * 0.0012 - up * 0.0002,
              top + inw * 0.0012 - up * 0.008, top - up * 0.018]
    V = np.vstack(outer + inside)
    nr = len(V) // N
    parts = [(V, ua.grid_faces(nr, N, True), 0)]
    O, zs = G[0, :, :2], G[0, :, 2]
    ax, S, FS = sole(O, zs, heelw, y0, y1)
    parts.append((S, FS, 1))
    # the strap over the vamp with the penny's slot, on the leather
    i0 = int(np.argmin(np.abs(O[:, 1] - (y0 + 0.40 * LN)) + (O[:, 0] < ax[0]) * 9))
    i1 = int(np.argmin(np.abs(O[:, 1] - (y0 + 0.40 * LN)) + (O[:, 0] > ax[0]) * 9))
    bvh = BVHTree.FromPolygons(np.vstack(outer).tolist(), ua.grid_faces(k, N, True).tolist())
    xs = np.linspace(-1, 1, 25)
    vs = np.array([-1.0, -0.92, -0.75, 0, 0.75, 0.92, 1.0])
    hs = np.array([-0.0005, 0.0013, 0.0019, 0.0020, 0.0019, 0.0013, -0.0005])
    yc = y0 + 0.385 * LN
    wide = 0.0095 * zk
    # by angle over the vamp: from welt to welt
    xm, half = 0.5 * (O[i0, 0] + O[i1, 0]), 0.5 * abs(O[i0, 0] - O[i1, 0])
    Q = []
    for x in xs:
        ang = x * math.radians(86)
        for v, h in zip(vs, hs):
            waist = 1 + 0.35 * abs(x) ** 2
            slot = math.exp(-(x / 0.22) ** 4) * math.exp(-(v / 0.22) ** 2) * 0.0026
            y = yc + v * wide * waist + 0.010 * abs(x) ** 2
            o = Vector((xm, y, 0.012 * zk))
            way = Vector((math.sin(ang), 0, math.cos(ang)))
            hit, nor, _, _ = bvh.ray_cast(o + way * 0.15, -way, 0.15)
            Q.append(np.array(hit) + np.array(nor) * (h * (1 - ss(0.93, 1.0, abs(x))) - slot) * (1 if nor.dot(way) > 0 else -1))
    Q = np.array(Q)
    parts.append((Q, ua.grid_faces(len(xs), len(vs), False), 0))
    fasten(parts, flip, skin, foot, side, ids, ax, g, lambda X: np.full(len(X), 0.7))      # the top line hardly follows the shin


def build():
    if SX == "m":
        tb.use_male()
    body, rig = pg.open_sex(SX)
    skin = uc.Skin(body, rig)
    g = ua.Garment(skin)
    for side in ("Left", "Right"):
        shoe(skin, side, g)
    skip = set(tb.CHAIN) | set(tb.pv.NIPPLE_KEYS.values()) | {"Bust_Big", "Bust_Lift"}
    names = [k.name for k in body.data.shape_keys.key_blocks[1:] if k.name not in skip]
    ob = g.build(NAME, rig, names, [pp.pbr_mat("uniforme_zapatos", LEATHER), pp.pbr_mat("uniforme_zapatos_suela", RUBBER)])
    del ob["pezon"]
    ob.data.color_attributes.remove(ob.data.color_attributes[at.FREE_ATTR])
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    build()
