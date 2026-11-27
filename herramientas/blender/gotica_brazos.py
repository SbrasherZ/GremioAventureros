"""Gothic-school heavy armour, arms (Comun: plain steel), procedural, over the gothic breastplate.

    blender --background --factory-startup --python gotica_brazos.py [-- nokeys nosheet novar noexport]

Built on armadura_brazos (cover maps, fan and limb frames, shirt, rims, rivets, un-posing, mirroring)
and gotica_peto (edge cuts), without editing either. Needs salida/Armaduras/gotica_peto_m.blend.
- Hombreras: cap with a sharp central crest + lames, the whole stack fluted by one fan of rays out of
  the top of the shoulder (the crest continues as the centre flute), every lower edge cut in teeth,
  waves or scallops whose tips sit on the flutes; optional besagew (fluted rosette) riveted to the
  front end of the first lame.
- Coderas: articulated: a pointed cop over the elbow point wrapping round its outer side, 3-5 fan flutes
  out of the point, one narrow lame above it (UpperArm) and one or two below (LowerArm) tucked under it, the
  last one over the vambrace top (which follows it), so the plates slide when the elbow bends. No wing.
- Brazales: elbow to wrist, sharp point toward the elbow, long flutes converging toward the wrist,
  optional flared cuff with a point over the back of the hand.
variant(seed) changes the silhouette: lames, sizes, edge cut, flute counts, wing size and shape,
besagew, cuff. Out: salida/Armaduras/gotica_{camisa,hombreras,coderas,brazales}_m.blend/.fbx,
gotica_brazos_m.blend, docs/galeria/personajes/gotica_brazos.png and gotica_brazos_variantes.png.
"""
import bisect
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix  # noqa: E402

import armadura_brazos as ab  # noqa: E402
import armadura_pesada as ap  # noqa: E402  (tile, export, verify)
import armadura_peto as pa  # noqa: E402  (add_box)
import armadura_peto_placas as pp  # noqa: E402  (outward)
import gotica_peto as gp  # noqa: E402  (NAME, smooth, EDGES)
import personajes_galeria as pg  # noqa: E402

D2R = ab.D2R
SEAM = ab.SEAM
PETO_BLEND = os.path.join(ap.OUT, gp.NAME + ".blend")
PIECES = ("camisa", "hombreras", "coderas", "brazales")
ALL_BLEND = os.path.join(ap.OUT, "gotica_brazos_m.blend")
SHEET = os.path.join(pg.GAL, "gotica_brazos.png")
SHEET_VAR = os.path.join(pg.GAL, "gotica_brazos_variantes.png")
VAR_SEEDS = (3, 17, 29, 41)
EDGES = gp.EDGES
smooth = gp.smooth

# ------------------------------------------------------------------ styles (Comun gothic)
HOMBRERA = dict(
    ab.HOMBRERA,
    crest=0.012, crest_w=6,      # sharp ridge along the cap centre (height, half width deg)
    lames=3, lame_h=38, overlap=9,     # long lames, stepping down to about mid upper arm (kit: 31 deg)
    flare=0.013,                 # step out at each lame bottom: the steps read from the front
    bottom="round", drop=8,
    apex=-4,                     # th (deg) of the fan origin, top of the shoulder
    flutes=(7, 0.0040, 0.070),   # cap fan: rays (odd: one runs down the crest), ridge height, half width (rad)
    top_flutes=0.5,              # the fan carries on, lighter, on the top lame (fraction); lower lames plain
    spread=0.80,                 # outer rays reach this fraction of the lame half span at the bottom
    edge="dientes", teeth=7.0,   # cut of the LOWEST lame edge only (EDGES), depth (deg of th)
    besagew=0.026,               # plain disc radius (m) with a boss and spike, 0 = none
)
FLUTE_R0 = 0.50                  # rad: pauldron flutes start this far from the apex
COL_STEP = 1.6 * D2R             # pauldron columns (at the plate ends) where there are flutes
COL_PLAIN = 3.2 * D2R            # and on the plain lames
COLLAR_LIFT = 0.005
CMIN = 0.30                      # column ray ratio floor near the apex (columns bunch toward the crest there)
NV_CAP, NV_LAME, NV_PLAIN = 20, 9, 6
BESAGEW = dict(dome=0.007, rings=6, seg=40, boss=0.008, spike=(0.006, 0.014))   # boss radius; spike base radius, length

CODERA = dict(
    ab.CODERA,
    cop=(68, 0.0, 70, 0.044),    # centre ph (deg; 90 = elbow point, 0 = outer side), s, half width (deg), half height (m)
    tip=90,                      # ph of the points (the elbow point)
    point=(0.032, 0.012), point_w=38,  # point down the forearm, up the arm (m); half width of the points (deg)
    dome=0.008,
    flutes=(4, 0.0030, 0.0045),  # fan out of the lower point: count, ridge height, half width (m)
    cusp=0.0,                    # one small cusp on each flank of the lower point (m), 0 = plain edge
    lames_up=1, lames_down=1,    # articulation lames above (UpperArm) and below (LowerArm) the cop
    lame_h=0.020, tuck=0.016, overlap=0.010, flare=0.011,   # lame height, tucked under the cop, under each other; far-edge flare
)
COP_COLS, COP_ROWS, LAME_ROWS, LAME_COLS = 64, 22, 5, 36
LOW_LIFT = 0.004                 # lower lames stand this much higher: their far edge clears the vambrace top rim
COP_SPAN = 0.97                  # grid cut at this fraction of the half width (short side edges, not needle points)
FLUTE_RM = 0.05                  # m per rad around the elbow, for the metric flute fan
VAMB_TUCK = 0.006                # the vambrace top reaches this far under the last lame
ELBOW_EDGE = []                  # set by couter(): far edge of its last lower lame s(t), t range; vambrace() tucks under it

BRAZAL = dict(
    ab.BRAZAL,
    ridge=0.0,                   # the flutes replace the kit keel
    gap=60,                      # wider palm-side opening: arms down, the forearm meets the belled waist lames
    point=0.048, point_at=25, point_w=75, point_exp=1.6,   # point toward the elbow: length, ph, half width, sharpness
    flutes=(5, 0.0035, 9.0),     # count, height, half width (deg) at the elbow
    flute_c=15, flute_spread=70, converge=0.6,    # centre ph and half spread at the elbow (deg); narrowing to the wrist
    straps=(0.13,),
    flare=0.006,
    cuff=True, cuff_h=0.022, cuff_point=0.032, cuff_flare=0.010,
)
BRAZAL_COLS = 120


# ------------------------------------------------------------------ helpers

def columns(t0, t1, step, special=()):
    """Even columns plus exact ones at tips and valleys (crisp points)."""
    n = max(2, int(math.ceil((t1 - t0) / step)))
    sp = sorted(s for s in special if t0 + 0.5 * step < s < t1 - 0.5 * step)
    base = [t0 + (t1 - t0) * i / n for i in range(n + 1)]
    return sorted([b for b in base if all(abs(b - s) > 0.4 * step for s in sp)] + sp)


def cgrid(C, tcols, lo, hi, nv, push):
    """ab.grid over explicit columns."""
    bm = bmesh.new()
    cols = []
    for t in tcols:
        a, b = lo(t), hi(t)
        cols.append([bm.verts.new(C.point(t, a + (b - a) * j / nv, push(t, a + (b - a) * j / nv, j / nv)))
                     for j in range(nv + 1)])
    for a, b in zip(cols, cols[1:]):
        for j in range(nv):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    return bm, dict(ends=set(cols[0]) | set(cols[-1]), lo={c[0] for c in cols}, hi={c[-1] for c in cols})


def profile(kind, u):
    """Edge cut over one tip-to-tip span u = 0..1: 1 at the tips, 0 at the valley."""
    if kind == "dientes":
        return abs(2 * u - 1)
    if kind == "ondas":
        return 0.5 + 0.5 * math.cos(2 * math.pi * u)
    return 1 - math.sin(math.pi * u)      # feston: round bays, sharp cusps


def extend(tips, lo, hi):
    """Tips list extended with the end spacing until it covers [lo, hi]."""
    tips = sorted(tips)
    if len(tips) < 2:
        tips = [tips[0] - 0.2, tips[0], tips[0] + 0.2]
    while tips[0] > lo:
        tips.insert(0, 2 * tips[0] - tips[1])
    while tips[-1] < hi:
        tips.append(2 * tips[-1] - tips[-2])
    return tips


def cut(kind, t, tips):
    i = min(max(bisect.bisect_right(tips, t) - 1, 0), len(tips) - 2)
    u = min(1.0, max(0.0, (t - tips[i]) / (tips[i + 1] - tips[i])))
    return profile(kind, u)


def specials(tips):
    return tips + [(a + b) / 2 for a, b in zip(tips, tips[1:])]


def weighted(ob):
    bad = [v.index for v in ob.data.vertices if sum(g.weight for g in v.groups) < 1e-4]
    assert not bad, "%s: %d unweighted verts" % (ob.name, len(bad))


# ------------------------------------------------------------------ pauldron

def wgrid(C, us, tmap, lo, hi, nv, push):
    """Grid whose columns are curves t = tmap(u, z), so a flute laid on a column keeps a crisp crest
    with few rows. lo/hi(u, t) give the edge z of column u; push(u, t, z, v)."""
    bm = bmesh.new()
    cols = []
    for u in us:
        def solve(edge):
            z = edge(u, tmap(u, 0.8))
            for _ in range(6):
                z = edge(u, tmap(u, z))
            return z
        za, zb = solve(lo), solve(hi)
        col = []
        for j in range(nv + 1):
            z = za + (zb - za) * j / nv
            t = tmap(u, z)
            col.append(bm.verts.new(C.point(t, z, push(u, t, z, j / nv))))
        cols.append(col)
    for a, b in zip(cols, cols[1:]):
        for j in range(nv):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    return bm, dict(ends=set(cols[0]) | set(cols[-1]), lo={c[0] for c in cols}, hi={c[-1] for c in cols})


def uinv(tmap, t, z):
    """Column u through (t, z) (tmap grows with u)."""
    a, b = -1.0, 1.0
    for _ in range(30):
        m = (a + b) / 2
        a, b = (m, b) if tmap(m, z) < t else (a, m)
    return (a + b) / 2


def pauldron(body, peto, rig, mats, st):
    """Left pauldron, posed arms down (ab.finish un-poses it). Same layering as ab.pauldron; the columns
    of every plate fan out of the apex (top of the shoulder), so the flutes on them radiate from there and
    the edge tips sit on the flutes."""
    full, arm = ab.fan(body, peto, rig)
    e, f, th = st["ease"], st["flare"], st["thick"]
    i0, i1, b0 = (a * D2R for a in st["cap"])
    rf, rb = (a * D2R for a in st["reach"])
    bot = ab.bottom_fn(st)
    cw = st["crest_w"] * D2R
    n, fh, fw = st["flutes"]
    apex = st["apex"] * D2R
    h, ov = st["lame_h"] * D2R, st["overlap"] * D2R
    amp = st["teeth"] * D2R
    L = st["lames"]
    wrap = lambda k: st["wrap"] * D2R * (k + 1)  # noqa: E731
    base_hi = [lambda t: b0 + bot(t)]            # smooth lower edge of each plate (cap, lames)
    for k in range(L):
        base_hi.append((lambda p: lambda t: p(t) - ov + h)(base_hi[-1]))
    z_ref = base_hi[-1](0.0)
    uk = [st["spread"] * (2 * k / (n - 1) - 1) for k in range(n)]
    utips = extend(uk, -1.0, 1.0)
    us = columns(-1.0, 1.0, COL_STEP / max(rf, rb), specials(utips))
    us_plain = columns(-1.0, 1.0, COL_PLAIN / max(rf, rb), specials(utips))
    edge = st["edge"]

    def make_tmap(tn, tp):   # columns: rays out of the apex in the middle, upright at the plate ends
        def tmap(u, z):
            m = 1 - abs(u) ** 4
            ratio = max(CMIN, (z - apex) / (z_ref - apex))
            return u * (tp if u > 0 else -tn) * (1 - m + m * ratio)
        return tmap

    def flutes(tmap, t, z):
        along = z - apex
        if along <= FLUTE_R0:
            return 0.0
        ww = fw * min(1.0, 0.65 + 0.35 * along / 1.2)
        d = min(abs(t - tmap(x, z)) for x in uk)
        return fh * smooth((along - FLUTE_R0) / 0.25) * max(0.0, 1 - d / ww)

    def end_fade(u):
        return smooth((1 - abs(u)) / 0.12)

    out = []
    # cap
    inner = lambda u, t: i0 + (i1 - i0) * (abs(t) / (rf if t > 0 else rb)) ** 2  # noqa: E731
    cap_hi = lambda u, t: base_hi[0](t)  # noqa: E731
    cmap = make_tmap(-rb, rf)

    def cap_push(u, t, z, v):
        crest = st["crest"] * max(0.0, 1 - abs(t) / cw) * smooth(v / 0.25)    # no fin at the collar end
        side = math.cos(0.5 * math.pi * min(1.0, abs(t) / max(rf, rb))) ** 0.5
        fl = flutes(cmap, t, z) * end_fade(u) * smooth((cap_hi(u, t) - z) / 0.05)
        lip = COLLAR_LIFT * (1 - smooth(v / 0.2))     # the collar-end rim clears the shirt on the trapezius
        return e + st["stand"] + f * v + st["dome"] * math.sin(math.pi * v) * side + crest * (1 - v ** 4) + fl + lip
    bm, rows = wgrid(full, us, cmap, inner, cap_hi, NV_CAP, cap_push)
    pp.outward(bm, full.origin(0, 0))
    ab.rim(bm)
    share = st["share"]
    c = full.origin(0, 0)

    def cap_w(p):
        u = max(0.0, min(1.0, math.atan2(p.x - c.x, p.z - c.z) / b0))
        w = share[0] * u * u * (3 - 2 * u)
        return {"LeftShoulder": 1 - w, "LeftUpperArm": w}
    out.append(ab.obj(bm, "copa", mats, cap_w))
    spots = []
    prev_tip = 0.0
    for k in range(L):
        tm = make_tmap(-(rb + wrap(k)), rf + wrap(k))
        a_k = amp if k == L - 1 else 0.0
        kf = st["top_flutes"] if k == 0 else 0.0
        lo = (lambda p: lambda u, t: p(t) - ov)(base_hi[k])
        hi = (lambda p, a: lambda u, t: p(t) + a * cut(edge, u, utips))(base_hi[k + 1], a_k)
        tuck = (lambda p, a: lambda t: p(t) + a + 0.035)(base_hi[k], prev_tip)   # flutes start below the tips above

        def push(u, t, z, v, hi=hi, tuck=tuck, tm=tm, kf=kf):
            if not kf:
                return e + st["stand"] + f * v
            fl = kf * flutes(tm, t, z) * smooth((z - tuck(t)) / 0.06) * smooth((hi(u, t) - z) / 0.05) * end_fade(u)
            return e + st["stand"] + f * v + fl
        bm, rows = wgrid(arm, us if kf else us_plain, tm, lo, hi, NV_LAME if kf else NV_PLAIN, push)
        pp.outward(bm, arm.origin(0, 0))
        ab.rim(bm, rows["lo"])
        s = share[1] + (share[2] - share[1]) * (k / max(1, L - 1))
        wts = {"LeftShoulder": 1 - s, "LeftUpperArm": s}
        out.append(ab.obj(bm, "lama%d" % k, mats, wts))

        def at(u, z, lo=lo, hi=hi, push=push, tm=tm):     # (t, push) of column u at height z
            t = tm(u, z)
            return t, push(u, t, z, (z - lo(u, t)) / (hi(u, t) - lo(u, t)))
        for u in (-0.93, 0.93):       # one small rivet at each lame end
            z = base_hi[k + 1](tm(u, z_ref)) - 0.35 * h
            t, psh = at(u, z)
            spots.append((t, z, wts, psh))
        last = (tm, at, hi, wts)
        prev_tip = a_k
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    for t, z, wts, psh in spots:
        ab.rivet(bm, arm.point(t, z, psh + th), arm.direction(t, z), wts, r=0.0038)
    out.append(ab.obj(bm, "remaches", mats))
    if st["besagew"] > 0:       # hangs off the front end of the last lame, toward the armpit
        tm, at, hi, wts = last
        t1 = tm(1.0, z_ref)
        ra = st["besagew"] / (arm.r(t1, z_ref) + e + st["stand"])
        t = t1 - 0.05 - ra
        z = hi(uinv(tm, t, z_ref), t) - 0.25 * ra
        lift = max(at(uinv(tm, t + ra * x, z + ra * y), z + ra * y)[1]
                   for x in (-1, -0.5, 0, 0.5, 1) for y in (-1, -0.5, 0) if x * x + y * y <= 1)
        out += besagew(arm, t, z, lift + th + ab.pm.ROLL[0] + SEAM, st, wts, mats)
    return out


def besagew(C, t, z, lift, st, wts, mats):
    """Plain domed disc at (t, z), riveted through its centre by a boss with a short spike."""
    b = BESAGEW
    loc, nrm = C.point(t, z, lift), C.direction(t, z)
    u = nrm.orthogonal().normalized()
    w = nrm.cross(u)
    R, seg = st["besagew"], b["seg"]
    bm = bmesh.new()
    pole = bm.verts.new(loc + nrm * b["dome"])
    rings = []
    for j in range(1, b["rings"] + 1):
        rho = j / b["rings"]
        rings.append([bm.verts.new(loc + (u * math.cos(a) + w * math.sin(a)) * R * rho + nrm * b["dome"] * (1 - rho * rho))
                      for a in (2 * math.pi * i / seg for i in range(seg))])
    for i in range(seg):
        bm.faces.new((pole, rings[0][i], rings[0][(i + 1) % seg]))
    for a, c in zip(rings, rings[1:]):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], c[(i + 1) % seg], c[i]))
    pp.outward(bm, loc - nrm * 0.1)
    ab.rim(bm)
    ob = ab.obj(bm, "besagew", mats, wts)
    ab.harden(ob, st["thick"])
    bm = bmesh.new()
    top = loc + nrm * (b["dome"] + st["thick"])
    ab.rivet(bm, top, nrm, wts, r=b["boss"])
    r0, ln = b["spike"]
    q = nrm.to_track_quat("Z", "Y").to_matrix().to_4x4()
    cone = bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=r0, radius2=0.0, depth=ln,
                                 matrix=Matrix.Translation(top + nrm * (ln / 2 + 0.002)) @ q)
    dl = bm.verts.layers.deform.verify()
    for v in cone["verts"]:
        for g, x in wts.items():
            v[dl][ab.GROUPS.index(g)] = x
    for f in {f for v in cone["verts"] for f in v.link_faces}:
        f.material_index = 1
    return [ob, ab.obj(bm, "punta", mats)]


# ------------------------------------------------------------------ couter (rest pose)

def couter(body, rig, mats, st):
    """Articulated couter: cop (50/50) over lames that slide under it (book 4.4: same base, far-edge flare)."""
    C = ab.limb(body, rig, "LeftUpperArm", "LeftHand", (-0.13, 0.20))
    e, th, f = st["ease"], st["thick"], st["flare"]
    pc, sc, hw, hs = st["cop"]
    tc, hwr, tp = pc * D2R, hw * D2R, st["tip"] * D2R
    pd, pu = st["point"]
    pw = st["point_w"] * D2R
    lift = th + SEAM + LOW_LIFT            # the cop rides over the lame edges
    lt, dn_lift, nr = th, LOW_LIFT, LAME_ROWS
    turn = st.get("turn")
    if turn:    # first lames reach far under the cop (they overlap across the joint): upper lowest, lower over it
        lt, step = st["lame_thick"], st["lame_thick"] + st["seam"]
        dn_lift = max(LOW_LIFT, step if st["lames_up"] else 0.0)
        lift, nr = dn_lift + step, 2 * LAME_ROWS
    span = COP_SPAN * hwr
    xn = lambda t: (t - tc) / hwr  # noqa: E731
    half = lambda t: hs * max(0.0, 1 - xn(t) ** 2) ** 0.5  # noqa: E731
    tent = lambda t: max(0.0, 1 - abs(t - tp) / pw) ** 1.3  # noqa: E731
    cus = [tp + k * 0.55 * pw for k in (-1, 1)]
    cusp = lambda t: st["cusp"] * max(0.0, 1 - min(abs(t - c) for c in cus) / (0.18 * pw))  # noqa: E731
    top = lambda t: sc - half(t) - pu * tent(t)  # noqa: E731
    bot = lambda t: sc + half(t) + pd * tent(t) + cusp(t)  # noqa: E731
    tuck = lambda t: min(st["tuck"], 0.8 * half(t))  # noqa: E731  (lames above and below never meet at the sides)
    n, fh, fw = st["flutes"]
    rays = [math.radians(-30 + 60 * k / (n - 1)) if n > 1 else 0.0 for k in range(n)]
    sP = bot(tp)

    def flutes(t, s):          # fan out of the lower point, up the cop
        dx, ds = (t - tp) * FLUTE_RM, s - sP
        best = 0.0
        for a in rays:
            along = dx * math.sin(a) - ds * math.cos(a)
            if along <= 0.010:
                continue
            ww = fw * (0.5 + 0.5 * min(1.0, along / 0.04))
            perp = abs(dx * math.cos(a) + ds * math.sin(a))
            if perp < ww:
                best = max(best, smooth((along - 0.010) / 0.012) * (1 - perp / ww))
        return fh * best * smooth((s - top(t)) / 0.012)

    def cop_push(t, s, v):
        y = 2 * v - 1
        return e + lift + st["dome"] * (1 - xn(t) ** 2) * (1 - y * y) + flutes(t, s)
    sp = [tp, tp - pw, tp + pw] + (cus + [c + d * 0.18 * pw for c in cus for d in (-1, 1)] if st["cusp"] else [])
    bm, rows = cgrid(C, columns(tc - span, tc + span, 2 * span / COP_COLS, sp), top, bot, COP_ROWS, cop_push)
    pp.outward(bm, C.origin(0, sc))
    ab.rim(bm)
    wts = {"LeftUpperArm": 1 - st["share"], "LeftLowerArm": st["share"]}
    out = [ab.obj(bm, "copa", mats, wts)]
    cols = columns(tc - span, tc + span, 2 * span / LAME_COLS, sp)
    spots = []
    h, ov = st["lame_h"], st["overlap"]
    up_w, dn_w = {"LeftUpperArm": 1.0}, {"LeftLowerArm": 1.0}
    def reach(t, s_edge, sign):
        """s a first lame must reach under the cop edge s_edge so it still covers once the cop turns st['turn']
        (half the elbow flexion, Elbow_L/R key) about the bending axis (~Z through the elbow; the elbow point at
        ph 90 swings toward the hand); None near the axis (outer and inner sides), where the plates barely slide."""
        d = (C.r(t, sc) + e + lift) * math.sin(t)
        if d < st["axis_min"]:
            return None
        return d * math.tan(max(-1.3, min(1.3, math.atan2(s_edge, d) + sign * turn * D2R)))

    def deep(first, sign):     # the first lame's tucked edge, pushed to reach() but never past the cop's other edge
        if not turn:
            return first
        if sign > 0:
            return lambda t: first(t) if reach(t, top(t), 1) is None else max(first(t), min(reach(t, top(t), 1), bot(t) - 0.006))
        return lambda t: first(t) if reach(t, bot(t), -1) is None else min(first(t), max(reach(t, bot(t), -1), top(t) + 0.006))
    edge = top                 # lames above: far edge up the arm, flared over the next one up
    for k in range(st["lames_up"]):
        tk = tuck if k == 0 else (lambda t: min(ov, 0.8 * half(t)))
        hi = (lambda e_, tk: lambda t: e_(t) + tk(t))(edge, tk)
        hi = deep(hi, 1) if k == 0 else hi
        lo = (lambda e_: lambda t: e_(t) - h)(edge)
        bm, rows = cgrid(C, cols, lo, hi, nr,             # flare only past the plate above (none in the tuck)
                         lambda t, s, v, e_=edge: e + f * smooth((e_(t) - s) / h))
        pp.outward(bm, C.origin(0, sc))
        ab.rim(bm, rows["hi"] | rows["ends"])     # the ends run under the cop's side tips: no lip there
        out.append(ab.obj(bm, "lama_sup%d" % k, mats, up_w))
        spots += [(t, lo(t) + 0.4 * h, up_w, e + f * 0.6) for t in (cols[3], cols[-4])]
        edge = lo
    edge = bot                 # lames below: far edge down the forearm
    for k in range(st["lames_down"]):
        tk = tuck if k == 0 else (lambda t: min(ov, 0.8 * half(t)))
        lo = (lambda e_, tk: lambda t: e_(t) - tk(t))(edge, tk)
        lo = deep(lo, -1) if k == 0 else lo
        hi = (lambda e_: lambda t: e_(t) + h)(edge)
        bm, rows = cgrid(C, cols, lo, hi, nr,
                         lambda t, s, v, e_=edge: e + dn_lift + f * smooth((s - e_(t)) / h))
        pp.outward(bm, C.origin(0, sc))
        ab.rim(bm, rows["lo"] | rows["ends"])
        out.append(ab.obj(bm, "lama_inf%d" % k, mats, dn_w))
        spots += [(t, hi(t) - 0.4 * h, dn_w, e + dn_lift + f * 0.6) for t in (cols[3], cols[-4])]
        edge = hi
    ELBOW_EDGE[:] = [edge, tc - span, tc + span]
    for ob in out:
        ab.harden(ob, th if ob.name.startswith("copa") else lt)
    bm = bmesh.new()           # small rivets: the cop flanks (its pivots) and the lame ends
    for t in (tc - 0.80 * hwr, tc + 0.80 * hwr):
        ab.rivet(bm, C.point(t, sc, cop_push(t, sc, 0.5) + th), C.direction(t, sc), wts, r=0.0040)
    for t, s_, w, psh in spots:
        ab.rivet(bm, C.point(t, s_, psh + th), C.direction(t, s_), w, r=0.0032)
    out.append(ab.obj(bm, "remaches", mats))
    return out


def vambrace(body, rig, mats, st):
    C = ab.limb(body, rig, "LeftLowerArm", "LeftHand", (0.0, 0.31))
    e, th = st["ease"], st["thick"]
    s0, s1 = st["span"]
    g = math.pi - st["gap"] * D2R / 2
    tp, wp = st["point_at"] * D2R, st["point_w"] * D2R
    n, fh, fw = st["flutes"]
    fc, fs, conv = st["flute_c"] * D2R, st["flute_spread"] * D2R, st["converge"]
    a0s = [fc + fs * (2 * k / (n - 1) - 1) for k in range(n)] if n > 1 else [fc]

    plain = lambda t: (s0 - st["point"] * max(0.0, 1 - abs(t - tp) / wp) ** st["point_exp"]  # noqa: E731
                       + st["crook"] * max(0.0, -math.sin(t)) ** 2)
    if ELBOW_EDGE:             # under the couter's last lame; back to the plain top past its ends
        edge, t0, t1 = ELBOW_EDGE

        def top(t):
            w = smooth((t - t0 + 0.05) / 0.35) * smooth((t1 - t + 0.05) / 0.35)
            tt = min(max(t, t0), t1)
            return plain(t) + w * (edge(tt) - VAMB_TUCK - plain(t))
    else:
        top = plain

    def flutes(t, s):
        u = (s - s0) / (s1 - s0)
        best = 0.0
        for a0 in a0s:
            a = fc + (a0 - fc) * (1 - conv * u)
            w = fw * D2R * (1 - 0.35 * u)
            best = max(best, max(0.0, 1 - abs(t - a) / w))
        return fh * best * smooth((s - top(t) - 0.010) / 0.025) * smooth((s1 - s - 0.006) / 0.03)

    def push(t, s, v=0.0):
        u = max(0.0, (s - s0) / (s1 - s0) - st["flare_from"]) / (1 - st["flare_from"])
        return e + st["flare"] * u * u * (3 - 2 * u) + flutes(t, s)
    bm, rows = cgrid(C, columns(-g, g, 2 * g / BRAZAL_COLS, [tp, tp - wp, tp + wp]), top, lambda t: s1, ab.NG["s"],
                     push)
    pp.outward(bm, C.origin(0, (s0 + s1) / 2))
    ab.rim(bm)
    w = {"LeftLowerArm": 1.0}
    out = [ab.obj(bm, "brazal", mats, w)]
    if st["cuff"]:
        hc, cp, cf = st["cuff_h"], st["cuff_point"], st["cuff_flare"]
        base = push(0.0, s1) + th + SEAM
        cuff_hi = lambda t: s1 + hc + cp * max(0.0, 1 - abs(t) / (0.45 * math.pi)) ** 1.4  # noqa: E731
        bm, rows = cgrid(C, columns(-g, g, 2 * g / 90, [0.0]), lambda t: s1 - 0.010, cuff_hi, 8,
                         lambda t, s, v: base + cf * v ** 1.5)
        pp.outward(bm, C.origin(0, s1))
        ab.rim(bm)
        out.append(ab.obj(bm, "puno", mats, {"LeftLowerArm": 0.65, "LeftHand": 0.35}))
    for ob in out:
        ab.harden(ob, th)
    sw, sth = st["strap"]
    for k, sz in enumerate(st["straps"]):
        bm, rows = ab.grid(C, -math.pi, math.pi, 96, lambda t: sz - sw / 2, lambda t: sz + sw / 2, 1,
                           lambda t, s, v: push(t, s) + th + 0.0015)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        pp.outward(bm, C.origin(0, sz))
        for fc_ in bm.faces:
            fc_.material_index = 2
        ob = ab.obj(bm, "correa%d" % k, mats, w)
        ab.harden(ob, sth, clamp=False)
        out.append(ob)
    bm = bmesh.new()
    dl = bm.verts.layers.deform.verify()
    for sz in st["straps"]:
        pa.add_box(bm, C.point(math.pi, sz, push(math.pi, sz) + th + 0.004), (0.006, 0.020, sw * 1.5), 1,
                   C.direction(math.pi, sz))
    for v in bm.verts:
        v[dl][ab.GROUPS.index("LeftLowerArm")] = 1.0
    out.append(ab.obj(bm, "hebillas", mats))
    return out


# ------------------------------------------------------------------ assembly

def build(body, peto, rig, mats, styles, suffix="_m", keys=True):
    out = {}
    pg.reset_pose(rig)
    if "camisa" in styles:
        out["camisa"] = ab.shirt(body, rig, styles["camisa"], "gotica_camisa" + suffix, keys)
        ab.UNDER[:] = [out["camisa"]]
    if "hombreras" in styles:
        pg.reset_pose(rig)
        pg.pose_arms_down(rig, 1.0)
        out["hombreras"] = ab.finish(pauldron(body, peto, rig, mats, styles["hombreras"]),
                                     "gotica_hombreras" + suffix, body, rig, keys)
    pg.reset_pose(rig)
    if "coderas" in styles:
        out["coderas"] = ab.finish(couter(body, rig, mats, styles["coderas"]), "gotica_coderas" + suffix,
                                   body, rig, keys)
    if "brazales" in styles:
        out["brazales"] = ab.finish(vambrace(body, rig, mats, styles["brazales"]), "gotica_brazales" + suffix,
                                    body, rig, keys)
    for ob in out.values():
        weighted(ob)
    return out


def variant(seed):
    """One gothic arm set: (hombreras, coderas, brazales) styles; the silhouette moves."""
    r = random.Random(seed)
    j = lambda v, a: v + r.uniform(-a, a)  # noqa: E731
    edge = r.choice(EDGES)
    h = dict(HOMBRERA)
    h["lames"] = r.choice((2, 3, 3, 4))
    h["lame_h"] = j(38, 4) * (3 / h["lames"]) ** 0.75     # same reach down the arm whatever the count
    h["cap"] = (j(-38, 5), j(-22, 5), j(54, 8))
    h["reach"] = (j(64, 8), j(60, 8))
    h["stand"] = r.uniform(0.010, 0.028)
    h["dome"] = r.uniform(0.010, 0.026)
    h["crest"] = r.uniform(0.008, 0.016)
    h["bottom"] = r.choice(ab.BOTTOMS)
    h["drop"] = j(9, 5)
    h["flutes"] = (r.choice((5, 7)), r.uniform(0.0035, 0.0050), r.uniform(0.060, 0.080))
    h["top_flutes"] = r.choice((0.0, 0.5))
    h["flare"] = r.uniform(0.011, 0.016)
    h["edge"], h["teeth"] = edge, r.uniform(4.0, 8.0)
    h["besagew"] = r.choice((0.0, r.uniform(0.022, 0.032)))
    # the dropped wing's draws, kept so the vambrace variant of each seed does not move
    j(40, 2), j(0.0, 0.006), r.uniform(52, 72), r.uniform(0.072, 0.095), r.uniform(72, 88), r.uniform(8, 28)
    r.choice((5, 6, 7)), r.choice(("ondas", "liso")), r.uniform(0.035, 0.07), j(0.016, 0.005)
    r.uniform(0.35, 0.75), r.uniform(0.15, 0.50)
    rc = random.Random(seed * 7919 + 1)
    c = dict(CODERA)
    c["cop"] = (rc.uniform(64, 72), 0.0, rc.uniform(64, 74), rc.uniform(0.038, 0.050))
    c["point"] = (rc.uniform(0.020, 0.045), rc.uniform(0.0, 0.020))
    c["point_w"] = rc.uniform(30, 45)
    c["flutes"] = (rc.choice((3, 4, 5)), rc.uniform(0.0025, 0.0035), 0.0045)
    c["cusp"] = rc.choice((0.0, rc.uniform(0.005, 0.009)))
    c["lames_up"], c["lames_down"] = rc.choice((0, 1)), rc.choice((1, 2))
    b = dict(BRAZAL)
    b["span"] = (j(0.036, 0.005), j(0.235, 0.012))
    b["point"] = r.uniform(0.030, 0.060)
    b["point_w"] = r.uniform(55, 90)
    b["flutes"] = (r.choice((3, 5, 7)), r.uniform(0.0028, 0.0042), r.uniform(7, 11))
    b["converge"] = r.uniform(0.4, 0.8)
    b["flare"] = r.uniform(0.004, 0.012)
    b["straps"] = r.choice(((0.13,), (0.09, 0.185)))
    b["cuff"] = r.random() < 0.6
    b["cuff_point"] = r.uniform(0.018, 0.040)
    b["cuff_flare"] = r.uniform(0.006, 0.018)
    return dict(hombreras=h, coderas=c, brazales=b)


# ------------------------------------------------------------------ sheets

ALONE = {"hombreras": (1.44, 0.58), "coderas": (1.19, 0.58), "brazales": (1.06, 0.62)}    # pivot z, ortho
VIEWS = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
WORN = [[("puesto frente", pg.pose_arms_down, 0), ("puesto tres cuartos", pg.pose_arms_down, -35),
         ("puesto perfil", pg.pose_arms_down, -90), ("puesto espalda", pg.pose_arms_down, 180)],
        [("brazos adelante", ab.pose_forward, -60), ("codo doblado", ab.pose_bent, -100),
         ("codo doblado frente", ab.pose_bent, -30), ("brazos arriba", pg.pose_overhead, -35)]]


def pokes(body, peto, objs, label):
    for k, o in objs.items():
        res = [ab.poke(body, o)[0], ab.poke(peto, o)[0]]
        if k != "camisa":
            res.append(ab.poke(objs["camisa"], o)[0])
        print("poke %-22s %-10s body %4d  peto %4d  camisa %s" % (label, k, res[0], res[1],
                                                                  res[2] if len(res) > 2 else "-"))


def sheet(body, peto, rig, objs, path, tiles):
    os.makedirs(tiles, exist_ok=True)
    every = [body, peto] + list(objs.values())
    mods = ab.outlines(every)
    rows = []
    for p in ("hombreras", "coderas", "brazales"):
        for o in every:
            o.hide_render = o is not objs[p]
        pg.reset_pose(rig)
        pg.pose_arms_down(rig, 1.0)
        rows.append([ap.tile(rig, rz, "%s %s" % (p, lab), os.path.join(tiles, "%s%d.png" % (p, i)), *ALONE[p])
                     for i, (lab, rz) in enumerate(VIEWS)])
    for o in every:
        o.hide_render = False
    for r, row in enumerate(WORN):
        line = []
        for i, (lab, fn, rz) in enumerate(row):
            pg.reset_pose(rig)
            fn(rig, 1.0)
            pokes(body, peto, objs, lab)
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d%d.png" % (r, i)), 1.22, 1.0))
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    ab.drop_outlines(mods)


def variants_sheet(body, peto, rig, mats, base, path, tiles):
    os.makedirs(tiles, exist_ok=True)
    hidden = [o for k, o in base.items() if k != "camisa"]
    for o in hidden:
        o.hide_render = True
    rows = [[], []]
    for sd in VAR_SEEDS:
        st = variant(sd)
        objs = build(body, peto, rig, mats, st, "_v%d" % sd, keys=False)
        mods = ab.outlines([body, peto, base["camisa"]] + list(objs.values()))
        h, c, b = st["hombreras"], st["coderas"], st["brazales"]
        pg.pose_arms_down(rig, 1.0)
        pokes(body, peto, dict(objs, camisa=base["camisa"]), "var%d abajo" % sd)
        lab = "semilla %d: %d laminas, %s%s" % (sd, h["lames"], h["edge"], ", rodela" if h["besagew"] else "")
        rows[0].append(ap.tile(rig, -35, lab, os.path.join(tiles, "a%d.png" % sd), 1.22, 1.0))
        pg.reset_pose(rig)
        ab.pose_bent(rig, 1.0)
        pokes(body, peto, dict(objs, camisa=base["camisa"]), "var%d codo" % sd)
        lab = "codo: %d+%d laminas, %d estrias%s" % (c["lames_up"], c["lames_down"], c["flutes"][0],
                                                      ", puno" if b["cuff"] else "")
        rows[1].append(ap.tile(rig, -100, lab, os.path.join(tiles, "b%d.png" % sd), 1.22, 1.0))
        pg.reset_pose(rig)
        ab.drop_outlines(mods)
        for o in objs.values():
            bpy.data.objects.remove(o)
    for o in hidden:
        o.hide_render = False
    pg.stitch(rows, path)


def open_scene():
    bpy.ops.wm.open_mainfile(filepath=PETO_BLEND)
    body, rig, peto = bpy.data.objects["humano_m"], bpy.data.objects["humano_m_rig"], bpy.data.objects[gp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    body.hide_render = False
    return body, rig, peto, list(peto.data.materials[:3])


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    body, rig, peto, mats = open_scene()
    objs = build(body, peto, rig, mats, dict(camisa=ab.CAMISA, hombreras=HOMBRERA, coderas=CODERA, brazales=BRAZAL),
                 keys="nokeys" not in args)
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    if "nosheet" not in args:
        sheet(body, peto, rig, objs, SHEET, os.path.join(ap.OUT, "_tiles_gotica_brazos"))
    if "novar" not in args:
        variants_sheet(body, peto, rig, mats, objs, SHEET_VAR, os.path.join(ap.OUT, "_tiles_gotica_brazos_var"))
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
