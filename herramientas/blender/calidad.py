"""Armour quality gate: numbers and close-ups for every test pose before the author sees a piece.

    blender -b salida/Armaduras/<kit>.blend --python calidad.py -- [piece ...] [arq=<archetype>]
            [poses=abajo,guardia] [base] [noqa] [nocrops]

Runs on a saved kit .blend (the rig, the VRoid body humano_f/humano_m and the pieces skinned to it). For
every pose of the armour book's table 9 (kit-armaduras §9; female kits with the heel pose and the Sit keys
driven as in Unity) it measures each armour / clothing mesh on the rig:
  piel     forbidden skin seen by 12 cameras: flat render with the skin pure red where the archetype keeps it
           covered (ALLOW). Red patches -> size in mm2 and the body bone under them. Gaps between plates
           show up here (a gap is skin seen from outside).
  cuerpo   piece vertices inside the body without arms (nearest-face normal AND downward-ray parity), depth
  brazos   piece vertices inside the arm and hand skin (hand through a skirt, arm through the peto), depth
  pares    face pairs crossing between neighbour pieces (BVHTree.overlap); hundidas: vertices of one piece
           sunk inside another's plate shell (not for single-layer cloth), depth
  vuela    islands with nothing (skin, another piece, another island) within SUPPORT: plates that "fly"
  despegue stand-off from the skin per piece (p50, p90)
Plus blender-agent-skills qa_check.py per piece (normals, z-fighting at eps 2 mm, weights...) at rest, and
the weight symmetry per piece (simetria, a warning). The extreme poses (EXTREME: elbow 135, knee 120, seiza,
squat) are measured like the others but only warn: they stay out of the baseline and of the verdict.

Out: salida/calidad/<kit>/informe.json, resumen.txt, piel_<pose>.png (the 12 red views),
articulaciones_<pose>.png (armpit, elbow, hip, knee close-ups), defectos.png (close-up of every big patch
and the deepest crossings). Compares with calidad/<kit>.json (the baseline, in the repo; `base` writes it)
and exits with code 1 when anything got worse than the baseline by more than TOL.
"""
import glob
import json
import math
import os
import sys
import time

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
KIT = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
OUT = os.path.join(DIR, "salida", "calidad", KIT)
BASE = os.path.join(DIR, "calidad", KIT + ".json")

RES = 1024              # skin render size (px): a standing body is ~1.9 mm per px
# (azimuth, elevation): eye height around her, a little from above (a taller viewer), two from below
# (with -30 the cameras looked up inside the breastplate and saw the belly: not a gap anyone sees)
VIEWS = [(a, 0) for a in range(0, 360, 45)] + [(a, 20) for a in (0, 90, 180, 270)] + [(0, -15), (180, -15)]
MIN_PX = 6              # red patch kept from this many px (~20 mm2)
MERGE = 0.03            # patches on the same bone closer than this (m) in other views = one defect
SINK = 0.002            # inside deeper than this counts (as ab.poke)
NEAR = 0.08             # search radius for depths in the body (m; parity confirms)
PURE_ARM = 0.9          # arm faces for the 'brazos' test: arm/hand weight above this
ARM_NEAR = 0.025        # in an arm: beyond its half-thickness the nearest face is the far side (false hits)
SHELL_NEAR = 0.010      # in a plate shell (4-8 mm thick): deeper is the far side or a rolled rim
SUPPORT = 0.015         # an island with nothing within 15 mm flies (book 12: 1.5-2 cm)
SAMPLES = 64            # vertices sampled per island for the support test
SMALL = 60              # islands up to this many vertices are rivets or buttons (an icosphere rivet: 12)
RIVET_GAP = 0.002       # a rivet must touch its plate (qa_check's contact tolerance)
CROP = 384              # close-up size (px)
JOINT_ORTHO = 0.32      # close-up field (m)
DEFECT_ORTHO = 0.22
QUOTA = {"piel": 8, "vuela": 4, "brazos": 3, "cuerpo": 3, "hundida": 3}   # close-ups per kind (biggest first)
TOL = {"mm": 1.0, "mm2": 40.0, "n": 5, "rel": 0.10}   # worse than base by more than max(abs, rel * base)
WARN = {"mm2": 100.0, "mm": 10.0, "cruces": 50}        # absolute warnings, with or without a baseline
HARD = {"mm": 3.0, "cruces": 20}                        # what a cloth piece must be pushed off by colliders in Unity (D20)

HANDS = ("Hand", "Thumb", "Index", "Middle", "Ring", "Little")
ARM_BONES = ("Arm",) + HANDS                           # al.ARM_BONES
HEAD = ("Head", "Neck", "Eye")
# Skin that may be seen, per kit archetype: a bone name part, or (part, region(face centre at rest, joints)).
# shortcut: regions are by bone weights and rest height, not a painted mask; paint one if a cut needs it.
HIGH_CUT = ("Hips", lambda c, j: c.z < j["hip"].z + 0.06)       # the high-cut V leaves the hip side bare
# The open back of the knee (KNEE_PIT, LowerLeg behind the joint) is no longer allowed: the mail of rodilleras_f
# covers it since 2026-11-23 (DECISIONES: malla de cota atras de la rodilla).
FEMALE = HEAD + ("UpperArm", "LowerArm") + HANDS + ("UpperLeg", HIGH_CUT)    # bare arms and thighs
ALLOW = {
    "completa": FEMALE,
    "falda": FEMALE,
    "corto": FEMALE + ("Spine", "Chest"),               # bare belly under the crop top
    "masculino": HEAD + HANDS,                          # shirt and trousers under
    # light leather (cuero_ligero.py): what stays forbidden is the breast (Bust bones), the pelvis and the feet
    "cuero": FEMALE + ("Spine", "Chest", "Shoulder", "LowerLeg", ("Hips", lambda c, j: c.z > j["hip"].z + 0.03)),  # + the midriff
}


def allowed(bone, centre, joints, allow):
    for a in allow:
        part, region = (a, None) if isinstance(a, str) else a
        if part in bone and (region is None or region(centre, joints)):
            return True
    return False
COLOURS = [(0.55, 0.60, 0.70), (0.45, 0.55, 0.50), (0.62, 0.56, 0.45), (0.50, 0.50, 0.64),
           (0.64, 0.64, 0.64), (0.40, 0.48, 0.60), (0.58, 0.50, 0.58), (0.50, 0.62, 0.55),
           (0.66, 0.60, 0.52), (0.46, 0.46, 0.50)]
JOINTS = [("axila", "LeftUpperArm", ((45, -20), (135, -20))), ("codo", "LeftLowerArm", ((60, 0), (150, 0))),
          ("cadera", "LeftUpperLeg", ((45, 0), (135, 0))), ("rodilla", "LeftLowerLeg", ((45, 0), (135, 0)))]


# ------------------------------------------------------------------ kit and poses
def load_kit():
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("humano"))
    pieces = [o for o in bpy.data.objects if o.type == "MESH" and o is not body and o.find_armature() is rig]
    return rig, body, pieces


def pose_table(fem):
    import personajes_galeria as pg
    import armadura_brazos as ab
    import armadura_piernas as al
    down = lambda r, k: pg.pose_arms_down(r, k)    # noqa: E731  (femenina_peto swaps it for the 18 deg one)
    table = [("abajo", down), ("T", lambda r, k: None), ("adelante", ab.pose_forward), ("codo", ab.pose_bent),
             ("arriba", pg.pose_overhead), ("guardia", al.pose_fight), ("paso", al.pose_walk),
             ("sentada", al.pose_sit)]
    if fem:
        import femenina_brazos as fb
        import femenina_piernas as fl
        table[5] = ("guardia", fb.pose_guard)
        table[7] = ("muslo45", fl.pose_sit45)
        table.append(("sentada", fl.pose_sit))
    return pg, table + EXTREME_FNS


# Extreme poses (book 9, from blender-character-rigging stress_poses): the animation clips reach knee 146-157 deg
# and fists at the chin. Warnings only at first: kept out of the baseline and of the verdict.
# shortcut: the hips are not lowered onto the floor (every measure is piece against body); lower them if a
# floor test is ever added.
EXTREME = ("codo135", "rodilla120", "seiza", "cuclillas")


def pose_fists(r, k):
    """Arms forward at shoulder height (ab.pose_forward's upper arm), forearms folded up to the chin: ~135 deg."""
    import personajes_galeria as pg
    for s in (1, -1):
        pg.side(r, s, "UpperArm", (0, 0, 1), -80)
    for sd in ("Left", "Right"):
        pg.rotw(r, sd + "LowerArm", (1, 0, 0), -140)


def pose_legs(r, legs, spine=0):
    """legs: side -> (thigh forward deg, knee deg); arms down; spine leaning forward by spine deg."""
    import personajes_galeria as pg
    pg.pose_arms_down(r, 1.0)
    pg.rotw(r, "Spine", (1, 0, 0), -spine)
    for sd, (thigh, knee) in legs.items():
        pg.rotw(r, sd + "UpperLeg", (1, 0, 0), -thigh)
        pg.rotw(r, sd + "LowerLeg", (1, 0, 0), knee)


EXTREME_FNS = [
    ("codo135", pose_fists),
    # on one knee: left foot planted (90/90), right knee down behind with the shin on the floor (knee 120)
    ("rodilla120", lambda r, k: pose_legs(r, {"Left": (90, 90), "Right": (20, 120)})),
    ("seiza", lambda r, k: pose_legs(r, {"Left": (90, 150), "Right": (90, 150)})),     # kneeling on the shins
    ("cuclillas", lambda r, k: pose_legs(r, {"Left": (115, 140), "Right": (115, 140)}, spine=15)),  # deep squat
]


def set_pose(pg, rig, fn, fem, pieces):
    pg.reset_pose(rig)
    fn(rig, 1.0)
    if fem:     # the female sheets and Unity wear the heel pose; Sit keys driven by the thigh (book 18)
        import femenina_piernas as fl
        with open(os.path.join(DIR, "salida", "Armaduras", "tacon_f.json"), encoding="utf-8") as f:
            fl.LIFT[0] = json.load(f)["hip_lift_m"]
        fl.heel(rig)
        fl.drive_sit_keys(rig, pieces)
    bpy.context.view_layer.update()


# ------------------------------------------------------------------ geometry helpers
def snap(ob):
    """Evaluated (posed) mesh in world space: vertices (N x 3), polygons, unit polygon normals."""
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    co = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    nr = np.empty(len(me.polygons) * 3)
    me.polygons.foreach_get("normal", nr)
    polys = [tuple(p.vertices) for p in me.polygons]
    ev.to_mesh_clear()
    m = np.array(ob.matrix_world)
    co = co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
    nr = nr.reshape(-1, 3) @ m[:3, :3].T
    nr /= np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-12)
    return co, polys, nr


def bvh_of(co, polys, keep=None):
    """BVH of the polygons whose index is in keep (None: all); returns the BVH and the kept indices."""
    idx = list(range(len(polys))) if keep is None else list(keep)
    return BVHTree.FromPolygons(co.tolist(), [polys[i] for i in idx]), idx


def below(bvh, p):
    """Odd number of crossings straight down = inside a closed surface (femenina_piernas.inside)."""
    n, o, down = 0, p.copy(), Vector((0, 0, -1))
    for _ in range(16):
        hit = bvh.ray_cast(o, down, 3.0)[0]
        if hit is None:
            break
        n += 1
        o = hit + down * 1e-5
    return n % 2 == 1


def sunk(bvh, idx, nr, pts, parity=False, near=NEAR):
    """Points of pts behind the surface (by the surface's own normals) by more than SINK.
    Returns (count, max depth m, deepest point)."""
    n, deep, where = 0, 0.0, None
    for p in pts:
        loc, _, i, _ = bvh.find_nearest(p, near)
        if loc is None:
            continue
        d = -(p - loc).dot(Vector(nr[idx[i]]))
        if d > SINK and (not parity or below(bvh, p)):
            n += 1
            if d > deep:
                deep, where = d, p.copy()
    return n, deep, where


def islands(ob):
    """Island id per vertex of the mesh (topology does not change with the pose)."""
    me = ob.data
    par = list(range(len(me.vertices)))

    def root(a):
        while par[a] != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for e in me.edges:
        a, b = root(e.vertices[0]), root(e.vertices[1])
        if a != b:
            par[a] = b
    roots = [root(i) for i in range(len(par))]
    ids = {r: k for k, r in enumerate(dict.fromkeys(roots))}
    return np.array([ids[r] for r in roots])


def body_faces(body):
    """Per body polygon: skin?, arm/hand weight fraction, dominant bone name."""
    me = body.data
    names = [g.name for g in body.vertex_groups]
    w = np.zeros((len(me.vertices), len(names)))
    for v in me.vertices:
        for g in v.groups:
            w[v.index, g.group] = g.weight
    arm = np.array([any(k in n for k in ARM_BONES) for n in names])
    skin, arms, bone = [], [], []
    for p in me.polygons:
        s = w[list(p.vertices)].sum(axis=0)
        # split: a rebuilt .blend names them '..._Body_00_SKIN.002' (the gate saw no skin at all, 2026-11-25)
        skin.append(me.materials[p.material_index].name.split(".")[0].endswith("_SKIN"))
        arms.append(s[arm].sum() / s.sum() if s.sum() else 0.0)
        bone.append(names[int(s.argmax())] if s.sum() else "?")
    return np.array(skin), np.array(arms), bone


# ------------------------------------------------------------------ rendering
def setup_render(body, pieces, allow, faces):
    """Workbench, flat colours: forbidden skin pure red, allowed skin pale, each piece its own grey-blue."""
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_WORKBENCH"
    except TypeError as e:
        raise SystemExit("no workbench engine: %s" % e)
    sh = sc.display.shading
    sh.color_type = "MATERIAL"
    for k in ("show_cavity", "show_shadows", "show_object_outline", "show_specular_highlight", "show_xray"):
        if hasattr(sh, k):
            setattr(sh, k, False)
    sc.display.render_aa = "OFF"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    sc.view_settings.exposure = 0
    sc.view_settings.gamma = 1
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    for o in bpy.data.objects:
        o.hide_render = o.type == "MESH" and o is not body and o not in pieces
    body.hide_render = False

    def mat(name, rgb):
        m = bpy.data.materials.new(name)
        m.diffuse_color = (*rgb, 1)
        return m
    me = body.data
    red, ok = len(me.materials), len(me.materials) + 1
    me.materials.append(mat("q_rojo", (1, 0, 0)))
    me.materials.append(mat("q_piel", (0.93, 0.80, 0.70)))
    skin, _, bone = faces
    rig = body.find_armature()
    joints = {k: rig.matrix_world @ rig.data.bones[b].head_local for k, b in (("hip", "LeftUpperLeg"),
                                                                             ("knee", "LeftLowerLeg"))}
    idx = [red if skin[i] and not allowed(bone[i], p.center, joints, allow) else ok
           for i, p in enumerate(me.polygons)]
    me.polygons.foreach_set("material_index", idx)
    for k, o in enumerate(pieces):
        m = mat("q_" + o.name, COLOURS[k % len(COLOURS)])
        for i in range(len(o.data.materials)):
            o.data.materials[i] = m
    cam = bpy.data.objects.new("q_cam", bpy.data.cameras.new("q_cam"))
    cam.data.type = "ORTHO"
    cam.data.clip_end = 100
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def aim(cam, centre, az, el, ortho):
    a, e = math.radians(az), math.radians(el)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))   # az 0 = front (-Y)
    cam.location = centre + d * 10
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = ortho
    bpy.context.view_layer.update()


def shoot(path, size, light, label=None, cam=None):
    sc = bpy.context.scene
    sc.display.shading.light = light
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.resolution_percentage = 100
    lbl = None
    if label:
        cu = bpy.data.curves.new("q_lbl", "FONT")
        cu.body = label
        cu.size = cam.data.ortho_scale * 0.045
        lbl = bpy.data.objects.new("q_lbl", cu)
        m = bpy.data.materials.new("q_lbl")
        m.diffuse_color = (0.02, 0.02, 0.02, 1)
        cu.materials.append(m)
        sc.collection.objects.link(lbl)
        mw = cam.matrix_world
        h = cam.data.ortho_scale
        lbl.matrix_world = mw @ Matrix.Translation((-h * 0.47, -h * 0.47, -1.0))
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    if lbl:
        bpy.data.objects.remove(lbl)


def pixels(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    bpy.data.images.remove(img)
    return a.reshape(h, w, 4)       # row 0 = bottom


def patches(px):
    """8-connected red patches of at least MIN_PX: lists of (row, col)."""
    red = (px[..., 0] > 0.9) & (px[..., 1] < 0.1) & (px[..., 2] < 0.1) & (px[..., 3] > 0.5)
    left = set(map(tuple, np.argwhere(red)))
    out = []
    while left:
        stack = [left.pop()]
        blob = []
        while stack:
            r, c = stack.pop()
            blob.append((r, c))
            for dr in (-1, 0, 1):
                for dc in (-1, 0, 1):
                    q = (r + dr, c + dc)
                    if q in left:
                        left.remove(q)
                        stack.append(q)
        if len(blob) >= MIN_PX:
            out.append(blob)
    return out, int(red.sum())


def sheet(paths, cols, path, scale=1):
    """Tile PNGs (same size) into one sheet; scale > 1 keeps every scale-th pixel."""
    ims = [pixels(p)[::scale, ::scale] for p in paths]
    if not ims:
        return None
    h, w = ims[0].shape[:2]
    rows = (len(ims) + cols - 1) // cols
    out = np.ones((rows * h, cols * w, 4), dtype=np.float32)
    for k, im in enumerate(ims):
        r, c = rows - 1 - k // cols, k % cols       # first tile at the top left (rows count from the bottom)
        out[r * h:(r + 1) * h, c * w:(c + 1) * w] = np.where(im[..., 3:] > 0, im, 1.0)
    img = bpy.data.images.new("q_sheet", cols * w, rows * h, alpha=True)
    img.pixels.foreach_set(out.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return path


# ------------------------------------------------------------------ one pose
def measure_pose(name, body, pieces, isl, cloth, meas, faces, cam, crops):
    skin, arms, bone = faces
    bco, bpo, bnr = snap(body)
    bare_bvh, bare_idx = bvh_of(bco, bpo, np.nonzero(skin & (arms < 0.5))[0])
    # pure arm only: the VRoid arm root sits inside the torso even bare and counted thousands (book, 2026-11-22)
    arm_bvh, arm_idx = bvh_of(bco, bpo, np.nonzero(skin & (arms > PURE_ARM))[0])
    all_bvh, _ = bvh_of(bco, bpo)
    snaps = {o.name: snap(o) for o in pieces}
    bvhs = {k: bvh_of(*s[:2]) for k, s in snaps.items()}
    res = {"cuerpo": {}, "brazos": {}, "pares": {}, "hundidas": {}, "vuela": {}, "despegue": {}, "piel": {}}
    spots = []          # (kind, label, world point, view (az, el) or None, score) for the defect close-ups

    for o in meas:
        co = snaps[o.name][0]
        pts = [Vector(p) for p in co]
        n, d, w = sunk(bare_bvh, bare_idx, bnr, pts, parity=True)
        if n:
            res["cuerpo"][o.name] = {"n": n, "mm": round(d * 1000, 1)}
            spots.append(("cuerpo", "%s en el cuerpo %.0f mm" % (o.name, d * 1000), w, None, d))
        n, d, w = sunk(arm_bvh, arm_idx, bnr, pts, near=ARM_NEAR)
        if n:
            res["brazos"][o.name] = {"n": n, "mm": round(d * 1000, 1)}
            spots.append(("brazos", "%s en el brazo %.0f mm" % (o.name, d * 1000), w, None, d))
        dist = np.array([all_bvh.find_nearest(p, 0.3)[3] or 0.3 for p in pts[::max(1, len(pts) // 4000)]])
        res["despegue"][o.name] = {"p50_mm": round(float(np.median(dist)) * 1000, 1),
                                   "p90_mm": round(float(np.percentile(dist, 90)) * 1000, 1)}

    names = [o.name for o in pieces]
    lo = {k: s[0].min(axis=0) - 0.005 for k, s in snaps.items()}
    hi = {k: s[0].max(axis=0) + 0.005 for k, s in snaps.items()}
    mset = {o.name for o in meas}
    for i, a in enumerate(names):
        for b in names[i + 1:]:
            if not (a in mset or b in mset) or np.any(lo[a] > hi[b]) or np.any(lo[b] > hi[a]):
                continue
            c = len(bvhs[a][0].overlap(bvhs[b][0]))
            if c:
                res["pares"]["%s|%s" % (a, b)] = {"cruces": c}
            for x, y in ((a, b), (b, a)):
                if cloth[y]:
                    continue                    # single-layer cloth has no inside
                co = snaps[x][0]
                m = np.all((co > lo[y]) & (co < hi[y]), axis=1)
                n, d, w = sunk(bvhs[y][0], bvhs[y][1], snaps[y][2], [Vector(p) for p in co[m]], near=SHELL_NEAR)
                if n:
                    res["hundidas"]["%s en %s" % (x, y)] = {"n": n, "mm": round(d * 1000, 1)}
                    if d * 1000 >= 3:
                        spots.append(("hundida", "%s en %s %.0f mm" % (x, y, d * 1000), w, None, d))

    # islands that rest on nothing. Plates: nothing (skin, another piece, another island of the piece) within
    # SUPPORT. Rivets and buttons (<= SMALL verts): another island of the piece within RIVET_GAP.
    for o in meas:
        co, ids = snaps[o.name][0], isl[o.name]
        if len(ids) != len(co):             # a topology-changing modifier: islands of the data do not apply
            res["vuela"][o.name] = {"sin_medir": 1}
            continue
        others = [bco] + [snaps[k][0] for k in names if k != o.name]
        polys = list(bpo)
        off = len(bco)
        for k in names:
            if k != o.name:
                polys += [tuple(v + off for v in p) for p in snaps[k][1]]
                off += len(snaps[k][0])
        rest = BVHTree.FromPolygons(np.vstack(others).tolist(), polys)
        own, own_polys = bvhs[o.name][0], snaps[o.name][1]

        def foreign(j, isle, r):        # distance to the nearest face of another island of this piece within r
            hits = [h[3] for h in own.find_nearest_range(Vector(co[j]), r) if ids[own_polys[h[2]][0]] != isle]
            return min(hits) if hits else None
        flying = []
        for isle in np.unique(ids):
            vs = np.nonzero(ids == isle)[0]
            sample = vs[np.linspace(0, len(vs) - 1, min(SAMPLES, len(vs))).astype(int)]
            if len(vs) <= SMALL:
                if not any(foreign(j, isle, RIVET_GAP) is not None for j in sample):
                    near = [d for d in (foreign(j, isle, 0.05) for j in sample) if d is not None]
                    flying.append((min(near) if near else 0.05, len(vs), co[vs].mean(axis=0), "remache suelto"))
                continue
            gap = min(rest.find_nearest(Vector(co[j]), 0.3)[3] or 0.3 for j in sample)
            if gap > SUPPORT and not any(foreign(j, isle, SUPPORT) is not None for j in sample):
                flying.append((gap, len(vs), co[vs].mean(axis=0), "vuela"))
        if flying:
            res["vuela"][o.name] = {"n": len(flying), "mm": round(max(f[0] for f in flying) * 1000, 1)}
            for g, nv, c, what in flying:
                spots.append(("vuela", "%s %s %.1f mm (%d v)" % (o.name, what, g * 1000, nv), Vector(c), None, g))

    # forbidden skin from 12 cameras
    centre = Vector(bco.mean(axis=0))
    span = float(max(np.ptp(bco[:, 0]), np.ptp(bco[:, 1]), np.ptp(bco[:, 2]))) * 1.08
    mm = span / RES * 1000
    found, shots = [], []
    for az, el in VIEWS:
        aim(cam, centre, az, el, span)
        path = os.path.join(OUT, "tmp", "piel_%s_%03d_%+03d.png" % (name, az, el))
        shoot(path, RES, "FLAT", "%s %d/%+d" % (name, az, el), cam)   # black label in a corner: not red
        shots.append(path)
        blobs, _ = patches(pixels(path))
        right = cam.matrix_world.to_3x3() @ Vector((1, 0, 0))
        up = cam.matrix_world.to_3x3() @ Vector((0, 1, 0))
        fwd = cam.matrix_world.to_3x3() @ Vector((0, 0, -1))
        for blob in blobs:
            b = np.array(blob)
            r, c = b[np.argmin(((b - b.mean(axis=0)) ** 2).sum(axis=1))]
            o = cam.location + right * ((c + 0.5) / RES - 0.5) * span + up * ((r + 0.5) / RES - 0.5) * span
            hit, _, fi, _ = all_bvh.ray_cast(o, fwd, 20)
            ext = (np.ptp(b[:, 0]) + 1, np.ptp(b[:, 1]) + 1)
            found.append({"bone": bone[fi] if hit else "?", "mm2": len(blob) * mm * mm,
                          "mm": max(ext) * mm, "p": hit if hit else o, "view": (az, el)})
    merged = []
    for f in sorted(found, key=lambda f: -f["mm2"]):
        same = next((m for m in merged if m["bone"] == f["bone"] and (m["p"] - f["p"]).length < MERGE), None)
        if same:
            same["views"].append(f["view"])
        else:
            merged.append(dict(f, views=[f["view"]]))
    for m in merged:
        e = res["piel"].setdefault(m["bone"], {"mm2": 0.0, "n": 0})
        e["mm2"] = round(e["mm2"] + m["mm2"], 1)
        e["n"] += 1
        spots.append(("piel", "piel %s %.0f mm2 (%.0f mm)" % (m["bone"], m["mm2"], m["mm"]), m["p"], m["view"],
                      m["mm2"]))
    sheet(shots, 7, os.path.join(OUT, "piel_%s.png" % name), scale=3)
    manchas = [{"pose": name, "hueso": m["bone"], "mm2": round(m["mm2"], 1), "mm": round(m["mm"], 1),
                "vistas": len(m["views"]), "punto": [round(x, 3) for x in m["p"]]} for m in merged]

    if crops:
        tiles = []
        for jname, bname, views in JOINTS:
            pb = body.find_armature().pose.bones[bname]
            at = body.find_armature().matrix_world @ pb.head
            for az, el in views:
                aim(cam, at, az, el, JOINT_ORTHO)
                p = os.path.join(OUT, "tmp", "art_%s_%s_%d.png" % (name, jname, az))
                shoot(p, CROP, "STUDIO", "%s %s %d" % (name, jname, az), cam)
                tiles.append(p)
        sheet(tiles, 4, os.path.join(OUT, "articulaciones_%s.png" % name))
    return res, manchas, [(name,) + s for s in spots]


def defect_shots(pg, rig, table, fem, pieces, cam, spots):
    """Close-up of the biggest defects, grouped by pose (one re-pose each)."""
    best = {}                   # one close-up per defect (the same rivet in every pose) and per skin bone
    for s in spots:
        key = (s[1], s[2].split()[1] if s[1] == "piel" else s[2])
        if key not in best or s[5] > best[key][5]:
            best[key] = s
    spots = [s for k, q in QUOTA.items() for s in sorted((s for s in best.values() if s[1] == k), key=lambda s: -s[5])[:q]]
    tiles = []
    for name, fn in table:
        mine = [s for s in spots if s[0] == name]
        if not mine:
            continue
        set_pose(pg, rig, fn, fem, pieces)
        for k, s in enumerate(mine):
            p = Vector(s[3])
            if s[4]:
                az, el = s[4]
            else:                                   # look at it from outside the body axis
                az, el = math.degrees(math.atan2(p.x, -p.y)), 0
            aim(cam, p, az, el, DEFECT_ORTHO)
            path = os.path.join(OUT, "tmp", "def_%s_%d.png" % (name, k))
            shoot(path, CROP, "STUDIO", "%s: %s" % (name, s[2]), cam)
            tiles.append(path)
    return sheet(tiles, 6, os.path.join(OUT, "defectos.png"))


# ------------------------------------------------------------------ baseline
def flat(d, pre=""):
    out = {}
    for k, v in d.items():
        if isinstance(v, dict):
            out.update(flat(v, pre + k + "/"))
        elif isinstance(v, (int, float)) and not isinstance(v, bool):
            out[pre + k] = v
    return out


def kind(key):
    leaf = key.rsplit("/", 1)[-1]
    return "mm2" if leaf == "mm2" else "mm" if leaf.endswith("mm") else "n"


def compare(now, base):
    worse, better = [], []
    a, b = flat(now), flat(base)
    for k in sorted(set(a) | set(b)):
        x, y = a.get(k, 0), b.get(k, 0)
        lim = max(TOL[kind(k)], TOL["rel"] * abs(y))
        if "/despegue/" in k:                       # stand-off: worse both ways (inflated or sunk)
            if abs(x - y) > lim:
                worse.append("%s: %s -> %s" % (k, y, x))
        elif x > y + lim:
            worse.append("%s: %s -> %s" % (k, y, x))
        elif x < y - lim:
            better.append("%s: %s -> %s" % (k, y, x))
    return worse, better


def qa(pieces):
    """blender-agent-skills qa_check.run per piece, z-fighting eps 2 mm (our tucked layers sit >= 3 mm)."""
    hits = sorted(glob.glob(os.path.expanduser(
        "~/.claude/plugins/cache/blender-agent-skills/blender-agent-skills/*/skills/blender-asset-qa/scripts")))
    if not hits:
        return {"sin_qa_check": 1}
    sys.path.insert(0, hits[-1])
    import qa_check
    out = {}
    for o in pieces:
        r = qa_check.run(objects=[o.name], profile="game", eps=0.002, tol=0.002, uv=False)
        out[o.name] = {"errores": len(r["errors"]), "avisos": len(r["warnings"]),
                       "detalle": [str(x)[:160] for x in r["errors"] + r["warnings"]][:12]}
    return out


SYM = {"near": 0.001, "diff": 0.1, "samples": 2000}    # book 6: mirror within 1 mm, weight off by > 0.1


def mirror_group(name):
    return name.replace("Left", "\0").replace("Right", "Left").replace("\0", "Right")


def symmetry_core(co, weights, near=SYM["near"], diff=SYM["diff"], samples=SYM["samples"]):
    """co: N x 3 rest points (x = 0 is the body's plane); weights: per vertex {group name: weight}.
    Each sampled vertex with x > 0 against its mirror (-x, y, z): any group whose weight differs from the
    mirror group's by more than diff. Returns the counts and the worst group."""
    from mathutils.kdtree import KDTree
    kd = KDTree(len(co))
    for i, p in enumerate(co):
        kd.insert(p, i)
    kd.balance()
    side = np.nonzero(np.asarray(co)[:, 0] > 0)[0]
    side = side[np.linspace(0, len(side) - 1, min(samples, len(side))).astype(int)] if len(side) else side
    out = {"muestra": int(len(side)), "sin_espejo": 0, "asimetricos": 0, "max": 0.0, "grupo": ""}
    for i in side:
        p = co[i]
        _, j, d = kd.find((-p[0], p[1], p[2]))
        if d > near:
            out["sin_espejo"] += 1
            continue
        a, b = weights[i], {mirror_group(g): w for g, w in weights[j].items()}
        worst = max(((abs(a.get(g, 0.0) - b.get(g, 0.0)), g) for g in set(a) | set(b)), default=(0.0, ""))
        if worst[0] > diff:
            out["asimetricos"] += 1
        if worst[0] > out["max"]:
            out["max"], out["grupo"] = round(worst[0], 3), worst[1]
    return out


def symmetry(ob):
    """Weight symmetry of a piece at rest (book 6, D24): a warning, not a failure (a sash knot or a one-sided
    slit is asymmetric by design)."""
    names = [g.name for g in ob.vertex_groups]
    m = ob.matrix_world
    co = [tuple(m @ v.co) for v in ob.data.vertices]
    weights = [{names[g.group]: g.weight for g in v.groups} for v in ob.data.vertices]
    return symmetry_core(co, weights)


# ------------------------------------------------------------------ main
def selftest():
    px = np.zeros((20, 20, 4), dtype=np.float32)
    px[2:5, 2:5] = (1, 0, 0, 1)                 # 9 px patch
    px[10, 10] = (1, 0, 0, 1)                   # 1 px speck: dropped
    blobs, total = patches(px)
    assert total == 10 and len(blobs) == 1 and len(blobs[0]) == 9, (total, [len(b) for b in blobs])
    w, b = compare({"poses": {"p": {"cuerpo": {"x": {"n": 30, "mm": 2.0}}, "despegue": {"x": {"p50_mm": 9.0}}}}},
                   {"poses": {"p": {"cuerpo": {"x": {"n": 10, "mm": 2.5}}, "despegue": {"x": {"p50_mm": 12.0}}}}})
    assert w == ["poses/p/cuerpo/x/n: 10 -> 30", "poses/p/despegue/x/p50_mm: 12.0 -> 9.0"] and not b, (w, b)
    h = cloth_through({"T": {"cuerpo": {}, "brazos": {}, "pares": {"falda|calzon": {"cruces": 44}}},
                       "p": {"cuerpo": {"falda": {"n": 80, "mm": 31.0}, "peto": {"n": 9, "mm": 20.0}}, "brazos": {},
                             "pares": {"falda|grebas": {"cruces": 650}, "peto|grebas": {"cruces": 900},
                                       "falda|calzon": {"cruces": 46}}}},
                      {"falda": True, "peto": False, "grebas": False, "calzon": False})
    # plates are not cloth, and the waistband already crossing in T is a designed layer
    assert len(h) == 2 and "falda" in h[0] and "grebas" in h[1], h
    # extreme poses warn but never regress
    assert [n for n, _ in EXTREME_FNS] == list(EXTREME)
    w, _ = compare({"poses": scored({"seiza": {"cuerpo": {"x": {"n": 900, "mm": 40.0}}}, "abajo": {"cuerpo": {}}})},
                   {"poses": {"abajo": {"cuerpo": {}}}})
    assert not w, w
    # weight symmetry: a mirrored pair, a pair off by 0.3 on the thigh, a vertex with no mirror
    assert mirror_group("LeftUpperLeg") == "RightUpperLeg" and mirror_group("RightHand") == "LeftHand"
    s = symmetry_core([(0.1, 0, 0), (-0.1, 0, 0), (0.2, 0, 1), (-0.2, 0, 1), (0.3, 0.5, 0)],
                      [{"LeftUpperLeg": 1.0}, {"RightUpperLeg": 1.0}, {"LeftUpperLeg": 0.8, "Hips": 0.2},
                       {"RightUpperLeg": 0.5, "Hips": 0.2}, {"Hips": 1.0}])
    assert (s["muestra"], s["sin_espejo"], s["asimetricos"], s["max"], s["grupo"]) == (3, 1, 1, 0.3, "LeftUpperLeg"), s


def scored(poses):
    """The poses that count for the baseline and the verdict (the extreme ones only warn)."""
    return {p: r for p, r in poses.items() if p not in EXTREME}


def cloth_through(poses, cloth):
    """D20: what goes through a cloth piece in the skinned (unsimulated) pose. In the game the cloth
    simulation must push it off, so each line names a collider Unity needs (author, 2026-11-23)."""
    out = []
    rest = poses.get("T", {}).get("pares", {})    # layers already crossing in T (waistband over the calzón) are by design
    for pose, r in poses.items():
        for grp, what in (("cuerpo", "pierna o cuerpo"), ("brazos", "brazo")):
            for k, v in r[grp].items():
                if cloth.get(k) and v["mm"] >= HARD["mm"]:
                    out.append("%s: %s atraviesa %s, %.0f mm (%d vertices)" % (pose, what, k, v["mm"], v["n"]))
        for k, v in r["pares"].items():
            extra = v["cruces"] - rest.get(k, {}).get("cruces", 0)
            if any(cloth.get(n) for n in k.split("|")) and extra >= HARD["cruces"]:
                out.append("%s: %s se cruzan, %d caras (%d en T)" % (pose, k.replace("|", " y "), v["cruces"], v["cruces"] - extra))
    return out


def main():
    selftest()
    t0 = time.time()
    os.makedirs(os.path.join(OUT, "tmp"), exist_ok=True)
    rig, body, pieces = load_kit()
    fem = body.name.endswith("_f")
    opts = dict(a.split("=", 1) for a in ARGS if "=" in a)
    flags = {a for a in ARGS if "=" not in a}
    meas = [o for o in pieces if not (flags - {"base", "noqa", "nocrops"})
            or any(o.name.startswith(a) for a in flags)]
    arq = opts.get("arq", "completa" if fem else "masculino")
    pg, table = pose_table(fem)
    if "poses" in opts:
        table = [t for t in table if t[0] in opts["poses"].split(",")]
    report = {"kit": KIT, "arquetipo": arq, "fecha": time.strftime("%Y-%m-%d %H:%M"),
              "piezas": {}, "poses": {}, "manchas": [], "qa": {}}
    if "noqa" not in flags:
        pg.reset_pose(rig)
        report["qa"] = qa(meas)
    report["simetria"] = {o.name: symmetry(o) for o in meas}
    faces = body_faces(body)
    isl = {o.name: islands(o) for o in pieces}
    cloth = {o.name: "libre" in o.data.color_attributes for o in pieces}
    for o in meas:
        report["piezas"][o.name] = {"vertices": len(o.data.vertices), "islas": int(isl[o.name].max()) + 1,
                                    "tela": cloth[o.name]}
    cam = setup_render(body, pieces, ALLOW[arq], faces)
    spots = []
    for name, fn in table:
        t = time.time()
        set_pose(pg, rig, fn, fem, pieces)
        res, manchas, sp = measure_pose(name, body, pieces, isl, cloth, meas, faces, cam, "nocrops" not in flags)
        report["poses"][name] = res
        report["manchas"] += manchas
        spots += sp
        print("calidad: pose %-9s %.0f s" % (name, time.time() - t))
    if "nocrops" not in flags:
        defect_shots(pg, rig, table, fem, pieces, cam, spots)
    pg.reset_pose(rig)

    have = os.path.exists(BASE)
    qa_now = {k: {"errores": v["errores"]} for k, v in report["qa"].items() if isinstance(v, dict)}
    base = json.load(open(BASE, encoding="utf-8")) if have else {}
    # compare only what this run measured (a subset of poses or pieces is not a regression)
    base = {"poses": {p: {g: {k: v for k, v in d.items() if g == "piel" or any(o.name in k for o in meas)} for g, d in r.items()}
                      for p, r in base.get("poses", {}).items() if p in report["poses"]},
            "qa": {k: v for k, v in base.get("qa", {}).items() if k in report["qa"]}}
    worse, better = compare({"poses": scored(report["poses"]), "qa": qa_now}, base)
    if not have or "base" in flags:             # a new baseline replaces the old one: nothing to fail
        worse = []
    # D24: a weight on a group that names no bone does not move (the mirror's 'RightUpperLeg.001' left the right
    # thigh wrap standing in the air walking); fails always, base or not
    bones = set(rig.data.bones.keys())
    for o in meas:
        lost = {g.index: g.name for g in o.vertex_groups if g.name not in bones}
        n = sum(1 for v in o.data.vertices if any(x.group in lost and x.weight > 0 for x in v.groups))
        if n:
            worse.append("D24 %s: %d vertices con peso en grupos sin hueso %s" % (o.name, n, sorted(lost.values())))
    report["regresiones"], report["mejoras"] = worse, better
    report["tela"] = cloth_through(report["poses"], cloth)
    report["segundos"] = round(time.time() - t0)
    rows = {}                                   # (measure, name, unit) -> ["pose value", ...]
    for pose, r in report["poses"].items():
        for grp in ("cuerpo", "brazos", "hundidas"):
            for k, v in r[grp].items():
                if v["mm"] >= WARN["mm"]:
                    rows.setdefault((grp, k, "mm, vertices"), []).append("%s %.0f (%d)" % (pose, v["mm"], v["n"]))
        for k, v in r["pares"].items():
            if v["cruces"] >= WARN["cruces"]:
                rows.setdefault(("cruces", k, "caras"), []).append("%s %d" % (pose, v["cruces"]))
        for k, v in r["vuela"].items():
            rows.setdefault(("vuela", k, "islas, mm"), []).append("%s %s (%s)" % (pose, v.get("n"), v.get("mm")))
        for k, v in r["piel"].items():
            if v["mm2"] >= WARN["mm2"]:
                rows.setdefault(("piel", k, "mm2"), []).append("%s %.0f" % (pose, v["mm2"]))
    warn = ["%s %s (%s): %s" % (g, k, u, " · ".join(v)) for (g, k, u), v in rows.items()]
    for k, s in report["simetria"].items():
        if s["asimetricos"] or s["sin_espejo"] > s["muestra"] // 2:
            warn.append("simetria %s: %d de %d vertices con pesos asimetricos (> %.1f), peor %s %.2f; %d sin espejo"
                        % (k, s["asimetricos"], s["muestra"], SYM["diff"], s["grupo"], s["max"], s["sin_espejo"]))
    report["avisos"] = warn
    with open(os.path.join(OUT, "informe.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=1)
    if "base" in flags:
        os.makedirs(os.path.dirname(BASE), exist_ok=True)
        with open(BASE, "w", encoding="utf-8") as f:
            json.dump({"poses": scored(report["poses"]), "qa": qa_now, "fecha": report["fecha"]}, f, ensure_ascii=False,
                      indent=1)
    verdict = ("BASE NUEVA" if "base" in flags else "FALLA (%d regresiones)" % len(worse) if worse
               else "PASA" if have else "SIN BASE")
    lines = ["Calidad %s (%s), %s, %d s: %s" % (KIT, arq, report["fecha"], report["segundos"], verdict), ""]
    lines += ["Regresiones contra calidad/%s.json:" % KIT] + ["  " + w for w in worse] + [""] if worse else []
    lines += ["Tela (D20): sin simular, esto la atraviesa; en Unity cada pieza nombrada necesita su colisionador"
              " y la prueba de la tela tiene que dar 0 adentro:"] + ["  " + h for h in report["tela"]] + [""] if report["tela"] else []
    ext = [p for p in EXTREME if p in report["poses"]]
    lines += ["Avisos (valores absolutos, con o sin base; las poses de extremo %s solo avisan):" % ", ".join(ext)]
    lines += ["  " + w for w in warn] + [""]
    for k, v in report["qa"].items():
        if isinstance(v, dict) and v["errores"]:
            lines.append("qa_check %s: %d errores: %s" % (k, v["errores"], "; ".join(v["detalle"][:3])))
    lines += ["", "Mejoras:"] + ["  " + b for b in better[:40]]
    with open(os.path.join(OUT, "resumen.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines[:60]))
    print("calidad: %s -> %s" % (verdict, OUT))
    return 1 if worse else 0


if __name__ == "__main__":
    sys.exit(main())
