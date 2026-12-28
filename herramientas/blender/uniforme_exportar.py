"""Exports the school uniform pieces (author 2026-11-25) from their saved .blend to FBX, with ap.verify.

    blender --background --factory-startup --python uniforme_exportar.py [-- uniforme_falda_f ...]

In: salida/Armaduras/<piece>.blend (built by uniforme_arriba.py, uniforme_falda_f.py, uniforme_pantalon_m.py,
uniforme_zapatos.py). Out: salida/Armaduras/<piece>.fbx (copy to Juego/Assets/Resources/Armaduras/ by hand, book 18).
Custom props kept (rareza, pezon) as gotica_casco.export does.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import gotica_casco as gc  # noqa: E402

PIECES = ["uniforme_arriba_f", "uniforme_arriba_dentro_f", "uniforme_falda_f", "uniforme_zapatos_f",
          "uniforme_arriba_m", "uniforme_arriba_dentro_m", "uniforme_pantalon_m", "uniforme_zapatos_m"]


def export_one(name):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
    assert name in bpy.data.objects, (name, [o.name for o in bpy.data.objects])
    piece = bpy.data.objects[name]
    rig = piece.find_armature()
    assert rig is not None, name
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o != piece:
            bpy.data.objects.remove(o)
    # Steps that edit the basis key (the vest pushed over the skirt) leave the vertex positions behind; the FBX writes
    # those as the rest mesh and every key carried the push, so each creator bar in Unity added it again (the vest
    # opened like a ruffle, author 2026-11-25). The rest mesh is the basis key.
    me = piece.data
    if me.shape_keys:
        lag = max((v.co - k.co).length for v, k in zip(me.vertices, me.shape_keys.reference_key.data))
        me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
        me.update()
        print("%s: vertices put on the basis key (were up to %.1f mm off)" % (name, lag * 1000))
    fbx = os.path.join(ap.OUT, name + ".fbx")
    gc.export(rig, [piece], fbx)
    ap.verify(fbx, [name])
    o = bpy.data.objects[name]
    keys = [k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else []
    print("verify %s: rareza %s, pezon %s, keys %d (bust %d, pezon %d, sit %s), colour %s" % (
        name, o.get("rareza"), o.get("pezon"), len(keys), sum(k.startswith("Bust") for k in keys),
        sum(k.startswith("Pezon") for k in keys), [k for k in keys if k.startswith("Sit")],
        [c.name for c in o.data.color_attributes]))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for n in args or PIECES:
        export_one(n)
