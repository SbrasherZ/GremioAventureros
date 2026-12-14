"""Rare light leather set "de la Zarza", MAN (cuero_zarza_m.py):
reuses cuero_halcon_m's male fit and cuero_juegos.PALETTE["zarza"] (charcoal leather, crimson trim/cloth, silver metal):
dark brigandine jerkin (alto or V neck) over crimson shirt/sleeves, optional asymmetrical thorn mantle/capelet (zarza_teeth),
thorn-cut 3/4-lame pauldrons (right, pair or none), silver rivets and fillets; long bracer/gloves with thorn plates;
dark trousers with silver-studded belt, split thorn tail / thorn hip flaps / thorn thigh pad; thorn-cuffed or strapped boots.
Same materials and 2K maps as hers (cuero_zarza_*: Unity's ArmourImport already has their rows).

    blender -b --factory-startup --threads 2 --python cuero_zarza_m.py -- [rapido] [sin_hojas] [sin_exportar]
    python cuero_zarza_m.py hojas
"""
import math
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import cuero_halcon_m as hm  # noqa: E402

OUT = hm.OUT
TILES = os.path.join(OUT, "_tiles_cuero_zarza_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "cuero_zarza_m")
KIT = os.path.join(OUT, "cuero_zarza_m.blend")
RARITY, SETNAME = "Raro", "de la Zarza"
SSET = "zarza"

# Thorn-school pauldrons ("pico" teeth instead of feathers)
PAULDRON = dict(r=0.042, drop=0.032, lens=(0.180, 0.140, 0.100, 0.055), zig=(7, 0.032, "pico"), ease=0.012, step=0.005, rachis=False, studs=3)
PAULDRON_PAIR = dict(PAULDRON, lens=(0.155, 0.110, 0.065), zig=(6, 0.028, "pico"))
BOOT_MATS = (0, 1)  # charcoal leather shaft, crimson trim (distinct from Halcon's brown/honey)
EASE_GLOVE_M = 0.0076
ARMS_TRIS_M = 12000
KAMA_TRIS_M = 24000

CHESTS = {
    "alto_capa": dict(neck="alto", pauldron="dos", cape=True, gold="remaches"),
    "v_capa":    dict(neck="v",    pauldron="der", cape=True, gold="remaches"),
    "alto_dos":  dict(neck="alto", pauldron="dos", cape=False, gold="remaches"),
    "v_rem":     dict(neck="v",    pauldron=None,  cape=False, gold="remaches"),
}
ARMS = ("asim", "par")
LEGS = ("kama_pico", "kama_partido", "kama_asim", "kama_corto")
FEET = ("espina", "correas")
LOOKS = (
    ("alto_capa", "asim", "kama_pico",    "espina"),  # s0
    ("v_capa",    "par",  "kama_partido", "correas"), # s1
    ("alto_dos",  "asim", "kama_asim",    "correas"), # s2
    ("alto_capa", "par",  "kama_corto",   "espina"),  # s3
    ("v_rem",     "asim", "kama_pico",    "espina"),  # s4
    ("alto_dos",  "par",  "kama_partido", "espina"),  # s5
    ("v_capa",    "par",  "kama_asim",    "correas"), # s6
    ("v_rem",     "asim", "kama_corto",   "correas"), # s7
)
LABELS_ES = dict(
    alto_capa="cuello alto, capa + 2 hombreras", v_capa="en V, capa + hombrera",
    alto_dos="cuello alto, 2 hombreras", v_rem="en V, remaches",
    asim="brazal + guante", par="2 guantes",
    kama_pico="kama largo en punta", kama_partido="kama partido en dos colas",
    kama_asim="kama asimetrico largo", kama_corto="kama faldones largos",
    espina="bota de espinas", correas="bota de correas",
)


def look(k):
    c, a, l_, f = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), chest=c, arms=a, legs=l_, feet=f)


def label_es(c):
    return "s%d: %s / %s / %s / %s" % (c["k"], LABELS_ES[c["chest"]], LABELS_ES[c["arms"]], LABELS_ES[c["legs"]], LABELS_ES[c["feet"]])


def cut_flap_thorns(C, S):
    import cuero_juegos as cj

    def d(P, w):
        M = C.M
        a, h = np.abs(P[:, 0]), P[:, 2] - M["crotch"]
        t = np.arctan2(a, -P[:, 1] - M["hipf"])
        u = (t - S["t"]) / S["half"]
        n, amp = S["zig"]
        bot = S["bot"] + S["round"] * u * u + amp * (1 - cj.tooth((u + 1) / 2 * n, "pico"))
        dd = np.minimum((1 - np.abs(u)) * S["half"] * 0.13, S["top"] - h)
        dd = np.minimum(dd, a - 0.075)
        dd = np.minimum(dd, h - bot)
        return np.minimum(dd, (0.5 - w("arm")) * 0.06)
    return d


def cut_cape_thorns(C):
    import cuero_juegos as cj
    import cuero_ligero as cl

    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        ang = np.arctan2(P[:, 0], -C.M["hipf"] - P[:, 1])
        x = np.abs(ang) / math.pi
        drop = 0.17 + 0.16 * np.exp(-((x - 1.0) / 0.40) ** 2) + 0.024 * (1 - cj.tooth((x - 1.0) * 6 + 0.5, "pico"))
        lo = 1.38 - drop / nH
        dd = np.minimum((h - lo) * nH, (1.47 - h) * nH)
        return cl.no_limbs(np.minimum(dd, 0.17 - a), w, 0.04)
    return d


def chest(ctx, cfg, keys):
    import cuero_juegos as cj
    import banador_f as bf
    C, skin, body, rig = ctx.C, ctx.skin, ctx.body, ctx.rig
    NP = bf.vnormals(skin.P0, skin.T)
    nH = C.M["nipH"]
    belt_top = cj.BELT_H + cj.BELT_W / 2
    bot = (belt_top + hm.JERKIN_OVER_BELT) / nH
    v = hm.NECKS[cfg["neck"]]
    shirt = cj.shirt_layer(C, skin, NP, dict(bot=hm.SHIRT_LOW, front=hm.SHIRT_LOW, collar=hm.SHIRT_COLLAR), 0.0035)
    sleeves = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=hm.SLEEVES, arm=cj.SLEEVE_ARM)), 0.0046, NP, trim=0, mats=(5, 5),
                       extra=cj.sleeve_creases(C, hm.SLEEVES))
    studs = ()
    if cfg["gold"] == "remaches":
        studs = tuple((u, x) for x in hm.STUD_ROWS for u in np.linspace(bot + 0.10, v[0] - 0.08, hm.STUD_N))
    spec = dict(name="x", cut=("vest", dict(v=v, nape=hm.NAPE, bot=bot, arm=hm.JERKIN_ARM)), seams=dict(princess=True, side=True),
                side_panel=True, ease=hm.JERKIN_EASE, trim=0, studs=studs, front_straps=())
    cors, decos = cj.corset(C, skin, NP, spec)
    cj.keep_mat(cors[0], lambda c, d: np.zeros(len(c), bool), 0)
    decos.append(cj.edging(cors[0], 0.0055, 1))
    D = decos[0]
    top = v[0] - 0.04
    for a, u0, u1 in ((0.0, bot + 0.03, top), (math.pi, bot + 0.03, 1.40)):
        D.strap(cj.trace(D, C, [(a, u) for u in np.linspace(u0, u1, 60)]), False, 0.0034, 2, t=0.0024)
    if cfg["gold"] == "alas":
        cj.filigree(D, C)
    Ls, Ds = [], []
    if cfg["cape"]:
        cape = cj.layer(skin, C, cut_cape_thorns(C), 0.011, NP, mats=(0, 1), sharp=True)
        Ls.append(cape)
        Dc = cj.Deco(cape)
        for run, _ in Dc.ring(np.array([0.0, -C.M["hipf"], C.M["crotch"] + 0.45]), (0, 0, 1), -0.35, 0.35, 5):
            Dc.stud(run[0], 0.0040, 0.0025, 2)
            Dc.stud(run[-1], 0.0040, 0.0025, 2)
        Ds.append(Dc)
    sides = {"der": (-1,), "dos": (1, -1)}.get(cfg["pauldron"], ())
    for s in sides:
        S = dict(PAULDRON if len(sides) == 1 else PAULDRON_PAIR, side=s, ease=0.016 if cfg["cape"] else 0.014,
                 stud=lambda D, run: [D.stud(i, 0.0038, 0.0025, 2) for i in run])
        a, b = cj.shoulder(C, skin, NP, S)
        Ls += a
        Ds += b
    return cj.piece("cuero_pecho_m", SSET, body, rig, skin, cors + [shirt, sleeves] + Ls, decos + Ds, keys)


def arms(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    if kind == "asim":
        br = cj.layer(skin, C, cj.cut_arm(C, dict(side=-1, s0=hm.BRACER_TOP, zig=(6, 0.028, "pico"))), hm.BRACER_EASE, NP, sharp=True)
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=1, s0=0.54, zig=(6, 0.020, "pico"))), EASE_GLOVE_M, NP, mats=(3, 1), sharp=True)
        pls = [cj.layer(skin, C, cj.cut_arm(C, S), cj.EASE_PLATE + 0.004 * k, NP, mats=(3 if k == 0 else 0, 1), sharp=True)
               for k, S in enumerate((dict(side=-1, s0=0.06, s1=0.86, zig=(6, 0.026, "pico")), dict(side=-1, s0=0.06, s1=0.52, zig=(6, 0.026, "pico"))))]
        D = cl.Deco(pls[0])
        c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.70, -1)
        cl.belt(D, c, ax, 0.014, 3, 2, buckle_at=0.75, size=(0.018, 0.02), n=40, reach=0.08)
        Dg = cl.Deco(gl)
        c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.80, 1)
        cl.belt(Dg, c, ax, 0.012, 0, 2, buckle_at=0.25, size=(0.016, 0.018), n=40, reach=0.08)
        cj.knuckles(Dg, C, 1)
        Db = cl.Deco(br)
        cj.knuckles(Db, C, -1)
        layers, decos = [br, gl] + pls, [D, Dg, Db]
    else:
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.54, zig=(6, 0.020, "pico"))), EASE_GLOVE_M, NP, mats=(3, 1), sharp=True)
        pl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.02, s1=0.78, zig=(6, 0.028, "pico"))), cj.EASE_PLATE, NP, mats=(0, 1), sharp=True)
        D, Dg = cl.Deco(pl), cl.Deco(gl)
        for s in (1, -1):
            c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.42, s)
            cl.belt(D, c, ax, 0.014, 3, 2, buckle_at=0.75 if s < 0 else 0.25, size=(0.018, 0.02), n=40, reach=0.08)
            cj.knuckles(Dg, C, s)
        layers, decos = [gl, pl], [D, Dg]
    return cj.piece("cuero_guantes_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def legs(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    from taller import comunes
    C, skin, M = ctx.C, ctx.skin, ctx.C.M
    NP = bf.vnormals(skin.P0, skin.T)
    up, _ = comunes.leg_z(ctx)
    cz, yc = M["crotch"], -M["hipf"]
    crease = lambda G: (hm.HIP_ROOM * bf.smoothstep(cz - 0.05, cz, G[:, 2]) * (1 - bf.smoothstep(cz + 0.055, cz + 0.075, G[:, 2]))  # noqa: E731
                        * bf.smoothstep(0.0, 0.04, yc - G[:, 1])
                        - hm.WAIST_TUCK * bf.smoothstep(cz + 0.095, cz + 0.105, G[:, 2]))
    tr = cj.layer(skin, C, cl.cut_shorts(C, hm.TROUSERS), hm.EASE_TROUSERS, NP, torso=True, seams=(), trim=0, mats=(4, 4), extra=crease)
    layers, decos = [tr], []
    D = cl.Deco(tr)
    c = np.array([0.0, -M["hipf"], M["crotch"] + cj.BELT_H])
    runs = D.ring(c, (0, 0, 1), n=96)
    for run, closed in runs:
        D.strap(run, closed, cj.BELT_W, 0, t=cj.BELT_T)
    run = max(runs, key=lambda r: len(r[0]))[0]
    n = len(run) - 1
    D.buckle(run[n // 2], 0.038, cj.BELT_W + 0.004, 2, z=cj.BELT_T - 0.0006)
    for sh in np.linspace(0.06, 0.94, 23):
        if abs(sh - 0.5) > 0.05:
            D.stud(run[int(sh * n)], 0.0034, 0.0022, 2, (0, 0, cj.BELT_T))
    if kind != "faldones":
        cj.pouch(D, run[int(0.71 * n)], 0.060, 0.070, 0.030, 3, 0, 2)
    decos.append(D)
    if kind in ("kama_asim", "kama_corto"):
        pad = cj.layer(skin, C, cj.cut_legband(C, dict(side=-1, z0=float(up(hm.PAD[0])), z1=float(up(hm.PAD[1])), zig0=(6, 0.024, "pico"))),
                       hm.EASE_TROUSERS + 0.0045, NP, mats=(0, 1), sharp=True)
        layers.append(pad)
        Dp = cl.Deco(pad)
        p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.55, -1)
        cl.belt(Dp, p, ax, 0.016, 3, 2, buckle_at=0.30, size=(0.020, 0.022), n=56, reach=0.14)
        decos.append(Dp)
    top = M["crotch"] + cj.BELT_H - cj.BELT_W * 0.3
    bottom = 0.18 + ctx.dz
    hm_ = cj.hang_map(C, skin, top, bottom, tr)
    low = cj.BELT_W * 0.2 + 0.003
    if kind == "kama_pico":
        # Long Assassin's Creed open-front kama: sweeps from hip sides down to a sharp swallow-point at the back calf
        a0, a1 = 0.55, 2 * math.pi - 0.55
        hemf = lambda t, a0=a0, a1=a1: (0.24 + 0.34 * (1 - np.sin(0.5 * math.pi * (t - a0) / (a1 - a0))) ** 1.4  # noqa: E731
                                        + 0.05 * (1 - cj.tooth((t - a0) / (a1 - a0) * 6, "pico")))
        decos.append(cj.sheet(C, skin, tr, hm_, dict(bottom=bottom, span=lambda v, a0=a0, a1=a1: (a0, a1), top=top - low, drop0=low, hem=hemf,
                                                     nu=49, nv=28, ease=(0.004, 0.014), flare=0.26,
                                                     folds=(9.0, 0.022), mats=(0, 1), band=(1, 1), rachis=0, hold=0.018)))
    elif kind == "kama_partido":
        # Split twin-tail Assassin's Creed kama: two long halves open front and back-centre down to the calf
        for s_a0, s_a1 in ((0.50, math.pi - 0.08), (math.pi + 0.08, 2 * math.pi - 0.50)):
            hemf = lambda t, a0=s_a0, a1=s_a1: (0.26 + 0.26 * (1 - np.sin(math.pi * (t - a0) / (a1 - a0))) ** 1.2  # noqa: E731
                                                + 0.045 * (1 - cj.tooth((t - a0) / (a1 - a0) * 3, "pico")))
            decos.append(cj.sheet(C, skin, tr, hm_, dict(bottom=bottom, span=lambda v, a0=s_a0, a1=s_a1: (a0, a1), top=top - low, drop0=low, hem=hemf,
                                                         nu=25, nv=28, ease=(0.004, 0.014), flare=0.24,
                                                         folds=(7.0, 0.020), mats=(5, 1), band=(1, 1), rachis=0, hold=0.018)))
    elif kind == "kama_asim":
        # Asymmetrical diagonal Assassin's Creed kama: long down the left leg & back (0.24 m), swept high on the right hip
        a0, a1 = 0.45, 2 * math.pi - 0.85
        hemf = lambda t, a0=a0, a1=a1: (0.24 + 0.42 * np.clip((t - math.pi) / (a1 - math.pi), 0, 1) ** 1.3  # noqa: E731
                                        + 0.045 * (1 - cj.tooth((t - a0) / (a1 - a0) * 5, "pico")))
        decos.append(cj.sheet(C, skin, tr, hm_, dict(bottom=bottom, span=lambda v, a0=a0, a1=a1: (a0, a1), top=top - low, drop0=low, hem=hemf,
                                                     nu=41, nv=28, ease=(0.004, 0.014), flare=0.26,
                                                     folds=(8.0, 0.020), mats=(0, 1), band=(1, 1), rachis=0, hold=0.018)))
    else:
        # Long side-flaps kama below the knee (each hip side)
        for s_a0, s_a1 in ((0.65, 2.35), (2 * math.pi - 2.35, 2 * math.pi - 0.65)):
            hemf = lambda t, a0=s_a0, a1=s_a1: (0.38 + 0.14 * (1 - np.sin(math.pi * (t - a0) / (a1 - a0))) ** 1.3  # noqa: E731
                                                + 0.045 * (1 - cj.tooth((t - a0) / (a1 - a0) * 3, "pico")))
            decos.append(cj.sheet(C, skin, tr, hm_, dict(bottom=bottom, span=lambda v, a0=s_a0, a1=s_a1: (a0, a1), top=top - low, drop0=low, hem=hemf,
                                                         nu=25, nv=24, ease=(0.004, 0.014), flare=0.22,
                                                         folds=(6.0, 0.018), mats=(5, 1), band=(1, 1), rachis=0, hold=0.018)))
    return cj.piece("cuero_piernas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def feet(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    from taller import comunes
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))  # noqa: E731
    if kind == "espina":
        Lb, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(hm.BOOT_TOP)), straps=((u(0.13), 0.016),), cuff=0, mats=BOOT_MATS, ease=hm.EASE_BOOT))
        cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=u(hm.CUFF[0]), z1=u(hm.CUFF[1]), zig0=(6, 0.036, "pico"))), hm.EASE_BOOT + 0.0045, NP, mats=(3, 1), sharp=True)
        Dc = cl.Deco(cuff)
        for side in (1, -1):
            p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.40, side)
            for run, _ in Dc.ring(p, ax, -0.05, 0.05, 3, reach=0.14):
                cj.spikes(Dc, run[1:2], 2, 0.005, 0.017)
        layers, decos = Lb + [cuff], Db + [Dc]
    else:
        S = hm.STRAPPED
        layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(S["top"]), tab=S["tab"]), straps=tuple((u(z), 0.018) for z in S["straps"]),
                                                  cuff=S["cuff"], mats=BOOT_MATS, ease=hm.EASE_BOOT))
        decos = Db
    # Keep the heel block charcoal leather (mat 0) and low-profile so it never pokes below the sole as a flat red plate
    for D in decos:
        heel_v = {vi for vi, (anc, _, _, _) in enumerate(D.v) if D.G0[D.tri[anc][0], 2] < 0.02}
        for vi in heel_v:
            anc, x, y, z = D.v[vi]
            D.v[vi] = (anc, x, y, z * 0.35)
        D.f = [(vs, 0 if vs[0] in heel_v else mat, ref, sm) for vs, mat, ref, sm in D.f]
    return cj.piece("cuero_botas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def build(ctx, slot, kind, keys, light=True):
    import cuero_juegos as cj
    import cuero_ligero as cl
    fn = dict(chest=lambda: chest(ctx, CHESTS[kind], keys), arms=lambda: arms(ctx, kind, keys),
              legs=lambda: legs(ctx, kind, keys), feet=lambda: feet(ctx, kind, keys))[slot]
    ob = fn()
    ob.name = ob.data.name = "%s_%s" % (ob.name, kind)
    if light:
        b = hm.TRIS["chest2"] if slot == "chest" and CHESTS[kind]["pauldron"] == "dos" else ARMS_TRIS_M if slot == "arms" else KAMA_TRIS_M if slot == "legs" else hm.TRIS[slot]
        hm.lighten(ctx, ob, b, cover=slot == "feet" or slot == "chest")
    hm.settle(ob, hm.null_key(ctx.body))
    ob["rareza"], ob["juego"], ob["material"], ob["peso"], ob["variantes"] = RARITY, SETNAME, "Cuero", "Ligera", len(LOOKS)
    ob.data.calc_loop_triangles()
    print("FINAL %s: %d triangulos, %d vertices" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices)))
    sys.stdout.flush()
    return ob


def wear(ctx, obs, c):
    on = [obs["pecho_" + c["chest"]], obs["guantes_" + c["arms"]], obs["piernas_" + c["legs"]], obs["botas_" + c["feet"]]]
    for o in obs.values():
        o.hide_render = o not in on
    ctx.pieces = on
    return on


def export_all():
    import bpy
    import armadura_pesada as ap
    import gotica_casco as gc
    import luchador_grulla as gr
    for k in range(len(LOOKS)):
        c = look(k)
        for slot, name in (("chest", "pecho"), ("arms", "guantes"), ("legs", "piernas"), ("feet", "botas")):
            bpy.ops.wm.open_mainfile(filepath=KIT)
            ob = bpy.data.objects["cuero_%s_m_%s" % (name, c[slot])]
            outname = "cuero_%s_zarza_s%d_m" % (name, k)
            rig = ob.find_armature()
            for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
                bpy.data.objects.remove(o)
            me = ob.data
            ob.name = me.name = outname
            used = {q.material_index for q in me.polygons}
            for i in reversed(range(len(me.materials))):
                if i not in used:
                    me.materials.pop(index=i)
            if me.shape_keys:
                me.vertices.foreach_set("co", [co for kb in me.shape_keys.reference_key.data for co in kb.co])
                for kb in me.shape_keys.key_blocks:
                    kb.value = 0.0
            me.update()
            fbx = os.path.join(OUT, outname + ".fbx")
            gc.export(rig, [ob], fbx)
            ap.verify(fbx, [outname])
            shutil.copyfile(fbx, os.path.join(gr.GAME, outname + ".fbx"))


def main(args):
    import bpy
    import custodia_sanador_m as cm
    from taller import contexto, entrega, tela
    os.makedirs(TILES, exist_ok=True)
    if "solo_exportar" in args:
        return export_all()
    ctx = contexto.Ctx("m")
    entrega.luz()
    quick = "rapido" in args
    nk = hm.null_key(ctx.body)
    keys = False if quick else tela.llaves(ctx) + ([nk] if nk else [])
    obs = {}
    want = [look(0)] if quick else [look(k) for k in range(len(LOOKS))]
    for slot, name in (("chest", "pecho"), ("arms", "guantes"), ("legs", "piernas"), ("feet", "botas")):
        for kind in dict.fromkeys(c[slot] for c in want):
            obs["%s_%s" % (name, kind)] = build(ctx, slot, kind, keys, light=not quick)
    ctx.pieces = list(obs.values())
    if not quick:
        bpy.ops.wm.save_as_mainfile(filepath=KIT, copy=True)
        print("GUARDADO", KIT)
    if "sin_hojas" not in args:
        wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
        ctx.body.hide_render = False
        wear(ctx, obs, look(0))
        for nm, pose, rz, pv, oz, b in hm.MAIN_VIEWS:
            if quick and nm not in ("frente", "34", "espalda", "p_guardia", "p_sentada", "b100_34"):
                continue
            entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, hm.SHEET_PX, pose=pose, b=b, altura=hm.HEIGHT)
        for nm, pose, rz, pv, oz in () if quick else hm.DETAIL_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, hm.DETAIL_PX, pose=pose, altura=hm.HEIGHT)
        for k in range(0 if quick else len(LOOKS)):
            wear(ctx, obs, look(k))
            for nm, rz in hm.PAIR_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, "s%d_%s.png" % (k, nm)), rz, 0.56, 1.22, hm.PAIR_PX, altura=hm.HEIGHT)
        for h in wig or ():
            h.hide_render = True
        ctx.set_pose("abajo", 0)
    if not quick and "sin_exportar" not in args:
        export_all()


def hojas_pillow():
    from taller import entrega
    os.makedirs(SHEET_DIR, exist_ok=True)
    t = lambda n: os.path.join(TILES, n + ".png")  # noqa: E731
    v = [x[0] for x in hm.MAIN_VIEWS]
    H = hm.SHEET_PX * 1650 // 1000
    entrega.tablero([[t(x) for x in v[:5]]], os.path.join(SHEET_DIR, "hoja.jpg"), hm.SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[5:10]]], os.path.join(SHEET_DIR, "poses.jpg"), hm.SHEET_PX, H)
    d = [x[0] for x in hm.DETAIL_VIEWS]
    entrega.tablero([[t(x) for x in d[:3]], [t(x) for x in d[3:]]], os.path.join(SHEET_DIR, "primeros_planos.jpg"), hm.DETAIL_PX // 2, hm.DETAIL_PX // 2)
    ks = list(range(len(LOOKS)))
    filas = [[t("s%d_%s" % (k, w)) for k in ks[r:r + 2] for w, _ in hm.PAIR_VIEWS] for r in range(0, len(ks), 2)]
    labs = [[x for k in ks[r:r + 2] for x in (label_es(look(k)), None, None)] for r in range(0, len(ks), 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "semillas.jpg"), hm.PAIR_PX, hm.PAIR_PX * 1100 // 1000, etiquetas=labs)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
