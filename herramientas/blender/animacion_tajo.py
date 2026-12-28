"""Heavy cut from the right, keyed from scratch (no capture): the whole body winds up and unwinds hips, chest, arm, blade.

  blender -b salida/Personajes/humano_m.blend --python animacion_tajo.py -- <out dir> [sheet] [export]

Every key is a pose in plain terms (r, f, u) = the character's right, forward and up. Trunk turns are world angles
(yaw + = to its left, pitch + = forward, roll + = to its left); arms are a direction and a reach from the shoulder in the
chest's frame, so the fist travels in arcs; feet are planted on the floor and solved by two-bone IK.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

FPS = 30
NAME = "AN_humano_m_TajoPesado"
# Unity builds the take's avatar on its first frame: that one is the T-pose, never played, or the hands (the blade) come out
# turned by whatever the clip began with. So key f is file frame f + LEAD, counted from 0: marks 1, 20, 25, 55.
LEAD = 1
WOUND, HIT, END = 19, 24, 54      # frames: cocked (a long wind-up holds here), contact, back on guard
SHOULDER_SHARE = 0.16             # of the arm's swing the collarbone takes
KNEE_STRAIGHT = 0.985             # of the leg's length: never locked

K = {
    # pelvis: where it goes (m) and how it is turned (deg)
    "hr": {0: .02, 5: -.02, 13: .05, 19: .06, 21: .03, 24: -.03, 29: -.06, 35: -.06, 45: 0, 54: .02},
    "hf": {0: -.02, 5: .02, 13: -.11, 19: -.15, 21: -.05, 24: .15, 26: .20, 29: .235, 35: .23, 45: .05, 54: -.02},
    "hu": {0: -.13, 5: -.15, 13: -.135, 19: -.15, 21: -.145, 24: -.18, 29: -.255, 35: -.235, 45: -.145, 54: -.13},
    "hy": {0: -24, 5: -12, 13: -50, 19: -58, 21: -34, 24: 26, 26: 36, 29: 43, 35: 45, 45: -4, 54: -24},
    "hp": {0: 6, 5: 7, 13: 2, 19: 0, 22: 8, 24: 12, 29: 16, 35: 14, 54: 6},
    "ho": {0: 0, 13: -5, 19: -7, 24: 3, 29: 6, 35: 5, 54: 0},
    # chest: the same turns, a beat later and wider
    "cy": {0: -34, 5: -20, 13: -82, 19: -98, 21: -90, 23: -28, 24: 24, 26: 62, 29: 80, 35: 85, 45: 10, 54: -34},
    "cp": {0: 12, 5: 16, 13: 0, 19: -6, 22: 8, 24: 20, 26: 28, 29: 33, 35: 29, 45: 15, 54: 12},
    "co": {0: 0, 5: 4, 13: -9, 19: -13, 22: -8, 24: 5, 29: 14, 35: 12, 54: 0},
    # head: on the enemy; it only gives way at the end of the swing
    "ly": {0: 0, 13: -14, 19: -20, 24: 2, 29: 26, 35: 20, 45: 6, 54: 0},
    "lp": {0: 5, 5: 7, 19: 2, 24: 9, 29: 14, 35: 8, 54: 5},
}
V = {
    # arms (r, f, u, reach): direction from the shoulder in the chest's frame, share of the arm's length
    "ar": {0: (.25, .62, -.62, .70), 5: (.10, .72, -.58, .72), 13: (.86, .10, .42, .74), 19: (.80, -.06, .60, .66),
           21: (.90, -.04, .46, .74), 23: (.80, .55, .20, .94), 24: (.28, .95, .02, .985), 26: (-.40, .90, -.12, .97),
           29: (-.80, .58, -.02, .90), 35: (-.80, .57, -.10, .87), 45: (-.10, .66, -.72, .74), 54: (.25, .62, -.62, .70)},
    "pr": {0: (.8, -.3, -.6, 0), 13: (.55, -.2, -.8, 0), 19: (.6, -.1, -.8, 0), 24: (.3, -.1, -.95, 0), 29: (.3, .7, -.4, 0),
           35: (.3, .7, -.5, 0), 54: (.8, -.3, -.6, 0)},
    # the free arm aims at the enemy in the wind-up and is thrown back by the cut
    "al": {0: (-.30, .75, -.35, .66), 5: (-.28, .66, -.50, .66), 13: (-.94, .28, -.10, .92), 19: (-.98, .14, -.02, .95),
           21: (-.95, .10, -.16, .88), 24: (-.74, -.12, -.70, .70), 26: (-.62, -.56, -.60, .74), 29: (-.36, -.78, -.52, .82),
           35: (-.36, -.72, -.60, .78), 45: (-.45, .30, -.80, .74), 54: (-.30, .75, -.35, .66)},
    "pl": {0: (-.6, 0, -.9, 0), 13: (-.1, -.3, -1, 0), 19: (-.1, -.3, -1, 0), 24: (-.5, -.8, -.3, 0), 29: (-.3, -.6, .5, 0),
           35: (-.3, -.6, .5, 0), 54: (-.6, 0, -.9, 0)},
}
# the sword hand: forearm turn (palm down 0, thumb out +) and blade to forearm, both inside a wrist's range (deg)
GRIP = {0: (22, 72), 5: (8, 66), 13: (26, 62), 19: (6, 62), 21: (34, 56), 23: (90, 46), 24: (84, 44), 25: (48, 44),
        26: (-14, 46), 29: (-6, 54), 35: (-4, 58), 45: (14, 58), 54: (22, 72)}
GRIP_LEFT = {}      # the same for a weapon in the left hand; empty: an open hand
# feet: r, f, height of the ball, yaw (+ left), heel pitch
# the first and last keys are the warrior's living stance (animacion_combate.GUARD): the blow leaves from it and comes back
L0, R0 = (-.13, .25, 0, 6, 0), (.17, -.25, 0, -52, 8)
FEET = {
    "Left": {0: L0, 13: L0, 16: (-.13, .25, 0, 3, 14), 19: (-.13, .25, 0, 0, 22), 21.3: (-.13, .34, .06, 0, 8),
             23.3: (-.13, .43, 0, 4, -6), 24.3: (-.13, .43, 0, 4, 0), 38: (-.13, .43, 0, 4, 0), 41.5: (-.13, .34, .04, 5, 8),
             45: L0, 54: L0},
    "Right": {0: R0, 4: R0, 8: (.18, -.31, .04, -54, 12), 12: (.18, -.36, 0, -56, 6), 14: (.18, -.36, 0, -56, 0),
              20: (.18, -.36, 0, -56, 0), 24: (.18, -.36, 0, -24, 30), 29: (.17, -.34, 0, 6, 46), 37: (.17, -.34, 0, 6, 44),
              43: (.17, -.34, 0, -10, 34), 47: (.17, -.30, .035, -32, 20), 51: (.17, -.25, 0, -52, 10), 52.5: R0, 54: R0},
}
CURL = {"Left": {0: .35, 5: .35, 13: .12, 19: .08, 22: .4, 25: .9, 35: .75, 54: .35}, "Right": {0: 1.0, 54: 1.0}}
FIST = {"Thumb": (18, 28, 30), "Index": (62, 78, 45), "Middle": (68, 82, 48), "Ring": (72, 84, 50), "Little": (76, 84, 50)}


def spline(keys, t):
    """Monotone cubic (Fritsch-Carlson): no overshoot, a held value stays exactly still."""
    x = sorted(keys)
    y = [keys[k] for k in x]
    if t <= x[0]:
        return y[0]
    if t >= x[-1]:
        return y[-1]
    d = [(y[i + 1] - y[i]) / (x[i + 1] - x[i]) for i in range(len(x) - 1)]
    m = [0.0] + [0.0 if a * b <= 0 else math.copysign(min(abs(a + b) / 2, 3 * abs(a), 3 * abs(b)), a) for a, b in zip(d, d[1:])] + [0.0]
    i = max(j for j in range(len(x) - 1) if x[j] <= t)
    h = x[i + 1] - x[i]
    s = (t - x[i]) / h
    return (y[i] * (2 * s ** 3 - 3 * s * s + 1) + m[i] * h * (s ** 3 - 2 * s * s + s)
            + y[i + 1] * (3 * s * s - 2 * s ** 3) + m[i + 1] * h * (s ** 3 - s * s))


def many(keys, t):
    n = len(next(iter(keys.values())))
    return [spline({k: v[i] for k, v in keys.items()}, t) for i in range(n)]


def body(r, f, u):
    return Vector((-r, -f, u))


def turn(yaw, pitch, roll):
    return (Matrix.Rotation(math.radians(yaw), 3, "Z") @ Matrix.Rotation(math.radians(pitch), 3, "X")
            @ Matrix.Rotation(math.radians(roll), 3, "Y"))


def frame(d, h):
    d = d.normalized()
    h = (h - d * h.dot(d)).normalized()
    return Matrix((d, h, d.cross(h))).transposed()


def slerp(a, b, t):
    return a.to_quaternion().slerp(b.to_quaternion(), t).to_matrix()


def two_bone(a, target, l1, l2, pole):
    """Middle joint and the hinge that folds the first bone towards the second."""
    D = target - a
    n = min(D.length, (l1 + l2) * KNEE_STRAIGHT)
    D.normalize()
    e = (pole - D * pole.dot(D)).normalized()
    c = (l1 * l1 + n * n - l2 * l2) / (2 * l1 * n)
    mid = a + D * (l1 * c) + e * (l1 * math.sqrt(max(0.0, 1 - c * c)))
    return mid, a + D * n, e.cross(D)


class Rig:
    def __init__(self, ob):
        self.ob = ob
        self.rest = {b.name: b.matrix_local.to_3x3() for b in ob.data.bones}
        self.head = {b.name: b.head_local.copy() for b in ob.data.bones}
        self.parent = {b.name: b.parent.name if b.parent else None for b in ob.data.bones}
        self.warn = []

    def pose(self, t):
        H, G, P = self.head, {}, {}
        k = {n: spline(c, t) for n, c in K.items()}
        v = {n: many(c, t) for n, c in V.items()}

        def at(b):                      # a child's head, carried by its parent
            p = self.parent[b]
            return P[p] + G[p] @ (H[b] - H[p])

        G["Root"], P["Root"] = Matrix.Identity(3), H["Root"].copy()
        G["Hips"] = turn(k["hy"], k["hp"], k["ho"])
        P["Hips"] = H["Hips"] + body(k["hr"], k["hf"], k["hu"])
        # feet first: they say how high the pelvis can be
        ankles = {}
        for s in ("Left", "Right"):
            r, f, up, yaw, pitch = many(FEET[s], t)
            F = turn(yaw, pitch, 0)
            ball = H[s + "Toes"]
            base = Vector((0, 0, ball.z)) + body(r, f, up)
            heel_down = max(0.0, -pitch)     # toe up: about the heel
            if heel_down:
                back = Vector((0, H[s + "Foot"].y + .035 - ball.y, -ball.z))
                base += turn(yaw, 0, 0) @ back - F @ back
            G[s + "Foot"], P[s + "Toes"] = F, base
            G[s + "Toes"] = turn(yaw, min(pitch, 0), 0)
            ankles[s] = base + F @ (H[s + "Foot"] - ball)
        for _ in range(20):
            over = 0.0
            for s in ("Left", "Right"):
                hip = P["Hips"] + G["Hips"] @ (H[s + "UpperLeg"] - H["Hips"])
                L = (H[s + "LowerLeg"] - H[s + "UpperLeg"]).length + (H[s + "Foot"] - H[s + "LowerLeg"]).length
                over = max(over, (ankles[s] - hip).length - L * (KNEE_STRAIGHT - .004))
            if over <= 0:
                break
            P["Hips"].z -= over * 1.05
        k["drop"] = H["Hips"].z + k["hu"] - P["Hips"].z
        C = turn(k["cy"], k["cp"], k["co"])
        for b, w in (("Spine", .30), ("Chest", .66), ("UpperChest", 1.0)):
            G[b] = slerp(G["Hips"], C, w)
            P[b] = at(b)
        look = turn(k["ly"], k["lp"], 0)
        G["Neck"], P["Neck"] = slerp(C, look, .5), at("Neck")
        G["Head"], P["Head"] = look, at("Head")
        for s in ("Left", "Right"):
            u, l, f = s + "UpperLeg", s + "LowerLeg", s + "Foot"
            P[u] = at(u)
            yaw = many(FEET[s], t)[3]
            pole = turn(yaw * .8 + k["hy"] * .2, 0, 0) @ Vector((0, -1, 0))
            mid, end, h = two_bone(P[u], ankles[s], (H[l] - H[u]).length, (H[f] - H[l]).length, pole)
            P[l], P[f] = mid, end
            if (end - ankles[s]).length > .002:
                self.warn.append("f%.0f %s leg short %.0f mm" % (t, s, (end - ankles[s]).length * 1000))
            x = Vector((1, 0, 0))
            G[u] = frame(mid - P[u], h) @ frame(H[l] - H[u], x).transposed()
            G[l] = frame(end - mid, h) @ frame(H[f] - H[l], x).transposed()
        info = {}
        for s, sg, arm, pole in (("Right", -1, "ar", "pr"), ("Left", 1, "al", "pl")):
            c, u, l, hd = (s + n for n in ("Shoulder", "UpperArm", "LowerArm", "Hand"))
            r, f, up, reach = v[arm]
            d = (C @ body(r, f, up)).normalized()
            P[c] = at(c)
            swing = (C @ Vector((sg * .5, -.45, -.75))).normalized().rotation_difference(d)
            G[c] = Quaternion().slerp(swing, SHOULDER_SHARE).to_matrix() @ C
            P[u] = at(u)
            L1, L2 = (H[l] - H[u]).length, (H[hd] - H[l]).length
            mid, end, h = two_bone(P[u], P[u] + d * (reach * (L1 + L2)), L1, L2, C @ body(*v[pole][:3]))
            P[l], P[hd] = mid, end
            h0 = Vector((0, 0, -sg))
            G[u] = frame(mid - P[u], h) @ frame(H[l] - H[u], h0).transposed()
            straight = frame(end - mid, h) @ frame(H[hd] - H[l], h0).transposed()
            fore = (end - mid).normalized()
            if s == "Right":
                twist, ang = many(GRIP, t)
                G[hd] = (straight @ Matrix.Rotation(math.radians(twist), 3, Vector((-1, 0, 0)))
                         @ Matrix.Rotation(math.radians(ang - 90), 3, "Z"))
                info["blade"] = G[hd] @ Vector((0, -1, 0))
            elif GRIP_LEFT:
                twist, ang = many(GRIP_LEFT, t)
                G[hd] = (straight @ Matrix.Rotation(math.radians(twist), 3, Vector((-1, 0, 0)))
                         @ Matrix.Rotation(math.radians(90 - ang), 3, "Z"))
                twist = -twist
            else:
                twist = -14.0
                G[hd] = straight @ Matrix.Rotation(math.radians(twist), 3, "X")
            G[l] = straight @ Matrix.Rotation(math.radians(twist * .6), 3, Vector((sg, 0, 0)))
            info[s + "twist"] = twist
            info[s + "wrist"] = math.degrees(fore.angle(G[hd] @ Vector((sg, 0, 0))))
            curl = spline(CURL[s], t)
            for fg, angs in FIST.items():
                for j, a in zip(("Proximal", "Intermediate", "Distal"), angs):
                    n = s + fg + j
                    tip = H[s + fg + "Distal"] - H[s + fg + "Proximal"]
                    axis = tip.normalized().cross(Vector((0, 0, -1))).normalized()
                    G[n] = G[self.parent[n]] @ Matrix.Rotation(math.radians(a * curl), 3, axis)
                    if fg == "Thumb" and j == "Proximal":      # laid along the fingers, not stuck out
                        G[n] = G[n] @ Matrix.Rotation(math.radians((20 + 25 * curl) * sg), 3, "Z")
        info["fist"] = P["RightHand"] + G["RightHand"] @ Vector((-.07, 0, -.028))
        info["drop"] = k["drop"]
        basis = {}
        for n, g in G.items():
            p = self.parent[n]
            R = self.rest[n]
            basis[n] = (R.transposed() @ (G[p].transposed() if p else Matrix.Identity(3)) @ g @ R).to_quaternion()
        loc = self.rest["Hips"].transposed() @ (P["Hips"] - H["Hips"])
        return basis, loc, info


def bake(rig, name=NAME):
    ob = rig.ob
    ob.animation_data_clear()
    prev, rows = {}, []
    for pb in ob.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.matrix_basis = Matrix.Identity(4)
        pb.keyframe_insert("rotation_quaternion", frame=1, group=pb.name)
    ob.pose.bones["Hips"].keyframe_insert("location", frame=1, group="Hips")
    for f in range(END + 1):
        basis, loc, info = rig.pose(f)
        rows.append(info)
        for n, q in basis.items():
            if n == "Root":
                continue
            if n in prev and q.dot(prev[n]) < 0:
                q.negate()
            prev[n] = q
            pb = ob.pose.bones[n]
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f + 1 + LEAD, group=n)
        ob.pose.bones["Hips"].location = loc
        ob.pose.bones["Hips"].keyframe_insert("location", frame=f + 1 + LEAD, group="Hips")
    act = ob.animation_data.action
    act.name, act.use_fake_user = name, True
    sc = bpy.context.scene
    sc.render.fps, sc.frame_start, sc.frame_end = FPS, 1, END + 1 + LEAD
    return rows


def report(rig, rows):
    from mathutils.bvhtree import BVHTree
    last, me = None, next(o for o in bpy.data.objects if o.type == "MESH" and o.parent == rig.ob)
    held = {g.index for g in me.vertex_groups if g.name.startswith("Right") and "Leg" not in g.name and "Foot" not in g.name
            and "Toes" not in g.name}
    arm = {v.index for v in me.data.vertices if sum(g.weight for g in v.groups if g.group in held) > .3}
    faces = [list(q.vertices) for q in me.data.polygons if not arm & set(q.vertices)]      # all but the sword arm
    for f, i in enumerate(rows):
        bpy.context.scene.frame_set(f + 1 + LEAD)
        ev = me.evaluated_get(bpy.context.evaluated_depsgraph_get())
        tree = BVHTree.FromPolygons([me.matrix_world @ v.co for v in ev.to_mesh().vertices], faces)
        ev.to_mesh_clear()
        clear, low = 9.0, 9.0
        for n in range(16):                                     # blade against the body, from past the guard
            p = i["fist"] + i["blade"] * (.18 + n * .06)
            d = tree.find_nearest(p)[3]
            clear, low = min(clear, d), min(low, p.z)
        tip = i["fist"] + i["blade"] * .85
        v = 0 if last is None else (tip - last).length * FPS
        last = tip
        print("f%02d tip r%+.2f f%+.2f u%.2f %5.1f m/s | forearm twist %4.0f wrist %3.0f | pelvis lowered %3.0f mm | blade to body %4.0f mm, floor %4.0f mm" % (
            f, -tip.x, -tip.y, tip.z, v, i["Righttwist"], i["Rightwrist"], i["drop"] * 1000,
            clear * 1000, low * 1000))
    print("WARN", rig.warn or "none")


def sheet(rig, rows, out):
    """Contact sheet with a stand-in sword: front 3/4 and side."""
    sc = bpy.context.scene
    me = bpy.data.meshes.new("sword")
    a, b, c = .022, .006, 1
    vs = [(x * a, y * b, z) for z in (-.12, .85) for x, y in ((-c, -c), (c, -c), (c, c), (-c, c))]
    me.from_pydata(vs, [], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    sw = bpy.data.objects.new("sword", me)
    sc.collection.objects.link(sw)
    fl = bpy.data.meshes.new("floor")
    fl.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
    sc.collection.objects.link(bpy.data.objects.new("floor", fl))
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 300, 300, 100
    sc.display.shading.light, sc.display.shading.show_cavity, sc.display.shading.show_shadows = "STUDIO", True, True
    sc.display.shading.color_type = "OBJECT"
    sw.color = (.9, .25, .1, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    sc.camera, cam.data.type, cam.data.ortho_scale = cam, "ORTHO", 2.5
    for nm, eye in (("a", Vector((-2.2, -4, 1.0))), ("b", Vector((-5, -.3, .3)))):
        at = Vector((0, -.12, .95))
        cam.location = at + eye
        cam.rotation_euler = (-eye).to_track_quat("-Z", "Y").to_euler()
        for f in SHOW:
            sc.frame_set(f + 1 + LEAD)
            i = rows[f]
            z = i["blade"]
            x = z.cross(rig.ob.matrix_world.to_3x3() @ Vector((0, 0, 1)))
            x = x.normalized() if x.length > .01 else Vector((1, 0, 0))
            sw.matrix_world = Matrix.Translation(i["fist"]) @ Matrix((x, z.cross(x), z)).transposed().to_4x4()
            sc.render.filepath = os.path.join(out, "%s_%02d.png" % (nm, f))
            bpy.ops.render.render(write_still=True)


SHOW = (0, 5, 9, 13, 19, 21, 22, 23, 24, 25, 26, 29, 35, 41, 46, 54)


def export(rig, out):
    ob = rig.ob
    ob.data.transform(Matrix.Rotation(math.pi, 4, "Z"))     # Unity faces +Z
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.context.scene.objects:
        o.select_set(o == ob)
    path = os.path.join(out, NAME + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, use_armature_deform_only=True, armature_nodetype="NULL", primary_bone_axis="Y",
        secondary_bone_axis="X", bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, use_custom_props=False, use_metadata=False)
    print("exported", path)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    os.makedirs(args[0], exist_ok=True)
    R = Rig(next(o for o in bpy.data.objects if o.type == "ARMATURE"))
    R.ob.data.pose_position = "POSE"
    for A in list(bpy.data.actions):
        bpy.data.actions.remove(A)
    ROWS = bake(R)
    report(R, ROWS)
    if "sheet" in args:
        sheet(R, ROWS, args[0])
    if "export" in args:
        export(R, args[0])
