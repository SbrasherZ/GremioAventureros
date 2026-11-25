"""Heavy steel plate armour test on the VRoid male base (run personajes_vroid.py first).

    blender --background --factory-startup --python armadura_pesada.py

Each plate is a low-poly loft fitted to humano_m's rest body: rings across a bone
axis whose radius per sector is the widest skin there plus a margin, then
solidified outward (the rim gets the lighter edge steel). Plates are skinned
rigidly to one bone, or from the nearest skin weights where they span a joint.
Kit meshes (peto, hombreras, brazales, guanteletes, faldar, grebas, escarpes,
yelmo) are exported with the rig to salida/Armaduras/armadura_pesada_m.fbx; the
review sheet goes to docs/galeria/personajes/armadura_pesada_prueba.png and a
poke-through count per pose is printed.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import comun  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid_galeria as vg  # noqa: E402

OUT = os.path.join(DIR, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles")
SHEET = os.path.join(pg.GAL, "armadura_pesada_prueba.png")
NAME = "armadura_pesada_m"

# ------------------------------------------------------------------ tuning
STEEL = ((0.50, 0.52, 0.55), 0.42, 0.85)        # sRGB, roughness, metallic
STEEL_EDGE = ((0.80, 0.82, 0.85), 0.30, 0.85)
THICK = 0.006          # plate thickness (outward from the fitted surface)
LIP = 0.012            # width of the rolled edge band at open ends
LIP_OUT = 0.004        # how far the rolled edge stands out
SMOOTH_ANGLE = 35.0    # degrees; sharper edges stay faceted
POKE_DEPTH = 0.003     # armour vertex this far inside the skin counts as poke-through
RIDGE = 0.010          # breastplate centre ridge height
FRONT = Vector((0, -1, 0))
UP = Vector((0, 0, 1))


# ------------------------------------------------------------------ body sampling

class Body:
    def __init__(self, obj):
        me = obj.data
        mw = obj.matrix_world
        self.co = np.array([tuple(mw @ v.co) for v in me.vertices])
        names = {g.index: g.name for g in obj.vertex_groups}
        self.w = []
        self.dom = []
        for v in me.vertices:
            d = {names[g.group]: g.weight for g in v.groups if g.weight > 0}
            self.w.append(d)
            self.dom.append(max(d, key=d.get) if d else "")
        self.dom = np.array(self.dom)

    def region(self, bones):
        return np.isin(self.dom, list(bones))


def frame(d, ref, wpref):
    d = d.normalized()
    u = (ref - d * ref.dot(d)).normalized()
    w = d.cross(u).normalized()
    if w.dot(wpref) < 0:
        w = -w
    return d, u, w


def fit(body, p):
    """Rings of world points for piece p (see PIECES); returns (rings, edge_band_rows)."""
    a, b = Vector(p["a"]), Vector(p["b"])
    L = (b - a).length
    d, u, w = frame(b - a, p.get("ref", UP), p.get("wpref", FRONT))
    n = p.get("sectors", 12)
    arc = p.get("arc")
    if arc:
        thetas = np.radians(np.linspace(arc[0], arc[1], n))
    else:
        thetas = np.radians(np.arange(n) * 360.0 / n)
    width = (thetas[1] - thetas[0]) if n > 1 else 1.0
    pts = body.co[body.region(p["region"])]
    rel = pts - np.array(a)
    t = rel @ np.array(d) / L
    pu, pw = rel @ np.array(u), rel @ np.array(w)
    rad = np.hypot(pu, pw)
    ang = np.arctan2(pw, pu)
    rmax = p.get("rmax", 1.0)
    st = p["stations"]
    sv = lambda j, th: st[j](math.degrees(th)) if callable(st[j]) else st[j]  # noqa: E731
    marg = p.get("margin", 0.015)
    mv = lambda j, th: marg(j, math.degrees(th)) if callable(marg) else marg  # noqa: E731
    S = np.array([[sv(j, th) for th in thetas] for j in range(len(st))])
    R = np.full(S.shape, np.nan)
    for j in range(len(st)):
        gap = max(abs(S[min(j + 1, len(st) - 1)] - S[j]).max(), abs(S[j] - S[max(j - 1, 0)]).max())
        hw = max(0.6 * gap, 0.012 / L)
        for k, th in enumerate(thetas):
            da = np.abs((ang - th + np.pi) % (2 * np.pi) - np.pi)
            m = (np.abs(t - S[j, k]) <= hw) & (da <= width * 0.75) & (rad <= rmax)
            if m.any():
                R[j, k] = rad[m].max()
    for j in range(len(st)):          # fill empty sectors from neighbours, then from other rings
        row = R[j]
        ok = ~np.isnan(row)
        if ok.any() and not ok.all():
            idx = np.arange(n)
            if arc:
                row[~ok] = np.interp(idx[~ok], idx[ok], row[ok])
            else:
                row[~ok] = np.interp(idx[~ok], idx[ok], row[ok], period=n)
    for j in list(range(1, len(st))) + list(range(len(st) - 2, -1, -1)):
        for k in range(n):
            if np.isnan(R[j, k]):
                R[j, k] = R[j - 1, k] if j > 0 and not np.isnan(R[j - 1, k]) else R[min(j + 1, len(st) - 1), k]
    R = np.nan_to_num(R, nan=p.get("rmin", 0.02))
    R = np.maximum(R, p.get("rmin", 0.0))
    if not arc:                       # never smooth inward
        R = np.maximum(R, 0.25 * np.roll(R, 1, 1) + 0.5 * R + 0.25 * np.roll(R, -1, 1))
    for j in range(len(st)):
        for k, th in enumerate(thetas):
            R[j, k] += mv(j, th)
            ridge = p.get("ridge")
            if ridge:
                R[j, k] += (RIDGE if ridge is True else ridge) * max(0.0, math.cos(th)) ** 6
            for tc, sc, amp, sth, ss in p.get("bumps", ()):
                R[j, k] += amp * math.exp(-((math.degrees(th) - tc) / sth) ** 2 - ((S[j, k] - sc) / ss) ** 2)
    S, R = list(S), list(R)
    bands = []
    lips = p.get("lip", (True, True))
    if lips[1] and not p.get("cap"):
        S.insert(len(S) - 1, S[-1] - LIP / L)
        R.insert(len(R) - 1, R[-1].copy())
        R[-1] = R[-1] + LIP_OUT
        bands.append(len(S) - 2)
    if lips[0]:
        S.insert(1, S[0] + LIP / L)
        R.insert(1, R[0].copy())
        R[0] = R[0] + LIP_OUT
        bands = [x + 1 for x in bands] + [0]
    rings = []
    for s, r in zip(S, R):
        rings.append([a + d * (L * s[k]) + (u * math.cos(th) + w * math.sin(th)) * r[k]
                      for k, th in enumerate(thetas)])
    pole = None
    if p.get("cap"):
        pole = a + d * (L * float(np.mean(S[-1])) + p["cap"])
    return rings, bands, pole, not arc, (a, d)


def loft(bm, rings, bands, pole, closed, axis):
    vs = [[bm.verts.new(c) for c in ring] for ring in rings]
    n = len(rings[0])
    span = n if closed else n - 1
    faces = []
    for j in range(len(rings) - 1):
        for k in range(span):
            k2 = (k + 1) % n
            f = bm.faces.new((vs[j][k], vs[j][k2], vs[j + 1][k2], vs[j + 1][k]))
            f.material_index = 1 if j in bands else 0
            faces.append(f)
    if pole is not None:
        pv = bm.verts.new(pole)
        for k in range(span):
            faces.append(bm.faces.new((vs[-1][k], vs[-1][(k + 1) % n], pv)))
    # outward normals: compare the first quad against the axis
    a, d = axis
    f = faces[0]
    f.normal_update()
    c = f.calc_center_median()
    radial = (c - a) - d * (c - a).dot(d)
    if f.normal.dot(radial) < 0:
        for f in faces:
            f.normal_flip()
    return [v for ring in vs for v in ring] + ([pv] if pole is not None else [])


# ------------------------------------------------------------------ pieces

def pieces(rig, body):
    """Piece specs from the rest skeleton. Sides: s=+1 left (+X), -1 right."""
    H = lambda n: rig.matrix_world @ rig.data.bones[n].head_local  # noqa: E731
    neck_y = H("Neck").y
    P = []

    def add(group, name, weights, **kw):
        P.append(dict(group=group, name=name, weights=weights, **kw))

    torso = dict(ref=FRONT, wpref=Vector((1, 0, 0)))
    ax = lambda z0, z1: dict(a=(0, 0.04, z0), b=(0, 0.04, z1))  # noqa: E731
    # cuirass: breast and back plates as one shell, armholes cut lower at the sides
    z0, z1 = 1.12, 1.47
    top = lambda th: 1.0 - 0.15 * math.sin(math.radians(th)) ** 2  # noqa: E731
    add("peto", "coraza", "transfer", **ax(z0, z1), **torso, sectors=20, margin=0.022, ridge=True,
        region={"Hips", "Spine", "Chest", "UpperChest"},
        stations=[0.0, 0.17, 0.34, 0.5, 0.66, lambda th: 0.82 * top(th), top])
    # gorget, under the cuirass top; lower in front for the chin
    gz0, gz1 = 1.455, 1.565
    add("peto", "gola", "transfer", a=(0, neck_y, gz0), b=(0, neck_y, gz1), **torso, sectors=16,
        margin=0.012, region={"Neck", "UpperChest"},
        stations=[0.0, 0.45, lambda th: 1.0 - 0.3 * max(0, math.cos(math.radians(th)))])
    # fauld: hoop below the waist, flaring down, tucked under the cuirass
    add("faldar", "faja", "transfer", **ax(0.99, 1.15), **torso, sectors=20,
        margin=lambda j, th: 0.034 - 0.006 * j, region={"Hips", "Spine", "UpperLeg"} | {
            "LeftUpperLeg", "RightUpperLeg"}, stations=[0.0, 0.35, 0.7, 1.0], lip=(True, False))

    for s, side in ((1, "Left"), (-1, "Right")):
        out = Vector((s, 0, 0))
        B = lambda n: side + n  # noqa: E731
        ua, la, hand = H(B("UpperArm")), H(B("LowerArm")), H(B("Hand"))
        ul, ll, ft = H(B("UpperLeg")), H(B("LowerLeg")), H(B("Foot"))
        tip = (hand - la).normalized() * 0.17 + hand
        limb = dict(ref=UP, wpref=FRONT)
        leg = dict(ref=FRONT, wpref=out)
        # pauldron: three telescoping lames over the top of the shoulder
        for i, (st, m) in enumerate((([-0.32, -0.2, -0.08, 0.02], 0.022), ([0.0, 0.1, 0.2], 0.031),
                                     ([0.18, 0.28, 0.4], 0.040))):
            add("hombreras", "hombrera%d" % i, "transfer", a=ua, b=la, **limb, arc=(-115, 115),
                sectors=11, margin=m, region={B("Shoulder"), B("UpperArm")}, rmax=0.11, stations=st)
        add("brazales", "brazo", B("UpperArm"), a=ua, b=la, **limb, margin=0.014,
            region={B("UpperArm")}, stations=[0.3, 0.45, 0.6, 0.75, 0.88])
        add("brazales", "codera", "transfer", a=la, b=hand, **limb, arc=(-175, -5), sectors=9,
            margin=lambda j, th: 0.018 + 0.012 * math.sin(math.pi * j / 4),
            region={B("UpperArm"), B("LowerArm")}, stations=[-0.16, -0.08, 0.0, 0.08, 0.16])
        add("brazales", "antebrazo", B("LowerArm"), a=la, b=hand, **limb, margin=0.012,
            region={B("LowerArm")}, stations=[0.12, 0.3, 0.5, 0.7, 0.88])
        fingers = {B(f + j) for f in ("Index", "Middle", "Ring", "Little")
                   for j in ("Proximal", "Intermediate", "Distal")}
        add("guanteletes", "puno", B("Hand"), a=hand, b=tip, **limb,
            margin=lambda j, th: 0.018 + 0.006 * (2 - j), region={B("LowerArm"), B("Hand")},
            stations=[-0.32, -0.12, 0.04], lip=(True, False))
        add("guanteletes", "dorso", B("Hand"), a=hand, b=tip, **limb, margin=0.010,
            region={B("Hand"), B("IndexProximal"), B("MiddleProximal"), B("RingProximal"),
                    B("LittleProximal")}, stations=[0.0, 0.15, 0.3, 0.46], lip=(False, True))
        add("guanteletes", "dedos", "transfer", a=hand, b=tip, **limb, margin=0.007, region=fingers,
            stations=[0.44, 0.6, 0.75, 0.88, 0.97], cap=0.008, lip=(False, False))
        thumb = {B("Thumb" + j) for j in ("Proximal", "Intermediate", "Distal")}
        add("guanteletes", "pulgar", "transfer", a=H(B("ThumbProximal")), b=None, thumb=thumb, **limb,
            sectors=8, margin=0.006, region=thumb, stations=[0.15, 0.4, 0.65, 0.88], cap=0.006,
            lip=(False, False))
        # legs
        add("faldar", "escarcela", "transfer", a=ul, b=ll, **leg, arc=(-40, 220), sectors=14,
            margin=lambda j, th: 0.040 + 0.004 * j, region={"Hips", B("UpperLeg")},
            stations=[-0.02, 0.12, 0.25, 0.37])
        add("grebas", "quijote", B("UpperLeg"), a=ul, b=ll, **leg, sectors=12,
            margin=0.016, region={B("UpperLeg")}, stations=[0.36, 0.5, 0.65, 0.78, 0.86])
        add("grebas", "rodillera", "transfer", a=ll, b=ft, **leg, arc=(-105, 105), sectors=10,
            margin=lambda j, th: 0.018 + 0.012 * math.sin(math.pi * j / 4),
            region={B("UpperLeg"), B("LowerLeg")}, stations=[-0.17, -0.085, 0.0, 0.085, 0.17])
        add("grebas", "greba", B("LowerLeg"), a=ll, b=ft, **leg, sectors=12,
            margin=lambda j, th: 0.016 + 0.008 * (j == 4), region={B("LowerLeg")},
            stations=[0.12, 0.32, 0.52, 0.72, 0.95])
        x = ft.x
        add("escarpes", "escarpe", "transfer", a=(x, 0.115, 0.06), b=(x, -0.14, 0.035), ref=UP,
            wpref=out, arc=(-150, 150), sectors=13, margin=0.012, region={B("Foot"), B("Toes")},
            stations=[-0.06, 0.2, 0.42, 0.62, 0.8, 0.93], cap=0.012, lip=(True, False), floor=0.004)
    # helmet: brow in front, lower over the ears and the nape
    hy = H("Head").y
    lo = lambda th: (1.63 + 0.045 * math.cos(math.radians(th)) - 1.6) / 0.2  # noqa: E731
    add("yelmo", "yelmo", "Head", a=(0, hy, 1.6), b=(0, hy, 1.8), **torso, sectors=16, margin=0.02,
        region={"Head"}, cap=0.022, lip=(True, False),
        stations=[lo] + [(lambda f: lambda th: lo(th) + (0.97 - lo(th)) * f)(f) for f in (0.08, 0.3, 0.55, 0.8)]
        + [0.97])
    return P


def resolve_thumb(body, p):
    """Thumb tip = farthest thumb vertex from its root."""
    pts = body.co[body.region(p["thumb"])]
    a = np.array(p["a"])
    p["b"] = Vector(pts[np.argmax(np.linalg.norm(pts - a, axis=1))])


def nasal(bm, rings, axis):
    """Nose guard: a thin bar down from the helmet brow."""
    c = rings[0][0] + Vector((0, -0.004, -0.032))
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r["verts"]:
        v.co = Vector((v.co.x * 0.022, v.co.y * 0.010, v.co.z * 0.064)) + c
    return r["verts"]


def build(body, rig, specs):
    """One object per kit group, parented to the rig."""
    groups = {}
    for p in specs:
        groups.setdefault(p["group"], []).append(p)
    mats = [steel_mat("acero", STEEL), steel_mat("acero_borde", STEEL_EDGE)]
    objs = []
    for gname, plist in groups.items():
        bm = bmesh.new()
        assign = []          # (verts, weights spec, piece)
        for p in plist:
            if p.get("thumb"):
                resolve_thumb(body, p)
            rings, bands, pole, closed, axis = fit(body, p)
            if p.get("floor") is not None:
                for ring in rings:
                    for c in ring:
                        c.z = max(c.z, p["floor"])
            vs = loft(bm, rings, bands, pole, closed, axis)
            assign.append((vs, p["weights"], p))
            if p["name"] == "yelmo":
                assign.append((nasal(bm, rings, axis), "Head", p))
        bm.verts.index_update()
        index_sets = [([v.index for v in vs], wspec, p) for vs, wspec, p in assign]
        me = bpy.data.meshes.new("%s_%s" % (NAME, gname))
        bm.to_mesh(me)
        bm.free()
        for m in mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(me.name, me)
        bpy.context.scene.collection.objects.link(ob)
        skin(ob, body, index_sets)
        sol = ob.modifiers.new("solid", "SOLIDIFY")
        sol.thickness = THICK
        sol.offset = 1.0
        sol.use_rim = True
        sol.material_offset_rim = 1
        bpy.context.view_layer.objects.active = ob
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier=sol.name)
        mi = np.zeros(len(me.polygons), dtype=np.int32)
        me.polygons.foreach_get("material_index", mi)
        me.polygons.foreach_set("material_index", np.minimum(mi, 1))
        me.shade_smooth()
        me.set_sharp_from_angle(angle=math.radians(SMOOTH_ANGLE))
        ob.parent = rig
        arm = ob.modifiers.new("Armature", "ARMATURE")
        arm.object = rig
        objs.append(ob)
    return objs


def steel_mat(name, spec):
    rgb, rough, metal = spec
    lin = tuple(comun.srgb_to_linear(c) for c in rgb) + (1.0,)
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = lin
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = lin
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    return mat


def skin(ob, body, index_sets):
    """Rigid to one bone, or inverse-distance blend of the 8 nearest skin vertices of the piece's region
    (only the bones in p["allow"] when given)."""
    me = ob.data
    vg = {}

    def group(n):
        if n not in vg:
            vg[n] = ob.vertex_groups.new(name=n)
        return vg[n]

    for idx, wspec, p in index_sets:
        if wspec != "transfer":
            group(wspec).add(idx, 1.0, "REPLACE")
            continue
        sel = np.nonzero(body.region(p["region"]))[0]
        kd = KDTree(len(sel))
        for i, vi in enumerate(sel):
            kd.insert(body.co[vi], i)
        kd.balance()
        for i in idx:
            acc = {}
            for _, j, dist in kd.find_n(me.vertices[i].co, 8):
                f = 1.0 / (dist + 0.005)
                for g, wt in body.w[sel[j]].items():
                    if "allow" in p and g not in p["allow"]:
                        continue
                    acc[g] = acc.get(g, 0.0) + f * wt
            top = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
            tot = sum(wt for _, wt in top)
            for g, wt in top:
                group(g).add([i], wt / tot, "REPLACE")


# ------------------------------------------------------------------ checks and sheet

def poke(body_obj, objs):
    """Armour vertices inside the posed skin, per kit mesh."""
    dg = bpy.context.evaluated_depsgraph_get()
    be = body_obj.evaluated_get(dg)
    bvh = BVHTree.FromObject(be, dg)
    out = {}
    for ob in objs:
        ev = ob.evaluated_get(dg)
        me = ev.to_mesh()
        bad = 0
        for v in me.vertices:
            loc, nrm, _, dist = bvh.find_nearest(v.co, 0.08)
            if loc is not None and (v.co - loc).dot(nrm) < -POKE_DEPTH:
                bad += 1
        out[ob.name.replace(NAME + "_", "")] = (bad, len(me.vertices))
        ev.to_mesh_clear()
    return out


def tile(rig, rz, text, path, pivot_z=0.52 * 1.80, ortho=1.15 * 1.80):
    scene = bpy.context.scene
    pivot = Vector((0, 0, pivot_z))
    rig.rotation_mode = "XYZ"
    rig.rotation_euler = (0, 0, math.radians(rz))
    bpy.context.view_layer.update()
    cam = scene.camera
    cam.data.ortho_scale = ortho
    cam.location = pivot + Vector((0, -20, 0))
    cam.rotation_euler = (math.radians(90), 0, 0)
    scene.render.resolution_x = scene.render.resolution_y = 420
    h = cam.data.ortho_scale
    lbl = pg.label_obj(text)
    lbl.data.size = h * 0.05
    lbl.location = pivot + Vector((0, -5, -h / 2 + h * 0.02))
    lbl.rotation_euler = (math.radians(90), 0, 0)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(lbl)
    rig.rotation_euler = (0, 0, 0)
    return path


def pose_bent(r, k):
    pg.pose_elbow(r, k)
    pg.pose_knee(r, k)


def pose_lunge(r, k):
    pg.pose_arms_down(r, k)
    pg.pose_lunge(r, k)


ROWS = [
    [("frente", pg.pose_arms_down, 0), ("perfil", pg.pose_arms_down, -90),
     ("espalda", pg.pose_arms_down, 180), ("tres cuartos", pg.pose_arms_down, -35)],
    [("codos y rodilla 90", pose_bent, -50), ("zancada", pose_lunge, -90),
     ("brazos arriba", pg.pose_overhead, 0), ("agarre", pg.pose_grip, -40)],
]


def sheet(body_obj, rig, objs):
    os.makedirs(TILES, exist_ok=True)
    rows = []
    for r, row in enumerate(ROWS):
        line = []
        for c, (label, fn, rz) in enumerate(row):
            pg.reset_pose(rig)
            if fn:
                fn(rig, 1.0)
            res = poke(body_obj, objs)
            bad = sum(b for b, _ in res.values())
            print("poke %-20s" % label, bad, {k: b for k, (b, _) in res.items() if b})
            line.append(tile(rig, rz, label, os.path.join(TILES, "t%d%d.png" % (r, c))))
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, SHEET)


# ------------------------------------------------------------------ export

def export(rig, objs, path):
    """Same Unity preset as personajes_vroid.export (rig + armour only, turned to face +Y)."""
    R = Matrix.Rotation(math.pi, 4, "Z")
    for ob in objs:
        ob.data.transform(R, shape_keys=True)
    rig.data.transform(R)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    pg.reset_pose(rig)
    for o in bpy.context.scene.objects:
        o.select_set(o in objs or o == rig)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=False,
        add_leaf_bones=False, use_armature_deform_only=True,
        armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=False, use_custom_props=False, use_metadata=False)


def mesh_stats(o):
    """Shape key names (no basis), world rest range and object scale: what the FBX must bring back."""
    sk = o.data.shape_keys
    ws = np.array([tuple(o.matrix_world @ v.co) for v in o.data.vertices]).reshape(-1, 3)
    return {"keys": sorted(k.name for k in sk.key_blocks if k != sk.reference_key) if sk else [],
            "lo": ws.min(axis=0).tolist(), "hi": ws.max(axis=0).tolist(), "scale": list(o.matrix_world.to_scale())}


def check_stats(want, got, tol=0.001):
    """Book 11: a lost shape key does not warn in Unity (HeavyArmour.SyncShapes copies by name), and the
    reimported mesh must keep its size and z range at scale 1 (not 100) within tol (m)."""
    bad = []
    lost, extra = sorted(set(want["keys"]) - set(got["keys"])), sorted(set(got["keys"]) - set(want["keys"]))
    if lost or extra:
        bad.append("shape keys %d -> %d, lost %s, extra %s" % (len(want["keys"]), len(got["keys"]), lost, extra))
    for i, ax in enumerate("xyz"):
        if abs(want["lo"][i] - got["lo"][i]) > tol or abs(want["hi"][i] - got["hi"][i]) > tol:
            bad.append("%s %.4f..%.4f -> %.4f..%.4f" % (ax, want["lo"][i], want["hi"][i], got["lo"][i], got["hi"][i]))
    if any(abs(s - 1) > 1e-3 for s in got["scale"]):
        bad.append("scale %s" % [round(s, 4) for s in got["scale"]])
    return bad


def selftest():
    a = {"keys": ["Bust_Max", "Sit_L"], "lo": [-0.2, -0.1, 0.9], "hi": [0.2, 0.1, 1.4], "scale": [1, 1, 1]}
    assert check_stats(a, dict(a)) == []
    b = dict(a, keys=["Sit_L"], hi=[0.2, 0.1, 1.4005], scale=[100, 100, 100])
    assert check_stats(a, b) == ["shape keys 2 -> 1, lost ['Bust_Max'], extra []", "scale [100, 100, 100]"], check_stats(a, b)
    assert check_stats(a, dict(a, lo=[-0.2, -0.1, 0.898])) == ["z 0.9000..1.4000 -> 0.8980..1.4000"]


def verify(path, names):
    selftest()
    # the pieces still in memory (as ap.export left them: turned to face +Y, like the FBX) are the reference
    want = {n: mesh_stats(bpy.data.objects[n]) for n in names if n in bpy.data.objects}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    assert len(arms) == 1, arms
    got = sorted(o.name for o in meshes)
    assert got == sorted(names), (got, names)
    tris = 0
    for o in meshes:
        assert any(m.type == "ARMATURE" for m in o.modifiers), o.name
        assert len(o.vertex_groups) > 0, o.name
        n = sum(len(p.vertices) - 2 for p in o.data.polygons)
        tris += n
        zs = [(o.matrix_world @ v.co).z for v in o.data.vertices]
        got = mesh_stats(o)
        print("  %-36s tris %5d  groups %2d  z %.3f..%.3f  keys %d  mats %s" % (
            o.name, n, len(o.vertex_groups), min(zs), max(zs), len(got["keys"]), [m.name for m in o.data.materials]))
        if o.name in want:
            bad = check_stats(want[o.name], got)
            assert not bad, (o.name, bad)
        else:
            print("  %s: not in memory before the export, keys and size not compared" % o.name)
    print("verify OK:", path, "tris", tris)


def main():
    os.makedirs(OUT, exist_ok=True)
    body_obj, rig = vg.open_sex("m")
    body_obj.hide_render = False
    body = Body(body_obj)
    objs = build(body, rig, pieces(rig, body))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, NAME + ".blend"))
    sheet(body_obj, rig, objs)
    names = [o.name for o in objs]
    fbx = os.path.join(OUT, NAME + ".fbx")
    export(rig, objs, fbx)
    verify(fbx, names)


if __name__ == "__main__":
    main()
