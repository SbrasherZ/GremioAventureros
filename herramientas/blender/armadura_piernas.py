"""Heavy armour leg pieces, procedural, in the method of armadura_brazos.py: black cloth trousers
(pantalon), faulds with tassets (faldar), knee cops with cuisses (rodilleras) and greaves with
sabatons (grebas).

    blender --background --factory-startup --python armadura_piernas.py [-- piece... nokeys nosheet var export]

Needs salida/Armaduras/brazos_m.blend (run armadura_brazos.py first): the legs are measured against
the body, the shirt and the breastplate and worn with the arm pieces on the sheets.

Same cover maps as the arms (rays from an axis, smoothed, never below the raw hits), four frames:
- Hips (faulds): horizontal rays around the torso axis, cast inward from outside so the hit is the
  outer hull (the legs never pull it in), then made to hang (never narrower going down). Lames hang
  from the breastplate's bottom edge, which is found with the same rays; the top lame tucks under it.
- Thigh, knee, shin (tassets, cuisse, knee cop, greave): around each leg segment's axis, angle ph
  (0 = front, +90 = outer side) and height s above the knee joint. Only the left side's faces.
- Foot (sabatons): around an axis from the ankle to the toes inside the foot, ph 0 = up.
Every plate is rigid on one bone except the knee cop (half thigh, half shin): mixed weights collapse
in big rotations with linear blend skinning. STYLE dicts hold the shapes; variant(seed) jitters them.
Left side built, right mirrored. Out: salida/Armaduras/{pantalon,faldar,rodilleras,grebas}_m.blend/.fbx
and sheets in docs/galeria/personajes/.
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
from mathutils import Matrix, Vector, noise  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, grid, polar, rim, obj, rivet, finish, shirt cloth, poke)
import armadura_pesada as ap  # noqa: E402  (tile, export, verify)
import armadura_peto as pa  # noqa: E402  (copy_body_keys)
import armadura_peto_mcp as pm  # noqa: E402  (ROLL, sharpen)
import armadura_peto_placas as pp  # noqa: E402  (outward, harden, roll)
import personajes_galeria as pg  # noqa: E402

ARMS_BLEND = os.path.join(ap.OUT, "brazos_m.blend")
PIECES = ("pantalon", "faldar", "rodilleras", "grebas")
ARM_PIECES = ("camisa_m", "hombreras_m", "coderas_m", "brazales_m")
UNDER = []          # the trousers, once built: the plates are measured over them
ab.GROUPS = ab.GROUPS + ("Hips", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes")   # ab.obj/weigh/rivet index this tuple
D2R = ab.D2R
SEAM = ab.SEAM
AXIS = (0.0, 0.04)              # torso axis (x, y), as the breastplate's
PETO_T = pp.STYLE["thick"]
HANG_TAPER = 0.35              # faulds hull: may close in this much per metre going down (0 = straight box)
RIDGE_TOL = 0.003               # skin bumps up to this high are smoothed out of the leg covers
LIFT = pm.ROLL[0]               # rolled rims stand this far out: plates over a rim clear it too

# ------------------------------------------------------------------ styles (one design each)
PANTALON = dict(
    ease=0.004, over=0.008,      # off the skin; extra at the waist so it rides over the shirt hem
    waist=1.00, cuff=0.15,       # straight cuts: waist z (under the faulds), ankle z (inside the greaves)
    folds=0.0024, knee=1.2,      # wrinkle depth (horizontal rings), extra bunching behind the knee
    hem=(0.0015, 0.004), thick=0.0015,
)
ESCARCELA = dict(                # tassets: hang from the faulds over the front of each thigh
    span=(-38, 108),             # ph (deg) inner and outer edge
    lames=3, lame_h=0.072, overlap=0.016,
    tuck=0.022,                  # top reaches this far up under the faulds' bottom
    stand=0.016, flare=0.014,    # off the thigh; each lame stands further out at its bottom edge
    step=0.004,                  # and each lower lame starts this much further out (they splay)
    bottom="round", drop=0.022,  # bottom outline of the last lame (BOTTOMS) and its depth (m)
    share=(1.0, 1.0, 1.0),       # UpperLeg share per lame (rest Hips): 1 = rides with the thigh
    follow_top=True,             # the top lame takes the faulds' weights instead (bends with the groin)
)
FALDAR = dict(
    ease=0.006, thick=0.006,
    tuck=0.022,                  # top lame reaches this far up under the breastplate
    lames=3, overlap=0.013, flare=0.011,
    bottom=(0.925, 0.018),       # bottom z at the sides and back, extra drop at the front centre
    back=180,                    # half span from the front (deg); 180 closes the ring at the back
    rivets=(35, 90, 145),        # ph (deg) of the rivets on every lame
    follow=1.0,                  # share of the body's thigh weight the lames take (0 = rigid on Hips)
    escarcela=ESCARCELA,
)
BOTTOMS = ("round", "pointed", "straight", "wave")
RODILLERA = dict(
    ease=0.008, thick=0.006,
    cup=(16, 0.0, 60, 0.050),    # centre ph (deg), centre s, half width (deg), half height (m); the inner side stays clear of the other knee
    square=2.2, dome=0.020, point=0.25,   # superellipse outline, swell, how much it points down the shin
    wing="corazon", wing_at=(92, 0.0, 40, 0.058),   # outer wing (ab.WINGS): centre ph, s, half width, half height
    wing_dome=0.006, flutes=(0.0, 5),
    share=0.5,                   # LowerLeg share (rest UpperLeg)
    cuisse=(-48, 112), inner_drop=0.07,  # cuisse ph span; its top edge drops this much on the inner side
    ridge=0.006, ridge_w=22,     # keel along the cuisse front
    overlap=0.014, clear=0.02,  # plates tuck under the cup this much, never closer than clear to the joint
)
ESCARPE = dict(
    ease=0.006, thick=0.005,
    half=95,                     # ph (deg) each side of the top: down to the sole edge
    start=-0.012, lames=4, lame_h=0.036, overlap=0.012, flare=0.008,
    arch=0.008,                  # lame edges bow toward the toes at the top
    toe="round", nose=0.012,     # toe cap end (round / pointed) and how far past the toe tip
)
GREBA = dict(
    ease=0.008, thick=0.006,
    back=-0.115, hold=0.95, fall=45,  # top: under the cup up to hold x its half width, then down to s back over fall deg
    bottom=(-0.478, 0.018),      # bottom s, extra drop at the front (over the instep)
    flare=0.014, flare_from=0.78,     # ankle flare and where it starts (fraction top to bottom)
    ridge=0.006, ridge_w=22,     # shin keel
    hinge=95,                    # ph (deg) of the hinge pins, top and bottom
    escarpe=ESCARPE,
)
NG = dict(cup=48, cup_rows=16, fauld=48, fauld_rows=4, tasset=30, tasset_rows=5, cuisse=40, cuisse_rows=14,
          ring=56, greave_rows=28, sabaton=32, sabaton_rows=4, rings=8, seg=48)


# ------------------------------------------------------------------ measuring

def left_faces(ob):
    xs = [v.co.x for v in ob.data.vertices]
    return lambda vs: sum(xs[i] for i in vs) > 0.0


class Inward:
    """BVH for ab.Cover that casts from L out back toward the origin: the hit is the outer hull."""

    def __init__(self, bvh, L):
        self.bvh, self.L = bvh, L

    def ray_cast(self, o, d, lim):
        hit = self.bvh.ray_cast(o + d * self.L, -d, self.L)
        if hit[0] is None:      # through the gap between the legs: radius 0, the hanging fills it from above
            return (o, d, 0, 1e-4)    # (0 would read as no hit in ab.Cover)
        return (hit[0], hit[1], hit[2], self.L - hit[3])


def hip_cover(objs, zr=(0.86, 1.14)):
    c = Vector((AXIS[0], AXIS[1], 0.0))
    ts = np.radians(np.arange(-180, 180, 3))
    zs = np.arange(zr[0], zr[1] + 1e-9, 0.005)
    C = ab.Cover(lambda t, z: c + Vector((0, 0, z)), lambda t, z: Vector((math.sin(t), -math.cos(t), 0.0)),
                 ts, zs, [(Inward(ab.tree(o), 0.4), 0.4) for o in objs], wrap_t=True)
    taper = HANG_TAPER * (zs[1] - zs[0])
    for i in range(len(zs) - 2, -1, -1):       # hangs: barely narrower going down (a skirt, not a box)
        C.R[i] = np.maximum(C.R[i], C.R[i + 1] - taper)
    return C


def peto_edge(peto, C):
    """Breastplate bottom z(t) and its inner radius just above it, from inward rays."""
    bvh, L = ab.tree(peto), 0.4
    ts = np.radians(np.arange(-180, 180, 3))
    bot, rin = [], []
    for t in ts:
        d = Vector((math.sin(t), -math.cos(t), 0.0))
        z = 0.98
        while z < 1.2 and bvh.ray_cast(C.origin(t, z) + d * L, -d, L)[0] is None:
            z += 0.002
        bot.append(z)
        hit = bvh.ray_cast(C.origin(t, z + 0.012) + d * L, -d, L)
        rin.append(L - hit[3] - PETO_T if hit[0] is not None else C.r(t, z) + 0.02)
    bot = ab.blur(np.array([bot]), 2, 1, True)[0]
    per = 2 * math.pi
    return (lambda t: float(np.interp(t, ts, bot, period=per)),
            lambda t: float(np.interp(t, ts, rin, period=per)))


def leg_cover(objs, o, a, b, srange, zero=Vector((0, -1, 0)), step=0.005):
    """Cover around the left-leg axis a -> b through o: ph 0 = zero (front), +90 = outer side (+X);
    s along the axis from o. Only left-side faces, so the other leg never counts."""
    ax = (b - a).normalized()
    fwd = (zero - ax * ax.dot(zero)).normalized()
    out = ax.cross(fwd)
    if out.x < 0:
        out = -out
    ts = np.radians(np.arange(-180, 180, 5))
    zs = np.arange(srange[0], srange[1] + 1e-9, step)
    C = ab.Cover(lambda t, s: o + ax * s, lambda t, s: fwd * math.cos(t) + out * math.sin(t), ts, zs,
                 [(ab.tree(x, left_faces(x)), 0.14) for x in objs], wrap_t=True, n=(2, 3))
    C.ax = ax
    return C


def frames(rig, body):
    """Thigh, knee and shin covers on the bare skin plus the trousers' full thickness: measuring the
    trousers themselves would print their wrinkles into the plates."""
    b = rig.data.bones
    H, K, A = (b["Left" + n].head_local.copy() for n in ("UpperLeg", "LowerLeg", "Foot"))
    out = (leg_cover([body], K, K, H, (-0.02, 0.42)), leg_cover([body], K, A, H, (-0.13, 0.13)),
           leg_cover([body], K, A, K, (-0.50, 0.02)))
    for C in out:       # skin ridges (the knee's centre line) under 3 mm are smoothed away: they crease the plates
        C.R = np.maximum(ab.blur(ab.blur(C.R, 3, 1, True), 3, 0, False), C.R - RIDGE_TOL)
        C.R += PANTALON["ease"] + PANTALON["folds"] + PANTALON["thick"]
    return out


def foot_cover(rig, under):
    A = rig.data.bones["LeftFoot"].head_local
    foot = [v.co for v in under[0].data.vertices if v.co.x > 0 and v.co.z < 0.14]
    tip = min(foot, key=lambda p: p.y)
    P0 = Vector((A.x, A.y - 0.03, 0.045))         # inside the foot: ankle front to behind the toe tip
    P1 = Vector((tip.x, tip.y + 0.03, 0.015))
    F = leg_cover(under, P0, P0, P1, (-0.01, (P1 - P0).length), zero=Vector((0, 0, 1)), step=0.004)
    F.tip = (tip - P0).dot(F.ax)
    return F


def smooth(u):
    u = max(0.0, min(1.0, u))
    return u * u * (3 - 2 * u)


def edge_shape(kind, u):
    """Bottom outline 0..1 across a plate (u in -1..1): 1 at the centre for round/pointed/wave."""
    u = min(1.0, abs(u))
    if kind == "round":
        return math.cos(0.5 * math.pi * u)
    if kind == "pointed":
        return 1 - u
    if kind == "wave":
        return 0.5 * (1 + math.cos(3 * math.pi * u)) * (1 - 0.5 * u)
    return 0.0


def seam(bm):
    return {v for v in bm.verts if abs(v.co.x - AXIS[0]) < 1e-5}


# ------------------------------------------------------------------ trousers (from the body skin)

LEG_SKIN = ("Hips",) + tuple(sd + b for sd in ("Left", "Right") for b in ("UpperLeg", "LowerLeg", "Foot"))


def pants(body, rig, st, name, keys):
    """The body's own hip and leg skin (so it skins exactly like the body), cut straight at the waist
    and ankles, one subdivision, pushed out with horizontal folds, lipped hems: as ab.shirt."""
    me = body.data.copy()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    gi = {g.name: g.index for g in body.vertex_groups}
    want = {gi[n] for n in LEG_SKIN}
    skin = next(i for i, m in enumerate(me.materials) if m and m.name.endswith(ab.BODY_SKIN_MAT))
    ok = [sum(g.weight for g in v.groups if g.group in want) > 0.5 for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(ok[v.index] for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    for co, no in (((0, 0, st["waist"]), (0, 0, -1)), ((0, 0, st["cuff"]), (0, 0, 1))):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                               plane_co=co, plane_no=no, clear_inner=True)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.normal_update()
    for v in bm.verts:
        x, y, z = abs(v.co.x), v.co.y, v.co.z
        n = noise.noise(Vector((x * 12, y * 12, z * 55)))
        knee = st["knee"] * max(0.0, 1 - abs(z - 0.57) / 0.07) * smooth((y - 0.03) / 0.03)
        over = st["over"] * smooth((z - 0.95) / 0.03)
        v.co += v.normal * (st["ease"] + over + st["folds"] * n * (1 + knee))
    for f in bm.faces:
        f.material_index = 0
    roll = pm.ROLL
    pm.ROLL = st["hem"]
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    pm.ROLL = roll
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    for n in ("tela", "tela_borde"):
        me.materials.append(ab.cloth_mat(n))
    pp.harden(ob, st["thick"])
    used = {x.group for v in me.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob.vertex_groups if g.index not in used]:
        ob.vertex_groups.remove(g)
    pm.sharpen(ob)
    pp.world_uv(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    if keys:
        pa.copy_body_keys(ob, body, rig)
    print("%s: %d verts, %d tris" % (name, len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons)))
    return ob


BOTA = dict(top=0.18, ease=0.004, thick=0.002)    # leather boot under the sabaton and greave


def boot(body, st, mats):
    """Left leather boot: the body's own foot and ankle skin (body weights), pushed out a little."""
    me = body.data.copy()
    ob = bpy.data.objects.new("bota", me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    skin = next(i for i, m in enumerate(me.materials) if m and m.name.endswith(ab.BODY_SKIN_MAT))
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(v.co.x > 0 and v.co.z < st["top"] + 0.03 for v in f.verts)],
                     context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0, 0, st["top"]), plane_no=(0, 0, -1), clear_inner=True)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * st["ease"]
        v.co.z = max(v.co.z, 0.0)       # the sole stays on the ground
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    for m in mats:
        me.materials.append(m)
    me.polygons.foreach_set("material_index", [2] * len(me.polygons))   # clearing the slots reset them
    ab.harden(ob, st["thick"], clamp=False)
    used = {x.group for v in me.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob.vertex_groups if g.index not in used]:   # Right* would clash when mirrored
        ob.vertex_groups.remove(g)
    return ob


# ------------------------------------------------------------------ faulds and tassets

def thigh_follow(body, mult):
    """Weights for a fauld point: the body's LeftUpperLeg weight at the nearest skin, times mult,
    rest Hips. The lames then lift with the groin skin when sitting instead of letting it through."""
    from mathutils.bvhtree import BVHTree
    me = body.data
    gi = body.vertex_groups["LeftUpperLeg"].index
    wl = [sum(g.weight for g in v.groups if g.group == gi) for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons]
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], polys)

    def f(co):
        loc, _, i, _ = bvh.find_nearest(co)
        vs = polys[i]
        k = [1 / ((me.vertices[j].co - loc).length + 1e-4) for j in vs]
        w = mult * sum(wl[j] * x for j, x in zip(vs, k)) / sum(k)
        return {"Hips": 1 - w, "LeftUpperLeg": w} if w > 0.01 else {"Hips": 1.0}
    return f


def faulds(C, edge, st, mats, follow):
    """Left half of the fauld ring, t from the front (0) round the left side to st['back']."""
    bot, rin = edge
    e, th, f, n, ov = st["ease"], st["thick"], st["flare"], st["lames"], st["overlap"]
    zb, dip = st["bottom"]
    low = lambda t: zb - dip * math.cos(0.5 * t) ** 4  # noqa: E731
    top = lambda t: bot(t) + st["tuck"]  # noqa: E731
    H = lambda t: (top(t) - low(t)) / n  # noqa: E731

    def base(t):        # under the breastplate's inner face at the tuck
        z = bot(t) + 0.6 * st["tuck"]
        return max(0.0015, min(e, rin(t) - C.r(t, z) - th - SEAM))
    bs = [base(a * D2R) for a in range(0, 181, 10)]
    print("faulds: base under the peto %.4f..%.4f" % (min(bs), max(bs)))
    out, spots = [], []
    for k in range(n):
        hi = (lambda k: lambda t: top(t) - k * H(t) + (ov if k else 0.0))(k)
        lo = (lambda k: lambda t: top(t) - (k + 1) * H(t))(k)
        push = lambda t, z, v: base(t) + f * (1 - v)  # noqa: E731
        bm, rows = ab.grid(C, 0.0, st["back"] * D2R, NG["fauld"], lo, hi, NG["fauld_rows"], push)
        pp.outward(bm, C.origin(0, 1.0))
        ab.rim(bm, rows["hi"] | seam(bm))
        out.append(ab.obj(bm, "fauld%d" % k, mats, follow))
        for a in st["rivets"]:
            t = a * D2R
            vis = top(t) - k * H(t) if k else bot(t)
            z = (lo(t) + vis) / 2
            spots.append((t, z, push(t, z, (z - lo(t)) / (hi(t) - lo(t)))))
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    for t, z, p in spots:
        loc = C.point(t, z, p + th)
        ab.rivet(bm, loc, C.direction(t, z), follow(loc))
    out.append(ab.obj(bm, "fauld_remaches", mats))
    return out


def s_of(C, z):
    return (z - C.origin(0, 0).z) / C.ax.z


def tasset_bottom(T, fst):
    """s of the tassets' bottom edge (without the outline drop): the cuisse tucks under it."""
    st = fst["escarcela"]
    top = s_of(T, fst["bottom"][0] + st["tuck"])
    return top - st["lames"] * st["lame_h"] + (st["lames"] - 1) * st["overlap"]


def tassets(T, fauld_objs, fst, mats, follow):
    st = fst["escarcela"]
    th = fst["thick"]
    p0, p1 = (a * D2R for a in st["span"])
    h, ov, f = st["lame_h"], st["overlap"], st["flare"]
    s_top = s_of(T, fst["bottom"][0] + st["tuck"])
    bvhs = [ab.tree(o) for o in fauld_objs]

    def room(t):        # from the thigh skin out to the faulds' inner face at the tasset top
        o, d = T.origin(t, s_top), T.direction(t, s_top)
        hits = [x[3] for x in (b.ray_cast(o, d, 0.25) for b in bvhs) if x[0] is not None]
        return (min(hits) if hits else 1.0) - T.r(t, s_top)
    ts = np.linspace(p0, p1, 25)
    rooms = [room(t) for t in ts]
    base = lambda t: max(0.002, min(st["stand"], float(np.interp(t, ts, rooms)) - th - SEAM))  # noqa: E731
    print("tassets: base under the faulds %.4f..%.4f" % (min(base(t) for t in ts), max(base(t) for t in ts)))
    mid, half = (p0 + p1) / 2, (p1 - p0) / 2
    out, spots = [], []
    n = st["lames"]
    for k in range(n):
        s_hi = s_top - k * (h - ov)
        drop = (lambda t: st["drop"] * edge_shape(st["bottom"], (t - mid) / half)) if k == n - 1 else (lambda t: 0.0)
        lo = (lambda s, dr: lambda t: s - h - dr(t))(s_hi, drop)
        hi = (lambda s: lambda t: s)(s_hi)
        b0 = k * st["step"]
        bm, rows = ab.grid(T, p0, p1, NG["tasset"], lo, hi, NG["tasset_rows"],
                           lambda t, s, v: base(t) + b0 + f * (1 - v))
        pp.outward(bm, T.origin(0, s_hi))
        ab.rim(bm, rows["hi"])
        sh = st["share"][min(k, len(st["share"]) - 1)]
        w = {g: x for g, x in (("Hips", 1 - sh), ("LeftUpperLeg", sh)) if x > 0}
        if k == 0 and st["follow_top"]:     # the top lame sits over the groin crease: it bends like it
            w = follow
        out.append(ab.obj(bm, "tasset%d" % k, mats, w))
        for t in (p0 + 0.14, p1 - 0.14):
            s = s_hi - h + (h - ov) / 2 if k else s_hi - h / 2
            spots.append((t, s, base(t) + b0 + f * (1 - (s - (s_hi - h)) / h), w))
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    for t, s, p, w in spots:
        loc = T.point(t, s, p + th)
        ab.rivet(bm, loc, T.direction(t, s), w(loc) if callable(w) else w)
    out.append(ab.obj(bm, "tasset_remaches", mats))
    return out


# ------------------------------------------------------------------ knee cop and cuisse

def superellipse(a, n):
    return (abs(math.cos(a)) ** n + abs(math.sin(a)) ** n) ** (-1 / n)


def cup_shape(st):
    return lambda a: superellipse(a, st["square"]) * (1 + st["point"] * max(0.0, -math.sin(a)) ** 3)


def cup_outline(st):
    """(ph -> s of the cup's top edge, ph -> s of its bottom edge); the centre s outside the cup."""
    return outline(st["cup"], cup_shape(st))


def outline(oval, shp):
    """Top and bottom edge functions of the oval (centre ph deg, centre s, half width deg, half height)
    scaled by shp(a), for plates laid as a grid between them."""
    pc, sc, hw, hs = oval
    a = np.linspace(0, math.pi, 361)
    r = np.array([shp(x) for x in a])
    xt, yt = (pc + hw * r * np.cos(a)) * D2R, sc + hs * r * np.sin(a)
    rb = np.array([shp(-x) for x in a])
    xb, yb = (pc + hw * rb * np.cos(a)) * D2R, sc - hs * rb * np.sin(a)
    it, ib = np.argsort(xt), np.argsort(xb)
    return (lambda t: float(np.interp(t, xt[it], yt[it], left=sc, right=sc)),
            lambda t: float(np.interp(t, xb[ib], yb[ib], left=sc, right=sc)))


def cup_lift(st, gst):
    """Knee cup base push: over the cuisse and greave keels and their rims."""
    return st["ease"] + max(st["ridge"], gst["ridge"]) + max(st["thick"], gst["thick"]) + SEAM + LIFT


def knee(T, Kc, s_tb, over, st, gst, mats):
    """Cuisse (tucked under the tassets: over = their objects, measured) + knee cup + wing."""
    e, th = st["ease"], st["thick"]
    cup_hi, _ = cup_outline(st)
    out = []
    p0, p1 = (a * D2R for a in st["cuisse"])
    rw = st["ridge_w"] * D2R
    lo = lambda t: max(cup_hi(t) - st["overlap"], st["cup"][1] + st["clear"])  # noqa: E731
    hi = lambda t: s_tb + st["overlap"] - st["inner_drop"] * smooth((-t / D2R - 15) / 33)  # noqa: E731
    bvhs = [ab.tree(o) for o in over]
    ts = np.linspace(p0, p1, 31)

    def room(t):
        o, d = T.origin(t, s_tb), T.direction(t, s_tb)
        hits = [x[3] for x in (b.ray_cast(o, d, 0.25) for b in bvhs) if x[0] is not None]
        return (min(hits) if hits else 1.0) - T.r(t, s_tb) - th - SEAM - LIFT
    caps = [room(t) for t in ts]
    print("cuisse: room under the tassets %.4f..%.4f" % (min(caps), max(caps)))

    def push(t, s, v):
        p = e + st["ridge"] * max(0.0, 1 - abs(t) / rw)
        cap = max(0.002, float(np.interp(t, ts, caps)))
        return p + (min(p, cap) - p) * smooth((s - s_tb + 0.03) / 0.02)
    bm, rows = ab.grid(T, p0, p1, NG["cuisse"], lo, hi, NG["cuisse_rows"], push)
    pp.outward(bm, T.origin(0, s_tb / 2))
    ab.rim(bm, rows["lo"])
    out.append(ab.obj(bm, "quijote", mats, {"LeftUpperLeg": 1.0}))
    pc, sc, hw, hs = st["cup"]
    wts = {"LeftUpperLeg": 1 - st["share"], "LeftLowerLeg": st["share"]}
    lift = cup_lift(st, gst)
    pw, sw, ww, hw2 = st["wing_at"]
    fh, fn = st["flutes"]
    wshape = ab.wing_shape(st["wing"])
    wl = e + th + SEAM + LIFT       # the wing hugs the knee side, just over the cuisse and greave rims

    def wing_push(rho, a):
        return wl + st["wing_dome"] * max(0.0, 1 - rho * rho) + fh * rho * max(0.0, math.cos(fn * a))

    w_in = pw - ww * wshape(math.pi)        # the wing's inner edge (deg)
    w_top = wing_push(0.0, 0.0) + th + LIFT + SEAM

    def over_wing(t, s):    # the cup's outer side rises (by column only: no twist) to clear the wing under it
        return w_top * smooth((t / D2R - w_in + 14) / 16)
    cup_hi, cup_lo = cup_outline(st)
    rx = lambda t, s: ((t / D2R - pc) / hw) ** 2 + ((s - sc) / hs) ** 2  # noqa: E731
    w = hw * 0.97 * D2R         # a grid, not a polar fan (its thin wedges creased the dome); short flat ends, not points
    bm, rows = ab.grid(Kc, pc * D2R - w, pc * D2R + w, NG["cup"], cup_lo, cup_hi, NG["cup_rows"],
                       lambda t, s, v: max(lift + st["dome"] * max(0.0, 1 - rx(t, s)), over_wing(t, s)))
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)     # the pointed ends
    pp.outward(bm, Kc.origin(0, sc))
    ab.rim(bm)
    out.append(ab.obj(bm, "rodillera", mats, wts))
    w_hi, w_lo = outline(st["wing_at"], wshape)

    def wing_grid_push(t, s, v):
        x, y = (t / D2R - pw) / ww, (s - sw) / hw2
        a = math.atan2(y, x)
        return wing_push(min(1.0, math.hypot(x, y) / wshape(a)), a)
    left, right = pw - wshape(math.pi) * ww * 0.97, pw + wshape(0.0) * ww * 0.97
    bm, rows = ab.grid(Kc, left * D2R, right * D2R, NG["cup"] // 2, w_lo, w_hi, NG["cup_rows"],
                       wing_grid_push)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    pp.outward(bm, Kc.origin(0, sw))
    ab.rim(bm)
    out.append(ab.obj(bm, "ala", mats, wts))
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    ab.rivet(bm, Kc.point(pw * D2R, sw, wing_push(0, 0) + th), Kc.direction(pw * D2R, sw), wts, r=0.0075)
    for t in (p0 + 0.15, p1 - 0.15):       # near the top: clear of the wing
        s = hi(t) - 0.03
        ab.rivet(bm, T.point(t, s, e + th), T.direction(t, s), {"LeftUpperLeg": 1.0})
    out.append(ab.obj(bm, "remaches", mats))
    return out


# ------------------------------------------------------------------ greave and sabaton

def greave(S, F, kst, st, mats, extra=()):
    e, th = st["ease"], st["thick"]
    _, cup_lo = cup_outline(kst)
    sb, dip = st["bottom"]
    rw = st["ridge_w"] * D2R

    def top(t):     # under the knee cup, then down round the sides to the back of the knee
        a = abs(t / D2R - kst["cup"][0])
        s = min(cup_lo(t) + kst["overlap"], kst["cup"][1] - kst["clear"])
        return s + (st["back"] - s) * smooth((a - kst["cup"][2] * st["hold"]) / st["fall"])
    bot = lambda t: sb - dip * (0.5 + 0.5 * math.cos(t)) ** 2  # noqa: E731

    def push(t, s, v):
        u = (1 - v - st["flare_from"]) / (1 - st["flare_from"])
        return e + st["ridge"] * max(0.0, 1 - abs(t) / rw) + st["flare"] * smooth(u)
    bm, rows = ab.grid(S, -math.pi, math.pi, NG["ring"], bot, top, NG["greave_rows"], push)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)      # close the ring
    pp.outward(bm, S.origin(0, sb / 2))
    ab.rim(bm)
    out = [ab.obj(bm, "greba", mats, {"LeftLowerLeg": 1.0})]
    ab.harden(out[0], th)
    bm = bmesh.new()
    for t in (st["hinge"] * D2R, -st["hinge"] * D2R):
        for s in (top(t) - 0.025, bot(t) + 0.04):
            ab.rivet(bm, S.point(t, s, push(t, s, 0.5) + th), S.direction(t, s), {"LeftLowerLeg": 1.0})
    out.append(ab.obj(bm, "greba_remaches", mats))
    return out + list(extra) + sabaton(F, st["escarpe"], mats)


def sabaton(F, st, mats):
    e, th, f = st["ease"], st["thick"], st["flare"]
    half = st["half"] * D2R
    h, ov, n = st["lame_h"], st["overlap"], st["lames"]
    arch = lambda t: st["arch"] * math.cos(t) ** 2  # noqa: E731
    out, spots = [], []
    s = st["start"]
    for k in range(n):
        lo = (lambda s: lambda t: s + arch(t))(s)
        hi = (lambda s: lambda t: s + h + arch(t))(s)
        bm, rows = ab.grid(F, -half, half, NG["sabaton"], lo, hi, NG["sabaton_rows"], lambda t, z, v: e + f * v)
        pp.outward(bm, F.origin(0, s))
        ab.rim(bm, rows["lo"] if k else ())
        out.append(ab.obj(bm, "lama%d" % k, mats, {"LeftFoot": 1.0}))
        for t in (half - 0.3, -(half - 0.3)):
            spots.append((t, s + h / 2 + arch(t), e + f * 0.5, "LeftFoot"))
        s += h - ov
    end = F.zs[-1]
    nose = F.tip - end + st["nose"]
    p = 2.0 if st["toe"] == "round" else 1.3

    def cap(t, z, v):
        r = F.r(t, z)
        u = max(0.0, (z - end) / nose)
        return (r + e) * max(0.0, 1 - u ** p) ** (1 / p) - r
    bm, rows = ab.grid(F, -half, half, NG["sabaton"], lambda t: s + arch(t), lambda t: end + nose, 12, cap)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)      # the nose closes to a point
    pp.outward(bm, F.origin(0, end))
    out.append(ab.obj(bm, "puntera", mats, {"LeftToes": 1.0}))
    for t in (half - 0.3, -(half - 0.3)):
        spots.append((t, s + 0.012 + arch(t), e, "LeftToes"))
    for ob in out:
        ab.harden(ob, th)
    bm = bmesh.new()
    for t, z, pu, g in spots:
        ab.rivet(bm, F.point(t, z, pu + th), F.direction(t, z), {g: 1.0}, r=0.0035)
    out.append(ab.obj(bm, "escarpe_remaches", mats))
    return out


# ------------------------------------------------------------------ assembly

def build(body, peto, rig, mats, styles, suffix="_m", keys=True):
    """styles: dict piece -> style. Returns dict piece -> object (rest pose, weighted, rigged).
    The trousers (if asked) are built first and the plates are measured over them."""
    out = {}
    pg.reset_pose(rig)
    if "pantalon" in styles:
        out["pantalon"] = pants(body, rig, styles["pantalon"], "pantalon" + suffix, keys)
        UNDER[:] = [out["pantalon"]]
    under = [body] + UNDER
    T, Kc, S = frames(rig, body)
    fst = styles.get("faldar", FALDAR)
    if "faldar" in styles:
        C = hip_cover(under + ab.UNDER)
        follow = thigh_follow(body, fst["follow"])
        parts = faulds(C, peto_edge(peto, C), fst, mats, follow)
        parts += tassets(T, parts, fst, mats, follow)
        out["faldar"] = ab.finish(parts, "faldar" + suffix, body, rig, keys)
    kst = styles.get("rodilleras", RODILLERA)
    gst = styles.get("grebas", GREBA)
    if "rodilleras" in styles:
        over = [out["faldar"]] if "faldar" in out else []
        out["rodilleras"] = ab.finish(knee(T, Kc, tasset_bottom(T, fst), over, kst, gst, mats),
                                      "rodilleras" + suffix, body, rig, keys)
    if "grebas" in styles:
        bt = boot(body, BOTA, mats)
        F = foot_cover(rig, [body, bt])
        out["grebas"] = ab.finish(greave(S, F, kst, gst, mats, [bt]), "grebas" + suffix, body, rig, keys)
    return out


def variant(seed):
    """One random leg kit: faldar, rodilleras, grebas styles (the trousers stay)."""
    r = random.Random(seed)
    j = lambda v, a: v + r.uniform(-a, a)  # noqa: E731
    es = dict(ESCARCELA)
    es["lames"] = r.choice((2, 3, 3, 4))
    es["lame_h"] = j(0.072, 0.008) * (3 / es["lames"]) ** 0.6
    es["span"] = (j(-38, 10), j(108, 8))
    es["stand"] = r.uniform(0.012, 0.024)
    es["bottom"] = r.choice(BOTTOMS)
    es["drop"] = r.uniform(0.0, 0.035)
    fa = dict(FALDAR, escarcela=es)
    fa["lames"] = r.choice((2, 3, 3, 4))
    fa["bottom"] = (j(0.925, 0.01), r.uniform(0.0, 0.03))
    fa["flare"] = r.uniform(0.0095, 0.015)
    fa["back"] = r.choice((180, 180, 150))
    ro = dict(RODILLERA)
    ro["wing"] = r.choice(ab.WINGS)
    ro["wing_at"] = (j(92, 6), j(0.0, 0.006), j(40, 8), j(0.058, 0.010))
    ro["dome"] = j(0.022, 0.008)
    ro["point"] = r.uniform(0.0, 0.45)
    ro["flutes"] = r.choice(((0.0, 5), (0.005, 4), (0.005, 6)))
    ro["ridge"] = r.choice((0.0, 0.006, 0.009))
    sa = dict(ESCARPE)
    sa["lames"] = r.choice((3, 4, 4, 5))
    sa["lame_h"] = 0.036 * (4 / sa["lames"]) ** 0.7
    sa["arch"] = r.uniform(-0.006, 0.016)
    sa["toe"] = r.choice(("round", "round", "pointed"))
    sa["nose"] = r.choice((0.012, 0.02, 0.035)) if sa["toe"] == "pointed" else 0.012
    gr = dict(GREBA, escarpe=sa)
    gr["ridge"] = r.choice((0.0, 0.006, 0.010))
    gr["flare"] = r.uniform(0.008, 0.020)
    gr["bottom"] = (j(-0.478, 0.008), r.uniform(0.0, 0.03))
    gr["back"] = j(-0.115, 0.02)
    return dict(faldar=fa, rodilleras=ro, grebas=gr)


# ------------------------------------------------------------------ poses and sheets

def pose_stand(r, k):
    pg.pose_arms_down(r, k)


def pose_walk(r, k):
    """Mid stride: left thigh forward, right back, both knees a little bent."""
    pg.pose_arms_down(r, k)
    pg.rotw(r, "LeftUpperLeg", (1, 0, 0), -32)
    pg.rotw(r, "LeftLowerLeg", (1, 0, 0), 22)
    pg.rotw(r, "RightUpperLeg", (1, 0, 0), 22)
    pg.rotw(r, "RightLowerLeg", (1, 0, 0), 35)


def pose_knee(r, k):
    pg.pose_arms_down(r, k)
    pg.pose_knee(r, k)


def pose_sit(r, k):
    """Sitting on a bench: hips down to knee height, thighs level, shins upright."""
    pg.pose_arms_down(r, k)
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -0.40)) @ pb.matrix
    bpy.context.view_layer.update()
    for sd in ("Left", "Right"):
        pg.rotw(r, sd + "UpperLeg", (1, 0, 0), -90)
        pg.rotw(r, sd + "LowerLeg", (1, 0, 0), 90)


def pose_fight(r, k):
    """Guard stance: left foot forward, knees bent, torso turned a little, both hands up in front
    as on a two-handed grip (aim/pose_grip are broken with VRoid bones: world rotations only)."""
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -0.09)) @ pb.matrix
    bpy.context.view_layer.update()
    pg.rotw(r, "Hips", (0, 0, 1), 12)
    pg.rotw(r, "LeftUpperLeg", (1, 0, 0), -32)
    pg.rotw(r, "LeftUpperLeg", (0, 1, 0), -8)
    pg.rotw(r, "LeftLowerLeg", (1, 0, 0), 38)
    pg.rotw(r, "RightUpperLeg", (1, 0, 0), 22)
    pg.rotw(r, "RightUpperLeg", (0, 1, 0), 10)
    pg.rotw(r, "RightLowerLeg", (1, 0, 0), 30)
    pg.rotw(r, "Spine", (0, 0, 1), -16)
    pg.rotw(r, "Spine", (1, 0, 0), -6)
    pg.pose_arms_down(r, k)
    for s in (1, -1):
        pg.side(r, s, "UpperArm", (1, 0, 0), -45)
        pg.side(r, s, "UpperArm", (0, 0, 1), -18)
        pg.side(r, s, "LowerArm", (1, 0, 0), -65)


def kit_poses_sheet(path, tiles):
    """The base kit (arms and legs) large, in the poses that matter: standing, T pose, sitting, guard."""
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, "piernas_m.blend"))
    rig = bpy.data.objects["humano_m_rig"]
    bpy.data.objects["humano_m"].hide_render = False
    mods = ab.outlines([o for o in bpy.data.objects if o.type == "MESH"])
    bpy.context.scene.render.resolution_percentage = 160
    os.makedirs(tiles, exist_ok=True)
    shots = [[("de pie, frente", pose_stand, 0), ("de pie, tres cuartos", pose_stand, -35),
              ("de pie, espalda", pose_stand, 180), ("pose T", None, -30)],
             [("sentado, tres cuartos", pose_sit, -40), ("sentado, perfil", pose_sit, -90),
              ("lucha, tres cuartos", pose_fight, -40), ("lucha, perfil", pose_fight, -95)]]
    rows = []
    for i, row in enumerate(shots):
        line = []
        for j, (lab, fn, rz) in enumerate(row):
            pg.reset_pose(rig)
            if fn:
                fn(rig, 1.0)
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "p%d%d.png" % (i, j)), 0.86,
                                2.3 if fn is None else 1.9))
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    ab.drop_outlines(mods)


WORN = [("puesto frente", pose_stand, 0), ("puesto espalda", pose_stand, 180), ("paso", pose_walk, -80),
        ("zancada", ap.pose_lunge, -70), ("rodilla 90", pose_knee, -60), ("sentado", pose_sit, -80)]
ALONE = {"pantalon": (0.55, 1.2), "faldar": (0.9, 0.55), "rodilleras": (0.64, 0.55), "grebas": (0.3, 0.7)}
WORN_FRAME = (0.62, 1.4)


def poke_bare(body, ob):
    """As ab.poke against the body without its arm and hand faces: with the arms down the hands rest
    on the faulds and would swamp the count. Call with the outlines off."""
    arm = {g.index for g in body.vertex_groups if any(k in g.name for k in ARM_BONES)}
    w = [sum(x.weight for x in v.groups if x.group in arm) for v in body.data.vertices]
    bvh, nrms = ab.tree(body, lambda vs: sum(w[i] for i in vs) / len(vs) < 0.5, normals=True)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    bad = 0
    for v in me.vertices:
        p = ob.matrix_world @ v.co
        loc, _, i, _ = bvh.find_nearest(p, 0.05)
        bad += loc is not None and (p - loc).dot(nrms[i]) < -0.002
    ev.to_mesh_clear()
    return bad


ARM_BONES = ("Arm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")


def report_poke(body, peto, objs, label):
    pants_ob = objs.get("pantalon")
    for k, o in objs.items():
        msg = "poke %-12s %-16s inside body %d (without arms %d)" % (k, label, ab.poke(body, o)[0], poke_bare(body, o))
        if pants_ob is not None and o is not pants_ob:
            msg += ", inside pants %d" % ab.poke(pants_ob, o)[0]
        if k == "faldar":
            msg += ", inside peto %d" % ab.poke(peto, o)[0]
        if k in ("rodilleras", "grebas") and "faldar" in objs:
            msg += ", inside faldar %d" % ab.poke(objs["faldar"], o)[0]
        if k == "grebas" and "rodilleras" in objs:
            msg += ", inside rodilleras %d" % ab.poke(objs["rodilleras"], o)[0]
        print(msg + " (of %d)" % len(o.data.vertices))


def piece_sheet(scene_objs, body, peto, rig, objs, piece, path, tiles):
    """Row 1: the piece alone; row 2: worn with the whole kit in the test poses (poke logged)."""
    os.makedirs(tiles, exist_ok=True)
    ob = objs[piece]
    allo = scene_objs + list(objs.values())
    mods = ab.outlines(allo)
    others = [o for o in allo if o is not ob]
    for o in others:
        o.hide_render = True
    pg.reset_pose(rig)
    pose_stand(rig, 1.0)
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    rows = [[ap.tile(rig, rz, "%s %s" % (piece, lab), os.path.join(tiles, "s%d.png" % i), *ALONE[piece])
             for i, (lab, rz) in enumerate(views)]]
    for o in others:
        o.hide_render = False
    line = []
    for i, (lab, fn, rz) in enumerate(WORN):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d.png" % i), *WORN_FRAME))
    rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    ab.drop_outlines(mods)


def poke_all(body, peto, rig, objs):
    for lab, fn, rz in WORN[:1] + WORN[2:]:
        pg.reset_pose(rig)
        fn(rig, 1.0)
        report_poke(body, peto, objs, lab)
    pg.reset_pose(rig)


def variants_sheet(body, peto, rig, mats, scene_objs, base, path, tiles, seeds=(1, 2, 3, 4)):
    """Whole random kits (arms from ab.variant, legs from variant) over the same shirt and trousers."""
    os.makedirs(tiles, exist_ok=True)
    hidden = [o for o in scene_objs if o.name in ARM_PIECES[1:]] + [o for k, o in base.items() if k != "pantalon"]
    for o in hidden:
        o.hide_render = True
    keep = [o for o in scene_objs if o not in hidden] + [base["pantalon"]]
    rows = [[], []]
    for sd in seeds:
        objs = ab.build(body, peto, rig, mats, ab.variant(sd), "_v%d" % sd, keys=False)
        objs.update(build(body, peto, rig, mats, variant(sd), "_v%d" % sd, keys=False))
        mods = ab.outlines(keep + list(objs.values()))
        pose_stand(rig, 1.0)
        rows[0].append(ap.tile(rig, -35, "variante %d" % sd, os.path.join(tiles, "a%d.png" % sd), 0.86, 1.85))
        pg.reset_pose(rig)
        pose_walk(rig, 1.0)
        rows[1].append(ap.tile(rig, -80, "variante %d paso" % sd, os.path.join(tiles, "b%d.png" % sd), 0.86, 1.85))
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
    body, rig, peto = ob["humano_m"], ob["humano_m_rig"], ob[pp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    ab.UNDER[:] = [ob["camisa_m"]]
    scene = [body, peto] + [ob[n] for n in ARM_PIECES]
    return body, rig, peto, list(peto.data.materials[:3]), scene


def main(args):
    if "poses" in args:     # only the large poses sheet, from the saved kit
        return kit_poses_sheet(os.path.join(pg.GAL, "armadura_kit_poses.png"), os.path.join(ap.OUT, "_tiles_kit_poses"))
    only = [a for a in args if a in PIECES] or list(PIECES)
    os.makedirs(ap.OUT, exist_ok=True)
    body, rig, peto, mats, scene = open_scene()
    objs = build(body, peto, rig, mats, dict(pantalon=PANTALON, faldar=FALDAR, rodilleras=RODILLERA, grebas=GREBA),
                 keys="nokeys" not in args)
    for o in [peto] + scene[2:] + list(objs.values()):     # a vertex with no weight stays put when the hips move
        lone = sum(1 for v in o.data.vertices if sum(g.weight for g in v.groups) < 1e-4)
        assert lone == 0, "%s: %d unweighted verts" % (o.name, lone)
    allp = os.path.join(ap.OUT, "piernas_m.blend")
    bpy.ops.wm.save_as_mainfile(filepath=allp)
    poke_all(body, peto, rig, objs)
    if "nosheet" not in args:
        for p in only:
            piece_sheet(scene, body, peto, rig, objs, p, os.path.join(pg.GAL, "%s.png" % p),
                        os.path.join(ap.OUT, "_tiles_" + p))
    if "var" in args:
        variants_sheet(body, peto, rig, mats, scene, objs, os.path.join(pg.GAL, "armadura_kit_variantes.png"),
                       os.path.join(ap.OUT, "_tiles_kit_var"))
    if "export" in args:
        for p in PIECES:
            name = p + "_m"
            bpy.ops.wm.open_mainfile(filepath=allp)
            for q in PIECES:
                if q != p:
                    bpy.data.objects.remove(bpy.data.objects[q + "_m"])
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            rig = bpy.data.objects["humano_m_rig"]
            fbx = os.path.join(ap.OUT, name + ".fbx")
            ap.export(rig, [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
