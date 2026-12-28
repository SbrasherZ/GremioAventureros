"""School uniform pleated skirt for humano_f, starting civil clothes (author 2026-11-25, borradores/uniforme_escolar.md).
VRoid's skirt is ~30 loose pleat strips (no use for Cloth, book §19.3), so the skirt is femenina_faldas' closed single
layer pleated ring (Unity Cloth, `libre`, Sit keys) hung from the natural waist of the bare body instead of a breastplate,
at VRoid's length. Common.

    blender --background --factory-startup --python uniforme_falda_f.py [-- nokeys nosheet]

Out: salida/Armaduras/uniforme_falda_f.blend, docs/galeria/personajes/uniforme_falda_f.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_brazos as ab  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import armadura_tela as at  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_faldas as ff  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import personajes_galeria as pg  # noqa: E402

NAME = "uniforme_falda_f"
SHEET = os.path.join(pg.GAL, NAME + ".png")
TILES = os.path.join(ap.OUT, "_tiles_uniforme_falda_f")
WAIST = 1.085           # waistband top (VRoid's skirt top, 1.05 on its 4 % shorter rig x 1.057, a little lower:
                        # the vest covers it)
EASE = 0.004            # waistband over the skin
HULL_TOP = 1.13         # the hip hull reaches over the waist (femenina_faldas stops at 1.08)
at.PALETTE.append(("azul marino", (0.09, 0.11, 0.24), (0.85, 0.85, 0.85)))   # school navy (photos), in-process only
ST = dict(ff.FALDA, pleats=24, depth=0.019, depth_top=0.10, open=0.045,     # 24 pleats (photos), flat 3.5 cm band
          hem=0.765, back_drop=0.010, tuck=0.0, bell=0.26, stripe=None, slit=None,
          palette=len(at.PALETTE) - 1, fabric="sarga")      # wool twill: roughness only, the tint rules


def hull(objs, st):
    C = fl.hip_cover([o for o in objs if o is not None], zr=(ff.HEM[0] - st["back_drop"] - 0.05, HULL_TOP))
    for i in range(len(C.zs) - 2, -1, -1):
        if C.zs[i] < st["hang_z"]:
            C.R[i] = np.maximum(C.R[i], C.R[i + 1])
    return C


_edge = fl.peto_edge


def waist_edge(anchor, C):
    """No breastplate: the band sits on the waist, EASE over the hull (room() = EASE)."""
    if anchor is not None:
        return _edge(anchor, C)
    return (lambda t: WAIST), (lambda t: C.r(t, WAIST) + EASE + ab.SEAM)


# Knife pleats (author 2026-12-27: the box pleats read as grey painted stripes): each one leaves its fold standing, slopes back
# across its width and drops into a narrow valley. (share of the pleat, standout)
KNIFE = ((0.0, 0.0), (0.05, 0.92), (0.10, 1.0), (0.52, 0.74), (0.95, 0.42))
PLEATS_TILE = 4             # pleats across the cloth's map: its shading is drawn per pleat
TILE_V = 0.22               # m up the skirt per map


def columns(st, r=0.17):
    P = 2 * math.pi / st["pleats"]
    return [(-math.pi + (k + u) * P, f, 0) for k in range(st["pleats"]) for u, f in KNIFE]


def pleat_maps():
    """2K wool twill in the uniform's navy with every pleat's own shading: dark in the valley, lit on the fold."""
    n = 2048
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    p = (x * PLEATS_TILE) % 1.0
    tw = 0.5 + 0.5 * np.sin(2 * np.pi * (x * 110 + y * 110))        # one twill line every 2 mm
    fuzz = pp._highpass(pp._pixels("denim_fabric_06_rough_2k.jpg", False)[0][..., 0], 0.02)
    fuzz = (fuzz - fuzz.mean()) / fuzz.std()
    fuzz = fuzz[np.arange(n) * fuzz.shape[0] // n][:, np.arange(n) * fuzz.shape[1] // n]
    d = np.minimum(p, 1 - p)
    shade = 0.62 + 0.38 * al_smooth(d / 0.13) + 0.20 * np.exp(-((p - 0.10) / 0.030) ** 2) - 0.16 * al_smooth((p - 0.35) / 0.6)
    base = np.clip(np.array(NAVY)[None, None] * (shade * (0.88 + 0.24 * tw) * (1 + 0.05 * fuzz))[..., None], 0, 1)
    h = 0.6 * tw + 0.10 * fuzz
    gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 1.1, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 1.1
    nz = 1 / np.sqrt(1 + gx ** 2 + gy ** 2)
    out = {k: os.path.join(pp.MAPS, "uniforme_falda_%s.png" % k) for k in ("base", "ms", "nor")}
    os.makedirs(pp.MAPS, exist_ok=True)
    one = np.ones_like(h)
    pp._save(np.dstack([base, one]), (n, n), out["base"], True)
    pp._save(np.dstack([0 * h] * 3 + [np.clip(0.22 + 0.05 * tw + 0.02 * fuzz, 0, 1)]), (n, n), out["ms"], False)
    pp._save(np.dstack([-gx * nz * 0.5 + 0.5, -gy * nz * 0.5 + 0.5, nz * 0.5 + 0.5, one]), (n, n), out["nor"], False)
    return out


def al_smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


NAVY = (0.118, 0.135, 0.262)


def skirt_mats(i, fabric=None):
    m = pp.pbr_mat("uniforme_falda", dict(at.DECOR_BORDE, col=NAVY, emit=0.0, rep=1.0, nor=1.0, maps=pleat_maps()), sheen=0.15)
    return [m, m]


def pleat_uv(ob):
    """u along the pleats (the map's shading falls on each), v up the skirt."""
    me = ob.data
    lay = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    P = np.array([v.co for v in me.vertices])
    t = np.array([a.value for a in me.attributes["t_uv"].data])
    u = (t + math.pi) / (2 * math.pi) * ST["pleats"] / PLEATS_TILE
    whole = ST["pleats"] / PLEATS_TILE
    for p in me.polygons:
        us = [u[me.loops[i].vertex_index] for i in p.loop_indices]
        hi = max(us)
        for i, x in zip(p.loop_indices, us):
            lay.data[i].uv = (x + whole if hi - x > whole / 2 else x, P[me.loops[i].vertex_index][2] / TILE_V)
    me.attributes.remove(me.attributes["t_uv"])


_ring = ff.skirt_ring


def skirt_ring(C, edge, st, mats):
    ob, nl = _ring(C, edge, st, mats)
    me = ob.data
    t = [0.0] * len(me.vertices)
    me.attributes["t_f"].data.foreach_get("value", t)
    me.attributes.new("t_uv", "FLOAT", "POINT").data.foreach_set("value", t)
    while len(me.materials) > 1:
        me.materials.pop()
    me.polygons.foreach_set("material_index", [0] * len(me.polygons))
    return ob, nl


ff.columns, ff.skirt_mats, ff.skirt_ring = columns, skirt_mats, skirt_ring
ff.hull = hull
fl.peto_edge = waist_edge

BAND_SKIN = 0.30        # libre share down which the top takes the skin's weights (Spine / Hips / thighs) over the
                        # skirt's Hips: at 1.085 the band is over the hip joint; on Hips alone, seated, the belly and
                        # groin closed over it and the sit drape tore (74 vertices pushed every step)
_sit = ff.sit_keys


def sit_keys(ob, body, rig, nl, lay, sk=ff.DRAPE, seat=None):
    f = fl.skin_weights(body, ("Hips", "Spine", "LeftUpperLeg", "RightUpperLeg"))
    me = ob.data
    names = {g.index: g.name for g in ob.vertex_groups}
    for n in ("Spine",):
        if n not in ob.vertex_groups:
            ob.vertex_groups.new(name=n)
    vg = {g.name: g for g in ob.vertex_groups}
    moved = 0
    for j, v in enumerate(me.vertices):
        u = al.smooth(lay["libre_f"][j] / BAND_SKIN)
        if u >= 1.0:
            continue
        own = {names[g.group]: g.weight for g in v.groups}
        sw = f(ob.matrix_world @ v.co)
        new = {b: own.get(b, 0.0) * u + sw.get(b, 0.0) * (1 - u) for b in set(own) | set(sw)}
        for b, w in new.items():
            if w > 1e-3:
                vg[b].add([j], w, "REPLACE")
            elif b in vg:
                vg[b].remove([j])
        moved += 1
    print("faja: %d vertices con los pesos de la piel" % moved)
    me.update()
    bpy.context.view_layer.update()       # the drape reads the evaluated mesh: without this it kept the old weights
    return _sit(ob, body, rig, nl, lay, sk, seat)


ff.sit_keys = sit_keys


def report(body, rig, sk):
    for lab, fn in ff.POSES:
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, [sk])
        msg = "MEDIDA %-8s falda dentro del cuerpo: rayos %d, normal %d" % (lab, fl.poke_rays(body, sk), al.poke_bare(body, sk))
        if fn is pg.pose_arms_down:
            msg += ", manos dentro %d" % ff.hands_in(body, sk)
        print(msg)
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, [sk])


def sheet(body, rig, sk):
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    fr = (0.85, 0.85)
    views = [("frente", 0, pg.pose_arms_down), ("tres cuartos", -35, pg.pose_arms_down), ("perfil", -90, pg.pose_arms_down),
             ("espalda", 180, pg.pose_arms_down), ("paso", -70, al.pose_walk), ("guardia", -35, fb.pose_guard),
             ("sentada", -45, fl.pose_sit), ("sentada", 0, fl.pose_sit)]
    tiles = []
    for i, (lab, rz, fn) in enumerate(views):
        fb.set_pose(rig, fn)
        fl.drive_sit_keys(rig, [sk])
        seat = ff.bench(rig, body) if fn is fl.pose_sit else None
        tiles.append(ap.tile(rig, rz, lab, os.path.join(TILES, "t%d.png" % i), *fr))
        if seat:
            bpy.data.objects.remove(seat)
    pg.stitch([tiles[:4], tiles[4:]], SHEET)
    pg.reset_pose(rig)
    fl.drive_sit_keys(rig, [sk])


def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    body, rig = pg.open_sex("f")
    sk = ff.skirt(body, rig, None, None, ST, "nokeys" not in args, name=NAME)
    pleat_uv(sk)
    print("falda: ruedo %.3f, cintura %.3f, %d tablas" % (ST["hem"], WAIST, ST["pleats"]))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    report(body, rig, sk)
    if "nosheet" not in args:
        sheet(body, rig, sk)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
