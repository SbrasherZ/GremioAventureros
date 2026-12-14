"""Rare elven archer cloth set of the MAN (arquero_rara_m.py):
reuses arquera_rara's 2K silk, silver-leaf embroidery (plata) and green-patinated brass leaf-scale (escamas) materials
and arquero_poco_m's male fit / Sentada machinery:
- pecho (arquero_rara_pecho_s0..7_m): silk tunic (alto or V neck) with silver-leaf binding over dark-silk shirt/sleeves,
  optional short or long open silk cape with hood roll (CAPE + PLATA), 3/4-lame brass leaf-scale pauldron (ESCAMAS + PLATA),
  and optional leather quiver strap (baldric).
- brazales (arquero_rara_brazales_s0..7_m): fingerless dark-silk shooting glove(s) with silver-leaf trim + leather archer bracer.
- piernas (arquero_rara_piernas_s0..7_m): close dark-silk trousers (SHORTS) with belt, buckle and two pouches, plus 4 elven
  coat/thigh silhouettes (long leaf-pointed, mid-thigh leaf-pointed, sweeping open coat, or thigh-band without skirt) with Sentada key.
- botas (arquero_rara_botas_s0..7_m): tall cuffed boots with dark-silk cuff or mid-calf strapped boots, low-profile dark heel.

    blender -b --factory-startup --threads 2 --python arquero_rara_m.py -- [rapido] [sin_hojas] [sin_exportar] [seed=K ...]
    python arquero_rara_m.py hojas
"""
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import arquero_poco_m as apm   # noqa: E402
import cuero_halcon_m as hm_   # noqa: E402
import malla_oso_m as mo       # noqa: E402

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_arquero_rara_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "arquero_rara_m")
KIT = os.path.join(OUT, "arquero_rara_m.blend")
KIT_BASE = os.path.join(OUT, "arquero_rara_m_base.blend")
HEIGHT = 1.80
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 900, 480
RARITY, SETNAME = "Raro", "de Tirador Raro"
PRE = "arquera_rara_"
SSET = "arquera_rara_m"

# Material indices matching arquera_rara.mats()
SILK, SILK2, CAPE, PLATA, CORD, LEA, LEA2, HOJA, CAPE2, SHORTS, ESCAMAS, SASH = range(12)

SHIRT_LOW = apm.SHIRT_LOW
SHIRT_COLLAR = apm.SHIRT_COLLAR
SLEEVES = apm.SLEEVES
NECKS = apm.NECKS
NAPE = apm.NAPE
JACK_ARM = apm.JACK_ARM
TUNIC_EASE = 0.0068
SLEEVE_EASE = 0.0046  # over shirt's 0.0035, under tunic's 0.0068 (prevents shirt armhole clipping)
MANTLE_EASE = 0.024
MANTLE_EDGE = 0.007
MANTLE = {
    "corto": dict(front=1.24, back=0.92, rise=0.26, aw=0.19, x=0.34, teeth=(12, 0.032)),
    "largo": dict(front=1.24, back=0.15, rise=0.14, aw=0.22, x=0.36, teeth=(16, 0.042)),
}
HOOD = apm.HOOD
PAULDRON = dict(mo.PAULDRON, ease=0.020)
PAULDRON_PAIR = dict(mo.PAULDRON_PAIR, ease=0.020)
BALDRIC = apm.BALDRIC
TROUSERS = apm.TROUSERS
EASE_TROUSERS = apm.EASE_TROUSERS
TROUSER_FOLDS = apm.TROUSER_FOLDS
SKIRT_TOP_DROP = apm.SKIRT_TOP_DROP
SKIRTS = {
    "hoja":  dict(hem=0.280, ease=(0.0115, 0.024), flare=0.060, folds=(9.0, 0.014), mats=(SILK, PLATA), band=(2, 0), leaf=(5, 0.045)),
    "corta": dict(hem=0.160, ease=(0.0115, 0.024), flare=0.080, folds=(9.0, 0.011), mats=(SILK2, PLATA), band=(2, 0), leaf=(4, 0.035)),
    "larga": dict(hem=0.380, ease=(0.0115, 0.026), flare=0.085, folds=(10.0, 0.016), mats=(CAPE, PLATA), band=(2, 0), leaf=(6, 0.045)),
}
EASE_GLOVE = apm.EASE_GLOVE
BRACER = apm.BRACER
BOOT_TOP = apm.BOOT_TOP
CUFF = apm.CUFF
STRAPPED = apm.STRAPPED
BOOT_MATS = (LEA2, LEA)
EASE_BOOT = apm.EASE_BOOT
TRIS = dict(chest=28000, arms=9500, legs=24000, feet=9000)

CHESTS = {
    "alto_capa_izq":  dict(neck="alto", mantle="corto", pauldron="izq", baldric=True),
    "v_largo_izq":    dict(neck="v",    mantle="largo", pauldron="izq", baldric=True),
    "alto_dos":       dict(neck="alto", mantle=None,    pauldron="dos", baldric=True),
    "v_capa_izq":     dict(neck="v",    mantle="corto", pauldron="izq", baldric=False),
    "alto_largo":     dict(neck="alto", mantle="largo", pauldron=None,  baldric=True),
    "v_dos":          dict(neck="v",    mantle=None,    pauldron="dos", baldric=False),
    "v_largo_dos":    dict(neck="v",    mantle="largo", pauldron="dos", baldric=True),
    "alto_limpio":    dict(neck="alto", mantle=None,    pauldron=None,  baldric=True),
}
ARMS = ("arquero", "par")
LEGS = ("hoja", "corta", "larga", "sencilla")
FEET = ("alta", "correas")
LOOKS = tuple(
    (c, ARMS[k % 2], LEGS[k % len(LEGS)], FEET[k % 2])
    for k, c in enumerate(CHESTS)
)
LABELS_ES = dict(
    alto_capa_izq="cuello alto, esclavina, hombrera escamas",
    v_largo_izq="en V, capa larga, hombrera escamas",
    alto_dos="cuello alto, 2 hombreras escamas",
    v_capa_izq="en V, esclavina, hombrera escamas",
    alto_largo="cuello alto, capa larga",
    v_dos="en V, 2 hombreras escamas",
    v_largo_dos="en V, capa larga, 2 hombreras",
    alto_limpio="cuello alto, carcaj",
    arquero="brazal + guante de tiro",
    par="2 guantes seda + brazal",
    hoja="sobreveste hoja",
    corta="sobreveste corta",
    larga="sobreveste larga",
    sencilla="muslera sin falda",
    alta="bota vuelta seda",
    correas="bota de correas",
)


def look(k):
    c, a, l_, f = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), chest=c, arms=a, legs=l_, feet=f)


def label_es(c):
    return "s%d: %s / %s / %s / %s" % (
        c["k"], LABELS_ES[c["chest"]], LABELS_ES[c["arms"]], LABELS_ES[c["legs"]], LABELS_ES[c["feet"]]
    )


def mats(_name=None):
    import arquera_rara as ar
    ar._MAT_CFG[0] = {"pal": 0}
    return ar.mats()


def cut_mantle_clean(C, S):
    """apm.cut_mantle clamped to torso (w('arm') < 0.04) so the mantle never clips the sleeves."""
    import cuero_juegos as cj
    import cuero_ligero as cl

    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        lo = cl.lerp(S["front"], S["back"], bt) + S["rise"] * np.clip(a / S["aw"], 0, 1) ** 2
        if S.get("teeth"):
            n, dep = S["teeth"]
            lo = lo + dep / nH * (1 - cj.tooth(apm.torso_ang(C, P) * n / (2 * math.pi) + 0.5, "pico"))
        dd = np.minimum((h - lo) * nH, (S["top"] - h) * nH)
        return cl.no_limbs(np.minimum(dd, S["x"] - a), w, 0.14)
    return d


def chest(ctx, cfg, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    nH = C.M["nipH"]
    bot = (cj.BELT_H + cj.BELT_W / 2 + apm.OVER_BELT) / nH
    shirt = cj.shirt_layer(C, skin, NP, dict(bot=SHIRT_LOW, front=SHIRT_LOW, collar=SHIRT_COLLAR), 0.0035)
    shirt.mat[:] = SILK2
    sleeves = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=SLEEVES, arm=cj.SLEEVE_ARM)), SLEEVE_EASE, NP, trim=0, mats=(SILK2, SILK2),
                       extra=cj.sleeve_creases(C, SLEEVES))
    tunic = cj.layer(skin, C, cl.cut_vest(C, dict(v=NECKS[cfg["neck"]], nape=NAPE, bot=bot, arm=JACK_ARM)), TUNIC_EASE, NP, torso=True,
                     split=False, trim=0, mats=(SILK, SILK))
    layers, decos = [shirt, sleeves, tunic], [cj.edging(tunic, apm.JACK_EDGE, PLATA)]
    yc = -C.M["hipf"]
    if cfg["baldric"]:
        B = BALDRIC
        D = cl.Deco(tunic)
        ax = (math.sin(B["tilt"]), 0.0, math.cos(B["tilt"]))
        runs = [r for r in D.ring((0.0, yc, C.z(B["c"])), ax, n=120) if len(r[0]) > 3]
        for run, closed in runs:
            D.strap(run, closed, B["w"], LEA2, t=cj.BELT_T + 0.001)
        run = max(runs, key=lambda r: len(r[0]))[0]
        D.buckle(run[int(B["buckle"] * (len(run) - 1))], 0.034, B["w"] + 0.004, ESCAMAS, z=cj.BELT_T + 0.001 - 0.0006)
        decos.append(D)
    if cfg["mantle"]:
        W = dict(MANTLE[cfg["mantle"]], top=(C.B["Neck"][2] + 0.040 - C.M["crotch"]) / nH)
        H = HOOD

        def roll(G, W=W, H=H):
            a, h, bt = C.torso(G)
            z = C.z(W["top"])
            rw = H["roll_w"] * (1 + H["back_w"] * bt)
            fade = 1 - bf.smoothstep(z - 2 * H["top_fade"], z - H["top_fade"], G[:, 2])
            return (H["roll"] * (1 + H["back"] * bt) * np.exp(-((G[:, 2] - (z - rw * 0.6)) / rw) ** 2)
                    + fade * H["fold"] * np.sin((G[:, 2] - z) / H["pitch"] * 2 * math.pi + 2.2 * np.sin(apm.torso_ang(C, G) * 2)))
        Lc = cj.layer(skin, C, cut_mantle_clean(C, W), MANTLE_EASE, NP, trim=0, extra=roll, mats=(CAPE, CAPE), sharp=bool(W["teeth"]))
        layers.append(Lc)
        decos.append(cj.edging(Lc, MANTLE_EDGE, PLATA))
    sides = {"izq": (1,), "dos": (1, -1)}.get(cfg["pauldron"], ())
    for s in sides:
        S = dict(PAULDRON if len(sides) == 1 else PAULDRON_PAIR, side=s, ease=0.022 if cfg["mantle"] else 0.018,
                 stud=lambda D, run: [D.stud(i, 0.0040, 0.0026, ESCAMAS) for i in run])
        a, b = cj.shoulder(C, skin, NP, S)
        for L in a:
            L.mat = np.where(L.mat == 1, PLATA, ESCAMAS)
        for D in b:
            D.f = [(vs, ESCAMAS, ref, sm) for vs, mat, ref, sm in D.f]
        layers += a
        decos += b
    return cj.piece(PRE + "pecho_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def arms(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    if kind == "arquero":
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=-1, s0=0.60, zig=(6, 0.020, "pico"))), EASE_GLOVE, NP, mats=(SILK2, PLATA), sharp=True)
        Dg = cl.Deco(gl)
        cj.knuckles(Dg, C, -1)
        layers, decos, under = [gl], [Dg], 0.0
    else:
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.56, zig=(6, 0.020, "pico"))), EASE_GLOVE, NP, mats=(SILK2, PLATA), sharp=True)
        Dg = cl.Deco(gl)
        for s in (1, -1):
            cj.knuckles(Dg, C, s)
        layers, decos, under = [gl], [Dg], 0.0020
    B = BRACER
    br = cj.layer(skin, C, cj.cut_arm(C, dict(side=1, s0=B["s0"], s1=B["s1"], zig=(6, 0.022, "pico"))), EASE_GLOVE + B["ease"] + under, NP,
                  mats=(LEA, PLATA), sharp=True)
    D = cl.Deco(br)
    for s in B["laces"]:
        c, ax = cl.limb_point(C, "LowerArm", "Hand", s, 1)
        cl.belt(D, c, ax, 0.012, LEA2, ESCAMAS, buckle_at=0.25, size=(0.016, 0.018), n=40, reach=0.08)
    layers.append(br)
    decos.append(D)
    return cj.piece(PRE + "brazales_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def legs(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    from taller import comunes
    C, skin, M = ctx.C, ctx.skin, ctx.C.M
    NP = bf.vnormals(skin.P0, skin.T)
    up, _ = comunes.leg_z(ctx)
    cz, yc = M["crotch"], -M["hipf"]
    crease = lambda G: (mo.HIP_ROOM * bf.smoothstep(cz - 0.05, cz, G[:, 2]) * (1 - bf.smoothstep(cz + 0.055, cz + 0.075, G[:, 2]))  # noqa: E731
                        * bf.smoothstep(0.0, 0.04, yc - G[:, 1])
                        - mo.WAIST_TUCK * bf.smoothstep(cz + 0.095, cz + 0.105, G[:, 2]))
    nf, df = TROUSER_FOLDS
    folds = lambda G: crease(G) + df * np.abs(np.sin(cj.leg_ang(C, G) * nf / 2)) * (1 - bf.smoothstep(cz - 0.02, cz + 0.02, G[:, 2]))  # noqa: E731
    tr = cj.layer(skin, C, cl.cut_shorts(C, TROUSERS), EASE_TROUSERS, NP, torso=True, seams=(), trim=0, mats=(SHORTS, SHORTS), extra=folds)
    layers, decos = [tr], []
    D = cl.Deco(tr)
    c = np.array([0.0, yc, cz + cj.BELT_H])
    runs = D.ring(c, (0, 0, 1), n=96)
    for run, closed in runs:
        D.strap(run, closed, cj.BELT_W, LEA2, t=cj.BELT_T)
    run = max(runs, key=lambda r: len(r[0]))[0]
    n_ = len(run) - 1
    D.buckle(run[n_ // 2], 0.040, cj.BELT_W + 0.004, ESCAMAS, z=cj.BELT_T - 0.0006)
    cj.pouch(D, run[int(0.71 * n_)], 0.062, 0.072, 0.030, LEA2, LEA, ESCAMAS)
    cj.pouch(D, run[int(0.31 * n_)], 0.050, 0.060, 0.026, LEA2, LEA, ESCAMAS)
    decos.append(D)
    if kind in SKIRTS:
        S = SKIRTS[kind]
        top = cz + cj.BELT_H + cj.BELT_W * 0.5
        bottom = cz - SKIRTS["larga"]["hem"] - 0.05 - SKIRTS["larga"]["leaf"][1]
        hmap = cj.hang_map(C, skin, top, bottom, tr)
        hz = cz - S["hem"]
        nl, dl = S["leaf"]
        hem = lambda t, hz=hz, nl=nl, dl=dl: hz - dl * float(cj.tooth(t * nl / math.pi + 0.5, "pico"))  # noqa: E731
        for side in (1, -1):
            decos.append(apm.skirt_half(C, skin, tr, hmap, top, hem, S, side, bottom))
    else:
        pad = cj.layer(skin, C, cj.cut_legband(C, dict(side=-1, z0=float(up(hm_.PAD[0])), z1=float(up(hm_.PAD[1])), zig0=(6, 0.024, "pico"))),
                       EASE_TROUSERS + 0.0045, NP, mats=(LEA2, PLATA), sharp=True)
        layers.append(pad)
        Dp = cl.Deco(pad)
        p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.55, -1)
        cl.belt(Dp, p, ax, 0.016, LEA, ESCAMAS, buckle_at=0.30, size=(0.020, 0.022), n=56, reach=0.14)
        decos.append(Dp)
    ob = cj.piece(PRE + "piernas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)
    n = len(ob.data.vertices)
    part = np.zeros(n, np.float32)
    off = n - sum(len(D.v) for D in decos if D.v)
    for k, D in enumerate([D for D in decos if D.v]):
        part[off:off + len(D.v)] = 0 if k == 0 else 2
        off += len(D.v)
    ob.data.attributes.new("parte", "FLOAT", "POINT").data.foreach_set("value", part)
    ob["_sobreveste"] = False
    ob["_falda"] = kind in SKIRTS
    return ob


def feet(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    from taller import comunes
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))  # noqa: E731
    if kind == "alta":
        Lb, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(BOOT_TOP)), straps=((u(0.13), 0.016),), cuff=0, mats=BOOT_MATS, ease=EASE_BOOT))
        cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=u(hm_.CUFF[0]), z1=u(hm_.CUFF[1]), zig0=(6, 0.032, "pico"))), EASE_BOOT + 0.0045, NP, mats=(SILK2, PLATA), sharp=True)
        layers, decos = Lb + [cuff], Db
    else:
        S = STRAPPED
        layers, decos = cl.boots_parts(C, skin, dict(cut=dict(top=u(S["top"]), tab=S["tab"]), straps=tuple((u(z), 0.018) for z in S["straps"]),
                                                     cuff=S["cuff"], mats=BOOT_MATS, ease=EASE_BOOT))
    for D in decos:
        heel_v = {vi for vi, (anc, _, _, _) in enumerate(D.v) if D.G0[D.tri[anc][0], 2] < 0.02}
        for vi in heel_v:
            anc, x, y, z = D.v[vi]
            D.v[vi] = (anc, x, y, z * 0.35)
        D.f = [(vs, LEA2 if vs[0] in heel_v else mat, ref, sm) for vs, mat, ref, sm in D.f]
    return cj.piece(PRE + "botas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


SLOT_NAMES = apm.SLOT_NAMES
DETAIL_VIEWS = apm.DETAIL_VIEWS
MAIN_VIEWS = apm.MAIN_VIEWS
PAIR_VIEWS = apm.PAIR_VIEWS
QUICK = apm.QUICK
wear = apm.wear
kit_objects = apm.kit_objects


def build(ctx, slot, kind, keys, light=True):
    import cuero_juegos as cj
    import cuero_ligero as cl
    cl.RARITY = "Epico"
    cj.TRIM[0] = 0.006
    cj.mats = mats
    fn = dict(chest=chest, arms=arms, legs=legs, feet=feet)[slot]
    ob = fn(ctx, CHESTS[kind] if slot == "chest" else kind, keys)
    ob.name = ob.data.name = "%s%s_m_%s" % (PRE, SLOT_NAMES[slot], kind)
    if light:
        hm_.lighten(ctx, ob, TRIS[slot], cover=slot != "arms")
    nk = hm_.null_key(ctx.body)
    if keys and nk:
        hm_.settle(ob, nk)
    if slot == "legs":
        if ob["_falda"] and keys:
            mo.sit_key(ctx, ob)
        else:
            if "parte" in ob.data.attributes:
                ob.data.attributes.remove(ob.data.attributes["parte"])
            del ob["_sobreveste"]
        del ob["_falda"]
    ob["rareza"], ob["juego"], ob["material"], ob["peso"], ob["variantes"] = RARITY, SETNAME, "Tela", "Ligera", len(LOOKS)
    ob.data.calc_loop_triangles()
    print("FINAL %s: %d triangulos, %d vertices" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices)))
    sys.stdout.flush()
    return ob


def export_all():
    hm_.KIT = KIT
    for k in range(len(LOOKS)):
        c = look(k)
        for slot in ("chest", "arms", "legs", "feet"):
            name = SLOT_NAMES[slot]
            hm_.export_piece("%s%s_m_%s" % (PRE, name, c[slot]), "%s%s_s%d_m" % (PRE, name, k))


def tiles(ctx, obs, quick=False, seeds=None):
    import custodia_sanador_m as cm
    from taller import entrega
    os.makedirs(TILES, exist_ok=True)
    wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
    ctx.body.hide_render = False
    first = look(seeds[0] if seeds else 0)
    wear(ctx, obs, first)
    for nm, pose, rz, pv, oz, b in MAIN_VIEWS:
        if quick and nm not in QUICK:
            continue
        entrega.toma(ctx, os.path.join(TILES, ("r_" if quick else "") + nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, b=b, altura=HEIGHT)
    for nm, pose, rz, pv, oz in () if quick else DETAIL_VIEWS:
        entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, pose=pose, altura=HEIGHT)
    for k in (seeds or []) if quick else range(len(LOOKS)):
        wear(ctx, obs, look(k))
        for nm, rz in PAIR_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, "%ss%d_%s.png" % ("r_" if quick else "", k, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
    ctx.set_pose("abajo", 0)
    return list(wig or ())


def main(args):
    import bpy
    import cuero_ligero as cl
    from taller import contexto, entrega, tela
    if "solo_exportar" in args:
        return export_all()
    if "solo_hojas" in args:
        ctx = contexto.Ctx("m", kit=KIT)
        entrega.luz()
        return tiles(ctx, kit_objects(ctx))
    ctx = contexto.Ctx("m")
    entrega.luz()
    quick = "rapido" in args
    nk = hm_.null_key(ctx.body)
    keys = False if quick else tela.llaves(ctx) + ([nk] if nk else [])
    seeds = [int(a[5:]) for a in args if a.startswith("seed=")]
    want = [look(s) for s in seeds] if seeds else [look(0)] if quick else [look(k) for k in range(len(LOOKS))]
    obs = {}
    for slot, name in (("chest", "pecho"), ("arms", "brazales"), ("legs", "piernas"), ("feet", "botas")):
        for kind in dict.fromkeys(c[slot] for c in want):
            obs["%s_%s" % (name, kind)] = build(ctx, slot, kind, keys, light=not quick)
    ctx.pieces = list(obs.values())
    if quick:
        if "sin_hojas" not in args:
            tiles(ctx, obs, True, seeds or [0])
        return
    bpy.ops.wm.save_as_mainfile(filepath=KIT, copy=True)
    print("GUARDADO", KIT)
    cl.measure(ctx.body, ctx.rig, ctx.skin, wear(ctx, obs, look(0)), "m")
    sys.stdout.flush()
    wig = tiles(ctx, obs) if "sin_hojas" not in args else []
    base = wear(ctx, obs, look(0))
    for o in [o for o in obs.values() if o not in base]:
        bpy.data.objects.remove(o)
    for o in base:
        o.hide_render = False
    for o in wig:
        bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=KIT_BASE, copy=True)
    print("GUARDADO", KIT_BASE)
    if "sin_exportar" not in args:
        export_all()


def hojas_pillow():
    from taller import entrega
    os.makedirs(SHEET_DIR, exist_ok=True)
    t = lambda n: os.path.join(TILES, n + ".png")  # noqa: E731
    v = [x[0] for x in MAIN_VIEWS]
    H = SHEET_PX * 1650 // 1000
    entrega.tablero([[t(x) for x in v[:5]]], os.path.join(SHEET_DIR, "hoja.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[5:10]]], os.path.join(SHEET_DIR, "poses.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[10:]]], os.path.join(SHEET_DIR, "cuerpos_pesado_musculoso.jpg"), SHEET_PX, H,
                    etiquetas=[["pesado y musculoso"] * len(v[10:])])
    d = [x[0] for x in DETAIL_VIEWS]
    entrega.tablero([[t(x) for x in d[:3]], [t(x) for x in d[3:]]], os.path.join(SHEET_DIR, "primeros_planos.jpg"), DETAIL_PX // 2, DETAIL_PX // 2)
    ks = list(range(len(LOOKS)))
    filas = [[t("s%d_%s" % (k, w)) for k in ks[r:r + 2] for w, _ in PAIR_VIEWS] for r in range(0, len(ks), 2)]
    labs = [[x for k in ks[r:r + 2] for x in (label_es(look(k)), None, None)] for r in range(0, len(ks), 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "semillas.jpg"), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
