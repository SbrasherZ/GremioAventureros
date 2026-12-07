"""Highway bandits of the errands (FALLOS 2026-12-07 #22): worn civil clothes from existing pieces plus a face cloth.

Variant A (ropa vieja y panuelo): work tunic (tunica_trabajo), trousers (pantalon_corto_f / uniforme_pantalon_m), common
leather boots (cuero_botas_comun_s<k>), a bandana over nose and mouth (new: `bandido_panuelo`), sometimes a hood.
Variant B (capucha y mascara): always the hood, a snug mask (`bandido_mascara`) down into its neckline, darker dyes.
Every reused piece keeps its geometry and material; the seed picks the boots, the hood and the dull dyes. Dyes multiply the
base map, as URP Lit's _BaseColor does in Unity, so the sheet shows what the game gets.

    blender -b --factory-startup --python bandido.py -- [seeds=0,1,2,3] [sex=f|m] [var=a|b]   -> salida/bandido, filas_<var>_<sex>.txt
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ARM = os.path.join(DIR, "salida", "Armaduras")
OUT = os.path.join(DIR, "salida", "bandido")
GALLERY = os.path.normpath(os.path.join(DIR, "..", "..", "docs", "galeria", "personajes", "bandido"))

# Dull, worn dyes (sRGB multipliers of the pieces' own maps). Tunic map is grey, so its dye is the colour itself.
# The tunic's map is grey (0.73) and its material multiplies a colour (the Boss's guild blue): the dye replaces that colour.
TUNIC_DYES = [(0.55, 0.45, 0.33), (0.46, 0.47, 0.36), (0.42, 0.41, 0.40), (0.56, 0.38, 0.29), (0.66, 0.60, 0.48), (0.37, 0.41, 0.44)]
# The trousers' map (0.18) is dark: their dyes are ratios over 1, like GarmentStyles.TrousersDye.
TROUSER_DYES = [(1.9, 1.3, 0.8), (1.5, 1.45, 1.35), (1.7, 1.6, 1.0), (1.2, 1.1, 1.0)]
CLOTH_DYES = [(0.55, 0.14, 0.11), (0.16, 0.16, 0.17), (0.50, 0.37, 0.24), (0.30, 0.37, 0.26), (0.31, 0.35, 0.47), (0.62, 0.55, 0.44)]
HOOD_DYES = [(0.40, 0.34, 0.26), (0.24, 0.24, 0.26), (0.34, 0.36, 0.28), (0.46, 0.42, 0.36)]
HOOD_CAPE = (0.15, 0.07, 0.6)   # m: cape length round the shoulders, more down the spine, its spread (rad)
HOOD_ONE_IN = 3                 # variant A: one bandit in three wears the hood up
# Variant B (hood and mask, always hooded): darker, all of a piece
TUNIC_DYES_B = [(0.26, 0.25, 0.24), (0.30, 0.26, 0.21), (0.22, 0.24, 0.22), (0.34, 0.31, 0.28)]
TROUSER_DYES_B = [(1.0, 1.0, 1.0), (1.3, 1.1, 0.85), (1.1, 1.1, 1.05)]
MASK_DYES = [(0.10, 0.10, 0.11), (0.20, 0.17, 0.14), (0.30, 0.08, 0.07), (0.17, 0.19, 0.17)]
HOOD_DYES_B = [(0.13, 0.13, 0.14), (0.22, 0.19, 0.16), (0.16, 0.18, 0.16)]
BOOT_SEEDS = 8                  # cuero_botas_comun_s0..s7

# Bandana (woman's heights; the man's are shifted by his neck height in build)
P_NU, P_NV = 96, 34
P_AXIS_Y = 0.030                # m: vertical axis the rays leave from (between face and nape)
P_TOP = (0.007, 1.478)          # m: top edge under the eyes' lowest point, and its height at the back of the head
P_TIE = (0.80, 1.45)            # rad: |azimuth| where the top/bottom edges turn from the face to the tie band
P_TIP = 1.335                   # m: the hanging triangle's tip over the upper chest
P_SIDE_LO = 1.425               # m: lower edge under the jaw where the triangle starts
P_BACK_LO = 1.452               # m: lower edge of the tie band at the nape
P_TRI = 0.95                    # rad: half angle of the hanging triangle
M_LO = (1.362, 1.440)           # m: the mask's lower edge at the front (down into the hood's neckline) and at the nape
HEAD_F = (1.477, 0.116)         # the woman's Head bone height and the face's half width at the eyes (capucha_ligera.NET is hers)
P_EASE = 0.0045                 # m over the skin
P_NOSE = (0.004, 1.502, 0.014, 0.40)   # extra lift over the nose tip: m, its height, its half height, half azimuth (rad)
P_HANG = 0.45                   # m per m: how fast the cloth may close in as it drops (spans nose to chin, chin to chest)
P_FOLD = 0.0016                 # m: soft folds
P_SETTLE = 3                    # smoothing rounds
P_THICK = 0.0018
P_REP = 6.0                     # 2K weave repeats per metre of cloth
KEY_MIN = 0.0004                # m: a body key moving the bandana less than this is not copied

FACE_KEYS_SKIP = ("Fcl_EYE", "Fcl_BRW", "Blink", "Fcl_HA", "EyeExtra", "Fcl_MTH_Skin")


def smooth(x, a, b):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def args():
    o = dict(seeds="0,1,2,3", sex="f", var="a")
    o.update(a.split("=", 1) for a in ARGS if "=" in a)
    return [int(s) for s in o["seeds"].split(",")], o["sex"], o["var"]


# ---------------------------------------------------------------- composing pieces
def append(blend, name, rig):
    with bpy.data.libraries.load(os.path.join(ARM, blend)) as (src, dst):
        dst.objects = [name]
    ob = dst.objects[0]
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    for m in ob.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    return ob


def dye(ob, rgb, tag, only=None):
    """Copy each material of ob (or those whose name starts with `only`) and multiply its base colour by rgb, like Unity's
    _BaseColor. A material that already multiplies a colour (the work tunic) gets rgb in its place."""
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb]
    for i, m in enumerate(ob.data.materials):
        if m is None or (only and not m.name.startswith(only)):
            continue
        if "metal" in m.name or m.name.startswith("acero"):
            continue
        m2 = m.copy()
        m2.name = "%s_%s" % (m.name.split(".")[0], tag)
        nt = m2.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        sock = bsdf.inputs["Base Color"]
        src = sock.links[0].from_node if sock.links else None
        if src is not None and src.type == "VECT_MATH" and src.operation == "MULTIPLY":
            src.inputs[1].default_value = lin
            ob.data.materials[i] = m2
            continue
        mul = nt.nodes.new("ShaderNodeMix")
        mul.data_type, mul.blend_type = "RGBA", "MULTIPLY"
        mul.inputs["Factor"].default_value = 1.0
        if sock.links:
            nt.links.new(sock.links[0].from_socket, mul.inputs[6])
        else:
            mul.inputs[6].default_value = sock.default_value
        mul.inputs[7].default_value = (*lin, 1.0)
        nt.links.new(mul.outputs[2], sock)
        ob.data.materials[i] = m2


# ---------------------------------------------------------------- the bandana
def rest_bvh(objs):
    deps = bpy.context.evaluated_depsgraph_get()
    V, F = [], []
    for o in objs:
        e = o.evaluated_get(deps)
        me = e.to_mesh()
        mw = o.matrix_world
        base = len(V)
        V += [mw @ v.co for v in me.vertices]
        F += [tuple(base + i for i in p.vertices) for p in me.polygons]
        e.to_mesh_clear()
    return BVHTree.FromPolygons(V, F)


def landmarks(body):
    """Lowest eye point, nose tip height, Head bone height and the face's half width at the eyes, at rest."""
    me, mw = body.data, body.matrix_world
    co = np.array([mw @ v.co for v in me.vertices])
    by = {}
    for p in me.polygons:
        by.setdefault(me.materials[p.material_index].name.split(".")[0], set()).update(p.vertices)
    eye = co[list(next(v for k, v in by.items() if k.endswith("EyeWhite_00_EYE")))]
    face = co[list(next(v for k, v in by.items() if k.endswith("Face_00_SKIN")))]
    eye_lo = eye[:, 2].min()
    nose = face[face[:, 1].argmin(), 2]
    band = co[np.abs(co[:, 2] - eye[:, 2].mean()) < 0.01]
    rig = body.find_armature()
    head = (rig.matrix_world @ rig.data.bones["Head"].head_local).z
    return eye_lo, nose, head, np.abs(band[:, 0]).max()


def edges(phi, dz, eye_lo, mask):
    a = np.abs(phi)
    tie = smooth(a, *P_TIE)
    top = eye_lo - P_TOP[0] + (P_TOP[1] + dz - eye_lo + P_TOP[0]) * tie
    if mask:
        return top, M_LO[0] + (M_LO[1] - M_LO[0]) * smooth(a, P_TIE[0], P_TIE[1]) + dz
    tri = np.clip(1 - a / P_TRI, 0, 1)                      # 1 at the front, 0 at the triangle's sides
    lo = P_SIDE_LO + (P_TIP - P_SIDE_LO) * tri
    lo = np.where(a > P_TRI, P_SIDE_LO + (P_BACK_LO - P_SIDE_LO) * smooth(a, P_TRI, P_TIE[1]), lo)
    return top, lo + dz


def build_panuelo(body, rig, under, mat, mask=False):
    """The bandana (A: a triangle hanging over the chest) or the mask (B: a snug band down into the hood's neckline)."""
    name = "bandido_mascara" if mask else "bandido_panuelo"
    eye_lo, nose, _, _ = landmarks(body)
    dz = nose - P_NOSE[1]
    pg_body = [body] + list(under)
    bvh = rest_bvh(pg_body)
    phis = np.linspace(-math.pi, math.pi, P_NU, endpoint=False)
    G = np.zeros((P_NU, P_NV, 3))
    for i, ph in enumerate(phis):
        d = Vector((math.sin(ph), -math.cos(ph), 0))
        top, lo = edges(ph, dz, eye_lo, mask)
        r_prev, z_prev = None, None
        for k in range(P_NV):
            z = top + (lo - top) * k / (P_NV - 1)
            o = Vector((0, P_AXIS_Y, z))
            hit = bvh.ray_cast(o + d * 0.4, -d, 0.45)
            r = (0.4 - hit[3]) if hit[0] is not None else 0.06
            r += P_EASE + P_NOSE[0] * math.exp(-((z - dz - P_NOSE[1]) / P_NOSE[2]) ** 2) * max(0.0, 1 - abs(ph) / P_NOSE[3])
            if r_prev is not None:
                r = max(r, r_prev - P_HANG * (z_prev - z))
            fold = P_FOLD * math.sin(ph * 9 + k * 0.6) * (k / (P_NV - 1))
            r_prev, z_prev = r, z
            G[i, k] = (d.x * (r + fold), P_AXIS_Y + d.y * (r + fold), z)
    # smoothing round the ring (edges too: the man's cheeks left the top row in steps) and down the columns, each time
    # pushed back out of the skin
    for _ in range(P_SETTLE):
        G = 0.5 * G + 0.25 * (np.roll(G, 1, 0) + np.roll(G, -1, 0))
        G[:, 1:-1] = 0.5 * G[:, 1:-1] + 0.25 * (G[:, :-2] + G[:, 2:])
        for i in range(P_NU):
            for k in range(P_NV):
                p = Vector(G[i, k])
                q, n, _, dist = bvh.find_nearest(p)
                if q is not None and (p - q).dot(n) < P_EASE:
                    G[i, k] = q + n * P_EASE
    V = G.reshape(-1, 3)
    F = [(i * P_NV + k, i * P_NV + k + 1, ((i + 1) % P_NU) * P_NV + k + 1, ((i + 1) % P_NU) * P_NV + k)
         for i in range(P_NU) for k in range(P_NV - 1)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(V.tolist(), [], F)
    me.update()
    # outward normals: the first face's normal should point away from the axis
    p0 = me.polygons[0]
    if p0.normal.dot(Vector((p0.center.x, p0.center.y - P_AXIS_Y, 0))) < 0:
        for p in me.polygons:
            p.flip()
    uv = me.uv_layers.new(name="UVMap")
    circ = 2 * math.pi * 0.09
    for p in me.polygons:
        for li in p.loop_indices:
            vi = me.loops[li].vertex_index
            i, k = divmod(vi, P_NV)
            u = i / P_NU
            if i == 0 and any(me.loops[l].vertex_index // P_NV == P_NU - 1 for l in p.loop_indices):
                u = 1.0
            uv.data[li].uv = (u * circ * P_REP, V[vi][2] * P_REP)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    # weights: Head over the jaw, Neck under it, UpperChest on the triangle's tip
    groups = {n: ob.vertex_groups.new(name=n) for n in ("Head", "Neck", "UpperChest")}
    for vi, p in enumerate(V):
        z = p[2] - dz
        w_head = float(smooth(z, 1.405, 1.445))
        w_chest = float(1 - smooth(z, 1.335, 1.385))
        w_neck = max(0.0, 1 - w_head - w_chest)
        for n, w in (("Head", w_head), ("Neck", w_neck), ("UpperChest", w_chest)):
            if w > 0.001:
                groups[n].add([vi], w, "REPLACE")
    sol = ob.modifiers.new("grosor", "SOLIDIFY")
    sol.thickness, sol.offset = P_THICK, 1.0
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier=sol.name)
    for p in ob.data.polygons:
        p.use_smooth = True
    am = ob.modifiers.new("Armature", "ARMATURE")
    am.object = rig
    copy_keys(body, ob)
    return ob


def copy_keys(body, ob):
    """Body keys that move the skin under the bandana: nearest skin vertex delta (face, jaw, weight, bust)."""
    bk = body.data.shape_keys
    if not bk:
        return
    base = np.array([v.co for v in bk.reference_key.data])
    mw = body.matrix_world
    kd = KDTree(len(base))
    for i, c in enumerate(base):
        kd.insert(mw @ Vector(c), i)
    kd.balance()
    V = [ob.matrix_world @ v.co for v in ob.data.vertices]
    near = [kd.find_n(v, 4) for v in V]
    ob.shape_key_add(name="Basis")
    made = 0
    for kb in bk.key_blocks[1:]:
        if kb.name.startswith(FACE_KEYS_SKIP):
            continue
        D = np.array([c.co for c in kb.data]) - base
        dl = np.zeros((len(V), 3))
        for j, nn in enumerate(near):
            ws = np.array([1 / max(d, 1e-4) for _, _, d in nn])
            dl[j] = (ws[:, None] * D[[i for _, i, _ in nn]]).sum(0) / ws.sum()
        if np.abs(dl).max() < KEY_MIN:
            continue
        sk = ob.shape_key_add(name=kb.name)
        for j, v in enumerate(ob.data.vertices):
            sk.data[j].co = v.co + Vector(dl[j])
        made += 1
    print("PANUELO claves", made)


def cloth_mat(name, light=1.0):
    import armadura_peto_placas as pp
    import armadura_tela as at
    import adornos
    from taller import look
    cfg = dict(look.TELAS["lino_fino"])
    sheen = cfg.pop("sheen", 0.0)
    m = pp.pbr_mat(name, dict(at.DECOR_BORDE, col=tuple(c * light for c in (0.86, 0.85, 0.82)), emit=0.0, **cfg), sheen=sheen)
    adornos.wrinkle(m)
    m["rareza"] = "Comun"
    return m


def hood_cape(phi):
    """The bandit's short shoulder cape: even all round, a little longer at the back."""
    return HOOD_CAPE[0] + HOOD_CAPE[1] * math.exp(-((abs(phi) - math.pi) / HOOD_CAPE[2]) ** 2)


def build_hood(body, rig, top, sex):
    """The worn hood of the leather sets (capucha_ligera) in plain cloth, measured over the work tunic; no clasp.
    Its control net is the woman's: for the man it is moved to his Head bone and scaled by his face's width."""
    import banador_f as bf
    import capucha_ligera as ch
    cloth = cloth_mat("bandido_capucha")
    trim, lining = cloth_mat("bandido_capucha_ribete", 0.62), cloth_mat("bandido_capucha_forro", 0.45)
    net, axis = ch.NET.copy(), ch.AXIS.copy()
    _, _, head, half = landmarks(body)
    k = half / HEAD_F[1]
    ch.NET[:, :, :2] *= k
    ch.NET[:, :, 2] = head + (net[:, :, 2] - HEAD_F[0]) * k
    try:
        return ch.build("bandido_capucha_" + sex, body, rig, bf.Skin(body), top, (cloth, trim, lining, cloth, cloth),
                        dict(length=hood_cape, parts=()), True)
    finally:
        ch.NET[:], ch.AXIS[:] = net, axis


# ---------------------------------------------------------------- one bandit
def bandit(seed, sex="f", variant="a"):
    r = random.Random(seed)
    b = variant == "b"
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ARM, "tunica_trabajo_%s.blend" % sex))
    body, rig = bpy.data.objects["humano_" + sex], bpy.data.objects["humano_%s_rig" % sex]
    top = bpy.data.objects["tunica_trabajo_" + sex]
    legs = append("pantalon_corto_f.blend" if sex == "f" else "uniforme_pantalon_m.blend",
                  "pantalon_corto_f" if sex == "f" else "uniforme_pantalon_m", rig)
    # the man has one pair of common boots (cuero_botas_m); boots keep their own leather (each boot seed has its tone: a
    # dye over a honey map came out orange)
    bs = r.randrange(BOOT_SEEDS) if sex == "f" else 0
    boots = append("cuero_botas_comun_s%d_f.blend" % bs, "cuero_botas_comun_s%d_f" % bs, rig) if sex == "f" \
        else append("cuero_botas_m.blend", "cuero_botas_m", rig)
    hood = build_hood(body, rig, top, sex) if b or r.randrange(HOOD_ONE_IN) == 0 else None
    dye(top, r.choice(TUNIC_DYES_B if b else TUNIC_DYES), "s%d" % seed, only="ropa_tunica")
    dye(legs, r.choice(TROUSER_DYES_B if b else TROUSER_DYES), "s%d" % seed)
    if hood:
        dye(hood, r.choice(HOOD_DYES_B if b else HOOD_DYES), "s%d" % seed)
    pan = build_panuelo(body, rig, [top], cloth_mat("bandido_mascara" if b else "bandido_panuelo"), mask=b)
    dye(pan, r.choice(MASK_DYES if b else CLOTH_DYES), "s%d" % seed)
    label = "%s s%d%s%s" % (variant.upper(), seed, " botas %d" % bs if sex == "f" else "", " capucha" if hood and not b else "")
    return body, rig, label


def tiles(seed, label, sex, variant):
    from taller import contexto, entrega
    path = os.path.join(OUT, "bandido_%s_s%d_%s.blend" % (variant, seed, sex))
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=path)
    ctx = contexto.Ctx(sex, kit=path)
    ctx.body.hide_render = False
    entrega.luz()
    out = []
    for name, rz, b, piv, ort in (("frente", 0, 0, 0.52, 1.12), ("tres", -35, 0, 0.52, 1.12), ("perfil", -90, 0, 0.52, 1.12),
                                  ("espalda", 180, 0, 0.52, 1.12), ("cara", -20, 0, 0.88, 0.22), ("b100", -30, 100, 0.52, 1.12)):
        p = os.path.join(OUT, "t_%s%s_s%d_%s.png" % (variant, sex, seed, name))
        entrega.toma(ctx, p, rz, piv, ort, 420, pose="abajo", b=b, altura=1.70 if sex == "f" else 1.80)
        out.append(p)
    return out, label


def export(sex):
    """bandido_panuelo / bandido_mascara / bandido_capucha for one sex, from the saved seed-0 kits (A has the bandana, B the
    mask and the hood), with the seed's dye copies renamed back to the plain material (Unity dyes by seed), the 2K maps
    copied next to the game's FBX."""
    import re
    import shutil
    from taller import entrega
    import armadura_peto_placas as pp
    for var, obj in (("a", "bandido_panuelo"), ("b", "bandido_mascara"), ("b", "bandido_capucha_" + sex)):
        src = os.path.join(OUT, "bandido_%s_s0_%s.blend" % (var, sex))
        bpy.ops.wm.open_mainfile(filepath=src)
        ob = bpy.data.objects[obj]
        for m in ob.data.materials:
            m.name = re.sub(r"_s\d+$", "", m.name.split(".")[0])
        tmp = os.path.join(OUT, "_exportar_%s_%s.blend" % (obj, sex))
        bpy.ops.wm.save_as_mainfile(filepath=tmp)
        nombre = obj if obj.endswith("_" + sex) else obj + "_" + sex
        entrega.exportar(tmp, obj, nombre, "bandido_")
    tex = os.path.join(entrega.GAME, "texturas")
    for f in os.listdir(pp.MAPS):
        if f.startswith("bandido_") and f.endswith(".png"):
            shutil.copyfile(os.path.join(pp.MAPS, f), os.path.join(tex, f))
            print("MAPA", f)


if __name__ == "__main__":
    if "export" in ARGS:
        export(args()[1])
        sys.exit(0)
    rows, labels = [], []
    seeds, sex, var = args()
    for s in seeds:
        body, rig, label = bandit(s, sex, var)
        t, label = tiles(s, label, sex, var)
        rows.append(t)
        labels.append([label, "tres cuartos", "perfil", "espalda", "cara", "busto 100" if sex == "f" else "pesado"])
        print("HECHO", label)
    with open(os.path.join(OUT, "filas_%s_%s.txt" % (var, sex)), "w", encoding="utf-8") as f:
        for t, l in zip(rows, labels):
            f.write("|".join(t) + "\t" + "|".join(l) + "\n")
