"""Skill gestures (docs/HABILIDADES.md, kit-animaciones §10h): one take per gesture family, arms and trunk only.
The feet stay in the standing pose, so Unity can play it as a layer over the legs of whatever the body is doing
(standing, walking, running) or on its own. Built on the idles' descriptor engine (animacion_reposo: hands anchored
to a body bone, arm IK with pole, the walk's leg IK for the stand), imported and untouched.

A gesture is keyed in frames at 30 fps and carries three markers Unity stretches the take by (see GESTURES):
  wound  last frame of the anticipation (the hand has arrived; a long preparation holds here)
  hit    the frame where the game applies the effect (SkillCast.FirstHit)
  follow end of the follow-through; from here the take returns to the standing pose by frame N.

  MCP: sys.path.insert(0, r"E:\\GremioAventureros\\herramientas\\blender"); import animacion_gestos as g
       rig = g.rp.setup("m"); K, an = g.build("front", "m"); g.pose(rig, K, an, 18)
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import animacion_reposo as rp  # noqa: E402

w, sn, SD = rp.w, rp.sn, rp.SD
FPS = 30
CAST = "R"                          # the casting hand (the weapon hand); the other is the free one
AN = dict(L="UpperChest", R="UpperChest")
SX = ["m"]                          # the sex being built; set by build() and stance_caster()
GESTURES = {}                       # name -> dict(N, wound, hit, follow)


def H(s, palm, fingers, palm_dir, elbow, curl=1.0, sw=1.0):
    """Hand channels from rest-world terms (see rp.hand); x > 0 is the character's left."""
    t = {}
    if SX[0] == "f":                    # the woman: shoulders 3 cm lower and 3 cm narrower, arms 2 cm shorter, chest 2 cm further forward
        palm = (palm[0] * 0.85, palm[1] * 0.96 - 0.01, palm[2] - 0.03)
    rp.hand(t, s, AN, palm, fingers, palm_dir, elbow, curl, sw)
    return t


def trunk(sp=(0, 0, 0), ch=(0, 0, 0), uc=(0, 0, 0), look=0.8, sh_cast=0.0, sh_free=0.0, nod=0.0):
    """Trunk channels; the head turns back against the trunk's yaw (look 1 = fully) so the gaze stays on the target."""
    yaw = sp[2] + ch[2] + uc[2]
    sgn = -1.0 if CAST == "R" else 1.0
    d = dict(sp=sp, ch=ch, uc=uc, nk=(nod * 0.4, 0, -yaw * look * 0.35), hd=(nod * 0.6, 0, -yaw * look * 0.65))
    d["sh_" + CAST] = (0, 0, sh_cast)
    d["sh_" + ("L" if CAST == "R" else "R")] = (0, 0, sh_free)
    return d


def stand_keys(frame, fk):
    A = rp.stand_d(AN)
    for s, _, _ in SD:
        A["sw_" + s] = (1.0,)           # the IK arm keeps its whole swivel; the standing arm comes from fk
        A["fk_" + s] = (fk,)
    return frame, A


def merge(*parts):
    d = {}
    for p in parts:
        d.update(p)
    return d


# ------------------------------------------------------------------ Conjuro al frente

def front(sx):
    """A bolt thrown with the hand: the hand comes up to the chest and the trunk coils back, the palm snaps out at the
    target, the free hand swings back for balance, then both settle. Cast hand = the right one."""
    free = "L" if CAST == "R" else "R"
    cs = -1.0 if CAST == "R" else 1.0                  # x of the cast side
    N, wound, hit, follow = 40, 14, 18, 24
    GESTURES["front"] = dict(N=N, wound=wound, hit=hit, follow=follow)
    S0 = stand_keys(1, 1.0)
    keys = [S0, (N, merge(S0[1], {"fk_L": (1.0,), "fk_R": (1.0,)}))]
    A = S0[1]
    # the arms leave the standing arm (fk) early and are on IK by the time the hand is half way
    for s, _, _ in SD:
        keys.append((2, {c + s: A[c + s] for c in ("hl_", "hr_", "he_", "cu_")} | {"fk_" + s: (1.0,)}))
        keys.append((7, {"fk_" + s: (0.0,)}))
        keys.append((N - 5, {"fk_" + s: (0.0,)}))
    wnd = merge(
        H(CAST, (cs * 0.21, -0.28, 1.23), (0, -0.25, 1), (-cs * 0.3, -1, 0.1), (cs * 0.5, 0.5, -0.8), 0.7),
        H(free, (-cs * 0.20, -0.17, 1.07), (-cs * 0.2, -0.5, -0.8), (cs * 0.6, -0.1, 0.8), (-cs * 0.6, 0.4, -0.9), 1.0),
        trunk(sp=(0, 0, -2 * 1), ch=(-1.0, 0, -4), uc=(-4.0, 0, -6), sh_cast=-3.0, sh_free=2.0, nod=1.0))
    hitp = merge(
        H(CAST, (cs * 0.14, -0.46, 1.38), (0, -0.2, 1), (-cs * 0.05, -1, 0.1), (cs * 0.7, 0.3, -0.7), 0.15),
        H(free, (-cs * 0.32, -0.02, 1.16), (-cs * 0.3, 0.3, -1), (cs * 0.8, 0, 0.4), (-cs * 0.7, 0.5, -0.8), 1.0),
        trunk(sp=(2.0, 0, 2), ch=(3.0, 0, 6), uc=(8.0, 0, 8), sh_cast=6.0, sh_free=-3.0, nod=-2.0))
    fol = merge(
        H(CAST, (cs * 0.15, -0.44, 1.33), (0, -0.2, 1), (-cs * 0.1, -1, 0.0), (cs * 0.7, 0.3, -0.7), 0.35),
        H(free, (-cs * 0.30, -0.06, 1.12), (-cs * 0.3, 0.2, -1), (cs * 0.8, 0, 0.4), (-cs * 0.7, 0.5, -0.8), 1.0),
        trunk(sp=(1.5, 0, 1.5), ch=(2.0, 0, 4), uc=(5.0, 0, 5), sh_cast=4.0, sh_free=-2.0, nod=-1.0))
    keys += [(wound, wnd), (hit, hitp), (follow, fol)]
    # the arms and trunk come back to the stand over the rest of the take
    back = {c + s: A[c + s] for s, _, _ in SD for c in ("hl_", "hr_", "he_", "cu_")}
    keys.append((N - 4, merge(back, {k: A[k] for k in ("sp", "ch", "uc", "nk", "hd", "sh_L", "sh_R")})))
    return rp.Keys(keys), AN

# ------------------------------------------------------------------ Grimorio: libro abierto en la izquierda, palma con la derecha

def caster(name, times, wound, hit, fol):
    """Grimoire caster take from the combat pose: the book open on the left hand (its pages turn by themselves, the
    book's own effect), the right hand up with the open palm to the target; a pose is dict(hand=rh args, book=(dz, tilt),
    trunk=trunk kwargs). Starts and ends in the ready pose."""
    free = "L" if CAST == "R" else "R"                 # the book hand
    cs = -1.0 if CAST == "R" else 1.0
    w_, h_, f_, N = times
    GESTURES[name] = dict(N=N, wound=w_, hit=h_, follow=f_)
    A = stand_keys(1, 1.0)[1]

    def bk(dz=0.0, tilt=0.0):                          # the book hand: palm up, fingers forward, the book on it
        return H(free, (-cs * 0.13, -0.24 - 0.03 * tilt, 1.20 + dz), (-cs * 0.1, -1, 0.35), (0, 0.25 - tilt, 1), (-cs * 0.4, 0.6, -1), 0.55)

    def rh(y, z, x=0.20, curl=0.5, fingers=(0, -0.25, 1), palm_dir=(-0.2, -1, 0.1)):   # open palm to the target, fingers up
        return H(CAST, (cs * x, y, z), fingers, (cs * palm_dir[0], palm_dir[1], palm_dir[2]), (cs * 0.5, 0.5, -0.8), curl)

    base = stance_caster(SX[0])[0]                      # the combat stance: legs, pelvis and trunk the take starts from

    def pose(p):
        t = trunk(**p["trunk"])                        # trunk channels are changes on top of the stance's
        t = {k: tuple(x + y for x, y in zip(base[k], v)) for k, v in t.items()}
        return merge(base, bk(*p["book"]), rh(*p["hand"][:4], **p["hand"][4]), t)

    ready = dict(A)
    ready.update(pose(dict(book=(0, 0), hand=(-0.33, 1.25, 0.20, 0.5, {}), trunk={})))
    ready.update({"fk_L": (0.0,), "fk_R": (0.0,)})
    keys = [(1, ready), (N, dict(ready))]
    keys += [(w_, pose(wound)), (h_, pose(hit)), (f_, pose(fol))]
    return rp.Keys(keys), AN


def palm(sx, reach=1.0, times=(6, 10, 14, 24), name="palm"):
    """A skill's push (reach 1) or a basic bolt's flick (less): a short pull back, the palm snaps at the target, settles."""
    push = lambda a, b: a + (b - a) * reach            # noqa: E731
    wound = dict(book=(0.01, 0), hand=(-0.28, 1.24, 0.21, 0.6, {}), trunk=dict(ch=(0.0, 0, -3), uc=(-1.0, 0, -5), sh_cast=-2.0))
    hit = dict(book=(0.02, 0.3), hand=(push(-0.33, -0.46), push(1.25, 1.38), push(0.20, 0.14), 0.2, {}),
               trunk=dict(sp=(0.5 * reach, 0, reach), ch=(2.0 * reach, 0, 5 * reach), uc=(5.0 * reach, 0, 7 * reach), sh_cast=5.0 * reach, nod=-reach))
    fol = dict(book=(0.01, 0.1), hand=(push(-0.33, -0.44), push(1.25, 1.33), push(0.20, 0.15), 0.35, {}),
               trunk=dict(ch=(1.0 * reach, 0, 3 * reach), uc=(2.5 * reach, 0, 4 * reach), sh_cast=2.5 * reach))
    return caster(name, times, wound, hit, fol)


def heavy(sx):
    """The charged heavy: the hand draws back to the shoulder with the trunk coiled (held while the charge lasts, the
    `wound` frame), then it is thrown at the target with the whole body and settles."""
    wound = dict(book=(0.02, 0), hand=(-0.12, 1.30, 0.24, 0.9, dict(fingers=(0.1, -0.2, 1), palm_dir=(-0.5, -1, 0.1))),
                 trunk=dict(sp=(-1.0, 0, -3), ch=(-2.0, 0, -8), uc=(-4.0, 0, -9), sh_cast=-5.0, nod=1.0))
    hit = dict(book=(0.03, 0.4), hand=(-0.45, 1.36, 0.13, 0.1, {}),
               trunk=dict(sp=(1.0, 0, 2), ch=(3.0, 0, 7), uc=(8.0, 0, 10), sh_cast=7.0, nod=-2.0))
    fol = dict(book=(0.01, 0.15), hand=(-0.42, 1.32, 0.15, 0.3, {}),
               trunk=dict(sp=(0.5, 0, 1), ch=(1.5, 0, 4), uc=(4.0, 0, 5), sh_cast=3.0))
    return caster("heavy", (12, 16, 21, 32), wound, hit, fol)


def down(sx):
    """Area spells: the hand lifts a little, then the palm presses down toward the ground where the spell lands."""
    d = dict(fingers=(0, -1, -0.12), palm_dir=(0, -0.1, -1))
    wound = dict(book=(0.01, 0), hand=(-0.26, 1.36, 0.20, 0.6, {}), trunk=dict(ch=(-1.0, 0, -3), uc=(-2.0, 0, -4), sh_cast=-2.0))
    hit = dict(book=(0.02, 0.3), hand=(-0.42, 1.20, 0.13, 0.1, d),
               trunk=dict(sp=(2.0, 0, 1), ch=(4.0, 0, 4), uc=(7.0, 0, 5), sh_cast=4.0, nod=3.0))
    fol = dict(book=(0.01, 0.1), hand=(-0.40, 1.21, 0.14, 0.25, d),
               trunk=dict(sp=(1.0, 0, 1), ch=(2.0, 0, 3), uc=(4.0, 0, 4), sh_cast=2.0, nod=1.5))
    return caster("down", (7, 12, 18, 28), wound, hit, fol)


def prop_book(rig, hand="LeftHand"):
    """A stand-in grimoire (box) riding the hand, only to judge the pose; Unity draws the real model."""
    old = bpy.data.objects.get("prop_libro")
    if old:
        bpy.data.objects.remove(old)
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    ob = bpy.context.active_object
    ob.name = "prop_libro"
    ob.dimensions = (0.15, 0.11, 0.025)
    bn = rig.data.bones[hand]
    ob.location = rig.matrix_world @ (bn.head_local + Vector((0.065, 0.0, -0.03)))
    bpy.context.view_layer.update()
    ob.parent, ob.parent_type, ob.parent_bone = rig, "BONE", hand
    ob.matrix_parent_inverse = (rig.matrix_world @ bn.matrix_local).inverted()
    return ob

# ------------------------------------------------------------------ Posición de combate del caster

def stance_caster(sx):
    """Combat stance of the grimoire caster, the pose the idle takes when combat starts: side-on to the enemy with the
    right foot forward, the weight on the back foot and the knees soft, the trunk turned back square to the target, the
    grimoire open on the left hand and the right hand already up with the open palm to the enemy. Returns (descriptor,
    anchors, spec) in the idles' terms (animacion_reposo.make)."""
    SX[0] = sx
    cs = -1.0 if CAST == "R" else 1.0                  # x of the cast side (+ = left)
    d = rp.stand_d(AN)
    for s, _, _ in SD:
        d["sw_" + s] = (1.0,)
    d.update(
        hip=(-cs * 0.04, 0.05, -0.045), pr=(1.0, 0, -cs * 14.0),
        sp=(2.0, 0, cs * 3.0), ch=(1.0, 0, cs * 4.0), uc=(2.0, 0, cs * 4.0), nk=(0, 0, cs * 1.0), hd=(0, 0, cs * 2.0),
        fo_R=(cs * 0.08, -0.17, 0) if CAST == "R" else (0.09, 0.10, 0),
        fo_L=(0.09, 0.10, 0) if CAST == "R" else (-cs * 0.08, -0.17, 0),
        fy_R=(8.0,) if CAST == "R" else (22.0,), fy_L=(22.0,) if CAST == "R" else (8.0,),
        fp_L=(6.0,) if CAST == "R" else (0.0,), fp_R=(0.0,) if CAST == "R" else (6.0,))
    free = "L" if CAST == "R" else "R"
    d.update(H(free, (-cs * 0.13, -0.24, 1.20), (-cs * 0.1, -1, 0.35), (0, 0.25, 1), (-cs * 0.4, 0.6, -1), 0.55))
    d.update(H(CAST, (cs * 0.20, -0.33, 1.25), (0, -0.25, 1), (-cs * 0.2, -1, 0.1), (cs * 0.5, 0.5, -0.8), 0.5))
    return d, AN, dict(steps="LR", shift=-cs * 1.0)


rp.POSTURES[("m", "CombateCaster")] = dict(fn=lambda: stance_caster("m"), label="combate del lanzador")
rp.POSTURES[("f", "CombateCaster")] = dict(fn=lambda: stance_caster("f"), label="combate del lanzador")


def prop_orb(rig, hand="LeftHand"):
    """A stand-in orb (sphere) riding the hand, to judge whether the grimoire takes also serve the orb."""
    old = bpy.data.objects.get("prop_orbe")
    if old:
        bpy.data.objects.remove(old)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.055)
    ob = bpy.context.active_object
    ob.name = "prop_orbe"
    bn = rig.data.bones[hand]
    ob.location = rig.matrix_world @ (bn.head_local + Vector((0.065, 0.0, -0.065)))
    bpy.context.view_layer.update()
    ob.parent, ob.parent_type, ob.parent_bone = rig, "BONE", hand
    ob.matrix_parent_inverse = (rig.matrix_world @ bn.matrix_local).inverted()
    return ob


def export_set(rig, sx):
    """One FBX per sex with the combat stance (In, loop, Out) and the four casts, facing +Z for Unity as the other clips.
    Done in place: the armature is turned 180 deg about Z for the export and turned back; the export is then
    reimported into the same scene (its objects and actions removed again) to check bones, takes and frames."""
    import math
    from mathutils import Matrix
    want = ["AN_humano_%s_Idle_CombateCaster" % sx, "AN_humano_%s_Idle_CombateCaster_In" % sx,
            "AN_humano_%s_Idle_CombateCaster_Out" % sx] + ["AN_humano_%s_Cast_%s" % (sx, n) for n in ("Flick", "Palm", "Heavy", "Down")]
    others = [a.name for a in bpy.data.actions if a.name not in want]
    assert not others, others
    acts = [bpy.data.actions[n] for n in want]
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "AN_humano_%s_Combate_Caster.fbx" % sx)
    rig.animation_data_create().action = acts[0]
    hid = rig.hide_get()
    rig.hide_set(False)                         # a hidden object cannot be the active one
    bpy.context.view_layer.objects.active = rig
    for o in bpy.context.scene.objects:
        o.select_set(o == rig)
    rot = lambda a_: Matrix.Rotation(a_, 4, "Z")      # noqa: E731
    rig.data.transform(rot(math.pi))
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    try:
        bpy.ops.export_scene.fbx(
            filepath=path, use_selection=True, object_types={"ARMATURE"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
            bake_space_transform=False, axis_forward="-Z", axis_up="Y",
            add_leaf_bones=False, use_armature_deform_only=True,
            armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
            bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
            bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
            use_custom_props=False, use_metadata=False)
    finally:
        rig.data.transform(rot(-math.pi))
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.object.mode_set(mode="OBJECT")
        rig.hide_set(hid)
    before_o, before_a = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=path)
    new_o = [o for o in bpy.data.objects if o not in before_o]
    arms = [o for o in new_o if o.type == "ARMATURE"]
    new_a = [a for a in bpy.data.actions if a not in before_a]
    info = ("verify FBX:", path, "armatures", len(arms), "bones", len(arms[0].data.bones) if arms else 0,
            "takes", sorted((a.name.split("|")[-1], tuple(int(x) for x in a.frame_range)) for a in new_a))
    for o in new_o:
        bpy.data.objects.remove(o)
    for a in new_a:
        bpy.data.actions.remove(a)
    return path, info


# ------------------------------------------------------------------ Posición de combate del ladrón

def stance_thief(sx):
    """Combat stance of the thief (two daggers): crouched and hunched forward, knees bent deep, feet wide and staggered
    ready to spring, head up on the target, the right dagger low and forward, the left tight to the body as a guard."""
    SX[0] = sx
    d = rp.stand_d(AN)
    for s, _, _ in SD:
        d["sw_" + s] = (1.0,)
    d.update(
        hip=(0.03, 0.10, -0.13), pr=(10.0, 0, 10.0),
        sp=(10.0, 0, -2.0), ch=(8.0, 0, -3.0), uc=(8.0, 0, -3.0), nk=(-14.0, 0, -1.0), hd=(-12.0, 0, -1.0),
        sh_L=(0, 0, 2.0), sh_R=(0, 0, 2.0),
        fo_R=(-0.10, -0.22, 0), fo_L=(0.12, 0.12, 0), fy_R=(8.0,), fy_L=(30.0,), fp_L=(10.0,))
    # reverse grip (the blade out of the little-finger side, along the forearm): fists forward, thumbs up, knuckles to the
    # target; the right dagger low and forward, the left tight to the body
    d.update(H("R", (-0.20, -0.32, 1.14), (0, -1, -0.15), (0.9, 0.1, 0.1), (-0.6, 0.5, -0.7), 2.0))
    d.update(H("L", (0.16, -0.22, 1.06), (0, -1, -0.15), (-0.9, 0.1, 0.1), (0.6, 0.6, -0.7), 2.0))
    # a crouched fighter is never still: twice the idles' live layer and a small spring in the knees (rp.live: live, bounce)
    return d, AN, dict(steps="LR", shift=1.0, live=2.2, bounce=0.014)


def prop_daggers(rig):
    """Stand-in daggers (boxes) held reversed in both fists, only to judge the pose."""
    for hand, sign in (("RightHand", -1.0), ("LeftHand", 1.0)):
        name = "prop_daga_" + hand
        old = bpy.data.objects.get(name)
        if old:
            bpy.data.objects.remove(old)
        bpy.ops.mesh.primitive_cube_add(size=1.0)
        ob = bpy.context.active_object
        ob.name = name
        ob.dimensions = (0.03, 0.17, 0.006)     # the blade: width along the fingers, long down from the little-finger side
        bn = rig.data.bones[hand]
        # T-pose, palm down: the fingers go along sign * X, the thumb to the front (-Y), the little finger to the back (+Y).
        # Reverse ("ice pick") grip, as the author drew it: the fist upright with the thumb up, the blade out of the
        # little-finger side pointing down, a little back toward the elbow, the guard against the fist.
        ob.location = rig.matrix_world @ (bn.head_local + Vector((sign * 0.045, 0.035 + 0.085, 0.0)))
        ob.rotation_euler[2] = -sign * 0.2
        bpy.context.view_layer.update()
        ob.parent, ob.parent_type, ob.parent_bone = rig, "BONE", hand
        ob.matrix_parent_inverse = (rig.matrix_world @ bn.matrix_local).inverted()


rp.POSTURES[("m", "CombateLadron")] = dict(fn=lambda: stance_thief("m"), label="combate del ladrón")
rp.POSTURES[("f", "CombateLadron")] = dict(fn=lambda: stance_thief("f"), label="combate del ladrón")


# ------------------------------------------------------------------ Gestos de combate cuerpo a cuerpo (sobre una postura)

def fighter(name, times, base, wound, hit, fol):
    """A melee or throwing take from a combat stance `base` (a descriptor): each pose is dict(R=hand args, L=hand args,
    trunk=trunk kwargs (changes on the stance's), hip=(dx, dy, dz) and pr=(pitch, roll, yaw) changes). Missing hands keep the
    stance's. Starts and ends in the stance (feet and pelvis of the loop, so Unity can go from loop to take and back)."""
    w_, h_, f_, N = times
    GESTURES[name] = dict(N=N, wound=w_, hit=h_, follow=f_)
    A = stand_keys(1, 1.0)[1]

    def pose(p):
        d = dict(base)
        for side in "LR":
            if p.get(side):
                d.update(H(side, *p[side][:5], **(p[side][5] if len(p[side]) > 5 else {})))
        t = trunk(**p.get("trunk", {}))
        d.update({k: tuple(x + y for x, y in zip(base[k], v)) for k, v in t.items()})
        for k, key in (("hip", "hip"), ("pr", "pr")):
            if k in p:
                d[key] = tuple(x + y for x, y in zip(base[key], p[k]))
        return d

    ready = dict(A)
    ready.update(base)
    ready.update({"fk_L": (0.0,), "fk_R": (0.0,)})
    keys = [(1, ready), (N, dict(ready))]
    keys += [(w_, pose(wound)), (h_, pose(hit)), (f_, pose(fol))]
    return rp.Keys(keys), AN


def thief_take(sx, which):
    """The thief's reverse-grip daggers (right hand): a slash across, a stab down, a throw."""
    base = stance_thief(sx)[0]
    R = lambda palm, fingers, pdir, elbow=(-0.6, 0.5, -0.7): (palm, fingers, pdir, elbow, 2.0)   # noqa: E731
    if which == "slash":      # lacerating: the fist from high on the right sweeps down and across to the left, the blade edge leading
        wound = dict(R=R((-0.32, -0.12, 1.36), (0, -0.6, 0.8), (0.9, 0.1, 0.2)),
                     trunk=dict(ch=(-2.0, 0, 9.0), uc=(-3.0, 0, 11.0), sh_cast=-4.0), hip=(0, 0.02, 0.0), pr=(0, 0, 6.0))
        hit = dict(R=R((0.00, -0.30, 1.10), (0.2, -1, -0.3), (0.4, 0.3, 0.8)),
                   trunk=dict(sp=(3.0, 0, -4.0), ch=(4.0, 0, -12.0), uc=(5.0, 0, -14.0), sh_cast=7.0), hip=(0, -0.08, -0.02), pr=(2.0, 0, -9.0))
        fol = dict(R=R((0.04, -0.28, 1.04), (0.3, -1, -0.3), (0.3, 0.3, 0.8)),
                   trunk=dict(sp=(2.0, 0, -2.0), ch=(3.0, 0, -8.0), uc=(4.0, 0, -9.0), sh_cast=4.0), hip=(0, -0.05, -0.02), pr=(1.0, 0, -6.0))
        return fighter("slash", (4, 7, 11, 18), base, wound, hit, fol)
    if which == "stab":       # penetrating: the fist lifted high, then driven down and forward onto the target
        wound = dict(R=R((-0.20, -0.14, 1.44), (0, -0.5, 0.85), (0.9, 0.1, 0.1)),
                     trunk=dict(sp=(-3.0, 0, -2.0), ch=(-4.0, 0, -4.0), uc=(-5.0, 0, -5.0), sh_cast=-3.0), hip=(0, 0.04, 0.03))
        hit = dict(R=R((-0.14, -0.44, 1.14), (0, -1, 0.1), (0.9, 0.1, 0.0)),
                   trunk=dict(sp=(3.0, 0, 2.0), ch=(4.0, 0, 5.0), uc=(5.0, 0, 7.0), sh_cast=6.0, nod=-12.0), hip=(0, -0.16, -0.07), pr=(3.0, 0, 4.0))
        fol = dict(R=R((-0.15, -0.40, 1.16), (0, -1, 0.1), (0.9, 0.1, 0.0)),
                   trunk=dict(sp=(2.0, 0, 1.0), ch=(3.0, 0, 3.0), uc=(3.0, 0, 4.0), sh_cast=4.0, nod=-8.0), hip=(0, -0.10, -0.04), pr=(2.0, 0, 2.0))
        return fighter("stab", (9, 13, 17, 28), base, wound, hit, fol)
    wound = dict(R=R((-0.26, -0.06, 1.42), (0, -0.5, 0.85), (0.9, 0.1, 0.1)),    # throw
                 trunk=dict(sp=(-2.0, 0, -3.0), ch=(-3.0, 0, -6.0), uc=(-4.0, 0, -8.0), sh_cast=-5.0))
    hit = dict(R=R((-0.14, -0.44, 1.30), (0, -1, 0.1), (0.9, 0.1, 0.0)),
               trunk=dict(sp=(2.0, 0, 3.0), ch=(3.0, 0, 7.0), uc=(5.0, 0, 9.0), sh_cast=6.0), hip=(0, -0.05, -0.02))
    fol = dict(R=R((-0.15, -0.40, 1.24), (0, -1, 0.0), (0.9, 0.1, 0.0)),
               trunk=dict(sp=(1.0, 0, 2.0), ch=(2.0, 0, 4.0), uc=(3.0, 0, 5.0), sh_cast=3.0), hip=(0, -0.03, -0.01))
    return fighter("throw", (7, 10, 14, 22), base, wound, hit, fol)


BUILDERS = dict(slash=lambda sx: thief_take(sx, "slash"), stab=lambda sx: thief_take(sx, "stab"), throw=lambda sx: thief_take(sx, "throw"), front=front, palm=palm, heavy=heavy, down=down, flick=lambda sx: palm(sx, 0.45, (4, 7, 10, 16), "flick"))


def build(name, sx):
    SX[0] = sx
    return BUILDERS[name](sx)


BASES = {}                          # (sex, gesture) -> per-frame bone bases, kept for the video
PRE, HOLD = 8, 8
VIEWS = [("frente", -8), ("tres_cuartos", -45), ("perfil", -90)]
OUT = os.path.join(rp.ANIM, "gestos")


def video(rig, name, sx, label, first=1, last=None):
    """Frames f0001..: the stand, the gesture, the stand; three views in a row, on the base body (Workbench)."""
    tiles = os.path.join(OUT, "_video_%s_%s" % (name, sx))
    os.makedirs(tiles, exist_ok=True)
    b = BASES[(sx, name)]
    seq = [(rp.R["basis"], "de pie")] * PRE + [(x, "%d" % (i + 1)) for i, x in enumerate(b)] + [(rp.R["basis"], "de pie")] * HOLD
    keep = ("pelo", "hair", "cabel", "ceja", "ojo", "eye", "pesta", "prop")
    body = rp.CTX.get("body")
    hidden = [o for o in bpy.data.objects if o.type == "MESH" and o is not body and not o.hide_render
              and not any(k in o.name.lower() for k in keep) and o.name != "humano_" + sx]
    for o in hidden:
        o.hide_render = True
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light, sc.display.shading.color_type = "STUDIO", "MATERIAL"
    last = last or len(seq)
    ad = rig.animation_data
    act = ad.action if ad else None
    if ad:
        ad.action = None            # a keyed action would override the bases set per frame
    for n, (bs, lab) in enumerate(seq, 1):
        if n < first or n > last:
            continue
        w.set_bases(rig, bs)
        row = []
        for vl, rz in VIEWS:
            path = os.path.join(tiles, "t_%s.png" % vl)
            sn.tile_at(rig, rz, "%s, %s" % (label, lab), path, sn.V(0, 0, 0.88), 1.95)
            row.append(path)
        rp.pg.stitch([row], os.path.join(tiles, "f%04d.png" % n))
    for o in hidden:
        o.hide_render = False
    if ad:
        ad.action = act
    return tiles, len(seq)


def sheet(rig, name, sx, frames, path):
    """Contact sheet of take frames (1-based take frames, the stand before and after are not drawn): one row per
    frame, three views, stitched into `path`. Renders only those frames (about 0.15 s each)."""
    rows = []
    for f in frames:
        n = PRE + f
        video(rig, name, sx, name, first=n, last=n)
        rows.append([os.path.join(OUT, "_video_%s_%s" % (name, sx), "f%04d.png" % n)])
    rp.pg.stitch(rows, path)
    return path


def bake(rig, name, sx, K, an):
    """Key the whole take as an action on the rig (frames 1..N) so it can be played and looked at."""
    N = GESTURES[name]["N"]
    bases, worst = rp.build(rig, K.at, N, an, name)
    BASES[(sx, name)] = bases
    kind = "Atk" if name in ("slash", "stab", "throw") else "Cast"     # melee and throwing takes vs spell casts
    act = sn.key_clip(rig, bases, "AN_humano_%s_%s_%s" % (sx, kind, name.capitalize()), loop=False)
    bpy.context.scene.frame_start, bpy.context.scene.frame_end = 1, N
    bpy.context.scene.render.fps = FPS
    return act, worst


def pose(rig, K, an, f):
    """Pose frame f (for looking at it); returns (arm miss, leg miss) in m."""
    return rp.pose_d(rig, K.at(f), an)
