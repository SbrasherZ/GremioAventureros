"""Archmage, the male mage's Rare (author 2026-11-27: the plain cassock «es muy simplón para ser una armadura rara»;
he picked «Archimago», asked for it «más épico» with references, and approved the sketch: «así, a Blender»). The Common
male tunic's base cloth (tela_base: fit, drape, keys) in spider silk, the Rare fibre: a midnight-blue overcoat open
from the chest over a crimson lining (the inner tunic on the sheets: civil clothes painted crimson), tails longer at
the back with a pointed hem, gold rune lapels, a cream tabard down the front with a medallion seal, a high collar
rising in two points behind the head with a gem in front, a two-lame capelet over the shoulders, hanging sleeves
running to a point, a band and the chained book. No fan service. The floating rune circle is a Unity effect.

    blender --background --factory-startup --python sotana_mago.py -- [seed N] [quick nosheet nomeasure save]
    blender --background --factory-startup --python sotana_mago.py -- variantes [seeds...]
"""
import itertools
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import numpy as np  # noqa: E402

import abrigo_mago as am  # noqa: E402
import adornos  # noqa: E402
import tunica_maga as tm  # noqa: E402
import vestido_maga as vm  # noqa: E402

tb = tm.tb
pp = tb.pp

ROBES_M = [(0.06, 0.08, 0.20), (0.05, 0.05, 0.07), (0.16, 0.06, 0.20), (0.04, 0.12, 0.16)]
LININGS_M = [(0.36, 0.06, 0.10), (0.55, 0.42, 0.14), (0.10, 0.24, 0.30)]
TABARDS = [(0.86, 0.80, 0.66), (0.80, 0.80, 0.84)]
GOLD = (0.80, 0.66, 0.36)

OPEN_TOP = 0.93                  # humano_f heights x ZK: closed down under the belt (z=0.95), opening below it over the trousers
OPEN = dict(w0=0.03, spread=0.12)
HEM_FRONT = 0.34                 # the front hem this high (humano_f): the tails hang longer behind
HEM_POINTS = (10, 0.07)          # points round the hem, m deep
SLEEVE_POINT = (0.08, 2.0)       # hanging sleeves: subtle point that keeps the hand and fingers clear for staves/wands
TABARD = dict(xs=(0.0,), w=0.062, top=1.40, bottom=0.62, point=0.09)
# to mid-thigh, on the hips' weights: to the hem it hung over the opening and each thigh dragged it across the stride
SEAL = dict(z=1.22, r=0.038, h=0.006, gem=0.014, out=0.006, bar=0.006)     # the tabard's medallion (adornos.clasp)
GEM = dict(z=1.41, r=0.016, h=0.005, gem=0.010, out=0.004, bar=0.004)      # the collar's gem
COLLAR_UP = dict(span=1.9, h=(0.05, 0.17), peak=0.95, width=0.32, flare=0.07, gap=0.010, t=0.004, n=48, rows=10,
                 head=0.115)
# collar: +-span rad round the back of the neck, height from h[0] to h[1] at the two points +-peak off the back centre
# (gaussian width rad), leaning out flare m at the top and never closer than `head` m to the neck axis up there (at the
# neck's radius the points went 49 mm into the head)
PAULDRON = dict(start=0.45, reach=0.10, span=1.15, tiers=((0.0, 0.62), (0.5, 1.0)), gap=0.009, step=0.007,
                flare=0.012, round=0.35, t=0.004, rim=0.0045, nu=25, nv=13, k=4, smooth=3)
# pauldrons (author 2026-11-27: shoulders belong to the chest piece; Rare a moderate pair): two lames laid on the
# robe's own shoulder, from `start` of the way from the Shoulder bone to the UpperArm head out to `reach` m down the
# arm, +-span rad round it from the top; the top lame over the lower one by `step` m, each lower edge lifted `flare` m
# and rounded (its sides `round` shorter than its middle); own darker slot (same cloth as the robe they read as boxes).
# Tried before: capelet lames (puffed the shoulders, jagged rims) and rigid spherical caps (twisted with the arm's
# share of the weights, with none the raised arm went 31 mm in, and the cloth came through them). Laid on the cloth
# and weighted like it, they bend with the shoulder
WAISTS_M = ("hebilla", "doble", "anudada")
BASE_COMBO = (0, "hebilla", True)


def _combos():
    """robe colour, waist, book."""
    return list(itertools.product(range(len(ROBES_M)), WAISTS_M, (True, False)))


def _order():
    if not hasattr(_order, "o"):
        allc = _combos()
        assert len(set(allc)) == len(allc) and BASE_COMBO in allc
        random.Random(20261127).shuffle(allc)
        allc.remove(BASE_COMBO)
        _order.o = [BASE_COMBO] + allc
    return _order.o


def seeds(male=True):
    return len(_order())


def variant(seed):
    o = _order()
    seed %= len(o)
    robe, waist, has_book = o[seed]
    rc = random.Random(seed)
    if seed == 0:
        rc.choice = lambda seq: seq[0]
    st = dict(tm.BASE, **tm.MALE)
    st.update(fabric=vm.SPIDER, mat="decor_archimago_seda_arana", colour=ROBES_M[robe],
              sleeve={**tm.BASE["sleeve"], **tm.MALE_SLEEVE, "length": 0.22, "point": SLEEVE_POINT, "free": 1.0},
              hem_z=tm.MALE_LENGTHS[1],
              hem_front=HEM_FRONT * tb.NECK_M / tb.NECK_F, hem_points=HEM_POINTS, slit_z=-1.0)
    deco = dict(waist=waist, book=has_book, lining=rc.choice(LININGS_M), tabard=rc.choice(TABARDS), trim_colour=GOLD,
                sash_colour=rc.choice(vm.BOWS_R), rune_ground=tuple(0.6 * c for c in st["colour"]))
    return st, deco


def _quads(o, n, rows, flip):
    F = []
    for j in range(rows - 1):
        for i in range(n - 1):
            a, b = o + j * n + i, o + (j + 1) * n + i
            F.append((a, b, b + 1, a + 1) if flip else (a, a + 1, b + 1, b))
    return F


def collar_geometry(Q, nf):
    """Two layers rising from the collar top round the back of the neck to two points behind the head."""
    c = COLLAR_UP
    P = Q[:nf]
    top = P[np.abs(P[:, 0]) < 0.06, 2].max()
    ts = math.pi + np.linspace(-c["span"], c["span"], c["n"])       # 0 = front (adornos' angle)
    R = adornos._section(Q, top - 0.01, ts, xmax=0.09) + c["gap"]
    d = np.abs(ts - math.pi)
    end = np.clip((c["span"] - d) / 0.4, 0.0, 1.0)                  # down to nothing at the front ends
    H = (c["h"][0] + (c["h"][1] - c["h"][0]) * np.exp(-((d - c["peak"]) / c["width"]) ** 2)) * end
    ax = np.array(pp.AXIS)
    n, rows = c["n"], c["rows"] + 1
    V = []
    for layer in (0.0, c["t"]):
        for j in range(rows):
            f = j / c["rows"]
            r = np.maximum(R + c["flare"] * f ** 0.7, c["head"] * f ** 0.5 + R * (1 - f ** 0.5)) + layer
            V.append(np.c_[ax[0] + r * np.sin(ts), ax[1] - r * np.cos(ts), top - 0.018 + H * f])
    F = _quads(0, n, rows, False) + _quads(n * rows, n, rows, True)
    for i in range(n - 1):            # the top closed: a stiff double layer
        a, b = (rows - 1) * n + i, n * rows + (rows - 1) * n + i
        F.append((a, a + 1, b + 1, b))
    return np.vstack(V), F


def collar_rim(Q, nf):
    """The gold rim along the collar's top edge."""
    V, _ = collar_geometry(Q, nf)
    c = COLLAR_UP
    edge = V[c["rows"] * c["n"]:(c["rows"] + 1) * c["n"]]
    ax = np.array(pp.AXIS)
    out = np.c_[edge[:, 0] - ax[0], edge[:, 1] - ax[1], np.zeros(len(edge))]
    out /= np.linalg.norm(out, axis=1)[:, None]
    return adornos._tube(edge + out * 0.002, 0.003, 8, out), adornos._tube_faces(len(edge), 8, False, 0)


def pauldron_stencils(ob, rig, nk):
    """Per side, a grid (nv x nu) of points on the cloth's shoulder, found by rays out from the shoulder line in the
    basis and kept as fixed inverse-distance stencils of the cloth's vertices (each shape key rebuilds it from its own
    cloth), plus the sign that turns the grid's normals out."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    c = PAULDRON
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    tree = BVHTree.FromPolygons(P[:nk].tolist(), [p.vertices[:] for p in ob.data.polygons if max(p.vertices) < nk])
    kd = adornos._tree(P[:nk])
    out = []
    for side in ("Left", "Right"):
        head = lambda b: np.array(rig.matrix_world @ rig.data.bones[side + b].head_local)
        sh, a, el = head("Shoulder"), head("UpperArm"), head("LowerArm")
        s0 = sh + c["start"] * (a - sh)
        s1 = a + c["reach"] * (el - a) / np.linalg.norm(el - a)
        d = (s1 - s0) / np.linalg.norm(s1 - s0)
        up = np.array([0.0, 0.0, 1.0]) - d[2] * d
        up /= np.linalg.norm(up)
        fr = np.cross(d, up)
        fr *= -np.sign(fr[1])                       # front is -y
        idx = np.zeros((c["nv"], c["nu"], c["k"]), int)
        w = np.zeros((c["nv"], c["nu"], c["k"]))
        G, R = np.zeros((c["nv"], c["nu"], 3)), np.zeros((c["nv"], c["nu"], 3))
        for j, v in enumerate(np.linspace(0.0, 1.0, c["nv"])):
            for i, th in enumerate(np.linspace(-c["span"], c["span"], c["nu"])):
                R[j, i] = math.cos(th) * up + math.sin(th) * fr
                hit = tree.ray_cast(Vector(s0 + v * (s1 - s0)), Vector(R[j, i]))[0]
                assert hit is not None, "pauldron ray missed the cloth (%s, v %.2f, th %.2f)" % (side, v, th)
                near = kd.find_n(hit, c["k"])
                idx[j, i] = [n[1] for n in near]
                inv = 1.0 / (np.array([n[2] for n in near]) + 1e-4)
                w[j, i] = inv / inv.sum()
        G = np.einsum("vuk,vukc->vuc", w, P[idx])
        sgn = np.sign(np.sum(np.cross(np.gradient(G, axis=1), np.gradient(G, axis=0)) * R))
        out.append((idx, w, sgn))
    return out


def pauldron_geometry(Q, st, rim=False):
    """The two lames per shoulder, offset out of the cloth with a thickness (or, rim=True, the gold tubes down their
    sides and along their lower edges)."""
    c = PAULDRON
    V, F = [], []
    for idx, w, sgn in st:
        G = np.einsum("vuk,vukc->vuc", w, Q[idx])
        for _ in range(c["smooth"]):     # the cloth's drape folds read as dents in a stiff lame
            G[1:-1, 1:-1] = (4 * G[1:-1, 1:-1] + G[:-2, 1:-1] + G[2:, 1:-1] + G[1:-1, :-2] + G[1:-1, 2:]) / 8
        N = sgn * np.cross(np.gradient(G, axis=1), np.gradient(G, axis=0))
        N /= np.maximum(np.linalg.norm(N, axis=2), 1e-9)[:, :, None]
        for k, (v0, v1) in enumerate(c["tiers"]):
            m = round((v1 - v0) * (c["nv"] - 1)) + 1
            f = np.linspace(0.0, 1.0, m)[:, None]
            u = np.linspace(-1.0, 1.0, c["nu"])[None, :]
            r = (v0 + (v1 - v0) * (1 - c["round"] * u ** 2) * f) * (c["nv"] - 1)   # lower edge an arc, not a box
            i0 = np.minimum(np.floor(r).astype(int), c["nv"] - 2)
            t, cols = (r - i0)[:, :, None], np.arange(c["nu"])[None, :]
            G1 = G[i0, cols] * (1 - t) + G[i0 + 1, cols] * t
            M = N[i0, cols] * (1 - t) + N[i0 + 1, cols] * t
            M /= np.linalg.norm(M, axis=2)[:, :, None]
            S = G1 + M * (c["gap"] + (len(c["tiers"]) - 1 - k) * c["step"] + c["flare"] * f[:, :, None] ** 2)
            off = sum(len(x) for x in V)
            if rim:
                path = np.vstack([S[:, 0], S[-1, 1:], S[-2::-1, -1]])
                o = np.vstack([M[:, 0], M[-1, 1:], M[-2::-1, -1]])
                V.append(adornos._tube(path + o * 0.001, c["rim"], 8, o))
                F += adornos._tube_faces(len(path), 8, False, off)
                continue
            W, Fs, _ = adornos._thicken(S.reshape(-1, 3), c["nu"], m, c["t"])
            V.append(W)
            F += [tuple(off + q for q in f_) for f_ in Fs]
    return np.vstack(V), F


def outward(ob):
    """The cloth's faces turned out if most face in (they came out 15387 in, 1279 out: the lining showed outside)."""
    import bmesh
    me = ob.data
    nk = ob["n_falda"]
    ax = np.array(pp.AXIS)
    bm = bmesh.new()
    bm.from_mesh(me)
    cloth = [f for f in bm.faces if max(v.index for v in f.verts) < nk]
    inward = 0
    for f in cloth:
        c = f.calc_center_median()
        inward += f.normal.x * (c.x - ax[0]) + f.normal.y * (c.y - ax[1]) < 0
    if inward > len(cloth) / 2:
        bmesh.ops.reverse_faces(bm, faces=cloth)
        bm.to_mesh(me)
        me.update()
    bm.free()
    print("tela hacia afuera: %d de %d caras estaban adentro" % (inward, len(cloth)))


def _piece(ob, name, geo, mat):
    n = len(geo(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]))[0])
    adornos._child(ob, ob.name + "_" + name, geo, lambda V: adornos._weights_near(ob, V), np.zeros(n), mat)


def medallion_geometry(Q, rim_only):
    """The seal on the tabard's face (adornos.clasp hung it on the overcoat's edges, through the tabard): a gold disc
    with a raised rim, or (rim_only False) the gem dome on it."""
    s = SEAL
    B = adornos.band_geometry(Q, TABARD)[0]
    near = B[np.abs(B[:, 2] - s["z"] * tb.ZK) < 0.02]          # the band's columns: its edges, none at x 0
    c = np.array([0.0, near[:, 1].min() - 0.004, s["z"] * tb.ZK])
    phi = np.linspace(0, 2 * math.pi, 32, endpoint=False)
    ring = lambda r, y: np.c_[c[0] + r * np.cos(phi), np.full(32, c[1] + y), c[2] + r * np.sin(phi)]
    if rim_only:
        V = np.vstack([ring(s["r"], 0.0), ring(s["r"], -s["h"]), c + [0, -s["h"], 0], c])
        F = [(i, (i + 1) % 32, 32 + (i + 1) % 32, 32 + i) for i in range(32)]
        F += [(32 + i, 32 + (i + 1) % 32, 64) for i in range(32)] + [(i, 65, (i + 1) % 32) for i in range(32)]
        out = np.c_[np.cos(phi), np.zeros(32), np.sin(phi)]
        T = adornos._tube(np.vstack([ring(s["r"], -s["h"]), ring(s["r"], -s["h"])[:1]]), s["bar"] / 2, 8,
                          np.vstack([out, out[:1]]))
        return np.vstack([V, T]), F + adornos._tube_faces(33, 8, False, len(V))
    g = s["gem"]
    rows = [ring(g * math.cos(a), -s["h"] - g * math.sin(a)) for a in np.linspace(0, 1.3, 5)]
    V = np.vstack(rows + [c + [0, -s["h"] - g, 0]])
    F = [(k * 32 + i, k * 32 + (i + 1) % 32, (k + 1) * 32 + (i + 1) % 32, (k + 1) * 32 + i)
         for k in range(4) for i in range(32)] + [(4 * 32 + i, 4 * 32 + (i + 1) % 32, 160) for i in range(32)]
    return V, F


def _clasp(ob, dims, colour):
    keep = dict(adornos.CLASP)
    adornos.CLASP.update(dims)
    try:
        adornos.clasp(ob, colour)
    finally:
        adornos.CLASP.clear()
        adornos.CLASP.update(keep)


def decorate(deco, seed=0):
    def post(body, rig, ob):
        adornos.wrinkle(ob.data.materials[0])
        P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
        nf, nk = ob["n_cuerpo"], ob["n_falda"]
        skirt_top = P[nf:nk, 2].max()
        top = OPEN_TOP * tb.ZK
        adornos.open_front(ob, OPEN["w0"], OPEN["spread"], top)
        adornos.thread_mat(ob, deco["trim_colour"])
        # the tabard in brocade (plain dyed linen read flat): its slot made before the band asks for it
        pp.pbr_mat(ob.data.materials[0].name + "_tabardo", dict(
            adornos.at.DECOR_BORDE, col=deco["tabard"], emit=0.0,
            **dict(adornos.TRIM_FABRIC, src="quatrefoil_jacquard_fabric", rep=5.0, mix=0.55, nor=1.8)))
        adornos.trim(ob, ("ruedo", "puno"), deco["trim_colour"])
        vm.rune_hem(ob, deco["rune_ground"], deco["trim_colour"])
        if top > skirt_top - 0.02:
            adornos.lapels(ob, OPEN["w0"], OPEN["spread"], top, skirt_top - 0.02, deco["lining"], deco["trim_colour"])
        Pt = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
        adornos._child(ob, ob.name + "_tabardo", lambda Q: adornos.band_geometry(Q, TABARD),
                       # the hips' weights only under the belt (all hips, its chest part stayed behind in guard)
                       lambda V: adornos._weights_near(ob, V, share=tb.smoothstep(1.0 * tb.ZK, 0.85 * tb.ZK, V[:, 2])),
                       # free under the belt (Unity Cloth): fixed, the thighs went through it walking (17.6 mm)
                       tb.smoothstep(1.0 * tb.ZK, 0.85 * tb.ZK, adornos.band_geometry(Pt, TABARD)[0][:, 2]),
                       adornos.trim_mat(ob, deco["tabard"], "tabardo"))
        nf, nk = ob["n_cuerpo"], ob["n_falda"]
        gold = adornos.trim_mat(ob, deco["trim_colour"])
        # shortcut: collar and lames are rigid children weighted from the cloth near them; Unity may need them stiffer.
        # Measured on the cloth only (Q[:nk]): the pieces joined before them moved the collar top key by key
        _piece(ob, "cuello", lambda Q: collar_geometry(Q[:nk], nf), ob.data.materials[0])
        _piece(ob, "cuello_borde", lambda Q: collar_rim(Q[:nk], nf), gold)
        st = pauldron_stencils(ob, rig, nk)     # after the cuts; weighted like the cloth under each vertex
        for part, rim, mat in (("hombreras", False, adornos.trim_mat(ob, deco["rune_ground"], "hombreras")),
                               ("hombreras_borde", True, gold)):
            n = len(pauldron_geometry(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]), st, rim)[0])
            adornos._child(ob, ob.name + "_" + part, lambda Q, r=rim: pauldron_geometry(Q, st, r),
                           lambda V: adornos._weights_near(ob, V), np.zeros(n), mat)
        vm.WAIST_Z[:] = vm.WAIST[deco["waist"]]
        adornos.waist(ob, deco["waist"], deco["sash_colour"], deco["trim_colour"])
        if deco["book"]:
            vm.book(ob)
        Pm = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
        for part, rim_only, mat in (("medallon", True, adornos.metal_mat(ob, GOLD, "medallon")),
                                    ("medallon_gema", False, adornos.trim_mat(ob, deco["lining"], "gema"))):
            n = len(medallion_geometry(Pm, rim_only)[0])
            adornos._child(ob, ob.name + "_" + part, lambda Q, r=rim_only: medallion_geometry(Q, r),
                           lambda V: adornos._weights_near(ob, V), np.zeros(n), mat)
        _clasp(ob, GEM, (0.23, 0.65, 0.78))
        outward(ob)
        adornos.fill_uvs(ob)
        adornos.lining(ob, deco["lining"])
        ob["semilla"], ob["variantes"] = seed % seeds(), seeds()
        ob["colores"] = ",".join(m.name for m in ob.data.materials)
        ob["rareza"] = "Raro"
        ob["familia"] = "archimago"
    return post


def setup(seed, male=True):
    tb.use_male()
    st, deco = variant(seed)
    tb.NAME = "sotana_mago_m" + ("_v%d" % seed if seed else "")
    tb.SHEET = os.path.join(tb.pg.GAL, tb.NAME + ".png")
    tb.TILES = os.path.join(tb.ap.OUT, "_tiles_" + tb.NAME)
    tb.FRAME = (0.86 * tb.ZK, 1.78 * tb.ZK)
    tb.RARITY = "Raro"
    tb.ST = st
    tb.POST = decorate(deco, seed)
    print("archimago %d/%d: %s" % (seed % seeds(), seeds(), {k: deco[k] for k in ("waist", "book")}))
    return st, deco


def sheet_prep(body):
    """Sheets: the inner tunic is painted crimson (civil top and trousers), hair."""
    am.CIVIL = dict(top=LININGS_M[0], bottom=LININGS_M[0])
    am.sheet_prep(body)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "variantes" in args:
        sys.stdout.reconfigure(line_buffering=True)
        tm.variants([int(a) for a in args if a.isdigit()] or [0], male=True, name="sotana_mago_variantes.png",
                    setup_fn=setup, prep=sheet_prep, tag="sotana")
    else:
        setup(int(args[args.index("seed") + 1]) if "seed" in args else 0)
        post = tb.POST
        tb.POST = lambda body, rig, ob: (post(body, rig, ob), sheet_prep(body))
        tb.main(args)
