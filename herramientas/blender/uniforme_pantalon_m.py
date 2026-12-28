"""School uniform trousers for humano_m, starting civil clothes (author 2026-11-25, borradores/uniforme_escolar.md):
VRoid Sakurada Fumiriya's trousers (one closed island) aligned bone by bone and fitted over the skin with tela_base's
no-skirt path. Fitted to the legs: no hull bridge (it would join the legs into a skirt) and no cloth run; weights
of the skin under them, creator keys by the cut. Common.

    blender --background --factory-startup --python uniforme_pantalon_m.py [-- mujer nosheet]

Out: salida/Armaduras/uniforme_pantalon_m.blend, docs/galeria/personajes/uniforme_pantalon_m.png. With "mujer": the
same trousers on humano_f cut to shorts at mid-thigh (the guild master's, author 2026-11-27), pantalon_corto_f.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402
import uniforme_camisa as uc  # noqa: E402

MALE = "mujer" not in sys.argv
if MALE:
    tb.use_male()
H = 1.0 if MALE else 0.935     # crotch heights: humano_f 0.866 over humano_m 0.927
SHORT = None if MALE else 0.70     # z where the shorts end, mid-thigh
tb.SRC = os.path.join(DIR, "descargas", "vroid_cc0", "Sakurada Fumiriya.vrm")
tb.SRC_MAT = "Bottoms"
tb.NAME = "uniforme_pantalon_m" if MALE else "pantalon_corto_f"
tb.PUSH_Z = (1.70, 1.71, 1.72, 1.73) if MALE else (1.50, 1.51, 1.52, 1.53)    # no hull bridge on the trousers (it would join the legs); rows need a body
tb.drape = lambda ob, body, X0, pin, keys, sk=None: X0.copy()     # fitted to the legs: the cut is the shape
SHEET = os.path.join(pg.GAL, tb.NAME + ".png")
TILES = os.path.join(ap.OUT, "_tiles_" + tb.NAME)
ST = dict(tb.ST, skirt=False, tie_faces=4, subdiv=1, ease=0.004, folds=0.0005, cenido=0.0, loose=0.0,
          colour=(0.20, 0.21, 0.24), mat="uniforme_pantalon",     # charcoal grey (photos; navy like the vest read as one jumpsuit)
          fabric=dict(src="denim_fabric_06", rep=2.5, nor=1.0, mix=0.3), nipple=0.0)
tb.ST = ST


CROTCH = 0.95 * H        # humano_m: under this each trouser leg follows its own leg only
LEG_SPLIT = 0.90 * H if MALE else 0.85 * H     # under this no face joins the two legs
SCRAP_FACES = 30         # face islands smaller than this under SPLIT_FILL_FROM are scraps of VRoid's leg join
SPLIT_FILL_FROM = 0.30   # m: the leg rims closed above this (the hems' own open rims are below)
FLAP_Z = 0.875           # m: no filled face joins the two legs under this
SPLIT_HALF_GAP = 0.004   # m: under LEG_SPLIT each leg's inner wall stays this far off the centre (skin is 10+ mm out)
CENTRE_Z = (0.87, 0.94)  # humano_m: z over which that goes in
CENTRE_X = 0.03          # m from the centre over which the crotch seam goes from Hips to the legs
OWN_SKIN = (0.92 * H, 1.00 * H)     # under the first height the creator keys move a leg as its own leg's skin does,
# over the second (the uniform's top and the arming shirt were fitted to it) as the cut does. The thick thighs meet at the centre (skin up to 6 mm past it, more with two bars):
# holding each key SPLIT_HALF_GAP off the centre left the skin out between the legs (2026-11-29)
CROTCH_RELAX = (0.05, 0.91 * H, 1.00 * H, 12)       # |x|, z from, z to, rounds: VRoid's pinched seam, a dark mark
COVER_Z = (0.80, 1.12)   # skin heights cover() looks at
COVER_X = 0.05           # not between the legs (the walls of both legs are on each other there)
COVER_GAP = 0.0015
COVER_STEP = 0.003
COVER_ROUNDS = 6
COVER_LIMIT_Z, COVER_LIMIT = (0.98, 1.01), (0.008, 0.006)     # m: the arming shirt was fitted to the waist
COVER_MIX = (dict(Weight_Heavy=1, Thighs_Thick=1, Hips_Wide=1, Glutes_Big=1), dict(Weight_Heavy=1, Hips_Wide=1),
             dict(Weight_Heavy=1, Belly_Big=1), dict(Hips_Wide=1, Glutes_Big=1), dict(Weight_Heavy=1, Glutes_Big=1),
             dict(Muscle_High=1, Weight_Heavy=1), dict(Weight_Heavy=1, Hips_Wide=1, Belly_Big=1, Glutes_Big=0.6))
GUSSET_X, GUSSET_Z = (0.035, 0.075), (0.74, 0.87, 0.92, 0.96)     # |x| and z over which the crotch is drawn as one even sheet (fades)
GUSSET_ROUNDS, GUSSET_SKIN, GUSSET_PUSH = 60, 0.004, 0.004     # rounds; m off the skin, and how much a round of that moves it
GUSSET_COVER, GUSSET_COVER_X = (0.72, 1.00), 0.028     # cover() again there: the sheet lies closer to the buttocks
LINING_Z, LINING_OFF = (0.55, 1.10), 0.0012     # the hips and thighs of the body itself in this cloth, under it: where the
# skin still comes through (two bars at once, a long step, sitting) it is cloth that shows
GROIN_Z, GROIN_ROUNDS = (0.80, 0.86, 1.02, 1.08), 14
WAIST_CUT = 1.132        # VRoid's waist edge dips in teeth at the back
GUSSET_CUTS = 2          # the filled faces between the legs are cut this fine first: big flat ones read as a square hole on a
# thin man and as a black mark behind (author 2026-11-30)
HEM_CUT = 0.20           # humano_m: under this the source legs (joined at the back hem, torn when split) are cut off and
# each leg goes on as an even tube, all on the shin: bound to the foot the hem opened when the foot turned
HEM_FRONT, HEM_BACK = -0.036, 0.163     # y of the hem's front and back (over the shoe's instep, behind its heel)
HEM_SIDE = (0.005, 0.126)   # |x| of its inner and outer sides
HEM_Z = (0.074, 0.040)   # m: hem height there
HEM_ROUND = 0.7          # 1 an oval, lower squarer: the oval's inner back cut 8 mm into the heel
HEM_ROWS = 8
HEM_LIP = 0.003          # m: the hem turns in this thick and lines the tube up to the cut (one-sided cloth: with the foot raised
# the leg was seen through)
LOOSE = ((0.95, 0.004), (0.55, 0.016), (0.10, 0.016))   # extra room over the skin by height (z, m): VRoid's slim
# trousers read as leggings; slacks hang straight from the thigh (photos)


HEM_SHUT = 0.5           # the lining's end turned in to this share of the cut ring (sitting, the far side was seen through it)


def cover(me, body, R0, deltas, zone_z, xmin=COVER_X):
    """The hips pushed out until no skin vertex comes through a cloth face on the basis, on any key or on
    COVER_MIX (the cloth is coarser there; dark specks of the painted shorts); only the vertices around, all keys alike."""
    import numpy as np
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    bk = body.data.shape_keys.key_blocks
    B0 = np.array([v.co for v in bk[0].data])
    BT = np.array([t.vertices[:] for t in body.data.loop_triangles])
    ud = {n: np.array([v.co for v in bk[n].data]) - B0 for n in deltas if n in bk}
    z = B0[BT][:, :, 2]
    pts = np.unique(BT[((z > zone_z[0]) & (z < zone_z[1]) & (np.abs(B0[BT][:, :, 0]) < 0.25)).all(1)])
    pts = pts[(np.abs(B0[pts][:, 0]) > xmin) | (B0[pts][:, 2] > 1.0)]
    mixes = [{}] + [{n: 1.0} for n in ud if np.abs(ud[n][pts]).max() > 1e-3] + list(COVER_MIX)
    faces = [tuple(p.vertices) for p in me.polygons]
    R = R0.copy()
    push, limit = np.zeros(len(R)), np.interp(R[:, 2], COVER_LIMIT_Z, COVER_LIMIT)
    for it in range(COVER_ROUNDS):
        need = np.zeros(len(R))
        for mix in mixes:
            PU = B0 + sum((w * ud[n] for n, w in mix.items()), 0)
            PP = R + sum((w * deltas[n] for n, w in mix.items()), 0)
            N = tb.vnormals(PU, BT)
            tree = BVHTree.FromPolygons([Vector(q) for q in PP], faces)
            for i in pts:
                loc, nor, f, d = tree.find_nearest(Vector(PU[i]), 0.02)
                if loc is None or nor.dot(Vector(N[i])) <= 0.3:
                    continue
                out = (Vector(PU[i]) - loc).dot(nor)      # > 0: the skin is past the cloth
                if out > -COVER_GAP:
                    for v in faces[f]:
                        need[v] = max(need[v], out + COVER_GAP)
        print("cubrir: %d vertices a empujar, max %.1f mm" % ((need > 0).sum(), 1000 * need.max()))
        if need.max() <= 1e-4:
            break
        N = np.array([v.normal for v in me.vertices])
        step = np.minimum(need, np.minimum(COVER_STEP, limit - push))
        push += step
        R = R + N * step[:, None]
    print("cubrir: hasta %.1f mm en total" % (1000 * np.linalg.norm(R - R0, axis=1).max()))
    return R


def gusset(me, body):
    """The crotch as one even sheet on the basis and on every key: a membrane hung from the cloth around it, off the skin."""
    import numpy as np
    kb = me.shape_keys.key_blocks
    bk = body.data.shape_keys.key_blocks
    T = np.array([t.vertices[:] for t in body.data.loop_triangles])
    B0 = np.array([v.co for v in bk[0].data])
    T = T[((B0[T][:, :, 2] > 0.70) & (B0[T][:, :, 2] < 1.05) & (np.abs(B0[T][:, :, 0]) < 0.22)).all(1)]
    Q0 = np.array([v.co for v in kb[0].data])
    ax, z = np.abs(Q0[:, 0]), Q0[:, 2]
    w = (1 - tb.smoothstep(*GUSSET_X, ax)) * tb.smoothstep(GUSSET_Z[0], GUSSET_Z[1], z) * (1 - tb.smoothstep(GUSSET_Z[2], GUSSET_Z[3], z))
    ix = np.where(w > 0)[0]
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        nb[a].append(b)
        nb[b].append(a)
    near = [nb[i] for i in ix]

    def sheet_of(X):
        X = X.copy()
        for _ in range(GUSSET_ROUNDS):
            X[ix] += 0.5 * w[ix, None] * (np.array([X[n].mean(0) for n in near]) - X[ix])
        return X

    def off(Q, B):
        N = tb.vnormals(B, T)
        for _ in range(7):
            tri, bary, d = tb.bary_bind(Q[ix], B, T)
            n = (N[tri] * bary[:, :, None]).sum(1)
            n /= np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
            push = np.zeros(len(Q))
            push[ix] = np.clip(GUSSET_SKIN - d, 0, GUSSET_PUSH)
            full = np.zeros((len(Q), 3))
            full[ix] = n * push[ix, None]
            for _ in range(2):
                full[ix] = 0.5 * full[ix] + 0.5 * np.array([full[k].mean(0) for k in near])
            Q = Q + full * 1.5
        return Q

    P0 = off(sheet_of(Q0), B0)
    deltas = {}
    for k in list(kb)[1:]:
        D = sheet_of(np.array([v.co for v in k.data]) - Q0)
        P = P0 + D
        if k.name in bk and np.abs(D[ix]).max() > 1e-3:
            P = off(P, np.array([v.co for v in bk[k.name].data]))
        deltas[k.name] = P - P0
    me.vertices.foreach_set("co", P0.ravel())
    me.update()
    P0 = cover(me, body, P0, deltas, GUSSET_COVER, GUSSET_COVER_X)
    for k in kb:
        k.data.foreach_set("co", (P0 + deltas.get(k.name, 0)).ravel())
    me.vertices.foreach_set("co", P0.ravel())
    me.update()
    print("entrepierna: %d vertices en la lamina" % len(ix))


def groin(ob):
    """The weights evened out over the groin and the seat: hips against thigh broke in teeth at a step."""
    mean = uc.neighbour_mean(ob.data)
    z = np.array([v.co.z for v in ob.data.vertices])
    f = (tb.smoothstep(*GROIN_Z[:2], z) * (1 - tb.smoothstep(*GROIN_Z[2:], z)))[:, None]
    W0 = W = uc._own_weights(ob)
    for _ in range(GROIN_ROUNDS):
        W = W + 0.7 * f * (mean(W) - W)
    W = uc._trim_weights(W)
    for g in ob.vertex_groups:
        for i in np.where((f[:, 0] > 0) & ((W[:, g.index] > 0) | (W0[:, g.index] > 0)))[0]:
            g.add([int(i)], float(W[i, g.index]), "REPLACE") if W[i, g.index] > 0 else g.remove([int(i)])


def hems(bm):
    """Each leg cut at HEM_CUT and carried down to an even hem (HEM_*), every key moving it as the ring it hangs from."""
    import bmesh
    import numpy as np
    bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=(0, 0, HEM_CUT),
                           plane_no=(0, 0, 1), clear_inner=True)
    ring = [e for e in bm.edges if e.is_boundary and all(abs(v.co.z - HEM_CUT) < 1e-4 for v in e.verts)]
    keys = list(bm.verts.layers.shape.values())
    link = {}
    for e in ring:
        for a, b in (e.verts, (e.verts[1], e.verts[0])):
            link.setdefault(a, []).append(b)
    assert all(len(v) == 2 for v in link.values()), "the cut rings are not closed loops"
    todo = set(link)
    loops = 0
    while todo:
        loop = [todo.pop()]
        while True:
            nxt = [v for v in link[loop[-1]] if v in todo]
            if not nxt:
                break
            loop.append(nxt[0])
            todo.discard(nxt[0])
        loops += 1
        R = np.array([v.co for v in loop])
        sd = np.sign(R[:, 0].mean())
        mid = 0.5 * (R.min(0) + R.max(0))
        half = 0.5 * (R.max(0) - R.min(0))
        ang = np.arctan2((R[:, 1] - mid[1]) / half[1], (R[:, 0] - mid[0]) / half[0])
        hem = R.copy()      # an even oval: the cut ring keeps VRoid's crease at the back
        sq = lambda x: np.sign(x) * np.abs(x) ** HEM_ROUND  # noqa: E731
        hem[:, 0] = sd * 0.5 * sum(HEM_SIDE) + sq(np.cos(ang)) * 0.5 * (HEM_SIDE[1] - HEM_SIDE[0])
        hem[:, 1] = 0.5 * (HEM_FRONT + HEM_BACK) + sq(np.sin(ang)) * 0.5 * (HEM_BACK - HEM_FRONT)
        hem[:, 2] = np.interp(hem[:, 1], (HEM_FRONT, HEM_BACK), HEM_Z)
        c = hem.mean(0)
        inn = hem - c
        inn[:, 2] = 0
        inn = -inn / np.linalg.norm(inn, axis=1)[:, None] * HEM_LIP
        rows = []
        for j in range(1, HEM_ROWS + 1):
            q = R + (hem - R) * tb.smoothstep(0, 1, j / HEM_ROWS)
            q[:, 2] = R[:, 2] + (hem[:, 2] - R[:, 2]) * j / HEM_ROWS
            rows.append(q)
        rows += [q + inn for q in reversed([R] + rows)]
        rows.append(mid + (R - mid) * HEM_SHUT)     # shut against the calf
        prev = loop
        for row in rows:
            new = []
            for v, src, q in zip(loop, R, row):
                w = bm.verts.new(v.co, v)       # its weights and keys
                for k in keys:
                    w[k] = v[k] + type(v.co)(q - src)
                w.co = q
                new.append(w)
            n = len(loop)
            for i in range(n):
                bm.faces.new((prev[i], prev[(i + 1) % n], new[(i + 1) % n], new[i]), None).smooth = True
            prev = new
    assert loops == 2, "%d cut rings" % loops


def fix(body, rig, ob):
    """Under the crotch, the other leg's bones off (the inner hem bound to the other ankle: webs walking); then the
    legs loosened along the skin normal on the basis and every key."""
    import numpy as np
    me = ob.data
    names = {g.index: g.name for g in ob.vertex_groups}
    fixed = 0
    for v in me.vertices:
        if v.co.z > CROTCH:
            continue
        other = "Right" if v.co.x > 0 else "Left"
        bad = [g.group for g in v.groups if names[g.group].startswith(other)]
        if bad:
            for gi in bad:
                ob.vertex_groups[names[gi]].remove([v.index])
            tot = sum(g.weight for g in v.groups)
            for g in v.groups:
                g.weight /= max(tot, 1e-9)
            fixed += 1
    for v in me.vertices if MALE else ():       # the hem on the shin (HEM_CUT)
        for g in list(v.groups):
            for sd in ("Left", "Right"):
                if names[g.group] in (sd + "Foot", sd + "Toes", sd + "ToeBase"):
                    w = g.weight
                    ob.vertex_groups[names[g.group]].remove([v.index])
                    ob.vertex_groups[sd + "LowerLeg"].add([v.index], w, "ADD")
    # the crotch seam: its centre on Hips, fading to the legs over CENTRE_X (as the closed skirts)
    hips = ob.vertex_groups["Hips"]
    for v in me.vertices:
        if not (CROTCH - 0.12 < v.co.z < CROTCH + 0.06):
            continue
        u = min(1.0, abs(v.co.x) / CENTRE_X)
        if MALE:    # under the crotch each wall follows its thigh: on Hips the thigh's skin came out inside walking
            u = 1 - (1 - u) * tb.smoothstep(*CENTRE_Z, v.co.z)
        legw = 0.0
        for g in v.groups:
            if names[g.group].endswith("UpperLeg"):
                legw += g.weight * (1 - u)
                g.weight *= u
        if legw > 0:
            hips.add([v.index], legw + sum(g.weight for g in v.groups if names[g.group] == "Hips"), "REPLACE")
    kb = me.shape_keys.key_blocks
    P = np.array([v.co for v in kb[0].data])
    zs, ds = zip(*sorted(LOOSE))
    extra = np.interp(P[:, 2], zs, ds)
    N = np.array([v.normal for v in me.vertices])
    for k in kb:
        Q = np.array([v.co for v in k.data]) + N * extra[:, None]
        k.data.foreach_set("co", Q.ravel())
    me.update()
    # VRoid joins the trouser legs with shared faces between the thighs, mostly at the back: deleting them left each
    # leg open in a sawtooth slit (skin seen through it in Unity, author 2026-11-25). Under LEG_SPLIT those faces are
    # shared out instead, each to the leg on its side of the centre, the seam between the two sides is ripped, and every
    # vertex there keeps SPLIT_HALF_GAP off the centre on its own side (basis and every key).
    import bmesh
    kb = me.shape_keys.key_blocks
    me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data]).ravel())   # vertex positions lag the basis key
    left = np.array([sum(g.weight for g in v.groups if names[g.group].startswith("Left")) -
                     sum(g.weight for g in v.groups if names[g.group].startswith("Right")) for v in me.vertices])
    base = np.array([v.co for v in me.vertices])
    side = np.where(left != 0, np.sign(left), np.sign(base[:, 0] + 1e-9))     # x > 0 is the left leg (see above)
    m = base[:, 2] < LEG_SPLIT
    Q0 = np.array([v.co for v in kb[0].data])
    R0 = Q0.copy()
    R0[m, 0] = side[m] * np.maximum(side[m] * R0[m, 0], SPLIT_HALF_GAP)
    # the crotch's pinched seam, relaxed
    rx, rz0, rz1, rounds = CROTCH_RELAX
    zone = np.where((np.abs(base[:, 0]) < rx) & (base[:, 2] > rz0) & (base[:, 2] < rz1))[0] if MALE else []
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        nb[a].append(b)
        nb[b].append(a)
    for _ in range(rounds if len(zone) else 0):
        R0[zone] = [0.5 * R0[i] + 0.5 * R0[nb[i]].mean(0) for i in zone]
    body.data.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in body.data.loop_triangles])
    bk = body.data.shape_keys.key_blocks
    B0 = np.array([v.co for v in bk[0].data])
    u = np.clip((base[:, 2] - OWN_SKIN[0]) / (OWN_SKIN[1] - OWN_SKIN[0]), 0, 1)
    u = u * u * (3 - 2 * u)
    own = {}
    for sd in (-1, 1):
        Ts = T[(B0[T][:, :, 0] * sd > -1e-4).all(1) & (B0[T][:, :, 2] < 1.20 * H).all(1) & (np.abs(B0[T][:, :, 0]) < 0.25).all(1)]
        iv = np.where((side == sd) & (u < 1))[0]
        own[sd] = (iv, *tb.bary_bind(Q0[iv], B0, Ts)[:2])
    if len(zone):       # the relaxed crotch stays off the skin
        tri, bary, d = tb.bary_bind(R0[zone], B0, T)
        N = (tb.vnormals(B0, T)[tri] * bary[:, :, None]).sum(1)
        R0[zone] += N * np.maximum(0, 0.004 - d)[:, None]
    deltas = {}
    for k in kb:
        D = np.array([v.co for v in k.data]) - Q0
        if k.name in bk and k != kb[0]:
            S = np.array([v.co for v in bk[k.name].data]) - B0
            for iv, tri, bary in own.values():
                D[iv] = u[iv, None] * D[iv] + (1 - u[iv, None]) * (S[tri] * bary[:, :, None]).sum(1)
        deltas[k.name] = D
    if MALE:
        R0 = cover(me, body, R0, deltas, zone_z=COVER_Z)
    for k in kb:
        k.data.foreach_set("co", (R0 + deltas[k.name]).ravel())
    me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data]).ravel())
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    drop = [f for f in bm.faces if max(v.co.z for v in f.verts) < LEG_SPLIT
            and min(v.co.x for v in f.verts) < 0 < max(v.co.x for v in f.verts)]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # what the cut leaves open between the hems' rims and the crotch: the slot of each leg's inner wall, filled
    # over its own rim (existing vertices only: weights and keys come along)
    rim = [e for e in bm.edges if e.is_boundary and all(SPLIT_FILL_FROM < v.co.z < LEG_SPLIT + 0.05 for v in e.verts)]
    new = bmesh.ops.holes_fill(bm, edges=rim, sides=0)["faces"]
    shut = len(bmesh.ops.triangulate(bm, faces=new, quad_method="BEAUTY", ngon_method="BEAUTY")["faces"])
    for _ in range(40 if MALE else 0):      # no filled edge from one leg down into the other (thin: a flap hung from one thigh)
        low = [e for e in bm.edges if len(e.link_faces) == 2 and min(v.co.z for v in e.verts) < FLAP_Z
               and e.verts[0].co.x * e.verts[1].co.x < 0 and all(len(f.verts) == 3 for f in e.link_faces)]
        if not any(bmesh.utils.edge_rotate(e, True) for e in low[:1]):
            break
    if MALE:
        fine = {e for f in bm.faces if len(f.verts) == 3 and max(v.co.z for v in f.verts) > GUSSET_Z[0]
                and all(abs(v.co.x) < GUSSET_X[0] and v.co.z < GUSSET_Z[3] for v in f.verts) for e in f.edges if e.calc_length() > 0.012}
        bmesh.ops.subdivide_edges(bm, edges=list(fine), cuts=GUSSET_CUTS, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    # scraps of the hems' join left floating between the ankles (15-16 faces each, x 1-2 cm off the centre)
    seen, scraps = set(), []
    for f0 in bm.faces:
        if f0 in seen:
            continue
        stack, isl = [f0], []
        seen.add(f0)
        while stack:
            f = stack.pop()
            isl.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        stack.append(g)
        if len(isl) < SCRAP_FACES and max(v.co.z for f in isl for v in f.verts) < LEG_SPLIT:
            scraps += isl
    bmesh.ops.delete(bm, geom=scraps, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    if SHORT:       # shorts: a clean cut, keys and weights ride along in bmesh
        bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=(0, 0, SHORT),
                               plane_no=(0, 0, 1), clear_inner=True)
    if MALE:
        bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=(0, 0, WAIST_CUT),
                               plane_no=(0, 0, 1), clear_outer=True)
        hems(bm)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    left_open = sum(1 for e in bm.edges if e.is_boundary and all(SPLIT_FILL_FROM < v.co.z < LEG_SPLIT + 0.05 for v in e.verts))
    print("pantalon: %d caras cierran el lado de adentro de las piernas; bordes abiertos que quedan: %d; %d caras sueltas fuera" % (shut, left_open, len(scraps)))
    bm.to_mesh(me)
    bm.free()
    me.update()
    if MALE:
        gusset(me, body)
    print("pantalon: %d vertices con la otra pierna quitada, %d caras entre piernas fuera, holgura %.0f-%.0f mm" % (
        fixed, len(drop), 1000 * min(ds), 1000 * max(ds)))


tb.POST = fix


PRESS = dict(amp=0.0045, w=0.006)      # the pressed crease down the front and back of each leg
SEAM = dict(amp=0.0022, w=0.0045)      # the sunk side seam


def pressed(ob, skin):
    """What made them read as grey pipes (author 2026-12-27, «se ve fea la ropa»): no crease, no seam, no folds. Finer
    faces, and the same relief on every key along the basis normals."""
    import bmesh
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    ed = [e for e in bm.edges if e.calc_length() > 0.008]
    bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True, smooth=0.0)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(me)
    bm.free()
    me.update()
    kb = me.shape_keys.key_blocks
    P = np.array([k.co for k in kb[0].data])
    N = np.array([v.normal for v in me.vertices])
    H_, K, F = (skin.joint("Left" + n) for n in ("UpperLeg", "LowerLeg", "Foot"))
    sd = np.where(P[:, 0] > 0, 1.0, -1.0)
    Q = P * np.column_stack([sd, np.ones((len(P), 2))])
    z = Q[:, 2]
    ax = np.column_stack([np.interp(z, (F[2], K[2], H_[2]), (F[i], K[i], H_[i])) for i in (0, 1)])
    r = np.maximum(np.linalg.norm(Q[:, :2] - ax, axis=1), 1e-3)
    phi = np.arctan2(Q[:, 0] - ax[:, 0], -(Q[:, 1] - ax[:, 1]))        # 0 in front, + outside
    wrap = lambda a: (a + np.pi) % (2 * np.pi) - np.pi  # noqa: E731
    ss = tb.smoothstep
    low = SHORT if SHORT else 0.05
    leg = 1 - ss(0.90 * H, 0.99 * H, z)
    rim = ss(low + 0.012, low + 0.03, z)
    h = np.zeros(len(P))
    if not SHORT:
        for a in (0.0, np.pi):
            h = np.maximum(h, PRESS["amp"] * np.exp(-np.abs(wrap(phi - a)) * r / PRESS["w"]) * leg * (1 if a == 0 else ss(0.24, 0.34, z)))
    h -= SEAM["amp"] * np.exp(-(wrap(phi - 1.62) * r / SEAM["w"]) ** 2) * (1 - ss(1.02 * H, 1.06 * H, z))
    rng = np.random.default_rng(3)

    def fold(a0, a1, z0, z1, amp, w):
        """A slanted ridge from angle a0 to a1, steeper under it."""
        nonlocal h
        t = np.clip(wrap(phi - a0) / (a1 - a0), 0, 1)
        dz = z - (z0 + (z1 - z0) * t)
        off = np.minimum(np.abs(wrap(phi - a0)), np.abs(wrap(phi - a1))) * (np.abs(wrap(phi - a0) / (a1 - a0) - 0.5) > 0.5) * r
        h = np.maximum(h, amp * np.sin(np.pi * (0.12 + 0.76 * t)) * np.exp(-(dz / np.where(dz < 0, w * 0.6, w * 1.3)) ** 2 - (off / 0.012) ** 2))
    crotch = 0.93 * H
    for i in range(4):      # out of the crotch, across the thigh
        fold(-1.35, 0.55 - 0.18 * i, crotch - 0.020 - 0.030 * i, crotch + 0.030 - 0.042 * i, 0.0052 - 0.0007 * i, 0.010)
        fold(-1.9, -3.0 + 0.1 * i, crotch - 0.030 - 0.026 * i, crotch - 0.005 - 0.040 * i, 0.0045 - 0.0006 * i, 0.010)
    if not SHORT:
        for i, dz in enumerate((0.055, 0.022, -0.012, -0.048)):       # behind and beside the knee
            j = rng.uniform(-0.006, 0.006)
            fold(2.0, 4.2, K[2] + dz + j, K[2] + dz - 0.02 + j, 0.0050 - 0.0006 * abs(i - 1), 0.010)
            fold(0.9, 2.2, K[2] + dz + 0.03 + j, K[2] + dz + j, 0.0032, 0.009)
        for i, zz in enumerate((0.215, 0.175, 0.140)):        # the break over the shoe
            fold(-1.5 + 0.5 * i, 0.9 + 0.3 * i, zz, zz - 0.030, 0.0060, 0.010)
            fold(1.7, 3.6, zz + 0.012, zz - 0.012, 0.0045, 0.009)
    h *= rim
    # a stitched hem
    h -= 0.0014 * np.exp(-((z - (low + (0.022 if SHORT else 0.055))) / 0.003) ** 2)
    mean = uc.neighbour_mean(me)
    h = 0.6 * h + 0.4 * mean(h[:, None])[:, 0]
    body_ = np.array([sum(1 for _ in v.groups) > 0 for v in me.vertices])
    D = N * (h * body_)[:, None]
    for k in kb:
        X = np.array([q.co for q in k.data]) + D
        k.data.foreach_set("co", X.ravel())
    me.vertices.foreach_set("co", np.array([q.co for q in kb[0].data]).ravel())
    me.update()
    me.calc_loop_triangles()
    print("raya, costuras y pliegues: %d vertices, %d triangulos" % (len(me.vertices), len(me.loop_triangles)))


def sheet(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    tiles = []
    for i, (lab, rz, fn) in enumerate((("frente", 0, pg.pose_arms_down), ("tres cuartos", -35, pg.pose_arms_down),
                                       ("perfil", -90, pg.pose_arms_down), ("espalda", 180, pg.pose_arms_down),
                                       ("paso", -70, al.pose_walk), ("guardia", -35, fb.pose_guard),
                                       ("sentado", -45, fl.pose_sit), ("sentado", 0, fl.pose_sit))):
        fb.set_pose(rig, fn)
        tiles.append(ap.tile(rig, rz, lab, os.path.join(TILES, "t%d.png" % i), 0.62 * H, 1.30 * H))
    pg.stitch([tiles[:4], tiles[4:]], SHEET)
    pg.reset_pose(rig)


def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    body, rig = pg.open_sex(tb.SEX)
    ob = tb.build(body, rig, ST)
    fix(body, rig, ob)
    skin = uc.Skin(body, rig)
    if MALE:
        groin(ob)
    pressed(ob, skin)
    if MALE:
        z = skin.P[skin.T][:, :, 2]
        low = (z > LINING_Z[0]).all(1) & (z < LINING_Z[1]).all(1) & (np.abs(skin.P[skin.T][:, :, 0]) < 0.28).all(1)
        uc.skin_layer(ob, skin, skin.T[low], LINING_OFF, ob.data.materials[0], "forro")
        uc.face_out(ob, skin)
    pp.world_uv(ob)     # the hems are new
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, tb.NAME + ".blend"))
    fixed = [True] * len(ob.data.vertices)
    for lab, fn in (("de pie", pg.pose_arms_down), ("paso", al.pose_walk), ("guardia", fb.pose_guard),
                    ("sentado", fl.pose_sit)):
        fb.set_pose(rig, fn)
        print("MEDIDA %-8s pantalon dentro del cuerpo: %d (max %.1f mm)" % (lab, *tb.inside(body, ob, fixed)))
    pg.reset_pose(rig)
    if "nosheet" not in args:
        sheet(body, rig, ob)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
