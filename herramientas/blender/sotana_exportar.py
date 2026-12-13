"""Exports the male Rare archmage overcoat's seed variants for Unity (sotana_mago.py).

sotana_mago_s<k>_m.fbx, k in 0..5 covering every (waist, book) combo (hebilla/doble/anudada x book True/False).
Every variant keeps seed 0's approved colours (midnight-blue spider silk, crimson lining, cream tabard, gold trim)
so the baked 2K maps (decor_archimago_seda_arana_*) match across all variants.

    blender --background --factory-startup --threads 2 --python sotana_exportar.py -- [k ...]
"""
import itertools
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import sotana_mago as sm  # noqa: E402
import uniforme_exportar as ue  # noqa: E402

tb = sm.tb
COMBOS = list(itertools.product(sm.WAISTS_M, (True, False)))
COLOURS = ("lining", "tabard", "trim_colour", "sash_colour", "rune_ground")


def export_variant(k):
    waist, has_book = COMBOS[k]
    sm.setup(0, male=True)
    st, deco = sm.variant(0)
    deco = dict(deco, waist=waist, book=has_book)
    name = "sotana_mago_s%d_m" % k
    tb.NAME = name
    tb.ST = st
    tb.RARITY = "Raro"
    print("EXPORTAR %s: waist=%s book=%s" % (name, waist, has_book))
    body, rig = tb.pg.open_sex("m")
    ob = tb.build(body, rig, st, keys=True)
    sm.decorate(deco, 0)(body, rig, ob)
    ob.name = ob.data.name = name
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(tb.ap.OUT, name + ".blend"))
    ue.export_one(name)


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ks = [int(a) for a in args if a.isdigit()] or list(range(len(COMBOS)))
    for k in ks:
        export_variant(k)
