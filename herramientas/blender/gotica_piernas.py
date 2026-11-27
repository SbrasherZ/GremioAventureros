"""Gothic-school heavy armour, legs (Comun: plain steel), procedural, over the gothic breastplate and arms.

    blender --background --factory-startup --python gotica_piernas.py [-- nokeys nosheet novar noexport]

Built on armadura_piernas (covers, trousers, faulds' hull and weights, boot, sabaton, poses, poke),
gotica_brazos (exact columns, column-ray grids, couter layering) and gotica_peto (edge cuts), without
editing any of them. Needs salida/Armaduras/gotica_brazos_m.blend (gotica_brazos.py).
- Pantalon: the kit trousers (black), measured under the gothic breastplate.
- Faldar: plain lames from under the breastplate's belled waist lames down to the hip; the last edge may
  echo the breastplate cut. Escarcelas: pointed tassets over the thighs, the lowest lame pointed, a light
  fan of flutes on the top lame (columns on the rays, as the pauldron).
- Rodilleras: articulated, NO wing (author: "logical with the joint and its movement"): a pointed cop over
  the knee (point down the shin) wrapping the outer side, 3-5 flutes out of the point, one lame above and
  1-2 below that slide under it; the cuisse tucks under the top lame, the greave under the last one.
- Grebas: closed greave, plain or one ridge, one cusp on each side of the top edge; leather boot and a
  pointed sabaton (kit sabaton, pointed toe, arched lames).
Gothic cues stay in 2-3 places per piece (book, Bitacora 2026-11-21). variant(seed) changes the silhouette.
Out: salida/Armaduras/gotica_{pantalon,faldar,rodilleras,grebas}_m.blend/.fbx, gotica_piernas_m.blend,
docs/galeria/personajes/gotica_piernas.png and gotica_piernas_variantes.png.
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix  # noqa: E402

import armadura_piernas as al  # noqa: E402  (pants, boot, covers, faulds' hull, sabaton, poses, poke)
import armadura_brazos as ab  # noqa: E402  (grid, rim, obj, harden, rivet, finish, outlines)
import armadura_pesada as ap  # noqa: E402  (tile, export, verify, pose_lunge)
import armadura_peto_placas as pp  # noqa: E402  (outward)
import gotica_brazos as gb  # noqa: E402  (columns, cgrid, wgrid, specials, weighted, variant, build)
import gotica_peto as gp  # noqa: E402  (edge_cut, EDGES)
import personajes_galeria as pg  # noqa: E402

D2R = ab.D2R
SEAM = ab.SEAM
LIFT = al.LIFT
smooth = gp.smooth
PIECES = ("pantalon", "faldar", "rodilleras", "grebas")
ARMS_BLEND = os.path.join(ap.OUT, "gotica_brazos_m.blend")
ALL_BLEND = os.path.join(ap.OUT, "gotica_piernas_m.blend")
ARM_PIECES = ("gotica_camisa_m", "gotica_hombreras_m", "gotica_coderas_m", "gotica_brazales_m")
SHEET = os.path.join(pg.GAL, "gotica_piernas.png")
SHEET_VAR = os.path.join(pg.GAL, "gotica_piernas_variantes.png")
VAR_SEEDS = (3, 17, 29, 41)

# ------------------------------------------------------------------ styles (Comun gothic)
ESCARCELA = dict(
    al.ESCARCELA,
    lames=3, lame_h=0.066,       # tasset length ~ lames * lame_h
    tip="punta", drop=0.070,     # lowest lame outline (TIPS) and how far its point hangs below the plain edge
    flutes=(5, 0.0042, 0.05),    # top lame fan: count (0 = none), ridge height, half width (in column units u)
    spread=0.62,                 # outer flutes at this fraction of the half span
)
TIPS = ("punta", "ojiva", "escudo")
FALDAR = dict(
    al.FALDAR,
    lames=2, flare=0.012,
    rivets=(90,),                # one small rivet per lame on the hip (gothic: few)
    edge="liso", teeth=(16, 0.010),   # last lame's bottom cut ("liso" or gp.EDGES), period (deg), depth
    escarcela=ESCARCELA,
)
RODILLERA = dict(
    ease=0.008, thick=0.006,
    cop=(30, 0.005, 72, 0.045),  # centre ph (deg), s, half width (deg), half height (m): wraps the outer side
    tip=8,                       # ph of the points (front of the knee)
    point=(0.035, 0.012), point_w=38,   # point down the shin, up the thigh (m); half width of the points (deg)
    dome=0.010,
    flutes=(4, 0.0030, 0.0045),  # fan out of the lower point: count, ridge height, half width (m)
    cusp=0.0,                    # small cusp on each flank of the lower point (m), 0 = plain
    share=0.5,                   # cop LowerLeg share (rest UpperLeg)
    lames_up=1, lames_down=1,
    lame_h=0.028, tuck=0.012, overlap=0.010, flare=0.012,   # ~1.6 cm of each lame shows below the cop
    cuisse_tuck=0.010,           # the cuisse reaches this far under the top lame's far edge
    overlap_tasset=0.014, inner_drop=0.07,   # cuisse top under the tassets; drops on the inner side
    ridge=0.006, ridge_w=22, ridge_at=10,    # cuisse keel (0 = plain): height, half width, ph (deg)
    # kneeling (seiza, knee 157, 2026-11-26): without the Knee_L/R key the 50/50 cop folded into the knee (a dark hole);
    # with it the cop stays rigid and the first lames slide under it with the key (femenina_piernas.knee_keys extra):
    # built again reaching this far round the knee axis (deg; top lame, first lower one), full at KNEE_KEY['deep']
    deep_turn=(85, 70), deep_axis_min=0.003,
)
COP_COLS, COP_ROWS, LAME_COLS, LAME_ROWS = 64, 22, 40, 5
COP_SPAN = gb.COP_SPAN
LOW_LIFT = 0.004                 # lames stand this much off: the cuisse / greave tucked under their far edge clear them
FLUTE_RM = 0.07                  # m per rad around the knee, for the metric flute fan
ESCARPE = dict(al.ESCARPE, toe="pointed", nose=0.040, arch=0.013, lames=4)   # nose: the BOOT's toe past the bare foot
SAB_SHORT = 0.004                # the steel toe ends this far behind the boot tip: armour never longer than the boot
BOOT_BALL = 0.07                 # the boot toe stretches from this far behind the bare toe tip (ball of the foot)
BOOT_TIP_Z = 0.012               # height of the boot's point
GREBA = dict(
    al.GREBA,
    tuck=0.008,                  # top reaches this far under the last knee lame
    fall=40,                     # top edge falls from the lame ends to the back over this (deg)
    cusp=0.012, cusp_w=9,        # one cusp on each side of the falling top edge (m, half width deg), 0 = none
    ridge=0.006,
    escarpe=ESCARPE,
)
NG = dict(al.NG, tasset_fl=64, tasset_fl_rows=10, tasset_pt=44, tasset_pt_rows=8, ring=72)
APEX = 0.05                      # tasset flute fan origin above the top lame (hidden under the faulds)


# ------------------------------------------------------------------ helpers

def frames(rig, body):
    """al.frames with a taller knee cover (the cop's point and lower lames reach s -0.13)."""
    b = rig.data.bones
    H, K, A = (b["Left" + n].head_local.copy() for n in ("UpperLeg", "LowerLeg", "Foot"))
    out = (al.leg_cover([body], K, K, H, (-0.02, 0.42)), al.leg_cover([body], K, A, H, (-0.20, 0.16)),
           al.leg_cover([body], K, A, K, (-0.50, 0.02)))
    for C in out:
        C.R = np.maximum(ab.blur(ab.blur(C.R, 3, 1, True), 3, 0, False), C.R - al.RIDGE_TOL)
        C.R += al.PANTALON["ease"] + al.PANTALON["folds"] + al.PANTALON["thick"]
    return out


def room(C, s_at, objs, ts):
    """t -> distance from the cover out to the nearest inner face of objs (rays at s_at(t))."""
    bvhs = [ab.tree(o) for o in objs]
    out = []
    for t in ts:
        s = s_at(t)
        o, d = C.origin(t, s), C.direction(t, s)
        hits = [x[3] for x in (b.ray_cast(o, d, 0.25) for b in bvhs) if x[0] is not None]
        out.append((min(hits) if hits else 1.0) - C.r(t, s))
    return lambda t: float(np.interp(t, ts, out))


def tip_shape(kind, u):
    """Pointed outline 0..1 (1 at the tip), u = 0 at the tip .. 1 at the plate end."""
    u = min(1.0, abs(u))
    if kind == "ojiva":
        return (1 - u) ** 1.7       # concave flanks, sharp point
    if kind == "escudo":
        return 1 - u ** 1.6         # convex flanks: a shield
    return 1 - u


def point_boot(bt, L):
    """Stretch the leather boot's toe into a gothic point L past the bare toe tip: forward from the ball of
    the foot, narrowing to the toe line and down to BOOT_TIP_Z; the sole stays flat on the ground under it."""
    vs = bt.data.vertices
    tip = min((v.co for v in vs), key=lambda p: p.y).copy()
    yb = tip.y + BOOT_BALL
    for v in vs:
        if v.co.y >= yb:
            continue
        w = min(1.0, (yb - v.co.y) / BOOT_BALL) ** 2
        v.co.y -= L * w
        v.co.x += (tip.x - v.co.x) * 0.6 * w
        if v.co.z > 0.004:
            v.co.z += (BOOT_TIP_Z - v.co.z) * 0.8 * w ** 1.5
    bt.data.update()
    toes = bt.vertex_groups.get("LeftToes")
    near = [v for v in vs if v.co.y < tip.y - 0.5 * L]
    tw = sum(x.weight for v in near for x in v.groups if toes and x.group == toes.index) / max(1, len(near))
    print("boot toe: tip y %.3f -> %.3f, mean LeftToes weight at the point %.2f" % (tip.y, tip.y - L, tw))


def rigid_report(name, ob):
    mixed = sum(1 for v in ob.data.vertices if sum(1 for g in v.groups if g.weight > 1e-4) > 1)
    print("weights %-22s %d of %d verts mixed" % (name, mixed, len(ob.data.vertices)))


# ------------------------------------------------------------------ faulds and tassets

def faulds(C, edge, st, mats, follow):
    """al.faulds with exact columns and an optional cut on the last lame's bottom edge."""
    bot, rin = edge
    e, th, f, n, ov = st["ease"], st["thick"], st["flare"], st["lames"], st["overlap"]
    zb, dip = st["bottom"]
    low = lambda t: zb - dip * math.cos(0.5 * t) ** 4  # noqa: E731
    top = lambda t: bot(t) + st["tuck"]  # noqa: E731
    H = lambda t: (top(t) - low(t)) / n  # noqa: E731
    kind = st["edge"]
    P, amp = st["teeth"][0] * D2R, st["teeth"][1]
    back = st["back"] * D2R
    tips = [k * P for k in range(int(back / P) + 2)]
    cols = gb.columns(0.0, back, math.pi / 72, gb.specials(tips) if kind != "liso" else ())

    def base(t):
        z = bot(t) + 0.6 * st["tuck"]
        return max(0.0015, min(e, rin(t) - C.r(t, z) - th - SEAM))
    out, spots = [], []
    for k in range(n):
        cut = amp if (k == n - 1 and kind != "liso") else 0.0
        hi = (lambda k: lambda t: top(t) - k * H(t) + (ov if k else 0.0))(k)
        lo = (lambda k, c: lambda t: top(t) - (k + 1) * H(t) - c * gp.edge_cut(kind, t, P))(k, cut)
        push = lambda t, z, v: base(t) + f * (1 - v)  # noqa: E731
        bm, rows = gb.cgrid(C, cols, lo, hi, al.NG["fauld_rows"] + (2 if cut else 0), push)
        pp.outward(bm, C.origin(0, 1.0))
        ab.rim(bm, rows["hi"] | al.seam(bm))
        out.append(ab.obj(bm, "fauld%d" % k, mats, follow))
        for a in st["rivets"]:
            t = a * D2R
            vis = top(t) - k * H(t) if k else bot(t)
            z = (top(t) - (k + 1) * H(t) + vis) / 2
            spots.append((t, z, base(t) + f * 0.5))
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    for t, z, p in spots:
        loc = C.point(t, z, p + th)
        ab.rivet(bm, loc, C.direction(t, z), follow(loc), r=0.0038)
    out.append(ab.obj(bm, "fauld_remaches", mats))
    return out


def tassets(T, fauld_objs, fst, mats, follow):
    """Gothic tassets: plain lames splaying down the thigh (kit layering), a fan of flutes on the top
    lame on columns that follow the rays, the lowest lame cut to a point."""
    st = fst["escarcela"]
    th = fst["thick"]
    p0, p1 = (a * D2R for a in st["span"])
    h, ov, f = st["lame_h"], st["overlap"], st["flare"]
    s_top = al.s_of(T, fst["bottom"][0] + st["tuck"])
    ts = np.linspace(p0, p1, 25)
    rm = room(T, lambda t: s_top, fauld_objs, ts)
    base = lambda t: max(0.002, min(st["stand"], rm(t) - th - SEAM))  # noqa: E731
    print("tassets: base under the faulds %.4f..%.4f" % (min(base(t) for t in ts), max(base(t) for t in ts)))
    mid, half = (p0 + p1) / 2, (p1 - p0) / 2
    n = st["lames"]
    nf, fh, fw = st["flutes"]
    out, spots = [], []
    for k in range(n):
        s_hi = s_top - k * (h - ov)
        b0 = k * st["step"]
        w = {"LeftUpperLeg": 1.0}
        if k == 0 and st["follow_top"]:
            w = follow
        if k == n - 1:        # the point
            drop = lambda t: st["drop"] * tip_shape(st["tip"], (t - mid) / half)  # noqa: E731
            cols = gb.columns(p0, p1, (p1 - p0) / NG["tasset_pt"], [mid])
            bm, rows = gb.cgrid(T, cols, lambda t, s=s_hi: s - h - drop(t), lambda t, s=s_hi: s,
                                NG["tasset_pt_rows"], lambda t, s, v, b0=b0: base(t) + b0 + f * (1 - v))
        elif k == 0 and nf:   # fluted: columns are rays from APEX above the lame (bunched up there)
            s_ref, s_ap = s_hi - h, s_hi + APEX
            uk = [st["spread"] * (2 * i / (nf - 1) - 1) for i in range(nf)] if nf > 1 else [0.0]

            def tmap(u, s, s_ref=s_ref, s_ap=s_ap):
                m = 1 - abs(u) ** 4
                ratio = max(gb.CMIN, (s_ap - s) / (s_ap - s_ref))
                return mid + u * half * (1 - m + m * ratio)

            def push(u, t, s, v, s_hi=s_hi, b0=b0):
                fl = fh * max(0.0, max(1 - abs(u - x) / fw for x in uk))
                fl *= smooth((s_hi - st["tuck"] - s) / 0.015) * smooth((s - (s_hi - h) - 0.004) / 0.012)
                return base(t) + b0 + f * (1 - v) + fl
            us = gb.columns(-1.0, 1.0, 2.0 / NG["tasset_fl"], gb.specials(uk) if nf > 1 else uk)
            bm, rows = gb.wgrid(T, us, tmap, lambda u, t, s=s_hi: s - h, lambda u, t, s=s_hi: s,
                                NG["tasset_fl_rows"], push)
        else:
            bm, rows = ab.grid(T, p0, p1, al.NG["tasset"], lambda t, s=s_hi: s - h, lambda t, s=s_hi: s,
                               al.NG["tasset_rows"], lambda t, s, v, b0=b0: base(t) + b0 + f * (1 - v))
        pp.outward(bm, T.origin(0, s_hi))
        ab.rim(bm, rows["hi"])
        out.append(ab.obj(bm, "tasset%d" % k, mats, w))
        if k == 0:            # two small rivets where the top lame hangs from the faulds
            for t in (p0 + 0.16, p1 - 0.16):
                s = s_hi - st["tuck"] - 0.012
                spots.append((t, s, base(t) + f * (1 - (s - (s_hi - h)) / h), w))
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    for t, s, p, w in spots:
        loc = T.point(t, s, p + th)
        ab.rivet(bm, loc, T.direction(t, s), w(loc) if callable(w) else w, r=0.0038)
    out.append(ab.obj(bm, "tasset_remaches", mats))
    return out


# ------------------------------------------------------------------ knee: cop, lames, cuisse

def cop_geom(st):
    """Edges of the cop (s up the leg) and of its lames: dict with top, bot, half, cols, the far edge of the
    last upper lame ('up') and of the last lower lame ('down'), and the lames' (lo, hi) per row."""
    pc, sc, hw, hs = st["cop"]
    tc, hwr, tp = pc * D2R, hw * D2R, st["tip"] * D2R
    pd, pu = st["point"]
    pw = st["point_w"] * D2R
    span = COP_SPAN * hwr
    xn = lambda t: (t - tc) / hwr  # noqa: E731
    half = lambda t: hs * max(0.0, 1 - xn(t) ** 2) ** 0.5  # noqa: E731
    tent = lambda t: max(0.0, 1 - abs(t - tp) / pw) ** 1.3  # noqa: E731
    cus = [tp + k * 0.55 * pw for k in (-1, 1)]
    cusp = lambda t: st["cusp"] * max(0.0, 1 - min(abs(t - c) for c in cus) / (0.18 * pw))  # noqa: E731
    top = lambda t: sc + half(t) + pu * tent(t)  # noqa: E731
    bot = lambda t: sc - half(t) - pd * tent(t) - cusp(t)  # noqa: E731
    tuck = lambda t: min(st["tuck"], 0.8 * half(t))  # noqa: E731  (upper and lower lames never meet at the ends)
    h, ov = st["lame_h"], st["overlap"]
    ups, downs = [], []
    edge = top
    for k in range(st["lames_up"]):
        tk = tuck if k == 0 else (lambda t: min(ov, 0.8 * half(t)))
        ups.append(((lambda e_, tk: lambda t: e_(t) - tk(t))(edge, tk), (lambda e_: lambda t: e_(t) + h)(edge), edge))
        edge = ups[-1][1]
    up = edge
    edge = bot
    for k in range(st["lames_down"]):
        tk = tuck if k == 0 else (lambda t: min(ov, 0.8 * half(t)))
        downs.append(((lambda e_: lambda t: e_(t) - h)(edge), (lambda e_, tk: lambda t: e_(t) + tk(t))(edge, tk), edge))
        edge = downs[-1][0]
    sp = [tp, tp - pw, tp + pw] + (cus + [c + d * 0.18 * pw for c in cus for d in (-1, 1)] if st["cusp"] else [])
    return dict(tc=tc, hwr=hwr, tp=tp, pw=pw, sc=sc, span=span, xn=xn, half=half, top=top, bot=bot,
                ups=ups, downs=downs, up=up, down=edge, t0=tc - span, t1=tc + span, sp=sp)


def knee(T, Kc, s_tb, over, st, mats, deep=False):
    """Cop (50/50) over lames that slide under it (book 4.4: same base, far-edge flare); the cuisse tucks
    under the top lame and the tassets (both measured). No wing: the cop wraps the outer side itself."""
    g = cop_geom(st)
    e, th, f = st["ease"], st["thick"], st["flare"]
    tc, tp, sc, xn, top, bot = g["tc"], g["tp"], g["sc"], g["xn"], g["top"], g["bot"]
    lift = LOW_LIFT + th + SEAM + 0.004        # the cop rides over the lames' tucked edges
    n, fh, fw = st["flutes"]
    rays = [math.radians(-30 + 60 * k / (n - 1)) if n > 1 else 0.0 for k in range(n)]
    sP = bot(tp)
    if deep:    # the top lame and the first lower one reach under the cop as far as it turns kneeling (as the female's)
        tu, td = (math.radians(a) for a in st["deep_turn"])

        def reach(t, s_edge, sign, turn):
            d = (Kc.r(t, 0.0) + e + lift) * math.cos(t)
            if d < st["deep_axis_min"]:
                return None
            return d * math.tan(max(-1.3, min(1.3, math.atan2(s_edge, d) - sign * turn)))
        (lo0, hi0, ed0), (lo1, hi1, ed1) = g["ups"][0], g["downs"][0]
        g["ups"][0] = (lambda t: lo0(t) if reach(t, top(t), 1, tu) is None else min(lo0(t), reach(t, top(t), 1, tu)),
                       hi0, ed0)
        g["downs"][0] = (lo1, lambda t: hi1(t) if reach(t, bot(t), -1, td) is None else
                         max(hi1(t), reach(t, bot(t), -1, td)), ed1)

    def flutes(t, s):          # fan out of the lower point, up the cop
        dx, ds = (t - tp) * FLUTE_RM, s - sP
        best = 0.0
        for a in rays:
            along = dx * math.sin(a) + ds * math.cos(a)
            if along <= 0.010:
                continue
            ww = fw * (0.5 + 0.5 * min(1.0, along / 0.04))
            perp = abs(dx * math.cos(a) - ds * math.sin(a))
            if perp < ww:
                best = max(best, smooth((along - 0.010) / 0.012) * (1 - perp / ww))
        return fh * best * smooth((top(t) - s) / 0.012)

    def cop_push(t, s, v):
        y = 2 * v - 1
        return e + lift + st["dome"] * (1 - xn(t) ** 2) * (1 - y * y) + flutes(t, s)
    cols = gb.columns(g["t0"], g["t1"], 2 * g["span"] / COP_COLS, g["sp"])
    bm, rows = gb.cgrid(Kc, cols, bot, top, COP_ROWS, cop_push)
    pp.outward(bm, Kc.origin(0, sc))
    ab.rim(bm)
    wts = {"LeftUpperLeg": 1 - st["share"], "LeftLowerLeg": st["share"]}
    out = [ab.obj(bm, "copa", mats, wts)]
    lcols = gb.columns(g["t0"], g["t1"], 2 * g["span"] / LAME_COLS, g["sp"])
    h = st["lame_h"]
    up_w, dn_w = {"LeftUpperLeg": 1.0}, {"LeftLowerLeg": 1.0}
    spots, ups = [], []
    for k, (lo, hi, edge) in enumerate(g["ups"]):     # far edge up the thigh, flared only past the plate below it
        bm, rows = gb.cgrid(Kc, lcols, lo, hi, LAME_ROWS,
                            lambda t, s, v, e_=edge: e + LOW_LIFT + f * smooth((s - e_(t)) / h))
        pp.outward(bm, Kc.origin(0, sc))
        ab.rim(bm, rows["lo"] | rows["ends"])      # the ends run under the cop's side tips: no lip there
        ups.append(ab.obj(bm, "lama_sup%d" % k, mats, up_w))
        spots += [(t, hi(t) - 0.4 * h, up_w, e + LOW_LIFT + f * 0.6) for t in (lcols[3], lcols[-4])]
    downs = []
    for k, (lo, hi, edge) in enumerate(g["downs"]):   # far edge down the shin
        bm, rows = gb.cgrid(Kc, lcols, lo, hi, LAME_ROWS,
                            lambda t, s, v, e_=edge: e + LOW_LIFT + f * smooth((e_(t) - s) / h))
        pp.outward(bm, Kc.origin(0, sc))
        ab.rim(bm, rows["hi"] | rows["ends"])
        downs.append(ab.obj(bm, "lama_inf%d" % k, mats, dn_w))
        spots += [(t, lo(t) + 0.4 * h, dn_w, e + LOW_LIFT + f * 0.6) for t in (lcols[3], lcols[-4])]
    out += ups + downs
    for ob in out:
        ab.harden(ob, th)
    out.append(cuisse(T, s_tb, over, ups or out[:1], g, st, mats))
    bm = bmesh.new()           # small rivets: the cop flanks (its pivots) and the lame ends
    for t in (tc - 0.80 * g["hwr"], tc + 0.80 * g["hwr"]):
        ab.rivet(bm, Kc.point(t, sc, cop_push(t, sc, 0.5) + th), Kc.direction(t, sc), wts, r=0.0040)
    for t, s_, w, psh in spots:
        ab.rivet(bm, Kc.point(t, s_, psh + th), Kc.direction(t, s_), w, r=0.0032)
    out.append(ab.obj(bm, "remaches", mats))
    return out


def cuisse(T, s_tb, over, under_of, g, st, mats):
    """Plain plate on the front of the thigh, across the cop's span: top under the tassets, bottom under
    the top knee lame (or the cop), both measured; optional keel that dies out before the tucked bottom."""
    e, th = st["ease"], st["thick"]
    p0, p1 = g["t0"], g["t1"]
    edge, tk = g["up"], st["cuisse_tuck"]
    rw, ra = st["ridge_w"] * D2R, st["ridge_at"] * D2R
    lo = lambda t: edge(t) - tk  # noqa: E731
    hi = lambda t: s_tb + st["overlap_tasset"] - st["inner_drop"] * smooth((-t / D2R - 15) / 33)  # noqa: E731
    ts = np.linspace(p0, p1, 31)
    cap_top = room(T, lambda t: s_tb, over, ts) if over else (lambda t: 1.0)
    cap_bot = room(T, lambda t: lo(t) + 0.5 * tk, under_of, ts)
    print("cuisse: room under the tassets %.4f..%.4f, under the knee lame %.4f..%.4f" % (
        min(cap_top(t) for t in ts), max(cap_top(t) for t in ts), min(cap_bot(t) for t in ts),
        max(cap_bot(t) for t in ts)))

    def push(t, s, v):
        p = e + st["ridge"] * max(0.0, 1 - abs(t - ra) / rw) * smooth((s - lo(t) - tk - 0.006) / 0.02)
        ct = max(0.002, cap_top(t) - th - SEAM - LIFT)
        cb = max(0.002, cap_bot(t) - th - SEAM)
        p += (min(p, ct) - p) * smooth((s - s_tb + 0.03) / 0.02)
        return p + (min(p, cb) - p) * (1 - smooth((s - lo(t) - tk) / 0.012))
    bm, rows = ab.grid(T, p0, p1, al.NG["cuisse"], lo, hi, al.NG["cuisse_rows"], push)
    pp.outward(bm, T.origin(0, s_tb / 2))
    ab.rim(bm, rows["lo"])
    ob = ab.obj(bm, "quijote", mats, {"LeftUpperLeg": 1.0})
    ab.harden(ob, th)
    return ob


# ------------------------------------------------------------------ greave and sabaton

def greave(S, F, kst, st, mats, over, extra=()):
    """Closed greave: front top tucked under the last knee lame (measured), falling round the sides to the
    back of the knee with one cusp per side; plain or one keel; ankle flare."""
    e, th = st["ease"], st["thick"]
    g = cop_geom(kst)
    edge, t0, t1 = g["down"], g["t0"], g["t1"]
    pc = kst["cop"][0]
    reach = (t1 - t0) / 2 / D2R
    sb, dip = st["bottom"]
    rw = st["ridge_w"] * D2R
    cw = st["cusp_w"]
    cusp_at = reach + 0.5 * st["fall"]

    def ang(t):     # deg from the cop centre, wrapped
        return abs((t / D2R - pc + 180) % 360 - 180)

    def front(t):
        return edge(min(max(t, t0), t1)) + st["tuck"]

    def top(t):
        a = ang(t)
        s = front(t) + (st["back"] - front(t)) * smooth((a - reach * 0.97) / st["fall"])
        return s + st["cusp"] * max(0.0, 1 - abs(a - cusp_at) / cw)
    bot = lambda t: sb - dip * (0.5 + 0.5 * math.cos(t)) ** 2  # noqa: E731
    tucked = lambda t: ang(t) < reach * 0.97  # noqa: E731
    ts = np.linspace(t0, t1, 31)
    cap = room(S, lambda t: front(t) - 0.5 * st["tuck"], over, ts) if over else (lambda t: 1.0)

    def push(t, s, v):
        u = (1 - v - st["flare_from"]) / (1 - st["flare_from"])
        p = e + st["ridge"] * max(0.0, 1 - abs(t) / rw) * smooth((front(t) - s - 0.02) / 0.03) + st["flare"] * smooth(u)
        if tucked(t):
            p += (min(p, max(0.002, cap(t) - th - SEAM)) - p) * smooth((s - front(t) + st["tuck"] + 0.012) / 0.012)
        return p
    sp = [pc * D2R + d * (cusp_at + x) * D2R for d in (-1, 1) for x in (-cw, 0, cw)]
    sp = [(a + math.pi) % (2 * math.pi) - math.pi for a in sp]
    bm, rows = gb.cgrid(S, gb.columns(-math.pi, math.pi, 2 * math.pi / NG["ring"], sp), bot, top,
                        al.NG["greave_rows"], push)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)      # close the ring
    pp.outward(bm, S.origin(0, sb / 2))
    ab.rim(bm, {v for v in rows["hi"] if v.is_valid and tucked(_ph(S, v.co))})     # no lip under the lame
    out = [ab.obj(bm, "greba", mats, {"LeftLowerLeg": 1.0})]
    ab.harden(out[0], th)
    bm = bmesh.new()
    for t in (st["hinge"] * D2R, -st["hinge"] * D2R):
        s = bot(t) + 0.04
        ab.rivet(bm, S.point(t, s, push(t, s, 0.5) + th), S.direction(t, s), {"LeftLowerLeg": 1.0}, r=0.0038)
    out.append(ab.obj(bm, "greba_remaches", mats))
    return out + list(extra) + al.sabaton(F, st["escarpe"], mats)


def _ph(C, p):
    """ph of a world point around a cover's axis (0 = front, +90 = outer)."""
    o = C.origin(0, 0)
    f, s = C.direction(0, 0), C.direction(math.pi / 2, 0)
    d = p - o
    return math.atan2(d.dot(s), d.dot(f))


# ------------------------------------------------------------------ assembly

def build(body, peto, rig, mats, styles, suffix="_m", keys=True):
    out = {}
    pg.reset_pose(rig)
    if "pantalon" in styles:
        out["pantalon"] = al.pants(body, rig, styles["pantalon"], "gotica_pantalon" + suffix, keys)
        al.UNDER[:] = [out["pantalon"]]
    under = [body] + al.UNDER
    T, Kc, S = frames(rig, body)
    fst = styles.get("faldar", FALDAR)
    if "faldar" in styles:
        C = al.hip_cover(under + ab.UNDER)
        follow = al.thigh_follow(body, fst["follow"])
        parts = faulds(C, al.peto_edge(peto, C), fst, mats, follow)
        parts += tassets(T, parts, fst, mats, follow)
        out["faldar"] = ab.finish(parts, "gotica_faldar" + suffix, body, rig, keys)
    kst = styles.get("rodilleras", RODILLERA)
    if "rodilleras" in styles:
        over = [out["faldar"]] if "faldar" in out else []
        out["rodilleras"] = ab.finish(knee(T, Kc, al.tasset_bottom(T, fst), over, kst, mats),
                                      "gotica_rodilleras" + suffix, body, rig, keys)
        import femenina_piernas as fl      # here: it imports this module
        deep = ab.finish(knee(T, Kc, al.tasset_bottom(T, fst), over, kst, mats, deep=True),
                         "gotica_rodilleras_hondo" + suffix, body, rig, False)
        rod = out["rodilleras"]
        assert len(deep.data.vertices) == len(rod.data.vertices)
        slide = np.array([b.co - a.co for a, b in zip(rod.data.vertices, deep.data.vertices)])
        bpy.data.objects.remove(deep)
        print("knee: deep slide on %d verts, up to %.4f m" % ((np.abs(slide).sum(1) > 1e-6).sum(),
                                                            np.linalg.norm(slide, axis=1).max()))
        fl.knee_keys(rod, rig, extra=slide)     # cop rigid (Knee_L/R), the lames sliding under it kneeling
    if "grebas" in styles:
        gst = styles["grebas"]
        bt = al.boot(body, al.BOTA, mats)
        point_boot(bt, gst["escarpe"]["nose"])
        F = al.foot_cover(rig, [bt, body])     # tip from the boot: the sabaton follows the pointed leather
        gst = dict(gst, escarpe=dict(gst["escarpe"], nose=-SAB_SHORT))
        over = [out["rodilleras"]] if "rodilleras" in out else []
        out["grebas"] = ab.finish(greave(S, F, kst, gst, mats, over, [bt]), "gotica_grebas" + suffix,
                                  body, rig, keys)
    for k, ob in out.items():
        gb.weighted(ob)
        rigid_report(k, ob)
    return out


def variant(seed):
    """One gothic leg set: faldar, rodilleras, grebas styles (the trousers stay); the silhouette moves."""
    r = random.Random(seed * 104729 + 7)
    es = dict(ESCARCELA)
    es["lames"] = r.choice((2, 3, 3, 4))
    es["lame_h"] = r.uniform(0.050, 0.080) * (3 / es["lames"]) ** 0.6    # short to long tassets
    es["span"] = (r.uniform(-42, -30), r.uniform(100, 114))
    es["stand"] = r.uniform(0.012, 0.022)
    es["tip"] = r.choice(TIPS)
    es["drop"] = r.uniform(0.028, 0.065)
    es["flutes"] = r.choice(((0, 0, 0), (5, r.uniform(0.0026, 0.0036), 0.05), (7, r.uniform(0.0024, 0.0032), 0.04)))
    fa = dict(FALDAR, escarcela=es)
    fa["lames"] = r.choice((2, 2, 3))
    fa["bottom"] = (r.uniform(0.915, 0.935), r.uniform(0.0, 0.025))
    fa["flare"] = r.uniform(0.010, 0.015)
    fa["edge"] = r.choice(("liso", "liso") + gp.EDGES)
    fa["teeth"] = (r.uniform(13, 20), r.uniform(0.008, 0.013))
    ro = dict(RODILLERA)
    ro["cop"] = (r.uniform(26, 34), 0.005, r.uniform(66, 76), r.uniform(0.040, 0.050))
    ro["point"] = (r.uniform(0.022, 0.055), r.uniform(0.0, 0.022))
    ro["point_w"] = r.uniform(30, 46)
    ro["dome"] = r.uniform(0.007, 0.014)
    ro["flutes"] = (r.choice((3, 4, 5)), r.uniform(0.0025, 0.0036), 0.0045)
    ro["cusp"] = r.choice((0.0, r.uniform(0.005, 0.009)))
    ro["lames_down"] = r.choice((1, 2))
    ro["ridge"] = r.choice((0.0, 0.006))
    sa = dict(ESCARPE)
    sa["lames"] = r.choice((3, 4, 4, 5))
    sa["lame_h"] = 0.036 * (4 / sa["lames"]) ** 0.7
    sa["arch"] = r.uniform(0.006, 0.018)
    sa["nose"] = r.uniform(0.025, 0.055)
    gr = dict(GREBA, escarpe=sa)
    gr["ridge"] = r.choice((0.0, 0.006, 0.008))
    gr["cusp"] = r.choice((0.0, r.uniform(0.010, 0.018)))
    gr["flare"] = r.uniform(0.008, 0.018)
    gr["back"] = r.uniform(-0.13, -0.10)
    return dict(faldar=fa, rodilleras=ro, grebas=gr)


# ------------------------------------------------------------------ poses, pokes and sheets

def pose_kneel(r, k):
    """Right knee on the ground, left foot forward."""
    pg.pose_arms_down(r, k)
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -0.50)) @ pb.matrix
    bpy.context.view_layer.update()
    pg.rotw(r, "LeftUpperLeg", (1, 0, 0), -100)
    pg.rotw(r, "LeftLowerLeg", (1, 0, 0), 100)
    pg.rotw(r, "RightUpperLeg", (1, 0, 0), 5)
    pg.rotw(r, "RightLowerLeg", (1, 0, 0), 92)


POSES = [("de pie", al.pose_stand), ("paso", al.pose_walk), ("zancada", ap.pose_lunge), ("guardia", al.pose_fight),
         ("rodilla 90", al.pose_knee), ("arrodillado", pose_kneel), ("sentado", al.pose_sit)]


def poke_all(body, peto, rig, objs):
    for lab, fn in POSES:
        pg.reset_pose(rig)
        fn(rig, 1.0)
        al.report_poke(body, peto, objs, lab)
        if "grebas" in objs:      # the pointed toe must not sink below the sole
            ob = objs["grebas"]
            ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
            me = ev.to_mesh()
            zs = [(ob.matrix_world @ v.co).z for v in me.vertices]
            ys = [(ob.matrix_world @ v.co) for v in me.vertices if (ob.matrix_world @ v.co).x > 0]
            toe = min(ys, key=lambda p: p.y)
            print("ground %-12s grebas min z %.4f, left toe point z %.4f" % (lab, min(zs), toe.z))
            ev.to_mesh_clear()
    pg.reset_pose(rig)


ALONE = [("faldar", "faldar tres cuartos", -35, 0.86, 0.66), ("rodilleras", "rodilleras frente", 0, 0.50, 0.40),
         ("rodilleras", "rodilleras perfil", -90, 0.50, 0.40), ("grebas", "grebas tres cuartos", -35, 0.30, 0.70)]
WORN = [[("puesto frente", al.pose_stand, 0), ("puesto tres cuartos", al.pose_stand, -35),
         ("puesto espalda", al.pose_stand, 180), ("paso", al.pose_walk, -80)],
        [("guardia", al.pose_fight, -40), ("zancada", ap.pose_lunge, -70), ("arrodillado", pose_kneel, -60),
         ("sentado", al.pose_sit, -80)]]


def sheet(scene, rig, objs, path, tiles):
    os.makedirs(tiles, exist_ok=True)
    every = scene + list(objs.values())
    mods = ab.outlines(every)
    pg.reset_pose(rig)
    al.pose_stand(rig, 1.0)
    line = []
    for i, (p, lab, rz, pz, ortho) in enumerate(ALONE):
        for o in every:
            o.hide_render = o is not objs[p]
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "s%d.png" % i), pz, ortho))
    rows = [line]
    for o in every:
        o.hide_render = False
    for r, row in enumerate(WORN):
        line = []
        for i, (lab, fn, rz) in enumerate(row):
            pg.reset_pose(rig)
            fn(rig, 1.0)
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d%d.png" % (r, i)), 0.80, 1.65))
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    ab.drop_outlines(mods)


def variants_sheet(body, peto, rig, mats, scene, base, path, tiles):
    """Whole gothic sets (arms from gb.variant, legs from variant) over the same peto, shirt and trousers."""
    os.makedirs(tiles, exist_ok=True)
    hidden = [o for o in scene if o.name in ARM_PIECES[1:]] + [o for k, o in base.items() if k != "pantalon"]
    for o in hidden:
        o.hide_render = True
    keep = [o for o in scene if o not in hidden] + [base["pantalon"]]
    rows = [[], []]
    for sd in VAR_SEEDS:
        st = variant(sd)
        objs = gb.build(body, peto, rig, mats, gb.variant(sd), "_v%d" % sd, keys=False)
        objs.update(build(body, peto, rig, mats, st, "_v%d" % sd, keys=False))
        legs = {k: objs[k] for k in ("faldar", "rodilleras", "grebas")}
        mods = ab.outlines(keep + list(objs.values()))
        es, ro = st["faldar"]["escarcela"], st["rodilleras"]
        al.pose_stand(rig, 1.0)
        lab = "semilla %d: %d+%d laminas, %s" % (sd, st["faldar"]["lames"], es["lames"], es["tip"])
        rows[0].append(ap.tile(rig, -35, lab, os.path.join(tiles, "a%d.png" % sd), 0.86, 1.85))
        pg.reset_pose(rig)
        al.pose_knee(rig, 1.0)
        for m in mods:
            m.show_viewport = False
        al.report_poke(body, peto, dict(legs, pantalon=base["pantalon"]), "var%d rodilla" % sd)
        for m in mods:
            m.show_viewport = True
        lab = "rodilla: 1+%d laminas, %d estrias, puntera %.0f mm" % (ro["lames_down"], ro["flutes"][0],
                                                                     st["grebas"]["escarpe"]["nose"] * 1000)
        rows[1].append(ap.tile(rig, -45, lab, os.path.join(tiles, "b%d.png" % sd), 0.76, 0.90))
        pg.reset_pose(rig)
        ab.drop_outlines(mods)
        for o in objs.values():
            bpy.data.objects.remove(o)
    for o in hidden:
        o.hide_render = False
    pg.stitch(rows, path)


def open_scene():
    bpy.ops.wm.open_mainfile(filepath=ARMS_BLEND)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_m"], ob["humano_m_rig"], ob[gp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    body.hide_render = False
    ab.UNDER[:] = [ob["gotica_camisa_m"]]
    scene = [body, peto] + [ob[n] for n in ARM_PIECES]
    return body, rig, peto, list(peto.data.materials[:3]), scene


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    body, rig, peto, mats, scene = open_scene()
    objs = build(body, peto, rig, mats, dict(pantalon=al.PANTALON, faldar=FALDAR, rodilleras=RODILLERA,
                                             grebas=GREBA), keys="nokeys" not in args)
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    poke_all(body, peto, rig, objs)
    if "nosheet" not in args:
        sheet(scene, rig, objs, SHEET, os.path.join(ap.OUT, "_tiles_gotica_piernas"))
    if "novar" not in args:
        variants_sheet(body, peto, rig, mats, scene, objs, SHEET_VAR, os.path.join(ap.OUT, "_tiles_gotica_piernas_var"))
    if "noexport" not in args:
        for p in PIECES:
            name = "gotica_%s_m" % p
            bpy.ops.wm.open_mainfile(filepath=ALL_BLEND)
            for q in PIECES:
                if q != p:
                    bpy.data.objects.remove(bpy.data.objects["gotica_%s_m" % q])
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            rig = bpy.data.objects["humano_m_rig"]
            fbx = os.path.join(ap.OUT, name + ".fbx")
            ap.export(rig, [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
