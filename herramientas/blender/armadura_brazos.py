"""Heavy armour arm pieces, procedural, in the method of armadura_peto_placas.py: pauldrons
(hombreras), elbow cops (coderas) and vambraces (brazales).

    blender --background --factory-startup --python armadura_brazos.py

Needs salida/Armaduras/peto_placas_m.blend (run armadura_peto_placas.py first): the pieces are
measured against the body and the breastplate and worn with it on the sheets.

The body is measured with rays (BVH of the posed or rest mesh) on a regular grid of directions and
the hit radii are smoothed into a cover map, so every plate is a clean grid laid at a push above
the skin. Two frames:
- Fan (pauldrons): around the shoulder joint, longitude th in the frontal plane (0 = up, + out and
  down the arm) and latitude ps toward the front. Lame edges are lines of constant th, so they
  converge to the front and back like real lames riveted there. Built with the arms down (the shape
  that matters), then un-posed through the blended bone matrices; each lame is rigid with its own
  share of UpperArm, so raising the arm slides the lames under each other.
- Limb (elbow cops, vambraces): around the arm axis in rest pose, angle ph (0 = outer side, +90 =
  elbow point) and distance s from the elbow along the axis.
STYLE dicts hold every shape choice; variant(seed) jitters them. Left side is built, right mirrored.
Out: salida/Armaduras/{hombreras,coderas,brazales}_m.blend/.fbx and sheets in docs/galeria/personajes/.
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
from mathutils.bvhtree import BVHTree  # noqa: E402

import armadura_pesada as ap  # noqa: E402  (tile, export, verify)
import armadura_peto as pa  # noqa: E402  (shape keys, outline, poke, add_box)
import armadura_peto_mcp as pm  # noqa: E402  (sharpen)
import armadura_peto_placas as pp  # noqa: E402  (rims, harden, outward, to_object)
import comun  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid_galeria as vg  # noqa: E402

PETO_BLEND = os.path.join(ap.OUT, pp.NAME + ".blend")
PIECES = ("camisa", "hombreras", "coderas", "brazales")
UNDER = []          # garments worn under the plates (the shirt): measured as skin, so plates clear them
GROUPS = ("LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand")
D2R = math.pi / 180

# ------------------------------------------------------------------ styles (one design each)
HOMBRERA = dict(
    ease=0.010, thick=0.006,
    stand=0.018,                 # the whole pauldron stands this far off (reads big, like the reference)
    cap=(-38, -22, 56),          # th (deg): inner edge at the centre, inner edge at the ends, bottom edge
    reach=(64, 60),              # ps (deg) front, back of the cap
    dome=0.020,                  # cap swell
    crest=0.010, crest_w=12,     # rib along the cap centre (height, half width deg); 0 = none
    lames=3, lame_h=31, overlap=9,     # lames: count, height and overlap (deg of th)
    wrap=4,                      # each lame reaches this much further front and back (deg)
    flare=0.011,                 # each plate stands this much further out at its bottom edge
    bottom="round", drop=10,     # bottom outline (BOTTOMS) and its depth (deg)
    share=(0.25, 1.0, 1.0),       # UpperArm share: cap bottom edge (0 from th = 0 inward), first lame, last lame (lames under 1 collapse in big rotations: linear blend skinning)
)
BOTTOMS = ("round", "pointed", "straight", "wave")
CODERA = dict(
    ease=0.008, thick=0.006,
    cup=(92, 0.0, 70, 0.054),      # centre ph (deg), centre s, half width (deg), half height (m)
    dome=0.018, point=0.25,      # cup swell, how much the cup points down the forearm
    wing="corazon",              # side wing outline (WINGS)
    wing_at=(5, -0.006, 70, 0.058),   # centre ph, s, half width, half height
    wing_dome=0.006, flutes=(0.0, 5),  # wing swell; radial flutes (height, count)
    share=0.5,                   # LowerArm share (rest is UpperArm)
)
WINGS = ("redondo", "corazon", "abanico", "punta")
BRAZAL = dict(
    ease=0.007, thick=0.005,
    span=(0.036, 0.235),         # s from the elbow: top edge, wrist edge
    gap=48,                      # open on the inner (palm) side, degrees
    point=0.035,                 # top edge rises this much at the outer side (tucks under the cop)
    crook=0.035,                 # and drops this much at the elbow crook (front), clear of the biceps
    flare=0.010, flare_from=0.62,     # wrist flare and where it starts (fraction of the length)
    ridge=0.006, ridge_w=22,     # keel along the outer side (height, half width deg)
    straps=(0.09, 0.185), strap=(0.014, 0.0025),   # strap s positions; width, thickness
    cuff=False, cuff_h=0.026,    # separate wrist lame (Hand share 0.35)
)
NG = dict(ps=40, th_cap=16, th_lame=5, ph=56, s=22, rings=8, seg=40)    # grid density
RIVET_R = 0.0045
SEAM = 0.0035                    # clearance between stacked layers




# ------------------------------------------------------------------ measuring

def tree(obj, keep=None, normals=False):
    """BVH of the evaluated (posed) mesh in world space; keep(vertex indices) filters faces.
    normals=True also returns the mesh's own face normals by BVH index (BVH winding may differ)."""
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    mw = obj.matrix_world
    verts = [mw @ v.co for v in me.vertices]
    sel = [p for p in me.polygons if keep is None or keep(p.vertices)]
    polys = [tuple(p.vertices) for p in sel]
    nrm = [mw.to_3x3() @ p.normal for p in sel]
    ev.to_mesh_clear()
    bvh = BVHTree.FromPolygons(verts, polys)
    return (bvh, nrm) if normals else bvh


def arm_faces(body, side="Left"):
    """Face filter: faces whose vertices belong mostly to the arm (Shoulder, UpperArm, LowerArm)."""
    idx = {g.index for g in body.vertex_groups if g.name in {side + b for b in ("Shoulder", "UpperArm", "LowerArm")}}
    w = [sum(g.weight for g in v.groups if g.group in idx) for v in body.data.vertices]
    return lambda vs: sum(w[i] for i in vs) / len(vs) > 0.5


def blur(a, n, axis, wrap):
    k = np.ones(2 * n + 1) / (2 * n + 1)
    pad = np.pad(a, [(n, n) if ax == axis else (0, 0) for ax in range(2)], mode="wrap" if wrap else "edge")
    return np.apply_along_axis(lambda r: np.convolve(r, k, mode="valid"), axis, pad)


class Cover:
    """Hit radius map R[z, t] for rays origin(t, z) + r * direction(t, z), smoothed, never below
    the raw hits. trees: [(bvh, max distance)]; the farthest first hit wins (skin or plate)."""

    def __init__(self, origin, direction, ts, zs, trees, wrap_t=False, n=(2, 2)):
        self.origin, self.direction, self.ts, self.zs = origin, direction, ts, zs
        R = np.full((len(zs), len(ts)), np.nan)
        for i, z in enumerate(zs):
            for j, t in enumerate(ts):
                o, d = origin(t, z), direction(t, z)
                for bvh, lim in trees:
                    hit = bvh.ray_cast(o, d, lim)
                    if hit[0] is not None and not (hit[3] <= np.nan_to_num(R[i, j])):
                        R[i, j] = hit[3]
        for i in range(len(zs)):              # misses take the row before (or the nearest hit)
            row = R[i]
            if np.isnan(row).all():
                R[i] = R[i - 1] if i else 0.03
            else:
                row[np.isnan(row)] = np.nanmax(row)
        raw = R.copy()
        R = np.maximum(blur(blur(R, n[0], 1, wrap_t), n[1], 0, False), raw)
        self.R = np.maximum(blur(blur(R, 1, 1, wrap_t), 1, 0, False), raw)
        self.wrap = wrap_t

    def r(self, t, z):
        ts, zs = self.ts, self.zs
        if self.wrap:
            t = ts[0] + (t - ts[0]) % (2 * math.pi)
        fi = float(np.interp(z, zs, np.arange(len(zs))))
        fj = float(np.interp(t, ts, np.arange(len(ts))))
        i0, j0 = int(fi), int(fj)
        i1, j1 = min(i0 + 1, len(zs) - 1), (j0 + 1) % len(ts) if self.wrap else min(j0 + 1, len(ts) - 1)
        u, v = fi - i0, fj - j0
        R = self.R
        return ((R[i0, j0] * (1 - v) + R[i0, j1] * v) * (1 - u) + (R[i1, j0] * (1 - v) + R[i1, j1] * v) * u)

    def point(self, t, z, push):
        return self.origin(t, z) + self.direction(t, z) * (self.r(t, z) + push)


# ------------------------------------------------------------------ plates

def grid(C, t0, t1, nu, lo, hi, nv, push):
    """Quad grid over t in [t0, t1], z from lo(t) to hi(t); push(t, z, v) with v = 0..1 up the rows.
    Returns bmesh and its edge rows (t ends, lo edge, hi edge) as vert sets."""
    bm = bmesh.new()
    cols = []
    for i in range(nu + 1):
        t = t0 + (t1 - t0) * i / nu
        a, b = lo(t), hi(t)
        cols.append([bm.verts.new(C.point(t, a + (b - a) * j / nv, push(t, a + (b - a) * j / nv, j / nv)))
                     for j in range(nv + 1)])
    for a, b in zip(cols, cols[1:]):
        for j in range(nv):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    return bm, dict(ends=set(cols[0]) | set(cols[-1]), lo={c[0] for c in cols}, hi={c[-1] for c in cols})


def polar(C, centre, half, shape, push, rings, seg):
    """Oval plate on the cover map: (t, z) = centre + half * rho * shape(a) * (cos a, sin a);
    push(rho, a). Pole vertex at the centre, quad rings out to the outline."""
    bm = bmesh.new()
    tc, zc = centre
    ht, hz = half
    pole = bm.verts.new(C.point(tc, zc, push(0.0, 0.0)))
    ringv = []
    for j in range(1, rings + 1):
        rho = j / rings
        ring = []
        for k in range(seg):
            a = 2 * math.pi * k / seg
            r = rho * shape(a)
            ring.append(bm.verts.new(C.point(tc + ht * r * math.cos(a), zc + hz * r * math.sin(a), push(rho, a))))
        ringv.append(ring)
    for k in range(seg):
        bm.faces.new((pole, ringv[0][k], ringv[0][(k + 1) % seg]))
    for a, b in zip(ringv, ringv[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    return bm


def rim(bm, skip=()):
    """Rolled rim on the open edges, except edges whose two verts are in skip (tucked edges)."""
    skip = set(skip)
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary and not (e.verts[0] in skip and e.verts[1] in skip)])


def weigh(bm, wts):
    """wts: {group: weight}, or a function of the vertex position returning one."""
    dl = bm.verts.layers.deform.verify()
    for v in bm.verts:
        for g, w in (wts(v.co) if callable(wts) else wts).items():
            v[dl][GROUPS.index(g)] = w


def obj(bm, name, mats, wts=None):
    if wts:
        weigh(bm, wts)
    ob = pp.to_object(bm, name, mats)
    for g in GROUPS:
        ob.vertex_groups.new(name=g)
    return ob


def harden(ob, thick, clamp=True):
    """pp.harden keeps material 0/1 only; clamp=False keeps leather (2) on straps."""
    if clamp:
        return pp.harden(ob, thick)
    sol = ob.modifiers.new("solid", "SOLIDIFY")
    sol.thickness, sol.offset, sol.use_rim = thick, 1.0, True
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier=sol.name)


def rivet(bm, loc, nrm, wts, mat=1, r=RIVET_R):
    dl = bm.verts.layers.deform.verify()
    r = bmesh.ops.create_icosphere(bm, subdivisions=2 if r > RIVET_R else 1, radius=r)
    q = nrm.to_track_quat("Z", "Y")
    for v in r["verts"]:
        v.co = q @ Vector((v.co.x, v.co.y, v.co.z * 0.6)) + loc
        for g, w in wts.items():
            v[dl][GROUPS.index(g)] = w
    for f in {f for v in r["verts"] for f in v.link_faces}:
        f.material_index = mat


def join(objs, name):
    objs = [o for o in objs if o.data.polygons]
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, object=objs[0]):
        bpy.ops.object.join()
    ob = objs[0]
    ob.name = ob.data.name = name
    return ob


# ------------------------------------------------------------------ shirt (from the body skin)

CAMISA = dict(
    ease=0.004, loose=0.002,     # off the skin; extra at the belly and lower back (the cloth hangs)
    waist=0.975, neck=1.48, cuff=0.60,    # straight cuts: hem z, collar z (under the gorget), sleeve end |x|
    folds=0.0022,                # wrinkle depth: rings on the sleeves, horizontal on the torso
    hem=(0.0015, 0.004),         # hem and cuff lip: out along the normal, out past the edge
    thick=0.0015,
)
CLOTH = {n: dict(col=c, metal=0.0, rough=(0.85, 1.0), src="rough_linen", alb=False, mix=0.25, rep=4.0, nor=0.6,
                emit=0.1) for n, c in (("tela", (0.075, 0.075, 0.085)), ("tela_borde", (0.13, 0.13, 0.14)))}   # see pp.SOFT
TORSO_ARMS = ("Hips", "Spine", "Chest", "UpperChest") + tuple(
    sd + b for sd in ("Left", "Right") for b in ("Shoulder", "UpperArm", "LowerArm"))
BODY_SKIN_MAT = "Body_00_SKIN"   # VRoid body material (the face and eyes are other materials)


def skin_slot(me):
    """Index of the VRoid body skin material; a rebuilt .blend names it '..._Body_00_SKIN.002' (2026-11-24 peto)."""
    return next(i for i, m in enumerate(me.materials) if m and m.name.split(".")[0].endswith(BODY_SKIN_MAT))


def cloth_mat(name):
    """Dark linen: Poly Haven weave on world-scale UVs (see pp.pbr_mat), sheen at grazing angles so it
    reads as fabric next to the steel."""
    return pp.pbr_mat(name, CLOTH[name], sheen=0.6)


def shirt(body, rig, st, name, keys):
    """Long-sleeved shirt: the body's own torso and arm skin (so it skins exactly like the body),
    one subdivision, pushed out along the normals with wrinkles, lipped hem, collar and cuffs."""
    me = body.data.copy()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    gi = {g.name: g.index for g in body.vertex_groups}
    want = {gi[n] for n in TORSO_ARMS}
    head = {gi[n] for n in ("Neck", "Head")}
    skin = skin_slot(me)

    def keep(v):
        w = sum(g.weight for g in v.groups if g.group in want)
        h = sum(g.weight for g in v.groups if g.group in head)
        return w > 0.5 and h < 0.5

    ok = [keep(v) for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(ok[v.index] for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)   # VRoid splits the skin at UV seams
    c, w = st["cuff"], st["waist"]
    for co, no in (((0, 0, w), (0, 0, 1)), ((0, 0, st["neck"]), (0, 0, -1)), ((c, 0, 0), (-1, 0, 0)),
                   ((-c, 0, 0), (1, 0, 0))):     # clean straight edges; keeps the side the normal faces
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                               plane_co=co, plane_no=no, clear_inner=True)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.normal_update()
    for v in bm.verts:
        x, y, z = abs(v.co.x), v.co.y, v.co.z
        if x > 0.17:    # sleeve: rings around the arm
            n = noise.noise(Vector((x * 70, y * 8, z * 8)))
        else:           # torso: soft horizontal folds
            n = noise.noise(Vector((x * 10, y * 10, z * 45)))
        sag = st["loose"] * max(0.0, min(1.0, (1.12 - z) / 0.12))
        v.co += v.normal * (st["ease"] + sag + st["folds"] * n)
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
        me.materials.append(cloth_mat(n))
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


# ------------------------------------------------------------------ pauldron (posed, arms down)

def fan(body, peto, rig):
    """Cover maps around the posed left shoulder joint: whole body + breastplate (cap), arm only (lames)."""
    c = rig.matrix_world @ rig.pose.bones["LeftUpperArm"].head
    X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))

    def d(ps, th):
        return (X * math.sin(th) + Z * math.cos(th)) * math.cos(ps) - Y * math.sin(ps)

    ts = np.radians(np.arange(-84, 84.1, 3))
    zs = np.radians(np.arange(-72, 162.1, 3))
    skin = [body] + UNDER
    full = Cover(lambda t, z: c, d, ts, zs, [(tree(o), 0.15) for o in skin] + [(tree(peto), 0.14)])
    arm = Cover(lambda t, z: c, d, ts, zs, [(tree(o, arm_faces(o)), 0.16) for o in skin])
    return full, arm


def bottom_fn(st):
    kind, drop = st["bottom"], st["drop"] * D2R
    reach = max(st["reach"]) * D2R

    def f(ps):
        u = min(1.0, abs(ps) / reach)
        if kind == "round":
            return drop * math.cos(0.5 * math.pi * u)
        if kind == "pointed":
            return drop * (1 - u)
        if kind == "wave":
            return drop * 0.5 * (1 + math.cos(3 * math.pi * u)) * (1 - 0.5 * u)
        return 0.0
    return f


def pauldron(body, peto, rig, mats, st):
    """Left pauldron in the posed space: cap + lames + rivets; returns objects (weighted)."""
    full, arm = fan(body, peto, rig)
    e, f, th = st["ease"], st["flare"], st["thick"]
    i0, i1, b0 = (a * D2R for a in st["cap"])
    rf, rb = (a * D2R for a in st["reach"])
    bot = bottom_fn(st)
    cw = st["crest_w"] * D2R

    def cap_push(t, z, v):
        crest = st["crest"] * max(0.0, 1 - abs(t) / cw)
        side = math.cos(0.5 * math.pi * min(1.0, abs(t) / max(rf, rb))) ** 0.5
        return e + st["stand"] + f * v + st["dome"] * math.sin(math.pi * v) * side + crest * (1 - v ** 4)

    inner = lambda t: i0 + (i1 - i0) * (abs(t) / (rf if t > 0 else rb)) ** 2  # noqa: E731
    cap_hi = lambda t: b0 + bot(t)  # noqa: E731
    out = []
    bm, rows = grid(full, -rb, rf, NG["ps"], inner, cap_hi, NG["th_cap"], cap_push)
    pp.outward(bm, full.origin(0, 0))
    rim(bm)
    share = st["share"]
    c = full.origin(0, 0)

    def cap_w(p):           # the cap flexes: inner half with the torso, bottom edge partly with the arm
        u = max(0.0, min(1.0, math.atan2(p.x - c.x, p.z - c.z) / b0))
        w = share[0] * u * u * (3 - 2 * u)
        return {"LeftShoulder": 1 - w, "LeftUpperArm": w}
    out.append(obj(bm, "copa", mats, cap_w))
    h, ov = st["lame_h"] * D2R, st["overlap"] * D2R
    prev_hi = cap_hi
    spots = [(0.0, (b0 + i0) * 0.5, out[-1], 0.0, cap_push(0, 0, 0.5))]
    n = st["lames"]
    for k in range(n):
        lo = (lambda p: lambda t: p(t) - ov)(prev_hi)
        hi = (lambda p: lambda t: p(t) - ov + h)(prev_hi)
        wr = st["wrap"] * D2R * (k + 1)
        bm, rows = grid(arm, -(rb + wr), rf + wr, NG["ps"], lo, hi, NG["th_lame"],
                        lambda t, z, v: e + st["stand"] + f * v)
        pp.outward(bm, arm.origin(0, 0))
        rim(bm, rows["lo"])
        s = share[1] + (share[2] - share[1]) * (k / max(1, n - 1))
        out.append(obj(bm, "lama%d" % k, mats, {"LeftShoulder": 1 - s, "LeftUpperArm": s}))
        for tt in (-(rb + wr) + 0.12, rf + wr - 0.12):
            spots.append((tt, (lo(tt) + hi(tt)) * 0.5, out[-1], s, e + st["stand"] + f * 0.5))
        prev_hi = hi
    for ob in out:
        harden(ob, th)
    bm = bmesh.new()
    for t, z, ob, s, push in spots[1:]:
        C = arm
        rivet(bm, C.point(t, z, push + th), C.direction(t, z), {"LeftShoulder": 1 - s, "LeftUpperArm": s})
    out.append(obj(bm, "remaches", mats))
    return out


def unpose(ob, rig):
    """Rest-pose coordinates of a mesh modelled in the current pose: v = (sum w M)^-1 v."""
    M = {pb.name: pb.matrix @ rig.data.bones[pb.name].matrix_local.inverted() for pb in rig.pose.bones}
    names = {g.index: g.name for g in ob.vertex_groups}
    for v in ob.data.vertices:
        tot = sum(g.weight for g in v.groups)
        acc = Matrix.Diagonal((0, 0, 0, 0))
        for g in v.groups:
            acc = acc + M[names[g.group]] * (g.weight / tot)
        v.co = acc.inverted() @ v.co


# ------------------------------------------------------------------ elbow and forearm (rest pose)

def limb(body, rig, a, b, srange):
    """Cover map around the rest-pose arm axis from bone head a toward bone head b, origin at the elbow."""
    bones = rig.data.bones
    o = bones["LeftLowerArm"].head_local.copy()
    ax = (bones[b].head_local - bones[a].head_local).normalized()
    up = (Vector((0, 0, 1)) - ax * ax.z).normalized()
    back = ax.cross(up)
    if back.y < 0:
        back = -back

    def d(ph, s):
        return up * math.cos(ph) + back * math.sin(ph)

    ts = np.radians(np.arange(-180, 180, 5))
    zs = np.arange(srange[0], srange[1] + 1e-9, 0.005)
    return Cover(lambda t, z: o + ax * z, d, ts, zs, [(tree(x), 0.12) for x in [body] + UNDER],
                 wrap_t=True, n=(2, 3))


def wing_shape(kind):
    if kind == "corazon":   # two lobes up, point down the forearm side (a = -90 deg)
        return lambda a: 0.75 + 0.25 * math.sin(a) ** 2 + 0.18 * math.sin(a) - 0.12 * math.cos(2 * a)
    if kind == "abanico":   # broad fan: wide toward the outside
        return lambda a: 0.8 + 0.2 * math.cos(a) ** 2
    if kind == "punta":     # pointed toward the shoulder and the hand
        return lambda a: 0.7 + 0.35 * abs(math.sin(a)) ** 3
    return lambda a: 1.0


def couter(body, rig, mats, st):
    C = limb(body, rig, "LeftUpperArm", "LeftHand", (-0.11, 0.11))
    e, th = st["ease"], st["thick"]
    pc, sc, hw, hs = st["cup"]
    wts = {"LeftUpperArm": 1 - st["share"], "LeftLowerArm": st["share"]}
    cup_shape = lambda a: 1.0 + st["point"] * max(0.0, math.sin(a)) ** 3  # noqa: E731  (+s = forearm)
    bm = polar(C, (pc * D2R, sc), (hw * D2R, hs), cup_shape,
               lambda rho, a: e + st["dome"] * (1 - rho * rho), NG["rings"], NG["seg"])
    pp.outward(bm, C.origin(0, sc))
    rim(bm)
    out = [obj(bm, "copa", mats, wts)]
    pw, sw, ww, hw2 = st["wing_at"]
    # the wing rides over the cup's edge: lift = cup push where they meet + plate + clearance
    meet = (pw + ww - pc) / hw
    lift = e + st["dome"] * max(0.0, 1 - meet * meet) + th + SEAM
    fh, fn = st["flutes"]
    bm = polar(C, (pw * D2R, sw), (ww * D2R, hw2), wing_shape(st["wing"]),
               lambda rho, a: lift + st["wing_dome"] * (1 - rho * rho) + fh * rho * max(0.0, math.cos(fn * a)),
               NG["rings"], NG["seg"])
    pp.outward(bm, C.origin(0, sw))
    rim(bm)
    out.append(obj(bm, "ala", mats, wts))
    for ob in out:
        harden(ob, th)
    bm = bmesh.new()      # one boss where the wing is riveted to the cop, plus one at each cup side
    rivet(bm, C.point(pw * D2R, sw, lift + th + st["wing_dome"]), C.direction(pw * D2R, sw), wts, r=0.0075)
    for t in ((pc - hw * 0.75) * D2R, (pc + hw * 0.75) * D2R):
        rivet(bm, C.point(t, sc, e + th + st["dome"] * 0.44), C.direction(t, sc), wts)
    out.append(obj(bm, "remaches", mats))
    return out


def vambrace(body, rig, mats, st):
    C = limb(body, rig, "LeftLowerArm", "LeftHand", (0.0, 0.27))
    e, th = st["ease"], st["thick"]
    s0, s1 = st["span"]
    g = math.pi - st["gap"] * D2R / 2
    rw = st["ridge_w"] * D2R

    def push(t, s, v=0.0):
        u = max(0.0, (s - s0) / (s1 - s0) - st["flare_from"]) / (1 - st["flare_from"])
        return e + st["flare"] * u * u * (3 - 2 * u) + st["ridge"] * max(0.0, 1 - abs(t) / rw)

    top = lambda t: (s0 - st["point"] * max(0.0, 1 - abs(t) / (0.5 * math.pi)) ** 1.5  # noqa: E731
                     + st["crook"] * max(0.0, -math.sin(t)) ** 2)
    bm, rows = grid(C, -g, g, NG["ph"], top, lambda t: s1, NG["s"], push)
    pp.outward(bm, C.origin(0, (s0 + s1) / 2))
    rim(bm)
    w = {"LeftLowerArm": 1.0}
    out = [obj(bm, "brazal", mats, w)]
    if st["cuff"]:
        hc = st["cuff_h"]
        bm, rows = grid(C, -g, g, NG["ph"], lambda t: s1 - 0.008, lambda t: s1 + hc, 4,
                        lambda t, s, v: push(t, s1) + th + SEAM + 0.006 * v)
        pp.outward(bm, C.origin(0, s1))
        rim(bm)
        out.append(obj(bm, "puno", mats, {"LeftLowerArm": 0.65, "LeftHand": 0.35}))
    for ob in out:
        harden(ob, th)
    sw, sth = st["strap"]
    for k, sz in enumerate(st["straps"]):
        bm, rows = grid(C, -math.pi, math.pi, 72, lambda t: sz - sw / 2, lambda t: sz + sw / 2, 1,
                        lambda t, s, v: push(t, s) + th + 0.0015)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)      # close the ring
        pp.outward(bm, C.origin(0, sz))
        for f in bm.faces:
            f.material_index = 2
        ob = obj(bm, "correa%d" % k, mats, w)
        harden(ob, sth, clamp=False)
        out.append(ob)
    bm = bmesh.new()
    dl = bm.verts.layers.deform.verify()
    for sz in st["straps"]:
        loc = C.point(math.pi, sz, push(math.pi, sz) + th + 0.004)
        n = C.direction(math.pi, sz)
        pa.add_box(bm, loc, (0.006, 0.020, sw * 1.5), 1, n)
    for v in bm.verts:
        v[dl][GROUPS.index("LeftLowerArm")] = 1.0
    out.append(obj(bm, "hebillas", mats))
    return out


# ------------------------------------------------------------------ assembly

def mirrored(ob, rig):
    """Right-side copy (x flipped, normals flipped, groups Left -> Right) joined into ob."""
    me = ob.data.copy()
    me.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
    me.flip_normals()
    ob2 = bpy.data.objects.new(ob.name + "_R", me)
    bpy.context.scene.collection.objects.link(ob2)
    used = {x.group for v in me.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob2.vertex_groups if "Right" in g.name and g.index not in used]:
        ob2.vertex_groups.remove(g)  # an empty Right group (GROUPS has RightUpperLeg after armadura_tela) made the rename .001: no bone
    for g in ob2.vertex_groups:      # group names live on the mesh: the copy already has them
        g.name = g.name.replace("Left", "Right")
    bad = [g.name for g in ob2.vertex_groups if "." in g.name]
    assert not bad, "mirrored %s: groups %s name no bone" % (ob.name, bad)
    return join([ob, ob2], ob.name)


def finish(parts, name, body, rig, keys):
    ob = join(parts, name)
    if rig.pose.bones["LeftUpperArm"].matrix != rig.data.bones["LeftUpperArm"].matrix_local:
        unpose(ob, rig)
    pg.reset_pose(rig)
    ob = mirrored(ob, rig)
    pm.sharpen(ob)
    pp.world_uv(ob)
    for g in list(ob.vertex_groups):     # drop empty groups
        if not any(g.index in {x.group for x in v.groups} for v in ob.data.vertices):
            ob.vertex_groups.remove(g)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    if keys:
        pa.copy_body_keys(ob, body, rig)
    print("%s: %d verts, %d tris" % (name, len(ob.data.vertices), sum(len(p.vertices) - 2 for p in ob.data.polygons)))
    return ob


def build(body, peto, rig, mats, styles, suffix="_m", keys=True):
    """styles: dict piece -> style. Returns dict piece -> object (rest pose, weighted, rigged).
    The shirt (if asked) is built first and the plates are measured over it."""
    out = {}
    pg.reset_pose(rig)
    if "camisa" in styles:
        out["camisa"] = shirt(body, rig, styles["camisa"], "camisa" + suffix, keys)
        UNDER[:] = [out["camisa"]]
    if "hombreras" in styles:
        pg.reset_pose(rig)
        pg.pose_arms_down(rig, 1.0)
        out["hombreras"] = finish(pauldron(body, peto, rig, mats, styles["hombreras"]),
                                  "hombreras" + suffix, body, rig, keys)
    pg.reset_pose(rig)
    if "coderas" in styles:
        out["coderas"] = finish(couter(body, rig, mats, styles["coderas"]), "coderas" + suffix, body, rig, keys)
    if "brazales" in styles:
        out["brazales"] = finish(vambrace(body, rig, mats, styles["brazales"]), "brazales" + suffix, body, rig, keys)
    return out


def variant(seed):
    """One random arm kit: (hombrera, codera, brazal) styles."""
    r = random.Random(seed)
    j = lambda v, a: v + r.uniform(-a, a)  # noqa: E731
    h = dict(HOMBRERA)
    h["lames"] = r.choice((2, 3, 3, 4))
    h["lame_h"] = j(31, 4) * (3 / h["lames"]) ** 0.4
    h["cap"] = (j(-38, 6), j(-22, 6), j(56, 8))
    h["reach"] = (j(64, 10), j(60, 10))
    h["stand"] = r.uniform(0.008, 0.030)
    h["dome"] = r.uniform(0.008, 0.030)
    h["crest"] = r.choice((0.0, 0.012, 0.020))
    h["flare"] = r.uniform(0.009, 0.016)
    h["bottom"] = r.choice(BOTTOMS)
    h["drop"] = j(10, 6)
    c = dict(CODERA)
    c["wing"] = r.choice(WINGS)
    c["wing_at"] = (j(5, 8), j(-0.006, 0.008), j(62, 12), j(0.050, 0.012))
    c["dome"] = j(0.018, 0.008)
    c["flutes"] = r.choice(((0.0, 5), (0.005, 4), (0.005, 6)))
    b = dict(BRAZAL)
    b["span"] = (j(0.036, 0.006), j(0.235, 0.015))
    b["flare"] = r.uniform(0.004, 0.020)
    b["ridge"] = r.choice((0.0, 0.006, 0.009))
    b["point"] = r.uniform(0.015, 0.055)
    b["straps"] = r.choice(((0.09, 0.185), (0.14,), (0.075, 0.13, 0.19)))
    b["cuff"] = r.random() < 0.4
    return dict(hombreras=h, coderas=c, brazales=b)


# ------------------------------------------------------------------ sheets

def pose_forward(r, k):
    """Both arms reaching forward at shoulder height, elbows a little bent (combat reach)."""
    for s in (1, -1):
        pg.side(r, s, "UpperArm", (0, 0, 1), -80)
        pg.side(r, s, "UpperArm", (0, 1, 0), 15)
        pg.side(r, s, "LowerArm", (0, 0, 1), -25)


def pose_bent(r, k):
    """Arms down with the elbows bent forward (couter check)."""
    pg.pose_arms_down(r, k)
    for s in ("Left", "Right"):
        pg.rotw(r, s + "LowerArm", (1, 0, 0), -95)


def poke(target, ob):
    """Vertices of ob (current pose) behind target's surface: armour inside the skin, or a piece
    sunk into the breastplate. Nearest-face test, so pieces that wrap a limb with a gap count 0."""
    lines = [m for o in (target, ob) for m in o.modifiers if m.name == "contorno" and m.show_viewport]
    for m in lines:                     # the inverted hull would count as a surface
        m.show_viewport = False
    dg = bpy.context.evaluated_depsgraph_get()
    bvh, nrms = tree(target, normals=True)
    ev = ob.evaluated_get(dg)
    me = ev.to_mesh()
    bad = 0
    for v in me.vertices:
        p = ob.matrix_world @ v.co
        loc, _, i, dist = bvh.find_nearest(p, 0.05)
        if loc is not None and (p - loc).dot(nrms[i]) < -0.002:
            bad += 1
    n = len(me.vertices)
    ev.to_mesh_clear()
    for m in lines:
        m.show_viewport = True
    return bad, n


def outlines(objs):
    return [pa.outline(o, pa.OUTLINE[1] if o.name.startswith("humano") else pa.OUTLINE[0]) for o in objs]


def drop_outlines(mods):
    for md in mods:
        ob = md.id_data
        ob.modifiers.remove(md)
        ob.data.materials.pop()


ALONE = {"camisa": (1.2, 1.0), "hombreras": (1.38, 0.7), "coderas": (1.12, 0.7), "brazales": (1.05, 0.7)}    # pivot z, ortho


def piece_sheet(body, peto, rig, objs, piece, path, tiles, worn):
    """Row 1: the piece alone (arms down); row 2: worn with the breastplate and the other pieces."""
    os.makedirs(tiles, exist_ok=True)
    ob = objs[piece]
    mods = outlines([body, peto] + list(objs.values()))
    others = [o for o in [body, peto] + list(objs.values()) if o is not ob]
    for o in others:
        o.hide_render = True
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    rows = [[ap.tile(rig, rz, "%s %s" % (piece, lab), os.path.join(tiles, "s%d.png" % i), *ALONE[piece])
             for i, (lab, rz) in enumerate(views)]]
    if len(worn) > len(views):          # the extra column shows the bind pose the game skins from
        pg.reset_pose(rig)
        rows[0].append(ap.tile(rig, -30, "%s pose T" % piece, os.path.join(tiles, "s9.png"), ALONE[piece][0], 1.4))
        pg.pose_arms_down(rig, 1.0)
    for o in others:
        o.hide_render = False
    line = []
    for i, (lab, fn, rz) in enumerate(worn):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        for o in objs.values():
            print("poke %-12s %-20s verts inside body %d, inside peto %d (of %d)" % (
                o.name, lab, poke(body, o)[0], *poke(peto, o)))
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d.png" % i), 1.22, 1.0))
    rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    drop_outlines(mods)


def variants_sheet(body, peto, rig, mats, base, path, tiles, seeds=(1, 2, 3, 4)):
    """Random arm kits over the same shirt; the base kit is hidden meanwhile."""
    os.makedirs(tiles, exist_ok=True)
    hidden = [o for k, o in base.items() if k != "camisa"]
    for o in hidden:
        o.hide_render = True
    rows = [[], []]
    for sd in seeds:
        objs = build(body, peto, rig, mats, variant(sd), "_v%d" % sd, keys=False)
        mods = outlines([body, peto, base["camisa"]] + list(objs.values()))
        pg.pose_arms_down(rig, 1.0)
        rows[0].append(ap.tile(rig, -35, "variante %d" % sd, os.path.join(tiles, "a%d.png" % sd), 1.22, 1.0))
        pg.reset_pose(rig)
        pose_bent(rig, 1.0)
        rows[1].append(ap.tile(rig, -100, "variante %d codo" % sd, os.path.join(tiles, "b%d.png" % sd), 1.22, 1.0))
        pg.reset_pose(rig)
        drop_outlines(mods)
        for o in objs.values():
            bpy.data.objects.remove(o)
    for o in hidden:
        o.hide_render = False
    pg.stitch(rows, path)


def open_scene():
    bpy.ops.wm.open_mainfile(filepath=PETO_BLEND)
    body, rig, peto = bpy.data.objects["humano_m"], bpy.data.objects["humano_m_rig"], bpy.data.objects[pp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    return body, rig, peto, list(peto.data.materials[:3])


WORN = {
    "camisa": [("puesto frente", pg.pose_arms_down, 0), ("puesto tres cuartos", pg.pose_arms_down, -35),
               ("puesto espalda", pg.pose_arms_down, 180), ("brazos arriba", pg.pose_overhead, -35)],
    "hombreras": [("puesto frente", pg.pose_arms_down, 0), ("puesto tres cuartos", pg.pose_arms_down, -35),
                  ("puesto espalda", pg.pose_arms_down, 180), ("brazos adelante", pose_forward, -60),
                  ("brazos arriba", pg.pose_overhead, -35)],
    "coderas": [("puesto tres cuartos", pg.pose_arms_down, -35), ("puesto perfil", pg.pose_arms_down, -90),
                ("codo doblado", pose_bent, -100), ("brazos adelante", pose_forward, -60)],
    "brazales": [("puesto frente", pg.pose_arms_down, 0), ("puesto tres cuartos", pg.pose_arms_down, -35),
                 ("puesto espalda", pg.pose_arms_down, 180), ("brazos adelante", pose_forward, -60)],
}


def main(args):
    only = [a for a in args if a in PIECES] or list(PIECES)
    os.makedirs(ap.OUT, exist_ok=True)
    body, rig, peto, mats = open_scene()
    objs = build(body, peto, rig, mats, dict(camisa=CAMISA, hombreras=HOMBRERA, coderas=CODERA, brazales=BRAZAL),
                 keys="nokeys" not in args)
    allp = os.path.join(ap.OUT, "brazos_m.blend")
    bpy.ops.wm.save_as_mainfile(filepath=allp)
    if "nosheet" not in args:
        for p in only:
            piece_sheet(body, peto, rig, objs, p, os.path.join(pg.GAL, "%s.png" % p),
                        os.path.join(ap.OUT, "_tiles_" + p), WORN[p])
    if "var" in args:
        variants_sheet(body, peto, rig, mats, objs, os.path.join(pg.GAL, "brazos_variantes.png"),
                       os.path.join(ap.OUT, "_tiles_brazos_var"))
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
