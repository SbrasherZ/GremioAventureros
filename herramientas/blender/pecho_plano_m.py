"""The man's flat, smaller pec (author 2026-12-07: «pectoral plano y menor»), applied to the built male bodies without rebuilding them.

personajes_vroid.py now builds the man's Chest_Big / Weight_Heavy / Muscle_High with the flat plate field `pecs_m` instead of the
round `pecs`. This swaps that part of the three keys in the bodies already built (the rest of every key, and the other 100+ keys of
the controls body, stay as they are):
    salida/Personajes/humano_m.blend            what the armour scripts and the taller fit on
    salida/madura/humano_m_controles.blend/.fbx what Unity uses (Juego/Assets/Resources/Personajes/humano_m.fbx: copy it by hand)
A copy of each is kept as *_pre_pecho.blend. The old pec part must be found in the key (checked to PEC_CHECK_MM) or nothing is written.

    blender -b --factory-startup --python pecho_plano_m.py -- aplicar
    blender -b --factory-startup --python pecho_plano_m.py -- brazos     the man's Muscle_High: arms with muscle (see BRAZOS_*)
    blender -b --factory-startup --python pecho_plano_m.py -- foto=<tag> [blend=<path>]    tiles of the bare body (base, pesada, max chest)
"""
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import personajes_vroid as pv  # noqa: E402

H = 1.80
BODIES = (os.path.join(pv.OUT, "humano_m.blend"), os.path.join(HERE, "salida", "madura", "humano_m_controles.blend"))
SWAP = {"Chest_Big": (0.30, 0.30), "Weight_Heavy": (0.10, 0.10), "Muscle_High": (0.35, 0.24)}   # key: (old `pecs` coef, new `pecs_m` coef)
PEC_CHECK_MM = 0.5          # the old pec part must match the key this closely (Chest_Big is only that field)
# author 2026-12-07: at the max the arms had no muscle and the body only widened. The man's Muscle_High swaps its round arm and
# shoulder inflation for masculino_leve's Strength_Mass (biceps, triceps, deltoid cap, forearm from a thin elbow, a little upper back
# and trapezius); its thighs, calves, neck and pec plate stay. Weight_Heavy (the fat body) is not touched.
LEVE = os.path.join(HERE, "salida", "madura", "humano_m_leve.blend")
MUSCLE_OLD = {"upperarms": 0.25, "forearms": 0.18, "shoulders": 0.35}     # what is taken out of Muscle_High (personajes_vroid KEYS_BODY)
MUSCLE_KEEP = {"thighs": 0.12, "calves": 0.15, "neck": 0.15}              # ... and what stays, with the pec plate
STRENGTH_SHARE = 2.0        # Strength_Mass x this is the new arm part (1.0, the leve sheet's max, read as no muscle at the max: 15 mm)
BASIS_CHECK_MM = 0.01       # the leve body's basis must be the same mesh
TILES = os.path.join(HERE, "salida", "Armaduras", "_tiles_custodia_mt")
SHOTS = (("base", {}), ("musculoso", {"Muscle_High": 1.0}), ("gordo", {"Weight_Heavy": 1.0}), ("pecho_max", {"Weight_Heavy": 1.0, "Chest_Big": 1.0}))


def patch(path):
    bpy.ops.wm.open_mainfile(filepath=path)
    obj, arm = bpy.data.objects["humano_m"], bpy.data.objects["humano_m_rig"]
    P, F, _ = pv.fields(obj, arm, "m", H)
    kb = obj.data.shape_keys.key_blocks
    err = np.abs(np.array([v.co for v in kb["Chest_Big"].data]) - P - SWAP["Chest_Big"][0] * F["pecs"]).max() * 1000
    print("@@ %s: old Chest_Big vs 0.30 pecs: %.3f mm" % (os.path.basename(path), err))
    assert err < PEC_CHECK_MM, "the key is not the old pec field: nothing written"
    for name, (old, new) in SWAP.items():
        co = np.array([v.co for v in kb[name].data])
        D = new * F["pecs_m"] - old * F["pecs"]
        kb[name].data.foreach_set("co", (co + D).ravel())
        print("@@ %s: pec part %.1f -> %.1f mm max" % (name, 1000 * np.linalg.norm(old * F["pecs"], axis=1).max(),
                                                      1000 * np.linalg.norm(new * F["pecs_m"], axis=1).max()))
    shutil.copy2(path, path.replace(".blend", "_pre_pecho.blend"))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=path)
    if "controles" in path:
        keys = [k.name for k in kb]
        head_z = arm.data.bones["Head"].head_local.z
        for o in bpy.data.objects:
            o.select_set(False)
        bpy.context.view_layer.objects.active = arm
        arm.select_set(True)
        fbx = path.replace(".blend", ".fbx")
        pv.export(obj, arm, fbx)
        print("@@ check:", pv.verify(fbx, "m", H, keys, "humano_m_piel", head_z))


def fotos(tag):
    import custodia_sanador_m as cm
    from taller import contexto, entrega
    ctx = contexto.Ctx("m")
    entrega.luz()
    cm._paint_civil_trousers(ctx.body)
    cm._attach_sheet_hair(ctx.body, ctx.rig)
    ctx.body.hide_render = False
    ctx.pieces = []
    for name, keys in SHOTS:
        ctx.bust = lambda b, keys=keys: keys         # toma -> set_pose sets the body keys from ctx.bust
        for view, rz in (("frente", 0), ("34", 30)):     # the whole body: the author reads a change on the whole character
            entrega.toma(ctx, os.path.join(TILES, "cuerpo_%s_%s_%s.png" % (tag, name, view)), rz, 0.56, 1.22, 600, altura=H)


def brazos():
    bpy.ops.wm.open_mainfile(filepath=LEVE)
    ob = bpy.data.objects["humano_m"]
    kb = ob.data.shape_keys.key_blocks
    B = np.array([v.co for v in kb[0].data])
    SM = STRENGTH_SHARE * (np.array([v.co for v in kb["Strength_Mass"].data]) - B)
    for path in BODIES:
        bpy.ops.wm.open_mainfile(filepath=path)
        obj, arm = bpy.data.objects["humano_m"], bpy.data.objects["humano_m_rig"]
        P, F, _ = pv.fields(obj, arm, "m", H)
        assert np.abs(P - B).max() * 1000 < BASIS_CHECK_MM, "the leve body is not the same mesh"
        k = obj.data.shape_keys.key_blocks["Muscle_High"]
        co = np.array([v.co for v in k.data])
        expect = P + sum(c * F[f] for f, c in {**MUSCLE_OLD, **MUSCLE_KEEP}.items()) + SWAP["Muscle_High"][1] * F["pecs_m"]
        err = np.abs(co - expect).max() * 1000
        print("@@ %s: Muscle_High vs its fields: %.3f mm" % (os.path.basename(path), err))
        assert err < PEC_CHECK_MM, "Muscle_High is not what personajes_vroid + pecho_plano made: nothing written"
        new = co - sum(c * F[f] for f, c in MUSCLE_OLD.items()) + SM
        k.data.foreach_set("co", new.ravel())
        print("@@ Muscle_High arms: old %.1f mm -> new %.1f mm max" % (1000 * np.linalg.norm(sum(c * F[f] for f, c in MUSCLE_OLD.items()), axis=1).max(),
                                                                       1000 * np.linalg.norm(SM, axis=1).max()))
        shutil.copy2(path, path.replace(".blend", "_pre_brazos.blend"))
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=path)
        if "controles" in path:
            for o in bpy.data.objects:
                o.select_set(False)
            bpy.context.view_layer.objects.active = arm
            arm.select_set(True)
            pv.export(obj, arm, path.replace(".blend", ".fbx"))


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "aplicar" in a:
        for b in BODIES:
            patch(b)
    if "brazos" in a:
        brazos()
    tag = next((x[5:] for x in a if x.startswith("foto=")), None)
    if tag:
        fotos(tag)
