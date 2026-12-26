import bpy
import bmesh
import math
import os
from mathutils import Vector

DUNGEON_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Mazmorra"
OBJ_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Objetos"
ICON_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Iconos"
os.makedirs(DUNGEON_OUT, exist_ok=True)
os.makedirs(OBJ_OUT, exist_ok=True)
os.makedirs(ICON_OUT, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, metallic=0.0, roughness=0.5, emission=None, emission_strength=0.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name=name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = color
            bsdf.inputs["Metallic"].default_value = metallic
            bsdf.inputs["Roughness"].default_value = roughness
            if emission is not None and "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = emission
                bsdf.inputs["Emission Strength"].default_value = emission_strength
    return m


def box(size, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.015, material=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new("b")
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("b", mesh)
    o.location = loc
    o.rotation_euler = rot
    if material:
        o.data.materials.append(material)
    bpy.context.collection.objects.link(o)
    return o


def cyl(r1, r2, depth, segs=12, loc=(0, 0, 0), rot=(0, 0, 0), material=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    mesh = bpy.data.meshes.new("c")
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("c", mesh)
    o.location = loc
    o.rotation_euler = rot
    if material:
        o.data.materials.append(material)
    bpy.context.collection.objects.link(o)
    return o


def torus(major_r, minor_r, loc=(0, 0, 0), rot=(0, 0, 0), material=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=major_r, minor_radius=minor_r, major_segments=20, minor_segments=8, location=loc, rotation=rot)
    o = bpy.context.active_object
    if material:
        o.data.materials.append(material)
    return o


def join_and_export(out_dir, name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=1.0)
    bpy.ops.object.mode_set(mode='OBJECT')
    for poly in obj.data.polygons:
        poly.use_smooth = True
    path = os.path.join(out_dir, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, axis_forward='Z', axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
        add_leaf_bones=False, mesh_smooth_type='FACE',
    )
    print(f"EXPORTED {name}.fbx")
    return obj


def render_icon(obj, icon_name):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 16
    sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = 256
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    bg = next(n for n in sc.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.72, 0.76, 0.84, 1.0)
    bg.inputs["Strength"].default_value = 0.65

    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    sc.collection.objects.link(cam)
    sc.camera = cam

    for name, loc, energy, col in (
        ("k", (-1.8, -2.2, 2.4), 220, (1.0, 0.96, 0.88)),
        ("f", (2.2, -1.6, 0.9), 75, (0.85, 0.92, 1.0)),
        ("r", (1.6, 2.4, 1.8), 180, (0.78, 0.88, 1.0)),
    ):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy, ld.size, ld.color = energy, 2.2, col
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        sc.collection.objects.link(lo)
        lo.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    obj.rotation_euler = (0.28, -0.22, 0.55)
    bpy.context.view_layer.update()
    pts = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (mn + mx) * 0.5
    span = max((mx - mn).x, (mx - mn).y, (mx - mn).z, 0.1)
    cam.data.ortho_scale = span * 1.25
    dir_v = Vector((0.0, -1.0, 0.25)).normalized()
    cam.location = center - dir_v * (span * 4.0)
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(ICON_OUT, f"{icon_name}.png")
    bpy.ops.render.render(write_still=True)
    print(f"RENDERED {icon_name}.png")


def build_boss_chest(variant):
    clear_scene()
    wood = mat("OakDark" if variant == 0 else "WalnutDark", (0.22, 0.12, 0.08, 1.0), 0.0, 0.50)
    gold = mat("GuildBrass", (0.94, 0.74, 0.24, 1.0), 0.94, 0.25)
    iron = mat("RackIron", (0.18, 0.19, 0.22, 1.0), 0.86, 0.42)
    gem = mat("ManaGem", (1.0, 0.72, 0.16, 1.0), 0.0, 0.12, emission=(1.0, 0.68, 0.12, 1.0), emission_strength=2.8)
    parts = [
        box((1.22, 0.74, 0.52), (0, 0, 0.26), bevel=0.02, material=wood),
        box((1.28, 0.78, 0.10), (0, 0, 0.54), bevel=0.015, material=gold),
        cyl(0.39, 0.39, 1.24, 12, (0, 0, 0.58), (0, math.pi * 0.5, 0), material=wood),
        box((0.09, 0.82, 0.68), (-0.42, 0, 0.42), bevel=0.01, material=gold),
        box((0.09, 0.82, 0.68), (0.42, 0, 0.42), bevel=0.01, material=gold),
        box((0.24, 0.08, 0.28), (0, -0.40, 0.46), bevel=0.012, material=gold),
        cyl(0.06, 0.06, 0.10, 10, (0, -0.44, 0.46), (math.pi * 0.5, 0, 0), material=gem),
        box((1.24, 0.76, 0.07), (0, 0, 0.035), bevel=0.01, material=iron),
    ]
    join_and_export(DUNGEON_OUT, f"CofreJefe_v{variant}", parts)


def build_key():
    clear_scene()
    gold = mat("GuildBrass", (0.98, 0.80, 0.24, 1.0), 0.94, 0.24)
    gem = mat("ManaGem", (0.18, 0.72, 1.0, 1.0), 0.0, 0.12, emission=(0.18, 0.72, 1.0, 1.0), emission_strength=2.2)
    parts = [
        torus(0.14, 0.030, (0, 0, 0.36), (math.pi * 0.5, 0, 0), material=gold),
        cyl(0.055, 0.055, 0.07, 10, (0, 0, 0.36), (math.pi * 0.5, 0, 0), material=gem),
        cyl(0.032, 0.028, 0.62, 10, (0, 0, -0.06), material=gold),
        box((0.18, 0.04, 0.06), (0.09, 0, -0.26), bevel=0.006, material=gold),
        box((0.13, 0.04, 0.05), (0.065, 0, -0.17), bevel=0.006, material=gold),
    ]
    obj = join_and_export(OBJ_OUT, "llave_jefe", parts)
    render_icon(obj, "llave_jefe")


def build_license_scroll():
    clear_scene()
    paper = mat("Parchment", (0.94, 0.88, 0.72, 1.0), 0.0, 0.78)
    gold = mat("GuildBrass", (0.94, 0.74, 0.24, 1.0), 0.92, 0.28)
    wax = mat("SealCrimson", (0.72, 0.12, 0.12, 1.0), 0.0, 0.50)
    parts = [
        cyl(0.12, 0.12, 0.66, 14, (0, 0, 0), (0, math.pi * 0.5, 0), material=paper),
        cyl(0.132, 0.132, 0.08, 14, (0, 0, 0), (0, math.pi * 0.5, 0), material=gold),
        cyl(0.08, 0.08, 0.04, 12, (0, -0.135, 0), (math.pi * 0.5, 0, 0), material=wax),
    ]
    obj = join_and_export(OBJ_OUT, "licencia_gremio", parts)
    render_icon(obj, "licencia_gremio")


if __name__ == "__main__":
    build_boss_chest(0)
    build_boss_chest(1)
    build_key()
    build_license_scroll()
    print("PROPS_V028_DONE")
