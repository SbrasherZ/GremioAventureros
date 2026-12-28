"""The thief's two quick cuts with reversed daggers, keyed from scratch: each leaves from its living stance and returns to it.

  blender -b salida/Personajes/humano_m.blend --python animacion_dagas.py -- <out dir> <Derecha|Izquierda|Reves> [sheet]

The fist goes past the target and the blade, laid down the forearm, opens it on the way; the hips fire first, the lead foot
takes a short step in and the other dagger covers the chin. Keys say only what leaves the stance (frame: value).
"""
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import animacion_combate as C
import animacion_tajo as A

WOUND, HIT, END = 5, 8, 21        # marks in the game: +2 (the T-pose and the lead-in frame)
S = C.THIEF              # Derecha and Izquierda; Reves is for one dagger, the left hand open
LF = S["L"]
STEP = {4: (LF[0], LF[1], 0, 10, 14), 6: (LF[0], LF[1] + .10, .035, 8, 8), 8: (LF[0], LF[1] + .19, 0, 6, 0),
        13: (LF[0], LF[1] + .19, 0, 6, 0), 17: (LF[0], LF[1] + .08, .03, 9, 14), 20: LF}
CUTS = {
    "Derecha": {
        "hf": {5: -.05, 8: .13, 11: .16, 14: .13}, "hu": {5: -.19, 8: -.17, 11: -.20}, "hy": {5: -54, 8: -4, 11: 14, 14: 10},
        "hp": {5: 6, 8: 11, 11: 13}, "cy": {5: -76, 6.5: -56, 8: 14, 11: 48, 14: 38}, "cp": {5: 14, 8: 22, 11: 26},
        "co": {5: -5, 8: 3, 11: 7}, "ly": {5: -6, 8: 2, 11: 7},
        "ar": {5: (.86, .12, .34, .60), 6.5: (.80, .55, .36, .80), 8: (.16, .96, .40, .95), 11: (-.66, .72, .20, .80), 14: (-.60, .74, .10, .70)},
        "pr": {5: (.6, -.5, -.6, 0), 8: (.7, 0, -.7, 0), 11: (.7, .5, -.4, 0)},
        "al": {5: (-.42, .90, .28, .72), 8: (-.40, .60, .42, .44), 14: (-.36, .66, .40, .46)},
        "g": {5: (40, 64), 8: (6, 70), 11: (-12, 66)}, "L": STEP},
    "Izquierda": {
        "hf": {5: -.03, 8: .14, 11: .17, 14: .14}, "hu": {5: -.17, 8: -.16, 11: -.19}, "hy": {5: -26, 8: -44, 11: -54, 14: -52},
        "hp": {5: 6, 8: 10, 11: 12}, "cy": {5: 4, 6.5: -6, 8: -44, 11: -72, 14: -66}, "cp": {5: 16, 8: 22, 11: 25},
        "co": {5: 5, 8: -3, 11: -7}, "ly": {5: 5, 8: -2, 11: -6},
        "al": {5: (-.84, .22, .36, .58), 6.5: (-.76, .60, .38, .80), 8: (-.10, .98, .40, .95), 11: (.62, .76, .20, .80), 14: (.56, .78, .12, .70)},
        "pl": {5: (-.6, -.5, -.6, 0), 8: (-.7, 0, -.7, 0), 11: (-.7, .5, -.4, 0)},
        "ar": {5: (.46, .86, .10, .66), 8: (.44, .60, .30, .44), 14: (.44, .62, .24, .46)},
        "gl": {5: (36, 64), 8: (4, 70), 11: (-12, 66)}, "L": STEP},
    "Reves": {      # one dagger: back across, blade leading
        "hf": {5: -.03, 8: .13, 11: .15, 14: .12}, "hu": {5: -.18, 8: -.17, 11: -.19}, "hy": {5: -8, 8: -34, 11: -56, 14: -56},
        "hp": {5: 7, 8: 10, 11: 11}, "cy": {5: 22, 6.5: 12, 8: -30, 11: -78, 14: -74}, "cp": {5: 20, 8: 20, 11: 18},
        "co": {5: 5, 8: -2, 11: -6}, "ly": {5: 4, 8: -2, 11: -5},
        "ar": {5: (-.52, .82, .22, .56), 6.5: (-.30, .92, .30, .76), 8: (.24, .96, .36, .95), 11: (.92, .36, .22, .86), 14: (.88, .30, .04, .78)},
        "pr": {5: (.7, .3, -.6, 0), 8: (.7, 0, -.7, 0), 11: (.5, -.6, -.6, 0)},
        "al": {5: (-.46, .60, .20, .46), 8: (-.52, .56, .26, .44), 14: (-.46, .66, .20, .50)},
        "g": {5: (-10, 64), 8: (14, 72), 11: (34, 66)}, "L": STEP},
}


def cut(name):
    stance = {**S, **C.ONE} if name == "Reves" else S
    keys = {k: {0: v, **CUTS[name].get(k, {}), END: v} for k, v in stance.items()}
    return lambda t: {k: A.many(c, t) if isinstance(c[0], tuple) else A.spline(c, t) for k, c in keys.items()}


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    out, side = os.path.abspath(args[0]), args[1]
    os.makedirs(out, exist_ok=True)
    A.LEAD, C.TWO_BLADES = 2, True
    R = A.Rig(next(o for o in bpy.data.objects if o.type == "ARMATURE"))
    R.ob.data.pose_position = "POSE"
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act)
    sc = bpy.context.scene
    sc.render.fps, sc.frame_start, sc.frame_end = A.FPS, 1, END + 1 + A.LEAD
    A.NAME = "AN_humano_m_Daga" + side
    rows = C.bake(R, A.NAME, cut(side), END)
    print("WARN", sorted(set(R.warn))[:6] or "none")
    if "sheet" in args:
        A.SHOW = (0, 3, 5, 6, 7, 8, 9, 11, 14, 18)
        A.sheet(R, rows, out)
    A.export(R, out)
