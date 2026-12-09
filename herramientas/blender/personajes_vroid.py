"""Human base models (one per sex) from the CC0 VRoid bases.

    blender --background --factory-startup --python personajes_vroid.py [-- m f]

Input: descargas/vroid_base/Base_Male.glb and Base_Female.glb (VRM 0.x saved as
.glb; the VRM extension in its JSON names the morphs and the human bones).
Per sex: drop the uniform, the baked hair and the collider; paint the socks out
of the skin texture (and shrink the female painted bra to a tiny bikini top); turn the model to face -Y, scale it to its height with the
feet on z = 0; Unity Humanoid bone names; VRoid expression keys named after the
VRM groups; creator shape keys made by smooth fields over the existing surface;
FBX with embedded textures to salida/Personajes/humano_X.fbx (+ .blend for the
gallery, textures in salida/Personajes/texturas_X/) and a re-import check.
"""
import json
import math
import os
import re
import struct
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix  # noqa: E402

import comun  # noqa: E402
from personajes import BONES as HUMANOID  # noqa: E402  (Unity Humanoid names)

SRC = os.path.join(DIR, "descargas", "vroid_base")
OUT = os.path.join(DIR, "salida", "Personajes")
SEXES = {"m": dict(src="Base_Male", height=1.80), "f": dict(src="Base_Female", height=1.70)}

# ------------------------------------------------------------------ tuning

# Socks painted in the skin texture: faces below the knee (+ margin, in
# fractions of the height) are searched for dark pixels.
SOCK_ABOVE_KNEE = 0.03      # search limit above the knee joint, x height
SOCK_DARK = 0.40            # sRGB luminance below this is sock
SOCK_GROW = 10              # px grown around the dark pixels (grey rims, anti-aliasing)
SOCK_FEATHER = 6            # px of soft edge
SOCK_COLUMN = (2, 220)      # box radii (u, v) of the column-wise skin fill, px
SOCK_NEAR = (2, 12)         # same, nearest skin rows (wins next to the old sock edge)
SOCK_PRIOR = 0.03           # weight of the mean skin colour where no skin is near
SOCK_DETAIL = (0.86, 1.0)   # sock shading kept as darkening (toe lines), clamped

# Painted bra (female only): it showed through every low neckline of the armour. Shrunk to a tiny
# string bikini top: one triangle over each nipple (the bust peak) and a thin string from its outer
# corner round the sides and back, low enough to stay under the breastplate's armhole and the crop
# top's back plate; nothing between the cups (a plunge window shows the cleavage). The rest of the bra
# is repainted with skin like the socks. Lengths in metres at 1.70 m, on the rest mesh.
BRA_Z = (1.10, 1.47)        # z range of the faces searched for bra pixels (straps reach the shoulder top)
BRA_TONE = -0.06            # sRGB blue minus red above this is bra (white -0.02..0.14); skin -0.46..-0.12
BRA_GROW = 4                # px grown around the bra pixels (anti-aliasing)
BRA_TRI = dict(below=0.036, above=0.040, half=0.036, out=0.004)   # triangle: base this far below the peak
                            # (on the underbust crease), apex this far above it and `out` toward the side; base half width
BRA_RIM = 0.0012            # seam line along the triangle and string edges
BRA_STRING = (0.0045, 1.20, 70)   # string width; its z from the triangle corner down to this by the torso angle (deg)
BRA_AXIS_Y = 0.02           # torso axis y for the angle round the body
BRA_NEAR = (10, 10)         # isotropic near-skin blur (px): the straps run along the columns, a column fill streaks

# Creator keys: unit fields (see fields()) times these strengths. Radial
# fields are fractions of the distance to the bone axis; CHIN in metres at
# 1.70 m (scaled with height).
KEYS_BODY = {
    "Thighs_Thin": {"thighs": -0.15},
    "Thighs_Thick": {"thighs": 0.25},
    "Waist_Narrow": {"waist": -0.12},
    "Waist_Wide": {"waist": 0.18},
    "Belly_Big": {"belly": 0.35},
    "Hips_Narrow": {"hips": -0.10},
    "Hips_Wide": {"hips": 0.18},
    "Glutes_Flat": {"glutes": -0.20},
    "Glutes_Big": {"glutes": 0.30},
    "Shoulders_Narrow": {"shoulders": -0.20},
    "Shoulders_Wide": {"shoulders": 0.40},
    "Arms_Thin": {"upperarms": -0.18, "forearms": -0.15},
    "Arms_Thick": {"upperarms": 0.30, "forearms": 0.22},
    "Weight_Thin": {"torso": -0.10, "thighs": -0.15, "calves": -0.10, "upperarms": -0.15,
                    "forearms": -0.10, "neck": -0.06, "glutes": -0.12},
    "Weight_Heavy": {"torso": 0.18, "belly": 0.25, "thighs": 0.22, "calves": 0.14,
                     "upperarms": 0.25, "forearms": 0.15, "neck": 0.15, "glutes": 0.20, "hips": 0.08},
    "Muscle_High": {"upperarms": 0.25, "forearms": 0.18, "shoulders": 0.35, "thighs": 0.12,
                    "calves": 0.15, "neck": 0.15},
}
KEYS_SEX = {
    "f": {"Bust_Small": {"bust": -0.30}, "Bust_Big": {"bust_big": 1.0}, "Bust_Lift": {"bust_lift": 1.0}},
    "m": {"Chest_Big": {"pecs_m": 0.30}},
}
EXTRA_SEX = {   # added to the shared keys per sex
    "f": {"Weight_Heavy": {"bust": 0.15}, "Muscle_High": {"pecs": 0.08}},
    "m": {"Weight_Heavy": {"pecs_m": 0.10}, "Muscle_High": {"pecs_m": 0.24}},     # pecs_m: the man's flat plate (2026-12-07; was the round "pecs" 0.10 / 0.35)
}
KEYS_FACE = {
    "Jaw_Wide": {"jaw": 0.15},
    "Chin_Long": {"chin": 1.0},
    "Eyes_Big": {"eyes": 0.15},
    "Nose_Big": {"nose": 0.35},
    "Nose_Small": {"nose": -0.30},
    "Face_Round": {"cheeks": 0.14, "chin": -0.35},
}
CHIN = 0.010                # m of chin drop at value 1 (1.70 m body)

# Bust_Big (2026-11-23, docs/investigacion/busto_proporciones.md §4 and §6): not a scale about the bust centre but a
# new mass. Each bust vertex goes, along its direction from a point behind the nipple, onto an ellipsoid set in front
# of the chest (bigger than its base, so it overhangs the fold and passes the torso at the sides); the inner sides are
# pressed flat against the midline (closed cleavage, never crossing); the blend fades to zero on the base edge (fold,
# sternum, armpit, collarbone side), which stays put. Metres at 1.70 m, scaled with the height.
BUST = dict(
    inner=0.008,             # base edge this far from the midline
    out=0.085, up=0.100, low=0.050,   # base radii from the nipple: toward the armpit, the collarbone, the fold
    edge_in=0.15, edge_out=0.5, edge_up=0.6, edge_low=0.3,   # share of the base radius over which the new shape
                             # blends into the chest, by direction: short inside (the inner side reaches the midline:
                             # the cleavage closes), long elsewhere: above and toward the armpit it grows out of the
                             # chest (not a ball stuck on it); short at the fold: a round underside into a crease
    back=0.020,              # the directions are taken from this far behind the nipple (less: rounder front, more
                             # stretched nipple)
    back_squash=0.25,        # share kept of a backward direction (side of the torso): no crumpled skin behind
    rx=0.082, ry=0.115, rz_up=0.085, rz_low=0.090,   # ellipsoid radii: sideways, forward, up, down (fuller below)
    ahead=0.0,               # its centre this far in front of the sternum surface (at 2 cm the underside was a flat
                             # shelf back to the fold; level with it, the back of the mass rests on the torso)
    shift=0.006,             # and this far out from the nipple's line
    sag=0.020,               # and this far below the nipple (gravity: the nipple drops, the mass rests on the fold)
    tilt=8.0, droop=8.0,     # degrees the axis turns outward and down (big busts point a little out and down)
    lean=0.35,               # the upper half sheared back to the chest (m back per m up): a slope, not a shelf
                             # (0.7 sank the top inside the small rest bust: its skin stayed on top, the big one
                             # bulged out under it like clay stuck on, with a folded seam)
    fillet=0.008,            # m of the soft edge where the grown shape lies down on the old skin
    rest_gap=0.002,          # where it meets the torso skin round it, it rests this far in front of it
    side_fade=0.08,          # m over which the growth fades toward the back, on the side of the torso (3 cm left a
                             # groove there once the mesh was dense enough to show it)
    relax=40,
    seam=20,                 # smoothing rounds of the finished shape along the seam with the chest                # smoothing passes of the displacement toward the armpit
    midline=0.0015, press=0.004,   # inner sides pressed against x = midline, softly over `press`
)
BUST_DENSE = 1.25           # region densified before the keys (densify_bust), in base radii
BUST_DENSE_LOW = 2.6        # and its lower radius times this: the bigger maximum hangs past the v9's region, and its
                            # underside was made of the torso's coarse faces (flat facets, folds at the fold)
BUST_CUTS = 2               # cuts per edge there: each face becomes (cuts + 1)^2
BUST_PHONG = 0.0            # Phong tessellation shape factor of the new vertices (0 flat, 1 full)
BUST_TAUBIN = 10            # Taubin smoothing rounds over the cut region (each: +0.5 then -0.53)
# Bust_Big by solids ("method 2", 2026-11-23; masculino_musculo.py does the man's torso this way): per side one drop
# (an ellipsoid fuller below) is a signed distance field smooth-unioned with the chest (wide above and toward the
# armpit: it grows out of the chest, no clay stuck on; hard at the fold: a crease) and cut at the midline (closed
# cleavage, never crossing). Each skin vertex marches out until it leaves the union, along its normal bent toward the
# radial direction from behind the drop (the plain normal of the torso under the fold missed the underside).
BUST_METHOD = "solids"      # "solids" or "ellipsoid" (BUST above), to compare
SOLID = dict(
    # v9 (2026-11-24): fitted side by side to the author's reference sculpt (a round globe, not a stretched drop)
    shift=-0.004, ahead=-0.001, sag=0.024,   # drop centre from the nipple: out, ahead of the sternum's front, down
    rx=0.066, ry=0.096, rz_up=0.066, rz_low=0.066,   # radii: sideways, forward, up, down (at 100 %, 1.70 m)
    tilt=11.0, droop=28.0,   # degrees the axis turns outward and down
    k_up=0.045, k_out=0.045, k_front=0.040, k_in=0.010, k_low=0.012,   # smooth-union radius by direction
    midline=0.0015, mid_k=0.003, mid_soft=0.012,   # cut at the midline; the union hardens within mid_soft of it
    back=0.050, aim=0.040,   # the radial directions come from this far behind the drop centre and this far above it
                             # (from level, the nipple rose to the drop's upper front instead of its tip)
    radial=0.55,             # share of the radial direction in the march (0: plain normal)
    nblur=12,                # rounds of normal blurring before the march
    step=0.0004, reach=0.16, blur=3,
    taubin=12, taubin_full=0.015,   # Taubin rounds on the finished shape, full strength where it moved this far
)
# Bust_Lift by solids: the drop a supporting garment makes (higher, rounder, gathered in, little sag) minus the plain
# one, both at 100 %: Big 1 + Lift 1 is the lifted solid exactly. Unity should drive it as support x Bust_Big (at Big 0
# it would push the small bust in).
SOLID_LIFT = dict(sag=0.006, shift=0.002, droop=0.0, tilt=5.0, rz_up=0.080, rz_low=0.074, ry=0.122, aim=0.020,
                  k_up=0.050)
# The creator's "Busto" bar (2026-11-24, docs/borradores/busto_barra_relevo.md): an even growth from Bust_Small to
# Bust_Max, the v9 drop 1.3 times bigger. Each in-between is a solid of its own (the drop lerped from one fitted to
# the rest bust to the maximum's), not a share of the maximum: skin the drop does not reach stays put. Unity blends
# the two neighbouring keys of the chain by projection (HumanBody.BustChain). Bust_Big (v9) stays for the garments.
BUST_MAX_OVER = dict(size=1.3, mid_k=0.016, mid_soft=0.020, mid_exp=True)   # mid_*: a round cleavage edge at 100
BUST_REST_DROP = dict(shift=-0.0075, ahead=-0.0401, sag=0.0015, rx=0.0546, ry=0.058, rz_up=0.0659, rz_low=0.042,
                      tilt=25.0, droop=0.4623)   # fitted to the rest bust (least squares on what Bust_Small moves)
BUST_STEPS = (("Bust_15", 0.15), ("Bust_35", 0.35), ("Bust_55", 0.55), ("Bust_75", 0.75))   # name, share rest->max
BUST_STEP_RADIAL = 0.8      # the in-betweens march more radially: with 0.55 belly skin climbed onto the underside
                            # and folded there (a line under each breast at 60)
BUST_FOLD_DEG = 25          # fold_fix smooths the skin a key folds sharper than this (degrees) ...
BUST_FOLD_ROUNDS = 60       # ... in at most this many rounds
BUST_NORMAL_SOFT = 0.008    # m over which VRoid's custom normals fade out under the bust keys (auto_normals_under)
BELLY_ROUNDS = 60           # Taubin rounds along the normal over the belly under the bust (belly_smooth) ...
BELLY_MAX = 0.003           # ... moving no vertex more than this (m)
# Bust_Lift (the garment's support, 0..1): lifts, gathers toward the middle and fills the top. Its own base, wider
# below than Bust_Big's, so the lifted fold stretches the skin under it smoothly.
LIFT = dict(up=0.030, gather=0.020, fill=0.012, p=1.5, out=0.090, top=0.12, low=0.085)


# ------------------------------------------------------------------ input

def read_gltf_json(path):
    with open(path, "rb") as f:
        data = f.read()
    n = struct.unpack_from("<I", data, 12)[0]
    return json.loads(data[20:20 + n])


def import_base(sex):
    comun.reset_scene()
    for coll in (bpy.data.armatures, bpy.data.images):
        for b in list(coll):
            coll.remove(b)
    path = os.path.join(SRC, SEXES[sex]["src"] + ".glb")
    bpy.ops.import_scene.gltf(filepath=path)
    j = read_gltf_json(path)
    objs = list(bpy.context.scene.objects)
    arm = next(o for o in objs if o.type == "ARMATURE")
    face = next(o for o in objs if o.type == "MESH" and o.data.shape_keys)
    body = next(o for o in objs if o.type == "MESH" and o.parent == arm and o is not face)
    for o in objs:     # VRM collider spheres and the spring-bone empties
        if o not in (arm, face, body):
            bpy.data.objects.remove(o)
    return j, arm, face, body


def name_keys(face, j):
    """target_N -> VRoid morph names, then the VRM preset names where a group
    binds a single morph. Returns the names of no-op keys removed."""
    mi = next(i for i, m in enumerate(j["meshes"]) if any(p.get("targets") for p in m["primitives"]))
    m = j["meshes"][mi]
    names = (m.get("extras") or m["primitives"][0]["extras"])["targetNames"]
    raw = [re.sub(r"^M_[FM]\d\d_\d\d\d_\d\d_", "", n.split(".", 1)[1]) for n in names]
    for g in j["extensions"]["VRM"]["blendShapeMaster"]["blendShapeGroups"]:
        binds = [b for b in g["binds"] if b["mesh"] == mi]
        if len(binds) == 1:
            raw[binds[0]["index"]] = g["name"]
    kbs = face.data.shape_keys.key_blocks
    assert len(kbs) == len(raw) + 1, (len(kbs), len(raw))
    for kb, n in zip(kbs[1:], raw):
        kb.name = n
    base = np.array([v.co for v in kbs[0].data])
    dropped = []
    for kb in list(kbs[1:]):
        if np.abs(np.array([v.co for v in kb.data]) - base).max() < 1e-6:
            dropped.append(kb.name)
            face.shape_key_remove(kb)
    return dropped


def strip_body(body):
    """Delete uniform (CLOTH) and baked hair (HAIR) faces of the body mesh."""
    me = body.data
    drop = {i for i, m in enumerate(me.materials) if "CLOTH" in m.name or "HAIR" in m.name}
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in drop], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    names = [me.materials[i].name for i in sorted(drop)]
    for i in sorted(drop, reverse=True):
        me.materials.pop(index=i)
    return names


def fix_bones(arm, meshes, j):
    """J_Bip_* -> Unity Humanoid names (from the VRM humanoid map), bust bones
    kept; every other bone (skirt, *_end) removed, its weights moved to the
    nearest kept ancestor."""
    nodes = j["nodes"]
    ren = {nodes[b["node"]]["name"]: b["bone"][0].upper() + b["bone"][1:]
           for b in j["extensions"]["VRM"]["humanoid"]["humanBones"]}
    for s, side in (("L", "Left"), ("R", "Right")):
        for i in (1, 2):
            ren["J_Sec_%s_Bust%d" % (s, i)] = "%sBust%d" % (side, i)
    keep = set(ren) | {"Root"}
    drop = [b.name for b in arm.data.bones if b.name not in keep]
    moved = 0
    for name in drop:
        b = arm.data.bones[name].parent
        while b.name not in keep:
            b = b.parent
        for o in meshes:
            vg = o.vertex_groups.get(name)
            if vg is None:
                continue
            tg = o.vertex_groups.get(b.name) or o.vertex_groups.new(name=b.name)
            for v in o.data.vertices:
                for g in v.groups:
                    if g.group == vg.index and g.weight > 0:
                        tg.add([v.index], g.weight, "ADD")
                        moved += 1
            o.vertex_groups.remove(vg)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for name in drop:
        arm.data.edit_bones.remove(arm.data.edit_bones[name])
    bpy.ops.object.mode_set(mode="OBJECT")
    for old, new in ren.items():
        if old in arm.data.bones:            # no bust bones on the male
            arm.data.bones[old].name = new   # renames the vertex groups too
    return drop, moved


def merge(face, body, name):
    for o in bpy.context.scene.objects:
        o.select_set(o in (face, body))
    bpy.context.view_layer.objects.active = face    # the one with shape keys
    bpy.ops.object.join()
    face.name = face.data.name = name
    return face


def place(arm, obj, height):
    """Face -Y (VRoid looks +Y after the glTF import), feet on z = 0, origin
    between the feet, top of the head at `height`. Baked into the data."""
    rz = Matrix.Rotation(math.pi, 4, "Z")
    co = np.array([rz @ v.co for v in obj.data.vertices])
    lo, hi = co[:, 2].min(), co[:, 2].max()
    feet = co[co[:, 2] < lo + 0.06 * (hi - lo)]
    cx = (feet[:, 0].min() + feet[:, 0].max()) / 2
    cy = (feet[:, 1].min() + feet[:, 1].max()) / 2
    transform(arm, obj, Matrix.Scale(height / (hi - lo), 4) @ Matrix.Translation((-cx, -cy, -lo)) @ rz)


def transform(arm, obj, m):
    """Bake m into the mesh (with its shape keys) and the armature rest."""
    obj.data.transform(m, shape_keys=True)
    arm.data.transform(m)
    # Armature.transform() moves the rest bones but leaves the evaluated pose
    # stale (still the imported size and facing); the FBX exporter writes bone
    # nodes from that pose, so Unity skinned the mesh at the old size. An edit
    # mode round trip rebuilds the pose from the new rest.
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    for pb in arm.pose.bones:
        assert (pb.head - pb.bone.head_local).length < 1e-5, ("stale pose", pb.name, tuple(pb.head))


def foot_holes(obj, arm):
    """Open edges below the ankles (a hole left by the deleted shoes)."""
    ankle = max(arm.data.bones[s + "Foot"].head_local.z for s in ("Left", "Right"))
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    n = sum(1 for e in bm.edges if e.is_boundary and all(v.co.z < ankle for v in e.verts))
    bm.free()
    return n


# ------------------------------------------------------------------ textures

def box(a, r, axis):
    """Box blur (mean over 2r+1) along one axis, zero outside."""
    a = np.moveaxis(a, axis, 0)
    pad = [(r + 1, r)] + [(0, 0)] * (a.ndim - 1)
    c = np.cumsum(np.pad(a, pad), axis=0)
    return np.moveaxis((c[2 * r + 1:] - c[:-2 * r - 1]) / (2 * r + 1), 0, axis)


def blur(a, ru, rv):
    """Near-Gaussian blur (three box passes); image arrays are [v, u, ...]."""
    for _ in range(3):
        a = box(box(a, ru, 1), rv, 0)
    return a


def grow(mask, r):
    return blur(mask.astype(np.float32), r, r) > 1e-6


def raster(mask, uv, P=None, co=None):
    """Mark pixels whose centres fall inside the UV triangle (pixel space); with P, also write the
    position (barycentric mix of the triangle's corners co, 3 x 3) of each covered pixel."""
    lo = np.floor(uv.min(0)).astype(int)
    hi = np.ceil(uv.max(0)).astype(int)
    h, w = mask.shape
    x0, y0 = max(lo[0], 0), max(lo[1], 0)
    x1, y1 = min(hi[0] + 1, w), min(hi[1] + 1, h)
    if x0 >= x1 or y0 >= y1:
        return
    xs, ys = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
    (ax, ay), (bx, by), (cx, cy) = uv
    d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(d) < 1e-12:
        return
    l1 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / d
    l2 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / d
    inside = (l1 >= -1e-3) & (l2 >= -1e-3) & (1 - l1 - l2 >= -1e-3)
    mask[y0:y1, x0:x1] |= inside
    if P is not None:
        P[y0:y1, x0:x1][inside] = np.stack((l1, l2, 1 - l1 - l2), -1)[inside] @ co


def spread(P, n):
    """Carry the pixel positions (nan = none) n pixels out into the texture margins."""
    P = P.copy()
    for _ in range(n):
        bad = np.isnan(P[..., 0])
        acc, cnt = np.zeros_like(P), np.zeros(P.shape[:2], np.float32)
        for ax in (0, 1):
            for d in (1, -1):
                q = np.roll(P, d, axis=ax)
                ok = ~np.isnan(q[..., 0])
                acc[ok] += q[ok]
                cnt += ok
        new = bad & (cnt > 0)
        P[new] = acc[new] / cnt[new][:, None]
    return P


def base_image(mat):
    return next(n.image for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image
                and "nml" not in n.image.name)


def skin_fill(rgb, known, mean, near=SOCK_NEAR):
    """Skin colour everywhere from the known skin pixels: column-wise (keeps the side shading), the
    nearest skin rows winning where they exist (seamless edge), the mean where nothing is near."""
    k = known.astype(np.float32)
    num = blur(rgb * k[..., None], *SOCK_COLUMN)
    den = blur(k, *SOCK_COLUMN)
    far = (num + SOCK_PRIOR * mean) / (den + SOCK_PRIOR)[..., None]
    num = blur(rgb * k[..., None], *near)
    den = blur(k, *near)
    return (num + SOCK_PRIOR * far) / (den + SOCK_PRIOR)[..., None]


def paint_socks(obj, arm, name, tex_dir):
    """Repaint the black socks of the body skin texture with skin: column-wise
    fill from the shin above (keeps the leg's side shading), mean skin where no
    shin is near (feet), the sock's own darker lines kept faintly, soft edge."""
    me = obj.data
    mi = next(i for i, m in enumerate(me.materials) if m.name.endswith("Body_00_SKIN"))
    mat = me.materials[mi]
    src = base_image(mat)
    w, h = src.size
    px = np.empty(w * h * 4, np.float32)
    src.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    knee = max(arm.data.bones[s + "LowerLeg"].head_local.z for s in ("Left", "Right"))
    limit = knee + SOCK_ABOVE_KNEE * max(v.co.z for v in me.vertices)
    leg = np.zeros((h, w), bool)
    other = np.zeros((h, w), bool)
    uvs = me.uv_layers.active.data
    me.calc_loop_triangles()
    size = np.array([w, h], float)
    for t in me.loop_triangles:
        if t.material_index != mi:
            continue
        zc = sum(me.vertices[v].co.z for v in t.vertices) / 3
        uv = np.array([uvs[lp].uv for lp in t.loops]) * size
        raster(leg if zc < limit else other, uv)
    rgb = px[..., :3]
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    area = grow(leg, 6) & ~other           # leg faces and their texture margin
    dark = area & (lum < SOCK_DARK)
    sock = grow(dark, SOCK_GROW) & area
    known = leg & ~grow(dark, SOCK_GROW + 4) & (lum > 0.55)
    assert dark.sum() > 1000 and known.sum() > 1000, (int(dark.sum()), int(known.sum()))
    mean = rgb[known].mean(0)
    fill = skin_fill(rgb, known, mean)
    d = dark.astype(np.float32)
    local = blur(lum * d, 8, 8) / np.maximum(blur(d, 8, 8), 1e-6)
    ratio = np.where(dark, np.clip(lum / np.maximum(local, 1e-6), *SOCK_DETAIL), 1.0)
    # only deep inside the sock: its shaded rim would leave a line on the skin
    inner = 1 - np.clip(blur(grow(~dark, SOCK_GROW).astype(np.float32), 6, 6), 0, 1)
    fill = fill * (1 - (1 - ratio) * inner)[..., None]
    alpha = np.clip(blur(grow(sock, SOCK_FEATHER).astype(np.float32), SOCK_FEATHER, SOCK_FEATHER) * 1.5, 0, 1)
    alpha = np.maximum(alpha, sock)[..., None]
    out = px.copy()
    out[..., :3] = rgb * (1 - alpha) + fill * alpha
    img = bpy.data.images.new(name + "_piel", w, h, alpha=True)
    img.pixels.foreach_set(out.ravel())
    img.filepath_raw = os.path.join(tex_dir, name + "_piel.png")
    img.file_format = "PNG"
    img.save()
    img.pack()
    for n in mat.node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image == src:
            n.image = img
    return dict(sock_px=int(sock.sum()), skin_ref_px=int(known.sum()),
                mean_skin=tuple(round(float(c), 3) for c in mean))


def paint_bra(obj, name):
    """Female skin texture (already sock-painted): the painted bra becomes a tiny string bikini top
    (BRA_TRI over each nipple, BRA_STRING round the back), the rest of it skin (skin_fill, as the
    socks). Shapes are drawn by each pixel's rest position, anti-aliased, with a seam line."""
    me = obj.data
    mi = next(i for i, m in enumerate(me.materials) if m.name.endswith("Body_00_SKIN"))
    img = base_image(me.materials[mi])
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    P = np.full((h, w, 3), np.nan, np.float32)
    region = np.zeros((h, w), bool)
    other = np.zeros((h, w), bool)
    uvs = me.uv_layers.active.data
    me.calc_loop_triangles()
    size = np.array([w, h], float)
    skin_v = set()
    for t in me.loop_triangles:
        if t.material_index != mi:
            continue
        skin_v.update(t.vertices)
        co = np.array([me.vertices[v].co for v in t.vertices])
        uv = np.array([uvs[lp].uv for lp in t.loops]) * size
        if BRA_Z[0] < co[:, 2].mean() < BRA_Z[1]:
            raster(region, uv, P, co)
        else:
            raster(other, uv)
    rgb = px[..., :3]
    area = grow(region, 6) & ~other
    bra = area & (rgb[..., 2] - rgb[..., 0] > BRA_TONE)
    cover = grow(bra, BRA_GROW) & area
    known = region & ~grow(bra, BRA_GROW + 4)
    assert bra.sum() > 1000 and known.sum() > 1000, (int(bra.sum()), int(known.sum()))
    mean = rgb[known].mean(0)
    fill = skin_fill(rgb, known, mean, BRA_NEAR)
    alpha = np.clip(blur(grow(cover, SOCK_FEATHER).astype(np.float32), SOCK_FEATHER, SOCK_FEATHER) * 1.5, 0, 1)
    alpha = (np.maximum(alpha, cover) * ~other)[..., None]
    out = rgb * (1 - alpha) + fill * alpha
    # the bikini, by rest position: signed distance (m, < 0 inside) to the two triangles and the string
    Q = spread(P, 12)
    x, y, z = Q[..., 0], Q[..., 1], Q[..., 2]
    ok = ~np.isnan(x)
    x, y, z = (np.where(ok, c, 0.0) for c in (x, y, z))
    pix = float(np.nanmedian(np.linalg.norm(P[:, 1:] - P[:, :-1], axis=-1)))   # m per pixel
    V = np.array([me.vertices[i].co for i in sorted(skin_v)])
    sd = np.full((h, w), 1.0, np.float32)
    st = BRA_TRI
    peaks, corners = [], []
    for s in (1, -1):
        near = V[(s * V[:, 0] > 0.03) & (s * V[:, 0] < 0.12) & (V[:, 2] > 1.15) & (V[:, 2] < 1.32)]
        pk = near[np.argmin(near[:, 1])]        # frontmost point of the bust (faces -Y)
        peaks.append(tuple(round(float(c), 3) for c in pk))
        tri = [(-st["half"], -st["below"]), (st["half"], -st["below"]), (st["out"], st["above"])]
        u, v = s * x - abs(pk[0]), z - pk[2]
        d = np.full((h, w), -1.0, np.float32)
        for (ax_, az), (bx, bz) in zip(tri, tri[1:] + tri[:1]):
            ex, ez = bx - ax_, bz - az
            ln = math.hypot(ex, ez)
            d = np.maximum(d, (ez * (u - ax_) - ex * (v - az)) / ln)   # corners counter-clockwise: > 0 outside
        side = (s * x > 0) & (y < BRA_AXIS_Y)
        sd = np.where(side, np.minimum(sd, d), sd)
        corners.append((abs(pk[0]) + st["half"], pk[2] - st["below"]))
    ang = np.degrees(np.arctan2(np.abs(x), BRA_AXIS_Y - y))
    # the outer base corner's angle round the body, from the pixels there (the string starts at it)
    corners = [(float(ang[ok & (y < BRA_AXIS_Y) & (np.abs(np.abs(x) - cx) < 0.002) & (np.abs(z - cz) < 0.002)].mean()), cz)
               for cx, cz in corners]
    a0 = min(a for a, _ in corners)
    zc = sum(c for _, c in corners) / 2
    wid, z_end, a_end = BRA_STRING
    k = np.clip((ang - a0) / (a_end - a0), 0, 1)
    zs_ = zc + (z_end - zc) * k * k * (3 - 2 * k)
    sd = np.minimum(sd, np.where(ang > a0 - 2, np.abs(z - zs_) - wid / 2, 1.0))
    cov = (np.clip(0.5 - sd / pix, 0, 1) * ok * ~other)[..., None]
    rim = np.clip(0.5 - (np.abs(sd + BRA_RIM / 2) - BRA_RIM / 2) / pix, 0, 1)[..., None] * cov
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    cloth = rgb[bra].mean(0)
    seam = rgb[bra & (lum < np.percentile(lum[bra], 8))].mean(0)
    shade = (fill @ np.array([0.2126, 0.7152, 0.0722], np.float32)) / float(mean @ np.array([0.2126, 0.7152, 0.0722]))
    fabric = np.where(bra[..., None], rgb, cloth * np.clip(shade, 0.85, 1.05)[..., None])
    out = out * (1 - cov) + fabric * cov
    out = out * (1 - rim) + seam * rim
    px[..., :3] = out
    img.pixels.foreach_set(px.ravel())
    img.save()
    img.unpack(method="REMOVE")     # pack() keeps old packed data: drop it and pack the saved file
    img.reload()
    img.pack()
    return dict(bra_px=int(bra.sum()), bikini_px=int((cov > 0.5).sum()), peaks=peaks,
                corner_deg=[round(a, 1) for a, _ in corners], m_per_px=round(pix, 5))


def to_principled(mat):
    """The glTF import builds unlit (emission) VRoid materials, which the FBX
    exporter cannot read: rebuild them as Principled with the same texture
    as Base Color (+ its alpha where the original used it)."""
    nt = mat.node_tree
    tex = next(n for n in nt.nodes if n.type == "TEX_IMAGE" and n.image and "nml" not in n.image.name)
    img = tex.image
    alpha = any(lk.from_node == tex and lk.from_socket.name == "Alpha" for lk in nt.links)
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    if alpha:
        nt.links.new(t.outputs["Alpha"], bsdf.inputs["Alpha"])
    bsdf.inputs["Roughness"].default_value = 0.9
    bsdf.inputs["Specular IOR Level"].default_value = 0.1
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])


def save_textures(obj, tex_dir):
    """Write every used image next to the FBX under its own name (the
    exporter embeds packed images keyed by file path)."""
    imgs = {n.image for m in obj.data.materials for n in m.node_tree.nodes
            if n.type == "TEX_IMAGE" and n.image}
    for img in imgs:
        if img.filepath_raw.startswith(tex_dir):
            continue
        path = os.path.join(tex_dir, re.sub(r"[^\w.-]", "_", img.name) + ".png")
        with open(path, "wb") as f:
            f.write(img.packed_file.data)
        img.filepath_raw = path
    return sorted(i.name for i in imgs)


# ------------------------------------------------------------------ creator keys

# The man's pec plate (author 2026-12-07: the heavy man's pecs read as a bust under a fitted bodice: «pectoral plano y menor»). The old
# field scaled the chest forward by its own depth, so the round mound and the nipple grew; the plate moves one flat patch forward
# by PEC_PLATE_M x the key's coefficient, with a firm lower edge (the pec line) and a soft upper one into the collarbone. Metres of
# the 1.80 m man, scaled by height.
PEC_PLATE_M = 0.05           # forward travel at coefficient 1 (Chest_Big 0.30 -> 15 mm)
PEC_PLATE_HALF_W = 0.105     # plateau half width (x) ...
PEC_PLATE_EDGE_W = 0.055     # ... and its side falloff toward the armpit
PEC_PLATE_LOW = -0.075       # plateau bottom under the UpperChest head (z) ...
PEC_PLATE_LOW_EDGE = 0.022   # ... falling to nothing over this (the pec's lower line)
PEC_PLATE_TOP = 0.025        # plateau top over the UpperChest head ...
PEC_PLATE_TOP_EDGE = 0.07    # ... blending into the collarbones over this
PEC_PLATE_MID = 0.012        # the sternum line stays this much behind the plateau (a shallow groove between the two plates)
PEC_PLATE_MID_W = 0.018


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def gauss(x, mu, sig):
    return np.exp(-0.5 * ((x - mu) / sig) ** 2)


def twins(P):
    """Group index of each vertex among those at the same spot: VRoid splits the body into parts whose seams are
    pairs of coincident vertices; whatever moves one of a pair must move the other alike, or the seam opens."""
    return np.unique(np.round(P / 1e-5).astype(np.int64), axis=0, return_inverse=True)[1].ravel()


def same_at_seams(D, g):
    """D averaged within each group of coincident vertices (see twins)."""
    acc = np.zeros((g.max() + 1, D.shape[1]))
    np.add.at(acc, g, D)
    return (acc / np.bincount(g)[:, None])[g]


def densify_bust(obj, arm, H):
    """The VRoid bust has ~160 vertices a side, fine at rest but faceted once Bust_Big doubles its size: cut each
    edge of the bust faces (base region a bit enlarged) into BUST_CUTS + 1 (weights, UVs and the face
    keys are interpolated by bmesh). Before the creator keys, so every key is built on the dense mesh."""
    k, B = H / 1.70, BUST
    me = obj.data
    P = np.array([v.co for v in me.vertices])
    x, y, z = P.T
    front = y < arm.data.bones["UpperChest"].head_local.y
    gi = {obj.vertex_groups[n].index for n in ("LeftUpperArm", "RightUpperArm", "LeftShoulder", "RightShoulder")}
    armw = np.array([sum(g.weight for g in v.groups if g.group in gi) for v in me.vertices])
    front &= armw < 0.02          # not the armpit: its irregular faces crumpled once cut
    inside = np.zeros(len(P), bool)
    for s in (1, -1):
        near = (s * x > 0.03 * k) & (s * x < 0.12 * k) & (z > 1.15 * k) & (z < 1.32 * k) & front
        i = np.flatnonzero(near)[np.argmin(y[near])]
        du, dv = s * x - s * x[i], z - z[i]
        u = du / np.where(du > 0, B["out"] * k, s * x[i])
        v = dv / np.where(dv > 0, B["up"] * k, B["low"] * k * BUST_DENSE_LOW)
        inside |= (u * u + v * v < BUST_DENSE ** 2) & front
    return densify_region(obj, inside, BUST_CUTS)


def nipple_tips(P, H):
    """Per side (sign, vertex index) of the nipple: the frontmost vertex of the bust at rest."""
    k = H / 1.70
    tips = []
    for s in (1, -1):
        near = (s * P[:, 0] > 0.03 * k) & (s * P[:, 0] < 0.12 * k) & (P[:, 2] > 1.15 * k) & (P[:, 2] < 1.32 * k)
        tips.append((s, np.flatnonzero(near)[np.argmin(P[near, 1])]))
    return tips


def densify_nipple(obj, H):
    """One more cut round around each nipple (NIPPLE["dense_r"] at rest): the big bust spreads the skin about 3 times,
    and a nipple of fixed size needs vertices there at every size. After densify_bust, before the keys."""
    P = np.array([v.co for v in obj.data.vertices])
    inside = np.zeros(len(P), bool)
    for s, i in nipple_tips(P, H):
        inside |= (np.linalg.norm(P - P[i], axis=1) < NIPPLE["dense_r"]) & (s * P[:, 0] > 0)
    # no smoothing: the bust pass already took VRoid's ripples, and smoothing inside a fixed rim left a crease line
    return densify_region(obj, inside, NIPPLE["dense_cuts"], taubin=0, split_rim=True)


def nipple_smooth_normals(me, P, N, H, rounds=8):
    """The bust keys push each vertex partly along its normal; on the rim of densify_nipple the normals are uneven
    (cut and uncut faces meet) and a crease line showed from bar ~35. Averaged with the neighbours there."""
    E = np.array([e.vertices[:] for e in me.edges])
    near = np.zeros(len(P), bool)
    for s, i in nipple_tips(P, H):
        near |= (np.linalg.norm(P - P[i], axis=1) < NIPPLE["dense_r"] * 1.4) & (s * P[:, 0] > 0)
    deg = np.bincount(E.ravel(), minlength=len(P)).astype(float)[:, None]
    N = N.copy()
    for _ in range(rounds):
        acc = np.zeros_like(N)
        np.add.at(acc, E[:, 0], N[E[:, 1]])
        np.add.at(acc, E[:, 1], N[E[:, 0]])
        avg = (N + acc) / (1 + deg)
        N[near] = avg[near] / np.linalg.norm(avg[near], axis=1, keepdims=True)
    return N


def densify_region(obj, inside, cuts, taubin=BUST_TAUBIN, split_rim=False):
    """Cuts every edge of the faces whose vertices are all inside into cuts + 1 (weights, UVs and the face keys are
    interpolated by bmesh), then smooths the region with its rim and UV seams fixed (taubin rounds)."""
    me = obj.data
    P = np.array([v.co for v in me.vertices])
    # the smooth surface the shading showed: Phong tessellation over the original triangles and vertex normals
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    from mathutils.geometry import barycentric_transform
    me.calc_loop_triangles()
    tris = np.array([t.vertices[:] for t in me.loop_triangles])
    N0 = np.array([v.normal for v in me.vertices])
    bvh = BVHTree.FromPolygons(P.tolist(), tris.tolist())
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    faces = [f for f in bm.faces if all(inside[v.index] for v in f.verts)]
    edges = list({e for f in faces for e in f.edges if not e.is_boundary})   # a cut seam edge has no twin vertex
    n0 = len(bm.verts)
    # flat cuts put the new vertices on the old flat triangles (faceted, wavy shading; smooth=1 left lumps): each
    # goes from its flat spot onto the Phong surface, in the basis and in every shape key layer alike
    bmesh.ops.subdivide_edges(bm, edges=edges, cuts=cuts, use_grid_fill=True, smooth=0.0)
    if split_rim:   # the faces just outside got the cut points on their edges: as n-gons they shaded a crease line
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], quad_method="BEAUTY",
                              ngon_method="BEAUTY")
    bm.verts.ensure_lookup_table()
    shapes = list(bm.verts.layers.shape.values())
    for vt in bm.verts[n0:]:
        loc, _, ti, _ = bvh.find_nearest(vt.co)
        c3 = tris[ti]
        wts = barycentric_transform(loc, *(Vector(P[j]) for j in c3), Vector((1, 0, 0)), Vector((0, 1, 0)),
                                    Vector((0, 0, 1)))
        q = np.array(loc)
        ph = sum(wi * (q - ((q - P[j]) @ N0[j]) * N0[j]) for wi, j in zip(wts, c3))
        off = Vector(BUST_PHONG * (ph - q))
        vt.co += off
        for L in shapes:
            vt[L] += off
    # VRoid's bust has small ripples its custom normals hid; the cuts drop those normals, so the ripples showed
    # (and grew into wrinkles under Bust_Big): Taubin smoothing (no shrinking) over the cut region, its rim fixed
    vs = [vt for vt in bm.verts if vt.index >= n0 or inside[vt.index]]
    idx = {vt.index: j for j, vt in enumerate(vs)}
    g = twins(np.array([vt.co[:] for vt in bm.verts]))
    seam = np.bincount(g)[g] > 1
    # the rim and the seams stay put (a seam vertex moved apart from its twin opened a crack)
    rim = np.array([seam[vt.index] or any(o.index not in idx for e in vt.link_edges for o in e.verts) for vt in vs])
    nb = [[idx[o.index] for e in vt.link_edges for o in e.verts if o is not vt and o.index in idx] for vt in vs]
    X = np.array([vt.co[:] for vt in vs])
    X0 = X.copy()
    for it in range(2 * taubin):
        lap = np.array([X[n].mean(0) if n else X[j] for j, n in enumerate(nb)]) - X
        X += (0.5 if it % 2 == 0 else -0.53) * lap * ~rim[:, None]
    for vt, d in zip(vs, X - X0):
        dv = Vector(d)
        vt.co += dv
        for L in shapes:
            vt[L] += dv
    n1 = len(bm.verts)
    bm.to_mesh(me)
    bm.free()
    me.update()
    return dict(faces=len(faces), verts_added=n1 - n0)


def bust_fields(me, P, w, bones, H):
    """Bust_Big and Bust_Lift displacements at value 1 (see BUST, LIFT). Both fade to zero on the base edge, so
    the fold, the sternum and the collarbone stay put; they are summed linearly by the shape keys."""
    k, B, L = H / 1.70, BUST, LIFT
    x, y, z = P.T
    N = np.array([v.normal for v in me.vertices])
    front = smooth((bones["UpperChest"].head_local.y - y) / (B["side_fade"] * k))
    keep = front * (1 - np.clip(w("LeftUpperArm", "RightUpperArm"), 0, 1))
    big, lift = np.zeros_like(P), np.zeros_like(P)
    soft = np.zeros(len(P))
    seam = np.zeros(len(P))
    # the front skin of the torso round the busts, by (x, z): forward-facing vertices outside both bases
    from mathutils.kdtree import KDTree
    base = np.zeros(len(P), bool)
    for s in (1, -1):
        near = (s * x > 0.03 * k) & (s * x < 0.12 * k) & (z > 1.15 * k) & (z < 1.32 * k) & (front > 0.5)
        i = np.flatnonzero(near)[np.argmin(y[near])]
        du, dv = s * x - s * x[i], z - z[i]
        u = du / np.where(du > 0, B["out"] * k, s * x[i] - B["inner"] * k)
        v = dv / np.where(dv > 0, B["up"] * k, B["low"] * k)
        base |= u * u + v * v < 1
    tor = np.flatnonzero(~base & (N[:, 1] < -0.3) & (front > 0.5))
    torso_kd = KDTree(len(tor))
    for j, t in enumerate(tor):
        torso_kd.insert((x[t], 0.0, z[t]), j)
    torso_kd.balance()
    torso_y = y[tor]
    for s in (1, -1):
        near = (s * x > 0.03 * k) & (s * x < 0.12 * k) & (z > 1.15 * k) & (z < 1.32 * k) & (front > 0.5)
        i = np.flatnonzero(near)[np.argmin(y[near])]       # nipple: frontmost point of the bust (faces -Y)
        du, dv = s * x - s * x[i], z - z[i]
        u = du / np.where(du > 0, B["out"] * k, s * x[i] - B["inner"] * k)
        v = dv / np.where(dv > 0, B["up"] * k, B["low"] * k)
        r = np.sqrt(u * u + v * v)
        cu, cv = (u / np.maximum(r, 1e-6)) ** 2, (v / np.maximum(r, 1e-6)) ** 2    # direction shares, sum 1
        edge = cu * np.where(u < 0, B["edge_in"], B["edge_out"]) + cv * np.where(v > 0, B["edge_up"], B["edge_low"])
        f = smooth((1 - r) / np.maximum(edge, B["edge_in"])) * keep        # at the nipple both shares are 0
        mid = (np.abs(x) < 0.01 * k) & (np.abs(z - z[i]) < 0.015 * k) & (y < y[i] + 0.1 * k)
        c0 = P[i] + np.array([0, B["back"] * k, 0])
        c1 = np.array([x[i] + s * B["shift"] * k, y[mid].min() - B["ahead"] * k, z[i] - B["sag"] * k])
        t = math.radians(B["tilt"])
        dr = math.radians(B["droop"])
        fwd = np.array([s * math.sin(t), -math.cos(t), 0])
        lat = np.array([s * math.cos(t), math.sin(t), 0])
        fwd, upv = fwd * math.cos(dr) - np.array([0, 0, math.sin(dr)]), np.array([0, 0, math.cos(dr)]) + fwd * math.sin(dr)
        d = P - c0
        d /= np.linalg.norm(d, axis=1)[:, None]
        a, b, c = d @ fwd, d @ lat, d @ upv
        a = np.where(a < 0, B["back_squash"] * a, a)   # skin behind (side of the torso) stays at the side, not behind
        n_ = np.sqrt(a * a + b * b + c * c)              # back on the ellipsoid: unnormalised, the side fell inside
        a, b, c = a / n_, b / n_, c / n_                 # its outline and left a groove behind the bust
        T = (c1 + (a * B["ry"] * k)[:, None] * fwd + (b * B["rx"] * k)[:, None] * lat
             + (c * np.where(c > 0, B["rz_up"], B["rz_low"]) * k)[:, None] * upv)
        T[:, 1] += B["lean"] * np.clip(T[:, 2] - c1[2], 0, None)
        # it only grows: no point goes under its own skin (the sheared top and the side sank in behind the bust),
        # through a soft max (a hard one left a sharp edge where the top met the chest: clay stuck on)
        dn = np.einsum("ij,ij->i", T - P, N)
        fw = B["fillet"] * k
        T += (fw * np.logaddexp(0, dn / fw) - dn)[:, None] * N
        m, w_ = B["midline"] * k, B["press"] * k
        T[:, 0] = s * (m + w_ * np.logaddexp(0, (s * T[:, 0] - m) / w_))      # soft max(s x, midline)
        # where the mass meets the torso below and beside it, it rests on the skin instead of going through it
        for j in np.flatnonzero(f > 0):
            _, ti, _ = torso_kd.find((T[j, 0], 0.0, T[j, 2]))
            T[j, 1] = min(T[j, 1], torso_y[ti] - B["rest_gap"] * k)
        big += f[:, None] * (T - P)
        soft = np.maximum(soft, cu * (u > 0) * (r < 1.6) * keep)   # toward the armpit only: above, it made a shelf
        # the seam where the mass meets the chest, but not the fold below nor the cleavage where the two touch
        seam = np.maximum(seam, 4 * f * (1 - f) * (1 - cv * (v < 0)) * (1 - cu * (u < 0) * (v < 0.3)))
        ul = du / np.where(du > 0, L["out"] * k, s * x[i] - B["inner"] * k)
        vl = dv / np.where(dv > 0, L["top"] * k, L["low"] * k)
        ql = np.clip(1 - ul * ul - vl * vl, 0, None) * keep
        Dl = np.zeros_like(P)
        Dl[:, 0] = -s * L["gather"] * k * smooth((ul + 1) / 2) * smooth((s * x - 0.02 * k) / (0.04 * k))
        Dl[:, 1] = -L["fill"] * k * smooth(vl / 0.6 + 0.5)
        Dl[:, 2] = L["up"] * k
        lift += (ql ** L["p"])[:, None] * Dl
    # relax the displacement over the surface where the bust meets the chest toward the armpit (a valley was left
    # there); elsewhere soft = 0
    E = np.array([e.vertices[:] for e in me.edges])
    cnt = np.bincount(E.ravel(), minlength=len(P))[:, None].astype(float)
    for _ in range(B["relax"]):
        acc = np.zeros_like(big)
        np.add.at(acc, E[:, 0], big[E[:, 1]])
        np.add.at(acc, E[:, 1], big[E[:, 0]])
        big += 0.5 * soft[:, None] * (acc / np.maximum(cnt, 1) - big)
    # a sculptor's smooth brush along the seam of the finished shape (Taubin: no shrinking): the mass grows out of
    # the chest instead of looking stuck on it
    for _ in range(3):                       # widen the band a little over the surface
        acc = np.zeros(len(P))
        np.add.at(acc, E[:, 0], seam[E[:, 1]])
        np.add.at(acc, E[:, 1], seam[E[:, 0]])
        seam = np.maximum(seam, acc / np.maximum(cnt[:, 0], 1))
    Q = P + big
    for it in range(2 * B["seam"]):
        acc = np.zeros_like(Q)
        np.add.at(acc, E[:, 0], Q[E[:, 1]])
        np.add.at(acc, E[:, 1], Q[E[:, 0]])
        Q += (0.5 if it % 2 == 0 else -0.53) * np.clip(seam, 0, 1)[:, None] * (acc / np.maximum(cnt, 1) - Q)
    g = twins(P)
    if BUST_METHOD == "solids":
        big = bust_big_solids(me, P, N, keep, H)
        lift = bust_big_solids(me, P, N, keep, H, SOLID_LIFT) - big
    else:
        big = Q - P
    return same_at_seams(big, g), same_at_seams(lift, g)


def bust_big_solids(me, P, N, keep, H, over=None, sdf=None, out=None):
    """Bust_Big at value 1 by solids (see SOLID, changed by `over`): the skin inflated up to the union of chest and
    drops. `sdf` (points -> signed distance) replaces the drops, e.g. a reference body (method 1, experiment).
    `out` (a dict) receives the solid's signed distance function as out["solid"]."""
    k, S = H / 1.70, dict(SOLID, **(over or {}))
    sz = S.get("size", 1.0)   # the whole drop scaled (its offsets, radii and union radii): same shape, other size
    for n in ("shift", "ahead", "sag", "rx", "ry", "rz_up", "rz_low", "k_up", "k_out", "k_front", "k_in", "k_low",
              "back", "aim"):
        S[n] = S[n] * sz
    x, y, z = P.T
    g = twins(P)
    E = np.array([e.vertices[:] for e in me.edges])
    deg = np.bincount(E.ravel(), minlength=len(P))[:, None]

    def blur(A, rounds):
        for _ in range(rounds):
            acc = np.zeros_like(A)
            np.add.at(acc, E[:, 0], A[E[:, 1]])
            np.add.at(acc, E[:, 1], A[E[:, 0]])
            A = 0.5 * A + 0.5 * acc / np.maximum(deg, 1)
        return A

    # the march directions: normals blurred over the surface (the bust's small VRoid ripples sent neighbouring rays
    # across each other: folded streaks), twins alike
    N = same_at_seams(blur(N, S["nblur"]), g)
    N /= np.linalg.norm(N, axis=1)[:, None]
    sides = []
    for s in (1, -1):
        near = (s * x > 0.03 * k) & (s * x < 0.12 * k) & (z > 1.15 * k) & (z < 1.32 * k) & (keep > 0.5)
        i = np.flatnonzero(near)[np.argmin(y[near])]
        mid = (np.abs(x) < 0.01 * k) & (np.abs(z - z[i]) < 0.015 * k) & (y < y[i] + 0.1 * k)
        c = np.array([x[i] + s * S["shift"] * k, y[mid].min() - S["ahead"] * k, z[i] - S["sag"] * k])
        t, dr = math.radians(S["tilt"]), math.radians(S["droop"])
        fwd = np.array([s * math.sin(t), -math.cos(t), 0])
        lat = np.array([s * math.cos(t), math.sin(t), 0])
        fwd, upv = fwd * math.cos(dr) - np.array([0, 0, math.sin(dr)]), np.array([0, 0, math.cos(dr)]) + fwd * math.sin(dr)
        sides.append((s, c, fwd, lat, upv))

    def drop(p, s, c, fwd, lat, upv):
        d = p - c
        a, b, u = d @ fwd, d @ lat, d @ upv
        a = a + S.get("lean_s", 0.0) * np.maximum(u, 0)        # the upper half sheared back: a straight upper slope
        rl = S["rz_low"] * (1 + S.get("back_low", 0.0) * smooth(-a / (S["ry"] * k) * 1.5))   # fuller low back:
        rxs = S["rx"] * (1 + S.get("out_back", 0.0) * smooth(-a / (S["ry"] * k) * 1.5) * (b > 0))  # outer back
        r = np.stack([np.full(len(p), S["ry"]), rxs,                                  # its base on the chest
                      np.where(u > 0, S["rz_up"], rl)], 1) * k                        # level, not rising back
        q = np.stack([a, b, u], 1) / r
        k0 = np.linalg.norm(q, axis=1)
        k1 = np.maximum(np.linalg.norm(q / r, axis=1), 1e-9)
        e = k0 * (k0 - 1) / k1                                   # ellipsoid distance (Quilez's bound)
        if S.get("up_rx"):       # the upper pole: a second, flatter volume from the collarbone down, smooth-unioned
            ru = np.array([S["up_rx"], S["up_ry"], S["up_rz"]]) * k
            cu = c + np.array([s * S["up_dx"], -S["up_dy"], S["up_dz"]]) * k
            qu = (p - cu) / ru
            ku = np.linalg.norm(qu, axis=1)
            eu = ku * (ku - 1) / np.maximum(np.linalg.norm(qu / ru, axis=1), 1e-9)
            kb = S["up_k"] * k
            e = np.minimum(e, eu) - np.maximum(kb - np.abs(e - eu), 0) ** 2 / (4 * kb)
        h, w_ = S["midline"] * k - s * p[:, 0], S["mid_k"] * k   # cut by the half-space s x > midline
        if S.get("mid_exp"):   # exponential smooth max (same depth): the polynomial one's band edge drew a line
            kv = w_ / (4 * math.log(2))  # down the inner side, seen from below once the drops part
            return np.maximum(e, h) + kv * np.log1p(np.exp(-np.abs(e - h) / kv))
        return np.maximum(e, h) + np.maximum(w_ - np.abs(e - h), 0) ** 2 / (4 * w_)

    def solid(p):
        if sdf is not None:
            h, w_ = S["midline"] * k - np.abs(p[:, 0]), S["mid_k"] * k     # cut at the midline as the drops are
            e = sdf(p)
            return np.maximum(e, h) + np.maximum(w_ - np.abs(e - h), 0) ** 2 / (4 * w_)
        return np.minimum(drop(p, *sides[0]), drop(p, *sides[1]))

    if out is not None:
        out["solid"] = solid
    # per vertex: its side's frame gives the march direction and the union radius
    own = np.where(x >= 0, 0, 1)
    Dir, kk = N.copy(), np.zeros(len(P))
    for j, (s, c, fwd, lat, upv) in enumerate(sides):
        m = own == j
        d = P[m] - c
        n = np.linalg.norm(d, axis=1)[:, None]
        a, b, u = (d @ fwd) / n[:, 0], (d @ lat) / n[:, 0], (d @ upv) / n[:, 0]
        kf, kl = S["k_front"], np.where(u > 0, S["k_up"], S["k_low"])
        if S.get("k_back") is not None:   # behind the drop's centre the union is soft: the fold stays below, in front
            t = smooth(0.5 - a / S.get("back_band", 0.4))     # 0 ahead of the centre, 1 behind it
            kf = kf + (S["k_back"] - kf) * t
            kl = np.where(u > 0, kl, kl + (S["k_back"] - kl) * t)
        if S.get("k_upback") is not None:   # the chest above and behind the drop: a long slope from the collarbone,
            w = S.get("upback_band", 0.3)                     # not the cap's edge (a "mushroom" in profile)
            t = smooth(u / w) * smooth(-a / w)
            kf = kf + (S["k_upback"] - kf) * t
            kl = kl + (S["k_upback"] - kl) * t
        kk[m] = (a * a * kf + b * b * np.where(b > 0, S["k_out"], S["k_in"]) + u * u * kl) * k
        R = P[m] - (c - fwd * S["back"] * k + upv * S["aim"] * k)
        R /= np.linalg.norm(R, axis=1)[:, None]
        Dir[m] = (1 - S["radial"]) * N[m] + S["radial"] * R
    # hard on the midline: the fillet dragged the sternum skin forward between the two drops (a fin)
    kk = np.maximum(kk * smooth(np.abs(x) / (S["mid_soft"] * k)), 1e-5)
    Dir[np.abs(x) < 1e-5] = N[np.abs(x) < 1e-5]           # on the midline: straight out
    Dir /= np.linalg.norm(Dir, axis=1)[:, None]
    cosn = np.maximum(np.einsum("ij,ij->i", Dir, N), 0.2)  # body distance along the ray: t over the tangent plane

    def union(t, idx):
        a, b, kv = cosn[idx] * t, solid(P[idx] + Dir[idx] * t[:, None]), kk[idx] / (4 * math.log(2))
        # exponential smooth min (same fillet depth as the polynomial one of radius kk): no curvature step where the
        # polynomial blend ended (a line showed there on the upper chest)
        return np.minimum(a, b) - kv * np.log1p(np.exp(-np.abs(a - b) / kv))

    idx = np.flatnonzero((keep > 0.01) & (np.abs(x) < 0.25 * k) & (z > 1.0 * k) & (z < 1.45 * k))
    prev = union(np.zeros(len(idx)), idx)
    idx, prev = idx[prev < 0], prev[prev < 0]
    T, done = np.zeros(len(idx)), np.zeros(len(idx), bool)
    st = S["step"] * k
    for n_ in range(1, int(S["reach"] / S["step"]) + 1):
        cur = union(np.full(len(idx), n_ * st), idx)
        hit = ~done & (cur >= 0)
        T[hit] = (n_ - 1) * st + np.clip(-prev / np.where(cur == prev, 1, cur - prev), 0, 1)[hit] * st
        done |= hit
        prev = cur
    D = np.zeros_like(P)
    D[idx] = Dir[idx] * T[:, None]
    D = blur(D, S["blur"]) * keep[:, None]   # the march's step jaggies (as masculino_musculo.blur_along_edges)
    # the small VRoid ripples rode along on the grown skin (streaks above, toward the armpit): Taubin smoothing of the
    # finished shape (no shrinking), as strong as the vertex moved
    wt = smooth(np.linalg.norm(D, axis=1) / (S["taubin_full"] * k))[:, None]
    Q = P + D
    for it in range(2 * S["taubin"]):
        acc = np.zeros_like(Q)
        np.add.at(acc, E[:, 0], Q[E[:, 1]])
        np.add.at(acc, E[:, 1], Q[E[:, 0]])
        Q += (0.5 if it % 2 == 0 else -0.53) * wt * (acc / np.maximum(deg, 1) - Q)
    D = Q - P
    # nothing crosses the midline: each moved vertex stays on its own side, at least `midline` off it; the shared
    # centre line stays on it
    sx = np.where(np.abs(x) < 1e-5, 0.0, np.sign(x))
    moved = np.linalg.norm(D, axis=1) > 1e-6
    D[moved, 0] = (sx * np.maximum(sx * (x + D[:, 0]), S["midline"] * k) - x)[moved]
    return same_at_seams(D, g)


def auto_normals_under(me, key, reach=0.001, soft=0.0):
    """Auto normals on the corners of every vertex the shape key moves more than `reach` m: VRoid's custom normals
    (a few degrees off the auto ones, to hide small ripples) stayed in the stretched skin of the grown bust as streaks.
    With `soft` (m) the custom offset fades out from `reach` to `reach + soft` instead: a hard edge between auto and
    custom normals showed as a line on the belly at rest. Returns how many corners changed."""
    P = np.array([v.co for v in me.vertices])
    Q = np.array([v.co for v in me.shape_keys.key_blocks[key].data])
    lv = np.empty(len(me.loops), np.int64)
    me.loops.foreach_get("vertex_index", lv)
    mv = np.linalg.norm(Q - P, axis=1)[lv]
    hit = mv > reach
    keep = 1 - smooth((mv - reach) / soft) if soft else None
    # the stored offset inside each corner's normal space set to (0, 0); normals_split_custom_set with zero vectors
    # did not (it stores the basis normal, a nonzero offset that still streaked)
    a = me.attributes["custom_normal"]
    raw = np.empty(len(me.loops) * 2, np.int16)
    a.data.foreach_get("value", raw)
    raw = raw.reshape(-1, 2)
    if keep is None:
        raw[hit] = 0
    else:
        raw[hit] = np.round(raw[hit] * keep[hit][:, None]).astype(np.int16)
    a.data.foreach_set("value", raw.ravel())
    me.update()
    return int(hit.sum())


def belly_smooth(obj):
    """The belly under the bust smoothed along the normal only (no sliding: the texture stays put), at most BELLY_MAX:
    once densify_bust reached it and the bust keys took VRoid's custom normals away, its small ripples showed at rest.
    Every shape key layer moves with the basis. Returns the largest move in mm."""
    me = obj.data
    P = np.array([v.co for v in me.vertices])
    N = np.array([v.normal for v in me.vertices])
    E = np.array([e.vertices[:] for e in me.edges])
    g = twins(P)
    x, y, z = P.T
    w = (smooth((z - 0.98) / 0.04) * smooth((1.19 - z) / 0.04) * smooth((0.13 - np.abs(x)) / 0.03) * (y < -0.03)
         * (np.bincount(g)[g] == 1))       # seams stay put (a seam vertex moved apart from its twin opened a crack)
    deg = np.bincount(E.ravel(), minlength=len(P))[:, None]
    Q = P.copy()
    for it in range(2 * BELLY_ROUNDS):
        acc = np.zeros_like(Q)
        np.add.at(acc, E[:, 0], Q[E[:, 1]])
        np.add.at(acc, E[:, 1], Q[E[:, 0]])
        L = acc / np.maximum(deg, 1) - Q
        Q += (0.5 if it % 2 == 0 else -0.53) * w[:, None] * np.einsum("ij,ij->i", L, N)[:, None] * N
    D = Q - P
    D *= np.minimum(1, BELLY_MAX / np.maximum(np.linalg.norm(D, axis=1), 1e-9))[:, None]
    D = same_at_seams(D, g)
    if me.shape_keys:
        for kb in me.shape_keys.key_blocks:
            C = np.array([v.co for v in kb.data])
            kb.data.foreach_set("co", (C + D).ravel())
    me.vertices.foreach_set("co", (P + D).ravel())
    me.update()
    return round(float(np.linalg.norm(D, axis=1).max()) * 1000, 2)


def bust_keep(obj, arm, P):
    """Where the bust keys may move the skin: fading toward the back on the side of the torso, none on the arms."""
    gi = {g.name: g.index for g in obj.vertex_groups}
    arms = (gi["LeftUpperArm"], gi["RightUpperArm"])
    armw = np.array([sum(g.weight for g in v.groups if g.group in arms) for v in obj.data.vertices])
    return smooth((arm.data.bones["UpperChest"].head_local.y - P[:, 1]) / BUST["side_fade"]) * (1 - np.clip(armw, 0, 1))


def fold_fix(me, P, D, solid):
    """Smooth only where the key folded the skin (edges sharper than BUST_FOLD_DEG that the basis does not have there,
    off the midline, only on skin the key moves), and after each round put back on the drop's surface what the
    smoothing pulled inside it (else a groove). The rest bust's own underside crease, carried out onto the grown
    surface, counts as a fold (it left an arc down the inner side)."""
    bm = bmesh.new()
    bm.from_mesh(me)
    T3 = np.array([[v.index for v in f.verts][:3] for f in bm.faces])
    EF = np.array([(e.verts[0].index, e.verts[1].index, e.link_faces[0].index, e.link_faces[1].index)
                   for e in bm.edges if len(e.link_faces) == 2])
    bm.free()
    E = np.array([e.vertices[:] for e in me.edges])
    deg = np.bincount(E.ravel(), minlength=len(P))[:, None]

    def sharp(X, lim):
        n = np.cross(X[T3[:, 1]] - X[T3[:, 0]], X[T3[:, 2]] - X[T3[:, 0]])
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        ang = np.degrees(np.arccos(np.clip(np.einsum("ij,ij->i", n[EF[:, 2]], n[EF[:, 3]]), -1, 1)))
        v = np.zeros(len(X), bool)
        v[EF[ang > lim, 0]] = True
        v[EF[ang > lim, 1]] = True
        return v

    off_mid = np.abs(P[:, 0]) > 0.012          # the cleavage line is a true crease
    mv = np.linalg.norm(D, axis=1)
    inside = mv > 0.001                         # never skin the key leaves alone (a growing patch reached the hips)
    base_sharp = sharp(P, 40) & (mv < 0.005)
    Q = P + D
    for _ in range(BUST_FOLD_ROUNDS):
        s = sharp(Q, BUST_FOLD_DEG) & ~base_sharp & off_mid & inside
        if not s.any():
            break
        w = s.astype(float)
        for _ in range(2):                      # the patch a little wider, still on the key's skin
            acc = np.zeros(len(P))
            np.add.at(acc, E[:, 0], w[E[:, 1]])
            np.add.at(acc, E[:, 1], w[E[:, 0]])
            w = np.maximum(w, 0.7 * acc / np.maximum(deg[:, 0], 1))
        w *= off_mid * inside
        acc = np.zeros_like(Q)
        np.add.at(acc, E[:, 0], Q[E[:, 1]])
        np.add.at(acc, E[:, 1], Q[E[:, 0]])
        Q += (0.5 * w)[:, None] * (acc / np.maximum(deg, 1) - Q)
        j = np.flatnonzero(w > 0)
        for _ in range(2):
            sv = solid(Q[j])
            inn = sv < 0
            if not inn.any():
                break
            X = Q[j[inn]]
            G = np.stack([(solid(X + np.eye(3)[a] * 4e-4) - solid(X - np.eye(3)[a] * 4e-4)) / 8e-4 for a in range(3)], 1)
            G /= np.maximum(np.linalg.norm(G, axis=1), 1e-9)[:, None]
            Q[j[inn]] = X - sv[inn][:, None] * G
    return same_at_seams(Q - P, twins(P))


def bust_chain(obj, arm, H):
    """Bust_Max and the in-betweens of BUST_STEPS (see BUST_MAX_OVER). Returns each key's nipple projection over the
    sternum in mm, for HumanBody.BustChain."""
    me = obj.data
    P = np.array([v.co for v in me.vertices])
    N = nipple_smooth_normals(me, P, np.array([v.normal for v in me.vertices]), H)
    keep = bust_keep(obj, arm, P)
    mx = dict(SOLID, **{n: v for n, v in BUST_MAX_OVER.items() if n != "size"})
    for n in ("shift", "ahead", "sag", "rx", "ry", "rz_up", "rz_low", "k_up", "k_out", "k_front", "k_in", "k_low",
              "back", "aim"):
        mx[n] = SOLID[n] * BUST_MAX_OVER["size"]
    radius = lambda p: np.mean([p[n] for n in ("rx", "ry", "rz_up", "rz_low")])

    def step(w):
        p = dict(mx, radial=BUST_STEP_RADIAL)
        for n, v in BUST_REST_DROP.items():
            p[n] = v + (mx[n] - v) * w
        r = radius(p) / radius(mx)
        for n in ("k_up", "k_out", "k_front", "k_in", "k_low", "back", "aim"):
            p[n] = mx[n] * r
        for n in ("mid_k", "mid_soft"):
            p[n] = SOLID[n] + (mx[n] - SOLID[n]) * w
        return p

    proj = {}
    for name, p in [(n, step(w)) for n, w in BUST_STEPS] + [("Bust_Max", mx)]:
        out = {}
        D = bust_big_solids(me, P, N, keep, H, p, out=out)
        D = fold_fix(me, P, D, out["solid"])
        kb = me.shape_keys.key_blocks.get(name) or obj.shape_key_add(name=name, from_mix=False)
        kb.data.foreach_set("co", (P + D).ravel())
        kb.value = 0.0      # a new key starts at 1 in Blender 5.2 (verify refuses keys that are on)
        auto_normals_under(me, name, soft=BUST_NORMAL_SOFT)
        proj[name] = round(bust_measure(P, D, D, H)["l"]["proj"] * 1000, 1)
    return proj


def bust_measure(P, D, Fbig, H):
    """Numbers of a bust shape P + D (metres): per side the nipple's projection over the sternum and its drop,
    how far the outer side passes the torso, the lowest point under the fold; between the two the smallest gap
    and how close any vertex comes to the midline (crossing)."""
    from mathutils.kdtree import KDTree
    k = H / 1.70
    Q = P + D
    mag = np.linalg.norm(Fbig, axis=1)
    on = mag > 0.002 * k
    out = {}
    sides = []
    for s, tag in ((1, "l"), (-1, "r")):
        m = on & (s * P[:, 0] > 1e-5)        # the shared centre line belongs to neither side
        near = m & (s * P[:, 0] > 0.03 * k) & (s * P[:, 0] < 0.12 * k) & (P[:, 2] > 1.15 * k) & (P[:, 2] < 1.32 * k)
        i = np.flatnonzero(near)[np.argmin(P[near, 1])]
        mid = (np.abs(P[:, 0]) < 0.01 * k) & (np.abs(P[:, 2] - P[i, 2]) < 0.015 * k) & (P[:, 1] < P[i, 1] + 0.1)
        ys = P[mid, 1].min()
        band = ~on & (np.abs(P[:, 2] - P[i, 2]) < 0.01 * k)
        out[tag] = dict(proj=ys - Q[i, 1], drop=P[i, 2] - Q[i, 2], past_torso=(s * Q[m, 0]).max() - np.abs(P[band, 0]).max(),
                        below_fold=P[m, 2].min() - Q[m, 2].min(), midline=(s * Q[m, 0]).min())
        sides.append(m)
    t = KDTree(int(sides[1].sum()))
    for j, c in enumerate(Q[sides[1]]):
        t.insert(c, j)
    t.balance()
    out["gap"] = min(t.find(c)[2] for c in Q[sides[0] & (P[:, 0] < 0.05 * k)])
    return {a: ({b: round(float(c), 4) for b, c in v.items()} if isinstance(v, dict) else round(float(v), 4))
            for a, v in out.items()}


# Nipple and areola in relief (author, 2026-11-24): marks through cloth garments with no bra, by intensity per garment
# (HumanBody). One key per size of the bust chain, each built on that size's own surface; Unity weighs them like the
# chain. Shape from measured women (Japan n=300: areola 40 mm, nipple 13 mm across, 9 mm tall; Korea n=225: 31, 10,
# 6.5), a little under for the anime style: a short cylinder with a rounded top on a soft foot, not a cone (author:
# "el pezón no es triangular"), on a low areola mound. The nipple keeps its size at every bust (author: "lo único que
# aumenta es el pecho"; scaled with the bust it read as a pimple growing): with the bust's size g (0 at rest, 1 at
# Bust_Max, by nipple projection) the areola widens up to AREOLA_GROW and the nipple up to NIPPLE_GROW, nothing taller.
NIPPLE = dict(areola_r=0.016, areola_soft=0.005, areola_h=0.0012, nipple_r=0.0052, nipple_h=0.0045,
              nipple_p=4.0, fillet=0.6, fillet_h=0.2, areola_grow=0.5, nipple_grow=0.2,
              dense_r=0.030, dense_cuts=1)   # densify_nipple: Bust_Max spread the skin to 16 vertices in an areola
NIPPLE_KEYS = {None: "Pezon", "Bust_Small": "Pezon_Small", "Bust_15": "Pezon_15", "Bust_35": "Pezon_35",
               "Bust_55": "Pezon_55", "Bust_75": "Pezon_75", "Bust_Max": "Pezon_Max"}
NIPPLE_REST_MM = 16.9   # nipple projection with no bust key (BustBar.RestMm)


def nipple_keys(obj, H, proj):
    """Adds NIPPLE_KEYS. proj: bust key -> nipple projection in mm (bust_chain). On each bust size every vertex within
    the areola of the nipple vertex moves out along that size's vertex normal: a mound plus a rounded cylinder."""
    me = obj.data
    kb = me.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    tips = nipple_tips(P0, H)
    N_ = NIPPLE
    moved = {}
    for src, name in NIPPLE_KEYS.items():
        P = np.array([v.co for v in kb[src].data]) if src else P0
        Nn = np.array(kb[src].normals_vertex_get()).reshape(-1, 3) if src else np.array([v.normal for v in me.vertices])
        g = min(1.0, max(0.0, (proj.get(src, NIPPLE_REST_MM) - NIPPLE_REST_MM) / (proj["Bust_Max"] - NIPPLE_REST_MM)))
        ar, nr = N_["areola_r"] * (1 + N_["areola_grow"] * g), N_["nipple_r"] * (1 + N_["nipple_grow"] * g)
        D = np.zeros_like(P)
        inner = 0
        for s, i in tips:
            r = np.linalg.norm(P - P[i], axis=1)
            side = (s * P0[:, 0] > 0) & (r < ar)
            t = np.clip((ar - r) / N_["areola_soft"], 0, 1)
            h = N_["areola_h"] * t * t * (3 - 2 * t) * (0.5 + 0.5 * np.clip(1 - (r / ar) ** 2, 0, 1))
            u = np.clip(r / nr, 0, 1)
            h += N_["nipple_h"] * (1 - N_["fillet_h"]) * np.sqrt(1 - u ** N_["nipple_p"])   # steep side, round top
            w = np.clip((nr * (1 + N_["fillet"]) - r) / (nr * N_["fillet"]), 0, 1)
            h += N_["nipple_h"] * N_["fillet_h"] * w * w * (3 - 2 * w)                      # soft foot
            D[side] += Nn[side] * h[side, None]
            inner = max(inner, int(((r < nr) & side).sum()))
        key = kb.get(name) or obj.shape_key_add(name=name, from_mix=False)
        key.data.foreach_set("co", (P0 + D).ravel())     # a delta on the rest body: Unity adds it to the chain's
        key.value = 0.0
        moved[name] = inner                              # vertices inside one nipple: too few and it vanishes
    return moved


NEXT_JOINT = {"Hips": "Spine", "Spine": "Chest", "Chest": "UpperChest", "UpperChest": "Neck",
              "Neck": "Head", "Shoulder": "UpperArm", "UpperArm": "LowerArm", "LowerArm": "Hand",
              "UpperLeg": "LowerLeg", "LowerLeg": "Foot", "Bust1": "Bust2", "Bust2": None}


def fields(obj, arm, sex, H):
    """Unit displacement fields (n, 3) over the basis positions. They depend
    only on position and skin weights, so the face/body seam moves as one."""
    me = obj.data
    P = np.array([v.co for v in me.vertices])
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    gi = {g.name: g.index for g in obj.vertex_groups}
    W = np.zeros((len(P), len(gi)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight

    def w(*names):
        return sum(W[:, gi[n]] for n in names if n in gi)

    bones = arm.data.bones

    def radial(name):
        # imported bones all point +Z (glTF round-trip heuristic, which keeps
        # the VRoid/Unity identity rest rotations): the limb axis is joint to
        # next joint
        hd = np.array(bones[name].head_local)
        side = "Left" if name.startswith("Left") else "Right" if name.startswith("Right") else ""
        nxt = NEXT_JOINT[name[len(side):]]
        if nxt is None:      # Bust2: continue Bust1 -> Bust2
            tl = 2 * hd - np.array(bones[side + "Bust1"].head_local)
        else:
            tl = np.array(bones[side + nxt].head_local if (side + nxt) in bones else bones[nxt].head_local)
        d = tl - hd
        s = np.clip((P - hd) @ d / (d @ d), 0, 1)
        return P - (hd + s[:, None] * d), s

    def wr(*names):     # weighted radial sum over bones
        return sum(w(n)[:, None] * radial(n)[0] for n in names)

    sides = ("Left", "Right")
    flat = np.array([1.0, 1.0, 0.0])
    F = {}
    torso = wr("Hips", "Spine", "Chest", "UpperChest") * flat
    F["torso"] = torso
    hip_z = np.mean([bones[s + "UpperLeg"].head_local.z for s in sides])
    chest_z = bones["UpperChest"].head_local.z
    # narrowest torso level between the hip joints and the upper chest
    tmask = w("Hips", "Spine", "Chest", "UpperChest", "LeftBust1", "LeftBust2", "RightBust1", "RightBust2") > 0.5
    zs = np.linspace(hip_z + 0.04 * H, chest_z - 0.04 * H, 24)
    widths = [np.ptp(x[tmask & (np.abs(z - zz) < 0.01 * H)]) if np.any(tmask & (np.abs(z - zz) < 0.01 * H))
              else 9 for zz in zs]
    waist_z = zs[int(np.argmin(widths))]
    F["waist"] = torso * gauss(z, waist_z, 0.05 * H)[:, None] * np.array([1, 0.6, 0])
    front = smooth(-torso[:, 1] / 0.03)
    belly_z = hip_z + 0.6 * (waist_z - hip_z)   # above the hip/leg weight seam
    F["belly"] = torso * np.array([0.2, 1, 0]) * (gauss(z, belly_z, 0.045 * H) * front)[:, None]
    hy = bones["Hips"].head_local.y
    pelvis = w("Hips", "Spine", "LeftUpperLeg", "RightUpperLeg")
    F["hips"] = np.stack([x, 0.3 * (y - hy), 0 * x], 1) * (pelvis * gauss(z, hip_z, 0.07 * H))[:, None]
    back = smooth((y - hy) / 0.04)
    F["glutes"] = (np.stack([0.25 * x, y - hy, 0 * x], 1)
                   * (w("Hips", "LeftUpperLeg", "RightUpperLeg") * gauss(z, hip_z - 0.03 * H, 0.05 * H) * back)[:, None])
    F["thighs"] = wr("LeftUpperLeg", "RightUpperLeg")
    F["calves"] = wr("LeftLowerLeg", "RightLowerLeg")
    F["upperarms"] = wr("LeftUpperArm", "RightUpperArm")
    F["forearms"] = wr("LeftLowerArm", "RightLowerArm")
    sh = wr("LeftShoulder", "RightShoulder")
    for s in sides:
        r, t = radial(s + "UpperArm")
        sh += (w(s + "UpperArm") * (1 - smooth(t / 0.5)))[:, None] * r
    F["shoulders"] = sh
    F["neck"] = wr("Neck") * flat
    F["pecs"] = (torso * np.array([0.3, 1, 0])
                 * (w("Chest", "UpperChest") * front * gauss(z, chest_z, 0.05 * H))[:, None])
    k = H / 1.80
    ax = np.abs(x)
    plate = (smooth((PEC_PLATE_HALF_W * k + PEC_PLATE_EDGE_W * k - ax) / (PEC_PLATE_EDGE_W * k))
             * smooth((z - chest_z - PEC_PLATE_LOW * k + PEC_PLATE_LOW_EDGE * k) / (PEC_PLATE_LOW_EDGE * k))
             * smooth((chest_z + PEC_PLATE_TOP * k + PEC_PLATE_TOP_EDGE * k - z) / (PEC_PLATE_TOP_EDGE * k)))
    plate = plate * (1 - PEC_PLATE_MID / PEC_PLATE_M * gauss(x, 0, PEC_PLATE_MID_W * k))
    F["pecs_m"] = np.stack([0 * x, -np.ones_like(x), 0 * x], 1) * (PEC_PLATE_M * k * plate * w("Chest", "UpperChest", "Spine") * front)[:, None]
    if sex == "f":
        bust = np.zeros_like(P)
        for s in sides:
            b1, b2 = bones[s + "Bust1"], bones[s + "Bust2"]
            c = np.array(b1.head_local) + 0.5 * (np.array(b2.head_local) - np.array(b1.head_local))
            bust += w(s + "Bust1", s + "Bust2")[:, None] * (P - c)
        F["bust"] = bust
        F["bust_big"], F["bust_lift"] = bust_fields(me, P, w, bones, H)

    # face: landmarks from the face materials
    head = np.clip(w("Head", "LeftEye", "RightEye"), 0, 1)
    mats = [m.name for m in me.materials]
    fidx = np.zeros(len(P), int)
    for p in me.polygons:
        fidx[list(p.vertices)] = p.material_index

    def verts_of(tag):
        ids = [i for i, n in enumerate(mats) if tag in n]
        return np.isin(fidx, ids)

    skin = verts_of("Face_00_SKIN")
    white = verts_of("EyeWhite")
    mouth = P[verts_of("FaceMouth")].mean(0)
    eyes = []
    for sgn in (1, -1):
        e = P[white & (x * sgn > 0)]
        eyes.append((e.mean(0), np.ptp(e[:, 0]) / 2))
    eye_z = np.mean([e[0][2] for e in eyes])
    mid = skin & (np.abs(x) < 0.004)
    front_face = mid & (y < mouth[1] + 0.015) & (z < mouth[2])
    chin_z = z[front_face].min()
    nz = mid & (z > mouth[2] + 0.005) & (z < eye_z)
    nose = P[nz][np.argmin(y[nz])]
    hd_y = bones["Head"].head_local.y
    y_back = y[head > 0.5].max()
    fwd = np.clip((y_back - y) / (y_back - hd_y), 0, 1)
    span = eye_z - mouth[2]
    zero = 0 * x
    F["jaw"] = np.stack([x, zero, zero], 1) * (head * fwd * smooth((eye_z - z) / (eye_z - chin_z)))[:, None]
    F["chin"] = (np.stack([zero, zero, -np.ones_like(x)], 1) * CHIN * H / 1.70
                 * (head * fwd * smooth((mouth[2] - z) / (mouth[2] - chin_z)) * gauss(x, 0, 0.035 * H / 1.7))[:, None])
    ey = np.zeros_like(P)
    for c, r in eyes:
        d = np.hypot(x - c[0], z - c[2])
        f = head * (1 - smooth((d - r) / (0.9 * r))) * (y < c[1] + 0.01)
        ey += np.stack([x - c[0], zero, z - c[2]], 1) * f[:, None]
    F["eyes"] = ey
    nc = nose + np.array([0, 0.006, 0.004]) * H / 1.7
    R = 0.8 * (nose[2] - mouth[2])
    dn = np.linalg.norm(P - nc, axis=1)
    F["nose"] = (P - nc) * (head * (1 - smooth((dn - 0.5 * R) / (0.5 * R))))[:, None]
    F["cheeks"] = np.stack([x, zero, zero], 1) * (head * fwd * gauss(z, mouth[2] + 0.35 * span, 0.45 * span))[:, None]
    marks = dict(waist_z=waist_z, hip_z=hip_z, belly_z=belly_z, eye_z=eye_z, mouth_z=mouth[2],
                 chin_z=chin_z, nose_y=nose[1], eye_r=eyes[0][1])
    return P, F, {k: round(float(v), 4) for k, v in marks.items()}


def key_table(sex):
    keys = {}
    for k, v in list(KEYS_BODY.items()) + list(KEYS_SEX[sex].items()) + list(KEYS_FACE.items()):
        keys[k] = dict(v)
    for k, v in EXTRA_SEX[sex].items():
        keys[k].update(v)
    return keys


def add_creator_keys(obj, arm, sex, H):
    P, F, marks = fields(obj, arm, sex, H)
    stats = {}
    for name, mix in key_table(sex).items():
        D = sum(c * F[f] for f, c in mix.items())
        kb = obj.shape_key_add(name=name, from_mix=False)
        kb.data.foreach_set("co", (P + D).ravel())
        kb.value = 0.0
        mag = np.linalg.norm(D, axis=1)
        left, right = mag[P[:, 0] > 0.001].sum(), mag[P[:, 0] < -0.001].sum()
        assert abs(left - right) <= 0.05 * max(left, right) + 1e-6, (name, left, right)
        stats[name] = round(float(mag.max()), 4)
    if "bust_big" in F:
        Fb, Fl = F["bust_big"], F["bust_lift"]
        for label, D in (("big_50", 0.5 * Fb), ("big_100", Fb), ("lift_100", Fl), ("big_100_lift_100", Fb + Fl),
                         ("big_50_lift_100", 0.5 * Fb + Fl)):
            mz = bust_measure(P, D, Fb, H)
            marks["bust_" + label] = mz
            # the two never cross the midline nor touch
            assert mz["l"]["midline"] > 0.001 and mz["r"]["midline"] > 0.001 and mz["gap"] > 0.001, (label, mz)
        marks["bust_base"] = bust_measure(P, 0 * Fb, Fb, H)
    return stats, marks


# ------------------------------------------------------------------ export

def export(obj, arm, path):
    """Plain Unity skeletal preset (-Z forward, Y up, Apply Transform off); the Unity importer bakes the
    axis conversion (Juego/Assets/Editor/HumanModelImport.cs). The old pre-rotation trick of
    personajes.export left the body lying on its back in Unity.
    The model is built facing -Y; it leaves facing +Y. This export writes the data in Blender axes
    under a root rotated -90 X (Blender +Y -> file -Z; GlobalSettings: Y up, front +Z, coord +X).
    Unity's bakeAxisConversion puts Blender +Y on Unity +Z, i.e. Unity +Z = file -Z (seen in Unity:
    the stale +Y pose faced +Z, the -Y build faced -Z). Turned after the .blend is saved, so the gallery keeps -Y."""
    transform(arm, obj, Matrix.Rotation(math.pi, 4, "Z"))
    for o in bpy.context.scene.objects:
        o.select_set(o in (obj, arm))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=False,
        add_leaf_bones=False, use_armature_deform_only=True,
        armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=False, use_custom_props=False, path_mode="COPY", embed_textures=True,
        use_metadata=False)


def verify(path, sex, height, keys, piel, head_z):
    """Re-import with raw file axes (what Unity reads: Y up, Z forward)."""
    comun.reset_scene()
    for coll in (bpy.data.armatures, bpy.data.images):
        for b in list(coll):
            coll.remove(b)
    bpy.ops.import_scene.fbx(filepath=path, use_manual_orientation=True, axis_forward="Y", axis_up="Z")
    objs = list(bpy.context.scene.objects)
    meshes = [o for o in objs if o.type == "MESH"]
    arms = [o for o in objs if o.type == "ARMATURE"]
    assert len(meshes) == 1 and len(arms) == 1, [(o.name, o.type) for o in objs]
    me, ar = meshes[0], arms[0]
    for o in (me, ar):
        if o.parent is None:
            # plain -Z/Y export: Blender reads back the FBX axis rotation on the root (-90 X), which Unity bakes away
            rx, ry, rz = o.rotation_euler
            assert abs(ry) < 1e-4 and abs(rz) < 1e-4 and min(abs(rx), abs(rx + math.pi / 2)) < 1e-4, (o.name, tuple(o.rotation_euler))
            assert all(abs(c - 1) < 1e-4 for c in o.scale), (o.name, tuple(o.scale))
    assert any(m.type == "ARMATURE" and m.object == ar for m in me.modifiers), "not skinned"
    names = {b.name for b in ar.data.bones}
    missing = set(HUMANOID) - names
    assert not missing, missing
    assert not [n for n in names if n.endswith("_end") or n.startswith("J_")], names
    if sex == "f":
        assert {"LeftBust1", "LeftBust2", "RightBust1", "RightBust2"} <= names
    got = [k.name for k in me.data.shape_keys.key_blocks]
    assert got == keys, set(got) ^ set(keys)
    on = [k.name for k in me.data.shape_keys.key_blocks[1:] if k.value != 0]
    assert not on, ("shape keys not at 0", on)
    mw = me.matrix_world
    co = np.array([mw @ v.co for v in me.data.vertices])
    h = co[:, 1].max() - co[:, 1].min()
    assert abs(co[:, 1].min()) < 2e-3, ("feet not at y=0", co[:, 1].min())
    assert abs(h - height) < 0.01, ("height", h)
    # what Unity skins: the mesh deformed by the bone nodes as imported (no pose reset)
    ev = me.evaluated_get(bpy.context.evaluated_depsgraph_get())
    dco = np.array([ev.matrix_world @ v.co for v in ev.to_mesh().vertices])
    ev.to_mesh_clear()
    dh = dco[:, 1].max() - dco[:, 1].min()
    assert abs(dco[:, 1].min()) < 0.01 and abs(dh - height) < 0.01, ("skinned height", dh, dco[:, 1].min())
    head_rest = (ar.matrix_world @ ar.data.bones["Head"].head_local)[1]
    head_pose = (ar.matrix_world @ ar.pose.bones["Head"].head)[1]
    assert abs(head_rest - head_z) < 0.01 and abs(head_pose - head_z) < 0.01, ("Head bone", head_rest, head_pose, head_z)
    # world here = file axes after the root node (Y up); Unity forward (+Z) is file -Z (see export)
    top = co[co[:, 1] > height * 0.85]
    nose = top[np.argmin(top[:, 2])]
    heels = co[co[:, 1] < 0.03][:, 2].max()
    assert nose[2] < heels - 0.1, ("face not toward file -Z (Unity +Z)", nose[2], heels)
    # facing -Z with Y up (right-handed): the character's left is -X
    lh = ar.matrix_world @ ar.data.bones["LeftHand"].head_local
    assert lh.x < -0.5, ("left hand not on the character's left (-X)", tuple(lh))
    imgs = {i.name: i for i in bpy.data.images}
    assert all(i.packed_file for i in imgs.values()), [n for n, i in imgs.items() if not i.packed_file]
    assert any(piel in n for n in imgs), (piel, list(imgs))
    for m in me.data.materials:
        assert any(n.type == "TEX_IMAGE" and n.image for n in m.node_tree.nodes), ("no texture", m.name)
    return dict(height=round(h, 4), skinned_height=round(float(dh), 4), head_rest=round(float(head_rest), 4),
                head_pose=round(float(head_pose), 4), bones=len(names), keys=len(got) - 1, verts=len(me.data.vertices),
                tris=comun.triangles(me), materials=len(me.data.materials), images=len(imgs),
                nose_z=round(float(nose[2]), 3), heel_z=round(float(heels), 3))


# ------------------------------------------------------------------ main

def generate(sex):
    name = "humano_" + sex
    H = SEXES[sex]["height"]
    tex_dir = os.path.join(OUT, "texturas_" + sex)
    os.makedirs(tex_dir, exist_ok=True)
    j, arm, face, body = import_base(sex)
    dropped_keys = name_keys(face, j)
    cloth = strip_body(body)
    dropped_bones, moved = fix_bones(arm, [face, body], j)
    obj = merge(face, body, name)
    arm.name = arm.data.name = name + "_rig"
    place(arm, obj, H)
    for m in obj.data.materials:
        to_principled(m)
    holes = foot_holes(obj, arm)
    socks = paint_socks(obj, arm, name, tex_dir)
    bra = paint_bra(obj, name) if sex == "f" else None
    textures = save_textures(obj, tex_dir)
    dense = densify_bust(obj, arm, H) if sex == "f" else None
    if sex == "f":
        dense["nipple"] = densify_nipple(obj, H)
    if sex == "f":
        dense["belly_smooth_mm"] = belly_smooth(obj)
    stats, marks = add_creator_keys(obj, arm, sex, H)
    if sex == "f":
        marks["bust_auto_normal_corners"] = auto_normals_under(obj.data, "Bust_Big", soft=BUST_NORMAL_SOFT)
        marks["bust_chain_proj_mm"] = bust_chain(obj, arm, H)
        marks["nipple_verts"] = nipple_keys(obj, H, dict(marks["bust_chain_proj_mm"], Bust_Small=9.5))
    keys =[k.name for k in obj.data.shape_keys.key_blocks]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, name + ".blend"))
    fbx = os.path.join(OUT, name + ".fbx")
    head_z = arm.data.bones["Head"].head_local.z
    export(obj, arm, fbx)
    check = verify(fbx, sex, H, keys, name + "_piel", head_z)
    return dict(name=name, removed_materials=cloth, removed_bones=len(dropped_bones),
                weights_moved=moved, noop_keys_removed=dropped_keys, foot_hole_edges=holes,
                socks=socks, bra=bra, bust_dense=dense, textures=textures, landmarks=marks, key_max_disp_m=stats,
                keys=keys[1:], check=check)


def main():
    sexes = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["m", "f"]
    for s in sexes:
        r = generate(s)
        for k, v in r.items():
            print("@@ %s %s: %s" % (s, k, v))


if __name__ == "__main__":
    main()
