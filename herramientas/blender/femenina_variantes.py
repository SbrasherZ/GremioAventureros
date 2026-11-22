"""Variants sheet of the whole female heavy kit (peto, legs, arms, helmet): the base and seeds 1-4,
full body front and three quarters.

    blender --background --factory-startup --python femenina_variantes.py [-- 1 2 3 4]

No new design knobs: each female piece takes, from the existing variant(seed) of its module, only the
keys that apply to it (male heights scaled by femenina_peto.K); everything else stays the female style.
- peto: pp.variant -> neckline (escote) and waist lame count.
- legs: al.variant -> knee (dome, point, keel) and greave (keel, flare, bottom, back, sabaton). The belly
  plate, hip plates and brief have no variant.
- arms: ab.variant -> pauldron (lames, lame height x 38/31, stand, dome, flare, bottom, drop) and vambrace
  (span, flare, point, straps, cuff); the plain couter takes gb.variant's cop size and lame counts only
  (ab.variant's couter is the winged one, against the author's rule).
- helmet: femenina_casco.variant as is.
Needs salida/Armaduras/brazos_f.blend. Out: docs/galeria/personajes/femenina_kit_variantes.png.
"""
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import armadura_brazos as ab  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_casco as fc  # noqa: E402
import femenina_peto as fp  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import gotica_brazos as gb  # noqa: E402
import personajes_galeria as pg  # noqa: E402

K = fp.K
SHEET = os.path.join(pg.GAL, "femenina_kit_variantes.png")
SHEET_FAN = os.path.join(pg.GAL, "femenina_fanservice.png")
TILES = os.path.join(ap.OUT, "_tiles_fem_kit_var")
VIEWS = (("frente", 0), ("tres cuartos", -35))
SEEDS = (1, 2, 3, 5, 12, 29)  # sheet seeds: together they show every archetype (printed at the start)
FAN_SEEDS = (1, 3)          # close-ups: a crop top kit and a plate skirt kit

# Kit archetypes (author 2026-11-22: «no hay variantes con la armadura con más fan service»): the seed
# picks the cut of the whole kit, then the usual knobs vary each piece.
# - completa: the base (full peto, belly plate, hip plates).
# - corto: crop top (fp.crop_style: band height, closed or plunging neckline), plate belt with or
#   without a front plate, hip plates on the belt, brief below, bare midriff.
# - falda: plate skirt (fl.SKIRT: tiers, hem, slit) from the belt under a crop top, or from a full peto.
# Every kit: boots thigh-high or knee-high; pauldrons kit / small / none.
KINDS = ("completa", "corto", "corto", "falda", "falda")
HOMBRERA_SMALL = dict(fb.HOMBRERA, lames=2, lame_h=30, dome=0.018, stand=0.010, reach=(70, 46), front_drop=8)


def archetype(seed):
    r = random.Random(seed * 7919 + 13)
    kind = r.choice(KINDS)
    a = dict(kind=kind, top="completa" if kind == "completa" else "corto",
             band=r.uniform(*fp.CROP_BAND), plunge=r.random() < 0.5, buckle=r.random() < 0.5,
             boots=r.choice(("muslo", "rodilla")), pauldron=r.choice(("kit", "pequena", "ninguna")), skirt=None)
    if kind == "falda":
        a["top"] = r.choice(("corto", "corto", "completa"))
        a["skirt"] = dict(rows=r.choice((2, 3)), drop=r.uniform(*fl.SKIRT_DROP),
                          slit=r.choice(("none", "front", "sides")), lames=r.choice((6, 7, 8)))
    return a


def describe(seed):
    a = archetype(seed)
    s = a["skirt"]
    return "seed %d: %s, top %s%s, boots %s, pauldron %s%s" % (
        seed, a["kind"], a["top"],
        (" band %.3f %s" % (a["band"], "plunge" if a["plunge"] else "closed")) if a["top"] == "corto" else "",
        a["boots"], a["pauldron"],
        (", skirt rows %d drop %.3f slit %s lames %d" % (s["rows"], s["drop"], s["slit"], s["lames"])) if s
        else (", buckle %s" % a["buckle"] if a["top"] == "corto" else ""))


def styles(seed):
    """Female styles for one seed, from the modules' own variant functions (see the docstring)."""
    pv = pp.variant(seed)
    peto = dict(fp.STYLE, escote=pv["escote"], lames=pv["lames"])
    a = archetype(seed)
    if a["top"] == "corto":
        peto = fp.crop_style(peto, a["band"], a["plunge"])
    lv = al.variant(seed)
    ro, gr = lv["rodilleras"], lv["grebas"]
    sa = gr["escarpe"]
    rodillera = dict(fl.RODILLERA, dome=ro["dome"], point=ro["point"], ridge=ro["ridge"])
    greba = dict(fl.GREBA, ridge=gr["ridge"], flare=gr["flare"], back=gr["back"] * K,
                 bottom=(gr["bottom"][0] * K, gr["bottom"][1] * K),
                 escarpe=dict(fl.GREBA["escarpe"], lames=sa["lames"], lame_h=sa["lame_h"] * K, arch=sa["arch"],
                              toe=sa["toe"], nose=sa["nose"]))
    av = ab.variant(seed)
    h = av["hombreras"]
    hombrera = dict(fb.HOMBRERA, lames=h["lames"], lame_h=h["lame_h"] * 38 / 31, stand=h["stand"], dome=h["dome"],
                    flare=h["flare"], bottom=h["bottom"], drop=h["drop"])
    if a["pauldron"] == "pequena":
        hombrera = dict(HOMBRERA_SMALL, bottom=h["bottom"], flare=h["flare"])
    elif a["pauldron"] == "ninguna":
        hombrera = None
    gc_ = gb.variant(seed)["coderas"]
    codera = dict(fb.CODERA, cop=(gc_["cop"][0], 0.0, gc_["cop"][2], gc_["cop"][3] * 0.040 / 0.044),
                  lames_up=gc_["lames_up"], lames_down=gc_["lames_down"])
    b = av["brazales"]
    brazal = dict(fb.BRAZAL, span=b["span"], flare=b["flare"], point=b["point"], straps=b["straps"], cuff=b["cuff"])
    return peto, rodillera, greba, hombrera, codera, brazal, fc.variant(seed)


def helmet_build(*a):
    """ac.build sets ab.GROUPS to ('Head',) for its rivets: put the kit's groups back after it."""
    groups = ab.GROUPS
    try:
        return fc.ac.build(*a)
    finally:
        ab.GROUPS = groups


def build_kit(body, rig, mats, C, seed):
    peto_st, ro, gr, ho, co, br, casco = styles(seed)
    print(describe(seed))
    peto = fp.build(body, rig, peto_st, "%s_v%d" % (fp.NAME, seed), keys=False)
    saved = fl.RODILLERA, fl.GREBA, fb.HOMBRERA, fb.CODERA, fb.BRAZAL
    fl.RODILLERA, fl.GREBA, fb.HOMBRERA, fb.CODERA, fb.BRAZAL = ro, gr, ho, co, br
    try:
        legs = fl.build(body, peto, rig, mats, keys=False, kit=archetype(seed))
        arms = fb.build(body, peto, rig, mats, keys=False)
    finally:
        fl.RODILLERA, fl.GREBA, fb.HOMBRERA, fb.CODERA, fb.BRAZAL = saved
    helmet = helmet_build(body, rig, mats, casco, "%s_v%d" % (fc.NAME, seed), C)
    return dict(peto=peto, casco=helmet, **legs, **arms)


def shots(rig, body, objs, label, tag, views=VIEWS, frame=None):
    """Tiles of objs; views = (label, rz) or (label, rz, pose fn, frame fn(rig) -> (pivot z, ortho))."""
    mods = ab.outlines([body] + objs)
    out = []
    for i, v in enumerate(views):
        lab, rz = v[:2]
        fn = v[2] if len(v) > 2 else pg.pose_arms_down
        fb.set_pose(rig, fn)
        fr = v[3](rig) if len(v) > 3 else fl.FULL
        out.append(ap.tile(rig, rz, "%s, %s" % (label, lab), os.path.join(TILES, "%s%d.png" % (tag, i)), *fr))
    pg.reset_pose(rig)
    ab.drop_outlines(mods)
    return out


def at_hips(dz, ortho):
    """Close-up frame centred dz above the posed Hips head."""
    return lambda rig: ((rig.matrix_world @ rig.pose.bones["Hips"].head).z + dz, ortho)


FAN_TOP = [("frente", 0, pg.pose_arms_down, at_hips(0.17, 0.62)),
           ("tres cuartos", -35, pg.pose_arms_down, at_hips(0.17, 0.62)),
           ("espalda", 180, pg.pose_arms_down, at_hips(0.17, 0.62)),
           ("sentada", -45, fl.pose_sit, at_hips(0.17, 0.75)),
           ("paso", -70, al.pose_walk, at_hips(0.17, 0.75))]
FAN_SKIRT = [("frente", 0, pg.pose_arms_down, at_hips(-0.08, 0.62)),
             ("tres cuartos", -35, pg.pose_arms_down, at_hips(-0.08, 0.62)),
             ("espalda", 180, pg.pose_arms_down, at_hips(-0.08, 0.62)),
             ("sentada", -45, fl.pose_sit, at_hips(-0.02, 0.75)),
             ("paso", -70, al.pose_walk, at_hips(-0.08, 0.75))]
POKE_POSES = [("de pie", pg.pose_arms_down), ("paso", al.pose_walk), ("guardia", fb.pose_guard), ("sentada", fl.pose_sit)]


def poke_kit(rig, body, kit, seed):
    """Vertices inside the body (without the arms) and between the new pieces, in the four test poses."""
    for lab, fn in POKE_POSES:
        fb.set_pose(rig, fn)
        msg = ["poke seed %d %-8s" % (seed, lab)]
        for k in ("peto", "cinturon", "falda", "faldar"):
            if k in kit:
                msg.append("%s %d" % (k, al.poke_bare(body, kit[k])))
        if "falda" in kit:
            msg.append("falda in pantalon %d" % ab.poke(kit["pantalon"], kit["falda"])[0])
            for k in ("cinturon", "rodilleras"):
                if k in kit:
                    msg.append("falda in %s %d" % (k, ab.poke(kit[k], kit["falda"])[0]))
        if "cinturon" in kit:
            msg.append("cinturon in peto %d" % ab.poke(kit["peto"], kit["cinturon"])[0])
        print(", ".join(msg))
    pg.reset_pose(rig)


def main(args):
    seeds = [int(a) for a in args if a.isdigit()] or list(SEEDS)
    fan = "fan" in args
    for sd in range(1, 21):
        print(describe(sd))
    os.makedirs(TILES, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=fb.ALL_BLEND)
    for o in bpy.data.objects:      # a selected body gets its UVs remapped by world_uv
        o.select_set(False)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_f"], ob["humano_f_rig"], ob[fp.NAME]
    body.hide_render = False
    mats = list(peto.data.materials[:3])
    fl.heel_lift(body, rig)
    fc.ac.HEAD_C = fc.HEAD_C
    C = fc.measure_head(body)
    base = [o for o in ob if o.type == "MESH" and o is not body]
    if not fan:
        base.append(helmet_build(body, rig, mats, fc.CASCO, fc.NAME, C))
        cols = [shots(rig, body, base, "base", "b")]
    for o in base:                  # book 10: hide the base set while drawing a variant
        o.hide_render = True
    rows = []
    for sd in (FAN_SEEDS if fan else seeds):
        kit = build_kit(body, rig, mats, C, sd)
        objs = list(kit.values())
        if fan:
            poke_kit(rig, body, kit, sd)
            kit["casco"].hide_render = True       # close-ups of the body: the helmet only frames the face
            a = archetype(sd)
            rows.append(shots(rig, body, objs, "falda" if a["skirt"] else "top corto", "f%d" % sd,
                              FAN_SKIRT if a["skirt"] else FAN_TOP))
        else:
            cols.append(shots(rig, body, objs, "variante %d (%s)" % (sd, archetype(sd)["kind"]), "v%d" % sd))
        if "save" in args:
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, "kit_f_v%d.blend" % sd))
        for o in objs:
            bpy.data.objects.remove(o)
    if fan:
        pg.stitch(rows, SHEET_FAN)
    else:
        pg.stitch([[c[i] for c in cols] for i in range(len(VIEWS))], SHEET)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
