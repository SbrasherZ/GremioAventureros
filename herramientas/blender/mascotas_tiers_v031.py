import bpy
import math
import os

OUT_MODELS = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
os.makedirs(OUT_MODELS, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, metallic=0.0, roughness=0.65, emission=None, emission_strength=0.0):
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


def add_sphere(name, loc, scale, mat, segs=14, rings=10):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return o


def add_cyl(name, loc, radius, depth, mat, verts=10, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    return o


def add_cone(name, loc, r1, r2, depth, mat, verts=10, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    return o


def add_cube(name, loc, scale, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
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


def build_dog():
    clear_scene()
    fur = make_mat("DogFur", (0.76, 0.56, 0.34))
    cream = make_mat("DogCream", (0.94, 0.86, 0.74))
    collar = make_mat("DogCollar", (0.78, 0.14, 0.16), roughness=0.45)
    eye = make_mat("DogEye", (0.08, 0.06, 0.06), roughness=0.2)

    add_sphere("Body", (0, 0.03, 0.22), (0.19, 0.26, 0.17), fur)
    add_sphere("Chest", (0, -0.14, 0.23), (0.14, 0.13, 0.14), cream)
    add_cyl("Collar", (0, -0.14, 0.34), 0.115, 0.045, collar, verts=12, rot=(0.45, 0, 0))
    add_sphere("Head", (0, -0.17, 0.44), (0.16, 0.16, 0.14), fur)
    add_sphere("Snout", (0, -0.31, 0.41), (0.07, 0.09, 0.06), cream, 10, 8)
    add_sphere("Nose", (0, -0.39, 0.42), (0.025, 0.02, 0.02), eye, 8, 6)
    add_sphere("EarL", (-0.15, -0.14, 0.40), (0.045, 0.065, 0.11), fur, 8, 8)
    add_sphere("EarR", (0.15, -0.14, 0.40), (0.045, 0.065, 0.11), fur, 8, 8)
    add_sphere("EyeL", (-0.07, -0.30, 0.48), (0.024, 0.02, 0.028), eye, 8, 6)
    add_sphere("EyeR", (0.07, -0.30, 0.48), (0.024, 0.02, 0.028), eye, 8, 6)
    add_cone("Tail", (0, 0.28, 0.32), 0.045, 0.015, 0.20, fur, verts=8, rot=(-0.7, 0, 0))
    for lx, ly in [(-0.10, -0.11), (0.10, -0.11), (-0.10, 0.17), (0.10, 0.17)]:
        add_cyl(f"Leg_{lx}_{ly}", (lx, ly, 0.085), 0.045, 0.17, cream, verts=8)
    join_and_export("MascotaPerro_v0.fbx")


def build_cat():
    clear_scene()
    fur = make_mat("CatFur", (0.90, 0.62, 0.30))
    belly = make_mat("CatBelly", (0.98, 0.94, 0.86))
    eye = make_mat("CatEye", (0.18, 0.72, 0.32), roughness=0.2)
    nose = make_mat("CatNose", (0.95, 0.56, 0.62))

    add_sphere("Body", (0, 0.02, 0.20), (0.16, 0.24, 0.15), fur)
    add_sphere("Chest", (0, -0.12, 0.21), (0.12, 0.11, 0.12), belly)
    add_sphere("Head", (0, -0.15, 0.42), (0.15, 0.14, 0.13), fur)
    add_cone("EarL", (-0.10, -0.14, 0.56), 0.052, 0.01, 0.12, fur, verts=6, rot=(0, -0.18, 0))
    add_cone("EarR", (0.10, -0.14, 0.56), 0.052, 0.01, 0.12, fur, verts=6, rot=(0, 0.18, 0))
    add_sphere("EyeL", (-0.065, -0.27, 0.44), (0.028, 0.018, 0.032), eye, 8, 6)
    add_sphere("EyeR", (0.065, -0.27, 0.44), (0.028, 0.018, 0.032), eye, 8, 6)
    add_sphere("Nose", (0, -0.29, 0.40), (0.018, 0.015, 0.014), nose, 6, 6)
    add_cyl("Tail", (0, 0.26, 0.38), 0.028, 0.34, fur, verts=8, rot=(-0.22, 0, 0))
    for lx, ly in [(-0.085, -0.10), (0.085, -0.10), (-0.085, 0.15), (0.085, 0.15)]:
        add_cyl(f"Leg_{lx}_{ly}", (lx, ly, 0.08), 0.036, 0.16, belly, verts=8)
    join_and_export("MascotaGato_v0.fbx")


def build_wolf_pup():
    clear_scene()
    fur = make_mat("WolfFur", (0.44, 0.47, 0.52))
    chest = make_mat("WolfChest", (0.82, 0.84, 0.88))
    eye = make_mat("WolfEye", (0.95, 0.78, 0.22), roughness=0.2, emission=(0.95, 0.78, 0.22), emission_strength=0.4)
    nose = make_mat("WolfNose", (0.08, 0.08, 0.10), roughness=0.2)

    add_sphere("Body", (0, 0.03, 0.25), (0.21, 0.29, 0.18), fur)
    add_sphere("Fluff", (0, -0.13, 0.28), (0.18, 0.15, 0.16), chest)
    add_sphere("Head", (0, -0.18, 0.48), (0.18, 0.17, 0.15), fur)
    add_cone("Snout", (0, -0.34, 0.44), 0.075, 0.025, 0.16, chest, verts=8, rot=(-math.pi / 2, 0, 0))
    add_sphere("Nose", (0, -0.42, 0.45), (0.022, 0.02, 0.02), nose, 6, 6)
    add_cone("EarL", (-0.11, -0.16, 0.65), 0.055, 0.01, 0.15, fur, verts=6, rot=(0, -0.15, 0))
    add_cone("EarR", (0.11, -0.16, 0.65), 0.055, 0.01, 0.15, fur, verts=6, rot=(0, 0.15, 0))
    add_sphere("EyeL", (-0.08, -0.32, 0.51), (0.024, 0.018, 0.028), eye, 8, 6)
    add_sphere("EyeR", (0.08, -0.32, 0.51), (0.024, 0.018, 0.028), eye, 8, 6)
    add_sphere("Tail", (0, 0.34, 0.32), (0.10, 0.20, 0.10), fur, 10, 8)
    for lx, ly in [(-0.11, -0.12), (0.11, -0.12), (-0.11, 0.19), (0.11, 0.19)]:
        add_cyl(f"Leg_{lx}_{ly}", (lx, ly, 0.10), 0.048, 0.20, fur, verts=8)
    join_and_export("MascotaLobo_v0.fbx")


def build_forest_fox():
    clear_scene()
    fur = make_mat("ForestFoxFur", (0.82, 0.36, 0.14))
    cream = make_mat("ForestFoxCream", (0.96, 0.90, 0.80))
    dark = make_mat("ForestFoxDark", (0.18, 0.12, 0.09))

    add_sphere("Body", (0, 0.04, 0.23), (0.18, 0.26, 0.16), fur)
    add_sphere("Chest", (0, -0.13, 0.23), (0.13, 0.12, 0.13), cream)
    add_sphere("Head", (0, -0.17, 0.44), (0.16, 0.16, 0.14), fur)
    add_cone("Snout", (0, -0.32, 0.41), 0.065, 0.018, 0.14, cream, verts=8, rot=(-math.pi / 2, 0, 0))
    add_cone("EarL", (-0.10, -0.15, 0.60), 0.052, 0.008, 0.15, fur, verts=6, rot=(0, -0.18, 0))
    add_cone("EarR", (0.10, -0.15, 0.60), 0.052, 0.008, 0.15, fur, verts=6, rot=(0, 0.18, 0))
    add_sphere("EyeL", (-0.072, -0.30, 0.47), (0.022, 0.018, 0.026), dark, 8, 6)
    add_sphere("EyeR", (0.072, -0.30, 0.47), (0.022, 0.018, 0.026), dark, 8, 6)
    add_sphere("Tail", (0, 0.34, 0.30), (0.11, 0.22, 0.11), fur, 10, 8)
    add_sphere("TailTip", (0, 0.50, 0.32), (0.07, 0.09, 0.07), cream, 8, 8)
    for lx, ly in [(-0.10, -0.11), (0.10, -0.11), (-0.10, 0.17), (0.10, 0.17)]:
        add_cyl(f"Leg_{lx}_{ly}", (lx, ly, 0.085), 0.038, 0.17, dark, verts=8)
    join_and_export("MascotaZorroComun_v0.fbx")


def build_griffin():
    clear_scene()
    gold = make_mat("GriffinGold", (0.94, 0.72, 0.26), metallic=0.18, roughness=0.45)
    white = make_mat("GriffinFeather", (0.96, 0.94, 0.88), roughness=0.65)
    crest = make_mat("GriffinCrest", (1.0, 0.84, 0.28), metallic=0.35, roughness=0.3, emission=(1.0, 0.78, 0.22), emission_strength=1.1)
    eye = make_mat("GriffinEye", (0.15, 0.65, 1.0), roughness=0.15, emission=(0.2, 0.72, 1.0), emission_strength=1.8)

    add_sphere("Body", (0, 0.03, 0.30), (0.20, 0.28, 0.19), gold)
    add_sphere("Chest", (0, -0.14, 0.34), (0.18, 0.16, 0.18), white)
    add_sphere("Head", (0, -0.16, 0.56), (0.16, 0.16, 0.14), white)
    add_cone("Beak", (0, -0.32, 0.53), 0.055, 0.008, 0.14, crest, verts=6, rot=(-math.pi / 2 - 0.15, 0, 0))
    add_cone("CrestL", (-0.09, -0.10, 0.70), 0.035, 0.008, 0.14, crest, verts=6, rot=(0.35, -0.3, 0))
    add_cone("CrestR", (0.09, -0.10, 0.70), 0.035, 0.008, 0.14, crest, verts=6, rot=(0.35, 0.3, 0))
    add_sphere("EyeL", (-0.075, -0.29, 0.58), (0.026, 0.018, 0.028), eye, 8, 6)
    add_sphere("EyeR", (0.075, -0.29, 0.58), (0.026, 0.018, 0.028), eye, 8, 6)
    add_cube("WingL", (-0.30, 0.06, 0.44), (0.34, 0.04, 0.22), white, rot=(0.25, 0.32, 0.38))
    add_cube("WingR", (0.30, 0.06, 0.44), (0.34, 0.04, 0.22), white, rot=(0.25, -0.32, -0.38))
    add_cone("Tail", (0, 0.34, 0.26), 0.05, 0.015, 0.28, gold, verts=8, rot=(math.pi / 2 + 0.2, 0, 0))
    add_sphere("TailTuft", (0, 0.46, 0.29), (0.065, 0.08, 0.065), crest, 8, 8)
    for lx, ly in [(-0.11, -0.12), (0.11, -0.12), (-0.11, 0.18), (0.11, 0.18)]:
        add_cyl(f"Leg_{lx}_{ly}", (lx, ly, 0.11), 0.042, 0.22, gold, verts=8)
    join_and_export("MascotaGrifo_v0.fbx")


if __name__ == "__main__":
    build_dog()
    build_cat()
    build_wolf_pup()
    build_forest_fox()
    build_griffin()
    print("ALL v0.3.1 TIERED MASCOTS DONE")
