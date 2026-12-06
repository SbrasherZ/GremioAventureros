# Landmarks of the goblin's head on goblin_unity.py's result (faces +Y): ear tips, nose tip, chin, brow, belly, to place
# the shape keys. blender -b salida/goblin_unity.blend --python goblin_medidas.py
import bpy
from mathutils import Vector

o = bpy.data.objects["Goblin"]
me = o.data
head = o.vertex_groups["Head"].index
neck = o.vertex_groups["Neck"].index


def w(v, g):
    return next((x.weight for x in v.groups if x.group == g), 0)


hv = [v for v in me.vertices if w(v, head) > 0.5]
print("head verts", len(hv), "z", round(min(v.co.z for v in hv), 3), round(max(v.co.z for v in hv), 3))
for side in (1, -1):
    tip = max(hv, key=lambda v: side * v.co.x)
    print("ear tip", side, tuple(round(c, 3) for c in tip.co))
front = max(hv, key=lambda v: v.co.y)
print("nose tip", tuple(round(c, 3) for c in front.co))
low = [v for v in hv if abs(v.co.x) < 0.03]
for z in [x / 100 for x in range(88, 125, 2)]:
    band = [v for v in low if abs(v.co.z - z) < 0.01]
    if band:
        f = max(band, key=lambda v: v.co.y)
        b = min(band, key=lambda v: v.co.y)
        wid = max(abs(v.co.x) for v in hv if abs(v.co.z - z) < 0.01 and abs(v.co.y - 0.03) < 0.06) if any(abs(v.co.z - z) < 0.01 and abs(v.co.y - 0.03) < 0.06 for v in hv) else 0
        print(f"z {z:.2f} front y {f.co.y:.3f} back y {b.co.y:.3f} halfwidth {wid:.3f}")
for name in ("Head", "Neck", "Chest", "Spine", "Hips"):
    b = bpy.data.objects["Goblin_Rig"].data.bones[name]
    print("bone", name, tuple(round(c, 3) for c in b.head_local), tuple(round(c, 3) for c in b.tail_local))
body = [v for v in me.vertices if abs(v.co.x) < 0.04]
for z in [x / 100 for x in range(50, 95, 5)]:
    band = [v for v in body if abs(v.co.z - z) < 0.01]
    if band:
        print(f"torso z {z:.2f} front y {max(v.co.y for v in band):.3f} back y {min(v.co.y for v in band):.3f}")
