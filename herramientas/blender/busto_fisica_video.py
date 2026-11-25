"""Long test video of the big female bust (Bust_Big v9, the solids of personajes_vroid.bust_big_solids) with the chest
jiggle of Unity's BodyJiggle.cs ported as a post-pass on the bust bones, over every female clip of the kit, on the bare
base body (no armour, clothes, skirt nor hair: the kit's review videos, kit-animaciones section 8).

  blender -b --factory-startup --python busto_fisica_video.py -- [solo <text>...] [paso N]
  blender -b --factory-startup --python animacion_encode.py -- salida/Animaciones/busto_fisica_f/frames \
      ../../docs/galeria/animacion/busto_fisica_f.mp4

The body is salida/Personajes/humano_f.blend (densified bust mesh) with a test key Bust_v9 at 1 computed here; nothing
is saved over it. Each clip's action is appended from its saved .blend (same rig rest, checked). Frames go to
salida/Animaciones/busto_fisica_f/frames, per-clip numbers to stats.txt beside them."""
import math
import os
import shutil
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

SAL = os.path.join(DIR, "salida")
ANIM = os.path.join(SAL, "Animaciones")
OUT = os.path.join(ANIM, "busto_fisica_f")
FPS = 30
H = 1.70
KEY = "Bust_v9"

# BodyJiggle.cs, level Anime, chest slider at 100 % (size 1): same constants, same steps
SMALL_FREQ, LARGE_FREQ = 4.5, 2.6          # Hz
SMALL_SWING, LARGE_SWING = 0.010, 0.035    # m at the bone's tip, soft cap
DAMPING = 0.18
AXIAL_SHARE = 0.5
INWARD_SHARE = 1.0         # share of a swing into the chest that is shown (the ribs stop it; BodyJiggle.InwardShare)
SLIDE_SHARE = 0.8          # share of the sideways swing the bone slides instead of turning (BodyJiggle.SlideShare)
SUB_STEP = 1 / 120
HARD_SWING = 3.0
SIZE = 1.0

TILE = (480, 540)          # px per view
BODY_ORTHO = 2.05          # m, height of a full-body view
CLOSE_ORTHO = 0.50         # m, height of the chest close-up
VIEWS = (("3/4", -60, False), ("perfil", -90, False), ("pecho, perfil", -90, True))   # label, rig turn, close-up
BODY_SKIN = (0.92, 0.80, 0.72, 1.0)
TOUCH = 0.003              # m: bust skin this close to an arm or a thigh counts as touching (looked at in the frames)
PRE, HOLD = 6, 20          # still frames before and after a one-shot clip (the bounce settling after it)


def segments():
    """(label, .blend under salida/Animaciones, plan). Plan: ("loop", action, shown loops, warm-up loops),
    ("once", [(action, drop_last)...]) chained with exact seams, or ("pose", frames)."""
    S = []
    for nm in ("Dama", "Cadera", "Cruzada", "Espalda"):
        a = "AN_humano_f_Idle_" + nm
        S.append(("Reposo " + nm, "reposo_f/reposo_f_%s.blend" % nm, ("once", [(a + "_In", True), (a, True), (a + "_Out", False)])))
    S.append(("Caminata femenina", "ik_femenina/caminata_ik_v3.blend", ("loop", "AN_humano_f_WalkFem", 3, 3)))
    S.append(("Correr", "correr_f/correr_f.blend", ("loop", "AN_humano_f_Run", 4, 4)))
    S.append(("Dash adelante", "dash_f/dash_f_fwd.blend", ("once", [("AN_humano_f_DashFwd", False)])))
    S.append(("Dash atras", "dash_f/dash_f_back.blend", ("once", [("AN_humano_f_DashBack", False)])))
    for f in sorted(os.listdir(os.path.join(ANIM, "agil_f"))):
        if f.endswith(".blend"):
            S.append(("Dash agil " + f[7:-6].replace("_", " "), "agil_f/" + f, ("once", [(None, False)])))
    S.append(("Sentarse (seiza)", "sentarse_f/sentarse_f.blend",
              ("once", [("AN_humano_f_SitDown", True), ("AN_humano_f_SitIdle", True), ("AN_humano_f_StandUp", False)])))
    S.append(("Sentada abrazo (pose fija)", "sentarse_variantes/f/abrazo/abrazo_pose.blend", ("pose", 45)))
    return S


# ------------------------------------------------------------------ scene

def setup():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(SAL, "Personajes", "humano_f.blend"))
    ob = bpy.data.objects
    body, rig = ob["humano_f"], ob["humano_f_rig"]
    for o in list(ob):
        if o.type == "MESH" and o is not body:
            bpy.data.objects.remove(o)
    me = body.data
    for kb in me.shape_keys.key_blocks[1:]:
        kb.value = 0.0
    # Bust_Big v9 exactly as the generator builds it (fields -> bust_fields -> bust_big_solids, same_at_seams)
    P, F, _ = pv.fields(body, rig, "f", H)
    D = F["bust_big"]
    m = pv.bust_measure(P, D, D, H)
    print("v9 at 100 %%: projection %.1f / %.1f cm, nipple drop %.1f / %.1f cm" % (
        m["l"]["proj"] * 100, m["r"]["proj"] * 100, m["l"]["drop"] * 100, m["r"]["drop"] * 100))
    kb = body.shape_key_add(name=KEY, from_mix=False)
    kb.data.foreach_set("co", (P + D).ravel())
    kb.value = 1.0
    pv.auto_normals_under(me, KEY)
    me.materials.clear()
    mat = bpy.data.materials.new("piel")
    mat.diffuse_color = BODY_SKIN
    me.materials.append(mat)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sh = sc.display.shading
    sh.light, sh.color_type, sh.show_shadows = "STUDIO", "MATERIAL", True
    sc.world = bpy.data.worlds.new("mundo")
    sc.world.color = pg.BG
    sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"
    sc.render.fps = FPS
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, -0.001))
    fl = bpy.context.object
    fm = bpy.data.materials.new("piso")
    fm.diffuse_color = (0.55, 0.56, 0.58, 1)
    fl.data.materials.append(fm)
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    rig.animation_data_create()
    # vertex sets for the touch check: grown bust skin, and what it can meet (arms, hands, thighs)
    gi = {g.index: g.name for g in body.vertex_groups}

    def wsum(v, ends):
        return sum(g.weight for g in v.groups if gi[g.group].endswith(ends))
    grown = np.linalg.norm(D, axis=1) > 0.005
    bust = np.flatnonzero(grown)
    other = [v.index for v in me.vertices if not grown[v.index]
             and wsum(v, ("UpperArm", "LowerArm", "Hand", "Proximal", "Intermediate", "Distal", "UpperLeg")) > 0.5]
    return body, rig, bust, np.array(other)


def check_rest(rig, path):
    """The clip's rig must have our rig's rest, or its action would pose another skeleton."""
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.armatures = ["humano_f_rig"]
    a = dst.armatures[0]
    worst = max((Vector(b.head_local) - Vector(a.bones[b.name].head_local)).length for b in rig.data.bones)
    bpy.data.armatures.remove(a)
    assert worst < 1e-4, (path, worst)


def load_actions(path, names):
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        if names == [None]:
            assert len(src.actions) == 1, (path, src.actions)
            names = list(src.actions)
        dst.actions = names
    acts = list(dst.actions)
    for act in acts:          # the bust bones belong to the spring: drop any channel the clip has on them
        for layer in act.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:
                    for fc in [fc for fc in cb.fcurves if "Bust" in fc.data_path]:
                        cb.fcurves.remove(fc)
    return acts


def load_pose(path):
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = ["humano_f_rig"]
    o = dst.objects[0]
    pose = {pb.name: pb.matrix_basis.copy() for pb in o.pose.bones}
    bpy.data.objects.remove(o)
    return pose


def plan(seg):
    """[(action or pose dict, frame, shown)]"""
    label, rel, p = seg
    path = os.path.join(ANIM, rel)
    check_rest(bpy.data.objects["humano_f_rig"], path)
    if p[0] == "pose":
        pose = load_pose(path)
        return [(pose, 1, True)] * p[1]
    if p[0] == "loop":
        act = load_actions(path, [p[1]])[0]
        n = int(act.frame_range[1]) - 1          # last key = first
        return [(act, 1 + i % n, i >= p[3] * n) for i in range((p[2] + p[3]) * n)]
    acts = load_actions(path, [a for a, _ in p[1]])
    seq = []
    for act, (_, drop) in zip(acts, p[1]):
        end = int(act.frame_range[1]) - (1 if drop else 0)
        seq += [(act, f, True) for f in range(int(act.frame_range[0]), end + 1)]
    return [seq[0]] * PRE + seq + [seq[-1]] * HOLD


# ------------------------------------------------------------------ the spring (BodyJiggle.Simulate)

class Spring:
    def __init__(self, target):
        self.mass, self.vel, self.last = target.copy(), Vector(), target.copy()

    def step(self, target, dt):
        """Returns the shown tip offset (world, m) and the raw one."""
        w = 2 * math.pi * (SMALL_FREQ + (LARGE_FREQ - SMALL_FREQ) * SIZE)
        c = 2 * DAMPING * w
        cap = SMALL_SWING + (LARGE_SWING - SMALL_SWING) * SIZE
        steps = math.ceil(dt / SUB_STEP - 1e-6)
        h = dt / steps
        tv = (target - self.last) / dt         # damping against the body's own velocity
        for s in range(steps):
            t = self.last.lerp(target, (s + 1) / steps)
            self.vel += (w * w * (t - self.mass) - c * (self.vel - tv)) * h
            self.mass += self.vel * h
        self.last = target.copy()
        off = self.mass - target
        ln = off.length
        if ln > HARD_SWING * cap:
            self.mass = target + off * (HARD_SWING * cap / ln)
            off, ln = self.mass - target, HARD_SWING * cap
        shown = off * (cap * math.tanh(ln / cap) / ln) if ln > 1e-6 else Vector()
        return shown, ln


def pose_at(rig, item):
    src, f, _ = item
    ad = rig.animation_data
    if isinstance(src, dict):
        ad.action = None
        for pb in rig.pose.bones:
            pb.matrix_basis = src.get(pb.name, Matrix())
    else:
        if ad.action is not src:
            ad.action = src
            if ad.action_slot is None and len(src.slots):
                ad.action_slot = src.slots[0]
            for pb in rig.pose.bones:     # channels the new clip does not key must not keep the last clip's value
                pb.matrix_basis = Matrix()
        bpy.context.scene.frame_set(f)


# ------------------------------------------------------------------ render

def cameras():
    cams = []
    for lab, rz, close in VIEWS:
        c = bpy.data.objects.new("cam_" + lab, bpy.data.cameras.new("cam_" + lab))
        c.data.type = "ORTHO"
        c.data.ortho_scale = CLOSE_ORTHO if close else BODY_ORTHO
        bpy.context.scene.collection.objects.link(c)
        cams.append((c, rz, close))
    return cams


def render_frame(cams, hips, chest, text, path, turn=None):
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = TILE
    tiles = []
    for j, (c, rz, close) in enumerate(cams):
        phi = math.radians(-rz)                 # turning the camera by -rz = turning the rig by rz
        R = Matrix.Rotation(phi, 3, "Z")
        if close and turn is not None:          # the chest's turn from its rest: the body's own profile
            R = turn @ R
        eye = R @ Vector((0, -1, 0))
        pivot = chest.copy() if close else Vector((hips.x, hips.y, 0.84))
        c.location = pivot + eye * 20
        c.rotation_euler = (R @ Matrix.Rotation(math.radians(90), 3, "X")).to_euler()
        h = c.data.ortho_scale * TILE[1] / max(TILE)       # ortho_scale spans the longer side
        lbl = pg.label_obj("%s, %s" % (text, VIEWS[j][0]))      # made fresh each time: an edited one did not render
        lbl.data.size = h * 0.04
        lbl.location = pivot + eye * 5 + R @ Vector((0, 0, -h / 2 + h * 0.02))
        lbl.rotation_euler = c.rotation_euler.copy()
        sc.camera = c
        p = os.path.join(OUT, "t%d.png" % j)
        sc.render.filepath = p
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(lbl)
        tiles.append(p)
    pg.stitch([tiles], path)


# ------------------------------------------------------------------ main

def main(args):
    global SLIDE_SHARE, INWARD_SHARE
    if "inward" in args:
        INWARD_SHARE = float(args[args.index("inward") + 1])
    if "slide" in args:
        SLIDE_SHARE = float(args[args.index("slide") + 1])
    every = int(args[args.index("paso") + 1]) if "paso" in args else 1
    only = [a for a in args[args.index("solo") + 1:] if a not in ("paso", "slide", "inward") and not a.replace(".", "").isdigit()] if "solo" in args else []
    body, rig, bust, other = setup()
    cams = cameras()
    frames = os.path.join(OUT, "frames")
    shutil.rmtree(frames, ignore_errors=True)
    os.makedirs(frames)
    sides = ("Left", "Right")
    pbs = {s: (rig.pose.bones[s + "Bust1"], rig.pose.bones[s + "Bust2"]) for s in sides}
    mw = rig.matrix_world
    dg = bpy.context.evaluated_depsgraph_get()
    n_out, lines = 0, []
    for seg in segments():
        if only and not any(o.lower() in seg[0].lower() for o in only):
            continue
        seq = plan(seg)
        springs, top, raw, near, k_shown, peak_at = {}, {s: 0.0 for s in sides}, {s: 0.0 for s in sides}, [], 0, 0
        for i, item in enumerate(seq):
            pose_at(rig, item)
            for s in sides:
                pbs[s][0].matrix_basis = Matrix()
                pbs[s][1].matrix_basis = Matrix()
            bpy.context.view_layer.update()
            new, chest = {}, Vector()
            for s in sides:
                b1, b2 = pbs[s]
                rest = mw @ b1.matrix
                head, target = rest.translation.copy(), mw @ b2.head
                chest += (head + target) / 4
                if s not in springs:                 # BodyJiggle.Restart: a clip starts at rest
                    springs[s] = Spring(target)
                    shown, ln = Vector(), 0.0
                else:
                    shown, ln = springs[s].step(target, 1 / FPS)
                    if "sinfisica" in args:
                        shown = Vector()
                if item[2] and shown.length > top[s]:
                    peak_at = k_shown + 1
                top[s], raw[s] = max(top[s], shown.length), max(raw[s], ln)
                rd = target - head
                axial = shown.project(rd)
                side = shown - axial
                if axial.dot(rd) < 0:
                    axial *= INWARD_SHARE
                q = rd.rotation_difference(rd + side * (1 - SLIDE_SHARE))
                new[s] = (Matrix.Translation(head + axial * AXIAL_SHARE + side * SLIDE_SHARE) @ q.to_matrix().to_4x4()
                          @ Matrix.Translation(-head) @ rest)
            for s in sides:
                pbs[s][0].matrix = mw.inverted() @ new[s]
            bpy.context.view_layer.update()
            if not item[2]:
                continue
            k_shown += 1
            ev = body.evaluated_get(dg)
            mesh = ev.to_mesh()
            co = np.empty(len(mesh.vertices) * 3)
            mesh.vertices.foreach_get("co", co)
            ev.to_mesh_clear()
            co = co.reshape(-1, 3)
            kd = KDTree(len(other))
            for j, v in enumerate(co[other]):
                kd.insert(v, j)
            kd.balance()
            dmin = min(kd.find(v)[2] for v in co[bust])
            near.append(dmin)
            if (k_shown - 1) % every:
                continue
            n_out += 1
            hips = mw @ rig.pose.bones["Hips"].head
            uc = rig.pose.bones["UpperChest"]
            turn = (mw @ uc.matrix).to_3x3().normalized() @ (mw @ uc.bone.matrix_local).to_3x3().normalized().inverted()
            render_frame(cams, hips, chest, "%s, %d" % (seg[0], item[1]), os.path.join(frames, "f%04d.png" % n_out), turn)
        touch = sum(d < TOUCH for d in near)
        print("@@ %s: biggest swing at shown frame %d of the segment" % (seg[0], peak_at))
        line = ("%-34s shown %4d  swing max L %.1f R %.1f mm (raw %.1f / %.1f)  bust to arms/thighs min %.1f mm, "
                "%d frames under %.0f mm" % (seg[0], k_shown, top["Left"] * 1000, top["Right"] * 1000,
                                           raw["Left"] * 1000, raw["Right"] * 1000, min(near) * 1000, touch,
                                           TOUCH * 1000))
        if touch:
            first = [i + 1 for i, d in enumerate(near) if d < TOUCH]
            line += " (shown frames %d-%d)" % (first[0], first[-1])
        print("@@ " + line)
        lines.append(line)
    with open(os.path.join(OUT, "stats.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")
    print("frames:", n_out, "in", frames)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
