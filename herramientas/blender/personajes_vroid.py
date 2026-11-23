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
    "f": {"Bust_Small": {"bust": -0.30}, "Bust_Big": {"bust": 0.40}},
    "m": {"Chest_Big": {"pecs": 0.30}},
}
EXTRA_SEX = {   # added to the shared keys per sex
    "f": {"Weight_Heavy": {"bust": 0.15}, "Muscle_High": {"pecs": 0.08}},
    "m": {"Weight_Heavy": {"pecs": 0.10}, "Muscle_High": {"pecs": 0.35}},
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

def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def gauss(x, mu, sig):
    return np.exp(-0.5 * ((x - mu) / sig) ** 2)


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
    if sex == "f":
        bust = np.zeros_like(P)
        for s in sides:
            b1, b2 = bones[s + "Bust1"], bones[s + "Bust2"]
            c = np.array(b1.head_local) + 0.5 * (np.array(b2.head_local) - np.array(b1.head_local))
            bust += w(s + "Bust1", s + "Bust2")[:, None] * (P - c)
        F["bust"] = bust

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
    stats, marks = add_creator_keys(obj, arm, sex, H)
    keys = [k.name for k in obj.data.shape_keys.key_blocks]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, name + ".blend"))
    fbx = os.path.join(OUT, name + ".fbx")
    head_z = arm.data.bones["Head"].head_local.z
    export(obj, arm, fbx)
    check = verify(fbx, sex, H, keys, name + "_piel", head_z)
    return dict(name=name, removed_materials=cloth, removed_bones=len(dropped_bones),
                weights_moved=moved, noop_keys_removed=dropped_keys, foot_hole_edges=holes,
                socks=socks, bra=bra, textures=textures, landmarks=marks, key_max_disp_m=stats,
                keys=keys[1:], check=check)


def main():
    sexes = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["m", "f"]
    for s in sexes:
        r = generate(s)
        for k, v in r.items():
            print("@@ %s %s: %s" % (s, k, v))


if __name__ == "__main__":
    main()
