"""Decorations on a cloth garment from tela_base.py (author 2026-11-25: parts of another cloth or colour are "child"
pieces of the cloth, so they move with it as one; book §19):
- trim: a band of the garment's own faces along chosen edges (hem and slits, bell cuffs, collar, keyhole) gets a
  second material. On the parts Unity Cloth moves (hem, cuffs) only the same mesh moves with the simulation.
- cord: a braided cord around the hips with a knot and two tassels hanging over the skirt, built from the garment's
  section on every shape key (it follows the bust tent), joined into the garment (ring and knot fixed to Hips, the
  tassels free toward the ends: `libre`).
- brooch: a small metal disc on the front of the collar, following the collar vertex on every key.
"""
import math

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

import armadura_peto_placas as pp
import armadura_tela as at
import femenina_venda as fvd
import tela_base as tb

CORD = dict(z=0.93, front_drop=0.02, gap=0.004, r=0.005, sides=8, n=120,
            knot_t=1.05,          # rad from the front toward the left hip
            knot_r=0.011, tassel_len=0.24, tassel_r=0.0035, tassel_gap=0.07, brush=(0.006, 0.012, 0.06))
BROOCH = dict(z=1.405, r=0.011, h=0.003, sides=20)
TRIM_RINGS = dict(ruedo=1, puno=1, cuello=4, ojo=3)
PLACKET = 0.016              # m half width of the placket's band of skirt faces (its columns are ~2 cm)     # face rings from the edge (skirt rows ~2 cm, bodice ~4 mm)


def _tree(P):
    t = KDTree(len(P))
    for i, x in enumerate(P):
        t.insert(x, i)
    t.balance()
    return t


def trim(ob, edges, colour):
    """Second material on the faces within a few face rings of the chosen boundary edges: 'ruedo' (hem and slits),
    'puno' (bell cuffs), 'cuello' (collar top), 'ojo' (keyhole), 'frente' (a placket
    down the front centre), 'doble' (a second, thinner stripe inside the hem and cuff ones). Rings, not a distance:
    the skirt columns widen down the skirt and a distance band took one column or two (steps along the slits)."""
    me = ob.data
    nf, nk = ob["n_cuerpo"], ob["n_falda"]
    P = np.array([v.co for v in (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices)])
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    bnd = np.array([v.is_boundary for v in bm.verts])
    i = np.arange(len(P))
    picks = []
    if "ruedo" in edges:
        picks.append((bnd & (i >= nf) & (i < nk) & (P[:, 2] < P[nf:nk, 2].max() - 0.05), TRIM_RINGS["ruedo"]))
    if "puno" in edges:
        cone = i >= nk
        picks.append((bnd & cone & (np.abs(P[:, 0]) > np.abs(P[cone, 0]).max() - 0.10), TRIM_RINGS["puno"]))
    if "ojo" in edges:
        picks.append((bnd & (i < nf) & (P[:, 2] > 1.25 * tb.ZK) & (P[:, 2] < 1.40 * tb.ZK) & (np.abs(P[:, 0]) < 0.05) & (P[:, 1] < 0),
                      TRIM_RINGS["ojo"]))
    faces = set()
    for pick, rings in picks:
        front = {bm.verts[int(k)] for k in np.where(pick)[0]}
        seen = set()
        for r in range(rings + (2 if "doble" in edges and rings == 1 else 0)):
            ring = {f for v in front for f in v.link_faces} - seen
            seen |= ring
            if r != 1:            # 'doble': ring 2 is the gap between the two stripes
                faces |= ring
            front = {v for f in ring for v in f.verts}
    if "frente" in edges:
        ay = pp.AXIS[1]
        for f in bm.faces:
            c = f.calc_center_median()
            if nf <= f.verts[0].index < nk and abs(c.x) < PLACKET and c.y < ay:     # the skirt (bodice: placket())
                faces.add(f)
    base = me.materials[0]
    name = base.name + "_ribete"
    mat = pp.pbr_mat(name, dict(at.DECOR_BORDE, col=colour, emit=0.0, **tb.ST["fabric"]), sheen=at.SHEEN)
    me.materials.append(mat)
    k = len(me.materials) - 1
    idx = {f.index for f in faces}
    bm.free()
    for p in me.polygons:
        if p.index in idx:
            p.material_index = k
    print("ribete %s: %d caras" % ("+".join(edges), len(idx)))


def _section(Q, z, ts, dz=0.012, xmax=0.35):
    """Hull radius of the garment section at height z (skirt and bodice only; `xmax` keeps the arms out up high)."""
    m = (np.abs(Q[:, 2] - z) < dz) & (np.abs(Q[:, 0]) < xmax)
    ax = np.array(pp.AXIS)
    return fvd.hull_radius(Q[m, :2] - ax, ts)


def _tube(path, r, sides, out):
    """Ring of `sides` points around each path point (frame: tangent, `out` normal)."""
    V = []
    for k, p in enumerate(path):
        a, b = path[max(k - 1, 0)], path[min(k + 1, len(path) - 1)]
        T = (b - a) / max(np.linalg.norm(b - a), 1e-9)
        N = out[k] - T * (out[k] @ T)
        N /= max(np.linalg.norm(N), 1e-9)
        B = np.cross(T, N)
        rr = r[k] if np.ndim(r) else r
        for j in range(sides):
            w = 2 * math.pi * j / sides
            V.append(p + rr * (math.cos(w) * N + math.sin(w) * B))
    return np.array(V)


def _tube_faces(n, sides, closed, off):
    F = []
    for k in range(n if closed else n - 1):
        k2 = (k + 1) % n
        for j in range(sides):
            j2 = (j + 1) % sides
            F.append((off + k * sides + j, off + k * sides + j2, off + k2 * sides + j2, off + k2 * sides + j))
    return F


def cord_geometry(Q):
    """Cord, knot and tassels over garment points Q (one shape). Returns (V, F, part per vertex: 0 ring/knot,
    0..1 down the tassels)."""
    c = dict(CORD, z=CORD["z"] * tb.ZK)
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, c["n"], endpoint=False)
    R = _section(Q, c["z"], ts)
    z = c["z"] - c["front_drop"] * np.maximum(0.0, np.cos(ts))
    rr = R + c["gap"] + c["r"]
    path = np.c_[ax[0] + rr * np.sin(ts), ax[1] - rr * np.cos(ts), z]
    out = np.c_[np.sin(ts), -np.cos(ts), np.zeros_like(ts)]
    V = [_tube(path, c["r"], c["sides"], out)]
    F = _tube_faces(len(path), c["sides"], True, 0)
    part = [np.zeros(len(V[0]))]
    off = len(V[0])
    # knot: a squat ball on the cord at the left hip
    tk = c["knot_t"]
    Rk = np.interp(tk, ts, R, period=2 * math.pi) + c["gap"] + c["knot_r"]
    zk = c["z"] - c["front_drop"] * max(0.0, math.cos(tk))
    kc = np.array([ax[0] + Rk * math.sin(tk), ax[1] - Rk * math.cos(tk), zk])
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=c["knot_r"])
    kv = np.array([v.co for v in bm.verts]) * (1.0, 1.0, 0.8) + kc
    V.append(kv)
    F += [tuple(off + v.index for v in f.verts) for f in bm.faces]
    bm.free()
    part.append(np.zeros(len(kv)))
    off += len(kv)
    # two tassels: strands down over the skirt surface, then a brush
    L, n = c["tassel_len"], 24
    for side in (-1, 1):
        t = tk + side * c["tassel_gap"] / max(Rk, 0.05)
        zz = np.linspace(zk - c["knot_r"], zk - c["knot_r"] - L, n)
        u = np.linspace(0.0, 1.0, n)
        b0, b1, bl = c["brush"]
        rad = np.where(u < 1 - bl / L, c["tassel_r"], b0 + (b1 - b0) * (u - (1 - bl / L)) / (bl / L))
        Rz = np.array([np.interp(t, ts, _section(Q, zi, ts), period=2 * math.pi) for zi in zz])
        rr = Rz + c["gap"] + rad
        path = np.c_[ax[0] + rr * math.sin(t), ax[1] - rr * math.cos(t), zz]
        outv = np.tile([math.sin(t), -math.cos(t), 0.0], (n, 1))
        tv = _tube(path, rad, c["sides"], outv)
        V.append(tv)
        F += _tube_faces(n, c["sides"], False, off)
        F.append(tuple(off + (n - 1) * c["sides"] + j for j in range(c["sides"]))[::-1])     # brush end cap
        part.append(np.repeat(u, c["sides"]))
        off += len(tv)
    return np.vstack(V), F, np.concatenate(part)


def brooch_geometry(Q, anchor):
    """A disc on the collar front at garment vertex `anchor` of Q."""
    b = BROOCH
    p = Q[anchor] + np.array([0.0, -(b["h"] / 2 + 0.002), 0.0])
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=b["sides"], radius1=b["r"], radius2=b["r"] * 0.8, depth=b["h"])
    V = np.array([v.co for v in bm.verts])
    V = V[:, [0, 2, 1]] * (1, -1, 1)          # cone axis z -> -y (facing front)
    F = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    return V + p, F


def _child(ob, name, geo, weights_of, libre, mat):
    """Builds the child for the garment's basis and every shape key (geo(Q) -> V), then joins it into ob."""
    kb = ob.data.shape_keys.key_blocks
    Qs = {k.name: np.array([v.co for v in k.data]) for k in kb}
    V0, F = geo(Qs[kb[0].name])[:2]
    me = bpy.data.meshes.new(name)
    me.from_pydata(V0.tolist(), [], F)
    bm = bmesh.new()        # outward normals (the stole's box came out with flipped faces: dark patches)
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    me.update()
    c = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(c)
    c.matrix_world = ob.matrix_world
    c.shape_key_add(name=kb[0].name, from_mix=False)
    for k in kb[1:]:
        s = c.shape_key_add(name=k.name, from_mix=False)
        s.data.foreach_set("co", geo(Qs[k.name])[0].ravel())
        s.value = 0.0
    for vg in ob.vertex_groups:
        c.vertex_groups.new(name=vg.name)
    W = weights_of(V0)
    for g, vg in enumerate(c.vertex_groups):
        for i in np.where(W[:, g] > 1e-3)[0]:
            vg.add([int(i)], float(W[i, g]), "REPLACE")
    ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    for d, x in zip(ca.data, libre):
        d.color = (x, x, x, 1.0)
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (ob, c))
    bpy.context.view_layer.objects.active = ob
    with bpy.context.temp_override(active_object=ob, object=ob, selected_objects=[ob, c],
                                   selected_editable_objects=[ob, c]):
        r = bpy.ops.object.join()
    print("%s: %d vertices unidos (%s)" % (name, len(V0), r))


def _weights_near(ob, V, share=None):
    """Weights of the nearest garment vertex (basis), max 4 bones; `share` of Hips on top (0..1 per vertex)."""
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    t = _tree(P)
    G = len(ob.vertex_groups)
    W = np.zeros((len(V), G))
    gw = [{x.group: x.weight for x in v.groups} for v in ob.data.vertices]
    for i, x in enumerate(V):
        for g, w in gw[t.find(x)[1]].items():
            W[i, g] = w
    if share is not None:
        h = ob.vertex_groups["Hips"].index
        W *= (1 - share)[:, None]
        W[:, h] += share
    np.put_along_axis(W, np.argsort(W, 1)[:, :-tb.MAX_BONES], 0.0, 1)
    return W / np.maximum(W.sum(1), 1e-9)[:, None]


def cord(ob, colour):
    mat = bpy.data.materials.get(ob.data.materials[0].name + "_ribete") or pp.pbr_mat(
        ob.data.materials[0].name + "_ribete", dict(at.DECOR_BORDE, col=colour, emit=0.0, **tb.ST["fabric"]), sheen=at.SHEEN)
    part = cord_geometry(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]))[2]
    lib = tb.smoothstep(0.15, 1.0, part)
    _child(ob, ob.name + "_cordon", cord_geometry, lambda V: _weights_near(ob, V, share=1 - tb.smoothstep(0.0, 0.5, part)),
           lib, mat)


def brooch(ob):
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    nf = ob["n_cuerpo"]
    cand = np.where((np.abs(P[:nf, 0]) < 0.012) & (P[:nf, 1] < 0))[0]
    a = int(cand[np.argmin(np.abs(P[cand, 2] - BROOCH["z"] * tb.ZK))])
    n = len(brooch_geometry(P, a)[0])
    mat = pp.soft_mat("acero")
    _child(ob, ob.name + "_broche", lambda Q: brooch_geometry(Q, a), lambda V: _weights_near(ob, V)[:1].repeat(len(V), 0),
           np.zeros(n), mat)


BELT = dict(z=0.95, h=0.038, t=0.004, gap=0.003, n=120, buckle=(0.05, 0.045, 0.006),
            pouches=(1.75, -1.75), pouch=(0.075, 0.095, 0.032))    # rad from the front; w, h, depth


def _box(c, out, size):
    """Box centred at c, its depth along `out` (horizontal), up = z."""
    w, h, d = size
    out = out / np.linalg.norm(out)
    side = np.cross([0.0, 0.0, 1.0], out)
    V = [c + sx * w / 2 * side + sz * h / 2 * np.array([0, 0, 1.0]) + sy * d / 2 * out
         for sy in (-1, 1) for sz in (-1, 1) for sx in (-1, 1)]
    F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return np.array(V), F


def belt_geometry(Q, b=None):
    """A band around the garment section at b['z'] (absolute; it follows every key): the leather belt with a buckle at
    the front and pouches at the sides, or with none of those the collar band."""
    b = b or dict(BELT, z=BELT["z"] * tb.ZK)
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    R = _section(Q, b["z"], ts, xmax=b.get("xmax", 0.35)) + b["gap"]
    out = np.c_[np.sin(ts), -np.cos(ts), np.zeros_like(ts)]
    base = np.c_[ax[0] + R * np.sin(ts), ax[1] - R * np.cos(ts), np.full_like(ts, b["z"])]
    V, F = [], []
    for k in range(b["n"]):      # 4 corners per point: inner/outer x bottom/top
        for dz in (-b["h"] / 2, b["h"] / 2):
            for dt in (0.0, b["t"]):
                V.append(base[k] + out[k] * dt + np.array([0, 0, dz]))
    n = b["n"]
    for k in range(n):
        a, c = 4 * k, 4 * ((k + 1) % n)
        F += [(a + 1, c + 1, c + 3, a + 3), (a, a + 2, c + 2, c), (a + 2, a + 3, c + 3, c + 2), (a, c, c + 1, a + 1)]
    V = list(V)
    extras = ([(0.0, b["buckle"], 0.0)] if b.get("buckle") else []) + [(t, b["pouch"], -b["pouch"][1] / 2 - 0.005)
                                                                        for t in b.get("pouches", ())]
    for t, size, drop in extras:
        r = np.interp(t, ts, R, period=2 * math.pi) + b["t"] + size[2] / 2
        c = np.array([ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), b["z"] + drop])
        if drop:      # pouches hang over the skirt: out of its section at their height
            rz = np.interp(t, ts, _section(Q, c[2], ts), period=2 * math.pi) + b["gap"] + size[2] / 2
            c[:2] = ax + max(r, rz) * np.array([math.sin(t), -math.cos(t)])
        bv, bf = _box(c, np.array([math.sin(t), -math.cos(t), 0.0]), size)
        off = len(V)
        V += list(bv)
        F += [tuple(off + i for i in f) for f in bf]
    return np.array(V), F


COLLAR = dict(h=0.016, t=0.002, gap=0.002, n=96, xmax=0.09, below=0.001)     # band on the collar top (zigzag as faces)


def collar(ob, colour):
    """The collar trim as a band around the collar top (picking faces of the dense bodice gave a zigzag edge)."""
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    nf = ob["n_cuerpo"]
    neck = P[:nf][np.abs(P[:nf, 0]) < 0.06]
    b = dict(COLLAR, z=neck[:, 2].max() - COLLAR["h"] / 2 - COLLAR["below"])
    mat = bpy.data.materials.get(ob.data.materials[0].name + "_ribete") or pp.pbr_mat(
        ob.data.materials[0].name + "_ribete", dict(at.DECOR_BORDE, col=colour, emit=0.0, **tb.ST["fabric"]), sheen=at.SHEEN)
    n = len(belt_geometry(P, b)[0])
    _child(ob, ob.name + "_cuello", lambda Q: belt_geometry(Q, b), lambda V: _weights_near(ob, V), np.zeros(n), mat)


def belt(ob):
    n = len(belt_geometry(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]))[0])
    _child(ob, ob.name + "_cinturon", belt_geometry,
           lambda V: _weights_near(ob, V, share=np.ones(len(V))), np.zeros(n), pp.soft_mat("cuero"))


BUTTONS = dict(n=5, r=0.0055, z=(1.40, 1.05), out=0.009)     # z: first and last (humano_f heights x ZK); out: over the placket band


def buttons_geometry(Q, anchors):
    """Small flattened balls on the garment at the anchor vertices (front centre)."""
    V, F = [], []
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=BUTTONS["r"])
    S = np.array([v.co for v in bm.verts]) * (1.0, 0.55, 1.0)
    SF = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    for a in anchors:
        off = len(V)
        V += list(S + Q[a] + np.array([0.0, -(BUTTONS["r"] * 0.55 + BUTTONS["out"]), 0.0]))
        F += [tuple(off + i for i in f) for f in SF]
    return np.array(V), F


def buttons(ob):
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    nf = ob["n_cuerpo"]
    cand = np.where((np.abs(P[:nf, 0]) < 0.006) & (P[:nf, 1] < pp.AXIS[1]))[0]
    zs = np.linspace(*BUTTONS["z"], BUTTONS["n"]) * tb.ZK
    anchors = [int(cand[np.argmin(np.abs(P[cand, 2] - z))]) for z in zs]
    n = len(buttons_geometry(P, anchors)[0])
    per = n // len(anchors)
    _child(ob, ob.name + "_botones", lambda Q: buttons_geometry(Q, anchors),
           lambda V: np.vstack([_weights_near(ob, V[k * per:(k + 1) * per])[:1].repeat(per, 0) for k in range(len(anchors))]),
           np.zeros(n), pp.soft_mat("acero"))


STOLE_XMAX = 0.13
STOLE = dict(xs=(-0.075, 0.075), w=0.042, top=1.39, bottom=0.98, point=0.05)
PLACKET_BAND = dict(xs=(0.0,), w=0.032, top=1.42, bottom=0.92, point=0.0)     # bodice placket, under the belt (it hides the step to the skirt band)
BAND = dict(gap=0.004, t=0.003, n=40)


def band_geometry(Q, b):
    """Cloth bands down the front over the garment (humano_f heights x ZK), each centred at one of b['xs'], b['w']
    wide, narrowing to a point over the last b['point'] m (0: square end). A thin box: two layers 3 mm apart."""
    top, bottom = b["top"] * tb.ZK, b["bottom"] * tb.ZK
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, 120, endpoint=False)
    zz = np.linspace(top, bottom, BAND["n"])
    Rz = [_section(Q, z, ts, xmax=STOLE_XMAX) for z in zz]     # T pose: up there the sleeves widened it over the shoulders
    V, F = [], []
    for xc in b["xs"]:
        off = len(V)
        for k, z in enumerate(zz):
            front = np.abs(ts) < 1.4                       # x along the front of the hull, monotone in t
            xs = Rz[k][front] * np.sin(ts[front])
            tip = max(0.05, min(1.0, (z - bottom) / b["point"])) if b["point"] else 1.0
            for e in (-1, 1):
                x = xc + e * b["w"] / 2 * tip
                t = float(np.interp(x - ax[0], xs, ts[front]))     # asin(x / r) saturated by the narrow neck: the
                r = np.interp(t, ts, Rz[k], period=2 * math.pi) + BAND["gap"]   # band wrapped over the shoulders
                for dr in (0.0, BAND["t"]):
                    V.append((ax[0] + (r + dr) * math.sin(t), ax[1] - (r + dr) * math.cos(t), z))
        for k in range(len(zz) - 1):
            a, c = off + 4 * k, off + 4 * (k + 1)
            F += [(a + 1, a + 3, c + 3, c + 1), (a, c, c + 2, a + 2), (a, a + 1, c + 1, c), (a + 2, c + 2, c + 3, a + 3)]
    return np.array(V), F


def _bands(ob, name, b, colour):
    mat = bpy.data.materials.get(ob.data.materials[0].name + "_ribete") or pp.pbr_mat(
        ob.data.materials[0].name + "_ribete", dict(at.DECOR_BORDE, col=colour, emit=0.0, **tb.ST["fabric"]), sheen=at.SHEEN)
    n = len(band_geometry(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]), b)[0])
    _child(ob, ob.name + "_" + name, lambda Q: band_geometry(Q, b), lambda V: _weights_near(ob, V), np.zeros(n), mat)


def placket(ob, colour):
    _bands(ob, "tapeta", PLACKET_BAND, colour)


def stole(ob, colour):
    _bands(ob, "estola", STOLE, colour)
