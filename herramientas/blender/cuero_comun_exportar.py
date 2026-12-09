"""Exports the Common light leather set "del Sendero" (cuero_ligero.py) for Unity (author 2026-12-07: every armour made so far
into the game, with its seeds).

Hers: cuero_ligero.variant(SEEDS_F[k], "Comun") as cuero_<slot>_comun_s<k>_f (pecho, guantes, piernas, botas), HeavyArmour picks
k = item seed % 8. His: the one man's set (cuero_jubon_m, cuero_brazales_m, cuero_pantalon_m, cuero_botas_m). Materials are
per leather tone (cuero_ligero_<tone>), colour baked: no tint. One Blender run per k (and one for him).

    blender --background --factory-startup --threads 2 --python cuero_comun_exportar.py -- f 3
    blender --background --factory-startup --threads 2 --python cuero_comun_exportar.py -- m
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402,F401

import cuero_ligero as cl  # noqa: E402

SEEDS_F = (0, 1, 2, 3, 4, 5, 6, 7)
SLOT_FILE = {"chest": "pecho", "arms": "guantes", "legs": "piernas", "feet": "botas"}


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if args[0] == "m":
        cl.main(["m", "s0", "nosheet", "nomedir", "export"])
    else:
        k = int(args[1])
        seed = SEEDS_F[k]
        spec = cl.variant(seed, "Comun")
        names = [spec[slot]["name"] for slot, _ in cl.SLOTS]
        files = {spec[slot]["name"]: "cuero_%s_comun_s%d_f" % (SLOT_FILE[slot], k) for slot, _ in cl.SLOTS}
        print("EXPORTAR cuero Comun s%d (semilla %d, tono %s): %s" % (k, seed, spec["tone"], files))
        cl.main(["f", "s%d" % seed, "comun", "nosheet", "nomedir", "save"])
        cl.export(os.path.join(cl.ap.OUT, "cuero_ligero_f_s%d_comun.blend" % seed), names, rename=files.get)
