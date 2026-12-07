"""Seated drape of the workshop (TALLER.md 2): what a piece does when the thighs rise 90 deg. Three ways, one per kind of piece.

    sit_march(ob, body, rig, skin, skirt, riders, yokes)   cloth: the skirt laid over the lap by cloth length from the belt (key `Sentada`)
    sit_rigid(ob, body, rig, skin, hangs, rest_on)         hangings (pouch, book, lantern): one rigid turn about the anchor (key `Sentada`)
    sit_lames(ob, body, rig, skin)                         strips of plate: Sit_L / Sit_R (attribute `sit`: placas_caballero.sit_keys, `tira`: guerrero_oso.sit_keys)

sit_march is peregrino_sanador._sit_pusher / _sit_seat_march / _sit_front_march / sit_drape moved without changing a number (golden
test: taller_dorada.py sentada); its lineage is Custodia's _march_lap. The numbers are SIT_SKIRT; the same SIT_FLEX 35-90 deg that
femenina_piernas.drive_sit_keys and HeavyArmour.DriveSitKeys use turns the key on.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import banador_f as bf  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import personajes_galeria as pg  # noqa: E402

lerp, sst, unit = cl.lerp, bf.smoothstep, cl.unit
SKIRT_THICK = 0.0028                            # m: skirt cloth thickness (>= 2.5 mm)
SIT_RIGID = dict(rest_clear=0.004, max_turn=70.0, step=2.0, samples=300, near=0.30,   # m / deg: sit_rigid rests the lowest point 4 mm over rest_on
                 side_turn=60.0, side_step=6.0, coarse_step=4.0, inside_samples=80,    # 2nd axis when the 1st turn leaves it in the body or an arm
                 inside_cost=1000.0, turn_cost=0.05)                                    # score: inside points >> mm off the rest >> degrees turned
SIT_SKIRT = dict(thigh_x=0.083, lap_clear=0.007, smooth_rounds=6,
                 front_y=-0.02, bridge=0.020, outer_x=0.13, outer_slope=1.1, outer_drop=0.06,    # front panel marched over the lap
                 x_span=0.26, grid_nx=27, march_ny=48, settle=0.055, knee_r=0.026, knee_hang_clear=0.022, knee_max_fwd=0.028,
                 seat_clear=0.004, seat_pct=5, seat_spread=0.25, seat_droop=0.20, min_clear=0.004, relax_rounds=2, relax_alpha=0.5, push_reach=0.04, floor_z=0.035, same_col=0.008)


def pose_v(V, W, M):
    A = np.einsum("ng,gij->nij", W / np.maximum(W.sum(1), 1e-9)[:, None], M)
    return np.einsum("nij,nj->ni", A, np.hstack([V, np.ones((len(V), 1))]))[:, :3]


def _sit_pusher(P, skin):
    """Returns push(p): lifts a seated cloth point out of the seated skin to SIT_SKIRT min_clear along the skin normal."""
    S = SIT_SKIRT
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])
    Ns = bf.vnormals(P, skin.T)

    def push(p):
        loc, _, fi, _ = bvh.find_nearest(Vector(p), S["push_reach"])
        if loc is not None:
            tri = skin.T[fi]
            n = unit((Ns[tri] * bf.bary_of(P, tri, np.array(loc))[:, None]).sum(0))
            sd = float((p - np.array(loc)) @ n)
            if sd < S["min_clear"]:
                p = np.array(loc) + n * S["min_clear"]
        return p
    return push


def _sit_seat_march(V0, V, Vh, rest, fixed, outer, push, seat_z):
    """Side and back skirt vertices that would hang below the seat: they drop from the belt to the seat plane, then lie on it
    spreading outward and sagging at its edge (seat_spread / seat_droop of the remaining cloth length, the rest gathers in folds). Returns the new posed positions."""
    S = SIT_SKIRT
    out = V.copy()
    fix_ids = np.flatnonzero(fixed)
    cen = Vh[fixed][:, :2].mean(0)
    z_s = S["seat_floor"] if S.get("seat_floor") else seat_z + S["seat_clear"]      # seat_floor: the side and back cloth hangs to the floor beside the seat instead of lying on its plane
    for i in np.flatnonzero(rest):
        cand = fix_ids[outer[fix_ids] == outer[i]]
        d0 = np.linalg.norm(V0[cand, :2] - V0[i, :2], axis=1)
        close = cand[d0 <= d0.min() + S["same_col"]]
        j = int(close[np.argmin(V0[close, 2])])
        s_i = float(np.linalg.norm(V0[i] - V0[j]))
        h0 = max(float(V[j, 2]) - z_s, 0.0)
        past = max(s_i - h0, 0.0)
        base_xy = V[j, :2] + (V0[i, :2] - V0[j, :2]) * S.get("seat_flare", 1.0) if S.get("seat_anchor") else Vh[i, :2]     # anchor: the curtain hangs from its belt column as at rest (the thigh's weights carried it forward as a wedge)
        xy = base_xy + unit(base_xy - cen) * past * S["seat_spread"]
        z = max(float(V[j, 2]) - s_i, z_s) - min(past * S["seat_droop"], S.get("seat_drop_max", 9.0))      # seat_drop_max: a long habit gathers on the seat, it never falls past it
        out[i] = push(np.array((xy[0], xy[1], z + (SKIRT_THICK if outer[i] else 0.0))))
    return out


def _sit_front_march(V0, V, Vh, front, outer, free, E, P, push, lap, knee_z, y_knee_front):
    """Seated front panel: every free vertex is laid along its column over the lap (belt -> thigh top -> knee front -> shin),
    by cloth length from the belt, so the front lies as one cloth whatever the weights did. Returns the new posed positions."""
    S = SIT_SKIRT
    mov, fix = front & (free > 0.02), front & (free <= 0.02)
    out = V.copy()
    if not mov.any() or not fix.any():
        return out
    fix_ids = np.flatnonzero(fix)
    r_k = S["knee_r"]
    arc_k = 0.5 * math.pi * r_k
    y_hang = y_knee_front - S["knee_hang_clear"]
    y_lim = y_knee_front - S["knee_max_fwd"]
    knee_y = y_hang + r_k
    xs = np.linspace(-S["x_span"], S["x_span"], S["grid_nx"])
    ys = np.linspace(float(V[fix_ids, 1].max()) + 0.01, knee_y, S["march_ny"])
    zg = np.full((len(xs), len(ys)), -9.0)
    for ix, x in enumerate(xs):
        xm = math.copysign(S["thigh_x"], x if x else 1.0)
        drop = min(S["outer_slope"] * max(abs(x) - S["outer_x"], 0.0), S["outer_drop"])
        for iy, y in enumerate(ys):
            zg[ix, iy] = max(lap(x, y), lap(xm, y) - S["bridge"] - drop)
    ok = zg > -5.0
    for ix in range(len(xs)):
        if ok[ix].any():
            zg[ix] = np.interp(np.arange(len(ys)), np.flatnonzero(ok[ix]), zg[ix, ok[ix]])
    for ix in np.flatnonzero(~ok.any(1)):
        zg[ix] = zg[np.flatnonzero(ok.any(1))[np.argmin(np.abs(np.flatnonzero(ok.any(1)) - ix))]]
    z_raw = zg.copy()
    for _ in range(4):
        pad = np.pad(zg, ((1, 1), (1, 1)), mode="edge")
        zg = np.maximum(z_raw, 0.5 * zg + 0.125 * (pad[2:, 1:-1] + pad[:-2, 1:-1] + pad[1:-1, 2:] + pad[1:-1, :-2]))

    def grid(x, y):
        fx = np.clip((x - xs[0]) / (xs[1] - xs[0]), 0.0, len(xs) - 1.001)
        fy = np.clip((y - ys[0]) / (ys[1] - ys[0]), 0.0, len(ys) - 1.001)
        i0, j0 = int(fx), int(fy)
        wx, wy = fx - i0, fy - j0
        return float((zg[i0, j0] * (1 - wx) + zg[i0 + 1, j0] * wx) * (1 - wy) + (zg[i0, j0 + 1] * (1 - wx) + zg[i0 + 1, j0 + 1] * wx) * wy)

    def march(i):
        cand = fix_ids[outer[fix_ids] == outer[i]]
        if not len(cand):
            cand = fix_ids
        dx = np.abs(V0[cand, 0] - V0[i, 0])
        close = cand[dx <= dx.min() + S["same_col"]]
        j = int(close[np.argmin(V0[close, 2])])
        s_i = float(np.linalg.norm(V0[i] - V0[j]))
        x = float(Vh[i, 0])
        k_o = float(np.clip((abs(x) - S["outer_x"]) / S["outer_hang_w"], 0.0, 1.0)) if S.get("outer_hang") else 0.0     # beyond the thigh's side: hangs straight down, not on along the lap
        ym = np.linspace(float(V[j, 1]), knee_y + (float(V[j, 1]) - knee_y) * k_o, S["march_ny"])
        zm = np.array([max(lerp(float(V[j, 2]), grid(x, y) + S["lap_clear"], float(sst(0.0, S["settle"], float(V[j, 1]) - y))),
                           grid(x, y) + S["lap_clear"]) for y in ym])
        arc = np.concatenate([[0.0], np.cumsum(np.hypot(np.diff(ym), np.diff(zm)))])
        if s_i <= arc[-1]:
            y_t, z_t = float(np.interp(s_i, arc, ym)), float(np.interp(s_i, arc, zm))
            k = min(int(np.searchsorted(arc, s_i)), len(ym) - 1)
            ty, tz = unit(np.array((ym[k] - ym[max(k - 1, 0)], zm[k] - zm[max(k - 1, 0)])))
            ny, nz = tz, -ty
        elif k_o > 0.0:
            y_t, z_t, ny, nz = float(ym[-1]), max(float(zm[-1]) - (s_i - float(arc[-1])), S.get("outer_floor", S["floor_z"])), -1.0, 0.0      # outer_floor: a long habit's side cloth gathers beside the seat instead of reaching the floor
        else:
            past = s_i - float(arc[-1])
            if past <= arc_k:
                a = past / r_k
                y_t, z_t, ny, nz = knee_y - r_k * math.sin(a), zm[-1] - r_k * (1.0 - math.cos(a)), -math.sin(a), math.cos(a)
            else:
                y_t, z_t, ny, nz = y_hang, max((zm[-1] - r_k) - (past - arc_k), S["floor_z"]), -1.0, 0.0
        x -= math.copysign(max(abs(x) - S["outer_x"], 0.0) * S.get("outer_pull", 0.0) * k_o, x)      # the hanging flap draws in toward the thigh
        p = push(np.array((x, y_t, z_t)))
        p[1] = max(p[1], y_lim)
        return p + (SKIRT_THICK * np.array((0.0, ny, nz)) if outer[i] else 0.0)

    ids = np.flatnonzero(mov)
    for i in ids:
        out[i] = march(i)
    if len(E):
        a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a, minlength=len(V)), 1)
        for _ in range(S["relax_rounds"]):
            m = np.stack([np.bincount(a, out[b, c], len(V)) for c in range(3)], 1) / deg[:, None]
            out[ids] += S["relax_alpha"] * (m[ids] - out[ids])
    for i in ids:
        out[i] = push(out[i])
    return out


def _sit_march(ob, body, rig, skin, skirt, riders=(), yokes=(), key="Sentada", pose=None):
    """Key `Sentada` on a piece with a skirt (part ids in its `parte` attribute): the skirt hangs smoothly on the seated thighs
    (front panel marched over the lap by cloth length, sides and back on the seat), riders (slit rims, hem band) follow it flush.
    skirt: part id; riders, yokes: part ids (a yoke is pushed out of the skin but not marched). pose: the seated pose fn of this
    body (contexto.poses(sex)["sentada"]; default the woman's). Returns the key's coordinates."""
    me = ob.data
    ca = me.color_attributes.get(cl.at.FREE_ATTR)
    free = np.array([d.color[0] for d in ca.data]) if ca else np.zeros(len(me.vertices))
    P = gu.posed(body, rig, pose or gu.poses()["sentada"])
    M = gu.bone_mats(rig, [g.name for g in ob.vertex_groups])
    knee_z = 0.5 * (float(rig.pose.bones["LeftLowerLeg"].head[2]) + float(rig.pose.bones["RightLowerLeg"].head[2]))
    src = me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices
    V0 = np.array([v.co for v in src])
    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V = pose_v(V0, W, M)
    W_hips = np.zeros_like(W)
    W_hips[:, [g.name for g in ob.vertex_groups].index("Hips")] = 1.0
    Vh = pose_v(V0, W_hips, M)
    pg.reset_pose(rig)

    part_arr = np.zeros(len(V0), dtype=int)
    if "parte" in me.attributes:
        p_vals = np.zeros(len(V0), dtype=np.float32)
        me.attributes["parte"].data.foreach_get("value", p_vals)
        part_arr = np.round(p_vals).astype(int)

    is_skirt = part_arr == skirt
    is_rider = np.isin(part_arr, list(riders))
    legs_ = skin.T[(skin.wleg[skin.T] > 0.5).all(1)]
    bvh = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in legs_])
    D = np.zeros(len(V))
    push = _sit_pusher(P, skin)
    front = is_skirt & (V0[:, 1] < SIT_SKIRT["front_y"])
    on = is_skirt & (free > 0.02) & (V[:, 2] > P[legs_.ravel(), 2].max() - 0.30) & (V0[:, 1] < 0.03) & ~front

    def lap(x, y):
        hit = bvh.ray_cast(Vector((x, y, 1.5)), Vector((0, 0, -1)))
        return hit[0].z if hit[0] is not None else -9.0

    for i in np.where(on)[0]:
        x, y, z = V[i]
        mid = lap(math.copysign(SIT_SKIRT["thigh_x"], x), y)
        if mid < 0:
            continue
        z1 = max(lap(x, y), mid - 0.020) if abs(x) < 0.13 else mid - 0.020 - min(1.1 * (abs(x) - 0.13), 0.06)
        h = z - z1 - SIT_SKIRT["lap_clear"]
        D[i] = -0.80 * h if h > 0 else (-h * 0.97 if h > -0.10 and abs(x) < 0.15 else 0.0)
    E = np.array([e.vertices for e in me.edges])
    E = E[(free[E] > 0).all(1) & is_skirt[E].all(1)]
    if len(E):
        a, b = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
        deg = np.maximum(np.bincount(a, minlength=len(D)), 1)
        for _ in range(SIT_SKIRT["smooth_rounds"]):
            m = np.bincount(a, D[b], len(D)) / deg
            D = np.where(is_skirt & (free > 0.02) & ~front, np.where(on & (D != 0), 0.7 * D + 0.3 * m, 0.4 * D + 0.6 * m), D)
    V_new = V.copy()
    V_new[:, 2] += D
    if front.any():
        me.calc_loop_triangles()
        sk_t = np.array([t.vertices[:] for t in me.loop_triangles if is_skirt[t.vertices].all()], int)
        cen = V0[is_skirt][:, :2].mean(0)
        outer = (bf.vnormals(V0, sk_t)[:, :2] * (V0[:, :2] - cen)).sum(1) > 0.0
        y_knee = float(np.percentile(P[legs_.ravel()][np.abs(P[legs_.ravel(), 2] - knee_z) < 0.055, 1], 2))
        bw = SIT_SKIRT.get("blend_y", 0.0)      # blend_y: half-width (m) of the crossfade at the side seams between the front march and the seat march (a long habit's two ends are a metre apart there)
        band = is_skirt & (free > 0.02) & (np.abs(V0[:, 1] - SIT_SKIRT["front_y"]) < bw) if bw else np.zeros(len(V0), bool)
        ext = front | band
        Ef = np.array([e.vertices for e in me.edges])
        Ef = Ef[ext[Ef].all(1)]
        for i in np.flatnonzero((is_skirt | np.isin(part_arr, list(yokes))) & ~(front & (free > 0.02))):
            V_new[i] = push(V_new[i])
        hips_t = skin.T[(skin.Wb[:, skin.groups.index("Hips")][skin.T] > 0.45).all(1)]
        seat_z = float(np.percentile(P[hips_t.ravel(), 2], SIT_SKIRT["seat_pct"]))
        if "outer_floor_drop" in SIT_SKIRT:
            SIT_SKIRT["outer_floor"] = seat_z - SIT_SKIRT["outer_floor_drop"]
        F = _sit_front_march(V0, V_new, Vh, ext, outer, free, Ef, P, push, lap, knee_z, y_knee)
        V_new[front] = F[front]
        rest = is_skirt & ~front & (free > 0.02) & (V_new[:, 2] < seat_z + SIT_SKIRT["seat_clear"])
        fixed = is_skirt & ~front & (free <= 0.02)
        if rest.any() and fixed.any():
            print("SENTADA asiento z=%.3f, %d vertices de lado/espalda sobre el asiento" % (seat_z, rest.sum()))
            V_new[rest] = _sit_seat_march(V0, V_new, Vh, rest, fixed, outer, push, seat_z)[rest]
        if band.any() and fixed.any():
            Sx = _sit_seat_march(V0, V_new, Vh, band, fixed, outer, push, seat_z)
            w = sst(0.0, 1.0, (V0[band, 1] - (SIT_SKIRT["front_y"] - bw)) / (2.0 * bw))[:, None]      # 0 on the front side of the seam, 1 behind it
            V_new[band] = (1.0 - w) * F[band] + w * Sx[band]

    # Keep slit rims, hem band and front band riding flush on the draped skirt
    if is_rider.any() and is_skirt.any():
        me.calc_loop_triangles()
        sk_tris = np.array([t.vertices[:] for t in me.loop_triangles if is_skirt[t.vertices].all()], int)
        if len(sk_tris):
            bvh_sk0 = BVHTree.FromPolygons([tuple(p) for p in V0], [tuple(t) for t in sk_tris])
            D_vec = V_new - V
            for vi in np.flatnonzero(is_rider):
                loc, _, fi, _ = bvh_sk0.find_nearest(Vector(V0[vi]))
                if loc is not None:
                    tr = sk_tris[fi]
                    bar = bf.bary_of(V0, tr, np.array(loc))
                    V_new[vi] = V[vi] + (D_vec[tr] * bar[:, None]).sum(0)

    D_tot = V_new - V
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    K = np.where((np.abs(D_tot).max(1) > 1e-6)[:, None], gu.unpose(V_new, W, M), V0)
    k = me.shape_keys.key_blocks.get(key) or ob.shape_key_add(name=key, from_mix=False)
    k.data.foreach_set("co", K.ravel())
    k.value = 0.0
    return K


def sit_rigid(ob, body, rig, skin, hangs, rest_on="muslo", key="Sentada", support=None, pose=None):
    """Key `Sentada` for hangings (pouch, scroll case, book, lantern, censer): each hang turns as ONE rigid body about its anchor so
    that its lowest point rests `rest_clear` over `rest_on`, the anchor staying where the skinning puts it (hung from the belt).
    hangs: [(vertex ids of the item and its chain, anchor point at rest)]. rest_on: "muslo" (seated thighs), "cuerpo" (the whole skin),
    or `support` = a BVHTree. The turn is about the horizontal axis that swings the item toward/away from the support (sign by search).
    pose: the seated pose fn of THIS body (contexto.poses(sex)["sentada"]): the man sits in al.pose_sit, not the woman's fl.pose_sit,
    and a key made in the other pose sank his lantern into the thigh and forearm (2026-12-07)."""
    me, S = ob.data, SIT_RIGID
    P = gu.posed(body, rig, pose or gu.poses()["sentada"])
    names = [g.name for g in ob.vertex_groups]
    M = gu.bone_mats(rig, names)
    src = me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices
    V0 = np.array([v.co for v in src])
    W = np.zeros((len(V0), len(names)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    V = pose_v(V0, W, M)
    pg.reset_pose(rig)
    T = skin.T[(skin.wleg[skin.T] > 0.5).all(1)] if rest_on == "muslo" else skin.T
    bvh = support or BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in T])

    def clear(Q):                       # height of each point over the support along its normal (negative: inside)
        out = np.full(len(Q), 9.0)
        for k, q in enumerate(Q):
            loc, n, _, d = bvh.find_nearest(Vector(q), S["near"])
            if loc is not None:
                out[k] = (Vector(q) - loc).dot(n)
        return out

    whole = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(t) for t in skin.T])

    def inside(Q):                      # points inside the seated body, arms included (odd crossings straight down)
        n = 0
        for q in Q:
            k, o = 0, Vector(q)
            for _ in range(16):
                hit = whole.ray_cast(o, Vector((0, 0, -1)), 3.0)[0]
                if hit is None:
                    break
                k, o = k + 1, hit + Vector((0, 0, -1e-5))
            n += k % 2
        return n

    def turn(Q, a, u, deg):             # Rodrigues rotation of Q about the axis u through a
        c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
        q = Q - a
        return a + q * c + np.cross(u, q) * s + u * (q @ u)[:, None] * (1 - c)
    V_new = V.copy()
    for ids, anchor in hangs:
        ids = np.asarray(ids)
        a = V[ids[np.argmin(np.linalg.norm(V0[ids] - np.asarray(anchor), axis=1))]]
        Q = V[ids]
        sample = Q[np.linspace(0, len(Q) - 1, min(S["samples"], len(Q))).astype(int)]
        loc, n, _, _ = bvh.find_nearest(Vector(Q[np.argmin(Q[:, 2])]), 1.0)
        if loc is None:
            continue
        u = np.cross(Q.mean(0) - a, np.array(n))                    # the axis that swings the item along the support's normal
        if np.linalg.norm(u) < 1e-6:
            u = np.array((0.0, 1.0, 0.0))
        u /= np.linalg.norm(u)
        degs = np.arange(-S["max_turn"], S["max_turn"] + 1e-9, S["step"])
        gap = np.array([clear(turn(sample, a, u, g)).min() - S["rest_clear"] for g in degs])
        # the turn nearest 0 where the lowest point sits at rest_clear: a sign change of gap, else the best in range
        cross = [i for i in range(len(degs) - 1) if gap[i] * gap[i + 1] <= 0]
        if cross:
            i = min(cross, key=lambda i: abs(degs[i]))
            g = degs[i] - gap[i] * (degs[i + 1] - degs[i]) / (gap[i + 1] - gap[i]) if gap[i + 1] != gap[i] else degs[i]
        else:
            g = degs[int(np.argmin(np.abs(gap)))]
        n_in = inside(turn(sample[::max(1, len(sample) // S["inside_samples"])], a, u, g))
        if n_in:        # the 1st turn leaves it in the body or a forearm (the man's lantern, 2026-12-07): search a 2nd axis too
            u2 = np.cross(cl.unit(Q.mean(0) - a), u)
            u2 /= max(np.linalg.norm(u2), 1e-9)
            sub = sample[::max(1, len(sample) // S["inside_samples"])]
            best = None
            for g1 in np.arange(-S["max_turn"], S["max_turn"] + 1e-9, S["coarse_step"]):
                for g2 in np.arange(-S["side_turn"], S["side_turn"] + 1e-9, S["side_step"]):
                    R = lambda X: turn(turn(X, a, u, g1), a, u2, g2)        # noqa: E731
                    sc = (inside(R(sub)) * S["inside_cost"] + abs(clear(R(sample)).min() - S["rest_clear"]) * 1000.0
                          + S["turn_cost"] * (abs(g1) + abs(g2)))
                    if best is None or sc < best[0]:
                        best = (sc, g1, g2)
            print("SIT_RIGID 2 ejes: %d puntos dentro con %.0f grados; queda %.0f / %.0f grados (puntaje %.1f)" % (n_in, g, best[1], best[2], best[0]))
            V_new[ids] = turn(turn(Q, a, u, best[1]), a, u2, best[2])
        else:
            V_new[ids] = turn(Q, a, u, g)
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    moved = np.abs(V_new - V).max(1) > 1e-6
    K = np.where(moved[:, None], gu.unpose(V_new, W, M), V0)
    k = me.shape_keys.key_blocks.get(key) or ob.shape_key_add(name=key, from_mix=False)
    k.data.foreach_set("co", K.ravel())
    k.value = 0.0
    return K


def sit_lames(ob, body, rig, skin):
    """Sit_L / Sit_R of strips of plate, both lineages by the attribute the object carries: `sit` (the rigid lames of the Knight's
    tassets, placas_caballero.sit_keys) or `tira` (the leather strips, guerrero_oso.sit_keys). Same code as the sets, one entry."""
    attrs = ob.data.attributes
    if "sit" in attrs:
        import placas_caballero as pc
        return pc.sit_keys(ob, body, rig, skin)
    if "tira" in attrs:
        return gu.sit_keys(ob, body, rig, skin)
    raise ValueError("sit_lames: %s has neither a `sit` nor a `tira` attribute" % ob.name)


def sit_march(ob, body, rig, skin, skirt, riders=(), yokes=(), key="Sentada", pose=None, over=None):
    """_sit_march with SIT_SKIRT numbers overridden for this skirt only (`over`: a long habit gathers its extra cloth by the seat instead of
    spreading it in a flat wing: seat_spread low, seat_droop high); the dict is put back after, so the golden test and other skirts are untouched."""
    keep = dict(SIT_SKIRT)
    SIT_SKIRT.update(over or {})
    try:
        return _sit_march(ob, body, rig, skin, skirt, riders, yokes, key, pose)
    finally:
        SIT_SKIRT.clear()
        SIT_SKIRT.update(keep)
