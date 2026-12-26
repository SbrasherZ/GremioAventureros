import bpy
import math
import os
from mathutils import Vector

OUT_MODELS = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
OUT_ICONS = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Iconos"
os.makedirs(OUT_MODELS, exist_ok=True)
os.makedirs(OUT_ICONS, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, metallic=0.0, roughness=0.55, emission=None, emission_strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return m


def add_cube(name, loc, scale, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    return o


def add_cyl(name, loc, radius, depth, mat, verts=16, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    return o


def add_cone(name, loc, r1, r2, depth, mat, verts=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    return o


def add_sphere(name, loc, scale, mat, segs=16, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return o


def join_and_export(filename):
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    out_obj = bpy.context.active_object
    out_obj.name = os.path.splitext(filename)[0]
    path = os.path.join(OUT_MODELS, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        axis_forward='Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE',
    )
    print(f"EXPORTED {path} ({len(out_obj.data.polygons)} polys)")


def render_icon(filename, cam_loc=(2.2, -2.5, 1.8), target=(0, 0, 0.55), lens=50):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 16
    scene.render.resolution_x = 256
    scene.render.resolution_y = 256
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'

    bpy.ops.object.camera_add(location=cam_loc)
    cam = bpy.context.active_object
    cam.data.lens = lens
    direction = Vector(target) - cam.location
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam

    # Warm key + cool rim lighting
    bpy.ops.object.light_add(type='AREA', location=(2.6, -2.0, 3.2))
    key = bpy.context.active_object
    key.data.energy = 140
    key.data.color = (1.0, 0.92, 0.80)
    key.data.size = 2.0

    bpy.ops.object.light_add(type='AREA', location=(-2.4, 2.2, 2.4))
    rim = bpy.context.active_object
    rim.data.energy = 90
    rim.data.color = (0.65, 0.82, 1.0)
    rim.data.size = 2.0

    out_path = os.path.join(OUT_ICONS, filename)
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"RENDERED ICON {out_path}")


def build_anvil(variant=0):
    clear_scene()
    wood = make_mat("WoodBlock", (0.28, 0.17, 0.09), 0.0, 0.78)
    iron = make_mat("AnvilIron", (0.22, 0.24, 0.28) if variant == 0 else (0.16, 0.18, 0.25), 0.88, 0.32)
    brass = make_mat("BrassBand", (0.78, 0.58, 0.22), 0.85, 0.35)
    ember = make_mat("RuneEmber", (1.0, 0.38, 0.08) if variant == 0 else (0.22, 0.75, 1.0), 0.0, 0.2,
                     emission=(1.0, 0.38, 0.08) if variant == 0 else (0.22, 0.75, 1.0), emission_strength=4.0)

    # Timber stump + iron bands
    add_cyl("Stump", (0, 0, 0.26), 0.36, 0.52, wood, verts=12)
    add_cyl("BandLow", (0, 0, 0.12), 0.375, 0.05, brass, verts=12)
    add_cyl("BandHigh", (0, 0, 0.44), 0.375, 0.05, brass, verts=12)

    # Anvil base, waist, body, horn & glowing rune strip
    add_cube("Base", (0, 0, 0.57), (0.62, 0.34, 0.10), iron)
    add_cube("Waist", (0, 0, 0.70), (0.34, 0.20, 0.20), iron)
    add_cube("Face", (0, 0, 0.86), (0.76, 0.28, 0.16), iron)
    add_cone("Horn", (0.56, 0, 0.84), 0.13, 0.02, 0.42, iron, verts=12, rot=(0, math.pi / 2, 0))
    add_cube("Heel", (-0.42, 0, 0.86), (0.22, 0.24, 0.12), iron)
    add_cube("RuneStripF", (0, -0.145, 0.86), (0.48, 0.02, 0.05), ember)
    add_cube("RuneStripB", (0, 0.145, 0.86), (0.48, 0.02, 0.05), ember)

    # Resting blacksmith hammer on top
    add_cyl("HammerHandle", (-0.12, 0.02, 0.99), 0.025, 0.42, wood, verts=8, rot=(math.pi / 2, 0.1, 0.45))
    add_cube("HammerHead", (-0.25, -0.14, 1.00), (0.14, 0.08, 0.08), iron, rot=(0, 0, 0.45))

    # Glowing coal pan beside stump
    add_cyl("CoalPan", (-0.52, 0.18, 0.16), 0.18, 0.10, iron, verts=10)
    add_sphere("Coal1", (-0.52, 0.18, 0.21), (0.10, 0.10, 0.05), ember, 10, 8)
    add_sphere("Coal2", (-0.44, 0.14, 0.20), (0.06, 0.06, 0.04), ember, 10, 8)

    if variant == 0:
        render_icon("yunque.png", cam_loc=(1.7, -1.9, 1.35), target=(0.0, 0.0, 0.58), lens=46)
    join_and_export(f"Yunque_v{variant}.fbx")


def build_hearth(variant=0):
    clear_scene()
    stone = make_mat("HearthStone", (0.34, 0.32, 0.30) if variant == 0 else (0.42, 0.36, 0.32), 0.0, 0.85)
    iron = make_mat("CauldronIron", (0.12, 0.12, 0.14), 0.82, 0.42)
    wood = make_mat("Firewood", (0.32, 0.18, 0.09), 0.0, 0.85)
    fire = make_mat("HearthFire", (1.0, 0.42, 0.06), 0.0, 0.1, emission=(1.0, 0.45, 0.08), emission_strength=5.0)
    soup = make_mat("SoupGlow", (0.88, 0.62, 0.22) if variant == 0 else (0.35, 0.82, 0.55), 0.0, 0.2,
                    emission=(0.88, 0.62, 0.22) if variant == 0 else (0.35, 0.82, 0.55), emission_strength=1.5)

    # Raised stone hearth ring
    add_cyl("HearthBase", (0, 0, 0.12), 0.72, 0.24, stone, verts=12)
    add_cyl("AshPit", (0, 0, 0.245), 0.52, 0.03, iron, verts=12)

    # Firewood + glowing flames
    for i in range(4):
        ang = i * math.pi * 0.5 + 0.3
        add_cyl(f"Log{i}", (math.cos(ang) * 0.18, math.sin(ang) * 0.18, 0.30), 0.055, 0.46, wood, verts=8,
                rot=(math.pi / 2, 0, ang))
    add_cone("FlameMain", (0, 0, 0.42), 0.20, 0.02, 0.36, fire, verts=10)
    add_cone("FlameSide1", (0.12, -0.06, 0.38), 0.10, 0.02, 0.24, fire, verts=8)
    add_cone("FlameSide2", (-0.11, 0.08, 0.36), 0.09, 0.02, 0.22, fire, verts=8)

    # Iron tripod + hanging cauldron
    for i in range(3):
        ang = i * (2.0 * math.pi / 3.0)
        bx, by = math.cos(ang) * 0.54, math.sin(ang) * 0.54
        tx, ty = 0.0, 0.0
        mx, my, mz = (bx + tx) * 0.5, (by + ty) * 0.5, 0.85
        tilt = math.atan2(0.54, 1.32)
        add_cyl(f"Tripod{i}", (mx, my, mz), 0.03, 1.48, iron, verts=8, rot=(tilt * math.sin(ang), -tilt * math.cos(ang), 0))
    add_cyl("Chain", (0, 0, 1.24), 0.02, 0.45, iron, verts=8)
    add_sphere("Cauldron", (0, 0, 0.78), (0.34, 0.34, 0.26), iron, 16, 12)
    add_cyl("CauldronRim", (0, 0, 0.96), 0.28, 0.06, iron, verts=16)
    add_cyl("SoupSurface", (0, 0, 0.975), 0.24, 0.02, soup, verts=16)

    if variant == 0:
        render_icon("fogon.png", cam_loc=(2.1, -2.2, 1.55), target=(0.0, 0.0, 0.68), lens=44)
    join_and_export(f"Fogon_v{variant}.fbx")


def build_podium(variant=0):
    clear_scene()
    oak = make_mat("PodiumOak", (0.34, 0.20, 0.11) if variant == 0 else (0.26, 0.14, 0.08), 0.0, 0.48)
    gold = make_mat("PodiumGold", (0.85, 0.66, 0.22), 0.88, 0.26)
    velvet = make_mat("PodiumVelvet", (0.58, 0.09, 0.14) if variant == 0 else (0.12, 0.24, 0.58), 0.0, 0.82)

    add_cube("Step", (0, 0, 0.06), (1.05, 0.78, 0.12), oak)
    add_cube("Body", (0, 0, 0.62), (0.76, 0.48, 1.00), oak)
    add_cube("TrimL", (-0.39, -0.25, 0.62), (0.06, 0.05, 1.02), gold)
    add_cube("TrimR", (0.39, -0.25, 0.62), (0.06, 0.05, 1.02), gold)
    add_cube("Runner", (0, -0.25, 0.68), (0.34, 0.03, 0.86), velvet)
    add_cube("CrestPlate", (0, -0.27, 0.84), (0.20, 0.02, 0.22), gold)
    add_cube("DeskTop", (0, 0.02, 1.15), (0.94, 0.62, 0.08), oak, rot=(0.18, 0, 0))
    add_cube("TopVelvet", (0, 0.01, 1.195), (0.72, 0.44, 0.02), velvet, rot=(0.18, 0, 0))

    # Gavel + brass bell
    add_cyl("GavelHandle", (0.20, -0.02, 1.24), 0.02, 0.28, oak, verts=8, rot=(0, math.pi / 2, 0.25))
    add_cyl("GavelHead", (0.07, -0.05, 1.25), 0.048, 0.12, gold, verts=10, rot=(math.pi / 2, 0, 0.25))
    add_cone("Bell", (-0.24, -0.02, 1.26), 0.08, 0.02, 0.09, gold, verts=12)

    if variant == 0:
        render_icon("podio_subasta.png", cam_loc=(1.9, -2.3, 1.65), target=(0.0, 0.0, 0.68), lens=44)
    join_and_export(f"PodioSubasta_v{variant}.fbx")


def build_mascot_slime():
    clear_scene()
    gel = make_mat("SlimeGel", (0.18, 0.68, 1.0), 0.05, 0.12, emission=(0.12, 0.50, 0.95), emission_strength=0.45)
    eye = make_mat("SlimeEye", (0.06, 0.08, 0.15), 0.0, 0.2)
    cheek = make_mat("SlimeCheek", (1.0, 0.48, 0.62), 0.0, 0.5, emission=(1.0, 0.45, 0.58), emission_strength=0.3)
    crown = make_mat("SlimeCrown", (1.0, 0.80, 0.20), 0.88, 0.25)

    add_sphere("Body", (0, 0, 0.24), (0.30, 0.28, 0.24), gel, 20, 14)
    add_sphere("EyeL", (-0.10, -0.25, 0.26), (0.042, 0.025, 0.055), eye, 10, 8)
    add_sphere("EyeR", (0.10, -0.25, 0.26), (0.042, 0.025, 0.055), eye, 10, 8)
    add_sphere("CheekL", (-0.16, -0.22, 0.20), (0.045, 0.02, 0.028), cheek, 10, 8)
    add_sphere("CheekR", (0.16, -0.22, 0.20), (0.045, 0.02, 0.028), cheek, 10, 8)
    add_cyl("CrownBase", (0, 0, 0.47), 0.09, 0.05, crown, verts=8)
    for i in range(4):
        a = i * math.pi * 0.5
        add_cone(f"CrownTip{i}", (math.cos(a) * 0.075, math.sin(a) * 0.075, 0.52), 0.028, 0.005, 0.07, crown, verts=6)

    render_icon("mascota_gremio.png", cam_loc=(0.9, -1.25, 0.65), target=(0.0, 0.0, 0.26), lens=48)
    join_and_export("MascotaSlime_v0.fbx")


def build_mascot_fox():
    clear_scene()
    fur = make_mat("FoxFur", (0.95, 0.42, 0.14), 0.0, 0.68)
    cream = make_mat("FoxCream", (0.98, 0.90, 0.78), 0.0, 0.72)
    flame = make_mat("FoxFlame", (1.0, 0.62, 0.12), 0.0, 0.2, emission=(1.0, 0.52, 0.08), emission_strength=2.2)
    eye = make_mat("FoxEye", (0.08, 0.08, 0.12), 0.0, 0.2)

    add_sphere("Body", (0, 0.04, 0.24), (0.20, 0.28, 0.18), fur, 14, 10)
    add_sphere("Chest", (0, -0.14, 0.24), (0.15, 0.14, 0.15), cream, 12, 10)
    add_sphere("Head", (0, -0.18, 0.46), (0.18, 0.17, 0.15), fur, 14, 10)
    add_cone("Snout", (0, -0.34, 0.43), 0.07, 0.02, 0.14, cream, verts=10, rot=(-math.pi / 2, 0, 0))
    add_cone("EarL", (-0.11, -0.16, 0.63), 0.055, 0.01, 0.16, fur, verts=8, rot=(0, -0.18, 0))
    add_cone("EarR", (0.11, -0.16, 0.63), 0.055, 0.01, 0.16, fur, verts=8, rot=(0, 0.18, 0))
    add_sphere("EyeL", (-0.08, -0.32, 0.49), (0.026, 0.02, 0.032), eye, 8, 8)
    add_sphere("EyeR", (0.08, -0.32, 0.49), (0.026, 0.02, 0.032), eye, 8, 8)
    add_sphere("Tail", (0, 0.34, 0.34), (0.13, 0.22, 0.14), fur, 12, 10)
    add_sphere("TailFlame", (0, 0.50, 0.44), (0.09, 0.10, 0.12), flame, 10, 8)
    for lx, ly in [(-0.11, -0.12), (0.11, -0.12), (-0.11, 0.18), (0.11, 0.18)]:
        add_cyl(f"Leg_{lx}_{ly}", (lx, ly, 0.09), 0.045, 0.18, cream, verts=8)
    join_and_export("MascotaZorro_v0.fbx")


def build_mascot_owl():
    clear_scene()
    feather = make_mat("OwlFeather", (0.34, 0.28, 0.56), 0.0, 0.72)
    belly = make_mat("OwlBelly", (0.86, 0.88, 0.96), 0.0, 0.78)
    gold = make_mat("OwlGold", (0.98, 0.78, 0.22), 0.5, 0.35, emission=(0.98, 0.78, 0.22), emission_strength=0.6)

    add_sphere("Body", (0, 0, 0.32), (0.22, 0.20, 0.26), feather, 16, 12)
    add_sphere("Belly", (0, -0.11, 0.28), (0.15, 0.12, 0.18), belly, 12, 10)
    add_sphere("Head", (0, -0.02, 0.58), (0.18, 0.16, 0.15), feather, 14, 10)
    add_cone("Beak", (0, -0.18, 0.56), 0.042, 0.008, 0.09, gold, verts=6, rot=(-math.pi / 2, 0, 0))
    add_sphere("EyeL", (-0.075, -0.15, 0.61), (0.042, 0.02, 0.042), gold, 10, 8)
    add_sphere("EyeR", (0.075, -0.15, 0.61), (0.042, 0.02, 0.042), gold, 10, 8)
    add_cone("TuftL", (-0.12, -0.02, 0.73), 0.04, 0.008, 0.10, feather, verts=6, rot=(0, -0.35, 0))
    add_cone("TuftR", (0.12, -0.02, 0.73), 0.04, 0.008, 0.10, feather, verts=6, rot=(0, 0.35, 0))
    add_sphere("WingL", (-0.23, 0.02, 0.34), (0.08, 0.14, 0.20), feather, 10, 8)
    add_sphere("WingR", (0.23, 0.02, 0.34), (0.08, 0.14, 0.20), feather, 10, 8)
    join_and_export("MascotaBuho_v0.fbx")


def build_mascot_dragon():
    clear_scene()
    scale = make_mat("DragonScale", (0.16, 0.56, 0.36), 0.25, 0.38)
    belly = make_mat("DragonBelly", (0.95, 0.82, 0.42), 0.1, 0.55)
    horn = make_mat("DragonHorn", (0.96, 0.90, 0.76), 0.0, 0.42)
    gem = make_mat("DragonGem", (1.0, 0.28, 0.18), 0.1, 0.15, emission=(1.0, 0.32, 0.18), emission_strength=2.4)

    add_sphere("Body", (0, 0.02, 0.28), (0.20, 0.25, 0.20), scale, 16, 12)
    add_sphere("Belly", (0, -0.10, 0.26), (0.14, 0.12, 0.16), belly, 12, 10)
    add_sphere("Head", (0, -0.14, 0.52), (0.17, 0.19, 0.14), scale, 14, 10)
    add_cone("HornL", (-0.10, -0.06, 0.67), 0.032, 0.008, 0.14, horn, verts=8, rot=(0.25, -0.25, 0))
    add_cone("HornR", (0.10, -0.06, 0.67), 0.032, 0.008, 0.14, horn, verts=8, rot=(0.25, 0.25, 0))
    add_sphere("EyeL", (-0.08, -0.29, 0.54), (0.032, 0.02, 0.032), gem, 8, 8)
    add_sphere("EyeR", (0.08, -0.29, 0.54), (0.032, 0.02, 0.032), gem, 8, 8)
    add_cone("Tail", (0, 0.32, 0.22), 0.09, 0.015, 0.34, scale, verts=8, rot=(math.pi / 2 + 0.25, 0, 0))
    add_cube("WingL", (-0.28, 0.08, 0.42), (0.30, 0.03, 0.22), belly, rot=(0.2, 0.35, 0.4))
    add_cube("WingR", (0.28, 0.08, 0.42), (0.30, 0.03, 0.22), belly, rot=(0.2, -0.35, -0.4))
    join_and_export("MascotaDragon_v0.fbx")


if __name__ == "__main__":
    build_anvil(0)
    build_anvil(1)
    build_hearth(0)
    build_hearth(1)
    build_podium(0)
    build_podium(1)
    build_mascot_slime()
    build_mascot_fox()
    build_mascot_owl()
    build_mascot_dragon()
    print("ALL v0.3.0 BLENDER ASSETS DONE")
