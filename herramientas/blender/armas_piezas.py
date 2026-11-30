"""Weapon part library: blades, guards, grips and pommels (Sword, Katana, Rapier, Dagger) and shield parts, to be combined by seed.

  D:\\Blender\\blender.exe --background --factory-startup --python armas_piezas.py -- [fbx] [nofoto] [foto=<prefix>] [px=1600] [solo=<piece prefix>]
  python armas_piezas_hojas.py          # labels the sheets of docs/galeria/armas/kit_piezas/ (needs Pillow)

Frame as armas_kit.py (Z up the blade, X across, shields face -Y). Everything is modelled STRAIGHT and FLAT; sword() and shield()
are the reference of what Unity must do with every vertex: stretch the middle between two fixed heights, scale the width, then bend.
fbx: writes salida/Armas/unity/{hojas,guardas,punos,pomos,escudos}.fbx, piezas.json and texturas/; there x, y, z are Unity's
(Blender's x, z, y), so the blade runs along +y and a shield faces -z. LOD: none yet, the FBX only carry the full mesh.
"""
import json
import math
import os
import shutil
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
import armas_kit as ak  # noqa: E402
from armas_kit import Mesh, band, lathe, relief, tube, pp, pc  # noqa: E402

UNITY = os.path.join(ak.OUT, "unity")
METAL, FILO, ADORNO, CUERO, CUERO2, MADERA, PINT, PINT2, GEMA = ak.HOJA, ak.BISEL, ak.LATON, ak.CUERO, ak.CUERO_O, ak.MADERA, ak.LIENZO, ak.FONDO, ak.GEMA
SLOTS = ["metal", "filo", "adorno", "cuero", "cuero2", "madera", "pintura", "pintura2", "gema", "alambre"]
SLOT_OF = dict(zip(range(22), "metal metal metal adorno adorno adorno cuero cuero2 madera pintura gema adorno adorno adorno madera metal filo pintura2 metal filo metal alambre".split()))
BAJO = 0.0095       # m: the grip starts this far under the guard's origin
TH = 0.011          # m: thickness of a shield's board
FLAT = ak.curved(0, 0)


def pchip(*pts):
    """Monotone cubic through (z, value): no overshoot between control points."""
    x, y = np.array(pts, float).T
    h = np.diff(x)
    d = np.diff(y) / h
    m = np.concatenate([d[:1], [0 if a * b <= 0 else 2 * a * b / (a + b) for a, b in zip(d, d[1:])], d[-1:]])

    def f(q):
        q = np.clip(q, x[0], x[-1])
        i = np.clip(np.searchsorted(x, q, "right") - 1, 0, len(h) - 1)
        t = (q - x[i]) / h[i]
        return y[i] * (1 + 2 * t) * (1 - t) ** 2 + h[i] * m[i] * t * (1 - t) ** 2 + y[i + 1] * t * t * (3 - 2 * t) + h[i] * m[i + 1] * t * t * (t - 1)
    return f


# ------------------------------------------------------------------ blades

def rows_z(L, tip, extra=(), n=7, ric=0.03, nt=8):
    z = np.unique(np.clip([-.005, .002, *np.linspace(ric, ric + .03, 4), *np.linspace(ric + .05, L - tip, n), *(L - tip * (1 - np.linspace(0, 1, nt)) ** .8), *extra], -.005, L))
    return z[np.concatenate([[True], np.diff(z) > .0006])]


def blade_uv(rows, fm, z, edge_cols):
    """Flat metal laid straight (x, z); bevels: one tile across, from the edge inwards."""
    uv = np.array([[(x, q) for x, _, q in r] for r in rows], float)
    nxt = np.roll(uv, -1, 1)
    out = np.stack([uv[:-1], nxt[:-1], nxt[1:], uv[1:]], 2)
    for i, (q0, q1) in enumerate(zip(z[:-1], z[1:])):
        for j, u0, u1 in edge_cols:
            if fm[i][j] == FILO:
                out[i, j] = [(u0, q0), (u1, q0), (u1, q1), (u0, q1)]
    return out


def hoja(M, z, xr, xl=None, t=None, bev=.30, diamond=False, fullers=(), spine=False, ric=.03, nicks=(), teeth=None):
    """One blade: right and left outlines (functions of z), half thickness t(z); fullers (centre as a fraction of the half width,
    half width, from, to, depth). spine: the left side is a thick back. nicks: heights of worn bites in the edges."""
    fl_z = [a + (b - a) * k for _, _, a, b, _ in fullers for k in (0, .006, .03, .88, .96, 1)]
    z = np.array(sorted({*z, *[q for q in fl_z if q > .001], *[q + o for q in nicks for o in (-.0035, .0005, .0035)]}))
    z = z[np.concatenate([[True], np.diff(z) > .0005])]
    xl = xl or (lambda q: -xr(q))
    rows, fm = [], []
    for q in z:
        r, l = float(xr(q)), float(xl(q))
        c, w = (r + l) / 2, max((r - l) / 2, .0004)
        r, l = c + w, c - w
        k = np.clip((q - ric) / .03, 0, 1)
        k = k * k * (3 - 2 * k)
        th = float(t(q)) * min(1, (w / .004) ** .5)
        xb = w * (1 - .05 * (1 - k) - bev * k)
        yb = th * (.97 + ((1 - xb / w if diamond else .88) - .97) * k)
        e = th * .55 * (1 - k) + min(.00025, th * .5) * k
        r -= sum(.0011 * max(1 - abs(q - n) / .0035, 0) for n in nicks[::2])
        l += sum(.0011 * max(1 - abs(q - n) / .0035, 0) for n in nicks[1::2]) * (not spine)
        l -= teeth(q) if teeth else 0
        xs, dip = [], []
        for fc, fw, a, b, d in fullers:
            p = (q - a) / (b - a)
            s = float(np.clip(min((1 - p) / .10, p / .03), 0, 1)) ** .5
            hw = max(min(fw * s, .62 * xb), .0008 * min(1, xb / .004))
            for u in (1, .75, .4, -.4, -.75, -1):
                xs.append(fc * xb + u * hw)
                dip.append(d * s * math.sqrt(1 - u * u))
        if not fullers:
            xs, dip = [0], [0]
        xlb = -w * .90 if spine else -xb
        ylb = th * .90 if spine else yb
        el = th * (.32 if teeth else .62) if spine else e
        o = np.argsort(-np.array(xs))
        y = [th + (yb - th) * x / xb if x > 0 else th + (ylb - th) * x / xlb for x in xs]
        front = [(r, e), (c + xb, yb)] + [(c + xs[i], y[i] - dip[i]) for i in o] + [(c + xlb, ylb), (l, el)]
        rows.append([(x, -v, q) for x, v in front] + [(x, v, q) for x, v in front[::-1]])
        n = len(front)
        right = FILO if k > .4 else METAL
        left = METAL if spine else right
        half = [right] + [METAL] * (n - 3) + [left]
        fm.append(half + [left] + half[::-1] + [right])
    T = ak.TILE
    M.grid(rows, np.array(fm[:-1]), "hoja", closed=True, cap=True, uv=blade_uv(rows, fm, z, ((0, 0, T), (n - 2, T, 0), (n, 0, T), (2 * n - 2, T, 0))))


def runes(M, figs, zs_, size, y):
    for g, zc in zip(figs, zs_):
        for s in (1, -1):
            relief(M, ak.contours(g, size, .0024), lambda x, v, h, s=s: (s * x, -s * (y(zc + v) + h), zc + v), GEMA, "runa", .0007, .0003, sink=.0016)


T7 = pchip((0, .0038), (.5, .0030), (1.3, .0021))


def b_ancha(M):
    L = .80
    hoja(M, rows_z(L, .11), pchip((0, .031), (.6, .0275), (.70, .0245), (.76, .0175), (.79, .0088), (L, .0005)), t=T7, bev=.28, fullers=[(0, .0112, -.02, .56, .0029)], nicks=(.31, .47, .62))


def b_afilada(M):
    L = .78
    hoja(M, rows_z(L, .16), pchip((0, .041), (.18, .034), (.5, .0205), (.70, .0095), (.76, .0038), (L, .0005)), t=T7, bev=.27, fullers=[(0, .0100, -.02, .36, .0029)], nicks=(.29, .52))


def b_corta(M):
    L = .56
    hoja(M, rows_z(L, .16), pchip((0, .030), (.10, .0265), (.24, .0250), (.39, .0325), (.45, .0290), (L, .0005)), t=lambda q: .0046 - .0022 * q / L, bev=.30, diamond=True, nicks=(.20, .33))


def b_larga(M):
    L = 1.22
    hoja(M, rows_z(L, .14, n=8, ric=.11), pchip((0, .0235), (.085, .0235), (.12, .0275), (.7, .0225), (1.08, .0175), (1.17, .0105), (L, .0005)), t=lambda q: .0042 - .0020 * q / L, bev=.29,
         fullers=[(0, .0085, .10, .68, .0030)], ric=.11, nicks=(.5, .81))


def b_estoque(M):
    L = .95
    hoja(M, rows_z(L, .20), pchip((0, .0195), (.3, .0150), (.75, .0082), (.90, .0034), (L, .0004)), t=lambda q: .0058 - .0030 * q / L, bev=.30, diamond=True)


def b_leaf(M):
    L = .74
    hoja(M, rows_z(L, .20, (.05, .10, .16, .22, .28, .34, .40), n=5), pchip((0, .0215), (.11, .0175), (.26, .0215), (.45, .0390), (.50, .0392), (.60, .0285), (.69, .0110), (L, .0005)),
         t=lambda q: .0046 - .0022 * q / L, bev=.34, fullers=[(0, .0055, .04, .52, .0026)])


def b_sable(M):
    L = .84
    hoja(M, rows_z(L, .26, (.58, .61, .64, .67), n=6, nt=10), pchip((0, .0175), (.50, .0165), (.60, .0170), (.69, .0225), (.75, .0205), (.80, .0115), (L, -.0055)),
         pchip((0, -.0165), (.52, -.0150), (.605, -.0172), (.64, -.0155), (.74, -.0095), (L, -.0065)), t=T7, bev=.34, fullers=[(-.38, .0056, -.02, .56, .0025)], spine=True)


def b_falchion(M):
    L = .72
    hoja(M, rows_z(L, .20, (.10, .16, .28, .34, .40, .455), n=5, nt=11), pchip((0, .0225), (.15, .0225), (.35, .0320), (.53, .0465), (.60, .0455), (.67, .0330), (L, .0060)),
         pchip((0, -.0225), (.40, -.0240), (.47, -.0290), (.50, -.0270), (.56, -.0120), (.64, .0000), (L, .0050)), t=lambda q: .0040 - .0018 * q / L, bev=.30, fullers=[(-.55, .0058, .02, .42, .0025)], spine=True)


def b_flamigera(M):
    L, a, b, per, amp = 1.15, .17, 1.10, .155, .0090

    def side(sg):
        def f(q):
            k = np.clip((q - a) / .08, 0, 1) * np.clip((b - q) / .10, 0, 1)
            tip = np.clip((L - q) / .14, 0, 1) ** .75
            lug = np.interp(q, (.092, .112, .120, .150), (0, .026, .024, 0)) - .006 * np.interp(q, (0, .07, .10), (1, 1, 0))
            return sg * (max((.0300 - .0085 * q / L) * tip, .0005) + lug) + amp * k * math.sin(2 * math.pi * (q - a) / per)
        return f
    hoja(M, rows_z(L, .10, [*np.linspace(.092, .150, 8), *np.arange(a, b, per / 8)], n=3, ric=.10), side(1), side(-1), t=lambda q: .0046 - .0020 * q / L, bev=.46, ric=.12)


def b_dientes(M):
    """One edge, a hook over the ricasso and saw teeth on the back."""
    L, a, b, n = .86, .20, .56, 7
    p = (b - a) / n
    saw = [(a + i * p + o, v) for i in range(n) for o, v in ((0, 0), (p * .80, .0150), (p * .97, 0))]
    zt, xt = np.array([(0, 0), (.095, 0), (.128, .029), (.142, .018), (.160, 0)] + saw + [(L, 0)]).T
    hoja(M, rows_z(L, .20, (*zt[1:-1], .60), n=2, ric=.10, nt=9), pchip((0, .021), (.09, .021), (.16, .0245), (.40, .0250), (.60, .0330), (.70, .0335), (.80, .0250), (L, .0130)), pchip((0, -.021), (.12, -.0205), (.56, -.0195), (.66, -.0205), (.78, -.0140), (L, .0120)),
         t=lambda q: .0046 - .0020 * q / L, bev=.34, fullers=[(.0, .0050, .02, .52, .0025)], spine=True, ric=.12, teeth=lambda q: np.interp(q, zt, xt))


def b_runas(M):
    L = .92
    w = pchip((0, .0245), (.085, .0245), (.105, .030), (.135, .0560), (.150, .0440), (.185, .0300), (.45, .0275), (.60, .0340), (.70, .0400), (.755, .0330), (.84, .0165), (L, .0005))

    def t(q):
        return .0048 - .0020 * q / L
    hoja(M, rows_z(L, .24, (.085, .10, .118, .135, .142, .15, .165, .185, .52, .62), n=2, ric=.12), w, t=t, bev=.30, fullers=[(0, .0125, .155, .66, .0020)], ric=.14)
    runes(M, ("RuneFire", "RuneTree", "RuneGale"), (.245, .385, .525), .042, lambda q: t(q) - .0020)
    for s in (1, -1):       # glowing lines between the runes
        for lo, hi in ((.170, .218), (.272, .358), (.412, .498), (.552, .640)):
            M.grid([[(x * w0, -s * (t(q) - .0020 + y), q) for x, y in ((-1, -.0012), (-.8, .0008), (.8, .0008), (1, -.0012))] for q, w0 in ((lo, .0002), (lo + .012, .0036), (hi - .012, .0036), (hi, .0002))], GEMA, "linea", out=(0, -s, 0))


def b_vaciada(M):
    """Two rails with a glowing core between them: the slot is real, it reads against the sky."""
    L, a, b = .96, .17, .62
    out = pchip((0, .0245), (.09, .0245), (.115, .0300), (.16, .0520), (.18, .0440), (.22, .0350), (.50, .0310), (.63, .0420), (.66, .0385), (.70, .0300), (.82, .0170), (L, .0006))
    inn = pchip((0, 0), (a, 0), (a + .035, .0125), (a + .10, .0150), (b - .06, .0125), (b, 0), (L, 0))
    z = rows_z(L, .20, (.09, .115, .14, .16, .17, .18, .20, .22, a + .018, a + .035, a + .06, a + .10, .35, .45, b - .10, b - .06, b - .03, b - .012, b, .63, .645, .66, .68), n=3, ric=.10)
    for s in (1, -1):
        rows, fm = [], []
        for q in z:
            w, x0 = float(out(q)), float(inn(q))
            th = (.0050 - .0022 * q / L) * min(1, (w / .004) ** .5)
            k = np.clip((q - .11) / .03, 0, 1)
            m = w - x0
            f = [(w, th * .5 * (1 - k) + min(.00025, th * .5) * k), (x0 + m * (.95 - .33 * k), th * (.97 - .10 * k)), (x0 + min(m * .3, .006), th), (x0 - .0003 * (x0 < 1e-4), th * (1 - .55 * min(1, x0 / .004)))]
            rows.append([(s * x, -v, q) for x, v in f] + [(s * x, v, q) for x, v in f[::-1]])
            e = FILO if k > .4 else METAL
            fm.append([e, METAL, METAL, METAL, METAL, METAL, e, e])
        M.grid(rows, np.array(fm[:-1]), "hoja", closed=True, cap=True, uv=blade_uv(rows, fm, z, ((0, 0, ak.TILE), (6, ak.TILE, 0))))
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0016, a - .004), (.0028, a + .02), (.0052, a + .11), (.0064, a + .20), (.0050, b - .12), (.0026, b - .02), (.0014, b + .004)], 6, GEMA, "nucleo", sy=.62)
    for s in (1, -1):
        lathe(M, (0, s * .0038, .155), (0, s, 0), [(.0100, -.001), (.0100, .0026), (.0080, .0038), (.0070, .0030)], 10, ADORNO, "bisel")
        lathe(M, (0, s * .0060, .155), (0, s, 0), [(.0076, -.001), (.0060, .0022), (.0026, .0036)], 8, GEMA, "gema")


def b_ropera(M):
    L = 1.02
    hoja(M, rows_z(L, .18, n=6, ric=.07), pchip((0, .0105), (.06, .0105), (.09, .0125), (.8, .0075), (.95, .0040), (L, .0004)), t=lambda q: .0040 - .0018 * q / L, bev=.30, fullers=[(0, .0040, .02, .34, .0018)], ric=.07)


def b_colichemarde(M):
    L = 1.04
    hoja(M, rows_z(L, .18, (.28, .31, .33, .35, .37, .40), n=6, ric=.05), pchip((0, .0135), (.05, .0135), (.10, .0185), (.26, .0180), (.31, .0160), (.37, .0085), (.9, .0050), (L, .0004)),
         t=lambda q: .0052 - .0026 * q / L, bev=.34, diamond=True, fullers=[(.42, .0022, .07, .30, .0012), (-.42, .0022, .07, .30, .0012)], ric=.05)


def b_daga_recta(M):
    L = .28
    hoja(M, rows_z(L, .10, n=4, ric=.008), pchip((0, .0185), (.13, .0165), (.19, .0130), (.25, .0062), (L, .0004)), t=lambda q: .0034 - .0015 * q / L, bev=.34, fullers=[(0, .0052, -.02, .15, .0016)], ric=.008, nicks=(.09,))


def b_rondel(M):
    L = .31
    hoja(M, rows_z(L, .07, (.04, .08, .12), n=4, ric=.02), pchip((0, .0115), (.02, .0125), (.15, .0095), (.27, .0048), (L, .0004)), t=lambda q: .0064 - .0034 * q / L, bev=.30, diamond=True, ric=.02)


def b_daga_leaf(M):
    L = .26
    hoja(M, rows_z(L, .09, (.03, .05, .07, .09, .11, .13), n=3, ric=.004), pchip((0, .0155), (.035, .0105), (.075, .0145), (.135, .0245), (.16, .0232), (.21, .0130), (L, .0004)), t=lambda q: .0036 - .0016 * q / L,
         bev=.36, fullers=[(0, .0030, .02, .17, .0014)], ric=.004)


def katana(M, L, tip, w, fullers):
    xr = pchip((0, w), (L - tip, w * .84), (L - tip * .75, w * .80), (L - tip * .35, w * .30), (L - tip * .1, -w * .38), (L, -w * .80))
    hoja(M, rows_z(L, tip, (L - tip - .004,), n=9, ric=.022, nt=11), xr, pchip((0, -w), (L - tip, -w * .84), (L, -w * .84)), t=lambda q: .0036 - .0010 * q / L, bev=.44, fullers=fullers, spine=True, ric=.022)
    s = [(1.10, -.8), (1.10, .8), (.9, 1.15), (-.9, 1.15), (-1.10, .8), (-1.10, -.8), (-.9, -1.15), (.9, -1.15)]
    M.grid([[(x * w * k, y * .0044 * k, h) for x, y in s] for h, k in ((-.003, 1), (.024, .99), (.026, .95))], ADORNO, "habaki", closed=True, cap=True)


def b_katana(M):
    katana(M, .95, .045, .0170, [])


def b_katana_hi(M):
    katana(M, .95, .095, .0195, [(-.46, .0046, .05, .80, .0021)])


# ------------------------------------------------------------------ guards: origin under the blade, the grip joins at z -BAJO

def barra(M, s, zc, hz, hy, n=12, cap=.8):
    """Crossguard lofted along X from functions of u in [-1, 1]."""
    sec = [(1, -.42), (.5, -.88), (0, -1), (-.5, -.88), (-1, -.42), (-1, .42), (-.5, .88), (0, 1), (.5, .88), (1, .42)]
    u = np.sin(np.linspace(-1, 1, 2 * n + 1) * math.pi / 2)
    x, zc, hz, hy = u * s, np.array([zc(q) for q in u]), np.array([hz(abs(q)) for q in u]), np.array([hy(abs(q)) for q in u])
    t = np.arctan(np.gradient(zc, x))
    G = [np.array([(x[i] - math.sin(t[i]) * a * hz[i], b * hy[i], zc[i] + math.cos(t[i]) * a * hz[i]) for a, b in sec]) for i in range(len(x))]
    end = [g.mean(0) + (g - g.mean(0)) * cap + sg * .0025 * np.array((math.cos(a), 0, math.sin(a))) for g, sg, a in ((G[0], -1, t[0]), (G[-1], 1, t[-1]))]
    M.grid([end[0]] + G + [end[1]], ADORNO, "guarda", closed=True, cap=True)


def bloque(M, r=.0185, up=.009):
    lathe(M, (0, 0, 0), (0, 0, 1), [(r * .89, -.0100), (r, -.0080), (r, up - .003), (r * .86, up)], 8, ADORNO, "bloque", sy=.68, turn=math.pi / 8)


def engaste(M, y, r, z=0.0):
    for s in (1, -1):
        lathe(M, (0, s * y, z), (0, s, 0), [(r * 1.3, -.002), (r * 1.3, .0014), (r * 1.2, .0024), (r, .0024), (r * .97, .001)], 14, ADORNO, "bisel")
        lathe(M, (0, s * (y + .0004), z), (0, s, 0), [(r * 1.01, -.001), (r * 1.01, .0012), (r * .66, .0036), (r * .18, .0042)], 8, GEMA, "gema", turn=math.pi / 8)


def vara(M, P, w, t, name="guarda"):
    """Band along a path of the XZ plane: w wide in the plane, t thick through Y."""
    P = np.asarray(P, float)
    T = np.gradient(P, axis=0)
    X = np.stack([T[:, 2], 0 * T[:, 0], -T[:, 0]], 1)
    band(M, P, X / np.linalg.norm(X, axis=1)[:, None], np.broadcast_to(w, len(P)), np.broadcast_to(t, len(P)), ADORNO, name)


def arc(c, r0, r1, a0, a1, n=14):
    """Spiral in the XZ plane round c."""
    a, r = np.linspace(a0, a1, n), np.linspace(r0, r1, n)
    return np.stack([c[0] + r * np.cos(a), 0 * a, c[1] + r * np.sin(a)], 1)


SIDES = (lambda P: np.asarray(P, float), lambda P: np.asarray(P, float) * (-1, 1, 1))


def g_recta(M):
    barra(M, .100, lambda u: 0, lambda u: np.interp(u, (0, .88, .93, 1), (.0068, .0062, .0092, .0092)), lambda u: np.interp(u, (0, .88, .93, 1), (.0088, .0072, .0092, .0092)))
    bloque(M)


def g_arco(M):
    barra(M, .100, lambda u: .034 * abs(u) ** 2.1, lambda u: np.interp(u, (0, .7, 1), (.0078, .0058, .0078)), lambda u: np.interp(u, (0, 1), (.0090, .0062)))
    bloque(M)


def g_bote(M):
    barra(M, .064, lambda u: -.004 * u * u + .001, lambda u: np.interp(u, (0, .6, .9, 1), (.0118, .0112, .0088, .0060)), lambda u: np.interp(u, (0, .6, .9, 1), (.0180, .0168, .0122, .0075)))


def g_pajarita(M):
    barra(M, .100, lambda u: 0, lambda u: np.interp(u, (0, .30, .55, .85, .97, 1), (.0072, .0062, .0090, .0200, .0225, .0215)), lambda u: np.interp(u, (0, .4, 1), (.0092, .0078, .0050)))
    bloque(M)
    for s in (1, -1):
        for sd in (1, -1):
            lathe(M, (s * .082, sd * .0052, 0), (0, sd, 0), [(.0062, -.002), (.0062, .0008), (.0044, .0024), (.0012, .0030)], 8, ADORNO, "boton")


def g_volutas(M):
    barra(M, .082, lambda u: .006 * abs(u) ** 3, lambda u: np.interp(u, (0, 1), (.0076, .0060)), lambda u: np.interp(u, (0, 1), (.0090, .0072)), cap=.9)
    bloque(M)
    for m in SIDES:
        P = m(arc((.0815, -.0150), .0210, .0045, math.pi * .56, -math.pi * 1.75, 22))
        vara(M, P, np.linspace(.0125, .0070, 22), np.linspace(.0140, .0100, 22), "voluta")
        lathe(M, m((.0815, -.0075, -.0150)), (0, 1, 0), [(.0046, 0), (.0056, .0012), (.0056, .0138), (.0046, .015)], 8, ADORNO, "centro")


def g_escudete(M):
    ak.guard(M, "curva", .205, ADORNO, ADORNO)


def g_s(M):
    barra(M, .112, lambda u: math.copysign(.030 * (max(abs(u) - .36, 0) / .64) ** 1.5, u), lambda u: np.interp(u, (0, .35, .75, .9, 1), (.0085, .0068, .0056, .0090, .0110)), lambda u: np.interp(u, (0, .6, 1), (.0098, .0070, .0074)), 14)
    bloque(M, .0205, .011)
    for s in (1, -1):
        relief(M, [np.array([(0, .030), (.011, .012), (.0135, -.002), (.008, -.0085), (-.008, -.0085), (-.0135, -.002), (-.011, .012)])],
               lambda x, v, h, s=s: (s * x, -s * (.0125 - .0040 * np.clip(v / .03, 0, 1) + h), v), ADORNO, "escudete", .0026, .0012, sink=.006)
        lathe(M, (s * .112, 0, s * .0300), (s * .55, 0, s * .835), [(.0070, -.004), (.0088, .002), (.0066, .0085), (.0020, .0120)], 10, ADORNO, "remate")


def g_alas(M):
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0168, -.0100), (.0230, -.006), (.0240, .010), (.0175, .022), (.0150, .024)], 10, ADORNO, "bloque", sy=.62, turn=math.pi / 10)
    engaste(M, .0130, .0078, .0035)
    s = np.linspace(0, 1, 9)
    for k, (ang, ln, wd) in enumerate(((-14, .062, .018), (6, .084, .020), (26, .106, .022), (44, .128, .023), (60, .146, .023))):
        bend = math.radians(ang) - s * .45
        st = np.stack([np.cos(bend), 0 * s, np.sin(bend)], 1) * ln / 8
        P = np.array((.013, (k % 2 - .5) * .0035, .0005 + .0022 * k)) + np.cumsum(st, 0) - st[0]
        for m in SIDES:
            vara(M, m(P), wd * np.interp(s, (0, .25, .65, .88, 1), (.45, .75, 1, .72, .06)), np.interp(s, (0, .5, 1), (.0120, .0080, .0020)), "pluma")


def g_cuernos(M):
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0168, -.0100), (.0235, -.005), (.0255, .006), (.0195, .016), (.0150, .018)], 8, ADORNO, "bloque", sy=.66, turn=math.pi / 8)
    engaste(M, .0145, .0082, .002)
    s = np.linspace(0, 1, 18)
    P = np.stack([.014 + .098 * np.sin(s * math.pi * .56), 0 * s, -.001 - .016 * np.sin(np.clip(s * 2, 0, 1) * math.pi) + .098 * s ** 2.3], 1)
    r = (.0235 * (1 - s) ** .75 + .0012) * (1 + .09 * (np.arange(18) % 2) * (s < .75) * (s > .12))     # rings of the horn
    q = s[::2]
    Q = np.stack([.012 + .046 * q, 0 * q, -.004 - .034 * q ** 1.6], 1)
    for m in SIDES:
        vara(M, m(P), r, r * .92, "cuerno")
        vara(M, m(Q), .013 * (1 - q) ** .8 + .0010, .012 * (1 - q) ** .8 + .0010, "garra")


BOW_END = -.1655        # m: where a knuckle bow meets the pommel of a nominal rapier grip (0.145)


def bow(M, x0):
    """Knuckle bow from the quillon to the pommel; its straight part is what stretches with the grip."""
    s = np.linspace(0, 1, 18)
    x = x0 + (.054 - x0) * np.sin(np.clip(s * 2.2, 0, 1) * math.pi / 2) - .046 * np.clip((s - .62) / .38, 0, 1) ** 2
    vara(M, np.stack([x, 0 * s, -.001 + (BOW_END + .001) * s], 1), .0085, .0092, "guardamano")


def quillons(M, s):
    barra(M, s, lambda u: math.copysign(.014 * abs(u) ** 2.2, u), lambda u: np.interp(u, (0, 1), (.0058, .0046)), lambda u: np.interp(u, (0, 1), (.0070, .0048)), 9)
    bloque(M, .0180, .007)
    for q in (1, -1):
        lathe(M, (q * s, 0, q * .0140), (q, 0, .3), [(.0040, -.004), (.0086, .0015), (.0086, .0050), (.0040, .0100), (.0012, .0110)], 10, ADORNO, "remate")


def g_cazoleta(M):
    quillons(M, .100)
    pr = [(.0150, .0430), (.0280, .0405), (.0430, .0320), (.0545, .0170), (.0600, -.0040), (.0640, -.0105), (.0660, -.0100), (.0660, -.0070), (.0622, -.0030), (.0562, .0180), (.0440, .0342), (.0285, .0432), (.0150, .0460)]
    t = np.arange(28) / 28 * 2 * math.pi
    M.grid([[(r * math.cos(a), r * math.sin(a), h) for a in t] for r, h in pr], ADORNO, "taza", closed=True, loop=True)
    lathe(M, (0, 0, .040), (0, 0, 1), [(.0205, 0), (.0205, .0062), (.0165, .0085), (.0125, .0085)], 16, ADORNO, "rosa")
    for m in SIDES:      # arms from the block to the cup
        tube(M, m([(.012, 0, .002), (.030, 0, .010), (.045, 0, .021), (.052, 0, .0225)]), .0042, 6, ADORNO, "brazo")
    bow(M, .050)


def g_lazos(M):
    quillons(M, .105)
    t = np.linspace(0, 2 * math.pi, 21)[:-1]
    for sd in (1, -1):      # side rings, one over the other, tilted
        tube(M, np.stack([.046 * np.cos(t), sd * (.010 + .026 * (1 + np.sin(t))), .006 + .010 * np.sin(t)], 1), .0040, 6, ADORNO, "anillo", loop=True)
        tube(M, np.stack([.031 * np.cos(t), sd * (.007 + .016 * (1 + np.sin(t))), .030 + .012 * np.sin(t)], 1), .0034, 6, ADORNO, "anillo", loop=True)
        tube(M, [(0, sd * .006, .019), (0, sd * .010, .0195), (0, sd * .0110, .002)], .0040, 6, ADORNO, "patilla")
    for m in SIDES:
        tube(M, m(arc((.026, .016), .0190, .0190, -math.pi * .55, math.pi * .72)), .0040, 6, ADORNO, "patilla")
        tube(M, m([(.016, 0, .031), (.012, 0, .036), (.0075, 0, .037), (.002, 0, .037)]), .0040, 6, ADORNO, "patilla")
    bow(M, .050)


def g_rondel(M):
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0168, -.0100), (.0180, -.0070), (.0330, -.0058), (.0355, -.0030), (.0355, .0020), (.0330, .0046), (.0300, .0040), (.0180, .0052), (.0165, .0085), (.0130, .0085)], 24, ADORNO, "rondel")


def placa(M, rings, h, bevel):
    """Flat plate in the XY plane (a tsuba), bevelled both sides."""
    for s in (1, -1):
        relief(M, rings, lambda x, v, e, s=s: (s * x, v, s * e), ADORNO, "tsuba", h, bevel, sink=.0006)


def seppa(M):
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0172, -.0100), (.0184, -.0085), (.0184, .0058), (.0172, .0070)], 16, ADORNO, "seppa", sy=.78)


def polar(f, n=40):
    t = np.arange(n) / n * 2 * math.pi
    return np.stack([np.cos(t) * f(t), np.sin(t) * f(t)], 1)


def t_redonda(M):
    placa(M, [polar(lambda t: .044 + 0 * t)], .0034, .0016)
    tube(M, [(*p, 0) for p in polar(lambda t: .0432 + 0 * t)], .0046, 6, ADORNO, "canto", loop=True)
    seppa(M)


def t_lobulada(M):
    placa(M, [polar(lambda t: .039 + .0055 * np.cos(4 * t), 56)], .0036, .0016)
    for k in range(4):
        a = (k + .5) * math.pi / 2
        for s in (1, -1):
            lathe(M, (.0245 * math.cos(a), .0245 * math.sin(a), s * .003), (0, 0, s), [(.0060, -.001), (.0060, .0012), (.0030, .0024)], 8, ADORNO, "flor")
    seppa(M)


def t_calada(M):
    holes = []
    for a in np.arange(6) * math.pi / 3:
        q = polar(lambda t: .0078 * (1 + .25 * np.cos(2 * t)), 12)[::-1]
        holes.append(np.stack([q[:, 0] * math.cos(a) - q[:, 1] * math.sin(a), q[:, 0] * math.sin(a) + q[:, 1] * math.cos(a)], 1) + .0320 * np.array((math.cos(a), math.sin(a))))
    placa(M, [polar(lambda t: .0460 + .0016 * np.abs(np.cos(3 * t)), 48)] + holes, .0034, .0013)
    seppa(M)


# ------------------------------------------------------------------ grips: top at z 0, downwards

def virolas(M, L, k=1.0):
    fer = [(.0168, 0), (.0182, -.0012), (.0182, -.0035), (.0170, -.0042), (.0172, -.0085), (.0184, -.0092), (.0184, -.0112), (.0170, -.0124)]
    for z0, sg, q in ((.0012, 1, 1.06), (-L, -1, 1.02)):
        lathe(M, (0, 0, z0), (0, 0, 1), [(r * k * q, sg * h) for r, h in fer], 14, ADORNO, "virola", sy=.0132 / .0160)


def swell(s):
    return 1 + .10 * np.sin(math.pi * s)


def oval(L, f, n=14, seg=14):
    """Grip surface: radius added by f(z fraction, angle)."""
    th = np.arange(seg + 1) / seg * 2 * math.pi
    return [np.stack([np.cos(th) * (.0160 * swell(s) + f(s, th)), np.sin(th) * (.0132 * swell(s) + f(s, th)), 0 * th - s * L], 1) for s in np.linspace(0, 1, n)]


def wound(M, L, a, s, h, half, lift, mat, name):
    """Cord wound on the grip: angle a and extra radius h at the fractions s; half its width, lift its height."""
    P = np.stack([np.cos(a) * (.0160 * swell(s) + h), np.sin(a) * (.0132 * swell(s) + h), -s * L], 1)
    T = np.gradient(P, axis=0)
    N = np.stack([np.cos(a), np.sin(a), 0 * a], 1)
    X = np.cross(T, N)
    X /= np.linalg.norm(X, axis=1)[:, None]
    sec = ((half, -.0016), (half * .8, lift), (-half * .8, lift), (-half, -.0016))
    M.grid([[P[i] + X[i] * u + N[i] * v for u, v in sec] for i in range(len(P))], mat, name, closed=True, cap=True)


def p_cuero(M, L):
    ak.grip(M, np.random.default_rng(1), "liso", top=0, L=L, metal=ADORNO, loose=1.4 if L > .2 else 1)


def p_alambre(M, L):
    ak.grip(M, np.random.default_rng(1), "alambre", top=0, L=L, metal=ADORNO, loose=1.95 if L > .2 else 1)


def p_madera(M, L):
    n = round(L / .0215)
    M.grid(oval(L, lambda s, th: .0004 + .0011 * math.sin(math.pi * s * n) ** 2 - .0012 * (abs(math.sin(math.pi * s * n)) < .25) * (.06 < s < .94), (8 if L < .2 else 6) * n + 1), MADERA, "empunadura")
    virolas(M, L)


def p_cordel(M, L):
    M.grid(oval(L, lambda s, th: -.0004 + 0 * th, 8), CUERO, "empunadura")
    turns = round(L / .022)
    for d in (1, -1):
        s = np.linspace(.02, .98, turns * 10 + 1)
        a = d * 2 * math.pi * turns * s
        wound(M, L, a, s, .0006 + .0008 * np.sin(2 * a), .0030, .0012, CUERO2, "cordel")      # over and under
    virolas(M, L)


def p_remaches(M, L):
    M.grid(oval(L, lambda s, th: .0008 + .0014 * np.exp(-((th - math.pi) / .16) ** 2), 10, 18), CUERO, "empunadura")
    for s in np.arange(.018, L - .016, .0150) / L:
        for a in (.55, math.pi - .55, math.pi + .55, -.55):
            q = np.array((math.cos(a) * .0160, math.sin(a) * .0132)) * swell(s)
            lathe(M, (*q, -s * L), (*(q / np.linalg.norm(q)), 0), [(.0036, -.001), (.0030, .0016), (.0010, .0024)], 6, ADORNO, "remache", base=False)
    virolas(M, L)


def p_gema(M, L):
    """Epic: fluted metal spiral, collar with a gem each side."""
    M.grid(oval(L, lambda s, th: .0004 + .0020 * np.abs(np.cos(4 * th)), 10, 32), ADORNO, "empunadura")
    lathe(M, (0, 0, -L / 2), (0, 0, 1), [(.0184, -.0125), (.0212, -.0105), (.0212, .0105), (.0184, .0125)], 14, ADORNO, "collar", sy=.86)
    for s in (1, -1):
        lathe(M, (0, s * .0170, -L / 2), (0, s, 0), [(.0082, -.002), (.0082, .0020), (.0070, .0028)], 12, ADORNO, "bisel")
        lathe(M, (0, s * .0180, -L / 2), (0, s, 0), [(.0070, -.001), (.0056, .0032), (.0022, .0044)], 8, GEMA, "gema")
    virolas(M, L, 1.06)


def p_tsuka(M, L):
    """Ray skin with crossed cord leaving lozenges, and fuchi."""
    M.grid(oval(L, lambda s, th: -.0012 + 0 * th, 8), CUERO2, "empunadura")
    turns = round(L / .062)
    for d in (1, -1):
        for side in (0, math.pi):
            s = np.linspace(.015, .985, turns * 12 + 1)
            a = side + d * 2 * math.pi * turns * s
            wound(M, L, a, s, .0002 + .0008 * d * np.sin(2 * (a - side) + 1.57), .0060, .0011, CUERO, "ito")
    lathe(M, (0, 0, .0012), (0, 0, 1), [(.0168, 0), (.0186, -.0015), (.0186, -.0120), (.0174, -.0135)], 16, ADORNO, "fuchi", sy=.83)


# ------------------------------------------------------------------ pommels: the grip ends at z 0

def cuello(M, r=.0150):
    lathe(M, (0, 0, 0), (0, 0, 1), [(r * .8, -.012), (r, -.006), (r, .004), (r * .8, .006)], 12, ADORNO, "cuello", sy=.82)


def o_nuez(M):
    ak.pommel(M, "nuez", 0, ADORNO, ADORNO)


def o_disco(M):
    half = [(.0040, .0075), (.0150, .0070), (.0185, .0064), (.0200, .0098), (.0240, .0098), (.0270, .0070)]
    lathe(M, (0, 0, -.024), (0, 1, 0), [(r, -h) for r, h in half] + [(r, h) for r, h in half[::-1]], 24, ADORNO, "pomo")
    cuello(M)


def o_aro(M):
    cuello(M)
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0065, -.016), (.0105, -.011), (.0120, -.004)], 10, ADORNO, "cuello", sy=.82)
    tube(M, arc((0, -.0345), .0205, .0205, 0, 2 * math.pi, 29)[:-1], .0062, 8, ADORNO, "aro", loop=True)


def o_trilobulado(M):
    cuello(M)
    sec = [(1, -.6), (.6, -1), (-.6, -1), (-1, -.6), (-1, .6), (-.6, 1), (.6, 1), (1, .6)]
    M.grid([[(x, b * .0120 * k, -.0130 + a * .0058 * k - .0035 * (x / .03) ** 2) for a, b in sec] for x, k in zip(np.linspace(-.0305, .0305, 11), (.55, .9, 1, 1, 1, 1, 1, 1, 1, .9, .55))], ADORNO, "barra", closed=True, cap=True)
    a = np.linspace(-.48, .48, 9) * math.pi
    for x, z, r in ((0, -.0300, .0165), (.0205, -.0245, .0118), (-.0205, -.0245, .0118)):
        lathe(M, (x, 0, z), (0, 1, 0), [(r * math.cos(q), r * .78 * math.sin(q)) for q in a], 14, ADORNO, "lobulo")


def o_cola(M):
    """Fish tail: flares down and splits in two."""
    cuello(M)
    sec = [(1, -.35), (.8, -.8), (.4, -1), (0, -.86), (-.4, -1), (-.8, -.8), (-1, -.35), (-1, .35), (-.8, .8), (-.4, 1), (0, .86), (.4, 1), (.8, .8), (1, .35)]
    G = [[(a * w, b * h, -.004 - d + n * (1 - abs(a)) ** 1.3) for a, b in sec] for d, w, h, n in ((0, .0120, .0105, 0), (.008, .0115, .0100, 0), (.018, .0150, .0092, 0), (.029, .0225, .0084, .002), (.038, .0300, .0076, .008), (.0425, .0320, .0066, .013), (.0440, .0300, .0040, .0145))]
    M.grid(G, ADORNO, "pomo", closed=True, cap=True)


def o_rueda(M):
    ak.pommel(M, "rueda", 0, ADORNO, ADORNO)


def o_luna(M):
    cuello(M, .0158)
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0075, -.0185), (.0125, -.009), (.0140, -.003)], 10, ADORNO, "cuello", sy=.8)
    s = np.linspace(-1, 1, 23)
    w = .0170 * (1 - np.abs(s) ** 1.8) + .0012
    vara(M, np.stack([.0262 * np.sin(s * 2.15), 0 * s, -.0375 + .0235 * np.cos(s * 2.15)], 1), w, w * .62 + .001, "luna")
    lathe(M, (0, 0, -.0365), (0, 1, 0), [(.0020, -.0078), (.0085, -.0050), (.0108, 0), (.0085, .0050), (.0020, .0078)], 8, GEMA, "gema")
    lathe(M, (0, 0, -.0185), (0, 0, -1), [(.0060, -.002), (.0075, .004), (.0055, .0100)], 8, ADORNO, "engaste")


def o_garra(M):
    """Epic: a big cut crystal held by four claws."""
    cuello(M, .0165)
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0130, -.0185), (.0190, -.0150), (.0200, -.0105), (.0150, -.0060)], 12, ADORNO, "copa")
    lathe(M, (0, 0, -.036), (0, 0, 1), [(.0015, -.0290), (.0120, -.0140), (.0172, -.0020), (.0160, .0060), (.0120, .0200)], 6, GEMA, "cristal")
    s = np.linspace(0, 1, 12)
    for k in range(4):
        a = (k + .5) * math.pi / 2
        u = np.array((math.cos(a), math.sin(a), 0))
        r = .0150 + .0075 * np.sin(np.clip(s * 1.15, 0, 1) * math.pi) ** .8 - .0045 * s ** 3
        band(M, r[:, None] * u + np.stack([0 * s, 0 * s, -.0120 - .0400 * s], 1), (-u[1], u[0], 0), .0095 * (1 - s) ** .6 + .0010, .0080 * (1 - s) ** .5 + .0010, ADORNO, "garra")


def o_kashira(M):
    lathe(M, (0, 0, 0), (0, 0, 1), [(.0060, -.0112), (.0135, -.0100), (.0178, -.0060), (.0184, -.0010), (.0184, .0060), (.0172, .0075)], 16, ADORNO, "kashira", sy=.83)
    tube(M, [(x * .0186, y * .0156, .0005) for x, y in polar(lambda t: 1 + 0 * t, 20)], .0016, 5, ADORNO, "filete", loop=True)


# ------------------------------------------------------------------ shields: flat board, front at y 0 (facing -Y), back at y TH

def kite_outline():
    t = np.linspace(0, math.pi, 17)
    side = [(-.235 * (1 - k ** 1.75), .225 - .775 * k) for k in np.linspace(0, 1, 16)[1:]]
    return np.array(list(zip(.235 * np.cos(t), .225 + .20 * np.sin(t))) + side + [(-a, b) for a, b in side[-2::-1]])


def tower_outline(w=.33, h=.53, r=.05):
    a = np.linspace(0, math.pi / 2, 4)
    top = [(p, h + .035 * (1 - (p / (w - r)) ** 2)) for p in np.linspace(w - r, r - w, 9)]
    q = [(-w + r - r * math.sin(k), h - r + r * math.cos(k)) for k in a[1:]] + [(-w, z) for z in np.linspace(h - r, r - h, 9)[1:]] + [(-w + r - r * math.cos(k), -h + r - r * math.sin(k)) for k in a[1:]]
    q += [(x, -h) for x in np.linspace(r - w, 0, 4)[1:]]
    return np.array(top + q + [(-x, z) for x, z in q[-2::-1]])


def centred(O):
    O = O - (0, (O[:, 1].max() + O[:, 1].min()) / 2)
    return O[np.hypot(*(O - np.roll(O, 1, 0)).T) > 1e-6]


# outline, and how much it bends upright against across
OUTLINES = {"redondo": (ak.disc_outline(.28, 48), 1), "rodela": (ak.disc_outline(.21, 40), 1), "heater": (centred(ak.heater()), .28), "kite": (centred(kite_outline()), .25), "torre": (centred(tower_outline()), .12)}


def width_at(O, q):
    x = [a[0] + (b[0] - a[0]) * (q - a[1]) / (b[1] - a[1]) for a, b in zip(O, np.roll(O, -1, 0)) if (a[1] <= q) != (b[1] <= q)]
    return max(x) if x else 0.0


def centre(O):
    """Where boss, figure and hand go: a little over the middle on the pointed ones."""
    z = np.linspace(O[:, 1].min(), O[:, 1].max(), 200)
    w = np.array([width_at(O, q) for q in z])
    return float((z * w).sum() / w.sum())


def s_madera(M, O):
    ak.planks(M, FLAT, O + ak.miter(O) * .004, max(4, round(np.ptp(O[:, 0]) / .085)), 0, (0, -1, 0), mat=MADERA)


def s_dorso(M, O):
    ak.planks(M, FLAT, O + ak.miter(O) * .004, max(4, round(np.ptp(O[:, 0]) / .10)), -TH, (0, 1, 0), mat=MADERA)


def s_pintado(M, O):
    """Painted front; alternate quarters in the second paint slot (the same colour in both for a plain one)."""
    c = np.array((0, centre(O)))
    P = []
    for a, b in zip(O, np.roll(O, -1, 0)):      # the outline plus where the axes cross it, so the quarters are clean
        P.append(a)
        k = [(c[i] - a[i]) / (b[i] - a[i]) for i in (0, 1) if abs(b[i] - a[i]) > 1e-9]
        P += [a + (b - a) * q for q in sorted(k) if .02 < q < .98]
    P = np.array(P)
    P = P[np.hypot(*(P - np.roll(P, 1, 0)).T) > 2e-3]
    K = (1, .87, .70, .53, .36, .18, .0005)
    Q = [c + (P + ak.miter(P) * .004 - c) * k for k in K]
    ang = np.arctan2(*((P - c) / np.ptp(P, 0)).T[::-1])
    uv = np.array([.5 + .48 * k * np.stack([np.cos(ang), np.sin(ang)], 1) for k in K])
    mid = (P + np.roll(P, -1, 0)) / 2 - c
    M.grid([[FLAT(*p) for p in r] for r in Q], np.where(mid[:, 0] * mid[:, 1] > 0, PINT, PINT2)[None, :], "campo", closed=True, out=(0, -1, 0), uv=uv)


def s_metal(M, O):
    """Buckler: a steel dish of concentric steps."""
    R = O[:, 0].max() - .003
    pr = [(R, 0), (R * .86, .0045), (R * .84, .0085), (R * .80, .0085), (R * .78, .0060), (R * .58, .0130), (R * .56, .0170), (R * .52, .0170), (R * .50, .0150), (R * .30, .0200)]
    lathe(M, (0, 0, 0), (0, -1, 0), pr, 40, METAL, "plato", base=False)


def channel(M, O, sec, mats):
    M.grid([[FLAT(*(p + d * a), b) for a, b in sec] for p, d in zip(O, ak.miter(O))], np.array(mats)[None, :] if np.ndim(mats) else mats, "borde", closed=True, loop=True)


def r_cuero(M, O):
    """Rawhide rim sewn with a thong."""
    channel(M, O, [(.0190, -.003), (.0185, .0030), (.0140, .0046), (.0070, .0050), (.0005, .0046), (-.0045, .0015), (-.0055, -.0055), (-.0045, -.0125), (.0005, -.0156), (.0140, -.0150), (.0185, -.0130), (.0190, -.008)], CUERO)
    d = ak.miter(O)
    for x, z in ak.along(O, .0120, .046):
        n = d[int(np.argmin(np.hypot(*(O - (x, z)).T)))]
        n = n / np.hypot(*n)
        t = np.array((-n[1], n[0]))
        M.grid([[FLAT(*(np.array((x, z)) + t * (u * .5 + s * .0022) + n * u), h) for s in (-1, 1)] for u, h in ((-.0085, .0035), (-.005, .0066), (.004, .0062), (.0085, .0015))], CUERO2, "puntada", out=(0, -1, 0))


def r_metal(M, O):
    channel(M, O, [(.0200, -.003), (.0198, .0016), (.0182, .0026), (.0022, .0020), (-.0018, .0010), (-.0030, -.0022), (-.0030, -TH + .0022), (-.0018, -TH - .0010), (.0022, -TH - .0020), (.0145, -TH - .0018), (.0150, -TH + .003)], METAL)
    for x, z in ak.along(O, .0100, .088):
        ak.rivet(M, FLAT, x, z, .0020, .0050, .0032, ADORNO, m=6)


def r_ancho(M, O):
    """Rare: broad flange with a raised ornament bead and big studs."""
    sec = [(.0360, -.003), (.0358, .0030), (.0340, .0050), (.0300, .0050), (.0284, .0030), (.0060, .0024), (.0030, .0058), (-.0020, .0058), (-.0046, .0020), (-.0040, -TH - .0016), (.0180, -TH - .0020), (.0186, -TH + .003)]
    channel(M, O, sec, [ADORNO] * 4 + [METAL] + [ADORNO] * 3 + [METAL] * 4)
    for x, z in ak.along(O, .0172, .105):
        ak.rivet(M, FLAT, x, z, .0024, .0080, .0050, ADORNO, m=7)


def fins(O, kind):
    """(point, angle in degrees, length, width) of the epic crest of each outline."""
    X, zt, zb = O[:, 0].max(), O[:, 1].max(), O[:, 1].min()
    if kind in ("redondo", "rodela"):
        return [((X * math.cos(a), X * math.sin(a)), math.degrees(a), X * (.34 if k % 2 == 0 else .20), .045 if k % 2 == 0 else .032) for k, a in enumerate(np.arange(16) * math.pi / 8 + math.pi / 2)]
    c = O[np.argmax(O[:, 0] * 1.5 + O[:, 1])]
    out = [((s * width_at(O, c[1] - d) * f, c[1] - d * (f == 1)), 90 - s * a, l, w) for s in (1, -1) for f, d, a, l, w in ((1, .012, 38, .105, .044), (1, .075, 72, .085, .038))]
    out += [((0, zt), 90, .10, .050), ((.045, zt - .004), 66, .062, .032), ((-.045, zt - .004), 114, .062, .032)]
    out += [((s * width_at(O, zb * .18), zb * .18), 90 - s * 112, .060, .036) for s in (1, -1)]
    return out + ([((0, zb), 270, .085, .046)] if kind != "torre" else [((s * .20, zb), 270 + s * 8, .07, .04) for s in (1, 0, -1)])


def e_remates(M, O, kind):
    disc = kind in ("redondo", "rodela")
    for p, ang, ln, w in fins(O, kind):
        a = math.radians(ang)
        s = np.linspace(-.030 / ln, 1, 5)
        up = 0 * s if disc or abs(p[0]) < .03 or math.sin(a) < -.5 else .16 * ln * np.clip(s, 0, 1) ** 2
        P = np.array((p[0], TH / 2, p[1])) + s[:, None] * ln * np.array((math.cos(a), 0, math.sin(a))) + np.stack([0 * s, 0 * s, up], 1)
        vara(M, P, w * np.interp(s, (-1, 0, .25, .6, .9, 1), (.75, .9, 1, .62, .18, .04)), np.interp(s, (-1, 0, .3, 1), (TH + .014, TH + .014, TH + .008, .003)), "remate")
    if not disc:
        zt = O[:, 1].max()
        lathe(M, (0, -.006, zt - .006), (0, -1, 0), [(.0240, -.006), (.0240, .004), (.0205, .0080), (.0170, .0080)], 12, ADORNO, "bisel")
        lathe(M, (0, -.0125, zt - .006), (0, -1, 0), [(.0172, -.003), (.0172, .0022), (.0120, .0085), (.0050, .0110)], 8, GEMA, "gema")


def u_bola(M):
    lathe(M, (0, 0, 0), (0, -1, 0), [(.098, -.005), (.098, .0022), (.095, .0036), (.076, .0040), (.0705, .007), (.0690, .016), (.0655, .029), (.052, .042), (.032, .0495), (.0090, .052), (.0008, .0520)], 28, METAL, "umbo")
    for k in range(8):
        a = (k + .5) * math.pi / 4
        ak.rivet(M, FLAT, .087 * math.cos(a), .087 * math.sin(a), .0030, .0062, .0044, ADORNO)


def u_pincho(M):
    lathe(M, (0, 0, 0), (0, -1, 0), [(.086, -.005), (.086, .0026), (.083, .0042), (.064, .0052), (.058, .011), (.053, .020), (.040, .032), (.0300, .038), (.0300, .0440), (.0240, .0460), (.0170, .058), (.0090, .088), (.0010, .118)], 16, [METAL] * 7 + [ADORNO] * 2 + [METAL] * 3, "umbo")
    for k in range(6):
        a = (k + .5) * math.pi / 3
        ak.rivet(M, FLAT, .0745 * math.cos(a), .0745 * math.sin(a), .0038, .0062, .0044, ADORNO)


def u_flor(M):
    """Eight petals round a gem."""
    t = np.arange(40) / 40 * 2 * math.pi
    pet = np.abs(np.sin(4 * t)) ** .55
    G = []
    for k, h in [(1, -.005), (1, .0028), (.965, .0052), (.80, .0110), (.60, .0170), (.46, .0150), (.42, .0200), (.40, .0285), (.34, .0320), (.27, .0300)]:
        q = np.clip((k - .44) / .2, 0, 1)
        r = .104 * k * (1 - .17 * q * (1 - pet))
        G.append(np.stack([r * np.cos(t), -h - (.0045 * pet - .0035) * q * (h > .005), r * np.sin(t)], 1))
    M.grid(G, ADORNO, "umbo", closed=True, cap=True)
    lathe(M, (0, -.0285, 0), (0, -1, 0), [(.0295, -.003), (.0285, .0030), (.0215, .0110), (.0110, .0150)], 8, GEMA, "gema")


def a_mango(M):
    """Wooden bar standing off the back, room for the fingers."""
    z = np.linspace(-.130, .130, 23)
    k = np.clip((.84 - np.abs(z) / .130) / .40, 0, 1)
    off = TH + .0040 + .0505 * np.sin(k * math.pi / 2) ** 1.3
    t = np.interp(np.abs(z), (0, .05, .09, .130), (.026, .025, .019, .016))
    band(M, np.stack([0 * z, off, z], 1), (1, 0, 0), np.interp(np.abs(z), (0, .05, .09, .130), (.026, .027, .034, .040)), t, MADERA, "mango")
    a = np.arange(12) / 12 * 2 * math.pi
    for s in np.linspace(-.036, .036, 9):
        y = float(np.interp(s, z, off))
        M.grid([np.stack([np.cos(a) * r, y + np.sin(a) * r, 0 * a + s + o], 1) for o, r in ((-.0046, .0120), (-.0026, .0146), (.0026, .0146), (.0046, .0120))], CUERO, "forro", closed=True, cap=True)
    for s in (-1, 1):
        for d in (.104, .121):
            lathe(M, (0, float(np.interp(d, z, off + t / 2)) - .0006, s * d), (0, 1, 0), [(.0055, -.002), (.0055, .0006), (.0042, .0022), (.0010, .0030)], 8, ADORNO, "clavo")


def a_asa(M):
    ak.hand_strap(M, FLAT, TH, 0, 0)


def a_correa(M):
    ak.arm_strap(M, FLAT, TH, 0, 0)


FIGURES = {"Lion": "León", "Wolf": "Lobo", "Eagle": "Águila", "DragonHead": "Dragón", "Stag": "Ciervo", "Bear": "Oso", "Griffin": "Grifo", "Phoenix": "Fénix", "Unicorn": "Unicornio", "Sun": "Sol", "CrossedSwords": "Espadas", "FleurDeLis": "Flor de lis"}


def figure(M, g):
    tol, S = .0010, 0
    while True:
        R = [r for r in ak.contours(g, .30, tol) if abs((r[:, 0] * np.roll(r[:, 1], -1) - r[:, 1] * np.roll(r[:, 0], -1)).sum() / 2) > 2.5e-5]
        Q = Mesh()
        relief(Q, R, FLAT, ADORNO, "figura", .0048, .0015, dome=.0032, dome_w=.013, step=.034, sink=.0035)
        if tris(Q) < 2300 or tol > .004:
            break
        tol *= 1.25
    M.v, M.f, M.fm, M.uv, M.shells, M.n = Q.v, Q.f, Q.fm, Q.uv, Q.shells, Q.n


# ------------------------------------------------------------------ registry

C, U, R, E = range(4)
S_, K_, RO, D_ = "Sword", "Katana", "Rapier", "Dagger"
BLADES = {      # name: (function, label, families, rarity, nominal length, length range, fixed below, fixed above, types)
    "hoja_ancha": (b_ancha, "Ancha recta (X)", [S_], C, .80, (.70, 1.10), (.05, .69), "ShortSword Sword"), "hoja_afilada": (b_afilada, "Afilada (XIV)", [S_], C, .78, (.65, 1.10), (.05, .62), "ShortSword Sword"),
    "hoja_corta": (b_corta, "Corta", [S_], C, .56, (.50, .75), (.05, .40), "ShortSword"), "hoja_larga": (b_larga, "Larga de dos manos (XIIa)", [S_], C, 1.22, (1.05, 1.40), (.14, 1.08), "Greatsword"),
    "hoja_estoque": (b_estoque, "Estoque (XVIII)", [S_], U, .95, (.75, 1.40), (.06, .75), "Sword Greatsword"), "hoja_hoja": (b_leaf, "De hoja", [S_], U, .74, (.55, 1.15), (.05, .62), "ShortSword Sword Greatsword"),
    "hoja_sable": (b_sable, "Sable", [S_], U, .84, (.70, 1.40), (.05, .58), "Saber Greatsword"), "hoja_falchion": (b_falchion, "Falchion", [S_], U, .72, (.50, 1.30), (.05, .46), "ShortSword Saber Greatsword"),
    "hoja_flamigera": (b_flamigera, "Flamígera", [S_], R, 1.15, (.85, 1.40), (.16, 1.00), "Sword Greatsword"), "hoja_dientes": (b_dientes, "Con dientes", [S_], R, .86, (.60, 1.40), (.16, .66), "Sword Saber Greatsword"), "hoja_runas": (b_runas, "Con runas", [S_], E, .92, (.50, 1.40), (.17, .58), "ShortSword Sword Saber Greatsword"),
    "hoja_vaciada": (b_vaciada, "Vaciada con núcleo", [S_], E, .96, (.70, 1.40), (.23, .55), "Sword Saber Greatsword"),
    "hoja_ropera": (b_ropera, "Ropera", [RO], C, 1.02, (.85, 1.15), (.10, .84), "Rapier"), "hoja_colichemarde": (b_colichemarde, "Colichemarde", [RO], R, 1.04, (.85, 1.15), (.38, .86), "Rapier"),
    "daga_recta": (b_daga_recta, "Daga recta", [D_], C, .28, (.18, .35), (.02, .17), "Dagger"), "daga_rondel": (b_rondel, "Daga rondel", [D_], U, .31, (.18, .35), (.05, .24), "Dagger"),
    "daga_hoja": (b_daga_leaf, "Daga de hoja", [D_], U, .26, (.18, .35), (.02, .16), "Dagger"), "katana_lisa": (b_katana, "Katana", [K_], C, .95, (.85, 1.15), (.05, .88), "Katana"),
    "katana_hi": (b_katana_hi, "Katana con canal", [K_], R, .95, (.85, 1.15), (.06, .82), "Katana")}
GUARDS = {      # name: (function, label, families, rarity, half span, |x| that stretches from / to)
    "guarda_recta": (g_recta, "Recta", [S_, D_], C, .1025, (.030, .080)), "guarda_arco": (g_arco, "Arco hacia la hoja", [S_, D_], C, .1025, (.030, .080)), "guarda_bote": (g_bote, "De bote", [S_, D_], C, .0665, (.024, .045)),
    "guarda_pajarita": (g_pajarita, "Pajarita", [S_], U, .1025, (.028, .050)), "guarda_volutas": (g_volutas, "Volutas", [S_], U, .104, (.028, .060)), "guarda_escudete": (g_escudete, "Escudete con gema", [S_], R, .105, (.028, .078)),
    "guarda_s": (g_s, "En S", [S_, D_], R, .120, (.026, .080)), "guarda_alas": (g_alas, "Alas", [S_], E, .140, None), "guarda_cuernos": (g_cuernos, "Cuernos", [S_, D_], E, .115, None),
    "guarda_lazos": (g_lazos, "Lazos (ropera)", [RO], C, .115, (.056, .085)), "guarda_cazoleta": (g_cazoleta, "Cazoleta (ropera)", [RO], U, .110, (.068, .085)), "guarda_rondel": (g_rondel, "Rondel (daga)", [D_], U, .0355, None),
    "tsuba_redonda": (t_redonda, "Tsuba redonda", [K_], C, .0478, None), "tsuba_lobulada": (t_lobulada, "Tsuba lobulada", [K_], U, .0445, None), "tsuba_calada": (t_calada, "Tsuba calada", [K_], R, .0476, None)}
GRIPS = {"puno_cuero": (p_cuero, "Cuero", C), "puno_madera": (p_madera, "Madera", C), "puno_cordel": (p_cordel, "Cordel cruzado", C), "puno_remaches": (p_remaches, "Cuero con remaches", U),
         "puno_alambre": (p_alambre, "Cuero y alambre", R), "puno_gema": (p_gema, "Metal con gema", E)}
POMMELS = {"pomo_nuez": (o_nuez, "Nuez", [S_, RO, D_], C), "pomo_disco": (o_disco, "Disco", [S_, RO, D_], C), "pomo_aro": (o_aro, "Aro", [S_, D_], C), "pomo_trilobulado": (o_trilobulado, "Trilobulado", [S_, D_], U),
           "pomo_cola": (o_cola, "Cola de pez", [S_], U), "pomo_rueda": (o_rueda, "Rueda con gema", [S_, RO, D_], R), "pomo_luna": (o_luna, "Luna", [S_, RO, D_], R), "pomo_garra": (o_garra, "Garra y cristal", [S_, RO, D_], E),
           "kashira": (o_kashira, "Kashira", [K_], C)}
TYPES = {"redondo": "Buckler", "rodela": "Buckler", "heater": "Shield", "kite": "Shield TowerShield", "torre": "TowerShield"}
ONE_EDGE = {"hoja_dientes", "hoja_sable", "hoja_falchion", "katana_lisa", "katana_hi"}


def library(only=""):
    """name: dict(mesh, cat, label, rareza, ...)."""
    P = {}

    def add(name, cat, label, rar, fn, *a, **info):
        if name.startswith(only):
            M = Mesh()
            fn(M, *a)
            P[name] = dict(mesh=M, cat=cat, label=label, rareza=rar, **info)
    for n, (f, lb, fam, r, L, rng, zz, types) in BLADES.items():
        add(n, "hojas", lb, r, f, familias=fam, tipos=types.split(), largo=L, largo_rango=rng, estira=zz, **({"un_filo": "+x", "curva_signo": -1} if n in ONE_EDGE else {}))
    for n, (f, lb, fam, r, half, st) in GUARDS.items():
        add(n, "guardas", lb, r, f, familias=fam, media_envergadura=half, estira_x=st, **({"estira": (-.130, -.060), "puno_nominal": .145} if fam == [RO] else {}))
    for n, (f, lb, r) in GRIPS.items():
        for tag, L, rng in (("corto", .120, (.09, .19)), ("largo", .240, (.19, .34))):
            add("%s_%s" % (n, tag), "punos", lb, r, f, L, familias=[S_, RO, D_] if tag == "corto" else [S_], largo=L, largo_rango=rng, estira=(-(L - .018), -.018))
    add("tsuka", "punos", "Tsuka", C, p_tsuka, .28, familias=[K_], largo=.28, largo_rango=(.24, .32), estira=(-.262, -.018))
    for n, (f, lb, fam, r) in POMMELS.items():
        add(n, "pomos", lb, r, f, familias=fam)
    for k, (O, cz) in OUTLINES.items():
        info = dict(contorno=k, tipos=TYPES[k].split(), centro=round(centre(O), 4), medidas=(round(float(np.ptp(O[:, 0])), 4), round(float(np.ptp(O[:, 1])), 4)), curva_z=cz)
        add("%s_madera" % k, "escudos", "Tabla", C, s_madera, O, parte="frente", **info)
        add("%s_pintado" % k, "escudos", "Pintado", U, s_pintado, O, parte="frente", **info)
        if k == "rodela":
            add("rodela_metal", "escudos", "Metal", U, s_metal, O, parte="frente", **info)
        add("%s_dorso" % k, "escudos", "Dorso", C, s_dorso, O, parte="dorso", **info)
        for q, lb, r, f in (("cuero", "Borde de cuero cosido", C, r_cuero), ("metal", "Borde de metal", C, r_metal), ("ancho", "Borde ancho", R, r_ancho)):
            add("%s_borde_%s" % (k, q), "escudos", lb, r, f, O, parte="borde", **info)
        add("%s_remates" % k, "escudos", "Remates", E, e_remates, O, k, parte="remates", **info)
    for n, lb, r, f in (("umbo_bola", "Umbo redondo", C, u_bola), ("umbo_pincho", "Umbo con pincho", U, u_pincho), ("umbo_flor", "Umbo flor con gema", E, u_flor)):
        add(n, "escudos", lb, r, f, parte="umbo")
    add("asa_mango", "escudos", "Mango", C, a_mango, parte="asa", mano=(0, TH + .0545, 0))
    add("asa_mano", "escudos", "Asa de mano", U, a_asa, parte="asa", mano=(0, TH + .0675, 0))
    add("correa_brazo", "escudos", "Correa de antebrazo", U, a_correa, parte="correa")
    for g, lb in FIGURES.items():
        add("figura_" + g, "escudos", lb, U, figure, g, parte="figura")
    return P


# ------------------------------------------------------------------ assembly (the reference for Unity)

def ramp(x, lo, hi):
    return np.clip((x - lo) / (hi - lo), 0, 1)


def verts(p):
    return np.vstack(p["mesh"].v)


def put(T, p, V):
    m = p["mesh"]
    T.f += [[T.n + i for i in q] for q in m.f]
    T.fm += m.fm
    T.uv += m.uv
    T.shells += [(nm, a + T.n, b + T.n) for nm, a, b in m.shells]
    T.v.append(V)
    T.n += len(V)


def sword(P, blade, guard, grip, pommel, length=None, width=1.0, curve=0.0, span=None, grip_len=None, pom=1.0, k=1.0):
    """width, pom, k: scale of the blade's width, of the pommel and of the whole hilt; the rest in metres."""
    T = Mesh()
    b, g, h, o = P[blade], P[guard], P[grip], P[pommel]
    L, GL = length or b["largo"], grip_len or h["largo"]
    V = verts(b)
    V[:, 2] += ramp(V[:, 2], *b["estira"]) * (L - b["largo"])
    V[:, 0] = V[:, 0] * width + curve * (np.maximum(V[:, 2], 0) / L) ** 2 * b.get("curva_signo", 1)
    put(T, b, V)
    V = verts(g)
    if g["estira_x"] and span:
        V[:, 0] += np.sign(V[:, 0]) * ramp(np.abs(V[:, 0]), *g["estira_x"]) * (span / 2 / k - g["media_envergadura"])
    if "estira" in g:       # knuckle bow: its end follows the pommel
        V[:, 2] -= (1 - ramp(V[:, 2], *g["estira"])) * (GL / k - g["puno_nominal"])
    put(T, g, V * k)
    V = verts(h)
    V[:, 2] -= (1 - ramp(V[:, 2], *h["estira"])) * (GL / k - h["largo"])
    put(T, h, (V + (0, 0, -BAJO)) * k)
    V = verts(o)
    put(T, o, np.where(V[:, 2:] > -.004, V, V * pom) * k + (0, 0, -BAJO * k - GL))
    return T


def shield(P, kind, front, rim, boss=None, fig=None, crest=False, strap="correas", w=1.0, h=1.0, depth=.045, size=1.0):
    """w, h: width and height over the nominal; depth: how far back the edge at half width bends; size: of the figure and boss."""
    T = Mesh()
    f = P["%s_%s" % (kind, front)]
    W, H = f["medidas"]
    z0 = f["centro"] * h
    cx = depth / (W * w / 2) ** 2
    cz = cx * f["curva_z"]

    def bent(V):
        V = V.copy()
        V[:, 1] += cx * V[:, 0] ** 2 + cz * V[:, 2] ** 2
        return V
    for n in [f, P[kind + "_dorso"], P["%s_borde_%s" % (kind, rim)]] + ([P[kind + "_remates"]] if crest else []):
        put(T, n, bent(verts(n) * (w, 1, h)))
    for n in (boss and P[boss], fig and P["figura_" + fig]):
        if n:
            put(T, n, bent(verts(n) * (size, 1, size) + (0, 0, z0)))
    xg = -min(.160, W * w / 2 - .085)
    for n, x in ([("asa_mano", xg), ("correa_brazo", xg + .180)] if strap == "correas" else [("asa_mango", 0)]):
        put(T, P[n], bent(verts(P[n]) + (x, 0, z0)))
    return T


# ------------------------------------------------------------------ materials: neutral grey maps, tinted per weapon

GREYS = {}


def slot_settings():
    if GREYS:
        return GREYS
    steel = pp.SOFT["acero"]
    GREYS["metal"] = dict(steel, nor=.3, rep=1 / ak.TILE, metal=.92, emit=0, col=(.8,) * 3, maps=ak.blade_maps("armas_k_metal", (.68, .68, .69), (.32, .40), 1, False, 80, .3))
    GREYS["filo"] = dict(steel, nor=.4, rep=1 / ak.TILE, metal=.92, emit=0, col=(.95,) * 3, maps=ak.blade_maps("armas_k_filo", (.99, .99, 1.0), (.22, .36), 2, .4, 70, .3))
    GREYS["adorno"] = dict(steel, nor=.7, rep=4.0, metal=.85, emit=0, col=(.84,) * 3, maps=pc.steel_maps("armas_k_adorno", (.84, .84, .84), (.34, .54)))
    lea = dict(ak.go.adornos.LEATHER, col=(.74, .73, .72), grain=3.0, nor=.8, rep=5.0, rough=(.50, .85), emit=0)
    maps = {q: os.path.join(pp.MAPS, "armas_k_cuero_%s.png" % q) for q in ("base", "ms", "nor")}
    GREYS["cuero"] = dict(lea, maps=maps if os.path.exists(maps["nor"]) else pp.unity_maps("armas_k_cuero", lea))
    for n, src, t in (("madera", "rough_wood", (.80, .68, .54)), ("roble", "oak_veneer_01", (.62, .53, .43))):
        GREYS[n] = dict(maps=ak.scan_maps("armas_k_" + n, src, np.array(t), (.5, .9)), rep=2.2, nor=.9, metal=0, emit=0, col=(.5, .4, .3))
    for n, col, line, loz in (("rojo", (.40, .055, .05), (.76, .60, .30), False), ("azul", (.085, .15, .40), (.76, .58, .26), True), ("verde", (.09, .25, .13), (.74, .62, .34), False), ("negro", (.085, .080, .085), (.70, .66, .58), True), ("crema", (.72, .64, .48), (.40, .10, .07), False)):
        GREYS["pintura_" + n] = dict(maps=ak.paint_maps("armas_k_pintura_" + n, col, line, 3, True, loz), rep=1.0, nor=.8, metal=0, emit=0, col=col)
    GREYS["alambre"] = dict(steel, nor=1.0, rep=1 / .0152, metal=.9, emit=0, col=(.9,) * 3, maps=ak.wire_maps("armas_k_alambre", (.95, .95, .95)))
    return GREYS


def material(kind, tint):
    name = "%s_%02x%02x%02x" % (kind, *[int(c * 255) for c in tint])
    m = bpy.data.materials.get(name)
    if m:
        return m
    lin = [pp.comun.srgb_to_linear(c) for c in tint] + [1]
    if kind == "gema":
        m = bpy.data.materials.new(name)
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value, b.inputs["Roughness"].default_value = lin, .22
        b.inputs["Emission Color"].default_value, b.inputs["Emission Strength"].default_value = lin, .6
        return m
    m = pp.pbr_mat(name, slot_settings()[kind])
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    src = b.inputs["Base Color"].links[0].from_socket
    mx = nt.nodes.new("ShaderNodeMix")
    mx.data_type, mx.blend_type = "RGBA", "MULTIPLY"
    mx.inputs[0].default_value = 1
    i = [s for s in mx.inputs if s.type == "RGBA"]
    nt.links.new(src, i[0])
    i[1].default_value = lin
    nt.links.new(next(s for s in mx.outputs if s.type == "RGBA"), b.inputs["Base Color"])
    return m


METALS = [(.45, .45, .47), (.70, .72, .75), (.92, .92, .95), (.55, .85, 1.0)]       # WeaponModel.MaterialColor: iron, steel, mithril, orichalcum
TRIMS = [[(.44, .435, .43), (.50, .49, .48)], [(.52, .53, .56), (.50, .40, .26)], [(.74, .58, .30), (.78, .78, .80)], [(.88, .68, .28), (.80, .50, .30), (.84, .84, .88)]]
LEATHERS = [(.42, .25, .14), (.24, .15, .10), (.36, .10, .08), (.16, .15, .15), (.30, .26, .16)]
GEMS = [(.10, .28, .85), (.80, .08, .10), (.10, .62, .25), (.55, .15, .80)]
PAINTS = ["rojo", "azul", "verde", "negro", "crema"]


def look(rar, rng=None, katana=False, paint=None, paint2=None):
    """Material of every constant of armas_kit for one weapon."""
    def pick(a):
        return a[0 if rng is None else int(rng.integers(len(a)))]
    me, tr, le, p = METALS[rar], pick(TRIMS[rar]), pick(LEATHERS), paint or pick(PAINTS)
    p2 = paint2 or (p if rng is None or rng.random() < .6 else pick(PAINTS))
    s = {"metal": material("metal", me), "filo": material("filo", tuple(c + (1 - c) * .30 for c in me)), "adorno": material("adorno", tr), "cuero": material("cuero", le),
         "cuero2": material("cuero", (.86, .80, .68) if katana else (.50, .38, .26)), "madera": material("madera" if rar < 2 else "roble", (1, 1, 1)), "pintura": material("pintura_" + p, (1, 1, 1)),
         "pintura2": material("pintura_" + p2, (1, 1, 1)), "gema": material("gema", pick(GEMS)), "alambre": material("alambre", tr)}
    return [s[SLOT_OF[i]] for i in range(22)]


# ------------------------------------------------------------------ random weapons, checks

def tris(M):
    return sum(len(f) - 2 for f in M.f)


def combos(P, n, rar, seed):
    """n random swords of one rarity by the rule of espadas_formas.md: (parts, mesh, look arguments)."""
    rng = np.random.default_rng(seed)
    out = []

    def pick(cat, fam, force, extra=lambda p: True):
        a = [k for k, p in P.items() if p["cat"] == cat and fam in p["familias"] and p["rareza"] <= rar and extra(p)]
        best = max(P[q]["rareza"] for q in a)
        return str(rng.choice([k for k in a if P[k]["rareza"] == best or not force]))
    for i in range(n):
        fam = ([S_] * 9 + [K_] * 2 + [RO] * 2 + [D_] * 3)[i % 16]
        k = {S_: 1.0, K_: 1.0, RO: .88, D_: .80}[fam]
        cv, wd, span, ty = 0, 1.0, None, fam
        if fam == S_:
            L = float(rng.uniform(.5, 1.4))
            cv = float(rng.uniform(.05, .18)) if rng.random() < .3 else 0
            ty = "ShortSword" if L < .75 else "Greatsword" if L >= 1.1 else "Saber" if cv else "Sword"
            GL, wd, span = float(rng.uniform(.15, .22)) + (.12 if L > 1.1 else 0), float(rng.uniform(.85, 1.2)), float(rng.uniform(.15, .30))
        elif fam == K_:
            L, cv, GL = float(rng.uniform(.85, 1.15)), float(rng.uniform(.035, .075)), float(rng.uniform(.24, .32))
        elif fam == RO:
            L, GL, span = float(rng.uniform(.85, 1.15)), float(rng.uniform(.12, .16)), float(rng.uniform(.18, .28))
        else:
            L, GL, span = float(rng.uniform(.18, .35)), float(rng.uniform(.09, .12)), float(rng.uniform(.09, .14))
        special = [set(), {str(rng.choice(["g", "o"]))}, {"g", "o"}, {"b", "g", "o", "h"}][rar]

        def fits(p):
            return p["largo_rango"][0] <= L <= p["largo_rango"][1]
        types = {ty} if any(p["cat"] == "hojas" and ty in p["tipos"] and p["rareza"] <= rar and fits(p) for p in P.values()) else {"Sword", "ShortSword"}
        b = pick("hojas", fam, "b" in special, lambda p: types & set(p["tipos"]) and fits(p))
        if fam == S_ and "un_filo" not in P[b]:
            cv = 0      # two-edged blades stay straight
        g, h, o = pick("guardas", fam, "g" in special), pick("punos", fam, "h" in special, lambda p: p["largo_rango"][0] <= GL / k <= p["largo_rango"][1]), pick("pomos", fam, "o" in special)
        T = sword(P, b, g, h, o, L, wd, cv, span, GL, float(rng.uniform(.92, 1.15)), k)
        out.append(((b, g, h, o), T, dict(rar=rar, rng=rng, katana=fam == K_)))
    return out


def shield_combos(P, seed=5):
    rng = np.random.default_rng(seed)
    out = []
    for kind, fr, rim, boss, fig, crest, strap, rar in (
            ("redondo", "madera", "metal", "umbo_bola", None, 0, "mango", 0), ("heater", "madera", "cuero", None, None, 0, "correas", 0), ("kite", "pintado", "cuero", "umbo_bola", None, 0, "correas", 1), ("rodela", "metal", "metal", "umbo_pincho", None, 0, "mango", 1),
            ("heater", "pintado", "metal", None, "Wolf", 0, "correas", 1), ("torre", "pintado", "metal", "umbo_pincho", None, 0, "mango", 1), ("kite", "pintado", "ancho", None, "Griffin", 0, "correas", 2), ("torre", "pintado", "ancho", None, "Eagle", 0, "correas", 2),
            ("heater", "pintado", "ancho", None, "Lion", 1, "correas", 3), ("redondo", "pintado", "ancho", "umbo_flor", None, 1, "mango", 3), ("kite", "pintado", "ancho", "umbo_flor", None, 1, "correas", 3)):
        s = float(rng.uniform(.88, 1.15))
        disc = kind in ("redondo", "rodela")
        T = shield(P, kind, fr, rim, boss, fig, bool(crest), strap, s, s if disc else s * float(rng.uniform(.94, 1.08)), float(rng.uniform(.025, .06)), .85 if kind == "rodela" else 1)
        out.append(((kind, fr, rim, boss or fig or ""), T, dict(rar=rar, rng=rng)))
    return out


def check_parts(T, parts, name):
    """Every part, and every shell of every part, must cross something else (0.2 mm)."""
    V = np.vstack(T.v)
    b = np.cumsum([0] + [len(v) for v in T.v])
    ok = True
    for nm, lo, hi in [("pieza", x, y) for x, y in zip(b, b[1:])] + T.shells:
        A, B = (BVHTree.FromPolygons(V.tolist(), [f for f in T.f if (lo <= f[0] < hi) == side]) for side in (True, False))
        d = 0 if A.overlap(B) else min(B.find_nearest(Vector(q))[3] for q in V[lo:hi])
        if d > .0002:
            print("  SUELTA", name, parts, nm, "%.2f mm" % (d * 1000), V[lo:hi].mean(0).round(3))
            ok = False
    return ok


# ------------------------------------------------------------------ export

def clean(M, name):
    """Object with only the slots it uses, in the order of SLOTS."""
    used = [s for s in SLOTS if s in {SLOT_OF[i] for i in M.fm}]
    Q = Mesh()
    Q.v, Q.f, Q.uv, Q.fm = M.v, M.f, M.uv, [used.index(SLOT_OF[i]) for i in M.fm]
    return Q.object(name, [bpy.data.materials.get(s) or bpy.data.materials.new(s) for s in used]), used


def unity_json(P, T4):
    """piezas.json: coordinates in Unity's axes (x, y up the blade, z; shields face -z)."""
    out = {"ejes": "x, y, z de Unity = x, z, y de Blender. Hoja en +y, guarda en y 0, mano debajo; escudo mira a -z. Metros.",
           "ranuras": SLOTS, "bajo_guarda": BAJO, "grosor_tabla": TH,
           "armado": {"escala_empunadura_k": {"Sword": 1.0, "Katana": 1.0, "Rapier": .88, "Dagger": .80},
                      "rampa": "r(v,a,b) = clamp01((v-a)/(b-a))",
                      "hoja": "y += r(y, estira) * (Length - largo); x *= ancho (0.85 a 1.2); si hay un_filo: x += Curve * (max(y,0)/Length)^2 * curva_signo (las de dos filos, rectas). Normales: en el tramo estirado ny /= factor; al curvar ny -= nx * dx/dy.",
                      "guarda": "si estira_x: x += signo(x) * r(|x|, estira_x) * (HeadSize/2/k - media_envergadura); si estira (ropera): y -= (1 - r(y, estira)) * (GripLength/k - puno_nominal); todo * k.",
                      "puno": "corto o largo segun largo_rango de GripLength/k; y -= (1 - r(y, estira)) * (GripLength/k - largo); (y - bajo_guarda) * k.",
                      "pomo": "vertices con y <= -0.004 * escala del pomo; todo * k; y -= bajo_guarda*k + GripLength.",
                      "mano": "centro en y = GripOf de WeaponModel (no cambia): la guarda esta en y 0 y el puno debajo.",
                      "escudo": "frente, dorso, borde, remates: (x*w, y*h) con w = Width/medidas[0], h = Length/medidas[1]. Umbo, figura: escala propia en x,y y luego y += centro*h. Asa de mano: x -= min(0.160, ancho/2 - 0.085); correa: 0.180 mas hacia +x que el asa; mango en x 0; las tres con y += centro*h. Al final todos los vertices: z += cx*x*x + cz*y*y, cx = Curve/(ancho/2)^2, cz = cx*curva_z. Normales: nx -= nz*2*cx*x, ny -= nz*2*cz*y.",
                      "rareza": "una pieza sirve desde su rareza minima hacia arriba. Comun: cualquiera. Poco comun: guarda o pomo de su rareza. Rara: guarda y pomo de la rareza mas alta disponible, hoja al azar hasta Rara. Epica: las cuatro. Legendario y Mitico reusan Epica con su metal y brillo."},
           "materiales": {}, "piezas": []}
    for n, p in P.items():
        V = verts(p)
        lo, hi = V.min(0), V.max(0)
        e = {"nombre": n, "archivo": p["cat"] + ".fbx", "categoria": p["cat"], "etiqueta": p["label"], "rareza_minima": p["rareza"], "triangulos": T4[n][0], "ranuras": T4[n][1],
             "min": [round(float(lo[i]), 4) for i in (0, 2, 1)], "max": [round(float(hi[i]), 4) for i in (0, 2, 1)]}
        for k, v in p.items():
            if k not in ("mesh", "cat", "label", "rareza"):
                e[k] = [round(float(v[i]), 4) for i in (0, 2, 1)] if k == "mano" else v
        Lg = p.get("largo", 0)
        e["union"] = {"hojas": {"guarda": [0, 0, 0], "punta": [0, Lg, 0]}, "guardas": {"hoja": [0, 0, 0], "puno": [0, -BAJO, 0]}, "punos": {"guarda": [0, 0, 0], "pomo": [0, -Lg, 0], "mano": [0, -Lg / 2, 0]},
                      "pomos": {"puno": [0, 0, 0]}, "escudos": {"tabla": [0, 0, TH if p.get("parte") in ("asa", "correa", "dorso") else 0]}}[p["cat"]]
        out["piezas"].append(e)
    for k, s in slot_settings().items():
        maps = {q: os.path.basename(f) for q, f in s["maps"].items()}
        if k.startswith("pintura_"):
            maps.update(ms="armas_k_pintura_ms.png", nor="armas_k_pintura_nor.png")
        out["materiales"][k] = {"mapas": maps, "tiling": round(s["rep"], 3), "normal": s["nor"], "metallic": s["metal"], "tenir": not k.startswith("pintura")}
    out["materiales"]["gema"] = {"color": "elemento o semilla", "metallic": 0, "smoothness": .78, "emision": .6}
    out["notas"] = ["cuero2 usa el mapa de cuero con otro tinte (cordel, segunda correa, almohadilla, piel de raya).", "ranura madera: mapas 'madera' (Comun, Poco comun) o 'roble' (Rara y mas).",
                    "pintura y pintura2 son los cuarteles alternos del campo: el mismo color en las dos = liso.", "ms lleva metal en RGB (1 en los metales) y suavidad en A; multiplicar por 'metallic'."]
    with open(os.path.join(UNITY, "piezas.json"), "w", encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=1)


def export(P):
    os.makedirs(os.path.join(UNITY, "texturas"), exist_ok=True)
    T4, cats = {}, {}
    for n, p in P.items():
        ob, used = clean(p["mesh"], n)
        ob.data.transform(Matrix.Rotation(math.pi, 4, "Z"))     # so that Unity's x, y, z are Blender's x, z, y
        ob.data.calc_loop_triangles()
        T4[n] = (len(ob.data.loop_triangles), used)
        cats.setdefault(p["cat"], []).append(ob)
    for c, obs in cats.items():
        for o in bpy.context.scene.objects:
            o.select_set(o in obs)
        bpy.ops.export_scene.fbx(filepath=os.path.join(UNITY, c + ".fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                                 axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_mesh_modifiers=True, use_tspace=False, add_leaf_bones=False, bake_anim=False, use_custom_props=False, path_mode="STRIP", use_metadata=False)
        print("FBX %s: %d piezas, %d triangulos (%d a %d)" % (c, len(obs), sum(T4[o.name][0] for o in obs), min(T4[o.name][0] for o in obs), max(T4[o.name][0] for o in obs)))
    unity_json(P, T4)
    for k, s in slot_settings().items():
        for q, f in s["maps"].items():
            name = os.path.basename(f)
            if k.startswith("pintura_") and q != "base":
                if k != "pintura_rojo":
                    continue
                name = "armas_k_pintura_%s.png" % q
            shutil.copyfile(f, os.path.join(UNITY, "texturas", name))
    for obs in cats.values():
        for o in obs:
            bpy.data.objects.remove(o)


# ------------------------------------------------------------------ sheets

class Sheet:
    """Objects laid on a plane seen by a camera square to it (so labels are linear); writes the picture and the labels' places."""
    def __init__(self, name, width, height, px):
        self.name, self.w, self.h, self.px, self.labels, self.obs = name, width, height, px, [], []

    def add(self, M, mats, x, z, label="", az=22, scale=1.0, lz=0, el=0, rar=0):
        ob = M.object(self.name, mats)
        ob.matrix_world = Matrix.Translation((x, 0, z)) @ Matrix.Scale(scale, 4) @ Matrix.Rotation(math.radians(el), 4, "X") @ Matrix.Rotation(math.radians(az), 4, "Z")
        self.obs.append(ob)
        if label:
            self.labels.append((x / self.w, 1 - lz / self.h, label, rar))

    def shoot(self):
        sc = bpy.context.scene
        cam = sc.camera
        cam.data.type, cam.data.lens = "PERSP", 36 * 1.5      # the near camera sweeps the reflections along the metal
        c = np.array((self.w / 2, 0, self.h / 2))
        cam.location, cam.rotation_euler = (c[0], -1.5 * max(self.w, self.h), c[2]), (math.pi / 2, 0, 0)
        sc.render.resolution_x, sc.render.resolution_y = self.px, round(self.px * self.h / self.w)
        k = max(self.w, self.h) / 2.2
        for n, off, e, size in (("principal", (-2.4, -1.5, 1.6), 70, .6), ("borde", (2.2, .7, 1.0), 120, .6)):
            o = bpy.data.objects[n]
            o.location = c + np.array(off) * k
            o.rotation_euler = (-Vector(off)).to_track_quat("-Z", "Y").to_euler()
            o.data.energy, o.data.size = e * k * k, size * k
        sc.render.filepath = os.path.join(ak.TILES, "kp_%s.png" % self.name)
        bpy.ops.render.render(write_still=True)
        with open(os.path.join(ak.TILES, "kp_%s.json" % self.name), "w", encoding="utf-8") as fh:
            json.dump(self.labels, fh, ensure_ascii=False)
        for o in self.obs:
            bpy.data.objects.remove(o)


def sheets(P, which, px):
    def want(n):
        return not which or any(n.startswith(w) for w in which)
    rar = {n: p["rareza"] for n, p in P.items()}
    if want("hojas"):
        B = [n for n in P if P[n]["cat"] == "hojas"]
        s = Sheet("hojas", .145 * len(B) + .05, 1.36, px)
        for i, n in enumerate(B):
            M, V = Mesh(), verts(P[n])
            if n in ONE_EDGE:
                V[:, 0] -= (.05 if "katana" in n else .09) * (np.maximum(V[:, 2], 0) / P[n]["largo"]) ** 2
            put(M, P[n], V)
            s.add(M, look(rar[n]), .10 + .145 * i, .10, P[n]["label"], 18, lz=.07 - .03 * (i % 2), rar=rar[n])
        s.shoot()
        s = Sheet("hojas2", 2.08, .80, px)        # bases close up
        for i, n in enumerate(("hoja_ancha", "hoja_hoja", "hoja_dientes", "hoja_flamigera", "hoja_runas", "hoja_vaciada", "katana_hi")):
            s.add(P[n]["mesh"], look(rar[n]), .17 + .29 * i, .07, P[n]["label"], 16, lz=.05, rar=rar[n], scale=1.9)
        s.shoot()
    if want("guardas"):
        G, H, O = ([n for n in P if P[n]["cat"] == c and not n.endswith("largo")] for c in ("guardas", "punos", "pomos"))
        s = Sheet("guardas", 2.24, 1.96, px)
        for i, n in enumerate(G):
            j, q = divmod(i, 5)
            s.add(P[n]["mesh"], look(rar[n]), .24 + .44 * q, 1.82 - .36 * j, P[n]["label"], 20, lz=1.70 - .36 * j + .25 * (P[n]["familias"] == [RO]), el=60 if "tsuba" in n or "rondel" in n else 10, rar=rar[n], scale=2.2 if "tsuba" in n or "rondel" in n else 1.25 if P[n]["familias"] == [RO] else 1.65)
        for i, n in enumerate(H):
            s.add(P[n]["mesh"], look(rar[n], katana=n == "tsuka"), .18 + .30 * i, .86, P[n]["label"], 25, lz=.55, rar=rar[n], scale=2.2 if n != "tsuka" else 1.05)
        for i, n in enumerate(O):
            s.add(P[n]["mesh"], look(rar[n]), .14 + .245 * i, .40, P[n]["label"], 28, lz=.10, rar=rar[n], scale=3.6)
        s.shoot()
        s = Sheet("guardas2", 2.24, .78, px)        # whole hilts close up
        for i, (b, g, h, o, k, r) in enumerate((("hoja_ancha", "guarda_recta", "puno_cuero_corto", "pomo_nuez", 1, 0), ("hoja_falchion", "guarda_pajarita", "puno_remaches_corto", "pomo_trilobulado", 1, 1), ("katana_hi", "tsuba_calada", "tsuka", "kashira", 1, 2),
                                                ("hoja_dientes", "guarda_escudete", "puno_alambre_corto", "pomo_luna", 1, 2), ("hoja_ropera", "guarda_lazos", "puno_cordel_corto", "pomo_disco", .88, 0), ("hoja_runas", "guarda_alas", "puno_gema_corto", "pomo_garra", 1, 3))):
            s.add(sword(P, b, g, h, o, span=.20, grip_len=.16 if h != "tsuka" else None, k=k), look(r, katana=h == "tsuka"), .20 + .37 * i, .44, "", 24, scale=1.6)
        s.shoot()
    if want("escudos"):
        s = Sheet("escudos", 4.5, 5.75, px)

        def one(k, front, rim, size=1, **kw):
            return shield(P, k, front, rim, size=.8 if k == "rodela" else size, **kw)
        z = 5.05
        for r, title, kw in ((0, "tabla y borde de cuero", dict(front="madera", rim="cuero", boss="umbo_bola", strap="mango")), (1, "pintado y borde de metal", dict(front="pintado", rim="metal")),
                             (3, "cuartelado, borde ancho y remates", dict(front="pintado", rim="ancho", boss="umbo_flor", crest=True))):
            for x, k, p in zip((.46, 1.28, 2.00, 2.83, 3.82), OUTLINES, PAINTS):
                s.add(one(k, **kw), look(r, paint=p, paint2=p if r < 3 else ("crema" if p != "crema" else "rojo")), x, z, "%s%s" % (k.capitalize(), ": " + title if k == "redondo" else ""), -18, lz=z - .60, rar=r)
            z -= 1.28
        s.add(one("heater", "pintado", "metal"), look(1), .46, z + .10, "Dorso: asa y correa", 160, lz=z - .42, rar=1)
        s.add(one("redondo", "madera", "cuero", strap="mango"), look(0), 1.20, z + .10, "Dorso: mango", 160, lz=z - .42)
        s.add(one("rodela", "metal", "metal", boss="umbo_pincho", strap="mango"), look(1), 1.82, z + .10, "Rodela de metal", -28, lz=z - .42, rar=1)
        for i, n in enumerate(("umbo_bola", "umbo_pincho", "umbo_flor")):
            s.add(P[n]["mesh"], look(rar[n]), 2.42 + .46 * i, z + .10, P[n]["label"], -35, lz=z - .42, scale=2, rar=rar[n])
        s.add(P["correa_brazo"]["mesh"], look(1), 3.82, z + .10, "Correa y almohadilla", 150, lz=z - .42, scale=2, rar=1)
        for i, (g, lb) in enumerate(FIGURES.items()):
            s.add(P["figura_" + g]["mesh"], look(2), .22 + .37 * i, .30, lb, -15, lz=.09, scale=1.1, rar=1)
        s.shoot()
    if want("combinaciones"):
        s = Sheet("combinaciones", 4.5, 4 * 1.80 + 1.5, px)
        for r, name in enumerate(("Común (hierro)", "Poco común (acero)", "Rara (mitril)", "Épica (oricalco)")):
            for i, (parts, T, kw) in enumerate(combos(P, 16, r, 20 + r)):
                s.add(T, look(**kw), .16 + .278 * i, s.h - 1.42 - 1.80 * r, az=20)
            s.labels.append((.012, (1.80 * r + .02) / s.h, name, r))
        for i, (parts, T, kw) in enumerate(shield_combos(P)):
            s.add(T, look(**kw), .36 + .370 * i, .48 + .62 * (i % 2), az=-20, scale=.62)
        s.labels.append((.012, 1 - 1.48 / s.h, "Escudos", 0))
        s.shoot()


def main(args):
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 1600)
    only = next((a[5:] for a in args if a.startswith("solo=")), "")
    os.makedirs(ak.TILES, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    P = library(only)
    ok = True
    for n, p in P.items():
        if p.get("parte") not in ("frente", "dorso", "remates", "correa") and len(p["mesh"].shells) > 1:      # boards and crests hold together only once assembled
            ok &= p["mesh"].check(n)
        print("PIEZA %s: %d tri%s" % (n, tris(p["mesh"]), "  FUERA DE RANGO" if tris(p["mesh"]) > 2500 else ""))
    if not only:
        big = bs = 0
        for r in range(4):
            for parts, T, _ in combos(P, 24, r, 100 + r):
                ok &= check_parts(T, parts, "espada")
                big = max(big, tris(T))
        for seed in (9, 10):
            for parts, T, _ in shield_combos(P, seed):
                ok &= check_parts(T, parts, "escudo")
                bs = max(bs, tris(T))
        print("COMBINACIONES: espada mayor %d tri, escudo mayor %d tri, contacto %s" % (big, bs, "bien" if ok else "FALLA"))
    if "fbx" in args:
        export(P)
    if "nofoto" not in args:
        ak.stage()
        bpy.context.scene.cycles.samples = 64
        sheets(P, which, px)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
