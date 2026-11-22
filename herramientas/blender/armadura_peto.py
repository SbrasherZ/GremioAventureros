"""Heavy steel breastplate (peto) on the VRoid male base: first piece of the armour kit, done one
category at a time (run personajes_vroid.py first).

    blender --background --factory-startup --python armadura_peto.py

Built the way character artists do it, from the body: the torso skin is copied, pushed out along
its normals, relaxed into smooth armour curves (never closer to the skin than a minimum gap), then
cut with clean planes into a chest plate, three overlapping belly lames, a back plate with a lower
lame and a gorget. Each plate gets Solidify (creased rims, lighter edge steel) and Subdivision,
rivets and leather side straps, the body's skin weights (torso bones only) and the body's creator
shape keys. The review sheet uses a toon shader (Shader to RGB + constant ramp) and inverted-hull
outlines, like the anime references. Out: salida/Armaduras/peto_pesado_m.fbx and
docs/galeria/personajes/peto_pesado.png (piece alone, then worn).
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import comun  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402
import personajes_vroid_galeria as vg  # noqa: E402

NAME = "peto_pesado_m"
SHEET = os.path.join(pg.GAL, "peto_pesado.png")
TORSO = {"Hips", "Spine", "Chest", "UpperChest"}

# ------------------------------------------------------------------ tuning (metres)
EASE = 0.020               # torso envelope to armour inner face
AXIS_Y = 0.04              # torso axis (front is -Y)
ENV = dict(dz=0.01, sectors=72, dilate=(3, 4), blur=10)   # envelope grid (m, count) and filter sizes in bins
GRID = dict(sectors=40, dz=0.02)                           # armour shell grid laid on the envelope
REGION_Z = (1.0, 1.53)     # torso band covered by the shell; the plane cuts make the real edges
THICK = 0.010              # plate thickness (Solidify, outward)
SUBDIV = 0                 # Subdivision levels kept in the game mesh (each level x4 tris; the skin topology is already smooth)
SEAM_Y = 0.04              # side seam between breast and back plates (front is -Y)
SEAM_OVERLAP = 0.012
HALF_W = 0.15              # torso half width used to slope the V cuts
NECK_FRONT, NECK_BACK = 1.465, 1.49
# left armhole cuts, point (x, z) and normal (x, z): a steep side plus a corner bevel by the neck
ARMHOLE = [((0.14, 1.36), (1.0, 0.3)), ((0.10, 1.45), (1.0, 1.0))]
# V cuts: (z at the centre, z at the sides); each lame tucks LAME_TUCK under the plate above
CHEST_CUT = (1.265, 1.31)
LAME_H = (0.06, 0.055, 0.05)
LAME_TUCK = 0.025
BACK_BOTTOM, BACK_LAME = 1.12, (1.05, 1.145)
# extra push per plate so upper plates sit over lower ones
LAYER = {"pecho": 0.012, "lama0": 0.008, "lama1": 0.004, "lama2": 0.0, "espaldar": 0.006,
         "espaldar_lama": 0.0}
# sculpt on the front of the shell: centre ridge and pectorals (gaussians, metres)
RIDGE = dict(amp=0.016, w=0.018, z=(1.05, 1.47))
PECS = dict(amp=0.03, x=0.075, z=1.39, wx=0.05, wz=0.05, crease=-0.012, crease_z=1.325, crease_w=0.015)
FLARE = 0.004              # lame lower edges stand out a little
GORGET = dict(a=(0, 0.053, 1.45), b=(0, 0.053, 1.555), ref=ap.FRONT, wpref=Vector((1, 0, 0)), sectors=16,
              region={"Neck", "UpperChest"}, rmax=0.09, margin=lambda j, th: (0.02, 0.018, 0.016, 0.016)[j],
              stations=[-0.09, 0.3, 0.65, lambda th: 1.0 - 0.32 * max(0.0, math.cos(math.radians(th)))])
RIVET_R = 0.0065
RIVETS = [(0.085, 1.435), (0.125, 1.33)]           # (|x|, z) on the chest plate, both sides
STRAPS = (1.22, 1.31)
STRAP = (0.012, 0.09, 0.034)    # thickness, length, height
BUCKLE = (0.006, 0.022, 0.040)
OUTLINE = (0.005, 0.0035)       # inverted-hull width: armour, body
# toon tones (sRGB): shadow, mid, light; ramp positions tuned on the review render
TONES = {"acero": ((0.40, 0.42, 0.48), (0.66, 0.68, 0.74), (0.85, 0.87, 0.91)),
         "acero_borde": ((0.55, 0.57, 0.62), (0.78, 0.80, 0.85), (0.92, 0.93, 0.95)),
         "cuero": ((0.22, 0.13, 0.07), (0.40, 0.25, 0.14), (0.52, 0.34, 0.20))}
RAMP = (0.6, 1.05)         # lit value: ambient alone is about 0.55, full sun about 1.9


# ------------------------------------------------------------------ shell from the body

def envelope(body):
    """Smooth radial envelope of the torso around the vertical axis: widest skin per (height, angle),
    dilated and blurred so it never dips into valleys (sternum, spine), never below the skin."""
    n, dz = ENV["sectors"], ENV["dz"]
    nz = int((REGION_Z[1] - REGION_Z[0]) / dz) + 1
    m = body.region(TORSO) & (body.co[:, 2] >= REGION_Z[0]) & (body.co[:, 2] <= REGION_Z[1])
    p = body.co[m]
    x, y = p[:, 0], p[:, 1] - AXIS_Y
    r = np.hypot(x, y)
    ti = (np.arctan2(x, -y) / (2 * np.pi) * n).round().astype(int) % n
    zi = ((p[:, 2] - REGION_Z[0]) / dz).round().astype(int)
    R = np.full((nz, n), -1.0)
    np.maximum.at(R, (zi, ti), r)
    idx = np.arange(n)
    for row in R:                                      # fill empty sectors around each ring
        ok = row > 0
        if ok.sum() >= 2:
            row[~ok] = np.interp(idx[~ok], idx[ok], row[ok], period=n)
    good = np.nonzero((R > 0).all(1))[0]
    for k in range(nz):                                # empty rings take the nearest full one
        if not (R[k] > 0).all():
            R[k] = R[good[np.argmin(np.abs(good - k))]]
    shift = lambda A, a, b: np.roll(np.pad(A, ((abs(a), abs(a)), (0, 0)), mode="edge")  # noqa: E731
                                    [abs(a) + a:abs(a) + a + nz], b, 1)
    D = R.copy()
    da, db = ENV["dilate"]
    for a in range(-da, da + 1):
        for b in range(-db, db + 1):
            D = np.maximum(D, shift(R, a, b))
    k = np.array([1, 4, 6, 4, 1]) / 16.0
    for _ in range(ENV["blur"]):
        D = sum(w * shift(D, a, 0) for a, w in zip(range(-2, 3), k))
        D = sum(w * shift(D, 0, b) for b, w in zip(range(-2, 3), k))
    return np.maximum(D, R)


def radius_at(E, z, th):
    n, dz = ENV["sectors"], ENV["dz"]
    fz = min(max((z - REGION_Z[0]) / dz, 0.0), E.shape[0] - 1.001)
    ft = (th / (2 * math.pi) * n) % n
    z0, t0 = int(fz), int(ft)
    az, at = fz - z0, ft - t0
    t1 = (t0 + 1) % n
    return ((E[z0, t0] * (1 - at) + E[z0, t1] * at) * (1 - az)
            + (E[z0 + 1, t0] * (1 - at) + E[z0 + 1, t1] * at) * az)


def shell_grid(body, ease):
    """Regular quad grid (angle x height) laid on the torso envelope plus ease: even topology keeps the
    toon shading clean (the skin's own triangles made blotches)."""
    E = envelope(body)
    n, dz = GRID["sectors"], GRID["dz"]
    zs = np.arange(REGION_Z[0], REGION_Z[1] + 1e-9, dz)
    bm = bmesh.new()
    rows = []
    for z in zs:
        row = []
        for k in range(n):
            th = 2 * math.pi * k / n
            r = radius_at(E, z, th) + ease
            row.append(bm.verts.new((math.sin(th) * r, AXIS_Y - math.cos(th) * r, z)))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for k in range(n):
            bm.faces.new((a[k], b[k], b[(k + 1) % n], a[(k + 1) % n]))
    bm.normal_update()
    bm.faces.ensure_lookup_table()
    if bm.faces[0].normal.dot(bm.faces[0].calc_center_median() - Vector((0, AXIS_Y, zs[0]))) < 0:
        for f in bm.faces:
            f.normal_flip()
    bm.normal_update()
    return bm


def sculpt(bm):
    """Centre ridge and pectoral swell on the front half, pushed along the normals."""
    r, p = RIDGE, PECS
    g = lambda d, w: math.exp(-(d / w) ** 2)  # noqa: E731
    for v in bm.verts:
        x, y, z = v.co
        if y > SEAM_Y:
            continue
        d = r["amp"] * g(x, r["w"]) * (r["z"][0] <= z <= r["z"][1])
        d += p["amp"] * g(abs(x) - p["x"], p["wx"]) * g(z - p["z"], p["wz"])
        d += p["crease"] * g(abs(x) - p["x"], p["wx"] * 1.4) * g(z - p["crease_z"], p["crease_w"])
        v.co += v.normal * d


# ------------------------------------------------------------------ plane cuts

def all_geom(bm):
    return bm.verts[:] + bm.edges[:] + bm.faces[:]


def cut(bm, co, no, keep_below=True, geom=None):
    """Bisect by a plane; drop the side the normal points to (keep_below) or the other side."""
    bmesh.ops.bisect_plane(bm, geom=geom if geom is not None else all_geom(bm), dist=1e-5,
                           plane_co=Vector(co), plane_no=Vector(no).normalized(),
                           clear_outer=keep_below, clear_inner=not keep_below)


def half(bm, s):
    sv = {v for v in bm.verts if v.co.x * s >= -1e-6}
    return (list(sv) + [e for e in bm.edges if all(v in sv for v in e.verts)]
            + [f for f in bm.faces if all(v in sv for v in f.verts)])


def v_cut(bm, zc, zs, keep_below):
    """Cut along a V: zc on the centre line, zs at HALF_W to each side. Both halves are split first,
    then faces on the dropped side go (clearing one half at a time notched the centre line)."""
    k = (zs - zc) / HALF_W
    for s in (1, -1):
        bmesh.ops.bisect_plane(bm, geom=half(bm, s), dist=1e-5, plane_co=Vector((0, 0, zc)),
                               plane_no=Vector((-s * k, 0, 1)).normalized())
    above = lambda c: c.z > zc + k * abs(c.x)  # noqa: E731
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if above(f.calc_center_median()) == keep_below],
                     context="FACES")


def plate(shell, name, front, bottom=None, top=None, armholes=True):
    """Copy of the shell cut to one plate. bottom/top: (zc, zs) V cuts or plain heights."""
    bm = shell.copy()
    sy = 1 if front else -1
    cut(bm, (0, SEAM_Y + sy * SEAM_OVERLAP, 0), (0, sy, 0), True)
    cut(bm, (0, 0, NECK_FRONT if front else NECK_BACK), (0, 0, 1), True)
    bmesh.ops.bisect_plane(bm, geom=all_geom(bm), dist=1e-5, plane_co=Vector((0, 0, 0)),
                           plane_no=Vector((1, 0, 0)))        # centre line, for the V cuts
    if armholes:
        for (px, pz), (nx, nz) in ARMHOLE:
            for s in (1, -1):
                cut(bm, (s * px, 0, pz), (s * nx, 0, nz), True)
    for zz, below in ((bottom, False), (top, True)):
        if isinstance(zz, tuple):
            v_cut(bm, zz[0], zz[1], below)
        elif zz is not None:
            cut(bm, (0, 0, zz), (0, 0, 1), below)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * LAYER[name]
    if "lama" in name:
        lo = min(v.co.z for v in bm.verts)
        for v in bm.verts:
            if v.is_boundary and v.co.z < lo + 0.02:
                v.co += v.normal * FLARE
    return bm


def gorget(body):
    """High collar as a fitted loft (cleaner than cutting the jagged neck skin)."""
    bm = bmesh.new()
    rings, bands, pole, closed, axis = ap.fit(body, GORGET)
    ap.loft(bm, rings, bands, pole, closed, axis)
    return bm


# ------------------------------------------------------------------ objects

def to_object(bm, name, mats):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def apply_all(ob):
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        for m in list(ob.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)


def harden(ob):
    """Solidify outward with creased rims (lighter edge steel), then Subdivision."""
    sol = ob.modifiers.new("solid", "SOLIDIFY")
    sol.thickness, sol.offset, sol.use_rim = THICK, 1.0, True
    sol.material_offset_rim = 1
    sol.edge_crease_inner = sol.edge_crease_outer = sol.edge_crease_rim = 1.0
    if SUBDIV:
        sub = ob.modifiers.new("sub", "SUBSURF")
        sub.levels = sub.render_levels = SUBDIV
    apply_all(ob)
    for f in ob.data.polygons:
        f.material_index = min(f.material_index, 1)     # rims of lip bands would land on leather
    ob.data.shade_smooth()


def stick(target, origin, direction):
    """Hit point and normal on the target's surface along a ray (world = local here)."""
    ok, loc, nrm, _ = target.ray_cast(Vector(origin), Vector(direction).normalized())
    assert ok, ("ray missed", origin)
    return loc, nrm


def add_box(bm, center, size, mat, out):
    q = out.to_track_quat("X", "Z")
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r["verts"]:
        v.co = q @ Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + center
    for f in {f for v in r["verts"] for f in v.link_faces}:
        f.material_index = mat


def details(plates, mats):
    """Rivets on the chest plate and leather straps over the side seams."""
    bm = bmesh.new()
    for x, z in RIVETS:
        for s in (1, -1):
            loc, nrm = stick(plates, (s * x, -1, z), (0, 1, 0))
            r = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=RIVET_R)
            q = nrm.to_track_quat("Z", "Y")
            for v in r["verts"]:
                v.co = q @ Vector((v.co.x, v.co.y, v.co.z * 0.6)) + loc
            for f in {f for v in r["verts"] for f in v.link_faces}:
                f.material_index = 1
    for z in STRAPS:
        for s in (1, -1):
            loc, nrm = stick(plates, (s, SEAM_Y, z), (-s, 0, 0))
            add_box(bm, loc + nrm * STRAP[0] / 2, STRAP, 2, nrm)
            add_box(bm, loc + nrm * (STRAP[0] + BUCKLE[0] / 2) + Vector((0, -0.015, 0)), BUCKLE, 1, nrm)
    return to_object(bm, "detalles", mats)


def skin_from_body(ob, body_obj, rig):
    """Body weights by nearest face, torso bones only (arm weights by the armpits would drag the plates)."""
    for g in TORSO | {"Neck"}:
        ob.vertex_groups.new(name=g)
    dt = ob.modifiers.new("w", "DATA_TRANSFER")
    dt.object, dt.use_object_transform = body_obj, True
    dt.use_vert_data, dt.data_types_verts = True, {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    dt.layers_vgroup_select_src, dt.layers_vgroup_select_dst = "ALL", "NAME"
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier=dt.name)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig


def copy_body_keys(ob, body_obj, rig):
    """Same-named shape keys for the body's creator keys (Surface Deform bound at rest)."""
    kb = body_obj.data.shape_keys.key_blocks
    names = [k for k in list(pv.KEYS_BODY) + list(pv.KEYS_SEX["m"]) if k in kb]
    rig.data.pose_position = "REST"
    sd = ob.modifiers.new("follow", "SURFACE_DEFORM")
    sd.target = body_obj
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_move_to_index(modifier=sd.name, index=0)
        bpy.ops.object.surfacedeform_bind(modifier=sd.name)
        ob.shape_key_add(name="Basis", from_mix=False)
        for n in names:
            kb[n].value = 1.0
            bpy.context.view_layer.update()
            bpy.ops.object.modifier_apply_as_shapekey(modifier=sd.name, keep_modifier=True)
            k = ob.data.shape_keys.key_blocks[-1]
            k.name, k.value = n, 0.0
            kb[n].value = 0.0
        bpy.ops.object.modifier_remove(modifier=sd.name)
    rig.data.pose_position = "POSE"
    return names


def build(body_obj, rig):
    body = ap.Body(body_obj)
    mats = [toon_mat(n) for n in ("acero", "acero_borde", "cuero")]
    shell = shell_grid(body, EASE)
    sculpt(shell)
    shell.normal_update()
    parts = [("pecho", True, CHEST_CUT, None)]
    top = CHEST_CUT
    for i, h in enumerate(LAME_H):
        bot = (top[0] - h, top[1] - h)
        parts.append(("lama%d" % i, True, bot, (top[0] + LAME_TUCK, top[1] + LAME_TUCK)))
        top = bot
    parts += [("espaldar", False, BACK_BOTTOM, None), ("espaldar_lama", False, BACK_LAME[0], BACK_LAME[1])]
    objs = [to_object(plate(shell, n, f, b, t, armholes=n in ("pecho", "espaldar")), n, mats)
            for n, f, b, t in parts]
    shell.free()
    objs.append(to_object(gorget(body), "gola", mats))
    for ob in objs:
        harden(ob)
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, object=objs[0]):
        bpy.ops.object.join()
    plates = objs[0]
    det = details(plates, mats)
    with bpy.context.temp_override(active_object=plates, selected_editable_objects=[plates, det], object=plates):
        bpy.ops.object.join()
    plates.name = plates.data.name = NAME
    skin_from_body(plates, body_obj, rig)
    keys = copy_body_keys(plates, body_obj, rig)
    print("peto: %d verts, %d tris, %d keys" % (len(plates.data.vertices),
          sum(len(p.vertices) - 2 for p in plates.data.polygons), len(keys)))
    return plates


# ------------------------------------------------------------------ toon look (review render only)

def toon_mat(name):
    dark, mid, light = (tuple(comun.srgb_to_linear(c) for c in t) + (1.0,) for t in TONES[name])
    m = bpy.data.materials.new(name)
    m.diffuse_color = mid
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    emi = nt.nodes.new("ShaderNodeEmission")
    cr = ramp.color_ramp
    cr.interpolation = "CONSTANT"
    cr.elements[0].position, cr.elements[0].color = 0.0, dark
    cr.elements[1].position, cr.elements[1].color = RAMP[0], mid
    cr.elements.new(RAMP[1]).color = light
    nt.links.new(dif.outputs[0], s2r.inputs[0])
    nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], emi.inputs["Color"])
    nt.links.new(emi.outputs[0], out.inputs["Surface"])
    return m


def outline(ob, width):
    """Inverted hull: flipped Solidify shell in a black back-culled material (last slot)."""
    m = bpy.data.materials.get("contorno")
    if m is None:
        m = bpy.data.materials.new("contorno")
        m.use_backface_culling = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (0.01, 0.01, 0.012, 1)
        bsdf.inputs["Roughness"].default_value = 1.0
    ob.data.materials.append(m)
    sol = ob.modifiers.new("contorno", "SOLIDIFY")
    sol.thickness, sol.offset, sol.use_flip_normals = width, 1.0, True
    sol.use_rim = False     # the rim over the body's open borders (crotch, wrists) drew a pale band on the skin
    sol.material_offset = len(ob.data.materials) - 1
    return sol


# ------------------------------------------------------------------ sheet and export

def poke(body_obj, ob):
    """Body vertices (current pose) in front of the armour's inner face, along the body normal."""
    dg = bpy.context.evaluated_depsgraph_get()
    be, ae = body_obj.evaluated_get(dg), ob.evaluated_get(dg)
    bme = be.to_mesh()
    bad = covered = 0
    for v in bme.vertices:
        ho = ae.ray_cast(v.co, v.normal, distance=0.1)
        hi = ae.ray_cast(v.co, -v.normal, distance=0.1)
        do = (ho[1] - v.co).length if ho[0] else None
        di = (hi[1] - v.co).length if hi[0] else None
        if do is None and di is None:
            continue
        covered += 1
        if di is not None and (do is None or di < do):
            bad += 1
    be.to_mesh_clear()
    return bad, covered


def main():
    os.makedirs(ap.OUT, exist_ok=True)
    body_obj, rig = vg.open_sex("m")
    ob = build(body_obj, rig)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    lines = [outline(ob, OUTLINE[0]), outline(body_obj, OUTLINE[1])]
    for md in lines:
        md.show_viewport = False      # render only: the poke check evaluates the viewport stack
    tiles = os.path.join(ap.OUT, "_tiles_peto")
    os.makedirs(tiles, exist_ok=True)
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    body_obj.hide_render = True
    rows = [[ap.tile(rig, rz, "peto " + lab, os.path.join(tiles, "s%d.png" % i), 1.3, 0.75)
             for i, (lab, rz) in enumerate(views)]]
    body_obj.hide_render = False
    line = []
    for i, (lab, fn, rz) in enumerate([("puesto frente", pg.pose_arms_down, 0),
                                       ("puesto tres cuartos", pg.pose_arms_down, -35),
                                       ("puesto espalda", pg.pose_arms_down, 180),
                                       ("brazos arriba", pg.pose_overhead, -35)]):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        print("poke %-20s body verts through / covered: %d / %d" % ((lab,) + poke(body_obj, ob)))
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d.png" % i), 1.22, 1.25))
    rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, SHEET)
    for md in lines:
        md.id_data.modifiers.remove(md)
    ob.data.materials.pop()
    fbx = os.path.join(ap.OUT, NAME + ".fbx")
    ap.export(rig, [ob], fbx)
    ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main()
