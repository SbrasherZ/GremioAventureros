"""Smoke test of the animation pipeline: one in-place walk cycle for the female kit with the long skirt.

Opens salida/Armaduras/falda_larga_v<seed>.blend (the full kit: body, rig, armour, long skirt), keys a
30-frame loop (frames 1..31, 30 fps) on the Humanoid rig with the project's own pose helpers
(pg.rotw, fl.heel), runs loop_check from the blender-agent-skills plugin, measures foot slide,
simulates the skirt in Blender's cloth (same colliders as Unity) along the cycle and renders a
contact sheet. Writes only under salida/ (ignored by git) and docs/galeria/animacion/.

  blender -b --factory-startup --python animacion_caminata.py -- [seed] [nosim] [nosheet] [export]
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
PLUGIN = os.path.expanduser("~/.claude/plugins/marketplaces/blender-agent-skills/skills/blender-animation/scripts")
sys.path.insert(0, PLUGIN)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import femenina_faldas_largas as fll  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import loop_check  # noqa: E402
import personajes_galeria as pg  # noqa: E402

FPS = 30
CYCLE = 30                      # distinct frames; frame CYCLE + 1 repeats frame 1
ACTION = "AN_humano_f_Walk"
OUT = os.path.join(ap.OUT, "..", "Animaciones")
SHEET = os.path.join(pg.GAL, "..", "animacion", "caminata_prueba.png")

# Walk numbers (degrees of world X rotation, negative = forward). First pass, tune by eye.
THIGH = 20.0                    # hip swing, each way
KNEE_SWING, KNEE_PUSH, KNEE_BASE = 25.0, 10.0, 6.0
# the swing knee bends early (thigh still behind), so the foot makes one arc; at +0.6 it made two (a hop before heel strike)
KNEE_CENTRE = -0.3
ARM = 13.0                      # arm swing (the arms hang 18 deg out: only forward and back)
ELBOW_BASE, ELBOW_SWING = 8.0, 10.0
ANKLE_DOWN, ANKLE_UP = 6.0, 4.0    # extra ankle range on top of the heel pose (deg)
BOB, SWAY = 0.012, 0.015        # m
HIP_YAW, CHEST_YAW = 4.0, 8.0   # deg; the chest counter-rotates, the head stays put
WARM = 24                       # frames to ramp the amplitude in for the cloth run
KEYED = ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head"] + [
    s + b for s in ("Left", "Right") for b in (
        "Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes")]


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def bump(q, centre, power):
    return max(0.0, math.cos(q - centre)) ** power


def soft_clamp(v, lo, hi):
    """Saturate v into [lo, hi] with a tanh shoulder: a hard min/max froze the ankle at the seam (a visible hop)."""
    mid, h = (lo + hi) / 2, (hi - lo) / 2
    return mid + h * math.tanh((v - mid) / h)


def walk_pose(r, p, a=1.0):
    """Pose the rig at walk phase p (radians) with amplitude a, from the rest pose."""
    pg.reset_pose(r)
    pg.pose_arms_down(r, 1.0)           # femenina_peto.arms_down once that module is imported
    rot = pg.rotw
    for sd, off in (("Left", 0.0), ("Right", math.pi)):
        q = p + off
        thigh = -THIGH * math.sin(q) * a
        knee = (KNEE_BASE + KNEE_SWING * bump(q, KNEE_CENTRE, 4) + KNEE_PUSH * bump(q, -1.1, 2)) * a
        toeoff = 18.0 * bump(q, -1.3, 2) * a
        strike = -8.0 * bump(q, 1.6, 6) * a
        rot(r, sd + "UpperLeg", (1, 0, 0), thigh)
        rot(r, sd + "LowerLeg", (1, 0, 0), knee)
        # ankle relative to the shin, clamped: the boot is built for the 28 deg heel pose and its collar goes
        # through the greba hem when the ankle flexes much more than that (frames 3-5 and 19-21 of the first try)
        rot(r, sd + "Foot", (1, 0, 0), soft_clamp(-(thigh + knee) + toeoff + strike, -ANKLE_DOWN, ANKLE_UP))
        arm = -ARM * math.sin(q + math.pi) * a     # the arm goes forward with the opposite leg
        rot(r, sd + "UpperArm", (1, 0, 0), arm)
        rot(r, sd + "LowerArm", (1, 0, 0), -(ELBOW_BASE + ELBOW_SWING * 0.5 * (1.0 - arm / ARM)) * a)
    rot(r, "Chest", (0, 0, 1), CHEST_YAW * math.sin(p) * a)
    rot(r, "Head", (0, 0, 1), -(CHEST_YAW - HIP_YAW) * math.sin(p) * a)
    fl.heel(r)                          # heel pose and the hip lift that goes with it
    rot(r, "Hips", (0, 0, 1), -HIP_YAW * math.sin(p) * a)
    hb = r.pose.bones["Hips"]
    hb.matrix = Matrix.Translation((-SWAY * math.cos(p) * a, 0, BOB * math.cos(2 * p) * a)) @ hb.matrix
    bpy.context.view_layer.update()


def phase(f):
    return (f - 1) / CYCLE * 2 * math.pi


def key_action(rig):
    rig.animation_data_clear()
    for f in range(1, CYCLE + 2):
        walk_pose(rig, phase(f))
        for n in KEYED:
            pb = rig.pose.bones[n]
            pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
            if n == "Hips":
                pb.keyframe_insert("location", frame=f, group=n)
    ad = rig.animation_data
    ad.action.name = ACTION
    ad.action.use_fake_user = True
    sc = bpy.context.scene
    sc.render.fps = FPS
    sc.frame_start, sc.frame_end = 1, CYCLE + 1
    return ad.action


def foot_report(rig):
    """Ankle height and ground speed per frame. Stance = ankle within 3 cm of its lowest point; a planted foot
    moves at the treadmill speed (constant) there."""
    print("foot check (ankle head):")
    for sd in ("Left", "Right"):
        pts = []
        for f in range(1, CYCLE + 2):
            bpy.context.scene.frame_set(f)
            pts.append(rig.pose.bones[sd + "Foot"].head.copy())
        lo = min(p.z for p in pts)
        st = [i for i in range(CYCLE) if pts[i].z <= lo + 0.03 and pts[i + 1].z <= lo + 0.03]
        sp = [(pts[i + 1].y - pts[i].y) * 100 for i in st if pts[i + 1].y > pts[i].y] or [0.0]  # moving back = planted
        print("  %s ankle z %.3f..%.3f m (swing clearance %.3f m), %d stance frames, ground speed %.2f..%.2f cm/frame" % (
            sd, lo, max(p.z for p in pts), max(p.z for p in pts) - lo, len(st), min(sp), max(sp)))


def sim_skirt(body, rig, skirt):
    """Blender cloth along the cycle: WARM ramp frames then 3 full cycles; returns world points for the last
    cycle's frames 1..CYCLE+1 (phase-aligned with the keyed action). Pinned by 1 - libre, with the leg capsules
    and hip cone that Unity will use."""
    sk = fll.WALK_SIM
    scene = bpy.context.scene
    rig.animation_data_clear()
    cols = fll.colliders(body, rig)
    skirt.hide_viewport = True
    c = skirt.copy()
    c.data = skirt.data.copy()
    c.name = "falda_sim"
    scene.collection.objects.link(c)
    c.hide_viewport = False
    for kb in (c.data.shape_keys.key_blocks if c.data.shape_keys else []):
        kb.value = 0.0
    lib = c.data.color_attributes[fll.at.FREE_ATTR]
    pin = c.vertex_groups.new(name="pin")
    for i, d in enumerate(lib.data):
        w = max(0.0, 1.0 - d.color[0] / sk["pin_span"])
        if w > 1e-3:
            pin.add([i], w, "REPLACE")
    m = c.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = sk["tension"]
    s.bending_stiffness = sk["bending"]
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    last0 = 3 * CYCLE               # frames before the captured cycle: f - 1 is a multiple of CYCLE, phase 0
    end = last0 + CYCLE + 1
    m.point_cache.frame_start, m.point_cache.frame_end = 1, end
    out = []
    scene.frame_set(1)
    for f in range(1, end + 1):
        # phase continues from frame 1; amplitude ramps in over WARM, then full. The captured cycle starts at
        # phase 0 (f - 1 is a multiple of CYCLE).
        walk_pose(rig, phase(f), smooth((f - 1) / WARM))
        scene.frame_set(f)
        if f > last0:
            ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
            out.append([c.matrix_world @ v.co for v in ev.to_mesh().vertices])
            ev.to_mesh_clear()
    bpy.data.objects.remove(c)
    for o in cols:
        bpy.data.objects.remove(o)
    skirt.hide_viewport = False
    return out


def main(args):
    seed = next((int(a) for a in args if a.isdigit()), 3)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, "falda_larga_v%d.blend" % seed))
    ob = bpy.data.objects
    for o in list(ob):                  # the saved kit keeps its base pieces hidden for render: drop them
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob["humano_f"], ob["humano_f_rig"]
    skirt = ob["falda_larga_v%d" % seed]
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    fl.heel_lift(body, rig)
    sims = None
    if "nosim" not in args:
        sims = sim_skirt(body, rig, skirt)
        print("cloth: %d frames captured" % len(sims))
    act = key_action(rig)
    print("action %s frames %s fps %d" % (act.name, tuple(act.frame_range), FPS))
    print("loop_check:", loop_check.run(object=rig.name, action=act.name, frames=[1, CYCLE + 1]))
    foot_report(rig)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "caminata_f_v%d.blend" % seed), copy=True)
    if "nosheet" not in args:
        sheet(rig, body, skirt, sims)
    if "video" in args:
        video(rig, body, skirt, sims)
    if "export" in args:
        export_clip(rig)


def sheet(rig, body, skirt, sims):
    tiles = os.path.join(OUT, "_tiles")
    os.makedirs(tiles, exist_ok=True)
    frames = list(range(1, CYCLE + 1, 4))
    rows = []
    views = (("3/4", -60), ("perfil", -90))
    st = None
    if sims:
        st = bpy.data.objects.new("falda_paso", skirt.data.copy())
        bpy.context.scene.collection.objects.link(st)
        st.shape_key_clear()
        st.parent = rig
    for use_sim in ([False, True] if sims else [False]):
        for lab, rz in views:
            row = []
            for f in frames:
                bpy.context.scene.frame_set(f)
                skirt.hide_render = use_sim
                if st:
                    st.hide_render = not use_sim
                    if use_sim:
                        st.data.vertices.foreach_set("co", [x for p in sims[f - 1] for x in p])
                        st.data.update()
                path = os.path.join(tiles, "%s_%s_%02d.png" % ("sim" if use_sim else "piel", lab.replace("/", ""), f))
                ap.tile(rig, rz, "%s %s f%d" % ("tela simulada" if use_sim else "tela sobre huesos", lab, f), path,
                        0.95, 2.0)
                row.append(path)
            rows.append(row)
    skirt.hide_render = False
    os.makedirs(os.path.dirname(SHEET), exist_ok=True)
    pg.stitch(rows, SHEET)
    print("sheet:", os.path.abspath(SHEET))


def video(rig, body, skirt, sims, cycles=3):
    """Frames f0001.. for a video: 2 x 2 panels, 3/4 and side view, tela sobre
    huesos | tela simulada, `cycles` loops of the clip."""
    tiles = os.path.join(OUT, "_video")
    os.makedirs(tiles, exist_ok=True)
    st = bpy.data.objects.new("falda_paso", skirt.data.copy())
    bpy.context.scene.collection.objects.link(st)
    st.shape_key_clear()
    st.parent = rig
    names = []
    for n in range(CYCLE * cycles):
        f = 1 + n % CYCLE
        bpy.context.scene.frame_set(f)
        st.data.vertices.foreach_set("co", [x for p in sims[f - 1] for x in p])
        st.data.update()
        rows = []
        for lab, rz in (("3/4", -60), ("perfil", -90)):
            row = []
            for use_sim in (False, True):
                skirt.hide_render, st.hide_render = use_sim, not use_sim
                path = os.path.join(tiles, "t_%s_%d.png" % (lab.replace("/", ""), use_sim))
                ap.tile(rig, rz, "tela simulada" if use_sim else "tela sobre huesos", path, 0.95, 2.0)
                row.append(path)
            rows.append(row)
        out = os.path.join(tiles, "f%04d.png" % (n + 1))
        pg.stitch(rows, out)
        names.append(out)
    skirt.hide_render = False
    print("frames in", tiles, "-> encode with animacion_encode.py (Blender 5.2 has no ffmpeg on PATH here)")


def export_clip(rig):
    """Rig + clip only (no meshes), the way animation packs ship: FBX with the Humanoid skeleton and one take."""
    Rz = Matrix.Rotation(math.pi, 4, "Z")
    rig.data.transform(Rz)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.context.scene.objects:
        o.select_set(o == rig)
    path = os.path.join(OUT, ACTION + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, use_armature_deform_only=True,
        armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        use_custom_props=False, use_metadata=False)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    assert len(arms) == 1, arms
    acts = [(a.name, tuple(a.frame_range)) for a in bpy.data.actions]
    print("verify clip:", path, "bones", len(arms[0].data.bones), "actions", acts)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
