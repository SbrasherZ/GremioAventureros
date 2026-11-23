"""Standing idles ("reposos"), several per sex: a posture each (silhouette), kept alive by a small layer on top.
The player picks one in a menu (cosmetic), so each reads as a different posture: arms crossed, hands on the hips,
weight on one leg, thumbs in the belt... Each idle has three takes: _In (from the standing pose into the posture),
the loop, _Out (back to the standing pose, the one the walk and the sitting clips start from).

Built on the walk (w: two-bone leg IK by planned feet), the run (rr: standing capture for it, arm-vs-trunk measure)
and the sitting clip (sn: standing capture, arm IK with pole and elbow swivel kept in the human wrist range, checks),
all imported and untouched. What is new here:
  - hand targets anchored to a body bone (Hips or UpperChest): a hand on the hip or tucked under the other arm
    rides with the body, so breathing and weight shifts never slide it;
  - the live layer: breath (chest, shoulders), slow weight shift (feet planted, legs by IK), head and gaze with
    holds and quick turns (not sine), fingers, one small posture gesture per loop; every part with its own lag.
    Every term is 0 with 0 speed at frame 1, so the loop starts on the posture and closes on itself;
  - _In / _Out: keys with a step where a foot moves (weight first, lift, place), arms on their own timing.

  blender -b --factory-startup --python animacion_reposo.py -- m|f medir
  blender -b --factory-startup --python animacion_reposo.py -- m|f poses            (stills of every posture)
  blender -b --factory-startup --python animacion_reposo.py -- m|f <Name>|all [video] [export]
  blender -b --factory-startup --python animacion_reposo.py -- hoja m|f              (all idles side by side)
Writes salida/Animaciones/reposo_<m|f>/ (ignored by git); encode videos with animacion_encode.py.
"""
import math
import os
import sys
import time

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import animacion_caminata_ik as w  # noqa: E402
import animacion_correr as rr  # noqa: E402
import animacion_sentarse as sn  # noqa: E402

ap, pg, fl = w.ap, w.pg, w.fl
ANIM = os.path.join(ap.OUT, "..", "Animaciones")
R, SD, V, eul, deg_eul = sn.R, sn.SD, sn.V, sn.eul, sn.deg_eul
FPS = 30
LOOP = 180                      # 6 s: two breaths, a weight shift, a look round, one gesture
FIST = dict(Thumb=(30, 38, 30), Index=(78, 92, 55), Middle=(82, 95, 58), Ring=(84, 95, 58), Little=(86, 95, 55))
STAND = {}
CTX = {}
T = Matrix.Translation


# ------------------------------------------------------------------ patches on sn (this process only)

_fingers0, _swivel0 = sn.fingers, sn.swivel
SWW = {"Left": 1.0, "Right": 1.0}     # share of sn.swivel's elbow turn kept: 0 at the stand (FK arms exactly)


def fingers(rig, sd, k):
    """sn.fingers extended: k 0 flat, 1 the walk's relaxed hand, 2 a fist (FIST)."""
    if k <= 1.0:
        return _fingers0(rig, sd, k)
    old = dict(sn.RELAX)
    t = min(1.0, k - 1.0)
    sn.RELAX.update({f: tuple(a + (b - a) * t for a, b in zip(old[f], FIST[f])) for f in old})
    try:
        _fingers0(rig, sd, 1.0)
    finally:
        sn.RELAX.update(old)


def swivel(rig, sd, up, lo, target, Rd, rel=None, pole=None):
    """sn.swivel taken at SWW: the standing arms hang as captured (the full swivel turned them 30 deg)."""
    S = up.head.copy()
    out = _swivel0(rig, sd, up, lo, target, Rd, rel, pole)
    k = SWW[sd]
    if k < 1.0 and abs(sn.SWIVEL.get(sd, 0.0)) > 1e-4:
        w.about(up, S, Matrix.Rotation(-(1.0 - k) * math.radians(sn.SWIVEL[sd]), 3, (target - S).normalized()))
    return out


sn.fingers, sn.swivel = fingers, swivel


# ------------------------------------------------------------------ descriptor and posing
# Channels (tuples): hip (offset from the standing hips head, m), pr (pelvis pitch, roll, yaw; deg: + pitch tips
# the top forward, + roll drops the left hip, + yaw turns the front to the left), sp ch uc nk hd (spine..head, in
# the parent's body frame), sh_L sh_R (collarbones); per foot fo_ (offset, m), fp_ (pitch, + heel up), fy_ (yaw,
# + toes out); per hand hl_ (palm in its anchor bone's frame), hr_ (hand turn from rest, anchor frame, euler deg),
# he_ (elbow pole, anchor frame), cu_ (curl: 0 flat, 1 relaxed, 2 fist), sw_ (swivel share), kp_ (knee pole: x out).

def landmarks(rig):
    P = rig.pose.bones
    return {b: P[b].matrix.copy() for b in ("Hips", "UpperChest")}


def stand_d(an):
    """The standing pose as a descriptor, hands in the anchors `an` = {"L": bone, "R": bone}."""
    d = dict(hip=(0, 0, 0), pr=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0), uc=(0, 0, 0), nk=(0, 0, 0), hd=(0, 0, 0))
    for s, sd, _ in SD:
        M = STAND["M"][an[s]]
        Mi, M3i = M.inverted(), M.to_3x3().inverted()
        d.update({"sh_" + s: (0, 0, 0), "fo_" + s: (0, 0, 0), "fp_" + s: (0.0,), "fy_" + s: (0.0,),
                  "kp_" + s: (0.0,), "hl_" + s: tuple(Mi @ R[sd]["palm"]),
                  "hr_" + s: deg_eul(M3i @ eul(R[sd]["ho"])), "he_" + s: tuple(M3i @ R[sd]["elbow"]),
                  "cu_" + s: (1.0,), "sw_" + s: (0.0,)})
    return d


def hand(d, s, an, palm, fingers_dir, palm_dir, elbow, curl=1.0, sw=1.0):
    """Set a hand from rest-world terms (standing pose): palm centre, fingers and palm directions, elbow pole."""
    sd = "Left" if s == "L" else "Right"
    M = STAND["M"][an[s]]
    M3i = M.to_3x3().inverted()
    d["hl_" + s] = tuple(M.inverted() @ Vector(palm))
    d["hr_" + s] = deg_eul(M3i @ eul(sn.hand_eul(sd, fingers_dir, palm_dir)))
    d["he_" + s] = tuple(M3i @ Vector(elbow).normalized())
    d["cu_" + s], d["sw_" + s] = (curl,), (sw,)


def add(d, k, v):
    d[k] = tuple(a + b for a, b in zip(d[k], v if hasattr(v, "__len__") else (v,)))


def leg(rig, s, sd, sgn, d):
    """Foot from the standing pose by offset, pitch (about the ball if heel up, the heel edge if toes up) and yaw
    (about the vertical through that pivot), toes kept flat while it touches; the walk's leg IK with the knee over
    the toes."""
    P = rig.pose.bones
    c = w.REF[sd]
    o = Vector(d["fo_" + s])
    th, yz = d["fp_" + s][0], sgn * d["fy_" + s][0]
    Rf = Matrix.Rotation(math.radians(yz), 3, "Z") @ w.rx(th)
    piv = (c["heel"] if th < 0 else c["toes"]) + o
    a = piv + Rf @ (c["ankle"] + o - piv)
    on = max(0.0, 1.0 - o.z / 0.01)                       # toes flat while the foot touches
    psi = -max(th, 0.0) * on
    miss = w.solve_leg(rig, sd, a, th, psi, yz + d["kp_" + s][0] * sgn)
    ft, to = P[sd + "Foot"], P[sd + "Toes"]
    ft.matrix = T(ft.head) @ (Rf @ c["foot"]).to_4x4()
    bpy.context.view_layer.update()
    to.matrix_basis = c["toes_basis"]
    bpy.context.view_layer.update()
    w.about(to, to.head.copy(), Matrix.Rotation(math.radians(psi), 3, Rf @ Vector((1, 0, 0))))
    return miss


def pose_d(rig, d, an):
    """Pose one frame; returns (arm miss, leg miss) in m."""
    P = rig.pose.bones
    pg.reset_pose(rig)
    for s, sd, _ in SD:
        fingers(rig, sd, d["cu_" + s][0])
    sn.arms_down(rig)
    hh = R["hips_head"]
    P["Hips"].matrix = T(hh + Vector(d["hip"])) @ eul(d["pr"]).to_4x4() @ T(-hh) @ R["hips"]
    bpy.context.view_layer.update()
    for bone, key in (("Spine", "sp"), ("Chest", "ch"), ("UpperChest", "uc"), ("Neck", "nk"), ("Head", "hd")):
        sn.turn_body(P[bone], d[key])
    for s, sd, _ in SD:
        sn.turn_body(P[sd + "Shoulder"], d["sh_" + s])
    lm = max(leg(rig, s, sd, sgn, d) for s, sd, sgn in SD)
    am = 0.0
    for s, sd, _ in SD:
        M = P[an[s]].matrix
        SWW[sd] = d["sw_" + s][0]
        am = max(am, sn.solve_arm(rig, sd, M @ Vector(d["hl_" + s]), M.to_3x3() @ eul(d["hr_" + s]),
                                  M.to_3x3() @ Vector(d["he_" + s]), soft=False))
    return am, lm


# ------------------------------------------------------------------ the postures
# Rest-world terms: the character faces -Y, left is +X. Landmarks (male / female, standing): hips head z 1.03 /
# 1.01, shoulders x +-0.15 / +-0.12 at z 1.43 / 1.40, palms hanging at x +-0.29 / +-0.27, z 0.92; waist (trunk with
# armour) half width 0.23 at z 1.20 (m) / 0.19 at z 1.05 (f); chest front y -0.11 (m) / -0.13 at z 1.25 (f).

POSTURES = {}


def posture(sx, name, label):
    def reg(fn):
        POSTURES[(sx, name)] = dict(fn=fn, label=label)
        return fn
    return reg


@posture("m", "Firme", "firme")
def m_firme():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    d.update(fo_L=(0.07, 0, 0), fo_R=(-0.07, 0, 0), fy_L=(6.0,), fy_R=(6.0,), hip=(0, 0, -0.004),
             uc=(-3.0, 0, 0), sp=(1.0, 0, 0), hd=(-2.0, 0, 0))
    for s, sd, sgn in SD:
        d["sh_" + s] = (0, 0, sgn * 2.0)                    # shoulders back (+ yaw takes the left tip to +Y)
        hand(d, s, an, (sgn * 0.30, 0.03, 0.935), (sgn * 0.12, -0.1, -1), (-sgn, 0.25, 0), (sgn * 0.2, 1, 0), 1.45)
    return d, an, dict(steps="LR", shift=1.0, gesture=(110, 44, {
        "uc": (-2.5, 0, 0), "sh_L": (0, 0, 2.0), "sh_R": (0, 0, -2.0), "cu_L": 0.25, "cu_R": 0.25}))


@posture("m", "Cruzado", "brazos cruzados")
def m_cruzado():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    d.update(fo_L=(0.05, 0, 0), fo_R=(-0.02, 0.0, 0), fy_L=(8.0,), fy_R=(5.0,), hip=(0.015, 0.012, -0.006),
             pr=(-2.0, 0, 0), uc=(-2.0, 0, 0), hd=(-4.0, 0, 0))
    # left forearm under, its hand tucked against the right upper arm; right forearm over it, hand on the left
    # biceps
    hand(d, "L", an, (-0.10, -0.15, 1.215), (-1, 0.25, 0), (0, 1, 0.2), (0.6, 0, -1), 1.1)
    hand(d, "R", an, (0.10, -0.19, 1.26), (1, 0.3, -0.1), (0, 1, -0.3), (-0.6, 0, -1), 1.2)
    return d, an, dict(steps="L", clear=dict(L=(0, -1, 0), R=(0, -1, 0.15)), shift=1.0,
                       gesture=(115, 50, {"hd": (-3.0, 4.0, 0), "uc": (-1.5, 0, 0)}),
                       via=dict(L=(0.55, (0.02, -0.14, 0.03)), R=(0.6, (-0.02, -0.17, 0.05))))


@posture("m", "Jarras", "manos en la cadera")
def m_jarras():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(fo_L=(0.09, 0, 0), fo_R=(-0.09, 0, 0), fy_L=(10.0,), fy_R=(10.0,), hip=(0, 0, -0.012),
             uc=(-4.0, 0, 0), hd=(-3.0, 0, 0))
    for s, sd, sgn in SD:
        d["sh_" + s] = (0, 0, sgn * 3.0)
        hand(d, s, an, (sgn * 0.235, 0.04, 1.075), (-sgn * 0.05, -0.75, -1), (-sgn, 0.0, -0.1), (sgn, 0.2, 0), 1.3)
    return d, an, dict(steps="LR", clear=dict(L=(1, 0, 0), R=(-1, 0, 0)), shift=1.0,
                       gesture=(100, 50, {"uc": (-2.5, 0, 0), "sh_L": (0, -1.5, 1.5), "sh_R": (0, 1.5, -1.5),
                                          "hd": (-2.0, 0, 0)}),
                       via=dict(L=(0.5, (0.08, 0.02, 0.02)), R=(0.5, (-0.08, 0.02, 0.02))))


@posture("m", "Cinturon", "pulgares en el cinturón")
def m_cinturon():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    # weight on the right leg: hips over it, the left hip drops, the left knee eases, foot forward and out
    d.update(hip=(-0.035, 0.0, -0.012), pr=(0, 5.0, -3.0), sp=(0, -3.5, 2.0), ch=(0, -1.5, 0), hd=(1.0, -1.5, 0),
             fo_L=(0.065, -0.07, 0), fy_L=(14.0,), fp_L=(5.0,), fy_R=(6.0,))
    for s, sd, sgn in SD:
        hand(d, s, an, (sgn * 0.12, -0.14, 1.06), (-sgn * 0.25, -0.1, -1), (-sgn * 0.6, 0.8, 0), (sgn, 0.4, 0), 1.2)
    return d, an, dict(steps="L", clear=dict(L=(0, -1, 0), R=(0, -1, 0)), shift=-1.0,
                       gesture=(105, 56, {"hl_L": (0, 0.012, 0), "hl_R": (0, 0.012, 0), "hip": (-0.006, 0, 0),
                                          "fp_L": 4.0}),
                       via=dict(L=(0.5, (0.07, -0.05, 0.02)), R=(0.5, (-0.07, -0.05, 0.02))))


@posture("f", "Dama", "manos al frente")
def f_dama():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(fo_R=(-0.03, -0.07, 0), fy_R=(14.0,), fy_L=(4.0,), kp_L=(-3.0,), kp_R=(-3.0,), hd=(3.0, 2.0, 0),
             uc=(-1.0, 0, 0))
    d.update(sh_L=(0, 0, -4.0), sh_R=(0, 0, 4.0))       # shoulders a little forward: the hands meet in front
    # elbows held out by the pole (the full swivel brought them in front of the belly to ease the wrists)
    hand(d, "L", an, (0.015, -0.18, 0.96), (-0.45, -0.1, -0.9), (0, 1, 0.15), (1, 0.15, -0.3), 0.9, 0.3)
    hand(d, "R", an, (-0.02, -0.205, 0.97), (0.45, -0.1, -0.9), (0, 1, 0.15), (-1, 0.15, -0.3), 0.9, 0.3)
    # no clearance search: the bracer tops touch the breastplate's lower edge (a few mm, metal on metal) and pushing
    # the hands forward took them out of reach (VRoid arms are short; 24 mm short)
    return d, an, dict(steps="R", shift=1.0,
                       gesture=(112, 48, {"hd": (2.0, 5.0, 0), "cu_L": 0.2, "cu_R": 0.2}))


@posture("f", "Cadera", "mano en la cadera")
def f_cadera():
    an = dict(L="Hips", R="UpperChest")
    d = stand_d(an)
    d.update(hip=(0.045, 0.0, -0.012), pr=(0, -6.0, 4.0), sp=(0, 4.0, -2.0), ch=(0, 2.0, -1.0), hd=(1.0, 3.0, 2.0),
             fo_R=(-0.04, -0.08, 0), fy_R=(16.0,), fp_R=(6.0,), fy_L=(6.0,))
    hand(d, "L", an, (0.2, 0.02, 1.06), (0.05, -0.75, -1), (-1, 0, -0.1), (1, 0.5, 0), 0.7)
    hand(d, "R", an, (-0.28, 0.0, 0.93), (-0.1, -0.2, -1), (1, 0.4, 0), (-0.2, 1, 0), 1.0, 0.0)
    return d, an, dict(steps="R", clear=dict(L=(1, 0, 0)), shift=1.0, free="R",
                       gesture=(100, 54, {"hip": (0.008, 0, 0), "pr": (0, -1.5, 0), "hd": (0, 4.0, 0)}),
                       via=dict(L=(0.5, (0.05, 0.02, 0))))


@posture("f", "Cruzada", "brazos cruzados")
def f_cruzada():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    d.update(hip=(-0.035, 0.0, -0.01), pr=(0, 5.0, -3.0), sp=(0, -3.0, 1.5), hd=(2.0, -4.0, -3.0),
             fo_L=(0.03, -0.06, 0), fy_L=(14.0,), fp_L=(5.0,), fy_R=(5.0,))
    hand(d, "L", an, (-0.08, -0.145, 1.16), (-1, 0.35, 0), (0, 1, 0.2), (0.6, 0, -1), 1.0)
    hand(d, "R", an, (0.09, -0.18, 1.19), (1, 0.4, -0.1), (0, 1, -0.3), (-0.6, 0, -1), 1.0)
    return d, an, dict(steps="L", clear=dict(L=(0, -1, 0), R=(0, -1, 0.15)), shift=-1.0,
                       gesture=(110, 50, {"hd": (0, 5.0, 3.0), "cu_R": 0.3}),
                       via=dict(L=(0.5, (0, -0.07, 0.03)), R=(0.55, (0, -0.09, 0.05))))


@posture("f", "Espalda", "manos atrás")
def f_espalda():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(sp=(3.0, 0, 0), uc=(-5.0, 0, 0), hd=(2.0, 5.0, 0), kp_L=(-5.0,), kp_R=(-5.0,),
             fo_R=(-0.005, -0.12, 0), fp_R=(22.0,), fy_R=(4.0,), hip=(0.01, 0.0, -0.004))
    hand(d, "L", an, (0.03, 0.20, 1.0), (-0.6, 0.0, -0.8), (0, 1, 0), (1, 0.6, -0.3), 0.9)
    hand(d, "R", an, (-0.025, 0.225, 1.005), (0.6, 0.0, -0.8), (0, 1, 0), (-1, 0.6, -0.3), 1.0)
    return d, an, dict(steps="R", clear=dict(L=(0, 1, 0), R=(0, 1, 0)), shift=1.0, back=True,
                       gesture=(108, 56, {"sp": (3.0, 0, 0), "hd": (-2.0, -4.0, 0), "fp_R": 6.0}),
                       via=dict(L=(0.5, (0.06, 0.06, 0)), R=(0.5, (-0.06, 0.06, 0))))


# ------------------------------------------------------------------ measures

ARM_B = ("LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")
PEN_NEAR = 0.035        # deeper than this is not a penetration but a point behind a thin sheet (tassets: 80 mm at the stand)
GAP = 0.003             # kept between arm and trunk, or forearm and forearm (m)


def arm_sets():
    """Per side: arm points (forearm, hand and fingers of the skin, bracers, elbow cops) and arm faces; trunk
    faces (skin on trunk bones and the pieces mostly on them; the skirt of the female is measured apart)."""
    if "sets" in CTX:
        return CTX["sets"]
    pts, faces = {"Left": [], "Right": []}, {"Left": [], "Right": []}
    for o, idx in CTX["arm"]:
        dom = rr._dominant(o)
        for sd in pts:
            own = [i for i, x in idx if x == sd] if o is CTX["body"] else [
                i for i, n in enumerate(dom) if n and n.startswith(sd) and n[len(sd):].startswith(ARM_B + ("UpperArm",))]
            sel = set(own)
            pts[sd].append((o, own[::2]))
            faces[sd].append((o, [p.vertices[:] for p in o.data.polygons if p.vertices[0] in sel]))
    CTX["sets"] = (pts, faces)
    return CTX["sets"]


def arm_pen(rig, other=True):
    """Deepest point of each arm inside the trunk (and its armour) or inside the other arm, by the nearest face's
    normal within PEN_NEAR: {side: (depth m, what)}."""
    from mathutils.bvhtree import BVHTree
    pts, faces = arm_sets()
    cache = {}

    def co(o):
        if o.name not in cache:
            cache[o.name] = rr._evaluated(o)[0]
        return cache[o.name]
    trunk = []
    for o, fs in CTX["trunk"]:
        polys = rr._evaluated(o)[1]
        trunk.append(("trunk:" + o.name, BVHTree.FromPolygons(co(o), polys if fs is None else [polys[i] for i in fs])))
    arms = {sd: [("arm:" + o.name, BVHTree.FromPolygons(co(o), f)) for o, f in faces[sd] if f] for sd in faces}
    out = {}
    for sd in pts:
        oth = "Right" if sd == "Left" else "Left"
        deep, what, pt = 0.0, "", None
        for o, idx in pts[sd]:
            c = co(o)
            for i in idx:
                p = c[i]
                for name, t in trunk + (arms[oth] if other else []):
                    loc, nrm, _, dist = t.find_nearest(p, PEN_NEAR)
                    if loc is None:
                        continue
                    dp = GAP - (p - loc).dot(nrm)
                    if dp > deep:
                        deep, what, pt = dp, "%s<-%s %s" % (name, o.name, tuple(round(x, 3) for x in p)), p
        out[sd] = (deep, what, pt)
    return out

def measure(rig, label):
    """One posed frame: arm angles against the human range, arms into the trunk, fingers into the skirt."""
    P = rig.pose.bones
    out = []
    for s, sd, _ in SD:
        a = sn.arm_angles(sd, *(sn.dev(P[sd + n]) for n in ("UpperArm", "LowerArm", "Hand")))
        out.append("%s sup %.0f flex %.0f uln %.0f%s" % (s, a[0], a[2], a[3], " PAST RANGE" if sn.wrist_excess(a) > 9 else ""))
    pen = arm_pen(rig)
    out.append("arm inside (+gap) L %.1f %s R %.1f %s mm" % (pen["Left"][0] * 1000, pen["Left"][1],
                                                            pen["Right"][0] * 1000, pen["Right"][1]))
    if CTX["sx"] == "f":
        hp = w.hand_pen(CTX["body"], w.skirt_tree(w.skinned_skirt_pts(CTX["skirt"]), CTX["skirt"]), CTX["hverts"])
        out.append("fingers into skirt L %.1f R %.1f mm" % ((hp["Left"] - w.HAND_GAP) * 1000,
                                                             (hp["Right"] - w.HAND_GAP) * 1000))
    print("  %s: %s" % (label, "; ".join(out)))


# ------------------------------------------------------------------ setup

def setup(sx):
    CTX.clear()                 # cached meshes of a previous file (after an export reload) are gone
    for k, v in sn.SEX[sx].items():
        setattr(w, k, v)
    w.PIVOT = "auto"
    w.NARROW, w.HEEL_EDGE, w.KNEE_MIN = 1.0, not w.HEELS, 5.0     # rr.capture's terms: feet where they stand
    R["arm_open"] = w.ARM_OPEN
    w.OUT = os.path.join(ANIM, "reposo_" + sx)
    os.makedirs(w.OUT, exist_ok=True)
    path = os.path.join(ap.OUT, w.KIT + ".blend")
    print("kit:", path, "saved", time.ctime(os.path.getmtime(path)))
    bpy.ops.wm.open_mainfile(filepath=path)
    ob = bpy.data.objects
    for o in list(ob):
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    w.BODY_OB = body
    sn.BODY_RIG[0] = rig
    skirt = ob[w.SKIRT]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith(w.BOOT))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if w.HEELS:
        fl.TACON_JSON = os.path.join(w.OUT, "tacon_medido.json")
        fl.heel_lift(body, rig)
    rr.capture(rig, boot)           # w.REF: the walk's leg IK
    sn.capture(rig, boot)           # sn.R: the stand (arms a little open), arm IK
    for s, sd, _ in SD:
        R[sd]["ho"] = deg_eul(R[sd]["hand_now"] @ R[sd]["hand_rest"].inverted())
    sn.MESH[0] = None
    w.set_bases(rig, R["basis"])
    STAND["M"] = landmarks(rig)
    an = dict(L="Hips", R="UpperChest")
    pose_d(rig, stand_d(an), an)
    b = sn.bases_of(rig)
    print("standing check: %.3f deg, %.2f mm; worst %s" % (*sn.seam(b, R["basis"]), sorted(
        ((round(math.degrees(b[n].to_quaternion().rotation_difference(R["basis"][n].to_quaternion()).angle), 2), n)
         for n in sn.KEYED), reverse=True)[:3]))
    legs = [body, boot] + [o for o in ob if o.type == "MESH" and o.name.startswith(w.KNEES)]
    objs = [body] + [o for o in ob if o.type == "MESH" and o not in (body, skirt)] + ([] if sx == "f" else [skirt])
    arm, trunk = rr.torso_parts(body, skirt)
    CTX.update(sx=sx, rig=rig, body=body, skirt=skirt, boot=boot, legs=legs, objs=objs, arm=arm, trunk=trunk,
               mesh=sn.Mesh(objs, skirt if sx == "f" else None), hverts=w.hand_verts(body))
    return rig


def medir(rig):
    P = rig.pose.bones
    w.set_bases(rig, R["basis"])
    for n in ("Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand",
              "LeftUpperLeg", "LeftLowerLeg", "LeftFoot"):
        print("  %-13s head %s" % (n, tuple(round(x, 3) for x in P[n].head)))
    pts = np.concatenate([np.array(rr._evaluated(o)[0]) for o, _ in CTX["trunk"]])
    for z in np.arange(0.85, 1.50, 0.05):
        band = pts[(np.abs(pts[:, 2] - z) < 0.012) & (np.abs(pts[:, 0]) < 0.24)]   # not the hanging arms
        if len(band):
            print("  trunk z %.2f: x %.3f..%.3f, front y %.3f, back y %.3f" % (
                z, band[:, 0].min(), band[:, 0].max(), band[:, 1].min(), band[:, 1].max()))
    measure(rig, "stand")


def top(rig, path, text):
    """Orthographic view from above (the chest and arms), 420 px."""
    sc = bpy.context.scene
    cam = sc.camera
    old = cam.location.copy(), cam.rotation_euler.copy(), cam.data.ortho_scale
    cam.location, cam.rotation_euler, cam.data.ortho_scale = Vector((0, 0, 3.0)), (0, 0, 0), 0.8
    sc.render.resolution_x = sc.render.resolution_y = 420
    hide = [o for o in bpy.data.objects if o.type == "MESH" and any(k in o.name.lower() for k in ("casco", "pelo", "hair"))]
    for o in hide:
        o.hide_render = True
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for o in hide:
        o.hide_render = False
    cam.location, cam.rotation_euler, cam.data.ortho_scale = old


def clear_pose(rig, d, an, spec, rounds=10):
    """Clear the arms of a posture, by GAP: from the trunk (spec['clear'][side], rest-world direction the hand moves;
    a hit nearer the elbow opens the elbow pole out instead), from the other arm (spec['clear_arm'][side]) and, for
    the female, the fingers from the skirt. Small steps, measured again each round."""
    cl, ca = spec.get("clear", {}), spec.get("clear_arm", {})
    if not cl and not ca:
        return d
    P = rig.pose.bones
    d = dict(d)
    moved = {s: 0.0 for s in "LR"}
    for r in range(rounds):
        pose_d(rig, d, an)
        pt = arm_pen(rig, other=False)
        pa = arm_pen(rig, other=True) if ca else pt
        hp = w.hand_pen(CTX["body"], w.skirt_tree(w.skinned_skirt_pts(CTX["skirt"]), CTX["skirt"]),
                        CTX["hverts"]) if CTX["sx"] == "f" else {"Left": 0.0, "Right": 0.0}
        done = True
        for s, sd, sgn in SD:
            M3 = STAND["M"][an[s]].to_3x3()
            need_t = max(pt[sd][0], hp[sd]) if s in cl else 0.0
            need_a = pa[sd][0] if (s in ca and pa[sd][1].startswith("arm:")) else 0.0
            if max(need_t, need_a) <= 0.002:
                continue
            done = False
            if need_t >= need_a:
                p_ = pt[sd][2]
                near_elbow = p_ is not None and pt[sd][0] >= hp[sd] and not spec.get("hands_only") and (
                    (p_ - P[sd + "LowerArm"].head).length < (p_ - P[sd + "Hand"].head).length)
                if near_elbow:                      # the elbow end: elbow out, not the hand forward
                    e = M3 @ Vector(d["he_" + s]) + Vector((sgn * 0.15, 0, 0))
                    d["he_" + s] = tuple(M3.inverted() @ e.normalized())
                    print("    round %d %s: %.1f mm at the elbow end, elbow out (%s)" % (r, s, need_t * 1000, pt[sd][1]))
                    continue
                step, why = Vector(cl[s]).normalized() * (need_t + 0.002), "trunk/skirt"
            else:
                step, why = Vector(ca[s]).normalized() * (need_a + 0.002), "other arm"
            d["hl_" + s] = tuple(a + b for a, b in zip(d["hl_" + s], M3.inverted() @ step))
            moved[s] += step.length
            print("    round %d %s: %.1f mm (%s) %s" % (r, s, max(need_t, need_a) * 1000, why,
                                                      (pt if why != "other arm" else pa)[sd][1]))
        if done or max(moved.values()) > 0.06:      # past 6 cm the posture itself is wrong: look at it
            break
    print("  clearance: hands moved L %.1f R %.1f cm in %d rounds" % (moved["L"] * 100, moved["R"] * 100, r + 1))
    return d


def stills(rig, sx, only=(), close=False):
    """One sheet: a row per posture (and the stand), front, 3/4, side, 3/4 from behind (close: the arms)."""
    views = [("frente", -8), ("tres_cuartos", -45), ("perfil", -90), ("atras", -150)]
    if close:
        views += [("arriba", None)]
    d0 = os.path.join(w.OUT, "_poses")
    os.makedirs(d0, exist_ok=True)
    rows = []
    items = [("Pie", None)] + [(n, p) for (s, n), p in POSTURES.items() if s == sx and (not only or n in only)]
    for name, p in items:
        if p is None:
            w.set_bases(rig, R["basis"])
        else:
            d, an, spec = p["fn"]()
            sn.SWIVEL_PREV.clear()
            d = clear_pose(rig, d, an, spec)
            am, lm = pose_d(rig, d, an)
            print("%s: IK miss arm %.1f leg %.1f mm" % (name, am * 1000, lm * 1000))
        measure(rig, name)
        row = []
        for lab, rz in views:
            path = os.path.join(d0, "%s_%s.png" % (name, lab))
            if rz is None:                          # from above, looking down at the arms
                top(rig, path, "%s, arriba" % name)
            else:
                sn.tile_at(rig, rz, "%s, %s" % (name, lab), path, V(0, 0, 1.15) if close else V(0, 0, 0.88),
                           0.8 if close else 1.95)
            row.append(path)
        rows.append(row)
    pg.stitch(rows, os.path.join(d0, "poses_%s.png" % sx))
    print("sheet:", os.path.abspath(os.path.join(d0, "poses_%s.png" % sx)))


# ------------------------------------------------------------------ keys (In / Out)

class Keys:
    """[(frame, {channel: value})]: the first and last keys name every channel; a channel passes through the
    keys that name it (sn.flow: monotone, no overshoot, holds exact, zero speed at both ends)."""

    def __init__(self, keys):
        merged = {}
        for f, d in keys:
            merged.setdefault(f, {}).update({k: tuple(v) if hasattr(v, "__len__") else (v,) for k, v in d.items()})
        self.k = sorted(merged.items())
        self.N = self.k[-1][0]
        self.ch = {n: [(f, d[n]) for f, d in self.k if n in d] for n in self.k[0][1]}

    def at(self, t):
        out = {}
        for n, ks in self.ch.items():
            fr = [f for f, _ in ks]
            out[n] = tuple(sn.flow(fr, [v[i] for _, v in ks], t) for i in range(len(ks[0][1])))
        return out


def lerp_d(a, b, u, names=None):
    return {n: tuple(x + (y - x) * u for x, y in zip(a[n], b[n])) for n in (names or a)}


IN_ARMS = 20          # frames the arms take into the posture (0.67 s)
STEP = 12             # frames of one step: weight over (3), lift (4), carry and set down (5)


def in_keys(S, an, spec):
    """From the stand into S: the weight goes over the other foot, each moving foot steps (lift, carry, set down,
    heel last), then the hips settle; the arms leave a little after the weight starts and arrive last; the trunk
    and head ease in over the whole take, the head a little late. spec['via']: {side: (share, rest-world offset)}
    a point the hand passes (arms that cross go forward first)."""
    A = stand_d(an)
    steps = spec.get("steps", "")
    n = max(IN_ARMS, 4 + STEP * len(steps) + 6)
    keys = [(1, A), (n, S)]
    f = 3
    hip = list(A["hip"])
    for i, s in enumerate(steps):
        sd, sgn = ("Left", 1.0) if s == "L" else ("Right", -1.0)
        sup = w.REF["Right" if s == "L" else "Left"]["ankle"].x + (S["fo_" + ("R" if s == "L" else "L")][0] if i else 0.0)
        over = (hip[0] * 0.35 + 0.65 * sup * 0.55, hip[1], hip[2] - 0.004)      # most of the weight on the other foot
        a, b, c = f, f + 3, f + STEP
        fo0, fo1 = A["fo_" + s], S["fo_" + s]
        keys += [(a, {"hip": tuple(hip), "fo_" + s: fo0, "fp_" + s: A["fp_" + s], "fy_" + s: A["fy_" + s]}),
                 (b, {"hip": over, "fo_" + s: fo0, "fp_" + s: (10.0,)}),
                 (b + 2, {"fo_" + s: tuple(fo0[k] + (fo1[k] - fo0[k]) * 0.2 + (0.035 if k == 2 else 0) for k in range(3)),
                          "fp_" + s: (14.0,)}),
                 ((b + c) // 2 + 1, {"fo_" + s: tuple(fo0[k] + (fo1[k] - fo0[k]) * 0.7 + (0.03 if k == 2 else 0)
                                                     for k in range(3)), "fp_" + s: (6.0,),
                                     "fy_" + s: S["fy_" + s]}),
                 (c, {"fo_" + s: fo1, "fp_" + s: (max(S["fp_" + s][0], 0.0) + 3.0,)}),
                 (c + 2, {"fp_" + s: S["fp_" + s]})]
        hip = [0.5 * (over[0] + S["hip"][0]), S["hip"][1], S["hip"][2]]
        f = c - 2
    if steps:
        keys.append((min(n - 2, f + 6), {"hip": tuple(hip)}))
    # arms: start once the weight moves, through `via`, arrive at n
    a0 = 4 if steps else 2
    for s, _, _ in SD:
        names = ("hl_", "hr_", "he_", "cu_", "sw_")
        keys.append((a0, {c + s: A[c + s] for c in names}))
        v = spec.get("via", {}).get(s)
        if v:
            u, off = v
            fm = a0 + round((n - a0) * u)
            mid = lerp_d(A, S, w.smooth(u), [c + s for c in names])
            M3i = STAND["M"][an[s]].to_3x3().inverted()
            mid["hl_" + s] = tuple(Vector(mid["hl_" + s]) + M3i @ Vector(off))
            keys.append((fm, mid))
    return Keys(keys), n


# ------------------------------------------------------------------ the live layer

def gaze_track(keys):
    """Periodic gaze (yaw, pitch deg) from [(frame, yaw, pitch)] holds; frame 1 and LOOP+1 at (0, 0)."""
    ks = [(1, 0.0, 0.0)] + list(keys) + [(LOOP + 1, 0.0, 0.0)]
    fr = [k[0] for k in ks]
    return lambda t: (sn.flow(fr, [k[1] for k in ks], t), sn.flow(fr, [k[2] for k in ks], t))


def bump(t, c, wdt):
    u = (t - c) / wdt
    return 0.5 * (1 + math.cos(2 * math.pi * u)) if abs(u) < 0.5 else 0.0


LAG = dict(sh=4.0, nk=2.0, hd=3.0, pr=5.0, sp=3.0, cu=8.0, ch=1.0)


def live(S, an, spec):
    """S + the live layer at frame t (1..LOOP+1). Breath twice (inhale quicker than exhale: a phase warp), a slow
    weight shift toward spec['shift'] side and back (feet planted), pelvis roll following it and the spine
    taking it back so the head stays level, a small fore-aft sway, gaze holds with quick turns (head 70 %, neck
    30 %, the chest a little and late), fingers settling, and spec['gesture']: (frame, width, {channel: delta}).
    Every term and its speed are 0 at frame 1 (1 - cos, sin * sin, bumps away from the ends, gaze holds)."""
    om = 2 * math.pi / LOOP
    gz = gaze_track(spec.get("gaze", [(22, 0, 0), (30, 8, -1), (66, 8, -1), (73, -3, 1.5), (100, -3, 1.5),
                                      (106, -10, 0), (128, -10, 0), (136, 0, 0)]))
    side = spec.get("shift", 1.0)            # + = toward the left (+X)
    k = spec.get("live", 1.0)
    g = spec.get("gesture")

    def term(name, t):
        tt = t - LAG.get(name, 0.0)
        x = (tt - 1) * om
        if name == "b":
            y = 2 * x
            return 0.5 * (1 - math.cos(y + 0.35 * math.sin(y)))
        if name == "w":
            return 0.5 * (1 - math.cos(x)) + 0.25 * math.sin(x) * math.sin(2 * x)
        if name == "f":
            return math.sin(x) * math.sin(3 * x)
        raise KeyError(name)

    def at(t):
        d = {n: tuple(v) for n, v in S.items()}
        b, bs, bn = term("b", t), term("b", t - LAG["sh"]), term("b", t - LAG["nk"])
        wv, wp, wsp = term("w", t), term("w", t - LAG["pr"]), term("w", t - LAG["sp"])
        add(d, "hip", (side * 0.010 * k * wv, 0.003 * k * term("f", t), -0.002 * k * wv))
        add(d, "pr", (0, -side * 1.3 * k * wp, 0))
        add(d, "sp", (0, side * 0.8 * k * wsp, 0))
        add(d, "uc", (-1.6 * b, 0, 0))
        add(d, "ch", (-0.5 * term("b", t - LAG["ch"]), 0, 0))
        add(d, "nk", (0.8 * bn, -side * 0.25 * k * wsp, 0))
        for s, _, sgn in SD:
            add(d, "sh_" + s, (0, sgn * -1.1 * bs, 0))
        yaw, pitch = gz(t)
        yc, _ = gz(t - 6)
        yn, pn = gz(t - 1)
        add(d, "hd", (0.7 * pitch + 0.4 * bn, 0, 0.7 * yaw))
        add(d, "nk", (0.3 * pn, 0, 0.3 * yn))
        add(d, "ch", (0, 0, 0.12 * yc))
        for s, _, sgn in SD:
            x = (t - LAG["cu"] - 1) * om
            amp = 0.07 if d["sw_" + s][0] < 0.5 or s in spec.get("free", "") else 0.035
            add(d, "cu_" + s, amp * math.sin(x + (0.0 if s == "L" else 1.3)) * math.sin(2 * x))
        if g:
            c, wdt, delta = g
            for n, v in delta.items():
                lag = LAG.get(n.split("_")[0], 0.0)
                add(d, n, tuple(x * bump(t - lag, c, wdt) for x in (v if hasattr(v, "__len__") else (v,))))
        return d
    return at


# ------------------------------------------------------------------ build, checks, keys, export

def build(rig, fn, n, an, label):
    sn.TRACKING[0] = True
    out, worst = [], [0.0, 0.0, 0, 0]
    for f in range(1, n + 1):
        am, lm = pose_d(rig, fn(f), an)
        if am > worst[0]:
            worst[0], worst[2] = am, f
        if lm > worst[1]:
            worst[1], worst[3] = lm, f
        out.append(sn.bases_of(rig))
    sn.TRACKING[0] = False
    print("  %s: %d frames, IK miss arm %.2f mm (frame %d), leg %.2f mm (frame %d)" % (
        label, n, worst[0] * 1000, worst[2], worst[1] * 1000, worst[3]))
    return out, worst


def fit_hips(rig, S, an, spec):
    """Lower the posture's hips until both legs reach in every frame of the live loop (sampled)."""
    for _ in range(5):
        at = live(S, an, spec)
        worst = 0.0
        for f in range(1, LOOP + 1, 6):
            worst = max(worst, pose_d(rig, at(f), an)[1])
        if worst < 0.0003:
            return S
        S = dict(S, hip=(S["hip"][0], S["hip"][1], S["hip"][2] - worst - 0.001))
        print("  hips lowered %.1f mm (legs short by %.1f mm)" % ((worst + 0.001) * 1000, worst * 1000))
    return S


def foot_slide(rig, bases, planted):
    """Largest move of each planted foot's sole points (carried by Foot and Toes) from the first frame (mm)."""
    out = {}
    for sd in planted:
        w.set_bases(rig, bases[0])
        p0 = sn.foot_bone_pts(rig, sd)
        m = 0.0
        for b in bases[1:]:
            w.set_bases(rig, b)
            p = sn.foot_bone_pts(rig, sd)
            low = p[:, 2] < p0[:, 2].min() + 0.004           # the points that bear (heel up: the ball only)
            m = max(m, float(np.sqrt(((p[low] - p0[low]) ** 2).sum(1)).max()))
        out[sd] = m * 1000
    return out


def checks(rig, name, clips, S, an, spec):
    In, Lp, Out = clips["In"], clips["Loop"], clips["Out"]
    print("== checks %s" % name)
    print("  seams: stand -> In %.3f deg; In -> loop %.4f deg %.3f mm; loop end -> start %.4f deg; loop -> Out %.4f deg;"
          " Out -> stand %.3f deg" % (sn.seam(R["basis"], In[0])[0], *sn.seam(In[-1], Lp[0]),
                                      spec["closure"],
                                      sn.seam(Lp[0], Out[0])[0], sn.seam(Out[-1], R["basis"])[0]))
    planted = [sd for s, sd, _ in SD if S["fp_" + s][0] < 1.0]
    print("  feet planted in the loop, slide: %s" % ", ".join(
        "%s %.2f mm" % kv for kv in foot_slide(rig, Lp, ["Left", "Right"]).items()))
    print("     (heel-up feet rest on the ball; flat: %s)" % planted)
    base = None
    rows = []
    for f in range(1, LOOP + 1, 15):
        w.set_bases(rig, Lp[f - 1])
        pen = arm_pen(rig, other=False)
        hp = (w.hand_pen(CTX["body"], w.skirt_tree(w.skinned_skirt_pts(CTX["skirt"]), CTX["skirt"]), CTX["hverts"])
              if CTX["sx"] == "f" else {"Left": 0.0, "Right": 0.0})
        rows.append((f, pen["Left"][0], pen["Right"][0], hp["Left"] - w.HAND_GAP, hp["Right"] - w.HAND_GAP))
    print("  loop, arms into the trunk (mm, + gap %.0f) L/R and fingers into the skirt L/R: %s" % (
        GAP * 1000, " ".join("%d:%.0f/%.0f|%.0f/%.0f" % (r[0], r[1] * 1000, r[2] * 1000, r[3] * 1000, r[4] * 1000)
                             for r in rows)))
    for lab, seq, step in (("In", In, 2), ("Out", Out, 2)):
        rr_ = []
        for f in range(1, len(seq) + 1, step):
            w.set_bases(rig, seq[f - 1])
            pen = arm_pen(rig, other=False)
            rr_.append((pen["Left"][0], pen["Right"][0]))
        print("  %s, arms into the trunk deepest L %.1f R %.1f mm" % (lab, max(r[0] for r in rr_) * 1000,
                                                                       max(r[1] for r in rr_) * 1000))
    old = w.CYCLE
    w.CYCLE = len(Lp[::10])
    print("  legs (loop every 10th):", end=" ")
    w.leg_gap(rig, CTX["legs"], Lp[::10])
    w.CYCLE = old
    sn.motion_report(rig, {"In": In, "Loop": Lp, "Out": Out})


def seam_loop(rig, S, an, spec, Lp):
    """Frame LOOP + 1 posed from the live layer against frame 1 (the loop closes on itself)."""
    pose_d(rig, live(S, an, spec)(LOOP + 1), an)
    return sn.seam(sn.bases_of(rig), Lp[0])[0]


def key_take(rig, bases, name, loop=False):
    act = sn.key_clip(rig, bases, name, loop=loop)
    return act


def export(rig, acts, sx, name):
    """Rig + the three takes, facing +Z for Unity; reimported to check bones, takes and frames."""
    path = os.path.join(w.OUT, "AN_humano_%s_Idle_%s.fbx" % (sx, name))
    for a in list(bpy.data.actions):
        if a not in acts:
            bpy.data.actions.remove(a)
    rig.animation_data_create().action = acts[1]
    rig.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.context.scene.objects:
        o.select_set(o == rig)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, use_armature_deform_only=True,
        armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        use_custom_props=False, use_metadata=False)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    assert len(arms) == 1, arms
    acts2 = [(a.name, tuple(a.frame_range)) for a in bpy.data.actions]
    print("verify FBX:", path, "bones", len(arms[0].data.bones), "takes", acts2)
    assert len(acts2) == 3 and all(("AN_humano_%s_Idle_%s" % (sx, name)) in a[0] for a in acts2), acts2
    return path


# ------------------------------------------------------------------ video

PRE, HOLD = 8, 8
VIEWS = [("frente", -8), ("tres_cuartos", -45), ("perfil", -90)]


def video(rig, name, label, clips, back=False):
    """Frames f0001..: stand, In, the loop once, Out, stand; three views in a row (3/4 also kept alone for the
    sheet of all idles)."""
    import shutil
    tiles = os.path.join(w.OUT, "_video_" + name)
    tq = os.path.join(w.OUT, "_tq_" + name)
    for dd in (tiles, tq):
        shutil.rmtree(dd, ignore_errors=True)
        os.makedirs(dd)
    seq = ([(R["basis"], "de pie")] * PRE + [(b, "entra") for b in clips["In"]] +
           [(b, "reposo %d" % (i + 1)) for i, b in enumerate(clips["Loop"])] +
           [(b, "sale") for b in clips["Out"]] + [(R["basis"], "de pie")] * HOLD)
    views = VIEWS + ([("atras", -150)] if back else [])
    t0 = time.time()
    for n, (b, lab) in enumerate(seq, 1):
        w.set_bases(rig, b)
        row = []
        for vl, rz in views:
            path = os.path.join(tiles, "t_%s.png" % vl)
            sn.tile_at(rig, rz, "%s, %s" % (label, lab), path, V(0, 0, 0.88), 1.95)
            row.append(path)
        pg.stitch([row], os.path.join(tiles, "f%04d.png" % n))
        if lab.startswith("reposo"):
            import shutil as sh_
            sh_.copy(row[1], os.path.join(tq, "f%04d.png" % int(lab.split()[1])))
    print("video frames %d in %.0f s: %s" % (len(seq), time.time() - t0, os.path.abspath(tiles)))


def sheet(sx):
    """All idles of a sex side by side, 3/4, the loop (frames from each idle's _tq_ folder)."""
    import shutil
    names = [n for (s, n) in POSTURES if s == sx]
    out = os.path.join(ANIM, "reposo_" + sx, "_hoja")
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    src = [os.path.join(ANIM, "reposo_" + sx, "_tq_" + n) for n in names]
    for f in range(1, LOOP + 1):
        pg.stitch([[os.path.join(d, "f%04d.png" % f) for d in src]], os.path.join(out, "f%04d.png" % f))
    print("sheet frames in", os.path.abspath(out))


def make(rig, sx, name, args):
    p = POSTURES[(sx, name)]
    d, an, spec = p["fn"]()
    sn.SWIVEL_PREV.clear()
    S = clear_pose(rig, d, an, spec)
    S = fit_hips(rig, S, an, spec)
    at = live(S, an, spec)
    tin, n_in = in_keys(at(1), an, spec)      # lagged live terms are not 0 at frame 1: end on the loop's first pose
    # the loop first, the elbows searched fresh at the posture (as in the stills); then the In built backwards from
    # the loop's first frame, so it ends on the loop's elbow solution (built forward from the stand it ended on
    # another one: 156 deg seam, crossed arms)
    sn.SWIVEL_PREV.clear()
    Lp, _ = build(rig, at, LOOP, an, "Loop")
    Lp, _ = build(rig, at, LOOP, an, "Loop (again, from its own end)")
    pose_d(rig, at(LOOP + 1), an)             # frame LOOP + 1 from the live layer must give frame 1 back
    spec["closure"] = sn.seam(sn.bases_of(rig), Lp[0])[0]
    In, _ = build(rig, lambda f: tin.at(n_in + 1 - f), n_in, an, "In (built backwards)")
    In = In[::-1]
    Out = In[::-1]
    clips = dict(In=In, Loop=Lp, Out=Out)
    checks(rig, name, clips, S, an, spec)
    base = "AN_humano_%s_Idle_%s" % (sx, name)
    acts = [key_take(rig, In, base + "_In"), key_take(rig, Lp, base, loop=True), key_take(rig, Out, base + "_Out")]
    rig.animation_data.action = acts[1]
    bpy.context.scene.render.fps = FPS
    bpy.context.scene.frame_start, bpy.context.scene.frame_end = 1, LOOP + 1
    print("loop_check:", w.loop_check.run(object=rig.name, action=acts[1].name, frames=[1, LOOP + 1]))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(w.OUT, "reposo_%s_%s.blend" % (sx, name)), copy=True)
    rig.animation_data_clear()
    if "video" in args:
        video(rig, name, "%s (%s)" % (p["label"], "hombre" if sx == "m" else "mujer"), clips,
              back=spec.get("back", False))
    if "export" in args:
        export(rig, acts, sx, name)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sx = next(a for a in args if a in ("m", "f"))
    if "hoja" in args:
        sheet(sx)
        sys.exit(0)
    if "tira" in args:          # tira m|f Name [step] [first last]: contact sheet of the video frames, to look at
        nm = next(a for a in args if (sx, a) in POSTURES)
        nums = [int(a) for a in args if a.isdigit()]
        step = nums[0] if nums else 10
        src = os.path.join(ANIM, "reposo_" + sx, "_video_" + nm)
        fs = sorted(x for x in os.listdir(src) if x.startswith("f"))
        lo, hi = (nums[1], nums[2]) if len(nums) > 2 else (1, len(fs))
        pick = [os.path.join(src, "f%04d.png" % i) for i in range(lo, hi + 1, step)]
        per = 3 if len(pick) > 6 else 2
        pg.stitch([pick[i:i + per] for i in range(0, len(pick), per) if len(pick[i:i + per]) == per],
                  os.path.join(ANIM, "reposo_" + sx, "tira_%s.png" % nm))
        sys.exit(0)
    rig = setup(sx)
    names = [n for (s_, n) in POSTURES if s_ == sx and (n in args or "all" in args)]
    if "poses" not in args:
        for nm in names:
            make(rig, sx, nm, args)
            if "export" in args and nm != names[-1]:
                rig = setup(sx)
    if "medir" in args:
        medir(rig)
    if "poses" in args:
        stills(rig, sx, [a for a in args if (sx, a) in POSTURES], "cerca" in args)
