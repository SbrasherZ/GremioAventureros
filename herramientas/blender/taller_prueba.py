"""Armour workshop bench (TALLER.md 3): measures a built kit in every pose, prints MED lines then FALLA lines.

    blender -b --threads 2 --factory-startup --python taller_prueba.py -- kit=salida/Armaduras/custodia_f.blend [piece ...]
    blender -b --threads 2 --factory-startup --python taller_prueba.py -- pieza=<name|family,...> [sex=f|m] [sin_tile] [px=360]
            [sex=f|m] [poses=abajo,paso,sentada,guardia,b100] [tile=sentada:-40[:bust],...] [px=420] [sin_tile]
            [partes=custodia_sanador] [familia=placas|cuero] [lista]

kit     a saved .blend with the rig, the VRoid body and the pieces skinned (part tags in the `parte` attribute).
poses   pose[:bust]; `b100` = abajo and guardia at bust 100 (the man: `pesada`). Default: the line above.
tile    one Workbench tile per entry (material colour, px square) -> salida/taller/<kit>_<pose>_<az>.png
partes  module whose PART_NAMES names the `parte` ids.
Exit code 1 when any FALLA line is printed (thresholds: taller/medidas.py LIMITES).
"""
import importlib
import math
import os
import re
import sys
import time

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import cuero_ligero as cl  # noqa: E402
import personajes_galeria as pg  # noqa: E402
from taller import contexto, medidas as me  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DEFAULT_POSES = "abajo,paso,sentada,guardia,b100"
BUST_POSES = ("abajo", "guardia")                       # what `b100` adds
REF = ("abajo", 0)                                      # rest state of the shape tests
TILE_MARGIN = 1.08                                      # tile field over the body height
OUT = os.path.join(DIR, "salida", "taller")


def targets(spec, sex="f"):
    out = []
    for t in spec.split(","):
        if t == "b100":
            out += [(p, 100) for p in BUST_POSES]
            out += [(p, 70) for p in BUST_POSES] if sex == "m" else []      # the man: 100 muscular, 70 fat (contexto.EXTREMOS_M)
        else:
            pose, _, b = t.partition(":")
            out.append((pose, int(b or 0)))
    return list(dict.fromkeys(out))


def fmt(r):
    f = lambda k, n=1: "%.*f" % (n, r[k]) if r.get(k) is not None else "-"    # noqa: E731
    s = "PEN %s/%.1f (c%s b%s h%s; %s) PEN_LIBRE %s/%.1f" % (r["PEN_N"], r["PEN_MM"], r["PEN_C"], r["PEN_B"], r["PEN_H"],
                                                            r["PEN_PARTE"], r["PEN_LIBRE_N"], r["PEN_LIBRE_MM"])
    s += " GAP %s/%s/%s/%s (%s)" % (f("GAP_MAX_MM"), f("GAP_MED_MM"), f("GAP_P90_MM"), f("GAP_MIN_MM"), r.get("GAP_PARTE", "-"))
    if "PIEL_N" in r:
        s += " PIEL %s/%s" % (r["PIEL_N"], r["PIEL_HUECOS"])
    if "COPAS" in r:
        s += " COPAS %s/%s" % (r["COPAS"], r["COPAS_DE"])
    if "CANA_HUECO_MM" in r:
        s += " CANA %.1f/%.1f" % (r["CANA_HUECO_MM"], r.get("CANA_MIN_MM", 0.0))
    s += " CERCA %s/%s" % (r.get("CERCA_N"), f("CERCA_MM"))
    if "ESTIRA_P90" in r:
        s += " ESTIRA %s/%s" % (f("ESTIRA_P90"), f("ESTIRA_P95"))
    forma = {k: v for k, v in r.items() if "@" in k}
    return s + "".join(" %s=%.2f" % (k, v) for k, v in sorted(forma.items()))


def tile(ctx, path, px, az, box=None):
    """Workbench render of the whole character in the current pose, material colour, px square. box = (centre, size m): a close crop."""
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sh = sc.display.shading
    sh.light, sh.color_type = "STUDIO", "MATERIAL"
    # the kit's materials already carry their viewport colour (diffuse_color): that is the "material colour"
    sc.view_settings.view_transform = "Standard"
    sc.render.film_transparent = False
    sc.world = sc.world or bpy.data.worlds.new("taller")
    sc.world.color = (0.8, 0.8, 0.8)
    sc.render.resolution_x = sc.render.resolution_y = px
    sc.render.resolution_percentage = 100
    keep = {ctx.body, *ctx.pieces}
    for o in bpy.data.objects:
        o.hide_render = o.type == "MESH" and o not in keep
    cam = bpy.data.objects.new("taller_cam", bpy.data.cameras.new("taller_cam"))
    cam.data.type, cam.data.clip_end = "ORTHO", 100
    sc.collection.objects.link(cam)
    sc.camera = cam
    bco = me.snap(ctx.body)[0]
    lo, hi = bco.min(axis=0), bco.max(axis=0)
    a = math.radians(az)
    d = Vector((math.sin(a), -math.cos(a), 0))
    cam.location = Vector(box[0] if box else (lo + hi) / 2) + d * 10
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = float(box[1]) if box else float(max(hi - lo)) * TILE_MARGIN
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


PIEZA_TILES = (("abajo", 0, 0, "frente"), ("abajo", 140, 0, "atras"), ("paso", 1, 0, "paso"), ("sentada", 1, 0, "sentada"),
               ("guardia", -40, 0, "guardia"), ("abajo", 0, 100, "b100"))     # pose, azimuth (1 / -1: from the piece's side), bust, label
CROP_MIN, CROP_PAD = 0.30, 1.9           # m: smallest crop of a close tile, and its margin over the piece


def piezas(opts, flags):
    """Pieza mode: `pieza=<name|family>` builds each piece alone (on its fixture host), measures it in every pose, renders its tiles."""
    from taller import comunes, cuero, placas, tela
    sex = opts.get("sex", "f")
    registry = {**comunes.PIEZAS, **tela.PIEZAS, **placas.PIEZAS, **cuero.PIEZAS}                 # one registry: the pieces of every module
    families = {**comunes.FAMILIAS, **tela.FAMILIAS, **placas.FAMILIAS, **cuero.FAMILIAS}
    wanted = [n for w in opts["pieza"].split(",") for n in families.get(w, (w,))]
    if sex == "m":
        for n in [n for n in wanted if n in cuero.SOLO_MUJER]:
            print("SALTADA %s sexo=m: solo mujer" % n)
        wanted = [n for n in wanted if n not in cuero.SOLO_MUJER]
    ctx = contexto.Ctx(sex)
    names = dict(enumerate(comunes.PARTES))
    todo0 = targets(opts.get("poses", DEFAULT_POSES), sex)
    bad, t0 = [], time.time()
    os.makedirs(os.path.join(OUT, "tiles"), exist_ok=True)
    for name in wanted:
        t1 = time.time()
        # the last tile leaves bust 100 / `pesada` and a pose: the next piece's Sentada key was made on that body (2026-12-07)
        ctx.pieces = []
        ctx.set_pose("abajo", 0)
        pg.reset_pose(ctx.rig)
        pzs = registry[name](ctx)
        obs = [comunes.armar(pz, ctx) for pz in pzs]
        ctx.pieces = obs
        todas = [me.Pieza(o, pz.fam) for o, pz in zip(obs, pzs)]
        for p, pz in zip(todas, pzs):
            for k, (L, poses) in pz.meas.items():
                p.meas[k] = L
                if poses:
                    p.meas_poses[k] = poses
        sel = todas[-1:]
        for p in sel:
            for k in me.llaves(p, ctx.body):
                bad.append((p.name, "reposo", 0, "LLAVES:" + k, 1.0, 0.0))
        todo = todo0 + [(q, 35) for q in BUST_POSES if any("b35" in (poses or ()) for z in pzs for _, poses in z.meas.values())]   # the metal rule of bust 35 (SKILL 20.10)
        print("PIEZA %s sexo=%s objetos=%s vertices=%d build %.0f s" % (name, sex, [o.name for o in obs], len(obs[-1].data.vertices), time.time() - t1))
        faces, ref, states = me.body_faces(ctx.body), None, {}
        for pose, b in dict.fromkeys([REF] + todo):
            t = time.time()
            ctx.set_pose(pose, b)
            st = me.Estado(ctx, todas, faces)
            if b == 0:
                states[pose] = st
            if (pose, b) == REF:
                ref = st
            if (pose, b) not in todo:
                continue
            if b and pose not in states:
                ctx.set_pose(pose, 0)
                states[pose] = me.Estado(ctx, todas, faces)
                ctx.set_pose(pose, b)
            res = me.medir(ctx, sel, st, states.get(pose) if b else None, ref, names)
            for p in sel:
                if "COPAS" in p.meas:                   # leather cups: skin of the cups with no leather over it (cuero_ligero.bare_cup), 0 on every bust bar
                    res[p.name]["COPAS"], res[p.name]["COPAS_DE"] = cl.bare_cup(ctx.body, ctx.skin, p.ob, ctx.C)
            for p in sel:
                print("MED comunes %s %s %s b%d %s" % (p.name, sex, pose, b, fmt(res[p.name])))
                bad += [(p.name, pose, b) + f for f in me.fallas(p, res[p.name], pose, b)]
            print("TIEMPO pose %s b%d %.0f s" % (pose, b, time.time() - t))
        if "sin_tile" not in flags:
            x = np.mean(me.snap(obs[-1])[0], axis=0)
            for k, (pose, az, b, label) in enumerate(PIEZA_TILES):
                ctx.set_pose(pose, b)
                co = me.snap(obs[-1])[0]
                box = ((co.max(axis=0) + co.min(axis=0)) / 2, max(CROP_MIN, float((co.max(axis=0) - co.min(axis=0)).max()) * CROP_PAD))
                a = az if abs(az) > 1 else (90.0 if x[0] > 0 else -90.0) * az
                path = os.path.join(OUT, "tiles", "%s_%s_%d_%s.png" % (name, sex, k, label))
                tile(ctx, path, int(opts.get("px", 360)), a, box)
        print("TIEMPO pieza %s %.0f s" % (name, time.time() - t1))
        for o in obs:
            bpy.data.objects.remove(o)
    for n, pose, b, rule, v, L in bad:
        print("FALLA %s %s b%d %s %.2f %s %.2f" % (n, pose, b, rule, v, "<" if rule.split("@")[0] in me.MINIMOS else ">", L))
    print("TIEMPO total %.0f s" % (time.time() - t0))
    print("TALLER comunes %s: %s" % (sex, "FALLA (%d)" % len(bad) if bad else "PASA"))
    return 1 if bad else 0


def main():
    t0 = time.time()
    opts = dict(a.split("=", 1) for a in ARGS if "=" in a)
    flags = {a for a in ARGS if "=" not in a}
    if "pieza" in opts:
        return piezas(opts, flags)
    kit = opts.get("kit")
    sex = opts.get("sex") or (re.search(r"_([fm])(_|$)", os.path.splitext(os.path.basename(kit))[0]).group(1) if kit else "f")
    ctx = contexto.Ctx(sex, kit)
    t_ctx = time.time() - t0
    names = {}
    if "partes" in opts:
        names = dict(enumerate(importlib.import_module(opts["partes"]).PART_NAMES))
    todas = [me.Pieza(o, opts.get("familia", "placas")) for o in ctx.pieces]
    for p in todas:                                 # the Knight kit's objects hold tighter limits than the family (medidas.LIMITES_OBJETO)
        for sub, lims in me.LIMITES_OBJETO.items():
            if sub in p.name:
                p.meas.update(lims)
    sel = [p for p in todas if not (flags - {"lista", "sin_tile"}) or any(f in p.name for f in flags - {"lista", "sin_tile"})]
    kitname = os.path.splitext(os.path.basename(kit))[0] if kit else "cuerpo"
    bad = []
    for p in sel:                                   # corrective keys a rigid piece needs (no pose shows them missing)
        for k in me.llaves(p, ctx.body):
            bad.append((p.name, "reposo", 0, "LLAVES:" + k, 1.0, 0.0))
    print("TALLER %s sexo=%s piezas=%s cache=%s" % (kitname, sex, [p.name for p in sel], "si" if ctx.cache_hit else "no"))
    if "lista" in flags:
        for p in sel:
            print("PIEZA %s %s %d vertices, %d islas, partes %s" % (p.name, p.fam, p.n, p.isl.max() + 1,
                  [(n, int(m.sum())) for _, n, m in p.parts(names)]))
        return 0
    todo = targets(opts.get("poses", DEFAULT_POSES), sex)
    states, rows = {}, []

    def state(pose, b):
        ctx.set_pose(pose, b)
        return me.Estado(ctx, todas, ctx_faces)
    ctx_faces = me.body_faces(ctx.body)
    ref = None
    for pose, b in dict.fromkeys([REF] + todo):
        t = time.time()
        st = state(pose, b)
        if b == 0:
            states[pose] = st
        if (pose, b) == REF:
            ref = st
        if (pose, b) not in todo:
            continue
        if b and pose not in states:                # the same pose at bust 0 is the reference of ESTIRA
            states[pose] = state(pose, 0)
        res = me.medir(ctx, sel, st, states.get(pose) if b else None, ref, names)
        for p in sel:
            if "COPAS" in p.meas:
                res[p.name]["COPAS"], res[p.name]["COPAS_DE"] = cl.bare_cup(ctx.body, ctx.skin, p.ob, ctx.C)
        for p in sel:
            print("MED %s %s %s %s b%d %s" % (kitname, p.name, sex, pose, b, fmt(res[p.name])))
            bad += [(p.name, pose, b) + f for f in me.fallas(p, res[p.name], pose, b)]
        sys.stdout.flush()
        print("TIEMPO pose %s b%d %.0f s" % (pose, b, time.time() - t))
    t_med = time.time() - t0 - t_ctx
    t1 = time.time()
    if "sin_tile" not in flags:
        os.makedirs(OUT, exist_ok=True)
        for spec in opts.get("tile", "sentada:-40").split(","):
            pose, az, b = (spec.split(":") + ["0", "0"])[:3]
            ctx.set_pose(pose, int(b))
            path = os.path.join(OUT, "%s_%s_%s.png" % (kitname, pose, az))
            tile(ctx, path, int(opts.get("px", 420)), float(az))
            print("TILE", path)
    print("TIEMPO ctx %.0f s, medir %.0f s, tile %.0f s, total %.0f s" % (t_ctx, t_med, time.time() - t1, time.time() - t0))
    for n, pose, b, rule, v, L in bad:
        print("FALLA %s %s b%d %s %.2f %s %.2f" % (n, pose, b, rule, v, "<" if rule.split("@")[0] in me.MINIMOS else ">", L))
    print("TALLER %s: %s" % (kitname, "FALLA (%d)" % len(bad) if bad else "PASA"))
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
