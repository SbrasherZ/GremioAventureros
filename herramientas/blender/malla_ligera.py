"""Fewer triangles for a finished piece: quadric half-edge collapses, so every vertex kept is one of the piece's own and its
weights, shape keys and `libre` come along untouched.

The error is summed over several shapes of the piece (basis, big bust, heavy body, bent poses): an elbow or a bust keeps
the triangles it bends with. Openings, material lines (trims, seams) and corners only collapse along themselves.

    malla_ligera.lighten(ob, shapes, target)      shapes: list of (n x 3) arrays (see shapes_of); returns (before, after)
    malla_ligera.lighten(ob, shapes, 2000, lines=False, cap=0.004)     a far LOD: material lines may go

Self-check: python malla_ligera.py (numpy only)."""
import numpy as np

CAP = 0.0012            # m: no collapse that leaves the surface further than this from the planes it replaces (rms per shape)
FLIP = 0.25             # least cosine between a triangle's normal before and after, in every shape
LINE = 6.0              # weight of the planes that hold openings and material lines
SLIVER = 0.06           # height over base under which a triangle is a sliver
SMALL = 300             # triangles: an island this small (a buckle, a stud) is left alone
ROUND = 0.12            # most share of the vertices collapsed in one round


def edges_of(T, mat):
    """Unique edges, how many triangles each has, whether its triangles differ in material."""
    E = np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), axis=1)
    M = np.concatenate([mat, mat, mat])
    n = int(T.max()) + 1
    key = E[:, 0].astype(np.int64) * n + E[:, 1]
    o = np.argsort(key, kind="stable")
    key, M = key[o], M[o]
    first = np.concatenate([[True], key[1:] != key[:-1]])
    idx = np.where(first)[0]
    cnt = np.diff(np.concatenate([idx, [len(key)]]))
    lo, hi = np.minimum.reduceat(M, idx), np.maximum.reduceat(M, idx)
    return np.stack([key[idx] // n, key[idx] % n], 1), cnt, lo != hi


def unit_normals(X, T):
    """Triangle normals and which triangles are slivers."""
    e = X[T[:, 1]] - X[T[:, 0]], X[T[:, 2]] - X[T[:, 0]], X[T[:, 2]] - X[T[:, 1]]
    n = np.cross(e[0], e[1])
    a = np.linalg.norm(n, axis=1)
    longest = np.max([(x * x).sum(1) for x in e], axis=0)
    return n / np.maximum(a, 1e-15)[:, None], a < SLIVER * longest


def vertex_normals(X, T):
    n = np.cross(X[T[:, 1]] - X[T[:, 0]], X[T[:, 2]] - X[T[:, 0]])
    v = np.stack([np.bincount(T.ravel(), np.repeat(n[:, c], 3), len(X)) for c in range(3)], 1)
    return v / np.maximum(np.linalg.norm(v, axis=1), 1e-15)[:, None]


def plane_quadrics(X, T):
    """Per triangle: unit normal, offset -> the 10 numbers of the plane's quadric."""
    n = np.cross(X[T[:, 1]] - X[T[:, 0]], X[T[:, 2]] - X[T[:, 0]])
    L = np.linalg.norm(n, axis=1)
    n = n / np.maximum(L, 1e-15)[:, None]
    n[L < 1e-12] = 0
    return quad(n, -(n * X[T[:, 0]]).sum(1)), n


def quad(n, d):
    a, b, c = n.T
    return np.stack([a * a, a * b, a * c, a * d, b * b, b * c, b * d, c * c, c * d, d * d], 1)


def qeval(Q, p):
    x, y, z = p.T
    return (Q[:, 0] * x * x + 2 * Q[:, 1] * x * y + 2 * Q[:, 2] * x * z + 2 * Q[:, 3] * x + Q[:, 4] * y * y + 2 * Q[:, 5] * y * z
            + 2 * Q[:, 6] * y + Q[:, 7] * z * z + 2 * Q[:, 8] * z + Q[:, 9])


def decimate(shapes, T, mat, target, lines=True, cap=CAP, lock=None):
    """Triangles and materials after the collapses. shapes: list of n x 3."""
    T, mat = T.copy(), mat.copy()
    n = len(shapes[0])
    K = len(shapes)
    Q, ref = [], []
    E, cnt, dif = edges_of(T, mat)
    feat = (cnt != 2) | (dif & lines)
    fset = E[feat]
    for X in shapes:
        q, nrm = plane_quadrics(X, T)
        area = np.linalg.norm(np.cross(X[T[:, 1]] - X[T[:, 0]], X[T[:, 2]] - X[T[:, 0]]), axis=1)
        q = q * np.minimum(1.0, area / max(np.median(area), 1e-15))[:, None]     # (a sliver's plane counted as a whole one)
        R = vertex_normals(X, T)
        for _ in range(4):
            R = np.stack([np.bincount(E[:, 0], R[E[:, 1], c], n) + np.bincount(E[:, 1], R[E[:, 0], c], n) for c in range(3)], 1) + R
            R /= np.maximum(np.linalg.norm(R, axis=1), 1e-15)[:, None]
        ref.append(R)
        S = np.zeros((n, 10))
        for k in range(3):
            np.add.at(S, T[:, k], q)
        # planes along the feature edges, square to the triangles beside them
        fk = {(int(a), int(b)) for a, b in fset}
        for k in range(3):
            a, b = T[:, k], T[:, (k + 1) % 3]
            lo, hi = np.minimum(a, b), np.maximum(a, b)
            m = np.array([(int(x), int(y)) in fk for x, y in zip(lo, hi)]) if len(fk) else np.zeros(len(T), bool)
            if m.any():
                d = X[b[m]] - X[a[m]]
                e = np.cross(d, nrm[m])
                e /= np.maximum(np.linalg.norm(e, axis=1), 1e-15)[:, None]
                qe = quad(e, -(e * X[a[m]]).sum(1)) * LINE
                np.add.at(S, a[m], qe)
                np.add.at(S, b[m], qe)
        Q.append(S)
    dead_cost = cap * cap * K
    fails, flip, easier = np.zeros(n, int), FLIP, 0
    for _ in range(500):
        if len(T) <= target or easier > 2:
            break
        E, cnt, dif = edges_of(T, mat)
        feat = (cnt != 2) | (dif & lines)
        fdeg = np.bincount(E[feat].ravel(), minlength=n)
        bad = np.zeros(n, bool)
        bad[E[cnt > 2].ravel()] = True
        cls = np.where(fdeg == 0, 0, np.where((fdeg == 2) & ~bad, 1, 2))
        if lock is not None:
            cls[lock] = 2
        cls[fails >= 4] = 2
        A = np.concatenate([E[:, 0], E[:, 1]])      # A goes into B
        B = np.concatenate([E[:, 1], E[:, 0]])
        F = np.concatenate([feat, feat])
        ok = (cls[A] == 0) | ((cls[A] == 1) & F)
        A, B = A[ok], B[ok]
        if not len(A):
            fails[:], flip, dead_cost, easier = 0, flip - 0.15, dead_cost * 1.6, easier + 1
            continue
        cost = np.zeros(len(A))
        for X, S in zip(shapes, Q):
            cost += np.maximum(qeval(S[A] + S[B], X[B]), 0)
        cost += 1e-9 * np.linalg.norm(shapes[0][A] - shapes[0][B], axis=1)       # flat areas: the short edges first
        o = np.argsort(cost, kind="stable")
        A, B, cost = A[o], B[o], cost[o]
        keep = cost < dead_cost
        A, B = A[keep], B[keep]
        if not len(A):      # nothing left under the budget: what failed is tried again, a little looser
            fails[:], flip, dead_cost, easier = 0, flip - 0.15, dead_cost * 1.6, easier + 1
            continue
        # neighbours
        ends = np.concatenate([E, E[:, ::-1]])
        so = np.argsort(ends[:, 0], kind="stable")
        ends = ends[so]
        start = np.searchsorted(ends[:, 0], np.arange(n + 1))
        nb = ends[:, 1]
        border = np.zeros(n, bool)
        border[E[cnt == 1].ravel()] = True
        touched = np.zeros(n, bool)
        want = min((len(T) - target) // 2 + 1, max(int(ROUND * n), 50))
        pick_a, pick_b = [], []
        limit = cost[min(len(A) - 1, max(want * 8, 200))]      # the cheap end of the list only
        for a, b, c in zip(A.tolist(), B.tolist(), cost.tolist()):
            if c > limit or len(pick_a) >= want:
                break
            if touched[a] or touched[b]:
                continue
            na = nb[start[a]:start[a + 1]]
            if touched[na].any():
                continue
            common = np.intersect1d(na, nb[start[b]:start[b + 1]], assume_unique=True)
            if len(common) != (1 if border[a] and border[b] and cls[a] == 1 else 2):
                continue
            touched[na] = True
            touched[a] = True
            pick_a.append(a)
            pick_b.append(b)
        if not pick_a:
            fails[:], flip, dead_cost, easier = 0, flip - 0.15, dead_cost * 1.6, easier + 1
            continue
        to = np.arange(n)
        to[pick_a] = pick_b
        pick = np.array(pick_a)
        while True:         # no triangle may turn over in any shape
            N = to[T]
            chg = (N != T).any(1)
            gone = (N[:, 0] == N[:, 1]) | (N[:, 1] == N[:, 2]) | (N[:, 0] == N[:, 2])
            test = np.where(chg & ~gone)[0]
            wrong = np.zeros(len(test), bool)
            for X, R_ in zip(shapes, ref):
                (o_, thin), (n_, _) = unit_normals(X, T[test]), unit_normals(X, N[test])
                R = R_[T[test]].sum(1)
                R /= np.maximum(np.linalg.norm(R, axis=1), 1e-15)[:, None]
                odd = thin | ((o_ * R).sum(1) < 0)      # a sliver's normal says nothing, nor a triangle folded back in this shape
                # (a fold hidden under a big bust): they held the collapses up and creased the cups; the surface round them tells
                wrong |= np.where(odd, (n_ * R).sum(1) < 0.1, (o_ * n_).sum(1) < flip)
            if not wrong.any():
                break
            W = T[test[wrong]]
            undo = W[to[W] != W]
            to[undo] = undo
        moved = np.where(to != np.arange(n))[0]
        fails[pick[to[pick] == pick]] += 1      # what keeps turning a triangle over stays
        if not len(moved):
            fails[pick] = 9
            continue
        for S in Q:
            np.add.at(S, to[moved], S[moved])
        T, mat = N[~gone], mat[~gone]
    return T, mat


def shapes_of(ob, rig, poses, keys):
    """The piece in every pose (functions of the rig) and with every key at 1: n x 3 arrays (world)."""
    import bpy
    import personajes_galeria as pg

    def read():
        bpy.context.view_layer.update()
        e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = e.to_mesh()
        P = np.array([v.co for v in me.vertices])
        e.to_mesh_clear()
        return P
    kb = ob.data.shape_keys.key_blocks if ob.data.shape_keys else {}
    for k in kb:
        k.value = 0.0
    pg.reset_pose(rig)
    out = [read()]
    for fn in poses:
        pg.reset_pose(rig)
        fn(rig, 1.0)
        out.append(read())
    pg.reset_pose(rig)
    for k in keys:
        if k in kb:
            kb[k].value = 1.0
            out.append(read())
            kb[k].value = 0.0
    bpy.context.view_layer.update()
    return out


def lighten(ob, shapes, target, lines=True, cap=CAP, uv_by_vertex=False):
    """Decimates the object's mesh in place (keys, weights, colour kept). uv_by_vertex: the UVs follow the vertices (one
    chart); else pp.world_uv again."""
    import bmesh
    me = ob.data
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    poly = np.array([t.polygon_index for t in me.loop_triangles])
    pm = np.array([p.material_index for p in me.polygons])
    ps = np.array([p.use_smooth for p in me.polygons])
    tag = pm[poly] * 2 + ps[poly]       # material and smooth together: both are lines
    uv = None
    if uv_by_vertex:
        uv = np.zeros((len(me.vertices), 2))
        for lp, d in zip(me.loops, me.uv_layers.active.data):
            uv[lp.vertex_index] = d.uv
    # buckles, studs, boxes, straps (flat shaded) stay whole; so does what Cloth simulates (its grid)
    lab = np.arange(len(me.vertices))
    while True:
        low = np.minimum.reduce([lab[T[:, 0]], lab[T[:, 1]], lab[T[:, 2]]])
        new = lab.copy()
        for k in range(3):
            np.minimum.at(new, T[:, k], low)
        if (new == lab).all():
            break
        lab = new[new]
    size = np.bincount(lab[T[:, 0]], minlength=len(lab))[lab]
    rough = np.zeros(len(lab), bool)        # an island with smooth faces
    rough[lab[T[ps[poly], 0]]] = True
    lock = (size <= SMALL) | ~rough[lab]
    free = me.color_attributes.get("libre")
    if free:
        lock |= np.array([d.color[0] for d in free.data]) > 0
    N, tg = decimate(shapes, T, tag, target, lines, cap, np.where(lock)[0] if lines else None)
    bm = bmesh.new()
    bm.from_mesh(me)
    for f in list(bm.faces):
        bm.faces.remove(f)
    for e in list(bm.edges):
        bm.edges.remove(e)
    bm.verts.ensure_lookup_table()
    vs = list(bm.verts)
    for t, k in zip(N, tg):
        try:
            f = bm.faces.new([vs[i] for i in t])
        except ValueError:
            continue
        f.material_index, f.smooth = int(k) // 2, bool(k % 2)
    if uv is not None:
        layer = bm.loops.layers.uv.verify()
        for f in bm.faces:
            for lp in f.loops:
                lp[layer].uv = uv[lp.vert.index]
    used = set(N.ravel().tolist())
    for i, v in enumerate(vs):
        if i not in used:
            bm.verts.remove(v)
    bm.to_mesh(me)
    bm.free()
    me.update()
    if not uv_by_vertex:
        import armadura_peto_placas as pp
        pp.world_uv(ob)
    print("%s: %d -> %d triangulos" % (ob.name, len(T), len(N)))
    return len(T), len(N)


if __name__ == "__main__":      # a bent sheet with two materials: fewer triangles, the line and the border stay
    m = 41
    u, v = np.meshgrid(np.linspace(0, 1, m), np.linspace(0, 1, m), indexing="ij")
    flat = np.stack([u.ravel(), v.ravel(), 0 * u.ravel()], 1)
    bent = np.stack([u.ravel(), v.ravel(), 0.1 * np.sin(4 * u.ravel())], 1)
    q = np.arange(m * m).reshape(m, m)
    a, b, c, d = q[:-1, :-1].ravel(), q[1:, :-1].ravel(), q[1:, 1:].ravel(), q[:-1, 1:].ravel()
    Tt = np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)])
    mt = (flat[Tt].mean(1)[:, 1] > 0.5).astype(int)
    Nn, mn = decimate([flat, bent], Tt, mt, 200, cap=0.02)
    print("%d -> %d" % (len(Tt), len(Nn)))
    assert len(Nn) <= 320
    assert abs(sum(0.5 * np.linalg.norm(np.cross(flat[t[1]] - flat[t[0]], flat[t[2]] - flat[t[0]])) for t in Nn) - 1) < 1e-6     # no hole, border whole
    side = [flat[t][:, 1].mean() for t, k in zip(Nn, mn) if k == 0]
    assert max(flat[t][:, 1].max() for t, k in zip(Nn, mn) if k == 0) <= 0.5 + 1e-9 and max(side) < 0.5
    print("OK")
