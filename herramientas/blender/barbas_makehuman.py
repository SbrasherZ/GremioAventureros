"""Mesh beards for the male VRoid body, from the MakeHuman CC0 pack (bodyparts05, see Juego/Assets/Terceros/LEEME.md).

Each beard: the downloaded OBJ fitted to humano_m (fit found by hand on 2026-11-25, barbas_makehuman_prueba.blend),
trimmed where it clashed (author's corrections), shrinkwrapped 1.5 mm over the skin, weighted 100 % to Head and given
the body's shape keys it moves under (Fcl_MTH_* mouth, jaw, chin...), so it follows gestures and face sliders. Out:
Juego/Assets/Resources/Personajes/barbas/barba_<style>_m.fbx and barbas/<style>/barba_<style>.png, a grey texture
(alpha from the pack) that the game tints with the hair colour, like the hair (HumanBody.SetBeard).

Run in Blender (MCP: exec this file) or: blender -b -P herramientas/blender/barbas_makehuman.py
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Euler, Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import comun  # noqa: E402
import pelos_vroid as pvh  # noqa: E402

SRC = os.path.join(DIR, "descargas", "makehuman_barbas", "clothes")
OUT = os.path.join(DIR, "..", "..", "Juego", "Assets", "Resources", "Personajes", "barbas")
# style -> (pack folder, obj, texture); names match HumanBody.BeardStyles
STYLES = {
    "patillas": ("culturalibre_faun_beard", "faun_beard.obj", "brown.png"),
    "bigote": ("rehmanpolanski_moustache_viking", "moustacheviking.obj", "MoustacheViking.png"),
    "candado": ("grinsegold_beard_sigmund_wip", "beard_sigmund.obj", "Material_Diffuse_Color1_d.png"),
    "desarreglada": ("wdg_scruffy_beard", "scruffy_beard.obj", "beard2_texture-SMUDGE2.png"),
    "vikinga": ("rehmanpolanski_beard_viking", "beardviking.obj", "BeardViking.png"),
    "mago": ("rehmanpolanski_beard_viking", "beardviking.obj", "BeardViking.png"),  # the viking plus WIZARD_* sheets
}

# Fit in the frame where it was found (body facing +Y); the build body faces -Y, FLIP turns one into the other.
FIT = Matrix.LocRotScale((0.00145, -0.0978, 0.84563), Euler((math.pi / 2, 0, math.pi)), (0.1, 0.1, 0.1))  # MH dm -> m
FLIP = Matrix.Rotation(math.pi, 4, "Z")
SKIN_OFFSET = 0.0015            # m over the skin (Shrinkwrap outside surface)
VIKING_CUT_Z = 1.527            # m: chin bottom is 1.536; the long cards under it over the neck go (author)
LIP_Z = 1.583                   # m: upper lip line; moustaches sat over the nose
MOUSTACHE_SQUASH = 0.55         # height kept above LIP_Z
MOUSTACHE_DROP = 0.0045         # m down after the squash
MOUSTACHE_TILT = 0.004          # m: top of the moustache back toward the face
CANDADO_BASE_Z = 1.580          # m: the candado's moustache part squashed above this
CANDADO_SQUASH = 0.5
CANDADO_DROP = 0.002            # m
CANDADO_X = (0.028, 0.045)      # m: |x| where the squash fades out toward the cheeks
CANDADO_Y = (0.025, 0.04)       # m: front depth where it fades in (front frame)
CANDADO_CHIN_Z0 = 1.575         # m: the chin part below this is stretched down
CANDADO_CHIN_STRETCH = 1.5      # beard bottom 1.547 -> ~1.533, under the body's chin tip (1.536)
CANDADO_CHIN_X = (0.02, 0.05)   # m: |x| where the stretch fades out toward the jaw
CANDADO_CHIN_Y = (-0.01, 0.03)  # m: front depth where it fades in
SUBDIVIDE = {"candado": 2}      # cuts per edge before the shrinkwrap: its big faces let the chin poke through
GREY_MEDIAN = 0.65             # grey texture median (VRoid hair textures: 0.62-0.76)
MOUTH_OPEN_KEYS = ("Fcl_MTH_Joy", "Fcl_MTH_Surprised")  # the two that open the mouth widest
MOUTH_TEAR = 0.012              # m: corners parting more span the lips (5 mm took a third of the moustache)
KEY_MIN_DELTA = 1e-4            # m: body keys moving the beard less than this are not copied
# Long wizard beard: the viking (cut) plus layered strand sheets hanging from the chin to mid-chest, clear of it.
# Build frame (body facing -Y): chest front y -0.053 at z 1.40, -0.066 at 1.36; chin tip y -0.053 at z 1.536.
WIZARD_ROOT_X = 0.058           # m: half width where the sheets leave the jaw
WIZARD_ROOT_BACK = (0.030, 0.022)  # m: (y back, z up) of the root at the jaw sides
WIZARD_TIP = (-0.092, 1.37)     # m: (y, z) of the point
WIZARD_TAPER = 0.85             # width lost at the point
WIZARD_TAPER_POW = 1.3          # > 1: the beard stays wide under the jaw, then narrows
WIZARD_GRID = (10, 14)          # quads across, down
WIZARD_CLEAR = 0.004            # m: sheet vertices kept this far outside the skin (neck, chest)
WIZARD_ROOT_SNAP = 0.025        # m: a root this close under the jaw is raised onto it (no cut edge in the side view)
WIZARD_SNAP_Y = -0.04           # m: only roots behind this (under the jaw, not in front of the chin) are raised
# per sheet, back to front: root (y, z) at the chin centre, tip y offset, length and width scales, texture u range
# (the strand band of BeardViking.png; the back sheets take it wider so their sides fade out ragged instead of
# showing as thin cards edge-on). Six close sheets: four read as separate planks from the side. The back sheets
# start under the jaw near the neck: side view volume.
WIZARD_SHEETS = (
    ((-0.016, 1.520), 0.008, 0.86, 0.8, (0.22, 0.78)),
    ((-0.025, 1.525), 0.006, 0.9, 0.9, (0.24, 0.76)),
    ((-0.034, 1.530), 0.003, 0.95, 1.0, (0.26, 0.74)),
    ((-0.042, 1.534), 0.0, 0.97, 0.96, (0.30, 0.68)),
    ((-0.050, 1.538), -0.004, 1.0, 0.92, (0.29, 0.64)),
    ((-0.056, 1.546), -0.010, 0.9, 0.62, (0.31, 0.66)),
)
WIZARD_UV_V = (0.63, 0.326)     # texture v at the top (dense: the ragged start left a bare window under the chin,
                                # author) and bottom (strand tips)
WIZARD_CHIN_SHEET = ((-0.060, 1.568), -0.014, 0.92, 0.7, (0.30, 0.68))  # over the chin: no bare window under it
# Full wizard beard (author's drawing 2026-11-25: cheeks up to the nose, moustache, no gap): cheek strands and a
# drooping moustache, build frame (+x either side). Mouth corners x 0.022-0.029, upper lip z 1.583, nose tip z 1.605.
CHEEK_QUAD = ((0.024, 1.555), (0.060, 1.570), (0.068, 1.612), (0.026, 1.592))  # (x, z): inner/outer bottom, outer/inner top
CHEEK_GRID = (8, 10)
CHEEK_UV = (0.5, 0.66, 0.69, 0.40)  # u inner, outer, v top, bottom: the strand band (the flaps looked like netting)
MOUSTACHE_QUAD = ((0.0, 1.583), (0.030, 1.579), (0.026, 1.594), (0.0, 1.598))  # upper lip, nose to lip line
MOUSTACHE_GRID = (6, 5)
MOUSTACHE_UV = (0.5, 0.68, 0.69, 0.50)
DROOP_ROOT_X = (0.012, 0.030)   # m: droop roots along the lip line, toward the corner
DROOP_ROOT_Z = 1.585            # m: just over the lip line (1.583)
DROOP_OUT = 0.010               # m: how far out the strands sweep over the corner
DROOP_CORNER_Z = 1.576          # m
DROOP_END_X, DROOP_END_SCALE = 0.016, 0.6  # m: end x = root x * scale + this, along the beard
DROOP_END_Z = 1.548             # m
MOUSTACHE_OFF = 0.004           # m: droop root off the lip skin
MOUSTACHE_LIFT = 0.004          # m: more off the skin toward the end (over the cheek strands)
DROOP_GRID = (6, 10)
DROOP_UV = (0.33, 0.66, 0.678, 0.326)
UNDERLIP_QUAD = ((0.0, 1.552), (0.026, 1.556), (0.026, 1.570), (0.0, 1.569))  # under the lower lip (bottom 1.571)
UNDERLIP_GRID = (5, 4)
UNDERLIP_UV = (0.5, 0.68, 0.69, 0.45)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def front_coords(obj):
    """Vertex positions in the front (+Y) frame where the corrections were measured."""
    return np.array([(FLIP @ obj.matrix_world @ v.co)[:] for v in obj.data.vertices])


def set_front_coords(obj, co):
    inv = (FLIP @ obj.matrix_world).inverted()
    for v, p in zip(obj.data.vertices, co):
        v.co = inv @ Vector(p)
    obj.data.update()


def load(style, body):
    folder, obj_name, _ = STYLES[style]
    before = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=os.path.join(SRC, folder, obj_name), forward_axis="Y", up_axis="Z")
    obj = next(o for o in bpy.data.objects if o not in before and o.type == "MESH")
    obj.name = obj.data.name = "barba_%s_m" % style
    obj.matrix_world = FLIP @ FIT
    obj.data.transform(obj.matrix_world)
    obj.matrix_world = Matrix()
    correct(style, obj)
    if style in SUBDIVIDE:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=SUBDIVIDE[style], use_grid_fill=True)
        bm.to_mesh(obj.data)
        bm.free()
    mod = obj.modifiers.new("skin", "SHRINKWRAP")
    mod.target, mod.wrap_method, mod.wrap_mode, mod.offset = body, "NEAREST_SURFACEPOINT", "OUTSIDE_SURFACE", SKIN_OFFSET
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    if style in ("vikinga", "mago"):
        trim_off_face(obj, body)
    if style == "mago":
        add_wizard_sheets(obj, body)
    return obj


def outside(body, p, normal=False):
    """Signed distance of p (world) outside the body skin, and the skin normal there."""
    _, loc, nor, _ = body.closest_point_on_mesh(body.matrix_world.inverted() @ p)
    loc, nor = body.matrix_world @ loc, (body.matrix_world.to_3x3() @ nor).normalized()
    gap = (p - loc).dot(nor)
    return (gap, nor) if normal else gap


def add_wizard_sheets(obj, body):
    """Layered strand sheets hanging from the chin, tapering to a point. Each vertex keeps an 'anchor' (its column's
    root at the chin) so the hanging part moves with the chin under the face keys, not with the chest it hangs over."""
    nu, nv = WIZARD_GRID
    me = obj.data
    if "anchor" not in me.attributes:
        me.attributes.new("anchor", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", [c for v in me.vertices for c in v.co])
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new()
    anchor = bm.verts.layers.float_vector["anchor"]
    ty, tz = WIZARD_TIP
    inv = body.matrix_world.inverted()
    for (ry, rz), dy, length, width, (u0, u1) in WIZARD_SHEETS + (WIZARD_CHIN_SHEET,):
        grid, roots = [], []
        for j in range(nv + 1):
            v = j / nv * length
            row = []
            for i in range(nu + 1):
                u = 2 * i / nu - 1
                root = Vector((u * WIZARD_ROOT_X * width, ry + WIZARD_ROOT_BACK[0] * u * u, rz + WIZARD_ROOT_BACK[1] * u * u))
                if j == 0:
                    # only under the jaw (behind the chin front), from outside, onto skin facing down: from the chin
                    # front or from inside the head the ray found the lower lip
                    hit, loc, nor, _ = body.ray_cast(inv @ root, (0, 0, 1), distance=WIZARD_ROOT_SNAP)
                    if hit and root.y > WIZARD_SNAP_Y and nor.z < -0.3 and outside(body, root) > 0:
                        root.z = (body.matrix_world @ loc).z - SKIN_OFFSET
                    roots.append(root)
                root = roots[i]
                p = Vector((root.x * (1 - WIZARD_TAPER * v ** WIZARD_TAPER_POW),
                            root.y + (ty + 0.01 * u * u + dy - root.y) * v,
                            root.z + (tz - root.z) * v))
                # out of the neck and chest (WIZARD_* are in the build frame, no FLIP)
                gap, nor = outside(body, p, normal=True)
                if gap < WIZARD_CLEAR:
                    p += nor * (WIZARD_CLEAR - gap)
                bv = bm.verts.new(p)
                bv[anchor] = root
                row.append(bv)
            grid.append(row)
        grid_faces(bm, uv, grid, (u0, u1) + WIZARD_UV_V)
    for side in (1, -1):
        add_cheek(bm, uv, anchor, body, side)
        patch_strands(bm, uv, anchor, body, side, UNDERLIP_QUAD, UNDERLIP_GRID, UNDERLIP_UV, SKIN_OFFSET * 2)
        add_moustache(bm, uv, anchor, body, side)
    bm.to_mesh(me)
    bm.free()


def grid_faces(bm, uv, grid, rect):
    """Quads over a grid of verts (rows down, columns across), UVs spread over rect (u0, u1, v_top, v_bottom)."""
    u0, u1, v0, v1 = rect
    nv, nu = len(grid) - 1, len(grid[0]) - 1
    for j in range(nv):
        for i in range(nu):
            f = bm.faces.new((grid[j][i], grid[j + 1][i], grid[j + 1][i + 1], grid[j][i + 1]))
            for loop, (a, b) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))):
                loop[uv].uv = (u0 + (u1 - u0) * a / nu, v0 + (v1 - v0) * b / nv)


def on_skin(body, x, z, off):
    """The face skin seen from the front at (x, z), off metres out (build frame); nearest skin where the ray misses."""
    inv, mw = body.matrix_world.inverted(), body.matrix_world
    hit, loc, nor, _ = body.ray_cast(inv @ Vector((x, -0.3, z)), (0, 1, 0))
    if not hit:
        _, loc, nor, _ = body.closest_point_on_mesh(inv @ Vector((x, -0.02, z)))
    return mw @ loc + (mw.to_3x3() @ nor).normalized() * off


def add_cheek(bm, uv, anchor, body, side):
    """Strands lying on the cheek, from the jaw up to the nose (author's drawing): the beard is full, no bare cheek."""
    patch_strands(bm, uv, anchor, body, side, CHEEK_QUAD, CHEEK_GRID, CHEEK_UV, SKIN_OFFSET * 2)


def add_moustache(bm, uv, anchor, body, side):
    """A wizard moustache: strands lying on the upper lip (nose to lip line), and from the lip at the mouth corner
    a droop falling along the beard. The droop is anchored at its root on the upper lip: it moves with it."""
    patch_strands(bm, uv, anchor, body, side, MOUSTACHE_QUAD, MOUSTACHE_GRID, MOUSTACHE_UV, SKIN_OFFSET * 2)
    nu, nv = DROOP_GRID
    roots = [on_skin(body, side * (DROOP_ROOT_X[0] + (DROOP_ROOT_X[1] - DROOP_ROOT_X[0]) * i / nu), DROOP_ROOT_Z,
                     MOUSTACHE_OFF) for i in range(nu + 1)]
    grid = []
    for j in range(nv + 1):
        t = j / nv
        row = []
        for i, r in enumerate(roots):
            # quadratic Bezier in (x, z): root -> out over the mouth corner -> down along the beard
            x = (1 - t) ** 2 * abs(r.x) + 2 * t * (1 - t) * (abs(r.x) + DROOP_OUT) + t * t * (abs(r.x) * DROOP_END_SCALE + DROOP_END_X)
            z = (1 - t) ** 2 * r.z + 2 * t * (1 - t) * DROOP_CORNER_Z + t * t * DROOP_END_Z
            p = r if j == 0 else on_skin(body, side * x, z, MOUSTACHE_OFF + MOUSTACHE_LIFT * t)
            bv = bm.verts.new(p)
            bv[anchor] = r
            row.append(bv)
        grid.append(row)
    grid_faces(bm, uv, grid, DROOP_UV)


def patch_strands(bm, uv, anchor, body, side, quad, size, rect, off):
    """Strands lying on the skin over quad ((x, z) inner/outer bottom, outer/inner top, build frame, side +-1),
    anchored where they lie so they follow the face keys. Texture rect mirrored on the right side so halves meet."""
    nu, nv = size
    (xb0, zb0), (xb1, zb1), (xt1, zt1), (xt0, zt0) = quad
    grid = []
    for j in range(nv + 1):
        t = j / nv  # 0 top, 1 bottom
        row = []
        for i in range(nu + 1):
            s = i / nu  # 0 inner, 1 outer
            x = (1 - t) * (xt0 + (xt1 - xt0) * s) + t * (xb0 + (xb1 - xb0) * s)
            z = (1 - t) * (zt0 + (zt1 - zt0) * s) + t * (zb0 + (zb1 - zb0) * s)
            p = on_skin(body, side * x, z, off)
            bv = bm.verts.new(p)
            bv[anchor] = p
            row.append(bv)
        grid.append(row)
    u_in, u_out, v0, v1 = rect
    if side < 0:
        u_in, u_out = 1 - u_in, 1 - u_out
    grid_faces(bm, uv, grid, (u_in, u_out, v0, v1))


def correct(style, obj):
    if style == "vikinga":
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, VIKING_CUT_Z),
                               plane_no=(0, 0, 1), clear_inner=True)
        # the cut leaves n-gons Unity can drop as self-intersecting
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        bm.to_mesh(obj.data)
        bm.free()
    elif style == "bigote":
        co = front_coords(obj)
        co[:, 2] = LIP_Z + (co[:, 2] - LIP_Z) * MOUSTACHE_SQUASH
        co[:, 1] -= MOUSTACHE_TILT * (co[:, 2] - LIP_Z) / 0.018
        co[:, 2] -= MOUSTACHE_DROP
        co[:, 1] += 0.001
        set_front_coords(obj, co)
    elif style == "candado":
        co = front_coords(obj)
        k = (1 - smooth(*CANDADO_X, np.abs(co[:, 0]))) * smooth(*CANDADO_Y, co[:, 1]) * (co[:, 2] > CANDADO_BASE_Z)
        squashed = CANDADO_BASE_Z + (co[:, 2] - CANDADO_BASE_Z) * CANDADO_SQUASH - CANDADO_DROP
        co[:, 2] += (squashed - co[:, 2]) * k
        # the anime chin points lower than the MakeHuman one: stretch the front of the chin down over it
        k = (1 - smooth(*CANDADO_CHIN_X, np.abs(co[:, 0]))) * smooth(*CANDADO_CHIN_Y, co[:, 1]) * (co[:, 2] < CANDADO_CHIN_Z0)
        co[:, 2] += (CANDADO_CHIN_Z0 - (CANDADO_CHIN_Z0 - co[:, 2]) * CANDADO_CHIN_STRETCH - co[:, 2]) * k
        set_front_coords(obj, co)


def trim_off_face(obj, body):
    """Faces whose vertices lie over the body skin (the neck), not the face: the cards hanging over the neck."""
    mats = [m.name for m in body.data.materials]
    inv = body.matrix_world.inverted()
    bad = set()
    for v in obj.data.vertices:
        _, _, _, i = body.closest_point_on_mesh(inv @ v.co)
        if "Body_00" in mats[body.data.polygons[i].material_index]:
            bad.add(v.index)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if any(v.index in bad for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


def project(obj, body):
    """Each beard vertex on its nearest body triangle (basis shape): the triangle's vertices and barycentric weights."""
    keys = body.data.shape_keys.key_blocks
    basis = np.array([v.co[:] for v in keys[0].data])
    mw = body.matrix_world
    body.data.calc_loop_triangles()
    tris = np.array([t.vertices[:] for t in body.data.loop_triangles])
    world = np.array([(mw @ Vector(p))[:] for p in basis])
    bvh = BVHTree.FromPolygons(world.tolist(), tris.tolist())
    idx, bary = [], []
    at = obj.data.attributes.get("anchor")
    points = [Vector(a.vector) for a in at.data] if at else [v.co for v in obj.data.vertices]
    for p in points:
        loc, _, ti, _ = bvh.find_nearest(p)
        a, b, c = world[tris[ti]]
        idx.append(tris[ti])
        bary.append(barycentric(np.array(loc[:]), a, b, c))
    return np.array(idx), np.array(bary), basis, np.array(mw.to_3x3())


def key_delta(kb, proj):
    idx, bary, basis, rot = proj
    d = np.array([v.co[:] for v in kb.data]) - basis
    return np.einsum("nk,nkj->nj", bary, d[idx]) @ rot.T


def tear_mouth(obj, body):
    """Faces whose corners part by more than MOUTH_TEAR when the mouth opens span the lips: they would stretch over
    the open mouth (laughing), so they go."""
    proj = project(obj, body)
    keys = body.data.shape_keys.key_blocks
    deltas = [key_delta(keys[k], proj) for k in MOUTH_OPEN_KEYS if k in keys]
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bad = [f for f in bm.faces
           if max(np.linalg.norm(d[[v.index for v in f.verts]] - d[f.verts[0].index], axis=1).max() for d in deltas) > MOUTH_TEAR]
    bmesh.ops.delete(bm, geom=bad, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()
    return len(bad)


def bind(obj, body):
    """100 % Head; each body shape key that moves the skin under the beard, carried over by barycentric weights."""
    g = obj.vertex_groups.new(name=pvh.HEAD)
    g.add(range(len(obj.data.vertices)), 1.0, "REPLACE")
    proj = project(obj, body)
    obj.shape_key_add(name="Basis")
    copied = []
    for kb in body.data.shape_keys.key_blocks[1:]:
        delta = key_delta(kb, proj)
        if np.abs(delta).max() < KEY_MIN_DELTA:
            continue
        sk = obj.shape_key_add(name=kb.name, from_mix=False)  # from the mix, each key added the earlier ones
        sk.value = 0.0
        for v, dv in zip(sk.data, delta):
            v.co = v.co + Vector(dv)
        copied.append(kb.name)
    return copied


def barycentric(p, a, b, c):
    v0, v1, v2 = b - a, c - a, p - a
    d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
    den = d00 * d11 - d01 * d01
    if abs(den) < 1e-18:
        return np.array([1.0, 0.0, 0.0])
    v = (d11 * d20 - d01 * d21) / den
    w = (d00 * d21 - d01 * d20) / den
    # near-degenerate triangles gave weights in the thousands (beard keys hundreds of metres long)
    bary = np.clip(np.array([1 - v - w, v, w]), 0.0, 1.0)
    return bary / bary.sum() if bary.sum() > 0 else np.array([1.0, 0.0, 0.0])


def grey_texture(style):
    """The pack texture as grey (alpha kept), its opaque median at GREY_MEDIAN, written where HumanBody loads it."""
    folder, _, tex = STYLES[style]
    src = bpy.data.images.load(os.path.join(SRC, folder, tex))
    w, h = src.size
    px = np.array(src.pixels[:]).reshape(-1, 4)
    lum = px[:, :3] @ np.array([0.2126, 0.7152, 0.0722])
    opaque = px[:, 3] > 0.5
    lum = np.clip(lum * GREY_MEDIAN / max(np.median(lum[opaque]), 1e-3), 0, 1)
    px[:, :3] = lum[:, None]
    name = "barba_" + style
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.pixels = px.ravel().tolist()
    d = os.path.join(OUT, style)
    os.makedirs(d, exist_ok=True)
    img.filepath_raw = os.path.join(d, name + ".png")
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(src)
    return img


def material(obj, style, img):
    mat = bpy.data.materials.new("barba_" + style)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    p = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    t = nodes.new("ShaderNodeTexImage")
    t.image = img
    mat.node_tree.links.new(t.outputs["Color"], p.inputs["Base Color"])
    mat.node_tree.links.new(t.outputs["Alpha"], p.inputs["Alpha"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def main(styles=None):
    comun.reset_scene()
    tgt = pvh.target("m")
    body = tgt["body"]
    mouth = pvh.head_points([body])
    assert mouth[:, 1].min() < -0.05, "build body should face -Y"
    os.makedirs(OUT, exist_ok=True)
    for style in styles or STYLES:
        obj = load(style, body)
        torn = tear_mouth(obj, body)
        keys = bind(obj, body)
        material(obj, style, grey_texture(style))
        path = os.path.join(OUT, "barba_%s_m.fbx" % style)
        n = len(obj.data.vertices)
        pvh.skin_export(obj, tgt, {}, path)
        print("@@ barba %-13s %5d verts, %3d faces off the lips, %2d keys: %s" % (style, n, torn, len(keys), " ".join(k for k in keys if k.startswith("Fcl_MTH"))[:200]))


if __name__ == "__main__":
    main()
