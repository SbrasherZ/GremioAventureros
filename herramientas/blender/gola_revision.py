"""Close-ups of the woman's gorget over each peto and bust bar (review tiles, 840 px).

    blender -b --factory-startup --python gola_revision.py -- <peto_placas_f|peto_media_copa_f|peto_corse_f> <bar,bar> [tag]

Opens the peto's own .blend, hangs hombreras_f (and the arming bodice under the big-bust petos) on its rig, and renders
front, three quarters, side and back of the neck and shoulders to salida/Armaduras/_tiles_gola/<tag><peto>_<bar>_<view>.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import cuero_ligero as cl  # noqa: E402
import femenina_jubon_armar as ja  # noqa: E402

ap, pg, pp, bf = cl.ap, cl.pg, cl.pp, cl.bf
TILES = os.path.join(ap.OUT, "_tiles_gola")


def main(name, bars, tag=""):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
    body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
    obs = [bpy.data.objects[name]] + ja.append_plate("hombreras_f", rig)
    if name != "peto_placas_f":
        obs += ja.append_plate(ja.NAME, rig)
    os.makedirs(TILES, exist_ok=True)
    body.hide_render = False
    pp.review_light()
    bpy.context.scene.render.resolution_percentage = 200
    for bar in [int(b) for b in bars.split(",")]:
        cl.set_keys([body] + obs, cl.BAR[bar])
        pg.reset_pose(rig)
        cl.fp.arms_down(rig, 1.0)
        for label, rz in (("frente", 0), ("tc", -35), ("perfil", -90), ("espalda", 180), ("tca", -145)):
            ap.tile(rig, rz, "%s busto %d %s" % (name, bar, label),
                    os.path.join(TILES, "%s%s_%d_%s.png" % (tag, name, bar, label)), 0.80 * 1.70, 0.30 * 1.70)


if __name__ == "__main__":
    main(*sys.argv[sys.argv.index("--") + 1:])
