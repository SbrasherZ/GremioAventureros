"""The female kit on the "Busto" bar's chain (2026-11-24): runs in the author's Blender (MCP) or in the background.

    exec(open(r"E:\\GremioAventureros\\herramientas\\blender\\femenina_busto_kit.py").read()); run(["save", "export"])

Opens salida/Armaduras/brazos_f.blend, puts in the regenerated humano_f (salida/Personajes/humano_f.blend: denser
bust, Bust_15/35/55/75/Bust_Max) and gives every piece the chain keys the way a new build would
(femenina_peto.copy_chain: the peto bound without its own cup domes; rigid rivets). Only the peto moves with them
(measured at Bust_Max: peto 107 mm, hombreras 0.5, every other piece 0; the bust never goes below z 1.10, so
skirts and stockings hanging under the peto edge are untouched): only peto_placas_f is exported.
`save` rewrites brazos_f.blend with the new body; `export` writes peto_placas_f .blend/.fbx and the big-bust
variants (femenina_peto.BUST_VARIANTS: peto_media_copa_f, peto_corse_f), built on the saved kit.
"""
import os
import sys

DIR = r"E:\GremioAventureros\herramientas\blender"
if DIR not in sys.path:
    sys.path.insert(0, DIR)

import bpy  # noqa: E402

import armadura_pesada as ap  # noqa: E402  (OUT, verify)
import femenina_peto as fp  # noqa: E402  (copy_chain, cup_lift, smooth_keys, rigid_islands, build_bust_variant)
import personajes_galeria as pg  # noqa: E402

KIT = os.path.join(ap.OUT, "brazos_f.blend")
BODY = os.path.join(DIR, "salida", "Personajes", "humano_f.blend")
EXPORT = ("peto_placas_f",)


def swap_body():
    """The kit's humano_f replaced by the regenerated one, on the kit's rig."""
    old, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
    with bpy.data.libraries.load(BODY, link=False) as (_, dst):
        dst.objects = ["humano_f"]
    new = dst.objects[0]
    for c in old.users_collection:
        c.objects.link(new)
    new.parent, new.matrix_parent_inverse = rig, old.matrix_parent_inverse.copy()
    new.matrix_world = old.matrix_world.copy()
    for m in new.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    hide = old.hide_render
    bpy.data.objects.remove(old)
    new.name, new.hide_render = "humano_f", hide
    for o in [o for o in bpy.data.objects if o.type == "ARMATURE" and o is not rig and not o.children]:
        bpy.data.objects.remove(o)      # the body's own rig comes along with it
    return new, rig


def prepare():
    bpy.ops.wm.open_mainfile(filepath=KIT)
    for o in bpy.data.objects:
        o.select_set(False)
    body, rig = swap_body()
    for ob in [o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("_f") and o is not body]:
        kb = ob.data.shape_keys.key_blocks if ob.data.shape_keys else {}
        if "Bust_Max" in kb or ob.data.shape_keys is None:
            continue
        fp.copy_chain(ob, body, rig, flat=fp.cup_lift(ob) if ob.name == fp.NAME else None)
        fp.smooth_keys(ob, names=fp.BUST_CHAIN)       # only the new keys: the old ones are blurred already
        fp.rigid_islands(ob)
    return body, rig


def build_variant(name):
    """On the open kit: the big-bust peto `name`, the body at rest with every key off. pp.world_uv's edit mode
    also reprojected the body's UVs in the author's Blender (skin in patches): every other mesh keeps its UVs."""
    body, rig = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
    pg.reset_pose(rig)
    for k in body.data.shape_keys.key_blocks:
        k.value = 0.0
    saved = {}
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        for uv in o.data.uv_layers:
            a = [0.0] * (len(uv.data) * 2)
            uv.data.foreach_get("uv", a)
            saved[(o.name, uv.name)] = a
        o.select_set(False)
    if name in fp.BUST_VARIANTS:
        ob = fp.build_bust_variant(body, rig, name)
    else:               # the closed peto itself, rebuilt in place (its old object goes)
        old = bpy.data.objects.get(name)
        if old:
            bpy.data.objects.remove(old)
        ob = fp.build(body, rig)
        ob["rareza"] = fp.RARITY
    for (on, un), a in saved.items():
        bpy.data.objects[on].data.uv_layers[un].data.foreach_set("uv", a)
    return ob


def export_piece(name):
    import gotica_casco as gc     # its export keeps custom props (rareza)
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o.name not in (name, "humano_f"):
            bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
    fbx = os.path.join(ap.OUT, name + ".fbx")
    rig = bpy.data.objects["humano_f_rig"]
    over = dict(active_object=rig, object=rig)
    wm = bpy.context.window_manager
    if wm.windows:      # the author's Blender (MCP): mode_set needs a window and a 3D view to poll
        win = wm.windows[0]
        area = next((a for a in win.screen.areas if a.type == "VIEW_3D"), None)
        over.update(window=win, screen=win.screen)
        if area:
            over.update(area=area, region=next(r for r in area.regions if r.type == "WINDOW"))
    bpy.context.view_layer.objects.active = rig
    with bpy.context.temp_override(**over):
        gc.export(rig, [bpy.data.objects[name]], fbx)
    ap.verify(fbx, [name])


def run(args=()):
    if "peto" in args:          # the closed peto rebuilt on the kit (a change in femenina_peto), kit saved, exported
        bpy.ops.wm.open_mainfile(filepath=KIT)
        build_variant(fp.NAME)
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
        export_piece(fp.NAME)
        return
    if "variants" in args:      # only the big-bust petos, from the kit already saved with the new body
        for name in fp.BUST_VARIANTS:
            bpy.ops.wm.open_mainfile(filepath=KIT)
            build_variant(name)
            export_piece(name)
        return
    prepare()
    if "save" in args or "export" in args:     # the export reopens the saved kit
        bpy.ops.wm.save_as_mainfile(filepath=KIT)
    if "export" in args:
        for name in EXPORT:
            bpy.ops.wm.open_mainfile(filepath=KIT)
            export_piece(name)
        for name in fp.BUST_VARIANTS:
            bpy.ops.wm.open_mainfile(filepath=KIT)
            build_variant(name)
            export_piece(name)


if __name__ == "__main__":
    run(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
