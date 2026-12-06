# Prints what the downloaded goblin FBX holds: bones (with head positions), meshes, materials, actions and their frame ranges.
# blender -b --factory-startup --python goblin_inspeccion.py
import bpy, os

SRC = os.path.join(os.path.dirname(__file__), "descargas", "goblin_bagatir", "original", "source", "Goblin low for bake.fbx")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
for o in bpy.data.objects:
    print("OBJ", o.type, o.name, "parent", o.parent.name if o.parent else None, "scale", tuple(round(s, 4) for s in o.scale),
          "rot", tuple(round(r, 3) for r in o.rotation_euler), "dims", tuple(round(d, 3) for d in o.dimensions))
    if o.type == "MESH":
        print("   mats", [m.name for m in o.data.materials], "groups", len(o.vertex_groups), "keys", o.data.shape_keys and [k.name for k in o.data.shape_keys.key_blocks])
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mw = arm.matrix_world
for b in arm.data.bones:
    h = mw @ b.head_local
    t = mw @ b.tail_local
    print("BONE", repr(b.name), "parent", b.parent.name if b.parent else None, "head", tuple(round(v, 3) for v in h), "tail", tuple(round(v, 3) for v in t))
for a in bpy.data.actions:
    print("ACTION", a.name, tuple(a.frame_range), "users", a.users)
print("FPS", bpy.context.scene.render.fps)
for m in bpy.data.materials:
    if m.node_tree:
        print("MAT", m.name, [(n.type, n.image.name if getattr(n, "image", None) else "") for n in m.node_tree.nodes])
