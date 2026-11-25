"""Run cycle, in place, no weapons: one male (gothic set, flat boots) and one female (long-skirt kit, heels).

Built on the walk (animacion_caminata_ik.py, imported as `w`, left untouched): the same feet-first plan, two-bone
IK, chained arms, hand and leg clearance, cloth run, bake and export. What changes for a run, set on `w` per sex
and through the functions below that replace the walk's:

  stance (~36 %): no double support, a flight phase between the steps. Male lands lightly on the heel and rolls
      flat; female, on heels, runs on the ball of the foot: lands toe-down, the heel settles a little but never
      touches, rises again for the push.
  hips: lowest in mid-stance (a sine dip of DOWN), highest in the flight (a sine arc with the same speed at
      take-off and landing, like a bouncing ball): the opposite of the walk.
  swing: the heel kicks up behind (lift peaks early, s ~ 0.37) and the knee drives forward before reaching out.
  upper body: trunk leans forward (pelvis tilt + spine), head kept level; elbows ~90 deg, arms in a chain
      (shoulder, arm, forearm, hand late), loosely closed hands.

  blender -b --factory-startup --python animacion_correr.py -- m|f [nosim] [video] [cerca] [export]
  blender -b --factory-startup --python animacion_correr.py -- mvsf      (side-by-side frames, after both videos)
  blender -b --factory-startup --python animacion_correr.py -- antes     (v1 | v2 in profile, needs _video_v1)
  blender -b --factory-startup --python animacion_correr.py -- v2v3      (v2 | v3 at 3/4, needs _video_v2)
  blender -b --factory-startup --python animacion_correr.py -- m|f pesado|ladron|luchador|arquero|lanzador [...]
  blender -b --factory-startup --python animacion_correr.py -- estilos   (styles grid per sex, after every video)
Writes salida/Animaciones/correr_<m|f>/ (ignored by git); videos are encoded with animacion_encode.py.
"""
import math
import os
import shutil
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import animacion_caminata_ik as w  # noqa: E402

ap, pg, fl, fll = w.ap, w.pg, w.fl, w.fll
ANIM = os.path.join(ap.OUT, "..", "Animaciones")

# Per-sex values (m, deg, frames). Names the walk also has replace its values on `w`; the rest are run-only.
COMMON = dict(
    FPS=30, LEAN_SPLIT=0.5, KNEE_MIN=5.0, TOES_RELAX=0.35, SWING_OUT=0.0, ROLL_SPINE=0.85, WARM=20,
    SHOULDER_LAG=0.15, ARM_LAG=0.25, ELBOW_LAG=0.55, HAND_LAG=0.45, FINGER_LAG=1.1, FINGER_DRAG=0.1,
    FINGER_CLOSE=0.8, LIFT_EXP=0.68, LAND_V=0.35, LAND_VZ=0.25, KNEE_LAND=22.0, KNEE_OFF=12.0, TOES_PREP=0.3, UMIN=0.4,
)
# v2 (coordinator 2026-11-23: v1 read as a jog at 2.2-2.5 m/s, arms "T-rex", trunk upright): a run at ~4 m/s,
# 30 % stance, 4 frames of flight, 180 steps/min; arm swing centred on the trunk line (v1: 53 deg behind, only
# 24 forward, hands no higher than mid-chest), elbow opening behind and closing in front, more shoulder and chest turn.
SEX = dict(
    m=dict(
        CYCLE=20, ST=6,                       # 30 % stance, 4 frames of flight after each step
        TRAVEL=0.78, AHEAD=0.3, NARROW=0.75,   # 3.9 m/s, stride 2.6 m; AHEAD: set by balance_ahead()
        STRIKE=-6.0, MID=0.0, STRIKE_U=0.18, HEELOFF_U=0.45, TOEOFF=40.0, HEEL_EDGE=True,
        CLEAR=0.38,                           # heel kick: ankle lift in the swing
        DOWN=0.025,                           # hip dip over the stance (the flight arc follows from its speed)
        YAW=8.0, ROLL=5.0, SWAY=0.012, CHEST=16.0, TILT=5.0, LEAN=16.0,
        ARM=44.0, ARM_BACK=-9.0, SHOULDER=10.0, ELBOW=78.0, ELBOW_SWING=28.0, ARC_IN=10.0, ARC_BASE=0.0,
        PALM_BACK=-6.0, WRIST_FLEX=4.0, THUMB_IN=30.0, CROSS=4.0,
        FINGER_CURL=dict(Thumb=(20, 30, 24), Index=(45, 60, 40), Middle=(52, 66, 42), Ring=(58, 70, 45),
                         Little=(62, 74, 48)),
        ACTION="AN_humano_m_Run", LABEL="correr hombre",
        KIT="gotica_conjunto_m", BODY="humano_m", BOOT="gotica_grebas_m", KNEES="gotica_rodilleras_m",
        SKIRT="gotica_faldar_m", HEELS=False),
    f=dict(
        CYCLE=20, ST=6,                       # same cadence, shorter stride
        TRAVEL=0.70, AHEAD=0.3, NARROW=0.70,   # 3.5 m/s, stride 2.3 m
        STRIKE=10.0, MID=4.0, STRIKE_U=0.25, HEELOFF_U=0.45, TOEOFF=34.0, HEEL_EDGE=False,
        CLEAR=0.32,
        DOWN=0.022,
        YAW=12.0, ROLL=6.0, SWAY=0.012, CHEST=10.0, TILT=4.0, LEAN=17.0,
        ARM=38.0, ARM_BACK=-8.0, SHOULDER=6.0, ELBOW=90.0, ELBOW_SWING=20.0, ARC_IN=12.0, ARC_BASE=6.0,
        PALM_BACK=0.0, WRIST_FLEX=6.0, THUMB_IN=22.0, CROSS=10.0,
        FINGER_CURL=dict(Thumb=(16, 22, 16), Index=(26, 36, 24), Middle=(32, 42, 26), Ring=(36, 46, 30),
                         Little=(40, 50, 32)),   # loose hands, not fists (v1 copied the male's)
        ACTION="AN_humano_f_Run", LABEL="correr mujer",
        KIT="falda_larga_v3", BODY="humano_f", BOOT="grebas", KNEES="rodilleras",
        SKIRT="falda_larga_v3", HEELS=True),
)

# Class styles (author 2026-11-23), applied over SEX[sx] so the male / female difference stays: "=" sets, "+" adds,
# "*" scales. The base run (no style) is for the classless (villagers, guild NPCs). Speed = TRAVEL / ST * FPS; CYCLE stays even.
STYLE = dict(
    # warrior, knight: firm landing, little bounce, upright trunk, wider and slower, shoulders carry the swing
    pesado={"=": dict(CYCLE=22, ST=7), "*": dict(TRAVEL=0.92, DOWN=0.6, CLEAR=0.75),
            "+": dict(NARROW=0.12, LEAN=-9.0, TILT=-2.0, KNEE_LAND=6.0, ARM=-14.0, ELBOW=-14.0, CHEST=5.0, YAW=4.0,
                      ROLL=3.0, ARC_IN=-4.0, SHOULDER=5.0)},   # first try (ARM -8, LEAN -7...) read like the base
    # thief: body thrown forward ("like Naruto"), low hips, quick steps, flat bounce
    # (LEAN_SPLIT: the lean bent at the waist, not the upper back; at 0.5 the breastplate stayed near upright)
    # v3 (author on v2: "correteo de vieja"): v2's short quick steps with no bounce and tucked arms read as a
    # shuffle. References (AnimSchool key poses; anime "Naruto run": 30-45 deg lean, arms trailing straight back):
    # long low strides with a long flight, the fastest run of all, lean from the waist, arms trailing behind.
    # v1 ("medio medio"): lean only, a runner's arms opened 45-53 deg by the breastplate, the base's legs
    ladron={"=": dict(CYCLE=18, ST=5, LEAN_SPLIT=0.8), "*": dict(TRAVEL=1.1, CLEAR=1.2),
            "+": dict(LEAN=28.0, TILT=6.0, KNEE_MIN=14.0, ARM=-30.0, ARM_BACK=45.0, ELBOW=-45.0, ELBOW_SWING=-18.0,
                      ARC_IN=-8.0, CHEST=-8.0, SHOULDER=-5.0, YAW=-2.0),   # LEAN +14: 19 deg hip-head, read as upright
            # male (more swing, 30 deg lean): his arm went 37-65 deg behind the trunk, the hand up to head height
            "m+": dict(ARM_BACK=-12.0, ARM=-4.0)},
    # brawler: athletic, a sprinter's arm drive, high heel kick, more bounce
    luchador={"*": dict(TRAVEL=1.15, CLEAR=1.3, DOWN=1.35),
              "+": dict(LEAN=6.0, ARM=16.0, ELBOW_SWING=14.0, ARC_IN=-3.0, CHEST=5.0, SHOULDER=4.0),
              # female: at ARM 54 the forearm swung into the bust and the clearance opened the arm 82 deg
              "f+": dict(ARM=-8.0, ELBOW_SWING=-6.0)},
    # archer: light like the base, a little quicker and springier
    arquero={"=": dict(CYCLE=18, ST=5), "*": dict(TRAVEL=0.85, DOWN=0.85, CLEAR=1.05),
             "+": dict(LEAN=2.0, ARM=-4.0)},
)
STYLE["lanzador"] = dict(   # sorcerer, warlock, healer: scholars, not soldiers (author 2026-11-23: one style for the three)
    # upright, shorter and slower stride that keeps its flight, untrained: more bounce, little shoulder turn, small
    # swing with straighter elbows, open hands, arms a little away from the body
    {"*": dict(TRAVEL=0.85, DOWN=1.4, CLEAR=0.8),
     "+": dict(LEAN=-6.0, TILT=-1.0, CHEST=-6.0, SHOULDER=-4.0, ARM=-12.0, ELBOW=-18.0, ELBOW_SWING=-10.0,
               ARC_BASE=-6.0, ARC_IN=-4.0),
     "m=": dict(FINGER_CURL=SEX["f"]["FINGER_CURL"])})
STYLE_ORDER = ("base", "pesado", "ladron", "luchador", "arquero", "lanzador")


# ------------------------------------------------------------------ reference pose

def capture(rig, boot):
    """Standing pose (heels for the female): ankle, toe joint, heel contact, leg lengths. Like w.capture, but
    the male stands flat (no fl.heel) and rolls on the back edge of his heel."""
    pg.reset_pose(rig)
    w.relax_hands(rig)
    pg.pose_arms_down(rig, 1.0)
    if w.HEELS:
        fl.heel(rig)
    P = rig.pose.bones
    R = w.REF
    R["basis"] = {n: P[n].matrix_basis.copy() for n in w.KEYED}
    R["hips"] = P["Hips"].matrix.copy()
    R["hips_head"] = P["Hips"].head.copy()
    ev = boot.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pts = [boot.matrix_world @ v.co for v in ev.to_mesh().vertices]
    ev.to_mesh_clear()
    floor_z = min(p.z for p in pts)
    print("boot sole at z %.4f m" % floor_z)
    for sd, _ in w.SIDES:
        a = P[sd + "Foot"].head.copy()
        floor = [p for p in pts if p.x * a.x > 0 and p.z < floor_z + 0.004 and p.y > a.y]
        heel_y = max(p.y for p in floor) - 0.01 if w.HEEL_EDGE else sum(p.y for p in floor) / len(floor)
        h, k = P[sd + "UpperLeg"].head.copy(), P[sd + "LowerLeg"].head.copy()
        thigh, shin = k - h, a - k
        R[sd] = dict(
            ankle=a, toes=P[sd + "Toes"].head.copy(), heel=Vector((a.x, heel_y, floor_z)),
            shift=Vector((a.x * (w.NARROW - 1.0), 0.0, 0.0)),
            foot=P[sd + "Foot"].matrix.to_3x3(), foot4=P[sd + "Foot"].matrix.copy(),
            shin=P[sd + "LowerLeg"].matrix.to_3x3(), toes_basis=P[sd + "Toes"].matrix_basis.copy(), hip=h,
            T=thigh.length, S=shin.length, knee_rest=math.degrees(thigh.angle(shin)),
            reach=(thigh + w.rx(w.KNEE_MIN) @ shin).length, straight=thigh.length + shin.length)
        R[sd]["heel_local"] = R[sd]["foot4"].inverted() @ R[sd]["heel"]
        print("%s: ankle %s toes %s heel y %.3f; thigh %.3f shin %.3f (rest bend %.1f deg); hip joint z %.3f" % (
            sd, tuple(round(v, 3) for v in a), tuple(round(v, 3) for v in R[sd]["toes"]), heel_y,
            thigh.length, shin.length, R[sd]["knee_rest"], h.z))


# ------------------------------------------------------------------ the plan

def foot_pitch(u):
    if u < w.STRIKE_U:
        return w.MID + (w.STRIKE - w.MID) * (1.0 - w.smooth(u / w.STRIKE_U))
    if u > w.HEELOFF_U:
        return w.MID + (w.TOEOFF - w.MID) * ((u - w.HEELOFF_U) / (1.0 - w.HEELOFF_U)) ** 2
    return w.MID


def stance(sd, u):
    """Ankle target and foot pitch at stance fraction u: toe-up rolls about the heel edge, toe-down about the
    toe joint (the toes stay flat), carried back by the ground at TRAVEL per stance."""
    c = w.REF[sd]
    o = c["shift"] + Vector((0.0, -w.AHEAD + w.TRAVEL * u, 0.0))
    th = foot_pitch(u)
    piv = (c["heel"] if th < 0 else c["toes"]) + o
    return piv + w.rx(th) @ (c["ankle"] + o - piv), th


def leg_plan(sd, f):
    """w.leg_plan with the run's early lift (heel kick) and the side offsets of this cycle."""
    k = (f - 1 - dict(w.SIDES)[sd]) % w.CYCLE
    if k <= w.ST:
        a, th = stance(sd, k / w.ST)
        return a, th, -th if th > 0 else 0.0
    sw = w.CYCLE - w.ST
    s = (k - w.ST) / sw
    (a1, t1), (a0, t0) = stance(sd, 1.0), stance(sd, 0.0)
    (da1, dt1), (da0, dt0) = w.stance_rate(sd, 1.0), w.stance_rate(sd, 0.0)
    g = sw / w.ST
    # land with only part of the ground speed (the stance takes the rest at contact): with all of it the foot
    # swung out past the landing point and came back, and the leg overstretched (IK missed by 13 mm); and
    # coming down (LAND_VZ, m per swing): level, the foot hung at landing height under the flight-high hips
    a = w.herm(a1, a0, da1 * g, da0 * g * w.LAND_V - Vector((0, 0, w.LAND_VZ)), s) + Vector((
        math.copysign(w.SWING_OUT, w.REF[sd]["ankle"].x) * math.sin(math.pi * s) ** 2, 0,
        w.CLEAR * math.sin(math.pi * s ** w.LIFT_EXP) ** 2))
    th = w.herm(t1, t0, dt1 * g, dt0 * g, s)
    r = s / w.TOES_RELAX
    psi = w.herm(-t1, 0.0, -dt1 * g * w.TOES_RELAX, 0.0, r) if r < 1.0 else 0.0
    # a toe-down landing (heels) meets the floor with the toes already flat: bend them in the last part of the
    # swing (they snapped 10 deg in one frame at contact)
    psi -= max(t0, 0.0) * w.smooth((s - (1.0 - w.TOES_PREP)) / w.TOES_PREP)
    return a, th, psi


def pelvis_plan(f):
    """Yaw with the leg going forward, hip drop and sway peaking around mid-stance (short stance: close to it)."""
    p = w.phase(f)
    mid = 2 * math.pi * (w.ST / 2) / w.CYCLE          # left mid-stance
    return -w.YAW * math.cos(p), -w.ROLL * math.cos(p - 0.8 * mid), w.SWAY * math.cos(p - mid)


def pelvis_matrix(f, dz):
    yaw, roll, sway = pelvis_plan(f)
    hh = w.REF["hips_head"]
    R = (Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Rotation(math.radians(roll), 4, "Y")
         @ Matrix.Rotation(math.radians(w.TILT), 4, "X"))   # +X tips the top forward
    return Matrix.Translation((sway, 0.0, dz)) @ Matrix.Translation(hh) @ R @ Matrix.Translation(-hh) @ w.REF["hips"]


def hip_need(sd, f, bend):
    """Pelvis offset that puts this ankle target at hip distance for a knee bent `bend` deg."""
    c = w.REF[sd]
    M = pelvis_matrix(f, 0.0) @ w.REF["hips"].inverted()
    t, h = leg_plan(sd, f)[0], M @ c["hip"]
    b = math.radians(bend)
    d2 = c["T"] ** 2 + c["S"] ** 2 + 2 * c["T"] * c["S"] * math.cos(b)
    return t.z + math.sqrt(max(0.0, d2 - (t.x - h.x) ** 2 - (t.y - h.y) ** 2)) - h.z


def bounce(f):
    """Hip shape: a sine dip of DOWN over each stance, lowest at UMIN of it (loading is quicker than the push),
    and a Hermite arc in each flight leaving and meeting the dip with its own speeds (no kink at either end)."""
    lf = w.CYCLE / 2 - w.ST
    k = (f - 1) % (w.CYCLE / 2)                        # both steps alike
    um = w.UMIN
    if k <= w.ST:
        u = k / w.ST
        v = 0.5 * u / um if u < um else 0.5 + 0.5 * (u - um) / (1 - um)
        return -w.DOWN * math.sin(math.pi * v)
    up = w.DOWN * math.pi * 0.5 / (1 - um) / w.ST * lf     # rise speed at take-off, per flight
    down = -w.DOWN * math.pi * 0.5 / um / w.ST * lf        # fall speed at landing
    return w.herm(0.0, 0.0, up, down, (k - w.ST) / lf)


def balance_ahead():
    """Landing point (AHEAD) that asks the same hip height at contact (knee KNEE_LAND) as at toe-off (KNEE_OFF):
    set by hand, one end always bound and the hips sank (v2 first try: toe-off 0.50 m behind, hips -11 cm)."""
    lo, hi = 0.05, w.TRAVEL
    for _ in range(30):
        w.AHEAD = (lo + hi) / 2
        d = hip_need("Left", 1, w.KNEE_LAND) - hip_need("Left", 1 + w.ST, w.KNEE_OFF)
        lo, hi = (w.AHEAD, hi) if d > 0 else (lo, w.AHEAD)     # contact asks higher: land further ahead
    print("landing %.3f m ahead of the standing ankle, toe-off %.3f m behind" % (w.AHEAD, w.TRAVEL - w.AHEAD))


def hip_heights():
    """Offset = bounce + the highest base the legs allow: every stance leg, and the leg about to land in the
    flight, reaches its target with the knee at KNEE_MIN or more (KNEE_LAND at contact: a straight knee at
    contact snapped to 30 deg the next frame; at 14 deg it still bent 19 deg in one frame)."""
    lf = w.CYCLE / 2 - w.ST
    base = []
    for f in range(1, w.CYCLE + 1):
        for sd, off in w.SIDES:
            k = (f - 1 - off) % w.CYCLE
            if k <= w.ST or k >= w.CYCLE - lf:
                knee = w.KNEE_LAND if k == 0 else w.KNEE_OFF if k == w.ST else w.KNEE_MIN
                base.append((hip_need(sd, f, knee) - bounce(f), f, sd, k))
    b0 = min(base)
    print("hip height set by %s leg at frame %d (its frame %d of the cycle)" % (b0[2], b0[1], b0[3]))
    out = [b0[0] + bounce(f) for f in range(1, w.CYCLE + 1)]
    i0, i1 = min(range(w.CYCLE), key=lambda i: out[i]), max(range(w.CYCLE), key=lambda i: out[i])
    print("pelvis offset %.3f (frame %d) .. %.3f m (frame %d), bob %.3f" % (
        out[i0], i0 + 1, out[i1], i1 + 1, out[i1] - out[i0]))
    print("  per frame (cm):", " ".join("%d:%.1f" % (i + 1, v * 100) for i, v in enumerate(out)))
    return out


def pose_frame(rig, f, dz):
    """w.pose_frame with the run's trunk lean (head kept level), bent elbows and back-biased arm swing."""
    P = rig.pose.bones
    p = w.phase(f)
    pg.reset_pose(rig)
    w.relax_hands(rig, p)
    pg.pose_arms_down(rig, 1.0)
    yaw, roll, _ = pelvis_plan(f)
    P["Hips"].matrix = pelvis_matrix(f, dz)
    bpy.context.view_layer.update()
    turn = w.CHEST * math.cos(p)
    rz = lambda d: Matrix.Rotation(math.radians(d), 3, "Z")  # noqa: E731
    ry = lambda d: Matrix.Rotation(math.radians(d), 3, "Y")  # noqa: E731
    rx = w.rx
    lean = w.LEAN
    about = w.about
    about(P["Spine"], P["Spine"].head.copy(),
          rx(w.LEAN_SPLIT * lean - w.TILT) @ rz(-yaw + 0.4 * turn) @ ry(-roll * w.ROLL_SPINE))
    about(P["Chest"], P["Chest"].head.copy(), rx((1.0 - w.LEAN_SPLIT) * lean) @ rz(0.6 * turn))
    about(P["Neck"], P["Neck"].head.copy(), rx(-0.5 * lean) @ rz(-0.5 * turn))
    about(P["Head"], P["Head"].head.copy(), rx(-0.5 * lean) @ rz(-0.5 * turn) @ ry(-roll * (1.0 - w.ROLL_SPINE)))
    for sd, sgn in (("Left", 1.0), ("Right", -1.0)):
        def swing(lag):
            return sgn * w.ARM * math.cos(p - lag)
        fwd = -swing(w.ARM_LAG) / w.ARM
        sh, up, lo, hand = (P[sd + n] for n in ("Shoulder", "UpperArm", "LowerArm", "Hand"))
        about(sh, sh.head.copy(), rz(sgn * w.SHOULDER * swing(w.SHOULDER_LAG) / w.ARM))
        about(up, up.head.copy(),
              ry(sgn * (w.ARC_BASE + w.ARC_IN * (0.5 + 0.5 * fwd) - w.ARM_OUT[sd][f - 1]))
              @ rx(swing(w.ARM_LAG) + w.ARM_BACK))
        about(lo, lo.head.copy(), Matrix.Rotation(math.radians(sgn * w.PALM_BACK), 3,
                                                  (hand.head - lo.head).normalized()))
        # elbow hinge square to the upper arm and to "ahead, turned CROSS deg in": an opened arm (ARM_OUT) keeps
        # the forearm heading forward; flexing about world X sent it out as far as the arm opened (v3 first try)
        c = math.radians(w.CROSS)
        ahead = Vector((-sgn * math.sin(c), -math.cos(c), 0.0))
        hinge = ahead.cross((lo.head - up.head).normalized()).normalized()
        about(lo, lo.head.copy(), Matrix.Rotation(
            -math.radians(w.ELBOW + w.ELBOW_SWING * 0.5 * (1.0 - swing(w.ELBOW_LAG) / w.ARM)), 3, hinge))
        about(hand, hand.head.copy(), rx(swing(w.HAND_LAG) - swing(w.ARM_LAG)))
    miss = 0.0
    for sd, _ in w.SIDES:
        t, th, psi = leg_plan(sd, f)
        miss = max(miss, w.solve_leg(rig, sd, t, th, psi, yaw))
    return miss


# ------------------------------------------------------------------ checks

def report_run(rig, boot, bases):
    """Contact point (heel edge while toe-up, else toe joint) per stance frame: speed and height; boot over
    the floor in the flight; stance knee bend; thigh lift."""
    P = rig.pose.bones
    C, ST = w.CYCLE, w.ST
    plan = w.TRAVEL / ST * 100
    rows = {sd: [] for sd, _ in w.SIDES}
    ankles = {sd: [] for sd, _ in w.SIDES}
    flight = []
    gi = {g.index: g.name for g in boot.vertex_groups}
    # each boot by its weights, not by the side of x = 0: with narrow feet a boot crosses it (w.report does)
    own = {sd: {v.index for v in boot.data.vertices if sum(
        g.weight for g in v.groups if gi[g.group].startswith(sd)) > 0.5} for sd, _ in w.SIDES}
    for f in range(1, C + 1):
        w.set_bases(rig, bases[f - 1])
        ev = boot.evaluated_get(bpy.context.evaluated_depsgraph_get())
        pts = [boot.matrix_world @ v.co for v in ev.to_mesh().vertices]
        ev.to_mesh_clear()
        ks = {sd: (f - 1 - off) % C for sd, off in w.SIDES}
        for sd, _ in w.SIDES:
            c = w.REF[sd]
            k = ks[sd]
            heel = foot_pitch(k / ST) < 0 if k <= ST else False
            # both contact points, as offsets from where they stand at rest (heel edge on the floor, toe joint)
            cp = (P[sd + "Foot"].matrix @ c["heel_local"] - c["heel"], P[sd + "Toes"].head - c["toes"], heel)
            th_, sh = P[sd + "UpperLeg"], P[sd + "LowerLeg"]
            bend = math.degrees((th_.tail - th_.head).angle(sh.tail - sh.head))
            dfoot = P[sd + "Foot"].matrix.to_3x3() @ c["foot"].inverted()
            dshin = sh.matrix.to_3x3() @ c["shin"].inverted()
            ankles[sd].append(math.degrees((dshin.inverted() @ dfoot).to_euler().x))   # vs the standing pose
            low = min(pts[i].z for i in own[sd])
            rows[sd].append((k, cp, bend, low))
        if all(k > ST for k in ks.values()):
            flight.append((f, min(p.z for p in pts)))
    for sd, _ in w.SIDES:
        r = sorted(rows[sd], key=lambda x: x[0])
        st = [x for x in r if x[0] <= ST]
        on = lambda x, y: 0 if x[1][2] and y[1][2] else 1   # noqa: E731  heel while both frames roll on it
        sp = [(st[i + 1][1][on(st[i], st[i + 1])] - st[i][1][on(st[i], st[i + 1])]).y * 100
              for i in range(len(st) - 1)]
        zs = [x[1][0 if x[1][2] else 1].z * 1000 for x in st]
        print("%s stance: contact speed %.2f..%.2f cm/frame (plan %.2f), contact off its rest height %.1f..%.1f mm; knee bend "
              "%s; boot lowest %.1f..%.1f mm; swing boot lowest >= %.1f mm" % (
                  sd, min(sp), max(sp), plan, min(zs), max(zs), " ".join("%.0f" % x[2] for x in st),
                  min(x[3] for x in st) * 1000, max(x[3] for x in st) * 1000,
                  min(x[3] for x in r if ST < x[0]) * 1000))
        print("  boot lowest per frame of its cycle (mm):", " ".join("%d:%.0f" % (x[0], x[3] * 1000) for x in r))
        print("  knee bend through the whole cycle:", " ".join("%d:%.0f" % (x[0], x[2]) for x in r))
    print("ankle bend against the standing pose %.1f..%.1f deg (greave vs boot: look at the close-ups)" % (
        min(min(a) for a in ankles.values()), max(max(a) for a in ankles.values())))
    print("flight frames (both feet up): " + ", ".join("%d: boot >= %.1f mm" % (f, z * 1000) for f, z in flight))
    print("speed %.2f m/s, stride %.2f m, stance %.0f %%, cadence %.0f steps/min" % (
        w.TRAVEL / ST * w.FPS, w.TRAVEL / ST * C, 100.0 * ST / C, 2 * 60.0 * w.FPS / C))


def behind(v, down):
    """Angle (deg) of v from the `down` line seen from the side, + = toward the back (+Y)."""
    back = Vector((0.0, -down.z, down.y))                 # down turned 90 deg toward +Y in the YZ plane
    return math.degrees(math.atan2(v.dot(back), v.dot(Vector((0.0, down.y, down.z)))))


def body_report(rig, bases):
    """Upper body as the eye reads it: hip-to-head lean from vertical, upper arm against the trunk line
    (+ = elbow behind the trunk), hand height (from hip joint to chin), thigh lift in front, pelvis and chest yaw."""
    P = rig.pose.bones
    down = Vector((0, 0, -1))
    lean, arm, hand, thigh, yaw = [], {"Left": [], "Right": []}, {"Left": [], "Right": []}, [], []
    droop = []      # hand below the forearm line, seen as the hand rises (author: "mirando hacia abajo")
    for f in range(1, w.CYCLE + 1):
        w.set_bases(rig, bases[f - 1])
        hip, head, neck = P["Hips"].head, P["Head"].head, P["Neck"].head
        b = behind(head - hip, Vector((0, 0, -1)))          # ~ +-180: the head is up
        lean.append(b - 180 if b > 0 else 180 + b)          # + = head ahead of the hips
        trunk = (hip - neck).normalized()
        for sd in arm:
            arm[sd].append(behind(P[sd + "LowerArm"].head - P[sd + "UpperArm"].head, trunk))
            hz = P[sd + "Hand"].head.z
            hand[sd].append((hz - P[sd + "UpperLeg"].head.z) / (head.z - P[sd + "UpperLeg"].head.z))
            thigh.append(-behind(P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head, down))
            fa = (P[sd + "Hand"].head - P[sd + "LowerArm"].head).normalized()
            hd = (P[sd + "MiddleProximal"].head - P[sd + "Hand"].head).normalized()
            droop.append(math.degrees(math.asin(max(-1.0, min(1.0, fa.z))) - math.asin(max(-1.0, min(1.0, hd.z)))))
        px = P["Hips"].matrix.to_3x3() @ Vector((-1, 0, 0))      # bone X is world -X at rest
        cx = P["UpperChest"].matrix.to_3x3() @ Vector((-1, 0, 0))
        yaw.append((math.degrees(math.atan2(px.y, px.x)), math.degrees(math.atan2(cx.y, cx.x))))
    print("lean hip->head from vertical %.1f..%.1f deg (mean %.1f)" % (min(lean), max(lean), sum(lean) / len(lean)))
    for sd in arm:
        print("%s upper arm vs trunk line %.0f .. %.0f deg (+ = elbow behind); hand height 0 = hip joint, 1 = head: "
              "%.2f..%.2f" % (sd, min(arm[sd]), max(arm[sd]), min(hand[sd]), max(hand[sd])))
    print("  left arm per frame:", " ".join("%d:%.0f" % (i + 1, a) for i, a in enumerate(arm["Left"])))
    print("hand pitched below the forearm, largest %.0f deg (v2: 24)" % max(droop))
    print("thigh lift in front, largest %.0f deg; pelvis yaw %.1f..%.1f, chest yaw %.1f..%.1f deg" % (
        max(thigh), min(y[0] for y in yaw), max(y[0] for y in yaw), min(y[1] for y in yaw), max(y[1] for y in yaw)))


# ------------------------------------------------------------------ video and close-ups

PANELS = dict(        # (label, rig turn, simulated skirt)
    m=[[("3/4", -60, False), ("perfil", -90, False)], [("frente", 0, False), ("3/4 de atrás", -150, False)]],
    f=[[("3/4, tela sobre huesos", -60, False), ("3/4, tela simulada", -60, True)],
       [("perfil, tela sobre huesos", -90, False), ("perfil, tela simulada", -90, True)]],
)
CMP_PANEL = dict(m=(0, 0), f=(0, 1))     # the 3/4 tile kept for the male vs female video


def sim_obj(skirt, rig):
    st = bpy.data.objects.new("falda_paso", skirt.data.copy())
    bpy.context.scene.collection.objects.link(st)
    st.shape_key_clear()
    st.parent = rig
    return st


def video(sx, rig, skirt, sims, cycles=3):
    tiles, cmp = os.path.join(w.OUT, "_video"), os.path.join(w.OUT, "_tres_cuartos")
    os.makedirs(tiles, exist_ok=True)
    os.makedirs(cmp, exist_ok=True)
    st = sim_obj(skirt, rig) if sims else None
    for n in range(w.CYCLE * cycles):
        f = 1 + n % w.CYCLE
        bpy.context.scene.frame_set(f)
        if st:
            st.data.vertices.foreach_set("co", [x for p in sims[f - 1] for x in p])
            st.data.update()
        rows = []
        for i, row in enumerate(PANELS[sx]):
            line = []
            for j, (lab, rz, use_sim) in enumerate(row):
                if st:
                    skirt.hide_render, st.hide_render = use_sim, not use_sim
                path = os.path.join(tiles, "t_%d%d.png" % (i, j))
                ap.tile(rig, rz, w.LABEL + ", " + lab, path, 0.95, 2.0)
                if (i, j) == CMP_PANEL[sx]:
                    shutil.copy(path, os.path.join(cmp, "f%04d.png" % (n + 1)))
                line.append(path)
            rows.append(line)
        pg.stitch(rows, os.path.join(tiles, "f%04d.png" % (n + 1)))
    if st:
        skirt.hide_render = False
        bpy.data.objects.remove(st)
    print("frames in", os.path.abspath(tiles))


def closeups(rig):
    """Contact sheets: feet in profile and from the front, hands at 3/4, every other frame."""
    d = os.path.join(w.OUT, "_cerca")
    os.makedirs(d, exist_ok=True)
    frames = list(range(1, w.CYCLE + 1, 2))
    for name, rz, pz, ortho in (("pies_perfil", -90, 0.28, 0.9), ("pies_frente", -20, 0.28, 0.9),
                                ("manos", -60, 1.0, 1.1)):
        paths = []
        for f in frames:
            bpy.context.scene.frame_set(f)
            p = os.path.join(d, "%s_%02d.png" % (name, f))
            ap.tile(rig, rz, "%d" % f, p, pz, ortho)
            paths.append(p)
        rows = [paths[i:i + 6] for i in range(0, len(paths), 6)]
        pg.stitch(rows, os.path.join(d, name + ".png"))
    print("close-ups in", os.path.abspath(d))


def side_by_side(n_frames=132):
    """correr_m | correr_f at 3/4, each looping its own cycle (both renders hold whole cycles)."""
    src = {sx: os.path.join(ANIM, "correr_" + sx, "_tres_cuartos") for sx in ("m", "f")}
    have = {sx: len([x for x in os.listdir(d) if x.startswith("f")]) for sx, d in src.items()}
    out = os.path.join(ANIM, "correr_m_vs_f")
    os.makedirs(out, exist_ok=True)
    for n in range(n_frames):
        pg.stitch([[os.path.join(src[sx], "f%04d.png" % (1 + n % have[sx])) for sx in ("m", "f")]],
                  os.path.join(out, "f%04d.png" % (n + 1)))
    print("side by side frames in", os.path.abspath(out))


def before_after(n_frames=220, old="_video_v1", quad=None, name="correr_antes_ahora"):
    """Profile, v1 (left) against v2 (right), male row over female row. v1 frames were kept in _video_v1 (2 x 2
    tiles: male profile at top right, female simulated profile at bottom right); 220 frames close 22- and
    20-frame loops alike."""
    import numpy as np
    out = os.path.join(ANIM, name)
    os.makedirs(out, exist_ok=True)
    quad = quad or dict(m=(0, 1), f=(1, 1))
    src = {(sx, v): os.path.join(ANIM, "correr_" + sx, d) for sx in quad for v, d in (("v1", old), ("v2", "_video"))}
    count = {k: len([x for x in os.listdir(d) if x.startswith("f")]) for k, d in src.items()}
    for n in range(n_frames):
        rows = [np.concatenate([_crop(os.path.join(src[(sx, v)], "f%04d.png" % (1 + n % count[(sx, v)])), quad[sx])
                                for v in ("v1", "v2")], axis=1) for sx in ("m", "f")]
        _save_rgba(np.concatenate(rows[::-1], axis=0), os.path.join(out, "f%04d.png" % (n + 1)))  # bottom-up
    print("before / after frames in", os.path.abspath(out))


def _crop(path, rc):
    """Quadrant (row, col) of a 2 x 2 video frame, as a bottom-up RGBA array."""
    import numpy as np
    im = bpy.data.images.load(path)
    wd, ht = im.size
    a = np.empty(wd * ht * 4, dtype=np.float32)
    im.pixels.foreach_get(a)
    bpy.data.images.remove(im)
    a = a.reshape(ht, wd, 4)                       # rows bottom-up
    r0 = ht // 2 if rc[0] == 0 else 0
    return a[r0:r0 + ht // 2, rc[1] * wd // 2:(rc[1] + 1) * wd // 2]


def _save_rgba(a, path):
    img = bpy.data.images.new("ba", a.shape[1], a.shape[0], alpha=True)
    img.pixels.foreach_set(a.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def styles_grid(n_frames=180):
    """Per sex, one video: a column per class style, 3/4 on top and profile below, each tile looping its own
    cycle (correr_<sx>[_<style>]/_video, 2 x 2 frames)."""
    import numpy as np
    tiles = dict(m=((0, 0), (0, 1)), f=((0, 1), (1, 1)))     # (3/4, profile): the female's with simulated cloth
    for sx in ("m", "f"):
        out = os.path.join(ANIM, "correr_estilos_" + sx)
        os.makedirs(out, exist_ok=True)
        src = [os.path.join(ANIM, "correr_" + sx + ("" if s == "base" else "_" + s), "_video") for s in STYLE_ORDER]
        count = [len([x for x in os.listdir(d) if x.startswith("f")]) for d in src]
        for n in range(n_frames):
            rows = [np.concatenate([_crop(os.path.join(d, "f%04d.png" % (1 + n % c)), q) for d, c in zip(src, count)],
                                   axis=1) for q in tiles[sx]]
            _save_rgba(np.concatenate(rows[::-1], axis=0), os.path.join(out, "f%04d.png" % (n + 1)))
        print("styles frames in", os.path.abspath(out))


# ------------------------------------------------------------------ arms vs the armour on the trunk

TORSO_BONES = {"Hips", "Spine", "Chest", "UpperChest", "Neck",
               "LeftBust1", "LeftBust2", "RightBust1", "RightBust2"}
FORE = ("LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")
TORSO_GAP = 0.003      # m kept between forearm, hand, bracer or elbow cop and the trunk or its armour
TORSO_NEAR = 0.08      # m: farther than this from the trunk is not measured


def _dominant(o):
    names = {g.index: g.name for g in o.vertex_groups}
    return [names[max(v.groups, key=lambda g: g.weight).group] if v.groups else None for v in o.data.vertices]


def _side_fore(n):
    for sd in ("Left", "Right"):
        if n and n.startswith(sd) and n[len(sd):].startswith(FORE):
            return sd
    return None


def torso_parts(body, skirt):
    """Arm points: the body's forearm and hand, and every piece that rides on them (bracers, elbow cops).
    Trunk: the body's faces all on trunk bones, and every piece mostly on them (breastplate, belt). The skirt
    is clear_hands' job; shoulder pads (upper arm only) are left alone."""
    arm, trunk = [], []
    for o in bpy.data.objects:
        if o.type != "MESH" or o is skirt or o.hide_render:
            continue
        dom = _dominant(o)
        fore = [(i, _side_fore(n)) for i, n in enumerate(dom) if _side_fore(n)]
        if o is body:
            arm.append((o, fore))
            trunk.append((o, [p.index for p in o.data.polygons if all(dom[i] in TORSO_BONES for i in p.vertices)]))
            continue
        on_arm = [(i, sd) for i, n in enumerate(dom) for sd in [_arm_side(n)] if sd]
        if len(on_arm) > 0.6 * len(dom) and len(fore) > 0.05 * len(dom):    # elbow cops: 12 % forearm
            arm.append((o, on_arm))
        elif sum(n in TORSO_BONES for n in dom) > 0.6 * len(dom):
            trunk.append((o, None))
    print("arms vs trunk: arm pieces %s; trunk pieces %s" % ([o.name for o, _ in arm], [o.name for o, _ in trunk]))
    return arm, trunk


def _arm_side(n):
    for sd in ("Left", "Right"):
        if n and n.startswith(sd) and (n[len(sd):].startswith(FORE) or n[len(sd):] == "UpperArm"):
            return sd
    return None


def _evaluated(o):
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    pts = [o.matrix_world @ v.co for v in me.vertices]
    polys = [p.vertices[:] for p in me.polygons]
    ev.to_mesh_clear()
    return pts, polys


def torso_pen(rig, arm, trunk):
    """Deepest arm point inside the trunk or its armour per side (m, + TORSO_GAP; 0 = clear), and that point's
    distance from the shoulder. Inside = behind the nearest surface's normal (closed, outward-facing shells)."""
    from mathutils.bvhtree import BVHTree
    trees = []
    for o, faces in trunk:
        pts, polys = _evaluated(o)
        if faces is not None:
            polys = [polys[i] for i in faces]
        trees.append(BVHTree.FromPolygons(pts, polys))
    out = {"Left": (0.0, 0.5), "Right": (0.0, 0.5)}
    for o, idx in arm:
        pts, _ = _evaluated(o)
        for i, sd in idx:
            p = pts[i]
            for t in trees:
                loc, nrm, _, dist = t.find_nearest(p, TORSO_NEAR)
                if loc is None:
                    continue
                d = TORSO_GAP - (p - loc).dot(nrm)
                if d > out[sd][0]:
                    out[sd] = (d, (p - rig.matrix_world @ rig.pose.bones[sd + "UpperArm"].head).length)
    return out


def _harmonics(v, n_h=3):
    n = len(v)
    sm = [sum(v) / n] * n
    for h in range(1, n_h + 1):
        c = sum(x * math.cos(2 * math.pi * h * i / n) for i, x in enumerate(v)) * 2 / n
        s = sum(x * math.sin(2 * math.pi * h * i / n) for i, x in enumerate(v)) * 2 / n
        sm = [sm[i] + c * math.cos(2 * math.pi * h * i / n) + s * math.sin(2 * math.pi * h * i / n) for i in range(n)]
    return sm


def clear_torso(rig, body, skirt, bases, rounds=10):
    """Open each arm (w.ARM_OUT, the same opening clear_hands uses), frame by frame, until forearm, hand,
    bracer and elbow cop stay TORSO_GAP off the trunk and its armour. v2 crossed the female forearms into the
    breastplate (author, 2026-11-23). Need spread over +-2 frames, eased by three harmonics, measured again."""
    arm, trunk = torso_parts(body, skirt)
    for r in range(rounds + 1):
        pens = []
        for f in range(1, w.CYCLE + 1):
            w.set_bases(rig, bases[f - 1])
            pens.append(torso_pen(rig, arm, trunk))
        worst = {sd: max(p[sd][0] for p in pens) - TORSO_GAP for sd in ("Left", "Right")}
        print("arms vs trunk, round %d: deepest %.1f mm (L) %.1f mm (R) inside; arm opening up to %.1f / %.1f deg" % (
            r, worst["Left"] * 1000, worst["Right"] * 1000, max(w.ARM_OUT["Left"]), max(w.ARM_OUT["Right"])))
        if r == rounds or all(max(p[sd][0] for p in pens) - TORSO_GAP < 1.5e-3 for sd in ("Left", "Right")):
            print("  per frame (mm, L/R):", " ".join("%d:%.0f/%.0f" % (i + 1, (p["Left"][0] - TORSO_GAP) * 1000,
                                                                       (p["Right"][0] - TORSO_GAP) * 1000)
                                                     for i, p in enumerate(pens)))
            print("  opening per frame (deg, L/R):", " ".join("%d:%.0f/%.0f" % (i + 1, a, b) for i, (a, b) in
                                                            enumerate(zip(w.ARM_OUT["Left"], w.ARM_OUT["Right"]))))
            return bases
        for sd in ("Left", "Right"):
            # a first try (x1.3, +-2 frames, 3 harmonics, at least 70 % of the raw need) overshot: 26-34 deg open
            # at mid-swing, where 6 deg was enough ("alas de pollo"); now small steps, only where still inside
            need = [math.degrees(math.atan(p[sd][0] / max(p[sd][1], 0.15))) for p in pens]
            need = [max(need[(i + j) % w.CYCLE] for j in range(-1, 2)) for i in range(w.CYCLE)]
            sm = _harmonics(need, 5)
            w.ARM_OUT[sd] = [a + max(0.0, b) for a, b in zip(w.ARM_OUT[sd], sm)]
        bases = w.plan_bases(rig)
    return bases


# ------------------------------------------------------------------ main

def setup(sx, style="base"):
    vals = dict(COMMON, **SEX[sx])
    if style != "base":
        st = STYLE[style]
        vals.update(st.get("=", {}))
        vals.update({k: vals[k] + d for k, d in st.get("+", {}).items()})
        vals.update({k: vals[k] + d for k, d in st.get(sx + "+", {}).items()})      # per-sex extra
        vals.update(st.get(sx + "=", {}))
        vals.update({k: vals[k] * m for k, m in st.get("*", {}).items()})
        vals["ACTION"] += "_" + style.capitalize()
        vals["LABEL"] += ", " + style
        assert vals["CYCLE"] % 2 == 0 and vals["ST"] < vals["CYCLE"] // 2
    for k, v in vals.items():
        setattr(w, k, v)
    w.OUT = os.path.join(ANIM, "correr_" + sx + ("" if style == "base" else "_" + style))
    w.SIDES = (("Left", 0), ("Right", w.CYCLE // 2))
    w.ARM_OUT = {"Left": [0.0] * w.CYCLE, "Right": [0.0] * w.CYCLE}
    w.TWIST[0] = 0.0
    # the run replaces these walk functions; w's own helpers (plan_bases, clear_*, sim_skirt...) call them
    w.stance, w.leg_plan, w.pelvis_plan, w.pelvis_matrix = stance, leg_plan, pelvis_plan, pelvis_matrix
    w.hip_heights, w.pose_frame = hip_heights, pose_frame


def main(args):
    if "mvsf" in args:
        side_by_side()
        return
    if "antes" in args:
        before_after()
        return
    if "v2v3" in args:      # 3/4 (arms vs breastplate), v2 frames kept in _video_v2; male 3/4 top left, female 3/4 sim top right
        before_after(old="_video_v2", quad=dict(m=(0, 0), f=(0, 1)), name="correr_v2_v3")
        return
    if "estilos" in args:
        styles_grid()
        return
    sx = next(a for a in args if a in SEX)
    style = next((a for a in args if a in STYLE), "base")
    setup(sx, style)
    os.makedirs(w.OUT, exist_ok=True)
    path = os.path.join(ap.OUT, w.KIT + ".blend")
    print("kit:", path, "saved", __import__("time").ctime(os.path.getmtime(path)))
    bpy.ops.wm.open_mainfile(filepath=path)
    ob = bpy.data.objects
    for o in list(ob):                  # base pieces and the closed helmet are kept hidden for render
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    skirt = ob[w.SKIRT]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith(w.BOOT))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if w.HEELS:
        fl.TACON_JSON = os.path.join(w.OUT, "tacon_medido.json")   # heel_lift writes it: not the kit's file
        fl.heel_lift(body, rig)
    capture(rig, boot)
    balance_ahead()
    w.LEG_CHECK_Z = w.REF["Left"]["hip"].z * 0.5 + 0.2   # below the knee cops (walk, female: 0.68)
    legs = [body, boot] + [o for o in ob if o.type == "MESH" and o.name.startswith(w.KNEES)]
    bases = clear_torso(rig, body, skirt, w.clear_legs(rig, legs, w.plan_bases(rig)))
    bases = w.clear_hands(rig, body, skirt, bases)
    report_run(rig, boot, bases)
    body_report(rig, bases)
    sims = None
    if sx == "f" and "nosim" not in args:
        if "q16" in args:      # the kit's cloth with twice the steps per frame (the kit's file is not touched)
            fll.WALK_SIM = dict(fll.WALK_SIM, quality=16)
            print("cloth:", fll.WALK_SIM)
        sims = w.sim_skirt(body, rig, skirt, bases)
        verts = w.hand_verts(body)
        deep = {"Left": 0.0, "Right": 0.0}
        for f in range(1, w.CYCLE + 1):
            w.set_bases(rig, bases[f - 1])
            p = w.hand_pen(body, w.skirt_tree(sims[f - 1], skirt), verts)
            deep = {sd: max(deep[sd], p[sd] - w.HAND_GAP) for sd in deep}
        print("hands vs simulated skirt: deepest finger inside %.1f mm (L) %.1f mm (R)" % (
            deep["Left"] * 1000, deep["Right"] * 1000))
    act = w.key_action(rig, bases)
    print("action %s frames %s fps %d" % (act.name, tuple(act.frame_range), w.FPS))
    print("loop_check:", w.loop_check.run(object=rig.name, action=act.name, frames=[1, w.CYCLE + 1]))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(w.OUT, os.path.basename(w.OUT) + ".blend"), copy=True)
    if "cerca" in args:
        closeups(rig)
    if "video" in args and (sims or sx == "m"):
        video(sx, rig, skirt, sims)
    if "export" in args:
        w.export_clip(rig)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
