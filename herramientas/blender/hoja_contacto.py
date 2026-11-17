"""Render a contact sheet of every exported FBX (re-imported, as Unity gets it).

    blender --background --factory-startup --python hoja_contacto.py -- [out.png]

Each model is scaled to fit its cell; the label gives its real size in metres.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import comun  # noqa: E402
from generar_todo import GROUPS, OUT  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(DIR))
DEFAULT_PNG = os.path.join(ROOT, "docs", "galeria", "modelos", "recursos.png")
COLS, CELL, FIT, ROW = 5, 1.0, 0.56, 1.3


def model_paths():
    import importlib
    for g in GROUPS:
        mod = importlib.import_module(g)
        for name in mod.MODELS:
            yield name, os.path.join(OUT, mod.FOLDER, name + ".fbx")


def label(text, loc, size=0.07):
    cu = bpy.data.curves.new("lbl", "FONT")
    cu.body = text
    cu.size = size
    cu.align_x = "CENTER"
    ob = bpy.data.objects.new("lbl", cu)
    ob.location = loc
    ob.rotation_euler = (math.radians(40), 0, 0)
    mat = bpy.data.materials.new("lbl")
    mat.diffuse_color = (0.05, 0.05, 0.05, 1)
    cu.materials.append(mat)
    bpy.context.scene.collection.objects.link(ob)


def main():
    png = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else DEFAULT_PNG
    comun.reset_scene()
    scene = bpy.context.scene
    items = list(model_paths())
    rows = math.ceil(len(items) / COLS)
    for i, (name, path) in enumerate(items):
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=path)  # default: -Z forward, Y up
        (ob,) = [o for o in scene.objects if o not in before]
        d = ob.dimensions
        k = FIT * CELL / max(d)
        cx = (i % COLS - (COLS - 1) / 2) * CELL
        cy = ((rows - 1) / 2 - i // COLS) * ROW
        ob.scale = (k, k, k)
        ob.location = (cx, cy, 0)
        label(f"{name}  {d.x:.2f}x{d.y:.2f}x{d.z:.2f}", (cx, cy - ROW * 0.42, 0.0))
    # ground
    bpy.ops.mesh.primitive_plane_add(size=40)
    g = bpy.context.active_object
    gm = bpy.data.materials.new("suelo")
    gm.diffuse_color = (0.55, 0.56, 0.58, 1)
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.5, 0.51, 0.53, 1)
    g.data.materials.append(gm)
    for lm in (m for m in bpy.data.materials if m.name.startswith("lbl")):
        lm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.02, 0.02, 1)
    # light and camera
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
    sun.data.energy = 3.5
    sun.data.angle = math.radians(8)
    sun.rotation_euler = (math.radians(40), math.radians(-25), math.radians(20))
    scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new("mundo")
    scene.world.color = (0.6, 0.62, 0.66)
    if scene.world.node_tree is None:
        scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.6, 0.62, 0.66, 1)
        bg.inputs["Strength"].default_value = 0.9
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = COLS * CELL + 0.2
    cam.rotation_euler = (math.radians(40), 0, 0)
    cam.location = Vector((0, -6.43, 7.66))
    cam.data.shift_y = 0.02
    scene.collection.objects.link(cam)
    scene.camera = cam
    r = scene.render
    r.engine = "BLENDER_EEVEE"
    r.resolution_x, r.resolution_y = 1600, 1560
    r.filepath = png
    scene.view_settings.view_transform = "Standard"
    os.makedirs(os.path.dirname(png), exist_ok=True)
    bpy.ops.render.render(write_still=True)
    print("contact sheet:", png)


if __name__ == "__main__":
    main()
