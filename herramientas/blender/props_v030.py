import bpy
import bmesh
import math
import os

DUNGEON_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Mazmorra"
GUILD_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
os.makedirs(DUNGEON_OUT, exist_ok=True)
os.makedirs(GUILD_OUT, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color=(0.7, 0.7, 0.7, 1.0), metallic=0.0, roughness=0.7):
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


def box(name, size, loc, rot=(0, 0, 0), bevel=0.02, segs=2, material=None):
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
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
        add_leaf_bones=False,
        mesh_smooth_type='FACE',
    )
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print(f"EXPORTED {name}.fbx  tris={tris}  mats={[m.name for m in obj.data.materials]}")
    return path


def build_shrine(variant):
    clear_scene()
    stone = mat("AltarStone2K", (0.76, 0.74, 0.70, 1.0), 0.0, 0.78)
    dark = mat("StoneDark", (0.42, 0.42, 0.44, 1.0), 0.0, 0.85)
    gold = mat("AltarGold2K", (0.90, 0.72, 0.28, 1.0), 0.92, 0.30)
    parts = []
    # Stepped octagonal stone plinth resting cleanly at z = 0.
    parts.append(cyl("Base1", 0.72, 0.68, 0.14, 8, (0, 0, 0.07), material=dark))
    parts.append(cyl("Base2", 0.56, 0.52, 0.12, 8, (0, 0, 0.20), material=stone))
    parts.append(cyl("Pedestal", 0.36, 0.31, 0.62, 8, (0, 0, 0.57), material=stone))
    parts.append(cyl("Collar", 0.40, 0.44, 0.10, 8, (0, 0, 0.93), material=gold))
    parts.append(cyl("Basin", 0.46, 0.38, 0.12, 8, (0, 0, 1.02), material=dark))
    # 4 carved corner pillars supporting gold claw cradle.
    count = 4 if variant == 0 else 6
    for i in range(count):
        ang = i * (2.0 * math.pi / count) + math.pi / count
        px, py = math.cos(ang) * 0.46, math.sin(ang) * 0.46
        parts.append(box(f"Pillar_{i}", (0.11, 0.11, 0.78), (px, py, 0.52), (0, 0, ang), bevel=0.015, material=stone))
        parts.append(box(f"Cap_{i}", (0.14, 0.14, 0.07), (px, py, 0.94), (0, 0, ang), bevel=0.012, material=gold))
        parts.append(box(f"Prong_{i}", (0.06, 0.06, 0.28), (px * 0.74, py * 0.74, 1.16), (math.sin(ang) * 0.38, -math.cos(ang) * 0.38, ang), bevel=0.008, material=gold))
    if variant == 1:
        # Outer sacred stone ring floating on plinth.
        parts.append(cyl("HaloBand", 0.58, 0.58, 0.04, 16, (0, 0, 0.30), material=gold))
    return export_model(DUNGEON_OUT, f"Santuario_v{variant}", parts)


def build_trap(variant):
    clear_scene()
    iron = mat("IronA", (0.30, 0.32, 0.36, 1.0), 0.88, 0.42)
    dark = mat("StoneDark", (0.28, 0.28, 0.30, 1.0), 0.0, 0.85)
    gold = mat("AltarGold2K", (0.85, 0.65, 0.24, 1.0), 0.90, 0.35)
    parts = []
    # Outer beveled stone & iron frame sitting flat at z = 0.
    parts.append(box("Frame", (0.98, 0.98, 0.06), (0, 0, 0.03), bevel=0.015, material=dark))
    parts.append(box("Plate", (0.80, 0.80, 0.045), (0, 0, 0.055), bevel=0.01, material=iron))
    if variant == 0:
        # 3x3 recessed iron spikes rising slightly for readability.
        for gx in (-0.24, 0.0, 0.24):
            for gy in (-0.24, 0.0, 0.24):
                parts.append(cyl("Spike", 0.038, 0.005, 0.14, 6, (gx, gy, 0.11), material=iron))
                parts.append(cyl("Hole", 0.050, 0.050, 0.02, 8, (gx, gy, 0.075), material=dark))
    else:
        # Runic bronze trap plate with concentric rings and corner studs.
        parts.append(cyl("RuneRing1", 0.34, 0.34, 0.025, 16, (0, 0, 0.082), material=gold))
        parts.append(cyl("RuneCore", 0.16, 0.16, 0.030, 12, (0, 0, 0.086), material=iron))
        for sx in (-0.34, 0.34):
            for sy in (-0.34, 0.34):
                parts.append(cyl("CornerBolt", 0.045, 0.035, 0.04, 8, (sx, sy, 0.082), material=gold))
    return export_model(DUNGEON_OUT, f"Trampa_v{variant}", parts)


def build_trophy(variant):
    clear_scene()
    wood = mat("DarkWoodA", (0.42, 0.26, 0.16, 1.0), 0.0, 0.65)
    gold = mat("GuildGold", (0.94, 0.76, 0.30, 1.0), 0.94, 0.24)
    iron = mat("IronA", (0.46, 0.48, 0.52, 1.0), 0.90, 0.36)
    parts = []
    # Ornate heraldic wall plaque backed along Y=0.
    parts.append(box("Plaque", (0.72, 0.08, 0.88), (0, 0.04, 0.44), bevel=0.03, segs=3, material=wood))
    parts.append(box("Rim", (0.78, 0.04, 0.94), (0, 0.02, 0.44), bevel=0.02, material=gold))
    # Crossed metallic boss crest + horns.
    parts.append(cyl("Medallion", 0.20, 0.17, 0.08, 12, (0, 0.10, 0.46), (math.pi / 2, 0, 0), material=gold if variant == 1 else iron))
    for sx in (-1, 1):
        parts.append(cyl(f"Horn_{sx}", 0.065, 0.010, 0.36, 8, (sx * 0.22, 0.14, 0.56), (0.3, sx * 0.65, sx * 0.35), material=gold if variant == 1 else iron))
    parts.append(box("NamePlate", (0.44, 0.04, 0.10), (0, 0.095, 0.14), bevel=0.01, material=gold))
    return export_model(GUILD_OUT, f"TrofeoJefe_v{variant}", parts)


def verify(paths):
    for p in paths:
        clear_scene()
        bpy.ops.import_scene.fbx(filepath=p)
        meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        assert len(meshes) == 1, f"{p}: expected 1 mesh, got {len(meshes)}"
        obj = meshes[0]
        tris = sum(len(poly.vertices) - 2 for poly in obj.data.polygons)
        print(f"VERIFIED {os.path.basename(p)}: tris={tris}, dims={tuple(round(v, 3) for v in obj.dimensions)}")


if __name__ == "__main__":
    out = []
    for v in (0, 1):
        out.append(build_shrine(v))
        out.append(build_trap(v))
        out.append(build_trophy(v))
    verify(out)
    print("ALL 6 PROPS GENERATED AND VERIFIED!")
