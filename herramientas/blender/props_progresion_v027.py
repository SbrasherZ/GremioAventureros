import bpy
import bmesh
import math
import os

GUILD_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
os.makedirs(GUILD_OUT, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color=(0.7, 0.7, 0.7, 1.0), metallic=0.0, roughness=0.6):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name=name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = color
            bsdf.inputs["Metallic"].default_value = metallic
            bsdf.inputs["Roughness"].default_value = roughness
    return m


def box(name, size, loc, rot=(0, 0, 0), bevel=0.012, segs=2, material=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=segs, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if material:
        obj.data.materials.append(material)
    bpy.context.collection.objects.link(obj)
    return obj


def cyl(name, r1, r2, depth, segs, loc, rot=(0, 0, 0), material=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if material:
        obj.data.materials.append(material)
    bpy.context.collection.objects.link(obj)
    return obj


def sphere(name, radius, segs, loc, scale=(1, 1, 1), material=None):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=max(6, segs // 2), radius=radius)
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    if material:
        obj.data.materials.append(material)
    bpy.context.collection.objects.link(obj)
    return obj


def export_model(out_dir, name, parts):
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
        filepath=path,
        use_selection=True,
        axis_forward='Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
        add_leaf_bones=False,
        mesh_smooth_type='FACE',
    )
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print(f"EXPORTED {name}.fbx  tris={tris}  mats={[m.name for m in obj.data.materials]}")
    return path


def build_mannequin(variant):
    clear_scene()
    wood = mat("OakDark" if variant == 0 else "WalnutDark", (0.24, 0.16, 0.10, 1.0), 0.0, 0.55)
    brass = mat("GuildBrass", (0.88, 0.68, 0.26, 1.0), 0.90, 0.30)
    cloth = mat("MerchantBurgundy" if variant == 0 else "MerchantEmerald", (0.48, 0.14, 0.18, 1.0), 0.0, 0.85)
    stone = mat("PlinthStone", (0.42, 0.41, 0.39, 1.0), 0.0, 0.80)

    parts = []
    parts.append(cyl("Plinth", 0.42, 0.38, 0.16, 8, (0, 0, 0.08), material=stone))
    parts.append(cyl("PlinthTrim", 0.39, 0.36, 0.05, 8, (0, 0, 0.18), material=brass))
    parts.append(box("Nameplate", (0.28, 0.03, 0.09), (0, -0.37, 0.10), rot=(-0.2, 0, 0), bevel=0.004, material=brass))
    parts.append(cyl("Pole", 0.045, 0.040, 0.86, 10, (0, 0, 0.62), material=wood))
    # Carved torso & shoulders.
    parts.append(cyl("Waist", 0.16, 0.21, 0.38, 12, (0, 0, 1.02), material=cloth))
    parts.append(cyl("Chest", 0.21, 0.18, 0.36, 12, (0, 0, 1.32), material=cloth))
    parts.append(box("Shoulders", (0.62, 0.12, 0.09), (0, 0, 1.44), bevel=0.012, material=wood))
    for sx in (-1, 1):
        parts.append(sphere(f"Cap_{sx}", 0.07, 10, (sx * 0.31, 0, 1.44), material=brass))
    parts.append(cyl("Neck", 0.05, 0.045, 0.16, 10, (0, 0, 1.56), material=wood))
    parts.append(sphere("Finial", 0.095, 12, (0, 0, 1.70), scale=(0.95, 0.95, 1.15), material=brass))
    return export_model(GUILD_OUT, f"Maniqui_v{variant}", parts)


def build_treasury_vault(variant):
    clear_scene()
    stone = mat("StoneDark", (0.34, 0.35, 0.38, 1.0), 0.0, 0.82)
    wood = mat("OakDark" if variant == 0 else "WalnutDark", (0.24, 0.16, 0.10, 1.0), 0.0, 0.56)
    iron = mat("RackIron", (0.20, 0.21, 0.24, 1.0), 0.86, 0.42)
    brass = mat("GuildBrass", (0.90, 0.72, 0.28, 1.0), 0.92, 0.28)
    velvet = mat("MerchantBurgundy" if variant == 0 else "MerchantEmerald", (0.52, 0.12, 0.16, 1.0), 0.0, 0.88)

    parts = []
    # Wide vault dais where dynamic coin mounds grow.
    parts.append(box("BaseStone", (1.65, 1.15, 0.18), (0, 0, 0.09), bevel=0.018, material=stone))
    parts.append(box("BaseRim", (1.50, 1.00, 0.06), (0, 0, 0.21), bevel=0.010, material=iron))
    parts.append(box("VelvetPad", (1.36, 0.86, 0.05), (0, 0, 0.26), bevel=0.008, material=velvet))
    # Rear open vault chest frame.
    parts.append(box("ChestBack", (0.96, 0.44, 0.42), (0, 0.22, 0.48), bevel=0.012, material=wood))
    parts.append(box("ChestBandL", (0.06, 0.46, 0.44), (-0.36, 0.22, 0.48), bevel=0.005, material=iron))
    parts.append(box("ChestBandR", (0.06, 0.46, 0.44), (0.36, 0.22, 0.48), bevel=0.005, material=iron))
    parts.append(box("ChestLock", (0.14, 0.05, 0.14), (0, -0.02, 0.56), bevel=0.006, material=brass))
    for sx in (-1, 1):
        parts.append(cyl(f"CornerPost_{sx}", 0.055, 0.055, 0.58, 8, (sx * 0.72, -0.44, 0.30), material=iron))
        parts.append(sphere(f"CornerOrb_{sx}", 0.065, 10, (sx * 0.72, -0.44, 0.62), material=brass))
    return export_model(GUILD_OUT, f"Tesoro_v{variant}", parts)


def build_training_dummy(variant):
    clear_scene()
    wood = mat("OakPanel" if variant == 0 else "HoneyOak", (0.42, 0.29, 0.17, 1.0), 0.0, 0.64)
    dark = mat("OakDark", (0.24, 0.16, 0.10, 1.0), 0.0, 0.60)
    straw = mat("Parchment", (0.82, 0.72, 0.46, 1.0), 0.0, 0.90)
    target = mat("SealCrimson", (0.68, 0.14, 0.14, 1.0), 0.0, 0.62)
    iron = mat("RackIron", (0.24, 0.25, 0.28, 1.0), 0.85, 0.45)

    parts = []
    # Heavy cross base.
    parts.append(box("BaseX", (0.88, 0.14, 0.10), (0, 0, 0.05), bevel=0.012, material=dark))
    parts.append(box("BaseY", (0.14, 0.88, 0.10), (0, 0, 0.05), bevel=0.012, material=dark))
    parts.append(cyl("CenterPost", 0.065, 0.060, 1.56, 10, (0, 0, 0.84), material=wood))
    # Wrapped straw torso & head.
    parts.append(cyl("Torso", 0.22, 0.25, 0.68, 12, (0, 0, 1.18), material=straw))
    parts.append(cyl("Belt", 0.23, 0.23, 0.06, 12, (0, 0, 0.96), material=dark))
    parts.append(cyl("TargetOuter", 0.14, 0.14, 0.03, 14, (0, -0.235, 1.24), rot=(math.pi * 0.5, 0, 0), material=target))
    parts.append(cyl("TargetInner", 0.06, 0.06, 0.035, 12, (0, -0.240, 1.24), rot=(math.pi * 0.5, 0, 0), material=straw))
    # Cross arms.
    parts.append(box("Arms", (1.16, 0.08, 0.08), (0, 0, 1.38), bevel=0.010, material=dark))
    for sx in (-1, 1):
        parts.append(cyl(f"ArmBand_{sx}", 0.055, 0.055, 0.05, 8, (sx * 0.50, 0, 1.38), rot=(0, math.pi * 0.5, 0), material=iron))
    parts.append(sphere("Head", 0.16, 12, (0, 0, 1.69), scale=(0.95, 0.95, 1.08), material=straw))
    if variant == 1:
        parts.append(cyl("StrawCap", 0.18, 0.12, 0.14, 10, (0, 0, 1.84), material=iron))
    return export_model(GUILD_OUT, f"Muneco_v{variant}", parts)


if __name__ == "__main__":
    for v in (0, 1):
        build_mannequin(v)
        build_treasury_vault(v)
        build_training_dummy(v)
    print("PROPS_PROGRESION_V027_DONE")
