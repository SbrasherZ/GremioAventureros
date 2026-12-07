"""Deliberately broken copies of the approved Knight kit, to calibrate the plate limits (TALLER.md 7d): the bench must pass the kit and fail these.

    blender -b --threads 2 --factory-startup --python taller_malo_placas.py -- sinllaves|hundida|despegada [kit=salida/Armaduras/placas_caballero_f.blend]

sinllaves   the kit without its corrective keys (Knee_L/R, Elbow_L/R, Sit_L/R): the cops sink into the joints, the tassets stand out when she sits
hundida     the backplate pushed HUNDE m (12 mm) into the body (every vertex of the chest object behind the spine, between the armholes, along the
            direction to the torso axis, in every key): the plate "pushed 12 mm further into the body"
despegada   the whole chest object pushed OUT 40 mm from the torso axis in every key: a cuirass floating off the body
Writes salida/Armaduras/placas_caballero_f_malo_<what>.blend
"""
import os
import sys

import bpy
import numpy as np

DIR = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
KIT = os.path.join(DIR, "salida", "Armaduras", "placas_caballero_f.blend")
SALE = 0.040                   # m: how far the chest is pushed out (despegada)
HUNDE = 0.012                  # m: how far the backplate is pushed in (12 mm: the bench resolves about +4 mm on the approved 26.7 mm, see LIMITES_OBJETO)
BACK = dict(y_min=0.025, z=(1.08, 1.30), x_max=0.12)     # m: what counts as the backplate in the rest pose: behind y, between the heights, |x| under
KEYS = ("Knee_", "Elbow_", "Sit_")


def main():
    what = next(a for a in ARGS if a in ("sinllaves", "hundida", "despegada"))
    kit = next((a[4:] for a in ARGS if a.startswith("kit=")), KIT)
    bpy.ops.wm.open_mainfile(filepath=kit)
    if what == "sinllaves":
        for o in bpy.data.objects:
            if o.type == "MESH" and o.data.shape_keys:
                for k in [k for k in o.data.shape_keys.key_blocks if k.name.startswith(KEYS)]:
                    print("quitada", o.name, k.name)
                    o.shape_key_remove(k)
    elif what == "despegada":
        ob = next(o for o in bpy.data.objects if o.type == "MESH" and "pecho" in o.name)
        me = ob.data
        for blk in (list(me.shape_keys.key_blocks) if me.shape_keys else [me]):
            data = blk.data if me.shape_keys else me.vertices
            co = np.array([v.co for v in data])
            d = np.stack([co[:, 0], co[:, 1] - 0.045, 0 * co[:, 2]], 1)
            d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9)
            for i, c in enumerate(co + d * SALE):
                data[i].co = c
        print("despegada: %d vertices of %s, %.0f mm out" % (len(me.vertices), ob.name, SALE * 1000))
    else:
        ob = next(o for o in bpy.data.objects if o.type == "MESH" and "pecho" in o.name)
        me = ob.data
        rest = np.array([v.co for v in (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices)])
        b = BACK
        m = (rest[:, 1] > b["y_min"]) & (rest[:, 2] > b["z"][0]) & (rest[:, 2] < b["z"][1]) & (np.abs(rest[:, 0]) < b["x_max"])
        d = np.stack([rest[:, 0], rest[:, 1] - 0.045, 0 * rest[:, 2]], 1)       # towards the torso axis (centre y 0.045 mid-torso)
        d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9)
        for blk in (list(me.shape_keys.key_blocks) if me.shape_keys else [me]):
            data = blk.data if me.shape_keys else me.vertices
            for i in np.nonzero(m)[0]:
                data[i].co = np.array(data[i].co) - d[i] * HUNDE
        print("hundida: %d vertices of %s, %.1f mm" % (m.sum(), ob.name, HUNDE * 1000))
    out = os.path.join(DIR, "salida", "Armaduras", "placas_caballero_f_malo_%s.blend" % what)
    bpy.ops.wm.save_as_mainfile(filepath=out)
    print("GUARDADO", out)


main()
