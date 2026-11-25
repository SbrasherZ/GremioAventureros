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

# the originals, kept on sn so importlib.reload (MCP sessions) does not wrap the wrappers
_fingers0 = sn.__dict__.setdefault("_orig_fingers", sn.fingers)
_swivel0 = sn.__dict__.setdefault("_orig_swivel", sn.swivel)
SWW = {"Left": 1.0, "Right": 1.0}
PREV_E = {}                           # last built frame's elbow side per arm (world, square to shoulder-hand)     # share of sn.swivel's elbow turn kept: 0 at the stand (FK arms exactly)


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
    return {b: P[b].matrix.copy() for b in ("Hips", "UpperChest", "Head")}


def stand_d(an):
    """The standing pose as a descriptor, hands in the anchors `an` = {"L": bone, "R": bone}."""
    d = dict(hip=(0, 0, 0), pr=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0), uc=(0, 0, 0), nk=(0, 0, 0), hd=(0, 0, 0))
    for s, sd, _ in SD:
        M = STAND["M"][an[s]]
        Mi, M3i = M.inverted(), M.to_3x3().inverted()
        d.update({"sh_" + s: (0, 0, 0), "fo_" + s: (0, 0, 0), "fp_" + s: (0.0,), "fy_" + s: (0.0,),
                  "kp_" + s: (0.0,), "hl_" + s: tuple(Mi @ R[sd]["palm"]),
                  "hr_" + s: deg_eul(M3i @ eul(R[sd]["ho"])), "he_" + s: tuple(M3i @ R[sd]["elbow"]),
                  "cu_" + s: (1.0,), "sw_" + s: (0.0,), "fx_" + s: (0.0,) * 5})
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


FINGERS5 = ("Thumb", "Index", "Middle", "Ring", "Little")


def finger_fix(rig, sd, angs):
    """Extra curl per finger (deg, + toward the palm), shared 1 / 0.6 / 0.3 by its three joints, in the T-pose about
    the finger's own hinge (as sn.fingers curls): a hand resting on the body takes the surface's shape."""
    P = rig.pose.bones
    n = Vector((0, 0, -1))
    for fg, a in zip(FINGERS5, angs):
        if abs(a) < 1e-3:
            continue
        b = [P[sd + fg + j] for j in w.JOINTS]
        axis = (b[2].head - b[0].head).normalized().cross(n).normalized()
        for pb, share in zip(b, (1.0, 0.6, 0.3)):
            w.about(pb, pb.head.copy(), Matrix.Rotation(math.radians(a * share), 3, axis))


def pose_d(rig, d, an):
    """Pose one frame; returns (arm miss, leg miss) in m."""
    P = rig.pose.bones
    pg.reset_pose(rig)
    for s, sd, _ in SD:
        fingers(rig, sd, d["cu_" + s][0])
        if "fx_" + s in d:
            finger_fix(rig, sd, d["fx_" + s])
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
        # in the air (In / Out) the hand is turned on its forearm by interpolated wrist angles (sn's `rel`):
        # turned in the anchor frame the forearm went round through +-180 of supination (156 deg in a frame)
        rel = (d["ra_" + s][0], d["aa_" + s], 0.0) if "ra_" + s in d and d["ra_" + s][0] > 1e-4 else None
        pole = (M.to_3x3() @ Vector(d["he_" + s])).normalized()
        if rel and sd in PREV_E:
            # in the air the elbow keeps last frame's side: the pole going from "back" (stand) to "out" passed
            # near the shoulder-hand line and the elbow flipped sides in a frame (70-90 deg, crossed / behind)
            pole = pole + 2.0 * rel[0] * PREV_E[sd]
        target = M @ Vector(d["hl_" + s])
        am = max(am, sn.solve_arm(rig, sd, target, M.to_3x3() @ eul(d["hr_" + s]), pole, soft=False, rel=rel))
        fk = d["fk_" + s][0] if "fk_" + s in d else 0.0
        if fk > 1e-4:
            # near the stand the arm is the captured FK arm, eased into the IK one by bone rotations: the IK arm
            # differs from it by the elbow swivel (30 deg), and taking that swivel in part made the arm jump 50
            # deg in a frame whenever the IK's elbow solution changed side
            for b in ("UpperArm", "LowerArm", "Hand"):
                pb = P[sd + b]
                q0, q1 = pb.matrix_basis.to_quaternion(), R["basis"][sd + b].to_quaternion()
                if q0.dot(q1) < 0:
                    q1.negate()
                pb.matrix_basis = q0.slerp(q1, fk).to_matrix().to_4x4()
            bpy.context.view_layer.update()
        if sn.TRACKING[0]:
            S0 = P[sd + "UpperArm"].head
            t = (P[sd + "Hand"].head - S0).normalized()
            e = P[sd + "LowerArm"].head - S0
            PREV_E[sd] = (e - t * e.dot(t)).normalized()
    return am, lm


# ------------------------------------------------------------------ the postures
# Rest-world terms: the character faces -Y, left is +X. Landmarks (male / female, standing): hips head z 1.03 /
# 1.01, shoulders x +-0.15 / +-0.12 at z 1.43 / 1.40, palms hanging at x +-0.29 / +-0.27, z 0.92; waist (trunk with
# armour) half width 0.23 at z 1.20 (m) / 0.19 at z 1.05 (f); chest front y -0.11 (m) / -0.13 at z 1.25 (f).

POSTURES = {}
# female left hand resting open on the waist, above the belt (palm, fingers, palm normal, curl), set looking at it
# in the author's Blender: palm on the skin (-0.3 mm), fingertips 1-8 mm off, fingers over the belt. v1 (curl 0.7,
# 1.5 cm lower, pushed out by the clearance as the fingers met the belt) floated in the air ("no al aire")
# v3 (author: "toda la palma... queda en el aire"): fingers forward along the waist, above the belt (pointing down
# they bridged over the belt and the palm stood 2-3 cm off); conform() and fit_rest() then lay it on the body
# on the front of the waist, between belt (top z 1.04) and breastplate (from z 1.16), fingers to the navel: the old
# hand on the side (0.195, 0.02, 1.08) rested on the belt, and on the base body it floated 2-3 cm (author 2026-11-24)
WAIST = ((0.10, -0.045, 1.125), (-0.55, -0.6, -0.35), (-0.7, 0.7, 0.0), 0.3)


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
    # biceps. 2026-11-24, on the base body: crossed over the breastplate they floated 6-8 cm off the chest; now
    # 3.5-4 cm nearer and cleared skin to skin (rest_on)
    hand(d, "L", an, (-0.10, -0.115, 1.215), (-1, 0.25, 0), (0, 1, 0.2), (0.6, 0, -1), 1.1)
    hand(d, "R", an, (0.10, -0.15, 1.26), (1, 0.3, -0.1), (0, 1, -0.3), (-0.6, 0, -1), 1.2)
    return d, an, dict(steps="L", clear=dict(L=(0, -1, 0), R=(0, -1, 0.15)), rest_on="skin", shift=1.0,
                       gesture=(115, 50, {"hd": (-3.0, 4.0, 0), "uc": (-1.5, 0, 0)}),
                       # half the way forward it took round the breastplate: on the skin the forearms reached
                       # out with hands hanging (looked like a zombie, In and Out)
                       via=dict(L=(0.55, (0.02, -0.07, 0.03)), R=(0.6, (-0.02, -0.085, 0.05))))


@posture("m", "Jarras", "manos en la cadera")
def m_jarras():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(fo_L=(0.09, 0, 0), fo_R=(-0.09, 0, 0), fy_L=(10.0,), fy_R=(10.0,), hip=(0, 0, -0.012),
             uc=(-4.0, 0, 0), hd=(-3.0, 0, 0))
    for s, sd, sgn in SD:
        d["sh_" + s] = (0, 0, sgn * 3.0)
        # open hand resting on the hip, on the skin (2026-11-24, base body: on the breastplate's side, x 0.265, it
        # floated 5 cm off the bare waist; earlier the half fist 3.5 cm out floated even on the armour)
        hand(d, s, an, (sgn * 0.175, 0.01, 1.08), (-sgn * 0.05, -0.75, -1), (-sgn, 0, -0.15), (sgn, 0.2, 0), 0.55)
    return d, an, dict(steps="LR", shift=1.0, rest="LR", rest_on="skin",
                       gesture=(100, 50, {"uc": (-2.5, 0, 0), "sh_L": (0, -1.5, 1.5), "sh_R": (0, 1.5, -1.5),
                                          "hd": (-2.0, 0, 0)}),
                       via=dict(L=(0.5, (0.08, 0.02, 0.02)), R=(0.5, (-0.08, 0.02, 0.02))))


@posture("m", "Descanso", "en descanso")
def m_descanso():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(fo_L=(0.08, 0, 0), fo_R=(-0.08, 0, 0), fy_L=(8.0,), fy_R=(8.0,), hip=(0, 0, -0.01),
             uc=(-3.0, 0, 0), hd=(-3.0, 0, 0))
    for s, sd, sgn in SD:
        d["sh_" + s] = (0, 0, sgn * 2.0)
    # parade rest: hands behind the back, palms out, the right hand in the left. The bodyguard version (hands held
    # in front, low) does not fit this armour: the arms went 38 mm into the breastplate and the hands barely met.
    # Author 2026-11-24 on the base body, "este está todo deforme", then "mira el brazo cómo se dobla mal": the
    # hands cleared the breastplate 10 cm behind the back (shoulders pulled back), and the left hand reached over
    # to the right fist palm-in: its elbow at the spine, the upper arm across the back, forearm turned 82 deg.
    # Now both hands at the middle, palms out, mirrored, on the skin (postures are set on the base body)
    hand(d, "L", an, (0.015, 0.17, 0.99), (-0.6, 0.0, -0.8), (0, 1, 0), (1, 0.6, -0.3), 1.0)
    hand(d, "R", an, (-0.015, 0.185, 1.0), (0.6, 0.0, -0.8), (0, 1, 0), (-1, 0.6, -0.3), 1.3)
    return d, an, dict(steps="LR", touch="RL", touch_on="skin", shift=1.0, back=True,
                       gesture=(110, 48, {"uc": (-2.0, 0, 0), "hd": (-2.5, 0, 0), "sh_L": (0, 0, 1.5),
                                          "sh_R": (0, 0, -1.5)}),
                       via=dict(L=(0.5, (0.08, 0.06, 0)), R=(0.5, (-0.08, 0.06, 0))))


@posture("m", "Pensativo", "pensativo")
def m_pensativo():
    an = dict(L="UpperChest", R="Head")
    d = stand_d(an)
    d.update(hip=(0.03, 0, -0.008), pr=(0, -4.0, 2.0), sp=(0, 3.0, -1.0), hd=(5.0, 4.0, 6.0),
             fo_R=(-0.02, -0.06, 0), fy_R=(12.0,), fp_R=(4.0,), fy_L=(6.0,))
    # left forearm across the waist holds the right elbow; the right hand at the chin
    # set looking at it (MCP): the elbows sit in front of the breastplate (short VRoid arms: the right elbow high,
    # the left hand under it, palm half up); first try put both elbows 38 mm into the trunk. 2026-11-24 (author: "le
    # queda espacio y está en el aire"): the fist was 44 mm off the chin; now on it (touch, anchored to the head)
    hand(d, "L", an, (-0.085, -0.225, 1.245), (-1, 0, -0.2), (0, 0.8, 0.6), (1, -0.7, -0.4), 1.1)
    hand(d, "R", an, (-0.025, -0.15, 1.50), (0.05, 0.25, 1), (0, 1, -0.1), (-0.2, -1, -0.6), 1.4)
    return d, an, dict(steps="R", clear=dict(L=(0, -1, 0)), touch="R", shift=1.0, gaze_k=0.35,
                       look=(70, 30, 6.0, 2.0),
                       gesture=(115, 50, {"hd": (2.0, -2.0, -4.0)}),
                       via=dict(L=(0.5, (0, -0.08, 0)), R=(0.5, (0, -0.10, -0.05))))


@posture("m", "Nuca", "mano en la nuca")
def m_nuca():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    d.update(hip=(-0.03, 0, -0.008), pr=(0, 4.0, -2.0), sp=(0, -3.0, 1.0), hd=(-3.0, -3.0, -4.0),
             fo_L=(0.03, -0.06, 0), fy_L=(14.0,), fp_L=(4.0,), fy_R=(6.0,))
    # the left hand behind the head, elbow up and out; the right arm hangs loose
    hand(d, "L", an, (0.03, 0.13, 1.57), (-1, 0, 0.3), (0, -1, 0), (0.8, -0.6, 1.0), 1.0)   # elbow up, at head height
    hand(d, "R", an, (-0.30, 0.02, 0.935), (-0.12, -0.1, -1), (1, 0.25, 0), (-0.2, 1, 0), 1.0, 0.0)
    return d, an, dict(steps="L", clear=dict(L=(0, 1, 0.3)), hands_only=True, shift=-1.0, free="R",
                       gesture=(105, 50, {"hd": (-3.0, 0, 3.0), "uc": (-1.5, 0, 0)}),
                       via=dict(L=(0.5, (0.12, -0.08, 0))))


@posture("m", "Guardia", "guardia suelta")
def m_guardia():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    # left foot forward, right back and out, knees soft; trunk turned right, chest back toward the front;
    # loose fists up, the left one ahead
    d.update(fo_L=(0.02, -0.14, 0), fo_R=(-0.06, 0.10, 0), fy_L=(-4.0,), fy_R=(28.0,), fp_R=(8.0,),
             hip=(0.0, 0.0, -0.035), pr=(4.0, 0, -18.0), sp=(2.0, 0, 8.0), ch=(0, 0, 4.0), hd=(-4.0, 0, 6.0))
    # set looking at it (MCP): palms in (they faced out: supination 110), fists at chin height, elbows down
    hand(d, "L", an, (0.10, -0.30, 1.46), (0.1, -0.6, 1), (-1, 0, 0), (0.6, 0, -1), 1.8)
    hand(d, "R", an, (-0.09, -0.19, 1.47), (-0.1, -0.6, 1), (1, 0, 0), (-0.6, 0, -1), 1.8)
    return d, an, dict(steps="LR", shift=1.0, bounce=0.008, gaze_k=0.4,
                       gesture=(110, 40, {"hl_L": (0, 0, -0.03), "hd": (2.0, 0, 0)}),
                       via=dict(L=(0.5, (0.05, -0.05, 0)), R=(0.5, (-0.05, -0.05, 0))))


@posture("f", "Dama", "manos al frente")
def f_dama():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(fo_R=(-0.03, -0.07, 0), fy_R=(14.0,), fy_L=(4.0,), kp_L=(-3.0,), kp_R=(-3.0,), hd=(3.0, 2.0, 0),
             uc=(-1.0, 0, 0))
    d.update(sh_L=(0, 0, -4.0), sh_R=(0, 0, 4.0))       # shoulders a little forward: the hands meet in front
    # elbows held out by the pole (the full swivel brought them in front of the belly to ease the wrists)
    # author 2026-11-24 on the base body ("se ve deforme el brazo, no entiendo qué pose es así"): the hands, set to
    # clear the breastplate, held nothing 10 cm off the belly; now laid on the body low in front (touch). With the
    # long skirt the fingers go 3 cm into its front flaps (Unity's Cloth has to push them)
    hand(d, "L", an, (0.015, -0.11, 0.955), (-0.45, -0.1, -0.9), (0, 1, 0.15), (1, 0.15, -0.3), 0.9, 0.3)
    hand(d, "R", an, (-0.02, -0.13, 0.965), (0.45, -0.1, -0.9), (0, 1, 0.15), (-1, 0.15, -0.3), 0.9, 0.3)
    return d, an, dict(steps="R", shift=1.0, touch="LR", touch_on="trunk",
                       gesture=(112, 48, {"hd": (2.0, 5.0, 0), "cu_L": 0.2, "cu_R": 0.2}))


@posture("f", "Cadera", "mano en la cadera")
def f_cadera():
    an = dict(L="Hips", R="UpperChest")
    d = stand_d(an)
    d.update(hip=(0.045, 0.0, -0.012), pr=(0, -6.0, 4.0), sp=(0, 4.0, -2.0), ch=(0, 2.0, -1.0), hd=(1.0, 3.0, 2.0),
             fo_R=(-0.04, -0.08, 0), fy_R=(16.0,), fp_R=(6.0,), fy_L=(6.0,))
    hand(d, "L", an, WAIST[0], WAIST[1], WAIST[2], (1, 0.5, 0), WAIST[3])
    hand(d, "R", an, (-0.28, 0.0, 0.93), (-0.1, -0.2, -1), (1, 0.4, 0), (-0.2, 1, 0), 1.0, 0.0)
    return d, an, dict(steps="R", shift=1.0, free="R", rest="L",
                       gesture=(100, 54, {"hip": (0.008, 0, 0), "pr": (0, -1.5, 0), "hd": (0, 4.0, 0)}),
                       via=dict(L=(0.5, (0.05, 0.02, 0))))


@posture("f", "Cruzada", "brazos cruzados")
def f_cruzada():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    d.update(hip=(-0.035, 0.0, -0.01), pr=(0, 5.0, -3.0), sp=(0, -3.0, 1.5), hd=(2.0, -4.0, -3.0),
             fo_L=(0.03, -0.06, 0), fy_L=(14.0,), fp_L=(5.0,), fy_R=(5.0,))
    # 2026-11-24, on the base body: crossed over the breastplate the forearms floated 5 cm off the belly; now
    # nearer and cleared skin to skin (rest_on), under the bust
    # author 2026-11-24 ("no bajes los brazos... los dos pechos tienen que subir"): the forearms lift the big bust
    # (BodyJiggle colliders): left arm 3 cm up, right hand 1.5 cm down, right elbow raised, so both breasts rise
    # alike (v9 at most: 28 / 29.5 mm of push, under the 35 mm cap; preview cruzada_busto_video.py)
    hand(d, "L", an, (-0.08, -0.11, 1.19), (-1, 0.35, 0), (0, 1, 0.2), (0.6, 0, -1), 1.0)
    hand(d, "R", an, (0.09, -0.14, 1.17), (1, 0.4, -0.1), (0, 1, -0.3), (-0.6, 0, -0.22), 1.0)
    return d, an, dict(steps="L", clear=dict(L=(0, -1, 0), R=(0, -1, 0.15)), rest_on="skin", shift=-1.0,
                       gesture=(110, 50, {"hd": (0, 5.0, 3.0), "cu_R": 0.3}),
                       via=dict(L=(0.5, (0, -0.07, 0.03)), R=(0.55, (0, -0.09, 0.05))))


@posture("f", "Espalda", "manos atrás")
def f_espalda():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(sp=(3.0, 0, 0), uc=(-5.0, 0, 0), hd=(2.0, 5.0, 0), kp_L=(-5.0,), kp_R=(-5.0,),
             fo_R=(-0.005, -0.12, 0), fp_R=(22.0,), fy_R=(4.0,), hip=(0.01, 0.0, -0.004))
    # author 2026-11-24: "un brazo está más torcido que el otro hacia atrás": hands mirrored but for 1.5 cm of depth
    # (one over the other; they were 2.5 cm and 5 mm apart) and laid on the body (touch); elbows within 6 mm of
    # symmetric (the video's front view is 8 deg off)
    hand(d, "L", an, (0.02, 0.17, 1.0), (-0.6, 0.0, -0.8), (0, 1, 0), (1, 0.6, -0.3), 0.9)
    hand(d, "R", an, (-0.02, 0.185, 1.0), (0.6, 0.0, -0.8), (0, 1, 0), (-1, 0.6, -0.3), 0.9)
    return d, an, dict(steps="R", touch="LR", touch_on="trunk", shift=1.0, back=True,
                       gesture=(108, 56, {"sp": (3.0, 0, 0), "hd": (-2.0, -4.0, 0), "fp_R": 6.0}),
                       via=dict(L=(0.5, (0.06, 0.06, 0)), R=(0.5, (-0.06, 0.06, 0))))


@posture("f", "Jarras", "manos en las caderas")
def f_jarras():
    an = dict(L="Hips", R="Hips")
    d = stand_d(an)
    d.update(fo_R=(-0.04, -0.02, 0), fy_R=(12.0,), fy_L=(8.0,), hip=(-0.01, 0, -0.006), pr=(0, 2.0, -2.0),
             uc=(-4.0, 0, 0), hd=(-2.0, -3.0, 0))
    for s, sd, sgn in SD:
        d["sh_" + s] = (0, 0, sgn * 3.0)
        hand(d, s, an, (sgn * WAIST[0][0], WAIST[0][1], WAIST[0][2]), (sgn * WAIST[1][0], WAIST[1][1], WAIST[1][2]),
             (sgn * WAIST[2][0], WAIST[2][1], WAIST[2][2]), (sgn, 0.5, 0), WAIST[3])
    return d, an, dict(steps="R", shift=-1.0, rest="LR",
                       gesture=(100, 50, {"uc": (-2.0, 0, 0), "hd": (0, 4.0, 0), "hip": (-0.006, 0, 0)}),
                       via=dict(L=(0.5, (0.06, 0.02, 0)), R=(0.5, (-0.06, 0.02, 0))))


@posture("f", "Coqueta", "coqueta")
def f_coqueta():
    an = dict(L="Hips", R="Head")
    d = stand_d(an)
    # ankles crossed: the right foot in front of the left, on its toe; index finger on the chin, left on the hip
    d.update(hip=(0.03, 0, -0.01), pr=(0, -5.0, 4.0), sp=(0, 3.0, -2.0), hd=(2.0, -6.0, 4.0),
             fo_R=(0.05, -0.095, 0), fp_R=(18.0,), fy_R=(-8.0,), kp_R=(-6.0,), fy_L=(8.0,))
    hand(d, "L", an, WAIST[0], WAIST[1], WAIST[2], (1, 0.5, 0), WAIST[3])
    # set looking at it (MCP): the hand was 5 cm under the chin (z 1.44, chin 1.49) and the clearance pushed it 7 cm
    # off the breastplate; now the wrist forward (bracer 3.5 mm on the breastplate's top edge) and touch() lays it on
    hand(d, "R", an, (-0.06, -0.11, 1.455), (0.3, 0.45, 1), (1, 0.4, 0.2), (-0.4, -1, -0.4), 1.0)
    return d, an, dict(steps="R", touch="R", rest="L", shift=1.0, gaze_k=0.35,
                       look=(60, 30, -8.0, 2.0),
                       gesture=(108, 46, {"hd": (0, -3.0, 0), "hip": (0.006, 0, 0)}),
                       via=dict(L=(0.5, (0.05, 0.02, 0)), R=(0.5, (0, -0.10, -0.05))))


@posture("f", "Timida", "tímida")
def f_timida():
    an = dict(L="UpperChest", R="UpperChest")
    d = stand_d(an)
    # toes in, knees together, shoulders up and forward, head down; hands held together in front of the chest
    d.update(fy_L=(-12.0,), fy_R=(-12.0,), kp_L=(-8.0,), kp_R=(-8.0,), hd=(9.0, 3.0, 0), nk=(4.0, 0, 0),
             uc=(2.0, 0, 0), hip=(0, 0.005, -0.006))
    for s, sd, sgn in SD:
        d["sh_" + s] = (0, -sgn * 3.0, -sgn * 5.0)
    # set looking at it (MCP): hands held low in front, elbows forward and close (at chest height the elbows
    # went behind the back and the wrists bent 86 deg)
    # author 2026-11-24 on the base body: the hands floated 10 cm off the belly (they cleared the breastplate); now
    # held against the belly between belt (top z 1.04) and breastplate (from 1.16), touch() lays them on
    hand(d, "L", an, (0.015, -0.13, 1.09), (-0.4, -0.3, -0.8), (-0.3, 1, 0), (0.5, -1, -0.6), 1.3, 0.2)
    hand(d, "R", an, (-0.015, -0.15, 1.095), (0.4, -0.3, -0.8), (0.3, 1, 0), (-0.5, -1, -0.6), 1.3, 0.2)
    return d, an, dict(steps="", touch="LR", touch_on="trunk", hands_only=True, shift=1.0,
                       gaze_k=0.6, look=(64, 22, 9.0, -6.0),
                       gesture=(112, 44, {"hd": (-5.0, 0, 0), "cu_L": 0.25, "cu_R": 0.25}),
                       via=dict(L=(0.5, (0, -0.08, -0.05)), R=(0.5, (0, -0.08, -0.05))))


@posture("f", "Pensativa", "pensativa")
def f_pensativa():
    an = dict(L="UpperChest", R="Head")
    d = stand_d(an)
    d.update(hip=(0.035, 0, -0.01), pr=(0, -5.0, 3.0), sp=(0, 3.5, -1.5), hd=(8.0, 5.0, 6.0),
             fo_R=(-0.03, -0.07, 0), fy_R=(14.0,), fp_R=(5.0,), fy_L=(6.0,))
    # set looking at it (MCP), author 2026-11-24 ("le queda espacio y está en el aire"): the hand was 15 cm in front
    # of the chin; brought in with the elbow under it, the forearm went into the bust and breastplate (31-38 mm).
    # Now as in Coqueta: index on the chin (touch), wrist forward, elbow out; the left hand holds the right elbow
    hand(d, "R", an, (-0.04, -0.11, 1.455), (0.3, 0.45, 1), (1, 0.4, 0.2), (-0.4, -1, -0.4), 1.2)
    hand(d, "L", an, (-0.168, -0.154, 1.219), (-1, 0.1, -0.1), (0, 0.6, 0.8), (1, -0.4, -0.6), 1.2)
    return d, an, dict(steps="R", clear=dict(L=(0, -1, 0)), touch="R", shift=1.0, gaze_k=0.35,
                       look=(70, 30, 6.0, 2.0),
                       gesture=(115, 50, {"hd": (2.0, -2.0, -4.0)}),
                       via=dict(L=(0.5, (0, -0.07, 0)), R=(0.5, (0, -0.09, -0.05))))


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


REST_GAP = 0.001      # a resting palm and fingertips sit this far off the surface (m)


def surface_gaps(sd):
    """Signed distance (m, - = inside) of the palm and of each finger's two outer bones to the trunk and its armour
    (skin on trunk bones, breastplate, belt, trousers), with the nearest point's normal for the palm."""
    from mathutils.bvhtree import BVHTree
    body = CTX["body"]
    if "dom" not in CTX:
        CTX["dom"] = rr._dominant(body)
    dom = CTX["dom"]
    trees = []
    for o, fs in CTX["trunk"]:
        pts, polys = rr._evaluated(o)
        trees.append(BVHTree.FromPolygons(pts, polys if fs is None else [polys[i] for i in fs]))
    co = rr._evaluated(body)[0]

    def gap(names):
        best, nb = 1.0, None
        for i, n in enumerate(dom):
            if n in names:
                for t in trees:
                    loc, nrm, _, _ = t.find_nearest(co[i], 0.1)
                    if loc is not None:
                        g = (co[i] - loc).dot(nrm)
                        if g < best:
                            best, nb = g, nrm
        return best, nb
    out = {"palm": gap({sd + "Hand"})}
    for fg in FINGERS5:
        out[fg] = gap({sd + fg + "Intermediate", sd + fg + "Distal"})[0]
    return out


def surface_at(p, rad=0.05):
    """Surface under world point p: the nearest point of the trunk and its armour, and a smoothed outward normal:
    the mean of the normals found around p (a 5 x 5 grid, `rad` wide) that face away from the body's axis. The
    normal of the single nearest point was a plate edge on the gothic breastplate and turned the palm up."""
    from mathutils.bvhtree import BVHTree
    trees = []
    for o, fs in CTX["trunk"]:
        pts, polys = rr._evaluated(o)
        trees.append(BVHTree.FromPolygons(pts, polys if fs is None else [polys[i] for i in fs]))

    def near(q):
        best = None
        for t in trees:
            loc, nrm, _, dist = t.find_nearest(q, 0.2)
            if loc is not None and (best is None or dist < best[2]):
                best = (loc, nrm, dist)
        return best
    hh = CTX["rig"].pose.bones["Hips"].head
    radial = Vector((p.x - hh.x, p.y - hh.y, 0.0)).normalized()
    up = Vector((0, 0, 1))
    side = radial.cross(up).normalized()
    acc = Vector()
    for a in (-1, -0.5, 0, 0.5, 1):
        for b in (-1, -0.5, 0, 0.5, 1):
            r = near(p + side * a * rad + up * b * rad)
            if r and r[1].dot(radial) > 0.3:
                acc += r[1]
    base = near(p)
    nrm = acc.normalized() if acc.length > 1e-6 else radial
    return base[0], nrm, base[2]


def mirror_hand(d, an, src, dst):
    """Hand channels of side `src` mirrored onto `dst` (the anchors are left-right symmetric at the stand): a
    symmetric posture rests both hands alike (the breastplate is not quite symmetric and the search drifted apart)."""
    d = dict(d)
    S = Matrix.Diagonal((-1.0, 1.0, 1.0))
    Ms, Md = STAND["M"][an[src]], STAND["M"][an[dst]]
    p = Ms @ Vector(d["hl_" + src])
    d["hl_" + dst] = tuple(Md.inverted() @ Vector((-p.x, p.y, p.z)))
    Rw = Ms.to_3x3() @ eul(d["hr_" + src]) @ Ms.to_3x3().inverted()       # local turn in rest-world terms
    d["hr_" + dst] = deg_eul(Md.to_3x3().inverted() @ (S @ Rw @ S) @ Md.to_3x3())
    e = Ms.to_3x3() @ Vector(d["he_" + src])
    d["he_" + dst] = tuple(Md.to_3x3().inverted() @ Vector((-e.x, e.y, e.z)))
    for c in ("cu_", "sw_", "fx_"):
        d[c + dst] = d[c + src]
    return d


def inner_verts(sd):
    """Body vertices of the palm side of a hand and of its fingers (in the T-pose rest, palms down: below the
    hand bone's height), by dominant bone: what has to lie on the body when the hand rests."""
    key = "inner_" + sd
    if key not in CTX:
        body = CTX["body"]
        if "dom" not in CTX:
            CTX["dom"] = rr._dominant(body)
        dom = CTX["dom"]
        z0 = body.parent.data.bones[sd + "Hand"].head_local.z if body.parent else 0.0
        palm, fing = [], []
        for i, n in enumerate(dom):
            if not n or not n.startswith(sd):
                continue
            co = body.data.vertices[i].co
            if n == sd + "Hand" and co.z < z0 - 0.004:
                palm.append(i)
            elif n[len(sd):].startswith(FINGERS5) and not n.endswith("Proximal") and co.z < z0 - 0.002:
                fing.append(i)
        CTX[key] = (palm, fing)
    return CTX[key]


def fit_rest(rig, d, an, s, rounds=3):
    """Lay the whole palm and the inner fingers on the body. Author 2026-11-24: "queda sobre la cintura una parte de
    la mano, pero no toda... toda la palma excepto el antebrazo queda en el aire" (the nearest point touched, the rest
    floated). Coordinate descent over: offset along the surface normal, palm tilt about two tangent axes (about the
    palm centre), curl of the four fingers, thumb curl; cost = mean square gap of the palm side (fingers 0.6) plus a
    heavy price for going more than 1 mm in."""
    from mathutils.bvhtree import BVHTree
    d = dict(d)
    sd = "Left" if s == "L" else "Right"
    P = rig.pose.bones
    body = CTX["body"]
    trees = []
    pose_d(rig, d, an)
    for o, fs in CTX["trunk"]:
        if o is body:                                   # the skin's trunk faces only (no hand faces)
            pts, polys = rr._evaluated(o)
            trees.append(BVHTree.FromPolygons(pts, [polys[i] for i in fs]))
        else:
            pts, polys = rr._evaluated(o)
            trees.append(BVHTree.FromPolygons(pts, polys))
    palm_i, fing_i = inner_verts(sd)
    hb = P[sd + "Hand"]
    pc = hb.head + sn.dev(hb) @ R[sd]["palm_off"]
    _, nrm, _ = surface_at(pc)
    t1 = nrm.orthogonal().normalized()
    t2 = nrm.cross(t1).normalized()
    base = dict(d)
    Mc3i = P[an[s]].matrix.to_3x3().inverted()
    Rb = P[an[s]].matrix.to_3x3() @ eul(base["hr_" + s])
    fx0 = list(base["fx_" + s])

    def apply(x):
        off, a1, a2, cf, ct = x
        q = dict(base)
        q["hl_" + s] = tuple(Vector(base["hl_" + s]) + Mc3i @ (-nrm * off))
        Rw = Matrix.Rotation(math.radians(a1), 3, t1) @ Matrix.Rotation(math.radians(a2), 3, t2) @ Rb
        q["hr_" + s] = deg_eul(Mc3i @ Rw)
        q["fx_" + s] = (fx0[0] + ct,) + tuple(fx0[k] + cf for k in range(1, 5))
        return q

    def cost(x):
        q = apply(x)
        pose_d(rig, q, an)
        co = rr._evaluated(body)[0]
        tot, n = 0.0, 0
        for idx, wgt in ((palm_i, 1.0), (fing_i, 0.6)):
            for i in idx[::2]:
                best = None
                for t in trees:
                    loc, nn, _, dist = t.find_nearest(co[i], 0.08)
                    if loc is not None and (best is None or dist < best[1]):
                        best = ((co[i] - loc).dot(nn), dist)
                g = best[0] if best else 0.08
                tot += wgt * (max(g - REST_GAP, 0.0) ** 2 + 40.0 * min(g + 0.001, 0.0) ** 2)
                n += 1
        return tot / max(n, 1)
    x = [0.0, 0.0, 0.0, 0.0, 0.0]
    steps = [0.004, 8.0, 8.0, 10.0, 10.0]
    lims = [(-0.01, 0.06), (-45, 45), (-45, 45), (-15, 30), (-15, 30)]
    c0 = best = cost(x)
    for r in range(rounds):
        for k in range(5):
            for sign in (1, -1):
                while True:
                    y = list(x)
                    y[k] = min(max(y[k] + sign * steps[k], lims[k][0]), lims[k][1])
                    if y[k] == x[k]:
                        break
                    cy = cost(y)
                    if cy < best:
                        x, best = y, cy
                    else:
                        break
        steps = [v * 0.5 for v in steps]
    q = apply(x)
    pose_d(rig, q, an)
    co = rr._evaluated(body)[0]

    def stats(idx):
        gs = []
        for i in idx:
            g = min((((co[i] - loc).dot(nn), dist) for t in trees for loc, nn, _, dist in [t.find_nearest(co[i], 0.08)]
                     if loc is not None), key=lambda v: v[1], default=(0.08, 0))[0]
            gs.append(g * 1000)
        gs.sort()
        return "median %.1f, 90 %% under %.1f, deepest %.1f mm" % (gs[len(gs) // 2], gs[int(len(gs) * 0.9)], gs[0])
    print("  fit_rest %s: offset %.1f mm, tilt %.0f / %.0f deg, curl %.0f, thumb %.0f; cost %.2e -> %.2e; palm %s; "
          "fingers %s" % (sd, x[0] * 1000, x[1], x[2], x[3], x[4], c0, best, stats(palm_i), stats(fing_i)))
    return q


def seat_palm(rig, d, an, s):
    """Move a hand along the surface normal until its palm sits REST_GAP off (no turn): the mirrored hand of a
    posture that is not quite symmetric (weight on one leg) sat 7 mm off."""
    d = dict(d)
    sd = "Left" if s == "L" else "Right"
    for _ in range(4):
        pose_d(rig, d, an)
        g, nrm = surface_gaps(sd)["palm"]
        if nrm is None or abs(g - REST_GAP) < 0.0005:
            break
        d["hl_" + s] = tuple(Vector(d["hl_" + s]) + rig.pose.bones[an[s]].matrix.to_3x3().inverted() @ (-nrm * (g - REST_GAP)))
    return d


TOUCH_GAP = 0.001     # a finger on the face sits this far off the skin (m)


def touch(rig, d, an, s, on="face", rounds=6):
    """Bring hand `s` onto the face (author 2026-11-24: "apoyando la mano en el mentón o los dedos, le queda espacio
    y está en el aire"), or with on="trunk" onto the trunk and its armour (hands held in front floated 8-12 cm off the
    bare belly): moved straight at the surface until its nearest hand or finger point sits TOUCH_GAP off. A hand on
    the face is anchored to `Head` so the head's live motion carries it."""
    from mathutils.bvhtree import BVHTree
    d = dict(d)
    sd = "Left" if s == "L" else "Right"
    if "dom" not in CTX:
        CTX["dom"] = rr._dominant(CTX["body"])
    dom = CTX["dom"]
    hv = [i for i, n in enumerate(dom) if n and (n == sd + "Hand" or (n.startswith(sd) and n[len(sd):].startswith(FINGERS5)))]
    for r in range(rounds):
        pose_d(rig, d, an)
        pts, polys = rr._evaluated(CTX["body"])
        if on == "face":
            if "head_faces" not in CTX:
                CTX["head_faces"] = [k for k, pl in enumerate(polys) if all(dom[v] == "Head" for v in pl)]
            trees = [BVHTree.FromPolygons(pts, [polys[k] for k in CTX["head_faces"]])]
        else:
            # on="skin": the bare trunk only (author 2026-11-24: postures are set on the base body; heavy armour
            # will need the hand moved out in Unity)
            trees = [BVHTree.FromPolygons(*((p_, [pl[k] for k in fs]) if fs is not None else (p_, pl)))
                     for o, fs in CTX["trunk"] if on != "skin" or o is CTX["body"] for p_, pl in [rr._evaluated(o)]]
        near = []                       # per hand point the nearest surface of all (a far sheet's sign is noise)
        for i in hv:
            hits = [(dist, (pts[i] - loc).dot(nn), nn) for t in trees
                    for loc, nn, _, dist in [t.find_nearest(pts[i], 0.3)] if loc is not None]
            if hits:
                _, g_, n_ = min(hits, key=lambda v: v[0])
                near.append((g_, n_, i))
        g, nrm, i = min(near, key=lambda v: v[0])
        if abs(g - TOUCH_GAP) < 0.0005:
            break
        d["hl_" + s] = tuple(Vector(d["hl_" + s]) + rig.pose.bones[an[s]].matrix.to_3x3().inverted() @ (-nrm * (g - TOUCH_GAP)))
    pose_d(rig, d, an)
    print("  touch %s: %.1f mm from the %s (%s), %d rounds" % (sd, g * 1000, on, dom[i], r + 1))
    return d


def conform(rig, d, an, sides):
    """Rest each hand in `sides` on the body. Author 2026-11-24, on a hand on the hip that only looked placed: "se
    ve apoyada pero sigue en el aire". (1) The palm is turned flat to the surface under it (palm normal = minus the
    surface normal, the fingers' direction kept, projected on the surface), (2) moved along the normal until it sits
    REST_GAP off, (3) the four fingers curled together (one extra angle, fx_) until the nearest one touches, the thumb
    on its own. Finger by finger the search fanned them into a claw."""
    d = dict(d)
    P = rig.pose.bones
    for s in sides:
        sd = "Left" if s == "L" else "Right"
        for it in range(3):
            pose_d(rig, d, an)
            hb = P[sd + "Hand"]
            Dh = sn.dev(hb)
            palm = hb.head + Dh @ R[sd]["palm_off"]
            loc, nrm, _ = surface_at(palm)
            # the fingers' direction of the arriving pose, laid on the surface; where it points into the body (one
            # male hand curled into a fist) fixed: down and a little forward (fixed everywhere, fingers stood off 1-3 cm)
            f0 = (P[sd + "MiddleProximal"].head - hb.head).normalized()
            if abs(f0.dot(nrm)) > 0.6:
                f0 = Vector((0.0, -0.6, -1.0)).normalized()
            f = (f0 - nrm * f0.dot(nrm)).normalized()
            Mc = P[an[s]].matrix
            d["hr_" + s] = deg_eul(Mc.to_3x3().inverted() @ eul(sn.hand_eul(sd, f, -nrm)))
            pose_d(rig, d, an)
            g, nn = surface_gaps(sd)["palm"]
            if nn is not None:
                d["hl_" + s] = tuple(Vector(d["hl_" + s]) + Mc.to_3x3().inverted() @ (-nrm * (g - REST_GAP)))
        fx = list(d.get("fx_" + s, (0.0,) * 5))

        def worst(a, which):
            for k in which:
                fx[k] = a
            d["fx_" + s] = tuple(fx)
            pose_d(rig, d, an)
            gs = surface_gaps(sd)
            return min(gs[FINGERS5[k]] for k in which)
        for which in ((1, 2, 3, 4), (0,)):
            lo, hi = -8.0, 25.0                     # a natural range: beyond it the fingers became claws or fans
            glo, ghi = worst(lo, which), worst(hi, which)
            if (glo - REST_GAP) * (ghi - REST_GAP) > 0:
                a = lo if abs(glo - REST_GAP) < abs(ghi - REST_GAP) else hi
                worst(a if min(glo, ghi) >= -0.0005 else 0.0, which)
                continue
            for _ in range(8):
                mid = (lo + hi) / 2
                gm = worst(mid, which)
                if (glo - REST_GAP) * (gm - REST_GAP) <= 0:
                    hi, ghi = mid, gm
                else:
                    lo, glo = mid, gm
            worst((lo + hi) / 2, which)
        pose_d(rig, d, an)
        gs = surface_gaps(sd)
        print("  rest %s: palm %.1f mm; fingers %s mm; extra curl %s deg" % (
            sd, gs["palm"][0] * 1000, " ".join("%s %.1f" % (f_, gs[f_] * 1000) for f_ in FINGERS5),
            " ".join("%.0f" % a for a in d["fx_" + s])))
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
        # hand turns go by quaternion along their arc (shortest way): interpolated as euler components the
        # forearm spun ~330 deg about itself in the In (155 deg in one frame; the author: "robotic")
        self.q = {}
        for n, ks in self.ch.items():
            if n.startswith("hr_"):
                qs = [eul(v).to_quaternion() for _, v in ks]
                for i in range(1, len(qs)):
                    if qs[i].dot(qs[i - 1]) < 0:
                        qs[i].negate()
                cum = [0.0]
                for i in range(1, len(qs)):
                    cum.append(cum[-1] + qs[i - 1].rotation_difference(qs[i]).angle)
                self.q[n] = ([f for f, _ in ks], qs, cum)
            elif n.startswith("he_"):
                # elbow poles too, as directions along their arc: lerped componentwise the pole from "back" to
                # "out and down" passed along the hanging arm and the elbow flipped sides (50-90 deg in a frame)
                vs = [Vector(v).normalized() for _, v in ks]
                cum = [0.0]
                for i in range(1, len(vs)):
                    cum.append(cum[-1] + vs[i - 1].angle(vs[i], 0.0))
                self.q[n] = ([f for f, _ in ks], vs, cum)

    def at(self, t):
        out = {}
        for n, ks in self.ch.items():
            if n in self.q:
                fr, qs, cum = self.q[n]
                a = sn.flow(fr, cum, t)
                i = max(k for k in range(len(cum)) if cum[k] <= a + 1e-12) if len(cum) > 1 else 0
                i = min(i, len(qs) - 2) if len(qs) > 1 else 0
                if len(qs) == 1:
                    q = qs[0]
                else:
                    span = cum[i + 1] - cum[i]
                    q = qs[i].slerp(qs[i + 1], (a - cum[i]) / span if span > 1e-9 else 0.0)
                out[n] = tuple(q) if n.startswith("he_") else deg_eul(q.to_matrix())
                continue
            fr = [f for f, _ in ks]
            out[n] = tuple(sn.flow(fr, [v[i] for _, v in ks], t) for i in range(len(ks[0][1])))
        return out


def lerp_d(a, b, u, names=None):
    return {n: tuple(x + (y - x) * u for x, y in zip(a[n], b[n])) for n in (names or a)}


IN_ARMS = 26          # frames the arms take into the posture (0.87 s; at 20 crossing arms went 25 deg/frame)
STEP = 12             # frames of one step: weight over (3), lift (4), carry and set down (5)


def in_keys(S, an, spec, aa=None):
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
        names = ("hl_", "hr_", "he_", "cu_")
        A["sw_" + s] = S["sw_" + s]              # the IK arm keeps its whole swivel; the stand comes from fk_
        keys[0][1]["fk_" + s], keys[1][1]["fk_" + s] = (1.0,), (0.0,)
        keys += [(a0, {"fk_" + s: (1.0,)}), (round(a0 + 0.4 * (n - a0)), {"fk_" + s: (0.0,)})]
        keys.append((a0, {c + s: A[c + s] for c in names}))
        if aa:              # wrist angles on the forearm, stand -> posture, weighted in the air only
            a_0, a_1 = aa[s]
            m = 0.3 * (n - a0)
            keys[0][1].update({"aa_" + s: a_0, "ra_" + s: (0.0,)})
            keys[1][1].update({"aa_" + s: a_1, "ra_" + s: (0.0,)})
            keys += [(a0, {"aa_" + s: a_0, "ra_" + s: (0.0,)}), (round(a0 + m), {"ra_" + s: (1.0,)}),
                     (round(n - m), {"ra_" + s: (1.0,)})]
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
    t = c + ((t - c + LOOP / 2) % LOOP) - LOOP / 2          # periodic: a bump near an end wraps
    u = (t - c) / wdt
    return 0.5 * (1 + math.cos(2 * math.pi * u)) if abs(u) < 0.5 else 0.0


LAG = dict(sh=4.0, nk=2.0, hd=3.0, pr=5.0, sp=3.0, cu=8.0, ch=1.0)
LIVE_V = [2]          # live layer version: 1 = v1 (chest, 1 cm of hips, gaze), 2 = whole body (animator's note)


def live(S, an, spec):
    """S + the live layer at frame t (1..LOOP+1); every term periodic in the loop.
    v2 (an animator, 2026-11-24: "in an idle there is always a minimal movement in the whole body... some zones
    move and others are too rigid"): the weight drives the whole body (hips 1.2 cm each way, pelvis rolls and turns
    late, the spine takes it back in an S, lumbar, chest, upper chest and neck each later, so the shoulders tilt
    against the hips; the free heel eases up and its knee softens), breath through the trunk (belly, chest,
    collarbones, the arms ease out), a fore-aft sway on 3 and 5 cycles (out of step with breath 2 and weight 1),
    hanging arms trail the trunk like pendulums, hands on the body re-settle (contact drifts a few mm, elbow opens
    and closes), the head tilts and nods on its own besides the gaze, and one settle a loop (weight deeper, the
    free foot turns on its ball, shoulders) on top of spec['gesture']. Cos harmonics: speeds near 0 at frame 1."""
    if LIVE_V[0] == 1:
        return live_v1(S, an, spec)
    om = 2 * math.pi / LOOP
    lk = spec.get("look", (58, 24, 11.0, -2.0))
    side = spec.get("shift", 1.0)            # + = the weight goes first toward the left (+X)
    k = spec.get("live", 1.0)
    g = spec.get("gesture")
    st = spec.get("settle", (100, 60))       # the settle: centre frame, width

    def X(t):
        return (t - 1) * om

    def W(t):                                # weight, -1..1 (+ = over the `side` foot), deeper in the settle
        x = X(t)
        return 0.62 * math.cos(x) + 0.25 * math.cos(2 * x + 0.9) + 0.13 * math.cos(3 * x + 2.1) \
            + 0.5 * bump(t, st[0], st[1])

    def B(t):                                # breath 0..1 twice a loop, the inhale quicker
        y = 2 * X(t)
        return 0.5 * (1 - math.cos(y + 0.35 * math.sin(y)))

    def F(t):                                # fore-aft sway, -1..1, 3 and 5 cycles
        x = X(t)
        return 0.65 * math.cos(3 * x + 0.5) + 0.35 * math.cos(5 * x + 1.7)

    def gz(t):
        x = X(t)
        gb = bump(t, lk[0], lk[1])
        return (4.5 * math.cos(x + 0.4) + 2.2 * math.cos(2 * x + 1.9) + 1.0 * math.cos(3 * x + 0.7) + lk[2] * gb,
                1.3 * math.cos(x + 2.2) + 0.7 * math.cos(2 * x + 0.3) + 0.4 * math.cos(4 * x + 1.1) + lk[3] * gb)

    def nudge(d, s_, v):                     # move a hand target by a rest-world vector (into its anchor's frame)
        m = STAND["M"][an[s_]].to_3x3().inverted() @ Vector(v)
        add(d, "hl_" + s_, tuple(m))

    gk = spec.get("gaze_k", 1.0)

    def at(t):
        d = {n: tuple(v) for n, v in S.items()}
        w0, wp, wy = W(t), W(t - 4), W(t - 6)
        w_sp, w_ch, w_uc, w_nk = W(t - 7), W(t - 9), W(t - 11), W(t - 13)
        b, bs, bn = B(t), B(t - 4), B(t - 2)
        f0, f6 = F(t), F(t - 6)
        # hips, pelvis
        add(d, "hip", (side * 0.012 * k * w0, 0.006 * k * f0,
                       -0.003 * k * w0 * w0 - spec.get("bounce", 0.0) * 0.5 * (1 - math.cos(6 * X(t)))))
        add(d, "pr", (0.8 * k * f0, -side * 2.4 * k * wp, side * 1.5 * k * wy))
        # spine in an S, the shoulders end tilted against the hips; the chest turns back a little
        add(d, "sp", (-0.3 * b - 0.5 * k * f6, side * 1.5 * k * w_sp, -side * 0.6 * k * w_sp))
        add(d, "ch", (-0.6 * B(t - LAG["ch"]), side * 0.9 * k * w_ch, -side * 0.5 * k * w_ch))
        add(d, "uc", (-1.8 * b, side * 0.6 * k * w_uc, 0))
        add(d, "nk", (0.6 * bn, -side * 0.7 * k * w_nk, 0))
        for s_, sd, sgn in SD:
            add(d, "sh_" + s_, (0, sgn * -1.4 * bs, 0))
        # the free foot: heel eases up as the weight leaves it, and turns on its ball in the settle
        free = "R" if side > 0 else "L"
        fsgn = 1.0 if free == "L" else -1.0
        off = max(0.0, k * (w0 + 0.2))       # weight over the other foot
        add(d, "fp_" + free, 3.5 * off * off)
        add(d, "fy_" + free, 4.0 * bump(t, st[0] + 8, st[1] * 0.6))
        add(d, "fp_" + free, 3.0 * bump(t, st[0] + 8, st[1] * 0.6))
        # head: gaze, plus its own tilt and nod
        x = X(t)
        yaw, pitch = (gk * v for v in gz(t))
        yc = gk * gz(t - 6)[0]
        yn, pn = (gk * v for v in gz(t - 1))
        add(d, "hd", (0.7 * pitch + 0.3 * bn + 0.8 * math.cos(4 * x + 0.6),
                      -side * 0.5 * k * w_nk + 1.6 * math.cos(2 * x + 2.4) + 0.7 * math.cos(5 * x + 0.2),
                      0.7 * yaw))
        add(d, "nk", (0.3 * pn, 0, 0.3 * yn))
        add(d, "ch", (0, 0, 0.12 * yc))
        # arms
        for s_, sd, sgn in SD:
            xa = X(t - LAG["cu"])
            hanging = d["sw_" + s_][0] < 0.5 or s_ in spec.get("free", "")
            if hanging and an[s_] == "UpperChest":
                # a pendulum: trails the trunk's sideways and fore-aft motion, eases out on the inhale
                lat = W(t) - W(t - 10)
                nudge(d, s_, (-side * 0.010 * k * lat + sgn * 0.004 * bs, -0.008 * k * (F(t) - F(t - 8)), 0.0))
                add(d, "cu_" + s_, 0.07 * math.cos(xa + (0.0 if s_ == "L" else 1.3)) * math.cos(2 * xa + 0.5))
            else:
                # on the body: the elbow opens and closes, the grip breathes; a hand that rests (spec 'rest') stays
                # where conform() set it (drifting, it came off the waist), the others drift a few mm
                ph = 0.0 if s_ == "L" else 2.1
                resting = s_ in spec.get("rest", "") + spec.get("touch", "")
                if not resting:
                    nudge(d, s_, (0.0, 0.003 * math.cos(2 * x + ph), 0.004 * math.cos(3 * x + ph + 0.8)))
                e = STAND["M"][an[s_]].to_3x3().inverted() @ Vector((sgn * 0.07 * math.cos(2 * x + ph + 1.2), 0, 0))
                add(d, "he_" + s_, tuple(e))
                add(d, "cu_" + s_, (0.01 if resting else 1.0) * (0.04 * math.cos(3 * xa + ph) + 0.02 * math.cos(5 * xa)))
        # shoulders settle with the weight
        for s_, sd, sgn in SD:
            add(d, "sh_" + s_, (0, sgn * 1.2 * bump(t, st[0] + 4, st[1] * 0.7), 0))
        if g:
            c, wdt, delta = g
            for n, v in delta.items():
                lag = LAG.get(n.split("_")[0], 0.0)
                add(d, n, tuple(xx * bump(t - lag, c, wdt) for xx in (v if hasattr(v, "__len__") else (v,))))
        return d
    return at




def live_v1(S, an, spec):
    """S + the live layer at frame t (1..LOOP+1). Breath twice (inhale quicker than exhale: a phase warp), a slow
    weight shift toward spec['shift'] side and back (feet planted), pelvis roll following it and the spine
    taking it back so the head stays level, a small fore-aft sway, gaze holds with quick turns (head 70 %, neck
    30 %, the chest a little and late), fingers settling, and spec['gesture']: (frame, width, {channel: delta}).
    Every term and its speed are 0 at frame 1 (1 - cos, sin * sin, bumps away from the ends, gaze holds)."""
    om = 2 * math.pi / LOOP
    lk = spec.get("look", (58, 24, 11.0, -2.0))           # one glance aside: centre frame, width, yaw, pitch

    def gz(t):
        """Gaze (yaw, pitch deg): a slow wander (loop harmonics, never still) and one glance (cos bell). v1 held
        the head still between quick turns: 2-3 dead stops a loop read as robotic (author, female)."""
        x = (t - 1) * om
        g = bump(t, lk[0], lk[1])
        return (4.5 * math.sin(x + 0.4) + 2.2 * math.sin(2 * x + 1.9) + 1.0 * math.sin(3 * x + 0.7) + lk[2] * g,
                1.3 * math.sin(x + 2.2) + 0.7 * math.sin(2 * x + 0.3) + 0.4 * math.sin(4 * x + 1.1) + lk[3] * g)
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
        add(d, "hip", (side * 0.010 * k * wv, 0.003 * k * term("f", t), -0.002 * k * wv
                       - spec.get("bounce", 0.0) * 0.5 * (1 - math.cos(6 * (t - 1) * om))))
        add(d, "pr", (0, -side * 1.3 * k * wp, 0))
        add(d, "sp", (0, side * 0.8 * k * wsp, 0))
        add(d, "uc", (-1.6 * b, 0, 0))
        add(d, "ch", (-0.5 * term("b", t - LAG["ch"]), 0, 0))
        add(d, "nk", (0.8 * bn, -side * 0.25 * k * wsp, 0))
        for s, _, sgn in SD:
            add(d, "sh_" + s, (0, sgn * -1.1 * bs, 0))
        gk = spec.get("gaze_k", 1.0)          # a hand at the chin or cheek: the head may barely turn
        yaw, pitch = (gk * v for v in gz(t))
        yc = gk * gz(t - 6)[0]
        yn, pn = (gk * v for v in gz(t - 1))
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


ARM_B3 = ("UpperArm", "LowerArm", "Hand")


def in_arms_fk(rig, tin, n, an, spec, first):
    """The In: trunk, legs and fingers from the keys; each arm by key poses in FK (stand, the `via` pose solved
    once by IK, the loop's first frame), every arm bone slerped by a monotone eased progress. IK in the air flipped
    the elbow side or spun the forearm (50-155 deg in a frame) however the pole and swivel were blended."""
    P = rig.pose.bones
    keys = {}
    for s, sd, _ in SD:
        ks = [(1, R["basis"])]
        v = spec.get("via", {}).get(s)
        if v:
            fm = 4 + round((n - 4) * v[0])
            sn.TRACKING[0] = True                # elbow searched near the loop's (last built) solution
            pose_d(rig, tin.at(fm), an)
            sn.TRACKING[0] = False
            ks.append((fm, sn.bases_of(rig)))
        ks.append((n, first))
        keys[sd] = ks
    out = []
    for f in range(1, n + 1):
        pose_d(rig, tin.at(f), an)
        for sd, ks in keys.items():
            u = sn.flow([k[0] for k in ks], list(range(len(ks))), f)
            i = min(int(u), len(ks) - 2)
            for b in ARM_B3:
                q0, q1 = ks[i][1][sd + b].to_quaternion(), ks[i + 1][1][sd + b].to_quaternion()
                if q0.dot(q1) < 0:
                    q1.negate()
                P[sd + b].matrix_basis = q0.slerp(q1, u - i).to_matrix().to_4x4()
        bpy.context.view_layer.update()
        out.append(sn.bases_of(rig))
    print("  In: %d frames, arms by FK key poses %s" % (n, {sd: [k[0] for k in ks] for sd, ks in keys.items()}))
    return out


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
    resume = "resume" in sys.argv               # keep the frames made (Blender died mid-render with other Blenders open)
    for dd in (tiles, tq):
        if not resume:
            shutil.rmtree(dd, ignore_errors=True)
        os.makedirs(dd, exist_ok=True)
    seq = ([(R["basis"], "de pie")] * PRE + [(b, "entra") for b in clips["In"]] +
           [(b, "reposo %d" % (i + 1)) for i, b in enumerate(clips["Loop"])] +
           [(b, "sale") for b in clips["Out"]] + [(R["basis"], "de pie")] * HOLD)
    views = VIEWS + ([("atras", -150)] if back else [])
    keep = ("pelo", "hair", "cabel", "ceja", "ojo", "eye", "pesta")
    hidden = [o for o in bpy.data.objects if o.type == "MESH" and o is not CTX["body"] and not o.hide_render
              and not any(k in o.name.lower() for k in keep)] if "armadura" not in sys.argv else []
    for o in hidden:
        o.hide_render = True
    print("video on the base body; hidden:", [o.name for o in hidden])
    sc_ = bpy.context.scene                     # Workbench, about 10x Eevee: these videos check motion, not light
    if "eevee" not in sys.argv:
        sc_.render.engine = "BLENDER_WORKBENCH"
        sc_.display.shading.light = "STUDIO"
        sc_.display.shading.color_type = "MATERIAL"
    t0 = time.time()
    keyed = [o for o in bpy.data.objects if o.type == "MESH" and o.data.shape_keys and any(
        k.name[:4] in ("Sit_", "Knee") for k in o.data.shape_keys.key_blocks)]
    print("video: Sit / Knee keys driven on", [o.name for o in keyed])
    for n, (b, lab) in enumerate(seq, 1):
        if resume and os.path.exists(os.path.join(tiles, "f%04d.png" % n)) and not lab.startswith("reposo"):
            continue
        if resume and lab.startswith("reposo") and os.path.exists(os.path.join(tq, "f%04d.png" % int(lab.split()[1]))):
            continue
        w.set_bases(rig, b)
        fl.drive_sit_keys(rig, keyed)             # as Unity (HeavyArmour.DriveSitKeys): skirt Sit_, knee cop Knee_
        row = []
        for vl, rz in views:
            path = os.path.join(tiles, "t_%s.png" % vl)
            sn.tile_at(rig, rz, "%s, %s" % (label, lab), path, V(0, 0, 0.88), 1.95)
            row.append(path)
        pg.stitch([row], os.path.join(tiles, "f%04d.png" % n))
        if lab.startswith("reposo"):
            import shutil as sh_
            sh_.copy(row[1], os.path.join(tq, "f%04d.png" % int(lab.split()[1])))
    for o in hidden:
        o.hide_render = False
    print("video frames %d in %.0f s: %s" % (len(seq), time.time() - t0, os.path.abspath(tiles)))


def sheet(sx, names=(), tag=""):
    """Idles of a sex side by side (all, or `names`), 3/4, the loop (frames from each idle's _tq_ folder)."""
    import shutil
    names = list(names) or [n for (s, n) in POSTURES if s == sx]
    out = os.path.join(ANIM, "reposo_" + sx, "_hoja" + tag)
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
    saved = CTX["trunk"], CTX["arm"], CTX.pop("sets", None)
    if spec.get("rest_on") == "skin":   # set on the base body (author 2026-11-24): clearance and rests skin to skin
        CTX["trunk"] = [t for t in saved[0] if t[0] is CTX["body"]]
        CTX["arm"] = [t for t in saved[1] if t[0] is CTX["body"]]
    S = clear_pose(rig, d, an, spec)
    S = fit_hips(rig, S, an, spec)
    rest = spec.get("rest", "")
    S = conform(rig, S, an, "L" if rest == "LR" else rest)
    if rest == "LR":
        S = seat_palm(rig, mirror_hand(S, an, "L", "R"), an, "R")
    for s_ in rest:                                   # the whole palm on the body, not one point of it
        S = fit_rest(rig, S, an, s_)
    CTX["trunk"], CTX["arm"] = saved[:2]
    CTX.pop("sets", None)
    if saved[2] is not None:
        CTX["sets"] = saved[2]
    for s_ in spec.get("touch", ""):
        S = touch(rig, S, an, s_, spec.get("touch_on", "face"))
    at = live(S, an, spec)
    pose_d(rig, at(1), an)
    P = rig.pose.bones
    aa = {}
    for s, sd, _ in SD:
        a1 = sn.arm_angles(sd, *(sn.dev(P[sd + b]) for b in ("UpperArm", "LowerArm", "Hand")))
        aa[s] = ((0.0, -7.0, 0.0), (a1[0], a1[2], a1[3]))     # stand: supination 0, flexion -7, deviation 0
    tin, n_in = in_keys(at(1), an, spec, aa)      # lagged live terms are not 0 at frame 1: end on the loop's first pose
    # the loop first, the elbows searched fresh at the posture (as in the stills); then the In built backwards from
    # the loop's first frame, so it ends on the loop's elbow solution (built forward from the stand it ended on
    # another one: 156 deg seam, crossed arms)
    sn.SWIVEL_PREV.clear()
    PREV_E.clear()
    Lp, _ = build(rig, at, LOOP, an, "Loop")
    Lp, _ = build(rig, at, LOOP, an, "Loop (again, from its own end)")
    pose_d(rig, at(LOOP + 1), an)             # frame LOOP + 1 from the live layer must give frame 1 back
    spec["closure"] = sn.seam(sn.bases_of(rig), Lp[0])[0]
    In = in_arms_fk(rig, tin, n_in, an, spec, Lp[0])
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
    return clips


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sx = next(a for a in args if a in ("m", "f"))
    if "hoja" in args:          # hoja m|f [Name ...] [tanda2]: the named idles only, into _hoja<tag>
        sheet(sx, [a for a in args if (sx, a) in POSTURES], "_" + args[-1] if args[-1].startswith("tanda") else "")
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
