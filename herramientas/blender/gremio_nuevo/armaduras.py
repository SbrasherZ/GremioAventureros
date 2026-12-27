"""One finished set per kind (plate, leather, cloth) in its look of today and in the two looks of the vote. The shapes, the skin and
the face are the game's; only the materials change. Reads the kits, writes nothing but the renders.
blender -b --factory-startup --python armaduras.py -- <placas|cuero|tela> <hoy|A|B|C> [view ...] [px=] [s=]   -> salida/armaduras/<kit>_<view>_<look>.png
"""
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.dirname(HERE)]
import bpy, numpy as np
from mathutils import Vector
import piezas, estilos, luz

BASE = r"E:\GremioAventureros\herramientas\blender\salida\Armaduras"
KITS = {"placas": ("placas_caballero_f", "alborotado"), "cuero": ("cuero_ligero_f_halcon", "media_melena"), "tela": ("custodia_f", "media_melena")}
TURN = 28; OUT = os.path.join(HERE, "salida", "armaduras")
VIEWS = {"entera": (.875, 1.93, .5), "pecho": (1.24, .74, 1.0), "detalle": {"placas": (.93, .46, 1.0), "cuero": (.98, .46, 1.0), "tela": (.93, .46, 1.0)}}  # height looked at, height framed, width / height


def kind(n):
    for k, words in (("malla", ("malla",)), ("oro", ("oro", "laton", "bronce", "metal")), ("acero", ("acero", "borde", "hebilla", "oscuro")), ("gema", ("cristal", "gema"))):
        if any(w in n for w in words) and not ("ribete" in n or "cuero" in n and "metal" not in n): return k
    return "cuero" if any(w in n.replace("cuero_halcon_", "") for w in ("cuero", "libro", "corselete")) or n in ("placas_ribete",) else "tela"


def mean(path):
    im = bpy.data.images.load(path, check_existing=True); a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(-1, 4)[::37, :3]
    return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4).mean(0)


def parts(m):
    """What the kit's material is made of: colour, metal/smoothness and normal maps, repeats and normal strength."""
    n = m.node_tree.nodes; im = [x.image for x in n if x.type == "TEX_IMAGE" and x.image]; get = lambda e: next((i for i in im if e in i.name), None); mp = next((x for x in n if x.type == "MAPPING"), None); nm = next((x for x in n if x.type == "NORMAL_MAP"), None)
    return get("_base"), get("_ms"), get("_nor"), (mp.inputs["Scale"].default_value[0] if mp else 1), (nm.inputs[0].default_value if nm else 1)


def tex(g, image, rep, data=False):
    t = g.node("TexCoord"); mp = g.node("Mapping"); g.t.links.new(t.outputs["UV"], mp.inputs[0]); mp.inputs["Scale"].default_value = (rep,) * 3; i = g.node("TexImage"); i.image = image
    if data: image.colorspace_settings.name = "Non-Color"
    g.t.links.new(mp.outputs[0], i.inputs[0]); return i


def noise(g, scale, detail=3, stretch=(1, 1, 1)):
    t = g.node("TexCoord"); mp = g.node("Mapping"); g.t.links.new(t.outputs["Object"], mp.inputs[0]); mp.inputs["Scale"].default_value = stretch; n = g.node("TexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail; g.t.links.new(mp.outputs[0], n.inputs["Vector"]); return n.outputs[0]


WEAR = {"image": None}


def masks(g):
    """Hollows (dirt, shade) and proud edges (wear), baked per piece by `bake`."""
    u = g.node("UVMap", uv_map="Desgaste"); i = g.node("TexImage"); i.image = WEAR["image"]; g.t.links.new(u.outputs[0], i.inputs[0]); q = g.node("SeparateColor"); g.t.links.new(i.outputs[0], q.inputs[0]); e = g.node("TexImage"); e.image = WEAR["seams"]; g.t.links.new(u.outputs[0], e.inputs[0]); x = g.node("SeparateColor"); g.t.links.new(e.outputs[0], x.inputs[0]); return q.outputs[1], q.outputs[0], x.outputs[0], x.outputs[1], x.outputs[2]


def dump(o):
    """The piece as numbers for costuras.py."""
    me = o.data; me.calc_loop_triangles(); nt = len(me.loop_triangles)
    def f(c, a, n, t=np.float32): q = np.empty(n, t); c.foreach_get(a, q); return q
    np.savez(os.path.join(OUT, f"m_{o.name}.npz"), v=f(me.vertices, "co", len(me.vertices) * 3).reshape(-1, 3), t=f(me.loop_triangles, "vertices", nt * 3, np.int32).reshape(-1, 3), l=f(me.loop_triangles, "loops", nt * 3, np.int32).reshape(-1, 3), m=f(me.loop_triangles, "material_index", nt, np.int32), uv=f(me.uv_layers["Desgaste"].data, "uv", len(me.loops) * 2).reshape(-1, 2))


def relief(g, steps, normal=None):
    """Bumps one over the other: (height, strength, metres)."""
    for h, k, d in steps:
        b = g.node("Bump"); b.inputs["Strength"].default_value = k; b.inputs["Distance"].default_value = d; g.put(b.inputs["Height"], h)
        if normal: g.t.links.new(normal, b.inputs["Normal"])
        normal = b.outputs[0]
    return normal


def folds(g): return g.f("ADD", noise(g, 9, 1, (1, 1, .30)), g.f("MULTIPLY", noise(g, 24, 1, (1, 1, .45)), .30))


def bake(kit, px=2048):
    """One map per piece on a second UV without overlaps: red = proud edges (rounded against true normal), green = hollows."""
    body, rig, obs, wig = dress(kit); s = bpy.context.scene; luz.engine(8); s.cycles.use_denoising = False; os.makedirs(OUT, exist_ok=True)
    for o in bpy.data.objects: o.hide_render = o is not body and o not in obs
    for o in obs:
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; u = o.data.uv_layers.new(name="Desgaste"); first = o.data.uv_layers[0].name; o.data.uv_layers.active = u
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.002); bpy.ops.object.mode_set(mode="OBJECT")
        im = bpy.data.images.new("desgaste_" + o.name, px, px, alpha=False); im.colorspace_settings.name = "Non-Color"; keep = [q.material for q in o.material_slots]; m = bpy.data.materials.new("Horno"); g = estilos.Net(m); m.node_tree.nodes.clear(); out = g.node("OutputMaterial"); em = g.node("Emission"); g.t.links.new(em.outputs[0], out.inputs[0])
        bv = g.node("Bevel", samples=8); bv.inputs["Radius"].default_value = .0035; geo = g.node("NewGeometry"); bend = g.f("SUBTRACT", 1, g.v("DOT_PRODUCT", bv.outputs[0], geo.outputs["Normal"])); near = g.node("AmbientOcclusion", samples=8); near.inputs["Distance"].default_value = .006; far = g.node("AmbientOcclusion", samples=16); far.inputs["Distance"].default_value = .035
        c = g.node("CombineColor"); g.put(c.inputs[0], g.f("MULTIPLY", g.step(.015, .16, bend), g.step(.55, .85, near.outputs["AO"]))); g.put(c.inputs[1], g.f("SUBTRACT", 1, g.step(.20, .85, far.outputs["AO"]))); g.put(em.inputs[0], c.outputs[0]); t = g.node("TexImage"); t.image = im; m.node_tree.nodes.active = t
        for q in o.material_slots: q.material = m
        bpy.ops.object.bake(type="EMIT", margin=6, use_clear=True); im.filepath_raw = os.path.join(OUT, "desgaste_" + o.name + ".png"); im.file_format = "PNG"; im.save()
        for q, x in zip(o.material_slots, keep): q.material = x
        o.data.uv_layers.active = o.data.uv_layers[first]; o.data.uv_layers[first].active_render = True; bpy.data.materials.remove(m); dump(o); print("HORNEADO", o.name)
    for o in bpy.data.objects: o.hide_render = o.type == "MESH" and o is not body and o not in obs and o not in wig.meshes
    for o in wig.meshes: o["pelo"] = 1
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, kit + ".blend"), copy=True)


def bands(g, sky, mid, dark, warm, wobble):
    """Metal shine as drawn: light from the floor, dark horizon, sky, one glint."""
    geo = g.node("NewGeometry"); r = g.v("REFLECT", g.scale(geo.outputs["Incoming"], -1), geo.outputs["Normal"]); q = g.node("SeparateXYZ"); g.put(q.inputs[0], r); z = g.f("ADD", q.outputs[2], g.f("MULTIPLY", g.f("SUBTRACT", noise(g, 7, 0), .5), wobble))
    b = g.mix(warm, dark, g.step(-.60, -.30, z)); b = g.mix(b, mid, g.step(-.10, .20, z)); b = g.mix(b, sky, g.step(.40, .70, z)); return g.v("ADD", b, g.scale((1, 1, 1), g.step(.88, .95, z)))


def realistic(m, blend=False):
    """blend: the look C, A's materials with B's drawn shine, lit edges and clean colour."""
    base, ms, nor, rep, nk = parts(m); k = kind(m.name); pale = k == "cuero" and mean(bpy.path.abspath(base.filepath_from_user())).mean() > .35; m.node_tree.nodes.clear(); g = estilos.Net(m); o = g.node("OutputMaterial"); b = g.node("BsdfPrincipled"); g.t.links.new(b.outputs[0], o.inputs[0]); hollow, edge, sewn, line, near = masks(g)
    c = tex(g, base, rep).outputs[0]; s = tex(g, ms, rep, True); rough = g.f("SUBTRACT", 1, s.outputs[1]); wide = noise(g, 7); fine = noise(g, 90, 4)
    worn = g.f("MULTIPLY", edge, g.f("ADD", .45, g.f("MULTIPLY", g.step(.35, .6, fine), .55))); metal = k in ("acero", "oro", "malla")
    if metal:
        scratch = g.step(.56, .74, noise(g, 60, 2, (1, .12, 1))); c = g.scale(c, .95 if k == "acero" else 1.1); c = g.v("MULTIPLY", c, g.mix((.84, .87, .93), (1.05, 1.02, .98), g.step(.35, .65, wide)))
        c = g.mix(c, (.045, .032, .022) if k != "oro" else (.09, .045, .012), g.f("MULTIPLY", hollow, .72 if k != "oro" else .40)); c = g.mix(c, (.05, .04, .035), g.f("MULTIPLY", line, .85 if k == "acero" else 0)); c = g.mix(c, (.86, .87, .90) if k != "oro" else (1, .80, .44), g.f("MULTIPLY", worn, .75))
        rough = g.f("ADD", g.f("ADD", g.f("MULTIPLY", rough, .75), g.f("MULTIPLY", wide, .20)), g.f("SUBTRACT", g.f("MULTIPLY", hollow, .30), g.f("ADD", g.f("MULTIPLY", worn, .14), g.f("MULTIPLY", scratch, .07)))); steps = [(noise(g, 26, 2), .30, .004)]
    elif k == "cuero":
        c = g.v("MULTIPLY", c, g.mix((.50, .43, .40) if not pale else (.82, .79, .74), (.98, .88, .80) if not pale else (1.03, 1.01, .98), g.step(.30, .70, wide))); c = g.mix(c, g.v("MULTIPLY", c, (.26, .20, .17)), g.f("MULTIPLY", hollow, .85)); c = g.mix(c, g.v("ADD", g.scale(c, 1.5), (.07, .055, .04)), g.f("MULTIPLY", worn, .85)); c = g.mix(c, g.v("MULTIPLY", c, (.45, .38, .35)), g.f("MULTIPLY", g.step(.25, .9, near), .55)); c = g.mix(c, g.v("ADD", g.scale(c, 1.6), (.20, .165, .11)), sewn)
        rough = g.f("ADD", g.f("MULTIPLY", rough, .80), g.f("SUBTRACT", g.f("MULTIPLY", wide, .22), .06)); steps = [(noise(g, 12, 2, (1, 1, .5)), .45, .010), (noise(g, 38, 4, (1, 1, .45)), .42, .003), (sewn, 1, .0014)]; nk *= 1.1
    else:
        c = g.v("MULTIPLY", c, g.mix((.90, .88, .88), (1.06, 1.05, 1.03), g.step(.30, .70, wide))); c = g.mix(c, g.v("MULTIPLY", c, (.36, .31, .32)), g.f("MULTIPLY", hollow, .75)); c = g.mix(c, g.v("ADD", g.scale(c, 1.12), (.03, .03, .03)), g.f("MULTIPLY", worn, .5))
        geo = g.node("NewGeometry"); q = g.node("SeparateXYZ"); g.put(q.inputs[0], geo.outputs["Position"]); low = g.f("MULTIPLY", g.f("SUBTRACT", 1, g.step(.35, .85, q.outputs[2])), g.step(.35, .7, wide)); c = g.mix(c, g.v("MULTIPLY", c, (.62, .55, .46)), g.f("MULTIPLY", low, .30)); c = g.mix(c, g.v("MULTIPLY", c, (.62, .56, .50)), g.f("MULTIPLY", sewn, .8))
        rough = g.f("MAXIMUM", rough, .72); steps = [(folds(g), 1, .065), (noise(g, 40, 3, (1, 1, .5)), .35, .003), (sewn, 1, .0012)]; b.inputs["Sheen Weight"].default_value = .06; b.inputs["Sheen Roughness"].default_value = .4; nk *= 1.25
    if k == "gema": rough = .06; b.inputs["Coat Weight"].default_value = 1
    nm = g.node("NormalMap"); nm.inputs[0].default_value = nk; g.put(nm.inputs[1], tex(g, nor, rep, True).outputs[0]); bump = relief(g, steps, nm.outputs[0])
    if blend:
        grey = g.v("DOT_PRODUCT", c, (.30, .59, .11)); c = g.v("MAXIMUM", g.mix(g.scale((1, 1, 1), grey), c, 1.04 if k in ("cuero", "tela") else 1.0), (0, 0, 0))   # purer colour
        glow = g.scale(c, g.f("ADD", g.f("MULTIPLY", g.rim(), .55 if metal else .85), g.f("MULTIPLY", edge, .30)))
        if metal and k != "malla": glow = g.v("ADD", glow, g.v("MULTIPLY", c, bands(g, (.62, .65, .70), (.24, .25, .28), (.02, .02, .03), (.20, .16, .14), .10) if k == "acero" else bands(g, (.60, .52, .36), (.26, .20, .12), (.03, .02, .01), (.20, .13, .08), .10)))
        elif not metal: glow = g.v("ADD", glow, g.v("MULTIPLY", c, (.115, .10, .20) if k == "tela" else (.09, .08, .12)))   # shade never grey
        g.put(b.inputs["Emission Color"], glow); b.inputs["Emission Strength"].default_value = 1
    g.put(b.inputs["Base Color"], c); g.put(b.inputs["Roughness"], rough); b.inputs["Metallic"].default_value = .72 if k == "oro" else float(metal); g.t.links.new(bump, b.inputs["Normal"])


PAINTED = {"acero": ("metal", 1.0), "oro": ("metal", 1.0), "cuero": ("cuero", 3.0), "tela": ("tela", 3.5), "gema": ("metal", 1.0)}   # map and repeats per metre
CLEAN = {"acero": (1, 1.01, 1.04), "oro": (1.12, 1.0, .72), "cuero": (.86, .74, .84), "tela": (1.02, 1.0, 1.04), "gema": (1, 1, 1), "malla": (.9, .95, 1.1)}


def painted(m):
    base, ms, nor, rep, nk = parts(m); k = kind(m.name); pattern = k == "malla" or any(w in m.name for w in ("acolchado", "emblema", "papel")); tint = mean(bpy.path.abspath(base.filepath_from_user())); m.node_tree.nodes.clear(); g = estilos.Net(m); g.node("OutputMaterial"); hollow, edge, sewn, line, near = masks(g)
    if pattern: c = tex(g, base, rep).outputs[0]
    else:
        f, r = PAINTED[k]; f = os.path.join(estilos.OWN, f"B_{f}.jpg"); av = mean(f); c = g.v("MULTIPLY", g.mix(tex(g, bpy.data.images.load(f, check_existing=True), r).outputs[0], tuple(av), .72 if k == "cuero" and tint.mean() < .35 else .90 if k == "tela" else .80), tuple(tint / av))
    grey = float(tint.mean()); c = g.v("MULTIPLY", c, CLEAN[k] if not (k == "cuero" and grey > .35) else (1, .99, .97))
    if k == "tela" and not pattern: c = g.v("MULTIPLY", c, g.mix((.84, .77, .86), (1, 1, 1), g.step(.44, .50, folds(g))))   # folds drawn; c = g.v("MAXIMUM", g.v("ADD", g.scale(c, 1.06), (-.06 * grey,) * 3), (0, 0, 0))   # purer colour
    n = relief(g, [(folds(g), 1, .045)] if k == "tela" else [(noise(g, 11, 1, (1, 1, .45)), .9, .016)]) if k in ("tela", "cuero") else None
    L, big, hue = g.light(n); lit = g.step(.50, .74, big); high = g.step(1.5, 2.1, big); open_ = g.f("SUBTRACT", 1, hollow); body = g.v("ADD", g.mix(estilos.SHADE, hue, lit), g.scale(hue, g.f("MULTIPLY", high, .20))); body = g.v("MULTIPLY", body, g.mix((.58, .46, .56), (1, 1, 1), open_))
    if k in ("acero", "oro", "malla", "gema"):   # drawn bands: sky, dark horizon, light from the floor, and one glint
        geo = g.node("NewGeometry"); r = g.v("REFLECT", g.scale(geo.outputs["Incoming"], -1), geo.outputs["Normal"]); q = g.node("SeparateXYZ"); g.put(q.inputs[0], r); z = g.f("ADD", q.outputs[2], g.f("MULTIPLY", g.f("SUBTRACT", noise(g, 7, 0), .5), .12))
        sky, warm = ((1.45, 1.46, 1.48), (.74, .65, .60)) if k != "oro" else ((1.75, 1.60, 1.25), (1.1, .78, .55)); dark = (.27, .27, .31) if k != "oro" else (.50, .30, .22)
        band = g.mix(warm, dark, g.step(-.55, -.35, z)); band = g.mix(band, (.84, .84, .86), g.step(-.04, .10, z)); band = g.mix(band, sky, g.step(.42, .62, z)); band = g.v("ADD", band, g.scale((1.6, 1.6, 1.6), g.step(.90, .94, z))); body = g.v("MULTIPLY", band, g.mix((.80, .76, .80), g.v("MULTIPLY", body, (1.04, 1.06, .98)), .5))
    if k == "acero": c = g.mix(c, g.v("MULTIPLY", c, (.22, .21, .30)), g.f("MULTIPLY", line, .9))
    elif k in ("cuero", "tela"): c = g.mix(c, g.v("MULTIPLY", c, (.62, .48, .50) if k == "cuero" else (.80, .72, .80)), g.f("MULTIPLY", g.step(.30, .55, near), .75)); c = g.mix(c, g.v("ADD", g.scale(c, 1.7), (.22, .17, .10)) if k == "cuero" else g.v("MULTIPLY", c, (.60, .50, .55)), sewn)
    col = g.v("MULTIPLY", c, body); col = g.mix(col, g.v("ADD", g.scale(col, 1.45), (.045, .04, .04)), g.f("MULTIPLY", edge, .55)); col = g.v("ADD", col, g.scale(g.v("MULTIPLY", c, hue), g.f("MULTIPLY", g.rim(), .30))); g.out(col)


def dress(kit):
    """Opens the kit, hangs the arms, gives it hair by the rule of its hood or helm."""
    f, style = KITS[kit]; bpy.ops.wm.open_mainfile(filepath=os.path.join(BASE, f + ".blend")); import cuero_juegos as cj, femenina_peto as fp, personajes_galeria as pg, banador_f as bf, armadura_casco as ac, femenina_casco as fca, abrigo_mago as am; am.tb.ap.OUT = BASE
    body = next(o for o in bpy.data.objects if o.name == "humano_f"); rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); obs = [o for o in bpy.data.objects if o.type == "MESH" and o is not body and o.name.startswith(("placas_", "cuero_", "custodia_"))]
    for o in list(bpy.data.objects):
        if o not in obs and o not in (body, rig): bpy.data.objects.remove(o)
    body.hide_render = False; bf.hide_under(body); wig = cj.Wig(body, rig, style); hood = next((o for o in obs if "capucha" in o.name), None); helm = next((o for o in obs if "yelmo" in o.name), None)
    if hood: wig.wear(hood, [o for o in obs if "pecho" in o.name], "x")
    if helm:
        pg.reset_pose(rig); bpy.context.view_layer.update(); ac.HEAD_C = fca.HEAD_C
        for o in wig.meshes: ac.squash_hair(o, helm, rig=rig)
    pg.reset_pose(rig); fp.arms_down(rig, 1.0); bpy.context.view_layer.update(); return body, rig, obs, wig


def guest(kit, x, y, turn, look="C"):
    """The baked figure (`bake`) standing in another scene."""
    with bpy.data.libraries.load(os.path.join(OUT, kit + ".blend")) as (src, dst): dst.objects = list(src.objects)
    new = [o for o in dst.objects if o and o.type in ("MESH", "ARMATURE", "EMPTY")]; c = bpy.data.collections.new("Figura_" + kit); bpy.context.scene.collection.children.link(c); at = bpy.data.objects.new("Lugar_" + kit, None); c.objects.link(at)
    for o in new: c.objects.link(o)
    for o in new:
        if not o.parent: o.parent = at
        if o.type == "MESH" and "Desgaste" in o.data.uv_layers: finish(o, look)
    at.location = (x, y, 0); at.rotation_euler = (0, 0, math.radians(turn)); bpy.context.view_layer.update()


def finish(o, look):
    """The look's materials on one baked piece."""
    name = o.name.split(".")[0]; WEAR["image"], WEAR["seams"] = (bpy.data.images.load(os.path.join(OUT, f"{k}_{name}.png"), check_existing=True) for k in ("desgaste", "costura")); WEAR["image"].colorspace_settings.name = WEAR["seams"].colorspace_settings.name = "Non-Color"; used = {p.material_index for p in o.data.polygons}
    for i, q in enumerate(o.material_slots):
        if i in used: q.material = q.material.copy(); realistic(q.material, look == "C") if look in "AC" else painted(q.material)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]; kit, look = a[:2]; opt = dict(q.split("=") for q in a if "=" in q)
    if look == "hornear": bake(kit); sys.exit()
    bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, kit + ".blend")); s = bpy.context.scene; body = bpy.data.objects["humano_f"]; hair = [o for o in bpy.data.objects if o.get("pelo")]; obs = [o for o in bpy.data.objects if o.type == "MESH" and "Desgaste" in o.data.uv_layers]
    for o in [o for o in bpy.data.objects if o.type in ("LIGHT", "CAMERA")]: bpy.data.objects.remove(o)
    for o in obs if look != "hoy" else []: finish(o, look)
    for o in [body] + hair: [estilos.toon(q.material) for q in o.material_slots if q.material]
    luz.engine(cycles=False); s.eevee.taa_render_samples = int(opt.get("s", 48)); s.eevee.use_raytracing = True; s.eevee.use_fast_gi = True; s.eevee.shadow_ray_count = 2; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.look = "None"; s.view_settings.exposure = 0; s.render.film_transparent = False; s.render.resolution_percentage = 100; s.render.image_settings.file_format = "PNG"
    luz.world(.55); rz = math.radians(TURN); turned = lambda v: Vector((v[0] * math.cos(rz) - v[1] * math.sin(rz), v[0] * math.sin(rz) + v[1] * math.cos(rz), v[2]))   # the figure stays; camera, lights and wall go round it
    for d, e, c in (((.75, 1.0, -.85), 2.6, (1, .93, .82)), ((-.9, -.5, -.35), .9, (.70, .80, 1))): l = bpy.data.lights.new("Sol", "SUN"); l.energy, l.angle, l.color = e, math.radians(4), c; o = bpy.data.objects.new("Sol", l); o.rotation_euler = turned(d).to_track_quat("-Z", "Y").to_euler(); s.collection.objects.link(o)
    me = bpy.data.meshes.new("Fondo"); pts = [(0, -6)] + [(1.6 + .9 * math.sin(t * math.pi / 16), .9 - .9 * math.cos(t * math.pi / 16)) for t in range(9)] + [(2.5, 7)]; pts = [(z, y) if i == 0 else (y, z) for i, (y, z) in enumerate(pts)]; pts[0] = (-6, 0)
    me.from_pydata([turned((x, y, z)) for x in (-6, 6) for y, z in pts], [], [(i, i + 1, i + 1 + len(pts), i + len(pts)) for i in range(len(pts) - 1)]); me.shade_smooth(); o = bpy.data.objects.new("Fondo", me); s.collection.objects.link(o)
    m = bpy.data.materials.new("Fondo"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.36, .34, .33, 1); b.inputs["Roughness"].default_value = 1; b.inputs["Specular IOR Level"].default_value = 0; me.materials.append(m)
    out = OUT; px = int(opt.get("px", 1000))
    for v in [q for q in a[2:] if q in VIEWS] or list(VIEWS):
        q = VIEWS[v]; z, h, asp = q[kit] if isinstance(q, dict) else q; d = h / 2 / math.tan(math.radians(10)); luz.camera(turned((0, -d, z + d * .06)), (0, 0, z), 20); luz.render(os.path.join(out, f"{kit}_{v}_{look}.png"), int(px * asp), px)
    print("LISTO", kit, look)
