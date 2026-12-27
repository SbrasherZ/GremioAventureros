"""Every piece to salida/fbx/<piece>.fbx as the game wants it (rules of herramientas/blender/LEEME.md), read back to check pivot, size and turn.
blender -b salida/gremio_nuevo.blend --python exportar.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida", "fbx"); os.makedirs(OUT, exist_ok=True); one = {}
for o in bpy.data.objects:
    if "pieza" in o: one.setdefault(o["pieza"], o)
box = lambda o: [round(f(v.co[i] for v in o.data.vertices), 3) for f in (min, max) for i in range(3)]
bad, size = [], 0
for k, src in sorted(one.items()):
    o = bpy.data.objects.new(k + "_x", src.data); bpy.context.scene.collection.objects.link(o); w = o.modifiers.new("n", "WEIGHTED_NORMAL"); w.keep_sharp, w.weight = True, 60
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; f = os.path.join(OUT, k.replace(".", "_") + ".fbx"); o.name = k + "_pieza"
    bpy.ops.export_scene.fbx(filepath=f, use_selection=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, use_mesh_modifiers=True, colors_type="SRGB", mesh_smooth_type="OFF", add_leaf_bones=False)
    size += os.path.getsize(f); old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); new = list(set(bpy.data.objects) - old); q = new[0]; bpy.context.view_layer.update()
    a = box(o); pts = [q.matrix_world @ v.co for v in q.data.vertices]; b = [round(g(p[i] for p in pts), 3) for g in (min, max) for i in range(3)]
    if len(new) != 1 or max(abs(x - y) for x, y in zip(a, b)) > .002 or q.location.length > 1e-4 or not q.data.color_attributes or not q.data.uv_layers: bad.append((k, len(new), a, b))
    for n in new + [o]: bpy.data.objects.remove(n)
print("EXPORTADAS", len(one), "MB", round(size / 1e6, 1), "MALAS", bad)
