"""Bench measures (TALLER.md 1 and 3). Every measure runs on one posed state of a built kit:

  PEN     piece vertices more than PEN_DEPTH behind the skin (body without arms, arms) or inside another plate piece
          (counted on pinned vertices; the `libre` ones that Unity Cloth pushes off are reported apart: PEN_LIBRE)
  GAP     distance of the pinned vertices to their support (skin or another part): max / median / p90 / closest, mm
  PIEL    skin through cloth: a hole of bare skin in a covering cloth piece that no rim part outlines (keyholes, necklines)
  CERCA   islands with nothing within SUPPORT: plates that "fly"
  ESTIRA  edge stretch p90 (%) and dihedral change p95 (deg) in the zone the bust moves, against the same pose at bust 0
  FORMA   tiras (components, seated edge stretch), solapa (faces up, off the skin), borde (contour roughness),
          tabla (sagitta of the middle column)

The geometry primitives (snap .. body_faces) are copied from calidad.py unchanged.
"""
import json

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

# ---- thresholds: one dict. A value is a number or {family: number}; a key "RULE@part" overrides the rule for that part.
# Families: tela (the piece has `libre`) and placas (anything rigid, the default). Calibrated on the approved Custodia
# (2026-12-06; max over abajo, paso, sentada, guardia, abajo b100, guardia b100) with ~15-25 % room; "(prop.)" = TALLER.md
# proposal, no kit to measure it on yet. Where the TALLER aim is stricter than the approved kit, the aim is in the comment.
LIMITES = {
    "PEN_N": {"tela": 1200, "placas": 1300, "placas_h": 900, "cuero": 4620},   # tela: approved 935 (bodice armpit + hanging parts), seated without the Sentada key 1694
                                                    # placas: approved Knight kit 1084 (tassets seated, the lightened mesh; chest 861 at b100), +20 %
                                                    # cuero: approved 3846 (cuero_ligero_m_s0 trousers seated: 3.700 of them inside the boots that cover them), +20 %;
                                                    # the woman's jerkin 516, shorts 1141, the Oso's cuirass 1188: LIMITES_OBJETO / each piece's `meas`
    "PEN_MM": {"tela": 45, "placas": 86, "placas_h": 42, "cuero": 37},     # tela: approved 41.6 (yoke seated), 28 chest; boots/gloves 3.1; cuero: approved 30.8 (the Oso's cuirass, guardia b100), +20 %
                                                    # placas: approved 71.9 (the tassets seated: the source's own Sit_ key leaves the hip lames in the seat), +20 %;
                                                    # the chest 26.7 and the rest <= 11 are held by LIMITES_OBJETO / the pieces' `meas`
    "GAP_P90_MM": {"tela": 30, "placas": 52, "placas_h": 69, "cuero": 38},   # tela: approved 24.3 skirt, 18.5 chest, boots 12.5 (aim: 10-12, 5 on bracers: prop.)
                                                    # cuero: approved 31.4 (the Oso's hanging strips, 3 cm off the hips by design), +20 %; the rest of the leather <= 21.2
                                                    # placas: approved helm 43.4, chest 32.9, tassets seated 33.6; +20 %
    "GAP_MAX_MM": {"tela": 130, "placas": 93, "placas_h": 95, "cuero": 97},      # tela: approved 116.8 (book seated), boots 34.1; placas: approved 77.3 (tassets seated), +20 %
                                                    # cuero: approved 80.9 (the Oso's pauldron cap over the shoulder fur), +20 %
    "CERCA_N": {"tela": 1, "placas": 0, "placas_h": 4, "cuero": 2},            # approved 1 loose rivet-size island at 2.4 mm (paso, sentada, guardia); the Knight kit has none; cuero: approved 2 (the woman's shorts' rivets)
    "CERCA_MM": 5.0,                                # approved 2.6; a flying island is > 15 mm (SUPPORT); the Knight kit has none (prop.)
    "ESTIRA_P90": {"tela": 215.0, "placas": 150.0, "placas_h": 86.0, "cuero": 385.0},  # tela: approved 187.6 % at b100 (cloth follows the bust); placas: approved Knight kit 124.1 % (chest, b100,
                                                    # lightened, mail included), +20 %. Rule 20.10 (32 % at bust 40) is the peto's own `meas` at b35 (placas.py)
                                                    # cuero: approved 320.9 % (the woman's strapless corset at b100: leather copied from the skin follows the bust), +20 %
    "ESTIRA_P95": {"tela": 55.0, "placas": 28.0, "placas_h": 38.0, "cuero": 45.0},   # tela: approved 46.9 deg; placas: approved 23.0 deg (legs, b100), +20 %; 20.10: 10 deg at b35 (peto)
                                                    # cuero: approved 37.2 deg (the Oso's cuirass, guardia b100), +20 %
    "SENTADA_CAIDA_N": 3,                           # seated: skirt vertices behind the knee and SIT_CAIDA_M under the hip joint = cloth falling to the floor behind the legs (the broken long habit: 1924 of 15k)
    "TIRAS_COMP": 1,                                # one connected component (prop.; approved 1)
    "TIRAS_ARISTA": 4.5,                            # p99 edge length / abajo; approved skirt 3.75 seated (aim 1.35: prop.)
    "SOLAPA_N": {"tela": 900},                      # up-facing faces only, hem rings out: approved skirt 739 seated / tabard 404; no-Sentada kit skirt 971
    "PIEL_N": {"tela": 5},                          # unrimmed boundary around a hole of bare skin: approved 0, v11 keyhole 43-55
    "BORDE_P95_MM@skirt": 3.5, "BORDE_P95_MM@tabard": 15.0,   # approved 2.6 / 12.8 (aim 2 mm: prop.)
    "BORDE_P95_MM": 15.0,
    "TABLA_FLECHA_MM": 10.0,                        # approved tabard min 14.2 (abajo), 34.8 (paso); prop. 10 mm
}
# "placas_h" = the old male Knight lineage (casco_kit_m.blend, plates only: helm, pauldrons, cops, bracers, greaves, knees, tassets, cuirass; kit mode
# `familia=placas_h`): the approved maxima are PEN 752 / 34.8 mm, GAP p90 57.3 / max 79.2 (pauldron caps), CERCA 4 (greaves' rivets), ESTIRA 71.5 % / 31.8 deg
# (pauldrons at b100), +20 %. It is a reference of the old lineage, not an approved set of the new one.
# Tighter limits for the objects of the approved Knight kit (kit mode only: the family limits above are the loosest of its objects, and a
# plate pushed into the body is a 4 mm excess on the chest, not on the tassets). Approved value per object (max over the six poses), +15 %.
LIMITES_OBJETO = {
    "placas_pecho": {"PEN_N": 990, "PEN_MM": 30.7, "PEN_C": 214, "GAP_MAX_MM": 68, "GAP_P90_MM": 38, "ESTIRA_P90": 143, "ESTIRA_P95": 19.5},      # 861 / 26.7 / 59.3 / 32.9 / 124.2 / 16.9; PEN_C (the plates behind the body only, max 178 at guardia b100) is what a pushed-in backplate raises
    "placas_piernas": {"PEN_N": 1250, "PEN_MM": 83, "GAP_MAX_MM": 89, "GAP_P90_MM": 39, "ESTIRA_P90": 66, "ESTIRA_P95": 27},        # 1084 / 71.9 / 77.3 / 33.6 / 57.3 / 23.0
    "placas_botas": {"PEN_N": 80, "PEN_MM": 4.0, "GAP_MAX_MM": 34, "GAP_P90_MM": 16},                                              # 68 / 3.4 / 29.4 / 14.1
    "placas_guanteletes": {"PEN_N": 575, "PEN_MM": 12.2, "GAP_MAX_MM": 32, "GAP_P90_MM": 12},                                      # 500 / 10.6 / 27.9 / 10.3
    "placas_yelmo": {"PEN_N": 25, "PEN_MM": 5.7, "GAP_MAX_MM": 77, "GAP_P90_MM": 50},                                              # 21 / 4.9 / 66.4 / 43.4
}
# Leather objects of the approved kits (kit mode, `familia=cuero`): approved value per object (max over abajo, paso, sentada, guardia, abajo b100, guardia b100), +20 %.
# Overlapping layers count against each other here (a jerkin over trousers, boots over their legs): the numbers are the kits', not a piece alone's.
# Woman cuero_ligero_f_s0: botas 24 / 4.2 / GAP 34.0 / 7.5, brazales 0 / 0 / 11.3 / 6.5, corse 516 / 25.0 / 31.6 / 8.6 (ESTIRA 320.9 / 19.5), short 1141 / 20.2 / 43.1 / 5.6.
# Man cuero_ligero_m_s0: botas 718 / 8.2 / 29.0 / 11.2, brazales 141 / 5.8 / 11.3 / 6.5, jubon 501 / 25.0 / 17.1 / 10.3, pantalon 3846 / 16.4 / 36.4 / 5.5.
# The Oso (guerrero_oso_f): botas 0 / 0 / 45.7 / 21.2, brazales 11 / 6.8 / 20.9 / 14.3, hombrera 339 / 26.2 / 80.9 / 45.5, pecho 1188 / 30.8 / 30.3 / 17.2, piernas 353 / 23.5 / 63.5 / 31.4.
LIMITES_OBJETO.update({
    "cuero_botas_altas": {"PEN_N": 30, "PEN_MM": 5.1, "GAP_MAX_MM": 41, "GAP_P90_MM": 9.0},
    "cuero_brazales_f": {"PEN_N": 5, "PEN_MM": 2.0, "GAP_MAX_MM": 14, "GAP_P90_MM": 8.0},
    "cuero_corse": {"PEN_N": 620, "PEN_MM": 30.0, "GAP_MAX_MM": 38, "GAP_P90_MM": 10.3, "ESTIRA_P90": 385, "ESTIRA_P95": 23.4,
                     "COPAS": 104},      # COPAS: approved 86 skin vertices of the cups bare (the lightened leather has gaps; the library piece, whole, measures 0), +20 %
    "cuero_short": {"PEN_N": 1370, "PEN_MM": 24.3, "GAP_MAX_MM": 52, "GAP_P90_MM": 6.8, "CERCA_N": 2},
    "cuero_botas_m": {"PEN_N": 860, "PEN_MM": 9.9, "GAP_MAX_MM": 35, "GAP_P90_MM": 13.5, "ESTIRA_P90": 28.6, "ESTIRA_P95": 6.6},
    "cuero_brazales_m": {"PEN_N": 170, "PEN_MM": 7.0, "GAP_MAX_MM": 14, "GAP_P90_MM": 8.0, "ESTIRA_P90": 37.1, "ESTIRA_P95": 2.7},
    "cuero_jubon_m": {"PEN_N": 600, "PEN_MM": 30.0, "GAP_MAX_MM": 20.5, "GAP_P90_MM": 12.4, "ESTIRA_P90": 44.6, "ESTIRA_P95": 15.9},
    "cuero_pantalon_m": {"PEN_N": 4620, "PEN_MM": 19.7, "GAP_MAX_MM": 44, "GAP_P90_MM": 6.6, "ESTIRA_P90": 39.2, "ESTIRA_P95": 16.2, "CERCA_N": 1},
    "guerrero_botas": {"PEN_N": 5, "PEN_MM": 2.0, "GAP_MAX_MM": 55, "GAP_P90_MM": 25.5, "CERCA_N": 1},
    "guerrero_brazales": {"PEN_N": 14, "PEN_MM": 8.2, "GAP_MAX_MM": 25, "GAP_P90_MM": 17.2},
    "guerrero_hombrera": {"PEN_N": 410, "PEN_MM": 31.5, "GAP_MAX_MM": 97, "GAP_P90_MM": 54.6, "ESTIRA_P90": 11.5, "ESTIRA_P95": 18.6},
    "guerrero_pecho": {"PEN_N": 1430, "PEN_MM": 37.0, "GAP_MAX_MM": 36.4, "GAP_P90_MM": 20.6, "CERCA_N": 1, "ESTIRA_P90": 198, "ESTIRA_P95": 44.6},
    "guerrero_piernas": {"PEN_N": 424, "PEN_MM": 28.2, "GAP_MAX_MM": 76.2, "GAP_P90_MM": 37.7},
})
FORZAR = ("cuero",)    # families that keep their limits for an object with `libre` too (the Oso's hanging strips are leather: not the cloth's limits)
MINIMOS = ("TABLA_FLECHA_MM", "RELIEVE_MM")                  # these fail when the value is BELOW the limit

PEN_DEPTH = 0.0015      # m: behind the skin by more than this counts (TALLER 1)
FREE_MIN = 0.5          # `libre` above this: free cloth (Unity Cloth moves it); below: pinned
GAP_FAR = 0.3           # m: search radius to the skin
GAP_NEAR = 0.02         # m: another part counts as support only when it is closer than this (and than the skin)
GAP_SAMPLES = 3000      # pinned vertices sampled per piece
ESTIRA_ZONE = 0.002     # m: a vertex the bust moves by more than this is in the zone
ESTIRA_MIN = 30         # fewer zone edges than this: no value
SOLAPA_UP = 0.7         # normal . up above this is a face lying flat facing up (D13); the shell's down-facing hem wall is not a flap
SOLAPA_RISE = 0.025     # m: a flat face farther than this from the skin is a flap, not cloth on the lap
SOLAPA_HEM_RINGS = 2    # face rings from a part's open boundary: the rolled hem and edging, never a flap (the hem wall faces down)
PIEL_COVER = 0.06       # m: cloth within this in front of a skin vertex (outward ray) covers it
PIEL_ZONE = 0.08        # m: skin farther than this from the piece's box is not looked at
PIEL_HOLE = 0.05        # m: a patch of bare skin is a hole in the cloth when none of it is farther than this from the cloth
PIEL_HOLE_MIN = 6       # skin vertices: smaller patches are slivers at the shoulder seams (approved Custodia: 1-5)
PIEL_WIN = (0.09, 1.15)  # m: chest window of the rest skin: |x| below the first, z above the second (neckline, keyhole)
PIEL_NEAR = 0.015       # m: boundary vertices of the piece this close to a hole border it
PIEL_RIM = 0.008        # m: a rim part this close to a bordering boundary vertex rims it
RIM_WORDS = ("rim", "ribete", "piping", "edging", "trim", "borde")      # part names that outline an opening
BORDE_STEP = 0.01       # m: contour resampling step
SIT_CAIDA_M = 0.30       # m: how far under the hip joint a seated skirt may hang behind the knee (the seat is 6 cm under the joint, the gathered side cloth at most 18 cm; the floor is 60 cm)
TABLA_X = 0.01          # m: half width of the middle column
FORMA_PARTES = {        # part name -> tests (TALLER 1); without part tags: the piece name
    "skirt": ("tiras", "solapa", "borde", "caida"), "tabard": ("solapa", "tabla", "borde"),
    "stole": ("solapa", "borde"), "cape": ("solapa", "borde"),
}

# ---- calidad.py primitives, unchanged except that SINK is PEN_DEPTH ------------------------------------
SINK = PEN_DEPTH
NEAR = 0.08             # search radius for depths in the body (m; parity confirms)
PURE_ARM = 0.9          # arm faces for the 'brazos' test: arm/hand weight above this
ARM_NEAR = 0.025        # in an arm: beyond its half-thickness the nearest face is the far side (false hits)
SHELL_NEAR = 0.010      # in a plate shell (4-8 mm thick): deeper is the far side or a rolled rim
SUPPORT = 0.015         # an island with nothing within 15 mm flies (book 12: 1.5-2 cm)
SAMPLES = 64            # vertices sampled per island for the support test
SMALL = 60              # islands up to this many vertices are rivets or buttons (an icosphere rivet: 12)
RIVET_GAP = 0.002       # a rivet must touch its plate (qa_check's contact tolerance)
HANDS = ("Hand", "Thumb", "Index", "Middle", "Ring", "Little")
ARM_BONES = ("Arm",) + HANDS                           # al.ARM_BONES


def snap(ob):
    """Evaluated (posed) mesh in world space: vertices (N x 3), polygons, unit polygon normals."""
    import bpy
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    co = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    nr = np.empty(len(me.polygons) * 3)
    me.polygons.foreach_get("normal", nr)
    polys = [tuple(p.vertices) for p in me.polygons]
    ev.to_mesh_clear()
    m = np.array(ob.matrix_world)
    co = co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
    nr = nr.reshape(-1, 3) @ m[:3, :3].T
    nr /= np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-12)
    return co, polys, nr


def bvh_of(co, polys, keep=None):
    """BVH of the polygons whose index is in keep (None: all); returns the BVH and the kept indices."""
    idx = list(range(len(polys))) if keep is None else list(keep)
    return BVHTree.FromPolygons(co.tolist(), [polys[i] for i in idx]), idx


def below(bvh, p):
    """Odd number of crossings straight down = inside a closed surface (femenina_piernas.inside)."""
    n, o, down = 0, p.copy(), Vector((0, 0, -1))
    for _ in range(16):
        hit = bvh.ray_cast(o, down, 3.0)[0]
        if hit is None:
            break
        n += 1
        o = hit + down * 1e-5
    return n % 2 == 1


def sunk(bvh, idx, nr, pts, parity=False, near=NEAR):
    """Points of pts behind the surface (by the surface's own normals) by more than SINK.
    Returns (count, max depth m, deepest point)."""
    n, deep, where = 0, 0.0, None
    for p in pts:
        loc, _, i, _ = bvh.find_nearest(p, near)
        if loc is None:
            continue
        d = -(p - loc).dot(Vector(nr[idx[i]]))
        if d > SINK and (not parity or below(bvh, p)):
            n += 1
            if d > deep:
                deep, where = d, p.copy()
    return n, deep, where


def islands(ob):
    """Island id per vertex of the mesh (topology does not change with the pose)."""
    me = ob.data
    par = list(range(len(me.vertices)))

    def root(a):
        while par[a] != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for e in me.edges:
        a, b = root(e.vertices[0]), root(e.vertices[1])
        if a != b:
            par[a] = b
    roots = [root(i) for i in range(len(par))]
    ids = {r: k for k, r in enumerate(dict.fromkeys(roots))}
    return np.array([ids[r] for r in roots])


LLAVE_COPA = (0.30, 0.04)     # a rigid cop: both joint bones carry >= 0.30, and the weights vary less than 0.04 over the island
LLAVE_LAMA_MM = 8.0           # a hanging lame: island median this far off the rest skin (shorts and hose copied from the skin lie at ~3 mm)
LLAVE_MEZCLA = 0.05           # ... with Hips and UpperLeg both over this somewhere in the island
LLAVE_LAMA_UL = 0.30          # ... and the thigh's share reaching this (tassets go to 0.95; waist trims and rivets of the Oso stay <= 0.10)
LLAVE_LAMA_N = 40             # ... in an island this big (a hip pouch's 8-17 vertex parts of the cuero_ligero short are not lames)
JOINTS = (("Knee_", "UpperLeg", "LowerLeg"), ("Elbow_", "UpperArm", "LowerArm"))


def llaves(p, body):
    """Corrective keys a rigid piece needs and lacks (SKILL 6: a 50/50 cop sinks into its joint without Knee_/Elbow_; a hanging
    tasset/strip lies in the hand seated without Sit_L/R). Bending poses do not show it (the Knight kit without these keys passed
    every other rule, 2026-12-07), so it is read from the rest mesh. Cloth (`libre`) seats with Sentada/sit_march: not checked."""
    if p.cloth:
        return []
    ob = p.ob
    names = [g.name for g in ob.vertex_groups]
    W = np.zeros((p.n, len(names)))
    for v in ob.data.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    keys = set(ob.data.shape_keys.key_blocks.keys()) if ob.data.shape_keys else set()
    col = lambda n: W[:, names.index(n)] if n in names else np.zeros(p.n)    # noqa: E731
    need = set()
    bp = body.data.shape_keys.key_blocks[0].data if body.data.shape_keys else body.data.vertices
    bco = np.array([v.co for v in bp])
    bvh = BVHTree.FromPolygons(bco.tolist(), [tuple(q.vertices) for q in body.data.polygons])
    for i in np.unique(p.isl):
        m = p.isl == i
        for sd in ("Left", "Right"):
            for pre, a, b in JOINTS:
                wa, wb = col(sd + a)[m], col(sd + b)[m]
                if min(wa.min(), wb.min()) >= LLAVE_COPA[0] and max(np.ptp(wa), np.ptp(wb)) < LLAVE_COPA[1]:
                    need.add(pre + sd[0])
            if (col("Hips")[m] > LLAVE_MEZCLA).any() and (col(sd + "UpperLeg")[m] >= LLAVE_LAMA_UL).any() and m.sum() >= LLAVE_LAMA_N and not (col(sd + "UpperLeg")[m] > 0.95).all():
                pts = p.rest[m][:: max(1, m.sum() // 40)]
                d = [bvh.find_nearest(Vector(q))[3] for q in pts]
                if np.median(d) * 1000 > LLAVE_LAMA_MM:
                    need.add("Sit_" + sd[0])
    return sorted(need - keys)


def body_faces(body):
    """Per body polygon: skin?, arm/hand weight fraction, dominant bone name."""
    me = body.data
    names = [g.name for g in body.vertex_groups]
    w = np.zeros((len(me.vertices), len(names)))
    for v in me.vertices:
        for g in v.groups:
            w[v.index, g.group] = g.weight
    arm = np.array([any(k in n for k in ARM_BONES) for n in names])
    skin, arms, bone = [], [], []
    for p in me.polygons:
        s = w[list(p.vertices)].sum(axis=0)
        # split: a rebuilt .blend names them '..._Body_00_SKIN.002' (the gate saw no skin at all, 2026-11-25)
        skin.append(me.materials[p.material_index].name.split(".")[0].endswith("_SKIN"))
        arms.append(s[arm].sum() / s.sum() if s.sum() else 0.0)
        bone.append(names[int(s.argmax())] if s.sum() else "?")
    return np.array(skin), np.array(arms), bone


# ---- per-piece rest data -------------------------------------------------------------------------------
def lim(rule, fam, key=None):
    v = LIMITES.get(key if key in LIMITES else rule)
    return v.get(fam) if isinstance(v, dict) else v


class Pieza:
    """Rest data of one piece: libre, parte, islands, edges, edge->faces, the part contours (computed once)."""

    def __init__(self, ob, familia):
        me = ob.data
        n = len(me.vertices)
        self.ob, self.name, self.n = ob, ob.name, n
        self.cloth = "libre" in me.color_attributes
        self.fam = "tela" if self.cloth and familia not in FORZAR else familia
        self.libre = np.zeros(n)
        if self.cloth:
            a = np.empty(n * 4)
            me.color_attributes["libre"].data.foreach_get("color", a)
            self.libre = a[::4]
        self.parte = np.zeros(n, int)
        if "parte" in me.attributes:
            a = np.zeros(n, np.float32)
            me.attributes["parte"].data.foreach_get("value", a)
            self.parte = np.round(a).astype(int)
        self.isl = islands(ob)
        self.rest = np.array([v.co for v in (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices)])
        self.polys = [tuple(p.vertices) for p in me.polygons]
        self.cache, self.meas, self.meas_poses = {}, {}, {}      # meas: limits the piece declares {rule[@part]: limit} (comunes.Pieza)
        for k, (L, poses) in json.loads(ob.get("meas", "{}")).items():     # a built piece carries its own limits (comunes.armar): kit mode holds it to them
            self.meas[k] = L
            if poses:
                self.meas_poses[k] = tuple(poses)
        edges = {}
        for k, q in enumerate(self.polys):
            for i in range(len(q)):
                edges.setdefault(tuple(sorted((q[i], q[(i + 1) % len(q)]))), []).append(k)
        self.E = np.array(list(edges))
        two = [(k, f) for k, f in enumerate(edges.values()) if len(f) == 2]
        self.two, self.fa, self.fb = (np.array([k for k, _ in two], int), np.array([f[0] for _, f in two], int),
                                      np.array([f[1] for _, f in two], int))
        self.edges = edges

    def parts(self, names):
        """[(part id, part name, vertex mask)]; one part named after the piece when it has no tags."""
        ids = np.unique(self.parte)
        return [(int(i), names.get(int(i), "p%d" % i) if (self.parte != 0).any() else self.name, self.parte == i)
                for i in ids]


class Estado:
    """One posed state of the body and every piece: snapshots and BVHs, built on demand."""

    def __init__(self, ctx, piezas, faces):
        self.body, self.piezas = ctx.body, piezas
        self.bco, self.bpo, self.bnr = snap(ctx.body)
        skin, arms, _ = faces
        self.bare = bvh_of(self.bco, self.bpo, np.nonzero(skin & (arms < 0.5))[0])
        self.arm = bvh_of(self.bco, self.bpo, np.nonzero(skin & (arms > PURE_ARM))[0])
        self.all = bvh_of(self.bco, self.bpo)[0]
        self.sk_v = np.unique([v for i in self.bare[1] for v in self.bpo[i]])      # bare skin vertices (no arms) and their normals
        vn = np.zeros_like(self.bco)
        for q, n in zip(self.bpo, self.bnr):
            vn[list(q)] += n
        self.sk_n = vn[self.sk_v] / np.maximum(np.linalg.norm(vn[self.sk_v], axis=1, keepdims=True), 1e-12)
        self.sn = {p.name: snap(p.ob) for p in piezas}
        self._bv = {}

    def bv(self, name):
        if name not in self._bv:
            self._bv[name] = bvh_of(*self.sn[name][:2])
        return self._bv[name]

    def others(self, name):
        """BVH of the body and every piece but `name`."""
        cos, polys, off = [self.bco], list(self.bpo), len(self.bco)
        for q in self.piezas:
            if q.name != name:
                cos.append(self.sn[q.name][0])
                polys += [tuple(v + off for v in f) for f in self.sn[q.name][1]]
                off += len(self.sn[q.name][0])
        return BVHTree.FromPolygons(np.vstack(cos).tolist(), polys)


# ---- the measures --------------------------------------------------------------------------------------
def pen(p, st, names):
    """PEN_C/B/H: pinned vertices behind the bare body / an arm / a plate piece; PEN_PARTE: the part with most (body+arm)."""
    co = st.sn[p.name][0]
    pin = p.libre <= FREE_MIN
    out = {}
    worst = {}
    for tag, sel in (("", pin), ("_libre", ~pin)):
        c = b = 0
        dc = db = 0.0
        for pid, pname, mask in p.parts(names):
            pts = [Vector(x) for x in co[sel & mask]]
            n1, d1, _ = sunk(st.bare[0], st.bare[1], st.bnr, pts, parity=True)
            n2, d2, _ = sunk(st.arm[0], st.arm[1], st.bnr, pts, near=ARM_NEAR)
            c, b, dc, db = c + n1, b + n2, max(dc, d1), max(db, d2)
            if not tag and n1 + n2:
                worst[pname] = n1 + n2
        h = dh = 0
        if not tag:     # a plate shell of another piece (cloth has no inside)
            lo, hi = co.min(axis=0) - 0.005, co.max(axis=0) + 0.005
            for q in st.piezas:
                if q is p or q.cloth:
                    continue
                c2 = st.sn[q.name][0]
                if np.any(lo > c2.max(axis=0) + 0.005) or np.any(c2.min(axis=0) - 0.005 > hi):
                    continue
                m = np.all((co[sel] > c2.min(axis=0) - 0.005) & (co[sel] < c2.max(axis=0) + 0.005), axis=1)
                n, d, _ = sunk(st.bv(q.name)[0], st.bv(q.name)[1], st.sn[q.name][2], [Vector(x) for x in co[sel][m]],
                               near=SHELL_NEAR)
                h, dh = h + n, max(dh, d)
        T = tag.upper()
        out.update({"PEN%s_N" % T: c + b + h, "PEN%s_MM" % T: max(dc, db, dh) * 1000,
                    "PEN%s_C" % T: c, "PEN%s_B" % T: b, "PEN%s_H" % T: h})
    out["PEN_PARTE"] = " ".join("%s:%d" % kv for kv in sorted(worst.items(), key=lambda kv: -kv[1])[:3]) or "-"
    for k in p.meas:                        # PEN_N@part: pinned vertices of a part the piece declares in the body or an arm
        rule, _, part = k.partition("@")
        if rule == "PEN_N" and part:
            out[k] = worst.get(part, 0)
    return out


def gap(p, st, names):
    """Support = skin or any face of another part: st.allp labels every polygon piece * 1000 + part."""
    co = st.sn[p.name][0]
    allp, labels = st.allp
    mine = st.index[p.name] * 1000

    def dists(ids):
        d = np.empty(len(ids))
        for k, j in enumerate(ids):
            v = Vector(co[j])
            dist = st.all.find_nearest(v, GAP_FAR)[3] or GAP_FAR
            for h in allp.find_nearest_range(v, min(dist, GAP_NEAR)):
                if labels[h[2]] != mine + p.parte[j]:
                    dist = min(dist, h[3])
            d[k] = dist
        return d * 1000

    def sample(ids):
        return ids[np.linspace(0, len(ids) - 1, min(GAP_SAMPLES, len(ids))).astype(int)]
    out = {}
    pin = np.nonzero(p.libre <= FREE_MIN)[0]
    if len(pin):
        pin = sample(pin)
        d = dists(pin)
        out = dict(GAP_MAX_MM=d.max(), GAP_MED_MM=np.median(d), GAP_P90_MM=np.percentile(d, 90), GAP_MIN_MM=d.min())
        worst = max(((np.percentile(d[p.parte[pin] == i], 90), i) for i in np.unique(p.parte[pin])), default=(0, 0))
        out["GAP_PARTE"] = "%s %.1f" % (names.get(worst[1], "p%d" % worst[1]), worst[0])
    for k in p.meas:                        # GAP_MAX_MM@part / GAP_MIN_MM@part: a part the piece declares (anchor, item at rest, rider)
        rule, _, part = k.partition("@")    # every vertex of the part, free or pinned: a rider on a free hem is all free cloth
        if rule.startswith(("GAP_", "RELIEVE_")) and part:      # RELIEVE_MM@part: how far the part stands off its support, the most (a real relief: a floor, MINIMOS)
            ids = [i for i, n in names.items() if n == part]
            m = np.flatnonzero(np.isin(p.parte, ids)) if ids else np.zeros(0, int)
            if len(m):
                out[k] = {"GAP_MAX_MM": np.max, "GAP_MIN_MM": np.min, "GAP_MED_MM": np.median, "RELIEVE_MM": np.max}[rule](dists(sample(m)))
    return out


def piel(p, st, names, ctx):
    """PIEL_N: skin through a covering cloth piece. Bare-skin vertices with no cloth in front (outward ray, PIEL_COVER) that
    form a hole (a connected patch of >= PIEL_HOLE_MIN vertices, all within PIEL_HOLE of the cloth: not the neck, arms, legs);
    counts the piece's boundary vertices around such a hole that no rim part (ribete, piping, edging) covers within PIEL_RIM.
    Only the chest window PIEL_WIN of the rest skin (necklines, keyholes): armpits under raised arms and the lap are open by design.
    A keyhole with its rim is 0; skin showing past the rim (v11 keyhole) is dozens. Open necklines (joined to the bare neck) are not seen."""
    co = st.sn[p.name][0]
    if not p.cloth or len(co) != p.n:
        return {}
    if "bnd" not in p.cache:
        p.cache["bnd"] = np.unique([v for e, f in p.edges.items() if len(f) == 1 for v in e])
    tree = lambda pts: _kd(pts)                                                      # noqa: E731
    cloth_kd, bv = tree(co), st.bv(p.name)[0]
    lo, hi = co.min(axis=0) - PIEL_ZONE, co.max(axis=0) + PIEL_ZONE
    dist = {}
    rest = ctx.skin.P0
    for v, nv, k in zip(st.bco[st.sk_v], st.sk_n, st.sk_v):
        if abs(rest[k, 0]) < PIEL_WIN[0] and rest[k, 2] > PIEL_WIN[1] and np.all(v > lo) and np.all(v < hi) and bv.ray_cast(Vector(v), Vector(nv), PIEL_COVER)[0] is None:
            dist[int(k)] = cloth_kd.find(Vector(v))[2]
    par = {k: k for k in dist}

    def root(a):
        while par[a] != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for q in st.bpo:
        vs = [x for x in q if x in dist]
        for x in vs[1:]:
            par[root(x)] = root(vs[0])
    comps = {}
    for k in dist:
        comps.setdefault(root(k), []).append(k)
    rim = [i for i, n, _ in p.parts(names) if any(w in n for w in RIM_WORDS)]
    rim_kd = _kd(co[np.isin(p.parte, rim)]) if rim else None
    holes = bad = 0
    for vs in comps.values():
        if len(vs) < PIEL_HOLE_MIN or max(dist[k] for k in vs) >= PIEL_HOLE:
            continue
        holes += 1
        hole_kd = _kd(st.bco[vs])
        for b in p.cache["bnd"]:
            if hole_kd.find(Vector(co[b]))[2] < PIEL_NEAR and (rim_kd is None or rim_kd.find(Vector(co[b]))[2] > PIEL_RIM):
                bad += 1
    return {"PIEL_N": bad, "PIEL_HUECOS": holes}


def _kd(pts):
    kd = KDTree(max(len(pts), 1))
    for i, q in enumerate(pts):
        kd.insert(Vector(q), i)
    if not len(pts):
        kd.insert(Vector((9e3, 9e3, 9e3)), 0)
    kd.balance()
    return kd


def cerca(p, st):
    co, ids = st.sn[p.name][0], p.isl
    if len(ids) != len(co):             # a topology-changing modifier: islands of the data do not apply
        return {"CERCA_N": None}
    rest = st.others(p.name)
    own, own_polys = st.bv(p.name)[0], st.sn[p.name][1]

    def foreign(j, isle, r):            # distance to the nearest face of another island of this piece within r
        hits = [h[3] for h in own.find_nearest_range(Vector(co[j]), r) if ids[own_polys[h[2]][0]] != isle]
        return min(hits) if hits else None
    flying = []
    for isle in np.unique(ids):
        vs = np.nonzero(ids == isle)[0]
        sample = vs[np.linspace(0, len(vs) - 1, min(SAMPLES, len(vs))).astype(int)]
        if len(vs) <= SMALL:
            if not any(foreign(j, isle, RIVET_GAP) is not None for j in sample):
                near = [d for d in (foreign(j, isle, 0.05) for j in sample) if d is not None]
                flying.append(min(near) if near else 0.05)
            continue
        gap_ = min(rest.find_nearest(Vector(co[j]), 0.3)[3] or 0.3 for j in sample)
        if gap_ > SUPPORT and not any(foreign(j, isle, SUPPORT) is not None for j in sample):
            flying.append(gap_)
    return {"CERCA_N": len(flying), "CERCA_MM": max(flying, default=0.0) * 1000}


def _edge_len(co, E):
    return np.linalg.norm(co[E[:, 0]] - co[E[:, 1]], axis=1)


def estira(p, st, st0):
    """Edge stretch p90 (%) and dihedral change p95 (deg) in the zone the bust moves, against the same pose at bust 0."""
    co, co0 = st.sn[p.name][0], st0.sn[p.name][0]
    if len(co) != p.n:
        return {}
    zone = np.linalg.norm(co - co0, axis=1) > ESTIRA_ZONE
    e = zone[p.E[:, 0]] & zone[p.E[:, 1]]
    if e.sum() < ESTIRA_MIN:
        return {}
    L0 = _edge_len(co0, p.E[e])
    s = np.abs(_edge_len(co, p.E[e]) / np.maximum(L0, 1e-9) - 1) * 100
    nr, nr0 = st.sn[p.name][2], st0.sn[p.name][2]
    ang = lambda n: np.degrees(np.arccos(np.clip((n[p.fa] * n[p.fb]).sum(1), -1, 1)))      # noqa: E731
    ez = e[p.two]
    bend = np.abs(ang(nr) - ang(nr0))[ez]
    return {"ESTIRA_P90": np.percentile(s, 90), "ESTIRA_P95": np.percentile(bend, 95) if len(bend) else 0.0}


def _comps(p, mask):
    """Connected components (vertices of faces fully inside the mask)."""
    par = {}

    def root(a):
        while par.setdefault(a, a) != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for q in p.polys:
        if all(mask[v] for v in q):
            for v in q[1:]:
                par[root(v)] = root(q[0])
    return len({root(v) for v in par})


def _loops(p, mask):
    """Ordered boundary chains of the faces inside the mask: [(vertex ids, closed)]."""
    cnt = {}
    for q in p.polys:
        if all(mask[v] for v in q):
            for i in range(len(q)):
                e = tuple(sorted((q[i], q[(i + 1) % len(q)])))
                cnt[e] = cnt.get(e, 0) + 1
    adj = {}
    for (a, b), c in cnt.items():
        if c == 1:
            adj.setdefault(a, []).append(b)
            adj.setdefault(b, []).append(a)
    seen, out = set(), []
    for s in sorted(adj, key=lambda v: len(adj[v])):        # chain ends (degree 1) first
        if s in seen:
            continue
        chain, v, prev = [s], s, None
        seen.add(s)
        while True:
            nxt = [w for w in adj[v] if w != prev and w not in seen]
            if not nxt:
                break
            prev, v = v, nxt[0]
            seen.add(v)
            chain.append(v)
        out.append((np.array(chain), len(chain) > 2 and chain[0] in adj[chain[-1]]))
    return out


def _roughness(co, chains):
    """p95 (mm) of the second difference of the contours resampled every BORDE_STEP."""
    vals = []
    for ch, closed in chains:
        P = co[ch]
        if closed:
            P = np.vstack([P, P[:1]])
        s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
        if s[-1] < 4 * BORDE_STEP:
            continue
        t = np.arange(0, s[-1], BORDE_STEP)
        Q = np.stack([np.interp(t, s, P[:, k]) for k in range(3)], 1)
        if closed:
            Q = np.vstack([Q[-1:], Q, Q[:1]])
        vals.append(np.linalg.norm(Q[:-2] - 2 * Q[1:-1] + Q[2:], axis=1))
    return float(np.percentile(np.concatenate(vals), 95) * 1000) if vals else None


def _hem_faces(p, mask):
    """Faces within SOLAPA_HEM_RINGS rings of the open boundary of the part: the rolled hem and edging, never a flap."""
    near = np.zeros(p.n, bool)
    near[[v for e, f in p.edges.items() if len(f) == 1 and mask[e[0]] and mask[e[1]] for v in e]] = True
    for _ in range(SOLAPA_HEM_RINGS - 1):
        a, b = p.E[:, 0], p.E[:, 1]
        near[b[near[a]]] = True
        near[a[near[b]]] = True
    return {i for i, q in enumerate(p.polys) if near[list(q)].any()}


def forma(p, st, ref, ctx, names):
    """Shape tests on the parts listed in FORMA_PARTES; ref = state of the same piece in the rest pose (abajo, bust 0)."""
    co, polys, nr = st.sn[p.name]
    out = {}
    if len(co) != p.n:
        return out
    for pid, pname, mask in p.parts(names):
        tests = next((t for k, t in FORMA_PARTES.items() if k in pname), ())
        tag = pname if len(tests) else None
        if "tiras" in tests:
            if (pid, "comp") not in p.cache:
                p.cache[(pid, "comp")] = _comps(p, mask)
                p.cache[(pid, "fe")] = np.array([e for e in p.edges if mask[e[0]] and mask[e[1]]])
            fe = p.cache[(pid, "fe")]
            r = _edge_len(co, fe) / np.maximum(_edge_len(ref.sn[p.name][0], fe), 1e-9) if len(fe) else np.ones(1)
            out["TIRAS_COMP@" + tag] = p.cache[(pid, "comp")]
            out["TIRAS_ARISTA@" + tag] = float(np.percentile(r, 99))
        if "caida" in tests and getattr(ctx, "pose", None) == "sentada":
            bn = ctx.rig.pose.bones
            hip_z = 0.5 * (bn["LeftUpperLeg"].head[2] + bn["RightUpperLeg"].head[2])
            knee_y = 0.5 * (bn["LeftLowerLeg"].head[1] + bn["RightLowerLeg"].head[1])
            out["SENTADA_CAIDA_N@" + tag] = int((mask & (co[:, 1] > knee_y) & (co[:, 2] < hip_z - SIT_CAIDA_M)).sum())
        if "solapa" in tests:
            if (pid, "faces") not in p.cache:
                p.cache[(pid, "faces")] = [i for i, q in enumerate(p.polys) if all(mask[v] for v in q)]
            if (pid, "hem") not in p.cache:
                p.cache[(pid, "hem")] = _hem_faces(p, mask)
            fi = [i for i in p.cache[(pid, "faces")] if i not in p.cache[(pid, "hem")]]
            flat = [i for i in fi if nr[i][2] > SOLAPA_UP]
            far = [(st.all.find_nearest(Vector(co[list(polys[i])].mean(axis=0)), 0.3)[3] or 0.3) > SOLAPA_RISE for i in flat]
            out["SOLAPA_N@" + tag] = int(sum(far))
        if "borde" in tests:
            if (pid, "loops") not in p.cache:
                p.cache[(pid, "loops")] = _loops(p, mask)
            v = _roughness(co, p.cache[(pid, "loops")])
            if v is not None:
                out["BORDE_P95_MM@" + tag] = v
        if "tabla" in tests:
            sag = []
            for front in (True, False):
                m = mask & (np.abs(p.rest[:, 0]) < TABLA_X) & ((p.rest[:, 1] < -ctx.C.M["hipf"]) == front)
                if m.sum() < 4:
                    continue
                P = co[m][:, 1:]
                P = P[np.argsort(-P[:, 1])]
                u = (P[-1] - P[0]) / max(np.linalg.norm(P[-1] - P[0]), 1e-9)
                d = P - P[0]
                sag.append(float(np.abs(d[:, 0] * u[1] - d[:, 1] * u[0]).max() * 1000))
            if sag:
                out["TABLA_FLECHA_MM@" + tag] = min(sag)
    return out


CANA_Z_STEP = 0.01      # m: heights of the shaft test (TALLER 1, Botas: every 1 cm)
CANA_AZ = (-0.45, -0.22, 0.0, 0.22, 0.45)    # rad from the front: azimuths over the knee guard's span (its 0.72 rad)
CANA_HOLE_MM = 99.9     # mm: what a height no surface covers counts as (a hole between the shaft and the guard)
CANA_BOOT = ("shaft", "boot_cuff", "boot")      # parts that are the boot's outside
CANA_GUARD = "knee_guard"


def hueco_cana(p, st, names):
    """CANA_HUECO_MM (a piece that declares it and `cana_z` = (low, high) on its object, metres under/over the shaft's top): the radius gap between the boot's shaft and its knee
    guard, every CANA_Z_STEP from low to high, over the guard's span, each leg. Rays from the leg's axis (the shaft's own centre at that height) out:
    the boot's outermost hit, the guard's innermost; the gap is the guard's inner radius minus what it rests on (the boot, or the skin above its top),
    the whole height counts a hole (CANA_HOLE_MM) when nothing covers it. Straight legs only: the test is declared for `abajo`."""
    if "CANA_HUECO_MM" not in p.meas or "cana_z" not in p.ob:
        return {}
    co, polys, _ = st.sn[p.name]
    bv = st.bv(p.name)[0]
    part = lambda i: names.get(int(p.parte[polys[i][0]]), "")             # noqa: E731
    ids = {n: [i for i, nm in names.items() if nm == n] for n in CANA_BOOT + (CANA_GUARD,)}
    shaft = np.flatnonzero(np.isin(p.parte, ids["shaft"]))
    lo, hi = p.ob["cana_z"]                      # heights from the shaft's top (the pose lifts the whole piece: absolute heights are not the rest's)
    z0, z1 = co[shaft, 2].max() + lo, co[shaft, 2].max() + hi
    worst, best = -CANA_HOLE_MM, CANA_HOLE_MM       # the most and the least the guard stands off the shaft (negative: it sinks into it)
    for side in (1, -1):
        mine = shaft[co[shaft, 0] * side > 0]
        if not len(mine):
            return {"CANA_HUECO_MM": CANA_HOLE_MM}
        for z in np.arange(z0, z1 + 1e-9, CANA_Z_STEP):
            near = mine[np.abs(co[mine, 2] - z) < 0.006]
            if not len(near):
                near = mine[np.argsort(np.abs(co[mine, 2] - z))[:20]]
            ax = np.array((co[near, 0].mean(), co[near, 1].mean(), z))
            for a in CANA_AZ:
                d = Vector((np.sin(a), -np.cos(a), 0.0))
                boot, guard, o, run = None, None, Vector(ax), 0.0
                for _ in range(12):
                    hit = bv.ray_cast(o, d, 0.20 - run)
                    if hit[0] is None:
                        break
                    run += hit[3] + 1e-5
                    o = hit[0] + d * 1e-5
                    nm, r = part(hit[2]), run
                    if nm in CANA_BOOT:
                        boot = r if boot is None else max(boot, r)
                    elif nm == CANA_GUARD:
                        guard = r if guard is None else min(guard, r)
                if boot is None and guard is None:
                    worst = max(worst, CANA_HOLE_MM)
                elif guard is not None:
                    if boot is None:        # above the shaft's top: the guard rests on the skin
                        h = st.all.ray_cast(Vector(ax), d, 0.20)
                        boot = h[3] if h[0] is not None else guard
                    worst, best = max(worst, (guard - boot) * 1000), min(best, (guard - boot) * 1000)
    return {"CANA_HUECO_MM": worst, "CANA_MIN_MM": best}


def medir(ctx, sel, st, st0, ref, names):
    """All measures of the pieces `sel` in the current state: {piece name: {measure: value}}."""
    piezas = st.piezas
    st.index = {p.name: i for i, p in enumerate(piezas)}
    cos, polys, labels, off = [], [], [], 0
    for p in piezas:
        co = st.sn[p.name][0]
        cos.append(co)
        polys += [tuple(v + off for v in q) for q in st.sn[p.name][1]]
        labels += [st.index[p.name] * 1000 + (p.parte[q[0]] if len(co) == p.n else 0) for q in st.sn[p.name][1]]
        off += len(co)
    st.allp = (BVHTree.FromPolygons(np.vstack(cos).tolist(), polys), np.array(labels)) if piezas else None
    res = {}
    for p in sel:
        r = pen(p, st, names)
        r.update(gap(p, st, names))
        r.update(piel(p, st, names, ctx))
        r.update(cerca(p, st))
        if st0 is not None:
            r.update(estira(p, st, st0))
        r.update(forma(p, st, ref, ctx, names))
        r.update(hueco_cana(p, st, names))
        res[p.name] = r
    return res


def fallas(p, r, pose=None, b=0):
    """[(rule, value, limit)] for the measures of piece p that break LIMITES, or the limits the piece declares in p.meas
    (a limit in p.meas_poses[key] = (pose, ...) applies only in those poses; a name "b100" in it is the bust 100 states: the peto's
    stretch at 100 is not the metal rule of 35, SKILL 20.10)."""
    out = []
    tags = {pose, "b%d" % b} if b else {pose}
    for k, v in r.items():
        rule = k.split("@")[0]
        L = lim(rule, p.fam, k)
        for key in (rule, k):
            if key in p.meas and (key not in p.meas_poses or tags & set(p.meas_poses[key])):
                L = p.meas[key]
        if k in p.meas_poses and not tags & set(p.meas_poses[k]) and k not in LIMITES:
            continue                        # a part rule the piece declares for some poses only
        if v is None or L is None or not isinstance(v, (int, float)):
            continue
        if (v < L) if rule in MINIMOS else (v > L):
            out.append((k, v, L))
    return out
