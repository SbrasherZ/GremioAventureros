# One head close-up per shape key of goblin_unity.py (at full), plus the body for the belly, to judge them by eye.
# blender -b salida/goblin_unity.blend --python goblin_claves.py -- <out_dir>
import os
import sys

import bpy
from mathutils import Vector

out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "OBJECT"
scene.render.resolution_x, scene.render.resolution_y = 400, 400
body = bpy.data.objects["Goblin"]
for o in bpy.data.objects:
    if o.type == "MESH":
        o.color = (0.45, 0.6, 0.3, 1) if o.name == "Goblin" else (0.5, 0.3, 0.2, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scene.collection.objects.link(cam)
scene.camera = cam
keys = body.data.shape_keys.key_blocks
for k in [k.name for k in keys]:
    for kb in keys:
        kb.value = 1.0 if kb.name == k and k != "Basis" else 0.0
    belly = k == "Panza"
    target = Vector((0, 0, 0.75 if belly else 1.09))
    cam.location = target + (Vector((1.1, 1.5, 0.1)) if belly else Vector((0.45, 0.5, 0.05)))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, f"{k}.png")
    bpy.ops.render.render(write_still=True)
