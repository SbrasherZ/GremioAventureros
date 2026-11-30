"""The worn hood of the light leather sets (cuero_juegos.py): hood and shoulder cape in ONE grid, the hair rule under it
and the shade it throws on the face.

Shape: two mirrored panels like a real hood's pattern. Columns s run from the face rim to the back seam, rows t from the
cape's hem (t < 0) over the neckline (t = 0) up to the seam over the crown (t = 1). The hood part is a control net (NET)
run through Catmull-Rom; the cape is a taut sheet over the dressed shoulders with the arms down (upper hull of each column
plus a vertical fall), brought back to the rest pose by its weights. Skinned only (Head over the neckline, the skin's own
weights under it): no Cloth needed.
Hair: tuck_hair. Face: face_shade. Checks: hair_out.
"""
import math

import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

import cuero_ligero as cl

bf, pp, pg, fp = cl.bf, cl.pp, cl.pg, cl.fp
ss = bf.smoothstep

# left panel, m, humano_f at rest. Rows: neckline, jaw, cheek, temple, upper, top seam; columns from the face rim back.
NET = np.array([
    # rim (the visor: 4-5 cm before the fringe, its soft point at the brow line)
    [(.030, -.046, 1.366), (.094, -.062, 1.452), (.124, -.062, 1.540), (.108, -.102, 1.602), (.056, -.138, 1.620), (0, -.156, 1.604)],
    [(.058, -.022, 1.392), (.126, -.034, 1.458), (.147, -.036, 1.545), (.130, -.062, 1.645), (.064, -.088, 1.698), (0, -.098, 1.690)],
    [(.084, .022, 1.414), (.142, .016, 1.462), (.157, .020, 1.552), (.140, .012, 1.662), (.076, .004, 1.732), (0, -.004, 1.748)],
    [(.088, .072, 1.420), (.134, .082, 1.464), (.146, .092, 1.552), (.130, .098, 1.660), (.072, .100, 1.732), (0, .098, 1.762)],
    [(.068, .112, 1.408), (.092, .142, 1.464), (.098, .170, 1.550), (.088, .184, 1.640), (.050, .190, 1.702), (0, .192, 1.738)],
    [(0, .128, 1.396), (0, .168, 1.462), (0, .204, 1.545), (0, .222, 1.606), (0, .243, 1.640), (0, .268, 1.660)],
], float)
SIZE = dict(ns=64, nt=48, nc=34)
AXIS = np.array((0.0, 0.045))       # the neck's axis: the cape's columns are rays from it
CLEAR = 0.0065                      # m the cape's outer sheet keeps over what is under it
HANG = 0.40                         # m per m a hanging part of the cape may close in on the body
PUSH = 0.012                        # most m one push moves a point
THICK = 0.0025                      # lining under the cloth
TUBE = dict(r=0.0026, sides=6)      # rolled edge
SETTLE = 3                          # smoothing rounds of the hood grid
FOLDS = dict(neck=(9, 0.006), back=(0.008, 4.5), side=(0.009, 2.6), cape=(9, 0.008))
SHORT = (0.12, 0.20, 0.45)          # m: a cape this short keeps only this share of the arm's weights, a longer one all
KEY_EVEN = 8                        # smoothing rounds of a body key's push off the garments
HEAD_UP = (0.04, 0.42)              # t where the weights go from the chest to the head


def catmull(Q, t, g0=None, g1=None):
    """Catmull-Rom through the rows of Q (k x ...) at t in 0..1; g0, g1: the ghost points past the ends."""
    Q = np.asarray(Q, float)
    k = len(Q)
    g0 = 2 * Q[0] - Q[1] if g0 is None else g0
    g1 = 2 * Q[-1] - Q[-2] if g1 is None else g1
    P = np.concatenate([g0[None], Q, g1[None]])
    u = np.clip(np.asarray(t, float), 0, 1) * (k - 1)
    i = np.minimum(u.astype(int), k - 2)
    f = (u - i).reshape((-1,) + (1,) * (Q.ndim - 1))
    a, b, c, d = P[i], P[i + 1], P[i + 2], P[i + 3]
    return 0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f ** 2 + (3 * b - a - 3 * c + d) * f ** 3)


MIR = np.array((-1.0, 1.0, 1.0))


def net_grid(ns, nt, net=NET):
    """The left hood panel: (ns, nt, 3), smooth across both seams (ghosts are the mirrored neighbours)."""
    s, t = np.linspace(0, 1, ns), np.linspace(0, 1, nt)
    A = catmull(net, s, g1=net[-2] * MIR)                                          # ns x rows
    A = np.stack([catmull(A[i], t, g1=A[i, -2] * MIR) for i in range(ns)])
    A[:, -1, 0] = 0.0
    A[-1, :, 0] = 0.0
    for _ in range(SETTLE):
        L = A.copy()
        L[1:-1, 1:-1] = (A[:-2, 1:-1] + A[2:, 1:-1] + A[1:-1, :-2] + A[1:-1, 2:]) / 4
        A = L
    return A


def normals_of(G):
    du = np.gradient(G, axis=0)
    dv = np.gradient(G, axis=1)
    n = np.cross(du, dv)
    return n / np.maximum(np.linalg.norm(n, axis=2), 1e-9)[:, :, None]


def hood_folds(A):
    """Soft folds on the hood panel: gathers over the neckline, long drapes from the point round the back, a slack curve
    behind the cheek. Zero at the rim and at both seams."""
    ns, nt = A.shape[:2]
    s, t = np.meshgrid(np.linspace(0, 1, ns), np.linspace(0, 1, nt), indexing="ij")
    n = normals_of(A)
    if (n[ns // 2, nt // 2] @ (A[ns // 2, nt // 2] - np.array((0, .04, 1.57)))) < 0:
        n = -n
    edge = ss(0.03, 0.25, s) * (1 - ss(0.93, 1.0, s)) * ss(0.0, 0.06, t) * (1 - ss(0.66, 0.92, t))
    k, a = FOLDS["neck"]
    d = a * np.exp(-((t - 0.06) / 0.13) ** 2) * np.sin(k * 2 * math.pi * s + 0.8) * ss(0.12, 0.3, s)
    a, k = FOLDS["back"]        # drapes hanging from the point: lines of constant (1 - t) / slope from the tip corner
    ang = np.arctan2(1.0 - t, np.maximum(1.0 - s, 1e-3)) / (math.pi / 2)
    rad = np.hypot(1 - s, 1 - t)
    d = d - a * ss(0.12, 0.3, rad) * (1 - ss(0.55, 0.9, rad)) * (0.5 + 0.5 * np.sin(2 * math.pi * k * ang + 1.0)) ** 2
    a, k = FOLDS["side"]
    d = d - a * np.exp(-((s - 0.38) / 0.16) ** 2) * (0.5 + 0.5 * np.sin(2 * math.pi * k * (t + 0.35 * s))) * ss(0.1, 0.3, t)
    return A + n * (d * edge)[:, :, None]


def upper_hull(P):
    """Upper concave hull of 2D points sorted by x."""
    H = []
    for p in P:
        while len(H) >= 2 and np.cross(H[-1] - H[-2], p - H[-2]) >= 0:
            H.pop()
        H.append(p)
    return np.array(H)


def walk(H, L, n):
    seg = np.linalg.norm(np.diff(H, axis=0), axis=1)
    c = np.concatenate([[0], np.cumsum(seg)])
    q = np.linspace(0, L, n)
    return np.stack([np.interp(q, c, H[:, k]) for k in (0, 1)], 1)


def cape_panel(bvh, N, side, length, nc):
    """The cape under the neckline N (ns x 3) on one side: (ns, nc, 3), row 0 = the neckline, walked down the taut hull of
    the dressed shoulders. length(phi) in m, phi 0 front .. pi back (signed by side)."""
    ns = len(N)
    out = np.zeros((ns, nc, 3))
    for i, p in enumerate(N):
        d = p[:2] - AXIS
        rho0 = np.linalg.norm(d)
        phi = math.atan2(abs(d[0]), -d[1])
        u = d / rho0
        pts = [np.array((rho0, p[2]))]
        for r in np.arange(rho0 + 0.006, 0.34, 0.004):
            q = AXIS + u * r
            hit = bvh.ray_cast(Vector((q[0], q[1], p[2] + 0.015)), Vector((0, 0, -1)), 0.75)
            if hit[0] is not None and p[2] - hit[0].z < 0.30:
                pts.append(np.array((r, hit[0].z + CLEAR * 1.3)))
        end = pts[-1]
        H = list(upper_hull(np.array(pts)))
        r, z = end + (0.004, -0.006)        # past the last support it falls, closing on what is under it (slope HANG)
        while z > p[2] - 0.50:
            q = AXIS + u * 0.5
            hit = bvh.ray_cast(Vector((q[0], q[1], z)), Vector((-u[0], -u[1], 0)), 0.5)
            r = max(0.5 - hit[3] + CLEAR if hit[0] is not None and 0.5 - hit[3] < r + 0.03 else 0.0, r - HANG * 0.006)
            H.append(np.array((r, z)))
            z -= 0.006
        H = np.array(H)
        W = walk(H, length(side * phi), nc)
        out[i, :, :2] = AXIS + u * W[:, :1]
        out[i, :, 2] = W[:, 1]
    return out


def push_out(bvh, V, clear, N=None):
    """Points under (or nearer than clear to) the garments go out: along N (the cape's own normals), else the surface's
    (the wall of a strap under the cape pushed it sideways into a sharp crease)."""
    V = V.copy()
    for k, p in enumerate(V):
        loc, n, _, dist = bvh.find_nearest(Vector(p), 0.05)
        if loc is None:
            continue
        sd = (Vector(p) - loc).dot(n)
        if sd < clear:
            out = n if N is None or Vector(N[k]).dot(n) < 0.35 else Vector(N[k])
            V[k] = np.array(Vector(p) + out * min(clear - sd, PUSH))
    return V


def cape_out(bvh, G, nck, clear, rounds=1):
    """The cape rows of the grid out of the garments, along the sheet's own (evened) normals."""
    n = normals_of(G)
    if n[10, -12] @ (G[10, -12] - np.array((0, .04, 1.57))) < 0:
        n = -n
    for _ in range(6):
        n[1:-1, 1:-1] = 0.2 * (n[1:-1, 1:-1] + n[:-2, 1:-1] + n[2:, 1:-1] + n[1:-1, :-2] + n[1:-1, 2:])
    n /= np.maximum(np.linalg.norm(n, axis=2), 1e-9)[:, :, None]
    n[:, nck - 7:nck] = 0       # the crease at the neckline has no normal of its own: out along the surface there (it grew spikes)
    G = G.copy()
    G[:, :nck] = push_out(bvh, G[:, :nck].reshape(-1, 3), clear, n[:, :nck].reshape(-1, 3)).reshape(G.shape[0], nck, 3)
    return G


def posed_bvh(objs, rig):
    """Evaluated triangles of the objects, world space (the rig's current pose and keys)."""
    dg = bpy.context.evaluated_depsgraph_get()
    V, F = [], []
    for o in objs:
        e = o.evaluated_get(dg)
        me = e.to_mesh()
        me.calc_loop_triangles()
        b = len(V)
        V += [tuple(e.matrix_world @ v.co) for v in me.vertices]
        F += [tuple(b + i for i in t.vertices) for t in me.loop_triangles]
        e.to_mesh_clear()
    return BVHTree.FromPolygons(V, F), np.array(V), np.array(F)


def tube(path, r, sides=8, closed=False, up=None):
    """Swept tube with parallel-transported frames: vertices, quads."""
    P = np.asarray(path, float)
    n = len(P)
    T = (np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else np.gradient(P, axis=0)
    T /= np.maximum(np.linalg.norm(T, axis=1), 1e-12)[:, None]
    a = np.cross(T[0], (0.3, 0.2, 0.93) if up is None else up)
    a /= np.linalg.norm(a)
    V, F = [], []
    for i in range(n):
        a = a - T[i] * (a @ T[i])
        a /= np.linalg.norm(a)
        b = np.cross(T[i], a)
        for k in range(sides):
            g = 2 * math.pi * k / sides
            V.append(P[i] + r * (math.cos(g) * a + math.sin(g) * b))
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        for k in range(sides):
            l = (k + 1) % sides
            F.append((i * sides + k, i * sides + l, j * sides + l, j * sides + k))
    if not closed:
        F += [tuple(range(sides))[::-1], tuple((n - 1) * sides + k for k in range(sides))]
    return V, F


def resample(path, step):
    P = np.asarray(path, float)
    c = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    q = np.linspace(0, c[-1], max(int(c[-1] / step), 2))
    return np.stack([np.interp(q, c, P[:, k]) for k in range(3)], 1)


def build(name, body, rig, skin, chest, mats, spec, keys):
    """spec: length(phi signed) m of the cape; teeth(phi share) m cut off the hem; parts: clasps; line: a fillet inside the hem;
    mats = (cloth, trim, lining, metal, gem)."""
    ns, nt, nc = SIZE["ns"], SIZE["nt"], SIZE["nc"]
    hood = hood_folds(net_grid(ns, nt))
    pg.reset_pose(rig)
    cl.set_keys([body, chest], {})
    fp.arms_down(rig, 1.0)
    bpy.context.view_layer.update()
    bvh, _, _ = posed_bvh([body, chest], rig)
    panels = []
    for side in (1, -1):
        A = hood.copy()
        A[:, :, 0] *= side
        C = cape_panel(bvh, A[:, 0], side, spec["length"], nc)
        panels.append(np.concatenate([C[:, :0:-1], A], 1))        # rows: hem .. neckline .. top seam
    # one sheet, left rim .. back seam .. right rim
    G = np.concatenate([panels[0], panels[1][-2::-1]], 0)         # (2 ns - 1) columns
    nu, nv = G.shape[:2]
    nck = nc - 1                                                  # the neckline's row
    for j in range(nck):                                          # cape: even across the columns, over the shoulders
        for _ in range(14):
            R = G[:, j].copy()
            R[1:-1] = 0.25 * G[:-2, j] + 0.5 * G[1:-1, j] + 0.25 * G[2:, j]
            G[:, j] = R
    for _ in range(4):                                            # the neckline's crease a little softer, the cape too
        R = G.copy()
        R[1:-1, 1:nck + 3] = 0.5 * G[1:-1, 1:nck + 3] + 0.125 * (G[:-2, 1:nck + 3] + G[2:, 1:nck + 3] + G[1:-1, :nck + 2] + G[1:-1, 2:nck + 4])
        G = R
    n = normals_of(G)
    if n[10, nv - 12] @ (G[10, nv - 12] - np.array((0, .04, 1.57))) < 0:
        n = -n
    S, J = np.meshgrid(np.linspace(-1, 1, nu), np.arange(nv), indexing="ij")
    k, a = FOLDS["cape"]
    down = np.clip((nck - J) / nck, 0, 1)
    G = G + n * (a * down ** 1.2 * (0.5 + 0.5 * np.cos(2 * math.pi * k * (S + 1) / 2 + 0.6 * np.sin(5 * S))))[:, :, None] * (1 - ss(0.93, 1.0, np.abs(S)))[:, :, None]
    for _ in range(3):
        G = cape_out(bvh, G, nck, CLEAR)
        R = G.copy()
        R[1:-1, 1:nck] = 0.6 * G[1:-1, 1:nck] + 0.1 * (G[:-2, 1:nck] + G[2:, 1:nck] + G[1:-1, :nck - 1] + G[1:-1, 2:nck + 1])
        G = R
    G = cape_out(bvh, G, nck, CLEAR)
    for _ in range(4):
        R = G.copy()
        R[1:-1, 1:nck + 1] = 0.4 * G[1:-1, 1:nck + 1] + 0.15 * (G[:-2, 1:nck + 1] + G[2:, 1:nck + 1] + G[1:-1, :nck] + G[1:-1, 2:nck + 2])
        G = R
        G = cape_out(bvh, G, nck, CLEAR * 0.7)
    for _ in range(30):         # the neckline's crease, clean after the pushes (they left specks in it)
        R = G.copy()
        j0, j1 = nck - 9, nck + 5
        R[1:-1, j0:j1] = 0.4 * G[1:-1, j0:j1] + 0.15 * (G[:-2, j0:j1] + G[2:, j0:j1] + G[1:-1, j0 - 1:j1 - 1] + G[1:-1, j0 + 1:j1 + 1])
        G = R
    if spec.get("teeth"):       # the hem cut in the motif's teeth: each column ends shorter (smoothed above, they went round)
        for i in range(nu):
            x = math.atan2(abs(G[i, nck, 0]), -(G[i, nck, 1] - AXIS[1])) / math.pi
            col = G[i, :nck + 1][::-1]
            c = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(col, axis=0), axis=1))])
            q = np.linspace(0, c[-1] - spec["teeth"](x), nck + 1)
            G[i, :nck + 1] = np.stack([np.interp(q, c, col[:, k]) for k in range(3)], 1)[::-1]
    for side, col in ((1, 0), (-1, nu - 1)):      # the front edges: one smooth curve from the rim's jaw to the hem
        for _ in range(20):
            e = G[col].copy()
            e[1:-1] = 0.25 * G[col, :-2] + 0.5 * G[col, 1:-1] + 0.25 * G[col, 2:]
            G[col, 1:nck + 8] = e[1:nck + 8]
    G = cape_out(bvh, G, nck, CLEAR * 0.7)

    for _ in range(8):          # what the pushes left uneven (pits over the edge of a shoulder piece), the hem apart
        R = G.copy()
        R[1:-1, 2:nck + 5] = 0.4 * G[1:-1, 2:nck + 5] + 0.15 * (G[:-2, 2:nck + 5] + G[2:, 2:nck + 5] + G[1:-1, 1:nck + 4] + G[1:-1, 3:nck + 6])
        G = R
    for col, sg in ((0, 1), (nu - 1, -1)):        # (the push left a jog in the front edge)
        for _ in range(30):
            e = G[col].copy()
            e[1:-1] = 0.25 * G[col, :-2] + 0.5 * G[col, 1:-1] + 0.25 * G[col, 2:]
            D = np.zeros((nv, 3))
            D[1:nck + 8] = (e - G[col])[1:nck + 8]
            for k in range(5):
                G[col + sg * k] += D * (1 - k / 5)

    V = G.reshape(-1, 3)
    n = normals_of(G).reshape(-1, 3)
    mid = (nu // 2 - 20) * nv + nv - 15
    if n[mid] @ (V[mid] - np.array((0, .04, 1.57))) < 0:
        n = -n
    inner = V - n * THICK
    idx = lambda i, j: i * nv + j       # noqa: E731
    W = np.vstack([V, inner])
    F, M, UV = [], [], []
    ul = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[:, nck + 14], axis=0), axis=1))])
    vl = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[ns // 2], axis=0), axis=1))])
    N_ = len(V)
    flip = np.cross(G[ns // 2 + 1, nv - 15] - G[ns // 2, nv - 15], G[ns // 2, nv - 14] - G[ns // 2, nv - 15]) @ n[idx(ns // 2, nv - 15)] < 0
    for i in range(nu - 1):
        for j in range(nv - 1):
            q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
            uv = ((ul[i], vl[j]), (ul[i + 1], vl[j]), (ul[i + 1], vl[j + 1]), (ul[i], vl[j + 1]))
            if flip:
                q, uv = q[::-1], uv[::-1]
            F.append(q), M.append(0), UV.append(uv)
            if (abs(i - nu // 2) > 3 or j < nv - 6) and not nck - 11 <= j < nck + 4:      # (at the point and in the neckline's
                # crease the lining crossed the cloth; there nobody sees it)
                F.append(tuple(N_ + v for v in q[::-1])), M.append(2), UV.append(uv[::-1])
    own_i = [[k] * 6 for k in range(N_)] * 2       # grid vertices whose weights and keys a vertex takes, and their shares
    own_w = [[1.0, 0, 0, 0, 0, 0] for _ in range(N_)] * 2

    def add(Vs, Fs, mat, own):
        b = len(W_)
        W_.extend(list(Vs))
        own_i.extend([k for k, _ in q] for q in own)
        own_w.extend([x for _, x in q] for q in own)
        for f in Fs:
            F.append(tuple(b + v for v in f)), M.append(mat), UV.append(None)
    W_ = [w for w in W]
    kd = KDTree(N_)
    for i, p in enumerate(V):
        kd.insert(p, i)
    kd.balance()

    def near(Q):
        out = []
        for q in Q:
            h_ = kd.find_n(Vector(q), 6)
            w_ = np.array([1 / (d_ + 0.002) ** 2 for _, _, d_ in h_])
            out.append([(k, x) for (_, k, _), x in zip(h_, w_ / w_.sum())])
        return out
    # the rolled edge: hem, left edge up the face, down the right edge: one closed tube over both sheets' cut
    face = np.concatenate([G[0], G[nu - 1][::-1][1:]], 0)        # the rims share the brow's point
    path = resample(np.concatenate([face, G[::-1, 0][1:-1]], 0), 0.0045)
    Vt, Ft = tube(path, TUBE["r"], TUBE["sides"], closed=True)
    add(Vt, Ft, 1, near(Vt))
    if spec.get("line"):        # a second fine line inside the hem and the rim
        off, r = spec["line"]
        pth = []
        for i in range(nu):
            c = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(G[i, :nck], axis=0), axis=1))])
            if c[-1] > 0.135 and np.linalg.norm(G[i, 0] - G[0, 0]) > off and np.linalg.norm(G[i, 0] - G[nu - 1, 0]) > off:
                pth.append([np.interp(off, c, (G[i, :nck] + n.reshape(nu, nv, 3)[i, :nck] * r * 0.5)[:, k]) for k in range(3)])
        Vt, Ft = tube(resample(np.array(pth), 0.0045), r, 6)
        add(Vt, Ft, 1, near(Vt))
    for part in spec.get("parts", ()):
        for Vs, Fs, mat in part(G, n.reshape(nu, nv, 3), nck, bvh):
            add(Vs, Fs, mat, near(Vs) if mat < 3 else near([np.mean(Vs, axis=0)]) * len(Vs))      # metal and gem move rigid
    W = np.array(W_)
    own_i, own_w = np.array(own_i), np.array(own_w)
    spread = lambda X: (X.reshape(N_, -1)[own_i] * own_w[:, :, None]).sum(1)      # noqa: E731

    # weights: skin under the cape (arms down), the head over the neckline
    dg = bpy.context.evaluated_depsgraph_get()
    e = body.evaluated_get(dg)
    Pp = np.array([v.co for v in e.to_mesh().vertices])
    e.to_mesh_clear()
    sb = BVHTree.FromPolygons([tuple(p) for p in Pp], [tuple(t) for t in skin.T])
    ng = len(skin.groups)
    Wg = np.zeros((nu, nv, ng))
    TRI, BAR = np.zeros((nu, nv, 3), int), np.zeros((nu, nv, 3))
    gh = skin.groups.index("Head")
    for i in range(nu):
        for j in range(nv):
            jj = min(j, nck)
            loc, _, k, _ = sb.find_nearest(Vector(G[i, jj]))
            tri = skin.T[k]
            TRI[i, j], BAR[i, j] = tri, bf.bary_of(Pp, tri, np.array(loc))
            Wg[i, j] = (skin.Wb[tri] * BAR[i, j][:, None]).sum(0)
            if jj == nck:
                Wg[i, j, gh] = 0
    for _ in range(16):     # even: the nearest skin jumps between the chest and the arm
        R = Wg.copy()
        R[1:-1, 1:-1] = 0.5 * Wg[1:-1, 1:-1] + 0.125 * (Wg[:-2, 1:-1] + Wg[2:, 1:-1] + Wg[1:-1, :-2] + Wg[1:-1, 2:])
        R[0], R[-1], R[:, 0] = 0.5 * Wg[0] + 0.5 * Wg[1], 0.5 * Wg[-1] + 0.5 * Wg[-2], 0.5 * Wg[:, 0] + 0.5 * Wg[:, 1]
        Wg = R
    Lc = np.linalg.norm(np.diff(G[:, :nck + 1], axis=1), axis=2).sum(1)
    for _ in range(40):
        Lc[1:-1] = 0.25 * Lc[:-2] + 0.5 * Lc[1:-1] + 0.25 * Lc[2:]
    k_arm = SHORT[2] + (1 - SHORT[2]) * ss(SHORT[0], SHORT[1], Lc)
    arms = [skin.groups.index(g) for g in skin.groups if "Arm" in g]
    gc = skin.groups.index("UpperChest")
    lost = (Wg[:, :, arms] * (1 - k_arm)[:, None, None]).sum(2)
    Wg[:, :, arms] *= k_arm[:, None, None]
    Wg[:, :, gc] += lost
    t = np.clip((np.arange(nv) - nck) / (nv - 1 - nck), 0, 1)
    h = ss(HEAD_UP[0], HEAD_UP[1], t)[None, :, None]
    Wg = Wg / np.maximum(Wg.sum(2), 1e-9)[:, :, None] * (1 - h)
    Wg[:, :, gh] += h[:, :, 0]
    Wg = spread(Wg)
    pose = {pb.name: np.array(pb.matrix @ rig.data.bones[pb.name].matrix_local.inverted()) for pb in rig.pose.bones}
    Ms = np.array([pose.get(g, np.eye(4)) for g in skin.groups])
    rest = np.zeros_like(W)
    keepw, A_ = [], np.zeros((len(W), 4, 4))
    for i, w in enumerate(Wg):
        top_ = np.argsort(w)[::-1][:4]
        top_ = top_[w[top_] > 0.002]
        ww = w[top_] / w[top_].sum()
        keepw.append((top_, ww))
        A_[i] = (Ms[top_] * ww[:, None, None]).sum(0)
        rest[i] = (np.linalg.inv(A_[i]) @ np.append(W[i], 1))[:3]
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in rest], [], F)
    for p, m in zip(me.polygons, M):
        p.material_index, p.use_smooth = m, True
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for m in mats:
        me.materials.append(m)
    uvl = me.uv_layers.new(name="UVMap").data
    for p, uv in zip(me.polygons, UV):
        for k, li in enumerate(p.loop_indices):
            if uv is not None:
                uvl[li].uv = uv[k]
            else:
                c = me.vertices[me.loops[li].vertex_index].co
                uvl[li].uv = (c.x + c.y, c.z)
    for g in skin.groups:
        ob.vertex_groups.new(name=g)
    for i, (tp, ww) in enumerate(keepw):
        for j, x in zip(tp, ww):
            ob.vertex_groups[int(j)].add([i], float(x), "REPLACE")
    used = {x.group for v in me.vertices for x in v.groups}
    for g in [g for g in ob.vertex_groups if g.index not in used][::-1]:
        ob.vertex_groups.remove(g)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    if keys:
        ob.shape_key_add(name="Basis", from_mix=False)
        kb = body.data.shape_keys.key_blocks
        P0 = skin.P0
        fade = (1 - ss(0.0, 0.30, t))[None, :, None]
        for key in kb[1:]:
            if keys is not True and key.name not in keys:
                continue
            D = (np.array([v.co for v in key.data]) - P0)
            d = (D[TRI] * BAR[:, :, :, None]).sum(2) * fade
            if np.abs(d).max() < bf.MIN_KEY:
                continue
            for _ in range(12):
                R = d.copy()
                R[1:-1, 1:-1] = 0.5 * d[1:-1, 1:-1] + 0.125 * (d[:-2, 1:-1] + d[2:, 1:-1] + d[1:-1, :-2] + d[1:-1, 2:])
                d = R
            # over the dressed chest of this shape, arms down (the leather stands further out than the skin the cape rides)
            cl.set_keys([body, chest], {key.name: 1.0})
            pg.reset_pose(rig)
            fp.arms_down(rig, 1.0)
            bpy.context.view_layer.update()
            kb_, _, _ = posed_bvh([body, chest], rig)
            A4, R0, d0 = A_[:N_], rest[:N_], d.copy()
            for it in range(8):
                X = np.einsum("nij,nj->ni", A4[:, :3, :3], R0 + d.reshape(-1, 3)) + A4[:, :3, 3]
                Y = X.reshape(nu, nv, 3)
                Y = cape_out(kb_, Y, nck, CLEAR * 0.7)
                e_ = (np.linalg.solve(A4[:, :3, :3], (Y.reshape(-1, 3) - A4[:, :3, 3])[:, :, None])[:, :, 0] - R0).reshape(nu, nv, 3)
                d = e_
                if it < 7:
                    R = e_.copy()
                    R[1:-1, 1:-1] = 0.5 * e_[1:-1, 1:-1] + 0.125 * (e_[:-2, 1:-1] + e_[2:, 1:-1] + e_[1:-1, :-2] + e_[1:-1, 2:])
                    d = np.where(fade > 0, R, e_)
            near = ss(nck - 6, nck - 15, np.arange(nv))[None, :, None]      # not by the neckline: there the push pinched the crease
            # only where this shape moves the body, and evened: a lone vertex pushed off the edge of a shoulder lame stayed as a
            # dark pit on the shoulder (up to 8 mm, every bust key)
            mv = np.linalg.norm(d0, axis=2)
            for _ in range(12):
                mv[1:-1, 1:-1] = 0.5 * mv[1:-1, 1:-1] + 0.125 * (mv[:-2, 1:-1] + mv[2:, 1:-1] + mv[1:-1, :-2] + mv[1:-1, 2:])
            push = (d - d0) * near * ss(0.0004, 0.0030, mv)[:, :, None]
            for _ in range(KEY_EVEN):
                R = push.copy()
                R[1:-1, 1:-1] = 0.4 * push[1:-1, 1:-1] + 0.15 * (push[:-2, 1:-1] + push[2:, 1:-1] + push[1:-1, :-2] + push[1:-1, 2:])
                push = R
            d = d0 + push
            cl.set_keys([body, chest], {})
            sk = ob.shape_key_add(name=key.name, from_mix=False)
            sk.data.foreach_set("co", (rest + spread(d)).ravel())
            sk.value = 0.0
    ob["rareza"], ob["juego"], ob["material"] = cl.RARITY, cl.SET[cl.RARITY], "Cuero"
    ob["pieza"], ob["capucha"] = "casco", True
    rim = G[0, nck:]
    ob["borde"] = [float(x) for x in rim[:np.argmax(rim[:, 2]) + 1].ravel()]      # tuck_hair: the opening, neckline to temple
    pg.reset_pose(rig)
    bpy.context.view_layer.update()
    me.calc_loop_triangles()
    print("%s: %d vertices, %d triangulos" % (name, len(me.vertices), len(me.loop_triangles)))
    return ob


def lathe(c, axis, up, prof, m=20):
    """Solid of revolution on c: prof = (radius, height along axis); up fixes the first side's direction."""
    A = np.asarray(axis, float) / np.linalg.norm(axis)
    u = np.asarray(up, float) - A * np.dot(up, A)
    u /= np.linalg.norm(u)
    w = np.cross(A, u)
    V, F = [], []
    for r, h in prof:
        for k in range(m):
            g = 2 * math.pi * k / m
            V.append(np.asarray(c) + A * h + r * (math.cos(g) * u + math.sin(g) * w))
    for j in range(len(prof) - 1):
        for k in range(m):
            l = (k + 1) % m
            F.append((j * m + k, j * m + l, (j + 1) * m + l, (j + 1) * m + k))
    F.append(tuple((len(prof) - 1) * m + k for k in range(m)))
    return V, F


def ribbon(a, b, w, t, normal, sag=0.0, n=14):
    """A strap from a to b lying on `normal`: vertices, quads (closed section)."""
    a, b, nn = np.asarray(a, float), np.asarray(b, float), np.asarray(normal, float)
    nn = nn / np.linalg.norm(nn)
    d = b - a
    s = np.cross(nn, d)
    s /= np.linalg.norm(s)
    V, F = [], []
    for k in range(n):
        f = k / (n - 1)
        p = a + d * f + nn * sag * math.sin(math.pi * f)
        for x, y in ((-w / 2, 0), (w / 2, 0), (w / 2 * 0.8, t), (-w / 2 * 0.8, t)):
            V.append(p + s * x + nn * y)
    for k in range(n - 1):
        for j in range(4):
            l = (j + 1) % 4
            F.append((4 * k + j, 4 * k + l, 4 * k + 4 + l, 4 * k + 4 + j))
    F += [(3, 2, 1, 0), tuple(4 * (n - 1) + j for j in range(4))]
    return V, F


# ------------------------------------------------------------------ hair under the hood

SKULL = np.array((0.0, 0.033, 1.575))   # humano_f skull centre
HAIR = dict(margin=0.009,       # m the hair keeps inside the hood
            side=2.35,          # rad from the front: a strand whose part under the chin hangs before this goes out in front
            low=1.440,          # m: under the chin, where a strand's side is told
            enter=(1.520, 1.462),   # heights where a front strand goes in through the opening and out before the cape
            fold=1.405,         # the back hair under this stays gathered inside
            front=0.012,        # m before the cape, the chest...
            rim=0.012, smooth=6)


def islands(n, edges):
    lab = list(range(n))

    def find(x):
        while lab[x] != x:
            lab[x] = lab[lab[x]]
            x = lab[x]
        return x
    for a, b in edges:
        ra, rb = find(a), find(b)
        if ra != rb:
            lab[ra] = rb
    return np.array([find(i) for i in range(n)])


def hood_shell(hood, rig):
    """The hood's outer cloth (material 0) as it stands (world), and the opening's rim from the neckline up to the temple."""
    dg = bpy.context.evaluated_depsgraph_get()
    e = hood.evaluated_get(dg)
    me = e.to_mesh()
    V = [tuple(e.matrix_world @ v.co) for v in me.vertices]
    F = [tuple(p.vertices) for p in me.polygons if p.material_index == 0]
    e.to_mesh_clear()
    return BVHTree.FromPolygons(V, F), np.array(hood["borde"]).reshape(-1, 3)


def centre_of(p):
    """Where the test ray of a hair point starts: the skull's centre, under it the head's axis at the point's height."""
    return np.array((0.0, SKULL[1], min(p[2], SKULL[2])))


def clamp_in(bvh, p, margin):
    c = centre_of(p)
    d = p - c
    L = np.linalg.norm(d)
    if L < 1e-6:
        return p, 0.0
    hit = bvh.ray_cast(Vector(c), Vector(d / L), 0.6)
    if hit[0] is None or L <= hit[3] - margin:
        return p, 0.0
    return c + d / L * max(hit[3] - margin, 0.02), L - (hit[3] - margin)


def front_strand(p, shell, front_bvh):
    """A front strand's point: in to the opening's width, then before the rim, the cape and the chest."""
    rz, rx, ry = shell
    z0, z1 = HAIR["enter"]
    w = ss(z0, z1, p[2])
    if w <= 0:
        return p
    p = p.copy()
    sx = 1.0 if p[0] >= 0 else -1.0
    half = np.interp(max(p[2], z1), rz, rx) - HAIR["rim"]
    p[0] += w * (sx * min(abs(p[0]), half) - p[0])
    hit = front_bvh.ray_cast(Vector((p[0], -0.8, p[2])), Vector((0, 1, 0)), 1.2)
    lim = hit[0].y if hit[0] is not None else 9.0
    if p[2] > rz[0]:
        lim = min(lim, np.interp(p[2], rz, ry))
    else:       # under the neckline the strand comes to the cloth little by little (a step there bent the braids)
        lim = min(lim, ry[0] + (lim - ry[0]) * ss(rz[0], rz[0] - 0.09, p[2]))
    p[1] += w * (min(p[1], lim - HAIR["front"]) - p[1])
    return p


def tuck_hair(hair, hood, garments, rig):
    """The rule (Unity: once when the hood goes on, on the bind pose):
    1. an island of hair whose part under the chin hangs at the side or in front is a front strand, else back hair;
    2. every point over the neckline whose ray from the head's axis meets the hood goes back inside it (margin); points
       whose ray leaves through the face opening are not touched (the fringe);
    3. back hair under `fold` stays gathered inside the hood;
    4. front strands come in to the opening's width between `enter` heights and go on down before the cape and the chest.
    Returns how many points moved."""
    bvh, rim = hood_shell(hood, rig)
    front_bvh, _, _ = posed_bvh(garments, rig)
    shell = rim[:, 2], np.abs(rim[:, 0]), rim[:, 1]
    moved = 0
    for o in hair:
        me = o.data
        Mw = np.array(o.matrix_world)
        P = np.array([v.co for v in me.vertices]) @ Mw[:3, :3].T + Mw[:3, 3]
        E = np.array([e.vertices[:] for e in me.edges])
        lab = islands(len(P), E)
        frontal = np.zeros(len(P), bool)
        for l in np.unique(lab):
            I = np.where(lab == l)[0]
            low = P[I[P[I, 2] < HAIR["low"]]]
            if len(low):
                c = low.mean(0)
                frontal[I] = math.atan2(abs(c[0]), -(c[1] - SKULL[1])) < HAIR["side"]

        def rule(p, f):
            if f:
                p = front_strand(p, shell, front_bvh)
                if p[2] < HAIR["enter"][1]:
                    return p
            elif p[2] < HAIR["fold"]:
                k = min((HAIR["fold"] - p[2]) / 0.4, 1.0)
                p = np.array((np.clip(p[0], -.05, .05) * (1 - 0.6 * k), np.clip(p[1], .055, .10), HAIR["fold"] + 0.012 + 0.02 * k))
            return clamp_in(bvh, p, HAIR["margin"])[0]
        Q = np.array([rule(p, f) for p, f in zip(P, frontal)])
        D = Q - P
        mv = np.linalg.norm(D, axis=1) > 1e-5
        cnt = np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1).astype(float)[:, None]
        for _ in range(HAIR["smooth"]):     # even out the push along the strands, then the rule again
            mean = np.stack([np.bincount(E[:, 0], D[E[:, 1], c], len(P)) + np.bincount(E[:, 1], D[E[:, 0], c], len(P)) for c in range(3)], 1) / cnt
            D[mv] += 0.5 * (mean[mv] - D[mv])
        Q = np.array([rule(p, f) for p, f in zip(P + D, frontal)])
        bad = cross_verts(Q, me, bvh)      # what still crosses the cloth (long triangles over the rim): pulled in
        for k in range(12):
            if not len(bad):
                break
            for i in bad:
                Q[i, 0] *= 0.94
                Q[i, 1] = Q[i, 1] - 0.004 if frontal[i] and Q[i, 2] < HAIR["enter"][0] else Q[i, 1] + 0.06 * (SKULL[1] - Q[i, 1])
            bad = cross_verts(Q, me, bvh)
        moved += int((np.linalg.norm(Q - P, axis=1) > 1e-4).sum())
        Mi = np.linalg.inv(Mw)
        R = Q @ Mi[:3, :3].T + Mi[:3, 3]
        me.vertices.foreach_set("co", R.ravel())
        me.update()
    return moved


def cross_verts(Q, me, bvh):
    """Vertices of the hair triangles that cross the hood's cloth."""
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    hits = {a for a, _ in BVHTree.FromPolygons([tuple(p) for p in Q], [tuple(int(v) for v in t) for t in T]).overlap(bvh)}
    return np.unique(T[sorted(hits)]) if hits else np.zeros(0, int)


def hair_out(hair, hood, rig):
    """(hair points past the hood's cloth, sample points, hair triangles crossing the cloth). Points: vertices, edge
    middles and triangle centres over the neckline; those whose ray leaves by the face opening do not count."""
    bvh, rim = hood_shell(hood, rig)
    out = total = cross = 0
    for o in hair:
        me = o.data
        Mw = np.array(o.matrix_world)
        P = np.array([v.co for v in me.vertices]) @ Mw[:3, :3].T + Mw[:3, 3]
        me.calc_loop_triangles()
        T = np.array([t.vertices[:] for t in me.loop_triangles])
        E = np.array([e.vertices[:] for e in me.edges])
        for p in np.vstack([P, P[E].mean(1), P[T].mean(1)]):
            if p[2] < HAIR["enter"][1] - 0.01:
                continue
            total += 1
            out += clamp_in(bvh, p, 0.0)[1] > 0.0005
        cross += len({a for a, _ in BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T]).overlap(bvh)})
    return out, total, cross


# ------------------------------------------------------------------ the hood's shade on the face

SHADE = dict(z=(1.498, 1.540), bow=3.5, k=0.52, colour=(0.055, 0.022, 0.030))     # m at rest (head-local in Unity): full over z1,
# none under z0, the line bows down at the sides; k how dark


def face_shade(body, hair, rig, on=True):
    """Forehead and eyes darkened under the visor, whatever the material: a mix to a dark violet by height over the eye
    line, in the head's frame. Unity (toon skin, eyes, hair): the same factor as a head-local gradient (kit-armaduras)."""
    emp = bpy.data.objects.get("sombra_capucha")
    if emp is None:
        emp = bpy.data.objects.new("sombra_capucha", None)
        bpy.context.scene.collection.objects.link(emp)
        emp.parent, emp.parent_type, emp.parent_bone = rig, "BONE", "Head"
        bpy.context.view_layer.update()
        emp.matrix_world = Matrix.Identity(4)
        bpy.context.view_layer.update()
    ms = {m for m in body.data.materials if m and ("FACE" in m.name.upper() or "EYE" in m.name.upper())}
    ms |= {m for o in hair for m in o.data.materials if m}
    for m in ms:
        nt = m.node_tree
        v = nt.nodes.get("sombra_k")
        if v is None:
            N, L = nt.nodes.new, nt.links.new
            out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL" and n.is_active_output)
            src = out.inputs["Surface"].links[0].from_socket
            tc, sep = N("ShaderNodeTexCoord"), N("ShaderNodeSeparateXYZ")
            tc.object = emp
            L(tc.outputs["Object"], sep.inputs[0])

            def math_(op, a, b):
                q = N("ShaderNodeMath")
                q.operation = op
                for k, x in enumerate((a, b)):
                    if isinstance(x, (int, float)):
                        q.inputs[k].default_value = x
                    else:
                        L(x, q.inputs[k])
                return q.outputs[0]
            zz = math_("ADD", sep.outputs["Z"], math_("MULTIPLY", math_("MULTIPLY", sep.outputs["X"], sep.outputs["X"]), SHADE["bow"]))
            mr = N("ShaderNodeMapRange")
            mr.interpolation_type = "SMOOTHSTEP"
            mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = SHADE["z"]
            L(zz, mr.inputs["Value"])
            v = N("ShaderNodeValue")
            v.name = "sombra_k"
            fac = math_("MULTIPLY", mr.outputs["Result"], v.outputs[0])
            em = N("ShaderNodeEmission")
            em.inputs["Color"].default_value = SHADE["colour"] + (1,)
            dark = em.outputs[0]
            bs = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bs and bs.inputs["Alpha"].links:
                tr, mx = N("ShaderNodeBsdfTransparent"), N("ShaderNodeMixShader")
                L(bs.inputs["Alpha"].links[0].from_socket, mx.inputs[0])
                L(tr.outputs[0], mx.inputs[1]), L(dark, mx.inputs[2])
                dark = mx.outputs[0]
            mix = N("ShaderNodeMixShader")
            L(fac, mix.inputs[0]), L(src, mix.inputs[1]), L(dark, mix.inputs[2])
            L(mix.outputs[0], out.inputs["Surface"])
        v.outputs[0].default_value = SHADE["k"] if on else 0.0
