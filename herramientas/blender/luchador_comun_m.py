"""Common Brawler cloth set, MAN: the woman's "de la Grulla" builders (luchador_grulla.py) run on his body with her heights lifted to his,
less fan service and firmer than hers (author's line for men's sets): the crossed sleeveless jacket goes down to the waist and is tucked
under the sash (no bare midriff, no jacket skirt, no underbust cord), a little higher crossing; wide trousers tied on the shin, the sash with
its knot and two ends, wraps from the knuckles to the elbow, straw sandals. Same cloths, maps and material names as hers (Unity dyes them).

    blender -b --factory-startup --threads 2 --python luchador_comun_m.py -- [solo=pecho,piernas,...] [sin_hojas] [sin_exportar]
        default        build every variant, tiles, save salida/Armaduras/luchador_m.blend, export the 8 seeds
        solo_exportar  only the FBX (and maps) from the saved kit; solo_mapas: only her Unity maps, into salida/Armaduras/luchador_m/texturas
        solo=pecho,... kit   rebuild those pieces inside the saved kit; solo_hojas: the tiles from the saved kit
    python luchador_comun_m.py hojas     (Pillow: the gallery sheets from the tiles)

Variants (seeds keep the cloth; they change accessories and cut): the jacket with or without the wooden beads, the sash's ends cut
pointed, straight or swallow-tailed, palette 0..3 (luchador_grulla.PAL). Objects in the kit: luchador_pecho_m_{cuentas,liso},
luchador_piernas_m_{pico,recta,cola}, luchador_vendas_m, luchador_sandalias_m. FBX: luchador_{pecho,piernas}_grulla_s<k>_m (+ the
`_tela_` mesh of what hangs, like hers) and luchador_{vendas,sandalias}_grulla_m, into salida/Armaduras (not into Unity).
"""
import contextlib
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_luchador_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "luchador_hombre")
KIT = os.path.join(OUT, "luchador_m.blend")
HEIGHT = 1.80                     # m: his height (sheet pivots and ortho are fractions of it)
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 900, 480
RARITY = "Común"

# ------------------------------------------------------------------ his cut (her numbers in luchador_grulla.py)
JACKET_TUCK = 0.126       # m over his crotch: the jacket's cord line, its cut 6 mm under it, inside the sash (crotch +0.070..+0.166)
V_RAISE = 0.022           # m: his neckline crosses higher than hers (less open)
V_W_M = 0.072             # m: half width of the V at the shoulder (hers 0.066): a wider neck
BEAD_SCALE = 1.10         # his ring of beads round a wider neck and over wider collarbones
RAD_SCALE = 1.06          # his trousers' radii (wider thighs)
JACKET_TRIS_M = 11000     # his jacket is longer than hers (hers 9300 with the skirt)
TAILS = dict(pico=(0.46, 0.39), recta=(0.50, 0.36), cola=(0.44, 0.38))     # m: the sash's two ends per cut (hers 0.37-0.52)
LEAN = (0.36, -0.50)
BEAD = 0.0070             # m: bead radius (hers 0.0058-0.0074)

CHESTS = ("cuentas", "liso")
LEGS = ("pico", "recta", "cola")
LOOKS = ((0, "cuentas", "pico"), (1, "liso", "recta"), (2, "cuentas", "cola"), (3, "liso", "pico"),      # (palette, chest, sash end); s0 the base
         (1, "cuentas", "recta"), (2, "liso", "pico"), (3, "cuentas", "cola"), (0, "liso", "cola"))
LABELS_ES = dict(cuentas="cuentas", liso="sin cuentas", pico="puntas en pico", recta="puntas rectas", cola="puntas en cola")
PAL_ES = ("verde azulado y rojo", "ciruela y ocre", "verde y castaño", "crudo y negro")


def look(k):
    p, c, l_ = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), pal=p, chest=c, legs=l_)


def label_es(c):
    return "s%d: %s / %s / %s" % (c["k"], PAL_ES[c["pal"]], LABELS_ES[c["chest"]], LABELS_ES[c["legs"]])


def var(pal=0, end="pico"):
    return dict(pal=pal, end=end, big=3, tails=TAILS[end], lean=LEAN, bead=BEAD)


@contextlib.contextmanager
def lifted(ctx, beads=True, end="pico"):
    """luchador_grulla's heights (hers) lifted to him: the chest by his neck, the jacket's foot by his crotch, the trousers between his foot and knee."""
    import luchador_grulla as gr
    from taller import comunes, tela
    dn = tela._dz_neck(ctx)
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))      # noqa: E731
    r0, r1, zb, zf = gr.BEAD_RING
    with tela.parchear(gr, Z_CORD=ctx.C.M["crotch"] + JACKET_TUCK, V_LOW=gr.V_LOW + dn + V_RAISE, V_TOP=gr.V_TOP + dn, V_W=V_W_M,
                       NECK_BACK_Z=gr.NECK_BACK_Z + dn, BACK=(gr.BACK[0], gr.BACK[1] + dn, gr.BACK[2]),
                       BEAD_RING=(r0 * BEAD_SCALE, r1 * BEAD_SCALE, zb + dn, zf + dn), CHEST_PARTS=dict(cord=False, skirt=False, beads=beads),
                       TIE=(u(gr.TIE[0]), u(gr.TIE[1])), RAD=tuple((u(z), r * RAD_SCALE) for z, r in gr.RAD),
                       JACKET_TRIS=JACKET_TRIS_M, RARITY=RARITY, VAR=var(0, end)):
        yield


def null_key(body):
    """A key that does not touch the pieces (settle_keys takes off what the layers' smoothing adds to every key)."""
    kb = body.data.shape_keys.key_blocks
    return next((n for n in ("Jaw_Wide", "Nose_Long", "Eyes_Big", "Ears_Long") if n in kb), None)


def build(ctx, slot, tag, beads=True, end="pico"):
    """One piece through her builder, lightened, settled and renamed luchador_<pieza>_m[_<tag>]."""
    import luchador_grulla as gr
    from taller import tela
    nk = null_key(ctx.body)
    keys = tela.llaves(ctx) + ([nk] if nk else [])
    with lifted(ctx, beads, end):
        fn = dict(chest=gr.chest, arms=gr.arms, legs=gr.legs, feet=gr.feet)[slot]
        ob = fn(ctx.C, ctx.body, ctx.rig, ctx.skin, keys)
        ob.name = ob.data.name = "luchador_%s_m%s" % (gr.NAMES[slot], "_" + tag if tag else "")
        if slot in ("chest", "legs"):
            own = np.zeros(len(ob.data.vertices))
            ob.data.attributes["propio"].data.foreach_get("value", own)
            ob.data.calc_loop_triangles()
            mine = sum(own[t.vertices[0]] > 0 for t in ob.data.loop_triangles)
            gr.lighten(ob, ctx.rig, mine + (gr.JACKET_TRIS if slot == "chest" else gr.SASH_TRIS))
        else:
            gr.drop_loose(ob)
        if nk:
            gr.settle_keys(ob, nk)
        if slot == "chest":
            gr.embroider(ob)
        ob["rareza"], ob["juego"], ob["material"], ob["peso"], ob["variantes"] = RARITY, gr.SETNAME, "Tela", gr.WEIGHT, len(LOOKS)
    ob.data.calc_loop_triangles()
    print("FINAL %s: %d triangulos, %d vertices, claves %s" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices),
                                                                [k.name for k in ob.data.shape_keys.key_blocks[1:]] if ob.data.shape_keys else []))
    sys.stdout.flush()
    return ob


def dye(obs, pal):
    """Palette pal on the pieces (her materials, slot index = her material id)."""
    import luchador_grulla as gr
    gr.VAR = var(pal)
    M = gr.mats()
    for o in obs:
        for i in range(min(len(o.data.materials), len(M))):
            o.data.materials[i] = M[i]


MAIN_VIEWS = (("frente", "abajo", 0, 0.56, 1.22, 0), ("34", "abajo", 30, 0.56, 1.22, 0), ("perfil", "abajo", 90, 0.56, 1.22, 0),
              ("espalda", "abajo", 180, 0.56, 1.22, 0), ("34atras", "abajo", 145, 0.56, 1.22, 0),
              ("p_paso", "paso", 30, 0.56, 1.22, 0), ("p_guardia", "guardia", 30, 0.56, 1.22, 0), ("p_correr", "correr", -50, 0.56, 1.22, 0),
              ("p_sentada", "sentada", 35, 0.46, 1.05, 0), ("p_arriba", "arriba", 20, 0.58, 1.30, 0),
              ("b70_34", "abajo", 30, 0.56, 1.22, 70), ("b100_34", "abajo", 30, 0.56, 1.22, 100),
              ("b70_guardia", "guardia", 30, 0.56, 1.22, 70), ("b100_guardia", "guardia", 30, 0.56, 1.22, 100), ("b100_sentada", "sentada", 35, 0.46, 1.05, 100))
DETAIL_VIEWS = (("c_pecho", "abajo", 10, 0.80, 0.30), ("c_espalda", "abajo", 180, 0.76, 0.34), ("c_faja", "abajo", 30, 0.56, 0.32),
                ("c_mano", "guardia", 40, 0.74, 0.34), ("c_canilla", "abajo", 30, 0.14, 0.28), ("c_sandalia", "abajo", 25, 0.045, 0.20))
PAIR_VIEWS = (("f", 0), ("34", 30))


def main(args):
    import bpy
    import custodia_sanador_m as cm
    from taller import contexto, entrega
    os.makedirs(TILES, exist_ok=True)
    if "solo_exportar" in args:
        return export_all()
    if "solo_mapas" in args:
        return export_maps()
    only = next((a[5:].split(",") for a in args if a.startswith("solo=")), None)
    if "solo_hojas" in args:        # the sheets from the saved kit
        ctx = contexto.Ctx("m", kit=KIT)
        entrega.luz()
        obs = {o.name[len("luchador_"):].replace("_m_", "_").replace("_m", ""): o for o in ctx.pieces}
        only = []
    elif only and "kit" in args:      # rebuild some pieces inside the saved kit
        ctx = contexto.Ctx("m", kit=KIT)
        entrega.luz()
        for o in [o for o in ctx.pieces if o.name.split("_")[1] in only]:
            bpy.data.objects.remove(o)
        obs = {}
    else:
        ctx = contexto.Ctx("m")
        entrega.luz()
        obs = {}
    print("M crotch %.4f, cuello +%.4f" % (ctx.C.M["crotch"], float(ctx.C.B["Neck"][2]) - 1.3989934))
    want = lambda s: only is None or s in only      # noqa: E731
    if want("pecho"):
        for c in CHESTS:
            obs["pecho_" + c] = build(ctx, "chest", c, beads=c == "cuentas")
    if want("vendas"):
        obs["vendas"] = build(ctx, "arms", "")
    if want("piernas"):
        for e in LEGS:
            obs["piernas_" + e] = build(ctx, "legs", e, end=e)
    if want("sandalias"):
        obs["sandalias"] = build(ctx, "feet", "")
    if only is None or "kit" in args:
        dye(obs.values(), 0)
        bpy.ops.wm.save_as_mainfile(filepath=KIT, copy=True)
        print("GUARDADO", KIT)
    if "sin_hojas" not in args:
        wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
        ctx.body.hide_render = False        # open_sex hides the body

        def wear(c):
            on = [o for n, o in obs.items() if n in ("vendas", "sandalias", "pecho_" + c["chest"], "piernas_" + c["legs"])]
            for o in obs.values():
                o.hide_render = o not in on
            ctx.pieces = on
            dye(on, c["pal"])
        wear(look(0))
        quick = "rapido" in args       # a first look: front, 3/4, back and the guard
        for nm, pose, rz, pv, oz, b in MAIN_VIEWS:
            if quick and nm not in ("frente", "34", "espalda", "p_guardia", "b100_34"):
                continue
            entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, b=b, altura=HEIGHT)
        for nm, pose, rz, pv, oz in () if quick else DETAIL_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, pose=pose, altura=HEIGHT)
        for k in range(0 if quick else len(LOOKS)):
            wear(look(k))
            for nm, rz in PAIR_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, "s%d_%s.png" % (k, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
        for h in wig or ():
            h.hide_render = True
        ctx.set_pose("abajo", 0)
    if only is None and "sin_exportar" not in args:
        export_all()


def export_piece(objname, outname):
    """Her export (luchador_grulla.export) for one object of the kit: materials renamed to her plain names, what hangs (`libre`) split into
    its own `_tela_` mesh in the same FBX, both written to salida/Armaduras."""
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
    for i, m in enumerate(me.materials):
        m.name = gr.PLAIN[i]
    if me.shape_keys:
        me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
        for kb in me.shape_keys.key_blocks:
            kb.value = 0.0
    me.update()
    out = [ob]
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
        new.name = new.data.name = outname.replace("_grulla", "_tela_grulla")
        out.append(new)
    for o in out:       # no slot without faces (Unity makes a material of each)
        used = {q.material_index for q in o.data.polygons}
        for i in reversed(range(len(o.data.materials))):
            if i not in used:
                o.data.materials.pop(index=i)
        o.data.calc_loop_triangles()
        print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (o.name, len(o.data.loop_triangles), len(o.data.vertices),
                                                                           len(o.data.shape_keys.key_blocks) - 1 if o.data.shape_keys else 0, [m.name for m in o.data.materials]))
    fbx = os.path.join(OUT, outname + ".fbx")
    gc.export(rig, out, fbx)
    ap.verify(fbx, [o.name for o in out])
    sys.stdout.flush()


MAPS = os.path.join(OUT, "luchador_m")      # her Unity maps go to MAPS/texturas (OUT/texturas holds the source maps of the same names)


def export_maps():
    import luchador_grulla as gr
    from personajes_galeria import open_sex
    gr.GAME = MAPS
    os.makedirs(os.path.join(MAPS, "texturas"), exist_ok=True)
    open_sex("f")
    gr.export_maps()


def export_all():
    for k in range(len(LOOKS)):
        c = look(k)
        export_piece("luchador_pecho_m_" + c["chest"], "luchador_pecho_grulla_s%d_m" % k)
        export_piece("luchador_piernas_m_" + c["legs"], "luchador_piernas_grulla_s%d_m" % k)
    export_piece("luchador_vendas_m", "luchador_vendas_grulla_m")
    export_piece("luchador_sandalias_m", "luchador_sandalias_grulla_m")
    export_maps()


def hojas_pillow():
    from taller import entrega
    os.makedirs(SHEET_DIR, exist_ok=True)
    t = lambda n: os.path.join(TILES, n + ".png")      # noqa: E731
    v = [x[0] for x in MAIN_VIEWS]
    H = SHEET_PX * 1650 // 1000
    entrega.tablero([[t(x) for x in v[:5]]], os.path.join(SHEET_DIR, "hoja.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[5:10]]], os.path.join(SHEET_DIR, "poses.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[10:]]], os.path.join(SHEET_DIR, "cuerpos_pesado_musculoso.jpg"), SHEET_PX, H,
                    etiquetas=[["pesado", "musculoso", "pesado", "musculoso", "musculoso"]])
    d = [x[0] for x in DETAIL_VIEWS]
    entrega.tablero([[t(x) for x in d[:3]], [t(x) for x in d[3:]]], os.path.join(SHEET_DIR, "primeros_planos.jpg"), DETAIL_PX // 2, DETAIL_PX // 2)
    ks = list(range(len(LOOKS)))
    filas = [[t("s%d_%s" % (k, w)) for k in ks[r:r + 2] for w in ("f", "34")] for r in range(0, len(ks), 2)]
    labs = [[x for k in ks[r:r + 2] for x in (label_es(look(k)), None)] for r in range(0, len(ks), 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "semillas.jpg"), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
