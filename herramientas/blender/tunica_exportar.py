"""Exports the Common mage tunic's seed variants for Unity (author 2026-12-07: «la semilla no cambia nada»).

One Blender run per piece: tunica_maga_s<k>_<f|m>.fbx, k = index in SEEDS_F / SEEDS_M (tunica_maga.py seeds, 0 the base).
Robe, trim, sash and gem colours are built GREY, so every variant shares grey maps (decor_tunica_lana*) and Unity tints
them by the item's own seed (HeavyArmour.Robe.cs); metals keep their baked colour.

    blender --background --factory-startup --threads 2 --python tunica_exportar.py -- f 3      (sex, k)
    blender --background --factory-startup --threads 2 --python tunica_exportar.py -- lista [hombre]   (variant table)

Out: salida/Armaduras/tunica_maga_s<k>_<sex>.blend and .fbx (copy to Juego/Assets/Resources/Armaduras/ by hand, book 18).
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import tela_base as tb  # noqa: E402
import tunica_maga as tm  # noqa: E402
import uniforme_exportar as ue  # noqa: E402

GREY = (0.73, 0.73, 0.73)   # HeavyArmour.RobeMapGrey: the tint divides by it
# Picked from `lista` for different lengths, slits, sleeves and waists (seed 0 is the approved base).
SEEDS_F = (0, 1, 2, 3, 4, 5, 6, 7)
SEEDS_M = (0, 1, 2, 3, 4, 11, 6, 7)


def build(male, k):
    seed = (SEEDS_M if male else SEEDS_F)[k]
    if male:
        tb.use_male()
    st, deco = (tm.variant_m if male else tm.variant)(seed)
    st = dict(st, colour=GREY)
    deco = dict(deco, trim_colour=GREY, waist_colour=GREY)
    name = "tunica_maga_s%d_%s" % (k, "m" if male else "f")
    tb.NAME = name
    print("EXPORTAR %s: semilla %d, %s" % (name, seed, {x: deco[x] for x in deco if "colour" not in x}))
    body, rig = tb.pg.open_sex(tb.SEX)
    ob = tb.build(body, rig, st, keys=True)
    tm.decorate(deco, seed, male)(body, rig, ob)
    ob.name = ob.data.name = name
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(tb.ap.OUT, name + ".blend"))
    ue.export_one(name)


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "lista" in args:
        male = "hombre" in args
        for sd in range(int(next((a for a in args if a.isdigit()), "24"))):
            st, deco = (tm.variant_m if male else tm.variant)(sd)
            print("SEMILLA %d: largo %.2f tajo %.2f frente %s mangas %s ojo %s abierto %s | %s" % (
                sd, st["hem_z"], st["slit_z"], st.get("hem_front", "-"), deco["sleeves"], "keyhole" in st,
                st.get("front_open", "-"), "+".join(list(deco["trim"]) + [x for x in ("cord", "belt", "sash", "buttons", "brooch", "stole") if deco.get(x)] + [deco.get("waist") or ""])))
    else:
        build(args[0] == "m", int(args[1]))
