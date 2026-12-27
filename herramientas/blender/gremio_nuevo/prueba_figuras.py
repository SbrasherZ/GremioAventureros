import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, luz, figuras
bpy.ops.wm.read_factory_settings(use_empty=True); figuras.people([(w, i * 1.0, 0, 0 if i % 2 else 25) for i, w in enumerate(figuras.WHO)])
class O: matrix_world = __import__("mathutils").Matrix(); bound_box = [(-.5, 0, 0), (3.5, 0, 1.9)]
luz.sheet_scene([(O, 0)], 3.0); luz.render(sys.argv[-1], 1200)
