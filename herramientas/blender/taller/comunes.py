"""Pieces repeated in 3 or more sets (TALLER.md 1, Comunes): rider on a host, belt, hanging.

    Jinete(layer, host, V, faces, W_ride, free_ride)    a rider: geometry that moves with its host (SkirtRiderFree, moved)
    ribete_borde(layer, w, mat)                         piping over every opening of a Layer (cuero_juegos.edging)
    cinto(ctx)                                          waist belt + buckle on the skin (peregrino.waist_belt_and_carry, belt part)
    colgante(ctx, kind, host)                           libro, farol, incensario (chain) or bolsa, estuche (straps) hung from a host belt
    botas_rodillera(ctx)                                the Custodia's boots + a knee guard derived from them (starts 12 mm under the shaft's top, 100 % LowerLeg)
    emblema(ctx)                                        gold flame (relief >= 2.6 mm, own UV `emblema_uv`) on a leather shin band, one per leg
    PIEZAS                                              name -> fn(ctx) -> [Pieza]: the bench builds these (taller_prueba.py pieza=<name>)

Every piece is a `Pieza` (layers, decos, parts, hangs, meas) that `armar` turns into a skinned Blender object; `meas` are the
limits it declares and the bench runs in every pose. Heights are the woman's metres; `ctx.dz` lifts them to the man.
Numbers are the Custodia's (book, lantern, censer, HANG_*) and the Peregrino's (belt, pouch, scroll): nothing was changed.
"""
import contextlib
import json
import math
import os
import sys

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import banador_f as bf  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import custodia_sanador as cs  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import luchador_grulla as gr  # noqa: E402
import peregrino_sanador as ps  # noqa: E402
from taller import sentada  # noqa: E402

PARTES = ("none", "falda", "cinto", "hebilla", "libro", "farol", "incensario", "bolsa", "estuche", "cadena", "ancla", "correa",
          "ribete", "cana",
          # tela.py (appended, never reordered: ids of the pieces above stay). English names where medidas.FORMA_PARTES runs shape tests
          "skirt", "yoke", "slit_rim", "hem_band", "front_band", "bodice", "corselet", "stole", "cape", "moz_buttons", "moz_trim",
          "sleeve", "sleeve_band", "sleeve_armlet", "tabard", "fringe",
          # placas.py (appended): one part per plate group, English as the source (placas_caballero)
          "backplate", "breastplate", "plackart", "gorget", "strap", "arming", "pauldron", "rerebrace", "couter_lame", "couter",
          "vambrace", "cuff", "wrist", "metacarpal", "phalanx", "fauld", "culet", "fauld_belt", "tasset", "cuisse", "knee_lame",
          "knee", "greave", "sabaton", "boot", "helm",
          # cuero.py and the boots with a knee guard (appended): leather pieces of cuero_ligero (jerkin .. shaft) and of the Oso (oso_*), the derived guard
          "jerkin", "jerkin_deco", "cowl", "spaulder", "spaulder_deco", "glove", "glove_cuff", "glove_deco", "shorts", "shorts_belt",
          "flap", "flap_deco", "shaft", "shaft_cuff", "shaft_deco", "oso_band", "oso_band_deco", "oso_lame", "oso_lame_deco",
          "oso_wool", "oso_belt", "oso_belt_deco", "oso_strip", "oso_tasset", "boot_cuff", "knee_guard", "knee_flame", "emblem",
          # unir/cordon (appended): the cord of the Peregrino and the wrist bands
          "cord", "tassel", "wrist_band",
          # tela.pechera_cs and medallon (appended, 2026-12-07): the Custodia's gold on bodice and corselet, the chest medallion
          "neck_piping", "collar_cord", "collar_flame", "corselet_cord", "filigree", "corselet_flame", "medallion", "medal_chain")     # the one PART_NAMES of the library: `parte` ids of every piece below
PART_NAMES = PARTES                      # the name the bench reads (taller_prueba.py partes=taller.comunes)
PART_ID = {n: i for i, n in enumerate(PARTES)}
# bench material slots (a set maps its own); colours only for the contact sheet
MAT = dict(cuero=0, oro=1, plata=2, cuero2=3, tela=4, papel=5, hoja=6, vidrio=7, tela2=8, hilo=9)
MAT_RGB = ((0.40, 0.25, 0.13), (0.86, 0.70, 0.22), (0.72, 0.75, 0.79), (0.22, 0.12, 0.07), (0.90, 0.88, 0.82),
           (0.93, 0.88, 0.70), (0.25, 0.52, 0.22), (0.95, 0.62, 0.15), (0.35, 0.55, 0.80), (0.74, 0.77, 0.81))    # tela2: dyed cloth (tela.py); hilo: silver-thread cloth (cord, piping)
FROM_CUSTODIA = {cs.LEA: MAT["cuero"], cs.EDGE: MAT["cuero2"], cs.GOLD: MAT["oro"], cs.BRASS: MAT["oro"], cs.GLASS: MAT["vidrio"],
                 cs.BOOK_LEA: MAT["cuero2"], cs.PAPER: MAT["papel"], cs.LINEN: MAT["tela"]}
FROM_PEREGRINO = {ps.LEA: MAT["cuero"], ps.EDGE: MAT["cuero2"], ps.SILVER: MAT["plata"], ps.SILVER_TRIM: MAT["plata"],
                  ps.GLASS: MAT["vidrio"], ps.BOOK_LEA: MAT["cuero2"], ps.PAPER: MAT["papel"], ps.LEAF: MAT["hoja"],
                  ps.LINEN: MAT["tela"]}
HAND = dict(chain=14, chain_scale=ps.BOOK_CHAIN_SCALE, clear=cs.HANG_ATTACH_CLEAR, top_off=cs.HANG_CHAIN_TOP_OFF, strap_rows=6)
BELT = dict(ps.BELT)                             # z, w, t, ease, buckle: the Peregrino's belt
BELT_STATIONS = 96                               # hull points round the waist
STRAP_W = ps.POUCH_STRAP_W                       # m: the leather loops of pouch and scroll case
SHARP_DEG = 42.0                                # deg: the sets' sharp edge angle (finalize_piece)
HIP_SIDE = 0.22                                  # share of the thigh in a hanging's weights (custodia side_w)


class Piel(gu.Ghost):
    """The whole skin as a Layer without faces, numbered like the skin: what rides on it (hosts, hangings) finds the body here.
    Its vertices are loose; `armar` drops them."""

    def __init__(self, skin):
        super().__init__(skin)
        n = len(skin.P0)
        self.cl.n, self.cl.T, self.cl.S = n, skin.T, (np.arange(n), np.arange(n), np.ones(n))
        self.shape(skin.P0, None)
        self.base = self.last


class Pieza:
    """One piece before it is an object. hangs: [(first vertex, end vertex, anchor point)] of the rigid hangings in the first deco
    that is a Car; meas: {rule[@part]: limit} (or (limit, poses)) that the bench holds it to; bvh: its rest geometry for pieces that host;
    sit: (skirt part, rider parts, yoke parts) -> `armar` lays the skirt on the lap with sentada.sit_march (key `Sentada`).
    post: [fn(ob, ctx, pz)] run by `armar` last (joint keys Knee_/Elbow_, tassets' Sit_L/R: placas.py); pelo: the hair rule the piece
    needs when worn (a helm: acquires `armadura_casco.squash_hair`), documented here, the bench has no hair."""

    def __init__(self, name, layers, decos, meas=None, hangs=(), sit=None, mats=None, layer_tags=(), wrap=None, ofrece=None, needs=(), keys=True,
                 post=(), pelo=None, fam="placas", sit_over=None):
        self.name, self.layers, self.decos, self.hangs, self.bvh, self.z, self.ax = name, layers, decos, list(hangs), None, None, None
        self.sit = sit
        self.mats = mats                    # material table (index = the face ids the source code writes) or None: bench_mats()
        self.layer_tags = list(layer_tags)  # [(layer, part name)]: a host layer (yoke, bodice) tagged in `parte`
        self.keys = keys                    # body shape keys the object carries (True: all; a list: the bust chain only, a bodice host takes minutes per key)
        self.wrap = wrap                    # callable -> context manager: the source globals the geometry was built with, held while `armar` places it
        self.ofrece, self.needs = dict(ofrece or {}), tuple(needs)    # anchors the piece offers {name: value} / hosts it needs (TALLER 2)
        self.post, self.pelo = list(post), pelo
        self.sit_over = sit_over            # SIT_SKIRT numbers overridden for this piece's seated march (sentada.sit_march `over`)
        self.fam = fam                      # limit family of the bench (medidas.LIMITES): placas (rigid, default), cuero (leather)
        self.used = self.at = self.n_all = None                       # set by `armar`: kept vertices (old ids), start of each deco, vertex count before dropping
        self.meas = {k: (v if isinstance(v, tuple) else (v, None)) for k, v in (meas or {}).items()}


def bench_mats():
    """One flat material per slot of MAT (viewport colour is what the Workbench tiles show)."""
    out = []
    for name, rgb in zip(MAT, MAT_RGB):
        m = bpy.data.materials.get("taller_" + name) or bpy.data.materials.new("taller_" + name)
        m.diffuse_color = rgb + (1.0,)
        out.append(m)
    return out


def armar(pz, ctx, mats=None, juego=False):
    """Object of a Pieza: cl.assemble, loose skin vertices dropped, `parte`, `colgante`, `libre`, `propio` and `uv_propia` (the decos' own UVs:
    embroidery canvases), Sentada key of the hangings. juego=True: the own UVs are applied (luchador_grulla.own_uv, what Unity's material needs)."""
    with (pz.wrap() if pz.wrap else contextlib.nullcontext()):     # the cloth's shells read the source's heights again for every body key
        ob = cl.assemble(pz.name, ctx.body, ctx.rig, ctx.skin, pz.layers, pz.decos, mats or pz.mats or bench_mats(), keys=pz.keys)
    me, n = ob.data, len(ob.data.vertices)
    part, colg, free, off = np.zeros(n), np.zeros(n), np.zeros(n), sum(L.cl.n + len(L.bidx) for L in pz.layers)
    own, uvp = np.zeros(n), np.full((n, 3), -9.0)
    starts, o = [], 0
    for L in pz.layers:
        for L2, tag in pz.layer_tags:
            if L2 is L:
                part[o:o + L.cl.n + len(L.bidx)] = PART_ID[tag]
        o += L.cl.n + len(L.bidx)
    for D in [D for D in pz.decos if D.v]:
        starts.append(off)
        own[off:off + len(D.v)] = 1.0
        u = getattr(D, "uv", None)
        if u is not None and len(u) == len(D.v) and len(u[0]) == 3:
            uvp[off:off + len(D.v)] = u
        if getattr(D, "free", None) is not None:
            free[off:off + len(D.v)] = D.free
        if getattr(D, "part_tag", None):
            part[off:off + len(D.v)] = PART_ID[D.part_tag]
        for a, b, tag in getattr(D, "part_ranges", ()):
            part[off + a:off + b] = PART_ID[tag]
        for a, b, tag in getattr(D, "colgante_ranges", ()):
            colg[off + a:off + b] = tag
        off += len(D.v)
    me.calc_loop_triangles()
    used = np.unique([v for p in me.polygons for v in p.vertices])
    if len(used) < n:                       # the skin's loose vertices (what the sets' lighten drops)
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.verts.ensure_lookup_table()
        used_set = set(used.tolist())
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in used_set], context="VERTS")
        bm.to_mesh(me)
        bm.free()
    new = np.full(n, -1)
    new[used] = np.arange(len(used))
    for name, arr in (("parte", part), ("colgante", colg), ("propio", own)):
        me.attributes.new(name, "FLOAT", "POINT").data.foreach_set("value", arr[used])
    me.attributes.new("uv_propia", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", uvp[used].ravel())
    if free.any():
        ca = me.color_attributes.new(cl.at.FREE_ATTR, "FLOAT_COLOR", "POINT")
        for d, x in zip(ca.data, free[used]):
            d.color = (x, x, x, 1.0)
        ob["tela"] = "Cloth"
    pz.used, pz.n_all = used, n
    pz.at = {id(D): s for D, s in zip([D for D in pz.decos if D.v], starts)}
    hangs = [(new[np.arange(starts[0] + a, starts[0] + b)], anchor) for a, b, anchor in pz.hangs]
    if hangs:
        sentada.sit_rigid(ob, ctx.body, ctx.rig, ctx.skin, hangs, rest_on="muslo", pose=ctx.poses["sentada"])
    if pz.sit:
        skirt, riders, yokes = pz.sit
        sentada.sit_march(ob, ctx.body, ctx.rig, ctx.skin, PART_ID[skirt], [PART_ID[r] for r in riders], [PART_ID[y] for y in yokes],
                          pose=ctx.poses["sentada"], over=pz.sit_over)
    for fn in pz.post:
        fn(ob, ctx, pz)
    ob["meas"] = json.dumps({k: [L, list(poses) if poses else None] for k, (L, poses) in pz.meas.items()})      # the bench's kit mode holds the piece to its own limits
    ob["fam"] = pz.fam
    if juego:
        gr.own_uv(ob)
        ob.data.set_sharp_from_angle(angle=math.radians(SHARP_DEG))
    return ob


# ---------------------------------------------------------------- Ribete / jinete

class Jinete(cj.Free):
    """A rider (peregrino_sanador.SkirtRiderFree, moved): geometry that rides flush on its host across every body shape. Each vertex
    is tied by barycentrics to the host's faces at rest, moves with the host's displacement (translation) and inherits its weights
    and `libre`. host: a cj.Free (its `.f` quads and `.V`); W_ride, free_ride: per host vertex. Ribetes, hem bands, rims, studs."""

    def __init__(self, layer, host, V, faces, W_ride, free_ride, uv=None, part_tag="ribete"):
        super().__init__(layer, V, faces, W=None, ride=False, free=free_ride)
        self.skirt_f = host
        self.uv = uv
        self.part_tag = part_tag
        V_sk0 = host.V
        sk_tris = np.array([(q[0], q[1], q[2]) for q, _, _, _ in host.f] + [(q[0], q[2], q[3]) for q, _, _, _ in host.f], dtype=int)
        bvh_sk = BVHTree.FromPolygons([tuple(p) for p in V_sk0], [tuple(t) for t in sk_tris])
        sk_t, sk_b = [], []
        for p in self.V:
            loc, _, fi, _ = bvh_sk.find_nearest(Vector(p))
            tr = sk_tris[fi]
            sk_t.append(tr)
            sk_b.append(bf.bary_of(V_sk0, tr, np.array(loc)))
        self.sk_tri = np.array(sk_t, int)
        self.sk_bary = np.array(sk_b, float)
        self.W_fixed = (W_ride[self.sk_tri] * self.sk_bary[:, :, None]).sum(1)
        self.free = (np.asarray(free_ride, float)[self.sk_tri] * self.sk_bary).sum(1)   # per rider vertex, not per host vertex

    def place(self):
        V_now = getattr(self.skirt_f, "last_V", None)       # shortcut: a host without last_V is placed by its own place()
        delta = (self.skirt_f.place() if V_now is None else V_now) - self.skirt_f.V
        return self.V + (delta[self.sk_tri] * self.sk_bary[:, :, None]).sum(1)

    def weights(self, Wl):
        return self.W_fixed[:, :Wl.shape[1]]


ribete_borde = cj.edging        # piping of one width over every opening of a Layer (cuero_juegos.edging), unchanged


def hem_band(grid, mat, h=ps.HEM_BAND_H, sink=ps.HEM_BAND_SINK, t=ps.HEM_BAND_T):
    """Flat ribbon sewn on the outside of the bottom rows of a host grid (nu x nv x 3; ps.tunic_skirt's hem band without the 2K UV):
    4 rows across its height, outer-bot, outer-top, inner-top, inner-bot. Returns V, faces."""
    V, F, N = [], [], []
    P_bot, P_up = grid[:, -1, :], grid[:, -2, :]
    up = P_up - P_bot
    up /= np.maximum(np.linalg.norm(up, axis=1), 1e-12)[:, None]
    nrm = gu.grid_normals(grid)[:, -1, :]
    n_c = len(grid)
    for j_r, (P_r, off) in enumerate(((P_bot, sink), (P_bot + up * h, sink), (P_bot + up * h, t), (P_bot, t))):
        V += [P_r[i] + nrm[i] * off for i in range(n_c)]
        N += [-nrm[i] if j_r < 2 else nrm[i] for i in range(n_c)]
    for i in range(n_c):                    # a closed ring
        for j_r in range(4):
            j1, i1 = (j_r + 1) % 4, (i + 1) % n_c
            F.append(((j_r * n_c + i, j_r * n_c + i1, j1 * n_c + i1, j1 * n_c + i), mat))
    V = np.array(V, float)
    return V, gr.face_out(F, V, np.array(N, float))


# ---------------------------------------------------------------- hosts for the bench (known mannequins)

def falda_host(ctx, piel):
    """A closed one-layer skirt (the Custodia's, without pleats) to ride on: returns its cj.Free and its vertex grid."""
    nu, nv = 129, 14
    F = cj.sheet(ctx.C, ctx.skin, piel, ctx.hm, dict(
        span=lambda v: (-math.pi, math.pi), top=cs.SKIRT_TOP + ctx.dz, hem=lambda t: cs.SKIRT_HEM_Z["short_pleated"] + ctx.dz,
        nu=nu, nv=nv, ease=(0.0036, 0.0068), flare=cs.SKIRT_FLARE, folds=(1.0, 0.0), mats=(MAT["tela"], MAT["tela"]), band=(0, 0)))
    F.part_tag = "falda"
    return F, F.V.reshape(nv, nu, 3)[:, :-1, :].transpose(1, 0, 2).copy()


def ribete_falda(ctx):
    """Host skirt + hem band rider in one object: sit_march lays the skirt on the lap and carries the rider (the part measured)."""
    piel = Piel(ctx.skin)
    host, grid = falda_host(ctx, piel)
    host.free = np.asarray(host.free, float)
    Wl = bf.mix(piel.cl.S, ctx.skin.Wb, piel.cl.n)
    V, F = hem_band(grid, MAT["oro"])
    rider = Jinete(piel, host, V, F, host.weights(Wl), host.free, part_tag="ribete")
    # the mannequin skirt's own flare is not under test: the whole-piece gaps are off, the rider is held by its @ribete rules
    return [Pieza("ribete_falda", [piel], [host, rider], meas={"GAP_MAX_MM@ribete": 3.5, "GAP_MED_MM@ribete": 2.0, "PEN_N": 60,
                                                              "GAP_P90_MM": None, "GAP_MAX_MM": None}, sit=("falda", ("ribete",), ()))]


def ribete_cana(ctx):
    """Piping over a leg band (the boot shaft's cut): the host layer and its edging in one piece; the edging is the part measured."""
    NP = bf.vnormals(ctx.skin.P0, ctx.skin.T)
    z = dict(z0=ps.BOOT["z0"], z1=ps.BOOT["z1"] + 0.5 * ctx.dz)
    host = cj.layer(ctx.skin, ctx.C, cj.cut_legband(ctx.C, z), 0.0056, NP, trim=0, mats=(MAT["cuero"], MAT["cuero2"]))
    host.wall_mat, host.part_tag = MAT["cuero2"], "cana"
    rib = ribete_borde(host, 0.009, MAT["oro"])
    rib.part_tag = "ribete"
    return [Pieza("ribete_cana", [host], [rib], meas={"GAP_MAX_MM@ribete": 3.5, "GAP_MED_MM@ribete": 2.0})]


# ---------------------------------------------------------------- Cinto

# Limits measured on the approved Custodia (its lantern: 52 verts / 20.6 mm into the thigh walking, its book 113 mm off the body
# sitting) and on the Peregrino's belt; a hanging is free by design, so only anchor, depth and the seated rest are held tight.
BELT_CLEAR = 0.002                  # m: every belt vertex stays this far over the skin in every body shape
CINTO_MEAS = {"GAP_P90_MM": 10.0, "GAP_MAX_MM": 16.0, "PEN_N": 24, "ESTIRA_P90": 40.0, "ESTIRA_P95": 20.0, "PEN_MM": 12.0, "CERCA_N": 0}
COLG_GAP_P90_MM = 90.0             # was 80; since sit_rigid's 2nd axis the book lies flat on the man's thigh (81.7): its thickness, not a gap
COLG_MEAS = {"GAP_MAX_MM@ancla": 12.0, "PEN_N": 140, "PEN_MM": 28.0, "GAP_P90_MM": COLG_GAP_P90_MM, "GAP_MAX_MM": 120.0, "CERCA_N": 4, "CERCA_MM": 15.0}
COLG_REST_MM = 8.0                  # sitting, the item's lowest gap to the thigh
COLG_SIT_PEN_N = 5                  # sitting, item vertices in the body or a forearm (the man's lantern sank: 55; the woman's 0)

def _torso_bvh(skin, sobre=()):
    """The torso's skin plus the rest shells of the layers worn over it (`sobre`: bodice, yoke): the belt and hangings ride on what is outermost."""
    mask = (skin.warm[skin.T] < 0.65).any(1) & (skin.wleg[skin.T] < 0.65).any(1)
    P, T = [tuple(p) for p in skin.P0], [tuple(t) for t in skin.T[mask]]
    for L in sobre:
        T += [tuple(int(v) + len(P) for v in t) for t in L.cl.T]
        P += [tuple(p) for p in L.base[0]]
    return BVHTree.FromPolygons(P, T)


def cinto(ctx, z=None, mat_band=None, sobre=()):
    """Brown leather waist belt with a silver buckle, laid on the outermost of the skin by rays (the Peregrino's belt). Anchor
    `bvh` for hangings. No hanging from it, no cord: those are other pieces."""
    skin, ax = ctx.skin, np.array((0.0, -ctx.C.M["hipf"]))
    z = (BELT["z"] if z is None else z) + ctx.dz
    ghost = gu.Ghost(skin)
    car = gr.Car(ghost, skin.warm < 0.6)
    car.rounds = 4
    car.clear = BELT_CLEAR      # the buckle is lifted back over a heavy belly
    Wh = cs.group_w(skin, Hips=1.0)
    bvh = _torso_bvh(skin, sobre)
    pts, nrm, rows = [], [], []
    for t in np.linspace(-math.pi, math.pi, BELT_STATIONS, endpoint=False):
        p, n = ps._trace_hull_point([bvh], ax, z, float(t))
        pts.append(p + n * BELT["ease"])
        nrm.append(n)
        edge = [ps._trace_hull_point([bvh], ax, z + s * 0.5 * BELT["w"], float(t)) for s in (-1, 1)]     # each edge on its own skin
        e = BELT["ease"]
        rows += [edge[0][0] + edge[0][1] * (e - 0.0004), edge[1][0] + edge[1][1] * (e - 0.0004),
                 edge[1][0] + edge[1][1] * (e + BELT["t"]), edge[0][0] + edge[0][1] * (e + BELT["t"])]
    pts, nrm = np.array(pts), np.array(nrm)
    out = nrm
    V = np.array(rows)
    F = [((4 * k + j, 4 * k + (j + 1) % 4, 4 * ((k + 1) % BELT_STATIONS) + (j + 1) % 4, 4 * ((k + 1) % BELT_STATIONS) + j), MAT["cuero"])
         for k in range(BELT_STATIONS) for j in range(4)]
    car.put(V, gr.face_out(F, V, np.repeat(out, 4, axis=0)), np.tile(Wh, (len(V), 1)))
    car.part_ranges = [(0, len(V), "cinto")]
    k0 = int(np.argmin(np.abs(np.linspace(-math.pi, math.pi, BELT_STATIONS, endpoint=False))))
    w, h, f, d = BELT["buckle"]
    buckle = ps.buckle_solid(w, h, f, d, ps.SILVER)
    buckle = (buckle[0], [(q, FROM_PEREGRINO.get(m, 0)) for q, m in buckle[1]])
    b0 = len(car.V)
    p_b = pts[k0] + nrm[k0] * (BELT["t"] + 0.0004)
    cs.solid(car, cs.at_frame(buckle, cs.frame_at(nrm[k0]), p_b), Wh, p_b)
    car.part_ranges.append((b0, len(car.V), "hebilla"))
    car.bind()
    car.colgante_ranges = []
    pz = Pieza("cinto", [ghost], [car], meas=CINTO_MEAS)
    Vp = car.place()
    tris = [(q[0], q[1], q[2]) for q, _, _, _ in car.f] + [(q[0], q[2], q[3]) for q, _, _, _ in car.f if len(q) > 3]
    pz.bvh, pz.z, pz.ax = BVHTree.FromPolygons([tuple(p) for p in Vp[:len(V)]], [t for t in tris if max(t) < len(V)]), z, ax
    return pz


# ---------------------------------------------------------------- Colgante

def _book():
    (v, f), dims = cs.prayer_book()
    return (v, [(q, FROM_CUSTODIA.get(m, 0)) for q, m in f]), dims


def _lantern():
    v, f = cs.brass_lantern()
    return (v, [(q, FROM_CUSTODIA.get(m, 0)) for q, m in f]), None


def _censer():
    v, f = cs.brass_censer()
    return (v, [(q, FROM_CUSTODIA.get(m, 0)) for q, m in f]), None


def _pouch():
    (v, f), _ = ps._medicine_pouch_solid(*ps.POUCH_SIZE)
    return (v, [(q, FROM_PEREGRINO.get(m, 0)) for q, m in f]), ps.POUCH_SIZE


def _scroll():
    v, f = ps._scroll_case_solid()
    return (v, [(q, FROM_PEREGRINO.get(m, 0)) for q, m in f]), None


# t: angle round the body (0 front, - her right hip); top/bot: heights of the item's top and reference bottom; out: hull clearance
# (top, bottom); off: item origin in its frame (side, up, out); ring: where its chain or straps meet it; part and colg: tags;
# k: share of the thigh in its weights; how: chain or strap loops. The first three are the Custodia's HANG_*, the others the Peregrino's.
KINDS = dict(
    libro=dict(t=cs.HANG_BOOK_T, top=cs.HANG_BOOK_TOP_Z, bot=cs.HANG_BOOK_BOT_Z, out=cs.HANG_BOOK_OUT, make=_book, k=HIP_SIDE,
               off=lambda d: (0.0, -d[1] / 2, d[2] / 2), ring=lambda d: (0.0, 0.001, d[2] / 2), part="libro", colg=1.0, how="chain"),
    farol=dict(t=cs.HANG_LAMP_T, top=cs.HANG_LAMP_TOP_Z, bot=cs.HANG_LAMP_BOT_Z, out=cs.HANG_LAMP_OUT, make=_lantern, k=0.18,
               off=lambda d: (0.0, 0.0, 0.0), ring=lambda d: (0.0, 0.0, 0.002), part="farol", colg=2.0, how="chain"),
    incensario=dict(t=cs.HANG_LAMP_T, top=cs.HANG_LAMP_TOP_Z, bot=cs.HANG_LAMP_BOT_Z, out=cs.HANG_LAMP_OUT, make=_censer, k=0.18,
                    off=lambda d: (0.0, 0.0, 0.0), ring=lambda d: (0.0, 0.0, 0.002), part="incensario", colg=2.0, how="chain"),
    bolsa=dict(t=ps.POUCH_T, top=ps.POUCH_TOP_Z, bot=ps.POUCH_TOP_Z - ps.POUCH_SIZE[1], out=(0.010, 0.012), make=_pouch, k=HIP_SIDE,
               off=lambda d: (0.0, 0.0, 0.0), ring=lambda d: (0.0, -0.004, 0.4 * d[2]), part="bolsa", colg=4.0, how="strap",
               x=(-0.26 * ps.POUCH_SIZE[0], 0.26 * ps.POUCH_SIZE[0])),
    estuche=dict(t=ps.SCROLL_T, top=ps.SCROLL_TOP_Z, bot=ps.SCROLL_TOP_Z - ps.SCROLL_L, out=(0.010, 0.012), make=_scroll, k=HIP_SIDE,
                 off=lambda d: (0.0, 0.0, 0.0), ring=lambda d: (0.0, -ps.SCROLL_STRAP_AT, 2 * ps.SCROLL_R + 0.002), part="estuche",
                 colg=2.0, how="strap", x=(-0.020, 0.020)),
)


def _attach(bvh, ax, z, t):
    """Point and outward normal of the host belt at angle t (peregrino._belt_attach on any host)."""
    d = np.array((math.sin(t), -math.cos(t), 0.0))
    hit = bvh.ray_cast(Vector((ax[0], ax[1], z)) + Vector(d) * 0.35, Vector(-d), 0.35)
    if hit[0] is not None:
        return np.array(hit[0]), cl.unit(np.array(hit[1]))
    loc, n, _, _ = bvh.find_nearest(Vector((ax[0], ax[1], z)) + Vector(d) * 0.14)
    return np.array(loc), cl.unit(np.array(n))


def colgante(ctx, kind, host, hm=None):
    """A hanging from the belt `host` (a Pieza with `bvh`): item as one rigid solid at the hip hull + its chain (stud on the belt,
    links to the item's ring) or two leather loops. Rests on the thigh when she sits (sentada.sit_rigid about the stud)."""
    S, skin = KINDS[kind], ctx.skin
    ghost = gu.Ghost(skin)
    car = gr.Car(ghost, skin.warm < 0.6)
    side_w = lambda k: cs.group_w(skin, Hips=1.0 - k, **{("LeftUpperLeg" if math.sin(S["t"]) > 0 else "RightUpperLeg"): k})   # noqa: E731
    car.part_ranges = []
    top, B = cs.hip_frame(hm or ctx.hm, S["t"], S["top"] + ctx.dz, S["bot"] + ctx.dz, *S["out"])
    item, dims = S["make"]()
    pc = top + B @ np.array(S["off"](dims))
    b0 = len(car.V)
    cs.solid(car, cs.at_frame(item, B, pc), side_w(S["k"]), pc)
    car.part_ranges.append((b0, len(car.V), S["part"]))
    ring = top + B @ np.array(S["ring"](dims))
    p_top, n_top = _attach(host.bvh, host.ax, host.z, S["t"])
    c0 = len(car.V)
    if S["how"] == "chain":
        pts = [p_top + n_top * HAND["top_off"] + (ring - p_top - n_top * HAND["top_off"]) * u for u in np.linspace(0.0, 1.0, HAND["chain"])]
        ps.links(car, skin, pts, [n_top] * len(pts), HAND["chain_scale"], W=side_w(0.12), node=pts[len(pts) // 2], mat=MAT["plata"])
        car.part_ranges.append((c0, len(car.V), "cadena"))
        a0 = len(car.V)
        stud = cs.stack([(0.0, cs.ngon(0.0040, 10)), (0.0022, cs.ngon(0.0026, 10))], MAT["plata"])
        p_stud = p_top + n_top * HAND["clear"]
        cs.solid(car, cs.at_frame(stud, cs.frame_at(n_top), p_stud), cs.group_w(skin, Hips=1.0), p_stud)
        car.part_ranges.append((a0, len(car.V), "ancla"))
    else:       # two flat loops from the belt to the item's top, one per x: a band of STRAP_W, HAND["strap_rows"] rows
        for x in S["x"]:
            a, c = p_top + B[:, 0] * x, ring + B[:, 0] * x
            rows = [a + (c - a) * u for u in np.linspace(0.0, 1.0, HAND["strap_rows"])]
            V = np.array([r + B[:, 0] * s * STRAP_W / 2 for r in rows for s in (-1, 1)])
            F = [((2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2), MAT["cuero2"]) for i in range(HAND["strap_rows"] - 1)]
            F += [(q[::-1], m) for q, m in F]
            s0 = len(car.V)
            car.put(V, F, np.tile(side_w(0.12), (len(V), 1)), nodes=gr.rigid(car, a, len(V)))
            car.part_ranges.append((s0, len(car.V), "correa"))
            car.part_ranges.append((s0, s0 + 2, "ancla"))       # its top row sits on the belt
    car.bind()
    car.colgante_ranges = [(b0, len(car.V), S["colg"])]
    meas = dict(COLG_MEAS, **{"GAP_MIN_MM@" + S["part"]: (COLG_REST_MM, ("sentada",)),          # sitting, the item lies on the thigh
                              "PEN_N@" + S["part"]: (COLG_SIT_PEN_N, ("sentada",))})           # ... and not in it nor in the forearm
    return Pieza("colgante_" + kind, [ghost], [car], meas=meas, hangs=[(b0, len(car.V), p_top)])


def _colgante(kind):
    def build(ctx):
        h = cinto(ctx)
        return [h, colgante(ctx, kind, h)]
    return build


# ---------------------------------------------------------------- Botas con rodillera / emblema (the Custodia's boots, the guard derived)

KNEE_F, FOOT_F = 0.5402, 0.0938     # m: her LowerLeg (knee) and Foot bone head heights: the boot's heights are hers from foot to knee, the man's are warped between his
KG_OVERLAP = 0.012                  # m: the knee guard starts this far under the shaft's top (derived from the boot, not a fixed height)
KG_TOP_GAP = 0.010                  # m: the guard's top edge stays this far under the knee joint (cs.KNEE_GUARD: z1 0.530 over the knee 0.5402)
KG_RADIUS_EASE = 0.0036             # m: radius over what is under it (max of skin and cuff); cs.KNEE_GUARD["ease"], the shell is 2.4 mm thick: 1.2 mm inside gap
CANA_HUECO_MAX_M_MM = 3.5           # mm: the man's (his `pesada` key widens the leg under a guard that is rigid on the bone: measured 3.4 abajo b100, 1.3 abajo b0; hers 1.7)
CANA_TOP_MARGIN = 0.005             # m: the test stops this far under the shaft's top edge (a rolled lip: a ray at its own height can pass over it on a heavier leg)
CANA_HUECO_MAX_MM = 3.0             # mm: the shaft-to-guard radius gap the bench allows every CANA_Z_STEP (TALLER 1, Botas)
EMB_H = cs.KNEE_GUARD["flame_h"]    # m: the flame emblem's height (the Custodia's knee flame)
EMB_THICK = 0.0028                  # m: cs.flame_solid's default: layers from -0.25 to +1 thick over the placing point
EMB_LIFT = 0.0010                   # m: the emblem's placing point over its host: its back layer (0.7 mm below) stays 0.3 mm over it
EMB_RELIEVE_MM = 2.6                # mm: the least the emblem stands out of its host (a real relief, not a decal)
EMB_GAP_MM = 1.0                    # mm: the most its nearest vertices float over the host
CS_MATS = {**FROM_CUSTODIA, cs.LEA2: MAT["cuero2"], cs.GOLD_TRIM: MAT["oro"]}


def leg_z(ctx):
    """(up, down): her heights from the foot to the knee -> the character's and back (identity, exactly, for her)."""
    if ctx.fem:
        return (lambda z: z), (lambda z: z)
    f, k = float(ctx.C.B["Foot"][2]), float(ctx.C.B["LowerLeg"][2])
    sc = (k - f) / (KNEE_F - FOOT_F)
    return (lambda z: f + (np.asarray(z) - FOOT_F) * sc), (lambda z: FOOT_F + (np.asarray(z) - f) / sc)


def cs_mats():
    b = bench_mats()
    return [b[CS_MATS.get(i, 0)] for i in range(40)]


def _guard(car, ctx, cuff, z0, z1, up):
    """The Custodia's knee guard (cs.knee_guards) with its heights given: a gold shell round the leg, 100 % LowerLeg, from z0 to z1 (her heights).
    Its radius is max(skin, cuff) + ease at every height (the skin alone above the cuff). Returns the parts it added to car.part_ranges."""
    S, skin, C, P0 = cs.KNEE_GUARD, ctx.skin, ctx.C, ctx.skin.P0
    z1_boot = float(up(cs.BOOT["z1"]))
    for side in (1, -1):
        gi = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        cuff_map = gu.leg_map(C, cuff.base[0], cuff.cl.T, float(up(0.41)), z1_boot + 0.005, side)
        bare_T = skin.T[(P0[skin.T][:, :, 0] * side > 0.0).all(1) & (skin.wleg[skin.T] > 0.55).all(1)]
        bare_map = gu.leg_map(C, P0, bare_T, float(up(0.43)), float(up(0.56)), side)
        nu, nv = 17, 11
        G, ctr = np.zeros((nu, nv, 3)), np.zeros((nu, nv, 3))
        for i, u in enumerate(np.linspace(-1.0, 1.0, nu)):
            a = side * S["span"] * u
            d = np.array((math.sin(a), -math.cos(a), 0.0))
            z_lo = float(up(z0)) + 0.010 * (u * u)
            z_hi = float(up(z1)) + S["tip"] * (1.0 - abs(u) ** 1.4)
            for j, v in enumerate(np.linspace(0.0, 1.0, nv)):
                z = z_lo + (z_hi - z_lo) * v
                ax_p, r_bare = bare_map(z, a)
                r_under = r_bare
                if z <= z1_boot + 0.004:
                    r_under = max(r_bare, cuff_map(min(z, z1_boot + 0.002), a)[1])
                ridge = S["ridge"] * max(0.0, 1.0 - abs(u) / 0.35) ** 1.3 * math.sin(math.pi * v)
                ctr[i, j] = np.array((ax_p[0], ax_p[1], z))
                G[i, j] = ctr[i, j] + d * (r_under + KG_RADIUS_EASE + ridge)
        N = gu.grid_normals(G)
        if ((G - ctr) * N).sum() < 0:
            N = -N
        V, F, _ = gu.shell(G, N, S["thick"], cs.GOLD, closed=False, inner=99)
        F = cs.gr_outward(F, V, np.vstack([N.reshape(-1, 3), -N.reshape(-1, 3)]))
        W = np.zeros((len(V), len(skin.groups)))
        W[:, gi] = 1.0
        k0 = len(car.V)
        car.put(V, F, W)
        car.part_ranges.append((k0, len(car.V), "knee_guard"))
        im, jm = nu // 2, nv // 2                       # the small flame at the guard's front centre, a rigid solid on the same bone
        p_f = G[im, jm] + N[im, jm] * 0.0005
        part = cs.at_frame(cs.flame_solid(S["flame_h"], 0.0026, cs.GOLD), cs.frame_at(N[im, jm]), p_f)
        k1 = len(car.V)
        car.knob(p_f, part[0], part[1], W[0])
        car.part_ranges.append((k1, len(car.V), "knee_flame"))


def botas_rodillera(ctx):
    """The Custodia's boots (cs.feet: leather shaft with its seam and crease, the folded cuff, the last with sole, heel and toe cap) with a gold
    knee guard DERIVED from them: it starts KG_OVERLAP under the shaft's top, its radius is max(skin, cuff) + ease at every height, it is 100 %
    LowerLeg and ends KG_TOP_GAP under the knee joint. The man's heights are warped between his foot and knee (`leg_z`). The bench measures
    the `hueco de caña` (CANA_HUECO_MM): the radius gap between shaft and guard every 1 cm."""
    from taller import tela
    skin, C = ctx.skin, ctx.C
    up, dn = leg_z(ctx)
    BT = cs.BOOT
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    F_ = C.B["Foot"]
    fold = cj.creases(lambda G: G[:, 2], ((float(up(0.185)), 0.026),), lambda G: cj.leg_ang(C, G))
    legx = lambda G: cl.lerp(F_[0], C.B["UpperLeg"][0], np.clip((G[:, 2] - F_[2]) / (C.B["UpperLeg"][2] - F_[2]), 0, 1))      # noqa: E731
    shaft = cj.layer(skin, C, cj.cut_legband(C, dict(z0=float(up(BT["z0"])), z1=float(up(BT["z1"])))), 0.0056, NP, trim=0, mats=(cs.LEA, cs.EDGE),
                     seams=[lambda G: np.abs(G[:, 0]) - legx(G)],
                     extra=lambda G: 0.7 * fold(G) + 0.0020 * (1 - cs.sst(0.150, 0.195, dn(G[:, 2]))))
    shaft.wall_mat, shaft.part_tag = cs.LEA, "shaft"
    cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=float(up(BT["cuff"] - 0.036)), z1=float(up(BT["z1"] + 0.004)))), 0.0102, NP, sharp=False,
                    trim=0.0050, mats=(cs.LEA2, cs.GOLD_TRIM), extra=lambda G: 0.0028 * (1 - cs.sst(0.41, 0.47, dn(G[:, 2]))))
    cuff.wall_mat, cuff.part_tag = cs.GOLD_TRIM, "boot_cuff"
    car, gold = gu.Carrier(ghost, skin.wleg > 0.5), gr.Car(ghost, skin.wleg > 0.5)
    gold.part_ranges = []
    z0 = BT["z1"] - KG_OVERLAP                          # her heights: shaft top - 12 mm .. the knee less the gap (the guard's own 'tip' rises over it)
    z1 = KNEE_F - KG_TOP_GAP - cs.KNEE_GUARD["tip"]
    _guard(gold, ctx, cuff, z0, z1, up)
    keep = (gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE, dict(gu.LAST))
    gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2 = cs.LEA, cs.GOLD, cs.GOLD, cs.EDGE
    gu.SOLE = dict(keep[4], heel=BT["heel"], back=BT["back"], arch=BT["arch"])
    if not ctx.fem:                                     # the last is hers: his foot is higher by the difference (placas.ajuste)
        dfoot = float(F_[2]) - FOOT_F
        gu.LAST.update(top=keep[5]["top"] + dfoot, pivot=(keep[5]["pivot"][0], keep[5]["pivot"][1] + dfoot))
    try:
        gu.last_boot(car, skin, C)
    finally:
        gu.LEATHER, gu.TRIM, gu.STEEL, gu.LEATHER2, gu.SOLE = keep[:5]
        gu.LAST.clear()
        gu.LAST.update(keep[5])
    car.part_tag = "boot"

    def cana(ob, ctx_, pz):
        ob["cana_z"] = (float(up(BT["z0"]) - up(BT["z1"])), -CANA_TOP_MARGIN)       # from the boot's foot (15 cm) up to the shaft's top (48 cm), her heights

    return [Pieza("botas_rodillera", [shaft, cuff, ghost], [car.bind(), gold.bind()], keys=tela.llaves(ctx), mats=cs_mats(), fam="cuero", layer_tags=[(shaft, "shaft"), (cuff, "boot_cuff")],
                  meas=dict(MEAS_RODILLERA if ctx.fem else {**MEAS_RODILLERA, **MEAS_RODILLERA_M}, CANA_HUECO_MM=(CANA_HUECO_MAX_MM if ctx.fem else CANA_HUECO_MAX_M_MM, ("abajo",))), post=[cana], ofrece={"rodilla": float(C.B["LowerLeg"][2])})]


def emblema(ctx):
    """A gold flame emblem (cs.flame_solid) standing out of a leather host: the Custodia's knee flame made a piece of its own. The host is the
    leather band of the shin (ribete_cana's), the flame sits on its front, one per leg, rigid on LowerLeg. Held to a REAL relief (RELIEVE_MM >= 2.6),
    to hug its host (GAP_MIN_MM <= 1) and it carries its own UV layer `emblema_uv` (the flame's face-on projection, 0..1 over its box)."""
    skin, C = ctx.skin, ctx.C
    up, _ = leg_z(ctx)
    NP = bf.vnormals(skin.P0, skin.T)
    ghost = gu.Ghost(skin)
    z0, z1 = float(up(ps.BOOT["z0"])), float(up(ps.BOOT["z1"]))
    host = cj.layer(skin, C, cj.cut_legband(C, dict(z0=z0, z1=z1)), 0.0056, NP, trim=0, mats=(MAT["cuero"], MAT["cuero2"]))
    host.wall_mat, host.part_tag = MAT["cuero2"], "cana"
    car = gr.Car(ghost, skin.wleg > 0.5)
    car.part_ranges, frames = [], []
    for side in (1, -1):
        gi = skin.groups.index(("Left" if side > 0 else "Right") + "LowerLeg")
        zm = 0.5 * (z0 + z1)
        ax, r = gu.leg_map(C, host.base[0], host.cl.T, z0, z1, side)(zm, 0.0)
        n = np.array((0.0, -1.0, 0.0))
        p = np.array((ax[0], ax[1], zm)) + n * (r + EMB_LIFT)
        B = cs.frame_at(n)
        part = cs.at_frame(cs.flame_solid(EMB_H, EMB_THICK, MAT["oro"]), B, p)
        W = np.zeros(len(skin.groups))
        W[gi] = 1.0
        k0 = len(car.V)
        car.knob(p, part[0], part[1], W)
        car.part_ranges.append((k0, len(car.V), "emblem"))
        frames.append((k0, len(car.V), B, p))

    def uv_propio(ob, ctx_, pz):
        """Own UV for the emblem: each flame's vertices on its face-on plane, scaled to its box; other loops stay at 0."""
        me = ob.data
        base = pz.at[id(car_d)]
        uv = np.zeros((len(me.vertices), 2))
        for a, b, B_, p_ in frames:
            ids = np.flatnonzero((pz.used >= base + a) & (pz.used < base + b))
            q = (np.array([me.vertices[k].co for k in ids]) - p_) @ B_[:, :2]
            lo, hi = q.min(0), q.max(0)
            uv[ids] = (q - lo) / np.maximum(hi - lo, 1e-9)
        layer = me.uv_layers.new(name="emblema_uv")
        loops = np.array([l.vertex_index for l in me.loops])
        layer.data.foreach_set("uv", uv[loops].ravel())
        ob["emblema_uv"] = 1

    car_d = car.bind()
    return [Pieza("emblema", [host, ghost], [car_d], keys=True, fam="cuero", post=[uv_propio], layer_tags=[(host, "cana")],
                  meas=dict(MEAS_EMBLEMA if ctx.fem else {**MEAS_EMBLEMA, **MEAS_EMBLEMA_M}, **{"RELIEVE_MM@emblem": EMB_RELIEVE_MM, "GAP_MIN_MM@emblem": EMB_GAP_MM}), ofrece={"emblema": 1.0})]


# Each held to what its own build measures (max over the six poses) + 20 % (TALLER 7e); the man's are his whole set where they differ.
MEAS_RODILLERA = {"PEN_N": 5, "PEN_MM": 2.2, "GAP_MAX_MM": 42, "GAP_P90_MM": 12.9, "CERCA_N": 0}          # measured f: PEN 4/1.8 GAP max 34.3 p90 10.7 CERCA 0
MEAS_RODILLERA_M = {"PEN_N": 93, "PEN_MM": 8.7, "GAP_MAX_MM": 45, "GAP_P90_MM": 13.4, "ESTIRA_P90": 32, "ESTIRA_P95": 5.3}   # measured m: PEN 77/7.2 GAP max 37.4 p90 11.1 ESTIRA 25.9/4.4
MEAS_EMBLEMA = {"PEN_N": 4, "PEN_MM": 1.8, "GAP_MAX_MM": 9, "GAP_P90_MM": 7.1, "CERCA_N": 0}              # measured f: PEN 2/1.5 GAP max 7.0 p90 5.9; GAP_MIN@emblem 0.10, RELIEVE@emblem 4.14
MEAS_EMBLEMA_M = {"PEN_N": 4, "PEN_MM": 2.3, "ESTIRA_P90": 33, "ESTIRA_P95": 1.4}                           # measured m: PEN 2/1.9 ESTIRA 26.7/1.1


# ---------------------------------------------------------------- Medallon (a gold flame medallion on a chain round the neck)

# Heights are below the man's or woman's own Neck bone head (C.B["Neck"]): the chain runs from the collar's sides down to the sternum.
MED_TOP_DROP = 0.012        # m: the chain's ends under the neck head, at the collar's sides
MED_BOT_DROP = 0.150        # m: the chain's lowest point under the neck head (mid sternum, over the pec line)
MED_HALF_W = 0.058          # m: half the chain's width at its ends (the collar's sides)
MED_CHAIN_N = 24            # points along the chain
MED_CHAIN_SCALE = ps.BOOK_CHAIN_SCALE     # the hangings' fine links
MED_CLEAR = 0.0030          # m: chain and disc over the host cloth
MED_R = 0.019               # m: the disc's radius
MED_THICK = 0.0035          # m: the disc's thickness (a rolled rim on its front)
MED_RIM = 0.80              # the front face's share of the radius (the rest is the rolled rim)
MED_FLAME_H = 0.026         # m: the gold flame standing on the disc (cs.flame_solid)
MED_FLAME_THICK = 0.0022    # m: its relief over the disc's front
MED_RAY_FROM = 0.50         # m: the rays onto the host start this far in front
MED_KEEP = 0.030            # m: Car.clear: in every body shape the medallion keeps its rest height over the skin (up to this)
MED_SEG = 28                # the disc's outline points


def medallon(ctx, host):
    """A gold disc with a raised flame hanging on a fine gold chain round the neck, laid on the front of `host` (a bodice layer: its rest
    shell, ray-cast from the front) and rigid on the upper chest. Only where nothing covers the upper chest (no mozzetta)."""
    skin, C = ctx.skin, ctx.C
    ghost = gu.Ghost(skin)
    G, T = np.asarray(host.base[0]), np.asarray(host.cl.T)
    bvh = BVHTree.FromPolygons([tuple(p) for p in G], [tuple(t) for t in T])
    zn = float(C.B["Neck"][2])
    z_top, z_bot = zn - MED_TOP_DROP, zn - MED_BOT_DROP

    def front(x, z):
        hit = bvh.ray_cast(Vector((x, -MED_RAY_FROM, z)), Vector((0.0, 1.0, 0.0)), 2 * MED_RAY_FROM)
        assert hit[0] is not None, "medallon: the host has no front at x %.3f z %.3f" % (x, z)
        n = cl.unit(np.array(hit[1]))
        return np.array(hit[0]) + n * MED_CLEAR, n

    car = gr.Car(ghost, skin.warm < 0.6)
    car.clear, car.part_ranges = MED_KEEP, []
    W = cs.group_w(skin, UpperChest=1.0)
    us = np.linspace(-1.0, 1.0, MED_CHAIN_N)
    pts, nrm = zip(*[front(MED_HALF_W * u, z_bot + (z_top - z_bot) * u * u) for u in us])
    c0 = len(car.V)
    ps.links(car, skin, list(pts), list(nrm), MED_CHAIN_SCALE, W=W, node=pts[len(pts) // 2], mat=MAT["oro"])
    car.part_ranges.append((c0, len(car.V), "medal_chain"))
    pc, n = front(0.0, z_bot - MED_R)
    ring = cs.ngon(MED_R, MED_SEG)
    disc = cs.stack([(0.0, ring * 0.94), (0.4 * MED_THICK, ring), (MED_THICK, ring * MED_RIM)], MAT["oro"])
    fl = cs.flame_solid(MED_FLAME_H, MED_FLAME_THICK, MAT["oro"])
    part = cs.join([disc, cs.shift(fl, (0.0, 0.0, MED_THICK))])
    m0 = len(car.V)
    cs.solid(car, cs.at_frame(part, cs.frame_at(n), pc), W, pc)
    car.part_ranges.append((m0, len(car.V), "medallion"))
    return Pieza("medallon", [ghost], [car.bind()], meas={})


# ---------------------------------------------------------------- Kit: several pieces into one object (TALLER 7f)

def bvh_de(F):
    """(BVH, triangles) of a free-standing sheet's rest geometry (a cj.Free: V and quad faces): what hangings and the cord rest on."""
    tris = [(q[0], q[1], q[2]) for q, _, _, _ in F.f] + [(q[0], q[2], q[3]) for q, _, _, _ in F.f if len(q) > 3]
    return BVHTree.FromPolygons([tuple(p) for p in F.V], tris), tris


def remapear(pz, tabla):
    """Face material ids of a Pieza renumbered by {old: new}: the library's bench ids (MAT) or a source set's to the target set's."""
    for L in pz.layers:
        if getattr(L, "mat", None) is not None and len(L.mat):
            L.mat = np.array([tabla.get(int(m), int(m)) for m in L.mat])
        if getattr(L, "wall_mat", None) is not None:
            L.wall_mat = tabla.get(int(L.wall_mat), int(L.wall_mat))
    for D in pz.decos:
        if getattr(D, "f", None):
            D.f = [(q, tabla.get(int(m), int(m)), r, s) for q, m, r, s in D.f]


def unir(name, pzs, tabla=None, mats=None):
    """One Pieza out of several that share a host: layers once (by identity), decos in order, hangs rebased to the merged first deco, the
    source globals of every wrap held together, the first `sit`, the loosest of each limit. `tabla`: {bench id: set id} for the pieces
    that carry no material table of their own (cinto, colgantes, cordon): all ids of the merged object are then the set's."""
    layers, decos, hangs, tags, wraps, post, meas = [], [], [], [], [], [], {}
    for pz in pzs:
        if tabla and pz.mats is None:
            remapear(pz, tabla)
        layers += [L for L in pz.layers if all(L is not x for x in layers)]
        off = sum(len(D.v) for D in decos if D.v)
        hangs += [(a + off, b + off, anc) for a, b, anc in pz.hangs]
        decos += pz.decos
        tags += [(L, t) for L, t in pz.layer_tags if all(L is not x for x, _ in tags)]
        wraps += [pz.wrap] if pz.wrap else []
        post += pz.post
        for k, (lim, poses) in pz.meas.items():
            old = meas.get(k)
            meas[k] = (lim if old is None else (max(old[0], lim) if lim is not None and old[0] is not None else None), poses)
    sit = next((pz.sit for pz in pzs if pz.sit), None)

    @contextlib.contextmanager
    def wrap():
        with contextlib.ExitStack() as st:
            for w in wraps:
                st.enter_context(w())
            yield
    from taller import medidas as md            # a rule only some of the pieces declare: the others are held to the family's, so the merged limit is not tighter than that
    for k in meas:
        if sum(k in pz.meas for pz in pzs) < len(pzs) and md.lim(k.split("@")[0], "tela", k) is not None and meas[k][0] is not None:
            meas[k] = (max(meas[k][0], md.lim(k.split("@")[0], "tela", k)), meas[k][1])
    out = Pieza(name, layers, decos, meas={k: v[0] for k, v in meas.items()}, hangs=hangs, sit=sit, mats=mats or next((pz.mats for pz in pzs if pz.mats), None),
                layer_tags=tags, wrap=wrap if wraps else None, keys=pzs[0].keys, post=post, fam=pzs[0].fam,
                sit_over=next((pz.sit_over for pz in pzs if pz.sit_over), None))
    out.meas.update({k: v for k, v in meas.items()})
    return out


# ---------------------------------------------------------------- Cordon (the Peregrino's white-and-silver cord)

CORD_BEAD_AT = 0.86                  # her metres: height of the silver bead on the first tail (ps.CORD_BEAD_Z)
CORD_LIFT = 0.0012                   # m: the tails' axis over the skirt's outer face besides their radius (the resting contact, ps.SKIRT_CONTACT)
CORD_RAY_FROM = 0.60                 # m: the tails' rays start this far in front of the body
CORD_REST_ON = "muslo"               # what the tails lie on when seated


def cordon(ctx, cinto, falda):
    """The Peregrino's cord (ps.waist_cord, rebuilt on the library's belt and skirt): a white knot with two silver bands on the belt at the
    left front and two white-and-silver twisted tails with a tassel each (the first with a silver bead) down over the skirt to mid-thigh. The
    tails are found by rays on the rest skirt (`falda.bvh`), one rigid hanging from the knot: when she sits the sit_rigid turn lays them on the thigh."""
    skin, dz = ctx.skin, ctx.dz
    ghost = gu.Ghost(skin)
    car = gr.Car(ghost, skin.warm < 0.6)
    car.part_ranges = []
    Wh = cs.group_w(skin, Hips=1.0)
    zb = cinto.z
    hit = cinto.bvh.ray_cast(Vector((ps.CORD_X, -CORD_RAY_FROM, zb)), Vector((0.0, 1.0, 0.0)), 2 * CORD_RAY_FROM)
    p_k, n_k = np.array(hit[0]), cl.unit(np.array(hit[1]))
    kd, kc, kh = ps.CORD_KNOT
    prof = ((0.0, 0.80), (0.35, 1.0), (0.70, 0.90), (1.0, 0.45))
    ring = lambda f: ps.ngon(1.0, 12) * np.array((0.5 * kd * f, 0.5 * kc * f))     # noqa: E731
    knot = [ps.stack([(kh * h, ring(f)) for h, f in prof], MAT["tela"])]
    for h_b in ps.CORD_KNOT_BANDS:
        f = float(np.interp(h_b, [q[0] for q in prof], [q[1] for q in prof])) * 1.05
        knot.append(ps.stack([(kh * h_b, ring(f)), (kh * h_b + ps.CORD_KNOT_BAND_H, ring(f))], MAT["hilo"]))
    b0 = len(car.V)
    cs.solid(car, cs.at_frame(ps.join(knot), cs.frame_at(n_k), p_k + n_k * 0.0004), Wh, p_k)
    car.part_ranges.append((b0, len(car.V), "cord"))
    t0 = len(car.V)
    z_top = zb - ps.CORD_START_DROP
    for n_tail, (x_end, z_end) in enumerate(ps.CORD_TAILS):
        z_end += dz
        n_st = max(int(round((z_top - z_end) / ps.CORD_STEP)), 4)
        v_s = np.linspace(0.0, 1.0, n_st + 1)
        zs = np.concatenate([z_top + (z_end - z_top) * v_s, z_end - ps.CORD_STEP * np.arange(1, 4)])
        xs = np.concatenate([ps.CORD_X + (x_end - ps.CORD_X) * v_s, np.full(3, x_end)])
        rad = np.full(len(zs), ps.CORD_R)
        bead = np.zeros(len(zs), bool)
        if n_tail == 0:
            k_b = int(np.argmin(np.abs(zs - (CORD_BEAD_AT + dz))))
            bead[k_b - 1:k_b + 2] = True
            rad[k_b - 1:k_b + 2] = ps.CORD_BEAD_R * np.array((0.8, 1.0, 0.8))
        rad[-3:] = ps.CORD_TASSEL_HEAD_R * np.array((0.8, 1.0, 0.55))
        P = []
        for x, z in zip(xs, zs):
            h = falda.bvh.ray_cast(Vector((float(x), -CORD_RAY_FROM, float(z))), Vector((0.0, 1.0, 0.0)), 2 * CORD_RAY_FROM)
            P.append(np.array(h[0]) + cl.unit(np.array(h[1])) * (ps.CORD_R + CORD_LIFT) if h[0] is not None else np.array((x, -0.2, z)))
        P = np.array(P)
        r_of = lambda v, rad=rad: float(np.interp(v, np.linspace(0.0, 1.0, len(rad)), rad))      # noqa: E731
        V, F, out = gr.tube(P, r_of, ps.CORD_SIDES, cap=False)
        F_mat = []
        for q in F:
            k, i = q[0] // ps.CORD_SIDES, q[0] % ps.CORD_SIDES
            m = MAT["plata"] if (bead[k] or bead[k + 1]) else (MAT["tela"] if (i + k) % ps.CORD_SIDES < ps.CORD_SIDES // 2 else MAT["hilo"])
            F_mat.append((q, m))
        F_mat = gr.face_out(F_mat, V, out)
        up = cl.unit(P[-4] - P[-1])
        side = cl.unit(np.cross(up, n_k))
        top = P[-1] - up * 0.5 * ps.CORD_STEP
        sv, sf = [], []
        for k_s, x_s in enumerate(np.linspace(-1.0, 1.0, ps.CORD_TASSEL_STRANDS)):
            b = len(V) + len(sv)
            for fx, fy in ((-0.5, 0.0), (0.5, 0.0), (0.5, -ps.CORD_TASSEL_LEN), (-0.5, -ps.CORD_TASSEL_LEN)):
                spread = 1.0 + ps.CORD_TASSEL_SPREAD * (-fy / ps.CORD_TASSEL_LEN)
                sv.append(top + side * (x_s * 0.5 * ps.CORD_TASSEL_HEAD_R * 1.6 * spread + fx * ps.CORD_TASSEL_STRAND_W) + up * fy)
            m = MAT["tela"] if k_s % 2 == 0 else MAT["hilo"]
            sf += [((b, b + 1, b + 2, b + 3), m), ((b + 3, b + 2, b + 1, b), m)]
        V_all = np.vstack([V, np.array(sv)])
        a0 = len(car.V)
        car.put(V_all, F_mat + sf, np.tile(Wh, (len(V_all), 1)), nodes=gr.rigid(car, p_k, len(V_all)))
        car.part_ranges += [(a0, a0 + len(V), "cord"), (a0 + len(V), a0 + len(V_all), "tassel")]
    car.bind()
    car.colgante_ranges = [(t0, len(car.V), 3.0)]
    return Pieza("cordon", [ghost], [car], meas=COLG_MEAS, hangs=[(t0, len(car.V), p_k)])


PIEZAS = dict(cinto=lambda ctx: [cinto(ctx)], ribete_falda=ribete_falda, ribete_cana=ribete_cana, botas_rodillera=botas_rodillera, emblema=emblema,
              **{"colgante_" + k: _colgante(k) for k in KINDS})
FAMILIAS = dict(ribete=("ribete_falda", "ribete_cana"), cinto=("cinto",), colgante=tuple("colgante_" + k for k in KINDS),
                botas_rodillera=("botas_rodillera",), emblema=("emblema",))


# ---------------------------------------------------------------- Sobre el cuerpo (the man's `pesada` keys)

SOBRE_CLEAR_M = 0.002        # m: a vertex that the heavy keys sink into the skin comes back out to this far over it
SOBRE_CLEAR_TOP_M = 0.008      # m: the same for the parts that lie over the bodice (SOBRE_ENCIMA): their large triangles cut the shoulder's bulge at 2 mm
SOBRE_SMOOTH = 6            # relaxation rounds of the mantle's push
SOBRE_ROUNDS = 4            # passes over the two skins per vertex
SOBRE_POSES = ("abajo", "guardia")      # the poses the correction is measured in (the arms-down idle, and the raised guard: both crush the armpit)
SOBRE_ENCIMA = (("cape", "moz_trim", "stole"),)      # groups of parts that lie over the bodice
SOBRE_ENCIMA_NEAR_M = 0.03   # m: how far from the bodice the layering is looked for
SOBRE_MAX_M = 0.03           # m: the most a vertex is moved (deeper is the armpit under the arm, hidden)
# author 2026-12-07: «arregla los bultos del pecho en gordo y musculoso, y los brazos traspasan la tela». The bodice was pushed out of the ARM
# too, and in `guardia` the upper arm crosses the chest: round lumps of the arm's shape stayed in the key. Only what dresses the arm comes out
# of the arm; and the sleeves get the mantle's room and smoothing (2 mm per vertex left the arm through their large triangles).
SOBRE_BRAZO = ("sleeve", "sleeve_band", "sleeve_armlet", "wrist_band")      # what dresses the arm
SOBRE_DEL_BRAZO = SOBRE_BRAZO + ("cape", "moz_trim", "moz_buttons")          # what comes out of the arm skin (the mozzetta over the deltoid)
# A piece hung over another object's cloth (encima_de: the tabard over the habit): pushed out of it in the rest, in pesada and seated
ENCIMA_CLEAR_M = 0.004       # m: how far over the cloth under it a vertex is laid
ENCIMA_NEAR_M = 0.06         # m: how far the cloth under it is looked for
ENCIMA_PAR_M = 0.004         # m: the vertices this close (the sheet's two faces) share the largest push
ENCIMA_SPREAD = 4            # rounds that spread each push to the neighbours (it never shrinks)
ENCIMA_TOMAS = (("abajo", 0, None), ("abajo", 70, "Weight_Heavy"), ("abajo", 100, "Muscle_High"), ("sentada", 0, "Sentada"))   # pose, bar, key written (None: all, the rest); the man's 70 fat, 100 muscular


def sobre_cuerpo(ob, ctx, solo=None):
    """The man's heavy keys (Weight_Heavy + Muscle_High, his bust 100) on a built cloth piece: what the keys sink into the skin comes back out over it,
    measured in SOBRE_POSES. The keys come from the source shells, which follow the woman's bust and not a man's deltoid: shoulders poked through the
    mozzetta and the sleeve tops sank 6-8 cm into the chest. The push is measured on the posed skin (bare and arms, parity as the bench), capped at
    SOBRE_MAX_M a vertex (the armpit of raised arms is deeper and hidden), and written back into the last heavy key (the sum of both keys is what
    pesada shows). `solo`: only the vertices of these parts move (a second pass after `montar`). Returns how many vertices moved."""
    from taller import contexto, medidas as md
    me = ob.data
    if ctx.fem or not me.shape_keys:
        return 0
    kb = me.shape_keys.key_blocks
    n = 0
    for b, mix in contexto.EXTREMOS_M.items():          # each extreme (fat, muscular) on its own key
        keys = [k for k in mix if k in kb]
        if keys:
            n += _sobre_clave(ob, ctx, b, keys, solo)
    return n


def _sobre_clave(ob, ctx, b, keys, solo=None):
    """sobre_cuerpo for one extreme: bar b of the man (ctx.bust) whose keys are `keys`; written into the last of them."""
    from taller import medidas as md
    me = ob.data
    kb = me.shape_keys.key_blocks
    V0 = np.array([v.co for v in kb[0].data])
    Q = V0 + sum(np.array([v.co for v in kb[k].data]) - V0 for k in keys)
    Q0 = Q.copy()
    W = np.zeros((len(V0), len(ob.vertex_groups)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    part = np.zeros(len(V0), np.float32)
    me.attributes["parte"].data.foreach_get("value", part)
    part = np.round(part).astype(int)
    top_i = np.isin(part, [PART_ID[t] for g in SOBRE_ENCIMA for t in g])
    soft = top_i | np.isin(part, [PART_ID[t] for t in SOBRE_BRAZO])
    arm_ok = np.isin(part, [PART_ID[t] for t in SOBRE_DEL_BRAZO])
    keep = np.isin(part, [PART_ID[t] for t in solo]) if solo else np.ones(len(V0), bool)
    c = np.where(soft, SOBRE_CLEAR_TOP_M, SOBRE_CLEAR_M)       # per vertex: the mantle's and sleeves' coarse triangles need more room than the cloth
    E = np.array([e.vertices[:] for e in me.edges])
    E = E[soft[E].all(1)]
    ea, eb = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
    deg = np.maximum(np.bincount(ea, minlength=len(V0)), 1)
    moved = np.zeros(len(V0), bool)
    for pose in SOBRE_POSES:
        ctx.set_pose(pose, b)
        M = gu.bone_mats(ctx.rig, [g.name for g in ob.vertex_groups])
        P = sentada.pose_v(Q, W, M)
        P_in = P.copy()
        co, po, nr = md.snap(ctx.body)
        skin, arms, _ = md.body_faces(ctx.body)
        bare, arm = md.bvh_of(co, po, np.nonzero(skin & (arms < 0.5))[0]), md.bvh_of(co, po, np.nonzero(skin & (arms > md.PURE_ARM))[0])
        for i, p in enumerate(P):
            v, hit = Vector(p), False
            for _ in range(SOBRE_ROUNDS):       # out of the arm can be into the chest at the armpit: until neither holds it
                again = False
                for (bv, idx), near, parity in ((bare, md.NEAR, True), (arm, md.ARM_NEAR, False)):
                    if not parity and not arm_ok[i]:
                        continue
                    loc, _, fi, _ = bv.find_nearest(v, near)
                    if loc is None:
                        continue
                    n = Vector(nr[idx[fi]])
                    d = (v - loc).dot(n)
                    if d < (c[i] * 0.5 if soft[i] else -md.SINK) and (d >= 0 or not parity or md.below(bv, v)):
                        v, again, hit = loc + n * c[i], True, True
                if not again:
                    break
            if hit and (v - Vector(p)).length <= SOBRE_MAX_M:
                P[i] = np.array(v)
                moved[i] = True
        for top in SOBRE_ENCIMA:            # the mantle and the stole lie over the bodice, never behind it (blue patches through the white at the shoulders)
            host, mine = PART_ID["bodice"], np.isin(part, [PART_ID[t] for t in top])
            tris = [f for f in me.polygons if all(part[v] == host for v in f.vertices)]
            if not mine.any() or not tris:
                continue
            bv = BVHTree.FromPolygons(P.tolist(), [tuple(f.vertices) for f in tris])
            nb = np.array([np.cross(P[f.vertices[1]] - P[f.vertices[0]], P[f.vertices[2]] - P[f.vertices[0]]) for f in tris])
            nb /= np.maximum(np.linalg.norm(nb, axis=1, keepdims=True), 1e-12)
            for i in np.flatnonzero(mine):
                loc, _, fi, _ = bv.find_nearest(Vector(P[i]), SOBRE_ENCIMA_NEAR_M)
                if loc is not None:
                    d = float((P[i] - np.array(loc)) @ nb[fi])
                    if d < c[i] * 0.5:
                        P[i] = np.array(loc) + nb[fi] * c[i]
                        moved[i] = True
        D = np.where(keep[:, None], P - P_in, 0.0)          # the mantle's pushes follow the surface, not each vertex's nearest face: the field is smoothed over its edges
        for _ in range(SOBRE_SMOOTH):
            m = np.stack([np.bincount(ea, D[eb, k], len(D)) for k in range(3)], 1) / deg[:, None]
            grow = (soft & ~top_i & (np.linalg.norm(m, axis=1) > np.linalg.norm(D, axis=1)))[:, None]     # sleeves: spread, never shrink
            D = np.where(top_i[:, None], 0.5 * D + 0.5 * m, np.where(grow, m, D))
        P = P_in + D
        moved |= np.abs(D).max(1) > 0
        Q = np.where(moved[:, None], gu.unpose(P, W, M), Q)
    k = kb[keys[-1]]
    cur = np.array([x.co for x in k.data])
    k.data.foreach_set("co", (cur + (Q - Q0)).ravel())
    for x in kb[1:]:
        x.value = 0.0
    print("SOBRE_CUERPO %s %s: %d vertices" % (ob.name, "+".join(keys), int(moved.sum())))
    return int(moved.sum())


MONTA_K = 8                 # host vertices whose key deltas a riding vertex takes (inverse distance)


def montar(ob, partes, partes_host, ctx):
    """The man's extreme keys (contexto.EXTREMOS_M) of the `partes` of `ob` remade from the `partes_host` they lie on: each vertex takes the
    mean key delta of its MONTA_K nearest host vertices at rest, so it keeps its rest height over the host in every extreme. The stole and the
    mozzetta did not follow the bodice when it grew (white through the stole, a torn mozzetta hem). Run after sobre_cuerpo (the host's keys are
    final); encima_de after it. Returns how many vertices were remade."""
    from taller import contexto
    me = ob.data
    if ctx.fem or not me.shape_keys:
        return 0
    part = np.zeros(len(me.vertices), np.float32)
    me.attributes["parte"].data.foreach_get("value", part)
    part = np.round(part).astype(int)
    sel = np.flatnonzero(np.isin(part, [PART_ID[t] for t in partes]))
    host = np.flatnonzero(np.isin(part, [PART_ID[t] for t in partes_host]))
    if not len(sel) or not len(host):
        return 0
    kb = me.shape_keys.key_blocks
    V0 = np.array([v.co for v in kb[0].data])
    kd = KDTree(len(host))
    for i, h in enumerate(host):
        kd.insert(V0[h], i)
    kd.balance()
    near = [kd.find_n(Vector(V0[i]), MONTA_K) for i in sel]
    idx = host[np.array([[j for _, j, _ in n] for n in near])]
    w = 1.0 / (np.array([[dd for _, _, dd in n] for n in near]) + 1e-4)
    w /= w.sum(1, keepdims=True)
    for name in sorted({k for mix in contexto.EXTREMOS_M.values() for k in mix}):
        if name not in kb:
            continue
        co = np.array([v.co for v in kb[name].data])
        co[sel] = V0[sel] + np.einsum("nk,nkj->nj", w, (co - V0)[idx])
        kb[name].data.foreach_set("co", co.ravel())
    print("MONTAR %s %s sobre %s: %d vertices" % (ob.name, "+".join(partes), "+".join(partes_host), len(sel)))
    return len(sel)


def _mezcla(ob):
    """Rest positions of `ob` with its shape keys as they are set now (relative keys: basis + value x delta)."""
    kb = ob.data.shape_keys.key_blocks if ob.data.shape_keys else None
    V0 = np.array([v.co for v in (kb[0].data if kb else ob.data.vertices)])
    if not kb:
        return V0
    return V0 + sum(k.value * (np.array([v.co for v in k.data]) - V0) for k in kb[1:] if k.value > 0)


def _pesos(ob):
    W = np.zeros((len(ob.data.vertices), len(ob.vertex_groups)))
    for v in ob.data.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    return W


def encima_de(ob, partes, base, partes_base, ctx, clear=ENCIMA_CLEAR_M):
    """Lay the `partes` of `ob` over the `partes_base` cloth of another object `base` (the tabard over the habit: two objects whose keys do not
    know each other). In each ENCIMA_TOMAS pose the posed vertices within ENCIMA_NEAR_M of the base cloth and less than `clear` over it (the
    side away from the body) go out to `clear`; the push is spread to the neighbours and written, unposed, into the rest (all keys), the last
    heavy key or `Sentada`. Returns how many vertices moved."""
    from taller import contexto, medidas as md
    me, mb = ob.data, base.data

    def parts_of(o):
        a = np.zeros(len(o.data.vertices), np.float32)
        o.data.attributes["parte"].data.foreach_get("value", a)
        return np.round(a).astype(int)
    sel = np.isin(parts_of(ob), [PART_ID[t] for t in partes])
    pb = np.isin(parts_of(base), [PART_ID[t] for t in partes_base])
    tris = [tuple(f.vertices) for f in mb.polygons if pb[list(f.vertices)].all()]
    if not sel.any() or not tris:
        return 0
    E = np.array([e.vertices[:] for e in me.edges])
    E = E[sel[E].all(1)]
    ea, eb = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]])
    deg = np.maximum(np.bincount(ea, minlength=len(sel)), 1)
    Wt, Wb = _pesos(ob), _pesos(base)
    kb = me.shape_keys.key_blocks
    moved = np.zeros(len(sel), bool)
    for pose, b, key in ENCIMA_TOMAS:
        target = [key] if key else None
        if key and not (target and target[0] in kb):
            continue
        ctx.set_pose(pose, b)
        Mt = gu.bone_mats(ctx.rig, [g.name for g in ob.vertex_groups])
        Mb = gu.bone_mats(ctx.rig, [g.name for g in base.vertex_groups])
        Qt = _mezcla(ob)
        Pt, Pb = sentada.pose_v(Qt, Wt, Mt), sentada.pose_v(_mezcla(base), Wb, Mb)
        bv = BVHTree.FromPolygons(Pb.tolist(), tris)
        nb = np.array([np.cross(Pb[t[1]] - Pb[t[0]], Pb[t[2]] - Pb[t[0]]) for t in tris])
        nb /= np.maximum(np.linalg.norm(nb, axis=1, keepdims=True), 1e-12)
        co, po, _ = md.snap(ctx.body)
        skin, _, _ = md.body_faces(ctx.body)
        body, idx = md.bvh_of(co, po, np.nonzero(skin)[0])
        D = np.zeros_like(Pt)
        for i in np.flatnonzero(sel):
            loc, _, fi, _ = bv.find_nearest(Vector(Pt[i]), ENCIMA_NEAR_M)
            if loc is None:
                continue
            n = nb[fi]
            bl = body.find_nearest(loc, 0.5)[0]
            if bl is not None and float(n @ (np.array(loc) - np.array(bl))) < 0:
                n = -n                      # away from the body
            d = float((Pt[i] - np.array(loc)) @ n)
            if d < clear:
                D[i] = np.array(loc) + n * clear - Pt[i]
        if np.any(D):                       # a two-sided sheet: both faces of a spot take the same push (else they land together and flicker)
            kd = KDTree(len(Pt))
            for i in np.flatnonzero(sel):
                kd.insert(Pt[i], int(i))
            kd.balance()
            L = np.linalg.norm(D, axis=1)
            D2 = D.copy()
            for i in np.flatnonzero(sel):
                j = max((j for _, j, _ in kd.find_range(Pt[i], ENCIMA_PAR_M)), key=lambda j: L[j])
                D2[i] = D[j]
            D = D2
        for _ in range(ENCIMA_SPREAD):
            m = np.stack([np.bincount(ea, D[eb, k], len(D)) for k in range(3)], 1) / deg[:, None]
            D = np.where((sel & (np.linalg.norm(m, axis=1) > np.linalg.norm(D, axis=1)))[:, None], m, D)
        hit = np.linalg.norm(D, axis=1) > 1e-5
        if not hit.any():
            print("ENCIMA %s %s b%d: 0" % (ob.name, pose, b))
            continue
        dR = np.where(hit[:, None], gu.unpose(Pt + D, Wt, Mt) - Qt, 0.0)
        for k in (kb if target is None else [kb[t] for t in target]):
            cur = np.array([x.co for x in k.data])
            k.data.foreach_set("co", (cur + dR).ravel())
        moved |= hit
        print("ENCIMA %s %s b%d: %d vertices, max %.1f mm" % (ob.name, pose, b, int(hit.sum()), 1000 * float(np.linalg.norm(D, axis=1).max())))
    ctx.set_pose("abajo", 0)
    return int(moved.sum())

