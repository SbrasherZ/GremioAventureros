"""Deliberately broken copies of approved leather kits, to prove the bench fails what it must (TALLER.md 7e).

    blender -b --threads 2 --factory-startup --python taller_malo_cuero.py -- sincopas|sinsit

sincopas  cuero_ligero_f_s0 with the leather over the breasts cut away (every face of the corset whose centre is in the bust box, rest pose): bare
          skin shows through the leather -> `COPAS` > 0 (the corset's cups are its whole point)
sinsit    guerrero_oso_f without Sit_L/R on its strip skirt: the strips stand through the lap when she sits -> `LLAVES:Sit_L/R`
Writes salida/Armaduras/<kit>_malo_<what>.blend (the approved kit is not touched)
"""
import os
import sys

import bmesh
import bpy
import numpy as np

DIR = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
BUST_BOX = dict(x=(0.01, 0.17), y=(-0.20, 0.06), z=(1.16, 1.36))      # m: the woman's breasts in the rest pose (|x| between, front half, chest heights)


def main():
    what = next(a for a in ARGS if a in ("sincopas", "sinsit"))
    kit = "cuero_ligero_f_s0" if what == "sincopas" else "guerrero_oso_f"
    bpy.ops.wm.open_mainfile(filepath=os.path.join(DIR, "salida", "Armaduras", kit + ".blend"))
    if what == "sinsit":
        for o in bpy.data.objects:
            if o.type == "MESH" and o.data.shape_keys:
                for k in [k for k in o.data.shape_keys.key_blocks if k.name.startswith("Sit_")]:
                    print("quitada", o.name, k.name)
                    o.shape_key_remove(k)
    else:
        ob = next(o for o in bpy.data.objects if o.type == "MESH" and "corse" in o.name)
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        b = BUST_BOX
        gone = [f for f in bm.faces if b["x"][0] < abs(f.calc_center_median().x) < b["x"][1] and b["y"][0] < f.calc_center_median().y < b["y"][1]
                and b["z"][0] < f.calc_center_median().z < b["z"][1]]
        bmesh.ops.delete(bm, geom=gone, context="FACES_ONLY")
        bm.to_mesh(ob.data)
        bm.free()
        print("sincopas: %d faces of %s cut away" % (len(gone), ob.name))
    out = os.path.join(DIR, "salida", "Armaduras", "%s_malo_%s.blend" % (kit, what))
    bpy.ops.wm.save_as_mainfile(filepath=out)
    print("GUARDADO", out)


main()
