"""The storeroom's furniture as the game takes it, without goods (the game lays the guild's real ones on it):
Resources/GremioNuevo/{alta,media,baja}/{EstanteAlmacen,ArmeroAlmacen,Perchero}.fbx and materiales_almacen_<quality>.json.
CALIDAD=<alta|media|baja> ESTILO=A blender -b --factory-startup --python almacen_unity.py     after entregar.py (calidad_todo.sh)."""
import sys, os, json, math, shutil; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy
from mathutils import Matrix
bpy.ops.wm.read_factory_settings(use_empty=True)
import piezas, almacen as A
Q = piezas.CALIDAD; ENT = os.path.join(HERE, "salida", "entrega")
OUT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "Juego", "Assets", "Resources", "GremioNuevo")); used = set()
carve = piezas.Piece.text
piezas.Piece.text = lambda p, s, *q: carve(p, s, *q) if s == "ARMAS DEL GREMIO" else None   # the game writes each product's name
for name, make in (("EstanteAlmacen", lambda: A.estante(1, 0)), ("ArmeroAlmacen", lambda: A.armero(1, 0)), ("Perchero", lambda: A.perchero(1))):
    o = make().finish(); o.name = name; me = o.data; me.transform(Matrix.Rotation(math.pi, 4, "Z"))
    for i, m in enumerate(me.materials):
        n = m.name.split(".")[0]; me.materials[i] = bpy.data.materials.get("U_" + n) or bpy.data.materials.new("U_" + n); used.add(n)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    w = o.modifiers.new("n", "WEIGHTED_NORMAL"); w.keep_sharp, w.weight = True, 60
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, Q, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, use_mesh_modifiers=True, colors_type="SRGB", mesh_smooth_type="OFF", add_leaf_bones=False)
    print("PIEZA", Q, name, sum(len(p.vertices) - 2 for p in me.polygons), "tris", [round(v, 3) for v in o.dimensions], len(me.materials), "materiales"); bpy.data.objects.remove(o)
src = json.load(open(os.path.join(ENT, f"materiales_{Q}.json"), encoding="utf8")); mats = []; stem = lambda f: os.path.splitext(f)[0]
for n in sorted(used):
    m = src["opacos"][n]; mats.append({"n": n, "r": m["tinte"][0], "g": m["tinte"][1], "b": m["tinte"][2], "rug": m["rugosidad"], "met": m["metal"], "base": stem(m.get("base", "")), "nor": stem(m.get("relieve", "")), "fr": m.get("fuerza_relieve", 0)})
    for k in ("base", "relieve"):
        f = os.path.join(OUT, "texturas", m.get(k, "x"))
        if k in m and not os.path.exists(f): shutil.copyfile(os.path.join(ENT, "texturas", m[k]), f); print("TEXTURA", m[k])
json.dump({"materiales": mats}, open(os.path.join(OUT, f"materiales_almacen_{Q}.json"), "w"), separators=(",", ":")); print("MATERIALES", Q, sorted(used))
