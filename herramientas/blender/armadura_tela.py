"""Cloth decoration pieces over the heavy plate kit, procedural: a waist sash with knot and hanging
tails (faja) and a front/back hanging cloth panel skirt (faldon), in a neutral linen base texture
multiplied by a dynamic colour tint (not baked into the texture map).

    blender --background --factory-startup --python armadura_tela.py [-- faja faldon nokeys nosheet var export]

Needs salida/Armaduras/piernas_m.blend (run armadura_piernas.py first): the cloth pieces are
measured over the breastplate, faulds, trousers and leg plates, and worn with the full kit on the
review sheets. Out: salida/Armaduras/{tela,faja,faldon}_m.blend, {faja,faldon}_m.fbx and sheets in
docs/galeria/personajes/tela_decoracion.png and tela_variantes.png.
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

import armadura_brazos as ab  # noqa: E402  (Cover, tree, grid, rim, obj, join, outlines, drop_outlines, poke)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify)
import armadura_peto as pa  # noqa: E402  (copy_body_keys)
import armadura_peto_mcp as pm  # noqa: E402  (ROLL, sharpen)
import armadura_peto_placas as pp  # noqa: E402  (NAME, pbr_mat, outward, pm_roll_edges, harden, world_uv)
import armadura_piernas as al  # noqa: E402  (Inward, AXIS, LIFT, BOTTOMS, peto_edge, edge_shape, smooth, poses, poke_bare)
import comun  # noqa: E402  (srgb_to_linear)
import personajes_galeria as pg  # noqa: E402  (GAL, reset_pose, stitch)

LEGS_BLEND = os.path.join(ap.OUT, "piernas_m.blend")
PIECES = ("faja", "faldon")
KIT_NAMES = (
    "camisa_m", "hombreras_m", "coderas_m", "brazales_m",
    "pantalon_m", "faldar_m", "rodilleras_m", "grebas_m",
)
LEG_NAMES = ("pantalon_m", "faldar_m", "rodilleras_m", "grebas_m")
if "RightUpperLeg" not in ab.GROUPS:
    ab.GROUPS = ab.GROUPS + ("RightUpperLeg",)
D2R = ab.D2R
COVER_Z = (0.40, 1.14)          # vertical span of the hanging hull cover (m)
COVER_STEP_DEG = 3              # angular step of the 360-deg cover map (deg)
COVER_STEP_Z = 0.005            # vertical step of the cover map (m)
COVER_RAY_LEN = 0.40            # inward ray cast start radius from torso axis (m)

# ------------------------------------------------------------------ materials and palette
DECOR = dict(
    col=(0.82, 0.80, 0.78),     # neutral light linen base so Unity/Blender can tint by multiplication
    metal=0.0,                  # dielectric fabric
    rough=(0.80, 1.0),          # matte linen roughness range
    src="rough_linen",          # Poly Haven linen weave texture set
    alb=False,                  # overlay inverted roughness weave onto base colour
    mix=0.25,                   # weave contrast strength
    rep=4.0,                    # texture repeats per world metre
    nor=0.6,                    # normal map strength
    emit=0.1,                   # subtle self-emission to match the character shading
)
DECOR_BORDE = dict(DECOR, col=(0.92, 0.90, 0.86))   # lighter neutral base for hems and trim
SHEEN = 0.5                     # cloth grazing sheen weight

PALETTE = [
    ("carmesi", (0.55, 0.08, 0.08), (0.85, 0.70, 0.35)),
    ("azul real", (0.10, 0.18, 0.50), (0.85, 0.82, 0.75)),
    ("verde bosque", (0.10, 0.32, 0.16), (0.80, 0.70, 0.40)),
    ("negro", (0.06, 0.06, 0.07), (0.75, 0.10, 0.10)),
    ("blanco hueso", (0.85, 0.82, 0.74), (0.55, 0.10, 0.10)),
    ("morado", (0.32, 0.10, 0.40), (0.80, 0.78, 0.80)),
    ("ocre", (0.70, 0.50, 0.12), (0.20, 0.12, 0.06)),
]

# ------------------------------------------------------------------ styles (every number named)
TAIL_ENDS = ("straight", "v", "ragged")
PANEL_BOTTOMS = al.BOTTOMS + ("ragged",)

FAJA = dict(
    width=0.065,                # vertical height of the waist sash band (m)
    ease=0.006,                 # radial clearance over the waist hull (m)
    folds=0.002,                # shallow diagonal wrinkle amplitude (m)
    knot=1,                     # hip side of the knot: +1 = left hip (+X), -1 = right hip (-X)
    knot_t=80,                  # knot angular position from front centre (deg, signed by knot)
    tails=2,                    # number of hanging tail strips under the knot (1 or 2)
    tail_len=(0.30, 0.22),      # length of each tail hanging below the knot (m)
    tail_w=(0.045, 0.055),      # width of each tail strip (m)
    tail_end="straight",        # tail tip cut shape (TAIL_ENDS: straight, v, ragged)
    knot_size=(0.055, 0.030, 0.045),  # squashed knot UV sphere size: tangential, radial, vertical (m)
    knot_embed=0.35,            # fraction of knot radial thickness embedded into the sash band
    tail_lift=0.004,            # extra radial push over ease so tails lie on faulds and tassets (m)
    tail_step=0.0025,           # radial spacing between first and second tail to prevent overlap (m)
    tail_root=0.008,            # tangential offset of each tail root from the knot centre (m)
    tail_splay=0.026,           # tangential divergence of the tails from top to bottom (m)
    tail_flare=0.12,            # fractional widening of each tail strip toward its tip
    tail_tuck=0.15,             # fraction of sash band height where tail roots tuck under the knot
    tail_follow=0.8,            # UpperLeg weight share at the bottom of each tail (rest Hips)
    cut_depth=0.028,            # vertical depth of v or ragged cut at the tail tip (m)
    thick=0.002,                # solidify thickness of sash band and tails (m)
    hem=(0.0015, 0.004),        # rolled rim lip: (normal lift, outward extension) (m)
)

FALDON = dict(
    width=0.22,                 # horizontal arc width of each panel at the top edge (m)
    bottom=0.55,                # world z of the panel bottom edge (m)
    flare=0.012,                # outward radial flare from top (0) to bottom (1) (m)
    ease=0.006,                 # radial clearance over the hanging hull (m)
    back=True,                  # whether to build a rear panel at t = 180 deg in addition to t = 0
    bottom_kind="straight",     # bottom outline shape (PANEL_BOTTOMS)
    drop=0.045,                 # vertical shaping depth for non-straight bottom outlines (m)
    tuck=0.005,                 # how far below peto bottom bot(t) the panel top edge starts (m)
    front_follow=0.9,           # UpperLeg weight share at the bottom of each front half (its own side's leg)
    back_follow=0.8,            # same for the back halves (sitting: they fold under the thighs, as cloth sat on)
    slit_overlap=0.008,         # the two halves of a panel overlap this much at the centre slit (m)
    slit_step=0.0035,           # the +X half sits this much further out where they overlap (no z-fight) (m)
    ramp=0.40,                  # top fraction of panel height over which Hips ramps to leg follow
    folds=0.016,                # depth of the vertical drape folds at the hem (m); 5 mm still read as an apron
    fold_top=0.25,              # share of that depth already at the top edge (cloth gathered under the sash)
    fold_n=6.0,                 # folds across the whole panel (both halves)
    fold_phase=0.0,             # shifts the folds sideways (variants)
    hem=(0.0015, 0.004),        # rolled hem lip on sides and bottom: (normal lift, outward extension) (m)
)

NG = dict(
    sash_cols=96,               # columns around the full 360-deg sash ring
    sash_rows=6,                # rows across the sash band height
    knot_seg=16,                # longitudinal segments of the squashed knot UV sphere
    knot_rings=10,              # latitudinal rings of the squashed knot UV sphere
    tail_cols=12,               # columns across each sash tail strip (resolves v/ragged cuts)
    tail_rows=20,               # rows along each sash tail strip
    panel_cols=60,              # columns across each skirt panel (both halves; resolves the folds)
    panel_rows=24,              # rows down each skirt panel
)

FREE_ATTR = "libre"             # vertex colour (R) read by Unity Cloth: 0 = pinned to the skinning, 1 = free to swing
FRAME_PIVOT = 0.86              # camera pivot z for full-kit review tiles (m)
FRAME_ORTHO = 1.9               # camera ortho scale for full-kit review tiles


# ------------------------------------------------------------------ scene & materials

def open_scene():
    """Open piernas_m.blend and return body, rig, breastplate and the 8 kit objects."""
    bpy.ops.wm.open_mainfile(filepath=LEGS_BLEND)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_m"], ob["humano_m_rig"], ob[pp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    kit = {n: ob[n] for n in KIT_NAMES}
    return body, rig, peto, kit


def base_decor_mats():
    """Build or fetch the neutral untinted decor and decor_borde PBR materials."""
    return (
        pp.pbr_mat("decor", DECOR, sheen=SHEEN),
        pp.pbr_mat("decor_borde", DECOR_BORDE, sheen=SHEEN),
    )


def tinted(mat, rgb, suffix):
    """Copy a neutral cloth material and multiply its base image output by an sRGB tint node."""
    m = mat.copy()
    m.name = "%s_%s" % (mat.name, suffix)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    base = next(
        lk.from_node for lk in nt.links
        if lk.to_node == bsdf and lk.to_socket == bsdf.inputs["Base Color"]
    )
    if base.type != "TEX_IMAGE":
        base = next(
            n for n in nt.nodes
            if n.type == "TEX_IMAGE" and n.image and n.image.colorspace_settings.name == "sRGB"
        )
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    next(s for s in mix.inputs if s.name == "Factor" and s.type == "VALUE").default_value = 1.0
    in_a = next(s for s in mix.inputs if s.name == "A" and s.type == "RGBA")
    in_b = next(s for s in mix.inputs if s.name == "B" and s.type == "RGBA")
    out_c = next(s for s in mix.outputs if s.type == "RGBA")
    lin = tuple(comun.srgb_to_linear(c) for c in rgb) + (1.0,)
    rgb_node = nt.nodes.new("ShaderNodeRGB")
    rgb_node.outputs[0].default_value = lin
    nt.links.new(base.outputs["Color"], in_a)
    nt.links.new(rgb_node.outputs[0], in_b)
    nt.links.new(out_c, bsdf.inputs["Base Color"])
    nt.links.new(out_c, bsdf.inputs["Emission Color"])
    m.diffuse_color = lin
    m["tint"] = tuple(float(c) for c in rgb)
    return m


def palette_mats(pal_entry, suffix=None):
    """Return [main_mat, trim_mat] tinted for a (name, main_rgb, trim_rgb) palette entry."""
    name, main_rgb, trim_rgb = pal_entry
    tag = suffix if suffix else name.replace(" ", "_")
    d0, d1 = base_decor_mats()
    return [tinted(d0, main_rgb, tag), tinted(d1, trim_rgb, tag)]


def freedom(ob, fn=lambda co: 0.0):
    """Unity Cloth max-distance map as a point colour: the hanging parts are single-layer sheets
    (Cloth simulates every vertex: two solidified shells would drift apart), pinned at the top."""
    a = ob.data.color_attributes.new(FREE_ATTR, "FLOAT_COLOR", "POINT")
    for v, d in zip(ob.data.vertices, a.data):
        k = max(0.0, min(1.0, fn(v.co)))
        d.color = (k, k, k, 1.0)


# ------------------------------------------------------------------ measuring

def cloth_cover(peto, kit, zr=COVER_Z):
    """Full 360-deg inward-ray cover over peto and leg pieces (z 0.40..1.14), hanging down."""
    objs = [peto, kit["faldar_m"], kit["pantalon_m"]] + [
        kit[n] for n in LEG_NAMES if n not in ("faldar_m", "pantalon_m")
    ]
    c = Vector((al.AXIS[0], al.AXIS[1], 0.0))
    ts = np.radians(np.arange(-180, 180, COVER_STEP_DEG))
    zs = np.arange(zr[0], zr[1] + 1e-9, COVER_STEP_Z)
    C = ab.Cover(
        lambda t, z: c + Vector((0.0, 0.0, z)),
        lambda t, z: Vector((math.sin(t), -math.cos(t), 0.0)),
        ts, zs,
        [(al.Inward(ab.tree(o), COVER_RAY_LEN), COVER_RAY_LEN) for o in objs],
        wrap_t=True,
    )
    for i in range(len(zs) - 2, -1, -1):       # hangs: never narrower going down
        C.R[i] = np.maximum(C.R[i], C.R[i + 1])
    return C


def measure(peto, kit):
    """Build the hanging cover map and measure the breastplate bottom edge bot(t), rin(t)."""
    C = cloth_cover(peto, kit)
    edge = al.peto_edge(peto, C)
    return C, edge


def ragged_profile(u, phase=0.0):
    """Deterministic jagged torn-cloth tooth profile in 0..1 across u in [-1, 1]."""
    a = abs(((u * 3.0 + phase) % 1.0) * 2.0 - 1.0)
    b = abs(((u * 6.5 + phase * 1.7 + 0.35) % 1.0) * 2.0 - 1.0)
    return 0.6 * a + 0.4 * b


def tail_cut(kind, u, depth, idx=0):
    """Vertical cut offset at the bottom of a sash tail for u in [-1, 1]."""
    if kind == "v":
        return depth * abs(u)
    if kind == "ragged":
        return depth * ragged_profile(u, 0.23 * idx)
    return 0.0


def panel_edge(kind, u):
    """Bottom outline 0..1 across a skirt panel (u in [-1, 1]): al.edge_shape plus ragged."""
    if kind == "ragged":
        return 1.0 - ragged_profile(u, 0.1)
    return al.edge_shape(kind, u)


# ------------------------------------------------------------------ waist sash (faja)

def sash(C, edge, st, mats):
    """Closed 360-deg waist sash on bot(t), squashed UV-sphere knot at knot_t, and hanging tails."""
    bot, _ = edge
    w, e, folds, th = st["width"], st["ease"], st["folds"], st["thick"]
    lo = lambda t: bot(t) - 0.5 * w  # noqa: E731
    hi = lambda t: bot(t) + 0.5 * w  # noqa: E731

    def band_push(t, z, v):
        # Seamless diagonal wrinkles around the 360-deg ring + LIFT where the sash crosses the peto rim.
        ang = t - z * 18.0
        n = noise.noise(Vector((math.cos(ang) * 3.5, math.sin(ang) * 3.5, z * 45.0)))
        rim_clear = al.LIFT * math.sin(math.pi * v)
        return e + rim_clear + folds * (0.5 + 0.5 * n)

    bm, _ = ab.grid(C, -math.pi, math.pi, NG["sash_cols"], lo, hi, NG["sash_rows"], band_push)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    pp.outward(bm, C.origin(0.0, 1.0))
    roll = pm.ROLL
    pm.ROLL = st["hem"]
    pp.pm_roll_edges(bm, [ed for ed in bm.edges if ed.is_boundary])
    pm.ROLL = roll
    band_ob = ab.obj(bm, "faja_banda", mats, {"Hips": 1.0})
    pp.harden(band_ob, th)
    parts = [band_ob]

    # Knot: squashed UV sphere sitting on the sash band at knot * knot_t degrees.
    tk = st["knot"] * st["knot_t"] * D2R
    zk = bot(tk)
    kw, kd, kh = st["knot_size"]
    p_band = band_push(tk, zk, 0.5) + th
    rad_dir = C.direction(tk, zk)
    up_dir = Vector((0.0, 0.0, 1.0))
    tan_dir = up_dir.cross(rad_dir).normalized()
    knot_c = C.point(tk, zk, p_band + (0.5 - st["knot_embed"]) * kd)

    bm_k = bmesh.new()
    sph = bmesh.ops.create_uvsphere(
        bm_k, u_segments=NG["knot_seg"], v_segments=NG["knot_rings"], radius=0.5
    )
    for v in sph["verts"]:
        lx, ly, lz = v.co.x, v.co.y, v.co.z
        wr = folds * 0.5 * noise.noise(Vector((lx * 9.0, ly * 9.0, lz * 9.0)))
        v.co = (
            knot_c
            + tan_dir * (lx * kw)
            + rad_dir * (ly * kd + wr)
            + up_dir * (lz * kh)
        )
    pp.outward(bm_k, knot_c)
    parts.append(ab.obj(bm_k, "faja_nudo", mats, {"Hips": 1.0}))

    # Tails: strips hanging from under the knot over the faulds and tassets.
    n_tails = st["tails"]
    z_top = zk - st["tail_tuck"] * w
    leg_bone = "LeftUpperLeg" if st["knot"] > 0 else "RightUpperLeg"
    nu, nv = NG["tail_cols"], NG["tail_rows"]

    for k in range(n_tails):
        t_len = st["tail_len"][k % len(st["tail_len"])]
        t_w = st["tail_w"][k % len(st["tail_w"])]
        splay_dir = (-1 if k == 0 else 1) if n_tails > 1 else 0
        bm_t = bmesh.new()
        cols = []
        for i in range(nu + 1):
            u = 2.0 * i / nu - 1.0
            cut = tail_cut(st["tail_end"], u, st["cut_depth"], k)
            eff_len = max(0.06, t_len - cut)
            col = []
            for j in range(nv + 1):
                v = j / nv
                z = max(COVER_Z[0], z_top - v * eff_len)
                r_h = max(0.10, C.r(tk, z))
                arc = (
                    splay_dir * (st["tail_root"] + st["tail_splay"] * v)
                    + u * 0.5 * t_w * (1.0 + st["tail_flare"] * v)
                )
                t = tk + arc / r_h
                top_clear = (th + al.LIFT) * max(0.0, 1.0 - v / 0.22)
                ripple = folds * 0.6 * (0.5 + 0.5 * math.sin(u * math.pi * 2.0 + v * 3.0))
                push = e + st["tail_lift"] + k * st["tail_step"] + top_clear + ripple
                col.append(bm_t.verts.new(C.point(t, z, push)))
            cols.append(col)
        for a, b in zip(cols, cols[1:]):
            for j in range(nv):
                bm_t.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
        pp.outward(bm_t, C.origin(0.0, z_top - 0.5 * t_len))
        top_verts = {c[0] for c in cols}
        roll = pm.ROLL
        pm.ROLL = st["hem"]
        ab.rim(bm_t, top_verts)
        pm.ROLL = roll

        def tail_w(co, z0=z_top, ln=t_len, bone=leg_bone):
            vf = max(0.0, min(1.0, (z0 - co.z) / max(0.05, ln)))
            wl = st["tail_follow"] * al.smooth(vf)
            return {"Hips": 1.0 - wl, bone: wl} if wl > 1e-4 else {"Hips": 1.0}

        tail_ob = ab.obj(bm_t, "faja_cola%d" % k, mats, tail_w)
        freedom(tail_ob, lambda co, z0=z_top, ln=t_len: al.smooth((z0 - co.z) / max(0.05, ln)))
        parts.append(tail_ob)

    return parts


# ------------------------------------------------------------------ panel skirt (faldon)

def panel_skirt(C, edge, st, mats):
    """Front hanging cloth panel at t=0 and optional back panel at t=180, tucked under the sash."""
    bot, _ = edge
    e, flare = st["ease"], st["flare"]
    specs = [("faldon_frente", 0.0, st["front_follow"])]
    if st["back"]:
        specs.append(("faldon_espalda", math.pi, st["back_follow"]))

    parts = []
    for pname, tc, follow in specs:
        zt_c = bot(tc) - st["tuck"]
        r_top = max(0.10, C.r(tc, zt_c))
        ht = (st["width"] * 0.5) / r_top
        hi = lambda t: bot(t) - st["tuck"]  # noqa: E731

        def lo(t, tc=tc, ht=ht):
            u = (t - tc) / max(1e-4, ht)
            return max(COVER_Z[0], st["bottom"] - st["drop"] * panel_edge(st["bottom_kind"], u))

        def push(t, z, v_grid, tc=tc, ht=ht):
            v = 1.0 - v_grid  # 0 at top edge (hi), 1 at bottom edge (lo)
            u = (t - tc) / max(1e-4, ht)
            # two uneven sine families: tubes of different width, deeper towards the hem; outward only
            a = math.pi * st["fold_n"] * (u + 1.0) + st["fold_phase"]
            f = 0.5 + 0.5 * (0.65 * math.sin(a) + 0.35 * math.sin(2.3 * a + 1.7))
            pleat = st["folds"] * f * (st["fold_top"] + (1.0 - st["fold_top"]) * v)
            return e + flare * v + pleat

        span_z = max(0.05, zt_c - st["bottom"])
        ramp_z = st["ramp"] * span_z
        ov = 0.5 * st["slit_overlap"] / r_top
        # split in two halves at the centre, each following its own thigh: one whole panel between
        # the legs is crossed by the forward thigh when walking (about 500 verts inside the body)
        for side, (t0, t1) in ((-1, (tc - ht, tc + ov)), (1, (tc - ov, tc + ht))):
            x_sign = math.sin(0.5 * (t0 + t1))
            bone = "LeftUpperLeg" if x_sign > 0 else "RightUpperLeg"
            step = st["slit_step"] if x_sign > 0 else 0.0
            half_push = (lambda t, z, v, f=push, k=step: f(t, z, v) + k)
            bm, rows = ab.grid(C, t0, t1, NG["panel_cols"] // 2, lo, hi, NG["panel_rows"], half_push)
            pp.outward(bm, C.origin(0.0, 0.5 * (zt_c + st["bottom"])))
            roll = pm.ROLL
            pm.ROLL = st["hem"]
            ab.rim(bm, rows["hi"])
            pm.ROLL = roll

            def panel_w(co, z0=zt_c, rz=ramp_z, fl=follow, b=bone):
                s_ = fl * al.smooth((z0 - co.z) / max(1e-4, rz))
                return {"Hips": 1.0 - s_, b: s_} if s_ > 1e-4 else {"Hips": 1.0}

            ob = ab.obj(bm, "%s_%d" % (pname, side), mats, panel_w)
            freedom(ob, lambda co, z0=zt_c, sz=span_z: al.smooth((z0 - co.z) / sz))
            parts.append(ob)

    return parts


# ------------------------------------------------------------------ assembly & variants

def finish(parts, name, body, rig, keys):
    """Join whole cloth piece (no mirroring), sharpen, world UVs, drop empty groups, rig and check weights."""
    for o in parts:
        if FREE_ATTR not in o.data.color_attributes:
            freedom(o)      # band, knot: pinned (and still solid)
    ob = ab.join(parts, name)
    ca = ob.data.color_attributes
    ca.active_color = ca[FREE_ATTR]
    ca.render_color_index = ca.find(FREE_ATTR)
    pm.sharpen(ob)
    pp.world_uv(ob)
    used = {x.group for v in ob.data.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob.vertex_groups if g.index not in used]:
        ob.vertex_groups.remove(g)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    if keys:
        pa.copy_body_keys(ob, body, rig)
    me = ob.data
    print("%s: %d verts, %d tris" % (name, len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons)))
    lone = sum(1 for v in me.vertices if sum(g.weight for g in v.groups) < 1e-4)
    assert lone == 0, "%s: %d unweighted verts" % (ob.name, lone)
    return ob


def build(body, peto, rig, kit, styles, mats=None, suffix="_m", keys=True, cover=None):
    """Build faja and/or faldon in rest pose; returns dict piece -> finished mesh object."""
    pg.reset_pose(rig)
    C, edge = cover if cover is not None else measure(peto, kit)
    if mats is None:
        mats = palette_mats(styles.get("palette", PALETTE[0]))
    out = {}
    if "faja" in styles:
        out["faja"] = finish(sash(C, edge, styles["faja"], mats), "faja" + suffix, body, rig, keys)
    if "faldon" in styles:
        out["faldon"] = finish(
            panel_skirt(C, edge, styles["faldon"], mats), "faldon" + suffix, body, rig, keys
        )
    return out


def variant(seed):
    """Random palette, sash and panel skirt style for seed; varies silhouette and colour."""
    r = random.Random(seed)
    pal = r.choice(PALETTE)
    fj = dict(FAJA)
    fj["width"] = r.uniform(0.05, 0.08)
    fj["knot"] = r.choice((-1, 1))
    fj["knot_t"] = r.uniform(60.0, 100.0)
    fj["tails"] = r.choice((1, 2))
    fj["tail_len"] = (r.uniform(0.15, 0.40), r.uniform(0.15, 0.40))
    fj["tail_w"] = (r.uniform(0.038, 0.065), r.uniform(0.038, 0.065))
    fj["tail_end"] = r.choice(TAIL_ENDS)
    fd = dict(FALDON)
    fd["width"] = r.uniform(0.16, 0.30)
    fd["bottom"] = r.uniform(0.42, 0.70)
    fd["back"] = r.random() < 0.70
    fd["bottom_kind"] = r.choice(PANEL_BOTTOMS)
    fd["flare"] = r.uniform(0.006, 0.020)
    fd["folds"] = r.uniform(0.010, 0.022)
    fd["fold_n"] = r.uniform(4.0, 8.0)
    fd["fold_phase"] = r.uniform(0.0, 2.0 * math.pi)
    return dict(palette=pal, faja=fj, faldon=fd)


# ------------------------------------------------------------------ poke & review sheets

POKE_POSES = [
    ("de pie", al.pose_stand),
    ("paso", al.pose_walk),
    ("sentado", al.pose_sit),
    ("lucha", al.pose_fight),
]


def report_poke(body, kit, objs, label):
    """Print vertex poke counts of faja and faldon behind body (bare), faldar_m and pantalon_m."""
    faldar = kit["faldar_m"]
    pantalon = kit["pantalon_m"]
    targets = [body, faldar, pantalon] + list(objs.values())
    lines = [m for o in targets for m in o.modifiers if m.name == "contorno" and m.show_viewport]
    for m in lines:
        m.show_viewport = False
    for k, o in objs.items():
        bare = al.poke_bare(body, o)
        in_faldar = ab.poke(faldar, o)[0]
        in_pants = ab.poke(pantalon, o)[0]
        print(
            "poke %-12s %-16s inside body (without arms) %d, inside faldar %d, inside pantalon %d (of %d)"
            % (k, label, bare, in_faldar, in_pants, len(o.data.vertices))
        )
    for m in lines:
        m.show_viewport = True


def poke_all(body, rig, kit, objs):
    """Evaluate and print poke counts across stand, walk, sit and fight poses."""
    for lab, fn in POKE_POSES:
        pg.reset_pose(rig)
        fn(rig, 1.0)
        report_poke(body, kit, objs, lab)
    pg.reset_pose(rig)


def decor_sheet(body, peto, rig, kit, objs, path, tiles):
    """2x4 review sheet of the full kit + crimson sash and panels across standing, walk, sit and fight poses."""
    os.makedirs(tiles, exist_ok=True)
    body.hide_render = False
    bpy.context.scene.render.resolution_percentage = 160
    all_objs = [body, peto] + list(kit.values()) + list(objs.values())
    mods = ab.outlines(all_objs)
    shots = [
        [
            ("de pie frente", al.pose_stand, 0),
            ("tres cuartos", al.pose_stand, -35),
            ("espalda", al.pose_stand, 180),
            ("paso", al.pose_walk, -80),
        ],
        [
            ("sentado tres cuartos", al.pose_sit, -40),
            ("sentado perfil", al.pose_sit, -90),
            ("lucha tres cuartos", al.pose_fight, -40),
            ("lucha perfil", al.pose_fight, -95),
        ],
    ]
    rows = []
    for i, row in enumerate(shots):
        line = []
        for j, (lab, fn, rz) in enumerate(row):
            pg.reset_pose(rig)
            fn(rig, 1.0)
            line.append(
                ap.tile(rig, rz, lab, os.path.join(tiles, "d%d%d.png" % (i, j)), FRAME_PIVOT, FRAME_ORTHO)
            )
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, path)
    ab.drop_outlines(mods)


def variants_sheet(body, peto, rig, kit, cover, base_objs, path, tiles, seeds=range(1, 9)):
    """2x4 variant sheet for seeds 1..8: full base kit + each seed's sash and panels in its palette colour."""
    os.makedirs(tiles, exist_ok=True)
    body.hide_render = False
    bpy.context.scene.render.resolution_percentage = 160
    for o in base_objs.values():
        o.hide_render = True
    keep = [body, peto] + list(kit.values())
    rows = [[], []]
    for idx, sd in enumerate(seeds):
        vst = variant(sd)
        pal = vst["palette"]
        vmats = palette_mats(pal, suffix="v%d" % sd)
        vobjs = build(body, peto, rig, kit, vst, mats=vmats, suffix="_v%d" % sd, keys=False, cover=cover)
        mods = ab.outlines(keep + list(vobjs.values()))
        al.pose_stand(rig, 1.0)
        rows[idx // 4].append(
            ap.tile(rig, -35, pal[0], os.path.join(tiles, "v%d.png" % sd), FRAME_PIVOT, FRAME_ORTHO)
        )
        pg.reset_pose(rig)
        ab.drop_outlines(mods)
        for o in vobjs.values():
            bpy.data.objects.remove(o)
    for o in base_objs.values():
        o.hide_render = False
    pg.stitch(rows, path)


def main(args):
    only = [a for a in args if a in PIECES] or list(PIECES)
    os.makedirs(ap.OUT, exist_ok=True)
    body, rig, peto, kit = open_scene()
    cover = measure(peto, kit)
    styles = {p: (FAJA if p == "faja" else FALDON) for p in only}
    mats = palette_mats(PALETTE[0])
    objs = build(body, peto, rig, kit, styles, mats=mats, keys="nokeys" not in args, cover=cover)
    for o in [peto] + list(kit.values()) + list(objs.values()):
        lone = sum(1 for v in o.data.vertices if sum(g.weight for g in v.groups) < 1e-4)
        assert lone == 0, "%s: %d unweighted verts" % (o.name, lone)
    allp = os.path.join(ap.OUT, "tela_m.blend")
    bpy.ops.wm.save_as_mainfile(filepath=allp)
    poke_all(body, rig, kit, objs)
    if "nosheet" not in args:
        decor_sheet(
            body, peto, rig, kit, objs,
            os.path.join(pg.GAL, "tela_decoracion.png"),
            os.path.join(ap.OUT, "_tiles_tela"),
        )
    if "var" in args:
        variants_sheet(
            body, peto, rig, kit, cover, objs,
            os.path.join(pg.GAL, "tela_variantes.png"),
            os.path.join(ap.OUT, "_tiles_tela_var"),
        )
    if "export" in args:
        for p in PIECES:
            name = p + "_m"
            bpy.ops.wm.open_mainfile(filepath=allp)
            for q in PIECES:
                if q != p and (q + "_m") in bpy.data.objects:
                    bpy.data.objects.remove(bpy.data.objects[q + "_m"])
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            rig = bpy.data.objects["humano_m_rig"]
            fbx = os.path.join(ap.OUT, name + ".fbx")
            ap.export(rig, [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
