"""The guild master's work tunic for humano_m and, with "mujer", humano_f (the same clothes, author 2026-11-27).
Woman: over the bust sizes the loose cloth goes out with the torso hull and falls from the tip; the other creator
keys follow the skin. For the man (author 2026-11-27: the painted clothes looked bad, "usa alguna ropa
casual vroid masculina"; then "muy moderna la capucha"): VRoid HairSample_Male's hoodie without hood, drawstrings nor
painted pockets, with a leather belt and pouches. Aligned bone by bone (tela_base.import_source), out of the skin, with
VRoid's own shape, weights and UVs; its painted texture turned grey with a 2k linen weave baked in
so the game tints it. No cloth run: fitting it to
the skin like the school vest turned the loose sleeves into lumps with flaps at the armpits. Common.

    blender --background --factory-startup --python ropa_tunica_trabajo.py [-- mujer nosheet]

Out: salida/Armaduras/tunica_trabajo_{m,f}.blend, salida/Armaduras/texturas/ropa_tunica_trabajo_{base,ms,nor}.png,
docs/galeria/personajes/tunica_trabajo_{m,f}.png. Export: uniforme_exportar.py -- tunica_trabajo_f
"""
import os
import struct
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import adornos as ad  # noqa: E402

import armadura_peto_placas as pp  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_piernas as al  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_peto as fp  # noqa: E402
import femenina_venda as fvd  # noqa: E402  (section_map, LIMB)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402
import tela_base as tb  # noqa: E402

MALE = "mujer" not in sys.argv
NAME = "tunica_trabajo_" + ("m" if MALE else "f")
MAT = "ropa_tunica_trabajo"             # material and map names (ArmourImport row)
# the weave baked over VRoid's painted map, in its UVs: Poly Haven 2k linen, tiles per metre, how much its colour
# shows, its roughness range; normal strength is ArmourImport's (the same number here)
WEAVE = dict(src="rough_linen", rep=5.0, mix=0.45, rough=(0.80, 1.0), nor=1.2)
tb.SRC = os.path.join(DIR, "descargas", "vroid_cc0", "HairSample_Male.vrm")
tb.SRC_MAT = "Tops"
if MALE:
    tb.use_male()
H = 1.0 if MALE else tb.NECK_F / tb.NECK_M     # the sheet's close-up heights are the man's
TILES = os.path.join(ap.OUT, "_tiles_" + NAME)
FRAME = (1.17 * tb.ZK, 0.80 * tb.ZK)    # sheet tiles: pivot z, ortho scale
COLOUR = (0.20, 0.30, 0.55)             # sRGB, the guild's blue (GarmentStyles "Camisa de trabajador")
EASE = 0.005                            # m: least distance over the skin
SPREAD = 4                              # rounds of neighbour smoothing of the push out of the skin
SEW = 0.025                             # m: sleeve rim vertices this near the body rim are welded onto it
# VRoid UV boxes (u0, u1, v0, v1; v from the top) of what makes it a hoodie: hood and drawstrings
MODERN = ((0.295, 0.705, 0.0, 0.42), (0.23, 0.77, 0.0, 0.1565),     # hood, its base and tips (the sleeve tops start at .157)
          (0.340, 0.362, 0.42, 0.63), (0.638, 0.660, 0.42, 0.63))     # drawstrings
MODERN_FACES = 454 + 164 + 35 + 35    # their triangles in the source (the base read as a sailor collar)
# the pocket flaps stay (they close slits in the body) and are painted as plain cloth
FLAPS = ((0.300, 0.343, 0.49, 0.63), (0.657, 0.700, 0.49, 0.63))
POCKETS = (((562, 1068), (513, 1207)), ((838, 1068), (887, 1207)))     # painted pocket slits, on a 1400 px map
POCKET_HALF = 18                        # px of 1400 each side of a slit painted over
# woman, arms down: the front underside of each sleeve sinks into the side of her chest and the skin shows through.
# What is nearer the torso skin than `ease` there (posed z and |x| inside the box, front) goes out, `rounds` times
PIT = dict(z=(1.15, 1.34), x=0.17, ease=0.008, rounds=3, spread=3)
BELT = dict(z=1.0 if MALE else 1.05, pouches=(2.35, -2.35))  # at the waist (x ZK), pouches behind the hands (rad)
# a belt cinches (author 2026-11-27: "el cinto no hace su trabajo de cinto"): the cloth goes in to `slack` over the
# skin along the band (+-`half`), blousing back out over `up` above it and `down` below; `gathers` folds of `fold` m
CINCH = dict(slack=0.017, half=0.024, up=0.13, down=0.17, gathers=26, fold=0.004, hips=0.92, over=0.007)
# the trousers worn under it, built before this: the cinched cloth stays `over` outside them (they showed through)
UNDER = "uniforme_pantalon_m" if MALE else "pantalon_corto_f"
# woman: heights of the torso hull that grows with the bust, how fast the cloth may take in under it (m per m of
# height: it falls from the tip), the fade under the neck, the least distance over the grown hull and smoothing
BUST = dict(z=(0.90, 1.36), fall=0.35, fade=(1.30, 1.36), ease=0.006, spread=4)


def source_weights():
    """VRoid bone name -> our humanoid bone name (secondary bones go to their nearest humanoid parent)."""
    j = pv.read_gltf_json(tb.SRC)
    nodes = j["nodes"]
    human = {h["node"]: h["bone"][0].upper() + h["bone"][1:] for h in j["extensions"]["VRM"]["humanoid"]["humanBones"]}
    parent = {c: i for i, n in enumerate(nodes) for c in n.get("children", ())}
    out = {}
    for i, n in enumerate(nodes):
        k = i
        while k is not None and k not in human:
            k = parent.get(k)
        if k is not None:
            out[n.get("name", "")] = human[k]
    return out


def strip(g):
    """No hood nor drawstrings (author: too modern): their faces by where they lie on VRoid's UVs."""
    bm = bmesh.new()
    bm.from_mesh(g.data)
    uv = bm.loops.layers.uv.active
    drop = []
    for f in bm.faces:
        c = sum((x[uv].uv for x in f.loops), Vector((0.0, 0.0))) / len(f.loops)
        if any(u0 < c.x < u1 and v0 < 1 - c.y < v1 for u0, u1, v0, v1 in MODERN):
            drop.append(f)
    assert len(drop) == MODERN_FACES, "hood and strings: %d faces, expected %d" % (len(drop), MODERN_FACES)
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(g.data)
    bm.free()


def bust_keys(body, ob):
    """The bust chain on loose cloth: each torso vertex goes out by what the body's section hull grows at its height and
    angle (at least to `ease` over the grown hull), and under the bust the hull takes in no faster than `fall`: the
    cloth hangs from the tip instead of hugging each breast."""
    kb = body.data.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    limb = {g.index for g in body.vertex_groups if any(k in g.name for k in fvd.LIMB)}
    keep = np.array([sum(x.weight for x in v.groups if x.group in limb) < 0.5 for v in body.data.vertices])
    keep &= np.abs(P0[:, 0]) < tb.ARM_X
    E = np.array([e.vertices[:] for e in body.data.edges])
    zs = np.arange(BUST["z"][0], BUST["z"][1], tb.ROW_DZ)
    ts = np.linspace(-np.pi, np.pi, tb.NT, endpoint=False)

    def hull(P):
        R = fvd.section_map(P, keep, zs, ts, E)
        for i in range(len(R) - 2, -1, -1):
            R[i] = np.maximum(R[i], R[i + 1] - BUST["fall"] * tb.ROW_DZ)
        return R

    G = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    ax = np.array(pp.AXIS)
    xy = G[:, :2] - ax
    r = np.linalg.norm(xy, axis=1)
    u = xy / np.maximum(r, 1e-6)[:, None]
    t = np.arctan2(xy[:, 0], -xy[:, 1])
    arm = {g.index for g in ob.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    torso = np.array([sum(x.weight for x in v.groups if x.group in arm) < 0.5 for v in ob.data.vertices])
    zi = np.clip((G[:, 2] - zs[0]) / tb.ROW_DZ, 0, len(zs) - 1.001)
    z0, fz = zi.astype(int), zi - zi.astype(int)
    ti = ((t - ts[0]) / (ts[1] - ts[0])) % tb.NT
    t0, ft = ti.astype(int), ti - ti.astype(int)
    t1 = (t0 + 1) % tb.NT

    def at(R):
        a = R[z0, t0] * (1 - ft) + R[z0, t1] * ft
        b = R[z0 + 1, t0] * (1 - ft) + R[z0 + 1, t1] * ft
        return a * (1 - fz) + b * fz

    zb = BELT["z"] * tb.ZK     # the belt holds the cloth: the bust's fall ends on it (it stuck out under it as a tongue)
    fade = tb.smoothstep(zb, zb + 0.09, G[:, 2]) * (1 - tb.smoothstep(BUST["fade"][0], BUST["fade"][1], G[:, 2])) * torso
    nbr = [[] for _ in G]
    for e in ob.data.edges:
        a, b = e.vertices
        nbr[a].append(b)
        nbr[b].append(a)
    R0 = at(hull(P0))
    for n in tb.CHAIN:
        Rn = at(hull(np.array([v.co for v in kb[n].data])))
        grow = Rn - R0
        need = np.where(grow > 0.001, np.maximum(grow, Rn + BUST["ease"] - r), 0.0) * fade
        out = need.copy()
        for _ in range(BUST["spread"]):
            out = np.maximum(need, np.array([out[k].mean() if k else 0.0 for k in nbr]) * fade)
        Q = G.copy()
        Q[:, :2] += u * out[:, None]
        k = ob.shape_key_add(name=n, from_mix=False)
        k.data.foreach_set("co", Q.ravel())
        k.value = 0.0
        print("busto %-10s: la tela sale hasta %.0f mm" % (n, 1000 * out.max()))


def under_points():
    """Points and edges of the trousers; opens their file, so call it before the body is opened."""
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ap.OUT, UNDER + ".blend"))
    o = bpy.data.objects[UNDER]
    return (np.array([o.matrix_world @ p.co for p in o.data.shape_keys.key_blocks[0].data]),
            np.array([e.vertices[:] for e in o.data.edges]))


def cinch(body, ob, under, key=None):
    """The cloth under and around the belt, drawn in to the body of that shape (base, or the bust size `key`), with
    small gathers either side of the band. Only ever inward but for the folds."""
    zb = BELT["z"] * tb.ZK
    kb = body.data.shape_keys.key_blocks
    P = np.array([v.co for v in kb[key or 0].data])
    limb = {g.index for g in body.vertex_groups if any(k in g.name for k in fvd.LIMB)}
    keep = np.array([sum(x.weight for x in v.groups if x.group in limb) < 0.5 for v in body.data.vertices])
    keep &= np.abs(P[:, 0]) < tb.ARM_X
    E = np.array([e.vertices[:] for e in body.data.edges])
    # no torso section under the hips (x ZK): lower cloth takes the hips' one
    zs = np.arange(max(zb - CINCH["down"] - 0.02, CINCH["hips"] * tb.ZK), zb + CINCH["up"] + 0.02, tb.ROW_DZ)
    ts = np.linspace(-np.pi, np.pi, tb.NT, endpoint=False)
    R = fvd.section_map(P, keep, zs, ts, E)

    data = ob.data.shape_keys.key_blocks[key].data if key else ob.data.vertices
    G = np.array([v.co for v in data])
    ax = np.array(pp.AXIS)
    xy = G[:, :2] - ax
    r = np.linalg.norm(xy, axis=1)
    u = xy / np.maximum(r, 1e-6)[:, None]
    t = np.arctan2(xy[:, 0], -xy[:, 1])
    arm = {g.index for g in ob.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    torso = np.array([sum(x.weight for x in v.groups if x.group in arm) < 0.5 for v in ob.data.vertices])
    ti = ((t - ts[0]) / (ts[1] - ts[0])) % tb.NT
    t0, ft = ti.astype(int), ti - ti.astype(int)
    t1 = (t0 + 1) % tb.NT

    def at(R, z):
        zi = np.clip((G[:, 2] - z[0]) / tb.ROW_DZ, 0, len(z) - 1.001)
        z0, fz = zi.astype(int), zi - zi.astype(int)
        return (R[z0, t0] * (1 - ft) + R[z0, t1] * ft) * (1 - fz) + (R[z0 + 1, t0] * (1 - ft) + R[z0 + 1, t1] * ft) * fz

    Pu, Eu = under
    zu = np.arange(zb - CINCH["down"] - 0.02, zb + CINCH["up"] + 0.02, tb.ROW_DZ)
    Ru = np.zeros((len(zu), len(ts)))
    worn = zu < Pu[:, 2].max() - 0.003      # above the waistband there is nothing under the cloth but skin
    Ru[worn] = fvd.section_map(Pu, np.ones(len(Pu), bool), zu[worn], ts, Eu)
    floor = np.maximum(at(R, zs) + CINCH["slack"], at(Ru, zu) + CINCH["over"])

    dz = G[:, 2] - zb
    span = np.where(dz > 0, CINCH["up"], CINCH["down"])
    w = (1 - tb.smoothstep(CINCH["half"], span, np.abs(dz))) * torso
    loose = np.maximum(0.0, r - floor)
    # folds only where there is cloth to gather, just off the band
    off = np.clip((np.abs(dz) - CINCH["half"]) / 0.02, 0.0, 1.0) * w
    fold = CINCH["fold"] * np.sin(CINCH["gathers"] * t + 40.0 * dz) * off * np.clip(loose / 0.02, 0.0, 1.0)
    new = r - w * loose + fold
    Q = G.copy()
    Q[:, :2] = ax + u * new[:, None]
    data.foreach_set("co", Q.ravel())
    ob.data.update()
    print("cinto %-10s: la tela entra hasta %.0f mm" % (key or "base", 1000 * (w * loose).max()))


def sew_armholes(g):
    """The sleeves are islands of their own: each sleeve rim vertex is welded onto the body rim next to it (aligned bone
    by bone the two rims part, and with the arms down a slit showed at the armpit)."""
    bm = bmesh.new()
    bm.from_mesh(g.data)
    islands, seen = [], set()
    for v0 in bm.verts:
        if v0 in seen:
            continue
        seen.add(v0)
        stack, isl = [v0], []
        while stack:
            v = stack.pop()
            isl.append(v)
            for e in v.link_edges:
                o = e.other_vert(v)
                if o not in seen:
                    seen.add(o)
                    stack.append(o)
        islands.append(isl)
    torso = max(islands, key=len)
    rim = [v for v in torso if v.is_boundary]
    tree = KDTree(len(rim))
    for i, v in enumerate(rim):
        tree.insert(v.co, i)
    tree.balance()
    weld, gaps = {}, []
    for isl in islands:
        if isl is torso or abs(sum(v.co.x for v in isl) / len(isl)) < 0.2:      # sleeves only
            continue
        for v in isl:
            if v.is_boundary:
                _, i, d = tree.find(v.co)
                if d < SEW:
                    weld[v] = rim[i]
                    gaps.append(d)
    assert gaps, "no sleeve rim within %.0f mm of the body" % (SEW * 1000)
    print("sisas: %d vertices de las mangas cosidos al cuerpo (hueco mediano %.1f mm, max %.1f)" % (
        len(weld), 1000 * np.median(gaps), 1000 * max(gaps)))
    bmesh.ops.weld_verts(bm, targetmap=weld)
    bm.to_mesh(g.data)
    bm.free()


def clear_armpits(body, rig, ob, key=None):
    """Arms down, the cloth that sinks into the side of the chest goes out of the skin: found in the posed shape and
    brought back to the rest shape through each vertex's own bones. With `key` (a bust size), on that key of both."""
    me = ob.data
    names = [g.name for g in ob.vertex_groups]
    arm = {g.index for g in body.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    share = [sum(x.weight for x in v.groups if x.group in arm) for v in body.data.vertices]
    nbr = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        nbr[a].append(b)
        nbr[b].append(a)
    keyed = [o.data.shape_keys.key_blocks[key] for o in (body, ob)] if key else []
    for k in keyed:
        k.value = 1.0
    for _ in range(PIT["rounds"]):
        pg.reset_pose(rig)
        fp.arms_down(rig, 1.0)
        bpy.context.view_layer.update()
        bvh, nrm = tb.ab.tree(body, lambda vs: sum(share[i] for i in vs) / len(vs) < 0.5, normals=True)
        M = {n: (rig.pose.bones[n].matrix @ rig.data.bones[n].matrix_local.inverted()).to_3x3() for n in names}
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        posed = [v.co.copy() for v in ev.to_mesh().vertices]
        ev.to_mesh_clear()
        move = np.zeros((len(posed), 3))
        for i, q in enumerate(posed):
            if not (PIT["z"][0] < q.z < PIT["z"][1] and abs(q.x) < PIT["x"] and q.y < 0.0):
                continue
            loc, _, j, _ = bvh.find_nearest(q, 0.03)
            if loc is None:
                continue
            d = (q - loc).dot(nrm[j])
            if d < PIT["ease"]:
                blend = Matrix(((0, 0, 0), (0, 0, 0), (0, 0, 0)))
                for g in me.vertices[i].groups:
                    blend += M[names[g.group]] * g.weight
                move[i] = blend.inverted_safe() @ (nrm[j] * (PIT["ease"] - d))
        hit = np.linalg.norm(move, axis=1) > 0
        out = move.copy()
        for _ in range(PIT["spread"]):
            avg = np.array([out[k].mean(0) if k else out[0] * 0 for k in nbr])
            out = np.where(hit[:, None], move, avg)
        for v, d in zip(keyed[1].data if key else me.vertices, out):
            v.co += Vector(d)
        me.update()
        print("axila %s: %d vertices sacados del pecho (max %.1f mm)" % (key or "base", hit.sum(),
                                                                       1000 * np.linalg.norm(move, axis=1).max()))
    for k in keyed:
        k.value = 0.0
    pg.reset_pose(rig)


def build(body, rig, under):
    g = tb.import_source(rig, back_weld=0.0)[0]
    strip(g)
    sew_armholes(g)
    ob = tb.split_skirt(g, dict(tb.ST, skirt=False, tie_faces=1, subdiv=1))[0]
    ob.name = ob.data.name = NAME
    me = ob.data
    kb = body.data.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    body.data.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in body.data.loop_triangles])

    # out of the skin, the push spread to the neighbours so it leaves no spikes
    X = np.array([v.co for v in me.vertices])
    tri, bary, d = tb.bary_bind(X, P0, T)
    N = (tb.vnormals(P0, T)[tri] * bary[:, :, None]).sum(1)
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
    need = np.where(d > -0.04, np.maximum(0.0, EASE - d), 0.0)
    push = need.copy()
    nbr = [[] for _ in X]
    for e in me.edges:
        a, b = e.vertices
        nbr[a].append(b)
        nbr[b].append(a)
    for _ in range(SPREAD):
        push = np.maximum(need, np.array([push[n].mean() if n else 0.0 for n in nbr]))
    X += N * push[:, None]
    me.vertices.foreach_set("co", X.ravel())
    me.update()
    print("fuera de la piel: %d vertices (max %.1f mm)" % ((need > 0).sum(), 1000 * need.max()))

    # VRoid's own weights, renamed to our bones, at most 4 (book §6)
    to = source_weights()
    names = [vg.name for vg in ob.vertex_groups]
    bones = [vg.name for vg in body.vertex_groups]
    col = {b: i for i, b in enumerate(bones)}
    W = np.zeros((len(X), len(bones)))
    for v in me.vertices:
        for x in v.groups:
            b = to.get(names[x.group])
            if b in col:
                W[v.index, col[b]] += x.weight
    assert (W.sum(1) > 0).all(), "vertices without weight: %d" % (W.sum(1) == 0).sum()
    if not MALE:    # the bust bones as in the skin under: the cloth moves with the bust spring instead of letting it through
        BW = np.zeros((len(P0), len(bones)))
        for v in body.data.vertices:
            for x in v.groups:
                BW[v.index, x.group] = x.weight
        bust = [i for i, b in enumerate(bones) if "Bust" in b]
        S = (BW[tri] * bary[:, :, None]).sum(1)[:, bust]
        W *= ((1 - S.sum(1)) / W.sum(1))[:, None]
        W[:, bust] += S
    np.put_along_axis(W, np.argsort(W, 1)[:, :-tb.MAX_BONES], 0.0, 1)
    W /= W.sum(1)[:, None]
    W[W < 1e-3] = 0.0
    W /= W.sum(1)[:, None]
    for lay in range(len(ob.vertex_groups)):
        ob.vertex_groups.remove(ob.vertex_groups[0])
    for j, b in enumerate(bones):
        ix = np.where(W[:, j] > 0)[0]
        if len(ix):
            vg = ob.vertex_groups.new(name=b)
            for i in ix:
                vg.add([int(i)], float(W[i, j]), "REPLACE")
    print("huesos: %s" % [vg.name for vg in ob.vertex_groups])

    for p in me.polygons:
        p.use_smooth = True
        p.material_index = 0
    ob.parent = rig
    ob.modifiers.clear()
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    if not MALE:
        clear_armpits(body, rig, ob)
    cinch(body, ob, under)  # before the keys are made: they start from the cinched cloth
    skip = set(tb.CHAIN) | set(pv.NIPPLE_KEYS.values()) | {"Bust_Big", "Bust_Lift"}
    keys = [k.name for k in kb[1:] if k.name not in skip]
    tb.bary_keys(ob, body, keys)
    fp.smooth_keys(ob, names=keys)     # far from the skin, neighbours bind to arm or torso: the keys stepped
    if not MALE:
        bust_keys(body, ob)
        for n in tb.CHAIN[1:]:      # the small bust hides under the loose cloth
            clear_armpits(body, rig, ob, n)
            cinch(body, ob, under, n)   # the bust's fall pushed the waist out again
    ob["rareza"] = tb.RARITY
    ob["pezon"] = 0.0
    print("%s: %d verts, %d faces, %d keys" % (NAME, len(me.vertices), len(me.polygons), len(me.shape_keys.key_blocks)))
    return ob


def source_texture():
    """PNG bytes of the hoodie's base colour inside the VRM."""
    data = open(tb.SRC, "rb").read()
    n = struct.unpack_from("<I", data, 12)[0]
    g = pv.read_gltf_json(tb.SRC)
    mat = next(m for m in g["materials"] if tb.SRC_MAT in m["name"])
    img = g["images"][g["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]
    view = g["bufferViews"][img["bufferView"]]
    start = 20 + n + 8 + view.get("byteOffset", 0)
    return data[start:start + view["byteLength"]]


def weave_map(kind, color, size, tiles):
    """A Poly Haven 2k map tiled `tiles` times across a size x size image (area-averaged down first: no moire)."""
    a, _ = pp._pixels("%s_%s_2k.jpg" % (WEAVE["src"], kind), color)
    step = min(a.shape[:2]) // max(8, int(round(size / tiles)))     # source pixels per output pixel of one tile
    if step > 1:        # the scans are not square: each side on its own
        h, w = a.shape[0] // step, a.shape[1] // step
        a = a[:h * step, :w * step].reshape(h, step, w, step, 4).mean((1, 3))
    i, j = (((np.arange(size) * tiles / size) % 1.0 * n).astype(int) for n in a.shape[:2])
    return a[np.ix_(i, j)]


def uv_metres(me):
    """Metres of surface per UV unit (area-weighted over the garment)."""
    uv = me.uv_layers.active.data
    a3 = auv = 0.0
    for p in me.polygons:
        q = [uv[i].uv for i in p.loop_indices]
        auv += abs(sum(q[i].x * q[i - 1].y - q[i - 1].x * q[i].y for i in range(len(q)))) / 2
        a3 += p.area
    return (a3 / auv) ** 0.5


def maps(me):
    """The garment's three 2k maps for Blender and Unity: VRoid's painting as grey (its brightest common value =
    white) times the linen's own variation, the linen's normal and smoothness tiled at their real size."""
    tex = os.path.join(ap.OUT, "texturas")
    os.makedirs(tex, exist_ok=True)
    raw = os.path.join(tex, "_" + NAME + "_origen.png")
    open(raw, "wb").write(source_texture())
    src = bpy.data.images.load(raw)
    w, h = src.size
    assert w == h == 2048, (w, h)
    px = np.empty(w * h * 4, np.float32)
    src.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    bpy.data.images.remove(src)
    os.remove(raw)
    img = px[..., :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    img = np.clip(img / np.percentile(img, 95), 0.0, 1.0)
    k = w / 1400.0
    for (x0, y0), (x1, y1) in POCKETS:      # paint the slits over with the cloth either side, row by row
        for y in range(int((y0 - 14) * k), int((y1 + 12) * k)):
            cx = (x0 + (x1 - x0) * np.clip((y / k - y0) / (y1 - y0), 0.0, 1.0)) * k
            a, b = int(cx - POCKET_HALF * k), int(cx + POCKET_HALF * k)
            row = h - 1 - y     # Blender's rows run bottom-up
            img[row, a:b] = np.linspace(img[row, a - 2], img[row, b + 2], b - a)
    cloth = np.median(img[int(0.20 * h):int(0.30 * h), int(0.45 * w):int(0.55 * w)])     # the belly (rows bottom-up)
    for u0, u1, v0, v1 in FLAPS:
        img[int((1 - v1) * h):int((1 - v0) * h), int(u0 * w):int(u1 * w)] = cloth
    tiles = WEAVE["rep"] * uv_metres(me)
    alb = weave_map("albedo", False, w, tiles)[..., :3].mean(2)
    img = np.clip(img * (1 + WEAVE["mix"] * (alb / alb.mean() - 1)), 0.0, 1.0)
    rough = weave_map("rough", False, w, tiles)[..., 0]
    lo, hi = WEAVE["rough"]
    ms = np.zeros((h, w, 4), np.float32)
    ms[..., 3] = 1.0 - (lo + (hi - lo) * rough)
    nor = weave_map("nor_gl", False, w, tiles)
    out = {k_: os.path.join(tex, "%s_%s.png" % (MAT, k_)) for k_ in ("base", "ms", "nor")}
    pp._save(np.dstack([img, img, img, np.ones_like(img)]), (w, h), out["base"], True)
    pp._save(ms, (w, h), out["ms"], False)
    pp._save(np.dstack([nor[..., :3], np.ones_like(img)]), (w, h), out["nor"], False)
    print("texturas 2k: trama %s, %.1f repeticiones por mapa" % (WEAVE["src"], tiles))
    return out


def finish(ob):
    """One material: the grey map times the garment colour, with the weave's normal and roughness."""
    out = maps(ob.data)
    mat = bpy.data.materials.new(MAT)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = {}
    for k_, path in out.items():
        t = tex[k_] = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(path, check_existing=True)
        t.image.colorspace_settings.name = "sRGB" if k_ == "base" else "Non-Color"
        t.image.alpha_mode = "CHANNEL_PACKED"
    mul = nt.nodes.new("ShaderNodeVectorMath")
    mul.operation = "MULTIPLY"
    mul.inputs[1].default_value = [((c + 0.055) / 1.055) ** 2.4 for c in COLOUR]
    nt.links.new(tex["base"].outputs["Color"], mul.inputs[0])
    nt.links.new(mul.outputs[0], bsdf.inputs["Base Color"])
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation, inv.inputs[0].default_value = "SUBTRACT", 1.0
    nt.links.new(tex["ms"].outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nm.inputs["Strength"].default_value = WEAVE["nor"]
    nt.links.new(tex["nor"].outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    assert ob.data.uv_layers, "the source UVs did not survive the build"


def leather_belt(ob):
    """The belt and pouches of adornos.py with leather UVs in metres (the child joins with none: one flat texel) and a
    steel buckle."""
    n0 = len(ob.data.vertices)
    ad.BELT.update(BELT)
    ad.belt(ob)
    me = ob.data
    me.materials.append(pp.soft_mat("acero"))
    steel = len(me.materials) - 1
    first = n0 + 4 * ad.BELT["n"]      # the band's vertices, then the buckle's box
    P = [v.co for v in me.vertices]
    uv = me.uv_layers.active.data
    faces = 0
    for p in me.polygons:
        if min(p.vertices) < n0:
            continue
        if first <= min(p.vertices) < first + 8:
            p.material_index = steel
        a = max(range(3), key=lambda i: abs(p.normal[i]))
        i, j = [x for x in range(3) if x != a]
        for li in p.loop_indices:
            q = P[me.loops[li].vertex_index]
            uv[li].uv = (q[i], q[j])
        faces += 1
    print("cinturon: %d caras con UV de cuero, hebilla de acero" % faces)


POSES = [("brazos abajo", fp.arms_down), ("paso", al.pose_walk), ("guardia", fb.pose_guard)]


def measure(body, rig, ob):
    arm = {g.index for g in ob.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    torso = np.array([sum(x.weight for x in v.groups if x.group in arm) < 0.5 for v in ob.data.vertices])
    shapes = [n for n in ("Hips_Wide", "Waist_Wide", "Belly_Big", "Weight_Heavy", "Shoulders_Wide", "Muscle_High")
              if n in ob.data.shape_keys.key_blocks]
    for lab, fn in [("T", None)] + POSES:
        pg.reset_pose(rig)
        if fn:
            fn(rig, tb.kpose())
        for bar, n in [(b, None) for b in tb.BAR] + [(0, n) for n in shapes]:
            tb.set_bar(body, ob, bar, 0.0)
            for o in (body, ob):
                if n:
                    o.data.shape_keys.key_blocks[n].value = 1.0
            bpy.context.view_layer.update()
            k, mm = tb.inside(body, ob, torso)
            print("MEDIDA %-12s busto %3d %-14s: %4d vertices del torso dentro del cuerpo (max %.1f mm)" % (
                lab, bar, n or "-", k, mm))
            for o in (body, ob):
                if n:
                    o.data.shape_keys.key_blocks[n].value = 0.0
    pg.reset_pose(rig)


def sheet(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    views = (("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180))
    rows = []
    for j, (lab, fn) in enumerate([("T", None)] + POSES):
        pg.reset_pose(rig)
        if fn:
            fn(rig, tb.kpose())
        rows.append([ap.tile(rig, rz, "%s %s" % (lab, v), os.path.join(TILES, "r%d_%d.png" % (j, i)), *FRAME)
                     for i, (v, rz) in enumerate(views)])
    pg.reset_pose(rig)
    fp.arms_down(rig, tb.kpose())
    for bar in [b for b in tb.BAR if b]:       # the woman's bust sizes
        tb.set_bar(body, ob, bar, 0.0)
        rows.append([ap.tile(rig, rz, "busto %d %s" % (bar, v), os.path.join(TILES, "b%d_%d.png" % (bar, i)), *FRAME)
                     for i, (v, rz) in enumerate(views)])
    tb.set_bar(body, ob, 0, 0.0)
    rows.append([ap.tile(rig, rz, v, os.path.join(TILES, "c_%d.png" % i), z * H, ortho)
                 for i, (v, rz, z, ortho) in enumerate((("cuello", 0, 1.44, 0.42), ("cuello atras", 180, 1.44, 0.42),
                                                        ("cinturon", -35, 1.05, 0.60), ("cinturon atras", 145, 1.05, 0.60)))])
    pg.stitch(rows, os.path.join(pg.GAL, NAME + ".png"))
    if "axila" in sys.argv:      # diagnosis: the armpit side-on, with and without the body (a hole or skin through)
        close = []
        for hide in (False, True):
            body.hide_render = hide
            close += [ap.tile(rig, rz, "axila %d %s" % (rz, "sin cuerpo" if hide else ""),
                              os.path.join(TILES, "a%d_%d.png" % (hide, rz)), 1.28 * H, 0.36) for rz in (-90, -65)]
        pg.stitch([close], os.path.join(TILES, "axila.png"))
        body.hide_render = False
    pg.reset_pose(rig)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sys.stdout.reconfigure(line_buffering=True)
    under = under_points()
    body, rig = pg.open_sex(tb.SEX)
    ob = build(body, rig, under)
    finish(ob)
    leather_belt(ob)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    measure(body, rig, ob)
    if "nosheet" not in args:
        sheet(body, rig, ob)
