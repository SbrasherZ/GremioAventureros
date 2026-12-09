"""Exports the sorceress dress's seed variants for Unity as the woman mage's Uncommon (author 2026-12-03: the «Rare» dress
goes down to Common/Uncommon, the Rare is the Witch; 2026-12-07: every armour made so far into the game).

vestido_maga_s<k>_f.fbx, k = index in SEEDS (vestido_maga.py seeds, 0 the approved base). Every variant keeps the base's
approved colours (purple silk, gold thread, wine sash and lace): the maps are per material name, so other colours would
overwrite them for all; the cut, neckline, sleeves, skirt, hem, waist, bow and book are the seed's. One Blender run per k.

    blender --background --factory-startup --threads 2 --python vestido_exportar.py -- 3
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import vestido_maga as vm  # noqa: E402
import uniforme_exportar as ue  # noqa: E402

tb = vm.tb
# neck v/heart/high, open skirt or slits, plain or pointed hem, every waist kind, with and without bow and book
SEEDS = (0, 4, 3, 11, 9, 7, 12, 5)
COLOURS = ("trim_colour", "sash_colour", "rune_ground", "lace")


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    k = int(args[0])
    seed = SEEDS[k]
    st, deco = vm.variant(seed)
    st0, deco0 = vm.variant(0)
    st["colour"] = st0["colour"]
    deco.update({c: deco0[c] for c in COLOURS})
    name = "vestido_maga_s%d_f" % k
    tb.NAME = name
    tb.ST = st                  # decorate reads the cut's numbers from it (skirt_dz)
    tb.RARITY = "PocoComun"     # the woman mage's Uncommon (HeavyArmour.MagePieces)
    print("EXPORTAR %s: semilla %d, %s" % (name, seed, {x: deco[x] for x in deco if x not in COLOURS}))
    body, rig = tb.pg.open_sex("f")
    ob = tb.build(body, rig, st, keys=True)
    vm.decorate(deco, seed)(body, rig, ob)
    ob.name = ob.data.name = name
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(tb.ap.OUT, name + ".blend"))
    ue.export_one(name)
