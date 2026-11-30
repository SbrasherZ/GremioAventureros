"""Weapon kit, style sample: one-handed sword and shield, Comun and Rara, from interchangeable parts.

  D:\\Blender\\blender.exe --background --factory-startup --python armas_kit.py -- [px=600] [foto=<prefix>]
  python armas_kit_hojas.py          # labelled sheets in docs/galeria/armas/kit_nuevo/ (needs Pillow)

Frame (Blender): Z up the blade, X across the guard, Y through the thickness; shields face -Y. As WeaponModel: the sword's
guard is at z 0 and the hand closes under it (empty "mano_..."); the shield's hand grip is its "mano_..." behind the board.
Every part is a function that adds shells to a Mesh: swapping blade, guard, grip, pommel, rim, boss, straps changes the weapon.
"""
import math
import os
import re
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import delaunay_2d_cdt

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
import armadura_peto_placas as pp  # noqa: E402
import guerrero_oso as go  # noqa: E402
import placas_caballero as pc  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(DIR))
OUT = os.path.join(DIR, "salida", "Armas")
TILES = os.path.join(OUT, "_tiles")

FILO, ACERO, CANAL, LATON, HIERRO, HIERRO_B, CUERO, CUERO_O, MADERA, LIENZO, GEMA, OSCURO, DORADO, ORO, ROBLE, HOJA, BISEL, FONDO, HOJA_C, BISEL_C, FONDO_C, ALAMBRE = range(22)
TILE = 0.25         # m: side of the blade maps (grain along V; across the bevel exactly one tile, from the edge inwards)
SHARP, RIDGE = math.radians(27), math.radians(7)
PAINT = 0.76        # m: side of the painted map


# ------------------------------------------------------------------ mesh of shells

class Mesh:
    def __init__(self):
        self.v, self.f, self.fm, self.uv, self.shells, self.n = [], [], [], [], [], 0

    def faces(self, V, F, mats, uvs, name, out=None):
        """One shell; turned so that it faces out (a direction) or, without it, so that its volume is positive."""
        V = np.asarray(V, float)
        c = V.mean(0)
        s = 0.0
        for q in F:
            p = V[list(q)] - c
            nrm = sum(np.cross(p[k] - p[0], p[k + 1] - p[0]) for k in range(1, len(q) - 1))
            s += nrm @ np.asarray(out) if out is not None else nrm @ p.mean(0)
        b = self.n
        for q, m, t in zip(F, mats, uvs):
            if s < 0:
                q, t = q[::-1], t[::-1]
            self.f.append([b + i for i in q])
            self.fm.append(m)
            self.uv.append(t)
        self.v.append(V)
        self.n += len(V)
        self.shells.append((name, b, self.n))

    def grid(self, G, mat, name, closed=False, loop=False, cap=False, out=None, uv=None, base=True):
        """G rows x columns x 3. closed: columns wrap; loop: rows wrap. mat: int, or (rows, columns) array. UV in metres,
        or uv: per point (rows, columns, 2) or per face corner (rows, columns, 4, 2)."""
        G = np.asarray(G, float)
        n, m = G.shape[:2]
        C, R = m if closed else m - 1, n if loop else n - 1
        mat = np.broadcast_to(np.asarray(mat), (R, C))
        wide = np.linalg.norm(np.roll(G, -1, 1) - G, axis=2).mean(0)
        tall = np.linalg.norm(np.roll(G, -1, 0) - G, axis=2).mean(1)
        U, W = np.concatenate([[0], np.cumsum(wide)]), np.concatenate([[0], np.cumsum(tall)])
        F, fm, uvs = [], [], []
        for i in range(R):
            for j in range(C):
                a, b = (i + 1) % n, (j + 1) % m
                F.append([i * m + j, i * m + b, a * m + b, a * m + j])
                fm.append(int(mat[i, j]))
                uvs.append([(U[j], W[i]), (U[j + 1], W[i]), (U[j + 1], W[i + 1]), (U[j], W[i + 1])] if uv is None else list(map(tuple, uv[i, j])) if uv.ndim == 4
                           else [tuple(uv[i, j]), tuple(uv[i, b]), tuple(uv[a, b]), tuple(uv[a, j])])
        if cap:
            for i, q in ((0, list(range(m))[::-1]), (n - 1, list(range((n - 1) * m, n * m))))[0 if base else 1:]:
                P = G[i] - G[i].mean(0)
                ax = np.sort(np.argsort(P.std(0))[1:])
                F.append(q)
                fm.append(int(mat[min(i, R - 1), 0]))
                uvs.append([tuple(P[k % m][ax]) for k in q])
        self.faces(G.reshape(-1, 3), F, fm, uvs, name, out)

    def object(self, name, mats):
        me = bpy.data.meshes.new(name)
        me.from_pydata(np.vstack(self.v).tolist(), [], self.f)
        for m in mats:
            me.materials.append(m)
        me.polygons.foreach_set("material_index", self.fm)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array([c for t in self.uv for c in t], np.float32).ravel())
        bm = bmesh.new()
        bm.from_mesh(me)
        crisp = bm.verts.layers.int.new("crisp")        # a blade's shallow ridges stay crisp
        bm.verts.ensure_lookup_table()
        for nm, a, b in self.shells:
            for i in range(a, b if nm == "hoja" else a):
                bm.verts[i][crisp] = 1
        bmesh.ops.dissolve_degenerate(bm, dist=2e-6, edges=bm.edges)
        for e in bm.edges:
            if len(e.link_faces) == 2 and (e.calc_face_angle(0) > (RIDGE if e.verts[0][crisp] and e.verts[1][crisp] else SHARP) or e.link_faces[0].material_index != e.link_faces[1].material_index):
                e.smooth = False
        for f in bm.faces:
            f.smooth = True
        bm.verts.layers.int.remove(crisp)
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob

    def check(self, name):
        """Every shell must touch another one: prints the farthest gap (mm) and fails over 0.2 mm."""
        V = np.vstack(self.v)
        worst = (0.0, "")
        for nm, a, b in self.shells:
            mine, rest = [f for f in self.f if a <= f[0] < b], [f for f in self.f if not a <= f[0] < b]
            A, B = BVHTree.FromPolygons(V.tolist(), mine), BVHTree.FromPolygons(V.tolist(), rest)
            if not A.overlap(B):
                d = min(B.find_nearest(Vector(p))[3] for p in V[a:b])
                if d > 0.0002:
                    print("  SUELTA", name, nm, "%.2f mm" % (d * 1000), V[a:b].mean(0).round(3))
                worst = max(worst, (d * 1000, nm))
        tris = {}
        for nm, a, b in self.shells:
            tris[nm] = tris.get(nm, 0) + sum(len(f) - 2 for f in self.f if a <= f[0] < b)
        print("CONTACTO %s: %d piezas, hueco mayor %.2f mm %s" % (name, len(self.shells), *worst), tris)
        return worst[0] < 0.2


def lathe(M, c, axis, prof, segs, mat, name, sx=1.0, sy=1.0, turn=0.0, base=True):
    """prof: (radius, height along axis); sx, sy squash the ring. Capped."""
    c, axis = np.asarray(c, float), np.asarray(axis, float)
    a = np.cross((0, 1, 0), axis) if abs(axis[1]) < 0.9 else np.array((1.0, 0, 0))
    a /= np.linalg.norm(a)
    b = np.cross(axis, a)
    t = turn + np.arange(segs) / segs * 2 * math.pi
    ring = np.cos(t)[:, None] * a * sx + np.sin(t)[:, None] * b * sy
    M.grid([c + r * ring + h * axis for r, h in prof], np.asarray(mat)[:, None] if np.ndim(mat) else mat, name, closed=True, cap=True, base=base)


def tube(M, P, r, sides, mat, name, loop=False):
    P = np.asarray(P, float)
    T = np.roll(P, -1, 0) - np.roll(P, 1, 0) if loop else np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    ref = np.linalg.svd(P - P.mean(0))[2][2]        # the normal of the path's plane
    A = np.cross(T, ref)
    A /= np.linalg.norm(A, axis=1)[:, None]
    B = np.cross(T, A)
    t = np.arange(sides) / sides * 2 * math.pi + math.pi / sides
    M.grid(P[:, None] + r * (np.cos(t)[None, :, None] * A[:, None] + np.sin(t)[None, :, None] * B[:, None]), mat, name, closed=True, loop=loop, cap=not loop)


# ------------------------------------------------------------------ crest figures (herramientas/escudo/svg) in relief

def contours(fig, size, tol):
    """Closed rings (m, centred, x right, z up) of one of the project's hundred figures."""
    with open(os.path.join(ROOT, "herramientas", "escudo", "svg", fig + ".svg"), encoding="utf-8") as fh:
        s = fh.read()
    R = [np.array([(float(a), -float(b)) for a, b in re.findall(r"([\d.]+) ([\d.]+)", t)]) for t in re.search(r'<path.* d="([^"]+)"', s).group(1).split("Z")]
    R = [r for r in R if len(r) > 2]
    A = np.vstack(R)
    lo, hi = A.min(0), A.max(0)
    k = size / (hi - lo).max()

    def rdp(P):
        if len(P) < 3:
            return P
        d, q = P[-1] - P[0], P - P[0]
        e = np.abs(d[0] * q[:, 1] - d[1] * q[:, 0]) / max(np.hypot(*d), 1e-12)
        i = int(e.argmax())
        return np.vstack([rdp(P[:i + 1])[:-1], rdp(P[i:])]) if e[i] > tol else P[[0, -1]]
    out = []
    for r in R:
        r = (r - (lo + hi) / 2) * k
        h = int(np.hypot(*(r - r[0]).T).argmax())
        q = np.vstack([rdp(r[:h + 1])[:-1], rdp(np.vstack([r[h:], r[:1]]))[:-1]])
        if len(q) > 2:
            out.append(q)
    return out


def seg_dist(P, A, B):
    d = np.full(len(P), 9.0)
    for a, b in zip(A, B):
        ab = b - a
        t = np.clip(((P - a) @ ab) / max(ab @ ab, 1e-12), 0, 1)
        d = np.minimum(d, np.hypot(*(P - a - t[:, None] * ab).T))
    return d


def inside(P, A, B):
    c = np.zeros(len(P), int)
    for a, b in zip(A, B):
        dz = b[1] - a[1]
        if abs(dz) > 1e-12:
            c += ((a[1] > P[:, 1]) != (b[1] > P[:, 1])) & (P[:, 0] < (b[0] - a[0]) * (P[:, 1] - a[1]) / dz + a[0])
    return c % 2 == 1


def miter(P):
    """Inward unit-offset direction at each point of a closed ring, whichever way it turns."""
    a, b = P - np.roll(P, 1, 0), np.roll(P, -1, 0) - P
    n = [np.stack([-e[:, 1], e[:, 0]], 1) / np.maximum(np.hypot(*e.T), 1e-12)[:, None] for e in (a, b)]
    m = n[0] + n[1]
    m /= np.maximum((m * n[0]).sum(1), 0.5)[:, None]
    area = (P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1]).sum()
    return m * (1 if area > 0 else -1)


def relief(M, R, S, mat, name, h, bevel, dome=0.0, dome_w=0.01, step=None, sink=0.0006):
    """Extrudes the rings R on the surface S(x, z, h): bevelled edge, pillowed inside."""
    A, B = np.vstack(R), np.vstack([np.roll(r, -1, 0) for r in R])
    pts, edges = [], []
    for r in R:
        ins = r + miter(r) * bevel
        k = int(np.hypot(*(np.roll(r, -1, 0) - r).T).argmax())
        probe = (r[k] + r[(k + 1) % len(r)]) / 2 + (miter(r)[k] + miter(r)[(k + 1) % len(r)]) / 2 * bevel * 0.2
        if not inside(probe[None], A, B)[0]:
            ins = r - miter(r) * bevel      # a hole: the ink is outside its ring
        for q in (r, ins):
            b = len(pts)
            pts += [tuple(p) for p in q]
            edges += [(b + i, b + (i + 1) % len(q)) for i in range(len(q))]
    if step:
        lo, hi = A.min(0), A.max(0)
        g = np.array([(x, z) for x in np.arange(lo[0], hi[0], step) for z in np.arange(lo[1], hi[1], step)])
        g = g[inside(g, A, B)]
        pts += [tuple(p) for p in g[seg_dist(g, A, B) > 0.35 * step]]
    P, _, F, _, _, _ = delaunay_2d_cdt([Vector(p) for p in pts], edges, [], 0, 1e-7)
    P = np.array([tuple(p) for p in P])
    ctr = np.array([P[list(f)].mean(0) for f in F])
    F = [list(f) for f, k in zip(F, inside(ctr, A, B)) if k]
    d = seg_dist(P, A, B)
    q = np.clip(d / dome_w, 0, 1)
    H = h - bevel * (1 - np.clip(d / bevel, 0, 1)) + dome * q * (2 - q)
    V = [S(*p, e) for p, e in zip(P, H)]
    edge = {(a, b) for f in F for a, b in zip(f, f[1:] + f[:1])}
    low = {}
    for a, b in edge:
        if (b, a) not in edge:
            for k in (a, b):
                if k not in low:
                    low[k] = len(V)
                    V.append(S(*P[k], -sink))
            F.append([b, a, low[a], low[b]])
    X = np.vstack([P, [P[k] for k in low]])
    uvs = [[(X[i][0], X[i][1] + (0.003 if i >= len(P) else 0)) for i in f] for f in F]
    M.faces(V, F, [mat] * len(F), uvs, name, np.asarray(S(0, 0, 1.0)) - np.asarray(S(0, 0, 0)))


# ------------------------------------------------------------------ sword

def blade(M, rng, L=0.80, W=0.056, T=0.0072, tip=0.12, taper=0.22, fuller=(0.10, 0.56), fw=0.0075, depth=0.0017, panel=None, lug=0.0,
          rune=None, mats=(BISEL, HOJA, FONDO), ric=0.045, wear=1.0):
    """Hexagonal section with bevel, edge, a fuller that closes in a point, ricasso (optional sunk panel with a rune) and nicked edges."""
    w0, t0 = W / 2, T / 2
    a, b = fuller
    nick = {s: [(z, rng.uniform(0.0003, 0.0008) * wear) for z in rng.uniform(ric + 0.07, L - tip, 3)] for s in (1, -1)}
    z = [-0.004, 0.002, *np.linspace(ric, ric + 0.035, 7), *np.linspace(ric + 0.04, L - tip, 6), *(L - tip * (1 - np.linspace(0, 1, 9)) ** 0.8)]
    z += [a + (b - a) * k for k in (0, 0.004, 0.015, 0.04, 0.88, 0.95, 0.985, 1)]
    z += [q + o for s in nick.values() for q, _ in s for o in (-0.0035, 0.0006, 0.0035)]
    if panel:
        z += list(panel[0] + (panel[1] - panel[0]) * (0.5 - 0.5 * np.cos(np.linspace(0, math.pi, 9))))
    z = np.array(sorted(q for q in z if -0.005 < q <= L))
    z = z[np.concatenate([[True], np.diff(z) > 0.0005])]
    KX = (0.88, 0.45)       # columns inside the fuller
    rows, fm, uv = [], [], []
    for q in z:
        s = np.clip((q - (L - tip)) / tip, 0, 1)
        w = w0 * (1 - taper * np.clip(q / L, 0, 1)) * max(1 - s ** 1.75, 0.006)
        w *= 1 - 0.10 * np.clip((ric + 0.004 - q) / 0.01, 0, 1) * (panel is not None)
        w += lug * np.interp(q, (ric - 0.006, ric + 0.011, ric + 0.014, ric + 0.034), (0, 1, 0.92, 0))
        t = t0 * (1 - 0.42 * np.clip(q / L, 0, 1)) * (1 - 0.75 * s ** 2.5)
        k = np.clip((q - ric) / 0.030, 0, 1)
        k = k * k * (3 - 2 * k)
        e = np.interp(k, (0, 1), (0.0015, 0.00022))
        xb, yb = w * (0.93 - 0.29 * k), t * (0.97 - 0.10 * k)
        f = panel if panel and q < panel[1] + 0.003 else (a, b)
        p = np.clip((q - f[0]) / (f[1] - f[0]), 0, 1)
        if f is panel:
            hw, dp, pw = panel[2] * max(1 - abs(2 * p - 1) ** 1.9, 0) ** 0.8, 0.0011 * min(1, 4 * (1 - abs(2 * p - 1))), 8
        else:
            hw, pw = fw * (w / w0) ** 0.5 * min(1, ((1 - p) / 0.16) ** 0.5, (p / 0.03) ** 0.5), 2
            dp = depth * np.clip((1 - p) / 0.10, 0, 1) ** 0.5 * np.clip(p / 0.02, 0, 1) ** 0.5
        xl = min(max(hw, 0.0009), 0.8 * xb)

        def y(x, inn=True):
            return yb + (t - yb) * (1 - x / xb) - (dp * max(1 - (x / xl) ** pw, 0) ** (1 / pw) if inn and hw > 0 else 0)
        half = [(xb, yb), (xl, y(xl, False))] + [(xl * c, y(xl * c)) for c in ((0.80, 0.45) if f is panel else KX)]
        er, el = (w - sum(d * max(1 - abs(q - zz) / 0.0035, 0) for zz, d in nick[sd]) for sd in (1, -1))
        front = [(er, -e)] + [(x, -v) for x, v in half] + [(-x, -v) for x, v in half[::-1]] + [(-el, -e)]
        rows.append([(x, v, q) for x, v in front] + [(-x, -v, q) for x, v in [(el, -e)] + front[1:-1] + [(-er, -e)]])
        fl = (FONDO if f is panel else mats[2]) if f[0] - 1e-6 <= q < f[1] - 1e-6 else mats[1]
        rim_ = ACERO if f is panel and fl == FONDO else fl      # the sunk panel's bevel
        c = [mats[0], mats[1], rim_] + [fl] * (2 * len(KX) - 1) + [rim_, mats[1], mats[0], mats[0]]
        u = [(0, q), (TILE, q)] + [(TILE, q)] * (len(half) - 1)
        uv.append([(u + u[::-1]) * 2, [(x, q) for x, _, _ in rows[-1]]])
        fm.append(c + c)
    uv = np.array(uv, float)        # bevels: across the tile from the edge inwards; the rest laid flat, so the grain runs straight
    nxt = np.roll(uv, -1, 2)
    corners = np.stack([uv[:-1], nxt[:-1], nxt[1:], uv[1:]], 3)
    m = len(rows[0]) // 2
    corners = np.where(np.isin(np.arange(2 * m) % m, (0, m - 2, m - 1))[None, :, None, None], corners[:, 0], corners[:, 1])
    M.grid(rows, np.array(fm[:-1]), "hoja", closed=True, cap=True, uv=corners)
    if rune:
        zc, y0 = (panel[0] + panel[1]) / 2, t0 * 0.955 - 0.0011
        for sd in (1, -1):
            relief(M, contours(rune, 2 * panel[2] * 0.80, 0.0006), lambda x, v, h, sd=sd: (sd * x, -sd * (y0 + h), zc + v), DORADO, "grabado", 0.0010, 0.0002, sink=0.0006)


def guard(M, kind="recta", span=0.20, mat=LATON, edge=DORADO):
    """Crossguard lofted along X: chamfered section with a ridge. curva: swept to the blade, flared ends, pointed escutcheon with a gem."""
    s = span / 2
    sec = [(1, -.42), (.5, -.88), (0, -1), (-.5, -.88), (-1, -.42), (-1, .42), (-.5, .88), (0, 1), (.5, .88), (1, .42)]
    x = np.concatenate([np.linspace(0, 0.82, 12), np.linspace(0.86, 1, 5)]) * s
    u = x / s
    if kind == "curva":
        zc, hz = 0.030 * u ** 2.4, np.interp(u, (0, .12, .55, .82, .95, 1), (.0085, .0080, .0056, .0062, .0118, .0128))
        hy = np.interp(u, (0, .12, .55, .82, 1), (.0100, .0088, .0064, .0062, .0078))
    else:
        zc, hz = 0 * u, np.interp(u, (0, .9, 1), (.0070, .0066, .0076))
        hy = np.interp(u, (0, 1), (.0088, .0072))
    x, zc, hz, hy = [np.concatenate([a, b]) for a, b in ((x, [s + 0.0022]), (zc, zc[-1:] + 0.0012 * (kind == "curva")), (hz, hz[-1:] * 0.78), (hy, hy[-1:] * 0.72))]
    x = np.concatenate([-x[:0:-1], x])
    zc, hz, hy = [np.concatenate([q[:0:-1], q]) for q in (zc, hz, hy)]
    t = np.arctan(np.gradient(zc, x))
    G = [[(x[i] - math.sin(t[i]) * a * hz[i], b * hy[i], zc[i] + math.cos(t[i]) * a * hz[i]) for a, b in sec] for i in range(len(x))]
    M.grid(G, np.array([edge, mat, mat, edge, mat, edge, mat, mat, edge, mat])[None, :], "guarda", closed=True, cap=True)
    if kind != "curva":
        lathe(M, (0, 0, -0.0005), (0, 0, 1), [(.0165, -.0095), (.0185, -.0075), (.0185, .006), (.0160, .0090)], 8, [edge, mat, edge], "bloque", sy=0.68, turn=math.pi / 8)
        return
    P = np.array([(0, .037), (.0042, .027), (.0110, .0175), (.0190, .0135), (.0220, .0030), (.0195, -.0070), (.0100, -.0128)])
    P = np.vstack([P, P[:0:-1] * (-1, 1)])
    ins = P + miter(P) * 0.0022

    def face(z, low):
        return np.interp(z, (.011, .037), (.0142, .0054)) - low
    M.grid([[(p[0], sg * face(o[1], low), p[1]) for p, o in zip(q, P)] for q, sg, low in ((ins, -1, 0), (P, -1, .0018), (P, 1, .0018), (ins, 1, 0))], np.array([edge, mat, edge])[:, None], "escudete", closed=True, cap=True)
    for sd in (1, -1):
        lathe(M, (0, sd * .0138, .0015), (0, sd, 0), [(.0092, 0), (.0092, .0014), (.0084, .0024), (.0070, .0024), (.0068, .001)], 16, [edge, edge, edge, mat], "bisel")
        lathe(M, (0, sd * .0142, .0015), (0, sd, 0), [(.0071, 0), (.0071, .0012), (.0060, .0032), (.0038, .0046), (.0014, .0051)], 12, GEMA, "gema")


def grip(M, rng, kind="liso", top=-0.010, L=0.112, rx=0.0160, ry=0.0132, metal=LATON, loose=1.0):
    """Oval grip with a swell, between two ferrules: leather strip wound in a spiral, or leather with a twisted wire in the turns."""
    pitch = 0.0112 if kind == "alambre" else rng.uniform(0.0135, 0.015)
    pitch *= loose
    prof = ([(.02, .0002), (.33, .0014), (.64, .0002), (.69, .0008), (.83, .0015), (.97, .0008)] if kind == "alambre"
            else [(0, -.0004), (.06, .0012), (.30, .0012), (.65, .0006), (.95, -.0002)])
    seg = 14
    th = np.arange(seg + 1) / seg * 2 * math.pi
    rows, fm = [], []
    for k in range(-1, int(L / pitch) + 1):
        for j, (f, h) in enumerate(prof):
            z = np.clip((k + f + th / (2 * math.pi)) * pitch, 0, L)
            hh = np.full(seg + 1, h)
            sw = 1 + 0.10 * np.sin(math.pi * z / L) - 0.05 * z / L
            rows.append(np.stack([np.cos(th) * (rx * sw + hh), np.sin(th) * (ry * sw + hh), top - z], 1))
            fm.append(ALAMBRE if kind == "alambre" and j in (3, 4) else CUERO)
    M.grid(rows, np.array(fm[:-1])[:, None], "empunadura")
    fer = [(.0168, 0), (.0182, -.0012), (.0182, -.0035), (.0170, -.0042), (.0172, -.0085), (.0184, -.0092), (.0184, -.0112), (.0170, -.0124)]
    e = DORADO if metal == LATON else HIERRO_B
    for z0, sg, k in ((top + .0012, 1, 1.06), (top - L, -1, 1.02)):
        lathe(M, (0, 0, z0), (0, 0, 1), [(r * k, sg * h) for r, h in fer], 14, [e, metal, e, metal, e, metal, e], "virola", sy=ry / rx)


def pommel(M, kind="nuez", z=-0.122, mat=LATON, edge=DORADO):
    """rueda: wheel with chamfers, sunk ring and a faceted gem each side; nuez: plain lens-shaped nut."""
    R = 0.0235 if kind == "rueda" else 0.0215
    c = (0, 0, z - R + 0.0035)
    if kind == "rueda":
        half = [(.0112, .0118), (.0120, .0138), (.0140, .0138), (.0150, .0122), (.0165, .0112), (.0185, .0116), (.0215, .0098), (.0235, .0066)]
        prof = [(r, -h) for r, h in half] + [(r, h) for r, h in half[::-1]]
        m = [edge, edge, edge, OSCURO, mat, mat, edge]
        lathe(M, c, (0, 1, 0), prof, 24, m + [mat] + m[::-1], "pomo")
        for sd in (1, -1):
            lathe(M, (c[0], sd * .0108, c[2]), (0, sd, 0), [(.0116, 0), (.0116, .0022), (.0086, .0052), (.0050, .0064)], 8, GEMA, "gema", turn=math.pi / 8)
    else:
        lathe(M, c, (0, 1, 0), [(.006, -.0118), (.0130, -.0100), (.0185, -.0066), (.0215, -.0026), (.0215, .0026), (.0185, .0066), (.0130, .0100), (.006, .0118)], 24,
              [mat, mat, mat, edge, mat, mat, mat], "pomo")
    lathe(M, (0, 0, c[2] - R), (0, 0, -1), [(.0070, -.003), (.0070, .0012), (.0052, .0030), (.0026, .0040)], 12, edge, "remache_pomo")


# ------------------------------------------------------------------ shield

def curved(cx, cz):
    """S(x, z, h): the board's front surface bent both ways (front -Y), h along its outward normal."""
    def S(x, z, h=0.0):
        n = np.array((2 * cx * x, -1.0, 2 * cz * z))
        return np.array((x, cx * x * x + cz * z * z, z)) + n / np.linalg.norm(n) * h
    return S


def heater(W=0.50, zt=0.315, zb=-0.365, peak=0.016):
    top = [(p, zt + peak * (1 - (2 * p / W) ** 2)) for p in np.linspace(W / 2, -W / 2, 15)]
    side = [(-W / 2 * (1 - k ** 2.15), zt + (zb - zt) * k) for k in np.linspace(0, 1, 18)[1:]]
    return np.array(top + side + [(-a, b) for a, b in side[-2::-1]])


def disc_outline(R, n=56):
    t = np.arange(n) / n * 2 * math.pi
    return np.stack([np.cos(t), np.sin(t)], 1) * R


def field(M, S, O, mat=LIENZO):
    """Painted canvas front: rings towards the middle, its UV laid flat on the painted map."""
    c = O.mean(0)
    Q = np.array([c + (O - c) * k for k in (1, .87, .70, .53, .36, .18, .015)])
    M.grid([[S(*p) for p in r] for r in Q], mat, "campo", closed=True, out=(0, -1, 0), uv=Q / PAINT + 0.5)


def planks(M, S, O, n, h, out, hole=0.0, groove=0.0032, mat=MADERA):
    """Board face of n vertical planks with V grooves between them, cut by the outline O (and a round hole)."""
    lo, hi = O[:, 0].min(), O[:, 0].max()
    xs = np.linspace(lo, hi, n + 1)
    E = list(zip(O, np.roll(O, -1, 0)))

    def span(x):
        x = min(max(x, lo + 1e-5), hi - 1e-5)
        z = [a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]) for a, b in E if (a[0] <= x) != (b[0] <= x)]
        return min(z), max(z)
    sg = 1 if out[1] < 0 else -1
    for k in range(n):
        a, b = xs[k], xs[k + 1]
        mid = np.linspace(a, b, 7 if hole else 5)[1:-1]
        cols, dip = [a, a + 0.0030, *mid, b - 0.0030, b], [groove] + [0] * (len(mid) + 2) + [groove]
        for half in ((1, -1) if hole else (0,)):
            G, uv = [], []
            for u in np.linspace(0, 1, 6 if hole else 9):
                r, t = [], []
                for x, d in zip(cols, dip):
                    z0, z1 = span(x)
                    if half:
                        e = math.sqrt(max(hole ** 2 - x * x, 0))
                        z0, z1 = (e, z1) if half > 0 else (z0, -e)
                    z = z0 + (z1 - z0) * u
                    r.append(S(x, z, h - sg * d))
                    t.append((x + 0.137 * k, z + 0.31 * k))     # every plank another stretch of the grain
                G.append(r)
                uv.append(t)
            M.grid(G, mat, "tabla", out=out, uv=np.array(uv))


def rim(M, S, O, th, width, mat=ACERO, bead=LATON, edge=FILO):
    """Metal channel round the board: front flange (width per outline point, a bead on its inner edge), rolled lip, back flange."""
    rows = []
    for p, d, w in zip(O, miter(O), width):
        sec = [(w, -.0008), (w - .0002, .0016), (w - .0014, .0028), (w - .0030, .0028), (w - .0042, .0014), (w * .45, .0017), (.0022, .0016), (-.0018, .0008), (-.0030, -.0022),
               (-.0030, -th + .0022), (-.0018, -th - .0008), (.0022, -th - .0016), (.0145, -th - .0016), (.0150, -th + .0020)]
        rows.append([S(*(p + d * a), b) for a, b in sec])
    M.grid(rows, np.array([bead] * 4 + [mat] * 2 + [edge, mat, mat, mat, edge, mat, edge, mat])[None, :], "borde", closed=True, loop=True)


def rivet(M, S, x, z, h, r=0.0052, up=0.0034, mat=FILO, sign=1, m=7):
    p = np.asarray(S(x, z, h))
    n = (np.asarray(S(x, z, h + 0.01)) - p) * 100 * sign
    lathe(M, p, n, [(r, -0.0010), (r * .80, up * .66), (r * .30, up)], m, mat, "remache", base=False)


def along(O, off, step):
    """Points every `step` m (evenly) along the outline moved inwards by off."""
    Q = O + miter(O) * (off[:, None] if np.ndim(off) else off)
    L = np.concatenate([[0], np.cumsum(np.hypot(*(np.roll(Q, -1, 0) - Q).T))])
    C = np.vstack([Q, Q[:1]])
    n = round(L[-1] / step)
    return [(np.interp(k, L, C[:, 0]), np.interp(k, L, C[:, 1])) for k in np.arange(n) * L[-1] / n]


def boss(M, S, r=0.070, flange=0.098, up=0.052, mat=HIERRO, edge=HIERRO_B):
    prof = [(flange, -.004), (flange, .0018), (flange - .003, .0030), (r + .006, .0034), (r, .006), (r * .985, .014), (r * .93, up * .55), (r * .74, up * .80), (r * .45, up * .95), (r * .12, up), (r * .004, up)]
    back = [(r * .004, up - .003), (r * .10, up - .003), (r * .72, up * .74), (r * .90, up * .5), (r * .955, .012), (r * .955, -.004)]
    t = np.arange(28) / 28 * 2 * math.pi
    ring = np.stack([np.cos(t), 0 * t, np.sin(t)], 1)
    # the flange follows the board, the dome stands straight
    G = [[S(k * q[0], k * q[2], h) if k > r + .004 else q * k + np.array((0, float(S(k, 0, 0)[1]) - h, 0)) for q in ring] for k, h in prof + back]
    M.grid(G, np.array([edge, edge] + [mat] * 8 + [OSCURO] * 6)[:, None], "umbo", closed=True)
    for k in range(8):
        a = (k + .5) / 8 * 2 * math.pi
        rivet(M, S, math.cos(a) * (flange - .011), math.sin(a) * (flange - .011), .0030, .0060, .0042, edge)


def band(M, path, across, wid, thick, mat, name):
    """Strap: rounded-rectangle section swept along path; across: unit width direction; wid, thick per point (a thick one goes round)."""
    P = np.asarray(path, float)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    X = np.broadcast_to(np.asarray(across, float), P.shape)
    N = np.cross(T, X)
    sec = [(1, -.45), (.8, -1), (0, -1), (-.8, -1), (-1, -.45), (-1, .45), (-.8, 1), (0, 1), (.8, 1), (1, .45)]
    rnd = np.clip(np.asarray(thick) / np.asarray(wid), 0, 1)
    G = []
    for i in range(len(P)):
        r = []
        for a, b in sec:
            t = math.atan2(b * .75, a)
            q = np.array((a, b)) * (1 - rnd[i]) + np.array((math.cos(t), math.sin(t))) * rnd[i]
            r.append(P[i] + X[i] * q[0] * wid[i] / 2 + N[i] * q[1] * thick[i] / 2)
        G.append(r)
    M.grid(G, mat, name, closed=True, cap=True)
    return P, T, N


def strap_arc(S, th, x, zc, half, lift, foot, n=25, base=0.0015):
    """Path of a strap over the back of the board, how raised it is (0..1) and its width direction."""
    s = np.linspace(-1, 1, n)
    z = zc + s * (half + foot)
    k = np.clip((half - np.abs(s) * (half + foot)) / half, 0, 1)
    d = np.asarray(S(x + .01, zc)) - S(x - .01, zc)     # lying on the bent board
    return [S(x, a, -th - base - lift * math.sin(math.pi / 2 * min(b * 1.25, 1)) ** 1.1) for a, b in zip(z, k)], k, d / np.linalg.norm(d)


def strap_rivets(M, S, th, x, zc, half, foot):
    for s in (-1, 1):
        for dx in (-0.009, 0.009):
            rivet(M, S, x + dx, zc + s * (half + foot * 0.55), -th - 0.0030, 0.0046, 0.0026, LATON, -1)


def hand_strap(M, S, th, xg, zc):
    """Rolled leather hand grip bound with cord. Returns the hand point."""
    p, k, X = strap_arc(S, th, xg, zc, 0.066, 0.066, 0.028)
    g = np.clip(k * 3 - 0.5, 0, 1)
    P, T, N = band(M, p, X, 0.034 - 0.010 * g, 0.0042 + 0.0188 * g, CUERO, "asa")
    hand = P[len(P) // 2]
    for q in np.linspace(-0.030, 0.030, 5):      # cord wrapped round the roll
        i = int(np.argmin(np.abs(P[:, 2] - zc - q)))
        t = np.arange(10) / 10 * 2 * math.pi
        M.grid([P[i] + T[i] * o + np.cos(t)[:, None] * X * r + np.sin(t)[:, None] * N[i] * r for o, r in ((-.0028, .0108), (-.0016, .0138), (.0016, .0138), (.0028, .0108))],
               CUERO_O, "cordon", closed=True)
    strap_rivets(M, S, th, xg, zc, 0.066, 0.028)
    return hand


def arm_strap(M, S, th, xa, zc):
    """Forearm strap with buckle and a quilted pad (stuffed rolls) beside it."""
    p, k, X = strap_arc(S, th, xa, zc, 0.092, 0.104, 0.030, 31)
    P, T, N = band(M, p, X, np.full(31, 0.036), np.full(31, 0.0038), CUERO, "correa")
    sg = 1 if N[15][1] > 0 else -1
    q = np.arange(11, 25)       # second layer: the free end through the buckle
    band(M, P[q] + sg * N[q] * 0.0036, X, np.interp(q, (11, 12, 13, 24), (0.010, 0.024, 0.032, 0.032)), np.full(len(q), 0.0036), CUERO_O, "correa_punta")
    i = 22
    c, t, n = P[i] + sg * N[i] * 0.0050, T[i], sg * N[i]
    a = np.arange(16) / 16 * 2 * math.pi + math.pi / 16
    sq = lambda v, e: np.sign(v) * np.abs(v) ** e  # noqa: E731
    tube(M, [c + X * 0.0245 * sq(math.cos(b), .45) + t * 0.0165 * sq(math.sin(b), .45) + n * 0.0008 for b in a], 0.0026, 5, LATON, "hebilla", loop=True)
    tube(M, [c + t * 0.0165 + n * .001, c + t * 0.010 + n * 0.0048, c + n * 0.0040, c - t * 0.0165 + n * 0.0040], 0.0017, 6, LATON, "hebijon")
    i = 19
    c, n = P[i] + sg * N[i] * 0.0018, sg * N[i]
    tube(M, [c + X * 0.0195 * sq(math.cos(b), .35) + n * 0.0046 * sq(math.sin(b), .6) for b in a], 0.0018, 4, CUERO_O, "pasador", loop=True)
    strap_rivets(M, S, th, xa, zc, 0.092, 0.030)
    G, uv = [], []
    for b in np.linspace(-1, 1, 37):        # six stuffed rolls across the arm
        r = []
        for a in np.linspace(-1, 1, 7):
            e = np.clip(min(1 - abs(a), (1 - abs(b)) * 1.6) * 4, 0, 1) ** 0.5
            roll = abs(math.sin(math.pi * 3 * (b + 1)))
            r.append(S(xa - 0.048 + a * 0.044 * (1 - 0.10 * abs(b) ** 6), zc + b * 0.085, -th + 0.002 - e * (0.0035 + 0.0125 * roll ** 0.55)))
        G.append(r)
    M.grid(G, CUERO_O, "almohadilla", out=(0, 1, 0))


def straps(M, S, th, xg=-0.160, xa=0.020, zc=0.02):
    """Enarmes: hand grip far enough to the side that the elbow stays behind the board. Returns the hand point."""
    arm_strap(M, S, th, xa, zc)
    return hand_strap(M, S, th, xg, zc)


def bar_grip(M, S, th, half=0.118):
    """Common: wooden bar nailed behind the hole of the boss."""
    z = np.linspace(-half, half, 21)
    w = np.interp(np.abs(z), (0, .045, .075, half), (.026, .027, .036, .040))
    k = np.interp(np.abs(z), (0, .045, .07, half), (.026, .024, .015, .011))
    P, _, _ = band(M, [(0, float(S(0, a, 0)[1]) + th + b / 2 - .0002, a) for a, b in zip(z, k)], (1, 0, 0), w, k, MADERA, "mango")
    for s in (-1, 1):
        for d in (.080, .104):
            p = (0, float(S(0, d, 0)[1]) + th + np.interp(d, (.07, half), (.015, .011)) - .0004, s * d)
            lathe(M, p, (0, 1, 0), [(.0055, -.001), (.0055, .0006), (.0042, .0022), (.0010, .0030)], 8, HIERRO_B, "clavo")
    return P[10]


# ------------------------------------------------------------------ the two weapons

def sword(look, seed=1):
    M, rng = Mesh(), np.random.default_rng(seed)
    if look == "rara":
        blade(M, rng, panel=(0.0395, 0.0925, 0.0165), rune="RuneStar", ric=0.092, lug=0.0100, fuller=(0.122, 0.60), W=0.062, fw=0.0088, depth=0.0024, T=0.0078)
        guard(M, "curva", 0.205)
        grip(M, rng, "alambre")
        pommel(M, "rueda")
    else:
        blade(M, rng, L=0.76, W=0.052, T=0.0066, taper=0.30, tip=0.10, fuller=(-0.02, 0.50), fw=0.0088, depth=0.0021, ric=0.012, mats=(BISEL_C, HOJA_C, FONDO_C), wear=1.5)
        guard(M, "recta", 0.185, HIERRO, HIERRO_B)
        grip(M, rng, "liso", metal=HIERRO)
        pommel(M, "nuez", mat=HIERRO, edge=HIERRO_B)
    return M, (0, 0, -0.066)


def shield(look, seed=1):
    M, th = Mesh(), 0.011
    if look == "rara":
        O, S = heater(), curved(0.75, 0.22)
        inner = O + miter(O) * 0.004
        field(M, S, inner)
        planks(M, S, inner, 5, -th, (0, 1, 0), mat=ROBLE)
        rim(M, S, O, th, np.full(len(O), 0.022))
        for x, z in along(O, 0.0095, 0.058):
            if z > O[:, 1].min() + .11 and (z < O[0, 1] - .088 or abs(x) < .165):       # the corner plates have their own
                rivet(M, S, x, z, 0.0014)
        relief(M, [r + (0, 0.035) for r in contours("Lion", 0.33, 0.0010)], S, ORO, "figura", 0.0040, 0.0016, dome=0.0034, dome_w=0.013, step=0.028)
        Q = O + miter(O) * 0.0035
        zt, zb, xw = O[0, 1], Q[:, 1].min(), Q[:, 0].max()
        low = Q[Q[:, 1] < zb + 0.085]       # chape of the point, then the two corner plates
        e, t = low[low[:, 0] > 0][0], np.linspace(0, 1, 13)[:, None]

        def bez(a, b, c):
            return (1 - t) ** 2 * np.array(a) + 2 * t * (1 - t) * np.array(b) + t * t * np.array(c)
        cusp = bez(e, (.012, zb + .088), (0, zb + .172))
        plates = [np.vstack([low[low[:, 0] < 0], low[np.abs(low[:, 0]) < 1e-6], low[low[:, 0] > 1e-6], cusp[1:-1], cusp[::-1][:-1] * (-1, 1)])]
        for sd in (1, -1):
            lip = [p for p in Q if p[0] > xw - .082 and p[1] > zt - .084]      # along the top and down the side
            lip = sorted(lip, key=lambda p: math.atan2(p[1] - zt + .2, p[0] - xw + .2))
            m = np.array((xw - .056, zt - .056))
            plates.append(np.vstack([lip, bez(lip[-1], (xw - .040, zt - .022), m)[1:], bez(m, (xw - .024, zt - .042), lip[0])[1:-1]]) * (sd, 1))
        for c in plates:
            relief(M, [c], S, ORO, "chapa", 0.0046, 0.0013, dome=0.0016, dome_w=0.008, step=0.02)
        for x, z in [(0, zb + .060)] + [(sd * (xw - d), zt - k) for sd in (1, -1) for d, k in ((.020, .020),)]:
            rivet(M, S, x, z, 0.0060, 0.0058, 0.0038)
        hand = straps(M, S, th)
    else:
        O, S = disc_outline(0.275), curved(0.42, 0.42)
        inner = O * 0.986
        planks(M, S, inner, 6, 0.0, (0, -1, 0), hole=0.064)
        planks(M, S, inner, 6, -th, (0, 1, 0), hole=0.064)
        t = np.arange(28) / 28 * 2 * math.pi
        M.grid([[S(math.cos(a) * r, math.sin(a) * r, h) for a in t] for r, h in ((.064, 0), (.064, -th))], MADERA, "hueco", closed=True)
        rim(M, S, O, th, np.full(len(O), 0.021), HIERRO, HIERRO, HIERRO_B)
        for x, z in along(O, 0.0095, 0.086):
            rivet(M, S, x, z, 0.0014, mat=HIERRO_B)
        boss(M, S)
        M.grid([[S(math.cos(a) * r, math.sin(a) * r, h) for a in t] for r, h in ((.060, -th - .0016), (.074, -th - .0016), (.0755, -th - .0006), (.0755, -th + .002), (.060, -th + .002))], HIERRO, "aro", closed=True, loop=True)
        hand = bar_grip(M, S, th)
    return M, hand


# ------------------------------------------------------------------ materials (2K, the project's scans)

def scan_maps(name, src, tint, rough):
    """Wood scans of descargas/edificios (Poly Haven, 2K) in the base / ms / nor form pbr_mat reads."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms")}
    out["nor"] = os.path.join(DIR, "descargas", "edificios", src, src + "_nor_gl_2k.jpg")
    if not os.path.exists(out["ms"]):
        d, r = (pp._pixels(os.path.join(DIR, "descargas", "edificios", src, "%s_%s_2k.jpg" % (src, k)), False)[0] for k in ("diff", "rough"))
        n = d.shape[:2]
        pp._save(np.dstack([np.clip(d[..., :3] * tint, 0, 1), np.ones(n)]), n[::-1], out["base"], True)
        pp._save(np.dstack([np.zeros(n)] * 3 + [1 - (rough[0] + (rough[1] - rough[0]) * r[..., 0])]), n[::-1], out["ms"], False)
    return out


def paint_maps(name, col, line, seed=3, disc=False, lozenges=True):
    """2K painted canvas of the heater (or of any outline mapped to a disc): field, a line along the border, wear to gesso and linen
    at the edges, scratches, grime."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    n, rng = 2048, np.random.default_rng(seed)
    c = (np.arange(n) + .5) / n * PAINT - PAINT / 2
    X, Z = np.meshgrid(c[::4], c[::4])      # row 0 is the bottom in Blender's pixels
    X4, Z4 = np.meshgrid(c, c)
    O = heater()
    P = np.stack([X.ravel(), Z.ravel()], 1)
    N = np.roll(O, -1, 0)
    d = (seg_dist(P, O, N) * np.where(inside(P, O, N), 1, -1)).reshape(n // 4, n // 4)
    i = (np.arange(n) / 4).clip(0, n // 4 - 1.001)
    i0, f = i.astype(int), i % 1
    d = d[i0] * (1 - f)[:, None] + d[i0 + 1] * f[:, None]
    d = d[:, i0] * (1 - f)[None, :] + d[:, i0 + 1] * f[None, :]
    if disc:
        d = (1 - np.hypot(X4, Z4) / (0.48 * PAINT)) * 0.27
    k = np.hypot(*np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n)))

    def noise(sc, pw):
        z = np.fft.ifft2(np.fft.fft2(rng.normal(size=(n, n))) * np.exp(-(k * sc) ** 2) / np.maximum(k, 1 / n) ** pw).real
        return (z - z.mean()) / z.std()
    cloud, grit = noise(4, 1.3), noise(3, .6)
    lin = pp._pixels("rough_linen_albedo_2k.jpg", False)[0][..., :3].mean(2)
    idx = (np.arange(n) * 3) % n
    weave = lin[np.ix_(idx, idx)]
    weave = (weave - weave.mean()) / weave.std()
    S = np.zeros((n, n), np.float32)
    for _ in range(90):     # cuts and scratches
        x, y, L, a = rng.uniform(0, n), rng.uniform(0, n), rng.uniform(60, 420), rng.normal(0.9, 0.5)
        t = np.arange(0, L, .5)
        for o in range(-1, 2):
            S[(y + t * math.sin(a) + o * .7).astype(int) % n, (x + t * math.cos(a)).astype(int) % n] += np.sin(math.pi * t / L) * rng.uniform(.3, 1) * (.6 if o else 1)
    S = np.clip(S, 0, 1)
    wear = np.clip((1.15 * cloud + .45 * grit + .18 * weave - 2.35 + 1.5 * np.exp(-np.maximum(d - .02, 0) / .022)) * 1.6, 0, 1)
    thin = np.clip(.5 + .28 * cloud + .22 * weave, 0, 1)
    ln = np.clip(1.5 - np.abs(d - .0365) / .0020, 0, 1) * np.clip(1.3 - .5 * np.maximum(cloud + .5 * grit, 0), 0, 1)
    rgb = np.array(col)[None, None] * (.72 + .5 * thin)[..., None]
    rgb = rgb + (np.array(line) * (.75 + .4 * thin[..., None]) - rgb) * ln[..., None]
    a_, b_ = ((X4 + Z4) / .058 % 1 - .5), ((X4 - Z4) / .058 % 1 - .5)       # tone on tone lozenges with a dot
    loz = np.maximum(np.clip(1.4 - np.abs(np.minimum(np.abs(a_), np.abs(b_))) * .058 / .0011, 0, 1), np.clip(1.4 - (np.hypot(np.abs(a_) - .5, np.abs(b_) - .5) * .058 - .0035) / .0012, 0, 1)) * (d > .046)
    rgb = rgb * (1 - .34 * lozenges * loz * np.clip(1.1 - .25 * np.maximum(cloud, 0), 0, 1))[..., None]
    gesso = np.array((.62, .55, .43)) * (.8 + .25 * thin[..., None])
    rgb = rgb + (gesso - rgb) * np.maximum(wear, .75 * S)[..., None]
    grime = np.clip(.55 * np.exp(-np.maximum(d - .02, 0) / .012) + .10 * np.maximum(-cloud, 0), 0, .6)
    rgb = np.clip(rgb * (1 - grime[..., None]), 0, 1)
    pp._save(np.dstack([rgb, np.ones((n, n))]), (n, n), out["base"], True)
    pp._save(np.dstack([np.zeros((n, n))] * 3 + [np.clip(.42 - .10 * thin - .22 * wear - .15 * S + .04 * cloud, .05, .6)]), (n, n), out["ms"], False)
    H = 1.3 * weave * (.45 + .8 * wear) - 3.0 * S - 1.6 * wear
    v = np.dstack([-(np.roll(H, -1, 1) - np.roll(H, 1, 1)) / 2 * .30, -(np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2 * .30, np.ones((n, n))])
    pp._save(np.dstack([v / np.linalg.norm(v, axis=2, keepdims=True) * .5 + .5, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def blade_maps(name, col, rough, seed, bevel=False, marks=60, cloud=1.0):
    """2K steel of a blade: polish streaks along V, faint forging clouds, a few scratches. bevel (1, or how much of it): bright and glossy at U 0 (the edge), fading inwards."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    n, rng = 2048, np.random.default_rng(seed)
    fu, fv = np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n))

    def noise(across, along):
        z = np.fft.ifft2(np.fft.fft2(rng.normal(size=(n, n))) * np.exp(-(fu * across) ** 2 - (fv * along) ** 2)).real
        return (z - z.mean()) / z.std()
    fine, wide, forge = noise(3, 260), noise(26, 1400) * cloud, noise(150, 190) * cloud
    S = np.zeros((n, n), np.float32)
    for _ in range(marks):
        x, y, L, a = rng.uniform(0, n), rng.uniform(0, n), rng.uniform(60, 420), rng.choice([rng.normal(1.57, .10), rng.normal(.8, .3)])
        t = np.arange(0, L, .5)
        S[(y + t * math.sin(a)).astype(int) % n, (x + t * math.cos(a)).astype(int) % n] += np.sin(math.pi * t / L) * rng.uniform(.3, 1)
    S = np.clip(S + .5 * np.roll(S, 1, 1), 0, 1)
    u = (np.arange(n) + .5)[None, :] / n
    fade = 1 - .32 * float(bevel) * u ** .7 if bevel else np.ones((1, n))
    tone = (1 + .05 * fine + .025 * wide + .035 * forge) * fade + .45 * S
    pp._save(np.dstack([np.clip(np.array(col)[None, None] * tone[..., None], 0, 1), np.ones((n, n))]), (n, n), out["base"], True)
    ro = rough[0] + (rough[1] - rough[0]) * np.clip(.5 + .14 * fine + .07 * wide + .10 * forge, 0, 1)
    ro = ro * (.55 + .45 * u ** .7 if bevel else 1) - .10 * S
    pp._save(np.dstack([np.ones((n, n))] * 3 + [np.clip(1 - ro, .05, .95)]), (n, n), out["ms"], False)
    H = (.025 * fine + .015 * wide + .16 * forge) * (.4 if bevel else 1) - .5 * S
    v = np.dstack([-(np.roll(H, -1, 1) - np.roll(H, 1, 1)) / 2, -(np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2, np.ones((n, n))])
    pp._save(np.dstack([v / np.linalg.norm(v, axis=2, keepdims=True) * .5 + .5, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def wire_maps(name, col):
    """Two twisted strands: diagonal rounded ridges with dark gaps, 8 to the tile."""
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if not all(os.path.exists(x) for x in out.values()):
        n = 2048
        u, v = np.meshgrid(np.arange(n) / n, np.arange(n) / n)
        t = ((u + v) * 8 % 1) * 2 - 1
        h = np.sqrt(np.maximum(1 - t * t, 0))
        pp._save(np.dstack([np.array(col)[None, None] * (.18 + .82 * h[..., None] ** .7), np.ones((n, n))]), (n, n), out["base"], True)
        pp._save(np.dstack([np.ones((n, n))] * 3 + [.35 + .35 * h]), (n, n), out["ms"], False)
        w = np.dstack([t * .62, t * .62, np.ones((n, n))])
        pp._save(np.dstack([w / np.linalg.norm(w, axis=2, keepdims=True) * .5 + .5, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def materials():
    """In the order of FILO, ACERO, ..."""
    def steel(n, col, rough, nor=0.6, rep=3.0):
        return pp.pbr_mat("armas_" + n, dict(pp.SOFT["acero"], col=col, rough=rough, nor=nor, rep=rep, emit=0.0, maps=pc.steel_maps("armas_" + n, col, rough)))

    def leather(n, col):
        return pp.pbr_mat("armas_" + n, dict(go.adornos.LEATHER, col=col, grain=3.0, nor=0.7, rep=5.0, rough=(0.48, 0.85), emit=0.0))
    gem = bpy.data.materials.new("armas_gema")
    b = next(n for n in gem.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value, b.inputs["Roughness"].default_value = (0.008, 0.045, 0.30, 1), 0.22
    b.inputs["Specular IOR Level"].default_value = 0.5      # no coat: frontal light whitened the whole gem
    b.inputs["Emission Color"].default_value, b.inputs["Emission Strength"].default_value = (0.02, 0.16, 0.9, 1), 0.06
    def bl(n, col, rough, seed, bevel=False, marks=60):
        return pp.pbr_mat("armas_" + n, dict(pp.SOFT["acero"], col=col, nor=1.0, rep=1 / TILE, emit=0.0, maps=blade_maps("armas_" + n, col, rough, seed, bevel, marks)))

    def wood(n, src, tint, rough):
        return pp.pbr_mat("armas_" + n, dict(maps=scan_maps("armas_" + n, src, np.array(tint), rough), rep=2.2, nor=0.9, metal=0.0, emit=0.0, col=(.4, .3, .2)))
    return [steel("filo", (0.80, 0.81, 0.84), (0.08, 0.22), 0.25), steel("acero", (0.47, 0.49, 0.53), (0.24, 0.46), 2.0, 5.0), steel("canal", (0.33, 0.35, 0.40), (0.32, 0.50)),
            steel("laton", (0.57, 0.45, 0.26), (0.28, 0.50)), steel("hierro", (0.33, 0.325, 0.32), (0.40, 0.66), 2.0, 4.0), steel("hierro_borde", (0.43, 0.425, 0.42), (0.36, 0.56), 0.8),
            leather("cuero", (0.30, 0.165, 0.09)), leather("cuero_oscuro", (0.22, 0.125, 0.08)),
            wood("madera", "rough_wood", (0.80, 0.68, 0.54), (0.55, 0.95)),
            pp.pbr_mat("armas_lienzo", dict(maps=paint_maps("armas_lienzo", (0.085, 0.15, 0.36), (0.72, 0.53, 0.22)), rep=1.0, nor=0.8, metal=0.0, emit=0.0, col=(.1, .15, .4))),
            gem, steel("oscuro", (0.17, 0.18, 0.22), (0.40, 0.62)), steel("dorado", (0.74, 0.61, 0.37), (0.20, 0.40), 0.5),
            steel("oro", (0.70, 0.555, 0.31), (0.24, 0.46), 1.6, 4.0), wood("roble", "oak_veneer_01", (0.56, 0.48, 0.385), (0.45, 0.80)),
            bl("hoja", (0.34, 0.355, 0.40), (0.26, 0.46), 1), bl("bisel", (0.86, 0.87, 0.90), (0.12, 0.32), 2, True), bl("fondo", (0.21, 0.225, 0.27), (0.30, 0.48), 3),
            bl("hoja_comun", (0.285, 0.28, 0.275), (0.40, 0.62), 4, False, 150), bl("bisel_comun", (0.66, 0.65, 0.64), (0.24, 0.46), 5, True, 150),
            bl("fondo_comun", (0.19, 0.186, 0.18), (0.45, 0.66), 6, False, 80),
            pp.pbr_mat("armas_alambre", dict(pp.SOFT["acero"], col=(.74, .61, .37), nor=1.0, rep=1 / .0152, emit=0.0, maps=wire_maps("armas_alambre", (.78, .64, .38))))]


# ------------------------------------------------------------------ renders

def stage():
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        pr.compute_device_type = "OPTIX"
        pr.get_devices()
        for dv in pr.devices:
            dv.use = dv.type != "CPU"
        sc.cycles.device = "GPU"
    except (KeyError, TypeError):
        print("CPU")
    sc.cycles.samples, sc.cycles.use_denoising = 96, True
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    sc.view_settings.exposure = 0.0
    w = bpy.data.worlds.new("estudio")
    sc.world = w
    nt = w.node_tree
    bg = next(n for n in nt.nodes if n.type == "BACKGROUND")
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(os.path.join(DIR, "descargas", "polyhaven", "studio_small_09_1k.hdr"))
    tc, mp = nt.nodes.new("ShaderNodeTexCoord"), nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Rotation"].default_value[2] = math.radians(110)
    nt.links.new(tc.outputs["Generated"], mp.inputs["Vector"])
    nt.links.new(mp.outputs[0], env.inputs["Vector"])
    add = nt.nodes.new("ShaderNodeVectorMath")      # the studio's black corners lifted: metal never mirrors pure black
    add.inputs[1].default_value = (0.07, 0.072, 0.08)
    nt.links.new(env.outputs["Color"], add.inputs[0])
    nt.links.new(add.outputs[0], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = 1.1
    flat = nt.nodes.new("ShaderNodeBackground")
    flat.inputs["Color"].default_value = (0.045, 0.048, 0.056, 1)
    lp, mx = nt.nodes.new("ShaderNodeLightPath"), nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(lp.outputs["Is Camera Ray"], mx.inputs["Fac"])
    nt.links.new(bg.outputs[0], mx.inputs[1])
    nt.links.new(flat.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], next(n for n in nt.nodes if n.type == "OUTPUT_WORLD").inputs["Surface"])
    cam = bpy.data.objects.new("camara", bpy.data.cameras.new("camara"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.lens, cam.data.clip_start = 110, 0.01
    for nm, ang, el, e, size in (("principal", -40, 45, 14, .7), ("borde", 130, 30, 30, .5)):
        lt = bpy.data.lights.new(nm, "AREA")
        lt.energy, lt.size = e, size
        o = bpy.data.objects.new(nm, lt)
        sc.collection.objects.link(o)
        o["polar"] = (ang, el)


def shot(name, show, target, az, el, height, size, which, px, obs):
    """az: degrees round Z from the front (-Y); height: metres seen vertically; lights turn with the camera."""
    if which and not any(name.startswith(w) for w in which):
        return
    sc = bpy.context.scene
    for o in obs.values():
        o.hide_render = o.name != show
    cam, k = sc.camera, px / 600
    sc.render.resolution_x, sc.render.resolution_y = int(size[0] * k), int(size[1] * k)
    dist = height * cam.data.lens / 36 * max(size[0] / size[1], 1)      # the larger side takes the 36 mm of the sensor

    def at(a, e, r):
        a, e = math.radians(a), math.radians(e)
        return Vector(target) + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * r
    cam.location = at(az, el, dist)
    cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
    for n in ("principal", "borde"):
        o = bpy.data.objects[n]
        o.location = at(az + o["polar"][0], o["polar"][1], 1.5)
        o.rotation_euler = (Vector(target) - o.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(TILES, name + ".png")
    bpy.ops.render.render(write_still=True)


def build():
    mats = materials()
    obs, ok = {}, True
    for kind, fn in (("espada", sword), ("escudo", shield)):
        for look in ("comun", "rara"):
            M, hand = fn(look)
            n = "%s_%s" % (kind, look)
            ok &= M.check(n)
            ob = obs[n] = M.object(n, mats)
            e = bpy.data.objects.new("mano_" + n, None)
            e.location, e.parent = hand, ob
            bpy.context.scene.collection.objects.link(e)
            ob.data.calc_loop_triangles()
            size = np.ptp(np.array(ob.bound_box), axis=0)
            print("FINAL %s: %d triangulos, %.3f x %.3f x %.3f m, mano (%.3f %.3f %.3f)" % (n, len(ob.data.loop_triangles), *size, *hand))
    print("CONTACTO TOTAL:", "bien" if ok else "FALLA")
    return obs


def main(args):
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 600)
    os.makedirs(TILES, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obs = build()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "armas_kit.blend"))
    stage()

    def z(*a):
        shot(*a, which, px, obs)
    for look in ("comun", "rara"):
        e, s = "espada_" + look, "escudo_" + look
        z("e_" + look, e, (0, 0, .315), 22, 8, 1.04, (260, 600))
        z("e_%s_puno" % look, e, (0, 0, -.035), 25, 10, .30, (600, 600))
        z("e_%s_hoja" % look, e, (0, 0, .17), 14, 4, .27, (420, 600))
        z("e_%s_punta" % look, e, (0, 0, .70 if look == "rara" else .66), -24, 4, .25, (420, 600))
        z("s_" + look, s, (0, .02, -.02), -24, 8, .80, (600, 600))
        z("s_%s_frente" % look, s, (0, .02, -.02), 0, 0, .80, (560, 600))
        z("s_%s_dorso" % look, s, (0, .02, -.02), 155, 10, .80, (560, 600))
        z("s_%s_perfil" % look, s, (0, .03, -.02), -88, 4, .80, (440, 600))
    z("s_rara_borde", "escudo_rara", (.16, .03, .22), 25, 12, .28, (600, 600))
    z("s_rara_figura", "escudo_rara", (0, 0, .04), -35, 14, .30, (600, 600))
    z("s_rara_correas", "escudo_rara", (.02, .07, .02), 150, 18, .34, (600, 600))
    z("s_rara_punta", "escudo_rara", (0, .03, -.28), -18, 6, .24, (600, 600))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
