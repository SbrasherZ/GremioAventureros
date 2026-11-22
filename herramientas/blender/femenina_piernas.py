"""Heavy armour leg pieces for the female VRoid body (humano_f, 1.70 m), fan-service cut: a black
cloth brief with a high-cut leg line (pantalon_f, the trouser slot), a belly plate that continues the
breastplate down to the crotch along that line with an oval hip plate on each side (faldar_f),
thigh-high plate boots: knee cop with a thigh wrap up to mid-thigh (rodilleras_f) and tall greaves
with boot and sabaton (grebas_f). Bare skin between the boot tops and the brief.

    blender --background --factory-startup --python femenina_piernas.py [-- nokeys nosheet export]

Built on armadura_piernas without editing it (knee, greave, boot, covers, poke). Copied here
only what hard-codes male heights (hip_cover, peto_edge, pose_sit); the brief is new (al.pants cut by a
curved leg line). Refs femenina_21 (thigh-high boots) and femenina_22 (high-cut plate body).
Needs salida/Armaduras/peto_placas_f.blend (femenina_peto.py).
Out: salida/Armaduras/piernas_f.blend, {pantalon,faldar,rodilleras,grebas}_f.blend/.fbx with
`export`, docs/galeria/personajes/femenina_piernas.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Quaternion, Vector, noise  # noqa: E402
import copy  # noqa: E402
import json  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, tree, blur, finish, cloth_mat, outlines)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify, pose_lunge)
import armadura_peto_mcp as pm  # noqa: E402  (ROLL, sharpen)
import armadura_peto_placas as pp  # noqa: E402  (harden, world_uv, roll)
import armadura_piernas as al  # noqa: E402  (knee, greave, boot, covers, poses, poke)
import femenina_peto as fp  # noqa: E402  (copy_keys with the female keys, smoothed; K)
import personajes_galeria as pg  # noqa: E402

K = fp.K                    # female height over male: male z values scale by this
PETO_BLEND = os.path.join(ap.OUT, fp.NAME + ".blend")
SUFFIX = "_f"
SHEET = os.path.join(pg.GAL, "femenina_piernas.png")

# ------------------------------------------------------------------ styles
PANTALON = dict(al.PANTALON,
                ease=0.0015, over=0.0,      # brief: skin tight; no shirt under the female peto yet
                waist=0.99,                 # just above the peto bottom (0.970): tucks under it
                folds=0.0006, knee=0.0)     # faint wrinkles
# High-cut leg line of the brief (leotard), as a height over the hip by |x|: BASE over the crotch
# gusset (|x| < X[0]; crotch at 0.866), rising to BASE + RISE at the hip bone (|x| = X[1]). In front the
# rise is steep (smooth(u) ** P_FRONT: ~0.92 over the thigh); behind it stays low across the buttocks
# (** P_BACK: ~0.875). Front and back blend over BLEND m in y around the thigh centre. (An angle around
# the thigh centre left the crotch bare in front: painted underwear showed.)
LEG_C = (0.083, 0.03)       # thigh centre (x, y) at the hip: UpperLeg head
# Front: straight diagonals (linear in |x|) from the gusset to ~1.005 at the hip, a sleek leotard V
# (with a smooth rise to 0.955 it read as a diaper); back: smooth(u) ** P_BACK, low over the buttocks.
CUT = dict(base=0.855, rise=0.15, x=(0.025, 0.14), p_back=2.0, blend=0.08)
PLATE = dict(
    ease=0.004, thick=0.006,
    tuck=0.022,             # top reaches this far up under the breastplate
    margin=0.006,           # bottom edge this far above the brief's edge: a thin black border shows
    side=62,                # torso angle (deg) where the plate ends: there the leg line meets the peto
    min_h=0.008,            # at least this tall where the leg line nears the peto (no sliver)
    # weights: the body's own at the nearest skin (SKIN_BONES, normalized), so the plate bends with the
    # skin like the brief: rigid on Hips 507 verts sat in the belly sitting, thigh_follow only 380.
    hips_top=0.0,           # blend toward Hips in the plate's upper half (0 = off; for a crotch crease)
)
SKIN_BONES = ("Hips", "Spine", "LeftUpperLeg")   # left half; ab.finish renames Left -> Right on the mirror
if "Spine" not in ab.GROUPS:
    ab.GROUPS = ab.GROUPS + ("Spine",)   # ab.obj/weigh index this tuple
# Hip plate (ref femenina_22): one oval shell per side on the pelvis ABOVE the hip joint (UpperLeg head
# z 0.919), so the thigh turns below it. al.tassets hung below the joint: rigid on the thigh they swung
# off as a shell sitting, on the skin's weights they sank into the hip (508 sitting).
HIP = dict(
    t=90, half=28,          # torso angle (deg) of the centre and half width: ~0.15 m along the hip (22 hid behind the arm)
    low=0.92,               # lowest point of the round bottom (centre)
    tuck=-0.002,            # top just under the peto's rolled bottom edge: a real tuck (0.02) went through the
                            # peto, which is skin tight at the hip side (158 verts inside it)
    dome=0.020,             # convex outward at the middle, 0 at every edge: it rests on the hip all round
    ease=0.004, thick=0.006,
)
BOOT_TOP = 0.71             # thigh-high boot top z at the front (mid-thigh 0.73, crotch 0.866)
BOOT_TOPS = dict(muslo=BOOT_TOP, rodilla=0.635)   # kit seed: thigh-high or knee-high (a short collar over the knee cup)

# ------------------------------------------------------------------ kit archetypes (2026-11-22)
# Plate belt on the hip bone (crop top and skirt kits, no belly plate): a narrow band all round over the
# brief, a little lower at the front; the hip plates or the plate skirt hang from it, tucked under its
# bottom edge. ease leaves room for the skirt's top lames under it (their base + thick + SEAM < ease).
BELT = dict(z=0.975, h=0.034, dip=0.012, ease=0.009, thick=0.005,
            plate=None)     # front plate (seed): (half width rad, extra below, extra above, dome) or None
BELT_PLATE = (0.30, 0.016, 0.008, 0.006)
# hip plates under the belt: ~5 cm tall (the belt sits lower than the peto edge), wider toward the back:
# the brief is cut away at the sides and the VRoid painted panties (top ~0.975 all round, lower at the
# sides) showed white between the brief and plates at 62-118 deg
HIP_BELT = dict(HIP, t=100, half=38, low=0.905)
CROTCH = 0.866              # z of the crotch (book 3, female)
# Plate skirt (falda de placas): rows (tiers) of narrow steel lames all round, each tier tucked under the
# one above (flare > thick + SEAM, book 4.4), the top tier under the belt or the breastplate. Each lame is
# rigid (constant weights) and follows ITS thigh (a lame never crosses x = 0), like the cloth faldon halves:
# the thigh share grows down the tiers and toward the front.
SKIRT = dict(
    rows=3, drop=0.11,          # tiers; bottom this far below the crotch
    lames=7, gap=1.2,           # lames per half (front to back), gap between lames (deg)
    slit="none", slit_w=14,     # none / front / sides: lames whose centre is within slit_w deg are left out below the top tier
    ease=0.0015, thick=0.004, flare=0.010, overlap=0.014, tuck=0.012,
    tip=0.010,                  # round drop of each lame's bottom on the last tier
    bell=0.12,                  # A-line: every point stands this much further out per metre below the anchor
    # LeftUpperLeg share per tier, top to bottom (rest Hips), front and back; None = the body's skin weights.
    # Measured (seed 3): with (0.5, 0.75, 0.9) front / (0.15, 0.3, 0.45) back, walking, the thigh went 1.5 cm
    # through the front lames and the back thigh 3 cm through the back ones (1068 verts); sitting 5 cm (1344).
    # A rigid top tier cannot work: on Hips the seated thigh goes 5 cm through it, on the thigh it rotates
    # about the hip joint and its top rises 6 cm out of the belt walking (8.6 sitting). So the top tier
    # bends with the groin on the skin's weights (as the base belly plate and the kit's top tasset lame,
    # book 13), the tiers below are rigid on the thigh.
    shares={2: ((None, 1.0), (None, 1.0)), 3: ((None, 1.0, 1.0), (None, 0.7, 1.0))},
    hang_z=0.93,                # below this the skirt's hull never narrows going down (the hip cover's taper
                                # pulled the front lames in between the thighs: it read as shorts)
)
SKIRT_DROP = (0.08, 0.15)   # seed range of the hem below the crotch
SKIRT_MAX_DROP = SKIRT_DROP[1]
RODILLERA = dict(al.RODILLERA,
                 ease=0.004,                # the thigh wrap hugs the skin
                 cup=(16, 0.0, 60, 0.050 * K), wing_at=(92, 0.0, 40, 0.058 * K),
                 cuisse=(-125, 125),        # front, outer and inner; the back of the thigh open
                 inner_drop=0.025)          # the top dips a little on the inner side
GREBA = dict(al.GREBA, back=-0.115 * K, bottom=(-0.478 * K, 0.018 * K),
             escarpe=dict(al.ESCARPE, toe='pointed', nose=0.025))   # pointed toe cap (refs femenina_21, 23)
BOTA = dict(al.BOTA, top=0.18 * K)
SIT_DROP = 0.40 * K         # hips down to knee height when sitting
FULL = (0.80, 1.80)         # sheet frame for the whole 1.70 m body: pivot z, ortho
FOOT = (0.11, 0.34)         # foot close-up: pivot z, ortho

# ------------------------------------------------------------------ thick heel (refs femenina_21, 23)
# Heel pose: Foot turned toes-down HEEL_DEG about its local -X (rest bones are identity: = world X, the
# character's left), Toes turned back the same so the ball and toes lie flat, hips raised by the lift
# measured in heel_lift() so the boot's ball touches z 0. The boot shell (skin weights) and the sabaton
# (rigid Foot / Toes) are built at rest and bend into it; the block heel is built IN the pose and taken
# back to rest through its bone (ab.unpose), so the FBX is in rest pose and needs the pose in Unity.
HEEL_DEG = 28               # plantar flexion (coordinator: 25-30)
HEEL = dict(
    top=(0.023, 0.030),     # half sizes (x, y) of the heel's top, under the boot heel (flared)
    base=(0.017, 0.020),    # half sizes at the ground: ~0.035 x 0.04
    fwd=0.006,              # the base sits this much forward of the top centre (the back slants)
    lift=0.008,             # height of the steel top-lift (its own sole) at the ground
    back=0.032,             # top centre this far in front of the boot's heel back
    round=4.0,              # superellipse exponent of the section (rounded corners)
)
TACON_JSON = os.path.join(ap.OUT, "tacon_f.json")
LIFT = [0.0]                # hip lift (m), measured once by heel_lift()

al.PANTALON = PANTALON      # al.frames pads the leg covers by the cloth thickness: use the brief's


def leg_line(x, y):
    u = min(1.0, max(0.0, (abs(x) - CUT["x"][0]) / (CUT["x"][1] - CUT["x"][0])))
    wf = al.smooth(0.5 + (LEG_C[1] - y) / CUT["blend"])
    return CUT["base"] + CUT["rise"] * (wf * u + (1 - wf) * al.smooth(u) ** CUT["p_back"])


# ------------------------------------------------------------------ brief (al.pants, high cut)

def brief(body, rig, st, name, keys):
    """al.pants cut straight at the waist and along the curved leg line: z is swapped for
    z - leg_line in a bisect at 0 (the true z rides along in a float layer and is put back), so the
    edge is one smooth curve, not face teeth. Female body keys."""
    me = body.data.copy()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    gi = {g.name: g.index for g in body.vertex_groups}
    want = {gi[n] for n in al.LEG_SKIN + ("Spine",) if n in gi}
    skin = next(i for i, m in enumerate(me.materials) if m and m.name.endswith(ab.BODY_SKIN_MAT))
    ok = [sum(g.weight for g in v.groups if g.group in want) > 0.5 for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(ok[v.index] for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0, 0, st["waist"]), plane_no=(0, 0, -1), clear_inner=True)
    oz = bm.verts.layers.float.new("oz")
    for v in bm.verts:
        v[oz] = v.co.z
        v.co.z -= leg_line(v.co.x, v.co.y)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-6,
                           plane_co=(0, 0, 0), plane_no=(0, 0, 1), clear_inner=True)
    for v in bm.verts:
        v.co.z = v[oz]
    bm.verts.layers.float.remove(oz)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    assert all(v.co.z > CUT["base"] - 0.01 for v in bm.verts), "leg cut: z not restored"
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.normal_update()
    for v in bm.verts:
        x, y, z = abs(v.co.x), v.co.y, v.co.z
        n = noise.noise(Vector((x * 12, y * 12, z * 55)))
        v.co += v.normal * (st["ease"] + st["folds"] * n)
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
        fp.copy_keys(ob, body, rig)
    print("%s: %d verts, %d tris" % (name, len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons)))
    return ob


def hip_cover(objs, zr=(0.86 * K, 1.14 * K)):
    """al.hip_cover over the female hip heights."""
    c = Vector((al.AXIS[0], al.AXIS[1], 0.0))
    ts = np.radians(np.arange(-180, 180, 3))
    zs = np.arange(zr[0], zr[1] + 1e-9, 0.005)
    C = ab.Cover(lambda t, z: c + Vector((0, 0, z)), lambda t, z: Vector((math.sin(t), -math.cos(t), 0.0)),
                 ts, zs, [(al.Inward(ab.tree(o), 0.4), 0.4) for o in objs], wrap_t=True)
    taper = al.HANG_TAPER * (zs[1] - zs[0])
    for i in range(len(zs) - 2, -1, -1):
        C.R[i] = np.maximum(C.R[i], C.R[i + 1] - taper)
    return C


def peto_edge(peto, C):
    """al.peto_edge starting below the female peto bottom (0.970; the male search began at 0.98)."""
    bvh, L = ab.tree(peto), 0.4
    ts = np.radians(np.arange(-180, 180, 3))
    bot, rin = [], []
    for t in ts:
        d = Vector((math.sin(t), -math.cos(t), 0.0))
        z = 0.98 * K
        while z < 1.2 * K and bvh.ray_cast(C.origin(t, z) + d * L, -d, L)[0] is None:
            z += 0.002
        bot.append(z)
        hit = bvh.ray_cast(C.origin(t, z + 0.012) + d * L, -d, L)
        rin.append(L - hit[3] - al.PETO_T if hit[0] is not None else C.r(t, z) + 0.02)
    bot = ab.blur(np.array([bot]), 2, 1, True)[0]
    per = 2 * math.pi
    return (lambda t: float(np.interp(t, ts, bot, period=per)),
            lambda t: float(np.interp(t, ts, rin, period=per)))


def skin_weights(body, bones):
    """f(co) -> the body's weights on bones at the nearest skin face (inverse-distance over its verts),
    normalized: the transfer the cloth gets by copying the skin."""
    from mathutils.bvhtree import BVHTree
    me = body.data
    gi = [body.vertex_groups[b].index for b in bones]
    W = [[sum(g.weight for g in v.groups if g.group == i) for i in gi] for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons]
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], polys)

    def f(co):
        loc, _, i, _ = bvh.find_nearest(co)
        vs = polys[i]
        k = [1 / ((me.vertices[j].co - loc).length + 1e-4) for j in vs]
        w = [sum(W[j][b] * x for j, x in zip(vs, k)) / sum(k) for b in range(len(bones))]
        t = sum(w)
        return {b: x / t for b, x in zip(bones, w) if x / t > 0.01} if t > 1e-6 else {"Hips": 1.0}
    return f


def hip_plate(C, edge, st, mats):
    """Left oval hip shell on the hull: straight top tucked under the peto, round bottom (half ellipse)
    down to st['low'], domed st['dome'] at the middle, rolled rim except the tucked top, one rivet.
    100 % Hips."""
    bot, rin = edge
    e, th = st["ease"], st["thick"]
    tc, hw = st["t"] * al.D2R, st["half"] * al.D2R
    hi = lambda t: bot(t) + st["tuck"]  # noqa: E731
    lo = lambda t: hi(t) - (hi(t) - st["low"]) * math.sqrt(max(0.0, 1 - ((t - tc) / hw) ** 2))  # noqa: E731

    def base(t):            # under the peto's inner face at the tuck
        zt = bot(t) + 0.5 * st["tuck"]
        return max(0.0015, min(e, rin(t) - C.r(t, zt) - th - ab.SEAM))

    def push(t, z, v):      # dome 0 at the bottom edge and from the peto's edge up (the tuck stays flat)
        u = (t - tc) / hw
        q = min(1.0, max(0.0, (z - lo(t)) / max(1e-4, bot(t) - lo(t))))
        return base(t) + st["dome"] * (1 - u * u) * 4 * q * (1 - q)
    w = hw * 0.97           # short flat ends, not points (as the knee cup)
    bm, rows = ab.grid(C, tc - w, tc + w, 32, lo, hi, 12, push)
    pp.outward(bm, C.origin(tc, st["low"]))
    ab.rim(bm, rows["hi"])
    out = [ab.obj(bm, "cadera", mats, {"Hips": 1.0})]
    ab.harden(out[0], th)
    bm = bmesh.new()
    z = hi(tc) - st["tuck"] - 0.012
    ab.rivet(bm, C.point(tc, z, push(tc, z, 0) + th), C.direction(tc, z), {"Hips": 1.0})
    out.append(ab.obj(bm, "cadera_remache", mats))
    return out


def belly_plate(C, edge, st, mats, skin):
    """Left half of the plate from under the breastplate down to the crotch, its bottom edge on the
    brief's leg line + margin (found on the hull by a few fixed-point steps). Skin weights."""
    bot, rin = edge
    e, th = st["ease"], st["thick"]
    hi = lambda t: bot(t) + st["tuck"]  # noqa: E731

    def lo(t):
        z = 0.9
        for _ in range(6):
            p = C.point(t, z, e)
            z = leg_line(p.x, p.y) + st["margin"]
        return min(z, hi(t) - st["tuck"] - st["min_h"])

    def push(t, z, v):      # under the breastplate's inner face at the tuck
        zt = bot(t) + 0.6 * st["tuck"]
        return max(0.0015, min(e, rin(t) - C.r(t, zt) - th - ab.SEAM))
    bm, rows = ab.grid(C, 0.0, st["side"] * al.D2R, al.NG["fauld"], lo, hi, 16, push)
    pp.outward(bm, C.origin(0, 0.92))
    ab.rim(bm, rows["hi"] | al.seam(bm))
    zm = (lo(0.0) + hi(0.0)) / 2

    def wts(co):            # the skin's weights; optionally toward Hips over the upper half
        w = skin(co)
        k = st["hips_top"] * al.smooth((co.z - zm) / 0.03)
        if k <= 0:
            return w
        w = {b: x * (1 - k) for b, x in w.items()}
        w["Hips"] = w.get("Hips", 0.0) + k
        return w
    ob = ab.obj(bm, "vientre", mats, wts)
    ab.harden(ob, th)
    print("belly plate: bottom z %.3f (centre) .. %.3f (side)" % (lo(0.0), lo(st["side"] * al.D2R)))
    return [ob]


def belt(C, st, mats):
    """Left half of the plate belt (100 % Hips), optional front plate over it."""
    lo = lambda t: st["z"] - st["h"] / 2 - st["dip"] * max(0.0, math.cos(t)) ** 2  # noqa: E731
    hi = lambda t: lo(t) + st["h"]  # noqa: E731
    bm, rows = ab.grid(C, 0.0, math.pi, 72, lo, hi, 4, lambda t, z, v: st["ease"])
    pp.outward(bm, C.origin(math.pi / 2, st["z"]))
    ab.rim(bm, rows["ends"])
    out = [ab.obj(bm, "cinturon", mats, {"Hips": 1.0})]
    ab.harden(out[0], st["thick"])
    if st["plate"]:
        tw, below, above, dome = st["plate"]
        base = st["ease"] + st["thick"] + ab.SEAM + al.LIFT
        bm, rows = ab.grid(C, 0.0, tw, 12, lambda t: lo(t) - below * math.cos(0.5 * math.pi * t / tw) ** 0.5,
                           lambda t: hi(t) + above, 6,
                           lambda t, z, v: base + dome * (1 - (t / tw) ** 2) * math.sin(math.pi * v))
        pp.outward(bm, C.origin(0.0, st["z"]))
        ab.rim(bm, al.seam(bm))
        ob = ab.obj(bm, "cinturon_placa", mats, {"Hips": 1.0})
        ab.harden(ob, st["thick"])
        out.append(ob)
    return out


def plate_skirt(C, edge, st, mats, skin):
    """Left half of the plate skirt hanging from edge (bot, rin: the belt's or the breastplate's bottom);
    skin: skin_weights() for the top tier."""
    bot, rin = edge
    C = copy.copy(C)        # own hull: hangs straight down below hang_z (see SKIRT)
    C.R = C.R.copy()
    for i in range(len(C.zs) - 2, -1, -1):
        if C.zs[i] < st["hang_z"]:
            C.R[i] = np.maximum(C.R[i], C.R[i + 1])
    n, nl, th, f, ov = st["rows"], st["lames"], st["thick"], st["flare"], st["overlap"]
    bell = lambda t, z: st["bell"] * max(0.0, bot(t) - z)  # noqa: E731
    zb = CROTCH - st["drop"]
    gap = st["gap"] * al.D2R
    w = (math.pi - nl * gap) / nl
    top = lambda t: bot(t) + st["tuck"]  # noqa: E731
    h = lambda t: (top(t) - zb + (n - 1) * ov) / n  # noqa: E731

    def base(t):            # under the anchor's inner face at the tuck; every tier the same (flare clears)
        zt = bot(t) + 0.5 * st["tuck"]
        return max(st["ease"], min(0.006, rin(t) - C.r(t, zt) - th - ab.SEAM))
    out, rivets = [], bmesh.new()
    for i in range(nl):
        t0 = gap / 2 + i * (w + gap)
        t1, tc = t0 + w, t0 + w / 2
        slit = (st["slit"] == "front" and tc < st["slit_w"] * al.D2R) or \
               (st["slit"] == "sides" and abs(tc - math.pi / 2) < st["slit_w"] * al.D2R)
        fw = (1 + math.cos(tc)) / 2
        for k in range(n):
            if slit and k > 0:
                continue
            hi = (lambda k: lambda t: top(t) - k * (h(t) - ov))(k)
            tip = st["tip"] if k == n - 1 else 0.0
            lo = (lambda hi, tip: lambda t: hi(t) - h(t) - tip * al.edge_shape("round", (t - tc) / (w / 2)))(hi, tip)
            bm, rows = ab.grid(C, t0, t1, 8, lo, hi, 6, lambda t, z, v: base(t) + f * (1 - v) + bell(t, z))
            pp.outward(bm, C.origin(tc, hi(tc)))
            ab.rim(bm, rows["hi"])
            sf, sb = st["shares"][n]
            if sf[k] is None:
                wts = skin
            else:
                s = sf[k] * fw + sb[k] * (1 - fw)
                wts = {"Hips": 1 - s, "LeftUpperLeg": s}
            ob = ab.obj(bm, "falda%d_%d" % (k, i), mats, wts)
            ab.harden(ob, th)
            out.append(ob)
            if k == 0:      # one rivet under the anchor: the lame hangs from it
                z = bot(tc) - 0.009
                v = (z - lo(tc)) / (hi(tc) - lo(tc))
                loc = C.point(tc, z, base(tc) + f * (1 - v) + bell(tc, z) + th)
                ab.rivet(rivets, loc, C.direction(tc, z), wts(loc) if callable(wts) else wts)
    out.append(ab.obj(rivets, "falda_remaches", mats))
    return out


def kit_legs(body, peto, rig, mats, C, kit, fin):
    """Belt kits: cinturon (belt, its front plate, hip plates unless a skirt) and falda (plate skirt).
    The skirt hangs from the belt (crop top) or straight from the breastplate (full peto, no belt)."""
    out = {}
    parts = []
    if kit["top"] == "corto":
        parts = belt(C, dict(BELT, plate=BELT_PLATE if kit.get("buckle") else None), mats)
        # measure the whole ring: on the left half alone the blurred edge rose into the misses at x = 0
        # (a tab of the first skirt lames stood above the belt, front and back)
        tmp = bpy.data.objects.new("cinturon_medida", parts[0].data.copy())
        bpy.context.scene.collection.objects.link(tmp)
        tmp = ab.mirrored(tmp, rig)
        edge = peto_edge(tmp, C)
        bpy.data.objects.remove(tmp)
        if not kit.get("skirt"):
            parts += hip_plate(C, edge, HIP_BELT, mats)
    else:
        edge = peto_edge(peto, C)
    if kit.get("skirt"):
        out["falda"] = fin(plate_skirt(C, edge, dict(SKIRT, **kit["skirt"]), mats, skin_weights(body, SKIN_BONES)),
                           "falda_placas")
    if parts:
        out["cinturon"] = fin(parts, "cinturon")
    return out


def pose_sit(r, k):
    """al.pose_sit with the hips dropped to this body's knee height."""
    pg.pose_arms_down(r, k)
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -SIT_DROP)) @ pb.matrix
    bpy.context.view_layer.update()
    for sd in ("Left", "Right"):
        pg.rotw(r, sd + "UpperLeg", (1, 0, 0), -90)
        pg.rotw(r, sd + "LowerLeg", (1, 0, 0), 90)


# ------------------------------------------------------------------ assembly

def build(body, peto, rig, mats, keys=True, kit=None):
    """kit (femenina_variantes.archetype): None = the base (belly plate + hip plates, thigh-high boots);
    else top 'completa'/'corto', skirt (SKIRT overrides) or None, buckle, boots ('muslo'/'rodilla')."""
    pg.reset_pose(rig)
    ab.UNDER[:] = []        # no shirt under the female peto yet
    out = {"pantalon": brief(body, rig, PANTALON, "pantalon" + SUFFIX, keys)}
    under = [body, out["pantalon"]]
    T, Kc, S = al.frames(rig, body)
    fin = lambda parts, n: ab.finish(parts, n + SUFFIX, body, rig, False)  # noqa: E731  (male keys off)
    if kit is None or (kit["top"] == "completa" and not kit.get("skirt")):
        C = hip_cover(under)
        skin = skin_weights(body, SKIN_BONES)
        edge = peto_edge(peto, C)
        parts = belly_plate(C, edge, PLATE, mats, skin)
        parts += hip_plate(C, edge, HIP, mats)
        out["faldar"] = fin(parts, "faldar")
    else:
        C = hip_cover(under, zr=(CROTCH - SKIRT_MAX_DROP - 0.04, 1.14 * K))   # down past the skirt's hem
        out.update(kit_legs(body, peto, rig, mats, C, kit, fin))
    # thigh wrap: al.knee's cuisse with no plate above, its top at the boot top
    s_top = al.s_of(T, BOOT_TOPS[kit["boots"]] if kit else BOOT_TOP) - RODILLERA["overlap"]
    out["rodilleras"] = fin(al.knee(T, Kc, s_top, [], RODILLERA, GREBA, mats), "rodilleras")
    bt = al.boot(body, BOTA, mats)
    F = al.foot_cover(rig, [body, bt])
    out["grebas"] = fin(al.greave(S, F, RODILLERA, GREBA, mats, [bt, block_heel(body, rig, mats)]), "grebas")
    if keys:
        for k in out:
            if k != "pantalon":
                fp.copy_keys(out[k], body, rig)
    for o in [peto] + list(out.values()):     # a vertex with no weight stays put when the hips move
        lone = sum(1 for v in o.data.vertices if sum(g.weight for g in v.groups) < 1e-4)
        assert lone == 0, "%s: %d unweighted verts" % (o.name, lone)
    return out


def heel(r, lift=True):
    """Apply the heel pose on top of the current one (both feet; hips raised by LIFT)."""
    for sd in ("Left", "Right"):
        for b, d in (("Foot", -HEEL_DEG), ("Toes", HEEL_DEG)):   # -X turns the toes down (measured)
            pb = r.pose.bones[sd + b]
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = Quaternion((1, 0, 0), math.radians(d)) @ pb.rotation_quaternion
    bpy.context.view_layer.update()
    if lift:
        pb = r.pose.bones["Hips"]
        pb.matrix = Matrix.Translation((0, 0, LIFT[0])) @ pb.matrix
        bpy.context.view_layer.update()


def heel_lift(body, rig):
    """Measure the heel pose: the lowest posed left-foot skin point (the ball) goes on the boot sole at
    z 0. Sets LIFT, prints the numbers and writes them for Unity (TACON_JSON)."""
    rest = [v.co.copy() for v in body.data.vertices]
    foot = [i for i, c in enumerate(rest) if c.x > 0.02 and c.z < 0.06]
    pg.reset_pose(rig)
    heel(rig, lift=False)
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    zs = [me.vertices[i].co.z for i in foot]
    yb = max(rest[i].y for i in foot)
    heel_z = min(me.vertices[i].co.z for i in foot if rest[i].y > yb - 0.03)
    ev.to_mesh_clear()
    pg.reset_pose(rig)
    LIFT[0] = -min(zs) + BOTA["ease"] + BOTA["thick"]
    print("heel pose: foot %d deg, toes %d deg, hip lift %.4f m, skin heel bottom at %.4f m" % (
        -HEEL_DEG, HEEL_DEG, LIFT[0], heel_z + LIFT[0]))
    with open(TACON_JSON, "w", encoding="utf-8") as f:
        json.dump({
            "foot_deg": -HEEL_DEG, "toes_deg": HEEL_DEG,
            "axis_bone_local": "X of Left/RightFoot and Left/RightToes (their rest rotation is identity)",
            "axis_world_blender": "+X = the character's left; negative (foot_deg) turns the toes down",
            "hip_lift_m": round(LIFT[0], 4),
            "note": "Thick-heel boots (grebas_f) are exported in rest pose: apply these rotations to both "
                    "feet and raise Hips by hip_lift_m while they are worn; check the sign in Unity "
                    "(the FBX export turns the rig 180 deg about Z): the toes must go down.",
        }, f, indent=2)
    return LIFT[0]


def block_heel(body, rig, mats):
    """Left block heel, built in the heel pose under the boot heel and taken back to rest through
    LeftFoot (100 %). Top: the boot underside (rest z -thick) carried by the Foot bone; base on z 0,
    a little forward and narrower; flared toward the top; a steel top-lift at the ground."""
    st = HEEL
    foot = [v.co for v in body.data.vertices if v.co.x > 0.02 and v.co.z < 0.02]
    yb = max(c.y for c in foot)
    back = [c for c in foot if c.y > yb - 0.05]
    c0 = Vector((sum(c.x for c in back) / len(back), yb - st["back"], -BOTA["thick"]))
    pg.reset_pose(rig)
    heel(rig)
    M = rig.pose.bones["LeftFoot"].matrix @ rig.data.bones["LeftFoot"].matrix_local.inverted()
    n = 24

    def ring(c, h):
        out = []
        for k in range(n):
            a = 2 * math.pi * k / n
            r = al.superellipse(a, st["round"])
            out.append(c + Vector((h[0] * r * math.cos(a), h[1] * r * math.sin(a), 0)))
        return out
    top = [M @ p for p in ring(c0, st["top"])]
    tc = sum(top, Vector()) / n
    base = ring(Vector((tc.x, tc.y - st["fwd"], 0.0)), st["base"])
    hz = tc.z
    vs = [0.0] + [st["lift"] / hz + (1 - st["lift"] / hz) * i / 8 for i in range(9)]
    bm = bmesh.new()
    rows = []
    for v in vs:            # z goes up linearly; the section widens as v^2 (flare at the top)
        rows.append([bm.verts.new(Vector((b.x + (t.x - b.x) * v * v, b.y + (t.y - b.y) * v * v, b.z + (t.z - b.z) * v)))
                     for b, t in zip(base, top)])
    for j, (a, b) in enumerate(zip(rows, rows[1:])):
        for k in range(n):
            bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])).material_index = 1 if j == 0 else 2
    bm.faces.new(rows[0][::-1]).material_index = 1
    bm.faces.new(rows[-1]).material_index = 2
    bm.normal_update()
    ob = ab.obj(bm, "tacon", mats, {"LeftFoot": 1.0})
    ab.unpose(ob, rig)
    pg.reset_pose(rig)
    print("block heel: %.4f m at its top centre, base %.3f x %.3f m" % (hz, 2 * st["base"][0], 2 * st["base"][1]))
    return ob


def min_abs_x(ob):
    """Closest any vertex comes to the mid plane: under ~0.003 the two inner thigh wraps touch."""
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    m = min(abs((ob.matrix_world @ v.co).x) for v in me.vertices)
    ev.to_mesh_clear()
    return m


POSES = [("de pie", al.pose_stand), ("paso", al.pose_walk), ("zancada", ap.pose_lunge),
         ("rodilla 90", al.pose_knee), ("sentado", pose_sit), ("lucha", al.pose_fight)]


def sheet(body, rig, objs, scene_objs, tiles):
    os.makedirs(tiles, exist_ok=True)
    body.hide_render = False
    mods = ab.outlines(scene_objs + list(objs.values()))
    shots = [[("de pie, frente", al.pose_stand, 0, FULL), ("de pie, tres cuartos", al.pose_stand, -35, FULL),
              ("de pie, perfil", al.pose_stand, -90, FULL), ("de pie, espalda", al.pose_stand, 180, FULL)],
             [("paso", al.pose_walk, -80, FULL), ("sentado", pose_sit, -60, FULL),
              ("lucha", al.pose_fight, -40, FULL), ("pie, perfil", al.pose_stand, -90, FOOT)]]
    rows = []
    for i, row in enumerate(shots):
        line = []
        for j, (lab, fn, rz, fr) in enumerate(row):
            pg.reset_pose(rig)
            fn(rig, 1.0)
            heel(rig)
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "p%d%d.png" % (i, j)), *fr))
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, SHEET)
    line = []               # foot close-up check (not a gallery sheet): standing and walking
    for j, (lab, fn, rz, fr) in enumerate([("pie de pie", al.pose_stand, -35, FOOT), ("pie de pie", al.pose_stand, -90, FOOT),
                                           ("pie paso", al.pose_walk, -80, (0.2, 0.6))]):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        heel(rig)
        line.append(ap.tile(rig, rz, lab + " cerca", os.path.join(tiles, "s%d.png" % j), *fr))
    pg.reset_pose(rig)
    pg.stitch([line], os.path.join(tiles, "pie_cerca.png"))
    ab.drop_outlines(mods)


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=PETO_BLEND)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_f"], ob["humano_f_rig"], ob[fp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    mats = list(peto.data.materials[:3])
    heel_lift(body, rig)
    objs = build(body, peto, rig, mats, keys="nokeys" not in args)
    allp = os.path.join(ap.OUT, "piernas" + SUFFIX + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=allp)
    for lab, fn in POSES:
        pg.reset_pose(rig)
        fn(rig, 1.0)
        heel(rig)
        al.report_poke(body, peto, objs, lab)
        print("poke %-12s %-16s faldar inside rodilleras %d; thigh wraps: closest to x = 0 %.4f" % (
            "", lab, ab.poke(objs["rodilleras"], objs["faldar"])[0], min_abs_x(objs["rodilleras"])))
    pg.reset_pose(rig)
    if "nosheet" not in args:
        sheet(body, rig, objs, [body, peto], os.path.join(ap.OUT, "_tiles_fem_piernas"))
    if "export" in args:
        for p in al.PIECES:
            name = p + SUFFIX
            bpy.ops.wm.open_mainfile(filepath=allp)
            for q in al.PIECES:
                if q != p:
                    bpy.data.objects.remove(bpy.data.objects[q + SUFFIX])
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            ap.export(bpy.data.objects["humano_f_rig"], [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
