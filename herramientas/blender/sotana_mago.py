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

OPEN_TOP = 1.20                  # humano_f heights x ZK: the overcoat opens under the chest
OPEN = dict(w0=0.03, spread=0.12)
HEM_FRONT = 0.34                 # the front hem this high (humano_f): the tails hang longer behind
HEM_POINTS = (10, 0.07)          # points round the hem, m deep
SLEEVE_POINT = (0.18, 2.0)       # hanging sleeves: the underside runs on this many m, sharpness (tela_base.bell)
TABARD = dict(xs=(0.0,), w=0.062, top=1.40, bottom=0.62, point=0.09)
# to mid-thigh, on the hips' weights: to the hem it hung over the opening and each thigh dragged it across the stride
SEAL = dict(z=1.22, r=0.038, h=0.006, gem=0.014, out=0.006, bar=0.006)     # the tabard's medallion (adornos.clasp)
GEM = dict(z=1.41, r=0.016, h=0.005, gem=0.010, out=0.004, bar=0.004)      # the collar's gem
COLLAR_UP = dict(span=1.9, h=(0.05, 0.17), peak=0.95, width=0.32, flare=0.07, gap=0.010, t=0.004, n=48, rows=10,
                 head=0.115)
# collar: +-span rad round the back of the neck, height from h[0] to h[1] at the two points +-peak off the back centre
# (gaussian width rad), leaning out flare m at the top and never closer than `head` m to the neck axis up there (at the
# neck's radius the points went 49 mm into the head)
PAULDRON = dict(r=0.072, sink=0.055, tilt=0.6, tiers=((0.0, 1.05), (0.95, 1.45)), grow=0.012, inner=0.55,
                n=36, rows=8, t=0.004, rim=0.0045, stud=0.012)
# pauldrons (author 2026-11-27: shoulders belong to the chest piece; Rare a moderate pair): a cap over each shoulder,
# centred `sink` m under the cloth's shoulder top, radius r, axis tilted `tilt` rad out; tiers in polar angle (rad),
# each `grow` m wider than the one above; on the neck side the cap stops at `inner` of its reach (it hit the collar).
# Two capelet lames tried first: they puffed the shoulders up and their rims read as jagged brackets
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
              sleeve=dict(tm.BASE["sleeve"], **tm.MALE_SLEEVE, point=SLEEVE_POINT), hem_z=tm.MALE_LENGTHS[1],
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
            V.append(np.c_[ax[0] + r * np.sin(ts), ax[1] - r * np.cos(ts), top - 0.012 + H * f])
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


def _shoulder_tops(Q, nf):
    """Index of the cloth vertex on top of each shoulder (basis): the highest within the shoulder's x band."""
    out = []
    for side in (-1.0, 1.0):
        band = np.where((side * Q[:nf, 0] > 0.13 * tb.ZK) & (side * Q[:nf, 0] < 0.17 * tb.ZK))[0]
        out.append(int(band[np.argmax(Q[band, 2])]))
    return out


def pauldron_geometry(Q, tops, rim=False):
    """Two-tier caps over the shoulders (or, rim=True, the gold tubes round each tier's edge and a stud on top)."""
    c = PAULDRON
    V, F = [], []
    for side, i in zip((-1.0, 1.0), tops):
        C = Q[i] - np.array([0.0, 0.0, c["sink"]])
        axis = np.array([side * math.sin(c["tilt"]), 0.0, math.cos(c["tilt"])])
        e1 = np.cross(axis, [0.0, 1.0, 0.0])
        e1 /= np.linalg.norm(e1)
        e2 = np.cross(axis, e1)
        phi = np.linspace(0, 2 * math.pi, c["n"], endpoint=False)
        reach = 1 - (1 - c["inner"]) * np.clip(-side * (np.cos(phi) * e1[0] + np.sin(phi) * e2[0]), 0, 1)
        for k, (t0, t1) in enumerate(c["tiers"]):
            R = c["r"] + k * c["grow"]
            th = lambda f: (t0 + (t1 - t0) * f) * reach
            if rim:
                ring = C + R * (np.outer(np.cos(th(1.0)), axis)
                                + np.sin(th(1.0))[:, None] * (np.cos(phi)[:, None] * e1 + np.sin(phi)[:, None] * e2))
                out = ring - C
                out /= np.linalg.norm(out, axis=1)[:, None]
                off = sum(len(v) for v in V)
                V.append(adornos._tube(np.vstack([ring, ring[:1]]), c["rim"], 8, np.vstack([out, out[:1]])))
                F += adornos._tube_faces(len(ring) + 1, 8, False, off)
                continue
            off = sum(len(v) for v in V)
            for layer in (0.0, -c["t"]):
                for j in range(c["rows"] + 1):
                    f = j / c["rows"]
                    d = np.outer(np.cos(th(f)), axis) + np.sin(th(f))[:, None] * (
                        np.cos(phi)[:, None] * e1 + np.sin(phi)[:, None] * e2)
                    V.append(C + (R + layer) * d)
            n, m = c["n"], c["rows"] + 1
            for L in (0, 1):
                o = off + L * n * m
                for j in range(m - 1):
                    for a in range(n):
                        b = (a + 1) % n
                        q = (o + j * n + a, o + j * n + b, o + (j + 1) * n + b, o + (j + 1) * n + a)
                        F.append(q if (L == 0) == (side > 0) else q[::-1])
        if rim:          # the stud on the cap's crown
            top = C + (c["r"] + 0.002) * axis
            ring = top + c["stud"] * (np.cos(phi)[:, None] * e1 + np.sin(phi)[:, None] * e2)
            off = sum(len(v) for v in V)
            V.append(adornos._tube(np.vstack([ring, ring[:1]]), c["rim"], 8, np.tile(axis, (len(ring) + 1, 1))))
            F += adornos._tube_faces(len(ring) + 1, 8, False, off)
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
        adornos.trim(ob, ("ruedo", "puno"), deco["trim_colour"])
        vm.rune_hem(ob, deco["rune_ground"], deco["trim_colour"])
        adornos.lapels(ob, OPEN["w0"], OPEN["spread"], top, skirt_top - 0.02, deco["lining"], deco["trim_colour"])
        Pt = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
        adornos._child(ob, ob.name + "_tabardo", lambda Q: adornos.band_geometry(Q, TABARD),
                       lambda V: adornos._weights_near(ob, V, share=np.ones(len(V))),
                       # free under the belt (Unity Cloth): fixed, the thighs went through it walking (17.6 mm)
                       tb.smoothstep(1.0 * tb.ZK, 0.85 * tb.ZK, adornos.band_geometry(Pt, TABARD)[0][:, 2]),
                       adornos.trim_mat(ob, deco["tabard"], "tabardo"))
        nf, nk = ob["n_cuerpo"], ob["n_falda"]
        gold = adornos.trim_mat(ob, deco["trim_colour"])
        # shortcut: collar and lames are rigid children weighted from the cloth near them; Unity may need them stiffer.
        # Measured on the cloth only (Q[:nk]): the pieces joined before them moved the collar top key by key
        _piece(ob, "cuello", lambda Q: collar_geometry(Q[:nk], nf), ob.data.materials[0])
        _piece(ob, "cuello_borde", lambda Q: collar_rim(Q[:nk], nf), gold)
        tops = _shoulder_tops(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]), nf)   # after the cuts
        _piece(ob, "hombreras", lambda Q: pauldron_geometry(Q, tops), ob.data.materials[0])
        _piece(ob, "hombreras_borde", lambda Q: pauldron_geometry(Q, tops, rim=True), gold)
        vm.WAIST_Z[:] = vm.WAIST[deco["waist"]]
        adornos.waist(ob, deco["waist"], deco["sash_colour"], deco["trim_colour"])
        if deco["book"]:
            vm.book(ob)
        _clasp(ob, SEAL, deco["lining"])
        _clasp(ob, GEM, (0.23, 0.65, 0.78))
        outward(ob)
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
