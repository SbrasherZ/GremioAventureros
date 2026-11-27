"""Mage dress, Rare (author 2026-11-26: «intentá que la siguiente tenga más fan service para las casters»; approach
approved the same day after his saved refs femenina_60 / 61 / 48). The Common tunic's base cloth (tela_base.py: fit,
drape, keys) in spider silk, the Rare fibre (DECISIONES 2026-11-24, one fibre one rarity), cut after the build (cuts
and child pieces only: one cloth base per sleeve type, cuts trimmed in Unity):
a strapless bodice with a plunging V, detached sleeves (the fitted sleeve cut away from the shoulder to mid upper arm),
an over-skirt open at the front from the waist in an inverted V, a high-cut body under it (a skin-tight piece from the
body's own skin), trims on every new edge. Her only: the male Rare has no fan service.

    blender --background --factory-startup --python vestido_maga.py -- [seed N] [quick nosheet nomeasure save]
    blender --background --factory-startup --python vestido_maga.py -- variantes [seeds...]
"""
import itertools
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402

import abrigo_mago as am  # noqa: E402
import adornos  # noqa: E402
import personajes_vroid as pv  # noqa: E402
import tunica_maga as tm  # noqa: E402

tb = tm.tb
pp = tb.pp

# spider silk: a visible fine weave, glossier than wool (the satin scan read as latex)
SPIDER = dict(src="rough_linen", rep=3.0, nor=1.8, mix=0.45, grain=2.5, rough=(0.35, 0.72))
BASE_R = dict(tm.BASE, fabric=SPIDER, mat="decor_vestido_seda_arana", slit_z=-1.0, hem_z=0.13,
              colour=(0.16, 0.10, 0.26))

# bodice cuts on the draped basis (T pose, humano_f heights)
TOP = dict(front=1.285, back=1.215)          # strapless top edge: over the bust in front, lower at the back
VEE = dict(top=1.33, bottom=1.10, w=0.075)    # plunge: half width at `top`, sides meet under the bust
VEE_R = 0.01                                  # m: the point rounded (its bottom ~2 cm over VEE bottom, as 1.12 was)
SHOULDER_X = (0.14, 0.235)                   # |x| (T pose): the front edges' pull and hold reach (0.105 cut down the
                                             # side of a big bust: the piping sank 11 mm at 70); the top line's reach
PULL_POINT = (0.04, 0.09)                    # m over VEE bottom where the pull fades in (the round point is ~2 cm up)
PULL_R = 0.03                                # m from the cut edge over which the bodice is pulled from the bust bridge
                                             # back onto the skin (the bridge across the cleavage left the V's edges
                                             # standing in front of it)
FRONT_OPEN = 1.04                            # over-skirt open at the front under this (skirt top ~1.11; at 1.08 its
                                             # trim rose to 1.15, a gold block over the 5 cm band)
FRONT_GAP = (0.02, 0.45)                      # inverted V: half width (m) at FRONT_OPEN, + per m down (tela_base)
BODY = dict(off=0.0012, front_x=0.15, front_hi=1.05, back_lo=0.80, back_x=0.16, top=0.02, snap=0.035)
BODY_COLOUR = (0.05, 0.05, 0.07)

SNAP = 0.012      # m: a cut-edge point this close to its cut line is slid onto it (the cut follows the dense faces)
SNAP_Z = 0.025    # m: the same up or down onto the top line (the source's back opening left a 2 cm notch)
CRUMB = 60        # fitted islands under this many faces after a cut go
HOLE = 8          # boundary loops of at most this many edges inside the fitted part are filled


def _cut(ob, drop_face, snap=None):
    """Deletes the faces drop_face(centre, face) picks; keeps keys, weights and libre with the kept vertices and
    recounts n_cuerpo / n_falda (fitted [0, nf), skirt [nf, nk), bells after). snap(co) -> the (dx, dz) that puts a
    new edge point on its cut line, or None: applied to the basis and every key, then the points it brings together
    are merged (as adornos.open_front does)."""
    me = ob.data
    nf, nk = ob["n_cuerpo"], ob["n_falda"]
    bm = bmesh.new()
    bm.from_mesh(me)
    old = bm.verts.layers.int.new("viejo")
    for v in bm.verts:
        v[old] = v.index
    drop = [f for f in bm.faces if drop_face(f.calc_center_median(), f)]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # crumbs: small fitted islands the cut left (specks on the sheet)
    seen, crumbs = set(), []
    for f0 in bm.faces:
        if f0 in seen or f0.verts[0][old] >= nf:
            continue
        isl, stack = [f0], [f0]
        seen.add(f0)
        while stack:
            for e in stack.pop().edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        isl.append(g)
                        stack.append(g)
        if len(isl) < CRUMB:
            crumbs += isl
    bmesh.ops.delete(bm, geom=crumbs, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # pinholes: a lone face whose centre passed the test inside the kept cloth (white specks on the sheet)
    new = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary and e.verts[0][old] < nf], sides=HOLE)
    bmesh.ops.triangulate(bm, faces=new["faces"])
    if snap:
        keys = list(bm.verts.layers.shape.values())
        edge = []
        for v in bm.verts:
            m = snap(v.co) if v.is_boundary and v[old] < nf else None
            if m:
                for co in [v.co] + [v[k] for k in keys]:
                    co.x += m[0]
                    co.z += m[1]
                edge.append(v)
        bmesh.ops.remove_doubles(bm, verts=edge, dist=0.003)
        bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges[:])     # faces the slide flattened
    kept = np.array([v[old] for v in bm.verts])
    inv = {int(o): n for n, o in enumerate(kept)}
    tb.SEAM[:] = [[inv[i] for i in lp if i in inv] for lp in tb.SEAM]     # the seam check's indices, renumbered
    bm.verts.layers.int.remove(old)
    bm.to_mesh(me)
    bm.free()
    me.update()
    ob["n_cuerpo"], ob["n_falda"] = int((kept < nf).sum()), int((kept < nk).sum())
    return len(drop)


DIP = dict(depth=0.06, x=0.07)               # sweetheart: the top line dips this much at the front centre


def vee_hw(z):
    """The plunge's half width (m) at height z (/ZK): straight sides (pow 1) into a round point of radius VEE_R (a
    sharp point left a sliver the piping rounded off: skin showed under it)."""
    H = (VEE["top"] - VEE["bottom"]) * tb.ZK
    k = VEE["w"] / H
    zc = VEE_R * math.sqrt(1 + k * k) / k                 # circle centre over the bottom, tangent to both sides
    h = (z - VEE["bottom"]) * tb.ZK
    if h >= zc / (1 + k * k):
        return k * h
    return math.sqrt(max(0.0, VEE_R ** 2 - (h - zc) ** 2)) if h > zc - VEE_R else 0.0


def bodice_cut(ob, neck="v"):
    """Strapless bodice (neck 'v': with the plunge; 'corazon': a sweetheart dip, no plunge) and the shoulders cut
    away to the detached sleeves."""
    nf = ob["n_cuerpo"]
    ax = pp.AXIS
    Z = tb.ZK
    vee = neck == "v"

    def top_line(c, t):
        line = TOP["back"] + (TOP["front"] - TOP["back"]) * (0.5 + 0.5 * math.cos(t))
        if neck == "corazon" and c.y < ax[1]:
            line -= DIP["depth"] * max(0.0, 1 - abs(c.x) / DIP["x"]) ** 1.5
        return line

    def drop(c, f):
        if f.verts[0].index >= nf:
            return False
        x, z = abs(c.x), c.z / Z
        t = math.atan2(c.x - ax[0], -(c.y - ax[1]))          # 0 at the front
        # the top line all round (no notch under the arm: the detached sleeves went to gloves, and the piping cut
        # the notch's corner through the bust's side, 69 vertices 9.8 mm inside at bust 100)
        if x < SHOULDER_X[1] and z > top_line(c, t):
            return True
        if x < SHOULDER_X[0] and vee and c.y < ax[1] and VEE["bottom"] < z:
            return x < vee_hw(z)
        return False

    def snap(c):
        x, z, sx = abs(c.x), c.z / Z, math.copysign(1.0, c.x)
        t = math.atan2(c.x - ax[0], -(c.y - ax[1]))
        moves = []
        if x < SHOULDER_X[1] + SNAP:
            moves.append((0.0, (top_line(c, t) - z) * Z))
            if vee and c.y < ax[1] and VEE["bottom"] < z < VEE["top"]:
                moves.append((sx * vee_hw(z) - c.x, 0.0))
        ok = [m for m in moves if abs(m[0]) < SNAP and abs(m[1]) < SNAP_Z]
        return min(ok, key=lambda m: math.hypot(*m)) if ok else None
    print("corpiño sin hombros (%s): %d caras fuera" % (neck, _cut(ob, drop, snap)))


# tube over the bodice's cut edges (face-ring trims came out zigzag on the dense bodice, book: tunic collar). sub:
# points per edge (a stretched face's long edge chorded through the breast); skin: m its inner side keeps off the skin
PIPING = dict(r=0.0035, sides=8, smooth=6, window=3, taubin=(0.6, -0.63), sub=3, skin=0.0016)


def _loops(ob):
    """Boundary loops of the fitted part (neckline, sleeve tops), each an ordered list of vertex indices."""
    nf = ob["n_cuerpo"]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    nb = {}
    for e in bm.edges:
        a, b = (v.index for v in e.verts)
        if e.is_boundary and a < nf and b < nf:
            nb.setdefault(a, []).append(b)
            nb.setdefault(b, []).append(a)
    bm.free()
    loops, seen = [], set()
    for s in nb:
        if s in seen:
            continue
        loop, prev, cur = [s], None, s
        seen.add(s)
        while True:
            nxt = [n for n in nb[cur] if n != prev and n not in seen]
            if not nxt:
                break
            prev, cur = cur, nxt[0]
            loop.append(cur)
            seen.add(cur)
        if len(loop) > 8:
            loops.append(loop)
    return loops


def _torso_tris(body):
    """The body's triangles without the arms' (their root reaches into the armpit and pushed cloth out in tabs)."""
    arm = {g.index for g in body.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    w = [sum(x.weight for x in v.groups if x.group in arm) for v in body.data.vertices]
    body.data.calc_loop_triangles()
    return [t.vertices[:] for t in body.data.loop_triangles if sum(w[i] for i in t.vertices) < 1.5]


def piping(ob, colour, body):
    loops = _loops(ob)
    me = ob.data
    me.calc_loop_triangles()
    Tg = np.array([t.vertices[:] for t in me.loop_triangles])
    r, sides = PIPING["r"], PIPING["sides"]

    nf = ob["n_cuerpo"]
    Tf = [t.tolist() for t in Tg if (t < nf).all()]      # the fitted part's triangles

    bkb = body.data.shape_keys.key_blocks
    Tb = _torso_tris(body)
    sub = PIPING["sub"]

    def geo(Q, key):
        V, F = [], []
        B = bkb[key] if key in bkb else bkb[0]
        skin = BVHTree.FromPolygons([tuple(v.co) for v in B.data], Tb)
        N = tb.vnormals(Q, Tg)      # this key's normals
        on = BVHTree.FromPolygons(Q.tolist(), Tf)
        for lp in loops:
            closed = np.linalg.norm(Q[lp[0]] - Q[lp[-1]]) < 0.02
            path = Q[lp].copy()
            out = N[lp]
            # the edge still wiggles a few mm over the faces. Taubin (shrink, then grow back): a plain mean pulled
            # the tube ~5 mm into the V's point, skin showed under it
            for f in PIPING["taubin"] * PIPING["smooth"]:
                w = PIPING["window"]
                pad = np.vstack([path[-w:], path, path[:w]]) if closed else np.vstack([path[:1].repeat(w, 0), path, path[-1:].repeat(w, 0)])
                d = f * (np.array([pad[k:k + 2 * w + 1].mean(0) for k in range(len(path))]) - path)
                # along the cloth only: a plain mean cut the chord across a big bust and sank the tube 2 cm in
                path = path + d - out * (d * out).sum(1)[:, None]
            n = len(path)
            i = np.arange(n * sub if closed else (n - 1) * sub + 1) / sub
            i0 = i.astype(int)
            i1 = (i0 + 1) % n if closed else np.minimum(i0 + 1, n - 1)
            f = (i - i0)[:, None]
            path, out = path[i0] * (1 - f) + path[i1] * f, out[i0] * (1 - f) + out[i1] * f
            # back onto the cloth it trims (its nearest surface point): the smoothing cut the top line's bend over the
            # bust's side at 100 as a chord, the tube 12.7 mm off the cloth and 9.4 mm inside the skin
            for k, p in enumerate(path):
                loc, nrm, _, _ = on.find_nearest(p)
                if loc is not None:
                    path[k] = np.array(loc)
                    out[k] = np.array(nrm) * (1.0 if np.dot(nrm, out[k]) >= 0 else -1.0)
            centre = path + out * r * 0.7
            # and out of this key's skin: where the held neckline fades the cloth's faces are stretched and cut into
            # the side of a big bust (9.6 mm at 70-100)
            for k, p in enumerate(centre):
                loc, nrm, _, _ = skin.find_nearest(p)
                if loc is not None and (p - np.array(loc)).dot(np.array(nrm)) < r + PIPING["skin"]:
                    centre[k] = np.array(loc) + np.array(nrm) * (r + PIPING["skin"])
            off = sum(len(v) for v in V)
            V.append(adornos._tube(centre, r, sides, out))
            F += adornos._tube_faces(len(centre), sides, closed, off)
        return np.vstack(V), F
    kb0 = ob.data.shape_keys.key_blocks[0]
    n = len(geo(np.array([v.co for v in kb0.data]), kb0.name)[0])
    adornos._child(ob, ob.name + "_vivo", geo, lambda V: adornos._weights_near(ob, V), np.zeros(n),
                   adornos.trim_mat(ob, colour), keyed=True)
    print("vivo: %d bordes" % len(loops))


def pull_edge(ob, body):
    """Near the new bodice edges the cloth goes from the bust bridge (convex hull: it spans the cleavage) back onto
    the skin + ease, on the basis and on every key (each with its own body)."""
    me = ob.data
    nf = ob["n_cuerpo"]
    kb = me.shape_keys.key_blocks
    bkb = body.data.shape_keys.key_blocks
    bme = body.data
    bme.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in bme.loop_triangles])
    P0 = np.array([v.co for v in bkb[0].data])
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    Q0 = np.array([v.co for v in kb[0].data])
    edge = np.array([v.index for v in bm.verts if v.is_boundary and v.index < nf and abs(v.co.x) < SHOULDER_X[0]
                     and v.co.z > 1.0 * tb.ZK])
    bm.free()
    t = adornos._tree(Q0[edge])
    d = np.array([t.find(q)[2] for q in Q0[:nf]])
    w = 1 - tb.smoothstep(0.0, PULL_R, d)
    w[np.abs(Q0[:nf, 0]) > SHOULDER_X[0]] = 0.0
    # not by the V's point: under a big bust the cloth there hangs from the bust (pulled onto the belly it stood 6 cm
    # behind the skirt top and went through the bust's underside)
    w *= tb.smoothstep(VEE["bottom"] + PULL_POINT[0], VEE["bottom"] + PULL_POINT[1], Q0[:nf, 2] / tb.ZK)
    ix = np.where(w > 1e-3)[0]
    ease = tb.ST["ease"]
    Tl = T.tolist()
    for k in kb:
        # onto the nearest skin of this key's body (bound to the basis skin, the big bust moved the triangle away
        # and the blend went through the breast: 19.6 mm at bust 100)
        B = np.array([v.co for v in bkb[k.name].data]) if k.name in bkb else P0
        bvh = BVHTree.FromPolygons(B.tolist(), Tl)
        Q = np.array([v.co for v in k.data])
        for i in ix:
            loc, nrm, _, _ = bvh.find_nearest(Q[i])
            if loc is not None:
                Q[i] += w[i] * (np.array(loc) + np.array(nrm) * ease - Q[i])
        k.data.foreach_set("co", Q.ravel())
    me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data]).ravel())
    print("borde del escote sobre la piel: %d vertices" % len(ix))


HOLD_R = 0.06     # m from the neckline edge over which the bust keys keep the basis outline (0.04: the top band
                  # crumpled at bust 100; 0.09 pinned the cup: skin through it and the V a U)
CARRY_SIDE = (0.03, 0.14)  # |x| over which the nipple's carry fades out: the top line slopes evenly to its end (over
                           # 0.07-0.12 it waved at bust 100)
HOLD_SIDE = (0.07, 0.12)  # |x| over which the hold fades out toward the sleeve cut (to 0.14:
                          # the top line's end, held to the basis, rose in a spike at the sleeve cut)
HOLD_FRONT = (40.0, 60.0)  # degrees round the torso from the front over which the hold fades out (55-75: the
                           # top line by the armpit held: 117 vertices 17 mm inside at bust 100)


def hold_neckline(ob, body):
    """Author 2026-11-26: «que el vestido siga igual aunque los pechos crezcan … cuanto más grande el busto menos
    tapa sin llegar a ser explícito». On every bust key the bodice edges (V and top line) keep their basis outline
    seen from the front (x, z), carried only by their side's nipple from the nipple's height up (the V's point stays),
    and sit on that key's skin there (a ray along y), fading back to the drape over HOLD_R: the cloth round the nipple
    keeps its size and a bigger bust shows more round it (the drape alone stretched the cloth with the skin)."""
    me = ob.data
    nf = ob["n_cuerpo"]
    kb = me.shape_keys.key_blocks
    bkb = body.data.shape_keys.key_blocks
    body.data.calc_loop_triangles()
    Tl = [t.vertices[:] for t in body.data.loop_triangles]
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    Q0 = np.array([v.co for v in kb[0].data])
    edge = np.array([v.index for v in bm.verts if v.is_boundary and v.index < nf and abs(v.co.x) < SHOULDER_X[0]
                     and v.co.z > 1.0 * tb.ZK])
    bm.free()
    t = adornos._tree(Q0[edge])
    d = np.array([t.find(q)[2] for q in Q0[:nf]])
    w = 1 - tb.smoothstep(0.0, HOLD_R, d)
    w *= 1 - tb.smoothstep(HOLD_SIDE[0], HOLD_SIDE[1], np.abs(Q0[:nf, 0]))
    w *= tb.smoothstep(VEE["bottom"] + PULL_POINT[0], VEE["bottom"] + PULL_POINT[1], Q0[:nf, 2] / tb.ZK)
    # the front only (the bust), by the angle round the torso: on the sides and back a ray along y grazes the skin
    # (45-240 vertices inside); by the normal it also left out the bust's top, which faces up (the top edge
    # stayed with the drape there: crumpled, skin slits)
    ang = np.degrees(np.abs(np.arctan2(Q0[:nf, 0] - pp.AXIS[0], -(Q0[:nf, 1] - pp.AXIS[1]))))
    w *= 1 - tb.smoothstep(HOLD_FRONT[0], HOLD_FRONT[1], ang)
    ix = np.where(w > 1e-3)[0]
    # the nipple vertex of each side: the one the body's own nipple key moves most
    B0 = np.array([v.co for v in bkb[0].data])
    dn = np.linalg.norm(np.array([v.co for v in bkb[pv.NIPPLE_KEYS[None]].data]) - B0, axis=1)
    nip = [int(np.argmax(np.where(B0[:, 0] * sx > 0, dn, -1.0))) for sx in (-1.0, 1.0)]
    sid = (Q0[:nf, 0] > 0).astype(int)
    a = tb.smoothstep(VEE["bottom"] + PULL_POINT[0], B0[nip, 2].mean() / tb.ZK, Q0[:nf, 2] / tb.ZK)
    a *= 1 - tb.smoothstep(CARRY_SIDE[0], CARRY_SIDE[1], np.abs(Q0[:nf, 0]))
    ease = tb.ST["ease"]
    miss, missed = 0, []
    for name in tb.CHAIN:
        if name not in kb or name not in bkb:
            continue
        B = np.array([v.co for v in bkb[name].data])
        dN = (B[nip] - B0[nip])[:, [0, 2]]
        pz = pv.NIPPLE_KEYS.get(name)
        if pz in bkb:
            # onto the skin with the nipple out in full, and this cloth's own nipple bump dropped (made for the cloth
            # the drape had there: the held cloth over the nipple went 3-5 mm under it at bust 100, nipples through)
            B = B + np.array([v.co for v in bkb[pz].data]) - B0
            if pz in kb:
                G0 = Q0
                Z = np.array([v.co for v in kb[pz].data])
                Z[:nf] -= (Z[:nf] - G0[:nf]) * w[:, None]
                kb[pz].data.foreach_set("co", Z.ravel())
        print("   %s: pezon se corre x %+.1f z %+.1f mm" % (name, dN[1, 0] * 1000, dN[1, 1] * 1000))
        bvh = BVHTree.FromPolygons(B.tolist(), Tl)
        Q = np.array([v.co for v in kb[name].data])
        for i in ix:
            # blend in x, z only, then onto the skin along y (a straight blend cut chords through the breast: 200
            # vertices 20 mm inside at bust 100); the drape's own y wins where it stands further out
            s = -1.0
            x, z = Q[i, [0, 2]] + w[i] * (Q0[i, [0, 2]] + a[i] * dN[sid[i]] - Q[i, [0, 2]])
            loc, nrm, _, _ = bvh.ray_cast((x, s * 0.5, z), (0.0, -s, 0.0))
            if loc is None:
                miss += 1
                missed.append((x, z, w[i]))
                continue
            H = np.array(loc + nrm * ease)
            y = Q[i, 1] + w[i] * (H[1] - Q[i, 1])
            P = H if s * y < s * H[1] else np.array((x, y, z))     # behind the skin + ease: onto it along its normal
            # and out of the nearest skin in any direction: by the bust's side the hold pulls x back to the basis
            # while the breast grew out (the y test missed it: 69 vertices 9.8 mm inside at bust 100)
            loc, nrm, _, _ = bvh.find_nearest(P)
            if loc is not None and (P - np.array(loc)).dot(np.array(nrm)) < ease:
                P = np.array(loc + nrm * ease)
            Q[i] = P
        kb[name].data.foreach_set("co", Q.ravel())
    print("escote fijo en las claves de busto: %d vertices, %d rayos sin piel" % (len(ix), miss))
    if missed:
        M = np.array(missed)
        print("   sin piel: x %.3f..%.3f z %.3f..%.3f w max %.2f" % (M[:, 0].min(), M[:, 0].max(), M[:, 1].min(),
                                                                  M[:, 1].max(), M[:, 2].max()))


# m; the zone round the held neckline. spread, share: the push fades over the neighbours (alone it made tabs)
# fold: the hold also doubles faces back by the bust's sides (dark tabs under the ribbon): over that angle their
# vertices and one ring are relaxed (the edge along itself) before the push, the last `settle` turns push only
CHORD = dict(gap=0.0008, x=0.19, z=(1.12, 1.36), deep=0.03, iters=10, settle=3, spread=4, share=0.75, fold=70.0,
             relax=4)
CHORD_AT = ((1 / 3, 1 / 3, 1 / 3), (0.5, 0.5, 0.0), (0.5, 0.0, 0.5), (0.0, 0.5, 0.5), (2 / 3, 1 / 6, 1 / 6),
            (1 / 6, 2 / 3, 1 / 6), (1 / 6, 1 / 6, 2 / 3))


def _unfold(Q, T, pair, nbr, rim):
    """Relaxes the vertices of faces folded back on a neighbour (and one ring round them); rim vertices only along
    the rim."""
    N = np.cross(Q[T[:, 1]] - Q[T[:, 0]], Q[T[:, 2]] - Q[T[:, 0]])
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
    bad = (N[pair[:, 0]] * N[pair[:, 1]]).sum(1) < math.cos(math.radians(CHORD["fold"]))
    sel = {int(v) for v in T[pair[bad].ravel()].ravel()}
    sel |= {w for v in sel for w in nbr[v]}
    for _ in range(CHORD["relax"]):
        new = {v: Q[[w for w in nbr[v] if v not in rim or w in rim[v]]].mean(0)
               for v in sel if v not in rim or len(rim[v]) == 2}
        for v, x in new.items():
            Q[v] = x
    return int(bad.sum())


def faces_out(ob, body):
    """The held neckline leaves stretched faces by the side of a big bust: their corners are out of the skin but they
    chord into it (a white notch under the ribbon). On the basis and each bust key, a face with a point behind that
    key's skin pushes its corners out."""
    me = ob.data
    nf = ob["n_cuerpo"]
    kb = me.shape_keys.key_blocks
    bkb = body.data.shape_keys.key_blocks
    Tb = _torso_tris(body)
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    T = T[(T < nf).all(1)]
    C = np.array([v.co for v in kb[0].data])[T].mean(1)
    T = T[(np.abs(C[:, 0]) < CHORD["x"]) & (C[:, 2] > CHORD["z"][0] * tb.ZK) & (C[:, 2] < CHORD["z"][1] * tb.ZK)]
    A = np.array(CHORD_AT)
    E = np.array([e.vertices[:] for e in me.edges])
    E = E[(E < nf).all(1)]
    E = np.vstack([E, E[:, ::-1]])
    nbr, use = {}, {}
    for a, b in E:
        nbr.setdefault(int(a), []).append(int(b))
    for f in me.polygons:
        for key in f.edge_keys:
            use[key] = use.get(key, 0) + 1
    rim = {}
    for (a, b), c in use.items():
        if c == 1:
            rim.setdefault(a, set()).add(b)
            rim.setdefault(b, set()).add(a)
    sides = {}
    for i, t in enumerate(T):
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
            sides.setdefault((min(a, b), max(a, b)), []).append(i)
    pair = np.array([f for f in sides.values() if len(f) == 2])
    for name in [kb[0].name] + [n for n in tb.CHAIN if n in kb]:
        B = bkb[name] if name in bkb else bkb[0]
        skin = BVHTree.FromPolygons([tuple(v.co) for v in B.data], Tb)
        Q = np.array([v.co for v in kb[name].data])
        Q0 = Q.copy()
        worst = []
        folded = []
        for it in range(CHORD["iters"]):
            if it < CHORD["iters"] - CHORD["settle"] and name != kb[0].name:
                folded.append(_unfold(Q, T, pair, nbr, rim))
            D = np.zeros_like(Q)
            size = np.zeros(len(Q))
            deep = 0.0
            for tri in T:
                for w, p in zip(A, A @ Q[tri]):
                    loc, nrm, _, _ = skin.find_nearest(p, CHORD["deep"])
                    if loc is None:
                        continue
                    d = (p - np.array(loc)).dot(np.array(nrm))
                    if d < 0:
                        deep = max(deep, -d)
                    need = CHORD["gap"] - d
                    for v, wv in zip(tri, w):
                        if wv > 0 and need > size[v]:
                            size[v], D[v] = need, need * np.array(nrm)
            worst.append(deep)
            for _ in range(CHORD["spread"]):
                near = D[E[:, 1]] * CHORD["share"]
                far = np.linalg.norm(near, axis=1)
                for k in np.argsort(far):           # the largest neighbour wins
                    a = E[k, 0]
                    if far[k] > size[a]:
                        size[a], D[a] = far[k], near[k]
            Q += D
        kb[name].data.foreach_set("co", Q.ravel())
        if name == kb[0].name:
            for k in kb[1:]:      # the creator and nipple keys are offsets from the basis: they move with it
                if k.name not in tb.CHAIN:
                    X = np.array([v.co for v in k.data]) + Q - Q0
                    k.data.foreach_set("co", X.ravel())
        print("   caras dentro de la piel %s: %.1f mm antes, %.1f en la ultima vuelta; pliegues %s" % (
            name, worst[0] * 1000, worst[-1] * 1000, folded))
    me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data]).ravel())


def body_piece(ob, body):
    """High-cut body under the open skirt: the body's own skin faces from under the bodice down, cut high at the
    legs in front and over the buttocks at the back, BODY['off'] out; every key from the same body key (one
    topology: exact), weights from the skin. Joined into the dress."""
    Z = tb.ZK
    me_b = body.data
    bkb = me_b.shape_keys.key_blocks
    P0 = np.array([v.co for v in bkb[0].data])
    kb = ob.data.shape_keys.key_blocks
    Q0 = np.array([v.co for v in kb[0].data])
    nf = ob["n_cuerpo"]
    top = (FRONT_OPEN + BODY["top"]) * Z        # tucked under the bodice (higher, it showed through the V's point)
    crotch = 0.86 * Z
    skin = {i for i, m in enumerate(me_b.materials) if m and m.name.endswith("SKIN") and "Face" not in m.name}
    ay = pp.AXIS[1]

    def line(c):
        x = abs(c[0])
        if c[1] < ay:       # front: high cut, from the crotch up to the hip bone
            return crotch + (BODY["front_hi"] * Z - crotch) * min(1.0, x / BODY["front_x"]) ** 1.6
        return BODY["back_lo"] * Z + (crotch - BODY["back_lo"] * Z) * min(1.0, x / BODY["back_x"]) ** 2

    def keep(c):
        return c[2] < top and abs(c[0]) < 0.20 and c[2] > line(c)
    polys = [p for p in me_b.polygons if p.material_index in skin and keep(P0[list(p.vertices)].mean(0))]
    vi = sorted({i for p in polys for i in p.vertices})
    remap = {v: k for k, v in enumerate(vi)}
    F = [[remap[i] for i in p.vertices] for p in polys]
    names = [k.name for k in kb]
    Ps = {n: (np.array([v.co for v in bkb[n].data]) if n in bkb else P0)[vi] for n in names}
    # weld VRoid's UV-seam splits first (else every key opens a crack)
    me = bpy.data.meshes.new(ob.name + "_body")
    me.from_pydata(Ps[names[0]].tolist(), [], F)
    c = bpy.data.objects.new(ob.name + "_body", me)
    bpy.context.scene.collection.objects.link(c)
    c.shape_key_add(name=names[0], from_mix=False)
    for n in names[1:]:
        s = c.shape_key_add(name=n, from_mix=False)
        s.data.foreach_set("co", Ps[n].ravel())
    bm = bmesh.new()
    bm.from_mesh(me)
    before = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)     # the skin's winding stays (recalc flipped it in)
    keys = list(bm.verts.layers.shape.values())
    for v in bm.verts:      # leg openings: onto their line (by whole faces the edge came out in steps)
        dz = line(v.co) - v.co.z
        if v.is_boundary and v.co.z < top - 0.01 and abs(v.co.x) < 0.19 and abs(dz) < BODY["snap"]:
            for co in [v.co] + [v[k] for k in keys]:
                co.z += dz
    bm.to_mesh(me)
    bm.free()
    me.update()
    me.calc_loop_triangles()
    Tc = np.array([t.vertices[:] for t in me.loop_triangles])
    for k in me.shape_keys.key_blocks:
        X = np.array([v.co for v in k.data])
        X += tb.vnormals(X, Tc) * BODY["off"]
        k.data.foreach_set("co", X.ravel())
    me.vertices.foreach_set("co", np.array([v.co for v in me.shape_keys.key_blocks[0].data]).ravel())
    print("body de corte alto: %d caras, %d vertices (%d soldados)" % (len(F), len(me.vertices), before - len(me.vertices)))
    # weights: the skin's (max 4 bones)
    gi = {vg.name: vg.index for vg in body.vertex_groups}
    for vg in ob.vertex_groups:
        c.vertex_groups.new(name=vg.name)
    # weights of the skin vertex nearest each point (the leg openings slid up to 3.5 cm: with the weights of where
    # they came from, 3 points went 7 mm into the thigh walking)
    near = adornos._tree(P0)
    X0 = np.array([v.co for v in me.shape_keys.key_blocks[0].data]) - tb.vnormals(
        np.array([v.co for v in me.shape_keys.key_blocks[0].data]), Tc) * BODY["off"]
    for j, x in enumerate(X0):
        ws = sorted(((w_.weight, body.vertex_groups[w_.group].name) for w_ in me_b.vertices[near.find(x)[1]].groups),
                    reverse=True)
        ws = [(w_, n) for w_, n in ws[:tb.MAX_BONES] if n in c.vertex_groups and w_ > 1e-3]
        tot = sum(w_ for w_, _ in ws) or 1.0
        for w_, n in ws:
            c.vertex_groups[n].add([j], w_ / tot, "REPLACE")
    del gi
    ca = me.color_attributes.new(tb.at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    for d in ca.data:
        d.color = (0.0, 0.0, 0.0, 1.0)
    me.materials.append(adornos.trim_mat(ob, BODY_COLOUR, "body"))
    for p in me.polygons:
        p.use_smooth = True
    pp.world_uv(c)
    me.uv_layers[0].name = ob.data.uv_layers[0].name
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (ob, c))
    bpy.context.view_layer.objects.active = ob
    with bpy.context.temp_override(active_object=ob, object=ob, selected_objects=[ob, c],
                                   selected_editable_objects=[ob, c]):
        bpy.ops.object.join()


# ------------------------------------------------------------------ Rare: rune hem, lace cuffs, bow, chained book

def _rings(ob, start, n):
    """Vertex -> edges from the `start` vertices (flood over the mesh), up to n; and the bmesh-free face list."""
    me = ob.data
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        nb[a].append(b)
        nb[b].append(a)
    dist = {int(v): 0 for v in start}
    front = set(dist)
    for r in range(1, n + 1):
        front = {w for v in front for w in nb[v]} - dist.keys()
        dist.update((v, r) for v in front)
    return dist


def _band_faces(ob, dist, r0, r1, mat, uv_of):
    """Faces whose corners all lie r0..r1 rings from the edge take `mat` and the UVs uv_of(vertex, ring)."""
    me = ob.data
    if mat.name not in me.materials:
        me.materials.append(mat)
    k = list(me.materials).index(mat)
    lay = me.uv_layers[0]
    n = 0
    for p in me.polygons:
        rs = [dist.get(v, 99) for v in p.vertices]
        if max(rs) <= r1 and min(rs) >= r0 and max(rs) > min(rs):
            p.material_index = k
            uvs = [uv_of(v, dist[v]) for v in p.vertices]
            us = [u for u, _ in uvs]
            per = uv_of.period
            if per and max(us) - min(us) > per / 2:      # the band's seam (u wraps round)
                uvs = [(u + per if u < per / 2 else u, w) for u, w in uvs]
            for li, (u, w) in zip(p.loop_indices, uvs):
                lay.data[li].uv = (u, w)
            n += 1
    return n


RUNE_HEM = dict(r0=1, r1=4)      # face rings from the hem (skirt rows ~2 cm: a band of ~6 cm over a gold edge)


def rune_hem(ob, ground, thread):
    """Wide rune band over the hem (ideas kept for Rare): faces of the skirt rows over the hem edge (horizontal
    boundary edges only: the open front's edges stay plain), rune material with its own UVs (u one band height
    around, v across). Same mesh, so it moves with the Cloth."""
    me = ob.data
    nf, nk = ob["n_cuerpo"], ob["n_falda"]
    P = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    bm = bmesh.new()
    bm.from_mesh(me)
    hem = set()
    for e in bm.edges:
        a, b = e.verts
        if e.is_boundary and nf <= a.index < nk and nf <= b.index < nk:
            d = b.co - a.co
            # the hem, pointed or not (slope < 0.85), not the open front's or the slits' near-vertical edges
            if abs(d.z) < 0.85 * d.length and min(a.co.z, b.co.z) < P[nf:nk, 2].min() + 0.13:
                hem |= {a.index, b.index}
    bm.free()
    dist = {v: r for v, r in _rings(ob, hem, RUNE_HEM["r1"]).items() if nf <= v < nk}
    ax = np.array(pp.AXIS)
    t = np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1]))
    rad = np.linalg.norm(P[:, :2] - ax, axis=1)
    h = (RUNE_HEM["r1"] - RUNE_HEM["r0"]) * tb.ST["skirt_dz"]
    rmean = float(np.mean(rad[list(hem)]))

    def uv_of(v, r):
        return ((t[v] + math.pi) * rmean / h, (r - RUNE_HEM["r0"]) / (RUNE_HEM["r1"] - RUNE_HEM["r0"]))
    uv_of.period = 2 * math.pi * rmean / h
    n = _band_faces(ob, dist, RUNE_HEM["r0"], RUNE_HEM["r1"], adornos.rune_mat(ob, ground, thread), uv_of)
    print("ruedo de runas: %d caras" % n)


LACE = dict(rows=3, px=(512, 128), scallops=6, net=14, flower=0.30)   # cuff rows of lace; image; per band height


def lace_image(name, thread):
    """Lace on a transparent ground: a diamond net, a row of rings (flowers) and scallops along the edge (v 0)."""
    W, H = LACE["px"]
    v, u = np.mgrid[0:H, 0:W] / np.array([H, W])[:, None, None]
    uu = u * 4.0                 # the image spans 4 band heights along u
    a = np.zeros((H, W))
    k = LACE["net"]
    for s in (1, -1):            # diamond net
        a = np.maximum(a, (np.abs(((uu * k / 4 + s * v * k / 4 * 4) % 1.0) - 0.5) > 0.44) * 0.9)
    cu, cv = (uu % 1.0) - 0.5, v - 0.55
    rr = np.hypot(cu, cv * 1.0)
    a = np.maximum(a, ((rr > LACE["flower"] - 0.04) & (rr < LACE["flower"])) * 1.0)
    a = np.maximum(a, (rr < 0.07) * 1.0)
    a[v > 0.93] = 1.0            # band along the top, sewn to the cuff
    sc = 0.16 * np.abs(np.sin(math.pi * uu * LACE["scallops"] / 4))
    a[v < sc] = 0.0              # scalloped edge
    a[(v >= sc) & (v < sc + 0.05)] = 1.0
    img = np.zeros((H, W, 4), np.float32)
    img[..., :3] = thread
    img[..., 3] = a
    path = os.path.join(pp.MAPS, name + ".png")
    im = bpy.data.images.new(name, W, H, alpha=True)
    im.pixels.foreach_set(img[::-1].ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()
    return path


def lace_mat(ob, thread):
    name = ob.data.materials[0].name + "_encaje"
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(lace_image(name, [adornos.comun.srgb_to_linear(c) for c in thread]))
    t.image.alpha_mode = "CHANNEL_PACKED"
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (0.25, 1.0, 1.0)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(tc.outputs["UV"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(t.outputs["Alpha"], bsdf.inputs["Alpha"])
    bsdf.inputs["Roughness"].default_value = 0.6
    for attr, val in (("blend_method", "CLIP"), ("surface_render_method", "DITHERED")):
        try:
            setattr(m, attr, val)
        except (AttributeError, TypeError):
            pass
    return m


def lace_cuffs(ob, thread, trim_colour):
    """Bell cuffs: the last LACE['rows'] rows are lace (alpha cut-out: Unity needs alpha clip on this slot) under a
    gold band one row high."""
    me = ob.data
    nk = ob["n_falda"]
    P = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    bnd = set()
    bm = bmesh.new()
    bm.from_mesh(me)
    for v in bm.verts:
        if v.is_boundary and v.index >= nk and abs(v.co.x) > np.abs(P[nk:, 0]).max() - 0.10:
            bnd.add(v.index)
    bm.free()
    if not bnd:
        return
    dist = {v: r for v, r in _rings(ob, bnd, LACE["rows"] + 1).items() if v >= nk}
    cuff = np.array(sorted(bnd))
    sides = {s: cuff[np.sign(P[cuff, 0]) == s] for s in (-1, 1)}
    cen = {s: P[ix].mean(0) for s, ix in sides.items() if len(ix)}
    h = LACE["rows"] * 0.30 / 16

    def ang(v):
        c = cen[1 if P[v, 0] > 0 else -1]
        return math.atan2(P[v, 2] - c[2], P[v, 1] - c[1])
    rad = float(np.mean([np.linalg.norm(P[v, 1:] - cen[1 if P[v, 0] > 0 else -1][1:]) for v in cuff]))

    def uv_of(v, r):
        return ((ang(v) + math.pi) * rad / h, r / LACE["rows"])
    uv_of.period = 2 * math.pi * rad / h
    n = _band_faces(ob, dist, 0, LACE["rows"], lace_mat(ob, thread), uv_of)
    uv_of2 = lambda v, r: (0.0, 0.0)  # noqa: E731
    uv_of2.period = 0
    m = _band_faces(ob, dist, LACE["rows"], LACE["rows"] + 1, adornos.trim_mat(ob, trim_colour), uv_of2)
    print("puños de encaje: %d caras (+%d de ribete)" % (n, m))


BOW = dict(z=1.075, loop=(0.11, 0.022), pleat=0.0075, w=(0.03, 0.075), tail=0.32, tail_w=0.045, spread=(0.24, 0.20), n=24)


def bow_geometry(Q):
    """A big ribbon bow at the back of the waist: two loops (a ribbon out along x on the outside, round the tip and
    back close to the body, wider in the middle) and a knot, and two tails down over the skirt (on its hull) cut in a
    V. Returns V, F and the share down the tails (0 bow, 0..1 tails)."""
    ax = np.array(pp.AXIS)
    z0 = WAIST_Z[0] * tb.ZK
    ts = np.linspace(-math.pi, math.pi, 120, endpoint=False)
    rb = np.interp(math.pi, ts, adornos._section(Q, z0, ts), period=2 * math.pi)
    back = np.array([ax[0], ax[1] + rb + 0.006, z0])         # the knot, on the back of the corset
    V, F, part = [], [], []
    n = BOW["n"]
    lx, ly = BOW["loop"]
    cols = (-1.0, -0.5, 0.0, 0.5, 1.0)
    m = len(cols)
    for s in (-1, 1):
        off = len(V)
        for i in range(n + 1):
            a = 2 * math.pi * i / n                    # 0: knot, outside layer out, round the tip, inside back
            x = s * lx * 0.5 * (1 - math.cos(a))
            y = 0.004 + ly * 0.5 * (1 + math.cos(a / 2))      # outer layer out, inner layer by the body
            f = math.sin(a / 2)
            w = BOW["w"][0] + (BOW["w"][1] - BOW["w"][0]) * f ** 0.8 * (1 - 0.3 * f ** 8)
            for e in cols:
                pleat = BOW["pleat"] * math.cos(1.5 * math.pi * e) * math.sin(a / 2) ** 0.5
                tip = s * 0.018 * e * e * f ** 6                 # the corners pulled in: a round tip
                V.append(back + np.array([x - tip, y + pleat, e * w / 2 - 0.004 * f]))
                part.append(0.0)
        F += [(off + m * i + j, off + m * i + j + 1, off + m * (i + 1) + j + 1, off + m * (i + 1) + j)
              for i in range(n) for j in range(m - 1)]
    off = len(V)                                       # knot: a short band round the middle
    for i in range(9):
        a = 2 * math.pi * i / 8
        for e in (-1, 1):
            V.append(back + np.array([0.017 * math.sin(a), 0.022 + 0.016 * math.cos(a), e * BOW["w"][0] * 0.62]))
            part.append(0.0)
    F += [(off + 2 * i, off + 2 * i + 2, off + 2 * i + 3, off + 2 * i + 1) for i in range(8)]
    rows = 16
    for s in (-1, 1):                                  # tails over the skirt's back
        off = len(V)
        for j in range(rows + 1):
            f = j / rows
            z = z0 - 0.01 - f * BOW["tail"] * tb.ZK
            tc = math.pi - s * (BOW["spread"][0] + BOW["spread"][1] * f)     # rad off the back centre, apart
            R = adornos._section(Q, z, ts)
            for e in cols:
                tw = tc + e * BOW["tail_w"] / 2 / max(np.interp(tc, ts, R, period=2 * math.pi), 0.05)
                # the V cut over the last 4 rows (on one row the quad folded over: a white triangle at the tip)
                cut = 0.035 * (1 - e * s) / 2 * max(0.0, (j - rows + 4) / 4)
                r = np.interp(tw, ts, R, period=2 * math.pi) + 0.006 + \
                    BOW["pleat"] * (1 + math.cos(1.5 * math.pi * e)) * min(1.0, 3 * f)
                V.append((ax[0] + r * math.sin(tw), ax[1] - r * math.cos(tw), z + cut))
                part.append(f)
        F += [(off + m * j + i, off + m * j + i + 1, off + m * (j + 1) + i + 1, off + m * (j + 1) + i)
              for j in range(rows) for i in range(m - 1)]
    V = np.array(V)
    # the loops bend round the back (straight out along x their tips floated off the waist in profile)
    R = adornos._section(Q, z0, ts)
    X, Y = ax[0] + R * np.sin(ts), ax[1] - R * np.cos(ts)
    half = np.where(Y > ax[1])[0]
    half = half[np.argsort(X[half])]
    k = 2 * m * (n + 1) + 18                # loops and knot; the tails already lie on the skirt
    V[:k, 1] += np.interp(V[:k, 0], X[half], Y[half]) - np.interp(ax[0], X[half], Y[half])
    return V, F, np.array(part)


def bow(ob, colour):
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    part = bow_geometry(P)[2]
    adornos._child(ob, ob.name + "_lazo", lambda Q: bow_geometry(Q)[:2],
                   lambda V: adornos._weights_near(ob, V, share=1 - tb.smoothstep(0.0, 0.4, part)),
                   tb.smoothstep(0.05, 1.0, part), adornos.trim_mat(ob, colour, "lazo"))


BOOK = dict(t=1.92, size=(0.10, 0.13, 0.03), out=0.012, chain=7, link=0.011)   # at her left hip


def book_geometry(Q):
    """A small grimoire hanging at the left hip on a short chain from the corset: cover box (leather), a page
    block (cream) inset on three sides, chain links (small rings, alternate planes). Rigid on Hips."""
    ax = np.array(pp.AXIS)
    ts = np.linspace(-math.pi, math.pi, 120, endpoint=False)
    zc = WAIST_Z[1] * tb.ZK + 0.005               # the hook, under the waist piece
    z = zc - BOOK["chain"] * BOOK["link"] * 0.75 - BOOK["size"][1] / 2
    t = BOOK["t"]
    r = np.interp(t, ts, adornos._section(Q, z, ts), period=2 * math.pi) + BOOK["out"] + BOOK["size"][2] / 2
    c = np.array([ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), z])
    nrm = np.array([math.sin(t), -math.cos(t), 0.0])
    side = np.cross([0, 0, 1.0], nrm)
    w, h, d = BOOK["size"]
    V, F = [], []

    def box(cen, hw, hh, hd):
        o = len(V)
        for k in range(8):
            V.append(cen + side * hw * (1 if k & 1 else -1) + np.array([0, 0, hh * (1 if k & 2 else -1)])
                     + nrm * hd * (1 if k & 4 else -1))
        F.extend([(o, o + 1, o + 3, o + 2), (o + 4, o + 6, o + 7, o + 5), (o, o + 4, o + 5, o + 1),
                  (o + 2, o + 3, o + 7, o + 6), (o, o + 2, o + 6, o + 4), (o + 1, o + 5, o + 7, o + 3)])
        return o
    b = 0.0025                                         # board thickness
    for e in (-1, 1):                                  # boards (the two covers)
        box(c + nrm * e * (d / 2 - b / 2), w / 2, h / 2, b / 2)
    box(c - side * (w / 2 - b / 2), b / 2, h / 2, d / 2)       # spine
    n_cover = len(V)
    box(c + side * 0.002, w / 2 - 0.004, h / 2 - 0.004, d / 2 - b)     # page block, inset on three sides
    n_pages = len(V)
    top = c + np.array([0, 0, h / 2]) - side * (w / 2 - 0.012)
    rc = np.interp(t, ts, adornos._section(Q, zc, ts), period=2 * math.pi) + 0.008
    hook = np.array([ax[0] + rc * math.sin(t), ax[1] - rc * math.cos(t), zc])
    for i in range(BOOK["chain"]):
        p = hook + (top - hook) * (i + 0.5) / BOOK["chain"]
        ring = [p + BOOK["link"] / 2 * (math.cos(a) * np.array([0, 0, 1.0]) * 1.3
                                        + math.sin(a) * (side if i % 2 else nrm)) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
        V.extend(adornos._tube(np.array(ring), 0.0015, 5, np.array(ring) - p))
        F.extend(adornos._tube_faces(8, 5, True, len(V) - 40))
    n_chain = len(V)
    front = c + nrm * (d / 2 + 0.0008)
    for sx, sz in itertools.product((-1, 1), (-1, 1)):                 # metal corners
        box(front + side * sx * (w / 2 - 0.008) + np.array([0, 0, sz * (h / 2 - 0.008)]), 0.008, 0.008, 0.0012)
    o = len(V)                                                         # emblem: a raised diamond on the cover
    V.extend([front + side * x + np.array([0, 0, z_]) + nrm * y for x, z_, y in
              ((0, 0.030, 0.001), (0.019, 0, 0.001), (0, -0.030, 0.001), (-0.019, 0, 0.001), (0, 0, 0.006))])
    F.extend([(o + i, o + (i + 1) % 4, o + 4) for i in range(4)])
    box(c + side * (w / 2 + 0.0015) + nrm * 0.0, 0.0022, 0.009, d / 2 + 0.003)      # clasp on the fore-edge
    n_metal = len(V)
    for sz in (-1, 1):                                                 # leather bands across the cover
        box(front + np.array([0, 0, sz * h * 0.30]), w / 2 + 0.001, 0.005, 0.0016)
    return np.array(V), F, n_cover, n_pages, n_chain, n_metal


def book(ob, metal=adornos.GOLD):
    P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
    V, F, n_cover, n_pages, n_chain, n_metal = book_geometry(P)
    hips = lambda V_: adornos._weights_near(ob, V_, share=np.ones(len(V_)))  # noqa: E731
    adornos._child(ob, ob.name + "_libro", lambda Q: book_geometry(Q)[:2], hips, np.zeros(len(V)),
                   adornos.leather_mat())
    # pages and chain: their own slots (cream paper, steel)
    me = ob.data
    for mat, lo, hi in ((pp.pbr_mat(me.materials[0].name + "_paginas", dict(adornos.at.DECOR_BORDE, col=(0.85, 0.80, 0.66),
                                                                            emit=0.0, **adornos.TRIM_FABRIC)), n_cover, n_pages),
                        (pp.soft_mat("acero"), n_pages, n_chain),
                        (adornos.metal_mat(ob, metal, "libro_metal"), n_chain, n_metal)):
        if mat.name not in me.materials:
            me.materials.append(mat)
        k = list(me.materials).index(mat)
        base = len(me.vertices) - len(V)
        for p in me.polygons:
            if all(base + lo <= v < base + hi for v in p.vertices):
                p.material_index = k


# bow height, hook height per waist style (adornos.WAISTS)
WAIST = dict(corse=(1.055, 1.035), broches=(1.0525, 1.03), hebilla=(0.95, 0.931), doble=(0.955, 0.925),
             anudada=(0.975, 0.94), cadena=(0.99, 0.975), sin=(1.055, 1.035))
WAIST_Z = list(WAIST["corse"])
KEYHOLE_R = dict(z=(1.17, 1.34), w=0.05)      # 'alto': high collar with a window over the cleavage
SLITS_R = 0.88                                # 'tajos': to the hip
SLIT_T = 0.9                                  # rad off the front (at the sides, pi/2, no leg showed from the front)
HEM_POINTS = (14, 0.06)                       # 'puntas': points round the hem, m deep (ref femenina_61)
NECKS = ("v", "corazon", "alto")
SLEEVES_R = ("manga", "sin")                  # manga: the bell sleeve, only with the high collar (detached ones go to gloves)
SKIRTS = ("abierta", "tajos")
HEMS = ("liso", "puntas")
WAISTS = adornos.WAISTS + ("sin",)
CENIDO_BAND = 2.5      # tela_base cenido with a band: the cloth reaches the body before the band (1.2, the tucked school
                       # shirt's, left it 5 cm out at bust 100 and the band read as riding up); 'sin' keeps the tunic's 0.3
BASE_COMBO = ("v", "sin", "abierta", "liso", "corse", True, True)
# Rare colours (sheet only; the tailor picks them): deep robes, gold or silver thread, a strong bow
ROBES_R = [(0.16, 0.10, 0.26), (0.06, 0.06, 0.09), (0.30, 0.05, 0.09), (0.05, 0.14, 0.22), (0.08, 0.18, 0.14),
           (0.85, 0.83, 0.80)]
THREADS_R = [(0.80, 0.66, 0.36), (0.78, 0.80, 0.84)]
BOWS_R = [(0.30, 0.06, 0.10), (0.05, 0.05, 0.07), (0.85, 0.83, 0.80), (0.12, 0.22, 0.40)]
LACES_R = [(0.92, 0.90, 0.86), (0.06, 0.06, 0.08)]


def _combos():
    """Every Rare dress, colour aside: neckline, sleeves, skirt, hem, waist, bow, book."""
    # 'sin' (no band: the dress hangs free from the bust, author 2026-11-27) has no bow or book: both hang from the band
    return [c for c in itertools.product(NECKS, SLEEVES_R, SKIRTS, HEMS, WAISTS, (True, False), (True, False))
            if (c[4] != "sin" or not (c[5] or c[6]))
            # strapless: no detached sleeves (author 2026-11-27: apart from the dress they read as gloves, a garment of
            # their own); sleeves only sewn to the high collar
            and (c[0] == "alto" or c[1] == "sin")]


def _order():
    if not hasattr(_order, "o"):
        allc = _combos()
        assert len(set(allc)) == len(allc) and BASE_COMBO in allc
        random.Random(20261126).shuffle(allc)
        allc.remove(BASE_COMBO)
        _order.o = [BASE_COMBO] + allc
    return _order.o


def seeds(male=False):
    return len(_order())


def variant(seed):
    o = _order()
    seed %= len(o)
    neck, sleeve, skirt, hem, waist, has_bow, has_book = o[seed]
    rc = random.Random(seed)
    if seed == 0:       # the base keeps the approved purple, gold and wine
        rc.choice = lambda seq: seq[0]
    robe = rc.choice(ROBES_R)
    st = dict(BASE_R, colour=robe)
    if skirt == "abierta":
        st.update(front_open=FRONT_OPEN, front_gap=FRONT_GAP)
    else:
        st.update(slit_z=SLITS_R, slit_t=SLIT_T)
    if hem == "puntas":
        st["hem_points"] = HEM_POINTS
    if neck == "alto":
        st["keyhole"] = KEYHOLE_R
    if waist != "sin":      # a band takes the dress in under the bust (author 2026-11-27, every dress); without it hangs
        st["cenido"] = CENIDO_BAND
    tm._sleeves(st, "campana" if sleeve == "manga" else "sin")
    deco = dict(neck=neck, sleeve=sleeve, skirt=skirt, hem=hem, waist=waist, bow=has_bow, book=has_book,
                trim_colour=rc.choice(THREADS_R), sash_colour=rc.choice([b for b in BOWS_R if b != robe]),
                rune_ground=tuple(0.6 * c for c in robe), lace=rc.choice(LACES_R))
    return st, deco


def decorate(deco, seed=0):
    def post(body, rig, ob):
        adornos.wrinkle(ob.data.materials[0])
        if deco["neck"] != "alto":
            bodice_cut(ob, deco["neck"])
        pull_edge(ob, body)
        if deco["neck"] != "alto":
            hold_neckline(ob, body)
            faces_out(ob, body)
        adornos.thread_mat(ob, deco["trim_colour"])       # metal thread trims (as linen they read flat)
        adornos.trim(ob, ("ruedo",), deco["trim_colour"])
        rune_hem(ob, deco["rune_ground"], deco["trim_colour"])
        if deco["sleeve"] == "manga":
            lace_cuffs(ob, deco["lace"], deco["trim_colour"])
        piping(ob, deco["trim_colour"], body)
        WAIST_Z[:] = WAIST[deco["waist"]]
        if deco["waist"] != "sin":
            adornos.waist(ob, deco["waist"], deco["sash_colour"], deco["trim_colour"], metal=deco["trim_colour"])
        if deco["bow"]:
            bow(ob, deco["sash_colour"])
        if deco["book"]:
            book(ob, deco["trim_colour"])
        body_piece(ob, body)
        adornos.fill_uvs(ob)          # the joined pieces had no UVs: their 2K maps read flat
        ob["semilla"], ob["variantes"] = seed % seeds(), seeds()
        ob["colores"] = ",".join(m.name for m in ob.data.materials)
        ob["rareza"] = "Raro"
        ob["familia"] = "vestido"
    return post


def setup(seed, male=False):
    st, deco = variant(seed)
    tb.NAME = "vestido_maga_f" + ("_v%d" % seed if seed else "")
    tb.SHEET = os.path.join(tb.pg.GAL, tb.NAME + ".png")
    tb.TILES = os.path.join(tb.ap.OUT, "_tiles_" + tb.NAME)
    tb.FRAME = (0.86 * tb.ZK, 1.78 * tb.ZK)
    tb.RARITY = "Raro"
    tb.ST = st
    tb.POST = decorate(deco, seed)
    print("vestido %d/%d: %s" % (seed % seeds(), seeds(), {k: deco[k] for k in ("neck", "sleeve", "skirt", "hem", "waist", "bow", "book")}))
    return st, deco


BRA_HIDE = dict(tone=-0.10, grow=6, feather=4)   # sRGB blue minus red above this is bra (personajes_vroid BRA_TONE
                                                 # with margin for the rims); px grown and feathered round it


def hide_bra(body):
    """Sheets only (author 2026-11-26: the dress hides the bra; in Unity UnderTop.None while it is worn): a copy of the
    skin texture with the painted bikini top filled from the skin round it (personajes_vroid.skin_fill, as the bra
    and socks were: a flat mean colour showed as a patch)."""
    me = body.data
    mi = next(i for i, m in enumerate(me.materials) if m and m.name.endswith("Body_00_SKIN"))
    img = pv.base_image(me.materials[mi])
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    region = np.zeros((h, w), bool)
    other = np.zeros((h, w), bool)
    uvs = me.uv_layers.active.data
    me.calc_loop_triangles()
    size = np.array([w, h], float)
    for t in me.loop_triangles:
        if t.material_index != mi:
            continue
        uv = np.array([uvs[lp].uv for lp in t.loops]) * size
        z = np.mean([me.vertices[v].co.z for v in t.vertices])
        pv.raster(region if pv.BRA_Z[0] * tb.ZK < z < pv.BRA_Z[1] * tb.ZK else other, uv)
    rgb = px[..., :3]
    area = pv.grow(region, 6) & ~other
    bra = area & (rgb[..., 2] - rgb[..., 0] > BRA_HIDE["tone"])
    cover = pv.grow(bra, BRA_HIDE["grow"]) & area
    known = region & ~pv.grow(bra, BRA_HIDE["grow"] + 4)
    fill = pv.skin_fill(rgb, known, rgb[known].mean(0), pv.BRA_NEAR)
    f = BRA_HIDE["feather"]
    alpha = np.clip(pv.blur(pv.grow(cover, f).astype(np.float32), f, f) * 1.5, 0, 1)
    alpha = (np.maximum(alpha, cover) * ~other)[..., None]
    px[..., :3] = rgb * (1 - alpha) + fill * alpha
    new = img.copy()
    new.name = img.name + "_sin_corpino"
    new.pixels.foreach_set(px.ravel())
    for n in me.materials[mi].node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image == img:
            n.image = new
    print("corpiño tapado: %d px" % int(bra.sum()))


def sheet_prep(body):
    """Sheets only: no civil top (the neckline is the point), dark thigh-high stockings painted on, the hair."""
    am.CIVIL_F = dict(top=(9.0, 9.0, 0.0), bottom=(0.06, 0.68, 0.19))
    hide_bra(body)
    am.paint_civil(body)
    am.sheet_hair(body)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "variantes" in args:
        sys.stdout.reconfigure(line_buffering=True)
        tm.variants([int(a) for a in args if a.isdigit()] or [0], name="vestido_maga_variantes.png", setup_fn=setup,
                    prep=sheet_prep, tag="vestido")
    else:
        setup(int(args[args.index("seed") + 1]) if "seed" in args else 0)
        post = tb.POST
        tb.POST = lambda body, rig, ob: (post(body, rig, ob), sheet_prep(body))
        tb.main(args)
