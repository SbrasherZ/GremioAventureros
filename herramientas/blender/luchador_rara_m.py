"""Rare Brawler cloth set "de la Grulla Carmesi", MAN (luchador_rara_m.py):
reuses luchador_comun_m's male cut and luchador_rara_hydrogen's baked 2K crimson/ivory/gold materials:
deep crimson crossed sleeveless jacket with ivory collar/trim, gold crane embroidery on the back and wooden beads;
crimson wide sash with gold-embroidered swallow-tail ends; dark charcoal wide trousers tied at the shin with gold cord;
crimson arm wraps with gold cord; straw sandals with crimson straps and gold cord.

    blender -b --factory-startup --threads 2 --python luchador_rara_m.py -- [rapido] [sin_hojas] [sin_exportar]
    python luchador_rara_m.py hojas
"""
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_luchador_rara_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "luchador_rara_m")
KIT = os.path.join(OUT, "luchador_rara_m.blend")
HEIGHT = 1.80
SHEET_PX, DETAIL_PX = 600, 900
RARITY = "Raro"
SETNAME = "de la Grulla Carmesi"


def mats_rara():
    import luchador_rara_hydrogen as lrh
    M = lrh.mats()
    # Map the 12 slots 0..11 of luchador_grulla to luchador_rara_* baked materials
    return [
        M[lrh.JACKET],       # 0: JACKET -> luchador_rara_chaqueta
        M[lrh.COLLAR],       # 1: COLLAR -> luchador_rara_cuello_plumas
        M[lrh.SASH],         # 2: SASH -> luchador_rara_faja
        M[lrh.PANTS],        # 3: PANTS -> luchador_rara_calzon (dark charcoal)
        M[lrh.WRAP],         # 4: WRAP -> luchador_rara_venda
        M[lrh.WOOD],         # 5: WOOD -> luchador_rara_madera
        M[lrh.STRAW],        # 6: STRAW -> luchador_rara_paja
        M[lrh.GOLD_CORD],    # 7: CORD -> luchador_rara_cordon_oro
        M[lrh.CRANE],        # 8: CRANE -> luchador_rara_grulla_pecho
        M[lrh.TAIL],         # 9: TAIL -> luchador_rara_faja_plumas
        M[lrh.HEM],          # 10: HEM -> luchador_rara_marfil
        M[lrh.SEAM],         # 11: SEAM -> luchador_rara_costura
    ]


def apply_mats(obs):
    M = mats_rara()
    for o in obs:
        for i in range(min(len(o.data.materials), len(M))):
            o.data.materials[i] = M[i]


def export_piece(objname, outname):
    import bpy
    import armadura_pesada as ap
    import gotica_casco as gc
    import luchador_grulla as gr
    at = gr.at
    bpy.ops.wm.open_mainfile(filepath=KIT)
    ob = bpy.data.objects[objname]
    rig = ob.find_armature()
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
        bpy.data.objects.remove(o)
    me = ob.data
    ob.name = me.name = outname
    if me.shape_keys:
        me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
        for kb in me.shape_keys.key_blocks:
            kb.value = 0.0
    me.update()
    out = [ob]
    if "piernas" in outname:
        ca = me.color_attributes.get(at.FREE_ATTR)
        lib = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
        sel = [any(lib[v] > 0 for v in q.vertices) for q in me.polygons]
        if any(sel) and not all(sel):
            bpy.context.view_layer.objects.active = ob
            for o in bpy.context.selected_objects:
                o.select_set(False)
            ob.hide_set(False)
            ob.select_set(True)
            ob.active_shape_key_index = 0
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_mode(type="FACE")
            bpy.ops.mesh.select_all(action="DESELECT")
            bpy.ops.object.mode_set(mode="OBJECT")
            me.polygons.foreach_set("select", sel)
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.separate(type="SELECTED")
            bpy.ops.object.mode_set(mode="OBJECT")
            new = next(o for o in bpy.context.selected_objects if o != ob)
            new.name = new.data.name = outname.replace("_rara", "_tela_rara")
            out.append(new)
    for o in out:
        used = {q.material_index for q in o.data.polygons}
        for i in reversed(range(len(o.data.materials))):
            if i not in used:
                o.data.materials.pop(index=i)
        o.data.calc_loop_triangles()
        print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (
            o.name, len(o.data.loop_triangles), len(o.data.vertices),
            len(o.data.shape_keys.key_blocks) - 1 if o.data.shape_keys else 0, [m.name for m in o.data.materials]))
    fbx = os.path.join(OUT, outname + ".fbx")
    gc.export(rig, out, fbx)
    ap.verify(fbx, [o.name for o in out])
    shutil.copyfile(fbx, os.path.join(gr.GAME, outname + ".fbx"))
    sys.stdout.flush()


def _chest_tag(pauldrons, beads, skirt):
    p = {2: "p2", 1: "p1L", -1: "p1R", 0: "p0"}[pauldrons]
    return f"{p}_{'c' if beads else 'l'}_{'f' if skirt else 'm'}"


LOOKS = (
    (2, True, True, "cola"),
    (1, False, True, "pico"),
    (0, True, False, "recta"),
    (2, False, False, "cola"),
    (-1, True, True, "recta"),
    (0, False, True, "pico"),
    (2, True, False, "pico"),
    (1, False, False, "cola"),
)


def export_all():
    for k, (pa, be, sk, end) in enumerate(LOOKS):
        export_piece("luchador_pecho_m_" + _chest_tag(pa, be, sk), f"luchador_pecho_rara_s{k}_m")
        export_piece("luchador_piernas_m_" + end, f"luchador_piernas_rara_s{k}_m")
    export_piece("luchador_vendas_m_rara", "luchador_vendas_rara_m")
    export_piece("luchador_sandalias_m_rara", "luchador_sandalias_rara_m")


def hojas_pillow():
    import luchador_comun_m as lcm
    from taller import entrega
    os.makedirs(SHEET_DIR, exist_ok=True)
    t = lambda n: os.path.join(TILES, n + ".png")  # noqa: E731
    v = [x[0] for x in lcm.MAIN_VIEWS]
    H = SHEET_PX * 1650 // 1000
    entrega.tablero([[t(x) for x in v[:5]]], os.path.join(SHEET_DIR, "hoja.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[5:10]]], os.path.join(SHEET_DIR, "poses.jpg"), SHEET_PX, H)
    d = [x[0] for x in lcm.DETAIL_VIEWS]
    entrega.tablero([[t(x) for x in d[:3]], [t(x) for x in d[3:]]], os.path.join(SHEET_DIR, "primeros_planos.jpg"), DETAIL_PX // 2, DETAIL_PX // 2)
    ks = list(range(len(LOOKS)))
    filas = [[t(f"s{k}_{w}") for k in ks[r:r + 2] for w in ("f", "34")] for r in range(0, len(ks), 2)]
    labs = [[x for k in ks[r:r + 2] for x in (f"s{k}: {_chest_tag(*LOOKS[k][:3])} / {LOOKS[k][3]}", None)] for r in range(0, len(ks), 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "semillas.jpg"), 480, 480 * 1100 // 1000, etiquetas=labs)


def _join_into(base, extra):
    import bpy
    for o in bpy.context.selected_objects:
        o.select_set(False)
    base.hide_set(False)
    extra.hide_set(False)
    base.select_set(True)
    extra.select_set(True)
    bpy.context.view_layer.objects.active = base
    bpy.ops.object.join()


def add_pauldrons(ctx, chest_ob, mode):
    if mode == 0:
        return
    import banador_f as bf
    import cuero_juegos as cj
    from taller import tela
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    nk = next((n for n in ("Jaw_Wide", "Nose_Long", "Eyes_Big", "Ears_Long") if n in ctx.body.data.shape_keys.key_blocks), None)
    keys = tela.llaves(ctx) + ([nk] if nk else [])
    base_cfg = dict(r=0.088, drop=0.018, lens=(0.175, 0.130, 0.085), zig=(5, 0.004, "pico"),
                    ease=0.011, step=0.0042, rachis=False, studs=3, flare=0.016)
    sides = (-1, 1) if mode == 2 else (mode,)
    layers, decos = [], []
    for s in sides:
        S = dict(base_cfg, side=s, stud=lambda D, run: [D.stud(i, 0.0040, 0.0026, 7) for i in run])
        a, b = cj.shoulder(C, skin, NP, S)
        layers += a
        decos += b
    # Align material slots with luchador_grulla's 0..11 so apply_mats maps everything cleanly
    p_ob = cj.piece("luchador_hombreras_tmp", "luchador_rara_m", ctx.body, ctx.rig, skin, layers, decos, keys)
    mats_12 = list(chest_ob.data.materials[:12])
    while len(p_ob.data.materials) < len(mats_12):
        p_ob.data.materials.append(None)
    for i, m in enumerate(mats_12):
        p_ob.data.materials[i] = m
    _join_into(chest_ob, p_ob)


def add_bracers(ctx, arms_ob):
    import banador_f as bf
    import cuero_juegos as cj
    import luchador_grulla as gr
    from taller import tela
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    nk = next((n for n in ("Jaw_Wide", "Nose_Long", "Eyes_Big", "Ears_Long") if n in ctx.body.data.shape_keys.key_blocks), None)
    keys = tela.llaves(ctx) + ([nk] if nk else [])
    bracers = [cj.layer(skin, C, cj.cut_arm(C, dict(s0=0.18, s1=0.68, side=s)), 0.0068, NP, mats=(0, 7), trim=0.004)
               for s in (-1, 1)]
    b_ob = cj.piece("luchador_brazal_tmp", "luchador_rara_m", ctx.body, ctx.rig, skin, bracers, [], keys)
    mats_12 = list(arms_ob.data.materials[:12])
    while len(b_ob.data.materials) < len(mats_12):
        b_ob.data.materials.append(None)
    for i, m in enumerate(mats_12):
        b_ob.data.materials[i] = m
    _join_into(arms_ob, b_ob)


def build_chest(ctx, pauldrons, beads, skirt):
    import luchador_comun_m as lcm
    import luchador_grulla as gr
    from taller import tela
    tag = _chest_tag(pauldrons, beads, skirt)
    nk = lcm.null_key(ctx.body)
    keys = tela.llaves(ctx) + ([nk] if nk else [])
    with lcm.lifted(ctx, beads, "cola"):
        gr.CHEST_PARTS = dict(cord=skirt, skirt=skirt, beads=beads)
        gr.Z_CORD = ctx.C.M["crotch"] + (0.172 if skirt else 0.126)
        ob = gr.chest(ctx.C, ctx.body, ctx.rig, ctx.skin, keys)
        ob.name = ob.data.name = "luchador_pecho_m_" + tag
        own = np.zeros(len(ob.data.vertices))
        ob.data.attributes["propio"].data.foreach_get("value", own)
        ob.data.calc_loop_triangles()
        mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
        gr.lighten(ob, ctx.rig, mine + gr.JACKET_TRIS)
        if nk:
            gr.settle_keys(ob, nk)
        gr.embroider(ob)
    add_pauldrons(ctx, ob, pauldrons)
    return ob


def main(args):
    import bpy
    import custodia_sanador_m as cm
    import luchador_comun_m as lcm
    from taller import contexto, entrega
    os.makedirs(TILES, exist_ok=True)
    if "solo_exportar" in args:
        return export_all()
    lcm.RARITY = RARITY
    ctx = contexto.Ctx("m")
    entrega.luz()
    obs = {
        "vendas": lcm.build(ctx, "arms", "rara"),
        "sandalias": lcm.build(ctx, "feet", "rara"),
    }
    add_bracers(ctx, obs["vendas"])
    for end in ("cola", "pico", "recta"):
        obs["piernas_" + end] = lcm.build(ctx, "legs", end, end=end)
    for pa, be, sk, _ in LOOKS:
        tag = _chest_tag(pa, be, sk)
        if "pecho_" + tag not in obs:
            obs["pecho_" + tag] = build_chest(ctx, pa, be, sk)
    for o in obs.values():
        o["rareza"], o["juego"] = RARITY, SETNAME
    apply_mats(obs.values())
    bpy.ops.wm.save_as_mainfile(filepath=KIT, copy=True)
    print("GUARDADO", KIT)
    if "sin_hojas" not in args:
        wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
        ctx.body.hide_render = False
        def wear(k):
            pa, be, sk, end = LOOKS[k]
            on = [obs["vendas"], obs["sandalias"], obs["pecho_" + _chest_tag(pa, be, sk)], obs["piernas_" + end]]
            for o in obs.values():
                o.hide_render = o not in on
            ctx.pieces = on
        wear(0)
        quick = "rapido" in args
        for nm, pose, rz, pv, oz, b in lcm.MAIN_VIEWS:
            if quick and nm not in ("frente", "34", "espalda", "p_guardia", "p_sentada", "b100_34"):
                continue
            entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, b=b, altura=HEIGHT)
        for nm, pose, rz, pv, oz in () if quick else lcm.DETAIL_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, pose=pose, altura=HEIGHT)
        for k in range(0 if quick else len(LOOKS)):
            wear(k)
            for nm, rz in (("f", 0), ("34", 30)):
                entrega.toma(ctx, os.path.join(TILES, f"s{k}_{nm}.png"), rz, 0.56, 1.22, 480, altura=HEIGHT)
        for h in wig or ():
            h.hide_render = True
        ctx.set_pose("abajo", 0)
    if "sin_exportar" not in args:
        export_all()


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
