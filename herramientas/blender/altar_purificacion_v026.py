import bpy
import bmesh
import math
import os

GUILD_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
os.makedirs(GUILD_OUT, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color=(0.7, 0.7, 0.7, 1.0), metallic=0.0, roughness=0.55, emission=None, emission_strength=0.0):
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


def box(name, size, loc, rot=(0, 0, 0), bevel=0.015, segs=2, material=None):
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


def torus(name, major_r, minor_r, maj_seg, min_seg, loc, rot=(0, 0, 0), material=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r,
        major_segments=maj_seg, minor_segments=min_seg,
        location=loc, rotation=rot,
    )
    obj = bpy.context.active_object
    obj.name = name
    if material:
        obj.data.materials.append(material)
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


def build_altar(variant):
    clear_scene()
    stone = mat("AltarStone2K", (0.72, 0.72, 0.75, 1.0), 0.0, 0.78)
    dark = mat("StoneDark", (0.34, 0.35, 0.39, 1.0), 0.0, 0.85)
    brass = mat("AltarGold2K", (0.92, 0.74, 0.28, 1.0), 0.92, 0.28)
    gem = mat("ManaGem", (0.20, 0.84, 1.0, 1.0), 0.0, 0.12, emission=(0.22, 0.86, 1.0, 1.0), emission_strength=3.0)

    parts = []
    # Stepped octagonal sacred plinth.
    parts.append(cyl("Step1", 0.92, 0.86, 0.14, 8, (0, 0, 0.07), material=dark))
    parts.append(cyl("Step2", 0.72, 0.66, 0.12, 8, (0, 0, 0.20), material=stone))
    parts.append(cyl("Column", 0.42, 0.36, 0.64, 8, (0, 0, 0.58), material=stone))
    parts.append(cyl("GoldCollar", 0.48, 0.54, 0.12, 8, (0, 0, 0.96), material=brass))
    parts.append(cyl("Basin", 0.56, 0.46, 0.14, 8, (0, 0, 1.06), material=dark))

    # Runic cradle pillars & claw prongs.
    pillars = 4 if variant == 0 else 6
    for i in range(pillars):
        ang = i * (2.0 * math.pi / pillars) + math.pi / pillars
        px, py = math.cos(ang) * 0.58, math.sin(ang) * 0.58
        parts.append(box(f"Pillar_{i}", (0.11, 0.11, 0.92), (px, py, 0.58), (0, 0, ang), bevel=0.014, material=dark))
        parts.append(box(f"Cap_{i}", (0.15, 0.15, 0.08), (px, py, 1.06), (0, 0, ang), bevel=0.012, material=brass))
        parts.append(box(f"Prong_{i}", (0.06, 0.06, 0.34), (px * 0.76, py * 0.76, 1.30),
                         (math.sin(ang) * 0.35, -math.cos(ang) * 0.35, ang), bevel=0.008, material=brass))

    # Floating runic halo rings & central cyan mana focus.
    parts.append(torus("RuneRingA", 0.46, 0.024, 24, 8, (0, 0, 1.56), (0.35, 0.0, 0.0), material=brass))
    parts.append(torus("RuneRingB", 0.38, 0.020, 24, 8, (0, 0, 1.56), (-0.42, 0.55, 0.0), material=brass))
    parts.append(cyl("FocusCore", 0.16, 0.02, 0.24, 6, (0, 0, 1.66), material=gem))
    parts.append(cyl("FocusCoreBot", 0.02, 0.16, 0.24, 6, (0, 0, 1.42), material=gem))

    return export_model(GUILD_OUT, f"AltarPurificacion_v{variant}", parts)


if __name__ == "__main__":
    build_altar(0)
    build_altar(1)
    print("ALTAR_PURIFICACION_DONE")
