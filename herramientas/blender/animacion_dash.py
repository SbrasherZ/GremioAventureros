"""Dash clips, unarmed, one-shot: forward and backward, male (gothic set, flat boots) and female (long-skirt kit,
heels). Not a cycle: anticipation, explosive push, a low short flight, a braking landing, settle to the stand.

Built on the walk and the run (imported as `w` and `rr`, left untouched): the run's per-sex setup and standing
capture, the walk's two-bone leg IK, hand and leg clearance, bake and export. The plan is a set of key channels
per clip (hips offset and lean, each foot's ground position, lift and pitch, each arm's swing, elbow and opening),
interpolated with the sitting clip's monotone cubic (`sn.mono`): a value held between two equal keys stays
exactly still (planted feet do not slide) and every clip starts and ends at rest with zero speed.

  ROOT MOTION: the travel is in the Hips location (feet are planted in the world). Unity: import as Humanoid
  with the root position XZ not baked into the pose, so the Animator moves the character; the distance is
  printed per clip ("travel") and listed in the skill.

  forward (DashFwd): crouch and load (both arms back), push with the left leg while the right knee drives,
  the trunk thrown forward (pelvis tilt + spine), opposite arm drive, a 4-frame flight, the right foot lands
  ahead of the hips and brakes (male on the heel, female on the forefoot), the left foot comes through and
  lands beside it, hips rise and the trunk recovers to the stand.
  backward (DashBack): a small crouch onto the balls of the feet, both legs push from the front of the foot,
  trunk leaning a little forward with both arms forward as counterweight, low flight, land on the balls of the
  feet (left, then right), heels settle, stand.

  blender -b --factory-startup --python animacion_dash.py -- m|f fwd|back [nosim] [cerca] [video] [export]
  blender -b --factory-startup --python animacion_dash.py -- mvsf fwd|back   (side by side, after both videos)
Writes salida/Animaciones/dash_<m|f>/ (ignored by git); videos are encoded with animacion_encode.py.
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
import animacion_correr as rr  # noqa: E402
import animacion_sentarse as sn  # noqa: E402

ap, pg, fl, fll = w.ap, w.pg, w.fl, w.fll
ANIM = os.path.join(ap.OUT, "..", "Animaciones")

# Upper body, shared
TILT_SH = 0.5           # share of the trunk lean taken by the pelvis (the rest by spine and chest)
CHEST_K = 0.6           # chest turns against the pelvis yaw by this share
LAG = dict(chest=0.7, head=1.5, arm=0.6, elbow=1.2, hand=2.0)   # frames these trail (0 at both ends)
SHOULDER = 9.0          # collarbone turn at a 60 deg arm swing
ARC_IN = 12.0           # forward-swinging arm comes in toward the body (deg at 60 deg forward)
PALM_BACK = 6.0
HAND_DRAG = 0.8         # hand bends back by this share of the arm's lead over it
KNEE_FLOOR = 3.0        # a planted leg is never asked straighter than this (deg; standing keeps its rest bend)
CORR_W = 3.5            # frames over which the hips are eased down where a planted leg would not reach
OPEN_MAX = 12.0         # largest arm opening clear_hands may use (deg): past it the skinned skirt is the problem
#                         (a thigh-weighted panel standing out like a board, kit-animaciones Bitácora 13); the
#                         simulated skirt is measured too
HOLD, PRE = 12, 6       # video: standing frames before, frames holding the last pose after

N = [0]                 # frames in the clip being built
CLIP = {}               # channel -> [(frame, value)]
MISS = []               # per frame largest ankle miss (m)
HZ = []                 # per frame hips height offset used (after the reach correction)


def K(*a):
    """K(f0, v0, f1, v1, ...) -> [(f, v)]"""
    return [(a[i], a[i + 1]) for i in range(0, len(a), 2)]


def env(f, ramp=5.0):
    """0 at the first and last frame, 1 from `ramp` frames in: per-frame fixes (arm opening) keep the stand."""
    return w.smooth(min(f - 1, N[0] - f) / ramp)


def ch(name, t, lag=0.0):
    ks = CLIP[name]
    if lag:
        t = t - lag * math.sin(math.pi * (t - 1) / (N[0] - 1))
    return sn.mono([k[0] for k in ks], [k[1] for k in ks], t)


# ------------------------------------------------------------------ the clips (keys)
# Feet: fx, fy, fz offset of the foot from where it stands (m; -y = forward), fp pitch (deg, + = heel up /
# toes down, rolls on the toe joint; - = toes up, rolls on the heel edge), fc 1 = on the ground (toes kept
# flat), ft extra toe bend. Hips: hx, hy, hz (m), pitch = trunk lean (deg, + forward), yaw (+ = right hip
# forward), roll. Arms: aw swing (deg, + = back), ae elbow bend, ao opening (deg out).

# Dash distances (coordinator 2026-11-23: 1.4-1.6 m was short for a game dash). Change here and regenerate; the
# flight speed follows from them (stretching the root in Unity would slide the feet).
DASH_FWD = dict(m=2.5, f=2.2)           # m, where both feet stand at the end
DASH_BACK = dict(m=1.75, f=1.6)


def forward(sx):
    """v2, a sprint start (v1 read as a jog stride): hips back and down with the trunk already leaning and the
    weight on the push foot's ball; the push leg straightens toe to hip in line with the trunk (~45 deg); a
    6-frame skimming flight; the brake leg lands far ahead and the boot skids a few cm while the knee takes it
    to 60-80 deg; the lean holds through the landing and comes up in the absorption."""
    m = sx == "m"
    D = DASH_FWD[sx]
    SL = 0.07 if m else 0.05                # brake foot skids this far after touching (m)
    AH = 0.45 if m else 0.40                # brake foot lands this far ahead of the hips
    T = 0.80 if m else 0.70                 # hips ahead at toe-off (frame 12): push leg and trunk in one line
    L18 = D - SL - AH                       # hips at the landing (frame 18)
    V = (L18 - T) / 6.0                     # flight speed, constant (m/frame)
    P = T + 0.06                            # hips travel in the push (from 6 cm back)
    C = 0.16 if m else 0.14                 # load depth
    LEAN = 54.0 if m else 53.0              # same drive for her (v1: 33 deg read as a hop); 48 gave a 40 deg
    #                                         hip-neck line
    TO = 46.0 if m else 34.0                # push foot pitch at toe-off (heels already pitch hers 28 deg)
    AW, AE = (78.0, 108.0) if m else (66.0, 112.0)
    OUT = 0.05 if m else 0.02               # push leg goes around the planted one
    c = dict(
        N=32, TILT=0.75,                    # pelvis takes 75 % of the lean: the push leg in line with the trunk
        hx=K(1, 0.0, 32, 0.0),
        hy=K(1, 0.0, 3, 0.03, 5, 0.06, 8, 0.06 - 0.22 * P, 10, 0.06 - 0.55 * P, 12, -T, 14, -(T + 2 * V),
             16, -(T + 4 * V), 18, -L18, 19, -(L18 + 0.30 * (SL + AH)), 20, -(L18 + 0.54 * (SL + AH)),
             21, -(L18 + 0.72 * (SL + AH)), 22, -(L18 + 0.85 * (SL + AH)), 24, -(L18 + 0.95 * (SL + AH)),
             26, -(L18 + 0.99 * (SL + AH)), 28, -D, 32, -D),
        # low and level in the flight, at the height the straight push leg reaches (planned at -C the reach
        # correction pulled the take-off down 12 cm and the hips hopped back up 13 cm in the air)
        hz=K(1, 0.0, 5, -C, 8, -C - 0.04, 12, -C - 0.11, 15, -C - 0.09, 18, -C - 0.09, 21, -C - 0.06,
             24, -C - 0.01, 27, -0.09, 30, -0.02, 32, 0.0),
        pitch=K(1, 0.0, 5, 32.0, 9, LEAN - 4, 12, LEAN, 15, LEAN - 2, 18, LEAN - 6, 20, LEAN - 12, 22, 26.0,
                25, 14.0, 29, 3.0, 32, 0.0),
        yaw=K(1, 0.0, 5, -5.0, 10, 9.0 if m else 12.0, 14, 8.0, 18, 4.0, 22, -4.0 if m else -6.0, 26, 0.0, 32, 0.0),
        roll=K(1, 0.0, 32, 0.0),
        headk=K(1, 0.5, 32, 0.5),
        # brake (right): heel off as the load ends, knee drives high, reaches far ahead, lands and skids SL
        fx_R=K(1, 0.0, 32, 0.0),
        # reaches ahead only as far as the leg goes (sent to the landing spot early it missed by 8-10 cm)
        fy_R=K(1, 0.0, 7, 0.0, 10, -0.40, 12, -(T + 0.15), 15, -(T + 3 * V + 0.50), 16.5, -(T + 4.5 * V + 0.47),
               17.5, -(D - SL - 0.015), 18, -(D - SL),
               21, -D, 32, -D),
        fz_R=K(1, 0.0, 7, 0.0, 8, 0.04, 10, 0.20, 12, 0.24, 14, 0.16, 16, 0.06, 17.5, 0.01, 18, 0.0, 32, 0.0),
        fp_R=(K(1, 0.0, 5, 0.0, 6, 14.0, 8, 30.0, 11, 10.0, 14, -5.0, 16, -14.0, 18, -12.0, 20, -4.0, 22, 0.0,
                32, 0.0) if m else
              K(1, 0.0, 5, 0.0, 6, 14.0, 8, 30.0, 11, 10.0, 14, 8.0, 16, 14.0, 18, 12.0, 21, 6.0, 24, 0.0, 32, 0.0)),
        fc_R=K(1, 1.0, 7, 1.0, 7.6, 0.0, 17.6, 0.0, 18, 1.0, 32, 1.0),
        ft_R=K(1, 0.0, 32, 0.0),
        # push (left): weight on its ball in the load, straightens in line with the trunk, toe-off at 12, heel
        # kicks up, comes through around the right and lands beside it
        fx_L=K(1, 0.0, 12, 0.0, 18, OUT, 20, OUT * 0.8, 22, 0.0, 32, 0.0),
        fy_L=K(1, 0.0, 12, 0.0, 13, -0.24, 15, -0.70, 18, -1.40 * D / 2.5, 20, -(D - 0.25), 22, -D, 32, -D),
        fz_L=K(1, 0.0, 12, 0.0, 13, 0.07, 15, 0.22, 17, 0.28, 19, 0.18, 21, 0.05, 22, 0.0, 32, 0.0),
        fp_L=(K(1, 0.0, 4, 12.0, 8, 24.0, 12, TO, 14, TO + 4, 17, 25.0, 20, 5.0, 22, 0.0, 32, 0.0) if m else
              K(1, 0.0, 4, 10.0, 8, 20.0, 12, TO, 14, TO + 4, 17, 22.0, 20, 10.0, 22, 6.0, 25, 0.0, 32, 0.0)),
        fc_L=K(1, 1.0, 12.4, 1.0, 13, 0.0, 21.6, 0.0, 22, 1.0, 32, 1.0),
        ft_L=K(1, 0.0, 32, 0.0),
        # arms: both back in the load, then the left drives up to the chin and the right goes back beside the hip;
        # they swap as the left leg comes through, open a little for balance, and hang
        aw_L=K(1, 0.0, 5, 35.0, 9, -45.0, 12, -AW, 16, -AW + 8, 18, -AW * 0.7, 21, -10.0, 24, 8.0, 28, 0.0, 32, 0.0),
        # her rear arm stays a little higher: at 0.6 its hand went 27 mm into the skirt's back in the flight
        aw_R=K(1, 0.0, 5, 35.0, 9, 45.0, 12, AW * (0.7 if m else 0.5), 16, AW * (0.65 if m else 0.45),
               18, AW * 0.4, 21, -20.0, 24, -8.0, 28, 0.0, 32, 0.0),
        ae_L=K(1, 0.0, 5, 25.0, 12, AE, 16, AE - 6, 21, 30.0, 26, 6.0, 32, 0.0),
        ae_R=K(1, 0.0, 5, 25.0, 12, 55.0 if m else 75.0, 16, 55.0 if m else 75.0, 21, 35.0, 26, 6.0, 32, 0.0),
        ao_L=K(1, 0.0, 16, 0.0, 19, 12.0 if m else 7.0, 23, 8.0 if m else 4.0, 28, 0.0, 32, 0.0),
        ao_R=K(1, 0.0, 5, 0.0, 9, 6.0 if m else 10.0, 16, 6.0 if m else 10.0, 19, 12.0 if m else 7.0,
               23, 8.0 if m else 4.0, 28, 0.0, 32, 0.0),
    )
    return c


def backward(sx):
    """v2, an evasion step (v1 was a two-footed bunny hop): the hips start back first with the trunk leaning
    forward as counterweight; the right foot reaches back while the left (front) foot alone pushes; the right
    lands first on its ball and takes a deep absorption; the left swings back under the hips and lands beside it
    while the body still absorbs, with no stop on the way. Guard arms."""
    m = sx == "m"
    D = DASH_BACK[sx]
    AHB = 0.30 if m else 0.27               # rear foot lands this far behind the hips (frame 15)
    T = 0.62 if m else 0.56                 # hips back at the push foot's toe-off (frame 10)
    L15 = D - AHB
    V = (L15 - T) / 5.0
    LEAN = 24.0 if m else 22.0
    TO = 40.0 if m else 30.0
    LAND = 18.0 if m else 22.0              # lands on the ball, toes down
    AW, AE = (38.0, 95.0) if m else (30.0, 105.0)
    c = dict(
        # 34 frames. The left foot comes down straight beside the right while the body still absorbs (v2 landed it
        # ahead and out, held it 6 frames and stepped: author 2026-11-23 "se traba ahí la pierna y luego la
        # posiciona normal")
        N=34, TILT=0.5,
        hx=K(1, 0.0, 34, 0.0),
        hy=K(1, 0.0, 4, 0.06, 6, 0.15, 8, 0.15 + 0.55 * (T - 0.15), 10, T, 12, T + 2 * V, 14, T + 4 * V, 15, L15,
             16, L15 + 0.45 * AHB, 17, L15 + 0.70 * AHB, 18, L15 + 0.82 * AHB, 21, L15 + 0.88 * AHB,
             24, L15 + 0.93 * AHB, 28, D, 34, D),
        # low at the push (the front leg reaches 45 deg ahead), little rise in the air (planned high, the reach
        # correction dropped the take-off 16 cm and the hips rose 16 cm in the flight)
        hz=K(1, 0.0, 4, -0.05, 8, -0.13, 10, -0.20, 12.5, -0.16, 15, -0.14, 18, -0.20 if m else -0.18, 21, -0.14,
             24, -0.08, 27, -0.035, 30, -0.008, 32, 0.0, 34, 0.0),
        pitch=K(1, 0.0, 4, 16.0, 8, LEAN, 12, LEAN - 2, 15, LEAN - 2, 18, LEAN + 4, 22, 16.0, 26, 6.0, 29, 2.0,
                32, 0.0, 34, 0.0),
        yaw=K(1, 0.0, 6, -8.0, 12, -10.0, 18, -4.0, 23, 1.5, 27, 0.0, 34, 0.0),
        roll=K(1, 0.0, 34, 0.0),
        headk=K(1, 0.9, 34, 0.9),
        # rear (right): heel up first, reaches back, lands first on its ball
        fx_R=K(1, 0.0, 34, 0.0),
        fy_R=K(1, 0.0, 4.5, 0.0, 6, 0.12, 9, 0.55, 12, 1.2 * D / 1.75, 14, D - 0.06, 15, D, 34, D),
        fz_R=K(1, 0.0, 4.5, 0.0, 5.3, 0.04, 7, 0.08, 11, 0.10, 13.5, 0.05, 14.6, 0.008, 15, 0.0, 34, 0.0),
        fp_R=K(1, 0.0, 3, 10.0, 5, 25.0, 8, 20.0, 12, LAND + 6, 15, LAND, 19, 10.0, 23, 0.0, 34, 0.0),
        fc_R=K(1, 1.0, 4.8, 1.0, 5.4, 0.0, 14.6, 0.0, 15, 1.0, 34, 1.0),
        ft_R=K(1, 0.0, 34, 0.0),
        # front (left): the only push, toe-off at 10, swings back under the hips and lands beside the right on its
        # ball at 20.5, then the heel comes down
        fx_L=K(1, 0.0, 34, 0.0),
        fy_L=K(1, 0.0, 10, 0.0, 11, 0.13, 12, 0.35, 15, 0.95 * D / 1.75, 17, D - 0.22, 19, D - 0.05, 20.5, D, 34, D),
        fz_L=K(1, 0.0, 10, 0.0, 11, 0.05, 13, 0.10, 16, 0.08, 18, 0.05, 19.6, 0.018, 20.5, 0.0, 34, 0.0),
        fp_L=K(1, 0.0, 4, 6.0, 8, 22.0, 10, TO, 13, 22.0, 18, LAND, 20.5, LAND - 6, 23, 6.0, 26, 0.0, 34, 0.0),
        fc_L=K(1, 1.0, 10.4, 1.0, 11, 0.0, 20.1, 0.0, 20.5, 1.0, 34, 1.0),
        ft_L=K(1, 0.0, 34, 0.0),
        aw_L=K(1, 0.0, 4, 15.0, 8, -AW, 13, -AW - 4, 18, -AW + 6, 23, -12.0, 28, 0.0, 34, 0.0),
        aw_R=K(1, 0.0, 4, 13.0, 8, -AW + 4, 13, -AW, 18, -AW + 10, 23, -10.0, 28, 0.0, 34, 0.0),
        ae_L=K(1, 0.0, 4, 20.0, 8, AE, 13, AE + 5, 18, AE - 10, 24, 22.0, 30, 4.0, 34, 0.0),
        ae_R=K(1, 0.0, 4, 20.0, 8, AE - 8, 13, AE, 18, AE - 15, 24, 22.0, 30, 4.0, 34, 0.0),
        # out a little in the crouch: the thighs coming forward met the hanging hands (female, 12 mm)
        ao_L=K(1, 0.0, 4, 7.0, 8, 6.0, 18, 10.0, 25, 0.0, 34, 0.0),
        ao_R=K(1, 0.0, 4, 7.0, 8, 6.0, 18, 10.0, 25, 0.0, 34, 0.0),
    )
    return c


CLIPS = dict(fwd=(forward, "DashFwd", "dash adelante"), back=(backward, "DashBack", "dash atrás"))


# ------------------------------------------------------------------ plan -> pose

def foot_target(sd, f):
    """Ankle target, pitch, toe bend, on the ground (bool) for this side at frame f."""
    s = sd[0]
    c = w.REF[sd]
    o = Vector((ch("fx_" + s, f), ch("fy_" + s, f), ch("fz_" + s, f)))
    th = ch("fp_" + s, f)
    piv = (c["heel"] if th < 0 else c["toes"]) + o
    a = piv + w.rx(th) @ (c["ankle"] + o - piv)
    fc = ch("fc_" + s, f)
    psi = -max(th, 0.0) * fc + ch("ft_" + s, f)
    return a, th, psi, fc > 0.999 and o.z < 1e-5


def hips_matrix(f, hz):
    hh = w.REF["hips_head"]
    R = (Matrix.Rotation(math.radians(ch("yaw", f)), 4, "Z") @ Matrix.Rotation(math.radians(ch("roll", f)), 4, "Y")
         @ Matrix.Rotation(math.radians(TILT_SH * ch("pitch", f)), 4, "X"))
    return (Matrix.Translation((ch("hx", f), ch("hy", f), hz)) @ Matrix.Translation(hh) @ R
            @ Matrix.Translation(-hh) @ w.REF["hips"])


def hip_need(sd, f, bend):
    """Hips height offset at which this planted leg reaches its target with the knee bent `bend` deg."""
    c = w.REF[sd]
    h = hips_matrix(f, 0.0) @ w.REF["hips"].inverted() @ c["hip"]
    t = foot_target(sd, f)[0]
    b = math.radians(bend)
    d2 = c["T"] ** 2 + c["S"] ** 2 + 2 * c["T"] * c["S"] * math.cos(b)
    return t.z + math.sqrt(max(0.0, d2 - (t.x - h.x) ** 2 - (t.y - h.y) ** 2)) - h.z


def hip_heights():
    """Planned hips height, eased down (cos^2 bumps over CORR_W frames) wherever a planted leg would have to be
    straighter than KNEE_FLOOR. Exactly the plan where the legs reach (the stand at both ends)."""
    n = N[0]
    plan = [ch("hz", f) for f in range(1, n + 1)]
    exc = [0.0] * n
    for f in range(1, n + 1):
        for sd in ("Left", "Right"):
            if foot_target(sd, f)[3]:
                floor = min(KNEE_FLOOR, w.REF[sd]["knee_rest"])
                exc[f - 1] = max(exc[f - 1], plan[f - 1] - hip_need(sd, f, floor))
    corr = [max(e * math.cos(0.5 * math.pi * min(1.0, abs(i - j) / CORR_W)) ** 2 for j, e in enumerate(exc))
            for i in range(n)]
    HZ[:] = [p - k for p, k in zip(plan, corr)]
    print("hips: eased down where a planted leg would lock (cm):",
          " ".join("%d:%.1f" % (i + 1, k * 100) for i, k in enumerate(corr) if k > 5e-4) or "none")
    return HZ


def pose_frame(rig, f, hz):
    P = rig.pose.bones
    about, rx = w.about, w.rx
    rz = lambda d: Matrix.Rotation(math.radians(d), 3, "Z")  # noqa: E731
    ry = lambda d: Matrix.Rotation(math.radians(d), 3, "Y")  # noqa: E731
    pg.reset_pose(rig)
    w.relax_hands(rig)
    pg.pose_arms_down(rig, 1.0)
    P["Hips"].matrix = hips_matrix(f, hz)
    bpy.context.view_layer.update()
    pitch, tilt = ch("pitch", f), TILT_SH * ch("pitch", f)
    pc, ph = ch("pitch", f, LAG["chest"]), ch("pitch", f, LAG["head"])
    yaw, yc = ch("yaw", f), ch("yaw", f, LAG["chest"])
    k = ch("headk", f)
    about(P["Spine"], P["Spine"].head.copy(), rx(0.5 * (pitch - tilt)) @ rz(-yaw))
    about(P["Chest"], P["Chest"].head.copy(), rx(0.5 * (pc - tilt)) @ rz(-CHEST_K * yc))
    about(P["Neck"], P["Neck"].head.copy(), rx(-0.5 * k * ph) @ rz(0.5 * CHEST_K * yc))
    about(P["Head"], P["Head"].head.copy(), rx(-0.5 * k * ph) @ rz(0.5 * CHEST_K * yc))
    for sd, sgn in (("Left", 1.0), ("Right", -1.0)):
        s = sd[0]
        sw, sw0 = ch("aw_" + s, f, LAG["arm"]), ch("aw_" + s, f)
        swh = ch("aw_" + s, f, LAG["hand"])
        el = ch("ae_" + s, f, LAG["elbow"])
        out = ch("ao_" + s, f, LAG["arm"]) + w.ARM_OUT[sd][f - 1] * env(f)
        act = min(1.0, (abs(sw0) + el) / 25.0)           # palms turn back only once the arm works (stand: none)
        sh, up, lo, hand = (P[sd + n] for n in ("Shoulder", "UpperArm", "LowerArm", "Hand"))
        about(sh, sh.head.copy(), rz(sgn * SHOULDER * sw0 / 60.0))
        about(up, up.head.copy(), ry(sgn * (ARC_IN * min(1.0, max(0.0, -sw) / 60.0) - out)) @ rx(sw))
        about(lo, lo.head.copy(), Matrix.Rotation(math.radians(sgn * PALM_BACK * act), 3, (hand.head - lo.head).normalized()))
        about(lo, lo.head.copy(), rx(-el))
        about(hand, hand.head.copy(), rx(HAND_DRAG * (swh - sw)))
    miss = 0.0
    for sd in ("Left", "Right"):
        t, th, psi, _ = foot_target(sd, f)
        # a planted leg points its knee where its foot points (with the pelvis yaw the foot twisted 5-6 deg
        # against the shin at the push); in the air the knee follows the pelvis
        fc = ch("fc_" + sd[0], f)
        miss = max(miss, w.solve_leg(rig, sd, t, th, psi, 0.5 * yaw * (1.0 - fc)))
        if ALIGN_FOOT[0]:
            # only a foot well up follows the shin: low, reaching for the floor, its world pitch keeps the toes out
            lift = w.smooth((t.z - w.REF[sd]["ankle"].z - AIR_LIFT[0]) / AIR_LIFT[1])
            align_foot(rig, sd, th, fc, air_weight(sd[0], f) * lift)
    MISS[f - 1] = miss
    return miss


ALIGN_FOOT = [True]
AIR_RAMP = 3.0      # frames over which a foot leaving the ground goes from its world pitch to following the shin
AIR_LIFT = (0.12, 0.10)     # m, ankle rise over its standing height where that starts, and over which it is full


def air_weight(s, f):
    """0 on the ground and near a contact, 1 once the foot is AIR_RAMP frames away from any contact."""
    d = AIR_RAMP
    for i in range(-int(4 * AIR_RAMP), int(4 * AIR_RAMP) + 1):
        t = f + 0.25 * i
        if 1 <= t <= N[0] and ch("fc_" + s, t) > 0.5:
            d = min(d, abs(0.25 * i))
    return w.smooth(d / AIR_RAMP)


def align_foot(rig, sd, th, fc, u):
    """w.solve_leg pitches the foot about world X from its standing pose: right on the ground, but in the air the
    shin turns with the leg (pelvis yaw, knee hinge) and the foot did not, so it looked twisted against the leg
    (author 2026-11-23: "el pie se tuerce"). Off the ground the foot follows the knee hinge: the standing foot is
    carried by the turn that takes the standing hinge to the current one, then pitched about that hinge. Blended
    by the contact weight, so a planted foot stays exactly as planned."""
    P = rig.pose.bones
    ft = P[sd + "Foot"]
    h0 = (w.REF[sd]["shin"] @ Vector((1, 0, 0))).normalized()
    h = (P[sd + "LowerLeg"].matrix.to_3x3() @ Vector((1, 0, 0))).normalized()
    # +th turns the toes down about world X; the same sense about the hinge h (h0 is world -X at rest)
    air = Matrix.Rotation(math.radians(-th), 3, h) @ h0.rotation_difference(h).to_matrix() @ w.REF[sd]["foot"]
    q = ft.matrix.to_quaternion().slerp(air.to_quaternion(), max(0.0, min(1.0, 1.0 - fc)))
    # well off the ground the foot rides on the shin and `th` is its pitch against it (a world pitch left the
    # trailing foot of the heel kick square under a flat shin, toes forward: author 2026-11-23 "mira los pies
    # de atrás")
    shin = P[sd + "LowerLeg"].matrix.to_3x3() @ w.REF[sd]["shin"].inverted()
    rel = Matrix.Rotation(math.radians(-th), 3, h) @ shin @ w.REF[sd]["foot"]
    q = q.slerp(rel.to_quaternion(), u)
    ft.matrix = Matrix.Translation(ft.head) @ q.to_matrix().to_4x4()
    bpy.context.view_layer.update()


def foot_twist(rig, sd):
    """Foot against shin (deg): angle between the foot's and the shin's hinge axes (bone X; equal at rest), i.e.
    whatever is not a plain ankle bend (inversion, eversion, toes turned in or out)."""
    P = rig.pose.bones
    a = P[sd + "Foot"].matrix.to_3x3() @ Vector((1, 0, 0))
    b = P[sd + "LowerLeg"].matrix.to_3x3() @ Vector((1, 0, 0))
    return math.degrees(a.angle(b))


def clear_hands(rig, body, skirt, bases, rounds=8):
    """One-shot w.clear_hands: open each arm per frame just enough that the fingers keep w.HAND_GAP outside the
    skinned skirt; the need is spread with cos^2 bumps (no wrap-around: the clip is not a loop). w.hand_pen
    measures toward the body axis at REF hips_head: moved here to the current hips (root motion)."""
    verts = w.hand_verts(body)
    n = N[0]
    home = w.REF["hips_head"].copy()
    allow = None
    for r in range(rounds + 1):
        pens = []
        for f in range(1, n + 1):
            w.set_bases(rig, bases[f - 1])
            w.REF["hips_head"] = rig.pose.bones["Hips"].head.copy()
            pens.append(w.hand_pen(body, w.skirt_tree(w.skinned_skirt_pts(skirt), skirt), verts))
        w.REF["hips_head"] = home
        live = [i for i in range(n) if env(i + 1) > 0.999]
        if allow is None:
            allow = {sd: max(0.0, pens[0][sd] - w.HAND_GAP) for sd in verts}
            print("hands vs skirt at the stand (frame 1, inherited from the idle, not cleared): %.1f / %.1f mm" % (
                allow["Left"] * 1000, allow["Right"] * 1000))
        # near the ends the clip may go as deep as the stand itself (female kit: 36 mm), or clearing fights the
        # stand and holds the arm out 28 deg as it settles
        pens = [{sd: max(0.0, p[sd] - allow[sd] * (1.0 - env(i + 1, 9.0))) for sd in p} for i, p in enumerate(pens)]
        print("   fingers in past the allowance (mm) per frame L|R:", " ".join("%d:%.0f|%.0f" % (
            i + 1, (p["Left"] - w.HAND_GAP) * 1000, (p["Right"] - w.HAND_GAP) * 1000) for i, p in enumerate(pens)
            if max(p.values()) > w.HAND_GAP))
        worst = {sd: max(pens[i][sd] - w.HAND_GAP for i in live) for sd in verts}
        print("hands vs skirt, round %d: deepest finger inside %.1f mm (L) %.1f mm (R); arm opening up to %.1f / %.1f "
              "deg" % (r, worst["Left"] * 1000, worst["Right"] * 1000, max(w.ARM_OUT["Left"]), max(w.ARM_OUT["Right"])))
        if r == rounds or all(max(pens[i][sd] for i in live) < 1e-4 for sd in verts):
            return bases
        for sd in verts:
            need = [math.degrees(math.atan(p[sd] / 0.62)) * 1.2 * (env(i + 1) > 0.999) for i, p in enumerate(pens)]
            add = [max(e * math.cos(0.5 * math.pi * min(1.0, abs(i - j) / 4.0)) ** 2 for j, e in enumerate(need))
                   for i in range(n)]
            w.ARM_OUT[sd] = [min(OPEN_MAX, a + b) for a, b in zip(w.ARM_OUT[sd], add)]
        bases = w.plan_bases(rig)
    return bases


# ------------------------------------------------------------------ bake

def key_action(rig, bases, name):
    rig.animation_data_clear()
    prev = {}
    for f in range(1, N[0] + 1):
        w.set_bases(rig, bases[f - 1])
        for n in w.KEYED:
            pb = rig.pose.bones[n]
            q = pb.rotation_quaternion.copy()
            if n in prev and q.dot(prev[n]) < 0:
                q.negate()
                pb.rotation_quaternion = q
            prev[n] = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
            if n == "Hips":
                pb.keyframe_insert("location", frame=f, group=n)
    act = rig.animation_data.action
    act.name, act.use_fake_user = name, True
    sc = bpy.context.scene
    sc.render.fps = w.FPS
    sc.frame_start, sc.frame_end = 1, N[0]
    return act


# ------------------------------------------------------------------ checks

def report(rig, boot, bases):
    """Per frame: hips travel and speed, lean (hip-to-head line), knees, boots against the floor, contact slide,
    ankle misses; and the first and last frames against the standing pose."""
    P = rig.pose.bones
    n = N[0]
    gi = {g.index: g.name for g in boot.vertex_groups}
    own = {sd: {v.index for v in boot.data.vertices if sum(
        g.weight for g in v.groups if gi[g.group].startswith(sd)) > 0.5} for sd in ("Left", "Right")}
    rows, prev = [], {}
    slide = {"Left": 0.0, "Right": 0.0}
    up = {"Left": 0.0, "Right": 0.0}
    floor = w.REF["Left"]["heel"].z
    for f in range(1, n + 1):
        w.set_bases(rig, bases[f - 1])
        ev = boot.evaluated_get(bpy.context.evaluated_depsgraph_get())
        pts = [boot.matrix_world @ v.co for v in ev.to_mesh().vertices]
        ev.to_mesh_clear()
        hip, neck = P["Hips"].head.copy(), P["Neck"].head.copy()

        def fwd_deg(v):                     # angle of v from vertical in profile, + = top ahead (-Y)
            return math.degrees(math.atan2(-v.y, v.z))
        # lean = hip-to-neck line (coordinator: the hip-to-head line under-read it, the head is held back)
        r = dict(f=f, y=hip.y, z=hip.z, lean=fwd_deg(neck - hip),
                 legL=fwd_deg(P["LeftUpperLeg"].head - P["LeftToes"].head))
        for sd in ("Left", "Right"):
            c = w.REF[sd]
            _, th, _, on = foot_target(sd, f)
            th_, sh = P[sd + "UpperLeg"], P[sd + "LowerLeg"]
            r["knee" + sd[0]] = math.degrees((th_.tail - th_.head).angle(sh.tail - sh.head))
            r["tw" + sd[0]] = foot_twist(rig, sd)
            r["low" + sd[0]] = min(pts[i].z for i in own[sd]) - floor
            r["on" + sd[0]] = on
            heelp, toep = P[sd + "Foot"].matrix @ c["heel_local"], P[sd + "Toes"].head.copy()
            o = Vector((ch("fx_" + sd[0], f), ch("fy_" + sd[0], f), ch("fz_" + sd[0], f)))
            piv = ("heel", heelp, o) if th < 0 else ("toes", toep, o)
            if on and sd in prev and prev[sd][0] == piv[0]:
                # against the plan: a planned skid (brake foot) moves the foot on purpose
                slide[sd] = max(slide[sd], ((piv[1] - prev[sd][1]) - (o - prev[sd][2])).length)
                up[sd] = max(up[sd], abs(piv[1].z - (c["heel"].z if piv[0] == "heel" else c["toes"].z)))
            prev[sd] = piv if on else None
            if prev[sd] is None:
                del prev[sd]
        rows.append(r)
    print(" f   hips y   z(cm)  v(m/s) lean(hip-neck) legL(toe-hip)  kneeL kneeR  bootL bootR(mm)  miss(mm)")
    for i, r in enumerate(rows):
        v = (rows[i - 1]["y"] - r["y"]) * w.FPS if i else 0.0
        print("%2d %7.3f %6.1f %6.2f %8.1f %10.1f   %8.0f %5.0f  %6.1f%s %6.1f%s  %5.1f" % (
            r["f"], r["y"] - rows[0]["y"], (r["z"] - rows[0]["z"]) * 100, v, r["lean"], r["legL"], r["kneeL"], r["kneeR"],
            r["lowL"] * 1000, "*" if r["onL"] else " ", r["lowR"] * 1000, "*" if r["onR"] else " ", MISS[i] * 1000))
    sp = [abs(rows[i - 1]["y"] - rows[i]["y"]) * w.FPS for i in range(1, n)]
    on_low = [r["low" + s] for r in rows for s in "LR" if r["on" + s]]
    air_low = [r["low" + s] for r in rows for s in "LR" if not r["on" + s]]
    print("travel %.3f m in %d frames (%.2f s); peak speed %.2f m/s; peak lean %.1f deg; hips lowest %.1f cm" % (
        rows[-1]["y"] - rows[0]["y"], n, (n - 1) / w.FPS, max(sp), max(r["lean"] for r in rows),
        min(r["z"] - rows[0]["z"] for r in rows) * 100))
    # the game may cut to the next state from here: both feet down for good and the hips under 0.5 m/s
    last_air = max(i for i, r in enumerate(rows) if not (r["onL"] and r["onR"]))
    cut = next(i for i in range(last_air + 1, n) if abs(rows[i]["y"] - rows[i - 1]["y"]) * w.FPS < 0.5) + 1
    print("cut: from frame %d (%.2f s) both feet are down and the hips slower than 0.5 m/s" % (cut, (cut - 1) / w.FPS))
    print("contact slide (pivot point frame to frame, minus the planned skid) L %.2f mm R %.2f mm, contact off its rest height L %.2f R %.2f mm" % (
        slide["Left"] * 1000, slide["Right"] * 1000, up["Left"] * 1000, up["Right"] * 1000))
    for s_ in "LR":
        air = [(r["tw" + s_], r["f"]) for r in rows if not r["on" + s_]]
        gnd = [(r["tw" + s_], r["f"]) for r in rows if r["on" + s_]]
        print("foot twist against the shin %s: in the air up to %.1f deg (frame %d), on the ground up to %.1f deg (frame %d)"
              % (s_, *(max(air) if air else (0, 0)), *max(gnd)))
    print("  twist per frame L|R:", " ".join("%d:%.0f|%.0f" % (r["f"], r["twL"], r["twR"]) for r in rows))
    print("boot lowest on the ground %.1f..%.1f mm; in the air >= %.1f mm; IK miss on the ground %.2f mm" % (
        min(on_low) * 1000, max(on_low) * 1000, min(air_low) * 1000 if air_low else 0,
        max([MISS[i] for i, r in enumerate(rows) if r["onL"] or r["onR"]] + [0]) * 1000))
    # first and last frame against the stand
    for lab, b in (("first", bases[0]), ("last", bases[-1])):
        w.set_bases(rig, b)
        worst, who = 0.0, ""
        for nme in w.KEYED:
            a = math.degrees(b[nme].to_quaternion().rotation_difference(w.REF["basis"][nme].to_quaternion()).angle)
            if a > worst:
                worst, who = a, nme
        hh = P["Hips"].head.copy()
        print("%s frame vs standing pose: largest bone turn %.3f deg (%s); hips at %s" % (
            lab, worst, who, tuple(round(x, 4) for x in hh - w.REF["hips_head"])))


def side_report(rig, body, skirt, legs, bases, objs):
    old = w.CYCLE
    w.CYCLE = N[0]
    w.leg_gap(rig, legs, bases)
    w.CYCLE = old
    mesh = sn.Mesh(objs, None)
    sn.limb_gap(rig, mesh, bases, "dash", step=1)
    sn.leg_pen(rig, mesh, bases, "dash", step=1)


# ------------------------------------------------------------------ cloth (one shot)

def sim_once(body, rig, skirt, bases, warm=24):
    """w.sim_skirt for a one-shot: warm frames standing, PRE standing, the clip, HOLD on its last pose; returns
    world points for PRE + clip + HOLD frames."""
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
        wt = max(0.0, 1.0 - d.color[0] / sk["pin_span"])
        if wt > 1e-3:
            pin.add([i], wt, "REPLACE")
    m = c.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = sk["tension"]
    s.bending_stiffness = sk["bending"]
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    seq = [bases[0]] * (warm + PRE) + list(bases) + [bases[-1]] * HOLD
    m.point_cache.frame_start, m.point_cache.frame_end = 1, len(seq)
    out = []
    scene.frame_set(1)
    for f, b in enumerate(seq, 1):
        w.set_bases(rig, b)
        scene.frame_set(f)
        if f > warm:
            ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
            out.append([c.matrix_world @ v.co for v in ev.to_mesh().vertices])
            ev.to_mesh_clear()
    bpy.data.objects.remove(c)
    for o in cols:
        bpy.data.objects.remove(o)
    skirt.hide_viewport = False
    return out


# ------------------------------------------------------------------ pictures

def floor_marks(rig, travel):
    """Dark ticks on the floor every 0.25 m along the travel, carried by the rig object (the views turn it)."""
    mat = bpy.data.materials.new("marca")
    mat.diffuse_color = (0.1, 0.1, 0.12, 1)
    bsdf = next(nd for nd in mat.node_tree.nodes if nd.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.05, 0.05, 0.06, 1)
    lo, hi = sorted((0.0, travel))
    k = 0
    y = lo - 0.5
    while y <= hi + 0.5:
        for x in (-0.32, 0.32):
            bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, 0.0005))
            o = bpy.context.object
            o.scale = (0.12 if abs(y - round(y)) < 1e-6 else 0.06, 0.008, 0.001)
            o.data.materials.append(mat)
            o.parent = rig
            o.name = "marca_%d" % k
            k += 1
        y += 0.25


def tile(rig, rz, text, path, travel, pivot=None, ortho=None, res=(720, 540)):
    """Orthographic tile framing the whole travel (or a pivot), the rig turned by rz (its object rotation)."""
    scene = bpy.context.scene
    rig.rotation_mode = "XYZ"
    rig.rotation_euler = (0, 0, math.radians(rz))
    bpy.context.view_layer.update()
    Rz = Matrix.Rotation(math.radians(rz), 3, "Z")
    if pivot is None:
        pivot = Vector((0.0, travel / 2, 0.84))     # feet clear of the label (0.92 at 720 x 480 cut them)
        ortho = max(2.7, abs((Rz @ Vector((0, travel, 0))).x) + 1.5)
    pv = Rz @ Vector(pivot)
    cam = scene.camera
    cam.data.ortho_scale = ortho
    cam.location = pv + Vector((0, -20, 0))
    cam.rotation_euler = (math.radians(90), 0, 0)
    scene.render.resolution_x, scene.render.resolution_y = res
    h = ortho * res[1] / res[0]
    lbl = pg.label_obj(text)
    lbl.data.size = h * 0.05
    lbl.location = pv + Vector((0, -5, -h / 2 + h * 0.02))
    lbl.rotation_euler = (math.radians(90), 0, 0)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(lbl)
    rig.rotation_euler = (0, 0, 0)


PANELS = dict(        # (label, rig turn, simulated skirt)
    m=[[("3/4", -60, False), ("perfil", -90, False)], [("frente", 0, False), ("3/4 de atrás", -150, False)]],
    f=[[("3/4, tela sobre huesos", -60, False), ("3/4, tela simulada", -60, True)],
       [("perfil, tela sobre huesos", -90, False), ("perfil, tela simulada", -90, True)]],
)
CMP_PANEL = dict(m=(0, 0), f=(0, 1))


def video(sx, rig, skirt, bases, sims, travel, tag):
    tiles, cmp = os.path.join(w.OUT, "_video_" + tag), os.path.join(w.OUT, "_tres_cuartos_" + tag)
    for d in (tiles, cmp):
        shutil.rmtree(d, ignore_errors=True)
        os.makedirs(d)
    st = rr.sim_obj(skirt, rig) if sims else None
    seq = [bases[0]] * PRE + list(bases) + [bases[-1]] * HOLD
    for i, b in enumerate(seq):
        bpy.context.scene.frame_set(min(max(i - PRE + 1, 1), N[0]))     # the keyed action drives the rig
        if st:
            st.data.vertices.foreach_set("co", [x for p in sims[i] for x in p])
            st.data.update()
        fr = min(max(i - PRE + 1, 1), N[0])
        rows = []
        for r_, row in enumerate(PANELS[sx]):
            line = []
            for j, (lab, rz, use_sim) in enumerate(row):
                if st:
                    skirt.hide_render, st.hide_render = use_sim, not use_sim
                path = os.path.join(tiles, "t_%d%d.png" % (r_, j))
                tile(rig, rz, "%s, %s, %d" % (w.LABEL, lab, fr), path, travel)
                if (r_, j) == CMP_PANEL[sx]:
                    shutil.copy(path, os.path.join(cmp, "f%04d.png" % (i + 1)))
                line.append(path)
            rows.append(line)
        pg.stitch(rows, os.path.join(tiles, "f%04d.png" % (i + 1)))
    if st:
        skirt.hide_render = False
        bpy.data.objects.remove(st)
    print("frames in", os.path.abspath(tiles))


def closeups(rig, bases, travel, tag):
    """Sheets: whole body in profile and 3/4 following the hips (every frame), feet at take-off and landing."""
    d = os.path.join(w.OUT, "_cerca_" + tag)
    shutil.rmtree(d, ignore_errors=True)
    os.makedirs(d)
    n = N[0]
    for name, rz, piv, ortho, frames in (
            ("perfil", -90, "Hips", 2.2, range(1, n + 1)),
            ("tres_cuartos", -40, "Hips", 2.2, range(1, n + 1)),
            ("pies_salida", -90, (0.0, 0.0, 0.2), 1.1, range(1, n // 2 + 2)),
            ("pies_llegada", -90, (0.0, travel, 0.2), 1.1, range(n // 3, n + 1)),
            ("pies_frente", -15, (0.0, travel, 0.25), 1.1, range(n // 3, n + 1))):
        paths = []
        for f in frames:
            bpy.context.scene.frame_set(f)
            p = os.path.join(d, "%s_%02d.png" % (name, f))
            pv = rig.pose.bones[piv].head.copy() + Vector((0, 0, 0.0)) if isinstance(piv, str) else Vector(piv)
            tile(rig, rz, "%d" % f, p, travel, pivot=pv, ortho=ortho, res=(360, 360))
            paths.append(p)
        pg.stitch([paths[i:i + 7] for i in range(0, len(paths), 7)], os.path.join(d, name + ".png"))
    print("close-ups in", os.path.abspath(d))


def side_by_side(tag):
    src = {sx: os.path.join(ANIM, "dash_" + sx, "_tres_cuartos_" + tag) for sx in ("m", "f")}
    have = {sx: sorted(x for x in os.listdir(dd) if x.startswith("f")) for sx, dd in src.items()}
    n = max(len(v) for v in have.values())
    out = os.path.join(ANIM, "dash_m_vs_f_" + tag)
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    for k in range(n):
        pg.stitch([[os.path.join(src[sx], have[sx][min(k, len(have[sx]) - 1)]) for sx in ("m", "f")]],
                  os.path.join(out, "f%04d.png" % (k + 1)))
    print("side by side frames in", os.path.abspath(out))


def export(rig):
    """w.export_clip, then the reimported clip's travel: Hips at the first and last frame (Unity faces +Z)."""
    w.export_clip(rig)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    sc = bpy.context.scene
    act = bpy.data.actions[0]
    arm.animation_data.action = act
    pos = []
    for f in (int(act.frame_range[0]), int(act.frame_range[1])):
        sc.frame_set(f)
        pos.append(arm.matrix_world @ arm.pose.bones["Hips"].head)
    print("reimported: frames %s, Hips moves %s (Blender axes of the import; length %.3f m)" % (
        tuple(act.frame_range), tuple(round(x, 3) for x in pos[1] - pos[0]), (pos[1] - pos[0]).length))


# ------------------------------------------------------------------ main

def main(args):
    tag = next(a for a in args if a in CLIPS)
    if "mvsf" in args:
        side_by_side(tag)
        return
    sx = next(a for a in args if a in rr.SEX)
    ALIGN_FOOT[0] = "noalign" not in args
    rr.setup(sx)
    build, name, label = CLIPS[tag]
    CLIP.clear()
    CLIP.update(build(sx))
    N[0] = CLIP.pop("N")
    global TILT_SH
    TILT_SH = CLIP.pop("TILT")
    w.CYCLE = N[0]
    w.ARM_OUT = {"Left": [0.0] * N[0], "Right": [0.0] * N[0]}
    MISS[:] = [0.0] * N[0]
    w.hip_heights, w.pose_frame = hip_heights, pose_frame
    w.ACTION = "AN_humano_%s_%s" % (sx, name)
    w.LABEL = "%s %s" % (label, "hombre" if sx == "m" else "mujer")
    w.OUT = os.path.join(ANIM, "dash_" + sx)
    os.makedirs(w.OUT, exist_ok=True)
    path = os.path.join(ap.OUT, w.KIT + ".blend")
    print("kit:", path, "saved", __import__("time").ctime(os.path.getmtime(path)))
    bpy.ops.wm.open_mainfile(filepath=path)
    ob = bpy.data.objects
    for o in list(ob):
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    skirt = ob[w.SKIRT]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith(w.BOOT))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if w.HEELS:
        fl.TACON_JSON = os.path.join(w.OUT, "tacon_medido.json")
        fl.heel_lift(body, rig)
    rr.capture(rig, boot)
    w.LEG_CHECK_Z = w.REF["Left"]["hip"].z * 0.5 + 0.2
    legs = [body, boot] + [o for o in ob if o.type == "MESH" and o.name.startswith(w.KNEES)]
    bases = clear_hands(rig, body, skirt, w.plan_bases(rig))
    report(rig, boot, bases)
    meshes = [body] + [o for o in ob if o.type == "MESH" and o not in (body, skirt)]
    side_report(rig, body, skirt, legs, bases, meshes)
    travel = ch("hy", N[0])
    sims = None
    if sx == "f" and "nosim" not in args:
        sims = sim_once(body, rig, skirt, bases)
        verts, home, deep = w.hand_verts(body), w.REF["hips_head"].copy(), []
        for f in range(1, N[0] + 1):
            w.set_bases(rig, bases[f - 1])
            w.REF["hips_head"] = rig.pose.bones["Hips"].head.copy()
            p = w.hand_pen(body, w.skirt_tree(sims[PRE + f - 1], skirt), verts)
            deep.append(max(p.values()) - w.HAND_GAP)
        w.REF["hips_head"] = home
        print("hands vs simulated skirt: deepest finger inside %.1f mm (frame %d); stand %.1f mm" % (
            max(deep) * 1000, deep.index(max(deep)) + 1, deep[0] * 1000))
    act = key_action(rig, bases, w.ACTION)
    print("action %s frames %s fps %d" % (act.name, tuple(act.frame_range), w.FPS))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(w.OUT, "dash_%s_%s.blend" % (sx, tag)), copy=True)
    if "cerca" in args or "video" in args:
        floor_marks(rig, travel)
    if "cerca" in args:
        closeups(rig, bases, travel, tag)
    if "video" in args and (sims or sx == "m"):
        video(sx, rig, skirt, bases, sims, travel, tag)
    if "export" in args:
        export(rig)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
