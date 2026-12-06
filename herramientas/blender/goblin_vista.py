# Checks goblin_unity.py's result: renders the rest pose and frames of its re-baked takes (Workbench, 3/4 view).
# blender -b salida/goblin_unity.blend --python goblin_vista.py -- <out_dir>
import math
import os
import sys

import bpy
from mathutils import Vector

out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
scene = bpy.context.scene
arm = bpy.data.objects["Goblin_Rig"]
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "OBJECT"
scene.render.resolution_x, scene.render.resolution_y = 600, 700
for o in bpy.data.objects:
    if o.type == "MESH":
        o.color = (0.45, 0.6, 0.3, 1) if o.name == "Goblin" else (0.5, 0.3, 0.2, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = Vector((1.6, 2.6, 0.9))  # in front (the goblin faces +Y) and to its left
cam.rotation_euler = (Vector((0, 0, 0.6)) - cam.location).to_track_quat("-Z", "Y").to_euler()

shots = [("rest", None, 1)]
for name, frac in (("GB_Idle", 0.5), ("GB_Walk", 0.25), ("GB_AttackOne", 0.45), ("GB_Death", 1.0)):
    act = bpy.data.actions[name]
    shots.append((name, act, round(1 + frac * (act.frame_range[1] - 1))))
for label, act, frame in shots:
    arm.animation_data.action = act
    if act is not None and hasattr(arm.animation_data, "action_slot") and act.slots:
        arm.animation_data.action_slot = act.slots[0]
    scene.frame_set(frame)
    scene.render.filepath = os.path.join(out, f"{label}.png")
    bpy.ops.render.render(write_still=True)
    print("shot", label, frame)
