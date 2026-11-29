"""Arming bodice under the woman's big-bust plates (peto_corse_f, peto_media_copa_f): black leather that covers the bust and
the torso between the gorget and the corset plate, moderate neckline (author, 2026-11-28: the corset variant on a bust
of 70+ showed gorget, pauldrons, the bra and a bare belly: «no tan abierta»; the bare one stays as a very rare roll).

    blender --background --factory-startup --python femenina_jubon_armar.py -- [quick] [nosheet] [export]

Leather, not steel: it may follow a big bust (book 20.10: steel may not). cuero_ligero's sheet of leather out of the skin
(every body key is the same mix of skin vertices), so it carries the bust chain, the nipple and the creator's keys.
Out: salida/Armaduras/jubon_armar_f.blend (.fbx with export), tiles in salida/Armaduras/_tiles_cuero_ligero (ja_*).
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import cuero_ligero as cl  # noqa: E402

bf, ap, pg, pp = cl.bf, cl.ap, cl.pg, cl.pp

NAME = "jubon_armar_f"
# cuero_ligero's corset cut, in bust heights over the crotch: the neckline dips to 1.12 between the breasts (2-3 cm of
# cleavage at most), 1.24 over them, wide straps up under the gorget; down to 0.52, under the corset plate's top edge
SPEC = dict(name=NAME, ease=0.0032, over=False, seams=dict(princess=True, side=True), side_panel=False,
            cut=("corset", dict(dip=1.12, cup=1.24, side=1.16, back=1.20, bot=0.52, point=0.0, strap=0.060, strap_x=1.05)))
TONE = "negro"      # the kit's black under-armour clothes (book 12)
PLATES = ("peto_corse_f", "hombreras_f")    # shown over it on the sheet


def append_plate(name, rig):
    """A plate of the kit out of its own .blend, put on this scene's rig."""
    with bpy.data.libraries.load(os.path.join(ap.OUT, name + ".blend")) as (src, dst):
        dst.objects = [n for n in src.objects if n.startswith(name.rsplit("_", 1)[0])]
    out = []
    for ob in dst.objects:
        if ob.type != "MESH":
            continue
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = rig
        for m in ob.modifiers:
            if m.type == "ARMATURE":
                m.object = rig
        out.append(ob)
    return out


def main(args):
    cl.RARITY = "Comun"
    body, rig = pg.open_sex("f")
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, "f")
    kb = body.data.shape_keys.key_blocks
    keys = ([k.name for k in kb if k.name.startswith("Bust")] + ["Weight_Heavy"]) if "quick" in args else True
    ob = cl.chest(C, body, rig, skin, SPEC, TONE, keys)
    ob["juego"] = ""        # part of the plate kit, not of the leather sets
    kit = os.path.join(ap.OUT, NAME + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=kit)
    cl.measure(body, rig, skin, [ob], "f", C)
    if "nosheet" not in args:
        plates = [o for n in PLATES for o in append_plate(n, rig)]
        body.hide_render = False
        bf.hide_under(body)
        pp.review_light()
        bpy.context.scene.render.resolution_percentage = 200
        for bar in (70, 100):
            cl.set_keys([body, ob] + plates, cl.BAR[bar])
            pg.reset_pose(rig)
            cl.fp.arms_down(rig, 1.0)
            for label, rz in (("frente", 0), ("tc", -35), ("perfil", -90), ("espalda", 180)):
                ap.tile(rig, rz, "jubon busto %d %s" % (bar, label), os.path.join(cl.TILES, "ja_%d_%s.png" % (bar, label)),
                        0.70 * 1.70, 0.46 * 1.70)
        for o in plates:
            print("placa %s dentro del jubon: %d vertices" % (o.name, inside_of(o, ob)))
    if "export" in args:
        cl.export(kit, [NAME])


def inside_of(plate, ob):
    """Plate vertices behind the bodice's surface (the bodice has to stay under the plates)."""
    dg = bpy.context.evaluated_depsgraph_get()
    eo = ob.evaluated_get(dg)
    me = eo.to_mesh()
    me.calc_loop_triangles()
    P = np.array([v.co for v in me.vertices])
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    eo.to_mesh_clear()
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T])
    N = bf.vnormals(P, T)
    ep = plate.evaluated_get(dg)
    bad = 0
    for v in ep.to_mesh().vertices:
        loc, _, k, _ = bvh.find_nearest(v.co, 0.02)
        if loc is not None and (v.co - loc) @ Vector(N[T[k]].sum(0)) < -0.0015:
            bad += 1
    ep.to_mesh_clear()
    return bad


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
