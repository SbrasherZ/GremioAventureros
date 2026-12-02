"""Floor-sitting variants (male and female) on top of animacion_sentarse (v2), which is imported and not changed:
its IK, human arm range, knee pins, floor measured on the meshes, idle loop and reports.

Each variant is a seated pose (a descriptor built from calibrated contacts) and later its SitIdle loop.

  blender -b --factory-startup --python animacion_sentarse_variantes.py -- m picnic pose
Writes salida/Animaciones/sentarse_variantes/<m|f>/<variant>/ (ignored by git): close-up sheets in _cerca/ and
<variant>_pose.blend with the pose set, to look at in Blender.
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

import animacion_sentarse as sn  # noqa: E402
import sentado_gluteos as sg  # noqa: E402

w, ap, fl = sn.w, sn.ap, sn.fl
R, CAL, SD, V = sn.R, sn.CAL, sn.SD, sn.V


# ------------------------------------------------------------------ male: picnic (both knees up, forearms on them)

PICNIC = dict(seat_y=0.53, feet_x=0.08, toes_out=8.0, lean=4.0, arm_gap=0.004, fa_dir=(-0.10, -0.85, -0.45),
              hand_drop=0.5, palm=(-0.5, 0.3, -0.8), lean_min=-6.0)
# the elbow rests on the knee cop (arm_gap over its top), the forearm forward and down from it (fa_dir: left arm,
# x mirrored; more in or down the fingers went 20 mm into the shins), the hand hanging (hand_drop: fingers below
# the forearm line; palm: faces). Knees up, a little apart. VRoid arms are short: the knee top is nearer the
# shoulder than an upper arm (0.23 m), so the trunk leans back a little (lean, down to lean_min) and then the
# hips go back (seat_y) until the knee top is an upper arm away. Tried before: the upper arm over the knee (elbow
# 7 cm past it in the air: "the elbow rests on the leg, not flying"); the elbow on the thigh behind the knee
# (elbow in the lap); knees spread to x 0.34 ("legs too open, knees nearer the body"); knees close with the
# forearms across them (elbows out like wings at shoulder height). lean: trunk pitch forward (deg)


def picnic_m():
    st = sn.stand()
    C = CAL
    S = dict(st)
    ln = C["lean"]
    S.update(
        hip=V(0.0, C["seat_y"], C["hip_z"]), pr=(-6 + 0.35 * ln, 0, 0),
        sp=(4 + 0.30 * ln, 0, 0), ch=(3 + 0.25 * ln, 0, 0), uc=(1 + 0.10 * ln, 0, 0), nk=(2, 0, 0), hd=(3, 0, 0),
        sh_L=(0, 0, 0), sh_R=(0, 0, 0),
        fo_R=(-PICNIC["feet_x"], 0.0, 0.0), fr_R=(0, 0, -PICNIC["toes_out"]), tf_R=0.0, kp_R=(-0.55, -0.5, 0.9),
        pl_R=1.0,
        fo_L=(PICNIC["feet_x"], 0.0, 0.0), fr_L=(0, 0, PICNIC["toes_out"]), tf_L=0.0, kp_L=(0.55, -0.5, 0.9),
        pl_L=1.0,
    )
    for s, sd, _ in SD:
        S.update({"hp_" + s: C["palm_" + s], "ho_" + s: C["ho_" + s], "ep_" + s: C["ep_" + s], "cu_" + s: 1.0,
                  "hs_" + s: 0.0, "hk_" + s: 0.0})
    return S


def arm_over_knee(rig, mesh, sd, top, r=0.04):
    """Lowest point of the arm (upper arm, forearm: skin and armour) over a point on the leg (the knee cop's
    top, the elbow's rest), within r of it in plan, less its height (m; 1e9 when the arm does not pass over)."""
    gap = 1e9
    for o in mesh.objs:
        idx = np.nonzero(np.isin(mesh.dom[o.name], [sd + "UpperArm", sd + "LowerArm"]))[0]
        if not len(idx):
            continue
        c = mesh.co(o)[idx]
        near = (c[:, 0] - top.x) ** 2 + (c[:, 1] - top.y) ** 2 < r ** 2
        if near.any():
            gap = min(gap, c[near, 2].min() - top.z)
    return gap


def calibrate_picnic_m(rig, mesh):
    """Seat on the floor; trunk back and hips back until the knee top is an upper arm from the shoulder; per arm
    the elbow resting on the knee cop (arm_gap), the forearm forward and down (fa_dir), the hand hanging."""
    CAL.update(hip_z=0.16, lean=PICNIC["lean"], seat_y=PICNIC["seat_y"])
    for s, sd, sgn in SD:
        CAL.update({"palm_" + s: V(0.15 * sgn, 0.1, 0.40), "ho_" + s: sn.hand_eul(sd, (0, -0.6, -0.8), (0, 0, -1)),
                    "ep_" + s: (sgn * 1.0, 0.3, -0.3), "lift_" + s: 0.05})
    P = rig.pose.bones
    for it in range(12):
        sn.pose(rig, sn.Track([(1, picnic_m())]).at(1))
        seat = mesh.lowest(mesh.part("seat"))
        line, far = [], []
        for s, sd, sgn in SD:
            K = np.concatenate([mesh.co(o)[i] for o, i in mesh.part("knee_" + s).items()])
            top = Vector(K[int(np.argmax(K[:, 2]))])
            gap = arm_over_knee(rig, mesh, sd, top, 0.03)
            if gap < 1e8 and it:
                CAL["lift_" + s] += PICNIC["arm_gap"] - gap
            sh = P[sd + "UpperArm"].head.copy()
            rest = {n: rig.data.bones[sd + n].head_local for n in ("UpperArm", "LowerArm", "Hand")}
            Lu, Lf = (rest["LowerArm"] - rest["UpperArm"]).length, (rest["Hand"] - rest["LowerArm"]).length
            Cn = top + Vector((0, 0, CAL["lift_" + s]))
            far.append(Lu - (Cn - sh).length)
            E = sh + (Cn - sh).normalized() * Lu
            d = Vector((PICNIC["fa_dir"][0] * sgn, *PICNIC["fa_dir"][1:])).normalized()
            W = E + d * Lf
            # the hand hangs from the wrist: fingers down past the forearm, palm down and in, thumb up and in. Set
            # from the forearm by angles (sn.HANG) it came palm out and thumb down while the measure read -48 deg
            # (the author: "twisted arms")
            fing = (d + Vector((0, 0, -PICNIC["hand_drop"]))).normalized()
            CAL["ho_" + s] = sn.hand_eul(sd, fing, (PICNIC["palm"][0] * sgn, *PICNIC["palm"][1:]))
            CAL["palm_" + s] = W + sn.eul(CAL["ho_" + s]) @ R[sd]["palm_off"]
            CAL["ep_" + s] = tuple((E - (sh + W) / 2).normalized())
            bend = math.degrees((P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head).angle(
                P[sd + "Foot"].head - P[sd + "LowerLeg"].head))
            line.append("%s: elbow over cop %.1f mm, short of an upper arm by %.0f mm, knee %.0f deg, cop %s "
                        "elbow %s wrist %s" % (
                s, gap * 1000, far[-1] * 1000, bend, tuple(round(x, 3) for x in top),
                tuple(round(x, 3) for x in P[sd + "LowerArm"].head), tuple(round(x, 3) for x in P[sd + "Hand"].head)))
        print("picnic %d: seat %.1f mm, lean %.1f deg, hips y %.3f; %s" % (it, seat[0] * 1000, CAL["lean"],
              CAL["seat_y"], "; ".join(line)))
        CAL["hip_z"] += sn.FLOOR_GAP["seat"] - seat[0]
        # first the trunk back (1 deg ~ 8 mm at the shoulder), then the hips back
        need = 0.7 * sum(far) / len(far)
        ln = max(PICNIC["lean_min"], CAL["lean"] - need * 1000 / 8)
        need -= (CAL["lean"] - ln) * 0.008
        CAL["lean"] = ln
        CAL["seat_y"] = min(0.80, CAL["seat_y"] + max(0.0, need))


# ------------------------------------------------------------------ female: hugging the knees, forearms crossed

ABRAZO = dict(seat_y=0.62, pelvis=-20.0, comp=1.0, feet_x=0.05, toes_out=6.0, lean=6.0, knee_out=0.15,
              knee_gap=0.004, arm_gap=0.004,
              fa_R=(0.95, 0.25, 0.0), fa_L=(-0.95, 0.25, 0.14), hand_drop=0.9, palm=(-0.3, 0.2, -0.9))
# knees up and together (~100 deg), each forearm laid across its knee top (knee_gap), mirrored, the left one
# rising a little toward the middle so its hand passes over the right wrist (stacked on the right forearm it went
# 9 cm up, at the mouth; one ahead of the other left that elbow out like a wing), pointing across and a little back toward the body (fa_: per arm, world, +X = her left), elbows
# out and ahead of the shoulders, hands hanging loose (author's reference: anime girl, forearms crossed on the
# knees). VRoid arms are short and the seated shoulder is at knee height (0.49 m): the contact point along each
# forearm is calibrated so the elbow is an upper arm from the shoulder. Tried before: forearms pointing in and
# forward (elbows straight out at shoulder height, wings); elbows on the knee tops (hips 0.67 m back, knees down
# to 82 deg, not "up"). Pelvis -34 (2026-11-23) leaned the trunk back, away from the knees; the author's PoseMyArt
# reference sits straighter -> -20 with the hips at 0.62 (knees 95 deg, elbows just outside the knees). At -20 with
# lean 12 the shoulders came so near the knees that the elbows went 24 cm out, forearms level at the chin.


def abrazo_f():
    st = sn.stand()
    C = CAL
    S = dict(st)
    ln = C["lean"]
    k = ABRAZO["comp"]
    S.update(
        # pelvis rolled back (sitting on the back of the seat bones, as one does with the knees up): less hip
        # flexion (thigh 45 deg off the spine line instead of 29); at -2 deg the VRoid skin of the buttock and the
        # back of the thigh bulged and stretched into thin bands ("looks odd"). It also brings the elbows onto the
        # knees (contact share 0) instead of out to the sides
        hip=V(0.0, C["seat_y"], C["hip_z"]), pr=(ABRAZO["pelvis"] + 0.35 * ln, 0, 0),
        # the spine gives back only part of the roll (comp): all of it bent the chest and belly down onto the thighs
        # (the breastplate and belt went into them); the head comes back to look ahead
        sp=(2 - 0.5 * k * ABRAZO["pelvis"] + 0.30 * ln, 0, 0), ch=(1 - 0.3 * k * ABRAZO["pelvis"] + 0.25 * ln, 0, 0),
        uc=(0.10 * ln - 0.2 * k * ABRAZO["pelvis"], 0, 0), nk=(2 - 0.3 * (1 - k) * ABRAZO["pelvis"], 4, 6),
        hd=(2 - 0.3 * (1 - k) * ABRAZO["pelvis"], 8, 14),
        sh_L=(0, 0, 4), sh_R=(0, 0, -4),
        # ankles ABRAZO feet_x off the middle (fo is the offset from the standing ankle)
        fo_R=(-ABRAZO["feet_x"] - R["Right"]["ankle"].x, 0.0, 0.0), fr_R=(0, 0, -ABRAZO["toes_out"]), tf_R=0.0,
        kp_R=(-ABRAZO["knee_out"], -0.6, 1.0), pl_R=1.0,
        fo_L=(ABRAZO["feet_x"] - R["Left"]["ankle"].x, 0.0, 0.0), fr_L=(0, 0, ABRAZO["toes_out"]), tf_L=0.0,
        kp_L=(ABRAZO["knee_out"], -0.6, 1.0), pl_L=1.0,
    )
    for s, sd, _ in SD:
        S.update({"hp_" + s: C["palm_" + s], "ho_" + s: C["ho_" + s], "ep_" + s: C["ep_" + s], "cu_" + s: 1.0,
                  "hs_" + s: 0.0, "hk_" + s: 0.0})
    if MOOD:                 # the sad variant: back rounded (curl over spine, chest, upper chest), head straight down
        for key, f in (("sp", 0.4), ("ch", 0.35), ("uc", 0.25)):
            x, y, z = S[key]
            S[key] = (x + f * MOOD["curl"], y, z)
        S["nk"] = (S["nk"][0] + 0.4 * MOOD["head"], 0.0, 0.0)
        S["hd"] = (S["hd"][0] + 0.6 * MOOD["head"], 0.0, 0.0)
        if "hug_R" in CAL:          # the arms round the shins, hands joined ahead of them (calibrate_triste_f)
            for s, sd, sgn in SD:
                e = MOOD["elbow"]
                S.update({"hp_" + s: CAL["hug_" + s], "ho_" + s: CAL["hug_ho_" + s], "ep_" + s: (sgn * e[0], *e[1:]),
                          "cu_" + s: 0.6})
    return S


MOOD = {}        # set by calibrate_abrazo_f(mood=...): TRISTE's curl and head on top of the taiiku-zuwari


def arm_pts(mesh, sd, bones=("LowerArm", "Hand")):
    return np.concatenate([mesh.co(o)[i] for o in mesh.objs
                           for i in [np.nonzero(np.isin(mesh.dom[o.name], [sd + b for b in bones]))[0]] if len(i)])


def over(A, B, r=0.015):
    """Lowest point of A over the highest of B under it (within r in plan), m; 1e9 when A is not over B."""
    from mathutils.kdtree import KDTree
    kd = KDTree(len(B))
    for i, p in enumerate(B):
        kd.insert(Vector((p[0], p[1], 0.0)), i)
    kd.balance()
    gap = 1e9
    for p in A[::2]:
        near = kd.find_range(Vector((p[0], p[1], 0.0)), r)
        if near:
            gap = min(gap, p[2] - max(B[i, 2] for _, i, _ in near))
    return gap


def thigh_in_trunk(rig, mesh):
    """Deepest point of the breastplate or belt inside the body where the nearest skin is a thigh's (m; whole body
    mesh, closed, ray parity). The author saw the thigh go through the belly and the belt folded to the chest.
    Measured 2026-11-23: it is the belt's front (weighted to Hips only) 22-28 mm inside the swelling skin of the
    hip crease, ~10 cm from the hip joint, and it stays the same with the knees at 104, 89 or 72 deg, so moving
    the pose does not fix it (a kit matter: belt weights or a hip-flexion corrective). Earlier measures on the
    thigh faces alone (an open mesh, ray parity breaks) read 40-60 mm anywhere."""
    from mathutils.bvhtree import BVHTree
    body = mesh.objs[0]
    c = mesh.co(body)
    dom = mesh.dom[body.name]
    polys = [p_.vertices[:] for p_ in body.data.polygons]
    t = BVHTree.FromPolygons([Vector(p_) for p_ in c], polys)
    thigh = [dom[p_[0]].endswith("UpperLeg") for p_ in polys]
    deep = 0.0
    for o in mesh.objs:
        if not o.name.startswith(("cinturon", "peto")):
            continue
        for p_ in mesh.co(o)[::2]:
            v = Vector(p_)
            loc, _, fi, dist = t.find_nearest(v, 0.1)
            if loc is not None and thigh[fi] and dist > deep and sn.inside_rays(t, v):
                deep = dist
    return deep


def calibrate_abrazo_f(rig, mesh, mood=None):
    """Seat on the floor; the right forearm across its knee top, the left across its own on top of the right; per
    arm the contact share along the forearm (bisection) puts the elbow an upper arm from the shoulder; hands
    hanging."""
    MOOD.clear()
    MOOD.update(mood or {})
    CAL.update(hip_z=0.16, lean=ABRAZO["lean"], seat_y=ABRAZO["seat_y"])
    for s, sd, sgn in SD:
        CAL.update({"palm_" + s: V(0.1 * sgn, 0.1, 0.45), "ho_" + s: sn.hand_eul(sd, (0, -0.6, -0.8), (0, 0, -1)),
                    "ep_" + s: (sgn * 1.0, 0.3, -0.3), "lift_" + s: 0.04})
    P = rig.pose.bones
    for it in range(12):
        sn.pose(rig, sn.Track([(1, abrazo_f())]).at(1))
        seat = mesh.lowest(mesh.part("seat"))
        line = []
        A, B = arm_pts(mesh, "Left", ("LowerArm", "Hand")), arm_pts(mesh, "Right", ("LowerArm", "Hand"))
        from mathutils.kdtree import KDTree
        kd = KDTree(len(B))
        for i, p_ in enumerate(B):
            kd.insert(Vector(p_), i)
        kd.balance()
        gL = min(kd.find(Vector(p_))[2] for p_ in A[::3])      # closest the two forearms and hands come
        for s, sd, sgn in SD:
            K = np.concatenate([mesh.co(o)[i] for o, i in mesh.part("knee_" + s).items()])
            top = Vector(K[int(np.argmax(K[:, 2]))])
            gap = arm_over_knee(rig, mesh, sd, top, 0.03)
            if it:
                if s == "R" and gap < 1e8:
                    CAL["lift_R"] += ABRAZO["knee_gap"] - gap
                if s == "L" and gap < 1e8:
                    CAL["lift_L"] += ABRAZO["knee_gap"] - gap
            sh = P[sd + "UpperArm"].head.copy()
            rest = {n: rig.data.bones[sd + n].head_local for n in ("UpperArm", "LowerArm", "Hand")}
            Lu, Lf = (rest["LowerArm"] - rest["UpperArm"]).length, (rest["Hand"] - rest["LowerArm"]).length
            d = Vector(ABRAZO["fa_" + s]).normalized()
            Cn = top + Vector((0, 0, CAL["lift_" + s]))
            lo_, hi_ = 0.0, 1.0
            for _ in range(30):
                m = (lo_ + hi_) / 2
                lo_, hi_ = (m, hi_) if (Cn - d * m * Lf - sh).length < Lu else (lo_, m)
            at = (lo_ + hi_) / 2
            E = Cn - d * at * Lf
            E = sh + (E - sh).normalized() * Lu
            W = E + d * Lf
            hand = dict(ABRAZO, **{k: v for k, v in MOOD.items() if k in ("hand_drop", "palm")})
            fing = (d + Vector((0, 0, -hand["hand_drop"]))).normalized()
            CAL["ho_" + s] = sn.hand_eul(sd, fing, (hand["palm"][0] * sgn, *hand["palm"][1:]))
            CAL["palm_" + s] = W + sn.eul(CAL["ho_" + s]) @ R[sd]["palm_off"]
            CAL["ep_" + s] = tuple((E - (sh + W) / 2).normalized())
            bend = math.degrees((P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head).angle(
                P[sd + "Foot"].head - P[sd + "LowerLeg"].head))
            line.append("%s: over knee %.1f mm, rests at %.2f, knee %.0f deg, top %s elbow %s wrist %s" % (
                s, gap * 1000, at, bend, tuple(round(x, 3) for x in top),
                tuple(round(x, 3) for x in P[sd + "LowerArm"].head), tuple(round(x, 3) for x in P[sd + "Hand"].head)))
        pen = thigh_in_trunk(rig, mesh)
        print("abrazo %d: seat %.1f mm, forearms %.1f mm apart at the closest, belt in the hip crease %.1f mm "
              "(lean %.1f, hips y %.3f); %s" % (it, seat[0] * 1000, gL * 1000, pen * 1000, CAL["lean"], CAL["seat_y"],
                                                "; ".join(line)))
        CAL["hip_z"] += sn.FLOOR_GAP["seat"] - seat[0]
        # (the belt in the hip crease is reported, not chased: lowering the knees does not change it, thigh_in_trunk)


# ------------------------------------------------------------------ female: yokozuwari (legs folded to one side)

YOKO = dict(roll=0.0, pitch=0.0, side=-18.0, lean=3.0)
# v1 of animacion_sentarse (keys_female with FEM_POSE "yoko": legs folded to her left, on the right hip, right hand
# flat on the floor, left hand on the lap; the author's reference has it mirrored) with the trunk set upright:
# v1 left the lean of the rolled pelvis in the trunk and the author saw her "lying down on a bed". roll / pitch:
# extra lateral bend and pitch spread over spine, chest and upper chest (deg, calibrated); side / lean: the trunk
# line (hips to neck) wanted, deg toward her left / forward: at -4 (upright) the floor hand hung 59 mm over the
# floor (VRoid arms are short), at -16 10 mm; -18 leans on it as in the reference
_v1_keys = getattr(sn.keys_female, "v1", sn.keys_female)
_FEM0 = {k: (dict(v) if isinstance(v, dict) else v) for k, v in sn.FEM.items()}
_fold0 = getattr(sn.fold_legs, "v1", sn.fold_legs)


def yoko_f(S_only=True):
    S = _v1_keys(S_only=True)
    for k, f in (("sp", 0.45), ("ch", 0.35), ("uc", 0.2)):
        x, y, z = S[k]
        S[k] = (x + f * YOKO["pitch"], y + f * YOKO["roll"], z)    # world-axis eulers: y bends to the side
    return S


yoko_f.v1 = _v1_keys


def trunk_tilt(rig):
    """Hips-to-neck line off the vertical, deg: toward her left (+X), forward (-Y)."""
    M, P = rig.matrix_world, rig.pose.bones
    d = M @ P["Neck"].head - M @ P["Hips"].head
    return math.degrees(math.atan2(d.x, d.z)), math.degrees(math.atan2(-d.y, d.z))


def calibrate_yoko_f(rig, mesh):
    """v1's calibration (legs folded by grid search, seat, knees and hand on the floor, hand on the lap) with
    yoko_f's trunk; the trunk straightened by secant steps on roll and pitch, then v1's calibration again so the
    floor hand reaches from the new shoulder."""
    sn.FEM_POSE[0] = "yoko"
    sn.FEM.clear()
    sn.FEM.update({k: (dict(v) if isinstance(v, dict) else v) for k, v in _FEM0.items()})
    sn.fold_legs = _fold0
    sn.keys_female = yoko_f          # calibrate_female builds its pose through the module's keys_female
    sn.calibrate_female(rig, mesh)
    for key, i, goal in (("roll", 0, YOKO["side"]), ("pitch", 1, YOKO["lean"])):
        prev = None
        for _ in range(6):
            sn.pose(rig, sn.Track([(1, yoko_f())]).at(1))
            t = trunk_tilt(rig)[i]
            print("yoko trunk %s %.1f: %.1f deg (want %.1f)" % (key, YOKO[key], t, goal))
            if abs(t - goal) < 0.5:
                break
            slope = (t - prev[1]) / (YOKO[key] - prev[0]) if prev and abs(YOKO[key] - prev[0]) > 1e-6 else None
            step = 5.0 if slope is None or abs(slope) < 0.05 else -(t - goal) / slope
            prev = (YOKO[key], t)
            YOKO[key] += max(-30.0, min(30.0, step))
    sn.calibrate_female(rig, mesh)
    CAL["seat_y"] = sn.FEM["hip"][1]     # main's camera pivot


# ------------------------------------------------------------------ female: kneeling on the heels, hand to the cheek

KNEEL = dict(below_eye=0.07, ahead=0.045, gap=0.002, fing=(0.0, 0.7, 0.75), elbow=(-0.4, -0.7, -0.6), curl=0.45,
             head=(6.0, -8.0, -6.0), neck=(3.0, -4.0, -3.0))
# animacion_sentarse's seiza (calibrate_seiza: knees in front, sitting on the heels, hands on the thighs) with the
# right hand open and flat on the whole cheek (author, 2026-11-25: "la mano abierta apoyada en todo el cachete";
# cupping the jaw with the forearm up the middle of the chest was not it; then "the palm rounding the face, not
# all open with the thumb out": anime's hand on own cheek, fingers together and curved round it, curl 0.45),
# fingers toward the temple and back (ahead along the cheek they covered the eye), elbow ahead and out at chest height, head tilted into the hand (the
# author asked "hand to the face or waving"; waving is a gesture for the idle loop). below_eye / ahead: where a
# ray from her right side meets the jaw (m under and ahead of the right eye bone; a ray from the front laid the
# palm over the eye, a face-palm; 2 cm ahead the palm sat by the ear, fingers in the helmet);
# gap: palm skin to face skin; fing: fingers (world, made to lie on the face); head / neck:
# world-axis eulers (y tilts toward her left, so -8 is into the hand)


def kneel_f():
    S = sn.seiza_pose(sn.stand())
    S.update(hd=KNEEL["head"], nk=KNEEL["neck"], hp_R=CAL["cheek_palm"], ho_R=CAL["cheek_ho"], ep_R=KNEEL["elbow"],
             cu_R=KNEEL["curl"], hs_R=0.0, hk_R=0.0)
    return S


def head_skin(mesh):
    """Polygons of the head and neck skin (the face's eyeline, lash and brow layers stand off it, the mouth is
    inside)."""
    body = mesh.objs[0]
    head = np.isin(mesh.dom[body.name], ["Head", "Neck"])
    skin = [m is not None and "_SKIN" in m.name for m in body.data.materials]
    return [p_.vertices[:] for p_ in body.data.polygons if head[p_.vertices[0]] and skin[p_.material_index]]


def hand_face(mesh, sd):
    """Signed: deepest hand point under the head's skin (m, > 0), else minus the closest gap to it. Inside is
    told by the nearest face's normal, not ray parity: the face has holes (eyes, mouth) and parity read the
    fingers 20-40 mm in while they moved away."""
    from mathutils.bvhtree import BVHTree
    body = mesh.objs[0]
    c, dom = mesh.co(body), mesh.dom[body.name]
    t = BVHTree.FromPolygons([Vector(p_) for p_ in c], head_skin(mesh))
    hand = [sd + "Hand"] + [n for n in set(dom) if n.startswith(sd) and ("Proximal" in n or "Intermediate" in n
                                                                        or "Distal" in n)]
    deep, gap = 0.0, 0.06
    for o in mesh.objs:
        for p_ in mesh.co(o)[np.isin(mesh.dom[o.name], hand)][::2]:
            v = Vector(p_)
            loc, nor, _, d = t.find_nearest(v, 0.06)
            if loc is None:
                continue
            if (v - loc).dot(nor) < 0:
                deep = max(deep, d)
            else:
                gap = min(gap, d)
    return deep if deep > 0 else -gap


def calibrate_kneel_f(rig, mesh):
    """Seiza as animacion_sentarse calibrates it, then the right palm onto the face: a ray from her right finds
    the jaw under the posed right eye, the hand lies on it (palm along its normal, fingers up the face) and is
    moved along that normal until the hand is KNEEL gap off the skin. The arm is solved without the swivel (the
    elbow where KNEEL elbow points) and the hand turn eased into the wrist's range on that arm: with the swivel
    and the hand turn as the face asks (125 deg of wrist extension) the elbow went across the chest to her left."""
    sn.FEM_POSE[0] = "seiza"
    sn.calibrate_seiza(rig, mesh)
    CAL["seat_y"] = CAL["K_Right"].y + 0.30
    CAL.update(cheek_palm=V(-0.15, 0.4, 0.55), cheek_ho=CAL["lapS_ho_Right"])
    M, P = rig.matrix_world, rig.pose.bones
    body = mesh.objs[0]
    off = 0.0
    os.environ["SIT_NOSWIVEL"] = "1"
    try:
        _cheek(rig, mesh, M, P, body, off)
    finally:
        os.environ.pop("SIT_NOSWIVEL", None)
    sn.pose(rig, sn.Track([(1, kneel_f())]).at(1))
    print("kneel, with the swivel: right elbow %s, hand %.1f mm off the face" % (
        tuple(round(x, 3) for x in M @ P["RightLowerArm"].head), -hand_face(mesh, "Right") * 1000))


def _cheek(rig, mesh, M, P, body, off):
    from mathutils.bvhtree import BVHTree
    for it in range(8):
        sn.pose(rig, sn.Track([(1, kneel_f())]).at(1))
        if it:
            s = hand_face(mesh, "Right")
            print("kneel %d: hand %s face %.1f mm (offset %.1f mm)" % (
                it, "into" if s > 0 else "off", abs(s) * 1000, off * 1000))
            if abs(s + KNEEL["gap"]) < 0.001:
                break
            off += s + KNEEL["gap"]
        c = mesh.co(body)
        t = BVHTree.FromPolygons([Vector(p_) for p_ in c], head_skin(mesh))    # not the whole body: the ray hit the hand
        eye = M @ P["RightEye"].head if "RightEye" in P else M @ P["Head"].head + V(-0.03, -0.08, 0.07)
        o_ = eye + V(-0.3, -KNEEL["ahead"], -KNEEL["below_eye"])
        hit, n, _, _ = t.ray_cast(o_, V(1, 0, 0), 0.5)
        n = n.normalized()
        fing = Vector(KNEEL["fing"])
        fing = (fing - n * fing.dot(n)).normalized()
        Rd = sn.eul(sn.hand_eul("Right", fing, -n))
        Du, Dl = sn.dev(P["RightUpperArm"]), sn.dev(P["RightLowerArm"])
        sup, _, flex, uln = sn.arm_angles("Right", Du, Dl, Rd)
        lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
        soft = [sn.soft_range(v_, lo_, hi_) for v_, (lo_, hi_) in zip((sup, flex, uln), lim)]
        CAL["cheek_ho"] = sn.deg_eul(sn.hand_from_forearm("Right", Du, Dl, *soft))
        # the palm point sits on the palm skin's middle, ~12 mm under it
        CAL["cheek_palm"] = hit + n * (0.012 + off)


# ------------------------------------------------------------------ female: legs to one side, one knee up, reading

LEER = dict(side=-4.0, lean=10.0, yaw=45.0, ankle=(0.22, 0.05, 0.075), foot_yaw=15.0, knee_pole=(0.25, -0.6, 1.0),
            width=0.20, up=0.0, back=0.0, tilt=40.0, curl=0.25, head=(14.0, 0.0, 8.0), neck=(6.0, 0.0, 4.0))
# the yokozuwari's seat and folded right leg (her right hip on the floor, the right shin tucked toward her left),
# the trunk upright without the floor hand (side / lean as YOKO's) and turned toward the raised knee (yaw, deg,
# spread over spine, chest, upper chest), the left knee up with its foot flat on the floor ahead of the right shin
# (ankle: world; foot_yaw: toes out), an open prop book (BOOK) resting on her side of the left knee (bottom edge
# up / back from the knee top, its slope tilt off the floor, pages up to her face), each hand under an outer
# bottom corner (width apart, palm on the back cover, fingers in along it, curl), head down and turned to it.
# First try (knee top 0.49 m, book 4 cm over it and 6 cm toward her at 50 deg, head 22 deg down): the book
# against the face, the helmet's nose in it, fingertips through the pages.
# yaw 15: the right forearm lay across the right breast (squashed 41-65 mm by Sit_Contact); 30: 41 mm, the arm
# 7.5 mm in the trunk; 45: the breast free, only the hip crease under the raised thigh gives (25 vertices).
# Hands 10 cm apart with the fingers pointing in: the fingers of both hands crossed under the book and the
# thumbs came up through the pages; 20 cm apart, fingers mostly up, palms 3 cm under the cover.
# Without a book the two hands holding nothing read as clapping or praying (author: "prop book", 2026-11-25); a
# right hand reaching across to the knee went whole into the chest, and with the swivel the elbows hung straight
# down into the hips: the arms are calibrated with the elbows out (SIT_NOSWIVEL), as calibrate_kneel_f does
BOOK = dict(w=0.115, h=0.165, cover=0.003, pages=0.010, open=160.0)
# one half: width w from the spine, height h, cover and page block thickness (m); open: angle between the halves


def leer_f(S_only=True):
    S = yoko_f()
    for k, f in (("sp", 0.45), ("ch", 0.35), ("uc", 0.2)):
        x, y, z = S[k]
        S[k] = (x, y, z + f * LEER["yaw"])
    for s, sd, sgn in SD:
        S.update({"hp_" + s: CAL["book_" + s], "ho_" + s: CAL["book_ho_" + s], "ep_" + s: (0.8 * sgn, 0.0, -0.6),
                  "cu_" + s: LEER["curl"], "hs_" + s: 0.0, "hk_" + s: 0.0})
    S.update(kw_L=0.0, pk_L=0.0, kp_L=LEER["knee_pole"], fo_L=tuple(V(*LEER["ankle"]) - R["Left"]["ankle"]),
             fr_L=(0, 0, LEER["foot_yaw"]), tf_L=0.0, pl_L=1.0, hd=LEER["head"], nk=LEER["neck"])
    return S


def calibrate_leer_f(rig, mesh):
    """The yokozuwari calibrated with an upright trunk, then the book frame from the posed left knee and chest,
    the palms under its corners (lifted out of the legs by hand_depth), the wrists eased into their range on the
    arms solved with the elbows out."""
    YOKO.update(side=LEER["side"], lean=LEER["lean"])
    for s, sd, sgn in SD:
        CAL.update({"book_" + s: V(0.1 * sgn, 0.4, 0.45), "book_ho_" + s: sn.hand_eul(sd, (0, -0.3, 1), (-sgn, 0, 0))})
    calibrate_yoko_f(rig, mesh)
    os.environ["SIT_NOSWIVEL"] = "1"
    try:
        _book(rig, mesh)
    finally:
        os.environ.pop("SIT_NOSWIVEL", None)


def _book(rig, mesh):
    P, M = rig.pose.bones, rig.matrix_world
    lift = {s: 0.0 for s, _, _ in SD}
    for it in range(6):
        sn.pose(rig, sn.Track([(1, leer_f())]).at(1))
        K = np.concatenate([mesh.co(o)[i] for o, i in mesh.part("knee_L").items()])
        top = Vector(K[int(np.argmax(K[:, 2]))])
        chest = M @ P["UpperChest"].head
        to_me = Vector((chest.x - top.x, chest.y - top.y, 0.0)).normalized()
        across = to_me.cross(Vector((0, 0, 1))).normalized()    # toward her left (z x to_me crossed the hands)
        t = math.radians(LEER["tilt"])     # explicit: an up from cross products put the fingers down
        up = (-to_me * math.cos(t) + Vector((0, 0, math.sin(t)))).normalized()
        pages = (to_me * math.sin(t) + Vector((0, 0, math.cos(t)))).normalized()
        B = top + Vector((0, 0, LEER["up"])) + to_me * LEER["back"]
        CAL["book_frame"] = (B, across, up, pages)
        deep = {}
        for s, sd, sgn in SD:
            if it:
                deep[s] = sn.hand_depth(sd)[0]
                lift[s] += deep[s] + (0.002 if deep[s] > 0 else 0.0)
            palm = (B + across * (sgn * LEER["width"] / 2) + up * 0.04 - pages * 0.03 + Vector((0, 0, lift[s])))
            Rd = sn.eul(sn.hand_eul(sd, (up - across * sgn * 0.3).normalized(), pages))
            Du, Dl = sn.dev(P[sd + "UpperArm"]), sn.dev(P[sd + "LowerArm"])
            sup, _, flex, uln = sn.arm_angles(sd, Du, Dl, Rd)
            lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
            soft = [sn.soft_range(v_, lo_, hi_) for v_, (lo_, hi_) in zip((sup, flex, uln), lim)]
            CAL["book_ho_" + s] = sn.deg_eul(sn.hand_from_forearm(sd, Du, Dl, *soft)) if it else sn.deg_eul(Rd)
            CAL["book_" + s] = palm
        print("leer %d: left knee top %s, hands in legs %s mm, lift %s mm" % (
            it, tuple(round(x, 3) for x in top), {k: round(v * 1000, 1) for k, v in deep.items()},
            {k: round(v * 1000, 1) for k, v in lift.items()}))


def make_book(name="libro_utileria"):
    """An open book, origin at the spine's middle: local X across (her left), Y up the page, Z out of the pages.
    Two halves, each a cover with its page block on it, tilted up from the spine to BOOK open."""
    import bmesh
    if name in bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[name])
    bm = bmesh.new()
    w, h, c, pg = BOOK["w"], BOOK["h"], BOOK["cover"], BOOK["pages"]
    for sg_ in (1.0, -1.0):
        rot = Matrix.Rotation(math.radians(-sg_ * (180.0 - BOOK["open"]) / 2), 4, "Y")
        for mat, (x0, x1, z0, z1, hh) in enumerate(((0.0, w, -c, 0.0, h), (0.002, w - 0.004, 0.0, pg, h - 0.006))):
            vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
            bmesh.ops.scale(bm, vec=(x1 - x0, hh, z1 - z0), verts=vs)
            bmesh.ops.translate(bm, vec=(sg_ * (x0 + x1) / 2, 0.0, (z0 + z1) / 2), verts=vs)
            bmesh.ops.transform(bm, matrix=rot, verts=vs)
            for f in {f for v in vs for f in v.link_faces}:
                f.material_index = mat
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for mn, col in (("libro_tapa", (0.30, 0.12, 0.06, 1)), ("libro_hojas", (0.92, 0.88, 0.76, 1))):
        m = bpy.data.materials.get(mn) or bpy.data.materials.new(mn)
        m.use_nodes = True
        next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = col
        m.diffuse_color = col
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def place_book(rig, mesh):
    """The prop book on the calibrated frame: its bottom edge at the frame's point, held by the palms."""
    B, across, up, pages = CAL["book_frame"]
    ob = make_book()
    Mx = Matrix((across, up, pages)).transposed()
    ob.matrix_world = Matrix.Translation(B + up * (BOOK["h"] / 2)) @ Mx.to_4x4()
    return ob


# ------------------------------------------------------------------ female: sad (knees hugged, forehead on the knees)

TRISTE = dict(curl=20.0, head=30.0, gap=0.003, along=0.35, along_m=0.2, ahead=0.075, elbow=(1.0, -0.3, -0.2), hand_drop=0.1,
              palm=(0.0, 0.0, -1.0))
# the taiiku-zuwari's legs (knees up together) with the back rounded (curl, deg), the arms round the shins (elbows
# out beside the knees), the hands joined ahead of them (along the shins from the knee, ahead of their axis: the
# right palm on the shins with its fingers to her left, the left one over it the other way) and the head bowed
# straight down (head, deg, calibrated) until the forehead (helmet included) rests gap over the knees. The
# author's list says "hugging the knees, head down". First tried as in triste_f.png (forearms crossed on the
# knees, forehead on them): VRoid arms are short, the crossing sat at the chin, and rounding the back put the
# chest 5-8 cm into the hands and forearms.


def head_over(mesh, parts):
    """Lowest point of the head (skin and helmet) over the highest point of the parts under it (m)."""
    H = np.concatenate([mesh.co(o)[np.asarray(mesh.dom[o.name]) == "Head"] for o in mesh.objs])
    B = np.concatenate([mesh.co(o)[i] for p_ in parts for o, i in mesh.part(p_).items()])
    return over(H, B, 0.02)


def calibrate_triste_f(rig, mesh):
    for s in ("R", "L"):
        CAL.pop("hug_" + s, None)
    calibrate_abrazo_f(rig, mesh, TRISTE)
    os.environ["SIT_NOSWIVEL"] = "1"         # elbows out beside the knees (the pole), wrists eased on that arm
    try:
        _hug(rig, mesh)
    finally:
        os.environ.pop("SIT_NOSWIVEL", None)
    prev = None
    for _ in range(10):
        sn.pose(rig, sn.Track([(1, abrazo_f())]).at(1))
        g = head_over(mesh, ("knee_L", "knee_R"))
        print("triste: head %.1f deg, forehead over the knees %.1f mm" % (MOOD["head"], g * 1000))
        if g > 1e8:
            MOOD["head"] += 10.0
            continue
        if abs(g - TRISTE["gap"]) < 0.001:
            break
        slope = (g - prev[1]) / (MOOD["head"] - prev[0]) if prev and abs(MOOD["head"] - prev[0]) > 1e-6 else None
        step = 5.0 if slope is None or abs(slope) < 1e-5 else -(g - TRISTE["gap"]) / slope
        prev = (MOOD["head"], g)
        MOOD["head"] += max(-15.0, min(15.0, step))


def _hug(rig, mesh):
    P = rig.pose.bones
    out = {s: Vector() for s, _, _ in SD}
    for it in range(6):
        if it:
            sn.pose(rig, sn.Track([(1, abrazo_f())]).at(1))
        # the male (thicker legs and greaves): each hand on the front of its own shin, near the knee (along_m);
        # joined in the middle his straight forearms cut the shins' outer front corners (30 mm in, whatever the
        # elbow pole), and at 35-50 % down the shin they still went 14-30 mm in
        joined = w.TAG == "f"
        k = TRISTE["along"] if joined else TRISTE["along_m"]
        Q = [P[sd + "LowerLeg"].head.lerp(P[sd + "Foot"].head, k) for _, sd, _ in SD]
        C = (Q[0] + Q[1]) / 2 + Vector((0, -TRISTE["ahead"], 0))
        for (s, sd, sgn), q in zip(SD, Q):
            if it:
                d, way = sn.hand_depth(sd)
                if d > 0:
                    out[s] += way * (d + 0.003)
            if joined:
                pos = C + (Vector((0, -0.025, 0.025)) if s == "L" else Vector()) + out[s]   # at 2 cm its fingers sank in
            else:
                pos = q + Vector((0, -TRISTE["ahead"], 0)) + out[s]
            Rd = sn.eul(sn.hand_eul(sd, (-sgn, 0.0, -0.2), (0, 1, 0)))     # fingers across, palm to the shins
            if it:
                Du, Dl = sn.dev(P[sd + "UpperArm"]), sn.dev(P[sd + "LowerArm"])
                sup, _, flex, uln = sn.arm_angles(sd, Du, Dl, Rd)
                lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
                soft = [sn.soft_range(v_, lo_, hi_) for v_, (lo_, hi_) in zip((sup, flex, uln), lim)]
                Rd = sn.hand_from_forearm(sd, Du, Dl, *soft)
            CAL["hug_ho_" + s] = sn.deg_eul(Rd)
            CAL["hug_" + s] = pos
        print("hug %d: hands at %s, pushed out of the legs %s mm" % (
            it, tuple(round(x, 3) for x in C), {k: round(v.length * 1000, 1) for k, v in out.items()}))


# ------------------------------------------------------------------ female: legs crossed, one knee up, looking ahead

CRUZ = dict(hip=(0.0, 0.60), pr=(-6.0, 0.0, 0.0), lean=8.0, side=0.0, tilt=10.0, mix=(0.8, 0.5), elbow_at=0.35, elbow_out=0.06,
            arm_r=0.035, thigh_R=-45.0, shin_R=100.0, ankle_L=(0.26, 0.0, 0.075),
            foot_yaw_L=10.0, knee_pole_L=(0.2, -0.6, 1.0), lap_at=0.55, elbow_L=(1.0, 0.0, -0.3),
            fa_L=(-0.5, -0.85, -0.2), arm_gap=0.004, hand_drop=0.9, palm=(-0.3, 0.2, -0.9))
# v1's legs (calibrate_female: knees and feet laid out from the hip joints, the right knee pinned on the floor,
# the left hand on its thigh) with the pelvis upright on both seat bones at hip (x, y) and pr, the right leg
# folded flat across the front (thigh to her right and ahead, deg from straight ahead; shin back across to her
# left, deg from straight back; past 90 its foot goes ahead of the knee, under the raised left knee: at 75 it
# sat under the left thigh by the hip, 19-30 mm in), the left knee up with its foot flat ahead of the right shin (ankle: world), the
# trunk and head upright looking ahead, the left hand on the raised thigh near the knee (v1's lap hand) and the
# right one on the folded right thigh (lap_at along it from the hip; the floor hand of v1 does not reach the
# floor with the trunk upright, VRoid arms are short). Author (2026-11-25), on the right palm on that thigh with
# the arm straight down: "more natural there the elbow and the arm on the thigh" -> the right elbow rests on the
# thigh's top (elbow_at along it from the hip, arm_r over it) and the forearm lies along it toward the knee, the
# hand relaxed past it. VRoid arms are short and that thigh lies on the floor (its top 0.38 m under the shoulder,
# the upper arm 0.24): an elbow on mid-thigh needed the trunk 47 deg to her right, or 55 forward and right. So the
# arm hangs relaxed: the elbow toward the thigh by the hip (elbow_at), as low as the upper arm lets it, the
# forearm down onto the thigh, the hand on it a forearm on; the trunk a little forward and right (tilt, deg,
# split by mix; the neck and head take it back). The left forearm lies over the raised knee's top (fa_L:
# its direction, in and ahead; the contact along it puts the elbow an upper arm from the shoulder, as
# calibrate_abrazo_f; arm_gap over the cop), the hand hanging (hand_drop, palm). v1's lap hand on that thigh,
# steep with the knee up, held the hand up at the chest.


def cruzada_f(S_only=True):
    S = _v1_keys(S_only=True)
    ln = CRUZ["lean"] + CRUZ["mix"][0] * CRUZ["tilt"]   # trunk pitch forward, deg; the head back to level
    sd_ = CRUZ["side"] - CRUZ["mix"][1] * CRUZ["tilt"]   # world-axis y: + toward her left
    S.update(sp=(4 + 0.45 * ln, 0.45 * sd_, 0), ch=(3 + 0.35 * ln, 0.35 * sd_, 0), uc=(1 + 0.2 * ln, 0.2 * sd_, 0),
             nk=(2 - 0.3 * ln, -0.4 * sd_, 0), hd=(3 - 0.5 * ln, -0.5 * sd_, 0), sh_R=(0, 0, 0),
             kw_L=0.0, pk_L=0.0, kp_L=CRUZ["knee_pole_L"], fo_L=tuple(V(*CRUZ["ankle_L"]) - R["Left"]["ankle"]),
             fr_L=(0, 0, CRUZ["foot_yaw_L"]), tf_L=0.0, pl_L=1.0, ep_L=CRUZ["elbow_L"])
    if "lapR" in CAL:
        S.update(hp_R=CAL["lapR"], ho_R=CAL["lapR_ho"], ep_R=CAL["lapR_ep"], cu_R=0.7, hs_R=0.0)
    if "kneeL" in CAL:
        S.update(hp_L=CAL["kneeL"], ho_L=CAL["kneeL_ho"], ep_L=CAL["kneeL_ep"], cu_L=1.0, hs_L=0.0, hk_L=0.0)
    return S


def _fixed_fold(rig, st):
    """calibrate_female's leg search replaced: the folded right leg at CRUZ's angles."""
    sn.FEM["thigh"]["Right"], sn.FEM["shin"]["Right"] = CRUZ["thigh_R"], CRUZ["shin_R"]
    sn.FEM["kz_left"] = 0.08


_fixed_fold.v1 = _fold0
cruzada_f.v1 = _v1_keys          # a reload while sn.keys_female is this one finds v1 through it


def calibrate_cruzada_f(rig, mesh):
    sn.FEM_POSE[0] = "yoko"
    sn.FEM.update(hip=CRUZ["hip"], pr=CRUZ["pr"])
    sn.fold_legs = _fixed_fold
    sn.keys_female = cruzada_f
    for k in ("lapR", "lapR_extra", "kneeL"):
        CAL.pop(k, None)
    sn.calibrate_female(rig, mesh)
    P = rig.pose.bones
    rest = {n: rig.data.bones["Right" + n].head_local for n in ("UpperArm", "LowerArm", "Hand")}
    Lu, Lf = (rest["LowerArm"] - rest["UpperArm"]).length, (rest["Hand"] - rest["LowerArm"]).length
    for it in range(5):                  # the right arm hanging onto the folded right thigh
        sn.pose(rig, sn.Track([(1, cruzada_f())]).at(1))
        a, b = P["RightUpperLeg"].head, P["RightLowerLeg"].head

        def top(t):
            q = a.lerp(b, t)
            return Vector((q.x, q.y, sn.lap_height(rig, mesh, "Right", q) + CRUZ["arm_r"]))
        sh = P["RightUpperArm"].head.copy()
        # out from her side (elbow_out, to her right): toward the thigh by the hip, the upper arm went 53 mm into
        # her waist
        E = sh + (top(CRUZ["elbow_at"]) + Vector((-CRUZ["elbow_out"], 0, 0)) - sh).normalized() * Lu
        lo_, hi_ = CRUZ["elbow_at"], 1.0        # the wrist on the thigh's top a forearm from the elbow
        for _ in range(25):
            m = (lo_ + hi_) / 2
            lo_, hi_ = (m, hi_) if (top(m) - E).length < Lf else (lo_, m)
        W = top((lo_ + hi_) / 2)
        dk = (top(min(1.0, (lo_ + hi_) / 2 + 0.2)) - W).normalized()
        CAL["lapR_ho"] = sn.hand_eul("Right", (dk + Vector((0, 0, -0.1))).normalized(), (0, 0, -1))
        CAL["lapR"] = W + sn.eul(CAL["lapR_ho"]) @ R["Right"]["palm_off"] + Vector((0, 0, CAL.get("lapR_extra", 0.0)))
        CAL["lapR_ep"] = tuple((E - (sh + W) / 2).normalized())
        if it:
            CAL["lapR_extra"] = CAL.get("lapR_extra", 0.0) + sn.hand_depth("Right")[0] * 0.8
        print("cruzada %d: right elbow %.1f mm over the thigh, wrist at %.2f of it" % (
            it, (E.z - top(CRUZ["elbow_at"]).z) * 1000, (lo_ + hi_) / 2))
    lift = 0.04
    for it in range(8):                  # the left forearm over the raised knee
        sn.pose(rig, sn.Track([(1, cruzada_f())]).at(1))
        K = np.concatenate([mesh.co(o)[i] for o, i in mesh.part("knee_L").items()])
        top = Vector(K[int(np.argmax(K[:, 2]))])
        gap = arm_over_knee(rig, mesh, "Left", top, 0.03)
        if it and gap < 1e8:
            lift += CRUZ["arm_gap"] - gap
        sh = P["LeftUpperArm"].head.copy()
        rest = {n: rig.data.bones["Left" + n].head_local for n in ("UpperArm", "LowerArm", "Hand")}
        Lu, Lf = (rest["LowerArm"] - rest["UpperArm"]).length, (rest["Hand"] - rest["LowerArm"]).length
        d = Vector(CRUZ["fa_L"]).normalized()
        Cn = top + Vector((0, 0, lift))
        f = lambda m: (Cn - d * m * Lf - sh).length - Lu      # noqa: E731
        lo_, hi_ = 0.0, 1.0       # sign-agnostic: abrazo's bisection assumes the elbow moves away as `at` grows
        for _ in range(30):
            m = (lo_ + hi_) / 2
            lo_, hi_ = (m, hi_) if (f(m) > 0) == (f(lo_) > 0) else (lo_, m)
        at = (lo_ + hi_) / 2
        if f(0.0) < 0:          # the knee nearer than an upper arm: the upper arm rests on it, the elbow just past
            at = 0.0
            E = sh + (Cn - sh).normalized() * Lu
        else:
            E = sh + (Cn - d * at * Lf - sh).normalized() * Lu
        W = E + d * Lf
        fing = (d + Vector((0, 0, -CRUZ["hand_drop"]))).normalized()
        CAL["kneeL_ho"] = sn.hand_eul("Left", fing, CRUZ["palm"])
        CAL["kneeL"] = W + sn.eul(CAL["kneeL_ho"]) @ R["Left"]["palm_off"]
        CAL["kneeL_ep"] = tuple((E - (sh + W) / 2).normalized())
        print("cruzada %d: left forearm over the knee %.1f mm, rests at %.2f of it, knee top %s" % (
            it, gap * 1000, at, tuple(round(x, 3) for x in top)))
    CAL["seat_y"] = CRUZ["hip"][1]


# ------------------------------------------------------------------ male: one knee up, leaning back on one hand

ECHADO = dict(lean=30.0, spine=0.2, head_back=0.6, look_up=4.0, hand_dir=(0.55, 0.85, 0.0), arm_tilt=10.0, shrug=-12.0, foot_R=(0.0, -0.06, 0.0),
              fa_drop=0.25, arm_gap=0.004, hand_drop=0.5, palm=(0.6, 0.0, -0.8))
# the base male sit (sn.keys_male: right knee up with the forearm over it, left leg out, left hand flat on the
# floor) with the trunk leaned back (lean, deg, from the spine up; the neck and head take it back but look_up) and
# the floor hand behind the hip, fingers back (hand_dir: out and back from under the shoulder; the base's
# (0.8, 0.6) is beside the hip: upright, VRoid's short arms missed a hand behind it by 59 cm). lean is calibrated
# until the straight floor arm stands arm_tilt (deg) from vertical: at lean 18 the shoulder was still an arm over
# the floor and the arm stood plumb, the hand under it; at arm_tilt 25 (lean 42) the shoulder went under the
# raised knee's top and the right arm reached up to it. The floor arm's shoulder shrugs up as it takes the weight
# (shrug: sh_L world y, - up; -10 lifts it 23 mm) and the right foot goes a little ahead (foot_R: the knee lower).
# At arm_tilt 18 the lean still took 44 deg (VRoid arms: shoulder to wrist 0.47 m) and the base's forearm on the
# knee stood up from the thigh to it; so the arm a little off plumb, the hand behind the hips by the lean, and the
# right arm draped over the knee: reaching from the shoulder, the forearm over the cop's top (arm_gap) sloping down
# fa_drop, the hand hanging past it (hand_drop, palm; the base's hand curled forward read as a punch). Author
# (2026-11-26) on the lean taken by the spine over the base's forward curl: "looks odd, make the back straighter"
# -> the back straight (the base's 14 deg of curl gone) and the lean in the pelvis rolled back, the spine taking
# only `spine` of it. Then "the head looks odd now": with the neck and head taking the whole lean back, the neck
# bent 29 deg off the straight chest and the head 14 more (a turtle's). They take head_back of it: the neck near the
# back's line, the face 8 deg up
_keys_m0 = getattr(sn.keys_male, "v1", sn.keys_male)
_hand_dir0 = sn.HAND_DIR


def echado_m(S_only=True):
    S = _keys_m0(S_only=True)
    ln, up = ECHADO["lean"], ECHADO["look_up"]
    k = ECHADO["spine"]
    for key, x0, share in (("sp", 2.0, 0.45), ("ch", 1.0, 0.35), ("uc", 0.0, 0.2)):
        S[key] = (x0 - share * k * ln, *S[key][1:])
    S["pr"] = (-3.0 - (1 - k) * ln, *S["pr"][1:])     # trunk from vertical: pr + spine = -lean, as before
    for k, share in (("nk", 0.4), ("hd", 0.6)):
        S[k] = (S[k][0] + share * (ECHADO["head_back"] * ln - up), *S[k][1:])
    S["sh_L"] = (0, ECHADO["shrug"], 0)
    S["fo_R"] = ECHADO["foot_R"]
    if "drapeR" in CAL:
        S.update(hp_R=CAL["drapeR"], ho_R=CAL["drapeR_ho"], ep_R=CAL["drapeR_ep"], cu_R=0.8, hs_R=0.0, hk_R=0.0)
    return S


echado_m.v1 = _keys_m0


def calibrate_echado_m(rig, mesh):
    sn.keys_male, sn.HAND_DIR = echado_m, ECHADO["hand_dir"]    # calibrate_male poses through the module's names
    P, prev = rig.pose.bones, None
    CAL.pop("drapeR", None)
    try:
        for it in range(6):
            sn.calibrate_male(rig, mesh)
            _drape(rig, mesh)
            sn.pose(rig, sn.Track([(1, echado_m())]).at(1))
            arm = P["LeftHand"].head - P["LeftUpperArm"].head
            tilt = math.degrees(arm.angle(Vector((0, 0, -1))))
            print("echado %d: lean %.1f deg, floor arm %.1f deg from vertical" % (it, ECHADO["lean"], tilt))
            if abs(tilt - ECHADO["arm_tilt"]) < 1.0:
                break
            slope = (tilt - prev[1]) / (ECHADO["lean"] - prev[0]) if prev and abs(ECHADO["lean"] - prev[0]) > 1e-6 else None
            step = 8.0 if slope is None or abs(slope) < 1e-3 else -(tilt - ECHADO["arm_tilt"]) / slope
            prev = (ECHADO["lean"], tilt)
            ECHADO["lean"] += max(-10.0, min(10.0, step))
    finally:
        sn.keys_male, sn.HAND_DIR = _keys_m0, _hand_dir0
    CAL["seat_y"] = sn.SEAT_Y


def _drape(rig, mesh):
    """The right arm over the raised knee: the forearm across the cop's top, the hand hanging past it."""
    P = rig.pose.bones
    rest = {n: rig.data.bones["Right" + n].head_local for n in ("UpperArm", "LowerArm", "Hand")}
    Lu, Lf = (rest["LowerArm"] - rest["UpperArm"]).length, (rest["Hand"] - rest["LowerArm"]).length
    lift = CAL.get("drape_lift", 0.04)
    for it in range(5):
        sn.pose(rig, sn.Track([(1, echado_m())]).at(1))
        K = np.concatenate([mesh.co(o)[i] for o, i in mesh.part("knee_R").items()])
        top = Vector(K[int(np.argmax(K[:, 2]))])
        gap = arm_over_knee(rig, mesh, "Right", top, 0.03)
        if "drapeR" in CAL and gap < 1e8:
            lift += ECHADO["arm_gap"] - gap
        sh = P["RightUpperArm"].head.copy()
        Cn = top + Vector((0, 0, lift))
        h = Cn - sh
        d = Vector((h.x, h.y, 0)).normalized() + Vector((0, 0, -ECHADO["fa_drop"]))
        d.normalize()
        f = lambda m: (Cn - d * m * Lf - sh).length - Lu      # noqa: E731
        lo_, hi_ = 0.0, 1.0
        for _ in range(30):
            m = (lo_ + hi_) / 2
            lo_, hi_ = (m, hi_) if (f(m) > 0) == (f(lo_) > 0) else (lo_, m)
        at = (lo_ + hi_) / 2
        E = sh + (Cn - d * at * Lf - sh).normalized() * Lu
        W = E + d * Lf
        fing = (d + Vector((0, 0, -ECHADO["hand_drop"]))).normalized()
        Rd = sn.eul(sn.hand_eul("Right", fing, ECHADO["palm"]))
        if "drapeR" in CAL:                   # the wrist eased into its range on the forearm as posed
            Du, Dl = sn.dev(P["RightUpperArm"]), sn.dev(P["RightLowerArm"])
            sup, _, flex, uln = sn.arm_angles("Right", Du, Dl, Rd)
            lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
            Rd = sn.hand_from_forearm("Right", Du, Dl, *[sn.soft_range(v_, lo_, hi_)
                                                         for v_, (lo_, hi_) in zip((sup, flex, uln), lim)])
        CAL["drapeR_ho"] = sn.deg_eul(Rd)
        CAL["drapeR"] = W + sn.eul(CAL["drapeR_ho"]) @ R["Right"]["palm_off"]
        CAL["drapeR_ep"] = tuple((E - (sh + W) / 2).normalized())
        print("drape %d: forearm over the knee %.1f mm, rests at %.2f of it (f %.3f)" % (it, gap * 1000, at, f(at)))
    CAL["drape_lift"] = lift


# ------------------------------------------------------------------ male: meditation, legs crossed wide, hands on the knees

LOTO = dict(hip=(0.0, 0.60), pr=(-2.0, 0.0, 0.0), thigh=65.0, shin=(106.0, -80.0), plantar=20.0, sole=(0.0, 1.0, 0.33), toes_yaw=dict(R=0.0, L=45.0),
            reach_hand=0.96, curl=0.45, wrist_at=0.95, arm_gap=0.003, elbow=(0.2, 0.3, -1.0), fing=(0.7, -0.2, -0.3), head=(4.0, 0.0, 0.0),
            neck=(1.0, 0.0, 0.0))
# PoseMy.Art's "male meditation pose" (the mannequin the author pointed to, 2026-11-26; the list said "half lotus",
# but VRoid legs cannot: thigh 0.40 m, shin 0.48, hips 0.18 apart, with a knee open on the floor the foot stays 5-8
# cm short of the other thigh, and the tried compromise read as plain crossed legs with the feet sticking out):
# legs crossed wide and flat, knees out on the floor (thigh: deg from straight ahead, both sides), the feet
# together in front of the groin, the right shin ahead of the left one (shin: deg from straight back, right / left;
# + toward her left; at -80 the left toes went 30 mm into the right thigh by the hip), each foot on its outer edge
# with its toes along its shin toward the other knee (toes_yaw, per side, deg about +Z: the left toes along it went
# 30 mm into the right thigh by the hip; turned ahead it still lies under the right thigh, 30 mm into the cuisse,
# hidden from every side, as the mannequin's foot under its knee: greaves leave no room there) and its sole to the body
# (sole: the sole's facing). The author showed the mannequin's feet: both shins nearly level across, parallel, the
# right one ahead, each foot past the middle toward the other knee; before, at shins (122, -95) with the toes
# turned across, the right foot lay diagonal ahead; pointed along the shin with the sole up and back, its toe
# stuck out at the viewer with its sole showing ("improve the feet a little"), a little pointed (plantar); the back
# straight, the head nearly level (head, neck); the arms reaching out to the knees, the backs of the wrists on them
# as near as the arm reaches (reach_hand of the arm from the shoulder; from wrist_at along the thigh, past the knee
# at 1.05 the hands hung in the air outside it; the forearm's end arm_gap over the leg), palms up, the fingers a little curled (curl; at 1, palms up, they stood up like a claw past the mudra), fingers out and ahead (fing,
# left side; x mirrored), the elbows down by the hips (elbow: the pole, x mirrored). With the elbows out
# (1, 0.3, -0.4) a palm up needed the forearm pronated 76 deg and the wrist bent 60 toward the palm, a twisted
# claw (the author: "the fingers and the arms"); down, the forearm turns palm up itself (supination 81) and the
# hand follows it (flex -15). The mudra after the pose (mudra()).


def loto_m(S_only=True, yaw=None):
    S = _v1_keys(S_only=True)
    S.update(sp=(2, 0, 0), ch=(1, 0, 0), uc=(0, 0, 0), nk=LOTO["neck"], hd=LOTO["head"], sh_R=(0, 0, 0),
             sh_L=(0, 0, 0), tf_L=0.0, tf_R=0.0)
    for s, sd, sgn in SD:
        if "A_" + sd in CAL:             # each foot on its outer edge, toes across
            c, A = R[sd], CAL["A_" + sd]
            along = Vector((A - CAL["K_" + sd]).xy).to_3d().normalized()
            flat = Matrix.Rotation(math.radians((yaw or LOTO["toes_yaw"])[s]), 3, "Z") @ along
            toes = (flat + Vector((0, 0, -math.tan(math.radians(LOTO["plantar"]))))).normalized()
            fr = _foot_turn(toes, LOTO["sole"])
            piv = c["ball"] if fr[0] > 0 else c["heel"]
            S.update({"fo_" + s: tuple(A - piv - sn.eul(fr) @ (c["ankle"] - piv)), "fr_" + s: fr})
        if "lotoH_" + s in CAL:
            S.update({"hp_" + s: CAL["lotoH_" + s], "ho_" + s: CAL["lotoH_ho_" + s], "ep_" + s: CAL["lotoH_ep_" + s],
                      "cu_" + s: LOTO["curl"], "hs_" + s: 0.0, "hk_" + s: 0.0})
    return S


def _fold_loto(rig, st):
    sn.FEM["thigh"].update(Right=-LOTO["thigh"], Left=LOTO["thigh"])
    sn.FEM["shin"].update(Right=LOTO["shin"][0], Left=LOTO["shin"][1])
    sn.FEM["kz_left"] = 0.08


_fold_loto.v1 = _fold0
loto_m.v1 = _v1_keys


def leg_tops(mesh, sd, pts):
    """Top of one leg (skin and armour) under each point: ray straight down; None off it."""
    from mathutils.bvhtree import BVHTree
    trees = []
    for o in mesh.objs:
        c, dom = mesh.co(o), mesh.dom[o.name]
        f = [p_.vertices[:] for p_ in o.data.polygons if dom[p_.vertices[0]] in (sd + "UpperLeg", sd + "LowerLeg")]
        if f:
            trees.append(BVHTree.FromPolygons([Vector(p_) for p_ in c], f))
    out = []
    for q in pts:
        zs = [h[0].z for h in (t.ray_cast(Vector((q[0], q[1], 2.0)), Vector((0, 0, -1)), 3.0) for t in trees)
              if h[0] is not None]
        out.append(max(zs) if zs else None)
    return out


def _foot_turn(t, sole_out):
    """fr turning the standing foot (toes -Y, sole facing -Z) so its toes point t and its sole faces sole_out."""
    t = Vector(t).normalized()
    n = Vector(sole_out)
    n = (n - t * n.dot(t)).normalized()
    A = Matrix((Vector((0, -1, 0)), Vector((0, 0, -1)), Vector((0, -1, 0)).cross(Vector((0, 0, -1))))).transposed()
    B = Matrix((t, n, t.cross(n))).transposed()
    return sn.deg_eul(B @ A.inverted())


def calibrate_loto_m(rig, mesh):
    sn.FEM_POSE[0] = "yoko"
    sn.FEM.update(hip=LOTO["hip"], pr=LOTO["pr"])
    sn.fold_legs = _fold_apoyado    # the left leg a little open (2026-11-27): at 65 / -80 the left knee bent 164 deg,
    # past the gothic cop's Knee_ key (160); the author saw the cop open on `apoyado`, the same legs
    sn.keys_female = loto_m
    for k in [k for k in CAL if k.startswith("loto")]:
        CAL.pop(k)
    sn.calibrate_female(rig, mesh)
    _loto_seat(rig, mesh)
    _loto_hands(rig, mesh)
    CAL["seat_y"] = LOTO["hip"][1]


def _loto_seat(rig, mesh):
    """calibrate_female seats the lowest of buttocks and thighs: with folded thighs by the knees that held the
    buttocks 98 mm up. The buttocks' skin on the floor (the pinned knees slide the pelvis to keep it)."""
    skin = {o: i for o, i in mesh.part("seat").items() if o == mesh.objs[0]}    # the faldar hangs under it
    for _ in range(6):
        sn.pose(rig, sn.Track([(1, loto_m())]).at(1))
        seat = mesh.lowest(skin)[0] - R["floor"]
        CAL["hip_z"] += sn.FLOOR_GAP["seat"] - seat
    print("loto seat: skin %.1f mm, hips z %.3f" % (seat * 1000, CAL["hip_z"]))


def arm_to_leg(mesh, sd, legs=None, bones=None):
    """Nearest distance (m) from a forearm and hand (skin and armour) to its leg (skin and armour). The arm over
    the knee measured within 4 cm of a point read the cuff and left the hands 6 cm over the knees. legs: the legs'
    sides (its own unless given); bones: the arm's bones measured (forearm and hand unless given)."""
    from mathutils.bvhtree import BVHTree
    legs = legs or (sd,)
    lb = [x + b for x in legs for b in ("UpperLeg", "LowerLeg", "Foot")]
    trees, pts = [], []
    for o in mesh.objs:
        c, dom = mesh.co(o), np.asarray(mesh.dom[o.name])
        f = [p_.vertices[:] for p_ in o.data.polygons if dom[p_.vertices[0]] in lb]
        if f:
            trees.append(BVHTree.FromPolygons([Vector(p_) for p_ in c], f))
        pts.extend(c[np.isin(dom, bones or [sd + "LowerArm", sd + "Hand"])][::2])
    best = 1.0
    for v in pts:
        for t in trees:
            hit = t.find_nearest(Vector(v), best)
            if hit[0] is not None:
                best = min(best, hit[3])
    return best


def _loto_hands(rig, mesh, keys=None, prm=None, tag="lotoH_"):
    """The backs of the wrists on the knees (or on the thigh as near them as the arm reaches), palms up. keys,
    prm, tag: the pose, its numbers and its CAL names (loto_m, LOTO, "lotoH_" unless given)."""
    keys, prm = keys or loto_m, prm or LOTO
    P = rig.pose.bones
    for it in range(8):
        sn.pose(rig, sn.Track([(1, keys())]).at(1))
        for s, sd, sgn in SD:
            sh = P[sd + "UpperArm"].head.copy()
            a, b = P[sd + "UpperLeg"].head.copy(), P[sd + "LowerLeg"].head.copy()
            reach = prm["reach_hand"] * R[sd]["arm_len"]
            ts = [prm["wrist_at"] - 0.025 * i for i in range(26)]
            qs = [a.lerp(b, t) + Vector((sgn * prm.get("out", 0.0), 0, 0)) for t in ts]
            for t, q, z in zip(ts, qs, leg_tops(mesh, sd, qs)):
                W = Vector((q.x, q.y, (z if z is not None else q.z) + CAL.get(tag + "up_" + s, 0.035)))
                if (W - sh).length < reach:
                    break
            f = prm["fing"]
            Rd = sn.eul(sn.hand_eul(sd, (sgn * f[0], *f[1:]), (0, 0, 1)))
            if tag + s in CAL:          # the wrist eased into its range on the forearm as posed
                Du, Dl = sn.dev(P[sd + "UpperArm"]), sn.dev(P[sd + "LowerArm"])
                sup, _, flex, uln = sn.arm_angles(sd, Du, Dl, Rd)
                lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
                Rd = sn.hand_from_forearm(sd, Du, Dl, *[sn.soft_range(v_, lo_, hi_)
                                                        for v_, (lo_, hi_) in zip((sup, flex, uln), lim)])
                d_, _ = sn.hand_depth(sd)
                gap = arm_to_leg(mesh, sd)       # the forearm's end and the hand's back resting on the knee
                CAL[tag + "up_" + s] = CAL.get(tag + "up_" + s, 0.035) + (
                    d_ + 0.002 if d_ > 0 else prm["arm_gap"] - gap)
            CAL[tag + "ho_" + s] = sn.deg_eul(Rd)
            CAL[tag + s] = W + sn.eul(CAL[tag + "ho_" + s]) @ R[sd]["palm_off"]
            e = prm["elbow"]
            CAL[tag + "ep_" + s] = (sgn * e[0], *e[1:])
            print(tag + "hands %d %s: wrist at %.2f of the thigh, %s, over the leg %.1f mm" % (
                it, s, t, tuple(round(x, 3) for x in W), CAL.get(tag + "up_" + s, 0.035) * 1000))


def mudra(rig, mesh):
    """Each hand's thumb and index tips touching (the mannequin's mudra), the other fingers as posed: the index
    curled (bisection on its curl) until its tip is a straight thumb from the thumb's base, then the thumb aimed
    at it. Tips are the skin's farthest vertex of each distal bone: the bone tails read 0 mm while the thumb stood
    up 3 cm off the index. Bones only, after the pose (as the reading book): keyed with the fingers."""
    P = rig.pose.bones
    J = w.JOINTS
    body = mesh.objs[0]
    dom = np.asarray(mesh.dom[body.name])

    def tip(name):
        c = mesh.co(body)[dom == name]
        h = np.array(P[name].head)
        return Vector(c[int(np.argmax(((c - h) ** 2).sum(1)))])
    for s, sd, sgn in SD:
        n = (sn.dev(P[sd + "Hand"]) @ Vector((0, 0, -1))).normalized()       # palm normal, posed
        idx = [P[sd + "Index" + j] for j in J]
        th = [P[sd + "Thumb" + j] for j in J]
        base = {pb.name: pb.matrix_basis.copy() for pb in idx}
        for pb in th[1:]:                   # the thumb straight (its rest bend): its reach from the base
            pb.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        Lt = (tip(sd + "ThumbDistal") - th[0].head).length
        axis = (idx[2].head - idx[0].head).normalized().cross(n).normalized()

        def curl(k):
            for pb in idx:
                pb.matrix_basis = base[pb.name].copy()
            bpy.context.view_layer.update()
            for pb, a in zip(idx, MUDRA["index"]):
                w.about(pb, pb.head.copy(), Matrix.Rotation(math.radians(a * k), 3, axis))
            bpy.context.view_layer.update()
            return (tip(sd + "IndexDistal") - th[0].head).length - Lt + MUDRA["press"]
        lo_, hi_ = 0.0, 2.0
        for _ in range(14):
            m = (lo_ + hi_) / 2
            lo_, hi_ = (m, hi_) if curl(m) > 0 else (lo_, m)
        curl((lo_ + hi_) / 2)
        for _ in range(3):                  # rigid aim; the tip is a vertex, not on the bone's axis
            v0 = tip(sd + "ThumbDistal") - th[0].head
            v1 = tip(sd + "IndexDistal") - th[0].head
            w.about(th[0], th[0].head.copy(), v0.rotation_difference(v1).to_matrix())
            bpy.context.view_layer.update()
        print("mudra %s: index curl x%.2f, thumb tip %.1f mm from the index tip" % (
            s, (lo_ + hi_) / 2, (tip(sd + "ThumbDistal") - tip(sd + "IndexDistal")).length * 1000))


MUDRA = dict(index=(45.0, 55.0, 35.0), press=0.004)   # index joint curls (deg) at curl x1; tips pressed (m)


# ------------------------------------------------------------------ female: meditation in seiza, mudra

SEIZA_M = dict(reach_hand=0.96, curl=0.45, wrist_at=0.5, out=0.08, lean=10.0, arm_gap=0.003, elbow=(1.0, 0.6, -0.4),
               fing=(-0.2, -0.9, -0.2), head=(8.0, 0.0, 0.0), neck=(2.0, 0.0, 0.0))
# PoseMy.Art's "female kneeling meditation pose" (render: assets/poses_imgs/2352_full.png): animacion_sentarse's
# seiza (calibrate_seiza, as the approved `rodillas`), the back straight, the head a little bowed (head, neck),
# the arms hanging by the sides, elbows down by the hips (elbow, the pole as the male meditation's: palm up
# without twisting the forearm), the backs of the hands on the thighs toward the knees (wrist_at along the thigh,
# or as near as the arm reaches; arm_gap), palms up with the mudra, fingers ahead and a little in (fing, left side;
# x mirrored). VRoid arms are short: seated on the heels the shoulder is 0.53 m over the thighs and the arm 0.47,
# so the hands reached the thighs near the hips with the arms straight, by the middle of the lap, and the arms went
# 78 mm into the sides of the chest: the hands on the thighs' outer tops (out, m from their line) halfway to the
# knees (wrist_at), the trunk a little forward (lean, deg; the head takes it back) and the elbows out and back
# (elbow): the elbows bend 49 deg and clear the trunk. The male meditation's elbows down by the hips went into it.


def seiza_mudra_f():
    S = sn.seiza_pose(sn.stand())
    ln = SEIZA_M["lean"]
    for k, share in (("sp", 0.45), ("ch", 0.35), ("uc", 0.2)):
        S[k] = (S[k][0] + share * ln, *S[k][1:])
    S.update(hd=(SEIZA_M["head"][0] - 0.6 * ln, *SEIZA_M["head"][1:]),
             nk=(SEIZA_M["neck"][0] - 0.4 * ln, *SEIZA_M["neck"][1:]))
    for s, sd, sgn in SD:
        if "seizaH_" + s in CAL:
            S.update({"hp_" + s: CAL["seizaH_" + s], "ho_" + s: CAL["seizaH_ho_" + s],
                      "ep_" + s: CAL["seizaH_ep_" + s], "cu_" + s: SEIZA_M["curl"], "hs_" + s: 0.0, "hk_" + s: 0.0})
    return S


def calibrate_seiza_mudra_f(rig, mesh):
    sn.FEM_POSE[0] = "seiza"
    sn.calibrate_seiza(rig, mesh)
    CAL["seat_y"] = CAL["K_Right"].y + 0.30
    for k in [k for k in CAL if k.startswith("seizaH_")]:
        CAL.pop(k)
    _loto_hands(rig, mesh, seiza_mudra_f, SEIZA_M, "seizaH_")


# ------------------------------------------------------------------ female: legs crossed, holding the ankles

TOBILLOS = dict(lean=8.0, reach=0.93, side=0.07, ahead=0.01, up=0.025, curl=0.9, arm_gap=0.004, elbow=(0.8, -0.5, -0.8),
                fing=(-0.05, -0.97, 0.0), head=(6.0, 0.0, 0.0), neck=(2.0, 0.0, 0.0), turn=-15.0,
                feet=dict(A_Right=(0.0, -0.342, 0.0), A_Left=(0.02, -0.212, 0.0), K_Right=(0.0, 0.0, 0.118),
                          K_Left=(0.0, 0.0, -0.084)), toes_yaw=dict(R=0.0, L=53.1), elbow_R=(0.8, -0.8, -0.6))
# The feet (2026-11-27, the author: "both feet go through the thighs, it looks ugly... look at the reference"):
# loto_m's feet lay together by the groin, each toe run back under the other thigh by the hip and out behind it
# (~1000 points of one leg inside the other, 58 mm). As the mannequin: each foot on the floor out at the side, the
# left one under the right knee, the right one out past the crossing by the left knee, the right shin on top where
# they cross (two shins at one height meet there: greaves are 10 cm thick). feet: moves (m) of loto_m's calibrated
# ankle (A_) and knee pole (K_, its height lifts that knee) targets; the knees left off the floor (pk 0) so they
# rise over the feet; toes_yaw: as loto_m's. Found by a coordinate search in the author's Blender (points of one leg
# inside the other, depth x6, each toe's distance from under the other knee, knees under 25-27 cm): legs 114 / 31
# points, deepest 11 / 10 mm (greave on greave at the crossing, the left sabot under the right knee), knees 15 / 27
# cm, the left toes 26 mm from under the right knee, the right ones 15 cm short of the left knee (the left knee
# cannot come further forward: thigh 0.38 m). A right knee at 31 cm left 3 mm but read as one knee up. elbow_R: the
# right elbow's pole over the raised right knee (with elbow the forearm guard lay 12 mm in the thigh; 2.6 mm).
# PoseMy.Art's "woman sitting with crossed legs" (render: assets/poses_imgs/5568_full.png): the legs of the
# approved male meditation (loto_m: crossed wide and flat, the right shin ahead, the feet together in front of the
# groin), the trunk bowed forward from the spine up (lean, deg; raised by calibration until each palm is within
# reach of the arm from the shoulder; the neck and head take most of it back), the head turned a little to her
# right (turn, deg about +Z), both palms side by side on top of the shins where they cross (the left foot lies
# hidden under the right thigh, as approved: there is no left ankle to hold, and by the right ankle, by the groin,
# the left thigh held the palms 10-15 cm up; side: each palm's centre from the crossing, m, out to its side; back:
# ahead: m forward of the front shin's ridge there (its highest top in front of the crossing), so the fingers
# hang over its front (centred on the crossing, only the fingertips touched and the palms floated 5 cm up; set
# behind the shins' front edge by 3.5-6 cm, the palm lay behind the shin, the fingertips on the greave's back); up: first palm height over the legs' top, then the palm settled on them
# (arm_gap) and lifted while a finger is in them; the
# lean never under lean, the mannequin's shoulders come forward), palm flat and down, the fingers straight ahead
# and a little in (fing, left side; x mirrored) and curled round the shin's front (curl; with the fingers pointed
# down 0.5-0.8 the hand arched over the greave on its fingertips, the palms 3-5 cm up: level and curled 0.9 the
# palms lie 4-18 mm off it, the wrists bent back 44-56 deg, as a hand flat on a knee), the elbows hanging by the sides
# (elbow: the pole, x mirrored; out (1, 0.1, -0.6) the forearms lay level like wings and the right elbow went 31 mm
# into the waist; down and back (0.4, 0.3, -1) the left one went 76 mm into the back; at (0.6, -0.2, -1) 9 mm;
# at side 0.04 the hands lay crossed into each other; at 0.055, once the left leg opened to 150 deg
# (2026-11-27), the left thumb lay 12 mm into the right hand). Fingers down (-0.15, -0.6,
# -0.75) held the palms 10 cm over the shins with the wrists bent 68 deg, the claw again; at lean 16 the arms bent
# 90 deg (the mannequin's hang nearly straight).


def tobillos_f(S_only=True):
    T = TOBILLOS
    S = loto_m(S_only=True, yaw=T["toes_yaw"] if "tob_feet" in CAL else None)
    if "tob_feet" in CAL:
        S.update(pk_R=0.0, pk_L=0.0)
    ln = CAL.get("tob_lean", T["lean"])
    S.update(sp=(2 + 0.45 * ln, 0, 0), ch=(1 + 0.35 * ln, 0, 0), uc=(0.2 * ln, 0, 0),
             nk=(T["neck"][0] - 0.4 * ln, 0, 0.4 * T["turn"]), hd=(T["head"][0] - 0.5 * ln, 0, 0.6 * T["turn"]))
    for s, sd, sgn in SD:
        if "tobH_" + s in CAL:
            S.update({"hp_" + s: CAL["tobH_" + s], "ho_" + s: CAL["tobH_ho_" + s], "ep_" + s: CAL["tobH_ep_" + s],
                      "cu_" + s: T["curl"], "hs_" + s: 0.0, "hk_" + s: 0.0})
    return S


tobillos_f.v1 = _v1_keys


def calibrate_tobillos_f(rig, mesh):
    sn.FEM_POSE[0] = "yoko"
    sn.FEM.update(hip=LOTO["hip"], pr=LOTO["pr"])
    sn.fold_legs = _fold_apoyado    # the left knee 150, not 164: past the cop key's 160 (as loto_m, 2026-11-27)
    sn.keys_female = tobillos_f
    for k in [k for k in CAL if k.startswith(("loto", "tob"))]:
        CAL.pop(k)
    sn.calibrate_female(rig, mesh)
    _loto_seat(rig, mesh)
    for k, d in TOBILLOS["feet"].items():
        CAL[k] = CAL[k] + Vector(d)
    CAL["tob_feet"] = True
    _grip_ankles(rig, mesh)
    CAL["seat_y"] = LOTO["hip"][1]


def _grip_ankles(rig, mesh):
    """Each palm on the crossed ankle on its side, the trunk bowed until both are within reach."""
    T = TOBILLOS
    P = rig.pose.bones
    for it in range(16):
        sn.pose(rig, sn.Track([(1, tobillos_f())]).at(1))
        worst = 0.0
        (a1, b1), (a2, b2) = [(P[l + "LowerLeg"].head.xy, P[l + "Foot"].head.xy) for l in ("Left", "Right")]
        d1, d2 = b1 - a1, b2 - a2
        u = ((a2 - a1).x * d2.y - (a2 - a1).y * d2.x) / (d1.x * d2.y - d1.y * d2.x)
        cross = (a1 + d1 * u).to_3d()            # where the shins cross, seen from above
        if not 0.0 <= u <= 1.0:     # one shin wholly before the other (the feet out at the sides, 2026-11-27: the
            # "crossing" fell 40 cm out and the lean ran to 104 deg): between them on the body's midline
            hx = (P["LeftUpperLeg"].head.x + P["RightUpperLeg"].head.x) / 2
            cross = ((a1 + d1 * ((hx - a1.x) / d1.x) + a2 + d2 * ((hx - a2.x) / d2.x)) / 2).to_3d()
        for s, sd, sgn in SD:
            sh = P[sd + "UpperArm"].head.copy()
            if "tobE_" + s not in CAL:          # the front shin's ridge in front of the crossing, at this hand
                q0 = cross + Vector((sgn * T["side"], 0, 0))
                qs = [q0 - Vector((0, 0.01 * k, 0)) for k in range(25)]
                tops = [max([z_ for z_ in t_ if z_ is not None] or [None], key=lambda v: v or -1)
                        for t_ in zip(*(leg_tops(mesh, l, qs) for l in ("Left", "Right")))]
                k = max(range(len(qs)), key=lambda k_: tops[k_] or -1.0)
                CAL["tobE_" + s] = qs[k].y
                print("tob %s: front shin's ridge %.0f mm ahead of the crossing, top at %.3f m" % (
                    s, (q0.y - qs[k].y) * 1000, tops[k] or 0.0))
            q = cross + Vector((sgn * T["side"], 0, 0))
            q.y = CAL["tobE_" + s] - T["ahead"]
            zs = [z_ for z_ in (leg_tops(mesh, l, [q])[0] for l in ("Left", "Right")) if z_ is not None]
            z = max(zs) if zs else None
            leg = "crossing"
            up = CAL.get("tobH_up_" + s, T["up"])
            Pm = Vector((q.x, q.y, (z if z is not None else q.z) + up))
            worst = max(worst, (Pm - sh).length / R[sd]["arm_len"])
            f = T["fing"]
            Rd = sn.eul(sn.hand_eul(sd, (sgn * f[0], *f[1:]), (0, 0, -1)))
            if "tobH_" + s in CAL:           # the wrist eased into its range on the forearm as posed
                Du, Dl = sn.dev(P[sd + "UpperArm"]), sn.dev(P[sd + "LowerArm"])
                sup, _, flex, uln = sn.arm_angles(sd, Du, Dl, Rd)
                lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
                Rd = sn.hand_from_forearm(sd, Du, Dl, *[sn.soft_range(v_, lo_, hi_)
                                                        for v_, (lo_, hi_) in zip((sup, flex, uln), lim)])
                d_, _ = sn.hand_depth(sd)
                gap = arm_to_leg(mesh, sd, ("Left", "Right"), [sd + "Hand"])     # the palm, not the fingers
                CAL["tobH_up_" + s] = up + (d_ + 0.002 if d_ > 0 else 0.5 * (T["arm_gap"] - gap))  # halved: the
                # palm down by its whole gap put the fingers into the shin, the next round lifted it out: 15-62 mm
            CAL["tobH_ho_" + s] = sn.deg_eul(Rd)
            CAL["tobH_" + s] = Pm
            e = T.get("elbow_" + s, T["elbow"])
            CAL["tobH_ep_" + s] = (sgn * e[0], *e[1:])
            print("tob %d %s: palm on the %s %s, over its top %.1f mm, reach %.2f of the arm" % (
                it, s, leg, tuple(round(x, 3) for x in Pm), up * 1000, (Pm - sh).length / R[sd]["arm_len"]))
        ln = CAL.get("tob_lean", T["lean"])
        CAL["tob_lean"] = max(T["lean"], ln + max(-3.0, min(6.0, (worst - T["reach"]) * 50.0)))
        print("tob %d: lean %.1f -> %.1f deg (worst reach %.2f)" % (it, ln, CAL["tob_lean"], worst))
    for it in range(4):                  # lift only, until no finger is in the legs
        sn.pose(rig, sn.Track([(1, tobillos_f())]).at(1))
        for s, sd, sgn in SD:
            d_, _ = sn.hand_depth(sd)
            if d_ > 0.001:
                CAL["tobH_up_" + s] += d_ + 0.002
                CAL["tobH_" + s] = CAL["tobH_" + s] + Vector((0, 0, d_ + 0.002))
            print("tob lift %d %s: finger in the legs %.1f mm" % (it, s, d_ * 1000))


# ------------------------------------------------------------------ male: legs crossed, leaning back on the left hand

APOYADO = dict(lean=20.0, side_k=0.6, spine=0.2, head_back=0.6, look_up=20.0, turn=15.0, shrug=-8.0,
               hand_dir=(0.85, 0.55, 0.0), fing_L=(0.95, -0.3, 0.0),
               reach_hand=0.96, wrist_at=0.8, up=0.03, arm_gap=0.004, curl=0.15, fing=(-0.3, -0.95, -0.05),
               elbow=(-0.8, 0.3, -0.6), thigh_L=58.0, shin_L=-88.0)
# PoseMy.Art 5567 (render: assets/poses_imgs/5567_full.png; the cushion left out): the approved meditation's legs
# (loto_m), the trunk leaned back (lean, deg) and a little to his left (side_k of it, a side bend of the spine) onto
# the left hand, flat on the floor straight down the arm from the shoulder, out and back (hand_dir), the fingers
# out and a little ahead (fing_L). The back lean is the pelvis rolled back (the spine takes only `spine`: echado's
# rule), the neck and head take head_back of it back and look up (look_up) and a little to his left (turn). The
# floor arm's shoulder shrugs up. A lean calibrated toward a floor arm 10 deg off plumb (as echado) swung 15-36 deg:
# at 15 the arm already stands 15-18 deg off, the mannequin's look; so lean is fixed. The right hand rests palm down
# on the right thigh toward the knee, as near it as the arm reaches (wrist_at along the thigh, reach_hand of the
# arm), fingers ahead and out (fing), elbow out and back (elbow: the pole): the mannequin's hand lies on the ankle
# by its knee, out of VRoid's reach. The palm settles as tobillos' (palm only, half steps, then lift only).
# The left leg opens a little (thigh_L, shin_L, deg as LOTO's): with loto_m's 65 / -80 the left knee bent 164 deg,
# past the gothic cop's Knee_ key (built to 160; at 164 the cop pinched and the lames' rims stood out like fins;
# without the key it folded open, the author saw it).


def apoyado_m(S_only=True):
    S = loto_m(S_only=True)
    A = APOYADO
    ln = CAL.get("apo_lean", A["lean"])
    sd_, k, hb = A["side_k"] * ln, A["spine"], A["head_back"]
    for key, share in (("sp", 0.45), ("ch", 0.35), ("uc", 0.2)):
        x, y, z = S[key]
        S[key] = (x - share * k * ln, y + share * sd_, z)
    S["pr"] = (LOTO["pr"][0] - (1 - k) * ln, *LOTO["pr"][1:])
    for key, share in (("nk", 0.4), ("hd", 0.6)):
        x0 = LOTO["neck" if key == "nk" else "head"][0]
        S[key] = (x0 + share * (hb * ln - A["look_up"]), -share * hb * sd_, share * A["turn"])
    S["sh_L"] = (0, A["shrug"], 0)
    if "apoL" in CAL:
        S.update(hp_L=CAL["apoL"], ho_L=CAL["apoL_ho"], ep_L=(0.3, 1.0, 0.1), cu_L=0.05, hs_L=0.0, hk_L=0.0)
    if "apoH_R" in CAL:
        S.update(hp_R=CAL["apoH_R"], ho_R=CAL["apoH_ho_R"], ep_R=CAL["apoH_ep_R"], cu_R=A["curl"], hs_R=0.0, hk_R=0.0)
    return S


apoyado_m.v1 = _v1_keys


def _fold_apoyado(rig, st):
    _fold_loto(rig, st)
    sn.FEM["thigh"]["Left"], sn.FEM["shin"]["Left"] = APOYADO["thigh_L"], APOYADO["shin_L"]


_fold_apoyado.v1 = _fold0


def calibrate_apoyado_m(rig, mesh):
    sn.FEM_POSE[0] = "yoko"
    sn.FEM.update(hip=LOTO["hip"], pr=LOTO["pr"])
    sn.fold_legs = _fold_apoyado
    sn.keys_female = apoyado_m
    for k in [k for k in CAL if k.startswith(("loto", "apo"))]:
        CAL.pop(k)
    sn.calibrate_female(rig, mesh)
    _apoyado_floor(rig, mesh)
    _apoyado_rest(rig, mesh)
    CAL["seat_y"] = LOTO["hip"][1]


def _apoyado_floor(rig, mesh):
    """Seat skin on the floor and the left hand flat on it, straight down the arm from the shoulder."""
    A, P, body = APOYADO, rig.pose.bones, mesh.objs[0]
    skin = {o: i for o, i in mesh.part("seat").items() if o == body}
    CAL["apoL_ho"] = sn.hand_eul("Left", A["fing_L"], (0, 0, -1))
    hz = 0.03
    for it in range(8):
        sn.pose(rig, sn.Track([(1, apoyado_m())]).at(1))
        seat = mesh.lowest(skin)[0] - R["floor"]
        CAL["hip_z"] += sn.FLOOR_GAP["seat"] - seat
        sh = P["LeftUpperArm"].head.copy()
        if "apoL" in CAL:
            hl = mesh.lowest({o: i[np.isin(mesh.dom[o.name][i], ["LeftHand", "LeftThumbProximal"])]
                              for o, i in mesh.part("hand_L").items()})[0] - R["floor"]
            hz += sn.FLOOR_GAP["hand"] - hl
            sn.level_hand(mesh, body, "Left", "apoL_ho")
            tilt = math.degrees((P["LeftHand"].head - sh).angle(Vector((0, 0, -1))))
            print("apoyado %d: floor arm %.1f deg from vertical, seat %.1f mm, hand %.1f mm" % (
                it, tilt, seat * 1000, hl * 1000))
        reach = sn.HAND_REACH * R["Left"]["arm_len"]
        flat = math.sqrt(max(0.0, reach ** 2 - (sh.z - hz) ** 2))
        wrist = Vector((sh.x, sh.y, hz)) + Vector(A["hand_dir"]).normalized() * flat
        CAL["apoL"] = wrist + sn.eul(CAL["apoL_ho"]) @ R["Left"]["palm_off"]


def _apoyado_rest(rig, mesh):
    """The right palm down on the right thigh, as near the knee as the arm reaches."""
    A, P, sd = APOYADO, rig.pose.bones, "Right"
    up, t = A["up"], None
    for it in range(10):
        sn.pose(rig, sn.Track([(1, apoyado_m())]).at(1))
        sh = P[sd + "UpperArm"].head.copy()
        a, b = P[sd + "UpperLeg"].head.copy(), P[sd + "LowerLeg"].head.copy()
        if t is None:                    # the point along the thigh, chosen once (moving it made the hand hop)
            for t in [A["wrist_at"] - 0.025 * i for i in range(26)]:
                q = a.lerp(b, t)
                z = leg_tops(mesh, sd, [q])[0]
                if (Vector((q.x, q.y, (z or q.z) + up)) - sh).length < A["reach_hand"] * R[sd]["arm_len"]:
                    break
        q = a.lerp(b, t)
        z = leg_tops(mesh, sd, [q])[0]
        W = Vector((q.x, q.y, (z if z is not None else q.z) + up))
        hd = Vector(A["fing"][:2]).normalized().to_3d()      # the hand along the slope from the thigh to the cop
        z2 = leg_tops(mesh, sd, [q + hd * 0.15])[0]
        fing = hd + Vector((0, 0, (z2 - W.z + up) / 0.15 if z2 is not None and z is not None else A["fing"][2]))
        Rd = sn.eul(sn.hand_eul(sd, fing.normalized(), (0, 0, -1)))
        if "apoH_R" in CAL:              # the wrist eased into its range on the forearm as posed
            Du, Dl = sn.dev(P[sd + "UpperArm"]), sn.dev(P[sd + "LowerArm"])
            sup, _, flex, uln = sn.arm_angles(sd, Du, Dl, Rd)
            lim = (sn.WRIST["sup"], sn.WRIST["flex"], (-sn.WRIST["radial"], sn.WRIST["ulnar"]))
            Rd = sn.hand_from_forearm(sd, Du, Dl, *[sn.soft_range(v_, lo_, hi_)
                                                    for v_, (lo_, hi_) in zip((sup, flex, uln), lim)])
            d_, _ = sn.hand_depth(sd)
            gap = arm_to_leg(mesh, sd, ("Left", "Right"), [sd + "Hand"])    # the palm, not the fingers
            up += d_ + 0.001 if d_ > 0.0025 else 0.5 * (A["arm_gap"] - gap)    # a finger 2.5 mm in is a touch
            print("apoyado rest %d: wrist at %.2f of the thigh, palm %.1f mm off, finger in %.1f mm, up %.1f mm" % (
                it, t, gap * 1000, d_ * 1000, up * 1000))
        W = Vector((q.x, q.y, (z if z is not None else q.z) + up))
        CAL["apoH_ho_R"] = sn.deg_eul(Rd)
        CAL["apoH_R"] = W + sn.eul(CAL["apoH_ho_R"]) @ R[sd]["palm_off"]
        CAL["apoH_ep_R"] = A["elbow"]
    for it in range(4):                  # lift only, until no finger is in the legs
        sn.pose(rig, sn.Track([(1, apoyado_m())]).at(1))
        d_, _ = sn.hand_depth(sd)
        if d_ > 0.0025:
            CAL["apoH_R"] = CAL["apoH_R"] + Vector((0, 0, d_ + 0.001))
        print("apoyado lift %d: finger in the legs %.1f mm" % (it, d_ * 1000))


VARIANTS = dict(
    m=dict(picnic=(calibrate_picnic_m, picnic_m), triste=(calibrate_triste_f, abrazo_f),
           cruzada=(calibrate_cruzada_f, cruzada_f), echado=(calibrate_echado_m, echado_m),
           meditacion=(calibrate_loto_m, loto_m, mudra), apoyado=(calibrate_apoyado_m, apoyado_m)),
    f=dict(abrazo=(calibrate_abrazo_f, abrazo_f), triste=(calibrate_triste_f, abrazo_f), yoko=(calibrate_yoko_f, yoko_f),
           rodillas=(calibrate_kneel_f, kneel_f), cruzada=(calibrate_cruzada_f, cruzada_f), leer=(calibrate_leer_f, leer_f, place_book),
           meditacion=(calibrate_seiza_mudra_f, seiza_mudra_f, mudra),
           tobillos=(calibrate_tobillos_f, tobillos_f)),
)


# ------------------------------------------------------------------ main

def gothic_knee_keys(ob, body, rig):
    """The gothic knee cops with gotica_piernas' Knee_L/R key and deep lames (2026-11-26), built here in the open kit
    over the old piece. Without it the cop folds open past ~120 deg (crossed legs: 141 / 165; the author saw it).
    shortcut: gotica_conjunto_m.blend (11-22) predates the key; drop this once the gothic legs and set are rebuilt."""
    rod = ob.get("gotica_rodilleras_m")
    if rod is None or (rod.data.shape_keys and "Knee_L" in rod.data.shape_keys.key_blocks):
        return
    import contextlib
    import gotica_piernas as gpn
    wm = bpy.context.window_manager
    area = next((a for w_ in (wm.windows if wm else []) for a in w_.screen.areas if a.type == "VIEW_3D"), None)
    with (bpy.context.temp_override(window=wm.windows[0], area=area,       # the MCP runs without a window context:
                                    region=next(r for r in area.regions if r.type == "WINDOW"))   # world_uv selects
          if area else contextlib.nullcontext()):
        _gothic_knee_build(ob, body, rig, rod, gpn)


def _gothic_knee_build(ob, body, rig, rod, gpn):
    gpn.al.UNDER[:] = [ob["gotica_pantalon_m"]]
    gpn.ab.UNDER[:] = [ob["gotica_camisa_m"]]
    mats = list(ob[gpn.gp.NAME].data.materials[:3])
    old_mats = list(rod.data.materials)
    rod.name = "gotica_rodilleras_viejas"
    T, Kc, _ = gpn.frames(rig, body)
    over, fst, kst = [ob["gotica_faldar_m"]], gpn.FALDAR, gpn.RODILLERA
    new = gpn.ab.finish(gpn.knee(T, Kc, gpn.al.tasset_bottom(T, fst), over, kst, mats), "gotica_rodilleras_m",
                        body, rig, True)
    deep = gpn.ab.finish(gpn.knee(T, Kc, gpn.al.tasset_bottom(T, fst), over, kst, mats, deep=True),
                         "gotica_rodilleras_hondo_m", body, rig, False)
    assert len(deep.data.vertices) == len(new.data.vertices)
    slide = np.array([b.co - a.co for a, b in zip(new.data.vertices, deep.data.vertices)])
    bpy.data.objects.remove(deep)
    fl.knee_keys(new, rig, extra=slide)
    gpn.gb.weighted(new)
    for c in rod.users_collection:       # where the old piece lived
        if new.name not in c.objects:
            c.objects.link(new)
    for c in list(new.users_collection):
        if c not in rod.users_collection:
            c.objects.unlink(new)
    print("materials old %s new %s" % ([m.name for m in old_mats if m], [m.name for m in new.data.materials if m]))
    print("gothic knees rebuilt with Knee_L/R: %d verts (old %d), deep slide up to %.4f m" % (
        len(new.data.vertices), len(rod.data.vertices), np.linalg.norm(slide, axis=1).max()))
    bpy.data.objects.remove(rod)


def female_knee_keys(ob, rig):
    """The female knees from rodilleras_f.blend (2026-11-26: Knee_ key at 120 deg, lames sliding deep under the cop)
    over the kit's older piece, whose 90-deg key the new rule (sec) over-turned: on crossed legs the cops ballooned
    and the mail showed between cop and lames.
    shortcut: falda_larga_v3.blend (11-25) predates it; drop this once the kit is rebuilt."""
    rod = next((o for o in ob if o.type == "MESH" and o.name.startswith(w.KNEES)), None)   # "rodilleras_f.001"
    kb = rod.data.shape_keys.key_blocks if rod is not None and rod.data.shape_keys else {}
    if rod is None or "Knee_L" not in kb or kb["Knee_L"].slider_max > 2.0:
        return
    name = rod.name
    with bpy.data.libraries.load(os.path.join(ap.OUT, "rodilleras_f.blend")) as (src, dst):
        dst.objects = ["rodilleras_f"]
    new = dst.objects[0]
    stray = {new.parent} | {m.object for m in new.modifiers if m.type == "ARMATURE"}
    new.parent = rig
    for m in new.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    for i, m in enumerate(new.data.materials):      # the kit's own materials (same names, loaded as .001)
        base = m.name.rsplit(".", 1)[0] if m and m.name[-4:-3] == "." and m.name[-3:].isdigit() else None
        if base and bpy.data.materials.get(base):
            new.data.materials[i] = bpy.data.materials[base]
    for c in rod.users_collection:
        c.objects.link(new)
    print("female knees from rodilleras_f.blend: %d verts (old %d), keys %s" % (
        len(new.data.vertices), len(rod.data.vertices), [k.name for k in new.data.shape_keys.key_blocks][-4:]))
    bpy.data.objects.remove(rod)
    new.name = name
    for o in stray:
        if o is not None and o is not rig and not o.users_collection:
            bpy.data.objects.remove(o)


def setup(sx, load=True):
    """animacion_sentarse.main's opening: the kit, the standing reference and the meshes. load=False: the kit is
    already open (in the author's Blender through the MCP, opened by its own call)."""
    for k, v in sn.SEX[sx].items():
        setattr(w, k, v)
    R["arm_open"] = w.ARM_OPEN
    path = os.path.join(ap.OUT, w.KIT + ".blend")
    print("kit:", path, "saved", time.ctime(os.path.getmtime(path)))
    if load:
        bpy.ops.wm.open_mainfile(filepath=path)
    ob = bpy.data.objects
    for o in list(ob):
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    w.BODY_OB = body
    sn.BODY_RIG[0] = rig
    if sx == "m":
        gothic_knee_keys(ob, body, rig)
    else:
        female_knee_keys(ob, rig)
    skirt = ob[w.SKIRT]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith(w.BOOT))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if w.HEELS:
        fl.TACON_JSON = os.path.join(w.OUT, "tacon_medido.json")
        fl.heel_lift(body, rig)
    sn.capture(rig, boot)
    for s, sd, _ in SD:
        R[sd]["ho"] = sn.deg_eul(R[sd]["hand_now"] @ R[sd]["hand_rest"].inverted())
    cloth = sx == "f"
    objs = [body] + [o for o in ob if o.type == "MESH" and o not in (body, skirt)] + ([] if cloth else [skirt])
    mesh = sn.Mesh(objs, skirt if cloth else None)
    sn.MESH[0] = mesh
    # every pose here sits on the floor: the seated-glutes key on, so the seat is measured on flattened buttocks
    moved = sg.add_key(objs, rig.matrix_world @ rig.data.bones["Hips"].head_local)
    sg.set_value(objs, 1.0)
    print("seated glutes key:", {k: round(v * 1000, 1) for k, v in moved.items()}, "mm")
    print("hip pieces following the thighs (vertices):", sg.belt_follows_thighs(objs, rig))
    return rig, mesh, skirt, body, boot


def arm_in_trunk(rig, mesh, sd):
    """Deepest point of an arm (skin and armour; past the shoulder joint's 10 cm) under the trunk's skin (m), and
    where. Inside by the nearest trunk face's normal within 8 cm. The pose reports measured arms against the legs
    only: a right arm reaching across to the left knee went whole into the chest and the author saw it first."""
    from mathutils.bvhtree import BVHTree
    body = mesh.objs[0]
    c, dom = mesh.co(body), mesh.dom[body.name]
    trunk = np.isin(dom, ["Hips", "Spine", "Chest", "UpperChest"]) | np.char.find(dom.astype(str), "Bust") >= 0
    skin = [m is not None and "_SKIN" in m.name for m in body.data.materials]
    t = BVHTree.FromPolygons([Vector(p_) for p_ in c], [p_.vertices[:] for p_ in body.data.polygons
                                                        if trunk[p_.vertices[0]] and skin[p_.material_index]])
    sh = rig.pose.bones[sd + "UpperArm"].head
    deep, at = 0.0, None
    for o in mesh.objs:
        dm = mesh.dom[o.name]
        arm = np.array([d.startswith(sd) and not d.endswith(("Shoulder", "UpperLeg", "LowerLeg", "Foot", "Toes", "Eye"))
                        and "Bust" not in d for d in dm])        # LeftBust1 / LeftEye are not the arm
        for p_ in mesh.co(o)[arm][::2]:
            v = Vector(p_)
            if (v - sh).length < 0.10:        # the armpit: at 7 cm the standing rest pose read 66 mm in
                continue
            loc, nor, _, d = t.find_nearest(v, 0.08)
            if loc is not None and (v - loc).dot(nor) < 0 and d > deep:
                deep, at = d, (o.name, tuple(round(x, 3) for x in v))
    return deep, at


def pose_report(rig, mesh, name):
    P = rig.pose.bones
    for s, sd, _ in SD:
        aa = sn.arm_angles(sd, *(sn.dev(P[sd + n]) for n in ("UpperArm", "LowerArm", "Hand")))
        bend = math.degrees((P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head).angle(
            P[sd + "Foot"].head - P[sd + "LowerLeg"].head))
        print("%s %s: knee %.0f deg; supination %.0f, wrist twist %.0f, flex %.0f, ulnar %.0f (excess %.1f); "
              "hand in legs %.1f mm" % (name, sd, bend, *aa, sn.wrist_excess(aa), sn.hand_depth(sd)[0] * 1000))
        deep, at = arm_in_trunk(rig, mesh, sd)
        print("   %s arm in the trunk %.1f mm %s" % (sd, deep * 1000, at or ""))
        n = (sn.dev(P[sd + "Hand"]) @ Vector((0, 0, -1))).normalized()
        f = (P[sd + "MiddleProximal"].head - P[sd + "Hand"].head).normalized()
        t = (P[sd + "ThumbDistal"].head - P[sd + "Hand"].head).normalized()
        fa = (P[sd + "Hand"].head - P[sd + "LowerArm"].head).normalized()
        print("   %s hand (world, +X left, -Y front): palm faces %s, fingers %s, thumb %s, forearm %s" % (
            sd, *(tuple(round(x, 2) for x in v) for v in (n, f, t, fa))))
    for part in ("seat", "foot_L", "foot_R", "knee_L", "knee_R"):
        z, where = mesh.lowest(mesh.part(part))
        print("   lowest %-7s %+.1f mm (%s)" % (part, (z - R["floor"]) * 1000, where))
    b = [sn.bases_of(rig)]
    sn.limb_gap(rig, mesh, b, name, step=1)
    sn.leg_pen(rig, mesh, b, name, step=1)
    print("IK misses: arm %.1f mm, leg %.1f mm" % (sn.STATS["arm"] * 1000, sn.STATS["leg"] * 1000))


def main(args):
    sx = next(a for a in args if a in VARIANTS)
    var = next(a for a in args if a in VARIANTS[sx])
    w.OUT = os.path.join(sn.ANIM, "sentarse_variantes", sx, var)
    os.makedirs(w.OUT, exist_ok=True)
    rig, mesh, skirt, body, boot = setup(sx)
    cal, make = VARIANTS[sx][var][:2]
    cal(rig, mesh)
    S = make()
    sn.STATS.update(arm=0.0, leg=0.0, pin=0.0)
    sn.pose(rig, sn.Track([(1, S)]).at(1))
    fl.drive_sit_keys(rig, mesh.objs)    # kit joint keys (Knee_, Elbow_) as Unity sets them: else the cops sink
    sg.contact_key(mesh.objs, rig)      # belly and breasts give way where this pose presses limbs into them
    if len(VARIANTS[sx][var]) > 2:       # a prop the pose holds (the reading book)
        VARIANTS[sx][var][2](rig, mesh)
    pose_report(rig, mesh, var)
    b0 = sn.bases_of(rig)
    if "pose" in args:
        nothing = lambda: None  # noqa: E731
        piv = V(0, CAL.get("seat_y", 0.5) * 0.6, 0.45)
        views = [("frente", 0, piv, 1.4), ("perfil", -90, piv, 1.4), ("tres_cuartos", -40, piv, 1.4),
                 ("atras_34", -150, piv, 1.4), ("brazo_izq", -70, V(0.2, 0.3, 0.45), 0.7),
                 ("mano_izq_frente", 0, "LeftHand", 0.35), ("mano_izq_fuera", -90, "LeftHand", 0.35),
                 ("mano_izq_dentro", 90, "LeftHand", 0.35), ("mano_izq_34", -40, "LeftHand", 0.35)]
        if sx == "f":                  # without the skirt, then the skirt on its bones (Sit keys as Unity)
            skirt.hide_render = True
            sn.closeups(rig, [(b0, nothing)], [1], var + "_sin_falda", views)
            skirt.hide_render = False
            sit = lambda: fl.drive_sit_keys(rig, [skirt])  # noqa: E731
            sn.closeups(rig, [(b0, sit)], [1], var + "_falda_huesos", views[:3])
        else:
            sn.closeups(rig, [(b0, nothing)], [1], var, views)
        w.set_bases(rig, b0)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(w.OUT, "%s_pose.blend" % var), copy=True)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
