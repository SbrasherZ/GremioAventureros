"""Gothic-school heavy breastplate (ComÃºn: plain steel, no ornaments), procedural.

    blender --background --factory-startup --python gotica_peto.py [-- nokeys nosheet novar noexport quick]

Built on armadura_peto_placas (torso measuring, gorget, rims, harden, materials, UVs, weights, keys).
15th-century German gothic adapted to anime isekai: tall angular chest over a pinched waist, a
two-piece breast (a plackart laid over the upper breastplate, rising to an ogee point up the chest),
shallow crisp fan flutes (on the plackart from its lower centre, on the breastplate from the plackart
point toward the shoulders), waist lames that bell out over the hips, and edges cut in teeth, waves
or scallops. variant(seed) changes the silhouette: point height and arch, flute count, edge cut,
waist pinch, chest width, keel, number of lames.
Out: salida/Armaduras/gotica_peto_m.blend/.fbx, docs/galeria/personajes/gotica_peto.png and
gotica_peto_variantes.png.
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
from mathutils import Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402  (tile, export, verify)
import armadura_peto as pa  # noqa: E402  (weights, shape keys, outline, add_box)
import armadura_peto_mcp as pm  # noqa: E402  (sharpen)
import armadura_peto_placas as pp  # noqa: E402  (Torso, gorget, rims, harden, materials, sheet)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid_galeria as vg  # noqa: E402

NAME = "gotica_peto_m"
SHEET = os.path.join(pg.GAL, "gotica_peto.png")
SHEET_VAR = os.path.join(pg.GAL, "gotica_peto_variantes.png")
VAR_SEEDS = (3, 17, 29, 41)

# a crisper keel than the round-school tent (w 0.10): gothic chests fold along a sharp crease
pp.KEELS.setdefault("gotico", dict(lines=[[(0, 0.9), (0, 1.6)]], w=0.055, amp=1.0))

# ------------------------------------------------------------------ style (ComÃºn gothic)
STYLE = dict(
    pp.STYLE,
    boxy=3.0,                    # angular section
    keel="gotico", ridge=0.008,  # crease up the centre ("ninguno" = none)
    escote="U",
    chest_w=(0.07, 1.31, 0.08),  # chest widened: amount (fraction of width), z, half height
    pinch=(0.005, 1.15, 0.05),   # ease taken off at the waist: amount, z, half height
    point=(1.28, 1.165, 1.7, 0.85),   # plackart ogee: tip z, z at the sides, arch exponent (higher = sharper tip), half width (rad)
    plk_bottom=(1.10, 0.012),    # plackart bottom z at the side, extra dip at the centre
    lames=2, bottom=1.03,        # waist lames below the plackart, down to this z
    edge="dientes", teeth=(9, 0.014),   # bottom-edge cut (EDGES); teeth over the front, depth
    plk_teeth=0.012,             # height of the one cusp on each plackart flank (0 = clean curve)
    flutes=(7, 0.0035, 0.009),   # per side; ridge height, half width
    thick=0.007,
    push=dict(pp.STYLE["push"], pecho=0.005, plackart=0.005, lama=0.005, espaldar=0.004),
)
EDGES = ("dientes", "ondas", "feston")
TUCK = 0.030                 # breastplate reaches this far (vertically) under the plackart edge
LAME_TUCK = 0.020            # each lame reaches under the plate above
LIFT_RAMP = 0.080            # plackart lift fades over this below the tuck zone (shorter reads as a puffy roll)
DIVE = 0.003                 # the breastplate sinks this much toward the plackart edge, so the step stays small
FLARE = 0.011                # bell flare at the bottom of the plackart and of each lame (book 4.4)
FLARE_H = 0.030              # height of the plackart's bottom flare
GAP = 0.004                  # clearance between layers on top of the thickness
SEAM_OVERLAP = 0.30          # rad the back plate reaches under the front plates
NU_FRONT = 100               # columns of the front plates over the fluted front (flutes need ~5 mm)
DENSE = 1.25                 # |t| (rad from the centre line) where those dense columns end; 3x coarser beyond
NU_BACK = 64
NV = dict(pecho=36, plackart=20, lama=3, espaldar=32)
BREAST_FAN = (0.21, 1.40)    # breastplate flutes: angle from vertical first..last (rad)
PLK_FAN = (0.10, 1.00)       # plackart flutes
BACK_FAN = (0.12, 0.95)
FAN_R0 = 0.035               # flutes start this far from their origin
EDGE_FADE = (0.010, 0.020)   # flutes stop this far from a plate edge, fading over the second value
BREAST_FLUTE = 1.7           # upper breastplate flutes higher than the plackart ones: at worn distance they vanished
BACK_FLUTE = 2.0             # back flutes higher still: the flat back lit from behind hides them
FLUTE_WIDE = 1.35            # and wider, so the diagonal crests do not stair-step on the grid
CUSP = (0.55, 0.09)          # flank cusp: position (fraction of the ogee half width), half width (rad)
RIVET_R = 0.0045


class GTorso(pp.Torso):
    """pp.Torso with a wider chest and a pinched waist (less ease there, never inside the skin)."""

    def __init__(self, body_obj, st):
        super().__init__(body_obj, st)
        a, zc, wz = st["chest_w"]
        self.W = self.W * (1 + a * np.exp(-((self.zs - zc) / wz) ** 2))

    def point(self, t, z, push, ease=None, ridge=True):
        if ease is None:
            a, zc, wz = self.st["pinch"]
            ease = self.st["ease"] - a * math.exp(-((z - zc) / wz) ** 2)
        return super().point(t, z, push, ease, ridge)


def smooth(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


def edge_cut(kind, t, P):
    """0..1 profile with a tip (1) every P radians, one at t = 0."""
    ph = (t / P + 0.5) % 1.0 - 0.5
    if kind == "dientes":
        return 1 - 2 * abs(ph)
    if kind == "ondas":
        return 0.5 + 0.5 * math.cos(2 * math.pi * ph)
    return 1 - abs(math.sin(math.pi * ph))       # feston: arcs meeting in sharp cusps


def columns(t0, t1, nu, special, centre=0.0):
    """Columns nu-dense within DENSE of the centre line, up to 3x coarser toward the side seams, plus exact
    columns at tips and valleys, so cut edges keep crisp points."""
    step = 2 * DENSE / nu
    sp = [s for s in special if t0 + 1e-6 < s < t1 - 1e-6]
    base, t = [t0], t0
    while t < t1 - 1e-9:
        t = min(t1, t + step * (1 + 2 * smooth((abs(t - centre) - DENSE) / 0.4)))   # gradual: a jump shows as a line
        base.append(t)
    return sorted([b for b in base if all(abs(b - s) > 0.4 * step for s in sp)] + sp)


def tip_ts(P, centre, lo, hi):
    k0, k1 = int(math.floor((lo - centre) / P * 2)) - 1, int(math.ceil((hi - centre) / P * 2)) + 1
    return [centre + k * P / 2 for k in range(k0, k1 + 1)]


def fan(rays, origin, x, z):
    """Fan flutes: tent ridges along rays (angle from vertical, length, height) out of origin (x, z),
    narrow at the origin, faded in and out. Max, not sum, where they meet."""
    ox, oz = origin
    dx, dz = x - ox, z - oz
    best = 0.0
    for a, L, h, w in rays:
        sa, ca = math.sin(a), math.cos(a)
        along = dx * sa + dz * ca
        if along <= FAN_R0 or along >= L:
            continue
        perp = abs(dx * ca - dz * sa)
        ww = w * (0.45 + 0.55 * min(1.0, along / 0.10))
        if perp >= ww:
            continue
        k = smooth((along - FAN_R0) / 0.03) * smooth((L - along) / 0.05)
        best = max(best, h * k * (1 - perp / ww))
    return best


def make_rays(r, n, span, L, st, centre):
    """n flutes per side, irregular (gothic): jittered angle, length and height, mirrored."""
    _, h, w = st["flutes"]
    a0, a1 = span
    rays = []
    for i in range(n):
        a = a0 + (a1 - a0) * (i / max(1, n - 1)) + r.uniform(-0.25, 0.25) * (a1 - a0) / max(1, n)
        ln = L * r.uniform(0.70, 1.0)
        hh = h * r.uniform(0.8, 1.15)
        rays += [(a, ln, hh, w), (-a, ln, hh, w)]
    if centre:
        rays.append((0.0, L, h, w))
    return rays


def grid(T, tcols, lo, hi, nv, push, ridge=True):
    """Quad grid over the torso frame; push(t, z, v) per vertex. Returns bmesh, seam/bottom/top verts."""
    bm = bmesh.new()
    cols = []
    for t in tcols:
        a, b = lo(t), hi(t)
        col = []
        for j in range(nv + 1):
            v = j / nv
            z = a + (b - a) * v
            col.append(bm.verts.new(T.point(t, z, push(t, z, v), ridge=ridge)))
        cols.append(col)
    for a, b in zip(cols, cols[1:]):
        for j in range(nv):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    return bm, set(cols[0]) | set(cols[-1]), {c[0] for c in cols}, {c[-1] for c in cols}


def rim_rows(bm, seam, rows):
    """Rolled rim on the boundary edges lying in the given rows (never the side seams)."""
    edges = [e for e in bm.edges if e.is_boundary and not (e.verts[0] in seam and e.verts[1] in seam)
             and any(e.verts[0] in r and e.verts[1] in r for r in rows)]
    pp.pm_roll_edges(bm, edges)


def plates(T, st, seed):
    """(name, bmesh, seam, rimmed rows) for every plate."""
    r = random.Random(seed)
    p = st["push"]
    lift = st["thick"] + GAP - DIVE
    za, ta, ts = st["armhole"]
    zp, zs, k, tw = st["point"]
    zpb, dip = st["plk_bottom"]
    m, amp = st["teeth"]
    P = 2 * ts / m
    tips = tip_ts(P, 0.0, -ts, ts)
    n = st["flutes"][0]
    keel = st["ridge"] > 0 and st["keel"] != "ninguno"
    xat = lambda t, z: T.point(t, z, 0.0, ridge=False).x  # noqa: E731

    ogee = lambda t: zs + (zp - zs) * (1 - min(1.0, abs(t) / tw)) ** k  # noqa: E731
    # one deliberate cusp per flank (a row of small ones read as broken metal), exact columns at tip and feet
    tc, cw = CUSP[0] * tw, CUSP[1]
    plk_top = lambda t: ogee(t) + st["plk_teeth"] * max(0.0, 1 - abs(abs(t) - tc) / cw)  # noqa: E731
    ftips = tips + ([s * (tc + d) for s in (1, -1) for d in (-cw, 0.0, cw)] if st["plk_teeth"] > 0 else [])
    plk_bot = lambda t: zpb - dip * (1 - min(1.0, abs(t) / ts))  # noqa: E731
    h = (plk_bot(ts) - st["bottom"]) / st["lames"]
    out = []

    def fade(z, lo, hi):
        f0, f1 = EDGE_FADE
        return smooth((hi - z - f0) / f1) * smooth((z - lo - f0) / f1)

    # upper breastplate: fan from the plackart point to the shoulders; ends tucked under the plackart
    rays = [(a, L, hh, w * FLUTE_WIDE) for a, L, hh, w in make_rays(r, n, BREAST_FAN, 0.24, st, centre=not keel)]
    top = pp.neckline(pp.escote(st), za, ta, ts)
    bot = lambda t: max(ogee(t) - TUCK, plk_bot(t) + 0.012)  # noqa: E731

    def push_breast(t, z, v):
        f = BREAST_FLUTE * fan(rays, (0.0, zp), xat(t, z), z) * fade(z, plk_top(t), top(t))
        return p["pecho"] - DIVE * (1 - smooth((z - ogee(t)) / 0.03)) + f
    bm, seam, rb, rt = grid(T, columns(-ts, ts, NU_FRONT, ftips), bot, top, NV["pecho"], push_breast)
    out.append(("pecho", bm, seam, [rt]))

    # plackart: lifted over the breastplate near its arch, bell flare over the first lame at the bottom
    rays = make_rays(r, max(3, n - 2), PLK_FAN, 0.26, st, centre=not keel)

    def push_plk(t, z, v):
        d = ogee(t) - z
        up = lift * (1 - smooth((d - TUCK - 0.005) / LIFT_RAMP))
        down = FLARE * (1 - smooth((z - plk_bot(t)) / FLARE_H))
        f = fan(rays, (0.0, plk_bot(0.0) + 0.005), xat(t, z), z) * fade(z, plk_bot(t), plk_top(t))
        return p["plackart"] + max(up, down) + f
    bm, seam, rb, rt = grid(T, columns(-ts, ts, NU_FRONT, ftips), plk_bot, plk_top, NV["plackart"], push_plk)
    out.append(("plackart", bm, seam, [rb, rt]))

    # waist lames (front and back share heights); the last one has the cut edge
    tb = math.pi - (ts - SEAM_OVERLAP)
    btips = tip_ts(P, math.pi, tb, 2 * math.pi - tb)
    for i in range(st["lames"]):
        last = i == st["lames"] - 1
        for side, (t0, t1, sp, nu, dipk, centre) in (("", (-ts, ts, tips, NU_FRONT, 1.0, 0.0)),
                                                       ("_esp", (tb, 2 * math.pi - tb, btips, NU_BACK, 0.0, math.pi))):
            def lo(t, i=i, last=last, dipk=dipk, centre=centre):
                z = plk_bot(ts) - (i + 1) * h - dipk * (plk_bot(ts) - plk_bot(t))
                return z - (amp * edge_cut(st["edge"], t - centre, P) if last else 0.0)

            def hi(t, i=i, dipk=dipk):
                return plk_bot(ts) - i * h - dipk * (plk_bot(ts) - plk_bot(t)) + LAME_TUCK
            base = p["lama"] if not side else p["espaldar"]
            bm, seam, rb, rt = grid(T, columns(t0, t1, nu, sp, centre), lo, hi, NV["lama"],
                                    lambda t, z, v, base=base: base + FLARE * (1 - v), ridge=not side)
            out.append(("lama%d%s" % (i, side), bm, seam, [rb]))

    # back plate: fan from the lower centre, bell flare at the bottom over the first back lame
    rays = [(a, L, hh, w * FLUTE_WIDE) for a, L, hh, w in make_rays(r, n, BACK_FAN, 0.30, st, centre=True)]
    bt = pp.neckline(lambda a: pp.escote(st)(math.pi - a), za, ta, ts)
    back_top = lambda t: bt(math.pi - abs(t))  # noqa: E731
    zbb = plk_bot(ts)

    def push_back(t, z, v):
        down = FLARE * (1 - smooth((z - zbb) / FLARE_H))
        f = BACK_FLUTE * fan(rays, (0.0, zbb + 0.005), xat(t, z), z) * fade(z, zbb, back_top(t))
        return p["espaldar"] + down + f
    bm, seam, rb, rt = grid(T, columns(tb, 2 * math.pi - tb, NU_BACK, [], math.pi), lambda t: zbb, back_top,
                            NV["espaldar"], push_back, ridge=False)
    out.append(("espaldar", bm, seam, [rb, rt]))
    return out


def details(target, mats, st):
    """Few small rivets in line with the points and flutes, leather straps over the side seams."""
    bm = bmesh.new()
    zp = st["point"][0]
    zpb, dip = st["plk_bottom"]
    h = (zpb - st["bottom"]) / st["lames"]
    spots = [(0.0, zp - 0.022), (0.0, zpb - dip + 0.022)]           # plackart point, fan origin
    spots += [(0.11, zpb - h * (i + 0.45)) for i in range(st["lames"])]   # lame ends
    for x, z in spots:
        for s in ((1,) if x == 0 else (1, -1)):
            ok, loc, nrm, _ = target.ray_cast(Vector((s * x, -1, z)), Vector((0, 1, 0)))
            if not ok:
                continue
            ico = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=RIVET_R)
            q = nrm.to_track_quat("Z", "Y")
            for v in ico["verts"]:
                v.co = q @ Vector((v.co.x, v.co.y, v.co.z * 0.6)) + loc
            for f in {f for v in ico["verts"] for f in v.link_faces}:
                f.material_index = 1
    # the low strap sits mid-way on the plackart side band, not straddling its edge
    for z in (pp.STRAP_Z[0], (st["point"][1] + zpb) / 2):
        for s in (1, -1):
            ok, loc, nrm, _ = target.ray_cast(Vector((s, pp.AXIS[1], z)), Vector((-s, 0, 0)))
            if ok:
                pa.add_box(bm, loc + nrm * pp.STRAP[0] / 2, pp.STRAP, 2, nrm)
                pa.add_box(bm, loc + nrm * (pp.STRAP[0] * 1.5) + Vector((0, -0.012, 0)), (0.006, 0.02, 0.036), 1, nrm)
    return pp.to_object(bm, "detalles", mats)


def join(objs):
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, object=objs[0]):
        bpy.ops.object.join()
    return objs[0]


def build(body_obj, rig, st=STYLE, name=NAME, keys=True, seed=0):
    mats = [pp.soft_mat(n) for n in ("acero", "acero_borde", "cuero")]
    T = GTorso(body_obj, st)
    objs = []
    for n, bm, seam, rows in plates(T, st, seed):
        pp.outward(bm, Vector((pp.AXIS[0], pp.AXIS[1], 1.25)))
        rim_rows(bm, seam, rows)
        objs.append(pp.to_object(bm, n, mats))
    bm = pp.gorget(T, st)
    pp.outward(bm, Vector((pp.NECK_AXIS[0], pp.NECK_AXIS[1], 1.40)))
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    objs.append(pp.to_object(bm, "gola", mats))
    for ob in objs:
        pp.harden(ob, st["thick"])
    ob = join(objs)
    ob = join([ob, details(ob, mats, st)])
    ob.name = ob.data.name = name
    pm.sharpen(ob)
    pp.world_uv(ob)
    pa.skin_from_body(ob, body_obj, rig)
    lone = [v.index for v in ob.data.vertices if sum(g.weight for g in v.groups) < 1e-4]
    ob.vertex_groups["Neck"].add(lone, 1.0, "REPLACE")     # collar top: nearest the head (book, bitacora)
    assert all(sum(g.weight for g in v.groups) > 1e-4 for v in ob.data.vertices), "unweighted verts"
    for g in [g for g in ob.vertex_groups if not any(g.index in [x.group for x in v.groups] for v in ob.data.vertices)]:
        ob.vertex_groups.remove(g)
    if keys:
        pa.copy_body_keys(ob, body_obj, rig)
    print("%s: %d verts, %d tris, %d unweighted given to Neck" % (
        name, len(ob.data.vertices), sum(len(p.vertices) - 2 for p in ob.data.polygons), len(lone)))
    return ob


def variant(seed):
    """Same school, different armour: the silhouette moves, not just millimetres."""
    r = random.Random(seed)
    st = dict(STYLE, push=dict(STYLE["push"]))
    st["boxy"] = r.uniform(2.6, 3.4)
    st["keel"], st["ridge"] = r.choice((("gotico", r.uniform(0.006, 0.011)), ("ninguno", 0.0)))
    st["escote"] = r.choice(pp.ESCOTES)
    st["chest_w"] = (r.uniform(0.02, 0.08), 1.31, 0.08)
    st["pinch"] = (r.uniform(0.002, 0.006), r.uniform(1.13, 1.17), 0.05)
    st["point"] = (r.uniform(1.18, 1.32), r.uniform(1.15, 1.18), r.uniform(1.3, 2.3), r.uniform(0.65, 1.15))
    st["plk_bottom"] = (r.uniform(1.09, 1.11), r.uniform(0.0, 0.025))
    st["lames"] = r.choice((1, 2, 2, 3))
    st["bottom"] = r.uniform(1.02, 1.04)
    st["edge"] = r.choice(EDGES)
    st["teeth"] = (r.choice((7, 9, 11)), r.uniform(0.010, 0.020))
    st["plk_teeth"] = r.choice((0.0, r.uniform(0.010, 0.016)))
    st["flutes"] = (r.randint(5, 9), r.uniform(0.0028, 0.0042), r.uniform(0.008, 0.011))
    return st


def variants_sheet(body_obj, rig, tiles):
    os.makedirs(tiles, exist_ok=True)
    body_obj.hide_render = True
    row = []
    for s in VAR_SEEDS:
        st = variant(s)
        ob = build(body_obj, rig, st, "var_%d" % s, keys=False, seed=s)
        line = pa.outline(ob, pa.OUTLINE[0])
        lab = "semilla %d: %s, %d estrias" % (s, st["edge"], st["flutes"][0])
        row.append(ap.tile(rig, -35, lab, os.path.join(tiles, "v%d.png" % s), 1.3, 0.75))
        ob.modifiers.remove(line)
        bpy.data.objects.remove(ob)
    body_obj.hide_render = False
    pg.stitch([row], SHEET_VAR)


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    body_obj, rig = vg.open_sex("m")
    pp.review_light()
    ob = build(body_obj, rig, keys="nokeys" not in args)
    if "noexport" not in args:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    if "nosheet" not in args:
        path = SHEET if "quick" not in args else os.path.join(ap.OUT, "_gotica_quick.png")
        pp.sheet(body_obj, rig, ob, path, os.path.join(ap.OUT, "_tiles_gotica"), worn="quick" not in args)
    if "novar" not in args:
        variants_sheet(body_obj, rig, os.path.join(ap.OUT, "_tiles_gotica_var"))
    if "noexport" not in args:
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        ap.export(rig, [ob], fbx)
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
