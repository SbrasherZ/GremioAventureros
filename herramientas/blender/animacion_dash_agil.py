"""Acrobatic dashes for archers and thieves: examples on the bare VRoid body (no armour, no cloth), Workbench video.

  blender -b --factory-startup --python animacion_dash_agil.py -- m|f rodada|rodada_atras|zancada|salto_giro [video] [export]
  ... -- m|f paso_lateral|rodada_lateral|salto_lateral [izq|der] [video] [export]
  blender -b --factory-startup --python animacion_dash_agil.py -- mvsf <clip>      (male over female, after both)

Built on animacion_dash (channels with monotone keys, root motion, the walk's leg IK, the foot in the shin frame).
New here, because the pelvis turns any amount (a roll is 360 deg of pitch, a spin 360 of yaw):
- trunk, arms and knees are posed in the pelvis frame (`B()`), not the world one (a world X swing is a sideways
  swing once the body has turned 90 deg);
- `tw`: chest twist against the pelvis (the warrior dash derived it from the pelvis yaw, which breaks in a spin);
- `curl`: spine, chest and neck flexion (tuck);
- `fl_L` / `fl_R`: 1 = the foot rides on the pelvis at the clip's `TUCK` point (legs tucked in a roll or a spin);
- `floor`: 1 = the body touches the floor here (roll): the hips height is set so the lowest body point is at 0.
Clips (author 2026-11-23: archers and thieves dash "más rápido y acrobático"; examples before the real kit):
  rodada        thief forward: dive and shoulder roll
  rodada_atras  thief backward: sit back, roll over the shoulders
  zancada       archer forward: low split leap
  salto_giro    archer backward: leap back with a full turn in the air, bow arm out at the end
All four end in the same ready stance, not standing: one foot ahead that slides in a little, the other behind on
its ball, knees bent, hips low (LEAD, REAR, SLIDE, LOW, LEAN, TURN). The first frame is the standing pose.
Writes salida/Animaciones/agil_<m|f>/ (ignored by git); encode with animacion_encode.py.
"""
import math
import os
import shutil
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import animacion_dash as d  # noqa: E402
import animacion_caminata_ik as w  # noqa: E402
import animacion_correr as rr  # noqa: E402

pg = w.pg
K, ch = d.K, d.ch
OUT = os.path.join(d.ANIM, "agil_%s")
FLOOR_ITER = 5          # passes of the roll's floor contact (pose, lowest body point, move the hips)
TILE = (480, 360)       # px per view in the example video
BODY_SKIN = [0.92, 0.80, 0.72, 1.0]
NECK_CURL = 0.3        # share of `curl` each of neck and head take (chin to the chest); spine and chest 0.35
SOLE = 0.012            # m: bare-foot vertices this close to the lowest one count as sole


# ------------------------------------------------------------------ clips

# Ready stance every acrobatic dash ends in (author 2026-11-23: "que no aterricen parados... con una pierna adelante
# como deslizándose muy apenas, preparado para correr o disparar"): no return to the standing pose.
LEAD = 0.25             # m, lead foot ahead of the hips at the end
REAR = 0.22             # m, rear foot behind the hips (on its ball, heel up REAR_HEEL)
SLIDE = 0.03            # m, the lead foot slides this much after it lands
LOW = -0.15             # m, hips below the standing height
LEAN = 14.0             # deg, trunk forward
TURN = 12.0             # deg, pelvis turned to bring the lead side forward
REAR_HEEL = 15.0        # deg


def rodada(sx):
    """Thief forward: crouch, dive with the arms reaching, shoulder roll (pitch +360, a little roll across the back),
    feet tucked; the right foot comes down under the hips, the left reaches ahead and slides in: ready stance."""
    D = 2.7 if sx == "m" else 2.4
    s = D / 2.7
    return dict(
        N=26, TILT=1.0, TUCK=Vector((0.0, -0.10, -0.18)),
        hx=K(1, 0.0, 26, 0.0),
        hy=K(1, 0.0, 3, -0.04, 5, -0.14, 8, -0.62 * s, 10, -1.00 * s, 12, -1.38 * s, 15, -1.88 * s, 18, -2.38 * s,
             19.5, -2.56 * s, 21, -(D - 0.08), 23, -(D - 0.01), 24, -D, 26, -D),
        hz=K(1, 0.0, 4, -0.20, 7, -0.12, 9, -0.25, 11, -0.55, 14, -0.62, 17, -0.58, 19, -0.45, 21, -0.30, 23, -0.19,
             24, LOW, 26, LOW),
        pitch=K(1, 0.0, 4, 30.0, 7, 55.0, 9, 85.0, 11, 125.0, 13, 190.0, 15, 250.0, 17, 315.0, 19, 350.0, 21, 380.0,
                23, 360 + LEAN + 2, 24, 360 + LEAN, 26, 360 + LEAN),
        roll=K(1, 0.0, 10, 0.0, 13, 18.0, 16, 18.0, 19, 0.0, 26, 0.0),
        yaw=K(1, 0.0, 20, 0.0, 24, -TURN, 26, -TURN),
        curl=K(1, 0.0, 8, 10.0, 10, 60.0, 11.5, 95.0, 16, 90.0, 18, 60.0, 20, 20.0, 23, 0.0, 26, 0.0),
        headk=K(1, 0.9, 8, 0.9, 9.5, 0.0, 20, 0.0, 22, 0.9, 26, 0.9),
        floor=K(1, 0.0, 9.5, 0.0, 10.5, 1.0, 18, 1.0, 19, 0.0, 26, 0.0),
        # right: down under the hips (19.5), becomes the rear foot
        fy_R=K(1, 0.0, 8, 0.0, 9.5, -0.45, 18, -(D - 0.35), 19.5, -(D - REAR), 26, -(D - REAR)),
        fz_R=K(1, 0.0, 8, 0.0, 9.5, 0.25, 18, 0.25, 19.3, 0.02, 19.5, 0.0, 26, 0.0),
        fp_R=K(1, 0.0, 3, 10.0, 6, 25.0, 8, 45.0, 10, 5.0, 17, 0.0, 19.5, 0.0, 22, 8.0, 24, REAR_HEEL, 26, REAR_HEEL),
        fc_R=K(1, 1.0, 7.6, 1.0, 8.2, 0.0, 19.2, 0.0, 19.5, 1.0, 26, 1.0),
        fl_R=K(1, 0.0, 8, 0.0, 9.5, 1.0, 18, 1.0, 19.5, 0.0, 26, 0.0),
        # left: reaches ahead out of the tuck, lands heel-light (20.5) and slides SLIDE in
        fy_L=K(1, 0.0, 8, 0.0, 9.5, -0.45, 18, -(D - 0.15), 20.2, -(D + LEAD - SLIDE - 0.01), 20.5, -(D + LEAD - SLIDE),
               22.5, -(D + LEAD), 26, -(D + LEAD)),
        fz_L=K(1, 0.0, 8, 0.0, 9.5, 0.25, 18, 0.25, 19.6, 0.06, 20.3, 0.008, 20.5, 0.0, 26, 0.0),
        fp_L=K(1, 0.0, 3, 10.0, 6, 25.0, 8, 45.0, 10, 5.0, 17, 0.0, 19.5, -6.0, 20.5, -5.0, 22.5, 0.0, 26, 0.0),
        fc_L=K(1, 1.0, 7.6, 1.0, 8.2, 0.0, 20.2, 0.0, 20.5, 1.0, 26, 1.0),
        fl_L=K(1, 0.0, 8, 0.0, 9.5, 1.0, 18, 1.0, 19.8, 0.0, 26, 0.0),
        **arms_both(   # ends in a low guard
            aw=K(1, 0.0, 4, 35.0, 8, -95.0, 10, -110.0, 12, -60.0, 17, -50.0, 20, -30.0, 23, -35.0, 26, -35.0),
            ae=K(1, 0.0, 4, 20.0, 8, 15.0, 10, 30.0, 12, 95.0, 17, 95.0, 20, 70.0, 23, 80.0, 26, 80.0),
            ao=K(1, 0.0, 4, 5.0, 10, 5.0, 12, 0.0, 26, 0.0)),
    )


def rodada_atras(sx):
    """Thief backward: sit back into a deep squat, roll over the shoulders (pitch -360) with the hands by the ears;
    the right foot comes down first behind (on its ball), the left in front and slides in: ready stance."""
    D = 1.9 if sx == "m" else 1.7
    s = D / 1.9
    return dict(
        N=26, TILT=1.0, TUCK=Vector((0.0, -0.20, -0.15)),
        hx=K(1, 0.0, 26, 0.0),
        hy=K(1, 0.0, 4, 0.08 * s, 7, 0.32 * s, 9, 0.50 * s, 12, 0.80 * s, 15, 1.20 * s, 17, 1.50 * s, 19, 1.74 * s,
             21, D - 0.03, 23, D, 26, D),
        hz=K(1, 0.0, 4, -0.18, 7, -0.50, 9, -0.68, 12, -0.65, 15, -0.62, 17, -0.52, 19, -0.42, 21, -0.28, 23, -0.17,
             24, LOW, 26, LOW),
        pitch=K(1, 0.0, 3, 12.0, 6, 10.0, 8, -20.0, 10, -80.0, 12, -150.0, 14, -230.0, 16, -300.0, 17.5, -335.0,
                19, -340.0, 21, -343.0, 23, -360 + LEAN, 26, -360 + LEAN),
        yaw=K(1, 0.0, 18, 0.0, 22, -TURN, 26, -TURN),
        curl=K(1, 0.0, 5, 20.0, 8, 60.0, 15, 70.0, 18, 35.0, 21, 10.0, 23, 0.0, 26, 0.0),
        headk=K(1, 0.9, 6, 0.9, 8, 0.0, 18, 0.0, 21, 0.9, 26, 0.9),
        floor=K(1, 0.0, 7.5, 0.0, 8.5, 1.0, 16.5, 1.0, 17.3, 0.0, 26, 0.0),
        fy_R=K(1, 0.0, 9, 0.0, 10.5, 0.30, 16, 1.3 * s, 17.5, D + REAR, 26, D + REAR),
        fz_R=K(1, 0.0, 9, 0.0, 10.5, 0.20, 16, 0.20, 17.3, 0.02, 17.5, 0.0, 26, 0.0),
        fp_R=K(1, 0.0, 6, 0.0, 8, 15.0, 10, 5.0, 16, 5.0, 17.5, 25.0, 20, REAR_HEEL, 26, REAR_HEEL),
        fc_R=K(1, 1.0, 8.8, 1.0, 9.4, 0.0, 17.2, 0.0, 17.5, 1.0, 26, 1.0),
        fl_R=K(1, 0.0, 9, 0.0, 10.5, 1.0, 16, 1.0, 17.5, 0.0, 26, 0.0),
        fy_L=K(1, 0.0, 9, 0.0, 10.5, 0.30, 16, 1.3 * s - 0.2, 18.2, D - LEAD - SLIDE - 0.01, 18.5, D - LEAD - SLIDE,
               20.5, D - LEAD, 26, D - LEAD),
        fz_L=K(1, 0.0, 9, 0.0, 10.5, 0.20, 16, 0.20, 17.6, 0.06, 18.3, 0.008, 18.5, 0.0, 26, 0.0),
        fp_L=K(1, 0.0, 6, 0.0, 8, 15.0, 10, 5.0, 16, 5.0, 18.5, -5.0, 20.5, 0.0, 26, 0.0),
        fc_L=K(1, 1.0, 8.8, 1.0, 9.4, 0.0, 18.2, 0.0, 18.5, 1.0, 26, 1.0),
        fl_L=K(1, 0.0, 9, 0.0, 10.5, 1.0, 16, 1.0, 18, 0.0, 26, 0.0),
        **arms_both(
            aw=K(1, 0.0, 4, -30.0, 7, -60.0, 9, -150.0, 12, -165.0, 15, -160.0, 17, -120.0, 20, -50.0, 23, -35.0,
                 26, -35.0),
            ae=K(1, 0.0, 4, 30.0, 7, 60.0, 9, 120.0, 15, 120.0, 18, 80.0, 23, 80.0, 26, 80.0),
            ao=K(1, 0.0, 26, 0.0)),
    )


def zancada(sx):
    """Archer forward: short load, the right knee drives, the left pushes; a 9-frame split leap low over the floor,
    lands on the right and slides SLIDE, the left comes down behind on its ball: ready stance, right side forward."""
    D = 3.2 if sx == "m" else 2.8
    s = D / 3.2
    E = D - LEAD                                # hips at the end (D is the lead foot)
    a, b = -0.50 * s, -(E - 0.20)               # hips at take-off (8) and landing (17): constant flight speed
    return dict(
        N=24, TILT=0.75, TUCK=Vector((0.0, 0.0, 0.0)),
        hx=K(1, 0.0, 24, 0.0),
        hy=K(1, 0.0, 4, 0.03, 6, -0.12 * s, 8, a, 11, a + (b - a) / 3, 14, a + 2 * (b - a) / 3, 17, b,
             19, -(E - 0.07), 21, -(E - 0.01), 22, -E, 24, -E),
        hz=K(1, 0.0, 4, -0.12, 8, -0.05, 12.5, 0.02, 17, -0.12, 19, -0.22, 21, -0.17, 22, LOW, 24, LOW),
        pitch=K(1, 0.0, 4, 25.0, 8, 35.0, 12.5, 30.0, 17, 22.0, 19, 22.0, 21, LEAN + 2, 22, LEAN, 24, LEAN),
        yaw=K(1, 0.0, 4, -6.0, 8, 8.0, 13, 10.0, 17, 4.0, 21, TURN, 24, TURN),
        tw=K(1, 0.0, 4, 6.0, 8, -8.0, 13, -10.0, 17, 0.0, 24, 0.0),
        fy_R=K(1, 0.0, 5, 0.0, 8, -0.75 * s, 13, -2.0 * s, 16, -(D - SLIDE - 0.05), 17, -(D - SLIDE), 19, -D, 24, -D),
        fz_R=K(1, 0.0, 5, 0.0, 6.5, 0.12, 9, 0.30, 13, 0.30, 15.5, 0.12, 16.7, 0.015, 17, 0.0, 24, 0.0),
        fp_R=K(1, 0.0, 3, 10.0, 5, 30.0, 8, 10.0, 13, -5.0, 16, 5.0, 17, 4.0, 19, 0.0, 24, 0.0),
        fc_R=K(1, 1.0, 4.6, 1.0, 5.2, 0.0, 16.7, 0.0, 17, 1.0, 24, 1.0),
        fy_L=K(1, 0.0, 8, 0.0, 10, -0.35 * s, 13, -1.25 * s, 17, -2.15 * s, 18.5, -(E - REAR - 0.12),
               19.5, -(E - REAR), 24, -(E - REAR)),
        fz_L=K(1, 0.0, 8, 0.0, 9.5, 0.15, 12, 0.45, 15, 0.55, 17, 0.35, 18.5, 0.10, 19.3, 0.015, 19.5, 0.0, 24, 0.0),
        fp_L=K(1, 0.0, 3, 15.0, 6, 30.0, 8, 45.0, 10, 40.0, 16, 40.0, 18, 25.0, 19.5, 20.0, 24, REAR_HEEL),
        fc_L=K(1, 1.0, 8, 1.0, 8.6, 0.0, 19.3, 0.0, 19.5, 1.0, 24, 1.0),
        aw_L=K(1, 0.0, 4, 30.0, 8, -70.0, 13, -80.0, 17, -40.0, 21, -40.0, 24, -40.0),
        aw_R=K(1, 0.0, 4, -20.0, 8, 45.0, 13, 55.0, 17, 30.0, 21, 10.0, 24, 10.0),
        ae_L=K(1, 0.0, 4, 40.0, 8, 70.0, 17, 60.0, 21, 70.0, 24, 70.0),
        ae_R=K(1, 0.0, 4, 60.0, 8, 40.0, 13, 35.0, 17, 40.0, 21, 60.0, 24, 60.0),
    )


def salto_giro(sx):
    """Archer backward: small crouch, both feet push back, a full turn in the air (yaw -360, chest leading) with the
    legs tucked a little and the arms in; the right foot lands first behind, the left in front and slides in:
    ready stance with the left (bow) arm out and the right hand drawing by the face."""
    D = 2.2 if sx == "m" else 2.0
    s = D / 2.2
    return dict(
        N=26, TILT=0.75, TUCK=Vector((0.0, -0.08, -0.62)),
        hx=K(1, 0.0, 26, 0.0),
        hy=K(1, 0.0, 3, -0.03, 5, 0.05, 8, 0.40 * s, 13, 1.25 * s, 18, D - 0.10, 21, D - 0.02, 23, D, 26, D),
        hz=K(1, 0.0, 4, -0.15, 7, -0.10, 10, 0.08, 13, 0.12, 16, 0.05, 18, -0.10, 20, -0.24, 22, -0.18, 23, LOW,
             26, LOW),
        pitch=K(1, 0.0, 4, 15.0, 7, 5.0, 10, -5.0, 14, -5.0, 17, 5.0, 19, 20.0, 22, LEAN, 26, LEAN),
        yaw=K(1, 0.0, 8, 0.0, 9, -20.0, 16, -340.0, 17, -360.0, 21, -360 - TURN, 26, -360 - TURN),
        tw=K(1, 0.0, 7, -15.0, 9, -30.0, 15, -10.0, 17, 15.0, 19, 0.0, 26, 0.0),
        fy_R=K(1, 0.0, 8, 0.0, 9.5, 0.25 * s, 16, D - 0.10, 17.7, D + REAR - 0.01, 18, D + REAR, 26, D + REAR),
        fz_R=K(1, 0.0, 8, 0.0, 9.5, 0.15, 16, 0.18, 17.7, 0.01, 18, 0.0, 26, 0.0),
        fp_R=K(1, 0.0, 4, 15.0, 7, 35.0, 8, 45.0, 10, 30.0, 16, 25.0, 18, 20.0, 20, REAR_HEEL, 26, REAR_HEEL),
        fc_R=K(1, 1.0, 7.6, 1.0, 8.2, 0.0, 17.7, 0.0, 18, 1.0, 26, 1.0),
        fl_R=K(1, 0.0, 8.5, 0.0, 10, 1.0, 15.5, 1.0, 17, 0.0, 26, 0.0),
        fy_L=K(1, 0.0, 8, 0.0, 9.5, 0.25 * s, 16, D - 0.35, 18.7, D - LEAD - SLIDE - 0.01, 19, D - LEAD - SLIDE,
               21, D - LEAD, 26, D - LEAD),
        fz_L=K(1, 0.0, 8, 0.0, 9.5, 0.15, 16, 0.18, 18, 0.05, 18.8, 0.008, 19, 0.0, 26, 0.0),
        fp_L=K(1, 0.0, 4, 15.0, 7, 35.0, 8, 45.0, 10, 30.0, 16, 25.0, 19, -4.0, 21, 0.0, 26, 0.0),
        fc_L=K(1, 1.0, 7.6, 1.0, 8.2, 0.0, 18.7, 0.0, 19, 1.0, 26, 1.0),
        fl_L=K(1, 0.0, 8.5, 0.0, 10, 1.0, 16, 1.0, 18, 0.0, 26, 0.0),
        # arms pulled in to the chest for the turn (at -45 the fists went over the head: "hands up"), then the bow
        # arm out and the draw hand by the face, held
        aw_L=K(1, 0.0, 4, 25.0, 8, -15.0, 10, -20.0, 15, -20.0, 18, -75.0, 21, -85.0, 26, -85.0),
        ae_L=K(1, 0.0, 4, 20.0, 8, 90.0, 10, 125.0, 15, 125.0, 18, 30.0, 21, 10.0, 26, 10.0),
        aw_R=K(1, 0.0, 4, 25.0, 8, -15.0, 10, -20.0, 15, -20.0, 18, -70.0, 21, -80.0, 26, -80.0),
        ae_R=K(1, 0.0, 4, 20.0, 8, 90.0, 10, 125.0, 15, 125.0, 18, 135.0, 21, 140.0, 26, 140.0),
    )


# ------------------------------------------------------------------ side dashes
# Planned for the left (+X, the character faces -Y) and built for the right from the same plan with the travel
# side flipped (`side`): X travel, X foot offsets, sideways lean and turn change sign, and the lead foot is the
# one on the travel side. Not a mirror of the finished clip: a mirror would also swap the hands (the archer's bow
# would change hand), here every arm keeps its role (author 2026-11-23: "que luego sea espejo pero soluciona que
# el espejo esté bien").
WIDE = 0.08             # m, the lead foot ends this much further out than its standing line
FRONT = 0.10            # m, ... and this much ahead; the trail foot ends REAR_SIDE behind, on its ball
REAR_SIDE = 0.15
KNEEL_LOW = -0.52       # m, hips in the archer's kneeling shot (at -0.45 the trail knee stayed 22 cm up)
KNEEL_BACK = 0.48       # m, trail foot behind the hips line in the kneel
KNEEL_SLIDE = 0.10      # m, the archer's lead foot slides this much into the kneel


def Ks(sg, *a):
    """K with every value times sg (a sideways channel planned for the left)."""
    return K(*[v * sg if i % 2 else v for i, v in enumerate(a)])


def lead_trail(side):
    return ("L", "R") if side > 0 else ("R", "L")


def paso_lateral(sx, side):
    """Warrior / knight side step: crouch and lean into the side, the lead foot steps out while the trail one
    pushes, a low 4-frame flight, the lead lands and slides SLIDE, the trail comes in behind on its ball."""
    D = 1.5 if sx == "m" else 1.35
    k = D / 1.5
    ld, tr = lead_trail(side)
    c = dict(
        N=22, TILT=0.5, TUCK=Vector((0.0, 0.0, 0.0)),
        hx=Ks(side, 1, 0.0, 4, -0.04, 7, 0.12 * k, 9, 0.35 * k, 11, 0.70 * k, 13, 1.05 * k, 15, D - 0.10,
              17, D - 0.02, 19, D, 22, D),
        hy=K(1, 0.0, 19, 0.02, 22, 0.02),
        hz=K(1, 0.0, 4, -0.12, 8, -0.08, 10, -0.04, 12, -0.06, 14, -0.20, 16, -0.20, 19, LOW, 22, LOW),
        roll=Ks(side, 1, 0.0, 4, -4.0, 8, 10.0, 12, 8.0, 14, -4.0, 17, -2.0, 19, 0.0, 22, 0.0),
        pitch=K(1, 0.0, 4, 10.0, 9, 6.0, 13, 8.0, 16, 14.0, 19, LEAN, 22, LEAN),
        **arms_both(aw=K(1, 0.0, 4, -20.0, 8, -35.0, 22, -35.0), ae=K(1, 0.0, 4, 40.0, 8, 80.0, 22, 80.0)),
    )
    c.update({
        "ao_" + ld: K(1, 0.0, 8, 12.0, 12, 8.0, 16, 0.0, 22, 0.0),
        "fx_" + ld: Ks(side, 1, 0.0, 5.5, 0.0, 8, 0.30 * k, 10, 0.70 * k, 11.7, D + WIDE - SLIDE - 0.005,
                       12, D + WIDE - SLIDE, 14, D + WIDE, 22, D + WIDE),
        "fy_" + ld: K(1, 0.0, 5.5, 0.0, 12, -FRONT, 22, -FRONT),
        "fz_" + ld: K(1, 0.0, 5.5, 0.0, 7, 0.08, 10, 0.10, 11.5, 0.03, 11.9, 0.006, 12, 0.0, 22, 0.0),
        "fp_" + ld: K(1, 0.0, 3, 8.0, 5.5, 20.0, 8, 5.0, 12, -3.0, 14, 0.0, 22, 0.0),
        "fc_" + ld: K(1, 1.0, 5.2, 1.0, 5.8, 0.0, 11.9, 0.0, 12, 1.0, 22, 1.0),
        "fx_" + tr: Ks(side, 1, 0.0, 9, 0.0, 11, 0.40 * k, 13, 0.85 * k, 15, D - 0.10, 15.8, D - 0.005, 16, D, 22, D),
        "fy_" + tr: K(1, 0.0, 9, 0.0, 13, 0.08, 16, REAR_SIDE, 22, REAR_SIDE),
        "fz_" + tr: K(1, 0.0, 9, 0.0, 10.5, 0.10, 13, 0.12, 15, 0.04, 15.8, 0.006, 16, 0.0, 22, 0.0),
        "fp_" + tr: K(1, 0.0, 4, 15.0, 9, 40.0, 12, 20.0, 16, REAR_HEEL, 22, REAR_HEEL),
        "fc_" + tr: K(1, 1.0, 9, 1.0, 9.6, 0.0, 15.8, 0.0, 16, 1.0, 22, 1.0),
    })
    return c


def rodada_lateral(sx, side):
    """Thief side roll: crouch leaning into the side, push off sideways, turn toward the side in the air and dive
    into the forward roll of `rodada`, unwinding the turn in the tuck; out of it facing front, trail foot down
    under the hips, lead foot out and sliding in: ready stance. (Turning with the feet down twisted the knees:
    the turn happens in the air.)"""
    D = 2.2 if sx == "m" else 2.0
    s = D / 2.7
    ld, tr = lead_trail(side)
    c = dict(
        N=26, TILT=1.0, TUCK=Vector((0.0, -0.10, -0.18)),
        hx=Ks(side, 1, 0.0, 3, 0.04, 5, 0.14, 8, 0.62 * s, 10, 1.00 * s, 12, 1.38 * s, 15, 1.88 * s, 18, 2.38 * s,
              19.5, 2.56 * s, 21, D - 0.08, 23, D - 0.01, 24, D, 26, D),
        hy=K(1, 0.0, 24, 0.02, 26, 0.02),
        hz=K(1, 0.0, 4, -0.20, 7, -0.12, 9, -0.25, 11, -0.55, 14, -0.62, 17, -0.58, 19, -0.45, 21, -0.30, 23, -0.19,
             24, LOW, 26, LOW),
        yaw=Ks(side, 1, 0.0, 7.5, 0.0, 9, 60.0, 10.5, 85.0, 14, 80.0, 17, 40.0, 19, 8.0, 21, 0.0, 26, 0.0),
        roll=Ks(side, 1, 0.0, 4, 8.0, 7, 12.0, 8.5, 0.0, 26, 0.0),
        pitch=K(1, 0.0, 4, 20.0, 7, 40.0, 9, 85.0, 11, 125.0, 13, 190.0, 15, 250.0, 17, 315.0, 19, 350.0, 21, 380.0,
                23, 360 + LEAN + 2, 24, 360 + LEAN, 26, 360 + LEAN),
        curl=K(1, 0.0, 8, 10.0, 10, 60.0, 11.5, 95.0, 16, 90.0, 18, 60.0, 20, 20.0, 23, 0.0, 26, 0.0),
        headk=K(1, 0.9, 8, 0.9, 9.5, 0.0, 20, 0.0, 22, 0.9, 26, 0.9),
        floor=K(1, 0.0, 9.5, 0.0, 10.5, 1.0, 18, 1.0, 19, 0.0, 26, 0.0),
        **arms_both(
            aw=K(1, 0.0, 4, 25.0, 8, -95.0, 10, -110.0, 12, -60.0, 17, -50.0, 20, -30.0, 23, -35.0, 26, -35.0),
            ae=K(1, 0.0, 4, 20.0, 8, 15.0, 10, 30.0, 12, 95.0, 17, 95.0, 20, 70.0, 23, 80.0, 26, 80.0)),
    )
    c.update({
        "fx_" + tr: Ks(side, 1, 0.0, 8, 0.0, 9.5, 0.45, 18, D - 0.30, 19.5, D, 26, D),
        "fy_" + tr: K(1, 0.0, 8, 0.0, 19.5, REAR_SIDE, 26, REAR_SIDE),
        "fz_" + tr: K(1, 0.0, 8, 0.0, 9.5, 0.25, 18, 0.25, 19.3, 0.02, 19.5, 0.0, 26, 0.0),
        "fp_" + tr: K(1, 0.0, 3, 10.0, 6, 25.0, 8, 45.0, 10, 5.0, 17, 0.0, 19.5, 0.0, 22, 8.0, 24, REAR_HEEL,
                      26, REAR_HEEL),
        "fc_" + tr: K(1, 1.0, 7.6, 1.0, 8.2, 0.0, 19.2, 0.0, 19.5, 1.0, 26, 1.0),
        "fl_" + tr: K(1, 0.0, 8, 0.0, 9.5, 1.0, 18, 1.0, 19.5, 0.0, 26, 0.0),
        "fx_" + ld: Ks(side, 1, 0.0, 8, 0.0, 9.5, 0.45, 18, D - 0.15, 20.2, D + WIDE - SLIDE - 0.01,
                       20.5, D + WIDE - SLIDE, 22.5, D + WIDE, 26, D + WIDE),
        "fy_" + ld: K(1, 0.0, 8, 0.0, 20.5, -FRONT, 26, -FRONT),
        "fz_" + ld: K(1, 0.0, 8, 0.0, 9.5, 0.25, 18, 0.25, 19.6, 0.06, 20.3, 0.008, 20.5, 0.0, 26, 0.0),
        "fp_" + ld: K(1, 0.0, 3, 10.0, 6, 25.0, 8, 45.0, 10, 5.0, 17, 0.0, 19.5, -6.0, 20.5, -5.0, 22.5, 0.0, 26, 0.0),
        "fc_" + ld: K(1, 1.0, 7.6, 1.0, 8.2, 0.0, 20.2, 0.0, 20.5, 1.0, 26, 1.0),
        "fl_" + ld: K(1, 0.0, 8, 0.0, 9.5, 1.0, 18, 1.0, 19.8, 0.0, 26, 0.0),
    })
    return c


def salto_lateral(sx, side, kneel=False):
    """Archer side leap: crouch, the lead foot steps out, the trail one pushes, a low flight leaning into the side;
    the lead lands heel first and slides SLIDE, the trail comes in behind on its ball: the common ready stance,
    bow arm half out. The bow stays in the left hand both ways.
    kneel=True (`salto_lateral_tiro`, kept for a future skill: dash, kneel, quick shots): slides KNEEL_SLIDE and
    the trail knee goes down to a kneeling shot at full draw. Not the common dash (author 2026-11-23: the game
    keeps moving and shooting after a dash and has no crouch yet)."""
    D = 1.8 if sx == "m" else 1.6
    k = D / 1.8
    ld, tr = lead_trail(side)
    slide, low, lean = (KNEEL_SLIDE, KNEEL_LOW, 12.0) if kneel else (SLIDE, LOW, LEAN)
    lx, ly = (D + 0.05, -0.15) if kneel else (D + WIDE, -FRONT)
    tx, ty, tp = (D - 0.15, KNEEL_BACK, 60.0) if kneel else (D, REAR_SIDE, REAR_HEEL)
    c = dict(
        N=24, TILT=0.5, TUCK=Vector((0.0, 0.0, 0.0)),
        hx=Ks(side, 1, 0.0, 4, -0.04, 6, 0.10 * k, 8, 0.35 * k, 12, D - 0.12, 15, D - 0.02, 17, D, 24, D),
        hy=K(1, 0.0, 17, 0.05 if kneel else 0.02, 24, 0.05 if kneel else 0.02),
        hz=(K(1, 0.0, 4, -0.12, 8, -0.05, 10, 0.0, 12, -0.15, 15, -0.35, 17, low, 24, low) if kneel else
            K(1, 0.0, 4, -0.12, 8, -0.05, 10, 0.0, 12, -0.12, 14, -0.20, 16, low, 24, low)),
        roll=Ks(side, 1, 0.0, 4, -3.0, 8, 12.0, 12, 6.0, 15, -4.0, 18, 0.0, 24, 0.0),
        pitch=K(1, 0.0, 4, 10.0, 12, 10.0, 17, lean, 24, lean),
        aw_L=K(1, 0.0, 4, 20.0, 8, -30.0, 12, -60.0, 16, -85.0 if kneel else -55.0, 24, -85.0 if kneel else -55.0),
        ae_L=K(1, 0.0, 8, 40.0, 12, 20.0, 16, 10.0 if kneel else 25.0, 24, 10.0 if kneel else 25.0),
        aw_R=K(1, 0.0, 8, -20.0, 12, -60.0, 16, -80.0 if kneel else -45.0, 24, -80.0 if kneel else -45.0),
        ae_R=K(1, 0.0, 8, 60.0, 12, 110.0, 16, 140.0 if kneel else 120.0, 24, 140.0 if kneel else 120.0),
    )
    c.update({
        "fx_" + ld: Ks(side, 1, 0.0, 5, 0.0, 7, 0.30 * k, 10, D - 0.25, 11.7, lx - slide - 0.005,
                       12, lx - slide, 15, lx, 24, lx),
        "fy_" + ld: K(1, 0.0, 5, 0.0, 12, ly, 24, ly),
        "fz_" + ld: K(1, 0.0, 5, 0.0, 6.5, 0.10, 9, 0.14, 11, 0.05, 11.8, 0.008, 12, 0.0, 24, 0.0),
        "fp_" + ld: K(1, 0.0, 3, 10.0, 5, 25.0, 9, 0.0, 12, -5.0, 15, 0.0, 24, 0.0),
        "fc_" + ld: K(1, 1.0, 4.8, 1.0, 5.4, 0.0, 11.8, 0.0, 12, 1.0, 24, 1.0),
        "fx_" + tr: Ks(side, 1, 0.0, 8, 0.0, 10, 0.5 * k, 13, tx - 0.30, 15.7, tx - 0.01, 16, tx, 24, tx),
        "fy_" + tr: K(1, 0.0, 8, 0.0, 13, 0.20 if kneel else 0.08, 16, ty, 24, ty),
        "fz_" + tr: K(1, 0.0, 8, 0.0, 9.5, 0.12, 12, 0.15, 14.5, 0.08, 15.8, 0.01, 16, 0.0, 24, 0.0),
        "fp_" + tr: K(1, 0.0, 4, 15.0, 8, 40.0, 12, 20.0, 16, tp, 24, tp),
        "fc_" + tr: K(1, 1.0, 8, 1.0, 8.6, 0.0, 15.8, 0.0, 16, 1.0, 24, 1.0),
    })
    return c


# ------------------------------------------------------------------ caster step
# Casters: a plain quick step, the least athletic dash (author 2026-11-23: no blink, a teleport is a strong spell for
# a future subclass; no floating glide, levitation is a spell too: "algo muy simple"). One builder for the four
# directions: the first foot to move steps toward the travel, lands and slides SLIDE, the other comes to the ready
# stance; a 3-frame flight barely off the floor; casting hand (left) forward, the other by the chest.
CASTER_D = dict(adelante=(1.6, 1.45), atras=(1.3, 1.2), lateral=(1.2, 1.1))   # m (male, female)
CASTER_LIFT = 0.07      # m, highest foot lift in the step
CASTER_LEAN = 8.0       # deg, lean into the travel


def paso_mago(sx, way, side=1):
    D = CASTER_D[way][0 if sx == "m" else 1]
    if way == "adelante":
        u, first, second = Vector((0, -1, 0)), "L", "R"
        fin = {"L": Vector((0, -FRONT * 2, 0)), "R": Vector((0, REAR_SIDE, 0))}
    elif way == "atras":
        u, first, second = Vector((0, 1, 0)), "R", "L"
        fin = {"L": Vector((0, -FRONT * 2, 0)), "R": Vector((0, REAR_SIDE, 0))}
    else:
        first, second = lead_trail(side)
        u = Vector((side, 0, 0))
        fin = {first: Vector((side * WIDE, -FRONT, 0)), second: Vector((0, REAR_SIDE, 0))}
    E = u * D                                    # hips at the end

    def path(sd, keys):
        """Foot sd from its standing spot to E + fin[sd] along `keys` (frame, share of the way; None = landed,
        SLIDE short of its spot)."""
        goal = E + fin[sd]
        xs, ys = [], []
        for f_, t in keys:
            p = goal - u * SLIDE if t is None else goal * t
            xs += [f_, p.x]
            ys += [f_, p.y]
        return K(*xs), K(*ys)

    hips = [(1, 0.0), (4, -0.03), (6, 0.10), (8, 0.30), (10, 0.62), (12, 0.88), (14, 0.97), (16, 1.0), (20, 1.0)]
    lean_f = CASTER_LEAN if way == "adelante" else (5.0 if way == "atras" else 4.0)
    c = dict(
        N=20, TILT=0.5, TUCK=Vector((0.0, 0.0, 0.0)),
        hx=K(*[v for f_, t in hips for v in (f_, E.x * t)]),
        hy=K(*[v for f_, t in hips for v in (f_, E.y * t + (0.02 * t if way == "lateral" else 0.0))]),
        hz=K(1, 0.0, 4, -0.08, 8, -0.04, 10, -0.03, 12, -0.12, 14, -0.17, 16, LOW, 20, LOW),
        pitch=K(1, 0.0, 4, 4.0, 8, lean_f, 12, lean_f, 16, LEAN, 20, LEAN),
        roll=(Ks(side, 1, 0.0, 4, -2.0, 8, 6.0, 12, 3.0, 15, -2.0, 17, 0.0, 20, 0.0) if way == "lateral"
              else K(1, 0.0, 20, 0.0)),
        aw_L=K(1, 0.0, 4, -15.0, 8, -35.0, 12, -45.0, 20, -45.0),
        ae_L=K(1, 0.0, 4, 30.0, 8, 55.0, 12, 60.0, 20, 60.0),
        aw_R=K(1, 0.0, 4, -10.0, 8, -20.0, 12, -25.0, 20, -25.0),
        ae_R=K(1, 0.0, 4, 40.0, 8, 85.0, 12, 95.0, 20, 95.0),
    )
    fx, fy = path(first, [(1, 0.0), (5, 0.0), (8, 0.35), (10, 0.85), (11, None), (13, 1.0), (20, 1.0)])
    c.update({"fx_" + first: fx, "fy_" + first: fy,
              "fz_" + first: K(1, 0.0, 5, 0.0, 7, CASTER_LIFT * 0.8, 9, CASTER_LIFT, 10.5, 0.02, 10.9, 0.004, 11, 0.0,
                               20, 0.0),
              "fp_" + first: K(1, 0.0, 3, 8.0, 5, 18.0, 8, 5.0, 11, -3.0, 13, 0.0, 20, 0.0),
              "fc_" + first: K(1, 1.0, 5, 1.0, 5.6, 0.0, 10.9, 0.0, 11, 1.0, 20, 1.0)})
    fx, fy = path(second, [(1, 0.0), (8, 0.0), (10, 0.35), (12, 0.8), (13.8, 0.99), (14, 1.0), (20, 1.0)])
    end_heel = REAR_HEEL if fin[second].y > 0 else 0.0
    c.update({"fx_" + second: fx, "fy_" + second: fy,
              "fz_" + second: K(1, 0.0, 8, 0.0, 9.5, CASTER_LIFT * 0.8, 11.5, CASTER_LIFT, 13, 0.025, 13.8, 0.004, 14, 0.0,
                                20, 0.0),
              "fp_" + second: K(1, 0.0, 4, 12.0, 8, 30.0, 11, 12.0, 14, end_heel, 20, end_heel),
              "fc_" + second: K(1, 1.0, 8, 1.0, 8.6, 0.0, 13.8, 0.0, 14, 1.0, 20, 1.0)})
    if way == "atras":      # the first foot (back) ends on its ball, the second one (front) flat
        c["fp_" + first] = K(1, 0.0, 3, 8.0, 5, 18.0, 8, 10.0, 11, 12.0, 13, REAR_HEEL, 20, REAR_HEEL)
    return c


def feet_both(**c):
    return {k + "_" + s: v for k, v in c.items() for s in "LR"}


def arms_both(**c):
    return {k + "_" + s: v for k, v in c.items() for s in "LR"}


CLIPS = dict(rodada=(rodada, "DashRoll", "rodada (ladrón)"),
             rodada_atras=(rodada_atras, "DashRollBack", "rodada atrás (ladrón)"),
             zancada=(zancada, "DashLeap", "zancada (arquero)"),
             salto_giro=(salto_giro, "DashSpinBack", "salto atrás con giro (arquero)"),
             paso_lateral=(paso_lateral, "DashSide", "paso lateral (guerrero)"),
             rodada_lateral=(rodada_lateral, "DashRollSide", "rodada lateral (ladrón)"),
             salto_lateral=(salto_lateral, "DashLeapSide", "salto lateral (arquero)"),
             salto_lateral_tiro=(lambda sx, side: salto_lateral(sx, side, kneel=True), "DashLeapSideShot",
                                 "salto lateral a tiro arrodillado (arquero, habilidad)"),
             mago_adelante=(lambda sx: paso_mago(sx, "adelante"), "DashStepFwd", "paso adelante (mago)"),
             mago_atras=(lambda sx: paso_mago(sx, "atras"), "DashStepBack", "paso atrás (mago)"),
             mago_lateral=(lambda sx, side: paso_mago(sx, "lateral", side), "DashStepSide", "paso lateral (mago)"))
LATERAL = ("paso_lateral", "rodada_lateral", "salto_lateral", "salto_lateral_tiro", "mago_lateral")      # take a side: izq (default) or der
DEFAULTS = dict(hx=0.0, yaw=0.0, roll=0.0, tw=0.0, curl=0.0, headk=0.9, floor=0.0,
                fx=0.0, fy=0.0, fz=0.0, fp=0.0, fc=1.0, ft=0.0, fl=0.0, aw=0.0, ae=0.0, ao=0.0)


def load_clip(build, sx, side=None):
    c = build(sx) if side is None else build(sx, side)
    n = c.pop("N")
    d.TILT_SH = c.pop("TILT")
    tuck = c.pop("TUCK")
    for k, v in DEFAULTS.items():
        for name in ([k + "_L", k + "_R"] if k in ("fx", "fy", "fz", "fp", "fc", "ft", "fl", "aw", "ae", "ao") else [k]):
            c.setdefault(name, K(1, v, n, v))
    d.CLIP.clear()
    d.CLIP.update(c)
    d.N[0] = n
    return n, tuck


# ------------------------------------------------------------------ pose (pelvis frame)

TUCK = [Vector()]


def wrap(a):
    return (a + 180.0) % 360.0 - 180.0


def hips_turn(f, hz):
    """World turn of the pelvis at f (3x3) and its full 4x4 motion from the standing pose."""
    M = d.hips_matrix(f, hz) @ w.REF["hips"].inverted()
    return M.to_3x3(), M


def foot_target(sd, f, Mw):
    a, th, psi, on = d.foot_target(sd, f)
    lw = ch("fl_" + sd[0], f)
    if lw > 0.0:
        tucked = Mw @ (w.REF[sd]["hip"] + TUCK[0] + Vector((w.REF[sd]["ankle"].x - w.REF[sd]["hip"].x, 0, 0)))
        a = a.lerp(tucked, lw)
    return a, th, psi, on and lw == 0.0


def solve_leg(rig, sd, target, th, psi, Rb):
    """w.solve_leg with the knee sense and the hinge taken from the pelvis (forward and sideways axes), so a leg
    bends right with the body upside down or turned (w.solve_leg uses the world's -Y)."""
    P = rig.pose.bones
    up, lo, ft, to = (P[sd + n] for n in ("UpperLeg", "LowerLeg", "Foot", "Toes"))
    H, Kn, A = up.head.copy(), lo.head.copy(), ft.head.copy()
    dist_t = min((target - H).length, w.REF[sd]["straight"] - 1e-4)
    axis = (lo.matrix.to_3x3() @ Vector((1, 0, 0))).normalized()
    fwd, lat = Rb @ Vector((0, -1, 0)), Rb @ Vector((1, 0, 0))
    if (Matrix.Rotation(0.1, 3, axis) @ (A - Kn) - (A - Kn)).dot(fwd) > 0:
        axis = -axis
    lo_b, hi_b = 0.0, math.radians(160)
    for _ in range(40):
        mid = (lo_b + hi_b) / 2
        dist = (Kn + Matrix.Rotation(mid, 3, axis) @ (A - Kn) - H).length
        lo_b, hi_b = (mid, hi_b) if dist > dist_t else (lo_b, mid)
    w.about(lo, Kn, Matrix.Rotation(lo_b, 3, axis))
    A = ft.head.copy()
    w.about(up, H, (A - H).rotation_difference(target - H).to_matrix())
    t = (target - H).normalized()
    # the knee goes to the body's front side of the hip-ankle line (-lat x t: forward when standing, up toward the
    # chest when tucked); the nearest side, as in the walk, put one tucked knee behind the body
    kv = lo.head - H
    kv = kv - t * kv.dot(t)
    if kv.length > 0.02:
        kv, want = kv.normalized(), (-lat.cross(t)).normalized()
    else:                                   # nearly straight: no knee side, square the hinge to the body instead
        hx = (lo.matrix.to_3x3() @ Vector((1, 0, 0))).normalized()
        kv = (hx - t * hx.dot(t)).normalized()
        want = lat - t * lat.dot(t)
        want = (want if want.dot(kv) > 0 else -want).normalized()
    ang = math.atan2(kv.cross(want).dot(t), kv.dot(want))
    w.about(up, H, Matrix.Rotation(ang, 3, t))
    ft.matrix = Matrix.Translation(ft.head) @ (w.rx(th) @ w.REF[sd]["foot"]).to_4x4()
    bpy.context.view_layer.update()
    to.matrix_basis = w.REF[sd]["toes_basis"]
    bpy.context.view_layer.update()
    w.about(to, to.head.copy(), w.rx(psi))
    return (ft.head - target).length


def pose_frame(rig, f, hz):
    P = rig.pose.bones
    about, rx = w.about, w.rx
    rz = lambda a: Matrix.Rotation(math.radians(a), 3, "Z")  # noqa: E731
    ry = lambda a: Matrix.Rotation(math.radians(a), 3, "Y")  # noqa: E731
    pg.reset_pose(rig)
    w.relax_hands(rig)
    pg.pose_arms_down(rig, 1.0)
    P["Hips"].matrix = d.hips_matrix(f, hz)
    bpy.context.view_layer.update()
    Rb, Mw = hips_turn(f, hz)
    Ri = Rb.inverted()
    B = lambda R: Rb @ R @ Ri  # noqa: E731   a turn given in the standing body's axes, applied to the turned body
    lag = d.LAG
    pitch = wrap(ch("pitch", f))
    tilt = d.TILT_SH * pitch
    pc = ph = pitch         # no lag on the pitch: in a roll (50 deg/frame) chest and head trailed 35-75 deg
    cu, cuh = ch("curl", f), ch("curl", f, lag["head"])
    tw, twc = ch("tw", f), ch("tw", f, lag["chest"])
    k = ch("headk", f)
    about(P["Spine"], P["Spine"].head.copy(), B(rx(0.5 * (pitch - tilt) + 0.35 * cu) @ rz(0.5 * tw)))
    about(P["Chest"], P["Chest"].head.copy(), B(rx(0.5 * (pc - tilt) + 0.35 * cu) @ rz(0.5 * twc)))
    about(P["Neck"], P["Neck"].head.copy(), B(rx(-0.5 * k * ph + NECK_CURL * cuh)))
    about(P["Head"], P["Head"].head.copy(), B(rx(-0.5 * k * ph + NECK_CURL * cuh)))
    for sd, sgn in (("Left", 1.0), ("Right", -1.0)):
        s = sd[0]
        sw, sw0 = ch("aw_" + s, f, lag["arm"]), ch("aw_" + s, f)
        swh = ch("aw_" + s, f, lag["hand"])
        el = ch("ae_" + s, f, lag["elbow"])
        out = ch("ao_" + s, f, lag["arm"])
        act = min(1.0, (abs(sw0) + el) / 25.0)
        sh, up, lo, hand = (P[sd + n] for n in ("Shoulder", "UpperArm", "LowerArm", "Hand"))
        about(sh, sh.head.copy(), B(rz(sgn * d.SHOULDER * max(-1.0, min(1.0, sw0 / 60.0)))))
        about(up, up.head.copy(), B(ry(sgn * (d.ARC_IN * min(1.0, max(0.0, -sw) / 60.0) - out)) @ rx(sw)))
        about(lo, lo.head.copy(), Matrix.Rotation(math.radians(sgn * d.PALM_BACK * act), 3,
                                                  (hand.head - lo.head).normalized()))
        about(lo, lo.head.copy(), B(rx(-el)))
        about(hand, hand.head.copy(), B(rx(d.HAND_DRAG * (swh - sw))))
    miss = 0.0
    for sd in ("Left", "Right"):
        t, th, psi, on = foot_target(sd, f, Mw)
        fc, lw = ch("fc_" + sd[0], f), ch("fl_" + sd[0], f)
        m = solve_leg(rig, sd, t, th, psi, Rb)
        if on:
            miss = max(miss, m)
        lift = w.smooth((t.z - w.REF[sd]["ankle"].z - d.AIR_LIFT[0]) / d.AIR_LIFT[1])
        d.align_foot(rig, sd, th, fc, max(d.air_weight(sd[0], f) * lift, lw))
    d.MISS[f - 1] = miss
    return miss


# ------------------------------------------------------------------ hips height: reach, then floor contact

BODY = [None]
BODY_IDX = []           # vertices measured against the floor (every third, without the stray ones at z 0)


def body_low(body):
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    M = body.matrix_world
    vs = me.vertices
    z = min((M @ vs[i].co).z for i in BODY_IDX)
    ev.to_mesh_clear()
    return z


def hip_heights():
    """d.hip_heights (a planted leg never locks), then where `floor` > 0 the hips move so the lowest body point
    touches the floor, and anywhere without a planted foot the body is lifted out of the floor. The moves are
    smoothed ([1 2 1] twice) in the first two passes so the roll does not bump, then exact (smoothing kept a
    fast backward roll 9-12 cm off and into the floor: the lowest point swaps from head to seat in a frame)."""
    n = d.N[0]
    hz = list(d.hip_heights())
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    for it in range(FLOOR_ITER):
        dz = [0.0] * n
        for f in range(1, n + 1):
            fw = ch("floor", f)
            planted = any(d.foot_target(sd, f)[3] for sd in ("Left", "Right"))
            if fw < 0.01 and planted:
                continue
            pose_frame(rig, f, hz[f - 1])
            z = body_low(BODY[0])
            dz[f - 1] = -z * fw if fw >= 0.01 else max(0.0, -z)
        for _ in range(2 if it < 2 else 0):     # smoothed first, exact at the end
            dz = [0.25 * dz[max(i - 1, 0)] + 0.5 * dz[i] + 0.25 * dz[min(i + 1, n - 1)] for i in range(n)]
        dz[0] = dz[-1] = 0.0
        hz = [h + e for h, e in zip(hz, dz)]
        print("floor pass %d: largest hips move %.1f cm" % (it + 1, 100 * max(abs(e) for e in dz)))
    d.HZ[:] = hz
    return hz


# ------------------------------------------------------------------ checks, video

def report(rig, bases):
    n = d.N[0]
    low, hips = [], []
    for f in range(1, n + 1):
        w.set_bases(rig, bases[f - 1])
        low.append(body_low(BODY[0]))
        hips.append(rig.pose.bones["Hips"].head.copy())
    cut = n
    for f in range(n, 0, -1):
        both = all(d.foot_target(sd, f)[3] and ch("fl_" + sd[0], f) == 0 for sd in ("Left", "Right"))
        v = (hips[f - 1] - hips[f - 2]).length * w.FPS if f > 1 else 0.0
        if not both or v > 0.5:
            break
        cut = f
    print("body lowest point per frame (mm):", " ".join("%d:%d" % (i + 1, round(z * 1000)) for i, z in enumerate(low)))
    print("hips speed per frame (m/s):", " ".join("%d:%.1f" % (i + 2, (hips[i + 1] - hips[i]).length * w.FPS)
                                                 for i in range(n - 1)))
    print("IK miss of planted feet: %.2f mm; cut from frame %d (%.2f s)" % (max(d.MISS) * 1000, cut, (cut - 1) / w.FPS))


def stage(rig, travel):
    """Workbench, a floor and (forward / backward clips) the 0.25 m ticks, carried by the rig the views turn.
    `travel`: the hips' (x, y) at the end."""
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_WORKBENCH"
    except TypeError as e:
        print("engine:", e)
    sh = sc.display.shading
    sh.light, sh.color_type, sh.show_shadows = "STUDIO", "MATERIAL", True
    bpy.ops.mesh.primitive_plane_add(size=1, location=(travel.x / 2, travel.y / 2, -0.001))
    fl = bpy.context.object
    fl.scale = (abs(travel.x) + 3.0, abs(travel.y) + 3.0, 1)
    m = bpy.data.materials.new("piso")
    m.diffuse_color = (0.55, 0.56, 0.58, 1)
    fl.data.materials.append(m)
    fl.parent = rig
    if abs(travel.y) > abs(travel.x):
        d.floor_marks(rig, travel.y)
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name.startswith("marca"):
            o.data.materials[0].diffuse_color = (0.15, 0.15, 0.17, 1)


def video(rig, travel, label, out, views):
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    n = d.N[0]
    seq = [1] * d.PRE + list(range(1, n + 1)) + [n] * d.HOLD
    for i, f in enumerate(seq):
        bpy.context.scene.frame_set(f)
        row = []
        for j, (lab, rz) in enumerate(views):
            p = os.path.join(out, "t%d.png" % j)
            span = Matrix.Rotation(math.radians(rz), 3, "Z") @ travel
            d.tile(rig, rz, "%s, %s, %d" % (label, lab, f), p, travel.y,
                   pivot=Vector((travel.x / 2, travel.y / 2, 0.84)), ortho=max(2.7, abs(span.x) + 1.5), res=TILE)
            row.append(p)
        pg.stitch([row], os.path.join(out, "f%04d.png" % (i + 1)))
    print("frames in", os.path.abspath(out))


def side_by_side(tag):
    src = {sx: os.path.join(OUT % sx, "_video_" + tag) for sx in ("m", "f")}
    have = {sx: sorted(p for p in os.listdir(src[sx]) if p.startswith("f")) for sx in src}
    out = os.path.join(d.ANIM, "agil_m_vs_f_" + tag)
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    for k in range(max(len(v) for v in have.values())):
        pg.stitch([[os.path.join(src[sx], have[sx][min(k, len(have[sx]) - 1)])] for sx in ("m", "f")],
                  os.path.join(out, "f%04d.png" % (k + 1)))
    print("frames in", os.path.abspath(out))


def feet_proxy(body):
    """Point cloud of the body's foot and toe vertices (evaluated), the 'boot' rr.capture reads the sole from."""
    gi = {g.index: g.name for g in body.vertex_groups}
    keep = {v.index for v in body.data.vertices
            if sum(g.weight for g in v.groups if gi[g.group].endswith(("Foot", "Toes"))) > 0.5}
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pts = [body.matrix_world @ v.co for v in ev.to_mesh().vertices if v.index in keep]
    ev.to_mesh_clear()
    z0 = min(p.z for p in pts)                 # bare sole: toes at 0, heel pad a few mm up -> one flat sole
    pts = [Vector((p.x, p.y, z0)) if p.z < z0 + SOLE else p for p in pts]
    me = bpy.data.meshes.new("pies")
    me.from_pydata(pts, [], [])
    o = bpy.data.objects.new("pies", me)
    bpy.context.scene.collection.objects.link(o)
    return o


# ------------------------------------------------------------------ main

def main(args):
    clip = next(a for a in args if a in CLIPS)
    side = (-1 if "der" in args else 1) if clip in LATERAL else None
    tag = clip + ("" if side is None else ("_der" if side < 0 else "_izq"))
    if "mvsf" in args:
        side_by_side(tag)
        return
    sx = next(a for a in args if a in rr.SEX)
    rr.setup(sx)
    w.HEELS = False                        # bare feet: the female stands flat too
    build, name, label = CLIPS[clip]
    if side is not None:
        name += "R" if side < 0 else "L"
        label += ", a la derecha" if side < 0 else ", a la izquierda"
    n, TUCK[0] = load_clip(build, sx, side)
    w.CYCLE = n
    w.ARM_OUT = {"Left": [0.0] * n, "Right": [0.0] * n}
    d.MISS[:] = [0.0] * n
    d.ALIGN_FOOT[0] = True
    w.hip_heights, w.pose_frame = hip_heights, pose_frame
    w.LABEL = "%s, %s" % (label, "hombre" if sx == "m" else "mujer")
    out = OUT % sx
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(w.ap.OUT, w.KIT + ".blend"))
    ob = bpy.data.objects
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    for o in list(ob):                     # the bare body: no armour, clothes, skirt or hair pieces
        if o.type == "MESH" and o is not body:
            bpy.data.objects.remove(o)
    if body.data.shape_keys:
        for kb in body.data.shape_keys.key_blocks[1:]:
            if any(t in kb.name.lower() for t in ("tac", "heel")):
                kb.value = 0.0
    body.data.materials.clear()
    m = bpy.data.materials.new("piel")
    m.diffuse_color = BODY_SKIN
    body.data.materials.append(m)
    BODY[0] = body
    gi = {g.index: g.name for g in body.vertex_groups}
    BODY_IDX[:] = [v.index for v in list(body.data.vertices)[::3] if v.co.z > 0.02 or sum(
        g.weight for g in v.groups if gi[g.group].endswith(("Foot", "Toes"))) > 0.5]
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    sole = feet_proxy(body)                # the body has a stray vertex at z 0 between the feet
    rr.capture(rig, sole)
    bpy.data.objects.remove(sole)
    bases = w.plan_bases(rig)
    w.ACTION, w.OUT = "AN_humano_%s_%s" % (sx, name), out
    act = d.key_action(rig, bases, w.ACTION)
    report(rig, bases)
    print("action %s frames %s" % (act.name, tuple(act.frame_range)))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "agil_%s_%s.blend" % (sx, tag)), copy=True)
    if "video" in args:
        travel = Vector((ch("hx", n), ch("hy", n), 0.0))
        stage(rig, travel)
        views = (("frente", 0), ("3/4", -40)) if side is not None else (("perfil", -90), ("3/4", -55))
        video(rig, travel, w.LABEL, os.path.join(out, "_video_" + tag), views)
    if "export" in args:                   # last: it empties the scene to reimport and check the clip
        d.export(rig)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
