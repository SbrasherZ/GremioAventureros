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
import os

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

import armadura_peto_placas as pp
import comun
import armadura_tela as at
import femenina_venda as fvd
import tela_base as tb

CORD = dict(z=0.93, front_drop=0.02, gap=0.004, r=0.005, sides=8, n=120,
            knot_t=1.05,          # rad from the front toward the left hip
            knot_r=0.011, tassel_len=0.24, tassel_r=0.0035, tassel_gap=0.07, brush=(0.006, 0.012, 0.06))
BROOCH = dict(z=1.405, r=0.011, h=0.003, sides=20)
TRIM_RINGS = dict(ruedo=1, puno=1, cuello=4, ojo=3)
SLEEVE_END_X = 0.10          # m: bodice boundary vertices further out than this are sleeve ends or armholes (T pose)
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
        cone = (i >= nk) & (i < ob.get("n_campana", len(P)))
        if cone.any():
            picks.append((bnd & cone & (np.abs(P[:, 0]) > np.abs(P[cone, 0]).max() - 0.10), TRIM_RINGS["puno"]))
        else:       # long or short sleeves of the bodice: their open ends (T pose: out along x)
            top = P[:nf][np.abs(P[:nf, 0]) < 0.06, 2].max()      # the collar top: the neck opening stays out
            picks.append((bnd & (i < nf) & (np.abs(P[:, 0]) > SLEEVE_END_X) & (P[:, 2] < top - 0.05 * tb.ZK),
                          TRIM_RINGS["puno"]))
    if "ojo" in edges:
        picks.append((bnd & (i < nf) & (P[:, 2] > 1.25 * tb.ZK) & (P[:, 2] < 1.40 * tb.ZK) & (np.abs(P[:, 0]) < 0.05) & (P[:, 1] < 0),
                      TRIM_RINGS["ojo"]))
    faces = set()
    for pick, rings in picks:
        # a face's ring = the fewest edges from the boundary to its nearest corner (a flood of faces drifted a column
        # at the triangle open_front leaves where the cut stepped)
        front = {bm.verts[int(k)] for k in np.where(pick)[0]}
        extra = 0 if rings > 1 else (3 if "bordado" in edges else 2 if "doble" in edges else 0)
        dist = {v: 0 for v in front}
        for r in range(1, rings + extra):
            front = {e.other_vert(v) for v in front for e in v.link_edges} - dist.keys()
            dist.update((v, r) for v in front)
        ringof = {}
        for v, r in dist.items():
            for f in v.link_faces:
                ringof[f] = min(ringof.get(f, r), r)
        for f, r in ringof.items():
            if r == 0 or (r == 2 and "doble" in edges):     # ring 1 is the gap between the two stripes
                faces.add(f)
            elif r == 3 and f.index % 2 == 0:     # 'bordado': a stitched line, every other face of the fourth ring
                faces.add(f)
    if "frente" in edges:
        ay = pp.AXIS[1]
        for f in bm.faces:
            c = f.calc_center_median()
            if (nf <= f.verts[0].index < nk and abs(c.x) < PLACKET and c.y < ay   # the skirt (bodice: placket()),
                    and c.z < (PLACKET_BAND["bottom"] + 0.01) * tb.ZK):          # from under that band down
                faces.add(f)
    mat = trim_mat(ob, colour)
    if mat.name not in me.materials:
        me.materials.append(mat)
    k = list(me.materials).index(mat)
    idx = {f.index for f in faces}
    bm.free()
    for p in me.polygons:
        if p.index in idx:
            p.material_index = k
    print("ribete %s: %d caras" % ("+".join(edges), len(idx)))


# trims, stole, placket, collar band and cord: Poly Haven satin with its sheen (author 2026-11-25: the plain linen
# read matte and dull); the scan's gold would tint, so roughness only (femenina_faldas.FABRICS["raso"])
# the satin scan is nearly flat and read as plastic (coordinator 2026-11-27): the linen's weave, contrasted
TRIM_FABRIC = dict(src="rough_linen", rep=4.0, nor=1.5, mix=0.4, grain=2.5, rough=(0.35, 0.70))
# garments' leather (the armour keeps pp.SOFT["cuero"]): contrasted pores, no emission (it flattened the grain)
LEATHER = dict(pp.SOFT["cuero"], grain=5.0, mix=0.75, nor=2.0, rep=3.0, rough=(0.30, 0.80), emit=0.0)


def leather_mat():
    return pp.pbr_mat("cuero_ropa", LEATHER)
TRIM_SHEEN = 0.25


def trim_mat(ob, colour, part="ribete"):
    """One material per decoration group (ribete, estola, cordon, faja): Unity tints each slot on its own, so the
    tailor recolours every group the variant has (author 2026-11-25)."""
    name = ob.data.materials[0].name + "_" + part
    return bpy.data.materials.get(name) or pp.pbr_mat(name, dict(at.DECOR_BORDE, col=colour, emit=0.0, **TRIM_FABRIC),
                                                       sheen=TRIM_SHEEN)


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


def _child(ob, name, geo, weights_of, libre, mat, uv=None, join=True, keyed=False, smooth=True):
    """Builds the child for the garment's basis and every shape key (geo(Q) -> V; keyed: geo(Q, key name)), then joins
    it into ob. `uv`: one (u, v) per vertex for its own UVs (rune bands), else a joined child gets UVs in metres (at 0
    it showed one flat texel: plasticine)."""
    kb = ob.data.shape_keys.key_blocks
    Qs = {k.name: np.array([v.co for v in k.data]) for k in kb}
    at_key = (lambda n: geo(Qs[n], n)) if keyed else (lambda n: geo(Qs[n]))
    V0, F = at_key(kb[0].name)[:2]
    me = bpy.data.meshes.new(name)
    me.from_pydata(V0.tolist(), [], F)
    bm = bmesh.new()        # outward normals (the stole's box came out with flipped faces: dark patches)
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    me.update()
    if uv is not None:
        lay = me.uv_layers.new(name=ob.data.uv_layers[0].name)
        for lp, d in zip(me.loops, lay.data):
            d.uv = uv[lp.vertex_index]
    c = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(c)
    c.matrix_world = ob.matrix_world
    c.shape_key_add(name=kb[0].name, from_mix=False)
    for k in kb[1:]:
        s = c.shape_key_add(name=k.name, from_mix=False)
        s.data.foreach_set("co", at_key(k.name)[0].ravel())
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
        p.use_smooth = smooth
    if join and uv is None and ob.data.uv_layers:
        pp.world_uv(c)
        me.uv_layers[0].name = ob.data.uv_layers[0].name
    if not join:      # a piece of its own on the same rig (same keys and weights as the garment around it)
        c.parent = ob.parent
        c.modifiers.new("Armature", "ARMATURE").object = ob.parent
        print("%s: %d vertices, pieza aparte" % (name, len(V0)))
        return c
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (ob, c))
    bpy.context.view_layer.objects.active = ob
    with bpy.context.temp_override(active_object=ob, object=ob, selected_objects=[ob, c],
                                   selected_editable_objects=[ob, c]):
        r = bpy.ops.object.join()
    print("%s: %d vertices unidos (%s)" % (name, len(V0), r))


def fill_uvs(ob):
    """UVs for the faces left without (joined children get (0, 0) everywhere: their 2K maps read as one flat colour;
    author 2026-11-27 «ponles las texturas … a todo»): a box projection by position, one UV unit per metre like
    pp.world_uv, along the face's dominant normal axis. Faces with UVs of their own (rune and lace bands) stay."""
    me = ob.data
    uv = me.uv_layers.active.data
    P = np.array([v.co for v in me.shape_keys.key_blocks[0].data]) if me.shape_keys else \
        np.array([v.co for v in me.vertices])
    n = 0
    for p in me.polygons:
        q = [uv[i].uv for i in p.loop_indices]
        if max(abs(a.x - q[0].x) + abs(a.y - q[0].y) for a in q) > 1e-7:
            continue
        ax = int(np.argmax(np.abs(p.normal)))
        keep = [k for k in range(3) if k != ax]
        for li, vi in zip(p.loop_indices, p.vertices):
            uv[li].uv = (P[vi, keep[0]], P[vi, keep[1]])
        n += 1
    print("UV por posición: %d caras" % n)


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
    mat = trim_mat(ob, colour, "cordon")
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
    mat = trim_mat(ob, colour)
    n = len(belt_geometry(P, b)[0])
    _child(ob, ob.name + "_cuello", lambda Q: belt_geometry(Q, b), lambda V: _weights_near(ob, V), np.zeros(n), mat)


FAJA = dict(z=0.97, h=0.06, t=0.004, gap=0.004, n=120, buckle=(0.055, 0.055, 0.02))    # a wide cloth sash, knotted in front


def sash(ob, colour):
    b = dict(FAJA, z=FAJA["z"] * tb.ZK)
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    n = len(belt_geometry(P, b)[0])
    _child(ob, ob.name + "_faja", lambda Q: belt_geometry(Q, b), lambda V: _weights_near(ob, V, share=np.ones(len(V))),
           np.zeros(n), trim_mat(ob, colour, "faja"))


def belt(ob):
    n = len(belt_geometry(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]))[0])
    _child(ob, ob.name + "_cinturon", belt_geometry,
           lambda V: _weights_near(ob, V, share=np.ones(len(V))), np.zeros(n), leather_mat())


# ------------------------------------------------------------------ corset and clasp (Uncommon mage, female)
# a laced waist over the open coat (refs: anime sorceresses, author 2026-11-26 «que no se vea tan tan»: Rare and up
# keep lace cuffs, tassels and the wide rune hem)
CORSE = dict(z=0.995, h=0.13, t=0.005, gap=0.004, n=120, rows=9,
             lace=dict(half=0.03, rows=5, w=0.006, out=0.0015))    # m between eyelet columns / 2, crosses, ribbon


def _wrap(Q, ts, zs, gap, t, xmax=0.35, closed=True, levels=7):
    """A band wrapped on the garment: heights zs (rows, angles or 1), outer and inner skins `t` apart at `gap` over the
    garment's section (hull) at each point's own height, rims, and end caps when open."""
    ax = np.array(pp.AXIS)
    zs = np.broadcast_to(zs, (len(zs), len(ts)))
    gap = np.broadcast_to(gap, zs.shape)
    lv = np.linspace(zs.min(), zs.max(), levels)
    table = None
    n, rows = len(ts), len(zs)
    rings = []
    for j, z in enumerate(zs):
        if np.ptp(z) == 0:
            R = _section(Q, z[0], ts, xmax=xmax)
        else:       # a slanted band: the hull between a few levels
            if table is None:
                table = np.array([_section(Q, v, ts, xmax=xmax) for v in lv])
            R = np.array([np.interp(z[k], lv, table[:, k]) for k in range(n)])
        R = R + gap[j]
        for dt in (t, 0.0):
            rings.append(np.c_[ax[0] + (R + dt) * np.sin(ts), ax[1] - (R + dt) * np.cos(ts), z])
    V = np.vstack(rings)        # ring 2j: outer at row j, 2j + 1: inner
    F = []
    span = range(n if closed else n - 1)
    for j in range(rows - 1):
        o0, o1, i0, i1 = 2 * j * n, 2 * (j + 1) * n, (2 * j + 1) * n, (2 * j + 3) * n
        for k in span:
            k1 = (k + 1) % n
            F.append((o0 + k, o0 + k1, o1 + k1, o1 + k))
            F.append((i0 + k, i1 + k, i1 + k1, i0 + k1))
        for k in () if closed else (0, n - 1):
            F.append((o0 + k, o1 + k, i1 + k, i0 + k))
    for o, i, flip in ((0, n, False), (2 * (rows - 1) * n, (2 * rows - 1) * n, True)):
        for k in span:
            k1 = (k + 1) % n
            f = (o + k, i + k, i + k1, o + k1)
            F.append(f[::-1] if flip else f)
    return V, F


def corset_geometry(Q, b):
    """The corset follows the body row by row (one section for its whole height read as a tin can)."""
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    zs = np.linspace(b["z"] - b["h"] / 2, b["z"] + b["h"] / 2, b["rows"])
    return _wrap(Q, ts, zs[:, None], b["gap"], b["t"], b.get("xmax", 0.35))


def corset_lace_geometry(Q, b):
    """Crossed laces on the front of the corset: flat ribbons from one eyelet column to the other, row by row."""
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    R = _section(Q, b["z"], ts, xmax=b.get("xmax", 0.35)) + b["gap"] + b["t"] + b["lace"]["out"]
    # the laces lie on the corset's front, which follows the body: the radius at each lace end's own height
    Rz = lambda z: float(np.interp(0.0, ts, _section(Q, z, ts, xmax=b.get("xmax", 0.35)), period=2 * math.pi)) +         b["gap"] + b["t"] + b["lace"]["out"]
    r0 = float(np.interp(0.0, ts, R, period=2 * math.pi))
    a = b["lace"]["half"] / r0
    pt = lambda t, z: np.array([ax[0] + Rz(z) * math.sin(t), ax[1] - Rz(z) * math.cos(t), z])
    zs = np.linspace(b["z"] - b["h"] / 2 + 0.012, b["z"] + b["h"] / 2 - 0.012, b["lace"]["rows"] + 1)
    out = np.array([0.0, -1.0, 0.0])
    V, F = [], []
    for k in range(len(zs) - 1):
        for s0 in (-1, 1):
            p, q = pt(s0 * a, zs[k]), pt(-s0 * a, zs[k + 1])
            side = np.cross(out, q - p)
            side = side / np.linalg.norm(side) * b["lace"]["w"] / 2
            off = len(V)
            V += [p - side, p + side, q + side, q - side]
            F.append((off, off + 1, off + 2, off + 3))
    return np.array(V), F


def corset(ob, colour, lace_colour, dims=None):
    """The leather corset round the waist (over the opening: it closes the coat there) and its laces in the trim
    colour (`colour` is unused: leather like the refs; a gold band read as a tin). `dims` over CORSE (z at ZK 1)."""
    b = dict(CORSE, **(dims or {}))
    b["z"] *= tb.ZK
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    n0 = len(P)         # the laces are measured on the garment without the corset (on it they floated 9 mm off)
    share = lambda V: _weights_near(ob, V, share=np.ones(len(V)))
    n = len(corset_geometry(P, b)[0])
    _child(ob, ob.name + "_corse", lambda Q: corset_geometry(Q, b), share, np.zeros(n), leather_mat())
    n = len(corset_lace_geometry(P, b)[0])
    _child(ob, ob.name + "_cordones", lambda Q: corset_lace_geometry(Q[:n0], b), share, np.zeros(n),
           trim_mat(ob, lace_colour, "cordon"))


# ------------------------------------------------------------------ waist styles by seed (author 2026-11-27: more belt
# styles, options for every garment and rarity; no band is the garment's own choice). Heights at ZK 1 (humano_f).
WAISTS = ("corse", "broches", "hebilla", "doble", "anudada", "cadena")
UNDERBUST = dict(z=1.055, h=0.05, rows=5, lace=dict(half=0.02, rows=2, w=0.005, out=0.0015))    # laced; 10 cm: too wide
BROCHES = dict(z=1.0525, h=0.055, rows=5, n_br=3, half=0.019, disc=0.0068, bar=0.0055, depth=0.004)    # top 1.08: bust
HEBILLA = dict(z=0.95, h=0.038, t=0.004, gap=0.003, n=120, buckle=(0.062, 0.054), frame=0.008, depth=0.006,
               tail=0.62, keeper=(0.44, 0.52))                   # tail and keeper: rad from the front
DOBLE = dict(z=0.955, h=0.022, t=0.0035, gap=0.003, n=120, tilt=0.030, over=0.0012, buckle=(0.034, 0.032),
             frame=0.0055, depth=0.0045, at=0.42)                # at: each buckle, rad off the front
ANUDADA = dict(z=0.975, h=0.066, t=0.003, gap=0.004, n=120, rows=13, fold=0.0028, knot_t=0.62,
               knot=(0.068, 0.036, 0.052), tails=((-0.07, 0.30), (0.10, 0.23)), tail_w=(0.030, 0.058), tail_rows=18)
CADENA = dict(z=0.990, drop=0.075, span=1.15, gap=0.002, r=0.0021, links=62, n=240, gem=0.017, bezel=0.0022)
GOLD, SILVER = (0.83, 0.64, 0.30), (0.76, 0.78, 0.82)


def metal_mat(ob, colour, part):
    """Polished metal on the 2k steel scan, tinted (one slot per part: Unity tints each)."""
    name = ob.data.materials[0].name + "_" + part
    return bpy.data.materials.get(name) or pp.pbr_mat(      # scratched: polished flat boxes read as paint
        name, dict(pp.SOFT["acero_borde"], col=colour, grain=5.0, mix=0.45, nor=2.0, rough=(0.15, 0.65)))


def _merge(parts):
    """[(V, F), ...] -> one (V, F)."""
    V, F, off = [], [], 0
    for v, f in parts:
        V.append(np.asarray(v))
        F += [tuple(off + i for i in p) for p in f]
        off += len(v)
    return np.vstack(V), F


def _point(Q, t, z, gap):
    """Point `gap` over the garment's section at angle t (0 = front) and height z, and the outward direction."""
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, 120, endpoint=False)
    r = float(np.interp(t, ts, _section(Q, z, ts), period=2 * math.pi)) + gap
    out = np.array([math.sin(t), -math.cos(t), 0.0])
    return np.array([ax[0], ax[1], z]) + r * out, out


def _solid(bm):
    """A bmesh primitive as (vertices, faces); frees it."""
    S = np.array([v.co for v in bm.verts])
    F = [tuple(v.index for v in p.verts) for p in bm.faces]
    bm.free()
    return S, F


def _buckle(Q, b, t, z, gap):
    """A rectangular frame and its prong lying on a band whose outer face is `gap` over the garment: boxes."""
    (w, h), f, d = b["buckle"], b["frame"], b["depth"]
    c, out = _point(Q, t, z, gap + d / 2)
    side = np.cross([0.0, 0.0, 1.0], out)
    up = np.array([0.0, 0.0, 1.0])
    boxes = [(c + s * (w - f) / 2 * side, (f, h, d)) for s in (-1, 1)]
    boxes += [(c + s * (h - f) / 2 * up, (w - 2 * f, f, d)) for s in (-1, 1)]
    boxes.append((c + out * d * 0.35 + side * w * 0.12, (w * 0.62, f * 0.6, d * 0.7)))    # prong
    return [_box(p, out, size) for p, size in boxes]


def hebilla_geometry(Q, b):
    return _merge(_buckle(Q, b, 0.0, b["z"], b["gap"] + b["t"] * 1.7 + 0.0012))     # over the strap end


def buckle_belt_geometry(Q, b):
    """Leather part of the buckled belt: band, the strap end past the buckle and its keeper loop."""
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    z = np.linspace(-0.5, 0.5, 3)[:, None]
    tail = np.linspace(0.0, b["tail"], 24)
    keep = np.linspace(*b["keeper"], 6)
    g1 = b["gap"] + b["t"]
    return _merge([_wrap(Q, ts, b["z"] + z * b["h"], b["gap"], b["t"]),
                   _wrap(Q, tail, b["z"] + z * (b["h"] * 0.82 * np.minimum(1.0, (b["tail"] - tail) / 0.09 + 0.35)),
                         g1 + 0.0004, b["t"] * 0.7, closed=False),
                   _wrap(Q, keep, b["z"] + z * b["h"] * 1.14, g1 + b["t"] * 0.7 + 0.0008, b["t"] * 0.6, closed=False)])


def double_belt_geometry(Q, b):
    """Two thin belts tilted opposite ways, crossing at the front and the back."""
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    z = np.linspace(-0.5, 0.5, 3)[:, None] * b["h"]
    return _merge([_wrap(Q, ts, b["z"] + z + s * b["tilt"] * np.sin(ts), b["gap"] + k * (b["t"] + b["over"]), b["t"])
                   for k, s in enumerate((1, -1))])


def double_buckle_geometry(Q, b):
    parts = []
    for k, s in enumerate((1, -1)):
        t = s * b["at"]
        parts += _buckle(Q, b, t, b["z"] + s * b["tilt"] * math.sin(t), b["gap"] + k * (b["t"] + b["over"]) + b["t"])
    return _merge(parts)


def knot_sash_geometry(Q, b):
    """A wide silk sash with horizontal folds, a knot at the front left and two tails (single layer, Cloth). Returns
    V, F and the share down the tails (0 band and knot)."""
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    f = np.linspace(0.0, 1.0, b["rows"])[:, None]
    # three soft folds that wander round the waist, pinched at the knot
    pinch = 1 - 0.28 * np.exp(-((ts - b["knot_t"]) / 0.35) ** 2)
    z = b["z"] + (f - 0.5) * b["h"] * pinch
    ripple = b["fold"] * (0.5 - 0.5 * np.cos(f * 6 * math.pi + 0.9 * np.sin(2 * ts))) * np.sin(f * math.pi) ** 0.3
    parts = [_wrap(Q, ts, z, b["gap"] + ripple, b["t"])]
    share = [np.zeros(len(parts[0][0]))]
    kw, kd, kh = b["knot"]
    c, out = _point(Q, b["knot_t"], b["z"], b["gap"] + b["t"] + kd * 0.22)
    side = np.cross([0.0, 0.0, 1.0], out)
    for tilt, k in ((0.55, 1.0), (-0.7, 0.78)):     # two crossed lumps with creases
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.5)
        S, F = _solid(bm)
        S *= (1 + 0.12 * np.sin(13 * S[:, 2] + 7 * S[:, 0]))[:, None]
        x, y, h = S[:, 0] * kw * k, S[:, 1] * kd * k, S[:, 2] * kh * 0.72 * k
        ca, sa = math.cos(tilt), math.sin(tilt)
        parts.append((c + np.outer(x * ca - h * sa, side) + np.outer(y, out) + np.outer(x * sa + h * ca, [0, 0, 1.0]), F))
        share.append(np.zeros(len(S)))
    n = b["tail_rows"]
    for i, (dt, length) in enumerate(b["tails"]):
        V = []
        for j in range(n + 1):
            u = j / n
            z0 = b["z"] - 0.012 - u * length * tb.ZK
            tc = b["knot_t"] + dt * (0.35 + 0.65 * u)
            w = b["tail_w"][0] + (b["tail_w"][1] - b["tail_w"][0]) * u
            rad = float(np.linalg.norm(_point(Q, tc, z0, 0.0)[0][:2] - np.array(pp.AXIS)))
            for e in (-1.0, -0.5, 0.0, 0.5, 1.0):
                te = tc + e * w / 2 / max(rad, 0.05)
                lift = 0.0045 + 0.003 * i + u * 0.005 * (1 + math.cos(2 * math.pi * e + i))     # tube folds
                end = 0.028 * (e + 1) / 2 * max(0.0, (j - n + 4) / 4)      # slanted cut, over 4 rows
                V.append(_point(Q, te, z0 + end, b["gap"] + b["t"] + lift)[0])
        F = [(5 * j + k, 5 * j + k + 1, 5 * j + k + 6, 5 * j + k + 5) for j in range(n) for k in range(4)]
        parts.append((np.array(V), F))
        share.append(np.repeat(np.linspace(0.0, 1.0, n + 1), 5))
    V, F = _merge(parts)
    return V, F, np.concatenate(share)


def gem_centre(Q, b):
    """Under the point of the chain's V, and the outward direction."""
    z = b["z"] - b["drop"] - b["gem"] * 1.22 - b["r"]
    return _point(Q, 0.0, z, b["gap"] + b["r"] * 2 + 0.003)


def chain_geometry(Q, b):
    """Gold links (a fixed count on every key) along a closed path, level round the back and dipping in a V at the
    front, and the bezel round the gem under the V."""
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, b["n"], endpoint=False)
    z = b["z"] - b["drop"] * np.maximum(0.0, 1 - np.abs(ts) / b["span"])
    lv = np.linspace(z.min(), z.max(), 9)
    table = np.array([_section(Q, v, ts) for v in lv])
    # half a link's width over the gap: the flat links stay out of the cloth
    r = np.array([np.interp(z[k], lv, table[:, k]) for k in range(len(ts))]) + b["gap"] + b["r"] * 3.6
    P = np.c_[ax[0] + r * np.sin(ts), ax[1] - r * np.cos(ts), z]
    loop = np.vstack([P, P[:1]])
    d = np.r_[0.0, np.cumsum(np.linalg.norm(np.diff(loop, axis=0), axis=1))]

    def along(s):
        return np.array([np.interp(s % d[-1], d, loop[:, k]) for k in range(3)])
    step = d[-1] / b["links"]
    ang = np.linspace(0, 2 * math.pi, 11)[:-1]
    parts = []
    for i in range(b["links"]):
        p = along(i * step)
        T = along((i + 0.5) * step) - along((i - 0.5) * step)
        T /= max(np.linalg.norm(T), 1e-9)
        out = p[:2] - ax
        out = np.r_[out / np.linalg.norm(out), 0.0]
        up = np.cross(out, T)
        up /= max(np.linalg.norm(up), 1e-9)
        wide = up if i % 2 == 0 else out
        ring = np.array([p + step * 0.68 * math.cos(a) * T + b["r"] * 2.6 * math.sin(a) * wide for a in ang])
        parts.append((_tube(ring, b["r"], 6, ring - p), _tube_faces(len(ang), 6, True, 0)))
    g, out = gem_centre(Q, b)
    side = np.cross([0.0, 0.0, 1.0], out)
    ang = np.linspace(0, 2 * math.pi, 25)[:-1]
    ring = np.array([g + b["gem"] * 0.80 * math.cos(a) * side + np.array([0, 0, b["gem"] * 1.22 * math.sin(a)])
                     for a in ang])
    parts.append((_tube(ring, b["bezel"], 8, ring - g), _tube_faces(len(ang), 8, True, 0)))
    return _merge(parts)


def gem_geometry(Q, b):
    """A faceted oval stone in the bezel."""
    g, out = gem_centre(Q, b)
    side = np.cross([0.0, 0.0, 1.0], out)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=b["gem"])
    S, F = _solid(bm)
    return g + np.outer(S[:, 0] * 0.74, side) + np.outer(S[:, 1] * 0.5, out) + np.outer(S[:, 2] * 1.14, [0, 0, 1.0]), F


def clasps_geometry(Q, b):
    """The metal clasps down the front of the leather corset: a disc each side joined by a bar."""
    parts = []
    gap = b["gap"] + b["t"] + b["depth"] / 2
    for z in np.linspace(b["z"] - b["h"] / 2 + 0.0105, b["z"] + b["h"] / 2 - 0.0105, b["n_br"]):
        mid, out = _point(Q, 0.0, z, gap)
        t = b["half"] / max(float(np.linalg.norm(mid[:2] - np.array(pp.AXIS))), 0.05)
        for s in (-1, 1):
            c, o = _point(Q, s * t, z, gap)
            side = np.cross([0.0, 0.0, 1.0], o)
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=b["disc"], radius2=b["disc"] * 0.7,
                                  depth=b["depth"])
            S, F = _solid(bm)
            parts.append((c + np.outer(S[:, 0], side) + np.outer(S[:, 1], [0, 0, 1.0]) + np.outer(S[:, 2], o), F))
        parts.append(_box(mid + out * b["depth"] * 0.2, out, (2 * b["half"], b["bar"], b["depth"])))
    return _merge(parts)


def waist(ob, style, colour, trim, metal=GOLD):
    """One of WAISTS on any garment. colour: the silk sash and the gem; trim: the laces; metal: buckles and clasps
    (the chain is always gold)."""
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])

    def hips(V):
        return _weights_near(ob, V, share=np.ones(len(V)))

    def dims(d):
        return dict(d, z=d["z"] * tb.ZK)

    def add(name, geo, b, mat, smooth=False, weights=hips, libre=None):
        n = len(geo(P, b)[0])
        # measured on the garment without this style's own parts (a buckle over its belt floated a belt higher)
        _child(ob, ob.name + "_" + name, lambda Q: geo(Q[:len(P)], b)[:2], weights,
               np.zeros(n) if libre is None else libre, mat, smooth=smooth)

    if style == "corse":
        corset(ob, colour, trim, UNDERBUST)
    elif style == "broches":
        b = dims(dict(CORSE, **BROCHES))
        add("corse", corset_geometry, b, leather_mat(), smooth=True)
        add("broches", clasps_geometry, b, metal_mat(ob, metal, "broches"))
    elif style == "hebilla":
        b = dims(HEBILLA)
        add("cinturon", buckle_belt_geometry, b, leather_mat(), smooth=True)
        add("hebilla", hebilla_geometry, b, metal_mat(ob, metal, "hebilla"))
    elif style == "doble":
        b = dims(DOBLE)
        add("cinturones", double_belt_geometry, b, leather_mat(), smooth=True)
        add("hebillas", double_buckle_geometry, b, metal_mat(ob, metal, "hebilla"))
    elif style == "anudada":
        b = dims(ANUDADA)
        s = knot_sash_geometry(P, b)[2]
        add("faja", knot_sash_geometry, b, trim_mat(ob, colour, "faja"), smooth=True,
            weights=lambda V: _weights_near(ob, V, share=1 - tb.smoothstep(0.0, 0.5, s)),
            libre=tb.smoothstep(0.15, 1.0, s))
    elif style == "cadena":
        b = dims(CADENA)
        add("cadena", chain_geometry, b, metal_mat(ob, GOLD, "cadena"), smooth=True)
        add("gema", gem_geometry, b, metal_mat(ob, colour, "gema"))
    else:
        raise ValueError(style)


CLASP = dict(z=1.37, r=0.02, h=0.005, gem=0.009, out=0.004, bar=0.005)   # round clasp, gem, bar edge to edge (z 1.30 sat at the bust and floated before the cleavage in profile)


def clasp_geometry(Q, b, nf):
    """A disc at the front centre, as far out as the opening's edges at its height, and a gem on it."""
    # the opening's edge at this height (a lone disc on the shirt read as a button): a bar across to both edges, at
    # the depth of those edges (the frontmost point at this height is the bust: there it floated before the cleavage)
    e = (np.abs(Q[:nf, 2] - b["z"]) < 0.015) & (Q[:nf, 1] < pp.AXIS[1])
    E = Q[:nf][e]
    edge = E[np.abs(E[:, 0]) < np.abs(E[:, 0]).min() + 0.01] if e.any() else None
    half = float(np.abs(E[:, 0]).min()) + 0.012 if e.any() else 0.06
    y = float(edge[:, 1].mean()) if edge is not None else pp.AXIS[1] - 0.10
    c = np.array([0.0, y - b["out"], b["z"]])
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=b["r"], radius2=b["r"] * 0.85, depth=b["h"])
    V = np.array([v.co for v in bm.verts])[:, [0, 2, 1]] * (1, -1, 1)
    F = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=b["gem"])
    G = np.array([v.co for v in bm.verts]) * (1.0, 0.6, 1.0) + np.array([0.0, -b["h"] / 2, 0.0])
    off = len(V)
    F += [tuple(off + v.index for v in f.verts) for f in bm.faces]
    bm.free()
    bv, bf = _box(np.zeros(3), np.array([0.0, -1.0, 0.0]), (2 * half, b["bar"], b["bar"]))
    off = len(V) + len(G)
    F += [tuple(off + i for i in f) for f in bf]
    return np.vstack([V, G, bv + np.array([0.0, b["h"] / 2, 0.0])]) + c, F


def clasp(ob, gem_colour):
    """The clasp in brass; its gem in the lining's colour (one tint slot: «broche»)."""
    nf = ob["n_cuerpo"]
    b = dict(CLASP, z=CLASP["z"] * tb.ZK)
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    n = len(clasp_geometry(P, b, nf)[0])
    mat = bpy.data.materials.get(ob.data.materials[0].name + "_broche") or pp.pbr_mat(
        ob.data.materials[0].name + "_broche", dict(at.DECOR_BORDE, col=gem_colour, emit=0.0, metal=0.8,
                                                    **dict(TRIM_FABRIC, rough=(0.15, 0.3))))
    _child(ob, ob.name + "_broche", lambda Q: clasp_geometry(Q, b, nf),
           lambda V: _weights_near(ob, V)[:1].repeat(len(V), 0), np.zeros(n), mat)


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
# up top each band closes to x_neck over `neck` m and rises to the collar base: it comes out from behind the neck (cut
# straight under the shoulder it looked unfinished); it ends above the belt (at 0.98 the point went into it)
STOLE = dict(xs=(-0.075, 0.075), w=0.042, top=1.43, bottom=1.0, point=0.05, x_neck=0.045, neck=0.10)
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
            xk = xc + math.copysign(b.get("spread", 0.0) * (top - z), xc)     # lapels open downward
            if b.get("neck"):
                xk = xc + (math.copysign(b["x_neck"], xc) - xc) * tb.smoothstep(top - b["neck"] * tb.ZK, top, z)
            for e in (-1, 1):
                x = xk + e * b["w"] / 2 * tip
                t = float(np.interp(x - ax[0], xs, ts[front]))     # asin(x / r) saturated by the narrow neck: the
                r = np.interp(t, ts, Rz[k], period=2 * math.pi) + BAND["gap"]   # band wrapped over the shoulders
                for dr in (0.0, BAND["t"]):
                    V.append((ax[0] + (r + dr) * math.sin(t), ax[1] - (r + dr) * math.cos(t), z))
        for k in range(len(zz) - 1):
            a, c = off + 4 * k, off + 4 * (k + 1)
            F += [(a + 1, a + 3, c + 3, c + 1), (a, c, c + 2, a + 2), (a, a + 1, c + 1, c), (a + 2, c + 2, c + 3, a + 3)]
    return np.array(V), F


def _bands(ob, name, b, colour, part="ribete"):
    mat = trim_mat(ob, colour, part)
    n = len(band_geometry(np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data]), b)[0])
    _child(ob, ob.name + "_" + name, lambda Q: band_geometry(Q, b), lambda V: _weights_near(ob, V), np.zeros(n), mat)


def placket(ob, colour):
    _bands(ob, "tapeta", PLACKET_BAND, colour)


def stole(ob, colour):
    _bands(ob, "estola", STOLE, colour, "estola")


# ------------------------------------------------------------------ Uncommon: open front, lapels with runes, lining

RUNES = dict(cell=128, n=16, stroke=7, margin=22, seed=7, relief=0.6)     # px of each glyph cell, glyphs per strip, line width


def rune_image(name, ground, thread, seed=RUNES["seed"]):
    """A strip of n made-up rune glyphs (2-4 straight strokes between points of a 3 x 4 grid), thread on ground,
    saved to texturas/<name>.png. Made-up on purpose: no real script."""
    import random
    c, n, w, m = RUNES["cell"], RUNES["n"], RUNES["stroke"], RUNES["margin"]
    r = random.Random(seed)
    img = np.ones((c, c * n, 4), np.float32)
    img[..., :3] = ground
    img[..., 3] = 0.0                     # alpha = the thread (embroidery mask and relief)
    ys, xs = np.mgrid[0:c, 0:c * n]
    for g in range(n):
        pts = [(g * c + m + i * (c - 2 * m) / 2, m + j * (c - 2 * m) / 3) for i in range(3) for j in range(4)]
        for _ in range(r.randint(2, 4)):
            (x0, y0), (x1, y1) = r.sample(pts, 2)
            d = np.array([x1 - x0, y1 - y0])
            L = max(np.hypot(*d), 1e-6)
            t = np.clip(((xs - x0) * d[0] + (ys - y0) * d[1]) / L ** 2, 0, 1)
            near = np.hypot(xs - (x0 + t * d[0]), ys - (y0 + t * d[1])) < w / 2
            img[near, :3] = thread
            img[near, 3] = 1.0
    # framing lines along both edges, as a woven border
    img[:6, :, :3] = thread
    img[-6:, :, :3] = thread
    img[:6, :, 3] = img[-6:, :, 3] = 1.0
    path = os.path.join(pp.MAPS, name + ".png")
    os.makedirs(pp.MAPS, exist_ok=True)
    im = bpy.data.images.new(name, c * n, c, alpha=True)
    im.pixels.foreach_set(img[::-1].ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()
    return path


def rune_mat(ob, ground, thread):
    """Satin like the trims (Poly Haven weave and its sheen, author 2026-11-26: the plain band «tiene muy pocas
    texturas») with rune embroidery on top: thread colour and a raised stroke from the glyph mask. Its own UVs along
    the band: u 1 per band width."""
    name = ob.data.materials[0].name + "_runas"
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    path = rune_image(name, [comun.srgb_to_linear(c) for c in ground], [comun.srgb_to_linear(c) for c in thread])
    # the band's UV unit is one band width, not a metre: the weave tiles at the trims' size
    m = pp.pbr_mat(name, dict(at.DECOR_BORDE, col=ground, emit=0.0,
                              **dict(TRIM_FABRIC, rep=TRIM_FABRIC["rep"] * LAPEL["w"])), sheen=TRIM_SHEEN)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1.0 / RUNES["n"], 1.0, 1.0)
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(path, check_existing=True)
    t.image.alpha_mode = "CHANNEL_PACKED"
    nt.links.new(tc.outputs["UV"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    base = bsdf.inputs["Base Color"].links[0].from_socket
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    nt.links.new(t.outputs["Alpha"], mix.inputs["Factor"])
    nt.links.new(base, mix.inputs[6])
    nt.links.new(t.outputs["Color"], mix.inputs[7])
    nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    bump = nt.nodes.new("ShaderNodeBump")              # the thread stands on the satin
    bump.inputs["Strength"].default_value = RUNES["relief"]
    bump.inputs["Distance"].default_value = 0.002
    nt.links.new(t.outputs["Alpha"], bump.inputs["Height"])
    weave = bsdf.inputs["Normal"].links[0].from_socket
    nt.links.new(weave, bump.inputs["Normal"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


OPEN_SNAP = 0.04      # m past the cut line an edge point may sit and still be slid onto it (about a face)
OPEN_RINGS = 4        # skirt rings behind the edge slid to even steps (the trims take up to the fourth)


def open_front(ob, w0, spread, top):
    """Opens the garment down the front: faces whose centre is within w0 + spread * (top - z) of the front centre go
    (basis shape, front half, under `top`). Keys, weights and libre stay with the kept vertices; n_cuerpo / n_falda
    are recounted."""
    me = ob.data
    nf, nk = ob["n_cuerpo"], ob["n_falda"]
    bm = bmesh.new()
    bm.from_mesh(me)
    old = bm.verts.layers.int.new("viejo")
    for v in bm.verts:
        v[old] = v.index
    ay = pp.AXIS[1]
    drop = []
    for f in bm.faces:
        c = f.calc_center_median()
        if c.y < ay and c.z < top and abs(c.x) < w0 + spread * (top - c.z):
            drop.append(f)
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # the cut follows the faces, so its edge came out in steps below the lapels: slide the edge's points across to
    # the cut line (every key by the same amount) and merge the ones a step's flat edge brings together
    keys = list(bm.verts.layers.shape.values())
    edge = []
    for v in bm.verts:
        line = w0 + spread * (top - v.co.z)
        if v.is_boundary and v.co.y < ay and v.co.z < top and abs(v.co.x) < line + OPEN_SNAP:
            dx = math.copysign(line, v.co.x) - v.co.x
            v.co.x += dx
            for k in keys:
                v[k].x += dx
            edge.append(v)
    # a step's flat edge ends with its two points on the line at one height but at two depths (the skirt curves):
    # bring them together (basis and every key) so they merge
    edge.sort(key=lambda v: (v.co.x > 0, v.co.z))
    q = 0
    while q < len(edge):
        e = q + 1
        while e < len(edge) and (edge[e].co.x > 0) == (edge[q].co.x > 0) and edge[e].co.z - edge[e - 1].co.z < 0.004:
            e += 1
        if e - q > 1:
            grp = edge[q:e]
            c = sum((v.co for v in grp), Vector()) / len(grp)
            ck = [sum((v[k] for v in grp), Vector()) / len(grp) for k in keys]
            for v in grp:
                v.co = c
                for k, p in zip(keys, ck):
                    v[k] = p
        q = e
    bmesh.ops.remove_doubles(bm, verts=edge, dist=0.004)
    # the trims are face rings from that edge, and the skirt columns behind it still stepped: slide the next rings
    # of the skirt to even steps from the cut line (a column width fitted down the skirt from the ring after them)
    R = OPEN_RINGS
    skirt = {v for v in bm.verts if nf <= v[old] < nk and v.co.y < ay and v.co.z < top}
    ring, seen, rings = {v for v in skirt if v.is_boundary
                         and abs(abs(v.co.x) - (w0 + spread * (top - v.co.z))) < 1e-4}, set(), []
    for r in range(R + 2):
        seen |= ring
        rings.append(ring)
        ring = {e.other_vert(v) for v in ring for e in v.link_edges} & skirt - seen
    far = rings[R + 1]
    if len(far) > 3:
        zz = np.array([v.co.z for v in far])
        cw = np.array([(abs(v.co.x) - w0 - spread * (top - v.co.z)) / (R + 1) for v in far])
        fit = np.polyfit(zz, cw, 1)
        for r in range(1, R + 1):
            for v in rings[r]:
                line = w0 + spread * (top - v.co.z)
                dx = math.copysign(line + r * max(np.polyval(fit, v.co.z), 0.005), v.co.x) - v.co.x
                v.co.x += dx
                for k in keys:
                    v[k].x += dx
    kept = np.array([v[old] for v in bm.verts])
    bm.verts.layers.int.remove(old)
    bm.to_mesh(me)
    bm.free()
    me.update()
    ob["n_cuerpo"], ob["n_falda"] = int((kept < nf).sum()), int((kept < nk).sum())
    print("frente abierto: %d caras fuera" % len(drop))


LAPEL = dict(w=0.05, point=0.0)       # m wide; xs/top/bottom/spread from the opening


def lapels(ob, w0, spread, top, bottom, ground, thread):
    """Lapels over the opening's edges (the cut through the dense bodice is jagged): rune bands centred on the edge,
    from the collar down to the skirt top."""
    b = dict(LAPEL, xs=(-w0, w0), spread=spread, top=top / tb.ZK, bottom=bottom / tb.ZK)
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    V = band_geometry(P, b)[0]
    zz = V[:, 2]
    per_row = 4
    uv = np.zeros((len(V), 2))
    for i in range(len(V)):
        row = (i // per_row) % BAND["n"]
        e = (i % per_row) // 2
        uv[i] = ((top - zz[i]) / b["w"], e)
    _child(ob, ob.name + "_solapas", lambda Q: band_geometry(Q, b), lambda V_: _weights_near(ob, V_), np.zeros(len(V)),
           rune_mat(ob, ground, thread), uv=uv)


def lining(ob, colour):
    """The lining: the garment's back faces in another colour (Blender sheets; Unity needs a two-sided shader with a
    back colour)."""
    for m in ob.data.materials[:1]:
        nt = m.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        src = bsdf.inputs["Base Color"].links[0].from_socket
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        nt.links.new(geo.outputs["Backfacing"], mix.inputs["Factor"])
        nt.links.new(src, mix.inputs[6])
        mix.inputs[7].default_value = tuple(comun.srgb_to_linear(c) for c in colour) + (1.0,)
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])


# ------------------------------------------------------------------ hood (down on the back; up: its own piece)
# References (anime mage hoods, 2026-11-25): a bigger soft hood with folds that meet at the back and a point that hangs
# down the back, a thick rolled edge round the face that stands out over the brow, a lining of another colour inside,
# and a short mantle over the shoulders the hood grows from. Both hoods are two layers (outer: the coat's material,
# inner: the lining) joined by a rolled rim in the trim, so Unity needs no two-sided shader.

HOOD_XMAX = 0.16
HOOD = dict(nu=64, open=2.6,            # columns over +-open rad around the neck from the back centre (front open)
            thick=0.0, rim_cols=3,      # one layer (a 12 mm shell read as plasticine; at 4 mm the lining poked
                                        # through the folds); the lining is the back face, as on the coat
            folds=5, fold_amp=0.06,     # soft folds round the hood, growing toward its top
            # lying: a mantle over the shoulders, then the sack down the back with its point
            mantle=0.11, mantle_out=0.02, nv_mantle=7, down=0.18, sack=0.05, tip=0.08, nv=18,   # (author: the lying
                                                            # one read too big next to the worn one: 0.24/0.07/0.12)
            # worn: over the head, the brow edge out in front, the point hanging back
            head_r=0.18, head_up=0.07, head_back=0.04, brow=0.045, peak=0.07, face=0.5, face_top=0.95, nv_up=22,
            # worn over hair (author 2026-11-25: «al ponérsela es pequeña... no se ve el pelo»): the run collides
            # with an ellipsoid round the head the size of a medium bob (pelo_media_melena), centre and radii from
            # the Head bone
            hair_c=(0.0, 0.075, 0.09), hair_r=(0.155, 0.15, 0.165))   # x 0.135 was narrower than the hair: pushed out at the sides, the back centre buckled
# the cloth run that gives the hoods real folds (author 2026-11-25: «gruesa y muy toon... parece plastilina»)
CROWN_SMOOTH = dict(rows=8, iters=6, k=0.5)     # rows under the point smoothed after the cloth run, passes, weight
HOOD_SIM = dict(fps=24, frames=45, quality=8, mass=0.15, tension=12.0, bending=0.4, air=1.5, dist=0.004,
                slack=0.06, body_out=0.004)


def _section_ring(Q, nf, z, phis, extra):
    """Points round the garment's section at z (fitted part only) at hood angles phis (0 = back), `extra` out."""
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, 120, endpoint=False)
    R = _section(Q, z, ts, xmax=HOOD_XMAX * tb.ZK)     # the whole garment (the fitted part alone ends at the waist);
    # the torso only: with the T pose's arms in it the mantle stuck out like wings
    out = []
    for p, e in zip(phis, np.broadcast_to(extra, len(phis))):
        t = math.pi - p
        r = np.interp(((t + math.pi) % (2 * math.pi)) - math.pi, ts, R, period=2 * math.pi) + e
        out.append((ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z))
    return np.array(out)


def _grid_faces(nu, nv, off=0):
    return [(off + j * nu + i, off + j * nu + i + 1, off + (j + 1) * nu + i + 1, off + (j + 1) * nu + i)
            for j in range(nv - 1) for i in range(nu - 1)]


def _thicken(V, nu, nv, t):
    """Outer grid V (nu x nv) and an inner copy t inward, joined by a rim round the grid's edge. Returns V, F and the
    face counts (outer, inner, rim): the inner takes the lining, the rim the trim."""
    F = _grid_faces(nu, nv)
    if not t:
        return V, F, (len(F), 0, 0)
    N = np.zeros_like(V)
    for a, b, c, d in F:
        n = np.cross(V[c] - V[a], V[d] - V[b])
        for k in (a, b, c, d):
            N[k] += n
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-9)[:, None]
    if np.mean(np.sum(N * (V - V.mean(0)), 1)) < 0:     # outward: the grid's winding pointed in, and the lining
        N = -N                                          # layer came out on top of the coat's
    n = len(V)
    W = np.vstack([V, V - N * t])
    inner = [tuple(n + k for k in f[::-1]) for f in F]
    edge = ([(0, i) for i in range(nu)] + [(j, nu - 1) for j in range(nv)] +
            [(nv - 1, i) for i in range(nu - 1, -1, -1)] + [(j, 0) for j in range(nv - 1, -1, -1)])
    loop = [j * nu + i for j, i in edge]
    loop = [k for q, k in enumerate(loop) if q == 0 or k != loop[q - 1]]
    if loop[-1] == loop[0]:
        loop = loop[:-1]
    rim = [(loop[q], loop[(q + 1) % len(loop)], n + loop[(q + 1) % len(loop)], n + loop[q]) for q in range(len(loop))]
    return W, F + inner + rim, (len(F), len(inner), len(rim))


def _settle(V, F, pin, colliders, sk=None):
    """A cloth run on the grid (V, F) in the rest pose: `pin` (0..1) holds, gravity and a little slack make the folds,
    `colliders` stop it. Returns the settled points."""
    sk = sk or HOOD_SIM
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = sk["fps"], 1.0
    me = bpy.data.meshes.new("_capucha_sim")
    me.from_pydata([tuple(v) for v in V], [], F)
    c = bpy.data.objects.new("_capucha_sim", me)
    scene.collection.objects.link(c)
    g = c.vertex_groups.new(name="pin")
    for i in np.where(pin > 1e-3)[0]:
        g.add([int(i)], float(pin[i]), "REPLACE")
    added = []
    for o in colliders:
        if not any(m.type == "COLLISION" for m in o.modifiers):
            added.append((o, o.modifiers.new("Collision", "COLLISION")))
            o.collision.thickness_outer = sk["body_out"]
    m = c.modifiers.new("Cloth", "CLOTH")
    st = m.settings
    st.quality, st.mass, st.air_damping = sk["quality"], sk["mass"], sk["air"]
    st.tension_stiffness = st.compression_stiffness = st.shear_stiffness = sk["tension"]
    st.bending_stiffness = sk["bending"]
    st.shrink_min = -sk["slack"]
    st.vertex_group_mass = "pin"
    st.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    m.point_cache.frame_start, m.point_cache.frame_end = 1, sk["frames"]
    for f in range(1, sk["frames"] + 1):
        scene.frame_set(f)
    ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([v.co for v in ev.to_mesh().vertices])
    ev.to_mesh_clear()
    bpy.data.objects.remove(c)
    bpy.data.meshes.remove(me)
    for o, mod in added:
        o.modifiers.remove(mod)
    scene.frame_set(1)
    print("capucha asentada: se movio p50 %.1f p99 %.1f mm" % tuple(np.percentile(np.linalg.norm(X - V, axis=1), [50, 99]) * 1000))
    return X


def _hood_down_outer(Q, nf):
    """Lying: the mantle from the collar top round the shoulders, then the sack down the back to a point, soft folds.
    The garment's section is read from a table of heights (one hull per point made every shape key slow)."""
    h = HOOD
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, 120, endpoint=False)
    top = Q[:nf][np.abs(Q[:nf, 0]) < 0.06, 2].max()
    base = top - h["mantle"] * tb.ZK
    zg = np.linspace(base - (h["down"] + h["tip"]) * tb.ZK - 0.01, top, 24)
    RT = np.array([_section(Q, z, ts, xmax=HOOD_XMAX * tb.ZK) for z in zg])

    def point(z, p, extra):
        t = math.pi - p
        tt = ((t + math.pi) % (2 * math.pi)) - math.pi
        Rz = np.array([np.interp(tt, ts, RT[k], period=2 * math.pi) for k in range(len(zg))])
        r = np.interp(z, zg, Rz) + extra
        return (ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z)
    phis = np.linspace(-h["open"], h["open"], h["nu"])
    rows = []
    for j in range(h["nv_mantle"]):                 # mantle: out over the shoulders
        v = j / (h["nv_mantle"] - 1)
        rows.append([point(top - v * h["mantle"] * tb.ZK, p, 0.008 + h["mantle_out"] * v) for p in phis])
    for j in range(1, h["nv"]):                     # the sack on the back, longer at the back point
        v = j / (h["nv"] - 1)
        rows.append([point(base - v * (h["down"] + h["tip"] * max(0.0, math.cos(p)) ** 3) * tb.ZK, p,
                           0.008 + h["mantle_out"] * (1 - v) + h["sack"] * math.sin(math.pi * v) *
                           max(0.0, math.cos(p)) ** 0.7) for p in phis])
    V = np.array(rows, float).reshape(-1, 3)
    nv = len(rows)
    for j in range(nv):                             # folds: a soft wave round the mantle and the sack
        a = h["fold_amp"] * 0.4 * math.sin(math.pi * j / (nv - 1))
        for i, p in enumerate(phis):
            k = j * h["nu"] + i
            V[k, :2] = ax + (V[k, :2] - ax) * (1 + a * math.sin(h["folds"] * p))
    return V, nv


def thread_mat(ob, colour):
    """The trim slot as metal thread on the scratched 2k steel (author 2026-11-27, «ponles las texturas para que se vea
    más bonito»: gold trims as dyed linen read as flat plastic). Call before the first trim of a Rare or better piece;
    trim_mat then returns it."""
    name = ob.data.materials[0].name + "_ribete"
    return bpy.data.materials.get(name) or pp.pbr_mat(
        name, dict(pp.SOFT["acero_borde"], col=colour, grain=5.0, mix=0.5, nor=2.2, rough=(0.25, 0.6)))


def trim_mat_of(me, colour):
    m = bpy.data.materials.get(me.materials[0].name + "_ribete") or pp.pbr_mat(
        me.materials[0].name + "_ribete", dict(at.DECOR_BORDE, col=colour, emit=0.0, **TRIM_FABRIC), sheen=TRIM_SHEEN)
    if m.name not in me.materials:
        me.materials.append(m)
    return list(me.materials).index(m)


def lining_mat_of(me, colour):
    """The lining as its own slot (the tailor tints it like every part)."""
    name = me.materials[0].name + "_forro"
    m = bpy.data.materials.get(name) or pp.pbr_mat(name, dict(at.DECOR_BORDE, col=colour or (0.72, 0.55, 0.30),
                                                               emit=0.0, **TRIM_FABRIC), sheen=TRIM_SHEEN)
    if m.name not in me.materials:
        me.materials.append(m)
    return list(me.materials).index(m)


def _hood_mats(me, n0, nu, no, ni, colour, lining_colour, closed_from=None):
    """Outer faces by the open edges and the rim: trim; inner: lining. From row `closed_from` the edges are sewn
    together at the crown: no trim there (it drew a gold stripe over the top)."""
    trim = trim_mat_of(me, colour)
    lin = lining_mat_of(me, lining_colour)
    for q, p in enumerate(me.polygons[n0:]):
        if q < no:
            i = q % (nu - 1)
            if closed_from is not None and q // (nu - 1) >= closed_from - 1:
                continue
            if i < HOOD["rim_cols"] or i >= nu - 1 - HOOD["rim_cols"]:
                p.material_index = trim
        elif q < no + ni:
            p.material_index = lin
        else:
            p.material_index = trim


def hood_down(ob, colour, lining_colour=None):
    """The hood lying on the back with its mantle: its own piece on the coat's rig, keys and weights (the inventory
    switch hides it when the hood goes up; joined to the coat it showed through the worn one). Two layers (outer
    coat, inner lining) and a rolled rim in the trim."""
    nf = ob["n_cuerpo"]
    nu = HOOD["nu"]
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    raw0, nv = _hood_down_outer(P, nf)
    pin = np.zeros(len(raw0))
    pin[:nu] = 1.0                                     # the ring round the collar holds; the rest lies down
    pin[nu:2 * nu] = 0.5
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("humano_"))  # him: no Bust_Max
    rig = ob.parent
    tb.pg.reset_pose(rig)
    settled = _settle(raw0, _grid_faces(nu, nv), pin, [body, ob])

    def geo(Q):           # every key: the settled hood plus how the raw one moves with that key
        V = settled + (_hood_down_outer(Q, nf)[0] - raw0)
        W, F, _ = _thicken(V, nu, nv, HOOD["thick"])
        return W, F
    W0, F0, (no, ni, nr) = _thicken(settled, nu, nv, HOOD["thick"])
    c = _child(ob, ob.name + "_capucha_caida", geo, lambda V: _weights_near(ob, V), np.zeros(len(W0)),
               ob.data.materials[0], join=False)
    pp.world_uv(c)                                    # the coat's maps are read by UV
    _hood_mats(c.data, 0, nu, no, ni, colour, lining_colour)
    c["capucha"] = "caida"                            # shown while the hood is down (the inventory switch)
    return c


def hood_up(ob, rig, colour, lining_colour=None):
    """The hood worn: its own piece on UpperChest, Neck and Head (the inventory switch shows it and hides the lying
    one; Unity treats it as a helmet: it hides a cap and tucks the hair, not a mask or a diadem). The same mantle
    over the shoulders, then up over the head: bigger and soft, folds meeting at the back, the brow edge out in
    front, the point hanging down the back; two layers and a rolled rim."""
    h = HOOD
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    nf = ob["n_cuerpo"]
    top = P[:nf][np.abs(P[:nf, 0]) < 0.06, 2].max()
    nu, nm = h["nu"], h["nv_mantle"]
    phis0 = np.linspace(-h["open"], h["open"], nu)
    rows = [_section_ring(P, nf, top - (1 - j / (nm - 1)) * h["mantle"] * tb.ZK, phis0,
                          0.008 + h["mantle_out"] * (1 - j / (nm - 1))) for j in range(nm)]
    ring = rows[-1]
    head = np.array(rig.matrix_world @ rig.data.bones["Head"].head_local)
    C = head + np.array([0.0, h["head_back"] * tb.ZK, h["head_up"] * tb.ZK])
    closed = []
    for j in range(1, h["nv_up"]):
        v = j / (h["nv_up"] - 1)
        e = math.radians(-40 + 130 * v)
        half = h["face"] * (1 - tb.smoothstep(0.2, h["face_top"], e))
        if half < 1e-4:
            closed.append(len(rows))       # the face opening has closed: its two edge columns meet at the back
        phis = np.linspace(-(math.pi - half), math.pi - half, nu)
        row = []
        for i, p in enumerate(phis):
            d = np.array([math.sin(p), math.cos(p), 0.0])
            rr = h["head_r"] * tb.ZK * (1 + h["fold_amp"] * v * math.sin(h["folds"] * p))
            s_ = C + rr * (math.cos(e) * d + math.sin(e) * np.array([0, 0, 1.0]))
            # a soft point back and up, the same shift for every column near the crown (per column it split the pole
            # and tore the crown; one hanging down tore it too)
            s_ = s_ + np.array([0.0, 1.0, 0.5]) * h["peak"] * tb.ZK * v ** 4
            front = max(0.0, -math.cos(p)) ** 2
            s_ = s_ + np.array([0, -h["brow"] * front * tb.smoothstep(0.3, 1.0, v), 0.0])          # the brow stands out
            row.append(ring[i] + (s_ - ring[i]) * tb.smoothstep(0.0, 0.3, v))
        rows.append(np.array(row))
    V = np.vstack(rows)
    nv = len(rows)
    # the cloth run: the collar ring holds and the face edge a little (keeps the opening), the rest falls on the head
    # and the shoulders into folds
    pin = np.zeros(len(V))
    for j in range(nm):                # the collar row holds and the mantle under it less and less, so it lies on the
        pin[j * nu:(j + 1) * nu] = 0.25 + 0.75 * j / (nm - 1)   # shoulders (its bottom row pinned stood out like a
                                                                # shelf; free, it crumpled into a ruff at the neck)
    for j in range(nm, nv):            # the face edge holds (it crumpled), the crown a little (it slid off back)
        v = (j - nm) / max(nv - 1 - nm, 1)
        for i in (0, 1, 2, nu - 3, nu - 2, nu - 1):
            pin[j * nu + i] = max(pin[j * nu + i], 0.7)
        for i in range(nu):
            pin[j * nu + i] = max(pin[j * nu + i], 0.45 * tb.smoothstep(0.7, 1.0, v))
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("humano_"))  # him: no Bust_Max
    # settled with the arms down (the hood only follows chest, neck and head, which the arms do not move): in the T
    # pose the mantle lay over the arm roots and stood up at the shoulders once the arms came down (author 2026-11-25)
    tb.pg.reset_pose(rig)
    tb.fp.arms_down(rig, 1.0)
    bpy.context.view_layer.update()
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=1.0)
    hair = bpy.context.active_object
    hair.scale = tuple(r * tb.ZK for r in h["hair_r"])
    hair.location = tuple(head + np.array(h["hair_c"]) * tb.ZK)
    bpy.context.view_layer.update()
    V = _settle(V, _grid_faces(nu, nv), pin, [body, hair, ob])
    bpy.data.objects.remove(hair)
    tb.pg.reset_pose(rig)
    for j in closed:                   # sew the crown: the two edge columns drifted apart into a slit (author 2026-11-25)
        a, b = j * nu, j * nu + nu - 1
        V[a] = V[b] = (V[a] + V[b]) / 2
    # the cloth run pinched the back of the crown near the point into a crease (faces edge on, author 2026-11-25:
    # a line of lining down the back once the hood moved): smooth the crown rows, round the sewn seam
    G = V.reshape(nv, nu, 3)
    top0 = max(nv - CROWN_SMOOTH["rows"], closed[0] if closed else nv)
    for _ in range(CROWN_SMOOTH["iters"]):
        L = G.copy()
        for j in range(top0, nv - 1):
            for i in range(nu):
                il = i - 1 if i > 0 else nu - 2           # sewn: column 0 is column nu - 1
                ir = i + 1 if i < nu - 1 else 1
                L[j, i] = (G[j, il] + G[j, ir] + G[j - 1, i] + G[j + 1, i]) / 4
        G[top0:nv - 1] = G[top0:nv - 1] * (1 - CROWN_SMOOTH["k"]) + L[top0:nv - 1] * CROWN_SMOOTH["k"]
        for j in closed:
            G[j, 0] = G[j, nu - 1] = (G[j, 0] + G[j, nu - 1]) / 2
    V = G.reshape(-1, 3)
    V[(nv - 1) * nu:] = V[(nv - 1) * nu:].mean(0)     # the top row is one point (the pole opened into a hole)
    W, F, (no, ni, nr) = _thicken(V, nu, nv, h["thick"])
    me = bpy.data.meshes.new(ob.name + "_capucha")
    me.from_pydata(W.tolist(), [], F)
    me.update()
    # outward by hand (recalc gets lost at the crown, where every column meets): the lining is the inner layer
    cen = W[:len(V)].mean(0)
    out = np.mean([(np.array(p.center) - cen) @ np.array(p.normal) for p in me.polygons[:no]])
    if out < 0:
        me.flip_normals()
    up = bpy.data.objects.new(ob.name + "_capucha", me)
    bpy.context.scene.collection.objects.link(up)
    pp.world_uv(up)                                   # the coat's maps are read by UV
    me.materials.append(ob.data.materials[0])
    _hood_mats(me, 0, nu, no, ni, colour, lining_colour, closed[0] if closed else None)
    up["costura_desde"] = closed[0] if closed else -1      # rows whose edge columns are sewn (Unity Cloth welds them)
    for g in ("UpperChest", "Neck", "Head"):
        up.vertex_groups.new(name=g)
    for k in range(len(W)):
        j = (k % len(V)) // nu
        w = tb.smoothstep(nm, nm + 3, j)          # the mantle on the chest, the hood on the head
        if w > 0:
            up.vertex_groups["Head"].add([k], float(w), "REPLACE")
        if w < 1:
            up.vertex_groups["Neck" if j >= nm - 1 else "UpperChest"].add([k], float(1 - w), "REPLACE")
    for p in me.polygons:
        p.use_smooth = True
    up.parent = rig
    up.modifiers.new("Armature", "ARMATURE").object = rig
    up["pieza"] = "casco"
    up["capucha"] = True
    up.hide_render = up.hide_viewport = True     # shown when the inventory switch puts it on
    print("capucha puesta: %d vertices" % len(W))
    return up


# ------------------------------------------------------------------ cloth that reads as cloth

WRINKLE = dict(n=60, fmin=10, fmax=22, strength=0.08, seed=11)  # ridges per tile, their frequency, relief (2.2 and
                                                                 # frequencies 1-8 read as marble, 0.2 as foil)


def wrinkle(mat, w=WRINKLE):
    """Fine wrinkles added to a cloth material's tiling normal map (author 2026-11-25: «que la tela sea más tela y no
    tan plana»): a tileable height field of fine crinkles in every direction blended with the weave (UDN) and
    written back to <mat>_nor.png, the map Unity reads too. Once per material."""
    if mat.get("arrugas"):
        return
    import random
    t = next((n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and n.image.filepath.endswith("_nor.png")),
             None)
    if t is None:
        return
    img = t.image
    W, H = img.size
    px = np.array(img.pixels[:], np.float32).reshape(H, W, 4)
    r = random.Random(w["seed"])
    v, u = np.mgrid[0:H, 0:W] / np.array([H, W])[:, None, None]
    h = np.zeros((H, W), np.float32)
    for _ in range(w["n"]):
        # integer frequencies (the map still tiles), every direction: the world UV islands are turned at random, so a
        # "vertical" ridge came out any way and showed the islands' cuts
        f, ang = r.uniform(w["fmin"], w["fmax"]), r.uniform(0, math.pi)
        fx, fy = round(f * math.cos(ang)) or 1, round(f * math.sin(ang))
        a = r.uniform(0.3, 1.0) / (abs(fx) + abs(fy))
        h += a * np.sin(2 * math.pi * (fx * u + fy * v) + r.uniform(0, 2 * math.pi)) ** 3   # sharp crests
    gy, gx = np.gradient(h)
    n2 = np.dstack([-gx * W * w["strength"] / 40.0, -gy * H * w["strength"] / 40.0, np.ones_like(h)])
    n1 = px[..., :3] * 2 - 1
    out = np.dstack([n1[..., 0] + n2[..., 0], n1[..., 1] + n2[..., 1], n1[..., 2]])
    out /= np.linalg.norm(out, axis=2, keepdims=True)
    px[..., :3] = out * 0.5 + 0.5
    img.pixels.foreach_set(px.ravel())
    path = bpy.path.abspath(img.filepath)
    img.filepath_raw, img.file_format = path, "PNG"
    img.save()
    mat["arrugas"] = True
    print("arrugas en %s" % mat.name)
