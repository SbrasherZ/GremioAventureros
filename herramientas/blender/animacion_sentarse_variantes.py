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
from mathutils import Vector  # noqa: E402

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

ABRAZO = dict(seat_y=0.62, pelvis=-20.0, comp=1.0, feet_x=0.05, toes_out=6.0, lean=6.0, knee_gap=0.004, arm_gap=0.004,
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
        kp_R=(-0.15, -0.6, 1.0), pl_R=1.0,
        fo_L=(ABRAZO["feet_x"] - R["Left"]["ankle"].x, 0.0, 0.0), fr_L=(0, 0, ABRAZO["toes_out"]), tf_L=0.0,
        kp_L=(0.15, -0.6, 1.0), pl_L=1.0,
    )
    for s, sd, _ in SD:
        S.update({"hp_" + s: C["palm_" + s], "ho_" + s: C["ho_" + s], "ep_" + s: C["ep_" + s], "cu_" + s: 1.0,
                  "hs_" + s: 0.0, "hk_" + s: 0.0})
    return S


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


def calibrate_abrazo_f(rig, mesh):
    """Seat on the floor; the right forearm across its knee top, the left across its own on top of the right; per
    arm the contact share along the forearm (bisection) puts the elbow an upper arm from the shoulder; hands
    hanging."""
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
            fing = (d + Vector((0, 0, -ABRAZO["hand_drop"]))).normalized()
            CAL["ho_" + s] = sn.hand_eul(sd, fing, (ABRAZO["palm"][0] * sgn, *ABRAZO["palm"][1:]))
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


VARIANTS = dict(
    m=dict(picnic=(calibrate_picnic_m, picnic_m)),
    f=dict(abrazo=(calibrate_abrazo_f, abrazo_f)),
)


# ------------------------------------------------------------------ main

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


def pose_report(rig, mesh, name):
    P = rig.pose.bones
    for s, sd, _ in SD:
        aa = sn.arm_angles(sd, *(sn.dev(P[sd + n]) for n in ("UpperArm", "LowerArm", "Hand")))
        bend = math.degrees((P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head).angle(
            P[sd + "Foot"].head - P[sd + "LowerLeg"].head))
        print("%s %s: knee %.0f deg; supination %.0f, wrist twist %.0f, flex %.0f, ulnar %.0f (excess %.1f); "
              "hand in legs %.1f mm" % (name, sd, bend, *aa, sn.wrist_excess(aa), sn.hand_depth(sd)[0] * 1000))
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
    cal, make = VARIANTS[sx][var]
    cal(rig, mesh)
    S = make()
    sn.STATS.update(arm=0.0, leg=0.0, pin=0.0)
    sn.pose(rig, sn.Track([(1, S)]).at(1))
    sg.contact_key(mesh.objs, rig)       # belly and breasts give way where this pose presses limbs into them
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
