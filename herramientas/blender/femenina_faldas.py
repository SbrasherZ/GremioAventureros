"""Family A cloth skirt for the female heavy kit (body humano_f): a short pleated skirt (box pleats, or a
loose flared drape) hanging from under the breastplate or the plate belt down to a quarter / half of the
thigh (falda_tela_f), and dark thigh-high stockings from the leg skin (medias_f), worn with the boots.

    blender --background --factory-startup --python femenina_faldas.py [-- nokeys nosheet nokits export]

Built on femenina_piernas / femenina_variantes / armadura_tela without editing them. The skirt is cloth
for Unity Cloth: one layer, `libre` vertex colour 0 at the waist to 1 at the hem (armadura_tela.freedom),
closed all the way round (no front split: Unity Cloth keeps the thighs out), each side following its own
thigh, fading to Hips at the front and back centre; an optional side slit by seed (SLIT). Corrective
shape keys Sit_L / Sit_R as the plate skirt (driven by femenina_piernas.SIT_FLEX in Unity).
Needs salida/Armaduras/brazos_f.blend (femenina_brazos.py). Out: salida/Armaduras/faldas_f.blend,
{falda_tela,medias}_f.blend/.fbx with `export` (FBX user property `rareza`), and
docs/galeria/personajes/femenina_faldas.png (row 1 the skirt and stockings alone, then six seed kits) and
femenina_faldas_tajos.png (the base skirt with the slit variants).
Refs femenina_26 (blue pleats, white stripe, black stockings) and femenina_27 (white skirt, tall boots).
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector, noise  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, obj, join, rim, tree, outlines, poke, SEAM, cloth_mat)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, verify)
import armadura_peto_mcp as pm  # noqa: E402  (ROLL, sharpen)
import armadura_peto_placas as pp  # noqa: E402  (outward, pm_roll_edges, harden, world_uv)
import armadura_piernas as al  # noqa: E402  (smooth, poke_bare, pose_walk, LEG_SKIN)
import armadura_tela as at  # noqa: E402  (PALETTE, palette_mats, FREE_ATTR)
import femenina_brazos as fb  # noqa: E402  (ALL_BLEND, set_pose, pose_guard)
import femenina_casco as fc  # noqa: E402  (helmet centre for the kit rows)
import femenina_peto as fp  # noqa: E402  (copy_keys, K)
import femenina_piernas as fl  # noqa: E402  (hip_cover, peto_edge, CROTCH, BOOT_TOPS, sit poses, inside, heel)
import femenina_variantes as fv  # noqa: E402  (archetype, build_kit, bench, at_hips)
import personajes_galeria as pg  # noqa: E402

K = fp.K
NAME, MEDIAS_NAME = "falda_tela_f", "medias_f"
PIECES = (NAME, MEDIAS_NAME)
ALL_BLEND = os.path.join(ap.OUT, "faldas_f.blend")
SHEET = os.path.join(pg.GAL, "femenina_faldas.png")
TILES = os.path.join(ap.OUT, "_tiles_fem_faldas")
RARITY = "Comun"            # base piece (project rule: every new item is born with its rarity)

# ------------------------------------------------------------------ styles (every number named)
# Hem z: half (0.707) to a quarter (0.787) of the thigh below the crotch (0.866; knee 0.548).
HEM = (0.707, 0.787)
FALDA = dict(
    kind="tablas",          # "tablas": box pleats; "vuelo": no pleats, a loose flared drape
    pleats=16,              # box pleats round the whole skirt (12-24, even: one half holds pleats / 2)
    hem=0.765,              # hem z at the front and sides
    back_drop=0.010,        # hem this much lower at the back centre (covers the seat)
    ease=0.0015,            # over the hull of the body and the brief
    tuck=0.012,             # top this far up under the anchor (breastplate or belt)
    bell=0.28,              # A-line: every point stands this much further out per metre below the anchor
    side=0.5,               # share of the bell taken off at the sides (sin^2 t), where the hands hang
    depth=0.012,            # box pleat face standout over its valley at the hem (outward only)
    depth_top=0.35,         # share of the depth right under the anchor (pleats pressed, opening down)
    open=0.02,              # the pleats come out from under the anchor over this drop
    valley=0.10,            # half the inner (valley) flat, as a share of a pleat period
    slant=0.04,             # the fold between valley and face, share of a period: crisp, almost radial
    waves=6,                # loose flare: drape folds per half (cos 2w t + cos 3w t: symmetric at the seams)
    wave_depth=0.020,       # their depth at the hem
    stripe=(0.012, 0.022),  # trim stripe band above the hem (m), material 1 (palette trim colour), or None
    palette=1,              # armadura_tela.PALETTE index (tint in Unity; not baked)
    fabric=None,            # FABRICS key; None = FABRIC
    follow=(0.9, 0.8),      # own thigh share at the hem, front / back (blended by (1 + cos t) / 2)
    ramp=0.40,              # top share of the length over which Hips ramps to that share (faldon)
    slit=None,              # side slit (dict: sides, height, gap, yoke; see SLIT) or None: closed
    rows=18,                # rows from the stripe (or hem) up to the top
    flare_cols=72,          # columns per half of the loose flare
    hang_z=0.93,            # below this the hull never narrows going down (a closing hull reads as shorts)
    hem_roll=(0.0012, 0.003),   # rolled hem lip (normal lift, outward) of the single layer
)
BELL = dict(tablas=(0.22, 0.32), vuelo=(0.40, 0.52))   # seed ranges per kind
# the loose flare's wide hem, skinned 0.9 to the thigh, flew forward like a stiff disc walking (sheet,
# seed 2); its bell leaves room for the thigh, so it follows less (Unity Cloth drapes the rest)
FOLLOW = dict(tablas=(0.9, 0.8), vuelo=(0.6, 0.5))
# Closed skirt (author 2026-11-22: "la falda es sin corte"): the thigh share fades to 0 (Hips) over this
# angle from the front and back centre, so the columns at x = 0 do not follow two different thighs (the
# halves split there and parted walking in Unity); Unity Cloth moves the hem off the thigh in between.
CENTRE = 0.35               # rad (~20 deg)
# Optional side slit (ref femenina_29, "como mucho ese corte a los costados"): on SLIT['chance'] of the seeds,
# at the outer side of each hip, from the hem up a share of the length, opening a V at the hem.
SLIT = dict(
    chance=1 / 3,
    t=math.pi / 2,          # at the side, 90 deg from the front
    one_side=0.4,           # share of slit seeds with a slit on one side only (left or right)
    height=(0.20, 0.85),    # slit top as a share of the length from the hem up to the anchor (notch to hip)
    yoke=0.35,              # share of slit seeds in the ref's style: smooth fitted yoke, pleated flounce below
    yoke_at=(0.45, 0.60),   # the flounce's top as a share of the length from the hem
    yoke_flare=0.15,        # extra A-line of the flounce below the yoke (m per m)
    yoke_open=0.03,         # the pleats come out from the yoke seam over this drop (m)
    gap=(0.050, 0.090),     # opening across the slit at the hem (m), closing to 0 at its top (0.03-0.05 did not read)
    fade=0.70,              # rad over which the neighbouring columns slide with the edge (no folding over)
    clear=0.003,            # pleat columns closer than this (m) to a slit or trim column are dropped
)
SLIT_SHEET = os.path.join(pg.GAL, "femenina_faldas_tajos.png")
# Stockings (medias_f): the body's leg skin (book 7, like the brief) from inside the greave up to the top.
MEDIAS = dict(
    top=0.725,              # top of the stocking (z, horizontal cut)
    band=0.024,             # top band height (material 1, lifted)
    band_lift=0.0012,       # the band stands out of the stocking this much
    cut=0.28,               # bottom cut, inside the greave (the boot and greave cover the rest)
    ease=0.0010, thick=0.0012, folds=0.0003,
    hem=(0.0010, 0.0025),   # rolled lip on the top and bottom edges
)
MEDIAS_TOP = (0.69, 0.76)   # seed range of the stocking top
ZETTAI = 0.045              # least bare thigh between the stocking top and the hem (zettai ryoiki)
BOOT_SHOW = 0.025           # least stocking shown above the boot top, else the seed drops them
LEG_BONES = tuple(sd + b for sd in ("Left", "Right") for b in ("UpperLeg", "LowerLeg", "Foot"))
# Skirt-local colours over armadura_tela.PALETTE (left untouched: the faja and faldon use it). The linen base
# (DECOR col 0.82, 0.80, 0.78) times "blanco hueso" (0.85, 0.82, 0.74) read beige: white takes the lighter
# decor_borde base (0.92, 0.90, 0.86) and a cool tint. name -> (main tint, main on the decor_borde base)
SKIRT_COLOURS = {"blanco hueso": ((0.96, 1.0, 1.0), True)}
# Skirt fabric (book 16: Poly Haven 1k maps through pp.pbr_mat, world-scale UVs, URP maps in texturas/),
# overrides of armadura_tela.DECOR / DECOR_BORDE. alb False as linen: the scan enters the base only as
# grey contrast (mix), so the palette tint rules. lino = the current decor materials as they are.
# The author picks; only FABRIC changes what the skirt (and its export) uses.
FABRICS = dict(
    lino=None,
    lana=dict(src="poly_wool_herringbone", rep=2.0, nor=1.6, mix=0.8, alb=True),    # grey scan: the albedo carries the chevrons
    sarga=dict(src="denim_fabric_06", rep=2.5, nor=1.4, mix=0.45),    # blue albedo would tint: roughness only, more of it
    # family B (femenina_faldas_largas.py): gold / red scans would tint, so roughness only; sheen per fabric
    raso=dict(src="crepe_satin", rep=3.0, nor=0.8, mix=0.25, rough=(0.22, 0.45), sheen=0.25),
    terciopelo=dict(src="velour_velvet", rep=3.0, nor=1.2, mix=0.5, rough=(0.80, 1.0), sheen=1.0),
)
# the light base (decor_borde_<tela>: the white skirt and the stripes): with the wool's mix 0.8 the warm grey
# scan turned white cream; less of it keeps white white (the weave still shows in the normal map)
FABRICS_BORDE = dict(lana=dict(mix=0.3))
FABRIC = "lana"             # author's pick 2026-11-22 (femenina_faldas_telas.png)
TELAS_SHEET = os.path.join(pg.GAL, "femenina_faldas_telas.png")
# Hip plates over the skirt (ref 26): fl.HIP / HIP_BELT hanging lower (at 0.92 / 0.905 the peto rim and
# the forearms hid them completely), measured over the skirt.
HIP_OVER = dict(low=0.870, t=60, half=24)
# Off: low enough to show (0.87, in front of the hip) the seated thigh goes through them (432 verts inside the
# body at 90, 38 at 45; standing / walk / guard 0) - rigid on Hips below the joint, as the book's tassets.
# They need corrective Sit keys (as fl.sit_keys for the plate skirt) before they can ship.
HIPS_ON = False
# Follow fitted to walking and the guard (fit_follow): per column, the least thigh share at the hem (times
# the ramp) that keeps every vertex this clear of the bare body in those poses, capped by FOLLOW.
FIT = dict(clear=0.008, step=0.05, margin=0.05, blur=2)
# Seated corrective keys: a small cloth drape (position based: edge, diagonal and two-step lengths, gravity,
# the body without arms and the seat plane) from a start shape that lies on the lap in front and hangs from
# the hips behind; the top (libre < pin) stays on the skinning.
DRAPE = dict(
    clear=0.004,            # over the skin and the seat plane
    steps=160, g=0.0012,    # steps and gravity per step (m)
    damp=0.90, iters=6,     # velocity kept per step; constraint passes per step
    bend=0.35,              # stiffness of the two-step pairs (keeps the pleats)
    start=(0.95, 0.30),     # thigh share at the hem of the start shape, front / back
    pin=0.005,              # libre below this stays on the skinning (0.03 pinned rows the seated thigh swallows: tears)
    relax=30,               # last steps without gravity: constraints and contact settle (no tears)
)
ALONE = (0.78, 0.78)        # row 1 frame: pivot z, ortho (hips to knee)


# ------------------------------------------------------------------ skirt

def hull(objs, st):
    """fl.hip_cover down past the hem, then hanging straight below hang_z (plate_skirt's own hull)."""
    C = fl.hip_cover(objs, zr=(HEM[0] - st["back_drop"] - 0.05, 1.14 * K))
    for i in range(len(C.zs) - 2, -1, -1):
        if C.zs[i] < st["hang_z"]:
            C.R[i] = np.maximum(C.R[i], C.R[i + 1])
    return C


def columns(st, r=0.17):
    """(t, standout 0..1, slit edge 0/-1/+1) of every column round the closed skirt, t ascending in
    [-pi, pi) (t = 0 the front, + the character's left). Box pleats: exact columns on each fold line (valley
    edge, face edge) plus one mid face column (the chord would sag into the hull), valleys centred on the
    front and back. A side slit adds its two edge columns (same t) and, with a stripe, two trim columns at
    the stripe's offsets from the edge (r: hull radius at the slit, metres to radians)."""
    if st["kind"] == "tablas":
        n = st["pleats"]
        P = 2 * math.pi / n
        a, s = st["valley"] * P, st["slant"] * P
        cols = []
        for k in range(n):
            c = -math.pi + k * P
            cols += [(c + a, 0.0), (c + a + s, 1.0), (c + P / 2, 1.0), (c + P - a - s, 1.0), (c + P - a, 0.0)]
    else:
        nu, w = 2 * st["flare_cols"], st["waves"]
        wave = lambda t: 0.5 + 0.5 * (0.65 * math.cos(2 * w * t) + 0.35 * math.cos(3 * w * t))  # noqa: E731
        cols = [(t, wave(t)) for t in (-math.pi + 2 * math.pi * i / nu for i in range(nu))]
    cols = [(t, f, 0) for t, f in cols]
    if not st.get("slit"):
        return cols
    ts_, fs = [c[0] for c in cols], [c[1] for c in cols]
    f_at = lambda t: float(np.interp(t, ts_, fs, period=2 * math.pi))  # noqa: E731
    trim = [x / r for x in st["stripe"]] if st["stripe"] else []
    add = []
    for t0 in slit_ts(st):
        add += [(t0, f_at(t0), -1), (t0, f_at(t0), 1)] + [(t0 + sg * d, f_at(t0 + sg * d), 0)
                                                          for d in trim for sg in (-1, 1)]
    near = lambda t: any(abs(t - x[0]) < SLIT["clear"] / r for x in add)  # noqa: E731  (no sliver faces)
    return sorted([c for c in cols if not near(c[0])] + add, key=lambda c: (c[0], c[2]))


def slit_ts(st):
    """Hull angles of the style's slits (+ the character's left)."""
    return [sd * SLIT["t"] for sd in st["slit"]["sides"]] if st.get("slit") else []


def fabric_bases(fabric):
    """(main, trim) untinted bases of a FABRICS entry."""
    f = FABRICS[fabric]
    if f is None:
        return at.base_decor_mats()
    f = dict(f)
    sheen = f.pop("sheen", at.SHEEN)
    return (pp.pbr_mat("decor_" + fabric, dict(at.DECOR, **f), sheen=sheen),
            pp.pbr_mat("decor_borde_" + fabric, dict(at.DECOR_BORDE, **dict(f, **FABRICS_BORDE.get(fabric, {}))),
                       sheen=sheen))


def skirt_mats(i, fabric=None):
    """[main, trim] tinted decor materials for PALETTE[i], with the skirt's own overrides."""
    name, main, trim = at.PALETTE[i]
    d0, d1 = fabric_bases(fabric or FABRIC)
    main, light = SKIRT_COLOURS.get(name, (main, False))
    tag = "falda_" + name.replace(" ", "_")
    return [at.tinted(d1 if light else d0, main, tag), at.tinted(d1, trim, tag + "_ribete")]


def skirt_ring(C, edge, st, mats):
    """The closed skirt: one single-layer grid all the way round (stripe rows exact), weights Hips -> the
    UpperLeg of its side (t >= 0 left), fading to Hips at the front and back centre (CENTRE) so there is no
    seam; 'libre_f' 0 at the top to 1 at the hem. Left-side vertices first (Sit_L / fit_follow use that).
    A slit (st['slit'], see SLIT) parts the ring at the sides below its top: the edges open
    into a V (neighbouring columns slide with them over SLIT['fade']) with the hem roll and the stripe
    turning up along them. Returns (object, left vertex count)."""
    bot, rin = edge
    hem = lambda t: st["hem"] - st["back_drop"] * (1 - math.cos(t)) / 2  # noqa: E731
    top = lambda t: bot(t) + st["tuck"]  # noqa: E731
    slit = st.get("slit")
    r_slit = C.r(SLIT["t"], hem(SLIT["t"])) if slit else 0.17
    yoke = slit and slit["yoke"]
    cols = columns(st, r_slit)

    def room(t):            # under the anchor's inner face at the tuck
        return rin(t) - C.r(t, bot(t) + 0.5 * st["tuck"]) - ab.SEAM

    def push(t, z, f):
        down = bot(t) - z
        v = min(1.0, max(0.0, down / (bot(t) - hem(t))))
        d = st["depth"] if st["kind"] == "tablas" else st["wave_depth"]
        dep = d * f * al.smooth(down / st["open"]) * (st["depth_top"] + (1 - st["depth_top"]) * v)
        bell = st["bell"] * (1 - st["side"] * math.sin(t) ** 2)
        if yoke:            # ref 29: flat fitted yoke, the pleated flounce flaring out below its seam
            below = hem(t) + yoke * (bot(t) - hem(t)) - z
            dep *= al.smooth(below / SLIT["yoke_open"])
            bell = bell * max(0.0, down) + SLIT["yoke_flare"] * max(0.0, below)
        else:
            bell *= max(0.0, down)
        p = max(st["ease"], min(0.006, room(t))) + bell + dep
        return min(p, max(st["ease"], room(t))) if down < 0.004 else p

    def slit_top(t0):
        return hem(t0) + slit["height"] * (bot(t0) - hem(t0))

    def shift(t, e, z):
        """Slide of column t (edge side e) at height z: each slit edge opens gap / 2 at the hem,
        closing to 0 at the slit top; neighbours follow, fading over SLIT['fade'] (no folding over)."""
        if not slit:
            return 0.0
        out = 0.0
        for t0 in slit_ts(st):
            u = t - t0
            if abs(u) < SLIT["fade"]:
                sg = e if abs(u) < 1e-9 else math.copysign(1.0, u)
                o = 0.5 * slit["gap"] / r_slit * al.smooth((slit_top(t0) - z) / (slit_top(t0) - hem(t0)))
                out += sg * o * (1 - abs(u) / SLIT["fade"])
        return out

    stripe = st["stripe"]
    fixed = [0.0] + (list(stripe) if stripe else [])     # rows at these heights over the hem
    bm = bmesh.new()
    dl = bm.verts.layers.deform.verify()
    lib = bm.verts.layers.float.new("libre_f")
    lt, lr = bm.verts.layers.float.new("t_f"), bm.verts.layers.float.new("ramp_f")
    hips = ab.GROUPS.index("Hips")
    legs = ab.GROUPS.index("LeftUpperLeg"), ab.GROUPS.index("RightUpperLeg")
    ff, fbk = st["follow"]

    def zs_of(t):
        lo, hi = hem(t), top(t)
        z0 = lo + fixed[-1]
        return [lo + d for d in fixed[:-1]] + [z0 + (hi - z0) * j / st["rows"] for j in range(st["rows"] + 1)]

    grid = [None] * len(cols)
    for i in range(len(cols)):
        t, f, e = cols[i]
        fw = (1 + math.cos(t)) / 2
        taper = al.smooth(min(abs(t), math.pi - abs(t)) / CENTRE)
        span = bot(t) - hem(t)
        twin = grid[i - 1] if e == 1 else None      # the -1 edge at the same t, made just before
        col = []
        for j, z in enumerate(zs_of(t)):
            if twin and z >= slit_top(t) - 1e-6:
                col.append(twin[j])                  # above the slit top the two edges are one vertex
                continue
            tp = t + shift(t, e, z)
            v = bm.verts.new(C.point(tp, z, push(tp, z, f)))
            down = bot(t) - z
            v[lt] = t
            v[lr] = al.smooth(down / (st["ramp"] * span))
            s = (ff * fw + fbk * (1 - fw)) * v[lr] * taper
            v[dl][hips] = 1.0 - s
            if s > 1e-4:
                v[dl][legs[1 if t < 0 else 0]] = s
            v[lib] = al.smooth(down / span)
            col.append(v)
        grid[i] = col
    edge_vs = {c[0] for c in grid}                   # hem row
    slit_faces = set()
    n = len(cols)
    for i in range(n):
        a, b = grid[i], grid[(i + 1) % n]
        if cols[i][2] == -1:                         # the slit gap between the two edges: no faces
            edge_vs |= {v for v in a if v not in b} | {v for v in b if v not in a}
            continue
        for j in range(len(a) - 1):     # row 1 is the stripe band when there is one
            fc_ = bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
            fc_.material_index = 1 if stripe and j == 1 else 0
            if slit and stripe:          # the stripe turns up along the slit edges, to the slit top
                tm = cols[i][0] + 0.5 * ((cols[(i + 1) % n][0] - cols[i][0]) % (2 * math.pi))
                u = min(abs(tm - t0) for t0 in slit_ts(st))
                if stripe[0] / r_slit < u < stripe[1] / r_slit and a[j].co.z < slit_top(cols[i][0]):
                    fc_.material_index = 1
    pp.outward(bm, C.origin(0.0, st["hem"]))
    roll = pm.ROLL
    pm.ROLL = st["hem_roll"]
    old = set(bm.faces)
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary and e.verts[0] in edge_vs and e.verts[1] in edge_vs])
    pm.ROLL = roll
    for f in bm.faces:      # the hem lip in the skirt colour (pm_roll_edges paints it 1)
        if f not in old:
            f.material_index = 0
    bm.verts.sort(key=lambda v: v[lt] < 0)           # left side first, the hem lips (appended) included
    nl = sum(1 for v in bm.verts if v[lt] >= 0)
    ob = ab.obj(bm, "falda", mats)
    return ob, nl


def skirt(body, rig, brief, anchor, st, keys, name=NAME):
    """The whole skirt, rest pose, rigged; anchor: the breastplate or the plate belt it hangs under."""
    pg.reset_pose(rig)
    C = hull([body, brief], st)
    edge = fl.peto_edge(anchor, C)
    mats = skirt_mats(st["palette"], st.get("fabric"))
    ob, nl = skirt_ring(C, edge, st, mats)
    ob.name = ob.data.name = name
    me = ob.data
    lay = {}
    for k in ("libre_f", "t_f", "ramp_f"):
        lay[k] = [0.0] * len(me.vertices)
        me.attributes[k].data.foreach_get("value", lay[k])
        me.attributes.remove(me.attributes[k])
    vals = lay["libre_f"]
    ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    for d, k in zip(ca.data, vals):
        d.color = (k, k, k, 1.0)
    me.color_attributes.active_color = ca
    me.color_attributes.render_color_index = me.color_attributes.find(at.FREE_ATTR)
    pm.sharpen(ob)
    pp.world_uv(ob)
    for g in list(ob.vertex_groups):
        if not any(g.index in {x.group for x in v.groups} for v in me.vertices):
            ob.vertex_groups.remove(g)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    ob["rareza"] = RARITY
    assert sum(v.co.x for v in me.vertices[:nl]) > 0, "left half not first"
    fit_follow(ob, body, rig, nl, lay["t_f"], lay["ramp_f"])
    if keys:
        fp.copy_keys(ob, body, rig)
        sit_keys(ob, body, rig, nl, lay)
    lone = sum(1 for v in me.vertices if sum(g.weight for g in v.groups) < 1e-4)
    assert lone == 0, "%s: %d unweighted verts" % (name, lone)
    print("%s: %s, %d verts, %d tris, hem %.3f, bell %.2f, top z %.3f (front) %.3f (side)" % (
        name, st["kind"], len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons), st["hem"], st["bell"],
        edge[0](0.0), edge[0](math.pi / 2)))
    return ob


# ------------------------------------------------------------------ seated corrective keys

def pose_walk_back(r, k):
    """al.pose_walk mirrored: the left thigh back, the right one forward."""
    pg.pose_arms_down(r, k)
    pg.rotw(r, "LeftUpperLeg", (1, 0, 0), 22)
    pg.rotw(r, "LeftLowerLeg", (1, 0, 0), 35)
    pg.rotw(r, "RightUpperLeg", (1, 0, 0), -32)
    pg.rotw(r, "RightLowerLeg", (1, 0, 0), 22)


FIT_POSES = (al.pose_walk, pose_walk_back, fb.pose_guard)


def skin_mats(rig):
    return {pb.name: pb.matrix @ rig.data.bones[pb.name].matrix_local.inverted() for pb in rig.pose.bones}


def fit_follow(ob, body, rig, nl, tcol, ramp, sk=FIT):
    """Lower the thigh share to what walking and the guard need. A wide hem skinned 0.9 to the thigh swings
    up with it like a stiff disc; on Hips it hangs, and only where the thigh would come through does it
    have to follow. Per vertex, the least share (steps of sk['step']) that clears the bare body by
    sk['clear'] in FIT_POSES; per column the hem share = max(need / ramp), dilated over sk['blur'] columns
    each side, + margin, times the ramp again, never above the style's share."""
    me = ob.data
    n = len(me.vertices)
    gi = {g.name: g.index for g in ob.vertex_groups}
    legs = {gi[k] for k in ("LeftUpperLeg", "RightUpperLeg") if k in gi}
    rest = [v.co.copy() for v in me.vertices]
    cap = [sum(g.weight for g in v.groups if g.group in legs) for v in me.vertices]
    need = [0.0] * n
    for fn in FIT_POSES:
        fb.set_pose(rig, fn)
        bvh, nrms = fl.bare_body(body)
        M = skin_mats(rig)
        for j in range(n):
            if cap[j] < 1e-4:
                continue
            Ml = M["LeftUpperLeg" if j < nl else "RightUpperLeg"]
            s = need[j]
            while s < cap[j]:
                p = (M["Hips"] * (1 - s) + Ml * s) @ rest[j]
                loc, _, i, d = bvh.find_nearest(p, 0.3)
                if loc is None or (d >= sk["clear"] and ((p - loc).dot(nrms[i]) > 0 or not fl.inside(bvh, p))):
                    break
                s += sk["step"]
            need[j] = min(cap[j], s)
    pg.reset_pose(rig)
    cols = {}
    for j in range(n):
        cols.setdefault((j < nl, round(tcol[j], 4)), []).append(j)
    for half in (True, False):
        keys = sorted(k for k in cols if k[0] == half)
        k_col = [max([need[j] / ramp[j] for j in cols[k] if ramp[j] > 0.05] or [0.0]) for k in keys]
        b = sk["blur"]
        leg = "LeftUpperLeg" if half else "RightUpperLeg"
        for c, key in enumerate(keys):
            kc = max(k_col[max(0, c - b):c + b + 1]) + sk["margin"]
            for j in cols[key]:
                s = min(cap[j], kc * ramp[j])
                ob.vertex_groups["Hips"].add([j], 1.0 - s, "REPLACE")
                if s > 1e-4:
                    ob.vertex_groups[leg].add([j], s, "REPLACE")
                elif leg in ob.vertex_groups:
                    ob.vertex_groups[leg].remove([j])
    hem = [j for j in range(n) if ramp[j] > 0.99]
    share = lambda j: sum(g.weight for g in me.vertices[j].groups if g.group in legs)  # noqa: E731
    print("fit follow: hem thigh share %.2f mean, %.2f max (style %.2f mean)" % (
        sum(share(j) for j in hem) / len(hem), max(share(j) for j in hem), sum(cap[j] for j in hem) / len(hem)))


def sit_keys(ob, body, rig, nl, lay, sk=DRAPE, seat=None):
    """Sit_L / Sit_R from a cloth drape in the sitting pose: start with the front on the lap (thigh share
    sk['start'][0] at the hem) and the back hanging from the hips (start[1]), the top pinned on the
    skinning; then gravity, edge / diagonal / two-step lengths of the rest mesh, the bare body and the seat
    plane (everywhere: the sides spread out on the seat, the back lies on it; seat(q) -> z overrides it for
    a long skirt that falls past the seat). The result goes back to
    rest through the real weights (ab.unpose). Sit_L moves the left half (the first nl vertices)."""
    me = ob.data
    n = len(me.vertices)
    rest = [v.co.copy() for v in me.vertices]
    R = np.array([tuple(c) for c in rest])
    pg.reset_pose(rig)
    fl.pose_sit(rig, 1.0)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    P = np.array([tuple(ob.matrix_world @ v.co) for v in ev.to_mesh().vertices])
    ev.to_mesh_clear()
    M = skin_mats(rig)
    X = P.copy()
    for j in range(n):
        fw = (1 + math.cos(lay["t_f"][j])) / 2
        s = (sk["start"][0] * fw + sk["start"][1] * (1 - fw)) * lay["ramp_f"][j]
        X[j] = tuple((M["Hips"] * (1 - s) + M["LeftUpperLeg" if j < nl else "RightUpperLeg"] * s) @ rest[j])
    pin = np.array([lay["libre_f"][j] < sk["pin"] for j in range(n)])
    X[pin] = P[pin]
    # constraints: edges, quad diagonals (shear), two-step pairs through a vertex (bend, keeps the pleats)
    nb = [set() for _ in range(n)]
    pairs = {}
    for e in me.edges:
        a, b = e.vertices
        nb[a].add(b)
        nb[b].add(a)
        pairs[tuple(sorted((a, b)))] = 1.0
    for p in me.polygons:
        vs = p.vertices
        if len(vs) == 4:
            for a, b in ((vs[0], vs[2]), (vs[1], vs[3])):
                pairs.setdefault(tuple(sorted((a, b))), 1.0)
    for v in range(n):
        ls = sorted(nb[v])
        for i, a in enumerate(ls):
            for c in ls[i + 1:]:
                pairs.setdefault((a, c), sk["bend"])
    A = np.array([k[0] for k in pairs])
    B = np.array([k[1] for k in pairs])
    W = np.array(list(pairs.values()))[:, None]
    L = np.linalg.norm(R[B] - R[A], axis=1)
    cnt = np.zeros(n)
    np.add.at(cnt, A, 1)
    np.add.at(cnt, B, 1)
    cnt = np.maximum(cnt, 1)[:, None]
    bvh, nrms = fl.bare_body(body)
    floor = fl.seat_z(body, rig) + sk["clear"]
    free = [j for j in range(n) if not pin[j]]
    pb = rig.pose.bones
    thighs = [(pb[sd + "UpperLeg"].head.copy(), pb[sd + "LowerLeg"].head.copy()) for sd in ("Left", "Right")]

    def out_of(q, i, loc):
        """Inside the body: out radially from the nearest thigh bone (neighbours all go the same way; the
        nearest face sent them to opposite sides of the thigh and tore the cloth), else along the face."""
        best = None
        for a, b in thighs:
            ab_ = b - a
            u = max(0.0, min(1.0, (q - a).dot(ab_) / ab_.length_squared))
            c = a + ab_ * u
            if (q - c).length < 0.11 and (best is None or (q - c).length < (q - best).length):
                best = c
        if best is not None and (q - best).length > 1e-4:
            d = (q - best).normalized()
            hit = bvh.ray_cast(q, d, 0.2)[0]
            if hit is not None:
                return hit + d * sk["clear"]
        return loc + nrms[i] * sk["clear"]
    Xp = X.copy()
    for step in range(sk["steps"] + sk["relax"]):
        V = (X - Xp) * sk["damp"]
        Xp = X.copy()
        if step < sk["steps"]:
            X = X + V
            X[:, 2] -= sk["g"]
        for _ in range(sk["iters"]):
            d = X[B] - X[A]
            ln = np.maximum(np.linalg.norm(d, axis=1), 1e-9)
            c = (((ln - L) / ln)[:, None] * d) * 0.5 * W
            acc = np.zeros_like(X)
            np.add.at(acc, A, c)
            np.add.at(acc, B, -c)
            X = X + acc / cnt
            X[pin] = P[pin]
        inside = 0
        for j in free:      # contact: out of the body and onto the seat, velocity killed (friction)
            q = Vector(X[j])
            hit = False
            fz = seat(q) + sk["clear"] if seat else floor
            if q.z < fz:
                q.z, hit = fz, True
            loc, _, i, dist = bvh.find_nearest(q, 0.3)
            if loc is not None:
                out = (q - loc).dot(nrms[i]) >= 0
                if not out and fl.inside(bvh, q):
                    q, hit, inside = out_of(q, i, loc), True, inside + 1
                elif dist < sk["clear"]:
                    q, hit = loc + (q - loc).normalized() * sk["clear"], True
            if hit:
                X[j] = tuple(q)
                Xp[j] = X[j]
        if step % 40 == 0 or step == sk["steps"] + sk["relax"] - 1:
            print("sit drape step %d: %d verts pushed out of the body" % (step, inside))
    names = {g.index: g.name for g in ob.vertex_groups}
    back = []
    for j, v in enumerate(me.vertices):
        tot = sum(g.weight for g in v.groups)
        acc = Matrix.Diagonal((0, 0, 0, 0))
        for g in v.groups:
            acc = acc + M[names[g.group]] * (g.weight / tot)
        back.append(acc.inverted() @ (ob.matrix_world.inverted() @ Vector(X[j])))
    pg.reset_pose(rig)
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    for sd, rng in (("L", range(nl)), ("R", range(nl, n))):
        kb = ob.shape_key_add(name="Sit_" + sd, from_mix=False)
        for j in range(n):
            kb.data[j].co = rest[j]
        for j in rng:
            kb.data[j].co = back[j]
        kb.value = 0.0
    fl.pose_sit(rig, 1.0)   # check: the keys at 1 in the sitting pose give the target
    fl.drive_sit_keys(rig, [ob])
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    err = max((ob.matrix_world @ v.co - Vector(X[j])).length for j, v in enumerate(ev.to_mesh().vertices))
    ev.to_mesh_clear()
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, [ob])
    assert err < 1e-3, "sit keys: round trip off by %.4f m" % err
    moved = max((back[j] - rest[j]).length for j in range(n))
    print("sit keys: largest move %.3f m, seat z %.3f" % (moved, floor - sk["clear"]))


# ------------------------------------------------------------------ hip plates over the skirt

def hip_plates(body, rig, brief, sk, anchor, mats, belt, keys, name):
    """fl.hip_plate (the base one under the peto, or HIP_BELT under the belt) measured OVER the skirt:
    the hull reads the skirt's outer face, so the plate rests on the pleats and the skirt top stays tucked
    under it (book 4.4). 100 % Hips, above the hip joint like the base plates."""
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, [sk])
    C = fl.hip_cover([body, brief, sk])
    edge = fl.peto_edge(anchor, C)
    st = dict(fl.HIP_BELT if belt else fl.HIP, **HIP_OVER)
    ob = ab.finish(fl.hip_plate(C, edge, st, mats), name, body, rig, False)
    if keys:
        fp.copy_keys(ob, body, rig)
    return ob


# ------------------------------------------------------------------ stockings

def medias(body, rig, st, keys, name=MEDIAS_NAME):
    """The body's leg skin cut at st['top'] and st['cut'], one subdivision, pushed out; a lifted top band
    (exact loop, material 1) and rolled lips; tela / tela_borde (charcoal). Body weights and keys."""
    me = body.data.copy()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    gi = {g.name: g.index for g in body.vertex_groups}
    want = {gi[b] for b in LEG_BONES}
    skin = next(i for i, m in enumerate(me.materials) if m and m.name.endswith(ab.BODY_SKIN_MAT))
    ok = [sum(g.weight for g in v.groups if g.group in want) > 0.5 for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(ok[v.index] for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    for co, no in (((0, 0, st["top"]), (0, 0, -1)), ((0, 0, st["cut"]), (0, 0, 1))):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                               plane_co=co, plane_no=no, clear_inner=True)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    zb = st["top"] - st["band"]
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0, 0, zb), plane_no=(0, 0, 1))     # exact band loop
    bm.normal_update()
    for v in bm.verts:
        n = noise.noise(Vector((abs(v.co.x) * 12, v.co.y * 12, v.co.z * 55)))
        v.co += v.normal * (st["ease"] + st["folds"] * n + st["band_lift"] * (v.co.z > zb - 1e-5))
    for f in bm.faces:
        f.material_index = 1 if f.calc_center_median().z > zb else 0
    roll = pm.ROLL
    pm.ROLL = st["hem"]
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    pm.ROLL = roll
    for f in bm.faces:      # the bottom lip (hidden in the greave) stays stocking colour
        if f.calc_center_median().z < zb:
            f.material_index = 0
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    for m in ("tela", "tela_borde"):
        me.materials.append(ab.cloth_mat(m))
    for f in me.polygons:   # materials.clear() does not touch the indices, but keep them explicit
        f.material_index = 1 if f.center.z > zb + 1e-4 else 0
    pp.harden(ob, st["thick"])
    used = {x.group for v in me.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob.vertex_groups if g.index not in used]:
        ob.vertex_groups.remove(g)
    pm.sharpen(ob)
    pp.world_uv(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    ob["rareza"] = RARITY
    if keys:
        fp.copy_keys(ob, body, rig)
    print("%s: top %.3f, %d verts, %d tris" % (name, st["top"], len(me.vertices),
                                              sum(len(p.vertices) - 2 for p in me.polygons)))
    return ob


# ------------------------------------------------------------------ variants

def variant(seed):
    """(skirt style, stocking style or None, kit archetype) for seed. The kit cut comes from
    femenina_variantes.archetype (top, boots, pauldrons) with the plate skirt taken out."""
    r = random.Random(seed * 104729 + 7)
    kind = r.choice(("tablas", "tablas", "vuelo"))
    hem = r.uniform(*HEM)
    lo = r.uniform(0.008, 0.030)
    st = dict(FALDA, kind=kind, hem=hem, follow=FOLLOW[kind], pleats=r.choice(range(12, 25, 2)), bell=r.uniform(*BELL[kind]),
              depth=r.uniform(0.009, 0.016), waves=r.choice((5, 6, 7)), palette=r.randrange(len(at.PALETTE)),
              stripe=(lo, lo + r.uniform(0.006, 0.012)) if r.random() < 0.5 else None)
    kit = dict(fv.archetype(seed), skirt=None)
    want = r.random() < 0.6
    top = min(r.uniform(*MEDIAS_TOP), hem - ZETTAI)
    ms = dict(MEDIAS, top=top) if want and top >= fl.BOOT_TOPS[kit["boots"]] + BOOT_SHOW else None
    st["hips"] = r.random() < 0.5 and HIPS_ON     # hip plates over the skirt (ref 26); drawn last: older seeds keep their look
    slit = dict(sides=r.choice(((1,), (-1,))) if r.random() < SLIT["one_side"] else (1, -1),
                height=r.uniform(*SLIT["height"]), gap=r.uniform(*SLIT["gap"]),
                yoke=r.uniform(*SLIT["yoke_at"]) if r.random() < SLIT["yoke"] else None)
    st["slit"] = slit if r.random() < SLIT["chance"] else None      # drawn after: older seeds keep their look
    return st, ms, kit


def slit_text(sl):
    return "tajo %s %.2f%s" % ({(1,): "izq", (-1,): "der"}.get(tuple(sl["sides"]), "ambos"), sl["height"],
                               ", canesu %.2f" % sl["yoke"] if sl["yoke"] else "")


def find_seed(pred, start=1):
    return next(s for s in range(start, 5000) if pred(*variant(s)))


def describe(seed):
    st, ms, kit = variant(seed)
    return "seed %d: %s%s, hem %.3f, bell %.2f, %s%s, kit top %s, boots %s, stockings %s" % (
        seed, st["kind"], " %d" % st["pleats"] if st["kind"] == "tablas" else " waves %d" % st["waves"],
        st["hem"], st["bell"], at.PALETTE[st["palette"]][0],
        (" stripe %.3f-%.3f" % st["stripe"] if st["stripe"] else "") + (", hip plates" if st["hips"] else "")
        + (", " + slit_text(st["slit"]) if st["slit"] else ""),
        kit["top"], kit["boots"],
        "%.3f" % ms["top"] if ms else "none")


REF26 = lambda st, ms, kit: (st["kind"] == "tablas" and st["palette"] == 1 and st["stripe"] and ms  # noqa: E731
                             and kit["top"] == "completa" and kit["boots"] == "rodilla")
REF27 = lambda st, ms, kit: (st["kind"] == "tablas" and st["palette"] == 4 and not st["stripe"]  # noqa: E731
                             and not ms and kit["top"] == "completa" and kit["boots"] == "muslo")


def build_seed(body, rig, mats, head, seed, keys):
    """The full female kit of fv for seed (archetype from variant()), the plate faldar or the belt's hip
    plates left out, the cloth skirt under the breastplate or belt, stockings if the seed has them."""
    st, ms, kit = variant(seed)
    arch, hip = fv.archetype, fl.hip_plate
    fv.archetype = lambda s: kit
    fl.hip_plate = lambda *a: []      # no hip plates over the cloth (they sat where the skirt hangs)
    try:
        objs = fv.build_kit(body, rig, mats, head, seed)
    finally:
        fv.archetype, fl.hip_plate = arch, hip
    if "faldar" in objs:              # full peto: the skirt replaces the belly plate
        bpy.data.objects.remove(objs.pop("faldar"))
    anchor = objs.get("cinturon") or objs["peto"]
    objs["falda"] = skirt(body, rig, objs["pantalon"], anchor, st, keys, "falda_v%d" % seed)
    if st["hips"]:
        objs["caderas"] = hip_plates(body, rig, objs["pantalon"], objs["falda"], anchor, mats,
                                     "cinturon" in objs, keys, "caderas_v%d" % seed)
    if ms:
        objs["medias"] = medias(body, rig, ms, keys, "medias_v%d" % seed)
    return objs


# ------------------------------------------------------------------ checks and sheet

POSES = [("de pie", pg.pose_arms_down), ("paso", al.pose_walk), ("guardia", fb.pose_guard),
         ("sent 45", fl.pose_sit45), ("sent 90", fl.pose_sit)]


def hands_in(body, sk):
    """Hand and finger vertices (arms down) behind the skirt's outer face: the hands through the flare."""
    hand = {g.index for g in body.vertex_groups if any(k in g.name for k in al.ARM_BONES[1:])}
    bvh, nrms = ab.tree(sk, normals=True)
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    bad = 0
    for v in me.vertices:
        if sum(g.weight for g in v.groups if g.group in hand) > 0.5:
            p = body.matrix_world @ v.co
            loc, _, i, _ = bvh.find_nearest(p, 0.05)
            bad += loc is not None and (p - loc).dot(nrms[i]) < -0.002
    ev.to_mesh_clear()
    return bad


def report(body, rig, objs, tag):
    """Vertices inside the body without arms (rays and nearest normal), in the brief, in the anchor and
    (stockings) in the knee and greave plates; all poses with the heel pose and the Sit keys as Unity."""
    sk, md = objs["falda"], objs.get("medias")
    for lab, fn in POSES:
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, [sk])
        kb = sk.data.shape_keys.key_blocks if sk.data.shape_keys else {}
        msg = ["poke %-6s %-8s" % (tag, lab)]
        if "Sit_L" in kb:
            msg.append("Sit %.2f/%.2f" % (kb["Sit_L"].value, kb["Sit_R"].value))
        msg.append("falda rays %d normal %d" % (fl.poke_rays(body, sk), al.poke_bare(body, sk)))
        msg.append("in brief %d" % ab.poke(objs["pantalon"], sk)[0])
        if fn is pg.pose_arms_down:
            msg.append("hands in skirt %d" % hands_in(body, sk))
        if "caderas" in objs:
            msg.append("in caderas %d, caderas body %d" % (ab.poke(objs["caderas"], sk)[0],
                                                          al.poke_bare(body, objs["caderas"])))
        for k in ("cinturon", "peto"):
            if k in objs:
                msg.append("in %s %d" % (k, ab.poke(objs[k], sk)[0]))
                break
        if md is not None:
            msg.append("medias body %d" % al.poke_bare(body, md))
            for k in ("rodilleras", "grebas"):
                if k in objs:
                    msg.append("in %s %d" % (k, ab.poke(objs[k], md)[0]))
        print(", ".join(msg))
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, [sk])


def bench(rig, body):
    """fv.bench, wide (a chair seat): the cloth sides lie on the seat plane past the thighs. The plate
    skirt sheets keep fv's narrow stool."""
    ob = fv.bench(rig, body)
    ob.scale = (2.0, 1.0, 1.0)
    ob.location.x = 0.0
    return ob


def shots(rig, body, objs, label, tag, views):
    mods = ab.outlines([body] + objs)
    out = []
    for i, (lab, rz, fn, fr) in enumerate(views):
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, objs)
        seat = bench(rig, body) if fn is fl.pose_sit else None
        out.append(ap.tile(rig, rz, "%s, %s" % (label, lab), os.path.join(TILES, "%s%d.png" % (tag, i)), *fr(rig)))
        if seat:
            bpy.data.objects.remove(seat)
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, objs)
    ab.drop_outlines(mods)
    return out


FIX = lambda fr: (lambda rig: fr)  # noqa: E731
ROW1 = [("frente", 0, pg.pose_arms_down, FIX(ALONE)), ("tres cuartos", -35, pg.pose_arms_down, FIX(ALONE)),
        ("perfil", -90, pg.pose_arms_down, FIX(ALONE)), ("espalda", 180, pg.pose_arms_down, FIX(ALONE))]
KIT_FR = fv.at_hips(-0.22, 1.20)
EXTRA = [("paso", -70, al.pose_walk, KIT_FR), ("sentada", -45, fl.pose_sit, KIT_FR),
         ("perfil", -90, pg.pose_arms_down, KIT_FR)]


def telas_sheet(body, rig, base, mats_kit):
    """Fabric comparison: columns FABRICS; rows blue with the stripe (seed 366's style) and white (seed 16's),
    waist to mid-thigh close-ups at three quarters, then the full kit (seed 366) at three quarters. One skirt
    per colour, its materials swapped per fabric."""
    close = fv.at_hips(-0.12, 0.42)
    for o in bpy.data.objects:
        if o.type == "MESH" and o is not body:
            o.hide_render = o not in (base["peto"], base["pantalon"])
    rows = []
    for tag, seed in (("azul", 366), ("blanco", 16)):
        st = variant(seed)[0]
        sk = skirt(body, rig, base["pantalon"], base["peto"], st, False, "falda_" + tag)
        line = []
        for fab in FABRICS:
            for k, m in enumerate(skirt_mats(st["palette"], fab)):
                sk.data.materials[k] = m
            line += shots(rig, body, [base["peto"], base["pantalon"], sk], "%s, %s" % (fab, tag), "t%s%s" % (tag, fab),
                          [("tres cuartos", -35, pg.pose_arms_down, close)])
        rows.append(line)
        bpy.data.objects.remove(sk)
    for o in bpy.data.objects:
        if o.type == "MESH" and o is not body:
            o.hide_render = True
    fc.ac.HEAD_C = fc.HEAD_C
    kit = build_seed(body, rig, mats_kit, fc.measure_head(body), 366, False)
    st = variant(366)[0]
    line = []
    for fab in FABRICS:
        for k, m in enumerate(skirt_mats(st["palette"], fab)):
            kit["falda"].data.materials[k] = m
        line += shots(rig, body, list(kit.values()), "%s, kit" % fab, "tk%s" % fab,
                      [("tres cuartos", -35, pg.pose_arms_down, FIX(fl.FULL))])
    rows.append(line)
    pg.stitch(rows, TELAS_SHEET)


# the slit sheet: the base skirt with a notch, both sides mid, one side high, the ref 29 yoke (one and both)
SLIT_SHOW = [dict(sides=(1, -1), height=0.25, gap=0.050, yoke=None),
             dict(sides=(1, -1), height=0.55, gap=0.070, yoke=None),
             dict(sides=(1,), height=0.85, gap=0.090, yoke=None),
             dict(sides=(1,), height=0.80, gap=0.070, yoke=0.50),
             dict(sides=(1, -1), height=0.65, gap=0.070, yoke=0.55)]


def slit_sheet(body, rig, base):
    """The base skirt with each SLIT_SHOW slit (no keys): front, three quarters, side and walking."""
    hide = base["falda"].hide_render
    base["falda"].hide_render = True
    t_pose = lambda r, k: None  # noqa: E731  (arms out: the hanging hands hide the slit at the side)
    views = [("frente", 0, pg.pose_arms_down, FIX(ALONE)), ("tres cuartos", -35, pg.pose_arms_down, FIX(ALONE)),
             ("perfil, pose T", -90, t_pose, FIX(ALONE)), ("perfil der, pose T", 90, t_pose, FIX(ALONE)),
             ("paso", -70, al.pose_walk, FIX(ALONE))]
    rows = []
    for i, sl in enumerate(SLIT_SHOW):
        sk = skirt(body, rig, base["pantalon"], base["peto"], dict(FALDA, slit=sl), False, "falda_tajo%d" % i)
        rows.append(shots(rig, body, [base["peto"], base["pantalon"], sk, base["medias"]], slit_text(sl),
                          "s%d" % i, views))
        bpy.data.objects.remove(sk)
    pg.stitch(rows, SLIT_SHEET)
    base["falda"].hide_render = hide


def main(args):
    keys = "nokeys" not in args
    os.makedirs(TILES, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=fb.ALL_BLEND)
    for o in bpy.data.objects:      # a selected body gets its UVs remapped by world_uv
        o.select_set(False)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_f"], ob["humano_f_rig"], ob[fp.NAME]
    body.hide_render = False
    mats = list(peto.data.materials[:3])
    fl.heel_lift(body, rig)
    base = {k: ob[k + "_f"] for k in ("pantalon", "faldar", "rodilleras", "grebas", "hombreras", "coderas", "brazales")}
    base["peto"] = peto
    base["falda"] = skirt(body, rig, base["pantalon"], peto, FALDA, keys)
    base["medias"] = medias(body, rig, MEDIAS, keys)
    bpy.data.objects.remove(base.pop("faldar"))     # the skirt hangs from the breastplate here
    if "telas" in args:
        return telas_sheet(body, rig, base, mats)
    report(body, rig, base, "base")
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    if "nosheet" not in args:
        for o in ob:
            if o.type == "MESH" and o is not body:
                o.hide_render = o not in (peto, base["pantalon"], base["falda"], base["medias"])
        rows = [shots(rig, body, [peto, base["pantalon"], base["falda"], base["medias"]], "falda sola", "a", ROW1)]
        slit_sheet(body, rig, base)
        if "nokits" not in args:
            for o in ob:
                if o.type == "MESH" and o is not body:
                    o.hide_render = True
            r26, r27 = find_seed(REF26), find_seed(REF27)
            seeds = [r26, r27] + [s for s in (1, 2, 3, 5, 8, 12) if s not in (r26, r27)][:4]
            for s in range(1, 13):
                print(describe(s))
            fc.ac.HEAD_C = fc.HEAD_C
            head = fc.measure_head(body)
            for i, sd in enumerate(seeds):
                print("sheet " + describe(sd) + (" (ref 26)" if sd == r26 else " (ref 27)" if sd == r27 else ""))
                objs = build_seed(body, rig, mats, head, sd, keys)
                report(body, rig, objs, "s%d" % sd)
                lab = "semilla %d%s" % (sd, " (ref 26)" if sd == r26 else " (ref 27)" if sd == r27 else "")
                views = [("frente", 0, pg.pose_arms_down, KIT_FR), ("tres cuartos", -35, pg.pose_arms_down, KIT_FR),
                         ("espalda", 180, pg.pose_arms_down, KIT_FR), EXTRA[i % len(EXTRA)]]
                rows.append(shots(rig, body, list(objs.values()), lab, "k%d" % sd, views))
                for o in objs.values():
                    bpy.data.objects.remove(o)
        pg.stitch(rows, SHEET)
    if "export" in args:
        import gotica_casco as gc     # its export keeps custom props (rareza)
        for name in PIECES:
            bpy.ops.wm.open_mainfile(filepath=ALL_BLEND)
            for o in list(bpy.data.objects):
                if o.type == "MESH" and o.name not in (name, "humano_f"):
                    bpy.data.objects.remove(o)
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            gc.export(bpy.data.objects["humano_f_rig"], [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])
            o = bpy.data.objects[name]
            ca = o.data.color_attributes
            print("verify %s: rareza %s, keys %s, colour %s" % (
                name, o.get("rareza"), [k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else [],
                [c.name for c in ca]))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
