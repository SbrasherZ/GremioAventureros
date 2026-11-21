"""Base human bodies (male and female, in underwear) for the character creator.

    blender --background --factory-startup --python personajes.py [-- m f]

The geometry is in personajes_cuerpo.py (one parametric generator, the same
topology for both sexes). Here: the mesh object, shape keys (the generator with
one knob turned, minus the basis), the Unity Humanoid armature, heat weights
with fixed rigid parts, FBX export to salida/Personajes/ and a re-import check.
A .blend is saved next to each FBX for the gallery script.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import comun  # noqa: E402
from personajes_cuerpo import KEYS, MATS, SEXES, P, build, joints  # noqa: E402,F401

OUT = os.path.join(DIR, "salida", "Personajes")


# ------------------------------------------------------------------ skeleton

PARENT = {
    "Spine": "Hips", "Chest": "Spine", "UpperChest": "Chest", "Neck": "UpperChest",
    "Head": "Neck", "LeftEye": "Head", "RightEye": "Head",
}
for _side in ("Left", "Right"):
    PARENT.update({
        _side + "Shoulder": "UpperChest", _side + "UpperArm": _side + "Shoulder",
        _side + "LowerArm": _side + "UpperArm", _side + "Hand": _side + "LowerArm",
        _side + "UpperLeg": "Hips", _side + "LowerLeg": _side + "UpperLeg",
        _side + "Foot": _side + "LowerLeg", _side + "Toes": _side + "Foot",
    })
    for _f in ("Thumb", "Index", "Middle", "Ring", "Little"):
        PARENT[_side + _f + "Proximal"] = _side + "Hand"
        PARENT[_side + _f + "Intermediate"] = _side + _f + "Proximal"
        PARENT[_side + _f + "Distal"] = _side + _f + "Intermediate"

BONES = ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "LeftEye", "RightEye"] + [
    s + n for s in ("Left", "Right") for n in (
        ["Shoulder", "UpperArm", "LowerArm", "Hand"]
        + [f + g for f in ("Thumb", "Index", "Middle", "Ring", "Little")
           for g in ("Proximal", "Intermediate", "Distal")]
        + ["UpperLeg", "LowerLeg", "Foot", "Toes"])]


def bone_z_axis(name):
    """Roll rule (bone local Z): spine/head/neck forward (-Y); arms, hands and
    fingers out of the palm (-Z in T-pose); legs forward; feet down; eyes up."""
    if "Eye" in name:
        return Vector((0, 0, 1))
    if any(t in name for t in ("Shoulder", "Arm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")):
        return Vector((0, 0, -1))
    if name.endswith("Foot") or name.endswith("Toes"):
        return Vector((0, 0, -1))
    return Vector((0, -1, 0))


def build_armature(name, p, mesh_b):
    J = joints(p)
    data = bpy.data.armatures.new(name + "_rig")
    arm = bpy.data.objects.new(name + "_rig", data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = data.edit_bones
    for bn in BONES:
        if bn in J:
            h, t = J[bn]
        elif bn.endswith("Eye"):
            c = mesh_b.eyes[1 if bn.startswith("Left") else -1]
            h, t = c + Vector((0, 0.010, 0)), c + Vector((0, -0.020, 0))
        else:   # thumb
            s = 1 if bn.startswith("Left") else -1
            tj = mesh_b.thumb[s]
            seg = ("Proximal", "Intermediate", "Distal").index(bn.split("Thumb")[1])
            h, t = tj[seg], tj[seg + 1]
        bone = eb.new(bn)
        bone.head, bone.tail = h, t
        bone.align_roll(bone_z_axis(bn))
    for bn in BONES:
        if bn in PARENT:
            eb[bn].parent = eb[PARENT[bn]]
            eb[bn].use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


# ------------------------------------------------------------------ object

def make_mesh(name, b):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(q) for q in b.co], [], [f for f, _ in b.faces])
    for m in MATS:
        mesh.materials.append(material(m))
    mesh.polygons.foreach_set("material_index", [MATS.index(m) for _, m in b.faces])
    mesh.polygons.foreach_set("use_smooth", [True] * len(b.faces))
    assert not mesh.validate(verbose=True), "invalid geometry"
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def material(name):
    return comun.material(name)


def fix_normals(obj):
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(obj.data)
    bm.free()


def add_shape_keys(obj, sex, base_co):
    obj.shape_key_add(name="Basis", from_mix=False)
    stats = {}
    for kname, knobs in KEYS:
        kb = obj.shape_key_add(name=kname, from_mix=False)
        co = build(P(sex, **knobs)).co
        assert len(co) == len(base_co)
        flat = [c for q in co for c in q]
        kb.data.foreach_set("co", flat)
        kb.value = 0.0   # Blender 5 adds new keys at 1.0; the FBX would carry that weight
        stats[kname] = max((a - c).length for a, c in zip(co, base_co))
    return stats


# ------------------------------------------------------------------ weights

# Parts with one fixed bone: only the iris follows the eye bone, the white,
# lash line, brows and ears stay with the head.
RIGID = {"irisL": "LeftEye", "irisR": "RightEye", "eyeL": "Head", "eyeR": "Head",
         "lashL": "Head", "lashR": "Head", "browL": "Head", "browR": "Head",
         "earL": "Head", "earR": "Head", "head_top": "Head"}


def skin(obj, arm, b):
    """Heat weights; rigid parts and the skull fixed by hand; then at most 4
    influences, weights under 0.01 dropped, normalized. Falls back to envelope
    weights when heat leaves verts unweighted."""
    for o in bpy.context.scene.objects:
        o.select_set(o in (obj, arm))
    bpy.context.view_layer.objects.active = arm
    with bpy.context.temp_override(active_object=arm, object=arm,
                                   selected_objects=[obj, arm],
                                   selected_editable_objects=[obj, arm]):
        res = bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    assert res == {"FINISHED"}, res
    names = [g.name for g in obj.vertex_groups]
    mesh = obj.data
    weights = []
    for v in mesh.vertices:
        weights.append({names[g.group]: g.weight for g in v.groups if g.weight > 0})
    body = [i for i, t in enumerate(b.tag) if t not in RIGID]
    empty = sum(1 for i in body if not weights[i])
    method = "heat"
    if empty > 0.02 * len(body):
        method = "envelope"
        for g in list(obj.vertex_groups):
            obj.vertex_groups.remove(g)
        with bpy.context.temp_override(active_object=arm, object=arm,
                                       selected_objects=[obj, arm],
                                       selected_editable_objects=[obj, arm]):
            bpy.ops.object.parent_set(type="ARMATURE_ENVELOPE")
        names = [g.name for g in obj.vertex_groups]
        weights = [{names[g.group]: g.weight for g in v.groups if g.weight > 0}
                   for v in mesh.vertices]
    for i, t in enumerate(b.tag):
        if t in RIGID:
            weights[i] = {RIGID[t]: 1.0}
        elif t.startswith("head") and int(t[4:]) >= 4:   # skull from the jaw up
            weights[i] = {"Head": 1.0}
        elif t == "head3":
            weights[i] = {"Head": 0.8, "Neck": 0.2}
        # no weight may cross to the other side of the body
        side = None
        if t.endswith("L") and not t.startswith("head"):
            side = "Right"
        elif t.endswith("R") and not t.startswith("head"):
            side = "Left"
        if side:
            weights[i] = {n: w for n, w in weights[i].items() if not n.startswith(side)}
    for g in list(obj.vertex_groups):
        obj.vertex_groups.remove(g)
    groups = {n: obj.vertex_groups.new(name=n) for n in BONES}
    unweighted = 0
    for i, w in enumerate(weights):
        top = sorted(((v, n) for n, v in w.items() if v >= 0.01 and n in groups), reverse=True)[:4]
        tot = sum(v for v, _ in top)
        if not tot:
            unweighted += 1
            continue
        for v, n in top:
            groups[n].add([i], v / tot, "REPLACE")
    return method, unweighted


# ------------------------------------------------------------------ export

def export(obj, arm, path):
    """FBX for Unity with the armature root unrotated: the data is turned by
    the axis conversion beforehand and the object by its inverse, so the
    exporter's conversion cancels on the root (Apply Transform is unsafe with
    armatures)."""
    conv = Matrix.Rotation(-math.pi / 2, 4, "X")
    obj.data.transform(conv, shape_keys=True)
    arm.data.transform(conv)
    arm.matrix_world = conv.inverted()
    bpy.context.view_layer.update()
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
        bake_anim=False, use_custom_props=False, path_mode="STRIP",
        use_metadata=False)
    # back to the upright scene
    inv = conv.inverted()
    obj.data.transform(inv, shape_keys=True)
    arm.data.transform(inv)
    arm.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update()


def verify(path, height, nverts, tris):
    """Re-import with raw file axes (what Unity reads) and check it."""
    comun.reset_scene()
    for a in list(bpy.data.armatures):
        bpy.data.armatures.remove(a)
    bpy.ops.import_scene.fbx(filepath=path, use_manual_orientation=True,
                             axis_forward="Y", axis_up="Z")
    objs = list(bpy.context.scene.objects)
    meshes = [o for o in objs if o.type == "MESH"]
    arms = [o for o in objs if o.type == "ARMATURE"]
    assert len(meshes) == 1 and len(arms) == 1, [(o.name, o.type) for o in objs]
    me, ar = meshes[0], arms[0]
    for o in (me, ar):
        if o.parent is None:
            assert max(abs(a) for a in o.rotation_euler) < 1e-4, (o.name, tuple(o.rotation_euler))
            assert all(abs(c - 1) < 1e-4 for c in o.scale), (o.name, tuple(o.scale))
    assert me.parent == ar, "mesh not parented to the armature"
    assert any(m.type == "ARMATURE" and m.object == ar for m in me.modifiers), "not skinned"
    names = {bn.name for bn in ar.data.bones}
    assert names == set(BONES), (names ^ set(BONES))
    keys = [k.name for k in me.data.shape_keys.key_blocks]
    assert keys == ["Basis"] + [k for k, _ in KEYS], keys
    on = [k.name for k in me.data.shape_keys.key_blocks[1:] if k.value != 0]
    assert not on, ("shape keys not at 0", on)
    assert len(me.data.vertices) == nverts, (len(me.data.vertices), nverts)
    mw = me.matrix_world
    ys = [(mw @ v.co).y for v in me.data.vertices]
    zs = [(mw @ v.co).z for v in me.data.vertices]
    h = max(ys) - min(ys)
    assert abs(min(ys)) < 2e-3, ("feet not at y=0", min(ys))
    assert abs(h - height) < 0.01, ("height", h)
    # the face looks to +Z in file axes (Unity forward)
    top = [(mw @ v.co) for v in me.data.vertices if (mw @ v.co).y > height - 0.2]
    nose = max(top, key=lambda q: q.z)
    assert nose.z > 0.05, ("face does not point +Z", tuple(nose))
    lh = ar.data.bones["LeftHand"].head_local
    assert lh.x > 0.5, ("left hand not on +X", tuple(lh))
    # hand axes as Unity reads them (file axes: X right, Y up, Z forward)
    axes = {}
    for sd in ("Left", "Right"):
        m3 = ar.data.bones[sd + "Hand"].matrix_local.to_3x3()
        axes[sd] = {"Y": tuple(round(c, 2) for c in m3.col[1]),
                    "Z": tuple(round(c, 2) for c in m3.col[2])}
    return dict(height=round(h, 4), bones=len(names), keys=len(keys) - 1,
                verts=len(me.data.vertices), nose_z=round(nose.z, 3), hand_axes=axes)


# ------------------------------------------------------------------ main

def generate(sex):
    comun.reset_scene()
    for a in list(bpy.data.armatures):
        bpy.data.armatures.remove(a)
    name = "humano_" + sex
    p = P(sex)
    b = build(p)
    obj = make_mesh(name, b)
    fix_normals(obj)
    base_co = list(b.co)
    stats = add_shape_keys(obj, sex, base_co)
    arm = build_armature(name, p, b)
    obj.parent = arm
    method, unweighted = skin(obj, arm, b)
    tris = comun.triangles(obj)
    os.makedirs(OUT, exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0   # no .blend1 copies
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, name + ".blend"))
    fbx = os.path.join(OUT, name + ".fbx")
    export(obj, arm, fbx)
    nverts = len(obj.data.vertices)
    check = verify(fbx, p.height, nverts, tris)
    return dict(name=name, tris=tris, verts=nverts, weights=method,
                unweighted=unweighted, check=check,
                keys={k: round(v, 4) for k, v in stats.items()})


def main():
    sexes = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["m", "f"]
    rows = [generate(s) for s in sexes]
    for r in rows:
        print("@@", r)


if __name__ == "__main__":
    main()
