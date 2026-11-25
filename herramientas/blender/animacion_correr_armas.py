"""Run, series 2: one arm layer per weapon grip, blended in Unity with an arm + finger mask over any class run style
of series 1 (author 2026-11-23: two layers, the class style below, the weapon grip above).

The body and legs are the run of animacion_correr.py (imported as rr, left untouched; its numbers per sex and style).
Only the arms change, and they hang from the upper chest, so the layer fits any style below it:
  - the weapon is posed in the UpperChest frame (both hands of a two-handed grip stay on it whatever the trunk does);
  - each hand is placed on the weapon by its measured grip: the axis and centre of the hole of the closed fist
    (curl fitted to the handle's radius) or of the hooked fingers on a bow string;
  - arms by the two-bone IK with elbow pole and swivel kept in the human wrist range (animacion_sentarse);
  - weight: the weapon trails the chest's bounce through a damped spring (a heavy blade pivots on the shoulder);
  - clearance: the weapon is moved, as a whole for the cycle, until weapon and arms stay out of body and armour.

  blender -b --factory-startup --python animacion_correr_armas.py -- m|f arco|pesada [estilo] [video] [cerca] [export]
  blender -b --factory-startup --python animacion_correr_armas.py -- grilla arco|pesada   (male over female video)
Writes salida/Animaciones/correr_<m|f>[_<estilo>]_<grip>/ (ignored by git); encode videos with animacion_encode.py.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import bmesh  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import animacion_correr as rr  # noqa: E402
import animacion_sentarse as sn  # noqa: E402

w = rr.w
ap, pg, fl = w.ap, w.pg, w.fl
ANIM = rr.ANIM
SIDE = dict(L="Left", R="Right")

RELAX = dict(w.FINGER_CURL)
FIST = dict(Thumb=(30, 38, 30), Index=(78, 92, 55), Middle=(82, 95, 58), Ring=(84, 95, 58), Little=(86, 95, 55))
HOOK = dict(Thumb=(20, 30, 24), Index=(10, 78, 40), Middle=(10, 80, 42), Ring=(14, 80, 42), Little=(60, 80, 50))
GRIP_GAP = 0.0015       # m between the handle and the closed fingers
DIAG = float(os.environ.get("GRIP_DIAG", 20.0))   # deg the handle crosses the palm off the knuckle line
WEAPON_GAP = 0.003      # m kept between the weapon and body or armour
ARM_GAP = 0.003         # m kept between forearm / hand and the trunk or its armour
WRIST_REACH = 0.93     # share of the arm length a wrist target may ask (sn.REACH_SOFT eases past 0.97)
DRAW_REACH = 0.78      # (0.86: the draw hand still fell 31 mm short every frame, the hook's fingers point
# back at the archer, so the wrist sits short of the string) share of shoulder-to-hook length the nock may ask of the draw arm at the stand
OFFSET_MAX = 0.06       # m the clearance may move the weapon from its planned place (it ran 23 cm forward)
NEAR = 0.035            # m: a surface farther than this from a point does not decide inside / outside

# Weapon proxies, sizes from WeaponModel.Families.cs / Weapon.cs (greatsword blade 1.1-1.4 m, grip r 15 mm;
# bow 1.0-1.8 m, depth = Curve x Length x 0.55, grip 0.10-0.16 m). Weapon frame: +Y up the weapon (guard or
# riser centre at 0), the bow's string on +X (archer's side, the arrow flies to -X).
SWORD = dict(blade=1.15, width=0.065, thick=0.009, tip=0.16, guard=0.30, grip=0.30, grip_r=0.015, pommel=0.03)
BOW = dict(length=1.40, depth=0.123, grip=0.13, grip_r=0.017, limb_r=(0.014, 0.007), arrow=0.75, rest=0.05)

# Grips. Directions are in the standing pose's world (faces -Y, +X is the character's left, +Z up).
#   pesada: the right hand on the grip under the guard, in front of the right shoulder; the blade's flat rests on
#     the shoulder piece, the tip up and back. One hand: the left arm runs free with the class style (Unity: this
#     layer's mask is the right arm only). Two hands in front of the chest put the left elbow in the breastplate
#     and the hand 4-22 cm off the grip (first tries). Heavy: the blade pivots on the shoulder and the hand trails
#     the bounce (soft spring, large gain), right shoulder lifted to cradle it.
#   arco: low ready, arrow nocked: bow in the left hand in front of the belly, canted, the arrow pointing down
#     and ahead; the right hand hooks the string at the nock. Steady: stiff spring, small gain.
GRIPS = dict(
    pesada=dict(
        main="R", weapon="sword", hands=dict(R=("fist", -0.075)),   # at -0.055 the thumb crossed the guard: blade
        # through the thumb 35 mm (female, frames 1 and 14)
        poles=dict(R=(-0.3, -0.4, -1.0)),
        spring=(2.4, 0.35, 0.30), shrug=dict(R=5.0, L=0.0),
        # grip centre from the right shoulder joint (m): at shoulder height just in front of it, forearm near
        # upright, the blade lying back over the shoulder piece. Lower and farther out (-0.24 ahead, -0.22 down)
        # the blade stood upright in front of the face like a candle, not "on the shoulder"
        m=dict(hand=(0.0, -0.15, 0.0), cx=1.0),
        f=dict(hand=(0.0, -0.14, 0.0), cx=1.08, grip_y=-0.065),   # cx 1.0: blade 9 mm into the high collar   # -0.075: guard and grip into the breastplate
        ACTION="Heavy"),
    arco=dict(
        main="L", weapon="bow", hands=dict(L=("fist", 0.0), R=("hook", BOW["rest"])),
        poles=dict(L=(1.0, 0.1, -0.6), R=(-1.0, 0.6, -0.6)),
        spring=(4.5, 0.6, 0.12), shrug=dict(R=0.0, L=0.0),
        # bow grip from the hips (m). First try (at (0.11, -0.40, 0.08), cant 45, arrow 29 deg down) held it low
        # across the belly, the bow arm 50 mm into the breastplate
        # (male at (0.16, -0.36): the draw forearm crossed the belly, 45-54 mm into the faulds)
        m=dict(arrow=(0.12, -0.92, -0.37), cant=12.0, at=(0.21, -0.43, 0.15)),
        f=dict(arrow=(0.10, -0.93, -0.35), cant=10.0, at=(0.14, -0.33, 0.16)),
        ACTION="Bow"),
)
CTX = {}


# ------------------------------------------------------------------ weapon proxies

def _mat(name, rgb, metal=0.0, rough=0.5):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    return m


def _obj(name, bm, mat):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def _tube(path, radii, sides=12):
    """Tube through points `path` (Vectors) with radius per point; ends closed."""
    bm = bmesh.new()
    rings = []
    for i, (p, r) in enumerate(zip(path, radii)):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        a = t.orthogonal().normalized()
        b = t.cross(a)
        rings.append([bm.verts.new(p + r * (math.cos(k * 2 * math.pi / sides) * a + math.sin(k * 2 * math.pi / sides) * b))
                      for k in range(sides)])
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def _box(c, size, segs=(1, 1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts)
    return bm


def make_sword():
    s = SWORD
    metal, leather, trim = _mat("hoja", (0.62, 0.64, 0.68), 1.0, 0.3), _mat("cuero", (0.25, 0.13, 0.06)), \
        _mat("guarnicion", (0.75, 0.55, 0.2), 1.0, 0.35)
    bm = bmesh.new()      # blade: diamond section, a ring every 3 cm, tapering to the point over `tip`
    rings = []
    n = int(s["blade"] / 0.03)
    for i in range(n + 1):
        y = 0.015 + (s["blade"] - 0.015) * i / n
        k = min(1.0, (s["blade"] - y) / s["tip"])
        hw, ht = max(0.002, s["width"] / 2 * k), max(0.001, s["thick"] / 2 * (0.4 + 0.6 * k))
        rings.append([bm.verts.new((x, y, z)) for x, z in ((hw, 0), (0, ht), (-hw, 0), (0, -ht))])
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(4):
            bm.faces.new((r0[k], r1[k], r1[(k + 1) % 4], r0[(k + 1) % 4]))
    bm.faces.new(rings[0])
    bm.faces.new(rings[-1][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    parts = [_obj("espadon_hoja", bm, metal),
             _obj("espadon_guarda", _box((0, 0, 0), (s["guard"], 0.03, 0.035)), trim),
             _obj("espadon_mango", _tube([Vector((0, -s["grip"] * i / 10, 0)) for i in range(11)],
                                         [s["grip_r"]] * 11), leather)]
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=s["pommel"])
    bmesh.ops.translate(bm, vec=(0, -s["grip"] - s["pommel"] * 0.7, 0), verts=bm.verts)
    parts.append(_obj("espadon_pomo", bm, trim))
    return parts


def make_bow():
    b = BOW
    wood, leather, cord = (_mat("madera", (0.35, 0.2, 0.09)), _mat("cuero_arco", (0.15, 0.08, 0.04)),
                           _mat("cuerda", (0.85, 0.82, 0.7)))
    half, g = b["length"] / 2, b["grip"]
    parts = []
    for sg in (1, -1):
        path = [Vector((b["depth"] * s ** 1.6, sg * (g / 2 + s * (half - g / 2)), 0)) for s in (i / 14 for i in range(15))]
        rad = [b["limb_r"][0] + (b["limb_r"][1] - b["limb_r"][0]) * i / 14 for i in range(15)]
        parts.append(_obj("arco_pala", _tube(path, rad, 10), wood))
    parts.append(_obj("arco_empunadura", _tube([Vector((0, -g / 2 + g * i / 8, 0)) for i in range(9)],
                                              [b["grip_r"]] * 9), leather))
    tips = [Vector((b["depth"], sg * half, 0)) for sg in (1, -1)]
    parts.append(_obj("arco_cuerda", _tube([tips[0].lerp(tips[1], i / 20) for i in range(21)], [0.0018] * 21, 6), cord))
    return parts


def make_arrow(side):
    """Arrow on the string at the nock, resting on the riser's `side` (+1 / -1 along the bow's Z)."""
    b = BOW
    y, z0 = b["rest"], side * (b["grip_r"] + 0.005)
    nock = Vector((b["depth"], y, 0))
    rest = Vector((0.0, y, z0))
    d = (rest - nock).normalized()
    shaft = [nock + d * (b["arrow"] * i / 20) for i in range(21)]
    feather = _mat("pluma_f", (0.75, 0.15, 0.1))
    parts = [_obj("flecha_asta", _tube(shaft, [0.004] * 21, 6), _mat("asta", (0.55, 0.4, 0.22)))]
    head = shaft[-1]
    parts.append(_obj("flecha_punta", _tube([head, head + d * 0.05], [0.009, 0.0005], 4),
                      _mat("punta_f", (0.6, 0.6, 0.62), 1, 0.3)))
    for k in range(3):
        a = d.orthogonal().normalized()
        a = Matrix.Rotation(k * 2 * math.pi / 3, 3, d) @ a
        p0 = nock + d * 0.03
        bm = bmesh.new()
        vs = [bm.verts.new(v) for v in (p0, p0 + d * 0.1, p0 + d * 0.09 + a * 0.016, p0 + d * 0.02 + a * 0.016)]
        bm.faces.new(vs)
        parts.append(_obj("flecha_pluma", bm, feather))
    return parts


def weapon_points(parts, holds, keep_off=0.07):
    """Weapon vertices in the weapon frame (the parts are built at the weapon origin), less those within keep_off of
    a hand's hold (the handle in the fist and the nocked string touch the fingers on purpose)."""
    return [(v.co.copy(), o.name) for o in parts for v in o.data.vertices
            if all((v.co - h).length > keep_off for h in holds)]


# ------------------------------------------------------------------ hands: measured grips

def curl_hand(rig, sd, curl, thumb_in=40.0, close=0.85):
    """w.relax_hands for one side, from the rest T-pose, with a curl table (deg per joint)."""
    P = rig.pose.bones
    sgn = 1.0 if sd == "Left" else -1.0
    n = Vector((0, 0, -1))
    mid = (P[sd + "MiddleDistal"].head - P[sd + "MiddleProximal"].head).normalized()
    for fg in ("Index", "Ring", "Little"):
        b = P[sd + fg + "Proximal"]
        d = (P[sd + fg + "Distal"].head - b.head).normalized()
        w.about(b, b.head.copy(), Matrix.Rotation(math.atan2(d.cross(mid).dot(n), d.dot(mid)) * close, 3, n))
    th = P[sd + "ThumbProximal"]
    w.about(th, th.head.copy(), Matrix.Rotation(math.radians(thumb_in) * -sgn, 3, n))
    for fg, angs in curl.items():
        b = [P[sd + fg + j] for j in w.JOINTS]
        axis = (b[2].head - b[0].head).normalized().cross(n).normalized()
        for pb, a in zip(b, angs):
            w.about(pb, pb.head.copy(), Matrix.Rotation(math.radians(a), 3, axis))


FINGER_BONES = [f + j for f in RELAX for j in w.JOINTS]


def _hand_local(rig, body, sd):
    """Hand skin vertices in the hand bone's frame, and that frame."""
    M = rig.pose.bones[sd + "Hand"].matrix.copy()
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    Mi = M.inverted()
    pts = np.array([tuple(Mi @ (body.matrix_world @ me.vertices[i].co)) for i in CTX["hverts"][sd]])
    ev.to_mesh_clear()
    return pts, M


def _hand_tree(body, sd, thumb=True):
    """BVH of the hand's own faces (every vertex on the hand or fingers), posed, in the world; without the thumb's
    faces if asked (a sword's thumb closes over the fingers, outside the handle)."""
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    own = set(CTX["hverts"][sd]) - (set() if thumb else CTX["thumb"][sd])
    tr = BVHTree.FromPolygons([body.matrix_world @ x.co for x in me.vertices],
                              [f.vertices[:] for f in me.polygons if all(i in own for i in f.vertices)])
    ev.to_mesh_clear()
    return tr


def fist_hole(rig, body, sd, radius):
    """Where a handle of `radius` sits in the curled hand, in the hand bone's frame: axis (little -> index
    knuckle), palm normal, centre and the free radius there (m). The centre lies on the line `radius` + GRIP_GAP
    off the palm's skin, across the knuckle span, where the hand's surface is farthest (the fingers' side).
    Measured on the surface, not on vertices: the hand has few, and its palm skin is 28 mm under the bone."""
    P = rig.pose.bones
    M = P[sd + "Hand"].matrix.copy()
    tr = _hand_tree(body, sd, thumb=False)
    a = (P[sd + "IndexProximal"].head - P[sd + "LittleProximal"].head).normalized()
    u = Vector((0, 0, -1))                              # palm normal at rest (calibrated in the T-pose)
    u = (u - a * u.dot(a)).normalized()
    # the handle crosses the palm diagonally, the little finger's end toward the heel of the hand
    fd0 = (P[sd + "MiddleProximal"].head - P[sd + "Hand"].head).normalized()
    a = Matrix.Rotation(math.radians(DIAG), 3, u) @ a
    if a.dot(fd0) < 0:
        a = Matrix.Rotation(math.radians(-2 * DIAG), 3, u) @ a
    fd = P[sd + "MiddleProximal"].head - P[sd + "Hand"].head
    v = (fd - a * fd.dot(a) - u * fd.dot(u)).normalized()               # toward the fingers
    palm = P[sd + "Hand"].head * 0.45 + P[sd + "MiddleProximal"].head * 0.55
    lo, hi = sorted(((P[sd + n + "Proximal"].head - palm).dot(a) for n in ("Index", "Little")))
    hit = tr.ray_cast(palm, u, 0.06)
    skin = hit[3] if hit[0] is not None else 0.028
    span = [palm + a * (lo + 0.006 + (hi - lo - 0.012) * i / 4) for i in range(5)]
    s_ = skin + radius + GRIP_GAP
    rows = []
    knuckle = (P[sd + "MiddleProximal"].head - palm).dot(v)
    for t_ in np.arange(-0.015, knuckle + 0.004, 0.001):     # under the palm, up to the knuckle crease
        off = u * s_ + v * t_
        near = [tr.find_nearest(p + off) for p in span]
        if any((p + off - n[0]).dot(n[1]) < 0 for p, n in zip(span, near)):
            continue                                   # inside a finger
        rows.append((min(n[3] for n in near), t_))
    if not rows:
        return None
    top = max(r for r, _ in rows)
    plateau = [t_ for r, t_ in rows if r >= top - 0.0005]
    t_ = sum(plateau) / len(plateau)
    Mi = M.inverted()
    CTX["palm_c"] = Mi @ palm
    c = palm + u * s_ + v * t_ + a * (lo + hi) / 2
    return (Mi.to_3x3() @ a).normalized(), (Mi.to_3x3() @ u).normalized(), Mi @ c, top


def hook_point(rig, body, sd):
    """String hooked in the middle finger's last joint: axis (little -> index knuckle), centre in the joint's crook
    (bisector of the bend, finger half thickness + string radius), in the hand bone's frame."""
    P = rig.pose.bones
    pts, M = _hand_local(rig, body, sd)
    Mi = M.inverted()
    a = (Mi @ P[sd + "IndexProximal"].head - Mi @ P[sd + "LittleProximal"].head).normalized()
    j = Mi @ P[sd + "MiddleDistal"].head
    di = (j - Mi @ P[sd + "MiddleIntermediate"].head).normalized()
    dd = (Mi @ P[sd + "MiddleDistal"].tail - j).normalized()
    bis = (dd - di).normalized()
    near = pts[np.linalg.norm(pts - np.array(j), axis=1) < 0.012]
    half = float(((near - np.array(j)) @ np.array(bis)).max())
    u = Mi.to_3x3() @ Vector((0, 0, -1))
    u = (u - a * u.dot(a)).normalized()
    # the arrow goes between index and middle: centre shifted half a finger toward the index
    shift = 0.5 * (Mi @ P[sd + "IndexProximal"].head - Mi @ P[sd + "MiddleProximal"].head).dot(a)
    return a, u, j + bis * (half + 0.002) + a * shift, half


def calibrate_hand(rig, body, sd, kind, radius):
    """Finger bases for the grip (fist curl fitted so the hole matches the handle radius) and the grip frame in the
    hand bone's space (origin at the hole, Y along the handle toward the index, X the palm normal)."""
    def at(k):
        pg.reset_pose(rig)
        tab = {f: tuple(r0 + (r1 - r0) * k for r0, r1 in zip(RELAX[f], (FIST if kind == "fist" else HOOK)[f]))
               for f in RELAX}
        curl_hand(rig, sd, tab, thumb_in=18 + 26 * k if kind == "fist" else 20)
        bpy.context.view_layer.update()
        return fist_hole(rig, body, sd, radius) if kind == "fist" else hook_point(rig, body, sd)
    if kind == "fist":
        lo, hi = 0.2, 1.0
        for _ in range(10):         # hole shrinks as the curl grows: largest curl that still fits the handle
            k = (lo + hi) / 2
            h = at(k)
            print("  %s fist curl %.2f: hole %s" % (sd, k, "none" if h is None else "%.1f mm at %.1f mm off the palm" % (
                h[3] * 1000, (h[2] - CTX["palm_c"]).length * 1000)))
            lo, hi = (k, hi) if h is not None and h[3] > radius + GRIP_GAP - 0.0005 else (lo, k)
        k = lo
    else:
        k = 1.0
    a, u, c, r = at(k)
    kt = 1.0
    if kind == "fist":              # the thumb closes over the fingers: as far as it stays off the handle
        M = rig.pose.bones[sd + "Hand"].matrix
        A_, C_ = M.to_3x3() @ a, M @ c
        th = [rig.pose.bones[sd + "Thumb" + j] for j in w.JOINTS]
        base = [b.matrix_basis.copy() for b in th]
        for kt in (1.0, 0.8, 0.6, 0.4, 0.2, 0.0):
            for b, m in zip(th, base):
                b.matrix_basis = m
            bpy.context.view_layer.update()
            axis = (th[2].head - th[0].head).normalized().cross(Vector((0, 0, -1))).normalized()
            for b, ang in zip(th, FIST["Thumb"]):
                w.about(b, b.head.copy(), Matrix.Rotation(-math.radians(ang * (1 - kt) * k), 3, axis))
            ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
            me = ev.to_mesh()
            dmin = min(((body.matrix_world @ me.vertices[i].co - C_) - A_ * (body.matrix_world @ me.vertices[i].co - C_)
                        .dot(A_)).length for i in CTX["thumb_tip"][sd])
            ev.to_mesh_clear()
            if dmin >= radius + GRIP_GAP - 0.001:
                break
        print("  %s thumb: %.0f %% of the fist's curl kept, %.1f mm from the handle axis" % (sd, kt * 100, dmin * 1000))
    fb = {n: rig.pose.bones[sd + n].matrix_basis.copy() for n in FINGER_BONES}
    G = Matrix((u, a, u.cross(a))).transposed().to_4x4()
    G.translation = c
    print("%s hand, %s: curl %.2f of the way to a fist, hole radius %.1f mm (handle %.1f), centre %.1f mm off the "
          "bone" % (sd, kind, k, r * 1000, radius * 1000, c.length * 1000))
    return dict(fingers=fb, G=G, k=k, r=r)


# ------------------------------------------------------------------ the arm layer

def arm_reference(rig):
    """sn.R entries the arm IK reads (rest measures only)."""
    for s, sd, _ in sn.SD:
        rest = {n: rig.pose.bones[sd + n].bone.matrix_local for n in ("UpperArm", "LowerArm", "Hand", "MiddleProximal")}
        S_, E_, W_ = (rest[n].translation for n in ("UpperArm", "LowerArm", "Hand"))
        palm = rest["Hand"].translation * 0.45 + rest["MiddleProximal"].translation * 0.55
        sn.R[sd] = dict(arm_len=(E_ - S_).length + (W_ - E_).length, fa_axis=(W_ - E_).normalized(),
                        hand_rest=rest["Hand"].to_3x3(), palm_off=palm - rest["Hand"].translation,
                        fdir=(rest["MiddleProximal"].translation - rest["Hand"].translation).normalized())


def roll_y(deg):
    return Matrix.Rotation(math.radians(deg), 4, "Y")


def hand_matrix(Wm, gi, s):
    """Hand bone world matrix for weapon matrix Wm and hand s: its grip frame on the handle point, rolled."""
    hp = gi["handles"][s]
    Gw = Matrix.Translation((hp["x"], hp["y"], 0)) @ roll_y(hp["roll"])
    return Wm @ Gw @ gi["cal"][s]["G"].inverted()


def place_hand(rig, sd, Mh, pole):
    Rd = Mh.to_3x3() @ sn.R[sd]["hand_rest"].inverted()
    palm = Mh.translation + Rd @ sn.R[sd]["palm_off"]
    return sn.solve_arm(rig, sd, palm, Rd, pole, soft=True)


def weapon_world(rig, f):
    """Weapon matrix at frame f: its standing placement carried by the upper chest, plus the spring's trail."""
    gi = CTX["grip"]
    C = rig.pose.bones["UpperChest"].matrix
    W0 = Matrix.Translation(gi["offset"]) @ gi["W0"]
    r = gi["trail"][f - 1]
    if gi["weapon"] == "sword":       # pivot on the shoulder: the hands go down by gain x trail
        P = gi["contact"] + gi["offset"]
        v = (W0.translation - P)
        K = v.cross(Vector((0, 0, -1))).normalized()
        th = -gi["spring"][2] * r / v.length
        W0 = Matrix.Translation(P) @ Matrix.Rotation(th, 4, K) @ Matrix.Translation(-P) @ W0
    else:
        W0 = Matrix.Translation((0, 0, gi["spring"][2] * r)) @ W0
    return C @ CTX["C0"].inverted() @ W0


ARM_BONES = ("Shoulder", "UpperArm", "LowerArm", "Hand")
STATS = dict(miss=0.0)


def grip_pose_frame(rig, f, dz):
    """The run's frame (rr.pose_frame), then the arms rebuilt from the rest on the weapon."""
    miss = CTX["run_pose"](rig, f, dz)
    gi = CTX["grip"]
    P = rig.pose.bones
    held = [x for x in sn.SD if x[0] in gi["handles"]]      # a free arm keeps the run's swing
    for s, sd, _ in held:
        for b in ARM_BONES:
            P[sd + b].matrix_basis = Matrix.Identity(4)
        for n, m in gi["cal"][s]["fingers"].items():
            P[sd + n].matrix_basis = m
    bpy.context.view_layer.update()
    for s, sd, sgn in held:
        sh = P[sd + "Shoulder"]
        back = sn.dev(P["UpperChest"]) @ Vector((0, 1, 0))   # pg.pose_arms_down's 5 deg, less the shrug (+ = lifted)
        w.about(sh, sh.head.copy(), Matrix.Rotation(math.radians(sgn * (5.0 - gi["shrug"][s])), 3, back))
        pg.side(rig, sgn, "UpperArm", (0, 1, 0), 78)        # start from arms down (the IK's bend and swing start here)
    Wm = weapon_world(rig, f)
    C3 = sn.dev(P["UpperChest"])
    order = [gi["main"]] + [s for s in gi["handles"] if s != gi["main"]]
    for s in order:
        sd = SIDE[s]
        m = place_hand(rig, sd, hand_matrix(Wm, gi, s), C3 @ Vector(gi["poles"][s]).normalized())
        STATS["miss"] = max(STATS["miss"], m)
    return miss


# ------------------------------------------------------------------ setting the weapon on the body

def stand_weapon(rig, sx, grip):
    """Weapon matrix in the standing pose's world (W0), from the grip's terms and the body's landmarks."""
    g = GRIPS[grip]
    t = g[sx]
    P = rig.pose.bones
    if g["weapon"] == "sword":
        S = P["RightUpperArm"].head.copy()
        H = S + Vector(t["hand"])
        xc, yc = S.x * t["cx"], S.y
        top, top_o = max(((p.z, o.name) for o, p in _shoulder_pts() if abs(p.x - xc) < 0.025 and abs(p.y - yc) < 0.04),
                         default=(S.z + 0.08, "none"))
        Pc = Vector((xc, yc, top + SWORD["thick"] / 2 + WEAPON_GAP))
        D = (Pc - H).normalized()
        G = H - D * t.get("grip_y", g["hands"]["R"][1])                     # the guard, just over the hand
        X = D.cross(Vector((0, 0, 1))).normalized()      # blade width level: the flat lies on the shoulder
        Z = X.cross(D)
        W0 = Matrix((X, D, Z)).transposed().to_4x4()
        W0.translation = G
        print("shoulder top under the blade at z %.3f (%s; shoulder joint %.3f); contact %s, %.2f m up the blade; "
              "blade %.0f deg from vertical" % (top, top_o, S.z, tuple(round(v, 3) for v in Pc), (Pc - G).length,
                                                math.degrees(D.angle(Vector((0, 0, 1))))))
        return W0, Pc
    F = Vector(t["arrow"]).normalized()                  # arrow direction = bow -X
    up = Vector((0, 0, 1))
    Y = (up - F * up.dot(F)).normalized()
    # top of the bow canted a little to the right (-X): at 30-35 deg the upper limb crossed in front of the face
    # seen from the front; canted out to the left, the lower limb hit the right thigh (38 mm)
    Y = Matrix.Rotation(math.radians(-t["cant"]), 3, F) @ Y
    if Y.x > 0:
        Y = Matrix.Rotation(math.radians(2 * t["cant"]), 3, F) @ Y
    X = -F
    Z = X.cross(Y)
    W0 = Matrix((X, Y, Z)).transposed().to_4x4()
    W0.translation = P["Hips"].head + Vector(t["at"])
    # the draw hand must reach the nock with room for the run's chest turn: bow slid toward the right shoulder
    # (male, bow 0.21 m left: the hand fell up to 52 mm short of the string)
    RS = P["RightUpperArm"].head
    nock = W0 @ Vector((BOW["depth"], BOW["rest"], 0))
    reach = DRAW_REACH * (sn.R["Right"]["arm_len"] + 0.10)
    if (nock - RS).length > reach:
        slide = (RS - nock).normalized() * ((nock - RS).length - reach)
        W0.translation += slide
        print("bow slid %s m so the draw hand reaches the nock" % (tuple(round(v, 3) for v in slide),))
    print("nock %.3f m from the right shoulder (reach limit %.3f)" % (((W0 @ Vector((BOW["depth"], BOW["rest"], 0))) - RS)
                                                                      .length, reach))
    return W0, None


def _shoulder_pts():
    """Points of every piece on the right shoulder or upper arm (by each vertex's dominant bone), in the world."""
    out = []
    for o in CTX["solid"]:
        dom = rr._dominant(o)
        pts = _world_pts(o)
        out += [(o, p) for n, p in zip(dom, pts) if n in ("RightShoulder", "RightUpperArm")]
    return out


def _world_pts(o):
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    pts = [o.matrix_world @ v.co for v in me.vertices]
    ev.to_mesh_clear()
    return pts


def _tree(o):
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    pts = [o.matrix_world @ v.co for v in me.vertices]
    tr = BVHTree.FromPolygons(pts, [p.vertices[:] for p in me.polygons])
    ev.to_mesh_clear()
    return tr


def weapon_pen(rig, f, wpts):
    """Deepest weapon point inside body or armour at frame f (m, gap included; 0 = clear), its outward normal and
    the piece. Inside = behind the nearest face within NEAR (closed outward shells)."""
    Wm = weapon_world(rig, f)
    best = (0.0, None, None)
    for o in CTX["solid"]:
        tr = _tree(o)
        for p0, part in wpts:
            p = Wm @ p0
            loc, nrm, fi, dist = tr.find_nearest(p, NEAR)
            if loc is None:
                continue
            d = WEAPON_GAP - (p - loc).dot(nrm)
            if d > best[0]:
                dom = CTX["dom"].setdefault(o.name, rr._dominant(o))
                best = (d, nrm.copy(), "%s (%s) <- %s" % (o.name, dom[o.data.polygons[fi].vertices[0]], part))
    return best


def clear_weapon(rig, bases, wpts, rounds=8):
    """Move the weapon (one offset for the whole cycle, in the standing frame) until the weapon stays WEAPON_GAP
    off body and armour and forearms and hands ARM_GAP off the trunk; then re-plan."""
    gi = CTX["grip"]
    for r in range(rounds + 1):
        worst_w, worst_a, n_w = (0.0, None, None), 0.0, None
        per = []
        for f in range(1, w.CYCLE + 1):
            w.set_bases(rig, bases[f - 1])
            pw = weapon_pen(rig, f, wpts)
            pa = rr.torso_pen(rig, CTX["arm"], CTX["trunk"])
            da = max(pa[sd][0] for sd in pa) - rr.TORSO_GAP + ARM_GAP
            per.append((pw[0] * 1000, max(0.0, pa["Left"][0] - rr.TORSO_GAP + ARM_GAP) * 1000,
                        max(0.0, pa["Right"][0] - rr.TORSO_GAP + ARM_GAP) * 1000, pa["Left"][1], pa["Right"][1]))
            if pw[0] > worst_w[0]:
                worst_w = pw
                C3 = (rig.pose.bones["UpperChest"].matrix @ CTX["C0"].inverted()).to_3x3()
                n_w = C3.inverted() @ pw[1]           # the push back in the standing frame
            worst_a = max(worst_a, da)
        print("clearance round %d: weapon %.1f mm inside (%s), arms %.1f mm inside the trunk; offset %s" % (
            r, worst_w[0] * 1000, worst_w[2], worst_a * 1000, tuple(round(v, 3) for v in gi["offset"])))
        if r == rounds or (worst_w[0] < 1e-3 and worst_a < 1e-3):
            print("  per frame (mm, weapon / left arm / right arm; arm point's distance from the shoulder, m):",
                  " ".join("%d:%.0f/%.0f/%.0f(%.2f,%.2f)" % (i + 1, *x) for i, x in enumerate(per)))
            return bases
        if worst_w[0] >= 1e-3:
            gi["offset"] = gi["offset"] + n_w * (worst_w[0] * 0.8)
        if worst_a >= 1e-3:                            # arms into the trunk: weapon (and hands) forward
            gi["offset"] = gi["offset"] + Vector((0, -1, 0)) * (worst_a * 0.8)
        if gi["offset"].length > OFFSET_MAX:           # a pose that needs more is a wrong pose, not a clearance
            gi["offset"] = gi["offset"].normalized() * OFFSET_MAX
        bases = w.plan_bases(rig)
    return bases


def choose_rolls(rig, bases):
    """Roll of each hand about the handle that keeps the wrist in its human range with the elbow below the
    shoulder, at frame 1 (then fixed for the cycle)."""
    gi = CTX["grip"]
    P = rig.pose.bones
    for s in [gi["main"]] + [x for x in gi["handles"] if x != gi["main"]]:
        sd = SIDE[s]

        def cost(a):
            gi["handles"][s]["roll"] = a
            w.set_bases(rig, bases[0])
            sn.SWIVEL_PREV.clear()
            grip_pose_frame(rig, 1, CTX["dz"][0])
            ang = sn.arm_angles(sd, sn.dev(P[sd + "UpperArm"]), sn.dev(P[sd + "LowerArm"]), sn.dev(P[sd + "Hand"]))
            hp = gi["handles"][s]
            miss = (P[sd + "Hand"].matrix @ gi["cal"][s]["G"]).translation - (
                weapon_world(rig, 1) @ Matrix.Translation((hp["x"], hp["y"], 0))).translation
            up = max(0.0, P[sd + "LowerArm"].head.z - P[sd + "UpperArm"].head.z)
            # the handle's own forearm: a roll that lays the grip along the bracer clipped it 7 mm (male sword)
            pen = weapon_pen(rig, 1, CTX["wpts"])[0]
            # and the elbow against the breastplate: penalising the bracer alone put the elbow 35 mm in (male)
            arm = max(0.0, rr.torso_pen(rig, CTX["arm"], CTX["trunk"])[sd][0] - rr.TORSO_GAP)
            return (sn.wrist_excess(ang) + (miss.length * 1000) ** 2 + (up * 1000) ** 2 * 0.1 + (pen * 1000) ** 2
                    + (arm * 1000) ** 2), ang
        res = sorted((cost(a)[0], a) for a in range(-180, 180, 15))
        best = res[0][1]
        for step in (5, 2):
            best = min((best + d for d in (-2 * step, -step, 0, step, 2 * step)), key=lambda a: cost(a)[0])
        c, ang = cost(best)
        gi["handles"][s]["roll"] = best
        print("%s hand roll on the handle %d deg: cost %.1f, supination %.0f, flexion %.0f, ulnar %.0f deg" % (
            sd, best, c, ang[0], ang[2], ang[3]))
    sn.SWIVEL_PREV.clear()


def reach_fix(rig, bases):
    """Slide the weapon toward the shoulder of any hand whose wrist target lies past WRIST_REACH of its arm (the
    IK eases such a target in and the hand falls short of its hold: the bow's draw hand by 31-52 mm every frame,
    the weapon and shoulder both ride the chest so the gap never closes). True if it moved."""
    gi = CTX["grip"]
    P = rig.pose.bones
    w.set_bases(rig, bases[0])
    grip_pose_frame(rig, 1, CTX["dz"][0])
    moved = False
    for s in gi["handles"]:
        sd = SIDE[s]
        S = P[sd + "UpperArm"].head
        Mh = hand_matrix(weapon_world(rig, 1), gi, s)
        lim = WRIST_REACH * sn.R[sd]["arm_len"]
        d = (Mh.translation - S).length
        print("%s wrist target %.3f m from the shoulder (limit %.3f)" % (sd, d, lim))
        if d > lim:
            C3 = (P["UpperChest"].matrix @ CTX["C0"].inverted()).to_3x3()
            gi["offset"] = gi["offset"] + C3.inverted() @ ((S - Mh.translation).normalized() * (d - lim))
            moved = True
    return moved


def trail(drive, f0, zeta):
    """Periodic steady state of a damped spring hung from the chest: its position against the chest (m) per frame
    for the chest's height `drive` (base excitation, natural frequency f0 Hz)."""
    n = len(drive)
    Z = np.fft.rfft(np.array(drive) - np.mean(drive))
    om = 2 * math.pi * np.fft.rfftfreq(n, 1.0 / w.FPS)
    w0 = 2 * math.pi * f0
    H = om ** 2 / (w0 ** 2 - om ** 2 + 2j * zeta * w0 * om)
    return list(np.fft.irfft(H * Z, n))


# ------------------------------------------------------------------ video

PANELS = [[("3/4", -60), ("perfil", -90)], [("frente", 0), ("3/4 de atrás", -150)]]


VIEW = dict(sword=(1.1, 2.5), bow=(0.95, 2.1))     # (camera height, frame height) per weapon: the blade's tip
# stands ~0.7 m over the shoulder


def video(rig, label, pz, ortho, cycles=3):
    tiles = os.path.join(w.OUT, "_video")
    os.makedirs(tiles, exist_ok=True)
    for n in range(w.CYCLE * cycles):
        bpy.context.scene.frame_set(1 + n % w.CYCLE)
        rows = [[ap.tile(rig, rz, label + ", " + lab, os.path.join(tiles, "t_%d%d.png" % (i, j)), pz, ortho)
                 for j, (lab, rz) in enumerate(row)] for i, row in enumerate(PANELS)]
        pg.stitch(rows, os.path.join(tiles, "f%04d.png" % (n + 1)))
    print("frames in", os.path.abspath(tiles))


def closeups(rig, label):
    """Hands and weapon up close, every other frame, at 3/4 and from the front."""
    d = os.path.join(w.OUT, "_cerca")
    os.makedirs(d, exist_ok=True)
    frames = list(range(1, w.CYCLE + 1, 2))
    for name, rz, pz, ortho in (("agarre_34", -50, 1.2, 0.8), ("agarre_frente", -10, 1.2, 0.8),
                                ("agarre_atras", -160, 1.3, 0.9)):
        paths = []
        for f in frames:
            bpy.context.scene.frame_set(f)
            paths.append(ap.tile(rig, rz, "%d" % f, os.path.join(d, "%s_%02d.png" % (name, f)), pz, ortho))
        pg.stitch([paths[i:i + 5] for i in range(0, len(paths), 5)], os.path.join(d, name + ".png"))
    print("close-ups in", os.path.abspath(d))


def grid(grip, n_frames=120):
    """Male over female, the four views of each (correr_<sx>_<grip>/_video), each looping its own cycle."""
    src = [os.path.join(ANIM, "correr_%s_%s" % (sx, grip), "_video") for sx in ("m", "f")]
    count = [len([x for x in os.listdir(d) if x.startswith("f")]) for d in src]
    out = os.path.join(ANIM, "correr_armas_" + grip)
    os.makedirs(out, exist_ok=True)
    for n in range(n_frames):
        pg.stitch([[os.path.join(d, "f%04d.png" % (1 + n % c))] for d, c in zip(src, count)],
                  os.path.join(out, "f%04d.png" % (n + 1)))
    print("grid frames in", os.path.abspath(out))


# ------------------------------------------------------------------ main

def main(args):
    if "grilla" in args:
        grid(next(a for a in args if a in GRIPS))
        return
    sx = next(a for a in args if a in rr.SEX)
    grip = next(a for a in args if a in GRIPS)
    style = next((a for a in args if a in rr.STYLE), "base")
    g = GRIPS[grip]
    rr.setup(sx, style)
    w.OUT = os.path.join(ANIM, "correr_%s%s_%s" % (sx, "" if style == "base" else "_" + style, grip))
    w.ACTION = "AN_humano_%s_RunArms_%s" % (sx, g["ACTION"])
    w.LABEL = "%s, %s" % (w.LABEL, grip)
    os.makedirs(w.OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, w.KIT + ".blend"))
    ob = bpy.data.objects
    for o in list(ob):
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    assert rig.matrix_world == Matrix.Identity(4)
    skirt = ob[w.SKIRT]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith(w.BOOT))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if w.HEELS:
        fl.TACON_JSON = os.path.join(w.OUT, "tacon_medido.json")
        fl.heel_lift(body, rig)
    meshes = [o for o in ob if o.type == "MESH"]
    CTX.update(hverts=w.hand_verts(body))
    gi_ = {g.index: g.name for g in body.vertex_groups}
    CTX["thumb"] = {sd: {i for i in idx if sum(g.weight for g in body.data.vertices[i].groups
                                                if gi_[g.group].startswith(sd + "Thumb")) > 0.3}
                     for sd, idx in CTX["hverts"].items()}
    CTX["thumb_tip"] = {sd: {i for i in idx if sum(g.weight for g in body.data.vertices[i].groups if gi_[g.group] in (
        sd + "ThumbIntermediate", sd + "ThumbDistal")) > 0.5} for sd, idx in CTX["hverts"].items()}
    CTX["palm_only"] = {sd: np.array([sum(g.weight for g in body.data.vertices[i].groups if gi_[g.group] == sd + "Hand")
                                      > 0.6 for i in idx]) for sd, idx in CTX["hverts"].items()}
    # the body and legs: the run as rr builds it (legs cleared), arms replaced below
    rr.capture(rig, boot)
    rr.balance_ahead()
    w.LEG_CHECK_Z = w.REF["Left"]["hip"].z * 0.5 + 0.2
    legs = [body, boot] + [o for o in ob if o.type == "MESH" and o.name.startswith(w.KNEES)]
    bases = w.clear_legs(rig, legs, w.plan_bases(rig))
    # a free arm keeps the approved run's own clearances (open against the breastplate and the skirt)
    arm, trunk = rr.torso_parts(body, skirt)
    if len(g["hands"]) < 2:
        bases = w.clear_hands(rig, body, skirt, rr.clear_torso(rig, body, skirt, bases))
    CTX["dz"] = w.hip_heights()
    drive = []
    for f in range(1, w.CYCLE + 1):
        w.set_bases(rig, bases[f - 1])
        drive.append(rig.pose.bones["UpperChest"].head.z)
    # standing pose, landmarks, grips
    w.set_bases(rig, w.REF["basis"])
    CTX["C0"] = rig.pose.bones["UpperChest"].matrix.copy()
    CTX["solid"] = [o for o in meshes if o is not skirt]
    CTX.update(arm=arm, trunk=trunk)
    arm_reference(rig)
    radius = SWORD["grip_r"] if g["weapon"] == "sword" else BOW["grip_r"]
    cal = {s: calibrate_hand(rig, body, SIDE[s], kind, radius if kind == "fist" else 0.0018)
           for s, (kind, _) in g["hands"].items()}
    w.set_bases(rig, w.REF["basis"])
    W0, contact = stand_weapon(rig, sx, grip)
    parts = make_sword() if g["weapon"] == "sword" else make_bow()
    f0, zeta, gain = g["spring"]
    tr = trail(drive, f0, zeta)
    print("weapon trail against the chest %.1f..%.1f mm (spring %.1f Hz, damping %.2f, gain %.2f)" % (
        min(tr) * 1000, max(tr) * 1000, f0, zeta, gain))
    CTX["grip"] = gi = dict(
        weapon=g["weapon"], main=g["main"], poles=g["poles"], shrug=g["shrug"], spring=g["spring"], cal=cal,
        # a hooked hand holds the string (bow +X at the depth), a fist the handle's axis; the first try put the
        # draw hand on the riser's axis: both hands together, fingers through the arrow
        handles={s: dict(x=BOW["depth"] if kind == "hook" else 0.0, y=g[sx].get("grip_y", y), roll=0.0)
                 for s, (kind, y) in g["hands"].items()}, W0=W0, contact=contact,
        offset=Vector((0, 0, 0)), trail=tr)
    if g["weapon"] == "bow":          # the arrow on the riser's side toward the archer's left
        side = 1 if (W0.to_3x3() @ Vector((0, 0, 1))).x > 0 else -1
        parts += make_arrow(side)
    holds = [Vector((BOW["depth"] if kind == "hook" else 0.0, g[sx].get("grip_y", y), 0)) for kind, y in g["hands"].values()]
    wpts = CTX["wpts"] = weapon_points(parts, holds)
    CTX["dom"] = {}
    print("weapon: %d parts, %d points checked against body and armour" % (len(parts), len(wpts)))
    CTX["run_pose"] = rr.pose_frame
    w.pose_frame = grip_pose_frame
    sn.TRACKING[0] = True
    choose_rolls(rig, bases)
    if reach_fix(rig, bases):
        choose_rolls(rig, bases)
    bases = w.plan_bases(rig)
    bases = w.plan_bases(rig)          # twice: the elbow tracking closes the loop
    bases = clear_weapon(rig, bases, wpts)
    print("arm IK: largest hand miss %.2f mm" % (STATS["miss"] * 1000))
    # grip check: off hand against its handle point per frame; fingers vs skirt
    off = ([s for s in gi["handles"] if s != gi["main"]] or [None])[0]
    miss = [0.0]
    for f in (range(1, w.CYCLE + 1) if off else ()):
        w.set_bases(rig, bases[f - 1])
        Mh = rig.pose.bones[SIDE[off] + "Hand"].matrix @ cal[off]["G"]
        want = weapon_world(rig, f) @ Matrix.Translation((gi["handles"][off]["x"], gi["handles"][off]["y"], 0))
        miss.append((Mh.translation - want.translation).length * 1000)
    if off:
        print("off hand (%s) off its handle point %.1f..%.1f mm; per frame: %s" % (
        SIDE[off], min(miss), max(miss), " ".join("%d:%.0f" % (i + 1, m) for i, m in enumerate(miss))))
    tree_s = None
    deep = {"Left": 0.0, "Right": 0.0}
    for f in range(1, w.CYCLE + 1):
        w.set_bases(rig, bases[f - 1])
        tree_s = w.skirt_tree(w.skinned_skirt_pts(skirt), skirt)
        p = w.hand_pen(body, tree_s, CTX["hverts"])
        deep = {sd: max(deep[sd], p[sd] - w.HAND_GAP) for sd in deep}
    print("fingers vs skirt (on bones): deepest %.1f mm (L) %.1f mm (R) past the %.0f mm margin" % (
        deep["Left"] * 1000, deep["Right"] * 1000, w.HAND_GAP * 1000))
    act = w.key_action(rig, bases)
    print("action %s frames %s" % (act.name, tuple(act.frame_range)))
    print("loop_check:", w.loop_check.run(object=rig.name, action=act.name, frames=[1, w.CYCLE + 1]))
    # the weapon rides the main hand from here on (as in Unity: a child of the hand bone)
    bpy.context.scene.frame_set(1)
    Wm1 = weapon_world(rig, 1)
    root = bpy.data.objects.new("arma", None)
    bpy.context.scene.collection.objects.link(root)
    root.matrix_world = Wm1
    for o in parts:
        o.parent = root
    root.parent, root.parent_type, root.parent_bone = rig, "BONE", SIDE[gi["main"]] + "Hand"
    bpy.context.view_layer.update()
    root.matrix_world = Wm1
    bpy.context.view_layer.update()
    hb = rig.pose.bones[SIDE[gi["main"]] + "Hand"].matrix
    L = hb.inverted() @ Wm1
    print("weapon in the %s hand bone's frame (Blender axes): position %s mm, rotation %s deg" % (
        SIDE[gi["main"]], tuple(round(v * 1000, 1) for v in L.translation),
        tuple(round(math.degrees(a), 1) for a in L.to_euler())))
    err = 0.0
    for f in range(1, w.CYCLE + 1):
        bpy.context.scene.frame_set(f)
        err = max(err, (root.matrix_world.translation - weapon_world(rig, f).translation).length)
    print("weapon carried by the hand vs planned, largest %.2f mm" % (err * 1000))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(w.OUT, os.path.basename(w.OUT) + ".blend"), copy=True)
    if "cerca" in args:
        closeups(rig, w.LABEL)
    if "video" in args:
        video(rig, w.LABEL, *VIEW[g["weapon"]])
    if "export" in args:
        for o in parts + [root]:
            bpy.data.objects.remove(o)
        w.export_clip(rig)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
