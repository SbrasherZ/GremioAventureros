# The downloaded goblin (CC-BY 4.0, C. Anastasiadis; see Juego/Assets/Terceros/LEEME.md) made ready for Unity as a Humanoid:
# bones renamed to the VRoid/Humanoid names the game looks up, arms raised to a T rest pose (Unity's avatar wants one), the
# eye faces on a material of their own, every take re-baked onto the new rest and turned to face +Y like the bodies
# (personajes_vroid.export). Writes
#   Juego/Assets/Resources/Personajes/goblin.fbx              body, no animation (HumanModelImport: Humanoid)
#   Juego/Assets/Resources/Animaciones/goblin/GB_goblin.fbx    its own takes GB_Idle, GB_Walk... (AnimationImport)
# blender -b --factory-startup --python goblin_unity.py
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(HERE, "descargas", "goblin_bagatir", "original", "source", "Goblin low for bake.fbx")
BODY_OUT = os.path.join(ROOT, "Juego", "Assets", "Resources", "Personajes", "goblin.fbx")
CLIPS_OUT = os.path.join(ROOT, "Juego", "Assets", "Resources", "Animaciones", "goblin", "GB_goblin.fbx")
FPS = 30  # the game's clips; the source is at 24 (its takes keep their length in seconds)

NAMES = {"Shoulder": "Shoulder", "Upper Arm": "UpperArm", "Lower Arm": "LowerArm", "Hand": "Hand",
         "FingerA01": "IndexProximal", "FingerA02": "IndexIntermediate", "FingerB01": "MiddleProximal",
         "FingerB02": "MiddleIntermediate", "FingerC01": "LittleProximal", "FingerC02": "LittleIntermediate",
         "Thumb01": "ThumbProximal", "Thumb02": "ThumbIntermediate",
         "Upper Leg": "UpperLeg", "Lower Leg": "LowerLeg", "Foot": "Foot", "Toes": "Toes"}
TAKES = {"Idle": "GB_Idle", "Walk": "GB_Walk", "Run": "GB_Run", "Attack One Handed": "GB_AttackOne",
         "Attack two Handed": "GB_AttackTwo", "Attack Dual Handed Weapon": "GB_AttackDual", "Crouch": "GB_Crouch",
         "Crouch Idle": "GB_CrouchIdle", "Jump": "GB_Jump", "Death": "GB_Death"}
EYE_UV = (0.86, 0.80)  # the eyeball's island sits alone in the skin atlas's top-right corner (u, v above these)


def new_name(old):
    if "." not in old:
        return old  # Hips, Spine, Chest, Neck, Head
    base, side = old.rsplit(".", 1)
    return ("Left" if side == "L" else "Right") + NAMES[base]


def take_of(action_name):
    tail = action_name.split("|")[-1]
    return TAKES.get(tail)


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def shape_keys(o):
    """Shape keys that make each goblin its own (the author, 2026-12-06: not the downloaded goblin as it comes): ears long,
    drooping or cut short, a long hooked or flat nose, a heavy jaw, a brow ridge, a belly. Measured on the turned rest pose
    (goblin_medidas.py): ear tips (+-0.187, -0.103, 1.205), nose tip (0, 0.125, 1.055), chin z 0.96-1.02. The eyeballs stay put."""
    me = o.data
    head = o.vertex_groups["Head"].index
    eye_verts = {i for p in me.polygons if p.material_index == 1 for i in p.vertices}

    def weight(v, g):
        return next((x.weight for x in v.groups if x.group == g), 0.0)

    o.shape_key_add(name="Basis", from_mix=False)
    rest = [v.co.copy() for v in me.vertices]
    hw = [0.0 if v.index in eye_verts else weight(v, head) for v in me.vertices]

    def key(name, move):
        k = o.shape_key_add(name=name, from_mix=False)
        moved = 0
        for i, p in enumerate(rest):
            q = move(i, p)
            if q is not None:
                k.data[i].co = q
                moved += 1
        print("key", name, moved, "verts")

    def ear(i, p):
        return hw[i] * smooth(0.085, 0.13, abs(p.x)) * smooth(1.0, 1.06, p.z)

    def ear_root(p):
        return Vector((math.copysign(0.09, p.x), -0.04, 1.12))

    def scaled_ears(factor):
        def move(i, p):
            s = ear(i, p)
            if s <= 0:
                return None
            r = ear_root(p)
            return p + (r + (p - r) * factor - p) * s
        return move

    def drooping(i, p):
        s = ear(i, p) * smooth(1.07, 1.13, p.z)  # the lobe under the root stays (it folded over the jaw)
        if s <= 0:
            return None
        r = ear_root(p)
        turn = Matrix.Rotation(math.copysign(math.radians(48), p.x), 3, "Y")  # tips swing out and down
        return p + ((r + turn @ (p - r)) - p) * s

    nose_tip = Vector((0.0, 0.125, 1.055))

    def nose(i, p):
        return hw[i] * (1 - smooth(0.012, 0.05, (p - nose_tip).length)) * smooth(0.06, 0.09, p.y)

    def long_nose(i, p):
        s = nose(i, p)
        return p + Vector((0, 0.04, -0.018)) * s if s > 0 else None

    def flat_nose(i, p):
        s = nose(i, p)
        return p + Vector((p.x * 0.35, -0.028, 0.004)) * s if s > 0 else None

    def jaw(i, p):
        s = hw[i] * (1 - smooth(0.995, 1.035, p.z)) * smooth(-0.04, 0.03, p.y)
        return p + Vector((p.x * 0.35, 0.04, -0.02)) * s if s > 0 else None

    def brow(i, p):
        s = hw[i] * (1 - smooth(0.0, 0.018, abs(p.z - 1.112))) * smooth(0.055, 0.085, p.y) * (1 - smooth(0.07, 0.1, abs(p.x)))
        return p + Vector((0, 0.03, 0.008)) * s if s > 0 else None

    belly_centre = Vector((0.0, 0.08, 0.69))

    def belly(i, p):
        if hw[i] > 0:
            return None
        s = (1 - smooth(0.03, 0.15, (Vector((p.x * 0.8, 0, p.z)) - Vector((0, 0, belly_centre.z))).length)) * smooth(-0.02, 0.05, p.y)
        return p + Vector((0, 0.045, -0.008)) * s if s > 0 else None

    key("Orejas_Largas", scaled_ears(1.4))
    key("Orejas_Cortas", scaled_ears(0.62))
    key("Orejas_Caidas", drooping)
    key("Nariz_Larga", long_nose)
    key("Nariz_Chata", flat_nose)
    key("Mandibula", jaw)
    key("Ceja", brow)
    key("Panza", belly)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    scene = bpy.context.scene
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    off = max(abs(arm.matrix_world[r][c] - (r == c)) for r in range(4) for c in range(4))
    assert off < 1e-4, arm.matrix_world  # an import round-off at most
    arm.matrix_world = Matrix.Identity(4)

    # 1. Record every take in armature space, per source frame.
    src_fps = scene.render.fps
    recorded = {}
    arm.animation_data_create()
    for act in list(bpy.data.actions):
        take = take_of(act.name)
        if take is None:
            continue  # Walk.001 / Walk.002: leftover copies
        arm.animation_data.action = act
        if hasattr(arm.animation_data, "action_slot") and act.slots and arm.animation_data.action_slot is None:
            arm.animation_data.action_slot = act.slots[0]
        f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
        frames = []
        for f in range(f0, f1 + 1):
            scene.frame_set(f)
            frames.append({pb.name: pb.matrix.copy() for pb in arm.pose.bones})
        recorded[take] = frames
        print("recorded", take, len(frames), "frames")
    arm.animation_data.action = None
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act)
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

    # 2. Mesh object transforms into their data (the belt is turned, the shoulder pieces scaled), parented plainly.
    for o in meshes:
        o.data.transform(o.matrix_world)
        o.matrix_parent_inverse = Matrix.Identity(4)
        o.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

    # 3. T rest pose: each arm chain (upper arm, forearm, hand) straight out along its side, level.
    def aim(pb, direction):
        bone_dir = (pb.tail - pb.head).normalized()
        rot = bone_dir.rotation_difference(direction).to_matrix().to_4x4()
        head = pb.head.copy()
        pb.matrix = Matrix.Translation(head) @ rot @ Matrix.Translation(-head) @ pb.matrix
        bpy.context.view_layer.update()

    for side, sign in (("L", 1), ("R", -1)):
        for part in ("Upper Arm", "Lower Arm", "Hand"):
            aim(arm.pose.bones[f"{part}.{side}"], Vector((sign, 0, 0)))
    for o in meshes:
        mod = next(m for m in o.modifiers if m.type == "ARMATURE")
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in meshes:
        m = o.modifiers.new("Armature", "ARMATURE")
        m.object = arm

    # 4. Humanoid names (vertex groups by hand: the rename only follows them through a modifier made before it).
    old_names = [b.name for b in arm.data.bones]
    for old in old_names:
        arm.data.bones[old].name = new_name(old)
        for o in meshes:
            g = o.vertex_groups.get(old)
            if g is not None:
                g.name = new_name(old)

    # 5. Eye faces on their own material slot.
    skin = bpy.data.objects["Goblin Low safe"]
    skin.name = "Goblin"
    skin.data.materials[0].name = "Goblin_Piel"
    eye_mat = bpy.data.materials.new("Goblin_Ojos")
    skin.data.materials.append(eye_mat)
    uv = skin.data.uv_layers.active.data
    eyes = 0
    for poly in skin.data.polygons:
        c = sum((uv[i].uv for i in poly.loop_indices), Vector((0, 0))) / poly.loop_total
        if c.x > EYE_UV[0] and c.y > EYE_UV[1]:
            poly.material_index = 1
            eyes += 1
    print("eye faces", eyes, "of", len(skin.data.polygons))
    assert 0 < eyes < 2000, eyes
    for o, name in ((bpy.data.objects["Belt Low"], "Goblin_Cinto"), (bpy.data.objects["Bracers Armor"], "Goblin_Brazales"),
                    (bpy.data.objects["Shoulder Armor low"], "Goblin_Hombrera_D"), (bpy.data.objects["Shoulder Armor low.001"], "Goblin_Hombrera_I")):
        o.name = name
    for o in meshes:
        print("mesh", o.name, "mats", [m.name for m in o.data.materials], "x", round(min(v.co.x for v in o.data.vertices), 3), round(max(v.co.x for v in o.data.vertices), 3))
    bpy.data.materials["Material.003"].name = "Goblin_Brazales"
    bpy.data.materials["Belt"].name = "Goblin_Cinto"
    bpy.data.materials["Shoulder Armor "].name = "Goblin_Hombrera"

    # Polygons over four corners get no tangents in the FBX (the normal maps need them).
    for o in meshes:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        bm.to_mesh(o.data)
        bm.free()

    # 6. Face +Y like the bodies: turn the data, then rebuild the pose from the new rest.
    turn = Matrix.Rotation(math.pi, 4, "Z")
    for o in meshes:
        o.data.transform(turn)
    arm.data.transform(turn)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
        pb.rotation_mode = "QUATERNION"
    bpy.context.view_layer.update()

    shape_keys(skin)

    # 7. Re-bake each take on the new rest, resampled to 30 fps: the same armature-space matrices, turned.
    order = sorted(arm.pose.bones, key=lambda pb: len(pb.parent_recursive))
    old_of = {new_name(x): x for x in old_names}
    scene.render.fps = FPS
    for take, frames in recorded.items():
        act = bpy.data.actions.new(take)
        act.use_fake_user = True
        arm.animation_data.action = act
        seconds = (len(frames) - 1) / src_fps
        n = round(seconds * FPS)
        prev = {}
        for k in range(n + 1):
            s = k / n * (len(frames) - 1) if n else 0
            i = min(int(s), len(frames) - 2) if len(frames) > 1 else 0
            a = s - i
            for pb in order:
                old = old_of[pb.name]
                m0 = frames[i][old]
                m1 = frames[min(i + 1, len(frames) - 1)][old]
                loc = m0.to_translation().lerp(m1.to_translation(), a)
                rot = m0.to_quaternion().slerp(m1.to_quaternion(), a)
                pb.matrix = turn @ (Matrix.Translation(loc) @ rot.to_matrix().to_4x4())
                bpy.context.view_layer.update()
            for pb in order:
                q = pb.rotation_quaternion.copy()
                if pb.name in prev and prev[pb.name].dot(q) < 0:
                    q.negate()
                    pb.rotation_quaternion = q
                prev[pb.name] = q
                pb.keyframe_insert("rotation_quaternion", frame=k + 1)
                if pb.name == "Hips":
                    pb.keyframe_insert("location", frame=k + 1)
        print("baked", take, n + 1, "frames")
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

    arm.name = "Goblin_Rig"
    top = max((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
    print("height", round(top, 3), "hips", tuple(round(c, 3) for c in arm.data.bones["Hips"].head_local))
    for side in ("Left", "Right"):
        b = arm.data.bones[side + "Hand"]
        print(side, "hand", tuple(round(c, 3) for c in b.head_local), "toes", tuple(round(c, 3) for c in arm.data.bones[side + "Toes"].tail_local))

    common = dict(apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False,
                  axis_forward="-Z", axis_up="Y", add_leaf_bones=False, use_armature_deform_only=True,
                  armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X", use_custom_props=False,
                  use_metadata=False)
    os.makedirs(os.path.dirname(BODY_OUT), exist_ok=True)
    os.makedirs(os.path.dirname(CLIPS_OUT), exist_ok=True)
    for o in bpy.data.objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=BODY_OUT, use_selection=True, object_types={"MESH", "ARMATURE"},
                             mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=True, bake_anim=False,
                             path_mode="STRIP", embed_textures=False, **common)
    for o in bpy.data.objects:
        o.select_set(o == arm)
    bpy.ops.export_scene.fbx(filepath=CLIPS_OUT, use_selection=True, object_types={"ARMATURE"}, bake_anim=True,
                             bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0,
                             bake_anim_force_startend_keying=True, **common)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "salida", "goblin_unity.blend"))
    print("written", BODY_OUT, CLIPS_OUT)


main()
