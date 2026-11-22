"""Review sheets for the base characters (run personajes.py first).

    blender --background --factory-startup --python personajes_galeria.py [-- sheet ...]

Sheets (docs/galeria/personajes/): vistas, cabezas, claves_cuerpo, claves_cara,
combinaciones, poses. Each tile is rendered alone (subject at the origin,
orthographic camera from the front) and the tiles are stitched with numpy.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import personajes as pj  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(DIR))
GAL = os.path.join(ROOT, "docs", "galeria", "personajes")
TILES = os.path.join(pj.OUT, "_tiles")
SEXES = (("m", "Hombre"), ("f", "Mujer"))
BG = (0.60, 0.62, 0.66)


# ------------------------------------------------------------------ scene

def open_sex(sex):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(pj.OUT, "humano_%s.blend" % sex))
    scene = bpy.context.scene
    body = bpy.data.objects["humano_" + sex]
    rig = bpy.data.objects["humano_%s_rig" % sex]
    for o in bpy.data.objects:    # saved selected: an edit-mode op on a piece (smart_project) would remap the body UVs
        o.select_set(False)
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
    sun.data.energy = 3.2
    sun.data.angle = math.radians(8)
    sun.rotation_euler = (math.radians(40), math.radians(-25), math.radians(20))
    scene.collection.objects.link(sun)
    fill = bpy.data.objects.new("relleno", bpy.data.lights.new("relleno", "SUN"))
    fill.data.energy = 0.8
    fill.rotation_euler = (math.radians(70), 0, math.radians(200))
    scene.collection.objects.link(fill)
    scene.world = bpy.data.worlds.new("mundo")
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = BG + (1,)
    bg.inputs["Strength"].default_value = 0.9
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    scene.collection.objects.link(cam)
    scene.camera = cam
    r = scene.render
    r.engine = "BLENDER_EEVEE"
    r.film_transparent = False
    scene.view_settings.view_transform = "Standard"
    body.hide_render = True
    return body, rig


def snapshot(body, name):
    """Static copy of the posed, shape-keyed body."""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(body.evaluated_get(dg), depsgraph=dg)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.matrix_world = body.matrix_world.copy()
    o.hide_render = True
    return o


def label_obj(text):
    cu = bpy.data.curves.new("lbl", "FONT")
    cu.body = text
    cu.align_x = "CENTER"
    ob = bpy.data.objects.new("lbl", cu)
    mat = bpy.data.materials.new("lbl")
    mat.diffuse_color = (0.03, 0.03, 0.03, 1)
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.02, 0.02, 1)
    mat.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (0, 0, 0, 1)
    cu.materials.append(mat)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def render_tile(obj, pivot, rz, ortho, res, text, path):
    """Render obj alone, turned rz degrees about the vertical through pivot."""
    scene = bpy.context.scene
    base = obj.matrix_world.copy()
    obj.matrix_world = (Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(rz), 4, "Z")
                        @ Matrix.Translation(-pivot) @ base)
    obj.hide_render = False
    cam = scene.camera
    cam.data.ortho_scale = ortho
    cam.location = pivot + Vector((0, -20, 0))
    cam.rotation_euler = (math.radians(90), 0, 0)
    scene.render.resolution_x, scene.render.resolution_y = res
    aspect = res[1] / res[0]
    h = ortho * min(1.0, aspect)
    lbl = label_obj(text)
    lbl.data.size = h * 0.055
    lbl.location = pivot + Vector((0, -5, -h / 2 + h * 0.02))
    lbl.rotation_euler = (math.radians(90), 0, 0)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    obj.hide_render = True
    obj.matrix_world = base
    bpy.data.objects.remove(lbl)
    return path


def stitch(rows, out):
    """rows: list of lists of PNG paths (same size within a row)."""
    imgs = []
    for row in rows:
        line = []
        for p in row:
            im = bpy.data.images.load(p)
            w, h = im.size
            a = np.empty(w * h * 4, dtype=np.float32)
            im.pixels.foreach_get(a)
            line.append(a.reshape(h, w, 4))
            bpy.data.images.remove(im)
        imgs.append(line)
    width = max(sum(t.shape[1] for t in line) for line in imgs)
    rows_px = []
    for line in imgs:
        strip = np.concatenate(line, axis=1)
        if strip.shape[1] < width:
            pad = np.ones((strip.shape[0], width - strip.shape[1], 4), np.float32)
            pad[..., :3] = BG
            strip = np.concatenate([strip, pad], axis=1)
        rows_px.append(strip)
    full = np.concatenate(rows_px[::-1], axis=0)   # Blender images start at the bottom
    h, w = full.shape[:2]
    img = bpy.data.images.new("hoja", w, h, alpha=False)
    img.pixels.foreach_set(full.ravel())
    img.filepath_raw = out
    img.file_format = "PNG"
    os.makedirs(os.path.dirname(out), exist_ok=True)
    img.save()
    bpy.data.images.remove(img)
    print("sheet:", out)


# ------------------------------------------------------------------ posing

def reset_pose(rig):
    for pb in rig.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


def rotw(rig, bone, axis, deg):
    """Rotate a pose bone about its head by a world-space axis."""
    pb = rig.pose.bones[bone]
    h = pb.head.copy()
    R = Matrix.Rotation(math.radians(deg), 4, Vector(axis).normalized())
    pb.matrix = Matrix.Translation(h) @ R @ Matrix.Translation(-h) @ pb.matrix
    bpy.context.view_layer.update()


def twist(rig, bone, deg):
    pb = rig.pose.bones[bone]
    rotw(rig, bone, (pb.tail - pb.head), deg)


def aim(rig, bone, target):
    pb = rig.pose.bones[bone]
    cur = (pb.tail - pb.head).normalized()
    want = (Vector(target) - pb.head).normalized()
    q = cur.rotation_difference(want)
    rotw(rig, bone, q.axis, math.degrees(q.angle))


def side(rig, s, bone, axis, deg):
    """Mirror helper: s=+1 left, -1 right (Y and Z rotations flip)."""
    name = ("Left" if s > 0 else "Right") + bone
    ax = Vector(axis)
    if s < 0:
        deg = -deg if ax.x == 0 else deg
    rotw(rig, name, ax, deg)


def mx(s, p):
    return (p[0] * s, p[1], p[2])


def pose_elbow(r, k):
    for s in (1, -1):
        side(r, s, "LowerArm", (0, 0, 1), -90)


def pose_knee(r, k):
    rotw(r, "LeftUpperLeg", (1, 0, 0), -90)
    rotw(r, "LeftLowerLeg", (1, 0, 0), 90)


def pose_arms_down(r, k):
    for s in (1, -1):
        side(r, s, "Shoulder", (0, 1, 0), 5)
        side(r, s, "UpperArm", (0, 1, 0), 78)


def pose_head(r, k):
    rotw(r, "Neck", (0, 0, 1), 15)
    rotw(r, "Head", (0, 0, 1), 30)


def pose_twist(r, k):
    for b in ("Spine", "Chest", "UpperChest"):
        rotw(r, b, (0, 0, 1), 15)


def pose_overhead(r, k):
    for s in (1, -1):
        side(r, s, "Shoulder", (0, 1, 0), -22)
        side(r, s, "UpperArm", (0, 1, 0), -62)
        side(r, s, "UpperArm", (1, 0, 0), -12)


def pose_grip(r, k):
    for s in (1, -1):
        aim(r, ("Left" if s > 0 else "Right") + "UpperArm", Vector(mx(s, (0.20, -0.20, 1.17))) * k)
        aim(r, ("Left" if s > 0 else "Right") + "LowerArm", Vector(mx(s, (0.035, -0.40, 1.25))) * k)
        aim(r, ("Left" if s > 0 else "Right") + "Hand", Vector(mx(s, (0.05, -0.52, 1.28))) * k)
    pose_fist(r, k)


def pose_fist(r, k):
    """Both hands closed as around a handle: fingers curl about each bone's
    own X axis (palm side), the thumb wraps over them."""
    for sd in ("Left", "Right"):
        for f, curl in (("Index", (70, 90, 50)), ("Middle", (75, 90, 50)),
                        ("Ring", (80, 90, 50)), ("Little", (85, 85, 50))):
            for seg, deg in zip(("Proximal", "Intermediate", "Distal"), curl):
                b = sd + f + seg
                rotw(r, b, r.pose.bones[b].matrix.to_3x3().col[0], deg)
        rotw(r, sd + "ThumbProximal", (0, 0, 1), 30 if sd == "Left" else -30)
        for seg, deg in (("Proximal", 25), ("Intermediate", 35), ("Distal", 35)):
            b = sd + "Thumb" + seg
            rotw(r, b, r.pose.bones[b].matrix.to_3x3().col[0], deg)


def pose_wrist(r, k):
    side(r, 1, "LowerArm", (0, 0, 1), -60)
    twist(r, "LeftLowerArm", 45)    # Unity spreads hand twist onto the forearm
    twist(r, "LeftHand", 45)
    pb = r.pose.bones["LeftHand"]
    rotw(r, "LeftHand", pb.matrix.to_3x3().col[0], 60)


def pose_lunge(r, k):
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -0.30 * k)) @ pb.matrix
    bpy.context.view_layer.update()
    rotw(r, "LeftUpperLeg", (1, 0, 0), -80)
    rotw(r, "LeftLowerLeg", (1, 0, 0), 100)
    rotw(r, "RightUpperLeg", (1, 0, 0), 45)
    rotw(r, "RightLowerLeg", (1, 0, 0), 25)
    rotw(r, "Spine", (1, 0, 0), -8)


def pose_parry(r, k):
    for b in ("Spine", "Chest", "UpperChest"):
        rotw(r, b, (0, 0, 1), -15)
    aim(r, "RightUpperArm", Vector((0.02, -0.30, 1.30)) * k)
    aim(r, "RightLowerArm", Vector((0.28, -0.34, 1.50)) * k)
    side(r, 1, "UpperArm", (0, 1, 0), 70)


POSES = [
    ("Codos 90", pose_elbow), ("Rodilla 90", pose_knee),
    ("Brazos abajo", pose_arms_down), ("Cabeza 45", pose_head),
    ("Torso 45", pose_twist), ("Brazos arriba", pose_overhead),
    ("Agarre a dos manos", pose_grip), ("Muneca 60 + giro 90", pose_wrist),
    ("Zancada", pose_lunge), ("Parada", pose_parry),
]

COMBOS = {
    "m": [("Delgado alto", {"Weight_Thin": 1.0}, 1.06),
          ("Pesado bajo", {"Weight_Heavy": 1.0, "Belly": 0.8, "Face_Round": 1.0}, 0.92),
          ("Musculoso", {"Muscle": 1.0, "Shoulders_Wide": 1.0, "Chest_Big": 0.7, "Jaw_Wide": 1.0}, 1.02),
          ("Rasgos mezclados", {"Nose_Long": 1.0, "Eyes_Big": 0.6, "Ears_Big": 1.0, "Chin_Long": 1.0,
                                "Cheekbones": 1.0}, 1.0)],
    "f": [("Delgada alta", {"Weight_Thin": 1.0, "Face_Long": 0.6}, 1.06),
          ("Curvas", {"Hips_Wide": 1.0, "Chest_Big": 0.8, "Weight_Heavy": 0.4, "Lips_Full": 1.0}, 0.97),
          ("Atletica", {"Muscle": 1.0, "Shoulders_Wide": 0.6, "Weight_Thin": 0.3}, 1.0),
          ("Rasgos mezclados", {"Eyes_Big": 1.0, "Eyes_Tilt": 1.0, "Nose_Wide": 0.7, "Face_Round": 1.0,
                                "Lips_Full": 0.6}, 0.94)],
}

BODY_KEYS = ["Weight_Thin", "Weight_Heavy", "Muscle", "Shoulders_Wide", "Hips_Wide", "Chest_Big", "Belly"]
FACE_KEYS = ["Face_Round", "Face_Long", "Jaw_Wide", "Chin_Long", "Cheekbones", "Nose_Long",
             "Nose_Wide", "Eyes_Big", "Eyes_Apart", "Eyes_Tilt", "Lips_Full", "Ears_Big"]


# ------------------------------------------------------------------ sheets

def set_keys(body, values):
    for kb in body.data.shape_keys.key_blocks[1:]:
        kb.value = values.get(kb.name, 0.0)
    bpy.context.view_layer.update()


def tiles_for(sex, title, sheets):
    body, rig = open_sex(sex)
    k = pj.SEXES[sex]["height"] / 1.80
    out = {}
    os.makedirs(TILES, exist_ok=True)

    def t(name, obj, pivot, rz, ortho, res, text):
        return render_tile(obj, Vector(pivot), rz, ortho, res, text,
                           os.path.join(TILES, "%s_%s.png" % (sex, name)))

    rest = snapshot(body, "rest")
    head_c = Vector((0, 0, 1.675 * k))
    if "vistas" in sheets:
        out["vistas"] = [t("v%d" % i, rest, (0, 0, 0.93 * k), rz, 2.05, (520, 520), "%s %s" % (title, lab))
                         for i, (rz, lab) in enumerate([(0, "frente"), (-35, "tres cuartos"),
                                                        (-90, "lado"), (180, "espalda")])]
    if "cabezas" in sheets:
        hand = Vector((0.80 * k, 0, 1.43 * k))
        row = [t("h%d" % i, rest, head_c, rz, 0.34, (360, 360), "%s %s" % (title, lab))
               for i, (rz, lab) in enumerate([(0, "frente"), (-35, "tres cuartos"), (-90, "lado")])]
        top = snapshot(body, "mano")
        top.matrix_world = Matrix.Rotation(math.radians(90), 4, "X") @ top.matrix_world
        piv = Matrix.Rotation(math.radians(90), 4, "X") @ hand
        row.append(t("mano_arriba", top, piv, 0, 0.34, (360, 360), "mano (dorso)"))
        row.append(t("mano_frente", rest, hand, 0, 0.34, (360, 360), "mano (frente)"))
        row.append(t("pie", rest, Vector((0.11 * k, -0.08, 0.10)), -90, 0.34, (360, 360), "pie (lado)"))
        out["cabezas"] = row
    if "claves_cuerpo" in sheets:
        row = []
        for name in ["Basis"] + BODY_KEYS:
            set_keys(body, {name: 1.0})
            sn = snapshot(body, name)
            row.append(t("kb_" + name, sn, (0, 0, 0.93 * k), -30, 2.05, (420, 420), name))
        set_keys(body, {})
        out["claves_cuerpo"] = [row[:4], row[4:]]
    if "claves_cara" in sheets:
        cells = []
        for name in ["Basis"] + FACE_KEYS:
            set_keys(body, {name: 1.0})
            sn = snapshot(body, name)
            cells.append(t("kf_" + name, sn, head_c, -25, 0.32, (300, 300), name))
        set_keys(body, {})
        out["claves_cara"] = [cells[:7], cells[7:]]
    if "combinaciones" in sheets:
        row = []
        for i, (lab, keys, height) in enumerate(COMBOS[sex]):
            set_keys(body, keys)
            rig.pose.bones["Hips"].scale = (height,) * 3
            bpy.context.view_layer.update()
            sn = snapshot(body, lab)
            zmin = min((sn.matrix_world @ v.co).z for v in sn.data.vertices)
            sn.matrix_world = Matrix.Translation((0, 0, -zmin)) @ sn.matrix_world
            row.append(t("c%d" % i, sn, (0, 0, 0.98 * k), -30, 2.15, (360, 360),
                         "%s (altura x%.2f)" % (lab, height)))
            row.append(t("ch%d" % i, sn, Vector((0, 0, 1.675 * k * height)), -25, 0.34,
                         (360, 360), ""))
            rig.pose.bones["Hips"].scale = (1, 1, 1)
        set_keys(body, {})
        out["combinaciones"] = row
    if "poses" in sheets:
        cells = []
        for i, (lab, fn) in enumerate(POSES):
            reset_pose(rig)
            fn(rig, k)
            sn = snapshot(body, lab)
            cells.append(t("p%d" % i, sn, (0, 0, 0.98 * k), -30, 2.3, (420, 420), "%s %s" % (title, lab)))
        reset_pose(rig)
        out["poses"] = [cells[:5], cells[5:]]
    if "poses_cerca" in sheets:
        cells = []
        for i, (lab, fn, piv, rz, top) in enumerate([
                ("Hombros arriba", pose_overhead, (0.17, 0.0, 1.50), -60, False),
                ("Axila, brazos abajo", pose_arms_down, (0.17, 0.0, 1.33), -90, False),
                ("Codo 90 (arriba)", pose_elbow, (0.45, -0.10, 1.43), 0, True),
                ("Muneca 60 + giro 90", pose_wrist, (0.605, -0.21, 1.43), 60, False),
                ("Puno (dorso)", pose_fist, (0.80, 0.0, 1.43), 0, True),
                ("Puno (frente)", pose_fist, (0.80, 0.0, 1.42), 0, False),
                ("Agarre a dos manos", pose_grip, (0.03, -0.42, 1.26), -25, False),
                ("Cadera en zancada", pose_lunge, (0.05, -0.10, 0.66), -70, False)]):
            reset_pose(rig)
            fn(rig, k)
            sn = snapshot(body, lab)
            pv = Vector(piv) * k
            if top:   # look from above: turn the copy so its top faces the camera
                turn = Matrix.Rotation(math.radians(90), 4, "X")
                sn.matrix_world = turn @ sn.matrix_world
                pv = turn @ pv
            cells.append(t("pc%d" % i, sn, pv, rz, 0.5 if i not in (4, 5) else 0.32, (400, 400),
                           "%s %s" % (title, lab)))
        reset_pose(rig)
        out["poses_cerca"] = [cells[:4], cells[4:]]
    return out


def main():
    sheets = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [
        "vistas", "cabezas", "claves_cuerpo", "claves_cara", "combinaciones", "poses", "poses_cerca"]
    res = {s: tiles_for(s, t, sheets) for s, t in SEXES}
    for name in sheets:
        rows = []
        for s, _ in SEXES:
            v = res[s][name]
            rows += v if isinstance(v[0], list) else [v]
        stitch(rows, os.path.join(GAL, "personajes_%s.png" % name))


if __name__ == "__main__":
    main()
