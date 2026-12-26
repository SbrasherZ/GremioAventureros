import bpy
import os

OUT_MODELS = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
os.makedirs(OUT_MODELS, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, metallic=0.0, roughness=0.72):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return m


def add_cube(name, loc, scale, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    return o


def add_cyl(name, loc, radius, depth, mat, verts=10):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    return o


def add_cone(name, loc, r1, r2, depth, mat, verts=10):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name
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


def build_wall(level):
    clear_scene()
    wood = make_mat("WallWood", (0.38, 0.24, 0.13), 0.0, 0.82)
    dark_wood = make_mat("WallDarkWood", (0.24, 0.14, 0.08), 0.0, 0.78)
    stone = make_mat("WallStone", (0.48, 0.46, 0.43), 0.0, 0.85)
    ashlar = make_mat("WallAshlar", (0.58, 0.56, 0.52), 0.0, 0.72)
    iron = make_mat("WallIron", (0.20, 0.22, 0.26), 0.85, 0.35)
    gold = make_mat("WallGold", (0.86, 0.66, 0.20), 0.88, 0.28)

    if level == 1:
        # Simple log palisade with wooden gate opening
        for side in (-1, 1):
            for i in range(10):
                x = side * (2.6 + i * 0.52)
                h = 2.4 + (i % 3) * 0.22
                add_cyl(f"Log_{side}_{i}", (x, 0, h * 0.5), 0.22, h, wood, verts=8)
                add_cone(f"Tip_{side}_{i}", (x, 0, h + 0.22), 0.22, 0.02, 0.44, wood, verts=8)
            add_cube(f"Rail_{side}", (side * 5.0, -0.18, 1.3), (5.0, 0.14, 0.22), dark_wood)
        add_cube("GateDoor", (0, 0, 1.15), (4.6, 0.22, 2.3), dark_wood)
    elif level == 2:
        # Reinforced heavy timber palisade + crossbars + watch posts
        for side in (-1, 1):
            for i in range(10):
                x = side * (2.6 + i * 0.52)
                add_cyl(f"Log_{side}_{i}", (x, 0, 1.55), 0.24, 3.1, dark_wood, verts=8)
                add_cone(f"Tip_{side}_{i}", (x, 0, 3.35), 0.24, 0.03, 0.5, dark_wood, verts=8)
            add_cube(f"RailLow_{side}", (side * 5.0, -0.22, 0.9), (5.2, 0.18, 0.28), iron)
            add_cube(f"RailHigh_{side}", (side * 5.0, -0.22, 2.2), (5.2, 0.18, 0.28), iron)
            add_cube(f"Post_{side}", (side * 2.45, 0, 2.0), (0.65, 0.65, 4.0), dark_wood)
        add_cube("GateDoor", (0, 0, 1.45), (4.4, 0.28, 2.9), dark_wood)
        add_cube("GateBand1", (0, -0.16, 0.8), (4.4, 0.08, 0.22), iron)
        add_cube("GateBand2", (0, -0.16, 2.1), (4.4, 0.08, 0.22), iron)
    elif level == 3:
        # Rustic stone wall + oak-and-iron gate
        for side in (-1, 1):
            add_cube(f"StoneWall_{side}", (side * 5.2, 0, 1.75), (5.6, 1.1, 3.5), stone)
            add_cube(f"Tower_{side}", (side * 2.6, 0, 2.4), (1.3, 1.4, 4.8), stone)
            for m in range(3):
                add_cube(f"Merlon_{side}_{m}", (side * (3.6 + m * 1.6), 0, 3.75), (0.9, 1.15, 0.55), stone)
        add_cube("Lintel", (0, 0, 3.35), (4.2, 1.2, 0.7), stone)
        add_cube("GateDoor", (0, 0, 1.5), (4.0, 0.34, 3.0), dark_wood)
        add_cube("GateIron", (0, -0.19, 1.5), (4.0, 0.08, 0.28), iron)
    elif level == 4:
        # Ashlar stone fortress wall + tall towers + reinforced gate
        for side in (-1, 1):
            add_cube(f"AshlarWall_{side}", (side * 5.4, 0, 2.15), (6.0, 1.35, 4.3), ashlar)
            add_cube(f"Tower_{side}", (side * 2.7, 0, 3.1), (1.6, 1.75, 6.2), ashlar)
            add_cube(f"TowerCap_{side}", (side * 2.7, 0, 6.35), (1.85, 1.95, 0.4), iron)
            for m in range(4):
                add_cube(f"Merlon_{side}_{m}", (side * (3.8 + m * 1.4), 0, 4.6), (0.8, 1.4, 0.65), ashlar)
        add_cube("Arch", (0, 0, 3.9), (4.4, 1.45, 0.9), ashlar)
        add_cube("GateDoor", (0, 0, 1.75), (4.1, 0.4, 3.5), iron)
        add_cube("GateTrim", (0, -0.22, 1.75), (0.35, 0.08, 3.5), gold)
    else:
        # Imperial Battlement Wall (level 5) with gold-trimmed twin towers & portcullis
        for side in (-1, 1):
            add_cube(f"ImpWall_{side}", (side * 5.6, 0, 2.55), (6.4, 1.55, 5.1), ashlar)
            add_cube(f"Tower_{side}", (side * 2.8, 0, 3.85), (1.9, 2.0, 7.7), ashlar)
            add_cube(f"TowerGold_{side}", (side * 2.8, 0, 7.8), (2.15, 2.2, 0.35), gold)
            add_cone(f"Spire_{side}", (side * 2.8, 0, 8.9), 1.0, 0.08, 2.1, iron, verts=8)
            for m in range(4):
                add_cube(f"Merlon_{side}_{m}", (side * (4.1 + m * 1.4), 0, 5.45), (0.85, 1.6, 0.75), ashlar)
        add_cube("Arch", (0, 0, 4.45), (4.6, 1.65, 1.1), ashlar)
        add_cube("Crest", (0, -0.88, 4.45), (1.1, 0.14, 1.1), gold)
        add_cube("GateDoor", (0, 0, 1.95), (4.2, 0.44, 3.9), iron)
        for bx in (-1.4, -0.7, 0.0, 0.7, 1.4):
            add_cyl(f"Bar_{bx}", (bx, -0.25, 1.95), 0.06, 3.9, gold, verts=8)

    join_and_export(f"Muralla_v{level}.fbx")


if __name__ == "__main__":
    for lvl in range(1, 6):
        build_wall(lvl)
    print("ALL v0.3.1 WALLS DONE")
