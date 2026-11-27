"""The school uniform worn whole on humano_f (top, skirt, shoes), from their saved blends, for the review sheet.

    blender --background --factory-startup --python uniforme_conjunto_f.py

Needs salida/Armaduras/uniforme_arriba_f.blend, uniforme_falda_f.blend, uniforme_zapatos_f.blend. Out:
docs/galeria/personajes/uniforme_f.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_faldas as ff  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402

SHEET = os.path.join(pg.GAL, "uniforme_f.png")
TILES = os.path.join(ap.OUT, "_tiles_uniforme_conjunto_f")
NIPPLE = 0.3
FULL = (0.86, 1.80)


def load(rig, name):
    with bpy.data.libraries.load(os.path.join(ap.OUT, name + ".blend")) as (src, dst):
        dst.objects = [name]
    ob = dst.objects[0]
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    for m in ob.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    return ob


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sx = "m" if "hombre" in args else "f"
    if sx == "m":
        tb.use_male()
    name = ("uniforme_arriba_dentro_" if "dentro" in args else "uniforme_arriba_") + sx
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, name + ("_rapida" if "rapida" in args else "") + ".blend"))
    top = bpy.data.objects[name]
    sheet = os.path.join(pg.GAL, ("uniforme_dentro_" if "dentro" in args else "uniforme_") + sx + ".png")
    rig = top.parent
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o is not top and o.data.shape_keys
                and "Weight_Heavy" in o.data.shape_keys.key_blocks)   # both bodies (humano_m has no Bust_Max)
    skirt, shoes = load(rig, "uniforme_pantalon_m" if sx == "m" else "uniforme_falda_f"), load(rig, "uniforme_zapatos_" + sx)
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    views = [(35, "frente", 0, pg.pose_arms_down), (35, "tres cuartos", -35, pg.pose_arms_down),
             (35, "perfil", -90, pg.pose_arms_down), (35, "espalda", 180, pg.pose_arms_down),
             (100, "frente", 0, pg.pose_arms_down), (100, "perfil", -90, pg.pose_arms_down),
             (35, "paso", -60, al.pose_walk), (35, "sentada", -40, fl.pose_sit)]
    if sx == "m":       # no bust bar: the second row shows guard and the walk from the front instead
        views = [(0,) + v[1:] for v in views]
        views[4], views[5] = (0, "guardia", -35, fb.pose_guard), (0, "paso de frente", 0, al.pose_walk)
    tiles = []
    for i, (bar, lab, rz, fn) in enumerate(views):
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, [skirt])
        tb.set_bar(body, top, bar, NIPPLE)
        seat = ff.bench(rig, body) if fn is fl.pose_sit else None
        tiles.append(ap.tile(rig, rz, ("busto %d %s" % (bar, lab)) if sx == "f" else lab, os.path.join(TILES, name + "_t%d.png" % i), FULL[0] * tb.ZK, FULL[1] * tb.ZK))
        if seat:
            bpy.data.objects.remove(seat)
    close = [(35, "cintura", 0, pg.pose_arms_down), (100, "cintura", -35, pg.pose_arms_down),
             (35, "cintura", -60, al.pose_walk), (35, "sentada", -40, fl.pose_sit)]
    if sx == "m":
        close = [(0, "cintura", 0, pg.pose_arms_down), (0, "cintura", 150, pg.pose_arms_down),
                 (0, "cintura", -60, al.pose_walk), (0, "sentado", -40, fl.pose_sit)]
    for i, (bar, lab, rz, fn) in enumerate(close):
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, [skirt])
        tb.set_bar(body, top, bar, NIPPLE)
        seat = ff.bench(rig, body) if fn is fl.pose_sit else None
        tiles.append(ap.tile(rig, rz, ("busto %d %s" % (bar, lab)) if sx == "f" else lab, os.path.join(TILES, name + "_c%d.png" % i),
                             (0.68 if fn is fl.pose_sit else 1.0) * tb.ZK, 0.62 * tb.ZK))
        if seat:
            bpy.data.objects.remove(seat)
    pg.stitch([tiles[:4], tiles[4:8], tiles[8:]], sheet)
    print("sheet:", sheet)


if __name__ == "__main__":
    main()
