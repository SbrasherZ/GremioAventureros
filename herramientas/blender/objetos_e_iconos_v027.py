import bpy
import bmesh
import math
import os
from mathutils import Vector

OBJ_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Objetos"
ICON_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Iconos"
os.makedirs(OBJ_OUT, exist_ok=True)
os.makedirs(ICON_OUT, exist_ok=True)

RES = 256


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_render():
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 16
    sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = RES
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"

    sc.world = bpy.data.worlds.new("mundo")
    sc.world.use_nodes = True
    bg = next(n for n in sc.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.72, 0.76, 0.84, 1.0)
    bg.inputs["Strength"].default_value = 0.65

    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    sc.collection.objects.link(cam)
    sc.camera = cam

    for name, loc, energy, col, size in (
        ("key", (-1.8, -2.2, 2.4), 220, (1.0, 0.96, 0.88), 2.2),
        ("fill", (2.2, -1.6, 0.9), 75, (0.85, 0.92, 1.0), 2.8),
        ("rim", (1.6, 2.4, 1.8), 180, (0.78, 0.88, 1.0), 1.6),
    ):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy, ld.size, ld.color = energy, size, col
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        sc.collection.objects.link(lo)
        lo.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return cam


def mat(name, color, metallic=0.0, roughness=0.45, emission=None, emission_strength=0.0):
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


def box(size, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.012, material=None):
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


def sph(radius, segs=12, loc=(0, 0, 0), scale=(1, 1, 1), material=None):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=max(6, segs // 2), radius=radius)
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    mesh = bpy.data.meshes.new("s")
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("s", mesh)
    o.location = loc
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


def join_parts(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


def frame_and_render(cam, obj, icon_path, tilt=(0.28, -0.18, 0.55)):
    obj.rotation_euler = tilt
    bpy.context.view_layer.update()
    pts = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (mn + mx) * 0.5
    size = mx - mn
    span = max(size.x, size.y, size.z, 0.1)
    cam.data.ortho_scale = span * 1.24
    dir_v = Vector((0.0, -1.0, 0.25)).normalized()
    cam.location = center - dir_v * (span * 4.0)
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.render.filepath = icon_path
    bpy.ops.render.render(write_still=True)


def save_fbx_and_icon(cam, name, parts, export_fbx=True, tilt=(0.28, -0.18, 0.55)):
    obj = join_parts(name, parts)
    if export_fbx:
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(OBJ_OUT, f"{name}.fbx"),
            use_selection=True,
            axis_forward='Z',
            axis_up='Y',
            apply_scale_options='FBX_SCALE_ALL',
            bake_space_transform=True,
            add_leaf_bones=False,
            mesh_smooth_type='FACE',
        )
    frame_and_render(cam, obj, os.path.join(ICON_OUT, f"{name}.png"), tilt=tilt)
    bpy.data.objects.remove(obj, do_unlink=True)
    print(f"RENDERED {name} (fbx={export_fbx})")


TIER_COLORS = [
    ("comun", (0.78, 0.82, 0.88, 1.0)),
    ("poco_comun", (0.24, 0.88, 0.42, 1.0)),
    ("raro", (0.22, 0.58, 1.0, 1.0)),
    ("epico", (0.76, 0.30, 1.0, 1.0)),
    ("legendario", (1.0, 0.78, 0.16, 1.0)),
    ("mitico", (0.98, 0.18, 0.30, 1.0)),
]


def make_core(col, brass):
    gem = mat(f"Core_{col[0]}", col, 0.1, 0.14, emission=col, emission_strength=1.8)
    parts = [
        sph(0.26, 8, (0, 0, 0), material=gem),
        torus(0.32, 0.028, (0, 0, 0), (0.55, 0.2, 0), material=brass),
        torus(0.32, 0.024, (0, 0, 0), (-0.45, 0.9, 0.3), material=brass),
    ]
    return parts


def make_shard(col):
    gem = mat(f"Shard_{col[0]}", col, 0.1, 0.12, emission=col, emission_strength=2.0)
    parts = [
        cyl(0.14, 0.01, 0.42, 6, (0, 0, 0.18), material=gem),
        cyl(0.01, 0.14, 0.28, 6, (0, 0, -0.17), material=gem),
        cyl(0.07, 0.01, 0.24, 5, (0.11, 0.02, 0.04), (0.2, 0.45, 0), material=gem),
    ]
    return parts


def make_weapon_icon(fam, steel, dark, wood, brass, gem_blue, gem_red, gold):
    if fam in ("sword", "katana"):
        w = 0.09 if fam == "sword" else 0.06
        return [
            box((w, 0.025, 0.88), (0, 0, 0.16), bevel=0.008, material=steel),
            box((0.28 if fam == "sword" else 0.16, 0.045, 0.045), (0, 0, -0.28), bevel=0.006, material=brass),
            cyl(0.032, 0.028, 0.22, 8, (0, 0, -0.40), material=wood),
            sph(0.048, 8, (0, 0, -0.52), material=brass),
        ]
    if fam == "rapier":
        return [
            cyl(0.018, 0.004, 0.92, 6, (0, 0, 0.18), material=steel),
            sph(0.11, 10, (0, 0, -0.26), (1, 1, 0.65), material=brass),
            cyl(0.025, 0.022, 0.20, 8, (0, 0, -0.40), material=wood),
        ]
    if fam == "dagger":
        return [
            cyl(0.075, 0.005, 0.46, 4, (0, 0, 0.14), material=steel),
            box((0.20, 0.04, 0.04), (0, 0, -0.10), bevel=0.005, material=brass),
            cyl(0.03, 0.025, 0.18, 8, (0, 0, -0.22), material=wood),
        ]
    if fam == "axe":
        return [
            cyl(0.032, 0.028, 0.96, 8, (0, 0, -0.04), material=wood),
            box((0.36, 0.04, 0.28), (0.14, 0, 0.28), bevel=0.014, material=steel),
            box((0.12, 0.05, 0.10), (0, 0, 0.28), bevel=0.008, material=brass),
        ]
    if fam == "mace":
        return [
            cyl(0.032, 0.026, 0.86, 8, (0, 0, -0.08), material=wood),
            sph(0.17, 8, (0, 0, 0.34), material=steel),
            box((0.40, 0.04, 0.08), (0, 0, 0.34), bevel=0.006, material=brass),
            box((0.08, 0.40, 0.08), (0, 0, 0.34), bevel=0.006, material=brass),
        ]
    if fam == "spear":
        return [
            cyl(0.026, 0.024, 1.15, 8, (0, 0, -0.08), material=wood),
            cyl(0.075, 0.006, 0.34, 4, (0, 0, 0.60), material=steel),
        ]
    if fam == "bow":
        return [
            torus(0.46, 0.034, (0, 0, 0), (0, math.pi * 0.5, 0), material=wood),
            cyl(0.008, 0.008, 0.92, 6, (0, -0.34, 0), material=brass),
        ]
    if fam in ("crossbow", "repeatingcrossbow"):
        parts = [
            box((0.10, 0.09, 0.72), (0, 0, 0), (math.pi * 0.5, 0, 0), bevel=0.010, material=wood),
            box((0.68, 0.05, 0.05), (0, 0.28, 0.04), bevel=0.008, material=steel),
        ]
        if fam == "repeatingcrossbow":
            parts.append(box((0.12, 0.24, 0.14), (0, 0.02, 0.12), bevel=0.008, material=brass))
        return parts
    if fam in ("staff", "wand"):
        sc = 1.0 if fam == "staff" else 0.58
        return [
            cyl(0.03 * sc, 0.025 * sc, 1.05 * sc, 8, (0, 0, -0.08 * sc), material=wood),
            torus(0.11 * sc, 0.022 * sc, (0, 0, 0.50 * sc), (math.pi * 0.5, 0, 0), material=brass),
            sph(0.085 * sc, 10, (0, 0, 0.50 * sc), material=gem_blue),
        ]
    if fam == "darkfocus":
        return [
            cyl(0.028, 0.022, 0.80, 8, (0, 0, -0.12), material=dark),
            sph(0.15, 10, (0, 0, 0.32), material=gem_red),
            torus(0.20, 0.020, (0, 0, 0.32), (0.6, 0.4, 0), material=brass),
        ]
    if fam == "holysymbol":
        return [
            box((0.10, 0.05, 0.68), (0, 0, 0.05), bevel=0.010, material=gold),
            box((0.46, 0.05, 0.10), (0, 0, 0.16), bevel=0.010, material=gold),
            sph(0.09, 10, (0, 0, 0.16), material=gem_blue),
        ]
    if fam == "shield":
        return [
            box((0.52, 0.07, 0.66), (0, 0, 0), bevel=0.035, material=dark),
            box((0.40, 0.04, 0.52), (0, -0.045, 0), bevel=0.020, material=steel),
            sph(0.09, 10, (0, -0.06, 0.04), material=brass),
        ]
    if fam == "gauntlets":
        return [
            box((0.28, 0.18, 0.36), (0, 0, 0), bevel=0.035, material=steel),
            box((0.30, 0.20, 0.08), (0, 0, 0.16), bevel=0.015, material=brass),
            box((0.06, 0.06, 0.14), (-0.09, -0.10, 0.04), bevel=0.008, material=brass),
            box((0.06, 0.06, 0.14), (0.09, -0.10, 0.04), bevel=0.008, material=brass),
        ]
    if fam == "grimoire":
        return [
            box((0.46, 0.12, 0.58), (0, 0, 0), bevel=0.018, material=dark),
            box((0.40, 0.08, 0.52), (0.02, 0, 0), bevel=0.008, material=mat("Pages", (0.94, 0.89, 0.76, 1.0), 0, 0.8)),
            sph(0.08, 10, (0, -0.07, 0.02), material=gem_blue),
        ]
    # orb
    return [
        sph(0.26, 12, (0, 0, 0), material=gem_blue),
        torus(0.32, 0.024, (0, 0, 0), (0.5, 0.3, 0), material=gold),
    ]


def make_armour_icon(slot, steel, brass, leather, cloth):
    if slot == "head":
        return [
            sph(0.28, 12, (0, 0, 0.04), (0.95, 1.0, 1.05), material=steel),
            box((0.34, 0.16, 0.07), (0, -0.22, -0.02), bevel=0.012, material=brass),
            box((0.08, 0.06, 0.24), (0, 0, 0.30), bevel=0.012, material=brass),
        ]
    if slot == "chest":
        return [
            box((0.52, 0.28, 0.56), (0, 0, 0), bevel=0.045, material=steel),
            box((0.68, 0.22, 0.14), (0, 0, 0.24), bevel=0.030, material=brass),
            box((0.18, 0.04, 0.18), (0, -0.15, 0.06), (0, math.pi * 0.25, 0), bevel=0.008, material=brass),
        ]
    if slot in ("hands", "gloves"):
        m = steel if slot == "hands" else leather
        return [
            box((0.28, 0.18, 0.34), (0, 0, 0), bevel=0.035, material=m),
            box((0.30, 0.20, 0.07), (0, 0, -0.14), bevel=0.014, material=brass),
        ]
    if slot == "legs":
        return [
            cyl(0.14, 0.12, 0.58, 10, (-0.14, 0, 0), material=steel),
            cyl(0.14, 0.12, 0.58, 10, (0.14, 0, 0), material=steel),
            box((0.46, 0.26, 0.14), (0, 0, 0.28), bevel=0.025, material=brass),
        ]
    if slot == "feet":
        return [
            cyl(0.14, 0.12, 0.38, 10, (0, 0.08, 0.12), material=steel),
            box((0.24, 0.42, 0.14), (0, -0.06, -0.10), bevel=0.030, material=leather),
            box((0.26, 0.08, 0.08), (0, -0.22, -0.08), bevel=0.012, material=brass),
        ]
    # stockings
    return [
        cyl(0.12, 0.10, 0.56, 10, (-0.13, 0, 0), material=cloth),
        cyl(0.12, 0.10, 0.56, 10, (0.13, 0, 0), material=cloth),
    ]


def main():
    clear_scene()
    cam = setup_render()

    steel = mat("IcoSteel", (0.76, 0.80, 0.86, 1.0), 0.90, 0.28)
    dark = mat("IcoDark", (0.20, 0.22, 0.26, 1.0), 0.78, 0.42)
    wood = mat("IcoWood", (0.46, 0.29, 0.16, 1.0), 0.0, 0.58)
    brass = mat("IcoBrass", (0.90, 0.70, 0.26, 1.0), 0.92, 0.26)
    gold = mat("IcoGold", (0.98, 0.80, 0.22, 1.0), 0.95, 0.22)
    leather = mat("IcoLeather", (0.44, 0.24, 0.13, 1.0), 0.0, 0.62)
    cloth = mat("IcoCloth", (0.22, 0.34, 0.62, 1.0), 0.0, 0.82)
    gem_blue = mat("IcoGemBlue", (0.20, 0.78, 1.0, 1.0), 0.0, 0.14, emission=(0.20, 0.78, 1.0, 1.0), emission_strength=1.8)
    gem_red = mat("IcoGemRed", (0.86, 0.16, 0.42, 1.0), 0.0, 0.14, emission=(0.86, 0.16, 0.42, 1.0), emission_strength=1.8)

    # A) 6 Cores + 6 Shards (FBX + PNG).
    for slug, col in TIER_COLORS:
        save_fbx_and_icon(cam, f"nucleo_{slug}", make_core(col, brass), export_fbx=True, tilt=(0.30, 0.0, 0.45))
        save_fbx_and_icon(cam, f"fragmento_{slug}", make_shard(col), export_fbx=True, tilt=(0.22, -0.25, 0.40))

    # B) Purifier Seal + Appraiser Book (FBX + PNG).
    save_fbx_and_icon(cam, "sello_purificador", [
        cyl(0.28, 0.26, 0.06, 12, (0, 0, 0), (math.pi * 0.5, 0, 0), material=gold),
        torus(0.24, 0.025, (0, -0.02, 0), (math.pi * 0.5, 0, 0), material=brass),
        sph(0.11, 10, (0, -0.03, 0), (1, 0.5, 1), material=gem_blue),
    ], export_fbx=True, tilt=(0.15, -0.25, 0.35))

    save_fbx_and_icon(cam, "libro_tasador", [
        box((0.46, 0.12, 0.58), (0, 0, 0), bevel=0.018, material=leather),
        box((0.40, 0.08, 0.52), (0.02, 0, 0), bevel=0.008, material=mat("BookP", (0.94, 0.89, 0.76, 1.0), 0, 0.8)),
        torus(0.10, 0.022, (0, -0.075, 0.04), (math.pi * 0.5, 0, 0), material=gold),
        box((0.035, 0.025, 0.12), (0.07, -0.075, -0.06), (0, 0, -0.7), bevel=0.004, material=brass),
    ], export_fbx=True, tilt=(0.22, -0.35, 0.45))

    # C) 4 Elaborated Buff Foods (FBX + PNG).
    save_fbx_and_icon(cam, "estofado_aventurero", [
        cyl(0.24, 0.34, 0.20, 14, (0, 0, -0.05), material=wood),
        cyl(0.30, 0.30, 0.04, 14, (0, 0, 0.04), material=mat("Stew", (0.72, 0.34, 0.10, 1.0), 0, 0.25)),
        sph(0.06, 8, (-0.08, -0.05, 0.06), material=mat("Meat", (0.48, 0.16, 0.08, 1.0), 0, 0.4)),
        sph(0.05, 8, (0.08, 0.04, 0.06), material=mat("Herb", (0.20, 0.62, 0.20, 1.0), 0, 0.6)),
    ], export_fbx=True, tilt=(0.55, 0, 0.35))

    save_fbx_and_icon(cam, "asado_cazador", [
        cyl(0.38, 0.36, 0.04, 14, (0, 0, -0.08), material=wood),
        sph(0.22, 12, (0, 0, 0.05), (1.35, 0.9, 0.72), material=mat("Roast", (0.58, 0.24, 0.08, 1.0), 0, 0.35)),
        cyl(0.035, 0.035, 0.26, 8, (0.26, 0, 0.04), (0, math.pi * 0.5, 0), material=mat("Bone", (0.94, 0.90, 0.80, 1.0), 0, 0.5)),
    ], export_fbx=True, tilt=(0.45, -0.15, 0.45))

    save_fbx_and_icon(cam, "sopa_arcana", [
        cyl(0.24, 0.34, 0.20, 14, (0, 0, -0.05), material=cloth),
        cyl(0.30, 0.30, 0.04, 14, (0, 0, 0.04), material=gem_blue),
        cyl(0.02, 0.02, 0.38, 8, (0.14, 0, 0.14), (0, 0.55, 0), material=wood),
    ], export_fbx=True, tilt=(0.52, 0, 0.35))

    save_fbx_and_icon(cam, "banquete_gremio", [
        cyl(0.42, 0.40, 0.04, 16, (0, 0, -0.08), material=gold),
        sph(0.18, 10, (-0.08, 0, 0.04), (1.2, 0.9, 0.7), material=mat("FeastR", (0.62, 0.25, 0.09, 1.0), 0, 0.35)),
        cyl(0.06, 0.08, 0.22, 10, (0.22, 0, 0.06), material=brass),
        sph(0.06, 8, (0.08, -0.16, 0.02), material=mat("Grape", (0.48, 0.14, 0.62, 1.0), 0, 0.25)),
    ], export_fbx=True, tilt=(0.50, 0, 0.35))

    # D) 18 Weapon Family PNG Icons.
    families = [
        "sword", "katana", "rapier", "dagger", "axe", "mace", "spear", "bow",
        "crossbow", "staff", "wand", "darkfocus", "holysymbol", "shield",
        "gauntlets", "repeatingcrossbow", "grimoire", "orb",
    ]
    for fam in families:
        save_fbx_and_icon(cam, f"arma_{fam}", make_weapon_icon(fam, steel, dark, wood, brass, gem_blue, gem_red, gold),
                          export_fbx=False, tilt=(0.24, -0.22, 0.62))

    # E) 7 Gear Slot PNG Icons.
    for slot in ("head", "chest", "hands", "legs", "feet", "stockings", "gloves"):
        save_fbx_and_icon(cam, f"armadura_{slot}", make_armour_icon(slot, steel, brass, leather, cloth),
                          export_fbx=False, tilt=(0.26, -0.18, 0.42))

    print("OBJETOS_E_ICONOS_V027_DONE")


if __name__ == "__main__":
    main()
