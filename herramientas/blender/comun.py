"""Shared helpers for the Blender model generators. Runs inside Blender (bpy).

Every model is built as one bmesh (Model), from parts made with the primitives
below, then turned into a single mesh object with its origin at the centre of
the base, shared Principled materials, and normals split by angle.
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

# Shared palette: name -> (sRGB colour, roughness, metallic, alpha).
# Reused across models so Unity ends up with a small set of materials.
PALETTE = {
    "madera_clara": ((0.74, 0.56, 0.35), 0.80, 0.0, 1.0),
    "madera_media": ((0.55, 0.36, 0.19), 0.80, 0.0, 1.0),
    "madera_oscura": ((0.33, 0.21, 0.11), 0.85, 0.0, 1.0),
    "madera_corte": ((0.86, 0.70, 0.46), 0.85, 0.0, 1.0),
    "madera_anillo": ((0.66, 0.47, 0.27), 0.85, 0.0, 1.0),
    "corteza": ((0.38, 0.27, 0.18), 0.95, 0.0, 1.0),
    "hierro": ((0.60, 0.61, 0.64), 0.35, 1.0, 1.0),
    "hierro_oscuro": ((0.24, 0.24, 0.26), 0.55, 0.9, 1.0),
    "cobre": ((0.80, 0.45, 0.25), 0.35, 1.0, 1.0),
    "plata": ((0.86, 0.87, 0.89), 0.30, 1.0, 1.0),
    "oro": ((0.96, 0.74, 0.28), 0.30, 1.0, 1.0),
    "tela_saco": ((0.73, 0.61, 0.43), 0.95, 0.0, 1.0),
    "tela_lino": ((0.90, 0.86, 0.76), 0.90, 0.0, 1.0),
    "cuerda": ((0.60, 0.48, 0.30), 0.95, 0.0, 1.0),
    "cuero": ((0.47, 0.28, 0.15), 0.70, 0.0, 1.0),
    "cuero_claro": ((0.80, 0.66, 0.50), 0.80, 0.0, 1.0),
    "harina": ((0.96, 0.94, 0.89), 1.00, 0.0, 1.0),
    "sal": ((0.97, 0.97, 0.98), 0.40, 0.0, 1.0),
    "pan_corteza": ((0.66, 0.40, 0.18), 0.70, 0.0, 1.0),
    "pan_miga": ((0.95, 0.83, 0.59), 0.90, 0.0, 1.0),
    "ceramica": ((0.68, 0.37, 0.23), 0.80, 0.0, 1.0),
    "agua": ((0.27, 0.53, 0.72), 0.05, 0.0, 0.80),
    "piedra": ((0.58, 0.57, 0.53), 0.90, 0.0, 1.0),
    "roca_oscura": ((0.33, 0.32, 0.31), 0.90, 0.0, 1.0),
    "veta_hierro": ((0.66, 0.30, 0.16), 0.60, 0.3, 1.0),
    "veta_cobre": ((0.22, 0.66, 0.53), 0.50, 0.0, 1.0),
    "carbon": ((0.07, 0.07, 0.08), 0.35, 0.0, 1.0),
    "hoja_verde": ((0.36, 0.62, 0.25), 0.80, 0.0, 1.0),
    "hoja_cienaga": ((0.32, 0.46, 0.38), 0.80, 0.0, 1.0),
    "tallo": ((0.46, 0.50, 0.24), 0.85, 0.0, 1.0),
    "pelo_lobo": ((0.58, 0.58, 0.58), 1.00, 0.0, 1.0),
    "pelo_lobo_oscuro": ((0.32, 0.32, 0.34), 1.00, 0.0, 1.0),
    "gel_slime": ((0.38, 0.86, 0.42), 0.10, 0.0, 0.85),
    "vidrio": ((0.82, 0.93, 0.96), 0.05, 0.0, 0.30),
    "pocion_roja": ((0.86, 0.12, 0.16), 0.10, 0.0, 0.90),
    "corcho": ((0.72, 0.57, 0.40), 0.90, 0.0, 1.0),
    "hueso": ((0.89, 0.83, 0.67), 0.70, 0.0, 1.0),
    # characters (personajes.py); Unity recolours piel, ojos_iris and cejas
    "piel": ((0.80, 0.60, 0.48), 0.60, 0.0, 1.0),
    "ropa_interior": ((0.84, 0.78, 0.66), 0.90, 0.0, 1.0),
    "labios": ((0.80, 0.52, 0.50), 0.50, 0.0, 1.0),
    "ojos_blanco": ((0.94, 0.93, 0.90), 0.30, 0.0, 1.0),
    "ojos_iris": ((0.30, 0.44, 0.58), 0.20, 0.0, 1.0),
    "ojos_pupila": ((0.08, 0.07, 0.09), 0.20, 0.0, 1.0),
    "cejas": ((0.30, 0.22, 0.15), 0.90, 0.0, 1.0),
}


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def material(name):
    """Get or create the shared Principled material for a palette entry."""
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    rgb, rough, metal, alpha = PALETTE[name]
    lin = tuple(srgb_to_linear(c) for c in rgb) + (1.0,)
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = lin[:3] + (alpha,)  # viewport / Workbench colour
    mat.roughness = rough
    mat.metallic = metal
    if not mat.node_tree:  # Blender 5 creates the node tree on new()
        mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = lin
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Alpha"].default_value = alpha
    if alpha < 1.0:
        mat.surface_render_method = "BLENDED"
    return mat


class Model:
    """Accumulates parts into one bmesh with a shared material list."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.mats = []

    def mi(self, mat):
        if mat not in self.mats:
            assert mat in PALETTE, mat
            self.mats.append(mat)
        return self.mats.index(mat)

    def add(self, part, flat=False, recalc=False, matrix=None):
        """Append a part bmesh (its faces already carry material indices)."""
        if matrix is not None:
            part.transform(matrix)
        if recalc:
            bmesh.ops.recalc_face_normals(part, faces=part.faces)
        for f in part.faces:
            f.smooth = not flat
        tmp = bpy.data.meshes.new("_tmp")
        part.to_mesh(tmp)
        part.free()
        self.bm.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)

    def finish(self, smooth_angle=35.0):
        """Build the object: origin at the base centre, sharp edges by angle."""
        bm = self.bm
        bm.normal_update()
        lim = math.radians(smooth_angle)
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = e.calc_face_angle(0.0) <= lim
        xs = [v.co.x for v in bm.verts]
        ys = [v.co.y for v in bm.verts]
        zs = [v.co.z for v in bm.verts]
        off = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, min(zs)))
        for v in bm.verts:
            v.co -= off
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh)
        bm.free()
        for m in self.mats:
            mesh.materials.append(material(m))
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


# ---------------------------------------------------------------- primitives

def _set_mat(bm, idx):
    for f in bm.faces:
        f.material_index = idx


def box(m, size, center=(0, 0, 0), mat="madera_clara", bevel=0.0, segs=1,
        face_mat=None, rot_z=0.0):
    """Box of full size (x, y, z), optional bevel; face_mat(normal) -> name."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bm.transform(Matrix.Diagonal(Vector(size).to_4d()))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=segs,
                        profile=0.5, affect="EDGES", clamp_overlap=True)
    bm.normal_update()
    for f in bm.faces:
        name = face_mat(f.normal) if face_mat else mat
        f.material_index = m.mi(name or mat)
    bm.transform(Matrix.Translation(Vector(center)) @ Matrix.Rotation(rot_z, 4, "Z"))
    return bm


def lathe(m, profile, segs, mat, cap_bottom=True, cap_top=True, rfunc=None,
          span_mats=None, phase=0.0):
    """Revolve a (radius, z) profile listed bottom to top around Z.

    rfunc(ring_index, angle) -> radius multiplier, for staves, sag or noise.
    span_mats: one material per profile span (len(profile) - 1).
    """
    bm = bmesh.new()
    rings = []
    for i, (r, z) in enumerate(profile):
        if r <= 0:
            rings.append([bm.verts.new((0, 0, z))])
            continue
        ring = []
        for j in range(segs):
            a = phase + 2 * math.pi * j / segs
            k = rfunc(i, a) if rfunc else 1.0
            ring.append(bm.verts.new((r * k * math.cos(a), r * k * math.sin(a), z)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        a, b = rings[i], rings[i + 1]
        idx = m.mi(span_mats[i] if span_mats else mat)
        for j in range(segs):
            jn = (j + 1) % segs
            if len(a) == 1:
                vs = (a[0], b[jn], b[j])
            elif len(b) == 1:
                vs = (a[j], a[jn], b[0])
            else:
                vs = (a[j], a[jn], b[jn], b[j])
            bm.faces.new(vs).material_index = idx
    if cap_bottom and len(rings[0]) > 2:
        bm.faces.new(list(reversed(rings[0]))).material_index = m.mi(
            span_mats[0] if span_mats else mat)
    if cap_top and len(rings[-1]) > 2:
        bm.faces.new(rings[-1]).material_index = m.mi(
            span_mats[-1] if span_mats else mat)
    return bm


def sweep(m, points, radii, sides, mat, closed=False, cap=True, flatten=1.0):
    """Tube through 3D points with per-point radius (parallel-transport frames)."""
    pts = [Vector(p) for p in points]
    n = len(pts)
    tangents = []
    for i in range(n):
        if closed:
            t = pts[(i + 1) % n] - pts[i - 1]
        else:
            t = pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]
        tangents.append(t.normalized())
    up = Vector((0, 0, 1)) if abs(tangents[0].z) < 0.9 else Vector((1, 0, 0))
    normal = tangents[0].cross(up).normalized()
    bm = bmesh.new()
    rings = []
    for i in range(n):
        if i > 0:  # transport the frame along the curve
            normal = (normal - tangents[i] * normal.dot(tangents[i])).normalized()
        binormal = tangents[i].cross(normal)
        ring = []
        for j in range(sides):
            a = 2 * math.pi * j / sides
            off = normal * math.cos(a) * radii[i] + binormal * math.sin(a) * radii[i] * flatten
            ring.append(bm.verts.new(pts[i] + off))
        rings.append(ring)
    idx = m.mi(mat)
    spans = n if closed else n - 1
    for i in range(spans):
        a, b = rings[i], rings[(i + 1) % n]
        for j in range(sides):
            jn = (j + 1) % sides
            bm.faces.new((a[j], a[jn], b[jn], b[j])).material_index = idx
    if cap and not closed:
        bm.faces.new(list(reversed(rings[0]))).material_index = idx
        bm.faces.new(rings[-1]).material_index = idx
    return bm


def loft(m, rings, mats, start_pole=None, end_pole=None):
    """Skin a list of rings (equal-length point lists, wound counter-clockwise
    around the travel direction). mats: one name, or one per span between
    rings; poles close the ends."""
    bm = bmesh.new()
    vr = [[bm.verts.new(p) for p in ring] for ring in rings]
    n = len(vr[0])
    span = lambda i: mats if isinstance(mats, str) else mats[i]
    for i in range(len(vr) - 1):
        a, b = vr[i], vr[i + 1]
        idx = m.mi(span(i))
        for j in range(n):
            jn = (j + 1) % n
            bm.faces.new((a[j], a[jn], b[jn], b[j])).material_index = idx
    if start_pole is not None:
        p, idx = bm.verts.new(start_pole[0]), m.mi(start_pole[1])
        for j in range(n):
            bm.faces.new((p, vr[0][(j + 1) % n], vr[0][j])).material_index = idx
    if end_pole is not None:
        p, idx = bm.verts.new(end_pole[0]), m.mi(end_pole[1])
        for j in range(n):
            bm.faces.new((vr[-1][j], vr[-1][(j + 1) % n], p)).material_index = idx
    return bm


def double_side(bm, thickness):
    """Turn a one-sided sheet into a thin closed-looking sheet (Unity culls
    back faces): a reversed copy pushed back along the face normals."""
    bm.normal_update()
    normals = {v: v.normal.copy() for v in bm.verts}
    dup = bmesh.ops.duplicate(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces))
    vmap = dup["vert_map"]
    new_faces = [g for g in dup["geom"] if isinstance(g, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=new_faces)
    for old, new in vmap.items():
        if old in normals:
            new.co = old.co - normals[old] * thickness
    return bm


def staves(m, prof, count, thick, mat_fn, gap=0.012):
    """Ring of wooden staves along a (radius, z) profile: one closed slab per
    stave with flat outer faces and a small gap between staves.
    mat_fn(stave_index) -> material name. Add with recalc=True."""
    parts = []
    for s in range(count):
        a0 = 2 * math.pi * s / count + gap / 2
        a1 = 2 * math.pi * (s + 1) / count - gap / 2
        rings = []
        for r, z in prof:
            ri = r - thick
            rings.append([Vector((r * math.cos(a0), r * math.sin(a0), z)),
                          Vector((ri * math.cos(a0), ri * math.sin(a0), z)),
                          Vector((ri * math.cos(a1), ri * math.sin(a1), z)),
                          Vector((r * math.cos(a1), r * math.sin(a1), z))])
        bm = loft(m, rings, mat_fn(s))
        bm.verts.ensure_lookup_table()
        idx = m.mi(mat_fn(s))
        v = bm.verts
        bm.faces.new([v[3], v[2], v[1], v[0]]).material_index = idx
        bm.faces.new([v[-4], v[-3], v[-2], v[-1]]).material_index = idx
        parts.append(bm)
    return parts


def hoop(m, r, z, h=0.03, t=0.008, segs=16, mat="hierro_oscuro"):
    """Flat metal band of inner radius r centred at height z."""
    prof = [(r, z - h / 2), (r + t, z - h / 2), (r + t, z + h / 2), (r, z + h / 2),
            (r, z - h / 2)]
    return lathe(m, prof, segs, mat, cap_bottom=False, cap_top=False)


def torus(m, major, minor, center=(0, 0, 0), segs=16, sides=6, mat="cuerda", sy=1.0):
    pts = [(major * math.cos(2 * math.pi * i / segs),
            major * sy * math.sin(2 * math.pi * i / segs), 0) for i in range(segs)]
    bm = sweep(m, pts, [minor] * segs, sides, mat, closed=True)
    bm.transform(Matrix.Translation(Vector(center)))
    return bm


def sphere(m, radius, mat, subdiv=2, scale=(1, 1, 1), center=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    bm.transform(Matrix.Translation(Vector(center)) @ Matrix.Diagonal(Vector(scale).to_4d()))
    _set_mat(bm, m.mi(mat))
    return bm


def uv_sphere(m, radius, mat, segs=16, rings=8):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=radius)
    _set_mat(bm, m.mi(mat))
    return bm


# ------------------------------------------------------------------- shaping

def seed_offset(seed):
    r = random.Random(seed)
    return Vector((r.uniform(-500, 500), r.uniform(-500, 500), r.uniform(-500, 500)))


def displace(bm, amount, freq, seed, mask=None, axis=None):
    """Move verts along their normal (or a fixed axis) by Perlin noise."""
    bm.normal_update()
    off = seed_offset(seed)
    moves = []
    for v in bm.verts:
        if mask and not mask(v):
            continue
        d = noise.noise(v.co * freq + off) * amount
        moves.append((v, (Vector(axis) if axis else v.normal) * d))
    for v, d in moves:
        v.co += d


def faceted_rock(m, radius, scale, seed, mat, rough=0.35, subdiv=2, flat_bottom=0.55):
    """Irregular rock: displaced icosphere, squashed, with a flat-ish base."""
    bm = sphere(m, radius, mat, subdiv=subdiv)
    off = seed_offset(seed)
    for v in bm.verts:
        n = v.co.normalized()
        k = 1 + rough * noise.noise(n * 1.6 + off) + rough * 0.4 * noise.noise(n * 4 + off)
        v.co = n * radius * k
    bm.transform(Matrix.Diagonal(Vector(scale).to_4d()))
    floor = -radius * scale[2] * flat_bottom
    for v in bm.verts:
        if v.co.z < floor:
            v.co.z = floor + (v.co.z - floor) * 0.15
    return bm


def mark_by_noise(m, bm, mat, freq, threshold, seed):
    """Paint faces whose centre noise exceeds threshold (veins, patches)."""
    off = seed_offset(seed)
    idx = m.mi(mat)
    hits = []
    for f in bm.faces:
        if noise.noise(f.calc_center_median() * freq + off) > threshold:
            f.material_index = idx
            hits.append(f)
    return hits


def rot(axis, deg):
    return Matrix.Rotation(math.radians(deg), 4, axis)


def move(x, y, z):
    return Matrix.Translation((x, y, z))


# -------------------------------------------------------------------- scene

def reset_scene():
    for coll in (bpy.data.objects, bpy.data.meshes, bpy.data.materials,
                 bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for block in list(coll):
            coll.remove(block)


def triangles(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def export_fbx(obj, path):
    """FBX for Unity: Y up, -Z forward, transforms baked so the root has no
    rotation and imports at scale 1."""
    for o in bpy.context.scene.objects:
        o.select_set(o is obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", use_mesh_modifiers=True, use_tspace=False,
        add_leaf_bones=False, bake_anim=False, use_custom_props=False,
        path_mode="STRIP", use_metadata=False)
