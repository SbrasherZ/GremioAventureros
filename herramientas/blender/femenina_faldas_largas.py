"""Family B cloth skirt for the female heavy kit (body humano_f): a long skirt (hem at the shin or the
ankle) hanging from under the breastplate or the plate belt, open at the front from the waist or the hip
down so the legs show walking, optional high-low hem (short front, long back; ref femenina_24), optional
white underskirt (plain or zigzag hem; ref femenina_25), contrasting trim along the opening and the hem,
and plates by seed: long tassets over the hips on the cloth (ref 25), full plate legs under it (ref 24),
both or none. The base piece is falda_larga_f (Comun).

    blender --background --factory-startup --python femenina_faldas_largas.py [-- nokeys nosheet nokits export]

Built on femenina_faldas (family A: fabrics, colours, fit_follow, sit_keys, hands_in, shots), femenina_piernas
(hip_cover, peto_edge, plate_skirt + sit_keys for the tassets) and femenina_variantes (kit archetypes)
without editing them beyond family A's fabric table and sit_keys' seat hook. Cloth for Unity Cloth as family
A: one layer, `libre` 0 at the anchor to 1 at the hem, two halves (each follows its own thigh with weights
measured walking, fit_follow), so no piece spans between the legs; Sit_L / Sit_R from a seated drape.
Needs salida/Armaduras/brazos_f.blend. Out: salida/Armaduras/faldas_largas_f.blend, falda_larga_f.blend/.fbx
with `export`, docs/galeria/personajes/femenina_faldas_largas.png.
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
from mathutils import Matrix, Vector  # noqa: E402

import armadura_brazos as ab  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_peto_mcp as pm  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import armadura_tela as at  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_casco as fc  # noqa: E402
import femenina_faldas as ff  # noqa: E402
import femenina_peto as fp  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import femenina_variantes as fv  # noqa: E402
import personajes_galeria as pg  # noqa: E402

K = fp.K
NAME = "falda_larga_f"
ALL_BLEND = os.path.join(ap.OUT, "faldas_largas_f.blend")
SHEET = os.path.join(pg.GAL, "femenina_faldas_largas.png")
TILES = os.path.join(ap.OUT, "_tiles_fem_faldas_largas")
RARITY = "Comun"

# ------------------------------------------------------------------ style (every number named)
# Heights (heel pose lifts all 5 cm): knee 0.548, ankle bone ~0.10, mid shin ~0.33.
HEM_ANKLE = (0.12, 0.17)
HEM_SHIN = (0.28, 0.36)
OV = 0.03                   # rad: the halves overlap this far past x = 0 where they meet
LARGA = dict(
    hem=0.14,               # hem z at the back (the lowest point)
    hilo=0.02,              # the front hem this much higher than the back ((1 + cos t) / 2) ** HILO_P
    open=True,              # open at the front
    open_from=0.10,         # the opening starts this far below the anchor (0: from the waist; ~0.10: the hip)
    open_len=0.30,          # and widens over this drop to its full width
    open_w=0.55,            # half angle of the opening at full width (rad from the front centre)
    ease=0.0015, tuck=0.012,
    bell=0.20,              # outward per metre below the anchor
    side=0.5,               # share of the bell taken off at the sides (the hands)
    waves=5,                # drape folds per half (cos 2w t + cos 3w t)
    wave_depth=0.050,       # at the hem; 0 under the anchor
    trim=0.022,             # trim band width along the opening and above the hem (m), or None
    trim_col="oro",         # TRIMS key: the palette's own trim colour or gold
    palette=1, fabric="lana",
    follow=(0.9, 0.8),      # thigh share cap at the hem, front / back (fit_follow lowers it)
    ramp=0.12,              # m below the anchor over which Hips ramps to the thigh share (family A's 40 % of
                            # its length; 40 % of a long skirt left the top on Hips and the thigh came through)
    step=0.0035,
    rows=40, cols=56,       # rows above the trim; columns per half
    hang_z=0.93,
    hem_roll=(0.0012, 0.003),
    under=None,             # underskirt: None, "liso" or "zigzag"
    plates="ninguna",       # ninguna / escarcelas / piernas / ambas
)
HILO_P = 1.5
HILO = (0.18, 0.34)         # high-low: front this much higher than the back (ankle hems only)
OPEN_W = (0.35, 0.75)
OPEN_FROM = (0.0, 0.10)     # waist or hip
BELL = (0.14, 0.26)
TRIM = (0.015, 0.030)
TRIMS = dict(paleta=None, oro=(0.85, 0.66, 0.26))
FABRIC_PICK = ("lana", "lana", "raso", "terciopelo")
# Underskirt (enagua): white, under the outer one by construction: its bell is a share of the outer's and
# the outer stands its fold depth + LAYER_GAP further out (both add only outward terms).
ENAGUA = dict(short=0.03, bell_k=0.85, wave_depth=0.010, waves=4, teeth=10, tooth=0.040, palette=4, cols=60)
LAYER_GAP = 0.004
MATCH_BIN = 0.03            # rad: angle bins in which underskirt and outer take the same thigh share
# Long tassets over the skirt (ref 25): fl.plate_skirt measured over the cloth, only the lames whose centre
# lies in KEEP (deg from the front), no bell of their own (the hull already flares with the cloth).
ESCARCELA = dict(rows=3, lames=6, drop=0.18, keep=(30, 110), bell=0.0, slit="none")
ESC_DROP = (0.12, 0.24)
# Seated keys: a position-based drape crumpled the long cloth into a ball on the bench (layers crossing
# 836-1240 at 90 deg), a shape built from paths read as boxes; now a Blender cloth run (SIT_SIM, below).
FIT_POSES = ff.FIT_POSES
LONG_FR = (0.62, 1.30)      # row 1 frame (pivot z, ortho): waist to floor
KIT_FR = fv.at_hips(-0.15, 1.75)


# ------------------------------------------------------------------ skirt

def hull(objs, hem):
    C = fl.hip_cover(objs, zr=(hem - 0.06, 1.14 * K))
    for i in range(len(C.zs) - 2, -1, -1):
        if C.zs[i] < LARGA["hang_z"]:
            C.R[i] = np.maximum(C.R[i], C.R[i + 1])
    return C


def long_mats(st):
    """[main, trim]: family A's fabric bases, palette tint, trim from the palette or gold."""
    name, main, trim = at.PALETTE[st["palette"]]
    d0, d1 = ff.fabric_bases(st["fabric"])
    main, light = ff.SKIRT_COLOURS.get(name, (main, False))
    tag = "falda_" + name.replace(" ", "_")
    tc = TRIMS[st["trim_col"]]
    return [at.tinted(d1 if light else d0, main, tag),
            at.tinted(d1, tc or trim, tag + ("_" + st["trim_col"] if tc else "_ribete"))]


def wave(st, t):
    w = st["waves"]
    return 0.5 + 0.5 * (0.65 * math.cos(2 * w * t) + 0.35 * math.cos(3 * w * t))


def long_half(C, edge, st, mats, side, under):
    """One half (side +1 = the character's left). Outer: columns run from the opening edge te(z) (moving
    with the drop) to the back seam, the first one a trim width in; under: fixed columns, exact at the
    zigzag tips and valleys, closed at the front (overlap at x = 0)."""
    bot, rin = edge
    tb = math.pi + OV
    if under:
        hem_u = st["hem"] + ENAGUA["short"] + (ENAGUA["tooth"] if st["under"] == "zigzag" else 0.0)
        if st["under"] == "zigzag":
            P = math.pi / ENAGUA["teeth"]
            ts = sorted({-OV, tb} | {k * P + q * P / 4 for k in range(ENAGUA["teeth"]) for q in range(4)}
                        | {math.pi})
        else:
            ts = [-OV + (tb + OV) * i / ENAGUA["cols"] for i in range(ENAGUA["cols"] + 1)]

        def lo(t):
            if st["under"] != "zigzag":
                return hem_u
            ph = (t / P) % 1.0
            return hem_u - ENAGUA["tooth"] * (1 - abs(ph - 0.5) * 2)
        ncol = len(ts) - 1
    else:
        lo = lambda t: st["hem"] + st["hilo"] * ((1 + math.cos(t)) / 2) ** HILO_P  # noqa: E731
        ncol = st["cols"]
    top = lambda t: bot(t) + st["tuck"]  # noqa: E731
    bell_k = ENAGUA["bell_k"] if under else 1.0
    wdep = ENAGUA["wave_depth"] if under else st["wave_depth"]
    layer = 0.0 if under or not st["under"] else ENAGUA["wave_depth"] + LAYER_GAP
    sw = dict(st, waves=ENAGUA["waves"]) if under else st

    def room(t):
        return rin(t) - C.r(t, bot(t) + 0.5 * st["tuck"]) - ab.SEAM

    def seam_step(t):
        if side < 0:
            return 0.0
        u = min(abs(t), abs(t - math.pi))
        return st["step"] * al.smooth((2 * OV - u) / OV)

    def push(t, z):
        down = bot(t) - z
        bell = st["bell"] * bell_k * (1 - st["side"] * math.sin(t) ** 2)
        p = max(st["ease"], min(0.006, room(t))) + bell * max(0.0, down) + fold(t, z)
        return min(p, max(st["ease"], room(t))) if down < 0.004 else p

    def fold(t, z):         # the outward terms over the smooth base: kept as an offset in the seated shape
        down = bot(t) - z
        v = min(1.0, max(0.0, down / (bot(t) - lo(t))))
        dep = wdep * wave(sw, t) * al.smooth(down / 0.08) * v ** 0.8
        return dep + seam_step(t) + layer * al.smooth(down / 0.03)

    def te(t, z):           # opening edge angle at the drop of (t, z)
        if under or not st["open"]:
            return -OV
        g = al.smooth((bot(t) - z - st["open_from"]) / st["open_len"])
        return -OV + (st["open_w"] + OV) * g

    trim = None if under else st["trim"]

    def tcol(k, z, t):
        if under:
            return ts[k]
        e = te(t, z)
        if not trim:
            return e + (tb - e) * k / ncol
        dt = trim / max(0.1, C.r(e, z) + st["bell"] * max(0.0, bot(e) - z))
        return e if k == 0 else e + dt + (tb - e - dt) * (k - 1) / (ncol - 1)

    fixed = [0.0] + ([trim] if trim else [])
    nrow = st["rows"]

    def zrow(j, t):
        lo_, hi_ = lo(t), top(t)
        if j < len(fixed) - 1:
            return lo_ + fixed[j]
        z0 = lo_ + fixed[-1]
        return z0 + (hi_ - z0) * (j - len(fixed) + 1) / nrow

    bm = bmesh.new()
    dl = bm.verts.layers.deform.verify()
    lib = bm.verts.layers.float.new("libre_f")
    lt, lr = bm.verts.layers.float.new("t_f"), bm.verts.layers.float.new("ramp_f")
    lc = bm.verts.layers.float.new("col_f")
    ld, lf = bm.verts.layers.float.new("down_f"), bm.verts.layers.float.new("fold_f")
    hips, leg = ab.GROUPS.index("Hips"), ab.GROUPS.index("LeftUpperLeg")
    ff_, fbk = st["follow"]
    grid = []
    for k in range(ncol + 1):
        col = []
        for j in range(len(fixed) + nrow):
            t = tcol(k, 0.5, 0.3)
            for _ in range(5):      # the column moves with z (opening), z with t (hem, anchor)
                z = zrow(j, t)
                t = tcol(k, z, t)
            z = zrow(j, t)
            v = bm.verts.new(C.point(side * t, z, push(t, z)))
            down = bot(t) - z
            span = bot(t) - lo(t)
            v[lt], v[lc] = side * t, k
            b_ = st["bell"] * bell_k * (1 - st["side"] * math.sin(t) ** 2)
            v[ld] = down * math.sqrt(1 + b_ * b_)    # arc length below the anchor (the bell slants the column)
            v[lf] = fold(t, z)
            v[lr] = al.smooth(down / st["ramp"])
            fw = (1 + math.cos(t)) / 2
            s = (ff_ * fw + fbk * (1 - fw)) * v[lr]
            v[dl][hips] = 1.0 - s
            if s > 1e-4:
                v[dl][leg] = s
            v[lib] = al.smooth(down / span)
            col.append(v)
        grid.append(col)
    for k, (a, b) in enumerate(zip(grid, grid[1:])):
        for j in range(len(a) - 1):
            band = trim and (k == 0 or j == 0)
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1])).material_index = 1 if band else 0
    pp.outward(bm, C.origin(0.0, (st["hem"] + 0.9) / 2))
    edge_vs = {c[0] for c in grid}
    if not under and st["open"]:
        edge_vs |= set(grid[0][:-1])
    roll = pm.ROLL
    pm.ROLL = st["hem_roll"]
    old = set(bm.faces)
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary and e.verts[0] in edge_vs and e.verts[1] in edge_vs])
    pm.ROLL = roll
    for f in bm.faces:      # lips in the trim colour where there is a trim
        if f not in old:
            f.material_index = 1 if trim else 0
    ob = ab.obj(bm, "falda_larga_%s" % ("L" if side > 0 else "R"), mats)
    if side < 0:            # book 6 / family A: rename, do not add (armadura_tela's empty RightUpperLeg)
        for g in [g for g in ob.vertex_groups if g.name.startswith("Right")]:
            ob.vertex_groups.remove(g)
        for g in ob.vertex_groups:
            g.name = g.name.replace("Left", "Right")
    return ob


def seat_fn(body, rig):
    """Seat of the sheet's bench (ff.bench: fv.bench x 2 wide) under the sitting pose, the floor elsewhere:
    a long skirt falls off the seat's front edge down the shins."""
    hy = (rig.matrix_world @ rig.pose.bones["Hips"].head).y
    zs = fl.seat_z(body, rig)
    y0, y1 = hy - 0.10 - 0.24, hy - 0.10 + 0.24
    return lambda q: zs if abs(q.x) < BENCH_HALF and y0 < q.y < y1 else 0.0


BENCH_HALF = 0.30           # half width of the sheet bench (family A's chair): at 0.45 the sides lay out flat to its edge like a tablecloth


def bench(rig, body):
    ob = fv.bench(rig, body)
    ob.scale = (2 * BENCH_HALF / 0.30, 1.0, 1.0)
    ob.location.x = 0.0
    return ob


LAY = {}                    # skirt name -> (left half vertex count, layers): for add_keys after match_layers


def add_keys(layers, body, rig):
    """Body keys, then Sit_L / Sit_R of all cloth layers at once: the last frame of a cloth run from
    standing down onto the sheet bench (sim_cloth, SIT_SIM), taken back to rest through the weights."""
    for ob in layers:
        fp.copy_keys(ob, body, rig)
    for ob in layers:
        fl.drive_sit_keys(rig, [ob])
    X = sim_cloth(layers, body, rig, fl.pose_sit, SIT_SIM, seat=True)
    for ob, x in zip(layers, X):
        keys_from_targets(ob, x, rig)
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, layers)


def keys_from_targets(ob, X, rig, names=("Sit_L", "Sit_R")):
    """Shape keys that, skinned in the current pose with the keys at 1, give the world points X: back to
    rest with r = (sum w M)^-1 p (ab.unpose); names[0] moves the left half (the first nl vertices)."""
    nl = LAY[ob.name][0]
    me = ob.data
    n = len(me.vertices)
    rest = [v.co.copy() for v in me.vertices]
    M = {pb.name: pb.matrix @ rig.data.bones[pb.name].matrix_local.inverted() for pb in rig.pose.bones}
    gn = {g.index: g.name for g in ob.vertex_groups}
    back = []
    for j, v in enumerate(me.vertices):
        tot = sum(g.weight for g in v.groups)
        acc = Matrix.Diagonal((0, 0, 0, 0))
        for g in v.groups:
            acc = acc + M[gn[g.group]] * (g.weight / tot)
        back.append(acc.inverted() @ (ob.matrix_world.inverted() @ X[j]))
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    keys = []
    for nm, rng in zip(names, (range(nl), range(nl, n))):
        kb = ob.shape_key_add(name=nm, from_mix=False)
        for j in range(n):
            kb.data[j].co = rest[j]
        for j in rng:
            kb.data[j].co = back[j]
        kb.value = 1.0
        keys.append(kb)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    err = max((ob.matrix_world @ v.co - X[j]).length for j, v in enumerate(ev.to_mesh().vertices))
    ev.to_mesh_clear()
    for kb in keys:
        kb.value = 0.0
    assert err < 1e-3, "%s %s: round trip off by %.4f m" % (ob.name, names, err)
    print("%s %s: largest move %.3f m" % (ob.name, names[0][:-2], max((back[j] - rest[j]).length for j in range(n))))


def match_layers(a, b):
    """Both layers take, per angle round the axis and per half, the larger hem thigh share of the two
    (fit_follow's column share = share / ramp), times their own ramp. With their own fitted shares the outer
    one went through the underskirt walking (355-464); matching vertex to nearest vertex left the hem rows
    and the back seam (the halves overlap past x = 0) unmatched, and picking the leg by the sign of x put a
    right-half vertex on LeftUpperLeg."""
    ang = lambda co: math.atan2(co.x - al.AXIS[0], -(co.y - al.AXIS[1]))  # noqa: E731
    data = {}
    for o in (a, b):
        nl, lay = LAY[o.name]
        names = {g.index: g.name for g in o.vertex_groups}
        rows = []
        for v in o.data.vertices:
            s = sum(g.weight for g in v.groups if names[g.group].endswith("UpperLeg"))
            r = lay["ramp_f"][v.index]
            rows.append((v.index < nl, ang(v.co), s / r if r > 0.5 else None, r))
        data[o.name] = rows
    bins = {}               # (left half, angle bin) -> largest column share of either layer
    for rows in data.values():
        for left, t, kc, _ in rows:
            if kc is not None:
                k = (left, round(t / MATCH_BIN))
                bins[k] = max(bins.get(k, 0.0), kc)
    for o in (a, b):
        changed = 0
        for v, (left, t, _, r) in zip(o.data.vertices, data[o.name]):
            kc = max(bins.get((left, round(t / MATCH_BIN) + d), 0.0) for d in (-1, 0, 1))
            s = min(0.95, kc * r)
            leg = "LeftUpperLeg" if left else "RightUpperLeg"
            if leg not in o.vertex_groups:
                o.vertex_groups.new(name=leg)
            old = sum(g.weight for g in v.groups if g.group == o.vertex_groups[leg].index)
            if s > old + 1e-3:
                o.vertex_groups["Hips"].add([v.index], 1.0 - s, "REPLACE")
                o.vertex_groups[leg].add([v.index], s, "REPLACE")
                changed += 1
        print("match layers: %s took the larger share at %d verts" % (o.name, changed))


def long_skirt(body, rig, brief, anchor, st, keys, name, under=False):
    pg.reset_pose(rig)
    C = hull([body, brief], st["hem"])
    edge = fl.peto_edge(anchor, C)
    mats = long_mats(dict(st, palette=ENAGUA["palette"], trim_col="paleta") if under else st)
    left = long_half(C, edge, st, mats, 1, under)
    nl = len(left.data.vertices)
    ob = ab.join([left, long_half(C, edge, st, mats, -1, under)], name)
    me = ob.data
    lay = {}
    for k in ("libre_f", "t_f", "ramp_f", "col_f", "down_f", "fold_f"):
        lay[k] = [0.0] * len(me.vertices)
        me.attributes[k].data.foreach_get("value", lay[k])
        me.attributes.remove(me.attributes[k])
    ca = me.color_attributes.new(at.FREE_ATTR, "FLOAT_COLOR", "POINT")
    for d, k in zip(ca.data, lay["libre_f"]):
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
    ff.fit_follow(ob, body, rig, nl, lay["col_f"], lay["ramp_f"])
    LAY[ob.name] = (nl, lay)
    if keys:
        add_keys([ob], body, rig)
    lone = sum(1 for v in me.vertices if sum(g.weight for g in v.groups) < 1e-4)
    assert lone == 0, "%s: %d unweighted verts" % (name, lone)
    print("%s: %s, %d verts, %d tris, hem %.3f hilo %.3f, open %s w %.2f from %.2f, bell %.2f, fabric %s" % (
        name, "enagua " + str(st["under"]) if under else "falda", len(me.vertices),
        sum(len(p.vertices) - 2 for p in me.polygons), st["hem"], st["hilo"], st["open"], st["open_w"],
        st["open_from"], st["bell"], st["fabric"]))
    return ob


# ------------------------------------------------------------------ tassets over the cloth

def tassets(body, rig, brief, layers, anchor, mats, est, keys, name):
    """fl.plate_skirt measured over the cloth (hull of body, brief and skirt layers), keeping only the lames
    in est['keep']: long tassets on the hips with the cloth tucked under them (book 4.4). Weights and the
    Sit keys as the plate skirt (fl.sit_keys)."""
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, layers)
    sk = dict(fl.SKIRT, **{k: v for k, v in est.items() if k != "keep"})
    C = fl.hip_cover([body, brief] + layers, zr=(fl.CROTCH - sk["drop"] - 0.06, 1.14 * K))
    edge = fl.peto_edge(anchor, C)
    parts = fl.plate_skirt(C, edge, sk, mats, fl.skin_weights(body, fl.SKIN_BONES))
    n, nl = sk["rows"], sk["lames"]
    gap = sk["gap"] * al.D2R
    w = (math.pi - nl * gap) / nl
    k0, k1 = (a * al.D2R for a in est["keep"])
    keep = [i for i in range(nl) if k0 <= gap / 2 + i * (w + gap) + w / 2 <= k1]
    out = []
    for i in range(nl):
        for k in range(n):
            o = parts[i * n + k]
            (out.append(o) if i in keep else bpy.data.objects.remove(o))
    riv = parts[-1]
    bm = bmesh.new()
    bm.from_mesh(riv.data)
    ang = lambda v: math.atan2(abs(v.co.x - al.AXIS[0]), -(v.co.y - al.AXIS[1]))  # noqa: E731
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not (k0 - 0.05 < ang(v) < k1 + 0.05)], context="VERTS")
    bm.to_mesh(riv.data)
    bm.free()
    out.append(riv)
    for o in out:           # armadura_tela's empty RightUpperLeg in ab.GROUPS: the mirror's rename made .001
        for g in [g for g in o.vertex_groups if g.name.startswith("Right")]:
            o.vertex_groups.remove(g)
    ob = ab.finish(out, name, body, rig, False)
    ob["rareza"] = RARITY
    if keys:
        fp.copy_keys(ob, body, rig)
        fl.sit_keys(ob, body, rig, sk)
    print("%s: lames %s of %d, %d tris" % (name, keep, nl, sum(len(p.vertices) - 2 for p in ob.data.polygons)))
    return ob


# ------------------------------------------------------------------ variants

def variant(seed):
    r = random.Random(seed * 15485863 + 11)
    ankle = r.random() < 0.6
    st = dict(LARGA, hem=r.uniform(*(HEM_ANKLE if ankle else HEM_SHIN)),
              hilo=r.uniform(*HILO) if ankle and r.random() < 0.4 else LARGA["hilo"],
              open_from=r.choice(OPEN_FROM), open_w=r.uniform(*OPEN_W), bell=r.uniform(*BELL),
              waves=r.choice((4, 5, 6, 7)), wave_depth=r.uniform(0.040, 0.065),
              palette=r.randrange(len(at.PALETTE)),
              trim=r.uniform(*TRIM) if r.random() < 0.6 else None, trim_col=r.choice(tuple(TRIMS)),
              fabric=r.choice(FABRIC_PICK), under=r.choice((None, None, "liso", "zigzag")),
              plates=r.choice(("ninguna", "escarcelas", "piernas", "ambas")))
    est = dict(ESCARCELA, drop=r.uniform(*ESC_DROP), lames=r.choice((5, 6)), rows=r.choice((2, 3)))
    kit = dict(fv.archetype(seed), skirt=None)
    if st["plates"] in ("piernas", "ambas"):
        kit["boots"] = "muslo"
    return st, est, kit


def describe(seed):
    st, est, kit = variant(seed)
    return ("seed %d: hem %.3f%s, open w %.2f from %.2f, bell %.2f, waves %d, %s %s, trim %s, under %s, "
            "plates %s (esc rows %d drop %.2f), kit top %s boots %s") % (
        seed, st["hem"], " hilo %.2f" % st["hilo"] if st["hilo"] > 0.1 else "", st["open_w"], st["open_from"],
        st["bell"], st["waves"], at.PALETTE[st["palette"]][0], st["fabric"],
        "%.3f %s" % (st["trim"], st["trim_col"]) if st["trim"] else "none", st["under"], st["plates"],
        est["rows"], est["drop"], kit["top"], kit["boots"])


REF25 = lambda st, est, kit: (st["palette"] == 1 and st["trim"] and st["trim_col"] == "oro"  # noqa: E731
                              and st["under"] == "zigzag" and st["plates"] == "escarcelas" and st["hilo"] < 0.1
                              and st["hem"] < 0.2 and st["open_w"] > 0.5 and kit["top"] == "completa")
REF24 = lambda st, est, kit: (st["hilo"] > 0.1 and st["plates"] == "piernas" and not st["under"]  # noqa: E731
                              and st["open_w"] > 0.5 and st["fabric"] in ("raso", "lana"))


def build_seed(body, rig, mats, head, seed, keys):
    st, est, kit = variant(seed)
    arch, hip, belt = fv.archetype, fl.hip_plate, fl.BELT
    fv.archetype = lambda s: kit
    fl.hip_plate = lambda *a: []
    if st["plates"] not in ("escarcelas", "ambas"):     # only cloth tucks under the belt: it can sit closer
        fl.BELT = dict(belt, ease=fl.BELT_CLOTH_EASE)
    try:
        objs = fv.build_kit(body, rig, mats, head, seed)
    finally:
        fv.archetype, fl.hip_plate, fl.BELT = arch, hip, belt
    if "faldar" in objs:
        bpy.data.objects.remove(objs.pop("faldar"))
    anchor = objs.get("cinturon") or objs["peto"]
    layers = []
    if st["under"]:
        objs["enagua"] = long_skirt(body, rig, objs["pantalon"], anchor, st, False, "enagua_v%d" % seed, under=True)
        layers.append(objs["enagua"])
    objs["falda"] = long_skirt(body, rig, objs["pantalon"], anchor, st, False, "falda_larga_v%d" % seed)
    layers.append(objs["falda"])
    if len(layers) == 2:
        match_layers(*layers)
    if keys:
        add_keys(layers, body, rig)
    if st["plates"] in ("escarcelas", "ambas"):
        objs["escarcelas"] = tassets(body, rig, objs["pantalon"], layers, anchor, mats, est, keys,
                                     "escarcelas_v%d" % seed)
    return objs


# ------------------------------------------------------------------ walk tiles: cloth simulation
# The skinned walk pose is not what the game shows: Unity Cloth swings the skirt off the legs with capsule
# colliders (book 17 / 18). The walk tiles show a Blender cloth run with the same colliders: stand -> walk
# over WALK_SIM frames (bone bases slerped, heel pose on), skirt layers pinned by 1 - libre, the last frame
# rendered. Collider sizes (Unity uses the same): sphere pairs on the bones, radius = leg skin median from the
# bone segment + an allowance for the plates on it (CAPSULES).
# tension 10 / bending 0.3 crumpled the ankle-length cloth round the shin like wet paper (seed 4)
# fps: the cloth depends on it (book 19.7); 24 is what the kit .blend files carried (factory default)
WALK_SIM = dict(fps=24, frames=24, hold=12, quality=8, mass=0.2, tension=25.0, bending=2.0, air=1.0, dist=0.006, layer=0.006,
                pin_span=1.0)    # pin weight 1 - libre / pin_span (walk: 1 - libre, as Unity's maxDistance)
# Sitting (author 2026-11-22: the built path shape read as boxes / tablecloths): the same cloth run from
# standing down onto the bench, 30 frames + 15 rest; the bench slides in from 0.6 m behind over 20 frames
# Pinned by 1 - libre the goal springs held the front panels out where the thigh weights swing them (the
# skirt stood out like a lifted bell): sitting, only the band under the anchor is pinned (libre < 0.15).
SIT_SIM = dict(WALK_SIM, frames=30, hold=15, bench_from=0.6, bench_in=20, pin_span=0.15)
CAPSULES = dict(            # bone from, bone to, extra radius over the measured skin (plates), ends
    muslo=("UpperLeg", "LowerLeg", 0.020),      # thigh: knee cop / thigh wrap stand ~2 cm
    canilla=("LowerLeg", "Foot", 0.022),        # shin: greave ~2 cm
)
COLLIDER_FRICTION = 50.0    # Blender cloth friction on the colliders (default 5): the front panels slid off the rising thighs
HIP_CONE = (0.06, 0.10)     # hip cone: Hips head up / down offsets (m) of its two spheres; radii measured


def _sphere_pair(a, b, ra, rb, bone, name, rig):
    """Closed convex hull of two spheres (Unity's ClothSphereColliderPair), 100 % on bone, rest pose."""
    bm = bmesh.new()
    for c, r in ((a, ra), (b, rb)):
        g = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=r)
        bmesh.ops.translate(bm, vec=c, verts=g["verts"])
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.vertex_groups.new(name=bone).add(list(range(len(me.vertices))), 1.0, "REPLACE")
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    ob.modifiers.new("Collision", "COLLISION")
    ob.collision.thickness_outer = 0.004
    ob.collision.cloth_friction = COLLIDER_FRICTION
    ob.hide_render = True
    return ob


def colliders(body, rig):
    """Thigh and shin capsules per leg and a hip cone, sized from the body (rest pose), printed for Unity."""
    pg.reset_pose(rig)
    bn = rig.data.bones
    me = body.data
    gi = {g.name: g.index for g in body.vertex_groups}
    out = []
    for sd in ("Left", "Right"):
        for key, (b0, b1, extra) in CAPSULES.items():
            a, b = bn[sd + b0].head_local, bn[sd + b1].head_local
            ab_ = b - a
            g = gi[sd + b0]
            ds = []
            for v in me.vertices:
                if sum(x.weight for x in v.groups if x.group == g) > 0.5:
                    u = (v.co - a).dot(ab_) / ab_.length_squared
                    if 0.1 < u < 0.9:
                        ds.append((v.co - (a + ab_ * u)).length)
            ds.sort()
            r = ds[len(ds) // 2] + extra       # median: p90 caught the knee bulk (shin 0.098, wrapped the cloth)
            out.append(_sphere_pair(a, b, r, r, sd + b0, "col_%s_%s" % (key, sd), rig))
            if sd == "Left":
                print("collider %s: %s -> %s, length %.3f m, radius %.3f m (skin median %.3f + %.3f)" % (
                    key, b0, b1, ab_.length, r, r - extra, extra))
    h = bn["Hips"].head_local
    up, dn = h + Vector((0, 0, HIP_CONE[0])), h - Vector((0, 0, HIP_CONE[1]))
    bvh = ab.tree(body)
    rad = []
    for c in (up, dn):      # half width of the hips at that height (rays from the side)
        hit = bvh.ray_cast(c + Vector((0.4, 0, 0)), Vector((-1, 0, 0)), 0.4)
        rad.append(0.4 - hit[3] if hit[0] is not None else 0.15)
    out.append(_sphere_pair(up, dn, rad[0], rad[1], "Hips", "col_cadera", rig))
    print("collider cadera: Hips head +%.2f / -%.2f m, radii %.3f / %.3f m" % (HIP_CONE[0], HIP_CONE[1], *rad))
    return out


def sim_cloth(layers, body, rig, fn, sk, seat=False):
    """Blender cloth run of layers from standing (arms down, heel pose) into fn's pose over sk['frames']
    (bone bases slerped) + sk['hold'] rest frames; pinned by 1 - libre; colliders: leg capsules, hip cone
    and, for sitting, the sheet bench as a box sliding in from behind while the hips go down (a box already
    in place cut through the hanging skirt). With an underskirt (layers = [enagua, falda]) two passes: the
    underskirt alone, then the outer skirt with the underskirt's recorded frames as a moving collider (one
    pass with both as cloth left 240-289 outer vertices inside it). Returns the last frame's world points per
    layer; leaves the rig in fn's pose."""
    scene = bpy.context.scene
    fb.set_pose(rig, pg.pose_arms_down)
    A = {pb.name: pb.matrix_basis.copy() for pb in rig.pose.bones}
    scene.render.fps, scene.render.fps_base = sk["fps"], 1.0     # book 19.7
    fb.set_pose(rig, fn)
    B = {pb.name: pb.matrix_basis.copy() for pb in rig.pose.bones}
    box = None
    if seat:
        box = bench(rig, body)      # placed under the final pose
        box.parent = None
        box.modifiers.new("Collision", "COLLISION")
        box.collision.thickness_outer = 0.004
        box.collision.cloth_friction = COLLIDER_FRICTION
        box.hide_render = True
        y_end = box.location.y
    end = sk["frames"] + sk["hold"]

    def pose_at(f):
        k = al.smooth(min(1.0, (f - 1) / sk["frames"]))
        for pb in rig.pose.bones:
            la, ra, sa = A[pb.name].decompose()
            lb, rb, sb = B[pb.name].decompose()
            pb.matrix_basis = Matrix.LocRotScale(la.lerp(lb, k), ra.slerp(rb, k), sa.lerp(sb, k))
        if box:
            box.location.y = y_end + sk["bench_from"] * (1 - al.smooth(min(1.0, (f - 1) / sk["bench_in"])))
        bpy.context.view_layer.update()

    cols = colliders(body, rig)
    for ob in layers:
        ob.hide_viewport = True

    def run(ob, follow=None):
        """Simulate one cloth copy of ob; follow = (proxy, frames of world points) moved each frame."""
        c = ob.copy()
        c.data = ob.data.copy()
        c.name = ob.name + "_sim"
        scene.collection.objects.link(c)
        c.hide_viewport = False
        for kb in (c.data.shape_keys.key_blocks if c.data.shape_keys else []):
            kb.value = 0.0
        lib = c.data.color_attributes[at.FREE_ATTR]
        pin = c.vertex_groups.new(name="pin")
        for i, d in enumerate(lib.data):
            w = max(0.0, 1.0 - d.color[0] / sk["pin_span"])
            if w > 1e-3:
                pin.add([i], w, "REPLACE")
        m = c.modifiers.new("Cloth", "CLOTH")
        s = m.settings
        s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
        s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = sk["tension"]
        s.bending_stiffness = sk["bending"]
        s.vertex_group_mass = "pin"
        s.pin_stiffness = 1.0
        m.collision_settings.distance_min = sk["dist"]
        m.collision_settings.use_self_collision = False
        m.point_cache.frame_start, m.point_cache.frame_end = 1, end
        frames = []
        scene.frame_set(1)
        for f in range(1, end + 1):
            pose_at(f)
            if follow:
                px, fr = follow
                px.data.vertices.foreach_set("co", [x for p in fr[f - 1] for x in p])
                px.data.update()
            scene.frame_set(f)
            ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
            frames.append([c.matrix_world @ v.co for v in ev.to_mesh().vertices])
            ev.to_mesh_clear()
        bpy.data.objects.remove(c)
        return frames

    out = []
    if len(layers) == 2:
        under = run(layers[0])
        me = layers[0].data.copy()
        px = bpy.data.objects.new("enagua_colision", me)
        scene.collection.objects.link(px)
        px.shape_key_clear()
        px.vertex_groups.clear()
        px.modifiers.new("Collision", "COLLISION")
        px.collision.thickness_outer = sk["layer"]
        px.hide_render = True
        px.data.vertices.foreach_set("co", [x for p in under[0] for x in p])
        px.data.update()
        outer = run(layers[1], (px, under))
        bpy.data.objects.remove(px)
        out = [under[-1], outer[-1]]
    else:
        out = [run(layers[0])[-1]]
    for c in cols + ([box] if box else []):
        bpy.data.objects.remove(c)
    for ob in layers:
        ob.hide_viewport = False
    scene.frame_set(1)
    fb.set_pose(rig, fn)
    return out


def sim_walk(layers, body, rig, fn=None, sk=WALK_SIM):
    """Static world-space copies of the last walk frame (sim_cloth), parented to the rig (ap.tile turns it);
    prints skirt vertices inside the body skinned and simulated."""
    fn = fn or al.pose_walk
    X = sim_cloth(layers, body, rig, fn, sk)
    out = []
    for ob, x in zip(layers, X):
        me = ob.data.copy()
        st = bpy.data.objects.new(ob.name + "_paso", me)
        bpy.context.scene.collection.objects.link(st)
        st.shape_key_clear()
        me.vertices.foreach_set("co", [c for p in x for c in p])
        me.update()
        st.parent = rig
        out.append(st)
    for ob in layers:
        fl.drive_sit_keys(rig, [ob])
    for ob, st in zip(layers, out):
        print("walk sim %s: inside the body by rays skinned %d -> cloth %d (normal %d -> %d)" % (
            ob.name, fl.poke_rays(body, ob), fl.poke_rays(body, st), al.poke_bare(body, ob), al.poke_bare(body, st)))
    if len(out) == 2:
        print("walk sim: outer inside underskirt skinned %d -> cloth %d" % (
            ab.poke(layers[0], layers[1])[0], ab.poke(out[0], out[1])[0]))
    pg.reset_pose(rig)
    return out


# ------------------------------------------------------------------ checks and sheet

def report(body, rig, objs, tag):
    sk = objs["falda"]
    keyed = [o for o in objs.values() if o.data.shape_keys]
    for lab, fn in ff.POSES:
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, keyed)
        msg = ["poke %-6s %-8s" % (tag, lab)]
        for k in ("falda", "enagua"):
            if k in objs:
                o = objs[k]
                msg.append("%s rays %d normal %d, in brief %d" % (k, fl.poke_rays(body, o), al.poke_bare(body, o),
                                                                  ab.poke(objs["pantalon"], o)[0]))
                if fn is pg.pose_arms_down:
                    msg.append("hands in %s %d" % (k, ff.hands_in(body, o)))
        if "enagua" in objs:
            msg.append("falda in enagua %d" % ab.poke(objs["enagua"], sk)[0])
        if "escarcelas" in objs:
            e = objs["escarcelas"]
            msg.append("escarcelas rays %d, falda in escarcelas %d" % (fl.poke_rays(body, e), ab.poke(e, sk)[0]))
        for k in ("cinturon", "peto"):
            if k in objs:
                msg.append("falda in %s %d" % (k, ab.poke(objs[k], sk)[0]))
                break
        for k in ("rodilleras", "grebas"):
            if k in objs:
                msg.append("falda in %s %d" % (k, ab.poke(objs[k], sk)[0]))
        print(", ".join(msg))
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, keyed)


FIX = ff.FIX
ROW1 = [("frente", 0, pg.pose_arms_down, FIX(LONG_FR)), ("tres cuartos", -35, pg.pose_arms_down, FIX(LONG_FR)),
        ("perfil", -90, pg.pose_arms_down, FIX(LONG_FR)), ("espalda", 180, pg.pose_arms_down, FIX(LONG_FR))]
KIT_VIEWS = [("frente", 0, pg.pose_arms_down, KIT_FR), ("tres cuartos", -35, pg.pose_arms_down, KIT_FR),
             ("paso", -60, al.pose_walk, KIT_FR), ("sentada", -40, fl.pose_sit, KIT_FR)]


def main(args):
    keys = "nokeys" not in args
    os.makedirs(TILES, exist_ok=True)
    ff.TILES = TILES        # ff.shots writes its tiles there
    ff.bench = bench        # and draws this wider bench under the sitting pose
    bpy.ops.wm.open_mainfile(filepath=fb.ALL_BLEND)
    for o in bpy.data.objects:
        o.select_set(False)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_f"], ob["humano_f_rig"], ob[fp.NAME]
    body.hide_render = False
    mats = list(peto.data.materials[:3])
    fl.heel_lift(body, rig)
    base = {k: ob[k + "_f"] for k in ("pantalon", "faldar", "rodilleras", "grebas", "hombreras", "coderas", "brazales")}
    base["peto"] = peto
    bpy.data.objects.remove(base.pop("faldar"))
    base["falda"] = long_skirt(body, rig, base["pantalon"], peto, LARGA, keys, NAME)
    report(body, rig, base, "base")
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    seeds_arg = [int(a) for a in args if a.isdigit()]
    if "nosheet" not in args:
        for o in ob:
            if o.type == "MESH" and o is not body:
                o.hide_render = o not in (peto, base["pantalon"], base["falda"])
        rows = [ff.shots(rig, body, [peto, base["pantalon"], base["falda"]], "falda larga", "a", ROW1)]
        if "nokits" not in args:
            for o in ob:
                if o.type == "MESH" and o is not body:
                    o.hide_render = True
            for s in range(1, 21):
                print(describe(s))
            r25, r24 = find_seed(REF25), find_seed(REF24)
            seeds = seeds_arg or [r25, r24] + [s for s in (1, 2, 3, 4, 5, 6, 7, 8) if s not in (r25, r24)][:4]
            fc.ac.HEAD_C = fc.HEAD_C
            head = fc.measure_head(body)
            for sd in seeds:
                ref = " (ref 25)" if sd == r25 else " (ref 24)" if sd == r24 else ""
                print("sheet " + describe(sd) + ref)
                objs = build_seed(body, rig, mats, head, sd, keys)
                report(body, rig, objs, "s%d" % sd)
                if "save" in args:
                    for o in ob:
                        if o.type == "MESH" and o is not body:
                            o.hide_render = o not in objs.values()
                    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, "falda_larga_v%d.blend" % sd), copy=True)
                lab, allo = "semilla %d%s" % (sd, ref), list(objs.values())
                cloth = [objs[k] for k in ("enagua", "falda") if k in objs]
                sims = sim_walk(cloth, body, rig)
                walk = [o for o in allo if o not in cloth] + sims
                for o in cloth:
                    o.hide_render = True
                w = ff.shots(rig, body, walk, lab + " (tela simulada)", "w%d" % sd, KIT_VIEWS[2:3])
                for o in cloth:
                    o.hide_render = False
                for o in sims:
                    bpy.data.objects.remove(o)
                r = ff.shots(rig, body, allo, lab, "k%d" % sd, KIT_VIEWS[:2] + KIT_VIEWS[3:])
                rows.append(r[:2] + w + r[2:])
                for o in objs.values():
                    bpy.data.objects.remove(o)
        pg.stitch(rows, SHEET)
    if "export" in args:
        import gotica_casco as gc
        bpy.ops.wm.open_mainfile(filepath=ALL_BLEND)
        for o in list(bpy.data.objects):
            if o.type == "MESH" and o.name not in (NAME, "humano_f"):
                bpy.data.objects.remove(o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        gc.export(bpy.data.objects["humano_f_rig"], [bpy.data.objects[NAME]], fbx)
        ap.verify(fbx, [NAME])
        o = bpy.data.objects[NAME]
        print("verify %s: rareza %s, keys %s, colour %s, materials %s" % (
            NAME, o.get("rareza"), [k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else [],
            [c.name for c in o.data.color_attributes], [m.name for m in o.data.materials]))


def find_seed(pred, start=1):
    return next(s for s in range(start, 20000) if pred(*variant(s)))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
