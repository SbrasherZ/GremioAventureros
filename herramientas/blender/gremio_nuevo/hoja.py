"""Test sheet of pieces: blender -b --factory-startup --python hoja.py -- salida.jpg pieza[:turn] ..."""
import sys, os, math, importlib; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import piezas, muebles as M, luz
a = sys.argv[sys.argv.index("--") + 1:]; out, names = os.path.abspath(a[0]), [n for n in a[1:] if n != "gente"]
bpy.ops.wm.read_factory_settings(use_empty=True)
x = 0; obs = []
class Old:
    """A piece as the game has it today: its FBX with the textures BlenderPropLoader gives it."""
    def __init__(self, n): self.n = n
    def finish(self):
        import piezas; old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(piezas.ROOT, "Juego", "Assets", "Resources", "Modelos", "Gremio", self.n + ".fbx"))
        new = [o for o in set(bpy.data.objects) - old if o.type == "MESH"]; bpy.ops.object.select_all(action="DESELECT")
        for o in new: w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w; o.select_set(True)
        bpy.context.view_layer.objects.active = new[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.parent = None; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        for m in o.data.materials:
            k = m.name; metal = any(q in k for q in ("Iron", "Brass", "Gold", "Bronze", "Copper")); tex = "acero" if metal else "brown_leather" if "Leather" in k else "rough_linen" if any(q in k for q in ("Cloth", "Paper", "Linen", "Velvet", "Cork", "Book")) else "stone_brick_wall_001" if "Stone" in k else "oak_veneer_01"
            tint = (.90, .70, .28) if any(q in k for q in ("Brass", "Gold", "Copper")) else (.30, .32, .36) if metal else (.55, .32, .18) if "Leather" in k else (.94, .88, .74) if "Paper" in k else (.62, .14, .14) if "Cloth" in k or "Velvet" in k else (.58, .56, .53) if "Stone" in k else (.46, .30, .20) if any(q in k for q in ("Dark", "Trim")) else (.66, .34, .20) if "Noble" in k else (.92, .78, .62) if k.startswith(("Wood", "Guild")) else (.84, .64, .44)
            m.use_nodes = True; t = m.node_tree; b = next(q for q in t.nodes if q.type == "BSDF_PRINCIPLED"); im = t.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(piezas.S("acero")[0] if metal else piezas.T(tex)[0], check_existing=True); mu = t.nodes.new("ShaderNodeVectorMath"); mu.operation = "MULTIPLY"; mu.inputs[1].default_value = tint
            t.links.new(im.outputs[0], mu.inputs[0]); t.links.new(mu.outputs[0], b.inputs["Base Color"]); b.inputs["Metallic"].default_value = .88 if metal else 0; b.inputs["Roughness"].default_value = .45 if metal else .68
        return o


for n in names:
    n, _, t = n.partition(":"); f = M
    if n.startswith("hoy="): f = type("F", (), {"x": staticmethod(lambda n=n: Old(n[4:]))}); n = "x"
    if "." in n: mod, n = n.split("."); f = importlib.import_module(mod)
    o = getattr(f, n)(); ob = o.finish(); obs.append((ob, o)); t = float(t or 0); ob.rotation_euler.z = math.radians(t); bpy.context.view_layer.update()
    c = [ob.matrix_world @ Vector(b) for b in ob.bound_box]; lo, hi = min(p.x for p in c), max(p.x for p in c); ob.location.x = x - lo; ob.location.z = max(0, -min(p.z for p in c)) if min(p.z for p in c) < -.05 else 0; x += hi - lo + .35
    print("PIEZA", n, len(ob.data.vertices), sum(len(p.vertices) - 2 for p in ob.data.polygons), "tris", [round(max(p[i] for p in c) - min(p[i] for p in c), 3) for i in range(3)], "z min", round(min(p.z for p in c), 4))
if "gente" in a: import figuras; figuras.people([("jefe", x + .30, 0, 0)]); x += .85
luz.sheet_scene(obs, x - .35); luz.render(out, 1600, 900)
