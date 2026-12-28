"""The one counter as the game takes it: Resources/GremioNuevo/{alta,media,baja}/Mostrador_{1,2,3}.fbx (its signs or canopy joined in) and materiales_mostrador_<quality>.json.
blender -b --factory-startup --python mostrador_unity.py -- <alta|media|baja>     after calidades.py guardar (calidad_todo.sh)."""
import sys, os, json, math, shutil; HERE = os.path.dirname(os.path.abspath(__file__))
import bpy
from mathutils import Matrix
Q = sys.argv[-1]; SRC = os.path.join(HERE, "salida", "calidad"); ENT = os.path.join(HERE, "salida", "entrega")
OUT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "Juego", "Assets", "Resources", "GremioNuevo")); used = set()
bpy.ops.wm.read_factory_settings(use_empty=True); link = bpy.context.scene.collection.objects.link
for level in (1, 2, 3):
    sign = "CartelMostrador" if level == 1 else "PorticoMostrador"
    with bpy.data.libraries.load(os.path.join(SRC, f"salon{level}_{Q}.blend")) as (src, dst): dst.meshes = list(src.meshes)
    lib = {m["pieza"]: m for m in dst.meshes}; obs = []
    for name, y in (("Mostrador", 0), (sign, -.02)):   # the sign stands 2 cm nearer the hall (escena.py)
        me = lib[name].copy(); me.transform(Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Translation((0, y, 0))); o = bpy.data.objects.new(name, me); link(o); obs.append(o)
        for i, m in enumerate(me.materials):
            n = m.name.split(".")[0]; me.materials[i] = bpy.data.materials.get("U_" + n) or bpy.data.materials.new("U_" + n); used.add(n)
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; o = bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); o.name = f"Mostrador_{level}"
    w = o.modifiers.new("n", "WEIGHTED_NORMAL"); w.keep_sharp, w.weight = True, 60
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, Q, o.name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, use_mesh_modifiers=True, colors_type="SRGB", mesh_smooth_type="OFF", add_leaf_bones=False)
    print("PIEZA", Q, level, sum(len(p.vertices) - 2 for p in o.data.polygons), "tris", [round(v, 3) for v in o.dimensions], len(o.data.materials), "materiales"); bpy.data.objects.remove(o)
src = json.load(open(os.path.join(ENT, f"materiales_{Q}.json"), encoding="utf8")); mats = []; stem = lambda f: os.path.splitext(f)[0]
for n in sorted(used):
    if n in src["opacos"]:
        m = src["opacos"][n]; mats.append({"n": n, "r": m["tinte"][0], "g": m["tinte"][1], "b": m["tinte"][2], "rug": m["rugosidad"], "met": m["metal"], "base": stem(m.get("base", "")), "nor": stem(m.get("relieve", "")), "fr": m.get("fuerza_relieve", 0)})
        for k in ("base", "relieve"):
            f = os.path.join(OUT, "texturas", m.get(k, "x"))
            if k in m and n != "Escudo" and not os.path.exists(f): shutil.copyfile(os.path.join(ENT, "texturas", m[k]), f); print("TEXTURA", m[k])
    elif n in src["luz"]: c, k = src["luz"][n]; mats.append({"n": n, "r": c[0], "g": c[1], "b": c[2], "luz": k})
    elif n in src["vidrio"]: c = src["vidrio"][n]; mats.append({"n": n, "r": c[0], "g": c[1], "b": c[2], "vidrio": True})
    else: print("FALTA", n)
json.dump({"materiales": mats}, open(os.path.join(OUT, f"materiales_mostrador_{Q}.json"), "w"), separators=(",", ":")); print("MATERIALES", Q, sorted(used))
