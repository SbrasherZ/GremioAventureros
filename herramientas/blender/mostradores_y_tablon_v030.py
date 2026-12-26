import bpy
import bmesh
import math
import os

GUILD_OUT = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Gremio"
os.makedirs(GUILD_OUT, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color=(0.7, 0.7, 0.7, 1.0), metallic=0.0, roughness=0.65, emission=None, emission_strength=0.0):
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


def add_desk_lantern(parts, x, y, z, iron, brass, glass, variant):
    parts.append(cyl(f"LanternBase_{x}", 0.085, 0.068, 0.045, 12, (x, y, z + 0.022), material=brass))
    parts.append(cyl(f"LanternPole_{x}", 0.022, 0.020, 0.42, 10, (x, y, z + 0.25), material=iron))
    parts.append(cyl(f"LanternRing_{x}", 0.055, 0.055, 0.025, 12, (x, y, z + 0.45), material=brass))
    segs = 6 if variant == 1 else 8
    parts.append(cyl(f"LanternGlass_{x}", 0.066, 0.066, 0.16, segs, (x, y, z + 0.54), material=glass))
    parts.append(cyl(f"LanternCap_{x}", 0.095, 0.032, 0.065, segs, (x, y, z + 0.65), material=iron))
    parts.append(sphere(f"LanternFinial_{x}", 0.022, 10, (x, y, z + 0.695), material=brass))


def build_quest_counter(variant):
    """5.20 m wide Reception Quest Counter (front faces -Y in Blender -> -Z in Unity)."""
    clear_scene()
    if variant == 0:
        wood_dark = mat("OakDark", (0.20, 0.13, 0.085, 1.0), 0.0, 0.55)
        wood_mid = mat("OakPanel", (0.31, 0.20, 0.125, 1.0), 0.0, 0.52)
        brass = mat("GuildBrass", (0.86, 0.66, 0.26, 1.0), 0.90, 0.30)
    else:
        wood_dark = mat("WalnutDark", (0.17, 0.10, 0.075, 1.0), 0.0, 0.48)
        wood_mid = mat("MahoganyPanel", (0.36, 0.19, 0.125, 1.0), 0.0, 0.48)
        brass = mat("CopperGold", (0.88, 0.58, 0.30, 1.0), 0.90, 0.28)
    stone = mat("PlinthStone", (0.40, 0.39, 0.37, 1.0), 0.0, 0.85)
    iron = mat("WroughtIron", (0.16, 0.17, 0.19, 1.0), 0.82, 0.42)
    glass = mat("LanternGlassWarm", (1.0, 0.90, 0.65, 1.0), 0.0, 0.15,
                emission=(1.0, 0.84, 0.48, 1.0), emission_strength=2.6)
    paper = mat("Parchment", (0.91, 0.85, 0.71, 1.0), 0.0, 0.82)
    leather = mat("LedgerLeather", (0.28, 0.11, 0.09, 1.0), 0.0, 0.62)
    crimson = mat("SealCrimson", (0.64, 0.11, 0.11, 1.0), 0.0, 0.50)

    W, D, H = 5.20, 0.86, 1.02
    top_t = 0.06
    top_z = H + top_t
    parts = []

    # Stone plinth + main cabinet + overhanging top.
    parts.append(box("Plinth", (W - 0.06, D - 0.06, 0.12), (0, 0, 0.06), bevel=0.015, material=stone))
    parts.append(box("Body", (W - 0.10, D - 0.12, H - 0.12), (0, 0.02, 0.12 + (H - 0.12) * 0.5), bevel=0.01, material=wood_dark))
    parts.append(box("TopSlab", (W + 0.08, D + 0.08, top_t), (0, -0.02, H + top_t * 0.5), bevel=0.015, material=wood_dark))
    parts.append(box("TopTrimFront", (W + 0.09, 0.02, 0.018), (0, -D * 0.5 - 0.055, H + 0.03), bevel=0.004, material=brass))

    # 5 recessed front wainscoting panels with brass borders (-Y front).
    panels = 5
    inner_w = W - 0.24
    pw = inner_w / panels
    front_y = -D * 0.5 + 0.075
    for i in range(panels):
        cx = -inner_w * 0.5 + (i + 0.5) * pw
        parts.append(box(f"PanelFrame_{i}", (pw - 0.07, 0.04, 0.66), (cx, front_y, 0.56), bevel=0.008, material=wood_mid))
        parts.append(box(f"PanelInset_{i}", (pw - 0.18, 0.02, 0.52), (cx, front_y - 0.016, 0.56), bevel=0.006, material=wood_dark))
        parts.append(box(f"PanelBrassTop_{i}", (pw - 0.16, 0.024, 0.018), (cx, front_y - 0.022, 0.82), bevel=0.003, material=brass))
        parts.append(box(f"PanelBrassBot_{i}", (pw - 0.16, 0.024, 0.018), (cx, front_y - 0.022, 0.30), bevel=0.003, material=brass))

    # Pilasters & corner brass caps.
    for i in range(panels + 1):
        px = -inner_w * 0.5 + i * pw
        parts.append(box(f"Pilaster_{i}", (0.065, 0.06, 0.88), (px, front_y - 0.012, 0.56), bevel=0.008, material=wood_dark))
    for sx in (-1, 1):
        parts.append(box(f"CornerCap_{sx}", (0.11, 0.11, 0.09), (sx * (W * 0.5 - 0.04), -D * 0.5 + 0.04, H - 0.04), bevel=0.01, material=brass))

    # Central guild crest medallion on front (-Y).
    parts.append(cyl("CrestOuter", 0.20, 0.20, 0.03, 12, (0, front_y - 0.038, 0.57), rot=(math.pi * 0.5, 0, 0), material=brass))
    parts.append(cyl("CrestInner", 0.145, 0.145, 0.038, 12, (0, front_y - 0.044, 0.57), rot=(math.pi * 0.5, 0, 0), material=crimson))
    parts.append(box("CrestStar", (0.08, 0.02, 0.08), (0, front_y - 0.064, 0.57), rot=(0, math.pi * 0.25, 0), bevel=0.004, material=brass))

    # Brass customer footrest rail along front.
    parts.append(cyl("FootRail", 0.018, 0.018, W - 0.42, 10, (0, -D * 0.5 - 0.08, 0.17), rot=(0, math.pi * 0.5, 0), material=brass))
    for bx in (-2.1, -0.7, 0.7, 2.1):
        parts.append(cyl(f"RailBrk_{bx}", 0.012, 0.012, 0.14, 8, (bx, -D * 0.5 - 0.01, 0.17), rot=(math.pi * 0.5, 0, 0), material=brass))

    # Staff drawers on back (+Y).
    for i in range(panels):
        cx = -inner_w * 0.5 + (i + 0.5) * pw
        parts.append(box(f"Drawer_{i}", (pw - 0.12, 0.03, 0.16), (cx, D * 0.5 - 0.035, 0.80), bevel=0.006, material=wood_mid))
        parts.append(sphere(f"Knob_{i}", 0.018, 8, (cx, D * 0.5 - 0.01, 0.80), material=brass))

    # Clean sculpted tabletop props.
    add_desk_lantern(parts, -2.15, -0.05, top_z, iron, brass, glass, variant)
    add_desk_lantern(parts, 2.15, -0.05, top_z, iron, brass, glass, variant)

    # Open guild ledger (x = -0.82).
    parts.append(box("LedgerCover", (0.50, 0.34, 0.018), (-0.82, 0.02, top_z + 0.009), rot=(0, 0, 0.06), bevel=0.004, material=leather))
    parts.append(box("LedgerPageL", (0.22, 0.30, 0.016), (-0.935, 0.025, top_z + 0.024), rot=(0, -0.06, 0.06), bevel=0.003, material=paper))
    parts.append(box("LedgerPageR", (0.22, 0.30, 0.016), (-0.705, 0.015, top_z + 0.024), rot=(0, 0.06, 0.06), bevel=0.003, material=paper))
    parts.append(box("LedgerSpine", (0.04, 0.32, 0.022), (-0.82, 0.02, top_z + 0.014), rot=(0, 0, 0.06), bevel=0.004, material=brass))

    # Inkwell + quill (x = -0.35).
    parts.append(cyl("Inkwell", 0.036, 0.026, 0.055, 10, (-0.35, -0.04, top_z + 0.027), material=brass))
    parts.append(cyl("QuillStem", 0.005, 0.002, 0.24, 6, (-0.31, -0.02, top_z + 0.14), rot=(0.25, 0.35, 0), material=paper))
    parts.append(box("QuillFeather", (0.022, 0.004, 0.13), (-0.275, 0.005, top_z + 0.19), rot=(0.25, 0.35, 0.2), bevel=0.001, material=paper))

    # Reception brass bell (x = +0.20).
    parts.append(cyl("BellBase", 0.068, 0.062, 0.018, 14, (0.20, -0.10, top_z + 0.009), material=iron))
    parts.append(sphere("BellDome", 0.056, 14, (0.20, -0.10, top_z + 0.025), scale=(1, 1, 0.85), material=brass))
    parts.append(cyl("BellBtn", 0.014, 0.014, 0.022, 10, (0.20, -0.10, top_z + 0.075), material=brass))

    # Rolled parchment quest scrolls tied with crimson ribbon (x = +0.98).
    for idx, (ox, oy, oz, yaw) in enumerate([(0.95, 0.04, 0.026, 0.12), (1.03, 0.02, 0.026, -0.08), (0.99, 0.03, 0.068, 0.04)]):
        parts.append(cyl(f"Scroll_{idx}", 0.024, 0.024, 0.30, 10, (ox, oy, top_z + oz), rot=(math.pi * 0.5, 0, yaw), material=paper))
        parts.append(cyl(f"Ribbon_{idx}", 0.027, 0.027, 0.026, 10, (ox, oy, top_z + oz), rot=(math.pi * 0.5, 0, yaw), material=crimson))

    # Neat stack of stamped contract folios (x = +1.62).
    for s in range(4):
        parts.append(box(f"Folio_{s}", (0.24, 0.30, 0.012), (1.62 + (s % 2) * 0.008, -0.01, top_z + 0.006 + s * 0.013),
                         rot=(0, 0, (s - 1.5) * 0.05), bevel=0.002, material=paper))
    parts.append(cyl("FolioSeal", 0.020, 0.020, 0.008, 10, (1.68, -0.08, top_z + 0.055), material=crimson))

    return export_model(GUILD_OUT, f"MostradorMisiones_v{variant}", parts)


def build_shop_counter(variant):
    """3.00 m wide Merchant Shop Counter — unmistakably distinct from Quest Counter."""
    clear_scene()
    wood = mat("HoneyOak", (0.50, 0.34, 0.18, 1.0), 0.0, 0.55) if variant == 0 else mat("CedarWarm", (0.46, 0.27, 0.15, 1.0), 0.0, 0.50)
    wood_dark = mat("OakTrim", (0.26, 0.16, 0.09, 1.0), 0.0, 0.58)
    cloth = mat("MerchantEmerald", (0.09, 0.42, 0.26, 1.0), 0.0, 0.85) if variant == 0 else mat("MerchantBurgundy", (0.52, 0.11, 0.18, 1.0), 0.0, 0.85)
    brass = mat("MerchantBrass", (0.90, 0.71, 0.28, 1.0), 0.90, 0.28)
    gold = mat("GoldIngot", (0.96, 0.78, 0.22, 1.0), 0.95, 0.22)
    silver = mat("SilverIngot", (0.82, 0.85, 0.90, 1.0), 0.92, 0.25)
    glass_clear = mat("CaseGlass", (0.82, 0.93, 0.96, 0.45), 0.05, 0.08)
    potion_red = mat("PotionRed", (0.88, 0.14, 0.20, 1.0), 0.0, 0.12, emission=(0.85, 0.10, 0.14, 1.0), emission_strength=0.9)
    potion_blue = mat("PotionBlue", (0.16, 0.54, 0.95, 1.0), 0.0, 0.12, emission=(0.14, 0.46, 0.92, 1.0), emission_strength=0.9)
    lantern_glow = mat("ShopLanternGlow", (1.0, 0.92, 0.68, 1.0), 0.0, 0.15, emission=(1.0, 0.86, 0.50, 1.0), emission_strength=2.6)
    stone = mat("ShopBase", (0.44, 0.42, 0.39, 1.0), 0.0, 0.85)

    W, D, H = 3.00, 0.86, 1.00
    top_t = 0.06
    top_z = H + top_t
    parts = []

    # Cabinet base & vertical slat siding.
    parts.append(box("Base", (W - 0.06, D - 0.06, 0.10), (0, 0, 0.05), bevel=0.012, material=stone))
    parts.append(box("Body", (W - 0.10, D - 0.12, H - 0.10), (0, 0.02, 0.10 + (H - 0.10) * 0.5), bevel=0.01, material=wood_dark))
    slats = 12
    sw = (W - 0.16) / slats
    for i in range(slats):
        sx = -(W - 0.16) * 0.5 + (i + 0.5) * sw
        parts.append(box(f"Slat_{i}", (sw - 0.018, 0.04, H - 0.24), (sx, -D * 0.5 + 0.06, 0.55), bevel=0.006, material=wood))
    parts.append(box("Top", (W + 0.08, D + 0.08, top_t), (0, -0.02, H + top_t * 0.5), bevel=0.014, material=wood))

    # Draped merchant cloth runner overhanging front (-Y).
    parts.append(box("RunnerTop", (0.72, D + 0.10, 0.014), (0.30, -0.02, top_z + 0.007), bevel=0.003, material=cloth))
    parts.append(box("RunnerFront", (0.72, 0.018, 0.52), (0.30, -D * 0.5 - 0.065, top_z - 0.25), bevel=0.004, material=cloth))
    parts.append(box("RunnerGoldHem", (0.74, 0.024, 0.036), (0.30, -D * 0.5 - 0.068, top_z - 0.50), bevel=0.004, material=brass))

    # Corner brass braces.
    for sx in (-1, 1):
        parts.append(box(f"Corner_{sx}", (0.10, 0.10, 0.08), (sx * (W * 0.5 - 0.03), -D * 0.5 + 0.03, H - 0.04), bevel=0.008, material=brass))

    # Left half: integrated glass-topped display case showing ingots & cloth rolls.
    parts.append(box("CaseBase", (1.12, 0.58, 0.05), (-0.74, -0.02, top_z + 0.025), bevel=0.006, material=wood_dark))
    parts.append(box("CaseVelvet", (1.02, 0.48, 0.015), (-0.74, -0.02, top_z + 0.055), bevel=0.003, material=cloth))
    # Display goods inside.
    for i in range(3):
        parts.append(box(f"GoldBar_{i}", (0.14, 0.065, 0.045), (-1.05 + i * 0.08, -0.10 + (i % 2) * 0.05, top_z + 0.085),
                         rot=(0, 0, 0.18), bevel=0.006, material=gold))
    for i in range(2):
        parts.append(box(f"SilverBar_{i}", (0.14, 0.065, 0.045), (-0.64 + i * 0.09, -0.08, top_z + 0.085),
                         rot=(0, 0, -0.12), bevel=0.006, material=silver))
    parts.append(cyl("ClothBolt", 0.055, 0.055, 0.28, 12, (-0.42, 0.06, top_z + 0.115), rot=(0, math.pi * 0.5, 0.15), material=cloth))
    # Glass hood & brass corner posts.
    parts.append(box("CaseGlassTop", (1.08, 0.54, 0.016), (-0.74, -0.02, top_z + 0.26), bevel=0.002, material=glass_clear))
    for px in (-1.27, -0.21):
        for py in (-0.28, 0.24):
            parts.append(box(f"CasePost_{px}_{py}", (0.028, 0.028, 0.21), (px, py, top_z + 0.155), bevel=0.003, material=brass))

    # Two glowing potion flasks (x = -0.02 and +0.09).
    for (fx, fy, pmat, name) in [(-0.04, -0.12, potion_red, "PotionR"), (0.07, -0.04, potion_blue, "PotionB")]:
        parts.append(sphere(f"{name}_Body", 0.048, 12, (fx, fy, top_z + 0.052), scale=(1, 1, 1.08), material=pmat))
        parts.append(cyl(f"{name}_Neck", 0.018, 0.022, 0.055, 10, (fx, fy, top_z + 0.115), material=glass_clear))
        parts.append(cyl(f"{name}_Cork", 0.015, 0.018, 0.022, 8, (fx, fy, top_z + 0.148), material=wood))

    # Brass balance scale (x = +0.34).
    sx, sy = 0.34, 0.02
    parts.append(cyl("ScaleBase", 0.085, 0.068, 0.032, 12, (sx, sy, top_z + 0.028), material=brass))
    parts.append(cyl("ScalePost", 0.018, 0.014, 0.34, 10, (sx, sy, top_z + 0.20), material=brass))
    parts.append(box("ScaleBeam", (0.34, 0.018, 0.020), (sx, sy, top_z + 0.36), bevel=0.003, material=brass))
    for side in (-1, 1):
        px = sx + side * 0.155
        parts.append(cyl(f"ScaleChain_{side}", 0.004, 0.004, 0.16, 6, (px, sy, top_z + 0.28), material=brass))
        parts.append(cyl(f"ScalePan_{side}", 0.062, 0.042, 0.020, 12, (px, sy, top_z + 0.195), material=brass))

    # Open wooden coin chest with gleaming gold/silver coins (x = +0.86).
    cx, cy = 0.86, 0.0
    parts.append(box("ChestBody", (0.30, 0.22, 0.13), (cx, cy, top_z + 0.065), bevel=0.008, material=wood_dark))
    parts.append(box("ChestLid", (0.30, 0.22, 0.04), (cx, cy + 0.13, top_z + 0.19), rot=(-0.95, 0, 0), bevel=0.006, material=wood))
    parts.append(box("ChestBand", (0.31, 0.022, 0.14), (cx, cy - 0.105, top_z + 0.068), bevel=0.003, material=brass))
    for i in range(5):
        parts.append(cyl(f"Coin_{i}", 0.026, 0.026, 0.012, 10, (cx - 0.08 + i * 0.04, cy - 0.02 + (i % 2) * 0.04, top_z + 0.135), material=gold))

    # Single curved-arm brass corner lantern (x = +1.28).
    add_desk_lantern(parts, 1.28, -0.02, top_z, wood_dark, brass, lantern_glow, variant)

    return export_model(GUILD_OUT, f"MostradorTienda_v{variant}", parts)


def build_mission_board(variant):
    """2.15 m wide Wall-Mounted Mission Board — wall-safe Z offset, NO floor feet, rich cork contrast."""
    clear_scene()
    frame_wood = mat("BoardFrameDark", (0.20, 0.125, 0.08, 1.0), 0.0, 0.56) if variant == 0 else mat("BoardFrameWalnut", (0.25, 0.14, 0.09, 1.0), 0.0, 0.50)
    cork = mat("WarmCork", (0.56, 0.40, 0.24, 1.0), 0.0, 0.92) if variant == 0 else mat("DeepCork", (0.48, 0.34, 0.21, 1.0), 0.0, 0.92)
    brass = mat("BoardBrass", (0.86, 0.67, 0.26, 1.0), 0.90, 0.30)
    crimson = mat("BoardCrimson", (0.62, 0.12, 0.12, 1.0), 0.0, 0.55)

    # Back sits at y = +0.045 in Blender -> z = -0.045 in Unity (completely clears WallStoneThick wainscot!).
    W, H = 2.00, 1.45
    bottom_z = 0.85
    mid_z = bottom_z + H * 0.5
    back_y = -0.045
    cork_y = -0.070
    frame_y = -0.095
    parts = []

    # Recessed corkboard backing.
    parts.append(box("CorkBack", (W + 0.04, 0.032, H + 0.04), (0, back_y - 0.014, mid_z), bevel=0.004, material=frame_wood))
    parts.append(box("CorkSurface", (W, 0.022, H), (0, cork_y, mid_z), bevel=0.002, material=cork))

    # Thick carved outer frame.
    parts.append(box("FrameTop", (W + 0.22, 0.095, 0.10), (0, frame_y, bottom_z + H + 0.045), bevel=0.012, material=frame_wood))
    parts.append(box("FrameBot", (W + 0.22, 0.095, 0.10), (0, frame_y, bottom_z - 0.045), bevel=0.012, material=frame_wood))
    for sx in (-1, 1):
        parts.append(box(f"FrameSide_{sx}", (0.10, 0.090, H + 0.04), (sx * (W * 0.5 + 0.055), frame_y, mid_z), bevel=0.012, material=frame_wood))
        parts.append(box(f"BrassCornerTop_{sx}", (0.12, 0.10, 0.035), (sx * (W * 0.5 + 0.055), frame_y - 0.008, bottom_z + H + 0.045), bevel=0.005, material=brass))
        parts.append(box(f"BrassCornerBot_{sx}", (0.12, 0.10, 0.035), (sx * (W * 0.5 + 0.055), frame_y - 0.008, bottom_z - 0.045), bevel=0.005, material=brass))

    # Carved pediment header & guild crest medallion.
    parts.append(box("HeaderPlaque", (W * 0.52, 0.09, 0.20), (0, frame_y - 0.01, bottom_z + H + 0.18), bevel=0.012, material=frame_wood))
    parts.append(box("HeaderTrim", (W * 0.46, 0.025, 0.03), (0, frame_y - 0.055, bottom_z + H + 0.25), bevel=0.004, material=brass))
    parts.append(cyl("CrestDisc", 0.11, 0.11, 0.032, 12, (0, frame_y - 0.055, bottom_z + H + 0.17), rot=(math.pi * 0.5, 0, 0), material=brass))
    parts.append(cyl("CrestCore", 0.075, 0.075, 0.036, 12, (0, frame_y - 0.060, bottom_z + H + 0.17), rot=(math.pi * 0.5, 0, 0), material=crimson))

    # Decorative wooden corbel brackets beneath the bottom rail (no floor feet!).
    for sx in (-0.75, 0.75):
        parts.append(box(f"Corbel_{sx}", (0.09, 0.08, 0.16), (sx, frame_y + 0.012, bottom_z - 0.16), rot=(0.22, 0, 0), bevel=0.008, material=frame_wood))

    return export_model(GUILD_OUT, f"Tablon_v{variant}", parts)


def build_storage_rack(variant):
    """2.20 m wide 3-tier heavy timber warehouse rack; shelves stay bare so StorageRackVisual fills them."""
    clear_scene()
    wood_post = mat("RackPostDark", (0.24, 0.16, 0.10, 1.0), 0.0, 0.62) if variant == 0 else mat("RackPostWalnut", (0.29, 0.18, 0.11, 1.0), 0.0, 0.58)
    wood_shelf = mat("RackShelfPlank", (0.42, 0.29, 0.17, 1.0), 0.0, 0.68)
    iron = mat("RackIron", (0.19, 0.20, 0.22, 1.0), 0.85, 0.45)
    brass = mat("RackBrass", (0.86, 0.67, 0.26, 1.0), 0.90, 0.30)

    W, D, H = 2.20, 0.72, 2.10
    parts = []

    # 4 corner posts with iron floor shoes.
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * (W * 0.5 - 0.06), sy * (D * 0.5 - 0.06)
            parts.append(box(f"Post_{sx}_{sy}", (0.095, 0.095, H), (px, py, H * 0.5), bevel=0.008, material=wood_post))
            parts.append(box(f"Shoe_{sx}_{sy}", (0.115, 0.115, 0.08), (px, py, 0.04), bevel=0.006, material=iron))

    # 3 heavy plank shelves (y = 0.24, 0.92, 1.58 in Unity -> z in Blender).
    for idx, sz in enumerate((0.24, 0.92, 1.58)):
        parts.append(box(f"Shelf_{idx}", (W - 0.06, D - 0.04, 0.055), (0, 0, sz), bevel=0.006, material=wood_shelf))
        parts.append(box(f"ShelfLip_{idx}", (W - 0.04, 0.032, 0.072), (0, -D * 0.5 + 0.025, sz + 0.01), bevel=0.004, material=wood_post))
        for sx in (-1, 1):
            parts.append(box(f"Strap_{idx}_{sx}", (0.04, D - 0.02, 0.035), (sx * (W * 0.5 - 0.06), 0, sz - 0.028), bevel=0.003, material=iron))

    # Rear X-bracing (+Y side in Blender).
    parts.append(box("BraceA", (2.30, 0.035, 0.08), (0, D * 0.5 - 0.055, 1.02), rot=(0, 0.68, 0), bevel=0.004, material=wood_post))
    parts.append(box("BraceB", (2.30, 0.035, 0.08), (0, D * 0.5 - 0.055, 1.02), rot=(0, -0.68, 0), bevel=0.004, material=wood_post))

    # Top header crest beam.
    parts.append(box("HeaderBeam", (W + 0.08, D + 0.04, 0.09), (0, 0, H - 0.045), bevel=0.010, material=wood_post))
    parts.append(box("CrestPlaque", (0.76, 0.04, 0.17), (0, -D * 0.5 - 0.02, H - 0.02), bevel=0.006, material=wood_post))
    parts.append(cyl("CrestEmblem", 0.055, 0.055, 0.022, 10, (0, -D * 0.5 - 0.045, H - 0.02), rot=(math.pi * 0.5, 0, 0), material=brass))

    return export_model(GUILD_OUT, f"Almacen_v{variant}", parts)


if __name__ == "__main__":
    for v in (0, 1):
        build_quest_counter(v)
        build_shop_counter(v)
        build_mission_board(v)
        build_storage_rack(v)
    print("ALL_V030_GUILD_PROPS_DONE")
