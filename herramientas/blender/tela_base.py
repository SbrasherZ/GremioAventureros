"""The base cloth ("tela base", author 2026-11-24): one reference garment on humano_f that every shirt, tunic and light
armour (mage, assassin, sorcerer, archer) is cut from. The fit is solved here once; variants change cuts and numbers.

    blender --background --factory-startup --python tela_base.py [-- nosheet nomeasure save | sheetonly]

Source (author's pick, 2026-11-24): the white long-sleeved blouse with a flared skirt of VRoid's HairSample_Female
(`F00_002_01_Tops_01_CLOTH`, VRoid Hub licence, Juego/Assets/Terceros/LEEME.md). Its mesh is ours; its painted
textures are not (they carry anime shading): the cloth gets our linen.
1. Align: the source rig is ~4 % shorter; every vertex moves with its bones, stretched along each bone to our length.
2. Fit: each vertex keeps its distance over the source skin, now over humano_f's skin (bodice, sleeves, tie). The
   skirt keeps its aligned shape (pushed out of the body) and becomes Unity Cloth (`libre` 0 at the waist -> 1).
3. Cut: each torso section is the body's convex hull plus room (cloth bridges the cleavage) and under the bust the
   cut does not take in faster than `cenido` m/m (a shift dress). This is only the starting pattern.
4. Drape (author, 2026-11-24: rules are "not a dress's real physics"): for the basis and every bust chain key, a
   Blender cloth run settles that cut under gravity on the body with that key as collider, T pose, neck, shoulders
   and sleeves pinned (`SIM`); the last frame is the key. Nipple keys: the same run with the nipple key on, the
   difference kept only around the nipple (`NIP_R`). The other creator keys come by Surface Deform (fp.bind_keys).
Out: salida/Armaduras/tela_base_f.blend (with `save`), docs/galeria/personajes/tela_base_f.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector, noise  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import armadura_peto_placas as pp  # noqa: E402  (AXIS, pbr_mat, world_uv, review_light)
import armadura_pesada as ap  # noqa: E402  (OUT, tile)
import armadura_piernas as al  # noqa: E402  (ARM_BONES, pose_walk)
import armadura_brazos as ab  # noqa: E402  (tree)
import armadura_tela as at  # noqa: E402  (DECOR_BORDE, SHEEN, FREE_ATTR)
import femenina_brazos as fb  # noqa: E402  (pose_guard)
import femenina_peto as fp  # noqa: E402  (BUST_CHAIN, bind_keys, smooth_keys, arms_down, K)
import femenina_venda as fvd  # noqa: E402  (section_map, LIMB)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402  (NIPPLE_KEYS, read_gltf_json)

NAME = "tela_base_f"
RARITY = "Comun"
SRC = os.path.join(DIR, "descargas", "vroid_cc0", "HairSample_Female.vrm")
SRC_MAT = "Tops"
SHEET = os.path.join(pg.GAL, "tela_base_f.png")
TILES = os.path.join(ap.OUT, "_tiles_tela_base")
FRAME = (1.05, 0.95)     # sheet tiles: pivot z, ortho scale (a long tunic needs the whole body)
CHAIN = ("Bust_Small",) + fp.BUST_CHAIN
# HumanBody.ApplyBust / BustBar.Mm: bar -> chain weights (mm between the two keys around it)
BAR = {0: {"Bust_Small": 1.0}, 35: {"Bust_15": 0.44, "Bust_35": 0.56}, 70: {"Bust_55": 0.548, "Bust_75": 0.452},
       100: {"Bust_Max": 1.0}}
CHILD = dict(Hips="Spine", Spine="Chest", Chest="UpperChest", UpperChest="Neck", Neck="Head")
for _s in ("Left", "Right"):
    CHILD.update({_s + "Shoulder": _s + "UpperArm", _s + "UpperArm": _s + "LowerArm", _s + "LowerArm": _s + "Hand",
                  _s + "UpperLeg": _s + "LowerLeg", _s + "LowerLeg": _s + "Foot"})

HIP_RAMP = (0.02, -0.06)   # m from the hip joint: above the first the skirt keeps the skin's weights, under the second the legs'
ST = dict(
    ease=0.003,         # least distance over the skin
    cenido=0.0,         # m/m the cut may take in under the bust (0 = shift dress, straight from the bust)
    folds=0.0008,       # small fold noise on the fitted part
    loose=0.012,        # room of the cut over the body hull (radial; ~7.5 cm of circumference)
    follow=(0.9, 0.8),  # own thigh share of the skirt, front / back (femenina_faldas: Unity Cloth clears the legs)
    centre=0.35,        # rad: around the front and back centre the skirt fades to Hips
    ramp=0.12,          # m under the skirt top over which the waist weights go to Hips and the legs
    subdiv=2,           # subdivision levels of the fitted part (the bust chain needs density)
    skirt_subdiv=1,     # of the skirt (Cloth simulates every vertex)
    colour=(0.86, 0.84, 0.80),
    fabric=dict(src="rough_linen", rep=5.0, nor=1.6, mix=0.5),   # author: the cloth has to read as cloth (0.6 normal: plastic)
    nipple=0.8,         # hidden stat: how much it lets the nipple show (0..1), never shown to the player
)
PUSH_Z = (1.02, 1.04, 1.30, 1.36)   # bust bridge (body hull): on 1.04-1.30, off by the neck
TIE_FACES = 100         # fitted source islands under this many faces (the waist tie, its bow) are left out
# Blender cloth run per bust key (linen-ish; the values femenina_faldas_largas tested, bending up for linen)
# (bending 0.2 + slack 0.08 crumpled the hem like silk; 4 + 0.0 barely moved: the cut was already its equilibrium)
SIM = dict(fps=24, frames=60, quality=8, mass=0.2, tension=15.0, bending=1.0, air=2.0, dist=0.004, body_out=0.004,
           friction=5.0, slack=0.06, taut=0.03)   # slack: rest lengths over the cut's under the bust (falls into
                                                # folds); taut: shorter rest lengths above it (pulls straight:
                                                # with 0 the cut's kink from the sternum to the bridge buckled into a
                                                # V at the top of the cleavage; 0.06 left a line where it met the slack)
PIN_Z = (1.31, 1.37)    # torso pinned (neck and shoulder yoke) from 0 at the first height to 1 at the second
ARMPIT = dict(x=0.09, z=(1.18, 1.36), share=0.5)    # torso cloth by the armhole: weights half from the Bust_Max skin
LOOSE_Z = (1.22, 1.30)  # the cut's room fades out from under the bust top to the yoke (taut from the collarbone to the
                        # bust, as in the photos; 12 mm up to the pinned yoke folded the cloth into a dented smile)
SLACK_Z = (1.14, 1.26)  # the slack fades out from under the bust to its peak (with slack up to the yoke the cloth
                        # sagged between the bust tops in a dented smile)
PIN_ARM = (0.3, 0.6)    # sleeves pinned by the arm share of their weights
NIP_R = (0.02, 0.05)    # m from the moved nipple skin: the nipple run's difference kept fully / faded out
LINING = 0.0005          # m: faces whose centres are this close are the same patch twice (lining)
SPLIT_WELD = 1e-5       # m: VRoid splits vertices at its UV seams; apart, the panels opened in the cloth runs
BACK_WELD = 0.015       # m: the source's back opening is welded within this
SEAM_BLEND = 0.04       # m under the skirt top where it goes from "out of the fall" to "on the fall" (a step at bust 100)
SEAM_GAP = 0.003         # m the skirt top stays under the bodice hem at least
SEAM_DROP_FADE = 0.12    # m down the skirt over which that drop fades out
SEAM_FADE = 0.06        # m under the skirt top over which it comes from the bodice hem's radius to its own
PUSH_TOP_M = (1.45, 1.52)   # humano_m: the hull push reaches the collar base (his upper chest stands out in front of the
                            # collar: up to 1.45 the collar cut 8 mm into it)
SEAM_MAX_M = 1.32       # humano_m: the aligned hem rises to 1.25 at the back centre (with 1.16 x ZK it was left out of
                        # the seam: a fan of long triangles and a hole in the back)
SEAM_MAX = 1.16         # the bodice hem loop is the bodice boundary under this height (sleeves and neck are higher)
SEAM_PIN = (0.01, 0.04)  # m from a sleeve: the bodice pinned fully / not at all in the drape (armhole seam)
MAX_BONES = 4
SLEEVELESS_X = 0.20      # m: past this |x| (T pose) everything is sleeve
ARMHOLE = 0.03          # m from the bodice over which a sleeve's weights come from it
NECK_F, NECK_M = 1.399, 1.495   # Neck head heights of humano_f and humano_m (book §3)
ARM_X_M = 0.18          # humano_m: wider torso
ARM_X = 0.16            # |x| past this in the T pose is arm (fvd.ARM_X)
ROW_DZ = 0.004          # hull sections every 4 mm
NT = 144                # hull angles
SMOOTH = 4              # rounds of max(raw, neighbour mean) on the bridge push
RELAX = 4               # rounds of neighbour averaging where the bridge moved the cloth (the cleavage walls pile up)
RELAX_FROM = 0.002      # m of push
BRIDGE_T = 0.025        # m of push past which a vertex takes its rest angle on the bridge (0.010: a crease where it began)
RIGID_MAX = 1000        # fitted islands smaller than this (waist tie, bow) move rigidly
BRIDGE_SMOOTH = 8       # rounds of neighbour mean on that share


SEX = "f"
ZK = 1.0                # heights of this file are humano_f's; humano_m's are ZK times them (use_male)


def kpose():
    """Height factor the test poses take (femenina_peto.K for humano_f, 1 for humano_m)."""
    return fp.K if SEX == "f" else 1.0


def BAR_POSE():  # noqa: N802
    return 70 if 70 in BAR else max(BAR)


def use_male():
    """humano_m (1.80 m): the same blouse aligned to the male rig (it keeps its height over the skin, so it takes his
    shape); heights scaled by the neck ratio, no bust chain nor nipple keys."""
    global SEX, ZK, CHAIN, BAR, PUSH_Z, PIN_Z, ARMPIT, LOOSE_Z, SLACK_Z, SEAM_MAX, ARM_X
    if SEX == "m":
        return
    SEX, ZK = "m", NECK_M / NECK_F
    CHAIN, BAR = (), {0: {}}
    PUSH_Z, PIN_Z, LOOSE_Z, SLACK_Z = (tuple(z * ZK for z in t) for t in (PUSH_Z, PIN_Z, LOOSE_Z, SLACK_Z))
    PUSH_Z = PUSH_Z[:2] + PUSH_TOP_M
    ARMPIT = dict(ARMPIT, z=tuple(z * ZK for z in ARMPIT["z"]))
    SEAM_MAX = SEAM_MAX_M
    ARM_X = ARM_X_M


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def vnormals(P, T):
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    N = np.zeros_like(P)
    for k in range(3):
        np.add.at(N, T[:, k], n)
    return N / np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]


# ------------------------------------------------------------------ source: import and align

def import_source(rig, back_weld=None):
    """The blouse and the source skin, aligned to humano_f. Returns (garment object with the source groups, aligned
    source skin points and triangles)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=SRC)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == "ARMATURE")
    src = next(o for o in new if o.type == "MESH" and any(m and SRC_MAT in m.name for m in o.data.materials))
    j = pv.read_gltf_json(SRC)
    names = [n.get("name", "") for n in j["nodes"]]
    human = {names[h["node"]]: h["bone"][0].upper() + h["bone"][1:]
             for h in j["extensions"]["VRM"]["humanoid"]["humanBones"]}
    R = Matrix.Rotation(math.pi, 4, "Z")      # VRM 0 faces +Y here; humano_f faces -Y
    sh = {t: np.array(R @ arm.matrix_world @ arm.data.bones[s].head_local) for s, t in human.items()}
    th = {b.name: np.array(rig.matrix_world @ b.head_local) for b in rig.data.bones}

    def target_of(g):
        b = arm.data.bones.get(g)
        while b is not None and b.name not in human:
            b = b.parent
        return human.get(b.name) if b is not None else None

    def bone_map(t, P):
        """P (source, aligned frame) moved with bone t: its head onto ours, stretched along the bone to our length."""
        out = P + (th[t] - sh[t])
        c = CHILD.get(t)
        if c and c in sh and c in th:
            a = sh[c] - sh[t]
            L = np.linalg.norm(a)
            u = np.clip((P - sh[t]) @ (a / L) / L, 0.0, 1.0)
            out += u[:, None] * ((th[c] - th[t]) - a)[None, :]
        return out

    def align(ob, keep):
        me = ob.data
        M = R @ ob.matrix_world
        P = np.array([M @ v.co for v in me.vertices])
        acc, ws = np.zeros_like(P), np.zeros(len(P))
        gt = {g.index: target_of(g.name) for g in ob.vertex_groups}
        W = {}
        for v in me.vertices:
            if not keep[v.index]:
                continue
            for g in v.groups:
                t = gt.get(g.group)
                if t in sh and t in th and g.weight > 0:
                    W.setdefault(t, ([], []))
                    W[t][0].append(v.index)
                    W[t][1].append(g.weight)
        for t, (ix, w) in W.items():
            ix, w = np.array(ix), np.array(w)
            acc[ix] += w[:, None] * bone_map(t, P[ix])
            ws[ix] += w
        ok = ws > 0
        P[ok] = acc[ok] / ws[ok, None]
        return P

    me = src.data
    tops = {i for i, m in enumerate(me.materials) if m and SRC_MAT in m.name}
    skin_i = {i for i, m in enumerate(me.materials) if m and m.name.split(".")[0].endswith("SKIN")}   # ".001" when the scene has it
    used = np.zeros(len(me.vertices), bool)
    for p in me.polygons:
        if p.material_index in tops | skin_i:
            used[list(p.vertices)] = True
    P = align(src, used)
    me.calc_loop_triangles()
    skinT = np.array([t.vertices[:] for t in me.loop_triangles if t.material_index in skin_i])
    # the garment as its own object, in the aligned frame, source groups kept for the subdivision
    g = src.copy()
    g.data = me.copy()
    bpy.context.scene.collection.objects.link(g)
    g.matrix_world = Matrix.Identity(4)
    g.data.vertices.foreach_set("co", P.ravel())
    bm = bmesh.new()
    bm.from_mesh(g.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index not in tops], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    back = [v for v in bm.verts if v.is_boundary and abs(v.co.x) < 0.02 and v.co.y > 0.0 and 0.6 * ZK < v.co.z < 1.40 * ZK]
    n0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=back, dist=BACK_WELD if back_weld is None else back_weld)    # the blouse opens at the back: a dress is closed
    print("costura de la espalda: %d bordes, %d soldados" % (len(back), n0 - len(bm.verts)))
    bm.to_mesh(g.data)
    bm.free()
    if g.data.shape_keys:
        g.shape_key_clear()
    g.modifiers.clear()
    g.parent = None
    for o in new:
        bpy.data.objects.remove(o)
    return g, P, skinT


def split_skirt(g, st):
    """Splits the garment into the fitted part and the skirt (the big island reaching lowest), subdivided."""
    bm = bmesh.new()
    bm.from_mesh(g.data)
    bm.faces.ensure_lookup_table()
    seen, isl = set(), []
    for f in bm.faces:
        if f in seen:
            continue
        stack, c = [f], []
        seen.add(f)
        while stack:
            h = stack.pop()
            c.append(h.index)
            for e in h.edges:
                for k in e.link_faces:
                    if k not in seen:
                        seen.add(k)
                        stack.append(k)
        isl.append(c)
    bm.faces.ensure_lookup_table()
    zmin = [min(v.co.z for i in c for v in bm.faces[i].verts) for c in isl]
    bm.free()
    # st["skirt"] False: a top alone (school vest), every island is the fitted part
    skirt = isl[min((i for i in range(len(isl)) if len(isl[i]) > 100), key=lambda i: zmin[i])] if st.get("skirt", True) else []
    parts = []
    # the waist tie and its bow stay out of the base: they cinch the cloth (a variant detail)
    fit_faces = set().union(*[set(c) for c in isl if c is not skirt and len(c) >= st.get("tie_faces", TIE_FACES)])
    todo = [("fit", fit_faces, st["subdiv"])] + ([("skirt", set(skirt), st["skirt_subdiv"])] if skirt else [])
    for name, faces, lv in todo:
        o = g.copy()
        o.data = g.data.copy()
        bpy.context.scene.collection.objects.link(o)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in faces], context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        if name == "fit":
            # the back yoke comes twice (outer layer and lining on the same spot): they z-fought as a dark patch
            # and the lining faces inward. Of each coincident pair the face looking away from the torso axis stays.
            ax = Vector((pp.AXIS[0], pp.AXIS[1], 0.0))
            bm.faces.ensure_lookup_table()
            C = [f.calc_center_median() for f in bm.faces]
            kd = KDTree(len(C))
            for i, c in enumerate(C):
                kd.insert(c, i)
            kd.balance()
            drop = set()
            for i, c in enumerate(C):
                for _, j, _ in kd.find_range(c, LINING):
                    if j > i and i not in drop and j not in drop:
                        out = lambda k: bm.faces[k].normal.dot((C[k] - ax) * Vector((1, 1, 0)))  # noqa: E731
                        drop.add(j if out(i) >= out(j) else i)
            bmesh.ops.delete(bm, geom=[bm.faces[k] for k in drop], context="FACES_ONLY")
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
            print("forro repetido: %d caras fuera" % len(drop))
            n0 = len(bm.verts)
            # boundary vertices only: the back yoke is two coincident layers, welding all of it collapsed their faces
            bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary], dist=SPLIT_WELD)
            print("costuras de UV de VRoid: %d vertices soldados" % (n0 - len(bm.verts)))
        bm.to_mesh(o.data)
        bm.free()
        if lv:
            m = o.modifiers.new("sub", "SUBSURF")
            m.levels = m.render_levels = lv
            m.boundary_smooth = "PRESERVE_CORNERS"
            dg = bpy.context.evaluated_depsgraph_get()
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
            o.modifiers.clear()
            o.data = me
        parts.append(o)
    bpy.data.objects.remove(g)
    return parts if skirt else parts + [None]


def bodice_hem(fit):
    """Bottom boundary loop of the biggest fitted island (the bodice)."""
    bm = bmesh.new()
    bm.from_mesh(fit.data)
    bm.verts.ensure_lookup_table()
    lab = [-1] * len(bm.verts)
    for v in bm.verts:
        if lab[v.index] >= 0:
            continue
        lab[v.index], stack = v.index, [v]
        while stack:
            u = stack.pop()
            for e in u.link_edges:
                w = e.other_vert(u)
                if lab[w.index] < 0:
                    lab[w.index] = v.index
                    stack.append(w)
    main = max(set(lab), key=lab.count)
    hem = [v.index for v in bm.verts if v.is_boundary and lab[v.index] == main and v.co.z < SEAM_MAX]
    bm.free()
    return hem


def skirt_top(skirt, ktop):
    bm = bmesh.new()
    bm.from_mesh(skirt.data)
    top = [v.index for v in bm.verts if v.is_boundary and v.co.z > ktop - 0.03]
    bm.free()
    return top


def zip_loops(bm, A, B, P):
    """Triangles between two closed loops around the torso axis (vertex indices into bm), walked by angle."""
    ax = np.array(pp.AXIS)
    bm.verts.ensure_lookup_table()
    ang = lambda i: math.atan2(P[i, 0] - ax[0], -(P[i, 1] - ax[1]))  # noqa: E731
    ev = sorted([(ang(i), 0, i) for i in A] + [(ang(i), 1, i) for i in B])
    a = max((e for e in ev if e[1] == 0))[2]
    b = max((e for e in ev if e[1] == 1))[2]
    made = 0
    for _, side, i in ev:
        tri = (a, i, b) if side == 0 else (a, i, b)
        if side == 0:
            vs = (bm.verts[a], bm.verts[i], bm.verts[b])
            a = i
        else:
            vs = (bm.verts[b], bm.verts[i], bm.verts[a])
            b = i
        if len(set(vs)) == 3:
            try:
                bm.faces.new(vs)
                made += 1
            except ValueError:
                pass
    print("costura cuerpo-falda: %d + %d bordes, %d triangulos" % (len(A), len(B), made))


# ------------------------------------------------------------------ variant cuts (tunics, robes: tunica_maga.py)

def long_skirt(skirt, st):
    """Replaces the trimmed skirt with a clean A-line grid from its top ring down to st['hem_z'] (radius grows
    st['flare'] m per m down), open at both sides under st['slit_z'] (a long skirt needs room to walk)."""
    K = np.array([v.co for v in skirt.data.vertices])
    ax = np.array(pp.AXIS)
    T = K[skirt_top(skirt, K[:, 2].max())]
    ta = np.arctan2(T[:, 0] - ax[0], -(T[:, 1] - ax[1]))
    o = np.argsort(ta)
    ta, tr = ta[o], np.linalg.norm(T[o, :2] - ax, axis=1)
    z0 = T[:, 2].max()
    nr = max(2, round((z0 - st["hem_z"]) / st["skirt_dz"]))
    half = st["skirt_cols"] // 2
    bm = bmesh.new()
    seam = []
    # panels between the cuts: the sides (open under slit_z) and, with front_open, the front centre (a robe open
    # from the waist down); each panel's edge columns meet the next panel's and are welded above the opening
    st_ = st.get("slit_t", math.pi / 2)       # slits' angle off the front (Rare dress: forward, the legs show)
    cuts = [(-st_, st["slit_z"]), (st_, st["slit_z"])]
    if st.get("front_open"):
        cuts.insert(1, (0.0, st["front_open"]))
    cuts.append((cuts[0][0] + 2 * math.pi, cuts[0][1]))
    for (t0, z_a), (t1, z_b) in zip(cuts, cuts[1:]):
        n = max(2, round(st["skirt_cols"] * (t1 - t0) / (2 * math.pi)))
        ts = ts0 = np.linspace(t0, t1, n + 1)
        r0 = np.interp(ts, ta, tr, period=2 * math.pi)
        # hem per column: hem_front (a shorter front, the back to the ankle) fades out toward the sides
        hem = st["hem_z"] + (st.get("hem_front", st["hem_z"]) - st["hem_z"]) * np.maximum(0.0, np.cos(ts)) ** 1.5
        if st.get("hem_points"):        # a hem cut in points (Rare dress): (points round, m deep)
            k, dp = st["hem_points"]
            hem = hem - dp * np.abs((ts * k / (2 * math.pi)) % 1.0 * 2 - 1)
        rows = []
        for f in np.linspace(0.0, 1.0, nr + 1):
            z = z0 - f * (z0 - hem)
            if st.get("front_gap") and 0.0 in (t0, t1):
                # an opening that widens down the front (Rare dress, vestido_maga.py): the panel's columns squeeze
                # back from the front edge, so the edge is a clean column (cutting faces left steps along it)
                w0, sp = st["front_gap"]
                a = (z < st["front_open"]) * np.maximum(0.0, w0 + sp * (st["front_open"] - z)) \
                    / (np.interp(0.0, ta, tr) + st["flare"] * (z0 - z))
                a = np.minimum(a, 0.85 * math.pi / 2)     # half width (m) over the front radius, short of the side cut
                ts = t0 + (ts0 - t0) * (a + t0) / t0 if t1 == 0.0 else t1 - (t1 - ts0) * (t1 - a) / t1
                r0 = np.interp(ts, ta, tr, period=2 * math.pi)
            # gored skirt: n panels sewn wider at the hem than at the top give the sim its folds (a smooth cone is
            # already at rest and stays a smooth tube)
            g = st["gore_amp"] * f ** 1.5 * np.cos(st["gores"] * ts)
            r = r0 + st["flare"] * (z0 - z) + g
            rows.append([bm.verts.new((ax[0] + ri * math.sin(t), ax[1] - ri * math.cos(t), zi))
                         for ri, t, zi in zip(r, ts, z)])
            if z[0] > z_a:
                seam.append(rows[-1][0])
            if z[-1] > z_b:
                seam.append(rows[-1][-1])
        for a, b in zip(rows, rows[1:]):
            for j in range(n):
                bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
    bmesh.ops.remove_doubles(bm, verts=seam, dist=1e-5)    # closed above the slits
    bm.to_mesh(skirt.data)
    bm.free()
    print("falda larga: %d filas, %d paneles, ruedo %.2f (frente %.2f), tajos desde %.2f, abierta al frente desde %s"
          % (nr, len(cuts) - 1, st["hem_z"], st.get("hem_front", st["hem_z"]), st["slit_z"], st.get("front_open")))


def sleeveless(fit, share):
    """No sleeves (a tank top): faces whose vertices all weigh more than `share` on the source arm bones go. A plane
    cut would not do: at the shoulder joint's x the bust and the ribs are still there."""
    arm = {g.index for g in fit.vertex_groups if any(k in g.name for k in ("UpperArm", "LowerArm", "Hand"))}
    w = np.array([sum(x.weight for x in v.groups if x.group in arm) for v in fit.data.vertices])
    bm = bmesh.new()
    bm.from_mesh(fit.data)
    # and anything past the shoulder in the T pose: the cuff ruffles weigh on secondary bones and were left floating
    drop = [f for f in bm.faces if all(w[v.index] > share or abs(v.co.x) > SLEEVELESS_X for v in f.verts)]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(fit.data)
    bm.free()
    print("sin mangas: %d caras fuera" % len(drop))


def keyhole(fit, kh):
    """A drop-shaped opening in the front under the collar: faces whose centre is inside it go (kh: z range, half
    width)."""
    bm = bmesh.new()
    bm.from_mesh(fit.data)
    z0, z1 = kh["z"]
    ax = np.array(pp.AXIS)
    drop = []
    for f in bm.faces:
        c = f.calc_center_median()
        u = (c.z - z0) / (z1 - z0)
        if 0 < u < 1 and c.y < ax[1] and abs(c.x) < kh["w"] * math.sin(math.pi * u ** 0.7) ** 0.8:
            drop.append(f)
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(fit.data)
    bm.free()
    print("escote ojo de cerradura: %d caras fuera" % len(drop))


def cut_sleeves(fit, rig, sl):
    """Cuts the fitted sleeves straight across sl['cut'] m past the head of sl['bone'] (LowerArm: the elbow, for bell
    sleeves; UpperArm: a short sleeve) with bisect_plane. Returns per side (cut loop vertex indices of fit, plane point,
    arm axis, side)."""
    bm = bmesh.new()
    bm.from_mesh(fit.data)
    planes = []
    for side in ("Left", "Right"):
        bone = sl.get("bone", "LowerArm")
        a = np.array(rig.matrix_world @ rig.data.bones[side + bone].head_local)
        b = np.array(rig.matrix_world @ rig.data.bones[side + {"LowerArm": "Hand", "UpperArm": "LowerArm"}[bone]].head_local)
        u = (b - a) / np.linalg.norm(b - a)
        E = a + u * sl["cut"]
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=E, plane_no=u,
                               clear_outer=True, dist=1e-5)
        planes.append((E, u, side))
        # the cut lands next to old vertices: near twins on the loop gave the bell zero-length edges (NaN in the sim)
        near = [v for v in bm.verts if abs((np.array(v.co) - E) @ u) < 0.004]
        bmesh.ops.remove_doubles(bm, verts=near, dist=0.002)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.verts.index_update()
    out = []
    for E, u, side in planes:
        loop = [v.index for v in bm.verts if v.is_boundary and abs((np.array(v.co) - E) @ u) < 1e-4]
        out.append((loop, E, u, side))
        print("manga cortada %s: %d vertices en el borde" % (side, len(loop)))
    bm.to_mesh(fit.data)
    bm.free()
    return out


def bell(bm, loop, G0, E, u, sl):
    """A bell sleeve from a cut loop (positions G0) to the cuff sl['length'] m down the forearm axis. The outer side
    (up in the T pose: out with the arms down) flares to sl['r_out']; the inner side, toward the hip with the arms
    down, only sl['r_in'] over the cut. Adds the rows to bm (loop indices are bm's); returns (positions, the loop
    vertex each one comes down from, row fraction 0..1)."""
    up = np.array([0.0, 0.0, 1.0])
    e1 = up - u * (up @ u)
    e1 /= np.linalg.norm(e1)
    e2 = np.cross(u, e1)
    D = G0[loop] - E
    a = np.arctan2(D @ e2, D @ e1)
    o = np.argsort(a)
    loop, D, a = np.array(loop)[o], D[o], a[o]
    perp = D - np.outer(D @ u, u)
    r0 = np.linalg.norm(perp, axis=1)
    dirs = perp / r0[:, None]
    rt = r0 + sl["r_in"] + np.maximum(0.0, sl["r_out"] - r0 - sl["r_in"]) * ((1 + np.cos(a)) / 2) ** sl["outer"]
    # a hanging point (Rare archmage): the underside (a = pi) runs on past the cuff, (m longer, sharpness)
    ext, pw = sl.get("point", (0.0, 1.0))
    length = sl["length"] + ext * ((1 - np.cos(a)) / 2) ** pw
    bm.verts.ensure_lookup_table()
    prev = [bm.verts[int(i)] for i in loop]
    P, par, fr = [], [], []
    for k in range(1, sl["rows"] + 1):
        f = k / sl["rows"]
        s = (D @ u) * (1 - f) + length * f
        r = r0 + (rt - r0) * f ** sl["shape"]
        Q = E + np.outer(s, u) + dirs * r[:, None]
        row = [bm.verts.new(q) for q in Q]
        for j in range(len(row)):
            jj = (j + 1) % len(row)
            bm.faces.new((prev[j], prev[jj], row[jj], row[j]))
        prev = row
        P.append(Q)
        par.append(loop)
        fr.append(np.full(len(Q), f))
    return np.vstack(P), np.concatenate(par), np.concatenate(fr)


def islands(n, E):
    """Island label of each of n vertices over edges E (min-label propagation)."""
    lab = np.arange(n)
    for _ in range(200):
        lo = np.minimum(lab[E[:, 0]], lab[E[:, 1]])
        new = lab.copy()
        np.minimum.at(new, E[:, 0], lo)
        np.minimum.at(new, E[:, 1], lo)
        if (new == lab).all():
            break
        lab = new[new]
    return lab


# ------------------------------------------------------------------ fit and dress

def bary_bind(Q, P, T):
    """Nearest triangle of mesh (P, T) to each point of Q: triangle vertex indices, barycentrics, signed distance."""
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T])
    N = vnormals(P, T)
    tri, bary, d = np.zeros((len(Q), 3), int), np.zeros((len(Q), 3)), np.zeros(len(Q))
    for i, q in enumerate(Q):
        loc, _, k, _ = bvh.find_nearest(Vector(q))
        a, b, c = (P[x] for x in T[k])
        v0, v1, v2 = b - a, c - a, np.array(loc) - a
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        # a degenerate skin triangle (den 0) gave NaN: that vertex got no weights and stayed behind when posed
        y = (d11 * d20 - d01 * d21) / den if den > 1e-20 else 0.0
        z = (d00 * d21 - d01 * d20) / den if den > 1e-20 else 0.0
        tri[i], bary[i] = T[k], (1 - y - z, y, z)
        n = (N[T[k]] * bary[i][:, None]).sum(0)
        d[i] = (q - np.array(loc)) @ (n / max(np.linalg.norm(n), 1e-12))
    return tri, bary, d


def bary_keys(ob, body, names, reach=None):
    """Creator keys by the skin under each garment vertex (its bound triangle's displacement), in place of Surface
    Deform: on VRoid bodies its bind warns "concave polygons" and leaves part of the garment unbound, so the key does
    not move it (school vest, 2026-11-25: Weight_Heavy pushed the skin 35 mm through 7.500 vertices). Adds or
    overwrites `names` on ob; ob's basis is the rest shape."""
    kb = body.data.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    body.data.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in body.data.loop_triangles])
    if not ob.data.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    okb = ob.data.shape_keys.key_blocks
    G = np.array([v.co for v in okb[0].data])
    tri, bary, _ = bary_bind(G, P0, T)
    for n in names:
        D = np.array([v.co for v in kb[n].data]) - P0
        k = okb.get(n) or ob.shape_key_add(name=n, from_mix=False)
        k.data.foreach_set("co", (G + (D[tri] * bary[:, :, None]).sum(1)).ravel())
        k.value = 0.0
    print("claves por la piel de abajo: %d" % len(names))


class Dress:
    """Garment positions for any body shape PB: fitted part on the skin (offset over the interpolated normal) plus the
    bust bridge; the skirt stays where the basis put it."""

    def __init__(self, body, st, fitP, srcd, edges, hem=()):
        self.st = st
        self.hem = np.zeros(len(fitP), bool)
        self.hem[list(hem)] = True       # the seam to the skirt: neither relaxed nor turned (it opened a gap)
        bme = body.data
        bme.calc_loop_triangles()
        self.T = np.array([t.vertices[:] for t in bme.loop_triangles])
        P0 = np.array([v.co for v in bme.vertices])
        self.tri, self.bary, _ = bary_bind(fitP, P0, self.T)
        self.off = np.maximum(srcd, st["ease"])
        S0 = fitP
        ax = np.array(pp.AXIS)
        self.t0 = np.arctan2(S0[:, 0] - ax[0], -(S0[:, 1] - ax[1]))   # rest angle: spreads the cleavage walls on the bridge
        self.fold = np.array([noise.noise(Vector((x * 30, y * 30, z * 30))) for x, y, z in S0])
        barm = {g.index for g in body.vertex_groups if any(k in g.name for k in fvd.LIMB)}
        armw = self.weight_of(body, barm)
        if st.get("fit_sleeves"):        # long sleeves close to the arm (the blouse's are puffed)
            self.off = np.where(armw > 0.5, np.minimum(self.off, st["fit_sleeves"]), self.off)
        self.push = (np.abs(S0[:, 0]) < ARM_X) & (armw < 0.5)
        z = S0[:, 2]
        self.fade = smoothstep(PUSH_Z[0], PUSH_Z[1], z) * (1 - smoothstep(PUSH_Z[2], PUSH_Z[3], z))
        self.nbr = [[] for _ in S0]
        for a, b in edges:
            self.nbr[a].append(b)
            self.nbr[b].append(a)
        isl = np.full(len(S0), -1)
        for i0 in range(len(S0)):
            if isl[i0] >= 0:
                continue
            isl[i0], stack = i0, [i0]
            while stack:
                u = stack.pop()
                for w_ in self.nbr[u]:
                    if isl[w_] < 0:
                        isl[w_] = i0
                        stack.append(w_)
        self.rigid = [np.where(isl == k)[0] for k in np.unique(isl) if (isl == k).sum() < RIGID_MAX]
        self.rest = None
        self.z0 = None
        bP0 = P0
        self.bkeep = np.array([sum(x.weight for x in v.groups if x.group in barm) < 0.5 for v in bme.vertices])
        self.bkeep &= np.abs(bP0[:, 0]) < ARM_X
        self.bE = np.array([e.vertices[:] for e in bme.edges])
        self.ts = np.linspace(-math.pi, math.pi, NT, endpoint=False)
        self.zs = np.arange(PUSH_Z[0] - 0.01, PUSH_Z[3] + 0.01, ROW_DZ)

    def set_hem(self, K):
        """Hull rows from the skirt's hem up (the cut under the bust reaches the hem)."""
        self.zs = np.arange(K[:, 2].min(), PUSH_Z[3] + 0.01, ROW_DZ)
        self.ktop = K[:, 2].max()

    def weight_of(self, body, groups):
        """Garment-vertex share of these body groups (barycentric over the bound triangle)."""
        w = np.array([sum(x.weight for x in v.groups if x.group in groups) for v in body.data.vertices])
        return (w[self.tri] * self.bary).sum(1)

    def __call__(self, PB):
        st = self.st
        NB = vnormals(PB, self.T)
        S = (PB[self.tri] * self.bary[:, :, None]).sum(1)
        N = (NB[self.tri] * self.bary[:, :, None]).sum(1)
        N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
        G = S + N * (self.off + st["folds"] * self.fold)[:, None]
        # where the hull gives the radius, heights stay the basis' (under a big bust the skin normals point down and
        # dropped the bodice hem below the skirt top: the seam triangles folded into a lip)
        if self.z0 is None:
            self.z0 = G[:, 2].copy()
        G[:, 2] = np.where(self.push, self.z0 * self.fade + G[:, 2] * (1 - self.fade), G[:, 2])
        ax = np.array(pp.AXIS)
        Rb = fvd.section_map(PB, self.bkeep, self.zs, self.ts, self.bE) + st["ease"]
        Rb[~np.isfinite(Rb)] = 0.0
        # the cut (pattern), not the shape: each section is the body's convex hull (cloth bridges the cleavage) plus
        # room, and under the bust the cut does not take in faster than `cenido` m/m. The drape is drape()'s cloth run.
        R = Rb + st["loose"] * (1 - smoothstep(LOOSE_Z[0], LOOSE_Z[1], self.zs))[:, None]
        for i in range(len(R) - 2, -1, -1):
            R[i] = np.maximum(R[i], R[i + 1] - st["cenido"] * ROW_DZ)
        self.Rb, self.R = Rb, R
        m = np.where(self.push)[0]
        xy = G[m, :2] - ax
        r = np.linalg.norm(xy, axis=1)
        rt = self._target(R, G[m, 2], np.arctan2(xy[:, 0], -xy[:, 1]))
        d = np.zeros(len(G))
        d[m] = np.maximum(0.0, rt - r) * self.fade[m]
        for _ in range(SMOOTH):
            avg = np.array([d[nb].mean() if nb else 0.0 for nb in self.nbr])
            d = np.where(self.push, np.maximum(d, avg * self.fade), 0.0)
        r_all = np.linalg.norm(G[:, :2] - ax, axis=1)
        t_all = np.arctan2(G[:, 0] - ax[0], -(G[:, 1] - ax[1]))
        w = smoothstep(0.0, BRIDGE_T, d) * ~self.hem     # deep in the cleavage: the rest angle, not the skin's
        for _ in range(BRIDGE_SMOOTH):                   # a hard edge between the two left a crease down the bust
            w = np.where(self.push & ~self.hem, np.array([w[nb].mean() if nb else 0.0 for nb in self.nbr]), 0.0)
        dt = (self.t0 - t_all + math.pi) % (2 * math.pi) - math.pi
        t_all += w * dt
        rt = self._target(R, G[:, 2], t_all) * self.fade + (r_all + d) * (1 - self.fade)
        # on the hanging part the cloth is the fall itself (the source bodice flared 3 cm over its skirt: a step at the
        # seam), with the small folds back on it
        r_new = np.where(self.push, rt + st["folds"] * self.fold * self.fade, r_all)
        G[:, 0] = ax[0] + r_new * np.sin(t_all)
        G[:, 1] = ax[1] - r_new * np.cos(t_all)
        # the cleavage walls land on the same spot of the bridge: spread them, then back over the bridge
        mv = np.where((d > RELAX_FROM) & ~self.hem)[0]
        if len(mv):
            for _ in range(RELAX):
                G[mv] = 0.5 * G[mv] + 0.5 * np.array([G[self.nbr[i]].mean(0) for i in mv])
            xy = G[mv, :2] - ax
            r = np.linalg.norm(xy, axis=1)
            rt = self._target(R, G[mv, 2], np.arctan2(xy[:, 0], -xy[:, 1])) * self.fade[mv] + r * (1 - self.fade[mv])
            G[mv, :2] = ax + xy / np.maximum(r, 1e-6)[:, None] * np.maximum(r, rt)[:, None]
        # tie and bow: rigid, moved by their mean and out of the body hull (they stretched under a big bust)
        if self.rest is None:
            self.rest = G.copy()
        for ix in self.rigid:
            P = self.rest[ix] + (G[ix].mean(0) - self.rest[ix].mean(0))
            xy = P[:, :2] - ax
            r = np.linalg.norm(xy, axis=1)
            need = np.maximum(0.0, self._target(Rb, P[:, 2], np.arctan2(xy[:, 0], -xy[:, 1])) - r).max()
            u = xy.mean(0) / max(np.linalg.norm(xy.mean(0)), 1e-6)
            P[:, :2] += u * need
            G[ix] = P
        return G

    def skirt(self, K, G):
        """The skirt for the shape of the last call: its top out of the body hull (bust 100 hangs over the waistband;
        no straight fall: the skirt is under the bodice)."""
        K = K.copy()
        ax = np.array(pp.AXIS)
        m = np.arange(len(K))
        xy = K[m, :2] - ax
        r = np.linalg.norm(xy, axis=1)
        rt = self._target(self.R, K[m, 2], np.arctan2(xy[:, 0], -xy[:, 1]))
        f = 1.0
        exact = smoothstep(self.ktop - SEAM_BLEND, self.ktop - 0.005, K[m, 2])   # at the seam: on the fall, like the bodice
        rn = (r + np.maximum(0.0, rt - r) * f) * (1 - exact) + rt * exact
        K[m, :2] = ax + xy / np.maximum(r, 1e-6)[:, None] * rn[:, None]
        # no step at the seam: the skirt top takes the bodice hem's radius at its angle, faded out down SEAM_FADE
        ang = lambda P: np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1]))  # noqa: E731
        rad = lambda P: np.linalg.norm(P[:, :2] - ax, axis=1)  # noqa: E731
        H = G[self.hem]
        ah, at_ = ang(H), ang(K[self.top])
        o = np.argsort(ah)
        dt = np.interp(at_, ah[o], rad(H)[o], period=2 * math.pi) - rad(K[self.top])
        o = np.argsort(at_)
        dk = np.interp(ang(K), at_[o], dt[o], period=2 * math.pi) * (1 - smoothstep(0.0, SEAM_FADE, self.ktop - K[:, 2]))
        r = rad(K)
        K[:, :2] = ax + (K[:, :2] - ax) / np.maximum(r, 1e-6)[:, None] * (r + dk)[:, None]
        return K

    def _target(self, R, z, t):
        """Bilinear lookup of R[z, t] (t periodic)."""
        zi = np.clip((z - self.zs[0]) / ROW_DZ, 0, len(self.zs) - 1.001)
        z0 = zi.astype(int)
        fz = zi - z0
        dt = self.ts[1] - self.ts[0]
        ti = ((t - self.ts[0]) / dt) % NT
        t0 = ti.astype(int)
        ft = ti - t0
        t1 = (t0 + 1) % NT
        a = R[z0, t0] * (1 - ft) + R[z0, t1] * ft
        b = R[z0 + 1, t0] * (1 - ft) + R[z0 + 1, t1] * ft
        return a * (1 - fz) + b * fz


# ------------------------------------------------------------------ drape

POST = None    # garment step after build (decorations: tunica_maga.py)
SEAM = []      # [bodice hem loop, skirt top loop] vertex indices of the last build


def seam_step(Q):
    """Across the bodice-skirt seam of points Q, each hem vertex against the skirt top ring interpolated at its angle:
    (max |radial step|, p90, least height of the hem over the top: < 0 = the seam folds over, angle of the max)."""
    if not SEAM:        # a top without skirt
        return 0.0, 0.0, 0.0, 0.0
    ax = np.array(pp.AXIS)
    hem, top = (np.array(x) for x in SEAM)
    ang = lambda P: np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1]))  # noqa: E731
    rad = lambda P: np.linalg.norm(P[:, :2] - ax, axis=1)  # noqa: E731
    ah, at_ = ang(Q[hem]), ang(Q[top])
    o = np.argsort(at_)
    d = np.abs(np.interp(ah, at_[o], rad(Q[top])[o], period=2 * math.pi) - rad(Q[hem]))
    dz = Q[hem, 2] - np.interp(ah, at_[o], Q[top, 2][o], period=2 * math.pi)
    return d.max(), np.percentile(d, 90), dz.min(), math.degrees(ah[d.argmax()])


def drape(ob, body, X0, pin, keys, sk=SIM):
    """Blender cloth run: X0 (the cut; also the rest lengths) settles under gravity in the T pose on the body with
    `keys` (name -> value) on, as collider; pinned by `pin` (0..1). Returns the last frame's points."""
    scene = bpy.context.scene
    kb = body.data.shape_keys.key_blocks
    old = [k.value for k in kb]
    for k in kb[1:]:
        k.value = keys.get(k.name, 0.0)
    scene.render.fps, scene.render.fps_base = sk["fps"], 1.0     # the cloth depends on it (book §19.7)
    me = ob.data.copy()
    c = bpy.data.objects.new(ob.name + "_sim", me)
    scene.collection.objects.link(c)
    if me.shape_keys:
        c.shape_key_clear()
    me.vertices.foreach_set("co", X0.ravel())
    me.update()
    g = c.vertex_groups.new(name="pin")
    for i in np.where(pin > 1e-3)[0]:
        g.add([int(i)], float(pin[i]), "REPLACE")
    m = c.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = sk["tension"]
    s.bending_stiffness = sk["bending"]
    g = c.vertex_groups.new(name="slack")      # under the bust only: above it the cloth hangs taut from the yoke
    w = 1 - smoothstep(SLACK_Z[0], SLACK_Z[1], X0[:, 2])
    for i in np.where(w > 1e-3)[0]:
        g.add([int(i)], float(w[i]), "REPLACE")
    s.vertex_group_shrink = "slack"
    s.shrink_min, s.shrink_max = sk["taut"], -sk["slack"]
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    m.point_cache.frame_start, m.point_cache.frame_end = 1, sk["frames"]
    for f in range(1, sk["frames"] + 1):
        scene.frame_set(f)
    ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([v.co for v in ev.to_mesh().vertices])
    ev.to_mesh_clear()
    E = np.array([e.vertices[:] for e in me.edges])
    bpy.data.objects.remove(c)
    bpy.data.meshes.remove(me)
    for k, v in zip(kb, old):
        k.value = v
    scene.frame_set(1)
    d = np.linalg.norm(X - X0, axis=1)[pin < 0.01]
    r = np.linalg.norm(X[E[:, 0]] - X[E[:, 1]], axis=1) / np.maximum(np.linalg.norm(X0[E[:, 0]] - X0[E[:, 1]], axis=1), 1e-9)
    print("drape %-24s: free moved p50 %.1f p99 %.1f mm, edges p1 %.2f p99 %.2f, seam step max/p90/least dz "
          "%.1f/%.1f/%.1f mm (cut %.1f/%.1f/%.1f)" % (",".join(keys) or "basis", *(np.percentile(d, [50, 99]) * 1000),
                                                      *np.percentile(r, [1, 99]), *(np.array(seam_step(X)[:3]) * 1000),
                                                      *(np.array(seam_step(X0)[:3]) * 1000)))
    return X


# ------------------------------------------------------------------ build

def fit_skirt(dress, skirt, K, G0, P0, st):
    """The skirt: aligned shape pushed out of the body (ease) where it sinks in, on the straight fall, its top under
    the bodice hem."""
    T = dress.T
    hem = dress.hem
    ktri, kbary, sd = bary_bind(K, P0, T)
    NB = vnormals(P0, T)
    n = (NB[ktri] * kbary[:, :, None]).sum(1)
    K += n * np.maximum(0.0, st["ease"] - sd)[:, None]
    dress.top = np.array(skirt_top(skirt, K[:, 2].max()))
    K = dress.skirt(K, G0)      # the basis skirt on the straight fall too
    # the skirt top under the bodice hem everywhere (on humano_m the fitted hem fell 2-3 mm under the top at the
    # back and the seam folded into a light lip); the drop fades out down the skirt
    ax = np.array(pp.AXIS)
    ang = lambda P: np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1]))  # noqa: E731
    H, Tp = G0[np.where(hem)[0]], K[dress.top]
    o = np.argsort(ang(Tp))
    dz = H[:, 2] - np.interp(ang(H), ang(Tp)[o], Tp[o, 2], period=2 * math.pi)
    drop = max(0.0, SEAM_GAP - dz.min())
    if drop:
        K[:, 2] -= drop * (1 - smoothstep(0.0, SEAM_DROP_FADE, K[:, 2].max() - K[:, 2]))
        print("falda bajada %.1f mm bajo el ruedo del cuerpo" % (drop * 1000))
    return K


def skirt_weights(K, BW, P0, T, gi, st, zhip=None):
    """Skirt weights from the waist above it, the side columns going to the legs down; and the share down (s)."""
    ztop, zhem = K[:, 2].max(), K[:, 2].min()
    # near the top, the weights of the skin under each vertex (as the fitted part): with the waist ring's weights all the
    # way down the ramp, the hips and lower belly went through the robe's barely free top rows at a run in Unity
    ttri, tbary, _ = bary_bind(K, P0, T)
    Wt = (BW[ttri] * tbary[:, :, None]).sum(1)
    ax = np.array(pp.AXIS)
    t = np.arctan2(K[:, 0] - ax[0], -(K[:, 1] - ax[1]))
    if "hem_front" in st:     # a shorter front: the share down its own column
        zhem = st["hem_z"] + (st["hem_front"] - st["hem_z"]) * np.maximum(0.0, np.cos(t)) ** 1.5
    s = np.clip((ztop - K[:, 2]) / (ztop - zhem), 0.0, 1.0)
    # the kit skirts' recipe (femenina_faldas.skirt_ring): under the top ramp the skirt hangs from Hips and its own
    # thigh, fading to Hips only at the front and back centre. With the waist weights (Spine and Chest 0.4-0.6) all
    # the way down and the legs only at the sides, the skinned place of the front stayed behind a stepping knee and
    # the Unity Cloth (maxDistance = libre x 0.15) could not follow: the leg went through the skirt.
    r = smoothstep(0.0, st["ramp"], ztop - K[:, 2])
    if zhip is not None:
        # above the hip joint the skin is Hips and Spine: cloth there following a thigh turned back into the belly as the
        # knee rose (and the buttock as the leg went back) and the skin showed through the robe in Unity
        r = np.minimum(r, smoothstep(zhip + HIP_RAMP[0], zhip + HIP_RAMP[1], K[:, 2]))
    side = np.minimum(np.abs(t), math.pi - np.abs(t))
    ff, fb = st["follow"]
    fw = (1 + np.cos(t)) / 2
    f = (ff * fw + fb * (1 - fw)) * smoothstep(0.0, st["centre"], side)
    Ws = Wt * (1 - r)[:, None]
    Ws[:, gi["Hips"]] += r * (1 - f)
    Ws[t > 0, gi["LeftUpperLeg"]] += (r * f)[t > 0]
    Ws[t <= 0, gi["RightUpperLeg"]] += (r * f)[t <= 0]
    return Ws, s


def build(body, rig, st=ST, keys=True):
    """keys=False: only the basis drape (quick looks)."""
    g, srcP, srcT = import_source(rig, st.get("back_weld"))
    fit, skirt = split_skirt(g, st)
    if st.get("keyhole"):           # before the sleeve cut: deleting faces renumbers the cut loops
        keyhole(fit, st["keyhole"])
    if st.get("sleeveless"):
        sleeveless(fit, st["sleeveless"])
    cuts = cut_sleeves(fit, rig, st["sleeve"]) if "sleeve" in st else []
    hem = bodice_hem(fit) if skirt else []
    if skirt:
        zb = min(fit.data.vertices[i].co.z for i in hem)
        bms = bmesh.new()
        bms.from_mesh(skirt.data)
        bmesh.ops.delete(bms, geom=[f for f in bms.faces if max(v.co.z for v in f.verts) > zb - 0.002], context="FACES")
        bmesh.ops.delete(bms, geom=[v for v in bms.verts if not v.link_faces], context="VERTS")
        bms.to_mesh(skirt.data)
        bms.free()
    if skirt and "hem_z" in st:
        long_skirt(skirt, st)
    kb = body.data.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    fitP = np.array([v.co for v in fit.data.vertices])
    _, _, srcd = bary_bind(fitP, srcP, srcT)       # height over the source skin
    print("distancia sobre la piel de origen (mm): p10 %.1f p50 %.1f p90 %.1f" % tuple(np.percentile(srcd, [10, 50, 90]) * 1000))
    dress = Dress(body, st, fitP, srcd, np.array([e.vertices[:] for e in fit.data.edges]), hem)
    K = np.array([v.co for v in skirt.data.vertices]) if skirt else np.zeros((0, 3))
    dress.set_hem(K if skirt else fitP)     # no skirt: the hull rows reach the top's own hem
    G0 = dress(P0)
    bme = body.data
    T = dress.T
    if skirt:
        K = fit_skirt(dress, skirt, K, G0, P0, st)
    # one mesh: fitted part then skirt
    nf = len(fit.data.vertices)
    lab = islands(nf, np.array([e.vertices[:] for e in fit.data.edges]))
    bm = bmesh.new()
    bm.from_mesh(fit.data)
    SEAM[:] = []
    if skirt:
        off = len(bm.verts)
        bm.verts.ensure_lookup_table()
        for v in skirt.data.vertices:
            bm.verts.new(v.co)
        bm.verts.ensure_lookup_table()
        for p in skirt.data.polygons:
            bm.faces.new([bm.verts[off + i] for i in p.vertices])
        top = [off + i for i in skirt_top(skirt, max(K[:, 2]))]
        zip_loops(bm, hem, top, np.vstack([G0, K]))
        SEAM[:] = [hem, top]
    # bell sleeves after the skirt: constant on every key (the bust moves nothing that far out)
    nc0 = len(bm.verts)
    C, cpar, cfr, cside = np.zeros((0, 3)), np.zeros(0, int), np.zeros(0), []
    for loop, E, u, side in cuts if st.get("sleeve", {}).get("rows") else ():     # rows 0: a short sleeve, no bell
        Q, par, fr = bell(bm, loop, G0, E, u, st["sleeve"])
        C, cpar, cfr = np.vstack([C, Q]), np.concatenate([cpar, par]), np.concatenate([cfr, fr])
        cside += [side] * len(Q)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for lay in list(bm.verts.layers.deform.values()):    # the source (VRoid J_Bip) weights: ours come below
        bm.verts.layers.deform.remove(lay)
    me = bpy.data.meshes.new(NAME)
    bm.to_mesh(me)
    bm.free()
    G = np.vstack([G0, K, C])      # the cut on the basis body (drape() below makes the shape)
    me.vertices.foreach_set("co", G.ravel())
    for o in (fit, skirt) if skirt else (fit,):
        bpy.data.objects.remove(o)
    ob = bpy.data.objects.new(NAME, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.vertex_groups.clear()     # group names live on the mesh: drop the source ones before adding the body's
    for vg in body.vertex_groups:
        ob.vertex_groups.new(name=vg.name)
    # weights: fitted part from the body under it; skirt from the waist above it, sides to the legs going down
    BW = np.zeros((len(bme.vertices), len(body.vertex_groups)))
    for v in bme.vertices:
        for x in v.groups:
            BW[v.index, x.group] = x.weight
    W = np.zeros((len(G), BW.shape[1]))
    W[:nf] = (BW[dress.tri] * dress.bary[:, :, None]).sum(1)
    gi = {vg.name: vg.index for vg in body.vertex_groups}
    if len(K):
        zhip = np.array(rig.matrix_world @ rig.data.bones["LeftUpperLeg"].head_local)[2]
        W[nf:nc0], s = skirt_weights(K, BW, P0, T, gi, st, zhip)
    W /= np.maximum(W.sum(1), 1e-9)[:, None]
    # the drape of the cut on the basis body: pinned neck and shoulder yoke and sleeves, the rest hangs
    armc = [vg.index for vg in body.vertex_groups if any(k in vg.name for k in al.ARM_BONES)]
    pin = np.maximum(smoothstep(PIN_Z[0], PIN_Z[1], G[:, 2]), smoothstep(PIN_ARM[0], PIN_ARM[1], W[:, armc].sum(1)))
    # sleeves are islands of their own, sewn at the armhole: the bodice there keeps its cut in the drape (it fell
    # away from the pinned sleeve and opened a slit, skin showing)
    big = np.bincount(lab).argmax()
    bod = np.where(lab == big)[0]
    slv = np.where(lab != big)[0]
    if len(slv):
        near = KDTree(len(slv))
        for i, x in enumerate(G[slv]):
            near.insert(x, i)
        near.balance()
        d = np.array([near.find(x)[2] for x in G[bod]])
        pin[bod] = np.maximum(pin[bod], 1 - smoothstep(SEAM_PIN[0], SEAM_PIN[1], d))
        pin[slv] = 1.0      # the sleeve top by the shoulder has few arm weights: it fell away from the bodice too
    pin[nf:] = 0.0
    pin[nc0:] = 1.0      # bell sleeves keep their cut in the T pose (Unity Cloth hangs them)
    coll = body.modifiers.new("Collision", "COLLISION")
    body.collision.thickness_outer = SIM["body_out"]
    body.collision.cloth_friction = SIM["friction"]
    pg.reset_pose(rig)
    cut = {None: G}
    held = np.arange(nf)

    def out_of_skin(X, PB):
        """Pinned cloth does not collide in the run: what the cut left under the skin (armpit, sleeve tops) goes out
        along the skin normal to `ease` (the whole fitted part; the draped cloth is already further out)."""
        tri, bary, d = bary_bind(X[held], PB, T)
        N = (vnormals(PB, T)[tri] * bary[:, :, None]).sum(1)
        N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
        k = d < st["ease"]
        X[held[k]] += N[k] * (st["ease"] - d[k])[:, None]
        print("   fuera de la piel: %d vertices empujados (max %.1f mm)" % (k.sum(), 1000 * max(0.0, (st["ease"] - d).max())))
        return X
    G = out_of_skin(drape(ob, body, G, pin, {}), P0)
    me.vertices.foreach_set("co", G.ravel())
    me.update()
    # weights of the fitted part from the skin under the draped cloth (it fell up to ~2 cm: with the skin under the
    # cut the side under the arm kept arm weights and sank into the body with the arms down)
    dtri, dbary, _ = bary_bind(G[:nf], P0, T)
    W[:nf] = (BW[dtri] * dbary[:, :, None]).sum(1)
    # libre: 0 on the fitted part, 0 -> 1 down the skirt (top 8 % pinned)
    lib = np.zeros(len(G))
    if len(K):
        lib[nf:nc0] = smoothstep(0.08, 1.0, s)
    if len(C) and st["sleeve"]["free"] < 1.0:
        lib[nc0:] = smoothstep(st["sleeve"]["free"], 1.0, cfr)
    ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    for dd, x in zip(ca.data, lib):
        dd.color = (x, x, x, 1.0)
    me.color_attributes.active_color = ca
    me.color_attributes.render_color_index = me.color_attributes.find(at.FREE_ATTR)
    me.materials.append(pp.pbr_mat(st.get("mat", "decor_tela_base"), dict(at.DECOR_BORDE, col=st["colour"], emit=0.0,
                                                                          **st["fabric"]), sheen=at.SHEEN))
    for p in me.polygons:
        p.use_smooth = True
        p.material_index = 0      # the source's slot indices (a trim material appended later took a whole panel)
    pp.world_uv(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    # keys: each creator key is the cut on that key's body minus the cut on the basis body, added to the draped basis:
    # the fitted part and the bust bridge follow the hull as the bust keys do (Surface Deform left the mage tunic
    # unbound: 2,725 vertices 31 mm inside with Weight_Heavy at 1; bary_keys still left the bridge under the bust
    # 35 mm inside). The bust chain and the nipple are rebuilt with the body on each key further down.
    rebuilt = set(CHAIN) | set(pv.NIPPLE_KEYS.values())
    names = [k.name for k in kb[1:] if k.name not in rebuilt and k.name not in ("Bust_Big", "Bust_Lift")]
    if not ob.data.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)

    def whole(PB):
        Gb = dress(PB)
        return np.vstack([Gb, dress.skirt(K, Gb) if len(K) else K, C])
    cut0 = whole(P0)
    for n in names:
        k = ob.shape_key_add(name=n, from_mix=False)
        k.data.foreach_set("co", (G + whole(np.array([v.co for v in kb[n].data])) - cut0).ravel())
        k.value = 0.0
    print("claves del creador por el corte: %d" % len(names))
    fp.smooth_keys(ob, names=names)
    if not ob.data.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)

    def put(name, coords):
        k = ob.shape_key_add(name=name, from_mix=False)
        k.data.foreach_set("co", coords.ravel())
        k.value = 0.0

    full = {None: G}
    for nm in CHAIN if keys else ():
        Gk = dress(np.array([v.co for v in kb[nm].data]))
        cut[nm] = np.vstack([Gk, dress.skirt(K, Gk) if len(K) else K, C])
        full[nm] = out_of_skin(drape(ob, body, cut[nm], pin, {nm: 1.0}), np.array([v.co for v in kb[nm].data]))
        put(nm, full[nm])
    for src, nm in pv.NIPPLE_KEYS.items() if keys else ():
        if nm not in kb:
            continue
        PB = P0 if src is None else np.array([v.co for v in kb[src].data])
        dN = np.array([v.co for v in kb[nm].data]) - P0
        PN = PB + dN
        on = {nm: 1.0} if src is None else {src: 1.0, nm: 1.0}
        Gk = dress(PN)
        X = out_of_skin(drape(ob, body, np.vstack([Gk, dress.skirt(K, Gk) if len(K) else K, C]), pin, on), PN)
        # the nipple run's difference only around the nipple (elsewhere it is the run's own noise)
        moved = PN[np.linalg.norm(dN, axis=1) > 1e-4]
        near = KDTree(len(moved))
        for i, x in enumerate(moved):
            near.insert(x, i)
        near.balance()
        dist = np.array([near.find(x)[2] for x in full[src]])
        put(nm, G + (X - full[src]) * (1 - smoothstep(NIP_R[0], NIP_R[1], dist))[:, None])
    body.modifiers.remove(coll)
    # around the armhole the big bust moves the cloth out over other skin than the basis': half its weights from the
    # skin under the Bust_Max drape (basis weights alone: 12 vertices 10 mm inside with the arms down at bust 100,
    # skin showing; all from Bust_Max: 3 in guard at 100; half: 0, guard 100 2 at 2.6 mm)
    z = G[:nf, 2]
    zone = np.where((np.abs(G[:nf, 0]) > ARMPIT["x"]) & (z > ARMPIT["z"][0]) & (z < ARMPIT["z"][1])
                    & (W[:nf, armc].sum(1) < 0.5))[0]
    if CHAIN and CHAIN[-1] in full:
        mtri, mbary, _ = bary_bind(full[CHAIN[-1]][zone], np.array([v.co for v in kb[CHAIN[-1]].data]), T)
        W[zone] = (1 - ARMPIT["share"]) * W[zone] + ARMPIT["share"] * (BW[mtri] * mbary[:, :, None]).sum(1)
    # sleeves are islands of their own: across the armhole their top takes the bodice's weights (with the arms down
    # each followed its own skin and a slit opened at the shoulder, skin showing)
    near = KDTree(len(bod))
    for i, x in enumerate(G[bod]):
        near.insert(x, i)
    near.balance()
    for i in np.where(lab != big)[0]:
        _, j, d = near.find(G[i])
        sh = 1 - smoothstep(0.0, ARMHOLE, d)
        if sh > 0:
            W[i] = (1 - sh) * W[i] + sh * W[bod[j]]
    # bell sleeves: from their cut loop's weights to the forearm alone (Hand would twist the bell)
    if len(C):
        b = smoothstep(0.0, 0.3, cfr)
        W[nc0:] = W[cpar] * (1 - b)[:, None]
        for side in ("Left", "Right"):
            m = np.array(cside) == side
            W[nc0:][m, gi[side + "LowerArm"]] += b[m]
    W /= np.maximum(W.sum(1), 1e-9)[:, None]
    # at most MAX_BONES per vertex, none under 0.001 (book §6: Unity blends 4, 2 on low graphics); the barycentric
    # bind mixes three skin vertices and gave up to 12
    np.put_along_axis(W, np.argsort(W, 1)[:, :-MAX_BONES], 0.0, 1)
    W[W < 1e-3] = 0.0
    W /= np.maximum(W.sum(1), 1e-9)[:, None]
    print("huesos por vertice: max %d" % (W > 0).sum(1).max())
    for k, vg in enumerate(ob.vertex_groups):
        col = W[:, k]
        ix = np.where(col > 1e-3)[0]
        for i in ix:
            vg.add([int(i)], float(col[i]), "REPLACE")
    for vg in [vg for vg in ob.vertex_groups if not np.any(W[:, vg.index] > 1e-3)]:
        ob.vertex_groups.remove(vg)

    ob["rareza"] = RARITY
    ob["n_cuerpo"], ob["n_falda"] = nf, nc0     # fitted part [0, nf), skirt [nf, n_falda), bell sleeves after
    ob["pezon"] = st["nipple"]
    print("%s: %d verts (%d skirt), %d faces, %d keys" % (NAME, len(me.vertices), len(K), len(me.polygons),
                                                          len(ob.data.shape_keys.key_blocks)))
    return ob


# ------------------------------------------------------------------ measure and sheet

def set_bar(body, ob, bar, nipple):
    w = dict(BAR[bar])
    for s, x in list(w.items()):
        if s in pv.NIPPLE_KEYS:
            w[pv.NIPPLE_KEYS[s]] = x * nipple
    for o in (body, ob):
        for k in o.data.shape_keys.key_blocks[1:]:
            k.value = w.get(k.name, 0.0)
    bpy.context.view_layer.update()


POSES = [("T", lambda r, k: None), ("brazos abajo", lambda r, k: fp.arms_down(r, k)), ("paso", al.pose_walk),
         ("guardia", fb.pose_guard)]


def inside(body, ob, fixed, depth=0.002):
    """Garment vertices (fixed part only) deeper than `depth` behind the body skin (arms out of the body tree)."""
    arm = {g.index for g in body.vertex_groups if any(k in g.name for k in al.ARM_BONES)}
    w = [sum(x.weight for x in v.groups if x.group in arm) for v in body.data.vertices]
    bvh, nrms = ab.tree(body, lambda vs: sum(w[i] for i in vs) / len(vs) < 0.5, normals=True)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    bad, worst, where = 0, 0.0, []
    for i, v in enumerate(me.vertices):
        if not fixed[i]:
            continue
        p = ob.matrix_world @ v.co
        loc, _, j, _ = bvh.find_nearest(p, 0.05)
        if loc is not None:
            dd = (p - loc).dot(nrms[j])
            if dd < -depth:
                bad += 1
                worst = max(worst, -dd)
                where.append(tuple(ob.data.vertices[i].co))
    ev.to_mesh_clear()
    if where:
        W = np.array(where)
        print("   donde (reposo): x %.2f..%.2f  y %.2f..%.2f  z %.2f..%.2f" % (W[:, 0].min(), W[:, 0].max(), W[:, 1].min(),
                                                                         W[:, 1].max(), W[:, 2].min(), W[:, 2].max()))
    return bad, worst * 1000


def bar_points(ob, bar):
    """Rest-pose points of the garment at a bar (basis + chain weights), and the basis."""
    kb = ob.data.shape_keys.key_blocks
    P = np.array([v.co for v in kb[0].data])
    Q = P.copy()
    for n, x in BAR[bar].items():
        Q += x * (np.array([v.co for v in kb[n].data]) - P)
    return Q, P


def stretch(ob, bar):
    """p90 of edge length ratio (bar vs rest) on the torso front, z 1.10-1.34."""
    Q, P = bar_points(ob, bar)
    E = np.array([e.vertices[:] for e in ob.data.edges])
    m = (P[E[:, 0], 2] > 1.10 * ZK) & (P[E[:, 0], 2] < 1.34 * ZK) & (np.abs(P[E[:, 0], 0]) < ARM_X) & (P[E[:, 0], 1] < 0.04)
    a = np.linalg.norm(P[E[m, 0]] - P[E[m, 1]], axis=1)
    b = np.linalg.norm(Q[E[m, 0]] - Q[E[m, 1]], axis=1)
    return float(np.percentile(b / np.maximum(a, 1e-6), 90))


def measure(body, rig, ob):
    lib = np.array([d.color[0] for d in ob.data.color_attributes[at.FREE_ATTR].data])
    arm = {g.index for g in ob.vertex_groups if any(k in g.name for k in al.ARM_BONES)}
    armw = np.array([sum(x.weight for x in v.groups if x.group in arm) for v in ob.data.vertices])
    fixed = (lib < 0.005) & (armw < 0.5)     # the sleeves press on the torso with the arms down, as the arm skin does
    for lab, fn in POSES:
        pg.reset_pose(rig)
        fn(rig, kpose())
        for bar in BAR:
            set_bar(body, ob, bar, ST["nipple"])
            n, mm = inside(body, ob, fixed)
            print("MEDIDA %-12s busto %3d: %4d vertices fijos dentro del cuerpo (max %.1f mm)" % (lab, bar, n, mm))
    bkb = body.data.shape_keys.key_blocks
    for bar in BAR:
        print("MEDIDA estiramiento p90 frente del torso, busto %3d: %.2f" % (bar, stretch(ob, bar)))
        if SEAM:
            m = seam_step(bar_points(ob, bar)[0])
            print("MEDIDA costura cuerpo-falda, busto %3d: escalon max %.1f mm (a %.0f grados del frente), p90 %.1f, "
                  "menor alto del ruedo sobre la falda %.1f mm (< 0 = se dobla)" % (bar, m[0] * 1000, m[3], m[1] * 1000,
                                                                                  m[2] * 1000))
    pg.reset_pose(rig)


def sheet(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    rows = []
    for bar in BAR:
        pg.reset_pose(rig)
        fp.arms_down(rig, 1.0)
        set_bar(body, ob, bar, ST["nipple"])
        rows.append([ap.tile(rig, rz, "busto %d %s" % (bar, v), os.path.join(TILES, "b%d_%d.png" % (bar, i)), *FRAME)
                     for i, (v, rz) in enumerate((("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)))])
    row = []
    for i, (lab, fn, rz) in enumerate((("paso", al.pose_walk, -90), ("paso", al.pose_walk, -35),
                                       ("guardia", fb.pose_guard, -35), ("guardia", fb.pose_guard, 0))):
        pg.reset_pose(rig)
        fn(rig, kpose())
        set_bar(body, ob, BAR_POSE(), ST["nipple"])
        row.append(ap.tile(rig, rz, "busto %d %s" % (BAR_POSE(), lab), os.path.join(TILES, "p_%d.png" % i), *FRAME))
    rows.append(row)
    row = []
    pg.reset_pose(rig)
    fp.arms_down(rig, 1.0)
    close = ((35, 0), (35, -35), (35, -90), (100, -35)) if 35 in BAR else tuple((min(BAR), rz) for rz in (0, -35, -90, 180))
    for i, (bar, rz) in enumerate(close):
        set_bar(body, ob, bar, ST["nipple"])
        row.append(ap.tile(rig, rz, "busto %d de cerca" % bar, os.path.join(TILES, "c_%d.png" % i), 1.20 * ZK, 0.42 * ZK))
    rows.append(row)
    pg.stitch(rows, SHEET)
    pg.reset_pose(rig)


def main(args):
    sys.stdout.reconfigure(line_buffering=True)     # a crash (out of memory while rendering) lost the measures
    path = os.path.join(ap.OUT, NAME + ".blend")
    if "sheetonly" in args:      # the sheet from a saved build (the 14 cloth runs take ~12 min)
        bpy.ops.wm.open_mainfile(filepath=path)
        ob = bpy.data.objects[NAME]
        body = next(o for o in bpy.data.objects if o.type == "MESH" and o is not ob and o.data.shape_keys
                    and "Weight_Heavy" in o.data.shape_keys.key_blocks)   # both bodies (humano_m has no Bust_Max)
        sheet(body, ob.parent, ob)
        return
    body, rig = pg.open_sex(SEX)
    ob = build(body, rig, ST, keys="quick" not in args)
    if POST:
        POST(body, rig, ob)
    if "save" in args:
        bpy.ops.wm.save_as_mainfile(filepath=path)
    if "nomeasure" not in args:
        measure(body, rig, ob)
    if "nosheet" not in args:
        sheet(body, rig, ob)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
