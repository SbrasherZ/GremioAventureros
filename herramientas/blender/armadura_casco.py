"""Heavy armour helmet (casco), procedural: an open-faced burgonet adapted to the anime isekai look.

    blender --background --factory-startup --python armadura_casco.py -- [var] [export] [nosheet]

Needs salida/Armaduras/tela_m.blend (the whole kit; run the chain up to armadura_tela.py first):
the helmet is worn with the full kit on the sheets.

Frame: a sphere of directions around the skull centre HEAD_C, azimuth t (0 = front, i.e. -Y; + toward
the character's left, +X) and elevation e (0 = level, 90 = top). The head skin is measured with rays
(ab.Cover) and every plate is a clean grid at a push over that map:
- bowl: from the face opening edge (BOWL_EDGE, a function of t) up to the top, a brow band of light
  steel with lining rivets on its lower edge;
- peak: a brim over the eyes, pointed in the middle;
- comb: a fin along the top from the brow to the nape (single or triple);
- cheek pieces: hang under the bowl over the ears and cheeks, the face stays clear;
- neck guard: lames flaring out at the back, so long hair falls out under them.
The helmet is hollow with room for squashed hair (STYLE ease): in Unity the hair above the bowl edge is
pulled inside the shell and what hangs below the rim falls from inside it; see squash_hair(), the same rule for every helmet.
Rigid: 100 % Head, no body shape keys. STYLE holds every number; variant(seed) changes the silhouette.
Out: salida/Armaduras/casco_m.blend/.fbx and docs/galeria/personajes/casco.png, casco_variantes.png.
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
from mathutils import Matrix, Vector  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, tree, grid, rim, obj, harden, rivet, join, outlines, poke)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify)
import armadura_peto_mcp as pm  # noqa: E402  (sharpen)
import armadura_peto_placas as pp  # noqa: E402  (NAME, outward, world_uv)
import personajes_galeria as pg  # noqa: E402  (GAL, reset_pose, stitch, rotw)

KIT_BLEND = os.path.join(ap.OUT, "tela_m.blend")
NAME = "casco_m"
KIT_NAMES = ("camisa_m", "hombreras_m", "coderas_m", "brazales_m", "pantalon_m", "faldar_m",
             "rodilleras_m", "grebas_m", "faja_m", "faldon_m")
HAIR_DIR = os.path.join(DIR, "salida", "Personajes")
HAIR_COL = (0.09, 0.05, 0.03, 1.0)   # linear brown for the hair on the sheets
D2R = math.pi / 180
HEAD_C = Vector((0.0, 0.03, 1.68))   # skull centre (between the ears, eye level + 3 cm); rays start here
RAY_LIM = 0.17                       # farther hits belong to the shoulders or the breastplate

# ------------------------------------------------------------------ style (every number named)
CASCO = dict(
    ease=0.016,         # shell over the skin: room for squashed hair + lining (m)
    thick=0.005,        # steel thickness (m)
    # face opening / bowl lower edge: elevation (deg) at azimuth knots (deg), smooth in between
    edge=((0, 7), (35, 5), (62, -10), (100, -14), (140, -26), (180, -28)),
    band=7,             # brow band height above the edge (deg); 0 = none
    band_rivets=14,     # lining rivets along the band (per half, front to back)
    peak=0.038,         # brim reach at the centre (m); 0 = none
    peak_span=72,       # brim reaches to this azimuth on each side (deg)
    peak_tilt=22,       # brim slopes down by this much (deg)
    peak_point=0.016,   # extra reach at the very centre (anime point) (m)
    comb="single",      # COMBS
    comb_h=0.024,       # comb height over the top (m)
    comb_span=(6, -24), # comb runs from this elevation at the front, over the top, to this one at the back (deg)
    comb_w=0.016,       # comb base width (m); the top edge is about a quarter of it
    cheeks="big",       # CHEEKS
    cheek_t=(48, 112),  # cheek piece azimuth span: front edge, back edge (deg)
    cheek_low=-60,      # lowest elevation of the cheek piece (deg)
    cheek_front_low=-44,  # elevation of the front lower corner (deg)
    cheek_back_low=-30,   # elevation of the back lower corner (deg)
    lames=2,            # neck guard lames
    lame_h=13,          # lame height (deg of elevation)
    lame_ov=3,          # lame overlap (deg)
    lame_t=108,          # neck guard spans |t| >= this (deg)
    flare=0.024,        # each lame stands this much further out at its bottom edge (m)
)
COMBS = ("none", "single", "triple")
CHEEKS = ("none", "small", "big")
NG = dict(t=120, e=30, peak=8, comb=60, cheek_t=18, cheek_e=14, lame_t=40, lame_e=5)
SEAM = ab.SEAM
CHEEK_DEEP = 0.35
COMB_PROFILE = ((-0.5, -0.15), (-0.5, 0.0), (-0.32, 0.55), (-0.14, 0.9), (0.0, 1.0),
                (0.14, 0.9), (0.32, 0.55), (0.5, 0.0), (0.5, -0.15))   # blade section: (across / width, up / height)
COMB_SIDE = 16      # side combs of the triple comb lean this much off the top (deg)
COMB_SIDE_H = 0.55  # and are this much of the main comb (height and width)   # the cheek piece is deepest at this fraction from its front edge


# ------------------------------------------------------------------ frame and measuring

def direction(t, e):
    return Vector((math.sin(t) * math.cos(e), -math.cos(t) * math.cos(e), math.sin(e)))


def head_faces(body):
    """Faces mostly weighted to Head or Neck (skin, face, ears), not the shoulders."""
    idx = {g.index for g in body.vertex_groups if g.name in ("Head", "Neck")}
    w = [sum(g.weight for g in v.groups if g.group in idx) for v in body.data.vertices]
    return lambda vs: sum(w[i] for i in vs) / len(vs) > 0.5


def measure(body):
    ts = np.radians(np.arange(-180, 180.1, 4))
    es = np.radians(np.arange(-76, 90.1, 3))
    return ab.Cover(lambda t, e: HEAD_C, direction, ts, es, [(ab.tree(body, head_faces(body)), RAY_LIM)],
                    wrap_t=True, n=(2, 2))


def knots(pairs):
    """Smooth (cosine) interpolation of (|t| deg, value) knots, symmetric in t; returns f(t rad)."""
    xs = [p[0] for p in pairs]
    ys = [p[1] for p in pairs]

    def f(t):
        a = abs(math.degrees(math.atan2(math.sin(t), math.cos(t))))
        for (x0, y0), (x1, y1) in zip(zip(xs, ys), zip(xs[1:], ys[1:])):
            if a <= x1:
                u = (a - x0) / (x1 - x0)
                u = 0.5 - 0.5 * math.cos(math.pi * u)
                return y0 + (y1 - y0) * u
        return ys[-1]
    return f


# ------------------------------------------------------------------ plates

def bowl(C, st, mats):
    e, th = st["ease"], st["thick"]
    edge = knots(st["edge"])
    lo = lambda t: edge(t) * D2R  # noqa: E731
    out = []
    bm, rows = ab.grid(C, -math.pi, math.pi, NG["t"], lo, lambda t: 90 * D2R, NG["e"], lambda t, z, v: e)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)    # close the back seam and the pole
    pp.outward(bm, HEAD_C)
    ab.rim(bm)
    out.append(ab.obj(bm, "cuenco", mats, {"Head": 1.0}))
    if st["band"]:
        hi = lambda t: lo(t) + st["band"] * D2R  # noqa: E731
        bm, rows = ab.grid(C, -math.pi, math.pi, NG["t"], lambda t: lo(t) + 0.6 * D2R, hi, 3,
                           lambda t, z, v: e + th + 0.0008)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        pp.outward(bm, HEAD_C)
        for f in bm.faces:
            f.material_index = 1
        ab.rim(bm)
        out.append(ab.obj(bm, "banda", mats, {"Head": 1.0}))
    for ob in out:
        ab.harden(ob, th)
    if st["band"]:
        for f in out[-1].data.polygons:
            f.material_index = 1
    bm = bmesh.new()
    n = st["band_rivets"]
    for s in (1, -1):
        for k in range(n):
            t = s * (8 + (172 - 8) * k / max(1, n - 1)) * D2R
            z = lo(t) + 0.5 * st["band"] * D2R if st["band"] else lo(t) + 3 * D2R
            push = e + th + (th + 0.0008 if st["band"] else 0)
            ab.rivet(bm, C.point(t, z, push), C.direction(t, z), {"Head": 1.0}, r=ab.RIVET_R * 0.8)
    out.append(ab.obj(bm, "remaches", mats))
    return out


def peak(C, st, mats):
    """Brim over the eyes: from the bowl edge out, sloping down, pointed at the centre."""
    if not st["peak"]:
        return []
    e, th = st["ease"], st["thick"]
    edge = knots(st["edge"])
    span = st["peak_span"] * D2R
    tilt = st["peak_tilt"] * D2R
    bm = bmesh.new()
    cols = []
    for i in range(NG["t"] // 2 + 1):
        t = -span + 2 * span * i / (NG["t"] // 2)
        u = abs(t) / span
        reach = st["peak"] * math.cos(0.5 * math.pi * u) ** 0.7 + st["peak_point"] * max(0.0, 1 - u / 0.25) ** 2
        z = edge(t) * D2R
        root = C.point(t, z, e - 0.002)            # starts just inside the rolled edge
        out_d = Vector((math.sin(t), -math.cos(t), 0)) * math.cos(tilt) - Vector((0, 0, 1)) * math.sin(tilt)
        cols.append([bm.verts.new(root + out_d * (0.002 + reach) * j / NG["peak"]) for j in range(NG["peak"] + 1)])
    for a, b in zip(cols, cols[1:]):
        for j in range(NG["peak"]):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    bm.normal_update()
    if sum(f.normal.z for f in bm.faces) < 0:      # top side up
        for f in bm.faces:
            f.normal_flip()
    root_vs = {c[0] for c in cols}
    ab.rim(bm, root_vs)
    ob = ab.obj(bm, "visera", mats, {"Head": 1.0})
    ab.harden(ob, th)
    return [ob]


def comb(C, st, mats):
    """Comb(s) along the top from the brow to the nape: a blade with a flared base (it grows out of the
    bowl, like a raised comb, not a wire), highest over the crown. Triple: two lower side combs."""
    if st["comb"] == "none":
        return []
    e, th = st["ease"], st["thick"]
    e0, e1 = st["comb_span"][0] * D2R, (180 - st["comb_span"][1]) * D2R     # arc parameter over the top
    out = []
    tilts = (0.0,) if st["comb"] == "single" else (0.0, -COMB_SIDE, COMB_SIDE)
    for k, beta in enumerate(tilts):
        h = st["comb_h"] * (1.0 if k == 0 else COMB_SIDE_H)
        w = st["comb_w"] * (1.0 if k == 0 else COMB_SIDE_H)
        R = Matrix.Rotation(beta * D2R, 3, "Y")
        bm = bmesh.new()
        cols = []
        for i in range(NG["comb"] + 1):
            a = e0 + (e1 - e0) * i / NG["comb"]
            t, z = (0.0, a) if a <= 90 * D2R else (math.pi, math.pi - a)
            d = R @ direction(t, z)
            t, z = math.atan2(d.x, -d.y), math.asin(max(-1.0, min(1.0, d.z)))
            base = C.point(t, z, e + th - 0.002)
            n = d.normalized()
            side = n.cross(Vector((0, 1, 0)))       # across the comb (n never points along Y here)
            side = side.normalized() if side.x >= 0 else -side.normalized()
            u = (a - e0) / (e1 - e0)
            hh = h * math.sin(math.pi * min(1.0, u * 1.12)) ** 0.6     # rises fast at the brow, sweeps back
            ring = [bm.verts.new(base + side * (w * x * (0.3 + 0.7 * min(1.0, hh / max(h, 1e-6)))) + n * hh * y)
                    for x, y in COMB_PROFILE]
            cols.append(ring)
        for p, q in zip(cols, cols[1:]):
            for j in range(len(COMB_PROFILE) - 1):
                bm.faces.new((p[j], q[j], q[j + 1], p[j + 1]))
        pp.outward(bm, HEAD_C)
        out.append(ab.obj(bm, "cresta%d" % k, mats, {"Head": 1.0}))
    return out


def cheeks(C, st, mats):
    """Cheek pieces under the bowl edge (tucked), over ears and cheeks, rounded bottom pointing forward."""
    if st["cheeks"] == "none":
        return []
    e, th = st["ease"], st["thick"]
    edge = knots(st["edge"])
    t0, t1 = (a * D2R for a in st["cheek_t"])
    low, flo = st["cheek_low"], st["cheek_front_low"]
    if st["cheeks"] == "small":
        t1 = t0 + 0.6 * (t1 - t0)
        low, flo = 0.6 * low, 0.6 * flo
    tuck = 7 * D2R

    back = st["cheek_back_low"] * (0.6 if st["cheeks"] == "small" else 1.0)

    def lo(t):
        u = (abs(t) - t0) / (t1 - t0)          # 0 front edge, 1 back edge
        if u < CHEEK_DEEP:                     # front corner down to the deepest point, then up to the back
            w = 0.5 - 0.5 * math.cos(math.pi * u / CHEEK_DEEP)
            return (flo + (low - flo) * w) * D2R
        w = 0.5 - 0.5 * math.cos(math.pi * (u - CHEEK_DEEP) / (1 - CHEEK_DEEP))
        return (low + (back - low) * w) * D2R

    hi = lambda t: edge(t) * D2R + tuck  # noqa: E731
    base = e - th - SEAM
    out = []
    for s in (1, -1):
        a, b = (t0, t1) if s > 0 else (-t1, -t0)
        bm, rows = ab.grid(C, a, b, NG["cheek_t"], lo, hi, NG["cheek_e"],
                           lambda t, z, v: base + 0.004 * (1 - v))
        pp.outward(bm, HEAD_C)
        ab.rim(bm, rows["hi"])
        out.append(ab.obj(bm, "carrillera%d" % (s > 0), mats, {"Head": 1.0}))
    for ob in out:
        ab.harden(ob, th)
    return out


def neck_guard(C, st, mats):
    """Lames flaring out at the back: a straight cone from the bowl edge, each tucked under the one above."""
    if not st["lames"]:
        return []
    e, th = st["ease"], st["thick"]
    edge = knots(st["edge"])
    ta = st["lame_t"] * D2R
    h, ov = st["lame_h"] * D2R, st["lame_ov"] * D2R
    out = []
    for k in range(st["lames"]):
        hi = lambda t, k=k: edge(t) * D2R + ov - k * (h - ov)  # noqa: E731
        lo = lambda t, k=k: hi(t) - h  # noqa: E731

        def push(t, z, v, k=k):
            r0 = C.r(t, edge(t) * D2R)
            drop = (edge(t) * D2R - z) / h                  # lames below the edge, in lame heights
            want = r0 + e + st["flare"] * max(0.0, drop) - (th + SEAM) * v    # top row tucked under the plate above
            return want - C.r(t, z)
        bm, rows = ab.grid(C, ta, 2 * math.pi - ta, NG["lame_t"], lo, hi, NG["lame_e"], push)
        pp.outward(bm, HEAD_C)
        ab.rim(bm, rows["hi"])
        out.append(ab.obj(bm, "nuca%d" % k, mats, {"Head": 1.0}))
    for ob in out:
        ab.harden(ob, th)
    return out


# ------------------------------------------------------------------ assembly

def build(body, rig, mats, st, name=NAME, C=None):
    pg.reset_pose(rig)
    C = C or measure(body)
    ab.GROUPS = ("Head",)
    parts = bowl(C, st, mats) + peak(C, st, mats) + comb(C, st, mats) + cheeks(C, st, mats) + neck_guard(C, st, mats)
    ob = ab.join(parts, name)
    pm.sharpen(ob)
    pp.world_uv(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    me = ob.data
    lone = sum(1 for v in me.vertices if sum(g.weight for g in v.groups) < 1e-4)
    assert lone == 0, "%s: %d unweighted verts" % (name, lone)
    print("%s: %d verts, %d tris" % (name, len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons)))
    return ob


def variant(seed):
    r = random.Random(seed)
    j = lambda v, a: v + r.uniform(-a, a)  # noqa: E731
    s = dict(CASCO)
    s["comb"] = r.choice(COMBS + ("single",))
    s["comb_h"] = r.uniform(0.012, 0.040)
    s["cheeks"] = r.choice(CHEEKS + ("big",))
    s["peak"] = r.choice((0.0, r.uniform(0.020, 0.050)))
    s["peak_point"] = r.choice((0.0, 0.010, 0.020))
    s["peak_tilt"] = j(18, 8)
    s["lames"] = r.choice((1, 2, 3))
    s["flare"] = r.uniform(0.010, 0.026)
    s["band"] = r.choice((0, 7, 10))
    s["edge"] = tuple((a, j(b, 3)) for a, b in CASCO["edge"])
    return s


# ------------------------------------------------------------------ hair under the helmet (same rule as Unity)

TUCK_MARGIN = 0.004     # squashed hair stays this far inside the shell (m)
TUCK_SLOPE = 0.35       # below the rim hair may spread out this much (m) per m it hangs below it
TUCK_SOFT = 0.012       # soft clamp width (m): no crease where the hair meets that cone
TUCK_BAND = 0.015       # the clamp starts this far above the rim (m): where the rim steps (a lame's end) the
                        # sampled rim is a bit low and a lock poked out between the samples
RIM_BINS = 120          # rim sampled every 3 deg of azimuth around the neck axis
RIM_E = (80, -85)       # scanned from the crown down in 1 deg steps: the first miss is the rim (not a bevor under it)


def rim_fn(bvh, c, up, u, w):
    """(horizontal radius, height) of the helmet's lower rim, inner side, from c by azimuth a around up."""
    def d(a, e):
        return (u * math.cos(a) + w * math.sin(a)) * math.cos(e) + up * math.sin(e)

    def hit(a, e):
        h = bvh.ray_cast(c, d(a, e), 0.5)
        return h[3] if h[0] is not None else None

    pts = []
    for k in range(RIM_BINS):
        a = 2 * math.pi * k / RIM_BINS
        lo = None
        for e in range(RIM_E[0], RIM_E[1] - 1, -1):
            if hit(a, e * D2R) is None:
                if lo is not None:
                    break
            else:
                lo = e * D2R
        assert lo is not None, "helmet not hit at azimuth %d" % k
        a0, a1 = lo, lo - D2R                       # hit / miss: bisect the edge
        for _ in range(8):
            m = (a0 + a1) / 2
            a0, a1 = (m, a1) if hit(a, m) is not None else (a0, m)
        r = hit(a, a0)
        pts.append((r * math.cos(a0), r * math.sin(a0)))

    def rim(a):
        x = (a / (2 * math.pi)) % 1.0 * RIM_BINS
        k = int(x)
        f = x - k
        (r0, h0), (r1, h1) = pts[k % RIM_BINS], pts[(k + 1) % RIM_BINS]
        return r0 + (r1 - r0) * f, h0 + (h1 - h0) * f
    return rim


def squash_hair(hair, helmet, margin=TUCK_MARGIN, plate=None, rig=None):
    """Hair under a helmet, as a real one presses it (same rule as HeavyArmour.TuckHair in Unity), for every helmet:
    1) below the rim's height (from TUCK_BAND above it), hair may not spread wider (around the neck axis) than the rim's inner side
       plus TUCK_SLOPE per metre it hangs below it: what hung out in a bulge under the tail now falls from
       inside it and spreads back to its own shape further down (soft clamp: no crease);
    2) then every vertex whose ray from the skull centre crosses the helmet is pulled inside it;
    3) with plate (the breastplate), the hair left below lies over it instead of through it (drape_hair).
    Rest pose; mesh = world space; the neck axis is Neck -> Head of rig (default: the hair's parent), as in Unity.
    HEAD_C is read at call time (femenina_casco points it at the female skull)."""
    rig = rig or hair.parent
    bones = rig.data.bones
    up = (bones["Head"].head_local - bones["Neck"].head_local).normalized()
    u = up.cross(Vector((0, 1, 0))).normalized()
    w = up.cross(u)
    c = HEAD_C
    bvh = ab.tree(helmet)
    rim = rim_fn(bvh, c, up, u, w)
    mw, mi = hair.matrix_world, hair.matrix_world.inverted()
    for v in hair.data.vertices:
        p = mw @ v.co
        rel = p - c
        h = rel.dot(up)
        hv = rel - up * h
        rho = hv.length
        if rho > 1e-6:
            rr, hr = rim(math.atan2(hv.dot(w), hv.dot(u)))
            drop = hr - h
            if drop > -TUCK_BAND:
                cap = rr - margin + TUCK_SLOPE * max(0.0, drop)
                x = rho - (cap - TUCK_SOFT)
                if x > 0:
                    p = c + up * h + hv * ((cap - TUCK_SOFT * math.exp(-x / TUCK_SOFT)) / rho)
        d = p - c
        L = d.length
        if L > 1e-6:
            hit = bvh.ray_cast(c, d / L, L)
            if hit[0] is not None:
                p = c + d / L * max(0.0, hit[3] - margin)
        v.co = mi @ p
    if plate is not None:
        drape_hair(hair, plate, rig)


DRAPE_BINS = 72         # every 5 deg around the neck axis
DRAPE_DZ = 0.01         # rows every 1 cm...
DRAPE_TOP = 0.06        # ...from this far above the Neck joint (m)...
DRAPE_ROWS = 60         # ...down to the waist
DRAPE_K = 1.5           # hair this far above a plate's edge must clear it by (edge radius - K x height): it falls over it
DRAPE_MARGIN = 0.008    # hair lies this far out over the plate (m)
DRAPE_SOFT = 0.008      # soft clamp width (m), as TUCK_SOFT


def drape_hair(hair, plate, rig):
    """Hair lying on the plate instead of through it (sheets only: the hair here has no bones). Rays from outside toward the
    vertical axis through Neck give the plate's outer radius by height and azimuth; each row also keeps what a lower edge
    demands (minus DRAPE_K per metre above it), so hair passes over the gorget's edge gradually. Hair inside that is
    pushed out horizontally (soft). Unity does it with physics instead: HeavyArmour.LayHairOnPlates + HairSpring.Settle.
    shortcut: peto only, a convex shell; the pauldrons have a gap by the neck that this envelope would fill (Unity covers them)."""
    o = rig.data.bones["Neck"].head_local
    bvh = ab.tree(plate)
    z0 = o.z + DRAPE_TOP
    out = [Vector((math.cos(2 * math.pi * k / DRAPE_BINS), math.sin(2 * math.pi * k / DRAPE_BINS), 0)) for k in range(DRAPE_BINS)]
    env = [[0.0] * DRAPE_BINS for _ in range(DRAPE_ROWS)]
    for j in reversed(range(DRAPE_ROWS)):           # from the bottom up: a row carries the edges below it
        c = Vector((o.x, o.y, z0 - j * DRAPE_DZ))
        for k, d in enumerate(out):
            hit = bvh.ray_cast(c + d * 0.5, -d, 0.5)
            r = 0.5 - hit[3] if hit[0] is not None else 0.0
            below = env[j + 1][k] - DRAPE_K * DRAPE_DZ if j + 1 < DRAPE_ROWS else 0.0
            env[j][k] = max(r, below)
    # a rolled rim (5 mm) falls between 1 cm rows and showed through the hair as a light line: keep the neighbours' max
    env = [[max(env[jj][kk % DRAPE_BINS] for jj in range(max(0, j - 1), min(DRAPE_ROWS, j + 2)) for kk in (k - 1, k, k + 1))
            for k in range(DRAPE_BINS)] for j in range(DRAPE_ROWS)]

    def envelope(z, a):
        y = (z0 - z) / DRAPE_DZ
        lift = 0.0
        if y < 0:                                   # above the top row: what the top row demands, fading
            lift, y = -y * DRAPE_DZ * DRAPE_K, 0.0
        if y > DRAPE_ROWS - 1:
            return 0.0
        x = (a / (2 * math.pi)) % 1.0 * DRAPE_BINS
        j, k = int(y), int(x)
        fy, fx = y - j, x - k
        j1, k1 = min(j + 1, DRAPE_ROWS - 1), (k + 1) % DRAPE_BINS
        k %= DRAPE_BINS
        top = env[j][k] + (env[j][k1] - env[j][k]) * fx
        bot = env[j1][k] + (env[j1][k1] - env[j1][k]) * fx
        return top + (bot - top) * fy - lift

    mw, mi = hair.matrix_world, hair.matrix_world.inverted()
    for v in hair.data.vertices:
        p = mw @ v.co
        hv = Vector((p.x - o.x, p.y - o.y, 0))
        rho = hv.length
        e = envelope(p.z, math.atan2(hv.y, hv.x))
        if e <= 0 or rho < 1e-6:
            continue
        floor = e + DRAPE_MARGIN
        x = floor + DRAPE_SOFT - rho
        if x > 0:
            v.co = mi @ (p + hv * ((floor + DRAPE_SOFT * math.exp(-x / DRAPE_SOFT)) / rho - 1))



def load_hair(style, rig):
    """Import pelo_<style>_m.fbx and rebind it to the kit rig (same skeleton, 100 % Head)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(HAIR_DIR, "pelo_%s_m.fbx" % style))
    new = [o for o in bpy.data.objects if o not in before]
    hair = next(o for o in new if o.type == "MESH")
    hair.parent = None
    hair.matrix_world = Matrix.Identity(4)
    hair.data.transform(Matrix.Rotation(math.pi, 4, "Z"))    # the FBX faces Unity's front (+Y here): turn back
    for m in hair.data.materials:                          # textures are not embedded: a plain brown reads
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        for lk in list(bsdf.inputs["Base Color"].links):
            m.node_tree.links.remove(lk)
        bsdf.inputs["Base Color"].default_value = HAIR_COL
    for m in hair.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    for o in new:
        if o is not hair:
            bpy.data.objects.remove(o)
    hair.parent = rig
    return hair


# ------------------------------------------------------------------ sheets

def open_scene():
    bpy.ops.wm.open_mainfile(filepath=KIT_BLEND)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_m"], ob["humano_m_rig"], ob[pp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    body.hide_render = False
    kit = [ob[n] for n in KIT_NAMES if n in ob] + [peto]
    return body, rig, kit, list(peto.data.materials[:3])


HEAD_VIEW = (1.66, 0.55)    # pivot z, ortho of the head close-ups


def sheet(body, rig, kit, helmet, path, tiles, hairs=("despeinado", "melena", "coletas")):
    """Row 1: the helmet alone (front, 3/4, side, back); row 2: worn with a hair style each (squashed)
    and the whole kit."""
    os.makedirs(tiles, exist_ok=True)
    pg.reset_pose(rig)
    others = [body] + kit
    for o in others:
        o.hide_render = True
    mods = ab.outlines([helmet])
    row1 = [ap.tile(rig, rz, "casco %s" % lab, os.path.join(tiles, "a%d.png" % i), *HEAD_VIEW)
            for i, (lab, rz) in enumerate((("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)))]
    ab.drop_outlines(mods)
    for o in others:
        o.hide_render = False
    row2 = []
    for i, style in enumerate(hairs):
        hair = load_hair(style, rig)
        squash_hair(hair, helmet, plate=bpy.data.objects[pp.NAME])
        mods = ab.outlines([body, helmet, hair] + kit)
        row2.append(ap.tile(rig, (-35, -90, 150)[i], "pelo %s" % style, os.path.join(tiles, "b%d.png" % i), *HEAD_VIEW))
        ab.drop_outlines(mods)
        bpy.data.objects.remove(hair)
    mods = ab.outlines([body, helmet] + kit)
    row2.append(ap.tile(rig, -30, "puesto", os.path.join(tiles, "c.png"), 0.95, 1.95))
    ab.drop_outlines(mods)
    pg.stitch([row1, row2], path)


def variants_sheet(body, rig, kit, mats, base, C, path, tiles, seeds=range(1, 9)):
    os.makedirs(tiles, exist_ok=True)
    base.hide_render = True
    for o in kit:
        o.hide_render = True
    rows = [[], []]
    for i, sd in enumerate(seeds):
        ob = build(body, rig, mats, variant(sd), "%s_v%d" % (NAME, sd), C)
        mods = ab.outlines([body, ob])
        rows[i // 4].append(ap.tile(rig, -35, "variante %d" % sd, os.path.join(tiles, "v%d.png" % sd), *HEAD_VIEW))
        ab.drop_outlines(mods)
        bpy.data.objects.remove(ob)
    base.hide_render = False
    for o in kit:
        o.hide_render = False
    pg.stitch(rows, path)


def main(args):
    body, rig, kit, mats = open_scene()
    C = measure(body)
    helmet = build(body, rig, mats, CASCO, NAME, C)
    allp = os.path.join(ap.OUT, "casco_kit_m.blend")
    bpy.ops.wm.save_as_mainfile(filepath=allp)
    if "nosheet" not in args:
        sheet(body, rig, kit, helmet, os.path.join(pg.GAL, "casco.png"), os.path.join(ap.OUT, "_tiles_casco"))
    if "var" in args:
        variants_sheet(body, rig, kit, mats, helmet, C, os.path.join(pg.GAL, "casco_variantes.png"),
                       os.path.join(ap.OUT, "_tiles_casco_var"))
    if "export" in args:
        bpy.ops.wm.open_mainfile(filepath=allp)
        for o in list(bpy.data.objects):
            if o.type == "MESH" and o.name != NAME:
                bpy.data.objects.remove(o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
        rig = bpy.data.objects["humano_m_rig"]
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        ap.export(rig, [bpy.data.objects[NAME]], fbx)
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
