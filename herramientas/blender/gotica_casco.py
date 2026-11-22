"""Gothic-school heavy armour, helmet (Comun: plain steel): a gothic sallet (celada) with an optional
visor and bevor (babera), procedural, worn over the whole gothic set.

    blender --background --factory-startup --python gotica_casco.py [-- nosheet novar noset noexport]

Built on armadura_casco (head frame HEAD_C, skin cover, knots, hair squash and loading), armadura_brazos
(grids, rims, rivets, harden, join, poke, outlines) and gotica_brazos (exact columns), without editing them.
Needs salida/Armaduras/gotica_piernas_m.blend (gotica_piernas.py: the whole gothic set).
- Skull (cuenco): one plate from the brow over the crown to a long tail swept out over the nape. Its grid
  is polar around an apex at the back of the crown, so the low ridge (both meridians) and the fan of
  flutes (radiating forward over the crown) lie on exact columns and stay crisp. Rolled rim all round.
- Tail lames (0-2) continue the tail's flare line under the skull, each tucked under the one above.
- Visor (none / raised / down): pivots on the axis through HEAD_C (pivot bosses at the temples); a keeled
  "sparrow beak" in plan, an eye slit at eye level; raised = turned up over the brow, cleared of the skull.
- Bevor (none / low = chin / high = under the nose): rises from over the gorget, tapering in toward the neck,
  keel down the middle; top edge rises at the sides to just under the skull rim.
- Visor down + high bevor hides the face: the object gets the custom property cerrado = True (kept in the
  FBX as a user property); every helmet carries cerrado (False when the face shows).
Gothic cues in 2-3 places: skull flutes and ridge, visor/bevor keels. Rigid on Head (bevor: BEVOR_BONE).
Out: salida/Armaduras/gotica_casco_m.blend/.fbx (default, open), gotica_casco_cerrado_m.blend/.fbx (closed
variant), gotica_conjunto_m.blend (whole gothic set with helmet), docs/galeria/personajes/gotica_casco.png,
gotica_casco_variantes.png and gotica_conjunto.png.
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, tree, grid, rim, obj, harden, rivet, join, poke, outlines)
import armadura_casco as ac  # noqa: E402  (HEAD_C, direction, measure, knots, squash_hair, load_hair)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, verify)
import armadura_peto_mcp as pm  # noqa: E402  (sharpen)
import armadura_peto_placas as pp  # noqa: E402  (outward, world_uv)
import armadura_piernas as al  # noqa: E402  (pose_stand, pose_fight)
import gotica_brazos as gb  # noqa: E402  (columns, cgrid)
import personajes_galeria as pg  # noqa: E402

D2R = math.pi / 180
HEAD_C = ac.HEAD_C
SEAM = ab.SEAM
SET_BLEND = os.path.join(ap.OUT, "gotica_piernas_m.blend")
ALL_BLEND = os.path.join(ap.OUT, "gotica_conjunto_m.blend")
NAME = "gotica_casco_m"
CLOSED_NAME = "gotica_casco_cerrado_m"
SET_NAMES = ("gotica_camisa_m", "gotica_hombreras_m", "gotica_coderas_m", "gotica_brazales_m", "gotica_pantalon_m",
             "gotica_faldar_m", "gotica_rodilleras_m", "gotica_grebas_m", "gotica_peto_m")
SHEET = os.path.join(pg.GAL, "gotica_casco.png")
SHEET_VAR = os.path.join(pg.GAL, "gotica_casco_variantes.png")
SHEET_SET = os.path.join(pg.GAL, "gotica_conjunto.png")
VAR_SEEDS = (3, 12, 16, 2, 14, 24)    # every visor and bevor option; the third (16) is the closed one

# ------------------------------------------------------------------ style (every number named)
SALLET = dict(
    ease=0.016,          # shell over the skin: room for squashed hair + lining (m)
    thick=0.005,         # steel (m)
    brow_e=8,            # front edge elevation (deg): above the brows, face visible
    side_e=-14,          # edge over the ear (deg, at |t| 95)
    tail_e=-44,          # tail tip elevation at the back (deg; skull + lames); short tail about -34
    flare=0.045,         # tail sweeps out this much at 40 deg below SWEEP_E (m)
    lames=1,             # articulated tail lames (0-2)
    apex_e=38,           # flute fan apex: back of the crown (elevation at t 180, deg)
    crest=0.006,         # low ridge along the middle, front to tail (m); 0 = none
    flutes=5,            # fan flutes over the crown (3-7)
    flute_h=0.0050,      # flute height (m)
    visor="none",        # VISORS
    bevor="low",         # BEVORS
)
VISORS = ("none", "raised", "down")
BEVORS = ("none", "low", "high")
SWEEP_E = -4 * D2R           # the tail starts sweeping out below this elevation
TAIL_REF = 40 * D2R          # flare is reached this far below SWEEP_E
TAIL_EXP = 1.6               # concave sweep (grows faster toward the tip)
TAIL_T = (80, 150)           # flare fades in between these |t| (deg): none on the sides
CREST_W = 0.010              # ridge half width (m), crisp crest on an exact column
CREST_EXP = 1.3
FAN = 72                     # flutes spread over this total bearing (deg) for 7; fewer -> narrower fan
FLUTE_HW = 0.30              # flute half width, fraction of the spacing
FLUTE_EXP = 1.8
FLUTE_IN = (20, 32)          # flutes fade in between these angles from the apex (deg)
FLUTE_OUT = (0.70, 0.88)     # and out between these fractions of the way to the rim
APEX_BOSS = 0.011            # boss radius over the apex (m): covers the pole ring
POLE_R = 6 * D2R            # first ring this far from the apex (the pole fan of ~150 slivers showed a dark spot)
NG = dict(rows=48, fine=1.8, coarse=3.6, lame_t=40, lame_e=5, vis_rows=26, bev_rows=16)
LAME_H, LAME_OV = 7, 2       # tail lame height and overlap (deg)
LAME_T = 118                 # lames span |t| >= this (deg)
LAME_FL = 0.006              # each lame flares this much at its lower edge (m)
VIS_T = 90                   # visor reaches the pivot axis (deg): pivots at (+-r, HEAD_C.y, HEAD_C.z)
VIS_E = (-38, 14)            # visor lower / upper edge at the centre (deg); 2 deg rows
VIS_END = 7                  # half height at the pivot end (deg)
VIS_SLIT = (8, 10, 40)       # eye slit: rows j0..j1 (e -22..-18) for |t| < 40 deg
VIS_FACE = 0.014             # visor clearance over the face skin (m)
VIS_KEEL = (0.020, 35)       # visor keel (sparrow beak): height (m), half width (deg)
VIS_RAISE = 50               # raised visor turned up this much (deg): lower edge just over the brow
BEV_T = 100                  # bevor reaches |t| (deg)
BEV_TOP = dict(low=1.560, high=1.597)    # front top edge z: chin / under the nose
BEV_DOWN = 0.022             # bevor bottom this far below the gorget top (laps over it)
BEV_GAP = 0.006              # side top edge this far under the skull rim
BEV_EASE = 0.010
BEV_TAPER = 0.5              # below the chin the bevor may close in toward the neck at this slope (m/m)
BEV_KEEL = (0.008, 25)       # height (m), half width (deg)
BEV_FLARE = 0.008            # bottom edge flares out over the gorget (m)
BEVOR_BONE = "Head"          # measured against Neck: see main() log, "poke"
AXIS_Y = 0.03                # bevor frame: vertical axis through (0, AXIS_Y)


def smooth(u):
    u = min(1.0, max(0.0, u))
    return u * u * (3 - 2 * u)


def wrap(a):
    return math.atan2(math.sin(a), math.cos(a))


def te(d):
    return math.atan2(d.x, -d.y), math.asin(max(-1.0, min(1.0, d.z)))


# ------------------------------------------------------------------ skull shape

def edge_fn(st):
    """Skull lower edge, elevation (deg) by azimuth; the lames carry the tail on below it."""
    s = st["side_e"]
    tail = st["tail_e"] + st["lames"] * (LAME_H - LAME_OV)
    return ac.knots(((0, st["brow_e"]), (40, st["brow_e"] - 2), (70, -3), (95, s), (125, s + (tail - s) * 0.45),
                     (155, s + (tail - s) * 0.85), (180, tail)))


def radius_fn(C, st):
    """Skull radius from HEAD_C: skin + ease, never following the neck in, tail swept out at the back."""
    def R(t, e):
        base = max(C.r(t, e), C.r(t, max(e, SWEEP_E))) + st["ease"]
        w = smooth((abs(math.degrees(wrap(t))) - TAIL_T[0]) / (TAIL_T[1] - TAIL_T[0]))
        return base + w * st["flare"] * (max(0.0, SWEEP_E - e) / TAIL_REF) ** TAIL_EXP
    return R


def apex_frame(st):
    A = ac.direction(math.pi, st["apex_e"] * D2R)
    F = (ac.direction(math.pi, st["apex_e"] * D2R + 1e-3) - A).normalized()    # toward the crown and the front
    S = A.cross(F).normalized()
    return lambda phi, rho: (A * math.cos(rho) + (F * math.cos(phi) + S * math.sin(phi)) * math.sin(rho)).normalized()


def flute_bearings(st):
    n = st["flutes"]
    sp = FAN * D2R / 6 * (6 / max(1, n - 1)) ** 0.35 if n > 1 else 0.0
    return [(i - (n - 1) / 2) * sp for i in range(n)], sp


def skull(C, st, mats, R, edge):
    dfun = apex_frame(st)
    lo = lambda t: edge(t) * D2R  # noqa: E731

    def rho_max(phi):
        step, rho = 1 * D2R, 1 * D2R
        while rho < math.pi:
            t, e = te(dfun(phi, rho))
            if e < lo(t):
                break
            rho += step
        a, b = rho - step, rho
        for _ in range(20):
            m = (a + b) / 2
            t, e = te(dfun(phi, m))
            a, b = (m, b) if e >= lo(t) else (a, m)
        return a

    bear, sp = flute_bearings(st)
    hw = FLUTE_HW * sp
    fan_end = (max(abs(b) for b in bear) + hw if bear else 0) + 6 * D2R
    special = [0.0, math.pi] + [b for b in bear] + [b + s * hw for b in bear for s in (1, -1)]
    cols, phi = [], -math.pi
    while phi < math.pi - 1e-6:                 # finer where the flutes and the ridge are
        cols.append(phi)
        fine = abs(phi) < fan_end or abs(wrap(phi - math.pi)) < 8 * D2R
        phi += (NG["fine"] if fine else NG["coarse"]) * D2R
    for s in special:
        s = wrap(s)
        cols = [c for c in cols if abs(wrap(c - s)) > 0.4 * NG["fine"] * D2R] + [s]
    cols = sorted(set(round(wrap(c), 9) for c in cols))

    def relief(phi, rho, rmax):
        h = 0.0
        if st["crest"] and rho > 10 * D2R:
            fade = smooth((rho - 10 * D2R) / (12 * D2R))
            for c in (0.0, math.pi):
                lat = abs(wrap(phi - c)) * math.sin(rho) * 0.125
                if lat < CREST_W:
                    h = max(h, st["crest"] * fade * (1 - lat / CREST_W) ** CREST_EXP)
        if abs(phi) < fan_end:
            ramp = smooth((rho - FLUTE_IN[0] * D2R) / ((FLUTE_IN[1] - FLUTE_IN[0]) * D2R)) * \
                (1 - smooth((rho / rmax - FLUTE_OUT[0]) / (FLUTE_OUT[1] - FLUTE_OUT[0])))
            for b in bear:
                x = abs(phi - b) / hw
                if x < 1:
                    h = max(h, st["flute_h"] * ramp * (1 - x) ** FLUTE_EXP)
        return h

    bm = bmesh.new()
    ring = []
    n = NG["rows"]
    for phi in cols:
        rmax = rho_max(phi)
        col = []
        for j in range(1, n + 1):
            rho = POLE_R + (rmax - POLE_R) * (j - 1) / (n - 1)    # first ring off the pole: no sliver fan
            d = dfun(phi, rho)
            t, e = te(d)
            col.append(bm.verts.new(HEAD_C + d * (R(t, e) + relief(phi, rho, rmax))))
        ring.append(col)
    d0 = dfun(0, 0)
    t0, e0 = te(d0)
    pole = bm.verts.new(HEAD_C + d0 * R(t0, e0))
    m = len(ring)
    for k in range(m):
        a, b = ring[k], ring[(k + 1) % m]
        bm.faces.new((pole, a[0], b[0]))
        for j in range(n - 1):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    apex = pole.co.copy()
    pp.outward(bm, HEAD_C)
    ab.rim(bm)
    ob = ab.obj(bm, "cuenco", mats, {"Head": 1.0})
    ab.harden(ob, st["thick"])
    rv = bmesh.new()                    # a boss where the flutes radiate from (the pole fan reads as a smudge)
    ab.rivet(rv, apex + d0 * (st["thick"] + 0.0005), d0, {"Head": 1.0}, r=APEX_BOSS)
    return [ob, ab.obj(rv, "apice", mats)]


def tail_lames(C, st, mats, R, edge):
    if not st["lames"]:
        return []
    th = st["thick"]
    ta = LAME_T * D2R
    h, ov = LAME_H * D2R, LAME_OV * D2R
    out, rv = [], bmesh.new()
    for k in range(st["lames"]):
        hi = lambda t, k=k: edge(t) * D2R + ov - k * (h - ov)  # noqa: E731
        lo = lambda t, k=k: hi(t) - h  # noqa: E731
        push = lambda t, z, v: R(t, z) - (th + SEAM) * v + LAME_FL * (1 - v) - C.r(t, z)  # noqa: E731
        bm, rows = ab.grid(C, ta, 2 * math.pi - ta, NG["lame_t"], lo, hi, NG["lame_e"], push)
        pp.outward(bm, HEAD_C)
        ab.rim(bm, rows["hi"])
        out.append(ab.obj(bm, "cola%d" % k, mats, {"Head": 1.0}))
        for s in (1, -1):                   # one rivet at each end, where the lame hangs
            t = s * (LAME_T + 3) * D2R
            z = (hi(t) + lo(t)) / 2 + 0.25 * h
            ab.rivet(rv, C.point(t, z, push(t, z, 0.75) + th), C.direction(t, z), {"Head": 1.0})
    for ob in out:
        ab.harden(ob, th)
    return out + [ab.obj(rv, "cola_remaches", mats)]


# ------------------------------------------------------------------ visor

def outer_fn(objs):
    """Distance from HEAD_C to the outermost surface of objs along d (ray from outside in)."""
    trees = [ab.tree(o) for o in objs]

    def outer(d):
        best = 0.0
        for bvh in trees:
            hit = bvh.ray_cast(HEAD_C + d * 0.5, -d, 0.5)
            if hit[0] is not None:
                best = max(best, 0.5 - hit[3])
        return best
    return outer


def visor(C, st, mats, under, skull_ob):
    if st["visor"] == "none":
        return []
    th = st["thick"]
    T = VIS_T * D2R
    j0, j1, ts = VIS_SLIT
    kh, kw = VIS_KEEL[0], VIS_KEEL[1] * D2R
    tcols = gb.columns(-T, T, 2.5 * D2R, special=[0.0, ts * D2R, -ts * D2R, kw, -kw])

    def rows(t):
        w = smooth((abs(t) / T - 0.5) / 0.5)
        lo = VIS_E[0] + (-VIS_END - VIS_E[0]) * w
        hi = VIS_E[1] + (VIS_END - VIS_E[1]) * w
        return [(lo + (hi - lo) * j / NG["vis_rows"]) * D2R for j in range(NG["vis_rows"] + 1)]

    outer = outer_fn(under)
    raw = []
    for t in tcols:
        raw.append(max(max(outer(ac.direction(t, e)) + SEAM, C.r(t, e) + VIS_FACE) for e in rows(t)))
    Rv = [max(raw[i], sum(raw[max(0, i - 2):i + 3]) / len(raw[max(0, i - 2):i + 3])) for i in range(len(raw))]
    Rv = [r + kh * max(0.0, 1 - abs(t) / kw) ** 1.3 for r, t in zip(Rv, tcols)]
    bm = bmesh.new()
    cols = [[bm.verts.new(HEAD_C + ac.direction(t, e) * r) for e in rows(t)] for t, r in zip(tcols, Rv)]
    for i in range(len(cols) - 1):
        slit = max(abs(tcols[i]), abs(tcols[i + 1])) <= ts * D2R + 1e-6
        for j in range(NG["vis_rows"]):
            if slit and j0 <= j < j1:
                continue
            bm.faces.new((cols[i][j], cols[i + 1][j], cols[i + 1][j + 1], cols[i][j + 1]))
    if st["visor"] == "raised":
        rot = Matrix.Translation(HEAD_C) @ Matrix.Rotation(-VIS_RAISE * D2R, 4, "X") @ Matrix.Translation(-HEAD_C)
        for v in bm.verts:
            v.co = rot @ v.co
        sk = outer_fn([skull_ob])
        need = []
        for col in cols:
            need.append(max(max(0.0, sk((v.co - HEAD_C).normalized()) + SEAM - (v.co - HEAD_C).length) for v in col))
        need = [max(need[max(0, i - 3):i + 4]) for i in range(len(need))]
        for col, dn in zip(cols, need):
            for v in col:
                v.co += (v.co - HEAD_C).normalized() * dn
        print("visor raised: lifted up to %.4f m off the skull" % max(need))
    piv = [cols[min(range(len(tcols)), key=lambda i: abs(tcols[i] - s * (VIS_T - 3.5) * D2R))][NG["vis_rows"] // 2].co.copy()
           for s in (1, -1)]
    pp.outward(bm, HEAD_C)
    ab.rim(bm)
    ob = ab.obj(bm, "visera", mats, {"Head": 1.0})
    ab.harden(ob, th)
    rv = bmesh.new()
    for p in piv:                       # pivot bosses at the ends
        n = (p - HEAD_C).normalized()
        ab.rivet(rv, p + n * (th + 0.0005), n, {"Head": 1.0}, r=ab.RIVET_R * 1.6)
    return [ob, ab.obj(rv, "pivotes", mats)]


# ------------------------------------------------------------------ bevor

def gorget_top(peto):
    ev = peto.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    P = [peto.matrix_world @ v.co for v in me.vertices]
    ev.to_mesh_clear()
    knots = []
    for a in range(0, 181, 10):
        sel = [p.z for p in P if p.z > 1.44 and abs(abs(math.degrees(math.atan2(p.x, -(p.y - AXIS_Y)))) - a) < 5]
        knots.append((a, max(sel)))
    return ac.knots(knots)


def bevor(body, peto, st, mats, R, edge):
    if st["bevor"] == "none":
        return []
    th = st["thick"]
    T = BEV_T * D2R
    ts = [x * D2R for x in range(-130, 131, 4)]
    zs = [1.44 + 0.006 * i for i in range(40)]
    C2 = ab.Cover(lambda t, z: Vector((0, AXIS_Y, z)), lambda t, z: Vector((math.sin(t), -math.cos(t), 0)),
                  ts, zs, [(ab.tree(body, ac.head_faces(body)), 0.17), (ab.tree(peto), 0.17)], n=(2, 1))
    gt = gorget_top(peto)
    zf = BEV_TOP[st["bevor"]]

    def zside(t):
        e = edge(t) * D2R
        return HEAD_C.z + R(t, e) * math.sin(e) - BEV_GAP

    hi = lambda t: zf + (zside(t) - zf) * smooth((abs(t) / T - 0.25) / 0.75)  # noqa: E731
    lo = lambda t: gt(t) - BEV_DOWN  # noqa: E731
    kh, kw = BEV_KEEL[0], BEV_KEEL[1] * D2R

    def push(t, z, v):
        top = hi(t)
        h = max(C2.r(t, z + (top - z) * k / 10) - BEV_TAPER * (top - z) * k / 10 for k in range(11)) + BEV_EASE
        return h + kh * max(0.0, 1 - abs(t) / kw) ** 1.3 + BEV_FLARE * (1 - v) ** 2 - C2.r(t, z)

    tcols = gb.columns(-T, T, 3 * D2R, special=[0.0, kw, -kw])
    bm, rows = gb.cgrid(C2, tcols, lo, hi, NG["bev_rows"], push)
    pp.outward(bm, Vector((0, AXIS_Y, 1.56)))
    ab.rim(bm)
    ob = ab.obj(bm, "babera", mats, {st.get("bevor_bone", BEVOR_BONE): 1.0})
    ab.harden(ob, th)
    return [ob]


# ------------------------------------------------------------------ assembly

def closed(st):
    return st["visor"] == "down" and st["bevor"] == "high"


def build(body, peto, rig, mats, st, name=NAME, C=None):
    pg.reset_pose(rig)
    C = C or ac.measure(body)
    ab.GROUPS = ("Head", "Neck")
    edge = edge_fn(st)
    R = radius_fn(C, st)
    sk = skull(C, st, mats, R, edge)
    bv = bevor(body, peto, st, mats, R, edge)
    parts = sk + tail_lames(C, st, mats, R, edge) + bv
    parts += visor(C, st, mats, sk + bv, sk[0])
    ob = ab.join(parts, name)
    for g in list(ob.vertex_groups):
        if not any(g.index in [x.group for x in v.groups] for v in ob.data.vertices):
            ob.vertex_groups.remove(g)
    pm.sharpen(ob)
    pp.world_uv(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    ob["cerrado"] = closed(st)
    me = ob.data
    gb.weighted(ob)
    print("%s: %d verts, %d tris, visor %s, bevor %s, cerrado %s" % (
        name, len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons), st["visor"], st["bevor"], ob["cerrado"]))
    return ob


def variant(seed):
    r = random.Random(seed)
    s = dict(SALLET)
    s["tail_e"] = r.choice((-34, -44)) + r.uniform(-3, 3)
    s["flare"] = r.uniform(0.030, 0.055) * (1.0 if s["tail_e"] < -39 else 0.7)
    s["lames"] = r.choice((0, 1, 2))
    s["crest"] = r.choice((0.0, 0.006))
    s["flutes"] = r.choice((3, 4, 5, 6, 7))
    s["apex_e"] = r.uniform(32, 44)
    s["visor"] = r.choice(VISORS)
    s["bevor"] = r.choice(BEVORS)
    return s


# ------------------------------------------------------------------ export (ap.export keeping custom props)

def export(rig, objs, path):
    """ap.export with use_custom_props=True: 'cerrado' reaches Unity as an FBX user property."""
    Rz = Matrix.Rotation(math.pi, 4, "Z")
    for ob in objs:
        ob.data.transform(Rz, shape_keys=True)
    rig.data.transform(Rz)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    pg.reset_pose(rig)
    for o in bpy.context.scene.objects:
        o.select_set(o in objs or o == rig)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=False,
        add_leaf_bones=False, use_armature_deform_only=True,
        armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=False, use_custom_props=True, use_metadata=False)


def export_one(name):
    bpy.ops.wm.open_mainfile(filepath=ALL_BLEND)
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o.name != name:
            bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
    fbx = os.path.join(ap.OUT, name + ".fbx")
    export(bpy.data.objects["humano_m_rig"], [bpy.data.objects[name]], fbx)
    ap.verify(fbx, [name])
    print("verify cerrado %s: %s" % (name, bpy.data.objects[name].get("cerrado")))


# ------------------------------------------------------------------ checks

def head_poses(rig):
    return [("reposo", lambda: None), ("giro 45", lambda: pg.rotw(rig, "Head", (0, 0, 1), 45)),
            ("juego 14/10", lambda: (pg.rotw(rig, "Head", (0, 0, 1), 14), pg.rotw(rig, "Head", (1, 0, 0), -10))),
            ("baja 15", lambda: pg.rotw(rig, "Head", (1, 0, 0), 15)),
            ("atras 20", lambda: pg.rotw(rig, "Head", (1, 0, 0), -20))]


def skin_poke(body, ob):
    """ab.poke against the skin materials only: the eyelash and eyeline cards stand off the face with
    inward normals and counted visor vertices in front of the eyes as 'inside' (hundreds, all false)."""
    me = body.data
    skin = {i for p in me.polygons if me.materials[p.material_index].name.endswith("_SKIN") for i in p.vertices}
    bvh, nrms = ab.tree(body, lambda vs: all(i in skin for i in vs), normals=True)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m = ev.to_mesh()
    bad = []
    for v in m.vertices:
        p = ob.matrix_world @ v.co
        loc, _, i, _ = bvh.find_nearest(p, 0.05)
        if loc is not None and (p - loc).dot(nrms[i]) < -0.002:
            bad.append(p.copy())
    ev.to_mesh_clear()
    return bad


def report(body, peto, rig, ob, label):
    for lab, fn in head_poses(rig):
        pg.reset_pose(rig)
        fn()
        bad = skin_poke(body, ob)
        where = (" z %.3f..%.3f y %.3f..%.3f" % (min(p.z for p in bad), max(p.z for p in bad), min(p.y for p in bad),
                                                 max(p.y for p in bad))) if bad else ""
        print("poke %-14s %-12s inside skin %d%s, inside peto %d (of %d)" % (
            label, lab, len(bad), where, ab.poke(peto, ob)[0], len(ob.data.vertices)))
    pg.reset_pose(rig)


def rigid_hair(style, rig):
    """ac.load_hair, then 100 % Head: the stock hair's own spring-bone groups are not in the kit rig, so in a
    bent pose (guardia) those vertices stayed behind and poked out of the helmet. Sheet only; Unity keeps
    the real hair bones."""
    hair = ac.load_hair(style, rig)
    hair.vertex_groups.clear()
    hair.vertex_groups.new(name="Head").add(range(len(hair.data.vertices)), 1.0, "REPLACE")
    return hair


TUCK_MARGIN = 0.004     # squashed hair stays this far inside the shell (m), as ac.squash_hair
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


def tuck_hair(hair, helmet, rig):
    """Hair under a helmet, as a real one presses it (same rule as HeavyArmour.TuckHair in Unity):
    1) below the rim's height (from TUCK_BAND above it), hair may not spread wider (around the neck axis) than the rim's inner side
       plus TUCK_SLOPE per metre it hangs below it: what hung out in a bulge under the tail now falls from
       inside it and spreads back to its own shape further down (soft clamp: no crease);
    2) then every vertex whose ray from the skull centre crosses the helmet is pulled inside it (ac.squash_hair).
    Rest pose; mesh = world space; the neck axis is Neck -> Head, as in Unity."""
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
                cap = rr - TUCK_MARGIN + TUCK_SLOPE * max(0.0, drop)
                x = rho - (cap - TUCK_SOFT)
                if x > 0:
                    p = c + up * h + hv * ((cap - TUCK_SOFT * math.exp(-x / TUCK_SOFT)) / rho)
        d = p - c
        L = d.length
        if L > 1e-6:
            hit = bvh.ray_cast(c, d / L, L)
            if hit[0] is not None:
                p = c + d / L * max(0.0, hit[3] - TUCK_MARGIN)
        v.co = mi @ p


def squash_report(hair, helmet, rig):
    before = [v.co.copy() for v in hair.data.vertices]
    tuck_hair(hair, helmet, rig)
    moved = sum(1 for v, b in zip(hair.data.vertices, before) if (v.co - b).length > 1e-6)
    print("hair %s: %d of %d verts squashed inside" % (hair.name, moved, len(before)))
    before = [v.co.copy() for v in hair.data.vertices]
    drape_hair(hair, bpy.data.objects[PETO], rig)
    moved = [(v.co - b).length for v, b in zip(hair.data.vertices, before) if (v.co - b).length > 1e-6]
    print("hair %s: %d verts draped over the peto (up to %.3f m)" % (hair.name, len(moved), max(moved, default=0)))


PETO = "gotica_peto_m"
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


# ------------------------------------------------------------------ sheets

HEAD_VIEW = (1.63, 0.58)    # pivot z, ortho of the head close-ups
HAIRS = (("despeinado", "frente", 0), ("melena", "tres cuartos", -35), ("coletas", "perfil", -90),
         ("melena_larga", "espalda", 180))


def sheet(body, rig, scene, helmet, path, tiles):
    os.makedirs(tiles, exist_ok=True)
    pg.reset_pose(rig)
    for o in scene:
        o.hide_render = True
    mods = ab.outlines([helmet])
    row1 = [ap.tile(rig, rz, "celada %s" % lab, os.path.join(tiles, "a%d.png" % i), *HEAD_VIEW)
            for i, (lab, rz) in enumerate((("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)))]
    ab.drop_outlines(mods)
    for o in scene:
        o.hide_render = False
    row2 = []
    for i, (style, lab, rz) in enumerate(HAIRS):
        hair = rigid_hair(style, rig)
        squash_report(hair, helmet, rig)
        mods = ab.outlines([body, helmet, hair] + scene[1:])
        row2.append(ap.tile(rig, rz, "%s, pelo %s" % (lab, style), os.path.join(tiles, "b%d.png" % i), *HEAD_VIEW))
        ab.drop_outlines(mods)
        bpy.data.objects.remove(hair)
    pg.stitch([row1, row2], path)


def label(sd, st):
    vis = dict(none="sin visera", raised="visera alzada", down="visera baja")[st["visor"]]
    bev = dict(none="sin babera", low="babera baja", high="babera alta")[st["bevor"]]
    s = "%d: %s, %s, %d estrias" % (sd, vis, bev, st["flutes"])
    return s + (", CERRADO" if closed(st) else "")


def variants_sheet(body, peto, rig, mats, scene, base, C, path, tiles):
    os.makedirs(tiles, exist_ok=True)
    base.hide_render = True
    rows = [[], []]
    for i, sd in enumerate(VAR_SEEDS):
        st = variant(sd)
        ob = build(body, peto, rig, mats, st, "%s_v%d" % (NAME, sd), C)
        report(body, peto, rig, ob, "var%d" % sd)
        mods = ab.outlines([body, ob, peto])
        rows[i // 3].append(ap.tile(rig, -30, label(sd, st), os.path.join(tiles, "v%d.png" % sd), 1.62, 0.62))
        ab.drop_outlines(mods)
        bpy.data.objects.remove(ob)
    base.hide_render = False
    pg.stitch(rows, path)


def set_sheet(body, rig, scene, helmet, path, tiles):
    os.makedirs(tiles, exist_ok=True)
    hair = rigid_hair("melena", rig)
    squash_report(hair, helmet, rig)
    mods = ab.outlines(scene + [helmet, hair])
    row = []
    for i, (lab, fn, rz) in enumerate((("frente", al.pose_stand, 0), ("tres cuartos", al.pose_stand, -35),
                                       ("perfil", al.pose_stand, -90), ("espalda", al.pose_stand, 180),
                                       ("guardia", al.pose_fight, -40))):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        row.append(ap.tile(rig, rz, lab, os.path.join(tiles, "s%d.png" % i), 0.94, 2.0))
    pg.reset_pose(rig)
    ab.drop_outlines(mods)
    bpy.data.objects.remove(hair)
    pg.stitch([row], path)


# ------------------------------------------------------------------ main

def open_scene():
    bpy.ops.wm.open_mainfile(filepath=SET_BLEND)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_m"], ob["humano_m_rig"], ob["gotica_peto_m"]
    assert rig.matrix_world == Matrix.Identity(4)
    body.hide_render = False
    scene = [body] + [ob[n] for n in SET_NAMES]
    return body, rig, peto, list(peto.data.materials[:3]), scene


def main(args):
    body, rig, peto, mats, scene = open_scene()
    C = ac.measure(body)
    helmet = build(body, peto, rig, mats, SALLET, NAME, C)
    report(body, peto, rig, helmet, "base")
    for bone in ("Head", "Neck"):           # bevor rigid on Head or on Neck: measured with head turns
        st = dict(SALLET, bevor="high", visor="down", bevor_bone=bone)
        ob = build(body, peto, rig, mats, st, "prueba_%s" % bone, C)
        report(body, peto, rig, ob, "babera %s" % bone)
        bpy.data.objects.remove(ob)
    shut = build(body, peto, rig, mats, variant(VAR_SEEDS[2]), CLOSED_NAME, C)
    assert shut["cerrado"], "VAR_SEEDS[2] must be the closed variant"
    shut.hide_render = True
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    if "nosheet" not in args:
        sheet(body, rig, scene, helmet, SHEET, os.path.join(ap.OUT, "_tiles_gotica_casco"))
    if "noset" not in args:
        set_sheet(body, rig, scene, helmet, SHEET_SET, os.path.join(ap.OUT, "_tiles_gotica_conjunto"))
    if "novar" not in args:
        variants_sheet(body, peto, rig, mats, scene, helmet, C, SHEET_VAR, os.path.join(ap.OUT, "_tiles_gotica_casco_var"))
    if "noexport" not in args:
        export_one(NAME)
        export_one(CLOSED_NAME)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
