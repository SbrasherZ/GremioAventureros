"""Muscular male body keys (humano_m), built the way the 3D anatomy tutorials block a torso: volumes first.

    blender --background --factory-startup --python masculino_musculo.py -- [build] [sheet] [ext]

The tutorials (ZBrush/Blender anatomy courses, Scott Eaton's torso article) all work in 3D from big masses to small
ones: rib cage and pelvis first, then the pectoralis, serratus, abs, trapezius, deltoids as volumes laid ON the body,
refined at low subdivision before any detail. Surface formulas could not give that (a pec shelf over the abs, abs that
stand out as blocks, one even plane from chest to belt). So here the muscles are explicit 3D solids (signed distance
fields: ellipsoids and rounded boxes, smooth-unioned where muscles merge, hard-unioned where a groove must stay) and the
body surface is inflated along its normals until it reaches the solid. Same mesh, same skeleton, same UV.

Keys on top of salida/madura/humano_m_controles.blend (run femenina_controles.py -- m build first):
  Torso_V        wider upper torso and back, narrower waist (sideways only: its depth part hollowed the belly)
  Pec_Ref        the pec mound with its lower fold, taken from the 3D reference (masculino_relieve.py)
  Torso_Muscle   the solids: (pec plate only if no reference map), 8 abdominal blocks, serratus, lats, trapezius, deltoid caps
  Neck_Thick     thick neck and trapezius slope          Arms_Muscle  biceps / triceps / forearm
  Legs_Muscle    quads and calves
The front of the torso is cut finer (SUBDIV) so the blocks and grooves read.
Out: salida/madura/humano_m_musculo.blend/.fbx, docs/galeria/personajes/musculoso_m.png and musculoso_extremidades_m.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import femenina_controles as fc  # noqa: E402
import femenina_madura as fm  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

fc.configure("m")
SRC = os.path.join(fm.OUT, "humano_m_controles.blend")
BLEND = os.path.join(fm.OUT, "humano_m_musculo.blend")
FBX = os.path.join(fm.OUT, "humano_m_musculo.fbx")
smooth, gauss = fm.smooth, fm.gauss

# ------------------------------------------------------------------ numbers (m, 1.80 m body, y < 0 is the front)
V = dict(chest_x=0.18, sigma=0.12, waist=-0.10, blur=8)   # the lats solids give the width now; at 0.46 the arm-weight mask tore flaps at the armpits              # V taper: share of x at the chest line; waist share
NECK = dict(r=0.85, trap=0.045, trap_x=(0.03, 0.17), trap_sigma=0.04)
ARM = dict(biceps=1.00, forearm=0.65, front=1.3, side=0.85, peak=0.45, forearm_peak=0.25)
LEG = dict(thigh=0.45, calf=0.50, thigh_peak=0.38, calf_peak=0.30, front=1.25)
SUBDIV = dict(cuts=3, z_lo=0.17, z_hi=0.24, half_w=0.21)

YF = -0.075              # measured front plane of the torso between the pecs and the belt
SOLIDS = dict(
    pec=dict(c=(0.070, YF + 0.012, 1.318), half=(0.078, 0.024, 0.050), rnd=0.014),   # a flat plate with a lower shelf (z 1.268), no nipple lump
    upper=dict(c=(0.060, YF + 0.012, 1.370), r=(0.085, 0.020, 0.032)),              # the upper chest up to the clavicle
    ab_x=0.0340, ab_z=(1.205, 1.159, 1.113, 1.067), ab_half=(0.0295, 0.0165, 0.0195), ab_round=0.008, ab_y=YF + 0.003,
    serratus=[((0.118, 0.010, 1.235), (0.016, 0.020, 0.011)), ((0.120, 0.010, 1.200), (0.016, 0.020, 0.011)),
              ((0.121, 0.010, 1.165), (0.016, 0.020, 0.011))],
    # the big masses the author drew around the model (2026-11-24): traps rising from the neck to the shoulder, wide
    # deltoids, lats from the armpit down to the waist, a thick upper back (his back reference photo)
    lat=dict(c=(0.128, 0.060, 1.300), r=(0.070, 0.075, 0.210)),   # long, so its lower end melts into the waist (a shorter one left a ledge)
    trap=dict(c=(0.085, 0.070, 1.470), r=(0.085, 0.055, 0.055)),
    delt=dict(c=(0.172, 0.045, 1.430), r=(0.060, 0.062, 0.060)),   # a little smaller: the arm below it looked thin
    back=dict(c=(0.070, 0.115, 1.360), r=(0.090, 0.045, 0.110)),
    blend=0.020,          # smooth-union radius among the big muscles
)
SERRATUS_ON = 0          # the rib bumps read as spots on the flanks: off until they are shaped as long teeth
PEC_MAP = os.path.join(fm.OUT, "pec_map.npz")     # made by masculino_relieve.py from the 3D reference (Human Base Meshes)
PEC_GAIN, PEC_KX = 1.5, 1.05                       # amplitude and the x squeeze (our torso is narrower than the reference's)
MARCH = dict(step=0.0005, reach=0.100, smooth_rounds=2, big_rounds=6)    # the surface is inflated along its normal up to this far


def sdf_ellipsoid(p, c, r):
    q = (p - np.array(c)) / np.array(r)
    return (np.linalg.norm(q, axis=-1) - 1.0) * min(r)


def sdf_box(p, c, half, rnd):
    q = np.abs(p - np.array(c)) - (np.array(half) - rnd)
    return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(axis=-1), 0) - rnd


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k / 4


def solids_sdf(p, group="all"):
    """Signed distance of the muscle solids (negative inside). group: "big" (masses that melt into the body: traps,
    delts, lats, back, upper chest), "small" (abs blocks: hard edges, the grooves must stay) or "all"."""
    S, k = SOLIDS, SOLIDS["blend"]
    d = np.full(p.shape[:-1], 1e3)
    for s in (1, -1):
        def m(c):
            return (s * c[0], c[1], c[2])                       # mirror a centre
        if group in ("big", "all"):
            big = sdf_ellipsoid(p, m(S["upper"]["c"]), S["upper"]["r"])
            if not os.path.exists(PEC_MAP):                      # no reference map: the formula pec plate
                big = smin(big, sdf_box(p, m(S["pec"]["c"]), S["pec"]["half"], S["pec"]["rnd"]), k)
            for key in ("lat", "trap", "back"):
                big = smin(big, sdf_ellipsoid(p, m(S[key]["c"]), S[key]["r"]), k)
            d = np.minimum(d, big)
        if group in ("delt", "all"):
            d = np.minimum(d, sdf_ellipsoid(p, m(S["delt"]["c"]), S["delt"]["r"]))
        if group in ("small", "all"):
            for z in S["ab_z"]:                                 # abs: hard union, the grooves stay between the blocks
                d = np.minimum(d, sdf_box(p, (s * S["ab_x"], S["ab_y"], z), S["ab_half"], S["ab_round"]))
            for c, r in S["serratus"][: SERRATUS_ON]:
                d = np.minimum(d, sdf_ellipsoid(p, m(c), r))
    return d


FILLET = dict(big=0.035, delt=0.035, small=0.003)   # m: smooth-union radius between the body and each group (no ledge where a mass ends)


def inflate(P, N, region, groups=None):
    """Each vertex of `region` moves along its normal to the smooth union of the body and the solids: near the body
    the body counts as the distance t walked out of it, so smin(t, solid(p + tN), k) = 0 gives a rounded fillet of
    radius k where a muscle meets the skin instead of a cliff. Both groups are solved and the larger move is kept."""
    D = np.zeros_like(P)
    idx = np.flatnonzero(region)
    best = np.zeros(len(idx))
    steps = int(MARCH["reach"] / MARCH["step"])
    for group, k in FILLET.items():
        if groups and group not in groups:
            continue
        t_found = np.zeros(len(idx))
        done = np.zeros(len(idx), bool)
        prev = smin(np.zeros(len(idx)), solids_sdf(P[idx], group), k)
        done |= prev >= 0
        for i in range(1, steps + 1):
            t = i * MARCH["step"]
            cur = smin(np.full(len(idx), t), solids_sdf(P[idx] + N[idx] * t, group), k)
            hit = (~done) & (cur >= 0)
            den = np.where(cur - prev == 0, 1.0, cur - prev)
            t_found[hit] = (t - MARCH["step"]) + np.clip(-prev / den, 0, 1)[hit] * MARCH["step"]
            done |= hit
            prev = cur
            if done.all():
                break
        t_found[~done] = 0.0
        best = np.maximum(best, t_found)
    D[idx] = N[idx] * best[:, None]
    return D


def blur_along_edges(me, D, rounds):
    """Average each displacement with its mesh neighbours: removes the step jaggies of the march, keeps the blocks."""
    n = len(me.vertices)
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    a, b = e[0::2], e[1::2]
    deg = np.bincount(a, minlength=n) + np.bincount(b, minlength=n)
    for _ in range(rounds):
        acc = np.zeros_like(D)
        np.add.at(acc, a, D[b])
        np.add.at(acc, b, D[a])
        D = 0.5 * D + 0.5 * acc / np.maximum(deg, 1)[:, None]
    return D


def pec_from_reference(P, N):
    """Displacement along the normals that gives the pec the reference's soft mound with its lower fold."""
    M = np.load(PEC_MAP)
    pec, X0, Z0, CELL = M["pec"], float(M["X0"]), float(M["Z0"]), float(M["CELL"])
    nz, nx = pec.shape
    x, y, z = P.T
    u, v = (x / PEC_KX - X0) / CELL, (z - Z0) / CELL
    ok = (u >= 0) & (u < nx - 1) & (v >= 0) & (v < nz - 1)
    u, v = np.clip(u, 0, nx - 1.001), np.clip(v, 0, nz - 1.001)
    i, j = u.astype(int), v.astype(int)
    fu, fv = u - i, v - j
    val = (pec[j, i] * (1 - fu) * (1 - fv) + pec[j, i + 1] * fu * (1 - fv)
           + pec[j + 1, i] * (1 - fu) * fv + pec[j + 1, i + 1] * fu * fv)
    front = smooth((-N[:, 1] - 0.25) / 0.5) * (y < 0.02)       # fades where the surface turns away: no tearing at the sides
    # mostly forward, a little along the normal: along the normal alone the outer pec flapped out sideways at the armpits
    d = 0.35 * N + 0.65 * np.array([0.0, -1.0, 0.0])
    d /= np.linalg.norm(d, axis=1)[:, None]
    return d * (np.where(ok, val, 0.0) * PEC_GAIN * front)[:, None]


BACK = dict(spine=0.013, spine_w=0.008, trap_edge=0.010, lat_edge=0.010, edge_w=0.008, scap=0.016)   # m: groove depths, bumps


def back_definition(P, N, z, x, chest_z, arm_w):
    """Back relief along the normal: the groove of the spine, the lower edge of the trapezius (from the spine up to the
    shoulder blade), the upper edge of the lats (from the armpit down toward the spine), and the round muscles over
    each shoulder blade (infraspinatus and teres)."""
    B = BACK
    ax = np.abs(x)
    back = smooth((N[:, 1] - 0.2) / 0.5) * (1 - smooth((arm_w - 0.3) / 0.3))
    g = B["spine"] * gauss(ax, 0.0, B["spine_w"]) * smooth((z - 1.00) / 0.05) * (1 - smooth((z - 1.47) / 0.04))
    # trapezius lower edge: a line from (0, 1.17) to (0.12, 1.40)
    t = np.clip(ax / 0.12, 0, 1)
    g += B["trap_edge"] * gauss(z, 1.17 + t * 0.23, B["edge_w"]) * (ax < 0.13)
    # lats upper edge: a line from the armpit (0.15, 1.33) down to (0.04, 1.12)
    t = np.clip((0.15 - ax) / 0.11, 0, 1)
    g += B["lat_edge"] * gauss(z, 1.33 - t * 0.21, B["edge_w"]) * (ax > 0.035) * (ax < 0.17)
    bump = B["scap"] * np.exp(-0.5 * (((ax - 0.085) / 0.035) ** 2 + ((z - 1.355) / 0.04) ** 2))
    return N * ((bump - g) * back)[:, None]


def subdivide_torso(obj, arm):
    """The man's mesh is ~1.7 cm between vertices; the blocks and grooves are 5 mm: cut the front of the torso (shape
    keys, UV and weights interpolate through bmesh)."""
    me = obj.data
    P = np.array([v.co for v in me.vertices])
    gi = {g.name: g.index for g in obj.vertex_groups}
    torso = [gi[n] for n in ("Hips", "Spine", "Chest", "UpperChest") if n in gi]
    W = np.zeros(len(P))
    for v in me.vertices:
        for g in v.groups:
            if g.group in torso:
                W[v.index] += g.weight
    hy = arm.data.bones["Hips"].head_local.y
    waist_z = fc.basis_context(obj, arm)["marks"]["waist_z"]
    ok = (W > 0.6) & (P[:, 2] > waist_z - SUBDIV["z_lo"]) & (P[:, 2] < waist_z + SUBDIV["z_hi"]) \
        & (P[:, 1] < hy + 0.005) & (np.abs(P[:, 0]) < SUBDIV["half_w"])
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    faces = [f for f in bm.faces if all(ok[v.index] for v in f.verts)]
    edges = list({e for f in faces for e in f.edges})
    bmesh.ops.subdivide_edges(bm, edges=edges, cuts=SUBDIV["cuts"], use_grid_fill=True)
    bm.to_mesh(me)
    bm.free()
    me.update()
    return len(P), len(me.vertices)


def displacements(obj, arm):
    C = fc.basis_context(obj, arm)
    P, F, w = C["P"], C["F"], C["w"]
    x, y, z = P.T
    zero = 0 * x
    bones = arm.data.bones
    N = np.array([v.normal for v in obj.data.vertices])
    # VRoid splits vertices on its UV seams (middle of the chest and the back, the arms): each copy has its own normal,
    # so a move along the normal opened a crack down the spine. Copies at one position share the mean normal.
    _, inv = np.unique(np.round(P, 5), axis=0, return_inverse=True)
    inv = inv.ravel()

    def weld(d):
        """Same move for the copies of a split vertex (the edge blur sees each side of the seam on its own)."""
        a = np.zeros((inv.max() + 1, 3))
        np.add.at(a, inv, d)
        cnt = np.bincount(inv, minlength=inv.max() + 1)[:, None]
        return (a / cnt)[inv]

    acc = np.zeros((inv.max() + 1, 3))
    np.add.at(acc, inv, N)
    N = acc[inv] / np.maximum(np.linalg.norm(acc[inv], axis=1), 1e-9)[:, None]
    chest_z = bones["UpperChest"].head_local.z
    torso = w("Hips", "Spine", "Chest", "UpperChest")
    arms = np.clip(w("LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand"), 0, 1)
    own = torso * (1 - arms)
    arm_w = w("LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand")
    D = {}
    vband = gauss(z, chest_z - 0.02, V["sigma"])
    D["Torso_V"] = blur_along_edges(obj.data, np.stack([x * V["chest_x"] * vband * own, zero, zero], 1)
                                    + V["waist"] * F["waist"] * np.array([1.0, 0.0, 0.0]), V["blur"])
    # the trunk masses only move the trunk: measured in the rest pose (arms straight out), the lats also caught the
    # underside of the upper arm, which bulged oddly once the arm hung down. The deltoid moves the shoulder and arm root.
    head_w = w("Head", "LeftEye", "RightEye")
    region = (z > 0.95) & (head_w < 0.5) & (np.abs(x) < 0.32) & (arm_w < 0.35)
    region_delt = (z > 1.30) & (head_w < 0.5) & (np.abs(x) < 0.32) \
        & (w("LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand") < 0.5)
    D["Back_Def"] = blur_along_edges(obj.data, back_definition(P, N, z, x, chest_z, arm_w), 2)
    if os.path.exists(PEC_MAP):
        D["Pec_Ref"] = blur_along_edges(obj.data, pec_from_reference(P, N), 4)   # 1 round left small flaps at the outer corners
    # the big masses get a strong blur (their surface is sampled by fanned-out normals: jagged on the shoulder tops),
    # the abs blocks a light one (their edges are the point); per vertex the larger move wins
    big = blur_along_edges(obj.data, inflate(P, N, region, ("big",)) * smooth((0.35 - arm_w) / 0.25)[:, None]
                           + inflate(P, N, region_delt, ("delt",)), MARCH["big_rounds"])
    small = blur_along_edges(obj.data, inflate(P, N, region, ("small",)), MARCH["smooth_rounds"])
    D["Torso_Muscle"] = np.where((np.linalg.norm(big, axis=1) >= np.linalg.norm(small, axis=1))[:, None], big, small)
    neck_z = bones["Neck"].head_local.z
    nbase = 1 + 0.6 * smooth((neck_z + 0.03 - z) / 0.06)
    xs = np.abs(x)
    trap = (smooth((xs - NECK["trap_x"][0]) / 0.03) * (1 - smooth((xs - NECK["trap_x"][1]) / 0.04))
            * gauss(z, neck_z - 0.015, NECK["trap_sigma"]) * np.clip(torso + w("Neck", "LeftShoulder", "RightShoulder"), 0, 1))
    D["Neck_Thick"] = NECK["r"] * F["neck"] * nbase[:, None] + np.stack([zero, zero, NECK["trap"] * trap], 1)

    def limb(pairs, prof, share_y):
        d = np.zeros_like(P)
        for name, nxt in pairs:
            hd, tl = np.array(bones[name].head_local), np.array(bones[nxt].head_local)
            ax = tl - hd
            t = np.clip((P - hd) @ ax / (ax @ ax), 0, 1)
            r = P - (hd + t[:, None] * ax)
            r[:, 1] *= share_y[0]
            r[:, 2] *= share_y[1]
            d += w(name)[:, None] * r * prof(t)[:, None]
        return d

    yz = (ARM["front"], ARM["side"])
    D["Arms_Muscle"] = (limb([("LeftUpperArm", "LeftLowerArm"), ("RightUpperArm", "RightLowerArm")],
                             lambda t: ARM["biceps"] * (0.25 + 0.75 * gauss(t, ARM["peak"], 0.28)), yz)
                        + limb([("LeftLowerArm", "LeftHand"), ("RightLowerArm", "RightHand")],
                               lambda t: ARM["forearm"] * (0.15 + 0.85 * gauss(t, ARM["forearm_peak"], 0.30)), yz))
    D["Legs_Muscle"] = (limb([("LeftUpperLeg", "LeftLowerLeg"), ("RightUpperLeg", "RightLowerLeg")],
                             lambda t: LEG["thigh"] * (0.3 + 0.7 * gauss(t, LEG["thigh_peak"], 0.30)), (LEG["front"], 1.0))
                        + limb([("LeftLowerLeg", "LeftFoot"), ("RightLowerLeg", "RightFoot")],
                               lambda t: LEG["calf"] * (0.1 + 0.9 * gauss(t, LEG["calf_peak"], 0.22)), (LEG["front"], 1.0)))
    return P, {k: weld(v) for k, v in D.items()}


def build():
    bpy.ops.wm.open_mainfile(filepath=SRC)
    obj, arm = bpy.data.objects["humano_m"], bpy.data.objects["humano_m_rig"]
    for o in bpy.data.objects:
        o.select_set(False)
    n0, n1 = subdivide_torso(obj, arm)
    print("@@ torso subdivided: vertices %d -> %d" % (n0, n1))
    P, D = displacements(obj, arm)
    rep = {}
    for name, d in D.items():
        kb = obj.shape_key_add(name=name, from_mix=False)
        kb.data.foreach_set("co", (P + d).ravel())
        kb.value = 0.0
        rep[name] = round(float(np.linalg.norm(d, axis=1).max() * 1000), 2)
    print("@@ max displacement (mm):", rep)
    keys = [k.name for k in obj.data.shape_keys.key_blocks]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    head_z = arm.data.bones["Head"].head_local.z
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    pv.export(obj, arm, FBX)
    print("@@ check:", pv.verify(FBX, "m", 1.80, keys, "humano_m_piel", head_z))


MUSCULOSO = {"Muscle_High": 0.4, "Shoulders_Wide": 0.5, "Torso_V": 1.0, "Torso_Muscle": 1.0, "Pec_Ref": 1.0, "Back_Def": 1.0,
             "Neck_Thick": 1.0, "Arms_Muscle": 1.0, "Legs_Muscle": 1.0}
ATLETICO = {"Torso_Muscle": 0.6, "Pec_Ref": 0.6, "Back_Def": 0.6, "Torso_V": 0.5, "Shoulders_Wide": 0.25, "Arms_Muscle": 0.35, "Legs_Muscle": 0.3,
            "Neck_Thick": 0.3, "Muscle_High": 0.2}   # lean and cut (author's reference 4)
LEVELS = (("base", {}), ("atletico definido", ATLETICO), ("musculoso total", MUSCULOSO))


ARM_SPREAD_BIG = 30      # degrees from vertical: at 18 (the female sheets) the arms go through the lats


def sheet():
    """Three levels (base, athletic, full): body front and three quarters, torso front, three quarters, profile, back."""
    import femenina_peto as fp
    fp.ARM_SPREAD = ARM_SPREAD_BIG
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(fm.OUT, "_tiles_ctl")
    rows = []
    for lab, vals in LEVELS:
        fc.set_values(body, vals)
        tag = lab.replace(" ", "_")
        rows.append([
            ap.tile(rig, 0, lab, os.path.join(tiles, "mu_%s_f.png" % tag), 0.98, 1.95),
            ap.tile(rig, -35, lab + " 3/4", os.path.join(tiles, "mu_%s_3.png" % tag), 0.98, 1.95),
            ap.tile(rig, 0, lab + " torso", os.path.join(tiles, "mu_%s_tf.png" % tag), 1.25, 0.85),
            ap.tile(rig, -35, lab + " torso 3/4", os.path.join(tiles, "mu_%s_t3.png" % tag), 1.25, 0.85),
            ap.tile(rig, -90, lab + " torso perfil", os.path.join(tiles, "mu_%s_tp.png" % tag), 1.25, 0.85),
            ap.tile(rig, 180, lab + " espalda", os.path.join(tiles, "mu_%s_tb.png" % tag), 1.25, 0.85)])
    fc.set_values(body, {})
    pg.stitch(rows, os.path.join(pg.GAL, "musculoso_m.png"))


def extremities():
    """Arms, legs and neck: base vs the athletic and full levels."""
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(fm.OUT, "_tiles_ctl")
    rows = []
    for lab, vals in (("base", {}), ("atletico", ATLETICO), ("total", MUSCULOSO)):
        fc.set_values(body, vals)
        rows.append([ap.tile(rig, -60, lab + " brazos", os.path.join(tiles, "ex_%s_a.png" % lab), 1.18, 0.95),
                     ap.tile(rig, -45, lab + " piernas", os.path.join(tiles, "ex_%s_l.png" % lab), 0.50, 1.1),
                     ap.tile(rig, -35, lab + " cuello", os.path.join(tiles, "ex_%s_n.png" % lab), 1.50, 0.46),
                     ap.tile(rig, 160, lab + " cuello atras", os.path.join(tiles, "ex_%s_nb.png" % lab), 1.50, 0.46)])
    fc.set_values(body, {})
    pg.stitch(rows, os.path.join(pg.GAL, "musculoso_extremidades_m.png"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "build" in args or not args:
        build()
    if "sheet" in args or not args:
        sheet()
    if "ext" in args or not args:
        extremities()
