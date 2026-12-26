import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

OUT_DIR = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Modelos\Armas\Luchador"
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color=(0.7, 0.7, 0.7, 1.0), metallic=0.8, roughness=0.35):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = color
            bsdf.inputs["Metallic"].default_value = metallic
            bsdf.inputs["Roughness"].default_value = roughness
    return mat


def mat_slots():
    return {
        "metal": make_mat("metal", (0.62, 0.64, 0.68, 1.0), 0.90, 0.30),
        "filo": make_mat("filo", (0.86, 0.88, 0.92, 1.0), 0.96, 0.20),
        "adorno": make_mat("adorno", (0.88, 0.68, 0.28, 1.0), 0.92, 0.26),
        "cuero": make_mat("cuero", (0.34, 0.20, 0.12, 1.0), 0.0, 0.68),
        "gema": make_mat("gema", (0.28, 0.78, 1.0, 1.0), 0.0, 0.12),
    }


def create_box(name, size, loc, rot=(0, 0, 0), bevel=0.004, segs=2, mat=None):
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
    if mat:
        obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj


def create_cyl(name, r1, r2, depth, verts, loc, rot=(0, 0, 0), mat=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts, radius1=r1, radius2=r2, depth=depth)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if mat:
        obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj


def create_gem(name, radius, loc, scale=(1.0, 1.0, 0.65), mat=None):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=radius)
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    if mat:
        obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj


def create_curved_claw(name, length, width, thick, curve, loc, rot=(0, 0, 0), mat=None, edge_mat=None):
    bm = bmesh.new()
    segs = 8
    rings = []
    for i in range(segs + 1):
        t = i / segs
        w = width * (1.0 - t * 0.88)
        d = thick * (1.0 - t * 0.80)
        z = t * length
        y = -curve * t * t
        ring = [
            bm.verts.new((-w * 0.5, y, z)),
            bm.verts.new((0.0, y + d, z)),
            bm.verts.new((w * 0.5, y, z)),
            bm.verts.new((0.0, y - d, z)),
        ]
        rings.append(ring)
    for i in range(segs):
        a = rings[i]
        b = rings[i + 1]
        for c in range(4):
            d = (c + 1) % 4
            f = bm.faces.new((a[c], a[d], b[d], b[c]))
            f.material_index = 1 if edge_mat and c in (1, 2) else 0
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if mat:
        obj.data.materials.append(mat)
    if edge_mat:
        obj.data.materials.append(edge_mat)
    bpy.context.collection.objects.link(obj)
    return obj


def finalize_and_export(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    # Box UV unwrap for crisp 2K texture mapping in Unity.
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=0.35)
    bpy.ops.object.mode_set(mode='OBJECT')

    for poly in obj.data.polygons:
        poly.use_smooth = True

    out_path = os.path.join(OUT_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
        add_leaf_bones=False,
        mesh_smooth_type='FACE',
    )
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print(f"EXPORTED {name}.fbx  verts={len(obj.data.vertices)}  tris={tris}  mats={[m.name for m in obj.data.materials]}")
    return out_path


def build_knuckles(tier):
    clear_scene()
    m = mat_slots()
    parts = []
    # Ergonomic leather-wrapped palm grip bar (horizontal along X, grip centered at origin).
    parts.append(create_cyl("Grip", 0.017, 0.017, 0.118, 12, (0, 0, -0.015), (0, math.pi / 2, 0), m["cuero"]))
    # Side guard struts connecting palm grip to knuckle bridge.
    for sx in (-0.056, 0.056):
        parts.append(create_box("Strut", (0.014, 0.024, 0.072), (sx, 0, 0.018), bevel=0.004, mat=m["metal"]))
    # Sculpted knuckle bridge arch.
    parts.append(create_box("Bridge", (0.128, 0.028, 0.026), (0, 0, 0.054), bevel=0.007, segs=3, mat=m["metal"]))
    # Four ergonomic finger rings / dividers.
    for i in range(4):
        fx = -0.039 + i * 0.026
        parts.append(create_box("RingCap", (0.022, 0.026, 0.018), (fx, 0, 0.070), bevel=0.005, mat=m["filo" if tier >= 1 else "metal"]))
        if tier == 0:
            parts.append(create_cyl("Stud", 0.006, 0.003, 0.010, 6, (fx, 0, 0.082), (0, 0, 0), m["adorno"]))
        elif tier == 1:
            parts.append(create_cyl("Spike", 0.0075, 0.001, 0.024, 6, (fx, 0, 0.088), (0, 0, 0), m["filo"]))
        else:
            parts.append(create_curved_claw("Fang", 0.036, 0.013, 0.006, 0.006, (fx, 0, 0.076), (0, 0, 0), m["filo"], m["adorno"]))
    # Trim & rune gem for higher tiers.
    if tier >= 1:
        parts.append(create_box("TrimPlate", (0.114, 0.032, 0.014), (0, 0, 0.052), bevel=0.003, mat=m["adorno"]))
        parts.append(create_gem("RuneGem", 0.011, (0, 0.019, 0.054), mat=m["gema"]))
    if tier >= 2:
        parts.append(create_box("BackGuard", (0.132, 0.018, 0.032), (0, -0.024, 0.026), bevel=0.005, mat=m["adorno"]))
        for sx in (-0.068, 0.068):
            parts.append(create_cyl("SideHorn", 0.008, 0.001, 0.032, 6, (sx, 0, 0.052), (0, math.pi / 2 if sx > 0 else -math.pi / 2, 0), m["filo"]))
    return finalize_and_export(f"nudillos_v{tier}", parts)


def build_gauntlet(tier):
    clear_scene()
    m = mat_slots()
    parts = []
    # Flared armored forearm cuff extending below wrist.
    cuff_len = 0.22 + tier * 0.025
    parts.append(create_cyl("ForearmCuff", 0.060 + tier * 0.004, 0.046, cuff_len, 14, (0, 0, -cuff_len * 0.5 + 0.01), (0, 0, 0), m["metal"]))
    parts.append(create_cyl("CuffLiner", 0.055, 0.043, cuff_len + 0.014, 12, (0, 0, -cuff_len * 0.5 + 0.01), (0, 0, 0), m["cuero"]))
    # Layered articulated lames along cuff.
    lames = 2 + tier
    for i in range(lames):
        lz = -0.03 - i * (cuff_len * 0.72 / lames)
        lr = 0.049 + (i / max(1, lames)) * 0.014
        parts.append(create_cyl("Lame", lr + 0.005, lr + 0.002, 0.018, 14, (0, 0, lz), (0, 0, 0), m["adorno" if i == lames - 1 or tier >= 2 else "metal"]))
    # Armored palm & metacarpal shell.
    parts.append(create_box("FistShell", (0.106, 0.078, 0.092), (0, 0.005, 0.050), bevel=0.014, segs=3, mat=m["metal"]))
    # Thumb guard.
    parts.append(create_box("ThumbPlate", (0.042, 0.038, 0.048), (0.056, -0.010, 0.048), (0.2, 0.3, 0), bevel=0.008, mat=m["cuero" if tier == 0 else "metal"]))
    # Segmented knuckle bar & striker plates.
    parts.append(create_box("KnucklePlate", (0.114, 0.036, 0.034), (0, 0.030, 0.088), bevel=0.007, mat=m["filo"]))
    for i in range(4):
        fx = -0.036 + i * 0.024
        parts.append(create_box("FingerGuard", (0.021, 0.038, 0.042), (fx, 0.028, 0.095), (-0.28, 0, 0), bevel=0.004, mat=m["metal"]))
        if tier >= 1:
            parts.append(create_cyl("KnuckleSpike", 0.006, 0.001, 0.020 + tier * 0.006, 6, (fx, 0.048, 0.098), (-math.pi / 2, 0, 0), m["filo"]))
    # Back-of-hand crest & rune core.
    if tier >= 1:
        parts.append(create_box("CrestTrim", (0.078, 0.016, 0.072), (0, 0.042, 0.048), bevel=0.004, mat=m["adorno"]))
        parts.append(create_gem("CoreGem", 0.015, (0, 0.052, 0.050), mat=m["gema"]))
    if tier >= 2:
        parts.append(create_box("ElbowFin", (0.022, 0.068, 0.096), (0, 0.056, -cuff_len * 0.72), (-0.35, 0, 0), bevel=0.005, mat=m["adorno"]))
        parts.append(create_gem("CuffGem", 0.012, (0, 0.056, -0.08), mat=m["gema"]))
    return finalize_and_export(f"guantelete_v{tier}", parts)


def build_claws(tier):
    clear_scene()
    m = mat_slots()
    parts = []
    # Leather forearm bracer with metal straps.
    parts.append(create_cyl("Bracer", 0.052, 0.043, 0.21, 14, (0, 0, -0.095), (0, 0, 0), m["cuero"]))
    for sz in (-0.04, -0.10, -0.16):
        parts.append(create_cyl("Strap", 0.054, 0.052, 0.016, 14, (0, 0, sz), (0, 0, 0), m["metal" if tier == 0 else "adorno"]))
    # Riveted knuckle mount plate.
    parts.append(create_box("MountBase", (0.108, 0.032, 0.082), (0, 0.022, 0.038), bevel=0.007, mat=m["metal"]))
    parts.append(create_box("PalmGrip", (0.094, 0.024, 0.024), (0, -0.010, 0.020), bevel=0.006, mat=m["cuero"]))
    # Three curved diamond-bevel blades fanning subtly.
    blade_len = 0.21 + tier * 0.055
    for i in range(3):
        fx = (i - 1) * 0.031
        fan = (i - 1) * 0.085
        mid_boost = 1.12 if i == 1 else 0.96
        parts.append(
            create_curved_claw(
                f"ClawBlade_{i}",
                blade_len * mid_boost,
                0.020 + tier * 0.003,
                0.007,
                0.028 + tier * 0.010,
                (fx, 0.026, 0.072),
                (0.08, fan, 0),
                m["metal"],
                m["filo"],
            )
        )
        parts.append(create_box("ClawCollar", (0.020, 0.028, 0.024), (fx, 0.024, 0.072), bevel=0.004, mat=m["adorno"]))
    if tier >= 1:
        parts.append(create_gem("ClawGem", 0.014, (0, 0.042, 0.038), mat=m["gema"]))
    if tier >= 2:
        # Swept side wing-blades on masterwork claws.
        for sx in (-1, 1):
            parts.append(
                create_curved_claw(
                    f"SideBlade_{sx}",
                    0.13,
                    0.016,
                    0.005,
                    0.022,
                    (sx * 0.058, 0.024, 0.024),
                    (0.15, sx * 0.42, 0),
                    m["adorno"],
                    m["filo"],
                )
            )
    return finalize_and_export(f"garras_v{tier}", parts)


def verify_exports(paths):
    for p in paths:
        clear_scene()
        bpy.ops.import_scene.fbx(filepath=p)
        meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        assert len(meshes) == 1, f"{p}: expected 1 mesh, got {len(meshes)}"
        obj = meshes[0]
        tris = sum(len(poly.vertices) - 2 for poly in obj.data.polygons)
        print(f"VERIFIED {os.path.basename(p)}: tris={tris}, dims={tuple(round(v, 3) for v in obj.dimensions)}")


if __name__ == "__main__":
    exported = []
    for t in range(3):
        exported.append(build_knuckles(t))
        exported.append(build_gauntlet(t))
        exported.append(build_claws(t))
    verify_exports(exported)
    print("ALL 9 BRAWLER WEAPON FBXS GENERATED AND VERIFIED!")
