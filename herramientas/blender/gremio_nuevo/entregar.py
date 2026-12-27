"""What Unity takes: salida/entrega/<alta|media|baja>/<piece>.fbx, indice.json (which file each scene uses, where it stands, its lights, its triangles) and materiales.json.
CALIDAD is not read here: blender -b --factory-startup --python entregar.py -- <alta|media|baja>     (after calidades.py guardar; calidad_todo.sh does it all)"""
import sys, os, json, glob, shutil; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
Q = sys.argv[-1]; os.environ["CALIDAD"] = Q; os.environ.setdefault("ESTILO", "A")
import bpy, piezas, estilos
SRC = os.path.join(HERE, "salida", "calidad"); OUT = os.path.join(HERE, "salida", "entrega"); os.makedirs(os.path.join(OUT, Q), exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
TAGS = ["salon3", "salon1", "salon2", "sala3", "sala2", "sala1", "clase", "almacen1", "almacen2", "almacen3"]; files, idx, bad, size = {}, {}, [], 0
def mark(m): return (len(m.vertices), *(round(c, 3) for v in list(m.vertices)[:: max(1, len(m.vertices) // 40)] for c in v.co))
for tag in TAGS:
    names = {}; load = {}
    for q in {"alta", Q}:
        with bpy.data.libraries.load(os.path.join(SRC, f"{tag}_{q}.blend")) as (src, dst): dst.meshes = list(src.meshes)
        load[q] = {m["pieza"]: m for m in dst.meshes}
    for k, a in load["alta"].items():   # shared by scenes only when the full pieces are the same, so the three graphics agree on names
        h = (k, mark(a)); n = files.get(h); names[k] = n or (k if k not in files.values() else f"{tag}_{k}").replace(".", "_")
        if n: continue
        files[h] = names[k]; me = load[Q][k]; o = bpy.data.objects.new(names[k], me); bpy.context.scene.collection.objects.link(o); w = o.modifiers.new("n", "WEIGHTED_NORMAL"); w.keep_sharp, w.weight = True, 60
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; f = os.path.join(OUT, Q, names[k] + ".fbx")
        bpy.ops.export_scene.fbx(filepath=f, use_selection=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, use_mesh_modifiers=True, colors_type="SRGB", mesh_smooth_type="OFF", add_leaf_bones=False)
        size += os.path.getsize(f); old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); new = list(set(bpy.data.objects) - old); bpy.context.view_layer.update(); b = lambda P: [g(p[i] for p in P) for g in (min, max) for i in range(3)]
        x, y = b([v.co for v in me.vertices]), b([new[0].matrix_world @ v.co for v in new[0].data.vertices])
        if len(new) != 1 or max(abs(i - j) for i, j in zip(x, y)) > .002 or not new[0].data.color_attributes or not new[0].data.uv_layers: bad.append(names[k])
        idx[names[k]] = {"tris": sum(len(p.vertices) - 2 for p in me.polygons), "luces": [list(l) for l in me.get("luces", [])], "materiales": [m.name for m in me.materials]}
        for r in new + [o]: bpy.data.objects.remove(r)
    files["lugares_" + tag] = [[names[p[0]], *p[1:]] for p in json.load(open(os.path.join(SRC, tag + "_lugares.json")))]
json.dump({"piezas": idx, "escenas": {k[8:]: v for k, v in files.items() if isinstance(k, str)}, "nota": "lugares: pieza, x, y, z (Blender, metros, Z arriba), giro en grados, grupo. luces: x, y, z, vatios, radio"}, open(os.path.join(OUT, f"indice_{Q}.json"), "w"))
T = os.path.join(OUT, "texturas"); os.makedirs(T, exist_ok=True); mats = {}
for n, m in piezas.MATS.items():
    base, nor, tint, rough, ns = estilos.calmed(m[0], m[1], m[3], m[4], m[6]); d = {"tinte": tint, "rugosidad": rough, "metal": m[5], "metros": m[2]}
    if base and Q == "baja": base, nor = os.path.join(piezas.OWN, "baja", os.path.splitext(os.path.basename(base))[0] + ".jpg"), None
    for k, f in (("base", base), ("relieve", nor)):
        if f and os.path.exists(f): t = ("baja_" if Q == "baja" else "") + os.path.basename(f); shutil.copyfile(f, os.path.join(T, t)); d[k] = t
    if nor: d["fuerza_relieve"] = ns
    mats[n] = d
json.dump({"opacos": mats, "luz": piezas.EMIT, "vidrio": piezas.GLASS, "nota": "color = base x tinte x color de vertice Tono. media usa los mapas de alta: el juego ya les baja un mip. baja: sin mapa de relieve (va pintado en la base de 512, importar con ignoreMipmapLimit)"}, open(os.path.join(OUT, f"materiales_{Q}.json"), "w"), indent=1)
print("ENTREGA", Q, len(idx), "piezas", round(size / 1e6, 1), "MB", "MALAS", bad)
