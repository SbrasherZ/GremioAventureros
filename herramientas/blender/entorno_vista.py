"""Check picture of the rebuilt plants (entorno_vegetacion.py): imports the game FBX files back, dresses them with their
atlas and bark the way Game/Greenery.cs does, stands a few on a plane and renders one view.

  D:\\Blender\\blender.exe --background --factory-startup --python entorno_vista.py -- <out.png> [lod] [name ...]
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
V = os.path.join(HERE, "descargas", "entorno_staging", "Juego", "Assets", "Resources", "Terceros", "Entorno", "vegetacion")
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = args[0] if args else os.path.join(HERE, "descargas", "entorno", "vista.png")
lod = args[1] if len(args) > 1 else "lod0"
names = args[2:] or ["pino_a", "abeto_a", "arbol_a", "arbol_d", "matorral_a", "arbusto_c", "arbusto_a", "helecho_a", "pasto_a",
                     "pasto_alto", "flor_amarilla", "tronco_a", "tocon_a", "roca_a"]

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
for engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        scene.render.engine = engine
        break
    except TypeError:
        pass
scene.view_settings.view_transform = "Standard"
world = bpy.data.worlds.new("w")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.70, 0.90, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
scene.world = world


def material(name, colour, cut):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(colour)
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    if cut:
        nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        for attr, value in (("blend_method", "HASHED"), ("surface_render_method", "DITHERED")):
            try:
                setattr(mat, attr, value)
            except (AttributeError, TypeError):
                pass
    mat.use_backface_culling = False
    return mat


x = 0.0
for name in names:
    folder = os.path.join(V, name)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, name + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    width = max((max(o.dimensions.x, o.dimensions.y) for o in new), default=1.0)
    x += width * 0.5
    for o in new:
        keep = lod in o.name
        o.hide_render = not keep
        o.location.x += x
        if not keep:
            continue
        if o.name.endswith("_hojas"):
            o.data.materials.clear()
            o.data.materials.append(material(name + "_h", os.path.join(folder, name + "_hojas.png"), True))
        elif o.name.endswith("_lod2"):
            o.data.materials.clear()
            o.data.materials.append(material(name + "_c", os.path.join(folder, name + "_cartel.png"), True))
        else:
            o.data.materials.clear()
            o.data.materials.append(material(name + "_m", os.path.join(folder, name + "_corteza_base.jpg"), False))
    x += width * 0.5 + 0.4

bpy.ops.mesh.primitive_plane_add(size=400)
ground = bpy.context.object
gm = bpy.data.materials.new("suelo")
gm.use_nodes = True
next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.20, 0.30, 0.12, 1)
ground.data.materials.append(gm)

sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
sun.data.energy = 4.0
sun.rotation_euler = (math.radians(50), 0, math.radians(35))
scene.collection.objects.link(sun)

cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
cam.data.lens = 28
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = (x * 0.5, -max(14.0, x * 0.62), 1.7)
cam.rotation_euler = (math.radians(86), 0, 0)
scene.render.resolution_x, scene.render.resolution_y = 1920, 700
scene.render.filepath = out
bpy.ops.render.render(write_still=True)
print("VISTA", out)
