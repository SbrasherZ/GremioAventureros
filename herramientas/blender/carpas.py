"""Players' tents for the town (FALLOS 2026-12-07 #20: the code-built ones were flat boards of plain colour).

Four shapes, three seeds (variants) each, so no two neighbours look alike: campana (bell), conica (tipi on crossed poles),
piramide (square, centre pole) and pared (wall tent with a porch awning). Each variant is one mesh, base centred at the
origin, door towards Blender -Y. Canvas is burlap (Poly Haven hessian_230 2K, the game's "Lona" set); Unity rebuilds the materials by name and
tints canvas ("lona") and trim ("lona_ribete") per owner. Wood ("madera_media") and rope ("cuerda") keep their colour.
Unity adds the per-owner extras (pennant, bedroll, fire, lantern, name sign).

    blender --background --factory-startup --python carpas.py -- campana          (one shape, its three seeds; tiles)
    blender --background --factory-startup --python carpas.py -- todas export     (every shape, also the FBX)
    python carpas.py hoja campana                                                  (the sheet from the tiles, no Blender)

Out: salida/Carpas/carpa_<shape>_s<n>.fbx and _<view>.png tiles; sheets in docs/galeria/carpas/.
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(DIR, "salida", "Carpas")
TEX = os.path.join(DIR, "descargas", "polyhaven")
GALLERY = os.path.join(DIR, "..", "..", "docs", "galeria", "carpas")
VIEWS = ("tres_cuartos", "espalda")
SEEDS = 3

if __name__ == "__main__" and "hoja" in sys.argv[1:]:
    from PIL import Image  # system Python: the sheet from the rendered tiles, one row per seed
    shape = sys.argv[sys.argv.index("hoja") + 1] if len(sys.argv) > sys.argv.index("hoja") + 1 else "campana"
    rows = [[Image.open(os.path.join(OUT, f"carpa_{shape}_s{s}_{v}.png")) for v in VIEWS] for s in range(SEEDS)]
    w, h = rows[0][0].size
    sheet = Image.new("RGB", (w * len(VIEWS), h * SEEDS))
    for r, row in enumerate(rows):
        for c, t in enumerate(row):
            sheet.paste(t, (c * w, r * h))
    os.makedirs(GALLERY, exist_ok=True)
    sheet.save(os.path.join(GALLERY, f"carpa_{shape}.png"))
    sys.exit(0)

sys.path.insert(0, DIR)
import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import comun  # noqa: E402

TEX_METRES = 2.0          # metres per UV unit: Unity's PbrSets.UvMetres, so the canvas shows at its scanned size
CANVAS_REPEAT = 0.6       # m, one repeat of hessian_230 (PbrSets "Lona"): the preview shows it as Unity will
CANVAS_THICK = 0.012      # m, the canvas shell (gives the door a real edge)
TRIM_THICK = 0.004        # m, tapes, valance, patches: solid so no face is culled from behind in Unity
TRIM_OUT = 0.007          # m the trim sits off the canvas

# preview tints per seed (Unity picks its own per owner from the same kind of palette)
PREVIEW_TINTS = [((0.86, 0.82, 0.70), (0.55, 0.30, 0.22)), ((0.44, 0.50, 0.62), (0.92, 0.90, 0.84)),
                 ((0.68, 0.38, 0.28), (0.82, 0.62, 0.22))]


# ------------------------------------------------------------------ materials

def canvas_material(name, tint):
    """Burlap scan as albedo (multiplied by a light tint), its normal and roughness."""
    mat = bpy.data.materials.new(name)
    if not mat.node_tree:
        mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    uv = nt.nodes.new("ShaderNodeTexCoord")
    scale = nt.nodes.new("ShaderNodeMapping")
    scale.inputs["Scale"].default_value = (TEX_METRES / CANVAS_REPEAT,) * 3
    nt.links.new(uv.outputs["UV"], scale.inputs["Vector"])

    def image(file, colour):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(TEX, file), check_existing=True)
        t.image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        nt.links.new(scale.outputs["Vector"], t.inputs["Vector"])
        return t

    alb = image("hessian_230_albedo_2k.jpg", True)
    grey = nt.nodes.new("ShaderNodeRGBToBW")  # Unity's packed base is grey: the tint alone gives the colour
    nt.links.new(alb.outputs["Color"], grey.inputs["Color"])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    nt.links.new(grey.outputs["Val"], mix.inputs[6])
    mix.inputs[7].default_value = tuple(comun.srgb_to_linear(c) for c in tint) + (1.0,)
    nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    rough = image("hessian_230_rough_2k.jpg", False)
    nt.links.new(rough.outputs["Color"], bsdf.inputs["Roughness"])
    nor = image("hessian_230_nor_gl_2k.jpg", False)
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nmap.inputs["Strength"].default_value = 1.2
    nt.links.new(nor.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    mat.diffuse_color = tuple(comun.srgb_to_linear(c) for c in tint) + (1.0,)
    return mat


MATS = ["lona", "lona_ribete", "madera_media", "cuerda"]


def materials(seed):
    canvas, trim = PREVIEW_TINTS[seed % len(PREVIEW_TINTS)]
    return [canvas_material("lona", canvas), canvas_material("lona_ribete", trim),
            comun.material("madera_media"), comun.material("cuerda")]


def plain_materials(obj):
    """Untextured materials of the same names for the FBX: Unity rebuilds them by name, and a texture would rename them."""
    for i, slot in enumerate(obj.material_slots):
        old = slot.material
        if old and old.node_tree and any(n.type == "TEX_IMAGE" for n in old.node_tree.nodes):
            name = old.name
            old.name = name + "_vista"
            plain = bpy.data.materials.new(name)
            plain.diffuse_color = old.diffuse_color
            obj.data.materials[i] = plain


# ------------------------------------------------------------------ building blocks

def surface(bm, rings, mat, uv_layer, closed=True):
    """Faces between rings of vertices (each ring the same length); UVs by arc length, in metres / TEX_METRES."""
    vs = [[bm.verts.new(p) for p in ring] for ring in rings]
    n = len(rings[0])
    us = [[0.0] * n for _ in rings]
    vv = [[0.0] * n for _ in rings]
    for r, ring in enumerate(rings):
        for i in range(1, n):
            us[r][i] = us[r][i - 1] + (ring[i] - ring[i - 1]).length
        if r:
            for i in range(n):
                vv[r][i] = vv[r - 1][i] + (ring[i] - rings[r - 1][i]).length
    faces = []
    for r in range(len(rings) - 1):
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            f = bm.faces.new((vs[r][i], vs[r][j], vs[r + 1][j], vs[r + 1][i]))
            f.material_index = mat
            f.smooth = True
            uj = us[r][j] if j else us[r][n - 1] + (rings[r][0] - rings[r][n - 1]).length
            ujn = us[r + 1][j] if j else us[r + 1][n - 1] + (rings[r + 1][0] - rings[r + 1][n - 1]).length
            for loop, (u, v) in zip(f.loops, ((us[r][i], vv[r][i]), (uj, vv[r][j]), (ujn, vv[r + 1][j]), (us[r + 1][i], vv[r + 1][i]))):
                loop[uv_layer].uv = (u / TEX_METRES, v / TEX_METRES)
            faces.append(f)
    return faces


def tube(bm, pts, radii, mat, uv_layer, sides=8):
    """A closed tube along a polyline, its radius per point."""
    rings = []
    for i, c in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        side = d.orthogonal().normalized()
        up = d.cross(side)
        rings.append([c + (side * math.cos(t) + up * math.sin(t)) * radii[i] for t in (2 * math.pi * k / sides for k in range(sides))])
    return surface(bm, [[pts[0]] * sides] + rings + [[pts[-1]] * sides], mat, uv_layer)


def rod(bm, a, b, radius, mat, uv_layer, sides=6):
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    side = d.orthogonal().normalized()
    up = d.cross(side)
    ring = lambda c: [c + (side * math.cos(t) + up * math.sin(t)) * radius for t in (2 * math.pi * k / sides for k in range(sides))]
    # end rings collapse to a point: closed ends without n-gons
    return surface(bm, [[a] * sides, ring(a), ring(b), [b] * sides], mat, uv_layer)


def guy(bm, uv, top, stake, out):
    """A guy rope with its wooden runner and a stake leaning out."""
    rod(bm, top, stake, 0.007, 3, uv, sides=4)
    runner = top.lerp(stake, 0.82)
    d = (stake - top).normalized()
    rod(bm, runner - d * 0.05, runner + d * 0.05, 0.018, 2, uv, sides=4)
    peg(bm, uv, stake, out)


def peg(bm, uv, at, out, radius=0.018):
    rod(bm, at + out * 0.04 + Vector((0, 0, 0.1)), at - out * 0.03 + Vector((0, 0, -0.14)), radius, 2, uv, sides=6)


def cut_door(bm, faces_of, half0, top, mode):
    """Cuts the door's slanted edges (and the middle, for a half-open door) into the canvas, then deletes the opening.
    The open half of a 'media' door is +X."""
    planes = [(Vector((sx * half0, 0, 0)), Vector((sx, 0, half0 / top)).normalized()) for sx in (-1, 1)]
    if mode == "media":
        planes.append((Vector((0, 0, 0)), Vector((1, 0, 0))))
    for co, no in planes:
        front = faces_of()
        bmesh.ops.bisect_plane(bm, geom=front + list({e for f in front for e in f.edges}) + list({v for f in front for v in f.verts}),
                               plane_co=co, plane_no=no)

    def in_door(c):
        return abs(c.x) < half0 * max(0.0, 1 - c.z / top) - 1e-4 and (mode != "media" or c.x > 0)
    return in_door


def door_flaps(bm, uv, half0, top, mode, y_at):
    """The flaps rolled up along each open edge of the door, thinner towards the top, two ties each; a half-open door
    shows its closed half's edge as a tape with toggles instead."""
    for sx in ((1,) if mode == "media" else (-1, 1)):
        pts, radii = [], []
        for k in range(13):
            z = 0.04 + (top - 0.1) * k / 12
            x = sx * (half0 * (1 - z / top) + 0.035)
            pts.append(Vector((x, y_at(x, z) - 0.045, z)))
            radii.append(0.05 * (1 - 0.6 * k / 12))
        tube(bm, pts, radii, 0, uv)
        for k in (3, 8):
            c, d = pts[k], (pts[k + 1] - pts[k - 1]).normalized()
            tube(bm, [c - d * 0.012, c + d * 0.012], [radii[k] + 0.008] * 2, 1, uv, sides=10)
    if mode == "media":
        pts = [Vector((0.0, y_at(0.0, z) - 0.01, z)) for z in (0.02 + (top - 0.04) * k / 8 for k in range(9))]
        tube(bm, pts, [0.012] * len(pts), 1, uv, sides=6)
        for k in (2, 4, 6):
            rod(bm, pts[k] + Vector((-0.04, -0.012, 0)), pts[k] + Vector((0.04, -0.012, 0)), 0.01, 2, uv, sides=5)


def finish(bm, name, seed):
    """Solid canvas and trim, outward normals everywhere (Unity culls back faces), welded, into an object."""
    sheets = [f for f in bm.faces if f.material_index in (0, 1) and f[bm.faces.layers.int["hoja"]] == 1]
    for f in sheets:
        if f.material_index == 1:
            f.smooth = False  # one row of faces across a thin strip: smooth shading rounded it into a tube
    for mat, thick in ((0, CANVAS_THICK), (1, TRIM_THICK)):
        part = [f for f in sheets if f.material_index == mat]
        if part:
            bmesh.ops.solidify(bm, geom=part, thickness=thick)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)  # the rods' and floor's collapsed rings
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    for m in materials(seed):
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def new_bm():
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    bm.faces.layers.int.new("hoja")  # 1: a sheet (canvas, trim) to be given thickness
    return bm, uv


def mark_sheet(bm, faces):
    layer = bm.faces.layers.int["hoja"]
    for f in faces:
        f[layer] = 1
    return faces


def offset_grid(grid, out):
    """Each point pushed out by out(point): a patch or band floating just off the canvas."""
    return [[q + out(q) for q in row] for row in grid]


# ------------------------------------------------------------------ round and square tents on poles

RADIAL = dict(
    footprint="redonda",  # or "cuadrada": the radius is then the half side, a face towards the door
    radius=1.55,          # m at the hem
    wall=0.78,            # m, wall height to the eave (0: the roof starts at the ground)
    eave=1.48,            # m, radius at the eave
    peak=2.7,             # m, the roof's apex
    roof_curve=1.15,      # >1: the roof bellies out a little
    panels=10,            # seams round the roof; a guy rope and a stake on each
    seam_offset=0.0,      # rad, where the first seam is (0: on the door's line)
    roof_sag=0.075,       # m the canvas sags in between two seams, mid-roof
    wall_sag=0.03,        # m the wall bows in between two stakes
    hem_flare=0.05,       # m the hem is pulled out at each stake
    door_width=0.95,      # m at the ground; the door closes at door_top
    door_top=1.7,
    door="abierta",       # or "media": one flap rolled, the other left down
    valance=0.13,         # m the trim band hangs under the eave (0: none)
    valance_style="feston",  # or "recto"
    band=False,           # a trim band round the foot
    patches=0,            # sewn-on trim patches
    guys=True,
    guy_out=1.05,         # m beyond the hem where each guy rope is staked
    guy_height=0.45,      # of the peak, where a wall-less tent's guy ropes tie on
    poles="centro",       # or "varas": a tipi's poles crossing out of the top
)


def radial(p, name, seed):
    p = dict(RADIAL, **p)
    rng = random.Random(seed * 7919 + len(name))
    bm, uv = new_bm()
    n = p["panels"] * 12
    angles = [2 * math.pi * i / n for i in range(n)]
    square = p["footprint"] == "cuadrada"
    half0, top = p["door_width"] / 2, p["door_top"]
    door_ang = math.atan2(half0, p["radius"]) + 0.04

    def foot(t):
        return 1.0 / max(abs(math.cos(t)), abs(math.sin(t))) if square else 1.0

    def phase(t):  # 0 at a seam, 1 mid-panel
        return math.sin(math.pi * (((t - p["seam_offset"]) * p["panels"] / (2 * math.pi)) % 1.0)) ** 2

    def calm(t):  # no sag across the door, so the rolled flaps lie on the canvas
        a = abs((t + math.pi) % (2 * math.pi) - math.pi)
        x = min(1.0, max(0.0, (a - door_ang) / 0.25))
        return x * x * (3 - 2 * x)

    def at(r, t, z):
        return Vector((r * foot(t) * math.sin(t), -r * foot(t) * math.cos(t), z))

    has_wall = p["wall"] > 0.01
    wall_rings, roof_rings = (8 if has_wall else 0), 18
    rings = []
    for k in range(wall_rings + 1):
        s = k / wall_rings if wall_rings else 0.0
        z = s * p["wall"]
        ring = []
        for t in angles:
            r = p["radius"] + ((p["eave"] - p["radius"]) * s if has_wall else 0.0)
            r -= p["wall_sag"] * phase(t) * math.sin(math.pi * s) * calm(t)
            r += p["hem_flare"] * (1 - phase(t)) * (1 - s) ** 3
            ring.append(at(r, t, z))
        rings.append(ring)
    eave_r = p["eave"] if has_wall else p["radius"]

    def roof_r(s):
        return eave_r * (1 - s) + 0.05 * s

    def roof_z(s):
        return p["wall"] + (p["peak"] - p["wall"]) * (1 - (1 - s) ** p["roof_curve"])

    for k in range(1, roof_rings + 1):
        s = k / roof_rings
        ring = []
        for t in angles:
            sag = p["roof_sag"] * phase(t) * math.sin(math.pi * min(1.0, s * 1.1)) ** 0.8 * calm(t)
            ring.append(at(roof_r(s) - sag * 0.6, t, roof_z(s) - sag * 0.8))
        rings.append(ring)
    mark_sheet(bm, surface(bm, rings, 0, uv))

    in_door = cut_door(bm, lambda: [f for f in bm.faces if f.material_index == 0 and f.calc_center_median().y < 0],
                       half0, top, p["door"])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 0 and f.calc_center_median().y < 0
                               and in_door(f.calc_center_median())], context="FACES")

    def outward(q, d=TRIM_OUT):
        h = Vector((q.x, q.y, 0))
        return (h.normalized() if h.length > 1e-6 else Vector((0, 0, 1))) * d + Vector((0, 0, d * 0.5))

    def seam_index(i):
        return round((p["seam_offset"] + 2 * math.pi * i / p["panels"]) / (2 * math.pi) * n) % n

    # seam tapes over the roof
    for i in range(p["panels"]):
        idx = seam_index(i)
        t = angles[idx]
        pts = [rings[k][idx] for k in range(wall_rings, len(rings) - 1)]
        side = Vector((math.cos(t), math.sin(t), 0)) * 0.022
        tape = [[q - side + outward(q, 0.006) for q in pts], [q + side + outward(q, 0.006) for q in pts]]
        mark_sheet(bm, surface(bm, [list(x) for x in zip(*tape)], 1, uv, closed=False))
    # valance under the eave
    if has_wall and p["valance"] > 0:
        val_top = [q + outward(q, 0.02) for q in rings[wall_rings]]
        val_bot = []
        for t, q in zip(angles, val_top):
            w = math.cos(math.pi * (((t - p["seam_offset"]) * p["panels"] / (2 * math.pi)) % 1.0) * 2) ** 2
            drop = p["valance"] * ((0.65 + 0.35 * w) if p["valance_style"] == "feston" else 0.8)
            val_bot.append(q + Vector((0, 0, -drop)) + outward(q, 0.015))
        mark_sheet(bm, surface(bm, [val_top, val_bot], 1, uv))
    # a band round the foot
    if p["band"]:
        k0, k1 = (2, 3) if has_wall else (1, 2)
        mark_sheet(bm, surface(bm, offset_grid([rings[k0], rings[k1]], outward), 1, uv))
    # patches sewn on here and there (never over the door)
    per = n // p["panels"]
    for _ in range(p["patches"]):
        for _try in range(20):
            i0 = rng.randrange(n)
            k0 = rng.randrange(1, max(2, len(rings) - 8))
            centre = rings[k0][(i0 + 2) % n]
            if centre.y > -0.3 or abs(centre.x) > half0 + 0.4:
                break
        width = rng.choice((3, 4, per // 2))
        grid = [[rings[k][(i0 + j) % n] for j in range(width)] for k in range(k0, k0 + rng.choice((2, 3)))]
        mark_sheet(bm, surface(bm, offset_grid(grid, lambda q: outward(q, TRIM_OUT * 0.8)), 1, uv, closed=False))
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 1 and f.calc_center_median().y < 0
                               and in_door(f.calc_center_median())], context="FACES")

    # the rolled flaps lie on the canvas at the door's line (no sag there)
    def radius_at(z):
        if z <= p["wall"]:
            return p["radius"] + (p["eave"] - p["radius"]) * z / p["wall"]
        u = (z - p["wall"]) / (p["peak"] - p["wall"])
        s = 1 - (1 - u) ** (1 / p["roof_curve"])
        return roof_r(s)

    def y_at(x, z):
        r = radius_at(z)
        return -r if square else -math.sqrt(max(0.0, r * r - x * x))
    door_flaps(bm, uv, half0, top, p["door"], y_at)

    # poles: a centre pole with its cap, or a tipi's poles crossing out of the top
    if p["poles"] == "centro":
        rod(bm, (0, 0, 0), (0, 0, p["peak"] + 0.24), 0.035, 2, uv, sides=8)
        rod(bm, (0, 0, p["peak"] + 0.02), (0, 0, p["peak"] + 0.06), 0.06, 1, uv, sides=10)
    else:
        apex = Vector((0, 0, p["peak"] - 0.05))
        for i in range(p["panels"]):
            t = angles[seam_index(i)]
            foot_pt = at(p["radius"] * 0.9, t, 0.0)
            d = (apex - foot_pt).normalized()
            rod(bm, foot_pt, apex + d * rng.uniform(0.45, 0.7), 0.028, 2, uv, sides=6)
        # the lashing where they cross
        tube(bm, [apex + Vector((0, 0, -0.05)), apex + Vector((0, 0, 0.08))], [0.09, 0.08], 3, uv, sides=10)

    floor = [at(p["radius"] - 0.05, t, 0.006) for t in angles]
    mark_sheet(bm, surface(bm, [floor, [Vector((0, 0, 0.006))] * n], 1, uv))

    # guy ropes from each seam to a stake leaning out, and a peg in the hem at each seam
    guy_k = wall_rings if has_wall else min(range(len(rings)), key=lambda k: abs(rings[k][0].z - p["guy_height"] * p["peak"]))
    for i in range(p["panels"]):
        idx = seam_index(i)
        t = angles[idx]
        out = Vector((math.sin(t), -math.cos(t), 0))
        hem = rings[0][idx]
        peg(bm, uv, hem + out * 0.12 + Vector((0, 0, 0.05)), out, radius=0.012)
        if not p["guys"] or out.y < -0.9:  # no rope across the way in
            continue
        guy(bm, uv, rings[guy_k][idx] + outward(rings[guy_k][idx], 0.02), Vector((hem.x, hem.y, 0)) + out * p["guy_out"] + Vector((0, 0, 0.06)), out)

    return finish(bm, name, seed)


# ------------------------------------------------------------------ the wall tent

PARED = dict(
    width=2.3,          # m across (x)
    length=2.5,         # m front to back (y)
    wall=1.0,           # m, the side walls
    ridge=2.15,         # m
    overhang=0.14,      # m the roof reaches past the walls
    awning=1.0,         # m the roof runs on past the front as a porch (0: none)
    awning_drop=0.22,   # m it falls over that length
    roof_sag=0.05,
    wall_sag=0.025,
    door_width=1.0,
    door_top=1.75,
    door="abierta",
    valance=0.12,
    valance_style="feston",
    band=False,
    patches=0,
    guy_out=0.85,
)


def pared(p, name, seed):
    p = dict(PARED, **p)
    rng = random.Random(seed * 104729 + 3)
    bm, uv = new_bm()
    hw, hl = p["width"] / 2, p["length"] / 2
    edge = hw + p["overhang"]
    z_edge = p["wall"] - 0.08
    half0, top = p["door_width"] / 2, p["door_top"]

    def frame_sag(y):  # 0 at the end frames and the middle one, 1 halfway between
        return math.sin(math.pi * ((y + hl) / hl % 1.0)) ** 2 if -hl <= y <= hl else 0.0

    def roof_z(x, y):
        u = min(1.0, abs(x) / edge)
        z = p["ridge"] - (p["ridge"] - z_edge) * u
        z -= p["roof_sag"] * frame_sag(y) * math.sin(math.pi * u)
        if y < -hl and p["awning"] > 0:  # the porch falls away and sags between its two poles
            a = (-hl - y) / p["awning"]
            z -= p["awning_drop"] * a + 0.05 * math.sin(math.pi * a) * math.sin(math.pi * u)
        return z

    # roof: rings along y (back to the porch's front), each across x
    front = -hl - (p["awning"] if p["awning"] > 0 else 0.1)
    ys = [hl + 0.1 + (front - hl - 0.1) * k / 22 for k in range(23)]
    xs = [-edge + 2 * edge * i / 24 for i in range(25)]
    roof = [[Vector((x, y, roof_z(x, y))) for x in xs] for y in ys]
    mark_sheet(bm, surface(bm, roof, 0, uv, closed=False))

    # side walls up under the roof, bowing in a little between frames
    for sx in (-1, 1):
        rings = []
        for k in range(13):
            y = hl - 2 * hl * k / 12
            col = []
            for j in range(7):
                zt = roof_z(hw, y) - 0.03
                z = zt * j / 6
                col.append(Vector((sx * (hw - p["wall_sag"] * frame_sag(y) * math.sin(math.pi * z / zt)), y, z)))
            rings.append(col)
        mark_sheet(bm, surface(bm, rings, 0, uv, closed=False))

    # gables: rings from the outline in to the middle, planar UVs
    def gable(y):
        zt = roof_z(hw, y) - 0.03
        outline = [(-hw, 0.0), (-hw, zt), (0.0, roof_z(0, y) - 0.04), (hw, zt), (hw, 0.0)]
        pts = []
        for (x0, z0), (x1, z1) in zip(outline, outline[1:] + outline[:1]):
            seg = max(1, round(math.hypot(x1 - x0, z1 - z0) / 0.12))
            pts += [Vector((x0 + (x1 - x0) * i / seg, y, z0 + (z1 - z0) * i / seg)) for i in range(seg)]
        c = sum(pts, Vector()) / len(pts)
        faces = surface(bm, [[q.lerp(c, k / 7) for q in pts] for k in range(8)], 0, uv)
        layer = uv
        for f in faces:
            for loop in f.loops:
                loop[layer].uv = (loop.vert.co.x / TEX_METRES, loop.vert.co.z / TEX_METRES)
        return mark_sheet(bm, faces)
    gable(hl)
    gable(-hl)
    in_door = cut_door(bm, lambda: [f for f in bm.faces if f.material_index == 0 and abs(f.calc_center_median().y + hl) < 0.01],
                       half0, top, p["door"])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 0 and abs(f.calc_center_median().y + hl) < 0.01
                               and in_door(f.calc_center_median())], context="FACES")

    def roof_out(q, d=TRIM_OUT):
        return Vector((math.copysign((p["ridge"] - z_edge) / edge, q.x), 0, 1)).normalized() * d

    # trim: a tape along the ridge, the valance under both eaves, a band, patches
    mark_sheet(bm, surface(bm, [[Vector((x, y, roof_z(x, y) + 0.008)) for x in (-0.04, 0.0, 0.04)] for y in ys], 1, uv, closed=False))
    if p["valance"] > 0:
        for sx in (-1, 1):
            vt, vb = [], []
            for y in ys:
                q = Vector((sx * (edge + 0.01), y, roof_z(sx * edge, y)))
                w = math.cos(math.pi * ((y - hl) / 0.36 % 1.0)) ** 2
                drop = p["valance"] * ((0.65 + 0.35 * w) if p["valance_style"] == "feston" else 0.8)
                vt.append(q)
                vb.append(q + Vector((sx * 0.012, 0, -drop)))
            mark_sheet(bm, surface(bm, [list(x) for x in zip(vt, vb)], 1, uv, closed=False))
    if p["band"]:
        for sx in (-1, 1):
            mark_sheet(bm, surface(bm, [[Vector((sx * (hw + TRIM_OUT), y, z)) for z in (0.18, 0.3)]
                                        for y in (hl - 2 * hl * k / 12 for k in range(13))], 1, uv, closed=False))
    for _ in range(p["patches"]):
        j0, i0 = rng.randrange(2, 14), rng.choice((rng.randrange(2, 9), rng.randrange(15, 21)))
        grid = [[roof[j][i] for i in range(i0, i0 + rng.choice((2, 3)))] for j in range(j0, j0 + rng.choice((2, 3)))]
        mark_sheet(bm, surface(bm, offset_grid(grid, roof_out), 1, uv, closed=False))

    door_flaps(bm, uv, half0, top, p["door"], lambda x, z: -hl)

    # frame: an upright at the back, an A over the door (its legs clear the opening), the ridge pole
    rod(bm, (0, hl - 0.04, 0), (0, hl - 0.04, p["ridge"] + 0.22), 0.035, 2, uv, sides=8)
    apex = Vector((0, -hl + 0.04, p["ridge"] - 0.06))
    for sx in (-1, 1):
        foot_pt = Vector((sx * hw * 0.68, -hl + 0.04, 0))
        rod(bm, foot_pt, apex + (apex - foot_pt).normalized() * 0.12, 0.03, 2, uv, sides=7)
    rod(bm, (0, hl - 0.04, p["ridge"] - 0.06), (0, -hl + 0.04, p["ridge"] - 0.06), 0.03, 2, uv, sides=7)
    floor = [[Vector((x, y, 0.006)) for x in (-hw + 0.04, hw - 0.04)] for y in (hl - 0.04, -hl + 0.04)]
    mark_sheet(bm, surface(bm, floor, 1, uv, closed=False))

    # the porch on two poles, each guyed forward and out
    if p["awning"] > 0:
        for sx in (-1, 1):
            x, y = sx * (edge - 0.06), front + 0.06
            z = roof_z(x, y)
            rod(bm, (x, y, 0), (x, y, z + 0.16), 0.028, 2, uv, sides=7)
            out = Vector((sx * 0.6, -0.8, 0)).normalized()
            guy(bm, uv, Vector((x, y, z + 0.1)), Vector((x, y, 0.06)) + out * 0.75, out)
    # side guys from the eaves at each frame, one at the back
    for sx in (-1, 1):
        for y in (hl - 0.1, 0.0, -hl + 0.1):
            out = Vector((sx, 0, 0))
            guy(bm, uv, Vector((sx * edge, y, roof_z(sx * edge, y) - 0.01)), Vector((sx * (edge + p["guy_out"]), y, 0.06)), out)
        for y in (hl * 0.5, -hl * 0.5):
            peg(bm, uv, Vector((sx * (hw + 0.1), y, 0.05)), Vector((sx, 0, 0)), radius=0.012)
    back = Vector((0, 1, 0))
    guy(bm, uv, Vector((0, hl - 0.04, p["ridge"] + 0.15)), Vector((0, hl + 0.95, 0.06)), back)

    return finish(bm, name, seed)


# ------------------------------------------------------------------ the shapes and their seeds

SHAPES = {
    "campana": (radial, [
        {},
        dict(panels=8, peak=2.9, valance_style="recto", band=True, door="media", patches=2),
        dict(panels=12, radius=1.7, eave=1.62, wall=0.92, peak=2.85, valance=0.0, patches=1, hem_flare=0.07),
    ]),
    "conica": (radial, [
        dict(radius=1.45, wall=0.0, peak=3.0, roof_curve=1.0, panels=9, seam_offset=math.pi / 9, roof_sag=0.04,
             door_width=0.8, door_top=1.3, guys=False, poles="varas", valance=0.0),
        dict(radius=1.5, wall=0.0, peak=3.35, roof_curve=1.0, panels=12, seam_offset=math.pi / 12, roof_sag=0.035,
             door_width=0.8, door_top=1.35, guys=False, poles="varas", valance=0.0, band=True, door="media"),
        dict(radius=1.65, wall=0.0, peak=2.75, roof_curve=0.92, panels=10, seam_offset=math.pi / 10, roof_sag=0.05,
             door_width=0.85, door_top=1.25, guys=False, poles="varas", valance=0.0, patches=3),
    ]),
    "piramide": (radial, [
        dict(footprint="cuadrada", radius=1.4, wall=0.0, peak=2.5, roof_curve=1.0, panels=4, seam_offset=math.pi / 4,
             roof_sag=0.09, door_width=1.0, door_top=1.45, valance=0.0, guy_out=0.7, guy_height=0.42),
        dict(footprint="cuadrada", radius=1.4, wall=0.45, eave=1.36, peak=2.6, roof_curve=1.0, panels=4,
             seam_offset=math.pi / 4, roof_sag=0.08, wall_sag=0.035, door_width=1.0, door_top=1.55, valance=0.11,
             valance_style="recto", guy_out=0.7, patches=1),
        dict(footprint="cuadrada", radius=1.3, wall=0.0, peak=2.95, roof_curve=1.0, panels=4, seam_offset=math.pi / 4,
             roof_sag=0.1, door_width=0.9, door_top=1.55, valance=0.0, band=True, door="media", guy_out=0.75,
             guy_height=0.38, patches=2),
    ]),
    "pared": (pared, [
        {},
        dict(awning=0.0, width=2.1, length=2.7, ridge=2.05, valance_style="recto", band=True, door="media", patches=2),
        dict(width=2.5, length=2.3, wall=0.85, ridge=2.25, awning=1.2, awning_drop=0.3, valance=0.0, patches=1),
    ]),
}


# ------------------------------------------------------------------ preview

def render_tiles(obj, tag):
    scene = bpy.context.scene
    for engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            continue
    scene.render.resolution_x, scene.render.resolution_y = 800, 600
    world = bpy.data.worlds.new("cielo")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.68, 0.85, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
    scene.world = world
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    scene.collection.objects.link(sun)
    ground_mesh = bpy.data.meshes.new("suelo")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=60)
    bm.to_mesh(ground_mesh)
    bm.free()
    ground = bpy.data.objects.new("suelo", ground_mesh)
    gm = bpy.data.materials.new("pasto")
    gm.use_nodes = True
    gb = next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    gb.inputs["Base Color"].default_value = (0.16, 0.24, 0.09, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground_mesh.materials.append(gm)
    scene.collection.objects.link(ground)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 35
    scene.collection.objects.link(cam)
    scene.camera = cam
    views = {
        "tres_cuartos": ((4.4, -6.4, 2.5), (0, -0.3, 1.05)),
        "espalda": ((-5.0, 5.6, 2.4), (0, 0, 1.0)),
    }
    os.makedirs(OUT, exist_ok=True)
    for name in VIEWS:
        eye, aim = views[name]
        cam.location = eye
        cam.rotation_euler = (Vector(aim) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(OUT, f"{tag}_{name}.png")
        bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    shapes = list(SHAPES) if "todas" in args else [a for a in args if a in SHAPES] or ["campana"]
    for shape in shapes:
        build, seeds = SHAPES[shape]
        for s, params in enumerate(seeds):
            comun.reset_scene()
            for w in list(bpy.data.worlds):
                bpy.data.worlds.remove(w)
            tag = f"carpa_{shape}_s{s}"
            obj = build(params, tag, s)
            print(f"{tag}: {comun.triangles(obj)} triangles, size {tuple(round(d, 2) for d in obj.dimensions)}")
            if "nohoja" not in args:
                render_tiles(obj, tag)
            if "export" in args:
                plain_materials(obj)
                comun.export_fbx(obj, os.path.join(OUT, f"{tag}.fbx"))


main()
