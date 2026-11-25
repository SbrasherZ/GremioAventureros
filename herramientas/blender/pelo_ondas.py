"""Mature hair style "ondas" (wavy, side part, swept bangs) for the female body, derived from `lacio_largo`.

    blender --background --factory-startup --python pelo_ondas.py -- [probe]

The catalog has no mature style (every long one has blunt straight bangs, which read young). This one is the
`lacio_largo` mesh with two smooth displacement fields applied in the build frame (body faces -Y, z up), so
topology, UV, skin weights, textures and spring bones are the same ones the game already knows:
  * bangs: the front fringe is cut at a side part and its cards sweep across the forehead toward the other
    side, shortened to the brow line (no hair over the eyes);
  * waves: below the neck the strands wave sideways and a little front-back, growing toward the tips.
Outputs a NEW style: salida/Personajes/pelo_ondas_f.fbx, textures and springs in salida/Personajes/pelos/ondas/
(grey, tinted by the game like the others). Nothing goes to Juego/ and pelos_vroid.py is not edited.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import comun  # noqa: E402
import pelos_vroid as ph  # noqa: E402
import personajes_vroid as pv  # noqa: E402

STYLE, BASE = "ondas", "lacio_largo"

# ------------------------------------------------------------------ numbers (m, in the 1.70 m build frame)
BANGS = dict(
    y_max=-0.040,       # hair in front of this y (the face looks to -y) and inside |x| < x_max is the fringe
    x_max=0.088,        # the face-framing locks beside the ears (|x| beyond this) stay as they are
    z_top=1.665,        # the fringe cards start at the hairline
    z_end=1.580,        # blunt bangs end about here (eyes 1.538, brow 1.56)
    z_min=1.560,        # fringe only above this z: the side locks hang lower
    part_x=0.030,       # side part: x of the part line (the character's left is +x)
    sweep=0.048,        # m: sideways travel of a card's lower end toward -x, away from the part
    back_sweep=0.35,    # the short side of the part sweeps the other way by this share (opens a V: the part line)
    lift=0.012,         # m: the swept ends rise (a shorter fringe, brow line clear)
)
WAVES = dict(
    z0=1.55,            # waves start under the ears (the face-framing locks wave too)
    z1=1.20,            # ... and reach full amplitude here
    amp=0.036,          # m: sideways amplitude at full (S-shaped waves, visible from the front)
    amp_y=0.016,        # m: front-back amplitude
    period=0.34,        # m along the strand
    front_amp=0.6,      # share of the amplitude on the locks in front of the ears (they would poke into the cheek)
)


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def deform(hair):
    me = hair.data
    co = np.array([v.co for v in me.vertices])
    x, y, z = co.T
    out = co.copy()
    # --- bangs: the lower end of each fringe card slides sideways (away from the part) and rises
    bg = BANGS
    fringe = (smooth((bg["y_max"] - y) / 0.02) * (1 - smooth((np.abs(x) - bg["x_max"]) / 0.03))
              * smooth((z - bg["z_min"]) / 0.01))
    t = np.clip((bg["z_top"] - z) / (bg["z_top"] - bg["z_end"]), 0, 1.2) ** 1.5
    side = 1 - (1 + bg["back_sweep"]) * smooth((x - bg["part_x"]) / 0.012 + 0.5)   # +1 left of the part line, -0.35 right of it
    edge = smooth((x + 0.100) / 0.07)                              # strands near the right temple barely move: no flap outside the head
    out[:, 0] -= fringe * t * bg["sweep"] * side * edge
    out[:, 2] += fringe * np.clip(t, 0, 1) * bg["lift"]
    # --- waves
    w = WAVES
    ramp = smooth((w["z0"] - z) / (w["z0"] - w["z1"]))
    back = 1 - (1 - w["front_amp"]) * smooth((-0.02 - y) / 0.04)
    phase = 2 * math.pi * z / w["period"] + 2.2 * x / 0.1     # neighbouring cards are out of step by a little
    out[:, 0] += ramp * back * w["amp"] * np.sin(phase)
    out[:, 1] += ramp * back * w["amp_y"] * np.sin(phase + 1.3)
    me.vertices.foreach_set("co", out.ravel())
    me.update()
    return dict(max_move=float(np.abs(out - co).max()))


def build(probe=False):
    comun.reset_scene()
    for coll in (bpy.data.armatures, bpy.data.images):
        for b in list(coll):
            coll.remove(b)
    tg = ph.target("f")
    base = ph.extract(BASE, ph.STYLES[BASE][0], True)
    src = ph.variant_source(STYLE, BASE, base)
    hair, k, M = ph.placed(src["obj"], "pelo_%s_f" % STYLE, src, tg)
    joints = {n: (M @ p, par) for n, (p, par) in src["joints"].items()}
    co = np.array([v.co for v in hair.data.vertices])
    if probe:
        print("@@ verts", len(co), "bbox", co.min(0).round(3), co.max(0).round(3))
        fr = co[co[:, 1] < -0.03]
        print("@@ front verts", len(fr), "z", fr[:, 2].min().round(3), fr[:, 2].max().round(3),
              "x", fr[:, 0].min().round(3), fr[:, 0].max().round(3), "y", fr[:, 1].min().round(3), fr[:, 1].max().round(3))
        for zl in (1.70, 1.66, 1.62, 1.58, 1.54, 1.50, 1.45, 1.40, 1.30, 1.20):
            m = np.abs(co[:, 2] - zl) < 0.01
            if m.any():
                print("@@ z %.2f  n %d  y %.3f..%.3f  x %.3f..%.3f" % (zl, m.sum(), co[m, 1].min(), co[m, 1].max(), co[m, 0].min(), co[m, 0].max()))
        return
    print("@@ deform", deform(hair))
    path = os.path.join(pv.OUT, "pelo_%s_f.fbx" % STYLE)
    ph.skin_export(hair, tg, joints, path)
    ph.write_springs(STYLE, "f", src["springs"], k)
    comun.reset_scene()
    for coll in (bpy.data.armatures, bpy.data.images):
        for b in list(coll):
            coll.remove(b)
    ref = ph.body_reference("f")
    print("@@ check", ph.verify(path, ref, list(joints)))


if __name__ == "__main__":
    build(probe="probe" in sys.argv)
