"""Mature female body ("Onee-san" archetype) as SHAPE KEYS on the common female body (humano_f).

    blender --background --factory-startup --python femenina_madura.py -- [build] [sheet] [kit]

Same mesh, same skeleton, same UV and texture as humano_f: the body type is three extra keys (0..1, blendable
with the creator keys like any other) and nothing else changes. Height is NOT touched (the creator scales it)
and neither are the bust keys (another chat owns them: Bust_Small/Big/Lift stay as they are).

    Madura_Cadera   wider hips with a pear taper (waist -> pelvis -> upper thigh), fuller glutes, a touch of waist
    Madura_Muslos   fuller thighs: most at the upper third, tapering to the knee, little on the inner side
    Madura_Cara     formal face: narrower cheeks, a longer and firmer chin, a straighter jaw, calmer eyes, a bit more nose

`build`  reads salida/Personajes/humano_f.blend (read only), adds the keys, saves salida/madura/humano_f_madura.blend
         and exports salida/madura/humano_f_madura.fbx (NOT Resources/: the author has not approved it yet).
`sheet`  docs/galeria/personajes/madura_comparacion.png (young base vs mature at 100 %: front, three quarters, profile, back)
         and madura_cara.png (face close-ups).
`kit`    puts the finished female kit (salida/Armaduras/brazos_f.blend, the whole kit without helmet) on the mature body: every piece gets the
         three keys through a bound Surface Deform (as femenina_peto.copy_keys does for the creator keys) and
         docs/galeria/personajes/madura_kit.png shows how much breaks; prints the collision counts.
The fields come from personajes_vroid.fields (the same position/weight fields as the creator keys), so the keys
are rebuilt on any rebuilt humano_f (new bust keys included) by running `build` again.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402  (tile, export)
import armadura_peto as pa  # noqa: E402  (outline, poke)
import armadura_peto_placas as pp  # noqa: E402  (review_light)
import femenina_peto as fp  # noqa: E402  (arms_down, smooth_keys; sets the female arm spread)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402  (fields, export, verify)

SRC = os.path.join(pv.OUT, "humano_f.blend")
OUT = os.path.join(DIR, "salida", "madura")
BLEND = os.path.join(OUT, "humano_f_madura.blend")
FBX = os.path.join(OUT, "humano_f_madura.fbx")
KIT = os.path.join(DIR, "salida", "Armaduras", "brazos_f.blend")   # the whole female kit (the newest one, no helmet)
H = 1.70
K = H / 1.70
KEYS = ["Madura_Cadera", "Madura_Muslos", "Madura_Cara"]

# ------------------------------------------------------------------ numbers (all in one place)
HIPS = dict(
    x=0.20,            # outward push at the hip line (the creator's Hips_Wide is 0.18 of the half width)
    up=0.095, down=0.170,   # gaussian sigma (x height) above / below the hip joint: steep to the waist, long onto the thigh
    depth=0.45,        # share of the forward/back growth of the pelvis (the creator key uses 0.3)
    glutes=0.17,       # fuller buttocks (Glutes_Big is 0.30)
    waist=0.0,         # (was -0.07: a pinched waist next to the wide hips looked unreal; the author wants a natural waist)
    belly=0.08,        # a little softness on the lower abdomen instead of the young body's flat, hollow one
)
THIGHS = dict(
    r=0.18,            # radial growth of the thigh at its fullest (Thighs_Thick is 0.25 along the whole bone)
    peak=0.30, sigma=0.32,   # where along the bone (0 hip, 1 knee) it is fullest, and how wide
    knee=0.30,         # share kept at the knee end
    inner=0.30,        # share kept on the side facing the other leg (they nearly touch at rest)
)
FACE = dict(
    cheeks=-0.10,      # narrower cheeks: less round (Face_Round is +0.14)
    jaw=0.0,           # (the lower face keeps its width: the jaw is defined by the corner below, not by narrowing)
    chin=0.55,         # longer chin (Chin_Long is 1.0 = 10 mm)
    chin_wide=0.005,   # m: the chin tip is broadened (the young V chin is a point)
    angle=0.0055,      # m: jaw corner pushed out (squarer, defined mandible) where the cheeks above are narrowed
    eye_h=-0.03,       # eyes much less tall and wider (references: mature eyes are almond, wider than tall)
    eye_w=0.04,
    droop=0.0,        # outer corner lower (gentle, sleepy line): a small rotation of each eye
    nose=0.12,
    # VRoid's own eye keys baked in: a half-closed lid and a gentle drooping outer corner move lids, lashes and
    # eye shapes together (a plain scale of the eye only squashed the lash line). The game's Blink adds on top of this.
    brow_drop=0.005,   # m: eyebrows come down toward the eye (references: brows close above the lid; the lowered lid made the gap huge)
    mouth_x=0.06, mouth_z=0.16,   # fuller mouth: scale of the mouth mesh about its centre (the young one is tiny)
    lid={"Blink": 0.12, "Fcl_EYE_Sorrow": 0.15},   # (0.15 / 0.40 pulled the eyes too far down: the author asked for a more central look)
)


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def gauss(x, mu, sig):
    return np.exp(-0.5 * ((x - mu) / sig) ** 2)


# ------------------------------------------------------------------ keys

def mature_displacements(obj, arm):
    """Return (P, {key: displacement}) at value 1, built from the creator's own fields."""
    P, F, marks = pv.fields(obj, arm, "f", H)
    x, y, z = P.T
    me = obj.data
    gi = {g.name: g.index for g in obj.vertex_groups}
    W = np.zeros((len(P), len(gi)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight

    def w(*names):
        return sum(W[:, gi[n]] for n in names if n in gi)

    bones = arm.data.bones
    hip_z = marks["hip_z"]
    hy = bones["Hips"].head_local.y
    D = {}

    # --- hips: own band (steep above, long below) so the waist does not widen with the pelvis
    pelvis = w("Hips", "Spine", "LeftUpperLeg", "RightUpperLeg")
    sig = np.where(z > hip_z, HIPS["up"], HIPS["down"]) * H
    band = pelvis * np.exp(-0.5 * ((z - hip_z) / sig) ** 2)
    hipf = np.stack([x * HIPS["x"], HIPS["depth"] * 0.3 * (y - hy), 0 * x], 1) * band[:, None]
    D["Madura_Cadera"] = hipf + HIPS["glutes"] * F["glutes"] + HIPS["waist"] * F["waist"] + HIPS["belly"] * F["belly"]

    # --- thighs: radial, fullest at the upper third, little on the inner side
    d = np.zeros_like(P)
    for s, name in ((1, "LeftUpperLeg"), (-1, "RightUpperLeg")):
        hd = np.array(bones[name].head_local)
        tl = np.array(bones[name.replace("Upper", "Lower")].head_local)
        ax = tl - hd
        t = np.clip((P - hd) @ ax / (ax @ ax), 0, 1)
        r = P - (hd + t[:, None] * ax)
        prof = THIGHS["knee"] + (1 - THIGHS["knee"]) * gauss(t, THIGHS["peak"], THIGHS["sigma"])
        inner = np.where(s * r[:, 0] < 0, THIGHS["inner"], 1.0)
        inner = 1 - (1 - inner) * smooth(np.abs(r[:, 0]) / 0.02)        # no step across x = the leg axis
        d += w(name)[:, None] * r * (THIGHS["r"] * prof * inner)[:, None]
    D["Madura_Muslos"] = d

    # --- face
    # the ears sit at |x| > 0.09 behind y = 0: the face fields must not drag them in
    ear = smooth((np.abs(x) - 0.080) / 0.020) * smooth((y + 0.01) / 0.03)
    keep = (1 - ear)[:, None]
    head = np.clip(w("Head", "LeftEye", "RightEye"), 0, 1)
    fwd = np.clip((0.045 - y) / 0.09, 0, 1)
    jz = marks["chin_z"] + 0.45 * (marks["mouth_z"] - marks["chin_z"])
    angle = np.stack([np.sign(x) * FACE["angle"], 0 * x, 0 * x], 1) * (
        head * fwd * gauss(z, jz, 0.014) * smooth((np.abs(x) - 0.012) / 0.02) * (1 - ear))[:, None]
    ax = np.abs(x)
    chinw = np.stack([np.sign(x) * FACE["chin_wide"], 0 * x, 0 * x], 1) * (
        head * fwd * gauss(z, marks["chin_z"] + 0.010, 0.013) * smooth(ax / 0.008) * gauss(ax, 0.022, 0.016))[:, None]
    # brows and mouth: material vertex sets of the face
    mats = [m.name for m in me.materials]
    fidx = np.zeros(len(P), int)
    for poly in me.polygons:
        fidx[list(poly.vertices)] = poly.material_index

    def verts_of(tag):
        return np.isin(fidx, [i for i, n in enumerate(mats) if tag in n])

    brow = np.zeros_like(P)
    brow[verts_of("FaceBrow"), 2] = -FACE["brow_drop"]
    mm = verts_of("FaceMouth")
    mc = P[mm].mean(0)
    mouth = np.zeros_like(P)
    mouth[mm, 0] = (P[mm, 0] - mc[0]) * FACE["mouth_x"]
    mouth[mm, 2] = (P[mm, 2] - mc[2]) * FACE["mouth_z"]
    lids = np.zeros_like(P) + brow + mouth
    kbs = obj.data.shape_keys.key_blocks
    for kname, amount in FACE["lid"].items():
        co = np.empty(len(P) * 3)
        kbs[kname].data.foreach_get("co", co)
        lids += amount * (co.reshape(-1, 3) - P)
    D["Madura_Cara"] = lids + ((FACE["cheeks"] * F["cheeks"] + FACE["jaw"] * F["jaw"]) * keep + FACE["chin"] * F["chin"]
                        + FACE["nose"] * F["nose"] + angle + chinw + eyes_field(obj, P, F))
    return P, D, marks


def eyes_field(obj, P, F):
    """Calmer eyes: the creator's `eyes` field is radial (x, z) about each eye; scale z and x separately."""
    ey = F["eyes"]
    out = np.zeros_like(ey)
    out[:, 0] = FACE["eye_w"] * ey[:, 0]
    out[:, 2] = FACE["eye_h"] * ey[:, 2] - FACE["droop"] * np.sign(P[:, 0]) * ey[:, 0]
    return out


def add_keys(obj, arm):
    P, D, marks = mature_displacements(obj, arm)
    stats = {}
    for name in KEYS:
        kb = obj.shape_key_add(name=name, from_mix=False)
        kb.data.foreach_set("co", (P + D[name]).ravel())
        kb.value = 0.0
        mag = np.linalg.norm(D[name], axis=1)
        left, right = mag[P[:, 0] > 0.001].sum(), mag[P[:, 0] < -0.001].sum()
        assert abs(left - right) <= 0.06 * max(left, right) + 1e-6, (name, left, right)
        stats[name] = round(float(mag.max()), 4)
    return stats


# ------------------------------------------------------------------ build + export

def build():
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=SRC)
    obj, arm = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
    for o in bpy.data.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = arm    # pv.export needs an active object
    assert not any(k.startswith("Madura_") for k in obj.data.shape_keys.key_blocks.keys())
    stats = add_keys(obj, arm)
    print("@@ max displacement (m):", stats)
    keys = [k.name for k in obj.data.shape_keys.key_blocks]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    head_z = arm.data.bones["Head"].head_local.z
    bpy.context.view_layer.objects.active = arm    # pv.export needs an active object (the save drops it)
    arm.select_set(True)
    pv.export(obj, arm, FBX)
    print("@@ check:", pv.verify(FBX, "f", H, keys, "humano_f_piel", head_z))
    # (run the three steps in separate calls when driving it from the live Blender: verify resets the scene)


# ------------------------------------------------------------------ sheets

def stage(path=BLEND):
    """Open a .blend and set up the review scene like personajes_galeria.open_sex."""
    bpy.ops.wm.open_mainfile(filepath=path)
    for o in bpy.data.objects:
        o.select_set(False)
    scene = bpy.context.scene
    names = {o.name for o in bpy.data.objects}
    if "sol" not in names:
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
        scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = pg.BG + (1,)
        scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
        cam.data.type = "ORTHO"
        scene.collection.objects.link(cam)
        scene.camera = cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "Standard"
    pp.review_light()
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("humano_"))   # humano_f or humano_m
    return body, bpy.data.objects[body.name + "_rig"]


def set_mature(objs, v, face=None):
    """Value v on the three body keys of every object that has them (face: separate value for Madura_Cara)."""
    for o in objs:
        kb = o.data.shape_keys.key_blocks if o.data.shape_keys else {}
        for n in KEYS:
            if n in kb:
                kb[n].value = (v if face is None or n != "Madura_Cara" else face)
    bpy.context.view_layer.update()


VIEWS = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]


def sheet(body, rig):
    tiles = os.path.join(OUT, "_tiles")
    os.makedirs(tiles, exist_ok=True)
    line = pa.outline(body, pa.OUTLINE[1])
    line.show_viewport = False
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    rows = []
    for label, v in (("joven", 0.0), ("madura", 1.0)):
        set_mature([body], v)
        rows.append([ap.tile(rig, rz, "%s %s" % (label, lab), os.path.join(tiles, "%s%d.png" % (label[0], i)),
                             0.86, 1.78) for i, (lab, rz) in enumerate(VIEWS)])
    set_mature([body], 0.0)
    pg.stitch(rows, os.path.join(pg.GAL, "madura_comparacion.png"))
    # body close-ups (hips, glutes, thighs): young, half, mature, three quarters from the front and the back, profile
    rows = []
    for rz_set in ((-35, "tres cuartos"), (-90, "perfil"), (150, "espalda 3/4")):
        row = []
        for label, v in (("joven", 0.0), ("media", 0.5), ("madura", 1.0)):
            set_mature([body], v, face=0.0)
            row.append(ap.tile(rig, rz_set[0], "%s %s" % (label, rz_set[1]),
                               os.path.join(tiles, "b%s%d.png" % (label, rz_set[0])), 0.80, 0.95))
        rows.append(row)
    set_mature([body], 0.0)
    pg.stitch(rows, os.path.join(pg.GAL, "madura_cuerpo_cerca.png"))
    # face close-ups: young, half, mature (front, three quarters, profile)
    rows = []
    pg.reset_pose(rig)
    for label, v in (("joven", 0.0), ("madura", 1.0)):
        set_mature([body], 0.0, face=v)
        rows.append([ap.tile(rig, rz, "cara %s %s" % (label, lab), os.path.join(tiles, "c%s%d.png" % (label[0], i)),
                             1.50, 0.34) for i, (lab, rz) in enumerate(VIEWS[:3])])
    set_mature([body], 0.0)
    pg.stitch(rows, os.path.join(pg.GAL, "madura_cara.png"))


# Test face (author's reference drawing, 2026-11-23): long narrow half-lidded eyes with a heavy upper lid, thin low
# brows, a narrow oval face with a fine pointed chin, small mouth. Only a try: it is an extra key, not in the FBX.
FACE_TEST = dict(FACE, cheeks=-0.15, jaw=-0.02, chin=0.45, chin_wide=0.0, angle=0.004, eye_h=-0.14, eye_w=0.08,
                 droop=0.05, brow_drop=0.007, mouth_x=0.0, mouth_z=0.0, nose=-0.03,
                 lid={"Blink": 0.28, "Fcl_EYE_Sorrow": 0.05})


def face_test():
    """Adds Madura_Cara_Prueba to the saved mature body and renders young / current / test faces."""
    global FACE
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    obj, arm = bpy.data.objects["humano_f"], bpy.data.objects["humano_f_rig"]
    keep, FACE = FACE, FACE_TEST
    try:
        P, D, _ = mature_displacements(obj, arm)
    finally:
        FACE = keep
    kb = obj.shape_key_add(name="Madura_Cara_Prueba", from_mix=False)
    kb.data.foreach_set("co", (P + D["Madura_Cara"]).ravel())
    kb.value = 0.0
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "humano_f_madura_prueba.blend"))
    body, rig = stage(os.path.join(OUT, "humano_f_madura_prueba.blend"))
    body.hide_render = False
    pg.reset_pose(rig)
    tiles = os.path.join(OUT, "_tiles")
    kbs = body.data.shape_keys.key_blocks
    rows = []
    for label, vals in (("joven", {}), ("actual", {"Madura_Cara": 1.0}), ("prueba", {"Madura_Cara_Prueba": 1.0})):
        for k in kbs:
            if k.name != "Basis":
                k.value = 0.0
        for n, v in vals.items():
            kbs[n].value = v
        bpy.context.view_layer.update()
        rows.append([ap.tile(rig, rz, "cara %s %s" % (label, lab), os.path.join(tiles, "p%s%d.png" % (label[0], i)),
                             1.50, 0.34) for i, (lab, rz) in enumerate(VIEWS[:3])])
    pg.stitch(rows, os.path.join(pg.GAL, "madura_cara_prueba.png"))


HAIR_STYLES = ("ondas", "lacio_largo")


def hair_sheet(styles=HAIR_STYLES):
    """The mature body with a few long hair styles (plain colour, 100 % Head like the helmet sheets): front and
    three quarters of the head, and the whole upper body from three quarters."""
    import femenina_casco as fc
    body, rig = stage()
    body.hide_render = False
    set_mature([body], 1.0)
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(OUT, "_tiles")
    rows = []
    for st in styles:
        hair = fc.rigid_hair(st, rig)
        hair.hide_render = False
        rows.append([ap.tile(rig, rz, "%s %s" % (st, lab), os.path.join(tiles, "h_%s_%s.png" % (st, lab.replace(" ", "_"))), pz, ort)
                     for lab, rz, pz, ort in (("frente", 0, 1.50, 0.42), ("tres cuartos", -35, 1.50, 0.42),
                                              ("cuerpo", -35, 1.25, 0.95))])
        hair.hide_render = True
    pg.stitch(rows, os.path.join(pg.GAL, "madura_peinados.png"))


def main(args):
    if "build" in args or not args:
        build()
    if "sheet" in args or not args:
        body, rig = stage()
        sheet(body, rig)
    if "facetest" in args:
        face_test()
    if "hair" in args:
        hair_sheet()
    if "kit" in args:
        import femenina_madura_kit as mk
        mk.run()


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
