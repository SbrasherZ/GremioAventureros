"""The finished female kit on the mature body (called by `femenina_madura.py -- kit`).

Every piece of salida/Armaduras/brazos_f.blend gets Madura_Cadera / Madura_Muslos / Madura_Cara the way the
creator keys got there (femenina_peto.copy_keys): a Surface Deform bound to the body at rest, applied as a shape
key, then blurred along the mesh. Only the new keys are blurred (smooth_keys would blur the old ones again).
Out: salida/madura/kit_f_madura.blend (all three keys at 1, for calidad.py) and docs/galeria/personajes/madura_kit.png.
"""
import os

import bpy
import numpy as np

import armadura_pesada as ap
import armadura_peto as pa
import armadura_piernas as al
import femenina_madura as fm
import femenina_peto as fp
import personajes_galeria as pg

PIECES = ("peto_placas_f", "faldar_f", "pantalon_f", "rodilleras_f", "grebas_f", "hombreras_f", "coderas_f",
          "brazales_f", "casco_f")
ARM_SPREAD_MATURE = 24    # 18 deg (the young body) pushed the bracers 1014 vertices into the wide hips; 22 is clean
ROUNDS = 12      # same blur as femenina_peto.KEY_SMOOTH


def add_body_keys(body, rig):
    P, D, _ = fm.mature_displacements(body, rig)
    for n in fm.KEYS:
        kb = body.shape_key_add(name=n, from_mix=False)
        kb.data.foreach_set("co", (P + D[n]).ravel())
        kb.value = 0.0


def smooth_new(ob, names, rounds=ROUNDS):
    me = ob.data
    n = len(me.vertices)
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    a, b = e[0::2], e[1::2]
    deg = np.bincount(a, minlength=n) + np.bincount(b, minlength=n)
    basis = np.empty(n * 3)
    me.shape_keys.key_blocks[0].data.foreach_get("co", basis)
    for nm in names:
        kb = me.shape_keys.key_blocks[nm]
        co = np.empty(n * 3)
        kb.data.foreach_get("co", co)
        d = (co - basis).reshape(n, 3)
        for _ in range(rounds):
            s = np.zeros_like(d)
            np.add.at(s, a, d[b])
            np.add.at(s, b, d[a])
            d = 0.5 * d + 0.5 * s / np.maximum(deg, 1)[:, None]
        kb.data.foreach_set("co", basis + d.ravel())


def copy_keys(ob, body, rig, names):
    rig.data.pose_position = "REST"
    for n in names:
        body.data.shape_keys.key_blocks[n].value = 0.0
    sd = ob.modifiers.new("follow", "SURFACE_DEFORM")
    sd.target = body
    if not ob.data.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_move_to_index(modifier=sd.name, index=0)
        bpy.ops.object.surfacedeform_bind(modifier=sd.name)
        for n in names:
            body.data.shape_keys.key_blocks[n].value = 1.0
            bpy.context.view_layer.update()
            bpy.ops.object.modifier_apply_as_shapekey(modifier=sd.name, keep_modifier=True)
            k = ob.data.shape_keys.key_blocks[-1]
            k.name, k.value = n, 0.0
            body.data.shape_keys.key_blocks[n].value = 0.0
        bpy.ops.object.modifier_remove(modifier=sd.name)
    rig.data.pose_position = "POSE"
    smooth_new(ob, names)


def prepare():
    bpy.ops.wm.open_mainfile(filepath=fm.KIT)
    for o in bpy.data.objects:
        o.select_set(False)
    body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
    if "Madura_Cadera" not in body.data.shape_keys.key_blocks:
        add_body_keys(body, rig)
    for name in [n for n in PIECES if n in bpy.data.objects]:
        ob = bpy.data.objects[name]
        if ob.data.shape_keys is None and name == "casco_f":
            continue        # the helmet is rigid on Head: only the face key could touch it (checked in the sheet)
        if "Madura_Cadera" in ob.data.shape_keys.key_blocks:
            continue
        copy_keys(ob, body, rig, ["Madura_Cadera", "Madura_Muslos"] if name == "casco_f" else fm.KEYS)
    return body, rig, [bpy.data.objects[n] for n in PIECES if n in bpy.data.objects]


def count(body, objs, label):
    """Piece vertices inside the body (without the arms): the same count the sheets print."""
    print("CHOQUE %-12s" % label, {o.name: al.poke_bare(body, o) for o in objs})


def sheet():
    body, rig, objs = prepare()
    bpy.context.preferences.filepaths.save_version = 0
    fm.set_mature([body] + objs, 1.0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(fm.OUT, "kit_f_madura.blend"))
    fm.set_mature([body] + objs, 0.0)
    import armadura_peto_placas as pp
    pp.review_light()
    lines = [pa.outline(o, pa.OUTLINE[0]) for o in objs] + [pa.outline(body, pa.OUTLINE[1])]
    for md in lines:
        md.show_viewport = False
    body.hide_render = False
    tiles = os.path.join(fm.OUT, "_tiles_kit")
    os.makedirs(tiles, exist_ok=True)
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    rows = []
    for label, v in (("joven", 0.0), ("madura", 1.0)):
        fm.set_mature([body] + objs, v)
        fp.ARM_SPREAD = ARM_SPREAD_MATURE if v else fp.ARM_SPREAD   # the wide hips need the arms further out
        pg.reset_pose(rig)
        pg.pose_arms_down(rig, 1.0)
        bpy.context.view_layer.update()
        count(body, objs, label)
        rows.append([ap.tile(rig, rz, "kit %s %s" % (label, lab), os.path.join(tiles, "%s%d.png" % (label[0], i)),
                             0.86, 1.78) for i, (lab, rz) in enumerate(fm.VIEWS)])
    pg.stitch(rows, os.path.join(pg.GAL, "madura_kit.png"))


def run():
    sheet()
