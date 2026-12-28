"""Tailor's table (MesaSastre_v0/v1.fbx), approved sketch of 2026-12-28 (docs/borradores/hud/menu_s4_mueble.jpg).

  blender -b --python herramientas/blender/mesa_sastre.py -- [preview folder]

1.8 x 0.8 m, top at 0.9 m, thread shelf at the back, rolls below. The front (where one sews) is Blender +Y, Unity -z.
Material names are BlenderPropLoader's, which binds the shared 2K maps; the threads and rolls reuse its cloths.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from props_v030 import GUILD_OUT, box, clear_scene, cyl, mat  # noqa: E402

W, D, TOP, THICK, LEG = 1.8, 0.8, 0.9, 0.06, 0.09
SHELF_Z, POST_TOP = 1.38, 1.62
WOOL = {"Linen": (0.94, 0.90, 0.82, 1), "ClothB": (0.14, 0.24, 0.52, 1), "ClothA": (0.62, 0.14, 0.14, 1), "MerchantEmerald": (0.10, 0.44, 0.26, 1),
        "Rope": (0.74, 0.62, 0.44, 1), "LedgerLeather": (0.32, 0.14, 0.10, 1), "MerchantBurgundy": (0.54, 0.12, 0.18, 1)}


def solid(name, bm, material):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(material)
    bpy.context.collection.objects.link(obj)
    return obj


def tube(name, points, radius, material, closed=False, sides=8):
    """A round bar along the points."""
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth, curve.bevel_resolution, curve.use_fill_caps = radius, max(0, sides // 4 - 1), True
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for p, co in zip(spline.points, points):
        p.co = (*co, 1)
    spline.use_cyclic_u = closed
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.update()
    mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(obj)
    out = bpy.data.objects.new(name, mesh)
    out.data.materials.clear()
    out.data.materials.append(material)
    bpy.context.collection.objects.link(out)
    return out


def ball(name, radius, loc, scale, material):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=radius)
    obj = solid(name, bm, material)
    obj.location, obj.scale = loc, scale
    return obj


def cut_cloth(material, at):
    """The sleeve pattern laid flat: a fan of cloth with a slightly wavy surface and a hanging corner over the front."""
    bm = bmesh.new()
    na, nr = 26, 14
    rows = []
    for i in range(na + 1):
        a = math.radians(35 + 95 * i / na)
        rows.append([])
        for j in range(nr + 1):
            r = 0.30 + 0.34 * j / nr
            x, y = -math.cos(a) * r, math.sin(a) * r - 0.38
            z = 0.004 + 0.005 * (1 + math.sin(9 * a + 11 * r))
            rows[-1].append(bm.verts.new((x, y, z)))
    for i in range(na):
        for j in range(nr):
            bm.faces.new((rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.z for f in bm.faces) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces, thickness=0.004)
    obj = solid("Patron", bm, material)
    obj.location = at
    return obj


def scissors(steel, handle, at, turn):
    parts = []
    ca, sa = math.cos(turn), math.sin(turn)
    def put(x, y, z):
        return (at[0] + x * ca - y * sa, at[1] + x * sa + y * ca, at[2] + z)
    for side in (-1, 1):
        lift = 0.012 + side * 0.003
        bm = bmesh.new()  # blade: a thin wedge to a point
        outline = [(-0.01, -0.010 * side), (0.03, -0.013 * side), (0.16, 0.004 * side + 0.022 * side), (0.03, 0.010 * side), (-0.01, 0.010 * side)]
        low = [bm.verts.new(put(x, y, lift - 0.0014)) for x, y in outline]
        high = [bm.verts.new(put(x, y, lift + 0.0014)) for x, y in outline]
        bm.faces.new(low[::-1]); bm.faces.new(high)
        for k in range(len(low)):
            bm.faces.new((low[k], low[(k + 1) % len(low)], high[(k + 1) % len(low)], high[k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        parts.append(solid("Hoja", bm, steel))
        parts.append(tube("Brazo", [put(-0.01, 0, lift), put(-0.05, -0.014 * side, lift), put(-0.075, -0.024 * side, lift)], 0.0045, steel))
        ring = [put(-0.10 + 0.030 * math.cos(t), -0.034 * side + 0.021 * math.sin(t), lift) for t in (k * math.tau / 18 for k in range(18))]
        parts.append(tube("Ojo", ring, 0.0055, handle, closed=True))
    parts.append(cyl("Tornillo", 0.007, 0.007, 0.012, 14, put(0.004, 0, 0.012), material=handle))
    return parts


def spool(x, z, y, cloth, wood, h=0.115):
    parts = [cyl("Carrete", 0.034, 0.034, 0.012, 18, (x, y, z + 0.006), material=wood),
             cyl("Carrete", 0.034, 0.034, 0.012, 18, (x, y, z + h - 0.006), material=wood)]
    profile = [(0.0, 0.0)] + [(0.027 + 0.0014 * (k % 2) + 0.003 * math.sin(math.pi * k / 16), 0.012 + (h - 0.024) * k / 16) for k in range(17)]
    bm = bmesh.new()
    rings = [[bm.verts.new((x + r * math.cos(a), y + r * math.sin(a), z + dz)) for a in (k * math.tau / 18 for k in range(18))] for r, dz in profile[1:]]
    for a, b in zip(rings, rings[1:]):
        for k in range(18):
            bm.faces.new((a[k], a[(k + 1) % 18], b[(k + 1) % 18], b[k]))
    parts.append(solid("Hilo", bm, cloth))
    return parts


def roll(x, z, cloth, core, radius, length=0.62):
    """A roll of cloth lying front to back: the wound edge is a spiral, and its loose end hangs a little."""
    turns, steps = 5, 24
    bm = bmesh.new()
    pts = []
    for k in range(turns * steps + 1):
        r = 0.022 + (radius - 0.022) * k / (turns * steps)
        a = k * math.tau / steps - math.pi / 2 - 0.5
        pts.append((x + r * math.cos(a), z + r * math.sin(a)))
    end = pts[-1]
    pts += [(end[0] + 0.015, end[1] - 0.003), (end[0] + 0.045, max(end[1] - 0.012, z - radius + 0.002))]
    front, back = [bm.verts.new((px, length / 2, pz)) for px, pz in pts], [bm.verts.new((px, -length / 2, pz)) for px, pz in pts]
    for k in range(len(pts) - 1):
        bm.faces.new((front[k], front[k + 1], back[k + 1], back[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces, thickness=0.006)
    return [solid("Rollo", bm, cloth), cyl("Alma", 0.018, 0.018, length + 0.05, 14, (x, 0, z), rot=(math.pi / 2, 0, 0), material=core)]


def export(name, parts):
    """As props_v030.export_model, with flat faces kept flat: rounded only over edges softer than 40 degrees."""
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.cube_project(cube_size=1.0)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40), keep_sharp_edges=False)
    weighted = obj.modifiers.new("n", "WEIGHTED_NORMAL")
    weighted.keep_sharp, weighted.weight = True, 100
    bpy.ops.object.modifier_apply(modifier=weighted.name)
    bpy.ops.export_scene.fbx(filepath=os.path.join(GUILD_OUT, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, add_leaf_bones=False, mesh_smooth_type="OFF")
    print(f"EXPORTED {name}.fbx  tris={sum(len(p.vertices) - 2 for p in obj.data.polygons)}  mats={[m.name for m in obj.data.materials]}")


def build(variant):
    clear_scene()
    wood = mat("OakPanel" if variant == 0 else "GuildNobleWood", (0.62, 0.42, 0.26, 1), 0, 0.6)
    dark = mat("OakDark" if variant == 0 else "GuildNobleDark", (0.36, 0.22, 0.14, 1), 0, 0.6)
    brass = mat("BrassA", (0.9, 0.7, 0.28, 1), 0.9, 0.3)
    steel = mat("SilverIngot", (0.86, 0.88, 0.92, 1), 0.94, 0.2)
    cloth = {n: mat(n, c, 0, 0.9) for n, c in WOOL.items()}
    parts = []

    # Top: three boards with bevelled joints, breadboard ends.
    for k in range(3):
        parts.append(box("Tabla", (W - 0.16, D / 3 - 0.003, THICK), (0, (k - 1) * D / 3, TOP - THICK / 2), bevel=0.006, material=wood))
    for sx in (-1, 1):
        parts.append(box("Testero", (0.08, D, THICK + 0.004), (sx * (W / 2 - 0.04), 0, TOP - THICK / 2), bevel=0.008, material=dark))
    # Legs, aprons and the lower shelf of slats.
    lx, ly = W / 2 - 0.12, D / 2 - 0.09
    under = TOP - THICK
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(box("Pata", (LEG, LEG, under), (sx * lx, sy * ly, under / 2), bevel=0.012, material=dark))
            parts.append(box("Zapata", (LEG + 0.02, LEG + 0.02, 0.05), (sx * lx, sy * ly, 0.025), bevel=0.01, material=dark))
        parts.append(box("Faldon", (0.028, 2 * ly - LEG, 0.12), (sx * lx, 0, under - 0.06), bevel=0.005, material=wood))
        parts.append(box("Travesano", (0.05, 2 * ly - LEG, 0.05), (sx * lx, 0, 0.21), bevel=0.008, material=dark))
    parts.append(box("Faldon", (2 * lx - LEG, 0.028, 0.12), (0, -ly, under - 0.06), bevel=0.005, material=wood))
    parts.append(box("Faldon", (2 * lx - LEG, 0.028, 0.12), (0, ly, under - 0.06), bevel=0.005, material=wood))
    for k in range(5):
        parts.append(box("Liston", (2 * lx + 0.04, 0.10, 0.022), (0, (k - 2) * 0.125, 0.246), bevel=0.004, material=wood))
    # Drawer on the front apron, with a turned brass knob.
    dx = 0.42 * (1 if variant == 0 else -1)
    parts.append(box("Cajon", (0.46, 0.03, 0.15), (dx, ly + 0.026, under - 0.085), bevel=0.008, material=wood))
    parts.append(box("CajonCuerpo", (0.42, 0.4, 0.13), (dx, ly - 0.17, under - 0.085), bevel=0.003, material=dark))
    parts.append(cyl("Tirador", 0.010, 0.010, 0.03, 14, (dx, ly + 0.055, under - 0.085), rot=(math.pi / 2, 0, 0), material=brass))
    parts.append(ball("Tirador", 0.018, (dx, ly + 0.075, under - 0.085), (1, 0.75, 1), brass))
    # Back frame with the thread shelf.
    by = -D / 2 + 0.035
    for sx in (-1, 1):
        parts.append(box("Poste", (0.055, 0.055, POST_TOP - TOP), (sx * (W / 2 - 0.05), by, (POST_TOP + TOP) / 2), bevel=0.008, material=dark))
        parts.append(ball("Remate", 0.032, (sx * (W / 2 - 0.05), by, POST_TOP + 0.022), (1, 1, 1), dark))
        parts.append(box("Mensula", (0.03, 0.12, 0.03), (sx * (W / 2 - 0.05), by + 0.06, SHELF_Z - 0.03), rot=(0.5, 0, 0), bevel=0.004, material=dark))
    parts.append(box("Cornisa", (W, 0.075, 0.045), (0, by, POST_TOP - 0.02), bevel=0.01, material=dark))
    parts.append(box("Repisa", (W - 0.10, 0.15, 0.024), (0, by + 0.045, SHELF_Z), bevel=0.005, material=wood))
    parts.append(box("Baranda", (W - 0.10, 0.012, 0.03), (0, by + 0.115, SHELF_Z + 0.022), bevel=0.003, material=dark))
    names = list(WOOL)
    for k in range(12):
        parts += spool(-0.74 + k * 0.1345, SHELF_Z + 0.012, by + 0.045, cloth[names[(k * 3 + variant) % len(names)]], wood, 0.105 + 0.02 * (k % 3 == 0))
    # A measuring tape over the shelf's rail, hanging on both sides at different lengths.
    tx = -0.42 if variant == 0 else 0.5
    parts.append(box("Cinta", (0.022, 0.0025, 0.30), (tx, by + 0.128, SHELF_Z - 0.11), bevel=0, material=cloth["Rope"]))
    parts.append(box("Cinta", (0.022, 0.03, 0.0025), (tx, by + 0.114, SHELF_Z + 0.039), bevel=0, material=cloth["Rope"]))

    # On the top: the cut piece, scissors, pincushion, folded cloth and chalk.
    main, second = ("Linen", "ClothB") if variant == 0 else ("ClothA", "Linen")
    parts.append(cut_cloth(cloth[main], (-0.30, 0.02, TOP)))
    parts += scissors(steel, brass, (0.32, 0.10, TOP), math.radians(152))
    cx, cy = 0.66, 0.17
    parts.append(cyl("Acerico", 0.050, 0.056, 0.022, 20, (cx, cy, TOP + 0.011), rot=(math.pi, 0, 0), material=wood))
    parts.append(ball("Acerico", 0.052, (cx, cy, TOP + 0.03), (1, 1, 0.72), cloth["ClothA"]))
    for k in range(7):
        a, tilt = k * 2.4, 0.25 + 0.07 * (k % 4)
        d = Vector((math.cos(a) * math.sin(tilt), math.sin(a) * math.sin(tilt), math.cos(tilt)))
        base = Vector((cx, cy, TOP + 0.032)) + d * 0.03
        parts.append(tube("Alfiler", [base, base + d * 0.05], 0.0011, steel, sides=4))
        parts.append(ball("Alfiler", 0.0045, base + d * 0.052, (1, 1, 1), cloth[names[k % len(names)]]))
    for k, n in enumerate((second, "MerchantEmerald", "Rope")):
        parts.append(box("Doblada", (0.30 - 0.012 * k, 0.22 - 0.01 * k, 0.034), (0.62 + 0.006 * k, -0.17, TOP + 0.017 + 0.035 * k), rot=(0, 0, 0.05 - 0.04 * k), bevel=0.013, segs=3, material=cloth[n]))
    # Rolls on the lower shelf.
    x = -0.66
    for k, r in enumerate((0.085, 0.07, 0.09, 0.075)):
        n = ("Linen", "ClothB", "ClothA", "MerchantEmerald")[(k + 2 * variant) % 4]
        parts += roll(x + r, 0.257 + r + 0.004, cloth[n], wood, r)
        x += 2 * r + 0.055
    for sx in (-1, 1):  # an open crate with the yarn
        parts.append(box("Cesto", (0.016, 0.34, 0.17), (0.52 + sx * 0.142, 0.02, 0.344), bevel=0.004, material=wood))
        for k in (-1, 0, 1):
            parts.append(box("Cesto", (0.30, 0.014, 0.048), (0.52, 0.02 + sx * 0.163, 0.344 + k * 0.058), bevel=0.004, material=dark))
    parts.append(box("Cesto", (0.28, 0.32, 0.014), (0.52, 0.02, 0.266), bevel=0.003, material=wood))
    parts.append(ball("Ovillo", 0.085, (0.46, 0.07, 0.40), (1, 1, 1), cloth["Rope"]))
    parts.append(ball("Ovillo", 0.075, (0.585, -0.04, 0.39), (1, 1, 1), cloth["MerchantBurgundy"]))
    export(f"MesaSastre_v{variant}", parts)


def preview(folder, name):
    """Quick look at the exported mesh: front, three quarters and the back."""
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1100, 800
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.55, 0.62, 1)
    scene.world = world
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
    sun.data.energy, sun.rotation_euler = 3, (math.radians(-40), math.radians(20), 0)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(sun)
    scene.collection.objects.link(cam)
    scene.camera = cam
    for tag, pos in {"frente": (0, 3.6, 1.5), "lado": (-2.1, 2.3, 2.1), "cerca": (0.7, 1.3, 1.6)}.items():
        cam.location = pos
        cam.rotation_euler = (Vector((0.1 if tag == "cerca" else 0, 0, 0.95 if tag == "cerca" else 0.8)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(folder, f"{name}_{tag}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    extra = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for v in (0, 1):
        build(v)
        if extra:
            preview(extra[0], f"mesa_v{v}")
