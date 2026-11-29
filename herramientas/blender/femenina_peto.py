"""Heavy breastplate for the female VRoid body (humano_f), round school, shaped to the bust.

    blender --background --factory-startup --python femenina_peto.py [-- nokeys nosheet noexport]

Built on armadura_peto_placas without editing it (plates, gorget, rims, harden, materials, UVs,
weights). The section is not the male superellipse (it widened the whole armour): it hugs a smoothed
ray map of the skin, so waist and hips come out on their own, and two round cups are pushed straight
forward on top (depth, not width): half spheres with a crisp underbust crease, a valley between them.
Weights stay on the torso bones (never the VRoid bust spring bones, which would bend the plate);
the female body keys (Bust_Small, Bust_Big and the bust bar's chain) are copied and smoothed along the mesh.
Out: salida/Armaduras/peto_placas_f.blend/.fbx, docs/galeria/personajes/femenina_peto.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (tree, blur)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify)
import armadura_piernas as al  # noqa: E402  (poke_bare: the arms hang against the sides)
import armadura_peto as pa  # noqa: E402  (skin_from_body, outline, poke, add_box)
import armadura_peto_mcp as pm  # noqa: E402  (sharpen)
import armadura_peto_placas as pp  # noqa: E402  (Torso, plates, gorget, rims, harden, materials)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402  (KEYS_BODY, KEYS_SEX)
import personajes_vroid_galeria as vg  # noqa: E402

NAME = "peto_placas_f"
SHEET = os.path.join(pg.GAL, "femenina_peto.png")
K = 1.70 / 1.80             # female height over male: the male z values scale by this (neck 1.495 -> 1.399)

# ------------------------------------------------------------------ body measuring (metres)
Z_RANGE = (0.98 * K, 1.50 * K)
ARMPIT = 1.29               # rays above this hit the arms (measured: the width jumps at 1.32)


def zs(v):
    return v * K


# ------------------------------------------------------------------ style
STYLE = dict(
    pp.STYLE,
    keel="bajo_busto", ridge=0.008,   # keel from the cleavage down (a full one would sit in the valley)
    armhole=(1.22, 0.80, 1.72),   # deeper and starting nearer the centre than the male: the arm swinging forward cut the front edge
    breast_v=(zs(1.205), zs(1.265)),
    waist=zs(1.045), lames=3,
    back=tuple(zs(z) for z in pp.STYLE["back"]),
    flange=(1.350, zs(1.475), zs(1.44), 0.45),   # front higher than the male (it hid the cup tops); shoulder
                                                 # wing narrower (0.70 sat on the arm root and the arm went through it)
    collar=(zs(1.525) - 0.015, zs(1.56) - 0.010, 0.066, zs(1.50) - 0.010),   # lower: the female neck is short
    # cups: centre x, z; half width; half height up (to the collar) and down (to the underbust);
    # valley fill between the cups (1 = no valley); forward lift on top of the skin map
    ease=0.008,                  # closer than the male 0.010: the body is slim
    bust=dict(x=0.066, z=1.245, rx=0.060, up=0.10, down=0.050, fill=0.35, lift=0.016),
)
MAP_T, MAP_DZ = 96, 0.01    # torso ray map: rays per row, row step (m)
MAP_BLUR = (3, 2)           # box blur half widths of the map: along the row, across rows
CUP_P = (0.5, 1.0)          # cup profile exponent below / above the bust line (see dome)
# denser breastplate grid than the male (48 x 16): the round cups and their crease stair-stepped
pp.NU["pecho"], pp.NV["pecho"] = 80, 36
# gorget columns: 48 (7.5 deg) left only ~4 columns on the flange edge's rise over the armhole (FLANGE_RISE):
# its rim came out kinked, a stub at the corner
pp.NU["gola"] = 144
pp.KEELS.setdefault("bajo_busto", dict(lines=[[(0, 0.9), (0, 1.20)]], w=0.06, amp=1.0))
STRAP_Z = (zs(1.27), zs(1.16))
RIVET_R = 0.005
KEY_SMOOTH = 12             # rounds of edge blur on each body key's offsets (smooth_keys)
# Arms hang this far from vertical (plus the 5 deg shoulder) in the sheets: the male pose (12) put the
# hands through the tassets on the wide female hips (380 arm verts under the fauld; 131 at 15, 5 at 18).
# Unity must hang armoured women's arms as wide (AdventurerFigure ArmSpread).
ARM_SPREAD = 18


def arms_down(r, k):
    for s in (1, -1):
        pg.side(r, s, "Shoulder", (0, 1, 0), 5)
        pg.side(r, s, "UpperArm", (0, 1, 0), 90 - ARM_SPREAD)


pg.pose_arms_down = arms_down   # every pose that drops the arms (stand, walk, sit) uses the female spread
SHEET_ALONE = (1.22, 0.72)  # pivot z, ortho
SHEET_WORN = (1.16, 1.20)


def dome(dx, dz):
    """(1 - u^2)^p: p = 0.5 (a sphere, crisp crease) below, p = 1 (soft blend into the collar) above.
    A bell (p = 2) everywhere peaked the cups into cones (author: «no tan triangulares»)."""
    u2 = dx * dx + dz * dz
    if u2 >= 1:
        return 0.0
    s = dz / math.sqrt(u2) if u2 > 1e-12 else 0.0       # -1 straight down .. 1 straight up
    return (1 - u2) ** (CUP_P[0] + (CUP_P[1] - CUP_P[0]) * (s + 1) / 2)


def cup_shape(x, z, b):
    """0..1: two round domes on the bust and a FILL-high dome between them (the valley)."""
    dz = (z - b["z"]) / (b["up"] if z > b["z"] else b["down"])
    side = dome((abs(x) - b["x"]) / b["rx"], dz)
    mid = b["fill"] * dome(x / b["rx"], dz)
    return max(side, mid)


class FTorso:
    """Torso section that hugs the measured body (hourglass waist, hips), not the male superellipse
    (author: «se ensancha toda la armadura»): a smoothed ray map R[z, t] of the skin from the torso
    axis, arms left out, never below the raw hits. Above the armpit the sides keep the armpit row,
    narrowed toward the neck. The cups are pushed straight forward on top, so they add depth, not
    width. Same point(t, z, push, ease, ridge) as pp.Torso, so pp.plates and pp.gorget use it."""

    def __init__(self, body_obj, st):
        self.st = st
        ax = pp.AXIS
        arm = {g.index for g in body_obj.vertex_groups if any(k in g.name for k in al.ARM_BONES)}
        w = [sum(x.weight for x in v.groups if x.group in arm) for v in body_obj.data.vertices]
        bvh = ab.tree(body_obj, lambda vs: sum(w[i] for i in vs) / len(vs) < 0.5)
        self.ts = np.linspace(0, 2 * math.pi, MAP_T, endpoint=False)
        self.zs = np.arange(Z_RANGE[0], Z_RANGE[1] + 1e-9, MAP_DZ)
        R = np.full((len(self.zs), len(self.ts)), np.nan)
        for i, z in enumerate(self.zs):
            for j, t in enumerate(self.ts):
                hit = bvh.ray_cast(Vector((ax[0], ax[1], z)), Vector((math.sin(t), -math.cos(t), 0)), 0.4)
                if hit[0] is not None:
                    R[i, j] = hit[3]
        ia = int(np.searchsorted(self.zs, ARMPIT))
        side = np.abs(np.sin(self.ts)) > 0.6
        for i in range(ia, len(self.zs)):     # above the armpit the side rays find shoulder or nothing
            k = max(0.6, 1 - st["shoulder"] * (self.zs[i] - ARMPIT))
            R[i, side] = R[ia - 1, side] * k
        for i in range(len(self.zs)):          # misses: periodic interpolation along the row
            row, ok = R[i], ~np.isnan(R[i])
            row[~ok] = np.interp(self.ts[~ok], self.ts[ok], row[ok], period=2 * math.pi)
        raw = R.copy()
        R = np.maximum(ab.blur(ab.blur(R, MAP_BLUR[0], 1, True), MAP_BLUR[1], 0, False), raw)
        self.R = np.maximum(ab.blur(ab.blur(R, 1, 1, True), 1, 0, False), raw)
        self.W = np.max(self.R * np.abs(np.sin(self.ts)), axis=1)     # half width per row (details)

    def r(self, t, z):
        fi = float(np.interp(z, self.zs, np.arange(len(self.zs))))
        fj = (t % (2 * math.pi)) / (2 * math.pi) * len(self.ts)
        i0, j0 = int(fi), int(fj) % len(self.ts)
        i1, j1 = min(i0 + 1, len(self.zs) - 1), (j0 + 1) % len(self.ts)
        u, v = fi - i0, fj - int(fj)
        R = self.R
        return (R[i0, j0] * (1 - v) + R[i0, j1] * v) * (1 - u) + (R[i1, j0] * (1 - v) + R[i1, j1] * v) * u

    def point(self, t, z, push, ease=None, ridge=True):
        st = self.st
        e = st["ease"] if ease is None else ease
        down = 0.0                  # 1 at a plunge edge: the plate rests on the skin there
        zp = plunge_z(t) if st.get("plunge") and math.cos(t) > 0 else None
        if zp is not None and z > zp - PLUNGE["band"]:
            down = al.smooth(1 - (zp - z) / PLUNGE["band"])
            e += (PLUNGE["ease"] - e) * down
        d = Vector((math.sin(t), -math.cos(t), 0))
        p = Vector((pp.AXIS[0], pp.AXIS[1], z)) + d * (self.r(t, z) + e + push)
        if math.cos(t) > 0:
            if ridge:
                p.y -= st["ridge"] * pp.keel_height(p.x, z, st["keel"])
            p.y -= st["bust"]["lift"] * cup_shape(p.x, z, st["bust"]) * (1 - down)
        return p


# Armhole cut from the arm sweep (femenina_brazos, 2026-11-22: peto verts inside the posed left upper
# arm, mapped to rest torso angle t from the front centre (deg) and z). Guard and arms forward cross
# the front flank at t 40-66, z 1.19-1.36; arms down / elbow bent / sitting cross the side under the
# armpit at t 72-95, z 1.18-1.25 (hidden under the hanging arm). The VRoid body has a white bra PAINTED
# on the skin (band z ~1.19-1.215 at the side, cups up to the armhole): a cut below ~1.24 shows it.
# So the cut takes the flank down to 1.25 (forward clears; guard keeps its lower crossing, which lies
# on the bust cup itself: the bare arm already rests across the bust in that pose) and leaves the side.
# Gentle slope (<= ~1 cm of z per degree): a steep drop off the flange (1.50 -> 1.30 in 7 deg) ran along the
# grid columns and the rolled rim came out torn.
ARMCUT_FRONT = ((30, 1.46), (40, 1.37), (50, 1.29), (58, 1.258), (66, 1.245), (78, 1.235), (90, 1.225), (100, 1.22))


# The gorget flange's front rim (z ~1.35) ran on to the side over the armhole cut: past the cut the flange
# hung over bare skin and its rim ended in a stub (author, 2026-11-22). The flange edge now curves up
# over FLANGE_RISE t (deg) to FLANGE_TOP under the collar base, so the flange tapers out over the shoulder
# and its rim meets the plate's armhole rim at one point (raised only to the side height 1.393, its
# shoulder part still stood off the shoulder as a ledge seen from the side).
FLANGE_RISE = (34, 62)
FLANGE_TOP = 0.006          # below the collar base (st collar[3])


def flange_edge(st, _base=pp.escote):
    """pp.escote raised smoothly to just under the collar base over FLANGE_RISE, both sides."""
    f, zsd = _base(st), st["collar"][3] - FLANGE_TOP
    a0, a1 = (math.radians(a) for a in FLANGE_RISE)

    def g(t):
        a = abs((t + math.pi) % (2 * math.pi) - math.pi)
        u = min(1.0, max(0.0, (a - a0) / (a1 - a0)))
        z = f(t)
        return z + (max(z, zsd) - z) * u * u * (3 - 2 * u)
    return g


# ------------------------------------------------------------------ kit archetypes (2026-11-22)
# Crop top ('top corto', author: more fan service): the breastplate ends just under the bust crease
# (cups at z 1.245, crease ~1.195) with one short band below it; abdomen and navel bare.
CROP_V = (zs(1.235), zs(1.265))     # breastplate bottom: centre, side (base zs(1.205): a V down the belly)
CROP_BAND = (0.02, 0.05)            # under-bust band height range (seed)
# Plunge: a V window between the cups under the gorget flange's front rim (the flange stays as it is): the
# plate top drops from under the flange to z at the centre, straight lines up to a (deg) where they pass
# the flange (top). The VRoid painted bra's centre gore is at z ~1.237 and its cups' inner edges diverge
# slowly above it: a V to 1.215 and 30 deg showed it (white). Raising the flange to the collar over the V
# (a halter) tore the rims at the collar base and left a flange flap folded like a shirt collar.
# 2026-11-22: the painted bra is now a tiny bikini (triangles over the nipples, nothing between the cups;
# personajes_vroid.BRA_TRI), so the V opens into a real plunge (z 1.25 / 18 deg read as a crack): down to
# the underbust line, round bottom (`round`, in units of a), wide at the top (it passes the flange rim at
# ~26 deg, over the inner half of each cup).
PLUNGE = dict(z=1.215, a=38, top=1.40, round=0.30,
              band=0.008, ease=0.003)  # the plate comes down onto the skin over this band under the edge
                                       # (cup lift and ease fade to `ease`): a clean rim on the skin; over
                                       # 2.5 cm the plate curled in like a dark funnel


def crop_style(st, band, plunge=False):
    """st cut to a crop top: breastplate + one band of `band` m; the back plate ends at the same height."""
    zc, zsd = CROP_V
    bot = zsd - band
    return dict(st, breast_v=CROP_V, lames=1, waist=zc - band, plunge=plunge,
                back=(st["back"][0], st["back"][1], bot + 0.02, bot - 0.005))


def plunge_z(t):
    """z of the plunge edge at torso angle t (a V with a round bottom), None outside it."""
    z, a1, r = PLUNGE["z"], math.radians(PLUNGE["a"]), PLUNGE["round"]
    a = abs((t + math.pi) % (2 * math.pi) - math.pi)
    if a >= a1:
        return None
    return z + (PLUNGE["top"] - z) * (math.hypot(a / a1, r) - r) / (math.hypot(1, r) - r)


def plunge_cut(top):
    def f(t):
        zp = plunge_z(t)
        return top(t) if zp is None else min(top(t), zp)
    return f


def cut_top(top, table):
    """top(t) clipped by the table (angle from the front centre in deg, either side -> z)."""
    ts, zs = [math.radians(a) for a, _ in table], [z for _, z in table]

    def f(t):
        a = abs((t + math.pi) % (2 * math.pi) - math.pi)
        return min(top(t), float(np.interp(a, ts, zs)))
    return f


# Big-bust variants (author, 2026-11-24): a plate that copies the bust reads as metal only up to the "Busto" bar
# ~35 (45 mm; at 40 it stretches 32 % and bends 26 deg in the cleavage, at 50 it reads as cloth). Above it the
# game swaps the closed peto for one of these (or binds the bust, the "venda"). The top edge is a table like
# ARMCUT_FRONT (angle from the front centre in deg -> z), taken with the min of both.
# B half cup (bar 35-70): the plate holds the lower half of the bust, a smooth bowl that still reads as metal at 80.
# A corset (bar 70+): the top edge runs under the lowest skin of Bust_Max at each angle (1.103-1.11 to 40 deg,
# 1.12 at 45, 1.14 at 55-65, nothing past 70) minus ~1 cm, so the bust never reaches it; gorget and back stay,
# the civilian top shows above.
BUST_VARIANTS = {
    "peto_media_copa_f": dict(top=((0, 1.205), (15, 1.228), (30, 1.238), (50, 1.25), (66, 1.245), (78, 1.235),
                                   (90, 1.225), (100, 1.22))),
    # author, 2026-11-24: «el metal un poco más arriba»: 5 mm under the bust instead of ~1 cm, faster up the side
    "peto_corse_f": dict(top=((0, 1.098), (30, 1.098), (40, 1.10), (45, 1.112), (55, 1.132), (65, 1.15), (72, 1.19),
                              (80, 1.215), (90, 1.22), (100, 1.22)), breast_v=(1.03, 1.03), lames=1),
}
RARITY = "Comun"            # project rule: every piece is born with its rarity


def build_bust_variant(body_obj, rig, name, st=STYLE, keys=True):
    """A big-bust peto (BUST_VARIANTS): fp.build with the top edge lowered by its table."""
    global ARMCUT_FRONT
    v = BUST_VARIANTS[name]
    base = ARMCUT_FRONT
    ARMCUT_FRONT = tuple((a, min(z, float(np.interp(a, [x for x, _ in base], [y for _, y in base]))))
                         for a, z in v["top"])
    try:
        # no breastplate under the gorget's flange in these: it lies on the skin (the arming bodice)
        ob = build(body_obj, rig, dict(st, gorget_fit=FLANGE_FIT, **{k: x for k, x in v.items() if k != "top"}),
                   name=name, keys=keys)
    finally:
        ARMCUT_FRONT = base
    ob["rareza"] = RARITY
    return ob


def plates(T, st):
    """pp.plates with the measured armhole cut on the breastplate top (the back plate is untouched)."""
    out = pp.plates(T, st)
    p = st["push"]
    za, ta, ts = st["armhole"]
    edge = pp.escote(st)
    top = cut_top(pp.neckline(edge, za, ta, ts), ARMCUT_FRONT)
    if st.get("plunge"):
        top = plunge_cut(top)
    bm, seam = pp.grid(T, -ts, ts, pp.NU["pecho"], pp.vee(st["breast_v"][0], st["breast_v"][1], ts), top,
                       pp.NV["pecho"], p["pecho"])
    out[0][1].free()
    out[0] = ("pecho", bm, seam, False)
    return out


def details(target, T, mats, st):
    """Rivets at the lame ends, leather straps over the side seams (x from the measured width)."""
    bm = bmesh.new()
    zc, zsd = st["breast_v"]
    h = (zc - st["waist"]) / st["lames"]
    for z in [zsd - h * (i + 0.5) for i in range(st["lames"])]:
        x = 0.8 * float(np.interp(z, T.zs, T.W))
        for s in (1, -1):
            ok, loc, nrm, _ = target.ray_cast(Vector((s * x, -1, z)), Vector((0, 1, 0)))
            if not ok:
                continue
            r = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=RIVET_R)
            q = nrm.to_track_quat("Z", "Y")
            for v in r["verts"]:
                v.co = q @ Vector((v.co.x, v.co.y, v.co.z * 0.6)) + loc
            for f in {f for v in r["verts"] for f in v.link_faces}:
                f.material_index = 1
    side_bottom = zsd - (zc - st["waist"])
    for z in [z for z in STRAP_Z if z - 0.018 > side_bottom]:     # a crop top drops the low strap
        for s in (1, -1):
            ok, loc, nrm, _ = target.ray_cast(Vector((s, pp.AXIS[1], z)), Vector((-s, 0, 0)))
            if ok:
                pa.add_box(bm, loc + nrm * pp.STRAP[0] / 2, pp.STRAP, 2, nrm)
                pa.add_box(bm, loc + nrm * (pp.STRAP[0] * 1.5) + Vector((0, -0.012, 0)), (0.006, 0.02, 0.036), 1, nrm)
    return pp.to_object(bm, "detalles", mats)


# The "Busto" bar's chain (personajes_vroid.bust_chain; Unity HumanBody.BustChain blends two neighbours). Every
# female piece carries them like the body, so HeavyArmour.SyncShapes copies the body's weights one to one.
BUST_CHAIN = tuple(n for n, _ in pv.BUST_STEPS) + ("Bust_Max",)
RIGID_ISLAND = 400          # islands up to this many verts (rivets, buckles) move whole with a bust key


def bind_keys(ob, body_obj, names):
    """Surface Deform bound to the body as `ob` is now, each body key applied as a shape key of `ob`. Every key
    of `ob` must be off: apply-as-shape-key keeps the current mix (the knee's Knee_L/R left on added 37 mm to
    every key copied onto rodilleras_f, the 'loose kneecap' of the mature-body keys)."""
    kb = body_obj.data.shape_keys.key_blocks
    sd = ob.modifiers.new("follow", "SURFACE_DEFORM")
    sd.target = body_obj
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_move_to_index(modifier=sd.name, index=0)
        bpy.ops.object.surfacedeform_bind(modifier=sd.name)
        if ob.data.shape_keys is None:
            ob.shape_key_add(name="Basis", from_mix=False)
        for n in names:
            kb[n].value = 1.0
            bpy.context.view_layer.update()
            bpy.ops.object.modifier_apply_as_shapekey(modifier=sd.name, keep_modifier=True)
            k = ob.data.shape_keys.key_blocks[-1]
            k.name, k.value = n, 0.0
            kb[n].value = 0.0
        bpy.ops.object.modifier_remove(modifier=sd.name)


def cup_lift(ob, st=STYLE):
    """Per vertex, the forward push of this peto's own cups (FTorso.point): (n, 3), +Y takes it out."""
    b = st["bust"]
    co = np.array([v.co for v in ob.data.vertices])
    lift = np.zeros_like(co)
    lift[:, 1] = [b["lift"] * cup_shape(x, z, b) if y < pp.AXIS[1] else 0.0 for x, y, z in co]
    return lift


def copy_chain(ob, body_obj, rig, flat=None, names=BUST_CHAIN):
    """The bust chain keys. `flat` (n, 3) is added to the plate while binding: the peto's cups come out
    (cup_lift), so from Bust_15 up the plate hugs the grown bust instead of carrying a 16 mm dome whose edge
    rode on it as a crease (Bust_15 is 18 mm over the rest bust, about the dome). Small islands move whole."""
    names = [n for n in names if n in body_obj.data.shape_keys.key_blocks]
    if not names:
        return
    rig.data.pose_position = "REST"
    keys = ob.data.shape_keys.key_blocks if ob.data.shape_keys else []
    saved = {k.name: k.value for k in keys}
    for k in keys:
        k.value = 0.0
    co = np.array([v.co for v in ob.data.vertices])
    if flat is not None:
        ob.data.vertices.foreach_set("co", (co + flat).ravel())
        if keys:
            keys[0].data.foreach_set("co", (co + flat).ravel())
    bind_keys(ob, body_obj, names)
    ob.data.vertices.foreach_set("co", co.ravel())
    keys = ob.data.shape_keys.key_blocks
    keys[0].data.foreach_set("co", co.ravel())
    for n, v in saved.items():
        keys[n].value = v
    ob.data.update()
    rig.data.pose_position = "POSE"


def rigid_islands(ob, names=BUST_CHAIN, most=RIGID_ISLAND):
    """Rivets and buckles keep their shape under a bust key (their mean offset): Surface Deform stretched them."""
    me = ob.data
    parent = np.arange(len(me.vertices))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for e in me.edges:
        a, b = find(e.vertices[0]), find(e.vertices[1])
        if a != b:
            parent[a] = b
    lab = np.array([find(i) for i in range(len(parent))])
    ids, cnt = np.unique(lab, return_counts=True)
    kb = me.shape_keys.key_blocks
    basis = np.array([v.co for v in kb[0].data])
    for n in [n for n in names if n in kb]:
        D = np.array([v.co for v in kb[n].data]) - basis
        for i in ids[cnt <= most]:
            m = lab == i
            D[m] = D[m].mean(0)
        kb[n].data.foreach_set("co", (basis + D).ravel())


def copy_keys(ob, body_obj, rig, flat=None):
    """pa.copy_body_keys with the female keys (it lists the male ones): Surface Deform bound at rest; then the
    bust chain (copy_chain, `flat` for a plate with its own cups), all blurred along the mesh."""
    kb = body_obj.data.shape_keys.key_blocks
    names = [k for k in list(pv.KEYS_BODY) + list(pv.KEYS_SEX["f"]) if k in kb]
    rig.data.pose_position = "REST"
    bind_keys(ob, body_obj, names)
    copy_chain(ob, body_obj, rig, flat)
    rig.data.pose_position = "POSE"
    smooth_keys(ob)
    rigid_islands(ob)


def smooth_keys(ob, rounds=KEY_SMOOTH, names=None):
    """Blur every key's offsets (or only `names`) along the mesh edges: a rim bound to other body faces than its
    plate tore off it with Bust_Big (a crack along the armhole); smoothed, plate and rim move together."""
    me = ob.data
    n = len(me.vertices)
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    a, b = e[0::2], e[1::2]
    deg = np.bincount(a, minlength=n) + np.bincount(b, minlength=n)
    basis = np.empty(n * 3)
    me.shape_keys.key_blocks[0].data.foreach_get("co", basis)
    for kb in me.shape_keys.key_blocks[1:]:
        if names is not None and kb.name not in names:
            continue
        co = np.empty(n * 3)
        kb.data.foreach_get("co", co)
        d = (co - basis).reshape(n, 3)
        for _ in range(rounds):
            s = np.zeros_like(d)
            np.add.at(s, a, d[b])
            np.add.at(s, b, d[a])
            d = 0.5 * d + 0.5 * s / np.maximum(deg, 1)[:, None]
        kb.data.foreach_set("co", basis + d.ravel())


# Gorget fitted to the woman (author, 2026-11-28, on the big-bust petos: «la parte de arriba queda mal»): pp.gorget's
# collar is a straight tube of the male radius scaled (0.066) round a vertical axis, far off the short, leaning female
# neck; and its flange ends on the breastplate's surface (cups, ease, 2 cm of push), which is not there under the
# big-bust petos: it stood out level like a visor over the bodice, its edge showing.
COLLAR_GAP = 0.011          # m collar to the neck's skin (the head turns +-14 deg and nods ~10 in the game)
COLLAR_R = (0.046, 0.066)   # its radius stays in this range (the old tube: 0.066)
COLLAR_BLUR = 6             # columns each way the measured radius is blurred over (of pp.NU["gola"])
FLANGE_FIT = 0.007          # m flange to the skin where no plate lies under it (bodice 3.2 mm + 1 + 3 of air)
FLANGE_FIT_T = (-0.60, -0.30)  # cos t: the fit fades in from the first to the second (the back lies on the back plate)
# The fit measures the skin itself with rays from the torso axis (arms and shoulders in): FTorso's map over the armpit
# is made up (no torso skin there to hit) and pushed the flange's corners out as a brim; laid on the skin with rays
# down they hung as two fangs over the chest.
GORGET_KEY_SMOOTH = 60      # more rounds of smooth_keys on the fitted gorget alone: following the skin of a big bust
                            # vertex by vertex it came out dented
FLANGE_FIT_ROLL = (0.003, 0.003)   # its rim (pm.ROLL 5 x 5 mm read as a thick edge standing off the chest)


def gorget(T, st, body_obj, rig):
    """pp.gorget with the collar measured on the neck (rays from the Neck-Head line, per column, at the collar's base
    and top) and, with st['gorget_fit'], the front of the flange lying FLANGE_FIT over the skin: a straight run from
    the collar's base to the skin under its edge, never nearer the skin than that."""
    taper = st["flange"][3]
    edge = pp.escote(st)
    ztf, ztb, rc, z0 = st["collar"]
    n = pp.NU["gola"]
    nk, hd = (np.array(rig.data.bones[b].head_local) for b in ("Neck", "Head"))
    bvh = ab.tree(body_obj)

    def centre(z):
        return nk + (hd - nk) * (z - nk[2]) / (hd[2] - nk[2])

    def radius(t, z):
        c = centre(z)
        hit = bvh.ray_cast(Vector((c[0], c[1], z)), Vector((math.sin(t), -math.cos(t), 0)), 0.2)
        return min(COLLAR_R[1], max(COLLAR_R[0], (hit[3] if hit[0] is not None else COLLAR_R[1]) + COLLAR_GAP))
    ts = [2 * math.pi * k / n for k in range(n)]
    tops = [ztf * max(0.0, math.cos(t)) + ztb * (1 - max(0.0, math.cos(t))) for t in ts]
    R = np.array([[radius(t, z0) for t in ts], [radius(t, zt) for t, zt in zip(ts, tops)]])
    R = 0.5 * (R + R[:, (-np.arange(n)) % n])                      # the same on both sides
    R = np.minimum(ab.blur(R, COLLAR_BLUR, 1, True), COLLAR_R[1])
    R[1] = np.maximum(R[1], R[0] - 0.006)      # no funnel: the top never much narrower than the base
    fit = st.get("gorget_fit")

    def skin_r(t, z):
        hit = bvh.ray_cast(Vector((pp.AXIS[0], pp.AXIS[1], z)), Vector((math.sin(t), -math.cos(t), 0)), 0.4)
        return hit[3] if hit[0] is not None else T.r(t, z)
    bm = bmesh.new()
    rings = []
    for k, t in enumerate(ts):
        sn, cs = math.sin(t), math.cos(t)
        front, back = max(0.0, cs), max(0.0, -cs)
        d = Vector((sn, -cs, 0))
        ct, c0 = centre(tops[k]), centre(z0)
        top = Vector((ct[0], ct[1], tops[k])) + d * R[1, k]
        p0 = Vector((c0[0], c0[1], z0)) + d * R[0, k]
        p2 = T.point(t, edge(t), st["push"]["gola"], ridge=True)
        p2.x = pp.AXIS[0] + (p2.x - pp.AXIS[0]) * (taper + (1 - taper) * (front + back))
        w = al.smooth((cs - FLANGE_FIT_T[0]) / (FLANGE_FIT_T[1] - FLANGE_FIT_T[0])) if fit else 0.0
        # (the closed peto keeps its flange on the breastplate everywhere: fitting only its corners over the armhole cut,
        # tried 2026-11-29, bared 1,200 mm2 more of each shoulder between collar and pauldron)
        if w:
            p2 = p2.lerp(Vector((pp.AXIS[0], pp.AXIS[1], edge(t))) + d * (skin_r(t, edge(t)) + FLANGE_FIT), w)
        p1 = p0.lerp(p2, 0.45)
        p1.z = z0 - (pp.FLANGE_SAG + (0.5 - pp.FLANGE_SAG) * w) * (z0 - p2.z)     # fitted: a straight run, no shelf
        col = [top]
        for j in range(pp.GORGET_RINGS + 1):
            u = j / pp.GORGET_RINGS
            q = p0 * (1 - u) ** 2 + p1 * 2 * u * (1 - u) + p2 * u * u
            if w and j:         # never nearer the skin than the fit (the collarbones under a straight run)
                r = math.hypot(q.x - pp.AXIS[0], q.y - pp.AXIS[1])
                need = (skin_r(t, q.z) + FLANGE_FIT) * w
                if r < need:
                    q.x, q.y = pp.AXIS[0] + (q.x - pp.AXIS[0]) * need / r, pp.AXIS[1] + (q.y - pp.AXIS[1]) * need / r
            col.append(q)
        rings.append([bm.verts.new(c) for c in col])
    for k in range(n):
        a, b = rings[k], rings[(k + 1) % n]
        for j in range(len(a) - 1):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    print("gola: radio del cuello %.3f-%.3f en la base, %.3f-%.3f arriba (antes %.3f)%s" % (
        R[0].min(), R[0].max(), R[1].min(), R[1].max(), rc, ", faldon sobre la piel" if fit else ""))
    return bm


def smooth_island(ob, seed, rounds):
    """smooth_keys with more rounds on the mesh island of vertex `seed` (the gorget: it holds the highest vertex)."""
    me = ob.data
    n = len(me.vertices)
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    a, b = e[0::2], e[1::2]
    isl = np.zeros(n, bool)
    isl[seed] = True
    while True:
        grow = isl.copy()
        grow[a[isl[b]]] = True
        grow[b[isl[a]]] = True
        if grow.sum() == isl.sum():
            break
        isl = grow
    m = isl[a]
    a, b = a[m], b[m]
    deg = np.maximum(np.bincount(a, minlength=n) + np.bincount(b, minlength=n), 1)
    basis = np.empty(n * 3)
    me.shape_keys.key_blocks[0].data.foreach_get("co", basis)
    for kb in me.shape_keys.key_blocks[1:]:
        co = np.empty(n * 3)
        kb.data.foreach_get("co", co)
        d = (co - basis).reshape(n, 3)
        for _ in range(rounds):
            sm = np.zeros_like(d)
            np.add.at(sm, a, d[b])
            np.add.at(sm, b, d[a])
            d[isl] = 0.5 * d[isl] + 0.5 * sm[isl] / deg[isl, None]
        kb.data.foreach_set("co", basis + d.ravel())


def build(body_obj, rig, st=STYLE, name=NAME, keys=True):
    mats = [pp.soft_mat(n) for n in ("acero", "acero_borde", "cuero")]
    T = FTorso(body_obj, st)
    objs = []
    base_escote, pp.escote = pp.escote, flange_edge     # pp.plates and pp.gorget look it up at call time
    try:
        for n, bm, seam, tucked in plates(T, st):
            pp.outward(bm, Vector((pp.AXIS[0], pp.AXIS[1], 1.18)))
            pp.roll_except(bm, seam, tucked)
            objs.append(pp.to_object(bm, n, mats))
        bm = gorget(T, st, body_obj, rig)
    finally:
        pp.escote = base_escote
    pp.outward(bm, Vector((pp.NECK_AXIS[0], pp.NECK_AXIS[1], 1.32)))
    roll, pm.ROLL = pm.ROLL, FLANGE_FIT_ROLL if st.get("gorget_fit") else pm.ROLL
    try:
        pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    finally:
        pm.ROLL = roll
    objs.append(pp.to_object(bm, "gola", mats))
    for o in objs:
        pp.harden(o, st["thick"])
    ob = objs[0]
    objs.append(details(ob, T, mats, st))
    with bpy.context.temp_override(active_object=ob, selected_editable_objects=objs, object=ob):
        bpy.ops.object.join()
    ob.name = ob.data.name = name
    pm.sharpen(ob)
    pp.world_uv(ob)
    pa.skin_from_body(ob, body_obj, rig)     # torso bones only: the bust spring bones are not copied
    # verts nearest the head (collar top) or 100 % on the bust bones come out unweighted
    lone = [v for v in ob.data.vertices if sum(g.weight for g in v.groups) < 1e-4]
    neck = [v.index for v in lone if v.co.z > 1.36]
    ob.vertex_groups["Neck"].add(neck, 1.0, "REPLACE")
    ob.vertex_groups["UpperChest"].add([v.index for v in lone if v.co.z <= 1.36], 1.0, "REPLACE")
    assert all(sum(g.weight for g in v.groups) > 1e-4 for v in ob.data.vertices), "unweighted verts"
    if keys:
        copy_keys(ob, body_obj, rig, flat=cup_lift(ob, st))
        if st.get("gorget_fit"):
            smooth_island(ob, max(ob.data.vertices, key=lambda v: v.co.z).index, GORGET_KEY_SMOOTH)
    print("%s: %d verts, %d tris, %d to Neck, %d to UpperChest" % (
        name, len(ob.data.vertices), sum(len(p.vertices) - 2 for p in ob.data.polygons),
        len(neck), len(lone) - len(neck)))
    return ob


def set_bust(objs, v):
    for o in objs:
        kb = o.data.shape_keys.key_blocks if o.data.shape_keys else {}
        for n in ("Bust_Small", "Bust_Big"):
            if n in kb:
                kb[n].value = max(0.0, -v) if n == "Bust_Small" else max(0.0, v)
    bpy.context.view_layer.update()


def sheet(body_obj, rig, ob, path, tiles):
    """Row 1: the plate alone; row 2: worn (arms down, arms up); row 3: bust small, base, big."""
    lines = [pa.outline(ob, pa.OUTLINE[0]), pa.outline(body_obj, pa.OUTLINE[1])]
    for md in lines:
        md.show_viewport = False
    os.makedirs(tiles, exist_ok=True)
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    body_obj.hide_render = True
    rows = [[ap.tile(rig, rz, "peto " + lab, os.path.join(tiles, "s%d.png" % i), *SHEET_ALONE)
             for i, (lab, rz) in enumerate(views)]]
    body_obj.hide_render = False
    line = []
    for i, (lab, fn, rz) in enumerate([("puesto frente", pg.pose_arms_down, 0),
                                       ("puesto tres cuartos", pg.pose_arms_down, -35),
                                       ("puesto espalda", pg.pose_arms_down, 180),
                                       ("brazos arriba", pg.pose_overhead, -35)]):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        print("poke %-20s plate verts inside the body %d, without the arms %d" % (
            lab, pa.poke(body_obj, ob)[0], al.poke_bare(body_obj, ob)))
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d.png" % i), *SHEET_WORN))
    rows.append(line)
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    line = []
    if ob.data.shape_keys:
        for i, (lab, v, rz) in enumerate([("busto chico", -1, -60), ("busto base", 0, -60),
                                          ("busto grande", 1, -60), ("busto grande perfil", 1, -90)]):
            set_bust([body_obj, ob], v)
            print("poke %-20s plate verts inside the body without the arms %d" % (lab, al.poke_bare(body_obj, ob)))
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "b%d.png" % i), *SHEET_ALONE))
        set_bust([body_obj, ob], 0)
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    for md in lines:
        md.id_data.modifiers.remove(md)
    ob.data.materials.pop()


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    body_obj, rig = vg.open_sex("f")
    pp.review_light()
    ob = build(body_obj, rig, keys="nokeys" not in args)
    if "noexport" not in args:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    if "nosheet" not in args:
        sheet(body_obj, rig, ob, SHEET, os.path.join(ap.OUT, "_tiles_fem_peto"))
    if "noexport" not in args:
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        ap.export(rig, [ob], fbx)
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
