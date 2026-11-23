"""Walk cycle for the female kit, second attempt from scratch: driven by where the feet go, not by joint angles.

The first try (animacion_caminata.py) swung the hip and knee by sine curves and read the feet off the result:
the planted foot slid and the swing foot made two arcs. Here each foot follows a planned path and a two-bone
IK puts the leg on it, then the pose is baked to plain FK keys (Humanoid takes only bone rotations):

  stance (60 %): the heeled boot sits flat at its standing pose and the ground carries it back at a constant
      speed (in-place walk, a treadmill). It lands a little toe-up on the heel tip, rolls flat, and in the last
      part the heel rises about the toe joint while the toes stay flat on the floor.
  swing (40 %): Hermite curve from toe-off to the next landing, with the end speeds of the stance so nothing
      kinks, plus a lift for clearance. The toes relax back in the first part.
  pelvis: height from what the legs can reach (a soft bob, lowest at double support), sway and hip drop
      over the stance foot, yaw with the stepping leg; the spine undoes it and the chest turns the other
      way, the head stays facing forward. Arms swing opposite to the legs, a little late.

Opens salida/Armaduras/falda_larga_v<seed>.blend like the first try; writes under salida/Animaciones/ik/
(ignored by git) and docs/galeria/animacion/caminata_ik*.

  blender -b --factory-startup --python animacion_caminata_ik.py -- [seed] [nosim] [video] [export] [compare]
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
PLUGIN = os.path.expanduser("~/.claude/plugins/marketplaces/blender-agent-skills/skills/blender-animation/scripts")
sys.path.insert(0, PLUGIN)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import femenina_faldas_largas as fll  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import loop_check  # noqa: E402
import personajes_galeria as pg  # noqa: E402

FPS, CYCLE = 30, 30             # one stride per second (two steps), frame CYCLE + 1 repeats frame 1
ST = 18                         # stance frames (60 %); swing = CYCLE - ST
ACTION = "AN_humano_f_Walk"
LABEL = "normal"                # style name on the video tiles
OUT = os.path.join(ap.OUT, "..", "Animaciones", "ik")
GAL = os.path.join(pg.GAL, "..", "animacion")
OLD_VIDEO = os.path.join(ap.OUT, "..", "Animaciones", "_video")   # frames of the first try, for the comparison

# Feet (m, deg). Blender: the character faces -Y, +Y is back; world +X rotation turns the toes down.
TRAVEL = 0.54                   # ankle travel on the ground per stance (0.9 m/s at this cadence: unhurried, heels)
AHEAD = 0.25                    # landing point ahead of the standing ankle
NARROW = 0.85                   # feet closer to the midline than standing (feminine line, knees still clear)
STRIKE, STRIKE_U = 6.0, 0.12    # lands this much toe-up on the heel tip, flat after this part of the stance
HEELOFF_U, TOEOFF = 0.55, 16.0  # heel starts rising here, reaches this pitch at toe-off (toes stay flat)
CLEAR = 0.075                   # extra ankle lift in the swing
SWING_OUT = 0.0                 # the swinging foot goes this much out around the standing one (m, mid-swing)
TOES_RELAX = 0.4                # part of the swing the toes take to come back in line with the foot
KNEE_MIN = 5.0                  # the stance knee never locks straight: the hip height is set from this reach
# Pelvis and upper body
YAW, ROLL, SWAY = 5.0, 4.0, 0.02    # pelvis turn with the stepping leg, hip drop on the swing side, sway (m)
CHEST = 7.0                     # chest turns against the pelvis
ROLL_SPINE = 0.85               # share of the hip drop the spine takes back (the rest, the head)
ARM, ARM_LAG = 14.0, 0.35       # arm swing each way, lag behind the legs (rad, ~1.7 frames)
# Arms as a chain (animators' "successive breaking of joints"): the shoulder leads, upper arm, forearm,
# hand and fingers follow each a little later, so the hand drags and catches up on the way back.
SHOULDER, SHOULDER_LAG = 3.0, 0.15  # collarbone goes forward and back with its arm (deg about Z)
ELBOW, ELBOW_SWING, ELBOW_LAG = 14.0, 10.0, 0.65    # bend: more going forward, near straight behind
HAND_LAG = 0.95                 # the hand follows the arm's swing this late (its drag)
ARC_IN = 4.0                    # the forward swing comes in toward the body (arc, not a pendulum)
PALM_BACK = 8.0                 # forearm turn: palms face the thigh and a little back, thumbs forward
FINGER_CURL = dict(             # relaxed hand, proximal / intermediate / distal (deg), more toward the little finger
    Thumb=(14, 18, 14), Index=(22, 30, 20), Middle=(28, 36, 22), Ring=(32, 40, 25), Little=(36, 44, 28))
# first try (8-32 deg, fingers as VRoid's T-pose has them) read as an open, fanned "dancer" hand
FINGER_CLOSE = 0.65             # share of each finger's spread from the middle finger taken out (fingers together)
THUMB_IN = 18.0                 # thumb swings in along the index (deg about the palm normal)
WRIST_FLEX = 10.0               # relaxed wrist, bent a little toward the palm
FINGER_DRAG, FINGER_LAG = 0.15, 1.25    # curl breathes +-15 % behind the hand
HAND_GAP = 0.012                # fingers keep this far outside the skirt (author 2026-11-23: they went through)
HAND_NEAR = 0.06                # only skirt points this close to a hand vertex count
ARM_OUT = {"Left": [0.0] * 30, "Right": [0.0] * 30}   # per-frame arm opening (deg), solved by clear_hands
WARM = 24                       # frames from standing into the walk for the cloth run
JOINTS = ("Proximal", "Intermediate", "Distal")
KEYED = ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head"] + [
    s + b for s in ("Left", "Right") for b in (
        "Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes")] + [
    s + f + j for s in ("Left", "Right") for f in FINGER_CURL for j in JOINTS]
SIDES = (("Left", 0), ("Right", CYCLE // 2))   # side, frame offset of its landing


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def herm(p0, p1, m0, m1, s):
    s2, s3 = s * s, s * s * s
    return p0 * (2 * s3 - 3 * s2 + 1) + m0 * (s3 - 2 * s2 + s) + p1 * (3 * s2 - 2 * s3) + m1 * (s3 - s2)


def rx(deg):
    return Matrix.Rotation(math.radians(deg), 3, "X")


def about(pb, point, R):
    """Turn a pose bone (and its children) by world rotation R about a world point."""
    pb.matrix = Matrix.Translation(point) @ R.to_4x4() @ Matrix.Translation(-point) @ pb.matrix
    bpy.context.view_layer.update()


# ------------------------------------------------------------------ reference: the standing heel pose

REF = {}


def relax_hands(rig, p=None):
    """Curl the fingers, from the rest T-pose (palms down), each finger about its own hinge (finger direction x
    palm normal) so all three joints fold in one plane. With a phase p the curl breathes behind the hand."""
    P = rig.pose.bones
    n = Vector((0, 0, -1))                                # palm normal at rest
    for sd, sgn in (("Left", 1.0), ("Right", -1.0)):
        k = 1.0 if p is None else 1.0 + FINGER_DRAG * sgn * math.cos(p - FINGER_LAG)
        hand = P[sd + "Hand"]
        d_hand = (P[sd + "MiddleProximal"].head - hand.head).normalized()
        about(hand, hand.head.copy(), Matrix.Rotation(math.radians(WRIST_FLEX), 3, d_hand.cross(n).normalized()))
        mid = (P[sd + "MiddleDistal"].head - P[sd + "MiddleProximal"].head).normalized()
        for fg in ("Index", "Ring", "Little"):          # close the fan toward the middle finger
            b = P[sd + fg + "Proximal"]
            d = (P[sd + fg + "Distal"].head - b.head).normalized()
            ang = math.atan2(d.cross(mid).dot(n), d.dot(mid))
            about(b, b.head.copy(), Matrix.Rotation(ang * FINGER_CLOSE, 3, n))
        th = P[sd + "ThumbProximal"]
        about(th, th.head.copy(), Matrix.Rotation(math.radians(THUMB_IN) * -sgn, 3, n))
        for fg, angs in FINGER_CURL.items():
            b = [P[sd + fg + j] for j in JOINTS]
            axis = (b[2].head - b[0].head).normalized().cross(Vector((0, 0, -1))).normalized()
            for pb, a in zip(b, angs):
                about(pb, pb.head.copy(), Matrix.Rotation(math.radians(a * k), 3, axis))


def capture(rig, boot):
    """Standing heel pose (arms down): ankle, toe joint, heel tip on the floor, foot rotation, leg lengths."""
    pg.reset_pose(rig)
    relax_hands(rig)
    pg.pose_arms_down(rig, 1.0)
    fl.heel(rig)
    P = rig.pose.bones
    REF["basis"] = {n: P[n].matrix_basis.copy() for n in KEYED}
    REF["hips"] = P["Hips"].matrix.copy()
    REF["hips_head"] = P["Hips"].head.copy()
    ev = boot.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pts = [boot.matrix_world @ v.co for v in ev.to_mesh().vertices]
    ev.to_mesh_clear()
    for sd, _ in SIDES:
        a = P[sd + "Foot"].head.copy()
        floor = [p for p in pts if p.x * a.x > 0 and p.z < 0.004 and p.y > a.y]
        heel_y = sum(p.y for p in floor) / len(floor)        # the heel block's contact patch
        h, k = P[sd + "UpperLeg"].head.copy(), P[sd + "LowerLeg"].head.copy()
        thigh, shin = k - h, a - k
        REF[sd] = dict(
            ankle=a, toes=P[sd + "Toes"].head.copy(), heel=Vector((a.x, heel_y, 0.0)),
            shift=Vector((a.x * (NARROW - 1.0), 0.0, 0.0)),
            foot=P[sd + "Foot"].matrix.to_3x3(), shin=P[sd + "LowerLeg"].matrix.to_3x3(),
            toes_basis=P[sd + "Toes"].matrix_basis.copy(), hip=h,
            reach=(thigh + rx(KNEE_MIN) @ shin).length, straight=thigh.length + shin.length)
        print("%s: ankle %s toes %s heel tip y %.3f, reach %.3f m (straight %.3f)" % (
            sd, tuple(round(v, 3) for v in a), tuple(round(v, 3) for v in REF[sd]["toes"]), heel_y,
            REF[sd]["reach"], REF[sd]["straight"]))


# ------------------------------------------------------------------ the plan: feet and pelvis per frame

def stance(sd, u):
    """Ankle target and foot pitch at stance fraction u (0 landing, 1 toe-off)."""
    c = REF[sd]
    o = c["shift"] + Vector((0.0, -AHEAD + TRAVEL * u, 0.0))
    if u < STRIKE_U:
        th, piv = -STRIKE * (1.0 - smooth(u / STRIKE_U)), c["heel"]
    elif u > HEELOFF_U:
        th, piv = TOEOFF * ((u - HEELOFF_U) / (1.0 - HEELOFF_U)) ** 2, c["toes"]
    else:
        th, piv = 0.0, c["toes"]
    piv = piv + o
    return piv + rx(th) @ (c["ankle"] + o - piv), th


def stance_rate(sd, u, eps=1e-4):
    u0, u1 = (u - eps, u) if u > 0.5 else (u, u + eps)
    (a0, t0), (a1, t1) = stance(sd, u0), stance(sd, u1)
    return (a1 - a0) / eps, (t1 - t0) / eps


def leg_plan(sd, f):
    """(ankle target, foot pitch, toe flex) for this side at frame f (1-based, wraps)."""
    k = (f - 1 - dict(SIDES)[sd]) % CYCLE
    if k <= ST:
        a, th = stance(sd, k / ST)
        return a, th, -th if th > 0 else 0.0
    sw = CYCLE - ST
    s = (k - ST) / sw
    (a1, t1), (a0, t0) = stance(sd, 1.0), stance(sd, 0.0)
    (da1, dt1), (da0, dt0) = stance_rate(sd, 1.0), stance_rate(sd, 0.0)
    g = sw / ST                                   # d/du -> d/ds
    a = herm(a1, a0, da1 * g, da0 * g, s) + Vector((
        math.copysign(SWING_OUT, REF[sd]["ankle"].x) * math.sin(math.pi * s) ** 2, 0,
        CLEAR * math.sin(math.pi * s ** 0.8) ** 2))
    th = herm(t1, t0, dt1 * g, dt0 * g, s)
    r = s / TOES_RELAX
    psi = herm(-t1, 0.0, -dt1 * g * TOES_RELAX, 0.0, r) if r < 1.0 else 0.0
    return a, th, psi


def phase(f):
    return (f - 1) / CYCLE * 2 * math.pi


def pelvis_plan(f):
    """Yaw (deg about Z), roll (deg about Y), sway (m) at frame f. Left lands at frame 1."""
    p = phase(f)
    mid = math.cos(p - 0.6 * math.pi)          # +1 at left mid-stance, -1 at right mid-stance
    # the swing-side hip drops right as the weight lands (loading, ~13 % of the stride), not at mid-stance: peaking
    # at frame 10 it trailed the legs by 5-6 frames (author 2026-11-23: "legs fast, body slow")
    drop = math.cos(p - 0.27 * math.pi)
    return -YAW * math.cos(p), -ROLL * drop, SWAY * mid


def pelvis_matrix(f, dz):
    yaw, roll, sway = pelvis_plan(f)
    hh = REF["hips_head"]
    R = Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Rotation(math.radians(roll), 4, "Y")
    return Matrix.Translation((sway, 0.0, dz)) @ Matrix.Translation(hh) @ R @ Matrix.Translation(-hh) @ REF["hips"]


def hip_heights():
    """Pelvis height offset per frame: as high as both legs reach with the knee at KNEE_MIN, smoothed to its
    first two harmonics (a bob twice a stride) and lowered until no frame asks more than the legs reach."""
    need = []
    for f in range(1, CYCLE + 1):
        M = pelvis_matrix(f, 0.0) @ REF["hips"].inverted()      # world motion of the hip joints at dz 0
        lim = []
        for sd, _ in SIDES:
            t, h = leg_plan(sd, f)[0], M @ REF[sd]["hip"]
            flat = (t.x - h.x) ** 2 + (t.y - h.y) ** 2
            lim.append(t.z + math.sqrt(max(0.0, REF[sd]["reach"] ** 2 - flat)) - h.z)
        need.append(min(lim))
    n = len(need)
    sm = [sum(need) / n] * n
    for hmc in (1, 2):
        c = sum(v * math.cos(2 * math.pi * hmc * i / n) for i, v in enumerate(need)) * 2 / n
        s = sum(v * math.sin(2 * math.pi * hmc * i / n) for i, v in enumerate(need)) * 2 / n
        sm = [sm[i] + c * math.cos(2 * math.pi * hmc * i / n) + s * math.sin(2 * math.pi * hmc * i / n)
              for i in range(n)]
    drop = max(a - b for a, b in zip(sm, need))
    out = [v - drop for v in sm]
    print("pelvis offset %.3f..%.3f m (bob %.3f)" % (min(out), max(out), max(out) - min(out)))
    return out


# ------------------------------------------------------------------ posing

TWIST = [0.0]                   # largest thigh turn the knee-forward step needed (should stay small)


def solve_leg(rig, sd, target, th, psi, yaw):
    P = rig.pose.bones
    up, lo, ft, to = (P[sd + n] for n in ("UpperLeg", "LowerLeg", "Foot", "Toes"))
    H, K, A = up.head.copy(), lo.head.copy(), ft.head.copy()
    d = min((target - H).length, REF[sd]["straight"] - 1e-4)
    axis = (lo.matrix.to_3x3() @ Vector((1, 0, 0))).normalized()      # the knee hinge (bone X)
    fwd = Matrix.Rotation(math.radians(yaw), 3, "Z") @ Vector((0, -1, 0))
    # bone X points to world -X on this rig: pick the sense that sends the ankle back (knee forward), or the
    # bend goes backwards and the twist below turns the thigh 180 deg (and the skirt weighted to it)
    if (Matrix.Rotation(0.1, 3, axis) @ (A - K) - (A - K)).dot(fwd) > 0:
        axis = -axis
    lo_b, hi_b = 0.0, math.radians(150)
    for _ in range(40):                                   # knee bend that gives the hip-ankle distance d
        mid = (lo_b + hi_b) / 2
        dist = (K + Matrix.Rotation(mid, 3, axis) @ (A - K) - H).length
        lo_b, hi_b = (mid, hi_b) if dist > d else (lo_b, mid)
    about(lo, K, Matrix.Rotation(lo_b, 3, axis))
    A = ft.head.copy()
    about(up, H, (A - H).rotation_difference(target - H).to_matrix())   # swing the leg onto the target
    # then turn it about the hip-ankle line until the knee hinge lies square to the walking direction. The
    # hinge, not the knee point: a nearly straight leg has no knee direction (the thigh twitched 7-10 deg at toe-off)
    t = (target - H).normalized()
    hx = (lo.matrix.to_3x3() @ Vector((1, 0, 0))).normalized()     # the hinge after the swing
    hp = hx - t * hx.dot(t)
    want = t.cross(fwd)
    want = want if want.dot(hp) > 0 else -want
    hp, want = hp.normalized(), (want - t * want.dot(t)).normalized()
    ang = math.atan2(hp.cross(want).dot(t), hp.dot(want))
    TWIST[0] = max(TWIST[0], abs(math.degrees(ang)))
    about(up, H, Matrix.Rotation(ang, 3, t))
    ft.matrix = Matrix.Translation(ft.head) @ (rx(th) @ REF[sd]["foot"]).to_4x4()
    bpy.context.view_layer.update()
    to.matrix_basis = REF[sd]["toes_basis"]
    bpy.context.view_layer.update()
    about(to, to.head.copy(), rx(psi))
    return (ft.head - target).length


def pose_frame(rig, f, dz):
    """Full pose at frame f; returns the largest ankle miss of the two legs (m)."""
    P = rig.pose.bones
    p = phase(f)
    pg.reset_pose(rig)
    relax_hands(rig, p)
    pg.pose_arms_down(rig, 1.0)
    yaw, roll, _ = pelvis_plan(f)
    P["Hips"].matrix = pelvis_matrix(f, dz)
    bpy.context.view_layer.update()
    turn = CHEST * math.cos(p)
    rz = lambda d: Matrix.Rotation(math.radians(d), 3, "Z")  # noqa: E731
    ry = lambda d: Matrix.Rotation(math.radians(d), 3, "Y")  # noqa: E731
    about(P["Spine"], P["Spine"].head.copy(), rz(-yaw + 0.4 * turn) @ ry(-roll * ROLL_SPINE))
    about(P["Chest"], P["Chest"].head.copy(), rz(0.6 * turn))
    about(P["Neck"], P["Neck"].head.copy(), rz(-0.5 * turn))
    about(P["Head"], P["Head"].head.copy(), rz(-0.5 * turn) @ ry(-roll * (1.0 - ROLL_SPINE)))
    for sd, sgn in (("Left", 1.0), ("Right", -1.0)):
        def swing(lag):                                   # arm swing (deg about X, + = back) seen `lag` late;
            return sgn * ARM * math.cos(p - lag)          # left arm back when the left leg is forward
        fwd = -swing(ARM_LAG) / ARM                       # +1 = arm fully forward
        sh, up, lo, hand = (P[sd + n] for n in ("Shoulder", "UpperArm", "LowerArm", "Hand"))
        about(sh, sh.head.copy(), rz(sgn * SHOULDER * swing(SHOULDER_LAG) / ARM))
        about(up, up.head.copy(),
              ry(sgn * (ARC_IN * (0.5 + 0.5 * fwd) - ARM_OUT[sd][f - 1])) @ rx(swing(ARM_LAG)))
        about(lo, lo.head.copy(), Matrix.Rotation(math.radians(sgn * PALM_BACK), 3,
                                                  (hand.head - lo.head).normalized()))
        about(lo, lo.head.copy(), rx(-(ELBOW + ELBOW_SWING * 0.5 * (1.0 - swing(ELBOW_LAG) / ARM))))
        about(hand, hand.head.copy(), rx(swing(HAND_LAG) - swing(ARM_LAG)))   # the hand drags behind
    miss = 0.0
    for sd, _ in SIDES:
        t, th, psi = leg_plan(sd, f)
        miss = max(miss, solve_leg(rig, sd, t, th, psi, yaw))
    return miss


def plan_bases(rig):
    dz = hip_heights()
    bases, miss = [], 0.0
    for f in range(1, CYCLE + 1):
        miss = max(miss, pose_frame(rig, f, dz[f - 1]))
        bases.append({n: rig.pose.bones[n].matrix_basis.copy() for n in KEYED})
    print("IK: largest ankle miss %.2f mm, largest knee-forward thigh turn %.1f deg" % (miss * 1000, TWIST[0]))
    assert TWIST[0] < 45, "the knee bent the wrong way"
    return bases


def hand_verts(body):
    """Body vertices of each hand (hand and finger groups carry most of the weight)."""
    gi = {g.index: g.name for g in body.vertex_groups}
    out = {"Left": [], "Right": []}
    for v in body.data.vertices:
        for sd in out:
            w = sum(g.weight for g in v.groups if gi[g.group].startswith(sd) and (
                gi[g.group].endswith("Hand") or any(f in gi[g.group] for f in FINGER_CURL)))
            if w > 0.5:
                out[sd].append(v.index)
    return out


def skirt_tree(pts, skirt):
    return BVHTree.FromPolygons(pts, [p.vertices[:] for p in skirt.data.polygons])


def hand_pen(body, tree, verts):
    """Deepest hand vertex inside the skirt surface, plus HAND_GAP (m, 0 = clear). Inside = toward the body's
    vertical axis from the nearest skirt point (the skirt is one sheet; its normals are not trusted)."""
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    out = {}
    for sd, idx in verts.items():
        worst = 0.0
        for i in idx:
            v = body.matrix_world @ me.vertices[i].co
            loc, _, _, dist = tree.find_nearest(v)
            if loc is None or dist > HAND_NEAR:
                continue
            radial = Vector((loc.x, loc.y - REF["hips_head"].y, 0.0)).normalized()
            worst = max(worst, HAND_GAP - (v - loc).dot(radial))
        out[sd] = worst
    ev.to_mesh_clear()
    return out


def skinned_skirt_pts(skirt):
    ev = skirt.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pts = [skirt.matrix_world @ v.co for v in ev.to_mesh().vertices]
    ev.to_mesh_clear()
    return pts


def clear_hands(rig, body, skirt, bases, rounds=4):
    """Open each arm, frame by frame, just enough that the fingers stay HAND_GAP outside the (skinned) skirt.
    The per-frame need is spread over +-3 frames and smoothed to its first three harmonics so the arm eases
    out and back instead of jumping; re-posed and measured again each round."""
    verts = hand_verts(body)
    reach = 0.62                                          # shoulder to fingertips (m), turns depth into angle
    for r in range(rounds + 1):
        pens = []
        for f in range(1, CYCLE + 1):
            set_bases(rig, bases[f - 1])
            pens.append(hand_pen(body, skirt_tree(skinned_skirt_pts(skirt), skirt), verts))
        worst = {sd: max(p[sd] - HAND_GAP for p in pens) for sd in verts}
        print("hands vs skirt, round %d: deepest finger inside %.1f mm (L) %.1f mm (R); arm opening up to %.1f / "
              "%.1f deg" % (r, worst["Left"] * 1000, worst["Right"] * 1000, max(ARM_OUT["Left"]),
                            max(ARM_OUT["Right"])))
        if r == rounds or all(max(p[sd] for p in pens) < 1e-4 for sd in verts):
            return bases
        for sd in verts:
            need = [math.degrees(math.atan(p[sd] / reach)) * 1.2 for p in pens]
            need = [max(need[(i + j) % CYCLE] for j in range(-3, 4)) for i in range(CYCLE)]
            n = CYCLE
            sm = [sum(need) / n] * n
            for h in (1, 2, 3):
                c = sum(v * math.cos(2 * math.pi * h * i / n) for i, v in enumerate(need)) * 2 / n
                s = sum(v * math.sin(2 * math.pi * h * i / n) for i, v in enumerate(need)) * 2 / n
                sm = [sm[i] + c * math.cos(2 * math.pi * h * i / n) + s * math.sin(2 * math.pi * h * i / n)
                      for i in range(n)]
            ARM_OUT[sd] = [a + max(0.0, max(b, 0.7 * c)) for a, b, c in zip(ARM_OUT[sd], sm, need)]
        bases = plan_bases(rig)
    return bases


def set_bases(rig, b):
    for n, m in b.items():
        rig.pose.bones[n].matrix_basis = m
    bpy.context.view_layer.update()


def blend_bases(b0, b1, w):
    out = {}
    for n in b0:
        l0, r0, _ = b0[n].decompose()
        l1, r1, _ = b1[n].decompose()
        out[n] = Matrix.Translation(l0.lerp(l1, w)) @ r0.slerp(r1, w).to_matrix().to_4x4()
    return out


def key_action(rig, bases):
    rig.animation_data_clear()
    prev = {}
    for f in range(1, CYCLE + 2):
        set_bases(rig, bases[(f - 1) % CYCLE])
        for n in KEYED:
            pb = rig.pose.bones[n]
            q = pb.rotation_quaternion.copy()
            if n in prev and q.dot(prev[n]) < 0:          # same rotation, short way: no flip between keys
                q.negate()
                pb.rotation_quaternion = q
            prev[n] = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
            if n == "Hips":
                pb.keyframe_insert("location", frame=f, group=n)
    act = rig.animation_data.action
    act.name, act.use_fake_user = ACTION, True
    sc = bpy.context.scene
    sc.render.fps = FPS
    sc.frame_start, sc.frame_end = 1, CYCLE + 1
    return act


# ------------------------------------------------------------------ checks

def report(rig, boot, bases):
    """Planted-foot speed, boot against the floor, ankle bend against the standing heel pose (the greba
    limit of the first try was -6..+4 deg), toe clearance in the swing."""
    rows = {sd: [] for sd, _ in SIDES}
    for f in range(1, CYCLE + 1):
        set_bases(rig, bases[f - 1])
        ev = boot.evaluated_get(bpy.context.evaluated_depsgraph_get())
        pts = [boot.matrix_world @ v.co for v in ev.to_mesh().vertices]
        ev.to_mesh_clear()
        for sd, _ in SIDES:
            P = rig.pose.bones
            c = REF[sd]
            dfoot = P[sd + "Foot"].matrix.to_3x3() @ c["foot"].inverted()
            dshin = P[sd + "LowerLeg"].matrix.to_3x3() @ c["shin"].inverted()
            bend = math.degrees((dshin.inverted() @ dfoot).to_euler().x)
            low = min(p.z for p in pts if p.x * c["ankle"].x > 0)
            rows[sd].append((P[sd + "Foot"].head.copy(), bend, low))
    for sd, off in SIDES:
        r = rows[sd]
        k = [(f - off) % CYCLE for f in range(CYCLE)]
        flat = [i for i in range(CYCLE) if STRIKE_U * ST < k[i] < HEELOFF_U * ST - 1]
        sp = [(r[(i + 1) % CYCLE][0] - r[i][0]).y * 100 for i in flat]
        dz = [abs((r[(i + 1) % CYCLE][0] - r[i][0]).z) * 1000 for i in flat]
        stance_low = [r[i][2] for i in range(CYCLE) if k[i] <= ST]
        swing_low = [r[i][2] for i in range(CYCLE) if k[i] > ST + 1 and k[i] < CYCLE - 1]
        print("%s: flat foot speed %.2f..%.2f cm/frame (plan %.2f), vertical drift <= %.2f mm; ankle bend "
              "%.1f..%.1f deg; boot lowest in stance %.1f..%.1f mm, swing clearance >= %.1f mm" % (
                  sd, min(sp), max(sp), TRAVEL / ST * 100, max(dz), min(x[1] for x in r), max(x[1] for x in r),
                  min(stance_low) * 1000, max(stance_low) * 1000, min(swing_low) * 1000))
    print("  ankle bend per frame (Left):", " ".join("%d:%.0f" % (i + 1, x[1]) for i, x in enumerate(rows["Left"])))


# ------------------------------------------------------------------ cloth, video, export

def sim_skirt(body, rig, skirt, bases):
    """The kit's own cloth (fll.WALK_SIM, its colliders, pinned by 1 - libre), WARM frames from standing into
    the walk and 3 cycles; returns world points of the last cycle (frames 1..CYCLE+1)."""
    sk = fll.WALK_SIM
    scene = bpy.context.scene
    rig.animation_data_clear()
    cols = fll.colliders(body, rig)
    skirt.hide_viewport = True
    c = skirt.copy()
    c.data = skirt.data.copy()
    c.name = "falda_sim"
    scene.collection.objects.link(c)
    c.hide_viewport = False
    for kb in (c.data.shape_keys.key_blocks if c.data.shape_keys else []):
        kb.value = 0.0
    lib = c.data.color_attributes[fll.at.FREE_ATTR]
    pin = c.vertex_groups.new(name="pin")
    for i, d in enumerate(lib.data):
        w = max(0.0, 1.0 - d.color[0] / sk["pin_span"])
        if w > 1e-3:
            pin.add([i], w, "REPLACE")
    m = c.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = sk["tension"]
    s.bending_stiffness = sk["bending"]
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    last0 = WARM + 2 * CYCLE
    end = last0 + CYCLE + 1
    m.point_cache.frame_start, m.point_cache.frame_end = 1, end
    out = []
    scene.frame_set(1)
    for f in range(1, end + 1):
        if f <= WARM:
            set_bases(rig, blend_bases(REF["basis"], bases[0], smooth((f - 1) / WARM)))
        else:
            set_bases(rig, bases[(f - 1 - WARM) % CYCLE])
        scene.frame_set(f)
        if f > last0:
            ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
            out.append([c.matrix_world @ v.co for v in ev.to_mesh().vertices])
            ev.to_mesh_clear()
    bpy.data.objects.remove(c)
    for o in cols:
        bpy.data.objects.remove(o)
    skirt.hide_viewport = False
    return out


def video(rig, skirt, sims, cycles=3):
    """Frames f0001..: 2 x 2 panels (3/4 and side; tela sobre huesos | tela simulada), `cycles` loops."""
    tiles = os.path.join(OUT, "_video")
    os.makedirs(tiles, exist_ok=True)
    st = bpy.data.objects.new("falda_paso", skirt.data.copy())
    bpy.context.scene.collection.objects.link(st)
    st.shape_key_clear()
    st.parent = rig
    for n in range(CYCLE * cycles):
        f = 1 + n % CYCLE
        bpy.context.scene.frame_set(f)
        st.data.vertices.foreach_set("co", [x for p in sims[f - 1] for x in p])
        st.data.update()
        rows = []
        for lab, rz in (("3/4", -60), ("perfil", -90)):
            row = []
            for use_sim in (False, True):
                skirt.hide_render, st.hide_render = use_sim, not use_sim
                path = os.path.join(tiles, "t_%s_%d.png" % (lab.replace("/", ""), use_sim))
                ap.tile(rig, rz, LABEL + ", " + ("tela simulada" if use_sim else "tela sobre huesos"), path, 0.95, 2.0)
                row.append(path)
            rows.append(row)
        pg.stitch(rows, os.path.join(tiles, "f%04d.png" % (n + 1)))
    skirt.hide_render = False
    print("frames in", os.path.abspath(tiles))


def compare(cycles=3):
    """First try | this one, frame by frame, for one video."""
    tiles = os.path.join(OUT, "_comparacion")
    os.makedirs(tiles, exist_ok=True)
    for n in range(1, CYCLE * cycles + 1):
        name = "f%04d.png" % n
        pg.stitch([[os.path.join(OLD_VIDEO, name), os.path.join(OUT, "_video", name)]], os.path.join(tiles, name))
    print("comparison frames in", os.path.abspath(tiles))


def export_clip(rig):
    """Rig + clip only (no meshes): FBX with the Humanoid skeleton and one take, facing +Z for Unity."""
    rig.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.context.scene.objects:
        o.select_set(o == rig)
    path = os.path.join(OUT, ACTION + ".fbx")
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
    print("verify clip:", path, "bones", len(arms[0].data.bones),
          "actions", [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])


LEG_BONES = ("UpperLeg", "LowerLeg", "Foot", "Toes")
LEG_CHECK_Z = 0.68              # rest height below which the legs are compared (thighs touch higher up anyway)


def leg_gap(rig, objs, bases):
    """Closest approach between the left and the right leg below the knee cops (skin, knee cops, greaves and
    boots; vertex to vertex, so a few mm of mesh spacing) per frame (m)."""
    sides = []
    for o in objs:
        gi = {g.index: g.name for g in o.vertex_groups}
        lst = {"Left": [], "Right": []}
        for v in o.data.vertices:
            if v.co.z > LEG_CHECK_Z:
                continue
            for sd in lst:
                if sum(g.weight for g in v.groups if gi[g.group].startswith(sd)
                       and gi[g.group][len(sd):] in LEG_BONES) > 0.5:
                    lst[sd].append(v.index)
        sides.append((o, lst))
    gaps, where = [], []
    for f in range(1, CYCLE + 1):
        set_bases(rig, bases[f - 1])
        dg = bpy.context.evaluated_depsgraph_get()
        pts = {"Left": [], "Right": []}
        for o, lst in sides:
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            for sd in pts:
                pts[sd] += [o.matrix_world @ me.vertices[i].co for i in lst[sd]]
            ev.to_mesh_clear()
        kd = KDTree(len(pts["Right"]))
        for i, p in enumerate(pts["Right"]):
            kd.insert(p, i)
        kd.balance()
        d, p = min((kd.find(p)[2], p) for p in pts["Left"])
        gaps.append(d)
        where.append(p)
    i = min(range(CYCLE), key=lambda k: gaps[k])
    print("legs: closest %.1f mm at frame %d (height %.2f m); per frame:" % (gaps[i] * 1000, i + 1, where[i].z),
          " ".join("%d:%.0f" % (k + 1, g * 1000) for k, g in enumerate(gaps)))
    return gaps, where


LEG_GAP = 0.008                 # the passing legs keep this far apart (vertex to vertex; author's walk rubbed greaves)


def clear_legs(rig, objs, bases, rounds=6):
    """Widen the swinging foot's way around the standing leg (SWING_OUT) until the legs keep LEG_GAP at the
    pass. A touch at height z needs more at the ankle the higher it is (the knee moves less than the foot)."""
    global SWING_OUT
    for r in range(rounds + 1):
        gaps, where = leg_gap(rig, objs, bases)
        if r == rounds or min(gaps) >= LEG_GAP:
            print("legs: swing goes out %.1f cm" % (SWING_OUT * 100))
            return bases
        add = 0.0
        for f in range(1, CYCLE + 1):
            if gaps[f - 1] >= LEG_GAP:
                continue
            for sd, off in SIDES:
                k = (f - 1 - off) % CYCLE
                if k > ST:
                    s = math.sin(math.pi * (k - ST) / (CYCLE - ST)) ** 2
                    hip = REF[sd]["hip"].z
                    lever = max(0.3, min(1.0, (hip - where[f - 1].z) / (hip - REF[sd]["ankle"].z)))
                    add = max(add, (LEG_GAP - gaps[f - 1]) / lever / max(s, 0.3))
        SWING_OUT += add
        bases = plan_bases(rig)
    return bases


# Walk styles: values that replace the module's numbers (default = the plain walk above). "femenina" (author
# 2026-11-23, to see how much it changes): feet closer to the line (not on it: greave hem and boot each stand
# ~5 cm in from the ankle, at 0.55 the swing foot had to go 5 cm out) with the swinging foot going around the standing
# one, shorter and lower step, more hip drop and sway, quieter shoulders, smaller arm swing kept closer, more
# elbow and a looser wrist, palms turned further back.
STYLES = dict(
    femenina=dict(TRAVEL=0.46, AHEAD=0.21, NARROW=0.72, SWING_OUT=0.02, CLEAR=0.06, STRIKE=4.0, TOEOFF=14.0,
                  YAW=7.0, ROLL=7.0, SWAY=0.03, CHEST=4.0, ROLL_SPINE=0.9, SHOULDER=2.0,
                  ARM=10.0, ARC_IN=6.0, ELBOW=20.0, ELBOW_SWING=14.0, HAND_LAG=1.1, PALM_BACK=15.0, WRIST_FLEX=16.0,
                  ACTION="AN_humano_f_WalkFem", LABEL="femenina", OUT=os.path.join(ap.OUT, "..", "Animaciones", "ik_femenina"),
                  OLD_VIDEO=os.path.join(ap.OUT, "..", "Animaciones", "ik", "_video")),
)


def main(args):
    seed = next((int(a) for a in args if a.isdigit()), 3)
    style = next((a for a in args if a in STYLES), None)
    if style:
        globals().update(STYLES[style])
        print("style:", style)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, "falda_larga_v%d.blend" % seed))
    ob = bpy.data.objects
    for o in list(ob):                  # the saved kit keeps its base pieces hidden for render: drop them
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob["humano_f"], ob["humano_f_rig"]
    skirt = ob["falda_larga_v%d" % seed]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith("grebas"))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    fl.heel_lift(body, rig)
    capture(rig, boot)
    legs = [body, boot] + [o for o in ob if o.type == "MESH" and o.name.startswith("rodilleras")]
    bases = clear_hands(rig, body, skirt, clear_legs(rig, legs, plan_bases(rig)))
    report(rig, boot, bases)
    sims = sim_skirt(body, rig, skirt, bases) if "nosim" not in args else None
    if sims:                                              # the simulated skirt moves on its own: report only
        verts = hand_verts(body)
        deep = {"Left": 0.0, "Right": 0.0}
        for f in range(1, CYCLE + 1):
            set_bases(rig, bases[f - 1])
            p = hand_pen(body, skirt_tree(sims[f - 1], skirt), verts)
            deep = {sd: max(deep[sd], p[sd] - HAND_GAP) for sd in deep}
        print("hands vs simulated skirt: deepest finger inside %.1f mm (L) %.1f mm (R)" % (
            deep["Left"] * 1000, deep["Right"] * 1000))
    act = key_action(rig, bases)
    print("action %s frames %s fps %d" % (act.name, tuple(act.frame_range), FPS))
    print("loop_check:", loop_check.run(object=rig.name, action=act.name, frames=[1, CYCLE + 1]))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "caminata_ik_v%d.blend" % seed), copy=True)
    if "video" in args and sims:
        video(rig, skirt, sims)
        if "compare" in args:
            compare()
    if "export" in args:
        export_clip(rig)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
