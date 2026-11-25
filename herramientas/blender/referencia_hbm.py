"""Renders the male bodies of Blender Studio's Human Base Meshes (CC0) as a 3D reference sheet.

    blender --background --factory-startup --disable-autoexec --python referencia_hbm.py

Downloaded by hand (descargas/human_base_meshes/, not in git). Only reads the .blend; nothing from it is run.
Out: docs/galeria/personajes/referencia_hbm_hombre.png (front, three quarters, profile of each male body).
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import personajes_galeria as pg  # noqa: E402

SRC = os.path.join(DIR, "descargas", "human_base_meshes", "contenido", "human-base-meshes-bundle-v1.4.1",
                   "human_base_meshes_bundle.blend")
NAMES = ("GEO-body_male_stylized", "GEO-body_male_realistic")
TILES = os.path.join(DIR, "salida", "madura", "_tiles_hbm")


def main():
    os.makedirs(TILES, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=SRC)
    scene = bpy.context.scene
    present = [n for n in NAMES if n in bpy.data.objects]
    print("@@ present", present, [o.name for o in bpy.data.objects if "male" in o.name and "body" in o.name][:12])
    for o in bpy.data.objects:
        o.hide_render = True
    scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading
    sh.light, sh.color_type, sh.single_color = "STUDIO", "SINGLE", (0.86, 0.78, 0.70)
    scene.display.render_aa = "8"
    scene.render.resolution_x = scene.render.resolution_y = 420
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.world = bpy.data.worlds.new("w")
    scene.world.color = (0.6, 0.62, 0.66)
    rows = []
    for name in present:
        ob = bpy.data.objects[name]
        ob.hide_render = False
        dims = ob.dimensions
        c = ob.matrix_world @ Vector([sum(v[i] for v in ob.bound_box) / 8 for i in range(3)])
        row = []
        for lab, rz in (("frente", 0), ("tres cuartos", 35), ("perfil", 90)):
            r = Matrix.Rotation(math.radians(rz), 4, "Z")
            cam.location = c + r @ Vector((0, -6, 0))
            cam.rotation_euler = (math.radians(90), 0, math.radians(rz))
            cam.data.ortho_scale = max(dims.z, 1.0) * 1.1
            p = os.path.join(TILES, "%s_%s.png" % (name, lab.replace(" ", "_")))
            scene.render.filepath = p
            bpy.ops.render.render(write_still=True)
            row.append(p)
        rows.append(row)
        ob.hide_render = True
    pg.stitch(rows, os.path.join(pg.GAL, "referencia_hbm_hombre.png"))


main()
