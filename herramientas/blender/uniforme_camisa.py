"""The white shirt of the school uniform (uniforme_f.py, both sexes), built instead of VRoid's scraps (the author's review
2026-11-30: torn collar, placket and sleeves, skin in the armpits): a panel under the vest's V copied from the vest's own
faces, a collar lofted round the neck, and one tube per sleeve that starts on the vest's armhole edge. Where a part meets
the vest it takes the vest's vertices, weights and keys: no gap can open between them.
"""
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

import adornos as ad
import armadura_peto_placas as pp
import tela_base as tb

GAP = 0.002             # m: the shirt lies this far under the vest
TUCK_GAP = 0.0033      # and the sleeve's end further in under it
PANEL = dict(x=0.085, under=0.03, neck=0.03)     # m: half width of the panel, under the V's tip, and round the neck hole
COLLAR = dict(n=81, open=-1.5, stand=(None, 0.031), skin=0.0035, fold=0.0035, thick=0.0026, stand_thick=0.0009, over=0.0055,
              leaf=0.042, point=(0.046, 0.062), front=80.0, pit=0.012, bulge=0.004, rows=8)
# n columns, degrees each side of the middle left open (under 0: they overlap), stand height (front: set by the pit of the neck), m off the neck, thickness of the fold
# and of the cloth, m over the vest, leaf length down from the fold, its two points (x, and m under the fold in front), degrees over which
# its edge runs from them
SLEEVE = dict(cols=72, tuck=0.014, ease=(0.006, 0.015), hem=0.50, rows=16, blend=0.40, cuff=0.022, step=0.0012, lip=0.0025, lining=0.022)
# columns round it at most; m the sleeve goes in under the vest's edge, m off the arm at the shoulder and at the hem, the hem as a share of the
# upper arm, rows, share of the length over which it leaves the armhole, the hem's fold (height, step) and lining
LOOP_SMOOTH = 20        # rounds along the vest's open edges (neck and armholes)


def loops(ob, vest=lambda p: p.material_index != 1):
    """Ordered open edges of the vest: lists of vertex indices."""
    count = {}
    for p in ob.data.polygons:
        if vest(p):
            vs = list(p.vertices)
            for a, b in zip(vs, vs[1:] + vs[:1]):
                k = (min(a, b), max(a, b))
                count[k] = count.get(k, 0) + 1
    link = {}
    for (a, b), n in count.items():
        if n == 1:
            link.setdefault(a, []).append(b)
            link.setdefault(b, []).append(a)
    out, todo = [], set(link)
    while todo:
        lp = [min(todo)]
        todo.discard(lp[0])
        while True:
            nxt = [v for v in link[lp[-1]] if v in todo]
            if not nxt:
                break
            lp.append(nxt[0])
            todo.discard(nxt[0])
        out.append(lp)
    return out


def coords(ob):
    return {k.name: np.array([v.co for v in k.data]) for k in ob.data.shape_keys.key_blocks}


def put(ob, Qs):
    for k in ob.data.shape_keys.key_blocks:
        k.data.foreach_set("co", Qs[k.name].ravel())
    ob.data.vertices.foreach_set("co", Qs[ob.data.shape_keys.key_blocks[0].name].ravel())
    ob.data.update()


def neighbour_mean(me):
    """X -> the mean of every vertex's neighbours."""
    E = np.array([e.vertices[:] for e in me.edges])
    a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
    n = len(me.vertices)
    deg = np.maximum(np.bincount(a, minlength=n), 1)
    return lambda X: np.column_stack([np.bincount(a, X[b, c], n) / deg for c in range(X.shape[1])])


def smooth_loops(ob, lps, rounds=LOOP_SMOOTH):
    """The vest's open edges evened out along themselves on the basis and every key, and the two rings behind them a
    little, so the edge leaves no teeth."""
    nb = [[] for _ in ob.data.vertices]
    for e in ob.data.edges:
        a, b = e.vertices
        nb[a].append(b)
        nb[b].append(a)
    Qs = coords(ob)
    for lp in lps:
        edge = set(lp)
        ring1 = {w for v in lp for w in nb[v]} - edge
        ring2 = {w for v in ring1 for w in nb[v]} - edge - ring1
        ring = sorted(ring1 | ring2)
        ix = np.array(lp)
        for Q in Qs.values():
            for _ in range(rounds):
                P = Q[ix]
                Q[ix] = 0.5 * P + 0.25 * (np.roll(P, 1, 0) + np.roll(P, -1, 0))
            for _ in range(4):
                Q[ring] = [0.5 * Q[v] + 0.5 * Q[nb[v]].mean(0) for v in ring]
    put(ob, Qs)


def drop_shirt(ob):
    """VRoid's shirt faces go."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 1], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()


def cut_armholes(ob, inside=0.005):
    """VRoid's girl's vest folds over itself at the armholes (teeth over the sleeve): each is cut again with one slanted plane,
    `inside` of the old edge, down to its lowest point."""
    Q0 = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    ob.data.vertices.foreach_set("co", Q0.ravel())
    holes = [Q0[lp] for lp in loops(ob) if abs(Q0[lp][:, 0].mean()) > 0.08]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    for P in holes:
        sg = np.sign(P[:, 0].mean())
        z0, z1 = P[:, 2].min() - inside, P[:, 2].max()
        x = np.abs(P[:, 0])
        xt = x[P[:, 2] > z1 - 0.25 * (z1 - z0)].min() - inside
        xb = np.percentile(x[P[:, 2] < z0 + 0.5 * (z1 - z0)], 10) - inside
        slope = (xt - xb) / (z1 - z0)
        out = lambda c: sg * c.x > xb + slope * (c.z - z0) and c.z > z0  # noqa: E731
        for co, no in (((sg * xb, 0, z0), (sg, 0, -slope)), ((0, 0, z0), (0, 0, 1))):
            fs = [g for g in bm.faces if g.calc_center_median().x * sg > 0.06 and max(v.co.z for v in g.verts) > z0 - 0.001]
            geo = list({v for g in fs for v in g.verts}) + list({e for g in fs for e in g.edges}) + fs
            bmesh.ops.bisect_plane(bm, geom=geo, plane_co=co, plane_no=no, dist=1e-5)
        bmesh.ops.delete(bm, geom=[g for g in bm.faces if out(g.calc_center_median())], context="FACES")
        print("sisa: x %.3f abajo, %.3f arriba, z %.3f" % (xb, xt, z0))
    seen, isl = set(), []
    for f0 in bm.faces:
        if f0 in seen:
            continue
        st, c = [f0], []
        seen.add(f0)
        while st:
            f = st.pop()
            c.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        st.append(g)
        isl.append(c)
    big = max(isl, key=len)
    bmesh.ops.delete(bm, geom=[f for c in isl if c is not big for f in c], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()


def _tris(ob, pick):
    ob.data.calc_loop_triangles()
    return np.array([t.vertices[:] for t in ob.data.loop_triangles if pick(ob.data.polygons[t.polygon_index])])


def panel(ob, vneck):
    """Before the V is cut: the vest's faces round it and round the neck hole, copied GAP inside (material 1)."""
    me = ob.data
    Q0 = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    neck = max((lp for lp in loops(ob) if np.abs(Q0[lp][:, 0].mean()) < 0.03), key=lambda lp: Q0[lp][:, 2].mean())
    t = ad._tree(Q0[neck])
    ay = pp.AXIS[1]
    bm = bmesh.new()
    bm.from_mesh(me)
    sel = []
    for f in bm.faces:
        c = f.calc_center_median()
        front = c.y < ay and abs(c.x) < PANEL["x"] and c.z > vneck["bottom"] - PANEL["under"]
        if f.material_index == 0 and (front or t.find(c)[2] < PANEL["neck"]):
            sel.append(f)
    for f in bmesh.ops.duplicate(bm, geom=sel)["geom"]:
        if isinstance(f, bmesh.types.BMFace):
            f.material_index = 1
    bm.to_mesh(me)
    bm.free()
    me.update()
    T = _tris(ob, lambda p: p.material_index == 1)
    mine = np.unique(T)
    Qs = coords(ob)
    for Q in Qs.values():
        Q[mine] -= tb.vnormals(Q, T)[mine] * GAP
    put(ob, Qs)
    print("pechera: %d caras" % (len(T) // 2))


def neck_edge(ob):
    """The panel's neck edge, ordered (before anything else white is added)."""
    Q0 = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    lps = loops(ob, vest=lambda p: p.material_index == 1)
    return max((lp for lp in lps if np.abs(Q0[lp][:, 0].mean()) < 0.03), key=lambda lp: Q0[lp][:, 2].mean())


class Skin:
    """The body's skin per key, with rays and bindings."""

    def __init__(self, body, rig):
        body.data.calc_loop_triangles()
        self.T = np.array([t.vertices[:] for t in body.data.loop_triangles])
        self.K = {k.name: np.array([v.co for v in k.data]) for k in body.data.shape_keys.key_blocks}
        self.base = body.data.shape_keys.key_blocks[0].name
        self.P = self.K[self.base]
        self.names = [g.name for g in body.vertex_groups]
        W = np.zeros((len(self.P), len(self.names)))
        for v in body.data.vertices:
            for g in v.groups:
                W[v.index, g.group] = g.weight
        self.W = W / np.maximum(W.sum(1), 1e-9)[:, None]
        self.rig = rig

    def joint(self, bone):
        return np.array(self.rig.matrix_world @ self.rig.data.bones[bone].head_local)

    def part(self, bones):
        """Triangles whose vertices weigh mostly on those bones."""
        w = self.W[:, [i for i, n in enumerate(self.names) if n in bones]].sum(1)
        return self.T[(w[self.T] > 0.4).all(1)]

    def at(self, key):
        return self.K.get(key, self.P)


def _weights(ob, skin, W):
    """Skin weights as columns of ob's groups."""
    col = {g.name: g.index for g in ob.vertex_groups}
    out = np.zeros((len(W), len(ob.vertex_groups)))
    for i, n in enumerate(skin.names):
        if n in col:
            out[:, col[n]] += W[:, i]
    return out


def _own_weights(ob):
    W = np.zeros((len(ob.data.vertices), len(ob.vertex_groups)))
    for v in ob.data.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    return W


def _trim_weights(W):
    np.put_along_axis(W, np.argsort(W, 1)[:, :-tb.MAX_BONES], 0.0, 1)
    W[W < 1e-3] = 0.0
    return W / np.maximum(W.sum(1), 1e-9)[:, None]


def _grid(nr, nc, closed, off=0):
    F = []
    for r in range(nr - 1):
        for c in range(nc if closed else nc - 1):
            d = (c + 1) % nc
            F.append((off + r * nc + c, off + r * nc + d, off + (r + 1) * nc + d, off + (r + 1) * nc + c))
    return F


def _unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def sleeves(ob, rig, skin, mat):
    me = ob.data
    s = SLEEVE
    Q0 = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    VT = _tris(ob, lambda p: p.material_index != 1)
    OW = _own_weights(ob)
    holes = [lp for lp in loops(ob) if abs(Q0[lp][:, 0].mean()) > 0.08 and len(lp) > 30]
    assert len(holes) == 2, [len(h) for h in holes]
    for lp in holes:
        side = "Left" if Q0[lp][:, 0].mean() > 0 else "Right"
        A, E = skin.joint(side + "UpperArm"), skin.joint(side + "LowerArm")
        d = _unit(E - A)
        e1 = _unit(np.cross(d, (0, 1, 0)))
        e2 = np.cross(d, e1)
        hem = s["hem"] * np.linalg.norm(E - A)
        L = np.array(lp)
        rel = Q0[L] - A
        ang = np.unwrap(np.arctan2(rel @ e2, rel @ e1))
        if ang[-1] < ang[0]:
            L, ang, rel = L[::-1], ang[::-1], rel[::-1]
        step = max(1, round(len(L) / SLEEVE["cols"]))
        L, ang, rel = L[::step], ang[::step], rel[::step]
        n = len(L)
        # the columns' angles round the arm, growing evenly enough
        want = np.linspace(0, 2 * np.pi, n, endpoint=False)
        ang = 0.5 * (ang - (ang - want).mean()) + 0.5 * want + (ang - want).mean()
        ang = np.maximum.accumulate(ang)
        arm = skin.part({side + "UpperArm", side + "LowerArm"})
        bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P], [tuple(t) for t in arm])
        s0 = np.minimum(rel @ d, 0.6 * hem)
        rows_u = np.linspace(0, 1, s["rows"])
        at_s = [s0 + (hem - s0) * u for u in rows_u[1:]]
        offs = [np.interp(u, (0, 1), s["ease"]) + (s["step"] if (1 - u) * (hem - s0.mean()) < s["cuff"] else 0.0) for u in rows_u[1:]]
        ws = [float(tb.smoothstep(0, s["blend"], u)) for u in rows_u[1:]]
        # the hem's fold reads as a step: a row right at it
        # the lining inside the hem
        at_s += [np.full(n, hem), np.full(n, hem - s["lining"])]
        offs += [s["ease"][1] + s["step"] - s["lip"]] * 2
        ws += [1.0, 1.0]
        dirs = np.cos(ang)[:, None] * e1 + np.sin(ang)[:, None] * e2
        bound = []
        for a, off in zip(at_s, offs):
            pts = []
            for j in range(n):
                hit = None
                x = a[j]
                while hit is None and x < hem + 0.02:      # towards the torso the ring has no arm skin below: the nearest that has
                    hit = bvh.ray_cast(Vector(A + d * x + dirs[j] * 0.4), Vector(-dirs[j]), 0.4)[0]
                    x += 0.004
                pts.append(np.array(hit))
            R = np.array(pts)
            rad = np.linalg.norm(R - A - ((R - A) @ d)[:, None] * d, axis=1)
            for _ in range(6):      # the ring evened out: no muscle bump reads as a fold
                rad = np.maximum(rad, 0.5 * rad + 0.25 * (np.roll(rad, 1) + np.roll(rad, -1)))
            C = A + a[:, None] * d + dirs * (rad + off)[:, None]
            tri, bary, _ = tb.bary_bind(C, skin.P, arm)
            # the weights of the skin under it, chest or arm: with the arm's alone it sank into the chest with the arms down
            wt, wb, _ = tb.bary_bind(C, skin.P, skin.T)
            bound.append((tri, bary, C - (skin.P[tri] * bary[:, :, None]).sum(1), (skin.W[wt] * wb[:, :, None]).sum(1)))
        # in under the vest's edge
        N0 = tb.vnormals(Q0, VT)[L]
        back = -d - ((-d * N0).sum(1))[:, None] * N0
        tri_in, bary_in, _ = tb.bary_bind(Q0[L] + _unit(back) * s["tuck"], Q0, VT)

        def geo(Q, key):
            N = tb.vnormals(Q, VT)
            B = skin.at(key)
            rows = [(Q[tri_in] * bary_in[:, :, None]).sum(1) - _unit((N[tri_in] * bary_in[:, :, None]).sum(1)) * TUCK_GAP,
                    Q[L] - N[L] * GAP]
            R1 = rows[1]
            for (tri, bary, o, _), w in zip(bound, ws):
                S = (B[tri] * bary[:, :, None]).sum(1) + o
                rows.append((1 - w) * R1 + w * S)
            V = np.vstack(rows)
            # off the arm's skin on this key (not the part under the vest)
            own = np.arange(2 * n, len(V))
            tri, bary, dist = tb.bary_bind(V[own], B, skin.T)
            NB = _unit((tb.vnormals(B, skin.T)[tri] * bary[:, :, None]).sum(1))
            low = (dist < 0.003) & (dist > -0.02)
            V[own[low]] += NB[low] * (0.003 - dist[low])[:, None]
            return V, _grid(len(rows), n, True)

        Wr = [(OW[tri_in] * bary_in[:, :, None]).sum(1), OW[L]]
        for (_, _, _, sw), w in zip(bound, ws):
            w = min(1.0, 2 * w)
            Wr.append((1 - w) * OW[L] + w * _weights(ob, skin, sw))
        W = _trim_weights(np.vstack(Wr))
        ad._child(ob, "manga_" + side, geo, lambda V: W, np.zeros(len(W)), mat, keyed=True)


UNDER = dict(off=0.0018, reach=0.05, hem=0.02)     # m over the skin, how far out the vest may be, over the hem
LINING = dict(off=0.0024, near=0.15, under=0.02, reach=0.012, up=0.03, short=0.02)      # m over the skin; m from the armhole it reaches, and under the vest (this close over the skin), and over its top; m short of the
# sleeve's hem


def face_out(ob, skin, sure=0.2):
    """Every sheet looks out of the body (Unity culls the back of a face: the panel and a lining showed the skin through)."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    tree = BVHTree.FromPolygons(skin.P.tolist(), skin.T.tolist())
    N = tb.vnormals(skin.P, skin.T)
    seen, flipped = set(), 0
    for f0 in bm.faces:
        if f0 in seen:
            continue
        st, c = [f0], []
        seen.add(f0)
        while st:
            f = st.pop()
            c.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        st.append(g)
        bmesh.ops.recalc_face_normals(bm, faces=c)
        tot = out = 0.0
        for f in c:
            k = tree.find_nearest(f.calc_center_median())[2]
            a = f.calc_area()
            tot += a
            out += a * np.sign(f.normal.dot(Vector(N[skin.T[k]].mean(0))))
        if out < -sure * tot:
            bmesh.ops.reverse_faces(bm, faces=c)
            flipped += 1
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print("caras hacia afuera: %d laminas dadas vuelta" % flipped)


def skin_layer(ob, skin, T, off, mat, name):
    """The body's faces T, `off` out of the skin on every key, with the skin's weights, joined into ob."""
    used = np.unique(T)
    back = np.full(len(skin.P), -1)
    back[used] = np.arange(len(used))
    F = [tuple(t) for t in back[T].tolist()]

    # the rest shape's normals on every key: with each key's own, several bars at once summed to no offset (the skin came through)
    out = tb.vnormals(skin.P, skin.T)[used] * off

    def geo(Q, key):
        return skin.at(key)[used] + out, F

    W = _trim_weights(_weights(ob, skin, skin.W[used]))
    ad._child(ob, name, geo, lambda V: W, np.zeros(len(W)), mat, keyed=True)


def covered(ob, skin, reach=None):
    """Skin vertices with the vest over them."""
    Q0 = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    bvh = BVHTree.FromPolygons(Q0.tolist(), _tris(ob, lambda p: p.material_index != 1).tolist())
    z0 = min(Q0[lp][:, 2].min() for lp in loops(ob))
    N = tb.vnormals(skin.P, skin.T)
    return np.array([z0 - 0.02 < q[2] < z0 + 0.8 and abs(q[0]) < 0.3 and bvh.ray_cast(Vector(q), Vector(n), reach or UNDER["reach"])[0] is not None
                     for q, n in zip(skin.P, N)]), z0


def lining(ob, skin, mat):
    """The body's faces under the vest in its knit, UNDER out: with two bars at once (heavy, wide hips) the skin came through."""
    ok, z0 = covered(ob, skin)
    ok &= skin.P[:, 2] > z0 + UNDER["hem"]
    skin_layer(ob, skin, skin.T[ok[skin.T].all(1)], UNDER["off"], mat, "forro_chaleco")


def arm_lining(ob, skin, mat):
    """Round each armhole and down the arm, the body's own faces LINING['off'] out: skin showed between the vest and the
    sleeve with the arms down or on the hips, whatever the sleeve's weights; this follows every pose and key."""
    Q0 = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    tree = ad._tree(np.vstack([Q0[lp] for lp in loops(ob) if abs(Q0[lp][:, 0].mean()) > 0.08 and len(lp) > 30]))
    under = covered(ob, skin, LINING["reach"])[0][skin.T].all(1)
    C = skin.P[skin.T].mean(1)
    keep = np.zeros(len(C), bool)
    for side in ("Left", "Right"):
        A, E = skin.joint(side + "UpperArm"), skin.joint(side + "LowerArm")
        d = E - A
        s = (C - A) @ d / (d @ d)
        hem = SLEEVE["hem"] - LINING["short"] / np.linalg.norm(d)
        far = np.array([tree.find(q)[2] for q in C])
        far[C[:, 2] > A[2] + LINING["up"] + 0.05] = 9.0     # the ears
        keep |= (C[:, 0] * A[0] > 0) & (s < hem) & (far < np.where(under, LINING["under"], LINING["near"]))
    skin_layer(ob, skin, skin.T[keep & (np.abs(C[:, 0]) > 0.075)], LINING["off"], mat, "forro")


def collar(ob, rig, skin, mat):
    c = COLLAR
    me = ob.data
    Q0 = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    A, H = skin.joint("Neck"), skin.joint("Head")
    up = _unit(H - A)
    fx = _unit(np.array([1.0, 0, 0]) - up[0] * up)
    fy = np.cross(up, fx)       # back (+y): the face looks to -y
    ang = lambda P: np.arctan2((P - A) @ fx, -(P - A) @ fy)  # noqa: E731     0 in front, + to +x
    th = np.radians(np.linspace(c["open"], 360 - c["open"], c["n"]))
    side = np.where(np.arange(c["n"]) < c["n"] // 2, 1.0, -1.0)
    th = np.where(th > np.pi, th - 2 * np.pi, th)
    L = np.array(neck_edge(ob))
    la = ang(Q0[L])
    o = np.argsort(la)
    L, la = L[o], la[o]
    lx = np.concatenate([[la[-1] - 2 * np.pi], la, [la[0] + 2 * np.pi]])
    li = np.concatenate([[L[-1]], L, [L[0]]])
    k = np.clip(np.searchsorted(lx, th) - 1, 0, len(lx) - 2)
    fr = ((th - lx[k]) / np.maximum(lx[k + 1] - lx[k], 1e-9))[:, None]
    ia, ib = li[k], li[k + 1]
    ring = lambda X: (1 - fr) * X[ia] + fr * X[ib]  # noqa: E731
    front = 1 - tb.smoothstep(0, np.radians(c["front"]), np.abs(th))      # 1 at the points, 0 behind
    B0 = ring(Q0)
    hb = (B0 - A) @ up
    for _ in range(10):      # an even edge
        hb[1:-1] = 0.5 * hb[1:-1] + 0.25 * (hb[:-2] + hb[2:])
    ht = hb + c["stand"][1]      # behind; in front the pit of the neck + pit
    top_f = (np.array([0, 0, skin.joint("Neck")[2] - 0.0]) @ up) - A @ up + c["pit"]
    ht = ht + (top_f - ht) * (1 - tb.smoothstep(0, np.radians(140), np.abs(th)))
    dirs = np.sin(th)[:, None] * fx - np.cos(th)[:, None] * fy
    necks = skin.part({"Neck", "Head", "UpperChest", "LeftShoulder", "RightShoulder", "Chest"})
    bvh = BVHTree.FromPolygons([tuple(p) for p in skin.P], [tuple(t) for t in necks])

    def neck_ring(h, off):
        pts = []
        for j in range(c["n"]):
            q = A + up * h[j]
            hit = bvh.ray_cast(Vector(q), Vector(dirs[j]), 0.3)[0]      # from inside: the neck, not a shoulder
            pts.append(np.linalg.norm(np.array(hit) - q))
        r = np.array(pts)
        for _ in range(8):
            r[1:-1] = np.maximum(r[1:-1], 0.5 * r[1:-1] + 0.25 * (r[:-2] + r[2:]))
        P = A + up * h[:, None] + dirs * (r + off)[:, None]
        tri, bary, _ = tb.bary_bind(P, skin.P, necks)
        return tri, bary, P - (skin.P[tri] * bary[:, :, None]).sum(1)

    top_in, top_out = neck_ring(ht, c["skin"]), neck_ring(ht, c["skin"] + c["fold"])
    crest = neck_ring(ht + 0.0012, c["skin"] + 0.5 * c["fold"])
    # where the leaf's edge rests on the vest (and the panel in the V): a walk down the surface from the base
    nq = len(Q0)
    both = lambda Q, B: np.vstack([Q, B])  # noqa: E731        the garment and the skin, one surface
    ST = np.vstack([_tris(ob, lambda p: True), necks + nq])
    X0 = both(Q0, skin.P)
    sb = BVHTree.FromPolygons([tuple(p) for p in X0], [tuple(t) for t in ST])
    T0 = (skin.P[top_out[0]] * top_out[1][:, :, None]).sum(1) + top_out[2]
    M = []
    for j in range(c["n"]):      # behind and at the sides: a walk down the surface
        p = T0[j].copy()
        left = c["leaf"]
        while left > 0:
            loc, nor, _, _ = sb.find_nearest(Vector(p))
            nn = np.array(nor)
            want = 0.6 * dirs[j] - up
            t = _unit(want - (want @ nn) * nn)
            st = min(left, 0.003)
            p = np.array(sb.find_nearest(Vector(np.array(loc) + t * st))[0])
            left -= st
        M.append(p)
    M = np.array(M)
    for e, sg in ((0, 1.0), (c["n"] - 1, -1.0)):      # the two points
        q = Vector((sg * c["point"][0], -0.4, T0[e][2] - c["point"][1]))
        tip = np.array(sb.ray_cast(q, Vector((0, 1, 0)), 0.8)[0])
        f = np.clip(1 - np.abs(th) / np.radians(c["front"]), 0, 1) * (side == sg)
        M += (tip - M) * f[:, None]
    for _ in range(12):
        M[1:-1] = 0.5 * M[1:-1] + 0.25 * (M[:-2] + M[2:])
    mt, mb, _ = tb.bary_bind(M, X0, ST)
    OW = np.vstack([_own_weights(ob), _weights(ob, skin, skin.W)])
    us = np.linspace(0, 1, c["rows"])
    VT = _tris(ob, lambda p: p.material_index != 1)
    nc = c["n"]

    def geo(Q, key):
        B = skin.at(key)
        on = lambda bd: (B[bd[0]] * bd[1][:, :, None]).sum(1) + bd[2]  # noqa: E731
        Bk, Ti, To, Cr = ring(Q), on(top_in), on(top_out), on(crest)
        X = both(Q, B)
        SN = tb.vnormals(X, ST)
        Mn = _unit((SN[mt] * mb[:, :, None]).sum(1))
        Mk = (X[mt] * mb[:, :, None]).sum(1) + Mn * c["over"]
        rows = [Bk + (Ti - Bk) * u for u in np.linspace(0, 1, 7)]
        bs = BVHTree.FromPolygons([tuple(p) for p in B], [tuple(t) for t in necks])
        off_skin = lambda R, gap: np.array([np.array(q) if hit[0] is None else q + np.array(hit[1]) * max(  # noqa: E731
            0.0, gap - (q - np.array(hit[0])) @ np.array(hit[1])) for q, hit in ((q, bs.find_nearest(Vector(q), 0.04)) for q in R)])
        rows = [rows[0]] + [off_skin(R, c["skin"]) for R in rows[1:]]
        # its outer face, from under the fold down to the base (Unity culls backs: the throat showed through it)
        rows = [rows[0] + (R + dirs * c["stand_thick"] - rows[0]) * np.clip(2.5 * front - 0.5, 0, 1)[:, None] for R in rows[:0:-1]] + rows
        rows.append(Cr)
        leaf = []
        for u in us:
            leaf.append(To + (Mk - To) * u + _unit(dirs * 0.6 + Mn * 0.4) * c["bulge"] * np.sin(np.pi * min(1.0, u * 1.15)))
        # over the vest and the panel all along, and over the stand
        sv = BVHTree.FromPolygons([tuple(p) for p in Q], [tuple(t) for t in ST[:len(ST) - len(necks)]])
        for i in range(2, len(leaf)):
            R = off_skin(leaf[i], c["skin"] + c["fold"])
            for j in range(nc):
                loc, nor, _, dd = sv.find_nearest(Vector(R[j]), 0.03)
                if loc is not None:
                    off = (R[j] - np.array(loc)) @ np.array(nor)
                    if off < c["over"]:
                        R[j] += np.array(nor) * (c["over"] - off)
            for _ in range(4):
                R[1:-1] = 0.5 * R[1:-1] + 0.25 * (R[:-2] + R[2:])
            leaf[i] = R
        G = np.array(leaf)
        du = np.gradient(G, axis=0)
        dc = np.gradient(G, axis=1)
        n = _unit(np.cross(du, dc))
        if (n.reshape(-1, 3) * np.tile(dirs, (len(us), 1))).sum() < 0:
            n = -n
        under = G - n * c["thick"]
        rows += [G[i] for i in range(len(us))]
        rows += [under[i] for i in range(len(us) - 1, -1, -1)]
        V = np.vstack(rows)
        nr = len(rows)
        F = _grid(nr, nc, False)
        return V, F

    wb = ring(OW)
    sw = lambda bd: _weights(ob, skin, (skin.W[bd[0]] * bd[1][:, :, None]).sum(1))  # noqa: E731
    wt, wm = sw(top_in), (OW[mt] * mb[:, :, None]).sum(1)
    Wr = [wb + (wt - wb) * u for u in np.linspace(0, 1, 7)]
    Wr = Wr[:0:-1] + Wr + [wt]
    lw = [wt + (wm - wt) * u for u in us]
    W = _trim_weights(np.vstack(Wr + lw + lw[::-1]))
    ad._child(ob, "cuello", geo, lambda V: W, np.zeros(len(W)), mat, keyed=True)

